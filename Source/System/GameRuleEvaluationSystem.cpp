#include "GameRuleEvaluationSystem.h"
#include "../Utils/SimLog.h"
#include <cstdlib>
GameRuleEvaluationSystem::GameRuleEvaluationSystem(ComponentStorage* c, IntentStorage* i) {
    _componentStorage = c;
    _intentStorage    = i;
}
enum BallLandingArea
{
    BALL_OUT    = 0,
    LEFT_COURT  = 1,
    RIGHT_COURT = 2
};
inline BallLandingArea GetBallLandingArea(PositionComponent* ballPos)
{
    if (ballPos == nullptr)
        return BALL_OUT;
    const float x = ballPos->position.x;
    if (x < BigRect::LEFT_9M_LINE_X || x > BigRect::RIGHT_9M_LINE_X)
    {
        return BALL_OUT;
    }
    if (x < BigRect::NET_X)
    {
        return LEFT_COURT;
    }
    return RIGHT_COURT;
}
inline void HandleBallState(BallGamePlayState* ballState)
{
    const int minExtraFrames    = (500 * SystemConfig::TICK_RATE) / 1000;   // 500ms = 30 frames (at 60Hz)
    const int maxExtraFrames    = (1000 * SystemConfig::TICK_RATE) / 1000;  // 1000ms = 60 frames (at 60Hz)
    const int randomExtraFrames = minExtraFrames + (std::rand() % (maxExtraFrames - minExtraFrames + 1));
    ballState->stateFrame       = FrameFlyUntilReset + randomExtraFrames;
    ballState->landingX         = 0;
}

inline void HandleMatchState(MatchState* matchState, Team winnerTeam)
{
    // Update Score
    if (winnerTeam == Team::LEFT)
        matchState->leftScore++;
    else
        matchState->rightScore++;

    // Update Serve
    //AXLOG("[GameRule] MatchState ptr : %p", matchState);
    if (matchState->servingTeam != winnerTeam)
    {
        matchState->servingTeam = winnerTeam;

        if (winnerTeam == Team::LEFT)
        {
            matchState->leftServingEntity++;

            if (matchState->leftServingEntity > GameConfig::TEAMMATE_2)
            {
                matchState->leftServingEntity = GameConfig::PLAYER;
            }

            //AXLOG("Left Serving Entity: %d", matchState->leftServingEntity);
        }
        else
        {
            matchState->rightServingEntity++;

            if (matchState->rightServingEntity > GameConfig::OPPONENT_3)
            {
                matchState->rightServingEntity = GameConfig::OPPONENT_1;
            }

            //AXLOG("Right Serving Entity: %d", matchState->rightServingEntity);
        }
    }
}

inline void ResetRallyState(RallyState* rallyState)
{
    rallyState->Reset();
}
inline void ResolveRallyEnd(ComponentStorage* componentStorage, Team winnerTeam)
{
    componentStorage->TriggerSlowMotion(0);
    componentStorage->ClearReceiveSpeedBuff();
    componentStorage->ClearAllWorldImpacts();
    auto ballState  = componentStorage->GetBallGameplayStatePool().get(DEFAULT_MATCH);
    auto matchState = componentStorage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    auto rallyState = componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);

    if (!componentStorage->IsTutorialScoreAndAutoResetFrozen())
    {
        componentStorage->RefillAllCharacterStamina();
        HandleMatchState(matchState, winnerTeam);
    }

    HandleBallState(ballState);

    ResetRallyState(rallyState);
}

void GameRuleEvaluationSystem::update() {
   
    auto ballState = _componentStorage->GetBallGameplayStatePool().get(DEFAULT_MATCH);

    auto matchState = _componentStorage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);

    auto rallyState = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);

    auto ballPos = _componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    
    if (ballState->stateFrame != -1)
        return;

    if (rallyState->touchCount > MAX_TOUCH_PER_TEAM)
    {
        //AXLOG("TouchCount = %d", rallyState->touchCount);

        Team possessionTeam = static_cast<Team>(rallyState->lastTouch / (ChunkConfig::CHARACTER_PER_MATCH / 2));

        Team winnerTeam = (possessionTeam == Team::LEFT) ? Team::RIGHT : Team::LEFT;

        ResolveRallyEnd(_componentStorage, winnerTeam);

        return;
    }

    if (ballPos->position.y <= MIN_Y)
    {
        Team winnerTeam;

        switch (GetBallLandingArea(ballPos))
        {
        case LEFT_COURT:
            winnerTeam = Team::RIGHT;
            break;

        case RIGHT_COURT:
            winnerTeam = Team::LEFT;
            break;

        case BALL_OUT:
            winnerTeam = (rallyState->lastTouch < ChunkConfig::CHARACTER_PER_MATCH / 2) ? Team::RIGHT : Team::LEFT;
            break;

        default:
            return;
        }

        ResolveRallyEnd(_componentStorage, winnerTeam);

        // Không kích hoạt lại Slow-Motion sau khi bóng chạm đất ăn điểm (SLOW_MO_SCORE_CHANCE_PERCENT = 0)
        // để tránh hiện tượng bóng chạm đất nảy đi lại bị zoom và slow-motion thêm lần thứ 2.
        if (_componentStorage != nullptr &&
            SystemConfig::g_enableSlowMotion &&
            SystemConfig::SLOW_MO_SCORE_CHANCE_PERCENT > 0 &&
            (SystemConfig::NextSlowMoVisualRand() % 100) < SystemConfig::SLOW_MO_SCORE_CHANCE_PERCENT)
        {
            constexpr int kSlowMoDurationFrames = (SystemConfig::SLOW_MO_DURATION_MS * SystemConfig::TICK_RATE) / 1000;
            const int minDelayFrames = std::max(1, (SystemConfig::SLOW_MO_SCORE_DELAY_MIN_MS * SystemConfig::TICK_RATE) / 1000);
            const int maxDelayFrames = std::max(minDelayFrames, (SystemConfig::SLOW_MO_SCORE_DELAY_MAX_MS * SystemConfig::TICK_RATE) / 1000);
            int delayFrames = minDelayFrames + (SystemConfig::NextSlowMoVisualRand() % (maxDelayFrames - minDelayFrames + 1));
            if (ballState != nullptr && ballState->stateFrame > 2)
            {
                delayFrames = std::min(delayFrames, ballState->stateFrame - 1);
            }
            _componentStorage->ScheduleDelayedSlowMotion(delayFrames, kSlowMoDurationFrames);
        }

        return;
    }
}
