#include "AIInputSystem.h"
#include "../Input/InputMapping.h"
#include <cstdlib>
#include <vector>

namespace
{
// Ngưỡng chiều cao bóng để AI đứng dưới đất xét ra đòn đánh trả (bao phủ trọn vùng vai Spike 48% & vùng tay Bump 42%, tuyệt đối KHÔNG nhảy).
constexpr float AI_ATTACK_HEIGHT_THRESHOLD = 420.0f;

// Vị trí "thủ thế" giữa sân AI - nơi AI lùi về khi bóng chưa thực sự
// hướng sang sân mình (case 1 & case 3 của phase Phòng Thủ).
constexpr float AI_READY_X = (BigRect::NET_X + BigRect::RIGHT_9M_LINE_X) * 0.5f;

// Hướng đánh của OPPONENT_1: luôn đánh từ phải sang trái, y hệt
// "direction = (index < 3) ? 1 : -1" trong UpdateTrajectoryFromIntent.cpp.
constexpr int AI_ATTACK_DIRECTION = -1;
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

float AIInputSystem::PredictAttackLandingX(const AttackOption& option, PositionComponent* ballPos) const
{
    if (_componentStorage == nullptr || ballPos == nullptr)
        return -1.0f;

    ObjectData pairData[8]{};
    if (const auto* aiPos = _componentStorage->GetCharacterPositionPool().get(GameConfig::OPPONENT_1))
        pairData[GameConfig::OPPONENT_1].pos = aiPos->position;
    if (const auto* aiSize = _componentStorage->GetCharacterSizePool().get(GameConfig::OPPONENT_1))
        pairData[GameConfig::OPPONENT_1].size = aiSize->size;
    pairData[GameConfig::BALL].pos  = ballPos->position;
    pairData[GameConfig::BALL].size = MatchObjectConfig::BallSize;

    const DetectionResult det = DetectPlayerBall(
        pairData, GameConfig::OPPONENT_1, GameConfig::BALL, SimMath::Size(0.0f, SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));
    const TrajectoryData rawMatrix = TrajectoryConfig::GetRawFromMatrix(det.distancePercent, det.angle);
    if (rawMatrix.a == 0.0f && rawMatrix.v0 == 0.0f)
        return -1.0f;

    const float aiAtk              = _componentStorage->GetCharacterAttackStat(GameConfig::OPPONENT_1);
    const SpikeShotConfig shotCfg  = TrajectoryConfig::GetSpikeShotConfig(option.action, aiAtk);
    BallTrajectoryComponent simulated =
        BuildSpikeTrajectory(rawMatrix, shotCfg, aiAtk, ballPos->position, AI_ATTACK_DIRECTION);

    // Kiểm tra bóng có bay cao hơn mép lưới tại NET_X hay không (khi AI đứng thấp dưới đất thì Spike* sẽ rúc lưới)
    const float xNet    = BigRect::NET_X;
    const float yAtNet  = simulated.a * (xNet + simulated.b) * (xNet + simulated.b) + simulated.c;
    const float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
    if (ballPos->position.x > xNet && (simulated.a >= 0.0f || yAtNet <= netTopY))
        return -1.0f;

    const SimMath::Vec2 landing = CalculateLandingPoint(ballPos->position, &simulated, SystemConfig::MIN_Y);
    return landing.x;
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

FinalIntent AIInputSystem::PickAttackIntent(PositionComponent* ballPos) const
{
    const AttackOption options[3] = {
        {FinalIntent::SpikeLight,  ActionState::SpikeLight},
        {FinalIntent::SpikeMedium, ActionState::SpikeMedium},
        {FinalIntent::SpikeStrong, ActionState::SpikeStrong},
    };

    // Xét các phương án đứng đất (KHÔNG nhảy): SpikeLight/Medium/Strong (fan vai [-25°..+135°], <= 48%)
    // kết hợp Bump trả bóng cao qua lưới (BOT_CLEAR_BUMP_BASE, tầm tay 42% * def/100).
    std::vector<FinalIntent> validOptions;
    validOptions.reserve(4);

    for (const auto& option : options)
    {
        const float landingX            = PredictAttackLandingX(option, ballPos);
        const bool landsInsideLeftCourt = landingX >= BigRect::LEFT_9M_LINE_X && landingX < BigRect::NET_X;

        if (landsInsideLeftCourt)
        {
            validOptions.push_back(option.intent);
        }
    }

    bool inBumpReach         = false;
    const float bumpLandingX = PredictBumpLandingX(ballPos, inBumpReach);
    if (bumpLandingX >= BigRect::LEFT_9M_LINE_X && bumpLandingX < BigRect::NET_X)
    {
        validOptions.push_back(FinalIntent::Bump);
    }

    if (validOptions.empty())
    {
        // Tuyệt đối không phát Spike* mù khi bóng chưa vào fan vai hoặc chắc chắn rúc lưới (tránh dính cooldown 450ms);
        // nếu bóng đã lọt vào tầm tay Bump (42%) ở cuối sân thì vẫn đỡ dự phòng bằng Bump.
        return inBumpReach ? FinalIntent::Bump : FinalIntent::None;
    }

    return validOptions[std::rand() % validOptions.size()];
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
    // Hướng 1: Chỉ khi Bot (Team::RIGHT) vừa ghi điểm (rightScore tăng), đặt timer dừng 500ms (30 ticks tại 60Hz)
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

    auto& characterStatusPool = _componentStorage->GetCharacterActionStatePool();
    bool canGenerateIntent    = characterStatusPool.get(GameConfig::OPPONENT_1)->status == ActionState::None;
    //auto AI1Pos               = _componentStorage->GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
    if (!canGenerateIntent)  // hành động trước còn đang trong cooldown
    {
        return;
    }

    auto rallyState     = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
    auto ballTrajectory = _componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
    auto ballPos        = _componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    auto& characterPos  = _componentStorage->GetCharacterPositionPool();
    auto AI1Pos         = characterPos.get(GameConfig::OPPONENT_1);
    auto& intentPool    = _intentStorage->GetCharacterIntentPool();
    const auto& mapping   = InputMapping::GetInstance();
    const float baseSpeed = SystemConfig::BASE_SPEED_STAT;
    const float statSpeed = _componentStorage ? _componentStorage->GetCharacterSpeedStat(GameConfig::OPPONENT_1) : 0.0f;
    float aiSpeed         = mapping.GetAISpeed() * (baseSpeed > 0.0f ? (statSpeed / baseSpeed) : 0.0f);
    float attackThreshold = SystemConfig::ScaleAIAttackHeightThreshold(mapping.GetAIAttackHeightThreshold());

    // ====== LUẬT: AI CHỈ 1 CHẠM MỖI LƯỢT NHẬN BÓNG ======
    if (HasUsedItsTouch(rallyState))
    {
        CharacterIntent intent{};

        float dx = AI_READY_X - AI1Pos->position.x;

        if (fabs(dx) > aiSpeed)
        {
            intent.moveX = (dx > 0.0f) ? aiSpeed : -aiSpeed;
        }

        intentPool.add(GameConfig::OPPONENT_1, intent);
        return;
    }

    CharacterIntent intent{};
    intent.moveX       = 0.0f;
    intent.finalIntent = FinalIntent::None;

    if (ballGameplayState->stateFrame == Alive)
    {
        BallTrend trend = ClassifyBallTrend(ballGameplayState, ballTrajectory, ballPos);

        // ================= PHASE: PHÒNG THỦ =================
        // Case 2 (TowardBotCourt) -> chạy tới điểm rơi để đón bóng.
        // Case 1 & 3              -> lùi về vị trí thủ thế giữa sân.
        float targetX = (trend == BallTrend::TowardBotCourt) ? ballGameplayState->landingX : AI_READY_X;

        float dx = targetX - AI1Pos->position.x;

        if (fabs(dx) > aiSpeed)
        {
            intent.moveX = (dx > 0.0f) ? aiSpeed : -aiSpeed;
        }
        else
        {
            intent.moveX = 0.0f;

            // ================= PHASE: TẤN CÔNG =================
            // Chỉ tấn công khi: bóng thật sự đang bay tới (case 2), AI đã đứng
            // đúng điểm rơi, và bóng đã đủ thấp trong tầm với.
            if (trend == BallTrend::TowardBotCourt && ballPos->position.y < attackThreshold)
            {
                intent.finalIntent = PickAttackIntent(ballPos);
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
