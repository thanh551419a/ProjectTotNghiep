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
                EnsureRosterScrollIndicator(scrollContentRect, rowCount > 2);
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
                EnsureCardVisualOverlays(ref card);
                ownedCards[i] = card;

                CharacterBaseData cb = displayedOwnedList[i];
                OwnedCharacterData owned = svc.GetOwnedCharacter(cb.id);
                bool isEq = string.Equals(cb.id, equippedId, StringComparison.Ordinal);
                Color poolRarityColor = SpikeMetaVisualFactory.ResolveAthletePoolRarityColor(cb.rarity);
                CharacterVisualProfile cardProfile = SpikeMetaVisualFactory.ResolveCharacterVisualProfile(svc.BaseData, cb);

                if (card.background != null)
                {
                    card.background.sprite = SpikeMetaVisualFactory.GetFiniAbsCardSprite();
                    card.background.type = Image.Type.Sliced;
                    card.background.color = Color.white;
                }
                if (card.border != null)
                {
                    Color rim = isEq ? SpikeMetaVisualFactory.GoldBright : cardProfile.rarityColor;
                    SpikeMetaVisualFactory.ApplyHollowCardBorder(
                        card.border,
                        new Color(rim.r, rim.g, rim.b, isEq ? 0.96f : 0.42f));
                }
                if (card.rarityBadge.background != null)
                {
                    card.rarityBadge.Bind(svc.BaseData, cb.rarity);
                }
                if (card.poseThumb != null)
                {
                    card.poseThumb.sprite = cardProfile.portraitSprite;
                    card.poseThumb.color = cardProfile.spriteAtmosphereTint;
                    card.poseThumb.rectTransform.anchorMin = new Vector2(0.11f, 0.28f);
                    card.poseThumb.rectTransform.anchorMax = new Vector2(0.89f, 0.84f);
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
                        ? SpikeMetaVisualFactory.GoldBright
                        : (isD ? new Color32(186, 193, 204, 255) : SpikeMetaVisualFactory.TextPrimary);
                }

                int lv = owned != null ? owned.level : 1;
                int ovr = owned != null ? owned.Overall : cb.BaseOverall;
                if (card.subTagText != null && card.subTagText.gameObject.activeSelf)
                {
                    card.subTagText.text = $"{cardProfile.classCode} · LV.{lv:00}";
                }
                if (card.ovrText != null && card.ovrText.gameObject.activeSelf)
                {
                    card.ovrText.text = $"LV.{lv:00}  ·  <color=#F0B64C>OVR {ovr}</color>";
                }

                if (card.nameText != null)
                {
                    card.nameText.text = cb.name;
                    card.nameText.color = isEq ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextPrimary;
                }
            }
        }

        private static void EnsureCardVisualOverlays(ref RosterDeckCardRefs card)
        {
            Transform host = card.background != null ? card.background.transform : card.button.transform;
            if (host == null) return;

            if (card.border == null)
            {
                Transform existingBorder = host.Find("HollowCardBorder");
                if (existingBorder != null)
                {
                    card.border = existingBorder.GetComponent<Image>();
                }
                else
                {
                    card.border = SpikeMetaVisualFactory.CreateImage(
                        "HollowCardBorder",
                        host,
                        SpikeMetaVisualFactory.GetHairlineBorderSprite(),
                        Color.white,
                        raycastTarget: false);
                    card.border.type = Image.Type.Sliced;
                    SpikeMetaVisualFactory.StretchFull(card.border.rectTransform);
                }
            }

            if (card.rarityBadge.background == null)
            {
                Transform existingRar = host.Find("CardRarityBadge");
                if (existingRar != null)
                {
                    card.rarityBadge = new SerializedRarityBadge
                    {
                        background = existingRar.GetComponent<Image>(),
                        border = existingRar.Find("Border") != null ? existingRar.Find("Border").GetComponent<Image>() : null,
                        label = existingRar.GetComponentInChildren<Text>(true)
                    };
                }
                else
                {
                    var w = new RarityBadgeWidget(host, "CardRarityBadge", new Vector2(44f, 44f), 22);
                    RectTransform badgeRt = w.Background.rectTransform;
                    badgeRt.anchorMin = new Vector2(0f, 1f);
                    badgeRt.anchorMax = new Vector2(0f, 1f);
                    badgeRt.pivot = new Vector2(0f, 1f);
                    badgeRt.anchoredPosition = new Vector2(14f, -14f);
                    card.rarityBadge = new SerializedRarityBadge
                    {
                        background = w.Background,
                        border = w.Border,
                        label = w.Label
                    };
                }
            }

            if (card.positionTagText != null)
            {
                RectTransform posRt = card.positionTagText.rectTransform;
                posRt.anchorMin = new Vector2(0f, 0.78f);
                posRt.anchorMax = new Vector2(0.68f, 1f);
                posRt.offsetMin = new Vector2(66f, 0f);
                posRt.offsetMax = new Vector2(0f, -16f);
                card.positionTagText.resizeTextForBestFit = true;
                card.positionTagText.resizeTextMinSize = 17;
                card.positionTagText.resizeTextMaxSize = 26;
            }

            if (card.ovrText == null)
            {
                Transform existingPill = host.Find("OvrMetaStrip");
                if (existingPill != null)
                {
                    card.ovrText = existingPill.GetComponentInChildren<Text>(true);
                }
                else
                {
                    Image strip = SpikeMetaVisualFactory.CreateImage(
                        "OvrMetaStrip",
                        host,
                        SpikeMetaVisualFactory.GetRoundedFillSprite(),
                        new Color(0.045f, 0.055f, 0.072f, 0.90f),
                        raycastTarget: false);
                    strip.type = Image.Type.Sliced;
                    strip.rectTransform.anchorMin = new Vector2(0.06f, 0.21f);
                    strip.rectTransform.anchorMax = new Vector2(0.94f, 0.305f);
                    strip.rectTransform.offsetMin = Vector2.zero;
                    strip.rectTransform.offsetMax = Vector2.zero;

                    Text ovrTxt = SpikeMetaVisualFactory.CreateText(
                        "OvrLabel",
                        strip.transform,
                        "LV.01 · OVR 120",
                        19,
                        FontStyle.Bold,
                        SpikeMetaVisualFactory.TextSecondary,
                        TextAnchor.MiddleCenter,
                        exactSize: true);
                    ovrTxt.resizeTextForBestFit = true;
                    ovrTxt.resizeTextMinSize = 14;
                    ovrTxt.resizeTextMaxSize = 19;
                    SpikeMetaVisualFactory.StretchFull(ovrTxt.rectTransform, 4f);
                    card.ovrText = ovrTxt;
                }
            }

            if (card.border != null)
            {
                card.border.transform.SetAsLastSibling();
            }
        }

        private static void EnsureRosterScrollIndicator(RectTransform contentRt, bool needsScroll)
        {
            if (contentRt == null) return;
            ScrollRect sr = contentRt.GetComponentInParent<ScrollRect>();
            if (sr == null) return;

            Scrollbar bar = sr.verticalScrollbar;
            if (bar == null)
            {
                Transform existing = sr.transform.Find("NightTicketVerticalScrollbar");
                if (existing != null)
                {
                    bar = existing.GetComponent<Scrollbar>();
                }
                else
                {
                    Image track = SpikeMetaVisualFactory.CreateImage(
                        "NightTicketVerticalScrollbar",
                        sr.transform,
                        SpikeMetaVisualFactory.GetRoundedFillSprite(),
                        new Color(1f, 1f, 1f, 0.08f),
                        raycastTarget: true);
                    track.type = Image.Type.Sliced;
                    RectTransform trackRt = track.rectTransform;
                    trackRt.anchorMin = new Vector2(1f, 0f);
                    trackRt.anchorMax = new Vector2(1f, 1f);
                    trackRt.pivot = new Vector2(1f, 0.5f);
                    trackRt.sizeDelta = new Vector2(6f, 0f);
                    trackRt.offsetMin = new Vector2(-8f, 8f);
                    trackRt.offsetMax = new Vector2(-2f, -8f);

                    RectTransform slideArea = SpikeMetaVisualFactory.CreateStretchRect("SlidingArea", trackRt);
                    Image handle = SpikeMetaVisualFactory.CreateImage(
                        "Handle",
                        slideArea,
                        SpikeMetaVisualFactory.GetRoundedFillSprite(),
                        new Color(0.941f, 0.714f, 0.298f, 0.72f),
                        raycastTarget: true);
                    handle.type = Image.Type.Sliced;
                    SpikeMetaVisualFactory.StretchFull(handle.rectTransform);

                    bar = track.gameObject.AddComponent<Scrollbar>();
                    bar.direction = Scrollbar.Direction.BottomToTop;
                    bar.handleRect = handle.rectTransform;
                    bar.targetGraphic = handle;
                }
                sr.verticalScrollbar = bar;
                sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }

            if (bar != null)
            {
                bar.gameObject.SetActive(needsScroll);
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
