using System;
using Presentation.Character;
using Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Presentation.Character
{
    /// <summary>
    /// Presentation-only Hybrid Anime-Sport Athlete Renderer.
    /// Drives crisp, cohesive full-body cel-shaded key-pose sprites (Idle, Run, Jump/Block,
    /// Bump/Receive, Spike/Serve, Slide/Dive) synchronized strictly to the existing Animator
    /// & CharacterAnimationBinder contract, enriched with smooth procedural secondary motion
    /// (breathing bounce, run stride bob & forward lean, jump stretch, landing squash,
    /// contact shadow scaling, and spike impact punch).
    ///
    /// Contract guarantees:
    /// - NEVER modifies SimulationEntityReader, Animator parameters, or state short-name hashes.
    /// - Leaves legacy SpriteRenderer enabled with its sprite intact (alpha = 0) so bounds
    ///   & P03 acceptance tests stay 100% intact.
    /// - Zero per-frame heap allocations during gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(150)]
    public sealed class AthleteRigVisualController : MonoBehaviour
    {
        private const string ActionPosesFolder = "Overhaul/ActionPoses/";
        private const string RigRootName = "SolarCourtAthleteRig";

        // Hashes matching KnightAnim.controller (read-only consumption)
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

        // Shared loaded sprites
        private static Sprite sPIdle, sPRun, sPJump, sPSpike, sPBump, sPSlide;
        private static Sprite sRIdle, sRRun, sRJump, sRBump;
        private static Sprite sShadow;
        private static bool sLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sLoaded = false;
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
            EnsureSpritesLoaded();
            if (sPIdle == null) return;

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

        private static void EnsureSpritesLoaded()
        {
            if (sLoaded && sPIdle != null) return;
            sLoaded = true;
            sPIdle = Resources.Load<Sprite>(ActionPosesFolder + "p_idle");
            sPRun = Resources.Load<Sprite>(ActionPosesFolder + "p_run");
            sPJump = Resources.Load<Sprite>(ActionPosesFolder + "p_jump");
            sPSpike = Resources.Load<Sprite>(ActionPosesFolder + "p_spike");
            sPBump = Resources.Load<Sprite>(ActionPosesFolder + "p_bump");
            sPSlide = Resources.Load<Sprite>(ActionPosesFolder + "p_slide");

            sRIdle = Resources.Load<Sprite>(ActionPosesFolder + "r_idle");
            sRRun = Resources.Load<Sprite>(ActionPosesFolder + "r_run");
            sRJump = Resources.Load<Sprite>(ActionPosesFolder + "r_jump");
            sRBump = Resources.Load<Sprite>(ActionPosesFolder + "r_bump");

            sShadow = Resources.Load<Sprite>("Overhaul/RigParts/part_shadow");
        }

        [Header("Scale Tuning")]
        [SerializeField] private float playerVisualHeightWorld = 2.38f;
        [SerializeField] private float opponentVisualHeightWorld = 2.28f;

        private CharacterView characterView;
        private CharacterAnimationBinder animBinder;
        private SimulationEntityReader entityReader;
        private SpriteRenderer legacySr;
        private Animator animator;
        private static bool devHitboxesVisible;

        private Transform rigRoot;
        private Transform poseTr;
        private Transform shadowTr;
        private SpriteRenderer poseSr;
        private SpriteRenderer shadowSr;

        private bool isOpponent;
        private float animClock;
        private float lastFootY;
        private Vector3 curScale = Vector3.one;
        private float curTiltZ;
        private float curBobY;
        private Sprite activeSprite;
        private int lastStateHash;
        private float statePunchTimer;

        private void Awake()
        {
            characterView = GetComponent<CharacterView>();
            animBinder = GetComponent<CharacterAnimationBinder>();
            entityReader = GetComponent<SimulationEntityReader>();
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

            EnsureSpritesLoaded();
            if (sPIdle == null)
            {
                enabled = false;
                return;
            }

            BuildVisualHierarchy();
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

        private void SuppressLegacyStickmanVisual()
        {
            if (legacySr != null)
            {
                legacySr.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        private void BuildVisualHierarchy()
        {
            Transform existing = transform.Find(RigRootName);
            if (existing != null) Destroy(existing.gameObject);

            int baseSort = legacySr != null ? legacySr.sortingOrder : (isOpponent ? 998 : 999);

            var rootGo = new GameObject(RigRootName);
            rootGo.layer = gameObject.layer;
            rigRoot = rootGo.transform;
            rigRoot.SetParent(transform, false);
            rigRoot.localPosition = Vector3.zero;
            rigRoot.localRotation = Quaternion.identity;

            if (sShadow != null)
            {
                var shGo = new GameObject("AthleteFloorShadow");
                shGo.layer = gameObject.layer;
                shadowTr = shGo.transform;
                shadowTr.SetParent(rigRoot, false);
                shadowSr = shGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = sShadow;
                shadowSr.sortingOrder = -90;
                shadowSr.color = new Color(0.02f, 0.04f, 0.08f, 0.44f);
            }

            var pGo = new GameObject("AthleteAnimePose");
            pGo.layer = gameObject.layer;
            poseTr = pGo.transform;
            poseTr.SetParent(rigRoot, false);
            poseSr = pGo.AddComponent<SpriteRenderer>();
            poseSr.sortingOrder = baseSort;
            activeSprite = isOpponent ? (sRIdle ?? sPIdle) : sPIdle;
            poseSr.sprite = activeSprite;
            poseSr.color = Color.white;
        }

        private void LateUpdate()
        {
            if (rigRoot == null || poseSr == null) return;
            SuppressLegacyStickmanVisual();

            // F8 toggles dev hitboxes cleanly without modifying protected SimulationEntityReader.cs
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

            float dt = Time.deltaTime;
            bool slowMo = animBinder != null && animBinder.IsSlowMotionActive;
            if (Time.timeScale > 0.0001f)
            {
                animClock += dt * (slowMo ? 0.25f : 1f);
                if (statePunchTimer > 0f) statePunchTimer = Mathf.Max(0f, statePunchTimer - dt);
            }

            // Compute facing direction from legacy SpriteRenderer (driven by CharacterDirectionConsumer)
            bool flipX = legacySr != null && legacySr.flipX;
            float facingSign = flipX ? -1f : 1f;

            // Read authoritative Animator state
            int stateInt = animator != null ? animator.GetInteger(HashState) : 10;
            bool onGround = animator == null || animator.GetBool(HashOnGround);
            int shortHash = HashIdle;
            float normT = 0f;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                shortHash = info.shortNameHash;
                normT = Mathf.Repeat(info.normalizedTime, 1f);
            }

            if (shortHash != lastStateHash)
            {
                lastStateHash = shortHash;
                statePunchTimer = 0.14f;
            }

            bool isFalling = animBinder != null && animBinder.IsFalling;
            bool isLanding = animBinder != null && animBinder.IsLandingRecoveryActive;
            bool isTossRelease = animBinder != null && animBinder.IsTossReleaseActive;

            // Choose cohesive anime key-pose sprite & procedural secondary motion
            Sprite desiredSprite;
            float targetTiltZ = 0f;
            float targetBobY = 0f;
            float targetSx = 1f;
            float targetSy = 1f;
            bool centerAnchor = false;

            if (shortHash == HashSpikeStrong || shortHash == HashSpikeMedium || shortHash == HashSpikeLight || shortHash == HashSpike)
            {
                bool windup = normT < 0.28f;
                desiredSprite = isOpponent
                    ? (sRJump ?? sPSpike)
                    : (windup ? (sPJump ?? sPSpike) : (sPSpike ?? sPJump));
                centerAnchor = true;
                float power = shortHash == HashSpikeStrong ? 1.07f : 1.02f;
                targetTiltZ = windup ? 6f : -8f;
                targetSx = windup ? 0.96f : power;
                targetSy = windup ? 1.06f : 0.96f;
            }
            else if (shortHash == HashServe)
            {
                desiredSprite = isOpponent ? (sRJump ?? sPSpike) : (normT < 0.35f ? (sPJump ?? sPSpike) : (sPSpike ?? sPJump));
                centerAnchor = !onGround;
                targetTiltZ = normT < 0.35f ? 4f : -7f;
                targetSx = 1.02f;
                targetSy = 1.02f;
            }
            else if (shortHash == HashSlide)
            {
                desiredSprite = isOpponent ? (sRBump ?? sPSlide) : (sPSlide ?? sPBump);
                targetTiltZ = -2f;
                targetBobY = 0.02f;
                targetSx = 1.06f;
                targetSy = 0.96f;
            }
            else if (shortHash == HashBump || shortHash == HashToss || isTossRelease)
            {
                desiredSprite = isOpponent ? (sRBump ?? sRIdle) : (sPBump ?? sPIdle);
                float lift = Mathf.Sin(Mathf.Clamp01(normT) * Mathf.PI);
                targetBobY = lift * 0.08f + (isTossRelease ? 0.08f : 0f);
                targetTiltZ = isTossRelease ? 5f : -2f;
                targetSx = 1.03f;
                targetSy = isTossRelease ? 1.05f : 0.97f;
            }
            else if (!onGround || shortHash == HashInAir || isFalling)
            {
                desiredSprite = isOpponent ? (sRJump ?? sRIdle) : (sPJump ?? sPIdle);
                centerAnchor = true;
                targetTiltZ = isFalling ? -5f : 4f;
                targetSx = isFalling ? 0.98f : 0.95f;
                targetSy = isFalling ? 1.02f : 1.06f;
            }
            else if (isLanding)
            {
                desiredSprite = isOpponent ? (sRBump ?? sRIdle) : (sPBump ?? sPIdle);
                targetSx = 1.10f;
                targetSy = 0.89f;
            }
            else if (shortHash == HashRun || stateInt == 20)
            {
                desiredSprite = isOpponent ? (sRRun ?? sRIdle) : (sPRun ?? sPIdle);
                float stride = Mathf.Abs(Mathf.Sin(animClock * 13f));
                targetBobY = stride * 0.14f;
                targetTiltZ = -4f + Mathf.Sin(animClock * 13f) * 2.5f;
                targetSx = 1.0f + (1f - stride) * 0.04f;
                targetSy = 0.97f + stride * 0.05f;
            }
            else
            {
                desiredSprite = isOpponent ? (sRIdle ?? sPIdle) : sPIdle;
                float breathe = Mathf.Sin(animClock * 3.8f);
                targetBobY = breathe * 0.025f;
                targetSx = 1.0f - breathe * 0.014f;
                targetSy = 1.0f + breathe * 0.018f;
            }

            if (desiredSprite != null && desiredSprite != activeSprite)
            {
                activeSprite = desiredSprite;
                poseSr.sprite = activeSprite;
            }

            // Crisp micro-punch squash when changing action states
            if (statePunchTimer > 0f)
            {
                float pk = statePunchTimer / 0.14f;
                targetSx *= 1f + pk * 0.06f;
                targetSy *= 1f - pk * 0.05f;
            }

            float blend = Time.timeScale > 0.0001f ? (1f - Mathf.Exp(-18f * dt)) : 1f;
            curScale = Vector3.Lerp(curScale, new Vector3(targetSx, targetSy, 1f), blend);
            curTiltZ = Mathf.Lerp(curTiltZ, targetTiltZ, blend);
            curBobY = Mathf.Lerp(curBobY, targetBobY, blend);

            // Cancel parent scale distortion & pin feet exactly onto floor line (C++ posY)
            Vector3 pScale = transform.lossyScale;
            float absPx = Mathf.Max(0.05f, Mathf.Abs(pScale.x));
            float absPy = Mathf.Max(0.05f, Mathf.Abs(pScale.y));

            float footWorldY = ComputeFootWorldY();
            lastFootY = footWorldY;
            float localFootOffset = (footWorldY - transform.position.y) / absPy;
            rigRoot.localPosition = new Vector3(0f, localFootOffset, 0f);
            rigRoot.localScale = new Vector3(1f / absPx, 1f / absPy, 1f);

            // Scale pose sprite to consistent athletic world height (boost aerial poses slightly for heroic presence)
            float baseWorldH = isOpponent ? opponentVisualHeightWorld : playerVisualHeightWorld;
            float desiredWorldH = centerAnchor ? baseWorldH * 1.16f : baseWorldH;
            float spriteWorldH = (activeSprite != null && activeSprite.rect.height > 1f)
                ? (activeSprite.rect.height / activeSprite.pixelsPerUnit)
                : 2.5f;
            float baseScale = desiredWorldH / Mathf.Max(0.1f, spriteWorldH);

            poseTr.localPosition = new Vector3(0f, (centerAnchor ? desiredWorldH * 0.44f : 0f) + curBobY, 0f);
            poseTr.localRotation = Quaternion.Euler(0f, 0f, curTiltZ * facingSign);
            poseTr.localScale = new Vector3(baseScale * curScale.x * facingSign, baseScale * curScale.y, 1f);

            // Ground shadow scales dynamically with jump height
            if (shadowTr != null && shadowSr != null)
            {
                float floorWorldY = CourtGeometry.ToWorldY(CourtGeometry.FloorY);
                float alt = Mathf.Max(0f, footWorldY - floorWorldY);
                shadowTr.localPosition = new Vector3(0f, (floorWorldY - footWorldY) + 0.02f, 0f);
                float sw = Mathf.Lerp(1.85f, 0.85f, Mathf.Clamp01(alt / 3.0f));
                shadowTr.localScale = new Vector3(sw, 0.85f * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(alt / 3.0f)), 1f);
                shadowSr.color = new Color(0.02f, 0.04f, 0.08f, Mathf.Lerp(0.46f, 0.14f, Mathf.Clamp01(alt / 3.0f)));
            }
        }

        private float ComputeFootWorldY()
        {
            if (legacySr != null && legacySr.sprite != null)
            {
                return legacySr.bounds.min.y;
            }
            return transform.position.y - 0.8f;
        }
    }
}
