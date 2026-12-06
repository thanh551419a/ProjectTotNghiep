#pragma once
#include <algorithm>
#include <cmath>
#include "../ComponentPools/ComponentPool.h"
#include "../Components/PositionComponent.h"
#include "../Components/SizeComponent.h"
#include "../Components/JumpUpFrameComponent.h"
#include "../Components/BallTrajectoryComponent.h"
#include "../Components/CharacterComponents.h"
#include "../Components/CharacterStatsComponent.h"
#include "../States/ActionState.h"
#include "../States/AirborneState.h"
#include "../States/BallGamePlayState.h"
#include "../States/MatchState.h"
#include "../States/RallyState.h"

#include "../../Config/Match/MatchEntityConfig.h"
#include "../../Config/Match/MatchObjectConfig.h"
#include "../../Config/ECS/ChunkConfig.h"
#include "../../Config/Match/BigRect.h"
#include "../../Config/System/SystemConf.h"

using namespace ChunkConfig;
using namespace BigRect;
using namespace SystemConfig;
using namespace MatchObjectConfig;

class ComponentStorage
{
public:
    ComponentPool<PositionComponent> characterPositionPool;
    ComponentPool<SizeComponent> characterSizePool;
    ComponentPool<PositionComponent> ballPositionPool;
    ComponentPool<JumpUpFrameComponent> jumpUpFramePool;
    ComponentPool<BallTrajectoryComponent> ballTrajectoryPool;
    ComponentPool<CharacterActionState> characterActionStatePool;
    ComponentPool<CharacterAirborneState> characterAirborneStatePool;
    ComponentPool<CharacterStatsComponent> characterStatsPool;

    ComponentPool<BallGamePlayState> ballGameplayStatePool;
    ComponentPool<MatchState> matchStatePool;
    ComponentPool<RallyState> rallyStatePool;

public:
    ComponentPool<PositionComponent>& GetCharacterPositionPool() { return characterPositionPool; }
    ComponentPool<PositionComponent>& GetBallPositionPool() { return ballPositionPool; }
    ComponentPool<SizeComponent>& GetCharacterSizePool() { return characterSizePool; }
    ComponentPool<JumpUpFrameComponent>& GetJumpUpFramePool() { return jumpUpFramePool; }
    ComponentPool<BallTrajectoryComponent>& GetBallTrajectoryPool() { return ballTrajectoryPool; }
    ComponentPool<CharacterActionState>& GetCharacterActionStatePool() { return characterActionStatePool; }
    ComponentPool<CharacterAirborneState>& GetCharacterAirborneStatePool() { return characterAirborneStatePool; }
    ComponentPool<CharacterStatsComponent>& GetCharacterStatsPool() { return characterStatsPool; }
    const ComponentPool<CharacterStatsComponent>& GetCharacterStatsPool() const { return characterStatsPool; }

    ComponentPool<BallGamePlayState>& GetBallGameplayStatePool() { return ballGameplayStatePool; }
    ComponentPool<MatchState>& GetMatchGamePlayStatePool() { return matchStatePool; }
    ComponentPool<RallyState>& GetRallyStatePool() { return rallyStatePool; }

    float GetCharacterAttackStat(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0.0f;
        const auto* comp = characterStatsPool.get(static_cast<Entity>(entityIndex));
        return (comp != nullptr) ? comp->atk : 0.0f;
    }
    float GetCharacterDefenseStat(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0.0f;
        const auto* comp = characterStatsPool.get(static_cast<Entity>(entityIndex));
        return (comp != nullptr) ? comp->def : 0.0f;
    }
    float GetCharacterSpeedStat(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0.0f;
        const auto* comp = characterStatsPool.get(static_cast<Entity>(entityIndex));
        return (comp != nullptr) ? comp->spd : 0.0f;
    }
    float GetCharacterJumpingStat(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0.0f;
        const auto* comp = characterStatsPool.get(static_cast<Entity>(entityIndex));
        return (comp != nullptr) ? comp->jump : 0.0f;
    }
    bool GetCharacterStats(uint32_t entityId, float* outAttack, float* outDefense, float* outSpeed, float* outJump) const
    {
        if (entityId >= static_cast<uint32_t>(ChunkConfig::CHARACTER_PER_MATCH))
            return false;
        const auto* comp = characterStatsPool.get(static_cast<Entity>(entityId));
        const CharacterStatsComponent fallback{};
        const CharacterStatsComponent& s = (comp != nullptr) ? *comp : fallback;
        if (outAttack)  *outAttack  = s.atk;
        if (outDefense) *outDefense = s.def;
        if (outSpeed)   *outSpeed   = s.spd;
        if (outJump)    *outJump    = s.jump;
        return true;
    }
    bool SetCharacterStats(uint32_t entityId, float attack, float defense, float speed, float jump)
    {
        if (entityId >= static_cast<uint32_t>(ChunkConfig::CHARACTER_PER_MATCH))
            return false;
        const int idx      = static_cast<int>(entityId);
        const float oldMax = GetCharacterMaxStamina(idx);
        const float ratio  = (oldMax > 1e-5f) ? std::clamp(_characterStamina[idx] / oldMax, 0.0f, 1.0f) : 1.0f;
        if (auto* comp = characterStatsPool.get(static_cast<Entity>(entityId)))
        {
            comp->atk  = attack;
            comp->def  = defense;
            comp->spd  = speed;
            comp->jump = jump;
        }
        else
        {
            characterStatsPool.add(static_cast<Entity>(entityId),
                                   CharacterStatsComponent{attack, defense, speed, jump});
        }
        const float newMax    = GetCharacterMaxStamina(idx);
        const auto* ballState = ballGameplayStatePool.get(ChunkConfig::DEFAULT_MATCH);
        if (ballState == nullptr || ballState->stateFrame == BallStateFrame::Reset || ratio >= 0.9999f)
        {
            _characterStamina[idx] = newMax;
        }
        else
        {
            _characterStamina[idx] = std::clamp(ratio * newMax, 0.0f, newMax);
        }
        return true;
    }
    void ResetCharacterStats()
    {
        for (int i = 0; i < ChunkConfig::CHARACTER_PER_MATCH; ++i)
        {
            SetCharacterStats(static_cast<uint32_t>(i), 0.0f, 0.0f, 0.0f, 0.0f);
        }
        RefillAllCharacterStamina();
    }
    void ClearCharacterStats()
    {
        characterStatsPool.clear();
        RefillAllCharacterStamina();
    }

    SizeComponent sizeTemp;
    int _slowMoFramesRemaining = 0;
    int _pendingSlowMoDelayFrames = -1;
    int _pendingSlowMoDurationFrames = 0;
    float _lastSpikeContactHeight = 0.0f;

    int GetSlowMoFramesRemaining() const { return _slowMoFramesRemaining; }
    int GetPendingSlowMoDelayFrames() const { return _pendingSlowMoDelayFrames; }
    void TriggerSlowMotion(int frames)
    {
        _slowMoFramesRemaining = frames;
        _pendingSlowMoDelayFrames = -1;
        _pendingSlowMoDurationFrames = 0;
    }
    void ScheduleDelayedSlowMotion(int delayFrames, int durationFrames)
    {
        if (delayFrames <= 0)
        {
            TriggerSlowMotion(durationFrames);
        }
        else
        {
            _pendingSlowMoDelayFrames = delayFrames;
            _pendingSlowMoDurationFrames = durationFrames;
        }
    }
    void TickPendingSlowMotion()
    {
        if (_pendingSlowMoDelayFrames > 0)
        {
            --_pendingSlowMoDelayFrames;
            if (_pendingSlowMoDelayFrames == 0)
            {
                const int duration = _pendingSlowMoDurationFrames;
                _pendingSlowMoDelayFrames = -1;
                _pendingSlowMoDurationFrames = 0;
                _slowMoFramesRemaining = duration;
            }
        }
    }
    int DecrementSlowMoFrames()
    {
        if (_slowMoFramesRemaining > 0)
            --_slowMoFramesRemaining;
        return _slowMoFramesRemaining;
    }

    float GetLastSpikeContactHeight() const { return _lastSpikeContactHeight; }
    void SetLastSpikeContactHeight(float h) { _lastSpikeContactHeight = h; }

    SimMath::Vec2 _lastBallContactPos{0.0f, 0.0f};
    SimMath::Vec2 GetLastBallContactPos() const { return _lastBallContactPos; }
    void SetLastBallContactPos(const SimMath::Vec2& pos) { _lastBallContactPos = pos; }

    bool _preparingAttackServe = false;
    bool IsPreparingAttackServe() const { return _preparingAttackServe; }
    void SetPreparingAttackServe(bool preparing) { _preparingAttackServe = preparing; }

    ActionState _lastBallAction = ActionState::None;
    bool _shouldZoomInCamera    = true;
    ActionState GetLastBallAction() const { return _lastBallAction; }
    bool ShouldZoomInCameraForBall() const { return _shouldZoomInCamera; }
    void SetLastBallAction(ActionState act, int stateFrame)
    {
        _lastBallAction     = (stateFrame == 0) ? ActionState::None : act;
        _shouldZoomInCamera = SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(_lastBallAction), stateFrame);
    }

    // Per-character Slide runtime state (not part of serialized ECS pools -> preserves SimSnapshotCoverageTest)
    int _slideDirection[ChunkConfig::CHARACTER_PER_MATCH]     = {0, 0, 0, 0, 0, 0};
    bool _slideBallConsumed[ChunkConfig::CHARACTER_PER_MATCH] = {false, false, false, false, false, false};

    void StartSlide(int entityIndex, int direction)
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return;
        _slideDirection[entityIndex]    = (direction >= 0) ? 1 : -1;
        _slideBallConsumed[entityIndex] = false;
    }

    int GetSlideDirection(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0;
        return _slideDirection[entityIndex];
    }

    bool IsSlideBallConsumed(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return true;
        return _slideBallConsumed[entityIndex];
    }

    void MarkSlideBallConsumed(int entityIndex)
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return;
        _slideBallConsumed[entityIndex] = true;
    }

    void ClearSlideState(int entityIndex)
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return;
        _slideDirection[entityIndex]    = 0;
        _slideBallConsumed[entityIndex] = false;
    }

    void ClearAllSlideStates()
    {
        for (int i = 0; i < ChunkConfig::CHARACTER_PER_MATCH; ++i)
        {
            _slideDirection[i]    = 0;
            _slideBallConsumed[i] = false;
        }
    }

    // Per-character Stamina runtime state (plain array outside SimSchema pools -> preserves SimSnapshotCoverageTest)
    float _characterStamina[ChunkConfig::CHARACTER_PER_MATCH] = {
        SystemConfig::BASE_DEFENSE_STAT, SystemConfig::BASE_DEFENSE_STAT, SystemConfig::BASE_DEFENSE_STAT,
        SystemConfig::BASE_DEFENSE_STAT, SystemConfig::BASE_DEFENSE_STAT, SystemConfig::BASE_DEFENSE_STAT};

    float GetCharacterMaxStamina(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return SystemConfig::BASE_DEFENSE_STAT;
        const float def = GetCharacterDefenseStat(entityIndex);
        return (def > 1.0f) ? std::max(def, SystemConfig::MIN_EFFECTIVE_MAX_STAMINA)
                            : SystemConfig::BASE_DEFENSE_STAT;
    }

    float GetCharacterStamina(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0.0f;
        return _characterStamina[entityIndex];
    }

    int32_t GetCharacterStaminaPercent(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 0;
        const float maxS = GetCharacterMaxStamina(entityIndex);
        if (maxS <= 1e-5f)
            return 0;
        const float cur = std::clamp(_characterStamina[entityIndex], 0.0f, maxS);
        if (cur <= 0.0f)
            return 0;
        const int32_t pct = static_cast<int32_t>(std::lround((cur / maxS) * 100.0f));
        return std::clamp(std::max(1, pct), 0, 100);
    }

    void RefillAllCharacterStamina()
    {
        for (int i = 0; i < ChunkConfig::CHARACTER_PER_MATCH; ++i)
        {
            _characterStamina[i] = GetCharacterMaxStamina(i);
        }
    }

    bool ConsumeCharacterStamina(int entityIndex, float damage)
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return false;
        const float sanitizedDamage = (damage > 0.0f) ? damage : 0.0f;
        const float cur             = _characterStamina[entityIndex];
        if (cur - sanitizedDamage <= 0.0f)
        {
            _characterStamina[entityIndex] = 0.0f;
            return true;
        }
        _characterStamina[entityIndex] = cur - sanitizedDamage;
        return false;
    }

    void Reset()
    {
        _slowMoFramesRemaining = 0;
        _pendingSlowMoDelayFrames = -1;
        _pendingSlowMoDurationFrames = 0;
        _lastSpikeContactHeight = 0.0f;
        _lastBallContactPos = SimMath::Vec2{0.0f, 0.0f};
        _preparingAttackServe = false;
        _lastBallAction = ActionState::None;
        _shouldZoomInCamera = true;
        ClearAllSlideStates();
        RefillAllCharacterStamina();
        characterPositionPool.clear();
        characterSizePool.clear();
        ballPositionPool.clear();
        jumpUpFramePool.clear();
        ballTrajectoryPool.clear();
        characterActionStatePool.clear();
        characterAirborneStatePool.clear();
        ballGameplayStatePool.clear();
        matchStatePool.clear();
        rallyStatePool.clear();
    }

    void InitComponent();
    void InitState();
};
