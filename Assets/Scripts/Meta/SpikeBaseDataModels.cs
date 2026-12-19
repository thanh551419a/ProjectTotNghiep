using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spike.Meta
{
    public enum CharacterRoleClass
    {
        WS = 0,
        MB = 1,
        Se = 2
    }

    public static class CharacterRoleClassUtility
    {
        public static CharacterRoleClass Parse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return CharacterRoleClass.WS;

            string clean = raw.Trim();
            if (string.Equals(clean, "MB", StringComparison.OrdinalIgnoreCase) ||
                clean.IndexOf("BLOCK", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return CharacterRoleClass.MB;
            }

            if (string.Equals(clean, "SE", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(clean, "SET", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(clean, "S", StringComparison.OrdinalIgnoreCase) ||
                clean.IndexOf("SETTER", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return CharacterRoleClass.Se;
            }

            return CharacterRoleClass.WS;
        }

        public static string ToDisplayCode(CharacterRoleClass roleClass)
        {
            switch (roleClass)
            {
                case CharacterRoleClass.MB:
                    return "MB";
                case CharacterRoleClass.Se:
                    return "Se";
                case CharacterRoleClass.WS:
                default:
                    return "WS";
            }
        }

        public static string ToDisplayCode(string raw) => ToDisplayCode(Parse(raw));

        public static string ToFullName(CharacterRoleClass roleClass)
        {
            switch (roleClass)
            {
                case CharacterRoleClass.MB:
                    return "MIDDLE BLOCKER";
                case CharacterRoleClass.Se:
                    return "SETTER";
                case CharacterRoleClass.WS:
                default:
                    return "WING SPIKER";
            }
        }
    }

    [Serializable]
    public struct CharacterSimStats
    {
        public float attack;
        public float defense;
        public float speed;
        public float jump;

        public CharacterSimStats(float attack, float defense, float speed, float jump)
        {
            this.attack = attack;
            this.defense = defense;
            this.speed = speed;
            this.jump = jump;
        }

        public int Overall => Mathf.RoundToInt((attack + defense + speed + jump) * 0.25f);
    }

    [Serializable]
    public sealed class BaseDataRoot
    {
        public int schemaVersion = 1;
        public MatchRulesConfig matchRules = new MatchRulesConfig();
        public List<RarityTierConfig> rarityConfigs = new List<RarityTierConfig>();
        public List<CharacterBaseData> characters = new List<CharacterBaseData>();
        public List<StageBaseData> stages = new List<StageBaseData>();
        public List<PvpRivalData> pvpRivals = new List<PvpRivalData>();
        public UpgradeCostConfig upgradeCostConfig = new UpgradeCostConfig();

        public CharacterBaseData GetCharacter(string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || characters == null) return null;
            for (int i = 0; i < characters.Count; i++)
            {
                CharacterBaseData c = characters[i];
                if (c != null && string.Equals(c.id, characterId, StringComparison.Ordinal))
                    return c;
            }
            return null;
        }

        public RarityTierConfig GetRarityConfig(string rarity)
        {
            if (string.IsNullOrEmpty(rarity) || rarityConfigs == null) return null;
            for (int i = 0; i < rarityConfigs.Count; i++)
            {
                RarityTierConfig r = rarityConfigs[i];
                if (r != null && string.Equals(r.rarity, rarity, StringComparison.OrdinalIgnoreCase))
                    return r;
            }
            return null;
        }

        public int GetRaritySortOrder(string rarity)
        {
            if (string.IsNullOrEmpty(rarity) || rarityConfigs == null) return -1;
            for (int i = 0; i < rarityConfigs.Count; i++)
            {
                RarityTierConfig r = rarityConfigs[i];
                if (r != null && string.Equals(r.rarity, rarity, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public StageBaseData GetStage(string stageId)
        {
            if (string.IsNullOrEmpty(stageId) || stages == null) return null;
            for (int i = 0; i < stages.Count; i++)
            {
                StageBaseData s = stages[i];
                if (s != null && string.Equals(s.id, stageId, StringComparison.Ordinal))
                    return s;
            }
            return null;
        }

        public int GetStageIndex(string stageId)
        {
            if (string.IsNullOrEmpty(stageId) || stages == null) return -1;
            for (int i = 0; i < stages.Count; i++)
            {
                StageBaseData s = stages[i];
                if (s != null && string.Equals(s.id, stageId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        public StageBaseData GetNextStage(string currentStageId)
        {
            int index = GetStageIndex(currentStageId);
            if (index < 0 || stages == null || index + 1 >= stages.Count) return null;
            return stages[index + 1];
        }

        public PvpRivalData GetPvpRival(string rivalId)
        {
            if (string.IsNullOrEmpty(rivalId) || pvpRivals == null) return null;
            for (int i = 0; i < pvpRivals.Count; i++)
            {
                PvpRivalData r = pvpRivals[i];
                if (r != null && string.Equals(r.id, rivalId, StringComparison.Ordinal))
                    return r;
            }
            return null;
        }
    }

    [Serializable]
    public sealed class MatchRulesConfig
    {
        public int targetScore = 11;
        public int threeStarMaxLostPoints = 0;
        public int twoStarMaxLostPoints = 6;
        public int pvpMinStake = 3;
        public int pvpMaxStake = 10;
        public int gachaCostDiamonds = 1;
        public int gachaTenPullCostDiamonds = 10;
        public int maxBreakthroughTier = 5;
        public int accountBaseExpPerLevel = 500;
        public int accountExpGrowthPerLevel = 250;
        public int accountLevelUpDiamondReward = 1;
        public int upgradeStepPoints = 10;
        public int maxUpgradeAttributeCap = 200;
    }

    [Serializable]
    public sealed class RarityTierConfig
    {
        public string rarity = "C";
        public float gachaWeightPercent = 10f;
        public int statCap = 150;
        public int maxUpgradePointPool = 110;
        public int breakthroughRandomPointsPerTier = 5;
        public int maxTierDuplicateGold = 240;
        public int maxTierDuplicateExp = 130;
        public string colorHex = "#3ED16A";

        public Color GetUnityColor()
        {
            if (!string.IsNullOrEmpty(colorHex) && ColorUtility.TryParseHtmlString(colorHex, out Color parsed))
                return parsed;
            return Color.white;
        }
    }

    [Serializable]
    public sealed class CharacterBaseData
    {
        public string id;
        public string name;
        public int jerseyNumber;
        public string position = "WS";
        public string characterClass = "WS";
        public string rarity = "C";
        public string spritePose = "idle";
        public int baseAttack = 110;
        public int baseDefense = 90;
        public int baseSpeed = 100;
        public int baseJump = 100;
        public int customUpgradePointPool = 0;
        public int customStatCap = 0;
        public int customHeightCm = 0;

        public CharacterRoleClass RoleClass => CharacterRoleClassUtility.Parse(characterClass);
        public string DisplayClassCode => CharacterRoleClassUtility.ToDisplayCode(RoleClass);
        public int HeightCm => customHeightCm > 0 ? customHeightCm : (175 + ((jerseyNumber * 5 + baseJump / 10) % 22));
        public string MaterialKey => BreakthroughMaterialEntry.GetMaterialKey(position, rarity);
        public int BaseOverall => Mathf.RoundToInt((baseAttack + baseDefense + baseSpeed + baseJump) * 0.25f);
        public CharacterSimStats ToBaseSimStats() => new CharacterSimStats(baseAttack, baseDefense, baseSpeed, baseJump);
    }

    [Serializable]
    public sealed class StageBaseData
    {
        public string id;
        public int stageNumber;
        public string name;
        public string title;
        public string environment = "Gym";
        public string difficulty = "Easy";
        public string opponentName = "ROOKIE BLOCKER";
        public int opponentJerseyNumber = 19;
        public string opponentClass = "MB";
        public string opponentRarity = "D";
        public string opponentSpritePose = "opponent";
        public int opponentAttack = 25;
        public int opponentDefense = 75;
        public int opponentSpeed = 80;
        public int opponentJump = 95;
        public int goldReward = 250;
        public int upgradeExpReward = 120;
        public int accountExpReward = 180;
        public int firstThreeStarDiamonds = 1;
        public bool isTutorialStage;
        public int tutorialStageIndex = -1;
        public string sceneName;
        public bool autoThreeStars;

        public CharacterRoleClass OpponentRoleClass => CharacterRoleClassUtility.Parse(opponentClass);
        public string DisplayOpponentClassCode => CharacterRoleClassUtility.ToDisplayCode(OpponentRoleClass);
        public CharacterSimStats GetOpponentStats() =>
            new CharacterSimStats(opponentAttack, opponentDefense, opponentSpeed, opponentJump);
    }

    [Serializable]
    public sealed class PvpRivalData
    {
        public string id;
        public string name;
        public string title;
        public int stakeTier = 0; // 0 = legacy shared rival, >0 = exclusive wager pool (3, 5, 8, 10)
        public int jerseyNumber = 1;
        public string characterClass = "WS";
        public string rarity = "B";
        public string environment = "Stadium";
        public string spritePose = "opponent";
        public int attack = 135;
        public int defense = 130;
        public int speed = 135;
        public int jump = 140;
        public int statPerStakeDiamond = 2;

        public CharacterRoleClass RoleClass => CharacterRoleClassUtility.Parse(characterClass);
        public string DisplayClassCode => CharacterRoleClassUtility.ToDisplayCode(RoleClass);

        public CharacterSimStats GetScaledStats(int stakeDiamonds, int minStake = 3)
        {
            if (stakeTier > 0 && statPerStakeDiamond <= 0)
            {
                return new CharacterSimStats(attack, defense, speed, jump);
            }
            int bonusSteps = Mathf.Max(0, stakeDiamonds - minStake);
            int delta = bonusSteps * Mathf.Max(0, statPerStakeDiamond);
            return new CharacterSimStats(attack + delta, defense + delta, speed + delta, jump + delta);
        }
    }

    public enum StatAttributeKind
    {
        Attack = 0,
        Defense = 1,
        Speed = 2,
        Jump = 3
    }

    [Serializable]
    public sealed class UpgradeCostConfig
    {
        public int upgradeStepPoints = 10;
        public int maxUpgradeAttributeCap = 200;
        public int statCostBaseline = 100;
        public int baseGoldPerStep = 150;
        public int goldPerCurrentStatPoint = 2;
        public int goldPerCharacterLevel = 8;
        public int baseExpPerStep = 65;
        public int expPerCurrentStatPoint = 1;
        public int expPerCharacterLevel = 4;

        // Distinct asymmetric Gold vs EXP cost ratios per attribute type:
        // - Attack (ATK): High Gold, Low EXP
        // - Defense (DEF): Moderate-High Gold, Moderate-Low EXP
        // - Speed (SPD): Moderate-Low Gold, Moderate-High EXP
        // - Jump (JMP): Low Gold, High EXP
        public float atkGoldMultiplier = 1.45f;
        public float atkExpMultiplier = 0.55f;
        public float defGoldMultiplier = 1.20f;
        public float defExpMultiplier = 0.80f;
        public float spdGoldMultiplier = 0.80f;
        public float spdExpMultiplier = 1.30f;
        public float jmpGoldMultiplier = 0.55f;
        public float jmpExpMultiplier = 1.65f;

        public void ResolveAttributeCostMultipliers(StatAttributeKind kind, out float goldMult, out float expMult)
        {
            switch (kind)
            {
                case StatAttributeKind.Attack:
                    goldMult = atkGoldMultiplier > 0.05f ? atkGoldMultiplier : 1.45f;
                    expMult = atkExpMultiplier > 0.05f ? atkExpMultiplier : 0.55f;
                    return;
                case StatAttributeKind.Defense:
                    goldMult = defGoldMultiplier > 0.05f ? defGoldMultiplier : 1.20f;
                    expMult = defExpMultiplier > 0.05f ? defExpMultiplier : 0.80f;
                    return;
                case StatAttributeKind.Speed:
                    goldMult = spdGoldMultiplier > 0.05f ? spdGoldMultiplier : 0.80f;
                    expMult = spdExpMultiplier > 0.05f ? spdExpMultiplier : 1.30f;
                    return;
                case StatAttributeKind.Jump:
                    goldMult = jmpGoldMultiplier > 0.05f ? jmpGoldMultiplier : 0.55f;
                    expMult = jmpExpMultiplier > 0.05f ? jmpExpMultiplier : 1.65f;
                    return;
                default:
                    goldMult = 1.0f;
                    expMult = 1.0f;
                    return;
            }
        }

        public void ComputeSingleStepCost(int currentStatValue, int projectedLevel, out int goldCost, out int expCost)
        {
            int statAboveBase = Mathf.Max(0, currentStatValue - statCostBaseline);
            int levelAboveOne = Mathf.Max(0, projectedLevel - 1);
            goldCost = Mathf.Max(1, baseGoldPerStep + statAboveBase * goldPerCurrentStatPoint + levelAboveOne * goldPerCharacterLevel);
            expCost = Mathf.Max(1, baseExpPerStep + statAboveBase * expPerCurrentStatPoint + levelAboveOne * expPerCharacterLevel);
        }

        public void ComputeSingleStepCost(
            StatAttributeKind attributeKind,
            int currentStatValue,
            int projectedLevel,
            out int goldCost,
            out int expCost)
        {
            ComputeSingleStepCost(currentStatValue, projectedLevel, out int rawGold, out int rawExp);
            ResolveAttributeCostMultipliers(attributeKind, out float gMult, out float eMult);
            goldCost = Mathf.Max(1, Mathf.RoundToInt(rawGold * gMult));
            expCost = Mathf.Max(1, Mathf.RoundToInt(rawExp * eMult));
        }
    }
}
