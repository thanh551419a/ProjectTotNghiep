using System;
using Spike.Meta;
using UnityEngine;

namespace Presentation.Character
{
    public struct AthleteAppearanceProfile
    {
        public string characterId;
        public string displayName;
        public string jerseyNumberText;
        public string rarity;
        public string classCode;

        public int hairStyleIndex;       // 0..8 matching AnimeRig/hair_0..hair_8
        public string hairAccentSprite;  // optional non-tinted overlay: hair_1_accent, hair_6_accent, hair_8_accent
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
        private static readonly Color SkinLight = new Color32(252, 220, 196, 255);
        private static readonly Color SkinWarm = new Color32(248, 212, 184, 255);
        private static readonly Color SkinTan = new Color32(236, 196, 166, 255);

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
                    return BuildFromMetadata(
                        rv.id,
                        rv.name,
                        rv.DisplayClassCode,
                        rv.rarity,
                        rv.jerseyNumber,
                        186,
                        true);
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
                    return BuildFromMetadata(
                        "opp_" + (SpikeMetaSession.OpponentName ?? "rival"),
                        SpikeMetaSession.OpponentName,
                        SpikeMetaSession.OpponentClass,
                        SpikeMetaSession.OpponentRarity,
                        SpikeMetaSession.OpponentJerseyNumber > 0 ? SpikeMetaSession.OpponentJerseyNumber : 88,
                        188,
                        true);
                }

                return BuildPreset("athlete_ss_ngoc", "opp_default", "RIVAL", "MB", "SS", 88, 190);
            }
        }

        public static AthleteAppearanceProfile BuildFromCharacterData(CharacterBaseData ch)
        {
            if (ch == null)
            {
                return BuildPreset("athlete_ss_thanh", "char_ss_cao_minh_thanh", "CAO MINH THÀNH", "WS", "SS", 99, 180);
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

        private static AthleteAppearanceProfile BuildFromStageBoss(StageBaseData stg)
        {
            string[] bossRoster =
            {
                "athlete_d_rookie", "athlete_a_se", "athlete_c_mb", "athlete_a_mb",
                "athlete_b_ws", "athlete_a_ws", "athlete_s_shinji", "athlete_s_akira",
                "athlete_ss_ngoc", "athlete_ss_nam", "athlete_s_ryuji"
            };
            int idx = Mathf.Max(0, stg.stageNumber - 1) % bossRoster.Length;
            string arch = bossRoster[idx];
            int hCm = string.Equals(stg.DisplayOpponentClassCode, "MB", StringComparison.OrdinalIgnoreCase) ? 193 : 185;
            return BuildPreset(
                arch,
                stg.id,
                stg.opponentName,
                stg.DisplayOpponentClassCode,
                stg.opponentRarity,
                stg.opponentJerseyNumber,
                hCm);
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
            int seed = StableHash(id) + Mathf.Max(0, jerseyNumber) * 17;

            string arch;
            if (id.Contains("cao_minh_thanh")) arch = "athlete_ss_thanh";
            else if (id.Contains("tran_duc_ngoc")) arch = "athlete_ss_ngoc";
            else if (id.Contains("do_duy_nam")) arch = "athlete_ss_nam";
            else if (id.Contains("ryuji")) arch = "athlete_s_ryuji";
            else if (id.Contains("shinji")) arch = "athlete_s_shinji";
            else if (id.Contains("akira")) arch = "athlete_s_akira";
            else if (rar.StartsWith("D", StringComparison.Ordinal))
                arch = (seed % 2 == 0) ? "athlete_d_rookie" : "athlete_b_ws";
            else if (rar.StartsWith("C", StringComparison.Ordinal))
            {
                if (cls == "MB") arch = "athlete_c_mb";
                else if (cls == "SE") arch = "athlete_a_se";
                else arch = (seed % 2 == 0) ? "athlete_b_ws" : "athlete_d_rookie";
            }
            else if (cls == "MB") arch = (seed % 2 == 0) ? "athlete_a_mb" : "athlete_s_shinji";
            else if (cls == "SE") arch = (seed % 2 == 0) ? "athlete_a_se" : "athlete_s_akira";
            else arch = (seed % 2 == 0) ? "athlete_a_ws" : "athlete_b_ws";

            AthleteAppearanceProfile p = BuildPreset(arch, charId, displayName, cls, rar, jerseyNumber, heightCm);

            bool isSignature = id.Contains("cao_minh_thanh") || id.Contains("tran_duc_ngoc") ||
                               id.Contains("do_duy_nam") || id.Contains("ryuji") ||
                               id.Contains("shinji") || id.Contains("akira");
            if (!isSignature && !string.IsNullOrEmpty(charId))
            {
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
            int heightCm)
        {
            float clampedCm = Mathf.Clamp(heightCm <= 0 ? 182 : heightCm, 152, 200);
            float hScale = Mathf.Lerp(0.93f, 1.08f, Mathf.InverseLerp(158f, 198f, clampedCm));

            var p = new AthleteAppearanceProfile
            {
                characterId = charId ?? arch,
                displayName = displayName ?? "ATHLETE",
                jerseyNumberText = Mathf.Clamp(jerseyNumber, 0, 99).ToString("00"),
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
                    p.hairColor = new Color32(34, 34, 46, 255);
                    p.jerseyPrimary = new Color32(174, 34, 44, 255);
                    p.jerseyAccent = new Color32(230, 180, 76, 255);
                    p.shortsPrimary = new Color32(34, 38, 52, 255);
                    p.shortsAccent = new Color32(230, 180, 76, 255);
                    p.kneePadColor = new Color32(32, 36, 46, 255);
                    p.shoeAccent = new Color32(230, 180, 76, 255);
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
                    p.jerseyAccent = new Color32(24, 38, 58, 255);
                    p.shortsPrimary = new Color32(26, 38, 58, 255);
                    p.shortsAccent = new Color32(62, 204, 222, 255);
                    p.kneePadColor = new Color32(26, 38, 58, 255);
                    p.shoeAccent = new Color32(62, 204, 222, 255);
                    p.signatureVfxColor = new Color32(64, 220, 236, 255);
                    break;

                case "athlete_b_ws":
                    p.hairStyleIndex = 8;
                    p.hairAccentSprite = "hair_8_accent";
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
                    p.hairColor = new Color32(128, 86, 54, 255);
                    p.jerseyPrimary = new Color32(76, 152, 208, 255);
                    p.jerseyAccent = new Color32(94, 106, 122, 255);
                    p.shortsPrimary = new Color32(84, 96, 112, 255);
                    p.shortsAccent = new Color32(236, 242, 248, 255);
                    p.kneePadColor = new Color32(74, 84, 98, 255);
                    p.shoeAccent = new Color32(76, 152, 208, 255);
                    p.signatureVfxColor = new Color32(110, 204, 255, 255);
                    break;
            }

            return p;
        }

        private static void ApplyIndividualRosterFlair(ref AthleteAppearanceProfile p, int seed, bool isOpponent)
        {
            Color[] hairPalette =
            {
                new Color32(34, 38, 48, 255),
                new Color32(92, 60, 42, 255),
                new Color32(138, 92, 54, 255),
                new Color32(46, 62, 104, 255),
                new Color32(168, 56, 52, 255),
                new Color32(204, 168, 88, 255),
                new Color32(192, 204, 218, 255),
                new Color32(54, 82, 76, 255)
            };

            int variant = Math.Abs(seed) % 8;
            p.hairColor = Color.Lerp(p.hairColor, hairPalette[variant], 0.45f);
            p.hasWristband = (seed % 3) != 0;

            if (isOpponent)
            {
                p.jerseyAccent = Color.Lerp(p.jerseyAccent, new Color32(236, 84, 72, 255), 0.25f);
            }
            else if ((seed % 5) == 0)
            {
                p.jerseyAccent = Color.Lerp(p.jerseyAccent, new Color32(246, 196, 74, 255), 0.28f);
            }
        }

        private static int StableHash(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            unchecked
            {
                int h = 23;
                for (int i = 0; i < s.Length; i++)
                {
                    h = h * 31 + s[i];
                }
                return Math.Abs(h);
            }
        }
    }
}

