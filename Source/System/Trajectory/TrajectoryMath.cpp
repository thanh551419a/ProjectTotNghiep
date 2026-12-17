#include "TrajectoryMath.h"
#include "../../Config/Match/BigRect.h"
#include "../../Config/Match/MatchObjectConfig.h"
#include "../../ECSCore/ComponentStorage/ComponentStorage.h"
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

bool IsReachBlockedByNet(const SimMath::Vec2& originCenter, const SimMath::Vec2& ballCenter, Team entityTeam)
{
    const float netX   = BigRect::NET_X;
    const float netTop = SystemConfig::ScaleHeightByReality(SystemConfig::MIN_Y + MatchObjectConfig::NETSIZE.y);

    if (entityTeam == Team::LEFT)
    {
        if (ballCenter.x <= netX)
        {
            return false;
        }
        if (ballCenter.y <= netTop)
        {
            return true;
        }
        if (originCenter.x < netX)
        {
            const float denom  = ballCenter.x - originCenter.x;
            const float t      = (denom > 1e-6f) ? ((netX - originCenter.x) / denom) : 0.0f;
            const float yCross = originCenter.y + t * (ballCenter.y - originCenter.y);
            if (yCross <= netTop)
            {
                return true;
            }
        }
        else if (originCenter.y <= netTop)
        {
            return true;
        }
        return false;
    }

    if (entityTeam == Team::RIGHT)
    {
        if (ballCenter.x >= netX)
        {
            return false;
        }
        if (ballCenter.y <= netTop)
        {
            return true;
        }
        if (originCenter.x > netX)
        {
            const float denom  = ballCenter.x - originCenter.x; // negative since ballCenter.x < netX < originCenter.x
            const float t      = (denom < -1e-6f) ? ((netX - originCenter.x) / denom) : 0.0f;
            const float yCross = originCenter.y + t * (ballCenter.y - originCenter.y);
            if (yCross <= netTop)
            {
                return true;
            }
        }
        else if (originCenter.y <= netTop)
        {
            return true;
        }
        return false;
    }

    return false;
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

BallTrajectoryComponent BuildServeTrajectory(const SimMath::Vec2& ballPos,
                                             int direction)
{
    const float dirSign = (direction >= 0) ? 1.0f : -1.0f;

    // 1. Constant horizontal speed (100% independent of atk, jump, or airborne/grounded state)
    const TrajectoryData servePreset  = TrajectoryConfig::GetServe();
    const TrajectoryBoost serveBoost  = TrajectoryConfig::GetServeBoost();
    const float speed                 = dirSign * (servePreset.v0 / 100.0f) * 4.0f * serveBoost.v0Multiplier;

    // 2. Smooth backcourt targetLandingX mapping (symmetric across NET_X for LEFT and RIGHT servers)
    const float netX     = BigRect::NET_X;
    const float ballW    = MatchObjectConfig::BallSize.x;
    const float zoneSpan = std::max(
        1.0f, TrajectoryConfig::SERVE_ZONE_BALL_X_MAX_LEFT - TrajectoryConfig::SERVE_ZONE_BALL_X_MIN_LEFT);

    float targetLandingX = 0.0f;
    float deepLandingX   = 0.0f;
    if (dirSign > 0.0f)
    {
        const float t  = std::clamp((ballPos.x - TrajectoryConfig::SERVE_ZONE_BALL_X_MIN_LEFT) / zoneSpan, 0.0f, 1.0f);
        targetLandingX = TrajectoryConfig::SERVE_TARGET_LAND_MIN_X +
                         t * (TrajectoryConfig::SERVE_TARGET_LAND_MAX_X - TrajectoryConfig::SERVE_TARGET_LAND_MIN_X);
        deepLandingX   = TrajectoryConfig::SERVE_TARGET_LAND_MAX_X;
    }
    else
    {
        const float equivLeftBallX  = (2.0f * netX - ballW) - ballPos.x;
        const float t               = std::clamp((equivLeftBallX - TrajectoryConfig::SERVE_ZONE_BALL_X_MIN_LEFT) / zoneSpan, 0.0f, 1.0f);
        const float equivRightLandX = TrajectoryConfig::SERVE_TARGET_LAND_MIN_X +
                                      t * (TrajectoryConfig::SERVE_TARGET_LAND_MAX_X - TrajectoryConfig::SERVE_TARGET_LAND_MIN_X);
        targetLandingX              = (2.0f * netX) - equivRightLandX;
        deepLandingX                = (2.0f * netX) - TrajectoryConfig::SERVE_TARGET_LAND_MAX_X;
    }

    // 3. Target apex (netTop + 50px = 539px at 1.0x) & Option A Jump-Float (1-branch downward when ballPos.y >= targetApexY)
    const float groundY     = SystemConfig::MIN_Y;
    const float netTopRaw   = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
    const float targetApexY = SystemConfig::ScaleHeightByReality(netTopRaw + TrajectoryConfig::SERVE_NET_CLEARANCE_PX);
    const float minSafeNetY = SystemConfig::ScaleHeightByReality(netTopRaw + TrajectoryConfig::SERVE_MIN_NET_CLEARANCE_PX);
    const float minNetBallX = MatchObjectConfig::NETPOSITION.x - MatchObjectConfig::BallSize.x;
    const float maxNetBallX = MatchObjectConfig::NETPOSITION.x + MatchObjectConfig::NETSIZE.x;

    const auto solveParabola = [&](float candidateC, float landX, float& outA, float& outB, float& outMinNetY) {
        const float dxTotal  = std::max(1.0f, std::fabs(landX - ballPos.x));
        const float dyUp     = std::max(0.0f, candidateC - ballPos.y);
        const float dyDown   = std::max(1.0f, candidateC - groundY);
        const float sqrtUp   = std::sqrt(dyUp);
        const float sqrtDown = std::sqrt(dyDown);
        const float sqrtAbsA = (sqrtUp + sqrtDown) / dxTotal;
        outA                 = -(sqrtAbsA * sqrtAbsA);
        const float dxVertex = (sqrtAbsA > 1e-6f) ? (sqrtUp / sqrtAbsA) : 0.0f;
        const float xVertex  = ballPos.x + dirSign * dxVertex;
        outB                 = -xVertex;
        const float dMin     = minNetBallX + outB;
        const float dMax     = maxNetBallX + outB;
        const float yNetMinX = outA * dMin * dMin + candidateC;
        const float yNetMaxX = outA * dMax * dMax + candidateC;
        outMinNetY           = std::min(yNetMinX, yNetMaxX);
    };

    float finalC  = std::max(ballPos.y, targetApexY);
    float finalA  = 0.0f;
    float finalB  = 0.0f;
    float minNetY = 0.0f;
    solveParabola(finalC, targetLandingX, finalA, finalB, minNetY);

    // 4. Swept-net safety floor across [minNetBallX, maxNetBallX]:
    //    First push targetLandingX deeper within [1965..2045] / [695..775] (preserving exact finalC);
    //    only if still below minSafeNetY (e.g., jump-float from back wall), lift finalC minimally.
    if (minNetY < minSafeNetY)
    {
        float deepA      = 0.0f;
        float deepB      = 0.0f;
        float deepMinNet = 0.0f;
        solveParabola(finalC, deepLandingX, deepA, deepB, deepMinNet);

        if (deepMinNet >= minSafeNetY)
        {
            float loLand = targetLandingX;
            float hiLand = deepLandingX;
            for (int iter = 0; iter < 16; ++iter)
            {
                const float midLand = 0.5f * (loLand + hiLand);
                float midA = 0.0f, midB = 0.0f, midNet = 0.0f;
                solveParabola(finalC, midLand, midA, midB, midNet);
                if (midNet >= minSafeNetY)
                {
                    hiLand = midLand;
                }
                else
                {
                    loLand = midLand;
                }
            }
            targetLandingX = hiLand;
            solveParabola(finalC, targetLandingX, finalA, finalB, minNetY);
        }
        else
        {
            targetLandingX = deepLandingX;
            float loC      = finalC;
            float hiC      = std::max(finalC, minSafeNetY) + 250.0f * SystemConfig::GetBallTrajectoryMultiplier();
            for (int iter = 0; iter < 16; ++iter)
            {
                const float midC = 0.5f * (loC + hiC);
                float midA = 0.0f, midB = 0.0f, midNet = 0.0f;
                solveParabola(midC, targetLandingX, midA, midB, midNet);
                if (midNet >= minSafeNetY)
                {
                    hiC = midC;
                }
                else
                {
                    loC = midC;
                }
            }
            finalC = hiC;
            solveParabola(finalC, targetLandingX, finalA, finalB, minNetY);
        }
    }

    BallTrajectoryComponent resolved{};
    resolved.type  = TrajectoryType::Parabolic;
    resolved.a     = finalA;
    resolved.b     = finalB;
    resolved.c     = finalC;
    resolved.speed = speed;
    return resolved;
}

float ComputeIncomingBallFlightSpeedKmh(const BallTrajectoryComponent* ballTrajectory,
                                        const SimMath::Vec2& ballPos)
{
    if (ballTrajectory == nullptr)
        return 0.0f;

    constexpr float kSimPxPerTickToKmh   = (60.0f / SystemConfig::PIXELS_PER_METER) * 3.6f; // 2.70f
    constexpr float kTwoTickAverageToKmh = 0.5f * kSimPxPerTickToKmh;                       // 1.35f

    const float stepX    = ballTrajectory->speed;
    const float absStepX = std::fabs(stepX);
    if (ballTrajectory->type == TrajectoryType::Parabolic &&
        std::fabs(ballTrajectory->a) > 1e-7f &&
        absStepX > 1e-4f)
    {
        const float x0     = ballPos.x;
        const float xPrev1 = x0 - stepX;
        const float xPrev2 = x0 - 2.0f * stepX;
        const auto evalY   = [&](float x) -> float {
            const float dx = x + ballTrajectory->b;
            return ballTrajectory->a * dx * dx + ballTrajectory->c;
        };
        const float trajScale = std::max(0.01f, SystemConfig::GetBallTrajectoryMultiplier());
        const float dy1       = (evalY(xPrev1) - evalY(xPrev2)) / trajScale;
        const float dy2       = (evalY(x0) - evalY(xPrev1)) / trajScale;
        const float d1        = std::sqrt(stepX * stepX + dy1 * dy1);
        const float d2        = std::sqrt(stepX * stepX + dy2 * dy2);
        return (d1 + d2) * kTwoTickAverageToKmh;
    }

    return absStepX * kSimPxPerTickToKmh;
}

BallTrajectoryComponent BuildGuardBreakShankTrajectory(const SimMath::Vec2& ballPos,
                                                       Team receiverTeam)
{
    const int shankDir   = (receiverTeam == Team::LEFT) ? -1 : 1;
    const float dirSign  = static_cast<float>(shankDir);
    const float groundY  = SystemConfig::MIN_Y;
    const float trajMul  = SystemConfig::GetBallTrajectoryMultiplier();
    const float finalC   = std::max(ballPos.y + SystemConfig::SHANK_APEX_LIFT_PX * trajMul,
                                    SystemConfig::ScaleHeightByReality(SystemConfig::SHANK_MIN_APEX_RAW_Y));

    const float targetOutX = (receiverTeam == Team::LEFT)
                                 ? std::min(BigRect::LEFT_9M_LINE_X - SystemConfig::SHANK_OUT_OFFSET_PX, ballPos.x - 160.0f)
                                 : std::max(BigRect::RIGHT_9M_LINE_X + SystemConfig::SHANK_OUT_OFFSET_PX, ballPos.x + 160.0f);

    const float dxTotal  = std::max(1.0f, std::fabs(targetOutX - ballPos.x));
    const float dyUp     = std::max(0.0f, finalC - ballPos.y);
    const float dyDown   = std::max(1.0f, finalC - groundY);
    const float sqrtUp   = std::sqrt(dyUp);
    const float sqrtDown = std::sqrt(dyDown);
    const float sqrtAbsA = (sqrtUp + sqrtDown) / dxTotal;
    const float finalA   = -(sqrtAbsA * sqrtAbsA);
    const float dxVertex = (sqrtAbsA > 1e-6f) ? (sqrtUp / sqrtAbsA) : 0.0f;
    const float finalB   = -(ballPos.x + dirSign * dxVertex);
    const float speed    = dirSign * SystemConfig::SHANK_SPEED_PX_PER_TICK;

    BallTrajectoryComponent resolved{};
    resolved.type  = TrajectoryType::Parabolic;
    resolved.a     = finalA;
    resolved.b     = finalB;
    resolved.c     = finalC;
    resolved.speed = speed;
    return resolved;
}

bool TrySolvePlayerSpikeAssistSweetSpot(const ComponentStorage& storage,
                                        float& outSweetBallCenterX,
                                        float& outSweetBallCenterY,
                                        float& outTargetPlayerX,
                                        int& outTicksToSweet)
{
    outSweetBallCenterX = 0.0f;
    outSweetBallCenterY = 0.0f;
    outTargetPlayerX    = 0.0f;
    outTicksToSweet     = 0;

    if (!SystemConfig::g_enableSpikeAssist)
        return false;

    const auto* ballState  = storage.ballGameplayStatePool.get(ChunkConfig::DEFAULT_MATCH);
    const auto* ballTraj   = storage.ballTrajectoryPool.get(GameConfig::BALL);
    const auto* ballPos    = storage.ballPositionPool.get(GameConfig::BALL);
    const auto* rallyState = storage.rallyStatePool.get(ChunkConfig::DEFAULT_MATCH);
    const auto* matchState = storage.matchStatePool.get(ChunkConfig::DEFAULT_MATCH);
    const auto* playerPos  = storage.characterPositionPool.get(GameConfig::PLAYER);
    const auto* playerSize = storage.characterSizePool.get(GameConfig::PLAYER);

    if (ballState == nullptr || ballTraj == nullptr || ballPos == nullptr ||
        rallyState == nullptr || matchState == nullptr || playerPos == nullptr)
    {
        return false;
    }

    if (ballState->stateFrame != BallStateFrame::Alive ||
        ballTraj->type != TrajectoryType::Parabolic ||
        ballTraj->a >= -1e-7f ||
        std::fabs(ballTraj->speed) <= 0.05f)
    {
        return false;
    }

    const bool isLeftTeamRallyBall = (rallyState->touchCount > 0u && rallyState->lastTouch < 3u);
    const bool isLeftAttackServe   = (rallyState->touchCount == 0u && matchState->servingTeam == Team::LEFT);
    if (!isLeftTeamRallyBall && !isLeftAttackServe)
    {
        return false;
    }

    // Require initialized player stats (preserves fail-fast zero-stats behavior when {0,0,0,0})
    const float rawJumpStat  = storage.GetEffectiveCharacterJumpingStat(GameConfig::PLAYER);
    const float rawSpeedStat = storage.GetEffectiveCharacterSpeedStat(GameConfig::PLAYER);
    if (rawJumpStat <= 0.0f || rawSpeedStat <= 0.0f)
    {
        return false;
    }

    const float charW    = (playerSize != nullptr && playerSize->size.x > 0.0f) ? playerSize->size.x : 40.0f;
    const float charH    = (playerSize != nullptr && playerSize->size.y > 0.0f) ? playerSize->size.y : 160.0f;
    const float ballHalf = MatchObjectConfig::BallSize.x * 0.5f;
    const float jumpStat = (rawJumpStat > 1.0f) ? rawJumpStat : SystemConfig::BASE_JUMP_STAT;

    const float maxLift            = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(jumpStat, charH);
    const float idealPlayerY       = SystemConfig::MIN_Y + SystemConfig::SPIKE_ASSIST_TARGET_JUMP_RATIO * maxLift;
    const float minUnlockPlayerY   = SystemConfig::MIN_Y + SystemConfig::MIN_SPIKE_HEIGHT_RATIO * maxLift;
    const float shoulderOffsetY    = (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE) * charH;
    const float minUnlockShoulderY = minUnlockPlayerY + shoulderOffsetY;

    const float idealBallPosY    = idealPlayerY + shoulderOffsetY + SystemConfig::SPIKE_ASSIST_SWEET_DY_PX - ballHalf;
    const float minValidBallPosY = minUnlockShoulderY - SystemConfig::SPIKE_ASSIST_MIN_BELOW_SHOULDER_PX - ballHalf;
    if (ballTraj->c < minValidBallPosY + 4.0f)
    {
        return false;
    }

    const float sweetBallPosY    = std::min(idealBallPosY, ballTraj->c - 6.0f);
    const float dxVertex         = std::sqrt(std::max(0.0f, (sweetBallPosY - ballTraj->c) / ballTraj->a));
    const float sweetBallPosX    = -ballTraj->b + ((ballTraj->speed >= 0.0f) ? dxVertex : -dxVertex);
    const float sweetBallCenterX = sweetBallPosX + ballHalf;
    const float sweetBallCenterY = sweetBallPosY + ballHalf;

    // Jump-adaptive capture timing window coupled to T_up(jumpStat)
    const int jumpUpFrames      = std::max(1, SystemConfig::ComputeJumpUpFrames(jumpStat));
    const float targetShoulderY = std::clamp(
        sweetBallCenterY - SystemConfig::SPIKE_ASSIST_SWEET_DY_PX,
        minUnlockShoulderY,
        idealPlayerY + shoulderOffsetY);
    const float targetJumpRatio = (maxLift > 1e-3f)
                                      ? std::clamp((targetShoulderY - SystemConfig::MIN_Y - shoulderOffsetY) / maxLift,
                                                   SystemConfig::MIN_SPIKE_HEIGHT_RATIO,
                                                   SystemConfig::SPIKE_ASSIST_TARGET_JUMP_RATIO)
                                      : SystemConfig::SPIKE_ASSIST_TARGET_JUMP_RATIO;
    const float timeRatio      = (targetJumpRatio <= 0.80f)
                                     ? (0.70f * (targetJumpRatio / 0.80f))
                                     : (0.70f + 0.30f * ((targetJumpRatio - 0.80f) / 0.20f));
    const float idealLeadTicks = std::max(4.0f, timeRatio * static_cast<float>(jumpUpFrames));
    (void)idealLeadTicks;

    const float minCaptureTicks = -2.0f;
    const float maxCaptureTicks = static_cast<float>(jumpUpFrames + SystemConfig::JUMP_APEX_HANG_FRAMES) +
                                  0.85f * static_cast<float>(jumpUpFrames);
    const float ticksFloat = (sweetBallPosX - ballPos->position.x) / ballTraj->speed;
    if (ticksFloat < minCaptureTicks || ticksFloat > maxCaptureTicks)
    {
        return false;
    }

    if (sweetBallCenterX < SystemConfig::MIN_X_LEFT + 30.0f || sweetBallCenterX > BigRect::NET_X + 12.0f)
    {
        return false;
    }

    float effectiveSweetDx = SystemConfig::SPIKE_ASSIST_SWEET_DX_PX;
    if (sweetBallCenterY < minUnlockShoulderY)
    {
        const float dyBelow = minUnlockShoulderY - sweetBallCenterY;
        effectiveSweetDx    = std::clamp(
            std::max(SystemConfig::SPIKE_ASSIST_SWEET_DX_PX, dyBelow * 2.35f + 4.0f),
            SystemConfig::SPIKE_ASSIST_SWEET_DX_PX,
            SystemConfig::SPIKE_ASSIST_MAX_ADAPTIVE_DX_PX);
    }

    outSweetBallCenterX = sweetBallCenterX;
    outSweetBallCenterY = sweetBallCenterY;
    outTargetPlayerX    = std::clamp(
        sweetBallCenterX - (0.5f * charW + effectiveSweetDx),
        SystemConfig::MIN_X_LEFT,
        SystemConfig::MAX_X_LEFT);
    outTicksToSweet = std::max(1, static_cast<int>(std::lround(ticksFloat)));
    return true;
}

float ComputeBumpAssistStandX(const ComponentStorage& storage,
                              Entity entity,
                              float fallbackLandingX)
{
    const bool isLeftTeam     = (entity < ChunkConfig::CHARACTER_PER_MATCH / 2);
    const float minCourtX     = isLeftTeam ? SystemConfig::MIN_X_LEFT : SystemConfig::MIN_X_RIGHT;
    const float maxCourtX     = isLeftTeam ? SystemConfig::MAX_X_LEFT : SystemConfig::MAX_X_RIGHT;
    const float clampedLandX  = std::clamp(fallbackLandingX, minCourtX, maxCourtX);

    const auto* ballState = storage.ballGameplayStatePool.get(ChunkConfig::DEFAULT_MATCH);
    const auto* ballTraj  = storage.ballTrajectoryPool.get(GameConfig::BALL);
    const auto* ballPos   = storage.ballPositionPool.get(GameConfig::BALL);
    const auto* charSize  = storage.characterSizePool.get(entity);

    if (ballState == nullptr || ballTraj == nullptr || ballPos == nullptr ||
        ballState->stateFrame != BallStateFrame::Alive ||
        ballTraj->type != TrajectoryType::Parabolic ||
        ballTraj->a >= -1e-7f ||
        std::fabs(ballTraj->speed) <= 0.05f)
    {
        return clampedLandX;
    }

    BallTrajectoryComponent trajCopy = *ballTraj;
    const float floorX               = CalculateLandingPoint(ballPos->position, &trajCopy, SystemConfig::MIN_Y).x;
    if (std::fabs(floorX - fallbackLandingX) > 2.0f || ballTraj->c <= SystemConfig::MIN_Y + 4.0f)
    {
        return clampedLandX;
    }

    const float charW           = (charSize != nullptr && charSize->size.x > 0.0f) ? charSize->size.x : 40.0f;
    const float charH           = (charSize != nullptr && charSize->size.y > 0.0f) ? charSize->size.y : 160.0f;
    const float ballHalf        = MatchObjectConfig::BallSize.x * 0.5f;
    const float shoulderOffsetY = (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE) * charH;
    const float idealBallPosY   = SystemConfig::MIN_Y + shoulderOffsetY +
                                  SystemConfig::BUMP_ASSIST_STRIKE_HEIGHT_OFFSET_PX - ballHalf;

    const float yTarget       = std::clamp(idealBallPosY, SystemConfig::MIN_Y, ballTraj->c - 2.0f);
    const float dxVertex      = std::sqrt(std::max(0.0f, (yTarget - ballTraj->c) / ballTraj->a));
    const float xStrike       = -ballTraj->b + ((ballTraj->speed >= 0.0f) ? dxVertex : -dxVertex);
    const float strikeCenterX = xStrike + ballHalf;
    const float frontDx       = SystemConfig::BUMP_ASSIST_FRONT_SHOULDER_DX_PX;
    const float idealStandX   = isLeftTeam
                                    ? (strikeCenterX - (0.5f * charW + frontDx))
                                    : (strikeCenterX + frontDx - 0.5f * charW);
    const float clampedStandX = std::clamp(idealStandX, minCourtX, maxCourtX);

    const bool passedStrike = (ballTraj->speed >= 0.0f)
                                  ? (ballPos->position.x > xStrike + 1.0f)
                                  : (ballPos->position.x < xStrike - 1.0f);
    if (passedStrike && yTarget > SystemConfig::MIN_Y + 1.0f)
    {
        const float tLow = std::clamp(
            (ballPos->position.y - SystemConfig::MIN_Y) / (yTarget - SystemConfig::MIN_Y),
            0.0f,
            1.0f);
        return std::clamp(clampedLandX + tLow * (clampedStandX - clampedLandX), minCourtX, maxCourtX);
    }

    return clampedStandX;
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
