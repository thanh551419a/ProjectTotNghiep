#include "TrajectoryMath.h"
#include <algorithm>
#include <cmath>

const char* ActionStateToString(ActionState state)
{
    switch (state)
    {
    case ActionState::None:
        return "None";
    case ActionState::Serve:
        return "Serve";
    case ActionState::Bump:
        return "Bump";
    case ActionState::Set:
        return "Set";
    case ActionState::Spike:
        return "Spike";
    case ActionState::SpikeLight:
        return "SpikeLight";
    case ActionState::SpikeMedium:
        return "SpikeMedium";
    case ActionState::SpikeStrong:
        return "SpikeStrong";
    default:
        return "Unknown";
    }
}

Team GetEntityTeam1(Entity entity)
{
    if (entity >= GameConfig::PLAYER && entity <= GameConfig::TEAMMATE_2)
    {
        return Team::LEFT;
    }

    if (entity >= GameConfig::OPPONENT_1 && entity <= GameConfig::OPPONENT_3)
    {
        return Team::RIGHT;
    }

    return Team::NONE;
}

DetectionResult DetectPlayerBall(const ObjectData* data, int characterIndex, int ballIndex, SimMath::Size PercentChange)
{
    // CENTER
    SimMath::Size SizeDelta;
    SizeDelta.x              = (data[characterIndex].size.x * PercentChange.x) / 100;
    SizeDelta.y              = (data[characterIndex].size.y * PercentChange.y) / 100;
    SimMath::Vec2 CharacterCenter = {data[characterIndex].pos.x + data[characterIndex].size.x * 0.5f + SizeDelta.x / 2,
                                data[characterIndex].pos.y + data[characterIndex].size.y * 0.5f + SizeDelta.y / 2};

    SimMath::Vec2 ballCenter = {data[ballIndex].pos.x + data[ballIndex].size.x * 0.5f,
                           data[ballIndex].pos.y + data[ballIndex].size.y * 0.5f};

    // VECTOR PLAYER -> BALL
    SimMath::Vec2 dir = ballCenter - CharacterCenter;

    // DISTANCE (subtract ballRadius from center-to-center distance so action range checks reach to the ball's outer perimeter)
    const float ballRadius = data[ballIndex].size.x * 0.5f;
    float distance         = std::max(0.0f, dir.length() - ballRadius);

    float distancePercent = 0.0f;
    if (data[characterIndex].size.y > 0.0f)
    {
        distancePercent = distance / data[characterIndex].size.y * 100.0f;
    }

    // FACING-AWARE LOCAL ANGLE [-180, +180]:
    // dirSign = +1.0f cho đội LEFT nhìn sang phải (+X), -1.0f cho đội RIGHT nhìn sang trái (-X).
    // 0° = thẳng trước mặt, +90° = thẳng đỉnh đầu, -25° = hơi thấp trước ngực/vai, +135° = chếch sau gáy.
    const float facingSign    = (GetEntityTeam1(static_cast<Entity>(characterIndex)) == Team::RIGHT) ? -1.0f : 1.0f;
    const float localAngleDeg = std::atan2(dir.y, dir.x * facingSign) * 180.0f / static_cast<float>(SimMath::PI);

    return {distancePercent, localAngleDeg};
}

ParabolaGeometry BuildSpikeParabola(float rawMatrixA,
                                    const SpikeShotConfig& shotCfg,
                                    float atk,
                                    const SimMath::Vec2& ballPos,
                                    int direction)
{
    const float atkDiffRatio = (atk - SystemConfig::BASE_ATTACK_STAT) / SystemConfig::BASE_ATTACK_STAT;

    // 1. Độ thoải a: nhân hệ số loại đánh, scale reality đúng 1 lần, và duỗi thoải mượt khi atk tăng
    const float signedMatrixA = (rawMatrixA > 0.0f) ? -rawMatrixA : rawMatrixA;
    const float scaledBaseA   = SystemConfig::ScaleCurvatureAByReality(signedMatrixA * shotCfg.slopeRatio);
    const float flattenDenom  = std::max(0.25f, 1.0f + atkDiffRatio * SystemConfig::ATK_FLATTEN_GROWTH_RATE);
    const float finalA        = scaledBaseA / flattenDenom;

    // 2. Đỉnh c: tính bằng số pixel từ mốc BASE_SPIKE_APEX_OFFSET_PX (120px), giảm nhẹ theo tỉ số khi đập mạnh hơn
    const float apexDenom = std::max(0.25f, 1.0f + atkDiffRatio * SystemConfig::ATK_APEX_DECAY_RATE);
    const float deltaCPx  = (SystemConfig::BASE_SPIKE_APEX_OFFSET_PX * shotCfg.apexRatio) / apexDenom;
    const float finalC    = ballPos.y + std::max(0.0f, deltaCPx) * SystemConfig::GetBallTrajectoryMultiplier();

    // 3. Giải b để đồ thị y = a*(x + b)^2 + c đi khớp 100% qua (ballPos.x, ballPos.y) ở đúng nhánh
    float dx = 0.0f;
    if (finalA < -1e-8f)
    {
        const float ratio = (ballPos.y - finalC) / finalA;
        dx                = (ratio > 0.0f) ? std::sqrt(ratio) : 0.0f;
    }

    const float dirSign    = (direction >= 0) ? 1.0f : -1.0f;
    const float branchSign = shotCfg.oneBranchDown ? -dirSign : dirSign;
    const float xVertex    = ballPos.x + branchSign * dx;
    const float finalB     = -xVertex;

    return ParabolaGeometry{finalA, finalB, finalC};
}

float ComputeSpikeSpeed(float matrixV0,
                        const SpikeShotConfig& shotCfg,
                        float atk,
                        int direction)
{
    const float dirSign  = (direction >= 0) ? 1.0f : -1.0f;
    const float atkDiff  = (atk - SystemConfig::BASE_ATTACK_STAT) / SystemConfig::BASE_ATTACK_STAT;
    const float atkBoost = std::max(0.10f, 1.0f + atkDiff * SystemConfig::ATK_SPEED_BOOST_RATE);

    return dirSign * matrixV0 * shotCfg.typeSpeedMult * atkBoost;
}

BallTrajectoryComponent BuildSpikeTrajectory(const TrajectoryData& rawMatrixData,
                                             const SpikeShotConfig& shotCfg,
                                             float atk,
                                             const SimMath::Vec2& ballPos,
                                             int direction)
{
    const ParabolaGeometry geom = BuildSpikeParabola(rawMatrixData.a, shotCfg, atk, ballPos, direction);
    const float speed           = ComputeSpikeSpeed(rawMatrixData.v0, shotCfg, atk, direction);

    BallTrajectoryComponent resolved{};
    resolved.type  = TrajectoryType::Parabolic;
    resolved.a     = geom.a;
    resolved.b     = geom.b;
    resolved.c     = geom.c;
    resolved.speed = speed;
    return resolved;
}

BallTrajectoryComponent BuildSupportTrajectory(const TrajectoryData& scaledPreset,
                                               TrajectoryBoost boost,
                                               float decreaseCPercent,
                                               float atk,
                                               const SimMath::Vec2& ballPos,
                                               int direction)
{
    const float dirSign = (direction >= 0) ? 1.0f : -1.0f;
    const float finalA  = scaledPreset.a / boost.aFlattenFactor;
    const float finalC  = std::max(ballPos.y, CalculateC(scaledPreset.v0, decreaseCPercent));
    const float finalB  = CalculateB(finalA, finalC, ballPos.x, ballPos.y, direction, /*isSpike=*/0);

    const float appliedV0 = scaledPreset.v0 * (atk / SystemConfig::BASE_ATTACK_STAT);
    const float speed     = dirSign * (appliedV0 / 100.0f) * 4.0f * boost.v0Multiplier;

    BallTrajectoryComponent resolved{};
    resolved.type  = TrajectoryType::Parabolic;
    resolved.a     = finalA;
    resolved.b     = finalB;
    resolved.c     = finalC;
    resolved.speed = speed;
    return resolved;
}

float CalculateC(float v0, float decreaseCPercent)
{
    float rawC = SystemConfig::MAX_C - (v0 - SystemConfig::MIN_V0) * SystemConfig::RATIO_C;
    rawC       = rawC - rawC * (decreaseCPercent / 100.0f);
    return SystemConfig::ScaleHeightByReality(rawC);
}

float CalculateB(float a, float c, float x0, float y0, int direction, int isSpike)
{
    const float ratio = (y0 - c) / a;
    const float delta = (ratio > 0.0f) ? sqrt(ratio) : 0.0f;

    float largerRoot  = delta - x0;
    float smallerRoot = -delta - x0;

    if (direction == -1)
        return (isSpike > 0) ? smallerRoot : largerRoot;
    else  // direction == -1
        return (isSpike > 0) ? largerRoot : smallerRoot;
}

SimMath::Vec2 CalculateLandingPoint(const SimMath::Vec2& startPos, BallTrajectoryComponent* trajectory, float groundY)
{
    if (trajectory->a == 0.0f)
    {
        return startPos;
    }

    float value = (groundY - trajectory->c) / trajectory->a;

    if (value < 0.0f)
    {
        return startPos;
    }

    float root = sqrtf(value);

    float x1 = -trajectory->b + root;
    float x2 = -trajectory->b - root;

    float landingX = (trajectory->speed > 0.0f) ? std::max(x1, x2) : std::min(x1, x2);

    return SimMath::Vec2(landingX, groundY);
}
