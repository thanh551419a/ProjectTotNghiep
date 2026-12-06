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
        public SerializedCircularPoolRing poolRing;
        public Text positionTagText;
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
        public const int ColumnsPerRow = 5;
        public const float CardRowPitch = 342f;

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
                arenaBackdropImage.sprite = SpikeMetaVisualFactory.GetFiniPlayersBackdropSprite();
                arenaBackdropImage.color = Color.white;
            }

            string equippedId = svc.PlayerData.equippedCharacterId;
            displayedOwnedList.Clear();

            List<CharacterBaseData> catalog = svc.BaseData.characters;
            int totalCatalogCount = catalog != null ? catalog.Count : 18;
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

            // Sort: Active starter first, then descending rarity, then descending max pool / OVR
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
                ownedCountBadgeText.text = $"<color=#FCFAF5>{displayedOwnedList.Count}</color> <color=#9BA3B0>/ {totalCatalogCount} OWNED</color>";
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
                Color poolRarityColor = SpikeMetaVisualFactory.ResolveAthletePoolRarityColor(cb.rarity);
                CharacterVisualProfile cardProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, cb);

                if (card.background != null)
                {
                    card.background.sprite = isEq
                        ? SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite()
                        : SpikeMetaVisualFactory.GetFiniAbsCardSprite();
                    card.background.type = Image.Type.Sliced;
                    card.background.color = Color.white;
                }
                if (card.border != null)
                {
                    card.border.color = new Color(
                        cardProfile.rarityColor.r,
                        cardProfile.rarityColor.g,
                        cardProfile.rarityColor.b,
                        isEq ? 0.65f : 0.28f);
                }
                if (card.rarityBadge.background != null)
                {
                    card.rarityBadge.Bind(svc.BaseData, cb.rarity);
                }
                if (card.poseThumb != null)
                {
                    card.poseThumb.sprite = cardProfile.portraitSprite;
                    card.poseThumb.color = cardProfile.spriteAtmosphereTint;
                    SpikeMetaVisualFactory.EnsureBacklitPortraitAura(
                        card.poseThumb,
                        cardProfile.spotlightAuraColor,
                        isEq ? 0.34f : 0.20f);
                }

                int maxPool = svc.GetMaxUpgradePointPool(cb);
                int spentPts = owned != null ? owned.SpentUpgradePoints : 0;
                card.poolRing.BindPool(spentPts, maxPool, poolRarityColor, 0);

                if (card.positionTagText != null)
                {
                    card.positionTagText.text = isEq
                        ? $"★ {cardProfile.classCode} {cardProfile.jerseyTag}"
                        : $"{cardProfile.classCode} {cardProfile.jerseyTag}";
                    bool isD = !string.IsNullOrEmpty(cb.rarity) && cb.rarity.StartsWith("D", StringComparison.OrdinalIgnoreCase);
                    card.positionTagText.color = isEq
                        ? SpikeMetaVisualFactory.Gold
                        : (isD ? new Color32(156, 163, 174, 255) : SpikeMetaVisualFactory.TextPrimary);
                }

                if (card.subTagText != null && card.subTagText.gameObject.activeSelf)
                {
                    int lv = owned != null ? owned.level : 1;
                    card.subTagText.text = $"{cardProfile.classCode} · LV.{lv:00}";
                }
                if (card.ovrText != null && card.ovrText.gameObject.activeSelf)
                {
                    int ovr = owned != null ? owned.Overall : cb.BaseOverall;
                    card.ovrText.text = $"OVR {ovr}";
                }

                if (card.nameText != null)
                {
                    card.nameText.text = cb.name;
                    card.nameText.color = isEq ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextPrimary;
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
