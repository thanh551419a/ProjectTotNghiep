using System;
using System.Collections;
using System.IO;
using Native;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// In-match Side Controller Switcher (Left Entity 0 / Right Entity 3) and Live Embedding Vector Text Editor.
    /// Routes CharacterIntent generation between:
    ///   1 = Player (PlayerInputSystem)
    ///   2 = Bot Rule (AIInputSystem)
    ///   3 = Bot Train (AITrainingInputSystem + 100-tree SRF1 Forest + Live Text Vector)
    /// Enforces strict non-duplicate selection (leftMode != rightMode) and zero UIButtonInputTest pollution.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpikeAiControllerSwitcherPanel : MonoBehaviour
    {
        public const string SavedVectorPrefKey = "SpikeAi_BotTrainVectorText_v1";
        private const string SrfModelStreamingRelativePath = "AIModels/bot_train_rf100.srf";
        private const int OverlaySortingOrder = 140;

        private static readonly string[] PresetNames =
        {
            "PRO / HARD",
            "QUICK ATK",
            "MEDIUM",
            "EASY"
        };

        private static readonly string[] PresetVectors =
        {
            "0.30, 2.40, 0.55, 0.00, 0.00, 0, 0, 1.00, 1.15, 0.85",
            "0.22, 1.90, 0.92, 0.00, 0.00, 0, 0, 1.08, 1.25, 0.95",
            "0.34, 1.35, 0.40, 0.04, 0.03, 4, 28, 0.92, 1.00, 0.70",
            "0.42, 0.85, 0.20, 0.12, 0.10, 10, 65, 0.80, 0.85, 0.45"
        };

        private static readonly Color32 BgPanelColor = new Color32(14, 17, 23, 246);
        private static readonly Color32 BgCardColor = new Color32(22, 27, 36, 248);
        private static readonly Color32 BgDropdownItemColor = new Color32(28, 34, 46, 252);
        private static readonly Color32 BgDropdownSelectedColor = new Color32(42, 68, 94, 255);
        private static readonly Color32 BgDropdownDisabledColor = new Color32(18, 21, 27, 235);
        private static readonly Color32 GoldAccentColor = new Color32(240, 182, 76, 255);
        private static readonly Color32 EmeraldAccentColor = new Color32(46, 229, 157, 255);
        private static readonly Color32 CyanAccentColor = new Color32(103, 183, 232, 255);
        private static readonly Color32 CrimsonAccentColor = new Color32(236, 98, 92, 255);
        private static readonly Color32 MutedTextColor = new Color32(160, 170, 184, 255);
        private static readonly Color32 DarkInkColor = new Color32(18, 21, 24, 255);
        private static readonly Color32 BorderSubtleColor = new Color32(255, 255, 255, 52);

        public static SpikeAiControllerSwitcherPanel Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleAnySceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterAutoBootstrapHook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleAnySceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleAnySceneLoaded;
            TryAutoAttachToCurrentScene();
        }

        private static void HandleAnySceneLoaded(
            UnityEngine.SceneManagement.Scene scene,
            UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            _ = scene;
            _ = mode;
            TryAutoAttachToCurrentScene();
        }

        private static void TryAutoAttachToCurrentScene()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var mgr = SpikeSimulationManager.Instance ?? FindAnyObjectByType<SpikeSimulationManager>();
            if (mgr == null || mgr.ManualTickMode) return;
            if (mgr.InputAdapter != null && mgr.InputAdapter.InjectionExclusive) return;
            EnsureAttached(mgr);
        }

        private SpikeSimulationManager boundManager;
        private Canvas overlayCanvas;
        private CanvasGroup rootCanvasGroup;
        private Font uiFont;

        private RectTransform togglePillRect;
        private Button togglePillBtn;
        private Image togglePillBg;
        private Text togglePillLabel;

        private RectTransform windowRoot;
        private bool isWindowOpen;
        private bool devSwitcherVisible;

        // Left & Right custom expandable dropdowns
        private Button leftDropdownHeaderBtn;
        private Text leftDropdownHeaderLabel;
        private RectTransform leftDropdownListRoot;
        private readonly Button[] leftOptionBtns = new Button[3];
        private readonly Image[] leftOptionBgs = new Image[3];
        private readonly Text[] leftOptionLabels = new Text[3];
        private bool isLeftDropdownOpen;

        private Button rightDropdownHeaderBtn;
        private Text rightDropdownHeaderLabel;
        private RectTransform rightDropdownListRoot;
        private readonly Button[] rightOptionBtns = new Button[3];
        private readonly Image[] rightOptionBgs = new Image[3];
        private readonly Text[] rightOptionLabels = new Text[3];
        private bool isRightDropdownOpen;

        private InputField vectorInputField;
        private Text modelStatusText;
        private Text vectorFeedbackText;
        private bool modelLoadStarted;

        public static SpikeAiControllerSwitcherPanel EnsureAttached(SpikeSimulationManager manager)
        {
            if (manager == null) return null;
            if (Instance != null)
            {
                Instance.boundManager = manager;
                Instance.SyncFromNative();
                Instance.StartModelLoadIfNeeded();
                return Instance;
            }

            var existing = FindAnyObjectByType<SpikeAiControllerSwitcherPanel>();
            if (existing != null)
            {
                Instance = existing;
                existing.boundManager = manager;
                existing.SyncFromNative();
                existing.StartModelLoadIfNeeded();
                return existing;
            }

            var host = new GameObject("SpikeAiControllerSwitcherCanvas");
            var panel = host.AddComponent<SpikeAiControllerSwitcherPanel>();
            panel.boundManager = manager;
            panel.BuildUi();
            panel.SyncFromNative();
            panel.StartModelLoadIfNeeded();
            return panel;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            Presentation.V3.V3NativeSideControllerCompat.SubscribeSideControllersChanged(HandleNativeSideControllersChanged);
        }

        private void OnDisable()
        {
            Presentation.V3.V3NativeSideControllerCompat.UnsubscribeSideControllersChanged(HandleNativeSideControllersChanged);
        }

        private void OnDestroy()
        {
            Presentation.V3.V3NativeSideControllerCompat.UnsubscribeSideControllersChanged(HandleNativeSideControllersChanged);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
            {
                devSwitcherVisible = !devSwitcherVisible;
            }
            if (rootCanvasGroup == null) return;

            bool hideOverlay = ShouldHideSwitcherUi();
            float targetAlpha = hideOverlay ? 0f : 1f;
            if (!Mathf.Approximately(rootCanvasGroup.alpha, targetAlpha))
            {
                rootCanvasGroup.alpha = targetAlpha;
                rootCanvasGroup.interactable = !hideOverlay;
                rootCanvasGroup.blocksRaycasts = !hideOverlay;
                if (hideOverlay && isWindowOpen)
                {
                    SetWindowOpen(false);
                }
            }
        }

        private bool ShouldHideSwitcherUi()
        {
            if (!devSwitcherVisible && !isWindowOpen)
            {
                return true;
            }
            if ((SpikeMetaSession.Mode == MetaMatchMode.PvE && SpikeMetaSession.IsActiveStageTutorial) ||
                SpikeMetaSession.Mode == MetaMatchMode.Tutorial)
            {
                return true;
            }

            SpikeSimulationManager mgr = boundManager != null ? boundManager : SpikeSimulationManager.Instance;
            if (mgr == null) return false;
            return mgr.IsInteractiveTutorialActive ||
                   mgr.IsTutorialActive ||
                   mgr.IsPaused ||
                   mgr.IsMetaResultActive ||
                   mgr.IsExhibitionResultActive ||
                   mgr.ManualTickMode;
        }

        private void StartModelLoadIfNeeded()
        {
            if (modelLoadStarted) return;
            modelLoadStarted = true;

            // Restore saved custom vector text if present, otherwise pull C++ default vector
            string savedVec = PlayerPrefs.GetString(SavedVectorPrefKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(savedVec))
            {
                Presentation.V3.V3NativeSideControllerCompat.TrySetBotTrainingVectorText(savedVec);
            }

            string currentVec = Presentation.V3.V3NativeSideControllerCompat.GetBotTrainingVectorText();
            if (vectorInputField != null && !string.IsNullOrWhiteSpace(currentVec))
            {
                vectorInputField.SetTextWithoutNotify(currentVec);
            }

            if (Presentation.V3.V3NativeSideControllerCompat.HasLoadedCustomAiModel)
            {
                RefreshModelStatusLabel();
                return;
            }

            StartCoroutine(LoadStreamingSrfModelRoutine());
        }

        private IEnumerator LoadStreamingSrfModelRoutine()
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, SrfModelStreamingRelativePath);
            byte[] bytes = null;

            if (!fullPath.Contains("://"))
            {
                if (File.Exists(fullPath))
                {
                    try
                    {
                        bytes = File.ReadAllBytes(fullPath);
                    }
                    catch (Exception)
                    {
                        bytes = null;
                    }
                }
            }
            else
            {
                using (UnityWebRequest req = UnityWebRequest.Get(fullPath))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success && req.downloadHandler != null)
                    {
                        bytes = req.downloadHandler.data;
                    }
                }
            }

            if (bytes != null && bytes.Length > 0)
            {
                Presentation.V3.V3NativeSideControllerCompat.TryLoadAiModelFromMemory(bytes);
            }

            RefreshModelStatusLabel();
        }

        private void HandleNativeSideControllersChanged(int leftCtrl, int rightCtrl)
        {
            _ = leftCtrl;
            _ = rightCtrl;
            RefreshControllerVisuals();
        }

        private void SyncFromNative()
        {
            if (vectorInputField != null && string.IsNullOrWhiteSpace(vectorInputField.text))
            {
                string vec = Presentation.V3.V3NativeSideControllerCompat.GetBotTrainingVectorText();
                if (!string.IsNullOrWhiteSpace(vec))
                {
                    vectorInputField.SetTextWithoutNotify(vec);
                }
            }

            RefreshControllerVisuals();
            RefreshModelStatusLabel();
        }

        private void BuildUi()
        {
            if (overlayCanvas != null) return;

            EnsureEventSystemPresent();
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = OverlaySortingOrder;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            rootCanvasGroup = gameObject.AddComponent<CanvasGroup>();

            // 1. Top-Left Toggle Pill (positioned cleanly below Custom UI button at left=16, top=68, completely clear of StaminaWings & Scoreboard)
            togglePillRect = CreateRect("Btn_AiControllerTogglePill", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -68f), new Vector2(252f, 44f));
            togglePillBg = togglePillRect.gameObject.AddComponent<Image>();
            togglePillBg.color = BgPanelColor;
            AddOutline(togglePillRect.gameObject, GoldAccentColor);
            togglePillBtn = togglePillRect.gameObject.AddComponent<Button>();
            togglePillBtn.targetGraphic = togglePillBg;
            togglePillBtn.onClick.AddListener(OnClickToggleWindow);
            togglePillLabel = CreateText("Label", togglePillRect, "AI / SIDE: P1 vs RULE ▾", 15, FontStyle.Bold, GoldAccentColor, TextAnchor.MiddleCenter);
            StretchFull(togglePillLabel.rectTransform, 8f, 4f);

            // 2. Floating Window Panel
            windowRoot = CreateRect("Panel_AiControllerWindow", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -118f), new Vector2(692f, 456f));
            var winBg = windowRoot.gameObject.AddComponent<Image>();
            winBg.color = BgPanelColor;
            AddOutline(windowRoot.gameObject, BorderSubtleColor);

            // Top Gold Accent Stripe
            var topStripe = CreateRect("TopStripe", windowRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));
            topStripe.gameObject.AddComponent<Image>().color = GoldAccentColor;

            // Header Title + Close Button
            var titleTxt = CreateText("Title", windowRoot, "AI & SIDE CONTROLLER ROUTER (C++ INTENT)", 18, FontStyle.Bold, GoldAccentColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(titleTxt.rectTransform, 20f, 14f, 520f, 28f);

            var subTxt = CreateText("Subtitle", windowRoot, "Chọn bộ sinh CharacterIntent cho Sân Trái (Entity 0) & Sân Phải (Entity 3) — không trùng nhau", 13, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(subTxt.rectTransform, 20f, 42f, 560f, 20f);

            var closeBtnRt = CreateRect("Btn_Close", windowRoot, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -14f), new Vector2(40f, 36f));
            CreateStyledButton(closeBtnRt, "✕", 16, BgCardColor, Color.white, () => SetWindowOpen(false));

            // 3. Left / Swap / Right Dropdown Section
            var leftTitle = CreateText("LeftTitle", windowRoot, "LEFT SIDE  (Entity 0)", 14, FontStyle.Bold, CyanAccentColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(leftTitle.rectTransform, 20f, 74f, 270f, 22f);

            var rightTitle = CreateText("RightTitle", windowRoot, "RIGHT SIDE  (Entity 3)", 14, FontStyle.Bold, CrimsonAccentColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(rightTitle.rectTransform, 398f, 74f, 270f, 22f);

            // Left Dropdown Header
            var leftHeaderRt = CreateRect("Dropdown_LeftHeader", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -100f), new Vector2(274f, 44f));
            leftDropdownHeaderBtn = CreateStyledButton(leftHeaderRt, "1 • Player  ▾", 15, BgCardColor, Color.white, OnClickLeftDropdownHeader, out leftDropdownHeaderLabel);
            AddOutline(leftHeaderRt.gameObject, CyanAccentColor);

            // Swap Button in the middle
            var swapRt = CreateRect("Btn_SwapSides", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(304f, -100f), new Vector2(84f, 44f));
            CreateStyledButton(swapRt, "⇄ SWAP", 13, BgCardColor, GoldAccentColor, OnClickSwapSides);
            AddOutline(swapRt.gameObject, GoldAccentColor);

            // Right Dropdown Header
            var rightHeaderRt = CreateRect("Dropdown_RightHeader", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(398f, -100f), new Vector2(274f, 44f));
            rightDropdownHeaderBtn = CreateStyledButton(rightHeaderRt, "2 • Bot Rule  ▾", 15, BgCardColor, Color.white, OnClickRightDropdownHeader, out rightDropdownHeaderLabel);
            AddOutline(rightHeaderRt.gameObject, CrimsonAccentColor);

            // 4. Embedding Vector Text Editor Section (placed below dropdown headers; dropdown popup lists render AFTER this so they layer on top!)
            var dividerRt = CreateRect("Divider", windowRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(-40f, 1f));
            dividerRt.gameObject.AddComponent<Image>().color = BorderSubtleColor;

            var vecTitle = CreateText("VecTitle", windowRoot, "BOT TRAIN EMBEDDING / POLICY VECTOR (TEXT COPY-PASTE)", 14, FontStyle.Bold, EmeraldAccentColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(vecTitle.rectTransform, 20f, 172f, 460f, 22f);

            modelStatusText = CreateText("ModelStatus", windowRoot, "Model: Compact 12 trees", 12, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleRight);
            SetTopLeftBox(modelStatusText.rectTransform, 432f, 172f, 240f, 22f);

            var vecDesc = CreateText(
                "VecDesc",
                windowRoot,
                "10 floats: [actThresh, temp, quickRatio, missProb, badSpike, delayFrm, landOffPx, spdMult, setW, jmpSet] (hoặc 19w / SRF1-B64:...)",
                12,
                FontStyle.Normal,
                MutedTextColor,
                TextAnchor.MiddleLeft);
            SetTopLeftBox(vecDesc.rectTransform, 20f, 196f, 652f, 20f);

            // InputField Box
            var inputRt = CreateRect("Input_VectorEmbeddingText", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -222f), new Vector2(652f, 76f));
            var inputBg = inputRt.gameObject.AddComponent<Image>();
            inputBg.color = new Color32(10, 12, 16, 255);
            AddOutline(inputRt.gameObject, EmeraldAccentColor);

            var textAreaTxt = CreateText("Text", inputRt, string.Empty, 15, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            textAreaTxt.supportRichText = false;
            textAreaTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            textAreaTxt.verticalOverflow = VerticalWrapMode.Overflow;
            StretchFull(textAreaTxt.rectTransform, 12f, 10f);

            var placeholderTxt = CreateText("Placeholder", inputRt, "Nhập hoặc dán vector dạng text (ví dụ: 0.30, 2.40, 0.55, 0, 0, 0, 0, 1.00, 1.15, 0.85)...", 14, FontStyle.Italic, new Color32(115, 125, 140, 200), TextAnchor.UpperLeft);
            placeholderTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            StretchFull(placeholderTxt.rectTransform, 12f, 10f);

            vectorInputField = inputRt.gameObject.AddComponent<InputField>();
            vectorInputField.textComponent = textAreaTxt;
            vectorInputField.placeholder = placeholderTxt;
            vectorInputField.lineType = InputField.LineType.MultiLineNewline;
            vectorInputField.characterLimit = 0;
            vectorInputField.selectionColor = new Color32(46, 229, 157, 85);

            // Preset Chips Row
            var presetLbl = CreateText("PresetLabel", windowRoot, "PRESETS:", 12, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(presetLbl.rectTransform, 20f, 308f, 74f, 32f);

            for (int i = 0; i < PresetNames.Length; i++)
            {
                int capturedIdx = i;
                var chipRt = CreateRect($"Btn_Preset_{i}", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f + i * 116f, -308f), new Vector2(108f, 32f));
                CreateStyledButton(chipRt, PresetNames[i], 12, BgCardColor, CyanAccentColor, () => OnClickPreset(capturedIdx));
            }

            var resetMatchRt = CreateRect("Btn_ResetRally", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(564f, -308f), new Vector2(108f, 32f));
            CreateStyledButton(resetMatchRt, "↻ RESET", 12, BgCardColor, GoldAccentColor, OnClickResetRally);

            // Action Buttons Row: COPY | PASTE | SAVE VECTOR TO C++
            var copyRt = CreateRect("Btn_CopyVector", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -352f), new Vector2(146f, 44f));
            CreateStyledButton(copyRt, "COPY TEXT", 14, BgCardColor, Color.white, OnClickCopyVector);
            AddOutline(copyRt.gameObject, BorderSubtleColor);

            var pasteRt = CreateRect("Btn_PasteVector", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(176f, -352f), new Vector2(162f, 44f));
            CreateStyledButton(pasteRt, "PASTE CLIPBOARD", 14, BgCardColor, Color.white, OnClickPasteVector);
            AddOutline(pasteRt.gameObject, BorderSubtleColor);

            var saveRt = CreateRect("Btn_SaveVector", windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(350f, -352f), new Vector2(322f, 44f));
            CreateStyledButton(saveRt, "✓  SAVE VECTOR -> C++ CORE", 15, EmeraldAccentColor, DarkInkColor, OnClickSaveVector);

            // Feedback Status Line
            vectorFeedbackText = CreateText("VectorFeedback", windowRoot, "Ready — Vector đang đồng bộ trực tiếp với C++ AITrainingInputSystem.", 13, FontStyle.Normal, EmeraldAccentColor, TextAnchor.MiddleLeft);
            SetTopLeftBox(vectorFeedbackText.rectTransform, 20f, 408f, 652f, 32f);

            // 5. Expandable Dropdown Lists (created LAST inside windowRoot so they render ABOVE the vector box when opened!)
            leftDropdownListRoot = BuildDropdownList("Dropdown_LeftList", new Vector2(20f, -146f), isLeftSide: true);
            rightDropdownListRoot = BuildDropdownList("Dropdown_RightList", new Vector2(398f, -146f), isLeftSide: false);

            SetDropdownListsOpen(leftOpen: false, rightOpen: false);
            SetWindowOpen(false);
        }

        private RectTransform BuildDropdownList(string name, Vector2 anchoredTopLeft, bool isLeftSide)
        {
            var listRt = CreateRect(name, windowRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredTopLeft, new Vector2(274f, 134f));
            var listBg = listRt.gameObject.AddComponent<Image>();
            listBg.color = new Color32(12, 15, 20, 254);
            AddOutline(listRt.gameObject, isLeftSide ? CyanAccentColor : CrimsonAccentColor);

            for (int idx = 0; idx < 3; idx++)
            {
                int mode = idx + 1; // 1=Player, 2=BotRule, 3=BotTrain
                var itemRt = CreateRect($"Option_{mode}", listRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(4f + idx * 42f)), new Vector2(-8f, 38f));
                Button btn = CreateStyledButton(
                    itemRt,
                    FormatModeOptionLabel(mode, isUsedOnOtherSide: false, isSelectedHere: false),
                    14,
                    BgDropdownItemColor,
                    Color.white,
                    () => OnSelectDropdownOption(isLeftSide, mode),
                    out Text lbl);
                Image bg = itemRt.GetComponent<Image>();

                if (isLeftSide)
                {
                    leftOptionBtns[idx] = btn;
                    leftOptionBgs[idx] = bg;
                    leftOptionLabels[idx] = lbl;
                }
                else
                {
                    rightOptionBtns[idx] = btn;
                    rightOptionBgs[idx] = bg;
                    rightOptionLabels[idx] = lbl;
                }
            }

            return listRt;
        }

        private void OnClickToggleWindow()
        {
            SetWindowOpen(!isWindowOpen);
        }

        public void SetWindowOpen(bool open)
        {
            isWindowOpen = open;
            if (!open)
            {
                SetDropdownListsOpen(false, false);
            }
            else
            {
                SyncFromNative();
            }

            if (windowRoot != null)
            {
                windowRoot.gameObject.SetActive(open);
            }
            RefreshTogglePillLabel();
        }

        private void OnClickLeftDropdownHeader()
        {
            SetDropdownListsOpen(!isLeftDropdownOpen, false);
            RefreshControllerVisuals();
        }

        private void OnClickRightDropdownHeader()
        {
            SetDropdownListsOpen(false, !isRightDropdownOpen);
            RefreshControllerVisuals();
        }

        private void SetDropdownListsOpen(bool leftOpen, bool rightOpen)
        {
            isLeftDropdownOpen = leftOpen;
            isRightDropdownOpen = rightOpen;
            if (leftDropdownListRoot != null) leftDropdownListRoot.gameObject.SetActive(leftOpen);
            if (rightDropdownListRoot != null) rightDropdownListRoot.gameObject.SetActive(rightOpen);
        }

        private void OnSelectDropdownOption(bool isLeftSide, int selectedMode)
        {
            int curLeft = Presentation.V3.V3NativeSideControllerCompat.LeftSideController;
            int curRight = Presentation.V3.V3NativeSideControllerCompat.RightSideController;
            int nextLeft = isLeftSide ? selectedMode : curLeft;
            int nextRight = isLeftSide ? curRight : selectedMode;

            SetDropdownListsOpen(false, false);

            // Strict non-duplicate enforcement: ignore if already used on the opposite side
            if (nextLeft == nextRight)
            {
                SetFeedback("Không được chọn trùng chế độ đang dùng ở bên kia (dùng ⇄ SWAP nếu muốn đổi bên).", isError: true);
                RefreshControllerVisuals();
                return;
            }

            if (Presentation.V3.V3NativeSideControllerCompat.TrySetSideControllers(nextLeft, nextRight))
            {
                if (boundManager != null && boundManager.InputAdapter != null)
                {
                    boundManager.InputAdapter.ClearInjected();
                }
                ActionButtonLayoutController.Instance?.RefreshTouchControlsVisibility();
                RefreshControllerVisuals();
                SetFeedback($"Đã chuyển: Trái = {FormatShortMode(nextLeft)}  |  Phải = {FormatShortMode(nextRight)}", isError: false);
            }
            else
            {
                SetFeedback("C++ từ chối cấu hình controller (kiểm tra chế độ hợp lệ 1..3 và không trùng).", isError: true);
            }
        }

        private void OnClickSwapSides()
        {
            SetDropdownListsOpen(false, false);
            int curLeft = Presentation.V3.V3NativeSideControllerCompat.LeftSideController;
            int curRight = Presentation.V3.V3NativeSideControllerCompat.RightSideController;
            if (Presentation.V3.V3NativeSideControllerCompat.TrySetSideControllers(curRight, curLeft))
            {
                if (boundManager != null && boundManager.InputAdapter != null)
                {
                    boundManager.InputAdapter.ClearInjected();
                }
                ActionButtonLayoutController.Instance?.RefreshTouchControlsVisibility();
                RefreshControllerVisuals();
                SetFeedback($"Đã đổi bên: Trái = {FormatShortMode(curRight)}  ⇄  Phải = {FormatShortMode(curLeft)}", isError: false);
            }
        }

        private void OnClickPreset(int presetIndex)
        {
            if (presetIndex < 0 || presetIndex >= PresetVectors.Length) return;
            string vec = PresetVectors[presetIndex];
            if (vectorInputField != null)
            {
                vectorInputField.text = vec;
            }
            ApplyVectorTextToNative(vec, $"Preset [{PresetNames[presetIndex]}]");
        }

        private void OnClickCopyVector()
        {
            string txt = vectorInputField != null ? vectorInputField.text : Presentation.V3.V3NativeSideControllerCompat.GetBotTrainingVectorText();
            GUIUtility.systemCopyBuffer = txt ?? string.Empty;
            SetFeedback($"Đã copy text vector vào Clipboard ({(txt != null ? txt.Length : 0)} ký tự).", isError: false);
        }

        private void OnClickPasteVector()
        {
            string clip = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrWhiteSpace(clip))
            {
                SetFeedback("Clipboard đang trống!", isError: true);
                return;
            }

            // If user pasted a huge SRF1-B64 / SPKM-B64 binary model string from clipboard, send directly to C++ without freezing InputField mesh!
            string trimmed = clip.Trim();
            if (trimmed.Length > 4096 &&
                (trimmed.StartsWith("SRF1-B64:", StringComparison.OrdinalIgnoreCase) ||
                 trimmed.StartsWith("SPKM-B64:", StringComparison.OrdinalIgnoreCase)))
            {
                if (Presentation.V3.V3NativeSideControllerCompat.TrySetBotTrainingVectorText(trimmed))
                {
                    RefreshModelStatusLabel();
                    SetFeedback("Đã nạp trực tiếp mô hình Base64 từ Clipboard xuống C++ AITrainingInputSystem!", isError: false);
                }
                else
                {
                    SetFeedback("Dữ liệu mô hình Base64 trong Clipboard không hợp lệ!", isError: true);
                }
                return;
            }

            if (vectorInputField != null)
            {
                vectorInputField.text = trimmed;
            }
            SetFeedback("Đã dán từ Clipboard vào ô nhập. Nhấn [SAVE VECTOR -> C++ CORE] để áp dụng.", isError: false);
        }

        private void OnClickSaveVector()
        {
            string raw = vectorInputField != null ? vectorInputField.text : string.Empty;
            ApplyVectorTextToNative(raw, "Custom Vector");
        }

        private void ApplyVectorTextToNative(string rawText, string sourceTag)
        {
            if (string.IsNullOrWhiteSpace(rawText))
            {
                SetFeedback("Ô Vector đang trống — hãy nhập dãy số float cách nhau bởi dấu phẩy hoặc khoảng trắng.", isError: true);
                return;
            }

            string trimmed = rawText.Trim();
            if (Presentation.V3.V3NativeSideControllerCompat.TrySetBotTrainingVectorText(trimmed))
            {
                if (trimmed.Length <= 4096)
                {
                    PlayerPrefs.SetString(SavedVectorPrefKey, trimmed);
                    PlayerPrefs.Save();
                }

                string normalized = Presentation.V3.V3NativeSideControllerCompat.GetBotTrainingVectorText();
                if (vectorInputField != null && !string.IsNullOrWhiteSpace(normalized) &&
                    !trimmed.StartsWith("SRF1-B64:", StringComparison.OrdinalIgnoreCase) &&
                    !trimmed.StartsWith("SPKM-B64:", StringComparison.OrdinalIgnoreCase))
                {
                    vectorInputField.SetTextWithoutNotify(normalized);
                }

                RefreshModelStatusLabel();
                SetFeedback($"✓ Đã lưu [{sourceTag}] xuống C++ AITrainingInputSystem: [{normalized}]", isError: false);
            }
            else
            {
                SetFeedback("Vector không hợp lệ! Hãy nhập các số thực (ví dụ: 0.30, 2.40, 0.55, 0, 0, 0, 0, 1.0, 1.15, 0.85).", isError: true);
            }
        }

        private void OnClickResetRally()
        {
            SpikeSimulationManager mgr = boundManager != null ? boundManager : SpikeSimulationManager.Instance;
            if (mgr != null && !(SpikeMetaSession.IsMetaMatchActive && SpikeMetaSession.Mode == MetaMatchMode.PvP))
            {
                mgr.ResetMatch();
                SetFeedback("Đã reset trận đấu với cấu hình Controller & Vector hiện tại.", isError: false);
            }
        }

        private void RefreshControllerVisuals()
        {
            int leftMode = Presentation.V3.V3NativeSideControllerCompat.LeftSideController;
            int rightMode = Presentation.V3.V3NativeSideControllerCompat.RightSideController;

            if (leftDropdownHeaderLabel != null)
            {
                leftDropdownHeaderLabel.text = $"{FormatModeTitle(leftMode)}   {(isLeftDropdownOpen ? "▴" : "▾")}";
            }
            if (rightDropdownHeaderLabel != null)
            {
                rightDropdownHeaderLabel.text = $"{FormatModeTitle(rightMode)}   {(isRightDropdownOpen ? "▴" : "▾")}";
            }

            for (int idx = 0; idx < 3; idx++)
            {
                int mode = idx + 1;
                ApplyDropdownItemState(
                    leftOptionBtns[idx],
                    leftOptionBgs[idx],
                    leftOptionLabels[idx],
                    mode,
                    isSelectedHere: mode == leftMode,
                    isUsedOnOtherSide: mode == rightMode);

                ApplyDropdownItemState(
                    rightOptionBtns[idx],
                    rightOptionBgs[idx],
                    rightOptionLabels[idx],
                    mode,
                    isSelectedHere: mode == rightMode,
                    isUsedOnOtherSide: mode == leftMode);
            }

            RefreshTogglePillLabel();
        }

        private static void ApplyDropdownItemState(
            Button btn,
            Image bg,
            Text lbl,
            int mode,
            bool isSelectedHere,
            bool isUsedOnOtherSide)
        {
            if (btn == null || bg == null || lbl == null) return;
            btn.interactable = !isUsedOnOtherSide;
            bg.color = isUsedOnOtherSide
                ? BgDropdownDisabledColor
                : (isSelectedHere ? BgDropdownSelectedColor : BgDropdownItemColor);
            lbl.text = FormatModeOptionLabel(mode, isUsedOnOtherSide, isSelectedHere);
            lbl.color = isUsedOnOtherSide
                ? new Color32(110, 118, 130, 175)
                : (isSelectedHere ? GoldAccentColor : Color.white);
        }

        private void RefreshTogglePillLabel()
        {
            if (togglePillLabel == null) return;
            int leftMode = Presentation.V3.V3NativeSideControllerCompat.LeftSideController;
            int rightMode = Presentation.V3.V3NativeSideControllerCompat.RightSideController;
            string arrow = isWindowOpen ? "▴" : "▾";
            togglePillLabel.text = $"AI / SIDE: {FormatPillToken(leftMode)} vs {FormatPillToken(rightMode)} {arrow}";
            if (togglePillBg != null)
            {
                togglePillBg.color = isWindowOpen ? new Color32(30, 42, 58, 250) : BgPanelColor;
            }
        }

        private void RefreshModelStatusLabel()
        {
            if (modelStatusText == null) return;
            string status = Presentation.V3.V3NativeSideControllerCompat.GetAiModelStatus();
            if (string.IsNullOrWhiteSpace(status))
            {
                status = "Compact 12 trees (Built-in)";
            }
            modelStatusText.text = status;
        }

        private void SetFeedback(string message, bool isError)
        {
            if (vectorFeedbackText == null) return;
            vectorFeedbackText.text = message;
            vectorFeedbackText.color = isError ? CrimsonAccentColor : EmeraldAccentColor;
        }

        private static string FormatModeTitle(int mode)
        {
            switch (mode)
            {
                case Presentation.V3.V3NativeSideControllerCompat.ModePlayer: return "1 • Player (Người chơi)";
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotRule: return "2 • Bot Rule (Luật)";
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotTrain: return "3 • Bot Train (ML + Vector)";
                default: return "Unknown";
            }
        }

        private static string FormatModeOptionLabel(int mode, bool isUsedOnOtherSide, bool isSelectedHere)
        {
            string baseName = FormatShortMode(mode);
            if (isUsedOnOtherSide) return $"{mode} • {baseName}  [Bên kia đang dùng]";
            if (isSelectedHere) return $"✓ {mode} • {baseName}";
            return $"   {mode} • {baseName}";
        }

        private static string FormatShortMode(int mode)
        {
            switch (mode)
            {
                case Presentation.V3.V3NativeSideControllerCompat.ModePlayer: return "Player";
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotRule: return "Bot Rule";
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotTrain: return "Bot Train";
                default: return "Unknown";
            }
        }

        private static string FormatPillToken(int mode)
        {
            switch (mode)
            {
                case Presentation.V3.V3NativeSideControllerCompat.ModePlayer: return "P1";
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotRule: return "RULE";
                case Presentation.V3.V3NativeSideControllerCompat.ModeBotTrain: return "TRAIN";
                default: return "?";
            }
        }

        private static void EnsureEventSystemPresent()
        {
            if (EventSystem.current != null) return;
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        private static RectTransform CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static void SetTopLeftBox(RectTransform rt, float left, float top, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -top);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private Button CreateStyledButton(
            RectTransform rt,
            string label,
            int fontSize,
            Color bgColor,
            Color textColor,
            UnityEngine.Events.UnityAction onClick)
        {
            return CreateStyledButton(rt, label, fontSize, bgColor, textColor, onClick, out _);
        }

        private Button CreateStyledButton(
            RectTransform rt,
            string label,
            int fontSize,
            Color bgColor,
            Color textColor,
            UnityEngine.Events.UnityAction onClick,
            out Text outLabel)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bgColor;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);
            outLabel = CreateText("Label", rt, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            StretchFull(outLabel.rectTransform, 8f, 2f);
            return btn;
        }

        private static void AddOutline(GameObject go, Color color)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }
}
