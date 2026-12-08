#include "AIInputSystem.h"
#include "../Input/InputMapping.h"
#include <algorithm>
#include <cmath>
#include <cstdlib>

namespace
{
// Vị trí "thủ thế" giữa sân AI - nơi AI lùi về khi bóng chưa thực sự
// hướng sang sân mình (case 1 & case 3 của phase Phòng Thủ).
constexpr float AI_READY_X = (BigRect::NET_X + BigRect::RIGHT_9M_LINE_X) * 0.5f;

// Hướng đánh của OPPONENT_1: luôn đánh từ phải sang trái, y hệt
// "direction = (index < 3) ? 1 : -1" trong UpdateTrajectoryFromIntent.cpp.
constexpr int AI_ATTACK_DIRECTION = -1;

// Khoảng lùi ngang (+X) của OPPONENT_1 so với x_strike để bóng nằm ngay phía trước vai trái
// (facingSign = -1 -> dir.x < 0 -> localAngle ~ +17°..+66°, distPct ~ 16%..40% trong fan [-25°..+135°]).
constexpr float AI_STRIKE_STAND_OFFSET_X = 20.0f;
constexpr float AI_MIN_NET_MARGIN_X      = 36.0f;
constexpr float AI_JUMP_STAND_TOL_X      = 38.0f;
}  // namespace

AIInputSystem::AIInputSystem(IntentStorage* intentStorage, ComponentStorage* componentStorage)
{
    _intentStorage    = intentStorage;
    _componentStorage = componentStorage;
}

bool AIInputSystem::HasUsedItsTouch(const RallyState* rallyState) const
{
    return rallyState->lastTouch == GameConfig::OPPONENT_1 && rallyState->touchCount > 0;
}

bool AIInputSystem::CrossesNetCleanly(BallTrajectoryComponent* ballTrajectory, PositionComponent* ballPos) const
{
    // Nếu bóng đã đứng bên sân AI rồi thì coi như đã băng qua lưới thành công.
    if (ballPos->position.x >= BigRect::NET_X)
        return true;

    if (ballTrajectory->a == 0.0f)
        return false;  // chưa có quỹ đạo xác định -> chưa thể khẳng định gì

    // Quỹ đạo là 1 parabol CỐ ĐỊNH trong không gian (y = a*(x+b)^2 + c), nên
    // có thể tính thẳng độ cao của bóng tại vị trí lưới, không phụ thuộc
    // bóng đang bay tới hay đang lùi khỏi lưới.
    float x      = BigRect::NET_X;
    float yAtNet = ballTrajectory->a * (x + ballTrajectory->b) * (x + ballTrajectory->b) + ballTrajectory->c;

    float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;

    return yAtNet > netTopY;
}

AIInputSystem::BallTrend AIInputSystem::ClassifyBallTrend(BallGamePlayState* ballGameplayState,
                                                          BallTrajectoryComponent* ballTrajectory,
                                                          PositionComponent* ballPos) const
{
    bool landingOnBotSide  = ballGameplayState->landingX >= BigRect::NET_X;
    bool crossesNetCleanly = CrossesNetCleanly(ballTrajectory, ballPos);

    if (!landingOnBotSide || !crossesNetCleanly)
    {
        // Case 1: landingX bên sân Player, HOẶC quỹ đạo bị lưới chặn -> chưa phải bóng của AI
        return BallTrend::TowardPlayerOrBlocked;
    }

    if (ballGameplayState->landingX > BigRect::RIGHT_9M_LINE_X)
    {
        // Case 3: rơi bên sân AI nhưng ra ngoài vạch biên -> để bóng rơi, AI thắng điểm tự động
        return BallTrend::GoingOutOfBounds;
    }

    // Case 2: rơi TRONG sân AI, quỹ đạo qua lưới sạch -> bóng thật sự đang bay tới, phải phòng thủ
    return BallTrend::TowardBotCourt;
}

float AIInputSystem::PredictAttackLandingXAt(const AttackOption& option,
                                             const SimMath::Vec2& aiPosition,
                                             const SimMath::Vec2& ballPosition) const
{
    if (_componentStorage == nullptr)
        return -1.0f;

    ObjectData pairData[8]{};
    pairData[GameConfig::OPPONENT_1].pos = aiPosition;
    if (const auto* aiSize = _componentStorage->GetCharacterSizePool().get(GameConfig::OPPONENT_1))
        pairData[GameConfig::OPPONENT_1].size = aiSize->size;
    pairData[GameConfig::BALL].pos  = ballPosition;
    pairData[GameConfig::BALL].size = MatchObjectConfig::BallSize;

    const SimMath::Vec2 shoulderOrigin = {
        pairData[GameConfig::OPPONENT_1].pos.x + pairData[GameConfig::OPPONENT_1].size.x * 0.5f,
        pairData[GameConfig::OPPONENT_1].pos.y +
            pairData[GameConfig::OPPONENT_1].size.y * (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE)};
    const SimMath::Vec2 ballCenter = {
        ballPosition.x + MatchObjectConfig::BallSize.x * 0.5f,
        ballPosition.y + MatchObjectConfig::BallSize.y * 0.5f};
    if (IsReachBlockedByNet(shoulderOrigin, ballCenter, Team::RIGHT))
        return -1.0f;

    const DetectionResult det = DetectPlayerBall(
        pairData, GameConfig::OPPONENT_1, GameConfig::BALL, SimMath::Size(0.0f, SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));
    const TrajectoryData rawMatrix = TrajectoryConfig::GetRawFromMatrix(det.distancePercent, det.angle);
    if (rawMatrix.a == 0.0f && rawMatrix.v0 == 0.0f)
        return -1.0f;

    const float aiAtk         = _componentStorage->GetCharacterAttackStat(GameConfig::OPPONENT_1);
    SpikeShotConfig shotCfg   = TrajectoryConfig::GetSpikeShotConfig(option.action, aiAtk);
    const auto* rallyState    = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
    const bool isServeSpike   = (rallyState != nullptr && rallyState->touchCount == 0);
    if (isServeSpike)
    {
        shotCfg.apexRatio *= TrajectoryConfig::SERVE_SPIKE_APEX_FACTOR;
        shotCfg.slopeRatio *= TrajectoryConfig::SERVE_SPIKE_SLOPE_FACTOR;
    }

    BallTrajectoryComponent simulated =
        BuildSpikeTrajectory(rawMatrix, shotCfg, aiAtk, ballPosition, AI_ATTACK_DIRECTION);

    // Kiểm tra bóng có bay cao hơn mép lưới tại NET_X hay không
    const float xNet    = BigRect::NET_X;
    const float yAtNet  = simulated.a * (xNet + simulated.b) * (xNet + simulated.b) + simulated.c;
    const float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
    if (ballPosition.x > xNet && (simulated.a >= 0.0f || yAtNet <= netTopY))
        return -1.0f;

    const SimMath::Vec2 landing = CalculateLandingPoint(ballPosition, &simulated, SystemConfig::MIN_Y);
    return landing.x;
}

float AIInputSystem::PredictAttackLandingX(const AttackOption& option, PositionComponent* ballPos) const
{
    if (_componentStorage == nullptr || ballPos == nullptr)
        return -1.0f;

    const auto* aiPos = _componentStorage->GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
    if (aiPos == nullptr)
        return -1.0f;

    return PredictAttackLandingXAt(option, aiPos->position, ballPos->position);
}

bool AIInputSystem::HasAnyValidSpikeAt(const SimMath::Vec2& aiPosition, const SimMath::Vec2& ballPosition) const
{
    const AttackOption options[4] = {
        {FinalIntent::Spike,       ActionState::Spike},
        {FinalIntent::SpikeLight,  ActionState::SpikeLight},
        {FinalIntent::SpikeMedium, ActionState::SpikeMedium},
        {FinalIntent::SpikeStrong, ActionState::SpikeStrong},
    };

    for (const auto& option : options)
    {
        const float landingX = PredictAttackLandingXAt(option, aiPosition, ballPosition);
        if (landingX >= BigRect::LEFT_9M_LINE_X && landingX < BigRect::NET_X)
            return true;
    }
    return false;
}

float AIInputSystem::PredictBumpLandingX(PositionComponent* ballPos, bool& outInBumpReach) const
{
    outInBumpReach = false;
    if (_componentStorage == nullptr || ballPos == nullptr)
        return -1.0f;

    ObjectData pairData[8]{};
    if (const auto* aiPos = _componentStorage->GetCharacterPositionPool().get(GameConfig::OPPONENT_1))
        pairData[GameConfig::OPPONENT_1].pos = aiPos->position;
    if (const auto* aiSize = _componentStorage->GetCharacterSizePool().get(GameConfig::OPPONENT_1))
        pairData[GameConfig::OPPONENT_1].size = aiSize->size;
    pairData[GameConfig::BALL].pos  = ballPos->position;
    pairData[GameConfig::BALL].size = MatchObjectConfig::BallSize;

    const SimMath::Vec2 aiCenter = {
        pairData[GameConfig::OPPONENT_1].pos.x + pairData[GameConfig::OPPONENT_1].size.x * 0.5f,
        pairData[GameConfig::OPPONENT_1].pos.y + pairData[GameConfig::OPPONENT_1].size.y * 0.5f};
    const SimMath::Vec2 ballCenter = {
        ballPos->position.x + MatchObjectConfig::BallSize.x * 0.5f,
        ballPos->position.y + MatchObjectConfig::BallSize.y * 0.5f};
    if (IsReachBlockedByNet(aiCenter, ballCenter, Team::RIGHT))
        return -1.0f;

    const DetectionResult det = DetectPlayerBall(
        pairData, GameConfig::OPPONENT_1, GameConfig::BALL,
        SimMath::Size(SystemConfig::HEIGHT_PERCENT_CHANGE, SystemConfig::WIDTH_PERCENT_CHANGE));
    const float baseDefense = SystemConfig::BASE_DEFENSE_STAT;
    const float statDefense = _componentStorage->GetCharacterDefenseStat(GameConfig::OPPONENT_1);
    const float bumpRadius  =
        SystemConfig::DISTANCE_DETECTION_BUMP * (baseDefense > 0.0f ? (statDefense / baseDefense) : 0.0f);

    if (det.distancePercent > bumpRadius)
        return -1.0f;

    outInBumpReach = true;

    BallTrajectoryComponent simulated = BuildSupportTrajectory(
        TrajectoryConfig::GetBotClearBump(), TrajectoryBoost{1.0f, 1.0f}, TrajectoryConfig::DECREASE_C_FOR_BUMP,
        SystemConfig::BASE_ATTACK_STAT, ballPos->position, AI_ATTACK_DIRECTION);

    const float xNet    = BigRect::NET_X;
    const float yAtNet  = simulated.a * (xNet + simulated.b) * (xNet + simulated.b) + simulated.c;
    const float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
    if (ballPos->position.x > xNet && (simulated.a >= 0.0f || yAtNet <= netTopY))
        return -1.0f;

    const SimMath::Vec2 landing = CalculateLandingPoint(ballPos->position, &simulated, SystemConfig::MIN_Y);
    return landing.x;
}

FinalIntent AIInputSystem::PickAirborneSpikeIntent(PositionComponent* ballPos,
                                                   const SimMath::Vec2& aiPosition,
                                                   const SimMath::Size& aiSize) const
{
    const AttackOption options[4] = {
        {FinalIntent::Spike,       ActionState::Spike},
        {FinalIntent::SpikeLight,  ActionState::SpikeLight},
        {FinalIntent::SpikeMedium, ActionState::SpikeMedium},
        {FinalIntent::SpikeStrong, ActionState::SpikeStrong},
    };

    FinalIntent validSpikes[4]{};
    int validCount = 0;

    for (const auto& option : options)
    {
        const float landingX = PredictAttackLandingX(option, ballPos);
        if (landingX >= BigRect::LEFT_9M_LINE_X && landingX < BigRect::NET_X)
        {
            validSpikes[validCount++] = option.intent;
        }
    }

    if (validCount > 0)
    {
        return validSpikes[std::rand() % validCount];
    }

    // Dự phòng khẩn cấp trên không: nếu bóng đã rơi tụt xuống dưới vùng vai vào vùng ngực/tay đỡ thì cứu bằng Bump
    if (ballPos != nullptr && ballPos->position.y <= aiPosition.y + 0.60f * aiSize.y)
    {
        bool inBumpReach = false;
        (void)PredictBumpLandingX(ballPos, inBumpReach);
        if (inBumpReach)
        {
            return FinalIntent::Bump;
        }
    }

    return FinalIntent::None;
}

FinalIntent AIInputSystem::PickAttackIntent(PositionComponent* ballPos) const
{
    const AttackOption options[4] = {
        {FinalIntent::Spike,       ActionState::Spike},
        {FinalIntent::SpikeLight,  ActionState::SpikeLight},
        {FinalIntent::SpikeMedium, ActionState::SpikeMedium},
        {FinalIntent::SpikeStrong, ActionState::SpikeStrong},
    };

    FinalIntent validOptions[5]{};
    int validCount = 0;

    for (const auto& option : options)
    {
        const float landingX = PredictAttackLandingX(option, ballPos);
        if (landingX >= BigRect::LEFT_9M_LINE_X && landingX < BigRect::NET_X)
        {
            validOptions[validCount++] = option.intent;
        }
    }

    bool inBumpReach         = false;
    const float bumpLandingX = PredictBumpLandingX(ballPos, inBumpReach);
    if (bumpLandingX >= BigRect::LEFT_9M_LINE_X && bumpLandingX < BigRect::NET_X)
    {
        validOptions[validCount++] = FinalIntent::Bump;
    }

    if (validCount == 0)
    {
        // Tuyệt đối không phát Spike* mù khi bóng ngoài vùng fan hoặc rúc lưới (tránh dính cooldown 450ms);
        // nếu bóng đã lọt vào tầm tay Bump (42%) thì vẫn đỡ dự phòng bằng Bump.
        return inBumpReach ? FinalIntent::Bump : FinalIntent::None;
    }

    return validOptions[std::rand() % validCount];
}

void AIInputSystem::update()
{
    auto matchState        = _componentStorage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    auto ballGameplayState = _componentStorage->GetBallGameplayStatePool().get(DEFAULT_MATCH);

    // Hỗ trợ khi trận đấu Reset tỉ số về 0
    if (matchState->rightScore < _prevRightScore)
    {
        _prevRightScore         = matchState->rightScore;
        _botPostScorePauseTicks = 0;
    }
    // Chỉ khi Bot (Team::RIGHT) vừa ghi điểm (rightScore tăng), đặt timer dừng 500ms (30 ticks tại 60Hz)
    if (matchState->rightScore > _prevRightScore)
    {
        _prevRightScore         = matchState->rightScore;
        _botPostScorePauseTicks = (500 * SystemConfig::TICK_RATE) / 1000; // 500ms = 30 ticks
    }
    // Cổng an toàn: Nếu bóng đã vào trạng thái Alive (ví dụ Player phát bóng nhanh), hủy chờ ngay lập tức
    if (ballGameplayState->stateFrame == Alive)
    {
        _botPostScorePauseTicks = 0;
    }

    const auto* aiActionState = _componentStorage->GetCharacterActionStatePool().get(GameConfig::OPPONENT_1);
    if (aiActionState == nullptr || aiActionState->status != ActionState::None || aiActionState->remainTime > 0.0f)
    {
        return;
    }

    auto rallyState     = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
    auto ballTrajectory = _componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
    auto ballPos        = _componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    auto AI1Pos         = _componentStorage->GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
    auto AI1SizeComp    = _componentStorage->GetCharacterSizePool().get(GameConfig::OPPONENT_1);
    auto aiJumpFrame    = _componentStorage->GetJumpUpFramePool().get(GameConfig::OPPONENT_1);
    auto& intentPool    = _intentStorage->GetCharacterIntentPool();
    if (AI1Pos == nullptr || ballPos == nullptr || ballTrajectory == nullptr || rallyState == nullptr)
    {
        return;
    }

    const auto& mapping       = InputMapping::GetInstance();
    const float baseSpeed     = SystemConfig::BASE_SPEED_STAT;
    const float statSpeed     = _componentStorage->GetEffectiveCharacterSpeedStat(GameConfig::OPPONENT_1);
    const float aiSpeed       = mapping.GetAISpeed() * (baseSpeed > 0.0f ? (statSpeed / baseSpeed) : 0.0f);
    const float attackThreshold = SystemConfig::ScaleAIAttackHeightThreshold(mapping.GetAIAttackHeightThreshold());

    const SimMath::Size aiSize = (AI1SizeComp != nullptr)
                                     ? AI1SizeComp->size
                                     : SimMath::Size(40.0f, 1.5f * SystemConfig::PIXELS_PER_METER);
    const float aiJumpStat     = _componentStorage->GetEffectiveCharacterJumpingStat(GameConfig::OPPONENT_1);
    const float jumpUpSec      = SystemConfig::ComputeJumpUpDurationSeconds(aiJumpStat);
    const float jumpUpTicks    = jumpUpSec * static_cast<float>(SystemConfig::TICK_RATE);
    const float totalLift      = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(aiJumpStat, aiSize.y);

    const bool isGrounded = (AI1Pos->position.y <= SystemConfig::MIN_Y + 0.5f);
    const float maxRemainingJumpTimeForUnlock =
        (1.0f - SystemConfig::JUMP_FAST_TIME_RATIO) * jumpUpSec;
    const bool isAscendingBelow80Percent =
        !isGrounded && (aiJumpFrame != nullptr) && (aiJumpFrame->jumpUpTime > maxRemainingJumpTimeForUnlock + 1e-5f);
    const bool canStrikeAirborne = !isGrounded && !isAscendingBelow80Percent;

    // ====== LUẬT: AI CHỈ 1 CHẠM MỖI LƯỢT NHẬN BÓNG ======
    if (HasUsedItsTouch(rallyState))
    {
        CharacterIntent intent{};
        const float dx   = AI_READY_X - AI1Pos->position.x;
        const float step = isGrounded ? aiSpeed : (aiSpeed * 0.5f);
        if (std::fabs(dx) > step)
        {
            intent.moveX = (dx > 0.0f) ? aiSpeed : -aiSpeed;
        }
        if (intent.moveX != 0.0f)
        {
            intentPool.add(GameConfig::OPPONENT_1, intent);
        }
        return;
    }

    CharacterIntent intent{};
    intent.moveX       = 0.0f;
    intent.finalIntent = FinalIntent::None;

    if (ballGameplayState->stateFrame == Alive)
    {
        const BallTrend trend = ClassifyBallTrend(ballGameplayState, ballTrajectory, ballPos);

        // Tính độ cao đón đập trên không (khớp cả 1.0x Headless C++ lẫn 2.0x Unity MultiplierReality):
        const float netTopY              = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
        const float shoulderOffsetFactor = 0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE;
        const float ballRadius           = MatchObjectConfig::BallSize.x * 0.5f;
        const float aiStrikePosY         = SystemConfig::MIN_Y + 0.92f * totalLift;
        const float targetStrikeY        = std::max(
            netTopY + 16.0f,
            aiStrikePosY + shoulderOffsetFactor * aiSize.y + ballRadius);

        const float minStrikeX = BigRect::NET_X + AI_MIN_NET_MARGIN_X;
        const float maxStandX  = SystemConfig::MAX_X_RIGHT - aiSize.x;

        // Xét nghiệm nhánh rơi x_strike trên phần sân phải đối với bóng từ sân trái bay sang (speed > 0, a < 0)
        bool hasStrikeParabola = false;
        float xStrike          = 0.0f;
        float targetStandX     = 0.0f;
        if (trend == BallTrend::TowardBotCourt &&
            ballTrajectory->speed > 0.0f &&
            ballTrajectory->a < -1e-7f &&
            ballTrajectory->c > targetStrikeY + 6.0f)
        {
            const float disc = (targetStrikeY - ballTrajectory->c) / ballTrajectory->a;
            if (disc >= 0.0f)
            {
                xStrike = -ballTrajectory->b + std::sqrt(disc);
                if (xStrike >= minStrikeX && xStrike <= BigRect::RIGHT_9M_LINE_X)
                {
                    targetStandX      = std::clamp(xStrike + AI_STRIKE_STAND_OFFSET_X, minStrikeX, maxStandX);
                    hasStrikeParabola = true;
                }
            }
        }

        if (!isGrounded)
        {
            // ================= TRÊN KHÔNG: BÁM ĐIỂM ĐÓN & ĐẬP NGẪU NHIÊN =================
            const float airTargetX = (trend == BallTrend::TowardBotCourt)
                                         ? (hasStrikeParabola ? targetStandX : ballGameplayState->landingX)
                                         : AI_READY_X;
            const float dxAir = airTargetX - AI1Pos->position.x;
            if (std::fabs(dxAir) > std::max(2.0f, aiSpeed * 0.5f))
            {
                intent.moveX = (dxAir > 0.0f) ? aiSpeed : -aiSpeed;
            }

            if (trend == BallTrend::TowardBotCourt && canStrikeAirborne)
            {
                intent.finalIntent = PickAirborneSpikeIntent(ballPos, AI1Pos->position, aiSize);
            }
        }
        else
        {
            // ================= DƯỚI ĐẤT: DUMB JUMP-INTERCEPT HOẶC BUMP FALLBACK =================
            const float minJumpTicks = std::max(12.5f, SystemConfig::JUMP_FAST_TIME_RATIO * jumpUpTicks + 1.0f);
            const float maxJumpTicks = jumpUpTicks + static_cast<float>(SystemConfig::JUMP_APEX_HANG_FRAMES) - 2.0f;

            bool useJumpIntercept = false;
            float ticksUntilBall  = 0.0f;
            if (hasStrikeParabola && xStrike > ballPos->position.x && aiSpeed > 0.0f)
            {
                ticksUntilBall = (xStrike - ballPos->position.x) / ballTrajectory->speed;
                if (ticksUntilBall >= minJumpTicks)
                {
                    const float ticksBeforeJump = std::max(0.0f, ticksUntilBall - minJumpTicks);
                    const float distToStandX    = std::fabs(targetStandX - AI1Pos->position.x);
                    const bool reachableInTime  =
                        (ticksBeforeJump * aiSpeed + 7.5f * aiSpeed >= distToStandX - 30.0f);
                    if (reachableInTime &&
                        HasAnyValidSpikeAt(SimMath::Vec2(targetStandX, aiStrikePosY),
                                           SimMath::Vec2(xStrike, targetStrikeY)))
                    {
                        useJumpIntercept = true;
                    }
                }
            }

            if (useJumpIntercept)
            {
                const float dxStand      = targetStandX - AI1Pos->position.x;
                const float distToStandX = std::fabs(dxStand);
                if (distToStandX > aiSpeed)
                {
                    intent.moveX = (dxStand > 0.0f) ? aiSpeed : -aiSpeed;
                }

                const bool inReadyJumpWindow =
                    (ticksUntilBall >= minJumpTicks && ticksUntilBall <= maxJumpTicks &&
                     distToStandX <= AI_JUMP_STAND_TOL_X);
                const bool inSprintLastChanceJumpWindow =
                    (ticksUntilBall >= minJumpTicks && ticksUntilBall <= minJumpTicks + 2.0f &&
                     distToStandX <= 0.5f * aiSpeed * ticksUntilBall + 32.0f);

                if (inReadyJumpWindow || inSprintLastChanceJumpWindow)
                {
                    intent.finalIntent = FinalIntent::Jump;
                }
            }
            else
            {
                // Fallback cho bóng đi thấp / cực nhanh không kịp nhảy đón: chạy tới landingX và đỡ Bump trả bóng
                const float targetX = (trend == BallTrend::TowardBotCourt) ? ballGameplayState->landingX : AI_READY_X;
                const float dx      = targetX - AI1Pos->position.x;

                if (std::fabs(dx) > aiSpeed)
                {
                    intent.moveX = (dx > 0.0f) ? aiSpeed : -aiSpeed;
                    if (trend == BallTrend::TowardBotCourt && ballPos->position.y < attackThreshold)
                    {
                        bool inBumpReach = false;
                        const float bumpLandingX = PredictBumpLandingX(ballPos, inBumpReach);
                        if (inBumpReach && bumpLandingX >= BigRect::LEFT_9M_LINE_X && bumpLandingX < BigRect::NET_X)
                        {
                            intent.finalIntent = FinalIntent::Bump;
                        }
                    }
                }
                else
                {
                    intent.moveX = 0.0f;
                    if (trend == BallTrend::TowardBotCourt && ballPos->position.y < attackThreshold)
                    {
                        intent.finalIntent = PickAttackIntent(ballPos);
                    }
                }
            }
        }
    }
    else if (ballGameplayState->stateFrame == BallStateFrame::Reset && matchState->servingTeam == Team::RIGHT)
    {
        if (_botPostScorePauseTicks > 0)
        {
            // Bot chờ hết 500ms (30 ticks) sau khi ghi điểm rồi mới phát bóng
            _botPostScorePauseTicks--;
        }
        else
        {
            intent.finalIntent = FinalIntent::Serve;
        }
    }

    if (intent.moveX != 0.0f || intent.finalIntent != FinalIntent::None)
    {
        intentPool.add(GameConfig::OPPONENT_1, intent);
    }
}
