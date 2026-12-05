using System;
using System.Collections;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 3. PvP ARENA SCENE PRESENTER — v0.2.0 OPEN 1V1 DUEL + DICE ROLL
    //    (Assets/Scenes/PvPArena.unity)
    //    Open Court Face-Off + Decelerating Dice Roll (0px Shift) + 3/5/8/10 Stake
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
            if (leftFill != null)
            {
                leftFill.color = SpikeMetaVisualFactory.Gold;
                leftFill.rectTransform.anchorMax = new Vector2(p1Ratio, 1f);
            }
            if (rightFill != null)
            {
                rightFill.color = SpikeMetaVisualFactory.CinnabarRival;
                rightFill.rectTransform.anchorMin = new Vector2(p1Ratio, 0f);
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

    [DisallowMultipleComponent]
    public sealed class PvPArenaScenePresenter : MonoBehaviour
    {
        [Header("Core & Stage Rigs")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private SerializedCharacterStageRig leftPlayerRig;
        [SerializeField] private SerializedCharacterStageRig rightRivalRig;

        [Header("Player 1 Card")]
        [SerializeField] private SerializedRarityBadge p1RarityBadge;
        [SerializeField] private Text p1NameText;
        [SerializeField] private Text p1MetaText;

        [Header("Player 2 Rival Card & Dice Roll")]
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

        private int selectedRivalIndex;
        private int selectedStake = 3;
        private bool isRollingDice;
        private Coroutine diceRollCoroutine;
        private SpikeMetaDataService subscribedService;

        public Button RollRivalDiceBtn => rollRivalDiceBtn;
        public Button PrevRivalBtn => prevRivalBtn;
        public Button NextRivalBtn => nextRivalBtn;
        public WagerChipRefs[] WagerChips => wagerChips;
        public Button StakeMinusBtn => stakeMinusBtn;
        public Button StakePlusBtn => stakePlusBtn;
        public Button EnterArenaBtn => enterArenaBtn;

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
        }

        private void OnEnable()
        {
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;
            isRollingDice = false;
            if (rollDiceIconRect != null) rollDiceIconRect.localRotation = Quaternion.identity;
            Refresh();
        }

        private void OnDisable()
        {
            if (diceRollCoroutine != null)
            {
                StopCoroutine(diceRollCoroutine);
                diceRollCoroutine = null;
            }
            isRollingDice = false;
            if (rollDiceIconRect != null) rollDiceIconRect.localRotation = Quaternion.identity;

            if (subscribedService != null)
            {
                subscribedService.OnPlayerDataChanged -= Refresh;
                subscribedService = null;
            }
        }

        public void Refresh()
        {
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();

            MatchRulesConfig rules = svc.BaseData.matchRules ?? new MatchRulesConfig();
            selectedStake = Mathf.Clamp(selectedStake, rules.pvpMinStake, rules.pvpMaxStake);

            OwnedCharacterData p1Owned = svc.GetEquippedOwnedCharacter();
            CharacterBaseData p1Base = svc.GetEquippedBaseCharacter();

            List<PvpRivalData> rivals = svc.BaseData.pvpRivals;
            int rivalCount = rivals != null ? rivals.Count : 0;
            selectedRivalIndex = rivalCount > 0 ? ((selectedRivalIndex % rivalCount) + rivalCount) % rivalCount : 0;
            PvpRivalData rival = rivalCount > 0 ? rivals[selectedRivalIndex] : null;

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniPvPDuelBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            if (p1Base != null && p1Owned != null)
            {
                if (leftPlayerRig.characterImage != null)
                {
                    leftPlayerRig.characterImage.sprite = SpikeMetaVisualFactory.GetFiniHeroSpotlightSprite();
                    leftPlayerRig.characterImage.color = Color.white;
                    leftPlayerRig.characterImage.rectTransform.localScale = Vector3.one;
                }
                if (leftPlayerRig.watermarkText != null) leftPlayerRig.watermarkText.gameObject.SetActive(false);
                if (leftPlayerRig.skylightBeam != null) leftPlayerRig.skylightBeam.gameObject.SetActive(false);
                if (leftPlayerRig.floorTapeLine != null) leftPlayerRig.floorTapeLine.gameObject.SetActive(false);
                if (leftPlayerRig.groundShadow != null) leftPlayerRig.groundShadow.gameObject.SetActive(false);
                if (leftPlayerRig.radialHalo != null) leftPlayerRig.radialHalo.color = new Color(0.95f, 0.78f, 0.42f, 0.14f);

                p1RarityBadge.Bind(svc.BaseData, p1Base.rarity);
                if (p1NameText != null) p1NameText.text = $"{p1Base.name.ToUpperInvariant()} #{p1Base.jerseyNumber:00}";
                if (p1MetaText != null) p1MetaText.text = $"{p1Base.DisplayClassCode}  ·  LV.{p1Owned.level:00}  ·  <color=#E5A93C>OVR {p1Owned.Overall}</color>";
            }

            CharacterSimStats rStats = rival != null
                ? rival.GetScaledStats(selectedStake, rules.pvpMinStake)
                : new CharacterSimStats(135, 130, 135, 140);

            if (rival != null)
            {
                if (rightRivalRig.characterImage != null)
                {
                    rightRivalRig.characterImage.sprite = SpikeMetaVisualFactory.GetFiniRivalCinnabarSprite();
                    rightRivalRig.characterImage.color = Color.white;
                    rightRivalRig.characterImage.rectTransform.localScale = Vector3.one;
                }
                if (rightRivalRig.watermarkText != null) rightRivalRig.watermarkText.gameObject.SetActive(false);
                if (rightRivalRig.skylightBeam != null) rightRivalRig.skylightBeam.gameObject.SetActive(false);
                if (rightRivalRig.floorTapeLine != null) rightRivalRig.floorTapeLine.gameObject.SetActive(false);
                if (rightRivalRig.groundShadow != null) rightRivalRig.groundShadow.gameObject.SetActive(false);
                if (rightRivalRig.radialHalo != null) rightRivalRig.radialHalo.color = new Color(0.86f, 0.34f, 0.28f, 0.16f);

                p2RarityBadge.Bind(svc.BaseData, rival.rarity);
                if (p2NameText != null) p2NameText.text = $"{rival.name.ToUpperInvariant()} #{rival.jerseyNumber:00}";
                if (p2MetaText != null) p2MetaText.text = $"<color=#DE5A48>{rival.DisplayClassCode}  ·  OVR {rStats.Overall}</color>";
                if (rivalIndexLabel != null) rivalIndexLabel.text = "VS";
            }

            int pAtk = p1Owned != null ? p1Owned.attack : 120;
            int pDef = p1Owned != null ? p1Owned.defense : 110;
            int pSpd = p1Owned != null ? p1Owned.speed : 115;
            int pJmp = p1Owned != null ? p1Owned.jump : 120;

            h2hAtk.Bind("ATK", pAtk, Mathf.RoundToInt(rStats.attack));
            h2hDef.Bind("DEF", pDef, Mathf.RoundToInt(rStats.defense));
            h2hSpd.Bind("SPD", pSpd, Mathf.RoundToInt(rStats.speed));
            h2hJmp.Bind("JMP", pJmp, Mathf.RoundToInt(rStats.jump));

            for (int i = 0; i < wagerChips.Length; i++)
            {
                WagerChipRefs chip = wagerChips[i];
                bool active = chip.stakeAmount == selectedStake;
                if (chip.background != null)
                {
                    chip.background.type = Image.Type.Sliced;
                    chip.background.sprite = active
                        ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                        : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                    chip.background.color = Color.white;
                    chip.background.pixelsPerUnitMultiplier = active ? 1.75f : 1.55f;
                }
                if (chip.border != null)
                {
                    chip.border.color = new Color(1f, 1f, 1f, 0f);
                }
                if (chip.label != null)
                {
                    chip.label.color = active ? SpikeMetaVisualFactory.Gold : SpikeMetaVisualFactory.TextPrimary;
                }
            }

            int diamonds = svc.PlayerData.diamonds;
            bool canAfford = diamonds >= selectedStake;

            if (currentStakeText != null) currentStakeText.text = $"{selectedStake} ◆";
            if (winnerPotText != null) winnerPotText.text = $"POT <color=#E5A93C>{selectedStake * 2} ◆</color>";
            if (balanceStatusText != null)
            {
                balanceStatusText.text = canAfford
                    ? "2X REWARD"
                    : $"<color=#DE5A48>NEED {selectedStake} ◆</color>";
            }

            if (enterArenaBtn != null) enterArenaBtn.interactable = !isRollingDice;
            if (enterArenaBg != null)
            {
                enterArenaBg.sprite = canAfford
                    ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
                enterArenaBg.color = canAfford ? Color.white : new Color(0.82f, 0.36f, 0.32f, 0.92f);
            }
            if (enterArenaLabel != null)
            {
                enterArenaLabel.text = canAfford ? $"▶  PLAY ({selectedStake} ◆)" : $"NEED {selectedStake} ◆";
                enterArenaLabel.color = canAfford ? new Color32(24, 18, 10, 255) : Color.white;
            }
        }

        // Persistent UnityEvent Methods
        public void OnClickRollRivalDice()
        {
            if (isRollingDice) return;
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            int count = svc?.BaseData?.pvpRivals != null ? svc.BaseData.pvpRivals.Count : 0;
            if (count <= 1) return;

            if (!gameObject.activeInHierarchy || !Application.isPlaying)
            {
                selectedRivalIndex = (selectedRivalIndex + 1) % count;
                Refresh();
                return;
            }

            diceRollCoroutine = StartCoroutine(CoLotteryRollRival(count));
        }

        private IEnumerator CoLotteryRollRival(int rivalCount)
        {
            isRollingDice = true;
            Refresh();

            int steps = 9;
            int targetOffset = UnityEngine.Random.Range(1, rivalCount);
            int finalIdx = (selectedRivalIndex + targetOffset) % rivalCount;

            for (int s = 0; s < steps; s++)
            {
                selectedRivalIndex = (s == steps - 1) ? finalIdx : ((selectedRivalIndex + 1) % rivalCount);
                if (rollDiceIconRect != null)
                {
                    rollDiceIconRect.localRotation = Quaternion.Euler(0f, 0f, (s + 1) * -40f);
                }
                SpikeMetaAudioController.PlaySfx(s == steps - 1 ? MetaUiSfxKind.Primary : MetaUiSfxKind.Tap);
                Refresh();

                float waitSec = Mathf.Lerp(0.045f, 0.145f, s / (float)Mathf.Max(1, steps - 1));
                float elapsed = 0f;
                while (elapsed < waitSec)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (rollDiceIconRect != null) rollDiceIconRect.localRotation = Quaternion.identity;
            isRollingDice = false;
            diceRollCoroutine = null;
            Refresh();
        }

        public void OnClickPrevRival()
        {
            if (isRollingDice) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedRivalIndex--;
            Refresh();
        }

        public void OnClickNextRival()
        {
            if (isRollingDice) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedRivalIndex++;
            Refresh();
        }

        public void OnSelectStakeAmount(int stake)
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStake = stake;
            Refresh();
        }

        public void OnClickDecreaseStake()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStake--;
            Refresh();
        }

        public void OnClickIncreaseStake()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            selectedStake++;
            Refresh();
        }

        public void OnClickEnterArena()
        {
            if (isRollingDice) return;
            SpikeMetaDataService svc = subscribedService ?? SpikeMetaDataService.Instance;
            List<PvpRivalData> rivals = svc.BaseData.pvpRivals;
            string rivalId = (rivals != null && rivals.Count > 0) ? rivals[selectedRivalIndex].id : null;

            if (!SpikeMetaSession.TryConfigureAndStakePvPMatch(svc, rivalId, selectedStake, out string err))
            {
                SpikeSharedModalsPresenter.Instance?.ShowResourceWarning(
                    "NEED DIAMONDS",
                    $"{err}\nWin 3★ PvE stages (+1 ◆) to earn Diamonds!",
                    "PLAY PVE",
                    () =>
                    {
                        if (router != null) router.OpenPvECampaign();
                        else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PvECampaignSceneName, true, true);
                    });
                return;
            }

            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            SpikeMetaSession.LoadGameplayScene();
        }
    }
}
