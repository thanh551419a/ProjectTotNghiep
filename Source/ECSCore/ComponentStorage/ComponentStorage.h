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
#include "../Components/WorldImpactComponent.h"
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
    ComponentPool<WorldImpactComponent> worldImpactPool;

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
    ComponentPool<WorldImpactComponent>& GetWorldImpactPool() { return worldImpactPool; }
    const ComponentPool<WorldImpactComponent>& GetWorldImpactPool() const { return worldImpactPool; }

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

    // Receive Speed Buff flag (driven purely by lastTouch + parabolic differential speed at landingX; consumed only when finalIntent == Bump)
    bool _receiveSpeedBuffActive      = false;
    float _receiveSpeedBuffMultiplier = 1.0f;

    void ClearReceiveSpeedBuff()
    {
        _receiveSpeedBuffActive     = false;
        _receiveSpeedBuffMultiplier = 1.0f;
    }

    bool IsReceiveSpeedBuffActive() const { return _receiveSpeedBuffActive; }
    float GetReceiveSpeedBuffMultiplier() const { return _receiveSpeedBuffActive ? _receiveSpeedBuffMultiplier : 1.0f; }

    bool IsReceiveSpeedBuffActiveForEntity(Entity entityId) const
    {
        return _receiveSpeedBuffActive && (entityId < static_cast<Entity>(ChunkConfig::CHARACTER_PER_MATCH / 2));
    }

    void RefreshReceiveSpeedBuff()
    {
        const auto* ballState  = ballGameplayStatePool.get(ChunkConfig::DEFAULT_MATCH);
        const auto* rallyState = rallyStatePool.get(ChunkConfig::DEFAULT_MATCH);
        const auto* traj       = ballTrajectoryPool.get(GameConfig::BALL);
        if (ballState == nullptr || rallyState == nullptr || traj == nullptr ||
            ballState->stateFrame != BallStateFrame::Alive ||
            rallyState->touchCount == 0)
        {
            ClearReceiveSpeedBuff();
            return;
        }

        const bool lastTouchByOpponent =
            (rallyState->lastTouch >= GameConfig::OPPONENT_1 && rallyState->lastTouch <= GameConfig::OPPONENT_3);
        if (!lastTouchByOpponent)
        {
            ClearReceiveSpeedBuff();
            return;
        }

        const float absDx = std::fabs(traj->speed);
        if (absDx <= 1e-4f)
        {
            ClearReceiveSpeedBuff();
            return;
        }

        // Vi phân độ dài cung ds trên phương trình Parabol y(x) = a*(x + b)^2 + c tại x = landingX:
        // dy/dx = 2*a*(x + b) / S_traj  =>  ds = |dx| * sqrt(1 + (dy/dx)^2)  =>  V_kmh = 2.70 * ds
        float dsPxPerTick = absDx;
        if (traj->type == TrajectoryType::Parabolic && std::fabs(traj->a) > 1e-7f)
        {
            const float trajScale = std::max(0.01f, SystemConfig::GetBallTrajectoryMultiplier());
            const float xEval     = ballState->landingX;
            const float slopeDyDx = (2.0f * traj->a * (xEval + traj->b)) / trajScale;
            dsPxPerTick           = absDx * std::sqrt(1.0f + slopeDyDx * slopeDyDx);
        }
        else if (traj->type == TrajectoryType::Linear)
        {
            dsPxPerTick = absDx * std::sqrt(1.0f + traj->a * traj->a);
        }

        constexpr float kSimPxPerTickToKmh = (60.0f / SystemConfig::PIXELS_PER_METER) * 3.6f; // 2.70f
        const float diffSpeedKmh           = dsPxPerTick * kSimPxPerTickToKmh;
        if (diffSpeedKmh <= SystemConfig::BUMP_RECEIVE_BUFF_MIN_KMH)
        {
            ClearReceiveSpeedBuff();
            return;
        }

        const float spanKmh = std::max(1.0f, SystemConfig::BUMP_RECEIVE_BUFF_MAX_KMH - SystemConfig::BUMP_RECEIVE_BUFF_MIN_KMH);
        const float t       = std::clamp((diffSpeedKmh - SystemConfig::BUMP_RECEIVE_BUFF_MIN_KMH) / spanKmh, 0.0f, 1.0f);
        _receiveSpeedBuffActive     = true;
        _receiveSpeedBuffMultiplier = 1.0f + (SystemConfig::BUMP_RECEIVE_SPEED_MULTIPLIER - 1.0f) * t;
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

    void ClearAllWorldImpacts()
    {
        auto& comps = worldImpactPool.components();
        for (size_t i = 0; i < comps.size(); ++i)
        {
            comps[i] = WorldImpactComponent{};
        }
    }

    void ClearWorldImpactForEntity(Entity entityId)
    {
        if (auto* wi = worldImpactPool.get(entityId))
        {
            *wi = WorldImpactComponent{};
        }
    }

    // Tutorial runtime mode flags (plain runtime state outside SimSchema pools -> preserves SimSnapshotCoverageTest)
    bool _tutorialModeEnabled             = false;
    bool _tutorialDisableBot              = false;
    bool _tutorialFreezeScoreAndAutoReset = false;

    void SetTutorialMode(bool enabled, bool disableBot, bool freezeScoreAndAutoReset)
    {
        _tutorialModeEnabled             = enabled;
        _tutorialDisableBot              = enabled && disableBot;
        _tutorialFreezeScoreAndAutoReset = enabled && freezeScoreAndAutoReset;
    }
    bool IsTutorialModeEnabled() const { return _tutorialModeEnabled; }
    bool IsTutorialBotDisabled() const { return _tutorialModeEnabled && _tutorialDisableBot; }
    bool IsTutorialScoreAndAutoResetFrozen() const { return _tutorialModeEnabled && _tutorialFreezeScoreAndAutoReset; }
    void ClearTutorialMode()
    {
        _tutorialModeEnabled             = false;
        _tutorialDisableBot              = false;
        _tutorialFreezeScoreAndAutoReset = false;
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

    float GetCharacterStaminaRatio01(int entityIndex) const
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return 1.0f;
        const float maxS = GetCharacterMaxStamina(entityIndex);
        if (maxS <= 1e-5f)
            return 1.0f;
        return std::clamp(_characterStamina[entityIndex] / maxS, 0.0f, 1.0f);
    }

    float GetCharacterSpeedFatigueMultiplier(int entityIndex) const
    {
        const float ratio = GetCharacterStaminaRatio01(entityIndex);
        return SystemConfig::STAMINA_MIN_SPEED_MULTIPLIER +
               (1.0f - SystemConfig::STAMINA_MIN_SPEED_MULTIPLIER) * ratio;
    }

    float GetEffectiveCharacterSpeedStat(int entityIndex) const
    {
        const float rawSpd = GetCharacterSpeedStat(entityIndex);
        if (rawSpd <= 0.0f)
            return 0.0f;
        return rawSpd * GetCharacterSpeedFatigueMultiplier(entityIndex);
    }

    float GetEffectiveCharacterJumpingStat(int entityIndex) const
    {
        const float rawJump = GetCharacterJumpingStat(entityIndex);
        if (rawJump <= 0.0f)
            return 0.0f;
        const float ratio = GetCharacterStaminaRatio01(entityIndex);
        const float mul   = SystemConfig::STAMINA_MIN_JUMP_MULTIPLIER +
                          (1.0f - SystemConfig::STAMINA_MIN_JUMP_MULTIPLIER) * ratio;
        return std::max(SystemConfig::MIN_JUMP_STAT, rawJump * mul);
    }

    bool SetCharacterStaminaPercent(int entityIndex, float staminaPercent)
    {
        if (entityIndex < 0 || entityIndex >= ChunkConfig::CHARACTER_PER_MATCH)
            return false;
        const float maxS        = GetCharacterMaxStamina(entityIndex);
        const float clampedPct  = std::clamp(staminaPercent, 0.0f, 100.0f);
        _characterStamina[entityIndex] = (clampedPct / 100.0f) * maxS;
        return true;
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
        ClearReceiveSpeedBuff();
        ClearAllSlideStates();
        RefillAllCharacterStamina();
        characterPositionPool.clear();
        characterSizePool.clear();
        ballPositionPool.clear();
        jumpUpFramePool.clear();
        ballTrajectoryPool.clear();
        characterActionStatePool.clear();
        characterAirborneStatePool.clear();
        worldImpactPool.clear();
        ballGameplayStatePool.clear();
        matchStatePool.clear();
        rallyStatePool.clear();
    }

    void InitComponent();
    void InitState();
};
