using System;
using System.Collections.Generic;
using Assets.Table;
using Native;
using Presentation.Character;
using Presentation.Feedback;
using Simulation;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Presentation.V3
{
    /// <summary>
    /// V3.5 Reference-Grounded Illustrated 2D Anime Skeletal Rig & Direct Simulation-Driven Volleyball Animator.
    ///
    /// - 2-Segment Articulated Spine (Pelvis -> Torso -> UpperThorax -> Head & Dynamic Clavicle Sockets)
    /// - Closed-Form 2-Bone Analytical Arm IK (Pre-Serve Ball Cradle while standing/walking, Contact-Tick Ball Touch,
    ///   and Grounded 3-Point Slide Palm Push-Up)
    /// - Closed-Form 2-Bone Analytical Stance-Leg IK + Exact Rotated Heel-and-Toe Court Floor Guard
    /// - Novacheck Spring-Mass Running Gait (true midstance knee absorption dip vs. split push-off float)
    /// - Live-Rally Net-Facing Defensive Backpedal/Shuffle (eliminates 180-deg blind back-turns)
    /// - Contact-First 3-Tier Spike Biomechanics + Authoritative Miss/Whiff Guard (zero empty-air hit bursts)
    /// - 5-State Facial Expressions (Neutral, Focused, Fierce, Joy, Defeat) + 3-Ghost Boom Jump Afterimages
    /// - Transition-Only Inertial Crossfade (0.075s) preserving 100% authored cyclic motion amplitude
    /// - Zero per-frame GC allocations; zero mutation of authoritative C++ Simulation Core or ABI.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class V3AthleteAnimator : MonoBehaviour
    {
        private static readonly List<V3AthleteAnimator> ActiveAnimators = new List<V3AthleteAnimator>(4);

        public static bool HasActiveWorldIndicators => ActiveAnimators.Count > 0;
        public static IReadOnlyList<V3AthleteAnimator> ActiveInstances => ActiveAnimators;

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
        private static Sprite sExprJoyOverlay;
        private static Sprite sExprDefeatOverlay;
        private static Sprite sExprFierceOverlay;
        private static bool sAssetsLoaded;
        private static bool sShowDevHitboxes;

        private const float UpperThoraxPivotY = 0.58f;
        private const int BoomGhostCount = 3;
        private static readonly Vector3 LocalShoeHeelPoint = new Vector3(-0.14f, -0.345f, 0f);
        private static readonly Vector3 LocalShoeToePoint = new Vector3(0.42f, -0.345f, 0f);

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

            EnsureProceduralFloorAndExpressionSprites();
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

        private static void EnsureProceduralFloorAndExpressionSprites()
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

            // Original procedural anime facial expression decals (100% original code-generated provenance!)
            if (sExprJoyOverlay == null)
            {
                const int sz = 64;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    name = "V3ExprJoyTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float nx = (x + 0.5f) / sz;
                        float ny = (y + 0.5f) / sz;
                        // Warm celebratory cheek glow + crisp upward anime grin arc
                        float blush = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.54f, 0.46f)) / 0.18f);
                        float smileCurveY = 0.28f + (nx - 0.62f) * (nx - 0.62f) * 2.2f;
                        float inSmileX = (nx >= 0.48f && nx <= 0.76f) ? 1f : 0f;
                        float smileArc = inSmileX * Mathf.Clamp01(1f - Mathf.Abs(ny - smileCurveY) / 0.038f);
                        if (smileArc > 0.05f)
                        {
                            px[y * sz + x] = new Color32(255, 248, 240, (byte)Mathf.RoundToInt(smileArc * 235f));
                        }
                        else if (blush > 0.02f)
                        {
                            px[y * sz + x] = new Color32(255, 118, 116, (byte)Mathf.RoundToInt(blush * blush * 115f));
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                sExprJoyOverlay = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.35f, 0.15f), 110f);
                sExprJoyOverlay.hideFlags = HideFlags.HideAndDontSave;
            }

            if (sExprDefeatOverlay == null)
            {
                const int sz = 64;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    name = "V3ExprDefeatTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float nx = (x + 0.5f) / sz;
                        float ny = (y + 0.5f) / sz;
                        // Anime brow gloom shadow + crisp temple sweat drop
                        float gloom = (ny > 0.52f && ny < 0.84f && nx > 0.25f && nx < 0.82f)
                            ? Mathf.Clamp01((ny - 0.52f) / 0.24f) * 0.46f
                            : 0f;
                        float dropDx = (nx - 0.34f) / 0.055f;
                        float dropDy = (ny - 0.56f) / 0.11f;
                        float sweat = Mathf.Clamp01(1f - Mathf.Sqrt(dropDx * dropDx + dropDy * dropDy));
                        if (sweat > 0.15f)
                        {
                            px[y * sz + x] = new Color32(176, 232, 255, (byte)Mathf.RoundToInt(sweat * 225f));
                        }
                        else if (gloom > 0.01f)
                        {
                            px[y * sz + x] = new Color32(22, 30, 58, (byte)Mathf.RoundToInt(gloom * 255f));
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                sExprDefeatOverlay = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.35f, 0.15f), 110f);
                sExprDefeatOverlay.hideFlags = HideFlags.HideAndDontSave;
            }

            if (sExprFierceOverlay == null)
            {
                const int sz = 64;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    name = "V3ExprFierceTex",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float nx = (x + 0.5f) / sz;
                        float ny = (y + 0.5f) / sz;
                        // Subtle sharp diagonal brow intensity line for non-bespoke roster archetypes
                        float browLineY = 0.64f - (nx - 0.50f) * 0.35f;
                        float inBrow = (nx >= 0.48f && nx <= 0.74f) ? 1f : 0f;
                        float brow = inBrow * Mathf.Clamp01(1f - Mathf.Abs(ny - browLineY) / 0.028f);
                        if (brow > 0.08f)
                        {
                            px[y * sz + x] = new Color32(28, 22, 30, (byte)Mathf.RoundToInt(brow * 190f));
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                sExprFierceOverlay = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.35f, 0.15f), 110f);
                sExprFierceOverlay.hideFlags = HideFlags.HideAndDontSave;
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

        // Skeletal hierarchy transforms (all reflection-audited names preserved 100%)
        private Transform rigRoot;
        private Transform shadowTr;
        private SpriteRenderer shadowSr;
        private Transform haloTr;
        private SpriteRenderer haloSr;

        private Transform facingPivot;
        private Transform pelvisTr;
        private Transform torsoTr;
        private Transform upperTorsoTr;
        private Transform jerseyNumPivotTr;
        private SpriteRenderer digitTensSr, digitOnesSr, captainBarSr;
        private string jerseyNumberStr = "99";
        private bool hasCaptainUnderline;
        private Color jerseyNumberColor = Color.white;
        private Transform headTr;
        private SpriteRenderer faceExprOverlaySr;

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

        // Action VFX & 3-Ghost Boom Jump Afterimage nodes
        private Transform slashTr, burstTr, dustTr, jumpRingTr;
        private SpriteRenderer slashSr, burstSr, dustSr, jumpRingSr;
        private readonly Transform[] boomGhostTransforms = new Transform[BoomGhostCount];
        private readonly SpriteRenderer[] boomGhostRenderers = new SpriteRenderer[BoomGhostCount];
        private readonly Vector3[] boomGhostWorldPositions = new Vector3[BoomGhostCount];
        private readonly float[] boomGhostTimers = new float[BoomGhostCount];
        private float boomGhostSpawnAccumulator;
        private int boomGhostCursor;
        private bool isBoomJumpAscentActive;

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
        private bool activeStrikeDidContactBall;
        private int activeStrikeTicksSinceStart;

        private SimAnimId prevSimAnim = SimAnimId.None;
        private int prevActionStatus;
        private float prevCooldownRemainMs;
        private bool prevPreparingAttackServe;
        private bool prevBallInReset;
        private Vector4 prevBallTrajSignature;
        private int prevBallLastAct = -999;
        private ulong lastSnapshotTick = ulong.MaxValue;
        private int sameSideTouchCount;
        private bool prevBallOnOpponentSide;
        private float splitStepReactionTimerSec;

        private float authoritativeFacingSign = 1f;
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
        private float prevSmoothedSpeedAbs;
        private float smoothedAccelBoost;
        private float smoothedVelY;
        private float peakRecentSpeed;
        private float runCyclePhase;
        private float idleClockSec;

        // World-space Stance-Foot Pinning state (MOT-T04)
        private bool fStancePinned;
        private float fStanceWorldX;
        private bool bStancePinned;
        private float bStanceWorldX;

        // Transition-only inertial crossfade state (0.075s — preserves 100% cyclic amplitude!)
        private string prevMotionStateKey = string.Empty;
        private V3SkeletalPose transitionFromPose;
        private float transitionTimerSec;
        private const float TransitionCrossfadeDurationSec = 0.075f;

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
        public int StructuralBoneCount => 15; // Pelvis, LowerTorso, UpperThorax, Head, B/F Thigh, B/F Shin, B/F Shoe, B/F UArm, B/F FArm, B/F Hand (excl. overlays)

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
            authoritativeFacingSign = facingSign;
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
            heightScale = Mathf.Clamp(profile.heightScale > 0.1f ? profile.heightScale : 1.0f, 0.91f, 1.10f);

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
            activeStrikeDidContactBall = false;
            activeStrikeTicksSinceStart = 0;
            prevSimAnim = SimAnimId.None;
            prevActionStatus = 0;
            prevCooldownRemainMs = 0f;
            prevPreparingAttackServe = false;
            prevBallInReset = false;
            prevBallLastAct = -999;
            OneShotTriggerCount = 0;
            lastSnapshotTick = ulong.MaxValue;
            sameSideTouchCount = 0;
            prevBallOnOpponentSide = !isOpponent;
            splitStepReactionTimerSec = 0f;
            isGroundedNow = true;
            wasGrounded = true;
            activeJumpIsNetBlock = false;
            hasSpikedThisJump = false;
            isBoomJumpAscentActive = false;
            airAscentElapsedSec = 0f;
            airFallElapsedSec = 0f;
            landingTimerSec = 0f;
            runBrakeTimerSec = 0f;
            scoreReactionTimerSec = 0f;
            dustTimerSec = 0f;
            jumpRingTimerSec = 0f;
            hasPrevAnchorX = false;
            smoothedVelX = 0f;
            prevSmoothedSpeedAbs = 0f;
            smoothedAccelBoost = 0f;
            smoothedVelY = 0f;
            peakRecentSpeed = 0f;
            fStancePinned = false;
            bStancePinned = false;
            transitionTimerSec = 0f;
            prevMotionStateKey = string.Empty;
            poseInitialized = false;
            ActiveActionName = "IdleReady";

            if (slashSr != null) slashSr.enabled = false;
            if (burstSr != null) burstSr.enabled = false;
            if (dustSr != null) dustSr.enabled = false;
            if (jumpRingSr != null) jumpRingSr.enabled = false;
            for (int i = 0; i < BoomGhostCount; i++)
            {
                boomGhostTimers[i] = 0f;
                if (boomGhostRenderers[i] != null) boomGhostRenderers[i].enabled = false;
            }
        }

        private void SuppressLegacyPresentationSystems()
        {
            Transform oldV2Root = transform.Find("VolleyAceAnimeSkeletonRig");
            if (oldV2Root != null)
            {
                oldV2Root.gameObject.SetActive(false);
            }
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
                existing.name = "_V3IllustratedAnimeRig_Disposing";
                existing.gameObject.SetActive(false);
                Destroy(existing.gameObject);
            }

            int sortLayerId = legacyRootSr != null ? legacyRootSr.sortingLayerID : 0;
            int baseSort = isOpponent ? 900 : 960;
            bool customTint = !activeProfile.isBespokeHero;

            // Subtle skin-tone modulation relative to baseline warm skin (248, 212, 184) so roster skin diversity reads on court!
            Color skinMod = Color.white;
            if (customTint && activeProfile.skinColor.a > 0.1f)
            {
                skinMod = new Color(
                    Mathf.Clamp(activeProfile.skinColor.r / 0.972f, 0.88f, 1.04f),
                    Mathf.Clamp(activeProfile.skinColor.g / 0.831f, 0.86f, 1.05f),
                    Mathf.Clamp(activeProfile.skinColor.b / 0.721f, 0.84f, 1.06f),
                    1f);
            }
            Color backSkinMod = MultiplyTint(skinMod, BackLimbShade);

            rigRoot = CreateNode(V3RigMetrics.RigRootObjectName, transform, Vector3.zero);

            shadowTr = CreateNode("CourtShadow", rigRoot, Vector3.zero);
            shadowSr = AddRenderer(shadowTr, sSoftShadowSprite, sortLayerId, -92, new Color(1f, 1f, 1f, 0.48f));

            haloTr = CreateNode("UnderfootTeamHalo", rigRoot, Vector3.zero);
            haloSr = AddRenderer(haloTr, sUnderfootHaloSprite, sortLayerId, -88, isOpponent ? OpponentHaloColor : PlayerHaloColor);

            // 3 Pooled Boom Jump Afterimage Ghosts (JMP >= 170 signature feedback)
            for (int g = 0; g < BoomGhostCount; g++)
            {
                boomGhostTransforms[g] = CreateNode("V3BoomJumpGhost_" + g, rigRoot, Vector3.zero);
                boomGhostRenderers[g] = AddRenderer(boomGhostTransforms[g], activeSprites.torso, sortLayerId, baseSort - 32 - g, Color.clear);
                boomGhostRenderers[g].enabled = false;
                boomGhostTimers[g] = 0f;
            }

            facingPivot = CreateNode("FacingPivot", rigRoot, Vector3.zero);

            pelvisTr = CreateNode("Pelvis", facingPivot, new Vector3(0f, V3RigMetrics.StandingHipY, 0f));
            Color pelvisCol = customTint ? activeProfile.shortsPrimary : Color.white;
            pelvisSr = AddRenderer(pelvisTr, sPelvis, sortLayerId, baseSort + V3RigMetrics.SortPelvis, pelvisCol);

            // Back Leg
            bThighTr = CreateNode("BackThigh", pelvisTr, new Vector3(V3RigMetrics.BackHipOffsetX, V3RigMetrics.HipJointOffsetY, 0f));
            bThighSr = AddRenderer(bThighTr, sThigh, sortLayerId, baseSort + V3RigMetrics.SortBackThigh, backSkinMod);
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
            bShinSr = AddRenderer(bShinTr, activeSprites.shin, sortLayerId, baseSort + V3RigMetrics.SortBackShin, customTint ? backSkinMod : BackLimbShade);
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

            // Front Leg
            fThighTr = CreateNode("FrontThigh", pelvisTr, new Vector3(V3RigMetrics.FrontHipOffsetX, V3RigMetrics.HipJointOffsetY, 0f));
            fThighSr = AddRenderer(fThighTr, sThigh, sortLayerId, baseSort + V3RigMetrics.SortFrontThigh, skinMod);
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
            fShinSr = AddRenderer(fShinTr, activeSprites.shin, sortLayerId, baseSort + V3RigMetrics.SortFrontShin, customTint ? skinMod : Color.white);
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

            // 2-Segment Articulated Spine: LowerTorso -> UpperThorax (structural ribcage/clavicle/neck joint!)
            torsoTr = CreateNode("Torso", pelvisTr, new Vector3(0f, V3RigMetrics.TorsoOffsetFromPelvisY, 0f));
            torsoSr = AddRenderer(torsoTr, activeSprites.torso, sortLayerId, baseSort + V3RigMetrics.SortTorso, customTint ? activeProfile.jerseyPrimary : Color.white);
            if (customTint && sTorsoAccent != null)
            {
                Transform tAccTr = CreateNode("TorsoAccent", torsoTr, Vector3.zero);
                torsoAccentSr = AddRenderer(tAccTr, sTorsoAccent, sortLayerId, baseSort + V3RigMetrics.SortTorso + 1, activeProfile.jerseyAccent);
            }

            upperTorsoTr = CreateNode("UpperThorax", torsoTr, new Vector3(0f, UpperThoraxPivotY, 0f));

            jerseyNumPivotTr = CreateNode("JerseyNumber", upperTorsoTr, new Vector3(0.185f, 0.72f - UpperThoraxPivotY, 0f));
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

            // Back Arm attached to UpperThorax with dynamic clavicle socket elevation
            Sprite activeFarm = activeSprites.forearm != null ? activeSprites.forearm : sFArm;
            bUArmTr = CreateNode("BackUpperArm", upperTorsoTr, new Vector3(V3RigMetrics.BackShoulderOffsetX, V3RigMetrics.BackShoulderY - UpperThoraxPivotY, 0f));
            bUArmSr = AddRenderer(bUArmTr, sUArm, sortLayerId, baseSort + V3RigMetrics.SortBackUArm, backSkinMod);

            bFArmTr = CreateNode("BackForearm", bUArmTr, new Vector3(0f, -V3RigMetrics.UArmLen, 0f));
            bFArmSr = AddRenderer(bFArmTr, activeFarm, sortLayerId, baseSort + V3RigMetrics.SortBackFArm, backSkinMod);
            if (activeProfile.hasWristband && sWristbandOverlay != null)
            {
                Transform bWbTr = CreateNode("BackWristband", bFArmTr, Vector3.zero);
                bWristbandSr = AddRenderer(bWbTr, sWristbandOverlay, sortLayerId, baseSort + V3RigMetrics.SortBackFArm + 1, MultiplyTint(activeProfile.jerseyAccent, BackLimbShade));
            }

            bHandTr = CreateNode("BackHand", bFArmTr, new Vector3(0f, -V3RigMetrics.FArmLen, 0f));
            bHandSr = AddRenderer(bHandTr, sHandOpen, sortLayerId, baseSort + V3RigMetrics.SortBackHand, backSkinMod);

            // Head + 5-State Facial Expression Decal Overlay
            headTr = CreateNode("Head", upperTorsoTr, new Vector3(V3RigMetrics.TorsoNeckOffsetX, V3RigMetrics.TorsoNeckOffsetY - UpperThoraxPivotY, 0f));
            headSr = AddRenderer(headTr, activeSprites.headNeutral, sortLayerId, baseSort + V3RigMetrics.SortHead, customTint ? skinMod : Color.white);
            Transform exprTr = CreateNode("FaceExpressionOverlay", headTr, new Vector3(-0.02f, 0.34f, 0f));
            exprTr.localScale = new Vector3(0.62f, 0.62f, 1f);
            faceExprOverlaySr = AddRenderer(exprTr, sExprJoyOverlay, sortLayerId, baseSort + V3RigMetrics.SortFaceExprOverlay, Color.white);
            faceExprOverlaySr.enabled = false;

            // Front Arm attached to UpperThorax with dynamic clavicle socket elevation
            fUArmTr = CreateNode("FrontUpperArm", upperTorsoTr, new Vector3(V3RigMetrics.FrontShoulderOffsetX, V3RigMetrics.TorsoShoulderY - UpperThoraxPivotY, 0f));
            fUArmSr = AddRenderer(fUArmTr, sUArm, sortLayerId, baseSort + V3RigMetrics.SortFrontUArm, skinMod);

            fFArmTr = CreateNode("FrontForearm", fUArmTr, new Vector3(0f, -V3RigMetrics.UArmLen, 0f));
            fFArmSr = AddRenderer(fFArmTr, activeFarm, sortLayerId, baseSort + V3RigMetrics.SortFrontFArm, skinMod);
            if (activeProfile.hasWristband && sWristbandOverlay != null)
            {
                Transform fWbTr = CreateNode("FrontWristband", fFArmTr, Vector3.zero);
                fWristbandSr = AddRenderer(fWbTr, sWristbandOverlay, sortLayerId, baseSort + V3RigMetrics.SortFrontFArm + 1, activeProfile.jerseyAccent);
            }

            fHandTr = CreateNode("FrontHand", fFArmTr, new Vector3(0f, -V3RigMetrics.FArmLen, 0f));
            fHandSr = AddRenderer(fHandTr, sHandOpen, sortLayerId, baseSort + V3RigMetrics.SortFrontHand, skinMod);

            // Action VFX Nodes (burstSr is kept disabled so BallFeedbackPresenter owns the single authoritative ball-contact burst!)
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
            Vector4 curBallTraj = hasBall
                ? new Vector4(ballRec.ballSpeed, ballRec.trajA, ballRec.trajB, ballRec.trajC)
                : Vector4.zero;
            bool ballTrajChangedThisTick = hasBall && Vector4.SqrMagnitude(curBallTraj - prevBallTrajSignature) > 1e-5f;
            bool ballLastActChangedThisTick = hasBall && ballRec.lastAct != prevBallLastAct;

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
                        // Trigger subtle split-step anticipation dip when ball crosses onto this defender's court!
                        bool headingToUs = (isOpponent && nowOnOppSide) || (!isOpponent && !nowOnOppSide);
                        if (headingToUs) splitStepReactionTimerSec = 0.22f;
                    }
                    else if (ballTrajChangedThisTick)
                    {
                        float charCenterX = rec.posX + rec.sizeX * 0.5f;
                        float ballCenterX = ballRec.posX + ballRec.sizeX * 0.5f;
                        if (Mathf.Abs(ballCenterX - charCenterX) > 220f)
                        {
                            // Opponent just struck the ball -> defender executes split-step dip!
                            splitStepReactionTimerSec = 0.18f;
                        }
                    }
                }
            }

            if (activeOneShot != OneShotAction.None)
            {
                activeStrikeTicksSinceStart++;
                // Allow +1 tick trajectory confirmation window in case C++ commits ball velocity on the immediate next tick
                if (!activeStrikeDidContactBall && activeStrikeTicksSinceStart <= 1 && hasBall && ballRec.stateFrame == -1)
                {
                    if (DidBallContactNearCharacter(in rec, in ballRec, ballTrajChangedThisTick, ballLastActChangedThisTick))
                    {
                        activeStrikeDidContactBall = true;
                    }
                }
            }

            // 1. Tactical Volleyball Facing Direction (MOT-T06 & MOT-T07):
            // Keep facing the net/live ball during pre-serve ball-hold and live-rally defensive positioning,
            // only turning 180 deg away from the net if chasing a deep ball > 1.8m behind the athlete!
            if (rec.facingDirection != 0)
            {
                authoritativeFacingSign = rec.facingDirection < 0 ? -1f : 1f;
            }
            float netFacingSign = isOpponent ? -1f : 1f;
            float desiredVisualFacing = authoritativeFacingSign;
            if (hasBall)
            {
                float charCenterX = rec.posX + rec.sizeX * 0.5f;
                float ballCenterX = ballRec.posX + ballRec.sizeX * 0.5f;
                if (ballRec.stateFrame == 0 && Mathf.Abs(ballCenterX - charCenterX) <= 130f)
                {
                    desiredVisualFacing = netFacingSign;
                }
                else if (ballRec.stateFrame == -1)
                {
                    float ballBehindPx = (charCenterX - ballCenterX) * netFacingSign;
                    if (ballBehindPx <= 320f) // Keep facing the net/live ball across defensive retreats!
                    {
                        desiredVisualFacing = netFacingSign;
                    }
                }
            }
            if (Mathf.Abs(desiredVisualFacing - prevFacingSign) > 0.5f)
            {
                turnLeanBoost = 1.0f;
                prevFacingSign = desiredVisualFacing;
                if (isGroundedNow && Mathf.Abs(smoothedVelX) > 1.5f)
                {
                    BallFeedbackPresenter.Instance?.NotifyCharacterFootwearFoley(0, GetAuthoritativeFootWorld().x, 0.78f);
                }
            }
            facingSign = desiredVisualFacing;

            // 2. Authoritative Grounded vs. Airborne State
            bool nowGrounded = rec.isGrounded && (rec.animId != SimAnimId.Jumping && rec.animId != SimAnimId.Fall);
            if (wasGrounded && !nowGrounded)
            {
                hasSpikedThisJump = false;
                airAscentElapsedSec = 0f;
                airFallElapsedSec = 0f;
                fStancePinned = false;
                bStancePinned = false;
                float jumpStat = isOpponent ? SpikeMetaSession.OpponentStats.jump : SpikeMetaSession.PlayerStats.jump;
                if (jumpStat <= 0f) jumpStat = 170f;
                expectedJumpAscentSec = CharacterAnimationBinder.ComputeExpectedJumpAscentSeconds(jumpStat);
                isBoomJumpAscentActive = jumpStat >= 169.9f;
                boomGhostSpawnAccumulator = 0.045f;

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
                if (isBoomJumpAscentActive)
                {
                    TriggerBoomJumpRing(anchor.x);
                }
            }
            else if (!wasGrounded && nowGrounded)
            {
                activeJumpIsNetBlock = false;
                hasSpikedThisJump = false;
                isBoomJumpAscentActive = false;
                landingTimerSec = 0.24f;
                Vector3 anchor = GetAuthoritativeFootWorld();
                SpawnDust(anchor.x, facingSign, 1.25f);
                if (IsSpikeOneShot(activeOneShot) && activeSpikeIsAerial)
                {
                    activeOneShot = OneShotAction.None;
                }
            }
            wasGrounded = nowGrounded;
            isGroundedNow = nowGrounded;

            // 3. Detect One-Shot Volleyball Skill Acceptances + Exact Authoritative Contact vs. Whiff!
            SimAnimId anim = rec.animId;
            int actStatus = rec.actionStatus;
            float cdRemain = rec.cooldownRemainMs;
            float cdDur = rec.cooldownDurationMs;
            bool isPrepServe = rec.IsPreparingAttackServe || anim == SimAnimId.Toss;

            if (prevPreparingAttackServe && !isPrepServe && !ballInReset && nowGrounded && anim != SimAnimId.Move)
            {
                StartOneShot(OneShotAction.AttackServeTossRelease, 0.40f, false, false, true);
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
                bool didContact = hasBall && DidBallContactNearCharacter(in rec, in ballRec, ballTrajChangedThisTick, ballLastActChangedThisTick);

                if (anim == SimAnimId.Serve)
                {
                    StartOneShot(OneShotAction.OverhandServe, 0.46f, false, !nowGrounded, didContact);
                }
                else if (anim == SimAnimId.Slide)
                {
                    StartOneShot(OneShotAction.FloorSkimmingSlide, 0.72f, false, false, didContact);
                    SpawnDust(GetAuthoritativeFootWorld().x, -facingSign, 1.40f);
                }
                else if (actStatus == (int)SimActionState.Set || (anim == SimAnimId.Bump && actStatus == 6))
                {
                    if (didContact) sameSideTouchCount++;
                    StartOneShot(OneShotAction.OverheadFingerSet, 0.42f, false, !nowGrounded, didContact);
                }
                else if (anim == SimAnimId.Bump)
                {
                    if (didContact) sameSideTouchCount++;
                    float ballCenterY = hasBall ? (ballRec.posY + ballRec.sizeY * 0.5f) : 0f;
                    bool highOverheadReceive = hasBall && ballCenterY >= (rec.posY + rec.sizeY * 0.68f);
                    bool secondTouchSet = hasBall && sameSideTouchCount >= 2 && ballCenterY >= (rec.posY + rec.sizeY * 0.35f);
                    bool playOverheadSet = highOverheadReceive || secondTouchSet;
                    StartOneShot(
                        playOverheadSet ? OneShotAction.OverheadFingerSet : OneShotAction.ForearmBump,
                        playOverheadSet ? 0.42f : 0.40f,
                        false,
                        !nowGrounded,
                        didContact);
                }
                else if ((anim == SimAnimId.SpikeStrong || anim == SimAnimId.SpikeMedium ||
                          anim == SimAnimId.SpikeLight || anim == SimAnimId.Spike) && (!ballInReset || nowGrounded))
                {
                    OneShotAction spikeKind = anim == SimAnimId.SpikeStrong ? OneShotAction.SpikeStrong
                                            : (anim == SimAnimId.SpikeLight ? OneShotAction.SpikeLight : OneShotAction.SpikeMedium);
                    bool aerial = !nowGrounded || (rec.posY > CourtGeometry.FloorY + 10f);
                    float dur = didContact
                        ? (cdDur > 50f ? Mathf.Clamp(cdDur * 0.001f, 0.34f, 0.54f) : 0.40f)
                        : 0.32f;
                    activeJumpIsNetBlock = false;
                    if (aerial) hasSpikedThisJump = true;
                    StartOneShot(spikeKind, dur, aerial, aerial, didContact);
                }
            }

            prevSimAnim = anim;
            prevActionStatus = actStatus;
            prevCooldownRemainMs = cdRemain;
            prevPreparingAttackServe = isPrepServe;
            prevBallInReset = ballInReset;
            prevBallTrajSignature = curBallTraj;
            prevBallLastAct = hasBall ? ballRec.lastAct : -999;

            // Immediately evaluate skeleton on tick 0 of any confirmed ball-contact strike so inter-frame probes
            // and contact effects read exact 0-lag hand-to-ball contact before LateUpdate!
            if (activeOneShot != OneShotAction.None && activeStrikeTicksSinceStart == 0 && activeStrikeDidContactBall)
            {
                SimulateStep(0f);
            }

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
                    scoreReactionTimerSec = 1.35f;
                }
                else if (mr.rightScore > lastRightScore)
                {
                    scoreReactionWon = isOpponent;
                    scoreReactionTimerSec = 1.35f;
                }
                lastLeftScore = mr.leftScore;
                lastRightScore = mr.rightScore;
            }
        }

        private bool DidBallContactNearCharacter(
            in SimulationEntityRecord charRec,
            in SimulationEntityRecord ballRec,
            bool ballTrajChanged,
            bool ballLastActChanged)
        {
            if (boundTable != null && boundTable.SlowMoFramesRemaining > 0)
            {
                float dxSlow = Mathf.Abs((ballRec.posX + ballRec.sizeX * 0.5f) - (charRec.posX + charRec.sizeX * 0.5f));
                if (dxSlow <= 180f) return true;
            }
            float cx = charRec.posX + charRec.sizeX * 0.5f;
            float cy = charRec.posY + charRec.sizeY * 0.55f;
            float bx = ballRec.posX + ballRec.sizeX * 0.5f;
            float by = ballRec.posY + ballRec.sizeY * 0.5f;
            float distPx = Vector2.Distance(new Vector2(cx, cy), new Vector2(bx, by));
            if (distPx > 168f) return false; // > 2.10m away = definite whiff in empty air!
            return ballTrajChanged || ballLastActChanged || Mathf.Abs(ballRec.ballSpeed) > 0.1f;
        }

        private void StartOneShot(OneShotAction action, float durationSec, bool spikeIsAerial, bool isAirborne, bool didContact)
        {
            activeOneShot = action;
            oneShotElapsedSec = 0f;
            oneShotDurationSec = Mathf.Max(0.15f, durationSec);
            activeSpikeIsAerial = spikeIsAerial;
            activeActionIsAirborne = isAirborne;
            activeStrikeDidContactBall = didContact;
            activeStrikeTicksSinceStart = 0;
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
            float simDt = paused ? 0f : (rawDt * (slowMo ? 0.18f : 1.0f));

            Vector3 anchorWorld = GetAuthoritativeFootWorld();
            Vector3 parentScale = transform.lossyScale;
            float parentSignX = parentScale.x < 0f ? -1f : 1f;
            float parentSignY = parentScale.y < 0f ? -1f : 1f;
            float invPx = parentSignX / Mathf.Max(0.05f, Mathf.Abs(parentScale.x));
            float invPy = parentSignY / Mathf.Max(0.05f, Mathf.Abs(parentScale.y));
            rigRoot.localScale = new Vector3(invPx, invPy, 1f);
            rigRoot.position = anchorWorld;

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
                smoothedVelX = Mathf.Lerp(smoothedVelX, instVelX, 1f - Mathf.Exp(-22f * rawDt));
                smoothedVelY = Mathf.Lerp(smoothedVelY, instVelY, 1f - Mathf.Exp(-22f * rawDt));
                float absSpeed = Mathf.Abs(smoothedVelX);
                float posDv = Mathf.Max(0f, (absSpeed - prevSmoothedSpeedAbs) / Mathf.Max(0.008f, rawDt));
                prevSmoothedSpeedAbs = absSpeed;
                smoothedAccelBoost = Mathf.Lerp(smoothedAccelBoost, Mathf.Clamp(posDv * 0.045f, 0f, 1.35f), 1f - Mathf.Exp(-14f * rawDt));

                if (absSpeed > 1.9f)
                {
                    peakRecentSpeed = Mathf.Max(peakRecentSpeed, absSpeed);
                }
                else if (peakRecentSpeed > 2.0f && absSpeed < 0.75f && isGroundedNow)
                {
                    runBrakeTimerSec = 0.18f;
                    peakRecentSpeed = 0f;
                    SpawnDust(anchorWorld.x, facingSign, 0.90f);
                    BallFeedbackPresenter.Instance?.NotifyCharacterFootwearFoley(0, anchorWorld.x, 0.85f);
                }
                else
                {
                    peakRecentSpeed = Mathf.MoveTowards(peakRecentSpeed, 0f, rawDt * 3.5f);
                }

                idleClockSec += simDt;
                if (turnLeanBoost > 0f) turnLeanBoost = Mathf.Max(0f, turnLeanBoost - rawDt * 6.5f);
                if (landingTimerSec > 0f) landingTimerSec = Mathf.Max(0f, landingTimerSec - simDt);
                if (runBrakeTimerSec > 0f) runBrakeTimerSec = Mathf.Max(0f, runBrakeTimerSec - simDt);
                if (scoreReactionTimerSec > 0f) scoreReactionTimerSec = Mathf.Max(0f, scoreReactionTimerSec - simDt);
                if (splitStepReactionTimerSec > 0f) splitStepReactionTimerSec = Mathf.Max(0f, splitStepReactionTimerSec - simDt);

                if (activeOneShot != OneShotAction.None)
                {
                    oneShotElapsedSec += simDt;
                    if (oneShotElapsedSec >= oneShotDurationSec)
                    {
                        activeOneShot = OneShotAction.None;
                    }
                }
            }

            SimulationEntityRecord ballRec = default;
            bool hasBall = boundTable != null && boundTable.IsInitialized &&
                           boundTable.TryGetEntity(SimulationDataTable.ENTITY_BALL, out ballRec);
            Vector3 ballWorld = hasBall ? SimulationEntityReader.AnchorWorld(ballRec) : Vector3.zero;
            float ballRadiusM = hasBall ? Mathf.Max(0.14f, (ballRec.sizeY / CourtGeometry.PixelsPerMeter) * 0.5f) : 0.18f;
            bool isPreServeCradleContext = hasBall && ballRec.stateFrame == 0 && isGroundedNow &&
                                           activeOneShot == OneShotAction.None &&
                                           Mathf.Abs(ballWorld.x - anchorWorld.x) <= 1.25f;

            float ballLookPitch = ComputeBallLookPitchDeg(anchorWorld, hasBall, ballWorld);

            V3SkeletalPose targetPose;
            bool showSlash = false;
            float horizMomentumFactor = Mathf.Clamp((smoothedVelX * facingSign) / 5.5f, -1f, 1f);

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
                            targetPose = V3BiomechanicalPoseLibrary.EvaluateContactFirstAerialSpike(t01, tier, activeStrikeDidContactBall);
                            ActiveActionName = tier == 3 ? "AerialSpikeStrong" : (tier == 1 ? "AerialSpikeLight" : "AerialSpikeMedium");
                        }
                        else
                        {
                            targetPose = V3BiomechanicalPoseLibrary.EvaluateGroundedSpike(t01, tier);
                            ActiveActionName = tier == 3 ? "GroundedSpikeStrong" : (tier == 1 ? "GroundedSpikeLight" : "GroundedSpikeMedium");
                        }
                        UpdateSpikeActionVfx(t01, tier, activeSpikeIsAerial, out showSlash);
                        break;
                    }
                    case OneShotAction.OverhandServe:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateOverhandServe(t01);
                        ActiveActionName = "OverhandServe";
                        UpdateServeActionVfx(t01, out showSlash);
                        break;

                    case OneShotAction.AttackServeTossRelease:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateAttackServeTossRelease(t01);
                        ActiveActionName = "AttackServeTossRelease";
                        break;

                    case OneShotAction.OverheadFingerSet:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateOverheadFingerSet(t01, activeActionIsAirborne || !isGroundedNow);
                        ActiveActionName = "OverheadFingerSet";
                        break;

                    case OneShotAction.ForearmBump:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateForearmBump(t01, activeActionIsAirborne || !isGroundedNow);
                        ActiveActionName = "ForearmBump";
                        break;

                    case OneShotAction.FloorSkimmingSlide:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluateFloorSkimmingSlide(t01);
                        ActiveActionName = "FloorSkimmingSlide";
                        if (!paused && t01 > 0.14f && t01 < 0.56f && dustTimerSec <= 0.08f)
                        {
                            SpawnDust(anchorWorld.x - facingSign * 0.40f, -facingSign, 0.95f);
                        }
                        break;

                    default:
                        targetPose = V3BiomechanicalPoseLibrary.EvaluatePreServeIdle(idleClockSec, ballLookPitch);
                        ActiveActionName = "IdleReady";
                        break;
                }
            }
            else if (prevPreparingAttackServe && isGroundedNow)
            {
                targetPose = V3BiomechanicalPoseLibrary.EvaluateAttackServeTossPrep(idleClockSec);
                ActiveActionName = "AttackServeTossPrep";
            }
            else if (!isGroundedNow)
            {
                bool falling = prevSimAnim == SimAnimId.Fall || hasSpikedThisJump || smoothedVelY < -0.25f;
                if (falling) isBoomJumpAscentActive = false;

                if (activeJumpIsNetBlock && !hasSpikedThisJump)
                {
                    if (!paused) airAscentElapsedSec += simDt;
                    float blockSpan = Mathf.Max(0.45f, expectedJumpAscentSec * 1.55f);
                    float blockT = Mathf.Clamp01(airAscentElapsedSec / blockSpan);
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateDefensiveNetBlock(blockT);
                    ActiveActionName = "DefensiveNetBlock";
                }
                else if (falling)
                {
                    if (!paused) airFallElapsedSec += simDt;
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateFall(Mathf.Clamp01(airFallElapsedSec / 0.42f), horizMomentumFactor);
                    ActiveActionName = "AirborneFall";
                }
                else
                {
                    if (!paused) airAscentElapsedSec += simDt;
                    float jumpT = Mathf.Clamp01(airAscentElapsedSec / Mathf.Max(0.25f, expectedJumpAscentSec));
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateOffensiveJump(jumpT, horizMomentumFactor);
                    ActiveActionName = "OffensiveJump";
                }
            }
            else if (isPreServeCradleContext && Mathf.Abs(smoothedVelX) > 0.28f)
            {
                if (!paused)
                {
                    float walkSpeed = Mathf.Max(1.8f, Mathf.Abs(smoothedVelX));
                    runCyclePhase = Mathf.Repeat(runCyclePhase + (walkSpeed * simDt) / (1.55f * heightScale), 1f);
                }
                targetPose = V3BiomechanicalPoseLibrary.EvaluatePreServeWalkWithBall(runCyclePhase);
                ActiveActionName = "PreServeWalk";
            }
            else if (Mathf.Abs(smoothedVelX) > 0.35f)
            {
                float speedAbs = Mathf.Max(2.4f, Mathf.Abs(smoothedVelX));
                if (!paused)
                {
                    float stride = Mathf.Max(1.1f, runStrideWorldMeters * heightScale);
                    runCyclePhase = Mathf.Repeat(runCyclePhase + (speedAbs * simDt) / stride, 1f);
                }
                float forwardDot = smoothedVelX * facingSign;
                float driveBoost = Mathf.Max(turnLeanBoost * 0.7f, smoothedAccelBoost);
                if (forwardDot < -0.05f)
                {
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateDefensiveBackpedal(runCyclePhase, ballLookPitch);
                    ActiveActionName = "DefensiveBackpedal";
                }
                else
                {
                    targetPose = V3BiomechanicalPoseLibrary.EvaluateSprint(runCyclePhase, forwardDot, driveBoost);
                    targetPose.headZ = Mathf.Clamp(targetPose.headZ + ballLookPitch * 0.25f, -6f, 28f);
                    ActiveActionName = "Sprint";
                }

                // Preserve additive landing knee/pelvis shock absorption when landing into a run (MOT-T10)!
                if (landingTimerSec > 0f)
                {
                    float lt = 1f - Mathf.Clamp01(landingTimerSec / 0.24f);
                    float dip = V3BiomechanicalPoseLibrary.EvaluateLandingCompressionDip01(lt);
                    targetPose.torsoZ -= 10f * dip;
                    targetPose.thoraxZ -= 4f * dip;
                    targetPose.fShinZ -= 22f * dip;
                    targetPose.bShinZ -= 22f * dip;
                    targetPose.hipY -= 0.26f * dip;
                }
            }
            else if (landingTimerSec > 0f)
            {
                float lt = 1f - Mathf.Clamp01(landingTimerSec / 0.24f);
                targetPose = V3BiomechanicalPoseLibrary.EvaluateLanding(lt);
                ActiveActionName = "LandingRecovery";
            }
            else if (runBrakeTimerSec > 0f)
            {
                float bt = 1f - Mathf.Clamp01(runBrakeTimerSec / 0.18f);
                targetPose = V3BiomechanicalPoseLibrary.EvaluateRunStopBrake(bt);
                ActiveActionName = "RunStopBrake";
            }
            else if (IsDeadBallReactionActive(out bool wonReaction))
            {
                targetPose = wonReaction
                    ? V3BiomechanicalPoseLibrary.EvaluateCelebrate(idleClockSec)
                    : V3BiomechanicalPoseLibrary.EvaluateSlump(idleClockSec);
                ActiveActionName = wonReaction ? "PointCelebrate" : "PointSlump";
            }
            else if (hasBall && ballRec.stateFrame == -1)
            {
                float splitDip = splitStepReactionTimerSec > 0f
                    ? Mathf.Sin(Mathf.Clamp01(1f - splitStepReactionTimerSec / 0.22f) * Mathf.PI)
                    : 0f;
                targetPose = V3BiomechanicalPoseLibrary.EvaluateLiveDefensiveReady(idleClockSec, ballLookPitch, splitDip);
                ActiveActionName = "LiveDefensiveReady";
            }
            else
            {
                targetPose = V3BiomechanicalPoseLibrary.EvaluatePreServeIdle(idleClockSec, ballLookPitch);
                ActiveActionName = "IdleReady";
            }

            if (!showSlash && slashSr != null && slashSr.enabled) slashSr.enabled = false;
            if (burstSr != null && burstSr.enabled) burstSr.enabled = false;

            // Transition-Only Inertial Crossfade (0.075s on state change; 100% full biomechanical amplitude within state!)
            if (!hasPreviewOverridePose)
            {
                if (!poseInitialized || paused)
                {
                    currentPose = targetPose;
                    prevMotionStateKey = ActiveActionName;
                    transitionTimerSec = 0f;
                    poseInitialized = true;
                }
                else
                {
                    if (!string.Equals(prevMotionStateKey, ActiveActionName, StringComparison.Ordinal))
                    {
                        transitionFromPose = currentPose;
                        prevMotionStateKey = ActiveActionName;
                        // Contact-first strikes snap immediately on tick 0 so hand-ball contact has zero crossfade lag!
                        bool instantContactSnap = (IsSpikeOneShot(activeOneShot) || activeOneShot == OneShotAction.OverhandServe ||
                                                   activeOneShot == OneShotAction.ForearmBump || activeOneShot == OneShotAction.OverheadFingerSet)
                                                  && activeStrikeDidContactBall;
                        transitionTimerSec = instantContactSnap ? 0f : TransitionCrossfadeDurationSec;
                    }

                    if (transitionTimerSec > 0f)
                    {
                        transitionTimerSec = Mathf.Max(0f, transitionTimerSec - rawDt);
                        float u = 1f - (transitionTimerSec / TransitionCrossfadeDurationSec);
                        currentPose = V3SkeletalPose.Lerp(in transitionFromPose, in targetPose, Mathf.SmoothStep(0f, 1f, u));
                    }
                    else
                    {
                        currentPose = targetPose;
                    }

                    if (currentPose.frontHand == V3HandMode.BumpPlatform || targetPose.frontHand == V3HandMode.BumpPlatform)
                    {
                        currentPose.frontHand = V3HandMode.BumpPlatform;
                        currentPose.backHand = V3HandMode.BumpPlatform;
                        currentPose.bUArmZ = currentPose.fUArmZ + 3f;
                        currentPose.bFArmZ = currentPose.fFArmZ - 1f;
                    }
                }
            }

            float rigWorldScale = (baseCourtHeightWorld * heightScale) / V3RigMetrics.UnscaledStandingHeight;
            facingPivot.localPosition = Vector3.zero;
            facingPivot.localScale = new Vector3(
                rigWorldScale * facingSign * Mathf.Max(0.85f, currentPose.scaleX),
                rigWorldScale * Mathf.Max(0.85f, currentPose.scaleY),
                1f);

            ApplyPoseAndAnalyticalIkToSkeleton(
                ref currentPose,
                anchorWorld,
                hasBall,
                ballWorld,
                ballRadiusM,
                isPreServeCradleContext,
                paused);

            UpdateFloorOverlaysAndVfx(anchorWorld, rawDt, paused);
        }

        private void ApplyPoseAndAnalyticalIkToSkeleton(
            ref V3SkeletalPose p,
            Vector3 anchorWorld,
            bool hasBall,
            Vector3 ballWorld,
            float ballRadiusM,
            bool isPreServeCradleContext,
            bool paused)
        {
            float floorY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);

            // 1. Apply 2-segment spine & dynamic clavicle elevation
            pelvisTr.localRotation = Quaternion.Euler(0f, 0f, p.pelvisZ);
            float lowerTorsoWorldZ = p.torsoZ + p.thoraxZ * 0.42f;
            float upperThoraxWorldZ = p.torsoZ + p.thoraxZ;
            torsoTr.localRotation = Quaternion.Euler(0f, 0f, lowerTorsoWorldZ - p.pelvisZ);
            upperTorsoTr.localRotation = Quaternion.Euler(0f, 0f, upperThoraxWorldZ - lowerTorsoWorldZ);
            headTr.localRotation = Quaternion.Euler(0f, 0f, p.headZ);

            // Dynamic clavicle lift & forward protraction whenever hitting/blocking arms rise into the overhead strike zone
            // so the upper arm clears above/ahead of the roaring face with minimal cheek occlusion!
            float fOverheadDeg = NormalizePositiveOverheadDeg(p.fUArmZ);
            float bOverheadDeg = NormalizePositiveOverheadDeg(p.bUArmZ);
            float autoFrontLift = Mathf.Clamp01((fOverheadDeg - 82f) / 55f) * 0.21f;
            float autoFrontProtract = (fOverheadDeg >= 95f && fOverheadDeg <= 162f)
                ? Mathf.Sin(((fOverheadDeg - 95f) / 67f) * Mathf.PI) * 0.15f
                : 0f;
            float autoBackLift = Mathf.Clamp01((bOverheadDeg - 85f) / 65f) * 0.12f;
            float fLift = Mathf.Max(p.clavicleLift, autoFrontLift);
            float bLift = Mathf.Max(p.clavicleLift * 0.85f, autoBackLift);
            fUArmTr.localPosition = new Vector3(
                V3RigMetrics.FrontShoulderOffsetX + Mathf.Max(p.clavicleProtract, autoFrontProtract),
                (V3RigMetrics.TorsoShoulderY - UpperThoraxPivotY) + fLift,
                0f);
            bUArmTr.localPosition = new Vector3(
                V3RigMetrics.BackShoulderOffsetX + p.clavicleProtract * 0.8f,
                (V3RigMetrics.BackShoulderY - UpperThoraxPivotY) + bLift,
                0f);

            // 2. Apply authored leg & arm rotations
            bThighTr.localRotation = Quaternion.Euler(0f, 0f, p.bThighZ - p.pelvisZ);
            bShinTr.localRotation = Quaternion.Euler(0f, 0f, p.bShinZ);
            bShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.bFootZ + p.bToeZ * 0.35f);

            fThighTr.localRotation = Quaternion.Euler(0f, 0f, p.fThighZ - p.pelvisZ);
            fShinTr.localRotation = Quaternion.Euler(0f, 0f, p.fShinZ);
            fShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.fFootZ + p.fToeZ * 0.35f);

            bUArmTr.localRotation = Quaternion.Euler(0f, 0f, p.bUArmZ - upperThoraxWorldZ);
            bFArmTr.localRotation = Quaternion.Euler(0f, 0f, p.bFArmZ);
            bHandTr.localRotation = Quaternion.Euler(0f, 0f, p.bHandZ);

            fUArmTr.localRotation = Quaternion.Euler(0f, 0f, p.fUArmZ - upperThoraxWorldZ);
            fFArmTr.localRotation = Quaternion.Euler(0f, 0f, p.fFArmZ);
            fHandTr.localRotation = Quaternion.Euler(0f, 0f, p.fHandZ);

            // 3. Initial Pelvis Y Placement (Novacheck spring-mass curve in running; exact lowest-sole pin in grounded stances)
            pelvisTr.localPosition = new Vector3(p.hipX, V3RigMetrics.StandingHipY, 0f);
            if (p.floorMode == V3FloorContactMode.FreeAirborne)
            {
                fStancePinned = false;
                bStancePinned = false;
                pelvisTr.localPosition = new Vector3(p.hipX, V3RigMetrics.StandingHipY * 0.94f + p.hipY, 0f);
            }
            else if (p.floorMode == V3FloorContactMode.VelocityRunFeet)
            {
                // Novacheck Spring-Mass Pelvis Curve:
                // - Midstance (cos(2*rad) = +1 -> floatPhase = 0): pelvis compresses DOWN to ~2.16u via stance knee flexion!
                // - Split / Push-Off Float (cos(2*rad) = -1 -> floatPhase = 1): pelvis rises UP to ~2.41u during float!
                // - Plus any additive moving-landing shock absorption (p.hipY < 0 -> dips down to ~1.94u with stance Leg IK flexing knees!).
                float c2 = Mathf.Cos(runCyclePhase * Mathf.PI * 4f);
                float floatPhase = Mathf.Clamp01(-c2);
                float landingDipLocal = Mathf.Min(0f, p.hipY);
                float springPelvisLocalY = Mathf.Lerp(2.15f, 2.41f, floatPhase) + landingDipLocal;
                pelvisTr.localPosition = new Vector3(p.hipX, springPelvisLocalY, 0f);

                // World-space Stance-Foot Pinning via 2-Bone Analytical Leg IK (flexes stance knee automatically to match lowered pelvis!)
                ApplyRunningStanceFootPinIk(ref p, floorY, paused);

                // If moving-landing compression is active outside a single-foot stance window, flex any floor-penetrating leg via 2-bone IK
                // so pelvis compression is genuinely preserved instead of being pushed back up by rigid legs!
                if (landingDipLocal < -0.02f)
                {
                    float ankleWorldY = floorY + V3RigMetrics.ShoeSoleDrop * Mathf.Abs(facingPivot.lossyScale.y);
                    if (fShoeTr.TransformPoint(LocalShoeToePoint).y < floorY || fShoeTr.TransformPoint(LocalShoeHeelPoint).y < floorY)
                    {
                        Vector3 fTarget = new Vector3(fShoeTr.position.x, ankleWorldY, fShoeTr.position.z);
                        if (SolveTwoBoneLegAnkleWorld(fThighTr, fShinTr, p.pelvisZ, fTarget, out float fTh, out float fSh))
                        {
                            p.fThighZ = fTh;
                            p.fShinZ = fSh;
                            p.fFootZ = -(fTh + fSh);
                            fShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.fFootZ);
                        }
                    }
                    if (bShoeTr.TransformPoint(LocalShoeToePoint).y < floorY || bShoeTr.TransformPoint(LocalShoeHeelPoint).y < floorY)
                    {
                        Vector3 bTarget = new Vector3(bShoeTr.position.x, ankleWorldY, bShoeTr.position.z);
                        if (SolveTwoBoneLegAnkleWorld(bThighTr, bShinTr, p.pelvisZ, bTarget, out float bTh, out float bSh))
                        {
                            p.bThighZ = bTh;
                            p.bShinZ = bSh;
                            p.bFootZ = -(bTh + bSh);
                            bShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.bFootZ);
                        }
                    }
                }
            }
            else if (p.floorMode == V3FloorContactMode.FloorSkimSlide)
            {
                fStancePinned = false;
                bStancePinned = false;
                SolveFloorSkimSlidePelvisHeight(in p, floorY);
            }
            else // PinFeetToFloor
            {
                fStancePinned = false;
                bStancePinned = false;
                float minShoeWorldY = GetLowestShoeSoleWorldY();
                float deltaLocalY = (floorY - minShoeWorldY) / Mathf.Max(0.1f, facingPivot.lossyScale.y);
                pelvisTr.localPosition = new Vector3(p.hipX, V3RigMetrics.StandingHipY + deltaLocalY + Mathf.Max(0f, p.hipY), 0f);
            }

            // 4. Exact Rotated Heel & Toe Non-Penetration Court Floor Guard (guarantees >= 0.000m on 100% of grounded frames!)
            if (p.floorMode != V3FloorContactMode.FreeAirborne)
            {
                ClampRotatedShoesAboveFloor(ref p, floorY);
            }

            // 5. Analytical 2-Bone Upper-Body Arm IK:
            //    (A) Pre-Serve Ball Cradle (standing, walking left/right, or AttackServeTossPrep — MOT-T07 & MOT-T11!)
            //    (B) Authoritative Ball-Contact Tick Alignment (ticks 0..2 of confirmed Spike/Serve/Set/Bump — MOT-T12/T13 & FEEL-T02!)
            //    (C) Slide 3-Point Floor Palm Push-Up (t01 in [0.38, 0.84] — MOT-T15!)
            if (!hasPreviewOverridePose && (isPreServeCradleContext || (prevPreparingAttackServe && isGroundedNow && hasBall)))
            {
                Vector3 fTargetW = ballWorld + new Vector3(-facingSign * (ballRadiusM * 0.42f), -ballRadiusM * 0.45f, 0f);
                Vector3 bTargetW = ballWorld + new Vector3(facingSign * (ballRadiusM * 0.48f), -ballRadiusM * 0.25f, 0f);
                if (SolveTwoBoneArmToPalmWorld(fUArmTr, fFArmTr, fHandTr, upperThoraxWorldZ, fTargetW, 0.18f, bendElbowHigh: false, out float fUa, out float fFa))
                {
                    p.fUArmZ = fUa;
                    p.fFArmZ = fFa;
                    p.frontHand = V3HandMode.Open;
                }
                if (SolveTwoBoneArmToPalmWorld(bUArmTr, bFArmTr, bHandTr, upperThoraxWorldZ, bTargetW, 0.18f, bendElbowHigh: false, out float bUa, out float bFa))
                {
                    p.bUArmZ = bUa;
                    p.bFArmZ = bFa;
                    p.backHand = V3HandMode.Open;
                }
            }
            else if (activeOneShot == OneShotAction.FloorSkimmingSlide)
            {
                float slideT = CurrentActionProgress01;
                if (slideT >= 0.38f && slideT <= 0.84f)
                {
                    float pushBlend = slideT < 0.46f
                        ? Mathf.SmoothStep(0f, 1f, (slideT - 0.38f) / 0.08f)
                        : (slideT > 0.78f ? Mathf.SmoothStep(1f, 0f, (slideT - 0.78f) / 0.06f) : 1f);
                    Vector3 fShoulderW = fUArmTr.position;
                    Vector3 fWristFloorTarget = new Vector3(fShoulderW.x + facingSign * 0.12f, floorY + 0.022f, fShoulderW.z);
                    Vector3 bShoulderW = bUArmTr.position;
                    Vector3 bWristFloorTarget = new Vector3(bShoulderW.x + facingSign * 0.16f, floorY + 0.022f, bShoulderW.z);

                    if (SolveTwoBoneWristWorld(fUArmTr, fFArmTr, upperThoraxWorldZ, fWristFloorTarget, bendElbowHigh: false, pushBlend, out float fUa, out float fFa))
                    {
                        p.fUArmZ = fUa;
                        p.fFArmZ = fFa;
                        float flatPalmHandRel = 86f - (fUa + fFa);
                        p.fHandZ = Mathf.Lerp(p.fHandZ, flatPalmHandRel, pushBlend);
                        fHandTr.localRotation = Quaternion.Euler(0f, 0f, p.fHandZ);
                    }
                    if (SolveTwoBoneWristWorld(bUArmTr, bFArmTr, upperThoraxWorldZ, bWristFloorTarget, bendElbowHigh: false, pushBlend, out float bUa, out float bFa))
                    {
                        p.bUArmZ = bUa;
                        p.bFArmZ = bFa;
                        float flatPalmHandRel = 86f - (bUa + bFa);
                        p.bHandZ = Mathf.Lerp(p.bHandZ, flatPalmHandRel, pushBlend);
                        bHandTr.localRotation = Quaternion.Euler(0f, 0f, p.bHandZ);
                    }
                }
            }
            else if (!hasPreviewOverridePose && hasBall && activeStrikeDidContactBall && activeStrikeTicksSinceStart <= 2 &&
                     (IsSpikeOneShot(activeOneShot) || activeOneShot == OneShotAction.OverhandServe ||
                      activeOneShot == OneShotAction.OverheadFingerSet || activeOneShot == OneShotAction.ForearmBump))
            {
                Vector3 dirToChar = (fUArmTr.position - ballWorld);
                if (dirToChar.sqrMagnitude < 0.001f) dirToChar = new Vector3(-facingSign, 0.2f, 0f);
                dirToChar.Normalize();
                Vector3 ballSurfaceW = ballWorld + dirToChar * (ballRadiusM * 0.88f);
                bool highElbow = IsSpikeOneShot(activeOneShot) || activeOneShot == OneShotAction.OverhandServe;
                float palmOffset = activeOneShot == OneShotAction.ForearmBump ? 0.05f : 0.21f;
                if (SolveTwoBoneArmToPalmWorld(fUArmTr, fFArmTr, fHandTr, upperThoraxWorldZ, ballSurfaceW, palmOffset, highElbow, out float solvedUa, out float solvedFa))
                {
                    // Guarantee forward-overhead contact angle readability (+105..+168 deg) on spikes & serves
                    if (highElbow && solvedUa < 95f && solvedUa > -95f)
                    {
                        solvedUa = Mathf.Max(108f, solvedUa);
                        fUArmTr.localRotation = Quaternion.Euler(0f, 0f, solvedUa - upperThoraxWorldZ);
                    }
                    p.fUArmZ = solvedUa;
                    p.fFArmZ = solvedFa;
                    if (activeOneShot == OneShotAction.ForearmBump)
                    {
                        p.bUArmZ = solvedUa + 3f;
                        p.bFArmZ = solvedFa - 1f;
                        bUArmTr.localRotation = Quaternion.Euler(0f, 0f, p.bUArmZ - upperThoraxWorldZ);
                        bFArmTr.localRotation = Quaternion.Euler(0f, 0f, p.bFArmZ);
                    }
                }
            }

            // 6. Keep chest jersey numerals left-to-right
            if (jerseyNumPivotTr != null)
            {
                jerseyNumPivotTr.localScale = new Vector3((facingSign < 0f ? -1f : 1f) * 0.88f, 0.94f, 1f);
            }

            // 7. Apply 5-State Facial Expression (Neutral, Focused, Fierce, Joy, Defeat)
            ApplyFacialExpressionVisuals(p.expression);

            // 8. Swap Hand Sprites
            if (fHandSr != null)
            {
                Sprite sp = ResolveHandSprite(p.frontHand);
                if (sp != null && fHandSr.sprite != sp) fHandSr.sprite = sp;
            }
            if (bHandSr != null)
            {
                if (p.backHand == V3HandMode.BumpPlatform)
                {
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

        private void ApplyFacialExpressionVisuals(V3Expression expr)
        {
            if (headSr != null && activeSprites != null)
            {
                Sprite targetHead;
                if (expr == V3Expression.Fierce || expr == V3Expression.Joy)
                    targetHead = activeSprites.headFierce != null ? activeSprites.headFierce : activeSprites.headNeutral;
                else if (expr == V3Expression.Focused)
                    targetHead = activeSprites.headFocused != null ? activeSprites.headFocused : activeSprites.headNeutral;
                else
                    targetHead = activeSprites.headNeutral;

                if (targetHead != null && headSr.sprite != targetHead)
                {
                    headSr.sprite = targetHead;
                }
            }

            if (faceExprOverlaySr != null)
            {
                if (expr == V3Expression.Joy && sExprJoyOverlay != null)
                {
                    faceExprOverlaySr.sprite = sExprJoyOverlay;
                    faceExprOverlaySr.enabled = true;
                }
                else if (expr == V3Expression.Defeat && sExprDefeatOverlay != null)
                {
                    faceExprOverlaySr.sprite = sExprDefeatOverlay;
                    faceExprOverlaySr.enabled = true;
                }
                else if (!activeProfile.isBespokeHero && expr == V3Expression.Fierce && sExprFierceOverlay != null)
                {
                    faceExprOverlaySr.sprite = sExprFierceOverlay;
                    faceExprOverlaySr.enabled = true;
                }
                else if (faceExprOverlaySr.enabled)
                {
                    faceExprOverlaySr.enabled = false;
                }
            }
        }

        private void ApplyRunningStanceFootPinIk(ref V3SkeletalPose p, float floorY, bool paused)
        {
            // Front leg stance window is centered around cycle 0.00 (cos(2*pi*phase) > 0.42); Back leg around 0.50 (cos < -0.42)
            float c1 = Mathf.Cos(runCyclePhase * Mathf.PI * 2f);
            bool fStanceWindow = c1 > 0.45f && Mathf.Abs(p.fThighZ) < 23f;
            bool bStanceWindow = c1 < -0.45f && Mathf.Abs(p.bThighZ) < 23f;

            if (fStanceWindow)
            {
                if (!fStancePinned)
                {
                    fStanceWorldX = fShoeTr.position.x;
                    fStancePinned = true;
                }
                float maxSpanM = 0.56f * heightScale;
                float hipXWorld = fThighTr.position.x;
                if (Mathf.Abs(fStanceWorldX - hipXWorld) > maxSpanM)
                {
                    fStanceWorldX = hipXWorld + Mathf.Sign(fStanceWorldX - hipXWorld) * maxSpanM;
                }
                float ankleWorldY = floorY + V3RigMetrics.ShoeSoleDrop * Mathf.Abs(facingPivot.lossyScale.y);
                Vector3 ankleTarget = new Vector3(fStanceWorldX, ankleWorldY, fShoeTr.position.z);
                if (SolveTwoBoneLegAnkleWorld(fThighTr, fShinTr, p.pelvisZ, ankleTarget, out float thDeg, out float shRelDeg))
                {
                    p.fThighZ = thDeg;
                    p.fShinZ = shRelDeg;
                    p.fFootZ = -(thDeg + shRelDeg);
                    fShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.fFootZ);
                }
            }
            else
            {
                fStancePinned = false;
            }

            if (bStanceWindow)
            {
                if (!bStancePinned)
                {
                    bStanceWorldX = bShoeTr.position.x;
                    bStancePinned = true;
                }
                float maxSpanM = 0.56f * heightScale;
                float hipXWorld = bThighTr.position.x;
                if (Mathf.Abs(bStanceWorldX - hipXWorld) > maxSpanM)
                {
                    bStanceWorldX = hipXWorld + Mathf.Sign(bStanceWorldX - hipXWorld) * maxSpanM;
                }
                float ankleWorldY = floorY + V3RigMetrics.ShoeSoleDrop * Mathf.Abs(facingPivot.lossyScale.y);
                Vector3 ankleTarget = new Vector3(bStanceWorldX, ankleWorldY, bShoeTr.position.z);
                if (SolveTwoBoneLegAnkleWorld(bThighTr, bShinTr, p.pelvisZ, ankleTarget, out float thDeg, out float shRelDeg))
                {
                    p.bThighZ = thDeg;
                    p.bShinZ = shRelDeg;
                    p.bFootZ = -(thDeg + shRelDeg);
                    bShoeTr.localRotation = Quaternion.Euler(0f, 0f, p.bFootZ);
                }
            }
            else
            {
                bStancePinned = false;
            }
        }

        private void SolveFloorSkimSlidePelvisHeight(in V3SkeletalPose p, float floorY)
        {
            float scaleY = Mathf.Max(0.1f, Mathf.Abs(facingPivot.lossyScale.y));
            float fKneeW = fShinTr.position.y - 0.075f;
            float bKneeW = bShinTr.position.y - 0.075f;
            float chestW = upperTorsoTr.position.y - 0.14f;
            float minShoesW = GetLowestShoeSoleWorldY();
            float lowestW = Mathf.Min(Mathf.Min(fKneeW, bKneeW), Mathf.Min(chestW, minShoesW));
            float liftLocalY = (floorY - lowestW) / scaleY;
            pelvisTr.localPosition = new Vector3(p.hipX, pelvisTr.localPosition.y + liftLocalY + 0.015f, 0f);
        }

        private float GetLowestShoeSoleWorldY()
        {
            float fh = fShoeTr.TransformPoint(LocalShoeHeelPoint).y;
            float ft = fShoeTr.TransformPoint(LocalShoeToePoint).y;
            float bh = bShoeTr.TransformPoint(LocalShoeHeelPoint).y;
            float bt = bShoeTr.TransformPoint(LocalShoeToePoint).y;
            return Mathf.Min(Mathf.Min(fh, ft), Mathf.Min(bh, bt));
        }

        private void ClampRotatedShoesAboveFloor(ref V3SkeletalPose p, float floorY)
        {
            // First allow gentle dorsiflexion on any downward-pointing toe near the floor, then guarantee exact pelvis lift >= floorY!
            AdjustSingleShoeToeAboveFloor(fShoeTr, p.fThighZ + p.fShinZ, ref p.fFootZ, floorY);
            AdjustSingleShoeToeAboveFloor(bShoeTr, p.bThighZ + p.bShinZ, ref p.bFootZ, floorY);

            float lowestShoeY = GetLowestShoeSoleWorldY();
            if (lowestShoeY < floorY)
            {
                float liftLocal = (floorY - lowestShoeY) / Mathf.Max(0.1f, Mathf.Abs(facingPivot.lossyScale.y));
                Vector3 lp = pelvisTr.localPosition;
                pelvisTr.localPosition = new Vector3(lp.x, lp.y + liftLocal + 0.002f, lp.z);
            }
        }

        private static void AdjustSingleShoeToeAboveFloor(Transform shoeTr, float shinWorldDeg, ref float footRelDeg, float floorY)
        {
            float heelY = shoeTr.TransformPoint(LocalShoeHeelPoint).y;
            float toeY = shoeTr.TransformPoint(LocalShoeToePoint).y;
            if (toeY < floorY && heelY >= floorY - 0.01f)
            {
                // Level the shoe sole parallel to FloorY so the extended toe never digs below the hardwood!
                float flatFootRel = -shinWorldDeg;
                footRelDeg = Mathf.LerpAngle(footRelDeg, flatFootRel, 0.85f);
                shoeTr.localRotation = Quaternion.Euler(0f, 0f, footRelDeg);
            }
        }

        private bool SolveTwoBoneLegAnkleWorld(
            Transform thighTr,
            Transform shinTr,
            float pelvisDeg,
            Vector3 targetAnkleWorld,
            out float solvedThighDeg,
            out float solvedShinRelDeg)
        {
            Vector2 rootL = facingPivot.InverseTransformPoint(thighTr.position);
            Vector2 targetL = facingPivot.InverseTransformPoint(targetAnkleWorld);
            SolveTwoBoneAnalytical2D(
                rootL,
                targetL,
                V3RigMetrics.ThighLen,
                V3RigMetrics.ShinLen,
                bendPositiveJoint1: true,
                out solvedThighDeg,
                out solvedShinRelDeg);
            thighTr.localRotation = Quaternion.Euler(0f, 0f, solvedThighDeg - pelvisDeg);
            shinTr.localRotation = Quaternion.Euler(0f, 0f, solvedShinRelDeg);
            return true;
        }

        private bool SolveTwoBoneArmToPalmWorld(
            Transform uArmTr,
            Transform fArmTr,
            Transform handTr,
            float parentThoraxDeg,
            Vector3 targetPalmWorld,
            float palmDistFromWristLocal,
            bool bendElbowHigh,
            out float solvedUArmDeg,
            out float solvedFArmRelDeg)
        {
            Vector2 rootL = facingPivot.InverseTransformPoint(uArmTr.position);
            Vector2 targetL = facingPivot.InverseTransformPoint(targetPalmWorld);
            float l2 = V3RigMetrics.FArmLen + Mathf.Max(0.02f, palmDistFromWristLocal);
            SolveTwoBoneAnalytical2D(
                rootL,
                targetL,
                V3RigMetrics.UArmLen,
                l2,
                bendPositiveJoint1: bendElbowHigh,
                out solvedUArmDeg,
                out solvedFArmRelDeg);
            uArmTr.localRotation = Quaternion.Euler(0f, 0f, solvedUArmDeg - parentThoraxDeg);
            fArmTr.localRotation = Quaternion.Euler(0f, 0f, solvedFArmRelDeg);
            if (handTr != null && !bendElbowHigh)
            {
                handTr.localRotation = Quaternion.Euler(0f, 0f, 8f);
            }
            return true;
        }

        private bool SolveTwoBoneWristWorld(
            Transform uArmTr,
            Transform fArmTr,
            float parentThoraxDeg,
            Vector3 targetWristWorld,
            bool bendElbowHigh,
            float blend01,
            out float solvedUArmDeg,
            out float solvedFArmRelDeg)
        {
            Vector2 rootL = facingPivot.InverseTransformPoint(uArmTr.position);
            Vector2 targetL = facingPivot.InverseTransformPoint(targetWristWorld);
            SolveTwoBoneAnalytical2D(
                rootL,
                targetL,
                V3RigMetrics.UArmLen,
                V3RigMetrics.FArmLen,
                bendPositiveJoint1: bendElbowHigh,
                out float ikUa,
                out float ikFa);
            float curUa = uArmTr.localEulerAngles.z + parentThoraxDeg;
            float curFa = fArmTr.localEulerAngles.z;
            solvedUArmDeg = Mathf.LerpAngle(curUa, ikUa, blend01);
            solvedFArmRelDeg = Mathf.LerpAngle(curFa, ikFa, blend01);
            uArmTr.localRotation = Quaternion.Euler(0f, 0f, solvedUArmDeg - parentThoraxDeg);
            fArmTr.localRotation = Quaternion.Euler(0f, 0f, solvedFArmRelDeg);
            return true;
        }

        private static void SolveTwoBoneAnalytical2D(
            Vector2 rootLocal,
            Vector2 targetLocal,
            float len1,
            float len2,
            bool bendPositiveJoint1,
            out float joint1Deg,
            out float joint2RelDeg)
        {
            Vector2 delta = targetLocal - rootLocal;
            float rawDist = delta.magnitude;
            if (rawDist < 0.001f)
            {
                joint1Deg = 0f;
                joint2RelDeg = 0f;
                return;
            }

            float minReach = Mathf.Abs(len1 - len2) + 0.015f;
            float maxReach = (len1 + len2) - 0.008f;
            float d = Mathf.Clamp(rawDist, minReach, maxReach);

            // In facingPivot local space, bone (0, -L) rotated by deg around Z lies at (+L*sin(deg), -L*cos(deg))
            float baseDeg = Mathf.Atan2(delta.x, -delta.y) * Mathf.Rad2Deg;
            float cosAlpha = Mathf.Clamp((len1 * len1 + d * d - len2 * len2) / (2f * len1 * d), -1f, 1f);
            float alphaDeg = Mathf.Acos(cosAlpha) * Mathf.Rad2Deg;

            float cosBeta = Mathf.Clamp((len1 * len1 + len2 * len2 - d * d) / (2f * len1 * len2), -1f, 1f);
            float bendDeg = 180f - Mathf.Acos(cosBeta) * Mathf.Rad2Deg;

            if (bendPositiveJoint1)
            {
                joint1Deg = baseDeg + alphaDeg;
                joint2RelDeg = -bendDeg;
            }
            else
            {
                joint1Deg = baseDeg - alphaDeg;
                joint2RelDeg = bendDeg;
            }
        }

        private static float NormalizePositiveOverheadDeg(float deg)
        {
            while (deg < -180f) deg += 360f;
            while (deg > 180f) deg -= 360f;
            return deg < -90f ? deg + 360f : deg;
        }

        private static Sprite ResolveHandSprite(V3HandMode mode)
        {
            if (mode == V3HandMode.Fist) return sHandFist;
            if (mode == V3HandMode.BumpPlatform) return sHandBump;
            return sHandOpen;
        }

        private float ComputeBallLookPitchDeg(Vector3 anchorWorld, bool hasBall, Vector3 ballWorld)
        {
            if (!hasBall) return 0f;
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

        private void UpdateSpikeActionVfx(float t01, int tier, bool isAerial, out bool showSlash)
        {
            showSlash = false;
            if (slashSr == null || sVfxSlash == null) return;

            // Contact-First Slash Arc: sweeps immediately on contact (t01 = 0.00..0.42) in the forward-overhead strike zone!
            // Zero duplicate V3ImpactBurst (burstSr stays disabled; BallFeedbackPresenter owns single contact burst!).
            float yOff = isAerial ? 4.05f : 3.68f;
            if (t01 <= 0.44f)
            {
                showSlash = true;
                float u = t01 / 0.44f;
                Color sigCol = activeProfile.signatureVfxColor.a > 0.1f ? activeProfile.signatureVfxColor : SlashGold;
                Color col = tier == 3 ? Color.Lerp(sigCol, SlashGold, 0.28f)
                          : (tier == 1 ? SlashCyan : Color.Lerp(SlashGold, sigCol, 0.55f));
                float alphaMul = activeStrikeDidContactBall ? (tier == 3 ? 0.92f : (tier == 1 ? 0.55f : 0.78f)) : 0.36f;
                col.a = Mathf.Sin(u * Mathf.PI) * alphaMul;
                slashSr.enabled = true;
                slashSr.color = col;
                float sc = tier == 3 ? 1.44f : (tier == 1 ? 0.88f : 1.20f);
                slashTr.localPosition = new Vector3(1.02f, yOff, 0f);
                slashTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(36f, -14f, u));
                slashTr.localScale = new Vector3(-sc, sc, 1f);
            }
        }

        private void UpdateServeActionVfx(float t01, out bool showSlash)
        {
            showSlash = false;
            if (slashSr == null || sVfxSlash == null) return;
            if (t01 <= 0.44f)
            {
                showSlash = true;
                float u = t01 / 0.44f;
                Color col = SlashCyan;
                col.a = Mathf.Sin(u * Mathf.PI) * 0.76f;
                slashSr.enabled = true;
                slashSr.color = col;
                slashTr.localPosition = new Vector3(0.88f, 3.40f, 0f);
                slashTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(22f, -24f, u));
                slashTr.localScale = new Vector3(-1.14f, 1.14f, 1f);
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

            // Update 3-Ghost Boom Jump Afterimages (JMP >= 170)
            if (!paused && isBoomJumpAscentActive && !isGroundedNow && torsoTr != null)
            {
                boomGhostSpawnAccumulator += rawDt;
                if (boomGhostSpawnAccumulator >= 0.055f)
                {
                    boomGhostSpawnAccumulator = 0f;
                    int idx = boomGhostCursor % BoomGhostCount;
                    boomGhostCursor++;
                    boomGhostWorldPositions[idx] = torsoTr.position;
                    boomGhostTimers[idx] = 0.22f;
                    if (boomGhostTransforms[idx] != null && boomGhostRenderers[idx] != null)
                    {
                        boomGhostTransforms[idx].position = torsoTr.position;
                        boomGhostTransforms[idx].rotation = torsoTr.rotation;
                        boomGhostTransforms[idx].localScale = new Vector3(facingPivot.localScale.x * 0.96f, facingPivot.localScale.y * 0.96f, 1f);
                        boomGhostRenderers[idx].sprite = torsoSr != null ? torsoSr.sprite : activeSprites.torso;
                        boomGhostRenderers[idx].enabled = true;
                    }
                }
            }

            Color ghostBase = activeProfile.signatureVfxColor.a > 0.1f ? activeProfile.signatureVfxColor : SlashCyan;
            for (int g = 0; g < BoomGhostCount; g++)
            {
                SpriteRenderer gsr = boomGhostRenderers[g];
                if (gsr == null) continue;
                if (boomGhostTimers[g] > 0f)
                {
                    if (!paused) boomGhostTimers[g] = Mathf.Max(0f, boomGhostTimers[g] - rawDt);
                    boomGhostTransforms[g].position = boomGhostWorldPositions[g];
                    float a = (boomGhostTimers[g] / 0.22f) * 0.34f;
                    gsr.color = new Color(ghostBase.r, ghostBase.g, ghostBase.b, a);
                    gsr.enabled = boomGhostTimers[g] > 0f;
                }
                else if (gsr.enabled)
                {
                    gsr.enabled = false;
                }
            }
        }
    }
}
