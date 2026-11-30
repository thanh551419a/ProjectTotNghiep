using System;
using System.Collections.Generic;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    // =========================================================================
    // 5A. PLAYER MANAGEMENT SCENE PRESENTER — v0.2.0 4-COLUMN OWNED CARD GRID
    //     (Assets/Scenes/PlayerManagement.unity)
    //     Shows ONLY owned athletes in a crisp 4-column card grid (Rank, Active/BT/Class,
    //     centered sprite, separated Left "Class · LV" & Right "OVR xxx").
    //     Tapping any card opens PlayerUpgrade.unity (Scene 5B)!
    // =========================================================================
    [Serializable]
    public struct RosterDeckCardRefs
    {
        public Button button;
        public Image background;
        public Image border;
        public Image poseThumb;
        public SerializedRarityBadge rarityBadge;
        public Image rightPillBg;
        public Image rightPillBorder;
        public Text rightPillText;
        public Text nameText;
        public Text subTagText;
        public Text ovrText;
    }

    [DisallowMultipleComponent]
    public sealed class PlayerManagementScenePresenter : MonoBehaviour
    {
        public const int ColumnsPerRow = 4;
        public const float CardRowPitch = 304f;

        [Header("Scene & Header")]
        [SerializeField] private SpikeSceneRouter router;
        [SerializeField] private Image arenaBackdropImage;
        [SerializeField] private Text ownedCountBadgeText;
        [SerializeField] private Button scoutNewBtn;
        [SerializeField] private RectTransform scrollContentRect;

        [Header("4-Column Owned Athlete Grid (Up to 18 Catalog Slots)")]
        [SerializeField] private RosterDeckCardRefs[] ownedCards = new RosterDeckCardRefs[18];

        private readonly List<CharacterBaseData> displayedOwnedList = new List<CharacterBaseData>(18);
        private SpikeMetaDataService subscribedService;

        public Button ScoutNewBtn => scoutNewBtn;
        public RosterDeckCardRefs[] OwnedCards => ownedCards;

        public void AssignEditorReferences(
            SpikeSceneRouter sceneRouter,
            Image arenaBg,
            Text ownedBadgeTxt,
            Button scoutBtn,
            RectTransform contentRt,
            RosterDeckCardRefs[] cards)
        {
            router = sceneRouter;
            arenaBackdropImage = arenaBg;
            ownedCountBadgeText = ownedBadgeTxt;
            scoutNewBtn = scoutBtn;
            scrollContentRect = contentRt;
            ownedCards = cards;
        }

        private void OnEnable()
        {
            subscribedService = SpikeMetaDataService.Instance;
            subscribedService.EnsureInitialized();
            subscribedService.OnPlayerDataChanged -= Refresh;
            subscribedService.OnPlayerDataChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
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

            if (arenaBackdropImage != null)
            {
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetArenaSprite("Gym");
            }

            string equippedId = svc.PlayerData.equippedCharacterId;
            displayedOwnedList.Clear();

            List<CharacterBaseData> catalog = svc.BaseData.characters;
            if (catalog != null)
            {
                for (int i = 0; i < catalog.Count; i++)
                {
                    CharacterBaseData cb = catalog[i];
                    if (cb != null && svc.IsCharacterOwned(cb.id))
                    {
                        displayedOwnedList.Add(cb);
                    }
                }
            }

            // Sort: Active starter first, then descending rarity, then descending OVR
            displayedOwnedList.Sort((a, b) =>
            {
                bool aEq = string.Equals(a.id, equippedId, StringComparison.Ordinal);
                bool bEq = string.Equals(b.id, equippedId, StringComparison.Ordinal);
                if (aEq != bEq) return aEq ? -1 : 1;

                int rCmp = svc.BaseData.GetRaritySortOrder(b.rarity).CompareTo(svc.BaseData.GetRaritySortOrder(a.rarity));
                if (rCmp != 0) return rCmp;

                int ovrA = svc.GetOwnedCharacter(a.id)?.Overall ?? a.BaseOverall;
                int ovrB = svc.GetOwnedCharacter(b.id)?.Overall ?? b.BaseOverall;
                return ovrB.CompareTo(ovrA);
            });

            if (ownedCountBadgeText != null)
            {
                ownedCountBadgeText.text = $"{displayedOwnedList.Count} OWNED";
            }

            int rowCount = Mathf.Max(1, Mathf.CeilToInt(displayedOwnedList.Count / (float)ColumnsPerRow));
            if (scrollContentRect != null)
            {
                scrollContentRect.sizeDelta = new Vector2(0f, rowCount * CardRowPitch + 16f);
            }

            for (int i = 0; i < ownedCards.Length; i++)
            {
                RosterDeckCardRefs card = ownedCards[i];
                if (card.button == null) continue;

                if (i >= displayedOwnedList.Count)
                {
                    card.button.gameObject.SetActive(false);
                    continue;
                }

                card.button.gameObject.SetActive(true);
                CharacterBaseData cb = displayedOwnedList[i];
                OwnedCharacterData owned = svc.GetOwnedCharacter(cb.id);
                bool isEq = string.Equals(cb.id, equippedId, StringComparison.Ordinal);
                Color tierColor = SpikeMetaVisualFactory.ResolveRarityColor(svc.BaseData, cb.rarity);

                if (card.background != null)
                {
                    card.background.color = isEq
                        ? new Color(0.17f, 0.14f, 0.07f, 0.95f)
                        : SpikeMetaVisualFactory.PanelCharcoalDeep;
                }
                if (card.border != null)
                {
                    card.border.color = isEq ? SpikeMetaVisualFactory.Gold : new Color(tierColor.r, tierColor.g, tierColor.b, 0.65f);
                }
                if (card.poseThumb != null)
                {
                    card.poseThumb.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(cb.spritePose);
                    card.poseThumb.color = Color.white;
                }

                card.rarityBadge.Bind(svc.BaseData, cb.rarity);

                // Top-Right Pill: ★ ACTIVE | BT +n | WS/MB/Se
                int bt = owned != null ? owned.breakthroughTier : 0;
                if (isEq)
                {
                    if (card.rightPillBg != null) card.rightPillBg.color = new Color(0.28f, 0.21f, 0.08f, 0.94f);
                    if (card.rightPillBorder != null) card.rightPillBorder.color = SpikeMetaVisualFactory.Gold;
                    if (card.rightPillText != null)
                    {
                        card.rightPillText.text = "★ ACTIVE";
                        card.rightPillText.color = SpikeMetaVisualFactory.Gold;
                    }
                }
                else if (bt > 0)
                {
                    if (card.rightPillBg != null) card.rightPillBg.color = new Color(0.08f, 0.24f, 0.16f, 0.94f);
                    if (card.rightPillBorder != null) card.rightPillBorder.color = SpikeMetaVisualFactory.Emerald;
                    if (card.rightPillText != null)
                    {
                        card.rightPillText.text = $"BT +{bt}";
                        card.rightPillText.color = SpikeMetaVisualFactory.Emerald;
                    }
                }
                else
                {
                    if (card.rightPillBg != null) card.rightPillBg.color = new Color(1f, 1f, 1f, 0.07f);
                    if (card.rightPillBorder != null) card.rightPillBorder.color = SpikeMetaVisualFactory.HairlineStrong;
                    if (card.rightPillText != null)
                    {
                        card.rightPillText.text = cb.DisplayClassCode;
                        card.rightPillText.color = SpikeMetaVisualFactory.TextSecondary;
                    }
                }

                if (card.nameText != null) card.nameText.text = cb.name;
                int lv = owned != null ? owned.level : 1;
                int ovr = owned != null ? owned.Overall : cb.BaseOverall;
                if (card.subTagText != null)
                {
                    card.subTagText.text = $"{cb.DisplayClassCode} · LV.{lv}";
                    card.subTagText.color = SpikeMetaVisualFactory.TextSecondary;
                }
                if (card.ovrText != null)
                {
                    card.ovrText.text = $"OVR {ovr}";
                    card.ovrText.color = tierColor;
                }
            }
        }

        // Persistent UnityEvent Methods
        public void OnSelectOwnedAthleteIndex(int index)
        {
            if (index < 0 || index >= displayedOwnedList.Count) return;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            string charId = displayedOwnedList[index].id;
            SpikeMetaSession.SelectedCharacterId = charId;
            if (router != null) router.OpenPlayerUpgradeForCharacter(charId);
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.PlayerUpgradeSceneName, true, true);
        }

        public void OnClickOpenScoutNew()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
            if (router != null) router.OpenShopScouting();
            else SpikeSceneRouter.NavigateToScene(SpikeMetaSession.ShopScoutingSceneName, true, true);
        }
    }
}
