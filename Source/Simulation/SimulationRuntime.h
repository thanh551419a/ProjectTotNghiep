#pragma once

#include "SpikeNativeApi.h"
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#include "../ECSCore/IntentStorage/IntentStorage.h"
#include "../Input/InputMapping.h"
#include "../System/FramePreparationSystem.h"
#include "../System/PlayerInputSystem.h"
#include "../System/AIInputSystem.h"
#include "../System/UpdateCharacterActionStateSystem.h"
#include "../System/JumpStartSystem.h"
#include "../System/WorldImpactIntentSystem.h"
#include "../System/UpdateTrajectory.h"
#include "../System/VelocityIntentSystem.h"
#include "../System/GameRuleEvaluationSystem.h"
#include "Diagnostics/SimDiagnostics.h"
#include "Diagnostics/SimSnapshotJson.h"

#include <functional>
#include <memory>
#include <string>

class SimulationRuntime
{
public:
    SimulationRuntime();
    ~SimulationRuntime();

    bool Initialize(const char* configJsonPath);
    void Reset();
    void SetInput(uint32_t entityId, uint32_t buttonMask, float moveAxisX);
    int32_t SubmitButtonInput(uint32_t entityId, int32_t buttonId, int32_t inputState);
    void Update(float dt);
    void GetSnapshot(SimSnapshot* outSnapshot) const;
    void Shutdown();

    static SimulationRuntime& GetInstance();

    // ---------------- complete data contract (read-only) ----------------
    bool IsInitialized() const { return _initialized; }
    uint64_t GetTick() const { return _frameNumber; }
    uint64_t GetStateVersion() const { return _stateVersion; }
    SimStateView MakeView() const;
    const std::string& GetSnapshotJson();      // cached per state version
    static const std::string& GetSchemaJson();  // static schema

    const ComponentStorage& GetComponentStorage() const { return _storage; }
    // Axmol MainScene: RectSystem cần con trỏ storage để VẼ (chỉ đọc, gọi sau Update).
    ComponentStorage* GetStorageForRender() { return &_storage; }
    const IntentStorage& GetIntentStorage() const { return _intentStorage; }

    bool GetCharacterStats(uint32_t entityId, float* outAttack, float* outDefense, float* outSpeed, float* outJump) const
    {
        return _storage.GetCharacterStats(entityId, outAttack, outDefense, outSpeed, outJump);
    }
    bool SetCharacterStats(uint32_t entityId, float attack, float defense, float speed, float jump)
    {
        if (!_storage.SetCharacterStats(entityId, attack, defense, speed, jump))
            return false;
        ++_stateVersion;
        return true;
    }
    void ResetCharacterStats()
    {
        _storage.ResetCharacterStats();
        ++_stateVersion;
    }

    void SetTutorialMode(bool enabled, bool disableBot, bool freezeScoreAndAutoReset);
    int32_t GetTutorialMode() const { return _storage.IsTutorialModeEnabled() ? 1 : 0; }
    bool SetTutorialBallStationary(float ballPosX, float ballPosY, int32_t touchTeam);
    bool LaunchTutorialBall(float startPosX,
                            float startPosY,
                            float targetPosX,
                            float targetPosY,
                            float apexC,
                            float speedAbsPxPerTick,
                            int32_t touchTeam,
                            int32_t lastActionCode);
    bool SetEntityPosition(uint32_t entityId, float posX, float posY);
    bool SetCharacterStaminaPercent(uint32_t entityId, float staminaPercent);

    SimDiagnostics& Diagnostics() { return _diag; }

    // ---------------- [Train] dùng cho MatchRunner (môi trường tự sinh dữ liệu) ----------------
    // Bot điều khiển luôn sân TRÁI (PLAYER) thay cho input người chơi -> bot-vs-bot.
    void SetLeftBotEnabled(bool enabled);
    bool IsLeftBotEnabled() const { return _aiLeftInputSystem != nullptr; }
    // Gọi mỗi tick SAU khi mọi hệ thống đã sinh intent/quỹ đạo và TRƯỚC bước Apply* -
    // đúng chỗ DatasetLogger được gọi ở bản Axmol cũ (giữ nguyên quy ước label_shift của repo AI).
    void SetPreApplyHook(std::function<void(uint64_t tick)> hook) { _preApplyHook = std::move(hook); }

    // Test-only: run the original, untraced call path (UpdateTrajectory wrapper +
    // ApplyIntentToComponent) to prove the traced path is behaviour-identical.
    void SetLegacyPipelineForTest(bool enabled) { _useLegacyPipeline = enabled; }

private:
    void BuildSnapshot(SimSnapshot* outSnapshot) const;
    void EmitInitialDiagnostics(const char* reason);

    bool _initialized = false;
    uint64_t _frameNumber = 0;
    uint64_t _stateVersion = 1;
    int64_t _intentsProducedByTick = -1;
    bool _lastUpdateFrozenByVictory = false;

    ComponentStorage _storage;
    IntentStorage _intentStorage;

    std::unique_ptr<FramePreparationSystem> _framePreparationSystem;
    std::unique_ptr<PlayerInputSystem> _playerInputSystem;
    std::unique_ptr<AIInputSystem> _aiInputSystem;
    std::unique_ptr<AIInputSystem> _aiLeftInputSystem;  // [Train] bot sân trái, null = người chơi
    std::function<void(uint64_t)> _preApplyHook;
    std::unique_ptr<UpdateCharacterActionStateSystem> _updateCharacterActionStateSystem;
    std::unique_ptr<JumpStartSystem> _jumpStartSystem;
    std::unique_ptr<WorldImpactIntentSystem> _worldImpactIntentSystem;
    // Same two sub-systems the UpdateTrajectory wrapper calls (FromIntent, then ByCollision),
    // owned directly so each step can be traced individually.
    std::unique_ptr<UpdateTrajectoryFromIntent> _updateTrajectoryFromIntent;
    std::unique_ptr<UpdateTrajectoryByCollision> _updateTrajectoryByCollision;
    std::unique_ptr<VelocityIntentSystem> _velocityIntentSystem;
    std::unique_ptr<GameRuleEvaluationSystem> _gameRuleEvaluationSystem;

    SimInputFrame _currentInput;
    uint32_t _prevButtonMask = 0;
    uint32_t _latchedPressedButtons = 0;
    uint32_t _latchedReleasedButtons = 0;

    SimDiagnostics _diag;
    bool _useLegacyPipeline = false;
    std::unique_ptr<UpdateTrajectory> _legacyUpdateTrajectory;
    std::string _snapshotJsonCache;
    uint64_t _snapshotJsonVersion = 0;
};
