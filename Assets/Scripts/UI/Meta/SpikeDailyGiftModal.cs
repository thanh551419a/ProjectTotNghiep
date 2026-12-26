using System;
using Spike.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// Night Ticket Daily Gift modal on MainMenu:
    /// - Grants +1,000 Diamonds, +10,000 Gold, +10,000 EXP per local calendar day ("last_Recieve_Gift"),
    ///   with 30-day cycle reset and milestone Breakthrough Stone bonuses (Day 3/7/14/21/30).
    /// - Displays the developer's thank-you note and a direct "Comment on Google Play" CTA.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeDailyGiftModal : MonoBehaviour, IMetaEscapeHandler
    {
        public static string AuthorThankYouMessage => SpikeLocalization.Tr(
            "Cảm ơn bạn đã trải nghiệm Volley Ace 2D! Đây là dự án đầu tay của mình — nếu bạn có góp ý hoặc gặp lỗi nào, hãy để lại đánh giá trên Google Play nhé. Mình luôn đọc và trân trọng từng phản hồi!",
            "Thank you for playing Volley Ace 2D! This is my first game — if you have feedback, feature ideas, or encounter any bugs, please leave a review on Google Play. I read and appreciate every single comment!");

        public const string GooglePlayMarketUrl = "market://details?id=com.volleyace.sports2d";
        public const string GooglePlayWebFallbackUrl = "https://play.google.com/store/apps/details?id=com.volleyace.sports2d";

        public static bool SuppressAutoShowForTests;
        private static SpikeDailyGiftModal activeInstance;

        private Canvas modalCanvas;
        private RectTransform cardRect;
        private MetaModalEntranceAnimator entranceAnimator;
        private Text headerSubtitleText;
        private Text milestoneBannerText;
        private GameObject milestoneBannerObj;
        private Button claimButton;
        private Image claimButtonBg;
        private Text claimButtonLabel;
        private Button closeButton;
        private bool hasClaimedThisPopup;

        public static bool IsOpen =>
            activeInstance != null &&
            activeInstance.gameObject.activeInHierarchy &&
            MetaModalEntranceAnimator.IsModalLogicallyOpen(activeInstance.GetComponent<RectTransform>(), activeInstance.entranceAnimator);

        public static void TryShowIfEligible()
        {
            if (!Application.isPlaying || Application.isBatchMode || SuppressAutoShowForTests)
                return;

            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            if (svc == null) return;
            svc.EnsureInitialized();
            if (!svc.CanClaimDailyGift()) return;

            ShowModal();
        }

        public static SpikeDailyGiftModal ShowModal()
        {
            if (activeInstance == null)
            {
                var hostGo = new GameObject("Modal_DailyGiftOverlay");
                activeInstance = hostGo.AddComponent<SpikeDailyGiftModal>();
                activeInstance.BuildUi();
            }

            activeInstance.BindState();
            activeInstance.gameObject.SetActive(true);
            activeInstance.transform.SetAsLastSibling();
            activeInstance.entranceAnimator?.PlayEntrance();
            return activeInstance;
        }

        private void OnEnable()
        {
            SpikeSceneRouter.RegisterEscapeHandler(this);
        }

        private void OnDisable()
        {
            SpikeSceneRouter.UnregisterEscapeHandler(this);
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(activeInstance, this))
            {
                activeInstance = null;
            }
        }

        public bool TryHandleEscape()
        {
            if (!gameObject.activeInHierarchy) return false;
            if (hasClaimedThisPopup)
            {
                CloseModal();
                return true;
            }
            OnClickClaim();
            return true;
        }

        private void BuildUi()
        {
            modalCanvas = gameObject.AddComponent<Canvas>();
            modalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 520;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(SpikeMetaVisualFactory.ReferenceWidth, SpikeMetaVisualFactory.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform rootRt = GetComponent<RectTransform>();
            SpikeMetaVisualFactory.StretchFull(rootRt);

            // Full-screen obsidian backdrop dimmer
            Image dim = SpikeMetaVisualFactory.CreateImage(
                "Dimmer",
                rootRt,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                new Color(0.015f, 0.020f, 0.032f, 0.88f),
                raycastTarget: true);
            SpikeMetaVisualFactory.StretchFull(dim.rectTransform);

            // Center Night Ticket Matte Card
            Image cardImg = SpikeMetaVisualFactory.CreateFiniSlicedImage(
                "DailyGiftCard",
                rootRt,
                SpikeMetaVisualFactory.GetFiniAbsCardSprite(),
                Color.white,
                ppuMultiplier: 1.25f,
                raycastTarget: true);
            cardRect = cardImg.rectTransform;
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(960f, 670f);
            cardRect.anchoredPosition = Vector2.zero;

            Image cardBorder = SpikeMetaVisualFactory.CreateImage(
                "GoldRim",
                cardRect,
                SpikeMetaVisualFactory.GetHairlineBorderSprite(),
                new Color(0.898f, 0.663f, 0.235f, 0.72f),
                raycastTarget: false);
            cardBorder.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(cardBorder.rectTransform);

            entranceAnimator = MetaModalEntranceAnimator.Attach(cardRect, Vector2.zero);

            // Warm top halo glow
            Image topHalo = SpikeMetaVisualFactory.CreateImage(
                "TopHalo",
                cardRect,
                SpikeMetaVisualFactory.GetRadialHaloSprite(),
                new Color(0.94f, 0.72f, 0.30f, 0.16f),
                raycastTarget: false);
            topHalo.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            topHalo.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            topHalo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            topHalo.rectTransform.anchoredPosition = new Vector2(0f, -64f);
            topHalo.rectTransform.sizeDelta = new Vector2(540f, 220f);

            // Header Title & Day Cycle Pill
            Text titleTxt = SpikeMetaVisualFactory.CreateText(
                "HeaderTitle",
                cardRect,
                SpikeLocalization.Tr("QUÀ TẶNG HÀNG NGÀY", "DAILY REWARD"),
                36,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleLeft,
                exactSize: true);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.82f, 1f);
            titleTxt.rectTransform.offsetMin = new Vector2(36f, -72f);
            titleTxt.rectTransform.offsetMax = new Vector2(-12f, -20f);

            headerSubtitleText = SpikeMetaVisualFactory.CreateText(
                "HeaderSubtitle",
                cardRect,
                "DAY 01 / 30  ·  30-DAY CYCLE REWARD",
                21,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextSecondary,
                TextAnchor.MiddleLeft,
                exactSize: true);
            headerSubtitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerSubtitleText.rectTransform.anchorMax = new Vector2(0.85f, 1f);
            headerSubtitleText.rectTransform.offsetMin = new Vector2(38f, -104f);
            headerSubtitleText.rectTransform.offsetMax = new Vector2(-12f, -72f);

            // Close (X) button
            closeButton = SpikeMetaVisualFactory.CreateFiniTactileButton(
                "Btn_CloseDailyGift",
                cardRect,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white,
                "✕",
                SpikeMetaVisualFactory.TextPrimary,
                24,
                1.85f,
                out Image closeBg,
                out _);
            closeBg.rectTransform.anchorMin = new Vector2(1f, 1f);
            closeBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            closeBg.rectTransform.pivot = new Vector2(1f, 1f);
            closeBg.rectTransform.anchoredPosition = new Vector2(-24f, -20f);
            closeBg.rectTransform.sizeDelta = new Vector2(56f, 56f);
            closeButton.onClick.AddListener(CloseModal);

            // 3 Reward Cards Row (+1,000 Diamonds | +10,000 Gold | +10,000 EXP)
            RectTransform rewardsRow = SpikeMetaVisualFactory.CreateRect(
                "RewardsRow",
                cardRect,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(36f, -310f),
                new Vector2(-36f, -120f));

            BuildRewardCard(
                rewardsRow,
                0,
                MetaIconKind.Diamond,
                new Color32(245, 188, 66, 255),
                "+1,000",
                SpikeLocalization.Tr("KIM CƯƠNG", "DIAMONDS"));
            BuildRewardCard(
                rewardsRow,
                1,
                MetaIconKind.Gold,
                new Color32(245, 179, 53, 255),
                "+10,000",
                SpikeLocalization.Tr("VÀNG", "GOLD"));
            BuildRewardCard(
                rewardsRow,
                2,
                MetaIconKind.Exp,
                new Color32(46, 229, 157, 255),
                "+10,000",
                SpikeLocalization.Tr("EXP NÂNG CẤP", "UPGRADE EXP"));

            // Optional Milestone Bonus Stone Strip (Days 3, 7, 14, 21, 30)
            Image milestoneStrip = SpikeMetaVisualFactory.CreateFiniSlicedImage(
                "MilestoneBonusStrip",
                cardRect,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white,
                ppuMultiplier: 1.75f,
                raycastTarget: false);
            milestoneBannerObj = milestoneStrip.gameObject;
            milestoneStrip.rectTransform.anchorMin = new Vector2(0f, 1f);
            milestoneStrip.rectTransform.anchorMax = new Vector2(1f, 1f);
            milestoneStrip.rectTransform.offsetMin = new Vector2(36f, -360f);
            milestoneStrip.rectTransform.offsetMax = new Vector2(-36f, -318f);

            milestoneBannerText = SpikeMetaVisualFactory.CreateText(
                "MilestoneLabel",
                milestoneStrip.transform,
                "★ MILESTONE BONUS: +1 BREAKTHROUGH STONE",
                19,
                FontStyle.Bold,
                SpikeMetaVisualFactory.GoldBright,
                TextAnchor.MiddleCenter,
                exactSize: true);
            SpikeMetaVisualFactory.StretchFull(milestoneBannerText.rectTransform, 6f);

            // Author Thank-You Letter Plaque
            Image letterBox = SpikeMetaVisualFactory.CreateImage(
                "AuthorMessagePlaque",
                cardRect,
                SpikeMetaVisualFactory.GetRoundedFillSprite(),
                new Color(0.045f, 0.055f, 0.075f, 0.92f),
                raycastTarget: false);
            letterBox.type = Image.Type.Sliced;
            letterBox.rectTransform.anchorMin = new Vector2(0f, 0f);
            letterBox.rectTransform.anchorMax = new Vector2(1f, 1f);
            letterBox.rectTransform.offsetMin = new Vector2(36f, 122f);
            letterBox.rectTransform.offsetMax = new Vector2(-36f, -372f);

            Image letterBorder = SpikeMetaVisualFactory.CreateImage(
                "LetterBorder",
                letterBox.transform,
                SpikeMetaVisualFactory.GetHairlineBorderSprite(),
                new Color(0.898f, 0.663f, 0.235f, 0.28f),
                raycastTarget: false);
            letterBorder.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(letterBorder.rectTransform);

            Text authorTag = SpikeMetaVisualFactory.CreateText(
                "AuthorTag",
                letterBox.transform,
                SpikeLocalization.Tr("LỜI NHẮN TỪ NHÀ PHÁT TRIỂN", "MESSAGE FROM THE DEVELOPER"),
                17,
                FontStyle.Bold,
                SpikeMetaVisualFactory.Gold,
                TextAnchor.UpperLeft,
                exactSize: true);
            authorTag.rectTransform.anchorMin = new Vector2(0f, 1f);
            authorTag.rectTransform.anchorMax = new Vector2(1f, 1f);
            authorTag.rectTransform.offsetMin = new Vector2(22f, -34f);
            authorTag.rectTransform.offsetMax = new Vector2(-22f, -10f);

            Text authorBody = SpikeMetaVisualFactory.CreateText(
                "AuthorMessageBody",
                letterBox.transform,
                $"\"{AuthorThankYouMessage}\"",
                22,
                FontStyle.Italic,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleLeft,
                exactSize: true);
            authorBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            authorBody.verticalOverflow = VerticalWrapMode.Truncate;
            authorBody.resizeTextForBestFit = true;
            authorBody.resizeTextMinSize = 17;
            authorBody.resizeTextMaxSize = 23;
            authorBody.lineSpacing = 1.18f;
            authorBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            authorBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            authorBody.rectTransform.offsetMin = new Vector2(22f, 12f);
            authorBody.rectTransform.offsetMax = new Vector2(-22f, -38f);

            // Bottom Action Buttons: Left = Comment on Google Play | Right = CLAIM GIFT
            Button commentBtn = SpikeMetaVisualFactory.CreateFiniTactileButton(
                "Btn_CommentGooglePlay",
                cardRect,
                SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite(),
                Color.white,
                SpikeLocalization.Tr("★  ĐÁNH GIÁ GOOGLE PLAY", "★  RATE ON GOOGLE PLAY"),
                SpikeMetaVisualFactory.GoldBright,
                22,
                1.55f,
                out Image commentBg,
                out Text commentLbl);
            commentBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            commentBg.rectTransform.anchorMax = new Vector2(0.47f, 0f);
            commentBg.rectTransform.offsetMin = new Vector2(36f, 28f);
            commentBg.rectTransform.offsetMax = new Vector2(-6f, 98f);
            if (commentLbl != null)
            {
                commentLbl.resizeTextForBestFit = true;
                commentLbl.resizeTextMinSize = 16;
                commentLbl.resizeTextMaxSize = 22;
            }
            NightTicketButtonFX.Attach(commentBtn, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.Gold);
            commentBtn.onClick.AddListener(OnClickOpenGooglePlayStore);

            claimButton = SpikeMetaVisualFactory.CreateFiniTactileButton(
                "Btn_ClaimDailyGift",
                cardRect,
                SpikeMetaVisualFactory.GetFiniAmberButtonSprite(),
                Color.white,
                SpikeLocalization.Tr("NHẬN QUÀ NGAY", "CLAIM DAILY GIFT"),
                new Color32(24, 18, 10, 255),
                26,
                1.45f,
                out claimButtonBg,
                out claimButtonLabel);
            claimButtonBg.rectTransform.anchorMin = new Vector2(0.49f, 0f);
            claimButtonBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            claimButtonBg.rectTransform.offsetMin = new Vector2(6f, 28f);
            claimButtonBg.rectTransform.offsetMax = new Vector2(-36f, 98f);
            NightTicketButtonFX.Attach(claimButton, NightButtonEffectKind.Keycap3D, SpikeMetaVisualFactory.GoldBright);
            claimButton.onClick.AddListener(OnClickClaim);
        }

        private static void BuildRewardCard(
            RectTransform parent,
            int index,
            MetaIconKind iconKind,
            Color accentColor,
            string amountStr,
            string labelStr)
        {
            float x0 = index / 3f;
            float x1 = (index + 1) / 3f;
            RectTransform slotRt = SpikeMetaVisualFactory.CreateRect(
                $"RewardCard_{index}",
                parent,
                new Vector2(x0, 0f),
                new Vector2(x1, 1f),
                new Vector2(index == 0 ? 0f : 8f, 0f),
                new Vector2(index == 2 ? 0f : -8f, 0f));

            Image cardBg = SpikeMetaVisualFactory.CreateFiniSlicedImage(
                "Bg",
                slotRt,
                SpikeMetaVisualFactory.GetFiniSelectedAmberCardSprite(),
                Color.white,
                ppuMultiplier: 1.55f,
                raycastTarget: false);
            SpikeMetaVisualFactory.StretchFull(cardBg.rectTransform);

            Image rim = SpikeMetaVisualFactory.CreateImage(
                "Rim",
                cardBg.transform,
                SpikeMetaVisualFactory.GetHairlineBorderSprite(),
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.55f),
                raycastTarget: false);
            rim.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(rim.rectTransform);

            Image halo = SpikeMetaVisualFactory.CreateImage(
                "Halo",
                cardBg.transform,
                SpikeMetaVisualFactory.GetRadialHaloSprite(),
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.22f),
                raycastTarget: false);
            halo.rectTransform.anchorMin = new Vector2(0.5f, 0.64f);
            halo.rectTransform.anchorMax = new Vector2(0.5f, 0.64f);
            halo.rectTransform.sizeDelta = new Vector2(110f, 110f);

            Image icon = SpikeMetaVisualFactory.CreateFiniTactileIcon(
                "Icon",
                cardBg.transform,
                iconKind,
                new Vector2(58f, 58f),
                Color.white);
            icon.rectTransform.anchorMin = new Vector2(0.5f, 0.66f);
            icon.rectTransform.anchorMax = new Vector2(0.5f, 0.66f);
            icon.rectTransform.anchoredPosition = Vector2.zero;

            Text amtTxt = SpikeMetaVisualFactory.CreateText(
                "Amount",
                cardBg.transform,
                amountStr,
                32,
                FontStyle.Bold,
                SpikeMetaVisualFactory.TextPrimary,
                TextAnchor.MiddleCenter,
                exactSize: true);
            amtTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.24f);
            amtTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.48f);
            amtTxt.rectTransform.offsetMin = Vector2.zero;
            amtTxt.rectTransform.offsetMax = Vector2.zero;

            Text subTxt = SpikeMetaVisualFactory.CreateText(
                "SubLabel",
                cardBg.transform,
                labelStr,
                17,
                FontStyle.Bold,
                accentColor,
                TextAnchor.MiddleCenter,
                exactSize: true);
            subTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
            subTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.24f);
            subTxt.rectTransform.offsetMin = Vector2.zero;
            subTxt.rectTransform.offsetMax = Vector2.zero;
        }

        private void BindState()
        {
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            svc.EnsureInitialized();

            bool canClaim = svc.CanClaimDailyGift();
            hasClaimedThisPopup = !canClaim;

            int previewDay = svc.PeekNextDailyGiftDay(out string bonusRarity);
            if (!canClaim && svc.PlayerData != null && svc.PlayerData.dailyGiftClaimDay > 0)
            {
                previewDay = svc.PlayerData.dailyGiftClaimDay;
                bonusRarity = null;
            }

            if (headerSubtitleText != null)
            {
                headerSubtitleText.text = SpikeLocalization.Tr(
                    $"NGÀY {previewDay:00} / {SpikeMetaDataService.DailyGiftResetCycleDays}  ·  LÀM MỚI MỖI 30 NGÀY",
                    $"DAY {previewDay:00} / {SpikeMetaDataService.DailyGiftResetCycleDays}  ·  RESETS EVERY 30 DAYS");
            }

            bool hasBonus = !string.IsNullOrEmpty(bonusRarity);
            if (milestoneBannerObj != null)
            {
                milestoneBannerObj.SetActive(true);
            }
            if (milestoneBannerText != null)
            {
                milestoneBannerText.text = hasBonus
                    ? SpikeLocalization.Tr(
                        $"★ MỐC NGÀY {previewDay:00}: +1 ĐÁ ĐỘT PHÁ HẠNG {bonusRarity}!",
                        $"★ DAY {previewDay:00} MILESTONE BONUS: +1 RANK {bonusRarity} BREAKTHROUGH STONE!")
                    : SpikeLocalization.Tr(
                        "★ MỐC THƯỞNG ĐÁ: NGÀY 03 (A) · 07 (A+) · 14 (A+) · 21 (S) · 30 (S)",
                        "★ MILESTONE STONES ON DAY 03 (A) · 07 (A+) · 14 (A+) · 21 (S) · 30 (S)");
                milestoneBannerText.color = hasBonus ? SpikeMetaVisualFactory.GoldBright : SpikeMetaVisualFactory.TextSecondary;
            }

            UpdateClaimButtonState(canClaim);
        }

        private void UpdateClaimButtonState(bool canClaim)
        {
            if (claimButton == null) return;
            claimButton.interactable = true;
            if (claimButtonBg != null)
            {
                claimButtonBg.sprite = canClaim
                    ? SpikeMetaVisualFactory.GetFiniAmberButtonSprite()
                    : SpikeMetaVisualFactory.GetFiniCharcoalButtonSprite();
            }
            if (claimButtonLabel != null)
            {
                claimButtonLabel.text = canClaim
                    ? SpikeLocalization.Tr("NHẬN QUÀ NGAY", "CLAIM DAILY GIFT")
                    : SpikeLocalization.Tr("ĐÃ NHẬN  ·  TIẾP TỤC", "CLAIMED  ·  CONTINUE");
                claimButtonLabel.color = canClaim ? new Color32(24, 18, 10, 255) : SpikeMetaVisualFactory.GoldBright;
            }
        }

        public void OnClickClaim()
        {
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            if (svc == null)
            {
                CloseModal();
                return;
            }

            if (!svc.CanClaimDailyGift())
            {
                SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Tap);
                CloseModal();
                return;
            }

            SpikeMetaDataService.DailyGiftClaimResult claimed = svc.TryClaimDailyGift();
            hasClaimedThisPopup = true;
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Victory);

            // Refresh all active Top HUD bars so currency counters roll immediately
            SpikeTopHudBarView[] huds = FindObjectsByType<SpikeTopHudBarView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < huds.Length; i++)
            {
                if (huds[i] != null) huds[i].Refresh();
            }

            if (claimed.claimed && headerSubtitleText != null)
            {
                headerSubtitleText.text = SpikeLocalization.Tr(
                    $"NGÀY {claimed.cycleDayNumber:00} / {SpikeMetaDataService.DailyGiftResetCycleDays}  ·  ĐÃ NHẬN (+1,000 ◆  +10,000 VÀNG  +10,000 EXP)",
                    $"DAY {claimed.cycleDayNumber:00} / {SpikeMetaDataService.DailyGiftResetCycleDays}  ·  CLAIMED (+1,000 ◆  +10,000 G  +10,000 EXP)");
            }

            UpdateClaimButtonState(false);
            CloseModal();
        }

        public void OnClickOpenGooglePlayStore()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Primary);
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                Application.OpenURL(GooglePlayMarketUrl);
#else
                Application.OpenURL(GooglePlayWebFallbackUrl);
#endif
            }
            catch (Exception)
            {
                Application.OpenURL(GooglePlayWebFallbackUrl);
            }
        }

        public static void ForceCloseAndCleanupOnSceneExit()
        {
            if (activeInstance == null) return;
            SpikeSceneRouter.UnregisterEscapeHandler(activeInstance);
            if (activeInstance.gameObject != null)
            {
                Destroy(activeInstance.gameObject);
            }
            activeInstance = null;
        }

        public void CloseModal()
        {
            SpikeMetaAudioController.PlaySfx(MetaUiSfxKind.Back);
            MetaModalEntranceAnimator.CloseModal(GetComponent<RectTransform>(), entranceAnimator);
        }
    }
}
