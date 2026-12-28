using System;
using System.Linq.Expressions;
using System.Reflection;
using UnityEngine;
using Assets.Table;
using Native;
using Simulation;

namespace Presentation.CameraSystem
{
    /// <summary>
    /// Fits the 1v1 court and provides a ground-locked horizontal follow of the committed native ball X position.
    /// Vertical (Y) camera movement remains locked to the grounded baseline except during special high-altitude
    /// airborne Spike / Boom Jump moments, after which it smoothly returns to the ground baseline.
    /// Camera movement never writes to the simulation or rendered entities.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(200)]
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("World-unit margin added left/right of the play area.")]
        [SerializeField] private float horizontalMargin = 0.6f;
        [Tooltip("World-unit margin added above/below the play area.")]
        [SerializeField] private float verticalMargin = 0.4f;
        [Tooltip("Fraction of viewport height reserved for the score HUD.")]
        [Range(0f, 0.3f)]
        [SerializeField] private float topHudReserve = 0.10f;
        [Tooltip("Fraction of viewport height reserved for touch controls.")]
        [Range(0f, 0.42f)]
        [SerializeField] private float bottomControlsReserve = 0.32f;
        [Tooltip("Viewport Y fraction (from bottom of screen) where the near sideline (court.yMin) is anchored in ground-locked framing (~36.5% lifts the court into the middle band and opens a dedicated 394px free-zone control apron below NearSideLine!).")]
        [Range(0.05f, 0.42f)]
        [SerializeField] private float courtNearLineViewportY = 0.365f;
        [Tooltip("Follow the ball using its latest committed SimulationDataTable position.")]
        [SerializeField] private bool followBall = true;
        [Tooltip("Smooth time for camera movement toward the bounded ball position.")]
        [Min(0f)]
        [SerializeField] private float followSmoothTime = 0.14f;
        [Tooltip("Look-ahead time multiplier (seconds) applied to horizontal ball velocity during fast Serve/Spike flight.")]
        [Min(0f)]
        [SerializeField] private float horizontalLookAheadSeconds = 0.09f;
        [Tooltip("Maximum world-unit horizontal look-ahead offset added in the ball's flight direction.")]
        [Min(0f)]
        [SerializeField] private float maxHorizontalLookAheadWorld = 1.15f;
        [Tooltip("Minimum horizontal ball speed (world units/s) required to engage velocity look-ahead.")]
        [Min(0f)]
        [SerializeField] private float lookAheadMinSpeedWorld = 1.20f;
        [Tooltip("Maximum horizontal ball speed (world units/s) considered a vertical Set/Lob for horizontal deadzone stabilization.")]
        [Min(0f)]
        [SerializeField] private float setDeadzoneMaxSpeedWorld = 0.75f;
        [Tooltip("Horizontal deadzone radius (world units) kept steady during vertical Set/Lob trajectories.")]
        [Min(0f)]
        [SerializeField] private float horizontalSetDeadzoneWorld = 0.10f;
        [Tooltip("Enable short camera impact shake when a Spike hits the court floor or a point is scored.")]
        [SerializeField] private bool enableImpactShake = true;
        [Tooltip("Duration in seconds of the Spike floor-impact / point-scored camera shake.")]
        [Min(0f)]
        [SerializeField] private float shakeDurationSeconds = 0.11f;
        [Tooltip("World-unit amplitude of the Spike floor-impact / point-scored camera shake.")]
        [Min(0f)]
        [SerializeField] private float spikeImpactShakeWorld = 0.14f;
        [Header("Spike Contact 1-Beat Camera Punch")]
        [Tooltip("Maximum world-meter displacement of the subtle 1-beat directional camera punch on spike contact (~0.175m).")]
        [SerializeField, Range(0f, 0.35f)] private float spikeHitPunchMaxAmplitudeMeters = 0.175f;
        [Tooltip("Duration in seconds of the 1-beat directional camera punch on spike contact.")]
        [SerializeField, Range(0.016f, 0.30f)] private float spikeHitPunchDurationSeconds = 0.095f;
        [SerializeField, HideInInspector] private bool v35CameraPunchAndFramingMigrated = false;
        [Tooltip("Use V3.5 candidate ~6.90m rally framing scale (1.125x) while keeping false available to restore 1.174x (7.20m) baseline.")]
        [SerializeField] private bool useCandidate690mRallyFraming = true;
        [Tooltip("Fallback directional Z-roll tilt amplitude (degrees) during ground-impact shake when no external tilt presenter is active (+deg right side, -deg left side).")]
        [Range(0f, 16f)]
        [SerializeField] private float fallbackImpactShakeTiltDegrees = DefaultFallbackImpactShakeTiltDegrees;
        [Tooltip("Allow vertical camera lift only during special high-altitude airborne Spike / Boom Jump moments (disabled by default: camera stays ground-locked and uses P03_OffScreenBallArrow when ball Y exceeds camTopY).")]
        [SerializeField] private bool enableSpecialVerticalFollow = false;
        [Tooltip("Vertical follow blend above grounded framing when special vertical follow is active.")]
        [Range(0f, 1f)]
        [SerializeField] private float verticalFollowWeight = 0f;
        [Tooltip("Minimum ball height above the ground-locked camera center required before special vertical follow can engage.")]
        [Min(0f)]
        [SerializeField] private float specialBallHeightOffset = 1.10f;
        [Tooltip("Minimum character jump elevation (world units above court floor) that qualifies as a Boom Jump apex for special vertical follow.")]
        [Min(0.5f)]
        [SerializeField] private float specialBoomJumpElevation = 1.35f;
        [Tooltip("Minimum world-unit headroom kept above the ball below the top HUD reserve during special vertical follow.")]
        [Min(0f)]
        [SerializeField] private float ballTopPadding = 0.9f;
        [Header("Off-Screen Top Ball Projection Arrow (P03_OffScreenBallArrow)")]
        [Tooltip("Show an upward-pointing sky-blue triangle arrow near the top of the camera view when the ball flies vertically above camTopY.")]
        [SerializeField] private bool enableOffScreenBallArrow = true;
        [Tooltip("Fraction of camera half-height inset below the camera top edge (camTopY) where the projection arrow is positioned.")]
        [Range(0.04f, 0.35f)]
        [SerializeField] private float arrowTopEdgeInsetRatio = 0.14f;
        [Tooltip("Fraction of camera half-width inset from the left/right camera edges for clamping the arrow horizontal projection X.")]
        [Range(0.02f, 0.25f)]
        [SerializeField] private float arrowHorizontalEdgeInsetRatio = 0.06f;
        [Tooltip("Minimum arrow world height scale when the ball is just barely above the camera top boundary (ballY -> camTopY).")]
        [Min(0.05f)]
        [SerializeField] private float minOffScreenArrowScale = 0.22f;
        [Tooltip("Maximum arrow world height scale when the ball is high above the camera top boundary.")]
        [Min(0.10f)]
        [SerializeField] private float maxOffScreenArrowScale = 0.56f;
        [Tooltip("Multiple of camera half-height above camTopY at which the off-screen ball arrow reaches maxOffScreenArrowScale.")]
        [Min(0.10f)]
        [SerializeField] private float arrowMaxScaleHeightSpanRatio = 1.00f;
        [Tooltip("Width-to-height aspect ratio of the upward-pointing isosceles triangle arrow (matching reference ~1.85:1).")]
        [Range(1.0f, 3.0f)]
        [SerializeField] private float arrowWidthToHeightAspect = 1.85f;
        [Tooltip("Sky-blue color of the off-screen ball projection arrow (#66BAF9).")]
        [SerializeField] private Color offScreenArrowColor = new Color(0.40f, 0.73f, 0.98f, 0.94f);
        [Tooltip("Desired fraction of the viewport height occupied by the native player bounds, when court fit permits.")]
        [Range(0.05f, 0.8f)]
        [SerializeField] private float targetCharacterHeightFraction = 0.50f;
        [Tooltip("Desired fraction of the viewport width occupied by the native player bounds, when court fit permits.")]
        [Range(0.05f, 0.8f)]
        [SerializeField] private float targetCharacterWidthFraction = 1f / 3f;
        [SerializeField] private Color backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
        [Tooltip("Fit the court automatically until either orthographic size is edited.")]
        [SerializeField] private bool autoFitCourt = true;
        [Tooltip("Scale multiplier applied to full-court orthographic fit when autoFitCourt is enabled (0.585659 baseline * courtFramingScale).")]
        [Range(0.2f, 1f)]
        [SerializeField] private float autoFitViewScale = DefaultAutoFitViewScale;
        [Tooltip("Overall camera framing expansion multiplier applied to base court orthographic size (1.174 with 1.35m floor half-depth = 7.20m rally / 5.76m prep framing matching The Spike Cross).")]
        [Range(0.80f, 1.80f)]
        [SerializeField] private float courtFramingScale = DefaultCourtFramingScale;
        [Tooltip("Orthographic half-height in world units. Edit this or Camera Size to set a manual zoom.")]
        [Min(0.01f)]
        [SerializeField] private float targetOrthographicSize = DefaultCourtVCamOrthoSize;
        [Tooltip("Enable upper-layer camera zoom-in on the ball when the lower layer signals a 0.5s slow-motion event (disabled so Spike slow-mo keeps maxScale).")]
        [SerializeField] private bool enableSlowMoCameraZoom = false;
        [SerializeField, HideInInspector] private bool slowMoCameraZoomDisabledMigrated = true;
        [SerializeField, HideInInspector] private bool v3CourtLiftViewportMigrated = false;
        [SerializeField, HideInInspector] private bool v3CourtApron365Migrated = false;
        [Tooltip("Duration in seconds to keep the camera zoomed in on the ball when a 0.5s slow-motion event triggers (default 0.40s).")]
        [Min(0.05f)]
        [SerializeField] private float slowMoZoomDuration = 0.40f;
        [Tooltip("Target orthographic size while zoomed in on the ball during the 0.4s slow-motion zoom window.")]
        [Min(0.5f)]
        [SerializeField] private float slowMoZoomOrthoSize = 3.10f;
        [Tooltip("Zoom-in speed (orthographic size units per second) toward slowMoZoomOrthoSize during the 0.4s window.")]
        [Min(0.1f)]
        [SerializeField] private float slowMoZoomInSpeed = 14.0f;
        [Tooltip("User-configurable return speed (orthographic size units per second) back to normal camera size after the 0.4s window expires.")]
        [Min(0.1f)]
        [SerializeField] private float slowMoZoomReturnSpeed = 5.5f;
        [Tooltip("Blend weight [0..1] focusing the camera position toward the ball (X, Y) during slow-motion zoom.")]
        [Range(0f, 1f)]
        [SerializeField] private float slowMoBallFocusWeight = 0.85f;
        [Header("Slow-Motion Camera Freeze & Smooth Re-Attach")]
        [Tooltip("Freeze the camera world X/Y position stationary at the spot where JumpSpike slow-motion begins instead of following the flying ball.")]
        [SerializeField] private bool freezeCameraDuringSlowMo = true;
        [Tooltip("Duration in seconds for the zero-teleport quintic S-curve catch-up from the frozen slow-motion position back to live camera tracking after slow-motion ends.")]
        [Min(0.05f)]
        [SerializeField] private float postSlowMoReattachDuration = DefaultPostSlowMoReattachDuration;
        [Header("Cinemachine Dual-VCam Zoom Blend")]
        [Tooltip("Drive slow-motion camera zoom using the Cinemachine Dual-VCam (CM_CourtVCam <-> CM_BallZoomVCam) EaseInOut blend rig.")]
        [SerializeField] private bool useCinemachineZoomBlend = true;
        [Tooltip("Cinemachine EaseInOut blend-in duration (seconds) when switching priority from CM_CourtVCam to CM_BallZoomVCam.")]
        [Min(0.05f)]
        [SerializeField] private float cinemachineBlendInTime = 0.18f;
        [Tooltip("Cinemachine EaseInOut blend-out duration (seconds) when returning priority from CM_BallZoomVCam back to CM_CourtVCam.")]
        [Min(0.10f)]
        [SerializeField] private float cinemachineBlendOutTime = 0.55f;
        [Tooltip("Cinemachine Framing Transposer dead-zone width (fraction of zoomed ortho width) around the ball target.")]
        [Range(0f, 0.4f)]
        [SerializeField] private float cinemachineBallDeadZoneWidth = 0.08f;
        [Tooltip("Cinemachine Framing Transposer soft-zone width (fraction of zoomed ortho width) around the ball target.")]
        [Range(0.05f, 0.8f)]
        [SerializeField] private float cinemachineBallSoftZoneWidth = 0.35f;
        [Tooltip("Cinemachine Framing Transposer position damping time (seconds) for CM_BallZoomVCam.")]
        [Min(0.01f)]
        [SerializeField] private float cinemachinePositionDamping = 0.22f;
        [Header("High-Speed Spike Camera Smoothing")]
        [Tooltip("Enable spiker follow-through hold and smoother camera damping when the ball flies at high speed after a spike.")]
        [SerializeField] private bool enableHighSpeedSpikeSmoothing = true;
        [Tooltip("Sim px/tick ball speed threshold above which high-speed spike camera smoothing and spiker hold engage.")]
        [Min(1f)]
        [SerializeField] private float highSpeedBallThresholdSimPx = 18.0f;
        [Tooltip("Seconds after a spike contact during which the camera holds near the spiker's X position so the player's spike animation is clearly visible.")]
        [Min(0f)]
        [SerializeField] private float spikeAnimationHoldDuration = 0.16f;
        [Tooltip("Seconds over which the camera framing target smoothly blends from the spiker's X position to the ball's X position after the hold window.")]
        [Min(0.05f)]
        [SerializeField] private float spikeTargetBlendDuration = 0.32f;
        [Tooltip("Normal horizontal SmoothDamp time (seconds) during standard rally movement.")]
        [Min(0.01f)]
        [SerializeField] private float normalHorizontalSmoothTime = 0.14f;
        [Tooltip("Heavier cinematic horizontal SmoothDamp time (seconds) when the ball is flying fast after a spike.")]
        [Min(0.05f)]
        [SerializeField] private float highSpeedHorizontalSmoothTime = 0.42f;
        [Tooltip("Maximum horizontal camera pan speed (world meters/second) during high-speed spike ball flight so the camera glides smoothly without jerking.")]
        [Min(1f)]
        [SerializeField] private float highSpeedMaxCameraPanSpeed = 11.5f;
        [Header("Pre-Serve Zoom-In (-20% = 0.80x) vs In-Flight Max Scale (1.00x)")]
        [Tooltip("Camera orthographic size multiplier (0.80 = -20% zoom-in) during pre-serve Reset (stateFrame == 0).")]
        [Range(0.5f, 1.2f)]
        [SerializeField] private float prepZoomInOrthoRatio = DefaultPrepZoomInOrthoRatio;
        [Tooltip("Camera maximum orthographic size multiplier (1.00 = maxScale) whenever the ball is flying or bouncing (stateFrame != 0).")]
        [Range(0.5f, 1.5f)]
        [SerializeField] private float attackNormalOrthoRatio = DefaultAttackNormalOrthoRatio;
        [Tooltip("SmoothDamp time (seconds) when transitioning between prepZoomInOrthoRatio (0.80x) and attackNormalOrthoRatio (1.00x).")]
        [Min(0.01f)]
        [SerializeField] private float lastActZoomSmoothTime = DefaultLastActZoomSmoothTime;
        [Tooltip("Enable [CAMERA_LAST_ACT] diagnostic Console logs in the Unity Editor (disabled by default).")]
        [SerializeField] private bool logCameraDiagnostics = false;
        [Header("Max Camera Top-Edge Ceiling (9.20m Toss Apex + 25px Margin)")]
        [Tooltip("Cap automatic maximum camera orthographic size so the camera top edge sits maxCameraTopMarginSimPx above maxTossApexMeters.")]
        [SerializeField] private bool capMaxOrthoToTossApex = true;
        [Tooltip("Authoritative maximum pre-serve toss ball-top height above ground in meters (9.20m = 9m20).")]
        [Min(1f)]
        [SerializeField] private float maxTossApexMeters = DefaultMaxTossApexMeters;
        [Tooltip("Target margin in Sim pixels (80 px = 1m) between the 9.20m toss apex and the top edge of the largest camera view.")]
        [Min(0f)]
        [SerializeField] private float maxCameraTopMarginSimPx = DefaultMaxCameraTopMarginSimPx;

        private const int VCamBaseCourtPriority = 10;
        private const int VCamActiveBallZoomPriority = 20;
        private const int VCamInactiveBallZoomPriority = 5;
        private const float DefaultAutoFitViewScale = 0.585659f;
        private const float DefaultCourtFramingScale = 1.174f;
        private const float Candidate690mCourtFramingScale = 1.125f;
        private const float LegacyAutoFitViewScaleHalf = 0.50f;
        private const float LegacyAutoFitViewScaleMid = 0.625f;
        private const float LegacyAutoFitViewScaleThreeQuarter = 0.75f;
        private const float FullCourtFramingMinViewScale = 0.99f;
        private const float MinFloorLockedAutoFitAspect = 16.0f / 9.0f;
        private const float DefaultCourtVCamOrthoSize = 7.204845f;
        private const float LegacyCourtVCamOrthoSize = 5.798023f;
        private const float LegacyCourtVCamOrthoSizeSmall = 4.95f;
        private const float DefaultMaxTossApexMeters = 9.20f;
        private const float DefaultMaxCameraTopMarginSimPx = 25.0f;
        private const float DefaultAttackServeBallHeightSimPx = 28.8f;
        private const float DefaultPrepZoomInOrthoRatio = 0.80f;
        private const float DefaultAttackNormalOrthoRatio = 1.00f;
        private const float DefaultLastActZoomSmoothTime = 0.22f;
        private const float DefaultPostSlowMoReattachDuration = 0.35f;
        private const float PostSlowMoMaxCatchUpSpeed = 17.5f;
        private const float MaxPostSlowMoSingleFrameStepMeters = 0.49f;
        private const float PostSlowMoCatchUpConvergeThreshold = 0.20f;
        private const float DefaultFallbackImpactShakeTiltDegrees = 2.5f;
        private const float MaxFallbackImpactShakeTiltDegrees = 16.0f;
        private const float ArenaBackgroundSafetyInsetWorld = 0.02f;
        private const int SlideActionStateValue = 3; // SIM_ACTION_SLIDE = 3
        public const float SpikeLightImpactShakeWorld = 0.075f;
        public const float SpikeMediumImpactShakeWorld = 0.14f;
        public const float SpikeStrongImpactShakeWorld = 0.22f;
        public const float PowerClimaxImpulseDurationSeconds = 0.18f;
        public const float PowerClimaxOrthoPunchFraction = 0.0f;
        private const float PowerClimaxAttackPhaseFraction = 0.35f;
        private const float MaxPowerClimaxSingleFrameStepMeters = 0.44f;
        private static readonly Color DefaultArenaCharcoalClearColor = new Color(0.08f, 0.07f, 0.06f, 1f);

        private const float GroundLockSnapEpsilon = 0.002f;
        public const string OffScreenBallArrowObjectName = "P03_OffScreenBallArrow";
        private const int OffScreenArrowSortingOrder = 650;
        private const int OffScreenArrowTexWidth = 128;
        private const int OffScreenArrowTexHeight = 128;
        private static Sprite cachedOffScreenArrowSprite;

        public float TopHudReserve => topHudReserve;
        public float BottomControlsReserve => bottomControlsReserve;
        public Rect LastRequiredRect { get; private set; }
        public Rect LastVisibleRect { get; private set; }
        public Vector3 LastBallTargetWorld { get; private set; }
        public Vector3 LastClampedTarget { get; private set; }
        public bool BallTargetAvailable { get; private set; }
        public float GroundLockedY { get; private set; }
        public bool IsSpecialVerticalFollowActive { get; private set; }
        public float LastLookAheadOffsetX { get; private set; }
        public Vector3 LastShakeOffset { get; private set; }
        public int ImpactShakeCount { get; private set; }
        public int LastImpactLandingSideSign { get; private set; }
        public float LastTriggeredShakeMagnitude => currentShakeMagnitude;
        public int LastRallySpikeTier => rallyLastSpikeTier;
        public bool IsPowerClimaxImpulseActive => powerClimaxImpulseElapsed >= 0f && powerClimaxImpulseElapsed < PowerClimaxImpulseDurationSeconds;
        public float CurrentPowerClimaxOrthoScale { get; private set; } = 1.0f;
        public int PowerClimaxImpulseTriggerCount { get; private set; }
        public Rect CurrentArenaBackgroundBounds { get; private set; } = CourtLineRenderer.DefaultArenaBackgroundWorldBounds;
        public Rect LastRotatedFrustumWorldAABB { get; private set; }
        public float LastAppliedImpactRollDegrees { get; private set; }
        public Vector2 LastCharacterWorldSize { get; private set; }
        public float LastCharacterScreenHeightFraction { get; private set; }
        public float LastCharacterScreenWidthFraction { get; private set; }
        public bool IsSlowMoZoomActive => slowMoZoomTimer > 0f;
        public bool IsSlowMoZoomReturning => slowMoZoomTimer <= 0f && slowMoZoomBlend > 0.001f;
        public float SlowMoZoomTimer => slowMoZoomTimer;
        public float SlowMoZoomBlend => slowMoZoomBlend;
        public float BaseOrthographicSize => lastBaseOrthographicSize;
        public float SlowMoZoomOrthoSize => slowMoZoomOrthoSize;
        public float SlowMoZoomDuration => slowMoZoomDuration;
        public float SlowMoZoomReturnSpeed => slowMoZoomReturnSpeed;
        public int SlowMoZoomTriggerCount { get; private set; }
        public int LastObservedReservedHeader => lastObservedReservedHeader;
        public bool IsPausedWithSimulation { get; private set; }
        public bool UseCinemachineZoomBlend => useCinemachineZoomBlend;
        public float CinemachineBlendInTime => cinemachineBlendInTime;
        public float CinemachineBlendOutTime => cinemachineBlendOutTime;
        public float CinemachineBlendWeight => slowMoZoomBlend;
        public Transform CourtVCamTransform => courtVCamTransform;
        public Transform BallZoomVCamTransform => ballZoomVCamTransform;
        public int CourtVCamPriority => courtVCamPriority;
        public int BallZoomVCamPriority => ballZoomVCamPriority;
        public float CourtVCamOrthoSize => courtVCamOrthoSize;
        public float BallZoomVCamOrthoSize => ballZoomVCamOrthoSize;
        public bool IsCinemachineRigInitialized => cinemachineRigInitialized && courtVCamTransform != null && ballZoomVCamTransform != null;
        public bool IsCinemachinePackageBound => cinemachinePackageBound;
        public bool IsOffScreenBallArrowVisible { get; private set; }
        public float CurrentOffScreenArrowScale { get; private set; }
        public float OffScreenBallHeightRatio { get; private set; }
        public float CameraTopBoundaryY { get; private set; }
        public Vector3 OffScreenArrowWorldPosition { get; private set; }
        public SpriteRenderer OffScreenBallArrowRenderer => offScreenArrowRenderer;
        public float MinOffScreenArrowScale => minOffScreenArrowScale;
        public float MaxOffScreenArrowScale => maxOffScreenArrowScale;
        public float ArrowWidthToHeightAspect => arrowWidthToHeightAspect;
        public bool IsSpikeCameraHoldActive => spikeFollowThroughElapsed < (spikeAnimationHoldDuration + spikeTargetBlendDuration) && hasActiveSpikeOrigin;
        public float LastSpikeOriginWorldX => lastSpikeOriginWorldX;
        public float CurrentHorizontalSmoothTime { get; private set; } = 0.14f;
        public float CurrentMaxHorizontalPanSpeed { get; private set; } = float.PositiveInfinity;
        public float HighSpeedBallThresholdSimPx => highSpeedBallThresholdSimPx;
        public float SpikeAnimationHoldDuration => spikeAnimationHoldDuration;
        public float HighSpeedHorizontalSmoothTime => highSpeedHorizontalSmoothTime;
        public float HighSpeedMaxCameraPanSpeed => highSpeedMaxCameraPanSpeed;
        public int LastBallActionState { get; private set; }
        public bool IsPrepZoomInActive { get; private set; }
        public float CurrentLastActOrthoRatio { get; private set; } = DefaultAttackNormalOrthoRatio;
        public bool FreezeCameraDuringSlowMo => freezeCameraDuringSlowMo;
        public bool IsSlowMoCameraFrozen => isSlowMoCameraFrozen;
        public Vector3 SlowMoFrozenPosition => slowMoFrozenWorldPos;
        public bool IsPostSlowMoReattaching => isPostSlowMoReattaching;
        public float PostSlowMoReattachDuration => postSlowMoReattachDuration;
        public float PostSlowMoReattachElapsed => postSlowMoReattachElapsed;
        public float PostSlowMoReattachProgress => postSlowMoReattachProgress;
        public float PostSlowMoReattachBlendWeight => postSlowMoReattachBlendWeight;
        public int SlowMoFreezeCount { get; private set; }
        public bool IsFixedCameraOverrideActive => isFixedCameraOverrideActive;
        public Vector2 FixedCameraOverrideWorldXY => fixedCameraOverrideWorldXY;
        public float FixedCameraOverrideOrthoSize => fixedCameraOverrideOrthoSize;
        public bool IsSpikeHitPunchActive => spikeHitPunchActive;
        public Vector3 LastSpikeHitPunchOffset => currentSpikeHitPunchOffset;
        public bool LogCameraDiagnostics
        {
            get => logCameraDiagnostics;
            set => logCameraDiagnostics = value;
        }
        public bool CapMaxOrthoToTossApex
        {
            get => capMaxOrthoToTossApex;
            set => capMaxOrthoToTossApex = value;
        }
        public float MaxTossApexMeters
        {
            get => maxTossApexMeters;
            set => maxTossApexMeters = Mathf.Max(1f, value);
        }
        public float MaxCameraTopMarginSimPx
        {
            get => maxCameraTopMarginSimPx;
            set => maxCameraTopMarginSimPx = Mathf.Max(0f, value);
        }
        public float CeilingLockedMaxOrthographicSize => ComputeCeilingLockedMaxHalfHeight(CourtGeometry.UnshiftedRequiredVisibleWorld.yMin);
        public float CourtFramingScale
        {
            get => courtFramingScale;
            set => courtFramingScale = Mathf.Clamp(value, 0.80f, 1.80f);
        }

        private Camera cam;
        private float cameraZ;
        private bool cameraZInitialized;
        private Vector3 smoothingVelocity;
        private Vector3 smoothedPosition;
        private bool hasSmoothedPosition;
        private SimulationDataTable boundTable;
        private bool sceneTableSearchAttempted;
        private bool zoomInitialized;
        private float observedTargetOrthographicSize;
        private float appliedOrthographicSize;
        private bool rallyTrackingInitialized;
        private ulong lastObservedTick;
        private int lastBallStateFrame;
        private int lastBallCollisionState;
        private int lastTeam0Score;
        private int lastTeam1Score;
        private bool rallyHadSpike;
        private int rallyLastSpikeTier;
        private bool rallyShookOnFloorBounce;
        private float lastAirborneBallSpeedWorld;
        private float shakeTimer;
        private float currentShakeMagnitude;
        private float powerClimaxImpulseElapsed = -1f;
        private bool wasPowerClimaxActiveLastFrame;
        private bool powerClimaxSawLiveFlight;
        private bool wroteSelfShakeRoll;
        private float lastSelfShakeRollZ;
        private CourtLineRenderer cachedCourtLineRenderer;
        private bool arenaBackgroundLookupAttempted;
        private bool arenaBackgroundOverscanEnsured;
        private float slowMoZoomTimer;
        private float slowMoZoomBlend;
        private float cinemachineBlendProgress;
        private float currentSlowMoOrthoSize;
        private float slowMoOrthoVelocity;
        private float lastBaseOrthographicSize;
        private int lastObservedReservedHeader;
        private ulong lastSlowMoEvaluatedTick;
        private bool slowMoBurstLatched;
        private bool isApplyingSlowMoOrtho;
        private bool isSlowMoZoomRecovering;
        private bool isSlowMoCameraFrozen;
        private bool hasSlowMoFrozenPos;
        private bool slowMoFreezeDrivenByTable;
        private Vector3 slowMoFrozenWorldPos;
        private bool isPostSlowMoReattaching;
        private bool isPostSlowMoCatchingUp;
        private bool pendingPostSlowMoLiveSeed;
        private Vector3 postSlowMoReattachStartPos;
        private Vector3 lastAppliedCameraWorldPos;
        private bool hasLastAppliedCameraWorldPos;
        private float postSlowMoReattachElapsed;
        private float postSlowMoReattachProgress;
        private float postSlowMoReattachBlendWeight;
        private SimulationDataTable subscribedTable;

        private bool cinemachineRigInitialized;
        private bool cinemachinePackageBound;
        private Transform courtVCamTransform;
        private Transform ballZoomVCamTransform;
        private Transform ballZoomTargetProxy;
        private Component cinemachineBrainComponent;
        private Component courtVCamComponent;
        private Component ballZoomVCamComponent;
        private VCamAppliedStateCache courtVCamStateCache;
        private VCamAppliedStateCache ballZoomVCamStateCache;
        private int courtVCamPriority = VCamBaseCourtPriority;
        private int ballZoomVCamPriority = VCamInactiveBallZoomPriority;
        private float courtVCamOrthoSize = DefaultCourtVCamOrthoSize;
        private float ballZoomVCamOrthoSize = 3.10f;
        private Vector3 ballZoomVCamDampedPos;
        private Vector3 ballZoomVCamVelocity;
        private bool hasBallZoomVCamPos;
        private Transform offScreenArrowTransform;
        private SpriteRenderer offScreenArrowRenderer;
        private bool hasActiveSpikeOrigin;
        private float lastSpikeOriginWorldX;
        private float spikeFollowThroughElapsed;
        private float lastCommittedBallSpeedSimPx;
        private ulong lastSpikeEvaluatedTick;
        private bool wasCharacterSpikingLastTick;
        private float activeProxyTargetWorldX;
        private float lastActOrthoVelocity;
        private bool lastActRatioInitialized;
        private int inferredBallLastAct;
        private int lastObservedLastActStateFrame;
        private float lastObservedBallTrajSpeed;
        private float lastObservedBallTrajA;
        private float lastObservedBallTrajB;
        private bool hasLoggedInitialLastActState;
        private bool lastLoggedPrepZoomIn;
        private int lastLoggedBallLastAct = -999;
        private bool hasLoggedConvergenceForCurrentTarget;
        private bool isFixedCameraOverrideActive;
        private Vector2 fixedCameraOverrideWorldXY;
        private float fixedCameraOverrideOrthoSize;
        private bool spikeHitPunchActive;
        private Vector2 spikeHitPunchDir = Vector2.right;
        private float spikeHitPunchAmplitude;
        private float spikeHitPunchElapsed;
        private Vector3 currentSpikeHitPunchOffset;
        private bool suppressSpikeHitPunchApply;

        private struct VCamAppliedStateCache
        {
            public Component component;
            public bool initialized;
            public int priority;
            public float orthoSize;
            public float dutchAngleZ;
            public Transform followTarget;
        }

        private static bool cinemachineTypesProbed;
        private static Type cmBrainType;
        private static Type cmVCamType;
        private static PropertyInfo cmVCamPriorityProp;
        private static FieldInfo cmVCamPriorityField;
        private static PropertyInfo cmVCamFollowProp;
        private static PropertyInfo cmVCamLensProp;
        private static FieldInfo cmVCamLensField;
        private static FieldInfo cmLensOrthoSizeField;
        private static PropertyInfo cmLensOrthoSizeProp;
        private static FieldInfo cmLensDutchField;
        private static PropertyInfo cmLensDutchProp;
        private static Action<Component, int> cmSetPriorityDelegate;
        private static Action<Component, Transform> cmSetFollowDelegate;
        private static Action<Component, float, float> cmSetLensOrthoAndDutchDelegate;

        private static bool slowMoAccessorsInitialized;
        private static Func<SimulationDataTable, int> getCurrentSlowMoFromTable;
        private static Func<SimulationDataTable, int> getPreviousSlowMoFromTable;
        private static Func<SimulationDataTable, bool> getDidSlowMoTriggerFromTable;
        private static Func<SimulationDataTable, int> getCurrentReservedFromTable;
        private static Func<SimulationDataTable, int> getPreviousReservedFromTable;
        private static Func<SpikeSimulationManager, int> getCurrentSlowMoFromManager;
        private static Func<SpikeSimulationManager, int> getCurrentReservedFromManager;
        private static Func<int> getBridgeSlowMoFrames;

        private void UpgradeLegacyAutoFitViewScaleIfNeeded()
        {
            if (!slowMoCameraZoomDisabledMigrated)
            {
                enableSlowMoCameraZoom = false;
                slowMoCameraZoomDisabledMigrated = true;
            }
            if (!v3CourtLiftViewportMigrated || !v3CourtApron365Migrated)
            {
                if (courtNearLineViewportY < 0.34f)
                {
                    courtNearLineViewportY = 0.365f;
                }
                if (bottomControlsReserve < 0.30f)
                {
                    bottomControlsReserve = 0.32f;
                }
                v3CourtLiftViewportMigrated = true;
                v3CourtApron365Migrated = true;
            }
            if (Mathf.Abs(autoFitViewScale - LegacyAutoFitViewScaleHalf) < 0.001f ||
                Mathf.Abs(autoFitViewScale - LegacyAutoFitViewScaleMid) < 0.001f ||
                Mathf.Abs(autoFitViewScale - LegacyAutoFitViewScaleThreeQuarter) < 0.001f)
            {
                autoFitViewScale = DefaultAutoFitViewScale;
            }
            if (!v35CameraPunchAndFramingMigrated)
            {
                if (spikeHitPunchMaxAmplitudeMeters < 0.08f)
                {
                    spikeHitPunchMaxAmplitudeMeters = 0.175f;
                }
                if (spikeHitPunchDurationSeconds < 0.06f)
                {
                    spikeHitPunchDurationSeconds = 0.095f;
                }
                enableSpecialVerticalFollow = true;
                if (verticalFollowWeight < 0.55f) verticalFollowWeight = 0.68f;
                if (specialBallHeightOffset < 1.75f) specialBallHeightOffset = 1.85f;
                if (specialBoomJumpElevation < 1.50f) specialBoomJumpElevation = 1.55f;
                v35CameraPunchAndFramingMigrated = true;
            }
            if (courtFramingScale < 0.80f)
            {
                courtFramingScale = useCandidate690mRallyFraming ? Candidate690mCourtFramingScale : DefaultCourtFramingScale;
            }
            else if (useCandidate690mRallyFraming && Mathf.Abs(courtFramingScale - DefaultCourtFramingScale) < 0.005f)
            {
                courtFramingScale = Candidate690mCourtFramingScale;
            }
            if (autoFitCourt &&
                (Mathf.Abs(targetOrthographicSize - LegacyCourtVCamOrthoSize) < 0.02f ||
                 Mathf.Abs(targetOrthographicSize - LegacyCourtVCamOrthoSizeSmall) < 0.02f))
            {
                targetOrthographicSize = DefaultCourtVCamOrthoSize;
            }
        }

        private float ComputeCeilingLockedMaxHalfHeight(float courtYMin)
        {
            float nearY = Mathf.Clamp(courtNearLineViewportY, 0.05f, 0.42f);
            float nearFactor = Mathf.Max(0.2f, 2f * (1f - nearY));
            float targetMaxCamTopWorldY = Mathf.Max(1f, maxTossApexMeters) +
                                          (Mathf.Max(0f, maxCameraTopMarginSimPx) / CourtGeometry.PixelsPerMeter);
            float framingScale = courtFramingScale >= 0.80f
                ? Mathf.Clamp(courtFramingScale, 0.80f, 1.80f)
                : DefaultCourtFramingScale;
            return Mathf.Max(0.5f, ((targetMaxCamTopWorldY - courtYMin) / nearFactor) * framingScale);
        }

        private void UpgradeLegacyBlueBackgroundColorIfNeeded()
        {
            if (backgroundColor.b > backgroundColor.r + 0.08f || backgroundColor.a < 0.99f)
            {
                backgroundColor = DefaultArenaCharcoalClearColor;
            }
            if (cam != null)
            {
                if (cam.clearFlags != CameraClearFlags.SolidColor)
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                }
                if (cam.backgroundColor != backgroundColor)
                {
                    cam.backgroundColor = backgroundColor;
                }
            }
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            UpgradeLegacyBlueBackgroundColorIfNeeded();
            autoFitCourt = true;
            UpgradeLegacyAutoFitViewScaleIfNeeded();
            arenaBackgroundOverscanEnsured = false;
            if (cachedCourtLineRenderer == null) arenaBackgroundLookupAttempted = false;
            ResolveArenaBackgroundWorldBounds();
            cameraZ = transform.position.z;
            cameraZInitialized = true;
            smoothedPosition = new Vector3(transform.position.x, transform.position.y, cameraZ);
            hasSmoothedPosition = true;
            lastAppliedCameraWorldPos = smoothedPosition;
            hasLastAppliedCameraWorldPos = true;
            BindSceneTable();
            UpdateFraming(0f);
        }

        private void OnEnable()
        {
            if (cam == null) cam = GetComponent<Camera>();
            UpgradeLegacyBlueBackgroundColorIfNeeded();
            autoFitCourt = true;
            UpgradeLegacyAutoFitViewScaleIfNeeded();
            arenaBackgroundOverscanEnsured = false;
            if (cachedCourtLineRenderer == null) arenaBackgroundLookupAttempted = false;
            BindSceneTable();
            if (!Application.isPlaying) ApplyFramingNow();
        }

        private void OnDisable()
        {
            ClearSpikeHitScreenPunch();
            ClearSelfImpactRollIfNeeded();
            if (subscribedTable != null)
            {
                subscribedTable.OnSnapshotCommitted -= OnTableSnapshotCommitted;
                subscribedTable = null;
            }
        }

        private void OnValidate()
        {
            spikeHitPunchMaxAmplitudeMeters = Mathf.Clamp(spikeHitPunchMaxAmplitudeMeters, 0f, 0.35f);
            spikeHitPunchDurationSeconds = Mathf.Clamp(spikeHitPunchDurationSeconds, 0.016f, 0.30f);
            fallbackImpactShakeTiltDegrees = Mathf.Clamp(fallbackImpactShakeTiltDegrees, 0f, MaxFallbackImpactShakeTiltDegrees);
            targetOrthographicSize = Mathf.Max(0.01f, targetOrthographicSize);
            slowMoZoomDuration = Mathf.Max(0.05f, slowMoZoomDuration);
            slowMoZoomOrthoSize = Mathf.Max(0.5f, slowMoZoomOrthoSize);
            slowMoZoomInSpeed = Mathf.Max(0.1f, slowMoZoomInSpeed);
            slowMoZoomReturnSpeed = Mathf.Max(0.1f, slowMoZoomReturnSpeed);
            minOffScreenArrowScale = Mathf.Max(0.05f, minOffScreenArrowScale);
            maxOffScreenArrowScale = Mathf.Max(minOffScreenArrowScale, maxOffScreenArrowScale);
            arrowMaxScaleHeightSpanRatio = Mathf.Max(0.10f, arrowMaxScaleHeightSpanRatio);
            arrowWidthToHeightAspect = Mathf.Clamp(arrowWidthToHeightAspect, 1.0f, 3.0f);
            highSpeedBallThresholdSimPx = Mathf.Max(1f, highSpeedBallThresholdSimPx);
            spikeAnimationHoldDuration = Mathf.Max(0f, spikeAnimationHoldDuration);
            spikeTargetBlendDuration = Mathf.Max(0.05f, spikeTargetBlendDuration);
            normalHorizontalSmoothTime = Mathf.Max(0.01f, normalHorizontalSmoothTime);
            highSpeedHorizontalSmoothTime = Mathf.Max(normalHorizontalSmoothTime, highSpeedHorizontalSmoothTime);
            highSpeedMaxCameraPanSpeed = Mathf.Max(1f, highSpeedMaxCameraPanSpeed);
            prepZoomInOrthoRatio = Mathf.Clamp(prepZoomInOrthoRatio, 0.5f, 1.2f);
            attackNormalOrthoRatio = Mathf.Clamp(attackNormalOrthoRatio, 0.5f, 1.5f);
            lastActZoomSmoothTime = Mathf.Max(0.01f, lastActZoomSmoothTime);
            postSlowMoReattachDuration = Mathf.Max(0.05f, postSlowMoReattachDuration);
            courtFramingScale = courtFramingScale < 0.80f
                ? DefaultCourtFramingScale
                : Mathf.Clamp(courtFramingScale, 0.80f, 1.80f);
            maxTossApexMeters = Mathf.Max(1f, maxTossApexMeters);
            maxCameraTopMarginSimPx = Mathf.Max(0f, maxCameraTopMarginSimPx);
            if (cam == null) cam = GetComponent<Camera>();
            UpgradeLegacyBlueBackgroundColorIfNeeded();
            if (!autoFitCourt && cam != null)
            {
                cam.orthographicSize = targetOrthographicSize;
                observedTargetOrthographicSize = targetOrthographicSize;
                appliedOrthographicSize = targetOrthographicSize;
                zoomInitialized = true;
            }
        }

        private void LateUpdate()
        {
            IsPausedWithSimulation = IsSimulationLayerPaused();
            if (IsPausedWithSimulation)
            {
                UpdateFraming(0f);
                return;
            }

            AdvanceSpikeHitScreenPunch(Time.deltaTime);

            float dt = Time.unscaledDeltaTime > 0.0001f
                ? Time.unscaledDeltaTime
                : (Time.deltaTime > 0.0001f ? Time.deltaTime : 0f);
            UpdateFraming(dt);
        }

        private static bool IsSimulationLayerPaused()
        {
            SpikeSimulationManager mgr = SpikeSimulationManager.Instance;
            if (mgr != null && (mgr.IsPaused || UIButtonInputTest.IsLayoutEditMode))
            {
                return true;
            }
            if (Time.timeScale <= 0.0001f)
            {
                return true;
            }
            return false;
        }

        /// <summary>Recomputes the fit for the current viewport without advancing follow smoothing.</summary>
        public void ApplyFramingNow() => UpdateFraming(0f);

        /// <summary>
        /// Locks the camera stationary at an exact world (X, Y) position and orthographic size across rallies
        /// and slow-motion events (clamped safely inside ArenaBackground bounds) until ClearFixedCameraOverride() is called.
        /// </summary>
        public void SetFixedCameraOverride(Vector2 worldXY, float orthoSize = -1f)
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (!cameraZInitialized)
            {
                cameraZ = transform.position.z;
                cameraZInitialized = true;
            }

            float fallbackOrtho = cam != null && cam.orthographicSize > 0.01f
                ? cam.orthographicSize
                : (lastBaseOrthographicSize > 0.01f ? lastBaseOrthographicSize : DefaultCourtVCamOrthoSize);
            float resolvedOrtho = orthoSize > 0.01f ? orthoSize : fallbackOrtho;

            isFixedCameraOverrideActive = true;
            fixedCameraOverrideWorldXY = worldXY;
            fixedCameraOverrideOrthoSize = Mathf.Max(0.5f, resolvedOrtho);

            shakeTimer = 0f;
            LastShakeOffset = Vector3.zero;
            ClearSpikeHitScreenPunch();
            ClearSelfImpactRollIfNeeded();
            powerClimaxImpulseElapsed = -1f;
            powerClimaxSawLiveFlight = false;
            CurrentPowerClimaxOrthoScale = 1f;
            wasPowerClimaxActiveLastFrame = false;
            slowMoZoomTimer = 0f;
            slowMoZoomBlend = 0f;
            cinemachineBlendProgress = 0f;
            slowMoOrthoVelocity = 0f;
            isSlowMoZoomRecovering = false;
            isApplyingSlowMoOrtho = false;
            courtVCamPriority = VCamBaseCourtPriority;
            ballZoomVCamPriority = VCamInactiveBallZoomPriority;
            ResetSlowMotionCameraFreezeState();

            Vector3 seedPos = new Vector3(worldXY.x, worldXY.y, cameraZ);
            smoothedPosition = seedPos;
            smoothingVelocity = Vector3.zero;
            hasSmoothedPosition = true;
            ballZoomVCamDampedPos = seedPos;
            ballZoomVCamVelocity = Vector3.zero;
            hasBallZoomVCamPos = true;

            UpdateFraming(0f);
        }

        /// <summary>
        /// Releases the stationary fixed-camera override and seeds live follow smoothing from the locked pose with zero velocity.
        /// </summary>
        public void ClearFixedCameraOverride()
        {
            if (!isFixedCameraOverrideActive)
            {
                return;
            }

            isFixedCameraOverrideActive = false;
            Vector3 currentLockedPos = hasLastAppliedCameraWorldPos
                ? lastAppliedCameraWorldPos
                : GetCurrentCameraWorldPos();
            currentLockedPos.z = cameraZInitialized ? cameraZ : transform.position.z;

            smoothedPosition = currentLockedPos;
            smoothingVelocity = Vector3.zero;
            hasSmoothedPosition = true;
            ballZoomVCamDampedPos = currentLockedPos;
            ballZoomVCamVelocity = Vector3.zero;
            hasBallZoomVCamPos = true;
            shakeTimer = 0f;
            LastShakeOffset = Vector3.zero;
            ClearSpikeHitScreenPunch();
            ResetSlowMotionCameraFreezeState();

            if (lastBaseOrthographicSize > 0.01f && cam != null && cam.orthographicSize > 0.01f)
            {
                CurrentLastActOrthoRatio = Mathf.Clamp(cam.orthographicSize / lastBaseOrthographicSize, 0.5f, 1.5f);
                lastActOrthoVelocity = 0f;
                lastActRatioInitialized = true;
            }
        }

        /// <summary>
        /// Triggers the 0.4s slow-motion camera zoom-in on the frozen camera spot (when freezeCameraDuringSlowMo is enabled),
        /// after which the camera smoothly returns to its normal orthographic size and live tracking.
        /// </summary>
        public void TriggerSlowMotionCameraZoom(float zoomHoldDuration = -1f)
        {
            if (isFixedCameraOverrideActive)
            {
                return;
            }
            if (freezeCameraDuringSlowMo && !IsCurrentBallDeadOnFloorBounce())
            {
                BeginSlowMotionCameraFreeze(drivenByTable: false);
            }

            if (!enableSlowMoCameraZoom)
            {
                slowMoZoomTimer = 0f;
                slowMoZoomBlend = 0f;
                cinemachineBlendProgress = 0f;
                slowMoOrthoVelocity = 0f;
                isSlowMoZoomRecovering = false;
                isApplyingSlowMoOrtho = false;
                return;
            }

            float duration = zoomHoldDuration > 0f ? zoomHoldDuration : slowMoZoomDuration;
            slowMoZoomTimer = Mathf.Max(0.01f, duration);
            slowMoOrthoVelocity = 0f;
            isSlowMoZoomRecovering = true;
            if (currentSlowMoOrthoSize <= 0.01f)
            {
                currentSlowMoOrthoSize = cam != null && cam.orthographicSize > 0.01f
                    ? cam.orthographicSize
                    : (lastBaseOrthographicSize > 0.01f ? lastBaseOrthographicSize : 4.60f);
            }
            SlowMoZoomTriggerCount++;
        }

        /// <summary>
        /// Deterministically advances the camera framing and slow-motion zoom state by dt seconds.
        /// </summary>
        public void SimulateSlowMoCameraStep(float dt)
        {
            if (cam == null) cam = GetComponent<Camera>();
            BindSceneTable();
            IsPausedWithSimulation = IsSimulationLayerPaused();
            bool prevSuppress = suppressSpikeHitPunchApply;
            suppressSpikeHitPunchApply = true;
            try
            {
                UpdateFraming(IsPausedWithSimulation ? 0f : Mathf.Max(0f, dt));
            }
            finally
            {
                suppressSpikeHitPunchApply = prevSuppress;
            }
        }

        /// <summary>
        /// Deterministically advances camera framing including pre-serve vs in-flight orthographic scale transitions by dt seconds.
        /// </summary>
        public void SimulateCameraZoomStep(float dt)
        {
            if (cam == null) cam = GetComponent<Camera>();
            BindSceneTable();
            IsPausedWithSimulation = IsSimulationLayerPaused();
            UpdateFraming(IsPausedWithSimulation ? 0f : Mathf.Max(0f, dt), forceLastActZoomEvaluation: true);
        }

        public static float GetSpikeTierShakeWorld(int spikeTier, float baseMediumShakeWorld = SpikeMediumImpactShakeWorld)
        {
            float scale = baseMediumShakeWorld / Mathf.Max(0.0001f, SpikeMediumImpactShakeWorld);
            if (spikeTier == 1) return SpikeLightImpactShakeWorld * scale;
            if (spikeTier == 3) return SpikeStrongImpactShakeWorld * scale;
            return baseMediumShakeWorld;
        }

        public void TriggerImpactShake(int spikeTier, int landingSideSign = 0)
        {
            if (!enableImpactShake || isFixedCameraOverrideActive) return;
            if (landingSideSign != 0)
            {
                LastImpactLandingSideSign = landingSideSign > 0 ? 1 : -1;
            }
            rallyLastSpikeTier = Mathf.Clamp(spikeTier, 0, 3);
            shakeTimer = shakeDurationSeconds;
            currentShakeMagnitude = GetSpikeTierShakeWorld(rallyLastSpikeTier, spikeImpactShakeWorld);
            ImpactShakeCount++;
        }

        /// <summary>
        /// Triggers a subtle 1-beat directional screen punch on airborne spike ball contact.
        /// Advances via Time.deltaTime in LateUpdate without modifying SlowMoFrozenPosition or P03 slow-mo freeze tests.
        /// </summary>
        public void TriggerSpikeHitScreenPunch(Vector2 worldDirection, float intensity01 = 1.0f)
        {
            if (spikeHitPunchMaxAmplitudeMeters <= 0.0001f)
            {
                ClearSpikeHitScreenPunch();
                return;
            }

            float sqrMag = worldDirection.sqrMagnitude;
            Vector2 dir = sqrMag > 1e-6f ? (worldDirection / Mathf.Sqrt(sqrMag)) : Vector2.right;
            float clampedIntensity = Mathf.Clamp(intensity01, 0.15f, 1.35f) * (isFixedCameraOverrideActive ? 0.52f : 1.0f);

            spikeHitPunchDir = dir;
            spikeHitPunchAmplitude = spikeHitPunchMaxAmplitudeMeters * clampedIntensity;
            spikeHitPunchElapsed = 0f;
            currentSpikeHitPunchOffset = Vector3.zero;
            spikeHitPunchActive = spikeHitPunchAmplitude > 1e-5f;
        }

        private void AdvanceSpikeHitScreenPunch(float deltaTime)
        {
            if (!spikeHitPunchActive)
            {
                currentSpikeHitPunchOffset = Vector3.zero;
                return;
            }

            float duration = Mathf.Max(0.016f, spikeHitPunchDurationSeconds);
            if (deltaTime > 0f)
            {
                spikeHitPunchElapsed += deltaTime;
            }

            float t = spikeHitPunchElapsed / duration;
            if (t >= 1f)
            {
                ClearSpikeHitScreenPunch();
                return;
            }

            float wave = Mathf.Sin(t * Mathf.PI) * (1f - t);
            Vector2 primary = spikeHitPunchDir * (spikeHitPunchAmplitude * wave);
            float perpMag = 0f;
            if (t < 0.5f)
            {
                float halfBeatT = t * 2f;
                perpMag = spikeHitPunchAmplitude * 0.18f * Mathf.Sin(halfBeatT * Mathf.PI) * (1f - halfBeatT);
            }

            Vector2 perpDir = new Vector2(-spikeHitPunchDir.y, spikeHitPunchDir.x);
            Vector2 totalOffset = primary + (perpDir * perpMag);
            currentSpikeHitPunchOffset = new Vector3(totalOffset.x, totalOffset.y, 0f);
        }

        private void ClearSpikeHitScreenPunch()
        {
            spikeHitPunchActive = false;
            spikeHitPunchElapsed = 0f;
            spikeHitPunchAmplitude = 0f;
            currentSpikeHitPunchOffset = Vector3.zero;
        }

        /// <summary>
        /// Records a 0.18s presentation-only SpikeStrong climax window while preserving 1.00x maxScale
        /// orthographic size (zero ortho shrink during live ball flight) when C++ slow-motion is not active.
        /// </summary>
        public void TriggerPowerClimaxImpulse()
        {
            if (isFixedCameraOverrideActive) return;
            SimulationDataTable table = boundTable != null ? boundTable : SimulationDataTable.Instance;
            EnsureSlowMoAccessorsInitialized();
            if (IsSlowMoZoomActive || isSlowMoCameraFrozen || slowMoZoomBlend > 0.001f ||
                ReadCurrentReservedHeader(table) > 0 || IsCurrentBallDeadOnFloorBounce())
            {
                return;
            }

            powerClimaxSawLiveFlight = TryReadBallRecord(out SimulationEntityRecord ball) &&
                                       ball.hasBallGameplayState &&
                                       ball.stateFrame == -1;
            powerClimaxImpulseElapsed = 0f;
            PowerClimaxImpulseTriggerCount++;
            CurrentPowerClimaxOrthoScale = 1f;
        }

        private static float EvaluatePowerClimaxEnvelope(float normalizedProgress)
        {
            float u = Mathf.Clamp01(normalizedProgress);
            if (u <= PowerClimaxAttackPhaseFraction)
            {
                float tIn = u / Mathf.Max(0.0001f, PowerClimaxAttackPhaseFraction);
                float inv = 1f - tIn;
                return 1f - inv * inv;
            }

            float tOut = (u - PowerClimaxAttackPhaseFraction) / Mathf.Max(0.0001f, 1f - PowerClimaxAttackPhaseFraction);
            return 1f - (tOut * tOut * (3f - 2f * tOut));
        }

        private void OnTableSnapshotCommitted(ulong tick)
        {
            EvaluateSlowMotionCameraEvent();
        }

        private void UpdateFraming(float deltaTime, bool forceLastActZoomEvaluation = false)
        {
            if (cam == null) return;
            UpgradeLegacyBlueBackgroundColorIfNeeded();
            if (!cameraZInitialized)
            {
                cameraZ = transform.position.z;
                cameraZInitialized = true;
            }

            float aspect = cam.aspect;
            if (aspect <= 0f || float.IsNaN(aspect) || float.IsInfinity(aspect)) return;

            Rect court = CourtGeometry.UnshiftedRequiredVisibleWorld;
            Rect required = Rect.MinMaxRect(
                court.xMin - horizontalMargin,
                court.yMin - verticalMargin,
                court.xMax + horizontalMargin,
                court.yMax + verticalMargin);
            LastRequiredRect = required;

            UpgradeLegacyAutoFitViewScaleIfNeeded();
            float autoFitAspect = autoFitViewScale < FullCourtFramingMinViewScale
                ? Mathf.Max(aspect, MinFloorLockedAutoFitAspect)
                : aspect;
            float usableHeight = 1f - topHudReserve - bottomControlsReserve;
            float courtHalfHeight = Mathf.Max(
                required.height * 0.5f / usableHeight,
                required.width * 0.5f / autoFitAspect);
            float characterHalfHeight = 0f;
            if (TryReadCharacterWorldSize(out Vector2 characterSize))
            {
                LastCharacterWorldSize = characterSize;
                characterHalfHeight = Mathf.Max(
                    characterSize.y / (2f * targetCharacterHeightFraction),
                    characterSize.x / (2f * autoFitAspect * targetCharacterWidthFraction));
            }
            else LastCharacterWorldSize = Vector2.zero;

            // Automatic framing applies autoFitViewScale * courtFramingScale and scales ceiling framing proportionally.
            float framingScale = Mathf.Clamp(courtFramingScale, 0.80f, 1.80f);
            float fitHalfHeight = Mathf.Max(courtHalfHeight * autoFitViewScale * framingScale, characterHalfHeight);
            if (capMaxOrthoToTossApex)
            {
                float ceilingLockedMaxHalfHeight = ComputeCeilingLockedMaxHalfHeight(court.yMin);
                fitHalfHeight = Mathf.Abs(autoFitViewScale - DefaultAutoFitViewScale) <= 0.01f
                    ? ceilingLockedMaxHalfHeight
                    : Mathf.Min(fitHalfHeight, ceilingLockedMaxHalfHeight);
            }
            float baseHalfHeight = ResolveOrthographicSize(fitHalfHeight);
            lastBaseOrthographicSize = baseHalfHeight;
            EnsureCinemachineRigInitialized(baseHalfHeight);
            EvaluateSlowMotionCameraEvent();
            float lastActRatio = EvaluateBallLastActCameraZoom(
                deltaTime,
                baseHalfHeight,
                court.yMin,
                forceLastActZoomEvaluation,
                out bool shouldLogCameraEvent,
                out ulong logTick,
                out int logEffectiveLastAct,
                out int logBallStateFrame,
                out float logTargetRatio);
            bool applyLastActZoom = (Application.isPlaying || forceLastActZoomEvaluation) && (autoFitCourt || deltaTime > 0.0001f);
            float effectiveBaseHalfHeight = applyLastActZoom
                ? (baseHalfHeight * lastActRatio)
                : baseHalfHeight;
            float halfHeight = AdvanceSlowMotionZoom(effectiveBaseHalfHeight, deltaTime);
            if (isSlowMoCameraFrozen && !slowMoFreezeDrivenByTable && slowMoZoomTimer <= 0f)
            {
                EndSlowMotionCameraFreeze();
            }

            SimulationEntityRecord preCheckBall = default;
            bool hasPreCheckBall = TryReadBallRecord(out preCheckBall);
            if (powerClimaxImpulseElapsed >= 0f && hasPreCheckBall && preCheckBall.hasBallGameplayState && preCheckBall.stateFrame == -1)
            {
                powerClimaxSawLiveFlight = true;
            }
            bool powerClimaxBlocked =
                IsSlowMoZoomActive ||
                isSlowMoCameraFrozen ||
                slowMoZoomBlend > 0.001f ||
                (hasPreCheckBall && preCheckBall.hasBallGameplayState &&
                 (preCheckBall.stateFrame > 0 || (powerClimaxSawLiveFlight && preCheckBall.stateFrame == 0)));

            bool powerClimaxStepGuard = wasPowerClimaxActiveLastFrame;
            if (powerClimaxBlocked)
            {
                powerClimaxImpulseElapsed = -1f;
                powerClimaxSawLiveFlight = false;
                CurrentPowerClimaxOrthoScale = 1f;
                wasPowerClimaxActiveLastFrame = false;
            }
            else if (powerClimaxImpulseElapsed >= 0f)
            {
                if (deltaTime > 0f)
                {
                    powerClimaxImpulseElapsed += deltaTime;
                }

                if (powerClimaxImpulseElapsed >= PowerClimaxImpulseDurationSeconds)
                {
                    powerClimaxImpulseElapsed = -1f;
                    powerClimaxSawLiveFlight = false;
                    CurrentPowerClimaxOrthoScale = 1f;
                    wasPowerClimaxActiveLastFrame = false;
                }
                else
                {
                    float pulse = EvaluatePowerClimaxEnvelope(powerClimaxImpulseElapsed / PowerClimaxImpulseDurationSeconds);
                    CurrentPowerClimaxOrthoScale = 1f - PowerClimaxOrthoPunchFraction * pulse;
                    halfHeight = Mathf.Max(0.5f, halfHeight * CurrentPowerClimaxOrthoScale);
                    wasPowerClimaxActiveLastFrame = true;
                    powerClimaxStepGuard = true;
                }
            }
            else
            {
                CurrentPowerClimaxOrthoScale = 1f;
                wasPowerClimaxActiveLastFrame = false;
            }

            if (isFixedCameraOverrideActive)
            {
                float lockedOrtho = fixedCameraOverrideOrthoSize > 0.01f
                    ? fixedCameraOverrideOrthoSize
                    : baseHalfHeight;
                effectiveBaseHalfHeight = lockedOrtho;
                halfHeight = lockedOrtho;
                courtVCamPriority = VCamBaseCourtPriority;
                ballZoomVCamPriority = VCamInactiveBallZoomPriority;
                slowMoZoomTimer = 0f;
                slowMoZoomBlend = 0f;
                cinemachineBlendProgress = 0f;
                slowMoOrthoVelocity = 0f;
                isSlowMoZoomRecovering = false;
                isApplyingSlowMoOrtho = false;
                ResetSlowMotionCameraFreezeState();
                powerClimaxImpulseElapsed = -1f;
                powerClimaxSawLiveFlight = false;
                CurrentPowerClimaxOrthoScale = 1f;
                wasPowerClimaxActiveLastFrame = false;
                powerClimaxStepGuard = false;
                shakeTimer = 0f;
                LastShakeOffset = Vector3.zero;
                ClearSpikeHitScreenPunch();
                ClearSelfImpactRollIfNeeded();
            }

            appliedOrthographicSize = halfHeight;
            cam.orthographicSize = halfHeight;
            LastCharacterScreenHeightFraction = LastCharacterWorldSize.y / (2f * halfHeight);
            LastCharacterScreenWidthFraction = LastCharacterWorldSize.x / (2f * halfHeight * aspect);

            float baseVisibleHeight = baseHalfHeight * 2f;
            float playableHalfBelowCenter = baseHalfHeight * (1f - 2f * bottomControlsReserve);
            float playableHalfAboveCenter = baseHalfHeight * (1f - 2f * topHudReserve);
            float usableWorldHeight = baseVisibleHeight * usableHeight;

            float fullCourtFramedY = required.center.y - baseVisibleHeight * (bottomControlsReserve - topHudReserve) * 0.5f;
            float nearLineOffsetBelowCenter = halfHeight * (1f - 2f * Mathf.Clamp(courtNearLineViewportY, 0.05f, 0.42f));
            float groundedFramedY = court.yMin + nearLineOffsetBelowCenter;
            bool useGroundedFraming = !autoFitCourt || autoFitViewScale < FullCourtFramingMinViewScale || usableWorldHeight < required.height;
            float baseFramedY = useGroundedFraming ? groundedFramedY : fullCourtFramedY;
            GroundLockedY = baseFramedY;

            Vector3 current = transform.position;
            Vector3 framed = new Vector3(required.center.x, baseFramedY, cameraZ);

            Vector3 goal = framed;
            BallTargetAvailable = false;
            IsSpecialVerticalFollowActive = false;
            LastLookAheadOffsetX = 0f;

            SimulationEntityRecord ballRecord = default;
            bool hasBallRecord = TryReadBallRecord(out ballRecord);

            float activeHorizontalSmoothTime = followSmoothTime > 0f ? followSmoothTime : 0f;
            float activeMaxHorizontalSpeed = Mathf.Infinity;

            if (followBall && hasBallRecord && TryComputeBallWorldTarget(ballRecord, out Vector3 ballTarget))
            {
                BallTargetAvailable = true;
                LastBallTargetWorld = ballTarget;

                // Track ball X horizontally with velocity look-ahead on fast Serve/Spike and subtle deadzone on vertical Set/Lob.
                float rawGoalX = ComputeHorizontalGoalX(ballTarget.x, ballRecord);

                // Evaluate high-speed spike camera hold & smooth damping so the spiker's strike animation is clearly visible
                // before the camera glides smoothly after a fast spiked ball.
                EvaluateHighSpeedSpikeCameraSmoothing(
                    ballTarget.x,
                    rawGoalX,
                    ballRecord,
                    deltaTime,
                    out float smoothedTargetX,
                    out float smoothedProxyBallX,
                    out activeHorizontalSmoothTime,
                    out activeMaxHorizontalSpeed);

                goal.x = smoothedTargetX;
                activeProxyTargetWorldX = smoothedProxyBallX;

                // Camera strictly follows horizontal X only; Y stays floor-anchored at GroundLockedY (baseFramedY).
                goal.y = baseFramedY;

                if (freezeCameraDuringSlowMo)
                {
                    // Anchor CM_BallZoomVCam on the frozen slow-mo camera spot instead of attaching to the moving ball.
                    if (hasSlowMoFrozenPos && (isSlowMoCameraFrozen || isPostSlowMoReattaching || slowMoZoomBlend > 0.0001f))
                    {
                        ballZoomVCamDampedPos = slowMoFrozenWorldPos;
                    }
                    else
                    {
                        ballZoomVCamDampedPos = new Vector3(goal.x, baseFramedY, cameraZ);
                    }
                    ballZoomVCamVelocity = Vector3.zero;
                    hasBallZoomVCamPos = true;
                }
                else
                {
                    // Legacy fallback when freezeCameraDuringSlowMo is disabled in Inspector.
                    Vector3 proxyBallTarget = new Vector3(smoothedProxyBallX, ballTarget.y, ballTarget.z);
                    Vector3 ballVCamTarget = ComposeCinemachineBallFramingTransposer(proxyBallTarget, goal, halfHeight, aspect, deltaTime);
                    if (slowMoZoomTimer > 0f || slowMoZoomBlend > 0.0001f)
                    {
                        float focusT = Mathf.Clamp01(slowMoBallFocusWeight * slowMoZoomBlend);
                        goal.x = Mathf.Lerp(goal.x, ballVCamTarget.x, focusT);
                    }
                }
            }
            else
            {
                LastBallTargetWorld = framed;
                activeProxyTargetWorldX = framed.x;
                smoothingVelocity = Vector3.zero;
                hasBallZoomVCamPos = false;
                hasActiveSpikeOrigin = false;
                spikeFollowThroughElapsed = 0f;
            }

            CurrentHorizontalSmoothTime = activeHorizontalSmoothTime;
            CurrentMaxHorizontalPanSpeed = activeMaxHorizontalSpeed;

            EvaluateRallyImpactShake(hasBallRecord, ballRecord, deltaTime);

            goal = ClampToCourtBounds(goal, halfHeight, aspect, required, framed);
            goal.y = baseFramedY;
            LastClampedTarget = goal;

            Vector3 finalPosition;
            if (isFixedCameraOverrideActive)
            {
                Vector3 lockedPos = new Vector3(fixedCameraOverrideWorldXY.x, fixedCameraOverrideWorldXY.y, cameraZ);
                smoothedPosition = lockedPos;
                smoothingVelocity = Vector3.zero;
                hasSmoothedPosition = true;
                LastShakeOffset = Vector3.zero;
                LastClampedTarget = lockedPos;
                GroundLockedY = lockedPos.y;
                finalPosition = lockedPos;
            }
            else if (freezeCameraDuringSlowMo && isSlowMoCameraFrozen && hasSlowMoFrozenPos)
            {
                // Freeze camera X/Y stationary right at slowMoFrozenWorldPos throughout the entire JumpSpike slow-motion window.
                ClearSelfImpactRollIfNeeded();
                slowMoFrozenWorldPos.z = cameraZ;
                smoothedPosition = slowMoFrozenWorldPos;
                smoothingVelocity = Vector3.zero;
                hasSmoothedPosition = true;
                LastShakeOffset = Vector3.zero;
                finalPosition = slowMoFrozenWorldPos;
            }
            else
            {
                if (pendingPostSlowMoLiveSeed)
                {
                    smoothedPosition = new Vector3(postSlowMoReattachStartPos.x, baseFramedY, cameraZ);
                    smoothingVelocity = Vector3.zero;
                    hasSmoothedPosition = true;
                    pendingPostSlowMoLiveSeed = false;
                }
                else if (!hasSmoothedPosition)
                {
                    smoothedPosition = BallTargetAvailable ? goal : new Vector3(current.x, baseFramedY, cameraZ);
                    hasSmoothedPosition = true;
                }

                float effectiveMaxHorizontalSpeed = isPostSlowMoCatchingUp
                    ? Mathf.Min(activeMaxHorizontalSpeed, PostSlowMoMaxCatchUpSpeed)
                    : activeMaxHorizontalSpeed;

                if (activeHorizontalSmoothTime <= 0f || deltaTime <= 0f)
                {
                    // Keep the established court framing immediately available to editor capture tools.
                    // Runtime follow uses LateUpdate with a positive unscaled delta.
                    if (BallTargetAvailable && activeHorizontalSmoothTime <= 0f) smoothedPosition = goal;
                    else if (!BallTargetAvailable) smoothedPosition = framed;
                    smoothedPosition.y = baseFramedY;
                    smoothingVelocity.y = 0f;
                }
                else
                {
                    smoothedPosition = Vector3.SmoothDamp(
                        smoothedPosition,
                        goal,
                        ref smoothingVelocity,
                        activeHorizontalSmoothTime,
                        effectiveMaxHorizontalSpeed,
                        deltaTime);
                    smoothedPosition.y = baseFramedY;
                    smoothingVelocity.y = 0f;
                }

                // Re-clamp the smoothed value so viewport resize/reset cannot temporarily reveal beyond
                // the court bounds, and synchronize smoothingVelocity if a bound is touched during zoom-out expansion.
                Vector3 preClampSmoothed = smoothedPosition;
                smoothedPosition = ClampToCourtBounds(smoothedPosition, halfHeight, aspect, required, framed);
                smoothedPosition.y = baseFramedY;
                if (Mathf.Abs(smoothedPosition.x - preClampSmoothed.x) > 0.0001f)
                {
                    if ((smoothedPosition.x > preClampSmoothed.x && smoothingVelocity.x < 0f) ||
                        (smoothedPosition.x < preClampSmoothed.x && smoothingVelocity.x > 0f))
                    {
                        smoothingVelocity.x = 0f;
                    }
                }
                smoothingVelocity.y = 0f;
                smoothedPosition.z = cameraZ;

                Vector3 livePosition = ApplyImpactShakeOffset(smoothedPosition, deltaTime, halfHeight, aspect, required, framed);
                livePosition.y = baseFramedY;
                livePosition.z = cameraZ;
                UpdateFallbackImpactShakeRoll(deltaTime);

                if (freezeCameraDuringSlowMo && isPostSlowMoReattaching)
                {
                    float reattachDuration = Mathf.Max(0.05f, postSlowMoReattachDuration);
                    if (deltaTime > 0f)
                    {
                        postSlowMoReattachElapsed = Mathf.Min(reattachDuration, postSlowMoReattachElapsed + deltaTime);
                    }

                    postSlowMoReattachProgress = Mathf.Clamp01(postSlowMoReattachElapsed / reattachDuration);
                    postSlowMoReattachBlendWeight = EvaluateQuinticSmoothStep(postSlowMoReattachProgress);
                    Vector3 frozenStart = new Vector3(postSlowMoReattachStartPos.x, postSlowMoReattachStartPos.y, cameraZ);
                    finalPosition = Vector3.Lerp(frozenStart, livePosition, postSlowMoReattachBlendWeight);
                    finalPosition.z = cameraZ;

                    if (postSlowMoReattachProgress >= 0.9999f)
                    {
                        finalPosition = livePosition;
                        isPostSlowMoReattaching = false;
                        postSlowMoReattachProgress = 1f;
                        postSlowMoReattachBlendWeight = 1f;
                    }
                }
                else
                {
                    finalPosition = livePosition;
                }

                if (!isPostSlowMoReattaching && isPostSlowMoCatchingUp &&
                    Mathf.Abs(smoothedPosition.x - goal.x) <= PostSlowMoCatchUpConvergeThreshold)
                {
                    isPostSlowMoCatchingUp = false;
                }

                if (deltaTime > 0f && (isPostSlowMoReattaching || isPostSlowMoCatchingUp || powerClimaxStepGuard) && hasLastAppliedCameraWorldPos)
                {
                    float maxAllowedStep = powerClimaxStepGuard && !isPostSlowMoReattaching && !isPostSlowMoCatchingUp
                        ? MaxPowerClimaxSingleFrameStepMeters
                        : MaxPostSlowMoSingleFrameStepMeters;
                    Vector2 prevXY = new Vector2(lastAppliedCameraWorldPos.x, lastAppliedCameraWorldPos.y);
                    Vector2 nextXY = new Vector2(finalPosition.x, finalPosition.y);
                    float stepDist = Vector2.Distance(prevXY, nextXY);
                    if (stepDist > maxAllowedStep)
                    {
                        Vector2 clampedXY = Vector2.MoveTowards(prevXY, nextXY, maxAllowedStep);
                        finalPosition = new Vector3(clampedXY.x, clampedXY.y, cameraZ);
                        if (!isPostSlowMoReattaching)
                        {
                            smoothedPosition.x = finalPosition.x;
                        }
                    }
                }
            }

            ClampFrustumToArenaBackground(
                ref finalPosition,
                ref halfHeight,
                ref effectiveBaseHalfHeight,
                aspect,
                out float rotHalfW,
                out float rotHalfH,
                out Rect bgBounds);

            if (isFixedCameraOverrideActive)
            {
                smoothedPosition = finalPosition;
                smoothingVelocity = Vector3.zero;
                hasSmoothedPosition = true;
                LastClampedTarget = finalPosition;
                GroundLockedY = finalPosition.y;
            }

            lastAppliedCameraWorldPos = finalPosition;
            hasLastAppliedCameraWorldPos = true;
            Vector3 courtVCamSyncPos = (isFixedCameraOverrideActive || (freezeCameraDuringSlowMo && (isSlowMoCameraFrozen || isPostSlowMoReattaching)))
                ? finalPosition
                : framed;
            Vector3 ballVCamSyncPos = isFixedCameraOverrideActive
                ? finalPosition
                : ((freezeCameraDuringSlowMo && hasSlowMoFrozenPos && (isSlowMoCameraFrozen || isPostSlowMoReattaching || slowMoZoomBlend > 0.0001f))
                    ? slowMoFrozenWorldPos
                    : (hasBallZoomVCamPos ? ballZoomVCamDampedPos : finalPosition));
            if (!isFixedCameraOverrideActive &&
                !(freezeCameraDuringSlowMo && isSlowMoCameraFrozen && hasSlowMoFrozenPos && Mathf.Abs(LastAppliedImpactRollDegrees) <= 0.001f))
            {
                courtVCamSyncPos = ClampCenterToRotatedBounds(courtVCamSyncPos, rotHalfW, rotHalfH, bgBounds);
                ballVCamSyncPos = ClampCenterToRotatedBounds(ballVCamSyncPos, rotHalfW, rotHalfH, bgBounds);
            }

            Vector3 renderedFinalPos = finalPosition;
            Vector3 renderedCourtVCamPos = courtVCamSyncPos;
            Vector3 renderedBallVCamPos = ballVCamSyncPos;
            if (spikeHitPunchActive && !suppressSpikeHitPunchApply)
            {
                renderedFinalPos = ClampCenterToRotatedBounds(finalPosition + currentSpikeHitPunchOffset, rotHalfW, rotHalfH, bgBounds);
                renderedCourtVCamPos = ClampCenterToRotatedBounds(courtVCamSyncPos + currentSpikeHitPunchOffset, rotHalfW, rotHalfH, bgBounds);
                renderedBallVCamPos = ClampCenterToRotatedBounds(ballVCamSyncPos + currentSpikeHitPunchOffset, rotHalfW, rotHalfH, bgBounds);
                LastRotatedFrustumWorldAABB = new Rect(
                    renderedFinalPos.x - rotHalfW,
                    renderedFinalPos.y - rotHalfH,
                    rotHalfW * 2f,
                    rotHalfH * 2f);
            }

            transform.position = renderedFinalPos;
            SyncCinemachineVirtualCameras(renderedCourtVCamPos, renderedBallVCamPos, effectiveBaseHalfHeight);
            appliedOrthographicSize = halfHeight;
            cam.orthographicSize = halfHeight;

            float visibleHeight = halfHeight * 2f;
            float visibleWidth = visibleHeight * aspect;
            LastVisibleRect = new Rect(
                transform.position.x - visibleWidth * 0.5f,
                transform.position.y - halfHeight,
                visibleWidth,
                visibleHeight);

            UpdateOffScreenBallArrow(halfHeight, aspect);

            if (shouldLogCameraEvent)
            {
#if UNITY_EDITOR
                if (logCameraDiagnostics)
                {
                    float unityCameraOrthoSize = cam != null
                        ? cam.orthographicSize
                        : (Camera.main != null ? Camera.main.orthographicSize : 0f);
                    float targetOrtho = baseHalfHeight * logTargetRatio;
                    string eventLabel = logEffectiveLastAct == SlideActionStateValue
                        ? "Slide"
                        : ((SimActionState)logEffectiveLastAct).ToString();
                    Debug.Log($"[CAMERA_LAST_ACT] tick={logTick} event={eventLabel}({logEffectiveLastAct}) stateFrame={logBallStateFrame} zoomIn={IsPrepZoomInActive} unityCamera.orthographicSize={unityCameraOrthoSize:F2} (targetOrtho={targetOrtho:F2})");
                }
#else
                _ = logCameraDiagnostics;
                _ = logTick;
                _ = logEffectiveLastAct;
                _ = logBallStateFrame;
                _ = logTargetRatio;
#endif
            }
        }

        private bool ShouldUnlockSpecialVerticalFollow(Vector3 ballTarget, float groundBaselineY)
        {
            if (!enableSpecialVerticalFollow)
            {
                return false;
            }

            if (ballTarget.y < groundBaselineY + specialBallHeightOffset)
            {
                return false;
            }

            SimulationDataTable table = boundTable != null ? boundTable : SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return false;
            }

            float floorWorldY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            if (table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player) &&
                IsCharacterInSpecialAirborneMoment(player, floorWorldY))
            {
                return true;
            }

            if (table.TryGetEntity(SimulationDataTable.ENTITY_OPPONENT_1, out SimulationEntityRecord opponent) &&
                IsCharacterInSpecialAirborneMoment(opponent, floorWorldY))
            {
                return true;
            }

            return false;
        }

        private bool IsCharacterInSpecialAirborneMoment(in SimulationEntityRecord entity, float floorWorldY)
        {
            bool airborne = !entity.isGrounded ||
                            entity.airborneState != SimAirborneState.Grounded;
            if (!airborne)
            {
                return false;
            }

            if (entity.hasCharacterActionState)
            {
                SimActionState action = (SimActionState)entity.actionStatus;
                if (action == SimActionState.Spike ||
                    action == SimActionState.SpikeLight ||
                    action == SimActionState.SpikeMedium ||
                    action == SimActionState.SpikeStrong)
                {
                    return true;
                }
            }

            if (entity.hasPosition)
            {
                float footWorldY = CourtGeometry.ToWorldY(entity.posY);
                if (footWorldY - floorWorldY >= specialBoomJumpElevation)
                {
                    return true;
                }
            }

            return false;
        }

        private float ResolveOrthographicSize(float fitHalfHeight)
        {
            if (!zoomInitialized)
            {
                zoomInitialized = true;
                observedTargetOrthographicSize = targetOrthographicSize;
                appliedOrthographicSize = cam.orthographicSize;
            }

            float size = (autoFitCourt || Application.isPlaying)
                ? fitHalfHeight
                : Mathf.Max(0.01f, targetOrthographicSize);
            if (!autoFitCourt && Application.isPlaying)
            {
                size = Mathf.Max(0.01f, targetOrthographicSize);
            }
            targetOrthographicSize = size;
            observedTargetOrthographicSize = size;
            if (!Application.isPlaying || !autoFitCourt)
            {
                appliedOrthographicSize = size;
                cam.orthographicSize = size;
            }
            isApplyingSlowMoOrtho = false;
            return size;
        }

        private float EvaluateBallLastActCameraZoom(
            float deltaTime,
            float baseHalfHeight,
            float courtYMin,
            bool forceEvaluation,
            out bool shouldLogEvent,
            out ulong currentTick,
            out int effectiveLastAct,
            out int ballStateFrame,
            out float targetRatio)
        {
            shouldLogEvent = false;
            currentTick = 0;
            effectiveLastAct = 0;
            ballStateFrame = 0;
            targetRatio = DefaultAttackNormalOrthoRatio;

            if (boundTable == null)
            {
                BindSceneTable();
                if (boundTable == null && SimulationDataTable.Instance != null)
                {
                    boundTable = SimulationDataTable.Instance;
                }
                if (boundTable == null && SpikeSimulationManager.Instance != null)
                {
                    boundTable = SpikeSimulationManager.Instance.DataTable;
                }
            }
            SimulationDataTable table = boundTable;
            if ((!Application.isPlaying && !forceEvaluation) || table == null || !table.IsInitialized ||
                !table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballEntity))
            {
                LastBallActionState = 0;
                IsPrepZoomInActive = false;
                CurrentLastActOrthoRatio = DefaultAttackNormalOrthoRatio;
                lastActOrthoVelocity = 0f;
                lastActRatioInitialized = false;
                inferredBallLastAct = 0;
                hasLoggedInitialLastActState = false;
                lastLoggedBallLastAct = -999;
                hasLoggedConvergenceForCurrentTarget = false;
                return DefaultAttackNormalOrthoRatio;
            }

            currentTick = table.CurrentTick;
            ballStateFrame = ballEntity.stateFrame;

            if (ballEntity.stateFrame == 0)
            {
                // Ball is in pre-serve Reset (held by the server before serve/toss).
                inferredBallLastAct = (int)SimActionState.None;
            }
            else if (ballEntity.stateFrame == -1)
            {
                bool launchedFromReset = lastObservedLastActStateFrame == 0;
                bool trajectoryChanged =
                    launchedFromReset ||
                    Mathf.Abs(ballEntity.ballSpeed - lastObservedBallTrajSpeed) > 0.001f ||
                    Mathf.Abs(ballEntity.trajA - lastObservedBallTrajA) > 0.0001f ||
                    Mathf.Abs(ballEntity.trajB - lastObservedBallTrajB) > 0.0001f;

                int characterAct = DetectActiveCharacterBallAction(table, trajectoryChanged);
                if (characterAct != (int)SimActionState.None)
                {
                    inferredBallLastAct = characterAct;
                }
                else if (launchedFromReset && inferredBallLastAct == (int)SimActionState.None)
                {
                    // Ball just launched from pre-serve Reset without an explicit Serve action -> LaunchAttackServe toss (Bump = 5).
                    inferredBallLastAct = (int)SimActionState.Bump;
                }
            }

            lastObservedLastActStateFrame = ballEntity.stateFrame;
            lastObservedBallTrajSpeed = ballEntity.ballSpeed;
            lastObservedBallTrajA = ballEntity.trajA;
            lastObservedBallTrajB = ballEntity.trajB;

            // Only force effectiveLastAct = None (0) when stateFrame == 0 (Reset).
            // During stateFrame > 0 (post-ground bounce after a Spike/Serve hits the floor), preserve the rally's lastAct
            // so the camera stays at 1.00x (4.95m) during the bounce and only zooms in to 0.80x (3.96m) on Reset (stateFrame == 0).
            effectiveLastAct = ballEntity.stateFrame == 0
                ? (int)SimActionState.None
                : (ballEntity.lastAct != 0 ? ballEntity.lastAct : inferredBallLastAct);

            if (ballEntity.stateFrame == -1 && effectiveLastAct == 0 && Mathf.Abs(ballEntity.ballSpeed) >= 18.0f)
            {
                effectiveLastAct = (int)SimActionState.SpikeStrong;
            }

            LastBallActionState = effectiveLastAct;

            float clampedPrepRatio = Mathf.Clamp(prepZoomInOrthoRatio, 0.5f, 1.2f);
            float clampedAttackRatio = Mathf.Clamp(attackNormalOrthoRatio, 0.5f, 1.5f);
            float maxScaleRatio = Mathf.Max(clampedPrepRatio, clampedAttackRatio);

            // Pre-serve (stateFrame == 0) keeps the 0.80x prep framing (plus PrepareAttackServe toss-apex preview).
            // Once the ball flies or bounces (stateFrame != 0), always expand to maxScale (1.00x) and never shrink.
            bool isPreServeReset = !ballEntity.hasBallGameplayState || ballEntity.stateFrame == 0;
            bool shouldZoomIn = isPreServeReset;
            IsPrepZoomInActive = shouldZoomIn;
            targetRatio = shouldZoomIn ? clampedPrepRatio : maxScaleRatio;

            bool isPrepareAttackServe =
                isPreServeReset &&
                ballEntity.hasBallTrajectory &&
                ballEntity.trajA < -1e-6f &&
                ballEntity.trajC > CourtGeometry.FloorY + 1f;

            if (isPrepareAttackServe && baseHalfHeight > 0.01f)
            {
                float ballH = (ballEntity.hasSize && ballEntity.sizeY > 0.01f)
                    ? ballEntity.sizeY
                    : DefaultAttackServeBallHeightSimPx;
                float tossPeakSimY = Mathf.Max(ballEntity.posY, ballEntity.trajC) + ballH;
                float neededCamTopWorldY = CourtGeometry.ToWorldY(tossPeakSimY + Mathf.Max(0f, maxCameraTopMarginSimPx));
                float nearY = Mathf.Clamp(courtNearLineViewportY, 0.05f, 0.42f);
                float neededHalfH = (neededCamTopWorldY - courtYMin) / Mathf.Max(0.2f, 2f * (1f - nearY));
                float minAllowedRatio = Mathf.Min(clampedPrepRatio, clampedAttackRatio);
                float neededRatio = Mathf.Clamp(neededHalfH / Mathf.Max(0.01f, baseHalfHeight), minAllowedRatio, maxScaleRatio);
                targetRatio = Mathf.Max(targetRatio, neededRatio);
                IsPrepZoomInActive = targetRatio < maxScaleRatio - 0.001f;
            }

            if (!lastActRatioInitialized || table.CurrentTick <= 1)
            {
                CurrentLastActOrthoRatio = targetRatio;
                lastActOrthoVelocity = 0f;
                lastActRatioInitialized = true;
            }
            else if (deltaTime > 0.0001f)
            {
                if (!isPreServeReset)
                {
                    if (lastActOrthoVelocity < 0f)
                    {
                        lastActOrthoVelocity = 0f;
                    }
                    if (CurrentLastActOrthoRatio > maxScaleRatio)
                    {
                        CurrentLastActOrthoRatio = maxScaleRatio;
                        lastActOrthoVelocity = 0f;
                    }
                }

                float smoothTime = Mathf.Max(0.01f, lastActZoomSmoothTime);
                CurrentLastActOrthoRatio = Mathf.SmoothDamp(
                    CurrentLastActOrthoRatio,
                    targetRatio,
                    ref lastActOrthoVelocity,
                    smoothTime,
                    Mathf.Infinity,
                    deltaTime);
                if (!isPreServeReset && CurrentLastActOrthoRatio > maxScaleRatio)
                {
                    CurrentLastActOrthoRatio = maxScaleRatio;
                    lastActOrthoVelocity = 0f;
                }
                if (Mathf.Abs(CurrentLastActOrthoRatio - targetRatio) <= 0.001f)
                {
                    CurrentLastActOrthoRatio = targetRatio;
                    lastActOrthoVelocity = 0f;
                }
            }

            bool stateChanged = !hasLoggedInitialLastActState ||
                                shouldZoomIn != lastLoggedPrepZoomIn ||
                                effectiveLastAct != lastLoggedBallLastAct;
            if (stateChanged)
            {
                hasLoggedConvergenceForCurrentTarget = Mathf.Abs(CurrentLastActOrthoRatio - targetRatio) <= 0.005f;
            }
            bool justConvergedToTarget = !stateChanged &&
                                         !hasLoggedConvergenceForCurrentTarget &&
                                         Mathf.Abs(CurrentLastActOrthoRatio - targetRatio) <= 0.005f;

            if (deltaTime > 0.0001f && (stateChanged || justConvergedToTarget))
            {
                hasLoggedInitialLastActState = true;
                lastLoggedPrepZoomIn = shouldZoomIn;
                lastLoggedBallLastAct = effectiveLastAct;
                if (justConvergedToTarget)
                {
                    hasLoggedConvergenceForCurrentTarget = true;
                }
                shouldLogEvent = true;
            }

            return CurrentLastActOrthoRatio;
        }

        private static readonly uint[] CharacterEntityIds =
        {
            SimulationDataTable.ENTITY_PLAYER,
            1u,
            SimulationDataTable.ENTITY_OPPONENT_1,
            4u
        };

        private static int DetectActiveCharacterBallAction(SimulationDataTable table, bool trajectoryChanged)
        {
            int detectedFromIntent = (int)SimActionState.None;
            for (int i = 0; i < CharacterEntityIds.Length; i++)
            {
                if (!table.TryGetEntity(CharacterEntityIds[i], out SimulationEntityRecord entity))
                {
                    continue;
                }

                if (entity.hasCharacterActionState)
                {
                    int status = entity.actionStatus;
                    if (status == (int)SimActionState.Serve ||
                        status == (int)SimActionState.Spike ||
                        status == (int)SimActionState.SpikeLight ||
                        status == (int)SimActionState.SpikeMedium ||
                        status == (int)SimActionState.SpikeStrong ||
                        status == SlideActionStateValue ||
                        status == (int)SimActionState.Bump ||
                        status == (int)SimActionState.Set)
                    {
                        return status;
                    }
                }

                if (trajectoryChanged && entity.hasCharacterIntent)
                {
                    int intent = entity.finalIntent;
                    if (intent == 8) detectedFromIntent = (int)SimActionState.Serve;
                    else if (intent == 2 || intent == 4) detectedFromIntent = (int)SimActionState.Spike;
                    else if (intent == 9) detectedFromIntent = (int)SimActionState.SpikeLight;
                    else if (intent == 10) detectedFromIntent = (int)SimActionState.SpikeMedium;
                    else if (intent == 11) detectedFromIntent = (int)SimActionState.SpikeStrong;
                    else if (intent == SlideActionStateValue) detectedFromIntent = SlideActionStateValue;
                    else if (intent == 5 || intent == 12 || intent == 13) detectedFromIntent = (int)SimActionState.Bump;
                    else if (intent == 6) detectedFromIntent = (int)SimActionState.Set;
                }
            }

            return detectedFromIntent;
        }

        private float AdvanceSlowMotionZoom(float baseHalfHeight, float deltaTime)
        {
            float targetZoomOrtho = Mathf.Clamp(slowMoZoomOrthoSize, 0.5f, Mathf.Max(0.5f, baseHalfHeight - 0.25f));
            courtVCamOrthoSize = baseHalfHeight;
            ballZoomVCamOrthoSize = targetZoomOrtho;

            if (!enableSlowMoCameraZoom)
            {
                slowMoZoomTimer = 0f;
                slowMoZoomBlend = 0f;
                cinemachineBlendProgress = 0f;
                slowMoOrthoVelocity = 0f;
                isSlowMoZoomRecovering = false;
                currentSlowMoOrthoSize = baseHalfHeight;
                courtVCamPriority = VCamBaseCourtPriority;
                ballZoomVCamPriority = VCamInactiveBallZoomPriority;
                isApplyingSlowMoOrtho = false;
                appliedOrthographicSize = baseHalfHeight;
                cam.orthographicSize = baseHalfHeight;
                return baseHalfHeight;
            }

            if (currentSlowMoOrthoSize <= 0.01f)
            {
                currentSlowMoOrthoSize = baseHalfHeight;
            }

            float zoomSpan = Mathf.Max(0.01f, baseHalfHeight - targetZoomOrtho);

            if (slowMoZoomTimer > 0f)
            {
                // CM_BallZoomVCam has higher priority (20 > 10) during the 0.40s zoom-in window.
                isSlowMoZoomRecovering = true;
                courtVCamPriority = VCamBaseCourtPriority;
                ballZoomVCamPriority = VCamActiveBallZoomPriority;

                if (useCinemachineZoomBlend)
                {
                    float effectiveBlendIn = Mathf.Clamp(
                        cinemachineBlendInTime * (14.0f / Mathf.Max(0.1f, slowMoZoomInSpeed)),
                        0.04f,
                        0.38f);
                    if (deltaTime > 0f)
                    {
                        slowMoZoomTimer = Mathf.Max(0f, slowMoZoomTimer - deltaTime);
                        cinemachineBlendProgress = Mathf.MoveTowards(
                            cinemachineBlendProgress,
                            1f,
                            deltaTime / effectiveBlendIn);
                    }
                    else if (cinemachineBlendProgress <= 0.0001f && !IsPausedWithSimulation)
                    {
                        cinemachineBlendProgress = Mathf.MoveTowards(0f, 1f, (1f / 60f) / effectiveBlendIn);
                    }

                    slowMoZoomBlend = EvaluateCinemachineEaseInOutCurve(cinemachineBlendProgress);
                    currentSlowMoOrthoSize = Mathf.Lerp(baseHalfHeight, targetZoomOrtho, slowMoZoomBlend);
                }
                else
                {
                    if (deltaTime > 0f)
                    {
                        slowMoZoomTimer = Mathf.Max(0f, slowMoZoomTimer - deltaTime);
                        float inRate = Mathf.Max(1f, (slowMoZoomInSpeed / zoomSpan) * 2.2f);
                        float inAlpha = 1f - Mathf.Exp(-inRate * deltaTime);
                        currentSlowMoOrthoSize = Mathf.Lerp(currentSlowMoOrthoSize, targetZoomOrtho, inAlpha);
                    }
                    float rawRatio = Mathf.Clamp01((baseHalfHeight - currentSlowMoOrthoSize) / zoomSpan);
                    slowMoZoomBlend = EvaluateCinemachineEaseInOutCurve(rawRatio);
                    cinemachineBlendProgress = rawRatio;
                }
                slowMoOrthoVelocity = 0f;
            }
            else if (isSlowMoZoomRecovering && (slowMoZoomBlend > 0.0001f || cinemachineBlendProgress > 0.0001f))
            {
                // 0.40s window expired -> drop CM_BallZoomVCam priority to 5 (< CM_CourtVCam priority 10)
                // so Cinemachine blends back to CM_CourtVCam using its EaseInOut S-curve at slowMoZoomReturnSpeed.
                courtVCamPriority = VCamBaseCourtPriority;
                ballZoomVCamPriority = VCamInactiveBallZoomPriority;

                if (useCinemachineZoomBlend)
                {
                    float returnSpeed = Mathf.Max(0.1f, slowMoZoomReturnSpeed);
                    float effectiveBlendOut = Mathf.Clamp(
                        Mathf.Max(0.12f, cinemachineBlendOutTime) * (5.5f / returnSpeed),
                        0.12f,
                        2.5f);
                    if (deltaTime > 0f)
                    {
                        cinemachineBlendProgress = Mathf.MoveTowards(
                            cinemachineBlendProgress,
                            0f,
                            deltaTime / effectiveBlendOut);
                    }

                    slowMoZoomBlend = EvaluateCinemachineEaseInOutCurve(cinemachineBlendProgress);
                    currentSlowMoOrthoSize = Mathf.Lerp(baseHalfHeight, targetZoomOrtho, slowMoZoomBlend);
                }
                else
                {
                    if (deltaTime > 0f)
                    {
                        float returnSpeed = Mathf.Max(0.1f, slowMoZoomReturnSpeed);
                        float returnSmoothTime = Mathf.Clamp(zoomSpan / (returnSpeed * 2.4f), 0.04f, 1.0f);
                        currentSlowMoOrthoSize = Mathf.SmoothDamp(
                            currentSlowMoOrthoSize,
                            baseHalfHeight,
                            ref slowMoOrthoVelocity,
                            returnSmoothTime,
                            returnSpeed * 1.45f,
                            deltaTime);
                    }
                    float rawRatio = Mathf.Clamp01((baseHalfHeight - currentSlowMoOrthoSize) / zoomSpan);
                    slowMoZoomBlend = EvaluateCinemachineEaseInOutCurve(rawRatio);
                    cinemachineBlendProgress = rawRatio;
                }

                if (Mathf.Abs(currentSlowMoOrthoSize - baseHalfHeight) <= 0.001f || cinemachineBlendProgress <= 0.0001f)
                {
                    currentSlowMoOrthoSize = baseHalfHeight;
                    slowMoZoomBlend = 0f;
                    cinemachineBlendProgress = 0f;
                    slowMoOrthoVelocity = 0f;
                    isSlowMoZoomRecovering = false;
                }
            }
            else
            {
                courtVCamPriority = VCamBaseCourtPriority;
                ballZoomVCamPriority = VCamInactiveBallZoomPriority;
                currentSlowMoOrthoSize = baseHalfHeight;
                slowMoZoomBlend = 0f;
                cinemachineBlendProgress = 0f;
                slowMoOrthoVelocity = 0f;
                isSlowMoZoomRecovering = false;
            }

            bool zoomModActive = slowMoZoomTimer > 0f || slowMoZoomBlend > 0.0001f;
            float activeHalfHeight = zoomModActive ? currentSlowMoOrthoSize : baseHalfHeight;
            isApplyingSlowMoOrtho = zoomModActive;
            appliedOrthographicSize = activeHalfHeight;
            cam.orthographicSize = activeHalfHeight;
            return activeHalfHeight;
        }

        /// <summary>
        /// Evaluates Cinemachine's signature CinemachineBlendDefinition.Style.EaseInOut S-curve
        /// (blended cubic Hermite + quintic Perlin smoothstep with zero first & second derivatives at t=0 and t=1).
        /// </summary>
        private static float EvaluateCinemachineEaseInOutCurve(float t)
        {
            float u = Mathf.Clamp01(t);
            float cubic = u * u * (3f - 2f * u);
            float quintic = u * u * u * (u * (u * 6f - 15f) + 10f);
            return Mathf.Lerp(cubic, quintic, 0.55f);
        }

        /// <summary>
        /// Evaluates C2-continuous quintic Perlin smoothstep w(u) = u^3 * (6u^2 - 15u + 10)
        /// with w(0)=0, w(1)=1, and zero first & second derivatives at both endpoints for teleport-free camera re-attachment.
        /// </summary>
        private static float EvaluateQuinticSmoothStep(float t)
        {
            float u = Mathf.Clamp01(t);
            return u * u * u * (u * (u * 6f - 15f) + 10f);
        }

        private Vector3 ComposeCinemachineBallFramingTransposer(
            Vector3 ballTarget,
            Vector3 courtGoal,
            float halfHeight,
            float aspect,
            float deltaTime)
        {
            float orthoW = Mathf.Max(0.5f, halfHeight * 2f * aspect);
            float deadW = orthoW * Mathf.Clamp(cinemachineBallDeadZoneWidth, 0f, 0.4f) * 0.5f;

            if (!hasBallZoomVCamPos)
            {
                ballZoomVCamDampedPos = new Vector3(ballTarget.x, GroundLockedY, cameraZ);
                ballZoomVCamVelocity = Vector3.zero;
                hasBallZoomVCamPos = true;
            }

            Vector3 desired = new Vector3(ballZoomVCamDampedPos.x, GroundLockedY, cameraZ);
            float dx = ballTarget.x - ballZoomVCamDampedPos.x;
            if (Mathf.Abs(dx) > deadW)
            {
                desired.x = ballTarget.x - Mathf.Sign(dx) * deadW;
            }

            if (deltaTime > 0.0001f && cinemachinePositionDamping > 0.001f)
            {
                ballZoomVCamDampedPos = Vector3.SmoothDamp(
                    new Vector3(ballZoomVCamDampedPos.x, GroundLockedY, cameraZ),
                    new Vector3(desired.x, GroundLockedY, cameraZ),
                    ref ballZoomVCamVelocity,
                    Mathf.Clamp(cinemachinePositionDamping * 0.5f, 0.02f, 0.5f),
                    Mathf.Infinity,
                    deltaTime);
                ballZoomVCamDampedPos.y = GroundLockedY;
                ballZoomVCamVelocity.y = 0f;
            }
            else
            {
                ballZoomVCamDampedPos = new Vector3(ballTarget.x, GroundLockedY, cameraZ);
                ballZoomVCamVelocity.y = 0f;
            }

            Vector3 blended = Vector3.Lerp(courtGoal, ballZoomVCamDampedPos, 0.92f);
            blended.y = GroundLockedY;
            return blended;
        }

        private void EnsureOffScreenBallArrowInitialized()
        {
            EnsureOffScreenArrowSpriteCreated();

            if (offScreenArrowTransform == null)
            {
                Transform existingArrow = transform.Find(OffScreenBallArrowObjectName);
                if (existingArrow == null)
                {
                    var go = new GameObject(OffScreenBallArrowObjectName);
                    go.layer = gameObject.layer;
                    existingArrow = go.transform;
                    existingArrow.SetParent(transform, false);
                }
                offScreenArrowTransform = existingArrow;
            }

            if (offScreenArrowRenderer == null && offScreenArrowTransform != null)
            {
                offScreenArrowRenderer = offScreenArrowTransform.GetComponent<SpriteRenderer>();
                if (offScreenArrowRenderer == null)
                {
                    offScreenArrowRenderer = offScreenArrowTransform.gameObject.AddComponent<SpriteRenderer>();
                }
            }

            if (offScreenArrowRenderer != null)
            {
                if (offScreenArrowRenderer.sprite != cachedOffScreenArrowSprite)
                {
                    offScreenArrowRenderer.sprite = cachedOffScreenArrowSprite;
                }
                offScreenArrowRenderer.sortingOrder = OffScreenArrowSortingOrder;
                offScreenArrowRenderer.color = offScreenArrowColor;
            }
        }

        private static void EnsureOffScreenArrowSpriteCreated()
        {
            if (cachedOffScreenArrowSprite != null)
            {
                return;
            }

            Texture2D tex = new Texture2D(OffScreenArrowTexWidth, OffScreenArrowTexHeight, TextureFormat.RGBA32, false)
            {
                name = "P03_OffScreenBallArrowTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[OffScreenArrowTexWidth * OffScreenArrowTexHeight];
            const float padY = 4f;
            const float padX = 4f;
            float usableH = OffScreenArrowTexHeight - 2f * padY;
            float halfUsableW = (OffScreenArrowTexWidth - 2f * padX) * 0.5f;
            float centerX = OffScreenArrowTexWidth * 0.5f;

            for (int y = 0; y < OffScreenArrowTexHeight; y++)
            {
                float ny = ((y + 0.5f) - padY) / usableH; // 0 = flat base, 1 = top apex
                for (int x = 0; x < OffScreenArrowTexWidth; x++)
                {
                    if (ny < 0f || ny > 1f)
                    {
                        pixels[y * OffScreenArrowTexWidth + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Upward-pointing flat-bottomed isosceles triangle (▲): halfWidth tapers linearly from halfUsableW at base (ny=0) to 0 at apex (ny=1).
                    float maxHalfWidthAtY = (1f - ny) * halfUsableW;
                    float dx = Mathf.Abs((x + 0.5f) - centerX);
                    float edgeSignedDist = maxHalfWidthAtY - dx;
                    float bottomSignedDist = (y + 0.5f) - padY;
                    float topSignedDist = (OffScreenArrowTexHeight - padY) - (y + 0.5f);
                    float signedDist = Mathf.Min(edgeSignedDist, Mathf.Min(bottomSignedDist, topSignedDist));

                    float alpha = Mathf.Clamp01(signedDist + 0.65f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * OffScreenArrowTexWidth + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            cachedOffScreenArrowSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, OffScreenArrowTexWidth, OffScreenArrowTexHeight),
                new Vector2(0.5f, 0.5f),
                OffScreenArrowTexHeight);
            cachedOffScreenArrowSprite.name = "P03_OffScreenBallArrowSprite";
            cachedOffScreenArrowSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        private void UpdateOffScreenBallArrow(float camHalfHeight, float aspect)
        {
            EnsureOffScreenBallArrowInitialized();

            float camCenterX = transform.position.x;
            float camCenterY = transform.position.y;
            float camTopY = camCenterY + camHalfHeight;
            CameraTopBoundaryY = camTopY;

            if (!enableOffScreenBallArrow || isFixedCameraOverrideActive || !BallTargetAvailable || camHalfHeight <= 0.001f)
            {
                IsOffScreenBallArrowVisible = false;
                CurrentOffScreenArrowScale = 0f;
                OffScreenBallHeightRatio = 0f;
                if (offScreenArrowRenderer != null)
                {
                    offScreenArrowRenderer.enabled = false;
                }
                return;
            }

            float ballX = LastBallTargetWorld.x;
            float ballY = LastBallTargetWorld.y;

            // Compare ball vertical Y coordinate against the camera's top vertical boundary camTopY.
            if (ballY <= camTopY)
            {
                IsOffScreenBallArrowVisible = false;
                CurrentOffScreenArrowScale = 0f;
                OffScreenBallHeightRatio = 0f;
                if (offScreenArrowRenderer != null)
                {
                    offScreenArrowRenderer.enabled = false;
                }
                return;
            }

            // Ball is above camTopY -> compute normalized vertical distance above camTopY relative to camera vertical height span.
            float heightAboveCamTop = ballY - camTopY;
            float heightSpan = Mathf.Max(0.1f, camHalfHeight * Mathf.Max(0.1f, arrowMaxScaleHeightSpanRatio));
            float heightRatio = Mathf.Clamp01(heightAboveCamTop / heightSpan);
            float minScale = Mathf.Max(0.05f, minOffScreenArrowScale);
            float maxScale = Mathf.Max(minScale, maxOffScreenArrowScale);
            float currentScale = Mathf.Lerp(minScale, maxScale, heightRatio);
            float widthScale = currentScale * Mathf.Clamp(arrowWidthToHeightAspect, 1.0f, 3.0f);

            float camHalfWidth = camHalfHeight * aspect;
            float horizontalInset = Mathf.Max(widthScale * 0.5f, camHalfWidth * Mathf.Clamp(arrowHorizontalEdgeInsetRatio, 0.02f, 0.25f));
            float minLocalX = -camHalfWidth + horizontalInset;
            float maxLocalX = camHalfWidth - horizontalInset;
            float desiredLocalX = ballX - camCenterX;
            float localArrowX = minLocalX <= maxLocalX ? Mathf.Clamp(desiredLocalX, minLocalX, maxLocalX) : desiredLocalX;

            float topInset = camHalfHeight * Mathf.Clamp(arrowTopEdgeInsetRatio, 0.04f, 0.35f);
            float localArrowY = camHalfHeight - topInset - (currentScale * 0.35f);
            float localArrowZ = -cameraZ;

            IsOffScreenBallArrowVisible = true;
            CurrentOffScreenArrowScale = currentScale;
            OffScreenBallHeightRatio = heightRatio;

            if (offScreenArrowTransform != null)
            {
                // Use camera-local coordinates & localRotation = identity so when the camera tilts (e.g. 20 deg on ground impact),
                // P03_OffScreenBallArrow tilts coherently with the camera's top edge instead of floating unrotated in world space.
                offScreenArrowTransform.localPosition = new Vector3(localArrowX, localArrowY, localArrowZ);
                offScreenArrowTransform.localRotation = Quaternion.identity;
                offScreenArrowTransform.localScale = new Vector3(widthScale, currentScale, 1f);
                OffScreenArrowWorldPosition = offScreenArrowTransform.position;
            }
            else
            {
                OffScreenArrowWorldPosition = new Vector3(camCenterX + localArrowX, camCenterY + localArrowY, 0f);
            }

            if (offScreenArrowRenderer != null)
            {
                offScreenArrowRenderer.color = offScreenArrowColor;
                offScreenArrowRenderer.enabled = true;
            }
        }

        private void EnsureCinemachineRigInitialized(float baseHalfHeight)
        {
            ProbeCinemachineTypesOnce();

            if (courtVCamTransform == null)
            {
                Transform existingCourt = transform.Find("CM_CourtVCam");
                if (existingCourt == null)
                {
                    var go = new GameObject("CM_CourtVCam");
                    existingCourt = go.transform;
                    existingCourt.SetParent(transform, false);
                }
                courtVCamTransform = existingCourt;
            }

            if (ballZoomVCamTransform == null)
            {
                Transform existingBall = transform.Find("CM_BallZoomVCam");
                if (existingBall == null)
                {
                    var go = new GameObject("CM_BallZoomVCam");
                    existingBall = go.transform;
                    existingBall.SetParent(transform, false);
                }
                ballZoomVCamTransform = existingBall;
            }

            if (ballZoomTargetProxy == null)
            {
                Transform existingProxy = transform.Find("CM_BallZoomTargetProxy");
                if (existingProxy == null)
                {
                    var go = new GameObject("CM_BallZoomTargetProxy");
                    existingProxy = go.transform;
                    existingProxy.SetParent(transform, false);
                }
                ballZoomTargetProxy = existingProxy;
            }

            bool allowGlobalCinemachineComponents =
                useCinemachineZoomBlend &&
                (gameObject.hideFlags & HideFlags.HideAndDontSave) == 0;

            if (cmBrainType != null && allowGlobalCinemachineComponents)
            {
                if (cinemachineBrainComponent == null)
                {
                    cinemachineBrainComponent = GetComponent(cmBrainType);
                    if (cinemachineBrainComponent == null)
                    {
                        cinemachineBrainComponent = gameObject.AddComponent(cmBrainType);
                    }
                }
                if (cinemachineBrainComponent is Behaviour brainBehaviour && brainBehaviour.enabled)
                {
                    // CameraFollow evaluates the Cinemachine EaseInOut blend and court clamp deterministically in UpdateFraming.
                    brainBehaviour.enabled = false;
                }
            }

            if (cmVCamType != null && allowGlobalCinemachineComponents && cinemachineBrainComponent != null)
            {
                if (courtVCamComponent == null && courtVCamTransform != null)
                {
                    courtVCamComponent = courtVCamTransform.GetComponent(cmVCamType);
                    if (courtVCamComponent == null)
                    {
                        courtVCamComponent = courtVCamTransform.gameObject.AddComponent(cmVCamType);
                    }
                }
                if (ballZoomVCamComponent == null && ballZoomVCamTransform != null)
                {
                    ballZoomVCamComponent = ballZoomVCamTransform.GetComponent(cmVCamType);
                    if (ballZoomVCamComponent == null)
                    {
                        ballZoomVCamComponent = ballZoomVCamTransform.gameObject.AddComponent(cmVCamType);
                    }
                }
                cinemachinePackageBound = courtVCamComponent != null && ballZoomVCamComponent != null;
            }
            else if (!allowGlobalCinemachineComponents)
            {
                cinemachinePackageBound = false;
            }

            cinemachineRigInitialized = courtVCamTransform != null && ballZoomVCamTransform != null;
        }

        private void SyncCinemachineVirtualCameras(Vector3 courtWorldPos, Vector3 ballWorldPos, float baseHalfHeight)
        {
            if (!cinemachineRigInitialized)
            {
                return;
            }

            float targetZoomOrtho = Mathf.Clamp(slowMoZoomOrthoSize, 0.5f, Mathf.Max(0.5f, baseHalfHeight - 0.25f));
            courtVCamOrthoSize = baseHalfHeight;
            ballZoomVCamOrthoSize = targetZoomOrtho;
            Quaternion camRotation = transform.rotation;
            float signedDutchZ = Mathf.DeltaAngle(0f, camRotation.eulerAngles.z);

            if (courtVCamTransform != null)
            {
                courtVCamTransform.SetPositionAndRotation(new Vector3(courtWorldPos.x, courtWorldPos.y, cameraZ), camRotation);
            }
            if (ballZoomVCamTransform != null)
            {
                ballZoomVCamTransform.SetPositionAndRotation(new Vector3(ballWorldPos.x, ballWorldPos.y, cameraZ), camRotation);
            }
            if (ballZoomTargetProxy != null)
            {
                if (freezeCameraDuringSlowMo && hasSlowMoFrozenPos && (isSlowMoCameraFrozen || isPostSlowMoReattaching || slowMoZoomBlend > 0.0001f))
                {
                    ballZoomTargetProxy.position = new Vector3(slowMoFrozenWorldPos.x, slowMoFrozenWorldPos.y, 0f);
                }
                else
                {
                    float proxyX = BallTargetAvailable ? activeProxyTargetWorldX : LastBallTargetWorld.x;
                    ballZoomTargetProxy.position = new Vector3(proxyX, LastBallTargetWorld.y, 0f);
                }
            }

            if (cinemachinePackageBound && cinemachineBrainComponent != null && cinemachineBrainComponent.gameObject == gameObject)
            {
                ApplyVCamComponentState(courtVCamComponent, ref courtVCamStateCache, courtVCamPriority, courtVCamOrthoSize, signedDutchZ, null);
                ApplyVCamComponentState(ballZoomVCamComponent, ref ballZoomVCamStateCache, ballZoomVCamPriority, ballZoomVCamOrthoSize, signedDutchZ, ballZoomTargetProxy);
            }
        }

        private static void ApplyVCamComponentState(
            Component vcam,
            ref VCamAppliedStateCache cache,
            int priority,
            float orthoSize,
            float dutchAngleZ,
            Transform followTarget)
        {
            if (vcam == null) return;

            bool sameComponent = cache.initialized && ReferenceEquals(cache.component, vcam);
            bool priorityDirty = !sameComponent || cache.priority != priority;
            bool followDirty = followTarget != null && (!sameComponent || !ReferenceEquals(cache.followTarget, followTarget));
            bool lensDirty = !sameComponent ||
                             Mathf.Abs(cache.orthoSize - orthoSize) > 0.0005f ||
                             Mathf.Abs(cache.dutchAngleZ - dutchAngleZ) > 0.0005f;

            if (!priorityDirty && !followDirty && !lensDirty)
            {
                return;
            }

            try
            {
                if (priorityDirty)
                {
                    if (cmSetPriorityDelegate != null)
                    {
                        cmSetPriorityDelegate(vcam, priority);
                    }
                    else if (cmVCamPriorityProp != null && cmVCamPriorityProp.PropertyType == typeof(int))
                    {
                        cmVCamPriorityProp.SetValue(vcam, priority);
                    }
                    else if (cmVCamPriorityField != null && cmVCamPriorityField.FieldType == typeof(int))
                    {
                        cmVCamPriorityField.SetValue(vcam, priority);
                    }
                }

                if (followDirty)
                {
                    if (cmSetFollowDelegate != null)
                    {
                        cmSetFollowDelegate(vcam, followTarget);
                    }
                    else if (cmVCamFollowProp != null)
                    {
                        cmVCamFollowProp.SetValue(vcam, followTarget);
                    }
                }

                if (lensDirty)
                {
                    if (cmSetLensOrthoAndDutchDelegate != null)
                    {
                        cmSetLensOrthoAndDutchDelegate(vcam, orthoSize, dutchAngleZ);
                    }
                    else if (cmVCamLensProp != null)
                    {
                        object lens = cmVCamLensProp.GetValue(vcam);
                        if (lens != null)
                        {
                            if (cmLensOrthoSizeField != null)
                                cmLensOrthoSizeField.SetValue(lens, orthoSize);
                            else if (cmLensOrthoSizeProp != null)
                                cmLensOrthoSizeProp.SetValue(lens, orthoSize);
                            if (cmLensDutchField != null)
                                cmLensDutchField.SetValue(lens, dutchAngleZ);
                            else if (cmLensDutchProp != null)
                                cmLensDutchProp.SetValue(lens, dutchAngleZ);
                            cmVCamLensProp.SetValue(vcam, lens);
                        }
                    }
                    else if (cmVCamLensField != null)
                    {
                        object lens = cmVCamLensField.GetValue(vcam);
                        if (lens != null)
                        {
                            if (cmLensOrthoSizeField != null)
                                cmLensOrthoSizeField.SetValue(lens, orthoSize);
                            else if (cmLensOrthoSizeProp != null)
                                cmLensOrthoSizeProp.SetValue(lens, orthoSize);
                            if (cmLensDutchField != null)
                                cmLensDutchField.SetValue(lens, dutchAngleZ);
                            else if (cmLensDutchProp != null)
                                cmLensDutchProp.SetValue(lens, dutchAngleZ);
                            cmVCamLensField.SetValue(vcam, lens);
                        }
                    }
                }

                cache.component = vcam;
                cache.initialized = true;
                cache.priority = priority;
                cache.orthoSize = orthoSize;
                cache.dutchAngleZ = dutchAngleZ;
                if (followTarget != null)
                {
                    cache.followTarget = followTarget;
                }
            }
            catch
            {
            }
        }

        private static void ProbeCinemachineTypesOnce()
        {
            if (cinemachineTypesProbed)
            {
                return;
            }
            cinemachineTypesProbed = true;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Assembly asm = assemblies[i];
                if (cmBrainType == null)
                {
                    cmBrainType = asm.GetType("Unity.Cinemachine.CinemachineBrain", false) ??
                                  asm.GetType("Cinemachine.CinemachineBrain", false);
                }
                if (cmVCamType == null)
                {
                    cmVCamType = asm.GetType("Unity.Cinemachine.CinemachineCamera", false) ??
                                 asm.GetType("Cinemachine.CinemachineVirtualCamera", false);
                }
            }

            if (cmVCamType != null)
            {
                cmVCamPriorityProp = cmVCamType.GetProperty("Priority", flags);
                cmVCamPriorityField = cmVCamType.GetField("Priority", flags) ?? cmVCamType.GetField("m_Priority", flags);
                cmVCamFollowProp = cmVCamType.GetProperty("Follow", flags);
                cmVCamLensProp = cmVCamType.GetProperty("Lens", flags) ?? cmVCamType.GetProperty("m_Lens", flags);
                cmVCamLensField = cmVCamType.GetField("Lens", flags) ?? cmVCamType.GetField("m_Lens", flags);
                Type lensType = cmVCamLensProp != null
                    ? cmVCamLensProp.PropertyType
                    : (cmVCamLensField != null ? cmVCamLensField.FieldType : null);
                if (lensType != null)
                {
                    cmLensOrthoSizeField = lensType.GetField("OrthographicSize", flags);
                    cmLensOrthoSizeProp = lensType.GetProperty("OrthographicSize", flags);
                    cmLensDutchField = lensType.GetField("Dutch", flags);
                    cmLensDutchProp = lensType.GetProperty("Dutch", flags);
                }

                CompileCinemachineVCamDelegates(lensType, flags);
            }
        }

        private static void CompileCinemachineVCamDelegates(Type lensType, BindingFlags flags)
        {
            try
            {
                if (cmVCamPriorityProp != null && cmVCamPriorityProp.CanWrite)
                {
                    ParameterExpression vParam = Expression.Parameter(typeof(Component), "vcam");
                    ParameterExpression pParam = Expression.Parameter(typeof(int), "priority");
                    UnaryExpression castV = Expression.Convert(vParam, cmVCamType);
                    Type prioType = cmVCamPriorityProp.PropertyType;
                    if (prioType == typeof(int))
                    {
                        cmSetPriorityDelegate = Expression.Lambda<Action<Component, int>>(
                            Expression.Assign(Expression.Property(castV, cmVCamPriorityProp), pParam),
                            vParam,
                            pParam).Compile();
                    }
                    else if (prioType.IsValueType && cmVCamPriorityProp.CanRead)
                    {
                        FieldInfo valField = prioType.GetField("Value", flags) ?? prioType.GetField("m_Value", flags);
                        PropertyInfo valProp = prioType.GetProperty("Value", flags);
                        FieldInfo enabledField = prioType.GetField("Enabled", flags);
                        if ((valField != null && valField.FieldType == typeof(int)) ||
                            (valProp != null && valProp.CanWrite && valProp.PropertyType == typeof(int)))
                        {
                            MemberExpression prioMember = Expression.Property(castV, cmVCamPriorityProp);
                            ParameterExpression prioLocal = Expression.Variable(prioType, "prio");
                            var stmts = new System.Collections.Generic.List<Expression>(4)
                            {
                                Expression.Assign(prioLocal, prioMember)
                            };
                            if (enabledField != null && enabledField.FieldType == typeof(bool))
                            {
                                stmts.Add(Expression.Assign(Expression.Field(prioLocal, enabledField), Expression.Constant(true)));
                            }
                            if (valField != null && valField.FieldType == typeof(int))
                            {
                                stmts.Add(Expression.Assign(Expression.Field(prioLocal, valField), pParam));
                            }
                            else if (valProp != null)
                            {
                                stmts.Add(Expression.Assign(Expression.Property(prioLocal, valProp), pParam));
                            }
                            stmts.Add(Expression.Assign(prioMember, prioLocal));
                            cmSetPriorityDelegate = Expression.Lambda<Action<Component, int>>(
                                Expression.Block(new[] { prioLocal }, stmts),
                                vParam,
                                pParam).Compile();
                        }
                    }
                }
                else if (cmVCamPriorityField != null && cmVCamPriorityField.FieldType == typeof(int))
                {
                    ParameterExpression vParam = Expression.Parameter(typeof(Component), "vcam");
                    ParameterExpression pParam = Expression.Parameter(typeof(int), "priority");
                    UnaryExpression castV = Expression.Convert(vParam, cmVCamType);
                    cmSetPriorityDelegate = Expression.Lambda<Action<Component, int>>(
                        Expression.Assign(Expression.Field(castV, cmVCamPriorityField), pParam),
                        vParam,
                        pParam).Compile();
                }
            }
            catch
            {
            }

            try
            {
                if (cmVCamFollowProp != null &&
                    cmVCamFollowProp.CanWrite &&
                    cmVCamFollowProp.PropertyType.IsAssignableFrom(typeof(Transform)))
                {
                    ParameterExpression vParam = Expression.Parameter(typeof(Component), "vcam");
                    ParameterExpression fParam = Expression.Parameter(typeof(Transform), "follow");
                    UnaryExpression castV = Expression.Convert(vParam, cmVCamType);
                    Expression rhs = cmVCamFollowProp.PropertyType == typeof(Transform)
                        ? (Expression)fParam
                        : Expression.Convert(fParam, cmVCamFollowProp.PropertyType);
                    cmSetFollowDelegate = Expression.Lambda<Action<Component, Transform>>(
                        Expression.Assign(Expression.Property(castV, cmVCamFollowProp), rhs),
                        vParam,
                        fParam).Compile();
                }
            }
            catch
            {
            }

            try
            {
                if (lensType != null && lensType.IsValueType)
                {
                    ParameterExpression vParam = Expression.Parameter(typeof(Component), "vcam");
                    ParameterExpression orthoParam = Expression.Parameter(typeof(float), "ortho");
                    ParameterExpression dutchParam = Expression.Parameter(typeof(float), "dutch");
                    UnaryExpression castV = Expression.Convert(vParam, cmVCamType);
                    MemberExpression lensMember = null;
                    if (cmVCamLensProp != null && cmVCamLensProp.CanRead && cmVCamLensProp.CanWrite)
                    {
                        lensMember = Expression.Property(castV, cmVCamLensProp);
                    }
                    else if (cmVCamLensField != null)
                    {
                        lensMember = Expression.Field(castV, cmVCamLensField);
                    }

                    if (lensMember != null)
                    {
                        ParameterExpression lensLocal = Expression.Variable(lensType, "lens");
                        var stmts = new System.Collections.Generic.List<Expression>(4)
                        {
                            Expression.Assign(lensLocal, lensMember)
                        };
                        if (cmLensOrthoSizeField != null && cmLensOrthoSizeField.FieldType == typeof(float))
                        {
                            stmts.Add(Expression.Assign(Expression.Field(lensLocal, cmLensOrthoSizeField), orthoParam));
                        }
                        else if (cmLensOrthoSizeProp != null && cmLensOrthoSizeProp.CanWrite && cmLensOrthoSizeProp.PropertyType == typeof(float))
                        {
                            stmts.Add(Expression.Assign(Expression.Property(lensLocal, cmLensOrthoSizeProp), orthoParam));
                        }

                        if (cmLensDutchField != null && cmLensDutchField.FieldType == typeof(float))
                        {
                            stmts.Add(Expression.Assign(Expression.Field(lensLocal, cmLensDutchField), dutchParam));
                        }
                        else if (cmLensDutchProp != null && cmLensDutchProp.CanWrite && cmLensDutchProp.PropertyType == typeof(float))
                        {
                            stmts.Add(Expression.Assign(Expression.Property(lensLocal, cmLensDutchProp), dutchParam));
                        }

                        stmts.Add(Expression.Assign(lensMember, lensLocal));
                        cmSetLensOrthoAndDutchDelegate = Expression.Lambda<Action<Component, float, float>>(
                            Expression.Block(new[] { lensLocal }, stmts),
                            vParam,
                            orthoParam,
                            dutchParam).Compile();
                    }
                }
            }
            catch
            {
            }
        }

        private Vector3 GetCurrentCameraWorldPos()
        {
            if (!cameraZInitialized)
            {
                cameraZ = transform.position.z;
                cameraZInitialized = true;
            }
            return new Vector3(transform.position.x, transform.position.y, cameraZ);
        }

        private bool IsCurrentBallDeadOnFloorBounce()
        {
            return TryReadBallRecord(out SimulationEntityRecord ball) &&
                   ball.hasBallGameplayState &&
                   ball.stateFrame > 0;
        }

        private void BeginSlowMotionCameraFreeze(bool drivenByTable, bool isFreshRetrigger = false)
        {
            Vector3 currentCamPos = hasLastAppliedCameraWorldPos
                ? new Vector3(lastAppliedCameraWorldPos.x, lastAppliedCameraWorldPos.y, cameraZInitialized ? cameraZ : transform.position.z)
                : GetCurrentCameraWorldPos();
            if (!isSlowMoCameraFrozen || isFreshRetrigger)
            {
                slowMoFrozenWorldPos = currentCamPos;
                hasSlowMoFrozenPos = true;
                SlowMoFreezeCount++;
            }

            isSlowMoCameraFrozen = true;
            slowMoFreezeDrivenByTable = slowMoFreezeDrivenByTable || drivenByTable;
            isPostSlowMoReattaching = false;
            isPostSlowMoCatchingUp = false;
            pendingPostSlowMoLiveSeed = false;
            postSlowMoReattachElapsed = 0f;
            postSlowMoReattachProgress = 0f;
            postSlowMoReattachBlendWeight = 0f;
            smoothedPosition = slowMoFrozenWorldPos;
            smoothingVelocity = Vector3.zero;
            hasSmoothedPosition = true;
            ballZoomVCamDampedPos = slowMoFrozenWorldPos;
            ballZoomVCamVelocity = Vector3.zero;
            hasBallZoomVCamPos = true;
        }

        private void EndSlowMotionCameraFreeze()
        {
            if (!isSlowMoCameraFrozen)
            {
                return;
            }

            isSlowMoCameraFrozen = false;
            slowMoFreezeDrivenByTable = false;
            postSlowMoReattachStartPos = hasSlowMoFrozenPos ? slowMoFrozenWorldPos : GetCurrentCameraWorldPos();
            isPostSlowMoReattaching = true;
            isPostSlowMoCatchingUp = true;
            pendingPostSlowMoLiveSeed = true;
            postSlowMoReattachElapsed = 0f;
            postSlowMoReattachProgress = 0f;
            postSlowMoReattachBlendWeight = 0f;
        }

        private void ResetSlowMotionCameraFreezeState()
        {
            isSlowMoCameraFrozen = false;
            slowMoFreezeDrivenByTable = false;
            isPostSlowMoReattaching = false;
            isPostSlowMoCatchingUp = false;
            pendingPostSlowMoLiveSeed = false;
            postSlowMoReattachElapsed = 0f;
            postSlowMoReattachProgress = 0f;
            postSlowMoReattachBlendWeight = 0f;
        }

        private void EvaluateSlowMotionCameraEvent()
        {
            if (isFixedCameraOverrideActive)
            {
                return;
            }
            if (boundTable == null && SimulationDataTable.Instance != null)
            {
                boundTable = SimulationDataTable.Instance;
            }
            SimulationDataTable table = boundTable;
            if (table == null || !table.IsInitialized)
            {
                return;
            }

            EnsureSlowMoAccessorsInitialized();
            int currentReserved = ReadCurrentReservedHeader(table);
            int previousReserved = ReadPreviousReservedHeader(table, lastObservedReservedHeader);
            ulong currentTick = table.CurrentTick;

            if (currentTick <= 1 && currentReserved <= 0)
            {
                lastObservedReservedHeader = 0;
                lastSlowMoEvaluatedTick = currentTick;
                slowMoBurstLatched = false;
                slowMoZoomTimer = 0f;
                slowMoZoomBlend = 0f;
                cinemachineBlendProgress = 0f;
                courtVCamPriority = VCamBaseCourtPriority;
                ballZoomVCamPriority = VCamInactiveBallZoomPriority;
                ClearSpikeHitScreenPunch();
                ResetSlowMotionCameraFreezeState();
                if (lastBaseOrthographicSize > 0.01f)
                {
                    currentSlowMoOrthoSize = lastBaseOrthographicSize;
                }
                return;
            }

            bool hasBall = table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball);
            bool isBallDeadOnFloorBounce = hasBall && ball.hasBallGameplayState && ball.stateFrame > 0;
            if (isBallDeadOnFloorBounce)
            {
                if (slowMoZoomTimer > 0f)
                {
                    slowMoZoomTimer = 0f;
                }
                if (isSlowMoCameraFrozen)
                {
                    EndSlowMotionCameraFreeze();
                }
                slowMoBurstLatched = true;
                lastObservedReservedHeader = currentReserved;
                lastSlowMoEvaluatedTick = currentTick;
                return;
            }

            if (currentTick == lastSlowMoEvaluatedTick && currentReserved == lastObservedReservedHeader)
            {
                return;
            }

            bool didTriggerFlag = ReadDidSlowMoTriggerFlag(table);
            bool risingFromTable = didTriggerFlag || (currentReserved > 0 && (previousReserved == 0 || currentReserved > previousReserved));
            bool risingFromObserved = currentReserved > 0 && (lastObservedReservedHeader == 0 || currentReserved > lastObservedReservedHeader);
            bool freshRetriggerWhileActive = currentReserved > 0 && lastObservedReservedHeader > 0 && currentReserved > lastObservedReservedHeader;
            bool shouldStartSlowMoBurst = ((!slowMoBurstLatched && (risingFromTable || risingFromObserved)) || freshRetriggerWhileActive);

            if (shouldStartSlowMoBurst)
            {
                slowMoBurstLatched = true;
                if (freezeCameraDuringSlowMo)
                {
                    BeginSlowMotionCameraFreeze(drivenByTable: true, isFreshRetrigger: freshRetriggerWhileActive);
                }
                if (enableSlowMoCameraZoom)
                {
                    TriggerSlowMotionCameraZoom(slowMoZoomDuration);
                }
            }
            else if (currentReserved > 0)
            {
                if (freezeCameraDuringSlowMo && isSlowMoCameraFrozen)
                {
                    slowMoFreezeDrivenByTable = true;
                }
            }
            else if (currentReserved <= 0 && !didTriggerFlag)
            {
                slowMoBurstLatched = false;
                if (isSlowMoCameraFrozen && slowMoFreezeDrivenByTable)
                {
                    EndSlowMotionCameraFreeze();
                }
            }

            lastObservedReservedHeader = currentReserved;
            lastSlowMoEvaluatedTick = currentTick;
        }

        private static bool ReadDidSlowMoTriggerFlag(SimulationDataTable table)
        {
            if (table != null && getDidSlowMoTriggerFromTable != null)
            {
                try
                {
                    return getDidSlowMoTriggerFromTable(table);
                }
                catch
                {
                }
            }
            return false;
        }

        private static int ReadCurrentReservedHeader(SimulationDataTable table)
        {
            int best = 0;
            if (table != null)
            {
                if (getCurrentSlowMoFromTable != null)
                {
                    try { best = Mathf.Max(best, getCurrentSlowMoFromTable(table)); } catch { }
                }
                if (getCurrentReservedFromTable != null)
                {
                    try { best = Mathf.Max(best, getCurrentReservedFromTable(table)); } catch { }
                }
            }

            SpikeSimulationManager mgr = SpikeSimulationManager.Instance;
            if (mgr != null)
            {
                if (getCurrentSlowMoFromManager != null)
                {
                    try { best = Mathf.Max(best, getCurrentSlowMoFromManager(mgr)); } catch { }
                }
                if (getCurrentReservedFromManager != null)
                {
                    try { best = Mathf.Max(best, getCurrentReservedFromManager(mgr)); } catch { }
                }
            }

            if (best <= 0 && getBridgeSlowMoFrames != null)
            {
                try { best = Mathf.Max(best, getBridgeSlowMoFrames()); } catch { }
            }

            return best;
        }

        private static int ReadPreviousReservedHeader(SimulationDataTable table, int fallbackPrevious)
        {
            if (table != null)
            {
                if (getPreviousSlowMoFromTable != null)
                {
                    try
                    {
                        int prevSlow = getPreviousSlowMoFromTable(table);
                        if (prevSlow >= 0) return prevSlow;
                    }
                    catch { }
                }
                if (getPreviousReservedFromTable != null)
                {
                    try
                    {
                        return getPreviousReservedFromTable(table);
                    }
                    catch { }
                }
            }

            return fallbackPrevious;
        }

        private static void EnsureSlowMoAccessorsInitialized()
        {
            if (slowMoAccessorsInitialized)
            {
                return;
            }
            slowMoAccessorsInitialized = true;

            getCurrentSlowMoFromTable =
                CompileIntGetter<SimulationDataTable>("SlowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("CurrentRallyState", "slowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("CurrentRallyState", "_padding0") ??
                CompileIntGetter<SimulationDataTable>("RallyRecord", "slowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("MatchRecord", "slowMoFramesRemaining");

            getPreviousSlowMoFromTable =
                CompileIntGetter<SimulationDataTable>("PreviousSlowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("PreviousRallyState", "slowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("PreviousRallyState", "_padding0");

            getDidSlowMoTriggerFromTable =
                CompileBoolGetter<SimulationDataTable>("DidSlowMotionTriggerThisTick");

            getCurrentReservedFromTable =
                CompileIntGetter<SimulationDataTable>("CurrentHeader", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("currentHeader", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("CurrentSnapshot", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("LastSnapshot", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("lastSnapshot", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("ReservedHeader");

            getPreviousReservedFromTable =
                CompileIntGetter<SimulationDataTable>("PreviousHeader", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("previousHeader", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("PreviousSnapshot", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("previousSnapshot", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("PreviousReservedHeader");

            getCurrentSlowMoFromManager =
                CompileIntGetter<SpikeSimulationManager>("LastNativeSnapshot", "rallyState", "slowMoFramesRemaining") ??
                CompileIntGetter<SpikeSimulationManager>("LastNativeSnapshot", "rallyState", "_padding0") ??
                CompileIntGetter<SpikeSimulationManager>("LastNativeSnapshot", "matchState", "slowMoFramesRemaining");

            getCurrentReservedFromManager =
                CompileIntGetter<SpikeSimulationManager>("LastNativeSnapshot", "reservedHeader") ??
                CompileIntGetter<SpikeSimulationManager>("LastNativeSnapshot", "header", "reservedHeader");

            MethodInfo bridgeMethod = typeof(SpikeNativeBridge).GetMethod(
                "GetSlowMoFramesRemaining",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (bridgeMethod != null && bridgeMethod.GetParameters().Length == 0)
            {
                try
                {
                    Expression call = Expression.Call(bridgeMethod);
                    Expression conv = bridgeMethod.ReturnType == typeof(int) ? call : Expression.Convert(call, typeof(int));
                    getBridgeSlowMoFrames = Expression.Lambda<Func<int>>(conv).Compile();
                }
                catch
                {
                }
            }
        }

        private static Func<TTarget, bool> CompileBoolGetter<TTarget>(string memberName)
        {
            if (string.IsNullOrEmpty(memberName)) return null;
            try
            {
                ParameterExpression param = Expression.Parameter(typeof(TTarget), "target");
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                PropertyInfo prop = typeof(TTarget).GetProperty(memberName, flags);
                if (prop != null && prop.PropertyType == typeof(bool))
                {
                    return Expression.Lambda<Func<TTarget, bool>>(Expression.Property(param, prop), param).Compile();
                }
                FieldInfo field = typeof(TTarget).GetField(memberName, flags);
                if (field != null && field.FieldType == typeof(bool))
                {
                    return Expression.Lambda<Func<TTarget, bool>>(Expression.Field(param, field), param).Compile();
                }
            }
            catch
            {
            }
            return null;
        }

        private static Func<TTarget, int> CompileIntGetter<TTarget>(params string[] memberChain)
        {
            if (memberChain == null || memberChain.Length == 0)
            {
                return null;
            }

            try
            {
                ParameterExpression param = Expression.Parameter(typeof(TTarget), "target");
                Expression current = param;
                Type currentType = typeof(TTarget);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                for (int i = 0; i < memberChain.Length; i++)
                {
                    string name = memberChain[i];
                    PropertyInfo prop = currentType.GetProperty(name, flags);
                    if (prop != null)
                    {
                        current = Expression.Property(current, prop);
                        currentType = prop.PropertyType;
                        continue;
                    }

                    FieldInfo field = currentType.GetField(name, flags);
                    if (field != null)
                    {
                        current = Expression.Field(current, field);
                        currentType = field.FieldType;
                        continue;
                    }

                    return null;
                }

                Expression converted = currentType == typeof(int)
                    ? current
                    : Expression.Convert(current, typeof(int));
                return Expression.Lambda<Func<TTarget, int>>(converted, param).Compile();
            }
            catch
            {
                return null;
            }
        }

        private float ComputeHorizontalGoalX(float ballWorldX, in SimulationEntityRecord ball)
        {
            float goalX = ballWorldX;
            if (!ball.hasBallGameplayState || ball.stateFrame != -1)
            {
                return goalX;
            }

            float rawVx = Mathf.Abs(ball.ballSpeed) > 0.01f ? ball.ballSpeed : ball.vx;
            float absRawVx = Mathf.Abs(rawVx);
            // Native C++ Serve/Spike speeds are 12.8..36 px/tick (at 60Hz), while synthetic tests may pass >= 96 px/s.
            float tickToPerSecond = (absRawVx >= 12f && absRawVx < 96f) ? (1f / SpikeSimulationManager.TickSeconds) : 1f;
            float ballVxWorld = (rawVx * tickToPerSecond) / CourtGeometry.PixelsPerMeter;
            lastAirborneBallSpeedWorld = ballVxWorld;

            float absVxWorld = Mathf.Abs(ballVxWorld);
            if (absVxWorld >= lookAheadMinSpeedWorld)
            {
                float lookAheadX = Mathf.Clamp(
                    ballVxWorld * horizontalLookAheadSeconds,
                    -maxHorizontalLookAheadWorld,
                    maxHorizontalLookAheadWorld);
                goalX += lookAheadX;
                LastLookAheadOffsetX = lookAheadX;
            }
            else if (absVxWorld < setDeadzoneMaxSpeedWorld && hasSmoothedPosition)
            {
                if (Mathf.Abs(goalX - smoothedPosition.x) <= horizontalSetDeadzoneWorld)
                {
                    goalX = smoothedPosition.x;
                }
            }

            return goalX;
        }

        private void EvaluateHighSpeedSpikeCameraSmoothing(
            float ballWorldX,
            float rawGoalX,
            in SimulationEntityRecord ball,
            float deltaTime,
            out float smoothedTargetX,
            out float smoothedProxyBallX,
            out float activeSmoothTime,
            out float activeMaxSpeed)
        {
            smoothedTargetX = rawGoalX;
            smoothedProxyBallX = ballWorldX;
            float baseNormalSmooth = followSmoothTime > 0f
                ? Mathf.Max(0.01f, normalHorizontalSmoothTime)
                : 0f;
            activeSmoothTime = baseNormalSmooth;
            activeMaxSpeed = Mathf.Infinity;

            if (!enableHighSpeedSpikeSmoothing)
            {
                hasActiveSpikeOrigin = false;
                spikeFollowThroughElapsed = 0f;
                return;
            }

            SimulationDataTable table = boundTable != null ? boundTable : SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized || !ball.hasBallGameplayState || ball.stateFrame == 0)
            {
                hasActiveSpikeOrigin = false;
                spikeFollowThroughElapsed = 0f;
                lastCommittedBallSpeedSimPx = 0f;
                wasCharacterSpikingLastTick = false;
                return;
            }

            float rawSimSpeed = Mathf.Abs(ball.ballSpeed) > 0.01f ? Mathf.Abs(ball.ballSpeed) : Mathf.Abs(ball.vx);
            // Normalize synthetic per-second test inputs (>= 96 px/s) to Sim px/tick at 60 Hz for consistent threshold comparison.
            float simSpeedPxPerTick = rawSimSpeed >= 96f ? (rawSimSpeed * SpikeSimulationManager.TickSeconds) : rawSimSpeed;
            float thresholdPx = Mathf.Max(1f, highSpeedBallThresholdSimPx);

            bool characterSpikingNow = false;
            float spikerWorldX = ballWorldX;
            if (table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player) &&
                IsCharacterSpikeAction(player) && player.hasPosition)
            {
                characterSpikingNow = true;
                spikerWorldX = SimulationEntityReader.AnchorWorld(player).x;
            }
            else if (table.TryGetEntity(SimulationDataTable.ENTITY_OPPONENT_1, out SimulationEntityRecord opponent) &&
                     IsCharacterSpikeAction(opponent) && opponent.hasPosition)
            {
                characterSpikingNow = true;
                spikerWorldX = SimulationEntityReader.AnchorWorld(opponent).x;
            }

            ulong currentTick = table.CurrentTick;
            if (currentTick != lastSpikeEvaluatedTick)
            {
                bool speedJumpedAboveThreshold = ball.stateFrame == -1 &&
                                                 simSpeedPxPerTick >= thresholdPx &&
                                                 (lastCommittedBallSpeedSimPx < thresholdPx * 0.85f ||
                                                  (characterSpikingNow && !wasCharacterSpikingLastTick));
                bool spikeActionRisingEdge = characterSpikingNow && !wasCharacterSpikingLastTick;

                if (spikeActionRisingEdge || speedJumpedAboveThreshold)
                {
                    hasActiveSpikeOrigin = true;
                    lastSpikeOriginWorldX = characterSpikingNow ? spikerWorldX : ballWorldX;
                    spikeFollowThroughElapsed = 0f;
                }

                lastCommittedBallSpeedSimPx = simSpeedPxPerTick;
                wasCharacterSpikingLastTick = characterSpikingNow;
                lastSpikeEvaluatedTick = currentTick;
            }

            float holdDuration = Mathf.Max(0f, spikeAnimationHoldDuration);
            float blendDuration = Mathf.Max(0.05f, spikeTargetBlendDuration);
            float totalSpikeWindow = holdDuration + blendDuration;

            if (hasActiveSpikeOrigin)
            {
                float stepDt = deltaTime > 0.0001f ? deltaTime : 0f;
                spikeFollowThroughElapsed += stepDt;

                if (spikeFollowThroughElapsed < totalSpikeWindow && ball.stateFrame == -1)
                {
                    float followBlendT = 0f;
                    if (spikeFollowThroughElapsed > holdDuration)
                    {
                        float u = Mathf.Clamp01((spikeFollowThroughElapsed - holdDuration) / blendDuration);
                        // Cubic Hermite ease-in-out S-curve: holds near spiker first, then smoothly accelerates toward ball X.
                        followBlendT = u * u * (3f - 2f * u);
                    }
                    else if (holdDuration > 0.001f)
                    {
                        // Subtle 15% drift during the initial hold window so the camera feels alive while keeping the spiker centered.
                        float uHold = Mathf.Clamp01(spikeFollowThroughElapsed / holdDuration);
                        followBlendT = 0.15f * (uHold * uHold);
                    }

                    smoothedTargetX = Mathf.Lerp(lastSpikeOriginWorldX, rawGoalX, followBlendT);
                    smoothedProxyBallX = Mathf.Lerp(lastSpikeOriginWorldX, ballWorldX, followBlendT);
                }
                else
                {
                    hasActiveSpikeOrigin = false;
                }
            }

            // Interpolate horizontal SmoothDamp time from normalHorizontalSmoothTime (0.14s) up to highSpeedHorizontalSmoothTime (0.42s)
            // when the ball is flying fast or within the post-spike follow-through window.
            float speedFactor = ball.stateFrame == -1
                ? Mathf.Clamp01((simSpeedPxPerTick - thresholdPx * 0.70f) / Mathf.Max(1f, thresholdPx * 0.65f))
                : 0f;
            if (hasActiveSpikeOrigin && spikeFollowThroughElapsed < totalSpikeWindow)
            {
                float windowFactor = 1f - Mathf.Clamp01(spikeFollowThroughElapsed / totalSpikeWindow);
                speedFactor = Mathf.Max(speedFactor, windowFactor);
            }

            if (baseNormalSmooth > 0f && speedFactor > 0.001f)
            {
                float highSmooth = Mathf.Max(baseNormalSmooth, highSpeedHorizontalSmoothTime);
                activeSmoothTime = Mathf.Lerp(baseNormalSmooth, highSmooth, speedFactor);
                float maxPan = Mathf.Max(1f, highSpeedMaxCameraPanSpeed);
                activeMaxSpeed = Mathf.Lerp(maxPan * 2.2f, maxPan, speedFactor);
            }
        }

        private void EvaluateRallyImpactShake(bool hasBall, in SimulationEntityRecord ball, float deltaTime)
        {
            SimulationDataTable table = boundTable != null ? boundTable : SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized)
            {
                return;
            }

            if (table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player))
            {
                UpdateRallySpikeTierFromCharacter(player, ref rallyHadSpike, ref rallyLastSpikeTier);
            }
            if (table.TryGetEntity(SimulationDataTable.ENTITY_OPPONENT_1, out SimulationEntityRecord opponent))
            {
                UpdateRallySpikeTierFromCharacter(opponent, ref rallyHadSpike, ref rallyLastSpikeTier);
            }
            if (hasBall && ball.lastAct != 0)
            {
                int ballActTier = ClassifyActionStateSpikeTier((SimActionState)ball.lastAct);
                if (ballActTier > 0)
                {
                    rallyHadSpike = true;
                    rallyLastSpikeTier = ballActTier;
                }
                else if (ball.lastAct == (int)SimActionState.Bump ||
                         ball.lastAct == (int)SimActionState.Set ||
                         ball.lastAct == (int)SimActionState.Serve ||
                         ball.lastAct == SlideActionStateValue)
                {
                    rallyLastSpikeTier = 0;
                }
            }

            ulong currentTick = table.CurrentTick;
            SimulationMatchRecord match = table.MatchRecord;
            int team0Score = match.leftScore;
            int team1Score = match.rightScore;
            int currentStateFrame = hasBall && ball.hasBallGameplayState ? ball.stateFrame : 0;
            int currentCollisionState = hasBall && ball.hasBallGameplayState ? ball.collisionState : 0;

            bool wasInitialized = rallyTrackingInitialized;
            ulong prevObservedTick = lastObservedTick;
            lastObservedTick = currentTick;
            bool isResetOrRewind = (!wasInitialized && currentTick <= 1) || (wasInitialized && currentTick < prevObservedTick);
            if (!wasInitialized || isResetOrRewind)
            {
                rallyTrackingInitialized = true;
                lastBallStateFrame = currentStateFrame;
                lastBallCollisionState = currentCollisionState;
                lastTeam0Score = team0Score;
                lastTeam1Score = team1Score;
                if (isResetOrRewind)
                {
                    rallyHadSpike = false;
                    rallyLastSpikeTier = 0;
                    rallyShookOnFloorBounce = false;
                    lastAirborneBallSpeedWorld = 0f;
                    shakeTimer = 0f;
                    powerClimaxImpulseElapsed = -1f;
                    powerClimaxSawLiveFlight = false;
                    CurrentPowerClimaxOrthoScale = 1f;
                    wasPowerClimaxActiveLastFrame = false;
                    LastShakeOffset = Vector3.zero;
                    ClearSpikeHitScreenPunch();
                    ClearSelfImpactRollIfNeeded();
                }
                return;
            }

            if (hasBall && ball.hasBallGameplayState && currentStateFrame == -1 && lastBallStateFrame > 0)
            {
                rallyShookOnFloorBounce = false;
            }

            if ((Application.isPlaying || deltaTime > 0.0001f) && enableImpactShake)
            {
                bool highSpeedOrSpiked = rallyHadSpike || Mathf.Abs(lastAirborneBallSpeedWorld) >= lookAheadMinSpeedWorld;
                bool floorImpact = hasBall && ball.hasBallGameplayState &&
                                   ((lastBallStateFrame == -1 && currentStateFrame >= 1) ||
                                    (lastBallCollisionState == 0 && currentCollisionState != 0 && highSpeedOrSpiked));
                bool pointScored = team0Score > lastTeam0Score || team1Score > lastTeam1Score;

                if (floorImpact)
                {
                    float netCenterWorldX = CourtGeometry.ToWorldX(CourtGeometry.NetX);
                    float impactWorldX;
                    if (BallTargetAvailable)
                    {
                        impactWorldX = LastBallTargetWorld.x;
                    }
                    else if (hasBall && ball.hasPosition)
                    {
                        float simCenterX = ball.posX + (ball.hasSize ? ball.sizeX * 0.5f : 0f);
                        impactWorldX = CourtGeometry.ToWorldX(simCenterX);
                    }
                    else
                    {
                        impactWorldX = netCenterWorldX;
                    }

                    LastImpactLandingSideSign = impactWorldX >= netCenterWorldX ? 1 : -1;
                    rallyShookOnFloorBounce = true;
                    shakeTimer = shakeDurationSeconds;
                    currentShakeMagnitude = GetSpikeTierShakeWorld(rallyLastSpikeTier, spikeImpactShakeWorld);
                    ImpactShakeCount++;
                }
                else if (pointScored && !rallyShookOnFloorBounce)
                {
                    // Direct score jump without a preceding floor-bounce shake (e.g., fault or synthetic score test):
                    // never read LastBallTargetWorld.x on Reset (stateFrame == 0) where the ball already teleported
                    // into the next server's hands; infer landing side from scoring team (team0 -> +1 right, team1 -> -1 left).
                    LastImpactLandingSideSign = team0Score > lastTeam0Score ? 1 : -1;
                    shakeTimer = shakeDurationSeconds;
                    currentShakeMagnitude = spikeImpactShakeWorld;
                    ImpactShakeCount++;
                }
            }

            if (hasBall && ball.hasBallGameplayState && currentStateFrame == 0)
            {
                rallyHadSpike = false;
                rallyLastSpikeTier = 0;
                rallyShookOnFloorBounce = false;
                lastAirborneBallSpeedWorld = 0f;
            }

            lastObservedTick = currentTick;
            lastBallStateFrame = currentStateFrame;
            lastBallCollisionState = currentCollisionState;
            lastTeam0Score = team0Score;
            lastTeam1Score = team1Score;
        }

        private static int ClassifyActionStateSpikeTier(SimActionState action)
        {
            if (action == SimActionState.SpikeLight) return 1;
            if (action == SimActionState.SpikeMedium) return 2;
            if (action == SimActionState.SpikeStrong || action == SimActionState.Spike) return 3;
            return 0;
        }

        private static void UpdateRallySpikeTierFromCharacter(
            in SimulationEntityRecord entity,
            ref bool hadSpike,
            ref int lastSpikeTier)
        {
            if (!entity.hasCharacterActionState) return;
            SimActionState action = (SimActionState)entity.actionStatus;
            int tier = ClassifyActionStateSpikeTier(action);
            if (tier > 0)
            {
                hadSpike = true;
                lastSpikeTier = tier;
            }
            else if (action == SimActionState.Bump || action == SimActionState.Set || action == SimActionState.Serve)
            {
                lastSpikeTier = 0;
            }
        }

        private static bool IsCharacterSpikeAction(in SimulationEntityRecord entity)
        {
            if (!entity.hasCharacterActionState)
            {
                return false;
            }
            SimActionState action = (SimActionState)entity.actionStatus;
            return action == SimActionState.Spike ||
                   action == SimActionState.SpikeLight ||
                   action == SimActionState.SpikeMedium ||
                   action == SimActionState.SpikeStrong;
        }

        private Vector3 ApplyImpactShakeOffset(
            Vector3 basePosition,
            float deltaTime,
            float halfHeight,
            float aspect,
            Rect required,
            Vector3 framed)
        {
            if (!enableImpactShake || shakeTimer <= 0f || shakeDurationSeconds <= 0.0001f || deltaTime <= 0f)
            {
                if (shakeTimer <= 0f)
                {
                    LastShakeOffset = Vector3.zero;
                }
                return basePosition;
            }

            shakeTimer = Mathf.Max(0f, shakeTimer - deltaTime);
            if (shakeTimer <= 0f)
            {
                LastShakeOffset = Vector3.zero;
                ClearSelfImpactRollIfNeeded();
                return basePosition;
            }

            float decay = Mathf.Clamp01(shakeTimer / shakeDurationSeconds);
            float phase = (1f - decay) * Mathf.PI * 10f;
            int sideSign = LastImpactLandingSideSign != 0 ? LastImpactLandingSideSign : 1;
            float offsetX = sideSign * Mathf.Sin(phase) * currentShakeMagnitude * decay;
            // Camera stays strictly floor-anchored on Y (horizontal-only shake offset).
            float offsetY = 0f;

            Vector3 shakeOffset = new Vector3(offsetX, offsetY, 0f);
            LastShakeOffset = shakeOffset;
            return ClampToCourtBounds(basePosition + shakeOffset, halfHeight, aspect, required, framed);
        }

        private void UpdateFallbackImpactShakeRoll(float deltaTime)
        {
            Presentation.Feedback.BallFeedbackPresenter feedbackPresenter = Presentation.Feedback.BallFeedbackPresenter.Instance;
            if (feedbackPresenter != null && feedbackPresenter.isActiveAndEnabled)
            {
                if (wroteSelfShakeRoll)
                {
                    ClearSelfImpactRollIfNeeded();
                }
                else
                {
                    lastSelfShakeRollZ = 0f;
                }
                return;
            }

            if (deltaTime <= 0f)
            {
                if (shakeTimer <= 0f && wroteSelfShakeRoll)
                {
                    ClearSelfImpactRollIfNeeded();
                }
                return;
            }

            float currentZ = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
            bool externalTiltActive =
                Mathf.Abs(currentZ) >= 0.01f &&
                (!wroteSelfShakeRoll || Mathf.Abs(Mathf.DeltaAngle(currentZ, lastSelfShakeRollZ)) >= 0.01f);

            if (externalTiltActive)
            {
                wroteSelfShakeRoll = false;
                lastSelfShakeRollZ = 0f;
                return;
            }

            if (Application.isPlaying &&
                enableImpactShake &&
                shakeTimer > 0f &&
                shakeDurationSeconds > 0.0001f &&
                fallbackImpactShakeTiltDegrees > 0.001f)
            {
                int sideSign = LastImpactLandingSideSign != 0 ? LastImpactLandingSideSign : 1;
                float decay = Mathf.Clamp01(shakeTimer / shakeDurationSeconds);
                float tiltAmp = Mathf.Clamp(fallbackImpactShakeTiltDegrees, 0f, MaxFallbackImpactShakeTiltDegrees);
                float selfRollZ = sideSign * tiltAmp * Mathf.Sin((1f - decay) * Mathf.PI) * decay;
                Vector3 euler = transform.eulerAngles;
                transform.rotation = Quaternion.Euler(euler.x, euler.y, selfRollZ);
                wroteSelfShakeRoll = true;
                lastSelfShakeRollZ = selfRollZ;
            }
            else if (wroteSelfShakeRoll)
            {
                ClearSelfImpactRollIfNeeded();
            }
        }

        private void ClearSelfImpactRollIfNeeded()
        {
            if (!wroteSelfShakeRoll)
            {
                lastSelfShakeRollZ = 0f;
                return;
            }

            float currentZ = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
            if (Mathf.Abs(Mathf.DeltaAngle(currentZ, lastSelfShakeRollZ)) < 0.02f)
            {
                Vector3 euler = transform.eulerAngles;
                transform.rotation = Quaternion.Euler(euler.x, euler.y, 0f);
            }

            wroteSelfShakeRoll = false;
            lastSelfShakeRollZ = 0f;
        }

        private Rect ResolveArenaBackgroundWorldBounds()
        {
            if (Application.isPlaying && !arenaBackgroundOverscanEnsured)
            {
                CourtLineRenderer.EnsureSceneArenaBackgroundOverscan(
                    ref cachedCourtLineRenderer,
                    ref arenaBackgroundLookupAttempted);
                if (cachedCourtLineRenderer != null || arenaBackgroundLookupAttempted)
                {
                    arenaBackgroundOverscanEnsured = true;
                }
            }

            Rect bgBounds = CourtLineRenderer.ArenaBackgroundWorldBounds;
            if (bgBounds.width <= 1f || bgBounds.height <= 1f)
            {
                bgBounds = CourtLineRenderer.DefaultArenaBackgroundWorldBounds;
            }
            CurrentArenaBackgroundBounds = bgBounds;
            return bgBounds;
        }

        private void ClampFrustumToArenaBackground(
            ref Vector3 finalPosition,
            ref float halfHeight,
            ref float effectiveBaseHalfHeight,
            float aspect,
            out float rotHalfW,
            out float rotHalfH,
            out Rect bgBounds)
        {
            bgBounds = ResolveArenaBackgroundWorldBounds();
            float signedTiltDeg = Mathf.DeltaAngle(0f, transform.eulerAngles.z);
            LastAppliedImpactRollDegrees = signedTiltDeg;
            float absTiltDeg = Mathf.Min(Mathf.Abs(signedTiltDeg), 89f);
            float absTiltRad = absTiltDeg * Mathf.Deg2Rad;
            float cosT = Mathf.Cos(absTiltRad);
            float sinT = Mathf.Sin(absTiltRad);

            float availHalfW = Mathf.Max(0.5f, bgBounds.width * 0.5f - ArenaBackgroundSafetyInsetWorld);
            float availHalfH = Mathf.Max(0.5f, bgBounds.height * 0.5f - ArenaBackgroundSafetyInsetWorld);
            float widthFactor = Mathf.Max(0.0001f, aspect * cosT + sinT);
            float heightFactor = Mathf.Max(0.0001f, aspect * sinT + cosT);
            float maxSafeHalfHeight = Mathf.Min(availHalfW / widthFactor, availHalfH / heightFactor);

            if (halfHeight > maxSafeHalfHeight)
            {
                halfHeight = maxSafeHalfHeight;
                appliedOrthographicSize = halfHeight;
                cam.orthographicSize = halfHeight;
                LastCharacterScreenHeightFraction = LastCharacterWorldSize.y / (2f * halfHeight);
                LastCharacterScreenWidthFraction = LastCharacterWorldSize.x / (2f * halfHeight * aspect);
            }

            if (effectiveBaseHalfHeight > maxSafeHalfHeight)
            {
                effectiveBaseHalfHeight = maxSafeHalfHeight;
            }

            float halfWidth = halfHeight * aspect;
            rotHalfW = halfWidth * cosT + halfHeight * sinT;
            rotHalfH = halfWidth * sinT + halfHeight * cosT;

            bool preserveExactSlowMoFreeze =
                freezeCameraDuringSlowMo &&
                isSlowMoCameraFrozen &&
                hasSlowMoFrozenPos &&
                absTiltDeg <= 0.001f;

            if (!preserveExactSlowMoFreeze)
            {
                finalPosition = ClampCenterToRotatedBounds(finalPosition, rotHalfW, rotHalfH, bgBounds);
                finalPosition.z = cameraZ;
                LastClampedTarget = ClampCenterToRotatedBounds(LastClampedTarget, rotHalfW, rotHalfH, bgBounds);
                if (!IsSpecialVerticalFollowActive && !isSlowMoCameraFrozen && !isPostSlowMoReattaching)
                {
                    GroundLockedY = finalPosition.y;
                }
            }

            LastRotatedFrustumWorldAABB = new Rect(
                finalPosition.x - rotHalfW,
                finalPosition.y - rotHalfH,
                rotHalfW * 2f,
                rotHalfH * 2f);
        }

        private Vector3 ClampCenterToRotatedBounds(Vector3 pos, float rotHalfW, float rotHalfH, Rect bgBounds)
        {
            float minBgX = bgBounds.xMin + ArenaBackgroundSafetyInsetWorld + rotHalfW;
            float maxBgX = bgBounds.xMax - ArenaBackgroundSafetyInsetWorld - rotHalfW;
            float minBgY = bgBounds.yMin + ArenaBackgroundSafetyInsetWorld + rotHalfH;
            float maxBgY = bgBounds.yMax - ArenaBackgroundSafetyInsetWorld - rotHalfH;
            pos.x = minBgX <= maxBgX ? Mathf.Clamp(pos.x, minBgX, maxBgX) : bgBounds.center.x;
            pos.y = minBgY <= maxBgY ? Mathf.Clamp(pos.y, minBgY, maxBgY) : bgBounds.center.y;
            pos.z = cameraZ;
            return pos;
        }

        private bool TryReadBallRecord(out SimulationEntityRecord ball)
        {
            ball = default;
            if (boundTable == null && SimulationDataTable.Instance != null)
                boundTable = SimulationDataTable.Instance;
            SimulationDataTable table = boundTable;
            return table != null && table.IsInitialized &&
                   table.TryGetEntity(SimulationDataTable.ENTITY_BALL, out ball);
        }

        private static bool TryComputeBallWorldTarget(in SimulationEntityRecord ball, out Vector3 target)
        {
            target = Vector3.zero;
            if (!ball.hasPosition || !ball.hasSize)
            {
                return false;
            }

            target = SimulationEntityReader.AnchorWorld(ball);
            return !float.IsNaN(target.x) && !float.IsInfinity(target.x) &&
                   !float.IsNaN(target.y) && !float.IsInfinity(target.y);
        }

        private bool TryReadCharacterWorldSize(out Vector2 size)
        {
            size = Vector2.zero;
            if (boundTable == null && SimulationDataTable.Instance != null)
                boundTable = SimulationDataTable.Instance;
            SimulationDataTable table = boundTable;
            if (table == null || !table.IsInitialized ||
                !table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player) ||
                !player.hasSize || player.sizeX <= 0f || player.sizeY <= 0f)
                return false;

            // Use the same authoritative native-to-world mapping as the court and entity reader.
            size.x = Mathf.Abs(CourtGeometry.ToWorldX(player.posX + player.sizeX) - CourtGeometry.ToWorldX(player.posX));
            size.y = Mathf.Abs(CourtGeometry.ToWorldY(player.posY + player.sizeY) - CourtGeometry.ToWorldY(player.posY));
            return size.x > 0f && size.y > 0f &&
                   !float.IsNaN(size.x) && !float.IsInfinity(size.x) &&
                   !float.IsNaN(size.y) && !float.IsInfinity(size.y);
        }

        private SimulationDataTable BindSceneTable()
        {
            if (boundTable != null && boundTable.gameObject.scene == gameObject.scene)
            {
                SubscribeToTable(boundTable);
                return boundTable;
            }

            boundTable = null;
            SimulationDataTable singleton = SimulationDataTable.Instance;
            if (singleton != null && singleton.gameObject.scene == gameObject.scene)
            {
                boundTable = singleton;
                SubscribeToTable(boundTable);
                return boundTable;
            }

            // The scene-wide fallback is an initialization lookup, never a LateUpdate poll.
            if (sceneTableSearchAttempted) return null;
            sceneTableSearchAttempted = true;
            SimulationDataTable[] tables = FindObjectsByType<SimulationDataTable>(FindObjectsInactive.Include);
            foreach (SimulationDataTable candidate in tables)
            {
                if (candidate != null && candidate.gameObject.scene == gameObject.scene)
                {
                    boundTable = candidate;
                    SubscribeToTable(boundTable);
                    return boundTable;
                }
            }
            return null;
        }

        private void SubscribeToTable(SimulationDataTable table)
        {
            if (subscribedTable == table)
            {
                return;
            }
            if (subscribedTable != null)
            {
                subscribedTable.OnSnapshotCommitted -= OnTableSnapshotCommitted;
            }
            subscribedTable = table;
            if (subscribedTable != null)
            {
                subscribedTable.OnSnapshotCommitted -= OnTableSnapshotCommitted;
                subscribedTable.OnSnapshotCommitted += OnTableSnapshotCommitted;
            }
        }

        private Vector3 ClampToCourtBounds(Vector3 desired, float halfHeight, float aspect, Rect required, Vector3 fallback)
        {
            Rect bounds = CourtGeometry.BigRectWorld;
            float halfWidth = halfHeight * aspect;

            float minX = halfWidth <= bounds.width * 0.5f
                ? bounds.xMin + halfWidth : bounds.xMax - halfWidth;
            float maxX = halfWidth <= bounds.width * 0.5f
                ? bounds.xMax - halfWidth : bounds.xMin + halfWidth;

            float playableHalfBelowCenter = halfHeight * (1f - 2f * bottomControlsReserve);
            float playableHalfAboveCenter = halfHeight * (1f - 2f * topHudReserve);
            float usableWorldHeight = playableHalfBelowCenter + playableHalfAboveCenter;

            float minY;
            float maxY;
            if (!autoFitCourt || autoFitViewScale < FullCourtFramingMinViewScale || usableWorldHeight < required.height)
            {
                Rect court = CourtGeometry.RequiredVisibleWorld;
                float nearLineOffsetBelowCenter = halfHeight * (1f - 2f * Mathf.Clamp(courtNearLineViewportY, 0.05f, 0.42f));
                minY = court.yMin + nearLineOffsetBelowCenter;
                float ceilingGoalY = required.yMax + ballTopPadding - playableHalfAboveCenter;
                float dynamicBallGoalY = BallTargetAvailable
                    ? LastBallTargetWorld.y + ballTopPadding - playableHalfAboveCenter
                    : ceilingGoalY;
                maxY = Mathf.Max(minY, Mathf.Max(ceilingGoalY, Mathf.Min(dynamicBallGoalY, required.yMax + halfHeight)));
            }
            else
            {
                minY = halfHeight <= bounds.height * 0.5f
                    ? bounds.yMin + halfHeight : bounds.yMax - playableHalfAboveCenter;
                maxY = halfHeight <= bounds.height * 0.5f
                    ? bounds.yMax - halfHeight : bounds.yMin + playableHalfBelowCenter;
            }

            desired.x = minX > maxX ? fallback.x : Mathf.Clamp(desired.x, minX, maxX);
            desired.y = minY > maxY ? fallback.y : Mathf.Clamp(desired.y, minY, maxY);
            desired.z = cameraZ;
            return desired;
        }
    }
}
