using System;
using System.Linq.Expressions;
using System.Reflection;
using UnityEngine;
using Presentation.State;
using Assets.Table;
using Native;

namespace Presentation.Character
{
    /// <summary>
    /// Binds authoritative C++ character presentation state (SimAnimId & skill cooldown) from SimulationDataTable to Animator.
    /// Never reads raw character physics/intent fields (isGrounded, posX/Y, moveX, actionStatus); checks ball.stateFrame
    /// strictly during the SimAnimId.Toss -> KnightTossRelease handshake to distinguish LaunchAttackServe (-1) from Reset (0).
    /// Adapts Jumping clip speed to authoritative ascent duration, and drives Fall frames, landing crouch, and Boom Jump VFX.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CharacterAnimationBinder : MonoBehaviour
    {
        private const int ServeStateValue = 90;
        private const CharacterState ServeVisualState = (CharacterState)ServeStateValue;

        // Clip-completion holds (at 60 Hz) after C++ authoritatively emits a one-shot SimAnimId.
        private const int ServeHoldTicks = 30;       // 6 frames @ 12 FPS = 0.500s
        private const int SpikeHoldTicks = 30;       // 6 frames @ 12 FPS = 0.500s
        private const int BumpHoldTicks = 25;        // 5 frames @ 12 FPS = 0.417s
        private const int SlideHoldTicks = 45;       // 0.750s @ 60 Hz (9 frames @ 12 FPS or 18 frames @ 24 FPS)
        private const int SpikeLightHoldTicks = 27;  // 5 frames @ 11 FPS = 0.455s
        private const int SpikeMediumHoldTicks = 25; // 5 frames @ 12 FPS = 0.417s
        private const int SpikeStrongHoldTicks = 22; // 5 frames @ 14 FPS = 0.357s

        // Authoritative Jump ascent speed adaptation (T-08: KnightJumping.anim = 26 frames @ 58 FPS = 0.4483s)
        public const float JumpClipSampleRate = 58f;
        public const int JumpClipFrameCount = 26;
        public const float JumpBaseClipDurationSeconds = JumpClipFrameCount / JumpClipSampleRate;
        public const float BaseJumpAscentSeconds = 0.45f;
        public const float MinJumpStat = 100f;
        public const float BaseJumpStat = 170f;
        public const float BoomJumpMinStatThreshold = 170f;
        private const float BoomJumpStatEpsilon = 0.01f;

        // Authoritative 2-phase Attack Serve Toss Prep+Hold -> Release+Recovery (T-14)
        public const int TossPrepHoldFrameCount = 13;       // TOSSING_0..12 @ 36 FPS = 0.3611s (clamps on frame 12)
        public const float TossPrepSampleRate = 36f;
        public const int TossReleaseFrameCount = 20;        // TOSSING_13..32 @ 48 FPS = 0.4167s
        public const float TossReleaseSampleRate = 48f;
        public const int TossReleaseHoldTicks = 25;         // 25 ticks @ 60 Hz = 0.4167s

        // Grounded landing crouch/touchdown continuity when landing into Idle (T-08: 3 ticks @ 60 Hz = 0.050s)
        public const int LandingRecoveryTicks = 3;

        // Authoritative C++ Slow-Motion divisor synchronization (SLOW_MO_SPEED_DIVISOR = 10: 1 active tick + 9 frozen ticks)
        public const int SlowMoSpeedDivisor = 10;
        public const float DefaultSlowMoAnimatorSpeedScale = 1f / SlowMoSpeedDivisor;
        private const float LegacySlowMoAnimatorSpeedScaleSix = 1f / 6f;

        // Authoritative 20-frame KnightSpike*.anim base clip durations (verified in Assets/Animation/Sprites/KnightSpike*.anim)
        public const int SpikeClipFrameCount = 20;
        public const float SpikeClipBaseDurationSec = 20f / 40f;       // 0.5000f (40 FPS)
        public const float SpikeLightClipBaseDurationSec = 20f / 44f;  // 0.45454547f (44 FPS)
        public const float SpikeMediumClipBaseDurationSec = 20f / 48f; // 0.41666666f (48 FPS)
        public const float SpikeStrongClipBaseDurationSec = 20f / 56f; // 0.35714287f (56 FPS)
        private const float MinTotalSpikeWallCooldownSec = 0.08f;
        private const float MinSpikeCooldownDurationScale = 0.35f;

        private const float CooldownRemainResetEpsilonMs = 0.0001f;
#if UNITY_EDITOR
        private const float DiagSimFloorY = 265f;
        private const float DiagBaseMaxLiftPx = 130f;
        private const float DiagMinSpikeHeightRatio = 0.80f;
        private const float DiagGateEpsilonPx = 0.5f;
#endif

        // Stickman Fall sprite sheet parameters (Slide is driven exclusively by KnightSlide.anim in AnimatorController)
        // Fall: Assets/Resources/Stickman/Fall.png (3328x256, 13 frames of 256x256 @ 24 FPS)
        private const string FallResourcePath = "Stickman/Fall";
        private const int FallFrameCount = 13;
        private const int FallFrameSize = 256;
        private const float FallPixelsPerUnit = 385f;
        private const float FallFrameRate = 24f;
        private const int SlideFrameCount = 18;
        private static readonly Vector2 StickmanPivot = new Vector2(0.5f, 0.375f);

        // Boom Jump court shockwave ellipses & afterimage ghost pool parameters (gated on jump >= 170)
        public const int CourtShockwaveRingPoolSize = 2;
        public const int AfterimageGhostPoolSize = 3;
        public const int CourtRingSortingOrder = -95;
        public const float ShockwaveDurationSeconds = 0.48f;
        public const float BoomJumpRingScaleMultiplier = 8f / 9f;
        public const float OuterRingMaxScaleX = 2.8f * BoomJumpRingScaleMultiplier;
        public const float InnerRingMaxScaleX = 1.9f * BoomJumpRingScaleMultiplier;
        public const float RingEllipseAspectRatio = 0.36f;
        private const float OuterRingStartScaleX = 0.48f * BoomJumpRingScaleMultiplier;
        private const float InnerRingStartScaleX = 0.28f * BoomJumpRingScaleMultiplier;
        private const float AfterimageLifetimeSeconds = 0.18f;
        private const float AfterimageSpawnIntervalSeconds = 0.045f;
        private static readonly Color AfterimageBaseTint = new Color(0.55f, 0.90f, 1.00f, 0.38f);
        private static readonly Color ShockwaveOuterTint = new Color(0.92f, 0.98f, 1.00f, 0.88f);
        private static readonly Color ShockwaveInnerTint = new Color(0.70f, 0.93f, 1.00f, 0.76f);

        private static Sprite[] cachedFallSprites;
        private static bool fallSpritesAttempted;
        private static Sprite cachedShockwaveRingSprite;
        private static readonly System.Collections.Generic.List<CharacterAnimationBinder> ActiveBinders =
            new System.Collections.Generic.List<CharacterAnimationBinder>(8);

        private static bool slowMoAccessorsInitialized;
        private static Func<SimulationDataTable, int> getSlowMoFromTable;
        private static Func<SimulationDataTable, int> getReservedFromTable;
        private static Func<int> getBridgeSlowMoFrames;

        private static bool jumpStatAccessorsInitialized;
        private static Func<SimulationDataTable, int, float> getJumpStatFromTable;
        private static Func<uint, float> getJumpStatFromBridge;
        private static Func<float> getPlayerJumpStatFromMetaSession;

        [Tooltip("Normal Animator playback speed when lower-layer slow-motion is inactive.")]
        [SerializeField] private float normalAnimatorSpeed = 1.0f;
        [Tooltip("Animator and character VFX playback speed multiplier while lower-layer slow-motion (slowMoFramesRemaining > 0) is active (1/10 = 0.10).")]
        [Range(0.01f, 1f)]
        [SerializeField] private float slowMoAnimatorSpeedScale = DefaultSlowMoAnimatorSpeedScale;
        [Tooltip("Wall-clock duration scale for Spike animations across their full cooldown + slow-motion freeze window (1.0 = 100% of wall-clock cooldown).")]
        [SerializeField, Range(0.35f, 2.0f)] private float spikeCooldownAnimDurationScale = 1.0f;
        [Tooltip("Editor-only diagnostic logs ([SPIKE_M_DIAG][ANIM] for SpikeLight/SpikeMedium/SpikeStrong) for Player (entityId = 0).")]
        [SerializeField] private bool logSpikeMDiagnostics = true;

        private static readonly int StateHash =
            Animator.StringToHash("State");

        private static readonly int OnTheGroundHash =
            Animator.StringToHash("OnTheGround");

        private static readonly int IdleShortHash =
            Animator.StringToHash("KnightIdle");

        private static readonly int FallbackIdleShortHash =
            Animator.StringToHash("Idle");

        private static readonly int BumpShortHash =
            Animator.StringToHash("KnightBump");

        private static readonly int SlideShortHash =
            Animator.StringToHash("KnightSlide");

        private static readonly int TossShortHash =
            Animator.StringToHash("KnightToss");

        private static readonly int TossReleaseShortHash =
            Animator.StringToHash("KnightTossRelease");

        private static readonly int InAirShortHash =
            Animator.StringToHash("InAir");

        private static readonly int ServeShortHash =
            Animator.StringToHash("KnightServe");

        private static readonly int SpikeShortHash =
            Animator.StringToHash("KnightSpike");

        private static readonly int SpikeLightShortHash =
            Animator.StringToHash("SpikeLight");

        private static readonly int SpikeMediumShortHash =
            Animator.StringToHash("SpikeMedium");

        private static readonly int SpikeStrongShortHash =
            Animator.StringToHash("SpikeStrong");

        private CharacterView characterView;
        private SpriteRenderer spriteRenderer;
        private SimulationDataTable dataTable;
        private SimAnimId latestAnim = SimAnimId.None;
        private SimAnimId previousAnim = SimAnimId.None;
        private float previousCooldownRemainMs;
        private bool previousWasPreparingAttackServe;
        private bool hasPreviousSnapshot;
        private bool pendingActionStart;
        private bool pendingTossStart;
        private bool pendingTossReleaseStart;
        private bool pendingJumpStart;
        private CharacterState activeAcceptedAction = CharacterState.None;
        private CharacterState visualHoldState = CharacterState.None;
        private int visualHoldTicks;
        private int tossReleaseHoldTicks;
        private int landingRecoveryTicks;
        private float activeSpikeSimCooldownSec;
        private int activeSpikeExpectedSlowMoFrames;
        private int activeSpikeConsumedSlowMoFrames;
        private int activeSpikeLastSlowMoFrames;
        private float? jumpStatOverride;
        private float cachedResolvedJumpStat = BaseJumpStat;
        private float cachedExpectedJumpAscentSec = BaseJumpAscentSeconds;
        private ulong lastCommittedTick;

        private CharacterState boundState =
            CharacterState.None;

        private bool boundOnTheGround;

        private float fallElapsedSeconds;

        private Transform vfxPoolRoot;
        private readonly SpriteRenderer[] courtRingRenderers = new SpriteRenderer[CourtShockwaveRingPoolSize];
        private readonly SpriteRenderer[] afterimageRenderers = new SpriteRenderer[AfterimageGhostPoolSize];
        private readonly Vector3[] afterimageWorldPositions = new Vector3[AfterimageGhostPoolSize];
        private readonly Vector3[] afterimageWorldScales = new Vector3[AfterimageGhostPoolSize];
        private readonly float[] afterimageTimers = new float[AfterimageGhostPoolSize];
        private Vector3 shockwaveWorldOrigin;
        private float shockwaveTimer;
        private float afterimageSpawnCooldown;
        private int nextAfterimageIndex;
        private bool poolsInitialized;
        private bool activeJumpIsBoomJump;

        public bool PendingActionStart => pendingActionStart;
        public int ReplayTriggerCount { get; private set; }

        public Native.SimAirborneState CurrentAirborneState { get; private set; } = Native.SimAirborneState.Grounded;
        public bool IsFalling => CurrentAirborneState == Native.SimAirborneState.Fall;
        public bool IsJumpingUp => CurrentAirborneState == Native.SimAirborneState.JumpUp;
        public event System.Action<Native.SimAirborneState> OnAirborneStateChanged;

        public int FallSpriteFrameCount => cachedFallSprites != null ? cachedFallSprites.Length : 0;
        public int SlideSpriteFrameCount => SlideFrameCount;
        public int CourtRingCount => courtRingRenderers.Length;
        public int AfterimagePoolCount => afterimageRenderers.Length;
        public bool IsBoomJumpShockwaveActive => shockwaveTimer > 0f;
        public bool IsTossReleaseActive => tossReleaseHoldTicks > 0 && latestAnim == SimAnimId.Idle;
        public int RemainingTossReleaseTicks => tossReleaseHoldTicks;
        public bool IsLandingRecoveryActive =>
            landingRecoveryTicks > 0 &&
            latestAnim == SimAnimId.Idle &&
            CurrentAirborneState == Native.SimAirborneState.Grounded &&
            !IsOneShotAction(activeAcceptedAction) &&
            visualHoldTicks <= 0 &&
            tossReleaseHoldTicks <= 0;
        public int RemainingLandingRecoveryTicks => landingRecoveryTicks;
        public float LastResolvedJumpStat => cachedResolvedJumpStat;
        public float ExpectedJumpAscentSeconds => cachedExpectedJumpAscentSec;
        public bool IsBoomJumpQualified => cachedResolvedJumpStat >= (BoomJumpMinStatThreshold - BoomJumpStatEpsilon);
        public bool IsSlowMotionActive { get; private set; }
        public bool IsSlowMoTickFrozen { get; private set; }
        public bool IsPausedWithSimulation { get; private set; }
        public int CurrentSlowMoFramesRemaining { get; private set; }
        public float AppliedAnimatorSpeed { get; private set; } = 1.0f;
        public float SlowMoAnimatorSpeedScale => slowMoAnimatorSpeedScale;
        public float SpikeCooldownAnimDurationScale => spikeCooldownAnimDurationScale;
        public float NormalAnimatorSpeed => normalAnimatorSpeed;
        public bool LogSpikeMDiagnostics => logSpikeMDiagnostics;

        public SpriteRenderer GetCourtRingRenderer(int index)
        {
            return (index >= 0 && index < courtRingRenderers.Length) ? courtRingRenderers[index] : null;
        }

        public SpriteRenderer GetAfterimageRenderer(int index)
        {
            return (index >= 0 && index < afterimageRenderers.Length) ? afterimageRenderers[index] : null;
        }

        public void Initialize(
            CharacterStateTable stateTable)
        {
            _ = stateTable;

            if (characterView == null)
            {
                characterView =
                    GetComponent<CharacterView>();
            }
            if (characterView != null && characterView.Animator == null)
            {
                characterView.InitializeComponents();
            }

            UpgradeLegacySlowMoSpeedScaleIfNeeded();
            EnsureVisualPoolsInitialized();
            BindDataTable(true, true);
        }

        private void OnEnable()
        {
            if (!ActiveBinders.Contains(this))
            {
                ActiveBinders.Add(this);
            }
            if (characterView == null)
            {
                characterView = GetComponent<CharacterView>();
            }
            if (characterView != null && characterView.Animator == null)
            {
                characterView.InitializeComponents();
            }
            UpgradeLegacySlowMoSpeedScaleIfNeeded();
            EnsureVisualPoolsInitialized();
            BindDataTable(false, true);
        }

        private void UpgradeLegacySlowMoSpeedScaleIfNeeded()
        {
            if (Mathf.Abs(slowMoAnimatorSpeedScale - LegacySlowMoAnimatorSpeedScaleSix) < 0.001f)
            {
                slowMoAnimatorSpeedScale = DefaultSlowMoAnimatorSpeedScale;
            }
        }

        private void OnDisable()
        {
            ActiveBinders.Remove(this);
            if (dataTable != null)
            {
                dataTable.OnSnapshotCommitted -= OnSnapshotCommitted;
            }
            ResetTrackingState();
            HideAllVfxRenderers();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticSpriteCaches()
        {
            fallSpritesAttempted = false;
            ActiveBinders.Clear();
        }

        public static void ResetAllActiveVisualStatesImmediate()
        {
            Presentation.V3.V3AthleteAnimator.ResetAllActiveVisualStatesImmediate();
            for (int i = ActiveBinders.Count - 1; i >= 0; i--)
            {
                CharacterAnimationBinder binder = ActiveBinders[i];
                if (binder == null)
                {
                    ActiveBinders.RemoveAt(i);
                    continue;
                }
                binder.ResetVisualStateImmediate();
            }
        }

        public void ResetVisualStateImmediate()
        {
            if (characterView == null)
            {
                characterView = GetComponent<CharacterView>();
            }
            if (characterView != null && characterView.Animator == null)
            {
                characterView.InitializeComponents();
            }
            EnsureVisualPoolsInitialized();
            ResetTrackingState();
        }

        public static float ComputeExpectedJumpAscentSeconds(float jumpStat)
        {
            float effectiveStat = jumpStat > 0f ? Mathf.Max(MinJumpStat, jumpStat) : BaseJumpStat;
            return BaseJumpAscentSeconds * (effectiveStat / BaseJumpStat);
        }

        public void SetJumpStatOverride(float? overrideStat)
        {
            jumpStatOverride = overrideStat;
            int entityId = (characterView != null && dataTable != null && dataTable.IsInitialized && TryResolveEntityId(out int resolvedId))
                ? resolvedId
                : 0;
            RefreshExpectedJumpAscentSeconds(entityId);
            SyncSlowMotionAnimationSpeed();
        }

        private void ResetTrackingState()
        {
            hasPreviousSnapshot = false;
            latestAnim = SimAnimId.None;
            previousAnim = SimAnimId.None;
            previousCooldownRemainMs = 0f;
            previousWasPreparingAttackServe = false;
            _ = pendingTossStart;
            pendingActionStart = false;
            pendingTossStart = false;
            pendingTossReleaseStart = false;
            pendingJumpStart = false;
            activeAcceptedAction = CharacterState.None;
            visualHoldState = CharacterState.None;
            visualHoldTicks = 0;
            tossReleaseHoldTicks = 0;
            landingRecoveryTicks = 0;
            activeSpikeSimCooldownSec = 0f;
            activeSpikeExpectedSlowMoFrames = 0;
            activeSpikeConsumedSlowMoFrames = 0;
            activeSpikeLastSlowMoFrames = 0;
            activeJumpIsBoomJump = false;
            cachedResolvedJumpStat = jumpStatOverride.HasValue && jumpStatOverride.Value > 0f ? jumpStatOverride.Value : MinJumpStat;
            cachedExpectedJumpAscentSec = ComputeExpectedJumpAscentSeconds(cachedResolvedJumpStat);
            CurrentAirborneState = Native.SimAirborneState.Grounded;
            fallElapsedSeconds = 0f;
            shockwaveTimer = 0f;
            afterimageSpawnCooldown = 0f;
            IsSlowMotionActive = false;
            IsSlowMoTickFrozen = false;
            CurrentSlowMoFramesRemaining = 0;
            AppliedAnimatorSpeed = normalAnimatorSpeed;
            HideAllVfxRenderers();

            bool snappedAnimatorToIdle = false;
            if (characterView == null)
            {
                characterView = GetComponent<CharacterView>();
            }
            if (characterView != null)
            {
                if (characterView.Animator == null)
                {
                    characterView.InitializeComponents();
                }
                Animator animator = characterView.Animator;
                if (animator != null)
                {
                    animator.speed = normalAnimatorSpeed;
                    if (animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                    {
                        animator.SetBool(OnTheGroundHash, true);
                        animator.SetInteger(StateHash, (int)CharacterState.Idle);
                        if (animator.HasState(0, IdleShortHash))
                        {
                            animator.Play(IdleShortHash, 0, 0f);
                        }
                        else if (animator.HasState(0, FallbackIdleShortHash))
                        {
                            animator.Play(FallbackIdleShortHash, 0, 0f);
                        }
                        animator.Update(0f);
                        boundOnTheGround = true;
                        boundState = CharacterState.Idle;
                        snappedAnimatorToIdle = true;
                    }
                }
            }
            if (!snappedAnimatorToIdle)
            {
                boundOnTheGround = false;
                boundState = (CharacterState)(-1);
            }
        }

        private void EnsureVisualPoolsInitialized()
        {
            if (poolsInitialized && vfxPoolRoot != null)
            {
                return;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            EnsureFallSpritesLoaded();
            EnsureShockwaveRingSpriteCreated();

            Transform existingRoot = transform.Find("BoomJumpVfxPool");
            if (existingRoot != null)
            {
                vfxPoolRoot = existingRoot;
            }
            else
            {
                GameObject rootObj = new GameObject("BoomJumpVfxPool");
                rootObj.layer = gameObject.layer;
                vfxPoolRoot = rootObj.transform;
                vfxPoolRoot.SetParent(transform, false);
                vfxPoolRoot.localPosition = Vector3.zero;
                vfxPoolRoot.localRotation = Quaternion.identity;
                vfxPoolRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < CourtShockwaveRingPoolSize; i++)
            {
                string ringName = "CourtShockwaveRing_" + i;
                Transform ringTr = vfxPoolRoot.Find(ringName);
                SpriteRenderer ringSr;
                if (ringTr == null)
                {
                    GameObject ringObj = new GameObject(ringName, typeof(SpriteRenderer));
                    ringObj.layer = gameObject.layer;
                    ringTr = ringObj.transform;
                    ringTr.SetParent(vfxPoolRoot, false);
                    ringSr = ringObj.GetComponent<SpriteRenderer>();
                }
                else
                {
                    ringSr = ringTr.GetComponent<SpriteRenderer>();
                }

                ringSr.sprite = cachedShockwaveRingSprite;
                ringSr.sortingOrder = CourtRingSortingOrder;
                if (spriteRenderer != null)
                {
                    ringSr.sortingLayerID = spriteRenderer.sortingLayerID;
                }
                ringSr.color = Color.clear;
                ringSr.enabled = false;
                courtRingRenderers[i] = ringSr;
            }

            int afterimageSortOrder = spriteRenderer != null ? (spriteRenderer.sortingOrder - 1) : -1;
            for (int i = 0; i < AfterimageGhostPoolSize; i++)
            {
                string ghostName = "AfterimageGhost_" + i;
                Transform ghostTr = vfxPoolRoot.Find(ghostName);
                SpriteRenderer ghostSr;
                if (ghostTr == null)
                {
                    GameObject ghostObj = new GameObject(ghostName, typeof(SpriteRenderer));
                    ghostObj.layer = gameObject.layer;
                    ghostTr = ghostObj.transform;
                    ghostTr.SetParent(vfxPoolRoot, false);
                    ghostSr = ghostObj.GetComponent<SpriteRenderer>();
                }
                else
                {
                    ghostSr = ghostTr.GetComponent<SpriteRenderer>();
                }

                ghostSr.sortingOrder = afterimageSortOrder;
                if (spriteRenderer != null)
                {
                    ghostSr.sortingLayerID = spriteRenderer.sortingLayerID;
                }
                ghostSr.color = Color.clear;
                ghostSr.enabled = false;
                afterimageRenderers[i] = ghostSr;
                afterimageTimers[i] = 0f;
            }

            poolsInitialized = true;
        }

        private static void EnsureFallSpritesLoaded()
        {
            if (fallSpritesAttempted && cachedFallSprites != null && cachedFallSprites.Length == FallFrameCount && cachedFallSprites[0] != null)
            {
                return;
            }
            if (fallSpritesAttempted)
            {
                return;
            }
            fallSpritesAttempted = true;

            Sprite[] imported = Resources.LoadAll<Sprite>(FallResourcePath);
            if (imported != null && imported.Length >= FallFrameCount)
            {
                cachedFallSprites = imported;
                return;
            }

            Texture2D fallTex = Resources.Load<Texture2D>(FallResourcePath);
            if (fallTex == null)
            {
                return;
            }

            cachedFallSprites = new Sprite[FallFrameCount];
            int frameWidth = Mathf.Min(FallFrameSize, fallTex.width / FallFrameCount);
            int frameHeight = Mathf.Min(FallFrameSize, fallTex.height);
            for (int i = 0; i < FallFrameCount; i++)
            {
                Rect rect = new Rect(i * frameWidth, 0f, frameWidth, frameHeight);
                Sprite s = Sprite.Create(fallTex, rect, StickmanPivot, FallPixelsPerUnit);
                s.name = "FALL_" + i;
                cachedFallSprites[i] = s;
            }
        }

        private static void EnsureShockwaveRingSpriteCreated()
        {
            if (cachedShockwaveRingSprite != null)
            {
                return;
            }

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "BoomJumpShockwaveRingTex",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[size * size];
            float center = size * 0.5f;
            float maxRadius = center - 4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - center) / maxRadius;
                    float dy = (y + 0.5f - center) / maxRadius;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Crisp glowing outer ring + soft translucent inner aura disc
                    float ringDist = Mathf.Abs(r - 0.86f);
                    float outerRingAlpha = Mathf.Clamp01(1f - ringDist / 0.11f);
                    outerRingAlpha = outerRingAlpha * outerRingAlpha;

                    float secondaryRingDist = Mathf.Abs(r - 0.64f);
                    float secondaryAlpha = Mathf.Clamp01(1f - secondaryRingDist / 0.08f) * 0.45f;

                    float innerDiscAlpha = Mathf.Clamp01(1f - r / 0.85f) * 0.22f;
                    float alpha = Mathf.Clamp01(Mathf.Max(outerRingAlpha, Mathf.Max(secondaryAlpha, innerDiscAlpha)));
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            cachedShockwaveRingSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size);
            cachedShockwaveRingSprite.name = "BoomJumpShockwaveRingSprite";
            cachedShockwaveRingSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        private void HideAllVfxRenderers()
        {
            for (int i = 0; i < courtRingRenderers.Length; i++)
            {
                if (courtRingRenderers[i] != null)
                {
                    courtRingRenderers[i].enabled = false;
                }
            }

            for (int i = 0; i < afterimageRenderers.Length; i++)
            {
                if (afterimageRenderers[i] != null)
                {
                    afterimageRenderers[i].enabled = false;
                }
                afterimageTimers[i] = 0f;
            }
        }

        private void TriggerBoomJumpShockwave()
        {
            if (!IsBoomJumpQualified)
            {
                return;
            }
            EnsureVisualPoolsInitialized();

            float floorY = Simulation.CourtGeometry.ToWorldY(Simulation.CourtGeometry.FloorY);
            shockwaveWorldOrigin = new Vector3(transform.position.x, floorY, transform.position.z);
            shockwaveTimer = ShockwaveDurationSeconds;
            UpdateShockwaveRings(0f);

            // Seed first airborne afterimage immediately on takeoff
            SpawnAfterimageGhost();
            afterimageSpawnCooldown = AfterimageSpawnIntervalSeconds;
        }

        private void SpawnAfterimageGhost()
        {
            if (!poolsInitialized || spriteRenderer == null || spriteRenderer.sprite == null)
            {
                return;
            }

            int idx = nextAfterimageIndex;
            nextAfterimageIndex = (nextAfterimageIndex + 1) % AfterimageGhostPoolSize;

            SpriteRenderer ghost = afterimageRenderers[idx];
            if (ghost == null)
            {
                return;
            }

            Transform srTransform = spriteRenderer.transform;
            afterimageWorldPositions[idx] = srTransform.position;
            afterimageWorldScales[idx] = srTransform.lossyScale;
            afterimageTimers[idx] = AfterimageLifetimeSeconds;

            ghost.sprite = spriteRenderer.sprite;
            ghost.flipX = spriteRenderer.flipX;
            ghost.flipY = spriteRenderer.flipY;
            ghost.sortingOrder = spriteRenderer.sortingOrder - 1;
            ghost.color = AfterimageBaseTint;
            ghost.transform.position = afterimageWorldPositions[idx];
            ApplyWorldScale(ghost.transform, afterimageWorldScales[idx]);
            ghost.enabled = true;
        }

        private void UpdateShockwaveRings(float normalizedProgress)
        {
            float t = Mathf.Clamp01(normalizedProgress);
            float easeOut = 1f - (1f - t) * (1f - t);
            float fade = Mathf.Clamp01(1f - t * t);

            if (courtRingRenderers[0] != null)
            {
                float scaleX = Mathf.Lerp(OuterRingStartScaleX, OuterRingMaxScaleX, easeOut);
                float scaleY = scaleX * RingEllipseAspectRatio;
                SpriteRenderer r0 = courtRingRenderers[0];
                r0.transform.position = shockwaveWorldOrigin;
                ApplyWorldScale(r0.transform, new Vector3(scaleX, scaleY, 1f));
                Color c0 = ShockwaveOuterTint;
                c0.a *= fade;
                r0.color = c0;
                r0.enabled = shockwaveTimer > 0f;
            }

            if (courtRingRenderers[1] != null)
            {
                float innerT = Mathf.Clamp01(t * 1.12f);
                float innerEase = 1f - (1f - innerT) * (1f - innerT);
                float scaleX = Mathf.Lerp(InnerRingStartScaleX, InnerRingMaxScaleX, innerEase);
                float scaleY = scaleX * RingEllipseAspectRatio;
                SpriteRenderer r1 = courtRingRenderers[1];
                r1.transform.position = shockwaveWorldOrigin;
                ApplyWorldScale(r1.transform, new Vector3(scaleX, scaleY, 1f));
                Color c1 = ShockwaveInnerTint;
                c1.a *= fade;
                r1.color = c1;
                r1.enabled = shockwaveTimer > 0f;
            }
        }

        private void ApplyWorldScale(Transform target, Vector3 desiredWorldScale)
        {
            Vector3 parentScale = transform.lossyScale;
            float px = Mathf.Abs(parentScale.x) > 0.001f ? parentScale.x : 1f;
            float py = Mathf.Abs(parentScale.y) > 0.001f ? parentScale.y : 1f;
            target.localScale = new Vector3(desiredWorldScale.x / px, desiredWorldScale.y / py, 1f);
        }

        private void BindDataTable(bool forceReset, bool allowSceneLookup)
        {
            SimulationDataTable candidate = SimulationDataTable.Instance;
            if (candidate == null && allowSceneLookup)
            {
                candidate = FindAnyObjectByType<SimulationDataTable>(FindObjectsInactive.Include);
            }

            if (candidate == dataTable && !forceReset)
            {
                return;
            }

            if (dataTable != null)
            {
                dataTable.OnSnapshotCommitted -= OnSnapshotCommitted;
            }

            dataTable = candidate;
            ResetTrackingState();
            lastCommittedTick = 0;

            if (isActiveAndEnabled && dataTable != null)
            {
                dataTable.OnSnapshotCommitted -= OnSnapshotCommitted;
                dataTable.OnSnapshotCommitted += OnSnapshotCommitted;
                if (dataTable.IsInitialized && TryResolveEntityId(out int entityId))
                {
                    SimAnimId initialAnim = dataTable.GetEntityAnim(entityId);
                    dataTable.TryGetEntityCooldown(entityId, out _, out float initialCdRemainMs, out float initialCdDurationMs);
                    latestAnim = initialAnim;
                    previousAnim = initialAnim;
                    previousCooldownRemainMs = initialCdRemainMs;
                    previousWasPreparingAttackServe =
                        dataTable.TryGetEntity((uint)entityId, out SimulationEntityRecord initialCharRec) &&
                        initialCharRec.IsPreparingAttackServe;
                    CurrentAirborneState = ResolveAirborneStateFromAnim(initialAnim);
                    CharacterState initialMapped = MapAnimIdToOneShotState(initialAnim);
                    if (IsSpikeVariant(initialMapped) && IsBallInPreServeResetState())
                    {
                        initialMapped = CharacterState.None;
                    }
                    activeAcceptedAction = initialMapped;
                    if (IsSpikeVariant(activeAcceptedAction))
                    {
                        int initialSlowMo = Mathf.Max((int)dataTable.SlowMoFramesRemaining, ReadSlowMoFramesRemaining(dataTable));
                        float initialTCd = initialCdDurationMs > 1f
                            ? (initialCdDurationMs * 0.001f)
                            : GetSpikeClipBaseDurationSeconds(activeAcceptedAction);
                        visualHoldState = activeAcceptedAction;
                        visualHoldTicks = initialCdDurationMs > 1f
                            ? Mathf.Max(GetOneShotHoldTicks(activeAcceptedAction), Mathf.CeilToInt(initialTCd * 60f))
                            : GetOneShotHoldTicks(activeAcceptedAction);
                        activeSpikeSimCooldownSec = initialTCd;
                        activeSpikeExpectedSlowMoFrames = initialSlowMo;
                        activeSpikeConsumedSlowMoFrames = initialSlowMo > 0 ? 1 : 0;
                        activeSpikeLastSlowMoFrames = initialSlowMo;
                    }
                    pendingTossStart = false;
                    RefreshExpectedJumpAscentSeconds(entityId);
                    hasPreviousSnapshot = true;
                    lastCommittedTick = dataTable.CurrentTick;
                    SyncSlowMotionAnimationSpeed();
                }
            }
        }

        private bool TryResolveEntityId(out int entityId)
        {
            int viewId = characterView.Id;
            if (viewId >= 0 && dataTable.HasEntity((uint)viewId))
            {
                entityId = viewId;
                return true;
            }

            if (viewId == 1 && dataTable.HasEntity(SimulationDataTable.ENTITY_OPPONENT_1))
            {
                entityId = (int)SimulationDataTable.ENTITY_OPPONENT_1;
                return true;
            }

            entityId = -1;
            return false;
        }

        private Native.SimAirborneState ResolveAirborneStateFromAnim(SimAnimId anim)
        {
            switch (anim)
            {
                case SimAnimId.Jumping:
                    return Native.SimAirborneState.JumpUp;
                case SimAnimId.Fall:
                    return Native.SimAirborneState.Fall;
                case SimAnimId.Spike:
                case SimAnimId.SpikeLight:
                case SimAnimId.SpikeMedium:
                case SimAnimId.SpikeStrong:
                    return CurrentAirborneState;
                default:
                    return Native.SimAirborneState.Grounded;
            }
        }

        private void OnSnapshotCommitted(ulong tick)
        {
            if (characterView == null || dataTable == null || !TryResolveEntityId(out int entityId))
            {
                return;
            }

            if (hasPreviousSnapshot && tick <= lastCommittedTick)
            {
                ResetTrackingState();
            }

            SimAnimId anim = dataTable.GetEntityAnim(entityId);
            dataTable.TryGetEntityCooldown(entityId, out _, out float cdRemainMs, out float cdDurationMs);
            bool isPreparingAttackServe =
                dataTable.TryGetEntity((uint)entityId, out SimulationEntityRecord currentCharRec) &&
                currentCharRec.IsPreparingAttackServe;
            int currentSlowMo = Mathf.Max((int)dataTable.SlowMoFramesRemaining, ReadSlowMoFramesRemaining(dataTable));
            bool isCurrentSlowMoTickFrozen = currentSlowMo > 0 && (currentSlowMo % SlowMoSpeedDivisor) != 0;
            latestAnim = anim;

            // 1. Authoritative Toss Prep+Hold -> Release+Recovery handshake (T-14)
            // Tracks both stationary Hold-Bump (SimAnimId.Toss) and walking Hold-Bump (SimAnimId.Move while IsPreparingAttackServe).
            bool wasToss = hasPreviousSnapshot && (previousAnim == SimAnimId.Toss || previousWasPreparingAttackServe);
            bool checkBallReleaseOrReset = (wasToss && anim != SimAnimId.Toss && !isPreparingAttackServe) || tossReleaseHoldTicks > 0;
            bool isBallLaunched = false;
            bool isBallReset = false;
            if (checkBallReleaseOrReset)
            {
                if (dataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballRec))
                {
                    isBallLaunched = ballRec.stateFrame == -1;
                    isBallReset = ballRec.stateFrame == 0;
                }
                else
                {
                    isBallLaunched = true;
                }
            }

            if (anim == SimAnimId.Toss && (!hasPreviousSnapshot || previousAnim != SimAnimId.Toss))
            {
                pendingTossStart = false;
                tossReleaseHoldTicks = 0;
                pendingTossReleaseStart = false;
                landingRecoveryTicks = 0;
            }
            else if (wasToss && anim != SimAnimId.Toss && !isPreparingAttackServe)
            {
                pendingTossStart = false;
                if (anim == SimAnimId.Idle && isBallLaunched && !isBallReset)
                {
                    tossReleaseHoldTicks = TossReleaseHoldTicks;
                    pendingTossReleaseStart = true;
                }
                else
                {
                    tossReleaseHoldTicks = 0;
                    pendingTossReleaseStart = false;
                }
            }
            else if (tossReleaseHoldTicks > 0)
            {
                if (anim != SimAnimId.Idle || isBallReset)
                {
                    tossReleaseHoldTicks = 0;
                    pendingTossReleaseStart = false;
                }
                else
                {
                    tossReleaseHoldTicks--;
                }
            }

            // 2. Airborne Jump ascent adaptation & Fall tracking (T-08)
            Native.SimAirborneState prevAirborne = CurrentAirborneState;
            bool transitionedFromGround =
                previousAnim == SimAnimId.None ||
                previousAnim == SimAnimId.Idle ||
                previousAnim == SimAnimId.Move ||
                prevAirborne == Native.SimAirborneState.Grounded;

            if (anim == SimAnimId.Jumping && (!hasPreviousSnapshot || previousAnim != SimAnimId.Jumping))
            {
                RefreshExpectedJumpAscentSeconds(entityId);
                pendingJumpStart = true;
            }

            Native.SimAirborneState nextAirborneState = ResolveAirborneStateFromAnim(anim);
            if (nextAirborneState != CurrentAirborneState)
            {
                CurrentAirborneState = nextAirborneState;
                if (CurrentAirborneState == Native.SimAirborneState.Grounded)
                {
                    activeJumpIsBoomJump = false;
                }
                else if (CurrentAirborneState == Native.SimAirborneState.Fall)
                {
                    fallElapsedSeconds = 0f;
                }
                else if (CurrentAirborneState == Native.SimAirborneState.JumpUp && transitionedFromGround)
                {
                    RefreshExpectedJumpAscentSeconds(entityId);
                    activeJumpIsBoomJump = IsBoomJumpQualified;
                    if (activeJumpIsBoomJump)
                    {
                        TriggerBoomJumpShockwave();
                    }
                }

                OnAirborneStateChanged?.Invoke(CurrentAirborneState);
            }

            if (visualHoldTicks > 0)
            {
                if (CurrentAirborneState != Native.SimAirborneState.Grounded && visualHoldState == CharacterState.Slide)
                {
                    visualHoldTicks = 0;
                    visualHoldState = CharacterState.None;
                }
                else if (!(isCurrentSlowMoTickFrozen && IsSpikeVariant(visualHoldState)))
                {
                    visualHoldTicks--;
                    if (visualHoldTicks == 0)
                    {
                        visualHoldState = CharacterState.None;
                    }
                }
            }

#if UNITY_EDITOR
            SimAnimId prevAnimSnapshot = previousAnim;
            bool hadPrevSnapshot = hasPreviousSnapshot;
            bool didCooldownResetOneShot = false;
#endif

            bool ballInPreServeReset = IsBallInPreServeResetState();
            if (ballInPreServeReset && visualHoldTicks > 0 && IsSpikeVariant(visualHoldState))
            {
                visualHoldTicks = 0;
                visualHoldState = CharacterState.None;
            }

            CharacterState mappedAction = MapAnimIdToOneShotState(anim);
            if (ballInPreServeReset && IsSpikeVariant(mappedAction))
            {
                mappedAction = CharacterState.None;
            }
            activeAcceptedAction = mappedAction;

            if (IsOneShotAction(mappedAction))
            {
                bool enteredNewOneShot = !hasPreviousSnapshot || anim != previousAnim;
                bool sameOneShotCooldownReset = anim == previousAnim &&
                                                cdRemainMs > previousCooldownRemainMs + CooldownRemainResetEpsilonMs;
#if UNITY_EDITOR
                didCooldownResetOneShot = sameOneShotCooldownReset;
#endif
                if (enteredNewOneShot || sameOneShotCooldownReset)
                {
                    if (hasPreviousSnapshot)
                    {
                        pendingActionStart = true;
                    }
                    visualHoldState = mappedAction;
                    if (IsSpikeVariant(mappedAction))
                    {
                        float tCd = cdDurationMs > 1f
                            ? (cdDurationMs * 0.001f)
                            : GetSpikeClipBaseDurationSeconds(mappedAction);
                        visualHoldTicks = cdDurationMs > 1f
                            ? Mathf.Max(GetOneShotHoldTicks(mappedAction), Mathf.CeilToInt(tCd * 60f))
                            : GetOneShotHoldTicks(mappedAction);
                        activeSpikeSimCooldownSec = tCd;
                        activeSpikeExpectedSlowMoFrames = 0;
                        activeSpikeConsumedSlowMoFrames = 0;
                        activeSpikeLastSlowMoFrames = 0;
                    }
                    else
                    {
                        visualHoldTicks = GetOneShotHoldTicks(mappedAction);
                        activeSpikeSimCooldownSec = 0f;
                        activeSpikeExpectedSlowMoFrames = 0;
                        activeSpikeConsumedSlowMoFrames = 0;
                        activeSpikeLastSlowMoFrames = 0;
                    }
                    tossReleaseHoldTicks = 0;
                    pendingTossReleaseStart = false;
                    landingRecoveryTicks = 0;
                }
            }

            if (TryResolveActiveSpikeState(out CharacterState activeSpikeState))
            {
                if (activeSpikeSimCooldownSec <= 0.001f)
                {
                    activeSpikeSimCooldownSec = cdDurationMs > 1f
                        ? (cdDurationMs * 0.001f)
                        : GetSpikeClipBaseDurationSeconds(activeSpikeState);
                }

                if (currentSlowMo > 0)
                {
                    if (activeSpikeExpectedSlowMoFrames == 0 || currentSlowMo > activeSpikeLastSlowMoFrames)
                    {
                        activeSpikeExpectedSlowMoFrames = activeSpikeConsumedSlowMoFrames + currentSlowMo;
                    }
                    activeSpikeConsumedSlowMoFrames++;
                }
                activeSpikeLastSlowMoFrames = currentSlowMo;
            }
            else
            {
                activeSpikeSimCooldownSec = 0f;
                activeSpikeExpectedSlowMoFrames = 0;
                activeSpikeConsumedSlowMoFrames = 0;
                activeSpikeLastSlowMoFrames = 0;
            }

            // 3. Landing continuity: brief 3-tick (~0.05s) crouch recovery ONLY when landing into Idle
            bool landedFromAirThisTick =
                hasPreviousSnapshot &&
                prevAirborne != Native.SimAirborneState.Grounded &&
                CurrentAirborneState == Native.SimAirborneState.Grounded;
            if (landedFromAirThisTick)
            {
                if (anim == SimAnimId.Idle &&
                    !IsOneShotAction(mappedAction) &&
                    visualHoldTicks <= 0 &&
                    tossReleaseHoldTicks <= 0)
                {
                    landingRecoveryTicks = LandingRecoveryTicks;
                }
                else
                {
                    landingRecoveryTicks = 0;
                }
            }
            else if (landingRecoveryTicks > 0)
            {
                if (anim != SimAnimId.Idle ||
                    CurrentAirborneState != Native.SimAirborneState.Grounded ||
                    IsOneShotAction(mappedAction) ||
                    visualHoldTicks > 0 ||
                    tossReleaseHoldTicks > 0)
                {
                    landingRecoveryTicks = 0;
                }
                else
                {
                    landingRecoveryTicks--;
                }
            }

            previousAnim = anim;
            previousCooldownRemainMs = cdRemainMs;
            previousWasPreparingAttackServe = isPreparingAttackServe;
            hasPreviousSnapshot = true;
            lastCommittedTick = tick;
            SyncSlowMotionAnimationSpeed();

#if UNITY_EDITOR
            EmitEditorSpikeMSnapshotDiagnostics(
                entityId,
                tick,
                hadPrevSnapshot,
                prevAnimSnapshot,
                anim,
                didCooldownResetOneShot,
                cdRemainMs);
#endif
        }

        private void RefreshExpectedJumpAscentSeconds(int entityId)
        {
            float resolvedStat = ResolveCharacterJumpStat(entityId);
            cachedResolvedJumpStat = resolvedStat;
            cachedExpectedJumpAscentSec = ComputeExpectedJumpAscentSeconds(resolvedStat);
        }

        private float ResolveCharacterJumpStat(int entityId)
        {
            if (jumpStatOverride.HasValue && jumpStatOverride.Value > 0f)
            {
                return jumpStatOverride.Value;
            }

            if (entityId >= 0 &&
                SpikeNativeBridge.TryGetCharacterStats((uint)entityId, out _, out _, out _, out float nativeJumpStat) &&
                nativeJumpStat > 0f)
            {
                return nativeJumpStat;
            }

            EnsureJumpStatAccessorsInitialized();
            SimulationDataTable table = dataTable != null ? dataTable : SimulationDataTable.Instance;
            if (table != null && table.IsInitialized && getJumpStatFromTable != null)
            {
                try
                {
                    float stat = getJumpStatFromTable(table, entityId);
                    if (stat > 0f) return stat;
                }
                catch { }
            }

            if (entityId >= 0 && getJumpStatFromBridge != null)
            {
                try
                {
                    float stat = getJumpStatFromBridge((uint)entityId);
                    if (stat > 0f) return stat;
                }
                catch { }
            }

            if (entityId == 0 &&
                getPlayerJumpStatFromMetaSession != null &&
                !Simulation.SpikeInputAdapter.IsAnyInjectionExclusiveActive)
            {
                try
                {
                    float stat = getPlayerJumpStatFromMetaSession();
                    if (stat > 0f) return stat;
                }
                catch { }
            }

            return MinJumpStat;
        }

        private static void EnsureJumpStatAccessorsInitialized()
        {
            if (jumpStatAccessorsInitialized)
            {
                return;
            }
            jumpStatAccessorsInitialized = true;

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            string[] tableMethodNames = { "GetCharacterJumpStat", "GetEntityJumpStat", "GetJumpStat" };
            for (int i = 0; i < tableMethodNames.Length; i++)
            {
                MethodInfo m = typeof(SimulationDataTable).GetMethod(tableMethodNames[i], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                if (m != null && (m.ReturnType == typeof(float) || m.ReturnType == typeof(int)))
                {
                    try
                    {
                        ParameterExpression pTable = Expression.Parameter(typeof(SimulationDataTable), "table");
                        ParameterExpression pId = Expression.Parameter(typeof(int), "id");
                        Expression call = Expression.Call(pTable, m, pId);
                        Expression conv = m.ReturnType == typeof(float) ? call : Expression.Convert(call, typeof(float));
                        getJumpStatFromTable = Expression.Lambda<Func<SimulationDataTable, int, float>>(conv, pTable, pId).Compile();
                        break;
                    }
                    catch { }
                }
            }

            string[] bridgeMethodNames = { "GetCharacterJumpStat", "GetJumpStat" };
            for (int i = 0; i < bridgeMethodNames.Length; i++)
            {
                MethodInfo m = typeof(SpikeNativeBridge).GetMethod(bridgeMethodNames[i], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(uint) }, null);
                if (m != null && (m.ReturnType == typeof(float) || m.ReturnType == typeof(int)))
                {
                    try
                    {
                        ParameterExpression pId = Expression.Parameter(typeof(uint), "id");
                        Expression call = Expression.Call(m, pId);
                        Expression conv = m.ReturnType == typeof(float) ? call : Expression.Convert(call, typeof(float));
                        getJumpStatFromBridge = Expression.Lambda<Func<uint, float>>(conv, pId).Compile();
                        break;
                    }
                    catch { }
                }
            }

            try
            {
                Type metaType = null;
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int a = 0; a < assemblies.Length && metaType == null; a++)
                {
                    Type[] types;
                    try { types = assemblies[a].GetTypes(); } catch { continue; }
                    for (int t = 0; t < types.Length; t++)
                    {
                        if (types[t] != null && types[t].Name == "SpikeMetaSession")
                        {
                            metaType = types[t];
                            break;
                        }
                    }
                }

                if (metaType != null)
                {
                    PropertyInfo instProp = metaType.GetProperty("Instance", flags) ?? metaType.GetProperty("Current", flags);
                    string[] jumpMemberNames = { "EffectiveJump", "CurrentJumpStat", "CurrentJump", "PlayerJumpStat", "JumpStat" };
                    if (instProp != null && instProp.GetGetMethod(true) != null && instProp.GetGetMethod(true).IsStatic)
                    {
                        for (int j = 0; j < jumpMemberNames.Length; j++)
                        {
                            PropertyInfo jp = metaType.GetProperty(jumpMemberNames[j], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            if (jp != null && (jp.PropertyType == typeof(float) || jp.PropertyType == typeof(int)))
                            {
                                Expression instExpr = Expression.Property(null, instProp);
                                Expression notNull = Expression.NotEqual(instExpr, Expression.Constant(null, metaType));
                                Expression propVal = Expression.Property(instExpr, jp);
                                Expression floatVal = jp.PropertyType == typeof(float) ? propVal : Expression.Convert(propVal, typeof(float));
                                Expression body = Expression.Condition(notNull, floatVal, Expression.Constant(0f));
                                getPlayerJumpStatFromMetaSession = Expression.Lambda<Func<float>>(body).Compile();
                                break;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void SyncSlowMotionAnimationSpeed()
        {
            UpgradeLegacySlowMoSpeedScaleIfNeeded();
            SimulationDataTable table = dataTable != null ? dataTable : SimulationDataTable.Instance;
            int slowFrames = table != null
                ? Mathf.Max((int)table.SlowMoFramesRemaining, ReadSlowMoFramesRemaining(table))
                : ReadSlowMoFramesRemaining(null);
            CurrentSlowMoFramesRemaining = slowFrames;
            IsSlowMotionActive = slowFrames > 0;
            IsSlowMoTickFrozen = slowFrames > 0 && (slowFrames % SlowMoSpeedDivisor) != 0;
            IsPausedWithSimulation = IsSimulationLayerPaused();

            float targetSpeed;
            if (TryResolveActiveSpikeState(out CharacterState spikeState))
            {
                if (activeSpikeExpectedSlowMoFrames == 0 && slowFrames > 0)
                {
                    activeSpikeExpectedSlowMoFrames = slowFrames;
                }

                int effectiveFreezeFrames = slowFrames > 0
                    ? Mathf.Max(activeSpikeExpectedSlowMoFrames, activeSpikeConsumedSlowMoFrames)
                    : activeSpikeConsumedSlowMoFrames;
                float effectiveFreezeSec = effectiveFreezeFrames > 0
                    ? (effectiveFreezeFrames * (SlowMoSpeedDivisor - 1f) / SlowMoSpeedDivisor) / 60f
                    : 0f;
                float simCooldownSec = activeSpikeSimCooldownSec > 0.001f
                    ? activeSpikeSimCooldownSec
                    : GetSpikeClipBaseDurationSeconds(spikeState);
                float totalWallCooldownSec = Mathf.Max(
                    MinTotalSpikeWallCooldownSec,
                    (simCooldownSec + effectiveFreezeSec) * Mathf.Max(MinSpikeCooldownDurationScale, spikeCooldownAnimDurationScale));
                float spikeSpeed = normalAnimatorSpeed * (GetSpikeClipBaseDurationSeconds(spikeState) / totalWallCooldownSec);
                targetSpeed = IsPausedWithSimulation ? 0f : spikeSpeed;
            }
            else
            {
                bool isJumpAscentVisual =
                    latestAnim == SimAnimId.Jumping &&
                    !IsOneShotAction(activeAcceptedAction) &&
                    !(visualHoldTicks > 0 && IsOneShotAction(visualHoldState));
                float baseSpeed = normalAnimatorSpeed;
                if (isJumpAscentVisual)
                {
                    float ascentSec = cachedExpectedJumpAscentSec > 0.01f ? cachedExpectedJumpAscentSec : BaseJumpAscentSeconds;
                    baseSpeed *= (JumpBaseClipDurationSeconds / ascentSec);
                }

                targetSpeed = IsPausedWithSimulation
                    ? 0f
                    : (IsSlowMotionActive ? (baseSpeed * slowMoAnimatorSpeedScale) : baseSpeed);
            }

            AppliedAnimatorSpeed = targetSpeed;

            if (characterView != null && characterView.Animator != null)
            {
                if (!Mathf.Approximately(characterView.Animator.speed, targetSpeed))
                {
                    characterView.Animator.speed = targetSpeed;
                }
            }
        }

        private static bool IsSimulationLayerPaused()
        {
            Simulation.SpikeSimulationManager mgr = Simulation.SpikeSimulationManager.Instance;
            if (mgr != null && (mgr.IsPaused || UIButtonInputTest.IsLayoutEditMode))
            {
                return true;
            }
            if (Application.isPlaying && Time.timeScale <= 0.0001f)
            {
                return true;
            }
            return false;
        }

        private static int ReadSlowMoFramesRemaining(SimulationDataTable table)
        {
            EnsureSlowMoAccessorsInitialized();
            int best = 0;
            if (table != null && table.IsInitialized)
            {
                if (getSlowMoFromTable != null)
                {
                    try { best = Mathf.Max(best, getSlowMoFromTable(table)); } catch { }
                }
                if (getReservedFromTable != null)
                {
                    try { best = Mathf.Max(best, getReservedFromTable(table)); } catch { }
                }
            }
            if (best <= 0 && getBridgeSlowMoFrames != null)
            {
                try { best = Mathf.Max(best, getBridgeSlowMoFrames()); } catch { }
            }
            return best;
        }

        private static void EnsureSlowMoAccessorsInitialized()
        {
            if (slowMoAccessorsInitialized)
            {
                return;
            }
            slowMoAccessorsInitialized = true;

            getSlowMoFromTable =
                CompileIntGetter<SimulationDataTable>("SlowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("CurrentRallyState", "slowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("CurrentRallyState", "_padding0") ??
                CompileIntGetter<SimulationDataTable>("RallyRecord", "slowMoFramesRemaining") ??
                CompileIntGetter<SimulationDataTable>("MatchRecord", "slowMoFramesRemaining");

            getReservedFromTable =
                CompileIntGetter<SimulationDataTable>("CurrentHeader", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("currentHeader", "reservedHeader") ??
                CompileIntGetter<SimulationDataTable>("ReservedHeader");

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

        private static CharacterState MapAnimIdToOneShotState(SimAnimId anim)
        {
            switch (anim)
            {
                case SimAnimId.Spike: return CharacterState.Spike;
                case SimAnimId.Bump: return CharacterState.Bump;
                case SimAnimId.Slide: return CharacterState.Slide;
                case SimAnimId.SpikeLight: return CharacterState.SpikeLight;
                case SimAnimId.SpikeMedium: return CharacterState.SpikeMedium;
                case SimAnimId.SpikeStrong: return CharacterState.SpikeStrong;
                case SimAnimId.Serve: return ServeVisualState;
                default: return CharacterState.None;
            }
        }

        private static int GetOneShotHoldTicks(CharacterState state)
        {
            switch (state)
            {
                case ServeVisualState: return ServeHoldTicks;
                case CharacterState.Spike: return SpikeHoldTicks;
                case CharacterState.Bump: return BumpHoldTicks;
                case CharacterState.Slide: return SlideHoldTicks;
                case CharacterState.SpikeLight: return SpikeLightHoldTicks;
                case CharacterState.SpikeMedium: return SpikeMediumHoldTicks;
                case CharacterState.SpikeStrong: return SpikeStrongHoldTicks;
                default: return 0;
            }
        }

        private static bool IsOneShotAction(CharacterState state)
        {
            return state == CharacterState.Bump || state == CharacterState.Slide || state == ServeVisualState ||
                   state == CharacterState.Spike || state == CharacterState.SpikeLight ||
                   state == CharacterState.SpikeMedium || state == CharacterState.SpikeStrong;
        }

        public static bool IsSpikeVariant(CharacterState state)
        {
            return state == CharacterState.Spike || state == CharacterState.SpikeLight ||
                   state == CharacterState.SpikeMedium || state == CharacterState.SpikeStrong;
        }

        public static float GetSpikeClipBaseDurationSeconds(CharacterState state)
        {
            switch (state)
            {
                case CharacterState.Spike: return SpikeClipBaseDurationSec;
                case CharacterState.SpikeLight: return SpikeLightClipBaseDurationSec;
                case CharacterState.SpikeMedium: return SpikeMediumClipBaseDurationSec;
                case CharacterState.SpikeStrong: return SpikeStrongClipBaseDurationSec;
                default: return SpikeClipBaseDurationSec;
            }
        }

        private bool IsBallInPreServeResetState()
        {
            if (Simulation.SpikeInputAdapter.IsAnyInjectionExclusiveActive ||
                (Simulation.SpikeSimulationManager.Instance != null && Simulation.SpikeSimulationManager.Instance.ManualTickMode))
            {
                return false;
            }
            return dataTable != null &&
                   dataTable.IsInitialized &&
                   dataTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballRec) &&
                   ballRec.hasBallGameplayState &&
                   ballRec.stateFrame == 0;
        }

        private bool TryResolveActiveSpikeState(out CharacterState spikeState)
        {
            if (latestAnim != SimAnimId.Toss && !IsBallInPreServeResetState())
            {
                if (IsOneShotAction(activeAcceptedAction))
                {
                    if (IsSpikeVariant(activeAcceptedAction))
                    {
                        spikeState = activeAcceptedAction;
                        return true;
                    }
                }
                else if (visualHoldTicks > 0 && IsSpikeVariant(visualHoldState))
                {
                    spikeState = visualHoldState;
                    return true;
                }
            }

            spikeState = CharacterState.None;
            return false;
        }

        private static bool IsSpikeAction(CharacterState state)
        {
            return IsSpikeVariant(state);
        }

        private static int GetActionShortNameHash(CharacterState state)
        {
            switch (state)
            {
                case CharacterState.Bump: return BumpShortHash;
                case CharacterState.Slide: return SlideShortHash;
                case CharacterState.Toss: return TossShortHash;
                case CharacterState.TossRelease: return TossReleaseShortHash;
                case ServeVisualState: return ServeShortHash;
                case CharacterState.Spike: return SpikeShortHash;
                case CharacterState.SpikeLight: return SpikeLightShortHash;
                case CharacterState.SpikeMedium: return SpikeMediumShortHash;
                case CharacterState.SpikeStrong: return SpikeStrongShortHash;
                default: return 0;
            }
        }

        public void Update()
        {
            if (SimulationDataTable.Instance != dataTable && SimulationDataTable.Instance != null)
            {
                BindDataTable(false, false);
            }

            if (characterView != null && characterView.Animator == null)
            {
                characterView.InitializeComponents();
            }

            if (dataTable == null ||
                !dataTable.IsInitialized ||
                characterView == null ||
                characterView.Animator == null)
            {
                return;
            }

            bool onTheGround = CurrentAirborneState == Native.SimAirborneState.Grounded;

            CharacterState state;
            if (latestAnim == SimAnimId.Toss)
            {
                // Hold-Bump trajectory aiming (PrepareAttackServe, stateFrame == 0): keep character visually in Idle until release!
                state = CharacterState.Idle;
            }
            else if (IsOneShotAction(activeAcceptedAction))
            {
                state = activeAcceptedAction;
            }
            else if (visualHoldTicks > 0 && IsOneShotAction(visualHoldState))
            {
                state = visualHoldState;
            }
            else if (tossReleaseHoldTicks > 0 && latestAnim == SimAnimId.Idle)
            {
                // Authoritative attack-serve release toss animation (TOSSING_13..32); yields immediately on Move/Jump/Action/Reset.
                state = CharacterState.TossRelease;
            }
            else
            {
                switch (latestAnim)
                {
                    case SimAnimId.Jumping:
                    case SimAnimId.Fall:
                        state = CharacterState.Jump;
                        break;
                    case SimAnimId.Move:
                        state = CharacterState.Move;
                        break;
                    case SimAnimId.Idle:
                    default:
                        state = CharacterState.Idle;
                        break;
                }
            }

            if (IsSpikeVariant(state) && IsBallInPreServeResetState())
            {
                state = CharacterState.Idle;
            }

            bool stateChanged = state != boundState;
            if (stateChanged)
            {
                characterView.Animator.SetInteger(
                    StateHash,
                    (int)state
                );

                boundState = state;
            }

            if (onTheGround != boundOnTheGround)
            {
                characterView.Animator.SetBool(
                    OnTheGroundHash,
                    onTheGround
                );

                boundOnTheGround = onTheGround;
            }

            SyncSlowMotionAnimationSpeed();

#if UNITY_EDITOR
            bool didPlayOneShotClip = false;
#endif
            if (state == CharacterState.TossRelease && (stateChanged || pendingTossReleaseStart))
            {
                characterView.Animator.Play(TossReleaseShortHash, 0, 0f);
            }
            else if (state == CharacterState.Jump && pendingJumpStart && latestAnim == SimAnimId.Jumping)
            {
                characterView.Animator.Play(InAirShortHash, 0, 0f);
            }
            else if (IsOneShotAction(state) && (stateChanged || pendingActionStart))
            {
                Animator animator = characterView.Animator;
                int targetShortHash = GetActionShortNameHash(state);
                AnimatorStateInfo currentAnimation = animator.GetCurrentAnimatorStateInfo(0);
                if (currentAnimation.shortNameHash == targetShortHash)
                {
                    if (pendingActionStart)
                    {
                        animator.Play(currentAnimation.fullPathHash, 0, 0f);
                        ReplayTriggerCount++;
#if UNITY_EDITOR
                        didPlayOneShotClip = true;
#endif
                    }
                }
                else if (targetShortHash != 0)
                {
                    animator.Play(targetShortHash, 0, 0f);
#if UNITY_EDITOR
                    didPlayOneShotClip = true;
#endif
                    if (!stateChanged && pendingActionStart)
                    {
                        ReplayTriggerCount++;
                    }
                }
            }

#if UNITY_EDITOR
            if ((didPlayOneShotClip || stateChanged) && IsTieredSpikeCharacterState(state))
            {
                EmitEditorAnimatorPlayClipDiagnostic(state, characterView.Animator);
            }
#endif

            _ = pendingTossStart;
            pendingActionStart = false;
            pendingTossStart = false;
            pendingTossReleaseStart = false;
            pendingJumpStart = false;
        }

#if UNITY_EDITOR
        // Editor-only diagnostic telemetry ([SPIKE_M_DIAG][ANIM]) for Player (entityId == 0),
        // restricted strictly to SpikeLight / SpikeMedium / SpikeStrong.
        // Strictly read-only logging inside #if UNITY_EDITOR; never drives or branches gameplay/animation state.
        private struct PlayerSpikeGateDiagMetrics
        {
            public bool valid;
            public float posY;
            public float liftPx;
            public float maxLiftPx;
            public float gate80PosY;
            public float pct;
            public float delta80Px;
            public bool canSpike80;
        }

        private static bool IsTieredSpikeSimAnim(SimAnimId anim)
        {
            return anim == SimAnimId.SpikeLight ||
                   anim == SimAnimId.SpikeMedium ||
                   anim == SimAnimId.SpikeStrong;
        }

        private static bool IsTieredSpikeCharacterState(CharacterState state)
        {
            return state == CharacterState.SpikeLight ||
                   state == CharacterState.SpikeMedium ||
                   state == CharacterState.SpikeStrong;
        }

        private PlayerSpikeGateDiagMetrics ReadPlayerSpikeGateDiagMetrics()
        {
            PlayerSpikeGateDiagMetrics m = default;
            if (dataTable == null || !dataTable.IsInitialized || !dataTable.TryGetEntity(0, out var p))
            {
                return m;
            }

            float maxLiftPx = DiagBaseMaxLiftPx * Mathf.Max(0.1f, SpikeNativeBridge.GetMultiplierReality());
            float gate80PosY = DiagSimFloorY + DiagMinSpikeHeightRatio * maxLiftPx;
            float liftPx = p.posY - DiagSimFloorY;
            float pct = (liftPx / maxLiftPx) * 100f;
            float delta80Px = p.posY - gate80PosY;
            bool canSpike80 = !p.isGrounded &&
                              (p.posY >= gate80PosY - DiagGateEpsilonPx ||
                               p.airborneState == Native.SimAirborneState.Fall);

            m.valid = true;
            m.posY = p.posY;
            m.liftPx = liftPx;
            m.maxLiftPx = maxLiftPx;
            m.gate80PosY = gate80PosY;
            m.pct = pct;
            m.delta80Px = delta80Px;
            m.canSpike80 = canSpike80;
            return m;
        }

        private bool ShouldLogEditorSpikeMDiagnostics(int entityId)
        {
            return logSpikeMDiagnostics &&
                   Application.isPlaying &&
                   entityId == 0 &&
                   !Simulation.SpikeInputAdapter.IsAnyInjectionExclusiveActive &&
                   (Simulation.SpikeSimulationManager.Instance == null ||
                    !Simulation.SpikeSimulationManager.Instance.ManualTickMode);
        }

        private void EmitEditorSpikeMSnapshotDiagnostics(
            int entityId,
            ulong tick,
            bool hadPrevSnapshot,
            SimAnimId prevAnim,
            SimAnimId currentAnim,
            bool didCooldownResetOneShot,
            float cdRemainMs)
        {
            if (!IsTieredSpikeSimAnim(currentAnim) ||
                !((hadPrevSnapshot && currentAnim != prevAnim) || didCooldownResetOneShot) ||
                !ShouldLogEditorSpikeMDiagnostics(entityId))
            {
                return;
            }

            PlayerSpikeGateDiagMetrics m = ReadPlayerSpikeGateDiagMetrics();
            if (!m.valid)
            {
                return;
            }

            string resetSuffix = didCooldownResetOneShot ? ", cooldownReset=True" : string.Empty;
            Debug.Log($"[SPIKE_M_DIAG][ANIM] tick={tick} frame={Time.frameCount} t={Time.unscaledTime:F3}s | EVENT=SIM_ANIM_CHANGED | {prevAnim} -> {currentAnim} (cdRemain={cdRemainMs:F0}ms{resetSuffix}) | posY={m.posY:F1}px (lift={m.liftPx:F1}/{m.maxLiftPx:F1}px, pct={m.pct:F1}% vs 80% gate={m.gate80PosY:F1}px, delta80Px={m.delta80Px:+0.0;-0.0;0.0}px, canSpike80={m.canSpike80})");
        }

        private void EmitEditorAnimatorPlayClipDiagnostic(CharacterState targetState, Animator animator)
        {
            if (!IsTieredSpikeCharacterState(targetState) || animator == null || dataTable == null)
            {
                return;
            }
            if (!TryResolveEntityId(out int entityId) || !ShouldLogEditorSpikeMDiagnostics(entityId))
            {
                return;
            }

            PlayerSpikeGateDiagMetrics m = ReadPlayerSpikeGateDiagMetrics();
            if (!m.valid)
            {
                return;
            }

            string stateName = ResolveEditorDiagClipName(targetState);
            Debug.Log($"[SPIKE_M_DIAG][ANIM] tick={lastCommittedTick} frame={Time.frameCount} t={Time.unscaledTime:F3}s | EVENT=ANIMATOR_PLAY_CLIP | clip={stateName} (CharacterState={targetState}, animatorSpeed={animator.speed:F2}) | posY={m.posY:F1}px (lift={m.liftPx:F1}/{m.maxLiftPx:F1}px, pct={m.pct:F1}% vs 80% gate={m.gate80PosY:F1}px, delta80Px={m.delta80Px:+0.0;-0.0;0.0}px, canSpike80={m.canSpike80})");
        }

        private static string ResolveEditorDiagClipName(CharacterState state)
        {
            switch (state)
            {
                case CharacterState.SpikeLight: return "SpikeLight";
                case CharacterState.SpikeMedium: return "SpikeMedium";
                case CharacterState.SpikeStrong: return "SpikeStrong";
                default: return state.ToString();
            }
        }
#endif

        public void LateUpdate()
        {
            EnsureVisualPoolsInitialized();
            SyncSlowMotionAnimationSpeed();
            if (IsPausedWithSimulation || IsSlowMoTickFrozen)
            {
                return;
            }

            float dt = Time.deltaTime > 0.0001f ? Time.deltaTime : (1f / 60f);
            float animSpeedScale = IsSlowMotionActive ? slowMoAnimatorSpeedScale : normalAnimatorSpeed;

            // 1a. Stickman Fall animation override when C++ emits SimAnimId.Fall with no active one-shot hold
            if (latestAnim == SimAnimId.Fall &&
                !IsOneShotAction(activeAcceptedAction) &&
                visualHoldTicks <= 0 &&
                spriteRenderer != null &&
                cachedFallSprites != null &&
                cachedFallSprites.Length > 0)
            {
                int frameIndex = Mathf.Clamp((int)(fallElapsedSeconds * FallFrameRate), 0, cachedFallSprites.Length - 1);
                Sprite fallSprite = cachedFallSprites[frameIndex];
                if (fallSprite != null)
                {
                    spriteRenderer.sprite = fallSprite;
                }
                fallElapsedSeconds += dt * animSpeedScale;
            }
            // 1b. Brief 3-tick (~0.05s) crouch/touchdown continuity when landing into Idle (yields immediately to Move/Actions/Jump)
            else if (IsLandingRecoveryActive &&
                spriteRenderer != null &&
                cachedFallSprites != null &&
                cachedFallSprites.Length > 0)
            {
                Sprite landSprite = cachedFallSprites[cachedFallSprites.Length - 1];
                if (landSprite != null)
                {
                    spriteRenderer.sprite = landSprite;
                }
            }

            // 2. Boom Jump court shockwave ellipses expansion & fade
            if (shockwaveTimer > 0f)
            {
                shockwaveTimer = Mathf.Max(0f, shockwaveTimer - dt);
                float progress = 1f - (shockwaveTimer / ShockwaveDurationSeconds);
                UpdateShockwaveRings(progress);
            }

            // 3. Airborne Boom Jump (jump >= 170) cyan-white afterimage ghosts
            bool shouldEmitAfterimage =
                activeJumpIsBoomJump &&
                (CurrentAirborneState == Native.SimAirborneState.JumpUp ||
                 (CurrentAirborneState != Native.SimAirborneState.Grounded &&
                  (IsSpikeAction(activeAcceptedAction) || (visualHoldTicks > 0 && IsSpikeAction(visualHoldState)))));

            if (shouldEmitAfterimage)
            {
                afterimageSpawnCooldown -= dt;
                if (afterimageSpawnCooldown <= 0f)
                {
                    SpawnAfterimageGhost();
                    afterimageSpawnCooldown = AfterimageSpawnIntervalSeconds;
                }
            }

            for (int i = 0; i < AfterimageGhostPoolSize; i++)
            {
                if (afterimageTimers[i] <= 0f)
                {
                    continue;
                }

                afterimageTimers[i] = Mathf.Max(0f, afterimageTimers[i] - dt);
                SpriteRenderer ghost = afterimageRenderers[i];
                if (ghost == null)
                {
                    continue;
                }

                if (afterimageTimers[i] <= 0f)
                {
                    ghost.enabled = false;
                }
                else
                {
                    float normalizedLife = afterimageTimers[i] / AfterimageLifetimeSeconds;
                    Color c = AfterimageBaseTint;
                    c.a *= normalizedLife;
                    ghost.color = c;
                    ghost.transform.position = afterimageWorldPositions[i];
                    ApplyWorldScale(ghost.transform, afterimageWorldScales[i]);
                }
            }
        }
    }
}
