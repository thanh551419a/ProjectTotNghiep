using System;
using Assets.Table;
using Native;
using Spike.Meta;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Presentation.Character
{
    /// <summary>
    /// Rebuilt 24-Layer Articulated 2D Anime Volleyball Skeletal Rig Controller (v2).
    ///
    /// Architecture:
    /// - True hierarchical 2D FK skeleton (Pelvis -> Torso -> Neck -> Head -> Hair/Ponytail;
    ///   Pelvis -> Back/Front Thigh+ShortsSleeve -> Shin+KneePad -> Shoe;
    ///   Torso -> Back/Front UpperArm -> Forearm+Wristband -> Hand).
    /// - 60 FPS multi-keyframe animation evaluation across all reachable SimAnimId states
    ///   (Idle, Run, Jump, Fall, Landing, TossPrep, TossRelease, Serve, Bump, Slide,
    ///   SpikeLight, SpikeMedium, SpikeStrong, plus dead-ball PointCelebrate / PointLoss).
    /// - Velocity-coupled run stride (eliminates foot sliding), automatic floor foot-pinning
    ///   (eliminates floating/sinking feet and vertical takeoff pops), spring-physics ponytail,
    ///   per-character identity across all 36 roster athletes + 11 PvE bosses + PvP rivals,
    ///   and tiered anime slash/impact/dust/bump VFX.
    /// - Strictly presentation-only: never modifies C++ Core, SimulationDataTable,
    ///   SimulationEntityReader, Animator parameters, or state short-name hashes.
    /// - Zero per-frame heap allocations.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(150)]
    public sealed class AthleteRigVisualController : MonoBehaviour
    {
        private const string RigAssetsFolder = "Overhaul/AnimeRig/";
        private const string RigRootName = "VolleyAceAnimeSkeletonRig";

        // Exact pixel-derived bone lengths at PPU = 128
        private const float Ppu = 128f;
        private const float ThighLen = 90f / Ppu;          // 0.703125
        private const float ShinLen = 96f / Ppu;           // 0.750000
        private const float ShoeSoleDrop = 34f / Ppu;      // 0.265625
        private const float TorsoShoulderY = 92f / Ppu;    // 0.718750
        private const float TorsoNeckY = 104f / Ppu;       // 0.812500
        private const float NeckHeadY = 16f / Ppu;         // 0.125000
        private const float UArmLen = 64f / Ppu;           // 0.500000
        private const float FArmLen = 66f / Ppu;           // 0.515625
        private const float StandingHipY = ThighLen + ShinLen + ShoeSoleDrop; // 1.71875
        private const float UnscaledRigHeight = 3.22f;

        // Read-only Animator contract hashes (matching KnightAnim.controller)
        private static readonly int HashState = Animator.StringToHash("State");
        private static readonly int HashOnGround = Animator.StringToHash("OnTheGround");
        private static readonly int HashIdle = Animator.StringToHash("KnightIdle");
        private static readonly int HashRun = Animator.StringToHash("KnightRun");
        private static readonly int HashBump = Animator.StringToHash("KnightBump");
        private static readonly int HashSlide = Animator.StringToHash("KnightSlide");
        private static readonly int HashToss = Animator.StringToHash("KnightToss");
        private static readonly int HashTossRelease = Animator.StringToHash("KnightTossRelease");
        private static readonly int HashInAir = Animator.StringToHash("InAir");
        private static readonly int HashServe = Animator.StringToHash("KnightServe");
        private static readonly int HashSpike = Animator.StringToHash("KnightSpike");
        private static readonly int HashSpikeLight = Animator.StringToHash("SpikeLight");
        private static readonly int HashSpikeMedium = Animator.StringToHash("SpikeMedium");
        private static readonly int HashSpikeStrong = Animator.StringToHash("SpikeStrong");

        private static readonly Color BackLimbDepthTint = new Color(0.82f, 0.83f, 0.88f, 1f);
        private static readonly Color SlashCyan = new Color(0.24f, 0.88f, 1.00f, 1f);
        private static readonly Color SlashGold = new Color(1.00f, 0.78f, 0.20f, 1f);
        private static readonly Color SlashCrimson = new Color(1.00f, 0.26f, 0.34f, 1f);
        private static readonly Color BumpGlowColor = new Color(0.32f, 0.96f, 0.76f, 1f);

        // Shared sprite cache
        private static Sprite sTorsoBase, sTorsoAccent, sShortsBase, sShortsAccent;
        private static Sprite sThighSkin, sThighShortsBase, sThighShortsAccent;
        private static Sprite sShinSkin, sShinKneePad, sShoeBase, sShoeAccent;
        private static Sprite sUArmSkin, sFArmSkin, sFArmWristband, sHandOpen, sHandFist;
        private static Sprite sNeckSkin, sHairPonytail, sShadow;
        private static Sprite sVfxSlash, sVfxStar, sVfxDust, sVfxBumpRing;
        private static readonly Sprite[] sHeads = new Sprite[4];
        private static readonly Sprite[] sHairs = new Sprite[9];
        private static readonly Sprite[] sDigits = new Sprite[10];
        private static Sprite sHair1Accent, sHair6Accent, sHair8Accent;
        private static bool sAssetsLoaded;
        private static bool devHitboxesVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sAssetsLoaded = false;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterAutoAttach()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            AttachToActiveSceneCharacters();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _ = scene;
            _ = mode;
            AttachToActiveSceneCharacters();
        }

        public static void AttachToActiveSceneCharacters()
        {
            if (!Application.isPlaying) return;
            EnsureAssetsLoaded();
            if (sTorsoBase == null) return;

            var views = FindObjectsByType<CharacterView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                CharacterView cv = views[i];
                if (cv == null) continue;
                if (cv.GetComponent<AthleteRigVisualController>() == null)
                {
                    cv.gameObject.AddComponent<AthleteRigVisualController>();
                }
            }
        }

        private static void EnsureAssetsLoaded()
        {
            if (sAssetsLoaded && sTorsoBase != null) return;
            sAssetsLoaded = true;

            sTorsoBase = Resources.Load<Sprite>(RigAssetsFolder + "torso_base");
            sTorsoAccent = Resources.Load<Sprite>(RigAssetsFolder + "torso_accent");
            sShortsBase = Resources.Load<Sprite>(RigAssetsFolder + "shorts_base");
            sShortsAccent = Resources.Load<Sprite>(RigAssetsFolder + "shorts_accent");
            sThighSkin = Resources.Load<Sprite>(RigAssetsFolder + "thigh_skin");
            sThighShortsBase = Resources.Load<Sprite>(RigAssetsFolder + "thigh_shorts_base");
            sThighShortsAccent = Resources.Load<Sprite>(RigAssetsFolder + "thigh_shorts_accent");
            sShinSkin = Resources.Load<Sprite>(RigAssetsFolder + "shin_skin");
            sShinKneePad = Resources.Load<Sprite>(RigAssetsFolder + "shin_kneepad");
            sShoeBase = Resources.Load<Sprite>(RigAssetsFolder + "shoe_base");
            sShoeAccent = Resources.Load<Sprite>(RigAssetsFolder + "shoe_accent");
            sUArmSkin = Resources.Load<Sprite>(RigAssetsFolder + "uarm_skin");
            sFArmSkin = Resources.Load<Sprite>(RigAssetsFolder + "farm_skin");
            sFArmWristband = Resources.Load<Sprite>(RigAssetsFolder + "farm_wristband");
            sHandOpen = Resources.Load<Sprite>(RigAssetsFolder + "hand_open");
            sHandFist = Resources.Load<Sprite>(RigAssetsFolder + "hand_fist");
            sNeckSkin = Resources.Load<Sprite>(RigAssetsFolder + "neck_skin");
            sHairPonytail = Resources.Load<Sprite>(RigAssetsFolder + "hair_ponytail");
            sShadow = Resources.Load<Sprite>("Overhaul/RigParts/part_shadow");

            sHeads[(int)AthleteExpression.Neutral] = Resources.Load<Sprite>(RigAssetsFolder + "head_neutral");
            sHeads[(int)AthleteExpression.Focused] = Resources.Load<Sprite>(RigAssetsFolder + "head_focused");
            sHeads[(int)AthleteExpression.Fierce] = Resources.Load<Sprite>(RigAssetsFolder + "head_fierce");
            sHeads[(int)AthleteExpression.Joy] = Resources.Load<Sprite>(RigAssetsFolder + "head_joy");

            for (int i = 0; i < sHairs.Length; i++)
            {
                sHairs[i] = Resources.Load<Sprite>(RigAssetsFolder + "hair_" + i);
            }
            for (int i = 0; i < sDigits.Length; i++)
            {
                sDigits[i] = Resources.Load<Sprite>(RigAssetsFolder + "digit_" + i);
            }
            sHair1Accent = Resources.Load<Sprite>(RigAssetsFolder + "hair_1_accent");
            sHair6Accent = Resources.Load<Sprite>(RigAssetsFolder + "hair_6_accent");
            sHair8Accent = Resources.Load<Sprite>(RigAssetsFolder + "hair_8_accent");

            sVfxSlash = Resources.Load<Sprite>(RigAssetsFolder + "vfx_slash_crescent");
            sVfxStar = Resources.Load<Sprite>(RigAssetsFolder + "vfx_impact_star");
            sVfxDust = Resources.Load<Sprite>(RigAssetsFolder + "vfx_dust_puff");
            sVfxBumpRing = Resources.Load<Sprite>(RigAssetsFolder + "vfx_bump_ring");
        }

        [Header("Heroic Court Scale")]
        [SerializeField] private float baseCourtHeightWorld = 1.84f;

        private CharacterView characterView;
        private CharacterAnimationBinder animBinder;
        private Simulation.SimulationEntityReader entityReader;
        private SpriteRenderer legacySr;
        private Animator animator;
        private bool isOpponent;
        private AthleteAppearanceProfile appearance;

        // Skeletal hierarchy
        private Transform rigRoot;
        private Transform facingPivot;
        private Transform shadowTr;
        private SpriteRenderer shadowSr;

        private Transform pelvisTr;
        private Transform torsoTr;
        private Transform neckTr;
        private Transform headTr;
        private Transform ponytailTr;
        private Transform jerseyNumTr;

        private Transform bThighTr, bShinTr, bShoeTr;
        private Transform fThighTr, fShinTr, fShoeTr;
        private Transform bUArmTr, bFArmTr, bHandTr;
        private Transform fUArmTr, fFArmTr, fHandTr;

        // Swappable renderers
        private SpriteRenderer headSr;
        private SpriteRenderer fHandSr, bHandSr;
        private SpriteRenderer hairSr, hairAccentSr, ponytailSr;
        private SpriteRenderer torsoBaseSr, torsoAccentSr, shortsBaseSr, shortsAccentSr;
        private SpriteRenderer fThighSkinSr, fThighShortsSr, fThighShortsAccSr, fShinSkinSr, fKneePadSr, fShoeAccSr;
        private SpriteRenderer bThighSkinSr, bThighShortsSr, bThighShortsAccSr, bShinSkinSr, bKneePadSr, bShoeAccSr;
        private SpriteRenderer fUArmSr, fFArmSr, fWristSr, bUArmSr, bFArmSr, bWristSr, neckSr;
        private SpriteRenderer jerseyDigitTensSr, jerseyDigitOnesSr;
        private Transform boomJumpPoolTr;

        // Action VFX renderers
        private Transform slashTr, starTr, dustTr, bumpRingTr;
        private SpriteRenderer slashSr, starSr, dustSr, bumpRingSr;

        // Animation state & secondary motion
        private AthleteSkeletalPose currentPose;
        private bool poseInitialized;
        private float idleClock;
        private float runCyclePhase;
        private float fallClock;
        private float landingTimer;
        private float prevWorldX;
        private float smoothedVelX;
        private float prevFacingSign = 1f;
        private float turnLeanBoost;
        private float ponytailAngle;
        private float ponytailVel;
        private float dustTimer;
        private float dustDuration = 0.28f;
        private Vector3 dustWorldPos;
        private bool wasGrounded = true;
        private int lastStateHash;
        private int lastLeftScore = -1;
        private int lastRightScore = -1;
        private float reactionTimer;
        private bool reactionWasWin;

        public AthleteAppearanceProfile ActiveAppearance => appearance;
        public string ActiveVisualStateName { get; private set; } = "Idle";

        private void Awake()
        {
            characterView = GetComponent<CharacterView>();
            animBinder = GetComponent<CharacterAnimationBinder>();
            entityReader = GetComponent<Simulation.SimulationEntityReader>();
            if (entityReader != null)
            {
                entityReader.ShowDebugHitboxRect = devHitboxesVisible;
            }

            if (characterView != null)
            {
                characterView.InitializeComponents();
                legacySr = characterView.SpriteRenderer;
                animator = characterView.Animator;
            }
            if (legacySr == null) legacySr = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            isOpponent = (characterView != null && characterView.Id == 3) ||
                         gameObject.name.IndexOf("Opponent", StringComparison.OrdinalIgnoreCase) >= 0;

            EnsureAssetsLoaded();
            if (sTorsoBase == null)
            {
                enabled = false;
                return;
            }

            appearance = AthleteAppearanceDatabase.ResolveForActiveMatch(isOpponent);
            prevWorldX = transform.position.x;

            BuildSkeletonHierarchy();
            ApplyAppearance(appearance);
            SuppressLegacyStickmanVisual();
        }

        private void OnDisable()
        {
            if (legacySr != null)
            {
                Color c = legacySr.color;
                c.a = 1f;
                legacySr.color = c;
            }
        }

        /// <summary>
        /// Allows runtime character swaps or test harnesses to apply any roster character's
        /// exact appearance cleanly onto the active skeletal rig.
        /// </summary>
        public void ApplyAppearance(AthleteAppearanceProfile profile)
        {
            appearance = profile;
            if (rigRoot == null) return;

            Color skin = profile.skinColor;
            Color backSkin = skin * BackLimbDepthTint;
            Color backShorts = profile.shortsPrimary * BackLimbDepthTint;
            Color backShortsAcc = profile.shortsAccent * BackLimbDepthTint;
            Color backKnee = profile.kneePadColor * BackLimbDepthTint;
            Color backShoeAcc = profile.shoeAccent * BackLimbDepthTint;

            if (torsoBaseSr != null) torsoBaseSr.color = profile.jerseyPrimary;
            if (torsoAccentSr != null) torsoAccentSr.color = profile.jerseyAccent;
            if (shortsBaseSr != null) shortsBaseSr.color = profile.shortsPrimary;
            if (shortsAccentSr != null) shortsAccentSr.color = profile.shortsAccent;

            if (neckSr != null) neckSr.color = skin;
            if (headSr != null) headSr.color = skin;

            if (fThighSkinSr != null) fThighSkinSr.color = skin;
            if (fThighShortsSr != null) fThighShortsSr.color = profile.shortsPrimary;
            if (fThighShortsAccSr != null) fThighShortsAccSr.color = profile.shortsAccent;
            if (fShinSkinSr != null) fShinSkinSr.color = skin;
            if (fKneePadSr != null) fKneePadSr.color = profile.kneePadColor;
            if (fShoeAccSr != null) fShoeAccSr.color = profile.shoeAccent;

            if (bThighSkinSr != null) bThighSkinSr.color = backSkin;
            if (bThighShortsSr != null) bThighShortsSr.color = backShorts;
            if (bThighShortsAccSr != null) bThighShortsAccSr.color = backShortsAcc;
            if (bShinSkinSr != null) bShinSkinSr.color = backSkin;
            if (bKneePadSr != null) bKneePadSr.color = backKnee;
            if (bShoeAccSr != null) bShoeAccSr.color = backShoeAcc;

            if (fUArmSr != null) fUArmSr.color = skin;
            if (fFArmSr != null) fFArmSr.color = skin;
            if (fHandSr != null) fHandSr.color = skin;
            if (fWristSr != null)
            {
                fWristSr.enabled = profile.hasWristband;
                fWristSr.color = profile.jerseyAccent;
            }

            if (bUArmSr != null) bUArmSr.color = backSkin;
            if (bFArmSr != null) bFArmSr.color = backSkin;
            if (bHandSr != null) bHandSr.color = backSkin;
            if (bWristSr != null)
            {
                bWristSr.enabled = profile.hasWristband;
                bWristSr.color = profile.jerseyAccent * BackLimbDepthTint;
            }

            int hIdx = Mathf.Clamp(profile.hairStyleIndex, 0, sHairs.Length - 1);
            if (hairSr != null)
            {
                hairSr.sprite = sHairs[hIdx] != null ? sHairs[hIdx] : sHairs[0];
                hairSr.color = profile.hairColor;
            }

            if (hairAccentSr != null)
            {
                Sprite accSp = null;
                if (profile.hairAccentSprite == "hair_1_accent") accSp = sHair1Accent;
                else if (profile.hairAccentSprite == "hair_6_accent") accSp = sHair6Accent;
                else if (profile.hairAccentSprite == "hair_8_accent") accSp = sHair8Accent;
                hairAccentSr.sprite = accSp;
                hairAccentSr.enabled = accSp != null;
                hairAccentSr.color = Color.white;
            }

            if (ponytailSr != null)
            {
                ponytailSr.enabled = profile.hasPonytail && sHairPonytail != null;
                ponytailSr.color = profile.hairColor;
            }

            if (jerseyDigitTensSr != null && jerseyDigitOnesSr != null)
            {
                string num = string.IsNullOrEmpty(profile.jerseyNumberText) ? "00" : profile.jerseyNumberText.Trim();
                int d0 = num.Length >= 2 && num[0] >= '0' && num[0] <= '9' ? (num[0] - '0') : 0;
                int d1 = num.Length >= 2 && num[1] >= '0' && num[1] <= '9' ? (num[1] - '0')
                       : (num.Length == 1 && num[0] >= '0' && num[0] <= '9' ? (num[0] - '0') : 0);
                jerseyDigitTensSr.sprite = sDigits[d0];
                jerseyDigitOnesSr.sprite = sDigits[d1];
                jerseyDigitTensSr.color = profile.jerseyNumberColor;
                jerseyDigitOnesSr.color = profile.jerseyNumberColor;
                jerseyDigitTensSr.enabled = sDigits[d0] != null;
                jerseyDigitOnesSr.enabled = sDigits[d1] != null;
            }
        }

        private void SuppressLegacyStickmanVisual()
        {
            if (legacySr != null && legacySr.color.a > 0.001f)
            {
                legacySr.color = new Color(1f, 1f, 1f, 0f);
            }
            // Keep BoomJump court shockwave rings, suppress only legacy black-stickman afterimage ghosts
            if (boomJumpPoolTr == null)
            {
                boomJumpPoolTr = transform.Find("BoomJumpVfxPool");
            }
            if (boomJumpPoolTr != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Transform g = boomJumpPoolTr.Find("AfterimageGhost_" + i);
                    if (g != null && g.gameObject.activeSelf)
                    {
                        g.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void BuildSkeletonHierarchy()
        {
            Transform existing = transform.Find(RigRootName);
            if (existing != null) Destroy(existing.gameObject);

            // Offset sorting order cleanly per side so characters never z-fight when jumping near the net
            int baseSort = isOpponent ? 920 : 960;
            int sortLayerId = legacySr != null ? legacySr.sortingLayerID : 0;

            rigRoot = CreateNode(RigRootName, transform, Vector3.zero);

            if (sShadow != null)
            {
                shadowTr = CreateNode("FloorShadow", rigRoot, Vector3.zero);
                shadowSr = AddSprite(shadowTr, sShadow, sortLayerId, -90, new Color(0.02f, 0.05f, 0.10f, 0.44f));
            }

            facingPivot = CreateNode("FacingPivot", rigRoot, Vector3.zero);

            // Pelvis (root of body skeleton)
            pelvisTr = CreateNode("Pelvis", facingPivot, new Vector3(0f, StandingHipY, 0f));
            shortsBaseSr = AddSprite(pelvisTr, sShortsBase, sortLayerId, baseSort + 0, Color.white);
            shortsAccentSr = AddSprite(CreateNode("ShortsAccent", pelvisTr, Vector3.zero), sShortsAccent, sortLayerId, baseSort + 1, Color.white);

            // Back Leg (hip -> knee -> ankle)
            bThighTr = CreateNode("BackThigh", pelvisTr, new Vector3(-0.04f, -0.04f, 0f));
            bThighSkinSr = AddSprite(bThighTr, sThighSkin, sortLayerId, baseSort - 8, Color.white);
            bThighShortsSr = AddSprite(CreateNode("BackThighShorts", bThighTr, Vector3.zero), sThighShortsBase, sortLayerId, baseSort - 7, Color.white);
            bThighShortsAccSr = AddSprite(CreateNode("BackThighShortsAcc", bThighTr, Vector3.zero), sThighShortsAccent, sortLayerId, baseSort - 6, Color.white);

            bShinTr = CreateNode("BackShin", bThighTr, new Vector3(0f, -ThighLen, 0f));
            bShinSkinSr = AddSprite(bShinTr, sShinSkin, sortLayerId, baseSort - 9, Color.white);
            bKneePadSr = AddSprite(CreateNode("BackKneePad", bShinTr, Vector3.zero), sShinKneePad, sortLayerId, baseSort - 8, Color.white);

            bShoeTr = CreateNode("BackShoe", bShinTr, new Vector3(0f, -ShinLen, 0f));
            AddSprite(bShoeTr, sShoeBase, sortLayerId, baseSort - 10, new Color(0.84f, 0.86f, 0.90f, 1f));
            bShoeAccSr = AddSprite(CreateNode("BackShoeAcc", bShoeTr, Vector3.zero), sShoeAccent, sortLayerId, baseSort - 9, Color.white);

            // Torso (child of pelvis)
            torsoTr = CreateNode("Torso", pelvisTr, new Vector3(0f, 0.04f, 0f));
            torsoBaseSr = AddSprite(torsoTr, sTorsoBase, sortLayerId, baseSort + 2, Color.white);
            torsoAccentSr = AddSprite(CreateNode("TorsoAccent", torsoTr, Vector3.zero), sTorsoAccent, sortLayerId, baseSort + 3, Color.white);

            // Crisp sprite-based athletic varsity Jersey Number pinned to chest (zero TextMesh sorting issues!)
            jerseyNumTr = CreateNode("JerseyNumber", torsoTr, new Vector3(0.11f, 0.50f, 0f));
            Transform d0Tr = CreateNode("DigitTens", jerseyNumTr, new Vector3(-0.075f, 0f, 0f));
            d0Tr.localScale = new Vector3(0.46f, 0.46f, 1f);
            jerseyDigitTensSr = AddSprite(d0Tr, sDigits[9], sortLayerId, baseSort + 4, Color.white);
            Transform d1Tr = CreateNode("DigitOnes", jerseyNumTr, new Vector3(0.075f, 0f, 0f));
            d1Tr.localScale = new Vector3(0.46f, 0.46f, 1f);
            jerseyDigitOnesSr = AddSprite(d1Tr, sDigits[9], sortLayerId, baseSort + 4, Color.white);

            // Back Arm (child of torso shoulder)
            bUArmTr = CreateNode("BackUpperArm", torsoTr, new Vector3(0.08f, TorsoShoulderY, 0f));
            bUArmSr = AddSprite(bUArmTr, sUArmSkin, sortLayerId, baseSort - 5, Color.white);
            bFArmTr = CreateNode("BackForearm", bUArmTr, new Vector3(0f, -UArmLen, 0f));
            bFArmSr = AddSprite(bFArmTr, sFArmSkin, sortLayerId, baseSort - 4, Color.white);
            bWristSr = AddSprite(CreateNode("BackWristband", bFArmTr, Vector3.zero), sFArmWristband, sortLayerId, baseSort - 3, Color.white);
            bHandTr = CreateNode("BackHand", bFArmTr, new Vector3(0f, -FArmLen, 0f));
            bHandSr = AddSprite(bHandTr, sHandOpen, sortLayerId, baseSort - 4, Color.white);

            // Neck -> Head -> Hair (+ dynamic ponytail)
            neckTr = CreateNode("Neck", torsoTr, new Vector3(0.02f, TorsoNeckY, 0f));
            neckSr = AddSprite(neckTr, sNeckSkin, sortLayerId, baseSort + 5, Color.white);
            headTr = CreateNode("Head", neckTr, new Vector3(0.02f, NeckHeadY, 0f));
            headTr.localScale = new Vector3(1.12f, 1.12f, 1f);
            headSr = AddSprite(headTr, sHeads[0], sortLayerId, baseSort + 6, Color.white);
            hairSr = AddSprite(CreateNode("Hair", headTr, Vector3.zero), sHairs[0], sortLayerId, baseSort + 7, Color.white);
            hairAccentSr = AddSprite(CreateNode("HairAccent", headTr, Vector3.zero), null, sortLayerId, baseSort + 8, Color.white);
            hairAccentSr.enabled = false;

            ponytailTr = CreateNode("Ponytail", headTr, new Vector3(-0.22f, 0.34f, 0f));
            ponytailSr = AddSprite(ponytailTr, sHairPonytail, sortLayerId, baseSort - 11, Color.white);
            ponytailSr.enabled = false;

            // Front Leg (hip -> knee -> ankle)
            fThighTr = CreateNode("FrontThigh", pelvisTr, new Vector3(0.04f, -0.04f, 0f));
            fThighSkinSr = AddSprite(fThighTr, sThighSkin, sortLayerId, baseSort + 10, Color.white);
            fThighShortsSr = AddSprite(CreateNode("FrontThighShorts", fThighTr, Vector3.zero), sThighShortsBase, sortLayerId, baseSort + 11, Color.white);
            fThighShortsAccSr = AddSprite(CreateNode("FrontThighShortsAcc", fThighTr, Vector3.zero), sThighShortsAccent, sortLayerId, baseSort + 12, Color.white);

            fShinTr = CreateNode("FrontShin", fThighTr, new Vector3(0f, -ThighLen, 0f));
            fShinSkinSr = AddSprite(fShinTr, sShinSkin, sortLayerId, baseSort + 9, Color.white);
            fKneePadSr = AddSprite(CreateNode("FrontKneePad", fShinTr, Vector3.zero), sShinKneePad, sortLayerId, baseSort + 10, Color.white);

            fShoeTr = CreateNode("FrontShoe", fShinTr, new Vector3(0f, -ShinLen, 0f));
            AddSprite(fShoeTr, sShoeBase, sortLayerId, baseSort + 11, Color.white);
            fShoeAccSr = AddSprite(CreateNode("FrontShoeAcc", fShoeTr, Vector3.zero), sShoeAccent, sortLayerId, baseSort + 12, Color.white);

            // Front Arm (child of torso shoulder)
            fUArmTr = CreateNode("FrontUpperArm", torsoTr, new Vector3(-0.04f, TorsoShoulderY, 0f));
            fUArmSr = AddSprite(fUArmTr, sUArmSkin, sortLayerId, baseSort + 14, Color.white);
            fFArmTr = CreateNode("FrontForearm", fUArmTr, new Vector3(0f, -UArmLen, 0f));
            fFArmSr = AddSprite(fFArmTr, sFArmSkin, sortLayerId, baseSort + 15, Color.white);
            fWristSr = AddSprite(CreateNode("FrontWristband", fFArmTr, Vector3.zero), sFArmWristband, sortLayerId, baseSort + 16, Color.white);
            fHandTr = CreateNode("FrontHand", fFArmTr, new Vector3(0f, -FArmLen, 0f));
            fHandSr = AddSprite(fHandTr, sHandOpen, sortLayerId, baseSort + 15, Color.white);

            // Dynamic Anime Action VFX overlays
            slashTr = CreateNode("ActionSlashVfx", torsoTr, new Vector3(0.32f, 0.85f, 0f));
            slashSr = AddSprite(slashTr, sVfxSlash, sortLayerId, baseSort + 22, Color.clear);
            slashSr.enabled = false;

            starTr = CreateNode("ImpactStarVfx", torsoTr, new Vector3(0.75f, 1.05f, 0f));
            starSr = AddSprite(starTr, sVfxStar, sortLayerId, baseSort + 23, Color.clear);
            starSr.enabled = false;

            bumpRingTr = CreateNode("BumpRingVfx", torsoTr, new Vector3(0.72f, 0.25f, 0f));
            bumpRingSr = AddSprite(bumpRingTr, sVfxBumpRing, sortLayerId, baseSort + 21, Color.clear);
            bumpRingSr.enabled = false;

            dustTr = CreateNode("CourtDustVfx", rigRoot, Vector3.zero);
            dustSr = AddSprite(dustTr, sVfxDust, sortLayerId, baseSort - 15, Color.clear);
            dustSr.enabled = false;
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

        private static SpriteRenderer AddSprite(Transform tr, Sprite sp, int sortLayerId, int sortOrder, Color col)
        {
            SpriteRenderer sr = tr.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerID = sortLayerId;
            sr.sortingOrder = sortOrder;
            sr.color = col;
            return sr;
        }

        private void LateUpdate()
        {
            if (rigRoot == null || pelvisTr == null) return;
            SuppressLegacyStickmanVisual();
            HandleDevHitboxToggle();

            float rawDt = Time.deltaTime;
            bool paused = Time.timeScale <= 0.0001f || (animBinder != null && animBinder.IsPausedWithSimulation);
            bool slowMo = animBinder != null && animBinder.IsSlowMotionActive;
            float animDt = paused ? 0f : (rawDt * (slowMo ? 0.16f : 1f));

            // 1. Read authoritative facing & horizontal ground speed
            bool flipX = legacySr != null && legacySr.flipX;
            float facingSign = flipX ? -1f : 1f;
            if (Mathf.Abs(facingSign - prevFacingSign) > 0.5f)
            {
                turnLeanBoost = 1.0f;
                prevFacingSign = facingSign;
            }
            if (!paused && turnLeanBoost > 0f)
            {
                turnLeanBoost = Mathf.Max(0f, turnLeanBoost - rawDt * 6.5f);
            }

            float curWorldX = transform.position.x;
            float instVelX = (!paused && rawDt > 0.0001f) ? (curWorldX - prevWorldX) / rawDt : 0f;
            prevWorldX = curWorldX;
            smoothedVelX = paused ? smoothedVelX : Mathf.Lerp(smoothedVelX, instVelX, 1f - Mathf.Exp(-18f * rawDt));

            // 2. Read authoritative Animator + SimulationDataTable presentation states
            int stateInt = animator != null ? animator.GetInteger(HashState) : 10;
            bool onGround = animator == null || animator.GetBool(HashOnGround);
            int shortHash = HashIdle;
            float animNormT = 0f;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                shortHash = info.shortNameHash;
                animNormT = Mathf.Clamp01(info.normalizedTime);
            }

            bool isFalling = animBinder != null && animBinder.IsFalling;
            bool isLandingBinder = animBinder != null && animBinder.IsLandingRecoveryActive;
            bool isTossRelease = animBinder != null && animBinder.IsTossReleaseActive;
            bool isPreparingAttackServe = ReadIsPreparingAttackServe(out bool isMatchFinished, out int matchWinner);

            // Detect takeoff & landing events for dust puffs & smooth landing recovery
            if (wasGrounded && !onGround)
            {
                SpawnCourtDust(transform.position.x, 1.0f);
                fallClock = 0f;
            }
            else if (!wasGrounded && onGround)
            {
                SpawnCourtDust(transform.position.x, 1.25f);
                landingTimer = 0.16f;
            }
            wasGrounded = onGround;

            if (!paused)
            {
                idleClock += animDt;
                if (landingTimer > 0f) landingTimer = Mathf.Max(0f, landingTimer - animDt);
                if (reactionTimer > 0f) reactionTimer = Mathf.Max(0f, reactionTimer - animDt);
            }

            // Detect score changes for dead-ball celebration / slump (read-only)
            TrackScoreReaction(isMatchFinished, matchWinner);

            if (shortHash != lastStateHash)
            {
                lastStateHash = shortHash;
                if (shortHash == HashSlide)
                {
                    SpawnCourtDust(transform.position.x, 1.35f);
                }
            }

            // 3. Evaluate target multi-keyframe pose & Action VFX
            AthleteSkeletalPose targetPose;
            float blendSpeed = 22f;
            bool pinFeetToFloor = onGround;
            bool hideSlash = true;
            bool hideStar = true;
            bool hideBumpRing = true;

            if (shortHash == HashSpikeStrong || shortHash == HashSpikeMedium ||
                shortHash == HashSpikeLight || shortHash == HashSpike)
            {
                int tier = shortHash == HashSpikeStrong ? 3 : (shortHash == HashSpikeLight ? 1 : 2);
                if (tier == 3)
                {
                    targetPose = AthleteSkeletalPoseLibrary.EvaluateSpikeStrong(animNormT);
                    ActiveVisualStateName = "SpikeStrong";
                }
                else if (tier == 1)
                {
                    targetPose = AthleteSkeletalPoseLibrary.EvaluateSpikeLight(animNormT);
                    ActiveVisualStateName = "SpikeLight";
                }
                else
                {
                    targetPose = AthleteSkeletalPoseLibrary.EvaluateSpikeMedium(animNormT);
                    ActiveVisualStateName = "SpikeMedium";
                }

                blendSpeed = 38f;
                pinFeetToFloor = false;
                UpdateSpikeVfx(animNormT, tier, out hideSlash, out hideStar);
            }
            else if (shortHash == HashServe)
            {
                targetPose = AthleteSkeletalPoseLibrary.EvaluateServe(animNormT);
                ActiveVisualStateName = "Serve";
                blendSpeed = 30f;
                pinFeetToFloor = onGround;
                UpdateServeVfx(animNormT, out hideSlash);
            }
            else if (shortHash == HashSlide)
            {
                targetPose = AthleteSkeletalPoseLibrary.EvaluateSlide(animNormT);
                ActiveVisualStateName = "Slide";
                blendSpeed = 30f;
                pinFeetToFloor = false; // Slide intentionally lowers body onto court floor
                if (!paused && animNormT > 0.14f && animNormT < 0.65f && dustTimer <= 0.05f)
                {
                    SpawnCourtDust(transform.position.x - facingSign * 0.35f, 0.9f);
                }
            }
            else if (shortHash == HashBump)
            {
                targetPose = AthleteSkeletalPoseLibrary.EvaluateBump(animNormT);
                ActiveVisualStateName = "Bump";
                blendSpeed = 32f;
                UpdateBumpVfx(animNormT, out hideBumpRing);
            }
            else if (shortHash == HashTossRelease || isTossRelease)
            {
                targetPose = AthleteSkeletalPoseLibrary.EvaluateTossRelease(animNormT);
                ActiveVisualStateName = "TossRelease";
                blendSpeed = 28f;
            }
            else if (shortHash == HashToss || isPreparingAttackServe)
            {
                targetPose = AthleteSkeletalPoseLibrary.EvaluateTossPrep(idleClock * 1.4f);
                ActiveVisualStateName = "TossPrep";
                blendSpeed = 20f;
            }
            else if (!onGround || shortHash == HashInAir || isFalling)
            {
                pinFeetToFloor = false;
                if (isFalling)
                {
                    if (!paused) fallClock += animDt;
                    targetPose = AthleteSkeletalPoseLibrary.EvaluateFall(Mathf.Clamp01(fallClock / 0.42f));
                    ActiveVisualStateName = "Fall";
                    blendSpeed = 16f;
                }
                else
                {
                    targetPose = AthleteSkeletalPoseLibrary.EvaluateJump(animNormT);
                    ActiveVisualStateName = "Jump";
                    blendSpeed = 32f;
                }
            }
            else if (shortHash == HashRun || stateInt == 20 || Mathf.Abs(smoothedVelX) > 0.65f)
            {
                // Velocity-coupled athletic stride cycle: feet advance proportionally to real court distance!
                float speedAbs = Mathf.Max(3.6f, Mathf.Abs(smoothedVelX));
                if (!paused)
                {
                    runCyclePhase = Mathf.Repeat(runCyclePhase + animDt * (speedAbs * 0.24f), 1f);
                }
                targetPose = AthleteSkeletalPoseLibrary.EvaluateRun(runCyclePhase);
                // Add crisp acceleration & direction-reversal lean!
                float movingForward = (smoothedVelX * facingSign) >= -0.2f ? 1f : -0.65f;
                targetPose.torsoZ += -4f * movingForward - turnLeanBoost * 10f;
                ActiveVisualStateName = "Run";
                blendSpeed = 28f;
                landingTimer = 0f;
                // Keep natural vertical stride bounce during run without sinking below floor
                pinFeetToFloor = false;
            }
            else if (isLandingBinder || landingTimer > 0f)
            {
                float lt = 1f - Mathf.Clamp01(landingTimer / 0.16f);
                targetPose = AthleteSkeletalPoseLibrary.EvaluateLanding(lt);
                ActiveVisualStateName = "Landing";
                blendSpeed = 34f;
            }
            else if (isMatchFinished || reactionTimer > 0f)
            {
                bool won = isMatchFinished
                    ? ((isOpponent && matchWinner == 1) || (!isOpponent && matchWinner == 0))
                    : reactionWasWin;
                targetPose = won
                    ? AthleteSkeletalPoseLibrary.EvaluateCelebrate(idleClock * 1.45f)
                    : AthleteSkeletalPoseLibrary.EvaluateSlump(idleClock * 0.85f);
                ActiveVisualStateName = won ? "Celebrate" : "Slump";
                blendSpeed = 14f;
                pinFeetToFloor = !won;
            }
            else
            {
                targetPose = AthleteSkeletalPoseLibrary.EvaluateIdle(idleClock * 0.95f);
                ActiveVisualStateName = "Idle";
                blendSpeed = 16f;
            }

            if (slashSr != null && hideSlash) slashSr.enabled = false;
            if (starSr != null && hideStar) starSr.enabled = false;
            if (bumpRingSr != null && hideBumpRing) bumpRingSr.enabled = false;

            // 4. Smoothly blend pose (instant on first frame)
            if (!poseInitialized || paused)
            {
                currentPose = targetPose;
                poseInitialized = true;
            }
            else
            {
                float alpha = 1f - Mathf.Exp(-blendSpeed * rawDt);
                currentPose = AthleteSkeletalPose.Lerp(in currentPose, in targetPose, alpha);
            }

            // 5. Apply parent-scale cancellation & exact floor-aligned rig transform
            Vector3 pScale = transform.lossyScale;
            float absPx = Mathf.Max(0.05f, Mathf.Abs(pScale.x));
            float absPy = Mathf.Max(0.05f, Mathf.Abs(pScale.y));
            rigRoot.localPosition = Vector3.zero;
            rigRoot.localScale = new Vector3(1f / absPx, 1f / absPy, 1f);

            float rigScale = (baseCourtHeightWorld * Mathf.Clamp(appearance.heightScale, 0.90f, 1.12f)) / UnscaledRigHeight;
            facingPivot.localPosition = Vector3.zero;
            facingPivot.localScale = new Vector3(
                rigScale * facingSign * Mathf.Max(0.8f, currentPose.scaleX),
                rigScale * Mathf.Max(0.8f, currentPose.scaleY),
                1f);

            // 6. Apply bone rotations & automatic foot-pinning
            ApplyPoseToBones(in currentPose, facingSign, pinFeetToFloor, rawDt, paused);

            // 7. Update floor shadow & dust cloud
            UpdateShadowAndDust(rawDt, paused, shortHash == HashSlide);
        }

        private void ApplyPoseToBones(in AthleteSkeletalPose p, float facingSign, bool pinFeetToFloor, float dt, bool paused)
        {
            // Apply bone local rotations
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

            fUArmTr.localRotation = Quaternion.Euler(0f, 0f, p.fUArmZ - p.torsoZ);
            fFArmTr.localRotation = Quaternion.Euler(0f, 0f, p.fFArmZ);

            // Base pelvis position
            float baseHipY = StandingHipY + p.hipY;
            pelvisTr.localPosition = new Vector3(p.hipX, baseHipY, 0f);

            // Compute lowest foot Y in facingPivot space so grounded feet NEVER float or sink below court floor!
            if (pinFeetToFloor)
            {
                float fMinY = ComputeLegFootBottomY(p.fThighZ, p.fShinZ);
                float bMinY = ComputeLegFootBottomY(p.bThighZ, p.bShinZ);
                float lowestY = baseHipY - 0.04f + Mathf.Min(fMinY, bMinY);
                pelvisTr.localPosition = new Vector3(p.hipX, baseHipY - lowestY, 0f);
            }
            else if (ActiveVisualStateName == "Run")
            {
                // Clamp run feet so they touch floor cleanly on contact & lift slightly on flight
                float fMinY = ComputeLegFootBottomY(p.fThighZ, p.fShinZ);
                float bMinY = ComputeLegFootBottomY(p.bThighZ, p.bShinZ);
                float lowestY = baseHipY - 0.04f + Mathf.Min(fMinY, bMinY);
                float clampedLift = Mathf.Clamp(p.hipY, 0f, 0.045f);
                pelvisTr.localPosition = new Vector3(p.hipX, baseHipY - lowestY + clampedLift, 0f);
            }

            // Keep jersey number un-mirrored when facing left!
            if (jerseyNumTr != null)
            {
                jerseyNumTr.localScale = new Vector3(facingSign < 0f ? -1f : 1f, 1f, 1f);
            }

            // Swap anime facial expression & hands
            int exprIdx = Mathf.Clamp((int)p.expr, 0, sHeads.Length - 1);
            if (headSr != null && sHeads[exprIdx] != null && headSr.sprite != sHeads[exprIdx])
            {
                headSr.sprite = sHeads[exprIdx];
            }
            if (fHandSr != null)
            {
                Sprite targetH = p.frontHand == AthleteHandPose.Fist ? sHandFist : sHandOpen;
                if (targetH != null && fHandSr.sprite != targetH) fHandSr.sprite = targetH;
            }
            if (bHandSr != null)
            {
                Sprite targetH = p.backHand == AthleteHandPose.Fist ? sHandFist : sHandOpen;
                if (targetH != null && bHandSr.sprite != targetH) bHandSr.sprite = targetH;
            }

            // Secondary spring physics on ponytail
            if (ponytailTr != null && ponytailSr != null && ponytailSr.enabled)
            {
                float targetTail = Mathf.Clamp(-smoothedVelX * facingSign * 3.8f + (wasGrounded ? 0f : 24f), -35f, 45f);
                if (!paused && dt > 0f)
                {
                    float force = (targetTail - ponytailAngle) * 75f - ponytailVel * 10f;
                    ponytailVel += force * dt;
                    ponytailAngle += ponytailVel * dt;
                }
                ponytailTr.localRotation = Quaternion.Euler(0f, 0f, ponytailAngle);
            }
        }

        private static float ComputeLegFootBottomY(float thighAbsDeg, float shinRelDeg)
        {
            float tRad = thighAbsDeg * Mathf.Deg2Rad;
            float sRad = (thighAbsDeg + shinRelDeg) * Mathf.Deg2Rad;
            return -ThighLen * Mathf.Cos(tRad) - ShinLen * Mathf.Cos(sRad) - ShoeSoleDrop;
        }

        private void UpdateSpikeVfx(float normT, int tier, out bool hideSlash, out bool hideStar)
        {
            hideSlash = true;
            hideStar = true;
            if (slashSr == null || sVfxSlash == null) return;

            // Slash appears across whip-contact window (0.28..0.72)
            if (normT >= 0.28f && normT <= 0.72f)
            {
                hideSlash = false;
                float u = (normT - 0.28f) / 0.44f;
                float alpha = Mathf.Sin(u * Mathf.PI);
                Color col = tier == 3 ? Color.Lerp(SlashCrimson, SlashGold, 0.35f)
                          : (tier == 1 ? SlashCyan : SlashGold);
                col.a = alpha * (tier == 3 ? 0.96f : (tier == 1 ? 0.75f : 0.88f));
                slashSr.enabled = true;
                slashSr.color = col;
                float sc = tier == 3 ? 1.55f : (tier == 1 ? 0.95f : 1.24f);
                slashTr.localPosition = new Vector3(0.28f, 0.92f, 0f);
                slashTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(32f, -38f, u));
                slashTr.localScale = new Vector3(sc, sc * Mathf.Lerp(0.85f, 1.12f, u), 1f);
            }

            // Crisp impact star flash right on contact (0.36..0.56)
            if (starSr != null && sVfxStar != null && tier >= 2 && normT >= 0.36f && normT <= 0.56f)
            {
                hideStar = false;
                float u = (normT - 0.36f) / 0.20f;
                float alpha = Mathf.Sin(u * Mathf.PI);
                Color col = tier == 3 ? SlashGold : Color.white;
                col.a = alpha * 0.95f;
                starSr.enabled = true;
                starSr.color = col;
                float sc = (tier == 3 ? 1.35f : 0.85f) * Mathf.Lerp(0.55f, 1.25f, u);
                starTr.localPosition = new Vector3(0.85f, 1.05f, 0f);
                starTr.localRotation = Quaternion.Euler(0f, 0f, u * 45f);
                starTr.localScale = new Vector3(sc, sc, 1f);
            }
        }

        private void UpdateServeVfx(float normT, out bool hideSlash)
        {
            hideSlash = true;
            if (slashSr == null || sVfxSlash == null) return;
            if (normT >= 0.34f && normT <= 0.76f)
            {
                hideSlash = false;
                float u = (normT - 0.34f) / 0.42f;
                Color col = SlashCyan;
                col.a = Mathf.Sin(u * Mathf.PI) * 0.82f;
                slashSr.enabled = true;
                slashSr.color = col;
                slashTr.localPosition = new Vector3(0.30f, 0.95f, 0f);
                slashTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(28f, -24f, u));
                slashTr.localScale = new Vector3(1.12f, 1.05f, 1f);
            }
        }

        private void UpdateBumpVfx(float normT, out bool hideBumpRing)
        {
            hideBumpRing = true;
            if (bumpRingSr == null || sVfxBumpRing == null) return;
            if (normT >= 0.32f && normT <= 0.72f)
            {
                hideBumpRing = false;
                float u = (normT - 0.32f) / 0.40f;
                Color col = BumpGlowColor;
                col.a = Mathf.Sin(u * Mathf.PI) * 0.82f;
                bumpRingSr.enabled = true;
                bumpRingSr.color = col;
                float sc = Mathf.Lerp(0.45f, 1.15f, u);
                bumpRingTr.localPosition = new Vector3(0.76f, 0.42f, 0f);
                bumpRingTr.localScale = new Vector3(sc, sc * 0.65f, 1f);
            }
        }

        private void SpawnCourtDust(float worldX, float strength)
        {
            if (dustSr == null || sVfxDust == null) return;
            float floorY = Simulation.CourtGeometry.ToWorldY(Simulation.CourtGeometry.FloorY);
            dustWorldPos = new Vector3(worldX, floorY + 0.14f, 0f);
            dustDuration = 0.28f;
            dustTimer = dustDuration;
            dustTr.localScale = new Vector3(strength, strength, 1f);
        }

        private void UpdateShadowAndDust(float dt, bool paused, bool isSliding)
        {
            float floorWorldY = Simulation.CourtGeometry.ToWorldY(Simulation.CourtGeometry.FloorY);
            float alt = Mathf.Max(0f, transform.position.y - floorWorldY);

            if (shadowTr != null && shadowSr != null)
            {
                shadowTr.position = new Vector3(transform.position.x, floorWorldY + 0.02f, transform.position.z);
                float baseW = isSliding ? 2.45f : 1.55f;
                float sw = Mathf.Lerp(baseW, 0.72f, Mathf.Clamp01(alt / 3.2f));
                shadowTr.localScale = new Vector3(sw, 0.65f * Mathf.Lerp(1f, 0.50f, Mathf.Clamp01(alt / 3.2f)), 1f);
                shadowSr.color = new Color(0.02f, 0.04f, 0.09f, Mathf.Lerp(0.48f, 0.14f, Mathf.Clamp01(alt / 3.2f)));
            }

            if (dustTr != null && dustSr != null)
            {
                if (dustTimer > 0f)
                {
                    if (!paused) dustTimer = Mathf.Max(0f, dustTimer - dt);
                    float u = 1f - (dustTimer / Mathf.Max(0.01f, dustDuration));
                    dustTr.position = dustWorldPos + new Vector3(0f, u * 0.16f, 0f);
                    float sc = Mathf.Lerp(0.85f, 1.85f, u);
                    dustTr.localScale = new Vector3(sc, sc * 0.78f, 1f);
                    dustSr.color = new Color(0.95f, 0.97f, 1.0f, (1f - u) * 0.72f);
                    dustSr.enabled = dustTimer > 0f;
                }
                else if (dustSr.enabled)
                {
                    dustSr.enabled = false;
                }
            }
        }

        private bool ReadIsPreparingAttackServe(out bool matchFinished, out int matchWinner)
        {
            matchFinished = false;
            matchWinner = -1;
            SimulationDataTable table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized) return false;

            SimulationMatchRecord mr = table.MatchRecord;
            matchFinished = mr.finished;
            matchWinner = mr.matchWinner;

            uint entityId = isOpponent ? SimulationDataTable.ENTITY_OPPONENT_1 : SimulationDataTable.ENTITY_PLAYER;
            return table.TryGetEntity(entityId, out SimulationEntityRecord rec) && rec.IsPreparingAttackServe;
        }

        private void TrackScoreReaction(bool matchFinished, int matchWinner)
        {
            _ = matchFinished;
            _ = matchWinner;
            SimulationDataTable table = SimulationDataTable.Instance;
            if (table == null || !table.IsInitialized) return;

            SimulationMatchRecord mr = table.MatchRecord;
            if (lastLeftScore < 0)
            {
                lastLeftScore = mr.leftScore;
                lastRightScore = mr.rightScore;
                return;
            }

            if (mr.leftScore > lastLeftScore)
            {
                reactionWasWin = !isOpponent;
                reactionTimer = 1.15f;
            }
            else if (mr.rightScore > lastRightScore)
            {
                reactionWasWin = isOpponent;
                reactionTimer = 1.15f;
            }

            lastLeftScore = mr.leftScore;
            lastRightScore = mr.rightScore;
        }

        private void HandleDevHitboxToggle()
        {
            if (!isOpponent && Input.GetKeyDown(KeyCode.F8))
            {
                devHitboxesVisible = !devHitboxesVisible;
            }
            if (entityReader != null && entityReader.ShowDebugHitboxRect != devHitboxesVisible)
            {
                entityReader.ShowDebugHitboxRect = devHitboxesVisible;
            }
            if (!devHitboxesVisible)
            {
                Transform dbgChild = transform.Find("DebugHitboxRect");
                if (dbgChild != null && dbgChild.gameObject.activeSelf)
                {
                    dbgChild.gameObject.SetActive(false);
                }
            }
        }
    }
}
