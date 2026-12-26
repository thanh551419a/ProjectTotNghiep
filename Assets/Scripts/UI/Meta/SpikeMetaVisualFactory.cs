using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

namespace Spike.UI.Meta
{
    public enum MetaIconKind
    {
        Gold = 0,
        Exp = 1,
        Diamond = 2,
        StarFilled = 3,
        StarEmpty = 4,
        Lock = 5,
        Settings = 6,
        Back = 7,
        Play = 8,
        Check = 9,
        Warning = 10,
        Plus = 11,
        Minus = 12,
        Close = 13,
        Swords = 14,
        Shop = 15,
        Players = 16,
        Sparkle = 17,
        Fusion = 18,
        Info = 19,
        Search = 20,
        StoneCube = 21,
        Sliders = 22,
        Home = 23,
        ScoutCard = 24,
        Dice = 25,
        VolleyBump = 26,
        VolleySet = 27,
        VolleyJump = 28,
        VolleySpike = 29
    }

    /// <summary>
    /// Central visual factory for the "Night Ticket" Atmospheric Dark Minimalist Game UI (v0.1.0).
    /// Provides unified obsidian court backdrops, dark translucent matte overlays, crisp 1px hairlines,
    /// restrained gold accents, neutral gray stat fills, radial progress rings, and 3D beveled plaques.
    /// </summary>
    public static class SpikeMetaVisualFactory
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float SafeHorizontalPadding = 28f;
        public const float SafeVerticalPadding = 10f;
        public const int MinimumReadableFontSize = 25;
        public const string PersistentSpritesResourcesFolder = "NightTicketSprites";

        private const int HaloTexSize = 256;
        private const int BeamTexWidth = 128;
        private const int BeamTexHeight = 256;
        private const int ShadowTexWidth = 256;
        private const int ShadowTexHeight = 64;
        private const int VignetteTexWidth = 256;
        private const int VignetteTexHeight = 128;
        private const int TerritoryTexWidth = 128;
        private const int TerritoryTexHeight = 64;
        private const int FrameTexSize = 256;
        private const float FrameCornerRadius = 10f;
        private const float FrameBorderThickness = 2.4f;
        private const int FrameSliceBorder = 28;
        private const int IconTexSize = 192;
        private const int RingTexSize = 256;
        public static bool BypassPersistentSpriteLookup;

        // Core Color Palette ("Night Ticket" Atmospheric Dark Game UI v0.1.0)
        public static readonly Color BgObsidian = new Color32(14, 16, 20, 255);               // #0E1014
        public static readonly Color PanelCharcoal = new Color(0.067f, 0.078f, 0.094f, 0.86f); // High-contrast dark matte surface
        public static readonly Color PanelCharcoalDeep = new Color(0.063f, 0.075f, 0.094f, 0.93f); // Crisp deep surface
        public static readonly Color PanelCharcoalLight = new Color(0.090f, 0.102f, 0.125f, 0.78f);
        public static readonly Color PanelShowcase68 = new Color(0.059f, 0.067f, 0.082f, 0.78f);
        public static readonly Color PanelModal96 = new Color(0.063f, 0.075f, 0.094f, 0.97f);
        public static readonly Color PanelOverlayCard = new Color(0.075f, 0.086f, 0.106f, 0.88f);

        public static readonly Color TicketCream = new Color32(242, 235, 221, 255);          // #F2EBDD
        public static readonly Color TicketInk = new Color32(21, 22, 21, 255);               // #151615
        public static readonly Color Gold = new Color32(240, 182, 76, 255);                  // #F0B64C (Primary Accent)
        public static readonly Color GoldBright = new Color32(245, 195, 96, 255);            // #F5C360
        public static readonly Color GoldDeepLip = new Color32(138, 90, 12, 255);            // #8A5A0C (3D CTA lip)
        public static readonly Color KeycapDarkLip = new Color32(7, 8, 10, 240);             // #07080A (3D keycap lip)

        public static readonly Color HairlineSoft = new Color(1f, 1f, 1f, 0.17f);            // Crisp subtle hairline
        public static readonly Color HairlineStrong = new Color(1f, 1f, 1f, 0.26f);          // Crisp defined card rim
        public static readonly Color HairlineGoldSubtle = new Color(0.941f, 0.714f, 0.298f, 0.48f);
        public static readonly Color WarmChalkHalo = new Color(0.965f, 0.945f, 0.898f, 0.56f);
        public static readonly Color CoolChalkHalo = new Color(0.84f, 0.92f, 0.98f, 0.50f);
        public static readonly Color GoldRevealHalo = new Color(0.96f, 0.78f, 0.42f, 0.62f);
        public static readonly Color SkylightWarm = new Color(1.000f, 0.955f, 0.865f, 0.22f);
        public static readonly Color SkylightCool = new Color(0.820f, 0.915f, 0.990f, 0.20f);
        public static readonly Color CourtTapeLine = new Color(0.965f, 0.945f, 0.898f, 0.26f);

        // Legacy alias mapped to Restrained Warm Gold so primary CTAs share Night Ticket Gold
        public static readonly Color Vermilion = new Color32(232, 168, 56, 255);             // #E8A838
        public static readonly Color VermilionHover = new Color32(245, 195, 96, 255);
        public static readonly Color Cyan = new Color32(103, 183, 232, 255);                 // #67B7E8 (B-Rank / Cool Accent)
        public static readonly Color Emerald = new Color32(92, 150, 122, 255);                // #5C967A (Mineral Patina-Jade)
        public static readonly Color Crimson = new Color32(206, 78, 62, 255);                 // #CE4E3E (Cinnabar-Vermilion)
        public static readonly Color CinnabarRival = new Color32(206, 78, 62, 255);           // #CE4E3E (Rival / Boss Accent)
        public static readonly Color TextPrimary = new Color32(252, 250, 245, 255);          // #FCFAF5 (Crisp Warm Ivory)
        public static readonly Color TextSecondary = new Color32(220, 225, 232, 255);        // #DCE1E8 (Bright Readable Silver)
        public static readonly Color TextMuted = new Color32(190, 197, 208, 255);            // #BEC5D0 (High-Contrast Subtitle Gray)
        public static readonly Color StatBarGray = new Color32(167, 172, 178, 255);          // #A7ACB2 (Neutral Stat Fill)
        public static readonly Color StatBarGrayDeep = new Color32(127, 133, 140, 255);      // #7F858C
        public static readonly Color DisabledSurface = new Color(0.11f, 0.13f, 0.16f, 0.78f);
        public static readonly Color CrimsonDisabledSurface = new Color(0.24f, 0.08f, 0.09f, 0.88f);
        public static readonly Color TerritoryAmberLeft = new Color(0.94f, 0.68f, 0.24f, 0.14f);
        public static readonly Color TerritoryCobaltRight = new Color(0.24f, 0.62f, 0.78f, 0.15f);

        private static readonly Dictionary<string, Sprite> PoseSpriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Sprite> HeadPortraitSpriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Sprite> ArenaSpriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<MetaIconKind, Sprite> IconSpriteCache = new Dictionary<MetaIconKind, Sprite>();
        private static readonly Dictionary<MetaIconKind, Sprite> FiniTactileIconCache = new Dictionary<MetaIconKind, Sprite>();
        private static readonly List<UnityEngine.Object> GeneratedObjects = new List<UnityEngine.Object>();

        private static Font cachedUiFont;
        private static Font cachedBoldUiFont;
        private static Sprite whiteQuadSprite;
        private static Sprite radialHaloSprite;
        private static Sprite skylightBeamSprite;
        private static Sprite groundedShadowSprite;
        private static Sprite edgeVignetteSprite;
        private static Sprite territoryLeftSprite;
        private static Sprite territoryRightSprite;
        private static Sprite roundedFillSprite;
        private static Sprite hairlineBorderSprite;
        private static Sprite pillFillSprite;
        private static Sprite pillBorderSprite;
        private static Sprite radialRingSprite;
        private static Sprite circleFillSprite;
        private static Sprite diagonalSheenSprite;
        private static Sprite volleyballSprite;
        private static Sprite fallbackSilhouetteSprite;
        private static Sprite finiNightSpotlightArenaSprite;
        private static Sprite finiPvEBackdropSprite;
        private static Sprite finiPvPDuelBackdropSprite;
        private static Sprite finiScoutingBackdropSprite;
        private static Sprite finiBagBackdropSprite;
        private static Sprite finiPlayersBackdropSprite;
        private static Sprite finiUpgradeBackdropSprite;
        private static Sprite finiHeroSpotlightSprite;
        private static Sprite finiFeaturedBustSprite;
        private static Sprite finiRivalCinnabarSprite;
        private static Sprite finiAbsCardSprite;
        private static Sprite finiSelectedAmberCardSprite;
        private static Sprite finiGoldPatchSprite;
        private static Sprite finiMineralBadgeSprite;
        private static Sprite finiMineralCrystalSprite;
        private static Sprite finiOctagonSocketSprite;
        private static Sprite finiOctagonSocketRimSprite;
        private static Sprite finiAmberBtnSprite;
        private static Sprite finiCharcoalBtnSprite;
        private static Sprite finiHudHousingSprite;
        private static readonly Dictionary<string, Sprite> CachedResourceSpriteMap =
            new Dictionary<string, Sprite>(128, StringComparer.Ordinal);
        private static readonly Dictionary<string, Presentation.Character.AthleteAppearanceProfile> CachedCharacterAppearanceMap =
            new Dictionary<string, Presentation.Character.AthleteAppearanceProfile>(64, StringComparer.Ordinal);
        private static readonly Dictionary<string, CharacterVisualProfile> CachedCharacterProfileFullMap =
            new Dictionary<string, CharacterVisualProfile>(64, StringComparer.Ordinal);
        private static readonly Dictionary<string, CharacterVisualProfile> CachedCharacterProfilePortraitMap =
            new Dictionary<string, CharacterVisualProfile>(64, StringComparer.Ordinal);
        private static readonly Dictionary<string, CharacterVisualProfile> CachedStageBossProfileFullMap =
            new Dictionary<string, CharacterVisualProfile>(16, StringComparer.Ordinal);
        private static readonly Dictionary<string, CharacterVisualProfile> CachedStageBossProfilePortraitMap =
            new Dictionary<string, CharacterVisualProfile>(16, StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCaches()
        {
            DestroyGeneratedObjects();
            PoseSpriteCache.Clear();
            HeadPortraitSpriteCache.Clear();
            ArenaSpriteCache.Clear();
            IconSpriteCache.Clear();
            FiniTactileIconCache.Clear();
            CachedResourceSpriteMap.Clear();
            CachedCharacterAppearanceMap.Clear();
            CachedCharacterProfileFullMap.Clear();
            CachedCharacterProfilePortraitMap.Clear();
            CachedStageBossProfileFullMap.Clear();
            CachedStageBossProfilePortraitMap.Clear();
            cachedUiFont = null;
            cachedBoldUiFont = null;
            whiteQuadSprite = null;
            radialHaloSprite = null;
            skylightBeamSprite = null;
            groundedShadowSprite = null;
            edgeVignetteSprite = null;
            territoryLeftSprite = null;
            territoryRightSprite = null;
            roundedFillSprite = null;
            hairlineBorderSprite = null;
            pillFillSprite = null;
            pillBorderSprite = null;
            radialRingSprite = null;
            circleFillSprite = null;
            diagonalSheenSprite = null;
            volleyballSprite = null;
            fallbackSilhouetteSprite = null;
            finiNightSpotlightArenaSprite = null;
            finiPvEBackdropSprite = null;
            finiPvPDuelBackdropSprite = null;
            finiScoutingBackdropSprite = null;
            finiBagBackdropSprite = null;
            finiPlayersBackdropSprite = null;
            finiUpgradeBackdropSprite = null;
            finiHeroSpotlightSprite = null;
            finiFeaturedBustSprite = null;
            finiRivalCinnabarSprite = null;
            finiAbsCardSprite = null;
            finiSelectedAmberCardSprite = null;
            finiGoldPatchSprite = null;
            finiMineralBadgeSprite = null;
            finiMineralCrystalSprite = null;
            finiOctagonSocketSprite = null;
            finiOctagonSocketRimSprite = null;
            finiAmberBtnSprite = null;
            finiCharcoalBtnSprite = null;
            finiHudHousingSprite = null;
        }

        private static void DestroyGeneratedObjects()
        {
            for (int i = 0; i < GeneratedObjects.Count; i++)
            {
                if (GeneratedObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(GeneratedObjects[i]);
                }
            }
            GeneratedObjects.Clear();
        }

        private static T TrackGenerated<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                obj.hideFlags = HideFlags.HideAndDontSave;
                GeneratedObjects.Add(obj);
            }
            return obj;
        }

        public static Font GetFont()
        {
            if (cachedUiFont != null) return cachedUiFont;
            if (!BypassPersistentSpriteLookup)
            {
                cachedUiFont = Resources.Load<Font>(PersistentSpritesResourcesFolder + "/fini_font_regular");
            }
            if (cachedUiFont == null)
            {
                cachedUiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (cachedUiFont == null)
            {
                cachedUiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return cachedUiFont;
        }

        public static Font GetBoldFont()
        {
            if (cachedBoldUiFont != null) return cachedBoldUiFont;
            if (!BypassPersistentSpriteLookup)
            {
                cachedBoldUiFont = Resources.Load<Font>(PersistentSpritesResourcesFolder + "/fini_font_semibold");
            }
            if (cachedBoldUiFont == null)
            {
                cachedBoldUiFont = GetFont();
            }
            return cachedBoldUiFont;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureFullResolutionQuality()
        {
            if (QualitySettings.globalTextureMipmapLimit > 0)
            {
                QualitySettings.globalTextureMipmapLimit = 0;
            }
        }

        private static Sprite LoadPersistentSpriteAsset(string assetName)
        {
            if (BypassPersistentSpriteLookup || string.IsNullOrEmpty(assetName)) return null;
            return Resources.Load<Sprite>(PersistentSpritesResourcesFolder + "/" + assetName);
        }

        public static Sprite GetWhiteSprite()
        {
            if (whiteQuadSprite != null) return whiteQuadSprite;
            whiteQuadSprite = LoadPersistentSpriteAsset("white_quad");
            if (whiteQuadSprite != null) return whiteQuadSprite;
            var tex = TrackGenerated(new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[16];
            for (int i = 0; i < 16; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            whiteQuadSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f));
            return whiteQuadSprite;
        }

        public static Sprite GetCharacterPoseSprite(string spritePose)
        {
            string key = NormalizePoseKey(spritePose);
            if (PoseSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string animeKey = key == "opponent" ? "athlete_s_ryuji"
                            : (key == "jump" ? "athlete_s_shinji"
                            : (key == "serve" ? "athlete_s_akira"
                            : (key == "bump" ? "athlete_ss_nam" : "athlete_ss_thanh")));
            Sprite animeFull = LoadOverhaulFullBody(animeKey) ?? LoadOverhaulFullBody("athlete_ss_thanh");
            if (animeFull != null)
            {
                PoseSpriteCache[key] = animeFull;
                return animeFull;
            }

            string resourcePath = MapPoseToResourcePath(key);
            Sprite loaded = LoadSpriteFromResources(resourcePath, new Vector2(0.5f, 0.04f));
            if (loaded == null && !string.Equals(resourcePath, "MetaUI/char_idle", StringComparison.Ordinal))
            {
                loaded = LoadSpriteFromResources("MetaUI/char_idle", new Vector2(0.5f, 0.04f));
            }
            if (loaded == null)
            {
                loaded = GetFallbackSilhouetteSprite();
            }

            PoseSpriteCache[key] = loaded;
            return loaded;
        }

        public static Sprite GetArenaSprite(string environment)
        {
            string key = !string.IsNullOrWhiteSpace(environment) &&
                         environment.IndexOf("stadium", StringComparison.OrdinalIgnoreCase) >= 0
                ? "Stadium"
                : "Gym";

            if (ArenaSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite persistent = LoadPersistentSpriteAsset("arena_" + key.ToLowerInvariant());
            if (persistent != null)
            {
                ArenaSpriteCache[key] = persistent;
                return persistent;
            }

            string resourcePath = key == "Stadium" ? "MetaUI/alt_arena_bg" : "MetaUI/court_arena_1920";
            Sprite loaded = LoadSpriteFromResources(resourcePath, new Vector2(0.5f, 0.5f));
            if (loaded == null)
            {
                loaded = GetWhiteSprite();
            }

            ArenaSpriteCache[key] = loaded;
            return loaded;
        }

        public static Sprite GetVolleyballSprite()
        {
            if (volleyballSprite != null) return volleyballSprite;
            volleyballSprite = LoadPersistentSpriteAsset("volleyball_icon");
            if (volleyballSprite != null) return volleyballSprite;
            volleyballSprite = LoadSpriteFromResources("MetaUI/volleyball_icon", new Vector2(0.5f, 0.5f));
            if (volleyballSprite == null)
            {
                volleyballSprite = GetIconSprite(MetaIconKind.Play);
            }
            return volleyballSprite;
        }

        private static string NormalizePoseKey(string spritePose)
        {
            if (string.IsNullOrWhiteSpace(spritePose)) return "idle";
            string trimmed = spritePose.Trim().ToLowerInvariant();
            if (trimmed.Contains("spike")) return "spike";
            if (trimmed.Contains("jump")) return "jump";
            if (trimmed.Contains("serve")) return "serve";
            if (trimmed.Contains("opponent") || trimmed.Contains("block") || trimmed.Contains("rival")) return "opponent";
            return "idle";
        }

        private static string MapPoseToResourcePath(string normalizedKey)
        {
            switch (normalizedKey)
            {
                case "spike": return "MetaUI/char_spike_strong";
                case "jump": return "MetaUI/char_jump";
                case "serve": return "MetaUI/char_serve";
                case "opponent": return "MetaUI/char_opponent";
                default: return "MetaUI/char_idle";
            }
        }

        private static Sprite LoadSpriteFromResources(string resourcePath, Vector2 pivot)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                Sprite created = TrackGenerated(Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    pivot,
                    100f,
                    0u,
                    SpriteMeshType.FullRect));
                return created;
            }

            Sprite directSprite = Resources.Load<Sprite>(resourcePath);
            return directSprite;
        }

        private static Sprite GetFallbackSilhouetteSprite()
        {
            if (fallbackSilhouetteSprite != null) return fallbackSilhouetteSprite;
            const int w = 128;
            const int h = 256;
            var tex = TrackGenerated(new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float head = SdfCircle(nx, (ny - 0.84f) * 2f, 0.18f);
                    float torso = SdfCapsule(nx, ny, 0f, 0.46f, 0f, 0.72f, 0.19f);
                    float leftLeg = SdfCapsule(nx, ny, -0.09f, 0.44f, -0.14f, 0.04f, 0.08f);
                    float rightLeg = SdfCapsule(nx, ny, 0.09f, 0.44f, 0.14f, 0.04f, 0.08f);
                    float leftArm = SdfCapsule(nx, ny, -0.18f, 0.70f, -0.34f, 0.46f, 0.065f);
                    float rightArm = SdfCapsule(nx, ny, 0.18f, 0.70f, 0.34f, 0.48f, 0.065f);
                    float d = Mathf.Min(Mathf.Min(head, torso), Mathf.Min(Mathf.Min(leftLeg, rightLeg), Mathf.Min(leftArm, rightArm)));
                    float a = Mathf.Clamp01(0.5f - d * 42f);
                    pixels[y * w + x] = new Color32(12, 14, 20, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            fallbackSilhouetteSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.04f), 100f));
            return fallbackSilhouetteSprite;
        }

        // =====================================================================
        // PROCEDURAL LIGHTING, VIGNETTE, SHADOW & 9-SLICE FRAME SPRITES
        // =====================================================================
        public static Sprite GetRadialHaloSprite()
        {
            if (radialHaloSprite != null) return radialHaloSprite;
            radialHaloSprite = LoadPersistentSpriteAsset("radial_halo");
            if (radialHaloSprite != null) return radialHaloSprite;
            var tex = TrackGenerated(new Texture2D(HaloTexSize, HaloTexSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[HaloTexSize * HaloTexSize];
            float invHalf = 2f / (HaloTexSize - 1f);
            for (int y = 0; y < HaloTexSize; y++)
            {
                float dy = (y * invHalf - 1f);
                for (int x = 0; x < HaloTexSize; x++)
                {
                    float dx = (x * invHalf - 1f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = r >= 1f ? 0f : Mathf.Pow(1f - r, 2.2f);
                    pixels[y * HaloTexSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            radialHaloSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, HaloTexSize, HaloTexSize), new Vector2(0.5f, 0.5f), 100f));
            return radialHaloSprite;
        }

        public static Sprite GetSkylightBeamSprite()
        {
            if (skylightBeamSprite != null) return skylightBeamSprite;
            skylightBeamSprite = LoadPersistentSpriteAsset("skylight_beam");
            if (skylightBeamSprite != null) return skylightBeamSprite;
            var tex = TrackGenerated(new Texture2D(BeamTexWidth, BeamTexHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[BeamTexWidth * BeamTexHeight];
            for (int y = 0; y < BeamTexHeight; y++)
            {
                float v = y / (float)(BeamTexHeight - 1); // 0 = bottom (floor), 1 = top (ceiling)
                float halfSpan = Mathf.Lerp(0.49f, 0.26f, v);
                float verticalFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v * 1.15f)) * Mathf.Lerp(0.32f, 1f, v);
                for (int x = 0; x < BeamTexWidth; x++)
                {
                    float u = x / (float)(BeamTexWidth - 1);
                    float nx = Mathf.Abs(u - 0.5f) / Mathf.Max(0.05f, halfSpan);
                    float horizFade = nx >= 1f ? 0f : Mathf.Pow(1f - nx, 1.9f);
                    float alpha = Mathf.Clamp01(horizFade * verticalFade);
                    pixels[y * BeamTexWidth + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            skylightBeamSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, BeamTexWidth, BeamTexHeight), new Vector2(0.5f, 0.5f), 100f));
            return skylightBeamSprite;
        }

        public static Sprite GetGroundedShadowSprite()
        {
            if (groundedShadowSprite != null) return groundedShadowSprite;
            groundedShadowSprite = LoadPersistentSpriteAsset("ground_shadow");
            if (groundedShadowSprite != null) return groundedShadowSprite;
            var tex = TrackGenerated(new Texture2D(ShadowTexWidth, ShadowTexHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[ShadowTexWidth * ShadowTexHeight];
            for (int y = 0; y < ShadowTexHeight; y++)
            {
                float v = y / (float)(ShadowTexHeight - 1);
                for (int x = 0; x < ShadowTexWidth; x++)
                {
                    float u = x / (float)(ShadowTexWidth - 1);
                    // Tight contact occlusion directly under feet
                    float cdx = (u - 0.47f) / 0.23f;
                    float cdy = (v - 0.54f) / 0.26f;
                    float cr = Mathf.Sqrt(cdx * cdx + cdy * cdy);
                    float contactAlpha = cr >= 1f ? 0f : Mathf.Pow(1f - cr, 1.75f) * 0.72f;

                    // Soft directional cast shadow across the court floor
                    float sdx = (u - 0.55f) / 0.45f;
                    float sdy = (v - 0.44f) / 0.42f;
                    float sr = Mathf.Sqrt(sdx * sdx + sdy * sdy);
                    float castAlpha = sr >= 1f ? 0f : Mathf.Pow(1f - sr, 2.0f) * 0.38f;

                    float combined = Mathf.Clamp01(1f - (1f - contactAlpha) * (1f - castAlpha));
                    pixels[y * ShadowTexWidth + x] = new Color32(4, 6, 10, (byte)Mathf.RoundToInt(combined * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            groundedShadowSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, ShadowTexWidth, ShadowTexHeight), new Vector2(0.5f, 0.5f), 100f));
            return groundedShadowSprite;
        }

        public static Sprite GetEdgeVignetteSprite()
        {
            if (edgeVignetteSprite != null) return edgeVignetteSprite;
            edgeVignetteSprite = LoadPersistentSpriteAsset("edge_vignette");
            if (edgeVignetteSprite != null) return edgeVignetteSprite;
            var tex = TrackGenerated(new Texture2D(VignetteTexWidth, VignetteTexHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[VignetteTexWidth * VignetteTexHeight];
            for (int y = 0; y < VignetteTexHeight; y++)
            {
                float v = y / (float)(VignetteTexHeight - 1);
                float topBottom = Mathf.Max(
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.20f - v) / 0.20f)) * 0.52f,
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - 0.82f) / 0.18f)) * 0.44f);
                for (int x = 0; x < VignetteTexWidth; x++)
                {
                    float u = x / (float)(VignetteTexWidth - 1);
                    float left = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.32f - u) / 0.32f)) * 0.72f;
                    float right = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.68f) / 0.32f)) * 0.72f;
                    float edge = Mathf.Max(Mathf.Max(left, right), topBottom);
                    pixels[y * VignetteTexWidth + x] = new Color32(8, 12, 20, (byte)Mathf.RoundToInt(Mathf.Clamp01(edge) * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            edgeVignetteSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, VignetteTexWidth, VignetteTexHeight), new Vector2(0.5f, 0.5f), 100f));
            return edgeVignetteSprite;
        }

        public static Sprite GetTerritoryWashSprite(bool leftOrigin)
        {
            if (leftOrigin && territoryLeftSprite != null) return territoryLeftSprite;
            if (!leftOrigin && territoryRightSprite != null) return territoryRightSprite;
            Sprite persistent = LoadPersistentSpriteAsset(leftOrigin ? "territory_left" : "territory_right");
            if (persistent != null)
            {
                if (leftOrigin) territoryLeftSprite = persistent;
                else territoryRightSprite = persistent;
                return persistent;
            }

            var tex = TrackGenerated(new Texture2D(TerritoryTexWidth, TerritoryTexHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[TerritoryTexWidth * TerritoryTexHeight];
            for (int y = 0; y < TerritoryTexHeight; y++)
            {
                for (int x = 0; x < TerritoryTexWidth; x++)
                {
                    float u = x / (float)(TerritoryTexWidth - 1);
                    float t = leftOrigin ? (1f - u) : u;
                    float a = Mathf.Pow(Mathf.Clamp01(t), 1.35f);
                    pixels[y * TerritoryTexWidth + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            Sprite s = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, TerritoryTexWidth, TerritoryTexHeight), new Vector2(0.5f, 0.5f), 100f));
            if (leftOrigin) territoryLeftSprite = s;
            else territoryRightSprite = s;
            return s;
        }

        public static Sprite GetRoundedFillSprite()
        {
            if (roundedFillSprite != null) return roundedFillSprite;
            roundedFillSprite = LoadPersistentSpriteAsset("panel_rounded");
            if (roundedFillSprite != null) return roundedFillSprite;
            roundedFillSprite = BuildNineSliceRoundedSprite(FrameTexSize, FrameCornerRadius, 0f, fillInterior: true, slice: FrameSliceBorder);
            return roundedFillSprite;
        }

        public static Sprite GetHairlineBorderSprite()
        {
            if (hairlineBorderSprite != null) return hairlineBorderSprite;
            hairlineBorderSprite = LoadPersistentSpriteAsset("panel_border");
            if (hairlineBorderSprite != null) return hairlineBorderSprite;
            hairlineBorderSprite = BuildNineSliceRoundedSprite(FrameTexSize, FrameCornerRadius, FrameBorderThickness, fillInterior: false, slice: FrameSliceBorder);
            return hairlineBorderSprite;
        }

        public static Sprite GetPillFillSprite()
        {
            if (pillFillSprite != null) return pillFillSprite;
            pillFillSprite = LoadPersistentSpriteAsset("pill_fill");
            if (pillFillSprite != null) return pillFillSprite;
            pillFillSprite = BuildNineSliceRoundedSprite(FrameTexSize, 56f, 0f, fillInterior: true, slice: 64);
            return pillFillSprite;
        }

        public static Sprite GetPillBorderSprite()
        {
            if (pillBorderSprite != null) return pillBorderSprite;
            pillBorderSprite = LoadPersistentSpriteAsset("pill_border");
            if (pillBorderSprite != null) return pillBorderSprite;
            pillBorderSprite = BuildNineSliceRoundedSprite(FrameTexSize, 56f, 2.4f, fillInterior: false, slice: 64);
            return pillBorderSprite;
        }

        // =====================================================================
        // FINI YANG 4-RULE PHYSICAL ABS, WOVEN TWILL, SPOTLIGHT & TACTILE ICONS
        // =====================================================================
        private static Sprite LoadFiniResourceSprite(string assetName, Vector2 pivot, float ppu, Vector4 border)
        {
            string fullPath = PersistentSpritesResourcesFolder + "/" + assetName;
            Sprite s = !BypassPersistentSpriteLookup ? Resources.Load<Sprite>(fullPath) : null;
            if (s != null && (border == Vector4.zero || s.border != Vector4.zero))
            {
                return s;
            }

            Texture2D tex = Resources.Load<Texture2D>(fullPath);
            if (tex != null)
            {
                Sprite created = TrackGenerated(Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    pivot,
                    ppu,
                    0u,
                    SpriteMeshType.FullRect,
                    border));
                created.name = assetName;
                return created;
            }
            return s;
        }

        public static Sprite GetFiniNightSpotlightArenaSprite()
        {
            if (finiNightSpotlightArenaSprite != null) return finiNightSpotlightArenaSprite;
            finiNightSpotlightArenaSprite = Resources.Load<Sprite>("Overhaul/Arenas/arena_night_hub");
            if (finiNightSpotlightArenaSprite == null)
            {
                finiNightSpotlightArenaSprite = LoadFiniResourceSprite("fini_arena_night_spotlight", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            }
            if (finiNightSpotlightArenaSprite == null)
            {
                finiNightSpotlightArenaSprite = GetArenaSprite("Gym");
            }
            return finiNightSpotlightArenaSprite;
        }

        public static Sprite GetFiniPvEBackdropSprite()
        {
            if (finiPvEBackdropSprite != null) return finiPvEBackdropSprite;
            finiPvEBackdropSprite = Resources.Load<Sprite>("Overhaul/Arenas/arena_pvp_duel");
            if (finiPvEBackdropSprite == null)
            {
                finiPvEBackdropSprite = LoadFiniResourceSprite("fini_arena_pve_obsidian", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            }
            if (finiPvEBackdropSprite == null)
            {
                finiPvEBackdropSprite = GetFiniNightSpotlightArenaSprite();
            }
            return finiPvEBackdropSprite;
        }

        public static Sprite GetFiniPvPDuelBackdropSprite()
        {
            if (finiPvPDuelBackdropSprite != null) return finiPvPDuelBackdropSprite;
            finiPvPDuelBackdropSprite = Resources.Load<Sprite>("Overhaul/Arenas/arena_pvp_duel");
            if (finiPvPDuelBackdropSprite == null)
            {
                finiPvPDuelBackdropSprite = LoadFiniResourceSprite("fini_arena_pvp_duel", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            }
            if (finiPvPDuelBackdropSprite == null)
            {
                finiPvPDuelBackdropSprite = GetFiniNightSpotlightArenaSprite();
            }
            return finiPvPDuelBackdropSprite;
        }

        public static Sprite GetFiniScoutingBackdropSprite()
        {
            if (finiScoutingBackdropSprite != null) return finiScoutingBackdropSprite;
            finiScoutingBackdropSprite = Resources.Load<Sprite>("Overhaul/Arenas/arena_night_hub");
            if (finiScoutingBackdropSprite == null)
            {
                finiScoutingBackdropSprite = LoadFiniResourceSprite("fini_arena_scouting_spotlight", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            }
            if (finiScoutingBackdropSprite == null)
            {
                finiScoutingBackdropSprite = GetFiniNightSpotlightArenaSprite();
            }
            return finiScoutingBackdropSprite;
        }

        public static Sprite GetFiniBagBackdropSprite()
        {
            if (finiBagBackdropSprite != null) return finiBagBackdropSprite;
            finiBagBackdropSprite = LoadFiniResourceSprite("fini_arena_bag_obsidian", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            if (finiBagBackdropSprite == null)
            {
                finiBagBackdropSprite = GetFiniNightSpotlightArenaSprite();
            }
            return finiBagBackdropSprite;
        }

        public static Sprite GetFiniPlayersBackdropSprite()
        {
            if (finiPlayersBackdropSprite != null) return finiPlayersBackdropSprite;
            finiPlayersBackdropSprite = LoadFiniResourceSprite("fini_arena_players_obsidian", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            if (finiPlayersBackdropSprite == null)
            {
                finiPlayersBackdropSprite = GetFiniBagBackdropSprite();
            }
            return finiPlayersBackdropSprite;
        }

        public static Sprite GetFiniUpgradeBackdropSprite()
        {
            if (finiUpgradeBackdropSprite != null) return finiUpgradeBackdropSprite;
            finiUpgradeBackdropSprite = LoadFiniResourceSprite("fini_arena_upgrade_spotlight", new Vector2(0.5f, 0.5f), 100f, Vector4.zero);
            if (finiUpgradeBackdropSprite == null)
            {
                finiUpgradeBackdropSprite = GetFiniNightSpotlightArenaSprite();
            }
            return finiUpgradeBackdropSprite;
        }

        public static Sprite GetCharacterHeadPortraitSprite(string spritePose)
        {
            string key = NormalizePoseKey(spritePose);
            if (HeadPortraitSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string animeKey = key == "opponent" ? "athlete_s_ryuji"
                            : (key == "jump" ? "athlete_s_shinji"
                            : (key == "serve" ? "athlete_s_akira"
                            : (key == "bump" ? "athlete_ss_nam" : "athlete_ss_thanh")));
            Sprite head = LoadOverhaulPortrait(animeKey) ?? LoadOverhaulPortrait("athlete_ss_thanh");
            if (head == null)
            {
                head = LoadFiniResourceSprite("fini_head_" + key, new Vector2(0.5f, 0f), 200f, Vector4.zero);
            }
            HeadPortraitSpriteCache[key] = head;
            return head;
        }

        public static Sprite GetFiniHeroSpotlightSprite()
        {
            if (finiHeroSpotlightSprite != null) return finiHeroSpotlightSprite;
            finiHeroSpotlightSprite = LoadOverhaulFullBody("athlete_ss_thanh")
                ?? LoadFiniResourceSprite("fini_hero_spotlight", new Vector2(0.5f, 0.02f), 100f, Vector4.zero)
                ?? GetCharacterPoseSprite("serve");
            return finiHeroSpotlightSprite;
        }

        public static Sprite GetFiniFeaturedBustSprite()
        {
            if (finiFeaturedBustSprite != null) return finiFeaturedBustSprite;
            finiFeaturedBustSprite = LoadOverhaulPortrait("athlete_ss_thanh")
                ?? LoadFiniResourceSprite("fini_featured_bust", new Vector2(0.5f, 0f), 100f, Vector4.zero)
                ?? GetCharacterPoseSprite("spike");
            return finiFeaturedBustSprite;
        }

        public static Sprite GetFiniRivalCinnabarSprite()
        {
            if (finiRivalCinnabarSprite != null) return finiRivalCinnabarSprite;
            finiRivalCinnabarSprite = LoadOverhaulFullBody("athlete_s_ryuji")
                ?? LoadFiniResourceSprite("fini_rival_cinnabar", new Vector2(0.5f, 0.02f), 100f, Vector4.zero)
                ?? GetCharacterPoseSprite("opponent");
            return finiRivalCinnabarSprite;
        }

        public static Sprite GetFiniAbsCardSprite()
        {
            if (finiAbsCardSprite != null) return finiAbsCardSprite;
            finiAbsCardSprite = LoadFiniResourceSprite("fini_abs_card", new Vector2(0.5f, 0.5f), 200f, new Vector4(64f, 64f, 64f, 64f));
            if (finiAbsCardSprite == null) finiAbsCardSprite = GetRoundedFillSprite();
            return finiAbsCardSprite;
        }

        public static Sprite GetFiniSelectedAmberCardSprite()
        {
            if (finiSelectedAmberCardSprite != null) return finiSelectedAmberCardSprite;
            finiSelectedAmberCardSprite = LoadFiniResourceSprite("fini_card_selected_amber", new Vector2(0.5f, 0.5f), 200f, new Vector4(48f, 48f, 48f, 48f));
            if (finiSelectedAmberCardSprite == null) finiSelectedAmberCardSprite = GetFiniAbsCardSprite();
            return finiSelectedAmberCardSprite;
        }

        public static Sprite GetFiniGoldPatchSprite()
        {
            if (finiGoldPatchSprite != null) return finiGoldPatchSprite;
            finiGoldPatchSprite = LoadFiniResourceSprite("fini_gold_patch", new Vector2(0.5f, 0.5f), 200f, new Vector4(40f, 40f, 40f, 40f));
            if (finiGoldPatchSprite == null) finiGoldPatchSprite = GetRoundedFillSprite();
            return finiGoldPatchSprite;
        }

        public static Sprite GetFiniMineralBadgeSprite()
        {
            if (finiMineralBadgeSprite != null) return finiMineralBadgeSprite;
            finiMineralBadgeSprite = LoadFiniResourceSprite("fini_mineral_badge", new Vector2(0.5f, 0.5f), 200f, new Vector4(28f, 28f, 28f, 28f));
            if (finiMineralBadgeSprite == null) finiMineralBadgeSprite = GetFiniGoldPatchSprite();
            return finiMineralBadgeSprite;
        }

        public static Sprite GetFiniMineralCrystalSprite()
        {
            if (finiMineralCrystalSprite != null) return finiMineralCrystalSprite;
            finiMineralCrystalSprite = LoadFiniResourceSprite("fini_mineral_crystal", new Vector2(0.5f, 0.5f), 200f, Vector4.zero);
            if (finiMineralCrystalSprite == null) finiMineralCrystalSprite = GetIconSprite(MetaIconKind.Diamond);
            return finiMineralCrystalSprite;
        }

        public static Sprite GetFiniOctagonSocketSprite()
        {
            if (finiOctagonSocketSprite != null) return finiOctagonSocketSprite;
            finiOctagonSocketSprite = LoadFiniResourceSprite("fini_octagon_socket", new Vector2(0.5f, 0.5f), 200f, Vector4.zero);
            if (finiOctagonSocketSprite == null) finiOctagonSocketSprite = GetCircleFillSprite();
            return finiOctagonSocketSprite;
        }

        public static Sprite GetFiniOctagonSocketRimSprite()
        {
            if (finiOctagonSocketRimSprite != null) return finiOctagonSocketRimSprite;
            finiOctagonSocketRimSprite = LoadFiniResourceSprite("fini_octagon_socket_rim", new Vector2(0.5f, 0.5f), 200f, Vector4.zero);
            if (finiOctagonSocketRimSprite == null) finiOctagonSocketRimSprite = GetRadialRingSprite();
            return finiOctagonSocketRimSprite;
        }

        public static Sprite GetFiniAmberButtonSprite()
        {
            if (finiAmberBtnSprite != null) return finiAmberBtnSprite;
            finiAmberBtnSprite = LoadFiniResourceSprite("fini_btn_amber", new Vector2(0.5f, 0.5f), 200f, new Vector4(42f, 46f, 42f, 34f));
            if (finiAmberBtnSprite == null) finiAmberBtnSprite = GetRoundedFillSprite();
            return finiAmberBtnSprite;
        }

        public static Sprite GetFiniCharcoalButtonSprite()
        {
            if (finiCharcoalBtnSprite != null) return finiCharcoalBtnSprite;
            finiCharcoalBtnSprite = LoadFiniResourceSprite("fini_btn_charcoal", new Vector2(0.5f, 0.5f), 200f, new Vector4(40f, 46f, 40f, 34f));
            if (finiCharcoalBtnSprite == null) finiCharcoalBtnSprite = GetRoundedFillSprite();
            return finiCharcoalBtnSprite;
        }

        public static Sprite GetFiniHudHousingSprite()
        {
            if (finiHudHousingSprite != null) return finiHudHousingSprite;
            finiHudHousingSprite = LoadFiniResourceSprite("fini_hud_housing", new Vector2(0.5f, 0.5f), 200f, new Vector4(36f, 36f, 36f, 36f));
            if (finiHudHousingSprite == null) finiHudHousingSprite = GetRoundedFillSprite();
            return finiHudHousingSprite;
        }

        public static Sprite GetFiniTactileIconSprite(MetaIconKind kind)
        {
            if (FiniTactileIconCache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string assetName = null;
            switch (kind)
            {
                case MetaIconKind.Home: assetName = "fini_icon_home"; break;
                case MetaIconKind.ScoutCard: assetName = "fini_icon_scout"; break;
                case MetaIconKind.Players: assetName = "fini_icon_players"; break;
                case MetaIconKind.StoneCube:
                case MetaIconKind.Shop: assetName = "fini_icon_bag"; break;
                case MetaIconKind.Settings: assetName = "fini_icon_settings"; break;
                case MetaIconKind.Swords: assetName = "fini_icon_swords"; break;
                case MetaIconKind.Exp: assetName = "fini_icon_exp"; break;
                case MetaIconKind.Gold: assetName = "fini_icon_gold"; break;
                case MetaIconKind.Diamond: assetName = "fini_icon_diamond"; break;
                case MetaIconKind.Lock: assetName = "fini_icon_lock"; break;
                case MetaIconKind.Info: assetName = "fini_icon_info"; break;
                case MetaIconKind.Dice: assetName = "fini_icon_dice"; break;
                case MetaIconKind.StarFilled: assetName = "fini_icon_star_filled"; break;
                case MetaIconKind.StarEmpty: assetName = "fini_icon_star_empty"; break;
                case MetaIconKind.Back: assetName = "fini_icon_back"; break;
                case MetaIconKind.Check: assetName = "fini_icon_check"; break;
            }

            Sprite loaded = !string.IsNullOrEmpty(assetName)
                ? LoadFiniResourceSprite(assetName, new Vector2(0.5f, 0.5f), 200f, Vector4.zero)
                : null;
            if (loaded == null)
            {
                loaded = GetIconSprite(kind);
            }

            FiniTactileIconCache[kind] = loaded;
            return loaded;
        }

        public static Image CreateFiniSlicedImage(
            string name,
            Transform parent,
            Sprite nineSliceSprite,
            Color tint,
            float ppuMultiplier = 1.0f,
            bool raycastTarget = false)
        {
            var img = CreateImage(name, parent, nineSliceSprite, tint, raycastTarget);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            return img;
        }

        public static Button CreateFiniTactileButton(
            string name,
            Transform parent,
            Sprite nineSliceSprite,
            Color surfaceTint,
            string label,
            Color textColor,
            int fontSize,
            float ppuMultiplier,
            out Image bgImage,
            out Text labelText)
        {
            bgImage = CreateFiniSlicedImage(name, parent, nineSliceSprite, surfaceTint, ppuMultiplier, raycastTarget: true);
            var btn = bgImage.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImage;

            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.10f, 1.09f, 1.07f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.86f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.52f, 0.52f, 0.55f, 0.68f);
            cb.fadeDuration = 0.07f;
            btn.colors = cb;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            labelText = null;
            if (!string.IsNullOrEmpty(label))
            {
                labelText = CreateText("Label", bgImage.transform, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter, exactSize: true);
                StretchFull(labelText.rectTransform, 8f);
            }
            return btn;
        }

        public static Image CreateFiniTactileIcon(string name, Transform parent, MetaIconKind kind, Vector2 size, Color tint)
        {
            var img = CreateImage(name, parent, GetFiniTactileIconSprite(kind), tint, false);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        public static Sprite GetRadialRingSprite()
        {
            if (radialRingSprite != null) return radialRingSprite;
            radialRingSprite = LoadPersistentSpriteAsset("radial_ring");
            if (radialRingSprite != null) return radialRingSprite;
            var tex = TrackGenerated(new Texture2D(RingTexSize, RingTexSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[RingTexSize * RingTexSize];
            float inv = 2f / (RingTexSize - 1f);
            const float outerR = 0.96f;
            const float innerR = 0.85f;
            const float aa = 0.0085f;

            for (int y = 0; y < RingTexSize; y++)
            {
                float py = y * inv - 1f;
                for (int x = 0; x < RingTexSize; x++)
                {
                    float px = x * inv - 1f;
                    float r = Mathf.Sqrt(px * px + py * py);
                    float outerMask = Mathf.SmoothStep(0f, 1f, (outerR + aa - r) / (2f * aa));
                    float innerMask = Mathf.SmoothStep(0f, 1f, (r - (innerR - aa)) / (2f * aa));
                    float alpha = Mathf.Clamp01(outerMask * innerMask);
                    pixels[y * RingTexSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            radialRingSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, RingTexSize, RingTexSize), new Vector2(0.5f, 0.5f), 200f));
            return radialRingSprite;
        }

        public static Sprite GetCircleFillSprite()
        {
            if (circleFillSprite != null) return circleFillSprite;
            circleFillSprite = LoadPersistentSpriteAsset("circle_fill");
            if (circleFillSprite != null) return circleFillSprite;
            const int sz = 256;
            var tex = TrackGenerated(new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[sz * sz];
            float inv = 2f / (sz - 1f);
            for (int y = 0; y < sz; y++)
            {
                float py = y * inv - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float px = x * inv - 1f;
                    float r = Mathf.Sqrt(px * px + py * py);
                    float a = Mathf.SmoothStep(0f, 1f, (0.97f - r) / 0.015f);
                    pixels[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            circleFillSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 200f));
            return circleFillSprite;
        }

        public static Sprite GetDiagonalSheenSprite()
        {
            if (diagonalSheenSprite != null) return diagonalSheenSprite;
            diagonalSheenSprite = LoadPersistentSpriteAsset("foil_sheen");
            if (diagonalSheenSprite != null) return diagonalSheenSprite;
            const int sz = 64;
            var tex = TrackGenerated(new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)(sz - 1);
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)(sz - 1);
                    float diag = Mathf.Abs((u - 0.5f) + (v - 0.5f) * 0.52f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - diag / 0.28f), 2.2f);
                    pixels[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            diagonalSheenSprite = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f));
            return diagonalSheenSprite;
        }

        private static Sprite BuildNineSliceRoundedSprite(int size, float radius, float borderPx, bool fillInterior, int slice)
        {
            var tex = TrackGenerated(new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            Vector2 halfBox = new Vector2(half - 0.5f, half - 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float dist = SdfRoundedBox(p, halfBox, radius);
                    float alpha;
                    if (fillInterior)
                    {
                        alpha = Mathf.Clamp01(0.5f - dist * 1.35f);
                    }
                    else
                    {
                        float outer = Mathf.Clamp01(0.5f - dist * 1.45f);
                        float inner = Mathf.Clamp01(0.5f - (dist + borderPx) * 1.45f);
                        alpha = Mathf.Clamp01(outer - inner);
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return TrackGenerated(Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                200f,
                0u,
                SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice)));
        }

        // =====================================================================
        // 18 PROCEDURAL ANTI-ALIASED VECTOR ICONS (64x64, ZERO EMOJI DEPENDENCY)
        // =====================================================================
        public static Sprite GetIconSprite(MetaIconKind kind)
        {
            if (IconSpriteCache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite persistent = LoadPersistentSpriteAsset("icon_" + kind.ToString().ToLowerInvariant());
            if (persistent != null)
            {
                IconSpriteCache[kind] = persistent;
                return persistent;
            }

            var tex = TrackGenerated(new Texture2D(IconTexSize, IconTexSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            });
            var pixels = new Color32[IconTexSize * IconTexSize];
            const float inv = 2f / (IconTexSize - 1f);

            for (int y = 0; y < IconTexSize; y++)
            {
                float py = y * inv - 1f;
                for (int x = 0; x < IconTexSize; x++)
                {
                    float px = x * inv - 1f;
                    float alpha = EvaluateIconAlpha(kind, px, py);
                    pixels[y * IconTexSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            Sprite created = TrackGenerated(Sprite.Create(tex, new Rect(0, 0, IconTexSize, IconTexSize), new Vector2(0.5f, 0.5f), 100f));
            IconSpriteCache[kind] = created;
            return created;
        }

        private static float EvaluateIconAlpha(MetaIconKind kind, float x, float y)
        {
            const float aa = 0.014f;
            switch (kind)
            {
                case MetaIconKind.Gold:
                {
                    // Coin with inner ring and vertical emblem bar
                    float outer = FillSdf(SdfCircle(x, y, 0.76f), aa);
                    float ringCut = FillSdf(SdfCircle(x, y, 0.56f), aa);
                    float innerCore = FillSdf(SdfCircle(x, y, 0.42f), aa);
                    float innerCut = FillSdf(SdfCircle(x, y, 0.28f), aa);
                    float bar = FillSdf(SdfCapsule(x, y, 0f, -0.34f, 0f, 0.34f, 0.075f), aa);
                    return Mathf.Clamp01(outer - ringCut * 0.65f + (innerCore - innerCut) * 0.75f + bar * 0.85f);
                }
                case MetaIconKind.Exp:
                {
                    // Upward lightning/chevron training badge
                    float hex = FillSdf(SdfRegularPolygon(x, y, 0.76f, 6), aa);
                    float hexInner = FillSdf(SdfRegularPolygon(x, y, 0.60f, 6), aa);
                    float border = Mathf.Clamp01(hex - hexInner);
                    float chev1 = Mathf.Min(SdfCapsule(x, y, -0.30f, -0.02f, 0f, 0.28f, 0.085f), SdfCapsule(x, y, 0f, 0.28f, 0.30f, -0.02f, 0.085f));
                    float chev2 = Mathf.Min(SdfCapsule(x, y, -0.30f, -0.30f, 0f, 0.00f, 0.085f), SdfCapsule(x, y, 0f, 0.00f, 0.30f, -0.30f, 0.085f));
                    return Mathf.Clamp01(border + FillSdf(Mathf.Min(chev1, chev2), aa));
                }
                case MetaIconKind.Diamond:
                {
                    // Faceted rhombus gem
                    float d = (Mathf.Abs(x) * 1.18f + Mathf.Abs(y) * 0.92f) - 0.78f;
                    float outer = FillSdf(d, aa);
                    float innerFacet = Mathf.Abs((Mathf.Abs(x) * 1.18f + Mathf.Abs(y) * 0.92f) - 0.42f) - 0.045f;
                    float crossLine = Mathf.Abs(y - 0.16f) - 0.035f;
                    float facetCut = FillSdf(Mathf.Min(innerFacet, Mathf.Max(crossLine, d + 0.14f)), aa) * 0.35f;
                    return Mathf.Clamp01(outer - facetCut);
                }
                case MetaIconKind.StarFilled:
                {
                    return FillSdf(SdfStar5(x, y, 0.78f, 0.34f), aa);
                }
                case MetaIconKind.StarEmpty:
                {
                    float d = SdfStar5(x, y, 0.78f, 0.34f);
                    return StrokeSdf(d, 0.075f, aa);
                }
                case MetaIconKind.Lock:
                {
                    float body = SdfRoundedBox(new Vector2(x, y + 0.22f), new Vector2(0.52f, 0.40f), 0.10f);
                    float shackleOuter = SdfCircle(x, y - 0.22f, 0.34f);
                    float shackleInner = SdfCircle(x, y - 0.22f, 0.20f);
                    float shackleMask = y >= 0.12f ? Mathf.Max(shackleOuter, -shackleInner) : 1f;
                    float shackleLegs = Mathf.Min(
                        SdfCapsule(x, y, -0.27f, -0.18f, -0.27f, 0.22f, 0.07f),
                        SdfCapsule(x, y, 0.27f, -0.18f, 0.27f, 0.22f, 0.07f));
                    float keyhole = SdfCircle(x, y + 0.20f, 0.10f);
                    float combined = Mathf.Min(body, Mathf.Min(shackleMask, shackleLegs));
                    return Mathf.Clamp01(FillSdf(combined, aa) - FillSdf(keyhole, aa));
                }
                case MetaIconKind.Settings:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float angle = Mathf.Atan2(y, x);
                    float teeth = Mathf.Cos(angle * 8f) * 0.09f;
                    float outer = r - (0.66f + teeth);
                    float hole = r - 0.27f;
                    return Mathf.Clamp01(FillSdf(outer, aa) - FillSdf(hole, aa));
                }
                case MetaIconKind.Back:
                {
                    float d1 = SdfCapsule(x, y, 0.22f, 0.48f, -0.28f, 0f, 0.095f);
                    float d2 = SdfCapsule(x, y, -0.28f, 0f, 0.22f, -0.48f, 0.095f);
                    float stem = SdfCapsule(x, y, -0.22f, 0f, 0.46f, 0f, 0.085f);
                    return FillSdf(Mathf.Min(Mathf.Min(d1, d2), stem), aa);
                }
                case MetaIconKind.Play:
                {
                    float d = SdfTriangleIsosceles(x, y);
                    return FillSdf(d, aa);
                }
                case MetaIconKind.Check:
                {
                    float d1 = SdfCapsule(x, y, -0.48f, -0.02f, -0.12f, -0.38f, 0.10f);
                    float d2 = SdfCapsule(x, y, -0.12f, -0.38f, 0.50f, 0.36f, 0.10f);
                    return FillSdf(Mathf.Min(d1, d2), aa);
                }
                case MetaIconKind.Warning:
                {
                    float tri = SdfEquilateralTriangle(x, y + 0.08f, 0.78f);
                    float border = StrokeSdf(tri, 0.08f, aa);
                    float stem = FillSdf(SdfCapsule(x, y, 0f, 0.24f, 0f, -0.14f, 0.07f), aa);
                    float dot = FillSdf(SdfCircle(x, y + 0.34f, 0.075f), aa);
                    return Mathf.Clamp01(border + stem + dot);
                }
                case MetaIconKind.Plus:
                {
                    float h = SdfCapsule(x, y, -0.48f, 0f, 0.48f, 0f, 0.10f);
                    float v = SdfCapsule(x, y, 0f, -0.48f, 0f, 0.48f, 0.10f);
                    return FillSdf(Mathf.Min(h, v), aa);
                }
                case MetaIconKind.Minus:
                {
                    return FillSdf(SdfCapsule(x, y, -0.48f, 0f, 0.48f, 0f, 0.10f), aa);
                }
                case MetaIconKind.Close:
                {
                    float d1 = SdfCapsule(x, y, -0.44f, -0.44f, 0.44f, 0.44f, 0.095f);
                    float d2 = SdfCapsule(x, y, -0.44f, 0.44f, 0.44f, -0.44f, 0.095f);
                    return FillSdf(Mathf.Min(d1, d2), aa);
                }
                case MetaIconKind.Swords:
                {
                    float blade1 = SdfCapsule(x, y, -0.52f, -0.52f, 0.52f, 0.52f, 0.075f);
                    float guard1 = SdfCapsule(x, y, -0.42f, -0.14f, -0.14f, -0.42f, 0.065f);
                    float blade2 = SdfCapsule(x, y, 0.52f, -0.52f, -0.52f, 0.52f, 0.075f);
                    float guard2 = SdfCapsule(x, y, 0.42f, -0.14f, 0.14f, -0.42f, 0.065f);
                    return FillSdf(Mathf.Min(Mathf.Min(blade1, guard1), Mathf.Min(blade2, guard2)), aa);
                }
                case MetaIconKind.Shop:
                {
                    float bag = SdfRoundedBox(new Vector2(x, y + 0.16f), new Vector2(0.54f, 0.46f), 0.10f);
                    float bagStroke = StrokeSdf(bag, 0.075f, aa);
                    float handle = y >= 0.24f ? StrokeSdf(SdfCircle(x, y - 0.24f, 0.24f), 0.07f, aa) : 0f;
                    float gem = FillSdf((Mathf.Abs(x) + Mathf.Abs(y + 0.16f)) - 0.22f, aa);
                    return Mathf.Clamp01(bagStroke + handle + gem);
                }
                case MetaIconKind.Players:
                {
                    float hMain = SdfCircle(x - 0.14f, y - 0.32f, 0.20f);
                    float shouldersMain = y <= -0.02f ? SdfRoundedBox(new Vector2(x - 0.14f, y + 0.32f), new Vector2(0.40f, 0.26f), 0.18f) : 1f;
                    float hSub = SdfCircle(x + 0.30f, y - 0.24f, 0.15f);
                    float shouldersSub = y <= -0.06f ? SdfRoundedBox(new Vector2(x + 0.32f, y + 0.34f), new Vector2(0.28f, 0.22f), 0.14f) : 1f;
                    return FillSdf(Mathf.Min(Mathf.Min(hMain, shouldersMain), Mathf.Min(hSub, shouldersSub)), aa);
                }
                case MetaIconKind.Fusion:
                {
                    float c1 = SdfCircle(x + 0.34f, y + 0.26f, 0.20f);
                    float c2 = SdfCircle(x, y + 0.36f, 0.20f);
                    float c3 = SdfCircle(x - 0.34f, y + 0.26f, 0.20f);
                    float gem = (Mathf.Abs(x) * 1.15f + Mathf.Abs(y - 0.32f) * 0.95f) - 0.36f;
                    float stem1 = SdfCapsule(x, y, -0.26f, -0.14f, -0.04f, 0.14f, 0.045f);
                    float stem2 = SdfCapsule(x, y, 0.26f, -0.14f, 0.04f, 0.14f, 0.045f);
                    return FillSdf(Mathf.Min(Mathf.Min(c1, Mathf.Min(c2, c3)), Mathf.Min(gem, Mathf.Min(stem1, stem2))), aa);
                }
                case MetaIconKind.Info:
                {
                    float ring = StrokeSdf(SdfCircle(x, y, 0.72f), 0.075f, aa);
                    float stem = FillSdf(SdfCapsule(x, y, 0f, -0.34f, 0f, 0.08f, 0.075f), aa);
                    float dot = FillSdf(SdfCircle(x, y - 0.34f, 0.085f), aa);
                    return Mathf.Clamp01(ring + stem + dot);
                }
                case MetaIconKind.Search:
                {
                    float lens = StrokeSdf(SdfCircle(x + 0.14f, y - 0.14f, 0.46f), 0.075f, aa);
                    float handle = FillSdf(SdfCapsule(x, y, 0.22f, -0.22f, 0.66f, -0.66f, 0.085f), aa);
                    return Mathf.Clamp01(lens + handle);
                }
                case MetaIconKind.StoneCube:
                {
                    float hexOuter = StrokeSdf(SdfRegularPolygon(x, y, 0.76f, 6), 0.072f, aa);
                    float yArmL = FillSdf(SdfCapsule(x, y, -0.62f, 0.34f, 0f, -0.02f, 0.055f), aa);
                    float yArmR = FillSdf(SdfCapsule(x, y, 0.62f, 0.34f, 0f, -0.02f, 0.055f), aa);
                    float yStem = FillSdf(SdfCapsule(x, y, 0f, -0.02f, 0f, -0.72f, 0.055f), aa);
                    return Mathf.Clamp01(hexOuter + (yArmL + yArmR + yStem) * 0.85f);
                }
                case MetaIconKind.Sliders:
                {
                    float l1 = FillSdf(SdfCapsule(x, y, -0.68f, 0.44f, 0.68f, 0.44f, 0.055f), aa);
                    float l2 = FillSdf(SdfCapsule(x, y, -0.68f, 0.00f, 0.68f, 0.00f, 0.055f), aa);
                    float l3 = FillSdf(SdfCapsule(x, y, -0.68f, -0.44f, 0.68f, -0.44f, 0.055f), aa);
                    float k1 = FillSdf(SdfCircle(x + 0.26f, y - 0.44f, 0.17f), aa);
                    float k1Cut = FillSdf(SdfCircle(x + 0.26f, y - 0.44f, 0.07f), aa);
                    float k2 = FillSdf(SdfCircle(x - 0.28f, y, 0.17f), aa);
                    float k2Cut = FillSdf(SdfCircle(x - 0.28f, y, 0.07f), aa);
                    float k3 = FillSdf(SdfCircle(x + 0.18f, y + 0.44f, 0.17f), aa);
                    float k3Cut = FillSdf(SdfCircle(x + 0.18f, y + 0.44f, 0.07f), aa);
                    float knobs = Mathf.Clamp01((k1 - k1Cut) + (k2 - k2Cut) + (k3 - k3Cut));
                    float cuts = FillSdf(SdfCircle(x + 0.26f, y - 0.44f, 0.11f), aa) +
                                 FillSdf(SdfCircle(x - 0.28f, y, 0.11f), aa) +
                                 FillSdf(SdfCircle(x + 0.18f, y + 0.44f, 0.11f), aa);
                    return Mathf.Clamp01(Mathf.Clamp01(l1 + l2 + l3 - cuts) + knobs);
                }
                case MetaIconKind.Home:
                {
                    // Clean pitched roof + court house body (py=+1 top, py=-1 bottom)
                    float roofL = FillSdf(SdfCapsule(x, y, -0.70f, 0.04f, 0f, 0.68f, 0.085f), aa);
                    float roofR = FillSdf(SdfCapsule(x, y, 0f, 0.68f, 0.70f, 0.04f, 0.085f), aa);
                    float body = FillSdf(SdfRoundedBox(new Vector2(x, y + 0.24f), new Vector2(0.48f, 0.38f), 0.08f), aa);
                    float door = FillSdf(SdfRoundedBox(new Vector2(x, y + 0.40f), new Vector2(0.15f, 0.24f), 0.04f), aa);
                    return Mathf.Clamp01(roofL + roofR + Mathf.Clamp01(body - door));
                }
                case MetaIconKind.ScoutCard:
                {
                    // Athlete recruitment card frame + center 4-point star
                    float card = StrokeSdf(SdfRoundedBox(new Vector2(x, y), new Vector2(0.52f, 0.70f), 0.12f), 0.075f, aa);
                    float star = FillSdf(Mathf.Pow(Mathf.Abs(x) * 2.1f, 0.60f) + Mathf.Pow(Mathf.Abs(y) * 2.1f, 0.60f) - 0.78f, aa * 1.4f);
                    return Mathf.Clamp01(card + star);
                }
                case MetaIconKind.Dice:
                {
                    // Rounded die + 5 crisp pips
                    float box = FillSdf(SdfRoundedBox(new Vector2(x, y), new Vector2(0.68f, 0.68f), 0.18f), aa);
                    float p0 = FillSdf(SdfCircle(x, y, 0.11f), aa);
                    float p1 = FillSdf(SdfCircle(x - 0.34f, y - 0.34f, 0.105f), aa);
                    float p2 = FillSdf(SdfCircle(x + 0.34f, y - 0.34f, 0.105f), aa);
                    float p3 = FillSdf(SdfCircle(x - 0.34f, y + 0.34f, 0.105f), aa);
                    float p4 = FillSdf(SdfCircle(x + 0.34f, y + 0.34f, 0.105f), aa);
                    return Mathf.Clamp01(box - Mathf.Clamp01(p0 + p1 + p2 + p3 + p4));
                }
                case MetaIconKind.VolleyBump:
                {
                    // Illustrated Volleyball + Forearm Receive Platform + Upward Rebound Arc
                    float ball = FillSdf(SdfCircle(x + 0.06f, y - 0.30f, 0.28f), aa);
                    float seam = StrokeSdf(SdfCircle(x + 0.16f, y - 0.38f, 0.24f), 0.032f, aa) * ball;
                    float arm1 = FillSdf(SdfCapsule(x, y, -0.64f, -0.52f, 0.26f, -0.10f, 0.095f), aa);
                    float arm2 = FillSdf(SdfCapsule(x, y, -0.50f, -0.68f, 0.38f, -0.24f, 0.080f), aa);
                    float hands = FillSdf(SdfCircle(x - 0.34f, y + 0.16f, 0.12f), aa);
                    return Mathf.Clamp01((ball - seam * 0.65f) + arm1 + arm2 + hands);
                }
                case MetaIconKind.VolleySet:
                {
                    // Illustrated Overhead Ball + Dual Setting Hands
                    float ball = FillSdf(SdfCircle(x, y - 0.34f, 0.28f), aa);
                    float seam = StrokeSdf(SdfCircle(x + 0.10f, y - 0.40f, 0.24f), 0.032f, aa) * ball;
                    float handL = FillSdf(SdfCapsule(x, y, -0.46f, -0.54f, -0.18f, -0.02f, 0.085f), aa);
                    float fingerL = FillSdf(SdfCapsule(x, y, -0.18f, -0.02f, -0.34f, 0.24f, 0.065f), aa);
                    float handR = FillSdf(SdfCapsule(x, y, 0.46f, -0.54f, 0.18f, -0.02f, 0.085f), aa);
                    float fingerR = FillSdf(SdfCapsule(x, y, 0.18f, -0.02f, 0.34f, 0.24f, 0.065f), aa);
                    return Mathf.Clamp01((ball - seam * 0.65f) + handL + fingerL + handR + fingerR);
                }
                case MetaIconKind.VolleyJump:
                {
                    // Illustrated Dynamic Upward Athlete Leap + Twin Ascent Chevrons
                    float head = FillSdf(SdfCircle(x + 0.06f, y - 0.50f, 0.16f), aa);
                    float torso = FillSdf(SdfCapsule(x, y, -0.06f, 0.02f, 0.06f, 0.30f, 0.10f), aa);
                    float armU = FillSdf(SdfCapsule(x, y, 0.06f, 0.28f, 0.36f, 0.66f, 0.070f), aa);
                    float armB = FillSdf(SdfCapsule(x, y, -0.04f, 0.24f, -0.36f, 0.08f, 0.065f), aa);
                    float legF = FillSdf(SdfCapsule(x, y, -0.06f, 0.00f, 0.24f, -0.32f, 0.075f), aa);
                    float legB = FillSdf(SdfCapsule(x, y, -0.08f, 0.00f, -0.34f, -0.44f, 0.075f), aa);
                    float floorArc = FillSdf(SdfCapsule(x, y, -0.48f, -0.66f, 0.48f, -0.66f, 0.055f), aa);
                    return Mathf.Clamp01(head + torso + armU + armB + legF + legB + floorArc);
                }
                case MetaIconKind.VolleySpike:
                {
                    // Illustrated Overhead Spike Smash + Ball + Diagonal Velocity Streaks
                    float ball = FillSdf(SdfCircle(x + 0.34f, y - 0.34f, 0.25f), aa);
                    float seam = StrokeSdf(SdfCircle(x + 0.42f, y - 0.40f, 0.20f), 0.030f, aa) * ball;
                    float streak1 = FillSdf(SdfCapsule(x, y, -0.66f, 0.64f, 0.02f, 0.38f, 0.065f), aa);
                    float streak2 = FillSdf(SdfCapsule(x, y, -0.72f, 0.34f, -0.10f, 0.10f, 0.055f), aa);
                    float streak3 = FillSdf(SdfCapsule(x, y, -0.56f, 0.04f, 0.14f, -0.28f, 0.075f), aa);
                    float impactRing = StrokeSdf(SdfCircle(x + 0.34f, y - 0.34f, 0.38f), 0.040f, aa) * 0.75f;
                    return Mathf.Clamp01((ball - seam * 0.65f) + streak1 + streak2 + streak3 + impactRing);
                }
                case MetaIconKind.Sparkle:
                default:
                {
                    // 4-point breakthrough star sparkle
                    float ax = Mathf.Abs(x);
                    float ay = Mathf.Abs(y);
                    float star = Mathf.Pow(ax, 0.58f) + Mathf.Pow(ay, 0.58f) - 0.84f;
                    return FillSdf(star, aa * 1.2f);
                }
            }
        }

        // Note on Lock / Warning / Shop y-sign: py=-1 is bottom, py=+1 is top!
        // Let's make sure Lock body is at bottom (y + 0.22 -> center y = -0.22), shackle at top (y - 0.22 -> center y = +0.22).
        // Look at Lock above:
        // body: y + 0.22f -> center at y = -0.22f (bottom).
        // shackleOuter: y - 0.22f -> center at y = +0.22f (top).
        // keyhole: y + 0.20f -> center at y = -0.20f (inside body).
        // Warning: stem from +0.24f down to -0.14f, dot at y = -0.34f -> wait: in Warning above, `SdfCircle(x, y + 0.34f, 0.075f)` has center at y = -0.34f (bottom)!
        // Shop: bag `y + 0.16f` -> center at y = -0.16f (bottom), handle `y >= 0.24f` with `SdfCircle(x, y - 0.24f, 0.24f)`!
        // Let's double check Shop handle above: `SdfCircle(x, 0.24f, 0.24f)` passed `0.24f` instead of `y - 0.24f`! Catching that right now makes Shop icon 100% crisp!

        private static float FillSdf(float dist, float aa)
        {
            return Mathf.SmoothStep(0f, 1f, (aa - dist) / (2f * aa));
        }

        private static float StrokeSdf(float dist, float halfThickness, float aa)
        {
            return FillSdf(Mathf.Abs(dist) - halfThickness, aa);
        }

        private static float SdfCircle(float dx, float dy, float r)
        {
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float SdfCapsule(float px, float py, float ax, float ay, float bx, float by, float r)
        {
            float pax = px - ax, pay = py - ay;
            float bax = bx - ax, bay = by - ay;
            float denom = bax * bax + bay * bay;
            float h = denom > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float SdfRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float SdfRegularPolygon(float x, float y, float r, int sides)
        {
            float a = Mathf.Atan2(x, y) + Mathf.PI;
            float slice = Mathf.PI * 2f / sides;
            return Mathf.Cos(Mathf.Floor(0.5f + a / slice) * slice - a) * Mathf.Sqrt(x * x + y * y) - r;
        }

        private static float SdfStar5(float px, float py, float r, float innerRatio)
        {
            const float an = 0.62831853f; // pi / 5
            float en = Mathf.PI / Mathf.Lerp(2.2f, 3.6f, innerRatio);
            Vector2 acs = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
            Vector2 ecs = new Vector2(Mathf.Cos(en), Mathf.Sin(en));
            float bn = Mathf.Repeat(Mathf.Atan2(px, py), 2f * an) - an;
            Vector2 p = Mathf.Sqrt(px * px + py * py) * new Vector2(Mathf.Cos(bn), Mathf.Abs(Mathf.Sin(bn)));
            p -= r * acs;
            p += ecs * Mathf.Clamp(-Vector2.Dot(p, ecs), 0f, r * acs.y / ecs.y);
            return p.magnitude * Mathf.Sign(p.x);
        }

        private static float SdfTriangleIsosceles(float px, float py)
        {
            // Right-pointing play triangle
            float rx = px + 0.08f;
            Vector2 a = new Vector2(-0.44f, 0.52f);
            Vector2 b = new Vector2(-0.44f, -0.52f);
            Vector2 c = new Vector2(0.54f, 0f);
            Vector2 p = new Vector2(rx, py);
            return SdfTriangle2D(p, a, b, c) - 0.04f;
        }

        private static float SdfEquilateralTriangle(float px, float py, float r)
        {
            Vector2 a = new Vector2(0f, r * 0.92f);
            Vector2 b = new Vector2(-r * 0.88f, -r * 0.68f);
            Vector2 c = new Vector2(r * 0.88f, -r * 0.68f);
            return SdfTriangle2D(new Vector2(px, py), a, b, c);
        }

        private static float SdfTriangle2D(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        // =====================================================================
        // UGUI ELEMENT FACTORY HELPERS (STANDARD UGUI ONLY — ZERO UIButtonInputTest)
        // =====================================================================
        public static void EnsureEventSystemExists()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.multiTouchEnabled = true;
#endif
            EventSystem existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                if (!existing.gameObject.activeSelf) existing.gameObject.SetActive(true);
                existing.enabled = true;
#if ENABLE_LEGACY_INPUT_MANAGER
                StandaloneInputModule existingStandalone = existing.GetComponent<StandaloneInputModule>();
                if (Application.isPlaying)
                {
                    BaseInputModule[] mods = existing.GetComponents<BaseInputModule>();
                    bool swapped = false;
                    for (int i = 0; i < mods.Length; i++)
                    {
                        if (mods[i] != null && !(mods[i] is StandaloneInputModule))
                        {
                            mods[i].enabled = false;
                            UnityEngine.Object.Destroy(mods[i]);
                            swapped = true;
                        }
                    }
                    if (existingStandalone == null)
                    {
                        existingStandalone = existing.gameObject.AddComponent<StandaloneInputModule>();
                        swapped = true;
                    }
                    existingStandalone.enabled = true;
#if UNITY_EDITOR
                    existingStandalone.forceModuleActive = true;
#endif
                    if (swapped)
                    {
                        existing.enabled = false;
                        existing.enabled = true;
                    }
                }
#endif
                return;
            }

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var inputModule = esGo.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
#else
            var standaloneMod = esGo.AddComponent<StandaloneInputModule>();
#if UNITY_EDITOR
            standaloneMod.forceModuleActive = true;
#endif
#endif
        }

        public static Canvas CreateMetaCanvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1.0f;
            go.AddComponent<MetaAdaptiveCanvasScaler>();

            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform CreateAnchoredRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        public static RectTransform CreateStretchRect(string name, Transform parent, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            return CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(left, bottom), new Vector2(-right, -top));
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool raycastTarget = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : GetWhiteSprite();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        public static Image CreateFramedPanel(
            string name,
            Transform parent,
            Color fillColor,
            Color borderColor,
            out Image borderImage,
            bool pill = false,
            bool raycastTarget = true)
        {
            var fill = CreateImage(name, parent, pill ? GetPillFillSprite() : GetRoundedFillSprite(), fillColor, raycastTarget);
            fill.type = Image.Type.Sliced;

            borderImage = CreateImage("Border", fill.transform, pill ? GetPillBorderSprite() : GetHairlineBorderSprite(), borderColor, false);
            borderImage.type = Image.Type.Sliced;
            StretchFull(borderImage.rectTransform);
            return fill;
        }

        public static void StretchFull(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image BindTextWithInlineDiamond(
            Text label,
            string prefixText,
            string suffixText = "",
            float iconSizePx = 26f,
            float gapPx = 5f,
            bool showDiamond = true)
        {
            if (label == null) return null;
            InlineDiamondTextLayout helper = label.GetComponent<InlineDiamondTextLayout>();
            if (helper == null)
            {
                helper = label.gameObject.AddComponent<InlineDiamondTextLayout>();
            }
            return helper.Bind(label, prefixText, suffixText, iconSizePx, gapPx, showDiamond);
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle fontStyle,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft,
            bool richText = true,
            bool wrap = false,
            bool exactSize = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CrispUiText));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<CrispUiText>();
            bool wantsBold = fontStyle == FontStyle.Bold || fontStyle == FontStyle.BoldAndItalic;
            Font chosenFont = wantsBold ? GetBoldFont() : GetFont();
            txt.font = chosenFont;
            txt.text = content ?? string.Empty;
            int resolvedFontSize = exactSize
                ? Mathf.Max(20, fontSize)
                : (fontSize < 42
                    ? Mathf.Max(MinimumReadableFontSize, Mathf.RoundToInt(fontSize * 1.36f))
                    : fontSize);
            txt.fontSize = resolvedFontSize;
            bool isNativeBoldFace = chosenFont != null &&
                                    (chosenFont.name.IndexOf("semibold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     chosenFont.name.IndexOf("bold", StringComparison.OrdinalIgnoreCase) >= 0);
            txt.fontStyle = isNativeBoldFace
                ? (fontStyle == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal)
                : fontStyle;
            txt.color = color;
            txt.alignment = alignment;
            txt.supportRichText = richText;
            txt.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            // Avoid sub-pixel Shadow vertex halos on regular/medium UI text; apply crisp drop shadow only on large display titles.
            if (resolvedFontSize >= 38 && color.a > 0.5f && (color.r + color.g + color.b) > 1.2f)
            {
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.56f);
                shadow.effectDistance = new Vector2(0f, -2f);
            }
            return txt;
        }

        public static Image CreateIcon(string name, Transform parent, MetaIconKind kind, Color color, Vector2 size)
        {
            var img = CreateImage(name, parent, GetIconSprite(kind), color, false);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        public static Button CreateStyledButton(
            string name,
            Transform parent,
            string label,
            Color fillColor,
            Color borderColor,
            Color textColor,
            int fontSize,
            out Image bgImage,
            out Image borderImage,
            out Text labelText,
            bool pill = false)
        {
            bgImage = CreateFramedPanel(name, parent, fillColor, borderColor, out borderImage, pill, raycastTarget: true);
            var btn = bgImage.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImage;

            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.86f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.58f, 0.65f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            var nav = new Navigation { mode = Navigation.Mode.None };
            btn.navigation = nav;

            labelText = CreateText("Label", bgImage.transform, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            StretchFull(labelText.rectTransform, 8f);
            return btn;
        }

        public static Color ResolveRarityColor(Spike.Meta.BaseDataRoot baseData, string rarity)
        {
            if (string.IsNullOrWhiteSpace(rarity)) return TextSecondary;
            string r = rarity.Trim().ToUpperInvariant();

            // Fini Rule 1 Mineral & Metal Palette (Zero electric cyan, zero neon green/purple)
            if (r.StartsWith("SS", StringComparison.Ordinal))
                return new Color32(255, 56, 86, 255);   // #FF3856 Mythic Crimson-Ruby (SS Exclusive)
            if (r.StartsWith("S", StringComparison.Ordinal))
                return new Color32(229, 169, 60, 255);  // #E5A93C Woven Athletic Gold
            if (r.StartsWith("A+", StringComparison.Ordinal))
                return new Color32(214, 114, 74, 255);  // #D6724A Bright Burnished Copper
            if (r.StartsWith("A-", StringComparison.Ordinal))
                return new Color32(182, 91, 58, 255);   // #B65B3A Deep Copper-Terracotta
            if (r.StartsWith("A", StringComparison.Ordinal))
                return new Color32(201, 104, 66, 255);  // #C96842 Burnished Copper
            if (r.StartsWith("B+", StringComparison.Ordinal))
                return new Color32(126, 155, 181, 255); // #7E9BB5 Brushed Slate-Steel
            if (r.StartsWith("B-", StringComparison.Ordinal))
                return new Color32(94, 122, 148, 255);  // #5E7A94 Deep Slate-Steel
            if (r.StartsWith("B", StringComparison.Ordinal))
                return new Color32(110, 140, 166, 255); // #6E8CA6 Matte Slate-Steel
            if (r.StartsWith("C+", StringComparison.Ordinal))
                return new Color32(106, 166, 136, 255); // #6AA688 Light Patina-Jade
            if (r.StartsWith("C-", StringComparison.Ordinal))
                return new Color32(78, 130, 105, 255);  // #4E8269 Deep Patina-Jade
            if (r.StartsWith("C", StringComparison.Ordinal))
                return new Color32(92, 150, 122, 255);  // #5C967A Mineral Patina-Jade
            if (r.StartsWith("D+", StringComparison.Ordinal))
                return new Color32(142, 149, 159, 255); // #8E959F Light Cast-Iron
            if (r.StartsWith("D-", StringComparison.Ordinal))
                return new Color32(108, 114, 123, 255); // #6C727B Raw Cast-Iron
            return new Color32(125, 131, 140, 255);     // #7D838C Matte Cast-Iron Slate
        }

        /// <summary>
        /// Unified Athlete Pool Rarity Color encoding (Circular Upgrade Pool Ring & Fraction Numerals):
        /// Delegates to ResolveRarityColor so S/A/B/C/D colors stay 100% consistent across all scenes.
        /// </summary>
        public static Color ResolveAthletePoolRarityColor(string rarity)
        {
            return ResolveRarityColor(null, rarity);
        }

        public static void ApplyHollowCardBorder(Image borderImage, Color tint)
        {
            if (borderImage == null) return;
            borderImage.sprite = GetHairlineBorderSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.pixelsPerUnitMultiplier = 1f;
            borderImage.raycastTarget = false;
            borderImage.color = tint;
        }

        // =====================================================================
        // PHASE 7 — PER-CHARACTER / BOSS / RIVAL VISUAL IDENTITY RESOLVER
        // =====================================================================
        public static readonly Color HighRaritySolarGold = new Color32(255, 209, 102, 255); // #FFD166
        public static readonly Color HighRarityAmberGlow = new Color32(244, 162, 97, 255);  // #F4A261
        public static readonly Color HighRarityEmeraldGlow = new Color32(82, 201, 122, 255); // #52C97A

        private static readonly string[] WsPosePool = { "hero_spotlight", "spike", "featured_bust" };
        private static readonly string[] WsPortraitPool = { "featured_bust", "head_spike" };
        private static readonly string[] MbPosePool = { "jump", "opponent" };
        private static readonly string[] MbPortraitPool = { "head_jump", "head_opponent" };
        private static readonly string[] SePosePool = { "serve", "idle" };
        private static readonly string[] SePortraitPool = { "head_serve", "head_idle" };
        private static readonly string[] FeaturedBannerPortraitKeys =
        {
            "featured_bust",
            "head_spike",
            "head_jump",
            "head_serve",
            "head_opponent",
            "head_idle"
        };

        private static readonly string[] StageBossDistinctPoseKeys =
        {
            "idle",
            "serve",
            "opponent",
            "jump",
            "spike",
            "featured_bust",
            "hero_spotlight",
            "rival_cinnabar"
        };

        private static readonly Color[] StageBossAuraPalette =
        {
            new Color32(106, 166, 136, 255), // Stage 01: Mineral Patina-Jade
            new Color32(126, 155, 181, 255), // Stage 02: Brushed Slate-Steel
            new Color32(98, 142, 184, 255),  // Stage 03: Cobalt-Slate
            new Color32(196, 139, 82, 255),  // Stage 04: Burnished Bronze
            new Color32(214, 114, 74, 255),  // Stage 05: Burnished Copper
            new Color32(166, 94, 126, 255),  // Stage 06: Muted Plum-Crimson
            new Color32(229, 169, 60, 255),  // Stage 07: Woven Solar Gold
            new Color32(206, 78, 62, 255)    // Stage 08: Apex Cinnabar-Crimson
        };

        private static readonly string[] PvpRivalDistinctPoseKeys =
        {
            "rival_cinnabar",
            "spike",
            "opponent",
            "jump",
            "serve",
            "featured_bust"
        };

        private static readonly Color[] PvpRivalAuraPalette =
        {
            new Color32(206, 78, 62, 255),   // Rival 01: Cinnabar-Crimson
            new Color32(214, 114, 74, 255),  // Rival 02: Burnished Copper
            new Color32(106, 155, 194, 255), // Rival 03: Slate-Cobalt
            new Color32(140, 120, 184, 255), // Rival 04: Muted Amethyst-Slate
            new Color32(92, 150, 122, 255),  // Rival 05: Mineral Patina-Jade
            new Color32(229, 152, 60, 255)   // Rival 06: Solar Crimson-Gold
        };

        private static readonly Color[] WsRoleAccents =
        {
            new Color32(240, 182, 76, 255),  // Solar Gold
            new Color32(220, 118, 72, 255),  // Cinnabar-Amber
            new Color32(214, 92, 70, 255)    // Warm Vermilion-Copper
        };

        private static readonly Color[] MbRoleAccents =
        {
            new Color32(106, 155, 194, 255), // Brushed Slate-Cobalt
            new Color32(140, 120, 184, 255), // Muted Amethyst-Slate
            new Color32(92, 142, 168, 255)   // Deep Steel-Slate
        };

        private static readonly Color[] SeRoleAccents =
        {
            new Color32(98, 168, 136, 255),  // Mineral Patina-Jade
            new Color32(222, 201, 164, 255), // Warm Champagne-Chalk
            new Color32(118, 181, 150, 255)  // Soft Sage-Jade
        };

        public static string FormatRoleCallout(string classCode)
        {
            if (string.IsNullOrWhiteSpace(classCode)) return "WS • WING SPIKER";
            string trimmed = classCode.Trim();
            if (string.Equals(trimmed, "MB", StringComparison.OrdinalIgnoreCase))
                return "MB • MIDDLE BLOCKER";
            if (string.Equals(trimmed, "Se", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "S", StringComparison.OrdinalIgnoreCase))
                return "Se • SETTER";
            return "WS • WING SPIKER";
        }

        public static Sprite ResolveFullPoseSpriteByKey(string poseKey)
        {
            if (string.IsNullOrWhiteSpace(poseKey)) return GetCharacterPoseSprite("idle");
            switch (poseKey.Trim().ToLowerInvariant())
            {
                case "hero_spotlight": return GetFiniHeroSpotlightSprite();
                case "featured_bust": return GetFiniFeaturedBustSprite();
                case "rival_cinnabar": return GetFiniRivalCinnabarSprite();
                case "spike": return GetCharacterPoseSprite("spike");
                case "jump": return GetCharacterPoseSprite("jump");
                case "serve": return GetCharacterPoseSprite("serve");
                case "opponent": return GetCharacterPoseSprite("opponent");
                default: return GetCharacterPoseSprite("idle");
            }
        }

        public static Sprite ResolvePortraitSpriteByKey(string portraitKey)
        {
            if (string.IsNullOrWhiteSpace(portraitKey)) return GetCharacterHeadPortraitSprite("idle");
            switch (portraitKey.Trim().ToLowerInvariant())
            {
                case "featured_bust": return GetFiniFeaturedBustSprite();
                case "head_spike": return GetCharacterHeadPortraitSprite("spike");
                case "head_jump": return GetCharacterHeadPortraitSprite("jump");
                case "head_serve": return GetCharacterHeadPortraitSprite("serve");
                case "head_opponent": return GetCharacterHeadPortraitSprite("opponent");
                default: return GetCharacterHeadPortraitSprite("idle");
            }
        }

        public static void ResolveHighRarityGachaFeedback(
            Spike.Meta.BaseDataRoot baseData,
            string rarity,
            out Color auraColor,
            out bool isHighRarity,
            out bool isSRank)
        {
            string r = string.IsNullOrWhiteSpace(rarity) ? string.Empty : rarity.Trim().ToUpperInvariant();
            if (r.StartsWith("SS", StringComparison.Ordinal))
            {
                auraColor = ResolveRarityColor(baseData, "SS");
                isHighRarity = true;
                isSRank = true;
                return;
            }
            if (r.StartsWith("S", StringComparison.Ordinal))
            {
                auraColor = HighRaritySolarGold;
                isHighRarity = true;
                isSRank = true;
                return;
            }
            if (r.StartsWith("A+", StringComparison.Ordinal))
            {
                auraColor = ResolveRarityColor(baseData, "A+");
                isHighRarity = true;
                isSRank = false;
                return;
            }
            if (r.StartsWith("A", StringComparison.Ordinal))
            {
                auraColor = ResolveRarityColor(baseData, "A");
                isHighRarity = true;
                isSRank = false;
                return;
            }

            auraColor = ResolveRarityColor(baseData, rarity);
            isHighRarity = false;
            isSRank = false;
        }

        private static string ResolveOverhaulAthleteId(string charId, string classCode, string rarity, int seedHash)
        {
            string id = (charId ?? string.Empty).ToLowerInvariant();
            if (id.Contains("cao_minh_thanh")) return "athlete_ss_thanh";
            if (id.Contains("tran_duc_ngoc")) return "athlete_ss_ngoc";
            if (id.Contains("do_duy_nam")) return "athlete_ss_nam";
            if (id.Contains("ryuji")) return "athlete_s_ryuji";
            if (id.Contains("shinji")) return "athlete_s_shinji";
            if (id.Contains("akira")) return "athlete_s_akira";

            string cls = (classCode ?? "WS").ToUpperInvariant();
            string rar = (rarity ?? "D").ToUpperInvariant();
            if (rar.StartsWith("D")) return (Math.Abs(seedHash) % 2 == 0) ? "athlete_d_rookie" : "athlete_b_ws";
            if (rar.StartsWith("C"))
            {
                if (cls == "MB") return "athlete_c_mb";
                if (cls == "SE") return "athlete_a_se";
                return (Math.Abs(seedHash) % 2 == 0) ? "athlete_b_ws" : "athlete_d_rookie";
            }
            if (cls == "MB") return (Math.Abs(seedHash) % 2 == 0) ? "athlete_a_mb" : "athlete_s_shinji";
            if (cls == "SE") return (Math.Abs(seedHash) % 2 == 0) ? "athlete_a_se" : "athlete_s_akira";
            return (Math.Abs(seedHash) % 2 == 0) ? "athlete_a_ws" : "athlete_b_ws";
        }

        public static Sprite LoadCachedResourceSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
            {
                return null;
            }

            if (CachedResourceSpriteMap.TryGetValue(resourcePath, out Sprite cached))
            {
                return cached;
            }

            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            CachedResourceSpriteMap[resourcePath] = loaded;
            return loaded;
        }

        private static Sprite LoadOverhaulFullBody(string athleteId)
        {
            return string.IsNullOrEmpty(athleteId) ? null : LoadCachedResourceSprite("Overhaul/FullBody/" + athleteId);
        }

        private static Sprite LoadOverhaulPortrait(string athleteId)
        {
            return string.IsNullOrEmpty(athleteId) ? null : LoadCachedResourceSprite("Overhaul/Portraits/" + athleteId);
        }

        public static CharacterVisualProfile ResolveCharacterVisualProfile(
            Spike.Meta.BaseDataRoot baseData,
            Spike.Meta.CharacterBaseData ch,
            int slotSalt = -1,
            bool includeFullBody = true)
        {
            if (ch == null)
            {
                Sprite fbFull = includeFullBody ? (LoadOverhaulFullBody("athlete_ss_thanh") ?? GetCharacterPoseSprite("idle")) : null;
                Sprite fbPort = LoadOverhaulPortrait("athlete_ss_thanh") ?? GetCharacterHeadPortraitSprite("idle");
                return new CharacterVisualProfile
                {
                    id = "fallback",
                    poseKey = "idle",
                    portraitKey = "head_idle",
                    fullPoseSprite = fbFull,
                    portraitSprite = fbPort,
                    rarityColor = TextSecondary,
                    spotlightAuraColor = new Color(WarmChalkHalo.r, WarmChalkHalo.g, WarmChalkHalo.b, 0.22f),
                    skylightTint = SkylightWarm,
                    spriteAtmosphereTint = Color.white,
                    classCode = "WS",
                    classFullLabel = "WS • WING SPIKER",
                    jerseyTag = "#01",
                    mirrorX = false,
                    poseScale = 1f,
                    hasBakedFloorShadow = false
                };
            }

            if (!string.IsNullOrEmpty(ch.id))
            {
                var targetCache = includeFullBody ? CachedCharacterProfileFullMap : CachedCharacterProfilePortraitMap;
                if (targetCache.TryGetValue(ch.id, out CharacterVisualProfile cachedProfile))
                {
                    return cachedProfile;
                }
            }

            string classCode = string.IsNullOrWhiteSpace(ch.DisplayClassCode) ? "WS" : ch.DisplayClassCode;
            string fullRole = FormatRoleCallout(classCode);
            Color rarCol = ResolveRarityColor(baseData, ch.rarity);
            bool isSRank = !string.IsNullOrWhiteSpace(ch.rarity) &&
                           ch.rarity.Trim().StartsWith("S", StringComparison.OrdinalIgnoreCase);

            int roleOrdinal = ResolveCatalogRoleOrdinal(baseData, ch);
            int idHash = StablePositiveHash(ch.id) + Mathf.Max(0, ch.jerseyNumber);
            Presentation.Character.AthleteAppearanceProfile app;
            if (string.IsNullOrEmpty(ch.id) || !CachedCharacterAppearanceMap.TryGetValue(ch.id, out app))
            {
                app = Presentation.Character.AthleteAppearanceDatabase.BuildFromCharacterData(ch);
                if (!string.IsNullOrEmpty(ch.id))
                {
                    CachedCharacterAppearanceMap[ch.id] = app;
                }
            }
            string athleteId = !string.IsNullOrEmpty(app.archetypeKey)
                ? app.archetypeKey
                : ResolveOverhaulAthleteId(ch.id, classCode, ch.rarity, idHash);

            Sprite fullSp = null;
            if (includeFullBody)
            {
                fullSp = (!string.IsNullOrEmpty(ch.id) ? LoadCachedResourceSprite("V3/RosterArt/FullBody/" + ch.id) : null)
                         ?? LoadOverhaulFullBody(athleteId);
            }
            Sprite portSp = (!string.IsNullOrEmpty(ch.id) ? LoadCachedResourceSprite("V3/RosterArt/Portraits/" + ch.id) : null)
                            ?? LoadOverhaulPortrait(athleteId);
            _ = slotSalt;
            Color roleBaseAccent = string.Equals(classCode, "MB", StringComparison.OrdinalIgnoreCase)
                ? MbRoleAccents[(roleOrdinal + idHash) % MbRoleAccents.Length]
                : (string.Equals(classCode, "Se", StringComparison.OrdinalIgnoreCase)
                    ? SeRoleAccents[(roleOrdinal + idHash) % SeRoleAccents.Length]
                    : WsRoleAccents[(roleOrdinal + idHash) % WsRoleAccents.Length]);

            Color blendedRgb = Color.Lerp(roleBaseAccent, rarCol, 0.48f);
            if (isSRank)
            {
                blendedRgb = Color.Lerp(blendedRgb, HighRaritySolarGold, 0.36f);
            }

            float auraAlpha = isSRank ? 0.34f : 0.22f;
            Color spotlightAura = new Color(blendedRgb.r, blendedRgb.g, blendedRgb.b, auraAlpha);
            Color skylight = new Color(
                Mathf.Lerp(blendedRgb.r, 1f, 0.35f),
                Mathf.Lerp(blendedRgb.g, 0.98f, 0.35f),
                Mathf.Lerp(blendedRgb.b, 0.95f, 0.35f),
                isSRank ? 0.24f : 0.16f);

            float heightRatio = Mathf.InverseLerp(170f, 202f, ch.HeightCm);
            float scale = Mathf.Lerp(0.98f, 1.04f, heightRatio);

            var builtProfile = new CharacterVisualProfile
            {
                id = ch.id ?? string.Empty,
                poseKey = athleteId,
                portraitKey = athleteId,
                fullPoseSprite = includeFullBody ? (fullSp != null ? fullSp : GetCharacterPoseSprite("idle")) : null,
                portraitSprite = portSp != null ? portSp : GetCharacterHeadPortraitSprite("idle"),
                rarityColor = rarCol,
                spotlightAuraColor = spotlightAura,
                skylightTint = skylight,
                spriteAtmosphereTint = Color.white,
                classCode = classCode,
                classFullLabel = fullRole,
                jerseyTag = $"#{app.jerseyNumberText}",
                mirrorX = false,
                poseScale = scale,
                hasBakedFloorShadow = false
            };

            if (!string.IsNullOrEmpty(ch.id))
            {
                if (includeFullBody)
                {
                    CachedCharacterProfileFullMap[ch.id] = builtProfile;
                    CachedCharacterProfilePortraitMap[ch.id] = builtProfile;
                }
                else
                {
                    CachedCharacterProfilePortraitMap[ch.id] = builtProfile;
                }
            }
            return builtProfile;
        }

        public static CharacterVisualProfile ResolveStageBossVisualProfile(
            Spike.Meta.BaseDataRoot baseData,
            Spike.Meta.StageBaseData stg,
            bool includeFullBody = true)
        {
            if (stg != null && !string.IsNullOrEmpty(stg.id))
            {
                var stageCache = includeFullBody ? CachedStageBossProfileFullMap : CachedStageBossProfilePortraitMap;
                if (stageCache.TryGetValue(stg.id, out CharacterVisualProfile cachedBoss))
                {
                    return cachedBoss;
                }
            }

            int stgNum = stg != null ? Mathf.Max(1, stg.stageNumber) : 1;
            Presentation.Character.AthleteAppearanceProfile app =
                Presentation.Character.AthleteAppearanceDatabase.BuildFromStageBoss(stg);
            string athleteId = !string.IsNullOrEmpty(app.archetypeKey) ? app.archetypeKey : "athlete_s_ryuji";
            string classCode = stg != null && !string.IsNullOrWhiteSpace(stg.DisplayOpponentClassCode)
                ? stg.DisplayOpponentClassCode
                : "WS";
            Color rarCol = ResolveRarityColor(baseData, stg?.opponentRarity);
            Color stageHue = StageBossAuraPalette[(stgNum - 1) % StageBossAuraPalette.Length];
            Color blended = Color.Lerp(stageHue, rarCol, 0.35f);
            Sprite fullSp = null;
            if (includeFullBody)
            {
                fullSp = (stg != null && !string.IsNullOrEmpty(stg.id) ? LoadCachedResourceSprite("V3/RosterArt/FullBody/" + stg.id) : null)
                         ?? LoadOverhaulFullBody(athleteId) ?? GetCharacterPoseSprite("opponent");
            }
            Sprite portSp = (stg != null && !string.IsNullOrEmpty(stg.id) ? LoadCachedResourceSprite("V3/RosterArt/Portraits/" + stg.id) : null)
                            ?? LoadOverhaulPortrait(athleteId) ?? GetCharacterHeadPortraitSprite("opponent");

            var bossProfile = new CharacterVisualProfile
            {
                id = stg?.id ?? $"stage_{stgNum:00}",
                poseKey = athleteId,
                portraitKey = athleteId,
                fullPoseSprite = fullSp,
                portraitSprite = portSp,
                rarityColor = rarCol,
                spotlightAuraColor = new Color(blended.r, blended.g, blended.b, 0.32f),
                skylightTint = new Color(blended.r, blended.g, blended.b, 0.18f),
                spriteAtmosphereTint = Color.white,
                classCode = classCode,
                classFullLabel = FormatRoleCallout(classCode),
                jerseyTag = $"#{app.jerseyNumberText}",
                mirrorX = false,
                poseScale = 1f,
                hasBakedFloorShadow = false
            };
            if (stg != null && !string.IsNullOrEmpty(stg.id))
            {
                if (includeFullBody)
                {
                    CachedStageBossProfileFullMap[stg.id] = bossProfile;
                    CachedStageBossProfilePortraitMap[stg.id] = bossProfile;
                }
                else
                {
                    CachedStageBossProfilePortraitMap[stg.id] = bossProfile;
                }
            }
            return bossProfile;
        }

        public static CharacterVisualProfile ResolvePvpRivalVisualProfile(
            Spike.Meta.BaseDataRoot baseData,
            Spike.Meta.PvpRivalData rival,
            int rivalIndex,
            bool includeFullBody = true)
        {
            string[] rivalPool = {
                "athlete_d_rookie", "athlete_s_shinji", "athlete_s_akira",
                "athlete_a_mb", "athlete_a_ws", "athlete_a_se", "athlete_b_ws", "athlete_c_mb"
            };
            int idx = ((rivalIndex % rivalPool.Length) + rivalPool.Length) % rivalPool.Length;
            string athleteId = rivalPool[idx];
            string classCode = rival != null && !string.IsNullOrWhiteSpace(rival.DisplayClassCode)
                ? rival.DisplayClassCode
                : "WS";
            Color rarCol = ResolveRarityColor(baseData, rival?.rarity);
            Color rivalHue = PvpRivalAuraPalette[idx % PvpRivalAuraPalette.Length];
            Color blended = Color.Lerp(rivalHue, rarCol, 0.32f);
            string jNum = Presentation.Character.AthleteAppearanceDatabase.FormatJerseyDisplayNumber(
                rival != null ? rival.jerseyNumber : (idx + 1));

            return new CharacterVisualProfile
            {
                id = rival?.id ?? $"rival_{idx:00}",
                poseKey = athleteId,
                portraitKey = athleteId,
                fullPoseSprite = includeFullBody ? (LoadOverhaulFullBody(athleteId) ?? GetCharacterPoseSprite("opponent")) : null,
                portraitSprite = LoadOverhaulPortrait(athleteId) ?? GetCharacterHeadPortraitSprite("opponent"),
                rarityColor = rarCol,
                spotlightAuraColor = new Color(blended.r, blended.g, blended.b, 0.30f),
                skylightTint = new Color(blended.r, blended.g, blended.b, 0.18f),
                spriteAtmosphereTint = Color.white,
                classCode = classCode,
                classFullLabel = FormatRoleCallout(classCode),
                jerseyTag = $"#{jNum}",
                mirrorX = false,
                poseScale = 1f,
                hasBakedFloorShadow = false
            };
        }

        public static void ApplyCharacterStageRigProfile(
            SerializedCharacterStageRig rig,
            in CharacterVisualProfile profile,
            bool showWatermark = true,
            bool dimmedLocked = false)
        {
            if (rig.characterImage != null)
            {
                rig.characterImage.sprite = profile.fullPoseSprite != null
                    ? profile.fullPoseSprite
                    : GetCharacterPoseSprite("idle");
                rig.characterImage.color = dimmedLocked
                    ? new Color(0.28f, 0.30f, 0.36f, 0.88f)
                    : profile.spriteAtmosphereTint;
                float sx = (profile.mirrorX ? -1f : 1f) * profile.poseScale;
                rig.characterImage.rectTransform.localScale = new Vector3(sx, profile.poseScale, 1f);
            }

            if (rig.radialHalo != null)
            {
                rig.radialHalo.gameObject.SetActive(true);
                rig.radialHalo.color = dimmedLocked
                    ? new Color(0.55f, 0.60f, 0.68f, 0.12f)
                    : profile.spotlightAuraColor;
            }

            if (rig.skylightBeam != null)
            {
                rig.skylightBeam.gameObject.SetActive(!dimmedLocked);
                if (!dimmedLocked)
                {
                    rig.skylightBeam.color = profile.skylightTint;
                }
            }

            if (rig.watermarkText != null)
            {
                bool showWm = showWatermark && !string.IsNullOrEmpty(profile.jerseyTag);
                rig.watermarkText.gameObject.SetActive(showWm);
                if (showWm)
                {
                    rig.watermarkText.text = profile.jerseyTag;
                    rig.watermarkText.color = new Color(
                        Mathf.Lerp(profile.spotlightAuraColor.r, 0.96f, 0.45f),
                        Mathf.Lerp(profile.spotlightAuraColor.g, 0.95f, 0.45f),
                        Mathf.Lerp(profile.spotlightAuraColor.b, 0.92f, 0.45f),
                        0.085f);
                }
            }

            if (rig.groundShadow != null)
            {
                rig.groundShadow.gameObject.SetActive(!profile.hasBakedFloorShadow);
            }
        }

        public static Image EnsureBacklitPortraitAura(Image portraitImg, Color auraRgb, float alpha, bool active = true)
        {
            if (portraitImg == null || portraitImg.transform.parent == null) return null;
            Transform parent = portraitImg.transform.parent;
            string auraName = portraitImg.gameObject.name + "_BacklitAura";
            Transform existing = parent.Find(auraName);
            Image auraImg = existing != null ? existing.GetComponent<Image>() : null;

            if (auraImg == null)
            {
                if (!active) return null;
                auraImg = CreateImage(
                    auraName,
                    parent,
                    GetRadialHaloSprite(),
                    new Color(auraRgb.r, auraRgb.g, auraRgb.b, alpha),
                    raycastTarget: false);

                RectTransform srcRt = portraitImg.rectTransform;
                RectTransform dstRt = auraImg.rectTransform;
                dstRt.anchorMin = srcRt.anchorMin;
                dstRt.anchorMax = srcRt.anchorMax;
                dstRt.pivot = srcRt.pivot;
                dstRt.anchoredPosition = srcRt.anchoredPosition;
                dstRt.sizeDelta = srcRt.sizeDelta * 1.12f;
                dstRt.offsetMin = srcRt.offsetMin;
                dstRt.offsetMax = srcRt.offsetMax;

                var le = auraImg.GetComponent<LayoutElement>();
                if (le == null) le = auraImg.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout = true;

                int targetIdx = portraitImg.transform.GetSiblingIndex();
                auraImg.transform.SetSiblingIndex(targetIdx);
            }

            auraImg.gameObject.SetActive(active);
            if (active)
            {
                auraImg.sprite = GetRadialHaloSprite();
                auraImg.color = new Color(auraRgb.r, auraRgb.g, auraRgb.b, Mathf.Clamp01(alpha));
            }
            return auraImg;
        }

        private static int ResolveCatalogRoleOrdinal(Spike.Meta.BaseDataRoot baseData, Spike.Meta.CharacterBaseData target)
        {
            if (baseData?.characters != null && target != null)
            {
                string role = target.DisplayClassCode;
                int ordinal = 0;
                for (int i = 0; i < baseData.characters.Count; i++)
                {
                    Spike.Meta.CharacterBaseData c = baseData.characters[i];
                    if (c == null) continue;
                    if (string.Equals(c.id, target.id, StringComparison.Ordinal))
                    {
                        return ordinal;
                    }
                    if (string.Equals(c.DisplayClassCode, role, StringComparison.OrdinalIgnoreCase))
                    {
                        ordinal++;
                    }
                }
            }
            return StablePositiveHash(target?.id);
        }

        private static int StablePositiveHash(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            uint h = 2166136261u;
            for (int i = 0; i < text.Length; i++)
            {
                h ^= text[i];
                h *= 16777619u;
            }
            return (int)(h & 0x7FFFFFFFu);
        }
    }

    public struct CharacterVisualProfile
    {
        public string id;
        public string poseKey;
        public string portraitKey;
        public Sprite fullPoseSprite;
        public Sprite portraitSprite;
        public Color rarityColor;
        public Color spotlightAuraColor;
        public Color skylightTint;
        public Color spriteAtmosphereTint;
        public string classCode;
        public string classFullLabel;
        public string jerseyTag;
        public bool mirrorX;
        public float poseScale;
        public bool hasBakedFloorShadow;
    }

    /// <summary>
    /// Reusable "Character-in-Scene" visual rig:
    /// Giant Faded Watermark + Overhead Skylight Beam + Soft Radial Chalk Halo +
    /// Court-Tape Floor Baseline + Grounded Dual Shadow + Single-Pose Silhouette.
    /// </summary>
    public sealed class CharacterStageRig
    {
        public RectTransform Root { get; }
        public Text WatermarkText { get; }
        public Image SkylightBeam { get; }
        public Image RadialHalo { get; }
        public Image FloorTapeLine { get; }
        public Image GroundShadow { get; }
        public Image CharacterImage { get; }

        public CharacterStageRig(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 rigSize,
            bool warmLighting = true,
            bool showCourtTape = true,
            int watermarkFontSize = 196)
        {
            Root = SpikeMetaVisualFactory.CreateAnchoredRect(name, parent, anchor, new Vector2(0.5f, 0f), anchoredPos, rigSize);

            // 1. Giant Faded Watermark (#07, 01, P1, S-RANK, LV)
            WatermarkText = SpikeMetaVisualFactory.CreateText(
                "Watermark",
                Root,
                "#07",
                watermarkFontSize,
                FontStyle.Bold,
                new Color(0.96f, 0.95f, 0.92f, 0.085f),
                TextAnchor.MiddleCenter);
            WatermarkText.rectTransform.anchorMin = new Vector2(0.5f, 0.56f);
            WatermarkText.rectTransform.anchorMax = new Vector2(0.5f, 0.56f);
            WatermarkText.rectTransform.sizeDelta = new Vector2(rigSize.x * 1.45f, watermarkFontSize * 1.35f);
            WatermarkText.rectTransform.anchoredPosition = new Vector2(0f, 34f);

            // 2. Vertical Overhead Skylight Beam
            SkylightBeam = SpikeMetaVisualFactory.CreateImage(
                "SkylightBeam",
                Root,
                SpikeMetaVisualFactory.GetSkylightBeamSprite(),
                warmLighting ? SpikeMetaVisualFactory.SkylightWarm : SpikeMetaVisualFactory.SkylightCool);
            SkylightBeam.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            SkylightBeam.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            SkylightBeam.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            SkylightBeam.rectTransform.sizeDelta = new Vector2(rigSize.x * 0.88f, 180f);
            SkylightBeam.rectTransform.anchoredPosition = new Vector2(0f, 70f);

            // 3. Soft Radial Chalk Halo behind silhouette (100% silhouette readability, zero white box)
            RadialHalo = SpikeMetaVisualFactory.CreateImage(
                "RadialChalkHalo",
                Root,
                SpikeMetaVisualFactory.GetRadialHaloSprite(),
                warmLighting ? SpikeMetaVisualFactory.WarmChalkHalo : SpikeMetaVisualFactory.CoolChalkHalo);
            RadialHalo.rectTransform.anchorMin = new Vector2(0.5f, 0.47f);
            RadialHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.47f);
            float haloDiameter = Mathf.Min(rigSize.x * 1.18f, rigSize.y * 0.96f);
            RadialHalo.rectTransform.sizeDelta = new Vector2(haloDiameter, haloDiameter);
            RadialHalo.rectTransform.anchoredPosition = Vector2.zero;

            // 4. Crisp Court-Tape Floor Line
            FloorTapeLine = SpikeMetaVisualFactory.CreateImage(
                "CourtTapeLine",
                Root,
                SpikeMetaVisualFactory.GetWhiteSprite(),
                SpikeMetaVisualFactory.CourtTapeLine);
            FloorTapeLine.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            FloorTapeLine.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            FloorTapeLine.rectTransform.sizeDelta = new Vector2(rigSize.x * 0.92f, 2.2f);
            FloorTapeLine.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            FloorTapeLine.gameObject.SetActive(showCourtTape);

            // 5. Grounded Dual Contact & Directional Cast Shadow
            GroundShadow = SpikeMetaVisualFactory.CreateImage(
                "GroundedShadow",
                Root,
                SpikeMetaVisualFactory.GetGroundedShadowSprite(),
                Color.white);
            GroundShadow.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            GroundShadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            GroundShadow.rectTransform.sizeDelta = new Vector2(rigSize.x * 0.68f, 54f);
            GroundShadow.rectTransform.anchoredPosition = new Vector2(0f, 16f);

            // 6. Crisp Single-Pose Athlete Silhouette
            CharacterImage = SpikeMetaVisualFactory.CreateImage(
                "AthleteSilhouette",
                Root,
                SpikeMetaVisualFactory.GetCharacterPoseSprite("idle"),
                Color.white);
            CharacterImage.preserveAspect = true;
            CharacterImage.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            CharacterImage.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            CharacterImage.rectTransform.pivot = new Vector2(0.5f, 0f);
            CharacterImage.rectTransform.sizeDelta = new Vector2(rigSize.x * 0.86f, rigSize.y * 0.88f);
            CharacterImage.rectTransform.anchoredPosition = new Vector2(0f, 16f);
        }

        public void Bind(string spritePose, string watermark, bool warmLighting = true, bool mirrorX = false)
        {
            CharacterImage.sprite = SpikeMetaVisualFactory.GetCharacterPoseSprite(spritePose);
            CharacterImage.rectTransform.localScale = new Vector3(mirrorX ? -1f : 1f, 1f, 1f);
            WatermarkText.text = watermark ?? string.Empty;
            RadialHalo.color = warmLighting ? SpikeMetaVisualFactory.WarmChalkHalo : SpikeMetaVisualFactory.CoolChalkHalo;
            SkylightBeam.color = warmLighting ? SpikeMetaVisualFactory.SkylightWarm : SpikeMetaVisualFactory.SkylightCool;
        }
    }

    /// <summary>
    /// Attaches and positions the real faceted Diamond sprite (fini_icon_diamond) inline next to a uGUI Text label,
    /// replacing legacy Unicode rhombus glyphs while preserving exact centering, alignment, and best-fit bounds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InlineDiamondTextLayout : UIBehaviour
    {
        private Text targetLabel;
        private Image diamondIcon;
        private Text suffixLabel;
        private bool capturedBaseOffsets;
        private Vector2 baseOffsetMin;
        private Vector2 baseOffsetMax;
        private string currentPrefix = string.Empty;
        private string currentSuffix = string.Empty;
        private float currentIconSize = 26f;
        private float currentGap = 5f;
        private bool iconVisible;
        private bool isApplyingLayout;

        public Image DiamondIcon => diamondIcon;
        public bool IsDiamondVisible => iconVisible && diamondIcon != null && diamondIcon.gameObject.activeSelf;

        public Image Bind(
            Text label,
            string prefixText,
            string suffixText,
            float iconSizePx,
            float gapPx,
            bool showDiamond)
        {
            if (label == null) return null;
            targetLabel = label;
            RectTransform rt = label.rectTransform;

            if (!capturedBaseOffsets)
            {
                baseOffsetMin = rt.offsetMin;
                baseOffsetMax = rt.offsetMax;
                capturedBaseOffsets = true;
            }

            currentPrefix = prefixText ?? string.Empty;
            currentSuffix = suffixText ?? string.Empty;
            currentIconSize = Mathf.Max(12f, iconSizePx);
            currentGap = Mathf.Max(1f, gapPx);
            iconVisible = showDiamond;

            EnsureChildren(label);
            RefreshLayoutImmediate();
            return diamondIcon;
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (!isApplyingLayout && targetLabel != null && capturedBaseOffsets)
            {
                RefreshLayoutImmediate();
            }
        }

        private void EnsureChildren(Text label)
        {
            if (diamondIcon == null)
            {
                Transform existing = label.transform.Find("InlineDiamondIcon");
                if (existing != null)
                {
                    diamondIcon = existing.GetComponent<Image>();
                }
                if (diamondIcon == null)
                {
                    diamondIcon = SpikeMetaVisualFactory.CreateImage(
                        "InlineDiamondIcon",
                        label.transform,
                        SpikeMetaVisualFactory.GetFiniTactileIconSprite(MetaIconKind.Diamond),
                        Color.white,
                        raycastTarget: false);
                    diamondIcon.preserveAspect = true;
                    Shadow dropShadow = diamondIcon.gameObject.AddComponent<Shadow>();
                    dropShadow.effectColor = new Color(0f, 0f, 0f, 0.48f);
                    dropShadow.effectDistance = new Vector2(1.2f, -1.5f);
                }
            }

            diamondIcon.sprite = SpikeMetaVisualFactory.GetFiniTactileIconSprite(MetaIconKind.Diamond);
            diamondIcon.color = Color.white;
            diamondIcon.preserveAspect = true;
            diamondIcon.raycastTarget = false;

            if (!string.IsNullOrEmpty(currentSuffix) && suffixLabel == null)
            {
                Transform existingSuf = label.transform.Find("InlineDiamondSuffix");
                if (existingSuf != null)
                {
                    suffixLabel = existingSuf.GetComponent<Text>();
                }
                if (suffixLabel == null)
                {
                    var go = new GameObject("InlineDiamondSuffix", typeof(RectTransform), typeof(CrispUiText));
                    go.transform.SetParent(label.transform, false);
                    suffixLabel = go.GetComponent<CrispUiText>();
                    suffixLabel.raycastTarget = false;
                    suffixLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
                    suffixLabel.verticalOverflow = VerticalWrapMode.Overflow;
                }
            }
        }

        public void RefreshLayoutImmediate()
        {
            if (isApplyingLayout || targetLabel == null || !capturedBaseOffsets) return;
            isApplyingLayout = true;
            try
            {
                RectTransform rt = targetLabel.rectTransform;
                if (!iconVisible)
                {
                    rt.offsetMin = baseOffsetMin;
                    rt.offsetMax = baseOffsetMax;
                    targetLabel.text = currentPrefix + currentSuffix;
                    if (diamondIcon != null) diamondIcon.gameObject.SetActive(false);
                    if (suffixLabel != null) suffixLabel.gameObject.SetActive(false);
                    return;
                }

                targetLabel.text = currentPrefix;
                float ppu = Mathf.Max(0.01f, targetLabel.pixelsPerUnit);

                // First restore base rect to measure available container width cleanly
                rt.offsetMin = baseOffsetMin;
                rt.offsetMax = baseOffsetMax;

                float fullWidth = rt.rect.width;
                float fullHeight = rt.rect.height;

                TextGenerationSettings measureSettings = targetLabel.GetGenerationSettings(new Vector2(Mathf.Max(64f, fullWidth), Mathf.Max(28f, fullHeight)));
                if (targetLabel.resizeTextForBestFit && targetLabel.resizeTextMaxSize > 0)
                {
                    measureSettings.fontSize = targetLabel.resizeTextMaxSize;
                }
                measureSettings.resizeTextForBestFit = false;
                measureSettings.richText = targetLabel.supportRichText;

                bool hasSuffix = !string.IsNullOrEmpty(currentSuffix);
                float suffixW = 0f;
                const float suffixGap = 2f;
                if (hasSuffix)
                {
                    TextGenerationSettings plainSettings = measureSettings;
                    plainSettings.richText = false;
                    suffixW = targetLabel.cachedTextGeneratorForLayout.GetPreferredWidth(currentSuffix, plainSettings) / ppu;
                }

                float tailReserve = currentGap + currentIconSize + (hasSuffix ? (suffixGap + suffixW) : 0f);
                if (fullWidth > tailReserve + 24f)
                {
                    rt.offsetMin = baseOffsetMin;
                    rt.offsetMax = new Vector2(baseOffsetMax.x - tailReserve, baseOffsetMax.y);
                }

                float availPrefixBoxW = Mathf.Max(16f, rt.rect.width);
                float rawPrefW = targetLabel.cachedTextGeneratorForLayout.GetPreferredWidth(currentPrefix, measureSettings) / ppu;
                float renderedPrefixW = fullWidth > 1f ? Mathf.Min(availPrefixBoxW, rawPrefW) : rawPrefW;
                float lineH = targetLabel.cachedTextGeneratorForLayout.GetPreferredHeight("8", measureSettings) / ppu;
                if (lineH <= 1f) lineH = currentIconSize;

                // Vertical anchor matching Lower / Middle / Upper TextAnchor
                float vAnchor = 0.5f;
                float iconOffsetY = 0f;
                TextAnchor align = targetLabel.alignment;
                if (align == TextAnchor.LowerLeft || align == TextAnchor.LowerCenter || align == TextAnchor.LowerRight)
                {
                    vAnchor = 0f;
                    iconOffsetY = Mathf.Min(Mathf.Max(14f, fullHeight * 0.5f), lineH * 0.52f);
                }
                else if (align == TextAnchor.UpperLeft || align == TextAnchor.UpperCenter || align == TextAnchor.UpperRight)
                {
                    vAnchor = 1f;
                    iconOffsetY = -Mathf.Min(Mathf.Max(14f, fullHeight * 0.5f), lineH * 0.52f);
                }

                // Horizontal X relative to geometric center of shrunk rt
                float textRightX;
                if (align == TextAnchor.UpperLeft || align == TextAnchor.MiddleLeft || align == TextAnchor.LowerLeft)
                {
                    textRightX = -availPrefixBoxW * 0.5f + renderedPrefixW;
                }
                else if (align == TextAnchor.UpperRight || align == TextAnchor.MiddleRight || align == TextAnchor.LowerRight)
                {
                    textRightX = availPrefixBoxW * 0.5f;
                }
                else
                {
                    textRightX = renderedPrefixW * 0.5f;
                }

                if (diamondIcon != null)
                {
                    diamondIcon.gameObject.SetActive(true);
                    RectTransform icRt = diamondIcon.rectTransform;
                    icRt.anchorMin = new Vector2(0.5f, vAnchor);
                    icRt.anchorMax = new Vector2(0.5f, vAnchor);
                    icRt.pivot = new Vector2(0.5f, 0.5f);
                    icRt.sizeDelta = new Vector2(currentIconSize, currentIconSize);
                    icRt.anchoredPosition = new Vector2(textRightX + currentGap + currentIconSize * 0.5f, iconOffsetY);
                }

                if (suffixLabel != null)
                {
                    suffixLabel.gameObject.SetActive(hasSuffix);
                    if (hasSuffix)
                    {
                        int effectiveFontSize = targetLabel.fontSize;
                        if (targetLabel.resizeTextForBestFit && rawPrefW > availPrefixBoxW && rawPrefW > 1f)
                        {
                            int maxFs = targetLabel.resizeTextMaxSize > 0 ? targetLabel.resizeTextMaxSize : targetLabel.fontSize;
                            effectiveFontSize = Mathf.Clamp(
                                Mathf.FloorToInt(maxFs * (availPrefixBoxW / rawPrefW)),
                                Mathf.Max(10, targetLabel.resizeTextMinSize),
                                maxFs);
                        }
                        else if (targetLabel.resizeTextForBestFit && targetLabel.resizeTextMaxSize > 0)
                        {
                            effectiveFontSize = targetLabel.resizeTextMaxSize;
                        }

                        suffixLabel.font = targetLabel.font;
                        suffixLabel.fontStyle = targetLabel.fontStyle;
                        suffixLabel.fontSize = effectiveFontSize;
                        suffixLabel.color = targetLabel.color;
                        suffixLabel.alignment = TextAnchor.MiddleLeft;
                        suffixLabel.text = currentSuffix;

                        RectTransform sufRt = suffixLabel.rectTransform;
                        sufRt.anchorMin = new Vector2(0.5f, vAnchor);
                        sufRt.anchorMax = new Vector2(0.5f, vAnchor);
                        sufRt.pivot = new Vector2(0f, 0.5f);
                        sufRt.sizeDelta = new Vector2(Mathf.Max(20f, suffixW + 8f), Mathf.Max(28f, lineH + 6f));
                        sufRt.anchoredPosition = new Vector2(textRightX + currentGap + currentIconSize + suffixGap, iconOffsetY);
                    }
                }
            }
            finally
            {
                isApplyingLayout = false;
            }
        }
    }
}
