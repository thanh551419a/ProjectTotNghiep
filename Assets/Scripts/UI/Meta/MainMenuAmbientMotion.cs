using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spike.UI.Meta
{
    /// <summary>
    /// 100% Standalone & Toggleable MainMenu Idle Liveliness Controller:
    /// - Zero MainMenu.unity YAML modifications: attaches at runtime and restores exact baseline transforms on disable.
    /// - M1: Masked diagonal foil sheen sweep across Featured Poster, PvP Card, and PvE Ticket buttons.
    /// - M2: Inner icon micro-motion (PlayIcon nudge, SwordsIcon subtle tilt, Stage star shimmer, Top-Dock gentle bobbing).
    /// - M3: Breathing gold rim glow & micro-pulse (1.000x .. 1.016x) on primary PvE Campaign CTA.
    /// - M4: Center equipped athlete & Featured Poster idle breathing + radial halo / skylight beam gentle sway.
    /// - M5: Tactile spring press (0.93x -> 1.04x -> 1.00x) on MainMenu buttons.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuAmbientMotion : MonoBehaviour
    {
        [SerializeField] private bool enableMotion = true;

        private MainMenuScenePresenter presenter;
        private readonly List<SheenTarget> sheenTargets = new List<SheenTarget>(3);
        private readonly List<DockIconMotion> dockIcons = new List<DockIconMotion>(4);
        private readonly List<GameObject> spawnedRuntimeObjects = new List<GameObject>(8);

        private RectTransform playPveBtnRt;
        private Vector3 playPveBaseScale = Vector3.one;
        private Image playPveBreathingGlow;

        private RectTransform playIconRt;
        private Vector2 playIconBasePos;
        private RectTransform swordsIconRt;
        private Quaternion swordsIconBaseRot = Quaternion.identity;

        private RectTransform stagePoseRt;
        private Vector2 stagePoseBasePos;
        private Vector3 stagePoseBaseScale = Vector3.one;

        private Image radialHaloImg;
        private Color radialHaloBaseColor = Color.white;
        private Vector3 radialHaloBaseScale = Vector3.one;

        private RectTransform skylightBeamRt;
        private Quaternion skylightBaseRot = Quaternion.identity;

        private RectTransform featuredPoseRt;
        private Vector2 featuredPoseBasePos;

        private Image[] stageStarImages;
        private Color[] stageStarBaseColors;

        private bool bindingsReady;

        private struct SheenTarget
        {
            public RectTransform hostRt;
            public RectTransform sheenRt;
            public Image sheenImg;
            public float period;
            public float sweepDuration;
            public float phaseOffset;
            public float maxAlpha;
        }

        private struct DockIconMotion
        {
            public RectTransform iconRt;
            public Vector2 basePos;
            public float phaseOffset;
        }

        public bool EnableMotion
        {
            get => enableMotion;
            set
            {
                if (enableMotion == value) return;
                enableMotion = value;
                if (!enableMotion) RestoreBaselineTransforms();
            }
        }

        public static MainMenuAmbientMotion AttachOrRefresh(MainMenuScenePresenter targetPresenter)
        {
            if (targetPresenter == null || !Application.isPlaying) return null;

            MainMenuAmbientMotion motion = targetPresenter.GetComponent<MainMenuAmbientMotion>();
            if (motion == null)
            {
                motion = targetPresenter.gameObject.AddComponent<MainMenuAmbientMotion>();
            }
            motion.BindPresenter(targetPresenter);
            return motion;
        }

        public void BindPresenter(MainMenuScenePresenter targetPresenter)
        {
            presenter = targetPresenter;
            CaptureAndSetupBindings();
        }

        private void OnEnable()
        {
            if (presenter != null)
            {
                CaptureAndSetupBindings();
            }
        }

        private void OnDisable()
        {
            RestoreBaselineTransforms();
        }

        private void OnDestroy()
        {
            RestoreBaselineTransforms();
            for (int i = 0; i < spawnedRuntimeObjects.Count; i++)
            {
                if (spawnedRuntimeObjects[i] != null)
                {
                    Destroy(spawnedRuntimeObjects[i]);
                }
            }
            spawnedRuntimeObjects.Clear();
        }

        private void CaptureAndSetupBindings()
        {
            if (presenter == null) return;

            RestoreBaselineTransforms();
            sheenTargets.Clear();
            dockIcons.Clear();

            // M1: Diagonal foil sheen sweeps
            TrySetupSheen(presenter.PlayPvETicketBtn, period: 3.4f, sweepDuration: 0.95f, phaseOffset: 0.2f, maxAlpha: 0.30f);
            TrySetupSheen(presenter.PlayPvPCardBtn, period: 4.3f, sweepDuration: 0.90f, phaseOffset: 1.5f, maxAlpha: 0.22f);
            TrySetupSheen(presenter.FeaturedPosterBtn, period: 5.0f, sweepDuration: 1.15f, phaseOffset: 2.7f, maxAlpha: 0.24f);

            // M3: Primary PvE Campaign CTA breathing glow & scale
            if (presenter.PlayPvETicketBtn != null)
            {
                playPveBtnRt = presenter.PlayPvETicketBtn.transform as RectTransform;
                if (playPveBtnRt != null)
                {
                    playPveBaseScale = Vector3.one;
                    playPveBreathingGlow = EnsureBreathingRimGlow(playPveBtnRt);
                }

                // M2: PlayIcon nudge
                playIconRt = presenter.PlayPvETicketBtn.transform.Find("PlayIcon") as RectTransform;
                if (playIconRt != null)
                {
                    playIconBasePos = playIconRt.anchoredPosition;
                }
            }

            // M2: SwordsIcon tilt
            if (presenter.PlayPvPCardBtn != null)
            {
                swordsIconRt = presenter.PlayPvPCardBtn.transform.Find("SwordsIcon") as RectTransform;
                if (swordsIconRt != null)
                {
                    swordsIconBaseRot = Quaternion.identity;
                }
            }

            // M2: Stage stars subtle shimmer
            if (presenter.StageChipBtn != null)
            {
                Image[] imgs = presenter.StageChipBtn.GetComponentsInChildren<Image>(true);
                var starList = new List<Image>(3);
                for (int i = 0; i < imgs.Length; i++)
                {
                    if (imgs[i] != null && imgs[i].gameObject != presenter.StageChipBtn.gameObject &&
                        imgs[i].name.IndexOf("Star", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        starList.Add(imgs[i]);
                    }
                }
                stageStarImages = starList.ToArray();
                stageStarBaseColors = new Color[stageStarImages.Length];
                for (int i = 0; i < stageStarImages.Length; i++)
                {
                    stageStarBaseColors[i] = stageStarImages[i].color;
                }
            }

            // M2: Top-dock icon staggered micro-bobbing
            TryCaptureDockIcon(presenter.ShopScoutingBtn, 0.0f);
            TryCaptureDockIcon(presenter.PlayerManagementBtn, 0.9f);
            TryCaptureDockIcon(presenter.InventoryVaultBtn, 1.8f);

            // M4: Center athlete stageRig & Featured Poster idle breathing
            SerializedCharacterStageRig rig = presenter.StageRig;
            if (rig.characterImage != null)
            {
                stagePoseRt = rig.characterImage.rectTransform;
                stagePoseBasePos = stagePoseRt.anchoredPosition;
                stagePoseBaseScale = stagePoseRt.localScale;
            }
            if (rig.radialHalo != null)
            {
                radialHaloImg = rig.radialHalo;
                radialHaloBaseColor = radialHaloImg.color;
                radialHaloBaseScale = radialHaloImg.rectTransform.localScale;
            }
            if (rig.skylightBeam != null)
            {
                skylightBeamRt = rig.skylightBeam.rectTransform;
                skylightBaseRot = skylightBeamRt.localRotation;
            }
            if (presenter.FeaturedPosterPoseImg != null)
            {
                featuredPoseRt = presenter.FeaturedPosterPoseImg.rectTransform;
                featuredPoseBasePos = featuredPoseRt.anchoredPosition;
            }

            // M5: Tactile spring press on interactive MainMenu buttons
            AttachTactileSpring(presenter.PlayPvETicketBtn);
            AttachTactileSpring(presenter.PlayPvPCardBtn);
            AttachTactileSpring(presenter.StageChipBtn);
            AttachTactileSpring(presenter.FeaturedPosterBtn);
            AttachTactileSpring(presenter.ManageEquippedBtn);
            AttachTactileSpring(presenter.ShopScoutingBtn);
            AttachTactileSpring(presenter.PlayerManagementBtn);
            AttachTactileSpring(presenter.InventoryVaultBtn);

            bindingsReady = true;
        }

        private void TrySetupSheen(Button btn, float period, float sweepDuration, float phaseOffset, float maxAlpha)
        {
            if (btn == null) return;
            RectTransform hostRt = btn.transform as RectTransform;
            if (hostRt == null) return;

            Transform maskTf = hostRt.Find("AmbientSheenClip");
            RectTransform maskRt;
            if (maskTf is RectTransform existingMask)
            {
                maskRt = existingMask;
            }
            else
            {
                var maskGo = new GameObject("AmbientSheenClip", typeof(RectTransform), typeof(RectMask2D), typeof(LayoutElement));
                maskGo.layer = hostRt.gameObject.layer;
                maskRt = maskGo.GetComponent<RectTransform>();
                maskRt.SetParent(hostRt, false);
                SpikeMetaVisualFactory.StretchFull(maskRt, 3f);
                LayoutElement le = maskGo.GetComponent<LayoutElement>();
                le.ignoreLayout = true;
                spawnedRuntimeObjects.Add(maskGo);
            }

            Transform sheenTf = maskRt.Find("FoilSweep");
            Image sheenImg;
            if (sheenTf != null)
            {
                sheenImg = sheenTf.GetComponent<Image>();
            }
            else
            {
                sheenImg = SpikeMetaVisualFactory.CreateImage(
                    "FoilSweep",
                    maskRt,
                    SpikeMetaVisualFactory.GetDiagonalSheenSprite(),
                    new Color(1f, 0.94f, 0.76f, 0f),
                    raycastTarget: false);
                RectTransform sRt = sheenImg.rectTransform;
                sRt.anchorMin = new Vector2(0.5f, 0.5f);
                sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                float h = Mathf.Max(140f, hostRt.rect.height * 1.9f);
                sRt.sizeDelta = new Vector2(130f, h);
                sRt.localRotation = Quaternion.Euler(0f, 0f, -20f);
            }

            if (sheenImg != null)
            {
                sheenTargets.Add(new SheenTarget
                {
                    hostRt = hostRt,
                    sheenRt = sheenImg.rectTransform,
                    sheenImg = sheenImg,
                    period = Mathf.Max(1.5f, period),
                    sweepDuration = Mathf.Clamp(sweepDuration, 0.35f, period),
                    phaseOffset = phaseOffset,
                    maxAlpha = maxAlpha
                });
            }
        }

        private Image EnsureBreathingRimGlow(RectTransform hostRt)
        {
            Transform existing = hostRt.Find("AmbientGoldRim");
            if (existing != null)
            {
                return existing.GetComponent<Image>();
            }

            Image rim = SpikeMetaVisualFactory.CreateImage(
                "AmbientGoldRim",
                hostRt,
                SpikeMetaVisualFactory.GetHairlineBorderSprite(),
                new Color(1f, 0.84f, 0.44f, 0.25f),
                raycastTarget: false);
            rim.type = Image.Type.Sliced;
            SpikeMetaVisualFactory.StretchFull(rim.rectTransform, -1.5f);
            LayoutElement le = rim.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            spawnedRuntimeObjects.Add(rim.gameObject);
            return rim;
        }

        private void TryCaptureDockIcon(Button btn, float phase)
        {
            if (btn == null) return;
            Image[] imgs = btn.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i] == null || imgs[i].gameObject == btn.gameObject) continue;
                if (imgs[i].name.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    RectTransform rt = imgs[i].rectTransform;
                    dockIcons.Add(new DockIconMotion
                    {
                        iconRt = rt,
                        basePos = rt.anchoredPosition,
                        phaseOffset = phase
                    });
                    break;
                }
            }
        }

        private static void AttachTactileSpring(Button btn)
        {
            if (btn == null) return;
            if (btn.GetComponent<MainMenuSpringPressFeedback>() == null)
            {
                btn.gameObject.AddComponent<MainMenuSpringPressFeedback>();
            }
        }

        private void Update()
        {
            if (!enableMotion || !bindingsReady) return;

            float t = Time.unscaledTime;

            // M1: Sheen sweeps
            for (int i = 0; i < sheenTargets.Count; i++)
            {
                SheenTarget st = sheenTargets[i];
                if (st.hostRt == null || st.sheenRt == null || st.sheenImg == null) continue;

                float cycle = (t + st.phaseOffset) % st.period;
                if (cycle <= st.sweepDuration)
                {
                    float u = cycle / st.sweepDuration;
                    float smooth = u * u * (3f - 2f * u);
                    float span = Mathf.Max(220f, st.hostRt.rect.width) * 0.78f + 90f;
                    st.sheenRt.anchoredPosition = new Vector2(Mathf.Lerp(-span, span, smooth), 0f);
                    float env = Mathf.Sin(u * Mathf.PI);
                    st.sheenImg.color = new Color(1f, 0.95f, 0.78f, st.maxAlpha * env);
                }
                else if (st.sheenImg.color.a > 0.001f)
                {
                    st.sheenImg.color = new Color(1f, 0.95f, 0.78f, 0f);
                }
            }

            // M2: Inner icon micro-motions
            if (playIconRt != null)
            {
                float wave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.5f)), 3f);
                playIconRt.anchoredPosition = playIconBasePos + new Vector2(wave * 4.2f, 0f);
            }

            if (swordsIconRt != null)
            {
                float angle = Mathf.Sin(t * 2.0f + 0.6f) * 4.0f;
                swordsIconRt.localRotation = swordsIconBaseRot * Quaternion.Euler(0f, 0f, angle);
            }

            if (stageStarImages != null && stageStarBaseColors != null)
            {
                for (int i = 0; i < stageStarImages.Length; i++)
                {
                    Image star = stageStarImages[i];
                    if (star == null) continue;
                    Color baseCol = stageStarBaseColors[i];
                    float shimmer = 0.90f + 0.10f * Mathf.Sin(t * 3.1f + i * 0.85f);
                    star.color = new Color(
                        Mathf.Clamp01(baseCol.r * shimmer + 0.04f * (shimmer - 0.9f)),
                        Mathf.Clamp01(baseCol.g * shimmer + 0.03f * (shimmer - 0.9f)),
                        Mathf.Clamp01(baseCol.b * shimmer),
                        baseCol.a);
                }
            }

            for (int i = 0; i < dockIcons.Count; i++)
            {
                DockIconMotion dm = dockIcons[i];
                if (dm.iconRt == null) continue;
                float bob = Mathf.Sin(t * 2.2f + dm.phaseOffset) * 1.8f;
                dm.iconRt.anchoredPosition = dm.basePos + new Vector2(0f, bob);
            }

            // M3: Breathing CTA pulse & gold rim on Play PvE button
            if (playPveBtnRt != null)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(t * 2.35f);
                MainMenuSpringPressFeedback spring = playPveBtnRt.GetComponent<MainMenuSpringPressFeedback>();
                float springFactor = spring != null ? spring.CurrentScaleMultiplier : 1f;
                float ctaScale = Mathf.Lerp(1.000f, 1.016f, breath) * springFactor;
                playPveBtnRt.localScale = new Vector3(
                    playPveBaseScale.x * ctaScale,
                    playPveBaseScale.y * ctaScale,
                    1f);

                if (playPveBreathingGlow != null)
                {
                    playPveBreathingGlow.color = new Color(1f, 0.84f, 0.42f, Mathf.Lerp(0.16f, 0.62f, breath));
                }
            }

            // M4: Center athlete & Featured Poster idle breathing + spotlight sway
            if (stagePoseRt != null)
            {
                float b = Mathf.Sin(t * 1.75f);
                stagePoseRt.anchoredPosition = stagePoseBasePos + new Vector2(0f, b * 4.5f);
                float sy = 1f + b * 0.008f;
                float sxSign = stagePoseBaseScale.x < 0f ? -1f : 1f;
                float sxMag = Mathf.Abs(stagePoseBaseScale.x) * (1f - b * 0.004f);
                stagePoseRt.localScale = new Vector3(sxSign * sxMag, stagePoseBaseScale.y * sy, 1f);
            }

            if (radialHaloImg != null)
            {
                float hPulse = 0.5f + 0.5f * Mathf.Sin(t * 1.55f + 0.4f);
                float sc = Mathf.Lerp(0.96f, 1.06f, hPulse);
                radialHaloImg.rectTransform.localScale = radialHaloBaseScale * sc;
                radialHaloImg.color = new Color(
                    radialHaloBaseColor.r,
                    radialHaloBaseColor.g,
                    radialHaloBaseColor.b,
                    radialHaloBaseColor.a * Mathf.Lerp(0.82f, 1.16f, hPulse));
            }

            if (skylightBeamRt != null)
            {
                float sway = Mathf.Sin(t * 0.85f) * 1.8f;
                skylightBeamRt.localRotation = skylightBaseRot * Quaternion.Euler(0f, 0f, sway);
            }

            if (featuredPoseRt != null)
            {
                float fb = Mathf.Sin(t * 1.9f + 1.1f);
                featuredPoseRt.anchoredPosition = featuredPoseBasePos + new Vector2(0f, fb * 2.5f);
            }
        }

        private void RestoreBaselineTransforms()
        {
            if (!bindingsReady) return;

            if (playPveBtnRt != null) playPveBtnRt.localScale = playPveBaseScale;
            if (playPveBreathingGlow != null) playPveBreathingGlow.color = new Color(1f, 0.84f, 0.42f, 0f);
            if (playIconRt != null) playIconRt.anchoredPosition = playIconBasePos;
            if (swordsIconRt != null) swordsIconRt.localRotation = swordsIconBaseRot;

            if (stageStarImages != null && stageStarBaseColors != null)
            {
                for (int i = 0; i < stageStarImages.Length && i < stageStarBaseColors.Length; i++)
                {
                    if (stageStarImages[i] != null) stageStarImages[i].color = stageStarBaseColors[i];
                }
            }

            for (int i = 0; i < dockIcons.Count; i++)
            {
                if (dockIcons[i].iconRt != null) dockIcons[i].iconRt.anchoredPosition = dockIcons[i].basePos;
            }

            for (int i = 0; i < sheenTargets.Count; i++)
            {
                if (sheenTargets[i].sheenImg != null)
                {
                    sheenTargets[i].sheenImg.color = new Color(1f, 0.95f, 0.78f, 0f);
                }
            }

            if (stagePoseRt != null)
            {
                stagePoseRt.anchoredPosition = stagePoseBasePos;
                stagePoseRt.localScale = stagePoseBaseScale;
            }
            if (radialHaloImg != null)
            {
                radialHaloImg.color = radialHaloBaseColor;
                radialHaloImg.rectTransform.localScale = radialHaloBaseScale;
            }
            if (skylightBeamRt != null)
            {
                skylightBeamRt.localRotation = skylightBaseRot;
            }
            if (featuredPoseRt != null)
            {
                featuredPoseRt.anchoredPosition = featuredPoseBasePos;
            }
        }
    }

    /// <summary>
    /// M5: Lightweight spring tactile press feedback (0.93x press -> 1.04x release pop -> 1.00x settle).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuSpringPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform rt;
        private bool isPressed;
        private float releaseTimer = 99f;
        private float currentMultiplier = 1f;

        public float CurrentScaleMultiplier => currentMultiplier;

        private void Awake()
        {
            rt = transform as RectTransform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            releaseTimer = 99f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isPressed)
            {
                isPressed = false;
                releaseTimer = 0f;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (isPressed)
            {
                isPressed = false;
                releaseTimer = 0f;
            }
        }

        private void LateUpdate()
        {
            if (rt == null) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float target = 1f;
            if (isPressed)
            {
                target = 0.935f;
            }
            else if (releaseTimer < 0.22f)
            {
                releaseTimer += dt;
                float u = Mathf.Clamp01(releaseTimer / 0.22f);
                target = 1f + Mathf.Sin(u * Mathf.PI) * 0.045f * (1f - u * 0.4f);
            }

            currentMultiplier = Mathf.Lerp(currentMultiplier, target, 1f - Mathf.Exp(-24f * dt));

            // PlayPvETicketBtn combines spring with breathing scale inside MainMenuAmbientMotion
            if (GetComponentInParent<MainMenuScenePresenter>()?.PlayPvETicketBtn?.transform == transform)
                return;

            rt.localScale = new Vector3(currentMultiplier, currentMultiplier, 1f);
        }

        private void OnDisable()
        {
            isPressed = false;
            releaseTimer = 99f;
            currentMultiplier = 1f;
            if (rt != null) rt.localScale = Vector3.one;
        }
    }
}
