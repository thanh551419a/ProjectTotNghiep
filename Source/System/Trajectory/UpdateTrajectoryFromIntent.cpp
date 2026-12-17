#include "UpdateTrajectoryFromIntent.h"
#include "TrajectoryUpdate.h"
#include "RallyStateUtils.h"
#include "../../Utils/AABB.h"
#include <algorithm>
#include <cmath>

using namespace TrajectoryConfig;

UpdateTrajectoryFromIntent::UpdateTrajectoryFromIntent(IntentStorage* intentStorage, ComponentStorage* componentStorage)
{
    _intentStorage    = intentStorage;
    _componentStorage = componentStorage;
}

void UpdateTrajectoryFromIntent::update(ObjectData* data, float delta, std::ofstream* logFile)
{
    testTrajectory.frame++;

    auto& characterIntentPool = _intentStorage->GetCharacterIntentPool();
    auto& characterStatsPool  = _componentStorage->GetCharacterStatsPool();
    auto intent               = characterIntentPool.components();
    auto entities             = characterIntentPool.entities();

    auto ball         = _componentStorage->GetBallPositionPool().get(GameConfig::BALL);
    auto ballGamePlay = _componentStorage->GetBallGameplayStatePool().get(DEFAULT_MATCH);
    auto matchState   = _componentStorage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    auto stateFrame   = ballGamePlay->stateFrame;

    ActionState lastEvent;
    ActionState characterActionEvent;
    DetectionResult detectTemp;

    for (size_t i = 0; i < entities.size(); i++)
    {
        lastEvent            = ActionState::None;  // reset mỗi vòng (sự kiện chạm bóng thực sự)
        characterActionEvent = ActionState::None;  // trạng thái nhân vật + cooldown (cho phép nhóm Spike đánh trượt / Fake Spike)
        int index     = entities[i];
        int direction = (index < 3) ? 1 : -1;
        detectTemp    = DetectPlayerBall(
            data, index, GameConfig::BALL, SimMath::Size(0.0f, SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));

        if (index == 7)
            continue;

        const Team entityTeam     = GetEntityTeam1(static_cast<Entity>(index));
        const float characterAtk  = _componentStorage->GetCharacterAttackStat(index);
        const SimMath::Vec2 ballCenter = (ball != nullptr)
            ? SimMath::Vec2{ball->position.x + MatchObjectConfig::BallSize.x * 0.5f,
                            ball->position.y + MatchObjectConfig::BallSize.y * 0.5f}
            : SimMath::Vec2{0.0f, 0.0f};
        const SimMath::Vec2 charCenter = {
            data[index].pos.x + data[index].size.x * 0.5f,
            data[index].pos.y + data[index].size.y * 0.5f};

        const auto TryHitSpike = [&](ActionState spikeAction, bool isServeSpike) -> bool {
            if (index >= ChunkConfig::CHARACTER_PER_MATCH || ball == nullptr)
                return false;

            const SimMath::Vec2 shoulderOrigin = {
                data[index].pos.x + data[index].size.x * 0.5f,
                data[index].pos.y + data[index].size.y * (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE)};
            if (IsReachBlockedByNet(shoulderOrigin, ballCenter, entityTeam))
                return false;

            const TrajectoryData rawMatrix =
                TrajectoryConfig::GetRawFromMatrix(detectTemp.distancePercent, detectTemp.angle);
            if (rawMatrix.a == 0.0f && rawMatrix.v0 == 0.0f)
                return false;

            SpikeShotConfig shotCfg = TrajectoryConfig::GetSpikeShotConfig(spikeAction, characterAtk);
            if (isServeSpike)
            {
                shotCfg.apexRatio *= TrajectoryConfig::SERVE_SPIKE_APEX_FACTOR;
                shotCfg.slopeRatio *= TrajectoryConfig::SERVE_SPIKE_SLOPE_FACTOR;
            }

            const BallTrajectoryComponent resolved =
                BuildSpikeTrajectory(rawMatrix, shotCfg, characterAtk, ball->position, direction);
            ApplyBallHitTrajectory(spikeAction, resolved, _componentStorage);
            lastEvent = spikeAction;
            return true;
        };

        // ===================== SPIKE =====================
        if (intent[i].finalIntent == Spike && stateFrame == Alive)
        {
            characterActionEvent           = ActionState::Spike;
            const auto* rallyStateForSpike = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
            const bool isServeSpike        = (rallyStateForSpike != nullptr && rallyStateForSpike->touchCount == 0);
            TryHitSpike(ActionState::Spike, isServeSpike);
        }

        // ===================== BUMP =====================
        if (intent[i].finalIntent == Bump && stateFrame == Alive)
        {
            auto ballState  = _componentStorage->GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto rallyState = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
            if (rallyState != nullptr && rallyState->touchCount == 0)
            {
                continue;
            }

            auto detection = DetectPlayerBall(
                data, index, 7, SimMath::Size(SystemConfig::HEIGHT_PERCENT_CHANGE, SystemConfig::WIDTH_PERCENT_CHANGE));

            const float baseSpeed   = SystemConfig::BASE_SPEED_STAT;
            const float statSpeed   = _componentStorage->GetEffectiveCharacterSpeedStat(index);
            const float normalSpeed = SPEED * (baseSpeed > 0.0f ? (statSpeed / baseSpeed) : 0.0f);
            MoveCharacterTowardLanding(_intentStorage, _componentStorage, index, ballState->landingX, normalSpeed);

            const float baseDefense = SystemConfig::BASE_DEFENSE_STAT;
            const float statDefense = _componentStorage->GetCharacterDefenseStat(index);
            const float bumpRadius  = SystemConfig::DISTANCE_DETECTION_BUMP * (baseDefense > 0.0f ? (statDefense / baseDefense) : 0.0f);
            const Team lastTouchTeam = (rallyState != nullptr)
                ? GetEntityTeam1(static_cast<Entity>(rallyState->lastTouch))
                : Team::NONE;
            const bool isFriendlySetupBall = (rallyState != nullptr &&
                                              rallyState->touchCount > 0 &&
                                              lastTouchTeam == entityTeam);
            const float maxFriendlyBumpCenterY =
                data[index].pos.y + data[index].size.y * SystemConfig::BUMP_FRIENDLY_MAX_CONTACT_HEIGHT_RATIO;
            const bool withinBumpHeightGate = !isFriendlySetupBall || (ballCenter.y <= maxFriendlyBumpCenterY);

            if (ball != nullptr &&
                withinBumpHeightGate &&
                detection.distancePercent <= bumpRadius &&
                !IsReachBlockedByNet(charCenter, ballCenter, entityTeam))
            {
                bool guardBroken = false;
                if (rallyState != nullptr &&
                    rallyState->touchCount > 0 &&
                    lastTouchTeam != Team::NONE &&
                    lastTouchTeam != entityTeam)
                {
                    const auto* incomingTraj = _componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
                    const float flightSpeedKmh = ComputeIncomingBallFlightSpeedKmh(incomingTraj, ball->position);
                    const float staminaDamage  = (std::fabs(flightSpeedKmh) / SystemConfig::STAMINA_BASE_SPEED_KMH) *
                                                 SystemConfig::STAMINA_BASE_DAMAGE;
                    (void)_componentStorage->ConsumeCharacterStamina(index, staminaDamage);

                    const float postRatio   = _componentStorage->GetCharacterStaminaRatio01(index);
                    const float breakChance = (postRatio >= SystemConfig::STAMINA_GUARD_BREAK_START_RATIO)
                                                  ? 0.0f
                                                  : std::clamp((SystemConfig::STAMINA_GUARD_BREAK_START_RATIO - postRatio) /
                                                                   SystemConfig::STAMINA_GUARD_BREAK_START_RATIO,
                                                               0.0f,
                                                               1.0f);
                    if (postRatio <= 1e-4f)
                    {
                        guardBroken = true;
                    }
                    else if (breakChance > 0.0f)
                    {
                        const float roll01 = static_cast<float>(std::rand() % 10000) / 10000.0f;
                        guardBroken        = (roll01 < breakChance);
                    }
                }

                if (guardBroken)
                {
                    const BallTrajectoryComponent shankResolved =
                        BuildGuardBreakShankTrajectory(ball->position, entityTeam);
                    ApplyBallHitTrajectory(ActionState::Bump, shankResolved, _componentStorage);
                }
                else
                {
                    const TrajectoryData bumpPreset =
                        (index >= ChunkConfig::CHARACTER_PER_MATCH / 2) ? TrajectoryConfig::GetBotClearBump()
                                                                        : TrajectoryConfig::GetBump();
                    const BallTrajectoryComponent resolved = BuildSupportTrajectory(
                        bumpPreset, TrajectoryBoost{1.0f, 1.0f}, DECREASE_C_FOR_BUMP,
                        SystemConfig::BASE_ATTACK_STAT, ball->position, direction);
                    ApplyBallHitTrajectory(ActionState::Bump, resolved, _componentStorage);
                }
                lastEvent = ActionState::Bump;
            }
        }

        // ===================== SLIDE (ACTIVATE 1-STATE COOLDOWN: MOVE PHASE + STAND-UP PHASE) =====================
        if (intent[i].finalIntent == FinalIntent::Slide && stateFrame == Alive)
        {
            auto rallyState = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
            if (rallyState == nullptr || rallyState->touchCount > 0)
            {
                int slideDir = direction;
                if (intent[i].moveX > 1e-4f)
                {
                    slideDir = 1;
                }
                else if (intent[i].moveX < -1e-4f)
                {
                    slideDir = -1;
                }
                else if (ballGamePlay != nullptr && ballGamePlay->landingX > 0.0f)
                {
                    slideDir = (ballGamePlay->landingX >= data[index].pos.x) ? 1 : -1;
                }

                _componentStorage->StartSlide(index, slideDir);
                if (auto* charState = _componentStorage->GetCharacterActionStatePool().get(index))
                {
                    charState->status     = ActionState::Slide;
                    charState->remainTime = SystemConfig::SLIDE_DURATION_MS;
                }
                // Zero normal intent moveX on activation tick so ApplyHorizontalMovement's Slide Phase 1 loop moves cleanly once
                if (auto* mutableIntent = characterIntentPool.get(index))
                {
                    mutableIntent->moveX = 0.0f;
                }
            }
        }

        // ===================== PREPARE / LAUNCH ATTACK SERVE (2-PHASE HOLD BUMP SERVE) =====================
        if (intent[i].finalIntent == FinalIntent::PrepareAttackServe && stateFrame == Reset)
        {
            auto entityTeam = GetEntityTeam1(index);
            if (entityTeam == matchState->servingTeam)
            {
                _componentStorage->SetPreparingAttackServe(true);
                auto* ballTrajectory = _componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
                if (ballTrajectory != nullptr && ball != nullptr)
                {
                    const auto serveCfg    = SystemConfig::GetScaledAttackServeConfig();
                    ballTrajectory->type   = TrajectoryType::Parabolic;
                    const float baseA      = serveCfg.baseA;
                    const float maxA       = serveCfg.maxA;
                    const float baseC      = serveCfg.baseC;
                    const float maxC       = serveCfg.maxC;
                    const float totalSteps = std::max(1.0f, std::fabs(serveCfg.totalStep));
                    const float stepA      = std::fabs(maxA - baseA) / totalSteps;
                    const float stepC      = std::fabs(maxC - baseC) / totalSteps;
                    if (ballTrajectory->a == 0.0f || ballTrajectory->c <= SystemConfig::MIN_Y)
                    {
                        ballTrajectory->a = baseA;
                        ballTrajectory->c = baseC;
                    }
                    if (maxA >= baseA)
                    {
                        ballTrajectory->a = std::clamp(ballTrajectory->a + stepA, baseA, maxA);
                    }
                    else
                    {
                        ballTrajectory->a = std::clamp(ballTrajectory->a - stepA, maxA, baseA);
                    }
                    if (maxC >= baseC)
                    {
                        ballTrajectory->c = std::clamp(std::max(ballTrajectory->c, baseC) + stepC, baseC, maxC);
                    }
                    else
                    {
                        ballTrajectory->c = std::clamp(std::min(ballTrajectory->c, baseC) - stepC, maxC, baseC);
                    }
                    if (ballTrajectory->c < ball->position.y)
                    {
                        ballTrajectory->c = ball->position.y;
                    }
                    ballTrajectory->b = CalculateB(ballTrajectory->a, ballTrajectory->c, ball->position.x,
                                                   ball->position.y, direction, /*isSpike=*/-1);
                    if (ballTrajectory->a < 0.0f && ballTrajectory->c >= SystemConfig::MIN_Y)
                    {
                        const float root = std::sqrt(std::max(0.0f, (SystemConfig::MIN_Y - ballTrajectory->c) / ballTrajectory->a));
                        ballGamePlay->landingX = -ballTrajectory->b + static_cast<float>(direction) * root;
                    }
                    ballTrajectory->speed    = 0.0f;
                    ballGamePlay->stateFrame = BallStateFrame::Reset;
                }
            }
        }
        if (intent[i].finalIntent == FinalIntent::LaunchAttackServe && stateFrame == Reset)
        {
            auto entityTeam = GetEntityTeam1(index);
            if (entityTeam == matchState->servingTeam)
            {
                _componentStorage->SetPreparingAttackServe(false);
                auto* ballTrajectory = _componentStorage->GetBallTrajectoryPool().get(GameConfig::BALL);
                if (ballTrajectory != nullptr && ball != nullptr)
                {
                    const auto serveCfg  = SystemConfig::GetScaledAttackServeConfig();
                    ballTrajectory->type = TrajectoryType::Parabolic;
                    if (ballTrajectory->a == 0.0f || ballTrajectory->c <= SystemConfig::MIN_Y)
                    {
                        ballTrajectory->a = serveCfg.baseA;
                        ballTrajectory->c = serveCfg.baseC;
                    }
                    if (ballTrajectory->c < ball->position.y)
                    {
                        ballTrajectory->c = ball->position.y;
                    }
                    ballTrajectory->b        = CalculateB(ballTrajectory->a, ballTrajectory->c, ball->position.x,
                                                          ball->position.y, direction, /*isSpike=*/-1);
                    ballTrajectory->speed    = static_cast<float>(direction) *
                                               (serveCfg.tossV0 / 100.0f) * 4.0f;
                    ballGamePlay->stateFrame = BallStateFrame::Alive;
                    _componentStorage->SetLastBallAction(ActionState::Bump, BallStateFrame::Alive);
                    UpdateLandingX(_componentStorage);
                    if (auto* rallyState = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH))
                    {
                        rallyState->touchCount = 0;
                        rallyState->lastTouch  = static_cast<Entity>(index);
                    }
                    _componentStorage->RefreshReceiveSpeedBuff();
                    // CRITICAL: Keep rallyState->touchCount == 0 (do NOT set lastEvent or call UpdateRallyTouch)
                    // so the server's mid-air jump spike counts as touch 1!
                }
            }
        }

        // ===================== SET =====================
        if (intent[i].finalIntent == Set && stateFrame == Alive)
        {
            auto rallyState = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
            if (rallyState != nullptr && rallyState->touchCount == 0)
            {
                continue;
            }
            auto detection = DetectPlayerBall(
                data, index, 7, SimMath::Size(SystemConfig::HEIGHT_PERCENT_CHANGE, SystemConfig::WIDTH_PERCENT_CHANGE));

            if (ball != nullptr &&
                detection.distancePercent <= SystemConfig::DISTANCE_DETECTION_SET &&
                !IsReachBlockedByNet(charCenter, ballCenter, entityTeam))
            {
                const BallTrajectoryComponent resolved = BuildSupportTrajectory(
                    TrajectoryConfig::GetSet(), TrajectoryBoost{1.0f, 1.0f}, DECREASE_C_FOR_SET,
                    SystemConfig::BASE_ATTACK_STAT, ball->position, direction);
                ApplyBallHitTrajectory(ActionState::Set, resolved, _componentStorage);
                lastEvent = ActionState::Set;
            }
        }

        // ===================== SERVE =====================
        if (intent[i].finalIntent == Serve)
        {
            if (stateFrame != Reset)
                continue;

            auto entityTeam = GetEntityTeam1(index);
            if (entityTeam != matchState->servingTeam)
                continue;

            if (ball != nullptr)
            {
                if (ballGamePlay->stateFrame == Reset)
                    ballGamePlay->stateFrame = Alive;
                const BallTrajectoryComponent resolved = BuildServeTrajectory(ball->position, direction);
                ApplyBallHitTrajectory(ActionState::Serve, resolved, _componentStorage);
                lastEvent = ActionState::Serve;
            }
        }

        // ===================== SPIKE LIGHT / MEDIUM / STRONG =====================
        // Giữ tách riêng từng Intent: luôn cập nhật characterActionEvent (kể cả khi đánh trượt hoặc bóng chưa Alive),
        // và nếu bóng đang Alive + trong tầm ma trận 5x5 thì giải quỹ đạo qua TryHitSpike:
        if (intent[i].finalIntent == SpikeLight)
        {
            characterActionEvent = ActionState::SpikeLight;
            if (stateFrame == Alive)
            {
                const auto* rallyStateForSpike = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
                const bool isServeSpike        = (rallyStateForSpike != nullptr && rallyStateForSpike->touchCount == 0);
                TryHitSpike(ActionState::SpikeLight, isServeSpike);
            }
        }
        if (intent[i].finalIntent == SpikeMedium)
        {
            characterActionEvent = ActionState::SpikeMedium;
            if (stateFrame == Alive)
            {
                const auto* rallyStateForSpike = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
                const bool isServeSpike        = (rallyStateForSpike != nullptr && rallyStateForSpike->touchCount == 0);
                TryHitSpike(ActionState::SpikeMedium, isServeSpike);
            }
        }
        if (intent[i].finalIntent == SpikeStrong)
        {
            characterActionEvent = ActionState::SpikeStrong;
            if (stateFrame == Alive)
            {
                const auto* rallyStateForSpike = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
                const bool isServeSpike        = (rallyStateForSpike != nullptr && rallyStateForSpike->touchCount == 0);
                TryHitSpike(ActionState::SpikeStrong, isServeSpike);
            }
        }

        // ===================== XỬ LÝ KHI CÓ SỰ KIỆN =====================
        const auto CancelJumpAscentOnStrike = [&](ActionState ev) {
            if (ev == ActionState::Spike || ev == ActionState::SpikeLight ||
                ev == ActionState::SpikeMedium || ev == ActionState::SpikeStrong ||
                ev == ActionState::Serve)
            {
                if (auto* jumpUp = _componentStorage->GetJumpUpFramePool().get(index))
                {
                    // Preserve upward jump momentum (jumpUpTime > 0) so characters with high Jump stat
                    // finish ascending to 100% natural max jump height instead of dropping early at a lower sweet spot;
                    // only cancel remaining apexHangTime when striking while already at the apex.
                    if (jumpUp->jumpUpTime <= 1e-5f)
                    {
                        jumpUp->remainingFrames = 0;
                        jumpUp->apexHangTime    = 0.0f;
                    }
                }
            }
        };

        if (lastEvent != ActionState::None)
        {
            CancelJumpAscentOnStrike(lastEvent);
            LogTrajectoryEvent(logFile, testTrajectory.frame, index, lastEvent, _componentStorage);

            if (ballGamePlay->stateFrame != -1 || (lastEvent != ActionState::Serve && ballGamePlay->stateFrame == 0))
                return;

            auto maxCharacterPerSideCourt = ChunkConfig::CHARACTER_PER_MATCH / 2;
            UpdateRallyTouch(_componentStorage, index, maxCharacterPerSideCourt);
            _componentStorage->RefreshReceiveSpeedBuff();

            ApplyCharacterActionState(_componentStorage, index, lastEvent);
        }
        else if (characterActionEvent != ActionState::None)
        {
            // Nhóm Spike (Spike / SpikeLight / SpikeMedium / SpikeStrong) khi bóng đang Alive
            // nhưng ngoài vùng chạm bóng (Fake Spike / đánh trượt): vẫn cập nhật ActionState + Cooldown,
            // cắt ngay pha bay lên (jumpUpTime = 0) để nhân vật rơi xuống đất,
            // không cập nhật quỹ đạo bóng và không tính chạm bóng (UpdateRallyTouch).
            CancelJumpAscentOnStrike(characterActionEvent);
            ApplyCharacterActionState(_componentStorage, index, characterActionEvent);
        }
    }

    // ===================== ACTIVE SLIDE PHASE 1: TRANSFORMED HITBOX (dataTemp) AABB COLLISION =====================
    // Runs independently of CharacterIntentPool because PlayerInputSystem locks input during Slide cooldown.
    // Anti-double-touch lock: _slideBallConsumed[e] ensures at most ONE ball contact per Slide.
    if (stateFrame == Alive)
    {
        auto* rallyState = _componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
        if (rallyState == nullptr || rallyState->touchCount > 0)
        {
            auto& actionPool = _componentStorage->GetCharacterActionStatePool();
            for (int e = 0; e < ChunkConfig::CHARACTER_PER_MATCH; ++e)
            {
                auto* act = actionPool.get(e);
                if (act == nullptr || act->status != ActionState::Slide)
                    continue;
                if (act->remainTime <= SystemConfig::SLIDE_STANDUP_REMAIN_MS)
                    continue;
                if (_componentStorage->IsSlideBallConsumed(e))
                    continue;

                const float playerWidth  = data[e].size.width;
                const float playerHeight = data[e].size.height;

                ObjectData dataTemp{};
                dataTemp.size.width  = playerHeight;                                         // dataTemp.Width = PlayerHeight
                dataTemp.size.height = playerWidth * SystemConfig::SLIDE_HITBOX_HEIGHT_MULT; // dataTemp.Height = PlayerWidth * 2
                const float centerX  = data[e].pos.x + playerWidth * 0.5f;
                dataTemp.pos.x       = centerX - dataTemp.size.width * 0.5f;
                dataTemp.pos.y       = data[e].pos.y;

                const SimMath::Vec2 slideCenter = {
                    dataTemp.pos.x + dataTemp.size.width * 0.5f,
                    dataTemp.pos.y + dataTemp.size.height * 0.5f};
                const SimMath::Vec2 slideBallCenter = (ball != nullptr)
                    ? SimMath::Vec2{ball->position.x + MatchObjectConfig::BallSize.x * 0.5f,
                                    ball->position.y + MatchObjectConfig::BallSize.y * 0.5f}
                    : SimMath::Vec2{0.0f, 0.0f};
                const Team slideTeam = GetEntityTeam1(static_cast<Entity>(e));

                if (ball != nullptr &&
                    AABBHelper::CheckAABB(dataTemp.pos, dataTemp.size,
                                          data[GameConfig::BALL].pos, data[GameConfig::BALL].size) &&
                    !IsReachBlockedByNet(slideCenter, slideBallCenter, slideTeam))
                {
                    _componentStorage->MarkSlideBallConsumed(e);
                    const int teamDir = (e < ChunkConfig::CHARACTER_PER_MATCH / 2) ? 1 : -1;
                    const BallTrajectoryComponent slideTraj = BuildSupportTrajectory(
                        TrajectoryConfig::GetBump(), TrajectoryBoost{1.0f, 1.0f}, DECREASE_C_FOR_BUMP,
                        SystemConfig::BASE_ATTACK_STAT, ball->position, teamDir);
                    ApplyBallHitTrajectory(ActionState::Slide, slideTraj, _componentStorage);
                    UpdateRallyTouch(_componentStorage, e, ChunkConfig::CHARACTER_PER_MATCH / 2);
                    _componentStorage->RefreshReceiveSpeedBuff();
                    LogTrajectoryEvent(logFile, testTrajectory.frame, e, ActionState::Slide, _componentStorage);
                }
            }
        }
    }
}
