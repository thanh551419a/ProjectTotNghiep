using System;
using Spike.Meta;
using UnityEngine;

namespace Simulation
{
    /// <summary>
    /// Scene-editable stage background controller attached to the top-level StageBackground GameObject
    /// in GameplayStage.unity (and TutorialStage1..3.unity). Resolves per-stage PvE / PvP overrides when
    /// assigned in the Inspector while preserving any custom Sprite placed directly on StageBackground.
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class GameplayStageBackgroundController : MonoBehaviour
    {
        [Serializable]
        public struct StageBackgroundEntry
        {
            public string stageOrEnvironmentKey;
            public Sprite backgroundSprite;
            public Color tint;
        }

        [SerializeField] private SpriteRenderer targetBackgroundRenderer;
        [SerializeField] private CourtLineRenderer courtLineRenderer;
        [SerializeField] private bool autoFitToArena48x24 = true;
        [SerializeField] private Sprite defaultBackgroundSprite;
        [SerializeField] private Sprite pvpArenaBackgroundSprite;
        [SerializeField] private StageBackgroundEntry[] stageBackgrounds;

        private Sprite initialSceneBackgroundSprite;
        private bool capturedInitialSceneSprite;
        private Sprite loadedBuiltInResourceSprite;
        private static Sprite cachedOverhaulChampionshipSprite;
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> BuiltInStageSpriteCache =
            new System.Collections.Generic.Dictionary<string, Sprite>(12, StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCaches()
        {
            cachedOverhaulChampionshipSprite = null;
            BuiltInStageSpriteCache.Clear();
        }

        public SpriteRenderer TargetBackgroundRenderer
        {
            get => targetBackgroundRenderer;
            set => targetBackgroundRenderer = value;
        }

        public CourtLineRenderer CourtRenderer
        {
            get => courtLineRenderer;
            set => courtLineRenderer = value;
        }

        public bool AutoFitToArena48x24
        {
            get => autoFitToArena48x24;
            set => autoFitToArena48x24 = value;
        }

        public Sprite DefaultBackgroundSprite
        {
            get => defaultBackgroundSprite;
            set => defaultBackgroundSprite = value;
        }

        public Sprite PvpArenaBackgroundSprite
        {
            get => pvpArenaBackgroundSprite;
            set => pvpArenaBackgroundSprite = value;
        }

        public StageBackgroundEntry[] StageBackgrounds
        {
            get => stageBackgrounds;
            set => stageBackgrounds = value;
        }

        public string LastResolvedStageKey { get; private set; } = string.Empty;

        public void ConfigureForSceneSetup(
            SpriteRenderer backgroundRenderer,
            CourtLineRenderer court,
            Sprite fallbackDefaultSprite,
            StageBackgroundEntry[] entries)
        {
            targetBackgroundRenderer = backgroundRenderer;
            courtLineRenderer = court;
            defaultBackgroundSprite = fallbackDefaultSprite;
            stageBackgrounds = entries;
        }

        private void Awake()
        {
            if (targetBackgroundRenderer == null)
            {
                targetBackgroundRenderer = GetComponent<SpriteRenderer>();
            }
            if (courtLineRenderer != null &&
                targetBackgroundRenderer != null &&
                courtLineRenderer.ExternalStageBackgroundRenderer == null)
            {
                courtLineRenderer.ExternalStageBackgroundRenderer = targetBackgroundRenderer;
            }

            if (targetBackgroundRenderer != null && !capturedInitialSceneSprite)
            {
                initialSceneBackgroundSprite = targetBackgroundRenderer.sprite;
                capturedInitialSceneSprite = true;
            }

            ApplySessionBackground();
        }

        private void OnDestroy()
        {
            ReleaseLoadedBuiltInSpriteIfUnused(null);
            EvictInactiveBuiltInStageSprites(null);
        }

        private static void EvictInactiveBuiltInStageSprites(Sprite keepSprite)
        {
            bool evictedAny = false;
            if (BuiltInStageSpriteCache.Count > 0)
            {
                var keysToRemove = new System.Collections.Generic.List<string>(BuiltInStageSpriteCache.Count);
                foreach (var kv in BuiltInStageSpriteCache)
                {
                    if (kv.Value == null || !ReferenceEquals(kv.Value, keepSprite))
                    {
                        keysToRemove.Add(kv.Key);
                        evictedAny = true;
                    }
                }
                for (int i = 0; i < keysToRemove.Count; i++)
                {
                    BuiltInStageSpriteCache.Remove(keysToRemove[i]);
                }
            }

            if (cachedOverhaulChampionshipSprite != null && !ReferenceEquals(cachedOverhaulChampionshipSprite, keepSprite))
            {
                cachedOverhaulChampionshipSprite = null;
                evictedAny = true;
            }

            if (evictedAny && Application.isPlaying)
            {
                Resources.UnloadUnusedAssets();
            }
        }

        private void ReleaseLoadedBuiltInSpriteIfUnused(Sprite newActiveSprite)
        {
            if (loadedBuiltInResourceSprite != null && !ReferenceEquals(loadedBuiltInResourceSprite, newActiveSprite))
            {
                if (targetBackgroundRenderer != null && ReferenceEquals(targetBackgroundRenderer.sprite, loadedBuiltInResourceSprite))
                {
                    targetBackgroundRenderer.sprite = newActiveSprite;
                }
                loadedBuiltInResourceSprite = null;
            }
        }

        public void ApplySessionBackground()
        {
            if (targetBackgroundRenderer == null)
            {
                targetBackgroundRenderer = GetComponent<SpriteRenderer>();
                if (targetBackgroundRenderer == null) return;
            }

            if (SpikeMetaSession.Mode == MetaMatchMode.PvE)
            {
                string activeStageId = SpikeMetaSession.StageId;
                if (TryFindMatchingEntry(activeStageId, out StageBackgroundEntry stageEntry))
                {
                    LastResolvedStageKey = stageEntry.stageOrEnvironmentKey ?? activeStageId;
                    ApplyBackgroundSprite(stageEntry.backgroundSprite, NormalizeTint(stageEntry.tint));
                    return;
                }

                if (TryLoadBuiltInStageBackgroundSprite(activeStageId, out Sprite builtInStageSprite, out string resolvedStageKey))
                {
                    ReleaseLoadedBuiltInSpriteIfUnused(builtInStageSprite);
                    EvictInactiveBuiltInStageSprites(builtInStageSprite);
                    loadedBuiltInResourceSprite = builtInStageSprite;
                    LastResolvedStageKey = resolvedStageKey;
                    ApplyBackgroundSprite(builtInStageSprite, Color.white);
                    return;
                }

                string envKey = SpikeMetaSession.Environment;
                if (TryFindMatchingEntry(envKey, out StageBackgroundEntry envEntry))
                {
                    LastResolvedStageKey = envEntry.stageOrEnvironmentKey ?? envKey;
                    ApplyBackgroundSprite(envEntry.backgroundSprite, NormalizeTint(envEntry.tint));
                    return;
                }
            }
            else if (SpikeMetaSession.Mode == MetaMatchMode.PvP)
            {
                if (TryFindMatchingEntry(SpikeMetaSession.PvpRivalId, out StageBackgroundEntry rivalEntry))
                {
                    LastResolvedStageKey = rivalEntry.stageOrEnvironmentKey ?? SpikeMetaSession.PvpRivalId;
                    ApplyBackgroundSprite(rivalEntry.backgroundSprite, NormalizeTint(rivalEntry.tint));
                    return;
                }

                if (pvpArenaBackgroundSprite != null)
                {
                    LastResolvedStageKey = "PvP";
                    ApplyBackgroundSprite(pvpArenaBackgroundSprite, Color.white);
                    return;
                }

                if (TryFindMatchingEntry(SpikeMetaSession.Environment, out StageBackgroundEntry pvpEnvEntry))
                {
                    LastResolvedStageKey = pvpEnvEntry.stageOrEnvironmentKey ?? SpikeMetaSession.Environment;
                    ApplyBackgroundSprite(pvpEnvEntry.backgroundSprite, NormalizeTint(pvpEnvEntry.tint));
                    return;
                }

                ReleaseLoadedBuiltInSpriteIfUnused(null);
                if (cachedOverhaulChampionshipSprite == null)
                {
                    cachedOverhaulChampionshipSprite = Resources.Load<Sprite>("Overhaul/Arenas/arena_championship_main");
                }
                if (cachedOverhaulChampionshipSprite != null)
                {
                    EvictInactiveBuiltInStageSprites(cachedOverhaulChampionshipSprite);
                    LastResolvedStageKey = "PvP_Championship";
                    ApplyBackgroundSprite(cachedOverhaulChampionshipSprite, Color.white);
                    return;
                }
            }

            // Release any previously loaded PvE built-in stage sprite so it never stays stuck in PvP or default matches!
            ReleaseLoadedBuiltInSpriteIfUnused(null);

            if (cachedOverhaulChampionshipSprite == null)
            {
                cachedOverhaulChampionshipSprite = Resources.Load<Sprite>("Overhaul/Arenas/arena_championship_main");
            }
            Sprite overhaulMain = cachedOverhaulChampionshipSprite;
            Sprite fallbackBaseline = overhaulMain != null
                ? overhaulMain
                : (defaultBackgroundSprite != null
                    ? defaultBackgroundSprite
                    : (capturedInitialSceneSprite && initialSceneBackgroundSprite != null
                        ? initialSceneBackgroundSprite
                        : targetBackgroundRenderer.sprite));

            LastResolvedStageKey = defaultBackgroundSprite != null ? "Default" : "SceneSprite";
            if (fallbackBaseline != null)
            {
                ApplyBackgroundSprite(fallbackBaseline, NormalizeTint(targetBackgroundRenderer.color));
            }
        }

        public void SetStageBackground(Sprite sprite)
        {
            Color tint = targetBackgroundRenderer != null
                ? NormalizeTint(targetBackgroundRenderer.color)
                : Color.white;
            ApplyBackgroundSprite(sprite, tint);
        }

        public void ApplyBackgroundSprite(Sprite sprite, Color tint)
        {
            if (targetBackgroundRenderer == null)
            {
                targetBackgroundRenderer = GetComponent<SpriteRenderer>();
                if (targetBackgroundRenderer == null) return;
            }

            if (sprite != null)
            {
                targetBackgroundRenderer.sprite = sprite;
            }

            targetBackgroundRenderer.color = NormalizeTint(tint);
            targetBackgroundRenderer.enabled = targetBackgroundRenderer.sprite != null;

            Material currentMat = targetBackgroundRenderer.sharedMaterial;
            if (Application.isPlaying &&
                (currentMat == null || currentMat.shader == null || currentMat.shader.name == "Sprites/Default"))
            {
                Material urpMat = CourtLineRenderer.GetOrCreateUnlit2DSpriteMaterial();
                if (urpMat != null)
                {
                    targetBackgroundRenderer.sharedMaterial = urpMat;
                }
            }

            if (autoFitToArena48x24 && targetBackgroundRenderer.sprite != null)
            {
                FitRendererToArena48x24(targetBackgroundRenderer);
            }
        }

        private void FitRendererToArena48x24(SpriteRenderer sr)
        {
            if (courtLineRenderer != null)
            {
                courtLineRenderer.FitBackgroundRendererToArenaBounds(sr);
                return;
            }

            float xRectL = CourtGeometry.ToWorldX(CourtGeometry.RectX);
            float xRectR = CourtGeometry.ToWorldX(CourtGeometry.RectX + CourtGeometry.RectWidth);
            float targetWidth = Mathf.Max(CourtLineRenderer.BackgroundTargetWidthWorld, xRectR - xRectL);
            float targetHeight = CourtLineRenderer.BackgroundTargetHeightWorld;
            float centerX = (xRectL + xRectR) * 0.5f;
            float centerY = CourtLineRenderer.BackgroundBottomWorldY + targetHeight * 0.5f;

            Transform tr = sr.transform;
            tr.position = new Vector3(centerX, centerY, 0f);
            tr.rotation = Quaternion.identity;

            Vector2 spriteSize = sr.sprite.bounds.size;
            float scaleX = spriteSize.x > 0.001f ? targetWidth / spriteSize.x : 1f;
            float scaleY = spriteSize.y > 0.001f ? targetHeight / spriteSize.y : 1f;
            Vector3 parentLossy = tr.parent != null ? tr.parent.lossyScale : Vector3.one;
            float invParentX = Mathf.Abs(parentLossy.x) > 0.0001f ? 1f / parentLossy.x : 1f;
            float invParentY = Mathf.Abs(parentLossy.y) > 0.0001f ? 1f / parentLossy.y : 1f;
            tr.localScale = new Vector3(scaleX * invParentX, scaleY * invParentY, 1f);
        }

        private bool TryFindMatchingEntry(string queryKey, out StageBackgroundEntry matched)
        {
            matched = default;
            if (string.IsNullOrWhiteSpace(queryKey) || stageBackgrounds == null || stageBackgrounds.Length == 0)
            {
                return false;
            }

            int queryStageNumber = TryParseStageNumber(queryKey);
            for (int i = 0; i < stageBackgrounds.Length; i++)
            {
                StageBackgroundEntry candidate = stageBackgrounds[i];
                if (candidate.backgroundSprite == null || string.IsNullOrWhiteSpace(candidate.stageOrEnvironmentKey))
                {
                    continue;
                }

                if (string.Equals(candidate.stageOrEnvironmentKey.Trim(), queryKey.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    matched = candidate;
                    return true;
                }

                if (queryStageNumber > 0 && TryParseStageNumber(candidate.stageOrEnvironmentKey) == queryStageNumber)
                {
                    matched = candidate;
                    return true;
                }
            }

            return false;
        }

        private static readonly string[] BuiltInStageResourcePaths =
        {
            "Background/Stages/01_Sakura_Academy",  // stage_01 -> Campaign Stage 04 (District Gym Warmup)
            "Background/Stages/06_Sunset_Rooftop",  // stage_02 -> Campaign Stage 05 (City Arena Trial)
            "Background/Stages/07_Forest_Pavilion", // stage_03 -> Campaign Stage 06 (Prefecture Prelims)
            "Background/Stages/02_Metro_Nights",    // stage_04 -> Campaign Stage 07 (Regional Quarterfinal)
            "Background/Stages/04_Alpine_Lodge",    // stage_05 -> Campaign Stage 08 (High-Flyer Camp)
            "Background/Stages/05_Crimson_Finals",  // stage_06 -> Campaign Stage 09 (National Semifinal - Crimson Wall)
            "Background/Stages/08_Ocean_Dome",      // stage_07 -> Campaign Stage 10 (All-Japan Showcase)
            "Background/Stages/10_Aurora_Cup"       // stage_08 -> Campaign Stage 11 (World Summit Finals)
        };

        public static bool TryLoadBuiltInStageBackgroundSprite(
            string stageKey,
            out Sprite sprite,
            out string canonicalStageKey)
        {
            sprite = null;
            canonicalStageKey = string.Empty;

            int stageIndex1Based = TryParseStageNumber(stageKey);
            if (stageIndex1Based < 1 || stageIndex1Based > BuiltInStageResourcePaths.Length)
            {
                return false;
            }

            canonicalStageKey = $"stage_{stageIndex1Based:00}";
            string resPath = BuiltInStageResourcePaths[stageIndex1Based - 1];
            if (!BuiltInStageSpriteCache.TryGetValue(resPath, out sprite) || sprite == null)
            {
                sprite = Resources.Load<Sprite>(resPath);
                if (sprite != null)
                {
                    BuiltInStageSpriteCache[resPath] = sprite;
                }
            }
            return sprite != null;
        }

        private static int TryParseStageNumber(string rawKey)
        {
            if (string.IsNullOrWhiteSpace(rawKey)) return -1;
            string trimmed = rawKey.Trim();
            const string prefix = "stage_";
            if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return -1;
            }

            string numericPart = trimmed.Substring(prefix.Length);
            return int.TryParse(numericPart, out int parsed) && parsed > 0 ? parsed : -1;
        }

        private static Color NormalizeTint(Color c)
        {
            if (c.a <= 0.001f && c.r <= 0.001f && c.g <= 0.001f && c.b <= 0.001f)
            {
                return Color.white;
            }
            return c.a <= 0.001f ? new Color(c.r, c.g, c.b, 1f) : c;
        }
    }
}
