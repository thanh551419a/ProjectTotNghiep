using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 3. PvP ARENA SCENE PRESENTER — WAGER-SPECIFIC HIDDEN CANDIDATES & PRE-MATCH REEL
    //    (Assets/Scenes/PvPArena.unity)
    // =========================================================================
    [Serializable]
    public struct HeadToHeadBarRefs
    {
        public Text leftValText;
        public Text statLabelText;
        public Text rightValText;
        public Image leftFill;
        public Image rightFill;

        public void Bind(string statName, int p1Val, int p2Val)
        {
            if (statLabelText != null) statLabelText.text = statName;
            if (leftValText != null)
            {
                leftValText.text = p1Val.ToString();
                leftValText.color = p1Val >= p2Val ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextPrimary;
            }
            if (rightValText != null)
            {
                rightValText.text = p2Val.ToString();
                rightValText.color = p2Val > p1Val ? new Color32(226, 98, 82, 255) : SpikeMetaVisualFactory.TextPrimary;
            }
            float sum = Mathf.Max(1f, p1Val + p2Val);
            float p1Ratio = Mathf.Clamp(p1Val / sum, 0.16f, 0.84f);
            const float leftInnerEdge = 0.352f;
            const float rightInnerEdge = 0.648f;
            float leftSpan = Mathf.Clamp01(p1Ratio / 0.84f) * leftInnerEdge;
            float rightSpan = Mathf.Clamp01((1f - p1Ratio) / 0.84f) * (1f - rightInnerEdge);
            if (leftFill != null)
            {
                leftFill.color = SpikeMetaVisualFactory.Gold;
                leftFill.rectTransform.anchorMin = new Vector2(Mathf.Max(0f, leftInnerEdge - leftSpan), 0f);
                leftFill.rectTransform.anchorMax = new Vector2(leftInnerEdge, 1f);
                leftFill.rectTransform.offsetMin = Vector2.zero;
                leftFill.rectTransform.offsetMax = Vector2.zero;
            }
            if (rightFill != null)
            {
                rightFill.color = SpikeMetaVisualFactory.CinnabarRival;
                rightFill.rectTransform.anchorMin = new Vector2(rightInnerEdge, 0f);
                rightFill.rectTransform.anchorMax = new Vector2(Mathf.Min(1f, rightInnerEdge + rightSpan), 1f);
                rightFill.rectTransform.offsetMin = Vector2.zero;
                rightFill.rectTransform.offsetMax = Vector2.zero;
            }
        }

        /// <summary>
        /// Binds Player 1's own stat on the left while hiding all opponent comparison values on the right.
        /// Left bar width depends strictly on p1Val so zero opponent stat information is leaked.
        /// </summary>
        public void BindHiddenRival(string statName, int p1Val)
        {
            if (statLabelText != null) statLabelText.text = statName;
            if (leftValText != null)
            {
                leftValText.text = p1Val.ToString();
                leftValText.color = SpikeMetaVisualFactory.Gold;
            }
            if (rightValText != null)
            {
                rightValText.text = "???";
                rightValText.color = SpikeMetaVisualFactory.TextMuted;
            }

            const float leftInnerEdge = 0.352f;
            const float rightInnerEdge = 0.648f;
            float p1Normalized = Mathf.Clamp(p1Val / 200f, 0.18f, 1.0f);
            float leftSpan = p1Normalized * leftInnerEdge;

            if (leftFill != null)
            {
                leftFill.color = SpikeMetaVisualFactory.Gold;
                leftFill.rectTransform.anchorMin = new Vector2(Mathf.Max(0f, leftInnerEdge - leftSpan), 0f);
                leftFill.rectTransform.anchorMax = new Vector2(leftInnerEdge, 1f);
                leftFill.rectTransform.offsetMin = Vector2.zero;
                leftFill.rectTransform.offsetMax = Vector2.zero;
            }
            if (rightFill != null)
            {
                rightFill.color = new Color(0.45f, 0.49f, 0.56f, 0.0f);
                rightFill.rectTransform.anchorMin = new Vector2(rightInnerEdge, 0f);
                rightFill.rectTransform.anchorMax = new Vector2(rightInnerEdge, 1f);
                rightFill.rectTransform.offsetMin = Vector2.zero;
                rightFill.rectTransform.offsetMax = Vector2.zero;
            }
        }
    }

    [Serializable]
    public struct WagerChipRefs
    {
        public int stakeAmount;
        public Button button;
        public Image background;
        public Image border;
        public Text label;
    }

    /// <summary>
    /// Independent value-type candidate prepared per wager tier upon entering PvPArena.
    /// Holds its own value-copied CharacterSimStats so wager tiers never share mutable references.
    /// </summary>
    [Serializable]
    public struct PvpWagerCandidate
    {
        public int stakeDiamonds;
        public int rivalPoolIndex;
        public string rivalId;
        public string rivalName;
        public string rarity;
        public string classCode;
        public string classFullLabel;
        public int jerseyNumber;
        public string jerseyTag;
        public string environment;
        public CharacterSimStats stats;
        public Sprite portraitSprite;
        public Color rarityColor;
        public uint generationId;
    }

    [DisallowMultipleComponent]
    public sealed class PvPArenaScenePresenter : MonoBehaviour
    {
        public const string ModeClaritySubtitle = "WAGER DUEL • VS AI RIVAL";
        private static readonly int[] DefaultWagerPresets = { 3, 5, 8, 10 };

        private static string lastConsumedRivalId;
        private static int lastConsumedStake;
        private static uint globalCandidateGenerationCounter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticMatchmakingHistory()
        {
            lastConsumedRivalId = null;
            lastConsumedStake = 0;
            globalCandidateGenerationCounter = 0;
        }

        [Header("Core & Stage Rigs")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private SerializedCharacterStageRig leftPlayerRig;
        [SerializeField] private SerializedCharacterStageRig rightRivalRig;

        [Header("Player 1 Card")]
        [SerializeField] private SerializedRarityBadge p1RarityBadge;
        [SerializeField] private Text p1NameText;
        [SerializeField] private Text p1MetaText;

        [Header("Player 2 Rival Card & Legacy Dice Reference")]
        [SerializeField] private SerializedRarityBadge p2RarityBadge;
        [SerializeField] private Text p2NameText;
        [SerializeField] private Text p2MetaText;
        [SerializeField] private Button rollRivalDiceBtn;
        [SerializeField] private RectTransform rollDiceIconRect;
        [SerializeField] private Button prevRivalBtn;
        [SerializeField] private Button nextRivalBtn;
        [SerializeField] private Text rivalIndexLabel;

        [Header("Center Head-to-Head Tug Bars")]
        [SerializeField] private HeadToHeadBarRefs h2hAtk;
        [SerializeField] private HeadToHeadBarRefs h2hDef;
        [SerializeField] private HeadToHeadBarRefs h2hSpd;
        [SerializeField] private HeadToHeadBarRefs h2hJmp;

        [Header("Bottom Floodlight Betting Strip")]
        [SerializeField] private WagerChipRefs[] wagerChips = new WagerChipRefs[4];
        [SerializeField] private Button stakeMinusBtn;
        [SerializeField] private Button stakePlusBtn;
        [SerializeField] private Text currentStakeText;
        [SerializeField] private Text winnerPotText;
        [SerializeField] private Text balanceStatusText;
        [SerializeField] private Button enterArenaBtn;
        [SerializeField] private Image enterArenaBg;
        [SerializeField] private Text enterArenaLabel;

        private readonly Dictionary<int, PvpWagerCandidate> preparedCandidatesByStake = new Dictionary<int, PvpWagerCandidate>(8);
        private readonly List<int> activeWagerTiers = new List<int>(4);

        private int selectedRivalIndex;
        private int selectedStake = 3;
        private bool isRollingDice;
        private bool isMatchmakingLocked;
        private bool candidatesConsumed;
        private uint currentBatchEpoch;
        private int randomizationInvocationCount;
        private SpikeMetaDataService subscribedService;
        private SpikeSettingsService subscribedSettings;
        private RectTransform modeSubtitlePillRoot;
        private Text modeSubtitleText;

        public Button RollRivalDiceBtn => rollRivalDiceBtn;
        public Button PrevRivalBtn => prevRivalBtn;
        public Button NextRivalBtn => nextRivalBtn;
        public WagerChipRefs[] WagerChips => wagerChips;
        public Button StakeMinusBtn => stakeMinusBtn;
        public Button StakePlusBtn => stakePlusBtn;
        public Button EnterArenaBtn => enterArenaBtn;
        public int SelectedStake => selectedStake;
        public int SelectedRivalIndex => selectedRivalIndex;
        public bool IsMatchmakingLocked => isMatchmakingLocked || SpikePreMatchPresentationCoordinator.IsAnySequenceActive;
        public bool AreCandidatesPrepared => preparedCandidatesByStake.Count > 0 && !candidatesConsumed;
        public int PreparedCandidateCount => preparedCandidatesByStake.Count;
        public uint CurrentCandidateBatchEpoch => currentBatchEpoch;
        public int RandomizationInvocationCount => randomizationInvocationCount;
        public IReadOnlyList<int> ActiveWagerTiers => activeWagerTiers;
        public string ActiveModeSubtitle => modeSubtitleText != null ? modeSubtitleText.text : string.Empty;

        public bool TryGetPreparedCandidate(int stakeDiamonds, out PvpWagerCandidate candidate)
        {
            return preparedCandidatesByStake.TryGetValue(stakeDiamonds, out candidate);
        }

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter, Image arenaBg, SerializedCharacterStageRig lRig, SerializedCharacterStageRig rRig,
            SerializedRarityBadge p1Rar, Text p1Name, Text p1Meta,
            SerializedRarityBadge p2Rar, Text p2Name, Text p2Meta,
            Button diceBtn, RectTransform diceIconRt, Button prevBtn, Button nextBtn, Text rivIdxTxt,
            HeadToHeadBarRefs atk, HeadToHeadBarRefs def, HeadToHeadBarRefs spd, HeadToHeadBarRefs jmp,
            WagerChipRefs[] chips, Button minusBtn, Button plusBtn, Text curStakeTxt, Text potTxt, Text balTxt,
            Button enterBtn, Image enterBg, Text enterLbl)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            leftPlayerRig = lRig;
            rightRivalRig = rRig;
            p1RarityBadge = p1Rar;
            p1NameText = p1Name;
            p1MetaText = p1Meta;
            p2RarityBadge = p2Rar;
            p2NameText = p2Name;
            p2MetaText = p2Meta;
            rollRivalDiceBtn = diceBtn;
            rollDiceIconRect = diceIconRt;
            prevRivalBtn = prevBtn;
            nextRivalBtn = nextBtn;
            rivalIndexLabel = rivIdxTxt;
            h2hAtk = atk;
            h2hDef = def;
            h2hSpd = spd;
            h2hJmp = jmp;
            wagerChips = chips;
            stakeMinusBtn = minusBtn;
            stakePlusBtn = plusBtn;
            currentStakeText = curStakeTxt;
            winnerPotText = potTxt;
            balanceStatusText = balTxt;
            enterArenaBtn = enterBtn;
            enterArenaBg = enterBg;
            enterArenaLabel = enterLbl;
            DisableManualRivalSelectionControls();
        }

        private void Awake()
        {
            DisableManualRivalSelectionControls();
        }

        private void OnEnable()
        {
            DisableManualRivalSelectionControls();
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;

            subscribedSettings = SpikeSettingsService.Instance;
            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings.OnLanguageChanged += HandleLanguageChanged;
            }

            isRollingDice = false;
            isMatchmakingLocked = false;
            if (rollDiceIconRect != null) rollDiceIconRect.localRotation = Quaternion.identity;

            PrepareWagerCandidatesOnArenaEnter();
            Refresh();
        }

        private void OnDisable()
        {
            isRollingDice = false;
            isMatchmakingLocked = false;
            if (rollDiceIconRect != null) rollDiceIconRect.localRotation = Quaternion.identity;

            if (subscribedSettings != null)
            {
                subscribedSettings.OnLanguageChanged -= HandleLanguageChanged;
                subscribedSettings = null;
            }
            if (subscribedService != null)
            {
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService = null;
            }
        }

        private void HandleLanguageChanged(string _) => Refresh();

        private void DisableManualRivalSelectionControls()
        {
            if (rollRivalDiceBtn != null)
            {
                rollRivalDiceBtn.interactable = false;
                rollRivalDiceBtn.gameObject.SetActive(false);
            }
            if (prevRivalBtn != null && !ReferenceEquals(prevRivalBtn, rollRivalDiceBtn))
            {
                prevRivalBtn.interactable = false;
                prevRivalBtn.gameObject.SetActive(false);
            }
            if (nextRivalBtn != null && !ReferenceEquals(nextRivalBtn, rollRivalDiceBtn))
            {
                nextRivalBtn.interactable = false;
                nextRivalBtn.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Reuses the project's opponent randomization logic once for every available wager level
        /// when entering PvPArena, storing independent candidate entries without exposing them to UI.
        /// </summary>
        public void PrepareWagerCandidatesOnArenaEnter()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            preparedCandidatesByStake.Clear();
            activeWagerTiers.Clear();

            MatchRulesConfig rules = svc.BaseData.matchRules ?? new MatchRulesConfig();
            if (wagerChips != null && wagerChips.Length > 0)
            {
                for (int i = 0; i < wagerChips.Length; i++)
                {
                    int amt = wagerChips[i].stakeAmount;
                    if (amt >= rules.pvpMinStake && amt <= rules.pvpMaxStake && !activeWagerTiers.Contains(amt))
                    {
                        activeWagerTiers.Add(amt);
                    }
                }
            }

            if (activeWagerTiers.Count == 0)
            {
                for (int i = 0; i < DefaultWagerPresets.Length; i++)
                {
                    int amt = DefaultWagerPresets[i];
                    if (amt >= rules.pvpMinStake && amt <= rules.pvpMaxStake)
                    {
                        activeWagerTiers.Add(amt);
                    }
                }
            }

            currentBatchEpoch = ++globalCandidateGenerationCounter;
            candidatesConsumed = false;

            int rollingSeedCursor = UnityEngine.Random.Range(0, Mathf.Max(1, svc.BaseData.pvpRivals != null ? svc.BaseData.pvpRivals.Count : 1));
            for (int i = 0; i < activeWagerTiers.Count; i++)
            {
                int tierStake = activeWagerTiers[i];
                PvpWagerCandidate candidate = GenerateSingleRandomRivalCandidate(svc, tierStake, ref rollingSeedCursor);
                preparedCandidatesByStake[tierStake] = candidate;
            }

            if (!activeWagerTiers.Contains(selectedStake) && activeWagerTiers.Count > 0)
            {
                selectedStake = activeWagerTiers[0];
            }

            SyncSelectedCandidateIndexOnly();

            if (Application.isPlaying)
            {
                SpikePreMatchPresentationCoordinator.EnsureInstance().NotifyLobbyState(PreMatchFlowState.CandidatesPrepared);
            }
        }

        /// <summary>
        /// Existing PvP rival randomization function (extracted from CoLotteryRollRival) paired with
        /// PvpRivalData.GetScaledStats so each wager candidate owns an independent value-copied stat snapshot.
        /// </summary>
        private PvpWagerCandidate GenerateSingleRandomRivalCandidate(
            SpikeMetaDataService svc,
            int stakeDiamonds,
            ref int cursorIndex)
        {
            randomizationInvocationCount++;

            List<PvpRivalData> allRivals = svc.BaseData.pvpRivals;
            int allRivalCount = allRivals != null ? allRivals.Count : 0;
            MatchRulesConfig rules = svc.BaseData.matchRules ?? new MatchRulesConfig();

            if (allRivalCount <= 0)
            {
                return new PvpWagerCandidate
                {
                    stakeDiamonds = stakeDiamonds,
                    rivalPoolIndex = 0,
                    rivalId = "rival_fallback",
                    rivalName = "SHADOW RIVAL",
                    rarity = "B",
                    classCode = "WS",
                    classFullLabel = "WS • WING SPIKER",
                    jerseyNumber = 1,
                    jerseyTag = "#01",
                    environment = "Stadium",
                    stats = new CharacterSimStats(135f, 130f, 135f, 140f),
                    portraitSprite = SpikeMetaVisualFactory.GetCharacterHeadPortraitSprite("opponent"),
                    rarityColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, "B"),
                    generationId = ++globalCandidateGenerationCounter
                };
            }

            // Filter strictly to the exclusive rival pool assigned to this wager tier (stakeTier == stakeDiamonds).
            // Falls back to allRivals only when mock/legacy data has no stakeTier tags.
            var tierIndices = new List<int>(32);
            for (int i = 0; i < allRivalCount; i++)
            {
                PvpRivalData r = allRivals[i];
                if (r != null && r.stakeTier == stakeDiamonds)
                {
                    tierIndices.Add(i);
                }
            }
            if (tierIndices.Count == 0)
            {
                for (int i = 0; i < allRivalCount; i++)
                {
                    if (allRivals[i] != null) tierIndices.Add(i);
                }
            }

            int poolCount = tierIndices.Count;
            int localPos = UnityEngine.Random.Range(0, poolCount);
            int chosenIndex = tierIndices[localPos];
            cursorIndex = chosenIndex;

            PvpRivalData chosenRival = allRivals[chosenIndex];

            // Single bounded step within the wager's own pool to avoid immediately repeating the exact consumed rival
            if (poolCount > 1 &&
                chosenRival != null &&
                stakeDiamonds == lastConsumedStake &&
                !string.IsNullOrEmpty(lastConsumedRivalId) &&
                string.Equals(chosenRival.id, lastConsumedRivalId, StringComparison.Ordinal))
            {
                int stepOffset = UnityEngine.Random.Range(1, poolCount);
                localPos = (localPos + stepOffset) % poolCount;
                chosenIndex = tierIndices[localPos];
                chosenRival = allRivals[chosenIndex];
                cursorIndex = chosenIndex;
            }

            CharacterSimStats independentStats = chosenRival.GetScaledStats(stakeDiamonds, rules.pvpMinStake);
            CharacterVisualProfile vp = SpikeMetaVisualFactory.ResolvePvpRivalVisualProfile(svc.BaseData, chosenRival, chosenIndex);
            Sprite distinctFace = SpikePreMatchPresentationCoordinator.ResolveDistinctRivalAvatarSprite(
                svc.BaseData,
                chosenRival.characterClass,
                chosenIndex,
                vp.portraitSprite);

            return new PvpWagerCandidate
            {
                stakeDiamonds = stakeDiamonds,
                rivalPoolIndex = chosenIndex,
                rivalId = chosenRival.id,
                rivalName = chosenRival.name,
                rarity = chosenRival.rarity,
                classCode = vp.classCode,
                classFullLabel = vp.classFullLabel,
                jerseyNumber = chosenRival.jerseyNumber,
                jerseyTag = vp.jerseyTag,
                environment = string.IsNullOrWhiteSpace(chosenRival.environment) ? "Stadium" : chosenRival.environment,
                stats = new CharacterSimStats(
                    independentStats.attack,
                    independentStats.defense,
                    independentStats.speed,
                    independentStats.jump),
                portraitSprite = distinctFace,
                rarityColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, chosenRival.rarity),
                generationId = ++globalCandidateGenerationCounter
            };
        }

        private void SyncSelectedCandidateIndexOnly()
        {
            if (preparedCandidatesByStake.TryGetValue(selectedStake, out PvpWagerCandidate cand))
            {
                selectedRivalIndex = cand.rivalPoolIndex;
            }
        }

        public void Refresh()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            DisableManualRivalSelectionControls();

            MatchRulesConfig rules = svc.BaseData.matchRules ?? new MatchRulesConfig();
            selectedStake = Mathf.Clamp(selectedStake, rules.pvpMinStake, rules.pvpMaxStake);

            if (preparedCandidatesByStake.Count == 0 && !candidatesConsumed)
            {
                PrepareWagerCandidatesOnArenaEnter();
            }
            SyncSelectedCandidateIndexOnly();

            OwnedCharacterData p1Owned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData p1Base = svc.GetEquippedBaseCharacter();

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniPvPDuelBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            if (p1Base != null && p1Owned != null)
            {
                CharacterVisualProfile p1Profile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, p1Base);
                SpikeMetaVisualFactory.ApplyCharacterStageRigProfile(leftPlayerRig, in p1Profile, showWatermark: true, dimmedLocked: false);
                if (leftPlayerRig.floorTapeLine != null) leftPlayerRig.floorTapeLine.gameObject.SetActive(false);

                p1RarityBadge.Bind(svc.BaseData, p1Base.rarity);
                if (p1NameText != null) p1NameText.text = $"{p1Base.name.ToUpperInvariant()} {p1Profile.jerseyTag}";
                if (p1MetaText != null)
                {
                    string p1Role = SpikeLocalization.LocalizeClassFullLabel(p1Profile.classCode, p1Profile.classFullLabel);
                    string lvWord = SpikeLocalization.Tr($"CẤP {p1Owned.level:00}", $"LV.{p1Owned.level:00}");
                    string ovrWord = SpikeLocalization.Tr("TỔNG", "OVR");
                    p1MetaText.text = $"{p1Role}  ·  {lvWord}  ·  <color=#E5A93C>{ovrWord} {p1Owned.Overall}</color>";
                    p1MetaText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    p1MetaText.verticalOverflow = VerticalWrapMode.Truncate;
                    p1MetaText.resizeTextForBestFit = true;
                    p1MetaText.resizeTextMinSize = 14;
                    p1MetaText.resizeTextMaxSize = 22;
                }
            }

            // Strictly hide all opponent-specific identity, rarity, portrait, OVR, and statistics before Play
            ApplyHiddenUnknownRivalPresentation(svc);

            EnsureModeClaritySubtitle();

            int pAtk = p1Owned != null ? p1Owned.attack : 120;
            int pDef = p1Owned != null ? p1Owned.defense : 110;
            int pSpd = p1Owned != null ? p1Owned.speed : 115;
            int pJmp = p1Owned != null ? p1Owned.jump : 120;

            h2hAtk.BindHiddenRival(SpikeLocalization.Tr("CÔNG", "ATK"), pAtk);
            h2hDef.BindHiddenRival(SpikeLocalization.Tr("THỦ", "DEF"), pDef);
            h2hSpd.BindHiddenRival(SpikeLocalization.Tr("TỐC", "SPD"), pSpd);
            h2hJmp.BindHiddenRival(SpikeLocalization.Tr("NHẢY", "JMP"), pJmp);

            bool controlsLocked = IsMatchmakingLocked;

            for (int i = 0; i < wagerChips.Length; i++)
            {
                WagerChipRefs chip = wagerChips[i];
                bool active = chip.stakeAmount == selectedStake;
                if (chip.button != null)
                {
                    chip.button.interactable = !controlsLocked;
                }
                if (chip.background != null)
                {
                    chip.background.type = Image.Type.Sliced;
                    chip.background.sprite = SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    chip.background.color = Color.white;
                    chip.background.pixelsPerUnitMultiplier = active ? 1.75f : 1.55f;
                }
                if (chip.border != null)
                {
                    Color rim = SpikeMetaVisualFactory.GoldBright;
                    SpikeMetaVisualFactory.ApplyHollowCardBorder(
                        chip.border,
                        active ? new Color(rim.r, rim.g, rim.b, 0.96f) : new Color(1f, 1f, 1f, 0f));
                }
                if (chip.label != null)
                {
                    chip.label.color = active ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextPrimary;
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        chip.label,
                        chip.stakeAmount.ToString(),
                        string.Empty,
                        iconSizePx: 26f,
                        gapPx: 6f,
                        showDiamond: true);
                }
            }

            if (stakeMinusBtn != null) stakeMinusBtn.interactable = !controlsLocked;
            if (stakePlusBtn != null) stakePlusBtn.interactable = !controlsLocked;

            int diamonds = svc.PlayerData.diamonds;
            bool canAfford = diamonds >= selectedStake;

            if (currentStakeText != null)
            {
                SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                    currentStakeText,
                    $"{selectedStake:N0}",
                    string.Empty,
                    iconSizePx: 24f,
                    gapPx: 5f,
                    showDiamond: true);
            }
            if (winnerPotText != null)
            {
                string potWord = SpikeLocalization.Tr("QUỸ", "POT");
                winnerPotText.resizeTextForBestFit = true;
                winnerPotText.resizeTextMinSize = 15;
                winnerPotText.resizeTextMaxSize = 22;
                SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                    winnerPotText,
                    $"{potWord} <color=#E5A93C>{(selectedStake * 2):N0}</color>",
                    string.Empty,
                    iconSizePx: 22f,
                    gapPx: 12f,
                    showDiamond: true);
            }
            if (balanceStatusText != null)
            {
                if (canAfford)
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        balanceStatusText,
                        SpikeLocalization.Tr("THƯỞNG 2X", "2X REWARD"),
                        string.Empty,
                        iconSizePx: 20f,
                        gapPx: 5f,
                        showDiamond: false);
                }
                else
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        balanceStatusText,
                        SpikeLocalization.Tr($"<color=#F06A5B>CẦN {selectedStake:N0}</color>", $"<color=#F06A5B>NEED {selectedStake:N0}</color>"),
                        string.Empty,
                        iconSizePx: 20f,
                        gapPx: 5f,
                        showDiamond: true);
                }
            }

            if (enterArenaBtn != null) enterArenaBtn.interactable = !controlsLocked;
            if (enterArenaBg != null)
            {
                enterArenaBg.sprite = canAfford
                    ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                enterArenaBg.color = canAfford ? Color.white : new Color(0.82f, 0.36f, 0.32f, 0.92f);
            }
            if (enterArenaLabel != null)
            {
                enterArenaLabel.color = canAfford ? new Color32(24, 18, 10, 255) : Color.white;
                enterArenaLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                enterArenaLabel.verticalOverflow = VerticalWrapMode.Truncate;
                enterArenaLabel.resizeTextForBestFit = true;
                enterArenaLabel.resizeTextMinSize = 18;
                enterArenaLabel.resizeTextMaxSize = 30;
                if (canAfford)
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        enterArenaLabel,
                        SpikeLocalization.Tr($"VÀO TRẬN ({selectedStake:N0}", $"PLAY ({selectedStake:N0}"),
                        ")",
                        iconSizePx: 26f,
                        gapPx: 5f,
                        showDiamond: true);
                }
                else
                {
                    SpikeMetaVisualFactory.BindTextWithInlineDiamond(
                        enterArenaLabel,
                        SpikeLocalization.Tr($"CẦN {selectedStake:N0}", $"NEED {selectedStake:N0}"),
                        string.Empty,
                        iconSizePx: 26f,
                        gapPx: 5f,
                        showDiamond: true);
                }
            }
        }

        private void ApplyHiddenUnknownRivalPresentation(SpikeMetaDataService svc)
        {
            // Dramatic backlit studio-anime Mystery Challenger sprite: zero candidate identity/number leak, high-craft rim-lit silhouette
            if (rightRivalRig.characterImage != null)
            {
                Sprite mysterySp = SpikeMetaVisualFactory.LoadCachedResourceSprite("V3/Portraits/v3_pvp_mystery_challenger");
                if (mysterySp != null)
                {
                    rightRivalRig.characterImage.sprite = mysterySp;
                    rightRivalRig.characterImage.color = Color.white;
                    rightRivalRig.characterImage.rectTransform.localScale = Vector3.one;
                }
                else
                {
                    rightRivalRig.characterImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite("idle");
                    rightRivalRig.characterImage.color = new Color(0.06f, 0.07f, 0.10f, 0.95f);
                    rightRivalRig.characterImage.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                }
            }
            if (rightRivalRig.radialHalo != null)
            {
                rightRivalRig.radialHalo.gameObject.SetActive(true);
                rightRivalRig.radialHalo.color = new Color(0.50f, 0.54f, 0.62f, 0.14f);
            }
            if (rightRivalRig.skylightBeam != null)
            {
                rightRivalRig.skylightBeam.gameObject.SetActive(false);
            }
            if (rightRivalRig.floorTapeLine != null)
            {
                rightRivalRig.floorTapeLine.gameObject.SetActive(false);
            }
            if (rightRivalRig.groundShadow != null)
            {
                rightRivalRig.groundShadow.gameObject.SetActive(true);
            }
            if (rightRivalRig.watermarkText != null)
            {
                rightRivalRig.watermarkText.gameObject.SetActive(true);
                rightRivalRig.watermarkText.text = "?";
                rightRivalRig.watermarkText.color = new Color(0.86f, 0.89f, 0.94f, 0.12f);
            }

            // Neutral "?" badge (uses SerializedRarityBadge's built-in mystery charcoal styling)
            p2RarityBadge.Bind(svc.BaseData, "?");

            if (p2NameText != null)
            {
                p2NameText.text = SpikeLocalization.Tr("ĐỐI THỦ BÍ ẨN", "UNKNOWN RIVAL");
                p2NameText.color = SpikeMetaVisualFactory.TextPrimary;
                RectTransform p2NameRt = p2NameText.rectTransform;
                p2NameRt.offsetMin = new Vector2(22f, p2NameRt.offsetMin.y);
            }

            if (p2MetaText != null)
            {
                p2MetaText.text = SpikeLocalization.Tr("ẨN TRƯỚC KHI GHÉP TRẬN  ·  TỔNG ???", "HIDDEN UNTIL MATCHMAKING  ·  OVR ???");
                p2MetaText.color = SpikeMetaVisualFactory.TextMuted;
                p2MetaText.horizontalOverflow = HorizontalWrapMode.Wrap;
                p2MetaText.verticalOverflow = VerticalWrapMode.Truncate;
                p2MetaText.resizeTextForBestFit = true;
                p2MetaText.resizeTextMinSize = 14;
                p2MetaText.resizeTextMaxSize = 21;
                RectTransform p2MetaRt = p2MetaText.rectTransform;
                p2MetaRt.offsetMin = new Vector2(22f, p2MetaRt.offsetMin.y);
            }

            if (rivalIndexLabel != null)
            {
                rivalIndexLabel.text = "VS";
            }
        }

        private void EnsureModeClaritySubtitle()
        {
            if (modeSubtitlePillRoot == null)
            {
                Canvas parentCanvas = GetComponentInParent<Canvas>();
                Transform host = parentCanvas != null ? parentCanvas.transform : transform;
                if (host == null) return;

                Image pill = SpikeMetaVisualFactory.CreateFramedPanel(
                    "PvPModeClaritySubtitle",
                    host,
                    SpikeMetaVisualFactory.PanelModal96,
                    SpikeMetaVisualFactory.Gold,
                    out Image borderImg);
                pill.raycastTarget = false;
                if (borderImg != null) borderImg.raycastTarget = false;

                LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;

                modeSubtitlePillRoot = pill.rectTransform;
                modeSubtitlePillRoot.anchorMin = new Vector2(0.5f, 1f);
                modeSubtitlePillRoot.anchorMax = new Vector2(0.5f, 1f);
                modeSubtitlePillRoot.pivot = new Vector2(0.5f, 1f);
                modeSubtitlePillRoot.anchoredPosition = new Vector2(0f, -96f);
                modeSubtitlePillRoot.sizeDelta = new Vector2(360f, 34f);

                string localizedModeSubtitle = SpikeLocalization.Tr("ĐẤU CƯỢC • VS AI", ModeClaritySubtitle);
                modeSubtitleText = SpikeMetaVisualFactory.CreateText(
                    "Label",
                    modeSubtitlePillRoot,
                    localizedModeSubtitle,
                    16,
                    FontStyle.Bold,
                    SpikeMetaVisualFactory.Gold,
                    TextAnchor.MiddleCenter,
                    exactSize: true);
                modeSubtitleText.raycastTarget = false;
                modeSubtitleText.resizeTextForBestFit = true;
                modeSubtitleText.resizeTextMinSize = 12;
                modeSubtitleText.resizeTextMaxSize = 16;
                modeSubtitleText.rectTransform.anchorMin = Vector2.zero;
                modeSubtitleText.rectTransform.anchorMax = Vector2.one;
                modeSubtitleText.rectTransform.offsetMin = new Vector2(12f, 2f);
                modeSubtitleText.rectTransform.offsetMax = new Vector2(-12f, -2f);
            }

            string targetSubtitle = SpikeLocalization.Tr("ĐẤU CƯỢC • VS AI", ModeClaritySubtitle);
            if (modeSubtitleText != null && !string.Equals(modeSubtitleText.text, targetSubtitle, StringComparison.Ordinal))
            {
                modeSubtitleText.text = targetSubtitle;
            }
        }

        // Legacy persistent UnityEvent methods retained as safe no-ops so serialized scene references never break
        public void OnClickRollRivalDice()
        {
            // Manual dice selection is disabled in the reworked matchmaking lifecycle.
        }

        public void OnClickPrevRival()
        {
            // Manual rival navigation is disabled in the reworked matchmaking lifecycle.
        }

        public void OnClickNextRival()
        {
            // Manual rival navigation is disabled in the reworked matchmaking lifecycle.
        }

        public void OnSelectStakeAmount(int stake)
        {
            if (IsMatchmakingLocked) return;

            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            MatchRulesConfig rules = svc?.BaseData?.matchRules ?? new MatchRulesConfig();
            int clampedStake = Mathf.Clamp(stake, rules.pvpMinStake, rules.pvpMaxStake);

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStake = clampedStake;

            // Associate with existing candidate without regenerating prepared candidates
            if (!preparedCandidatesByStake.ContainsKey(selectedStake) && !candidatesConsumed && svc != null)
            {
                int cursor = selectedRivalIndex;
                preparedCandidatesByStake[selectedStake] = GenerateSingleRandomRivalCandidate(svc, selectedStake, ref cursor);
            }

            SyncSelectedCandidateIndexOnly();
            if (Application.isPlaying)
            {
                SpikePreMatchPresentationCoordinator.EnsureInstance().NotifyLobbyState(PreMatchFlowState.WagerSelected);
            }
            Refresh();
        }

        public void OnClickDecreaseStake()
        {
            if (IsMatchmakingLocked) return;
            if (activeWagerTiers.Count > 0)
            {
                int curIdx = activeWagerTiers.IndexOf(selectedStake);
                int nextIdx = curIdx > 0 ? curIdx - 1 : 0;
                OnSelectStakeAmount(activeWagerTiers[nextIdx]);
                return;
            }
            OnSelectStakeAmount(selectedStake - 1);
        }

        public void OnClickIncreaseStake()
        {
            if (IsMatchmakingLocked) return;
            if (activeWagerTiers.Count > 0)
            {
                int curIdx = activeWagerTiers.IndexOf(selectedStake);
                int nextIdx = (curIdx >= 0 && curIdx + 1 < activeWagerTiers.Count) ? curIdx + 1 : activeWagerTiers.Count - 1;
                OnSelectStakeAmount(activeWagerTiers[nextIdx]);
                return;
            }
            OnSelectStakeAmount(selectedStake + 1);
        }

        public void OnClickEnterArena()
        {
            if (isRollingDice || IsMatchmakingLocked) return;

            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            // Every new match-search attempt must use freshly prepared opponent data (never reuse consumed data)
            if (candidatesConsumed || preparedCandidatesByStake.Count == 0)
            {
                PrepareWagerCandidatesOnArenaEnter();
            }

            if (!preparedCandidatesByStake.TryGetValue(selectedStake, out PvpWagerCandidate lockedCandidate))
            {
                int cursor = selectedRivalIndex;
                lockedCandidate = GenerateSingleRandomRivalCandidate(svc, selectedStake, ref cursor);
                preparedCandidatesByStake[selectedStake] = lockedCandidate;
            }

            // Validate wager & balance and commit escrow EXACTLY ONCE via existing economy contract
            if (!SpikeMetaSession.TryConfigureAndStakePvPMatch(svc, lockedCandidate.rivalId, selectedStake, out string err))
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    SpikeLocalization.Tr("THIẾU KIM CƯƠNG", "NEED DIAMONDS"),
                    SpikeLocalization.Tr(
                        $"{err}\nHoàn thành 3★ các màn PvE (+1 Kim Cương) để nhận thêm!",
                        $"{err}\nWin 3★ PvE stages (+1 Diamond) to earn Diamonds!"),
                    SpikeLocalization.Tr("CHƠI PVE", "PLAY PVE"),
                    () =>
                    {
                        if (router != null) router.OpenPvECampaign();
                        else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PvECampaignSceneName, true, true);
                    });
                return;
            }

            isMatchmakingLocked = true;
            candidatesConsumed = true;
            lastConsumedRivalId = lockedCandidate.rivalId;
            lastConsumedStake = selectedStake;
            selectedRivalIndex = lockedCandidate.rivalPoolIndex;

            Refresh();
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);

            if (SpikeSceneSlideTransition.ShouldUseImmediateFastPath())
            {
                SpikeMetaSession.LoadGameplayScene();
                return;
            }

            SpikePreMatchPresentationCoordinator coordinator = SpikePreMatchPresentationCoordinator.EnsureInstance();
            coordinator.RecordMatchValidated();

            PreMatchLockedContext lockedContext = BuildLockedPvPContext(svc, in lockedCandidate);
            if (!coordinator.BeginPvPSequence(lockedContext, svc.BaseData))
            {
                isMatchmakingLocked = false;
                Refresh();
            }
        }

        private static PreMatchLockedContext BuildLockedPvPContext(SpikeMetaDataService svc, in PvpWagerCandidate candidate)
        {
            OwnedCharacterData p1Owned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData p1Base = svc.GetEquippedBaseCharacter();
            CharacterVisualProfile p1Profile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, p1Base);

            string p1Id = p1Base != null ? p1Base.id : SpikeMetaSession.PlayerCharacterId;
            string p1Name = p1Base != null ? p1Base.name : SpikeMetaSession.PlayerName;
            string p1Rarity = p1Base != null ? p1Base.rarity : SpikeMetaSession.PlayerRarity;
            int p1Level = p1Owned != null ? p1Owned.level : 1;
            Color p1RarColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, p1Rarity);

            return new PreMatchLockedContext(
                mode: MetaMatchMode.PvP,
                targetCourtSceneName: SpikeMetaSession.ActiveCourtSceneName,
                environmentName: SpikeMetaSession.Environment,
                stageId: null,
                stageNumber: 0,
                pvpWagerDiamonds: candidate.stakeDiamonds,
                pvpRivalId: candidate.rivalId,
                pvpRivalPoolIndex: candidate.rivalPoolIndex,
                playerCharacterId: p1Id,
                playerName: p1Name,
                playerRarity: p1Rarity,
                playerClassCode: p1Profile.classCode,
                playerClassFullLabel: p1Profile.classFullLabel,
                playerJerseyTag: p1Profile.jerseyTag,
                playerLevel: p1Level,
                playerStats: SpikeMetaSession.PlayerStats,
                playerPortraitSprite: p1Profile.portraitSprite,
                playerRarityColor: p1RarColor,
                opponentId: candidate.rivalId,
                opponentName: SpikeMetaSession.OpponentName,
                opponentRarity: SpikeMetaSession.OpponentRarity,
                opponentClassCode: candidate.classCode,
                opponentClassFullLabel: candidate.classFullLabel,
                opponentJerseyTag: candidate.jerseyTag,
                opponentLevel: 0,
                opponentStats: SpikeMetaSession.OpponentStats,
                opponentPortraitSprite: candidate.portraitSprite,
                opponentRarityColor: candidate.rarityColor);
        }
    }
}
