#include "TrajectoryUpdate.h"
#include "../../Utils/SimLog.h"
#include <cstdlib>

void UpdateLandingX(ComponentStorage* componentStorage)
{
    auto& trajectoryPool       = componentStorage->GetBallTrajectoryPool();
    auto& positionPool         = componentStorage->GetBallPositionPool();
    auto& BallGamelayStatePool = componentStorage->GetBallGameplayStatePool();

    auto ballTrajectory    = trajectoryPool.get(GameConfig::BALL);
    auto ballPosition      = positionPool.get(GameConfig::BALL);
    auto ballGameplayState = BallGamelayStatePool.get(DEFAULT_MATCH);

    SimMath::Vec2 landingPos = CalculateLandingPoint(ballPosition->position, ballTrajectory, SystemConfig::MIN_Y);

    ballGameplayState->landingX = landingPos.x;
}

void ApplyBallHitTrajectory(ActionState action,
                            const BallTrajectoryComponent& resolvedTraj,
                            ComponentStorage* componentStorage)
{
    if (componentStorage == nullptr)
        return;

    auto* ballPos        = componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    auto* ballTrajectory = componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
    auto* ballState      = componentStorage->GetBallGameplayStatePool().get(ChunkConfig::DEFAULT_MATCH);

    if (ballPos == nullptr || ballTrajectory == nullptr)
        return;

    componentStorage->SetLastBallContactPos(ballPos->position);

    const int sf = ballState ? ballState->stateFrame : BallStateFrame::Alive;
    componentStorage->SetLastBallAction(action, sf);

    if (action == ActionState::Spike || action == ActionState::SpikeLight ||
        action == ActionState::SpikeMedium || action == ActionState::SpikeStrong)
    {
        componentStorage->SetLastSpikeContactHeight(ballPos->position.y);
    }

    *ballTrajectory = resolvedTraj;
    UpdateLandingX(componentStorage);

    if (SystemConfig::g_enableSlowMotion &&
        action == ActionState::Spike &&
        ballState != nullptr &&
        ballState->stateFrame == BallStateFrame::Alive &&
        componentStorage->GetSlowMoFramesRemaining() == 0)
    {
        if ((SystemConfig::NextSlowMoVisualRand() % 100) < SystemConfig::SLOW_MO_CHANCE_PERCENT)
        {
            constexpr int kSlowMoDurationFrames = (SystemConfig::SLOW_MO_DURATION_MS * SystemConfig::TICK_RATE) / 1000;
            componentStorage->TriggerSlowMotion(kSlowMoDurationFrames);
        }
    }
}
