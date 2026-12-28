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

        private static AudioClip sCachedStereoArenaBgmClip;
        private static readonly AudioClip[] sSneakerSqueakClips = new AudioClip[4];
        private static float[] sFastArenaSineLut;
        private const int FastArenaSineLutSize = 4096;
        private const int FastArenaSineLutMask = FastArenaSineLutSize - 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstanceOnDomainReload()
        {
            Instance = null;
            sCachedStereoArenaBgmClip = null;
            for (int i = 0; i < sSneakerSqueakClips.Length; i++) sSneakerSqueakClips[i] = null;
        }

        // Verified against MyGame/Source/Config/Match/MatchRuleConfig.h. Used only to avoid
        // emitting a landing cue for the native max-touch terminal branch.
        private const int NativeMaxTouchesPerTeam = 3;
        private const int NativeCharactersPerSide = 3;
        private const int ImpactParticleCount = 5;
        private const int GroundExplosionSpikeParticleCount = 7;
        private const int GroundImpactAccentSparkCount = 2;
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
        private const float GroundSonicWaveStartRadius = 0.65f;
        private const float SingleBoomRingVideoTargetMaxRadius = 3.60f;
        private const float BoomJumpRingStartRadius = 1.20f;
        private const float BoomJumpRingMaxRadius = 9.20f / 3f;
        public const float BoomJumpMinJumpStat = 170.0f;
        private const float BoomJumpMinJumpStatThreshold = 169.99f;
        private const float DefaultFallbackCharacterJumpStat = 100.0f;
        private const float BoomJumpRingDuration = 0.30f;
        private const float GroundSonicWaveStagger = 0.09f;
        private const float GroundSonicWaveSingleLifetime = 0.40f;
        private const int GroundSonicWaveCount = 3;
        private const int ActiveSingleBoomRingCount = 1;
        private const float GroundEllipseAspectY = 0.36f;
        public const float GroundTiltBaseAngleDeg = 1.5f;
        public const float GroundTiltBaseSpeedKmh = 96.0f;
        private const float LegacyGroundTiltBaseSpeedKmhThreshold = 95.0f;
        public const float DefaultMaxGroundTiltAngleDeg = 2.5f;
        private const float MinGroundTiltMaxAngleDeg = 0.5f;
        private const float MaxGroundTiltMaxAngleDeg = 2.5f;
        private const float CameraTiltActiveEpsilonDeg = 0.0001f;
        private const float BackgroundEdgeSafetyMarginMeters = 0.04f;
        private const float DefaultGroundTiltAngleDeg = 2.5f;
        private const float DefaultGroundTiltPercent = DefaultGroundTiltAngleDeg / 90.0f;
        private const float DefaultGroundTiltDuration = 0.14f;
        private const float GroundTiltHoldPlateauFraction = 0.25f;
        private const float GroundExplosionStartScale = 0.85f;
        private const float GroundExplosionEndScale = 2.40f;
        private const float GroundFloorGlowStartScale = 0.80f;
        private const float GroundVStreakStartScale = 0.95f;
        private const float GroundVStreakEndScale = 2.20f;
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
        public const string SimSpeedPopupLeftPillText = "SPEED";
        public const string SimSpeedPopupRightPillText = "CONTACT";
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
        private const float GroundRingStartScale = 4.56f;
        private const float GroundRingEndScale = 18.24f;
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
        private const float DefaultAttackServeBaseA = -42.0f;
        private const float DefaultAttackServeMaxA = -23.0f;
        private const float DefaultAttackServeBaseC = 590.0f;
        private const float DefaultAttackServeMaxC = 860.0f;
        private const float PreviousAttackServeMaxC = 736.4667f;
        private const float LegacyAttackServeMaxC = 595.0f;
        private const float DefaultAttackServeTotalStep = 54.0f;
        private const float DefaultAttackServeTossV0 = 46.5f;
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
        private const float DefaultFlightSonicRingMinSpeedKmh = 108.0f;
        private const float LegacyFlightSonicRingMinSpeedKmhThreshold = 115.0f;
        private const bool DefaultEnableSecondFlightSonicRing = false;
        public const float DefaultFlightSonicRingDurationSeconds = 0.40f;
        public const float DefaultFlightSonicRingMinorStartScale = 0.42f;
        public const float DefaultFlightSonicRingMinorEndScale = 0.82f;
        public const float DefaultFlightSonicRingMajorStartScale = 1.50f;
        public const float DefaultFlightSonicRingMajorEndScale = 2.88f;
        public const float DefaultSecondFlightSonicRingScaleMultiplier = 0.85f;

        // Stylized The Spike Cross Impact Smoke Puff Pool (Mid-Air Spike Vapor + Floor Impact Dust)
        public const int ImpactSmokePuffPoolSize = 36;
        private const int ImpactSmokePuffTextureSize = 128;
        public const int SpikeLightMidAirSmokePuffCount = 5;
        public const int SpikeMediumMidAirSmokePuffCount = 7;
        public const int SpikeStrongMidAirSmokePuffCount = 9;
        public const float SpikeLightSmokeScaleMultiplier = 0.80f;
        public const float SpikeMediumSmokeScaleMultiplier = 1.00f;
        public const float SpikeStrongSmokeScaleMultiplier = 1.35f;
        public const float HeavyFloorImpactSmokeSpeedThresholdKmh = 75.0f;

        // T-09: 3-Tier Spike Sensory Escalation (Light < Medium < Strong)
        public const float SpikeLightTrailWidthMultiplier = 0.85f;
        public const float SpikeMediumTrailWidthMultiplier = 1.00f;
        public const float SpikeStrongTrailWidthMultiplier = 1.28f;
        public const int SpikeLightMidAirSparkCount = 4;
        public const int SpikeMediumMidAirSparkCount = 7;
        public const int SpikeStrongMidAirSparkCount = 11;
        public const float SpikeLightStarburstScaleMultiplier = 0.72f;
        public const float SpikeMediumStarburstScaleMultiplier = 1.00f;
        public const float SpikeStrongStarburstScaleMultiplier = 1.45f;
        private const float Tier3DualFlightSonicRingMaxDist2Units = 3.85f;

        // T-13: Presentation-Only Power Climax on Airborne Touch SpikeStrong (when slowMoFramesRemaining == 0)
        public const float PowerClimaxFlashDurationSeconds = 0.14f;
        private const float PowerClimaxFlashStartScale = 0.52f;
        private const float PowerClimaxFlashEndScale = 2.35f;

        // T-16: 1-Beat Spike Screen Punch, Ball Squash & Stretch, 2-Frame Anime Impact Flash, Guard-Break, Whiff & Secondary Bounces
        public const float SpikeBallStretchDurationSeconds = 0.085f;
        public const float FloorBallSquashDurationSeconds = 0.060f;
        public const float AnimeImpactFlashDurationSeconds = 0.045f;
        private const float AnimeImpactFlashPeakScale = 1.68f;
        private const int MaxSecondaryDeadBallBounces = 3;
        private const float DeadBallAirborneResetHeightAboveFloorPx = 8.0f;
        private const float DeadBallBounceContactHeightAboveFloorPx = 1.5f;
        private const float GuardBreakStaminaThresholdPercent = 65.0f;
        private const int GuardBreakSmokePuffCount = 6;
        private const int GuardBreakWarningSparkCount = 8;
        private const int NormalJumpTakeoffDustPuffCount = 4;

        // T-15a: Pooled Court Dust, Net Cord Spark & Match Victory Confetti
        public const int LandingDustPuffCount = 5;
        public const int SlideDustPuffCount = 8;
        public const int NetCordSparkParticleCount = 10;
        public const int VictoryConfettiParticleCount = 40;
        private const int SoftPuffParticleTextureSize = 64;

        // Spike Assist 2-Phase Shrinking Sweet-Spot Target Ring (The Spike Cross cue) constants
        public const string SpikeAssistTargetRingRootName = "P04_SpikeAssistTargetRingRoot";
        public const string SpikeAssistInnerRingName = "TargetInnerRing";
        public const string SpikeAssistOuterRingName = "TargetOuterShrinkingRing";
        public const string SpikeAssistGuideRingName = "JumpTimingGuideRing";
        private const int SpikeAssistRingTextureSize = 128;
        private const float SpikeAssistTargetRingWorldZ = -0.25f;
        private const float SpikeAssistInnerRingWorldScale = 0.44f; // 0.86f ring centerline * 0.44f = ~0.378m diameter framing 0.36m ball
        private const float SpikeAssistOuterMaxScaleMultiplier = 3.25f;
        private const float SpikeAssistOuterOverflowMaxAddition = 0.25f;
        private const float SpikeAssistJumpGuideScaleMultiplier = 1.75f;
        private const float SpikeAssistMinBallSpeedSim = 0.05f;
        private const float SpikeAssistSimMinY = 265.0f;
        private const float SpikeAssistSimMinXLeft = 10.0f;
        private const float SpikeAssistSimNetX = 1370.0f;
        private const float SpikeAssistFallbackCharWidthSim = 40.0f;
        private const float SpikeAssistFallbackCharHeightSim = 160.0f;
        private const float SpikeAssistFallbackBallHalfSim = 14.4f;
        private const float SpikeAssistMaxJumpHeightAt200Px = 320.0f;
        private const float SpikeAssistMaxRefJumpStat = 200.0f;
        private const float SpikeAssistMinJumpStat = 100.0f;
        private const float SpikeAssistBaseJumpStat = 170.0f;
        private const float SpikeAssistStaminaMinJumpMultiplier = 0.75f;
        private const float SpikeAssistMinSpikeHeightRatio = 0.80f;
        private const float SpikeAssistTargetJumpRatio = 1.00f;
        private const float SpikeAssistMinBelowShoulderPx = 58.0f;
        private const float SpikeAssistSpikeHeightPercentChange = 56.0f;
        private const float SpikeAssistSweetDxPx = 60.0f;
        private const float SpikeAssistSweetDyPx = 26.0f;
        private const float SpikeAssistPhase2MinCenterSimX = SpikeAssistSimMinXLeft + 30.0f; // 40.0f
        private const float SpikeAssistPhase2MaxCenterSimX = SpikeAssistSimNetX + 12.0f;     // 1382.0f
        private const float SpikeAssistPhase1MinCenterSimX = SpikeAssistSimMinXLeft;         // 10.0f
        private const float SpikeAssistPhase1MaxCenterSimX = 1365.0f;
        private const float SpikeAssistPhase1StandingHandRatio = 0.55f;
        private const float SpikeAssistMinDisplayTicksRemaining = -2.5f;
        private const float SpikeAssistPhase2MaxValidTicks = 110.0f;
        private const float SpikeAssistPhase2MaxPreviewTicks = 75.0f;
        private const float SpikeAssistPhase1MaxValidTicks = 75.0f;
        private const float SpikeAssistPhase1MaxPreviewTicks = 55.0f;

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
        [SerializeField, HideInInspector] private bool migratedGroundBoom4xScale;
        [SerializeField, Min(0.08f)] private float groundSonicWaveDuration = 0.24f;
        [SerializeField, Range(0.05f, 0.85f)] private float groundSonicWavePeakAlpha = 0.35f;
        [SerializeField, Range(0f, 100f)] private float slowMoTriggerChancePercent = 100f;
        [SerializeField, Min(0.1f)] private float groundTiltBaseAngleDeg = GroundTiltBaseAngleDeg;
        [SerializeField, Min(1.0f)] private float groundTiltBaseSpeedKmh = GroundTiltBaseSpeedKmh;
        [SerializeField, Range(0f, 4f)] private float maxGroundTiltAngleDegrees = DefaultMaxGroundTiltAngleDeg;
        [SerializeField, Range(0f, 0.50f)] private float jumpSpikeGroundTiltPercent = DefaultGroundTiltPercent;
        [SerializeField, Min(0.05f)] private float jumpSpikeGroundTiltDuration = DefaultGroundTiltDuration;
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
        [SerializeField, Range(0f, 1f)] private float setVolume = 0.26f;
        [SerializeField, Range(0f, 1f)] private float serveVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float tossVolume = 0.24f;
        [SerializeField, Range(0f, 1f)] private float netHitVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float groundImpactVolume = 0.56f;
        [SerializeField, Range(0f, 1f)] private float landVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float slideVolume = 0.30f;
        [SerializeField, Range(0f, 1f)] private float whistleVolume = 0.26f;
        [SerializeField, Range(0f, 1f)] private float pointCheerVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float matchEndFanfareVolume = 0.48f;
        [SerializeField, Range(0f, 1f)] private float hudButtonTickVolume = 0.20f;
        [SerializeField, Range(0f, 2f)] private float jumpSqueakBoomVolume = 1.0f;
        [SerializeField, Range(0f, 1f)] private float normalJumpTakeoffVolume = 0.52f;
        [SerializeField, Range(0f, 1f)] private float guardBreakShankVolume = 0.56f;
        [SerializeField, Range(0f, 1f)] private float spikeWhiffVolume = 0.48f;
        [SerializeField, Range(0f, 1f)] private float slowMoDropVolume = 0.62f;
        [SerializeField, Min(1)] private int fallbackExhibitionTargetScore = 12;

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

        [Header("Spike Assist 2-Phase Shrinking Target Ring")]
        [Tooltip("Display The Spike Cross-style 2-phase shrinking target ring (Phase 1 incoming receive + Phase 2 high-ball spike sweet spot) when Spike Assist is enabled.")]
        [SerializeField] private bool enableSpikeAssistTargetRing = true;

        private const string BoomJumpResourcePath = "Audio/BoomJump";
        private const string BoomJumpRelativeWavPath = "/Resources/Audio/BoomJump.wav";
        private const float BoomJumpPlaybackVolumeScale = 0.60f;
        public const float MaxBoomJumpFinalGain = 0.90f;
        public const float MaxSfxFinalGain = 0.92f;
        public const float MaxProceduralClipPeak = 0.85f;
        public const float PolyphonicPitchVariationRange = 0.05f;
        public const float ArenaBgmCrossfadeSeconds = 0.045f;
        private const int SfxSynthesisSampleRate = 44100;
        private const float ArenaBgmMasterGain = 0.22f;
        private const int SfxPolyphonyChannelCount = 8;
        private const float NetCollisionProximitySimPx = 56.0f;
        private const ulong MinTicksBetweenTossSfx = 8ul;
        private const ulong MinTicksBetweenNetHitSfx = 10ul;
        private const ulong MinTicksBetweenLandSfx = 6ul;
        private const ulong MinTicksBetweenSlideSfx = 10ul;
        private const float MaxCharacterTeleportStepForLandSimPx = 120.0f;
        private const float OpeningWhistleMinRealtimeInterval = 3.0f;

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
            new Vector2(-1f, -1f),
            new Vector2(-1f, 1f),
            new Vector2(1f, -1f),
            new Vector2(1f, 1f)
        };
        public static int SimSpeedGuiOutlineOffsetCount => SimSpeedGuiOutlineOffsets.Length;
        private static string[] cachedKmhStrings;
        private bool hasSyncedAttackServeConfigFromCppRam;
        private NativeAttackServeConfig lastSyncedInspectorAttackServeConfig;

        private TrailRenderer trail;
        private ParticleSystem impactParticles;
        private ParticleSystem whiffParticles;
        private GameObject impactObject;
        private AudioSource audioSource;
        private readonly AudioSource[] sfxPolyphonicPool = new AudioSource[SfxPolyphonyChannelCount];
        private readonly bool[] pausedPolyphonicChannels = new bool[SfxPolyphonyChannelCount];
        private int nextPolyphonicChannelCursor;
        private uint sfxPitchRngState = 0x9E3779B9u;
        private AudioSource bgmAudioSource;
        private bool isAudioPausedByTimeScale;
        private bool wasBgmPausedByTimeScale;
        private bool lastSyncedEnableBgm = true;
        private float lastSyncedBgmVolume = 0.80f;
        private bool lastSyncedEnableSfx = true;
        private float lastSyncedSfxMasterVolume = 1.0f;
        private Spike.Meta.SpikeSettingsService subscribedSettingsService;
        private AudioClip spikeClip;
        private AudioClip spikeLightClip;
        private AudioClip spikeMediumClip;
        private AudioClip spikeStrongClip;
        private AudioClip bumpClip;
        private AudioClip setClip;
        private AudioClip serveClip;
        private AudioClip tossClip;
        private AudioClip netHitClip;
        private AudioClip groundClip;
        private AudioClip landClip;
        private AudioClip slideClip;
        private AudioClip whistleClip;
        private AudioClip pointCheerClip;
        private AudioClip matchVictoryClip;
        private AudioClip matchDefeatClip;
        private AudioClip hudButtonTickClip;
        private AudioClip jumpSqueakBoomClip;
        private bool ownsJumpSqueakBoomClip;
        private AudioClip normalJumpTakeoffClip;
        private AudioClip guardBreakShankClip;
        private AudioClip spikeWhiffWhooshClip;
        private AudioClip slowMoDropClip;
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

        // Per-character rarity ball trail cache (14 rarities D-..SS x 4 intensity modes = 56 zero-GC gradients)
        private const int RarityTierCount = 14;
        private const int RarityTrailModesPerTier = 4; // 0=Normal, 1=SpikeLight, 2=SpikeMedium/Serve, 3=SpikeStrong
        private const int TrailGradientRarityBaseId = 100;
        private Gradient[] rarityTrailGradients;
        private int activeTrailOwnerSide; // 0 = Player side (<3), 1 = Opponent side (>=3)
        private string cachedPlayerRarityRaw;
        private int cachedPlayerRarityTierIndex = 4; // Default "C"
        private string cachedOpponentRarityRaw;
        private int cachedOpponentRarityTierIndex = 1; // Default "D"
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
        private Presentation.CameraSystem.CameraFollow cachedMainCameraFollow;
        private bool attemptedLazyCameraFollowLookup;
        private NetView cachedSceneNetView;
        private CourtLineRenderer cachedSceneCourtLineRenderer;
        private readonly Behaviour[] cachedCharacterAnimBinders = new Behaviour[6];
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
        private static bool metaJumpResolverInitialized;
        private static System.Reflection.PropertyInfo cachedMetaServiceInstanceProp;
        private static System.Reflection.MethodInfo cachedMetaActiveCharacterGetter;
        private static System.Reflection.PropertyInfo cachedMetaActiveCharacterProp;
        private static System.Reflection.FieldInfo cachedMetaCharacterJumpField;
        private static System.Reflection.PropertyInfo cachedMetaCharacterJumpProp;
        private static bool targetScoreResolverInitialized;
        private static Func<int> cachedSessionTargetScoreGetter;
        private static System.Reflection.PropertyInfo cachedSessionActiveContextProp;
        private static System.Reflection.FieldInfo cachedContextTargetScoreField;
        private static System.Reflection.PropertyInfo cachedContextTargetScoreProp;
        private static int cachedStaticSessionDefaultTargetScore;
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
        private readonly float[] handExplosionScaleMultipliers = new float[HandStrikeExplosionPoolSize];
        private readonly Color[] handExplosionCoreColors = new Color[HandStrikeExplosionPoolSize];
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
        private bool armSecondFlightSonicRingForCurrentStrike;
        private bool spawnedFlightSonicMilestone1;
        private bool spawnedFlightSonicMilestone2;
        private float flightDistanceTraveled;
        private float strikeInitialBallSpeedAbs;
        private Vector3 strikeOriginWorldPos;
        private Vector3 lastTrackedFlightBallWorldPos;
        private Vector2 lastValidFlightVelDir2D = Vector2.right;
        private Texture2D powerClimaxRingTexture;
        private Sprite powerClimaxRingSprite;
        private Transform powerClimaxRingTransform;
        private SpriteRenderer powerClimaxRingRenderer;
        private float powerClimaxRingElapsed = -1f;
        private Texture2D animeImpactFlashTexture;
        private Sprite animeImpactFlashSprite;
        private Transform animeImpactFlashTransform;
        private SpriteRenderer animeImpactFlashRenderer;
        private float animeImpactFlashElapsed = -1f;
        private float animeImpactFlashScaleMul = 1f;
        private bool isBallSquashStretchActive;
        private float ballSquashStretchElapsed;
        private float ballSquashStretchDuration;
        private Vector2 ballSquashStretchPeakScale = Vector2.one;
        private float ballSquashStretchRotationDeg;
        private Vector2 currentBallSquashStretchScale = Vector2.one;
        private bool deadBallWasAirborneAboveFloor;
        private int deadBallSecondaryBounceCount;
        private int prevSlowMoFramesRemaining;
        private float currentBallSpinAngleDeg;
        private float bgmSidechainDuckTimer;
        private int sneakerSqueakCursor;
        private float lastSneakerSqueakUnscaledTime = -10f;

        private struct ImpactSmokePuffEntry
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector2 position;
            public Vector2 velocity;
            public float drag;
            public float angleDeg;
            public float angularVelocity;
            public float elapsed;
            public float duration;
            public float startScale;
            public float endScale;
            public Color baseColor;
            public bool active;
        }

        private Transform impactSmokePuffPoolRoot;
        private Texture2D impactSmokePuffTexture;
        private Sprite impactSmokePuffSprite;
        private readonly ImpactSmokePuffEntry[] impactSmokePuffs = new ImpactSmokePuffEntry[ImpactSmokePuffPoolSize];
        private int nextImpactSmokePuffCursor;
        private int activeImpactSmokePuffCount;
        private uint impactSmokeDeterministicCounter;
        private Texture2D softPuffParticleTexture;
        private Material softPuffParticleMaterial;
        private ParticleSystem courtDustParticles;
        private ParticleSystem netCordSparkParticles;
        private ParticleSystem victoryConfettiParticles;
        private static readonly int SpikeAssistShaderColorPropId = Shader.PropertyToID("_Color");
        private SpriteRenderer cachedSpikeAssistBallSpriteRenderer;
        private bool hasCachedSpikeAssistBallSpriteRenderer;
        private GameObject spikeAssistTargetRingRootObject;
        private Transform spikeAssistTargetRingRootTransform;
        private Transform spikeAssistInnerRingTransform;
        private SpriteRenderer spikeAssistInnerRingRenderer;
        private Transform spikeAssistOuterRingTransform;
        private SpriteRenderer spikeAssistOuterRingRenderer;
        private Transform spikeAssistGuideRingTransform;
        private SpriteRenderer spikeAssistGuideRingRenderer;
        private MaterialPropertyBlock spikeAssistInnerRingMpb;
        private MaterialPropertyBlock spikeAssistOuterRingMpb;
        private MaterialPropertyBlock spikeAssistGuideRingMpb;
        private Texture2D spikeAssistHollowRingTexture;
        private Sprite spikeAssistHollowRingSprite;
        private Texture2D spikeAssistGuideRingTexture;
        private Sprite spikeAssistGuideRingSprite;
        private bool isSpikeAssistTargetRingVisible;
        private int activeSpikeAssistRingPhase;
        private float currentSpikeAssistOuterToInnerScaleRatio = 1f;
        private Vector2 currentSpikeAssistTargetSimCenter;
        private Vector3 cachedSpikeAssistTargetWorldPos;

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
        private readonly ulong[] lastLandSoundTickByEntity = new ulong[6];
        private readonly ulong[] lastSlideSoundTickByEntity = new ulong[6];
        private ulong lastTossSoundTick;
        private ulong lastNetHitSoundTick;
        private bool playedMatchCompletionAudio;
        private bool playedOpeningWhistleForMatch;
        private float lastOpeningWhistleUnscaledTime = -10f;

        public int GroundImpactEventCount { get; private set; }
        public int GroundImpactSoundCount { get; private set; }
        public int GroundExplosionBurstCount { get; private set; }
        public int ImpactSmokePuffSpawnCount { get; private set; }
        public int ActiveImpactSmokePuffCount => activeImpactSmokePuffCount;
        public int BoomJumpEventCount { get; private set; }
        public int BoomJumpSoundCount { get; private set; }
        public int SpikeSoundCount { get; private set; }
        public int BumpSoundCount { get; private set; }
        public int SetSoundCount { get; private set; }
        public int ServeSoundCount { get; private set; }
        public int TossSoundCount { get; private set; }
        public int NetHitSoundCount { get; private set; }
        public int LandSoundCount { get; private set; }
        public int SlideSoundCount { get; private set; }
        public int WhistleSoundCount { get; private set; }
        public int PointCheerSoundCount { get; private set; }
        public int MatchEndSoundCount { get; private set; }
        public int HudButtonTickSoundCount { get; private set; }
        public int NormalJumpTakeoffSoundCount { get; private set; }
        public int GuardBreakShankCount { get; private set; }
        public int SpikeWhiffSoundCount { get; private set; }
        public int SecondaryGroundBounceCount { get; private set; }
        public int SlowMoDropSoundCount { get; private set; }
        public int AnimeImpactFlashCount { get; private set; }
        public AudioClip LastPlayedSpikeClip { get; private set; }
        public float LastPlayedSfxPitch { get; private set; } = 1f;
        public float LastPlayedSfxFinalGain { get; private set; }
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
        public AudioSource ArenaBgmSource => bgmAudioSource;
        public AudioClip ArenaBgmClip => arenaBgmClip;
        public AudioClip SpikeLightClip => spikeLightClip;
        public AudioClip SpikeMediumClip => spikeMediumClip;
        public AudioClip SpikeStrongClip => spikeStrongClip;
        public AudioClip ServeClip => serveClip;
        public AudioClip TossClip => tossClip;
        public AudioClip SetClip => setClip;
        public AudioClip NetHitClip => netHitClip;
        public AudioClip LandClip => landClip;
        public AudioClip SlideClip => slideClip;
        public AudioClip WhistleClip => whistleClip;
        public AudioClip PointCheerClip => pointCheerClip;
        public AudioClip MatchVictoryClip => matchVictoryClip;
        public AudioClip MatchDefeatClip => matchDefeatClip;
        public AudioClip HudButtonTickClip => hudButtonTickClip;
        public AudioClip NormalJumpTakeoffClip => normalJumpTakeoffClip;
        public AudioClip GuardBreakShankClip => guardBreakShankClip;
        public AudioClip SpikeWhiffWhooshClip => spikeWhiffWhooshClip;
        public AudioClip SlowMoDropClip => slowMoDropClip;
        public bool IsAudioPausedByTimeScale => isAudioPausedByTimeScale;
        public bool HasBoundTable => boundTable != null;
        public bool ProceduralAudioReady =>
            spikeClip != null &&
            spikeLightClip != null &&
            spikeMediumClip != null &&
            spikeStrongClip != null &&
            bumpClip != null &&
            setClip != null &&
            serveClip != null &&
            tossClip != null &&
            netHitClip != null &&
            groundClip != null &&
            landClip != null &&
            slideClip != null &&
            whistleClip != null &&
            pointCheerClip != null &&
            matchVictoryClip != null &&
            matchDefeatClip != null &&
            normalJumpTakeoffClip != null &&
            guardBreakShankClip != null &&
            spikeWhiffWhooshClip != null &&
            slowMoDropClip != null;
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
        public int LastSpikeMidAirSparkCount { get; private set; }
        public float LastHandStarburstScaleMultiplier { get; private set; } = 1f;
        public bool IsSecondFlightSonicRingArmed => armSecondFlightSonicRingForCurrentStrike;
        public int PowerClimaxFlashCount { get; private set; }
        public bool IsPowerClimaxFlashActive => powerClimaxRingElapsed >= 0f && powerClimaxRingElapsed < PowerClimaxFlashDurationSeconds;
        public bool LastBoomJumpVisualSuppressedByBinder { get; private set; }
        public int LandingDustBurstCount { get; private set; }
        public int SlideDustBurstCount { get; private set; }
        public int NetCordSparkBurstCount { get; private set; }
        public int VictoryConfettiBurstCount { get; private set; }
        public ParticleSystem CourtDustParticles => courtDustParticles;
        public ParticleSystem NetCordSparkParticles => netCordSparkParticles;
        public ParticleSystem VictoryConfettiParticles => victoryConfettiParticles;
        public bool EnableSpikeAssistTargetRing
        {
            get => enableSpikeAssistTargetRing;
            set
            {
                enableSpikeAssistTargetRing = value;
                if (!value) HideSpikeAssistTargetRing();
            }
        }
        public Transform SpikeAssistTargetRingRoot => spikeAssistTargetRingRootTransform;
        public bool IsSpikeAssistTargetRingVisible
        {
            get
            {
                if (isSpikeAssistTargetRingVisible && (!enableSpikeAssistTargetRing || !SpikeNativeBridge.GetSpikeAssistEnabled()))
                {
                    HideSpikeAssistTargetRing();
                }
                return isSpikeAssistTargetRingVisible;
            }
        }
        public int ActiveSpikeAssistRingPhase
        {
            get
            {
                if (isSpikeAssistTargetRingVisible && (!enableSpikeAssistTargetRing || !SpikeNativeBridge.GetSpikeAssistEnabled()))
                {
                    HideSpikeAssistTargetRing();
                }
                return activeSpikeAssistRingPhase;
            }
        }
        public float CurrentSpikeAssistOuterToInnerScaleRatio => IsSpikeAssistTargetRingVisible ? currentSpikeAssistOuterToInnerScaleRatio : 1f;
        public Vector2 CurrentSpikeAssistTargetSimCenter => IsSpikeAssistTargetRingVisible ? currentSpikeAssistTargetSimCenter : Vector2.zero;

        public static float GetSpikeTierTrailWidthMultiplier(int spikeTier)
        {
            if (spikeTier == 1) return SpikeLightTrailWidthMultiplier;
            if (spikeTier == 2) return SpikeMediumTrailWidthMultiplier;
            if (spikeTier == 3) return SpikeStrongTrailWidthMultiplier;
            return 1.00f;
        }

        public static int GetSpikeTierMidAirSparkCount(int spikeTier)
        {
            if (spikeTier == 1) return SpikeLightMidAirSparkCount;
            if (spikeTier == 2) return SpikeMediumMidAirSparkCount;
            if (spikeTier == 3) return SpikeStrongMidAirSparkCount;
            return 6;
        }

        public static float GetSpikeTierStarburstScaleMultiplier(int spikeTier)
        {
            if (spikeTier == 1) return SpikeLightStarburstScaleMultiplier;
            if (spikeTier == 2) return SpikeMediumStarburstScaleMultiplier;
            if (spikeTier == 3) return SpikeStrongStarburstScaleMultiplier;
            return 1.00f;
        }

        public float ComputeTieredSpikeTrailWidth(float simBallSpeed, int spikeTier) =>
            ComputeSpikeTrailWidth(simBallSpeed) * GetSpikeTierTrailWidthMultiplier(spikeTier);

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

            Sprite proBall = Resources.Load<Sprite>("Overhaul/Props/volleyball_pro");
            if (proBall != null)
            {
                cachedIronSphereSprite = proBall;
                return cachedIronSphereSprite;
            }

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

        public static bool TryGetActiveBallSquashStretch(out Vector2 scaleMultiplier, out float rotationDeg)
        {
            BallFeedbackPresenter inst = Instance;
            if (inst != null && inst.isBallSquashStretchActive)
            {
                scaleMultiplier = inst.currentBallSquashStretchScale;
                rotationDeg = inst.ballSquashStretchRotationDeg;
                return true;
            }

            scaleMultiplier = Vector2.one;
            rotationDeg = 0f;
            return false;
        }

        public static float GetCurrentBallSpinAngleDeg()
        {
            return Instance != null ? Instance.currentBallSpinAngleDeg : 0f;
        }

        public void NotifyCharacterFootwearFoley(int foleyKind, float worldX, float intensity01 = 0.85f)
        {
            _ = foleyKind;
            _ = worldX;
            if (!Application.isPlaying || !enableSfx || sfxMasterVolume <= 0.0001f) return;
            float now = Time.unscaledTime;
            if (now - lastSneakerSqueakUnscaledTime < 0.085f) return;
            lastSneakerSqueakUnscaledTime = now;

            EnsureSneakerSqueakVariantClips();
            AudioClip clip = sSneakerSqueakClips[sneakerSqueakCursor & 3];
            sneakerSqueakCursor++;
            if (clip != null)
            {
                float gain = Mathf.Clamp01(intensity01) * landVolume * 0.78f;
                PlayPolyphonicSfx(clip, gain, 1.0f, allowPitchVariation: true);
            }
        }

        private static void EnsureFastArenaSineLut()
        {
            if (sFastArenaSineLut != null && sFastArenaSineLut.Length == FastArenaSineLutSize) return;
            sFastArenaSineLut = new float[FastArenaSineLutSize];
            for (int i = 0; i < FastArenaSineLutSize; i++)
            {
                sFastArenaSineLut[i] = Mathf.Sin((i / (float)FastArenaSineLutSize) * Mathf.PI * 2f);
            }
        }

        private static float FastArenaSin01(float phase01)
        {
            int idx = ((int)(phase01 * FastArenaSineLutSize)) & FastArenaSineLutMask;
            return sFastArenaSineLut[idx];
        }

        private static void EnsureSneakerSqueakVariantClips()
        {
            if (sSneakerSqueakClips[0] != null) return;
            EnsureFastArenaSineLut();
            const int sr = 44100;
            float[] baseFreqs = { 2580f, 2840f, 2410f, 3020f };
            float[] durations = { 0.072f, 0.064f, 0.082f, 0.058f };
            for (int v = 0; v < 4; v++)
            {
                int len = Mathf.CeilToInt(durations[v] * sr);
                var buf = new float[len];
                float p1 = 0f, p2 = 0f;
                float invSr = 1f / sr;
                var rng = new System.Random(4400 + v * 97);
                float lp = 0f;
                for (int i = 0; i < len; i++)
                {
                    float u = i / (float)Mathf.Max(1, len - 1);
                    float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 2.4f);
                    float f = baseFreqs[v] * (1f + 0.16f * Mathf.Sin(u * Mathf.PI * 1.5f) - 0.10f * u);
                    p1 += f * invSr; if (p1 >= 1f) p1 -= 1f;
                    p2 += (f * 2.03f) * invSr; if (p2 >= 1f) p2 -= 1f;
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp += (n - lp) * 0.22f;
                    float stickSlip = FastArenaSin01(p1) * 0.66f + FastArenaSin01(p2) * 0.22f + (n - lp) * 0.18f;
                    buf[i] = Mathf.Clamp(stickSlip * env * 0.55f, -0.75f, 0.75f);
                }
                AudioClip c = AudioClip.Create("V35_HardwoodSneakerSqueak_" + v, len, 1, sr, false);
                c.hideFlags = HideFlags.HideAndDontSave;
                c.SetData(buf, 0);
                sSneakerSqueakClips[v] = c;
            }
        }

        private void TriggerBallSquashStretch(Vector2 peakScale, float rotationDeg, float durationSeconds)
        {
            if (durationSeconds <= 0.0001f)
            {
                ClearBallSquashStretch();
                return;
            }

            isBallSquashStretchActive = true;
            ballSquashStretchElapsed = 0f;
            ballSquashStretchDuration = durationSeconds;
            ballSquashStretchPeakScale = peakScale;
            ballSquashStretchRotationDeg = rotationDeg;
            currentBallSquashStretchScale = peakScale;
            SyncBallEntityReaderDeformation();
        }

        private void UpdateBallSquashStretch(float dt)
        {
            if (!isBallSquashStretchActive) return;

            ballSquashStretchElapsed += dt;
            if (ballSquashStretchDuration <= 0.0001f || ballSquashStretchElapsed >= ballSquashStretchDuration)
            {
                ClearBallSquashStretch();
                return;
            }

            float t = Mathf.Clamp01(ballSquashStretchElapsed / ballSquashStretchDuration);
            float inv = 1f - t;
            float cubicEase = inv * inv * inv;
            currentBallSquashStretchScale = Vector2.LerpUnclamped(Vector2.one, ballSquashStretchPeakScale, cubicEase);
            SyncBallEntityReaderDeformation();
        }

        private void ClearBallSquashStretch()
        {
            bool wasActive = isBallSquashStretchActive;
            isBallSquashStretchActive = false;
            ballSquashStretchElapsed = 0f;
            ballSquashStretchDuration = 0f;
            ballSquashStretchPeakScale = Vector2.one;
            ballSquashStretchRotationDeg = 0f;
            currentBallSquashStretchScale = Vector2.one;
            if (wasActive)
            {
                SyncBallEntityReaderDeformation();
            }
        }

        private void SyncBallEntityReaderDeformation()
        {
            if (entityReader == null)
            {
                entityReader = GetComponent<SimulationEntityReader>();
            }
            SimulationDataTable table = boundTable != null ? boundTable : SimulationDataTable.Instance;
            if (entityReader != null && table != null && table.IsInitialized)
            {
                entityReader.ConsumeTableState(table.CurrentTick);
            }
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

        private void UpgradeLegacyAttackServeInspectorFields()
        {
            if (Mathf.Abs(attackServeBaseA - (-13.0f)) < 0.05f &&
                Mathf.Abs(attackServeMaxA - (-9.5f)) < 0.05f &&
                Mathf.Abs(attackServeBaseC - 425.0f) < 0.5f)
            {
                attackServeBaseA = DefaultAttackServeBaseA;
                attackServeMaxA = DefaultAttackServeMaxA;
                attackServeBaseC = DefaultAttackServeBaseC;
                attackServeTotalStep = DefaultAttackServeTotalStep;
                attackServeTossV0 = DefaultAttackServeTossV0;
            }

            if (Mathf.Abs(attackServeMaxC - LegacyAttackServeMaxC) < 0.1f ||
                Mathf.Abs(attackServeMaxC - PreviousAttackServeMaxC) < 0.5f)
            {
                attackServeMaxC = DefaultAttackServeMaxC;
            }
        }

        private void InitializeAndSyncAttackServeConfigWithCppRam()
        {
            UpgradeLegacyAttackServeInspectorFields();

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
            groundSonicWaveMaxRadius = Mathf.Clamp(groundSonicWaveMaxRadius, 0.6f, SingleBoomRingVideoTargetMaxRadius);
            jumpSpikeGroundSonicWaveMaxRadius = Mathf.Clamp(jumpSpikeGroundSonicWaveMaxRadius, 0.6f, SingleBoomRingVideoTargetMaxRadius);
            groundSonicWaveDuration = Mathf.Clamp(groundSonicWaveDuration, 0.10f, 0.24f);
            groundSonicWavePeakAlpha = Mathf.Clamp(groundSonicWavePeakAlpha, 0.05f, 0.35f);
            migratedGroundBoom4xScale = true;
            jumpSpikeGroundTiltPercent = Mathf.Min(jumpSpikeGroundTiltPercent, DefaultGroundTiltPercent);
            jumpSpikeGroundTiltDuration = Mathf.Clamp(jumpSpikeGroundTiltDuration, 0.05f, DefaultGroundTiltDuration);
            groundTiltBaseAngleDeg = Mathf.Min(groundTiltBaseAngleDeg, GroundTiltBaseAngleDeg);
            if (groundTiltBaseSpeedKmh <= 0.01f || groundTiltBaseSpeedKmh >= LegacyGroundTiltBaseSpeedKmhThreshold)
                groundTiltBaseSpeedKmh = GroundTiltBaseSpeedKmh;
            if (flightSonicRingMinSpeedKmh >= LegacyFlightSonicRingMinSpeedKmhThreshold)
                flightSonicRingMinSpeedKmh = DefaultFlightSonicRingMinSpeedKmh;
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
            UpgradeLegacyAttackServeInspectorFields();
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
            attemptedLazyCameraFollowLookup = false;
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
            isAudioPausedByTimeScale = false;
            wasBgmPausedByTimeScale = false;
            ClearBallSquashStretch();
            Array.Clear(pausedPolyphonicChannels, 0, pausedPolyphonicChannels.Length);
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
            if (!ReferenceEquals(spikeClip, spikeMediumClip) &&
                !ReferenceEquals(spikeClip, spikeStrongClip) &&
                !ReferenceEquals(spikeClip, spikeLightClip))
            {
                DestroyOwned(spikeClip);
            }
            DestroyOwned(spikeLightClip);
            DestroyOwned(spikeMediumClip);
            DestroyOwned(spikeStrongClip);
            DestroyOwned(bumpClip);
            DestroyOwned(setClip);
            DestroyOwned(serveClip);
            DestroyOwned(tossClip);
            DestroyOwned(netHitClip);
            DestroyOwned(groundClip);
            DestroyOwned(landClip);
            DestroyOwned(slideClip);
            DestroyOwned(whistleClip);
            DestroyOwned(pointCheerClip);
            DestroyOwned(matchVictoryClip);
            DestroyOwned(matchDefeatClip);
            DestroyOwned(hudButtonTickClip);
            if (ownsJumpSqueakBoomClip)
            {
                DestroyOwned(jumpSqueakBoomClip);
            }
            DestroyOwned(normalJumpTakeoffClip);
            DestroyOwned(guardBreakShankClip);
            DestroyOwned(spikeWhiffWhooshClip);
            DestroyOwned(slowMoDropClip);
            if (arenaBgmClip != null && !ReferenceEquals(arenaBgmClip, sCachedStereoArenaBgmClip))
            {
                DestroyOwned(arenaBgmClip);
            }
            arenaBgmClip = null;
            DestroyOwned(feedbackMaterial);
            DestroyOwned(strikeSpriteMaterial);
            DestroyOwned(handCoreStarburstSprite);
            DestroyOwned(handCoreStarburstTexture);
            DestroyOwned(handCartoonSmokeRingSprite);
            DestroyOwned(handCartoonSmokeRingTexture);
            DestroyOwned(flightSonicRingSprite);
            DestroyOwned(flightSonicRingTexture);
            DestroyOwned(powerClimaxRingSprite);
            DestroyOwned(powerClimaxRingTexture);
            if (animeImpactFlashTransform != null)
            {
                DestroyOwned(animeImpactFlashTransform.gameObject);
            }
            DestroyOwned(animeImpactFlashSprite);
            DestroyOwned(animeImpactFlashTexture);
            DestroyOwned(impactSmokePuffSprite);
            DestroyOwned(impactSmokePuffTexture);
            DestroyOwned(softPuffParticleMaterial);
            DestroyOwned(softPuffParticleTexture);
            DestroyOwned(spikeAssistHollowRingSprite);
            DestroyOwned(spikeAssistHollowRingTexture);
            DestroyOwned(spikeAssistGuideRingSprite);
            DestroyOwned(spikeAssistGuideRingTexture);
            DestroyOwned(spikeAssistTargetRingRootObject);
            DestroyOwned(attackServeTrajectoryRootObject);
            DestroyOwned(strikeExplosionWorldRootObject);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            SyncPauseResumeAudioState();
        }

        public void SyncPauseResumeAudioState()
        {
            bool shouldPause = Time.timeScale <= 0.0001f;
            if (shouldPause)
            {
                if (!isAudioPausedByTimeScale)
                {
                    isAudioPausedByTimeScale = true;
                    wasBgmPausedByTimeScale = bgmAudioSource != null && !IsBgmMuted && arenaBgmVolume > 0.0001f;
                    if (bgmAudioSource != null)
                    {
                        bgmAudioSource.Pause();
                    }

                    for (int i = 0; i < SfxPolyphonyChannelCount; i++)
                    {
                        AudioSource channel = sfxPolyphonicPool[i];
                        if (channel != null && channel.isPlaying)
                        {
                            channel.Pause();
                            pausedPolyphonicChannels[i] = true;
                        }
                        else
                        {
                            pausedPolyphonicChannels[i] = false;
                        }
                    }
                }
                else if (bgmAudioSource != null && bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Pause();
                    wasBgmPausedByTimeScale = true;
                }
                return;
            }

            if (!isAudioPausedByTimeScale)
            {
                return;
            }

            isAudioPausedByTimeScale = false;
            bool bgmMuted = !enableBgm || arenaBgmVolume <= 0.0001f;
            if (bgmAudioSource != null && !bgmMuted && bgmAudioSource.clip != null)
            {
                bgmAudioSource.mute = false;
                bgmAudioSource.volume = Mathf.Clamp01(arenaBgmVolume) * ArenaBgmMasterGain;
                if (wasBgmPausedByTimeScale)
                {
                    bgmAudioSource.UnPause();
                }
                if (Application.isPlaying && !bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Play();
                }
            }
            wasBgmPausedByTimeScale = false;

            bool sfxMuted = !enableSfx || sfxMasterVolume <= 0.0001f;
            for (int i = 0; i < SfxPolyphonyChannelCount; i++)
            {
                if (!pausedPolyphonicChannels[i]) continue;
                pausedPolyphonicChannels[i] = false;
                AudioSource channel = sfxPolyphonicPool[i];
                if (channel != null && !sfxMuted)
                {
                    channel.UnPause();
                }
            }
        }

        public void EnsureProceduralAudioInitializedForTesting()
        {
            if (audioSource == null) CreateAudioSource();
            if (!ProceduralAudioReady) CreatePlaceholderClips();
            if (bgmAudioSource == null || arenaBgmClip == null) CreateArenaAmbience();
        }

        public void EnsureVfxPoolsInitializedForTesting()
        {
            int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
            int baseOrder = trail != null ? trail.sortingOrder : 1;
            EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
        }

        public bool PlayHudActionButtonTick(float volumeOverride = -1f)
        {
            float vol = volumeOverride >= 0f ? volumeOverride : hudButtonTickVolume;
            if (hudButtonTickClip == null && Application.isPlaying)
            {
                CreatePlaceholderClips();
            }
            if (PlayPolyphonicSfx(hudButtonTickClip, vol, 1.0f, allowPitchVariation: true))
            {
                HudButtonTickSoundCount++;
                return true;
            }
            return false;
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

            // Advance continuous action-appropriate visual ball spin & BGM sidechain ducking
            if (!timeScaleZeroPaused && hasPreviousBall)
            {
                bool slowMoNow = boundTable != null && boundTable.SlowMoFramesRemaining > 0;
                float spinDt = renderFrameDt * (slowMoNow ? 0.17f : 1.0f);
                float dirSign = lastActiveSignedBallSpeed >= 0f ? 1f : -1f;
                if (previousBall.stateFrame == 0)
                {
                    currentBallSpinAngleDeg = Mathf.LerpAngle(currentBallSpinAngleDeg, 0f, 1f - Mathf.Exp(-10f * renderFrameDt));
                }
                else if (previousBall.stateFrame > 0)
                {
                    float rollVxMetersPerSec = (previousBall.ballSpeed * SimTicksPerSecond) / CourtGeometry.PixelsPerMeter;
                    float rollDegPerSec = -(rollVxMetersPerSec / 0.18f) * Mathf.Rad2Deg * 0.65f;
                    currentBallSpinAngleDeg = Mathf.Repeat(currentBallSpinAngleDeg + rollDegPerSec * spinDt, 360f);
                }
                else if (activeSpikeTier == 3)
                {
                    currentBallSpinAngleDeg = Mathf.Repeat(currentBallSpinAngleDeg - dirSign * 1360f * spinDt, 360f);
                }
                else if (activeSpikeTier == 2)
                {
                    currentBallSpinAngleDeg = Mathf.Repeat(currentBallSpinAngleDeg - dirSign * 880f * spinDt, 360f);
                }
                else if (activeSpikeTier == 1)
                {
                    currentBallSpinAngleDeg = Mathf.Repeat(currentBallSpinAngleDeg - dirSign * 440f * spinDt, 360f);
                }
                else if (isHighSpeedServeFlight || previousBall.lastAct == ServeActionStatusId)
                {
                    // Float-serve knuckle wobble: low oscillating spin distinct from topspin spikes!
                    float knuckleDegPerSec = Mathf.Sin(Time.time * 8.5f) * 62f;
                    currentBallSpinAngleDeg = Mathf.Repeat(currentBallSpinAngleDeg + knuckleDegPerSec * spinDt, 360f);
                }
                else
                {
                    // Forearm bump / overhead finger set: gentle backspin
                    currentBallSpinAngleDeg = Mathf.Repeat(currentBallSpinAngleDeg + dirSign * 210f * spinDt, 360f);
                }
            }

            if (bgmSidechainDuckTimer > 0f && bgmAudioSource != null && !bgmAudioSource.mute)
            {
                bgmSidechainDuckTimer = Mathf.Max(0f, bgmSidechainDuckTimer - Time.unscaledDeltaTime);
                float duckT = bgmSidechainDuckTimer / 0.26f;
                float duckGain = Mathf.Lerp(1.0f, 0.62f, Mathf.Clamp01(duckT));
                bgmAudioSource.volume = Mathf.Clamp01(arenaBgmVolume) * ArenaBgmMasterGain * duckGain;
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

            if (isBallSquashStretchActive)
            {
                UpdateBallSquashStretch(Time.deltaTime);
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

            if (isSpikeAssistTargetRingVisible)
            {
                if (!enableSpikeAssistTargetRing || !SpikeNativeBridge.GetSpikeAssistEnabled())
                {
                    HideSpikeAssistTargetRing();
                }
                else
                {
                    AnchorSpikeAssistTargetRingRootWorldTransform();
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
            bool serveStartedThisTick = hasPreviousBall && previousBall.stateFrame == 0 && ball.stateFrame == -1;
            bool enteredResetThisTick = !hasPreviousBall || (previousBall.stateFrame != 0 && ball.stateFrame == 0);
            bool serveOrReset = enteredResetThisTick || (previousBall.stateFrame != -1 && ball.stateFrame == -1);
            // Only treat a large step as a teleport when entering/staying in Reset (ball.stateFrame == 0) and step exceeds threshold.
            // Launching out of Reset (0 -> -1) is handled by serveOrReset so high-speed serves keep isHighSpeedServeFlight = true.
            float stepDistanceWorld = hasPreviousBall ? Vector2.Distance(previousAnchor, anchor) : 0f;
            bool teleported = hasPreviousBall &&
                              ball.stateFrame == 0 &&
                              stepDistanceWorld > TrailTeleportThresholdWorld;

            strikeExplosionTriggeredThisTick = false;
            spikeAcceptedThisTick = false;
            bool setPlayedThisTick = false;
            int acceptedTouchEntity = ProcessAcceptedActionSounds(
                boundTable,
                matchBefore.lastTouchEntity,
                ball,
                ballTrajectoryChangedThisTick,
                tick,
                enteredResetThisTick || teleported,
                ref setPlayedThisTick);
            if (acceptedTouchEntity >= 0)
            {
                activeTrailOwnerSide = acceptedTouchEntity >= NativeCharactersPerSide ? 1 : 0;
            }
            else if (match.touchCount > 0u && match.lastTouchEntity >= 0)
            {
                activeTrailOwnerSide = match.lastTouchEntity >= NativeCharactersPerSide ? 1 : 0;
            }
            else if (match.touchCount == 0u)
            {
                activeTrailOwnerSide = match.servingTeam == 1 ? 1 : 0;
            }
            if (!setPlayedThisTick && ballTrajectoryChangedThisTick && ball.stateFrame == -1 &&
                ball.lastAct == (int)SimActionState.Set)
            {
                if (PlayOneShot(setClip, setVolume))
                {
                    SetSoundCount++;
                }
            }
            bool maxTouchEndedThisTick = hasMatchBefore &&
                                         IsSameSideFourthTouch(matchBefore.touchCount,
                                             matchBefore.lastTouchEntity, acceptedTouchEntity);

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

             if (hasPreviousBall && previousBall.stateFrame == -1 && ball.stateFrame == -1 &&
                acceptedTouchEntity < 0 && !frozenSlowMoTick)
            {
                float prevCenterX = previousBall.posX + previousBall.sizeX * 0.5f;
                float currCenterX = ball.posX + ball.sizeX * 0.5f;
                float netX = CourtGeometry.NetX;
                bool nearNetX = Mathf.Abs(currCenterX - netX) <= NetCollisionProximitySimPx ||
                                Mathf.Abs(prevCenterX - netX) <= NetCollisionProximitySimPx ||
                                (Mathf.Min(prevCenterX, currCenterX) <= netX + 24f &&
                                 Mathf.Max(prevCenterX, currCenterX) >= netX - 24f);
                if (nearNetX)
                {
                    float prevSignedSpeed = Mathf.Abs(previousBall.ballSpeed) > 0.0001f
                        ? previousBall.ballSpeed
                        : lastActiveSignedBallSpeed;
                    bool vxFlipped = Mathf.Abs(prevSignedSpeed) > 0.01f &&
                                     Mathf.Abs(ball.ballSpeed) > 0.01f &&
                                     (prevSignedSpeed * ball.ballSpeed < -0.0001f);
                    bool netReboundRedirect = nonTouchMidAirRedirect &&
                                              (vxFlipped || currentBallVelocityDir.y > 0.22f || ball.trajC > previousBall.trajC + 5f);
                    if ((vxFlipped || netReboundRedirect) &&
                        (lastNetHitSoundTick == 0ul || tick >= lastNetHitSoundTick + MinTicksBetweenNetHitSfx))
                    {
                        lastNetHitSoundTick = tick;
                        if (PlayOneShot(netHitClip, netHitVolume))
                        {
                            NetHitSoundCount++;
                        }
                        float netPushDir = Mathf.Abs(prevSignedSpeed) > 0.01f
                            ? Mathf.Sign(prevSignedSpeed)
                            : (ball.ballSpeed >= 0f ? -1f : 1f);
                        EmitNetImpactSparkAndRipple(anchor.y, netPushDir);
                    }
                }
            }

            bool primaryGroundImpactThisTick = hasPreviousBall && IsGroundImpactTransition(previousBall, ball, maxTouchEndedThisTick,
                    CourtGeometry.FloorY);
            if (primaryGroundImpactThisTick)
            {
                isHighSpeedServeFlight = false;
                DisarmStrikeFlightSonicTracking();
                EmitGroundImpact(ball, tick);
            }

            if (!ball.hasBallGameplayState || ball.stateFrame <= 0)
            {
                deadBallWasAirborneAboveFloor = false;
                deadBallSecondaryBounceCount = 0;
            }
            else if (!primaryGroundImpactThisTick)
            {
                float floorSimY = CourtGeometry.FloorY;
                if (ball.posY > floorSimY + DeadBallAirborneResetHeightAboveFloorPx)
                {
                    deadBallWasAirborneAboveFloor = true;
                }
                else if (deadBallWasAirborneAboveFloor && ball.posY <= floorSimY + DeadBallBounceContactHeightAboveFloorPx)
                {
                    deadBallWasAirborneAboveFloor = false;
                    if (deadBallSecondaryBounceCount < MaxSecondaryDeadBallBounces)
                    {
                        deadBallSecondaryBounceCount++;
                        EmitSecondaryDeadBallFloorBounce(ball, deadBallSecondaryBounceCount);
                    }
                }
            }

            int currentSlowMoFrames = boundTable != null ? boundTable.SlowMoFramesRemaining : 0;
            if (prevSlowMoFramesRemaining == 0 && currentSlowMoFrames > 0)
            {
                if (PlayPolyphonicSfx(slowMoDropClip, slowMoDropVolume, 1.0f, allowPitchVariation: false))
                {
                    SlowMoDropSoundCount++;
                }
            }
            prevSlowMoFramesRemaining = currentSlowMoFrames;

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
                // Only defer a post-move trail clear in PlayMode when entering Reset (ball.stateFrame == 0) or teleporting.
                // When launching a serve/spike (stateFrame == -1), clear any stale pending flag and keep emitting immediately from tick 0!
                if (ball.stateFrame == 0 || teleported)
                {
                    pendingTrailClearAfterMove = Application.isPlaying;
                }
                else
                {
                    pendingTrailClearAfterMove = false;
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
                    bool isAttackServeLaunch = wasAttackServePreviewActive ||
                                               (ball.lastAct == (int)SimActionState.Bump && match.touchCount == 0) ||
                                               (serveSimSpeed <= maxAttackServeTossSimSpeed &&
                                                ball.ballSpeed > 0f &&
                                                ball.landingX > 0.01f &&
                                                ball.landingX < CourtGeometry.NetX * 0.85f);
                    if (isAttackServeLaunch)
                    {
                        if (lastTossSoundTick == 0ul || tick >= lastTossSoundTick + MinTicksBetweenTossSfx)
                        {
                            if (PlayOneShot(tossClip, tossVolume))
                            {
                                TossSoundCount++;
                                lastTossSoundTick = tick;
                            }
                        }
                    }
                    else if (serveSimSpeed > 0.01f ||
                             (ServeActionStatusId != -999 && ball.lastAct == ServeActionStatusId))
                    {
                        if (PlayOneShot(serveClip, serveVolume))
                        {
                            ServeSoundCount++;
                        }
                    }

                    if (!strikeExplosionTriggeredThisTick && serveSimSpeed > 0.01f && !isAttackServeLaunch)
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
            UpdateSpikeAssistTargetRingState(boundTable, ball);
            if (!wasAttackServePreviewActive && isAttackServePreviewActive &&
                (lastTossSoundTick == 0ul || tick >= lastTossSoundTick + MinTicksBetweenTossSfx))
            {
                if (PlayOneShot(tossClip, tossVolume))
                {
                    TossSoundCount++;
                    lastTossSoundTick = tick;
                }
            }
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

            if (team0 == 0 && team1 == 0)
            {
                playedMatchCompletionAudio = false;
                if (!playedOpeningWhistleForMatch && table.CurrentTick >= 1 && table.CurrentTick <= 3 &&
                    Application.isPlaying && !Application.isBatchMode && Time.captureFramerate == 0)
                {
                    float nowUnscaled = Time.unscaledTime;
                    if (nowUnscaled - lastOpeningWhistleUnscaledTime >= OpeningWhistleMinRealtimeInterval)
                    {
                        playedOpeningWhistleForMatch = true;
                        lastOpeningWhistleUnscaledTime = nowUnscaled;
                        if (PlayPolyphonicSfx(whistleClip, whistleVolume * 0.82f, 1.0f, allowPitchVariation: false))
                        {
                            WhistleSoundCount++;
                        }
                    }
                }
            }

            if (!hasPreviousScore || table.CurrentTick <= 1 ||
                (team0 == 0 && team1 == 0) ||
                team0 < lastTeam0Score || team1 < lastTeam1Score)
            {
                if (team0 < lastTeam0Score || team1 < lastTeam1Score)
                {
                    playedMatchCompletionAudio = false;
                }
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

                int targetScore = ResolveActiveMatchTargetScore(in match);
                if (!playedMatchCompletionAudio && targetScore > 0 && (team0 >= targetScore || team1 >= targetScore))
                {
                    playedMatchCompletionAudio = true;
                    bool playerVictory = team0 >= targetScore && team0 >= team1;
                    if (playerVictory)
                    {
                        EmitMatchVictoryConfetti();
                    }
                    // In PvE / PvP / Tutorial sessions, SpikeGameplayHudPresenter plays the single authoritative match-end fanfare!
                    // Only emit fallback fanfare here in standalone exhibition tests (MetaMatchMode.None) so zero double-fanfare occurs.
                    if (Spike.Meta.SpikeMetaSession.Mode == Spike.Meta.MetaMatchMode.None)
                    {
                        AudioClip resultClip = playerVictory ? matchVictoryClip : matchDefeatClip;
                        if (PlayPolyphonicSfx(resultClip, matchEndFanfareVolume, 1.0f, allowPitchVariation: false))
                        {
                            MatchEndSoundCount++;
                        }
                    }
                }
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
            if (PlayPolyphonicSfx(whistleClip, whistleVolume, 1.0f, allowPitchVariation: false))
            {
                WhistleSoundCount++;
            }
            if (PlayPolyphonicSfx(pointCheerClip, pointCheerVolume, 1.0f, allowPitchVariation: false))
            {
                PointCheerSoundCount++;
            }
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
            float charHeightWorld = character.hasSize ? Mathf.Max(0f, SimulationEntityReader.ToWorldLength(character.sizeY)) : 0f;
            bool withinCurrentProximity = true;
            if (character.hasPosition && ball.hasPosition)
            {
                Vector3 ballWorld = SimulationEntityReader.AnchorWorld(ball);
                Vector2 closestOnBody = new Vector2(
                    charWorld.x,
                    Mathf.Clamp(ballWorld.y, charWorld.y, charWorld.y + charHeightWorld));
                withinCurrentProximity = Vector2.Distance(closestOnBody, (Vector2)ballWorld) <= SpikeContactMaxDistanceWorld;
            }
            bool withinPreviousProximity = false;
            if (hasPreviousBall && character.hasPosition && previousBall.hasPosition)
            {
                Vector3 prevBallWorld = SimulationEntityReader.AnchorWorld(previousBall);
                Vector2 closestOnBodyPrev = new Vector2(
                    charWorld.x,
                    Mathf.Clamp(prevBallWorld.y, charWorld.y, charWorld.y + charHeightWorld));
                withinPreviousProximity = Vector2.Distance(closestOnBodyPrev, (Vector2)prevBallWorld) <= SpikeContactMaxDistanceWorld;
            }
            bool withinContactProximity = withinCurrentProximity || withinPreviousProximity;
            if (ballTrajectoryChangedThisTick)
                return withinContactProximity;

            if (hasPreviousBall && (Mathf.Abs(ball.ballSpeed) > 0.001f || Mathf.Abs(previousBall.ballSpeed) > 0.001f))
                return false;

            return withinContactProximity;
        }

        private int ProcessAcceptedActionSounds(
            SimulationDataTable table,
            int previousLastTouchEntity,
            SimulationEntityRecord currentBall,
            bool ballTrajectoryChangedThisTick,
            ulong tick,
            bool suppressFloorTransitionCues,
            ref bool setPlayedThisTick)
        {
            int acceptedTouchEntity = -1;
            for (int entityId = 0; entityId < previousCharacters.Length; entityId++)
            {
                if (!table.TryGetEntity((uint)entityId, out SimulationEntityRecord character))
                {
                    hasPreviousCharacters[entityId] = false;
                    continue;
                }

                bool hasPrevChar = hasPreviousCharacters[entityId];
                SimulationEntityRecord prevChar = previousCharacters[entityId];
                bool started = IsAcceptedActionStart(prevChar, character, hasPrevChar);

                // Detect character jump takeoff from the court floor -> emit Single Boom Jump Ring + Sneaker Shoe Squeak & Boom Jump SFX
                if (hasPrevChar && prevChar.hasPosition && character.hasPosition)
                {
                    float floorBaseline = CourtGeometry.FloorY;
                    bool wasOnFloor = prevChar.posY <= floorBaseline + 2.5f;
                    bool tookOffAirborne = character.posY > floorBaseline + 3.0f &&
                                           (character.posY - prevChar.posY) > 1.2f;
                    if (wasOnFloor && tookOffAirborne)
                    {
                        EmitCharacterBoomJump(character);
                    }

                    // Landing (isGrounded: 0 -> 1) without horizontal rally-reset snap
                    if (!suppressFloorTransitionCues && !prevChar.isGrounded && character.isGrounded)
                    {
                        float stepX = Mathf.Abs(character.posX - prevChar.posX);
                        if (stepX <= MaxCharacterTeleportStepForLandSimPx &&
                            (lastLandSoundTickByEntity[entityId] == 0ul ||
                             tick >= lastLandSoundTickByEntity[entityId] + MinTicksBetweenLandSfx))
                        {
                            lastLandSoundTickByEntity[entityId] = tick;
                            if (PlayOneShot(landClip, landVolume))
                            {
                                LandSoundCount++;
                            }
                            EmitCharacterLandingDust(character);
                        }
                    }
                }

                if (hasPrevChar)
                {
                    if (character.animId == SimAnimId.Slide && prevChar.animId != SimAnimId.Slide)
                    {
                        if (lastSlideSoundTickByEntity[entityId] == 0ul ||
                            tick >= lastSlideSoundTickByEntity[entityId] + MinTicksBetweenSlideSfx)
                        {
                            lastSlideSoundTickByEntity[entityId] = tick;
                            if (PlayOneShot(slideClip, slideVolume))
                            {
                                SlideSoundCount++;
                            }
                            EmitCharacterSlideDust(character, prevChar);
                        }
                    }

                    if (character.animId == SimAnimId.Toss && prevChar.animId != SimAnimId.Toss)
                    {
                        if (lastTossSoundTick == 0ul || tick >= lastTossSoundTick + MinTicksBetweenTossSfx)
                        {
                            if (PlayOneShot(tossClip, tossVolume))
                            {
                                TossSoundCount++;
                                lastTossSoundTick = tick;
                            }
                        }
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
                            ApplyRarityTrailForOwner(entityId >= NativeCharactersPerSide ? 1 : 0, 0);
                            bool isLowStaminaBump = table != null &&
                                                    table.GetCharacterStaminaPercent(entityId) < GuardBreakStaminaThresholdPercent;
                            bool isShankLanding = currentBall.landingX < CourtGeometry.Left9mX ||
                                                  currentBall.landingX > CourtGeometry.Right9mX;
                            if (isLowStaminaBump && isShankLanding)
                            {
                                AudioClip shankClip = guardBreakShankClip != null ? guardBreakShankClip : bumpClip;
                                if (PlayPolyphonicSfx(shankClip, guardBreakShankVolume, 1.0f, allowPitchVariation: true))
                                {
                                    BumpSoundCount++;
                                    bumpSoundCountsByEntity[entityId]++;
                                }
                                GuardBreakShankCount++;
                                EmitGuardBreakShatterVfx(character, currentBall);
                            }
                            else if (PlayOneShot(bumpClip, bumpVolume))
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
                            ApplyRarityTrailForOwner(entityId >= NativeCharactersPerSide ? 1 : 0, 0);
                            if (PlayOneShot(setClip, setVolume))
                            {
                                SetSoundCount++;
                                setPlayedThisTick = true;
                            }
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
                            AudioClip tierSpikeClip = state == SimActionState.SpikeLight
                                ? (spikeLightClip != null ? spikeLightClip : spikeClip)
                                : (state == SimActionState.SpikeMedium
                                    ? (spikeMediumClip != null ? spikeMediumClip : spikeClip)
                                    : (spikeStrongClip != null ? spikeStrongClip : spikeClip));
                            float tierSpikeVolume = state == SimActionState.SpikeLight
                                ? spikeVolume * 0.88f
                                : (state == SimActionState.SpikeMedium ? spikeVolume : spikeVolume * 1.18f);
                            LastPlayedSpikeClip = tierSpikeClip;
                            if (PlayOneShot(tierSpikeClip, tierSpikeVolume))
                            {
                                SpikeSoundCount++;
                                spikeSoundCountsByEntity[entityId]++;
                            }
                            spikeAcceptedThisTick = true;
                            isHighSpeedServeFlight = false;
                            activeTrailOwnerSide = entityId >= NativeCharactersPerSide ? 1 : 0;
                            ApplySpikeTierTrail(state);
                            EmitSpikeShockwave(character, currentBall, state);
                            if (entityId < NativeCharactersPerSide &&
                                (state == SimActionState.SpikeStrong || state == SimActionState.Spike))
                            {
                                TriggerStrongSpikeMobileHaptic();
                            }
                        }
                        else
                        {
                            spikeWhiffed = true;
                            EmitMissedSpikeCue(character);
                            float whiffPitch = state == SimActionState.SpikeLight
                                ? 1.08f
                                : (state == SimActionState.SpikeMedium ? 1.00f : 0.92f);
                            if (PlayPolyphonicSfx(spikeWhiffWhooshClip, spikeWhiffVolume * 0.5f, whiffPitch, allowPitchVariation: true))
                            {
                                SpikeWhiffSoundCount++;
                            }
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

        private static float ResolveCharacterJumpStat(uint entityId)
        {
            if (SpikeNativeBridge.TryGetCharacterStats(entityId, out _, out _, out _, out float jumpStat) &&
                jumpStat > 0.01f)
            {
                return jumpStat;
            }

            if (entityId == 0u && TryResolveMetaActivePlayerJumpStat(out float metaJumpStat) && metaJumpStat > 0.01f)
            {
                return metaJumpStat;
            }

            return DefaultFallbackCharacterJumpStat;
        }

        private static bool TryResolveMetaActivePlayerJumpStat(out float jumpStat)
        {
            jumpStat = 0f;
            if (!metaJumpResolverInitialized)
            {
                metaJumpResolverInitialized = true;
                Type serviceType = typeof(Spike.Meta.SpikeMetaDataService);
                const System.Reflection.BindingFlags staticFlags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
                const System.Reflection.BindingFlags instFlags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
                cachedMetaServiceInstanceProp = serviceType.GetProperty("Instance", staticFlags) ??
                                                serviceType.GetProperty("Current", staticFlags);

                string[] methodCandidates =
                {
                    "GetActivePlayerEffectiveStats",
                    "GetActiveCharacterEffectiveStats",
                    "GetActivePlayerStats",
                    "GetActiveCharacterStats",
                    "GetSelectedCharacterStats",
                    "GetActivePlayerCharacter",
                    "GetActiveCharacter",
                    "GetSelectedCharacter",
                    "GetActiveSpiker"
                };
                for (int i = 0; i < methodCandidates.Length; i++)
                {
                    System.Reflection.MethodInfo m = serviceType.GetMethod(methodCandidates[i], instFlags, null, Type.EmptyTypes, null);
                    if (m != null && m.ReturnType != typeof(void))
                    {
                        cachedMetaActiveCharacterGetter = m;
                        break;
                    }
                }

                if (cachedMetaActiveCharacterGetter == null)
                {
                    string[] propCandidates = { "ActiveCharacter", "SelectedCharacter", "ActivePlayer", "ActiveSpiker" };
                    for (int i = 0; i < propCandidates.Length; i++)
                    {
                        System.Reflection.PropertyInfo p = serviceType.GetProperty(propCandidates[i], instFlags);
                        if (p != null)
                        {
                            cachedMetaActiveCharacterProp = p;
                            break;
                        }
                    }
                }
            }

            if (cachedMetaServiceInstanceProp == null) return false;
            object serviceInstance = cachedMetaServiceInstanceProp.GetValue(null);
            if (serviceInstance == null) return false;

            object charOrStats = cachedMetaActiveCharacterGetter != null
                ? cachedMetaActiveCharacterGetter.Invoke(serviceInstance, null)
                : (cachedMetaActiveCharacterProp != null ? cachedMetaActiveCharacterProp.GetValue(serviceInstance) : null);
            if (charOrStats == null) return false;

            if (cachedMetaCharacterJumpField == null && cachedMetaCharacterJumpProp == null)
            {
                Type targetType = charOrStats.GetType();
                const System.Reflection.BindingFlags memberFlags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
                string[] jumpNames = { "jump", "Jump", "effectiveJump", "EffectiveJump", "jumpStat", "JumpStat" };
                for (int i = 0; i < jumpNames.Length; i++)
                {
                    cachedMetaCharacterJumpField = targetType.GetField(jumpNames[i], memberFlags);
                    if (cachedMetaCharacterJumpField != null) break;
                    cachedMetaCharacterJumpProp = targetType.GetProperty(jumpNames[i], memberFlags);
                    if (cachedMetaCharacterJumpProp != null) break;
                }
            }

            object rawVal = cachedMetaCharacterJumpField != null
                ? cachedMetaCharacterJumpField.GetValue(charOrStats)
                : (cachedMetaCharacterJumpProp != null ? cachedMetaCharacterJumpProp.GetValue(charOrStats) : null);
            if (rawVal is float fVal)
            {
                jumpStat = fVal;
                return jumpStat > 0.01f;
            }
            if (rawVal is int iVal)
            {
                jumpStat = iVal;
                return jumpStat > 0.01f;
            }
            return false;
        }

        private void EmitCharacterBoomJump(SimulationEntityRecord character)
        {
            float jumpStat = ResolveCharacterJumpStat(character.entityId);
            if (jumpStat < BoomJumpMinJumpStatThreshold)
            {
                EmitCharacterNormalJumpTakeoff(character);
                return;
            }

            Vector3 charAnchor = SimulationEntityReader.AnchorWorld(character);
            boomJumpWorldPos = new Vector3(charAnchor.x, CourtGeometry.ToWorldY(CourtGeometry.FloorY) + 0.02f, 0f);
            BoomJumpEventCount++;
            float boomGain = Mathf.Clamp(jumpSqueakBoomVolume * BoomJumpPlaybackVolumeScale, 0f, MaxBoomJumpFinalGain);
            if (PlayPolyphonicSfx(jumpSqueakBoomClip, boomGain))
            {
                BoomJumpSoundCount++;
            }

            uint eid = character.entityId;
            Behaviour animBinder = eid < (uint)cachedCharacterAnimBinders.Length ? cachedCharacterAnimBinders[eid] : null;
            bool suppressVisualRing = animBinder != null && animBinder.isActiveAndEnabled;
            LastBoomJumpVisualSuppressedByBinder = suppressVisualRing;
            if (suppressVisualRing)
            {
                boomJumpRingTimer = 0f;
                if (boomJumpRingRenderer != null) boomJumpRingRenderer.enabled = false;
                return;
            }

            boomJumpRingTimer = BoomJumpRingDuration;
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
                ApplyRarityTrailForOwner(activeTrailOwnerSide, 1);
            }
            else if (state == SimActionState.SpikeMedium)
            {
                activeSpikeTier = 2;
                ApplyRarityTrailForOwner(activeTrailOwnerSide, 2);
            }
            else
            {
                activeSpikeTier = 3;
                ApplyRarityTrailForOwner(activeTrailOwnerSide, 3);
            }
        }

        private void ApplyRarityTrailForOwner(int ownerSide, int intensityMode)
        {
            int clampedMode = Mathf.Clamp(intensityMode, 0, RarityTrailModesPerTier - 1);
            int rarityIdx = ResolveActiveRarityTierIndex(ownerSide);
            if (rarityTrailGradients != null)
            {
                int slot = rarityIdx * RarityTrailModesPerTier + clampedMode;
                if (slot >= 0 && slot < rarityTrailGradients.Length && rarityTrailGradients[slot] != null)
                {
                    ApplyTrailGradientIfChanged(TrailGradientRarityBaseId + slot, rarityTrailGradients[slot]);
                    return;
                }
            }

            // Fallback if rarity cache not initialized yet
            if (clampedMode == 1) ApplyTrailGradientIfChanged(TrailGradientSpikeLightId, spikeLightTrailGradient);
            else if (clampedMode == 2) ApplyTrailGradientIfChanged(TrailGradientSpikeMediumId, spikeMediumTrailGradient);
            else if (clampedMode == 3) ApplyTrailGradientIfChanged(TrailGradientSpikeStrongId, spikeStrongTrailGradient);
            else ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
        }

        private int ResolveActiveRarityTierIndex(int ownerSide)
        {
            if (ownerSide == 0)
            {
                string raw = Spike.Meta.SpikeMetaSession.IsMetaMatchActive
                    ? Spike.Meta.SpikeMetaSession.PlayerRarity
                    : (Spike.Meta.SpikeMetaDataService.HasInstance
                        ? Spike.Meta.SpikeMetaDataService.Instance.GetEquippedBaseCharacter()?.rarity
                        : Spike.Meta.SpikeMetaSession.PlayerRarity);
                if (!ReferenceEquals(raw, cachedPlayerRarityRaw))
                {
                    cachedPlayerRarityRaw = raw;
                    cachedPlayerRarityTierIndex = MapRarityCodeToTierIndex(raw);
                }
                return cachedPlayerRarityTierIndex;
            }
            else
            {
                string raw = Spike.Meta.SpikeMetaSession.OpponentRarity;
                if (!ReferenceEquals(raw, cachedOpponentRarityRaw))
                {
                    cachedOpponentRarityRaw = raw;
                    cachedOpponentRarityTierIndex = MapRarityCodeToTierIndex(raw);
                }
                return cachedOpponentRarityTierIndex;
            }
        }

        private static int MapRarityCodeToTierIndex(string rarity)
        {
            if (string.IsNullOrWhiteSpace(rarity)) return 4; // "C"
            string r = rarity.Trim().ToUpperInvariant();
            switch (r)
            {
                case "D-": return 0;
                case "D": return 1;
                case "D+": return 2;
                case "C-": return 3;
                case "C": return 4;
                case "C+": return 5;
                case "B-": return 6;
                case "B": return 7;
                case "B+": return 8;
                case "A-": return 9;
                case "A": return 10;
                case "A+": return 11;
                case "S": return 12;
                case "SS": return 13;
                default:
                    if (r.StartsWith("SS", StringComparison.Ordinal)) return 13;
                    if (r.StartsWith("S", StringComparison.Ordinal)) return 12;
                    if (r.StartsWith("A", StringComparison.Ordinal)) return 10;
                    if (r.StartsWith("B", StringComparison.Ordinal)) return 7;
                    if (r.StartsWith("C", StringComparison.Ordinal)) return 4;
                    return 1;
            }
        }

        private static Gradient[] BuildAllRarityTrailGradients()
        {
            string[] codes =
            {
                "D-", "D", "D+",
                "C-", "C", "C+",
                "B-", "B", "B+",
                "A-", "A", "A+",
                "S", "SS"
            };
            var result = new Gradient[RarityTierCount * RarityTrailModesPerTier];
            for (int r = 0; r < RarityTierCount; r++)
            {
                Color baseCol = Spike.UI.Meta.SpikeMetaVisualFactory.ResolveRarityColor(null, codes[r]);
                // Slightly boost saturation/value for trail readability against court floors
                Color.RGBToHSV(baseCol, out float h, out float s, out float v);
                Color vividCol = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.12f), Mathf.Clamp01(Mathf.Max(v, 0.68f) * 1.08f));
                Color tailCol = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.18f), Mathf.Clamp01(v * 0.82f));

                for (int mode = 0; mode < RarityTrailModesPerTier; mode++)
                {
                    float coreWhiteMix = mode == 0 ? 0.52f : (mode == 1 ? 0.60f : (mode == 2 ? 0.42f : 0.72f));
                    float headAlpha = mode == 0 ? 0.68f : (mode == 1 ? 0.76f : (mode == 2 ? 0.88f : 0.98f));
                    float midAlpha = mode == 0 ? 0.36f : (mode == 1 ? 0.46f : (mode == 2 ? 0.62f : 0.78f));

                    Color headCol = Color.Lerp(vividCol, Color.white, coreWhiteMix);
                    var g = new Gradient();
                    g.SetKeys(
                        new[]
                        {
                            new GradientColorKey(headCol, 0.0f),
                            new GradientColorKey(vividCol, mode == 3 ? 0.22f : 0.32f),
                            new GradientColorKey(tailCol, 1.0f)
                        },
                        new[]
                        {
                            new GradientAlphaKey(headAlpha, 0.0f),
                            new GradientAlphaKey(midAlpha, 0.52f),
                            new GradientAlphaKey(0.0f, 1.0f)
                        });
                    result[r * RarityTrailModesPerTier + mode] = g;
                }
            }
            return result;
        }

        private static void TriggerStrongSpikeMobileHaptic()
        {
            if (!Application.isPlaying || Application.isBatchMode) return;
            if (Spike.Meta.SpikeSettingsService.Instance != null &&
                !Spike.Meta.SpikeSettingsService.Instance.Current.enableHaptics)
            {
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var window = activity?.Call<AndroidJavaObject>("getWindow"))
                using (var decorView = window?.Call<AndroidJavaObject>("getDecorView"))
                {
                    // HapticFeedbackConstants.LONG_PRESS = 0 (requires zero Android manifest permissions)
                    decorView?.Call<bool>("performHapticFeedback", 0);
                }
            }
            catch (Exception)
            {
                // Ignore safely on devices without haptic actuator
            }
#endif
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

            // Direct synchronous trail width in C++ Sim speed units modulated cleanly by 3-tier Spike sensory scale,
            // capped to <= 1.04x ball diameter (0.372m on 0.36m ball) so the ribbon never swallows the ball silhouette!
            float rawComputedWidth = ComputeTieredSpikeTrailWidth(simSpeed, activeSpikeTier);
            float maxReadableCap = activeSpikeTier >= 3 ? 0.372f
                                 : (activeSpikeTier == 2 ? 0.285f
                                 : (activeSpikeTier == 1 ? 0.200f : 0.145f));
            float computedWidth = Mathf.Min(rawComputedWidth, maxReadableCap);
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
                ApplyRarityTrailForOwner(activeTrailOwnerSide, activeSpikeTier);
            }
            else if (isHighSpeedServeFlight && simSpeed >= HighSpeedConnectingThresholdSim)
            {
                baseTrailTime = Mathf.Max(0.05f, fastTrailDuration);
                ApplyRarityTrailForOwner(activeTrailOwnerSide, 2);
            }
            else
            {
                float lowSpeedT = Mathf.Clamp01(simSpeed / HighSpeedConnectingThresholdSim);
                float minLowTime = Mathf.Max(0.05f, slowTrailDuration);
                float maxLowTime = Mathf.Max(minLowTime, fastTrailDuration * 0.72f);
                baseTrailTime = Mathf.Lerp(minLowTime, maxLowTime, lowSpeedT);
                ApplyRarityTrailForOwner(activeTrailOwnerSide, 0);
            }

            float activeTrailTime = Mathf.Min(MaxActiveRallyTrailTime, baseTrailTime + pausedTrailLifetimeExtension);
            if (ball.stateFrame > 0)
            {
                activeTrailTime = Mathf.Min(activeTrailTime, 0.16f);
            }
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

            // 1-Beat subtle directional camera punch strictly on real Spike ball contact (never on whiffs)
            float punchIntensity = activeSpikeTier == 1 ? 0.48f : (activeSpikeTier == 2 ? 0.75f : 1.00f);
            GetCachedCameraFollow()?.TriggerSpikeHitScreenPunch(new Vector2(initialFlashDir.x, initialFlashDir.y), punchIntensity);

            // Velocity-aligned ball stretch on Spike contact (decaying back to 1x1 over 0.085s via cubic 1-t ease)
            Vector2 spikePeakStretch = activeSpikeTier == 1
                ? new Vector2(1.20f, 0.84f)
                : (activeSpikeTier == 2 ? new Vector2(1.26f, 0.79f) : new Vector2(1.34f, 0.74f));
            float spikeStretchAngleDeg = Mathf.Atan2(initialFlashDir.y, initialFlashDir.x) * Mathf.Rad2Deg;
            TriggerBallSquashStretch(spikePeakStretch, spikeStretchAngleDeg, SpikeBallStretchDurationSeconds);

            // 2-Frame high-contrast dark-rimmed anime impact flash on Tier 3 SpikeStrong/Spike (1.0x) and Tier 2 SpikeMedium (0.65x)
            if (activeSpikeTier >= 2)
            {
                float flashScaleMul = activeSpikeTier >= 3 ? 1.00f : 0.65f;
                TriggerAnimeImpactFlash(burstPos + initialFlashDir * 0.06f, spikeStretchAngleDeg, flashScaleMul);
                if (activeSpikeTier >= 3)
                {
                    bgmSidechainDuckTimer = 0.26f;
                }
            }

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
            if (state == SimActionState.Spike ||
                state == SimActionState.SpikeLight ||
                state == SimActionState.SpikeMedium ||
                state == SimActionState.SpikeStrong)
            {
                EmitMidAirSpikeSmokePuffs(burstPos, initialFlashDir, state);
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

            // T-13: Presentation-only Power Climax when an airborne Touch SpikeStrong connects while C++ slow-mo is 0
            bool isCharacterAirborne = !character.isGrounded || character.airborneState != SimAirborneState.Grounded;
            bool isCppSlowMoInactive = boundTable == null || boundTable.SlowMoFramesRemaining <= 0;
            if (state == SimActionState.SpikeStrong && isCharacterAirborne && isCppSlowMoInactive)
            {
                TriggerPowerClimaxPresentation(burstPos);
            }

            UpdateOverlayVisuals(0f);

            int sparkCount = GetSpikeTierMidAirSparkCount(activeSpikeTier);
            LastSpikeMidAirSparkCount = sparkCount;
            if (impactParticles == null) return;
            // Tiered directional sparks along the spike streak (Tier 1: 4 Ice-Cyan/Silver, Tier 2: 7 Solar-Gold, Tier 3: 11 Crimson-Amber)
            Color primarySparkCol;
            Color secondarySparkCol;
            if (activeSpikeTier == 1)
            {
                primarySparkCol = new Color(0.404f, 0.910f, 0.976f, 0.94f); // #67E8F9
                secondarySparkCol = new Color(0.878f, 0.969f, 0.980f, 0.84f); // #E0F7FA
            }
            else if (activeSpikeTier == 2)
            {
                primarySparkCol = new Color(0.984f, 0.749f, 0.141f, 0.94f); // #FBBF24
                secondarySparkCol = new Color(0.996f, 0.941f, 0.541f, 0.86f); // #FEF08A
            }
            else
            {
                primarySparkCol = new Color(1.000f, 0.302f, 0.180f, 0.96f); // #FF4D2E
                secondarySparkCol = new Color(0.992f, 0.878f, 0.278f, 0.90f); // #FDE047
            }

            Vector3 streakDir = new Vector3(spikeDirectionSign * 0.82f, -0.57f, 0f).normalized;
            Vector3 perpDir = new Vector3(-streakDir.y, streakDir.x, 0f);
            float tierSpeedScale = activeSpikeTier == 1 ? 0.82f : (activeSpikeTier == 3 ? 1.24f : 1.00f);
            float tierSizeScale = activeSpikeTier == 1 ? 0.85f : (activeSpikeTier == 3 ? 1.20f : 1.00f);
            impactParticles.Play(true);
            int denom = Mathf.Max(1, sparkCount - 1);
            for (int i = 0; i < sparkCount; i++)
            {
                float t = i / (float)denom;
                float side = (i % 2 == 0 ? 1f : -1f) * 0.08f;
                var emit = new ParticleSystem.EmitParams
                {
                    position = burstPos + streakDir * (t * 0.30f) + perpDir * side,
                    velocity = streakDir * (Mathf.Lerp(0.95f, 2.25f, t) * tierSpeedScale) + perpDir * (side * 1.5f),
                    startLifetime = activeSpikeTier == 3 ? 0.26f : 0.22f,
                    startSize = ((i % 2 == 0) ? 0.15f : 0.11f) * tierSizeScale,
                    startColor = (i % 2 == 0) ? primarySparkCol : secondarySparkCol
                };
                impactParticles.Emit(emit, 1);
            }
        }

        private void EmitGroundImpact(SimulationEntityRecord ball, ulong tick)
        {
            Vector3 center = SimulationEntityReader.AnchorWorld(ball);
            Vector3 contact = new Vector3(center.x, CourtGeometry.ToWorldY(CourtGeometry.FloorY), center.z);
            LastImpactWorldPosition = contact;
            deadBallWasAirborneAboveFloor = false;
            deadBallSecondaryBounceCount = 0;

            // Auto-migrate legacy serialized low thresholds so weak hits never trigger supersonic rings or stadium tilt
            if (flightSonicRingMinSpeedKmh < 85f) flightSonicRingMinSpeedKmh = DefaultFlightSonicRingMinSpeedKmh;
            if (groundTiltBaseSpeedKmh < 80f) groundTiltBaseSpeedKmh = GroundTiltBaseSpeedKmh;

            float speedKmhEst = LastSpikeDisplayedPathSpeedKmh > 0.01f
                ? LastSpikeDisplayedPathSpeedKmh
                : Mathf.Abs(ball.ballSpeed) * SimPxPerTickToKmh;
            float floorIntensity01 = Mathf.Clamp01((speedKmhEst - 38f) / 82f);

            // Scale floor shockwave radius proportionally to impact velocity (subtle dust ring on 25 km/h tips vs full 3.6m boom on 120 km/h spikes!)
            bool isJumpSpikeOrSpikeLanding = activeSpikeTier > 0 || hadSlowMoDuringCurrentFlight;
            Vector2 floorPeakSquash = Vector2.Lerp(new Vector2(1.08f, 0.93f), new Vector2(1.26f, 0.76f), floorIntensity01);
            TriggerBallSquashStretch(floorPeakSquash, 0f, FloorBallSquashDurationSeconds);
            float fullMaxRadius = Mathf.Max(groundSonicWaveMaxRadius, jumpSpikeGroundSonicWaveMaxRadius);
            activeGroundSonicMaxRadius = Mathf.Lerp(0.82f, fullMaxRadius, isJumpSpikeOrSpikeLanding ? Mathf.Max(0.35f, floorIntensity01) : floorIntensity01 * 0.55f);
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
            EmitFloorImpactSmokePuffs(contact, isJumpSpikeOrSpikeLanding, speedKmhForTilt);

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
                // A compact second accent layer makes each floor contact readable without enlarging the boom.
                for (int i = 0; i < GroundImpactAccentSparkCount; i++)
                {
                    float angle = (i + 0.5f) * Mathf.PI / GroundImpactAccentSparkCount;
                    float side = (i & 1) == 0 ? 1f : -1f;
                    var accent = new ParticleSystem.EmitParams
                    {
                        position = contact + new Vector3(side * 0.07f, 0.04f, 0f),
                        velocity = new Vector3(side * Mathf.Cos(angle) * 1.7f, 0.5f + Mathf.Sin(angle) * 0.9f, 0f),
                        startLifetime = 0.16f,
                        startSize = 0.12f,
                        startColor = (i & 1) == 0
                            ? new Color(1f, 0.84f, 0.28f, 0.85f)
                            : new Color(0.72f, 0.96f, 1f, 0.78f)
                    };
                    impactParticles.Emit(accent, 1);
                }
            }

            float scaledFloorGain = groundImpactVolume * Mathf.Lerp(0.42f, 1.0f, Mathf.Clamp01((LastGroundTiltImpactSpeedKmh - 32f) / 88f));
            bool soundPlayed = PlayOneShot(groundClip, scaledFloorGain);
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
            rarityTrailGradients = BuildAllRarityTrailGradients();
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

            Transform existingWhiff = transform.Find("P04_WhiffMotes");
            GameObject whiffObject = existingWhiff != null ? existingWhiff.gameObject : new GameObject("P04_WhiffMotes");
            whiffObject.transform.SetParent(transform, false);
            whiffParticles = whiffObject.GetComponent<ParticleSystem>();
            if (whiffParticles == null) whiffParticles = whiffObject.AddComponent<ParticleSystem>();
            whiffParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var whiffMain = whiffParticles.main;
            whiffMain.duration = 0.13f;
            whiffMain.loop = false;
            whiffMain.playOnAwake = false;
            whiffMain.simulationSpace = ParticleSystemSimulationSpace.World;
            whiffMain.maxParticles = 3;
            whiffMain.startLifetime = 0.11f;
            whiffMain.startSpeed = 0f;
            whiffMain.startSize = 0.07f;
            whiffMain.gravityModifier = 0f;
            var whiffEmission = whiffParticles.emission;
            whiffEmission.enabled = false;
            var whiffShape = whiffParticles.shape;
            whiffShape.enabled = false;
            var whiffRenderer = whiffParticles.GetComponent<ParticleSystemRenderer>();
            whiffRenderer.sortingLayerID = renderer.sortingLayerID;
            whiffRenderer.sortingOrder = renderer.sortingOrder;
            if (feedbackMaterial != null) whiffRenderer.sharedMaterial = feedbackMaterial;
        }

        private void EmitMissedSpikeCue(in SimulationEntityRecord character)
        {
            if (Presentation.V3.V3AthleteAnimator.HasActiveWorldIndicators) return;
            if (whiffParticles == null) return;
            float sign = character.facingDirection >= 0 ? 1f : -1f;
            Vector3 hand = SimulationEntityReader.AnchorWorld(character);
            hand.x += sign * CourtGeometry.ToWorldLength(character.sizeX * 0.60f);
            hand.y += CourtGeometry.ToWorldLength(character.sizeY * 0.72f);
            whiffParticles.Play(true);
            for (int i = 0; i < 3; i++)
            {
                var mote = new ParticleSystem.EmitParams
                {
                    position = hand + new Vector3(sign * i * 0.035f, (i - 1) * 0.045f, 0f),
                    velocity = new Vector3(sign * (0.45f + i * 0.12f), (i - 1) * 0.18f, 0f),
                    startLifetime = 0.11f,
                    startSize = 0.07f,
                    startColor = new Color(1f, 1f, 1f, 0.34f)
                };
                whiffParticles.Emit(mote, 1);
            }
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
                if (sCachedStereoArenaBgmClip == null)
                {
                    EnsureFastArenaSineLut();
                    // V3.5 Studio 44.1 kHz Stereo 4-Section Progressive Sports Arena BGM + Gymnasium Crowd Bed:
                    // 160 beats (40 bars) at 152 BPM = 63.1579s seamless stereo loop (100% original procedural provenance!).
                    // Section A (Bars 0..9): Focused Rally Pulse & Stereo Crowd Murmur
                    // Section B (Bars 10..19): Driving 16th-Note Octave Bass & Crispy Backbeat
                    // Section C (Bars 20..27): Mid-Match Tension Arpeggio Breakdown (kick breath, wide stereo pad)
                    // Section D (Bars 28..39): Full Championship Chorus Anthem + Octave Harmony Lead
                    const int sampleRate = 44100;
                    const float bpm = 152.0f;
                    const float beatPeriod = 60.0f / bpm;
                    const float eighthPeriod = beatPeriod * 0.5f;
                    const float sixteenthPeriod = beatPeriod * 0.25f;
                    const float duration = beatPeriod * 160.0f; // 63.1579 seconds!
                    int frames = Mathf.CeilToInt(duration * sampleRate);
                    int crossfadeFrames = Mathf.Clamp(Mathf.RoundToInt(ArenaBgmCrossfadeSeconds * sampleRate), 256, 4096);
                    int rawFrames = frames + crossfadeFrames + 8;
                    var rawStereo = new float[rawFrames * 2];

                    float[] bassRoots = { 82.41f, 65.41f, 73.42f, 61.74f, 82.41f, 98.00f, 73.42f, 110.00f };
                    float[] leadSectionB =
                    {
                        329.63f, 392.00f, 493.88f, 587.33f, 493.88f, 392.00f, 329.63f, 392.00f,
                        261.63f, 329.63f, 392.00f, 523.25f, 493.88f, 392.00f, 329.63f, 293.66f,
                        293.66f, 369.99f, 440.00f, 587.33f, 523.25f, 440.00f, 369.99f, 440.00f,
                        246.94f, 329.63f, 392.00f, 493.88f, 587.33f, 493.88f, 392.00f, 369.99f
                    };
                    float[] leadSectionD =
                    {
                        659.25f, 587.33f, 493.88f, 659.25f, 783.99f, 659.25f, 587.33f, 493.88f,
                        523.25f, 659.25f, 783.99f, 880.00f, 783.99f, 659.25f, 523.25f, 493.88f,
                        587.33f, 659.25f, 739.99f, 880.00f, 783.99f, 659.25f, 587.33f, 493.88f,
                        493.88f, 587.33f, 659.25f, 783.99f, 880.00f, 783.99f, 659.25f, 587.33f
                    };

                    uint rng = 0x1520BEEFu;
                    float hatLp = 0f, crowdLpL = 0f, crowdLpR = 0f;
                    float invSr = 1f / sampleRate;

                    for (int i = 0; i < rawFrames; i++)
                    {
                        float t = i * invSr;
                        int beatIndex = (int)(t / beatPeriod);
                        int barIndex = (beatIndex >> 2) % 40;
                        int section = barIndex < 10 ? 0 : (barIndex < 20 ? 1 : (barIndex < 28 ? 2 : 3));
                        int chordSlot = (barIndex >> 1) & 7;
                        int eighthIndex = ((int)(t / eighthPeriod)) & 31;
                        int sixteenthIndex = (int)(t / sixteenthPeriod);
                        float beatLocal = t - beatIndex * beatPeriod;
                        float eighthLocal = t - ((int)(t / eighthPeriod)) * eighthPeriod;
                        float sixteenthLocal = t - sixteenthIndex * sixteenthPeriod;

                        // Fast xorshift noise for percussion & stereo gymnasium crowd bed
                        rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                        float n1 = ((rng & 0xFFFFu) / 32768f) - 1f;
                        float n2 = (((rng >> 16) & 0xFFFFu) / 32768f) - 1f;
                        hatLp += (n1 - hatLp) * 0.34f;
                        crowdLpL += (n1 - crowdLpL) * 0.018f;
                        crowdLpR += (n2 - crowdLpR) * 0.018f;
                        float crowdSwell = 0.032f + 0.016f * FastArenaSin01(t * 0.08f);

                        // 1. Kick & Snare (Section C breakdown drops kick on odd bars for dynamic breath!)
                        float kick = 0f;
                        if (section != 2 || (barIndex & 1) == 0 && (beatIndex & 3) == 0)
                        {
                            float kickEnv = Mathf.Exp(-beatLocal * 21f);
                            float kickFreq = Mathf.Lerp(144f, 48f, Mathf.Clamp01(beatLocal * 17f));
                            kick = FastArenaSin01(kickFreq * beatLocal) * kickEnv * (section == 3 ? 0.50f : 0.42f);
                        }

                        float snare = 0f;
                        if (section != 0 && (beatIndex & 1) == 1 && section != 2)
                        {
                            float snEnv = Mathf.Exp(-beatLocal * 26f);
                            snare = ((n1 - hatLp) * 0.22f + FastArenaSin01(192f * beatLocal) * 0.14f) * snEnv;
                        }

                        float hatGain = section == 0 ? 0.045f : (section == 3 ? 0.095f : 0.070f);
                        float hat = (n1 - hatLp) * Mathf.Exp(-sixteenthLocal * 58f) * ((sixteenthIndex & 1) == 1 ? hatGain : hatGain * 0.5f);

                        // 2. Rolling Octave Bassline
                        float bassRoot = bassRoots[chordSlot];
                        float bassMul = (section == 2) ? 1.0f : ((sixteenthIndex & 3) == 2 ? 2.0f : ((sixteenthIndex & 3) == 3 ? 1.5f : 1.0f));
                        float bassHz = bassRoot * bassMul;
                        float bassEnv = section == 2 ? 0.65f : Mathf.Exp(-sixteenthLocal * 10.2f);
                        float bass = (FastArenaSin01(bassHz * t) + 0.38f * FastArenaSin01(bassHz * 2f * t)) * bassEnv * 0.30f;

                        // 3. Stereo Warm Pad + Section-Evolving Lead Melody
                        float padHz = bassRoot * 4f;
                        float padL = (FastArenaSin01(padHz * t) + 0.5f * FastArenaSin01(padHz * 1.498f * t)) * 0.09f;
                        float padR = (FastArenaSin01(padHz * t + 0.12f) + 0.5f * FastArenaSin01(padHz * 1.498f * t + 0.21f)) * 0.09f;

                        float leadL = 0f, leadR = 0f;
                        if (section == 1 || section == 3)
                        {
                            float leadHz = section == 3 ? leadSectionD[eighthIndex] : leadSectionB[eighthIndex];
                            float lEnv = Mathf.Exp(-eighthLocal * (section == 3 ? 5.4f : 7.0f));
                            float lCore = (FastArenaSin01(leadHz * t) + 0.34f * FastArenaSin01(leadHz * 2f * t)) * lEnv * (section == 3 ? 0.22f : 0.17f);
                            float pan = 0.5f + 0.24f * FastArenaSin01(t * 0.35f);
                            leadL = lCore * (1.2f - pan * 0.4f);
                            leadR = lCore * (0.8f + pan * 0.4f);
                        }
                        else if (section == 2)
                        {
                            // Tension breakdown crystalline arpeggio
                            float arpHz = leadSectionB[(sixteenthIndex * 3) & 31] * 1.0f;
                            float aEnv = Mathf.Exp(-sixteenthLocal * 14f);
                            float arp = FastArenaSin01(arpHz * t) * aEnv * 0.14f;
                            leadL = (sixteenthIndex & 1) == 0 ? arp : arp * 0.45f;
                            leadR = (sixteenthIndex & 1) == 1 ? arp : arp * 0.45f;
                        }

                        float center = kick + snare + bass;
                        float outL = (center + hat * 0.85f + padL + leadL + crowdLpL * crowdSwell) * 0.68f;
                        float outR = (center + hat * 1.15f + padR + leadR + crowdLpR * crowdSwell) * 0.68f;
                        rawStereo[i * 2] = Mathf.Clamp(outL, -MaxProceduralClipPeak, MaxProceduralClipPeak);
                        rawStereo[i * 2 + 1] = Mathf.Clamp(outR, -MaxProceduralClipPeak, MaxProceduralClipPeak);
                    }

                    var finalStereo = new float[frames * 2];
                    int steadyFrames = frames - crossfadeFrames;
                    int anchor = crossfadeFrames;
                    Array.Copy(rawStereo, anchor * 2, finalStereo, 0, steadyFrames * 2);
                    for (int k = 0; k < crossfadeFrames; k++)
                    {
                        float u = (k + 1) / (float)(crossfadeFrames + 1);
                        float w = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * u);
                        int tailIdx = (anchor + steadyFrames + k) * 2;
                        int headIdx = (anchor - crossfadeFrames + k) * 2;
                        int dstIdx = (steadyFrames + k) * 2;
                        finalStereo[dstIdx] = Mathf.Clamp((1f - w) * rawStereo[tailIdx] + w * rawStereo[headIdx], -MaxProceduralClipPeak, MaxProceduralClipPeak);
                        finalStereo[dstIdx + 1] = Mathf.Clamp((1f - w) * rawStereo[tailIdx + 1] + w * rawStereo[headIdx + 1], -MaxProceduralClipPeak, MaxProceduralClipPeak);
                    }

                    sCachedStereoArenaBgmClip = AudioClip.Create("P04_ChampionshipStereoArenaBgm", frames, 2, sampleRate, false);
                    sCachedStereoArenaBgmClip.hideFlags = HideFlags.HideAndDontSave;
                    sCachedStereoArenaBgmClip.SetData(finalStereo, 0);
                }
                arenaBgmClip = sCachedStereoArenaBgmClip;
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
                if (Time.timeScale <= 0.0001f || isAudioPausedByTimeScale)
                {
                    if (bgmAudioSource.isPlaying)
                    {
                        bgmAudioSource.Pause();
                    }
                    wasBgmPausedByTimeScale = true;
                    return;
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
            spikeLightClip = CreateSpikeLightClip("P04_SpikeLight_Snap");
            spikeMediumClip = CreateSpikeMediumClip("P04_SpikeMedium_Strike");
            spikeStrongClip = CreateSpikeStrongClip("P04_SpikeStrong_Slam");
            spikeClip = spikeMediumClip;
            bumpClip = CreateProceduralClip("P04 Armored Bump Deflect", 0.08f, 380f, 220f, 0.09f);
            setClip = CreateSetCushionClip("P04_Set_FingerCushion");
            serveClip = CreateServeSlapClip("P04_Serve_PalmSlap");
            tossClip = CreateTossWhooshPopClip("P04_Toss_AirPop");
            netHitClip = CreateNetCordImpactClip("P04_Net_CordImpact");
            groundClip = CreateVideoStyleGroundSlamClip("P04 Heavy Iron Ground Impact");
            landClip = CreateShoeLandingClip("P04_Character_Landing");
            slideClip = CreateCourtSlideClip("P04_Character_Slide");
            whistleClip = CreateRefereeWhistleClip("P04_Referee_Whistle");
            pointCheerClip = CreatePointCheerClip("P04_Arena_PointCheer");
            matchVictoryClip = CreateMatchVictoryFanfareClip("P04_Match_Victory");
            matchDefeatClip = CreateMatchDefeatResolveClip("P04_Match_Defeat");
            hudButtonTickClip = CreateHudButtonTickClip("P04_HudButton_Tick");
            jumpSqueakBoomClip = LoadOrCreateBoomJumpClip("BoomJump");
            normalJumpTakeoffClip = CreateNormalJumpTakeoffClip("P04_Character_NormalJumpTakeoff");
            guardBreakShankClip = CreateGuardBreakShankClip("P04_Stamina_GuardBreakShank");
            spikeWhiffWhooshClip = CreateSpikeWhiffWhooshClip("P04_Spike_WhiffWhoosh");
            slowMoDropClip = CreateSlowMoSubBassDropClip("P04_SlowMo_SubBassDrop");
        }

        private static AudioClip CreateNormalJumpTakeoffClip(string clipName)
        {
            // ~0.095s crisp rubber sneaker court-squeak chirp (1.7kHz -> 2.4kHz) mixed with warm wood-floor push-off thud (140Hz -> 70Hz)
            const float duration = 0.095f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7411);
            float squeakPhase = 0f;
            float thudPhase = 0f;
            float lpNoise = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;

                float squeak = 0f;
                if (t < 0.062f)
                {
                    float st = t / 0.062f;
                    float chirpFreq = Mathf.Lerp(1700f, 2400f, Mathf.Sin(st * Mathf.PI * 0.85f));
                    squeakPhase += 2f * Mathf.PI * chirpFreq * invRate;
                    float chirpEnv = Mathf.Sin(st * Mathf.PI) * Mathf.Exp(-st * 1.15f);
                    squeak = (Mathf.Sin(squeakPhase) * 0.76f + Mathf.Sin(squeakPhase * 2.0f) * 0.24f) * chirpEnv * 0.34f;
                }

                float thudFreq = Mathf.Lerp(140f, 70f, Mathf.Clamp01(t / 0.078f));
                thudPhase += 2f * Mathf.PI * thudFreq * invRate;
                float thudEnv = Mathf.Exp(-t * 28f);
                float woodThud = (Mathf.Sin(thudPhase) * 0.82f + Mathf.Sin(thudPhase * 1.85f) * 0.18f) * thudEnv * 0.64f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (raw - lpNoise) * 0.26f;
                float soleScuff = (raw - lpNoise) * Mathf.Exp(-t * 58f) * 0.18f;

                samples[i] = squeak + woodThud + soleScuff;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.74f);
        }

        private static AudioClip CreateGuardBreakShankClip(string clipName)
        {
            // ~0.19s punchy low-mid impact crack + metallic/glassy guard-shatter overtone (920Hz -> 310Hz) + heavy sub-thud
            const float duration = 0.19f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7523);
            float subPhase = 0f;
            float shatterPhaseA = 0f;
            float shatterPhaseB = 0f;
            float lpNoise = 0f;
            float bpNoise = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;

                float subFreq = Mathf.Lerp(195f, 64f, Mathf.Clamp01(t / 0.11f));
                subPhase += 2f * Mathf.PI * subFreq * invRate;
                float subThud = Mathf.Sin(subPhase) * Mathf.Exp(-t * 17f) * 0.72f;

                float shFreqA = Mathf.Lerp(920f, 310f, Mathf.Clamp01(t / 0.145f));
                float shFreqB = shFreqA * 1.618f;
                shatterPhaseA += 2f * Mathf.PI * shFreqA * invRate;
                shatterPhaseB += 2f * Mathf.PI * shFreqB * invRate;
                float shatterEnv = Mathf.Exp(-t * 21f);
                float shatterOvertone = (Mathf.Sin(shatterPhaseA) * 0.62f +
                                         Mathf.Sin(shatterPhaseB) * 0.38f +
                                         Mathf.Sin(shatterPhaseA * 2.73f) * 0.24f) * shatterEnv * 0.56f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (raw - lpNoise) * 0.22f;
                bpNoise += ((raw - lpNoise) - bpNoise) * 0.48f;
                float crackBurst = bpNoise * Mathf.Exp(-t * 48f) * 0.66f;

                samples[i] = (float)Math.Tanh((subThud + shatterOvertone + crackBurst) * 1.45f);
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.82f);
        }

        private static AudioClip CreateSpikeWhiffWhooshClip(string clipName)
        {
            // ~0.095s smooth band-limited air-cut whoosh envelope sweeping 650Hz -> 240Hz
            const float duration = 0.095f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7639);
            float tonePhase = 0f;
            float lpLow = 0f;
            float lpHigh = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float u = Mathf.Clamp01(t / duration);
                float whooshEnv = Mathf.Sin(u * Mathf.PI) * Mathf.Pow(1f - u * 0.45f, 1.3f);

                float sweepHz = Mathf.Lerp(650f, 240f, u * u * (3f - 2f * u));
                tonePhase += 2f * Mathf.PI * sweepHz * invRate;
                float airBody = Mathf.Sin(tonePhase) * 0.24f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutHigh = Mathf.Clamp01(2f * Mathf.PI * (sweepHz * 1.65f) * invRate);
                float cutLow = Mathf.Clamp01(2f * Mathf.PI * (sweepHz * 0.55f) * invRate);
                lpHigh += (raw - lpHigh) * cutHigh;
                lpLow += (lpHigh - lpLow) * cutLow;
                float bandAir = (lpHigh - lpLow) * 1.35f;

                samples[i] = (bandAir + airBody) * whooshEnv;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.68f);
        }

        private static AudioClip CreateSlowMoSubBassDropClip(string clipName)
        {
            // ~0.14s clean sub-bass pitch drop (135Hz -> 42Hz) + soft air inhale
            const float duration = 0.14f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7747);
            float subPhase = 0f;
            float airLp = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float u = Mathf.Clamp01(t / duration);

                float subFreq = Mathf.Lerp(42f, 135f, Mathf.Exp(-t * 21f));
                subPhase += 2f * Mathf.PI * subFreq * invRate;
                float subEnv = Mathf.Sin(Mathf.Min(1f, t / 0.012f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 9.5f);
                float subWave = (Mathf.Sin(subPhase) * 0.86f + Mathf.Sin(subPhase * 2f) * 0.14f) * subEnv * 0.82f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                airLp += (raw - airLp) * 0.14f;
                float inhaleEnv = Mathf.Sin(u * Mathf.PI) * 0.22f;
                float softInhale = airLp * inhaleEnv;

                samples[i] = subWave + softInhale;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.78f);
        }

        private static AudioClip FinalizeGameplaySfxClip(string clipName, float[] samples, int sampleRate, float peakTarget)
        {
            float clampedPeak = Mathf.Min(peakTarget, MaxProceduralClipPeak);
            float maxAbs = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > maxAbs) maxAbs = a;
            }

            float scale = maxAbs > clampedPeak ? (clampedPeak / maxAbs) : 1f;
            int attackSamples = Mathf.Max(8, Mathf.RoundToInt(0.0010f * sampleRate));
            int releaseSamples = Mathf.Min(samples.Length / 4, Mathf.Max(16, Mathf.RoundToInt(0.0055f * sampleRate)));
            for (int i = 0; i < samples.Length; i++)
            {
                float env = 1f;
                if (i < attackSamples)
                {
                    float u = i / (float)attackSamples;
                    env *= 0.5f - 0.5f * Mathf.Cos(Mathf.PI * u);
                }
                int rem = samples.Length - 1 - i;
                if (rem < releaseSamples && releaseSamples > 0)
                {
                    float r = rem / (float)releaseSamples;
                    env *= 0.5f - 0.5f * Mathf.Cos(Mathf.PI * r);
                }
                samples[i] = Mathf.Clamp(samples[i] * scale * env, -MaxProceduralClipPeak, MaxProceduralClipPeak);
            }

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 1a. SpikeLight (~0.09s): Fast, crisp, bright leather wrist-snap/tip (1150->540 Hz + airy transient)
        private static AudioClip CreateSpikeLightClip(string clipName)
        {
            const float duration = 0.09f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7011);
            float phase = 0f;
            float lpNoise = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float freq = Mathf.Lerp(1150f, 540f, Mathf.Clamp01(t / 0.065f));
                phase += 2f * Mathf.PI * freq * invRate;
                float snapTone = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2.18f) * 0.28f) * Mathf.Exp(-t * 38f);

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (raw - lpNoise) * 0.28f;
                float airyHp = (raw - lpNoise) * Mathf.Exp(-t * 95f) * 0.42f;
                samples[i] = snapTone + airyHp;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.74f);
        }

        // 1b. SpikeMedium (~0.14s): Balanced, punchy volleyball palm strike (780->320 Hz warm body + leather slap)
        private static AudioClip CreateSpikeMediumClip(string clipName)
        {
            const float duration = 0.14f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7022);
            float bodyPhase = 0f;
            float cavityPhase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float bodyFreq = Mathf.Lerp(780f, 320f, Mathf.Clamp01(t / 0.095f));
                bodyPhase += 2f * Mathf.PI * bodyFreq * invRate;
                float warmBody = (Mathf.Sin(bodyPhase) * 0.68f + Mathf.Sin(bodyPhase * 1.85f) * 0.24f) * Mathf.Exp(-t * 25f);

                float cavityFreq = Mathf.Lerp(240f, 158f, Mathf.Clamp01(t / 0.080f));
                cavityPhase += 2f * Mathf.PI * cavityFreq * invRate;
                float cavityPunch = Mathf.Sin(cavityPhase) * Mathf.Exp(-t * 21f) * 0.46f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (raw - lpFast) * 0.42f;
                lpSlow += (raw - lpSlow) * 0.12f;
                float palmSlap = (lpFast - lpSlow) * Mathf.Exp(-t * 68f) * 0.56f;

                samples[i] = (float)Math.Tanh((warmBody + cavityPunch + palmSlap) * 1.24f);
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.80f);
        }

        // 1c. SpikeStrong (~0.22s): Heavy, powerful slam (165->52 Hz sub-punch + crisp mid-crack + soft tanh saturation)
        private static AudioClip CreateSpikeStrongClip(string clipName)
        {
            const float duration = 0.22f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var dry = new float[count];
            var samples = new float[count];
            var rng = new System.Random(7033);
            float subPhase = 0f;
            float midPhase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float subFreq = Mathf.Lerp(52f, 165f, Mathf.Exp(-t * 20f));
                subPhase += 2f * Mathf.PI * subFreq * invRate;
                float subPunch = Mathf.Sin(subPhase) * Mathf.Exp(-t * 13.5f) * 0.92f;

                float midFreq = Mathf.Lerp(142f, 385f, Mathf.Exp(-t * 28f));
                midPhase += 2f * Mathf.PI * midFreq * invRate;
                float midThud = (Mathf.Sin(midPhase) + 0.35f * Mathf.Sin(midPhase * 2f)) * Mathf.Exp(-t * 19f) * 0.52f;

                float crackEnv = Mathf.Exp(-t * 62f);
                float midCrack = (Mathf.Sin(2f * Mathf.PI * 960f * t) * 0.44f +
                                  Mathf.Sin(2f * Mathf.PI * 1520f * t) * 0.30f) * crackEnv;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (raw - lpFast) * 0.48f;
                lpSlow += (raw - lpSlow) * 0.14f;
                float whipNoise = (lpFast - lpSlow) * Mathf.Exp(-t * 54f) * 0.65f;

                dry[i] = (float)Math.Tanh((subPunch + midThud + midCrack + whipNoise) * 1.68f);
            }

            int slapDelay = Mathf.RoundToInt(0.034f * SfxSynthesisSampleRate);
            float echoLp = 0f;
            for (int i = 0; i < count; i++)
            {
                float echo = (i >= slapDelay) ? dry[i - slapDelay] * 0.24f : 0f;
                echoLp += (echo - echoLp) * 0.22f;
                samples[i] = dry[i] * 0.88f + echoLp;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.84f);
        }

        // 2a. Serve (~0.12s): Crisp open-palm serve slap
        private static AudioClip CreateServeSlapClip(string clipName)
        {
            const float duration = 0.12f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7101);
            float phase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float freq = Mathf.Lerp(640f, 255f, Mathf.Clamp01(t / 0.085f));
                phase += 2f * Mathf.PI * freq * invRate;
                float leatherBody = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 1.92f) * 0.22f) * Mathf.Exp(-t * 28f);
                float palmSnap = Mathf.Sin(2f * Mathf.PI * 1220f * t) * Mathf.Exp(-t * 82f) * 0.28f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (raw - lpFast) * 0.44f;
                lpSlow += (raw - lpSlow) * 0.14f;
                float slapNoise = (lpFast - lpSlow) * Mathf.Exp(-t * 72f) * 0.48f;

                samples[i] = leatherBody + palmSnap + slapNoise;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.78f);
        }

        // 2b. Toss (~0.11s): Soft upward cloth/air whoosh-pop
        private static AudioClip CreateTossWhooshPopClip(string clipName)
        {
            const float duration = 0.11f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7102);
            float popPhase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float u = i / (float)(count - 1);
                float popFreq = Mathf.Lerp(235f, 515f, Mathf.Clamp01(t / 0.055f));
                popPhase += 2f * Mathf.PI * popFreq * invRate;
                float softPop = Mathf.Sin(popPhase) * Mathf.Exp(-t * 36f) * 0.46f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Lerp(0.10f, 0.28f, u);
                lpFast += (raw - lpFast) * alpha;
                lpSlow += (raw - lpSlow) * (alpha * 0.34f);
                float clothWhoosh = (lpFast - lpSlow) * Mathf.Sin(Mathf.PI * u) * 0.62f;

                samples[i] = softPop + clothWhoosh;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.66f);
        }

        // 2c. Set (~0.07s): Soft clean finger-cushion pop
        private static AudioClip CreateSetCushionClip(string clipName)
        {
            const float duration = 0.07f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7103);
            float phase = 0f;
            float lp = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float arch = t < 0.014f ? Mathf.Lerp(460f, 630f, t / 0.014f) : Mathf.Lerp(630f, 380f, Mathf.Clamp01((t - 0.014f) / 0.050f));
                phase += 2f * Mathf.PI * arch * invRate;
                float cushion = (Mathf.Sin(phase) * 0.80f + Mathf.Sin(phase * 2f) * 0.14f) * Mathf.Exp(-t * 46f);

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * 0.25f;
                float fingerAir = lp * Mathf.Exp(-t * 110f) * 0.18f;

                samples[i] = cushion + fingerAir;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.68f);
        }

        // 2d. Net Hit (~0.18s): Taut net cord thud + damped nylon mesh rattle
        private static AudioClip CreateNetCordImpactClip(string clipName)
        {
            const float duration = 0.18f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7104);
            float cordPhase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float cordFreq = Mathf.Lerp(152f, 88f, Mathf.Clamp01(t / 0.095f));
                cordPhase += 2f * Mathf.PI * cordFreq * invRate;
                float cordThud = (Mathf.Sin(cordPhase) + 0.28f * Mathf.Sin(cordPhase * 2.3f)) * Mathf.Exp(-t * 20f) * 0.62f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (raw - lpFast) * 0.34f;
                lpSlow += (raw - lpSlow) * 0.11f;
                float flutter = 0.62f + 0.38f * Mathf.Sin(2f * Mathf.PI * 32f * t);
                float meshRattle = (lpFast - lpSlow) * flutter * Mathf.Exp(-t * 17f) * 0.66f;

                samples[i] = cordThud + meshRattle;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.76f);
        }

        // 2e. Landing (~0.08s): Subtle rubber court-shoe landing thud/scuff
        private static AudioClip CreateShoeLandingClip(string clipName)
        {
            const float duration = 0.08f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7105);
            float thudPhase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float freq = Mathf.Lerp(150f, 66f, Mathf.Clamp01(t / 0.055f));
                thudPhase += 2f * Mathf.PI * freq * invRate;
                float soleThud = Mathf.Sin(thudPhase) * Mathf.Exp(-t * 40f) * 0.72f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpFast += (raw - lpFast) * 0.38f;
                lpSlow += (raw - lpSlow) * 0.15f;
                float scuff = (lpFast - lpSlow) * Mathf.Exp(-t * 78f) * 0.36f;

                samples[i] = soleThud + scuff;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.66f);
        }

        // 2f. Slide (~0.24s): Court floor knee/jersey skid whoosh
        private static AudioClip CreateCourtSlideClip(string clipName)
        {
            const float duration = 0.24f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7106);
            float rubPhase = 0f;
            float lpFast = 0f;
            float lpSlow = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float u = i / (float)(count - 1);
                float env = Mathf.Clamp01(t / 0.024f) * Mathf.Exp(-t * 7.2f);

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Lerp(0.28f, 0.09f, u);
                lpFast += (raw - lpFast) * alpha;
                lpSlow += (raw - lpSlow) * (alpha * 0.30f);
                float skidWhoosh = (lpFast - lpSlow) * 0.85f;

                float rubFreq = Mathf.Lerp(185f, 115f, u);
                rubPhase += 2f * Mathf.PI * rubFreq * invRate;
                float floorRub = Mathf.Sin(rubPhase) * 0.16f;

                samples[i] = (skidWhoosh + floorRub) * env;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.68f);
        }

        // 2g. Whistle (~0.30s): Dual-tone referee pea-whistle (2850/3120 Hz + ~28 Hz modulation)
        private static AudioClip CreateRefereeWhistleClip(string clipName)
        {
            const float duration = 0.30f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7107);
            float p1 = 0f;
            float p2 = 0f;
            float lpAir = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float attack = Mathf.Clamp01(t / 0.014f);
                float release = Mathf.Clamp01((duration - t) / 0.048f);
                float env = attack * release;

                float peaMod = 0.68f + 0.32f * Mathf.Sin(2f * Mathf.PI * 28f * t);
                float vibrato = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 28f * t);
                p1 += 2f * Mathf.PI * (2850f * vibrato) * invRate;
                p2 += 2f * Mathf.PI * (3120f * vibrato) * invRate;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpAir += (raw - lpAir) * 0.32f;
                float breath = (raw - lpAir) * 0.08f;

                samples[i] = ((Mathf.Sin(p1) * 0.56f + Mathf.Sin(p2) * 0.44f) * peaMod + breath) * env;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.70f);
        }

        // 2h. Point Cheer (~0.55s): Warm arena crowd swell + stadium organ/chime
        private static AudioClip CreatePointCheerClip(string clipName)
        {
            const float duration = 0.55f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            var rng = new System.Random(7108);
            float lpLow = 0f;
            float lpMid = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float swell = Mathf.Clamp01(t / 0.095f) * Mathf.Exp(-Mathf.Max(0f, t - 0.075f) * 4.4f);

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpLow += (raw - lpLow) * 0.06f;
                lpMid += (raw - lpMid) * 0.22f;
                float crowdFormant = (lpMid - lpLow * 0.65f) * swell * 0.62f;

                float chime1 = Mathf.Sin(2f * Mathf.PI * 392.00f * t) * Mathf.Exp(-t * 5.2f) * 0.26f; // G4
                float chime2 = (t >= 0.035f)
                    ? Mathf.Sin(2f * Mathf.PI * 587.33f * (t - 0.035f)) * Mathf.Exp(-(t - 0.035f) * 4.8f) * 0.26f
                    : 0f; // D5
                float chime3 = (t >= 0.070f)
                    ? Mathf.Sin(2f * Mathf.PI * 783.99f * (t - 0.070f)) * Mathf.Exp(-(t - 0.070f) * 4.2f) * 0.30f
                    : 0f; // G5

                samples[i] = crowdFormant + chime1 + chime2 + chime3;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.78f);
        }

        // 2i. Match Victory (~0.80s): Triumphant major brass/synth chord fanfare
        private static AudioClip CreateMatchVictoryFanfareClip(string clipName)
        {
            const float duration = 0.80f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            float invRate = 1f / SfxSynthesisSampleRate;
            float[] chordHz = { 130.81f, 261.63f, 329.63f, 392.00f, 493.88f, 587.33f, 783.99f };
            float[] chordGain = { 0.24f, 0.20f, 0.18f, 0.20f, 0.15f, 0.18f, 0.24f };

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float sig = 0f;
                if (t < 0.26f)
                {
                    float pickupHz = t < 0.085f ? 392.00f : (t < 0.170f ? 523.25f : 659.25f);
                    float localT = t < 0.085f ? t : (t < 0.170f ? (t - 0.085f) : (t - 0.170f));
                    float env = Mathf.Clamp01(localT / 0.006f) * Mathf.Exp(-localT * 9.5f);
                    sig += (Mathf.Sin(2f * Mathf.PI * pickupHz * localT) +
                            0.32f * Mathf.Sin(2f * Mathf.PI * (pickupHz * 2f) * localT)) * env * 0.45f;
                }
                if (t >= 0.24f)
                {
                    float ct = t - 0.24f;
                    float cEnv = Mathf.Clamp01(ct / 0.018f) * Mathf.Exp(-ct * 3.1f);
                    for (int n = 0; n < chordHz.Length; n++)
                    {
                        float f = chordHz[n];
                        sig += (Mathf.Sin(2f * Mathf.PI * f * ct) +
                                0.26f * Mathf.Sin(2f * Mathf.PI * (f * 2f) * ct) * Mathf.Exp(-ct * 5.0f)) * chordGain[n] * cEnv;
                    }
                }
                samples[i] = sig;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.83f);
        }

        // 2j. Match Defeat (~0.60s): Somber minor resolve
        private static AudioClip CreateMatchDefeatResolveClip(string clipName)
        {
            const float duration = 0.60f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            float invRate = 1f / SfxSynthesisSampleRate;
            float[] am7Hz = { 110.00f, 220.00f, 261.63f, 329.63f, 392.00f };
            float[] am7Gain = { 0.28f, 0.22f, 0.20f, 0.18f, 0.18f };

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float sig = 0f;
                if (t < 0.22f)
                {
                    float motifHz = t < 0.11f ? 329.63f : 261.63f;
                    float localT = t < 0.11f ? t : (t - 0.11f);
                    float env = Mathf.Clamp01(localT / 0.008f) * Mathf.Exp(-localT * 8.5f);
                    sig += (Mathf.Sin(2f * Mathf.PI * motifHz * localT) +
                            0.18f * Mathf.Sin(2f * Mathf.PI * (motifHz * 2f) * localT)) * env * 0.42f;
                }
                if (t >= 0.20f)
                {
                    float ct = t - 0.20f;
                    float cEnv = Mathf.Clamp01(ct / 0.020f) * Mathf.Exp(-ct * 4.2f);
                    for (int n = 0; n < am7Hz.Length; n++)
                    {
                        float f = am7Hz[n];
                        sig += (Mathf.Sin(2f * Mathf.PI * f * ct) +
                                0.15f * Mathf.Sin(2f * Mathf.PI * (f * 2f) * ct) * Mathf.Exp(-ct * 6.5f)) * am7Gain[n] * cEnv;
                    }
                }
                samples[i] = sig;
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.76f);
        }

        // 3. HUD Action Button Press (~22ms): Subtle tactile micro-tick
        private static AudioClip CreateHudButtonTickClip(string clipName)
        {
            const float duration = 0.022f;
            int count = Mathf.CeilToInt(duration * SfxSynthesisSampleRate);
            var samples = new float[count];
            float clickPhase = 0f;
            float bodyPhase = 0f;
            float invRate = 1f / SfxSynthesisSampleRate;

            for (int i = 0; i < count; i++)
            {
                float t = i * invRate;
                float clickFreq = Mathf.Lerp(1360f, 560f, Mathf.Clamp01(t / 0.012f));
                clickPhase += 2f * Mathf.PI * clickFreq * invRate;
                bodyPhase += 2f * Mathf.PI * 380f * invRate;
                samples[i] = (Mathf.Sin(clickPhase) * Mathf.Exp(-t * 145f) * 0.65f +
                              Mathf.Sin(bodyPhase) * Mathf.Exp(-t * 95f) * 0.35f);
            }

            return FinalizeGameplaySfxClip(clipName, samples, SfxSynthesisSampleRate, 0.66f);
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
                samples[i] = Mathf.Clamp(mixed * tailFade, -MaxProceduralClipPeak, MaxProceduralClipPeak);
            }

            return FinalizeGameplaySfxClip(clipName, samples, sampleRate, 0.82f);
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

            return FinalizeGameplaySfxClip(clipName, finalSamples, sampleRate, 0.84f);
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
                samples[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * envelope, -MaxProceduralClipPeak, MaxProceduralClipPeak);
            }

            return FinalizeGameplaySfxClip(clipName, samples, sampleRate, 0.76f);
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
            new GradientColorKey(new Color(0.404f, 0.910f, 0.976f), 0f),   // #67E8F9 Ice-Cyan
            new GradientColorKey(new Color(0.647f, 0.953f, 0.988f), 0.50f),
            new GradientColorKey(new Color(0.878f, 0.969f, 0.980f), 1f)    // #E0F7FA Crisp Silver-Ice
        };

        private static readonly GradientAlphaKey[] SpikeLightAlphaKeys =
        {
            new GradientAlphaKey(0.94f, 0f),
            new GradientAlphaKey(0.48f, 0.48f),
            new GradientAlphaKey(0f, 1f)
        };

        private static readonly GradientColorKey[] SpikeMediumColorKeys =
        {
            new GradientColorKey(new Color(0.984f, 0.749f, 0.141f), 0f),   // #FBBF24 Solar Gold
            new GradientColorKey(new Color(0.990f, 0.845f, 0.341f), 0.50f),
            new GradientColorKey(new Color(0.996f, 0.941f, 0.541f), 1f)    // #FEF08A Warm Pale Gold
        };

        private static readonly GradientAlphaKey[] SpikeMediumAlphaKeys =
        {
            new GradientAlphaKey(0.97f, 0f),
            new GradientAlphaKey(0.52f, 0.50f),
            new GradientAlphaKey(0f, 1f)
        };

        private static readonly GradientColorKey[] SpikeStrongColorKeys =
        {
            new GradientColorKey(new Color(1.000f, 0.302f, 0.180f), 0f),   // #FF4D2E Fiery Crimson-Coral
            new GradientColorKey(new Color(0.996f, 0.590f, 0.229f), 0.52f),
            new GradientColorKey(new Color(0.992f, 0.878f, 0.278f), 1f)    // #FDE047 Blazing Amber-Gold
        };

        private static readonly GradientAlphaKey[] SpikeStrongAlphaKeys =
        {
            new GradientAlphaKey(0.99f, 0f),
            new GradientAlphaKey(0.58f, 0.52f),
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
            // SpikeLight: Crisp Ice-Cyan -> Silver ribbon (#67E8F9 -> #E0F7FA) with progressive tail fade
            var gradient = new Gradient();
            gradient.SetKeys(SpikeLightColorKeys, SpikeLightAlphaKeys);
            return gradient;
        }

        private static Gradient CreateSpikeMediumTrailGradient()
        {
            // SpikeMedium: Warm Solar Gold ribbon (#FBBF24 -> #FEF08A) with progressive tail fade
            var gradient = new Gradient();
            gradient.SetKeys(SpikeMediumColorKeys, SpikeMediumAlphaKeys);
            return gradient;
        }

        private static Gradient CreateSpikeStrongTrailGradient()
        {
            // SpikeStrong / Spike: Fiery Crimson-Amber power ribbon (#FF4D2E -> #FDE047) with progressive tail fade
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

        private Presentation.CameraSystem.CameraFollow GetCachedCameraFollow()
        {
            if (cachedMainCameraFollow != null)
            {
                return cachedMainCameraFollow;
            }
            if (!Application.isPlaying)
            {
                return null;
            }

            Camera mainCam = GetCachedMainCamera();
            if (mainCam != null)
            {
                cachedMainCameraFollow = mainCam.GetComponent<Presentation.CameraSystem.CameraFollow>();
            }
            if (cachedMainCameraFollow == null && !attemptedLazyCameraFollowLookup)
            {
                attemptedLazyCameraFollowLookup = true;
                cachedMainCameraFollow = UnityEngine.Object.FindAnyObjectByType<Presentation.CameraSystem.CameraFollow>(FindObjectsInactive.Include);
            }
            return cachedMainCameraFollow;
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

            cachedMainCameraFollow = null;
            attemptedLazyCameraFollowLookup = false;
            Camera mainCam = GetCachedMainCamera();
            if (mainCam != null)
            {
                cachedMainCameraFollow = mainCam.GetComponent<Presentation.CameraSystem.CameraFollow>();
            }
            if (cachedMainCameraFollow == null)
            {
                cachedMainCameraFollow = UnityEngine.Object.FindAnyObjectByType<Presentation.CameraSystem.CameraFollow>(FindObjectsInactive.Include);
            }

            cachedSceneNetView = UnityEngine.Object.FindAnyObjectByType<NetView>(FindObjectsInactive.Include);
            cachedSceneCourtLineRenderer = UnityEngine.Object.FindAnyObjectByType<CourtLineRenderer>(FindObjectsInactive.Include);

            Array.Clear(cachedCharacterAnimBinders, 0, cachedCharacterAnimBinders.Length);
            SimulationEntityReader[] entityReaders = UnityEngine.Object.FindObjectsByType<SimulationEntityReader>(FindObjectsInactive.Include);
            for (int i = 0; i < entityReaders.Length; i++)
            {
                SimulationEntityReader reader = entityReaders[i];
                if (reader == null || !reader.gameObject.scene.IsValid() || reader.EntityId >= (uint)cachedCharacterAnimBinders.Length)
                {
                    continue;
                }
                Behaviour[] behaviours = reader.GetComponentsInChildren<Behaviour>(true);
                for (int b = 0; b < behaviours.Length; b++)
                {
                    Behaviour beh = behaviours[b];
                    if (beh != null && beh.GetType().Name == "CharacterAnimationBinder")
                    {
                        cachedCharacterAnimBinders[reader.EntityId] = beh;
                        break;
                    }
                }
            }
        }

        private bool TryGetArenaBackgroundBounds(out Bounds bgBounds)
        {
            if (cachedArenaBackgroundRenderer == null ||
                !cachedArenaBackgroundRenderer.gameObject.activeInHierarchy)
            {
                cachedArenaBackgroundRenderer = null;
                if (cachedSceneCourtLineRenderer != null &&
                    cachedSceneCourtLineRenderer.ExternalStageBackgroundRenderer != null &&
                    cachedSceneCourtLineRenderer.ExternalStageBackgroundRenderer.gameObject.activeInHierarchy)
                {
                    cachedArenaBackgroundRenderer = cachedSceneCourtLineRenderer.ExternalStageBackgroundRenderer;
                }
                if (cachedArenaBackgroundRenderer == null)
                {
                    SpriteRenderer[] renderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude);
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        SpriteRenderer sr = renderers[i];
                        if (sr != null && sr.gameObject.scene.IsValid() &&
                            (sr.gameObject.name == "ArenaBackground" || sr.gameObject.name == "StageBackground"))
                        {
                            cachedArenaBackgroundRenderer = sr;
                            break;
                        }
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

            Rect fallbackRect = CourtLineRenderer.ArenaBackgroundWorldBounds;
            if (fallbackRect.width > 1.0f && fallbackRect.height > 1.0f)
            {
                bgBounds = new Bounds(
                    new Vector3(fallbackRect.center.x, fallbackRect.center.y, 0f),
                    new Vector3(fallbackRect.width, fallbackRect.height, 1f));
                return true;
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

            if (cachedArenaBackgroundRenderer != null)
            {
                int bgLayerMask = 1 << cachedArenaBackgroundRenderer.gameObject.layer;
                if ((cam.cullingMask & bgLayerMask) == 0)
                {
                    return;
                }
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
                float tierScale = activeSpikeTier == 1 ? 0.80f : (activeSpikeTier == 3 ? 1.25f : 1.00f);
                Color speedLinesTint = activeSpikeTier == 1
                    ? new Color(0.65f, 0.95f, 1.00f, alpha * 0.95f)
                    : (activeSpikeTier == 3
                        ? new Color(1.00f, 0.56f, 0.30f, alpha * 0.98f)
                        : new Color(1.00f, 0.92f, 0.55f, alpha * 0.95f));
                Color slashTint = activeSpikeTier == 1
                    ? new Color(0.42f, 0.92f, 0.99f, alpha)
                    : (activeSpikeTier == 3
                        ? new Color(1.00f, 0.38f, 0.20f, alpha)
                        : new Color(0.99f, 0.84f, 0.28f, alpha));

                if (sonicCrescentRenderer != null && sonicCrescentTransform != null)
                {
                    sonicCrescentRenderer.enabled = midAirBurstTimer > 0f;
                    float scale = Mathf.Lerp(CrescentStartScale, CrescentEndScale, progress) * tierScale;
                    Vector3 offset = new Vector3(-spikeDirectionSign * Mathf.Lerp(0.06f, 0.18f, progress), 0.04f, 0f);
                    sonicCrescentTransform.position = spikeOriginWorldPos + offset;
                    sonicCrescentTransform.localRotation = Quaternion.Euler(0f, 0f, spikeDirectionSign >= 0f ? -18f : 162f);
                    sonicCrescentTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    sonicCrescentRenderer.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                }

                if (radialSpeedLinesRenderer != null && radialSpeedLinesTransform != null)
                {
                    radialSpeedLinesRenderer.enabled = midAirBurstTimer > 0f;
                    float scale = Mathf.Lerp(SpeedLinesStartScale, SpeedLinesEndScale, progress) * tierScale;
                    radialSpeedLinesTransform.position = spikeOriginWorldPos;
                    radialSpeedLinesTransform.localRotation = Quaternion.Euler(0f, 0f, spikeDirectionSign >= 0f ? -26f : 206f);
                    radialSpeedLinesTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    radialSpeedLinesRenderer.color = speedLinesTint;
                }

                if (xSlashSparkRenderer != null && xSlashSparkTransform != null)
                {
                    xSlashSparkRenderer.enabled = midAirBurstTimer > 0f;
                    float scale = Mathf.Lerp(XSlashStartScale, XSlashEndScale, Mathf.Sqrt(progress)) * tierScale;
                    xSlashSparkTransform.position = spikeOriginWorldPos;
                    xSlashSparkTransform.localRotation = Quaternion.Euler(0f, 0f, spikeDirectionSign >= 0f ? -22f : 202f);
                    xSlashSparkTransform.localScale = new Vector3(scale / parentScaleX, scale / parentScaleY, 1f);
                    xSlashSparkRenderer.color = slashTint;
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

                // One restrained ring keeps the contact point readable.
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
                    float waveAlpha = Mathf.Clamp01(groundSonicWavePeakAlpha * fadeOut);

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
                float floorGlowScale = Mathf.Lerp(GroundFloorGlowStartScale, activeGroundSonicMaxRadius * 0.45f, normalizedImpactElapsed);
                if (groundCrossRingRenderer != null && groundCrossRingTransform != null)
                {
                    groundCrossRingRenderer.enabled = anyWaveActive;
                    groundCrossRingTransform.position = LastImpactWorldPosition + new Vector3(0f, 0.015f, 0f);
                    groundCrossRingTransform.localRotation = Quaternion.identity;
                    groundCrossRingTransform.localScale = new Vector3(
                        floorGlowScale / parentScaleX,
                        (floorGlowScale * GroundEllipseAspectY) / parentScaleY,
                        1f);
                    groundCrossRingRenderer.color = new Color(1.00f, 1.00f, 1.00f, centerFade * 0.22f);
                }
                if (groundExplosionBurstRenderer != null && groundExplosionBurstTransform != null)
                {
                    float vStreakScale = Mathf.Lerp(GroundVStreakStartScale, GroundVStreakEndScale, Mathf.Sqrt(normalizedImpactElapsed));
                    groundExplosionBurstRenderer.enabled = anyWaveActive;
                    groundExplosionBurstTransform.position = LastImpactWorldPosition + new Vector3(0f, 0.22f, 0f);
                    groundExplosionBurstTransform.localRotation = Quaternion.identity;
                    groundExplosionBurstTransform.localScale = new Vector3(
                        (vStreakScale * spikeDirectionSign) / parentScaleX,
                        (vStreakScale * 0.72f) / parentScaleY,
                        1f);
                    groundExplosionBurstRenderer.color = new Color(1.00f, 0.95f, 0.68f, centerFade * 0.38f);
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

            // Single Boom Jump Ring on the floor under a jumping character (4x scaled Boom Jump when jump >= 170)
            if (boomJumpRingTimer > 0f)
            {
                boomJumpRingTimer = Mathf.Max(0f, boomJumpRingTimer - dt);
                float progress = 1f - (boomJumpRingTimer / BoomJumpRingDuration);
                float expandCurve = 1f - Mathf.Pow(1f - progress, 2.15f);
                float radius = Mathf.Lerp(BoomJumpRingStartRadius, BoomJumpRingMaxRadius, expandCurve);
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
            HideSpikeAssistTargetRing();
            DisableAllStrikeExplosionsAndFlightRings();
            ClearBallSquashStretch();
            ApplyTrailGradientIfChanged(TrailGradientDefaultId, defaultTrailGradient);
        }

        public void PurgeTransientVfxForSceneOrStageTransition()
        {
            cachedPlayerRarityRaw = null;
            cachedOpponentRarityRaw = null;
            activeSpikeTier = 0;
            isHighSpeedServeFlight = false;
            ClearTrail();
            DisableOverlayVisuals();
            if (impactParticles != null)
            {
                impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (whiffParticles != null)
            {
                whiffParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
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
            Rect offRect = rect;
            for (int i = 0; i < SimSpeedGuiOutlineOffsets.Length; i++)
            {
                Vector2 off = SimSpeedGuiOutlineOffsets[i];
                offRect.x = rect.x + off.x * outlinePx;
                offRect.y = rect.y + off.y * outlinePx;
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
            if (Presentation.V3.V3BroadcastSpikeTelemetryHud.HasActiveOverlay)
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
                        Mathf.Clamp((screenH - screenPt.y) + 46f * uiScale, screenH * 0.25f, screenH * 0.36f));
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

            // Left Column: Speed (e.g. "103.96 km/h" + "SPEED" rounded pill)
            Rect leftValueRect = new Rect(leftColCenterX - colWidth * 0.5f, topY, colWidth, valueHeight);
            DrawOutlinedRichGuiText(leftValueRect, cachedSimSpeedRichText, valueFontSize, outlinePx, alpha);

            float leftPillWidth = 96f * uiScale;
            Rect leftPillRect = new Rect(leftColCenterX - leftPillWidth * 0.5f, pillTopY, leftPillWidth, pillHeight);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(leftPillRect, pillTex, ScaleMode.StretchToFill, true);
            cachedSimSpeedPillTextStyle.fontSize = pillFontSize;
            cachedSimSpeedPillTextStyle.normal.textColor = new Color(0.95f, 0.94f, 0.92f, alpha);
            GUI.Label(leftPillRect, SimSpeedPopupLeftPillText, cachedSimSpeedPillTextStyle);

            // Right Column: Contact Height (e.g. "3.74 m" + "CONTACT" rounded pill)
            Rect rightValueRect = new Rect(rightColCenterX - colWidth * 0.5f, topY, colWidth, valueHeight);
            DrawOutlinedRichGuiText(rightValueRect, cachedSimHeightRichText, valueFontSize, outlinePx, alpha);

            float rightPillWidth = 112f * uiScale;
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
            return PlayPolyphonicSfx(clip, Mathf.Clamp(categoryVolume, 0f, MaxSfxFinalGain), 1.0f, allowPitchVariation: true);
        }

        private bool PlayPolyphonicSfx(AudioClip clip, float volume, float pitch = 1.0f, bool allowPitchVariation = true)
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

            float maxAllowedOneShotScale = sfxMasterVolume > 0.0001f
                ? Mathf.Min(MaxSfxFinalGain, MaxSfxFinalGain / sfxMasterVolume)
                : 0f;
            float clampedOneShotScale = Mathf.Clamp(volume, 0f, maxAllowedOneShotScale);
            if (clampedOneShotScale <= 0.0001f) return false;

            float appliedPitch = allowPitchVariation ? pitch * NextPolyphonicPitchMultiplier() : pitch;
            LastPlayedSfxPitch = appliedPitch;
            LastPlayedSfxFinalGain = Mathf.Clamp(sfxMasterVolume * clampedOneShotScale, 0f, MaxSfxFinalGain);

            // Never call selected.Stop(): PlayOneShot mixes cleanly on the selected polyphonic channel
            // without interrupting any other playing SFX (BoomJump, Spike, Bump, GroundImpact).
            // Mute & sfxMasterVolume apply strictly to sfxPolyphonicPool (never touching bgmAudioSource or AudioListener).
            selected.mute = false;
            selected.volume = sfxMasterVolume;
            selected.pitch = appliedPitch;
            selected.PlayOneShot(clip, clampedOneShotScale);
            return true;
        }

        private float NextPolyphonicPitchMultiplier()
        {
            uint x = sfxPitchRngState;
            if (x == 0u) x = 0x9E3779B9u;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            sfxPitchRngState = x;
            float unit01 = (x & 0xFFFFu) / 65535f;
            return 1f + (unit01 * 2f - 1f) * PolyphonicPitchVariationRange;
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
            ClearBallSquashStretch();
            deadBallWasAirborneAboveFloor = false;
            deadBallSecondaryBounceCount = 0;
            prevSlowMoFramesRemaining = 0;
            if (impactParticles != null)
                impactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!resetHistory) return;
            if (courtDustParticles != null)
                courtDustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (netCordSparkParticles != null)
                netCordSparkParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (victoryConfettiParticles != null)
                victoryConfettiParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            pendingTrailClearAfterMove = false;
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
            lastTossSoundTick = 0ul;
            lastNetHitSoundTick = 0ul;
            playedMatchCompletionAudio = false;
            playedOpeningWhistleForMatch = false;
            Array.Clear(lastLandSoundTickByEntity, 0, lastLandSoundTickByEntity.Length);
            Array.Clear(lastSlideSoundTickByEntity, 0, lastSlideSoundTickByEntity.Length);
            Array.Clear(hasPreviousCharacters, 0, hasPreviousCharacters.Length);
        }

        private static int ResolveServeActionStatusId()
        {
            if (Enum.TryParse("Serve", true, out SimActionState parsed))
                return (int)parsed;
            return -999;
        }

        private int ResolveActiveMatchTargetScore(in SimulationMatchRecord match)
        {
            if (!targetScoreResolverInitialized)
            {
                targetScoreResolverInitialized = true;
                const System.Reflection.BindingFlags staticFlags =
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
                const System.Reflection.BindingFlags instFlags =
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

                Type sessionType = typeof(Spike.Meta.SpikeMetaSession);
                System.Reflection.PropertyInfo directProp =
                    sessionType.GetProperty("ActiveTargetScore", staticFlags) ??
                    sessionType.GetProperty("CurrentTargetScore", staticFlags) ??
                    sessionType.GetProperty("TargetScore", staticFlags) ??
                    sessionType.GetProperty("PointsToWin", staticFlags);
                if (directProp != null && directProp.PropertyType == typeof(int) && directProp.GetGetMethod(true) != null)
                {
                    cachedSessionTargetScoreGetter =
                        (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), directProp.GetGetMethod(true), false);
                }

                System.Reflection.FieldInfo defaultField =
                    sessionType.GetField("ExhibitionTargetScore", staticFlags) ??
                    sessionType.GetField("DefaultTargetScore", staticFlags) ??
                    sessionType.GetField("DefaultPointsToWin", staticFlags);
                if (defaultField != null && defaultField.FieldType == typeof(int) && defaultField.IsStatic)
                {
                    object raw = defaultField.GetValue(null);
                    if (raw is int defVal && defVal > 0)
                    {
                        cachedStaticSessionDefaultTargetScore = defVal;
                    }
                }

                System.Reflection.PropertyInfo[] props = sessionType.GetProperties(staticFlags);
                for (int i = 0; i < props.Length; i++)
                {
                    Type pt = props[i].PropertyType;
                    if (pt == typeof(int) || pt == typeof(bool) || pt == typeof(string) || pt.IsPrimitive) continue;
                    var f = pt.GetField("targetScore", instFlags) ??
                            pt.GetField("pointsToWin", instFlags) ??
                            pt.GetField("winScore", instFlags);
                    var p = pt.GetProperty("TargetScore", instFlags) ??
                            pt.GetProperty("PointsToWin", instFlags);
                    if ((f != null && f.FieldType == typeof(int)) || (p != null && p.PropertyType == typeof(int)))
                    {
                        cachedSessionActiveContextProp = props[i];
                        cachedContextTargetScoreField = f;
                        cachedContextTargetScoreProp = p;
                        break;
                    }
                }
            }

            if (cachedSessionTargetScoreGetter != null)
            {
                int directTarget = cachedSessionTargetScoreGetter();
                if (directTarget > 0)
                {
                    return directTarget;
                }
            }

            if (cachedSessionActiveContextProp != null)
            {
                object ctx = cachedSessionActiveContextProp.GetValue(null);
                if (ctx != null)
                {
                    if (cachedContextTargetScoreProp != null && cachedContextTargetScoreProp.GetValue(ctx) is int pVal && pVal > 0)
                    {
                        return pVal;
                    }
                    if (cachedContextTargetScoreField != null && cachedContextTargetScoreField.GetValue(ctx) is int fVal && fVal > 0)
                    {
                        return fVal;
                    }
                }
            }

            if (cachedStaticSessionDefaultTargetScore > 0)
            {
                return cachedStaticSessionDefaultTargetScore;
            }

            return Mathf.Max(1, fallbackExhibitionTargetScore);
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
                if (rootParent == null && (gameObject.hideFlags & HideFlags.HideAndDontSave) != 0)
                {
                    rootParent = transform;
                }
                Transform existingRoot = rootParent != null
                    ? rootParent.Find("P04_StrikeExplosionWorldRoot")
                    : null;
                strikeExplosionWorldRootObject = existingRoot != null
                    ? existingRoot.gameObject
                    : new GameObject("P04_StrikeExplosionWorldRoot");
                if ((gameObject.hideFlags & HideFlags.HideAndDontSave) != 0)
                {
                    strikeExplosionWorldRootObject.hideFlags = gameObject.hideFlags;
                }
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
                handExplosionScaleMultipliers[i] = 1f;
                handExplosionCoreColors[i] = Color.white;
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

            if (powerClimaxRingSprite == null)
            {
                powerClimaxRingSprite = CreatePowerClimaxRingSprite();
            }
            powerClimaxRingRenderer = GetOrCreatePooledStrikeSpriteRenderer(
                strikeExplosionWorldRootTransform,
                "P04_PowerClimaxFlashRing",
                powerClimaxRingSprite,
                sharedSpriteMat,
                resolvedLayerId,
                resolvedOrderBase + 7,
                out powerClimaxRingTransform);
            powerClimaxRingElapsed = -1f;

            if (animeImpactFlashSprite == null)
            {
                animeImpactFlashSprite = CreateAnimeImpactFlashSprite();
            }
            animeImpactFlashRenderer = GetOrCreatePooledStrikeSpriteRenderer(
                strikeExplosionWorldRootTransform,
                "P04_AnimeImpactFlash",
                animeImpactFlashSprite,
                sharedSpriteMat,
                resolvedLayerId,
                resolvedOrderBase + 8,
                out animeImpactFlashTransform);
            if (animeImpactFlashTransform != null)
            {
                animeImpactFlashTransform.gameObject.hideFlags = HideFlags.HideAndDontSave;
            }
            animeImpactFlashElapsed = -1f;
            animeImpactFlashScaleMul = 1f;

            if (impactSmokePuffSprite == null)
            {
                impactSmokePuffSprite = CreateStylizedAnimeSmokePuffSprite();
            }
            if (impactSmokePuffPoolRoot == null)
            {
                Transform existingSmokePool = strikeExplosionWorldRootTransform.Find("P04_ImpactSmokePuffPool");
                GameObject smokePoolObj = existingSmokePool != null
                    ? existingSmokePool.gameObject
                    : new GameObject("P04_ImpactSmokePuffPool");
                if ((gameObject.hideFlags & HideFlags.HideAndDontSave) != 0)
                {
                    smokePoolObj.hideFlags = gameObject.hideFlags;
                }
                impactSmokePuffPoolRoot = smokePoolObj.transform;
                impactSmokePuffPoolRoot.SetParent(strikeExplosionWorldRootTransform, false);
                impactSmokePuffPoolRoot.localPosition = Vector3.zero;
                impactSmokePuffPoolRoot.localRotation = Quaternion.identity;
                impactSmokePuffPoolRoot.localScale = Vector3.one;
            }
            for (int i = 0; i < ImpactSmokePuffPoolSize; i++)
            {
                SpriteRenderer smokeSr = GetOrCreatePooledStrikeSpriteRenderer(
                    impactSmokePuffPoolRoot,
                    "P04_ImpactSmokePuff_" + i,
                    impactSmokePuffSprite,
                    sharedSpriteMat,
                    resolvedLayerId,
                    resolvedOrderBase + 4,
                    out Transform smokeTr);
                impactSmokePuffs[i] = new ImpactSmokePuffEntry
                {
                    transform = smokeTr,
                    renderer = smokeSr,
                    active = false
                };
            }
            activeImpactSmokePuffCount = 0;

            EnsureAmbientCourtAndCelebrationParticlePools(strikeExplosionWorldRootTransform, resolvedLayerId, resolvedOrderBase);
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

        public bool TryGetActiveSpikeTelemetry(
            out string speedPlain,
            out string heightPlain,
            out int spikeTier,
            out float alpha,
            out float scale)
        {
            speedPlain = cachedSimSpeedPlainText ?? string.Empty;
            heightPlain = cachedSimHeightPlainText ?? string.Empty;
            spikeTier = activeSpikeTier;
            alpha = 0f;
            scale = 1f;
            if (!Application.isPlaying || !showSimSpeedPopup || simSpeedPopupTimer <= 0f || string.IsNullOrEmpty(speedPlain))
            {
                return false;
            }
            float elapsed = Mathf.Max(0f, SimSpeedPopupDurationSeconds - simSpeedPopupTimer);
            ComputeSimSpeedPopupAnimation(elapsed, out scale, out _, out alpha);
            return scale > 0.01f && alpha > 0.01f;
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

            // V3 Non-Occluding Anime Supersonic Double-Shockwave Ring + 12 Radial Speed Ticks!
            // 100% transparent interior (r < 0.58) so the athlete's face, eyes, and striking hand remain razor-clear at contact!
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f || r < 0.52f)
                    {
                        handCartoonSmokeRingTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float outerRim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.042f) * 0.84f;
                    float innerRim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.68f) / 0.028f) * 0.56f;
                    float angle = Mathf.Atan2(ny, nx);
                    float spokeWave = Mathf.Abs(Mathf.Cos(angle * 6f));
                    float radialTick = (r >= 0.60f && r <= 0.96f)
                        ? Mathf.Pow(spokeWave, 18f) * Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) / 0.18f) * 0.65f
                        : 0f;

                    float alpha = Mathf.Clamp01(Mathf.Max(outerRim, Mathf.Max(innerRim, radialTick)));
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
            float starburstScaleMul = isSpikeAction ? GetSpikeTierStarburstScaleMultiplier(activeSpikeTier) : 1.00f;
            LastHandStarburstScaleMultiplier = starburstScaleMul;

            float strikeSpeedKmh = precomputedSpeedKmh >= 0f
                ? precomputedSpeedKmh
                : ComputeStrikeDisplayedSpeedKmh(ball, isSpikeAction, out _, out _, out _, out _);
            LastStrikeComputedSpeedKmh = strikeSpeedKmh;

            bool allowFlightRings = !(isSpikeAction && activeSpikeTier == 1);
            bool autoDualRings = enableSecondFlightSonicRing || (isSpikeAction && activeSpikeTier >= 3);

            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null)
            {
                armSecondFlightSonicRingForCurrentStrike =
                    allowFlightRings && ball.stateFrame == -1 && strikeSpeedKmh > flightSonicRingMinSpeedKmh && autoDualRings;
                return;
            }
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

            Color starburstTint = !isSpikeAction
                ? Color.white
                : (activeSpikeTier == 1
                    ? new Color(0.84f, 0.97f, 1.00f, 1f)
                    : (activeSpikeTier == 3 ? new Color(1.00f, 0.88f, 0.56f, 1f) : new Color(1.00f, 0.97f, 0.82f, 1f)));
            SpawnHandStrikeExplosion(strikeContactWorldPos, flightDir2D, starburstScaleMul, starburstTint);

            if (allowFlightRings && ball.stateFrame == -1 && strikeSpeedKmh > flightSonicRingMinSpeedKmh)
            {
                ArmStrikeFlightSonicTracking(ballWorld, flightDir2D, strikeSpeedKmh, isSpikeAction, autoDualRings);
            }
            else
            {
                DisarmStrikeFlightSonicTracking();
            }
        }

        private void SpawnHandStrikeExplosion(
            Vector3 strikeContactWorldPos,
            Vector2 flightDir2D,
            float scaleMultiplier = 1.0f,
            Color? coreTintOverride = null)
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
            handExplosionScaleMultipliers[idx] = Mathf.Max(0.2f, scaleMultiplier);
            handExplosionCoreColors[idx] = coreTintOverride ?? Color.white;
            handExplosionActive[idx] = true;
            HandStrikeExplosionSpawnCount++;
            EvaluateHandStrikeExplosionEntry(idx);
        }

        private void ArmStrikeFlightSonicTracking(
            Vector3 originWorld,
            Vector2 initialFlightDir2D,
            float ballSpeedAbs,
            bool isSpikeAction,
            bool armSecondRing)
        {
            isStrikeFlightSonicTrackingActive = true;
            isStrikeFlightFromSpikeAction = isSpikeAction;
            armSecondFlightSonicRingForCurrentStrike = armSecondRing;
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
            armSecondFlightSonicRingForCurrentStrike = false;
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

            float secondMilestoneDist = (isStrikeFlightFromSpikeAction && !enableSecondFlightSonicRing)
                ? Mathf.Min(flightSonicRingDistance2Units, Tier3DualFlightSonicRingMaxDist2Units)
                : flightSonicRingDistance2Units;
            if (!spawnedFlightSonicMilestone2 && armSecondFlightSonicRingForCurrentStrike && flightDistanceTraveled >= secondMilestoneDist)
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
            if (powerClimaxRingElapsed >= 0f) return true;
            if (animeImpactFlashElapsed >= 0f) return true;
            if (activeImpactSmokePuffCount > 0) return true;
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
            if (powerClimaxRingElapsed >= 0f)
            {
                powerClimaxRingElapsed += dt;
                EvaluatePowerClimaxFlashRing();
            }

            if (animeImpactFlashElapsed >= 0f)
            {
                animeImpactFlashElapsed += dt;
                EvaluateAnimeImpactFlash();
            }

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

            if (activeImpactSmokePuffCount > 0)
            {
                for (int i = 0; i < ImpactSmokePuffPoolSize; i++)
                {
                    if (!impactSmokePuffs[i].active) continue;
                    AdvanceAndEvaluateImpactSmokePuffEntry(i, dt);
                }
            }
        }

        private void EvaluateHandStrikeExplosionEntry(int idx)
        {
            float elapsed = handExplosionElapsed[idx];
            float scaleMul = handExplosionScaleMultipliers[idx] > 0.01f ? handExplosionScaleMultipliers[idx] : 1f;
            Color tint = handExplosionCoreColors[idx].a > 0.01f ? handExplosionCoreColors[idx] : Color.white;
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
                    float scale = Mathf.Lerp(handCoreStarburstStartScale, handCoreStarburstEndScale, ease) * scaleMul;
                    float alpha = 1f - u;
                    coreTr.localScale = new Vector3(scale, scale, 1f);
                    coreSr.color = new Color(tint.r, tint.g, tint.b, alpha);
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
                    float scale = Mathf.Lerp(handSmokeRingStartScale, handSmokeRingEndScale, ease) * Mathf.Lerp(1f, scaleMul, 0.75f);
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
                    smokeSr.color = new Color(tint.r, tint.g, tint.b, alpha);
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
            powerClimaxRingElapsed = -1f;
            if (powerClimaxRingRenderer != null) powerClimaxRingRenderer.enabled = false;
            animeImpactFlashElapsed = -1f;
            if (animeImpactFlashRenderer != null) animeImpactFlashRenderer.enabled = false;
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
            activeImpactSmokePuffCount = 0;
            for (int i = 0; i < ImpactSmokePuffPoolSize; i++)
            {
                impactSmokePuffs[i].active = false;
                impactSmokePuffs[i].elapsed = 0f;
                if (impactSmokePuffs[i].renderer != null)
                {
                    impactSmokePuffs[i].renderer.enabled = false;
                }
            }
        }

        private float NextImpactSmokeUnit01()
        {
            impactSmokeDeterministicCounter++;
            uint h = (uint)lastProcessedTick * 747796405u + impactSmokeDeterministicCounter * 2891336453u + 1013904223u;
            h ^= h >> 16;
            h *= 2246822519u;
            h ^= h >> 13;
            return (h & 0xFFFFu) * (1f / 65535f);
        }

        private void EmitMidAirSpikeSmokePuffs(Vector3 burstPos, Vector3 initialFlashDir, SimActionState state)
        {
            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null)
            {
                return;
            }
            if (strikeExplosionWorldRootTransform == null || impactSmokePuffs[0].renderer == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            int tier = state == SimActionState.SpikeLight
                ? 1
                : (state == SimActionState.SpikeMedium ? 2 : 3);
            int totalCount = tier == 1
                ? SpikeLightMidAirSmokePuffCount
                : (tier == 2 ? SpikeMediumMidAirSmokePuffCount : SpikeStrongMidAirSmokePuffCount);
            int backBlastCount = tier >= 3 ? 3 : 2;
            int coneVaporCount = totalCount - backBlastCount;
            float tierScale = tier == 1
                ? SpikeLightSmokeScaleMultiplier
                : (tier == 2 ? SpikeMediumSmokeScaleMultiplier : SpikeStrongSmokeScaleMultiplier);

            Vector2 forwardDir = new Vector2(initialFlashDir.x, initialFlashDir.y);
            if (forwardDir.sqrMagnitude < 0.0001f)
            {
                forwardDir = new Vector2(spikeDirectionSign * 0.85f, -0.52f).normalized;
            }
            else
            {
                forwardDir.Normalize();
            }
            float baseForwardDeg = Mathf.Atan2(forwardDir.y, forwardDir.x) * Mathf.Rad2Deg;

            // Subtle translucent anime air-shear wisp tint (alpha 0.34 -> 0.0, never obscures athlete face!)
            Color smokeColor = tier == 1
                ? new Color(0.75f, 0.96f, 1.00f, 0.34f)
                : (tier == 2
                    ? new Color(1.00f, 0.92f, 0.68f, 0.34f)
                    : new Color(1.00f, 0.78f, 0.62f, 0.36f));
            tierScale *= 0.54f;

            Vector2 origin2D = new Vector2(burstPos.x, burstPos.y);

            // 1) 2-3 fast back-blast / radial puffs bursting perpendicular & slightly behind -initialFlashDir
            for (int i = 0; i < backBlastCount; i++)
            {
                float u0 = NextImpactSmokeUnit01();
                float u1 = NextImpactSmokeUnit01();
                float u2 = NextImpactSmokeUnit01();
                float relDeg;
                if (backBlastCount == 2)
                {
                    float sign = i == 0 ? 1f : -1f;
                    relDeg = sign * Mathf.Lerp(112f, 148f, u0);
                }
                else
                {
                    relDeg = i == 0
                        ? Mathf.Lerp(108f, 138f, u0)
                        : (i == 1 ? -Mathf.Lerp(108f, 138f, u0) : Mathf.Lerp(164f, 196f, u0));
                }

                float rad = (baseForwardDeg + relDeg) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                float speed = Mathf.Lerp(2.4f, 4.8f, u1) * Mathf.Lerp(0.92f, 1.12f, (tier - 1) * 0.5f);
                float drag = Mathf.Lerp(7.2f, 7.9f, u2);
                float startScale = Mathf.Lerp(0.24f, 0.34f, u0) * tierScale;
                float endScale = Mathf.Lerp(0.68f, 1.02f, u1) * tierScale;
                float duration = Mathf.Lerp(0.24f, 0.34f, u2);
                float angVel = ((i & 1) == 0 ? 1f : -1f) * Mathf.Lerp(105f, 175f, u1);
                float startAngle = u0 * 360f;

                SpawnImpactSmokePuff(
                    origin2D + dir * 0.05f,
                    dir * speed,
                    drag,
                    startAngle,
                    angVel,
                    duration,
                    startScale,
                    endScale,
                    smokeColor);
            }

            // 2) 3-6 shock-ring vapor puffs fanning along the strike cone (+-35..+-115 deg from initialFlashDir)
            for (int i = 0; i < coneVaporCount; i++)
            {
                float u0 = NextImpactSmokeUnit01();
                float u1 = NextImpactSmokeUnit01();
                float u2 = NextImpactSmokeUnit01();
                float sideSign = (i & 1) == 0 ? 1f : -1f;
                int pairIdx = i >> 1;
                int pairMax = Mathf.Max(1, (coneVaporCount + 1) >> 1);
                float bandT = pairMax > 1 ? pairIdx / (float)(pairMax - 1) : 0.5f;
                float coneAbsDeg = Mathf.Clamp(Mathf.Lerp(38f, 108f, bandT) + Mathf.Lerp(-8f, 8f, u0), 35f, 115f);
                float rad = (baseForwardDeg + sideSign * coneAbsDeg) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                float speed = Mathf.Lerp(2.2f, 4.5f, u1) * Mathf.Lerp(0.90f, 1.15f, (tier - 1) * 0.5f);
                float drag = Mathf.Lerp(7.1f, 7.8f, u2);
                float startScale = Mathf.Lerp(0.22f, 0.34f, u0) * tierScale;
                float endScale = Mathf.Lerp(0.62f, 1.05f, u1) * tierScale;
                float duration = Mathf.Lerp(0.25f, 0.36f, u2);
                float angVel = -sideSign * Mathf.Lerp(90f, 180f, u0);
                float startAngle = u1 * 360f;

                SpawnImpactSmokePuff(
                    origin2D + dir * 0.07f,
                    dir * speed,
                    drag,
                    startAngle,
                    angVel,
                    duration,
                    startScale,
                    endScale,
                    smokeColor);
            }
        }

        private void EmitFloorImpactSmokePuffs(Vector3 contact, bool isJumpSpikeOrSpikeLanding, float speedKmhForTilt)
        {
            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null)
            {
                return;
            }
            if (strikeExplosionWorldRootTransform == null || impactSmokePuffs[0].renderer == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            bool isHeavySlam = isJumpSpikeOrSpikeLanding || speedKmhForTilt >= HeavyFloorImpactSmokeSpeedThresholdKmh;
            float forwardSign = Mathf.Abs(spikeDirectionSign) > 0.01f ? Mathf.Sign(spikeDirectionSign) : 1f;

            if (isHeavySlam)
            {
                int puffCount = (speedKmhForTilt >= 100f || activeSpikeTier >= 3) ? 6 : 4;
                int halfCount = puffCount >> 1;
                // Warm chalk-ivory tint #FAF6EE, alpha 0.85 -> 0
                Color floorSmokeCol = new Color(0.980f, 0.965f, 0.933f, 0.48f);

                for (int i = 0; i < puffCount; i++)
                {
                    float sideSign = i < halfCount ? -1f : 1f;
                    int sideIdx = i < halfCount ? i : (i - halfCount);
                    float layerT = halfCount > 1 ? sideIdx / (float)(halfCount - 1) : 0.5f;
                    float u0 = NextImpactSmokeUnit01();
                    float u1 = NextImpactSmokeUnit01();
                    float u2 = NextImpactSmokeUnit01();

                    bool isForwardSkidSide = (sideSign * forwardSign) > 0f;
                    float forwardBias = isForwardSkidSide ? 1.25f : 1.00f;

                    float vxMag = Mathf.Lerp(0.90f, 2.10f, Mathf.Clamp01(layerT * 0.78f + u0 * 0.22f)) * forwardBias;
                    float vy = Mathf.Lerp(0.20f, 0.65f, Mathf.Clamp01((1f - layerT) * 0.65f + u1 * 0.35f));
                    float drag = Mathf.Lerp(5.2f, 5.8f, u2);
                    float spawnX = contact.x + sideSign * Mathf.Lerp(0.06f, 0.24f, layerT) * forwardBias;
                    float spawnY = contact.y + Mathf.Lerp(0.06f, 0.17f, u0);
                    float startScale = Mathf.Lerp(0.12f, 0.18f, u1) * (isForwardSkidSide ? 1.12f : 1.00f);
                    float endScale = Mathf.Lerp(0.38f, 0.62f, Mathf.Clamp01(layerT * 0.60f + u2 * 0.40f)) *
                                     (isForwardSkidSide ? 1.18f : 1.00f);
                    float duration = Mathf.Lerp(0.18f, 0.27f, u1);
                    float angVel = -sideSign * Mathf.Lerp(95f, 168f, u0);

                    SpawnImpactSmokePuff(
                        new Vector2(spawnX, spawnY),
                        new Vector2(sideSign * vxMag, vy),
                        drag,
                        u2 * 360f,
                        angVel,
                        duration,
                        startScale,
                        endScale,
                        floorSmokeCol);
                }
            }
            else
            {
                // Normal non-spike floor drop: 4 subtle compact floor dust puffs
                Color lightFloorSmokeCol = new Color(0.980f, 0.965f, 0.933f, 0.58f);
                for (int i = 0; i < 4; i++)
                {
                    float sideSign = i < 2 ? -1f : 1f;
                    int sideIdx = i & 1;
                    float u0 = NextImpactSmokeUnit01();
                    float u1 = NextImpactSmokeUnit01();
                    float vxMag = Mathf.Lerp(1.05f, 1.95f, sideIdx * 0.65f + u0 * 0.35f);
                    float vy = Mathf.Lerp(0.20f, 0.48f, u1);
                    float spawnX = contact.x + sideSign * Mathf.Lerp(0.04f, 0.14f, sideIdx);
                    float spawnY = contact.y + Mathf.Lerp(0.05f, 0.10f, u0);
                    float angVel = -sideSign * Mathf.Lerp(85f, 135f, u1);

                    SpawnImpactSmokePuff(
                        new Vector2(spawnX, spawnY),
                        new Vector2(sideSign * vxMag, vy),
                        5.5f,
                        u0 * 360f,
                        angVel,
                        0.24f,
                        0.16f,
                        0.46f,
                        lightFloorSmokeCol);
                }
            }
        }

        private void SpawnImpactSmokePuff(
            Vector2 worldPos,
            Vector2 velocity,
            float drag,
            float initialAngleDeg,
            float angularVelocityDeg,
            float duration,
            float startScale,
            float endScale,
            Color baseColor)
        {
            int idx = nextImpactSmokePuffCursor;
            nextImpactSmokePuffCursor = (idx + 1) % ImpactSmokePuffPoolSize;

            ref ImpactSmokePuffEntry entry = ref impactSmokePuffs[idx];
            if (entry.renderer == null || entry.transform == null)
            {
                return;
            }

            if (!entry.active)
            {
                activeImpactSmokePuffCount++;
            }

            entry.position = worldPos;
            entry.velocity = velocity;
            entry.drag = Mathf.Max(0.1f, drag);
            entry.angleDeg = initialAngleDeg;
            entry.angularVelocity = angularVelocityDeg;
            entry.elapsed = 0f;
            entry.duration = Mathf.Max(0.05f, duration);
            entry.startScale = Mathf.Max(0.02f, startScale);
            entry.endScale = Mathf.Max(entry.startScale, endScale);
            entry.baseColor = baseColor;
            entry.active = true;
            ImpactSmokePuffSpawnCount++;

            ApplyImpactSmokePuffVisual(ref entry);
        }

        private void AdvanceAndEvaluateImpactSmokePuffEntry(int idx, float dt)
        {
            ref ImpactSmokePuffEntry entry = ref impactSmokePuffs[idx];
            if (entry.renderer == null || entry.transform == null)
            {
                if (entry.active)
                {
                    entry.active = false;
                    activeImpactSmokePuffCount = Mathf.Max(0, activeImpactSmokePuffCount - 1);
                }
                return;
            }

            entry.elapsed += dt;
            if (entry.elapsed >= entry.duration)
            {
                entry.renderer.enabled = false;
                entry.active = false;
                activeImpactSmokePuffCount = Mathf.Max(0, activeImpactSmokePuffCount - 1);
                return;
            }

            if (dt > 0f)
            {
                float damping = Mathf.Exp(-entry.drag * dt);
                float stepFactor = entry.drag > 0.001f ? (1f - damping) / entry.drag : dt;
                entry.position += entry.velocity * stepFactor;
                entry.velocity *= damping;
                entry.angleDeg += entry.angularVelocity * dt;
            }

            ApplyImpactSmokePuffVisual(ref entry);
        }

        private static void ApplyImpactSmokePuffVisual(ref ImpactSmokePuffEntry entry)
        {
            float u = Mathf.Clamp01(entry.elapsed / entry.duration);
            float inv = 1f - u;
            float cubicEaseOut = 1f - inv * inv * inv;
            float scale = Mathf.Lerp(entry.startScale, entry.endScale, cubicEaseOut);

            float fadeT = u <= 0.14f ? 1f : Mathf.Clamp01(1f - (u - 0.14f) / 0.86f);
            float alpha = entry.baseColor.a * (fadeT * fadeT);

            entry.transform.position = new Vector3(entry.position.x, entry.position.y, 0f);
            entry.transform.localRotation = Quaternion.Euler(0f, 0f, entry.angleDeg);
            entry.transform.localScale = new Vector3(scale, scale, 1f);
            entry.renderer.color = new Color(entry.baseColor.r, entry.baseColor.g, entry.baseColor.b, alpha);
            entry.renderer.enabled = alpha > 0.004f;
        }

        private Sprite CreateStylizedAnimeSmokePuffSprite()
        {
            const int N = ImpactSmokePuffTextureSize;
            impactSmokePuffTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_StylizedAnimeSmokePuffTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // 5 overlapping round cloud lobes forming a crisp 2D anime smoke/dust silhouette (not a blurry circle)
            Vector2 c0 = new Vector2(0.00f, 0.04f);
            Vector2 c1 = new Vector2(-0.34f, 0.16f);
            Vector2 c2 = new Vector2(0.33f, 0.18f);
            Vector2 c3 = new Vector2(-0.27f, -0.22f);
            Vector2 c4 = new Vector2(0.29f, -0.20f);
            const float r0 = 0.50f;
            const float r1 = 0.40f;
            const float r2 = 0.38f;
            const float r3 = 0.36f;
            const float r4 = 0.37f;

            Color brightWarmIvory = new Color(1.000f, 0.992f, 0.972f, 1f);
            Color midCreamWhite = new Color(0.955f, 0.958f, 0.965f, 1f);
            Color coolGrayBelly = new Color(0.765f, 0.796f, 0.839f, 1f);
            Color crispRimContour = new Color(0.665f, 0.702f, 0.757f, 1f);

            for (int y = 0; y < N; y++)
            {
                float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    Vector2 p = new Vector2(nx, ny);

                    float u0 = Vector2.Distance(p, c0) / r0;
                    float u1 = Vector2.Distance(p, c1) / r1;
                    float u2 = Vector2.Distance(p, c2) / r2;
                    float u3 = Vector2.Distance(p, c3) / r3;
                    float u4 = Vector2.Distance(p, c4) / r4;

                    float minU = u0;
                    if (u1 < minU) minU = u1;
                    if (u2 < minU) minU = u2;
                    if (u3 < minU) minU = u3;
                    if (u4 < minU) minU = u4;

                    if (minU >= 1.0f)
                    {
                        impactSmokePuffTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Crisp 85% -> 100% soft-feathered anime cloud edge
                    float alpha;
                    if (minU <= 0.85f)
                    {
                        alpha = 1.0f;
                    }
                    else
                    {
                        float edgeT = Mathf.Clamp01((1.0f - minU) / 0.15f);
                        alpha = edgeT * edgeT * (3f - 2f * edgeT);
                    }

                    // Upper-lit anime 2-tone cel volume + subtle cool-gray bottom shading & lobe contour
                    float domeHeight = Mathf.Clamp01(1.0f - minU * minU);
                    float lightTerm = Mathf.Clamp01(0.56f + ny * 0.52f + domeHeight * 0.28f);
                    Color bodyCol;
                    if (lightTerm >= 0.68f)
                    {
                        float hiT = Mathf.Clamp01((lightTerm - 0.68f) / 0.32f);
                        bodyCol = Color.Lerp(midCreamWhite, brightWarmIvory, hiT);
                    }
                    else
                    {
                        float lowT = Mathf.Clamp01(lightTerm / 0.68f);
                        bodyCol = Color.Lerp(coolGrayBelly, midCreamWhite, lowT * lowT * (3f - 2f * lowT));
                    }

                    // Subtle outer contour shading near 80%..98% radius so puffs read crisply on bright wood floors too
                    if (minU > 0.78f)
                    {
                        float rimT = Mathf.Clamp01((minU - 0.78f) / 0.20f) * 0.34f;
                        bodyCol = Color.Lerp(bodyCol, crispRimContour, rimT);
                    }

                    bodyCol.a = alpha;
                    impactSmokePuffTexture.SetPixel(x, y, bodyCol);
                }
            }

            impactSmokePuffTexture.Apply();
            Sprite sp = Sprite.Create(
                impactSmokePuffTexture,
                new Rect(0, 0, N, N),
                new Vector2(0.5f, 0.5f),
                N);
            sp.name = "P04_StylizedAnimeSmokePuffSprite";
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        public void TriggerPowerClimaxPresentation(Vector3 strikeWorldPos)
        {
            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null)
            {
                powerClimaxRingElapsed = 0f;
                PowerClimaxFlashCount++;
                return;
            }

            if (strikeExplosionWorldRootTransform == null || powerClimaxRingRenderer == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            if (powerClimaxRingTransform != null && powerClimaxRingRenderer != null)
            {
                powerClimaxRingTransform.position = new Vector3(strikeWorldPos.x, strikeWorldPos.y, 0f);
                powerClimaxRingTransform.localRotation = Quaternion.identity;
                powerClimaxRingElapsed = 0f;
                PowerClimaxFlashCount++;
                EvaluatePowerClimaxFlashRing();
            }

            if (Application.isPlaying)
            {
                GetCachedCameraFollow()?.TriggerPowerClimaxImpulse();
            }
        }

        private void TriggerAnimeImpactFlash(Vector3 worldPos, float baseAngleDeg, float scaleMul)
        {
            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null)
            {
                animeImpactFlashElapsed = 0f;
                animeImpactFlashScaleMul = scaleMul;
                AnimeImpactFlashCount++;
                return;
            }

            if (strikeExplosionWorldRootTransform == null || animeImpactFlashRenderer == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            if (animeImpactFlashTransform != null && animeImpactFlashRenderer != null)
            {
                strikeDeterministicCounter++;
                float jitterDeg = ((strikeDeterministicCounter & 3u) - 1.5f) * 9.5f;
                animeImpactFlashTransform.position = new Vector3(worldPos.x, worldPos.y, 0f);
                animeImpactFlashTransform.localRotation = Quaternion.Euler(0f, 0f, baseAngleDeg + jitterDeg);
                animeImpactFlashElapsed = 0f;
                animeImpactFlashScaleMul = Mathf.Max(0.25f, scaleMul);
                AnimeImpactFlashCount++;
                EvaluateAnimeImpactFlash();
            }
        }

        private void EvaluateAnimeImpactFlash()
        {
            if (animeImpactFlashRenderer == null || animeImpactFlashTransform == null)
            {
                animeImpactFlashElapsed = -1f;
                return;
            }

            if (animeImpactFlashElapsed < 0f || animeImpactFlashElapsed >= AnimeImpactFlashDurationSeconds)
            {
                animeImpactFlashElapsed = -1f;
                animeImpactFlashRenderer.enabled = false;
                return;
            }

            float u = Mathf.Clamp01(animeImpactFlashElapsed / AnimeImpactFlashDurationSeconds);
            float peakScale = AnimeImpactFlashPeakScale * animeImpactFlashScaleMul;
            float scale;
            float alpha;
            if (u < 0.42f)
            {
                // Frame 1: Full high-contrast dark-rimmed white-gold burst
                float popT = u / 0.42f;
                scale = peakScale * Mathf.Lerp(0.88f, 1.00f, popT);
                alpha = 1.0f;
            }
            else
            {
                // Frame 2-3: Rapid star collapse & fade
                float collapseT = (u - 0.42f) / 0.58f;
                float inv = 1f - collapseT;
                scale = peakScale * Mathf.Lerp(0.24f, 1.00f, inv * inv);
                alpha = inv * inv;
            }

            animeImpactFlashTransform.localScale = new Vector3(scale, scale, 1f);
            animeImpactFlashRenderer.color = new Color(1f, 1f, 1f, alpha);
            animeImpactFlashRenderer.enabled = alpha > 0.005f;
        }

        private Sprite CreateAnimeImpactFlashSprite()
        {
            const int N = StrikeExplosionTextureSize;
            animeImpactFlashTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_AnimeImpactFlashTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // 8-ray asymmetric anime impact flash with crisp dark outer rim + blazing white-gold core
            float[] rayTipRadii = { 0.98f, 0.66f, 0.89f, 0.61f, 0.96f, 0.70f, 0.87f, 0.63f };
            float[] rayAngleShifts = { 0.00f, 0.035f, -0.025f, 0.045f, -0.015f, 0.030f, -0.035f, 0.020f };
            const int RayCount = 8;
            const float ValleyRadius = 0.19f;
            Color darkOuterRim = new Color(0.08f, 0.04f, 0.03f, 0.96f);
            Color solarGoldCore = new Color(1.00f, 0.88f, 0.32f, 1.00f);
            Color blazingWhiteCore = new Color(1.00f, 0.99f, 0.96f, 1.00f);

            var pixels = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                int rowOffset = y * N;
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f)
                    {
                        pixels[rowOffset + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float angle01 = (Mathf.Atan2(ny, nx) + Mathf.PI) / (2f * Mathf.PI);
                    float scaled = angle01 * RayCount;
                    int rayIdx = Mathf.FloorToInt(scaled) % RayCount;
                    if (rayIdx < 0) rayIdx += RayCount;
                    float frac = Mathf.Clamp01((scaled - Mathf.Floor(scaled)) + rayAngleShifts[rayIdx]);
                    float distFromTip = Mathf.Abs(frac - 0.5f) * 2f;
                    float outerRadius = Mathf.Lerp(rayTipRadii[rayIdx], ValleyRadius, Mathf.Pow(distFromTip, 0.46f));
                    float signedInside = outerRadius - r;
                    if (signedInside <= 0f)
                    {
                        pixels[rowOffset + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float edgeAlpha = Mathf.Clamp01(signedInside / 0.028f);
                    float rimToGold = Mathf.Clamp01((signedInside - 0.022f) / 0.055f);
                    float goldToWhite = Mathf.Clamp01((signedInside - 0.075f) / 0.110f);
                    float centerHotspot = Mathf.Clamp01(1f - r / 0.24f);
                    Color col = Color.Lerp(darkOuterRim, solarGoldCore, rimToGold);
                    col = Color.Lerp(col, blazingWhiteCore, Mathf.Max(goldToWhite, centerHotspot));
                    col.a *= edgeAlpha;
                    pixels[rowOffset + x] = col;
                }
            }

            animeImpactFlashTexture.SetPixels32(pixels);
            animeImpactFlashTexture.Apply(false, false);
            Sprite sp = Sprite.Create(animeImpactFlashTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_AnimeImpactFlashSprite";
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        private void EmitCharacterNormalJumpTakeoff(SimulationEntityRecord character)
        {
            if (PlayPolyphonicSfx(normalJumpTakeoffClip, normalJumpTakeoffVolume, 1.0f, allowPitchVariation: true))
            {
                NormalJumpTakeoffSoundCount++;
            }

            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null && courtDustParticles == null)
            {
                return;
            }
            if (strikeExplosionWorldRootTransform == null || impactSmokePuffs[0].renderer == null || courtDustParticles == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            float footX = character.hasPosition ? SimulationEntityReader.AnchorWorld(character).x : 0f;
            float footY = CourtGeometry.ToWorldY(CourtGeometry.FloorY) + 0.04f;
            Color takeoffPuffCol = new Color(0.97f, 0.95f, 0.90f, 0.64f);

            for (int i = 0; i < NormalJumpTakeoffDustPuffCount; i++)
            {
                float sideSign = i < 2 ? -1f : 1f;
                int layerIdx = i & 1;
                float u0 = NextImpactSmokeUnit01();
                float u1 = NextImpactSmokeUnit01();
                float vx = sideSign * Mathf.Lerp(0.85f, 1.65f, layerIdx * 0.6f + u0 * 0.4f);
                float vy = Mathf.Lerp(0.18f, 0.42f, u1);
                SpawnImpactSmokePuff(
                    new Vector2(footX + sideSign * (0.05f + layerIdx * 0.07f), footY),
                    new Vector2(vx, vy),
                    5.8f,
                    u0 * 360f,
                    -sideSign * Mathf.Lerp(90f, 145f, u1),
                    0.22f,
                    0.14f,
                    0.38f,
                    takeoffPuffCol);
            }

            if (courtDustParticles != null)
            {
                courtDustParticles.Play(true);
                for (int i = 0; i < 3; i++)
                {
                    float u = i - 1f;
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = new Vector3(footX + u * 0.11f, footY, 0f),
                        velocity = new Vector3(u * 0.72f, 0.24f, 0f),
                        startLifetime = 0.22f,
                        startSize = 0.14f,
                        startColor = takeoffPuffCol
                    };
                    courtDustParticles.Emit(emit, 1);
                }
            }
        }

        private void EmitGuardBreakShatterVfx(SimulationEntityRecord character, SimulationEntityRecord ball)
        {
            Vector3 ballWorld = ball.hasPosition ? SimulationEntityReader.AnchorWorld(ball) : currentBallWorldPos;
            Vector3 contactPos = ballWorld;
            if (character.hasPosition && character.hasSize)
            {
                Vector3 charAnchor = SimulationEntityReader.AnchorWorld(character);
                Vector3 forearmPos = new Vector3(
                    charAnchor.x,
                    charAnchor.y + SimulationEntityReader.ToWorldLength(character.sizeY) * 0.58f,
                    0f);
                contactPos = Vector3.Lerp(forearmPos, ballWorld, 0.60f);
            }

            Color crimsonCol = new Color(1.000f, 0.353f, 0.212f, 0.92f); // #FF5A36
            Color amberCol = new Color(1.000f, 0.702f, 0.278f, 0.90f);   // #FFB347

            if (Application.isPlaying || strikeExplosionWorldRootTransform != null)
            {
                if (strikeExplosionWorldRootTransform == null || impactSmokePuffs[0].renderer == null)
                {
                    int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                    int baseOrder = trail != null ? trail.sortingOrder : 1;
                    EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
                }

                Vector2 center2D = new Vector2(contactPos.x, contactPos.y);
                for (int i = 0; i < GuardBreakSmokePuffCount; i++)
                {
                    float u0 = NextImpactSmokeUnit01();
                    float u1 = NextImpactSmokeUnit01();
                    float angleRad = ((i / (float)GuardBreakSmokePuffCount) * 2f * Mathf.PI) + (u0 - 0.5f) * 0.35f;
                    Vector2 dir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
                    float speed = Mathf.Lerp(2.10f, 3.85f, u1);
                    Color puffCol = (i & 1) == 0 ? crimsonCol : amberCol;
                    SpawnImpactSmokePuff(
                        center2D + dir * 0.06f,
                        dir * speed,
                        6.8f,
                        u0 * 360f,
                        ((i & 1) == 0 ? 1f : -1f) * Mathf.Lerp(120f, 195f, u1),
                        0.28f,
                        0.20f,
                        0.64f,
                        puffCol);
                }
            }

            if (impactParticles != null)
            {
                impactParticles.Play(true);
                for (int i = 0; i < GuardBreakWarningSparkCount; i++)
                {
                    float angleRad = (i / (float)GuardBreakWarningSparkCount) * Mathf.PI * 2f + 0.22f;
                    float speed = (i & 1) == 0 ? 2.45f : 1.75f;
                    Vector3 dir3 = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f);
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = contactPos + dir3 * 0.05f,
                        velocity = dir3 * speed,
                        startLifetime = 0.24f,
                        startSize = (i & 1) == 0 ? 0.17f : 0.13f,
                        startColor = (i & 1) == 0 ? crimsonCol : amberCol
                    };
                    impactParticles.Emit(emit, 1);
                }
            }
        }

        private void EmitSecondaryDeadBallFloorBounce(SimulationEntityRecord ball, int secondaryBounceIndex)
        {
            float bounceVol = secondaryBounceIndex == 1
                ? 0.42f
                : (secondaryBounceIndex == 2 ? 0.22f : 0.11f);
            float bouncePitch = 1.03f + secondaryBounceIndex * 0.04f;
            if (PlayPolyphonicSfx(groundClip, bounceVol, bouncePitch, allowPitchVariation: true))
            {
                SecondaryGroundBounceCount++;
            }

            TriggerBallSquashStretch(new Vector2(1.12f, 0.89f), 0f, FloorBallSquashDurationSeconds);

            if (!Application.isPlaying && strikeExplosionWorldRootTransform == null)
            {
                return;
            }
            if (strikeExplosionWorldRootTransform == null || impactSmokePuffs[0].renderer == null)
            {
                int sortingLayerId = trail != null ? trail.sortingLayerID : 0;
                int baseOrder = trail != null ? trail.sortingOrder : 1;
                EnsureStrikeExplosionAndFlightRingPools(sortingLayerId, baseOrder);
            }

            Vector3 anchor = SimulationEntityReader.AnchorWorld(ball);
            float floorWorldY = CourtGeometry.ToWorldY(CourtGeometry.FloorY) + 0.03f;
            int puffCount = secondaryBounceIndex == 1 ? 3 : 2;
            float attenScale = secondaryBounceIndex == 1 ? 1.0f : (secondaryBounceIndex == 2 ? 0.82f : 0.68f);
            Color microDustCol = new Color(0.98f, 0.96f, 0.92f, 0.48f * attenScale);

            for (int i = 0; i < puffCount; i++)
            {
                float sideSign = (i == 0) ? -1f : ((i == 1) ? 1f : (ball.ballSpeed >= 0f ? 1f : -1f));
                float u0 = NextImpactSmokeUnit01();
                float u1 = NextImpactSmokeUnit01();
                float vx = sideSign * Mathf.Lerp(0.65f, 1.25f, u0) * attenScale;
                float vy = Mathf.Lerp(0.12f, 0.28f, u1) * attenScale;
                SpawnImpactSmokePuff(
                    new Vector2(anchor.x + sideSign * 0.05f, floorWorldY),
                    new Vector2(vx, vy),
                    6.0f,
                    u0 * 360f,
                    -sideSign * 95f,
                    0.20f,
                    0.12f * attenScale,
                    0.32f * attenScale,
                    microDustCol);
            }
        }

        private void EvaluatePowerClimaxFlashRing()
        {
            if (powerClimaxRingRenderer == null || powerClimaxRingTransform == null)
            {
                powerClimaxRingElapsed = -1f;
                return;
            }

            if (powerClimaxRingElapsed < 0f || powerClimaxRingElapsed >= PowerClimaxFlashDurationSeconds)
            {
                powerClimaxRingElapsed = -1f;
                powerClimaxRingRenderer.enabled = false;
                return;
            }

            float u = Mathf.Clamp01(powerClimaxRingElapsed / PowerClimaxFlashDurationSeconds);
            float inv = 1f - u;
            float easeOut = 1f - inv * inv * inv;
            float scale = Mathf.Lerp(PowerClimaxFlashStartScale, PowerClimaxFlashEndScale, easeOut);
            float alpha = inv * inv * 0.96f;
            powerClimaxRingTransform.localScale = new Vector3(scale, scale, 1f);
            powerClimaxRingRenderer.color = new Color(1f, 1f, 1f, alpha);
            powerClimaxRingRenderer.enabled = alpha > 0.005f;
        }

        private Sprite CreatePowerClimaxRingSprite()
        {
            const int N = StrikeExplosionTextureSize;
            powerClimaxRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_PowerClimaxRingTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Crisp hollow Crimson-Gold (#FF4D2E outer halo + #FDE047 inner solar rim) impact flash ring (zero center clutter)
            Color solarGold = new Color(0.992f, 0.878f, 0.278f, 1f);
            Color crimsonCoral = new Color(1.000f, 0.302f, 0.180f, 1f);
            const float InnerGoldRadius = 0.78f;
            const float OuterCrimsonRadius = 0.88f;

            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1.0f || r < 0.62f)
                    {
                        powerClimaxRingTexture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float goldBand = Mathf.Exp(-Mathf.Pow((r - InnerGoldRadius) / 0.036f, 2f));
                    float crimsonBand = Mathf.Exp(-Mathf.Pow((r - OuterCrimsonRadius) / 0.052f, 2f));
                    float edgeMask = Mathf.Clamp01((1.0f - r) / 0.045f);
                    float alpha = Mathf.Clamp01((goldBand + crimsonBand * 0.85f) * edgeMask);
                    Color col = Color.Lerp(crimsonCoral, solarGold, Mathf.Clamp01(goldBand / Mathf.Max(0.01f, goldBand + crimsonBand * 0.65f)));
                    col.a = alpha;
                    powerClimaxRingTexture.SetPixel(x, y, col);
                }
            }

            powerClimaxRingTexture.Apply();
            Sprite sp = Sprite.Create(powerClimaxRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_PowerClimaxRingSprite";
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        private void EnsureAmbientCourtAndCelebrationParticlePools(Transform worldRoot, int sortingLayerId, int baseOrder)
        {
            if (softPuffParticleTexture == null)
            {
                const int N = SoftPuffParticleTextureSize;
                softPuffParticleTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
                {
                    name = "P04_SoftPuffParticleTex",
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
                        float r2 = nx * nx + ny * ny;
                        if (r2 >= 1f)
                        {
                            softPuffParticleTexture.SetPixel(x, y, Color.clear);
                            continue;
                        }
                        float falloff = 1f - r2;
                        softPuffParticleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, falloff * falloff));
                    }
                }
                softPuffParticleTexture.Apply();
            }

            if (softPuffParticleMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null)
                {
                    softPuffParticleMaterial = new Material(shader)
                    {
                        name = "P04_SoftPuffParticleMat",
                        hideFlags = HideFlags.HideAndDontSave,
                        mainTexture = softPuffParticleTexture
                    };
                }
            }

            Material matToUse = softPuffParticleMaterial != null ? softPuffParticleMaterial : feedbackMaterial;
            if (softPuffParticleMaterial != null)
            {
                if (impactParticles != null)
                {
                    var impR = impactParticles.GetComponent<ParticleSystemRenderer>();
                    if (impR != null) impR.sharedMaterial = softPuffParticleMaterial;
                }
                if (whiffParticles != null)
                {
                    var whfR = whiffParticles.GetComponent<ParticleSystemRenderer>();
                    if (whfR != null) whfR.sharedMaterial = softPuffParticleMaterial;
                }
            }

            if (courtDustParticles == null)
            {
                courtDustParticles = CreateWorldPooledParticleSystem(
                    worldRoot,
                    "P04_CourtDustParticles",
                    48,
                    gravityModifier: -0.06f,
                    matToUse,
                    sortingLayerId,
                    Mathf.Max(1, baseOrder - 1),
                    expandOverLifetime: true);
            }

            if (netCordSparkParticles == null)
            {
                netCordSparkParticles = CreateWorldPooledParticleSystem(
                    worldRoot,
                    "P04_NetCordSparkParticles",
                    24,
                    gravityModifier: 0.35f,
                    matToUse,
                    sortingLayerId,
                    baseOrder + 6,
                    expandOverLifetime: false);
            }

            if (victoryConfettiParticles == null)
            {
                victoryConfettiParticles = CreateWorldPooledParticleSystem(
                    worldRoot,
                    "P04_VictoryConfettiParticles",
                    64,
                    gravityModifier: 0.32f,
                    feedbackMaterial != null ? feedbackMaterial : matToUse,
                    sortingLayerId,
                    baseOrder + 9,
                    expandOverLifetime: false);
            }
        }

        private static ParticleSystem CreateWorldPooledParticleSystem(
            Transform parent,
            string objectName,
            int maxParticles,
            float gravityModifier,
            Material sharedMat,
            int sortingLayerId,
            int sortingOrder,
            bool expandOverLifetime)
        {
            Transform existing = parent.Find(objectName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 1.0f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravityModifier;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var colLifetime = ps.colorOverLifetime;
            colLifetime.enabled = true;
            var alphaFade = new Gradient();
            alphaFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colLifetime.color = new ParticleSystem.MinMaxGradient(alphaFade);

            var sizeLifetime = ps.sizeOverLifetime;
            sizeLifetime.enabled = true;
            sizeLifetime.size = expandOverLifetime
                ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 1.45f))
                : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.35f));

            var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                psRenderer.sortingLayerID = sortingLayerId;
                psRenderer.sortingOrder = sortingOrder;
                if (sharedMat != null) psRenderer.sharedMaterial = sharedMat;
            }
            return ps;
        }

        public void EmitCharacterLandingDust(SimulationEntityRecord character)
        {
            if (courtDustParticles == null)
            {
                EnsureVfxPoolsInitializedForTesting();
            }
            if (courtDustParticles == null) return;

            float footX = character.hasPosition ? SimulationEntityReader.AnchorWorld(character).x : 0f;
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            Vector3 feetPos = new Vector3(footX, floorY + 0.03f, 0f);
            Color warmChalkA = new Color(0.96f, 0.93f, 0.87f, 0.62f);
            Color warmChalkB = new Color(0.91f, 0.85f, 0.76f, 0.50f);

            courtDustParticles.Play(true);
            for (int i = 0; i < LandingDustPuffCount; i++)
            {
                float u = (i / (float)(LandingDustPuffCount - 1)) * 2f - 1f; // -1 .. +1 across feet
                float vx = u * 0.92f;
                float vy = 0.22f + (1f - Mathf.Abs(u)) * 0.18f;
                var emit = new ParticleSystem.EmitParams
                {
                    position = feetPos + new Vector3(u * 0.16f, 0f, 0f),
                    velocity = new Vector3(vx, vy, 0f),
                    startLifetime = 0.28f + (i % 2) * 0.06f,
                    startSize = 0.18f + (1f - Mathf.Abs(u)) * 0.06f,
                    startColor = (i % 2 == 0) ? warmChalkA : warmChalkB
                };
                courtDustParticles.Emit(emit, 1);
            }
            LandingDustBurstCount++;
        }

        public void EmitCharacterSlideDust(SimulationEntityRecord character, SimulationEntityRecord prevCharacter)
        {
            if (courtDustParticles == null)
            {
                EnsureVfxPoolsInitializedForTesting();
            }
            if (courtDustParticles == null) return;

            float footX = character.hasPosition ? SimulationEntityReader.AnchorWorld(character).x : 0f;
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            float moveDx = (character.hasPosition && prevCharacter.hasPosition) ? (character.posX - prevCharacter.posX) : 0f;
            float slideDir = Mathf.Abs(moveDx) > 0.2f
                ? Mathf.Sign(moveDx)
                : (character.facingDirection != 0 ? Mathf.Sign(character.facingDirection) : 1f);
            float plumeDir = -slideDir; // Floor skid kicks chalk plume behind the sliding player

            Vector3 skidOrigin = new Vector3(footX - slideDir * 0.10f, floorY + 0.03f, 0f);
            Color skidChalkA = new Color(0.97f, 0.94f, 0.88f, 0.68f);
            Color skidChalkB = new Color(0.90f, 0.83f, 0.72f, 0.54f);

            courtDustParticles.Play(true);
            for (int i = 0; i < SlideDustPuffCount; i++)
            {
                float t = i / (float)(SlideDustPuffCount - 1);
                float speedX = Mathf.Lerp(0.55f, 1.65f, t) * plumeDir;
                float speedY = Mathf.Lerp(0.14f, 0.56f, 1f - Mathf.Abs(t - 0.4f));
                var emit = new ParticleSystem.EmitParams
                {
                    position = skidOrigin + new Vector3(plumeDir * t * 0.28f, t * 0.04f, 0f),
                    velocity = new Vector3(speedX, speedY, 0f),
                    startLifetime = Mathf.Lerp(0.26f, 0.42f, t),
                    startSize = Mathf.Lerp(0.15f, 0.25f, 1f - t * 0.4f),
                    startColor = (i % 2 == 0) ? skidChalkA : skidChalkB
                };
                courtDustParticles.Emit(emit, 1);
            }
            SlideDustBurstCount++;
        }

        public void EmitNetImpactSparkAndRipple(float hitWorldY, float directionSign)
        {
            if (netCordSparkParticles == null)
            {
                EnsureVfxPoolsInitializedForTesting();
            }

            float netWorldX = CourtGeometry.ToWorldX(CourtGeometry.NetX);
            Vector3 cordPos = new Vector3(netWorldX, hitWorldY, 0f);
            float reboundSign = directionSign < 0f ? 1f : -1f;

            if (netCordSparkParticles != null)
            {
                Color whiteSpark = new Color(1.00f, 1.00f, 1.00f, 0.96f);
                Color goldSpark = new Color(0.992f, 0.878f, 0.278f, 0.94f);
                netCordSparkParticles.Play(true);
                for (int i = 0; i < NetCordSparkParticleCount; i++)
                {
                    float frac = i / (float)(NetCordSparkParticleCount - 1);
                    float angle = Mathf.Lerp(-0.72f * Mathf.PI, 0.72f * Mathf.PI, frac);
                    float speed = (i % 2 == 0) ? 1.85f : 1.25f;
                    Vector3 vel = new Vector3(
                        Mathf.Cos(angle) * speed * 0.65f + reboundSign * 0.55f,
                        Mathf.Sin(angle) * speed,
                        0f);
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = cordPos,
                        velocity = vel,
                        startLifetime = 0.18f + (i % 3) * 0.03f,
                        startSize = (i % 2 == 0) ? 0.14f : 0.10f,
                        startColor = (i % 2 == 0) ? whiteSpark : goldSpark
                    };
                    netCordSparkParticles.Emit(emit, 1);
                }
                NetCordSparkBurstCount++;
            }

            if (cachedSceneNetView != null)
            {
                cachedSceneNetView.TriggerNetRipple(hitWorldY, directionSign);
            }
            else if (cachedSceneCourtLineRenderer != null)
            {
                cachedSceneCourtLineRenderer.TriggerNetRipple(hitWorldY, directionSign);
            }
        }

        public void EmitMatchVictoryConfetti()
        {
            if (victoryConfettiParticles == null)
            {
                EnsureVfxPoolsInitializedForTesting();
            }
            if (victoryConfettiParticles == null) return;

            Camera mainCam = GetCachedMainCamera();
            float centerX = mainCam != null ? mainCam.transform.position.x : CourtGeometry.ToWorldX(CourtGeometry.NetX);
            float baseUpperY = mainCam != null && mainCam.orthographic
                ? mainCam.transform.position.y + mainCam.orthographicSize * 0.42f
                : 3.85f;

            Color confettiGold = new Color(0.984f, 0.749f, 0.141f, 0.98f);   // #FBBF24
            Color confettiStar = new Color(0.992f, 0.878f, 0.278f, 0.98f);   // #FDE047
            Color confettiIvory = new Color(1.000f, 0.984f, 0.922f, 0.96f);  // #FFFBEB
            Color confettiCyan = new Color(0.404f, 0.910f, 0.976f, 0.96f);   // #67E8F9

            victoryConfettiParticles.Play(true);
            for (int i = 0; i < VictoryConfettiParticleCount; i++)
            {
                float u = i / (float)(VictoryConfettiParticleCount - 1);
                float spreadX = Mathf.Lerp(-5.20f, 5.20f, u);
                float waveY = Mathf.Sin(u * Mathf.PI * 3f) * 0.45f;
                float vx = (u - 0.5f) * 2.10f + ((i % 3) - 1) * 0.35f;
                float vy = 1.35f + (i % 4) * 0.42f;
                Color col = (i & 3) == 0
                    ? confettiGold
                    : ((i & 3) == 1 ? confettiIvory : ((i & 3) == 2 ? confettiCyan : confettiStar));
                var emit = new ParticleSystem.EmitParams
                {
                    position = new Vector3(centerX + spreadX, baseUpperY + waveY, 0f),
                    velocity = new Vector3(vx, vy, 0f),
                    rotation = (i * 37f) % 360f,
                    angularVelocity = (i % 2 == 0 ? 1f : -1f) * (140f + (i % 5) * 35f),
                    startLifetime = 1.20f + (i % 4) * 0.14f,
                    startSize = (i % 3 == 0) ? 0.17f : 0.13f,
                    startColor = col
                };
                victoryConfettiParticles.Emit(emit, 1);
            }
            VictoryConfettiBurstCount++;
        }

        private void EnsureSpikeAssistTargetRingHierarchy()
        {
            Transform expectedParent = transform.parent;
            if (spikeAssistTargetRingRootObject != null &&
                spikeAssistTargetRingRootTransform != null &&
                spikeAssistTargetRingRootTransform.parent == expectedParent &&
                spikeAssistHollowRingSprite != null &&
                spikeAssistGuideRingSprite != null &&
                spikeAssistInnerRingMpb != null &&
                spikeAssistOuterRingMpb != null &&
                spikeAssistGuideRingMpb != null &&
                spikeAssistGuideRingRenderer != null &&
                spikeAssistInnerRingRenderer != null &&
                spikeAssistOuterRingRenderer != null)
            {
                return;
            }

            if (spikeAssistTargetRingRootTransform == null)
            {
                Transform existingRoot = expectedParent != null
                    ? expectedParent.Find(SpikeAssistTargetRingRootName)
                    : transform.Find(SpikeAssistTargetRingRootName);
                spikeAssistTargetRingRootObject = existingRoot != null
                    ? existingRoot.gameObject
                    : new GameObject(SpikeAssistTargetRingRootName);
                spikeAssistTargetRingRootTransform = spikeAssistTargetRingRootObject.transform;
                if (expectedParent != null)
                {
                    spikeAssistTargetRingRootTransform.SetParent(expectedParent, false);
                }
                else if (gameObject.scene.IsValid() && spikeAssistTargetRingRootObject.scene != gameObject.scene)
                {
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(spikeAssistTargetRingRootObject, gameObject.scene);
                }
                if ((gameObject.hideFlags & HideFlags.HideAndDontSave) != 0)
                {
                    spikeAssistTargetRingRootObject.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            else if (spikeAssistTargetRingRootTransform.parent != expectedParent && expectedParent != null)
            {
                spikeAssistTargetRingRootTransform.SetParent(expectedParent, false);
            }

            if (spikeAssistHollowRingSprite == null)
            {
                spikeAssistHollowRingSprite = CreateSpikeAssistHollowRingSprite();
            }
            if (spikeAssistGuideRingSprite == null)
            {
                spikeAssistGuideRingSprite = CreateSpikeAssistGuideRingSprite();
            }

            if (spikeAssistInnerRingMpb == null) spikeAssistInnerRingMpb = new MaterialPropertyBlock();
            if (spikeAssistOuterRingMpb == null) spikeAssistOuterRingMpb = new MaterialPropertyBlock();
            if (spikeAssistGuideRingMpb == null) spikeAssistGuideRingMpb = new MaterialPropertyBlock();

            if (!hasCachedSpikeAssistBallSpriteRenderer)
            {
                hasCachedSpikeAssistBallSpriteRenderer = true;
                cachedSpikeAssistBallSpriteRenderer = GetComponent<SpriteRenderer>();
            }
            SpriteRenderer ballSprite = cachedSpikeAssistBallSpriteRenderer;
            int sortingLayerId = ballSprite != null ? ballSprite.sortingLayerID : (trail != null ? trail.sortingLayerID : 0);
            int ballOrder = ballSprite != null ? ballSprite.sortingOrder : (trail != null ? trail.sortingOrder + 1 : 2);
            int guideOrder = ballOrder - 1;
            int innerOrder = ballOrder - 1;
            int outerOrder = ballOrder + 1;

            if (spikeAssistGuideRingRenderer == null)
            {
                spikeAssistGuideRingRenderer = GetOrCreateChildOverlayRenderer(
                    spikeAssistTargetRingRootTransform,
                    SpikeAssistGuideRingName,
                    spikeAssistGuideRingSprite,
                    sortingLayerId,
                    guideOrder,
                    out spikeAssistGuideRingTransform);
                spikeAssistGuideRingRenderer.color = Color.white;
            }
            if (spikeAssistInnerRingRenderer == null)
            {
                spikeAssistInnerRingRenderer = GetOrCreateChildOverlayRenderer(
                    spikeAssistTargetRingRootTransform,
                    SpikeAssistInnerRingName,
                    spikeAssistHollowRingSprite,
                    sortingLayerId,
                    innerOrder,
                    out spikeAssistInnerRingTransform);
                spikeAssistInnerRingRenderer.color = Color.white;
            }
            if (spikeAssistOuterRingRenderer == null)
            {
                spikeAssistOuterRingRenderer = GetOrCreateChildOverlayRenderer(
                    spikeAssistTargetRingRootTransform,
                    SpikeAssistOuterRingName,
                    spikeAssistHollowRingSprite,
                    sortingLayerId,
                    outerOrder,
                    out spikeAssistOuterRingTransform);
                spikeAssistOuterRingRenderer.color = Color.white;
            }
        }

        private void AnchorSpikeAssistTargetRingRootWorldTransform()
        {
            if (spikeAssistTargetRingRootTransform == null) return;
            Transform ringParent = spikeAssistTargetRingRootTransform.parent;
            float parentScaleX = ringParent != null ? Mathf.Max(0.001f, Mathf.Abs(ringParent.lossyScale.x)) : 1f;
            float parentScaleY = ringParent != null ? Mathf.Max(0.001f, Mathf.Abs(ringParent.lossyScale.y)) : 1f;
            spikeAssistTargetRingRootTransform.position = cachedSpikeAssistTargetWorldPos;
            spikeAssistTargetRingRootTransform.rotation = Quaternion.identity;
            spikeAssistTargetRingRootTransform.localScale = new Vector3(1f / parentScaleX, 1f / parentScaleY, 1f);
        }

        private void HideSpikeAssistTargetRing()
        {
            isSpikeAssistTargetRingVisible = false;
            activeSpikeAssistRingPhase = 0;
            currentSpikeAssistOuterToInnerScaleRatio = 1f;
            currentSpikeAssistTargetSimCenter = Vector2.zero;
            if (spikeAssistInnerRingRenderer != null) spikeAssistInnerRingRenderer.enabled = false;
            if (spikeAssistOuterRingRenderer != null) spikeAssistOuterRingRenderer.enabled = false;
            if (spikeAssistGuideRingRenderer != null) spikeAssistGuideRingRenderer.enabled = false;
            if (spikeAssistTargetRingRootObject != null && spikeAssistTargetRingRootObject.activeSelf)
            {
                spikeAssistTargetRingRootObject.SetActive(false);
            }
        }

        private void UpdateSpikeAssistTargetRingState(SimulationDataTable table, SimulationEntityRecord ball)
        {
            if (!enableSpikeAssistTargetRing || !SpikeNativeBridge.GetSpikeAssistEnabled() ||
                table == null || !table.IsInitialized)
            {
                HideSpikeAssistTargetRing();
                return;
            }

            SimulationMatchRecord match = table.MatchRecord;
            if (match.finished ||
                !ball.hasPosition || !ball.hasBallGameplayState || !ball.hasBallTrajectory ||
                ball.stateFrame != -1 ||
                ball.trajectoryType != ParabolaTrajectoryTypeId ||
                !(ball.trajA < -ParabolaCurvatureEpsilon) ||
                !(Mathf.Abs(ball.ballSpeed) > SpikeAssistMinBallSpeedSim))
            {
                HideSpikeAssistTargetRing();
                return;
            }

            bool hasPlayer = table.TryGetEntity(SimulationDataTable.ENTITY_PLAYER, out SimulationEntityRecord player);
            float charW = (hasPlayer && player.hasSize && player.sizeX > 0f) ? player.sizeX : SpikeAssistFallbackCharWidthSim;
            float charH = (hasPlayer && player.hasSize && player.sizeY > 0f) ? player.sizeY : SpikeAssistFallbackCharHeightSim;
            _ = charW;
            float ballHalf = (ball.hasSize && ball.sizeX > 0f) ? (ball.sizeX * 0.5f) : SpikeAssistFallbackBallHalfSim;

            float staminaRatio = Mathf.Clamp01(table.PlayerStaminaPercent * 0.01f);
            float jumpFatigueMult = Mathf.Lerp(SpikeAssistStaminaMinJumpMultiplier, 1.0f, staminaRatio);
            bool hasStats = SpikeNativeBridge.TryGetCharacterStats(0u, out _, out _, out _, out float rawJump);
            float jumpStat = (hasStats && rawJump > 1.0f)
                ? Mathf.Max(SpikeAssistMinJumpStat, rawJump * jumpFatigueMult)
                : SpikeAssistBaseJumpStat;
            float rawMultReality = SpikeNativeBridge.GetMultiplierReality();
            float multReality = (!float.IsNaN(rawMultReality) && rawMultReality > 0.01f) ? rawMultReality : 1.0f;

            int resolvedPhase = 0;
            float resolvedCenterSimX = 0f;
            float resolvedCenterSimY = 0f;
            float resolvedTicksRemaining = 0f;
            float resolvedMaxPreviewTicks = SpikeAssistPhase2MaxPreviewTicks;
            float resolvedMaxValidTicks = SpikeAssistPhase2MaxValidTicks;
            float dynamicJumpGuideScaleMultiplier = SpikeAssistJumpGuideScaleMultiplier;

            // Phase 2 Solver (Priority 1 — High Ball on Left Court after Bump / Set / AttackServe Toss -> Airborne Spike Sweet Spot)
            // Matches jump-adaptive C++ TrySolvePlayerSpikeAssistSweetSpot bit-for-bit.
            bool canAttemptPhase2 =
                (match.touchCount > 0u && match.lastTouchEntity >= 0 && match.lastTouchEntity < NativeCharactersPerSide) ||
                (match.touchCount == 0u && match.servingTeam == 0);
            if (canAttemptPhase2)
            {
                float maxLift = (jumpStat / SpikeAssistMaxRefJumpStat) * (SpikeAssistMaxJumpHeightAt200Px - 0.5f * charH) * multReality;
                float idealPlayerY = SpikeAssistSimMinY + SpikeAssistTargetJumpRatio * maxLift;
                float minUnlockPlayerY = SpikeAssistSimMinY + SpikeAssistMinSpikeHeightRatio * maxLift;
                float shoulderOffsetY = (0.5f + 0.005f * SpikeAssistSpikeHeightPercentChange) * charH;
                float minUnlockShoulderY = minUnlockPlayerY + shoulderOffsetY;
                float idealBallPosY = idealPlayerY + shoulderOffsetY + SpikeAssistSweetDyPx - ballHalf;
                float minValidBallPosY = minUnlockShoulderY - SpikeAssistMinBelowShoulderPx - ballHalf;
                if (ball.trajC >= minValidBallPosY + 4.0f)
                {
                    float sweetBallPosY = Mathf.Min(idealBallPosY, ball.trajC - 6.0f);
                    float dxVertex = Mathf.Sqrt(Mathf.Max(0f, (sweetBallPosY - ball.trajC) / ball.trajA));
                    float sweetBallPosX = -ball.trajB + ((ball.ballSpeed >= 0f) ? dxVertex : -dxVertex);
                    float ticksRemaining = (sweetBallPosX - ball.posX) / ball.ballSpeed;
                    float sweetBallCenterX = sweetBallPosX + ballHalf;
                    float sweetBallCenterY = sweetBallPosY + ballHalf;

                    int jumpUpFrames = Mathf.Max(1, Mathf.RoundToInt(0.45f * (jumpStat / SpikeAssistBaseJumpStat) * SimTicksPerSecond));
                    float maxPeakShoulderY = idealPlayerY + shoulderOffsetY;
                    float targetShoulderY = Mathf.Clamp(sweetBallCenterY - SpikeAssistSweetDyPx, minUnlockShoulderY, maxPeakShoulderY);
                    float targetJumpRatio = maxLift > 1e-3f
                        ? Mathf.Clamp((targetShoulderY - SpikeAssistSimMinY - shoulderOffsetY) / maxLift, SpikeAssistMinSpikeHeightRatio, SpikeAssistTargetJumpRatio)
                        : SpikeAssistTargetJumpRatio;
                    float ascentTimeRatio = targetJumpRatio <= 0.80f
                        ? (0.70f * (targetJumpRatio / 0.80f))
                        : (0.70f + 0.30f * ((targetJumpRatio - 0.80f) / 0.20f));
                    // When character's 100% peak shoulder is significantly higher than the ball's sweet spot,
                    // guide jumping up through 100% peak + apex hang (6 ticks) and striking on descent instead of a cramped 80% jump.
                    float idealLeadTicks = (targetJumpRatio < 0.96f)
                        ? Mathf.Max(4.0f, jumpUpFrames + 6.0f + (1.0f - ascentTimeRatio) * jumpUpFrames)
                        : Mathf.Max(4.0f, ascentTimeRatio * jumpUpFrames);
                    float phase2MaxPreviewTicks = Mathf.Max(SpikeAssistPhase2MaxPreviewTicks, idealLeadTicks * 2.20f);
                    float phase2MaxValidTicks = Mathf.Max(SpikeAssistPhase2MaxValidTicks, phase2MaxPreviewTicks + 35.0f);

                    if (ticksRemaining >= SpikeAssistMinDisplayTicksRemaining &&
                        ticksRemaining <= phase2MaxValidTicks &&
                        sweetBallCenterX >= SpikeAssistPhase2MinCenterSimX &&
                        sweetBallCenterX <= SpikeAssistPhase2MaxCenterSimX)
                    {
                        resolvedPhase = 2;
                        resolvedCenterSimX = sweetBallCenterX;
                        resolvedCenterSimY = sweetBallCenterY;
                        resolvedTicksRemaining = ticksRemaining;
                        resolvedMaxPreviewTicks = phase2MaxPreviewTicks;
                        resolvedMaxValidTicks = phase2MaxValidTicks;
                        dynamicJumpGuideScaleMultiplier = Mathf.Lerp(
                            1.0f,
                            SpikeAssistOuterMaxScaleMultiplier,
                            Mathf.Clamp01(idealLeadTicks / resolvedMaxPreviewTicks));
                    }
                }
            }

            // Phase 1 Solver (Priority 2 — Opponent Ball Flying Toward Player Court -> Standing Hand-Height Receive Ring)
            if (resolvedPhase == 0)
            {
                bool opponentBallFlyingLeft =
                    ball.ballSpeed < -SpikeAssistMinBallSpeedSim &&
                    ((match.touchCount == 0u && match.servingTeam == 1) ||
                     match.lastTouchEntity >= NativeCharactersPerSide);
                if (opponentBallFlyingLeft)
                {
                    float receiveCenterY = SpikeAssistSimMinY + SpikeAssistPhase1StandingHandRatio * charH;
                    float receiveBallPosY = receiveCenterY - ballHalf;
                    if (ball.trajC >= receiveBallPosY + 4.0f)
                    {
                        float dxVertex = Mathf.Sqrt(Mathf.Max(0f, (receiveBallPosY - ball.trajC) / ball.trajA));
                        float receiveBallPosX = -ball.trajB - dxVertex;
                        float receiveCenterX = receiveBallPosX + ballHalf;
                        float receiveCenterYFinal = receiveBallPosY + ballHalf;
                        float ticksRemaining = (receiveBallPosX - ball.posX) / ball.ballSpeed;
                        if (receiveCenterX >= SpikeAssistPhase1MinCenterSimX &&
                            receiveCenterX <= SpikeAssistPhase1MaxCenterSimX &&
                            ticksRemaining >= SpikeAssistMinDisplayTicksRemaining &&
                            ticksRemaining <= SpikeAssistPhase1MaxValidTicks)
                        {
                            resolvedPhase = 1;
                            resolvedCenterSimX = receiveCenterX;
                            resolvedCenterSimY = receiveCenterYFinal;
                            resolvedTicksRemaining = ticksRemaining;
                            resolvedMaxPreviewTicks = SpikeAssistPhase1MaxPreviewTicks;
                            resolvedMaxValidTicks = SpikeAssistPhase1MaxValidTicks;
                        }
                    }
                }
            }

            if (resolvedPhase == 0)
            {
                HideSpikeAssistTargetRing();
                return;
            }

            EnsureSpikeAssistTargetRingHierarchy();
            if (spikeAssistTargetRingRootObject != null && !spikeAssistTargetRingRootObject.activeSelf)
            {
                spikeAssistTargetRingRootObject.SetActive(true);
            }

            float clampedTicks = Mathf.Max(SpikeAssistMinDisplayTicksRemaining, resolvedTicksRemaining);
            float positiveTicks = Mathf.Max(0f, clampedTicks);
            float u = Mathf.Clamp01(positiveTicks / Mathf.Max(1f, resolvedMaxPreviewTicks));
            float outerToInnerRatio = Mathf.Lerp(1.0f, SpikeAssistOuterMaxScaleMultiplier, u);
            if (positiveTicks > resolvedMaxPreviewTicks && resolvedMaxValidTicks > resolvedMaxPreviewTicks)
            {
                float overflowFrac = Mathf.Clamp01(
                    (positiveTicks - resolvedMaxPreviewTicks) / (resolvedMaxValidTicks - resolvedMaxPreviewTicks));
                outerToInnerRatio += SpikeAssistOuterOverflowMaxAddition * overflowFrac;
            }

            isSpikeAssistTargetRingVisible = true;
            activeSpikeAssistRingPhase = resolvedPhase;
            currentSpikeAssistOuterToInnerScaleRatio = outerToInnerRatio;
            currentSpikeAssistTargetSimCenter = new Vector2(resolvedCenterSimX, resolvedCenterSimY);
            cachedSpikeAssistTargetWorldPos = new Vector3(
                CourtGeometry.ToWorldX(resolvedCenterSimX),
                CourtGeometry.ToWorldY(resolvedCenterSimY),
                SpikeAssistTargetRingWorldZ);

            AnchorSpikeAssistTargetRingRootWorldTransform();

            float lockOnProximity = 1f - Mathf.Clamp01(Mathf.Abs(clampedTicks) / 5.0f);
            float lockOnPulse = 1f + 0.05f * lockOnProximity;
            float innerWorldScale = SpikeAssistInnerRingWorldScale * lockOnPulse;
            float outerWorldScale = innerWorldScale * outerToInnerRatio;
            float postZeroFade = clampedTicks < 0f
                ? Mathf.Clamp01(1f - (-clampedTicks / Mathf.Abs(SpikeAssistMinDisplayTicksRemaining)))
                : 1f;

            Color innerColor;
            Color outerColor;
            Color guideColor;
            float guideWorldScale;
            if (resolvedPhase == 2)
            {
                // Phase 2 Palette: Warm Gold-Amber (#FFC83D) -> Hot Flame (#FF6B2B) -> Flame-White (#FFF4D2) when u <= 0.25f
                Color goldAmber = new Color(1.000f, 0.784f, 0.239f, 1f);
                Color hotFlame = new Color(1.000f, 0.420f, 0.169f, 1f);
                Color flameWhite = new Color(1.000f, 0.957f, 0.824f, 1f);
                Color phaseTint = u <= 0.25f
                    ? Color.Lerp(flameWhite, hotFlame, Mathf.Clamp01(u / 0.25f))
                    : Color.Lerp(hotFlame, goldAmber, Mathf.Clamp01((u - 0.25f) / 0.75f));

                innerColor = Color.Lerp(phaseTint, flameWhite, lockOnProximity * 0.65f);
                innerColor.a = 0.96f * postZeroFade;

                outerColor = phaseTint;
                outerColor.a = Mathf.Lerp(0.98f, 0.76f, u) * postZeroFade;

                guideWorldScale = innerWorldScale * dynamicJumpGuideScaleMultiplier;
                float jumpWindowGlow = 1f - Mathf.Clamp01(Mathf.Abs(outerToInnerRatio - dynamicJumpGuideScaleMultiplier) / 0.40f);
                guideColor = Color.Lerp(goldAmber, flameWhite, jumpWindowGlow * 0.70f);
                guideColor.a = Mathf.Lerp(0.40f, 0.82f, jumpWindowGlow) * postZeroFade;
            }
            else
            {
                // Phase 1 Palette: Cool Cyan-Teal (#2EE6FF) -> Crisp Emerald-White (#80FFDF -> #FFFFFF) as u -> 0
                Color cyanTeal = new Color(0.180f, 0.902f, 1.000f, 1f);
                Color emeraldMint = new Color(0.502f, 1.000f, 0.875f, 1f);
                Color pureWhite = new Color(1.000f, 1.000f, 1.000f, 1f);
                Color phaseTint = u <= 0.25f
                    ? Color.Lerp(pureWhite, emeraldMint, Mathf.Clamp01(u / 0.25f))
                    : Color.Lerp(emeraldMint, cyanTeal, Mathf.Clamp01((u - 0.25f) / 0.75f));

                innerColor = Color.Lerp(phaseTint, pureWhite, lockOnProximity * 0.60f);
                innerColor.a = 0.94f * postZeroFade;

                outerColor = phaseTint;
                outerColor.a = Mathf.Lerp(0.96f, 0.72f, u) * postZeroFade;

                guideWorldScale = innerWorldScale;
                guideColor = Color.Lerp(cyanTeal, pureWhite, 0.50f);
                guideColor.a = 0.52f * postZeroFade;
            }

            if (spikeAssistInnerRingRenderer != null && spikeAssistInnerRingTransform != null)
            {
                spikeAssistInnerRingTransform.localPosition = Vector3.zero;
                spikeAssistInnerRingTransform.localRotation = Quaternion.identity;
                spikeAssistInnerRingTransform.localScale = new Vector3(innerWorldScale, innerWorldScale, 1f);
                spikeAssistInnerRingMpb.SetColor(SpikeAssistShaderColorPropId, innerColor);
                spikeAssistInnerRingRenderer.SetPropertyBlock(spikeAssistInnerRingMpb);
                spikeAssistInnerRingRenderer.enabled = innerColor.a > 0.01f;
            }

            if (spikeAssistOuterRingRenderer != null && spikeAssistOuterRingTransform != null)
            {
                spikeAssistOuterRingTransform.localPosition = Vector3.zero;
                spikeAssistOuterRingTransform.localRotation = Quaternion.identity;
                spikeAssistOuterRingTransform.localScale = new Vector3(outerWorldScale, outerWorldScale, 1f);
                spikeAssistOuterRingMpb.SetColor(SpikeAssistShaderColorPropId, outerColor);
                spikeAssistOuterRingRenderer.SetPropertyBlock(spikeAssistOuterRingMpb);
                spikeAssistOuterRingRenderer.enabled = outerColor.a > 0.01f;
            }

            if (spikeAssistGuideRingRenderer != null && spikeAssistGuideRingTransform != null)
            {
                spikeAssistGuideRingTransform.localPosition = Vector3.zero;
                spikeAssistGuideRingTransform.localRotation = Quaternion.identity;
                spikeAssistGuideRingTransform.localScale = new Vector3(guideWorldScale, guideWorldScale, 1f);
                spikeAssistGuideRingMpb.SetColor(SpikeAssistShaderColorPropId, guideColor);
                spikeAssistGuideRingRenderer.SetPropertyBlock(spikeAssistGuideRingMpb);
                spikeAssistGuideRingRenderer.enabled = guideColor.a > 0.01f;
            }
        }

        private Sprite CreateSpikeAssistHollowRingSprite()
        {
            const int N = SpikeAssistRingTextureSize;
            spikeAssistHollowRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_SpikeAssistHollowRingTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            const float ringCenterR = 0.86f;
            const float coreHalfWidth = 0.045f;
            const float outlineHalfWidth = 0.092f;
            const float aaFeather = 0.025f;
            Color darkOutline = new Color(0.03f, 0.04f, 0.07f, 1f);

            var pixels = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                int rowOffset = y * N;
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float dist = Mathf.Abs(r - ringCenterR);
                    if (dist > outlineHalfWidth + aaFeather)
                    {
                        pixels[rowOffset + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01(1.0f - (dist - outlineHalfWidth) / aaFeather);
                    float coreFactor = Mathf.Clamp01(1.0f - (dist - coreHalfWidth) / aaFeather);
                    Color col = Color.Lerp(darkOutline, Color.white, coreFactor);
                    col.a = outerAlpha * Mathf.Lerp(0.88f, 1.00f, coreFactor);
                    pixels[rowOffset + x] = col;
                }
            }

            spikeAssistHollowRingTexture.SetPixels32(pixels);
            spikeAssistHollowRingTexture.Apply(false, false);
            Sprite sp = Sprite.Create(spikeAssistHollowRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_SpikeAssistHollowRingSprite";
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        private Sprite CreateSpikeAssistGuideRingSprite()
        {
            const int N = SpikeAssistRingTextureSize;
            spikeAssistGuideRingTexture = new Texture2D(N, N, TextureFormat.RGBA32, false)
            {
                name = "P04_SpikeAssistGuideRingTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            const float ringCenterR = 0.86f;
            const float ringCoreHalfW = 0.022f;
            const float ringOutHalfW = 0.048f;
            const float dotCoreR = 0.055f;
            const float dotOutR = 0.105f;
            const float aaFeather = 0.024f;
            const int dashCount = 12;
            Color darkOutline = new Color(0.03f, 0.04f, 0.07f, 1f);

            var pixels = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                float ny = (y - (N - 1) * 0.5f) / (N * 0.5f);
                int rowOffset = y * N;
                for (int x = 0; x < N; x++)
                {
                    float nx = (x - (N - 1) * 0.5f) / (N * 0.5f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    if (r <= dotOutR + aaFeather)
                    {
                        float dotAlpha = Mathf.Clamp01(1.0f - (r - dotOutR) / aaFeather);
                        float dotWhite = Mathf.Clamp01(1.0f - (r - dotCoreR) / aaFeather);
                        Color dc = Color.Lerp(darkOutline, Color.white, dotWhite);
                        dc.a = dotAlpha * Mathf.Lerp(0.84f, 0.98f, dotWhite);
                        pixels[rowOffset + x] = dc;
                        continue;
                    }

                    float dist = Mathf.Abs(r - ringCenterR);
                    if (dist > ringOutHalfW + aaFeather)
                    {
                        pixels[rowOffset + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float angle01 = (Mathf.Atan2(ny, nx) + Mathf.PI) / (2.0f * Mathf.PI);
                    float dashPhase = Mathf.Repeat(angle01 * dashCount, 1.0f);
                    float dashDistFromCenter = Mathf.Abs(dashPhase - 0.5f);
                    float dashMask = Mathf.Clamp01((0.32f - dashDistFromCenter) / 0.06f);
                    if (dashMask <= 0.004f)
                    {
                        pixels[rowOffset + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float radialAlpha = Mathf.Clamp01(1.0f - (dist - ringOutHalfW) / aaFeather);
                    float coreFactor = Mathf.Clamp01(1.0f - (dist - ringCoreHalfW) / aaFeather);
                    Color col = Color.Lerp(darkOutline, Color.white, coreFactor);
                    col.a = radialAlpha * dashMask * Mathf.Lerp(0.80f, 0.96f, coreFactor);
                    pixels[rowOffset + x] = col;
                }
            }

            spikeAssistGuideRingTexture.SetPixels32(pixels);
            spikeAssistGuideRingTexture.Apply(false, false);
            Sprite sp = Sprite.Create(spikeAssistGuideRingTexture, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            sp.name = "P04_SpikeAssistGuideRingSprite";
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        private static void DestroyOwned(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
