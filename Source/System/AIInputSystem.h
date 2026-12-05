#pragma once

#include "../ECSCore/IntentStorage/IntentStorage.h"
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#include "../Config/Match/MatchEntityConfig.h"
#include "../Config/Match/MatchRuleConfig.h"
#include "../Config/Match/BigRect.h"
#include "../Config/Match/MatchObjectConfig.h"
#include "Trajectory/TrajectoryMath.h"
#include "../System/TrajectoryTestConfig.h"
#include "../SimMath/Vec2.h"
class AIInputSystem
{
public:
    AIInputSystem(IntentStorage* intentStorage, ComponentStorage* componentStorage);

    void update();
    void Reset()
    {
        _prevRightScore         = 0;
        _botPostScorePauseTicks = 0;
    }

private:
    // ============================================================
    // XU HƯỚNG CỦA BÓNG (dùng cho phase PHÒNG THỦ)
    // ============================================================
    enum class BallTrend
    {
        TowardPlayerOrBlocked,  // case 1: landingX bên sân Player, HOẶC bị lưới chặn -> chưa phải bóng của AI
        TowardBotCourt,         // case 2: landingX trong sân AI, quỹ đạo qua lưới sạch -> phải phòng thủ
        GoingOutOfBounds        // case 3: landingX bên sân AI nhưng ra ngoài biên -> kệ, khỏi đuổi theo
    };

    // Cấu hình 1 phương án tấn công (Spike / SpikeLight / SpikeMedium / SpikeStrong), khớp 1-1 với
    // GetSpikeShotConfig & BuildSpikeTrajectory trong UpdateTrajectoryFromIntent.cpp.
    struct AttackOption
    {
        FinalIntent intent;
        ActionState action;
    };

private:
    IntentStorage* _intentStorage       = nullptr;
    ComponentStorage* _componentStorage = nullptr;
    int _prevRightScore                 = 0;
    int _botPostScorePauseTicks         = 0;

    // ---------------- PHÒNG THỦ ----------------

    // Bóng có bay qua khỏi lưới một cách "sạch" (cao hơn mép trên của lưới tại
    // vị trí lưới) hay không, dựa trên đúng quỹ đạo parabol hiện tại của bóng.
    bool CrossesNetCleanly(BallTrajectoryComponent* ballTrajectory, PositionComponent* ballPos) const;

    // Phân loại xu hướng bay của bóng thành 1 trong 3 nhóm ở trên.
    BallTrend ClassifyBallTrend(BallGamePlayState* ballGameplayState,
                                BallTrajectoryComponent* ballTrajectory,
                                PositionComponent* ballPos) const;

    // ---------------- TẤN CÔNG ----------------

    // AI (OPPONENT_1) chỉ được chạm bóng đúng 1 lần cho mỗi lượt bóng sang sân nó
    // (khác với Player được phép tối đa MatchRuleConfig::MAX_TOUCH_PER_TEAM chạm liên tiếp).
    bool HasUsedItsTouch(const RallyState* rallyState) const;

    // Dự đoán landingX nếu AI thực hiện phương án tấn công Spike* hoặc đỡ bóng qua lưới Bump,
    // dùng công thức y hệt UpdateTrajectoryFromIntent nhưng KHÔNG làm thay đổi state thật (chỉ mô phỏng).
    float PredictAttackLandingXAt(const AttackOption& option,
                                  const SimMath::Vec2& aiPosition,
                                  const SimMath::Vec2& ballPosition) const;
    float PredictAttackLandingX(const AttackOption& option, PositionComponent* ballPos) const;
    float PredictBumpLandingX(PositionComponent* ballPos, bool& outInBumpReach) const;
    bool HasAnyValidSpikeAt(const SimMath::Vec2& aiPosition, const SimMath::Vec2& ballPosition) const;

    // Trên không (>= 80% độ cao nhảy): chọn ngẫu nhiên 1 trong 4 kiểu đập {Spike, SpikeLight, SpikeMedium, SpikeStrong}
    // có quỹ đạo qua lưới sạch và rơi trong sân đối phương (dự phòng Bump nếu bóng đã tụt thấp xuống ngang ngực).
    FinalIntent PickAirborneSpikeIntent(PositionComponent* ballPos,
                                        const SimMath::Vec2& aiPosition,
                                        const SimMath::Size& aiSize) const;

    // Dưới đất (fallback khi bóng đi thấp/nhanh không kịp nhảy đón): đỡ trả bóng bằng Bump clear (hoặc Spike* hợp lệ).
    FinalIntent PickAttackIntent(PositionComponent* ballPos) const;
};
