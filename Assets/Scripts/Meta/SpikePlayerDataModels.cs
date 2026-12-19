using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spike.Meta
{
    [Serializable]
    public sealed class PlayerSaveData
    {
        public const int CurrentSaveVersion = 2;

        public int saveVersion = CurrentSaveVersion;
        public int accountLevel = 1;
        public int accountExp = 0;
        public int gold = SpikeMetaDataService.NewPlayerStarterGold;
        public int upgradeExp = SpikeMetaDataService.NewPlayerStarterUpgradeExp;
        public int diamonds = SpikeMetaDataService.NewPlayerStarterDiamonds;
        public string equippedCharacterId = "char_k_tanaka";
        public float bgmVolume = 0.80f;
        public float sfxVolume = 0.85f;
        public bool useTouchControls = true;
        public bool hasCompletedTutorial = false;
        public int activePvpEscrowDiamonds = 0;
        public string last_Recieve_Gift = "";
        public string dailyGiftCycleStartDate = "";
        public int dailyGiftClaimDay = 0;
        public List<OwnedCharacterData> ownedCharacters = new List<OwnedCharacterData>();
        public List<BreakthroughMaterialEntry> breakthroughMaterials = new List<BreakthroughMaterialEntry>();
        public List<StageProgressData> stageProgress = new List<StageProgressData>();

        public OwnedCharacterData FindOwnedCharacter(string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || ownedCharacters == null) return null;
            for (int i = 0; i < ownedCharacters.Count; i++)
            {
                OwnedCharacterData item = ownedCharacters[i];
                if (item != null && string.Equals(item.characterId, characterId, StringComparison.Ordinal))
                    return item;
            }
            return null;
        }

        public BreakthroughMaterialEntry FindMaterial(string materialKey)
        {
            if (string.IsNullOrEmpty(materialKey) || breakthroughMaterials == null) return null;
            for (int i = 0; i < breakthroughMaterials.Count; i++)
            {
                BreakthroughMaterialEntry entry = breakthroughMaterials[i];
                if (entry != null && string.Equals(entry.materialKey, materialKey, StringComparison.OrdinalIgnoreCase))
                    return entry;
            }
            return null;
        }

        public StageProgressData FindStageProgress(string stageId)
        {
            if (string.IsNullOrEmpty(stageId) || stageProgress == null) return null;
            for (int i = 0; i < stageProgress.Count; i++)
            {
                StageProgressData entry = stageProgress[i];
                if (entry != null && string.Equals(entry.stageId, stageId, StringComparison.Ordinal))
                    return entry;
            }
            return null;
        }
    }

    [Serializable]
    public sealed class OwnedCharacterData
    {
        public string characterId;
        public int level = 1;
        public int attack;
        public int defense;
        public int speed;
        public int jump;
        public int spentAtkPoints = 0;
        public int spentDefPoints = 0;
        public int spentSpdPoints = 0;
        public int spentJmpPoints = 0;
        public int breakthroughTier = 0;
        public int bonusAtkFromBt = 0;
        public int bonusDefFromBt = 0;
        public int bonusSpdFromBt = 0;
        public int bonusJmpFromBt = 0;

        public int SpentUpgradePoints =>
            Mathf.Max(0, spentAtkPoints) +
            Mathf.Max(0, spentDefPoints) +
            Mathf.Max(0, spentSpdPoints) +
            Mathf.Max(0, spentJmpPoints);

        public int Overall => Mathf.RoundToInt((attack + defense + speed + jump) * 0.25f);

        public CharacterSimStats ToSimStats() => new CharacterSimStats(attack, defense, speed, jump);

        public static OwnedCharacterData CreateFromBase(CharacterBaseData baseChar)
        {
            if (baseChar == null) throw new ArgumentNullException(nameof(baseChar));
            return new OwnedCharacterData
            {
                characterId = baseChar.id,
                level = 1,
                attack = baseChar.baseAttack,
                defense = baseChar.baseDefense,
                speed = baseChar.baseSpeed,
                jump = baseChar.baseJump,
                spentAtkPoints = 0,
                spentDefPoints = 0,
                spentSpdPoints = 0,
                spentJmpPoints = 0,
                breakthroughTier = 0,
                bonusAtkFromBt = 0,
                bonusDefFromBt = 0,
                bonusSpdFromBt = 0,
                bonusJmpFromBt = 0
            };
        }
    }

    [Serializable]
    public sealed class BreakthroughMaterialEntry
    {
        public string materialKey;
        public string position = "WS";
        public string rarity = "C";
        public int count;

        public static string GetMaterialKey(string position, string rarity)
        {
            string cleanPos = string.IsNullOrWhiteSpace(position) ? "WS" : position.Trim().ToUpperInvariant();
            string cleanRarity = string.IsNullOrWhiteSpace(rarity) ? "D" : rarity.Trim().ToUpperInvariant();
            return $"{cleanPos} - {cleanRarity}";
        }
    }

    [Serializable]
    public sealed class StageProgressData
    {
        public string stageId;
        public bool unlocked;
        public int bestStars;
        public bool threeStarDiamondClaimed;
        public int clearCount;
    }

    [Serializable]
    public sealed class RecruitmentOutcome
    {
        public bool success;
        public string errorMessage;
        public bool isDuplicate;
        public CharacterBaseData characterBase;
        public OwnedCharacterData ownedInstance;
        public string materialKey;
        public int materialAwarded;
        public int newMaterialCount;
        public bool overflowConverted;
        public int overflowGoldAwarded;
        public int overflowExpAwarded;
        public int remainingDiamonds;
    }

    [Serializable]
    public sealed class BatchRecruitmentOutcome
    {
        public bool success;
        public string errorMessage;
        public int pullCount;
        public int totalDiamondsSpent;
        public int remainingDiamonds;
        public int newCharactersCount;
        public int duplicateStonesCount;
        public int overflowGoldTotal;
        public int overflowExpTotal;
        public List<RecruitmentOutcome> results = new List<RecruitmentOutcome>();
        public List<BreakthroughMaterialEntry> aggregatedStones = new List<BreakthroughMaterialEntry>();
    }

    [Serializable]
    public sealed class BreakthroughStoneSlotInfo
    {
        public string materialKey;
        public string position;
        public string rarity;
        public string colorHex;
        public int ownedCount;
        public int totalMatchingAthletes;
        public int ownedMatchingAthletes;
        public bool allCatalogAthletesMaxed;
        public List<CharacterBaseData> compatibleCharacters = new List<CharacterBaseData>();
    }

    [Serializable]
    public struct UpgradePreviewResult
    {
        public bool canCommit;
        public bool hasAnyChange;
        public string blockReason;
        public int stepSize;
        public int totalSteps;
        public int positiveUpgradeSteps;
        public int negativeDowngradeSteps;
        public int pointsSpentInPreview;
        public int maxPoolPoints;
        public int currentSpentPoints;
        public int currentRemainingPoints;
        public int projectedRemainingPoints;
        public int perStatPointCap;
        public bool isPoolExhausted;
        public bool canAddAttackStep;
        public bool canAddDefenseStep;
        public bool canAddSpeedStep;
        public bool canAddJumpStep;
        public bool canRemoveAttackStep;
        public bool canRemoveDefenseStep;
        public bool canRemoveSpeedStep;
        public bool canRemoveJumpStep;
        public int goldCost;
        public int upgradeExpCost;
        public int currentGold;
        public int currentUpgradeExp;
        public int nextAtkStepGold;
        public int nextAtkStepExp;
        public int nextDefStepGold;
        public int nextDefStepExp;
        public int nextSpdStepGold;
        public int nextSpdStepExp;
        public int nextJmpStepGold;
        public int nextJmpStepExp;
        public int projectedLevel;
        public int projectedPointAttack;
        public int projectedPointDefense;
        public int projectedPointSpeed;
        public int projectedPointJump;
        public int projectedAttack;
        public int projectedDefense;
        public int projectedSpeed;
        public int projectedJump;
        public int pointAttackCap;
        public int pointDefenseCap;
        public int pointSpeedCap;
        public int pointJumpCap;
        public int effectiveAttackCap;
        public int effectiveDefenseCap;
        public int effectiveSpeedCap;
        public int effectiveJumpCap;
    }

    [Serializable]
    public struct BreakthroughResult
    {
        public bool success;
        public string errorMessage;
        public string characterId;
        public string materialKey;
        public int previousTier;
        public int newTier;
        public int remainingMaterialCount;
        public int addedAttack;
        public int addedDefense;
        public int addedSpeed;
        public int addedJump;
        public int totalPointsAdded;
    }

    [Serializable]
    public struct StoneFusionResult
    {
        public bool success;
        public string errorMessage;
        public string sourceMaterialKey;
        public string targetMaterialKey;
        public string position;
        public string sourceRarity;
        public string targetRarity;
        public int consumedCount;
        public int createdCount;
        public int remainingSourceCount;
        public int newTargetCount;
    }

    [Serializable]
    public sealed class MatchSettlementResult
    {
        public string stageId;
        public bool playerWon;
        public int playerScore;
        public int opponentScore;
        public int starsEarned;
        public int previousBestStars;
        public int newBestStars;
        public int goldEarned;
        public int upgradeExpEarned;
        public int accountExpEarned;
        public int firstThreeStarDiamondEarned;
        public int accountLevelsGained;
        public int levelUpDiamondsEarned;
        public int previousAccountLevel;
        public int newAccountLevel;
        public string unlockedNextStageId;

        public int TotalDiamondsEarned => firstThreeStarDiamondEarned + levelUpDiamondsEarned;
    }

    [Serializable]
    public sealed class PvPSettlementResult
    {
        public bool valid;
        public bool playerWon;
        public int stakeDiamonds;
        public int playerScore;
        public int opponentScore;
        public int payoutDiamonds;
        public int netDiamondDelta;
        public int remainingDiamonds;
    }
}
