#include "UpdateTrajectoryByCollision.h"
#include "TrajectoryUpdate.h"
#include "../../Utils/SimLog.h"
#include <algorithm>
#include <cmath>

inline float CalculateBounceB(float a, float c, float x0, float y0, int direction)
{
    const float ratio = (a != 0.0f) ? std::max(0.0f, (y0 - c) / a) : 0.0f;
    const float delta = std::sqrt(ratio);

    if (direction < 0)
        return -x0 + delta;  // Đỉnh nằm bên trái
    else
        return -x0 - delta;  // Đỉnh nằm bên phải
}

void ResolveNetCollisionResponse(ComponentStorage* componentStorage,
                                 CollisionFace face,
                                 float contactX,
                                 float contactY,
                                 bool fromLeftSide)
{
    if (componentStorage == nullptr || face == CollisionFace::None)
        return;

    auto* trajectory = componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
    auto* ballPos    = componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    auto* ballState  = componentStorage->GetBallGameplayStatePool().get(DEFAULT_MATCH);
    if (trajectory == nullptr || ballPos == nullptr)
        return;

    const float netLeft  = MatchObjectConfig::NETPOSITION.x;
    const float netRight = MatchObjectConfig::NETPOSITION.x + MatchObjectConfig::NETSIZE.width;
    const float netTop   = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
    const float ballW    = MatchObjectConfig::BallSize.width;

    // 1. Analytical vertical velocity (dy/dt) at contactX BEFORE mutating trajectory
    float incidentDy = 0.0f;
    if (trajectory->type == TrajectoryType::Parabolic)
    {
        const float dxFromVertex = contactX + trajectory->b;
        const float slopeDyDx    = (std::fabs(dxFromVertex) < 1e-4f) ? 0.0f : (2.0f * trajectory->a * dxFromVertex);
        incidentDy               = slopeDyDx * trajectory->speed;
    }
    else
    {
        incidentDy = trajectory->a * trajectory->speed;
    }

    // 2. Dead-ball guard (stateFrame > 0: point already ended on floor):
    //    Separate cleanly outside net and damp horizontal speed without adding any upward pop!
    if (ballState != nullptr && ballState->stateFrame > BallStateFrame::Reset)
    {
        ballPos->position.x = fromLeftSide ? (netLeft - ballW - 0.5f) : (netRight + 0.5f);
        ballPos->position.y = std::clamp(contactY, SystemConfig::MIN_Y, netTop);
        const float dampedSpeed = std::fabs(trajectory->speed) * TrajectoryConfig::DEAD_BALL_NET_SIDE_DAMPING;
        trajectory->speed       = fromLeftSide ? -dampedSpeed : dampedSpeed;
        trajectory->type        = TrajectoryType::Parabolic;
        if (trajectory->a >= 0.0f)
        {
            trajectory->a = TrajectoryConfig::GetNetBounceA();
        }
        trajectory->c = std::max(ballPos->position.y, SystemConfig::MIN_Y);
        trajectory->b = -ballPos->position.x;
        componentStorage->ClearReceiveSpeedBuff();
        return;
    }

    // 3. Live-ball collision response (stateFrame == Alive)
    switch (face)
    {
    case CollisionFace::Top:
    {
        constexpr float kMinTopSpeed = 1.2f;
        if (std::fabs(trajectory->speed) < kMinTopSpeed)
        {
            trajectory->speed = (trajectory->speed >= 0.0f) ? kMinTopSpeed : -kMinTopSpeed;
        }
        ballPos->position.x = contactX;
        ballPos->position.y = std::max(contactY, netTop + 0.5f);

        trajectory->type = TrajectoryType::Parabolic;
        trajectory->a    = TrajectoryConfig::GetNetBounceA();
        trajectory->c    = ballPos->position.y + TrajectoryConfig::GetNetTopBounceOffsetY();
        trajectory->b    = CalculateBounceB(trajectory->a, trajectory->c, ballPos->position.x, ballPos->position.y,
                                            trajectory->speed > 0.0f ? 1 : -1);
        break;
    }

    case CollisionFace::Side:
    {
        ballPos->position.x = fromLeftSide ? (netLeft - ballW - 0.5f) : (netRight + 0.5f);
        ballPos->position.y = std::clamp(contactY, SystemConfig::MIN_Y, netTop - 0.20f);

        const float reboundSpeed = std::max(
            std::fabs(trajectory->speed) * TrajectoryConfig::NET_SIDE_BOUNCE_SPEED_RATIO, 1.5f);
        trajectory->speed = fromLeftSide ? -reboundSpeed : reboundSpeed;
        trajectory->type  = TrajectoryType::Parabolic;
        trajectory->a     = TrajectoryConfig::GetNetBounceA();

        if (incidentDy <= 0.0f)
        {
            // Horizontal or downward strike into net side (including steep spikes & bottom-corner hits):
            // 1-branch downward parabolic drop from exact contact point onto own court floor.
            trajectory->c = std::max(ballPos->position.y, SystemConfig::MIN_Y);
            trajectory->b = -ballPos->position.x;
        }
        else
        {
            // Rising ball hitting net mesh from below: damp vertical energy without climbing above netTop.
            const float rawRemainingLift = std::max(0.0f, trajectory->c - ballPos->position.y) * 0.25f;
            const float cappedLift       = std::min(rawRemainingLift, 20.0f * SystemConfig::GetBallTrajectoryMultiplier());
            const float maxAllowedC      = std::max(ballPos->position.y, netTop - 2.0f);
            trajectory->c                = std::min(ballPos->position.y + cappedLift, maxAllowedC);
            trajectory->b                = CalculateBounceB(trajectory->a, trajectory->c, ballPos->position.x,
                                                            ballPos->position.y, trajectory->speed > 0.0f ? 1 : -1);
        }
        break;
    }

    case CollisionFace::None:
    default:
        return;
    }

    if (ballState != nullptr && ballState->stateFrame == BallStateFrame::Alive)
    {
        UpdateLandingX(componentStorage);
        componentStorage->RefreshReceiveSpeedBuff();
    }
    else
    {
        componentStorage->ClearReceiveSpeedBuff();
    }
}

void UpdateTrajectoryByCollision::update(ObjectData* data, float delta, std::ofstream* logFile)
{
    (void)delta;
    (void)logFile;
    if (_componentStorage == nullptr || data == nullptr)
        return;

    auto* trajectory = _componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
    auto* ballPos    = _componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    if (trajectory == nullptr || ballPos == nullptr)
        return;

    const CollisionFace face = AABBHelper::GetCollisionFace(
        data[GameConfig::BALL].pos, data[GameConfig::BALL].size,
        data[GameConfig::NET].pos, data[GameConfig::NET].size);

    if (face == CollisionFace::None)
        return;

    const float ballCenterX  = ballPos->position.x + MatchObjectConfig::BallSize.width * 0.5f;
    const float netCenterX   = MatchObjectConfig::NETPOSITION.x + MatchObjectConfig::NETSIZE.width * 0.5f;
    const bool fromLeftSide  = (ballCenterX <= netCenterX);

    ResolveNetCollisionResponse(_componentStorage, face, ballPos->position.x, ballPos->position.y, fromLeftSide);
    data[GameConfig::BALL].pos = ballPos->position;
}
