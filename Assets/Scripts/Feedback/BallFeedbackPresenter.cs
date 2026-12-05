using System;
using Assets.Table;
using Native;
using Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Presentation.Feedback
{
    /// <summary>
    /// Presentation-only feedback for the rendered native ball (Medieval Iron Sphere visual,
    /// forged-iron trail, ground spark burst, and synthesized metallic audio).
    /// It observes committed DataTable snapshots and never calls native APIs or writes simulation/entity state.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [DefaultExecutionOrder(32000)]
    public sealed class BallFeedbackPresenter : MonoBehaviour
    {
        public const string IronSphereSpriteName = "P03_MedievalIronSphereSprite";
        public static BallFeedbackPresenter Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstanceOnDomainReload()
        {
            Instance = null;
        }

        // Verified against MyGame/Source/Config/Match/MatchRuleConfig.h. Used only to avoid
        // emitting a landing cue for the native max-touch terminal branch.
        private const int NativeMaxTouchesPerTeam = 3;
        private const int NativeCharactersPerSide = 3;
        private const int ImpactParticleCount = 11;
        private const int GroundExplosionSpikeParticleCount = 15;
        private const float TeleportClearDistance = 3.0f;
        private const float TrailTeleportThresholdWorld = 1.15f;
        private const float MaxLaserBeamTailLength = 0.85f;
        private const float SpherePixelRadiusFraction = 0.5f;

        // RcTdc--AdaI, KIQbyAcdmSM & F_ds3BmnfSA (>= 80 km/h 0.5s Connecting Trail & Spike-Only Width Scaling) constants
        public const float NonSpikeBaselineTrailWidth = 0.08f;
        public const float SpikeMinTrailWidth = 0.21f;
        public const float SpikeMaxTrailWidth = 1.65f;
        public const float DefaultSimTrailBaseWidthPx = 6.40f;
        public const float DefaultSimTrailBaseV0 = 160.0f;
        public const float DefaultSimTrailBaseSpeed = 160.0f;
        public const float SimV0ToSpeedScale = 0.04f;
        public const float DefaultSimSlowTrailWidthPx = 6.40f;
        public const float DefaultSimFastTrailWidthPx = 19.20f;
        private const int ProceduralVfxTextureSize = 128;
        private const float HighSpeedConnectingThresholdSim = 6.40f;
        private const float HighSpeedConnectingTrailDuration = 0.50f;
        private const float LowSpeedMinTrailDuration = 0.24f;
        private const float LowSpeedMaxTrailDuration = 0.38f;
        private const float LowSpeedMinTrailWidth = 0.080f;
        private const float LowSpeedMaxTrailWidth = 0.120f;
        private const float HighSpeedMinTrailWidth = 0.210f;
        private const float HighSpeedMaxTrailWidth = 1.650f;
        private const float NormalRallyTrailWidthScale = 0.65f;
        private const float SonicRingShaftFraction = 0.35f;
        private const float SpikeContactMaxDistanceWorld = 2.5f;
        private const float MidAirBurstDuration = 0.28f;
        private const float OriginPuffDuration = 0.36f;
        private const float SpikeBeamMaxDuration = 0.22f;
        private const float SpikeContactFlashLengthMeters = 0.26f;
        private const int SpikeLightningVertexCount = 7;
        private const float GroundCrossRingDuration = 0.58f;
        private const float GroundExplosionDuration = 0.58f;
        private const float GroundSonicWaveStartRadius = 1.35f;
        private const float SingleBoomRingVideoTargetMaxRadius = 3.45f;
        private const float BoomJumpRingDuration = 0.52f;
        private const float GroundSonicWaveStagger = 0.09f;
        private const float GroundSonicWaveSingleLifetime = 0.40f;
        private const int GroundSonicWaveCount = 3;
        private const int ActiveSingleBoomRingCount = 1;
        private const float GroundEllipseAspectY = 0.36f;
        public const float GroundTiltBaseAngleDeg = 10.0f;
        public const float GroundTiltBaseSpeedKmh = 40.0f;
        private const float LegacyGroundTiltBaseSpeedKmhThreshold = 95.0f;
        public const float DefaultMaxGroundTiltAngleDeg = 20.0f;
        private const float MinGroundTiltMaxAngleDeg = 5.0f;
        private const float MaxGroundTiltMaxAngleDeg = 25.0f;
        private const float CameraTiltActiveEpsilonDeg = 0.0001f;
        private const float BackgroundEdgeSafetyMarginMeters = 0.04f;
        private const float DefaultGroundTiltAngleDeg = 20.0f;
        private const float DefaultGroundTiltPercent = DefaultGroundTiltAngleDeg / 90.0f;
        private const float DefaultGroundTiltDuration = 0.90f;
        private const float GroundTiltHoldPlateauFraction = 0.25f;
        private const float GroundExplosionStartScale = 1.26f;
        private const float GroundExplosionEndScale = 3.45f;
        private const float SpikeSpeedPopupDuration = 2.35f;
        private const float SimSpeedPopupDurationSeconds = 2.35f;
        private const float SimSpeedPopupPhase1Duration = 0.10f;
        private const float SimSpeedPopupPhase2Duration = 0.20f;
        private const float SimSpeedPopupPhase2End = 0.30f;
        private const float SimSpeedPopupHoldEnd = 2.00f;
        private const float SimSpeedPopupFadeDuration = 0.35f;
        private const float SimSpeedPopupRiseStartOffsetPx = 22.0f;
        private const float SimSpeedPopupRiseMidOffsetPx = 5.0f;
        private const float SimSpeedPopupFadeRiseOffsetPx = -6.0f;
        private const string SimSpeedPopupLeftPillText = "Tốc Độ";
        private const string SimSpeedPopupRightPillText = "Điểm chạm bóng";
        private const int SimSpeedPopupPillTexWidth = 160;
        private const int SimSpeedPopupPillTexHeight = 40;
        private const float SpikeSpeedPopupRiseHeight = 0.06f;
        private const int SpikeSpeedPopupFontSize = 72;
        private const int SpikeSpeedPopupUnitFontSize = 49;
        private const float SpikeSpeedPopupCharacterSize = 0.0425f;
        private const float SpikeSpeedPopupTargetScale = 2.0f;
        private const float SpikeSpeedPopupPeakScale = 3.2f;
        private const float SpikeSpeedPopupPopUpPhaseEnd = 0.18f;
        private const float SpikeSpeedPopupShrinkPhaseEnd = 0.48f;
        private const float SpikeSpeedPopupFadeStartProgress = 0.75f;
        private const float SpikeSpeedPopupOutlineOffset = 0.032f;
        private const int SpikeSpeedPopupOutlineCount = 8;
        private const float SpikeSpeedPopupTopCenterViewportOffsetRatio = 0.62f;
        private const float SimFloorReferencePx = 265.0f;
        private const float PointScoreRingDuration = 0.48f;
        private const float CrescentStartScale = 0.48f;
        private const float CrescentEndScale = 1.18f;
        private const float SpeedLinesStartScale = 0.42f;
        private const float SpeedLinesEndScale = 1.48f;
        private const float XSlashStartScale = 0.36f;
        private const float XSlashEndScale = 1.05f;
        private const float OriginPuffStartScale = 0.30f;
        private const float OriginPuffEndScale = 0.92f;
        private const float GroundRingStartScale = 1.14f;
        private const float GroundRingEndScale = 4.56f;
        private const float PointScoreRingStartScale = 0.45f;
        private const float PointScoreRingEndScale = 2.35f;
        private const int PointScoreParticleCount = 14;
        private const int MinSpikePopupKmh = 0;
        private const int MaxSpikePopupKmh = 2000;
        public const float SimTicksPerSecond = 60f;
        public const float MetersPerSecondToKmh = 3.6f;
        public const float SimPxPerTickToKmh = (SimTicksPerSecond / CourtGeometry.PixelsPerMeter) * MetersPerSecondToKmh;
        public const float TwoTickAverageToKmh = 0.5f * SimPxPerTickToKmh;
        private const int ParabolaTrajectoryTypeId = 1;
        private const float ParabolaCurvatureEpsilon = 1e-7f;
        private const float ContactHeightPrevTickTieBiasPx = 0.5f;
        private const float MinBallTrajectoryScaleGuard = 0.1f;
        private const float SpikeSpeedPopupOffsetY = 0.24f;
        private const float BeamWidthLight = 0.085f;
        private const float BeamWidthMedium = 0.135f;
        private const float BeamWidthStrong = 0.195f;
        private const float DefaultTrailMinVertexDistanceMeters = 0.01f;
        private const float MidAirTrajApexRiseThresholdPx = 0.10f;
        public const float PausedTrailHoldSeconds = 3600f;
        private const float FixedSimTickSeconds = 1f / 60f;
        private const float MaxSlowMoTrailLifetimeExtension = 0.45f;
        private const float MaxActiveRallyTrailTime = 0.95f;
        private const float SimPauseDetectionThresholdSeconds = 0.065f;
        private const float TrailWidthShrinkLerpRate = 7.5f;
        private const float TrailPostBounceDecayDuration = 0.55f;
        private const float TrailSlowMoExtensionDecayRate = 2.4f;

        // Attack Serve Trajectory Preview (PrepareAttackServe / Receive-hold in Reset) constants in C++ Sim Units (1.0x Source-of-Truth)
        private const float DefaultAttackServeBaseA = -13.0f;
        private const float DefaultAttackServeMaxA = -9.5f;
        private const float DefaultAttackServeBaseC = 425.0f;
        private const float DefaultAttackServeMaxC = 736.4667f;
        private const float LegacyAttackServeMaxC = 595.0f;
        private const float DefaultAttackServeTotalStep = 60.0f;
        private const float DefaultAttackServeTossV0 = 56.0f;
        public const float DefaultAttackServeDotSpacingSimPx = 28.0f;
        public const float DefaultAttackServeDotSizeSimPx = 16.0f;
        public const float DefaultAttackServeDotOutlineRatio = 0.28f;
        public const float DefaultAttackServeDotFlowSpeed = 2.4f;
        public const int AttackServeDotPoolSize = 48;
        private const int ArcSampleResolution = 128;
        private const int PrepareAttackServeIntentId = 12;
        private const int AttackServeDotTextureSize = 64;
        private const int AttackServeDotSortingOrder = 60;
        private const float AttackServeDotWorldZ = -0.5f;
        private const float AttackServeMaxApexToleranceC = 0.5f;
        private const float AttackServeMaxApexToleranceA = 0.00005f;
        private const float AttackServeRawANormalizationThreshold = 0.05f;
        private const float AttackServeRawANormalizationScale = -0.001f;
        private const float MinRealityScaleGuard = 0.01f;
        private const float BallTrajectoryRealityBaseline = 1.0f;
        private const float BallTrajectoryRealityScaleBlend = 0.5f;

        // P04 Reference Y3-ByVPWC-U: Hand-Contact Cartoon Explosion + Flight-Path Oval Sonic Boom Rings
        public const int HandStrikeExplosionPoolSize = 3;
        public const int FlightSonicRingPoolSize = 4;
        private const int StrikeExplosionTextureSize = 128;
        public const float DefaultHandExplosionForwardOffsetUnits = 0.18f;
        public const float DefaultHandCoreStarburstDurationSeconds = 0.14f;
        public const float DefaultHandCoreStarburstStartScale = 0.55f;
        public const float DefaultHandCoreStarburstEndScale = 1.55f;
        public const float DefaultHandSmokeRingDurationSeconds = 0.28f;
        public const float DefaultHandSmokeRingStartScale = 0.65f;
        public const float DefaultHandSmokeRingEndScale = 1.95f;
        public const float DefaultFlightSonicRingDistance1Units = 2.10f;
        public const float DefaultFlightSonicRingDistance2Units = 5.00f;
        private const float DefaultFlightSonicRingMinSpeedKmh = 45.0f;
        private const float LegacyFlightSonicRingMinSpeedKmhThreshold = 115.0f;
        private const bool DefaultEnableSecondFlightSonicRing = false;
        public const float DefaultFlightSonicRingDurationSeconds = 0.40f;
        public const float DefaultFlightSonicRingMinorStartScale = 0.42f;
        public const float DefaultFlightSonicRingMinorEndScale = 0.82f;
        public const float DefaultFlightSonicRingMajorStartScale = 1.50f;
        public const float DefaultFlightSonicRingMajorEndScale = 2.88f;
        public const float DefaultSecondFlightSonicRingScaleMultiplier = 0.85f;

        [Header("Trail (Input in C++ Sim Units: px & v0 Index)")]
        [Tooltip("Base trail width in C++ Sim pixels (px). Unity converts px -> meters via / CourtGeometry.PixelsPerMeter (80).")]
        [SerializeField, Min(0.1f)] private float trailBaseWidth = DefaultSimTrailBaseWidthPx;
        [Tooltip("Base ball v0 index in C++ Sim layer (chi so v0 cuoi cung, e.g. 160.0 in TrajectoryConfig.h). Unity converts v0 -> traj->speed via v0 * 0.04 (4/100).")]
        [SerializeField, Min(0.01f)] private float trailBaseSpeed = DefaultSimTrailBaseV0;
        [Tooltip("Dimensionless multiplier applied to (ballFinalV0 / trailBaseSpeed).")]
        [SerializeField, Min(0.01f)] private float trailSpeedMultiplier = 1.0f;
        [Tooltip("Low-speed trail duration in seconds.")]
        [SerializeField, Min(0.05f)] private float slowTrailDuration = 0.24f;
        [Tooltip("High-speed (>= 6.40 Sim speed / v0 >= 160) connecting trail duration in seconds.")]
        [SerializeField, Min(0.05f)] private float fastTrailDuration = 0.50f;
        [Tooltip("Minimum ball speed in C++ Sim units (|traj->speed|) required to emit trail.")]
        [SerializeField, Min(0f)] private float minimumTrailSpeed = 0.50f;

        private float slowTrailWidth = DefaultSimSlowTrailWidthPx;
        private float fastTrailWidth = DefaultSimFastTrailWidthPx;

        [Header("Impact & Ground Sonic Waves")]
        [SerializeField] private Color impactColor = new Color(0.88f, 0.97f, 1.00f, 0.46f);
        [SerializeField, Min(0.2f)] private float groundSonicWaveMaxRadius = SingleBoomRingVideoTargetMaxRadius;
        [SerializeField, Min(0.2f)] private float jumpSpikeGroundSonicWaveMaxRadius = SingleBoomRingVideoTargetMaxRadius;
        [SerializeField, Min(0.1f)] private float groundSonicWaveDuration = 0.58f;
        [SerializeField, Range(0.05f, 0.85f)] private float groundSonicWavePeakAlpha = 0.62f;
        [SerializeField, Range(0f, 100f)] private float slowMoTriggerChancePercent = 100f;
        [SerializeField, Min(0.1f)] private float groundTiltBaseAngleDeg = GroundTiltBaseAngleDeg;
        [SerializeField, Min(1.0f)] private float groundTiltBaseSpeedKmh = GroundTiltBaseSpeedKmh;
        [SerializeField, Range(5.0f, 25.0f)] private float maxGroundTiltAngleDegrees = DefaultMaxGroundTiltAngleDeg;
        [SerializeField, Range(0f, 0.50f)] private float jumpSpikeGroundTiltPercent = DefaultGroundTiltPercent;
        [SerializeField, Min(0.1f)] private float jumpSpikeGroundTiltDuration = DefaultGroundTiltDuration;
        [SerializeField] private bool showSimSpeedPopup = true;

        [Header("Audio — BGM vs SFX")]
        [Tooltip("Enable or mute Arena Background Music (BGM) independently of gameplay SFX.")]
        [SerializeField] private bool enableBgm = true;
        [Tooltip("Master volume (0..1) for Arena Background Music (BGM) only.")]
        [SerializeField, Range(0f, 1f)] private float arenaBgmVolume = 0.80f;
        [Space(4f)]
        [Tooltip("Enable or mute gameplay Sound Effects (SFX) independently of Arena BGM.")]
        [SerializeField] private bool enableSfx = true;
        [Tooltip("Master volume multiplier (0..1) for all 8 polyphonic SFX channels only.")]
        [SerializeField, Range(0f, 1f)] private float sfxMasterVolume = 1.0f;

        [Header("Audio — Per-Cue SFX Mix")]
        [SerializeField, Range(0f, 1f)] private float spikeVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float bumpVolume = 0.26f;
        [SerializeField, Range(0f, 1f)] private float groundImpactVolume = 0.56f;
        [SerializeField, Range(0f, 2f)] private float jumpSqueakBoomVolume = 1.0f;

        [Header("Attack Serve Trajectory Preview (Live C++ RAM Tuning)")]
        [SerializeField, HideInInspector] private bool initializedFromCppRamDefaults;
        [SerializeField] private float attackServeBaseA = DefaultAttackServeBaseA;
        [SerializeField] private float attackServeMaxA = DefaultAttackServeMaxA;
        [SerializeField] private float attackServeBaseC = DefaultAttackServeBaseC;
        [SerializeField] private float attackServeMaxC = DefaultAttackServeMaxC;
        [SerializeField] private float attackServeTotalStep = DefaultAttackServeTotalStep;
        [SerializeField] private float attackServeTossV0 = DefaultAttackServeTossV0;
        [SerializeField] private string cppRamPointerAddress = "0x0";
        [SerializeField, Min(4.0f)] private float attackServeDotSpacingSimPx = DefaultAttackServeDotSpacingSimPx;
        [SerializeField, Min(2.0f)] private float attackServeDotSizeSimPx = DefaultAttackServeDotSizeSimPx;
        [SerializeField, Range(0.05f, 0.60f)] private float attackServeDotOutlineRatio = DefaultAttackServeDotOutlineRatio;
        [SerializeField, Min(0.1f)] private float attackServeDotFlowSpeed = DefaultAttackServeDotFlowSpeed;

        [Header("P04 Strike Hand Explosion & Flight Sonic Rings")]
        [SerializeField] private float handExplosionForwardOffsetUnits = DefaultHandExplosionForwardOffsetUnits;
        [SerializeField, Min(0.02f)] private float handCoreStarburstDurationSeconds = DefaultHandCoreStarburstDurationSeconds;
        [SerializeField, Min(0.05f)] private float handCoreStarburstStartScale = DefaultHandCoreStarburstStartScale;
        [SerializeField, Min(0.05f)] private float handCoreStarburstEndScale = DefaultHandCoreStarburstEndScale;
        [SerializeField, Min(0.05f)] private float handSmokeRingDurationSeconds = DefaultHandSmokeRingDurationSeconds;
        [SerializeField, Min(0.05f)] private float handSmokeRingStartScale = DefaultHandSmokeRingStartScale;
        [SerializeField, Min(0.05f)] private float handSmokeRingEndScale = DefaultHandSmokeRingEndScale;
        [SerializeField, Min(0.10f)] private float flightSonicRingDistance1Units = DefaultFlightSonicRingDistance1Units;
        [SerializeField, Min(0.20f)] private float flightSonicRingDistance2Units = DefaultFlightSonicRingDistance2Units;
        [SerializeField, Min(0f)] private float flightSonicRingMinSpeedKmh = DefaultFlightSonicRingMinSpeedKmh;
        [SerializeField] private bool enableSecondFlightSonicRing = DefaultEnableSecondFlightSonicRing;
        [SerializeField, Min(0.05f)] private float flightSonicRingDurationSeconds = DefaultFlightSonicRingDurationSeconds;
        [SerializeField, Min(0.05f)] private float flightSonicRingMinorStartScale = DefaultFlightSonicRingMinorStartScale;
        [SerializeField, Min(0.05f)] private float flightSonicRingMinorEndScale = DefaultFlightSonicRingMinorEndScale;
        [SerializeField, Min(0.10f)] private float flightSonicRingMajorStartScale = DefaultFlightSonicRingMajorStartScale;
        [SerializeField, Min(0.10f)] private float flightSonicRingMajorEndScale = DefaultFlightSonicRingMajorEndScale;
        [SerializeField, Range(0.25f, 1.50f)] private float secondFlightSonicRingScaleMultiplier = DefaultSecondFlightSonicRingScaleMultiplier;

        private const string BoomJumpResourcePath = "Audio/BoomJump";
        private const string BoomJumpRelativeWavPath = "/Resources/Audio/BoomJump.wav";
        private const float BoomJumpPlaybackVolumeScale = 1.0f;
        private const float ArenaBgmMasterGain = 0.22f;
        private const int SfxPolyphonyChannelCount = 8;

        private static Sprite cachedIronSphereSprite;
        private static Texture2D cachedIronSphereTexture;
        private static Sprite cachedSonicCrescentSprite;
        private static Texture2D cachedSonicCrescentTexture;
        private static Sprite cachedRadialSpeedLinesSprite;
        private static Texture2D cachedRadialSpeedLinesTexture;
        private static Sprite cachedXSlashSparkSprite;
        private static Texture2D cachedXSlashSparkTexture;
        private static Sprite cachedOriginPuffRingSprite;
        private static Texture2D cachedOriginPuffRingTexture;
        private static Sprite cachedGoldenCrossRingSprite;
        private static Texture2D cachedGoldenCrossRingTexture;
        private static Sprite cachedGroundExplosionBurstSprite;
        private static Texture2D cachedGroundExplosionBurstTexture;
        private static Sprite cachedGroundSonicWaveSprite;
        private static Texture2D cachedGroundSonicWaveTexture;
        private static Sprite cachedAttackServeDotSprite;
        private static Texture2D cachedAttackServeDotTexture;
        private static float cachedAttackServeDotSpriteOutlineRatio = -1f;
        private static Texture2D cachedSimSpeedPillTexture;
        private static GUIStyle cachedSimSpeedValueStyle;
        private static GUIStyle cachedSimSpeedOutlineStyle;
        private static GUIStyle cachedSimSpeedPillTextStyle;
        private static readonly Vector2[] SimSpeedGuiOutlineOffsets =
        {
            new Vector2(-1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, -1f),
            new Vector2(0f, 1f),
            new Vector2(-0.75f, -0.75f),
            new Vector2(0.75f, -0.75f),
            new Vector2(-0.75f, 0.75f),
            new Vector2(0.75f, 0.75f)
        };
        private static string[] cachedKmhStrings;
        private bool hasSyncedAttackServeConfigFromCppRam;
        private NativeAttackServeConfig lastSyncedInspectorAttackServeConfig;

        private TrailRenderer trail;
        private ParticleSystem impactParticles;
        private GameObject impactObject;
        private AudioSource audioSource;
        private readonly AudioSource[] sfxPolyphonicPool = new AudioSource[SfxPolyphonyChannelCount];
        private int nextPolyphonicChannelCursor;
        private AudioSource bgmAudioSource;
        private bool lastSyncedEnableBgm = true;
        private float lastSyncedBgmVolume = 0.80f;
        private bool lastSyncedEnableSfx = true;
        private float lastSyncedSfxMasterVolume = 1.0f;
        private Spike.Meta.SpikeSettingsService subscribedSettingsService;
        private AudioClip spikeClip;
        private AudioClip bumpClip;
        private AudioClip groundClip;
        private AudioClip jumpSqueakBoomClip;
        private bool ownsJumpSqueakBoomClip;
        private AudioClip arenaBgmClip;
        private Material feedbackMaterial;
        private SimulationEntityReader entityReader;
        private SimulationDataTable boundTable;

        // Pre-allocated RcTdc--AdaI, KIQbyAcdmSM & F_ds3BmnfSA VFX child renderers & cached gradients
        private const int TrailGradientNoneId = 0;
        private const int TrailGradientDefaultId = 1;
        private const int TrailGradientHighSpeedServeId = 2;
        private const int TrailGradientSpikeLightId = 3;
        private const int TrailGradientSpikeMediumId = 4;
        private const int TrailGradientSpikeStrongId = 5;

        private Gradient defaultTrailGradient;
        private Gradient highSpeedServeTrailGradient;
        private Gradient spikeLightTrailGradient;
        private Gradient spikeMediumTrailGradient;
        private Gradient spikeStrongTrailGradient;
        private int lastAppliedTrailGradientId;
        private Gradient runtimeSpikeBeamGradient;
        private Gradient runtimeSpikeBeamShadowGradient;
        private readonly GradientColorKey[] cachedBeamColorKeys = new GradientColorKey[3];
        private readonly GradientColorKey[] cachedBeamShadowColorKeys = new GradientColorKey[3];
        private readonly GradientAlphaKey[] cachedBeamAlphaKeys = new GradientAlphaKey[3];
        private readonly GradientAlphaKey[] cachedBeamShadowAlphaKeys = new GradientAlphaKey[3];
        private Transform sonicCrescentTransform;
        private SpriteRenderer sonicCrescentRenderer;
        private Transform radialSpeedLinesTransform;
        private SpriteRenderer radialSpeedLinesRenderer;
        private Transform xSlashSparkTransform;
        private SpriteRenderer xSlashSparkRenderer;
        private Transform originPuffRingTransform;
        private SpriteRenderer originPuffRingRenderer;
        private LineRenderer spikeLaserBeam;
        private LineRenderer spikeLaserBeamShadow;
        private Gradient spikeLightningShadowGradient;
        private Vector3 spikeLightningEndWorldPos;
        private Transform groundCrossRingTransform;
        private SpriteRenderer groundCrossRingRenderer;
        private Transform groundExplosionBurstTransform;
        private SpriteRenderer groundExplosionBurstRenderer;
        private readonly Transform[] groundSonicWaveTransforms = new Transform[GroundSonicWaveCount];
        private readonly SpriteRenderer[] groundSonicWaveRenderers = new SpriteRenderer[GroundSonicWaveCount];
        private Transform boomJumpRingTransform;
        private SpriteRenderer boomJumpRingRenderer;
        private Camera cachedMainCamera;
        private Transform[] cachedTiltableTransforms;
        private Camera[] cachedTiltableCameras;
        private SpriteRenderer cachedArenaBackgroundRenderer;
        private bool attemptedLazyArenaBackgroundLookup;
        private float savedPreClampMainCamOrthoSize;
        private float lastAppliedClampedMainCamOrthoSize;
        private bool didClampMainCamOrthoSize;
        private Transform spikeSpeedPopupTransform;
        private TextMesh spikeSpeedPopupText;
        private MeshRenderer spikeSpeedPopupRenderer;
        private readonly TextMesh[] spikeSpeedPopupOutlineTexts = new TextMesh[SpikeSpeedPopupOutlineCount];
        private readonly MeshRenderer[] spikeSpeedPopupOutlineRenderers = new MeshRenderer[SpikeSpeedPopupOutlineCount];
        private Transform pointScoreRingTransform;
        private SpriteRenderer pointScoreRingRenderer;
        private GameObject attackServeTrajectoryRootObject;
        private Transform attackServeTrajectoryRootTransform;
        private IntPtr lastCachedAttackServeRamPtr;
        private bool isHandlingExternalAttackServeConfigChange;
        private readonly Transform[] attackServeDotTransforms = new Transform[AttackServeDotPoolSize];
        private readonly SpriteRenderer[] attackServeDotRenderers = new SpriteRenderer[AttackServeDotPoolSize];
        private readonly float[] arcSampleSimX = new float[ArcSampleResolution + 1];
        private readonly float[] arcSampleSimY = new float[ArcSampleResolution + 1];
        private readonly float[] arcSampleCumulativeLen = new float[ArcSampleResolution + 1];
        private int activeAttackServeDotCount;
        private bool isAttackServePreviewActive;
        private bool areAttackServeDotsVisible = true;
        private bool attackServeDotsRenderedThisFrame;
        private bool isAttackServeAtMaxApex;
        private float attackServeDotFlowPhase;
        private Vector4 lastPreviewBallTraj;
        private float cachedAttackServeStartSimX;
        private float cachedAttackServeStartSimY;
        private float cachedAttackServeEndSimX;
        private float cachedAttackServeBallHalfSizeX;
        private float cachedAttackServeBallHalfSizeY;
        private float cachedAttackServeTrajA;
        private float cachedAttackServeTrajB;
        private float cachedAttackServeTrajC;
        private int lastLoggedAttackServeStateFrame = int.MinValue;
        private int lastLoggedAttackServeIntent = int.MinValue;
        private float lastLoggedAttackServeTrajA = float.NaN;
        private float lastLoggedAttackServeTrajC = float.NaN;
        private int lastLoggedAttackServeDotCount = -1;

        private static readonly int ServeActionStatusId = ResolveServeActionStatusId();
        private GameObject strikeExplosionWorldRootObject;
        private Transform strikeExplosionWorldRootTransform;
        private Transform handStrikeExplosionPoolRoot;
        private Transform flightSonicRingPoolRoot;
        private Material strikeSpriteMaterial;
        private Texture2D handCoreStarburstTexture;
        private Sprite handCoreStarburstSprite;
        private Texture2D handCartoonSmokeRingTexture;
        private Sprite handCartoonSmokeRingSprite;
        private Texture2D flightSonicRingTexture;
        private Sprite flightSonicRingSprite;
        private readonly Transform[] handExplosionEntryRoots = new Transform[HandStrikeExplosionPoolSize];
        private readonly Transform[] handCoreStarburstTransforms = new Transform[HandStrikeExplosionPoolSize];
        private readonly SpriteRenderer[] handCoreStarburstRenderers = new SpriteRenderer[HandStrikeExplosionPoolSize];
        private readonly Transform[] handSmokeRingTransforms = new Transform[HandStrikeExplosionPoolSize];
        private readonly SpriteRenderer[] handSmokeRingRenderers = new SpriteRenderer[HandStrikeExplosionPoolSize];
        private readonly float[] handExplosionElapsed = new float[HandStrikeExplosionPoolSize];
        private readonly bool[] handExplosionActive = new bool[HandStrikeExplosionPoolSize];
        private int nextHandExplosionCursor;
        private uint strikeDeterministicCounter;
        private readonly Transform[] flightSonicRingTransforms = new Transform[FlightSonicRingPoolSize];
        private readonly SpriteRenderer[] flightSonicRingRenderers = new SpriteRenderer[FlightSonicRingPoolSize];
        private readonly float[] flightSonicRingElapsed = new float[FlightSonicRingPoolSize];
        private readonly float[] flightSonicRingScaleMultipliers = new float[FlightSonicRingPoolSize];
        private readonly bool[] flightSonicRingActive = new bool[FlightSonicRingPoolSize];
        private int nextFlightSonicRingCursor;
        private bool strikeExplosionTriggeredThisTick;
        private bool isStrikeFlightSonicTrackingActive;
        private bool isStrikeFlightFromSpikeAction;
        private bool spawnedFlightSonicMilestone1;
        private bool spawnedFlightSonicMilestone2;
        private float flightDistanceTraveled;
        private float strikeInitialBallSpeedAbs;
        private Vector3 strikeOriginWorldPos;
        private Vector3 lastTrackedFlightBallWorldPos;
        private Vector2 lastValidFlightVelDir2D = Vector2.right;

        private int activeSpikeTier;
        private float midAirBurstTimer;
        private float originPuffTimer;
        private float spikeBeamTimer;
        private float groundCrossRingTimer;
        private float groundExplosionTimer;
        private float groundSonicWaveTimer;
        private float boomJumpRingTimer;
        private float activeGroundSonicMaxRadius = SingleBoomRingVideoTargetMaxRadius;
        private float jumpSpikeGroundTiltTimer;
        private float spikeSpeedPopupTimer;
        private float simSpeedPopupTimer;
        private string cachedSimSpeedRichText = "103<size=65%>.96 km/h</size>";
        private string cachedSimSpeedPlainText = "103.96 km/h";
        private string cachedSimHeightRichText = "3<size=65%>.74 m</size>";
        private string cachedSimHeightPlainText = "3.74 m";
        private float pointScoreRingTimer;
        private Vector3 spikeOriginWorldPos;
        private Vector3 currentBallWorldPos;
        private Vector3 previousBallWorldPos;
        private Vector3 currentBallVelocityDir;
        private Vector3 spikeSpeedPopupOrigin;
        private Vector3 pointScoreWorldPos;
        private Vector3 boomJumpWorldPos;
        private float spikeDirectionSign = 1f;
        private float lastGroundRingTierScale = 1f;
        private float lastActiveBallSpeed;
        private float lastActiveSignedBallSpeed;
        private float targetTrailWidth;
        private float currentRenderedTrailWidth;
        private float postImpactTrailShrinkTimer;
        private float baseTrailTime = HighSpeedConnectingTrailDuration;
        private float pausedTrailLifetimeExtension;
        private float scaledTimeSinceLastSimTick;
        private bool isTimeScalePausedInFlight;
        private bool isHighSpeedServeFlight;
        private bool spikeAcceptedThisTick;
        private bool didTickAdvanceThisFrame;
        private bool isLastTickSimFrozen;
        private bool hadSlowMoDuringCurrentFlight;
        private bool pendingTrailClearAfterMove;
        private bool hasPreviousScore;
        private int lastTeam0Score;
        private int lastTeam1Score;

        private bool hasProcessedTick;
        private ulong lastProcessedTick;
        private bool hasPreviousBall;
        private SimulationEntityRecord previousBall;
        private bool hasPreviousMatch;
        private SimulationMatchRecord previousMatch;
        private readonly SimulationEntityRecord[] previousCharacters = new SimulationEntityRecord[6];
        private readonly bool[] hasPreviousCharacters = new bool[6];
        private readonly int[] spikeSoundCountsByEntity = new int[6];
        private readonly int[] bumpSoundCountsByEntity = new int[6];

        public int GroundImpactEventCount { get; private set; }
        public int GroundImpactSoundCount { get; private set; }
        public int GroundExplosionBurstCount { get; private set; }
        public int BoomJumpEventCount { get; private set; }
        public int BoomJumpSoundCount { get; private set; }
        public int SpikeSoundCount { get; private set; }
        public int BumpSoundCount { get; private set; }
        public int PointScoredBurstCount { get; private set; }
        public int LastSpikeImpactKmh { get; private set; }
        public float LastSpikeImpactSimSpeed { get; private set; }
        public float LastSpikeHorizontalV0Speed { get; private set; }
        public float LastSpikeFullPathSpeedSim { get; private set; }
        public float LastSpikeDisplayedPathSpeedKmh { get; private set; }
        public float LastSpikeContactHeightMeters { get; private set; }
        public string LastSimSpeedPopupLabel { get; private set; } = string.Empty;
        public bool ShowSimSpeedPopup { get => showSimSpeedPopup; set => showSimSpeedPopup = value; }
        public bool IsSpikeFlightActive => activeSpikeTier > 0;
        public float TrailBaseWidth { get => trailBaseWidth; set => trailBaseWidth = Mathf.Max(0.001f, value); }
        public float TrailBaseSpeed { get => trailBaseSpeed; set => trailBaseSpeed = Mathf.Max(0.001f, value); }
        public float TrailSpeedMultiplier { get => trailSpeedMultiplier; set => trailSpeedMultiplier = Mathf.Max(0.01f, value); }
        public float SlowTrailDuration { get => slowTrailDuration; set => slowTrailDuration = Mathf.Max(0.05f, value); }
        public float FastTrailDuration { get => fastTrailDuration; set => fastTrailDuration = Mathf.Max(0.05f, value); }
        public float LastEffectiveBallSpeed => lastActiveBallSpeed;
        public float PausedTrailLifetimeExtension => isTimeScalePausedInFlight ? PausedTrailHoldSeconds : pausedTrailLifetimeExtension;
        public bool IsSimLayerPausedOrFrozen { get; private set; }
        public float GroundSonicWaveMaxRadius { get => groundSonicWaveMaxRadius; set => groundSonicWaveMaxRadius = Mathf.Max(0.2f, value); }
        public float JumpSpikeGroundSonicWaveMaxRadius { get => jumpSpikeGroundSonicWaveMaxRadius; set => jumpSpikeGroundSonicWaveMaxRadius = Mathf.Max(0.2f, value); }
        public float LastGroundSonicWaveTargetMaxRadius => activeGroundSonicMaxRadius;
        public float SlowMoTriggerChancePercent { get => slowMoTriggerChancePercent; set => slowMoTriggerChancePercent = Mathf.Clamp(value, 0f, 100f); }
        public float GroundTiltBaseAngleDegrees { get => groundTiltBaseAngleDeg; set => groundTiltBaseAngleDeg = Mathf.Max(0.1f, value); }
        public float GroundTiltBaseSpeedInKmh { get => groundTiltBaseSpeedKmh; set => groundTiltBaseSpeedKmh = Mathf.Max(1.0f, value); }
        public float MaxGroundTiltAngleDegrees { get => maxGroundTiltAngleDegrees; set => maxGroundTiltAngleDegrees = Mathf.Clamp(value, MinGroundTiltMaxAngleDeg, MaxGroundTiltMaxAngleDeg); }
        public float JumpSpikeGroundTiltPercent { get => jumpSpikeGroundTiltPercent; set => jumpSpikeGroundTiltPercent = Mathf.Clamp(value, 0f, 0.50f); }
        public float LastGroundTiltImpactSpeedKmh { get; private set; }
        public float LastJumpSpikeGroundTiltAngleDeg { get; private set; }
        public float CurrentJumpSpikeGroundTiltAngleDeg { get; private set; }
        public int JumpSpikeGroundTiltCount { get; private set; }
        public float ComputeGroundTiltAngleDegrees(float ballSpeedKmh) =>
            groundTiltBaseAngleDeg * (Mathf.Max(0f, ballSpeedKmh) / Mathf.Max(0.01f, groundTiltBaseSpeedKmh));
        public int ActiveGroundSonicWaveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < GroundSonicWaveCount; i++)
                {
                    if (groundSonicWaveRenderers[i] != null && groundSonicWaveRenderers[i].enabled)
                        count++;
                }
                return count;
            }
        }
        public float ComputeSpikeTrailWidthSimPx(float simBallSpeed) =>
            trailBaseWidth * (simBallSpeed / Mathf.Max(0.0001f, trailBaseSpeed * SimV0ToSpeedScale)) * trailSpeedMultiplier;
        public float ComputeSpikeTrailWidth(float simBallSpeed) =>
            CourtGeometry.ToWorldLength(ComputeSpikeTrailWidthSimPx(simBallSpeed));
        public int SpikeSoundCountFor(uint entityId) => entityId < (uint)spikeSoundCountsByEntity.Length ? spikeSoundCountsByEntity[entityId] : 0;
        public int BumpSoundCountFor(uint entityId) => entityId < (uint)bumpSoundCountsByEntity.Length ? bumpSoundCountsByEntity[entityId] : 0;
        public int TrailClearCount { get; private set; }
        public ulong LastGroundImpactTick { get; private set; }
        public Vector3 LastImpactWorldPosition { get; private set; }
        public TrailRenderer Trail => trail;
        public ParticleSystem ImpactParticles => impactParticles;
        public AudioSource AudioSource => audioSource;
        public AudioSource BgmAudioSource => bgmAudioSource;
        public bool HasBoundTable => boundTable != null;
        public bool ProceduralAudioReady => spikeClip != null && bumpClip != null && groundClip != null;
        public float SpikeVolume => spikeVolume;
        public float BumpVolume => bumpVolume;
        public float GroundImpactVolume => groundImpactVolume;
        public bool EnableBgm
        {
            get => enableBgm;
            set => SetBgmMuted(!value);
        }
        public bool IsBgmMuted => !enableBgm;
        public float BgmVolume
        {
            get => arenaBgmVolume;
            set => SetBgmVolume(value);
        }
        public bool IsArenaBgmPlaying =>
            bgmAudioSource != null &&
            bgmAudioSource.isPlaying &&
            !bgmAudioSource.mute &&
            enableBgm &&
            arenaBgmVolume > 0.0001f;
        public bool EnableSfx
        {
            get => enableSfx;
            set => SetSfxMuted(!value);
        }
        public bool IsSfxMuted => !enableSfx;
        public float SfxVolume
        {
            get => sfxMasterVolume;
            set => SetSfxVolume(value);
        }
        public int ActiveSfxChannelCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < SfxPolyphonyChannelCount; i++)
                {
                    AudioSource channel = sfxPolyphonicPool[i];
                    if (channel != null && channel.isPlaying && !channel.mute && channel.volume > 0.0001f)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public void SetBgmMuted(bool muted)
        {
            enableBgm = !muted;
            ApplyBgmAudioSettings();
        }

        public void ToggleBgmMuted()
        {
            SetBgmMuted(!IsBgmMuted);
        }

        public void SetBgmVolume(float volume01)
        {
            arenaBgmVolume = Mathf.Clamp01(volume01);
            ApplyBgmAudioSettings();
        }

        public void SetSfxMuted(bool muted)
        {
            enableSfx = !muted;
            ApplySfxAudioSettings();
        }

        public void ToggleSfxMuted()
        {
            SetSfxMuted(!IsSfxMuted);
        }

        public void SetSfxVolume(float volume01)
        {
            sfxMasterVolume = Mathf.Clamp01(volume01);
            ApplySfxAudioSettings();
        }
        public int ActiveAttackServeDotCount => activeAttackServeDotCount;
        public bool IsAttackServePreviewActive => isAttackServePreviewActive;
        public bool IsAttackServeAtMaxApex => isAttackServeAtMaxApex;
        public float AttackServeDotFlowPhase => attackServeDotFlowPhase;
        public Vector4 LastPreviewBallTraj => lastPreviewBallTraj;
        public float AttackServeBaseA { get => attackServeBaseA; set { attackServeBaseA = value; PushInspectorAttackServeConfigToRam(); } }
        public float AttackServeMaxA { get => attackServeMaxA; set { attackServeMaxA = value; PushInspectorAttackServeConfigToRam(); } }
        public float AttackServeBaseC { get => attackServeBaseC; set { attackServeBaseC = value; PushInspectorAttackServeConfigToRam(); } }
        public float AttackServeMaxC { get => attackServeMaxC; set { attackServeMaxC = value; PushInspectorAttackServeConfigToRam(); } }
        public float AttackServeTotalStep => attackServeTotalStep;
        public float AttackServeStepA => (attackServeMaxA - attackServeBaseA) / Mathf.Max(1f, attackServeTotalStep);
        public float AttackServeStepC => (attackServeMaxC - attackServeBaseC) / Mathf.Max(1f, attackServeTotalStep);
        public float AttackServeTossV0 { get => attackServeTossV0; set { attackServeTossV0 = value; PushInspectorAttackServeConfigToRam(); } }
        public string CppRamPointerAddress => cppRamPointerAddress;
        public float AttackServeDotSpacingSimPx { get => attackServeDotSpacingSimPx; set => attackServeDotSpacingSimPx = Mathf.Max(4.0f, value); }
        public float AttackServeDotSizeSimPx { get => attackServeDotSizeSimPx; set => attackServeDotSizeSimPx = Mathf.Max(2.0f, value); }
        public float AttackServeDotOutlineRatio { get => attackServeDotOutlineRatio; set => attackServeDotOutlineRatio = Mathf.Clamp(value, 0.05f, 0.60f); }
        public float AttackServeDotFlowSpeed { get => attackServeDotFlowSpeed; set => attackServeDotFlowSpeed = Mathf.Max(0.1f, value); }
        public int HandStrikeExplosionSpawnCount { get; private set; }
        public int FlightSonicRingSpawnCount { get; private set; }
        public float LastStrikeComputedSpeedKmh { get; private set; }
        public float FlightSonicRingMinSpeedKmh { get => flightSonicRingMinSpeedKmh; set => flightSonicRingMinSpeedKmh = Mathf.Max(0f, value); }
        public float CurrentStrikeFlightDistanceUnits => flightDistanceTraveled;
        public bool IsStrikeFlightSonicTrackingActive => isStrikeFlightSonicTrackingActive;

        /// <summary>
        /// Assigns the procedural Medieval Iron Sphere sprite onto the target SpriteRenderer.
        /// </summary>
        public static void ApplyMedievalIronSphere(SpriteRenderer renderer)
        {
            if (renderer == null) return;
            renderer.sprite = GetOrCreateIronSphereSprite();
            Color c = renderer.color;
            renderer.color = new Color(1f, 1f, 1f, c.a > 0f ? c.a : 1f);
        }

        public static Sprite GetOrCreateIronSphereSprite()
        {
            if (cachedIronSphereSprite != null) return cachedIronSphereSprite;

            const int N = 64;
            cachedIronSphereTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P03_MedievalIronSphereTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color darkRim = new Color(0.10f, 0.12f, 0.16f, 1f);
            Color baseIron = new Color(0.32f, 0.36f, 0.43f, 1f);
            Color midSteel = new Color(0.54f, 0.60f, 0.69f, 1f);
            Color specular = new Color(0.94f, 0.97f, 1.00f, 1f);
            Color bandSeam = new Color(0.20f, 0.23f, 0.28f, 1f);
            Color rivetBright = new Color(0.80f, 0.85f, 0.92f, 1f);
            Color emberRim = new Color(0.86f, 0.46f, 0.20f, 1f);

            Vector2 lightDir = new Vector2(-0.38f, 0.42f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * SpherePixelRadiusFraction);
                    float ny = (y - (N - 1) * 0.5f) / (N * SpherePixelRadiusFraction);
                    float r2 = nx * nx + ny * ny;
                    if (r2 > 1.0f)
                    {
                        cachedIronSphereTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float r = Mathf.Sqrt(r2);
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                    float edgeAlpha = Mathf.Clamp01((1f - r) * 18f);

                    float lambert = Mathf.Clamp01((nx * lightDir.x + ny * lightDir.y + nz * 0.82f));
                    Color col = Color.Lerp(baseIron, midSteel, lambert);

                    // Forged iron Equatorial + Meridian seam bands
                    bool onBand = Mathf.Abs(ny) < 0.11f || Mathf.Abs(nx) < 0.11f;
                    if (onBand)
                    {
                        col = Color.Lerp(col, bandSeam, 0.62f);
                        // Rivet studs along the iron bands
                        float rx = Mathf.Repeat((nx + 1f) * 3.5f, 1f) - 0.5f;
                        float ry = Mathf.Repeat((ny + 1f) * 3.5f, 1f) - 0.5f;
                        if ((Mathf.Abs(ny) < 0.08f && rx * rx + (ny * 6f) * (ny * 6f) < 0.06f) ||
                            (Mathf.Abs(nx) < 0.08f && ry * ry + (nx * 6f) * (nx * 6f) < 0.06f))
                        {
                            col = Color.Lerp(col, rivetBright, 0.75f);
                        }
                    }

                    // Upper-left metallic specular highlight
                    float specDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.32f, 0.34f));
                    float spec = Mathf.Pow(Mathf.Clamp01(1f - specDist * 2.1f), 2.4f);
                    col = Color.Lerp(col, specular, spec * 0.85f);

                    // Lower-right warm forge-ember bounce light & dark forged outer rim
                    if (r > 0.76f)
                    {
                        float rimT = (r - 0.76f) / 0.24f;
                        float emberWeight = Mathf.Clamp01((nx * 0.6f - ny * 0.6f));
                        Color rimTarget = Color.Lerp(darkRim, emberRim, emberWeight * 0.45f);
                        col = Color.Lerp(col, rimTarget, rimT * 0.88f);
                    }

                    col.a = edgeAlpha;
                    cachedIronSphereTexture.SetPixel(x, y, col);
                }
            }

            cachedIronSphereTexture.Apply();
            cachedIronSphereSprite = Sprite.Create(cachedIronSphereTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedIronSphereSprite.name = IronSphereSpriteName;
            cachedIronSphereSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedIronSphereSprite;
        }

        private void Awake()
        {
            Instance = this;
            useGUILayout = false;
            arenaBgmVolume = Mathf.Clamp01(arenaBgmVolume);
            sfxMasterVolume = Mathf.Clamp01(sfxMasterVolume);
            UpgradeLegacyGroundSonicRadius();
            entityReader = GetComponent<SimulationEntityReader>();
            ApplyMedievalIronSphere(GetComponent<SpriteRenderer>());
            InitializeAndSyncAttackServeConfigWithCppRam();
            if (!Application.isPlaying) return;
            CreateTrail();
            CreateImpactParticles();
            CreateSpikeAndImpactOverlays();
            CacheTiltableSceneObjects();
            CreateAudioSource();
            CreatePlaceholderClips();
            CreateArenaAmbience();
            BindTable();
        }

        private void OnValidate()
        {
            arenaBgmVolume = Mathf.Clamp01(arenaBgmVolume);
            sfxMasterVolume = Mathf.Clamp01(sfxMasterVolume);
            maxGroundTiltAngleDegrees = Mathf.Clamp(maxGroundTiltAngleDegrees, MinGroundTiltMaxAngleDeg, MaxGroundTiltMaxAngleDeg);
            UpgradeLegacyGroundSonicRadius();
            ApplyBgmAudioSettings();
            ApplySfxAudioSettings();
            if (Application.isPlaying && hasSyncedAttackServeConfigFromCppRam)
            {
                PushInspectorAttackServeConfigToRam();
            }
        }

        private void UpdateCachedAttackServeRamPointerAddress(IntPtr ramPtr)
        {
            if (ramPtr != lastCachedAttackServeRamPtr || string.IsNullOrEmpty(cppRamPointerAddress))
            {
                lastCachedAttackServeRamPtr = ramPtr;
                cppRamPointerAddress = ramPtr != IntPtr.Zero ? $"0x{ramPtr.ToInt64():X}" : "0x0";
            }
        }

        private void ApplyCppAttackServeConfigToInspector(in NativeAttackServeConfig cppCfg, IntPtr ramPtr)
        {
            UpdateCachedAttackServeRamPointerAddress(ramPtr);
#if UNITY_EDITOR
            bool changedInEditor =
                !Mathf.Approximately(attackServeBaseA, cppCfg.baseA) ||
                !Mathf.Approximately(attackServeMaxA, cppCfg.maxA) ||
                !Mathf.Approximately(attackServeBaseC, cppCfg.baseC) ||
                !Mathf.Approximately(attackServeMaxC, cppCfg.maxC) ||
                !Mathf.Approximately(attackServeTotalStep, cppCfg.totalStep) ||
                !Mathf.Approximately(attackServeTossV0, cppCfg.tossV0);
#endif

            attackServeBaseA = cppCfg.baseA;
            attackServeMaxA = cppCfg.maxA;
            attackServeBaseC = cppCfg.baseC;
            attackServeMaxC = cppCfg.maxC;
            attackServeTotalStep = cppCfg.totalStep;
            attackServeTossV0 = cppCfg.tossV0;
            lastSyncedInspectorAttackServeConfig = cppCfg;
            hasSyncedAttackServeConfigFromCppRam = true;
            initializedFromCppRamDefaults = true;
#if UNITY_EDITOR
            if (!Application.isPlaying && changedInEditor)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }

        private void HandleExternalAttackServeConfigChanged(NativeAttackServeConfig cfg, IntPtr ramPtr)
        {
            if (isHandlingExternalAttackServeConfigChange) return;
            isHandlingExternalAttackServeConfigChange = true;
            try
            {
                if (SpikeNativeBridge.TryReadAttackServeConfigFromRam(out NativeAttackServeConfig liveCppCfg))
                {
                    ApplyCppAttackServeConfigToInspector(in liveCppCfg, SpikeNativeBridge.GetAttackServeConfigRamPtr());
                }
                else
                {
                    ApplyCppAttackServeConfigToInspector(in cfg, ramPtr);
                }
            }
            finally
            {
                isHandlingExternalAttackServeConfigChange = false;
            }
        }

        private void InitializeAndSyncAttackServeConfigWithCppRam()
        {
            if (Mathf.Abs(attackServeMaxC - LegacyAttackServeMaxC) < 0.1f)
            {
                attackServeMaxC = DefaultAttackServeMaxC;
            }

            IntPtr ramPtr = SpikeNativeBridge.GetAttackServeConfigRamPtr();
            UpdateCachedAttackServeRamPointerAddress(ramPtr);
            if (ramPtr == IntPtr.Zero) return;

            if (SpikeNativeBridge.TryReadAttackServeConfigFromRam(out NativeAttackServeConfig cppCfg))
            {
                isHandlingExternalAttackServeConfigChange = true;
                try
                {
                    ApplyCppAttackServeConfigToInspector(in cppCfg, ramPtr);
                }
                finally
                {
                    isHandlingExternalAttackServeConfigChange = false;
                }
            }
        }

        private void PushInspectorAttackServeConfigToRam(bool forceWrite = false)
        {
            if (!Application.isPlaying || isHandlingExternalAttackServeConfigChange) return;
            if (!hasSyncedAttackServeConfigFromCppRam)
            {
                InitializeAndSyncAttackServeConfigWithCppRam();
                return;
            }

            bool changed =
                forceWrite ||
                !Mathf.Approximately(attackServeBaseA, lastSyncedInspectorAttackServeConfig.baseA) ||
                !Mathf.Approximately(attackServeMaxA, lastSyncedInspectorAttackServeConfig.maxA) ||
                !Mathf.Approximately(attackServeBaseC, lastSyncedInspectorAttackServeConfig.baseC) ||
                !Mathf.Approximately(attackServeMaxC, lastSyncedInspectorAttackServeConfig.maxC) ||
                !Mathf.Approximately(attackServeTotalStep, lastSyncedInspectorAttackServeConfig.totalStep) ||
                !Mathf.Approximately(attackServeTossV0, lastSyncedInspectorAttackServeConfig.tossV0);
            if (!changed) return;

            IntPtr ramPtr = SpikeNativeBridge.GetAttackServeConfigRamPtr();
            UpdateCachedAttackServeRamPointerAddress(ramPtr);
            if (ramPtr == IntPtr.Zero) return;

            lastSyncedInspectorAttackServeConfig.baseA = attackServeBaseA;
            lastSyncedInspectorAttackServeConfig.maxA = attackServeMaxA;
            lastSyncedInspectorAttackServeConfig.baseC = attackServeBaseC;
            lastSyncedInspectorAttackServeConfig.maxC = attackServeMaxC;
            lastSyncedInspectorAttackServeConfig.totalStep = attackServeTotalStep;
            lastSyncedInspectorAttackServeConfig.tossV0 = attackServeTossV0;
            initializedFromCppRamDefaults = true;
            isHandlingExternalAttackServeConfigChange = true;
            try
            {
                SpikeNativeBridge.TryWriteAttackServeConfigToRam(in lastSyncedInspectorAttackServeConfig);
            }
            finally
            {
                isHandlingExternalAttackServeConfigChange = false;
            }
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterEditorAttackServeRamPersistence()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnEditorPlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnEditorPlayModeStateChanged;
            UnityEditor.EditorApplication.delayCall += EnsureBallPresenterInActiveSceneEditMode;
        }

        private static void EnsureBallPresenterInActiveSceneEditMode()
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
            SimulationEntityReader[] readers = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsInactive.Include);
            for (int i = 0; i < readers.Length; i++)
            {
                SimulationEntityReader reader = readers[i];
                if (reader != null && reader.EntityId == SimulationDataTable.ENTITY_BALL && reader.gameObject.scene.IsValid())
                {
                    BallFeedbackPresenter presenter = reader.GetComponent<BallFeedbackPresenter>();
                    if (presenter == null)
                    {
                        presenter = reader.gameObject.AddComponent<BallFeedbackPresenter>();
                        UnityEditor.EditorUtility.SetDirty(reader.gameObject);
                    }
                    presenter.InitializeAndSyncAttackServeConfigWithCppRam();
                }
            }
        }

        private static void OnEditorPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.EnteredEditMode)
            {
                EnsureBallPresenterInActiveSceneEditMode();
            }
        }
#endif

        private void UpgradeLegacyGroundSonicRadius()
        {
            // Enforce single Boom Ring court-relative radius (3.45m = 51% of half-court width matching Qo0kCZF0NWA)
            if (groundSonicWaveMaxRadius <= 2.0f || Mathf.Abs(groundSonicWaveMaxRadius - 5.55f) < 0.05f || groundSonicWaveMaxRadius > 4.5f)
                groundSonicWaveMaxRadius = SingleBoomRingVideoTargetMaxRadius;
            if (jumpSpikeGroundSonicWaveMaxRadius <= 2.0f || Mathf.Abs(jumpSpikeGroundSonicWaveMaxRadius - 9.75f) < 0.05f || jumpSpikeGroundSonicWaveMaxRadius > 4.5f)
                jumpSpikeGroundSonicWaveMaxRadius = SingleBoomRingVideoTargetMaxRadius;
            // Enforce 20.0 deg screen/object tilt (20 / 90 = 0.2222f) and longer 0.90s sustain duration
            if (jumpSpikeGroundTiltPercent < 0.21f)
                jumpSpikeGroundTiltPercent = DefaultGroundTiltPercent;
            if (jumpSpikeGroundTiltDuration < 0.80f)
                jumpSpikeGroundTiltDuration = DefaultGroundTiltDuration;
            if (groundTiltBaseAngleDeg <= 0.1f)
                groundTiltBaseAngleDeg = GroundTiltBaseAngleDeg;
            if (groundTiltBaseSpeedKmh <= 0.01f || groundTiltBaseSpeedKmh >= LegacyGroundTiltBaseSpeedKmhThreshold)
                groundTiltBaseSpeedKmh = GroundTiltBaseSpeedKmh;
            if (flightSonicRingMinSpeedKmh >= LegacyFlightSonicRingMinSpeedKmhThreshold)
                flightSonicRingMinSpeedKmh = DefaultFlightSonicRingMinSpeedKmh;
            if (maxGroundTiltAngleDegrees < MinGroundTiltMaxAngleDeg)
                maxGroundTiltAngleDegrees = DefaultMaxGroundTiltAngleDeg;
            else
                maxGroundTiltAngleDegrees = Mathf.Clamp(maxGroundTiltAngleDegrees, MinGroundTiltMaxAngleDeg, MaxGroundTiltMaxAngleDeg);
            if (slowMoTriggerChancePercent < 100f)
                slowMoTriggerChancePercent = 100f;
            showSimSpeedPopup = true;
            // Upgrade legacy Unity-unit or raw traj->speed trail parameters (<= 20.0f or old 2.2x multiplier) to C++ Sim units (px & v0 = 160.0f)
            if (trailBaseWidth < 1.0f)
                trailBaseWidth = DefaultSimTrailBaseWidthPx;
            if (trailBaseSpeed <= 20.0f || Mathf.Abs(trailSpeedMultiplier - 2.2f) < 0.01f)
            {
                trailBaseSpeed = DefaultSimTrailBaseV0;
                trailSpeedMultiplier = 1.0f;
            }
            if (slowTrailWidth < 1.0f)
                slowTrailWidth = DefaultSimSlowTrailWidthPx;
            if (fastTrailWidth < 1.0f)
                fastTrailWidth = DefaultSimFastTrailWidthPx;
            if (minimumTrailSpeed < 0.1f)
            {
                minimumTrailSpeed = 0.50f;
            }
            if (jumpSqueakBoomVolume < 0.99f)
            {
                jumpSqueakBoomVolume = 1.0f;
            }
            if (attackServeDotSizeSimPx < 15.0f)
            {
                attackServeDotSizeSimPx = DefaultAttackServeDotSizeSimPx;
            }
            if (Mathf.Abs(attackServeMaxC - LegacyAttackServeMaxC) < 0.1f)
            {
                attackServeMaxC = DefaultAttackServeMaxC;
            }
            if (trail != null)
            {
                trail.minVertexDistance = DefaultTrailMinVertexDistanceMeters;
                trail.numCornerVertices = 0;
                trail.numCapVertices = 0;
                trail.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            }
        }

        private void OnEnable()
        {
            Instance = this;
            useGUILayout = false;
            hasSyncedAttackServeConfigFromCppRam = false;
            SpikeNativeBridge.OnAttackServeConfigRamChanged -= HandleExternalAttackServeConfigChanged;
            SpikeNativeBridge.OnAttackServeConfigRamChanged += HandleExternalAttackServeConfigChanged;
            InitializeAndSyncAttackServeConfigWithCppRam();
            if (!Application.isPlaying)
            {
                ApplyMedievalIronSphere(GetComponent<SpriteRenderer>());
                return;
            }
            SyncPersistentAudioSettingsBeforeInit();
            if (trail == null) CreateTrail();
            if (impactParticles == null) CreateImpactParticles();
            if (sonicCrescentRenderer == null) CreateSpikeAndImpactOverlays();
            if (cachedTiltableTransforms == null) CacheTiltableSceneObjects();
            if (audioSource == null) CreateAudioSource();
            if (spikeClip == null) CreatePlaceholderClips();
            if (bgmAudioSource == null) CreateArenaAmbience();
            Camera.onPreCull -= OnCameraPreCullTilt;
            Camera.onPreCull += OnCameraPreCullTilt;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRenderingTilt;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRenderingTilt;
            ApplyMedievalIronSphere(GetComponent<SpriteRenderer>());
            BindTable();
            ApplySfxAudioSettings();
            ApplyBgmAudioSettings();
        }

        private void OnDisable()
        {
            Camera.onPreCull -= OnCameraPreCullTilt;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRenderingTilt;
            jumpSpikeGroundTiltTimer = 0f;
            CurrentJumpSpikeGroundTiltAngleDeg = 0f;
            ApplyWorldObjectsTilt(0f);
            SpikeNativeBridge.OnAttackServeConfigRamChanged -= HandleExternalAttackServeConfigChanged;
            if (subscribedSettingsService != null)
            {
                subscribedSettingsService.OnSettingsChanged -= HandlePersistentSettingsChanged;
                subscribedSettingsService = null;
            }
            if (!Application.isPlaying) return;
            if (boundTable != null)
                boundTable.OnSnapshotCommitted -= OnSnapshotCommitted;
            boundTable = null;
            ResetTransientFeedback(true);
            if (bgmAudioSource != null) bgmAudioSource.Stop();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (!Application.isPlaying) return;
            DestroyOwned(spikeClip);
            DestroyOwned(bumpClip);
            DestroyOwned(groundClip);
            if (ownsJumpSqueakBoomClip)
            {
                DestroyOwned(jumpSqueakBoomClip);
            }
            DestroyOwned(arenaBgmClip);
            DestroyOwned(feedbackMaterial);
            DestroyOwned(strikeSpriteMaterial);
            DestroyOwned(handCoreStarburstSprite);
            DestroyOwned(handCoreStarburstTexture);
            DestroyOwned(handCartoonSmokeRingSprite);
            DestroyOwned(handCartoonSmokeRingTexture);
            DestroyOwned(flightSonicRingSprite);
            DestroyOwned(flightSonicRingTexture);
            DestroyOwned(attackServeTrajectoryRootObject);
            DestroyOwned(strikeExplosionWorldRootObject);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            SyncInspectorAudioSettingsIfChanged();
#if UNITY_EDITOR
            PushInspectorAttackServeConfigToRam();
#endif
            BindTable();
            if (pendingTrailClearAfterMove && trail != null)
            {
                trail.Clear();
                pendingTrailClearAfterMove = false;
                if (hasPreviousBall && previousBall.stateFrame != 0 &&
                    Mathf.Max(Mathf.Abs(previousBall.ballSpeed), lastActiveBallSpeed) >= minimumTrailSpeed)
                {
                    trail.emitting = true;
                }
            }

            // Let Unity's TrailRenderer natively and monotonically sample forward transform.position updates
            // (minVertexDistance = 0.01m) with distinct per-frame birth timestamps — zero manual AddPosition
            // chord subdivisions behind transform.position (eliminating 180-deg fold-backs and slow-mo chunk pop-offs).
            // Only append current position manually when running headless (-nographics / GraphicsDeviceType.Null)
            // where Unity skips renderer vertex updates.
            if (trail != null && trail.emitting && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Vector3 currentRenderedPos = transform.position;
                int posCount = trail.positionCount;
                if (posCount == 0 ||
                    Vector2.Distance(trail.GetPosition(posCount - 1), currentRenderedPos) >= DefaultTrailMinVertexDistanceMeters)
                {
                    trail.AddPosition(currentRenderedPos);
                }
            }

            // Synchronize Two-Layer Pause (Time.timeScale == 0f -> 3600s hold) and bounded 1/6 Slow-Motion extension:
            // Never treat normal >60 FPS render frames (!didTickAdvanceThisFrame) as paused, never add unscaled pause
            // seconds onto scaled trail.time, and always decay slow-mo extension all the way back to 0.0f after slow-mo ends.
            bool activeFlightOrBounce = hasPreviousBall && previousBall.stateFrame != 0;
            bool timeScaleZeroPaused = Time.timeScale <= 0.0001f;
            isTimeScalePausedInFlight = activeFlightOrBounce && timeScaleZeroPaused;
            float renderFrameDt = Time.deltaTime > 0.0001f ? Time.deltaTime : Time.unscaledDeltaTime;

            if (!didTickAdvanceThisFrame && activeFlightOrBounce && !timeScaleZeroPaused)
            {
                scaledTimeSinceLastSimTick += Time.deltaTime;
            }

            bool inActiveSlowMoWindow = activeFlightOrBounce &&
                                        boundTable != null && boundTable.SlowMoFramesRemaining > 0;
            bool isExternallySimPaused = activeFlightOrBounce && !timeScaleZeroPaused &&
                                         scaledTimeSinceLastSimTick >= SimPauseDetectionThresholdSeconds;

            if (isTimeScalePausedInFlight)
            {
                IsSimLayerPausedOrFrozen = true;
                if (trail != null)
                {
                    trail.time = PausedTrailHoldSeconds;
                }
            }
            else if (isExternallySimPaused)
            {
                IsSimLayerPausedOrFrozen = true;
                if (trail != null)
                {
                    trail.time = Mathf.Min(MaxActiveRallyTrailTime, baseTrailTime + pausedTrailLifetimeExtension);
                }
            }
            else if (activeFlightOrBounce)
            {
                if (!isLastTickSimFrozen && !inActiveSlowMoWindow && pausedTrailLifetimeExtension > 0f)
                {
                    pausedTrailLifetimeExtension = Mathf.MoveTowards(
                        pausedTrailLifetimeExtension,
                        0f,
                        Time.deltaTime * TrailSlowMoExtensionDecayRate);
                }

                if (trail != null)
                {
                    trail.time = Mathf.Min(MaxActiveRallyTrailTime, baseTrailTime + pausedTrailLifetimeExtension);
                }
            }
            else
            {
                isTimeScalePausedInFlight = false;
                scaledTimeSinceLastSimTick = 0f;
                pausedTrailLifetimeExtension = 0f;
                if (trail != null)
                {
                    trail.time = Mathf.Max(0.05f, slowTrailDuration);
                }
            }

            // Smooth per-render-frame (60-144 FPS) trail width shrinking curve during post-ground-impact decay (stateFrame > 0)
            // or whenever targetTrailWidth < currentRenderedTrailWidth so the trail disappears through dozens of smooth intermediate values.
            if (trail != null && trail.emitting && hasPreviousBall && previousBall.stateFrame != 0)
            {
                bool isPostBounceDecay = previousBall.stateFrame > 0;
                if (isPostBounceDecay || targetTrailWidth < currentRenderedTrailWidth)
                {
                    float frameDt = Time.timeScale > 0.0001f ? renderFrameDt : 0f;
                    if (isPostBounceDecay && postImpactTrailShrinkTimer > 0f)
                    {
                        postImpactTrailShrinkTimer = Mathf.Max(0f, postImpactTrailShrinkTimer - frameDt);
                        float decayLife = Mathf.Clamp01(postImpactTrailShrinkTimer / TrailPostBounceDecayDuration);
                        float smoothEnvelope = decayLife * decayLife * (3f - 2f * decayLife);
                        float desiredShrinkWidth = Mathf.Min(targetTrailWidth, currentRenderedTrailWidth * smoothEnvelope);
                        currentRenderedTrailWidth = Mathf.Lerp(
                            currentRenderedTrailWidth,
                            desiredShrinkWidth,
                            1f - Mathf.Exp(-TrailWidthShrinkLerpRate * frameDt));
                    }
                    else
                    {
                        currentRenderedTrailWidth = Mathf.Lerp(
                            currentRenderedTrailWidth,
                            targetTrailWidth,
                            1f - Mathf.Exp(-TrailWidthShrinkLerpRate * frameDt));
                    }
                    trail.widthMultiplier = Mathf.Max(0.002f, currentRenderedTrailWidth);
                }
            }

            bool isTimeScalePaused = Time.timeScale <= 0.0001f;
            float overlayDt = isTimeScalePaused ? 0f : renderFrameDt;
            if (midAirBurstTimer > 0f || originPuffTimer > 0f || spikeBeamTimer > 0f ||
                groundCrossRingTimer > 0f || groundExplosionTimer > 0f || groundSonicWaveTimer > 0f ||
                boomJumpRingTimer > 0f || jumpSpikeGroundTiltTimer > 0f ||
                CurrentJumpSpikeGroundTiltAngleDeg != 0f || didClampMainCamOrthoSize ||
                spikeSpeedPopupTimer > 0f || pointScoreRingTimer > 0f)
            {
                UpdateOverlayVisuals(overlayDt);
            }

            if (HasActiveStrikeExplosionOrFlightRing())
            {
                // Strictly driven by Time.deltaTime (NOT unscaledDeltaTime) so Two-Layer Pause (Time.timeScale == 0f)
                // freezes both the hand-contact cartoon explosion and mid-air sonic boom rings alongside the ball trail.
                UpdateStrikeExplosionsAndFlightRings(Time.deltaTime);
            }

            if (isAttackServePreviewActive)
            {
                if (isAttackServeAtMaxApex)
                {
                    float flowDt = Time.unscaledDeltaTime > 0.0001f ? Time.unscaledDeltaTime : (1f / 60f);
                    attackServeDotFlowPhase = Mathf.Repeat(attackServeDotFlowPhase + flowDt * attackServeDotFlowSpeed, 1f);
                    if (!attackServeDotsRenderedThisFrame)
                    {
                        RenderAttackServeTrajectoryPreviewDots();
                    }
                }
                else
                {
                    attackServeDotFlowPhase = 0f;
                    if (!areAttackServeDotsVisible && !attackServeDotsRenderedThisFrame)
                    {
                        RenderAttackServeTrajectoryPreviewDots();
                    }
                }
            }

            attackServeDotsRenderedThisFrame = false;
            didTickAdvanceThisFrame = false;
        }

        private void BindTable()
        {
            SimulationDataTable table = SimulationDataTable.Instance;
            if (table == boundTable) return;

            if (boundTable != null)
                boundTable.OnSnapshotCommitted -= OnSnapshotCommitted;

            boundTable = table;
            ResetTransientFeedback(true);
            if (boundTable != null)
                boundTable.OnSnapshotCommitted += OnSnapshotCommitted;
        }

        private void OnSnapshotCommitted(ulong tick)
        {
            if (boundTable == null || !boundTable.IsInitialized) return;

            // A duplicate callback cannot replay a one-shot. A lower tick is a simulation reset.
            if (hasProcessedTick && tick == lastProcessedTick) return;
            if (hasProcessedTick && tick < lastProcessedTick)
                ResetTransientFeedback(true);

            lastProcessedTick = tick;
            hasProcessedTick = true;
            didTickAdvanceThisFrame = true;
            scaledTimeSinceLastSimTick = 0f;
            isTimeScalePausedInFlight = false;

            if (!boundTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ball) ||
                !ball.hasPosition || !ball.hasSize || !ball.hasBallGameplayState)
            {
                hasPreviousBall = false;
                hasPreviousMatch = false;
                Array.Clear(hasPreviousCharacters, 0, hasPreviousCharacters.Length);
                ClearTrail();
                StopAudio();
                DisableOverlayVisuals();
                return;
            }

            Vector3 anchor = SimulationEntityReader.AnchorWorld(ball);
            Vector3 previousAnchor = hasPreviousBall ? SimulationEntityReader.AnchorWorld(previousBall) : anchor;
            Vector3 frameDelta = anchor - previousAnchor;
            if (hasPreviousBall && frameDelta.sqrMagnitude > 0.00001f)
            {
                currentBallVelocityDir = frameDelta.normalized;
            }
            previousBallWorldPos = previousAnchor;
            currentBallWorldPos = anchor;

            SimulationMatchRecord match = boundTable.MatchRecord;
            bool hasMatchBefore = hasPreviousMatch;
            SimulationMatchRecord matchBefore = previousMatch;
            bool wasAttackServePreviewActive = isAttackServePreviewActive;
            bool ballTrajectoryChangedThisTick = hasPreviousBall && DidBallTrajectoryChange(previousBall, ball);
            strikeExplosionTriggeredThisTick = false;
            spikeAcceptedThisTick = false;
            int acceptedTouchEntity = ProcessAcceptedActionSounds(boundTable, matchBefore.lastTouchEntity, ball,
                ballTrajectoryChangedThisTick);
            bool maxTouchEndedThisTick = hasMatchBefore &&
                                         IsSameSideFourthTouch(matchBefore.touchCount,
                                             matchBefore.lastTouchEntity, acceptedTouchEntity);

            bool serveStartedThisTick = hasPreviousBall && previousBall.stateFrame == 0 && ball.stateFrame == -1;
            bool enteredResetThisTick = !hasPreviousBall || (previousBall.stateFrame != 0 && ball.stateFrame == 0);
            bool serveOrReset = enteredResetThisTick || (previousBall.stateFrame != -1 && ball.stateFrame == -1);
            // Only treat a large step as a teleport when entering/leaving Reset (stateFrame == 0) and step exceeds threshold.
            // During active high-speed flight (FIXED_V0_MULTIPLIER = 7.20f, > 1.15m/tick), NEVER clear the trail!
            float stepDistanceWorld = hasPreviousBall ? Vector2.Distance(previousAnchor, anchor) : 0f;
            bool teleported = hasPreviousBall &&
                              (ball.stateFrame == 0 || previousBall.stateFrame == 0) &&
                              stepDistanceWorld > TrailTeleportThresholdWorld;

            bool activeBall = ball.stateFrame != 0;
            bool frozenSlowMoTick = activeBall && hasPreviousBall && !serveOrReset && !teleported &&
                                    acceptedTouchEntity < 0 &&
                                    (frameDelta.sqrMagnitude < 0.000001f ||
                                     (Mathf.Abs(ball.ballSpeed) < 0.0001f && lastActiveBallSpeed >= minimumTrailSpeed));
            bool nonTouchMidAirRedirect = hasPreviousBall && previousBall.stateFrame == -1 && ball.stateFrame == -1 &&
                                          acceptedTouchEntity < 0 &&
                                          DidNonTouchMidAirTrajectoryRedirect(previousBall, ball, lastActiveBallSpeed, lastActiveSignedBallSpeed);
            bool midRallyTrajectoryChanged = ball.stateFrame == -1 && hasPreviousBall && previousBall.stateFrame == -1 &&
                                             !serveOrReset && !teleported && !frozenSlowMoTick &&
                                             (acceptedTouchEntity >= 0 || nonTouchMidAirRedirect);
            isLastTickSimFrozen = frozenSlowMoTick;
            if (enteredResetThisTick || teleported)
            {
                pausedTrailLifetimeExtension = 0f;
                IsSimLayerPausedOrFrozen = false;
                hadSlowMoDuringCurrentFlight = false;
                activeSpikeTier = 0;
                isHighSpeedServeFlight = false;
            }
            else if (serveOrReset)
            {
                pausedTrailLifetimeExtension = 0f;
                IsSimLayerPausedOrFrozen = false;
                hadSlowMoDuringCurrentFlight = boundTable != null && boundTable.SlowMoFramesRemaining > 0;
                if (!spikeAcceptedThisTick)
                    activeSpikeTier = 0;
                isHighSpeedServeFlight = !spikeAcceptedThisTick &&
                                         Mathf.Abs(ball.ballSpeed) >= HighSpeedConnectingThresholdSim;
            }
            else if (midRallyTrajectoryChanged)
            {
                pausedTrailLifetimeExtension = 0f;
                IsSimLayerPausedOrFrozen = false;
                hadSlowMoDuringCurrentFlight = boundTable != null && boundTable.SlowMoFramesRemaining > 0;
                isHighSpeedServeFlight = false;
                if (!spikeAcceptedThisTick)
                {
                    activeSpikeTier = 0;
                    lastActiveBallSpeed = Mathf.Abs(ball.ballSpeed);
                    if (Mathf.Abs(ball.ballSpeed) > 0.0001f)
                        lastActiveSignedBallSpeed = ball.ballSpeed;
                    LastSpikeDisplayedPathSpeedKmh = 0f;
                    if (previousBall.ballSpeed * ball.ballSpeed < -0.01f)
                    {
                        spikeBeamTimer = 0f;
                        if (spikeLaserBeam != null) spikeLaserBeam.enabled = false;
                        if (spikeLaserBeamShadow != null) spikeLaserBeamShadow.enabled = false;
                    }
                }
            }
            else if (frozenSlowMoTick)
            {
                hadSlowMoDuringCurrentFlight = true;
                IsSimLayerPausedOrFrozen = true;
                pausedTrailLifetimeExtension = Mathf.Min(
                    MaxSlowMoTrailLifetimeExtension,
                    pausedTrailLifetimeExtension + FixedSimTickSeconds);
            }
            else
            {
                if (activeBall && boundTable != null && boundTable.SlowMoFramesRemaining > 0)
                {
                    hadSlowMoDuringCurrentFlight = true;
                }
                IsSimLayerPausedOrFrozen = false;
            }

            if (hasPreviousBall && IsGroundImpactTransition(previousBall, ball, maxTouchEndedThisTick,
                    CourtGeometry.FloorY))
            {
                isHighSpeedServeFlight = false;
                DisarmStrikeFlightSonicTracking();
                EmitGroundImpact(ball, tick);
            }

            if (serveOrReset || teleported)
            {
                if (ball.stateFrame == 0 || teleported)
                {
                    DisarmStrikeFlightSonicTracking();
                }
                if (ball.stateFrame == 0)
                {
                    lastActiveBallSpeed = 0f;
                    lastActiveSignedBallSpeed = 0f;
                    LastSpikeDisplayedPathSpeedKmh = 0f;
                }
                ClearTrail();
                // Only defer a post-move trail clear when entering Reset (ball.stateFrame == 0) or teleporting.
                // When launching a serve/spike (stateFrame == -1), keep emitting immediately from tick 0 so the first high-speed segment is never erased in LateUpdate!
                if (ball.stateFrame == 0 || teleported)
                {
                    pendingTrailClearAfterMove = true;
                }
                bool spikeTriggeredThisTick = activeSpikeTier > 0 && acceptedTouchEntity >= 0 && ball.stateFrame == -1;
                if (!spikeTriggeredThisTick && !strikeExplosionTriggeredThisTick)
                {
                    // Do NOT call StopAudio() on normal serve launches or post-point resets during active gameplay
                    // so ongoing polyphonic SFX (like the 2.0s BoomJump or GroundImpact reverb) never get cut off!
                    DisableOverlayVisuals();
                    if (impactParticles != null)
                        impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                if (serveStartedThisTick && !spikeTriggeredThisTick)
                {
                    float serveSimSpeed = Mathf.Abs(ball.ballSpeed);
                    float maxAttackServeTossSimSpeed = Mathf.Max(attackServeTossV0, DefaultAttackServeTossV0) * SimV0ToSpeedScale + 0.15f;
                    bool isGentleSameSideAttackServeToss = wasAttackServePreviewActive ||
                                                           (serveSimSpeed <= maxAttackServeTossSimSpeed &&
                                                            ball.ballSpeed > 0f &&
                                                            ball.landingX > 0.01f &&
                                                            ball.landingX < CourtGeometry.NetX * 0.85f);
                    if (!strikeExplosionTriggeredThisTick && serveSimSpeed > 0.01f && !isGentleSameSideAttackServeToss)
                    {
                        SimulationEntityRecord serveChar = FindClosestCharacterForStrike(boundTable, anchor, out bool foundServeChar);
                        TriggerStrikeHandExplosionAndFlightRings(serveChar, ball, isSpikeAction: false, hasValidCharacter: foundServeChar);
                        strikeExplosionTriggeredThisTick = true;
                    }
                    if (serveSimSpeed >= HighSpeedConnectingThresholdSim)
                    {
                        spikeOriginWorldPos = anchor;
                        spikeDirectionSign = ball.ballSpeed >= 0f ? 1f : -1f;
                        midAirBurstTimer = MidAirBurstDuration;
                        originPuffTimer = OriginPuffDuration;
                        UpdateOverlayVisuals(0f);
                    }
                }
            }

            ProcessScoreCelebration(boundTable, anchor, serveOrReset);

            // Keep the trail active whenever the ball is flying or bouncing (including after death stateFrame > 0!).
            // The trail is only disabled when the ball is held in Reset (stateFrame == 0).
            UpdateTrail(ball, anchor, activeBall);
            if ((ball.stateFrame == 0 || teleported) && trail != null)
            {
                trail.emitting = false;
            }

            UpdateAttackServeTrajectoryPreviewState(boundTable, ball);
            if (!strikeExplosionTriggeredThisTick)
            {
                AdvanceStrikeFlightSonicTrackingOnTick(ball, anchor, teleported, frozenSlowMoTick, acceptedTouchEntity);
            }

            previousBall = ball;
            hasPreviousBall = true;
            previousMatch = match;
            hasPreviousMatch = true;
        }

        private void ProcessScoreCelebration(SimulationDataTable table, Vector3 ballWorldAnchor, bool serveOrReset)
        {
            SimulationMatchRecord match = table.MatchRecord;
            int team0 = match.leftScore;
            int team1 = match.rightScore;

            if (!hasPreviousScore || table.CurrentTick <= 1 ||
                (team0 == 0 && team1 == 0) ||
                team0 < lastTeam0Score || team1 < lastTeam1Score)
            {
                lastTeam0Score = team0;
                lastTeam1Score = team1;
                hasPreviousScore = true;
                return;
            }

            if (team0 > lastTeam0Score || team1 > lastTeam1Score)
            {
                lastTeam0Score = team0;
                lastTeam1Score = team1;
                EmitPointScoredBurst(ballWorldAnchor);
            }
            else if (serveOrReset)
            {
                lastTeam0Score = team0;
                lastTeam1Score = team1;
            }
        }

        private void EmitPointScoredBurst(Vector3 ballWorldAnchor)
        {
            pointScoreWorldPos = GroundImpactEventCount > 0
                ? LastImpactWorldPosition
                : new Vector3(ballWorldAnchor.x, CourtGeometry.ToWorldY(CourtGeometry.FloorY), ballWorldAnchor.z);
            pointScoreRingTimer = PointScoreRingDuration;
            PointScoredBurstCount++;
            UpdateOverlayVisuals(0f);

            if (impactParticles == null) return;
            Color goldSpark = new Color(1.00f, 0.88f, 0.30f, 0.98f);
            Color cyanSpark = new Color(0.62f, 0.96f, 1.00f, 0.98f);
            impactParticles.Play(true);
            for (int i = 0; i < PointScoreParticleCount; i++)
            {
                float angle = (i / (float)PointScoreParticleCount) * Mathf.PI * 2f;
                float speed = (i % 2 == 0) ? 1.55f : 1.10f;
                var emit = new ParticleSystem.EmitParams
                {
                    position = pointScoreWorldPos + new Vector3(0f, 0.08f, 0f),
                    velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Abs(Mathf.Sin(angle)) * speed + 0.32f, 0f),
                    startLifetime = 0.34f,
                    startSize = (i % 2 == 0) ? 0.18f : 0.13f,
                    startColor = (i % 2 == 0) ? goldSpark : cyanSpark
                };
                impactParticles.Emit(emit, 1);
            }
        }

        /// <summary>
        /// Existing native output confirms a floor landing only on Alive -> terminal-frame while
        /// the committed ball AABB is at/below the authoritative floor. A terminal frame caused
        /// by an accepted max-touch action is explicitly excluded.
        /// </summary>
        public static bool IsGroundImpactTransition(SimulationEntityRecord previous,
            SimulationEntityRecord current, bool maxTouchEndedThisTick, float floorY)
        {
            return !maxTouchEndedThisTick &&
                   previous.hasBallGameplayState && current.hasBallGameplayState &&
                   previous.stateFrame == -1 && current.stateFrame > 0 &&
                   previous.hasPosition && current.hasPosition &&
                   previous.posY > floorY && current.posY <= floorY &&
                   CenterDistanceWorld(previous, current) <= TeleportClearDistance;
        }

        private static float CenterDistanceWorld(SimulationEntityRecord previous, SimulationEntityRecord current)
        {
            float previousX = previous.posX + previous.sizeX * 0.5f;
            float previousY = previous.posY + previous.sizeY * 0.5f;
            float currentX = current.posX + current.sizeX * 0.5f;
            float currentY = current.posY + current.sizeY * 0.5f;
            return Vector2.Distance(new Vector2(previousX, previousY), new Vector2(currentX, currentY)) /
                   CourtGeometry.PixelsPerMeter;
        }

        /// <summary>Matches native UpdateRallyTouch: only a fourth consecutive touch by that side ends the rally.</summary>
        public static bool IsSameSideFourthTouch(uint previousTouchCount, int previousLastTouchEntity,
            int acceptedTouchEntity)
        {
            return previousTouchCount >= NativeMaxTouchesPerTeam &&
                   previousLastTouchEntity >= 0 && acceptedTouchEntity >= 0 &&
                   previousLastTouchEntity / NativeCharactersPerSide == acceptedTouchEntity / NativeCharactersPerSide;
        }

        /// <summary>Recognizes only action-state edges/reset transitions returned by native output.</summary>
        public static bool IsAcceptedActionStart(SimulationEntityRecord previous,
            SimulationEntityRecord current, bool hasPrevious)
        {
            if (!current.hasCharacterActionState || current.actionStatus == (int)SimActionState.None)
                return false;

            // A first snapshot can be observed after an action already began (scene/table bind).
            // It establishes history; only a later committed transition is an event.
            if (!hasPrevious || !previous.hasCharacterActionState)
                return false;

            if (previous.actionStatus == (int)SimActionState.None)
                return true;

            return previous.actionStatus != current.actionStatus ||
                   (current.actionStatus == previous.actionStatus &&
                    current.actionRemainTime > previous.actionRemainTime + 0.001f);
        }

        private static bool DidBallTrajectoryChange(SimulationEntityRecord previous, SimulationEntityRecord current)
        {
            return !Mathf.Approximately(current.ballSpeed, previous.ballSpeed) ||
                   current.trajectoryType != previous.trajectoryType ||
                   !Mathf.Approximately(current.trajA, previous.trajA) ||
                   !Mathf.Approximately(current.trajB, previous.trajB) ||
                   !Mathf.Approximately(current.trajC, previous.trajC);
        }

        private static bool DidNonTouchMidAirTrajectoryRedirect(
            SimulationEntityRecord previous,
            SimulationEntityRecord current,
            float latchedSpeedAbs,
            float latchedSignedSpeed)
        {
            if (current.trajectoryType != previous.trajectoryType ||
                !Mathf.Approximately(current.trajA, previous.trajA))
            {
                return true;
            }

            // C++ TrajectoryUpdate.cpp applies decreaseC != 0 on airborne ticks, which only decreases (or clamps) trajC
            // and recalculates trajB while keeping trajA, trajectoryType, and ballSpeed constant. An upward jump in trajC
            // indicates an external redirect (Bump/Set/net pop).
            if (current.trajC > previous.trajC + MidAirTrajApexRiseThresholdPx)
            {
                return true;
            }

            float currAbs = Mathf.Abs(current.ballSpeed);
            float prevAbs = Mathf.Abs(previous.ballSpeed);
            if (currAbs > 0.0001f)
            {
                if (prevAbs > 0.0001f)
                {
                    return !Mathf.Approximately(current.ballSpeed, previous.ballSpeed);
                }

                if (Mathf.Abs(currAbs - latchedSpeedAbs) > 0.01f)
                {
                    return true;
                }

                if (Mathf.Abs(latchedSignedSpeed) > 0.0001f && current.ballSpeed * latchedSignedSpeed < 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private bool DidSpikeContactBall(SimulationEntityRecord character, SimulationEntityRecord ball,
            bool ballTrajectoryChangedThisTick)
        {
            Vector3 charWorld = character.hasPosition ? SimulationEntityReader.AnchorWorld(character) : Vector3.zero;
            bool withinCurrentProximity = !character.hasPosition || !ball.hasPosition ||
                                          Vector2.Distance(charWorld,
                                              SimulationEntityReader.AnchorWorld(ball)) <= SpikeContactMaxDistanceWorld;
            bool withinPreviousProximity = hasPreviousBall && character.hasPosition && previousBall.hasPosition &&
                                           Vector2.Distance(charWorld,
                                               SimulationEntityReader.AnchorWorld(previousBall)) <= SpikeContactMaxDistanceWorld;
            bool withinContactProximity = withinCurrentProximity || withinPreviousProximity;
            if (ballTrajectoryChangedThisTick)
                return withinContactProximity;

            if (hasPreviousBall && (Mathf.Abs(ball.ballSpeed) > 0.001f || Mathf.Abs(previousBall.ballSpeed) > 0.001f))
                return false;

            return withinContactProximity;
        }

        private int ProcessAcceptedActionSounds(SimulationDataTable table, int previousLastTouchEntity,
            SimulationEntityRecord currentBall, bool ballTrajectoryChangedThisTick)
        {
            int acceptedTouchEntity = -1;
            for (int entityId = 0; entityId < previousCharacters.Length; entityId++)
            {
                if (!table.TryGetEntity((uint)entityId, out SimulationEntityRecord character))
                {
                    hasPreviousCharacters[entityId] = false;
                    continue;
                }

                bool started = IsAcceptedActionStart(previousCharacters[entityId], character,
                    hasPreviousCharacters[entityId]);

                // Detect character jump takeoff from the court floor -> emit Single Boom Jump Ring + Sneaker Shoe Squeak & Boom Jump SFX
                if (hasPreviousCharacters[entityId] &&
                    previousCharacters[entityId].hasPosition && character.hasPosition)
                {
                    float floorBaseline = CourtGeometry.FloorY;
                    bool wasOnFloor = previousCharacters[entityId].posY <= floorBaseline + 2.5f;
                    bool tookOffAirborne = character.posY > floorBaseline + 3.0f &&
                                           (character.posY - previousCharacters[entityId].posY) > 1.2f;
                    if (wasOnFloor && tookOffAirborne)
                    {
                        EmitCharacterBoomJump(character);
                    }
                }

                bool spikeWhiffed = false;
                if (started)
                {
                    SimActionState state = (SimActionState)character.actionStatus;
                    if (state == SimActionState.Bump)
                    {
                        if (DidSpikeContactBall(character, currentBall, ballTrajectoryChangedThisTick))
                        {
                            if (acceptedTouchEntity < 0 || IsSameTeam(previousLastTouchEntity, entityId))
                                acceptedTouchEntity = entityId;
                            DisarmStrikeFlightSonicTracking();
                            activeSpikeTier = 0;
                            isHighSpeedServeFlight = false;
                            LastSpikeDisplayedPathSpeedKmh = 0f;
                            spikeBeamTimer = 0f;
                            if (spikeLaserBeam != null) spikeLaserBeam.enabled = false;
                            if (spikeLaserBeamShadow != null) spikeLaserBeamShadow.enabled = false;
                            ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
                            if (PlayOneShot(bumpClip, bumpVolume))
                            {
                                BumpSoundCount++;
                                bumpSoundCountsByEntity[entityId]++;
                            }
                        }
                    }
                    else if (state == SimActionState.Set)
                    {
                        if (DidSpikeContactBall(character, currentBall, ballTrajectoryChangedThisTick))
                        {
                            if (acceptedTouchEntity < 0 || IsSameTeam(previousLastTouchEntity, entityId))
                                acceptedTouchEntity = entityId;
                            DisarmStrikeFlightSonicTracking();
                            activeSpikeTier = 0;
                            isHighSpeedServeFlight = false;
                            LastSpikeDisplayedPathSpeedKmh = 0f;
                            spikeBeamTimer = 0f;
                            if (spikeLaserBeam != null) spikeLaserBeam.enabled = false;
                            if (spikeLaserBeamShadow != null) spikeLaserBeamShadow.enabled = false;
                            ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
                        }
                    }
                    else if (ServeActionStatusId != -999 && character.actionStatus == ServeActionStatusId)
                    {
                        if (Mathf.Abs(currentBall.ballSpeed) > 0.01f &&
                            DidSpikeContactBall(character, currentBall, ballTrajectoryChangedThisTick))
                        {
                            if (acceptedTouchEntity < 0 || IsSameTeam(previousLastTouchEntity, entityId))
                                acceptedTouchEntity = entityId;
                            TriggerStrikeHandExplosionAndFlightRings(character, currentBall, isSpikeAction: false, hasValidCharacter: true);
                            strikeExplosionTriggeredThisTick = true;
                        }
                    }
                    else if (state == SimActionState.Spike || state == SimActionState.SpikeLight ||
                             state == SimActionState.SpikeMedium || state == SimActionState.SpikeStrong)
                    {
                        if (DidSpikeContactBall(character, currentBall, ballTrajectoryChangedThisTick))
                        {
                            if (acceptedTouchEntity < 0 || IsSameTeam(previousLastTouchEntity, entityId))
                                acceptedTouchEntity = entityId;
                            if (PlayOneShot(spikeClip, spikeVolume))
                            {
                                SpikeSoundCount++;
                                spikeSoundCountsByEntity[entityId]++;
                            }
                            spikeAcceptedThisTick = true;
                            isHighSpeedServeFlight = false;
                            ApplySpikeTierTrail(state);
                            EmitSpikeShockwave(character, currentBall, state);
                        }
                        else
                        {
                            spikeWhiffed = true;
                        }
                    }
                }

                previousCharacters[entityId] = character;
                if (spikeWhiffed)
                    previousCharacters[entityId].actionStatus = (int)SimActionState.None;
                hasPreviousCharacters[entityId] = true;
            }
            return acceptedTouchEntity;
        }

        private void EmitCharacterBoomJump(SimulationEntityRecord character)
        {
            Vector3 charAnchor = SimulationEntityReader.AnchorWorld(character);
            boomJumpWorldPos = new Vector3(charAnchor.x, CourtGeometry.ToWorldY(CourtGeometry.FloorY) + 0.02f, 0f);
            boomJumpRingTimer = BoomJumpRingDuration;
            BoomJumpEventCount++;
            if (PlayPolyphonicSfx(jumpSqueakBoomClip, Mathf.Clamp(jumpSqueakBoomVolume * BoomJumpPlaybackVolumeScale, 0f, 1.5f)))
            {
                BoomJumpSoundCount++;
            }
            UpdateOverlayVisuals(0f);
        }

        private void ApplyTrailGradientIfChanged(int gradientId, Gradient gradient)
        {
            if (trail == null || gradient == null) return;
            if (lastAppliedTrailGradientId == gradientId) return;
            lastAppliedTrailGradientId = gradientId;
            trail.colorGradient = gradient;
        }

        private void ApplySpikeTierTrail(SimActionState state)
        {
            if (state == SimActionState.SpikeLight)
            {
                activeSpikeTier = 1;
                ApplyTrailGradientIfChanged(TrailGradientSpikeLightId, spikeLightTrailGradient);
            }
            else if (state == SimActionState.SpikeMedium)
            {
                activeSpikeTier = 2;
                ApplyTrailGradientIfChanged(TrailGradientSpikeMediumId, spikeMediumTrailGradient);
            }
            else
            {
                activeSpikeTier = 3;
                ApplyTrailGradientIfChanged(TrailGradientSpikeStrongId, spikeStrongTrailGradient);
            }
        }

        private static bool IsSameTeam(int firstEntityId, int secondEntityId) =>
            firstEntityId >= 0 && secondEntityId >= 0 &&
            firstEntityId / NativeCharactersPerSide == secondEntityId / NativeCharactersPerSide;

        private static bool IsTouchAction(SimActionState state)
        {
            return state == SimActionState.Bump || state == SimActionState.Set ||
                   state == SimActionState.Spike || state == SimActionState.SpikeLight ||
                   state == SimActionState.SpikeMedium || state == SimActionState.SpikeStrong;
        }

        private void UpdateTrail(SimulationEntityRecord ball, Vector3 anchor, bool active)
        {
            if (trail == null) return;
            // 100% direct synchronization with C++ Sim layer ball.ballSpeed (|traj->speed|, ZERO Unity unit conversion!)
            float rawSimSpeed = Mathf.Abs(ball.ballSpeed);
            float fallbackSimDelta = (!ball.hasBallTrajectory && hasPreviousBall &&
                                      Vector2.Distance(previousBallWorldPos, anchor) <= TrailTeleportThresholdWorld)
                ? Vector2.Distance(new Vector2(previousBall.posX, previousBall.posY), new Vector2(ball.posX, ball.posY))
                : 0f;
            float candidateSpeed = ball.hasBallTrajectory ? rawSimSpeed : Mathf.Max(rawSimSpeed, fallbackSimDelta);
            if (active && candidateSpeed >= minimumTrailSpeed)
            {
                lastActiveBallSpeed = candidateSpeed;
                if (Mathf.Abs(ball.ballSpeed) >= 0.0001f)
                {
                    lastActiveSignedBallSpeed = ball.ballSpeed;
                }
            }

            // Preserve latched C++ Sim flight speed ONLY during slow-motion frozen ticks or post-impact bounces (stateFrame > 0),
            // never on a live slow vertical Set/Bump!
            bool allowLatchedFlightSpeed = isLastTickSimFrozen || ball.stateFrame > 0;
            float simSpeed = (active && allowLatchedFlightSpeed && candidateSpeed < minimumTrailSpeed &&
                              lastActiveBallSpeed >= minimumTrailSpeed)
                ? lastActiveBallSpeed
                : candidateSpeed;

            bool emit = active && simSpeed >= minimumTrailSpeed;
            trail.emitting = emit;
            if (!emit)
            {
                baseTrailTime = Mathf.Max(0.05f, slowTrailDuration);
                trail.time = isTimeScalePausedInFlight
                    ? PausedTrailHoldSeconds
                    : Mathf.Min(MaxActiveRallyTrailTime, baseTrailTime + pausedTrailLifetimeExtension);
                if (!active && ball.stateFrame == 0 && trail.positionCount > 0)
                    trail.Clear();
                return;
            }

            // Direct synchronous trail width in C++ Sim speed units ("van toc bao nhieu, trail rong bay nhieu"):
            // trailWidth = trailBaseWidth * (simBallSpeed / trailBaseSpeed) * trailSpeedMultiplier
            float computedWidth = ComputeSpikeTrailWidth(simSpeed);
            targetTrailWidth = computedWidth;
            if (ball.stateFrame == -1 || currentRenderedTrailWidth <= 0.0001f || computedWidth > currentRenderedTrailWidth)
            {
                postImpactTrailShrinkTimer = TrailPostBounceDecayDuration;
                currentRenderedTrailWidth = computedWidth;
                trail.widthMultiplier = computedWidth;
            }
            else if (ball.stateFrame > 0 && postImpactTrailShrinkTimer <= 0f)
            {
                postImpactTrailShrinkTimer = TrailPostBounceDecayDuration;
            }

            if (activeSpikeTier > 0)
            {
                baseTrailTime = Mathf.Max(0.05f, fastTrailDuration);
            }
            else if (isHighSpeedServeFlight && simSpeed >= HighSpeedConnectingThresholdSim)
            {
                baseTrailTime = Mathf.Max(0.05f, fastTrailDuration);
                ApplyTrailGradientIfChanged(TrailGradientHighSpeedServeId, highSpeedServeTrailGradient);
            }
            else
            {
                float lowSpeedT = Mathf.Clamp01(simSpeed / HighSpeedConnectingThresholdSim);
                float minLowTime = Mathf.Max(0.05f, slowTrailDuration);
                float maxLowTime = Mathf.Max(minLowTime, fastTrailDuration * 0.72f);
                baseTrailTime = Mathf.Lerp(minLowTime, maxLowTime, lowSpeedT);
                ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
            }

            float activeTrailTime = Mathf.Min(MaxActiveRallyTrailTime, baseTrailTime + pausedTrailLifetimeExtension);
            trail.time = isTimeScalePausedInFlight ? PausedTrailHoldSeconds : activeTrailTime;

            // The SimulationEntityReader owns the rendered transform; this observer never writes it.
            if (entityReader == null) entityReader = GetComponent<SimulationEntityReader>();
            if (entityReader != null && entityReader.EntityId != SimulationDataTable.ENTITY_BALL)
                trail.emitting = false;
        }

        private void EmitSpikeShockwave(SimulationEntityRecord character, SimulationEntityRecord ball,
            SimActionState state)
        {
            if (!character.hasPosition || !character.hasSize) return;
            Vector3 charAnchor = SimulationEntityReader.AnchorWorld(character);
            Vector3 charHitPos = new Vector3(charAnchor.x,
                charAnchor.y + SimulationEntityReader.ToWorldLength(character.sizeY) * 0.85f, 0f);
            Vector3 burstPos = (ball.hasPosition && ball.hasSize)
                ? Vector3.Lerp(charHitPos, SimulationEntityReader.AnchorWorld(ball), 0.65f)
                : charHitPos;

            spikeOriginWorldPos = burstPos;
            currentBallWorldPos = (ball.hasPosition && ball.hasSize)
                ? SimulationEntityReader.AnchorWorld(ball)
                : burstPos;
            spikeDirectionSign = character.facingDirection != 0
                ? Mathf.Sign(character.facingDirection)
                : (character.entityId < NativeCharactersPerSide ? 1f : -1f);

            midAirBurstTimer = MidAirBurstDuration;
            originPuffTimer = OriginPuffDuration;
            spikeBeamTimer = SpikeBeamMaxDuration;
            Vector3 initialFlashDir;
            if (ball.hasBallTrajectory && Mathf.Abs(ball.trajA) > 0.0000001f)
            {
                float slope = 2f * ball.trajA * (ball.posX + ball.trajB);
                initialFlashDir = new Vector3(spikeDirectionSign, slope * spikeDirectionSign, 0f).normalized;
            }
            else if (currentBallVelocityDir.sqrMagnitude > 0.001f)
            {
                initialFlashDir = currentBallVelocityDir.normalized;
            }
            else
            {
                initialFlashDir = new Vector3(spikeDirectionSign * 0.85f, -0.52f, 0f).normalized;
            }
            spikeLightningEndWorldPos = spikeOriginWorldPos + initialFlashDir * SpikeContactFlashLengthMeters;

            if (spikeLaserBeam != null)
            {
                Gradient beamGrad = activeSpikeTier == 1
                    ? spikeLightTrailGradient
                    : (activeSpikeTier == 2 ? spikeMediumTrailGradient : spikeStrongTrailGradient);
                if (beamGrad != null) spikeLaserBeam.colorGradient = beamGrad;
                float beamW = activeSpikeTier == 1
                    ? BeamWidthLight
                    : (activeSpikeTier == 2 ? BeamWidthMedium : BeamWidthStrong);
                spikeLaserBeam.widthMultiplier = beamW;
                UpdateSpikeLightningPolyline(spikeOriginWorldPos, spikeLightningEndWorldPos);
                spikeLaserBeam.enabled = true;
                if (spikeLaserBeamShadow != null)
                {
                    spikeLaserBeamShadow.widthMultiplier = beamW * 1.35f;
                    spikeLaserBeamShadow.enabled = true;
                }
            }

            // Decouple Horizontal Velocity v0 (Quantity 1: dx/tick along X) from Displayed Full-Path Velocity (Quantity 2: 2D trajectory path dS/dt in km/h):
            float displayedSpeedKmh = ComputeStrikeDisplayedSpeedKmh(
                ball,
                isSpikeAction: true,
                out float simHorizontalV0Speed,
                out float pathToHorizontalRatio,
                out float simContactHeight,
                out float baselineFloorPx);
            LastSpikeHorizontalV0Speed = simHorizontalV0Speed;
            LastSpikeImpactSimSpeed = simHorizontalV0Speed;
            LastSpikeFullPathSpeedSim = simHorizontalV0Speed * pathToHorizontalRatio;
            LastSpikeDisplayedPathSpeedKmh = displayedSpeedKmh;
            int displaySpeed = Mathf.RoundToInt(displayedSpeedKmh);
            LastSpikeImpactKmh = displaySpeed;

            if (Mathf.Abs(ball.ballSpeed) > 0.01f || simHorizontalV0Speed > 0.01f)
            {
                TriggerStrikeHandExplosionAndFlightRings(
                    character,
                    ball,
                    isSpikeAction: true,
                    hasValidCharacter: true,
                    precomputedSpeedKmh: displayedSpeedKmh);
                strikeExplosionTriggeredThisTick = true;
            }
            float realityMult = Mathf.Max(0.01f, SpikeNativeBridge.GetMultiplierReality());
            float rawHeightAboveFloorPx = Mathf.Max(0f, simContactHeight - baselineFloorPx);
            float contactHeightAboveFloorPx = rawHeightAboveFloorPx / realityMult;
            int contactHeightInt = Mathf.RoundToInt(contactHeightAboveFloorPx);
            float contactHeightMeters = (rawHeightAboveFloorPx / Mathf.Max(1f, CourtGeometry.PixelsPerMeter)) / realityMult;
            LastSpikeContactHeightMeters = contactHeightMeters;

            int speedInt = Mathf.FloorToInt(displayedSpeedKmh);
            int speedDec = Mathf.Clamp(Mathf.RoundToInt((displayedSpeedKmh - speedInt) * 100f), 0, 99);
            cachedSimSpeedRichText = $"{speedInt}<size=65%>.{speedDec:D2} km/h</size>";
            cachedSimSpeedPlainText = $"{speedInt}.{speedDec:D2} km/h";

            int heightInt = Mathf.FloorToInt(contactHeightMeters);
            int heightDec = Mathf.Clamp(Mathf.RoundToInt((contactHeightMeters - heightInt) * 100f), 0, 99);
            cachedSimHeightRichText = $"{heightInt}<size=65%>.{heightDec:D2} m</size>";
            cachedSimHeightPlainText = $"{heightInt}.{heightDec:D2} m";
            LastSimSpeedPopupLabel = $"{displayedSpeedKmh:F1} km/h | {contactHeightMeters:F2} m";

            // Debug.Log($"[DLL_BALL_SPEED] {dllBallSpeed}");
            // Debug.Log($"[UNITY_DISPLAY_BALL_SPEED] {displaySpeed}");

            if (showSimSpeedPopup)
            {
                spikeSpeedPopupOrigin = ComputeTopCenterPopupWorldPosition();
                spikeSpeedPopupTimer = SimSpeedPopupDurationSeconds;
                simSpeedPopupTimer = SimSpeedPopupDurationSeconds;
                SetSpikePopupText(FormatSpikeHudPopupText(contactHeightInt, displaySpeed), true);
            }

            UpdateOverlayVisuals(0f);

            if (impactParticles == null) return;
            // Directional golden-yellow lightning & soft white glow motes along the spike streak (replacing radial boom explosion)
            Color lightningGold = new Color(1.00f, 0.86f, 0.16f, 0.92f);
            Color softWhiteGlow = new Color(1.00f, 0.99f, 0.92f, 0.78f);
            Vector3 streakDir = new Vector3(spikeDirectionSign * 0.82f, -0.57f, 0f).normalized;
            Vector3 perpDir = new Vector3(-streakDir.y, streakDir.x, 0f);
            impactParticles.Play(true);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                float side = (i % 2 == 0 ? 1f : -1f) * 0.08f;
                var emit = new ParticleSystem.EmitParams
                {
                    position = burstPos + streakDir * (t * 0.28f) + perpDir * side,
                    velocity = streakDir * Mathf.Lerp(0.95f, 2.10f, t) + perpDir * (side * 1.5f),
                    startLifetime = 0.22f,
                    startSize = (i % 2 == 0) ? 0.15f : 0.11f,
                    startColor = (i % 2 == 0) ? lightningGold : softWhiteGlow
                };
                impactParticles.Emit(emit, 1);
            }
        }

        private void EmitGroundImpact(SimulationEntityRecord ball, ulong tick)
        {
            Vector3 center = SimulationEntityReader.AnchorWorld(ball);
            Vector3 contact = new Vector3(center.x, CourtGeometry.ToWorldY(CourtGeometry.FloorY), center.z);
            LastImpactWorldPosition = contact;

            // 100% spawn rate on every ball ground impact:
            // Spawn the smooth perspective-flattened glowing white + cyan-halo elliptical shockwave rings
            // AND always (100% probability) rotate the screen (Camera.main) & scene objects proportionally to ball speed:
            // TiltAngleDegrees = 10.0 deg * (speedKmh / 100.0 km/h)
            bool isJumpSpikeOrSpikeLanding = activeSpikeTier > 0 || hadSlowMoDuringCurrentFlight;
            activeGroundSonicMaxRadius = Mathf.Max(groundSonicWaveMaxRadius, jumpSpikeGroundSonicWaveMaxRadius);
            groundSonicWaveTimer = groundSonicWaveDuration;
            groundCrossRingTimer = groundSonicWaveDuration;
            groundExplosionTimer = groundSonicWaveDuration;
            GroundExplosionBurstCount++;
            lastGroundRingTierScale = activeGroundSonicMaxRadius / Mathf.Max(0.2f, groundSonicWaveMaxRadius);

            float preBounceSimSpeed = (hasPreviousBall && Mathf.Abs(previousBall.ballSpeed) > 0.0001f)
                ? Mathf.Abs(previousBall.ballSpeed)
                : (Mathf.Abs(ball.ballSpeed) > 0.0001f ? Mathf.Abs(ball.ballSpeed) : lastActiveBallSpeed);
            if (lastActiveBallSpeed > preBounceSimSpeed)
            {
                preBounceSimSpeed = lastActiveBallSpeed;
            }
            if (preBounceSimSpeed <= 0.0001f && hasPreviousBall)
            {
                preBounceSimSpeed = Mathf.Max(0.50f, Mathf.Abs(previousBall.posY - ball.posY));
            }
            SimulationEntityRecord preBounceRefBall = (hasPreviousBall && previousBall.hasBallTrajectory) ? previousBall : ball;
            float pythagoreanFallbackKmh = ComputeStrikeDisplayedSpeedKmh(preBounceRefBall, isSpikeAction: false, out _, out _, out _, out _);
            float fallbackSpeedKmh = pythagoreanFallbackKmh > 0.01f
                ? pythagoreanFallbackKmh
                : preBounceSimSpeed * SimPxPerTickToKmh;
            float speedKmhForTilt = LastSpikeDisplayedPathSpeedKmh > 0.01f
                ? LastSpikeDisplayedPathSpeedKmh
                : fallbackSpeedKmh;
            LastGroundTiltImpactSpeedKmh = speedKmhForTilt;

            float clampedMaxTiltDeg = Mathf.Clamp(maxGroundTiltAngleDegrees, MinGroundTiltMaxAngleDeg, MaxGroundTiltMaxAngleDeg);
            float targetTiltAngleMag = Mathf.Min(ComputeGroundTiltAngleDegrees(speedKmhForTilt), clampedMaxTiltDeg);
            // Landing-side directional tilt: right court (contact.x >= netWorldX) -> +tiltDeg (camera CCW, right side of view dips down);
            // left court (contact.x < netWorldX) -> -tiltDeg (camera CW, left side of view dips down).
            float netWorldX = CourtGeometry.ToWorldX(CourtGeometry.NetX);
            float tiltDir = contact.x >= netWorldX ? 1f : -1f;
            float tiltDeg = tiltDir * targetTiltAngleMag;
            LastJumpSpikeGroundTiltAngleDeg = tiltDeg;
            CurrentJumpSpikeGroundTiltAngleDeg = tiltDeg;
            jumpSpikeGroundTiltTimer = jumpSpikeGroundTiltDuration;
            JumpSpikeGroundTiltCount++;
            ApplyWorldObjectsTilt(CurrentJumpSpikeGroundTiltAngleDeg);

            if (spikeLaserBeam != null)
            {
                spikeBeamTimer = 0f;
                spikeLaserBeam.enabled = false;
                if (spikeLaserBeamShadow != null)
                    spikeLaserBeamShadow.enabled = false;
            }

            // Preserve coherent Pythagorean km/h across Spike HUD contact and floor impact diagnostics.
            float simImpactSpeed = Mathf.Abs(ball.ballSpeed) > 0.0001f ? Mathf.Abs(ball.ballSpeed) : lastActiveBallSpeed;
            LastSpikeImpactSimSpeed = simImpactSpeed;
            LastSpikeImpactKmh = Mathf.RoundToInt(speedKmhForTilt);

            UpdateOverlayVisuals(0f);

            if (impactParticles != null)
            {
                impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                impactParticles.transform.position = contact;
                impactParticles.Play(true);
                int burstCount = isJumpSpikeOrSpikeLanding ? GroundExplosionSpikeParticleCount : ImpactParticleCount;
                float burstSpeedScale = isJumpSpikeOrSpikeLanding ? 1.25f : 0.90f;
                // Focused V-chevron golden-yellow & soft white rebound streak motes + horizontal ellipse rim glow (zero chaotic boom debris)
                Color goldenReboundCol = new Color(1.00f, 0.86f, 0.22f, 0.62f);
                Color whiteFloorGlowCol = new Color(0.96f, 0.99f, 1.00f, 0.52f);
                for (int i = 0; i < burstCount; i++)
                {
                    float t = i / (float)Mathf.Max(1, burstCount - 1);
                    bool isVReboundBranch = (i % 2 == 0);
                    Vector3 vel;
                    Vector3 spawnPos;
                    if (isVReboundBranch)
                    {
                        // V-chevron rebound arms angled upward along incoming & outgoing bounce directions
                        float armSign = (i % 4 == 0) ? spikeDirectionSign : -spikeDirectionSign * 0.75f;
                        Vector3 armDir = new Vector3(armSign * 1.15f, 0.85f, 0f).normalized;
                        vel = armDir * (Mathf.Lerp(1.10f, 2.85f, t) * burstSpeedScale);
                        spawnPos = contact + armDir * (t * 0.22f);
                    }
                    else
                    {
                        // Low horizontal floor-hugging white ring mist along the elliptical shockwave plane
                        float sideSign = (t < 0.5f) ? -1f : 1f;
                        vel = new Vector3(sideSign * Mathf.Lerp(1.20f, 2.90f, Mathf.Abs(t - 0.5f) * 2f) * burstSpeedScale, 0.14f, 0f);
                        spawnPos = contact + new Vector3(sideSign * 0.18f, 0.03f, 0f);
                    }
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = spawnPos,
                        velocity = vel,
                        startLifetime = Mathf.Lerp(0.24f, 0.38f, 1f - Mathf.Abs(t - 0.5f) * 2f),
                        startSize = isVReboundBranch ? 0.22f : 0.34f,
                        startColor = isVReboundBranch ? goldenReboundCol : whiteFloorGlowCol
                    };
                    impactParticles.Emit(emit, 1);
                }
            }

            bool soundPlayed = PlayOneShot(groundClip, groundImpactVolume);
            GroundImpactEventCount++;
            if (soundPlayed) GroundImpactSoundCount++;
            LastGroundImpactTick = tick;
            // Debug.Log($"[P04_BALL_FEEDBACK] ground impact tick={tick} entity={ball.entityId} nativePos=({ball.posX:F2},{ball.posY:F2}) world=({contact.x:F3},{contact.y:F3})");
        }

        private void CreateTrail()
        {
            trail = GetComponent<TrailRenderer>();
            if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();
            feedbackMaterial = CreateFeedbackMaterial();
            if (feedbackMaterial != null) trail.sharedMaterial = feedbackMaterial;
            defaultTrailGradient = CreateTrailGradient();
            highSpeedServeTrailGradient = CreateHighSpeedServeTrailGradient();
            spikeLightTrailGradient = CreateSpikeLightTrailGradient();
            spikeMediumTrailGradient = CreateSpikeMediumTrailGradient();
            spikeStrongTrailGradient = CreateSpikeStrongTrailGradient();
            trail.emitting = false;
            trail.time = slowTrailDuration;
            trail.minVertexDistance = DefaultTrailMinVertexDistanceMeters;
            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Stretch;
            // Rectangular-corner ribbon profile (0 cap vertices, 0 corner vertices, constant 1.0f width from head to tail instead of meteor cone)
            trail.numCornerVertices = 0;
            trail.numCapVertices = 0;
            trail.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            trail.widthMultiplier = CourtGeometry.ToWorldLength(slowTrailWidth);
            lastAppliedTrailGradientId = TrailGradientNoneId;
            ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
            trail.autodestruct = false;
            SpriteRenderer sprite = GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                trail.sortingLayerID = sprite.sortingLayerID;
                trail.sortingOrder = sprite.sortingOrder - 1;
            }
            trail.Clear();
        }

        private void CreateImpactParticles()
        {
            Transform existing = transform.Find("P04_GroundImpactParticles");
            impactObject = existing != null ? existing.gameObject : new GameObject("P04_GroundImpactParticles");
            impactObject.transform.SetParent(transform, false);
            impactParticles = impactObject.GetComponent<ParticleSystem>();
            if (impactParticles == null) impactParticles = impactObject.AddComponent<ParticleSystem>();

            impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = impactParticles.main;
            main.duration = 0.45f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.40f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.19f);
            main.startColor = impactColor;
            main.gravityModifier = 0.12f;
            main.scalingMode = ParticleSystemScalingMode.Local;

            var emission = impactParticles.emission;
            emission.enabled = false;
            var shape = impactParticles.shape;
            shape.enabled = false;
            var colorOverLifetime = impactParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

            var renderer = impactParticles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingLayerID = trail != null ? trail.sortingLayerID : 0;
            renderer.sortingOrder = trail != null ? trail.sortingOrder + 2 : 2;
            if (feedbackMaterial != null) renderer.sharedMaterial = feedbackMaterial;
            impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void CreateAudioSource()
        {
            Transform existing = transform.Find("P04_BallFeedbackAudio");
            GameObject audioObject = existing != null ? existing.gameObject : new GameObject("P04_BallFeedbackAudio");
            audioObject.transform.SetParent(transform, false);
            audioSource = audioObject.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = audioObject.AddComponent<AudioSource>();
            ConfigureSfxAudioSource(audioSource);
            sfxPolyphonicPool[0] = audioSource;

            for (int i = 1; i < SfxPolyphonyChannelCount; i++)
            {
                string channelName = "P04_BallFeedbackAudio_Poly_" + i;
                Transform existingChannel = audioObject.transform.Find(channelName);
                GameObject channelObj = existingChannel != null ? existingChannel.gameObject : new GameObject(channelName);
                channelObj.transform.SetParent(audioObject.transform, false);
                AudioSource channelSource = channelObj.GetComponent<AudioSource>();
                if (channelSource == null) channelSource = channelObj.AddComponent<AudioSource>();
                ConfigureSfxAudioSource(channelSource);
                sfxPolyphonicPool[i] = channelSource;
            }

            ApplySfxAudioSettings();
        }

        private static void ConfigureSfxAudioSource(AudioSource source)
        {
            if (source == null) return;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            source.pitch = 1f;
        }

        private void CreateArenaAmbience()
        {
            Transform existing = transform.Find("P04_ArenaAmbienceAudio");
            GameObject bgmObject = existing != null ? existing.gameObject : new GameObject("P04_ArenaAmbienceAudio");
            bgmObject.transform.SetParent(transform, false);
            bgmAudioSource = bgmObject.GetComponent<AudioSource>();
            if (bgmAudioSource == null) bgmAudioSource = bgmObject.AddComponent<AudioSource>();
            bgmAudioSource.playOnAwake = false;
            bgmAudioSource.loop = true;
            bgmAudioSource.spatialBlend = 0f;
            bool initialMuted = !enableBgm || arenaBgmVolume <= 0.0001f;
            bgmAudioSource.mute = initialMuted;
            bgmAudioSource.volume = !initialMuted ? Mathf.Clamp01(arenaBgmVolume) * ArenaBgmMasterGain : 0f;

            if (arenaBgmClip == null)
            {
                // High-Tempo 152 BPM Arcade Sports Electronic/Rock Driving BGM ("nhac nen dang nhip do cao"):
                // 32 beats (8 bars) at 152 BPM (beatPeriod = 0.394737s, sixteenthPeriod = 0.098684s -> duration = 12.6316s)
                const int sampleRate = 22050;
                const float bpm = 152.0f;
                const float beatPeriod = 60.0f / bpm;
                const float eighthPeriod = beatPeriod * 0.5f;
                const float sixteenthPeriod = beatPeriod * 0.25f;
                const float duration = beatPeriod * 32.0f;
                int count = Mathf.CeilToInt(duration * sampleRate);
                var samples = new float[count];
                // Driving minor-key anime sports progression: E2 -> C2 -> D2 -> B1 (2 bars each)
                float[] bassRoots = { 82.41f, 65.41f, 73.42f, 61.74f };
                // High-energy 32-step eighth-note synth rock lead riff in E minor
                float[] leadNotes =
                {
                    329.63f, 392.00f, 493.88f, 659.25f, 587.33f, 493.88f, 392.00f, 493.88f,
                    261.63f, 329.63f, 392.00f, 523.25f, 493.88f, 392.00f, 329.63f, 392.00f,
                    293.66f, 369.99f, 440.00f, 587.33f, 523.25f, 440.00f, 369.99f, 440.00f,
                    246.94f, 311.13f, 369.99f, 493.88f, 587.33f, 493.88f, 392.00f, 369.99f
                };
                var hihatRng = new System.Random(1520);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)sampleRate;
                    int bar = Mathf.Clamp((int)(t / (beatPeriod * 8.0f)), 0, 3);
                    int beatIndex = (int)(t / beatPeriod);
                    int eighthIndex = (int)(t / eighthPeriod) % 32;
                    int sixteenthIndex = (int)(t / sixteenthPeriod);
                    float beatLocal = Mathf.Repeat(t, beatPeriod);
                    float eighthLocal = Mathf.Repeat(t, eighthPeriod);
                    float sixteenthLocal = Mathf.Repeat(t, sixteenthPeriod);

                    // 1. High-impact 152 BPM four-on-the-floor kick drum
                    float kickEnv = Mathf.Exp(-beatLocal * 22f);
                    float kickFreq = Mathf.Lerp(150f, 48f, Mathf.Clamp01(beatLocal * 18f));
                    float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * beatLocal) * kickEnv * 0.54f;

                    // 2. Snappy backbeat snare & driving 16th-note hi-hat groove
                    float noise = (float)(hihatRng.NextDouble() * 2.0 - 1.0);
                    float snareTone = Mathf.Sin(2f * Mathf.PI * 195f * beatLocal) * Mathf.Exp(-beatLocal * 30f) * 0.16f;
                    float snare = (beatIndex % 2 == 1) ? (noise * Mathf.Exp(-beatLocal * 25f) * 0.25f + snareTone) : 0f;
                    float hatAccent = (sixteenthIndex % 2 == 1) ? 0.14f : 0.07f;
                    float hat = noise * Mathf.Exp(-sixteenthLocal * 56f) * hatAccent;

                    // 3. Fast 16th-note rolling octave bassline
                    float bassMul = (sixteenthIndex % 4 == 2) ? 2.0f : ((sixteenthIndex % 4 == 3) ? 1.5f : 1.0f);
                    float bassHz = bassRoots[bar] * bassMul;
                    float bassEnv = Mathf.Exp(-sixteenthLocal * 10.5f);
                    float bass = (Mathf.Sin(2f * Mathf.PI * bassHz * t) +
                                  0.52f * Mathf.Sin(2f * Mathf.PI * (bassHz * 2f) * t)) * bassEnv * 0.36f;

                    // 4. High-tempo saw/pulse synth lead melody + power chord fifth
                    float leadHz = leadNotes[eighthIndex];
                    float fifthHz = leadHz * 1.4983f;
                    float leadEnv = Mathf.Exp(-eighthLocal * 6.8f);
                    float lead = (Mathf.Sin(2f * Mathf.PI * leadHz * t) +
                                  0.42f * Mathf.Sin(2f * Mathf.PI * (leadHz * 2f) * t) +
                                  0.26f * Mathf.Sin(2f * Mathf.PI * fifthHz * t)) * leadEnv * 0.28f;

                    samples[i] = Mathf.Clamp((kick + snare + hat + bass + lead) * 0.80f, -1f, 1f);
                }
                arenaBgmClip = AudioClip.Create("P04_MedievalArenaAmbience", count, 1, sampleRate, false);
                arenaBgmClip.SetData(samples, 0);
            }
            bgmAudioSource.clip = arenaBgmClip;
            ApplyBgmAudioSettings();
        }

        private void SyncPersistentAudioSettingsBeforeInit()
        {
            Spike.Meta.SpikeSettingsService service = Spike.Meta.SpikeSettingsService.Instance;
            if (service == null)
            {
                return;
            }

            if (subscribedSettingsService != service)
            {
                if (subscribedSettingsService != null)
                {
                    subscribedSettingsService.OnSettingsChanged -= HandlePersistentSettingsChanged;
                }

                subscribedSettingsService = service;
            }

            subscribedSettingsService.OnSettingsChanged -= HandlePersistentSettingsChanged;
            subscribedSettingsService.OnSettingsChanged += HandlePersistentSettingsChanged;

            Spike.Meta.SpikeSettingsData cfg = service.Current;
            if (cfg != null)
            {
                enableBgm = !cfg.bgmMuted;
                enableSfx = !cfg.sfxMuted;
                arenaBgmVolume = Mathf.Clamp01(cfg.bgmVolume);
                sfxMasterVolume = Mathf.Clamp01(cfg.sfxVolume);
                lastSyncedEnableBgm = enableBgm;
                lastSyncedBgmVolume = arenaBgmVolume;
                lastSyncedEnableSfx = enableSfx;
                lastSyncedSfxMasterVolume = sfxMasterVolume;
            }
        }

        private void HandlePersistentSettingsChanged(Spike.Meta.SpikeSettingsData cfg)
        {
            if (cfg == null)
            {
                return;
            }

            enableBgm = !cfg.bgmMuted;
            enableSfx = !cfg.sfxMuted;
            arenaBgmVolume = Mathf.Clamp01(cfg.bgmVolume);
            sfxMasterVolume = Mathf.Clamp01(cfg.sfxVolume);
            lastSyncedEnableBgm = enableBgm;
            lastSyncedBgmVolume = arenaBgmVolume;
            lastSyncedEnableSfx = enableSfx;
            lastSyncedSfxMasterVolume = sfxMasterVolume;

            ApplyBgmAudioSettings();
            ApplySfxAudioSettings();
        }

        private void SyncInspectorAudioSettingsIfChanged()
        {
            if (enableBgm != lastSyncedEnableBgm || !Mathf.Approximately(arenaBgmVolume, lastSyncedBgmVolume))
            {
                ApplyBgmAudioSettings();
            }
            if (enableSfx != lastSyncedEnableSfx || !Mathf.Approximately(sfxMasterVolume, lastSyncedSfxMasterVolume))
            {
                ApplySfxAudioSettings();
            }
        }

        private void ApplyBgmAudioSettings()
        {
            arenaBgmVolume = Mathf.Clamp01(arenaBgmVolume);
            lastSyncedEnableBgm = enableBgm;
            lastSyncedBgmVolume = arenaBgmVolume;

            if (bgmAudioSource == null)
            {
                if (Application.isPlaying && isActiveAndEnabled)
                {
                    CreateArenaAmbience();
                }
                return;
            }

            bool muted = !enableBgm || arenaBgmVolume <= 0.0001f;
            bgmAudioSource.mute = muted;
            bgmAudioSource.volume = !muted ? Mathf.Clamp01(arenaBgmVolume) * ArenaBgmMasterGain : 0f;

            if (muted)
            {
                if (bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Pause();
                }
                return;
            }

            if (Application.isPlaying && isActiveAndEnabled)
            {
                if (bgmAudioSource.clip == null && arenaBgmClip != null)
                {
                    bgmAudioSource.clip = arenaBgmClip;
                }
                if (bgmAudioSource.clip != null && !bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Play();
                }
            }
        }

        private void ApplySfxAudioSettings()
        {
            sfxMasterVolume = Mathf.Clamp01(sfxMasterVolume);
            lastSyncedEnableSfx = enableSfx;
            lastSyncedSfxMasterVolume = sfxMasterVolume;

            bool muted = !enableSfx || sfxMasterVolume <= 0.0001f;
            float effectiveVolume = !muted ? sfxMasterVolume : 0f;
            if (audioSource != null)
            {
                audioSource.mute = muted;
                audioSource.volume = effectiveVolume;
            }
            for (int i = 0; i < SfxPolyphonyChannelCount; i++)
            {
                AudioSource channel = sfxPolyphonicPool[i];
                if (channel != null)
                {
                    channel.mute = muted;
                    channel.volume = effectiveVolume;
                }
            }
        }

        private void CreatePlaceholderClips()
        {
            // Synthesized SFX matched to https://www.youtube.com/watch?v=Qo0kCZF0NWA:
            // spike clang, bump deflect, Ground Impact Boom, and the Owner's 2.0s unboosted BoomJump.wav clip.
            spikeClip = CreateProceduralClip("P04 Iron Spike Clang", 0.14f, 925f, 410f, 0.16f);
            bumpClip = CreateProceduralClip("P04 Armored Bump Deflect", 0.08f, 380f, 220f, 0.09f);
            groundClip = CreateVideoStyleGroundSlamClip("P04 Heavy Iron Ground Impact");
            jumpSqueakBoomClip = LoadOrCreateBoomJumpClip("BoomJump");
        }

        private AudioClip LoadOrCreateBoomJumpClip(string clipName)
        {
            ownsJumpSqueakBoomClip = false;
            string diskWavPath = Application.dataPath + BoomJumpRelativeWavPath;
            AudioClip diskClip = TryLoadPcmWavFromDisk(diskWavPath, clipName);
            if (diskClip != null)
            {
                ownsJumpSqueakBoomClip = true;
                return diskClip;
            }

            AudioClip resourceClip = Resources.Load<AudioClip>(BoomJumpResourcePath);
            if (resourceClip != null && resourceClip.length <= 2.05f)
            {
                return resourceClip;
            }

            ownsJumpSqueakBoomClip = true;
            return CreateVideoStyleJumpSqueakAndBoomClip(clipName);
        }

        private static AudioClip TryLoadPcmWavFromDisk(string filePath, string clipName)
        {
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
                return null;

            byte[] bytes = System.IO.File.ReadAllBytes(filePath);
            if (bytes == null || bytes.Length < 44)
                return null;

            // Parse RIFF WAVE header chunks (fmt & data)
            if (bytes[0] != 'R' || bytes[1] != 'I' || bytes[2] != 'F' || bytes[3] != 'F' ||
                bytes[8] != 'W' || bytes[9] != 'A' || bytes[10] != 'V' || bytes[11] != 'E')
            {
                return null;
            }

            int channels = 0;
            int sampleRate = 0;
            int bitsPerSample = 0;
            int dataOffset = -1;
            int dataSize = 0;
            int pos = 12;

            while (pos + 8 <= bytes.Length)
            {
                int chunkId = bytes[pos] | (bytes[pos + 1] << 8) | (bytes[pos + 2] << 16) | (bytes[pos + 3] << 24);
                int chunkSize = BitConverter.ToInt32(bytes, pos + 4);
                int chunkDataStart = pos + 8;
                if (chunkSize < 0 || chunkDataStart + chunkSize > bytes.Length)
                    break;

                // "fmt " = 0x20746D66
                if (chunkId == 0x20746D66 && chunkSize >= 16)
                {
                    int audioFormat = BitConverter.ToUInt16(bytes, chunkDataStart);
                    if (audioFormat != 1) // 1 = PCM
                        return null;
                    channels = BitConverter.ToUInt16(bytes, chunkDataStart + 2);
                    sampleRate = BitConverter.ToInt32(bytes, chunkDataStart + 4);
                    bitsPerSample = BitConverter.ToUInt16(bytes, chunkDataStart + 14);
                }
                // "data" = 0x61746164
                else if (chunkId == 0x61746164)
                {
                    dataOffset = chunkDataStart;
                    dataSize = chunkSize;
                    break;
                }

                pos = chunkDataStart + chunkSize + (chunkSize & 1);
            }

            if (channels <= 0 || sampleRate <= 0 || bitsPerSample != 16 || dataOffset < 0 || dataSize <= 0)
                return null;

            int totalSamples = dataSize / 2;
            int frameCount = totalSamples / channels;
            if (frameCount <= 0)
                return null;

            var floatSamples = new float[frameCount * channels];
            int byteIdx = dataOffset;
            for (int i = 0; i < floatSamples.Length && byteIdx + 1 < bytes.Length; i++)
            {
                short pcm = (short)(bytes[byteIdx] | (bytes[byteIdx + 1] << 8));
                floatSamples[i] = Mathf.Clamp(pcm / 32768.0f, -1f, 1f);
                byteIdx += 2;
            }

            AudioClip clip = AudioClip.Create(clipName, frameCount, channels, sampleRate, false);
            clip.SetData(floatSamples, 0);
            return clip;
        }

        private AudioClip CreateVideoStyleJumpSqueakAndBoomClip(string clipName)
        {
            // Synthesized from FFT analysis of Boom Jump + Sneaker Shoe Friction Squeak in https://www.youtube.com/watch?v=Qo0kCZF0NWA:
            // 1. Rubber Sneaker Sole Friction Squeak on Hardwood Court (0..82ms):
            //    High-Q frequency-modulated chirp sweeping 2300 Hz -> 3080 Hz -> 2380 Hz (FFT ShoeSqueakChirp dom=2300..3078Hz)
            // 2. Boom Jump Sub-Bass Air Explosion (18..360ms):
            //    Deep sub-boom 125 Hz -> 50 Hz (FFT SubBoom dom=72Hz->50Hz, E=390.36) + LowPunch 125 Hz + MidBody 458 Hz
            const int sampleRate = 44100;
            const float duration = 0.36f;
            int frameCount = Mathf.CeilToInt(duration * sampleRate);
            var samples = new float[frameCount];
            var rng = new System.Random(4110);

            float squeakPhase = 0f;
            float boomSubPhase = 0f;
            float boomPunchPhase = 0f;
            float lpNoise = 0f;

            for (int i = 0; i < frameCount; i++)
            {
                float t = i / (float)sampleRate;

                // Part A: Gym Shoe Rubber-on-Hardwood Friction Squeak (double-chirp slip-stick profile in 0..85ms)
                float squeakSignal = 0f;
                if (t < 0.088f)
                {
                    float st = t / 0.088f;
                    // Slip-stick rubber vibration curve peaking around 3080 Hz
                    float chirpCurve = Mathf.Sin(st * Mathf.PI);
                    float microStick = Mathf.Sin(st * Mathf.PI * 6.0f) * 0.08f;
                    float squeakFreq = Mathf.Lerp(2300f, 3080f, Mathf.Clamp01(chirpCurve + microStick));
                    squeakPhase += 2f * Mathf.PI * squeakFreq / sampleRate;
                    float squeakEnv = Mathf.Sin(st * Mathf.PI) * Mathf.Exp(-st * 1.4f);
                    squeakSignal = (Mathf.Sin(squeakPhase) * 0.78f +
                                    Mathf.Sin(squeakPhase * 2.0f) * 0.24f) * squeakEnv * 0.46f;
                }

                // Part B: Explosive Boom Jump Sub-Bass & Air Shockwave (peaking right as feet leave the floor)
                float bt = Mathf.Max(0f, t - 0.014f);
                float subFreq = Mathf.Lerp(48f, 128f, Mathf.Exp(-bt * 16.0f));
                boomSubPhase += 2f * Mathf.PI * subFreq / sampleRate;
                float subEnv = (t >= 0.014f) ? Mathf.Exp(-bt * 8.8f) : (t / 0.014f);
                float subBoom = Mathf.Sin(boomSubPhase) * subEnv * 0.92f;

                float punchFreq = Mathf.Lerp(72f, 145f, Mathf.Exp(-bt * 24.0f));
                boomPunchPhase += 2f * Mathf.PI * punchFreq / sampleRate;
                float punchEnv = Mathf.Exp(-bt * 15.0f);
                float midBody = Mathf.Sin(2f * Mathf.PI * 458f * bt) * Mathf.Exp(-bt * 36.0f) * 0.34f;
                float punchBoom = (Mathf.Sin(boomPunchPhase) * 0.65f + midBody) * punchEnv;

                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = Mathf.Lerp(lpNoise, rawNoise, 0.20f);
                float airBurst = lpNoise * Mathf.Exp(-bt * 22.0f) * 0.42f;

                float tailFade = Mathf.Clamp01((duration - t) / 0.06f);
                float mixed = squeakSignal + (float)Math.Tanh((subBoom + punchBoom + airBurst) * 1.55f) * 0.85f;
                samples[i] = Mathf.Clamp(mixed * tailFade, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, frameCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateVideoStyleGroundSlamClip(string clipName)
        {
            // Synthesized from FFT & 25ms RMS envelope analysis of https://www.youtube.com/watch?v=2by5rx-O7_E:
            // - SubBass (40-110Hz, dom=108Hz->40Hz, E=338.49): deep chest-thumping boom drop
            // - LowPunch (110-280Hz, dom=110Hz, E=142.77): tight hardwood gym-floor thud
            // - MidSlap (280-900Hz, dom=525Hz & 782Hz, E=61.75): sharp leather-on-court slap
            // - HighCrack (900-3200Hz, dom=925Hz & 1112Hz & 3155Hz, E=27.06): sonic impact whip crack
            // - Stadium Hall Reverb Tail (60..420ms multi-tap early reflections @ 65ms, 130ms, 205ms, 280ms)
            const int sampleRate = 44100;
            const float duration = 0.42f;
            int frameCount = Mathf.CeilToInt(duration * sampleRate);
            var drySamples = new float[frameCount];
            var finalSamples = new float[frameCount];
            var random = new System.Random(2086);

            float subPhase = 0f;
            float punchPhase = 0f;
            float lpNoise = 0f;
            float bpNoise = 0f;

            for (int i = 0; i < frameCount; i++)
            {
                float t = i / (float)sampleRate;

                // 1. Sub-Bass Thunder Drop (112 Hz -> 40 Hz exponential sweep over 220ms)
                float subFreq = Mathf.Lerp(40f, 112f, Mathf.Exp(-t * 14.5f));
                subPhase += 2f * Mathf.PI * subFreq / sampleRate;
                float subEnv = Mathf.Exp(-t * 7.8f);
                float subWave = Mathf.Sin(subPhase) * subEnv * 0.95f;

                // 2. Low-Punch Court Resonance (185 Hz -> 108 Hz over 95ms)
                float punchFreq = Mathf.Lerp(108f, 185f, Mathf.Exp(-t * 28f));
                punchPhase += 2f * Mathf.PI * punchFreq / sampleRate;
                float punchEnv = Mathf.Exp(-t * 16.5f);
                float punchWave = (Mathf.Sin(punchPhase) + 0.35f * Mathf.Sin(punchPhase * 1.5f)) * punchEnv * 0.68f;

                // 3. Hardwood Court Slap (dominant FFT peaks at 525 Hz & 782 Hz)
                float slapEnv = Mathf.Exp(-t * 42f);
                float slapWave = (Mathf.Sin(2f * Mathf.PI * 525f * t) * 0.62f +
                                  Mathf.Sin(2f * Mathf.PI * 782f * t) * 0.48f) * slapEnv * 0.52f;

                // 4. High-Velocity Sonic Crack (925 Hz, 1112 Hz, 3155 Hz + filtered transient burst)
                float crackEnv = Mathf.Exp(-t * 85f);
                float rawNoise = (float)(random.NextDouble() * 2.0 - 1.0);
                lpNoise = Mathf.Lerp(lpNoise, rawNoise, 0.24f);
                bpNoise = Mathf.Lerp(bpNoise, rawNoise - lpNoise, 0.45f);
                float crackTone = (Mathf.Sin(2f * Mathf.PI * 925f * t) * 0.50f +
                                   Mathf.Sin(2f * Mathf.PI * 1112f * t) * 0.35f +
                                   Mathf.Sin(2f * Mathf.PI * 3155f * t) * 0.20f) * crackEnv;
                float impactNoise = (lpNoise * 0.65f * Mathf.Exp(-t * 26f)) + (bpNoise * 0.85f * crackEnv);

                // Soft-clipping saturation for punchy arcade compression matching 2by5rx-O7_E
                float combined = subWave + punchWave + slapWave + crackTone * 0.42f + impactNoise * 0.58f;
                drySamples[i] = (float)Math.Tanh(combined * 1.65f);
            }

            // 5. Multi-Tap Stadium Hall Reverb Tail (matching the 25ms RMS echo peaks at +62ms, +128ms, +195ms, +265ms)
            int[] tapDelays =
            {
                (int)(0.028f * sampleRate),
                (int)(0.062f * sampleRate),
                (int)(0.128f * sampleRate),
                (int)(0.195f * sampleRate),
                (int)(0.265f * sampleRate)
            };
            float[] tapGains = { 0.42f, 0.36f, 0.28f, 0.20f, 0.14f };

            float reverbLp = 0f;
            for (int i = 0; i < frameCount; i++)
            {
                float t = i / (float)sampleRate;
                float echoSum = 0f;
                for (int tap = 0; tap < tapDelays.Length; tap++)
                {
                    int srcIdx = i - tapDelays[tap];
                    if (srcIdx >= 0)
                    {
                        echoSum += drySamples[srcIdx] * tapGains[tap];
                    }
                }
                // Warm low-pass filter on the stadium hall echo tail
                reverbLp = Mathf.Lerp(reverbLp, echoSum, 0.16f);
                float tailFade = Mathf.Clamp01((duration - t) / 0.08f);
                finalSamples[i] = Mathf.Clamp((drySamples[i] * 0.88f + reverbLp * 0.64f) * tailFade, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, frameCount, 1, sampleRate, false);
            clip.SetData(finalSamples, 0);
            return clip;
        }

        private AudioClip CreateProceduralClip(string clipName, float duration, float startHz, float endHz, float noiseMix)
        {
            const int sampleRate = 22050;
            int frameCount = Mathf.CeilToInt(duration * sampleRate);
            var samples = new float[frameCount];
            var random = new System.Random(clipName.GetHashCode());
            for (int i = 0; i < frameCount; i++)
            {
                float t = i / (float)sampleRate;
                float progress = t / duration;
                float frequency = Mathf.Lerp(startHz, endHz, progress);
                float envelope = (1f - progress) * (1f - progress);
                // Fundamental + metallic inharmonic overtones for forged-iron character
                float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * t);
                float metallicOvertone = 0.35f * Mathf.Sin(2f * Mathf.PI * (frequency * 2.41f) * t) +
                                         0.18f * Mathf.Sin(2f * Mathf.PI * (frequency * 3.83f) * t);
                float tone = (fundamental + metallicOvertone) * 0.72f;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                samples[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * envelope, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, frameCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private Material CreateFeedbackMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                // Debug.LogWarning("[P04_BALL_FEEDBACK] No compatible sprite shader found; trail/effect material uses Unity's default renderer material.", this);
                return null;
            }
            var mat = new Material(shader)
            {
                name = "P04_RuntimeBallFeedbackMaterial",
                mainTexture = Texture2D.whiteTexture
            };
            return mat;
        }

        private static Gradient CreateTrailGradient()
        {
            // Normal Rally (Serve / Receive / Set): Clean, semi-transparent Silver-Cyan/White air ribbon (KIQbyAcdmSM)
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.88f, 0.96f, 1.00f), 0f),
                    new GradientColorKey(new Color(0.72f, 0.90f, 1.00f), 0.50f),
                    new GradientColorKey(new Color(0.60f, 0.84f, 1.00f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.45f, 0f),
                    new GradientAlphaKey(0.20f, 0.50f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private static Gradient CreateHighSpeedServeTrailGradient()
        {
            // High-speed Golden-Yellow Lightning Connecting Ribbon (#FFF68F -> #FFD82E -> #C87A08) with progressive tail fade
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.96f, 0.56f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.85f, 0.18f), 0.52f),
                    new GradientColorKey(new Color(0.78f, 0.48f, 0.03f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.48f, 0.48f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private static readonly GradientColorKey[] SpikeLightColorKeys =
        {
            new GradientColorKey(new Color(1.00f, 0.98f, 0.66f), 0f),
            new GradientColorKey(new Color(1.00f, 0.85f, 0.18f), 0.50f),
            new GradientColorKey(new Color(0.72f, 0.43f, 0.02f), 1f)
        };

        private static readonly GradientAlphaKey[] SpikeLightAlphaKeys =
        {
            new GradientAlphaKey(0.95f, 0f),
            new GradientAlphaKey(0.50f, 0.48f),
            new GradientAlphaKey(0f, 1f)
        };

        private static readonly GradientColorKey[] SpikeMediumColorKeys =
        {
            new GradientColorKey(new Color(1.00f, 0.94f, 0.40f), 0f),
            new GradientColorKey(new Color(1.00f, 0.80f, 0.08f), 0.50f),
            new GradientColorKey(new Color(0.62f, 0.35f, 0.02f), 1f)
        };

        private static readonly GradientAlphaKey[] SpikeMediumAlphaKeys =
        {
            new GradientAlphaKey(0.97f, 0f),
            new GradientAlphaKey(0.52f, 0.50f),
            new GradientAlphaKey(0f, 1f)
        };

        private static readonly GradientColorKey[] SpikeStrongColorKeys =
        {
            new GradientColorKey(new Color(1.00f, 0.94f, 0.36f), 0f),
            new GradientColorKey(new Color(1.00f, 0.82f, 0.08f), 0.52f),
            new GradientColorKey(new Color(0.56f, 0.30f, 0.02f), 1f)
        };

        private static readonly GradientAlphaKey[] SpikeStrongAlphaKeys =
        {
            new GradientAlphaKey(0.98f, 0f),
            new GradientAlphaKey(0.55f, 0.52f),
            new GradientAlphaKey(0f, 1f)
        };

        private static readonly GradientColorKey[] SpikeShadowColorKeys =
        {
            new GradientColorKey(new Color(0.42f, 0.21f, 0.04f), 0f),
            new GradientColorKey(new Color(0.32f, 0.15f, 0.03f), 0.60f),
            new GradientColorKey(new Color(0.20f, 0.09f, 0.02f), 1f)
        };

        private static readonly GradientAlphaKey[] SpikeShadowAlphaKeys =
        {
            new GradientAlphaKey(0.58f, 0f),
            new GradientAlphaKey(0.48f, 0.72f),
            new GradientAlphaKey(0f, 1f)
        };

        private static Gradient CreateSpikeLightTrailGradient()
        {
            // SpikeLight: Bright White-Gold -> Golden-Yellow connecting ribbon (#FFFAA8 -> #FFD82E -> #B86E05) with progressive tail fade
            var gradient = new Gradient();
            gradient.SetKeys(SpikeLightColorKeys, SpikeLightAlphaKeys);
            return gradient;
        }

        private static Gradient CreateSpikeMediumTrailGradient()
        {
            // SpikeMedium: Electric Golden-Yellow -> Warm Amber connecting ribbon (#FFF066 -> #FFCC14 -> #9E5804) with progressive tail fade
            var gradient = new Gradient();
            gradient.SetKeys(SpikeMediumColorKeys, SpikeMediumAlphaKeys);
            return gradient;
        }

        private static Gradient CreateSpikeStrongTrailGradient()
        {
            // SpikeStrong / Spike (Golden-Yellow Lightning Streak #FFD82E -> #F5B800 -> #7A4204) with progressive tail fade
            var gradient = new Gradient();
            gradient.SetKeys(SpikeStrongColorKeys, SpikeStrongAlphaKeys);
            return gradient;
        }

        private static Gradient CreateSpikeLightningShadowGradient()
        {
            // Dark Burnt-Amber / Smoky Brown-Orange shadow streak offset behind the golden lightning bolt
            var gradient = new Gradient();
            gradient.SetKeys(SpikeShadowColorKeys, SpikeShadowAlphaKeys);
            return gradient;
        }

        private static void EnsureKmhStringCache()
        {
            if (cachedKmhStrings != null) return;
            int count = MaxSpikePopupKmh - MinSpikePopupKmh + 1;
            cachedKmhStrings = new string[count];
            for (int i = 0; i < count; i++)
            {
                cachedKmhStrings[i] = (MinSpikePopupKmh + i) + " km/h";
            }
        }

        private static string GetCachedKmhString(int kmh)
        {
            EnsureKmhStringCache();
            int idx = Mathf.Clamp(kmh - MinSpikePopupKmh, 0, cachedKmhStrings.Length - 1);
            return cachedKmhStrings[idx];
        }

        private void CreateSpikeAndImpactOverlays()
        {
            EnsureKmhStringCache();
            Transform parentRoot = impactObject != null ? impactObject.transform : transform;
            int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
            int baseOrder = trail != null ? trail.sortingOrder : 1;

            sonicCrescentRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_SonicCrescentArc",
                GetOrCreateSonicCrescentSprite(), sortingLayerId, baseOrder + 3, out sonicCrescentTransform);
            radialSpeedLinesRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_RadialSpeedLines",
                GetOrCreateRadialSpeedLinesSprite(), sortingLayerId, baseOrder + 2, out radialSpeedLinesTransform);
            xSlashSparkRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_XSlashSpark",
                GetOrCreateXSlashSparkSprite(), sortingLayerId, baseOrder + 4, out xSlashSparkTransform);
            originPuffRingRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_OriginPuffRing",
                GetOrCreateOriginPuffRingSprite(), sortingLayerId, baseOrder + 1, out originPuffRingTransform);
            groundCrossRingRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_GroundGoldenCrossRing",
                GetOrCreateGoldenCrossRingSprite(), sortingLayerId, baseOrder + 3, out groundCrossRingTransform);
            groundExplosionBurstRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_GroundExplosionBurst",
                GetOrCreateGroundExplosionBurstSprite(), sortingLayerId, baseOrder + 6, out groundExplosionBurstTransform);
            for (int i = 0; i < GroundSonicWaveCount; i++)
            {
                groundSonicWaveRenderers[i] = GetOrCreateChildOverlayRenderer(parentRoot,
                    "P04_GroundSonicWave_" + i, GetOrCreateGroundSonicWaveSprite(),
                    sortingLayerId, baseOrder + 3 + i, out groundSonicWaveTransforms[i]);
            }
            boomJumpRingRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_BoomJumpRing",
                GetOrCreateGroundSonicWaveSprite(), sortingLayerId, baseOrder + 3, out boomJumpRingTransform);
            pointScoreRingRenderer = GetOrCreateChildOverlayRenderer(parentRoot, "P04_PointScoreBurstRing",
                GetOrCreateGoldenCrossRingSprite(), sortingLayerId, baseOrder + 4, out pointScoreRingTransform);

            EnsureAttackServeTrajectoryRoot(sortingLayerId, baseOrder);
            EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);

            Transform existingPopup = parentRoot.Find("P04_SpikeSpeedPopup");
            GameObject popupObj = existingPopup != null ? existingPopup.gameObject : new GameObject("P04_SpikeSpeedPopup");
            spikeSpeedPopupTransform = popupObj.transform;
            spikeSpeedPopupTransform.SetParent(parentRoot, false);
            spikeSpeedPopupText = popupObj.GetComponent<TextMesh>();
            if (spikeSpeedPopupText == null) spikeSpeedPopupText = popupObj.AddComponent<TextMesh>();
            spikeSpeedPopupText.text = FormatSpikeHudPopupText(313, 192);
            spikeSpeedPopupText.anchor = TextAnchor.MiddleCenter;
            spikeSpeedPopupText.alignment = TextAlignment.Center;
            spikeSpeedPopupText.fontSize = SpikeSpeedPopupFontSize;
            spikeSpeedPopupText.characterSize = SpikeSpeedPopupCharacterSize;
            spikeSpeedPopupText.lineSpacing = 0.88f;
            spikeSpeedPopupText.fontStyle = FontStyle.Bold;
            spikeSpeedPopupText.richText = false;
            spikeSpeedPopupText.color = new Color(1f, 1f, 1f, 0f);
            spikeSpeedPopupTransform.localScale = Vector3.zero;
            spikeSpeedPopupRenderer = popupObj.GetComponent<MeshRenderer>();
            if (spikeSpeedPopupRenderer != null)
            {
                spikeSpeedPopupRenderer.sortingLayerID = sortingLayerId;
                spikeSpeedPopupRenderer.sortingOrder = baseOrder + 8;
                spikeSpeedPopupRenderer.enabled = false;
            }

            Vector2[] outlineDirections =
            {
                new Vector2(-1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, -1f),
                new Vector2(0f, 1f),
                new Vector2(-0.7071f, -0.7071f),
                new Vector2(0.7071f, -0.7071f),
                new Vector2(-0.7071f, 0.7071f),
                new Vector2(0.7071f, 0.7071f)
            };
            for (int i = 0; i < SpikeSpeedPopupOutlineCount; i++)
            {
                string outlineName = "P04_SpikeSpeedPopup_Outline_" + i;
                Transform existingOutline = spikeSpeedPopupTransform.Find(outlineName);
                GameObject outlineObj = existingOutline != null ? existingOutline.gameObject : new GameObject(outlineName);
                Transform outlineTransform = outlineObj.transform;
                outlineTransform.SetParent(spikeSpeedPopupTransform, false);
                outlineTransform.localPosition = new Vector3(
                    outlineDirections[i].x * SpikeSpeedPopupOutlineOffset,
                    outlineDirections[i].y * SpikeSpeedPopupOutlineOffset,
                    0.001f);
                outlineTransform.localRotation = Quaternion.identity;
                outlineTransform.localScale = Vector3.one;

                TextMesh outlineText = outlineObj.GetComponent<TextMesh>();
                if (outlineText == null) outlineText = outlineObj.AddComponent<TextMesh>();
                outlineText.text = spikeSpeedPopupText.text;
                outlineText.anchor = TextAnchor.MiddleCenter;
                outlineText.alignment = TextAlignment.Center;
                outlineText.fontSize = SpikeSpeedPopupFontSize;
                outlineText.characterSize = SpikeSpeedPopupCharacterSize;
                outlineText.lineSpacing = 0.88f;
                outlineText.fontStyle = FontStyle.Bold;
                outlineText.richText = false;
                outlineText.color = new Color(0f, 0f, 0f, 0f);
                spikeSpeedPopupOutlineTexts[i] = outlineText;

                MeshRenderer outlineRenderer = outlineObj.GetComponent<MeshRenderer>();
                if (outlineRenderer != null)
                {
                    outlineRenderer.sortingLayerID = sortingLayerId;
                    outlineRenderer.sortingOrder = baseOrder + 7;
                    outlineRenderer.enabled = false;
                }
                spikeSpeedPopupOutlineRenderers[i] = outlineRenderer;
            }

            spikeLightningShadowGradient = CreateSpikeLightningShadowGradient();
            runtimeSpikeBeamGradient = new Gradient();
            runtimeSpikeBeamShadowGradient = new Gradient();

            Transform existingBeamShadow = parentRoot.Find("P04_SpikeLaserBeam_Shadow");
            GameObject beamShadowObj = existingBeamShadow != null ? existingBeamShadow.gameObject : new GameObject("P04_SpikeLaserBeam_Shadow");
            beamShadowObj.transform.SetParent(parentRoot, false);
            spikeLaserBeamShadow = beamShadowObj.GetComponent<LineRenderer>();
            if (spikeLaserBeamShadow == null) spikeLaserBeamShadow = beamShadowObj.AddComponent<LineRenderer>();
            if (feedbackMaterial != null) spikeLaserBeamShadow.sharedMaterial = feedbackMaterial;
            spikeLaserBeamShadow.useWorldSpace = true;
            spikeLaserBeamShadow.positionCount = SpikeLightningVertexCount;
            spikeLaserBeamShadow.numCapVertices = 0;
            spikeLaserBeamShadow.numCornerVertices = 0;
            spikeLaserBeamShadow.alignment = LineAlignment.View;
            spikeLaserBeamShadow.textureMode = LineTextureMode.Stretch;
            spikeLaserBeamShadow.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.85f),
                new Keyframe(0.55f, 1.00f),
                new Keyframe(1f, 0.55f));
            spikeLaserBeamShadow.widthMultiplier = BeamWidthStrong * 1.35f;
            spikeLaserBeamShadow.colorGradient = spikeLightningShadowGradient;
            spikeLaserBeamShadow.sortingLayerID = sortingLayerId;
            spikeLaserBeamShadow.sortingOrder = baseOrder + 4;
            spikeLaserBeamShadow.enabled = false;

            Transform existingBeam = parentRoot.Find("P04_SpikeLaserBeam");
            GameObject beamObj = existingBeam != null ? existingBeam.gameObject : new GameObject("P04_SpikeLaserBeam");
            beamObj.transform.SetParent(parentRoot, false);
            spikeLaserBeam = beamObj.GetComponent<LineRenderer>();
            if (spikeLaserBeam == null) spikeLaserBeam = beamObj.AddComponent<LineRenderer>();
            if (feedbackMaterial != null) spikeLaserBeam.sharedMaterial = feedbackMaterial;
            spikeLaserBeam.useWorldSpace = true;
            spikeLaserBeam.positionCount = SpikeLightningVertexCount;
            spikeLaserBeam.numCapVertices = 0;
            spikeLaserBeam.numCornerVertices = 0;
            spikeLaserBeam.alignment = LineAlignment.View;
            spikeLaserBeam.textureMode = LineTextureMode.Stretch;
            spikeLaserBeam.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.72f),
                new Keyframe(0.50f, 1.00f),
                new Keyframe(1f, 0.48f));
            spikeLaserBeam.widthMultiplier = BeamWidthStrong;
            spikeLaserBeam.colorGradient = spikeStrongTrailGradient;
            spikeLaserBeam.sortingLayerID = sortingLayerId;
            spikeLaserBeam.sortingOrder = baseOrder + 5;
            spikeLaserBeam.enabled = false;
        }

        private void UpdateSpikeLightningPolyline(Vector3 startWorld, Vector3 endWorld)
        {
            if (spikeLaserBeam == null) return;
            if (spikeLaserBeam.positionCount != SpikeLightningVertexCount)
                spikeLaserBeam.positionCount = SpikeLightningVertexCount;
            if (spikeLaserBeamShadow != null && spikeLaserBeamShadow.positionCount != SpikeLightningVertexCount)
                spikeLaserBeamShadow.positionCount = SpikeLightningVertexCount;

            // Concise, smooth contact-flash streak localized at spikeOriginWorldPos (zero zig-zag chord or detached shadow line
            // competing with the continuous curved TrailRenderer ribbon).
            for (int i = 0; i < SpikeLightningVertexCount; i++)
            {
                float t = i / (float)(SpikeLightningVertexCount - 1);
                Vector3 pt = Vector3.Lerp(startWorld, endWorld, t);
                spikeLaserBeam.SetPosition(i, pt);
                if (spikeLaserBeamShadow != null)
                {
                    spikeLaserBeamShadow.SetPosition(i, pt);
                }
            }
        }

        private Camera GetCachedMainCamera()
        {
            if (cachedMainCamera != null && cachedMainCamera.isActiveAndEnabled)
            {
                return cachedMainCamera;
            }
            cachedMainCamera = Camera.main;
            return cachedMainCamera;
        }

        private Vector3 ComputeTopCenterPopupWorldPosition()
        {
            return ComputeTopCenterPopupWorldPosition(GetCachedMainCamera());
        }

        private static Vector3 ComputeTopCenterPopupWorldPosition(Camera mainCam)
        {
            if (mainCam != null)
            {
                Vector3 camPos = mainCam.transform.position;
                float ortho = mainCam.orthographic ? mainCam.orthographicSize : 4.95f;
                Vector3 upDir = mainCam.transform.up;
                return new Vector3(camPos.x, camPos.y, 0f) + upDir * (ortho * SpikeSpeedPopupTopCenterViewportOffsetRatio);
            }
            return new Vector3(0f, 3.10f, 0f);
        }

        private static string FormatSpikeHudPopupText(int contactHeightVal, int displaySpeedVal)
        {
            return $"{contactHeightVal}\n{displaySpeedVal}";
        }

        private SpriteRenderer GetOrCreateChildOverlayRenderer(Transform parentRoot, string childName,
            Sprite sprite, int sortingLayerId, int sortingOrder, out Transform childTransform)
        {
            Transform existing = parentRoot.Find(childName);
            GameObject childObj = existing != null ? existing.gameObject : new GameObject(childName);
            childTransform = childObj.transform;
            childTransform.SetParent(parentRoot, false);
            SpriteRenderer sr = childObj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = childObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (feedbackMaterial != null) sr.sharedMaterial = feedbackMaterial;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;
            sr.enabled = false;
            return sr;
        }

        private void CacheTiltableSceneObjects()
        {
            // Unified Camera-View Tilt (zero writes to SimulationEntityReader or non-camera world Transforms):
            // Cache ONLY scene Camera components and the "ArenaBackground" SpriteRenderer for pre-cull frustum clamping.
            Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            SpriteRenderer[] renderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            var list = new System.Collections.Generic.List<Transform>(8);
            var camList = new System.Collections.Generic.List<Camera>(8);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].gameObject.scene.IsValid() && !list.Contains(cameras[i].transform))
                {
                    list.Add(cameras[i].transform);
                    camList.Add(cameras[i]);
                }
            }
            cachedArenaBackgroundRenderer = null;
            attemptedLazyArenaBackgroundLookup = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr != null && sr.gameObject.scene.IsValid() && sr.gameObject.name == "ArenaBackground")
                {
                    cachedArenaBackgroundRenderer = sr;
                    break;
                }
            }
            cachedTiltableTransforms = list.ToArray();
            cachedTiltableCameras = camList.ToArray();
        }

        private bool TryGetArenaBackgroundBounds(out Bounds bgBounds)
        {
            if (cachedArenaBackgroundRenderer == null && !attemptedLazyArenaBackgroundLookup)
            {
                attemptedLazyArenaBackgroundLookup = true;
                SpriteRenderer[] renderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer sr = renderers[i];
                    if (sr != null && sr.gameObject.scene.IsValid() && sr.gameObject.name == "ArenaBackground")
                    {
                        cachedArenaBackgroundRenderer = sr;
                        break;
                    }
                }
            }

            if (cachedArenaBackgroundRenderer != null && cachedArenaBackgroundRenderer.sprite != null)
            {
                bgBounds = cachedArenaBackgroundRenderer.bounds;
                if (bgBounds.size.x > 1.0f && bgBounds.size.y > 1.0f)
                {
                    return true;
                }
            }

            bgBounds = default;
            return false;
        }

        private void ApplyCameraTiltAndClamp(Camera cam, float tiltAngleDeg)
        {
            if (cam == null || cam.cameraType != CameraType.Game) return;

            Camera mainCam = GetCachedMainCamera();
            bool isMainCam = cam == mainCam;
            if (Mathf.Abs(tiltAngleDeg) <= CameraTiltActiveEpsilonDeg)
            {
                cam.transform.localRotation = Quaternion.identity;
                if (isMainCam && didClampMainCamOrthoSize)
                {
                    if (cam.orthographic && Mathf.Abs(cam.orthographicSize - lastAppliedClampedMainCamOrthoSize) < 0.01f)
                    {
                        cam.orthographicSize = savedPreClampMainCamOrthoSize;
                    }
                    didClampMainCamOrthoSize = false;
                }
                return;
            }

            cam.transform.localRotation = Quaternion.Euler(0f, 0f, tiltAngleDeg);

            if (!cam.orthographic || !TryGetArenaBackgroundBounds(out Bounds bgBounds))
            {
                return;
            }

            int bgLayerMask = 1 << cachedArenaBackgroundRenderer.gameObject.layer;
            if ((cam.cullingMask & bgLayerMask) == 0)
            {
                return;
            }

            float aspect = cam.aspect > 0.01f ? cam.aspect : (16f / 9f);
            float rad = Mathf.Abs(tiltAngleDeg) * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(rad);
            float sinA = Mathf.Sin(rad);

            float bgMinX = bgBounds.min.x;
            float bgMaxX = bgBounds.max.x;
            float bgMinY = bgBounds.min.y;
            float bgMaxY = bgBounds.max.y;
            float availHalfW = Mathf.Max(0.5f, (bgMaxX - bgMinX) * 0.5f - BackgroundEdgeSafetyMarginMeters);
            float availHalfH = Mathf.Max(0.5f, (bgMaxY - bgMinY) * 0.5f - BackgroundEdgeSafetyMarginMeters);

            float maxSafeOrthoW = availHalfW / Mathf.Max(0.01f, aspect * cosA + sinA);
            float maxSafeOrthoH = availHalfH / Mathf.Max(0.01f, aspect * sinA + cosA);
            float maxSafeOrthoSize = Mathf.Min(maxSafeOrthoW, maxSafeOrthoH);

            if (isMainCam)
            {
                if (!didClampMainCamOrthoSize || Mathf.Abs(cam.orthographicSize - lastAppliedClampedMainCamOrthoSize) > 0.01f)
                {
                    savedPreClampMainCamOrthoSize = cam.orthographicSize;
                }
                float baseOrtho = didClampMainCamOrthoSize ? savedPreClampMainCamOrthoSize : cam.orthographicSize;
                if (baseOrtho > maxSafeOrthoSize)
                {
                    cam.orthographicSize = maxSafeOrthoSize;
                    lastAppliedClampedMainCamOrthoSize = maxSafeOrthoSize;
                    didClampMainCamOrthoSize = true;
                }
                else if (didClampMainCamOrthoSize)
                {
                    cam.orthographicSize = savedPreClampMainCamOrthoSize;
                    didClampMainCamOrthoSize = false;
                }
            }
            else if (cam.orthographicSize > maxSafeOrthoSize)
            {
                cam.orthographicSize = maxSafeOrthoSize;
            }

            float h = cam.orthographicSize;
            float rotHalfW = h * (aspect * cosA + sinA) + BackgroundEdgeSafetyMarginMeters;
            float rotHalfH = h * (aspect * sinA + cosA) + BackgroundEdgeSafetyMarginMeters;
            float minCamX = bgMinX + rotHalfW;
            float maxCamX = bgMaxX - rotHalfW;
            float minCamY = bgMinY + rotHalfH;
            float maxCamY = bgMaxY - rotHalfH;

            Vector3 pos = cam.transform.position;
            pos.x = minCamX <= maxCamX ? Mathf.Clamp(pos.x, minCamX, maxCamX) : (bgMinX + bgMaxX) * 0.5f;
            pos.y = minCamY <= maxCamY ? Mathf.Clamp(pos.y, minCamY, maxCamY) : (bgMinY + bgMaxY) * 0.5f;
            cam.transform.position = pos;
        }

        private void OnBeginCameraRenderingTilt(ScriptableRenderContext context, Camera cam)
        {
            OnCameraPreCullTilt(cam);
        }

        private void OnCameraPreCullTilt(Camera cam)
        {
            if (cam == null || cam.cameraType != CameraType.Game) return;
            if (Mathf.Abs(CurrentJumpSpikeGroundTiltAngleDeg) > CameraTiltActiveEpsilonDeg)
            {
                ApplyCameraTiltAndClamp(cam, CurrentJumpSpikeGroundTiltAngleDeg);
            }
        }

        private void ApplyWorldObjectsTilt(float tiltAngleDeg)
        {
            float effectiveTiltDeg = Mathf.Abs(tiltAngleDeg) > CameraTiltActiveEpsilonDeg ? tiltAngleDeg : 0f;
            CurrentJumpSpikeGroundTiltAngleDeg = effectiveTiltDeg;
            Camera mainCam = GetCachedMainCamera();
            if (mainCam != null)
            {
                ApplyCameraTiltAndClamp(mainCam, effectiveTiltDeg);
            }
            if (cachedTiltableCameras != null)
            {
                for (int i = 0; i < cachedTiltableCameras.Length; i++)
                {
                    Camera cachedCam = cachedTiltableCameras[i];
                    if (cachedCam != null && cachedCam != mainCam)
                    {
                        ApplyCameraTiltAndClamp(cachedCam, effectiveTiltDeg);
                    }
                }
            }
        }

        private void UpdateOverlayVisuals(float dt)
        {
            float parentScaleX = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            float parentScaleY = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));

            if (midAirBurstTimer > 0f)
            {
                midAirBurstTimer = Mathf.Max(0f, midAirBurstTimer - dt);
                float progress = 1f - (midAirBurstTimer / MidAirBurstDuration);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - progress), 1.35f);

                if (sonicCrescentRenderer != null && sonicCrescentTransform != null)
                {
                    sonicCrescentRenderer.enabled = midAirBurstTimer > 0f;
                    float scale = Mathf.Lerp(CrescentStartScale, CrescentEndScale, progress);
                    Vector3 offset = new Vector3(-spikeDirectionSign * Mathf.Lerp(0.06f, 0.18f, progress), 0.04f, 0f);
                    sonicCrescentTransform.position = spikeOriginWorldPos + offset;
                    sonicCrescentTransform.localRotation = Quaternion.Euler(0f, 0f, spikeDirectionSign >= 0f ? -18f : 162f);
                    sonicCrescentTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    sonicCrescentRenderer.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                }

                if (radialSpeedLinesRenderer != null && radialSpeedLinesTransform != null)
                {
                    radialSpeedLinesRenderer.enabled = midAirBurstTimer > 0f;
                    float scale = Mathf.Lerp(SpeedLinesStartScale, SpeedLinesEndScale, progress);
                    radialSpeedLinesTransform.position = spikeOriginWorldPos;
                    radialSpeedLinesTransform.localRotation = Quaternion.Euler(0f, 0f, spikeDirectionSign >= 0f ? -26f : 206f);
                    radialSpeedLinesTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    radialSpeedLinesRenderer.color = new Color(1.00f, 0.96f, 0.72f, alpha * 0.95f);
                }

                if (xSlashSparkRenderer != null && xSlashSparkTransform != null)
                {
                    xSlashSparkRenderer.enabled = midAirBurstTimer > 0f;
                    float scale = Mathf.Lerp(XSlashStartScale, XSlashEndScale, Mathf.Sqrt(progress));
                    xSlashSparkTransform.position = spikeOriginWorldPos;
                    xSlashSparkTransform.localRotation = Quaternion.Euler(0f, 0f, spikeDirectionSign >= 0f ? -22f : 202f);
                    xSlashSparkTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    xSlashSparkRenderer.color = new Color(1.00f, 0.94f, 0.56f, alpha);
                }
            }
            else
            {
                if (sonicCrescentRenderer != null) sonicCrescentRenderer.enabled = false;
                if (radialSpeedLinesRenderer != null) radialSpeedLinesRenderer.enabled = false;
                if (xSlashSparkRenderer != null) xSlashSparkRenderer.enabled = false;
            }

            if (originPuffTimer > 0f)
            {
                originPuffTimer = Mathf.Max(0f, originPuffTimer - dt);
                float progress = 1f - (originPuffTimer / OriginPuffDuration);
                float alpha = Mathf.Clamp01(1f - progress * progress);
                if (originPuffRingRenderer != null && originPuffRingTransform != null)
                {
                    originPuffRingRenderer.enabled = originPuffTimer > 0f;
                    float scale = Mathf.Lerp(OriginPuffStartScale, OriginPuffEndScale, progress);
                    originPuffRingTransform.position = spikeOriginWorldPos;
                    originPuffRingTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    originPuffRingRenderer.color = new Color(1.00f, 0.98f, 0.88f, alpha * 0.76f);
                }
            }
            else if (originPuffRingRenderer != null)
            {
                originPuffRingRenderer.enabled = false;
            }

            if (spikeBeamTimer > 0f)
            {
                spikeBeamTimer = Mathf.Max(0f, spikeBeamTimer - dt);
                bool beamActive = spikeBeamTimer > 0f;
                float lifeRatio = Mathf.Clamp01(spikeBeamTimer / SpikeBeamMaxDuration);
                float smoothShrinkCurve = lifeRatio * lifeRatio * (3f - 2f * lifeRatio);
                float baseWidth = activeSpikeTier == 1
                    ? BeamWidthLight
                    : (activeSpikeTier == 2 ? BeamWidthMedium : BeamWidthStrong);
                float currentBeamWidth = baseWidth * Mathf.Lerp(0.015f, 1.05f, smoothShrinkCurve);
                float beamAlphaFade = Mathf.Pow(lifeRatio, 1.15f);
                if (spikeLaserBeam != null)
                {
                    spikeLaserBeam.enabled = beamActive;
                    spikeLaserBeam.widthMultiplier = currentBeamWidth;
                    GradientColorKey[] srcBeamCols = activeSpikeTier == 1
                        ? SpikeLightColorKeys
                        : (activeSpikeTier == 2 ? SpikeMediumColorKeys : SpikeStrongColorKeys);
                    GradientAlphaKey[] srcBeamAlphas = activeSpikeTier == 1
                        ? SpikeLightAlphaKeys
                        : (activeSpikeTier == 2 ? SpikeMediumAlphaKeys : SpikeStrongAlphaKeys);
                    ApplySmoothBeamFadeGradient(spikeLaserBeam, srcBeamCols, srcBeamAlphas,
                        runtimeSpikeBeamGradient, cachedBeamColorKeys, cachedBeamAlphaKeys, beamAlphaFade);
                }
                if (spikeLaserBeamShadow != null)
                {
                    spikeLaserBeamShadow.enabled = beamActive;
                    spikeLaserBeamShadow.widthMultiplier = currentBeamWidth * 1.35f;
                    ApplySmoothBeamFadeGradient(spikeLaserBeamShadow, SpikeShadowColorKeys, SpikeShadowAlphaKeys,
                        runtimeSpikeBeamShadowGradient, cachedBeamShadowColorKeys, cachedBeamShadowAlphaKeys, beamAlphaFade);
                }
            }
            else
            {
                if (spikeLaserBeam != null) spikeLaserBeam.enabled = false;
                if (spikeLaserBeamShadow != null) spikeLaserBeamShadow.enabled = false;
            }

            if (groundSonicWaveTimer > 0f || groundCrossRingTimer > 0f || groundExplosionTimer > 0f)
            {
                groundSonicWaveTimer = Mathf.Max(0f, groundSonicWaveTimer - dt);
                groundCrossRingTimer = groundSonicWaveTimer;
                groundExplosionTimer = groundSonicWaveTimer;
                bool anyWaveActive = groundSonicWaveTimer > 0f;
                float elapsed = Mathf.Max(0f, groundSonicWaveDuration - groundSonicWaveTimer);
                float localProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, groundSonicWaveDuration));

                // Render ONLY 1 single Boom Ring (i == 0) matching https://www.youtube.com/watch?v=Qo0kCZF0NWA (3.45m max diameter = 51% half-court)
                for (int i = 0; i < GroundSonicWaveCount; i++)
                {
                    SpriteRenderer waveRenderer = groundSonicWaveRenderers[i];
                    Transform waveTransform = groundSonicWaveTransforms[i];
                    if (waveRenderer == null || waveTransform == null) continue;

                    if (i >= ActiveSingleBoomRingCount || !anyWaveActive || localProgress >= 1.0f)
                    {
                        waveRenderer.enabled = false;
                        continue;
                    }

                    float expandCurve = 1f - Mathf.Pow(1f - localProgress, 2.10f);
                    float radius = Mathf.Lerp(GroundSonicWaveStartRadius, activeGroundSonicMaxRadius, expandCurve);
                    float fadeOut = Mathf.Pow(Mathf.Clamp01(1f - localProgress), 0.95f);
                    float waveAlpha = Mathf.Clamp01(groundSonicWavePeakAlpha * 1.55f * fadeOut);

                    waveRenderer.enabled = waveAlpha > 0.005f;
                    waveTransform.position = LastImpactWorldPosition + new Vector3(0f, 0.02f, 0f);
                    waveTransform.localRotation = Quaternion.identity;
                    waveTransform.localScale = new Vector3(
                        radius / parentScaleX,
                        (radius * GroundEllipseAspectY) / parentScaleY,
                        1f);
                    waveRenderer.color = new Color(1.00f, 1.00f, 1.00f, waveAlpha);
                }

                // Soft circular white floor glow pad (P04_GroundGoldenCrossRing) & V-shaped golden-yellow rebound flash (P04_GroundExplosionBurst)
                float normalizedImpactElapsed = localProgress;
                float centerFade = Mathf.Pow(Mathf.Clamp01(1f - normalizedImpactElapsed), 1.25f);
                float floorGlowScale = Mathf.Lerp(1.15f, activeGroundSonicMaxRadius * 0.45f, normalizedImpactElapsed);
                if (groundCrossRingRenderer != null && groundCrossRingTransform != null)
                {
                    groundCrossRingRenderer.enabled = anyWaveActive;
                    groundCrossRingTransform.position = LastImpactWorldPosition + new Vector3(0f, 0.015f, 0f);
                    groundCrossRingTransform.localRotation = Quaternion.identity;
                    groundCrossRingTransform.localScale = new Vector3(
                        floorGlowScale / parentScaleX,
                        (floorGlowScale * GroundEllipseAspectY) / parentScaleY,
                        1f);
                    groundCrossRingRenderer.color = new Color(1.00f, 1.00f, 1.00f, centerFade * 0.42f);
                }
                if (groundExplosionBurstRenderer != null && groundExplosionBurstTransform != null)
                {
                    float vStreakScale = Mathf.Lerp(1.50f, 2.55f, Mathf.Sqrt(normalizedImpactElapsed));
                    groundExplosionBurstRenderer.enabled = anyWaveActive;
                    groundExplosionBurstTransform.position = LastImpactWorldPosition + new Vector3(0f, 0.22f, 0f);
                    groundExplosionBurstTransform.localRotation = Quaternion.identity;
                    groundExplosionBurstTransform.localScale = new Vector3(
                        (vStreakScale * spikeDirectionSign) / parentScaleX,
                        (vStreakScale * 0.72f) / parentScaleY,
                        1f);
                    groundExplosionBurstRenderer.color = new Color(1.00f, 0.95f, 0.68f, centerFade * 0.72f);
                }
            }
            else
            {
                if (groundCrossRingRenderer != null) groundCrossRingRenderer.enabled = false;
                if (groundExplosionBurstRenderer != null) groundExplosionBurstRenderer.enabled = false;
                for (int i = 0; i < GroundSonicWaveCount; i++)
                {
                    if (groundSonicWaveRenderers[i] != null)
                        groundSonicWaveRenderers[i].enabled = false;
                }
            }

            // Single Boom Jump Ring on the floor under a jumping character (matching Qo0kCZF0NWA Boom Jump)
            if (boomJumpRingTimer > 0f)
            {
                boomJumpRingTimer = Mathf.Max(0f, boomJumpRingTimer - dt);
                float progress = 1f - (boomJumpRingTimer / BoomJumpRingDuration);
                float expandCurve = 1f - Mathf.Pow(1f - progress, 2.15f);
                float radius = Mathf.Lerp(GroundSonicWaveStartRadius, SingleBoomRingVideoTargetMaxRadius, expandCurve);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - progress), 1.05f) * 0.95f;
                if (boomJumpRingRenderer != null && boomJumpRingTransform != null)
                {
                    boomJumpRingRenderer.enabled = boomJumpRingTimer > 0f && alpha > 0.005f;
                    boomJumpRingTransform.position = boomJumpWorldPos;
                    boomJumpRingTransform.localRotation = Quaternion.identity;
                    boomJumpRingTransform.localScale = new Vector3(
                        radius / parentScaleX,
                        (radius * GroundEllipseAspectY) / parentScaleY,
                        1f);
                    boomJumpRingRenderer.color = new Color(1.00f, 1.00f, 1.00f, alpha);
                }
            }
            else if (boomJumpRingRenderer != null)
            {
                boomJumpRingRenderer.enabled = false;
            }

            if (jumpSpikeGroundTiltTimer > 0f)
            {
                jumpSpikeGroundTiltTimer = Mathf.Max(0f, jumpSpikeGroundTiltTimer - dt);
                float totalTiltDur = Mathf.Max(0.01f, jumpSpikeGroundTiltDuration);
                float tiltElapsedFraction = 1f - Mathf.Clamp01(jumpSpikeGroundTiltTimer / totalTiltDur);
                // Hold the full screen rotation for the initial plateau (25% of 0.90s duration) before smoothly damping back to 0 deg
                float decayRatio = tiltElapsedFraction <= GroundTiltHoldPlateauFraction
                    ? 1.0f
                    : Mathf.Clamp01(1f - ((tiltElapsedFraction - GroundTiltHoldPlateauFraction) /
                                          Mathf.Max(0.01f, 1f - GroundTiltHoldPlateauFraction)));
                float dampedTilt = LastJumpSpikeGroundTiltAngleDeg * (decayRatio * decayRatio);
                ApplyWorldObjectsTilt(jumpSpikeGroundTiltTimer > 0f && Mathf.Abs(dampedTilt) > CameraTiltActiveEpsilonDeg ? dampedTilt : 0f);
            }
            else if (CurrentJumpSpikeGroundTiltAngleDeg != 0f || didClampMainCamOrthoSize)
            {
                CurrentJumpSpikeGroundTiltAngleDeg = 0f;
                ApplyWorldObjectsTilt(0f);
            }

            if (spikeSpeedPopupTimer > 0f || simSpeedPopupTimer > 0f)
            {
                float popupDt = dt > 0f ? dt : Time.deltaTime;
                spikeSpeedPopupTimer = Mathf.Max(0f, spikeSpeedPopupTimer - popupDt);
                simSpeedPopupTimer = spikeSpeedPopupTimer;
                bool popupActive = spikeSpeedPopupTimer > 0f;
                // OnGUI renders the visible 2-column HUD; keep 8 outline MeshRenderers disabled and main TextMesh at
                // localScale = Vector3.zero (alpha = 0) so zero glyphs rasterize while preserving P04 active-VFX checks.
                if (spikeSpeedPopupRenderer != null && spikeSpeedPopupRenderer.enabled != popupActive)
                {
                    spikeSpeedPopupRenderer.enabled = popupActive;
                }
            }
            else if (spikeSpeedPopupRenderer != null && spikeSpeedPopupRenderer.enabled)
            {
                simSpeedPopupTimer = 0f;
                SetSpikePopupEnabled(false);
            }

            if (pointScoreRingTimer > 0f)
            {
                pointScoreRingTimer = Mathf.Max(0f, pointScoreRingTimer - dt);
                float progress = 1f - (pointScoreRingTimer / PointScoreRingDuration);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - progress), 1.15f);
                if (pointScoreRingRenderer != null && pointScoreRingTransform != null)
                {
                    pointScoreRingRenderer.enabled = pointScoreRingTimer > 0f;
                    float scale = Mathf.Lerp(PointScoreRingStartScale, PointScoreRingEndScale, Mathf.Sqrt(progress));
                    pointScoreRingTransform.position = pointScoreWorldPos + new Vector3(0f, 0.06f, 0f);
                    pointScoreRingTransform.localScale = new Vector3(scale / parentScaleX, (scale * 0.76f) / parentScaleY, 1f);
                    pointScoreRingRenderer.color = new Color(1f, 0.94f, 0.62f, alpha);
                }
            }
            else if (pointScoreRingRenderer != null)
            {
                pointScoreRingRenderer.enabled = false;
            }
        }

        private void DisableOverlayVisuals()
        {
            activeSpikeTier = 0;
            midAirBurstTimer = 0f;
            originPuffTimer = 0f;
            spikeBeamTimer = 0f;
            groundCrossRingTimer = 0f;
            groundExplosionTimer = 0f;
            groundSonicWaveTimer = 0f;
            boomJumpRingTimer = 0f;
            jumpSpikeGroundTiltTimer = 0f;
            spikeSpeedPopupTimer = 0f;
            simSpeedPopupTimer = 0f;
            if (CurrentJumpSpikeGroundTiltAngleDeg != 0f || didClampMainCamOrthoSize)
            {
                CurrentJumpSpikeGroundTiltAngleDeg = 0f;
                ApplyWorldObjectsTilt(0f);
            }
            if (sonicCrescentRenderer != null) sonicCrescentRenderer.enabled = false;
            if (radialSpeedLinesRenderer != null) radialSpeedLinesRenderer.enabled = false;
            if (xSlashSparkRenderer != null) xSlashSparkRenderer.enabled = false;
            if (originPuffRingRenderer != null) originPuffRingRenderer.enabled = false;
            if (spikeLaserBeam != null) spikeLaserBeam.enabled = false;
            if (spikeLaserBeamShadow != null) spikeLaserBeamShadow.enabled = false;
            if (groundCrossRingRenderer != null) groundCrossRingRenderer.enabled = false;
            if (groundExplosionBurstRenderer != null) groundExplosionBurstRenderer.enabled = false;
            if (boomJumpRingRenderer != null) boomJumpRingRenderer.enabled = false;
            for (int i = 0; i < GroundSonicWaveCount; i++)
            {
                if (groundSonicWaveRenderers[i] != null)
                    groundSonicWaveRenderers[i].enabled = false;
            }
            SetSpikePopupEnabled(false);
            HideAttackServeTrajectoryPreviewDots();
            DisableAllStrikeExplosionsAndFlightRings();
            ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
        }

        private void EnsureAttackServeTrajectoryRoot(int sortingLayerId, int baseOrder)
        {
            if (attackServeTrajectoryRootTransform == null)
            {
                Transform rootParent = transform.parent;
                Transform existingRoot = rootParent != null
                    ? rootParent.Find("P04_AttackServeTrajectoryRoot")
                    : null;
                if (existingRoot == null)
                {
                    GameObject foundObj = GameObject.Find("P04_AttackServeTrajectoryRoot");
                    if (foundObj != null && foundObj.scene == gameObject.scene)
                        existingRoot = foundObj.transform;
                }

                attackServeTrajectoryRootObject = existingRoot != null
                    ? existingRoot.gameObject
                    : new GameObject("P04_AttackServeTrajectoryRoot");
                attackServeTrajectoryRootTransform = attackServeTrajectoryRootObject.transform;
                if (rootParent != null)
                {
                    attackServeTrajectoryRootTransform.SetParent(rootParent, false);
                }
            }

            attackServeTrajectoryRootObject.SetActive(true);
            attackServeTrajectoryRootTransform.localPosition = Vector3.zero;
            attackServeTrajectoryRootTransform.localRotation = Quaternion.identity;
            attackServeTrajectoryRootTransform.localScale = Vector3.one;

            SpriteRenderer ballSprite = GetComponent<SpriteRenderer>();
            int dotSortingLayerId = ballSprite != null ? ballSprite.sortingLayerID : sortingLayerId;
            int dotSortingOrder = Mathf.Max(
                ballSprite != null ? ballSprite.sortingOrder + 12 : AttackServeDotSortingOrder,
                baseOrder + 12,
                AttackServeDotSortingOrder);

            Sprite dotSprite = GetOrCreateAttackServeDotSprite(attackServeDotOutlineRatio);
            for (int i = 0; i < AttackServeDotPoolSize; i++)
            {
                attackServeDotRenderers[i] = GetOrCreateChildOverlayRenderer(
                    attackServeTrajectoryRootTransform,
                    "P04_AttackServeDot_" + i,
                    dotSprite,
                    dotSortingLayerId,
                    dotSortingOrder,
                    out attackServeDotTransforms[i]);
            }
            areAttackServeDotsVisible = false;
        }

        private void UpdateAttackServeTrajectoryPreviewState(SimulationDataTable table, SimulationEntityRecord ballEntity)
        {
            if (table == null || !table.IsInitialized)
            {
                HideAttackServeTrajectoryPreviewDots();
                return;
            }

            bool hasPlayer = table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord playerEntity);
            int playerIntent = hasPlayer ? playerEntity.finalIntent : 0;
            float trajA = ballEntity.trajA;
            float trajB = ballEntity.trajB;
            float trajC = ballEntity.trajC;
            float landingX = ballEntity.landingX;
            int stateFrame = ballEntity.stateFrame;

            bool hasActivePrepareTrajectory = stateFrame == 0 &&
                                              playerIntent == PrepareAttackServeIntentId &&
                                              trajA < -0.00001f;

            bool stateOrIntentChanged = stateFrame != lastLoggedAttackServeStateFrame ||
                                        playerIntent != lastLoggedAttackServeIntent;
            bool parabolaChanged = Mathf.Abs(trajA - lastLoggedAttackServeTrajA) > 0.000001f ||
                                   Mathf.Abs(trajC - lastLoggedAttackServeTrajC) > 0.01f;

            if (!hasActivePrepareTrajectory)
            {
                lastLoggedAttackServeStateFrame = stateFrame;
                lastLoggedAttackServeIntent = playerIntent;
                lastLoggedAttackServeTrajA = trajA;
                lastLoggedAttackServeTrajC = trajC;
                lastLoggedAttackServeDotCount = 0;
                // Debug.Log($"[ATTACK_SERVE_TRAJ] IDLE_RESET tick={table.CurrentTick} stateFrame={stateFrame} playerIntent={playerIntent} isBumpHeld={isBumpHeld} a={trajA:F6} b={trajB:F2} c={trajC:F2} landingX={landingX:F2} ballPos=({ballEntity.posX:F2},{ballEntity.posY:F2})");
                HideAttackServeTrajectoryPreviewDots();
                return;
            }

            // In C++, CalculateB(a, c, x0, y0, direction, -1) uses raw (ballPos->position.x, ballPos->position.y).
            float startSimX = ballEntity.posX;
            float startSimY = ballEntity.posY;
            float floorSimY = CourtGeometry.FloorY > 0.001f ? CourtGeometry.FloorY : SimFloorReferencePx;
            float computedEndSimX = -trajB + Mathf.Sqrt(Mathf.Max(0f, (floorSimY - trajC) / trajA));
            float endSimX = landingX > startSimX + 1.0f ? landingX : computedEndSimX;
            if (endSimX <= startSimX + 1.0f)
            {
                // Debug.Log($"[ATTACK_SERVE_TRAJ] INVALID_SPAN tick={table.CurrentTick} startSimX={startSimX:F2} endSimX={endSimX:F2} computedEndSimX={computedEndSimX:F2} a={trajA:F6} b={trajB:F2} c={trajC:F2} landingX={landingX:F2}");
                HideAttackServeTrajectoryPreviewDots();
                return;
            }

            isAttackServePreviewActive = true;
            cachedAttackServeStartSimX = startSimX;
            cachedAttackServeStartSimY = startSimY;
            cachedAttackServeEndSimX = endSimX;
            cachedAttackServeBallHalfSizeX = ballEntity.sizeX * 0.5f;
            cachedAttackServeBallHalfSizeY = ballEntity.sizeY * 0.5f;
            cachedAttackServeTrajA = trajA;
            cachedAttackServeTrajB = trajB;
            cachedAttackServeTrajC = trajC;
            lastPreviewBallTraj = new Vector4(trajA, trajB, trajC, endSimX);

            float realityScale = Mathf.Max(MinRealityScaleGuard, SpikeNativeBridge.GetMultiplierReality());
            float ballTrajectoryScale = ComputeBallTrajectoryScale(realityScale);
            float unscaledMaxA = Mathf.Abs(attackServeMaxA) >= AttackServeRawANormalizationThreshold
                ? AttackServeRawANormalizationScale * Mathf.Abs(attackServeMaxA)
                : attackServeMaxA;
            float resolvedMaxA = unscaledMaxA * ballTrajectoryScale;
            float resolvedMaxC = floorSimY + (attackServeMaxC - floorSimY) * ballTrajectoryScale;
            bool atMaxC = Mathf.Abs(trajC - resolvedMaxC) <= AttackServeMaxApexToleranceC * ballTrajectoryScale;
            bool atMaxA = Mathf.Abs(trajA - resolvedMaxA) <= AttackServeMaxApexToleranceA * ballTrajectoryScale;
            isAttackServeAtMaxApex = atMaxC && atMaxA;
            if (!isAttackServeAtMaxApex)
            {
                attackServeDotFlowPhase = 0f;
            }

            if (stateOrIntentChanged || parabolaChanged || !areAttackServeDotsVisible)
            {
                RenderAttackServeTrajectoryPreviewDots();
                attackServeDotsRenderedThisFrame = true;
            }

            if (stateOrIntentChanged || parabolaChanged || activeAttackServeDotCount != lastLoggedAttackServeDotCount || (isAttackServeAtMaxApex && (table.CurrentTick % 15 == 0)))
            {
                lastLoggedAttackServeStateFrame = stateFrame;
                lastLoggedAttackServeIntent = playerIntent;
                lastLoggedAttackServeTrajA = trajA;
                lastLoggedAttackServeTrajC = trajC;
                lastLoggedAttackServeDotCount = activeAttackServeDotCount;
                Vector3 firstDotWorld = (activeAttackServeDotCount > 0 && attackServeDotTransforms[0] != null)
                    ? attackServeDotTransforms[0].position
                    : Vector3.zero;
                int lastIdx = Mathf.Max(0, activeAttackServeDotCount - 1);
                Vector3 lastDotWorld = (activeAttackServeDotCount > 0 && attackServeDotTransforms[lastIdx] != null)
                    ? attackServeDotTransforms[lastIdx].position
                    : Vector3.zero;
                // Debug.Log($"[ATTACK_SERVE_TRAJ] ACTIVE tick={table.CurrentTick} stateFrame={stateFrame} playerIntent={playerIntent} isBumpHeld={isBumpHeld} a={trajA:F6} b={trajB:F2} c={trajC:F2} landingX={landingX:F2} endSimX={endSimX:F2} ballPos=({ballEntity.posX:F2},{ballEntity.posY:F2}) activeDots={activeAttackServeDotCount} atMaxApex={isAttackServeAtMaxApex} firstWorld=({firstDotWorld.x:F2},{firstDotWorld.y:F2}) lastWorld=({lastDotWorld.x:F2},{lastDotWorld.y:F2})");
            }
        }

        private void RenderAttackServeTrajectoryPreviewDots()
        {
            if (!isAttackServePreviewActive)
            {
                HideAttackServeTrajectoryPreviewDots();
                return;
            }

            float startX = cachedAttackServeStartSimX;
            float endX = cachedAttackServeEndSimX;
            float spanSimX = endX - startX;
            if (spanSimX <= 1.0f || cachedAttackServeTrajA >= -0.00001f)
            {
                HideAttackServeTrajectoryPreviewDots();
                return;
            }

            if (attackServeTrajectoryRootTransform == null || attackServeDotRenderers[0] == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureAttackServeTrajectoryRoot(sortingLayerId, baseOrder);
            }
            if (attackServeTrajectoryRootObject != null && !attackServeTrajectoryRootObject.activeSelf)
            {
                attackServeTrajectoryRootObject.SetActive(true);
            }

            Sprite dotSprite = GetOrCreateAttackServeDotSprite(attackServeDotOutlineRatio);
            float spacing = Mathf.Max(4.0f, attackServeDotSpacingSimPx);
            float dotWorldDiameter = CourtGeometry.ToWorldLength(Mathf.Max(2.0f, attackServeDotSizeSimPx));
            float rootLossyX = attackServeTrajectoryRootTransform != null
                ? Mathf.Max(0.001f, Mathf.Abs(attackServeTrajectoryRootTransform.lossyScale.x))
                : 1f;
            float rootLossyY = attackServeTrajectoryRootTransform != null
                ? Mathf.Max(0.001f, Mathf.Abs(attackServeTrajectoryRootTransform.lossyScale.y))
                : 1f;
            Vector3 dotLocalScale = new Vector3(
                dotWorldDiameter / rootLossyX,
                dotWorldDiameter / rootLossyY,
                1f);
            float floorSimY = CourtGeometry.FloorY > 0.001f ? CourtGeometry.FloorY : SimFloorReferencePx;
            float flowOffset = isAttackServeAtMaxApex ? attackServeDotFlowPhase : 0f;
            float halfBallW = cachedAttackServeBallHalfSizeX;
            float halfBallH = cachedAttackServeBallHalfSizeY;

            arcSampleSimX[0] = startX;
            float dx0 = startX + cachedAttackServeTrajB;
            arcSampleSimY[0] = cachedAttackServeTrajA * (dx0 * dx0) + cachedAttackServeTrajC;
            arcSampleCumulativeLen[0] = 0f;
            for (int s = 1; s <= ArcSampleResolution; s++)
            {
                float sx = Mathf.Lerp(startX, endX, (float)s / ArcSampleResolution);
                float dx = sx + cachedAttackServeTrajB;
                float sy = cachedAttackServeTrajA * (dx * dx) + cachedAttackServeTrajC;
                float segDx = sx - arcSampleSimX[s - 1];
                float segDy = sy - arcSampleSimY[s - 1];
                arcSampleSimX[s] = sx;
                arcSampleSimY[s] = sy;
                arcSampleCumulativeLen[s] = arcSampleCumulativeLen[s - 1] + Mathf.Sqrt(segDx * segDx + segDy * segDy);
            }

            float totalArcLen = arcSampleCumulativeLen[ArcSampleResolution];
            int computedDots = Mathf.Clamp(Mathf.FloorToInt(totalArcLen / spacing) + 1, 2, AttackServeDotPoolSize);

            int visibleCount = 0;
            int segIdx = 0;
            for (int i = 0; i < computedDots; i++)
            {
                SpriteRenderer dotRenderer = attackServeDotRenderers[i];
                Transform dotTransform = attackServeDotTransforms[i];
                if (dotRenderer == null || dotTransform == null) continue;

                float targetArc = (i + flowOffset) * spacing;
                if (targetArc > totalArcLen)
                {
                    dotRenderer.enabled = false;
                    continue;
                }

                while (segIdx < ArcSampleResolution - 1 && arcSampleCumulativeLen[segIdx + 1] < targetArc)
                {
                    segIdx++;
                }

                float segLen = Mathf.Max(0.0001f, arcSampleCumulativeLen[segIdx + 1] - arcSampleCumulativeLen[segIdx]);
                float lerpT = Mathf.Clamp01((targetArc - arcSampleCumulativeLen[segIdx]) / segLen);
                float simX = Mathf.Lerp(arcSampleSimX[segIdx], arcSampleSimX[segIdx + 1], lerpT);
                float simY = Mathf.Lerp(arcSampleSimY[segIdx], arcSampleSimY[segIdx + 1], lerpT);

                if (simY < floorSimY - 2.0f)
                {
                    dotRenderer.enabled = false;
                    continue;
                }

                if (!dotRenderer.gameObject.activeSelf)
                    dotRenderer.gameObject.SetActive(true);
                dotRenderer.sprite = dotSprite;
                dotRenderer.color = Color.white;
                dotRenderer.enabled = true;
                dotTransform.position = new Vector3(
                    CourtGeometry.ToWorldX(simX + halfBallW),
                    CourtGeometry.ToWorldY(Mathf.Max(floorSimY, simY) + halfBallH),
                    AttackServeDotWorldZ);
                dotTransform.localRotation = Quaternion.identity;
                dotTransform.localScale = dotLocalScale;
                visibleCount++;
            }

            for (int i = computedDots; i < AttackServeDotPoolSize; i++)
            {
                SpriteRenderer dotRenderer = attackServeDotRenderers[i];
                if (dotRenderer != null && dotRenderer.enabled)
                    dotRenderer.enabled = false;
            }

            activeAttackServeDotCount = visibleCount;
            areAttackServeDotsVisible = visibleCount > 0;
        }

        private void HideAttackServeTrajectoryPreviewDots()
        {
            isAttackServePreviewActive = false;
            isAttackServeAtMaxApex = false;
            attackServeDotFlowPhase = 0f;
            activeAttackServeDotCount = 0;
            if (!areAttackServeDotsVisible) return;
            areAttackServeDotsVisible = false;
            for (int i = 0; i < AttackServeDotPoolSize; i++)
            {
                if (attackServeDotRenderers[i] != null && attackServeDotRenderers[i].enabled)
                {
                    attackServeDotRenderers[i].enabled = false;
                }
            }
        }

        public static Sprite GetOrCreateAttackServeDotSprite(float outlineRatio = DefaultAttackServeDotOutlineRatio)
        {
            float clampedOutline = Mathf.Clamp(outlineRatio, 0.05f, 0.60f);
            if (cachedAttackServeDotSprite != null &&
                Mathf.Abs(cachedAttackServeDotSpriteOutlineRatio - clampedOutline) < 0.001f)
            {
                return cachedAttackServeDotSprite;
            }

            cachedAttackServeDotSpriteOutlineRatio = clampedOutline;
            const int N = AttackServeDotTextureSize;
            if (cachedAttackServeDotTexture == null)
            {
                cachedAttackServeDotTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
                {
                    name = "P04_AttackServeDotTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            float outerRadius = 0.94f;
            float innerWhiteRadius = outerRadius * (1.0f - clampedOutline);
            float aaFeather = 0.035f;

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > outerRadius + aaFeather)
                    {
                        cachedAttackServeDotTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(1.0f - (r - outerRadius) / aaFeather);
                    float whiteFactor = Mathf.Clamp01(1.0f - (r - innerWhiteRadius) / aaFeather);
                    Color c = Color.Lerp(Color.black, Color.white, whiteFactor);
                    c.a = outerAlpha;
                    cachedAttackServeDotTexture.SetPixel(x, y, c);
                }
            }

            cachedAttackServeDotTexture.Apply();
            if (cachedAttackServeDotSprite == null)
            {
                cachedAttackServeDotSprite = Sprite.Create(cachedAttackServeDotTexture,
                    new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
                cachedAttackServeDotSprite.name = "P04_AttackServeDotSprite";
                cachedAttackServeDotSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            return cachedAttackServeDotSprite;
        }

        private static void ComputeSimSpeedPopupAnimation(float elapsed, out float scale, out float yRiseOffsetPx, out float alpha)
        {
            if (elapsed <= SimSpeedPopupPhase1Duration)
            {
                // Phase 1 (0.0s -> 0.10s): 0% -> 80% scale + Rise Up ("troi len")
                float t1 = Mathf.Clamp01(elapsed / SimSpeedPopupPhase1Duration);
                float eased1 = 1f - (1f - t1) * (1f - t1) * (1f - t1);
                scale = Mathf.Lerp(0.0f, 0.80f, eased1);
                yRiseOffsetPx = Mathf.Lerp(SimSpeedPopupRiseStartOffsetPx, SimSpeedPopupRiseMidOffsetPx, eased1);
                alpha = Mathf.Clamp01(t1 * 1.25f);
            }
            else if (elapsed <= SimSpeedPopupPhase2End)
            {
                // Phase 2 (0.10s -> 0.30s): 80% -> 100% scale + Finish Rise Up
                float t2 = Mathf.Clamp01((elapsed - SimSpeedPopupPhase1Duration) / SimSpeedPopupPhase2Duration);
                float eased2 = 1f - (1f - t2) * (1f - t2);
                scale = Mathf.Lerp(0.80f, 1.00f, eased2);
                yRiseOffsetPx = Mathf.Lerp(SimSpeedPopupRiseMidOffsetPx, 0.0f, eased2);
                alpha = 1.0f;
            }
            else if (elapsed <= SimSpeedPopupHoldEnd)
            {
                // Phase 3 (0.30s -> 2.00s, 1.70s hold): "ton tai khoang 1.5s or hoac 2s"
                scale = 1.00f;
                yRiseOffsetPx = 0.0f;
                alpha = 1.0f;
            }
            else
            {
                // Phase 4 (2.00s -> 2.35s, 0.35s fade-out): "thi fade mat"
                float tFade = Mathf.Clamp01((elapsed - SimSpeedPopupHoldEnd) / SimSpeedPopupFadeDuration);
                scale = 1.00f;
                yRiseOffsetPx = Mathf.Lerp(0.0f, SimSpeedPopupFadeRiseOffsetPx, tFade);
                alpha = 1.0f - tFade;
            }
        }

        private static Texture2D GetOrCreateSimSpeedPillTexture()
        {
            if (cachedSimSpeedPillTexture != null) return cachedSimSpeedPillTexture;

            const int W = SimSpeedPopupPillTexWidth;
            const int H = SimSpeedPopupPillTexHeight;
            cachedSimSpeedPillTexture = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = "P04_SimSpeedPillTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Rounded capsule matching Image 1: dark warm charcoal rgba(35, 28, 22, 0.72) with soft AA edges
            Color pillFill = new Color(35f / 255f, 28f / 255f, 22f / 255f, 0.72f);
            float radius = (H - 2f) * 0.5f;
            float leftCx = radius + 1f;
            float rightCx = W - 1f - radius;
            float cy = (H - 1f) * 0.5f;

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float clampedCx = Mathf.Clamp(x, leftCx, rightCx);
                    float dx = x - clampedCx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float edgeAlpha = Mathf.Clamp01(radius + 0.75f - dist);
                    Color c = pillFill;
                    c.a = pillFill.a * edgeAlpha;
                    cachedSimSpeedPillTexture.SetPixel(x, y, c);
                }
            }

            cachedSimSpeedPillTexture.Apply();
            return cachedSimSpeedPillTexture;
        }

        private static void EnsureSimSpeedPopupGuiStyles()
        {
            if (cachedSimSpeedValueStyle == null)
            {
                cachedSimSpeedValueStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.LowerCenter,
                    fontStyle = FontStyle.Bold,
                    richText = true,
                    wordWrap = false,
                    clipping = TextClipping.Overflow
                };
                cachedSimSpeedValueStyle.normal.textColor = Color.white;
            }

            if (cachedSimSpeedOutlineStyle == null)
            {
                cachedSimSpeedOutlineStyle = new GUIStyle(cachedSimSpeedValueStyle)
                {
                    alignment = TextAnchor.LowerCenter,
                    fontStyle = FontStyle.Bold,
                    richText = true,
                    wordWrap = false,
                    clipping = TextClipping.Overflow
                };
                cachedSimSpeedOutlineStyle.normal.textColor = Color.black;
            }

            if (cachedSimSpeedPillTextStyle == null)
            {
                cachedSimSpeedPillTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    richText = false,
                    wordWrap = false,
                    clipping = TextClipping.Overflow
                };
                cachedSimSpeedPillTextStyle.normal.textColor = new Color(0.95f, 0.94f, 0.92f, 1f);
            }
        }

        private static void DrawOutlinedRichGuiText(Rect rect, string richText, int fontSize, float outlinePx, float alpha)
        {
            cachedSimSpeedValueStyle.fontSize = fontSize;
            cachedSimSpeedOutlineStyle.fontSize = fontSize;

            Color prevGuiCol = GUI.color;
            Color outlineCol = new Color(0f, 0f, 0f, alpha * 0.96f);
            cachedSimSpeedOutlineStyle.normal.textColor = outlineCol;
            GUI.color = outlineCol;
            for (int i = 0; i < SimSpeedGuiOutlineOffsets.Length; i++)
            {
                Vector2 off = SimSpeedGuiOutlineOffsets[i] * outlinePx;
                Rect offRect = new Rect(rect.x + off.x, rect.y + off.y, rect.width, rect.height);
                GUI.Label(offRect, richText, cachedSimSpeedOutlineStyle);
            }

            Color mainCol = new Color(1f, 1f, 1f, alpha);
            cachedSimSpeedValueStyle.normal.textColor = mainCol;
            GUI.color = mainCol;
            GUI.Label(rect, richText, cachedSimSpeedValueStyle);
            GUI.color = prevGuiCol;
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || !showSimSpeedPopup || simSpeedPopupTimer <= 0f)
                return;

            float elapsed = Mathf.Max(0f, SimSpeedPopupDurationSeconds - simSpeedPopupTimer);
            ComputeSimSpeedPopupAnimation(elapsed, out float scale, out float yRiseOffsetPx, out float alpha);
            if (scale <= 0.01f || alpha <= 0.01f)
                return;

            EnsureSimSpeedPopupGuiStyles();
            Texture2D pillTex = GetOrCreateSimSpeedPillTexture();

            float screenW = Mathf.Max(1f, Screen.width);
            float screenH = Mathf.Max(1f, Screen.height);
            float uiScale = Mathf.Clamp(screenH / 720f, 0.65f, 2.25f);

            // Anchor at the current top-center position right below the VS scoreboard badge
            Vector2 baseCenter = new Vector2(screenW * 0.5f, screenH * 0.21f);
            Camera mainCam = GetCachedMainCamera();
            if (mainCam != null)
            {
                Vector3 worldAnchor = ComputeTopCenterPopupWorldPosition(mainCam);
                Vector3 screenPt = mainCam.WorldToScreenPoint(worldAnchor);
                if (screenPt.z > 0f)
                {
                    baseCenter = new Vector2(
                        Mathf.Clamp(screenPt.x, screenW * 0.25f, screenW * 0.75f),
                        Mathf.Clamp(screenH - screenPt.y, screenH * 0.13f, screenH * 0.30f));
                }
            }

            Vector2 popupCenter = new Vector2(baseCenter.x, baseCenter.y + yRiseOffsetPx * uiScale);
            Matrix4x4 prevMatrix = GUI.matrix;
            Color prevColor = GUI.color;

            GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), popupCenter);

            int valueFontSize = Mathf.Max(16, Mathf.RoundToInt(34f * uiScale));
            int pillFontSize = Mathf.Max(10, Mathf.RoundToInt(14f * uiScale));
            float outlinePx = Mathf.Max(1.4f, 2.15f * uiScale);

            float colWidth = 178f * uiScale;
            float colGap = 18f * uiScale;
            float valueHeight = 42f * uiScale;
            float pillHeight = 25f * uiScale;
            float verticalGap = 4f * uiScale;
            float totalHeight = valueHeight + verticalGap + pillHeight;

            float leftColCenterX = popupCenter.x - (colWidth * 0.5f + colGap * 0.5f);
            float rightColCenterX = popupCenter.x + (colWidth * 0.5f + colGap * 0.5f);
            float topY = popupCenter.y - totalHeight * 0.5f;
            float pillTopY = topY + valueHeight + verticalGap;

            // Left Column: Speed (e.g. "103.96 km/h" + "Tốc Độ" rounded pill)
            Rect leftValueRect = new Rect(leftColCenterX - colWidth * 0.5f, topY, colWidth, valueHeight);
            DrawOutlinedRichGuiText(leftValueRect, cachedSimSpeedRichText, valueFontSize, outlinePx, alpha);

            float leftPillWidth = 96f * uiScale;
            Rect leftPillRect = new Rect(leftColCenterX - leftPillWidth * 0.5f, pillTopY, leftPillWidth, pillHeight);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(leftPillRect, pillTex, ScaleMode.StretchToFill, true);
            cachedSimSpeedPillTextStyle.fontSize = pillFontSize;
            cachedSimSpeedPillTextStyle.normal.textColor = new Color(0.95f, 0.94f, 0.92f, alpha);
            GUI.Label(leftPillRect, SimSpeedPopupLeftPillText, cachedSimSpeedPillTextStyle);

            // Right Column: Contact Height (e.g. "3.74 m" + "Điểm chạm bóng" rounded pill)
            Rect rightValueRect = new Rect(rightColCenterX - colWidth * 0.5f, topY, colWidth, valueHeight);
            DrawOutlinedRichGuiText(rightValueRect, cachedSimHeightRichText, valueFontSize, outlinePx, alpha);

            float rightPillWidth = 142f * uiScale;
            Rect rightPillRect = new Rect(rightColCenterX - rightPillWidth * 0.5f, pillTopY, rightPillWidth, pillHeight);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rightPillRect, pillTex, ScaleMode.StretchToFill, true);
            GUI.Label(rightPillRect, SimSpeedPopupRightPillText, cachedSimSpeedPillTextStyle);

            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }

        private void SetSpikePopupText(string content, bool visible)
        {
            if (spikeSpeedPopupText != null)
                spikeSpeedPopupText.text = content;
            for (int i = 0; i < SpikeSpeedPopupOutlineCount; i++)
            {
                if (spikeSpeedPopupOutlineTexts[i] != null)
                    spikeSpeedPopupOutlineTexts[i].text = content;
            }
            SetSpikePopupEnabled(visible);
        }

        private void SetSpikePopupEnabled(bool visible)
        {
            if (spikeSpeedPopupRenderer != null)
                spikeSpeedPopupRenderer.enabled = visible;
            for (int i = 0; i < SpikeSpeedPopupOutlineCount; i++)
            {
                if (spikeSpeedPopupOutlineRenderers[i] != null && spikeSpeedPopupOutlineRenderers[i].enabled)
                    spikeSpeedPopupOutlineRenderers[i].enabled = false;
            }
        }

        public static Sprite GetOrCreateGroundSonicWaveSprite()
        {
            if (cachedGroundSonicWaveSprite != null) return cachedGroundSonicWaveSprite;
            const int N = ProceduralVfxTextureSize;
            cachedGroundSonicWaveTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_GroundSonicWaveTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Single crisp hollow white Boom Ring matching https://www.youtube.com/watch?v=Qo0kCZF0NWA (ref2_boom_jump_full.jpg & ref2_land_18850.jpg):
            // Clean hollow center (r < 0.62), smooth inward white gradient feather (0.62..0.88), and bright pure-white outer rim (0.88..0.95).
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.98f || r < 0.58f)
                    {
                        cachedGroundSonicWaveTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Smooth inward feather from outer rim (r = 0.91) down to hollow interior (r = 0.58)
                    float innerFeather = r <= 0.91f
                        ? Mathf.Pow(Mathf.Clamp01((r - 0.58f) / 0.33f), 2.15f) * 0.58f
                        : 0f;
                    // Bright crisp outer rim at r ~ 0.91
                    float outerRim = Mathf.Exp(-Mathf.Pow((r - 0.91f) / 0.042f, 2f));
                    float alpha = Mathf.Clamp01(Mathf.Max(innerFeather, outerRim));
                    cachedGroundSonicWaveTexture.SetPixel(x, y, new Color(1.00f, 1.00f, 1.00f, alpha));
                }
            }
            cachedGroundSonicWaveTexture.Apply();
            cachedGroundSonicWaveSprite = Sprite.Create(cachedGroundSonicWaveTexture,
                new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedGroundSonicWaveSprite.name = "P04_GroundSonicWaveSprite";
            cachedGroundSonicWaveSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedGroundSonicWaveSprite;
        }

        public static Sprite GetOrCreateGroundExplosionBurstSprite()
        {
            if (cachedGroundExplosionBurstSprite != null) return cachedGroundExplosionBurstSprite;
            const int N = ProceduralVfxTextureSize;
            cachedGroundExplosionBurstTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_GroundExplosionBurstTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Translucent Golden-Yellow & White V-shaped Rebound Streak at the ground impact center (matching reference image)
            Color hotWhiteCore = new Color(1.00f, 1.00f, 0.96f, 1f);
            Color goldenYellowStreak = new Color(1.00f, 0.85f, 0.16f, 1f);
            Color warmAmberEdge = new Color(0.92f, 0.56f, 0.06f, 1f);

            Vector2 vVertex = new Vector2(-0.08f, -0.52f);
            Vector2 leftArmEnd = new Vector2(-0.78f, 0.72f);
            Vector2 rightArmEnd = new Vector2(0.84f, 0.48f);

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    if (nx * nx + ny * ny > 1f)
                    {
                        cachedGroundExplosionBurstTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Vector2 p = new Vector2(nx, ny);
                    float dLeft = DistanceToSegment(p, vVertex, leftArmEnd, out float tLeft);
                    float dRight = DistanceToSegment(p, vVertex, rightArmEnd, out float tRight);

                    float widthLeft = Mathf.Lerp(0.16f, 0.045f, tLeft);
                    float widthRight = Mathf.Lerp(0.18f, 0.060f, tRight);
                    float leftArm = Mathf.Clamp01(1f - dLeft / widthLeft) * Mathf.Clamp01(1.1f - tLeft * 0.45f);
                    float rightArm = Mathf.Clamp01(1f - dRight / widthRight) * Mathf.Clamp01(1.1f - tRight * 0.35f);

                    float vIntensity = Mathf.Max(leftArm, rightArm);
                    // Soft white circular bounce pad at the V vertex on the floor
                    float vertexDist = Vector2.Distance(p, vVertex);
                    float vertexPad = Mathf.Exp(-Mathf.Pow(vertexDist / 0.28f, 2f)) * 0.85f;

                    float totalAlpha = Mathf.Clamp01(vIntensity * vIntensity * 0.88f + vertexPad * 0.72f);
                    Color streakCol = Color.Lerp(warmAmberEdge, goldenYellowStreak, vIntensity);
                    Color finalCol = Color.Lerp(streakCol, hotWhiteCore, Mathf.Clamp01(vertexPad + Mathf.Pow(vIntensity, 2.4f) * 0.75f));
                    finalCol.a = totalAlpha;
                    cachedGroundExplosionBurstTexture.SetPixel(x, y, finalCol);
                }
            }
            cachedGroundExplosionBurstTexture.Apply();
            cachedGroundExplosionBurstSprite = Sprite.Create(cachedGroundExplosionBurstTexture,
                new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedGroundExplosionBurstSprite.name = "P04_GroundExplosionBurstSprite";
            cachedGroundExplosionBurstSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedGroundExplosionBurstSprite;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.00001f)
            {
                t = 0f;
                return Vector2.Distance(p, a);
            }
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        public static Sprite GetOrCreateSonicCrescentSprite()
        {
            if (cachedSonicCrescentSprite != null) return cachedSonicCrescentSprite;
            const int N = ProceduralVfxTextureSize;
            cachedSonicCrescentTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_SonicCrescentTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Jagged Golden-Yellow Lightning Zig-Zag Streak + Dark Burnt-Amber Shadow (replacing mid-air sonic boom ring)
            Color lightningGold = new Color(1.00f, 0.85f, 0.14f, 1f);
            Color hotWhiteGold = new Color(1.00f, 0.98f, 0.82f, 1f);
            Color darkAmberShadow = new Color(0.38f, 0.18f, 0.03f, 1f);

            Vector2[] boltPts =
            {
                new Vector2(-0.82f, 0.18f),
                new Vector2(-0.34f, -0.16f),
                new Vector2(0.18f, 0.20f),
                new Vector2(0.84f, -0.14f)
            };
            Vector2 shadowShift = new Vector2(-0.08f, -0.16f);

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    if (nx * nx + ny * ny > 1f)
                    {
                        cachedSonicCrescentTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Vector2 p = new Vector2(nx, ny);
                    float boltVal = 0f;
                    float shadowVal = 0f;
                    for (int i = 0; i < boltPts.Length - 1; i++)
                    {
                        float dBolt = DistanceToSegment(p, boltPts[i], boltPts[i + 1], out _);
                        boltVal = Mathf.Max(boltVal, Mathf.Clamp01(1f - dBolt / 0.11f));

                        float dShadow = DistanceToSegment(p, boltPts[i] + shadowShift, boltPts[i + 1] + shadowShift, out _);
                        shadowVal = Mathf.Max(shadowVal, Mathf.Clamp01(1f - dShadow / 0.14f));
                    }

                    float core = Mathf.Pow(boltVal, 2.2f);
                    Color boltCol = Color.Lerp(lightningGold, hotWhiteGold, core);
                    Color c = boltVal > 0.05f ? boltCol : darkAmberShadow;
                    c.a = Mathf.Clamp01(boltVal * 0.96f + (1f - boltVal) * shadowVal * 0.55f);
                    cachedSonicCrescentTexture.SetPixel(x, y, c);
                }
            }
            cachedSonicCrescentTexture.Apply();
            cachedSonicCrescentSprite = Sprite.Create(cachedSonicCrescentTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedSonicCrescentSprite.name = "P04_SonicCrescentSprite";
            cachedSonicCrescentSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedSonicCrescentSprite;
        }

        public static Sprite GetOrCreateRadialSpeedLinesSprite()
        {
            if (cachedRadialSpeedLinesSprite != null) return cachedRadialSpeedLinesSprite;
            const int N = ProceduralVfxTextureSize;
            cachedRadialSpeedLinesTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_RadialSpeedLinesTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Directional Jagged Golden-Yellow Lightning Bolt + Dark Amber Shadow (replacing 24-ray radial starburst boom)
            Color lightningGold = new Color(1.00f, 0.84f, 0.12f, 1f);
            Color whiteGoldCore = new Color(1.00f, 0.98f, 0.80f, 1f);
            Color darkAmberShadow = new Color(0.36f, 0.17f, 0.03f, 1f);

            Vector2[] zigPts =
            {
                new Vector2(-0.85f, 0.42f),
                new Vector2(-0.42f, 0.12f),
                new Vector2(-0.18f, 0.30f),
                new Vector2(0.26f, -0.14f),
                new Vector2(0.46f, 0.04f),
                new Vector2(0.86f, -0.38f)
            };
            Vector2 shadowOffset = new Vector2(-0.09f, -0.15f);

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    if (nx * nx + ny * ny > 1f)
                    {
                        cachedRadialSpeedLinesTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Vector2 p = new Vector2(nx, ny);
                    float bolt = 0f;
                    float shadow = 0f;
                    for (int i = 0; i < zigPts.Length - 1; i++)
                    {
                        float dB = DistanceToSegment(p, zigPts[i], zigPts[i + 1], out _);
                        bolt = Mathf.Max(bolt, Mathf.Clamp01(1f - dB / 0.095f));

                        float dS = DistanceToSegment(p, zigPts[i] + shadowOffset, zigPts[i + 1] + shadowOffset, out _);
                        shadow = Mathf.Max(shadow, Mathf.Clamp01(1f - dS / 0.125f));
                    }

                    Color boltColor = Color.Lerp(lightningGold, whiteGoldCore, Mathf.Pow(bolt, 2.0f));
                    Color c = bolt > 0.05f ? boltColor : darkAmberShadow;
                    c.a = Mathf.Clamp01(bolt * 0.95f + (1f - bolt) * shadow * 0.54f);
                    cachedRadialSpeedLinesTexture.SetPixel(x, y, c);
                }
            }
            cachedRadialSpeedLinesTexture.Apply();
            cachedRadialSpeedLinesSprite = Sprite.Create(cachedRadialSpeedLinesTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedRadialSpeedLinesSprite.name = "P04_RadialSpeedLinesSprite";
            cachedRadialSpeedLinesSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedRadialSpeedLinesSprite;
        }

        public static Sprite GetOrCreateXSlashSparkSprite()
        {
            if (cachedXSlashSparkSprite != null) return cachedXSlashSparkSprite;
            const int N = ProceduralVfxTextureSize;
            cachedXSlashSparkTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_XSlashSparkTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Sleek single directional golden-white lightning contact glint (replacing 4-blade X boom)
            Color goldenSpark = new Color(1.00f, 0.84f, 0.16f, 1f);
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f)
                    {
                        cachedXSlashSparkTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float dStreak = Mathf.Abs(ny);
                    float streakWidth = Mathf.Lerp(0.085f, 0.008f, Mathf.Abs(nx));
                    float streak = Mathf.Clamp01(1f - dStreak / Mathf.Max(0.004f, streakWidth)) * Mathf.Clamp01(1f - r);
                    float centerCore = Mathf.Exp(-Mathf.Pow(r / 0.22f, 2f)) * 0.65f;
                    float intensity = Mathf.Clamp01(streak + centerCore);
                    Color c = Color.Lerp(goldenSpark, Color.white, Mathf.Pow(intensity, 1.6f));
                    c.a = intensity;
                    cachedXSlashSparkTexture.SetPixel(x, y, c);
                }
            }
            cachedXSlashSparkTexture.Apply();
            cachedXSlashSparkSprite = Sprite.Create(cachedXSlashSparkTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedXSlashSparkSprite.name = "P04_XSlashSparkSprite";
            cachedXSlashSparkSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedXSlashSparkSprite;
        }

        public static Sprite GetOrCreateOriginPuffRingSprite()
        {
            if (cachedOriginPuffRingSprite != null) return cachedOriginPuffRingSprite;
            const int N = ProceduralVfxTextureSize;
            cachedOriginPuffRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_OriginPuffRingTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f)
                    {
                        cachedOriginPuffRingTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Soft circular white glow pad (zero hard boom ring)
                    float softPad = Mathf.Exp(-Mathf.Pow(r / 0.58f, 2f)) * 0.55f;
                    cachedOriginPuffRingTexture.SetPixel(x, y, new Color(1.00f, 0.99f, 0.94f, softPad));
                }
            }
            cachedOriginPuffRingTexture.Apply();
            cachedOriginPuffRingSprite = Sprite.Create(cachedOriginPuffRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedOriginPuffRingSprite.name = "P04_OriginPuffRingSprite";
            cachedOriginPuffRingSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedOriginPuffRingSprite;
        }

        public static Sprite GetOrCreateGoldenCrossRingSprite()
        {
            if (cachedGoldenCrossRingSprite != null) return cachedGoldenCrossRingSprite;
            const int N = ProceduralVfxTextureSize;
            cachedGoldenCrossRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_GoldenCrossRingTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Soft glowing white floor pad + subtle white-gold rim (matching the clean white floor glow circles in reference image)
            Color pureWhite = new Color(1.00f, 1.00f, 1.00f, 1f);
            Color softCyanWhite = new Color(0.82f, 0.96f, 1.00f, 1f);

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f)
                    {
                        cachedGoldenCrossRingTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float centerPad = Mathf.Exp(-Mathf.Pow(r / 0.52f, 2f)) * 0.78f;
                    float softOuterRing = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.09f, 2f)) * 0.65f;
                    float totalAlpha = Mathf.Clamp01(centerPad + softOuterRing);
                    Color finalCol = Color.Lerp(softCyanWhite, pureWhite, Mathf.Clamp01(centerPad * 1.25f));
                    finalCol.a = totalAlpha;
                    cachedGoldenCrossRingTexture.SetPixel(x, y, finalCol);
                }
            }
            cachedGoldenCrossRingTexture.Apply();
            cachedGoldenCrossRingSprite = Sprite.Create(cachedGoldenCrossRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            cachedGoldenCrossRingSprite.name = "P04_GoldenCrossRingSprite";
            cachedGoldenCrossRingSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedGoldenCrossRingSprite;
        }

        private bool PlayOneShot(AudioClip clip, float categoryVolume)
        {
            return PlayPolyphonicSfx(clip, Mathf.Clamp01(categoryVolume));
        }

        private bool PlayPolyphonicSfx(AudioClip clip, float volume, float pitch = 1.0f)
        {
            if (!enableSfx || sfxMasterVolume <= 0.0001f) return false;
            if (clip == null || volume <= 0f) return false;
            if (audioSource == null) return false;

            AudioSource selected = null;
            for (int i = 0; i < SfxPolyphonyChannelCount; i++)
            {
                int idx = (nextPolyphonicChannelCursor + i) % SfxPolyphonyChannelCount;
                AudioSource candidate = sfxPolyphonicPool[idx];
                if (candidate != null && !candidate.isPlaying)
                {
                    selected = candidate;
                    nextPolyphonicChannelCursor = (idx + 1) % SfxPolyphonyChannelCount;
                    break;
                }
            }

            if (selected == null)
            {
                selected = sfxPolyphonicPool[nextPolyphonicChannelCursor] != null
                    ? sfxPolyphonicPool[nextPolyphonicChannelCursor]
                    : audioSource;
                nextPolyphonicChannelCursor = (nextPolyphonicChannelCursor + 1) % SfxPolyphonyChannelCount;
            }

            // Never call selected.Stop(): PlayOneShot mixes cleanly on the selected polyphonic channel
            // without interrupting any other playing SFX (BoomJump, Spike, Bump, GroundImpact).
            // Mute & sfxMasterVolume apply strictly to sfxPolyphonicPool (never touching bgmAudioSource or AudioListener).
            selected.mute = false;
            selected.volume = sfxMasterVolume;
            selected.pitch = pitch;
            selected.PlayOneShot(clip, volume);
            return true;
        }

        private static void ApplySmoothBeamFadeGradient(
            LineRenderer line,
            GradientColorKey[] srcColors,
            GradientAlphaKey[] srcAlphas,
            Gradient targetGradient,
            GradientColorKey[] colorBuffer,
            GradientAlphaKey[] alphaBuffer,
            float alphaMul)
        {
            if (line == null || srcColors == null || srcAlphas == null || targetGradient == null) return;
            int cCount = Mathf.Min(colorBuffer.Length, srcColors.Length);
            for (int i = 0; i < cCount; i++)
            {
                colorBuffer[i] = srcColors[i];
            }
            int aCount = Mathf.Min(alphaBuffer.Length, srcAlphas.Length);
            for (int i = 0; i < aCount; i++)
            {
                alphaBuffer[i] = new GradientAlphaKey(srcAlphas[i].alpha * alphaMul, srcAlphas[i].time);
            }
            targetGradient.SetKeys(colorBuffer, alphaBuffer);
            line.colorGradient = targetGradient;
        }

        private void ClearTrail()
        {
            if (trail == null) return;
            trail.emitting = false;
            trail.Clear();
            TrailClearCount++;
        }

        private void StopAudio()
        {
            if (audioSource != null) audioSource.Stop();
            for (int i = 0; i < SfxPolyphonyChannelCount; i++)
            {
                if (sfxPolyphonicPool[i] != null)
                    sfxPolyphonicPool[i].Stop();
            }
        }

        private void ResetTransientFeedback(bool resetHistory)
        {
            ClearTrail();
            StopAudio();
            DisableOverlayVisuals();
            if (impactParticles != null)
                impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!resetHistory) return;
            lastActiveBallSpeed = 0f;
            lastActiveSignedBallSpeed = 0f;
            lastAppliedTrailGradientId = TrailGradientNoneId;
            LastSpikeDisplayedPathSpeedKmh = 0f;
            LastGroundTiltImpactSpeedKmh = 0f;
            targetTrailWidth = 0f;
            currentRenderedTrailWidth = 0f;
            postImpactTrailShrinkTimer = 0f;
            pausedTrailLifetimeExtension = 0f;
            scaledTimeSinceLastSimTick = 0f;
            isTimeScalePausedInFlight = false;
            isHighSpeedServeFlight = false;
            spikeAcceptedThisTick = false;
            isLastTickSimFrozen = false;
            hadSlowMoDuringCurrentFlight = false;
            IsSimLayerPausedOrFrozen = false;
            pointScoreRingTimer = 0f;
            if (pointScoreRingRenderer != null) pointScoreRingRenderer.enabled = false;
            hasProcessedTick = false;
            hasPreviousBall = false;
            hasPreviousMatch = false;
            hasPreviousScore = false;
            lastTeam0Score = 0;
            lastTeam1Score = 0;
            Array.Clear(hasPreviousCharacters, 0, hasPreviousCharacters.Length);
        }

        private static int ResolveServeActionStatusId()
        {
            if (Enum.TryParse("Serve", true, out SimActionState parsed))
                return (int)parsed;
            return -999;
        }

        private SimulationEntityRecord FindClosestCharacterForStrike(SimulationDataTable table, Vector3 ballWorldPos,
            out bool found)
        {
            found = false;
            SimulationEntityRecord best = default;
            if (table == null) return best;

            float bestDistSq = SpikeContactMaxDistanceWorld * SpikeContactMaxDistanceWorld;
            for (int entityId = 0; entityId < previousCharacters.Length; entityId++)
            {
                if (!table.TryGetEntity((uint)entityId, out SimulationEntityRecord candidate) ||
                    !candidate.hasPosition || !candidate.hasSize)
                {
                    continue;
                }

                Vector3 charAnchor = SimulationEntityReader.AnchorWorld(candidate);
                Vector3 charHitPos = new Vector3(charAnchor.x,
                    charAnchor.y + SimulationEntityReader.ToWorldLength(candidate.sizeY) * 0.85f, 0f);
                float distSq = ((Vector2)charHitPos - (Vector2)ballWorldPos).sqrMagnitude;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                    found = true;
                }
            }

            return best;
        }

        private void EnsureStrikeExplosionAndFlightRingPools(int sortingLayerId, int baseOrder)
        {
            if (strikeExplosionWorldRootTransform == null)
            {
                Transform rootParent = transform.parent;
                Transform existingRoot = rootParent != null
                    ? rootParent.Find("P04_StrikeExplosionWorldRoot")
                    : null;
                strikeExplosionWorldRootObject = existingRoot != null
                    ? existingRoot.gameObject
                    : new GameObject("P04_StrikeExplosionWorldRoot");
                strikeExplosionWorldRootTransform = strikeExplosionWorldRootObject.transform;
                if (rootParent != null)
                {
                    strikeExplosionWorldRootTransform.SetParent(rootParent, false);
                }
            }

            strikeExplosionWorldRootObject.SetActive(true);
            strikeExplosionWorldRootTransform.localPosition = Vector3.zero;
            strikeExplosionWorldRootTransform.localRotation = Quaternion.identity;
            strikeExplosionWorldRootTransform.localScale = Vector3.one;

            if (strikeSpriteMaterial == null)
            {
                Shader spriteShader = Shader.Find("Sprites/Default");
                if (spriteShader != null)
                {
                    strikeSpriteMaterial = new Material(spriteShader)
                    {
                        name = "P04_StrikeExplosionSpritesDefaultMat"
                    };
                }
            }

            Material sharedSpriteMat = strikeSpriteMaterial != null ? strikeSpriteMaterial : feedbackMaterial;
            SpriteRenderer ballSprite = GetComponent<SpriteRenderer>();
            int resolvedLayerId = ballSprite != null ? ballSprite.sortingLayerID : sortingLayerId;
            int resolvedOrderBase = Mathf.Max(
                ballSprite != null ? ballSprite.sortingOrder : baseOrder,
                baseOrder);

            if (handCoreStarburstSprite == null)
                handCoreStarburstSprite = CreateHandCoreStarburstSprite();
            if (handCartoonSmokeRingSprite == null)
                handCartoonSmokeRingSprite = CreateHandCartoonSmokeRingSprite();
            if (flightSonicRingSprite == null)
                flightSonicRingSprite = CreateFlightSonicRingSprite();

            if (handStrikeExplosionPoolRoot == null)
            {
                Transform existingHandPool = strikeExplosionWorldRootTransform.Find("P04_HandStrikeExplosionPool");
                GameObject handPoolObj = existingHandPool != null
                    ? existingHandPool.gameObject
                    : new GameObject("P04_HandStrikeExplosionPool");
                handStrikeExplosionPoolRoot = handPoolObj.transform;
                handStrikeExplosionPoolRoot.SetParent(strikeExplosionWorldRootTransform, false);
                handStrikeExplosionPoolRoot.localPosition = Vector3.zero;
                handStrikeExplosionPoolRoot.localRotation = Quaternion.identity;
                handStrikeExplosionPoolRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < HandStrikeExplosionPoolSize; i++)
            {
                string entryName = "P04_HandStrikeExplosion_" + i;
                Transform existingEntry = handStrikeExplosionPoolRoot.Find(entryName);
                GameObject entryObj = existingEntry != null ? existingEntry.gameObject : new GameObject(entryName);
                Transform entryTr = entryObj.transform;
                entryTr.SetParent(handStrikeExplosionPoolRoot, false);
                entryTr.localPosition = Vector3.zero;
                entryTr.localRotation = Quaternion.identity;
                entryTr.localScale = Vector3.one;
                handExplosionEntryRoots[i] = entryTr;

                handSmokeRingRenderers[i] = GetOrCreatePooledStrikeSpriteRenderer(
                    entryTr,
                    "CartoonSmokeRing",
                    handCartoonSmokeRingSprite,
                    sharedSpriteMat,
                    resolvedLayerId,
                    resolvedOrderBase + 5,
                    out handSmokeRingTransforms[i]);

                handCoreStarburstRenderers[i] = GetOrCreatePooledStrikeSpriteRenderer(
                    entryTr,
                    "CoreStarburst",
                    handCoreStarburstSprite,
                    sharedSpriteMat,
                    resolvedLayerId,
                    resolvedOrderBase + 6,
                    out handCoreStarburstTransforms[i]);

                handExplosionActive[i] = false;
                handExplosionElapsed[i] = 0f;
            }

            if (flightSonicRingPoolRoot == null)
            {
                Transform existingRingPool = strikeExplosionWorldRootTransform.Find("P04_FlightSonicRingPool");
                GameObject ringPoolObj = existingRingPool != null
                    ? existingRingPool.gameObject
                    : new GameObject("P04_FlightSonicRingPool");
                flightSonicRingPoolRoot = ringPoolObj.transform;
                flightSonicRingPoolRoot.SetParent(strikeExplosionWorldRootTransform, false);
                flightSonicRingPoolRoot.localPosition = Vector3.zero;
                flightSonicRingPoolRoot.localRotation = Quaternion.identity;
                flightSonicRingPoolRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < FlightSonicRingPoolSize; i++)
            {
                flightSonicRingRenderers[i] = GetOrCreatePooledStrikeSpriteRenderer(
                    flightSonicRingPoolRoot,
                    "P04_FlightSonicRing_" + i,
                    flightSonicRingSprite,
                    sharedSpriteMat,
                    resolvedLayerId,
                    resolvedOrderBase + 6,
                    out flightSonicRingTransforms[i]);
                flightSonicRingActive[i] = false;
                flightSonicRingElapsed[i] = 0f;
                flightSonicRingScaleMultipliers[i] = 1f;
            }
        }

        private static SpriteRenderer GetOrCreatePooledStrikeSpriteRenderer(
            Transform parent,
            string childName,
            Sprite sprite,
            Material sharedMaterial,
            int sortingLayerId,
            int sortingOrder,
            out Transform childTransform)
        {
            Transform existing = parent.Find(childName);
            GameObject childObj = existing != null ? existing.gameObject : new GameObject(childName);
            childTransform = childObj.transform;
            childTransform.SetParent(parent, false);
            childTransform.localPosition = Vector3.zero;
            childTransform.localRotation = Quaternion.identity;
            childTransform.localScale = Vector3.one;

            SpriteRenderer sr = childObj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = childObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (sharedMaterial != null) sr.sharedMaterial = sharedMaterial;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
            sr.enabled = false;
            return sr;
        }

        private Sprite CreateHandCoreStarburstSprite()
        {
            const int N = StrikeExplosionTextureSize;
            handCoreStarburstTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_HandCoreStarburstTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // 9-lobe jagged/scalloped pure-white (#FFFFFF) anime impact starburst
            float[] lobeTipRadii = { 0.95f, 0.79f, 0.91f, 0.76f, 0.96f, 0.81f, 0.89f, 0.77f, 0.92f };
            const int LobeCount = 9;
            const float ValleyRadius = 0.35f;

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f)
                    {
                        handCoreStarburstTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float angle01 = (Mathf.Atan2(ny, nx) + Mathf.PI) / (2f * Mathf.PI);
                    float scaled = angle01 * LobeCount;
                    int lobeIdx = Mathf.FloorToInt(scaled) % LobeCount;
                    if (lobeIdx < 0) lobeIdx += LobeCount;
                    float frac = scaled - Mathf.Floor(scaled);
                    float distFromSpikeTip = Mathf.Abs(frac - 0.5f) * 2f;
                    float tipRadius = lobeTipRadii[lobeIdx];
                    float outerRadius = Mathf.Lerp(tipRadius, ValleyRadius, Mathf.Pow(distFromSpikeTip, 0.62f));
                    float alpha = Mathf.Clamp01((outerRadius - r) / 0.036f);
                    handCoreStarburstTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            handCoreStarburstTexture.Apply();
            Sprite sp = Sprite.Create(handCoreStarburstTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_HandCoreStarburstSprite";
            return sp;
        }

        private Sprite CreateHandCartoonSmokeRingSprite()
        {
            const int N = StrikeExplosionTextureSize;
            handCartoonSmokeRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_HandCartoonSmokeRingTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Ring of 8 overlapping rounded cartoon smoke-puff lobes at r ~ 0.58 with hollow interior
            const int PuffCount = 8;
            const float RingRadius = 0.58f;
            float[] puffRadii = { 0.31f, 0.27f, 0.32f, 0.28f, 0.31f, 0.27f, 0.30f, 0.28f };
            Vector2[] puffCenters = new Vector2[PuffCount];
            for (int k = 0; k < PuffCount; k++)
            {
                float theta = (k / (float)PuffCount) * Mathf.PI * 2f + 0.18f;
                puffCenters[k] = new Vector2(Mathf.Cos(theta) * RingRadius, Mathf.Sin(theta) * RingRadius);
            }

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f)
                    {
                        handCartoonSmokeRingTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Vector2 p = new Vector2(nx, ny);
                    float puffUnion = 0f;
                    for (int k = 0; k < PuffCount; k++)
                    {
                        float d = Vector2.Distance(p, puffCenters[k]);
                        float lobe = Mathf.Clamp01((puffRadii[k] - d) / 0.052f);
                        if (lobe > puffUnion) puffUnion = lobe;
                    }

                    float hollowInterior = Mathf.Clamp01((r - 0.31f) / 0.14f);
                    float alpha = puffUnion * hollowInterior;
                    handCartoonSmokeRingTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            handCartoonSmokeRingTexture.Apply();
            Sprite sp = Sprite.Create(handCartoonSmokeRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_HandCartoonSmokeRingSprite";
            return sp;
        }

        private Sprite CreateFlightSonicRingSprite()
        {
            const int N = StrikeExplosionTextureSize;
            flightSonicRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_FlightSonicRingTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Crisp anti-aliased #FFFFFF ring with sharp bright core rim at r ~ 0.82 + soft inner/outer glow halo
            const float CoreRimRadius = 0.82f;
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f)
                    {
                        flightSonicRingTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float edgeMask = Mathf.Clamp01((1.0f - r) / 0.045f);
                    float coreRim = Mathf.Clamp01(1f - Mathf.Abs(r - CoreRimRadius) / 0.046f);
                    float outerHalo = Mathf.Exp(-Mathf.Pow((r - CoreRimRadius) / 0.11f, 2f)) * 0.45f * edgeMask;
                    float innerHalo = r < CoreRimRadius
                        ? Mathf.Exp(-Mathf.Pow((CoreRimRadius - r) / 0.14f, 2f)) * 0.25f
                        : 0f;
                    float alpha = Mathf.Clamp01(coreRim + outerHalo + innerHalo);
                    flightSonicRingTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            flightSonicRingTexture.Apply();
            Sprite sp = Sprite.Create(flightSonicRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_FlightSonicRingSprite";
            return sp;
        }

        public static float ComputeBallTrajectoryScale(float realityScale)
        {
            float clampedReality = Mathf.Max(MinRealityScaleGuard, realityScale);
            return BallTrajectoryRealityBaseline + BallTrajectoryRealityScaleBlend * (clampedReality - BallTrajectoryRealityBaseline);
        }

        private static float EvalParabola(float a, float b, float c, float x)
        {
            float dx = x + b;
            return a * dx * dx + c;
        }

        public float ComputeStrikeDisplayedSpeedKmh(in SimulationEntityRecord ball)
        {
            return ComputeStrikeDisplayedSpeedKmh(ball, isSpikeAction: true, out _, out _, out _, out _);
        }

        public float ComputeStrikeDisplayedSpeedKmh(
            SimulationEntityRecord ball,
            bool isSpikeAction,
            out float simHorizontalV0Speed,
            out float pathToHorizontalRatio,
            out float simContactHeight,
            out float baselineFloorPx)
        {
            simContactHeight = (isSpikeAction && boundTable != null && boundTable.SpikeContactHeight > 0.001f)
                ? boundTable.SpikeContactHeight
                : ball.posY;
            baselineFloorPx = CourtGeometry.FloorY > 0.001f ? CourtGeometry.FloorY : SimFloorReferencePx;

            float stepX = (ball.hasBallTrajectory && Mathf.Abs(ball.ballSpeed) > 0.0001f)
                ? ball.ballSpeed
                : (Mathf.Abs(lastActiveSignedBallSpeed) > 0.0001f ? lastActiveSignedBallSpeed : Mathf.Max(0f, lastActiveBallSpeed));
            simHorizontalV0Speed = Mathf.Abs(stepX);
            if (simHorizontalV0Speed <= 0.0001f)
            {
                pathToHorizontalRatio = 1.0f;
                return 0f;
            }

            if (ball.hasBallTrajectory &&
                ball.trajectoryType == ParabolaTrajectoryTypeId &&
                Mathf.Abs(ball.trajA) > ParabolaCurvatureEpsilon)
            {
                float a = ball.trajA;
                float b = ball.trajB;
                float c = ball.trajC;
                float currX = ball.posX;
                float x0 = currX;
                if (isSpikeAction && boundTable != null && boundTable.SpikeContactHeight > 0f)
                {
                    float prevX = currX - stepX;
                    float prevErr = Mathf.Abs(EvalParabola(a, b, c, prevX) - boundTable.SpikeContactHeight);
                    float currErr = Mathf.Abs(EvalParabola(a, b, c, currX) - boundTable.SpikeContactHeight);
                    if (prevErr + ContactHeightPrevTickTieBiasPx < currErr)
                    {
                        x0 = prevX;
                    }
                }

                float y0 = EvalParabola(a, b, c, x0);
                float x1 = x0 + stepX;
                float y1 = EvalParabola(a, b, c, x1);
                float x2 = x1 + stepX;
                float y2 = EvalParabola(a, b, c, x2);

                float realityScale = Mathf.Max(MinRealityScaleGuard, SpikeNativeBridge.GetMultiplierReality());
                float ballTrajectoryScale = Mathf.Max(MinBallTrajectoryScaleGuard, ComputeBallTrajectoryScale(realityScale));
                float dy1 = (y1 - y0) / ballTrajectoryScale;
                float dy2 = (y2 - y1) / ballTrajectoryScale;

                float stepXSq = stepX * stepX;
                float d1 = Mathf.Sqrt(stepXSq + dy1 * dy1);
                float d2 = Mathf.Sqrt(stepXSq + dy2 * dy2);
                float avgStepSimPx = 0.5f * (d1 + d2);
                pathToHorizontalRatio = avgStepSimPx / simHorizontalV0Speed;
                return (d1 + d2) * TwoTickAverageToKmh;
            }

            pathToHorizontalRatio = 1.0f;
            return simHorizontalV0Speed * SimPxPerTickToKmh;
        }

        private void TriggerStrikeHandExplosionAndFlightRings(
            SimulationEntityRecord character,
            SimulationEntityRecord ball,
            bool isSpikeAction,
            bool hasValidCharacter,
            float precomputedSpeedKmh = -1f)
        {
            if (!Application.isPlaying) return;
            if (strikeExplosionWorldRootTransform == null || handCoreStarburstRenderers[0] == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            Vector3 ballWorld = (ball.hasPosition && ball.hasSize)
                ? SimulationEntityReader.AnchorWorld(ball)
                : transform.position;
            Vector3 strikeContactWorldPos = ballWorld;
            if (hasValidCharacter && character.hasPosition && character.hasSize)
            {
                Vector3 charAnchor = SimulationEntityReader.AnchorWorld(character);
                Vector3 charHitPos = new Vector3(charAnchor.x,
                    charAnchor.y + SimulationEntityReader.ToWorldLength(character.sizeY) * 0.85f, 0f);
                strikeContactWorldPos = (ball.hasPosition && ball.hasSize)
                    ? Vector3.Lerp(charHitPos, ballWorld, 0.65f)
                    : charHitPos;
            }

            float dirX = Mathf.Abs(ball.ballSpeed) > 0.0001f
                ? Mathf.Sign(ball.ballSpeed)
                : (hasValidCharacter && character.facingDirection != 0
                    ? Mathf.Sign(character.facingDirection)
                    : (hasValidCharacter && character.entityId >= NativeCharactersPerSide ? -1f : 1f));

            Vector2 flightDir2D;
            if (ball.hasBallTrajectory && Mathf.Abs(ball.trajA) > 0.0000001f)
            {
                float slopeDyDx = 2f * ball.trajA * (ball.posX + ball.trajB);
                flightDir2D = new Vector2(dirX, slopeDyDx * dirX).normalized;
            }
            else if (currentBallVelocityDir.sqrMagnitude > 0.001f)
            {
                flightDir2D = new Vector2(currentBallVelocityDir.x, currentBallVelocityDir.y).normalized;
            }
            else
            {
                flightDir2D = new Vector2(dirX, isSpikeAction ? -0.35f : 0.25f).normalized;
            }

            // White cartoon explosion & smoke ring spawns EVERY time the ball leaves the hand on Serve or Spike* (ballSpeed > 0.01f).
            SpawnHandStrikeExplosion(strikeContactWorldPos, flightDir2D);

            // Flight-path oval sonic boom ring ONLY arms when strike speed strictly exceeds flightSonicRingMinSpeedKmh (> 120 km/h),
            // using the exact same 2D full-path km/h formula displayed on the Spike HUD.
            float strikeSpeedKmh = precomputedSpeedKmh >= 0f
                ? precomputedSpeedKmh
                : ComputeStrikeDisplayedSpeedKmh(ball, isSpikeAction, out _, out _, out _, out _);
            LastStrikeComputedSpeedKmh = strikeSpeedKmh;

            if (ball.stateFrame == -1 && strikeSpeedKmh > flightSonicRingMinSpeedKmh)
            {
                ArmStrikeFlightSonicTracking(ballWorld, flightDir2D, strikeSpeedKmh, isSpikeAction);
            }
            else
            {
                DisarmStrikeFlightSonicTracking();
            }
        }

        private void SpawnHandStrikeExplosion(Vector3 strikeContactWorldPos, Vector2 flightDir2D)
        {
            int idx = nextHandExplosionCursor;
            nextHandExplosionCursor = (nextHandExplosionCursor + 1) % HandStrikeExplosionPoolSize;

            Transform entryRoot = handExplosionEntryRoots[idx];
            if (entryRoot == null) return;

            Vector3 worldPos = new Vector3(
                strikeContactWorldPos.x + flightDir2D.x * handExplosionForwardOffsetUnits,
                strikeContactWorldPos.y + flightDir2D.y * handExplosionForwardOffsetUnits,
                0f);
            entryRoot.position = worldPos;
            entryRoot.localRotation = Quaternion.identity;
            entryRoot.localScale = Vector3.one;

            strikeDeterministicCounter++;
            uint hash = (uint)lastProcessedTick * 747796405u + strikeDeterministicCounter * 2891336453u + (uint)idx * 1013904223u;
            float zAngleDeg = (hash & 0xFFFFu) * (360f / 65536f);

            if (handCoreStarburstTransforms[idx] != null)
                handCoreStarburstTransforms[idx].localRotation = Quaternion.Euler(0f, 0f, zAngleDeg);
            if (handSmokeRingTransforms[idx] != null)
                handSmokeRingTransforms[idx].localRotation = Quaternion.Euler(0f, 0f, zAngleDeg * 0.5f + 22.5f);

            handExplosionElapsed[idx] = 0f;
            handExplosionActive[idx] = true;
            HandStrikeExplosionSpawnCount++;
            EvaluateHandStrikeExplosionEntry(idx);
        }

        private void ArmStrikeFlightSonicTracking(
            Vector3 originWorld,
            Vector2 initialFlightDir2D,
            float ballSpeedAbs,
            bool isSpikeAction)
        {
            isStrikeFlightSonicTrackingActive = true;
            isStrikeFlightFromSpikeAction = isSpikeAction;
            spawnedFlightSonicMilestone1 = false;
            spawnedFlightSonicMilestone2 = false;
            flightDistanceTraveled = 0f;
            strikeInitialBallSpeedAbs = ballSpeedAbs;
            strikeOriginWorldPos = originWorld;
            lastTrackedFlightBallWorldPos = originWorld;
            lastValidFlightVelDir2D = initialFlightDir2D.sqrMagnitude > 0.0001f ? initialFlightDir2D.normalized : Vector2.right;
        }

        private void DisarmStrikeFlightSonicTracking()
        {
            isStrikeFlightSonicTrackingActive = false;
            isStrikeFlightFromSpikeAction = false;
            spawnedFlightSonicMilestone1 = false;
            spawnedFlightSonicMilestone2 = false;
        }

        private void AdvanceStrikeFlightSonicTrackingOnTick(
            SimulationEntityRecord ball,
            Vector3 currentWorldAnchor,
            bool teleported,
            bool frozenSlowMoTick,
            int acceptedTouchEntity)
        {
            if (!isStrikeFlightSonicTrackingActive) return;
            if (ball.stateFrame != -1 || teleported || acceptedTouchEntity >= 0)
            {
                DisarmStrikeFlightSonicTracking();
                return;
            }

            Vector2 delta2D = new Vector2(
                currentWorldAnchor.x - lastTrackedFlightBallWorldPos.x,
                currentWorldAnchor.y - lastTrackedFlightBallWorldPos.y);
            float stepDist = delta2D.magnitude;
            if (stepDist > 0.0001f)
            {
                lastValidFlightVelDir2D = delta2D / stepDist;
                flightDistanceTraveled += stepDist;
                lastTrackedFlightBallWorldPos = currentWorldAnchor;
            }
            else if (!frozenSlowMoTick && Mathf.Abs(ball.ballSpeed) <= 0.0001f)
            {
                DisarmStrikeFlightSonicTracking();
                return;
            }

            if (!spawnedFlightSonicMilestone1 && flightDistanceTraveled >= flightSonicRingDistance1Units)
            {
                spawnedFlightSonicMilestone1 = true;
                SpawnFlightSonicRing(currentWorldAnchor, lastValidFlightVelDir2D, 1.0f);
            }

            if (!spawnedFlightSonicMilestone2 && enableSecondFlightSonicRing && flightDistanceTraveled >= flightSonicRingDistance2Units)
            {
                spawnedFlightSonicMilestone2 = true;
                SpawnFlightSonicRing(currentWorldAnchor, lastValidFlightVelDir2D, secondFlightSonicRingScaleMultiplier);
            }
        }

        private void SpawnFlightSonicRing(Vector3 worldCenterPos, Vector2 velDir2D, float scaleMultiplier)
        {
            if (strikeExplosionWorldRootTransform == null || flightSonicRingRenderers[0] == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            int idx = nextFlightSonicRingCursor;
            nextFlightSonicRingCursor = (nextFlightSonicRingCursor + 1) % FlightSonicRingPoolSize;

            Transform ringTr = flightSonicRingTransforms[idx];
            if (ringTr == null) return;

            Vector2 dir = velDir2D.sqrMagnitude > 0.0001f ? velDir2D.normalized : Vector2.right;
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            ringTr.position = new Vector3(worldCenterPos.x, worldCenterPos.y, 0f);
            ringTr.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            flightSonicRingElapsed[idx] = 0f;
            flightSonicRingScaleMultipliers[idx] = Mathf.Max(0.1f, scaleMultiplier);
            flightSonicRingActive[idx] = true;
            FlightSonicRingSpawnCount++;
            EvaluateFlightSonicRingEntry(idx);
        }

        private bool HasActiveStrikeExplosionOrFlightRing()
        {
            for (int i = 0; i < HandStrikeExplosionPoolSize; i++)
            {
                if (handExplosionActive[i]) return true;
            }
            for (int i = 0; i < FlightSonicRingPoolSize; i++)
            {
                if (flightSonicRingActive[i]) return true;
            }
            return false;
        }

        private void UpdateStrikeExplosionsAndFlightRings(float dt)
        {
            for (int i = 0; i < HandStrikeExplosionPoolSize; i++)
            {
                if (!handExplosionActive[i]) continue;
                handExplosionElapsed[i] += dt;
                EvaluateHandStrikeExplosionEntry(i);
            }

            for (int i = 0; i < FlightSonicRingPoolSize; i++)
            {
                if (!flightSonicRingActive[i]) continue;
                flightSonicRingElapsed[i] += dt;
                EvaluateFlightSonicRingEntry(i);
            }
        }

        private void EvaluateHandStrikeExplosionEntry(int idx)
        {
            float elapsed = handExplosionElapsed[idx];
            float coreDur = Mathf.Max(0.02f, handCoreStarburstDurationSeconds);
            float smokeDur = Mathf.Max(0.05f, handSmokeRingDurationSeconds);

            SpriteRenderer coreSr = handCoreStarburstRenderers[idx];
            Transform coreTr = handCoreStarburstTransforms[idx];
            if (coreSr != null && coreTr != null)
            {
                if (elapsed < coreDur)
                {
                    float u = Mathf.Clamp01(elapsed / coreDur);
                    float ease = 1f - (1f - u) * (1f - u);
                    float scale = Mathf.Lerp(handCoreStarburstStartScale, handCoreStarburstEndScale, ease);
                    float alpha = 1f - u;
                    coreTr.localScale = new Vector3(scale, scale, 1f);
                    coreSr.color = new Color(1f, 1f, 1f, alpha);
                    coreSr.enabled = alpha > 0.004f;
                }
                else
                {
                    coreSr.enabled = false;
                }
            }

            SpriteRenderer smokeSr = handSmokeRingRenderers[idx];
            Transform smokeTr = handSmokeRingTransforms[idx];
            if (smokeSr != null && smokeTr != null)
            {
                if (elapsed < smokeDur)
                {
                    float t = Mathf.Clamp01(elapsed / smokeDur);
                    float ease = 1f - Mathf.Pow(1f - t, 2.4f);
                    float scale = Mathf.Lerp(handSmokeRingStartScale, handSmokeRingEndScale, ease);
                    float alpha;
                    if (t < 0.35f)
                    {
                        alpha = 0.95f;
                    }
                    else
                    {
                        float fadeT = (t - 0.35f) / 0.65f;
                        float smoothOut = 1f - fadeT * fadeT * (3f - 2f * fadeT);
                        alpha = 0.95f * smoothOut;
                    }
                    smokeTr.localScale = new Vector3(scale, scale, 1f);
                    smokeSr.color = new Color(1f, 1f, 1f, alpha);
                    smokeSr.enabled = alpha > 0.004f;
                }
                else
                {
                    smokeSr.enabled = false;
                }
            }

            if (elapsed >= Mathf.Max(coreDur, smokeDur))
            {
                handExplosionActive[idx] = false;
            }
        }

        private void EvaluateFlightSonicRingEntry(int idx)
        {
            float elapsed = flightSonicRingElapsed[idx];
            float dur = Mathf.Max(0.05f, flightSonicRingDurationSeconds);
            SpriteRenderer ringSr = flightSonicRingRenderers[idx];
            Transform ringTr = flightSonicRingTransforms[idx];
            if (ringSr == null || ringTr == null)
            {
                flightSonicRingActive[idx] = false;
                return;
            }

            if (elapsed >= dur)
            {
                ringSr.enabled = false;
                flightSonicRingActive[idx] = false;
                return;
            }

            float u = Mathf.Clamp01(elapsed / dur);
            float inv = 1f - u;
            float cubicEaseOut = 1f - inv * inv * inv;
            float mul = flightSonicRingScaleMultipliers[idx];
            float minorX = Mathf.Lerp(flightSonicRingMinorStartScale, flightSonicRingMinorEndScale, cubicEaseOut) * mul;
            float majorY = Mathf.Lerp(flightSonicRingMajorStartScale, flightSonicRingMajorEndScale, cubicEaseOut) * mul;
            ringTr.localScale = new Vector3(minorX, majorY, 1f);

            float alpha;
            if (u <= 0.22f)
            {
                alpha = 0.95f;
            }
            else
            {
                float fadeU = (u - 0.22f) / 0.78f;
                float smoothFade = 1f - fadeU * fadeU * (3f - 2f * fadeU);
                alpha = 0.95f * smoothFade;
            }

            ringSr.color = new Color(1f, 1f, 1f, alpha);
            ringSr.enabled = alpha > 0.004f;
        }

        private void DisableAllStrikeExplosionsAndFlightRings()
        {
            DisarmStrikeFlightSonicTracking();
            for (int i = 0; i < HandStrikeExplosionPoolSize; i++)
            {
                handExplosionActive[i] = false;
                handExplosionElapsed[i] = 0f;
                if (handCoreStarburstRenderers[i] != null) handCoreStarburstRenderers[i].enabled = false;
                if (handSmokeRingRenderers[i] != null) handSmokeRingRenderers[i].enabled = false;
            }
            for (int i = 0; i < FlightSonicRingPoolSize; i++)
            {
                flightSonicRingActive[i] = false;
                flightSonicRingElapsed[i] = 0f;
                if (flightSonicRingRenderers[i] != null) flightSonicRingRenderers[i].enabled = false;
            }
        }

        private static void DestroyOwned(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
