using System;
using System.Collections.Generic;
using Assets.Table;
using Native;
using Presentation.Character;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Presentation.V3
{
    /// <summary>
    /// V3 High-Resolution Illustrated 2D Anime Skeletal Rig & Direct Simulation-Driven Volleyball Animator.
    ///
    /// - Consumes SimulationDataTable & SimulationEntityReader.LastAnchorWorld directly (ZERO dependency on
    ///   legacy invisible Stickman KnightAnim.controller or v2 geometric PIL paper-doll parts).
    /// - Safe Replacement compliant: cleanly disables legacy SpriteRenderer, Animator, CharacterAnimationBinder,
    ///   and v2 AthleteRigVisualController at runtime while leaving legacy files intact until final retirement.
    /// - Eliminates all V2 defects:
    ///   * Zero "▼ YOU" OnGUI face occlusion (uses non-occluding Underfoot Court Halo Ring on FloorY).
    ///   * Strictly separates Aerial Boom Spikes vs. Grounded Standing Drive Spikes.
    ///   * Dedicated Overhead Finger Set on SimActionState.Set (actionStatus == 6) vs. Forearm Bump Dig.
    ///   * Tactical Two-Handed Vertical Net-Block Reach on defensive net jumps.
    ///   * Exact Floor-Skimming Pancake Dive Slide (zero mid-air hovering!).
    ///   * Zero per-frame GC allocations.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class V3AthleteAnimator : MonoBehaviour
    {
        private static readonly List<V3AthleteAnimator> ActiveAnimators = new List<V3AthleteAnimator>(4);

        public static bool HasActiveWorldIndicators => ActiveAnimators.Count > 0;
        public static IReadOnlyList<V3AthleteAnimator> ActiveInstances => ActiveAnimators;

        // Character-specific & shared high-res sprite caches
        private sealed class RigSpriteSet
        {
            public Sprite torso;
            public Sprite headNeutral;
            public Sprite headFocused;
            public Sprite headFierce;
            public Sprite forearm;
            public Sprite shin;
            public Sprite shoe;
        }

        private static RigSpriteSet sPlayer99;
        private static RigSpriteSet sRival01;
        private static Sprite sPelvis;
        private static Sprite sThigh;
        private static Sprite sUArm;
        private static Sprite sFArm;
        private static Sprite sHandOpen;
        private static Sprite sHandFist;
        private static Sprite sHandBump;
        private static Sprite sTorsoPrimary;
        private static Sprite sTorsoAccent;
        private static Sprite sThighShortsPrimary;
        private static Sprite sThighShortsAccent;
        private static Sprite sShinBase;
        private static Sprite sKneepadOverlay;
        private static Sprite sShoeBase;
        private static Sprite sShoeAccent;
        private static Sprite sWristbandOverlay;
        private static readonly Dictionary<string, Sprite> sArchetypeHeads = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static Sprite sVfxSlash;
        private static Sprite sVfxBurst;
        private static Sprite sVfxDust;
        private static Sprite sVfxJumpRing;
        private static readonly Sprite[] sJerseyDigits = new Sprite[10];
        private static Sprite sCaptainBar;
        private static Sprite sSoftShadowSprite;
        private static Sprite sUnderfootHaloSprite;
        private static bool sAssetsLoaded;
        private static bool sShowDevHitboxes;

        private static readonly Color BackLimbShade = new Color(0.83f, 0.84f, 0.89f, 1f);
        private static readonly Color PlayerHaloColor = new Color(1.00f, 0.34f, 0.32f, 0.72f);
        private static readonly Color OpponentHaloColor = new Color(0.32f, 0.68f, 1.00f, 0.56f);
        private static readonly Color SlashCyan = new Color(0.28f, 0.90f, 1.00f, 1f);
        private static readonly Color SlashGold = new Color(1.00f, 0.80f, 0.24f, 1f);
        private static readonly Color SlashCrimson = new Color(1.00f, 0.30f, 0.34f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveAnimators.Clear();
            sArchetypeHeads.Clear();
            sAssetsLoaded = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToSceneCharacters();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _ = scene;
            _ = mode;
            AttachToSceneCharacters();
        }

        public static void AttachToSceneCharacters()
        {
            if (!Application.isPlaying) return;
            CharacterView[] views = FindObjectsByType<CharacterView>(FindObjectsInactive.Exclude);
            if (views == null || views.Length == 0) return;

            EnsureAssetsLoaded();
            if (sPlayer99 == null || sPlayer99.torso == null) return;

            for (int i = 0; i < views.Length; i++)
            {
                CharacterView cv = views[i];
                if (cv == null) continue;
                if (cv.GetComponent<V3AthleteAnimator>() == null)
                {
                    cv.gameObject.AddComponent<V3AthleteAnimator>();
                }
            }
        }

        public static void ResetAllActiveVisualStatesImmediate()
        {
            for (int i = ActiveAnimators.Count - 1; i >= 0; i--)
            {
                V3AthleteAnimator anim = ActiveAnimators[i];
                if (anim == null)
                {
                    ActiveAnimators.RemoveAt(i);
                    continue;
                }
                anim.ResetStateImmediate();
            }
        }

        public static void RefreshAllActiveAppearancesFromSession()
        {
            for (int i = ActiveAnimators.Count - 1; i >= 0; i--)
            {
                V3AthleteAnimator anim = ActiveAnimators[i];
                if (anim == null)
                {
                    ActiveAnimators.RemoveAt(i);
                    continue;
                }
                anim.RefreshAppearanceFromSession();
            }
        }

        private static void EnsureAssetsLoaded()
        {
            if (sAssetsLoaded && sPlayer99 != null && sPlayer99.torso != null) return;
            sAssetsLoaded = true;

            sPlayer99 = LoadCharacterSet("p99");
            sRival01 = LoadCharacterSet("r01");

            sPelvis = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_pelvis");
            sThigh = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_thigh");
            sUArm = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_uarm");
            sFArm = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_farm");
            sHandOpen = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_hand_open");
            sHandFist = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_hand_fist");
            sHandBump = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_hand_bump");

            sTorsoPrimary = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_torso_primary");
            sTorsoAccent = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_torso_accent");
            sThighShortsPrimary = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_thigh_shorts_primary");
            sThighShortsAccent = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_thigh_shorts_accent");
            sShinBase = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_shin_base");
            sKneepadOverlay = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_kneepad_overlay");
            sShoeBase = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_shoe_base");
            sShoeAccent = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_shoe_accent");
            sWristbandOverlay = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_wristband_overlay");

            sArchetypeHeads.Clear();
            RegisterArchetypeHead("athlete_ss_thanh", sPlayer99.headNeutral);
            RegisterArchetypeHead("athlete_s_ryuji", sRival01.headNeutral);
            RegisterArchetypeHead("athlete_ss_ngoc", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_ss_ngoc"));
            RegisterArchetypeHead("athlete_ss_nam", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_ss_nam"));
            RegisterArchetypeHead("athlete_s_shinji", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_s_shinji"));
            RegisterArchetypeHead("athlete_s_akira", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_s_akira"));
            RegisterArchetypeHead("athlete_a_ws", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_a_ws"));
            RegisterArchetypeHead("athlete_a_mb", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_a_mb"));
            RegisterArchetypeHead("athlete_a_se", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_a_se"));
            RegisterArchetypeHead("athlete_b_ws", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_b_ws"));
            RegisterArchetypeHead("athlete_c_mb", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_c_mb"));
            RegisterArchetypeHead("athlete_d_rookie", Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_head_d_rookie"));

            sVfxSlash = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "vfx_slash_arc");
            sVfxBurst = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "vfx_impact_burst");
            sVfxDust = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "vfx_court_dust");
            sVfxJumpRing = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "vfx_jump_ring");
            for (int d = 0; d < 10; d++)
            {
                sJerseyDigits[d] = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_digit_" + d);
            }
            sCaptainBar = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "v3_captain_bar");

            EnsureProceduralFloorSprites();
        }

        private static void RegisterArchetypeHead(string key, Sprite sp)
        {
            if (!string.IsNullOrEmpty(key) && sp != null)
            {
                sArchetypeHeads[key] = sp;
            }
        }

        private static RigSpriteSet LoadCharacterSet(string prefix)
        {
            Sprite bespokeFarm = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_farm");
            return new RigSpriteSet
            {
                torso = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_torso"),
                headNeutral = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_head_neutral"),
                headFocused = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_head_focused"),
                headFierce = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_head_fierce"),
                forearm = bespokeFarm != null ? bespokeFarm : Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + "shared_farm"),
                shin = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_shin"),
                shoe = Resources.Load<Sprite>(V3RigMetrics.ResourcesPrefix + prefix + "_shoe")
            };
        }

        private static void EnsureProceduralFloorSprites()
        {
            if (sSoftShadowSprite == null)
            {
                const int sz = 128;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    name = "V3SoftShadowTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[sz * sz];
                float c = sz * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - c) / (c - 2f);
                        float dy = (y + 0.5f - c) / (c - 2f);
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - r);
                        a = a * a;
                        px[y * sz + x] = new Color32(8, 12, 22, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                sSoftShadowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 128f);
                sSoftShadowSprite.hideFlags = HideFlags.HideAndDontSave;
            }

            if (sUnderfootHaloSprite == null)
            {
                const int sz = 128;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    name = "V3UnderfootHaloTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[sz * sz];
                float c = sz * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - c) / (c - 2f);
                        float dy = (y + 0.5f - c) / (c - 2f);
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.11f);
                        ring = ring * ring;
                        float inner = r < 0.86f ? Mathf.Clamp01((r - 0.45f) / 0.41f) * 0.18f : 0f;
                        float a = Mathf.Clamp01(Mathf.Max(ring, inner));
                        px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                sUnderfootHaloSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 128f);
                sUnderfootHaloSprite.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        [Header("Court Proportions (2.26m = 80.7% of 2.80m C++ Net Height)")]
        [SerializeField] private float baseCourtHeightWorld = 2.26f;
        [SerializeField] private float runStrideWorldMeters = 2.15f;

        private CharacterView characterView;
        private SimulationEntityReader entityReader;
        private SpriteRenderer legacyRootSr;
        private Animator legacyAnimator;
        private CharacterAnimationBinder legacyBinder;
        private SimulationDataTable boundTable;

        private bool isOpponent;
        private uint entityId;
        private RigSpriteSet activeSprites;
        private AthleteAppearanceProfile activeProfile;
        private float heightScale = 1.0f;

        // Skeletal hierarchy transforms
        private Transform rigRoot;
        private Transform shadowTr;
        private SpriteRenderer shadowSr;
        private Transform haloTr;
        private SpriteRenderer haloSr;

        private Transform facingPivot;
        private Transform pelvisTr;
        private Transform torsoTr;
        private Transform jerseyNumPivotTr;
        private SpriteRenderer digitTensSr, digitOnesSr, captainBarSr;
        private string jerseyNumberStr = "99";
        private bool hasCaptainUnderline;
        private Color jerseyNumberColor = Color.white;
        private Transform headTr;

        private Transform bThighTr, bShinTr, bShoeTr;
        private Transform fThighTr, fShinTr, fShoeTr;
        private Transform bUArmTr, bFArmTr, bHandTr;
        private Transform fUArmTr, fFArmTr, fHandTr;

        // SpriteRenderers
        private SpriteRenderer pelvisSr, torsoSr, torsoAccentSr, headSr;
        private SpriteRenderer bThighSr, bThighShortsPrimSr, bThighShortsAccSr, bShinSr, bKneepadSr, bShoeSr, bShoeAccSr;
        private SpriteRenderer fThighSr, fThighShortsPrimSr, fThighShortsAccSr, fShinSr, fKneepadSr, fShoeSr, fShoeAccSr;
        private SpriteRenderer bUArmSr, bFArmSr, bWristbandSr, bHandSr;
        private SpriteRenderer fUArmSr, fFArmSr, fWristbandSr, fHandSr;

        // Action VFX nodes
        private Transform slashTr, burstTr, dustTr, jumpRingTr;
        private SpriteRenderer slashSr, burstSr, dustSr, jumpRingSr;

        // Direct Simulation-Driven Biomechanical State Machine
        private enum OneShotAction
        {
            None = 0,
            OverhandServe,
            AttackServeTossRelease,
            ForearmBump,
            OverheadFingerSet,
            FloorSkimmingSlide,
            SpikeLight,
            SpikeMedium,
            SpikeStrong
        }

        private OneShotAction activeOneShot = OneShotAction.None;
        private float oneShotElapsedSec;
        private float oneShotDurationSec = 0.42f;
        private bool activeSpikeIsAerial;
        private bool activeActionIsAirborne;

        private SimAnimId prevSimAnim = SimAnimId.None;
        private int prevActionStatus;
        private float prevCooldownRemainMs;
        private bool prevPreparingAttackServe;
        private bool prevBallInReset;
        private ulong lastSnapshotTick = ulong.MaxValue;
        private int sameSideTouchCount;
        private bool prevBallOnOpponentSide;

        private float facingSign = 1f;
        private float prevFacingSign = 1f;
        private float turnLeanBoost;

        private bool isGroundedNow = true;
        private bool wasGrounded = true;
        private bool activeJumpIsNetBlock;
        private bool hasSpikedThisJump;
        private float airAscentElapsedSec;
        private float airFallElapsedSec;
        private float expectedJumpAscentSec = 0.45f;
        private float landingTimerSec;
        private float runBrakeTimerSec;

        private float prevAnchorX;
        private float prevAnchorY;
        private bool hasPrevAnchorX;
        private float smoothedVelX;
        private float smoothedVelY;
        private float peakRecentSpeed;
        private float runCyclePhase;
        private float idleClockSec;

        private int lastLeftScore = -1;
        private int lastRightScore = -1;
        private float scoreReactionTimerSec;
        private bool scoreReactionWon;

        private float dustTimerSec;
        private float dustDurationSec = 0.30f;
        private Vector3 dustWorldOrigin;
        private float dustDirectionSign = 1f;

        private float jumpRingTimerSec;
        private const float JumpRingDurationSec = 0.46f;
        private Vector3 jumpRingWorldOrigin;

        private V3SkeletalPose currentPose;
        private bool poseInitialized;
        private bool hasPreviewOverridePose;
        private V3SkeletalPose previewOverridePose;

        public void SetPreviewOverridePose(V3SkeletalPose pose)
        {
            hasPreviewOverridePose = true;
            previewOverridePose = pose;
            currentPose = pose;
            poseInitialized = true;
        }

        public void ClearPreviewOverridePose()
        {
            hasPreviewOverridePose = false;
            poseInitialized = false;
        }

        // Diagnostic & Runtime Acceptance Test Readbacks
        public bool IsOpponent => isOpponent;
        public uint EntityId => entityId;
        public AthleteAppearanceProfile ActiveAppearanceProfile => activeProfile;
        public string ActiveArchetypeKey => activeProfile.archetypeKey;
        public string ActiveJerseyNumber => jerseyNumberStr;
        public string ActiveActionName { get; private set; } = "IdleReady";
        public bool IsGroundedNow => isGroundedNow;
        public bool IsNetBlockActive => !isGroundedNow && activeJumpIsNetBlock && activeOneShot == OneShotAction.None;
        public bool IsAerialSpikeActive => IsSpikeOneShot(activeOneShot) && activeSpikeIsAerial;
        public bool IsGroundedSpikeActive => IsSpikeOneShot(activeOneShot) && !activeSpikeIsAerial;
        public bool IsOverheadSetActive => activeOneShot == OneShotAction.OverheadFingerSet;
        public bool IsFloorSlideActive => activeOneShot == OneShotAction.FloorSkimmingSlide;
        public float CurrentActionProgress01 => oneShotDurationSec > 0.001f ? Mathf.Clamp01(oneShotElapsedSec / oneShotDurationSec) : 0f;
        public float LandingProgress01 => landingTimerSec > 0f ? 1f - Mathf.Clamp01(landingTimerSec / 0.24f) : 0f;
        public int OneShotTriggerCount { get; private set; }
        public bool IsSlowMotionActive => boundTable != null && boundTable.IsInitialized && boundTable.SlowMoFramesRemaining > 0;
        public bool IsPausedWithSimulation => IsSimulationLayerPaused();
        public bool IsLandingRecoveryActive => isGroundedNow && landingTimerSec > 0f && activeOneShot == OneShotAction.None;
        public V3SkeletalPose CurrentEvaluatedPose => currentPose;

        private static bool IsSimulationLayerPaused() =>
            Time.timeScale <= 0.0001f ||
            (SpikeSimulationManager.Instance != null && SpikeSimulationManager.Instance.IsPaused);

        private void Awake()
        {
            EnsureAssetsLoaded();
            if (sPlayer99 == null || sPlayer99.torso == null)
            {
                enabled = false;
                return;
            }

            characterView = GetComponent<CharacterView>();
            entityReader = GetComponent<SimulationEntityReader>();
            legacyRootSr = GetComponent<SpriteRenderer>();
            legacyAnimator = GetComponent<Animator>();
            legacyBinder = GetComponent<CharacterAnimationBinder>();

            isOpponent = (entityReader != null && entityReader.EntityId == SimulationDataTable.ENTITY_OPPONENT_1) ||
                         (characterView != null && characterView.Id == 3) ||
                         gameObject.name.IndexOf("Opponent", StringComparison.OrdinalIgnoreCase) >= 0;
            entityId = isOpponent ? SimulationDataTable.ENTITY_OPPONENT_1 : SimulationDataTable.ENTITY_PLAYER;
            facingSign = isOpponent ? -1f : 1f;
            prevFacingSign = facingSign;

            SuppressLegacyPresentationSystems();
            RefreshAppearanceFromSession();
            BindDataTable();
        }

        public void RefreshAppearanceFromSession()
        {
            EnsureAssetsLoaded();
            ApplyAppearanceProfile(AthleteAppearanceDatabase.ResolveForActiveMatch(isOpponent));
        }

        public void ApplyAppearanceProfile(AthleteAppearanceProfile profile)
        {
            EnsureAssetsLoaded();
            activeProfile = profile;
            heightScale = Mathf.Clamp(profile.heightScale > 0.1f ? profile.heightScale : 1.0f, 0.93f, 1.08f);

            if (profile.isBespokeHero)
            {
                bool ryuji = string.Equals(profile.archetypeKey, "athlete_s_ryuji", StringComparison.OrdinalIgnoreCase);
                activeSprites = ryuji ? sRival01 : sPlayer99;
                if (ryuji)
                {
                    jerseyNumberStr = "1";
                    hasCaptainUnderline = true;
                    jerseyNumberColor = new Color32(28, 44, 78, 255);
                }
                else
                {
                    jerseyNumberStr = !string.IsNullOrEmpty(profile.jerseyNumberText) ? profile.jerseyNumberText : "99";
                    hasCaptainUnderline = false;
                    jerseyNumberColor = Color.white;
                }
            }
            else
            {
                Sprite archHead = null;
                if (!string.IsNullOrEmpty(profile.archetypeKey))
                {
                    sArchetypeHeads.TryGetValue(profile.archetypeKey, out archHead);
                }
                if (archHead == null)
                {
                    archHead = isOpponent ? sRival01.headNeutral : sPlayer99.headNeutral;
                }

                activeSprites = new RigSpriteSet
                {
                    torso = sTorsoPrimary != null ? sTorsoPrimary : sPlayer99.torso,
                    headNeutral = archHead,
                    headFocused = archHead,
                    headFierce = archHead,
                    forearm = sPlayer99.forearm != null ? sPlayer99.forearm : sFArm,
                    shin = sShinBase != null ? sShinBase : sRival01.shin,
                    shoe = sShoeBase != null ? sShoeBase : sRival01.shoe
                };

                string rawJ = !string.IsNullOrEmpty(profile.jerseyNumberText) ? profile.jerseyNumberText.Trim() : (isOpponent ? "8" : "10");
                if (rawJ == "0" || rawJ == "00")
                {
                    jerseyNumberStr = "00";
                }
                else
                {
                    string trimmed = rawJ.TrimStart('0');
                    jerseyNumberStr = string.IsNullOrEmpty(trimmed) ? "00" : trimmed;
                }
                hasCaptainUnderline = profile.hasCaptainUnderline && jerseyNumberStr.Length == 1;
                jerseyNumberColor = profile.jerseyNumberColor.a > 0.1f ? profile.jerseyNumberColor : Color.white;
            }

            BuildIllustratedHierarchy();
            poseInitialized = false;
        }

        private void OnEnable()
        {
            if (!ActiveAnimators.Contains(this))
            {
                ActiveAnimators.Add(this);
            }
            SuppressLegacyPresentationSystems();
            BindDataTable();
        }

        private void OnDisable()
        {
            ActiveAnimators.Remove(this);
            UnbindDataTable();
        }

        public void ResetStateImmediate()
        {
            activeOneShot = OneShotAction.None;
            oneShotElapsedSec = 0f;
            activeSpikeIsAerial = false;
            activeActionIsAirborne = false;
            prevSimAnim = SimAnimId.None;
            prevActionStatus = 0;
            prevCooldownRemainMs = 0f;
            prevPreparingAttackServe = false;
            prevBallInReset = false;
            OneShotTriggerCount = 0;
            lastSnapshotTick = ulong.MaxValue;
            sameSideTouchCount = 0;
            prevBallOnOpponentSide = !isOpponent;
            isGroundedNow = true;
            wasGrounded = true;
            activeJumpIsNetBlock = false;
            hasSpikedThisJump = false;
            airAscentElapsedSec = 0f;
            airFallElapsedSec = 0f;
            landingTimerSec = 0f;
            runBrakeTimerSec = 0f;
            scoreReactionTimerSec = 0f;
            dustTimerSec = 0f;
            jumpRingTimerSec = 0f;
            hasPrevAnchorX = false;
            smoothedVelX = 0f;
            smoothedVelY = 0f;
            peakRecentSpeed = 0f;
            poseInitialized = false;
            ActiveActionName = "IdleReady";

            if (slashSr != null) slashSr.enabled = false;
            if (burstSr != null) burstSr.enabled = false;
            if (dustSr != null) dustSr.enabled = false;
            if (jumpRingSr != null) jumpRingSr.enabled = false;
        }

        private void SuppressLegacyPresentationSystems()
        {
            Transform oldV2Root = transform.Find("VolleyAceAnimeSkeletonRig");
            if (oldV2Root != null)
            {
                oldV2Root.gameObject.SetActive(false);
            }

            // Retire runtime invisible Stickman Animator & Stickman SpriteRenderer completely!
            if (legacyBinder != null && legacyBinder.enabled)
            {
                legacyBinder.enabled = false;
            }
            Transform oldBoomPool = transform.Find("BoomJumpVfxPool");
            if (oldBoomPool != null && oldBoomPool.gameObject.activeSelf)
            {
                oldBoomPool.gameObject.SetActive(false);
            }

            if (legacyAnimator != null && legacyAnimator.enabled)
            {
                legacyAnimator.enabled = false;
            }
            if (legacyRootSr != null)
            {
                legacyRootSr.sprite = null;
                legacyRootSr.enabled = false;
            }
            if (entityReader != null)
            {
                entityReader.ShowDebugHitboxRect = sShowDevHitboxes;
            }
        }

        private void BuildIllustratedHierarchy()
        {
            Transform existing = transform.Find(V3RigMetrics.RigRootObjectName);
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            int sortLayerId = legacyRootSr != null ? legacyRootSr.sortingLayerID : 0;
            int baseSort = isOpponent ? 900 : 960;
            bool customTint = !activeProfile.isBespokeHero;

            rigRoot = CreateNode(V3RigMetrics.RigRootObjectName, transform, Vector3.zero);

            // Ground contact shadow + non-occluding Underfoot Team Halo Ring (replaces face-occluding "▼ YOU" OnGUI!)
            shadowTr = CreateNode("CourtShadow", rigRoot, Vector3.zero);
            shadowSr = AddRenderer(shadowTr, sSoftShadowSprite, sortLayerId, -92, new Color(1f, 1f, 1f, 0.48f));

            haloTr = CreateNode("UnderfootTeamHalo", rigRoot, Vector3.zero);
            haloSr = AddRenderer(haloTr, sUnderfootHaloSprite, sortLayerId, -88, isOpponent ? OpponentHaloColor : PlayerHaloColor);

            facingPivot = CreateNode("FacingPivot", rigRoot, Vector3.zero);

            // Pelvis (root of articulated body)
            pelvisTr = CreateNode("Pelvis", facingPivot, new Vector3(0f, V3RigMetrics.StandingHipY, 0f));
            Color pelvisCol = customTint ? activeProfile.shortsPrimary : Color.white;
            pelvisSr = AddRenderer(pelvisTr, sPelvis, sortLayerId, baseSort + V3RigMetrics.SortPelvis, pelvisCol);

            // Back Leg (hip -> knee -> ankle, shaded 0.83x for crisp 2.5D limb separation)
            bThighTr = CreateNode("BackThigh", pelvisTr, new Vector3(V3RigMetrics.BackHipOffsetX, V3RigMetrics.HipJointOffsetY, 0f));
            bThighSr = AddRenderer(bThighTr, sThigh, sortLayerId, baseSort + V3RigMetrics.SortBackThigh, BackLimbShade);
            if (customTint && sThighShortsPrimary != null)
            {
                Transform bShPrimTr = CreateNode("BackShortsPrimary", bThighTr, Vector3.zero);
                bThighShortsPrimSr = AddRenderer(bShPrimTr, sThighShortsPrimary, sortLayerId, baseSort + V3RigMetrics.SortBackThigh + 1, MultiplyTint(activeProfile.shortsPrimary, BackLimbShade));
                if (sThighShortsAccent != null)
                {
                    Transform bShAccTr = CreateNode("BackShortsAccent", bThighTr, Vector3.zero);
                    bThighShortsAccSr = AddRenderer(bShAccTr, sThighShortsAccent, sortLayerId, baseSort + V3RigMetrics.SortBackThigh + 2, MultiplyTint(activeProfile.shortsAccent, BackLimbShade));
                }
            }

            bShinTr = CreateNode("BackShin", bThighTr, new Vector3(0f, -V3RigMetrics.ThighLen, 0f));
            bShinSr = AddRenderer(bShinTr, activeSprites.shin, sortLayerId, baseSort + V3RigMetrics.SortBackShin, BackLimbShade);
            if (customTint && sKneepadOverlay != null)
            {
                Transform bKpTr = CreateNode("BackKneepad", bShinTr, Vector3.zero);
                bKneepadSr = AddRenderer(bKpTr, sKneepadOverlay, sortLayerId, baseSort + V3RigMetrics.SortBackShin + 1, MultiplyTint(activeProfile.kneePadColor, BackLimbShade));
            }

            bShoeTr = CreateNode("BackShoe", bShinTr, new Vector3(0f, -V3RigMetrics.ShinLen, 0f));
            bShoeSr = AddRenderer(bShoeTr, activeSprites.shoe, sortLayerId, baseSort + V3RigMetrics.SortBackShoe, BackLimbShade);
            if (customTint && sShoeAccent != null)
            {
                Transform bShAccTr = CreateNode("BackShoeAccent", bShoeTr, Vector3.zero);
                bShoeAccSr = AddRenderer(bShAccTr, sShoeAccent, sortLayerId, baseSort + V3RigMetrics.SortBackShoe + 1, MultiplyTint(activeProfile.shoeAccent, BackLimbShade));
            }

            // Front Leg (FrontThigh sorts UNDER untucked Torso jersey hem; FrontShin/Shoe sort ABOVE Torso!)
            fThighTr = CreateNode("FrontThigh", pelvisTr, new Vector3(V3RigMetrics.FrontHipOffsetX, V3RigMetrics.HipJointOffsetY, 0f));
            fThighSr = AddRenderer(fThighTr, sThigh, sortLayerId, baseSort + V3RigMetrics.SortFrontThigh, Color.white);
            if (customTint && sThighShortsPrimary != null)
            {
                Transform fShPrimTr = CreateNode("FrontShortsPrimary", fThighTr, Vector3.zero);
                fThighShortsPrimSr = AddRenderer(fShPrimTr, sThighShortsPrimary, sortLayerId, baseSort + V3RigMetrics.SortFrontThigh + 1, activeProfile.shortsPrimary);
                if (sThighShortsAccent != null)
                {
                    Transform fShAccTr = CreateNode("FrontShortsAccent", fThighTr, Vector3.zero);
                    fThighShortsAccSr = AddRenderer(fShAccTr, sThighShortsAccent, sortLayerId, baseSort + V3RigMetrics.SortFrontThigh + 2, activeProfile.shortsAccent);
                }
            }

            fShinTr = CreateNode("FrontShin", fThighTr, new Vector3(0f, -V3RigMetrics.ThighLen, 0f));
            fShinSr = AddRenderer(fShinTr, activeSprites.shin, sortLayerId, baseSort + V3RigMetrics.SortFrontShin, Color.white);
            if (customTint && sKneepadOverlay != null)
            {
                Transform fKpTr = CreateNode("FrontKneepad", fShinTr, Vector3.zero);
                fKneepadSr = AddRenderer(fKpTr, sKneepadOverlay, sortLayerId, baseSort + V3RigMetrics.SortFrontShin + 1, activeProfile.kneePadColor);
            }

            fShoeTr = CreateNode("FrontShoe", fShinTr, new Vector3(0f, -V3RigMetrics.ShinLen, 0f));
            fShoeSr = AddRenderer(fShoeTr, activeSprites.shoe, sortLayerId, baseSort + V3RigMetrics.SortFrontShoe, Color.white);
            if (customTint && sShoeAccent != null)
            {
                Transform fShAccTr = CreateNode("FrontShoeAccent", fShoeTr, Vector3.zero);
                fShoeAccSr = AddRenderer(fShAccTr, sShoeAccent, sortLayerId, baseSort + V3RigMetrics.SortFrontShoe + 1, activeProfile.shoeAccent);
            }

            // Torso (child of Pelvis) + Accent Trim Overlay + Un-mirrored Dynamic Chest Jersey Numerals!
            torsoTr = CreateNode("Torso", pelvisTr, new Vector3(0f, V3RigMetrics.TorsoOffsetFromPelvisY, 0f));
            torsoSr = AddRenderer(torsoTr, activeSprites.torso, sortLayerId, baseSort + V3RigMetrics.SortTorso, customTint ? activeProfile.jerseyPrimary : Color.white);
            if (customTint && sTorsoAccent != null)
            {
                Transform tAccTr = CreateNode("TorsoAccent", torsoTr, Vector3.zero);
                torsoAccentSr = AddRenderer(tAccTr, sTorsoAccent, sortLayerId, baseSort + V3RigMetrics.SortTorso + 1, activeProfile.jerseyAccent);
            }

            jerseyNumPivotTr = CreateNode("JerseyNumber", torsoTr, new Vector3(0.185f, 0.72f, 0f));
            string numStr = string.IsNullOrEmpty(jerseyNumberStr) ? "99" : jerseyNumberStr.Trim();
            if (numStr.Length == 1)
            {
                Transform dCenterTr = CreateNode("DigitSingle", jerseyNumPivotTr, new Vector3(0f, 0.03f, 0f));
                int dSingle = char.IsDigit(numStr[0]) ? (numStr[0] - '0') : 1;
                digitOnesSr = AddRenderer(dCenterTr, sJerseyDigits[dSingle], sortLayerId, baseSort + V3RigMetrics.SortJerseyNum, jerseyNumberColor);
                if (hasCaptainUnderline && sCaptainBar != null)
                {
                    Transform barTr = CreateNode("CaptainBar", jerseyNumPivotTr, new Vector3(0f, -0.20f, 0f));
                    captainBarSr = AddRenderer(barTr, sCaptainBar, sortLayerId, baseSort + V3RigMetrics.SortJerseyNum, jerseyNumberColor);
                }
            }
            else
            {
                Transform dTensTr = CreateNode("DigitTens", jerseyNumPivotTr, new Vector3(-0.086f, 0f, 0f));
                Transform dOnesTr = CreateNode("DigitOnes", jerseyNumPivotTr, new Vector3(0.086f, 0f, 0f));
                int d0 = char.IsDigit(numStr[0]) ? (numStr[0] - '0') : 9;
                int d1 = char.IsDigit(numStr[1]) ? (numStr[1] - '0') : 9;
                digitTensSr = AddRenderer(dTensTr, sJerseyDigits[d0], sortLayerId, baseSort + V3RigMetrics.SortJerseyNum, jerseyNumberColor);
                digitOnesSr = AddRenderer(dOnesTr, sJerseyDigits[d1], sortLayerId, baseSort + V3RigMetrics.SortJerseyNum, jerseyNumberColor);
            }

            // Back Arm + optional Wristband overlay
            Sprite activeFarm = activeSprites.forearm != null ? activeSprites.forearm : sFArm;
            bUArmTr = CreateNode("BackUpperArm", torsoTr, new Vector3(V3RigMetrics.BackShoulderOffsetX, V3RigMetrics.BackShoulderY, 0f));
            bUArmSr = AddRenderer(bUArmTr, sUArm, sortLayerId, baseSort + V3RigMetrics.SortBackUArm, BackLimbShade);

            bFArmTr = CreateNode("BackForearm", bUArmTr, new Vector3(0f, -V3RigMetrics.UArmLen, 0f));
            bFArmSr = AddRenderer(bFArmTr, activeFarm, sortLayerId, baseSort + V3RigMetrics.SortBackFArm, BackLimbShade);
            if (customTint && activeProfile.hasWristband && sWristbandOverlay != null)
            {
                Transform bWbTr = CreateNode("BackWristband", bFArmTr, Vector3.zero);
                bWristbandSr = AddRenderer(bWbTr, sWristbandOverlay, sortLayerId, baseSort + V3RigMetrics.SortBackFArm + 1, MultiplyTint(activeProfile.jerseyAccent, BackLimbShade));
            }

            bHandTr = CreateNode("BackHand", bFArmTr, new Vector3(0f, -V3RigMetrics.FArmLen, 0f));
            bHandSr = AddRenderer(bHandTr, sHandOpen, sortLayerId, baseSort + V3RigMetrics.SortBackHand, BackLimbShade);

            // Head + tapered V-neck collar plug (sorted ABOVE Torso so chin/roar stay 100% visible at all head pitches!)
            headTr = CreateNode("Head", torsoTr, new Vector3(V3RigMetrics.TorsoNeckOffsetX, V3RigMetrics.TorsoNeckOffsetY, 0f));
            headSr = AddRenderer(headTr, activeSprites.headNeutral, sortLayerId, baseSort + V3RigMetrics.SortHead, Color.white);

            // Front Arm + optional Wristband overlay
            fUArmTr = CreateNode("FrontUpperArm", torsoTr, new Vector3(V3RigMetrics.FrontShoulderOffsetX, V3RigMetrics.TorsoShoulderY, 0f));
            fUArmSr = AddRenderer(fUArmTr, sUArm, sortLayerId, baseSort + V3RigMetrics.SortFrontUArm, Color.white);

            fFArmTr = CreateNode("FrontForearm", fUArmTr, new Vector3(0f, -V3RigMetrics.UArmLen, 0f));
            fFArmSr = AddRenderer(fFArmTr, activeFarm, sortLayerId, baseSort + V3RigMetrics.SortFrontFArm, Color.white);
            if (customTint && activeProfile.hasWristband && sWristbandOverlay != null)
            {
                Transform fWbTr = CreateNode("FrontWristband", fFArmTr, Vector3.zero);
                fWristbandSr = AddRenderer(fWbTr, sWristbandOverlay, sortLayerId, baseSort + V3RigMetrics.SortFrontFArm + 1, activeProfile.jerseyAccent);
            }

            fHandTr = CreateNode("FrontHand", fFArmTr, new Vector3(0f, -V3RigMetrics.FArmLen, 0f));
            fHandSr = AddRenderer(fHandTr, sHandOpen, sortLayerId, baseSort + V3RigMetrics.SortFrontHand, Color.white);

            // Studio-Illustrated Anime Action VFX Nodes
            slashTr = CreateNode("V3SwingSlashArc", facingPivot, new Vector3(0.45f, 3.35f, 0f));
            slashSr = AddRenderer(slashTr, sVfxSlash, sortLayerId, baseSort + V3RigMetrics.SortActionVfxFront, Color.clear);
            slashSr.enabled = false;

            burstTr = CreateNode("V3ImpactBurst", facingPivot, new Vector3(1.10f, 3.80f, 0f));
            burstSr = AddRenderer(burstTr, sVfxBurst, sortLayerId, baseSort + V3RigMetrics.SortActionVfxFront + 1, Color.clear);
            burstSr.enabled = false;

            dustTr = CreateNode("V3CourtDust", rigRoot, Vector3.zero);
            dustSr = AddRenderer(dustTr, sVfxDust, sortLayerId, baseSort + V3RigMetrics.SortActionVfxBack, Color.clear);
            dustSr.enabled = false;

            jumpRingTr = CreateNode("V3BoomJumpRing", rigRoot, Vector3.zero);
            jumpRingSr = AddRenderer(jumpRingTr, sVfxJumpRing, sortLayerId, -86, Color.clear);
            jumpRingSr.enabled = false;
        }

        private Transform CreateNode(string nodeName, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(nodeName);
            go.layer = gameObject.layer;
            Transform tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = localPos;
            tr.localRotation = Quaternion.identity;
            tr.localScale = Vector3.one;
            return tr;
        }

        private static Color MultiplyTint(Color a, Color b)
        {
            return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        }

        private static SpriteRenderer AddRenderer(Transform tr, Sprite sp, int sortLayerId, int sortOrder, Color col)
        {
            var sr = tr.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerID = sortLayerId;
            sr.sortingOrder = sortOrder;
            sr.color = col;
            return sr;
        }

        private void BindDataTable()
        {
            SimulationDataTable table = SimulationDataTable.Instance;
            if (ReferenceEquals(boundTable, table)) return;
            UnbindDataTable();
            boundTable = table;
            if (boundTable != null)
            {
                boundTable.OnSnapshotCommitted += HandleSnapshotCommitted;
                if (boundTable.IsInitialized)
                {
                    HandleSnapshotCommitted(boundTable.CurrentTick);
                }
            }
        }

        private void UnbindDataTable()
        {
            if (boundTable != null)
            {
                boundTable.OnSnapshotCommitted -= HandleSnapshotCommitted;
                boundTable = null;
            }
        }

        private void HandleSnapshotCommitted(ulong tick)
        {
            if (boundTable == null || !boundTable.IsInitialized) return;
            if (lastSnapshotTick != ulong.MaxValue && tick < lastSnapshotTick)
            {
                ResetStateImmediate();
            }
            lastSnapshotTick = tick;

            if (!boundTable.TryGetEntity(entityId, out SimulationEntityRecord rec)) return;

            bool hasBall = boundTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballRec);
            bool ballInReset = hasBall && ballRec.stateFrame == 0;
            if (hasBall)
            {
                if (ballRec.stateFrame != -1)
                {
                    sameSideTouchCount = 0;
                }
                else
                {
                    bool nowOnOppSide = (ballRec.posX + ballRec.sizeX * 0.5f) >= CourtGeometry.NetX;
                    if (nowOnOppSide != prevBallOnOpponentSide)
                    {
                        sameSideTouchCount = 0;
                        prevBallOnOpponentSide = nowOnOppSide;
                    }
                }
            }

            // 1. Authoritative Facing Direction
            if (rec.facingDirection != 0)
            {
                float newSign = rec.facingDirection < 0 ? -1f : 1f;
                if (Mathf.Abs(newSign - prevFacingSign) > 0.5f)
                {
                    turnLeanBoost = 1.0f;
                    prevFacingSign = newSign;
                }
                facingSign = newSign;
            }

            // 2. Authoritative Grounded vs. Airborne State
            bool nowGrounded = rec.isGrounded && (rec.animId != SimAnimId.Jumping && rec.animId != SimAnimId.Fall);
            if (wasGrounded && !nowGrounded)
            {
                // Liftoff!
                hasSpikedThisJump = false;
                airAscentElapsedSec = 0f;
                airFallElapsedSec = 0f;
                float jumpStat = isOpponent ? SpikeMetaSession.OpponentStats.jump : SpikeMetaSession.PlayerStats.jump;
                if (jumpStat <= 0f) jumpStat = 170f;
                expectedJumpAscentSec = CharacterAnimationBinder.ComputeExpectedJumpAscentSeconds(jumpStat);

                // Determine whether this jump is a Tactical Net Block or Offensive Approach!
                float charCenterSimX = rec.posX + rec.sizeX * 0.5f;
                float distToNetMeters = Mathf.Abs(charCenterSimX - CourtGeometry.NetX) / CourtGeometry.PixelsPerMeter;
                bool ballOnOtherSide = false;
                if (hasBall && ballRec.stateFrame == -1 && ballRec.posY > CourtGeometry.FloorY + 85f)
                {
                    float ballCenterSimX = ballRec.posX + ballRec.sizeX * 0.5f;
                    ballOnOtherSide = isOpponent
                        ? (ballCenterSimX <= CourtGeometry.NetX + 75f)
                        : (ballCenterSimX >= CourtGeometry.NetX - 75f);
                }
                activeJumpIsNetBlock = distToNetMeters <= 2.25f && ballOnOtherSide;

                Vector3 anchor = GetAuthoritativeFootWorld();
                SpawnDust(anchor.x, -facingSign, 1.05f);
                if (jumpStat >= 169.9f)
                {
                    TriggerBoomJumpRing(anchor.x);
                }
            }
            else if (!wasGrounded && nowGrounded)
            {
                // Touchdown!
                activeJumpIsNetBlock = false;
                hasSpikedThisJump = false;
                landingTimerSec = 0.24f;
                Vector3 anchor = GetAuthoritativeFootWorld();
                SpawnDust(anchor.x, facingSign, 1.25f);
                if (IsSpikeOneShot(activeOneShot) && activeSpikeIsAerial)
                {
                    // Cleanly transition aerial spike follow-through into grounded landing crouch on touchdown
                    activeOneShot = OneShotAction.None;
                }
            }
            wasGrounded = nowGrounded;
            isGroundedNow = nowGrounded;

            // 3. Detect One-Shot Volleyball Skill Acceptances directly from SimAnimId + actionStatus!
            SimAnimId anim = rec.animId;
            int actStatus = rec.actionStatus;
            float cdRemain = rec.cooldownRemainMs;
            float cdDur = rec.cooldownDurationMs;
            bool isPrepServe = rec.IsPreparingAttackServe || anim == SimAnimId.Toss;

            // Detect 2-phase Attack Serve Toss Release handshake
            if (prevPreparingAttackServe && !isPrepServe && !ballInReset && nowGrounded && anim != SimAnimId.Move)
            {
                StartOneShot(OneShotAction.AttackServeTossRelease, 0.40f, false, false);
            }
            else if (activeOneShot == OneShotAction.AttackServeTossRelease && (!nowGrounded || anim == SimAnimId.Move))
            {
                activeOneShot = OneShotAction.None;
            }

            bool enteredBallReset = ballInReset && !prevBallInReset;
            if (enteredBallReset && IsSpikeOneShot(activeOneShot))
            {
                activeOneShot = OneShotAction.None;
            }

            bool newCooldownTriggered = cdRemain > prevCooldownRemainMs + 8f;
            bool newAnimEntered = anim != prevSimAnim || (actStatus != prevActionStatus && actStatus == (int)SimActionState.Set);

            if (newAnimEntered || newCooldownTriggered)
            {
                if (anim == SimAnimId.Serve)
                {
                    StartOneShot(OneShotAction.OverhandServe, 0.48f, false, !nowGrounded);
                }
                else if (anim == SimAnimId.Slide)
                {
                    StartOneShot(OneShotAction.FloorSkimmingSlide, 0.72f, false, false);
                    SpawnDust(GetAuthoritativeFootWorld().x, -facingSign, 1.40f);
                }
                else if (actStatus == (int)SimActionState.Set || (anim == SimAnimId.Bump && actStatus == 6))
                {
                    sameSideTouchCount++;
                    StartOneShot(OneShotAction.OverheadFingerSet, 0.42f, false, !nowGrounded);
                }
                else if (anim == SimAnimId.Bump)
                {
                    sameSideTouchCount++;
                    float ballCenterY = hasBall ? (ballRec.posY + ballRec.sizeY * 0.5f) : 0f;
                    bool highOverheadReceive = hasBall && ballCenterY >= (rec.posY + rec.sizeY * 0.68f);
                    bool secondTouchSet = hasBall && sameSideTouchCount >= 2 && ballCenterY >= (rec.posY + rec.sizeY * 0.35f);
                    bool playOverheadSet = highOverheadReceive || secondTouchSet;
                    StartOneShot(
                        playOverheadSet ? OneShotAction.OverheadFingerSet : OneShotAction.ForearmBump,
                        playOverheadSet ? 0.42f : 0.40f,
                        false,
                        !nowGrounded);
                }
                else if ((anim == SimAnimId.SpikeStrong || anim == SimAnimId.SpikeMedium ||
                          anim == SimAnimId.SpikeLight || anim == SimAnimId.Spike) && (!ballInReset || nowGrounded))
                {
                    OneShotAction spikeKind = anim == SimAnimId.SpikeStrong ? OneShotAction.SpikeStrong
                                            : (anim == SimAnimId.SpikeLight ? OneShotAction.SpikeLight : OneShotAction.SpikeMedium);
                    bool aerial = !nowGrounded || (rec.posY > CourtGeometry.FloorY + 10f);
                    float dur = cdDur > 50f ? Mathf.Clamp(cdDur * 0.001f, 0.34f, 0.56f) : 0.42f;
                    activeJumpIsNetBlock = false;
                    if (aerial) hasSpikedThisJump = true;
                    StartOneShot(spikeKind, dur, aerial, aerial);
                }
            }

            prevSimAnim = anim;
            prevActionStatus = actStatus;
            prevCooldownRemainMs = cdRemain;
            prevPreparingAttackServe = isPrepServe;
            prevBallInReset = ballInReset;

            // 4. Dead-ball rally score reactions
            SimulationMatchRecord mr = boundTable.MatchRecord;
            if (lastLeftScore < 0)
            {
                lastLeftScore = mr.leftScore;
                lastRightScore = mr.rightScore;
            }
            else
            {
                if (mr.leftScore > lastLeftScore)
                {
                    scoreReactionWon = !isOpponent;
                    scoreReactionTimerSec = 1.25f;
                }
                else if (mr.rightScore > lastRightScore)
                {
                    scoreReactionWon = isOpponent;
                    scoreReactionTimerSec = 1.25f;
                }
                lastLeftScore = mr.leftScore;
                lastRightScore = mr.rightScore;
            }
        }

        private void StartOneShot(OneShotAction action, float durationSec, bool spikeIsAerial, bool isAirborne)
        {
            activeOneShot = action;
            oneShotElapsedSec = 0f;
            oneShotDurationSec = Mathf.Max(0.15f, durationSec);
            activeSpikeIsAerial = spikeIsAerial;
            activeActionIsAirborne = isAirborne;
            OneShotTriggerCount++;
        }

        private static bool IsSpikeOneShot(OneShotAction a)
        {
            return a == OneShotAction.SpikeLight || a == OneShotAction.SpikeMedium || a == OneShotAction.SpikeStrong;
        }

        private Vector3 GetAuthoritativeFootWorld()
        {
            if (entityReader != null && boundTable != null && boundTable.IsInitialized)
            {
                return entityReader.LastAnchorWorld;
            }
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            return new Vector3(transform.position.x, floorY, transform.position.z);
        }

        private void LateUpdate()
        {
            SimulateStep(Time.deltaTime);
        }

        public void SimulateStep(float rawDt)
        {
            if (rigRoot == null || pelvisTr == null) return;
            SuppressLegacyPresentationSystems();
            BindDataTable();

            if (!isOpponent && Input.GetKeyDown(KeyCode.F8))
            {
                sShowDevHitboxes = !sShowDevHitboxes;
            }
            if (entityReader != null && entityReader.ShowDebugHitboxRect != sShowDevHitboxes)
            {
                entityReader.ShowDebugHitboxRect = sShowDevHitboxes;
            }

            bool paused = IsSimulationLayerPaused();
            bool slowMo = boundTable != null && boundTable.IsInitialized && boundTable.SlowMoFramesRemaining > 0;
            float simDt = paused ? 0f : (rawDt * (slowMo ? 0.14f : 1.0f));

            // 1. Anchor rigRoot directly at SimulationEntityReader.LastAnchorWorld (exact bottom-center of C++ AABB!)
            // Preserve positive world X/Y orientation on rigRoot even when CharacterDirectionConsumer flips parent localScale.x < 0!
            Vector3 anchorWorld = GetAuthoritativeFootWorld();
            Vector3 parentScale = transform.lossyScale;
            float parentSignX = parentScale.x < 0f ? -1f : 1f;
            float parentSignY = parentScale.y < 0f ? -1f : 1f;
            float invPx = parentSignX / Mathf.Max(0.05f, Mathf.Abs(parentScale.x));
            float invPy = parentSignY / Mathf.Max(0.05f, Mathf.Abs(parentScale.y));
            rigRoot.localScale = new Vector3(invPx, invPy, 1f);
            rigRoot.position = anchorWorld;

            // 2. Measure authoritative horizontal court velocity (for zero-foot-skating stride coupling & braking crouch)
            float instVelX = 0f;
            float instVelY = 0f;
            if (hasPrevAnchorX && !paused && rawDt > 0.0001f)
            {
                instVelX = (anchorWorld.x - prevAnchorX) / rawDt;
                instVelY = (anchorWorld.y - prevAnchorY) / rawDt;
            }
            prevAnchorX = anchorWorld.x;
            prevAnchorY = anchorWorld.y;
            hasPrevAnchorX = true;

            if (!paused)
            {
                smoothedVelX = Mathf.Lerp(smoothedVelX, instVelX, 1f - Mathf.Exp(-20f * rawDt));
                smoothedVelY = Mathf.Lerp(smoothedVelY, instVelY, 1f - Mathf.Exp(-20f * rawDt));
                float absSpeed = Mathf.Abs(smoothedVelX);
                if (absSpeed > 2.1f)
                {
                    peakRecentSpeed = Mathf.Max(peakRecentSpeed, absSpeed);
                }
                else if (peakRecentSpeed > 2.2f && absSpeed < 0.55f && isGroundedNow)
                {
                    runBrakeTimerSec = 0.14f;
                    peakRecentSpeed = 0f;
                    SpawnDust(anchorWorld.x, facingSign, 0.85f);
                }
                else
                {
                    peakRecentSpeed = Mathf.MoveTowards(peakRecentSpeed, 0f, rawDt * 4f);
                }

                idleClockSec += simDt;
                if (turnLeanBoost > 0f) turnLeanBoost = Mathf.Max(0f, turnLeanBoost - rawDt * 7.0f);
                if (landingTimerSec > 0f) landingTimerSec = Mathf.Max(0f, landingTimerSec - simDt);
                if (runBrakeTimerSec > 0f) runBrakeTimerSec = Mathf.Max(0f, runBrakeTimerSec - simDt);
                if (scoreReactionTimerSec > 0f) scoreReactionTimerSec = Mathf.Max(0f, scoreReactionTimerSec - simDt);

                if (activeOneShot != OneShotAction.None)
                {
                    oneShotElapsedSec += simDt;
                    if (oneShotElapsedSec >= oneShotDurationSec)
                    {
                        activeOneShot = OneShotAction.None;
                    }
                }
            }

            // 3. Compute subtle ball-tracking gaze pitch for lively anime eye/head focus
            float ballLookPitch = ComputeBallLookPitchDeg(anchorWorld);

            // 4. Evaluate target biomechanical pose & Action VFX
            V3SkeletalPose targetPose;
            float blendRate = 24f;
            bool showSlash = false;
            bool showBurst = false;

            if (hasPreviewOverridePose)
            {
                targetPose = previewOverridePose;
                currentPose = previewOverridePose;
                poseInitialized = true;
            }
            else if (activeOneShot != OneShotAction.None)
            {
                float t01 = Mathf.Clamp01(oneShotElapsedSec / Mathf.Max(0.05f, oneShotDurationSec));
                switch (activeOneShot)
                {
                    case OneShotAction.SpikeLight:
                    case OneShotAction.SpikeMedium:
                    case OneShotAction.SpikeStrong:
                    {
                        int tier = activeOneShot == OneShotAction.SpikeStrong ? 3
                                 : (activeOneShot == OneShotAction.SpikeLight ? 1 : 2);
                        if (activeSpikeIsAerial)
                        {
                            targetPose = V3BiomechanicalPoseLibrary.EvaluateAerialSpike(t01, tier);
                            ActiveActionName = tier == 3 ? "AerialSpikeStrong" : (tier == 1 ? "AerialSpikeLight" : "AerialSpikeMedium");
                        }
                        else
                        {
                            targetPose = V3BiomechanicalPoseLibrary.EvaluateGroundedSpike(t01, tier);
                            ActiveActionName = tier == 3 ? "GroundedSpikeStrong" : (tier == 1 ? "GroundedSpikeLight" : "GroundedSpikeMedium");
                        }
                        blendRate = 40f;
                        UpdateSpikeActionVfx(t01, tier, activeSpikeIsAerial, out showSlash, out showBurst);
                        break;
                    }
                    case OneShotAction.OverhandServe:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateOverhandServe(t01);
                        ActiveActionName = "OverhandServe";
                        blendRate = 32f;
                        UpdateServeActionVfx(t01, out showSlash);
                        break;

                    case OneShotAction.AttackServeTossRelease:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateAttackServeTossRelease(t01);
                        ActiveActionName = "AttackServeTossRelease";
                        blendRate = 30f;
                        break;

                    case OneShotAction.OverheadFingerSet:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateOverheadFingerSet(t01, activeActionIsAirborne || !isGroundedNow);
                        ActiveActionName = "OverheadFingerSet";
                        blendRate = 34f;
                        break;

                    case OneShotAction.ForearmBump:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateForearmBump(t01, activeActionIsAirborne || !isGroundedNow);
                        ActiveActionName = "ForearmBump";
                        blendRate = 55f;
                        break;

                    case OneShotAction.FloorSkimmingSlide:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateFloorSkimmingSlide(t01);
                        ActiveActionName = "FloorSkimmingSlide";
                        blendRate = 55f;
                        if (!paused && t01 > 0.16f && t01 < 0.64f && dustTimerSec <= 0.08f)
                        {
                            SpawnDust(anchorWorld.x - facingSign * 0.40f, -facingSign, 0.95f);
                        }
                        break;

                    default:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateIdleReady(idleClockSec, ballLookPitch);
                        ActiveActionName = "IdleReady";
                        break;
                }
            }
            else if (prevPreparingAttackServe && isGroundedNow)
            {
                targetPose = V3BiomechanicalPoseLibrary.EvaluateAttackServeTossPrep(idleClockSec);
                ActiveActionName = "AttackServeTossPrep";
                blendRate = 22f;
            }
            else if (!isGroundedNow)
            {
                bool falling = prevSimAnim == SimAnimId.Fall || hasSpikedThisJump || smoothedVelY < -0.25f;
                if (activeJumpIsNetBlock && !hasSpikedThisJump)
                {
                    if (!paused) airAscentElapsedSec += simDt;
                    float blockSpan = Mathf.Max(0.45f, expectedJumpAscentSec * 1.55f);
                    float blockT = Mathf.Clamp01(airAscentElapsedSec / blockSpan);
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateDefensiveNetBlock(blockT);
                    ActiveActionName = "DefensiveNetBlock";
                    blendRate = 36f;
                }
                else if (falling)
                {
                    if (!paused) airFallElapsedSec += simDt;
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateFall(Mathf.Clamp01(airFallElapsedSec / 0.42f));
                    ActiveActionName = "AirborneFall";
                    blendRate = 20f;
                }
                else
                {
                    if (!paused) airAscentElapsedSec += simDt;
                    float jumpT = Mathf.Clamp01(airAscentElapsedSec / Mathf.Max(0.25f, expectedJumpAscentSec));
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateOffensiveJump(jumpT);
                    ActiveActionName = "OffensiveJump";
                    blendRate = 34f;
                }
            }
            else if (Mathf.Abs(smoothedVelX) > 0.35f)
            {
                float speedAbs = Mathf.Max(2.8f, Mathf.Abs(smoothedVelX));
                if (!paused)
                {
                    float stride = Mathf.Max(1.1f, runStrideWorldMeters * heightScale);
                    runCyclePhase = Mathf.Repeat(runCyclePhase + (speedAbs * simDt) / stride, 1f);
                }
                float forwardDot = smoothedVelX * facingSign;
                targetPose = V3BiomechanicalPoseLibrary.EvaluateSprint(runCyclePhase, forwardDot, turnLeanBoost);
                ActiveActionName = "Sprint";
                blendRate = 30f;
                landingTimerSec = 0f;
            }
            else if (landingTimerSec > 0f)
            {
                float lt = 1f - Mathf.Clamp01(landingTimerSec / 0.24f);
                targetPose = V3BiomechanicalPoseLibrary.EvaluateLanding(lt);
                ActiveActionName = "LandingRecovery";
                blendRate = 52f;
            }
            else if (runBrakeTimerSec > 0f)
            {
                float bt = 1f - Mathf.Clamp01(runBrakeTimerSec / 0.14f);
                targetPose = V3BiomechanicalPoseLibrary.EvaluateRunStopBrake(bt);
                ActiveActionName = "RunStopBrake";
                blendRate = 32f;
            }
            else if (IsDeadBallReactionActive(out bool wonReaction))
            {
                targetPose = wonReaction
                    ? V3BiomechanicalPoseLibrary.EvaluateCelebrate(idleClockSec)
                    : V3BiomechanicalPoseLibrary.EvaluateSlump(idleClockSec);
                ActiveActionName = wonReaction ? "PointCelebrate" : "PointSlump";
                blendRate = 16f;
            }
            else
            {
                targetPose = V3BiomechanicalPoseLibrary.EvaluateIdleReady(idleClockSec, ballLookPitch);
                ActiveActionName = "IdleReady";
                blendRate = 18f;
            }

            if (!showSlash && slashSr != null && slashSr.enabled) slashSr.enabled = false;
            if (!showBurst && burstSr != null && burstSr.enabled) burstSr.enabled = false;

            // 5. Smooth exponential pose blending
            if (!poseInitialized || paused)
            {
                currentPose = targetPose;
                poseInitialized = true;
            }
            else
            {
                float alpha = 1f - Mathf.Exp(-blendRate * rawDt);
                currentPose = V3SkeletalPose.Lerp(in currentPose, in targetPose, alpha);
                // Keep both forearms 100% welded together whenever clasped in BumpPlatform (zero single-arm split!)
                if (currentPose.frontHand == V3HandMode.BumpPlatform || targetPose.frontHand == V3HandMode.BumpPlatform)
                {
                    currentPose.frontHand = V3HandMode.BumpPlatform;
                    currentPose.backHand = V3HandMode.BumpPlatform;
                    currentPose.bUArmZ = currentPose.fUArmZ + 3f;
                    currentPose.bFArmZ = currentPose.fFArmZ - 1f;
                }
            }

            // 6. Apply pose to skeleton with exact floor/slide contact solver
            float rigWorldScale = (baseCourtHeightWorld * heightScale) / V3RigMetrics.UnscaledStandingHeight;
            facingPivot.localPosition = Vector3.zero;
            facingPivot.localScale = new Vector3(
                rigWorldScale * facingSign * Mathf.Max(0.85f, currentPose.scaleX),
                rigWorldScale * Mathf.Max(0.85f, currentPose.scaleY),
                1f);

            ApplyPoseToSkeleton(in currentPose);

            // 7. Update Court Shadow, Underfoot Halo, Dust & Boom Jump Ring on FloorY
            UpdateFloorOverlaysAndVfx(anchorWorld, rawDt, paused);
        }

        private void ApplyPoseToSkeleton(in V3SkeletalPose p)
        {
            pelvisTr.localRotation = Quaternion.Euler(0f, 0f, p.pelvisZ);
            torsoTr.localRotation = Quaternion.Euler(0f, 0f, p.torsoZ - p.pelvisZ);
            headTr.localRotation = Quaternion.Euler(0f, 0f, p.headZ);

            bThighTr.localRotation = Quaternion.Euler(0f, 0f, p.bThighZ - p.pelvisZ);
            bShinTr.localRotation = Quaternion.Euler(0f, 0f, p.bShinZ);
            bShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.bFootZ);

            fThighTr.localRotation = Quaternion.Euler(0f, 0f, p.fThighZ - p.pelvisZ);
            fShinTr.localRotation = Quaternion.Euler(0f, 0f, p.fShinZ);
            fShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.fFootZ);

            bUArmTr.localRotation = Quaternion.Euler(0f, 0f, p.bUArmZ - p.torsoZ);
            bFArmTr.localRotation = Quaternion.Euler(0f, 0f, p.bFArmZ);
            bHandTr.localRotation = Quaternion.Euler(0f, 0f, p.bHandZ);

            fUArmTr.localRotation = Quaternion.Euler(0f, 0f, p.fUArmZ - p.torsoZ);
            fFArmTr.localRotation = Quaternion.Euler(0f, 0f, p.fFArmZ);
            fHandTr.localRotation = Quaternion.Euler(0f, 0f, p.fHandZ);

            float solvedPelvisY;
            switch (p.floorMode)
            {
                case V3FloorContactMode.PinFeetToFloor:
                {
                    float fDrop = ComputeLegVerticalDrop(p.fThighZ, p.fShinZ);
                    float bDrop = ComputeLegVerticalDrop(p.bThighZ, p.bShinZ);
                    solvedPelvisY = Mathf.Max(fDrop, bDrop) - V3RigMetrics.HipJointOffsetY;
                    break;
                }
                case V3FloorContactMode.VelocityRunFeet:
                {
                    float fDrop = ComputeLegVerticalDrop(p.fThighZ, p.fShinZ);
                    float bDrop = ComputeLegVerticalDrop(p.bThighZ, p.bShinZ);
                    solvedPelvisY = Mathf.Max(fDrop, bDrop) - V3RigMetrics.HipJointOffsetY + Mathf.Clamp(p.hipY, 0f, 0.11f);
                    break;
                }
                case V3FloorContactMode.FloorSkimSlide:
                {
                    // Exact Rotated Lowest-Body-Point Solver for Pancake Dive & Low Palm Push-Up:
                    // Uses true rotated knee, rotated ankle (without vertical standing ShoeSoleDrop!), lower chest,
                    // and outstretched/planted palm so every slide phase skims directly on FloorY with ZERO hovering!
                    float fThRad = p.fThighZ * Mathf.Deg2Rad;
                    float fShRad = (p.fThighZ + p.fShinZ) * Mathf.Deg2Rad;
                    float fKneeRelY = V3RigMetrics.HipJointOffsetY - V3RigMetrics.ThighLen * Mathf.Cos(fThRad) - 0.16f;
                    float fAnkleRelY = V3RigMetrics.HipJointOffsetY
                                     - V3RigMetrics.ThighLen * Mathf.Cos(fThRad)
                                     - V3RigMetrics.ShinLen * Mathf.Cos(fShRad)
                                     - 0.16f;
                    float tRad = p.torsoZ * Mathf.Deg2Rad;
                    float chestRelY = V3RigMetrics.TorsoOffsetFromPelvisY + 0.65f * V3RigMetrics.TorsoShoulderY * Mathf.Cos(tRad) - 0.32f;
                    float shRelY = V3RigMetrics.TorsoOffsetFromPelvisY + V3RigMetrics.TorsoShoulderY * Mathf.Cos(tRad);
                    float uaRad = p.fUArmZ * Mathf.Deg2Rad;
                    float faRad = (p.fUArmZ + p.fFArmZ) * Mathf.Deg2Rad;
                    float palmRelY = shRelY
                                   - V3RigMetrics.UArmLen * Mathf.Cos(uaRad)
                                   - V3RigMetrics.FArmLen * Mathf.Cos(faRad)
                                   - V3RigMetrics.HandTipLen * Mathf.Cos(faRad)
                                   - 0.08f;

                    float minBodyRelY = Mathf.Min(Mathf.Min(fKneeRelY, fAnkleRelY), Mathf.Min(chestRelY, palmRelY));
                    solvedPelvisY = -minBodyRelY + 0.05f;
                    break;
                }
                default: // FreeAirborne (rigRoot.position.y already rides authoritative C++ airborne AABB minY!)
                {
                    solvedPelvisY = V3RigMetrics.StandingHipY * 0.94f + p.hipY;
                    break;
                }
            }

            pelvisTr.localPosition = new Vector3(p.hipX, solvedPelvisY, 0f);

            // Keep chest jersey number always reading left-to-right ("1_", "99") with subtle 3/4 chest perspective compression!
            if (jerseyNumPivotTr != null)
            {
                jerseyNumPivotTr.localScale = new Vector3((facingSign < 0f ? -1f : 1f) * 0.88f, 0.94f, 1f);
            }

            // Swap anime expression sprite
            if (headSr != null && activeSprites != null)
            {
                Sprite targetHead = p.expression == V3Expression.Fierce ? activeSprites.headFierce
                                  : (p.expression == V3Expression.Focused ? activeSprites.headFocused : activeSprites.headNeutral);
                if (targetHead != null && headSr.sprite != targetHead)
                {
                    headSr.sprite = targetHead;
                }
            }

            // Swap hand sprites (Open / Fist / Clasped Bump Platform)
            if (fHandSr != null)
            {
                Sprite sp = ResolveHandSprite(p.frontHand);
                if (sp != null && fHandSr.sprite != sp) fHandSr.sprite = sp;
            }
            if (bHandSr != null)
            {
                if (p.backHand == V3HandMode.BumpPlatform)
                {
                    // shared_hand_bump already depicts BOTH hands clasped together; hide back hand duplicate!
                    bHandSr.enabled = false;
                }
                else
                {
                    bHandSr.enabled = true;
                    Sprite sp = ResolveHandSprite(p.backHand);
                    if (sp != null && bHandSr.sprite != sp) bHandSr.sprite = sp;
                }
            }
        }

        private static Sprite ResolveHandSprite(V3HandMode mode)
        {
            if (mode == V3HandMode.Fist) return sHandFist;
            if (mode == V3HandMode.BumpPlatform) return sHandBump;
            return sHandOpen;
        }

        private static float ComputeLegVerticalDrop(float thighDeg, float shinRelDeg)
        {
            float r1 = thighDeg * Mathf.Deg2Rad;
            float r2 = (thighDeg + shinRelDeg) * Mathf.Deg2Rad;
            return V3RigMetrics.ThighLen * Mathf.Cos(r1)
                 + V3RigMetrics.ShinLen * Mathf.Cos(r2)
                 + V3RigMetrics.ShoeSoleDrop;
        }

        private float ComputeBallLookPitchDeg(Vector3 anchorWorld)
        {
            if (boundTable == null || !boundTable.IsInitialized) return 0f;
            if (!boundTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out SimulationEntityRecord ballRec)) return 0f;
            Vector3 ballWorld = SimulationEntityReader.AnchorWorld(ballRec);
            float dx = (ballWorld.x - anchorWorld.x) * facingSign;
            float dy = ballWorld.y - (anchorWorld.y + baseCourtHeightWorld * 0.82f);
            if (dx < -0.5f) return 4f;
            return Mathf.Clamp(Mathf.Atan2(dy, Mathf.Max(0.8f, dx)) * Mathf.Rad2Deg * 0.45f, -10f, 24f);
        }

        private bool IsDeadBallReactionActive(out bool won)
        {
            won = false;
            if (boundTable == null || !boundTable.IsInitialized) return false;
            SimulationMatchRecord mr = boundTable.MatchRecord;
            if (mr.finished)
            {
                won = (isOpponent && mr.matchWinner == 1) || (!isOpponent && mr.matchWinner == 0);
                return true;
            }
            if (scoreReactionTimerSec > 0f)
            {
                won = scoreReactionWon;
                return true;
            }
            return false;
        }

        private void UpdateSpikeActionVfx(float t01, int tier, bool isAerial, out bool showSlash, out bool showBurst)
        {
            showSlash = false;
            showBurst = false;
            if (slashSr == null || sVfxSlash == null) return;

            // Gate spike slash strictly to the forward overhead whip window (0.36..0.76, AFTER crossing 12 o'clock!)
            // and anchor high in the upper-front strike zone (y = 4.10u) so it sweeps overhead -> forward -> down!
            float yOff = isAerial ? 4.10f : 3.72f;
            if (t01 >= 0.36f && t01 <= 0.76f)
            {
                showSlash = true;
                float u = (t01 - 0.36f) / 0.40f;
                Color sigCol = activeProfile.signatureVfxColor.a > 0.1f ? activeProfile.signatureVfxColor : SlashGold;
                Color col = tier == 3 ? Color.Lerp(sigCol, SlashGold, 0.28f)
                          : (tier == 1 ? SlashCyan : Color.Lerp(SlashGold, sigCol, 0.55f));
                col.a = Mathf.Sin(u * Mathf.PI) * (tier == 3 ? 0.95f : 0.84f);
                slashSr.enabled = true;
                slashSr.color = col;
                float sc = tier == 3 ? 1.50f : (tier == 1 ? 1.05f : 1.28f);
                slashTr.localPosition = new Vector3(1.04f, yOff, 0f);
                slashTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(38f, -10f, u));
                slashTr.localScale = new Vector3(-sc, sc, 1f);
            }

            if (burstSr != null && sVfxBurst != null && tier >= 2 && t01 >= 0.35f && t01 <= 0.56f)
            {
                showBurst = true;
                float u = (t01 - 0.35f) / 0.21f;
                Color col = tier == 3 ? Color.Lerp(Color.white, SlashGold, 0.45f) : Color.white;
                col.a = Mathf.Sin(u * Mathf.PI) * 0.92f;
                burstSr.enabled = true;
                burstSr.color = col;
                float sc = (tier == 3 ? 1.35f : 0.92f) * Mathf.Lerp(0.60f, 1.25f, u);
                burstTr.localPosition = new Vector3(1.18f, yOff + 0.12f, 0f);
                burstTr.localRotation = Quaternion.Euler(0f, 0f, u * 38f);
                burstTr.localScale = new Vector3(sc, sc, 1f);
            }
        }

        private void UpdateServeActionVfx(float t01, out bool showSlash)
        {
            showSlash = false;
            if (slashSr == null || sVfxSlash == null) return;
            if (t01 >= 0.32f && t01 <= 0.72f)
            {
                showSlash = true;
                float u = (t01 - 0.32f) / 0.40f;
                Color col = SlashCyan;
                col.a = Mathf.Sin(u * Mathf.PI) * 0.80f;
                slashSr.enabled = true;
                slashSr.color = col;
                slashTr.localPosition = new Vector3(0.88f, 3.40f, 0f);
                slashTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(20f, -24f, u));
                slashTr.localScale = new Vector3(-1.18f, 1.18f, 1f);
            }
        }

        private void SpawnDust(float worldX, float dirSign, float scale)
        {
            if (dustSr == null || sVfxDust == null) return;
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            dustWorldOrigin = new Vector3(worldX, floorY + 0.02f, 0f);
            dustDirectionSign = dirSign >= 0f ? 1f : -1f;
            dustDurationSec = 0.28f;
            dustTimerSec = dustDurationSec;
            dustTr.localScale = new Vector3(scale * dustDirectionSign, scale, 1f);
        }

        private void TriggerBoomJumpRing(float worldX)
        {
            if (jumpRingSr == null || sVfxJumpRing == null) return;
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            jumpRingWorldOrigin = new Vector3(worldX, floorY + 0.02f, 0f);
            jumpRingTimerSec = JumpRingDurationSec;
        }

        private void UpdateFloorOverlaysAndVfx(Vector3 anchorWorld, float rawDt, bool paused)
        {
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
            float altitude = Mathf.Max(0f, anchorWorld.y - floorY);
            float altT = Mathf.Clamp01(altitude / 3.2f);
            bool sliding = activeOneShot == OneShotAction.FloorSkimmingSlide;

            if (shadowTr != null && shadowSr != null)
            {
                shadowTr.position = new Vector3(anchorWorld.x, floorY + 0.01f, anchorWorld.z);
                float baseW = sliding ? 2.15f : 1.32f;
                float sw = Mathf.Lerp(baseW, 0.68f, altT);
                float sh = Mathf.Lerp(0.34f, 0.18f, altT);
                shadowTr.localScale = new Vector3(sw, sh, 1f);
                shadowSr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.50f, 0.16f, altT));
            }

            if (haloTr != null && haloSr != null)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.6f) * 0.04f;
                haloTr.position = new Vector3(anchorWorld.x, floorY + 0.015f, anchorWorld.z);
                float hw = (isOpponent ? 1.18f : 1.34f) * pulse * Mathf.Lerp(1f, 0.76f, altT);
                haloTr.localScale = new Vector3(hw, hw * 0.30f, 1f);
                Color baseC = isOpponent ? OpponentHaloColor : PlayerHaloColor;
                baseC.a *= Mathf.Lerp(1f, 0.52f, altT);
                haloSr.color = baseC;
            }

            if (dustTr != null && dustSr != null)
            {
                if (dustTimerSec > 0f)
                {
                    if (!paused) dustTimerSec = Mathf.Max(0f, dustTimerSec - rawDt);
                    float u = 1f - (dustTimerSec / Mathf.Max(0.01f, dustDurationSec));
                    dustTr.position = dustWorldOrigin + new Vector3(dustDirectionSign * u * 0.18f, u * 0.08f, 0f);
                    float sc = Mathf.Lerp(0.55f, 1.10f, u);
                    dustTr.localScale = new Vector3(sc * dustDirectionSign, sc * 0.88f, 1f);
                    dustSr.color = new Color(1f, 1f, 1f, (1f - u) * 0.82f);
                    dustSr.enabled = dustTimerSec > 0f;
                }
                else if (dustSr.enabled)
                {
                    dustSr.enabled = false;
                }
            }

            if (jumpRingTr != null && jumpRingSr != null)
            {
                if (jumpRingTimerSec > 0f)
                {
                    if (!paused) jumpRingTimerSec = Mathf.Max(0f, jumpRingTimerSec - rawDt);
                    float u = 1f - (jumpRingTimerSec / JumpRingDurationSec);
                    float ease = 1f - (1f - u) * (1f - u);
                    jumpRingTr.position = jumpRingWorldOrigin;
                    float sc = Mathf.Lerp(0.45f, 1.45f, ease);
                    jumpRingTr.localScale = new Vector3(sc, sc * 0.68f, 1f);
                    jumpRingSr.color = new Color(1f, 1f, 1f, (1f - u * u) * 0.88f);
                    jumpRingSr.enabled = jumpRingTimerSec > 0f;
                }
                else if (jumpRingSr.enabled)
                {
                    jumpRingSr.enabled = false;
                }
            }
        }
    }
}
