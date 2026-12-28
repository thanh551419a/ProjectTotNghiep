using System;
using Spike.Meta;
using UnityEngine;

namespace Presentation.Character
{
    public struct AthleteAppearanceProfile
    {
        public string characterId;
        public string archetypeKey;      // "athlete_ss_thanh", "athlete_ss_ngoc", ..., "athlete_d_rookie"
        public bool isBespokeHero;       // true for flagship #99 Cao Minh Thanh & #01 Emperor Ryuji bespoke 3-expression sets
        public bool hasCaptainUnderline;
        public string displayName;
        public string jerseyNumberText;
        public string rarity;
        public string classCode;

        public int hairStyleIndex;
        public string hairAccentSprite;
        public bool hasPonytail;
        public bool hasWristband;

        public Color skinColor;
        public Color hairColor;
        public Color jerseyPrimary;
        public Color jerseyAccent;
        public Color shortsPrimary;
        public Color shortsAccent;
        public Color kneePadColor;
        public Color shoeAccent;
        public Color jerseyNumberColor;
        public Color signatureVfxColor;

        public float heightScale;
    }

    public static class AthleteAppearanceDatabase
    {
        private static readonly Color SkinPorcelain = new Color32(254, 228, 208, 255);
        private static readonly Color SkinLight = new Color32(252, 220, 196, 255);
        private static readonly Color SkinWarm = new Color32(248, 212, 184, 255);
        private static readonly Color SkinGolden = new Color32(242, 204, 174, 255);
        private static readonly Color SkinTan = new Color32(232, 190, 158, 255);
        private static readonly Color[] RosterSkinTones =
        {
            new Color32(254, 228, 208, 255),
            new Color32(252, 220, 196, 255),
            new Color32(248, 212, 184, 255),
            new Color32(242, 204, 174, 255),
            new Color32(232, 190, 158, 255)
        };

        private struct UniformKitPalette
        {
            public Color32 jerseyPrimary;
            public Color32 jerseyAccent;
            public Color32 shortsPrimary;
            public Color32 shortsAccent;
            public Color32 kneePad;
            public Color32 shoeAccent;
            public Color32 numberColor;
            public Color32 vfxColor;

            public UniformKitPalette(
                Color32 jPrim, Color32 jAcc, Color32 sPrim, Color32 sAcc,
                Color32 kPad, Color32 shoe, Color32 num, Color32 vfx)
            {
                jerseyPrimary = jPrim;
                jerseyAccent = jAcc;
                shortsPrimary = sPrim;
                shortsAccent = sAcc;
                kneePad = kPad;
                shoeAccent = shoe;
                numberColor = num;
                vfxColor = vfx;
            }
        }

        // 12 distinct collegiate & pro volleyball uniform kits so all 36 roster athletes have rich visual identity on court
        private static readonly UniformKitPalette[] RosterTeamKits =
        {
            // 0: Royal Cobalt & Sun Gold
            new UniformKitPalette(new Color32(36, 92, 190, 255), new Color32(242, 186, 58, 255), new Color32(26, 40, 74, 255), new Color32(242, 186, 58, 255), new Color32(238, 242, 248, 255), new Color32(46, 112, 218, 255), new Color32(252, 248, 236, 255), new Color32(82, 174, 255, 255)),
            // 1: Forest Emerald & Crisp Ivory
            new UniformKitPalette(new Color32(24, 116, 82, 255), new Color32(238, 246, 242, 255), new Color32(26, 44, 40, 255), new Color32(58, 196, 134, 255), new Color32(28, 36, 40, 255), new Color32(48, 184, 126, 255), new Color32(248, 252, 250, 255), new Color32(64, 228, 158, 255)),
            // 2: Pearl White & Sakura Magenta
            new UniformKitPalette(new Color32(244, 245, 250, 255), new Color32(198, 42, 92, 255), new Color32(34, 36, 48, 255), new Color32(218, 56, 108, 255), new Color32(34, 36, 48, 255), new Color32(198, 42, 92, 255), new Color32(164, 28, 72, 255), new Color32(255, 88, 154, 255)),
            // 3: Deep Amethyst & Silver
            new UniformKitPalette(new Color32(96, 62, 168, 255), new Color32(226, 230, 244, 255), new Color32(38, 34, 58, 255), new Color32(154, 118, 232, 255), new Color32(96, 62, 168, 255), new Color32(144, 104, 224, 255), new Color32(250, 248, 255, 255), new Color32(180, 124, 255, 255)),
            // 4: Pacific Teal & Deep Navy
            new UniformKitPalette(new Color32(26, 122, 146, 255), new Color32(242, 202, 86, 255), new Color32(24, 38, 56, 255), new Color32(66, 208, 226, 255), new Color32(26, 38, 56, 255), new Color32(52, 188, 212, 255), new Color32(250, 252, 254, 255), new Color32(68, 224, 240, 255)),
            // 5: Sunburst Tangerine & Charcoal
            new UniformKitPalette(new Color32(218, 96, 34, 255), new Color32(28, 34, 48, 255), new Color32(28, 34, 48, 255), new Color32(244, 142, 54, 255), new Color32(30, 36, 48, 255), new Color32(226, 106, 38, 255), new Color32(254, 250, 242, 255), new Color32(255, 146, 56, 255)),
            // 6: Sky Horizon & Slate
            new UniformKitPalette(new Color32(74, 148, 208, 255), new Color32(240, 246, 252, 255), new Color32(46, 62, 84, 255), new Color32(108, 184, 242, 255), new Color32(54, 68, 86, 255), new Color32(74, 148, 208, 255), new Color32(252, 254, 255, 255), new Color32(112, 206, 255, 255)),
            // 7: Obsidian Stealth & Electric Cyan
            new UniformKitPalette(new Color32(34, 40, 54, 255), new Color32(58, 206, 232, 255), new Color32(26, 30, 42, 255), new Color32(58, 206, 232, 255), new Color32(32, 38, 50, 255), new Color32(58, 206, 232, 255), new Color32(84, 226, 248, 255), new Color32(72, 232, 255, 255)),
            // 8: Ivory Gold & Burgundy Wine
            new UniformKitPalette(new Color32(244, 240, 232, 255), new Color32(138, 30, 52, 255), new Color32(86, 24, 38, 255), new Color32(232, 184, 78, 255), new Color32(86, 24, 38, 255), new Color32(138, 30, 52, 255), new Color32(118, 24, 44, 255), new Color32(238, 76, 98, 255)),
            // 9: Navy Storm & Volt Lime
            new UniformKitPalette(new Color32(30, 48, 92, 255), new Color32(168, 228, 64, 255), new Color32(24, 36, 68, 255), new Color32(168, 228, 64, 255), new Color32(236, 242, 246, 255), new Color32(142, 208, 52, 255), new Color32(246, 252, 236, 255), new Color32(178, 242, 74, 255)),
            // 10: Scarlet Blaze & Pure White
            new UniformKitPalette(new Color32(196, 40, 46, 255), new Color32(246, 248, 252, 255), new Color32(238, 242, 248, 255), new Color32(196, 40, 46, 255), new Color32(34, 38, 48, 255), new Color32(196, 40, 46, 255), new Color32(252, 252, 254, 255), new Color32(255, 92, 84, 255)),
            // 11: Glacier White & Royal Indigo
            new UniformKitPalette(new Color32(238, 244, 252, 255), new Color32(46, 84, 172, 255), new Color32(38, 68, 142, 255), new Color32(238, 244, 252, 255), new Color32(34, 42, 62, 255), new Color32(56, 102, 198, 255), new Color32(32, 62, 132, 255), new Color32(88, 158, 255, 255))
        };

        private static readonly string[] PvpRivalArchetypePool =
        {
            "athlete_d_rookie", "athlete_s_shinji", "athlete_s_akira",
            "athlete_a_mb", "athlete_a_ws", "athlete_a_se", "athlete_b_ws", "athlete_c_mb"
        };

        private static readonly string[] StageBossArchetypeRoster =
        {
            "athlete_d_rookie", "athlete_a_se", "athlete_c_mb", "athlete_a_mb",
            "athlete_b_ws", "athlete_a_ws", "athlete_s_shinji", "athlete_s_akira",
            "athlete_a_mb", "athlete_c_mb", "athlete_s_ryuji"
        };

        public static string FormatJerseyDisplayNumber(int jerseyNumber)
        {
            int clamped = Mathf.Clamp(jerseyNumber, 0, 99);
            return clamped == 0 ? "00" : clamped.ToString();
        }

        public static AthleteAppearanceProfile ResolveForActiveMatch(bool isOpponent)
        {
            SpikeMetaDataService svc = SpikeMetaDataService.Instance;
            BaseDataRoot baseData = null;
            if (svc != null)
            {
                try
                {
                    svc.EnsureInitialized();
                    baseData = svc.BaseData;
                }
                catch
                {
                    baseData = null;
                }
            }

            if (!isOpponent)
            {
                string charId = SpikeMetaSession.PlayerCharacterId;
                CharacterBaseData ch = null;
                if (!string.IsNullOrEmpty(charId) && baseData != null)
                {
                    ch = baseData.GetCharacter(charId);
                }
                if (ch == null && svc != null)
                {
                    ch = svc.GetEquippedBaseCharacter();
                }

                if (ch != null)
                {
                    return BuildFromCharacterData(ch);
                }

                int jNum = SpikeMetaSession.PlayerJerseyNumber > 0 ? SpikeMetaSession.PlayerJerseyNumber : 99;
                return BuildFromMetadata(
                    string.IsNullOrEmpty(charId) ? "char_ss_cao_minh_thanh" : charId,
                    SpikeMetaSession.PlayerName,
                    SpikeMetaSession.PlayerClass,
                    SpikeMetaSession.PlayerRarity,
                    jNum,
                    182,
                    false);
            }
            else
            {
                if (SpikeMetaSession.Mode == MetaMatchMode.PvP && SpikeMetaSession.PvpRival != null)
                {
                    PvpRivalData rv = SpikeMetaSession.PvpRival;
                    int rivalPoolIdx = ResolvePvpRivalPoolIndex(baseData, rv);
                    string arch = PvpRivalArchetypePool[((rivalPoolIdx % PvpRivalArchetypePool.Length) + PvpRivalArchetypePool.Length) % PvpRivalArchetypePool.Length];
                    AthleteAppearanceProfile pvpProf = BuildPreset(
                        arch,
                        rv.id,
                        rv.name,
                        rv.DisplayClassCode,
                        rv.rarity,
                        rv.jerseyNumber,
                        186,
                        isBespoke: false);
                    int rSeed = StablePositiveHash(rv.id) + Mathf.Max(0, rv.jerseyNumber);
                    ApplyIndividualRosterFlair(ref pvpProf, rSeed, isOpponent: true);
                    return pvpProf;
                }

                if (!string.IsNullOrEmpty(SpikeMetaSession.StageId) && baseData != null)
                {
                    StageBaseData stg = baseData.GetStage(SpikeMetaSession.StageId);
                    if (stg != null)
                    {
                        return BuildFromStageBoss(stg);
                    }
                }

                if (SpikeMetaSession.Mode != MetaMatchMode.None)
                {
                    int oppJ = SpikeMetaSession.OpponentJerseyNumber > 0 ? SpikeMetaSession.OpponentJerseyNumber : 1;
                    bool defaultRyuji = oppJ == 1 || oppJ == 88 ||
                                        (SpikeMetaSession.OpponentName != null &&
                                         SpikeMetaSession.OpponentName.IndexOf("ryuji", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (defaultRyuji)
                    {
                        return BuildPreset("athlete_s_ryuji", "stage_11_ryuji", SpikeMetaSession.OpponentName ?? "EMPEROR RYUJI", "WS", "SS", 1, 190, isBespoke: true);
                    }
                    return BuildFromMetadata(
                        "opp_" + (SpikeMetaSession.OpponentName ?? "rival"),
                        SpikeMetaSession.OpponentName,
                        SpikeMetaSession.OpponentClass,
                        SpikeMetaSession.OpponentRarity,
                        oppJ,
                        188,
                        true);
                }

                // Default exhibition / New Scene opponent -> flagship #1_ Emperor Ryuji
                return BuildPreset("athlete_s_ryuji", "opp_default_ryuji", "EMPEROR RYUJI", "WS", "SS", 1, 190, isBespoke: true);
            }
        }

        public static int ResolvePvpRivalPoolIndex(BaseDataRoot baseData, PvpRivalData rival)
        {
            if (rival == null) return 0;
            if (baseData?.pvpRivals != null)
            {
                for (int i = 0; i < baseData.pvpRivals.Count; i++)
                {
                    PvpRivalData item = baseData.pvpRivals[i];
                    if (item != null && string.Equals(item.id, rival.id, StringComparison.Ordinal))
                    {
                        return i;
                    }
                }
            }
            return StablePositiveHash(rival.id);
        }

        public static AthleteAppearanceProfile BuildFromCharacterData(CharacterBaseData ch)
        {
            if (ch == null)
            {
                return BuildPreset("athlete_ss_thanh", "char_ss_cao_minh_thanh", "CAO MINH THÀNH", "WS", "SS", 99, 180, isBespoke: true);
            }
            return BuildFromMetadata(
                ch.id,
                ch.name,
                ch.DisplayClassCode,
                ch.rarity,
                ch.jerseyNumber,
                ch.HeightCm,
                false);
        }

        public static AthleteAppearanceProfile BuildFromStageBoss(StageBaseData stg)
        {
            if (stg == null)
            {
                return BuildPreset("athlete_s_ryuji", "stage_11", "EMPEROR RYUJI", "WS", "SS", 1, 190, isBespoke: true);
            }
            int idx = Mathf.Max(0, stg.stageNumber - 1) % StageBossArchetypeRoster.Length;
            string arch = StageBossArchetypeRoster[idx];
            int hCm = string.Equals(stg.DisplayOpponentClassCode, "MB", StringComparison.OrdinalIgnoreCase) ? 193 : 185;
            bool isRyujiBoss = arch == "athlete_s_ryuji";
            AthleteAppearanceProfile bossProf = BuildPreset(
                arch,
                stg.id,
                stg.opponentName,
                stg.DisplayOpponentClassCode,
                stg.opponentRarity,
                stg.opponentJerseyNumber,
                hCm,
                isBespoke: isRyujiBoss);
            if (!isRyujiBoss)
            {
                int bossSeed = StablePositiveHash(stg.id) + Mathf.Max(0, stg.opponentJerseyNumber) * 11;
                ApplyIndividualRosterFlair(ref bossProf, bossSeed, isOpponent: true);
            }
            return bossProf;
        }

        /// <summary>
        /// Exact 1:1 archetype resolution matching SpikeMetaVisualFactory.ResolveOverhaulAthleteId
        /// (identical FNV-1a StablePositiveHash + jerseyNumber seed) so UI portrait, scoreboard headshot,
        /// and on-court V3 athlete head ALWAYS depict the exact same character!
        /// </summary>
        public static string ResolveUnifiedArchetypeKey(string charId, string classCode, string rarity, int jerseyNumber)
        {
            string id = (charId ?? string.Empty).ToLowerInvariant();
            if (id.Contains("cao_minh_thanh")) return "athlete_ss_thanh";
            if (id.Contains("tran_duc_ngoc")) return "athlete_ss_ngoc";
            if (id.Contains("do_duy_nam")) return "athlete_ss_nam";
            if (id.Contains("ryuji")) return "athlete_s_ryuji";
            if (id.Contains("shinji")) return "athlete_s_shinji";
            if (id.Contains("akira")) return "athlete_s_akira";

            int seedHash = StablePositiveHash(charId) + Mathf.Max(0, jerseyNumber);
            string cls = string.IsNullOrWhiteSpace(classCode) ? "WS" : classCode.Trim().ToUpperInvariant();
            string rar = string.IsNullOrWhiteSpace(rarity) ? "D" : rarity.Trim().ToUpperInvariant();

            if (rar.StartsWith("D", StringComparison.Ordinal))
                return (Math.Abs(seedHash) % 2 == 0) ? "athlete_d_rookie" : "athlete_b_ws";
            if (rar.StartsWith("C", StringComparison.Ordinal))
            {
                if (cls == "MB") return "athlete_c_mb";
                if (cls == "SE") return "athlete_a_se";
                return (Math.Abs(seedHash) % 2 == 0) ? "athlete_b_ws" : "athlete_d_rookie";
            }
            if (cls == "MB") return (Math.Abs(seedHash) % 2 == 0) ? "athlete_a_mb" : "athlete_s_shinji";
            if (cls == "SE") return (Math.Abs(seedHash) % 2 == 0) ? "athlete_a_se" : "athlete_s_akira";
            return (Math.Abs(seedHash) % 2 == 0) ? "athlete_a_ws" : "athlete_b_ws";
        }

        public static AthleteAppearanceProfile BuildFromMetadata(
            string charId,
            string displayName,
            string classCode,
            string rarity,
            int jerseyNumber,
            int heightCm,
            bool isOpponent)
        {
            string id = (charId ?? string.Empty).ToLowerInvariant();
            string cls = string.IsNullOrWhiteSpace(classCode) ? "WS" : classCode.Trim().ToUpperInvariant();
            string rar = string.IsNullOrWhiteSpace(rarity) ? "C" : rarity.Trim().ToUpperInvariant();

            string arch = ResolveUnifiedArchetypeKey(charId, cls, rar, jerseyNumber);
            bool isBespoke = (arch == "athlete_ss_thanh" && (id.Contains("cao_minh_thanh") || string.IsNullOrEmpty(id))) ||
                             (arch == "athlete_s_ryuji" && id.Contains("ryuji"));

            AthleteAppearanceProfile p = BuildPreset(arch, charId, displayName, cls, rar, jerseyNumber, heightCm, isBespoke);

            bool isSignature = id.Contains("cao_minh_thanh") || id.Contains("tran_duc_ngoc") ||
                               id.Contains("do_duy_nam") || id.Contains("ryuji") ||
                               id.Contains("shinji") || id.Contains("akira");
            if (!isSignature && !string.IsNullOrEmpty(charId))
            {
                int seed = StablePositiveHash(charId) + Mathf.Max(0, jerseyNumber) * 7;
                ApplyIndividualRosterFlair(ref p, seed, isOpponent);
            }

            return p;
        }

        private static AthleteAppearanceProfile BuildPreset(
            string arch,
            string charId,
            string displayName,
            string cls,
            string rar,
            int jerseyNumber,
            int heightCm,
            bool isBespoke)
        {
            float clampedCm = Mathf.Clamp(heightCm <= 0 ? 182 : heightCm, 152, 202);
            float hScale = Mathf.Lerp(0.92f, 1.10f, Mathf.InverseLerp(158f, 200f, clampedCm));

            var p = new AthleteAppearanceProfile
            {
                characterId = charId ?? arch,
                archetypeKey = arch,
                isBespokeHero = isBespoke,
                hasCaptainUnderline = arch == "athlete_s_ryuji" && (jerseyNumber == 1 || jerseyNumber == 88),
                displayName = displayName ?? "ATHLETE",
                jerseyNumberText = FormatJerseyDisplayNumber(jerseyNumber),
                rarity = rar ?? "C",
                classCode = cls ?? "WS",
                skinColor = SkinWarm,
                hairStyleIndex = 0,
                hairAccentSprite = null,
                hasPonytail = false,
                hasWristband = true,
                jerseyNumberColor = new Color32(252, 250, 246, 255),
                heightScale = hScale
            };

            switch (arch)
            {
                case "athlete_ss_thanh":
                    p.hairStyleIndex = 0;
                    p.hasWristband = false;
                    p.hairColor = new Color32(34, 34, 46, 255);
                    p.jerseyPrimary = new Color32(174, 34, 44, 255);
                    p.jerseyAccent = new Color32(230, 180, 76, 255);
                    p.shortsPrimary = new Color32(34, 38, 52, 255);
                    p.shortsAccent = new Color32(230, 180, 76, 255);
                    p.kneePadColor = new Color32(32, 36, 46, 255);
                    p.shoeAccent = new Color32(196, 42, 48, 255);
                    p.signatureVfxColor = new Color32(255, 86, 74, 255);
                    break;

                case "athlete_ss_ngoc":
                    p.hairStyleIndex = 1;
                    p.hairAccentSprite = "hair_1_accent";
                    p.hairColor = new Color32(30, 34, 44, 255);
                    p.jerseyPrimary = new Color32(30, 34, 44, 255);
                    p.jerseyAccent = new Color32(224, 178, 76, 255);
                    p.shortsPrimary = new Color32(26, 30, 40, 255);
                    p.shortsAccent = new Color32(224, 178, 76, 255);
                    p.kneePadColor = new Color32(28, 32, 40, 255);
                    p.shoeAccent = new Color32(224, 178, 76, 255);
                    p.signatureVfxColor = new Color32(248, 198, 72, 255);
                    break;

                case "athlete_ss_nam":
                    p.hairStyleIndex = 2;
                    p.hairColor = new Color32(42, 54, 96, 255);
                    p.jerseyPrimary = new Color32(34, 58, 128, 255);
                    p.jerseyAccent = new Color32(236, 182, 62, 255);
                    p.shortsPrimary = new Color32(28, 42, 86, 255);
                    p.shortsAccent = new Color32(236, 182, 62, 255);
                    p.kneePadColor = new Color32(30, 38, 56, 255);
                    p.shoeAccent = new Color32(58, 194, 240, 255);
                    p.signatureVfxColor = new Color32(68, 206, 255, 255);
                    break;

                case "athlete_s_ryuji":
                    p.hairStyleIndex = 3;
                    p.hairColor = new Color32(84, 56, 40, 255);
                    p.jerseyPrimary = new Color32(244, 198, 38, 255);
                    p.jerseyAccent = new Color32(30, 46, 78, 255);
                    p.shortsPrimary = new Color32(30, 46, 78, 255);
                    p.shortsAccent = new Color32(244, 198, 38, 255);
                    p.kneePadColor = new Color32(236, 240, 248, 255);
                    p.shoeAccent = new Color32(42, 102, 204, 255);
                    p.jerseyNumberColor = new Color32(26, 38, 66, 255);
                    p.signatureVfxColor = new Color32(255, 196, 42, 255);
                    break;

                case "athlete_s_shinji":
                    p.hairStyleIndex = 4;
                    p.hairColor = new Color32(32, 36, 46, 255);
                    p.jerseyPrimary = new Color32(240, 244, 250, 255);
                    p.jerseyAccent = new Color32(72, 146, 206, 255);
                    p.shortsPrimary = new Color32(66, 130, 188, 255);
                    p.shortsAccent = new Color32(240, 244, 250, 255);
                    p.kneePadColor = new Color32(32, 36, 46, 255);
                    p.shoeAccent = new Color32(72, 146, 206, 255);
                    p.jerseyNumberColor = new Color32(36, 74, 122, 255);
                    p.signatureVfxColor = new Color32(92, 196, 255, 255);
                    break;

                case "athlete_s_akira":
                    p.hairStyleIndex = 5;
                    p.skinColor = SkinLight;
                    p.hasWristband = false;
                    p.hairColor = new Color32(216, 224, 236, 255);
                    p.jerseyPrimary = new Color32(244, 248, 252, 255);
                    p.jerseyAccent = new Color32(52, 184, 204, 255);
                    p.shortsPrimary = new Color32(30, 42, 64, 255);
                    p.shortsAccent = new Color32(52, 184, 204, 255);
                    p.kneePadColor = new Color32(30, 42, 64, 255);
                    p.shoeAccent = new Color32(52, 184, 204, 255);
                    p.jerseyNumberColor = new Color32(26, 124, 146, 255);
                    p.signatureVfxColor = new Color32(72, 232, 246, 255);
                    break;

                case "athlete_a_ws":
                    p.hairStyleIndex = 6;
                    p.hairAccentSprite = "hair_6_accent";
                    p.hasPonytail = true;
                    p.hasWristband = false;
                    p.skinColor = SkinLight;
                    p.hairColor = new Color32(86, 56, 46, 255);
                    p.jerseyPrimary = new Color32(246, 246, 250, 255);
                    p.jerseyAccent = new Color32(194, 38, 88, 255);
                    p.shortsPrimary = new Color32(34, 38, 48, 255);
                    p.shortsAccent = new Color32(194, 38, 88, 255);
                    p.kneePadColor = new Color32(34, 38, 48, 255);
                    p.shoeAccent = new Color32(194, 38, 88, 255);
                    p.jerseyNumberColor = new Color32(168, 32, 74, 255);
                    p.signatureVfxColor = new Color32(255, 84, 152, 255);
                    break;

                case "athlete_a_mb":
                    p.hairStyleIndex = 4;
                    p.skinColor = SkinTan;
                    p.hairColor = new Color32(44, 38, 36, 255);
                    p.jerseyPrimary = new Color32(104, 72, 174, 255);
                    p.jerseyAccent = new Color32(48, 52, 66, 255);
                    p.shortsPrimary = new Color32(48, 52, 66, 255);
                    p.shortsAccent = new Color32(142, 108, 220, 255);
                    p.kneePadColor = new Color32(104, 72, 174, 255);
                    p.shoeAccent = new Color32(142, 108, 220, 255);
                    p.signatureVfxColor = new Color32(176, 118, 255, 255);
                    break;

                case "athlete_a_se":
                    p.hairStyleIndex = 7;
                    p.skinColor = SkinLight;
                    p.hairColor = new Color32(32, 46, 62, 255);
                    p.jerseyPrimary = new Color32(28, 112, 136, 255);
                    p.jerseyAccent = new Color32(238, 246, 250, 255);
                    p.shortsPrimary = new Color32(26, 38, 58, 255);
                    p.shortsAccent = new Color32(62, 204, 222, 255);
                    p.kneePadColor = new Color32(26, 38, 58, 255);
                    p.shoeAccent = new Color32(62, 204, 222, 255);
                    p.signatureVfxColor = new Color32(64, 220, 236, 255);
                    break;

                case "athlete_b_ws":
                    p.hairStyleIndex = 8;
                    p.hairAccentSprite = "hair_8_accent";
                    p.hasWristband = false;
                    p.hairColor = new Color32(124, 82, 54, 255);
                    p.jerseyPrimary = new Color32(38, 96, 192, 255);
                    p.jerseyAccent = new Color32(236, 178, 58, 255);
                    p.shortsPrimary = new Color32(30, 42, 68, 255);
                    p.shortsAccent = new Color32(236, 178, 58, 255);
                    p.kneePadColor = new Color32(238, 242, 248, 255);
                    p.shoeAccent = new Color32(38, 96, 192, 255);
                    p.signatureVfxColor = new Color32(78, 168, 255, 255);
                    break;

                case "athlete_c_mb":
                    p.hairStyleIndex = 4;
                    p.hairColor = new Color32(66, 56, 38, 255);
                    p.jerseyPrimary = new Color32(22, 108, 76, 255);
                    p.jerseyAccent = new Color32(236, 244, 240, 255);
                    p.shortsPrimary = new Color32(36, 44, 44, 255);
                    p.shortsAccent = new Color32(46, 186, 126, 255);
                    p.kneePadColor = new Color32(32, 36, 42, 255);
                    p.shoeAccent = new Color32(46, 186, 126, 255);
                    p.signatureVfxColor = new Color32(58, 224, 154, 255);
                    break;

                case "athlete_d_rookie":
                default:
                    p.hairStyleIndex = 0;
                    p.hasWristband = false;
                    p.hairColor = new Color32(128, 86, 54, 255);
                    p.jerseyPrimary = new Color32(76, 152, 208, 255);
                    p.jerseyAccent = new Color32(236, 242, 248, 255);
                    p.shortsPrimary = new Color32(54, 66, 82, 255);
                    p.shortsAccent = new Color32(236, 242, 248, 255);
                    p.kneePadColor = new Color32(54, 66, 82, 255);
                    p.shoeAccent = new Color32(76, 152, 208, 255);
                    p.signatureVfxColor = new Color32(110, 204, 255, 255);
                    break;
            }

            return p;
        }

        private static void ApplyIndividualRosterFlair(ref AthleteAppearanceProfile p, int seed, bool isOpponent)
        {
            int absSeed = Math.Abs(seed);
            int kitIdx = absSeed % RosterTeamKits.Length;
            // Assign distinct collegiate/pro team kit + deterministic subtle hue/value shift so all 36 roster athletes
            // and 11 stage bosses have individually recognizable kit, skin tone, and proportion identity on court!
            if ((absSeed % 3) != 0 || isOpponent)
            {
                UniformKitPalette kit = RosterTeamKits[kitIdx];
                p.jerseyPrimary = kit.jerseyPrimary;
                p.jerseyAccent = kit.jerseyAccent;
                p.shortsPrimary = kit.shortsPrimary;
                p.shortsAccent = kit.shortsAccent;
                p.kneePadColor = kit.kneePad;
                p.shoeAccent = kit.shoeAccent;
                p.jerseyNumberColor = kit.numberColor;
                p.signatureVfxColor = kit.vfxColor;
            }

            // Deterministic micro-tint shift on jerseyPrimary so teammates/archetype peers never collide 100% identically
            float shiftR = (((absSeed / 3) % 7) - 3) * 0.016f;
            float shiftG = (((absSeed / 7) % 7) - 3) * 0.016f;
            float shiftB = (((absSeed / 11) % 7) - 3) * 0.018f;
            p.jerseyPrimary = new Color(
                Mathf.Clamp01(p.jerseyPrimary.r + shiftR),
                Mathf.Clamp01(p.jerseyPrimary.g + shiftG),
                Mathf.Clamp01(p.jerseyPrimary.b + shiftB),
                1f);

            p.skinColor = RosterSkinTones[(absSeed / 5) % RosterSkinTones.Length];
            float microHeight = (((absSeed / 13) % 5) - 2) * 0.008f;
            p.heightScale = Mathf.Clamp(p.heightScale + microHeight, 0.91f, 1.10f);
            p.hasWristband = (absSeed % 2) == 0;
            EnsureReadableJerseyNumberContrast(ref p);
        }

        private static void EnsureReadableJerseyNumberContrast(ref AthleteAppearanceProfile p)
        {
            float jLum = 0.299f * p.jerseyPrimary.r + 0.587f * p.jerseyPrimary.g + 0.114f * p.jerseyPrimary.b;
            float nLum = 0.299f * p.jerseyNumberColor.r + 0.587f * p.jerseyNumberColor.g + 0.114f * p.jerseyNumberColor.b;
            if (Mathf.Abs(jLum - nLum) < 0.36f)
            {
                p.jerseyNumberColor = jLum > 0.60f
                    ? (Color)new Color32(26, 38, 66, 255)
                    : (Color)new Color32(252, 250, 244, 255);
            }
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
}
