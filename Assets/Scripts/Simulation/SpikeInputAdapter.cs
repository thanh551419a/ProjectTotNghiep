using System;
using System.Collections.Generic;
using Native;
using Assets.Table;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Simulation
{
    /// <summary>Logical player actions exposed by the configured native button mapping.</summary>
    public enum SpikeAction
    {
        Left = 0,
        Right = 1,
        Bump = 2,
        Serve = 3,
        Jump = 4,
        SpikeLight = 5,
        SpikeMedium = 6,
        SpikeStrong = 7
    }

    [Flags]
    public enum SpikeInputSource : byte
    {
        None = 0,
        UiPointer = 1,
        Keyboard = 2,
        TestInjection = 4
    }

    /// <summary>
    /// THE single Unity input adapter. Every input source (keyboard, on-screen UI buttons,
    /// development test injection) is merged here and converted into the configured native
    /// button IDs (button_mapping.json) exactly once per simulation tick via BuildInput().
    ///
    /// It never calls native code, never writes the Data Table and never moves Transforms.
    /// </summary>
    public sealed class SpikeInputAdapter : MonoBehaviour
    {
        public enum InputEventKind : byte
        {
            Pressed = 0,
            Hold = 1
        }

        public struct InputTraceItem
        {
            public string buttonName;
            public uint nativeButtonId;
            public int uiButtonId;
            public SpikeInputSource source;
            public InputEventKind eventKind;
        }

        public const int ActionCount = 8;
        public const int MaxTraceItemsPerTick = 10;

        /// <summary>UI button ids used by UIButtonInputTest components on the gameplay Canvas (Left/Right buttons removed; Slide is ID 9; slider uses virtual ID 10).</summary>
        public const int UiBump = 2, UiServe = 3;
        public const int UiJump = 4, UiSpikeLight = 5, UiSpikeMedium = 6, UiSpikeStrong = 7;
        public const int UiDedicatedSpike = 8;
        public const int UiSlide = 9;
        public const int UiMovementSlider = 10;
        public const uint NativeSlideButtonId = 10u;
        private const string SlideTraceName = "Slide";

        public const float HoldThresholdSeconds = UIButtonInputTest.LongPressSeconds;
        public const float SliderDeadzone = 0.12f;
        private const int NoUiButtonId = -1;
        private const uint NoNativeButtonId = 0u;
        private const uint MaxNativeMaskBits = 16u;
        private const string JumpSpikeTraceName = "JumpSpike";
        private const string DedicatedSpikeTraceName = "DedicatedSpike";
        private const string SpikeSelectorLightTraceName = "SpikeSelector(Light)";
        private const string SpikeSelectorMediumTraceName = "SpikeSelector(Medium)";
        private const string SpikeSelectorStrongTraceName = "SpikeSelector(Strong)";
        private static readonly string[] ActionTraceNames =
        {
            "Left",
            "Right",
            "Bump",
            "Serve",
            "Jump",
            "SpikeLight",
            "SpikeMedium",
            "SpikeStrong"
        };
        private const float DedicatedSpikeCancelDeadzoneRatio = 0.45f;
        private const float SpikeOptionSnapRadiusMultiplier = 1.85f;
        private const float MinSpikeOptionWidthScreenPx = 52f;
        private const float PointerMoveEpsilonSq = 1f;
        private const float MillisecondsPerSecond = 1000f;
        private const int AirborneSpikeBufferWindowTicks = 6;
        private const int AirborneServeBufferWindowTicks = 32;
        private const int SlideBufferWindowTicks = 10;

        [SerializeField] private bool enableKeyboard = true;
        [SerializeField] private bool logSpikeMDiagnostics = true;

        private ButtonMappingConfig mapping;
        private Canvas boundCanvas;

        private readonly bool[] uiHeld = new bool[ActionCount];
        private readonly bool[] uiPulse = new bool[ActionCount];
        private readonly bool[] keyLatch = new bool[ActionCount];
        private readonly bool[] injected = new bool[ActionCount];
        private readonly List<UIButtonInputTest> boundButtons = new List<UIButtonInputTest>();
        private readonly uint[][] submittedIdBuffers =
        {
            Array.Empty<uint>(), new uint[1], new uint[2], new uint[3], new uint[4],
            new uint[5], new uint[6], new uint[7], new uint[8]
        };
        private bool sliderLeftActive;
        private bool sliderRightActive;
        private bool keySlideLatch;
        private bool uiSlidePulse;
        private bool injectedSlide;
        private bool uiJumpPressedWhileAirborne;
        private bool kbJumpPressedWhileAirborne;
        private float dedicatedSpikeDownTime;
        private bool dedicatedSpikeHeld;
        private bool dedicatedSpikeSelecting;
        private bool dedicatedSpikeFiredOnAirborneDown;
        private bool selectorOpen;
        private int bufferedAirborneSpikeButtonId;
        private int bufferedAirborneSpikeTicksRemaining;
        private int bufferedAirborneSpikeActionIndex = -1;
        private SpikeInputSource bufferedAirborneSpikeSource;
        private int bufferedAirborneSpikeUiButtonId = NoUiButtonId;
        private int bufferedAirborneServeTicksRemaining;
        private SpikeInputSource bufferedAirborneServeSource;
        private int bufferedAirborneServeUiButtonId = NoUiButtonId;
        private int bufferedSlideTicksRemaining;
        private SpikeInputSource bufferedSlideSource;
        private SpikeAction? hoveredSpikeOption;
        private int dedicatedSpikePointerId = int.MinValue;
        private Vector2 dedicatedSpikePointerPos;
        private bool hasDedicatedSpikePointer;
        private bool hoveredOptionSetExplicitly;
        private SpikeAction activeDedicatedSpikeAction = SpikeAction.SpikeMedium;
        private readonly InputTraceItem[] lastTraceItems = new InputTraceItem[MaxTraceItemsPerTick];
        private ushort prevSubmittedNativeMask;
        private bool prevDedicatedSpikeHeldInTick;
        private bool pulsedFromDedicatedSpike;
        public bool SelectorOpen => selectorOpen;
        public SpikeAction? HoveredSpikeOption => hoveredSpikeOption;
        public SpikeAction ActiveDedicatedSpikeAction => activeDedicatedSpikeAction;
        public bool PrimaryIsSpike => IsPlayerAirborne();
        public bool LastJumpSubmittedAsJumpSpike { get; private set; }
        public float SliderHorizontalAxis { get; private set; }
        public event Action<bool> OnSpikeSelectorChanged;
        public event Action<SpikeAction?> OnHoveredSpikeOptionChanged;
        public event Action<SpikeAction> OnActiveDedicatedSpikeActionChanged;

        private bool injectionExclusive;
        private int tutorialAllowedUiButtonMask = -1;

        public int TutorialAllowedUiButtonMask => tutorialAllowedUiButtonMask;

        /// <summary>
        /// Restricts player UI & keyboard action inputs during Tutorial drills to the currently taught skill button(s)
        /// while ALWAYS keeping Left/Right movement active and leaving automated TestInjection untouched.
        /// Pass -1 to allow all buttons.
        /// </summary>
        public void SetTutorialAllowedUiButtonMask(int allowedMask)
        {
            if (tutorialAllowedUiButtonMask == allowedMask)
            {
                return;
            }

            tutorialAllowedUiButtonMask = allowedMask;
            if (allowedMask == -1)
            {
                return;
            }

            if ((allowedMask & (1 << UiBump)) == 0)
            {
                uiHeld[(int)SpikeAction.Bump] = false;
                uiPulse[(int)SpikeAction.Bump] = false;
                keyLatch[(int)SpikeAction.Bump] = false;
            }
            if ((allowedMask & (1 << UiServe)) == 0)
            {
                uiHeld[(int)SpikeAction.Serve] = false;
                uiPulse[(int)SpikeAction.Serve] = false;
                keyLatch[(int)SpikeAction.Serve] = false;
                ClearAirborneServeBuffer();
            }
            if ((allowedMask & (1 << UiJump)) == 0)
            {
                uiHeld[(int)SpikeAction.Jump] = false;
                uiPulse[(int)SpikeAction.Jump] = false;
                keyLatch[(int)SpikeAction.Jump] = false;
                uiJumpPressedWhileAirborne = false;
                kbJumpPressedWhileAirborne = false;
            }
            if ((allowedMask & (1 << UiSlide)) == 0)
            {
                uiSlidePulse = false;
                keySlideLatch = false;
                ClearSlideBuffer();
            }
            if ((allowedMask & (1 << UiDedicatedSpike)) == 0)
            {
                uiPulse[(int)SpikeAction.SpikeLight] = false;
                uiPulse[(int)SpikeAction.SpikeMedium] = false;
                uiPulse[(int)SpikeAction.SpikeStrong] = false;
                keyLatch[(int)SpikeAction.SpikeLight] = false;
                keyLatch[(int)SpikeAction.SpikeMedium] = false;
                keyLatch[(int)SpikeAction.SpikeStrong] = false;
                ClearAirborneSpikeBuffer();
                CancelDedicatedSpike();
            }
        }

        public bool IsUiButtonAllowedInCurrentTutorial(int uiButtonId)
        {
            if (tutorialAllowedUiButtonMask == -1 ||
                UIButtonInputTest.IsLayoutEditMode ||
                injectionExclusive ||
                IsAnyInjectionExclusiveActive)
            {
                return true;
            }

            // Never disable Movement controls
            if (uiButtonId == UiMovementSlider || uiButtonId < UiBump)
            {
                return true;
            }

            return (tutorialAllowedUiButtonMask & (1 << uiButtonId)) != 0;
        }

        /// <summary>True when any active SpikeInputAdapter has InjectionExclusive enabled (automated self-tests).</summary>
        public static bool IsAnyInjectionExclusiveActive { get; private set; }

        /// <summary>When true, only test-injected actions are submitted (deterministic self-test).</summary>
        public bool InjectionExclusive
        {
            get => injectionExclusive;
            set
            {
                injectionExclusive = value;
                IsAnyInjectionExclusiveActive = value;
                if (ActionButtonLayoutController.Instance != null)
                {
                    ActionButtonLayoutController.Instance.RefreshTouchControlsVisibility();
                }
            }
        }
        public bool LogSpikeMDiagnostics => logSpikeMDiagnostics;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInjectionState()
        {
            IsAnyInjectionExclusiveActive = false;
        }

        public ButtonMappingConfig Mapping => mapping;
        public uint[] LastSubmittedIds { get; private set; } = Array.Empty<uint>();
        public bool[] LastSubmittedActions { get; } = new bool[ActionCount];
        public SpikeInputSource[] LastSubmittedSources { get; } = new SpikeInputSource[ActionCount];
        public int LastSubmitFrame { get; private set; } = -1;
        public long SubmitCount { get; private set; }
        public int LastTraceCount { get; private set; }
        public InputTraceItem GetLastTraceItem(int index) => lastTraceItems[index];

        public void Configure(ButtonMappingConfig config)
        {
            mapping = config ?? throw new ArgumentNullException(nameof(config));
        }

        private void Reset()
        {
            ClearAirborneSpikeBuffer();
        }

        private void OnEnable()
        {
            if (injectionExclusive)
            {
                IsAnyInjectionExclusiveActive = true;
            }
            UIButtonInputTest.LayoutEditModeChanged += HandleLayoutEditModeChanged;
            BindUiButtons(gameObject.scene);
            if (UIButtonInputTest.IsLayoutEditMode)
                HandleLayoutEditModeChanged(true);
        }

        private void OnDisable()
        {
            UIButtonInputTest.LayoutEditModeChanged -= HandleLayoutEditModeChanged;
            foreach (var b in boundButtons)
            {
                if (b != null) b.OnInput -= HandleUiInput;
                if (b != null) b.OnHold -= HandleUiHold;
                if (b != null) b.OnLongPress -= HandleUiLongPress;
                if (b != null) b.OnHover -= HandleUiHover;
                if (b != null) b.OnPointerPositionChanged -= HandleUiPointerPositionChanged;
            }
            boundButtons.Clear();
            boundCanvas = null;
            Array.Clear(uiHeld, 0, ActionCount);
            Array.Clear(uiPulse, 0, ActionCount);
            SliderHorizontalAxis = 0f;
            sliderLeftActive = false;
            sliderRightActive = false;
            keySlideLatch = false;
            uiSlidePulse = false;
            injectedSlide = false;
            uiJumpPressedWhileAirborne = false;
            kbJumpPressedWhileAirborne = false;
            LastJumpSubmittedAsJumpSpike = false;
            ClearAirborneSpikeBuffer();
            if (injectionExclusive)
            {
                IsAnyInjectionExclusiveActive = false;
            }
            ResetTraceState();
            CancelDedicatedSpike();
        }

        /// <summary>Subscribes to every UIButtonInputTest in the loaded scene(s) exactly once.</summary>
        public void BindUiButtons()
        {
            BindUiButtons(gameObject.scene);
        }

        public void BindUiButtons(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var b in root.GetComponentsInChildren<UIButtonInputTest>(true))
                {
                    if (b.ButtonId < UiBump) continue;
                    if (boundCanvas == null) boundCanvas = b.GetComponentInParent<Canvas>();
                    if (!b.AllowHold && (b.ButtonId == UiBump || b.ButtonId == UiDedicatedSpike))
                    {
                        b.Configure(b.ButtonId, true);
                    }
                    else if (b.AllowHold && b.ButtonId == UiSlide)
                    {
                        b.Configure(b.ButtonId, false);
                    }
                    if (boundButtons.Contains(b)) continue;
                    b.OnInput += HandleUiInput;
                    b.OnHold += HandleUiHold;
                    b.OnLongPress += HandleUiLongPress;
                    b.OnHover += HandleUiHover;
                    b.OnPointerPositionChanged += HandleUiPointerPositionChanged;
                    boundButtons.Add(b);
                }
            }
        }

        private static int UiIdToAction(int uiId)
        {
            switch (uiId)
            {
                case UiBump: return (int)SpikeAction.Bump;
                case UiServe: return (int)SpikeAction.Serve;
                case UiJump: return (int)SpikeAction.Jump;
                case UiSpikeLight: return (int)SpikeAction.SpikeLight;
                case UiSpikeMedium: return (int)SpikeAction.SpikeMedium;
                case UiSpikeStrong: return (int)SpikeAction.SpikeStrong;
                default: return -1;
            }
        }

        private static int UiButtonIdForAction(SpikeAction action)
        {
            switch (action)
            {
                case SpikeAction.Left:
                case SpikeAction.Right: return UiMovementSlider;
                case SpikeAction.Bump: return UiBump;
                case SpikeAction.Serve: return UiServe;
                case SpikeAction.Jump: return UiJump;
                case SpikeAction.SpikeLight: return UiSpikeLight;
                case SpikeAction.SpikeMedium: return UiSpikeMedium;
                case SpikeAction.SpikeStrong: return UiSpikeStrong;
                default: return NoUiButtonId;
            }
        }

        private static string GetSelectorTraceName(SpikeAction? option)
        {
            if (!option.HasValue) return DedicatedSpikeTraceName;
            switch (option.Value)
            {
                case SpikeAction.SpikeLight: return SpikeSelectorLightTraceName;
                case SpikeAction.SpikeMedium: return SpikeSelectorMediumTraceName;
                case SpikeAction.SpikeStrong: return SpikeSelectorStrongTraceName;
                default: return DedicatedSpikeTraceName;
            }
        }

        private void ResetTraceState()
        {
            prevSubmittedNativeMask = 0;
            prevDedicatedSpikeHeldInTick = false;
            pulsedFromDedicatedSpike = false;
            LastTraceCount = 0;
        }

        private void HandleLayoutEditModeChanged(bool editMode)
        {
            if (!editMode) return;
            Array.Clear(uiHeld, 0, ActionCount);
            Array.Clear(uiPulse, 0, ActionCount);
            SliderHorizontalAxis = 0f;
            sliderLeftActive = false;
            sliderRightActive = false;
            keySlideLatch = false;
            uiSlidePulse = false;
            injectedSlide = false;
            uiJumpPressedWhileAirborne = false;
            kbJumpPressedWhileAirborne = false;
            ClearAirborneSpikeBuffer();
            ResetTraceState();
            CancelDedicatedSpike();
        }

        public void SetSliderHorizontalAxis(float axis)
        {
            if (UIButtonInputTest.IsLayoutEditMode)
            {
                SliderHorizontalAxis = 0f;
                sliderLeftActive = false;
                sliderRightActive = false;
                return;
            }

            float clamped = Mathf.Clamp(axis, -1f, 1f);
            SliderHorizontalAxis = clamped;
            if (clamped <= -SliderDeadzone)
            {
                sliderLeftActive = true;
                sliderRightActive = false;
            }
            else if (clamped >= SliderDeadzone)
            {
                sliderLeftActive = false;
                sliderRightActive = true;
            }
            else
            {
                sliderLeftActive = false;
                sliderRightActive = false;
            }
        }

        private void ResetDedicatedSpikePointer()
        {
            dedicatedSpikePointerId = int.MinValue;
            dedicatedSpikePointerPos = Vector2.zero;
            hasDedicatedSpikePointer = false;
            hoveredOptionSetExplicitly = false;
        }

        private void CancelDedicatedSpike()
        {
            dedicatedSpikeHeld = false;
            dedicatedSpikeSelecting = false;
            dedicatedSpikeFiredOnAirborneDown = false;
            ResetDedicatedSpikePointer();
            SetHoveredSpikeOptionInternal(null);
            SetSelectorOpen(false);
        }

        private void ClearAirborneSpikeBuffer()
        {
            bufferedAirborneSpikeButtonId = 0;
            bufferedAirborneSpikeTicksRemaining = 0;
            bufferedAirborneSpikeActionIndex = -1;
            bufferedAirborneSpikeSource = SpikeInputSource.None;
            bufferedAirborneSpikeUiButtonId = NoUiButtonId;
            ClearAirborneServeBuffer();
            ClearSlideBuffer();
        }

        private void ClearAirborneServeBuffer()
        {
            bufferedAirborneServeTicksRemaining = 0;
            bufferedAirborneServeSource = SpikeInputSource.None;
            bufferedAirborneServeUiButtonId = NoUiButtonId;
        }

        private void ClearSlideBuffer()
        {
            bufferedSlideTicksRemaining = 0;
            bufferedSlideSource = SpikeInputSource.None;
        }

        private bool IsBufferedAirborneServeAcceptedOrEnded()
        {
            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return true;
            }

            if (!IsLiveBallInResetState())
            {
                return true;
            }

            SimAnimId anim = table.GetEntityAnim(SpikeNativeBridge.ENTITY_PLAYER);
            return anim != SimAnimId.Jumping && anim != SimAnimId.Fall;
        }

        private bool IsBufferedSlideAcceptedOrEnded()
        {
            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return true;
            }

            if (IsLiveBallInResetState())
            {
                return true;
            }

            if (table.TryGetEntityCooldown(SpikeNativeBridge.ENTITY_PLAYER, out SimActionState cdAction, out float remainMs, out _) &&
                cdAction == SimActionState.Slide &&
                remainMs > 0f)
            {
                return true;
            }

            return false;
        }

        private bool IsPlayerAscendingWithoutCooldown()
        {
            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return false;
            }

            if (table.GetEntityAnim(SpikeNativeBridge.ENTITY_PLAYER) != SimAnimId.Jumping)
            {
                return false;
            }

            if (table.TryGetEntityCooldown(SpikeNativeBridge.ENTITY_PLAYER, out _, out float remainMs, out _) &&
                remainMs > 0f)
            {
                return false;
            }

            return true;
        }

        private bool IsBufferedAirborneSpikeAcceptedOrEnded()
        {
            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return true;
            }

            SimAnimId anim = table.GetEntityAnim(SpikeNativeBridge.ENTITY_PLAYER);
            if (anim != SimAnimId.Jumping && anim != SimAnimId.Fall)
            {
                return true;
            }

            if (table.TryGetEntityCooldown(SpikeNativeBridge.ENTITY_PLAYER, out _, out float remainMs, out _) &&
                remainMs > 0f)
            {
                return true;
            }

            if (table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball) &&
                ball.hasBallGameplayState &&
                ball.stateFrame == 0)
            {
                return true;
            }

            return false;
        }

        public bool TryGetButtonCooldown(int buttonId, out float remainSeconds, out float normalizedFill)
        {
            remainSeconds = 0f;
            normalizedFill = 0f;

            if (buttonId == UiServe)
            {
                return false;
            }

            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return false;
            }

            if (!table.TryGetEntityCooldown(SpikeNativeBridge.ENTITY_PLAYER, out SimActionState cdAction, out float remainMs, out float durationMs) ||
                remainMs <= 0f)
            {
                return false;
            }

            bool matchesButton;
            switch (buttonId)
            {
                case UiBump:
                    matchesButton = cdAction == SimActionState.Bump;
                    break;

                case UiSlide:
                    matchesButton = cdAction == SimActionState.Slide;
                    break;

                case UiDedicatedSpike:
                case UiSpikeLight:
                case UiSpikeMedium:
                case UiSpikeStrong:
                    matchesButton = IsSpikeCooldownAction(cdAction);
                    break;

                case UiJump:
                    matchesButton = PrimaryIsSpike && IsSpikeCooldownAction(cdAction);
                    break;

                default:
                    matchesButton = false;
                    break;
            }

            if (!matchesButton)
            {
                return false;
            }

            remainSeconds = remainMs / MillisecondsPerSecond;
            normalizedFill = Mathf.Clamp01(remainMs / Mathf.Max(1f, durationMs));
            return true;
        }

        private static bool IsSpikeCooldownAction(SimActionState action)
        {
            return action == SimActionState.Spike ||
                   action == SimActionState.SpikeLight ||
                   action == SimActionState.SpikeMedium ||
                   action == SimActionState.SpikeStrong;
        }

        public bool IsActionOnCooldown()
        {
            return false;
        }

        public bool IsSpikeActionOnCooldown()
        {
            return false;
        }

        public bool IsGroundActionOnCooldown()
        {
            return false;
        }

        private void HandleUiInput(int uiButtonId, bool isPressed)
        {
            if (UIButtonInputTest.IsLayoutEditMode)
            {
                if (isPressed) return;
                if (uiButtonId == UiDedicatedSpike)
                {
                    CancelDedicatedSpike();
                    return;
                }
            }
            if (!IsUiButtonAllowedInCurrentTutorial(uiButtonId))
            {
                if (!isPressed && uiButtonId == UiDedicatedSpike)
                {
                    CancelDedicatedSpike();
                }
                return;
            }
            if (uiButtonId == UiDedicatedSpike)
            {
                if (isPressed)
                {
                    BeginDedicatedSpike(Time.unscaledTime);
                }
                else
                {
                    EndDedicatedSpike(Time.unscaledTime);
                }
                return;
            }
            if (uiButtonId >= UiSpikeLight && uiButtonId <= UiSpikeStrong)
            {
                if (!isPressed) return;
                var spikeAction = (SpikeAction)UiIdToAction(uiButtonId);
                bool selectedFromOpenWheel = SelectSpikeStrength(spikeAction);
                if (!selectedFromOpenWheel)
                {
                    SetActiveDedicatedSpikeAction(spikeAction);
                    CancelDedicatedSpike();
                }
#if UNITY_EDITOR
                if (ShouldLogSpikeMDiagnostics())
                {
                    Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_OPTION_TAP uiButtonId={uiButtonId} selectedAction={spikeAction} selectorWasOpen={selectedFromOpenWheel} willFireSpike=false (mode-switch only) | {FormatPlayerHeightVs80Gate()}");
                }
#endif
                return;
            }
            if (uiButtonId == UiSlide)
            {
                if (isPressed)
                {
                    TriggerSlide();
                }
                return;
            }
            if (uiButtonId == UiJump)
            {
                if (!isPressed)
                {
                    uiHeld[(int)SpikeAction.Jump] = false;
                    uiJumpPressedWhileAirborne = false;
                    return;
                }
                uiJumpPressedWhileAirborne = IsPlayerAirborne();
                uiPulse[(int)SpikeAction.Jump] = true;
                uiHeld[(int)SpikeAction.Jump] = false;
                return;
            }
            int a = UiIdToAction(uiButtonId);
            if (a < 0) return;
            var mappedAction = (SpikeAction)a;
            if (mappedAction == SpikeAction.Bump)
            {
                if (isPressed && !uiHeld[a]) uiPulse[a] = true; // guarantees at least one tick for very short taps
                uiHeld[a] = isPressed;
                return;
            }
            if (!isPressed)
            {
                uiHeld[a] = false;
                return;
            }
            uiPulse[a] = true;
            uiHeld[a] = false;
        }

        private void HandleUiPointerPositionChanged(int uiButtonId, int pointerId, Vector2 screenPos)
        {
            if (UIButtonInputTest.IsLayoutEditMode || uiButtonId != UiDedicatedSpike || !dedicatedSpikeHeld) return;

            if (!hasDedicatedSpikePointer)
            {
                dedicatedSpikePointerId = pointerId;
                dedicatedSpikePointerPos = screenPos;
                hasDedicatedSpikePointer = true;
            }
            else if (pointerId == dedicatedSpikePointerId)
            {
                if ((screenPos - dedicatedSpikePointerPos).sqrMagnitude > PointerMoveEpsilonSq)
                {
                    hoveredOptionSetExplicitly = false;
                }
                dedicatedSpikePointerPos = screenPos;
            }
            else
            {
                return;
            }

            if (selectorOpen && !hoveredOptionSetExplicitly)
            {
                SetHoveredSpikeOptionInternal(TryFindHoveredSpikeOptionFromScreenPointer(dedicatedSpikePointerPos, eventCamera: null));
            }
        }

        private void HandleUiHold(int uiButtonId)
        {
            if (UIButtonInputTest.IsLayoutEditMode || !IsUiButtonAllowedInCurrentTutorial(uiButtonId)) return;
            if (uiButtonId == UiDedicatedSpike)
            {
                if (dedicatedSpikeHeld)
                {
                    AdvanceDedicatedSpikeHold(Mathf.Max(0f, Time.unscaledTime - dedicatedSpikeDownTime));
                    RefreshDedicatedSpikeHoverFromPointer();
                }
                return;
            }
            int a = UiIdToAction(uiButtonId);
            if (a == (int)SpikeAction.Bump)
            {
                uiHeld[a] = true;
            }
        }

        private void HandleUiLongPress(int uiButtonId)
        {
            if (UIButtonInputTest.IsLayoutEditMode || uiButtonId != UiDedicatedSpike || !IsUiButtonAllowedInCurrentTutorial(uiButtonId)) return;
            AdvanceDedicatedSpikeHold(HoldThresholdSeconds);
            RefreshDedicatedSpikeHoverFromPointer();
        }

        private void HandleUiHover(int uiButtonId, bool isHovered)
        {
            if (UIButtonInputTest.IsLayoutEditMode) return;
            if (uiButtonId < UiSpikeLight || uiButtonId > UiSpikeStrong) return;
            var action = (SpikeAction)UiIdToAction(uiButtonId);
            if (isHovered && selectorOpen)
            {
                hoveredOptionSetExplicitly = true;
                SetHoveredSpikeOptionInternal(action);
            }
            else if (!isHovered && hoveredSpikeOption == action)
            {
                hoveredOptionSetExplicitly = false;
                SetHoveredSpikeOptionInternal(null);
            }
        }

        private void RefreshDedicatedSpikeHoverFromPointer()
        {
            if (!selectorOpen || !hasDedicatedSpikePointer) return;
            TryRefreshDedicatedSpikePointerPosition();
            if (!hoveredOptionSetExplicitly)
            {
                SetHoveredSpikeOptionInternal(TryFindHoveredSpikeOptionFromScreenPointer(dedicatedSpikePointerPos, eventCamera: null));
            }
        }

        private bool TryRefreshDedicatedSpikePointerPosition()
        {
            if (!hasDedicatedSpikePointer || !Application.isPlaying) return false;
            int touchCount = Input.touchCount;
            if (dedicatedSpikePointerId >= 0)
            {
                for (int i = 0; i < touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.fingerId == dedicatedSpikePointerId)
                    {
                        if ((t.position - dedicatedSpikePointerPos).sqrMagnitude > PointerMoveEpsilonSq)
                        {
                            hoveredOptionSetExplicitly = false;
                        }
                        dedicatedSpikePointerPos = t.position;
                        return true;
                    }
                }
                return true;
            }

            if (touchCount == 0 && Input.GetMouseButton(0))
            {
                Vector2 mousePos = Input.mousePosition;
                if ((mousePos - dedicatedSpikePointerPos).sqrMagnitude > PointerMoveEpsilonSq)
                {
                    hoveredOptionSetExplicitly = false;
                }
                dedicatedSpikePointerPos = mousePos;
            }
            return true;
        }

        private Camera ResolveUiCamera(Camera eventCamera)
        {
            if (eventCamera != null) return eventCamera;
            if (boundCanvas != null && boundCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                return boundCanvas.worldCamera;
            }
            return null;
        }

        private static Vector2 GetRectCenterScreenPoint(RectTransform rt, Camera uiCamera, out float halfWidthScreenPx)
        {
            Rect r = rt.rect;
            Vector3 worldCenter = rt.TransformPoint(new Vector3(r.center.x, r.center.y, 0f));
            Vector3 worldRight = rt.TransformPoint(new Vector3(r.xMax, r.center.y, 0f));
            Vector2 centerScreen = RectTransformUtility.WorldToScreenPoint(uiCamera, worldCenter);
            Vector2 rightScreen = RectTransformUtility.WorldToScreenPoint(uiCamera, worldRight);
            halfWidthScreenPx = Vector2.Distance(centerScreen, rightScreen);
            return centerScreen;
        }

        private SpikeAction? TryFindHoveredSpikeOptionFromScreenPointer(Vector2 screenPos, Camera eventCamera)
        {
            Camera cam = ResolveUiCamera(eventCamera);

            // 1. Direct hit test on Action_5..Action_7 (UiSpikeLight..UiSpikeStrong)
            for (int i = 0; i < boundButtons.Count; i++)
            {
                var btn = boundButtons[i];
                if (btn == null || !btn.isActiveAndEnabled) continue;
                int id = btn.ButtonId;
                if (id < UiSpikeLight || id > UiSpikeStrong) continue;
                var rt = btn.transform as RectTransform;
                if (rt == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam))
                {
                    return (SpikeAction)UiIdToAction(id);
                }
            }

            // 2. Center cancel deadzone on DedicatedSpike (Action_8): holding in place does NOT auto-pick an option
            for (int i = 0; i < boundButtons.Count; i++)
            {
                var btn = boundButtons[i];
                if (btn == null || !btn.isActiveAndEnabled || btn.ButtonId != UiDedicatedSpike) continue;
                var dedicatedRt = btn.transform as RectTransform;
                if (dedicatedRt == null) break;
                Vector2 dedicatedCenter = GetRectCenterScreenPoint(dedicatedRt, cam, out float dedicatedRadiusScreenPx);
                float cancelDeadzonePx = DedicatedSpikeCancelDeadzoneRatio * Mathf.Max(1f, dedicatedRadiusScreenPx);
                if ((screenPos - dedicatedCenter).sqrMagnitude <= cancelDeadzonePx * cancelDeadzonePx)
                {
                    return null;
                }
                break;
            }

            // 3. Fan-out radial selection: nearest option center within 1.85x option width (~305 px at 1080p)
            SpikeAction? nearestOption = null;
            float nearestDistSq = float.MaxValue;
            for (int i = 0; i < boundButtons.Count; i++)
            {
                var btn = boundButtons[i];
                if (btn == null || !btn.isActiveAndEnabled) continue;
                int id = btn.ButtonId;
                if (id < UiSpikeLight || id > UiSpikeStrong) continue;
                var rt = btn.transform as RectTransform;
                if (rt == null) continue;
                Vector2 centerScreen = GetRectCenterScreenPoint(rt, cam, out float optionHalfWidthPx);
                float optionWidthScreenPx = Mathf.Max(MinSpikeOptionWidthScreenPx, optionHalfWidthPx * 2f);
                float maxRadiusPx = SpikeOptionSnapRadiusMultiplier * optionWidthScreenPx;
                float distSq = (screenPos - centerScreen).sqrMagnitude;
                if (distSq <= maxRadiusPx * maxRadiusPx && distSq < nearestDistSq)
                {
                    nearestDistSq = distSq;
                    nearestOption = (SpikeAction)UiIdToAction(id);
                }
            }
            return nearestOption;
        }

        private void SetHoveredSpikeOptionInternal(SpikeAction? option)
        {
            if (!selectorOpen || (option.HasValue && (option.Value < SpikeAction.SpikeLight || option.Value > SpikeAction.SpikeStrong)))
            {
                option = null;
            }
            if (hoveredSpikeOption == option) return;
            hoveredSpikeOption = option;
            OnHoveredSpikeOptionChanged?.Invoke(hoveredSpikeOption);
        }

        public void SetHoveredSpikeOption(SpikeAction? option)
        {
            hoveredOptionSetExplicitly = selectorOpen && option.HasValue &&
                                         option.Value >= SpikeAction.SpikeLight &&
                                         option.Value <= SpikeAction.SpikeStrong;
            SetHoveredSpikeOptionInternal(option);
        }

        public void SetActiveDedicatedSpikeAction(SpikeAction action)
        {
            if (action < SpikeAction.SpikeLight || action > SpikeAction.SpikeStrong) return;
            if (activeDedicatedSpikeAction == action) return;
            activeDedicatedSpikeAction = action;
            OnActiveDedicatedSpikeActionChanged?.Invoke(activeDedicatedSpikeAction);
#if UNITY_5_3_OR_NEWER
            Network.Tracking.GameTrackingManager.NotifySpikeModeChanged(activeDedicatedSpikeAction.ToString());
#endif
        }

        /// <summary>Starts a dedicated Spike gesture. Fires immediately on PointerDown when airborne; uses hold-drag radial mode switch when grounded.</summary>
        public void BeginDedicatedSpike(float unscaledTime)
        {
            dedicatedSpikeDownTime = unscaledTime;
            dedicatedSpikeHeld = true;
            dedicatedSpikeSelecting = false;
            dedicatedSpikeFiredOnAirborneDown = false;
            ResetDedicatedSpikePointer();
            SetHoveredSpikeOptionInternal(null);
            if (IsPlayerAirborne() && !IsLiveBallInResetState())
            {
                dedicatedSpikeFiredOnAirborneDown = true;
                uiPulse[(int)activeDedicatedSpikeAction] = true;
                pulsedFromDedicatedSpike = true;
#if UNITY_EDITOR
                if (ShouldLogSpikeMDiagnostics())
                {
                    Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_M_AIRBORNE_POINTER_DOWN_FIRE activeAction={activeDedicatedSpikeAction} willFireSpike=true (instant 0-tick airborne strike) | {FormatPlayerHeightVs80Gate()}");
                }
#endif
                return;
            }
#if UNITY_EDITOR
            if (ShouldLogSpikeMDiagnostics())
            {
                Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_M_POINTER_DOWN activeAction={activeDedicatedSpikeAction} note=\"waiting for PointerUp\" | {FormatPlayerHeightVs80Gate()}");
            }
#endif
        }

        /// <summary>Opens the strength selector once the grounded gesture reaches the hold threshold.</summary>
        public void AdvanceDedicatedSpikeHold(float heldSeconds)
        {
            if (!dedicatedSpikeHeld || dedicatedSpikeFiredOnAirborneDown || dedicatedSpikeSelecting || heldSeconds < HoldThresholdSeconds) return;
            dedicatedSpikeSelecting = true;
            SetSelectorOpen(true);
            RefreshDedicatedSpikeHoverFromPointer();
#if UNITY_EDITOR
            if (ShouldLogSpikeMDiagnostics())
            {
                Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_M_SELECTOR_OPENED heldMs={heldSeconds * MillisecondsPerSecond:F1}ms thresholdMs={HoldThresholdSeconds * MillisecondsPerSecond:F0}ms hovered={(hoveredSpikeOption.HasValue ? hoveredSpikeOption.Value.ToString() : "None")} note=\"release will NOT fire spike\" | {FormatPlayerHeightVs80Gate()}");
            }
#endif
        }

        public bool IsLiveBallInResetState()
        {
            if (!Application.isPlaying)
            {
                return false;
            }
            var table = SimulationDataTable.Instance;
            return table != null &&
                   table.IsInitialized &&
                   table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball) &&
                   ball.hasBallGameplayState &&
                   ball.stateFrame == 0;
        }

        /// <summary>Ends a gesture; a short tap requests ActiveDedicatedSpikeAction once (unless ball is in Reset stateFrame == 0), while releasing a hold switches ActiveDedicatedSpikeAction to any hovered option without firing and closes the selector immediately.</summary>
        public void EndDedicatedSpike(float unscaledTime)
        {
            if (!dedicatedSpikeHeld)
            {
                dedicatedSpikeFiredOnAirborneDown = false;
                ResetDedicatedSpikePointer();
                SetHoveredSpikeOptionInternal(null);
                SetSelectorOpen(false);
                return;
            }
            if (dedicatedSpikeFiredOnAirborneDown)
            {
                float airborneHeldMs = Mathf.Max(0f, unscaledTime - dedicatedSpikeDownTime) * MillisecondsPerSecond;
                dedicatedSpikeHeld = false;
                dedicatedSpikeFiredOnAirborneDown = false;
#if UNITY_EDITOR
                if (ShouldLogSpikeMDiagnostics())
                {
                    Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_M_POINTER_UP heldMs={airborneHeldMs:F1}ms willFireSpike=false (already fired on airborne PointerDown) selectedAction={activeDedicatedSpikeAction} | {FormatPlayerHeightVs80Gate()}");
                }
#endif
                ResetDedicatedSpikePointer();
                SetHoveredSpikeOptionInternal(null);
                SetSelectorOpen(false);
                return;
            }
            float heldSeconds = Mathf.Max(0f, unscaledTime - dedicatedSpikeDownTime);
            AdvanceDedicatedSpikeHold(heldSeconds);
            dedicatedSpikeHeld = false;
            bool blockedByBallReset = IsLiveBallInResetState();
            bool willFireSpike = !dedicatedSpikeSelecting && !blockedByBallReset;
            SpikeAction? hoveredAtRelease = null;
            if (!dedicatedSpikeSelecting)
            {
                if (willFireSpike)
                {
                    uiPulse[(int)activeDedicatedSpikeAction] = true;
                    pulsedFromDedicatedSpike = true;
                }
            }
            else
            {
                RefreshDedicatedSpikeHoverFromPointer();
                hoveredAtRelease = hoveredSpikeOption;
                if (hoveredAtRelease.HasValue)
                {
                    SetActiveDedicatedSpikeAction(hoveredAtRelease.Value);
                }
            }
#if UNITY_EDITOR
            if (ShouldLogSpikeMDiagnostics())
            {
                float heldMs = heldSeconds * MillisecondsPerSecond;
                string fireStatus = willFireSpike
                    ? "true"
                    : (!dedicatedSpikeSelecting
                        ? "false (blocked: ball.stateFrame==0 Reset)"
                        : (hoveredAtRelease.HasValue ? "false (selector/mode-switch)" : "false (selector/cancel)"));
                Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_M_POINTER_UP heldMs={heldMs:F1}ms willFireSpike={fireStatus} selectedAction={activeDedicatedSpikeAction} hovered={(hoveredAtRelease.HasValue ? hoveredAtRelease.Value.ToString() : "None")} | {FormatPlayerHeightVs80Gate()}");
            }
#endif
            ResetDedicatedSpikePointer();
            SetHoveredSpikeOptionInternal(null);
            SetSelectorOpen(false);
        }

        /// <summary>Chooses a visible selector option to replace ActiveDedicatedSpikeAction without firing; returns false when the selector is closed.</summary>
        public bool SelectSpikeStrength(SpikeAction action)
        {
            if (!selectorOpen || action < SpikeAction.SpikeLight || action > SpikeAction.SpikeStrong) return false;
            SetActiveDedicatedSpikeAction(action);
            dedicatedSpikeHeld = false;
            dedicatedSpikeSelecting = false;
            dedicatedSpikeFiredOnAirborneDown = false;
            ResetDedicatedSpikePointer();
            SetHoveredSpikeOptionInternal(null);
            SetSelectorOpen(false);
            return true;
        }

        private void SetSelectorOpen(bool value)
        {
            if (!value)
            {
                hoveredOptionSetExplicitly = false;
                if (hoveredSpikeOption.HasValue)
                {
                    hoveredSpikeOption = null;
                    OnHoveredSpikeOptionChanged?.Invoke(null);
                }
            }
            if (selectorOpen == value) return;
            selectorOpen = value;
            OnSpikeSelectorChanged?.Invoke(value);
        }

        private bool IsPlayerAirborne()
        {
            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized) return false;
            SimAnimId anim = table.GetEntityAnim(SpikeNativeBridge.ENTITY_PLAYER);
            return anim == SimAnimId.Jumping || anim == SimAnimId.Fall;
        }

#if UNITY_EDITOR
        private bool ShouldLogSpikeMDiagnostics()
        {
            return logSpikeMDiagnostics &&
                   Application.isPlaying &&
                   !InjectionExclusive &&
                   (SpikeSimulationManager.Instance == null || !SpikeSimulationManager.Instance.ManualTickMode);
        }

        private static string FormatPlayerHeightVs80Gate()
        {
            const float SimFloorY = 265f;
            const float BaseJumpLiftPx = 130f;
            const float GateRatio = 0.80f;

            float reality = Mathf.Max(0.1f, SpikeNativeBridge.GetMultiplierReality());
            float maxLiftPx = BaseJumpLiftPx * reality;
            float gate80PosY = SimFloorY + GateRatio * maxLiftPx;

            var table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized || !table.TryGetEntity(SpikeNativeBridge.ENTITY_PLAYER, out SimulationEntityRecord p))
            {
                return $"tick=0 t={Time.unscaledTime:F3}s | table=UNINITIALIZED (gate80={gate80PosY:F1}px)";
            }

            float liftPx = p.posY - SimFloorY;
            float pct = (liftPx / maxLiftPx) * 100f;
            float delta80Px = p.posY - gate80PosY;
            bool canSpike80 = !p.isGrounded && (p.posY >= gate80PosY - 0.5f || p.airborneState == SimAirborneState.Fall);
            return $"tick={table.CurrentTick} t={Time.unscaledTime:F3}s | posY={p.posY:F1}px (lift={liftPx:F1}/{maxLiftPx:F0}px = {pct:F1}% vs 80% gate={gate80PosY:F1}px, delta80={delta80Px:+0.0;-0.0;0.0}px, state={(canSpike80 ? "CAN_SPIKE>=80%" : "LOCKED<80%")}, air={p.airborneState})";
        }
#endif

        private static bool IsBumpKeyDown()
        {
            return Input.GetKeyDown(KeyCode.S) ||
                   Input.GetKeyDown(KeyCode.K) ||
                   Input.GetKeyDown(KeyCode.J) ||
                   Input.GetKeyDown(KeyCode.DownArrow) ||
                   Input.GetKeyDown(KeyCode.LeftShift) ||
                   Input.GetKeyDown(KeyCode.RightShift);
        }

        private static bool IsBumpKeyHeld()
        {
            return Input.GetKey(KeyCode.S) ||
                   Input.GetKey(KeyCode.K) ||
                   Input.GetKey(KeyCode.J) ||
                   Input.GetKey(KeyCode.DownArrow) ||
                   Input.GetKey(KeyCode.LeftShift) ||
                   Input.GetKey(KeyCode.RightShift);
        }

        private void Update()
        {
            if (dedicatedSpikeHeld && Application.isPlaying)
            {
                AdvanceDedicatedSpikeHold(Mathf.Max(0f, Time.unscaledTime - dedicatedSpikeDownTime));
                RefreshDedicatedSpikeHoverFromPointer();
            }
            if (!enableKeyboard) return;
            // Latch key-downs so a tap shorter than one fixed step is never lost. (Movement Left/Right is NEVER gated by Tutorial)
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) keyLatch[(int)SpikeAction.Left] = true;
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) keyLatch[(int)SpikeAction.Right] = true;
            if (IsUiButtonAllowedInCurrentTutorial(UiBump) && IsBumpKeyDown()) keyLatch[(int)SpikeAction.Bump] = true;

            bool airborne = IsPlayerAirborne();
            bool ballInReset = IsLiveBallInResetState();
            bool spaceDown = Input.GetKeyDown(KeyCode.Space);
            bool enterDown = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (IsUiButtonAllowedInCurrentTutorial(UiServe) && (enterDown || (spaceDown && ballInReset)))
            {
                keyLatch[(int)SpikeAction.Serve] = true;
            }
            if (IsUiButtonAllowedInCurrentTutorial(UiJump) &&
                (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || (spaceDown && airborne && !ballInReset)))
            {
                kbJumpPressedWhileAirborne = airborne && !ballInReset;
                keyLatch[(int)SpikeAction.Jump] = true;
            }
            if (!ballInReset && IsUiButtonAllowedInCurrentTutorial(UiDedicatedSpike))
            {
                if (Input.GetKeyDown(KeyCode.Z))
                {
                    keyLatch[(int)SpikeAction.SpikeLight] = true;
#if UNITY_EDITOR
                    if (ShouldLogSpikeMDiagnostics())
                    {
                        Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_KEY_DOWN key=Z action=SpikeLight | {FormatPlayerHeightVs80Gate()}");
                    }
#endif
                }
                if (Input.GetKeyDown(KeyCode.X))
                {
                    keyLatch[(int)SpikeAction.SpikeMedium] = true;
#if UNITY_EDITOR
                    if (ShouldLogSpikeMDiagnostics())
                    {
                        Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_KEY_DOWN key=X action=SpikeMedium | {FormatPlayerHeightVs80Gate()}");
                    }
#endif
                }
                if (Input.GetKeyDown(KeyCode.C))
                {
                    keyLatch[(int)SpikeAction.SpikeStrong] = true;
#if UNITY_EDITOR
                    if (ShouldLogSpikeMDiagnostics())
                    {
                        Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_KEY_DOWN key=C action=SpikeStrong | {FormatPlayerHeightVs80Gate()}");
                    }
#endif
                }
                if (Input.GetKeyDown(KeyCode.L))
                {
                    keyLatch[(int)activeDedicatedSpikeAction] = true;
#if UNITY_EDITOR
                    if (ShouldLogSpikeMDiagnostics())
                    {
                        Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT=SPIKE_KEY_DOWN key=L action={activeDedicatedSpikeAction} (activeDedicatedSpike) | {FormatPlayerHeightVs80Gate()}");
                    }
#endif
                }
            }
            if (IsUiButtonAllowedInCurrentTutorial(UiSlide) && Input.GetKeyDown(KeyCode.E)) keySlideLatch = true;
        }

        private bool KeyboardHeld(SpikeAction a)
        {
            if (!enableKeyboard) return false;
            switch (a)
            {
                case SpikeAction.Left: return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
                case SpikeAction.Right: return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
                case SpikeAction.Bump: return IsUiButtonAllowedInCurrentTutorial(UiBump) && IsBumpKeyHeld();
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Development test injection (used by GameplaySelfTestController only)
        // ------------------------------------------------------------------
        public void SetInjected(SpikeAction action, bool held) => injected[(int)action] = held;
        public bool GetInjected(SpikeAction action) => injected[(int)action];
        public void SetInjectedSlide(bool pulse) => injectedSlide = pulse;
        public void InjectButton(int uiButtonId, bool pressed = true)
        {
            if (uiButtonId == UiSlide)
            {
                if (pressed) injectedSlide = true;
                return;
            }
            if (uiButtonId == UiDedicatedSpike)
            {
                injected[(int)activeDedicatedSpikeAction] = pressed;
                return;
            }
            int actionIdx = UiIdToAction(uiButtonId);
            if (actionIdx >= 0 && actionIdx < ActionCount)
            {
                injected[actionIdx] = pressed;
            }
        }
        public void ClearInjected()
        {
            Array.Clear(injected, 0, ActionCount);
            injectedSlide = false;
            SliderHorizontalAxis = 0f;
            sliderLeftActive = false;
            sliderRightActive = false;
            uiJumpPressedWhileAirborne = false;
            kbJumpPressedWhileAirborne = false;
            LastJumpSubmittedAsJumpSpike = false;
            ClearAirborneSpikeBuffer();
        }

        public void TriggerSlide()
        {
            if (UIButtonInputTest.IsLayoutEditMode) return;
            uiSlidePulse = true;
        }

        public void ClearAll()
        {
            Array.Clear(uiHeld, 0, ActionCount);
            Array.Clear(uiPulse, 0, ActionCount);
            Array.Clear(keyLatch, 0, ActionCount);
            keySlideLatch = false;
            uiSlidePulse = false;
            ClearInjected();
            CancelDedicatedSpike();
            ResetTraceState();
        }

        public uint IdFor(SpikeAction a)
        {
            switch (a)
            {
                case SpikeAction.Left: return mapping.LeftId;
                case SpikeAction.Right: return mapping.RightId;
                case SpikeAction.Bump: return mapping.BumpId;
                case SpikeAction.Serve: return mapping.ServeId;
                case SpikeAction.Jump: return mapping.JumpId;
                case SpikeAction.SpikeLight: return mapping.SpikeLightId;
                case SpikeAction.SpikeMedium: return mapping.SpikeMediumId;
                case SpikeAction.SpikeStrong: return mapping.SpikeStrongId;
                default: throw new ArgumentOutOfRangeException(nameof(a), a, "Unknown action");
            }
        }

        /// <summary>
        /// Merges all sources into the native Input struct (configured button IDs). Called exactly
        /// once per native tick by SpikeSimulationManager. Consumes one-shot latches/pulses.
        /// </summary>
        public NativeSimInput BuildInput()
        {
            if (mapping == null) throw new InvalidOperationException("SpikeInputAdapter used before the button mapping was configured");

            if (!UIButtonInputTest.IsLayoutEditMode)
            {
                for (int bIdx = 0; bIdx < boundButtons.Count; bIdx++)
                {
                    var btn = boundButtons[bIdx];
                    if (btn == null || !btn.isActiveAndEnabled || !btn.IsPressed) continue;
                    int act = UiIdToAction(btn.ButtonId);
                    if (act == (int)SpikeAction.Bump)
                    {
                        uiHeld[act] = true;
                    }
                }
            }

            LastJumpSubmittedAsJumpSpike = false;
            LastTraceCount = 0;
            ushort currentSubmittedNativeMask = 0;
            NativeSimInput input = NativeSimInput.Empty;
            bool lockLiveSpikeInReset = IsLiveBallInResetState();
            bool playerAirborneNow = IsPlayerAirborne();
            bool playerAscendingPre80Candidate = playerAirborneNow && !lockLiveSpikeInReset && IsPlayerAscendingWithoutCooldown();
            bool playerAscendingServePre80Candidate = playerAirborneNow && lockLiveSpikeInReset && IsPlayerAscendingWithoutCooldown();

            bool retryBufferedServe = false;
            SpikeInputSource retryBufferedServeSource = SpikeInputSource.None;
            int retryBufferedServeUiButtonId = NoUiButtonId;
            if (bufferedAirborneServeTicksRemaining > 0)
            {
                if (InjectionExclusive || !lockLiveSpikeInReset || IsBufferedAirborneServeAcceptedOrEnded())
                {
                    ClearAirborneServeBuffer();
                }
                else
                {
                    bool isServePulseTick = (bufferedAirborneServeTicksRemaining & 1) == 1;
                    bufferedAirborneServeTicksRemaining--;
                    if (isServePulseTick)
                    {
                        retryBufferedServe = true;
                        retryBufferedServeSource = bufferedAirborneServeSource;
                        retryBufferedServeUiButtonId = bufferedAirborneServeUiButtonId;
                    }
                    if (bufferedAirborneServeTicksRemaining == 0)
                    {
                        ClearAirborneServeBuffer();
                    }
                }
            }

            int retryBufferedButtonId = 0;
            int retryBufferedActionIndex = -1;
            SpikeInputSource retryBufferedSource = SpikeInputSource.None;
            int retryBufferedUiButtonId = NoUiButtonId;
            if (bufferedAirborneSpikeTicksRemaining > 0)
            {
                if (InjectionExclusive || lockLiveSpikeInReset || IsBufferedAirborneSpikeAcceptedOrEnded())
                {
                    ClearAirborneSpikeBuffer();
                }
                else
                {
                    bool isPulseTick = (bufferedAirborneSpikeTicksRemaining & 1) == 1;
                    bufferedAirborneSpikeTicksRemaining--;
                    if (isPulseTick)
                    {
                        retryBufferedButtonId = bufferedAirborneSpikeButtonId;
                        retryBufferedActionIndex = bufferedAirborneSpikeActionIndex;
                        retryBufferedSource = bufferedAirborneSpikeSource;
                        retryBufferedUiButtonId = bufferedAirborneSpikeUiButtonId;
                        if (bufferedAirborneSpikeTicksRemaining == 0)
                        {
                            ClearAirborneSpikeBuffer();
                        }
                    }
                }
            }

            for (int i = 0; i < ActionCount; i++)
            {
                var a = (SpikeAction)i;
                bool isTieredSpikeAction = a >= SpikeAction.SpikeLight && a <= SpikeAction.SpikeStrong;
                SpikeInputSource sources = injected[i] ? SpikeInputSource.TestInjection : SpikeInputSource.None;
                if (!InjectionExclusive && !(lockLiveSpikeInReset && isTieredSpikeAction))
                {
                    bool uiActive = a == SpikeAction.Left
                        ? sliderLeftActive
                        : (a == SpikeAction.Right ? sliderRightActive : (uiHeld[i] || uiPulse[i]));
                    if (uiActive) sources |= SpikeInputSource.UiPointer;
                    if (keyLatch[i] || KeyboardHeld(a)) sources |= SpikeInputSource.Keyboard;
                }
                if (lockLiveSpikeInReset && isTieredSpikeAction)
                {
                    uiHeld[i] = false;
                    pulsedFromDedicatedSpike = false;
                }
                bool held = sources != SpikeInputSource.None;
                bool isBufferedRetry = false;
                bool isBufferedServeRetry = false;
                if (!held && i == retryBufferedActionIndex && retryBufferedButtonId > 0)
                {
                    held = true;
                    sources = retryBufferedSource;
                    isBufferedRetry = true;
                }
                else if (!held && a == SpikeAction.Serve && retryBufferedServe)
                {
                    held = true;
                    sources = retryBufferedServeSource;
                    isBufferedServeRetry = true;
                }
                uiPulse[i] = false;
                keyLatch[i] = false;
                LastSubmittedActions[i] = held;
                LastSubmittedSources[i] = sources;
                if (held)
                {
                    uint buttonId = IdFor(a);
                    if (a == SpikeAction.Jump)
                    {
                        if (isBufferedRetry && retryBufferedButtonId == (int)mapping.JumpSpikeId)
                        {
                            buttonId = mapping.JumpSpikeId;
                            LastJumpSubmittedAsJumpSpike = true;
                        }
                        else
                        {
                            bool gameplayAirborneJump =
                                !lockLiveSpikeInReset &&
                                (((sources & SpikeInputSource.UiPointer) != 0 && uiJumpPressedWhileAirborne) ||
                                 ((sources & SpikeInputSource.Keyboard) != 0 && kbJumpPressedWhileAirborne));
                            if (gameplayAirborneJump && playerAirborneNow)
                            {
                                buttonId = mapping.JumpSpikeId;
                                LastJumpSubmittedAsJumpSpike = true;
                            }
                        }
                        if (!uiHeld[i])
                        {
                            uiJumpPressedWhileAirborne = false;
                        }
                        kbJumpPressedWhileAirborne = false;
                    }
                    int resolvedUiButtonId = isBufferedRetry
                        ? retryBufferedUiButtonId
                        : (isBufferedServeRetry
                            ? retryBufferedServeUiButtonId
                            : ((sources & SpikeInputSource.UiPointer) != 0
                                ? (pulsedFromDedicatedSpike && a == activeDedicatedSpikeAction ? UiDedicatedSpike : UiButtonIdForAction(a))
                                : NoUiButtonId));
                    SpikeInputSource liveSources = sources & (SpikeInputSource.UiPointer | SpikeInputSource.Keyboard);
                    if (!isBufferedRetry &&
                        liveSources != SpikeInputSource.None &&
                        playerAscendingPre80Candidate &&
                        (isTieredSpikeAction || (a == SpikeAction.Jump && LastJumpSubmittedAsJumpSpike)))
                    {
                        bufferedAirborneSpikeButtonId = (int)buttonId;
                        bufferedAirborneSpikeActionIndex = i;
                        bufferedAirborneSpikeSource = liveSources;
                        bufferedAirborneSpikeUiButtonId = resolvedUiButtonId;
                        bufferedAirborneSpikeTicksRemaining = AirborneSpikeBufferWindowTicks;
                    }
                    else if (!isBufferedServeRetry &&
                             a == SpikeAction.Serve &&
                             liveSources != SpikeInputSource.None &&
                             playerAscendingServePre80Candidate)
                    {
                        bufferedAirborneServeSource = liveSources;
                        bufferedAirborneServeUiButtonId = resolvedUiButtonId;
                        bufferedAirborneServeTicksRemaining = AirborneServeBufferWindowTicks;
                    }

                    SetButton(ref input, (int)input.buttonCount, buttonId);
                    input.buttonCount++;
#if UNITY_EDITOR
                    if (ShouldLogSpikeMDiagnostics() &&
                        (isTieredSpikeAction || (a == SpikeAction.Jump && LastJumpSubmittedAsJumpSpike)))
                    {
                        Debug.Log($"[SPIKE_M_DIAG][INPUT] EVENT={(isBufferedRetry ? "SUBMITTED_BUFFERED_RETRY" : "SUBMITTED_TO_NATIVE")} action={a} nativeId={buttonId} source={sources} bufRemain={bufferedAirborneSpikeTicksRemaining} | {FormatPlayerHeightVs80Gate()}");
                    }
#endif

                    ushort bit = buttonId < MaxNativeMaskBits ? (ushort)(1u << (int)buttonId) : (ushort)0;
                    currentSubmittedNativeMask |= bit;
                    if (LastTraceCount < MaxTraceItemsPerTick)
                    {
                        InputEventKind kind = (bit != 0 && (prevSubmittedNativeMask & bit) != 0)
                            ? InputEventKind.Hold
                            : InputEventKind.Pressed;
                        string traceButtonName = (a == SpikeAction.Jump && LastJumpSubmittedAsJumpSpike)
                            ? JumpSpikeTraceName
                            : ActionTraceNames[i];
                        lastTraceItems[LastTraceCount++] = new InputTraceItem
                        {
                            buttonName = traceButtonName,
                            nativeButtonId = buttonId,
                            uiButtonId = resolvedUiButtonId,
                            source = sources,
                            eventKind = kind
                        };
                    }
                }
                else if (a == SpikeAction.Jump)
                {
                    if (!uiHeld[i])
                    {
                        uiJumpPressedWhileAirborne = false;
                    }
                    kbJumpPressedWhileAirborne = false;
                }
            }

            bool freshLiveSlidePressed = !InjectionExclusive && (keySlideLatch || uiSlidePulse);
            bool retryBufferedSlide = false;
            SpikeInputSource retryBufferedSlideSource = SpikeInputSource.None;
            if (!freshLiveSlidePressed && bufferedSlideTicksRemaining > 0)
            {
                if (InjectionExclusive || lockLiveSpikeInReset || IsBufferedSlideAcceptedOrEnded())
                {
                    ClearSlideBuffer();
                }
                else
                {
                    bool isSlidePulseTick = (bufferedSlideTicksRemaining & 1) == 1;
                    bufferedSlideTicksRemaining--;
                    if (isSlidePulseTick)
                    {
                        retryBufferedSlide = true;
                        retryBufferedSlideSource = bufferedSlideSource;
                    }
                    if (bufferedSlideTicksRemaining == 0)
                    {
                        ClearSlideBuffer();
                    }
                }
            }

            bool slideRequested = injectedSlide || freshLiveSlidePressed || retryBufferedSlide;
            if (slideRequested && input.buttonCount < SpikeNativeBridge.MAX_INPUT_BUTTONS)
            {
                SpikeInputSource slideSrc = injectedSlide ? SpikeInputSource.TestInjection : SpikeInputSource.None;
                if (!InjectionExclusive)
                {
                    if (freshLiveSlidePressed)
                    {
                        if (uiSlidePulse) slideSrc |= SpikeInputSource.UiPointer;
                        if (keySlideLatch) slideSrc |= SpikeInputSource.Keyboard;
                        if (!lockLiveSpikeInReset)
                        {
                            bufferedSlideSource = slideSrc;
                            bufferedSlideTicksRemaining = SlideBufferWindowTicks;
                        }
                    }
                    else if (retryBufferedSlide)
                    {
                        slideSrc |= retryBufferedSlideSource;
                    }
                }
                injectedSlide = false;
                keySlideLatch = false;
                uiSlidePulse = false;

                SetButton(ref input, (int)input.buttonCount, NativeSlideButtonId);
                input.buttonCount++;
                ushort bit = NativeSlideButtonId < MaxNativeMaskBits ? (ushort)(1u << (int)NativeSlideButtonId) : (ushort)0;
                currentSubmittedNativeMask |= bit;
                if (LastTraceCount < MaxTraceItemsPerTick)
                {
                    int slideUiButtonId = (slideSrc & SpikeInputSource.UiPointer) != 0 ? UiSlide : NoUiButtonId;
                    lastTraceItems[LastTraceCount++] = new InputTraceItem
                    {
                        buttonName = SlideTraceName,
                        nativeButtonId = NativeSlideButtonId,
                        uiButtonId = slideUiButtonId,
                        source = slideSrc,
                        eventKind = InputEventKind.Pressed
                    };
                }
            }
            else
            {
                injectedSlide = false;
                keySlideLatch = false;
                uiSlidePulse = false;
            }

            if (dedicatedSpikeHeld && !dedicatedSpikeFiredOnAirborneDown && LastTraceCount < MaxTraceItemsPerTick)
            {
                InputEventKind dsKind = prevDedicatedSpikeHeldInTick ? InputEventKind.Hold : InputEventKind.Pressed;
                string dsName = dedicatedSpikeSelecting ? GetSelectorTraceName(hoveredSpikeOption) : DedicatedSpikeTraceName;
                lastTraceItems[LastTraceCount++] = new InputTraceItem
                {
                    buttonName = dsName,
                    nativeButtonId = NoNativeButtonId,
                    uiButtonId = UiDedicatedSpike,
                    source = SpikeInputSource.UiPointer,
                    eventKind = dsKind
                };
            }

            prevSubmittedNativeMask = currentSubmittedNativeMask;
            prevDedicatedSpikeHeldInTick = dedicatedSpikeHeld;
            pulsedFromDedicatedSpike = false;

            int count = (int)input.buttonCount;
            var ids = submittedIdBuffers[count];
            for (int i = 0; i < count; i++) ids[i] = input.GetButton(i);
            LastSubmittedIds = ids;
            LastSubmitFrame = Time.frameCount;
            SubmitCount++;
            return input;
        }

        private static void SetButton(ref NativeSimInput input, int slot, uint id)
        {
            switch (slot)
            {
                case 0: input.btn0 = id; break;
                case 1: input.btn1 = id; break;
                case 2: input.btn2 = id; break;
                case 3: input.btn3 = id; break;
                case 4: input.btn4 = id; break;
                case 5: input.btn5 = id; break;
                case 6: input.btn6 = id; break;
                case 7: input.btn7 = id; break;
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public static string DescribeIds(uint[] ids) => ids == null || ids.Length == 0 ? "[]" : "[" + string.Join(",", ids) + "]";

        /// <summary>Diagnostic provenance only; this metadata never changes the native payload.</summary>
        public string BuildTraceSummary()
        {
            var rows = new List<string>();
            for (int i = 0; i < ActionCount; i++)
            {
                if (LastSubmittedSources[i] == SpikeInputSource.None) continue;
                var action = (SpikeAction)i;
                string uiButtonId = (LastSubmittedSources[i] & SpikeInputSource.UiPointer) != 0 ? i.ToString() : "none";
                uint nativeId = (action == SpikeAction.Jump && LastJumpSubmittedAsJumpSpike)
                    ? mapping.JumpSpikeId
                    : IdFor(action);
                rows.Add($"source={LastSubmittedSources[i]},uiButtonId={uiButtonId},mappedAction={action},configuredNativeId={nativeId}");
            }
            return rows.Count == 0 ? "[]" : "[" + string.Join(";", rows) + "]";
        }
    }
}
