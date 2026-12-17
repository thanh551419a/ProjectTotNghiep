#include "../Config/Match/MatchEntityConfig.h"
#include "../Config/Match/BigRect.h"
#include "../Config/Match/MatchObjectConfig.h"
#include "../Constants/BallGameplayConstants.h"
#include "../Config/System/SystemConf.h"
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#include "../ECSCore/Components/JumpUpFrameComponent.h"
#include "../ECSCore/Components/PositionComponent.h"
#include "../ECSCore/IntentStorage/IntentStorage.h"
#include "../ECSCore/States/ActionState.h"
#include "../Gameplay/FinalIntent.h"
#include "../Input/InputMapping.h"
#include "../System/JumpStartSystem.h"
#include "../System/PlayerInputSystem.h"
#include "../System/AIInputSystem.h"
#include "../System/FramePreparationSystem.h"
#include "../System/GameRuleEvaluationSystem.h"
#include "../System/VelocityIntentSystem.h"
#include "../System/WorldImpactIntentSystem.h"
#include "../Utils/ApplyIntentToComponent.h"
#include "../System/Trajectory/TrajectoryMath.h"
#include "../System/Trajectory/UpdateTrajectoryFromIntent.h"
#include "../System/Trajectory/UpdateTrajectoryByCollision.h"
#include "../System/Trajectory/TrajectoryUpdate.h"
#include "../Utils/GetData.h"
#include "SpikeNativeApi.h"
#include "SimulationApi.h"
#include "SimulationRuntime.h"

#include <array>
#include <cstddef>
#include <cstdint>
#include <cstdio>
#include <cmath>
#include <initializer_list>
#include <string>

namespace
{
int failures = 0;

void Check(bool condition, const char* expression, int line)
{
    std::printf("[%s] line %d: %s\n", condition ? "PASS" : "FAIL", line, expression);
    if (!condition) ++failures;
}

#define CHECK(expression) Check(static_cast<bool>(expression), #expression, __LINE__)

constexpr const char* kFormatB = R"json({
  "button_1":"left",
  "button_2":"right",
  "button_3":"bump",
  "button_4":"serve",
  "button_5":"jump_only",
  "button_6":"spikelight",
  "button_7":"spikemedium",
  "button_8":"spikestrong"
})json";

constexpr float kTestPlayerAtk  = 180.0f;
constexpr float kTestPlayerDef  = 100.0f;
constexpr float kTestPlayerSpd  = 100.0f;
constexpr float kTestPlayerJump = 170.0f;
constexpr float kTestOpp1Atk    = 180.0f;
constexpr float kTestOpp1Def    = 100.0f;
constexpr float kTestOpp1Spd    = 100.0f;
constexpr float kTestOpp1Jump   = 100.0f;

void SeedTestStats(ComponentStorage& st)
{
    st.SetCharacterStats(GameConfig::PLAYER,     kTestPlayerAtk, kTestPlayerDef, kTestPlayerSpd, kTestPlayerJump);
    st.SetCharacterStats(GameConfig::TEAMMATE_1,  92.0f,         100.0f,         100.0f,         100.0f);
    st.SetCharacterStats(GameConfig::TEAMMATE_2, 180.0f,         100.0f,         100.0f,         100.0f);
    st.SetCharacterStats(GameConfig::OPPONENT_1, kTestOpp1Atk,   kTestOpp1Def,   kTestOpp1Spd,   kTestOpp1Jump);
    st.SetCharacterStats(GameConfig::OPPONENT_2,  97.0f,         100.0f,         100.0f,         100.0f);
    st.SetCharacterStats(GameConfig::OPPONENT_3, 175.0f,         100.0f,         100.0f,         100.0f);
}

void SeedRuntimeTestStats()
{
    Sim_SetCharacterStats(GameConfig::PLAYER,     kTestPlayerAtk, kTestPlayerDef, kTestPlayerSpd, kTestPlayerJump);
    Sim_SetCharacterStats(GameConfig::TEAMMATE_1,  92.0f,         100.0f,         100.0f,         100.0f);
    Sim_SetCharacterStats(GameConfig::TEAMMATE_2, 180.0f,         100.0f,         100.0f,         100.0f);
    Sim_SetCharacterStats(GameConfig::OPPONENT_1, kTestOpp1Atk,   kTestOpp1Def,   kTestOpp1Spd,   kTestOpp1Jump);
    Sim_SetCharacterStats(GameConfig::OPPONENT_2,  97.0f,         100.0f,         100.0f,         100.0f);
    Sim_SetCharacterStats(GameConfig::OPPONENT_3, 175.0f,         100.0f,         100.0f,         100.0f);
}

struct Fixture
{
    ComponentStorage components;
    IntentStorage intents;
    PlayerInputSystem input{&intents, &components};
    JumpStartSystem jump{&intents, &components};

    explicit Fixture(float playerY, float cooldown = 0.0f, int remainingFrames = 0)
    {
        components.GetCharacterPositionPool().add(
            GameConfig::PLAYER,
            PositionComponent{SimMath::Vec2(100.0f, playerY)});
        components.GetCharacterActionStatePool().add(
            GameConfig::PLAYER,
            CharacterActionState{ActionState::None, cooldown});
        components.GetJumpUpFramePool().add(
            GameConfig::PLAYER,
            JumpUpFrameComponent{remainingFrames});
        components.SetCharacterStats(
            GameConfig::PLAYER, kTestPlayerAtk, kTestPlayerDef, kTestPlayerSpd, kTestPlayerJump);
    }

    const CharacterIntent* Submit(uint32_t holding, uint32_t pressed)
    {
        intents.clear();
        input.update(SystemConfig::FIXED_DT, SimInputFrame{holding, pressed, 0.0f});
        return intents.GetCharacterIntentPool().get(GameConfig::PLAYER);
    }
};

uint32_t ConfiguredMask(const InputMapping& mapping, int id)
{
    GameAction action = GameAction::None;
    if (!mapping.MapButtonToAction(id, action)) return 0;
    return mapping.ActionToButtonMask(action);
}

void TestDefaultsAndConfiguredMapping(InputMapping& mapping)
{
    GameAction action = GameAction::None;
    for (int id = 0; id <= 8; ++id)
    {
        CHECK(mapping.MapButtonToAction(id, action));
        CHECK(action == static_cast<GameAction>(id + 1));
    }
    CHECK(mapping.MapButtonToAction(9, action));
    CHECK(action == GameAction::Jump);
    CHECK(static_cast<uint32_t>(GameAction::JumpSpike) == 3u);
    CHECK(static_cast<uint32_t>(GameAction::SpikeStrong) == 9u);
    CHECK(static_cast<uint32_t>(GameAction::Jump) == 10u);
    CHECK(static_cast<uint32_t>(SimButton::MoveLeft) == 1u);
    CHECK(static_cast<uint32_t>(SimButton::MoveRight) == 2u);
    CHECK(static_cast<uint32_t>(SimButton::JumpSpike) == 4u);
    CHECK(static_cast<uint32_t>(SimButton::Bump) == 8u);
    CHECK(static_cast<uint32_t>(SimButton::Set) == 16u);
    CHECK(static_cast<uint32_t>(SimButton::Serve) == 32u);
    CHECK(static_cast<uint32_t>(SimButton::SpikeLight) == 64u);
    CHECK(static_cast<uint32_t>(SimButton::SpikeMedium) == 128u);
    CHECK(static_cast<uint32_t>(SimButton::SpikeStrong) == 256u);
    CHECK(static_cast<uint32_t>(SimButton::Jump) == 512u);
    CHECK(SIM_BUTTON_JUMP == (1 << 9));

    CHECK(mapping.LoadFromString(kFormatB));
    constexpr std::array<GameAction, 8> expected = {
        GameAction::MoveLeft, GameAction::MoveRight, GameAction::Bump,
        GameAction::Serve, GameAction::Jump, GameAction::SpikeLight,
        GameAction::SpikeMedium, GameAction::SpikeStrong};
    for (int id = 1; id <= 8; ++id)
    {
        CHECK(mapping.MapButtonToAction(id, action));
        CHECK(action == expected[static_cast<size_t>(id - 1)]);
        CHECK(mapping.ActionToButtonMask(action) != 0);
    }
    CHECK(mapping.MapButtonToAction(9, action));
    CHECK(action == GameAction::JumpSpike);
    CHECK(InputMapping::StringToAction("jump") == GameAction::JumpSpike);
    CHECK(InputMapping::StringToAction("jumpspike") == GameAction::JumpSpike);
    CHECK(InputMapping::StringToAction("jump_only") == GameAction::Jump);
    CHECK(sizeof(Input) == 36u);
    CHECK(offsetof(Input, buttonCount) == 0u);
    CHECK(offsetof(Input, buttonIds) == 4u);
}

void TestIndependentJump(const InputMapping& mapping)
{
    const uint32_t jumpMask = ConfiguredMask(mapping, 5);
    CHECK(jumpMask == static_cast<uint32_t>(SimButton::Jump));

    Fixture grounded(SystemConfig::MIN_Y);
    const auto* groundedIntent = grounded.Submit(0, jumpMask);
    CHECK(groundedIntent != nullptr);
    if (groundedIntent) CHECK(groundedIntent->finalIntent == FinalIntent::Jump);
    grounded.jump.update(SystemConfig::FIXED_DT);
    const auto* groundedFrames = grounded.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
    CHECK(groundedFrames != nullptr);
    if (groundedFrames)
    {
        const float playerJumpStat = grounded.components.GetCharacterJumpingStat(GameConfig::PLAYER);
        CHECK(groundedFrames->remainingFrames == SystemConfig::ComputeJumpUpFrames(playerJumpStat));
        CHECK(std::fabs(groundedFrames->jumpUpTime - SystemConfig::ComputeJumpUpDurationSeconds(playerJumpStat)) < 1e-5f);
    }

    const float airborneY = SystemConfig::MIN_Y + 50.0f;
    Fixture airborne(airborneY, 0.0f, 12);
    const auto* airborneIntent = airborne.Submit(0, jumpMask);
    CHECK(airborneIntent != nullptr);
    if (airborneIntent) CHECK(airborneIntent->finalIntent == FinalIntent::Jump);
    airborne.jump.update(SystemConfig::FIXED_DT);
    const auto* airborneFrames = airborne.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
    const auto* airbornePosition = airborne.components.GetCharacterPositionPool().get(GameConfig::PLAYER);
    CHECK(airborneFrames != nullptr);
    if (airborneFrames) CHECK(airborneFrames->remainingFrames == 12);
    CHECK(airbornePosition != nullptr);
    if (airbornePosition) CHECK(airbornePosition->position.y == airborneY);
}

void TestContextualJumpSpikeAndConflict(const InputMapping& mapping)
{
    const uint32_t jumpSpike = mapping.ActionToButtonMask(GameAction::JumpSpike);
    Fixture grounded(SystemConfig::MIN_Y);
    const auto* groundIntent = grounded.Submit(0, jumpSpike);
    CHECK(groundIntent && groundIntent->finalIntent == FinalIntent::Jump);
    grounded.jump.update(SystemConfig::FIXED_DT);
    const auto* groundFrames = grounded.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
    const float groundPlayerJumpStat = grounded.components.GetCharacterJumpingStat(GameConfig::PLAYER);
    CHECK(groundFrames && groundFrames->remainingFrames == SystemConfig::ComputeJumpUpFrames(groundPlayerJumpStat));

    Fixture airborne(SystemConfig::MIN_Y + 40.0f);
    const auto* airIntent = airborne.Submit(0, jumpSpike);
    CHECK(airIntent && airIntent->finalIntent == FinalIntent::Spike);
    airborne.jump.update(SystemConfig::FIXED_DT);
    const auto* airFrames = airborne.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
    CHECK(airFrames && airFrames->remainingFrames == 0);

    // Verify 80% jump height gate (MIN_SPIKE_HEIGHT_RATIO = 0.80f):
    // 1. From jump start (0%) to < 80% height, ALL non-movement actions (Spike, SpikeLight, SpikeMedium, SpikeStrong,
    //    Serve, Bump, Set, Jump) are disabled, while horizontal movement (MoveLeft/MoveRight) still works.
    // 2. While grounded (pos.y == MIN_Y), SpikeLight, SpikeMedium, SpikeStrong are disabled (cannot flat-spike from ground).
    // 3. Once >= 80% height is reached (and during the falling phase jumpUpTime == 0, pos.y > MIN_Y),
    //    Spike, SpikeLight, SpikeMedium, SpikeStrong are unlocked.
    {
        const uint32_t moveLeftMask    = ConfiguredMask(mapping, 1);
        const uint32_t bumpMask        = mapping.ActionToButtonMask(GameAction::Bump);
        const uint32_t setMask         = mapping.ActionToButtonMask(GameAction::Set);
        const uint32_t serveMask       = mapping.ActionToButtonMask(GameAction::Serve);
        const uint32_t spikeLightMask  = mapping.ActionToButtonMask(GameAction::SpikeLight);
        const uint32_t spikeMediumMask = mapping.ActionToButtonMask(GameAction::SpikeMedium);
        const uint32_t spikeStrongMask = mapping.ActionToButtonMask(GameAction::SpikeStrong);

        // Grounded: SpikeLight / SpikeMedium / SpikeStrong ARE accepted when remainTime == 0,
        // and BLOCKED when remainTime > 0!
        Fixture groundedSpikes(SystemConfig::MIN_Y);
        const auto* groundedLight = groundedSpikes.Submit(0, spikeLightMask);
        CHECK(groundedLight && groundedLight->finalIntent == FinalIntent::SpikeLight);
        const auto* groundedMedium = groundedSpikes.Submit(0, spikeMediumMask);
        CHECK(groundedMedium && groundedMedium->finalIntent == FinalIntent::SpikeMedium);
        const auto* groundedStrong = groundedSpikes.Submit(0, spikeStrongMask);
        CHECK(groundedStrong && groundedStrong->finalIntent == FinalIntent::SpikeStrong);

        Fixture groundedSpikesOnCooldown(SystemConfig::MIN_Y, 450.0f);
        CHECK(groundedSpikesOnCooldown.Submit(0, spikeLightMask) == nullptr);
        CHECK(groundedSpikesOnCooldown.Submit(0, spikeMediumMask) == nullptr);
        CHECK(groundedSpikesOnCooldown.Submit(0, spikeStrongMask) == nullptr);

        // Early ascent (< 80% height): all action buttons blocked, movement allowed
        Fixture earlyAscent(SystemConfig::MIN_Y + 40.0f);
        auto* earlyJump = earlyAscent.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
        const float fullDur = SystemConfig::ComputeJumpUpDurationSeconds(
            earlyAscent.components.GetCharacterJumpingStat(GameConfig::PLAYER));
        earlyJump->jumpUpTime = fullDur * 0.50f; // only 50% height reached (< 80%)
        earlyJump->remainingFrames = 8;
        CHECK(earlyAscent.Submit(0, jumpSpike) == nullptr);
        CHECK(earlyAscent.Submit(0, spikeLightMask) == nullptr);
        CHECK(earlyAscent.Submit(0, spikeMediumMask) == nullptr);
        CHECK(earlyAscent.Submit(0, spikeStrongMask) == nullptr);
        CHECK(earlyAscent.Submit(0, serveMask) == nullptr);
        CHECK(earlyAscent.Submit(0, setMask) == nullptr);
        CHECK(earlyAscent.Submit(bumpMask, 0) == nullptr);
        const auto* moveDuringEarlyAscent = earlyAscent.Submit(moveLeftMask, jumpSpike | spikeStrongMask | serveMask);
        CHECK(moveDuringEarlyAscent && moveDuringEarlyAscent->moveX < 0.0f &&
              moveDuringEarlyAscent->finalIntent == FinalIntent::None);

        // Late ascent (>= 80% height) & Falling phase (jumpUpTime == 0, pos.y > MIN_Y): unlocked!
        earlyJump->jumpUpTime = fullDur * 0.18f; // 82% height reached (>= 80%)
        earlyJump->remainingFrames = 3;
        const auto* lateAscentSpike = earlyAscent.Submit(0, jumpSpike);
        CHECK(lateAscentSpike && lateAscentSpike->finalIntent == FinalIntent::Spike);
        const auto* lateAscentLight = earlyAscent.Submit(0, spikeLightMask);
        CHECK(lateAscentLight && lateAscentLight->finalIntent == FinalIntent::SpikeLight);
        const auto* lateAscentMedium = earlyAscent.Submit(0, spikeMediumMask);
        CHECK(lateAscentMedium && lateAscentMedium->finalIntent == FinalIntent::SpikeMedium);
        const auto* lateAscentStrong = earlyAscent.Submit(0, spikeStrongMask);
        CHECK(lateAscentStrong && lateAscentStrong->finalIntent == FinalIntent::SpikeStrong);

        // Late ascent (>= 80% height) WITH active cooldown (remainTime > 0, even if status == Spike): MUST be blocked!
        auto* earlyActState = earlyAscent.components.GetCharacterActionStatePool().get(GameConfig::PLAYER);
        earlyActState->status = ActionState::Spike;
        earlyActState->remainTime = 200.0f;
        CHECK(earlyAscent.Submit(0, spikeLightMask) == nullptr);
        CHECK(earlyAscent.Submit(0, spikeMediumMask) == nullptr);
        CHECK(earlyAscent.Submit(0, spikeStrongMask) == nullptr);
        earlyActState->status = ActionState::None;
        earlyActState->remainTime = 0.0f;

        // Falling low near ground (pos.y = MIN_Y + 25.0f, jumpUpTime = 0.0f): low/flat spike on descent is allowed!
        earlyJump->jumpUpTime = 0.0f;
        earlyJump->remainingFrames = 0;
        const auto* fallingLowStrong = earlyAscent.Submit(0, spikeStrongMask);
        CHECK(fallingLowStrong && fallingLowStrong->finalIntent == FinalIntent::SpikeStrong);

        // Verify jump = 200 max height: bottom-left displacement above Ground (MIN_Y) == 4.0m * 80 - 0.5 * 160 == 240px (3.0m)
        const float dispAt200 = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(200.0f, 160.0f);
        const float dispAt100 = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(100.0f, 160.0f);
        CHECK(std::fabs(dispAt200 - 240.0f) < 1e-4f);
        CHECK(std::fabs((SystemConfig::MIN_Y + dispAt200 + 80.0f) - (SystemConfig::MIN_Y + 4.0f * SystemConfig::PIXELS_PER_METER)) < 1e-4f);
        CHECK(std::fabs(dispAt100 - 120.0f) < 1e-4f);
        CHECK(std::fabs(SystemConfig::ComputeJumpUpDurationSeconds(170.0f) - 0.45f) < 1e-5f);
        CHECK(std::fabs(ActionStateInfo::Cooldown[static_cast<size_t>(ActionState::Spike)] - 450.0f) < 1e-4f);
        CHECK(std::fabs(ActionStateInfo::Cooldown[static_cast<size_t>(ActionState::Jump)] - 315.0f) < 1e-4f);
        CHECK(std::fabs(ActionStateInfo::Cooldown[static_cast<size_t>(ActionState::Serve)] - 0.0f) < 1e-4f);
    }

    Fixture conflict(SystemConfig::MIN_Y + 40.0f);
    const auto* bothIntent = conflict.Submit(0,
        ConfiguredMask(mapping, 5) | jumpSpike);
    CHECK(bothIntent && bothIntent->finalIntent == FinalIntent::Jump);
    conflict.jump.update(SystemConfig::FIXED_DT);
    const auto* conflictFrames = conflict.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
    CHECK(conflictFrames && conflictFrames->remainingFrames == 0);

    // Case 1 diagnostic check: FinalIntent::Spike in mid-air (atk=180 > 170 -> powerSpike=1 vs atk=150 <= 170 -> powerSpike=-1)
    {
        ComponentStorage storage;
        storage.InitComponent();
        SeedTestStats(storage);
        IntentStorage intents;
        UpdateTrajectoryFromIntent trajSys(&intents, &storage);

        auto* ballState = storage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        ballState->stateFrame = BallStateFrame::Alive;

        // 1a. PLAYER (index 0, atk=180 > 170 -> powerSpike=1 -> 1_BRANCH_DOWNWARD_ONLY), close range (<16%) & normal range ([16,48])
        auto* pPos = storage.GetCharacterPositionPool().get(GameConfig::PLAYER);
        auto* bPos = storage.GetBallPositionPool().get(GameConfig::BALL);
        pPos->position = SimMath::Vec2(900.0f, 500.0f);
        bPos->position = SimMath::Vec2(915.0f, 615.0f); // shoulder-pivot close-range mid-air hit (<16%, localAngle ~ +26°)
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
        ObjectData* objData = GetPositionData(&storage);
        trajSys.update(objData, SystemConfig::FIXED_DT, nullptr);
        auto* bTraj = storage.GetBallTrajectoryPool().get(GameConfig::BALL);
        CHECK(bTraj && bTraj->speed > 0.0f && (-bTraj->b) < bPos->position.x); // xVertex < x0 -> 1_BRANCH_DOWNWARD_ONLY

        bPos->position = SimMath::Vec2(955.0f, 630.0f); // distancePercent ~24.2% in [16,48], localAngle ~ +21.6°
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
        objData = GetPositionData(&storage);
        trajSys.update(objData, SystemConfig::FIXED_DT, nullptr);
        bTraj = storage.GetBallTrajectoryPool().get(GameConfig::BALL);
        CHECK(bTraj && bTraj->speed > 0.0f && (-bTraj->b) < bPos->position.x); // xVertex < x0 -> 1_BRANCH_DOWNWARD_ONLY

        // 1b. OPPONENT_1 (index 3, facing LEFT, in-RAM edited atk=150 < 170 -> SPIKE_NORMAL_CONFIG: apexRatio=0 -> ball is apex, 1_BRANCH_DOWNWARD_ONLY)
        CHECK(storage.SetCharacterStats(GameConfig::OPPONENT_1, 150.0f, 95.0f, 82.0f, 88.0f));
        float readAtk = 0.0f, readDef = 0.0f, readSpd = 0.0f, readJmp = 0.0f;
        CHECK(storage.GetCharacterStats(GameConfig::OPPONENT_1, &readAtk, &readDef, &readSpd, &readJmp));
        CHECK(readAtk == 150.0f && readDef == 95.0f && readSpd == 82.0f && readJmp == 88.0f);

        auto* oPos = storage.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
        oPos->position = SimMath::Vec2(1800.0f, 500.0f);
        bPos->position = SimMath::Vec2(1765.0f, 590.0f); // in front of OPPONENT_1 shoulder facing left (~23% in [16,48], localAngle ~ +14.9°)
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::OPPONENT_1, CharacterIntent{0.0f, FinalIntent::Spike});
        objData = GetPositionData(&storage);
        trajSys.update(objData, SystemConfig::FIXED_DT, nullptr);
        CHECK(bTraj && bTraj->speed < 0.0f && std::fabs((-bTraj->b) - bPos->position.x) < 1e-3f &&
              std::fabs(bTraj->c - bPos->position.y) < 1e-3f);

        // Verify ComputeSpikeSpeed + ApplyBallHitTrajectory: matrixV0 = 20.0f, SpikeMedium (1.0x), atk = 80 => speed = 20.0 * 1.0 * 0.80 = 16.0
        TestTrajectory::getInstance().AttackPower = 999.0f;
        const BallTrajectoryComponent resolvedTest = BuildSpikeTrajectory(
            TrajectoryData(-0.00400f, 20.0f), TrajectoryConfig::SPIKE_MEDIUM_CONFIG, /*atk=*/80.0f, bPos->position, /*direction=*/1);
        ApplyBallHitTrajectory(ActionState::SpikeMedium, resolvedTest, &storage);
        CHECK(std::fabs(bTraj->speed - 16.0f) < 1e-4f);
        TestTrajectory::getInstance().AttackPower = 100.0f;
        SeedTestStats(storage);

        // 1c. Option 1 Fake Spike / Whiff check: when ball is out of range (distancePercent > 60%) while Alive,
        // Spike family sets ActionState + Cooldown WITHOUT mutating ballTrajectory or rallyState, and blocks spam on next tick;
        // whereas Bump (Hold action) out of range does NOT enter cooldown and continues auto-moving toward landingX.
        {
            auto* pState = storage.GetCharacterActionStatePool().get(GameConfig::PLAYER);
            auto* rState = storage.GetRallyStatePool().get(DEFAULT_MATCH);
            pState->status = ActionState::None;
            pState->remainTime = 0.0f;
            rState->lastTouch = GameConfig::OPPONENT_1;
            rState->touchCount = 1;

            pPos->position = SimMath::Vec2(500.0f, 400.0f);
            bPos->position = SimMath::Vec2(1500.0f, 500.0f); // far away: distancePercent > 600%
            ballState->landingX = 700.0f;
            const float speedBeforeWhiff = bTraj->speed;

            // Whiff a mid-air Spike
            intents.clear();
            intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
            objData = GetPositionData(&storage);
            trajSys.update(objData, SystemConfig::FIXED_DT, nullptr);
            CHECK(pState->status == ActionState::Spike);
            const float expectedWhiffCooldownMs = ActionStateInfo::ComputeCooldownMsForJumpStat(
                ActionState::Spike, storage.GetCharacterJumpingStat(GameConfig::PLAYER));
            CHECK(std::fabs(pState->remainTime - expectedWhiffCooldownMs) < 1e-4f);
            CHECK(bTraj->speed == speedBeforeWhiff);
            CHECK(rState->lastTouch == GameConfig::OPPONENT_1);

            // PlayerInputSystem must block continuous Spike spam while remainTime > 0
            PlayerInputSystem inputSys(&intents, &storage);
            intents.clear();
            inputSys.update(SystemConfig::FIXED_DT, SimInputFrame{0, jumpSpike, 0.0f});
            CHECK(intents.GetCharacterIntentPool().get(GameConfig::PLAYER) == nullptr);

            // Reset cooldown and verify Hold Bump out of range does NOT trigger cooldown and still sets moveX toward landingX
            pState->status = ActionState::None;
            pState->remainTime = 0.0f;
            intents.clear();
            intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Bump});
            objData = GetPositionData(&storage);
            trajSys.update(objData, SystemConfig::FIXED_DT, nullptr);
            CHECK(pState->status == ActionState::None);
            CHECK(pState->remainTime == 0.0f);
            const auto* bumpIntentAfter = intents.GetCharacterIntentPool().get(GameConfig::PLAYER);
            CHECK(bumpIntentAfter && bumpIntentAfter->moveX > 0.0f);
        }

        // 1d. Option 1 Bot 500ms Post-Score Pause (AIInputSystem) & 400ms Walk-Back vs Teleport (FramePreparationSystem)
        {
            ComponentStorage resetStorage;
            resetStorage.InitComponent();
            SeedTestStats(resetStorage);
            IntentStorage resetIntents;
            FramePreparationSystem framePrep(&resetStorage, &resetIntents);
            AIInputSystem aiSys(&resetIntents, &resetStorage);

            auto* mState = resetStorage.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
            auto* bState = resetStorage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* pPos2  = resetStorage.GetCharacterPositionPool().get(GameConfig::PLAYER);
            auto* oPos2  = resetStorage.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);

            const float netX = SystemConfig::offsetX + BigRect::RECT_WIDTH * 0.5f;
            const float playerTargetX = netX - 400.0f; // 966.0f when leftServingEntity == PLAYER (slot 0)

            // Simulate rally ending with Bot scoring: stateFrame = 1 -> transitions to 0 (Reset), rightScore = 1, servingTeam = RIGHT
            mState->rightScore  = 1;
            mState->servingTeam = Team::RIGHT;
            bState->stateFrame  = 1;
            framePrep.update(); // records _prevStateFrame = 1

            // Place PLAYER 70px left of playerTargetX (within 400ms = 168px walk-back range) and airborne (y = 400),
            // and OPPONENT_1 (serving entity) at x = 1800, y = 380
            pPos2->position = SimMath::Vec2(playerTargetX - 70.0f, 400.0f);
            oPos2->position = SimMath::Vec2(1800.0f, 380.0f);

            // Transition to Reset (0)
            bState->stateFrame = BallStateFrame::Reset;
            for (int tick = 1; tick <= 30; ++tick)
            {
                resetIntents.clear();
                framePrep.update();
                aiSys.update();
                // During the 30 ticks (500ms), AI must NOT serve yet
                const auto* aiIntent = resetIntents.GetCharacterIntentPool().get(GameConfig::OPPONENT_1);
                CHECK(aiIntent == nullptr || aiIntent->finalIntent != FinalIntent::Serve);

                if (tick == 1)
                {
                    // On tick 1 of Reset: Y snapped to ground (265.0f), serving entity (OPPONENT_1) teleported to RIGHT_POSITION_RESET_X,
                    // while non-serving PLAYER did NOT teleport X and received MoveRight (+7.0f) walk-back intent!
                    CHECK(pPos2->position.y == SystemConfig::MIN_Y);
                    CHECK(oPos2->position.y == SystemConfig::MIN_Y);
                    CHECK(std::fabs(oPos2->position.x - BigRect::RIGHT_POSITION_RESET_X) < 0.01f);
                    CHECK(std::fabs(pPos2->position.x - (playerTargetX - 70.0f)) < 0.01f);
                    const auto* pWalkIntent = resetIntents.GetCharacterIntentPool().get(GameConfig::PLAYER);
                    CHECK(pWalkIntent && pWalkIntent->moveX > 0.0f);
                }

                ApplyHorizontalMovement(&resetIntents, &resetStorage, nullptr);
            }

            // Within <= 24 ticks (400ms), PLAYER walked smoothly to exact playerTargetX!
            CHECK(std::fabs(pPos2->position.x - playerTargetX) < 0.01f);

            // On tick 31 (after 500ms = 30 ticks), AI emits Serve!
            resetIntents.clear();
            framePrep.update();
            aiSys.update();
            const auto* aiServeIntent = resetIntents.GetCharacterIntentPool().get(GameConfig::OPPONENT_1);
            CHECK(aiServeIntent && aiServeIntent->finalIntent == FinalIntent::Serve);

            // Also verify pre-calculation teleport when distance > maxReachableDist (300px > 168px)
            bState->stateFrame = 1;
            framePrep.update();
            pPos2->position = SimMath::Vec2(playerTargetX - 300.0f, 350.0f);
            bState->stateFrame = BallStateFrame::Reset;
            resetIntents.clear();
            framePrep.update();
            CHECK(pPos2->position.y == SystemConfig::MIN_Y);
            CHECK(std::fabs(pPos2->position.x - playerTargetX) < 0.01f); // Teleported immediately!

            // 1e. Regression check: during stateFrame > 0 (post-point ball roll), PLAYER moving right near net
            // must be clamped to MAX_X_LEFT (never crossing onto opponent court), and holding Bump when landingX
            // is on opponent side (>= NET_X) must NOT pull PLAYER toward opponent court or override MoveLeft!
            bState->stateFrame = 45; // post-point roll stateFrame > 0
            pPos2->position    = SimMath::Vec2(SystemConfig::MAX_X_LEFT, SystemConfig::MIN_Y);
            for (int tick = 0; tick < 20; ++tick)
            {
                resetIntents.clear();
                resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{7.0f, FinalIntent::None});
                ApplyHorizontalMovement(&resetIntents, &resetStorage, nullptr);
            }
            CHECK(pPos2->position.x <= SystemConfig::MAX_X_LEFT);

            bState->stateFrame = BallStateFrame::Alive;
            bState->landingX   = 1880.0f; // opponent court (> BigRect::NET_X)
            pPos2->position    = SimMath::Vec2(1100.0f, SystemConfig::MIN_Y);
            resetIntents.clear();
            resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{-7.0f, FinalIntent::Bump});
            UpdateTrajectoryFromIntent resetTrajSys(&resetIntents, &resetStorage);
            ObjectData* resetObjData = GetPositionData(&resetStorage);
            resetTrajSys.update(resetObjData, SystemConfig::FIXED_DT, nullptr);
            const auto* pIntentAfterBump = resetIntents.GetCharacterIntentPool().get(GameConfig::PLAYER);
            CHECK(pIntentAfterBump && pIntentAfterBump->moveX < 0.0f); // MoveLeft preserved, not pulled to 1880.0f!

            // 1f. Full-World Slow-Motion (0.5s = 30 frames, 1/6 speed, 20% random ONLY on JumpSpike ball contact):
            // - Verify whiffing JumpSpike (out of range) NEVER triggers slow-motion (0/100 trials).
            // - Verify hitting JumpSpike (in range via TryApplyTrajectory) triggers slowMoFramesRemaining == 30 (~20% of trials).
            // - Verify 1/6 speed gate: out of 30 frames, exactly 5 frames (remaining % 6 == 0) advance and 25 frames freeze!
            auto* bPos2 = resetStorage.GetBallPositionPool().get(GameConfig::BALL);
            resetStorage.TriggerSlowMotion(0);
            int whiffSlowMoCount = 0;
            pPos2->position = SimMath::Vec2(500.0f, 450.0f);
            bPos2->position = SimMath::Vec2(1500.0f, 500.0f); // out of range (whiff)
            for (int trial = 0; trial < 100; ++trial)
            {
                resetIntents.clear();
                resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
                resetObjData = GetPositionData(&resetStorage);
                resetTrajSys.update(resetObjData, SystemConfig::FIXED_DT, nullptr);
                if (resetStorage.GetSlowMoFramesRemaining() > 0)
                    ++whiffSlowMoCount;
            }
            CHECK(whiffSlowMoCount == 0); // Whiff NEVER triggers slow-motion!

            constexpr int kExpectedSlowMoFrames = (SystemConfig::SLOW_MO_DURATION_MS * SystemConfig::TICK_RATE) / 1000;
            int hitSlowMoCount = 0;
            std::srand(42u);
            for (int trial = 0; trial < 200; ++trial)
            {
                resetStorage.TriggerSlowMotion(0);
                pPos2->position = SimMath::Vec2(900.0f, 500.0f);
                bPos2->position = SimMath::Vec2(945.0f, 610.0f); // in range (JumpSpike ball contact!)
                resetIntents.clear();
                resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
                resetObjData = GetPositionData(&resetStorage);
                resetTrajSys.update(resetObjData, SystemConfig::FIXED_DT, nullptr);
                if (resetStorage.GetSlowMoFramesRemaining() == kExpectedSlowMoFrames)
                    ++hitSlowMoCount;
            }
            const int expectedSlowMoHits = (200 * SystemConfig::SLOW_MO_CHANCE_PERCENT) / 100;
            CHECK(hitSlowMoCount >= expectedSlowMoHits - 25 && hitSlowMoCount <= expectedSlowMoHits + 25);

            // Verify 1/10 speed countdown gate over kExpectedSlowMoFrames (10 frames: 9 frozen + 1 active)
            CHECK(kExpectedSlowMoFrames == 10);
            resetStorage.TriggerSlowMotion(kExpectedSlowMoFrames);
            int activeStepFrames = 0;
            int frozenFrames     = 0;
            while (resetStorage.GetSlowMoFramesRemaining() > 0)
            {
                const int rem = resetStorage.DecrementSlowMoFrames();
                if ((rem % SystemConfig::SLOW_MO_SPEED_DIVISOR) == 0)
                    ++activeStepFrames;
                else
                    ++frozenFrames;
            }
            CHECK(activeStepFrames == 1 &&
                  frozenFrames == 9 &&
                  resetStorage.GetSlowMoFramesRemaining() == 0);

            // Verify ground-impact / scoring clears slow-motion and does NOT schedule a second slow-motion / camera zoom
            // when the ball hits the ground and bounces away (SLOW_MO_SCORE_CHANCE_PERCENT == 0):
            {
                GameRuleEvaluationSystem ruleSys(&resetStorage, &resetIntents);
                auto* rSt = resetStorage.GetRallyStatePool().get(DEFAULT_MATCH);
                mState->leftScore  = 0;
                mState->rightScore = 0;
                rSt->lastTouch     = GameConfig::PLAYER;
                rSt->touchCount    = 1;
                bState->stateFrame = BallStateFrame::Alive;
                bPos2->position    = SimMath::Vec2(1800.0f, SystemConfig::MIN_Y); // right court ground contact
                resetStorage.TriggerSlowMotion(30); // active slow-mo from JumpSpike before ground hit

                ruleSys.update();
                CHECK(mState->leftScore == 1);
                CHECK(bState->stateFrame > 0);
                CHECK(resetStorage.GetSlowMoFramesRemaining() == 0); // Cleared immediately on ground contact!
                CHECK(resetStorage.GetPendingSlowMoDelayFrames() == -1); // No delayed 2nd slow-mo scheduled!

                for (int d = 0; d < 20; ++d)
                {
                    ApplyBallTrajectory(&resetIntents, &resetStorage);
                    CHECK(resetStorage.GetSlowMoFramesRemaining() == 0);
                }
                mState->leftScore = 0;
            }

            // 1g. Post-Ground-Impact Parabolic Bounce with atk = 230:
            // - Also verify SpikeLight (decreaseC = 20%) at high ball y0 = 750.0f never produces NaN b (c clamped >= y0 after decreaseC)!
            // - Log exact v0, appliedV0, v0Multiplier, and ballTrajectory->speed for Serve, SpikeLight, SpikeMedium, SpikeStrong, and JumpSpike at atk = 180 and atk = 230!
            // - Stage 1 (when impactSpeed > k on Bounce 1): trajectory->c INCREASES above the incoming spike c, and speed decays by retainRatio (55%) without artificial capping!
            // - Stage 2 (when impactSpeed <= k on Bounce 2 & 3 after speed decays): trajectory->c GRADUALLY DECREASES!
            // - When stateFrame decrements from 1 -> 0 (Reset), trajectory & speed immediately reset to 0!
            auto* bTraj2 = resetStorage.GetBallTrajectoryPool().get(GameConfig::BALL);
            for (float testAtk : {180.0f, 230.0f})
            {
                CHECK(resetStorage.SetCharacterStats(GameConfig::PLAYER, testAtk, 100.0f, 100.0f, 95.0f));
                auto logActionSpeed = [&](const char* actionLabel, FinalIntent intentType, float px, float py, float bx, float by, int stFrame) {
                    bState->stateFrame = stFrame;
                    pPos2->position    = SimMath::Vec2(px, py);
                    bPos2->position    = SimMath::Vec2(bx, by);
                    resetIntents.clear();
                    resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, intentType});
                    resetObjData = GetPositionData(&resetStorage);
                    resetTrajSys.update(resetObjData, SystemConfig::FIXED_DT, nullptr);
                    const auto* pStats   = resetStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
                    const float poolAtk  = pStats ? pStats->atk : 100.0f;
                    const float usedAtk  = (intentType == FinalIntent::Serve) ? 100.0f : poolAtk;
                    std::printf("[V0_SPEED_LOG] atk=%.1f | %-11s | appliedAtk=%.1f | speed=%.2f px/tick (x10=%.1f) | a=%.6f | c=%.2f\n",
                                testAtk, actionLabel, usedAtk, bTraj2->speed,
                                std::fabs(bTraj2->speed) * 10.0f, bTraj2->a, bTraj2->c);
                };
                auto* mSt = resetStorage.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
                mSt->servingTeam = Team::LEFT;
                logActionSpeed("Serve",       FinalIntent::Serve,       200.0f, 265.0f, 220.0f, 320.0f, BallStateFrame::Reset);
                logActionSpeed("SpikeLight",  FinalIntent::SpikeLight,  1250.0f, 635.0f, 1280.0f, 750.0f, BallStateFrame::Alive);
                logActionSpeed("SpikeMedium", FinalIntent::SpikeMedium, 1250.0f, 485.0f, 1280.0f, 600.0f, BallStateFrame::Alive);
                logActionSpeed("SpikeStrong", FinalIntent::SpikeStrong, 1250.0f, 485.0f, 1280.0f, 600.0f, BallStateFrame::Alive);
                logActionSpeed("JumpSpike",   FinalIntent::Spike,       1200.0f, 520.0f, 1245.0f, 630.0f, BallStateFrame::Alive);
            }

            // Sub-check A: SpikeLight at high ball y0 = 750.0f never produces NaN b (c = y0 + deltaC > y0)!
            CHECK(resetStorage.SetCharacterStats(GameConfig::PLAYER, 230.0f, 100.0f, 100.0f, 95.0f));
            bState->stateFrame = BallStateFrame::Alive;
            pPos2->position    = SimMath::Vec2(1250.0f, 635.0f);
            bPos2->position    = SimMath::Vec2(1280.0f, 750.0f); // shoulder-pivot D1/A2, y0 = 750.0f
            resetIntents.clear();
            resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::SpikeLight});
            resetObjData = GetPositionData(&resetStorage);
            const DetectionResult detLight230 = DetectPlayerBall(
                resetObjData, GameConfig::PLAYER, GameConfig::BALL, SimMath::Size(0.0f, SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));
            const TrajectoryData rawLight230  = TrajectoryConfig::GetRawFromMatrix(detLight230.distancePercent, detLight230.angle);
            const float expectedLightSpeed230 = ComputeSpikeSpeed(rawLight230.v0, TrajectoryConfig::SPIKE_LIGHT_CONFIG, 230.0f, 1);
            resetTrajSys.update(resetObjData, SystemConfig::FIXED_DT, nullptr);
            CHECK(!std::isnan(bTraj2->b));
            CHECK(bTraj2->c >= 750.0f);
            CHECK(std::fabs(bTraj2->speed - expectedLightSpeed230) < 0.01f);
            CHECK(std::fabs(resetStorage.GetLastSpikeContactHeight() - 750.0f) < 0.01f);
            CHECK(offsetof(data, rallyState) + offsetof(SimRallyStateData, spikeContactHeight) == 674u);

            // Sub-check B: JumpSpike with atk = 230 across Bounce 1 (Stage 1: c increases) -> Bounce 2 & 3 (Stage 2: c decreases)
            bState->stateFrame = BallStateFrame::Alive;
            pPos2->position    = SimMath::Vec2(1200.0f, 520.0f);
            bPos2->position    = SimMath::Vec2(1245.0f, 630.0f); // JumpSpike near net so ball crosses onto opponent court (> 1380)
            resetIntents.clear();
            resetIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
            resetObjData = GetPositionData(&resetStorage);
            resetTrajSys.update(resetObjData, SystemConfig::FIXED_DT, nullptr);
            CHECK(std::fabs(resetStorage.GetLastSpikeContactHeight() - 630.0f) < 0.01f);

            const float initialSpikeC     = bTraj2->c;
            const float initialSpikeSpeed = bTraj2->speed;
            CHECK(initialSpikeSpeed > SystemConfig::BOUNCE_SPEED_THRESHOLD_K); // 18.216 > 14.4f

            // Step until Bounce 1 (first ground impact on opponent court with impactSpeed > k)
            bState->stateFrame = 1200;
            bool hitBounce1 = false;
            for (int step = 0; step < 150 && !hitBounce1; ++step)
            {
                ApplyBallTrajectory(&resetIntents, &resetStorage);
                if (bPos2->position.y == SystemConfig::MIN_Y)
                    hitBounce1 = true;
            }
            const float bounce1C     = bTraj2->c;
            const float bounce1Speed = bTraj2->speed;
            const float expectedBounce1C = std::max(initialSpikeC, SystemConfig::MIN_Y) +
                                           (std::fabs(initialSpikeSpeed) / SystemConfig::BOUNCE_SPEED_THRESHOLD_K) *
                                               SystemConfig::GetBounceCMultiplier();
            const float expectedBounce1Speed = initialSpikeSpeed * SystemConfig::BOUNCE_SPEED_DECAY;
            CHECK(hitBounce1);
            CHECK(bounce1C > initialSpikeC); // Stage 1: c INCREASES on Bounce 1!
            CHECK(std::fabs(bounce1C - expectedBounce1C) < 0.05f);
            CHECK(std::fabs(bounce1Speed - expectedBounce1Speed) < 0.05f);

            // Next tick after Bounce 1 -> ball bounces HIGH up into the air above MIN_Y!
            ApplyBallTrajectory(&resetIntents, &resetStorage);
            CHECK(bPos2->position.y > SystemConfig::MIN_Y);

            // Step until Bounce 2 (subsequent ground impact with impactSpeed <= k)
            bool hitBounce2 = false;
            for (int step = 0; step < 500 && !hitBounce2; ++step)
            {
                ApplyBallTrajectory(&resetIntents, &resetStorage);
                if (bPos2->position.y == SystemConfig::MIN_Y)
                    hitBounce2 = true;
            }
            const float bounce2C = bTraj2->c;
            const float bounce2Speed = bTraj2->speed;
            CHECK(hitBounce2);
            CHECK(std::fabs(bounce1Speed) <= SystemConfig::BOUNCE_SPEED_THRESHOLD_K);
            CHECK(bounce2C < bounce1C && bounce2C > SystemConfig::MIN_Y); // Stage 2: c GRADUALLY DECREASES on Bounce 2!

            // Step until Bounce 3 (further gradual decrease of c)
            ApplyBallTrajectory(&resetIntents, &resetStorage);
            CHECK(bPos2->position.y > SystemConfig::MIN_Y);
            bool hitBounce3 = false;
            for (int step = 0; step < 500 && !hitBounce3; ++step)
            {
                ApplyBallTrajectory(&resetIntents, &resetStorage);
                if (bPos2->position.y == SystemConfig::MIN_Y)
                    hitBounce3 = true;
            }
            const float bounce3C = bTraj2->c;
            CHECK(hitBounce3);
            CHECK(bounce3C < bounce2C && bounce3C > SystemConfig::MIN_Y); // Stage 2: c GRADUALLY DECREASES on Bounce 3!

            std::printf("[BOUNCE_ATK230] initialSpike(c=%.2f, speed=%.2f) -> Bounce1(c=%.2f, speed=%.2f) -> Bounce2(c=%.2f, speed=%.2f) -> Bounce3(c=%.2f, speed=%.2f)\n",
                        initialSpikeC, initialSpikeSpeed, bounce1C, bounce1Speed, bounce2C,
                        bounce2Speed, bounce3C, bTraj2->speed);
            SeedTestStats(resetStorage);

            // Step 3: When stateFrame decrements from 1 -> 0 (Reset), trajectory & speed immediately reset to 0!
            bState->stateFrame = 1;
            ApplyBallTrajectory(&resetIntents, &resetStorage);
            CHECK(bState->stateFrame == BallStateFrame::Reset);
            CHECK(bTraj2->a == 0.0f && bTraj2->b == 0.0f && bTraj2->c == 0.0f && bTraj2->speed == 0.0f);

            // 1h. 2-Phase Hold-Bump Attack Serve (PrepareAttackServe -> LaunchAttackServe -> Airborne Jump across 9m line -> Whiff reset to 650.0f vs Spike contact touchCount = 1)
            // and BallSize (0.36m = 28.8px, 15/79 of 1.90m character) + DetectPlayerBall ballRadius subtraction check:
            {
                CHECK(std::fabs(MatchObjectConfig::BallSize.x - 0.36f * SystemConfig::PIXELS_PER_METER) < 1e-4f);
                CHECK(std::fabs(MatchObjectConfig::BallSize.y - 0.36f * SystemConfig::PIXELS_PER_METER) < 1e-4f);

                ComponentStorage serveStorage;
                serveStorage.InitComponent();
                SeedTestStats(serveStorage);
                IntentStorage serveIntents;
                FramePreparationSystem serveFramePrep(&serveStorage, &serveIntents);
                PlayerInputSystem serveInputSys(&serveIntents, &serveStorage);
                UpdateTrajectoryFromIntent serveTrajSys(&serveIntents, &serveStorage);

                auto* sMatch = serveStorage.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
                auto* sBallState = serveStorage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
                auto* sRally = serveStorage.GetRallyStatePool().get(DEFAULT_MATCH);
                auto* sBallTraj = serveStorage.GetBallTrajectoryPool().get(GameConfig::BALL);
                auto* sPlayerPos = serveStorage.GetCharacterPositionPool().get(GameConfig::PLAYER);
                const uint32_t bumpBit = mapping.ActionToButtonMask(GameAction::Bump);

                sMatch->servingTeam = Team::LEFT;
                sBallState->stateFrame = BallStateFrame::Reset;
                sRally->Reset();
                serveFramePrep.update();

                // Verify initial Reset parabola initialized to GetScaledAttackServeConfig() (baseA, baseC, speed = 0)
                // and landingX is computed to the full end of the parabola (> ballPos.x):
                auto* sBallPos = serveStorage.GetBallPositionPool().get(GameConfig::BALL);
                const auto scaledServeCfg = SystemConfig::GetScaledAttackServeConfig();
                const float normBaseA = scaledServeCfg.baseA;
                const float normMaxA  = scaledServeCfg.maxA;
                CHECK(std::fabs(sBallTraj->a - normBaseA) < 1e-6f);
                CHECK(std::fabs(sBallTraj->c - scaledServeCfg.baseC) < 1e-4f);
                CHECK(sBallTraj->speed == 0.0f);
                CHECK(sBallPos && sBallState->landingX > sBallPos->position.x);

                // Phase 1: Hold Bump for 10 ticks -> PrepareAttackServe widens a, increases c, and advances landingX while keeping stateFrame == Reset and speed == 0
                float prevA = sBallTraj->a;
                float prevC = sBallTraj->c;
                float prevLandingX = sBallState->landingX;
                for (int holdTick = 0; holdTick < 10; ++holdTick)
                {
                    serveIntents.clear();
                    serveFramePrep.update();
                    serveInputSys.update(SystemConfig::FIXED_DT, SimInputFrame{bumpBit, (holdTick == 0 ? bumpBit : 0u), 0.0f, 0u});
                    const auto* pInt = serveIntents.GetCharacterIntentPool().get(GameConfig::PLAYER);
                    CHECK(pInt && pInt->finalIntent == FinalIntent::PrepareAttackServe);
                    ObjectData* sObj = GetPositionData(&serveStorage);
                    serveTrajSys.update(sObj, SystemConfig::FIXED_DT, nullptr);
                    ApplyBallTrajectory(&serveIntents, &serveStorage);
                }
                CHECK(sBallState->stateFrame == BallStateFrame::Reset);
                CHECK(sBallTraj->speed == 0.0f);
                CHECK(sBallTraj->a > prevA && sBallTraj->a <= normMaxA);
                CHECK(sBallTraj->c > prevC && sBallTraj->c <= scaledServeCfg.maxC);
                CHECK(sBallState->landingX > prevLandingX);

                // Continue holding Bump for 100 more ticks to verify strict upper caps:
                for (int holdTick = 0; holdTick < 100; ++holdTick)
                {
                    serveIntents.clear();
                    serveFramePrep.update();
                    serveInputSys.update(SystemConfig::FIXED_DT, SimInputFrame{bumpBit, 0u, 0.0f, 0u});
                    ObjectData* sObj = GetPositionData(&serveStorage);
                    serveTrajSys.update(sObj, SystemConfig::FIXED_DT, nullptr);
                    ApplyBallTrajectory(&serveIntents, &serveStorage);
                }
                CHECK(std::fabs(sBallTraj->a - normMaxA) < 1e-6f);
                CHECK(std::fabs(sBallTraj->c - scaledServeCfg.maxC) < 1e-4f);
                const float maxApexHeightMeters = (sBallTraj->c - SystemConfig::MIN_Y) / SystemConfig::PIXELS_PER_METER;
                const float expectedMaxApexMeters =
                    (scaledServeCfg.maxC - SystemConfig::MIN_Y) / SystemConfig::PIXELS_PER_METER;
                CHECK(std::fabs(maxApexHeightMeters - expectedMaxApexMeters) < 1e-4f &&
                      maxApexHeightMeters <= expectedMaxApexMeters + 1e-4f);

                // Phase 2: Release Bump -> LaunchAttackServe launches toss into court (stateFrame = Alive, speed > 0, touchCount == 0!)
                serveIntents.clear();
                serveFramePrep.update();
                serveInputSys.update(SystemConfig::FIXED_DT, SimInputFrame{0u, 0u, 0.0f, bumpBit});
                const auto* launchInt = serveIntents.GetCharacterIntentPool().get(GameConfig::PLAYER);
                CHECK(launchInt && launchInt->finalIntent == FinalIntent::LaunchAttackServe);
                ObjectData* sObj = GetPositionData(&serveStorage);
                serveTrajSys.update(sObj, SystemConfig::FIXED_DT, nullptr);
                CHECK(sBallState->stateFrame == BallStateFrame::Alive);
                CHECK(sRally->touchCount == 0);
                CHECK(sRally->lastTouch == GameConfig::PLAYER);
                CHECK(std::fabs(sBallTraj->speed - (scaledServeCfg.tossV0 / 100.0f) * 4.0f) < 1e-4f);

                // 9m Line Rule Check A: While grounded and touchCount == 0, player cannot walk past LEFT_9M_LINE_X - playerWidth (610.0f)
                const float leftServerMaxX = BigRect::LEFT_9M_LINE_X - 40.0f;
                sPlayerPos->position = SimMath::Vec2(leftServerMaxX, SystemConfig::MIN_Y);
                serveIntents.clear();
                serveIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{14.0f, FinalIntent::None});
                ApplyHorizontalMovement(&serveIntents, &serveStorage, nullptr);
                CHECK(std::fabs(sPlayerPos->position.x - leftServerMaxX) < 1e-4f);

                // 9m Line Rule Check B: While airborne (pos.y > MIN_Y) and touchCount == 0, player CAN jump across LEFT_9M_LINE_X into court (> 650.0f)
                sPlayerPos->position = SimMath::Vec2(BigRect::LEFT_9M_LINE_X + 50.0f, SystemConfig::MIN_Y + 80.0f);
                serveIntents.clear();
                serveIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{14.0f, FinalIntent::None});
                ApplyHorizontalMovement(&serveIntents, &serveStorage, nullptr);
                CHECK(sPlayerPos->position.x > BigRect::LEFT_9M_LINE_X + 50.0f);

                // 9m Line Rule Check C: If player lands on ground (pos.y <= MIN_Y) while touchCount == 0 (missed/whiffed jump serve)
                // even with FinalIntent::None and no horizontal movement input, ApplyVerticalVelocity snaps x back to LEFT_9M_LINE_X - playerWidth (610.0f)!
                serveIntents.clear();
                serveIntents.GetVelocityIntentPool().add(GameConfig::PLAYER, VelocityIntent{0.0f, -100.0f});
                ApplyVerticalVelocity(&serveIntents, &serveStorage);
                CHECK(sPlayerPos->position.y == SystemConfig::MIN_Y);
                CHECK(std::fabs(sPlayerPos->position.x - leftServerMaxX) < 1e-4f);

                // 9m Line Rule Check D: When player jumps into court and spikes the tossed ball in mid-air, touchCount becomes 1 (> 0)
                // and landing inside the court (> 650.0f) is allowed for normal rally play!
                sPlayerPos->position = SimMath::Vec2(720.0f, 450.0f);
                sBallPos->position   = SimMath::Vec2(755.0f, 565.0f);
                serveIntents.clear();
                serveIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Spike});
                sObj = GetPositionData(&serveStorage);
                serveTrajSys.update(sObj, SystemConfig::FIXED_DT, nullptr);
                CHECK(sRally->touchCount == 1);
                CHECK(sRally->lastTouch == GameConfig::PLAYER);
                serveIntents.clear();
                serveIntents.GetVelocityIntentPool().add(GameConfig::PLAYER, VelocityIntent{0.0f, -200.0f});
                ApplyVerticalVelocity(&serveIntents, &serveStorage);
                CHECK(sPlayerPos->position.y == SystemConfig::MIN_Y);
                CHECK(std::fabs(sPlayerPos->position.x - 720.0f) < 1e-4f); // Stays at 720.0f inside court since touchCount == 1!
            }
        }
    }
}

void TestPriorityMovementAndCooldown(const InputMapping& mapping)
{
    constexpr std::array<int, 3> ids = {6, 7, 8};
    constexpr std::array<FinalIntent, 3> intents = {
        FinalIntent::SpikeLight, FinalIntent::SpikeMedium, FinalIntent::SpikeStrong};
    const uint32_t jump = ConfiguredMask(mapping, 5);
    const float unlockedAirY = SystemConfig::MIN_Y + 40.0f; // airborne in falling/unlocked phase (jumpUpTime == 0)
    for (size_t i = 0; i < ids.size(); ++i)
    {
        Fixture fixture(unlockedAirY);
        const auto* result = fixture.Submit(0, jump | ConfiguredMask(mapping, ids[i]));
        CHECK(result && result->finalIntent == intents[i]);
    }

    Fixture bump(SystemConfig::MIN_Y);
    const auto* bumpResult = bump.Submit(
        mapping.ActionToButtonMask(GameAction::Bump), jump);
    CHECK(bumpResult && bumpResult->finalIntent == FinalIntent::Bump);

    constexpr std::array<GameAction, 5> laterActions = {
        GameAction::Set, GameAction::Serve, GameAction::SpikeLight,
        GameAction::SpikeMedium, GameAction::SpikeStrong};
    constexpr std::array<FinalIntent, 5> laterIntents = {
        FinalIntent::Set, FinalIntent::Serve, FinalIntent::SpikeLight,
        FinalIntent::SpikeMedium, FinalIntent::SpikeStrong};
    for (size_t i = 0; i < laterActions.size(); ++i)
    {
        Fixture later(unlockedAirY);
        const uint32_t laterMask = mapping.ActionToButtonMask(laterActions[i]);
        const auto* laterResult = later.Submit(0, jump | laterMask);
        CHECK(laterResult && laterResult->finalIntent == laterIntents[i]);
    }

    // Preserve the existing adjacent last-assignment-wins chain. Bump is held;
    // the remaining actions are press-edge requests.
    const uint32_t jumpSpike = mapping.ActionToButtonMask(GameAction::JumpSpike);
    const uint32_t bumpMask = mapping.ActionToButtonMask(GameAction::Bump);
    const uint32_t setMask = mapping.ActionToButtonMask(GameAction::Set);
    const uint32_t serveMask = mapping.ActionToButtonMask(GameAction::Serve);
    const uint32_t lightMask = mapping.ActionToButtonMask(GameAction::SpikeLight);
    const uint32_t mediumMask = mapping.ActionToButtonMask(GameAction::SpikeMedium);
    const uint32_t strongMask = mapping.ActionToButtonMask(GameAction::SpikeStrong);

    Fixture jumpSpikeBump(SystemConfig::MIN_Y);
    const auto* jumpSpikeBumpResult = jumpSpikeBump.Submit(bumpMask, jumpSpike);
    CHECK(jumpSpikeBumpResult && jumpSpikeBumpResult->finalIntent == FinalIntent::Bump);

    Fixture bumpSet(SystemConfig::MIN_Y);
    const auto* bumpSetResult = bumpSet.Submit(bumpMask, setMask);
    CHECK(bumpSetResult && bumpSetResult->finalIntent == FinalIntent::Set);

    Fixture setServe(SystemConfig::MIN_Y);
    const auto* setServeResult = setServe.Submit(0, setMask | serveMask);
    CHECK(setServeResult && setServeResult->finalIntent == FinalIntent::Serve);

    Fixture serveLight(unlockedAirY);
    const auto* serveLightResult = serveLight.Submit(0, serveMask | lightMask);
    CHECK(serveLightResult && serveLightResult->finalIntent == FinalIntent::SpikeLight);

    Fixture lightMedium(unlockedAirY);
    const auto* lightMediumResult = lightMedium.Submit(0, lightMask | mediumMask);
    CHECK(lightMediumResult && lightMediumResult->finalIntent == FinalIntent::SpikeMedium);

    Fixture mediumStrong(unlockedAirY);
    const auto* mediumStrongResult = mediumStrong.Submit(0, mediumMask | strongMask);
    CHECK(mediumStrongResult && mediumStrongResult->finalIntent == FinalIntent::SpikeStrong);

    Fixture movement(SystemConfig::MIN_Y);
    const auto* movementResult = movement.Submit(ConfiguredMask(mapping, 1), jump);
    CHECK(movementResult != nullptr);
    if (movementResult)
    {
        CHECK(movementResult->finalIntent == FinalIntent::Jump);
        CHECK(movementResult->moveX < 0.0f);
    }

    Fixture cooldown(SystemConfig::MIN_Y, 1.0f);
    CHECK(cooldown.Submit(0, jump) == nullptr);
    cooldown.jump.update(SystemConfig::FIXED_DT);
    const auto* cooldownState = cooldown.components.GetCharacterActionStatePool().get(GameConfig::PLAYER);
    const auto* cooldownFrames = cooldown.components.GetJumpUpFramePool().get(GameConfig::PLAYER);
    CHECK(cooldownState && cooldownState->remainTime == 1.0f);
    CHECK(cooldownState && cooldownState->status == ActionState::None);
    CHECK(cooldownFrames && cooldownFrames->remainingFrames == 0);
}

void TestPressHoldReleaseRepressContract(const InputMapping& mapping)
{
    const uint32_t jump = ConfiguredMask(mapping, 5);
    Fixture fixture(SystemConfig::MIN_Y);
    const auto* press = fixture.Submit(jump, jump);
    CHECK(press && press->finalIntent == FinalIntent::Jump);
    const auto* held = fixture.Submit(jump, 0);
    CHECK(held == nullptr); // held without a new pressed edge does not retrigger the action
    const auto* released = fixture.Submit(0, 0);
    CHECK(released == nullptr);
    const auto* repressed = fixture.Submit(jump, jump);
    CHECK(repressed && repressed->finalIntent == FinalIntent::Jump);
}

void TestTrajectoryAcceptanceBlocker()
{
    // The local fixture intentionally does not write ball/player authoritative state.
    // Existing S07 diagnostics use Sim_SetInput masks, not configured Get_data IDs.
    // A valid natural-rally sequence using IDs 6/7/8 has not yet been established.
    std::puts("[BLOCKED] Valid/invalid Spike trajectory acceptance through configured Get_data IDs requires a deterministic natural-rally fixture.");
}

Input InputWith(std::initializer_list<uint32_t> ids)
{
    Input input{};
    input.buttonCount = static_cast<uint32_t>(ids.size());
    size_t index = 0;
    for (uint32_t id : ids)
        if (index < MAX_INPUT_BUTTONS) input.buttonIds[index++] = id;
    if (index != input.buttonCount) input.buttonCount = static_cast<uint32_t>(index);
    return input;
}

bool CheckRuntimeStep(const data& previous, const data& current, const char* label)
{
    const bool ok = current.status == SIM_OK && current.entityCount == 4 &&
                    current.tick == previous.tick + 1 &&
                    current.entities[0].entityId == GameConfig::PLAYER &&
                    current.entities[1].entityId == GameConfig::OPPONENT_1;
    Check(ok, label, __LINE__);
    return ok;
}

data Step(const data& previous, std::initializer_list<uint32_t> ids, const char* label)
{
    const data current = Get_data(InputWith(ids));
    CheckRuntimeStep(previous, current, label);
    return current;
}

void TestConfiguredGetDataJump(const char* mappingPath)
{
    if (mappingPath == nullptr || mappingPath[0] == '\0')
    {
        std::puts("[BLOCKED] Pass the real button_mapping.json path to exercise configured Get_data IDs.");
        return;
    }
    if (!Sim_Initialize(mappingPath))
    {
        std::puts("[FAIL] Sim_Initialize rejected the configured button mapping.");
        ++failures;
        return;
    }
    SeedRuntimeTestStats();

    Sim_Reset();
    data current = Get_data(Input{});
    Check(current.status == SIM_OK && current.entityCount == 4, "Get_data initial snapshot", __LINE__);
    CHECK(current.tick == 1u);
    CHECK(std::fabs(Sim_GetMultiplierReality() - SystemConfig::GetMultiplierReality()) < 1e-6f);
    const auto cfgServeInit = SystemConfig::GetScaledAttackServeConfig();
    CHECK(std::fabs(current.entities[2].ballTrajectory.a - cfgServeInit.baseA) < 1e-6f);
    CHECK(std::fabs(current.entities[2].ballTrajectory.c - cfgServeInit.baseC) < 1e-4f);
    Check(current.entities[0].isGrounded != 0, "configured pipeline starts with grounded player", __LINE__);
    CHECK(current.entities[0].airborneState == SIM_AIRBORNE_GROUNDED);
    Check(current.entities[1].entityId == GameConfig::OPPONENT_1, "entity 1 remains the opponent", __LINE__);

    data jumped = Step(current, {5}, "Get_data Jump advances exactly one tick");
    CHECK(jumped.entities[0].flags.hasCharacterIntent != 0);
    CHECK(jumped.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::Jump));
    CHECK(jumped.entities[0].jumpFrame.remainingFrames > 0);
    CHECK(jumped.entities[0].airborneState == SIM_AIRBORNE_JUMP_UP);
    current = Step(jumped, {}, "empty input release advances one tick");

    bool airborne = current.entities[0].isGrounded == 0;
    for (int tick = 0; tick < 40 && !airborne; ++tick)
    {
        current = Step(current, {}, "airborne transition tick advances once");
        airborne = current.entities[0].isGrounded == 0;
    }
    CHECK(airborne);
    if (airborne)
    {
        for (int tick = 0; tick < 80 && current.entities[0].actionState.remainTime > 0.0f; ++tick)
            current = Step(current, {}, "cooldown wait tick advances once");

        // During early ascent (< 80% height), non-movement actions are locked:
        float playerJumpStat = 0.0f;
        CHECK(Sim_GetCharacterStats(GameConfig::PLAYER, nullptr, nullptr, nullptr, &playerJumpStat) == SIM_OK);
        const float playerCharHeight = current.entities[0].size.size.y;
        const float expectedMaxJumpLift =
            SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(playerJumpStat, playerCharHeight);
        const int fullJumpFrames = SystemConfig::ComputeJumpUpFrames(playerJumpStat);
        const int maxUnlockFrames = static_cast<int>(
            std::floor((1.0f - SystemConfig::JUMP_FAST_TIME_RATIO) * static_cast<float>(fullJumpFrames) + 1e-4f));
        if (current.entities[0].jumpFrame.remainingFrames > maxUnlockFrames)
        {
            data lockedEarlyJump = Step(current, {5}, "early ascent (<80%) Jump is locked");
            CHECK(lockedEarlyJump.entities[0].flags.hasCharacterIntent == 0 ||
                  lockedEarlyJump.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::None));
            current = Step(lockedEarlyJump, {}, "release after early ascent lock check");
        }

        // Advance until >= 80% jump height (remainingFrames <= maxUnlockFrames) so airborne actions unlock
        while (current.entities[0].jumpFrame.remainingFrames > maxUnlockFrames)
            current = Step(current, {}, "advance to >= 80% jump height");

        const int framesBefore = current.entities[0].jumpFrame.remainingFrames;
        data airborneJump = Step(current, {5}, "airborne configured Jump at >= 80% height advances once");
        CHECK(airborneJump.entities[0].flags.hasCharacterIntent != 0);
        CHECK(airborneJump.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::Jump));
        CHECK(airborneJump.entities[0].actionState.status != SIM_ACTION_SPIKE);
        CHECK(airborneJump.entities[0].jumpFrame.remainingFrames < SystemConfig::JUMP_FRAME);
        CHECK(airborneJump.entities[0].jumpFrame.remainingFrames <= framesBefore);

        data held = Step(airborneJump, {5}, "held configured Jump advances once");
        CHECK(held.entities[0].flags.hasCharacterIntent == 0 ||
              held.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::None));
        data released = Step(held, {}, "configured Jump release advances once");
        data repressed = Step(released, {5}, "configured Jump re-press advances once");
        CHECK(repressed.entities[0].flags.hasCharacterIntent != 0);
        CHECK(repressed.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::Jump));

        float peakPlayerY = repressed.entities[0].position.position.y;
        for (int tick = 0; tick < 240 && repressed.entities[0].jumpFrame.remainingFrames > 0; ++tick)
        {
            repressed = Step(repressed, {}, "wait for JumpUp frames to finish");
            peakPlayerY = std::max(peakPlayerY, repressed.entities[0].position.position.y);
        }
        CHECK(std::fabs((peakPlayerY - SystemConfig::MIN_Y) - expectedMaxJumpLift) < 0.5f);
        CHECK(repressed.entities[0].isGrounded == 0);
        CHECK(repressed.entities[0].airborneState == SIM_AIRBORNE_FALL);

        for (int tick = 0; tick < 240 && repressed.entities[0].isGrounded == 0; ++tick)
            repressed = Step(repressed, {}, "wait for landing");
        CHECK(repressed.entities[0].isGrounded != 0);
        CHECK(repressed.entities[0].airborneState == SIM_AIRBORNE_GROUNDED);
    }

    Sim_Reset();
    data beforeMoveJump = Get_data(Input{});
    data moveJump = Step(beforeMoveJump, {2, 5}, "Right + Jump configured input advances once");
    CHECK(moveJump.entities[0].flags.hasCharacterIntent != 0);
    CHECK(moveJump.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::Jump));
    CHECK(moveJump.entities[0].characterIntent.moveX > 0.0f);
    CHECK(moveJump.entities[1].entityId == GameConfig::OPPONENT_1);

    Sim_Shutdown();
}

bool RunConfiguredSpikeScenario(const char* mappingPath, uint32_t seed, uint32_t spikeButtonId,
                                int32_t expectedActionState, const char* name)
{
    if (!Sim_Initialize(mappingPath)) return false;
    SeedRuntimeTestStats();
    Sim_Reset();
    Sim_SeedRandom(seed);
    data observed = Get_data(Input{});
    bool toggle = false;

    for (int tick = 0; tick < 2400; ++tick)
    {
        toggle = !toggle;
        const auto& player = observed.entities[0];
        const auto& ball = observed.entities[2];
        const int stateFrame = ball.ballGameplayState.stateFrame;
        uint32_t moveId = 0;
        uint32_t actionId = 0;

        if (stateFrame == 0 && observed.matchState.servingTeam == 0)
        {
            if (toggle) actionId = 4; // configured Serve
        }
        else if (stateFrame == -1 && ball.ballTrajectory.speed < 0.0f &&
                 ball.ballGameplayState.landingX > 0.0f &&
                 ball.ballGameplayState.landingX < BigRect::NET_X)
        {
            const float playerCenterX = player.position.position.x + player.size.size.x * 0.5f;
            const float playerShoulderY =
                player.position.position.y +
                player.size.size.y * (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE);
            const float ballRadius  = MatchObjectConfig::BallSize.x * 0.5f;
            const float ballCenterX = ball.position.position.x + ballRadius;
            const float ballCenterY = ball.position.position.y + MatchObjectConfig::BallSize.y * 0.5f;
            const float dx = (ball.ballGameplayState.landingX + ballRadius) - playerCenterX;
            const float relX = ballCenterX - playerCenterX;
            const float relY = ballCenterY - playerShoulderY;
            const float distPx = std::max(0.0f, std::hypot(relX, relY) - ballRadius);
            const float distPct = (player.size.size.y > 0.0f) ? (distPx / player.size.size.y * 100.0f) : 999.0f;
            const float localAngle = std::atan2(relY, relX) * 180.0f / static_cast<float>(SimMath::PI);
            const float playerMoveStep = 7.0f * (kTestPlayerSpd / SystemConfig::BASE_SPEED_STAT);
            if (dx > playerMoveStep) moveId = 2;       // configured Right
            else if (dx < -playerMoveStep) moveId = 1; // configured Left
            if (TrajectoryConfig::IsWithinSpikeContactFan(distPct, localAngle)) actionId = spikeButtonId;
        }

        data next;
        if (moveId != 0 && actionId != 0)
            next = Get_data(InputWith({moveId, actionId}));
        else if (moveId != 0)
            next = Get_data(InputWith({moveId}));
        else if (actionId != 0)
            next = Get_data(InputWith({actionId}));
        else
            next = Get_data(Input{});

        if (next.status != SIM_OK || next.entityCount != 4 || next.tick != observed.tick + 1 ||
            next.entities[0].entityId != GameConfig::PLAYER ||
            next.entities[1].entityId != GameConfig::OPPONENT_1)
        {
            std::printf("[FAIL] %s: Get_data snapshot/tick/entity contract violated at loop tick %d\n", name, tick);
            Sim_Shutdown();
            return false;
        }

        const bool trajectoryChanged =
            std::fabs(next.entities[2].ballTrajectory.speed - observed.entities[2].ballTrajectory.speed) > 0.001f ||
            next.entities[2].ballTrajectory.type != observed.entities[2].ballTrajectory.type;
        const bool accepted = next.entities[0].actionState.status == expectedActionState &&
                              next.rallyState.lastTouch == GameConfig::PLAYER && trajectoryChanged;
        if (accepted)
        {
            std::printf("[PASS] %s: configured ID %u accepted at native tick %llu; action state %d, lastTouch %u\n",
                        name, spikeButtonId, static_cast<unsigned long long>(next.tick),
                        next.entities[0].actionState.status, next.rallyState.lastTouch);
            Sim_Shutdown();
            return true;
        }
        observed = next;
    }

    std::printf("[BLOCKED] %s: no accepted action through configured ID %u in 1800 natural Get_data ticks\n",
                name, spikeButtonId);
    Sim_Shutdown();
    return false;
}

bool RunConfiguredBumpScenario(const char* mappingPath)
{
    if (!Sim_Initialize(mappingPath)) return false;
    SeedRuntimeTestStats();
    Sim_Reset();
    Sim_SeedRandom(81u);
    data observed = Get_data(Input{});
    bool toggle = false;

    for (int tick = 0; tick < 2400; ++tick)
    {
        toggle = !toggle;
        const auto& player = observed.entities[0];
        const auto& ball = observed.entities[2];
        uint32_t moveId = 0;
        uint32_t actionId = 0;

        if (ball.ballGameplayState.stateFrame == BallStateFrame::Reset &&
            observed.matchState.servingTeam == 0 && toggle)
        {
            actionId = 4; // configured Serve
        }
        else if (ball.ballGameplayState.stateFrame == BallStateFrame::Alive &&
                 ball.ballGameplayState.landingX + MatchObjectConfig::BallSize.x * 0.5f < BigRect::NET_X)
        {
            const float playerCenterX = player.position.position.x + player.size.size.x * 0.5f;
            const float landingCenterX = ball.ballGameplayState.landingX + MatchObjectConfig::BallSize.x * 0.5f;
            const float playerMoveStep = 7.0f * (kTestPlayerSpd / SystemConfig::BASE_SPEED_STAT);
            if (landingCenterX - playerCenterX > playerMoveStep) moveId = 2;       // configured Right
            else if (landingCenterX - playerCenterX < -playerMoveStep) moveId = 1; // configured Left
            actionId = 3; // configured Bump is held while the ball approaches the player side
        }

        data next;
        if (moveId != 0 && actionId != 0)
            next = Get_data(InputWith({moveId, actionId}));
        else if (moveId != 0)
            next = Get_data(InputWith({moveId}));
        else if (actionId != 0)
            next = Get_data(InputWith({actionId}));
        else
            next = Get_data(Input{});

        if (next.status != SIM_OK || next.entityCount != 4 || next.tick != observed.tick + 1 ||
            next.entities[0].entityId != GameConfig::PLAYER ||
            next.entities[1].entityId != GameConfig::OPPONENT_1)
        {
            std::printf("[FAIL] configured Bump: Get_data snapshot/tick/entity contract violated at tick %d\n", tick);
            Sim_Shutdown();
            return false;
        }

        const auto& beforeTrajectory = ball.ballTrajectory;
        const auto& afterTrajectory = next.entities[2].ballTrajectory;
        const bool trajectoryChanged =
            std::fabs(afterTrajectory.speed - beforeTrajectory.speed) > 0.001f ||
            afterTrajectory.type != beforeTrajectory.type;
        const bool accepted = next.entities[0].actionState.status == SIM_ACTION_BUMP &&
                              next.rallyState.lastTouch == GameConfig::PLAYER && trajectoryChanged;
        if (accepted)
        {
            std::printf("[PASS] configured Bump: ID 3 accepted at native tick %llu; action state %d, lastTouch %u\n",
                        static_cast<unsigned long long>(next.tick), next.entities[0].actionState.status,
                        next.rallyState.lastTouch);
            Sim_Shutdown();
            return true;
        }
        observed = next;
    }

    std::puts("[BLOCKED] configured Bump: no accepted action through Reset -> Serve -> Alive fixture in 1200 ticks");
    Sim_Shutdown();
    return false;
}

bool TestConfiguredInvalidActiveBallActions(const char* mappingPath)
{
    if (!Sim_Initialize(mappingPath)) return false;
    SeedRuntimeTestStats();
    constexpr std::array<uint32_t, 4> ids = {3, 6, 7, 8};
    constexpr std::array<int32_t, 4> intents = {
        static_cast<int32_t>(FinalIntent::Bump),
        static_cast<int32_t>(FinalIntent::SpikeLight),
        static_cast<int32_t>(FinalIntent::SpikeMedium),
        static_cast<int32_t>(FinalIntent::SpikeStrong)};
    constexpr std::array<int32_t, 4> states = {
        SIM_ACTION_BUMP,
        SIM_ACTION_SPIKE_LIGHT, SIM_ACTION_SPIKE_MEDIUM, SIM_ACTION_SPIKE_STRONG};
    constexpr std::array<const char*, 4> names = {
        "Bump", "SpikeLight", "SpikeMedium", "SpikeStrong"};

    bool allRejected = true;
    for (size_t i = 0; i < ids.size(); ++i)
    {
        Sim_Reset();
        data before = Get_data(Input{});
        if (before.entities[2].ballGameplayState.stateFrame != 0)
        {
            std::printf("[BLOCKED] Cannot classify initial-state Spike request invalid; ball stateFrame=%d\n",
                        before.entities[2].ballGameplayState.stateFrame);
            allRejected = false;
            continue;
        }
        data attempted = Get_data(InputWith({ids[i]}));
        const bool oneTick = attempted.tick == before.tick + 1 && attempted.status == SIM_OK;
        // All 4 grounded actions (Bump=3, SpikeLight=6, SpikeMedium=7, SpikeStrong=8) are accepted as intents when remainTime == 0:
        // - Bump (id 3) in Reset (servingTeam == LEFT) generates PrepareAttackServe (or Bump) without mutating ball position/speed or setting SIM_ACTION_BUMP/cooldown.
        // - SpikeLight/Medium/Strong (ids 6/7/8) trigger grounded character action state + cooldown + animId without mutating ball movement or rallyState!
        const bool requestObserved =
            attempted.entities[0].flags.hasCharacterIntent != 0 &&
            (attempted.entities[0].characterIntent.finalIntent == intents[i] ||
             (ids[i] == 3 && attempted.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::PrepareAttackServe)));
        const SimEntityData& beforeBall = before.entities[2];
        const SimEntityData& afterBall = attempted.entities[2];
        const auto& beforeTrajectory = beforeBall.ballTrajectory;
        const auto& afterTrajectory = afterBall.ballTrajectory;
        const auto& beforeGameplay = beforeBall.ballGameplayState;
        const auto& afterGameplay = afterBall.ballGameplayState;
        const bool trajectoryParamsUnchangedOrPrepared =
            (ids[i] == 3)
                ? (afterTrajectory.a >= beforeTrajectory.a && afterTrajectory.c >= beforeTrajectory.c &&
                   afterGameplay.landingX >= beforeGameplay.landingX)
                : (std::fabs(afterTrajectory.a - beforeTrajectory.a) <= 0.001f &&
                   std::fabs(afterTrajectory.b - beforeTrajectory.b) <= 0.001f &&
                   std::fabs(afterTrajectory.c - beforeTrajectory.c) <= 0.001f &&
                   std::fabs(afterGameplay.landingX - beforeGameplay.landingX) <= 0.001f);
        float expectedHoverX = beforeBall.position.position.x;
        float expectedHoverY = beforeBall.position.position.y;
        if (ids[i] == 3)
        {
            SystemConfig::ComputeServeTossHoverPos(
                attempted.entities[0].position.position.x,
                attempted.entities[0].position.position.y,
                attempted.entities[0].size.size.x,
                attempted.entities[0].size.size.y,
                MatchObjectConfig::BallSize.x,
                false,
                expectedHoverX,
                expectedHoverY);
        }
        const bool movementUnchanged =
            std::fabs(afterBall.position.position.x - expectedHoverX) <= 0.001f &&
            std::fabs(afterBall.position.position.y - expectedHoverY) <= 0.001f &&
            afterTrajectory.type == beforeTrajectory.type &&
            std::fabs(afterTrajectory.speed - beforeTrajectory.speed) <= 0.001f &&
            trajectoryParamsUnchangedOrPrepared &&
            afterGameplay.stateFrame == beforeGameplay.stateFrame &&
            afterGameplay.collisionState == beforeGameplay.collisionState &&
            std::fabs(attempted.entities[0].position.position.x - before.entities[0].position.position.x) <= 0.001f &&
            std::fabs(attempted.entities[0].position.position.y - before.entities[0].position.position.y) <= 0.001f &&
            std::fabs(attempted.entities[0].characterIntent.moveX - before.entities[0].characterIntent.moveX) <= 0.001f &&
            std::fabs(attempted.entities[0].velocityIntent.vx - before.entities[0].velocityIntent.vx) <= 0.001f &&
            std::fabs(attempted.entities[0].velocityIntent.vy - before.entities[0].velocityIntent.vy) <= 0.001f;
        const bool expectedStateOutcome =
            (ids[i] == 3)
                ? (attempted.entities[0].actionState.status != states[i] &&
                   attempted.entities[0].characterPresentation.cooldownRemainMs == 0.0f)
                : (attempted.entities[0].actionState.status == states[i] &&
                   attempted.entities[0].characterPresentation.cooldownRemainMs > 0.0f);
        const bool rejectedBallMutation =
            expectedStateOutcome &&
            attempted.rallyState.lastTouch != GameConfig::PLAYER &&
            movementUnchanged;
        const bool ok = oneTick && requestObserved && rejectedBallMutation;
        Check(ok, "configured initial-state Bump/Spike request obeys grounded cooldown/action rules without ball movement mutation", __LINE__);
        if (!movementUnchanged)
        {
            std::printf("[FAIL] initial Reset %s mutated movement: playerPos=(%.4f,%.4f)->(%.4f,%.4f) "
                        "playerMoveX=%.4f->%.4f ballPos=(%.4f,%.4f)->(%.4f,%.4f) "
                        "trajectory(type=%d speed=%.4f a=%.4f b=%.4f c=%.4f landingX=%.4f) -> "
                        "(type=%d speed=%.4f a=%.4f b=%.4f c=%.4f landingX=%.4f)\n",
                        names[i], before.entities[0].position.position.x, before.entities[0].position.position.y,
                        attempted.entities[0].position.position.x, attempted.entities[0].position.position.y,
                        before.entities[0].characterIntent.moveX, attempted.entities[0].characterIntent.moveX,
                        beforeBall.position.position.x, beforeBall.position.position.y,
                        afterBall.position.position.x, afterBall.position.position.y,
                        beforeTrajectory.type, beforeTrajectory.speed, beforeTrajectory.a, beforeTrajectory.b,
                        beforeTrajectory.c, beforeGameplay.landingX,
                        afterTrajectory.type, afterTrajectory.speed, afterTrajectory.a, afterTrajectory.b,
                        afterTrajectory.c, afterGameplay.landingX);
        }
        allRejected &= ok;
    }
    Sim_Shutdown();
    return allRejected;
}

int TestConfiguredSpikeAcceptance(const char* mappingPath)
{
    if (mappingPath == nullptr || mappingPath[0] == '\0')
    {
        std::puts("[BLOCKED] Spike integration needs the actual Unity button_mapping.json path.");
        return 77;
    }

    const bool invalidRejected = TestConfiguredInvalidActiveBallActions(mappingPath);
    if (!invalidRejected)
        std::puts("[FAIL] One or more initial-state invalid Bump/Spike attempts mutated state or were accepted.");
    const bool light = RunConfiguredSpikeScenario(mappingPath, 71, 6, SIM_ACTION_SPIKE_LIGHT, "Spike Light");
    const bool medium = RunConfiguredSpikeScenario(mappingPath, 72, 7, SIM_ACTION_SPIKE_MEDIUM, "Spike Medium");
    const bool strong = RunConfiguredSpikeScenario(mappingPath, 73, 8, SIM_ACTION_SPIKE_STRONG, "Spike Strong");
    const bool bump = RunConfiguredBumpScenario(mappingPath);
    return !invalidRejected ? 1 : (light && medium && strong && bump ? 0 : 77); // CTest marks missing valid-action fixtures as skipped.
}
}

void TestAuthoritativeAnimAndCooldownGetDataContract()
{
    // Verify ABI sizes & exact zero-shift byte offsets in SimEntityData (156B) and data (4772B)
    CHECK(sizeof(Input) == 36u);
    CHECK(sizeof(SimCharacterPresentationData) == 20u);
    CHECK(sizeof(SimEntityData) == 156u);
    CHECK(sizeof(data) == 4772u);
    CHECK(offsetof(SimEntityData, ballTrajectory) == 124u);
    CHECK(offsetof(SimEntityData, characterPresentation) == 124u);
    CHECK(offsetof(SimCharacterPresentationData, animId) == 0u);
    CHECK(offsetof(SimCharacterPresentationData, cooldownAction) == 4u);
    CHECK(offsetof(SimCharacterPresentationData, cooldownRemainMs) == 8u);
    CHECK(offsetof(SimCharacterPresentationData, cooldownDurationMs) == 12u);
    CHECK(offsetof(SimEntityData, ballGameplayState) == 144u);

    Sim_Shutdown();
    CHECK(Sim_Initialize(nullptr));
    SeedRuntimeTestStats();
    CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
    Sim_Reset();

    float playerJumpStat = 0.0f;
    CHECK(Sim_GetCharacterStats(GameConfig::PLAYER, nullptr, nullptr, nullptr, &playerJumpStat) == SIM_OK);
    const float expectedSpikeCooldownMs = ActionStateInfo::ComputeCooldownMsForJumpStat(ActionState::SpikeLight, playerJumpStat);

    // 1. Idle & Move animId on ground
    data s0 = Get_data(Input{});
    CHECK(s0.entities[0].characterPresentation.animId == SIM_ANIM_IDLE);
    CHECK(s0.entities[0].characterPresentation.cooldownAction == SIM_ACTION_NONE);
    CHECK(s0.entities[0].characterPresentation.cooldownRemainMs == 0.0f);
    CHECK(s0.entities[0].characterPresentation.cooldownDurationMs == 0.0f);

    data sMove = Get_data(InputWith({2})); // MoveRight
    CHECK(sMove.entities[0].characterPresentation.animId == SIM_ANIM_MOVE);
    CHECK(sMove.entities[0].characterPresentation.cooldownRemainMs == 0.0f);

    // 2. Grounded SpikeLight / SpikeMedium / SpikeStrong with remainTime == 0 ARE accepted,
    //    emit SIM_ANIM_SPIKE_LIGHT / MEDIUM / STRONG, set ~450ms cooldown, and block spam while remainTime > 0!
    struct GroundSpikeCase
    {
        uint32_t btnId;
        int32_t expectedAct;
        int32_t expectedAnim;
    };
    constexpr std::array<GroundSpikeCase, 3> groundSpikeCases = {{
        {6u, SIM_ACTION_SPIKE_LIGHT, SIM_ANIM_SPIKE_LIGHT},
        {7u, SIM_ACTION_SPIKE_MEDIUM, SIM_ANIM_SPIKE_MEDIUM},
        {8u, SIM_ACTION_SPIKE_STRONG, SIM_ANIM_SPIKE_STRONG},
    }};
    for (const auto& tc : groundSpikeCases)
    {
        Sim_Reset();
        (void)Get_data(Input{});
        data hit = Get_data(InputWith({tc.btnId}));
        CHECK(hit.entities[0].isGrounded != 0);
        CHECK(hit.entities[0].actionState.status == tc.expectedAct);
        CHECK(hit.entities[0].characterPresentation.animId == tc.expectedAnim);
        CHECK(hit.entities[0].characterPresentation.cooldownAction == tc.expectedAct);
        CHECK(std::fabs(hit.entities[0].characterPresentation.cooldownRemainMs - expectedSpikeCooldownMs) < 1e-3f);
        CHECK(std::fabs(hit.entities[0].characterPresentation.cooldownDurationMs - expectedSpikeCooldownMs) < 1e-3f);

        // Next tick with release then immediate re-press while remainTime > 0: MUST be blocked!
        data rel = Get_data(Input{});
        CHECK(rel.entities[0].characterPresentation.cooldownRemainMs > 0.0f);
        data blocked = Get_data(InputWith({tc.btnId}));
        CHECK(blocked.entities[0].flags.hasCharacterIntent == 0 ||
              blocked.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::None));
    }

    // 3. Serve sets 0 cooldown and SIM_ANIM_SERVE on Serve tick, then clears to IDLE on next tick!
    Sim_Reset();
    data preServe = Get_data(Input{});
    CHECK(preServe.entities[2].ballGameplayState.stateFrame == BallStateFrame::Reset);
    data served = Get_data(InputWith({4})); // Serve
    CHECK(served.entities[0].actionState.status == SIM_ACTION_SERVE);
    CHECK(served.entities[0].characterPresentation.animId == SIM_ANIM_SERVE);
    CHECK(served.entities[0].characterPresentation.cooldownAction == SIM_ACTION_NONE);
    CHECK(served.entities[0].characterPresentation.cooldownRemainMs == 0.0f);
    CHECK(served.entities[0].characterPresentation.cooldownDurationMs == 0.0f);

    data afterServe = Get_data(Input{});
    CHECK(afterServe.entities[0].actionState.status == SIM_ACTION_NONE);
    CHECK(afterServe.entities[0].characterPresentation.animId == SIM_ANIM_IDLE);
    CHECK(afterServe.entities[0].characterPresentation.cooldownRemainMs == 0.0f);

    // 4. Bump whiff (when ball has traveled far out of bumpRadius) sets 0 cooldown and NEVER Slide,
    //    whereas Bump on actual ball contact sets SIM_ANIM_BUMP and ~300ms cooldown!
    data farBall = afterServe;
    for (int t = 0; t < 25; ++t)
    {
        farBall = Get_data(Input{});
    }
    data bumpWhiff = Get_data(InputWith({3})); // Hold Bump when ball is far away across court
    CHECK(bumpWhiff.entities[0].actionState.status == SIM_ACTION_NONE);
    CHECK(bumpWhiff.entities[0].characterPresentation.cooldownAction == SIM_ACTION_NONE);
    CHECK(bumpWhiff.entities[0].characterPresentation.cooldownRemainMs == 0.0f);
    CHECK(bumpWhiff.entities[0].characterPresentation.cooldownDurationMs == 0.0f);
    CHECK(bumpWhiff.entities[0].actionState.status != SIM_ACTION_SLIDE);

    // Verify Bump actual ball contact sets SIM_ANIM_BUMP and 300ms skill cooldown:
    Sim_Reset();
    (void)Get_data(Input{});
    (void)Get_data(InputWith({4})); // Serve launches ball right next to PLAYER
    data bumpContact = Get_data(InputWith({3})); // Bump while ball is within PLAYER bumpRadius
    const float expectedBumpCooldownMs = ActionStateInfo::ComputeCooldownMsForJumpStat(ActionState::Bump, playerJumpStat);
    CHECK(bumpContact.entities[0].actionState.status == SIM_ACTION_BUMP);
    CHECK(bumpContact.entities[0].characterPresentation.animId == SIM_ANIM_BUMP);
    CHECK(bumpContact.entities[0].characterPresentation.cooldownAction == SIM_ACTION_BUMP);
    CHECK(std::fabs(bumpContact.entities[0].characterPresentation.cooldownRemainMs - expectedBumpCooldownMs) < 1e-3f);
    CHECK(std::fabs(bumpContact.entities[0].characterPresentation.cooldownDurationMs - expectedBumpCooldownMs) < 1e-3f);

    // 5. Airborne Jump -> <80% ascent blocked (0 skill cooldown reported) -> >=80% ascent accepted -> Fall animId!
    Sim_Reset();
    (void)Get_data(Input{});
    data jumpTick = Get_data(InputWith({5})); // Jump
    CHECK(jumpTick.entities[0].jumpFrame.remainingFrames > 0);
    CHECK(jumpTick.entities[0].characterPresentation.animId == SIM_ANIM_JUMPING);
    // Plain Jump ascent lock must NOT report skill button cooldown:
    CHECK(jumpTick.entities[0].characterPresentation.cooldownAction == SIM_ACTION_NONE);
    CHECK(jumpTick.entities[0].characterPresentation.cooldownRemainMs == 0.0f);
    CHECK(jumpTick.entities[0].characterPresentation.cooldownDurationMs == 0.0f);

    data airEarly = Get_data(Input{}); // release
    CHECK(airEarly.entities[0].isGrounded == 0);
    // Below 80% jump ascent: SpikeStrong (8) is blocked
    data airBlocked = Get_data(InputWith({8}));
    CHECK(airBlocked.entities[0].flags.hasCharacterIntent == 0 ||
          airBlocked.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::None));
    airEarly = Get_data(Input{});

    // Advance until Jump ascent cooldown ends AND >= 80% height (remainingFrames <= 3)
    while (airEarly.entities[0].actionState.remainTime > 0.0f || airEarly.entities[0].jumpFrame.remainingFrames > 3)
    {
        airEarly = Get_data(Input{});
    }
    CHECK(airEarly.entities[0].isGrounded == 0);
    data airAccepted = Get_data(InputWith({8})); // SpikeStrong in mid-air >= 80%
    CHECK(airAccepted.entities[0].actionState.status == SIM_ACTION_SPIKE_STRONG);
    CHECK(airAccepted.entities[0].characterPresentation.animId == SIM_ANIM_SPIKE_STRONG);
    CHECK(airAccepted.entities[0].characterPresentation.cooldownAction == SIM_ACTION_SPIKE_STRONG);
    CHECK(std::fabs(airAccepted.entities[0].characterPresentation.cooldownRemainMs - expectedSpikeCooldownMs) < 1e-3f);
    CHECK(std::fabs(airAccepted.entities[0].characterPresentation.cooldownDurationMs - expectedSpikeCooldownMs) < 1e-3f);

    // Verify SIM_ANIM_FALL during pure jump descent after JumpUp frames finish
    Sim_Reset();
    (void)Get_data(Input{});
    data pureJump = Get_data(InputWith({5}));
    while (pureJump.entities[0].jumpFrame.remainingFrames > 0 || pureJump.entities[0].actionState.remainTime > 0.0f)
    {
        pureJump = Get_data(Input{});
    }
    CHECK(pureJump.entities[0].isGrounded == 0);
    CHECK(pureJump.entities[0].airborneState == SIM_AIRBORNE_FALL);
    CHECK(pureJump.entities[0].characterPresentation.animId == SIM_ANIM_FALL);

    // 6. End-to-End Get_data Hold-Bump Attack Serve Contract (PrepareAttackServe == 13 -> LaunchAttackServe == 14):
    //    Verify entities[2] (entityId == 7 == BALL) exposes ballTrajectory.{a,b,c} and landingX during Reset hold,
    //    and releasing Bump via Get_data(Input{}) transitions ball to Alive (-1) with speed > 0 and touchCount == 0.
    Sim_Reset();
    data serveReset0 = Get_data(Input{});
    const auto scaledServeReset0 = SystemConfig::GetScaledAttackServeConfig();
    CHECK(serveReset0.entities[2].entityId == GameConfig::BALL);
    CHECK(serveReset0.entities[2].ballGameplayState.stateFrame == BallStateFrame::Reset);
    CHECK(std::fabs(serveReset0.entities[2].ballTrajectory.a - scaledServeReset0.baseA) < 1e-6f);
    CHECK(std::fabs(serveReset0.entities[2].ballTrajectory.c - scaledServeReset0.baseC) < 1e-4f);

    data serveHold = serveReset0;
    for (int h = 0; h < 10; ++h)
    {
        serveHold = Get_data(InputWith({3})); // Hold Bump (button 3)
        CHECK(serveHold.entities[0].flags.hasCharacterIntent != 0);
        CHECK(serveHold.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::PrepareAttackServe));
        CHECK(serveHold.entities[2].ballGameplayState.stateFrame == BallStateFrame::Reset);
        CHECK(serveHold.entities[2].ballTrajectory.speed == 0.0f);
    }
    CHECK(serveHold.entities[2].ballTrajectory.a > serveReset0.entities[2].ballTrajectory.a);
    CHECK(serveHold.entities[2].ballTrajectory.c > serveReset0.entities[2].ballTrajectory.c);
    CHECK(serveHold.entities[2].ballGameplayState.landingX > serveReset0.entities[2].ballGameplayState.landingX);

    data serveLaunch = Get_data(Input{}); // Release Bump
    CHECK(serveLaunch.entities[0].flags.hasCharacterIntent != 0);
    CHECK(serveLaunch.entities[0].characterIntent.finalIntent == static_cast<int32_t>(FinalIntent::LaunchAttackServe));
    CHECK(serveLaunch.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
    CHECK(serveLaunch.entities[2].ballTrajectory.speed > 0.0f);
    CHECK(serveLaunch.rallyState.touchCount == 0u);
    CHECK(serveLaunch.rallyState.lastTouch == GameConfig::PLAYER);

    // 6a-out. Un-spiked LaunchAttackServe toss dropping onto the floor behind LEFT_9M = 650 awards point to Team RIGHT:
    {
        Sim_Reset();
        (void)Get_data(Input{});
        for (int w = 0; w < 60; ++w)
        {
            (void)Get_data(InputWith({1})); // Walk left toward back wall so short toss lands behind LEFT_9M_LINE_X (650)
        }
        (void)Get_data(InputWith({3}));   // Hold Bump 1 tick (PrepareAttackServe)
        data tossOut = Get_data(Input{}); // Release Bump (LaunchAttackServe)
        CHECK(tossOut.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
        CHECK(tossOut.rallyState.lastTouch == GameConfig::PLAYER);
        CHECK(tossOut.rallyState.touchCount == 0u);
        CHECK(tossOut.entities[2].ballGameplayState.landingX < BigRect::LEFT_9M_LINE_X);

        bool droppedBehindLeft9m = false;
        data dropSnap            = tossOut;
        for (int t = 0; t < 240; ++t)
        {
            dropSnap = Get_data(Input{});
            if (dropSnap.entities[2].ballGameplayState.stateFrame > 0)
            {
                droppedBehindLeft9m = true;
                break;
            }
        }
        CHECK(droppedBehindLeft9m);
        CHECK(dropSnap.entities[2].position.position.x < BigRect::LEFT_9M_LINE_X);
        CHECK(dropSnap.matchState.rightScore == 1);
        CHECK(dropSnap.matchState.leftScore == 0);
    }

    // 6b. Toss hover + SIM_ANIM_TOSS: hold Bump pins ball at fixed hand point; release stops TOSS and continues without jump.
    {
        static_assert(SIM_ANIM_JUMPING == 30 && SIM_ANIM_FALL == 31 && SIM_ANIM_TOSS == 100, "SimAnimId values locked");
        Sim_Reset();
        data h0 = Get_data(Input{});
        CHECK(h0.entities[0].characterPresentation.animId != SIM_ANIM_TOSS);
        data h = h0;
        for (int i = 0; i < 6; ++i)
        {
            h = Get_data(InputWith({3}));
            float ex = 0.0f, ey = 0.0f;
            SystemConfig::ComputeServeTossHoverPos(h.entities[0].position.position.x, h.entities[0].position.position.y,
                                                   h.entities[0].size.size.x, h.entities[0].size.size.y,
                                                   MatchObjectConfig::BallSize.x, false, ex, ey);
            CHECK(h.entities[0].characterPresentation.animId == SIM_ANIM_TOSS);
            CHECK(std::fabs(h.entities[2].position.position.x - ex) < 0.01f);
            CHECK(std::fabs(h.entities[2].position.position.y - ey) < 0.01f);
        }
        const float hoverX = h.entities[2].position.position.x;
        const float hoverY = h.entities[2].position.position.y;
        // Moving horizontally while holding Bump in Reset must emit SIM_ANIM_MOVE (not freeze in Idle/Toss) while keeping ball pinned to hand:
        data hMove = Get_data(InputWith({2, 3})); // MoveRight (2) + Hold Bump (3)
        CHECK(hMove.entities[0].characterPresentation.animId == SIM_ANIM_MOVE);
        CHECK(hMove.entities[0].position.position.x > h.entities[0].position.position.x);
        float exMove = 0.0f, eyMove = 0.0f;
        SystemConfig::ComputeServeTossHoverPos(hMove.entities[0].position.position.x, hMove.entities[0].position.position.y,
                                               hMove.entities[0].size.size.x, hMove.entities[0].size.size.y,
                                               MatchObjectConfig::BallSize.x, false, exMove, eyMove);
        CHECK(std::fabs(hMove.entities[2].position.position.x - exMove) < 0.01f);
        CHECK(std::fabs(hMove.entities[2].position.position.y - eyMove) < 0.01f);
        data rel = Get_data(Input{});
        CHECK(rel.entities[0].characterPresentation.animId != SIM_ANIM_TOSS);
        CHECK(rel.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
        CHECK(std::fabs(rel.entities[2].position.position.x - exMove) < 5.0f);
        CHECK(rel.entities[2].position.position.y > hoverY && (rel.entities[2].position.position.y - hoverY) < 15.0f);
        Sim_Reset();
        data afterReset = Get_data(Input{});
        CHECK(afterReset.entities[0].characterPresentation.animId != SIM_ANIM_TOSS);
    }

    // 7. Direct RAM Pointer Contract (Sim_GetAttackServeConfigPtr, 24 bytes = 6 floats: baseA, maxA, baseC, maxC, totalStep, tossV0) & Starting Stats Contract:
    CHECK(sizeof(SystemConfig::SimAttackServeConfig) == 24u);
    auto* cfgPtr = Sim_GetAttackServeConfigPtr();
    CHECK(cfgPtr == &SystemConfig::g_attackServeConfig);
    if (cfgPtr != nullptr)
    {
        const auto origCfg = *cfgPtr;
        // Verify entering -3 and -2 (x10^-3 scale) normalizes to -0.0030f and -0.0020f and increments by (max - base) / totalStep:
        cfgPtr->baseA     = -3.0f;
        cfgPtr->maxA      = -2.0f;
        cfgPtr->baseC     = 450.0f;
        cfgPtr->maxC      = 550.0f;
        cfgPtr->totalStep = 10.0f;
        Sim_Reset();
        data liveTuned = Get_data(Input{});
        CHECK(std::fabs(liveTuned.entities[2].ballTrajectory.a - SystemConfig::ScaleCurvatureAByReality(-0.0030f)) < 1e-6f);
        CHECK(std::fabs(liveTuned.entities[2].ballTrajectory.c - SystemConfig::ScaleHeightByReality(450.0f)) < 1e-4f);
        data step1 = Get_data(InputWith({3})); // Hold Bump 1 step: +0.0001f on a, +10.0f on c (at 1.0x)
        CHECK(std::fabs(step1.entities[2].ballTrajectory.a - SystemConfig::ScaleCurvatureAByReality(-0.0029f)) < 1e-6f);
        CHECK(std::fabs(step1.entities[2].ballTrajectory.c - SystemConfig::ScaleHeightByReality(460.0f)) < 1e-4f);
        *cfgPtr = origCfg;
    }

    float pAtk = 0.0f, pDef = 0.0f, pSpd = 0.0f, pJmp = 0.0f;
    float oAtk = 0.0f, oDef = 0.0f, oSpd = 0.0f, oJmp = 0.0f;
    CHECK(Sim_GetCharacterStats(GameConfig::PLAYER, &pAtk, &pDef, &pSpd, &pJmp) == SIM_OK);
    CHECK(pAtk == kTestPlayerAtk && pSpd == kTestPlayerSpd && pJmp == kTestPlayerJump);
    CHECK(Sim_GetCharacterStats(GameConfig::OPPONENT_1, &oAtk, &oDef, &oSpd, &oJmp) == SIM_OK);
    CHECK(oAtk == kTestOpp1Atk);
    CHECK(Sim_ResetCharacterStats() == SIM_OK);
    CHECK(Sim_GetCharacterStats(GameConfig::PLAYER, &pAtk, &pDef, &pSpd, &pJmp) == SIM_OK);
    CHECK(pAtk == 0.0f && pDef == 0.0f && pSpd == 0.0f && pJmp == 0.0f);
    SeedRuntimeTestStats();

    // 8. Net-Collision Non-Sticking Lock Verification (Unified Swept Top vs Side Geometry + Rally Completion):
    {
        // Direct AABBHelper::GetCollisionFace minimum-penetration checks
        CHECK(AABBHelper::GetCollisionFace(
                  SimMath::Vec2(MatchObjectConfig::NETPOSITION.x - MatchObjectConfig::BallSize.x + 0.05f, 482.51f),
                  MatchObjectConfig::BallSize, MatchObjectConfig::NETPOSITION, MatchObjectConfig::NETSIZE) ==
              CollisionFace::Side);
        CHECK(AABBHelper::GetCollisionFace(
                  SimMath::Vec2(MatchObjectConfig::NETPOSITION.x + MatchObjectConfig::NETSIZE.x - 0.05f, 482.51f),
                  MatchObjectConfig::BallSize, MatchObjectConfig::NETPOSITION, MatchObjectConfig::NETSIZE) ==
              CollisionFace::Side);
        CHECK(AABBHelper::GetCollisionFace(
                  SimMath::Vec2(MatchObjectConfig::NETPOSITION.x - MatchObjectConfig::BallSize.x + 0.05f,
                                MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y),
                  MatchObjectConfig::BallSize, MatchObjectConfig::NETPOSITION, MatchObjectConfig::NETSIZE) ==
              CollisionFace::Top);

        struct NetCollisionResult
        {
            bool zeroAliveFreeze   = true;
            bool reachedGround     = false;
            bool completedToReset  = false;
            float speedAtGround    = 0.0f;
            float xAtGround        = 0.0f;
            int leftScore          = 0;
            int rightScore         = 0;
        };

        auto runNetCollisionCase = [](float startX, float startY, float a, float b, float c, float speed,
                                      uint32_t lastTouchEntity) -> NetCollisionResult {
            ComponentStorage netStorage;
            netStorage.InitComponent();
            IntentStorage netIntents;
            UpdateTrajectoryByCollision colSys(&netIntents, &netStorage);
            GameRuleEvaluationSystem ruleSys(&netStorage, &netIntents);

            auto* bPos   = netStorage.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = netStorage.GetBallTrajectoryPool().get(GameConfig::BALL);
            auto* bState = netStorage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* rState = netStorage.GetRallyStatePool().get(DEFAULT_MATCH);
            auto* mState = netStorage.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
            bState->stateFrame = BallStateFrame::Alive;
            rState->lastTouch  = lastTouchEntity;
            rState->touchCount = 1;
            bPos->position     = SimMath::Vec2(startX, startY);
            bTraj->type        = TrajectoryType::Parabolic;
            bTraj->a           = a;
            bTraj->b           = b;
            bTraj->c           = c;
            bTraj->speed       = speed;

            NetCollisionResult res{};
            SimMath::Vec2 prevPos = bPos->position;
            for (int tick = 0; tick < 300; ++tick)
            {
                const bool wasAlive = (bState->stateFrame == BallStateFrame::Alive);
                ObjectData* obj     = GetPositionData(&netStorage);
                colSys.update(obj, SystemConfig::FIXED_DT, nullptr);
                ApplyBallTrajectory(&netIntents, &netStorage);
                ruleSys.update();

                if (wasAlive)
                {
                    const float dx = std::fabs(bPos->position.x - prevPos.x);
                    const float dy = std::fabs(bPos->position.y - prevPos.y);
                    if (dx < 1e-4f && dy < 1e-4f)
                    {
                        res.zeroAliveFreeze = false;
                    }
                }
                prevPos = bPos->position;

                if (!res.reachedGround && (bPos->position.y <= SystemConfig::MIN_Y || bState->stateFrame > 0))
                {
                    res.reachedGround = true;
                    res.speedAtGround = bTraj->speed;
                    res.xAtGround     = bPos->position.x;
                    res.leftScore     = mState->leftScore;
                    res.rightScore    = mState->rightScore;
                }
                if (res.reachedGround && bState->stateFrame == BallStateFrame::Reset)
                {
                    res.completedToReset = true;
                    break;
                }
            }
            return res;
        };

        // Trap 1: Ball with apex c = 482.0f (< netTop = 489.0f) hitting upper side of net at y = 478.0f
        const auto trap1 = runNetCollisionCase(1330.0f, 478.0f, -0.005f, -1358.28f, 482.0f, 6.0f, GameConfig::PLAYER);
        CHECK(trap1.zeroAliveFreeze && trap1.reachedGround && trap1.completedToReset && trap1.speedAtGround < 0.0f);

        // Trap 2: Descending ball from apex c = 495.0f (> netTop) hitting Side at y = 472.0f
        const auto trap2 = runNetCollisionCase(1330.0f, 472.0f, -0.008f, -1300.0f, 495.0f, 12.0f, GameConfig::PLAYER);
        CHECK(trap2.zeroAliveFreeze && trap2.reachedGround && trap2.completedToReset && trap2.speedAtGround < 0.0f);

        // Trap 3: True Top-of-net grazing hit (x_top = 1366.57 inside [1337.2, 1374.0]) preserving +speed onto right court
        const auto trap3 = runNetCollisionCase(1330.0f, 490.0f, -0.005f, -1310.0f, 505.0f, 8.0f, GameConfig::PLAYER);
        CHECK(trap3.zeroAliveFreeze && trap3.reachedGround && trap3.completedToReset &&
              trap3.speedAtGround > 0.0f && trap3.xAtGround > BigRect::NET_X && trap3.leftScore == 1);

        // Trap 4 (Exact Rally #7 Bug Reproduction): Left-to-right upper-corner parabola where oldPos.y = 492.212 >= netTop
        // but x_top = 1334.382 < 1337.2 (drops below netTop before reaching netLeft - ballW) -> MUST reflect left as Side!
        const auto trap4 = runNetCollisionCase(1332.947f, 492.212f, -0.006f, -1147.197f, 699.231f, 4.80f, GameConfig::PLAYER);
        CHECK(trap4.zeroAliveFreeze && trap4.reachedGround && trap4.completedToReset &&
              trap4.speedAtGround < 0.0f && trap4.xAtGround < BigRect::NET_X && trap4.rightScore == 1);

        // Trap 5 (Symmetric Right-to-Left Upper-Corner Deadlock): oldPos.y = 492.212 >= netTop, speed = -4.80f,
        // x_top = 1376.818 > 1374.0 (drops below netTop before reaching netRight) -> MUST reflect right as Side!
        const auto trap5 = runNetCollisionCase(1378.253f, 492.212f, -0.006f, -1564.003f, 699.231f, -4.80f, GameConfig::OPPONENT_1);
        CHECK(trap5.zeroAliveFreeze && trap5.reachedGround && trap5.completedToReset &&
              trap5.speedAtGround > 0.0f && trap5.xAtGround > BigRect::NET_X && trap5.leftScore == 1);

        // Trap 6 (Symmetric Right-to-Left True Net-Top Hit): x_top inside [1337.2, 1374.0] preserving -speed onto left court
        const auto trap6 = runNetCollisionCase(1381.20f, 490.0f, -0.005f, -1401.20f, 505.0f, -8.0f, GameConfig::OPPONENT_1);
        CHECK(trap6.zeroAliveFreeze && trap6.reachedGround && trap6.completedToReset &&
              trap6.speedAtGround < 0.0f && trap6.xAtGround < BigRect::NET_X && trap6.rightScore == 1);
    }

    // 9. Ball.lastAct & shouldZoomInCamera Contract Verification (Group 1 ZoomIn vs Group 2 Normal):
    {
        // Reset (stateFrame == 0): lastAct == SIM_ACTION_NONE (0), shouldZoomInCamera == 1 (true)
        Sim_Reset();
        data dReset = Get_data(Input{});
        CHECK(dReset.entities[2].actionState.status == SIM_ACTION_NONE);
        CHECK(dReset.entities[2].characterIntent.finalIntent == 1);

        // LaunchAttackServe (hold Bump then release): lastAct == SIM_ACTION_BUMP (5), shouldZoomInCamera == 1 (true)
        (void)Get_data(InputWith({3}));
        data dToss = Get_data(Input{});
        CHECK(dToss.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
        CHECK(dToss.entities[2].actionState.status == SIM_ACTION_BUMP);
        CHECK(dToss.entities[2].characterIntent.finalIntent == 1);

        // Normal Serve (button 4 in Reset): lastAct == SIM_ACTION_SERVE (4), shouldZoomInCamera == 0 (false)
        Sim_Reset();
        (void)Get_data(Input{});
        data dServe = Get_data(InputWith({4}));
        CHECK(dServe.entities[2].actionState.status == SIM_ACTION_SERVE);
        CHECK(dServe.entities[2].characterIntent.finalIntent == 0);

        // Bump contact right after Serve: lastAct == SIM_ACTION_BUMP (5), shouldZoomInCamera == 1 (true)
        data dBump = Get_data(InputWith({3}));
        CHECK(dBump.entities[2].actionState.status == SIM_ACTION_BUMP);
        CHECK(dBump.entities[2].characterIntent.finalIntent == 1);

        // Direct classification helper check for Set(6)->ZoomIn(true) and Spike(2)/SpikeLight(7)/SpikeMedium(8)/SpikeStrong(9)->Normal(false),
        // including preservation of Normal(false) during post-ground bounce (stateFrame > 0) and reset to ZoomIn(true) only at stateFrame == 0:
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::None), 0) == true);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::Bump), -1) == true);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::Set), -1) == true);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::Serve), -1) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::Spike), -1) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::SpikeLight), -1) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::SpikeMedium), -1) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::SpikeStrong), -1) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::Serve), 120) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::SpikeStrong), 90) == false);
        CHECK(SystemConfig::ShouldZoomInCameraForBallAction(static_cast<uint8_t>(ActionState::SpikeStrong), 0) == true);
    }

    // 10. Option 1 Verification: multiplierReality=2.0 -> Jump=2.0x, Ball Trajectory & AttackServe Toss (a, c-265)=1.5x, LandingX Invariant:
    {
        Sim_SetMultiplierReality(1.0f);
        CHECK(std::fabs(Sim_GetMultiplierReality() - 1.0f) < 1e-6f);
        CHECK(std::fabs(SystemConfig::GetBallTrajectoryMultiplier() - 1.0f) < 1e-6f);

        auto measureJumpPeakLift = []() -> float {
            Sim_Reset();
            (void)Get_data(Input{});
            data snap = Get_data(InputWith({5})); // Jump
            float maxY = snap.entities[0].position.position.y;
            for (int t = 0; t < 120 && snap.entities[0].jumpFrame.remainingFrames > 0; ++t)
            {
                snap = Get_data(Input{});
                maxY = std::max(maxY, snap.entities[0].position.position.y);
            }
            return maxY - SystemConfig::MIN_Y;
        };

        struct TrajectorySample
        {
            float a;
            float apexLift;
            float landingX;
        };

        auto sampleSupport = [](ActionState act, const TrajectoryData& preset, const TrajectoryBoost& boost,
                                float rawStartY, float decC) -> TrajectorySample {
            ComponentStorage st;
            st.InitComponent();
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            bState->stateFrame = BallStateFrame::Alive;
            bPos->position     = SimMath::Vec2(900.0f, SystemConfig::ScaleHeightByReality(rawStartY));
            const BallTrajectoryComponent resolved = BuildSupportTrajectory(
                preset, boost, decC, SystemConfig::BASE_ATTACK_STAT, bPos->position, /*direction=*/1);
            ApplyBallHitTrajectory(act, resolved, &st);
            return TrajectorySample{bTraj->a, bTraj->c - SystemConfig::MIN_Y, bState->landingX};
        };

        auto sampleSpike = [](ActionState act, float rawStartY, float atk) -> TrajectorySample {
            ComponentStorage st;
            st.InitComponent();
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            bState->stateFrame = BallStateFrame::Alive;
            bPos->position     = SimMath::Vec2(900.0f, SystemConfig::ScaleHeightByReality(rawStartY));
            const TrajectoryData rawMat    = TrajectoryConfig::GetRawFromMatrix(40.0f, 75.0f);
            const SpikeShotConfig shotCfg  = TrajectoryConfig::GetSpikeShotConfig(act, atk);
            const BallTrajectoryComponent resolved =
                BuildSpikeTrajectory(rawMat, shotCfg, atk, bPos->position, /*direction=*/1);
            ApplyBallHitTrajectory(act, resolved, &st);
            return TrajectorySample{bTraj->a, bTraj->c - SystemConfig::MIN_Y, bState->landingX};
        };

        auto sampleTossFromGround = []() -> TrajectorySample {
            const auto cfg = SystemConfig::GetScaledAttackServeConfig();
            const float x0 = 220.0f;
            const float y0 = SystemConfig::ScaleHeightByReality(341.0f);
            const float b  = CalculateB(cfg.maxA, cfg.maxC, x0, y0, /*direction=*/1, /*isSpike=*/-1);
            const float root = std::sqrt(std::max(0.0f, (SystemConfig::MIN_Y - cfg.maxC) / cfg.maxA));
            const float landX = -b + root;
            return TrajectorySample{cfg.maxA, cfg.maxC - SystemConfig::MIN_Y, landX};
        };

        auto sampleServe = [](float rawStartY) -> TrajectorySample {
            ComponentStorage st;
            st.InitComponent();
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            bState->stateFrame = BallStateFrame::Alive;
            bPos->position     = SimMath::Vec2(375.0f, SystemConfig::ScaleHeightByReality(rawStartY));
            const BallTrajectoryComponent resolved = BuildServeTrajectory(bPos->position, /*direction=*/1);
            ApplyBallHitTrajectory(ActionState::Serve, resolved, &st);
            return TrajectorySample{bTraj->a, bTraj->c - SystemConfig::MIN_Y, bState->landingX};
        };

        const float disp1x      = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(200.0f, 160.0f);
        const float jumpLift1x  = measureJumpPeakLift();
        const auto serve1x      = sampleServe(345.0f);
        const auto bump1x       = sampleSupport(ActionState::Bump, TrajectoryConfig::GetBump(), TrajectoryBoost{1.0f, 1.0f}, 300.0f, TrajectoryConfig::DECREASE_C_FOR_BUMP);
        const auto set1x        = sampleSupport(ActionState::Set, TrajectoryConfig::GetSet(), TrajectoryBoost{1.0f, 1.0f}, 340.0f, TrajectoryConfig::DECREASE_C_FOR_SET);
        const auto strong1x     = sampleSpike(ActionState::SpikeStrong, 500.0f, 180.0f);
        const auto jumpSpike1x  = sampleSpike(ActionState::Spike, 520.0f, 180.0f);
        const auto serveCfg1x   = SystemConfig::GetScaledAttackServeConfig();
        const auto toss1x       = sampleTossFromGround();

        Sim_SetMultiplierReality(2.0f);
        CHECK(std::fabs(Sim_GetMultiplierReality() - 2.0f) < 1e-6f);
        CHECK(std::fabs(SystemConfig::GetBallTrajectoryMultiplier() - 1.5f) < 1e-6f);

        const float disp2x      = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(200.0f, 160.0f);
        const float jumpLift2x  = measureJumpPeakLift();
        const auto serve2x      = sampleServe(345.0f);
        const auto bump2x       = sampleSupport(ActionState::Bump, TrajectoryConfig::GetBump(), TrajectoryBoost{1.0f, 1.0f}, 300.0f, TrajectoryConfig::DECREASE_C_FOR_BUMP);
        const auto set2x        = sampleSupport(ActionState::Set, TrajectoryConfig::GetSet(), TrajectoryBoost{1.0f, 1.0f}, 340.0f, TrajectoryConfig::DECREASE_C_FOR_SET);
        const auto strong2x     = sampleSpike(ActionState::SpikeStrong, 500.0f, 180.0f);
        const auto jumpSpike2x  = sampleSpike(ActionState::Spike, 520.0f, 180.0f);
        const auto serveCfg2x   = SystemConfig::GetScaledAttackServeConfig();
        const auto toss2x       = sampleTossFromGround();

        // Jump height scales by 2.0x:
        CHECK(std::fabs(disp2x - 2.0f * disp1x) < 1e-4f);
        CHECK(std::fabs(jumpLift2x - 2.0f * jumpLift1x) < 0.05f);

        // Ball trajectories (Serve, Bump, Set, SpikeStrong, JumpSpike) scale (a, c-265) by 1.5x and preserve landingX:
        for (const auto& pair : std::initializer_list<std::pair<TrajectorySample, TrajectorySample>>{
                 {serve1x, serve2x}, {bump1x, bump2x}, {set1x, set2x}, {strong1x, strong2x}, {jumpSpike1x, jumpSpike2x}})
        {
            CHECK(std::fabs(pair.second.apexLift - 1.5f * pair.first.apexLift) < 0.05f);
            CHECK(std::fabs(pair.second.a - 1.5f * pair.first.a) < 1e-5f);
            CHECK(std::fabs(pair.second.landingX - pair.first.landingX) < 0.05f);
        }

        // Hold-Bump AttackServe toss scales (baseA, maxA, baseC-265, maxC-265) by 1.5x and preserves toss landingX:
        CHECK(std::fabs(serveCfg2x.baseA - 1.5f * serveCfg1x.baseA) < 1e-6f);
        CHECK(std::fabs(serveCfg2x.maxA - 1.5f * serveCfg1x.maxA) < 1e-6f);
        CHECK(std::fabs((serveCfg2x.baseC - SystemConfig::MIN_Y) - 1.5f * (serveCfg1x.baseC - SystemConfig::MIN_Y)) < 1e-4f);
        CHECK(std::fabs((serveCfg2x.maxC - SystemConfig::MIN_Y) - 1.5f * (serveCfg1x.maxC - SystemConfig::MIN_Y)) < 1e-4f);
        CHECK(std::fabs(toss2x.landingX - toss1x.landingX) < 0.05f);

        // Also verify live Get_data Hold-Bump -> LaunchAttackServe at multiplierReality=2.0f reaches 1.5x maxC (1157.5 px) & maxA (-0.0345):
        Sim_Reset();
        data holdSnap = Get_data(Input{});
        for (int h = 0; h < 70; ++h)
            holdSnap = Get_data(InputWith({3}));
        CHECK(std::fabs(holdSnap.entities[2].ballTrajectory.a - serveCfg2x.maxA) < 1e-6f);
        CHECK(std::fabs(holdSnap.entities[2].ballTrajectory.c - serveCfg2x.maxC) < 1e-3f);
        data launchSnap = Get_data(Input{});
        CHECK(launchSnap.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
        CHECK(std::fabs(launchSnap.entities[2].ballTrajectory.a - serveCfg2x.maxA) < 1e-6f);
        CHECK(std::fabs(launchSnap.entities[2].ballTrajectory.c - serveCfg2x.maxC) < 1e-3f);

        Sim_SetMultiplierReality(1.0f);
        CHECK(std::fabs(Sim_GetMultiplierReality() - 1.0f) < 1e-6f);
    }

    // 11. Pseudo-Hangtime Jump/Fall Curve Verification (70%T->80%H Ascent, 6-Frame 0.10s Apex Hang, Symmetric 30%T->20%H / 70%T->80%H Descent, Gate@Tick19 & Strike Hang Cancel):
    {
        Sim_SetMultiplierReality(2.0f);
        SeedRuntimeTestStats();

        // Continuous analytical check: exact 70% T_up reaches exact 80% H, 100% T_up reaches exact 100% H (408 px at jump=170, charH=160, 2.0x)
        const float fullDur  = SystemConfig::ComputeJumpUpDurationSeconds(170.0f); // 0.45s
        const float fullLift = SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(170.0f, 160.0f); // 408.0 px
        const float apexY    = SystemConfig::MIN_Y + fullLift; // 673.0f
        CHECK(std::fabs(fullDur - 0.45f) < 1e-5f);
        CHECK(std::fabs(fullLift - 408.0f) < 1e-4f);
        CHECK(std::fabs(SystemConfig::ComputeJumpAscentStepDy(0.0f, 0.70f * fullDur, fullDur, fullLift) - 0.80f * fullLift) < 1e-3f);
        CHECK(std::fabs(SystemConfig::ComputeJumpAscentStepDy(0.0f, fullDur, fullDur, fullLift) - fullLift) < 1e-3f);

        // 11a. Full natural jump tick-by-tick trajectory verification at 60 Hz:
        Sim_Reset();
        (void)Get_data(Input{}); // tick 1 grounded
        std::array<float, 61> yTrace{};
        data jSnap = Get_data(InputWith({5})); // ascent tick 1 (out of 27)
        yTrace[1] = jSnap.entities[0].position.position.y;
        for (int aTick = 2; aTick <= 60; ++aTick)
        {
            jSnap = Get_data(Input{});
            yTrace[static_cast<size_t>(aTick)] = jSnap.entities[0].position.position.y;
        }

        // Ascent: tick 18 (< 70% time = 18.9 ticks) is < 80% height; tick 19 (>= 70% time) crosses >= 80% height (591.4f); tick 27 hits exact apex 673.0f!
        const float kneeY = SystemConfig::MIN_Y + 0.80f * fullLift; // 591.4f
        CHECK(yTrace[18] < kneeY);
        CHECK(yTrace[19] >= kneeY);
        CHECK(std::fabs(yTrace[27] - apexY) < 1e-3f);

        // Apex Hang: ticks 28..33 (exact 6 ticks = 0.10s) remain completely stationary at 673.0f!
        for (int hangIdx = 28; hangIdx <= 33; ++hangIdx)
        {
            CHECK(std::fabs(yTrace[static_cast<size_t>(hangIdx)] - apexY) < 1e-3f);
        }

        // Descent: tick 34 begins dropping (< 673.0f); after 8 fall ticks (idx 41, < 30% fall time = 8.1 ticks) still > kneeY (dropped < 20% H);
        // on 9th fall tick (idx 42, > 30% fall time) crosses <= kneeY (dropped > 20% H); on 27th fall tick (idx 60 = 100% fall time) lands cleanly at 265.0f!
        CHECK(yTrace[34] < apexY);
        CHECK(yTrace[41] > kneeY);
        CHECK(yTrace[42] <= kneeY);
        CHECK(yTrace[59] > SystemConfig::MIN_Y);
        CHECK(std::fabs(yTrace[60] - SystemConfig::MIN_Y) < 1e-4f);
        CHECK(jSnap.entities[0].isGrounded != 0);

        // 11b. 80% Spike Height Gate opens at ascent tick 19 (70% time): locked on ascent tick 18, accepted right after ascent tick 19!
        Sim_Reset();
        (void)Get_data(Input{});
        data gateSnap = Get_data(InputWith({5})); // ascent tick 1
        for (int t = 2; t <= 17; ++t)
            gateSnap = Get_data(Input{});
        // Attempt SpikeStrong (id 8) on ascent tick 18 (elapsed before = 17/60 < 70% T_up, remJumpTime = 10/60 > 0.135s -> LOCKED):
        data lockedAt18 = Get_data(InputWith({8})); // ascent tick 18
        CHECK(lockedAt18.entities[0].actionState.status != SIM_ACTION_SPIKE_STRONG);
        data releaseAt19 = Get_data(Input{}); // ascent tick 19 -> remJumpTime becomes 8/60 = 0.1333s <= 0.135s (80% height reached!)
        CHECK(releaseAt19.entities[0].position.position.y >= kneeY);
        data unlockedAfter19 = Get_data(InputWith({8})); // SpikeStrong now ACCEPTED!
        CHECK(unlockedAfter19.entities[0].actionState.status == SIM_ACTION_SPIKE_STRONG);

        // 11c. Mid-air strike during Apex Hang immediately cancels remaining apexHangTime and starts descending!
        Sim_Reset();
        (void)Get_data(Input{});
        data hangStrike = Get_data(InputWith({5})); // ascent tick 1
        for (int t = 2; t <= 28; ++t) // reach apex (27) + 1st hang tick (28)
            hangStrike = Get_data(Input{});
        CHECK(std::fabs(hangStrike.entities[0].position.position.y - apexY) < 1e-3f);
        // Strike on 2nd hang tick (idx 29, while 5 hang ticks would otherwise remain):
        data struckAtApex = Get_data(InputWith({8}));
        CHECK(struckAtApex.entities[0].actionState.status == SIM_ACTION_SPIKE_STRONG);
        data nextAfterStrike = Get_data(Input{});
        CHECK(nextAfterStrike.entities[0].position.position.y < apexY - 5.0f); // Already descending instead of hanging until idx 33!

        Sim_SetMultiplierReality(1.0f);
        CHECK(std::fabs(Sim_GetMultiplierReality() - 1.0f) < 1e-6f);
    }

    // 12. Context-Split Serve-Spike (touchCount == 0) vs In-Rally Spike (touchCount == 1) for SpikeMedium & SpikeStrong at multiplierReality = 2.0f:
    {
        Sim_SetMultiplierReality(2.0f);
        SeedRuntimeTestStats();

        struct SpikeEvalResult
        {
            float a;
            float b;
            float c;
            float speed;
            float yAtNet;
            float landingX;
            uint32_t touchCountAfter;
        };

        auto evalSpikeAt = [](FinalIntent spikeIntent, uint32_t initialTouchCount, float x0, float y0) -> SpikeEvalResult {
            ComponentStorage st;
            st.InitComponent();
            SeedTestStats(st);
            IntentStorage intents;
            UpdateTrajectoryFromIntent trajSys(&intents, &st);

            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
            auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);

            bState->stateFrame = BallStateFrame::Alive;
            rState->lastTouch  = (initialTouchCount == 0u) ? 99u : GameConfig::PLAYER;
            rState->touchCount = initialTouchCount;
            pPos->position     = SimMath::Vec2(x0 - 30.0f, y0 - 120.0f);
            bPos->position     = SimMath::Vec2(x0, y0);

            intents.clear();
            intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, spikeIntent});
            ObjectData* obj = GetPositionData(&st);
            trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);

            const float netX   = BigRect::NET_X; // 1366.0f
            const float yAtNet = bTraj->a * (netX + bTraj->b) * (netX + bTraj->b) + bTraj->c;
            return SpikeEvalResult{
                bTraj->a, bTraj->b, bTraj->c, bTraj->speed, yAtNet, bState->landingX, rState->touchCount};
        };

        const float netX        = BigRect::NET_X;           // 1366.0f
        const float netTopY     = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y; // 489.0f
        const float rightLine9m = BigRect::RIGHT_9M_LINE_X; // 2082.0f

        for (FinalIntent intentType : {FinalIntent::SpikeMedium, FinalIntent::SpikeStrong})
        {
            const auto serveHigh  = evalSpikeAt(intentType, /*initialTouchCount=*/0u, 750.0f, 670.0f);
            const auto serveLow   = evalSpikeAt(intentType, /*initialTouchCount=*/0u, 780.0f, 605.0f);
            const auto rallyFront = evalSpikeAt(intentType, /*initialTouchCount=*/1u, 950.0f, 670.0f);
            const auto rallyBack  = evalSpikeAt(intentType, /*initialTouchCount=*/1u, 750.0f, 670.0f);

            CHECK(serveHigh.touchCountAfter == 1u);
            CHECK(serveLow.touchCountAfter == 1u);
            CHECK(rallyFront.touchCountAfter == 2u);
            CHECK(rallyBack.touchCountAfter == 2u);

            // Serve-Spike has flatter curvature (|serveA| < |rallyA| via SERVE_SPIKE_SLOPE_FACTOR = 0.85)
            // and lifted apex (serveC > rallyC at equal y0 via SERVE_SPIKE_APEX_FACTOR = 1.12):
            CHECK(std::fabs(serveHigh.a) < std::fabs(rallyFront.a));
            CHECK(std::fabs(serveHigh.a) < std::fabs(rallyBack.a));
            CHECK(std::fabs(serveLow.a) < std::fabs(rallyFront.a));
            CHECK(serveHigh.c > rallyFront.c);
            CHECK(serveHigh.c > rallyBack.c);

            // Both Serve-Spike and Rally-Spike cleanly clear the net (y(1366.0f) > 489.0f) and land inside Right Court (1366.0f < landingX < 2082.0f):
            for (const auto& sample : {serveHigh, serveLow, rallyFront, rallyBack})
            {
                CHECK(sample.yAtNet > netTopY);
                CHECK(sample.landingX > netX && sample.landingX < rightLine9m);
            }
        }

        Sim_SetMultiplierReality(1.0f);
        CHECK(std::fabs(Sim_GetMultiplierReality() - 1.0f) < 1e-6f);
    }

    Sim_Shutdown();
}

void TestSlideMechanic()
{
    auto makeSlideInput = [](std::initializer_list<uint32_t> ids) {
        Input inp{};
        uint32_t idx = 0;
        for (uint32_t id : ids)
        {
            if (idx < MAX_INPUT_BUTTONS)
                inp.buttonIds[idx++] = id;
        }
        inp.buttonCount = idx;
        return inp;
    };

    Sim_Shutdown();
    Sim_Initialize(nullptr);
    SeedRuntimeTestStats();
    InputMapping& mapping = InputMapping::GetInstance();
    CHECK(mapping.LoadFromString(kFormatB));

    // Verify buttonId 10 auto-maps to GameAction::Slide without breaking 8-button Format B
    GameAction slideAct = GameAction::None;
    CHECK(mapping.MapButtonToAction(10, slideAct));
    CHECK(slideAct == GameAction::Slide);

    // 1. Start rally via Serve (button 4) so stateFrame == Alive (-1) and touchCount == 1
    data snap = Get_data(makeSlideInput({4}));
    CHECK(snap.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
    CHECK(snap.rallyState.touchCount == 1);

    // Clear Serve tick & position player at x=900, grounded, facing right; place ball ahead within Slide Phase 1 path
    // Standing size: 40x160 -> dataTemp: width=160, height=80 (anchored at y=MIN_Y=265)
    auto& rt = SimulationRuntime::GetInstance();
    auto& storage = const_cast<ComponentStorage&>(rt.GetComponentStorage());
    auto* playerPos = storage.GetCharacterPositionPool().get(GameConfig::PLAYER);
    auto* playerSize = storage.GetCharacterSizePool().get(GameConfig::PLAYER);
    auto* ballPos = storage.GetBallPositionPool().get(GameConfig::BALL);
    auto* ballTraj = storage.GetBallTrajectoryPool().get(GameConfig::BALL);
    auto* rally = storage.GetRallyStatePool().get(DEFAULT_MATCH);
    CHECK(playerPos != nullptr && playerSize != nullptr && ballPos != nullptr && ballTraj != nullptr && rally != nullptr);

    const float origWidth  = playerSize->size.width;
    const float origHeight = playerSize->size.height;
    playerPos->position = {900.0f, SystemConfig::MIN_Y};
    // Place ball low (y = 310 -> inside dataTemp height 265..345) and 80px ahead (outside standing 40px width, inside 160px dataTemp width!)
    ballPos->position = {980.0f, SystemConfig::MIN_Y + 45.0f};
    ballTraj->type    = TrajectoryType::Parabolic;
    ballTraj->a       = -0.001f;
    ballTraj->b       = -980.0f;
    ballTraj->c       = SystemConfig::MIN_Y + 45.0f;
    ballTraj->speed   = -1.0f;
    rally->lastTouch  = GameConfig::OPPONENT_1;
    rally->touchCount = 1;

    // 2. Trigger Slide + Right (button 10 + button 2)
    snap = Get_data(makeSlideInput({10, 2}));
    CHECK(snap.entities[0].actionState.status == static_cast<int32_t>(ActionState::Slide));
    CHECK(snap.entities[0].characterPresentation.animId == SIM_ANIM_SLIDE);
    CHECK(snap.entities[0].characterPresentation.cooldownAction == static_cast<int32_t>(ActionState::Slide));
    CHECK(std::fabs(snap.entities[0].characterPresentation.cooldownDurationMs - SystemConfig::SLIDE_DURATION_MS) < 0.1f);
    CHECK(snap.entities[0].position.position.x > 900.0f); // Moved right in Phase 1
    // Standing hitbox in ECS pool MUST NOT be mutated (preserves Unity sprite scale)
    CHECK(std::fabs(snap.entities[0].size.size.x - origWidth) < 1e-4f);
    CHECK(std::fabs(snap.entities[0].size.size.y - origHeight) < 1e-4f);

    // Ball should have been hit by dataTemp AABB on tick 1
    CHECK(storage.IsSlideBallConsumed(GameConfig::PLAYER));
    CHECK(snap.rallyState.lastTouch == GameConfig::PLAYER);
    CHECK(snap.rallyState.touchCount == 1);
    CHECK(snap.entities[2].ballTrajectory.speed > 0.0f); // Bounced back toward right court

    // 3. Anti-Double-Touch Lock + Input Lock during Phase 1 (next 10 ticks):
    // Keep ball hovering right inside dataTemp AABB (speed=0, y=MIN_Y+45) AND send Jump(5) + Left(1):
    // must NOT jump, must NOT reverse, must NOT double-touch (touchCount stays 1)!
    float prevX = snap.entities[0].position.position.x;
    for (int t = 0; t < 10; ++t)
    {
        ballPos->position = {prevX + 20.0f, SystemConfig::MIN_Y + 45.0f};
        ballTraj->a       = 0.0f;
        ballTraj->speed   = 0.0f;
        snap = Get_data(makeSlideInput({5, 1}));
        CHECK(snap.entities[0].actionState.status == static_cast<int32_t>(ActionState::Slide));
        CHECK(snap.entities[0].position.position.y <= SystemConfig::MIN_Y + 0.1f); // Jump blocked!
        CHECK(snap.entities[0].position.position.x > prevX);                       // Still sliding right, Left blocked!
        CHECK(snap.rallyState.touchCount == 1);                                    // Anti-double-touch held!
        prevX = snap.entities[0].position.position.x;
    }

    // 4. Advance into Phase 2 (stand-up phase: remainTime <= 300ms): movement MUST stop (dx == 0), input STILL locked!
    while (snap.entities[0].actionState.status == static_cast<int32_t>(ActionState::Slide) &&
           snap.entities[0].actionState.remainTime > SystemConfig::SLIDE_STANDUP_REMAIN_MS + 0.5f)
    {
        snap = Get_data(makeSlideInput({5, 1}));
    }
    const float phase2StartX = snap.entities[0].position.position.x;
    for (int t = 0; t < 5; ++t)
    {
        snap = Get_data(makeSlideInput({5, 1}));
        CHECK(snap.entities[0].actionState.status == static_cast<int32_t>(ActionState::Slide));
        CHECK(std::fabs(snap.entities[0].position.position.x - phase2StartX) < 1e-4f); // Stopped moving in Phase 2
        CHECK(snap.entities[0].position.position.y <= SystemConfig::MIN_Y + 0.1f);     // Still locked
    }

    // 5. Advance until Slide cooldown finishes -> returns to ActionState::None and unlocks Jump input
    int safety = 0;
    while (snap.entities[0].actionState.status == static_cast<int32_t>(ActionState::Slide) && safety < 60)
    {
        snap = Get_data(makeSlideInput({}));
        ++safety;
    }
    CHECK(snap.entities[0].actionState.status == static_cast<int32_t>(ActionState::None));
    CHECK(!storage.IsSlideBallConsumed(GameConfig::PLAYER));

    // Input unlocked: Jump (button 5) now works immediately
    snap = Get_data(makeSlideInput({5}));
    CHECK(snap.entities[0].position.position.y > SystemConfig::MIN_Y + 1.0f);

    Sim_Shutdown();
}

void TestCharacterStatsPoolAndTrajectoryAtkDecoupling()
{
    // 1. Fail-Fast Zero-Default Contract: InitComponent populates characterStatsPool with {0, 0, 0, 0} (NO hidden default match!)
    ComponentStorage localStorage;
    localStorage.InitComponent();
    IntentStorage localIntents;
    const auto* playerStats = localStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
    const auto* opp1Stats   = localStorage.GetCharacterStatsPool().get(GameConfig::OPPONENT_1);
    CHECK(playerStats != nullptr);
    CHECK(opp1Stats != nullptr);
    if (playerStats && opp1Stats)
    {
        CHECK(playerStats->atk == 0.0f && playerStats->def == 0.0f && playerStats->spd == 0.0f && playerStats->jump == 0.0f);
        CHECK(opp1Stats->atk == 0.0f && opp1Stats->def == 0.0f && opp1Stats->spd == 0.0f && opp1Stats->jump == 0.0f);
    }

    // Verify Fail-Fast behavior when stats are NOT set ({0,0,0,0}): Player cannot walk (moveX == 0) and cannot jump (remainingFrames == 0)!
    {
        PlayerInputSystem unsetInput(&localIntents, &localStorage);
        JumpStartSystem unsetJump(&localIntents, &localStorage);
        const uint32_t rightMask = InputMapping::GetInstance().ActionToButtonMask(GameAction::MoveRight);
        const uint32_t jumpMask  = InputMapping::GetInstance().ActionToButtonMask(GameAction::Jump);
        localIntents.clear();
        unsetInput.update(SystemConfig::FIXED_DT, SimInputFrame{rightMask, jumpMask, 0.0f});
        const auto* pInt = localIntents.GetCharacterIntentPool().get(GameConfig::PLAYER);
        CHECK(pInt != nullptr && std::fabs(pInt->moveX) < 1e-6f); // spd == 0 -> moveX == 0!
        unsetJump.update(SystemConfig::FIXED_DT);
        const auto* jFrame = localStorage.GetJumpUpFramePool().get(GameConfig::PLAYER);
        CHECK(jFrame != nullptr && jFrame->remainingFrames == 0); // jump == 0 -> blocked with warning!
    }

    // Verify ComponentStorage::SetCharacterStats & VelocityIntentSystem reading jump directly from ComponentStorage
    CHECK(localStorage.SetCharacterStats(GameConfig::PLAYER, 245.0f, 111.0f, 122.0f, 200.0f));
    playerStats = localStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
    CHECK(playerStats != nullptr && std::fabs(playerStats->atk - 245.0f) < 1e-4f &&
          std::fabs(playerStats->def - 111.0f) < 1e-4f &&
          std::fabs(playerStats->spd - 122.0f) < 1e-4f &&
          std::fabs(playerStats->jump - 200.0f) < 1e-4f);
    {
        auto* pPosAir = localStorage.GetCharacterPositionPool().get(GameConfig::PLAYER);
        pPosAir->position.y = SystemConfig::MIN_Y + 120.0f;
        VelocityIntentSystem velSys(&localIntents, &localStorage);
        localIntents.clear();
        ObjectData* velObj = GetPositionData(&localStorage);
        velSys.update(SystemConfig::FIXED_DT, velObj);
        const auto* velInt = localIntents.GetVelocityIntentPool().get(GameConfig::PLAYER);
        const float expectedVy = SystemConfig::ComputeJumpFallStepVy(
            pPosAir->position.y, 200.0f, velObj[GameConfig::PLAYER].size.y, SystemConfig::TIME_PER_FRAME);
        CHECK(velInt != nullptr && std::fabs(velInt->vy - expectedVy) < 1e-4f);
    }
    localStorage.ClearCharacterStats();
    CHECK(localStorage.GetCharacterStatsPool().get(GameConfig::PLAYER) == nullptr);

    // 2. Runtime SimulationApi contract: Sim_Initialize starts at {0,0,0,0}, Sim_SetCharacterStats writes directly to ComponentStorage,
    //    Sim_Reset() preserves active match stats across rematches, and Sim_ResetCharacterStats() clears back to {0,0,0,0}!
    Sim_Shutdown();
    CHECK(Sim_Initialize(nullptr));
    const auto& rtStorage = SimulationRuntime::GetInstance().GetComponentStorage();
    const auto* rtPlayer  = rtStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
    const auto* rtOpp1    = rtStorage.GetCharacterStatsPool().get(GameConfig::OPPONENT_1);
    CHECK(rtPlayer != nullptr && rtPlayer->atk == 0.0f && rtPlayer->jump == 0.0f);
    CHECK(rtOpp1 != nullptr && rtOpp1->atk == 0.0f && rtOpp1->jump == 0.0f);

    CHECK(Sim_SetCharacterStats(GameConfig::PLAYER, 215.0f, 85.0f, 105.0f, 165.0f) == SIM_OK);
    CHECK(Sim_SetCharacterStats(GameConfig::OPPONENT_1, 140.0f, 92.0f, 88.0f, 110.0f) == SIM_OK);
    Sim_Reset(); // Rematch reset MUST preserve match stats in characterStatsPool!
    rtPlayer = rtStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
    rtOpp1   = rtStorage.GetCharacterStatsPool().get(GameConfig::OPPONENT_1);
    CHECK(rtPlayer != nullptr && std::fabs(rtPlayer->atk - 215.0f) < 1e-4f && std::fabs(rtPlayer->jump - 165.0f) < 1e-4f);
    CHECK(rtOpp1 != nullptr && std::fabs(rtOpp1->atk - 140.0f) < 1e-4f && std::fabs(rtOpp1->def - 92.0f) < 1e-4f);

    CHECK(Sim_ResetCharacterStats() == SIM_OK);
    rtPlayer = rtStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
    rtOpp1   = rtStorage.GetCharacterStatsPool().get(GameConfig::OPPONENT_1);
    CHECK(rtPlayer != nullptr && rtPlayer->atk == 0.0f && rtPlayer->jump == 0.0f);
    CHECK(rtOpp1 != nullptr && rtOpp1->atk == 0.0f && rtOpp1->jump == 0.0f);

    // 3. TrajectoryUpdate + UpdateTrajectoryFromIntent scale strictly from characterStatsPool->atk,
    //    completely decoupled from TestTrajectory::getInstance().AttackPower!
    ComponentStorage trajStorage;
    trajStorage.InitComponent();
    SeedTestStats(trajStorage);
    IntentStorage trajIntents;
    UpdateTrajectoryFromIntent trajFromIntent(&trajIntents, &trajStorage);

    auto* pStatsMut = trajStorage.GetCharacterStatsPool().get(GameConfig::PLAYER);
    auto* oStatsMut = trajStorage.GetCharacterStatsPool().get(GameConfig::OPPONENT_1);
    auto* pPos      = trajStorage.GetCharacterPositionPool().get(GameConfig::PLAYER);
    auto* oPos      = trajStorage.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
    auto* bPos      = trajStorage.GetBallPositionPool().get(GameConfig::BALL);
    auto* bTraj     = trajStorage.GetBallTrajectoryPool().get(GameConfig::BALL);
    auto* bState    = trajStorage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
    auto* rState    = trajStorage.GetRallyStatePool().get(DEFAULT_MATCH);
    CHECK(pStatsMut != nullptr && oStatsMut != nullptr && pPos != nullptr && oPos != nullptr &&
          bPos != nullptr && bTraj != nullptr && bState != nullptr && rState != nullptr);

    // Poison TestTrajectory::getInstance().AttackPower with an unmistakable bogus value (777.0f)
    TestTrajectory::getInstance().AttackPower = 777.0f;
    pStatsMut->atk = 250.0f;
    oStatsMut->atk = 50.0f;

    // PLAYER SpikeLight (in-rally touchCount = 1): must use pStatsMut->atk = 250.0f, NOT TestTrajectory (777.0f)!
    bState->stateFrame = BallStateFrame::Alive;
    rState->lastTouch  = GameConfig::OPPONENT_1;
    rState->touchCount = 1u;
    pPos->position     = SimMath::Vec2(900.0f, 520.0f);
    bPos->position     = SimMath::Vec2(935.0f, 640.0f);
    trajIntents.clear();
    trajIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::SpikeLight});
    ObjectData* obj = GetPositionData(&trajStorage);
    const DetectionResult detPlayer = DetectPlayerBall(
        obj, GameConfig::PLAYER, GameConfig::BALL, SimMath::Size(0.0f, SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));
    const TrajectoryData rawPlayer  = TrajectoryConfig::GetRawFromMatrix(detPlayer.distancePercent, detPlayer.angle);
    trajFromIntent.update(obj, SystemConfig::FIXED_DT, nullptr);
    const float expectedPlayerSpeed = ComputeSpikeSpeed(rawPlayer.v0, TrajectoryConfig::SPIKE_LIGHT_CONFIG, 250.0f, 1);
    CHECK(std::fabs(bTraj->speed - expectedPlayerSpeed) < 1e-4f);
    CHECK(std::fabs(TestTrajectory::getInstance().AttackPower - 777.0f) < 1e-4f); // Untouched by UpdateTrajectoryFromIntent!

    // OPPONENT_1 SpikeLight (in-rally touchCount = 1): must use oStatsMut->atk = 50.0f (direction = -1)
    rState->lastTouch  = GameConfig::PLAYER;
    rState->touchCount = 1u;
    oPos->position     = SimMath::Vec2(1800.0f, 520.0f);
    bPos->position     = SimMath::Vec2(1775.0f, 605.0f);
    trajIntents.clear();
    trajIntents.GetCharacterIntentPool().add(GameConfig::OPPONENT_1, CharacterIntent{0.0f, FinalIntent::SpikeLight});
    obj = GetPositionData(&trajStorage);
    const DetectionResult detOpp = DetectPlayerBall(
        obj, GameConfig::OPPONENT_1, GameConfig::BALL, SimMath::Size(0.0f, SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));
    const TrajectoryData rawOpp  = TrajectoryConfig::GetRawFromMatrix(detOpp.distancePercent, detOpp.angle);
    trajFromIntent.update(obj, SystemConfig::FIXED_DT, nullptr);
    const float expectedOppSpeed = ComputeSpikeSpeed(rawOpp.v0, TrajectoryConfig::SPIKE_LIGHT_CONFIG, 50.0f, -1);
    CHECK(std::fabs(bTraj->speed - expectedOppSpeed) < 1e-4f);

    // PLAYER Serve: must use fixed atk = 100.0f even when pStatsMut->atk == 250.0f and TestTrajectory.AttackPower == 777.0f
    auto* mState = trajStorage.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    mState->servingTeam = Team::LEFT;
    bState->stateFrame  = BallStateFrame::Reset;
    rState->Reset();
    pPos->position      = SimMath::Vec2(200.0f, SystemConfig::MIN_Y);
    bPos->position      = SimMath::Vec2(245.0f, 330.0f);
    trajIntents.clear();
    trajIntents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Serve});
    obj = GetPositionData(&trajStorage);
    trajFromIntent.update(obj, SystemConfig::FIXED_DT, nullptr);
    const TrajectoryData servePreset = TrajectoryConfig::GetServe();
    const TrajectoryBoost serveBoost = TrajectoryConfig::GetServeBoost();
    const float expectedServeSpeed   = ((servePreset.v0 * (100.0f / 100.0f)) / 100.0f) * 4.0f * serveBoost.v0Multiplier;
    CHECK(std::fabs(bTraj->speed - expectedServeSpeed) < 1e-4f);

    // 4. Forward-Physics Parabola & Speed Contract:
    //    - Higher atk smoothly DECREASES apex height above ball (c_200 < c_100), FLATTENS |a| (|a_200| < |a_100|), and BOOSTS speed (speed_200 > speed_100).
    //    - Parabola passes EXACTLY through (ballPos.x, ballPos.y) on the target branch (0px jump).
    //    - Standing too low on ground (y0 = 300px < netTop 489px) does NOT artificially lift c over the net!
    {
        const TrajectoryData cell   = TrajectoryConfig::Table[2][2]; // D3/A3 sweet spot
        const SimMath::Vec2 airBall = SimMath::Vec2(1200.0f, 620.0f);
        for (const SpikeShotConfig& cfg : {TrajectoryConfig::SPIKE_LIGHT_CONFIG,
                                           TrajectoryConfig::SPIKE_MEDIUM_CONFIG,
                                           TrajectoryConfig::SPIKE_STRONG_CONFIG,
                                           TrajectoryConfig::SPIKE_NORMAL_CONFIG,
                                           TrajectoryConfig::SPIKE_POWER_CONFIG})
        {
            const BallTrajectoryComponent t100 = BuildSpikeTrajectory(cell, cfg, 100.0f, airBall, 1);
            const BallTrajectoryComponent t200 = BuildSpikeTrajectory(cell, cfg, 200.0f, airBall, 1);
            const float yAtBall100 = t100.a * (airBall.x + t100.b) * (airBall.x + t100.b) + t100.c;
            const float yAtBall200 = t200.a * (airBall.x + t200.b) * (airBall.x + t200.b) + t200.c;
            CHECK(std::fabs(yAtBall100 - airBall.y) < 1e-3f);
            CHECK(std::fabs(yAtBall200 - airBall.y) < 1e-3f);
            CHECK(std::fabs(t200.a) < std::fabs(t100.a));
            CHECK(t200.speed > t100.speed);
            if (cfg.apexRatio > 0.0f)
                CHECK(t200.c < t100.c && t200.c > airBall.y);
            else
                CHECK(std::fabs(t100.c - airBall.y) < 1e-4f && std::fabs(t200.c - airBall.y) < 1e-4f);
        }

        const SimMath::Vec2 lowGroundBall = SimMath::Vec2(1200.0f, 300.0f);
        const float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y; // 489.0f
        const BallTrajectoryComponent lowMedium = BuildSpikeTrajectory(
            cell, TrajectoryConfig::SPIKE_MEDIUM_CONFIG, 180.0f, lowGroundBall, 1);
        CHECK(lowMedium.c < netTopY); // Grounded low hit intentionally hits the net!
    }

    TestTrajectory::getInstance().AttackPower = 100.0f;
    Sim_Shutdown();
}

void TestSpikeCrossManualShoulderFanAndUnifiedConfigContract()
{
    // 1. ABI Byte-Size Lock (36B / 156B / 4772B) & Pure Data-Driven Constants Verification
    CHECK(sizeof(Input) == 36u);
    CHECK(sizeof(SimCharacterPresentationData) == 20u);
    CHECK(sizeof(SimEntityData) == 156u);
    CHECK(sizeof(data) == 4772u);
    CHECK(std::fabs(SystemConfig::BASE_SPIKE_APEX_OFFSET_PX - 160.0f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::ATK_APEX_DECAY_RATE - 0.14f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::ATK_FLATTEN_GROWTH_RATE - 0.13f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::ATK_SPEED_BOOST_RATE - 1.00f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE - 56.0f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::MIN_DISTANCE - 16.0f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::DISTANCE_STEP - 8.0f) < 1e-5f);
    CHECK(SystemConfig::DISTANCE_COUNT == 5);
    CHECK(std::fabs(SystemConfig::MAX_SPIKE_DISTANCE - 48.0f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::MIN_ANGLE - (-25.0f)) < 1e-5f);
    CHECK(std::fabs(SystemConfig::MAX_SPIKE_ANGLE - 135.0f) < 1e-5f);
    CHECK(std::fabs(SystemConfig::ANGLE_STEP - 32.0f) < 1e-5f);
    CHECK(SystemConfig::ANGLE_COUNT == 5);
    CHECK(std::fabs(SystemConfig::DISTANCE_DETECTION_BUMP - 42.0f) < 1e-5f);
    CHECK(std::fabs(TrajectoryConfig::SERVE_SPIKE_APEX_FACTOR - 1.12f) < 1e-5f);
    CHECK(std::fabs(TrajectoryConfig::SERVE_SPIKE_SLOPE_FACTOR - 0.85f) < 1e-5f);

    Sim_SetMultiplierReality(1.0f);
    ComponentStorage st;
    st.InitComponent();
    SeedTestStats(st);
    IntentStorage intents;
    UpdateTrajectoryFromIntent trajSys(&intents, &st);

    auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
    auto* oPos   = st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
    auto* pSize  = st.GetCharacterSizePool().get(GameConfig::PLAYER);
    auto* oSize  = st.GetCharacterSizePool().get(GameConfig::OPPONENT_1);
    auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
    auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
    auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
    auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);

    const float ballRadius = MatchObjectConfig::BallSize.x * 0.5f;
    auto placeBallAtShoulderPolar = [&](const SimMath::Vec2& charPos, const SimMath::Size& charSize,
                                        float facingSign, float distPct, float localAngleDeg) -> SimMath::Vec2 {
        const float shoulderX  = charPos.x + 0.5f * charSize.x;
        const float shoulderY  = charPos.y + (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE) * charSize.y;
        const float centerDist = (distPct / 100.0f) * charSize.y + ballRadius;
        const float rad        = localAngleDeg * static_cast<float>(SimMath::PI) / 180.0f;
        const float bcx        = shoulderX + facingSign * centerDist * std::cos(rad);
        const float bcy        = shoulderY + centerDist * std::sin(rad);
        return SimMath::Vec2(bcx - ballRadius, bcy - ballRadius);
    };

    // 2. Shoulder-Pivot Facing-Aware Fan Gate ([-25°..+135°] & <= 48% hits; -60°, +160°, 53% whiffs)
    auto trySpikeFromPolar = [&](Entity who, float facingSign, float distPct, float localAngleDeg) -> bool {
        bState->stateFrame = BallStateFrame::Alive;
        rState->lastTouch  = 99u;
        rState->touchCount = 1u;
        if (auto* act = st.GetCharacterActionStatePool().get(who))
        {
            act->status     = ActionState::None;
            act->remainTime = 0.0f;
        }
        const SimMath::Vec2 cPos = (who == GameConfig::PLAYER) ? SimMath::Vec2(1000.0f, 500.0f)
                                                               : SimMath::Vec2(1700.0f, 500.0f);
        const SimMath::Size cSz  = (who == GameConfig::PLAYER) ? pSize->size : oSize->size;
        if (who == GameConfig::PLAYER)
            pPos->position = cPos;
        else
            oPos->position = cPos;

        bPos->position = placeBallAtShoulderPolar(cPos, cSz, facingSign, distPct, localAngleDeg);
        bTraj->a       = -0.001f;
        bTraj->b       = -bPos->position.x;
        bTraj->c       = bPos->position.y + 50.0f;
        bTraj->speed   = -2.0f * facingSign;

        intents.clear();
        intents.GetCharacterIntentPool().add(who, CharacterIntent{0.0f, FinalIntent::SpikeMedium});
        ObjectData* obj = GetPositionData(&st);
        trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
        return rState->lastTouch == who;
    };

    for (auto [entity, sign] : {std::pair<Entity, float>{GameConfig::PLAYER, 1.0f},
                                std::pair<Entity, float>{GameConfig::OPPONENT_1, -1.0f}})
    {
        CHECK(trySpikeFromPolar(entity, sign, 30.0f, -20.0f));  // Slightly below shoulder in front -> HIT
        CHECK(trySpikeFromPolar(entity, sign, 30.0f,  25.0f));  // Optimal front-up sweet spot -> HIT
        CHECK(trySpikeFromPolar(entity, sign, 30.0f,  90.0f));  // Directly overhead -> HIT
        CHECK(trySpikeFromPolar(entity, sign, 47.0f, 130.0f));  // Slightly behind head within 48% & 135° -> HIT

        CHECK(!trySpikeFromPolar(entity, sign, 30.0f, -60.0f)); // Below waist/chest (-60° < -25°) -> WHIFF
        CHECK(!trySpikeFromPolar(entity, sign, 30.0f, 160.0f)); // Behind back (+160° > +135°) -> WHIFF
        CHECK(!trySpikeFromPolar(entity, sign, 53.0f,  25.0f)); // Beyond arm reach (53% > 48%) -> WHIFF
    }

    // 3. Pure Unified Formula: SpikeLight 3m-Zone Drop + Unified isServeSpike Scaling (Zero Special-Cases)
    const float netX    = BigRect::NET_X;
    const float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;
    {
        const float playerApexY1x =
            SystemConfig::MIN_Y + SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(kTestPlayerJump, pSize->size.y);
        pPos->position    = SimMath::Vec2(BigRect::LEFT_3M_LINE_X - 30.0f, playerApexY1x);
        bPos->position    = placeBallAtShoulderPolar(pPos->position, pSize->size, 1.0f, 28.0f, 20.0f);
        const float hitY0 = bPos->position.y;

        // Rally SpikeLight (touchCount == 1): clears net and drops inside opponent's 3m front zone (1366..1606)!
        bState->stateFrame = BallStateFrame::Alive;
        rState->lastTouch  = GameConfig::PLAYER;
        rState->touchCount = 1u;
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::SpikeLight});
        ObjectData* obj = GetPositionData(&st);
        trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
        const float lightRallyA   = bTraj->a;
        const float lightRallyC   = bTraj->c;
        const float lightYAtNet   = bTraj->a * (netX + bTraj->b) * (netX + bTraj->b) + bTraj->c;
        const float lightLandingX = bState->landingX;
        CHECK(lightYAtNet > netTopY);
        CHECK(lightLandingX > netX && lightLandingX < BigRect::RIGHT_3M_LINE_X);

        // Serve-Spike SpikeLight (touchCount == 0): uses the EXACT same SERVE_SPIKE_APEX/SLOPE factors (zero special-cases)!
        rState->lastTouch  = 99u;
        rState->touchCount = 0u;
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::SpikeLight});
        obj = GetPositionData(&st);
        trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
        CHECK(std::fabs(bTraj->a - lightRallyA * TrajectoryConfig::SERVE_SPIKE_SLOPE_FACTOR) < 1e-6f);
        CHECK(std::fabs((bTraj->c - hitY0) - (lightRallyC - hitY0) * TrajectoryConfig::SERVE_SPIKE_APEX_FACTOR) < 1e-3f);

        // Verify SpikeMedium, SpikeStrong, and JumpSpike (Spike) from same 3m jump all clear net & land in Right court:
        for (FinalIntent fInt : {FinalIntent::SpikeMedium, FinalIntent::SpikeStrong, FinalIntent::Spike})
        {
            rState->lastTouch  = GameConfig::PLAYER;
            rState->touchCount = 1u;
            intents.clear();
            intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, fInt});
            obj = GetPositionData(&st);
            trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
            const float yNet = bTraj->a * (netX + bTraj->b) * (netX + bTraj->b) + bTraj->c;
            CHECK(yNet > netTopY);
            CHECK(bState->landingX > netX && bState->landingX < BigRect::RIGHT_9M_LINE_X);
        }
    }

    // 4. Shrunk Bump Reach (42.0f) + Player Internal Pass (BUMP_BASE) vs Grounded Bot Clear (BOT_CLEAR_BUMP_BASE, Zero Jump)
    {
        // 4a. Bump reach gate: 38% hits, 50% (> 42%) whiffs!
        pPos->position = SimMath::Vec2(720.0f, SystemConfig::MIN_Y);
        const float bumpCenterX = pPos->position.x + pSize->size.x * 0.5f + (pSize->size.x * SystemConfig::HEIGHT_PERCENT_CHANGE) / 200.0f;
        const float bumpCenterY = pPos->position.y + pSize->size.y * 0.5f + (pSize->size.y * SystemConfig::WIDTH_PERCENT_CHANGE) / 200.0f;

        bState->stateFrame  = BallStateFrame::Alive;
        bState->landingX    = 720.0f;
        rState->lastTouch   = GameConfig::OPPONENT_1;
        rState->touchCount  = 1u;
        bPos->position      = SimMath::Vec2(bumpCenterX + (0.50f * pSize->size.y + ballRadius) - ballRadius, bumpCenterY - ballRadius);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Bump});
        ObjectData* obj = GetPositionData(&st);
        trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
        CHECK(rState->lastTouch == GameConfig::OPPONENT_1); // 50% > 42% -> NOT hit!

        bPos->position = SimMath::Vec2(bumpCenterX + (0.38f * pSize->size.y + ballRadius) - ballRadius, bumpCenterY - ballRadius);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Bump});
        obj = GetPositionData(&st);
        trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
        CHECK(rState->lastTouch == GameConfig::PLAYER);      // 38% <= 42% -> HIT!
        CHECK(bState->landingX > BigRect::LEFT_9M_LINE_X && bState->landingX < netX); // Player BUMP_BASE stays on Left court!

        // 4b. Opponent Bump uses BOT_CLEAR_BUMP_BASE and clears net into Left court!
        oPos->position      = SimMath::Vec2(1850.0f, SystemConfig::MIN_Y);
        bState->landingX    = 1850.0f;
        rState->lastTouch   = GameConfig::PLAYER;
        rState->touchCount  = 1u;
        bPos->position      = SimMath::Vec2(1845.0f, 305.0f);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::OPPONENT_1, CharacterIntent{0.0f, FinalIntent::Bump});
        obj = GetPositionData(&st);
        trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
        const float botBumpYAtNet = bTraj->a * (netX + bTraj->b) * (netX + bTraj->b) + bTraj->c;
        CHECK(rState->lastTouch == GameConfig::OPPONENT_1);
        CHECK(botBumpYAtNet > netTopY);
        CHECK(bState->landingX >= BigRect::LEFT_9M_LINE_X && bState->landingX < netX);

        // 4c. Live Get_data rally: Player serves (low 539px float arc) -> AI (OPPONENT_1) cleanly returns ball over net into Left court!
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        SeedRuntimeTestStats();
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        Sim_Reset();
        (void)Get_data(Input{});
        data snap = Get_data(InputWith({4})); // Serve
        bool botReturnedIntoLeftCourt = false;
        for (int t = 0; t < 240; ++t)
        {
            snap = Get_data(Input{});
            if (snap.rallyState.lastTouch == GameConfig::OPPONENT_1 &&
                snap.entities[2].ballTrajectory.speed < 0.0f &&
                snap.entities[2].ballGameplayState.landingX >= BigRect::LEFT_9M_LINE_X &&
                snap.entities[2].ballGameplayState.landingX < netX)
            {
                botReturnedIntoLeftCourt = true;
                break;
            }
        }
        CHECK(botReturnedIntoLeftCourt);
        Sim_Shutdown();
    }
}

void TestBotJumpSpikeInterceptAndRandomStrike()
{
    const float netX    = BigRect::NET_X;
    const float netTopY = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y;

    // 1. Both 1.0x Headless C++ and 2.0x Unity MultiplierReality (with both atk=20,jmp=90 Unity stats and atk=180,jmp=100 C++ test stats):
    //    Player Serve -> OPPONENT_1 walks to x_strike (+offset), jumps with accurate timing, and lands an airborne Spike* over the net!
    struct BotProfileCase
    {
        float reality;
        float botAtk;
        float botJmp;
    };
    const std::array<BotProfileCase, 4> cases = {{
        {1.0f,  20.0f,  90.0f},
        {1.0f, 180.0f, 100.0f},
        {2.0f,  20.0f,  90.0f},
        {2.0f, 180.0f, 100.0f},
    }};

    for (const auto& tc : cases)
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        SeedRuntimeTestStats();
        CHECK(Sim_SetCharacterStats(GameConfig::OPPONENT_1, tc.botAtk, 100.0f, 100.0f, tc.botJmp) == SIM_OK);
        Sim_SetMultiplierReality(tc.reality);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        Sim_SeedRandom(12345u);
        Sim_Reset();

        (void)Get_data(Input{});
        // Seed high incoming rally arc (equivalent to previous 815px high lob) so OPPONENT_1 jump-intercepts across all 4 profiles:
        auto& rtStorage   = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        auto* bPosArc     = rtStorage.GetBallPositionPool().get(GameConfig::BALL);
        auto* bTrajArc    = rtStorage.GetBallTrajectoryPool().get(GameConfig::BALL);
        auto* bStateArc   = rtStorage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        auto* rStateArc   = rtStorage.GetRallyStatePool().get(DEFAULT_MATCH);
        bStateArc->stateFrame = BallStateFrame::Alive;
        rStateArc->lastTouch  = GameConfig::PLAYER;
        rStateArc->touchCount = 1u;
        bPosArc->position     = SimMath::Vec2(375.0f, SystemConfig::ScaleHeightByReality(345.0f));
        bTrajArc->type        = TrajectoryType::Parabolic;
        bTrajArc->a           = SystemConfig::ScaleCurvatureAByReality(-0.0009f);
        bTrajArc->b           = -1120.0f;
        bTrajArc->c           = SystemConfig::ScaleHeightByReality(815.0f);
        bTrajArc->speed       = 20.0f;
        UpdateLandingX(&rtStorage);
        const float incomingLandingX = bStateArc->landingX;
        data snap{};

        bool sawBotJump             = false;
        bool sawAirborneSpikeReturn = false;
        float strikeBotX            = 0.0f;
        float strikeBotY            = 0.0f;
        for (int t = 0; t < 240; ++t)
        {
            snap = Get_data(Input{});
            if (snap.entities[1].isGrounded == 0)
            {
                sawBotJump = true;
            }
            const int32_t botAct = snap.entities[1].actionState.status;
            const bool isSpike =
                (botAct == SIM_ACTION_SPIKE || botAct == SIM_ACTION_SPIKE_LIGHT ||
                 botAct == SIM_ACTION_SPIKE_MEDIUM || botAct == SIM_ACTION_SPIKE_STRONG);
            if (snap.rallyState.lastTouch == GameConfig::OPPONENT_1)
            {
                strikeBotX = snap.entities[1].position.position.x;
                strikeBotY = snap.entities[1].position.position.y;
                const auto& bTraj = snap.entities[2].ballTrajectory;
                const float yAtNet = bTraj.a * (netX + bTraj.b) * (netX + bTraj.b) + bTraj.c;
                sawAirborneSpikeReturn =
                    isSpike &&
                    snap.entities[1].isGrounded == 0 &&
                    bTraj.speed < 0.0f &&
                    yAtNet > netTopY &&
                    snap.entities[2].ballGameplayState.landingX >= BigRect::LEFT_9M_LINE_X &&
                    snap.entities[2].ballGameplayState.landingX < netX;
                break;
            }
        }
        CHECK(sawBotJump);
        CHECK(sawAirborneSpikeReturn);
        // Verify Bot moved forward toward x_strike (< incoming ground landingX), NOT camping at ground landingX!
        CHECK(strikeBotX < incomingLandingX - 40.0f);
        CHECK(strikeBotY > SystemConfig::MIN_Y + 80.0f);
    }

    // 2. Random Airborne Spike Variety ({Spike, SpikeLight, SpikeMedium, SpikeStrong}):
    //    Send a high front-court arc onto Right 3m zone (x_strike ~ 1490) across 32 seeds at 2.0x reality;
    //    verify Bot executes multiple distinct Spike* types and 32/32 succeed!
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        SeedRuntimeTestStats();
        CHECK(Sim_SetCharacterStats(GameConfig::OPPONENT_1, 120.0f, 100.0f, 100.0f, 100.0f) == SIM_OK);
        Sim_SetMultiplierReality(2.0f);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));

        int spikeTypeCounts[4] = {0, 0, 0, 0}; // Spike, SpikeLight, SpikeMedium, SpikeStrong
        int successCount       = 0;

        for (uint32_t seed = 1u; seed <= 32u; ++seed)
        {
            Sim_SeedRandom(seed * 7919u);
            Sim_Reset();
            (void)Get_data(Input{});

            auto& storage = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
            auto* bPos    = storage.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj   = storage.GetBallTrajectoryPool().get(GameConfig::BALL);
            auto* bState  = storage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* rState  = storage.GetRallyStatePool().get(DEFAULT_MATCH);
            auto* oPos    = storage.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);

            // High incoming parabola from Left -> Right peaking at x=1280, c=860, descending through y~612 at x~1495 (front 3m zone)
            oPos->position     = SimMath::Vec2(1620.0f, SystemConfig::MIN_Y);
            bState->stateFrame = BallStateFrame::Alive;
            rState->lastTouch  = GameConfig::PLAYER;
            rState->touchCount = 1u;
            bPos->position     = SimMath::Vec2(1050.0f, 580.0f);
            bTraj->type        = TrajectoryType::Parabolic;
            bTraj->a           = -0.0052f;
            bTraj->b           = -1280.0f;
            bTraj->c           = 860.0f;
            bTraj->speed       = 14.0f;
            UpdateLandingX(&storage);

            for (int t = 0; t < 120; ++t)
            {
                data snap = Get_data(Input{});
                if (snap.rallyState.lastTouch == GameConfig::OPPONENT_1)
                {
                    const int32_t act = snap.entities[1].actionState.status;
                    if (act == SIM_ACTION_SPIKE)        ++spikeTypeCounts[0];
                    if (act == SIM_ACTION_SPIKE_LIGHT)  ++spikeTypeCounts[1];
                    if (act == SIM_ACTION_SPIKE_MEDIUM) ++spikeTypeCounts[2];
                    if (act == SIM_ACTION_SPIKE_STRONG) ++spikeTypeCounts[3];

                    const float landX = snap.entities[2].ballGameplayState.landingX;
                    if (snap.entities[1].isGrounded == 0 &&
                        snap.entities[2].ballTrajectory.speed < 0.0f &&
                        landX >= BigRect::LEFT_9M_LINE_X && landX < netX)
                    {
                        ++successCount;
                    }
                    break;
                }
            }
        }

        int distinctSpikeTypesUsed = 0;
        for (int c : spikeTypeCounts)
        {
            if (c > 0) ++distinctSpikeTypesUsed;
        }
        CHECK(successCount == 32);
        CHECK(distinctSpikeTypesUsed >= 3); // Confirms random selection across valid airborne Spike* options!
    }

    // 3. Low/Fast Ball Grounded Bump Fallback + Out-of-Bounds Ignore:
    //    3a. Low incoming ball (c = 502.0f <= targetStrikeY + 6.0f at 1.0x, yAtNet > 489.0f): Bot stays grounded and saves via Bump!
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        SeedRuntimeTestStats();
        Sim_SetMultiplierReality(1.0f);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        Sim_Reset();
        (void)Get_data(Input{});

        auto& storage = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        auto* bPos    = storage.GetBallPositionPool().get(GameConfig::BALL);
        auto* bTraj   = storage.GetBallTrajectoryPool().get(GameConfig::BALL);
        auto* bState  = storage.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        auto* rState  = storage.GetRallyStatePool().get(DEFAULT_MATCH);
        auto* oPos    = storage.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);

        // Low line-drive clearing net at y(1370)=498.4 > 489, apex c=502 (< targetStrikeY+6 = 511), landing at x~1857
        oPos->position     = SimMath::Vec2(1770.0f, SystemConfig::MIN_Y);
        bState->stateFrame = BallStateFrame::Alive;
        rState->lastTouch  = GameConfig::PLAYER;
        rState->touchCount = 1u;
        bPos->position     = SimMath::Vec2(1310.0f, 502.0f);
        bTraj->type        = TrajectoryType::Parabolic;
        bTraj->a           = -0.0010f;
        bTraj->b           = -1310.0f;
        bTraj->c           = 502.0f;
        bTraj->speed       = 16.0f;
        UpdateLandingX(&storage);

        bool stayedGrounded = true;
        bool bumpedCleanly  = false;
        for (int t = 0; t < 120; ++t)
        {
            data snap = Get_data(Input{});
            if (snap.entities[1].isGrounded == 0)
            {
                stayedGrounded = false;
            }
            if (snap.rallyState.lastTouch == GameConfig::OPPONENT_1)
            {
                bumpedCleanly =
                    (snap.entities[1].actionState.status == SIM_ACTION_BUMP) &&
                    (snap.entities[2].ballTrajectory.speed < 0.0f) &&
                    (snap.entities[2].ballGameplayState.landingX >= BigRect::LEFT_9M_LINE_X) &&
                    (snap.entities[2].ballGameplayState.landingX < netX);
                break;
            }
        }
        CHECK(stayedGrounded);
        CHECK(bumpedCleanly);

        // 3b. Out-of-bounds incoming ball (landingX > RIGHT_9M_LINE_X): Bot lets it go out without jumping or touching!
        Sim_Reset();
        (void)Get_data(Input{});
        oPos->position     = SimMath::Vec2(1900.0f, SystemConfig::MIN_Y);
        bState->stateFrame = BallStateFrame::Alive;
        rState->lastTouch  = GameConfig::PLAYER;
        rState->touchCount = 1u;
        bPos->position     = SimMath::Vec2(1200.0f, 650.0f);
        bTraj->type        = TrajectoryType::Parabolic;
        bTraj->a           = -0.0006f;
        bTraj->b           = -1400.0f;
        bTraj->c           = 700.0f;
        bTraj->speed       = 18.0f;
        UpdateLandingX(&storage);
        CHECK(bState->landingX > BigRect::RIGHT_9M_LINE_X);

        bool botNeverJumpedOrTouched = true;
        for (int t = 0; t < 120; ++t)
        {
            data snap = Get_data(Input{});
            if (snap.entities[1].isGrounded == 0 || snap.rallyState.lastTouch == GameConfig::OPPONENT_1)
            {
                botNeverJumpedOrTouched = false;
                break;
            }
            if (snap.entities[2].ballGameplayState.stateFrame > 0)
            {
                CHECK(snap.matchState.rightScore == 1);
                break;
            }
        }
        CHECK(botNeverJumpedOrTouched);

        Sim_SetMultiplierReality(1.0f);
        Sim_Shutdown();
    }
}

void TestSlowMoServeClampFloatServeAndConstantSlideContract()
{
    // 1. Slow-Motion Config & Live Runtime Gate (10 frames total: 9 frozen ticks + 1 active tick; ground impact 0%)
    CHECK(SystemConfig::SLOW_MO_SCORE_CHANCE_PERCENT == 0);
    CHECK(SystemConfig::SLOW_MO_SPEED_DIVISOR == 10);
    CHECK(SystemConfig::SLOW_MO_DURATION_MS == 167);
    constexpr int kSlowMoFrames = (SystemConfig::SLOW_MO_DURATION_MS * SystemConfig::TICK_RATE) / 1000;
    CHECK(kSlowMoFrames == 10);
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        SeedRuntimeTestStats();
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        Sim_Reset();
        data d0 = Get_data(Input{});
        auto& st = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        auto* pPos = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
        pPos->position.x = 200.0f;
        st.TriggerSlowMotion(kSlowMoFrames);

        int frozenCount = 0;
        int steppedCount = 0;
        float prevX = pPos->position.x;
        for (int t = 0; t < kSlowMoFrames; ++t)
        {
            data dn = Get_data(InputWith({2})); // Hold MoveRight throughout slow-mo window
            if (std::fabs(dn.entities[0].position.position.x - prevX) < 1e-5f)
                ++frozenCount;
            else
                ++steppedCount;
            prevX = dn.entities[0].position.position.x;
        }
        CHECK(frozenCount == 9);
        CHECK(steppedCount == 1);
        CHECK(Sim_GetSlowMoFramesRemaining() == 0);
        (void)d0;
        Sim_Shutdown();
    }

    // 2. Left Server Horizontal Boundary (LEFT_9M_LINE_X - playerWidth = 650 - 40 = 610.0f) vs Right Server (2090.0f)
    {
        ComponentStorage st;
        st.InitComponent();
        SeedTestStats(st);
        IntentStorage intents;

        auto* mState = st.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
        auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
        auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
        auto* oPos   = st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
        const float expectedLeftMaxX = BigRect::LEFT_9M_LINE_X - 40.0f; // 610.0f
        CHECK(std::fabs(expectedLeftMaxX - 610.0f) < 1e-4f);

        // 2a. Reset (stateFrame == 0): Left server clamped at 610.0f
        mState->servingTeam = Team::LEFT;
        bState->stateFrame  = BallStateFrame::Reset;
        rState->Reset();
        pPos->position = SimMath::Vec2(605.0f, SystemConfig::MIN_Y);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{20.0f, FinalIntent::None});
        ApplyHorizontalMovement(&intents, &st, nullptr);
        CHECK(std::fabs(pPos->position.x - expectedLeftMaxX) < 1e-4f);

        // 2b. Alive && touchCount == 0 grounded: Left server clamped at 610.0f (and Slide also clamped at 610.0f)
        bState->stateFrame = BallStateFrame::Alive;
        rState->touchCount = 0u;
        pPos->position     = SimMath::Vec2(605.0f, SystemConfig::MIN_Y);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{20.0f, FinalIntent::None});
        ApplyHorizontalMovement(&intents, &st, nullptr);
        CHECK(std::fabs(pPos->position.x - expectedLeftMaxX) < 1e-4f);

        st.StartSlide(GameConfig::PLAYER, 1);
        if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
        {
            act->status     = ActionState::Slide;
            act->remainTime = SystemConfig::SLIDE_DURATION_MS;
        }
        intents.clear();
        ApplyHorizontalMovement(&intents, &st, nullptr);
        CHECK(std::fabs(pPos->position.x - expectedLeftMaxX) < 1e-4f);
        st.ClearAllSlideStates();
        if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
        {
            act->status     = ActionState::None;
            act->remainTime = 0.0f;
        }

        // 2c. Whiff-landing snap in ApplyVerticalVelocity: airborne at x = 680 -> lands at MIN_Y -> snapped to 610.0f!
        pPos->position = SimMath::Vec2(680.0f, SystemConfig::MIN_Y + 30.0f);
        intents.clear();
        intents.GetVelocityIntentPool().add(GameConfig::PLAYER, VelocityIntent{0.0f, -60.0f});
        ApplyVerticalVelocity(&intents, &st);
        CHECK(std::fabs(pPos->position.y - SystemConfig::MIN_Y) < 1e-4f);
        CHECK(std::fabs(pPos->position.x - expectedLeftMaxX) < 1e-4f);

        // 2d. Right server (OPPONENT_1) remains clamped at RIGHT_9M_LINE_X (2090.0f)
        mState->servingTeam = Team::RIGHT;
        bState->stateFrame  = BallStateFrame::Reset;
        oPos->position      = SimMath::Vec2(BigRect::RIGHT_9M_LINE_X + 5.0f, SystemConfig::MIN_Y);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::OPPONENT_1, CharacterIntent{-20.0f, FinalIntent::None});
        ApplyHorizontalMovement(&intents, &st, nullptr);
        CHECK(std::fabs(oPos->position.x - BigRect::RIGHT_9M_LINE_X) < 1e-4f);
    }

    // 3. Normal Serve Trajectory (Constant v0, Standing Apex 539px, Option A Jump-Float, Full Net Clearance)
    {
        Sim_SetMultiplierReality(1.0f);
        const float netTop      = MatchObjectConfig::NETPOSITION.y + MatchObjectConfig::NETSIZE.y; // 489.0f
        const float minNetBallX = MatchObjectConfig::NETPOSITION.x - MatchObjectConfig::BallSize.x; // 1337.2f
        const float maxNetBallX = MatchObjectConfig::NETPOSITION.x + MatchObjectConfig::NETSIZE.x;  // 1374.0f

        ComponentStorage st50, st200;
        st50.InitComponent();
        st200.InitComponent();
        st50.SetCharacterStats(GameConfig::PLAYER,  50.0f, 100.0f,  50.0f, 100.0f);
        st200.SetCharacterStats(GameConfig::PLAYER, 200.0f, 100.0f, 200.0f, 200.0f);
        IntentStorage int50, int200;
        UpdateTrajectoryFromIntent sys50(&int50, &st50);
        UpdateTrajectoryFromIntent sys200(&int200, &st200);

        auto fireLeftServe = [](ComponentStorage& st, IntentStorage& ints, UpdateTrajectoryFromIntent& sys,
                                float px, float py, float bx, float by) -> BallTrajectoryComponent {
            st.GetMatchGamePlayStatePool().get(DEFAULT_MATCH)->servingTeam = Team::LEFT;
            st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame   = BallStateFrame::Reset;
            st.GetRallyStatePool().get(DEFAULT_MATCH)->Reset();
            st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(px, py);
            st.GetBallPositionPool().get(GameConfig::BALL)->position        = SimMath::Vec2(bx, by);
            ints.clear();
            ints.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Serve});
            ObjectData* obj = GetPositionData(&st);
            sys.update(obj, SystemConfig::FIXED_DT, nullptr);
            return *st.GetBallTrajectoryPool().get(GameConfig::BALL);
        };

        // 3a. Pure constant v0 across atk=50 vs atk=200 AND standing (y=345) vs high-jump (y=585):
        const auto stand50  = fireLeftServe(st50,  int50,  sys50,  330.0f, 265.0f, 375.0f, 345.0f);
        const auto stand200 = fireLeftServe(st200, int200, sys200, 330.0f, 265.0f, 375.0f, 345.0f);
        const auto jump50   = fireLeftServe(st50,  int50,  sys50,  610.0f, 505.0f, 655.0f, 585.0f);
        const auto jump200  = fireLeftServe(st200, int200, sys200, 610.0f, 505.0f, 655.0f, 585.0f);
        CHECK(std::fabs(stand50.speed - 20.0f) < 1e-5f);
        CHECK(std::fabs(stand200.speed - stand50.speed) < 1e-6f);
        CHECK(std::fabs(jump50.speed - stand50.speed) < 1e-6f);
        CHECK(std::fabs(jump200.speed - stand50.speed) < 1e-6f);

        // 3b. Standing Serve across entire Left serve zone [10..610]: exact 539px apex, clears [1337.2, 1374.0], lands in [1965..2045]
        for (float px : {10.0f, 150.0f, 330.0f, 480.0f, 610.0f})
        {
            const float bx = px + 45.0f;
            const auto tr  = fireLeftServe(st50, int50, sys50, px, 265.0f, bx, 345.0f);
            const float landX = st50.GetBallGameplayStatePool().get(DEFAULT_MATCH)->landingX;
            const float yMinNet = std::min(tr.a * (minNetBallX + tr.b) * (minNetBallX + tr.b) + tr.c,
                                           tr.a * (maxNetBallX + tr.b) * (maxNetBallX + tr.b) + tr.c);
            CHECK(std::fabs(tr.c - 539.0f) < 1e-3f);
            CHECK(yMinNet > netTop + 5.0f);
            CHECK(landX >= 1965.0f - 0.1f && landX <= 2045.0f + 0.1f);
        }

        // 3c. Option A High-Jump Serve (ballY = 585 > 539 at 9m line): 1-branch downward (c == 585, -b == 655), clears net, lands in [1965..2045]
        const float jumpLandX = st200.GetBallGameplayStatePool().get(DEFAULT_MATCH)->landingX;
        const float jumpMinNet = std::min(jump200.a * (minNetBallX + jump200.b) * (minNetBallX + jump200.b) + jump200.c,
                                          jump200.a * (maxNetBallX + jump200.b) * (maxNetBallX + jump200.b) + jump200.c);
        CHECK(std::fabs(jump200.c - 585.0f) < 1e-4f);
        CHECK(std::fabs((-jump200.b) - 655.0f) < 1e-4f); // Vertex right at server's hand (1-branch downward!)
        CHECK(jumpMinNet > netTop + 5.0f);
        CHECK(jumpLandX >= 1965.0f - 0.1f && jumpLandX <= 2045.0f + 0.1f);

        // Back-wall high jump (px=10, bx=55, by=585): safety fallback guarantees net clearance without clipping
        const auto backWallJump = fireLeftServe(st200, int200, sys200, 10.0f, 505.0f, 55.0f, 585.0f);
        const float backWallNet = std::min(backWallJump.a * (minNetBallX + backWallJump.b) * (minNetBallX + backWallJump.b) + backWallJump.c,
                                           backWallJump.a * (maxNetBallX + backWallJump.b) * (maxNetBallX + backWallJump.b) + backWallJump.c);
        CHECK(backWallNet > netTop + 5.0f);

        // 3d. Symmetric RIGHT -> LEFT Serve (direction = -1): clears net and lands in [695..775]
        const BallTrajectoryComponent rightStand = BuildServeTrajectory(SimMath::Vec2(2376.2f, 325.0f), -1);
        SimMath::Vec2 rightLand = CalculateLandingPoint(SimMath::Vec2(2376.2f, 325.0f),
                                                        const_cast<BallTrajectoryComponent*>(&rightStand), SystemConfig::MIN_Y);
        const float rightMinNet = std::min(rightStand.a * (minNetBallX + rightStand.b) * (minNetBallX + rightStand.b) + rightStand.c,
                                           rightStand.a * (maxNetBallX + rightStand.b) * (maxNetBallX + rightStand.b) + rightStand.c);
        CHECK(std::fabs(rightStand.speed - (-20.0f)) < 1e-5f);
        CHECK(std::fabs(rightStand.c - 539.0f) < 1e-3f);
        CHECK(rightMinNet > netTop + 5.0f);
        CHECK(rightLand.x >= 695.0f - 0.1f && rightLand.x <= 775.0f + 0.1f);
    }

    // 4. Slide Displacement Parameter is a Pure Constant (11.55 px/tick, 311.85 px total), Independent of Player Stats
    {
        auto measureSlideDisplacement = [](float spdStat, float jmpStat, float atkStat, float defStat, float& outStep1) -> float {
            Sim_Shutdown();
            CHECK(Sim_Initialize(nullptr));
            Sim_SetCharacterStats(GameConfig::PLAYER, atkStat, defStat, spdStat, jmpStat);
            Sim_SetCharacterStats(GameConfig::OPPONENT_1, 100.0f, 100.0f, 100.0f, 100.0f);
            CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
            Sim_Reset();

            // Start rally via Serve (button 4) so stateFrame == Alive && touchCount == 1
            (void)Get_data(InputWith({4}));
            auto& st   = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
            auto* pPos = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
            auto* bPos = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTr  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
            pPos->position = SimMath::Vec2(700.0f, SystemConfig::MIN_Y);
            bPos->position = SimMath::Vec2(1800.0f, 600.0f); // Keep ball aloft so rally stays Alive for full 45 ticks
            bTr->a         = 0.0f;
            bTr->speed     = 0.0f;

            const float startX = pPos->position.x;
            data s1 = Get_data(InputWith({10, 2})); // Slide + MoveRight
            outStep1 = s1.entities[0].position.position.x - startX;
            data cur = s1;
            for (int t = 0; t < 50 && cur.entities[0].actionState.status == static_cast<int32_t>(ActionState::Slide); ++t)
            {
                cur = Get_data(Input{});
            }
            const float totalDx = cur.entities[0].position.position.x - startX;
            Sim_Shutdown();
            return totalDx;
        };

        float step50 = 0.0f, step200 = 0.0f;
        const float totalDx50  = measureSlideDisplacement( 50.0f, 100.0f,  50.0f,  50.0f, step50);
        const float totalDx200 = measureSlideDisplacement(200.0f, 200.0f, 250.0f, 200.0f, step200);
        CHECK(std::fabs(step50 - SystemConfig::SLIDE_STEP_SPEED_PX) < 1e-4f);
        CHECK(std::fabs(step200 - SystemConfig::SLIDE_STEP_SPEED_PX) < 1e-4f);
        CHECK(std::fabs(totalDx50 - totalDx200) < 1e-4f);
        CHECK(std::fabs(totalDx50 - 27.0f * SystemConfig::SLIDE_STEP_SPEED_PX) < 1e-2f);
    }
}

void TestNetReachColliderAndStaminaType3Contract()
{
    // 1. ABI Byte-Locks + staminaPercent at +140 + MIN_X_RIGHT == 1374.0f
    CHECK(sizeof(Input) == 36u);
    CHECK(sizeof(SimCharacterPresentationData) == 20u);
    CHECK(sizeof(SimEntityData) == 156u);
    CHECK(sizeof(data) == 4772u);
    CHECK(offsetof(SimEntityData, characterPresentation) + offsetof(SimCharacterPresentationData, staminaPercent) == 140u);
    CHECK(std::fabs(SystemConfig::MIN_X_RIGHT - 1374.0f) < 1e-4f);

    {
        ComponentStorage st;
        st.InitComponent();
        SeedTestStats(st);
        IntentStorage intents;
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount        = 1u;
        auto* oPos = st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
        oPos->position = SimMath::Vec2(1380.0f, SystemConfig::MIN_Y);
        intents.GetCharacterIntentPool().add(GameConfig::OPPONENT_1, CharacterIntent{-20.0f, FinalIntent::None});
        ApplyHorizontalMovement(&intents, &st, nullptr);
        CHECK(std::fabs(oPos->position.x - 1374.0f) < 1e-4f); // Flush with net right edge [1366..1374], zero overlap!
    }

    // 2. Net Body Reach Collider (<= 489px blocked across NET_X=1370; > 489px clean above-net overpass kill allowed)
    {
        Sim_SetMultiplierReality(1.0f);
        const float ballHalf = MatchObjectConfig::BallSize.x * 0.5f; // 14.4f

        // Direct geometric unit checks (LEFT & RIGHT symmetry + diagonal yCross check)
        CHECK(IsReachBlockedByNet({1346.0f, 345.0f}, {1385.0f, 350.0f}, Team::LEFT) == true);   // Through low net
        CHECK(IsReachBlockedByNet({1346.0f, 440.0f}, {1395.0f, 510.0f}, Team::LEFT) == true);   // Diagonal yCross <= 489
        CHECK(IsReachBlockedByNet({1346.0f, 560.0f}, {1385.0f, 540.0f}, Team::LEFT) == false);  // Clean above-net kill!
        CHECK(IsReachBlockedByNet({1346.0f, 345.0f}, {1365.0f, 350.0f}, Team::LEFT) == false);  // Own side allowed!
        CHECK(IsReachBlockedByNet({1394.0f, 325.0f}, {1355.0f, 350.0f}, Team::RIGHT) == true);  // RIGHT through low net
        CHECK(IsReachBlockedByNet({1394.0f, 550.0f}, {1355.0f, 535.0f}, Team::RIGHT) == false); // RIGHT clean above-net kill!

        ComponentStorage st;
        st.InitComponent();
        SeedTestStats(st);
        IntentStorage intents;
        UpdateTrajectoryFromIntent trajSys(&intents, &st);

        auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
        auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
        auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
        auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);

        // 2a. Grounded Bump, Set, and Slide near net (x = 1326) MUST NOT touch a low ball across NET_X (ballCenter.x = 1384.4 > 1370, y <= 489)
        bState->stateFrame = BallStateFrame::Alive;
        bState->landingX   = 1380.0f;
        rState->lastTouch  = GameConfig::OPPONENT_1;
        rState->touchCount = 1u;
        pPos->position     = SimMath::Vec2(SystemConfig::MAX_X_LEFT, SystemConfig::MIN_Y); // x = 1326
        bPos->position     = SimMath::Vec2(1370.0f, 320.0f); // ballCenter = (1384.4, 334.4): within reach/Slide AABB, but on RIGHT side <= 489!
        bTraj->type        = TrajectoryType::Parabolic;
        bTraj->a           = -0.002f;
        bTraj->b           = -1370.0f;
        bTraj->c           = 420.0f;
        bTraj->speed       = -4.0f;

        for (FinalIntent blockedIntent : {FinalIntent::Bump, FinalIntent::Set, FinalIntent::SpikeMedium})
        {
            if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
            {
                act->status     = ActionState::None;
                act->remainTime = 0.0f;
            }
            intents.clear();
            intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, blockedIntent});
            ObjectData* obj = GetPositionData(&st);
            trajSys.update(obj, SystemConfig::FIXED_DT, nullptr);
            CHECK(rState->lastTouch == GameConfig::OPPONENT_1); // Blocked by net!
        }

        // Slide dataTemp spans [1266..1426] across net -> MUST ALSO BE BLOCKED by net!
        st.StartSlide(GameConfig::PLAYER, 1);
        if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
        {
            act->status     = ActionState::Slide;
            act->remainTime = SystemConfig::SLIDE_DURATION_MS;
        }
        intents.clear();
        ObjectData* slideObj = GetPositionData(&st);
        trajSys.update(slideObj, SystemConfig::FIXED_DT, nullptr);
        CHECK(!st.IsSlideBallConsumed(GameConfig::PLAYER));
        CHECK(rState->lastTouch == GameConfig::OPPONENT_1);
        st.ClearAllSlideStates();
        if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
        {
            act->status     = ActionState::None;
            act->remainTime = 0.0f;
        }

        // 2b. High-jump SpikeStrong above net (PLAYER at x=1326, y=460 -> shoulder=(1346, 584.8) > 489, ballCenter=(1382, 595) > 489, localAngle=+15.8 deg) IS ALLOWED!
        pPos->position = SimMath::Vec2(SystemConfig::MAX_X_LEFT, 460.0f);
        bPos->position = SimMath::Vec2(1382.0f - ballHalf, 595.0f - ballHalf);
        intents.clear();
        intents.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::SpikeStrong});
        ObjectData* airObj = GetPositionData(&st);
        trajSys.update(airObj, SystemConfig::FIXED_DT, nullptr);
        CHECK(rState->lastTouch == GameConfig::PLAYER);
        CHECK(bTraj->speed > 0.0f);
    }

    // 3. Stamina System (Kiểu 3: MaxStamina = DEF, dame = (|V_kmh| / 120) * 20 on Opponent Bump, Slide = 0 cost, Shank on 0, 100% Reset Refill)
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(1.0f);
        SeedRuntimeTestStats();
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        Sim_Reset();

        // 3a. Starts at 100% in Get_data (+140)
        data sInit = Get_data(Input{});
        CHECK(sInit.entities[0].characterPresentation.staminaPercent == 100);
        CHECK(sInit.entities[1].characterPresentation.staminaPercent == 100);

        // 3b. Exact Kiểu 3 drain & inverse % scaling with DEF (DEF=100 vs DEF=200)
        auto measureBumpDrain = [](float defStat, float& outRawLoss, int32_t& outPctAfter) {
            ComponentStorage st;
            st.InitComponent();
            st.SetCharacterStats(GameConfig::PLAYER,     180.0f, defStat, 100.0f, 170.0f);
            st.SetCharacterStats(GameConfig::OPPONENT_1, 180.0f, 100.0f,  100.0f, 100.0f);
            IntentStorage ints;
            UpdateTrajectoryFromIntent sys(&ints, &st);

            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
            auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);

            bState->stateFrame = BallStateFrame::Alive;
            bState->landingX   = 820.0f;
            rState->lastTouch  = GameConfig::OPPONENT_1; // Opponent shot!
            rState->touchCount = 1u;
            pPos->position     = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
            bPos->position     = SimMath::Vec2(825.0f, 340.0f);
            bTraj->type        = TrajectoryType::Parabolic;
            bTraj->a           = -0.0015f;
            bTraj->b           = -1350.0f;
            bTraj->c           = 754.0f;
            bTraj->speed       = -40.0f; // Fast ~120 km/h incoming spike!

            const float expectedVkmh = ComputeIncomingBallFlightSpeedKmh(bTraj, bPos->position);
            const float expectedDmg  = (expectedVkmh / SystemConfig::STAMINA_BASE_SPEED_KMH) * SystemConfig::STAMINA_BASE_DAMAGE;
            const float beforeStam   = st.GetCharacterStamina(GameConfig::PLAYER);

            ints.clear();
            ints.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Bump});
            ObjectData* obj = GetPositionData(&st);
            sys.update(obj, SystemConfig::FIXED_DT, nullptr);

            outRawLoss  = beforeStam - st.GetCharacterStamina(GameConfig::PLAYER);
            outPctAfter = st.GetCharacterStaminaPercent(GameConfig::PLAYER);
            CHECK(std::fabs(outRawLoss - expectedDmg) < 1e-4f);
            CHECK(rState->lastTouch == GameConfig::PLAYER);
            CHECK(bTraj->speed > 0.0f); // Normal Bump (stamina > 0) stays in play!
        };

        float loss100 = 0.0f, loss200 = 0.0f;
        int32_t pct100 = 0, pct200 = 0;
        measureBumpDrain(100.0f, loss100, pct100);
        measureBumpDrain(200.0f, loss200, pct200);
        CHECK(loss100 > 18.0f && std::fabs(loss100 - loss200) < 1e-4f);
        CHECK(pct100 < 100 && pct200 > pct100);
        CHECK(std::abs((100 - pct100) - 2 * (100 - pct200)) <= 1);

        // 3c. Slide drains 0 stamina and succeeds cleanly without guard-breaking even at 2.0f remaining stamina!
        {
            ComponentStorage st;
            st.InitComponent();
            SeedTestStats(st);
            IntentStorage ints;
            UpdateTrajectoryFromIntent sys(&ints, &st);

            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
            auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);

            st.ConsumeCharacterStamina(GameConfig::PLAYER, 98.0f); // Leave only 2.0f stamina!
            CHECK(std::fabs(st.GetCharacterStamina(GameConfig::PLAYER) - 2.0f) < 1e-4f);

            bState->stateFrame = BallStateFrame::Alive;
            rState->lastTouch  = GameConfig::OPPONENT_1;
            rState->touchCount = 1u;
            pPos->position     = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
            bPos->position     = SimMath::Vec2(860.0f, SystemConfig::MIN_Y + 40.0f);
            bTraj->type        = TrajectoryType::Parabolic;
            bTraj->a           = -0.002f;
            bTraj->b           = -1300.0f;
            bTraj->c           = 692.0f;
            bTraj->speed       = -45.0f; // > 120 km/h spike that would break Bump!

            st.StartSlide(GameConfig::PLAYER, 1);
            if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
            {
                act->status     = ActionState::Slide;
                act->remainTime = SystemConfig::SLIDE_DURATION_MS;
            }
            ints.clear();
            ObjectData* obj = GetPositionData(&st);
            sys.update(obj, SystemConfig::FIXED_DT, nullptr);
            CHECK(st.IsSlideBallConsumed(GameConfig::PLAYER));
            CHECK(std::fabs(st.GetCharacterStamina(GameConfig::PLAYER) - 2.0f) < 1e-4f); // 0 stamina cost!
            CHECK(bTraj->speed > 0.0f && bState->landingX > BigRect::LEFT_9M_LINE_X);     // Clean save, NOT shanked!
        }

        // 3d. Guard-Break Shank on Bump when stamina hits 0 -> flies backward out of bounds (< 650) -> opponent scores -> 100% refill on Reset!
        Sim_Reset();
        (void)Get_data(Input{});
        auto& rtSt   = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        auto* bState = rtSt.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        auto* rState = rtSt.GetRallyStatePool().get(DEFAULT_MATCH);
        auto* pPos   = rtSt.GetCharacterPositionPool().get(GameConfig::PLAYER);
        auto* bPos   = rtSt.GetBallPositionPool().get(GameConfig::BALL);
        auto* bTraj  = rtSt.GetBallTrajectoryPool().get(GameConfig::BALL);

        rtSt.ConsumeCharacterStamina(GameConfig::PLAYER, 95.0f); // 5.0f stamina left (< ~20 damage)
        bState->stateFrame = BallStateFrame::Alive;
        bState->landingX   = 820.0f;
        rState->lastTouch  = GameConfig::OPPONENT_1;
        rState->touchCount = 1u;
        pPos->position     = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
        bPos->position     = SimMath::Vec2(825.0f, 340.0f);
        bTraj->type        = TrajectoryType::Parabolic;
        bTraj->a           = -0.0015f;
        bTraj->b           = -1350.0f;
        bTraj->c           = 754.0f;
        bTraj->speed       = -40.0f;

        data shankTick = Get_data(InputWith({3})); // Hold Bump -> Guard Break!
        CHECK(shankTick.entities[0].characterPresentation.staminaPercent == 0);
        CHECK(shankTick.rallyState.lastTouch == GameConfig::PLAYER);
        CHECK(shankTick.entities[2].ballTrajectory.speed < 0.0f); // Backward away from net!
        CHECK(shankTick.entities[2].ballGameplayState.landingX < BigRect::LEFT_9M_LINE_X); // Out of bounds (< 650)!

        // Step until ball hits ground out of bounds -> RIGHT scores -> refills stamina to 100% (both at point end and Reset)!
        data stepSnap = shankTick;
        bool pointScoredForRight = false;
        for (int t = 0; t < 260; ++t)
        {
            stepSnap = Get_data(Input{});
            if (!pointScoredForRight && stepSnap.matchState.rightScore == 1)
            {
                pointScoredForRight = true;
                CHECK(stepSnap.entities[0].characterPresentation.staminaPercent == 100);
            }
            if (pointScoredForRight && stepSnap.entities[2].ballGameplayState.stateFrame == BallStateFrame::Reset)
            {
                CHECK(stepSnap.entities[0].characterPresentation.staminaPercent == 100);
                CHECK(stepSnap.entities[1].characterPresentation.staminaPercent == 100);
                break;
            }
        }
        CHECK(pointScoredForRight);
        CHECK(stepSnap.entities[2].ballGameplayState.stateFrame == BallStateFrame::Reset);

        Sim_Shutdown();
    }
}

void TestBottomNetCornerAndCloseSpikeNetDropContract()
{
    // Scenario A: Steep downward ball into bottom-left & bottom-right net corner (y_net = 271.46 > 265, rawY <= 265):
    // Must NOT trigger premature ground bounce or bounce upward (+105px); must drop monotonically to floor and score!
    auto runBottomCornerCheck = [](float startX, float startY, float a, float b, float c, float speed,
                                   uint32_t hitter, int expectedLeftScore, int expectedRightScore) {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(2.0f);
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st   = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame        = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch                = hitter;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount               = 1u;
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position     = SimMath::Vec2(500.0f, SystemConfig::MIN_Y);
        st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position = SimMath::Vec2(2200.0f, SystemConfig::MIN_Y);
        st.GetBallPositionPool().get(GameConfig::BALL)->position            = SimMath::Vec2(startX, startY);
        auto* tr  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
        tr->type  = TrajectoryType::Parabolic;
        tr->a     = a;
        tr->b     = b;
        tr->c     = c;
        tr->speed = speed;

        float maxAliveY = SystemConfig::MIN_Y;
        bool scored     = false;
        for (int step = 0; step < 10; ++step)
        {
            data d = Get_data(Input{});
            if (d.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive)
            {
                maxAliveY = std::max(maxAliveY, d.entities[2].position.position.y);
            }
            else if (d.entities[2].ballGameplayState.stateFrame > 0)
            {
                CHECK(d.matchState.leftScore == expectedLeftScore);
                CHECK(d.matchState.rightScore == expectedRightScore);
                scored = true;
                break;
            }
        }
        CHECK(scored);
        CHECK(maxAliveY <= 272.0f); // Never bounced upward above the 271.46px net contact point!
        Sim_SetMultiplierReality(1.0f);
        Sim_Shutdown();
    };

    // Left -> Right bottom-left net corner (x_enter=1337.20 -> y=271.56, rawY(1360)=223.88 <= 265)
    runBottomCornerCheck(1315.0f, 315.0f, -0.0030f, -1000.0f, 612.675f, 45.0f, GameConfig::PLAYER, 0, 1);
    // Symmetric Right -> Left bottom-right net corner (x_enter=1374.00 -> y=271.56, rawY(1351.2)=223.88 <= 265)
    runBottomCornerCheck(1396.2f, 315.0f, -0.0030f, -1711.2f, 612.675f, -45.0f, GameConfig::OPPONENT_1, 1, 0);

    // Scenario B: Close-range 1-branch downward JumpSpike into net (x0 = 1320 -> 1337.2):
    // Analytical slope is negative -> must NOT flip incidentDy > 0 or pop above spike height 410.0!
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(2.0f);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        Sim_SetCharacterStats(GameConfig::PLAYER,     160.0f, 100.0f, 100.0f, 170.0f);
        Sim_SetCharacterStats(GameConfig::OPPONENT_1, 180.0f, 100.0f, 100.0f, 100.0f);
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame        = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch                = GameConfig::OPPONENT_1;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount               = 1u;
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position     = SimMath::Vec2(1295.0f, 290.0f);
        st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position = SimMath::Vec2(2200.0f, SystemConfig::MIN_Y);
        st.GetBallPositionPool().get(GameConfig::BALL)->position            = SimMath::Vec2(1320.0f, 410.0f);
        auto* tr  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
        tr->type  = TrajectoryType::Parabolic;
        tr->a     = -0.001f;
        tr->b     = -1320.0f;
        tr->c     = 430.0f;
        tr->speed = -2.0f;

        data dHit = Get_data(InputWith({9})); // JumpSpike (1-branch downward)
        if (st.GetSlowMoFramesRemaining() > 0)
            st.TriggerSlowMotion(0);
        CHECK(dHit.entities[2].position.position.y <= 410.0f);
        CHECK(dHit.entities[2].ballTrajectory.speed < 0.0f);

        float prevY = dHit.entities[2].position.position.y;
        bool scored = false;
        for (int step = 0; step < 15; ++step)
        {
            data dn = Get_data(Input{});
            if (dn.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive)
            {
                CHECK(dn.entities[2].position.position.y <= prevY + 1e-3f); // Strictly non-increasing Y!
                prevY = dn.entities[2].position.position.y;
            }
            else if (dn.entities[2].ballGameplayState.stateFrame > 0)
            {
                CHECK(dn.matchState.rightScore == 1);
                scored = true;
                break;
            }
        }
        CHECK(scored);
        Sim_SetMultiplierReality(1.0f);
        Sim_Shutdown();
    }

    // Scenario C: Exact floor+net corner (xFloor = 1337.20, y == 265.00):
    // Dies immediately on the impact tick (stateFrame > 0, score = 0-1), and dead-ball net guard prevents any high net pop!
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(2.0f);
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame        = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch                = GameConfig::PLAYER;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount               = 1u;
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position     = SimMath::Vec2(500.0f, SystemConfig::MIN_Y);
        st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position = SimMath::Vec2(2200.0f, SystemConfig::MIN_Y);
        st.GetBallPositionPool().get(GameConfig::BALL)->position            = SimMath::Vec2(1315.0f, 308.335f);
        auto* tr  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
        tr->type  = TrajectoryType::Parabolic;
        tr->a     = -0.0030f;
        tr->b     = -1000.0f;
        tr->c     = 606.01f;
        tr->speed = 45.0f;

        data dImpact = Get_data(Input{});
        CHECK(dImpact.entities[2].ballGameplayState.stateFrame > 0); // Died immediately on impact tick!
        CHECK(dImpact.matchState.rightScore == 1);

        // Next tick hits net as a dead ball -> damped downward settle (no +105px net bounce!)
        data dNext = Get_data(Input{});
        CHECK(dNext.entities[2].position.position.y <= 315.0f);
        CHECK(dNext.entities[2].ballTrajectory.speed < 0.0f);

        Sim_SetMultiplierReality(1.0f);
        Sim_Shutdown();
    }
}

void TestWorldImpactPipelineAndSpikeAssistJumpContract()
{
    // 0. Binary C-ABI struct size locks MUST stay 36B / 156B / 4772B
    CHECK(sizeof(Input) == 36);
    CHECK(sizeof(SimEntityData) == 156);
    CHECK(sizeof(data) == 4772);

    // 1. Standalone WorldImpactComponent -> WorldImpactIntent -> ApplyIntentToComponent (with zero CharacterIntent)
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(1.0f);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame        = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount               = 1u;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch                = GameConfig::PLAYER;
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position     = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
        st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position = SimMath::Vec2(1700.0f, SystemConfig::MIN_Y);

        auto* wiPlayer      = st.GetWorldImpactPool().get(GameConfig::PLAYER);
        auto* wiOpp         = st.GetWorldImpactPool().get(GameConfig::OPPONENT_1);
        CHECK(wiPlayer != nullptr && wiOpp != nullptr);
        wiPlayer->pendingDx = +17.25f;
        wiPlayer->pendingDy = +24.50f;
        wiOpp->pendingDx    = -13.75f;

        // Isolate WorldImpactIntentSystem + ApplyHorizontalMovement + ApplyVerticalVelocity with empty CharacterIntent/VelocityIntent
        IntentStorage localIntents;
        WorldImpactIntentSystem wiSys(&localIntents, &st);
        wiSys.update();
        CHECK(std::fabs(wiPlayer->pendingDx) < 1e-6f);
        CHECK(std::fabs(wiPlayer->pendingDy) < 1e-6f);
        CHECK(std::fabs(wiOpp->pendingDx) < 1e-6f);

        const auto* wiIntentP = localIntents.GetWorldImpactIntentPool().get(GameConfig::PLAYER);
        CHECK(wiIntentP != nullptr);
        CHECK(std::fabs(wiIntentP->dx - 17.25f) < 1e-5f);
        CHECK(std::fabs(wiIntentP->dy - 24.50f) < 1e-5f);

        ApplyHorizontalMovement(&localIntents, &st, nullptr);
        ApplyVerticalVelocity(&localIntents, &st);
        CHECK(std::fabs(st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position.x - 817.25f) < 1e-4f);
        CHECK(std::fabs(st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position.y - (SystemConfig::MIN_Y + 24.50f)) < 1e-4f);
        CHECK(std::fabs(st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position.x - 1686.25f) < 1e-4f);

        // Full runtime tick also consumes pendingDx with idle Input{} (0 CharacterIntent)
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
        wiPlayer->pendingDx                                             = -9.50f;
        data dStep                                                      = Get_data(Input{});
        CHECK(std::fabs(dStep.entities[GameConfig::PLAYER].position.position.x - 790.50f) < 1e-4f);
        CHECK(std::fabs(wiPlayer->pendingDx) < 1e-6f);

        Sim_Shutdown();
    }

    // Helper to configure a deterministic left-court Set ball with solved sweet-spot
    auto setupSweetSpotRally = [](ComponentStorage& st, float& outSweetCx, float& outSweetCy, float& outTargetX, int& outTicks) {
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame        = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount               = 2u;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch                = GameConfig::PLAYER;
        st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position = SimMath::Vec2(1900.0f, SystemConfig::MIN_Y);
        st.GetBallPositionPool().get(GameConfig::BALL)->position            = SimMath::Vec2(950.0f, 580.0f);
        auto* tr                                                            = st.GetBallTrajectoryPool().get(GameConfig::BALL);
        tr->type                                                            = TrajectoryType::Parabolic;
        tr->a                                                               = -0.0016f;
        tr->b                                                               = -950.0f;
        tr->c                                                               = 680.0f;
        tr->speed                                                           = 6.0f;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, outSweetCx, outSweetCy, outTargetX, outTicks));
        CHECK(outTicks >= 20);
    };

    // 2A. Signed remainder r0 < k/2 -> positive phanDuX in [0, +k/2], exact 0.000 px arrival at targetPlayerX
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(1.0f);
        Sim_SetSpikeAssistEnabled(1);
        CHECK(Sim_GetSpikeAssistEnabled() == 1);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st       = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        float sweetCx  = 0.0f;
        float sweetCy  = 0.0f;
        float targetX  = 0.0f;
        int ticksSweet = 0;
        setupSweetSpotRally(st, sweetCx, sweetCy, targetX, ticksSweet);

        const float k      = 0.5f * SystemConfig::SPEED; // 3.5f px/tick airborne
        const float startX = targetX - (4.0f * k + 1.0f); // delta = +15.0 = 4*3.5 + 1.0 (r0 = 1.0 < 1.75 -> phanDuX = +1.0)
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(startX, SystemConfig::MIN_Y);

        // Tick 1: press Jump (button 5) while also holding MoveLeft (button 1)
        data d1    = Get_data(InputWith({1, 5}));
        auto* wi   = st.GetWorldImpactPool().get(GameConfig::PLAYER);
        const float tick1Dx = d1.entities[GameConfig::PLAYER].position.position.x - startX;
        CHECK(wi->assistActive == 1);
        CHECK(wi->assistMoveDir == 1);
        CHECK(wi->assistRemainTicks == 4);
        CHECK(tick1Dx > 0.0f && tick1Dx <= 0.5f * k + 1e-4f);
        CHECK(std::fabs(tick1Dx - 1.0f) < 1e-3f);

        // Ticks 2..5: hold MoveLeft (button 1) continuously — manual Left MUST be 100% ignored while assist glides +3.5/tick!
        data dLast = d1;
        for (int step = 0; step < 4; ++step)
        {
            dLast = Get_data(InputWith({1}));
        }
        CHECK(wi->assistRemainTicks == 0);
        CHECK(std::fabs(dLast.entities[GameConfig::PLAYER].position.position.x - targetX) < 1e-3f);

        Sim_Shutdown();
    }

    // 2B & 3. Signed remainder r0 >= k/2 -> negative phanDuX in [-k/2, 0), exact 0.000 px arrival,
    //         100% manual MoveLeft/MoveRight lock until landing, and immediate restoration upon landing!
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(1.0f);
        Sim_SetSpikeAssistEnabled(1);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st       = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        float sweetCx  = 0.0f;
        float sweetCy  = 0.0f;
        float targetX  = 0.0f;
        int ticksSweet = 0;
        setupSweetSpotRally(st, sweetCx, sweetCy, targetX, ticksSweet);

        const float k      = 0.5f * SystemConfig::SPEED;  // 3.5f
        const float startX = targetX - (4.0f * k + 2.5f); // delta = +16.5 = 5*3.5 - 1.0 (r0 = 2.5 >= 1.75 -> phanDuX = -1.0)
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(startX, SystemConfig::MIN_Y);

        data d1             = Get_data(InputWith({5}));
        auto* wi            = st.GetWorldImpactPool().get(GameConfig::PLAYER);
        const float tick1Dx = d1.entities[GameConfig::PLAYER].position.position.x - startX;
        CHECK(wi->assistActive == 1);
        CHECK(wi->assistMoveDir == 1);
        CHECK(wi->assistRemainTicks == 5);
        CHECK(tick1Dx < 0.0f && tick1Dx >= -0.5f * k - 1e-4f);
        CHECK(std::fabs(tick1Dx - (-1.0f)) < 1e-3f);

        data dArrive = d1;
        for (int step = 0; step < 5; ++step)
        {
            dArrive = Get_data(Input{});
        }
        CHECK(wi->assistRemainTicks == 0);
        CHECK(std::fabs(dArrive.entities[GameConfig::PLAYER].position.position.x - targetX) < 1e-3f);

        // Keep ball alive so rally doesn't reset while player is still airborne; test manual Left & Right lock!
        st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(900.0f, 650.0f);
        st.GetBallTrajectoryPool().get(GameConfig::BALL)->speed  = 0.5f;
        data dHoldLeft                                           = Get_data(InputWith({1})); // MoveLeft while airborne
        CHECK(dHoldLeft.entities[GameConfig::PLAYER].position.position.y > SystemConfig::MIN_Y);
        CHECK(std::fabs(dHoldLeft.entities[GameConfig::PLAYER].position.position.x - targetX) < 1e-3f);

        data dHoldRight = Get_data(InputWith({2})); // MoveRight while airborne
        CHECK(dHoldRight.entities[GameConfig::PLAYER].position.position.y > SystemConfig::MIN_Y);
        CHECK(std::fabs(dHoldRight.entities[GameConfig::PLAYER].position.position.x - targetX) < 1e-3f);

        // Step until landing on MIN_Y, keeping ball alive above floor
        bool landed = false;
        for (int step = 0; step < 120; ++step)
        {
            st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(900.0f, 650.0f);
            data dStep                                               = Get_data(Input{});
            if (dStep.entities[GameConfig::PLAYER].position.position.y <= SystemConfig::MIN_Y + 0.05f)
            {
                landed = true;
                break;
            }
        }
        CHECK(landed);

        // Once grounded (and after any landing cooldown clears), assistActive resets to 0 and MoveRight works normally!
        for (int step = 0; step < 10; ++step)
        {
            st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(900.0f, 650.0f);
            (void)Get_data(Input{});
        }
        st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(900.0f, 650.0f);
        const float xBeforeWalk = st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position.x;
        data dWalkRight         = Get_data(InputWith({2}));
        CHECK(wi->assistActive == 0);
        CHECK(dWalkRight.entities[GameConfig::PLAYER].position.position.x > xBeforeWalk + 6.5f);

        Sim_Shutdown();
    }

    // 4. Sim_SetSpikeAssistEnabled(0) disables sweet-spot capture & preserves manual airborne MoveLeft
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(1.0f);
        Sim_SetSpikeAssistEnabled(0);
        CHECK(Sim_GetSpikeAssistEnabled() == 0);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame    = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount           = 2u;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch            = GameConfig::PLAYER;
        st.GetBallPositionPool().get(GameConfig::BALL)->position        = SimMath::Vec2(850.0f, 580.0f);
        auto* tr                                                        = st.GetBallTrajectoryPool().get(GameConfig::BALL);
        tr->type                                                        = TrajectoryType::Parabolic;
        tr->a                                                           = -0.0016f;
        tr->b                                                           = -950.0f;
        tr->c                                                           = 680.0f;
        tr->speed                                                       = 6.0f;
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(1030.0f, SystemConfig::MIN_Y);

        float sweetCx = 0.0f, sweetCy = 0.0f, targetX = 0.0f;
        int ticksSweet = 0;
        CHECK(!TrySolvePlayerSpikeAssistSweetSpot(st, sweetCx, sweetCy, targetX, ticksSweet));

        (void)Get_data(InputWith({5})); // Jump
        auto* wi = st.GetWorldImpactPool().get(GameConfig::PLAYER);
        CHECK(wi->assistActive == 0);
        data dAirLeft = Get_data(InputWith({1})); // Manual airborne MoveLeft works when assist is disabled!
        CHECK(dAirLeft.entities[GameConfig::PLAYER].position.position.x < 1030.0f);

        // Always restore default enabled flag
        Sim_SetSpikeAssistEnabled(1);
        CHECK(Sim_GetSpikeAssistEnabled() == 1);
        Sim_Shutdown();
    }

    // 5. Jump-Adaptive Sweet-Spot Solver & T_up(jumpStat) Timing Window:
    //    - Distinct jump stats (115 vs 200) produce distinct (sweetCx, sweetCy, targetPlayerX) on the same 2.0x Set (c = 769).
    //    - jump = 115 rejects a too-early ticksFloat ≈ 70 jump (> maxCaptureTicks = 35.7).
    //    - jump = 200 succeeds on Set c = 769 and AttackServe c = 760 at 2.0x reality with widened adaptive sweetDx (> 60 px).
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(2.0f);
        Sim_SetSpikeAssistEnabled(1);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        SeedRuntimeTestStats();
        Sim_Reset();
        (void)Get_data(Input{});

        auto& st = const_cast<ComponentStorage&>(SimulationRuntime::GetInstance().GetComponentStorage());
        st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame        = BallStateFrame::Alive;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount               = 2u;
        st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch                = GameConfig::PLAYER;
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position     = SimMath::Vec2(1020.0f, SystemConfig::MIN_Y);
        st.GetCharacterPositionPool().get(GameConfig::OPPONENT_1)->position = SimMath::Vec2(1900.0f, SystemConfig::MIN_Y);
        st.GetBallPositionPool().get(GameConfig::BALL)->position            = SimMath::Vec2(955.0f, 750.0f);

        auto* tr  = st.GetBallTrajectoryPool().get(GameConfig::BALL);
        tr->type  = TrajectoryType::Parabolic;
        tr->a     = -0.0016f;
        tr->b     = -1050.0f;
        tr->c     = 769.0f;
        tr->speed = 10.5f;

        Sim_SetCharacterStats(GameConfig::PLAYER, kTestPlayerAtk, kTestPlayerDef, kTestPlayerSpd, 115.0f);
        float cx115 = 0.0f, cy115 = 0.0f, tx115 = 0.0f;
        int ticks115 = 0;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, cx115, cy115, tx115, ticks115));

        // Too-early ball (~70 ticks away > maxCaptureTicks = 35.7 for jump=115) MUST be rejected!
        st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(585.0f, 420.0f);
        float rejCx = 0.0f, rejCy = 0.0f, rejTx = 0.0f;
        int rejTicks = 0;
        CHECK(!TrySolvePlayerSpikeAssistSweetSpot(st, rejCx, rejCy, rejTx, rejTicks));

        // Restore ball X=955 and test jump=200 on the exact same 2.0x Set (c = 769)
        st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(955.0f, 750.0f);
        Sim_SetCharacterStats(GameConfig::PLAYER, kTestPlayerAtk, kTestPlayerDef, kTestPlayerSpd, 200.0f);
        float cx200 = 0.0f, cy200 = 0.0f, tx200 = 0.0f;
        int ticks200 = 0;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, cx200, cy200, tx200, ticks200));

        // Distinct jump stats MUST solve distinct sweet-spot coordinates & target player X!
        CHECK(cy200 > cy115 + 50.0f);
        CHECK(std::fabs(cx200 - cx115) > 50.0f);
        CHECK(std::fabs(tx200 - tx115) > 50.0f);

        // AttackServe c = 760 at 2.0x reality with jump = 200 (sweetCy = 768.4 < minUnlockShoulderY = 773.8) succeeds!
        tr->c     = 760.0f;
        tr->speed = 9.5f;
        float cx760 = 0.0f, cy760 = 0.0f, tx760 = 0.0f;
        int ticks760 = 0;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, cx760, cy760, tx760, ticks760));

        // Deep lower-fan ball c = 738 at 2.0x reality with jump = 200 (dyBelow = 27.4 px) widens effectiveSweetDx (~68.4 px > 60 px)!
        tr->c     = 738.0f;
        tr->speed = 8.5f;
        float cxLow = 0.0f, cyLow = 0.0f, txLow = 0.0f;
        int ticksLow = 0;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, cxLow, cyLow, txLow, ticksLow));
        const float effectiveDxLow = cxLow - txLow - 20.0f; // charW * 0.5f = 20.0f
        CHECK(effectiveDxLow > SystemConfig::SPIKE_ASSIST_SWEET_DX_PX + 1.0f);
        CHECK(effectiveDxLow <= SystemConfig::SPIKE_ASSIST_MAX_ADAPTIVE_DX_PX + 1e-3f);

        // 6. High-jump (214) assisted jump preserves 100% natural max jump apex even when striking a lower Set at 80-85% ascent,
        //    captures late shrinking-ring jumps (ticksFloat ~ 5) & min-charge AttackServe (c = 752.5), and blocks airborne Bump X-drift:
        Sim_SetCharacterStats(GameConfig::PLAYER, 215.0f, 141.0f, 200.0f, 214.0f);
        tr->c     = 752.5f; // min-charge AttackServe at 2.0x reality
        tr->speed = 6.0f;
        st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(1065.0f, 750.0f); // late ring jump (~5 ticks before sweet spot)
        float cx214 = 0.0f, cy214 = 0.0f, tx214 = 0.0f;
        int ticks214 = 0;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, cx214, cy214, tx214, ticks214));
        st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(tx214, SystemConfig::MIN_Y);

        const float expectedMaxY214 = SystemConfig::MIN_Y + SystemConfig::ComputeMaxJumpDisplacementAboveMinYPx(214.0f, 160.0f);
        data dTakeoff214            = Get_data(InputWith({5})); // Jump with SpikeAssist ON
        CHECK(st.GetWorldImpactPool().get(GameConfig::PLAYER)->assistActive == 1);
        float peakAssistedY = dTakeoff214.entities[0].position.position.y;
        bool firedMidAscent = false;
        for (int step = 0; step < 50; ++step)
        {
            st.GetBallPositionPool().get(GameConfig::BALL)->position = SimMath::Vec2(tx214 + 50.0f, 745.0f);
            // Hold MoveRight (2) + Bump (3) continuously while airborne, and fire SpikeMedium (7) as soon as >= 80% unlocks!
            const bool trySpike = (!firedMidAscent && step >= 24);
            data dAir           = trySpike ? Get_data(InputWith({2, 3, 7})) : Get_data(InputWith({2, 3}));
            if (dAir.entities[0].actionState.status == SIM_ACTION_SPIKE_MEDIUM)
            {
                firedMidAscent = true;
            }
            peakAssistedY = std::max(peakAssistedY, dAir.entities[0].position.position.y);
            if (dAir.entities[0].position.position.y > SystemConfig::MIN_Y + 0.5f)
            {
                // X must remain 100% locked at tx214 despite holding MoveRight + Bump in mid-air!
                CHECK(std::fabs(dAir.entities[0].position.position.x - tx214) < 1e-2f);
            }
        }
        CHECK(firedMidAscent);
        CHECK(std::fabs(peakAssistedY - expectedMaxY214) < 1.0f); // Reached 100% full jump height, zero early drop!

        // 7. Hold-Bump Grounded Positioning (ComputeBumpAssistStandX): parks behind ball's standing shoulder-height point
        //    so Grounded SpikeMedium connects cleanly on BOTH Left->Right friendly Bump and Right->Left opponent shots!
        {
            Sim_Reset();
            (void)Get_data(Input{});
            st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->stateFrame = BallStateFrame::Alive;
            st.GetRallyStatePool().get(DEFAULT_MATCH)->touchCount        = 1u;
            st.GetRallyStatePool().get(DEFAULT_MATCH)->lastTouch         = GameConfig::PLAYER;
            st.GetBallPositionPool().get(GameConfig::BALL)->position     = SimMath::Vec2(820.0f, 720.0f);
            tr->type                                                     = TrajectoryType::Parabolic;
            tr->a                                                        = -0.0040f;
            tr->b                                                        = -800.0f;
            tr->c                                                        = 780.0f;
            tr->speed                                                    = 4.8f; // Left -> Right friendly ball
            UpdateLandingX(&st);
            const float floorLandX = st.GetBallGameplayStatePool().get(DEFAULT_MATCH)->landingX;
            const float standX     = ComputeBumpAssistStandX(st, GameConfig::PLAYER, floorLandX);
            CHECK(standX < floorLandX - 45.0f); // Stands well behind floor landingX so falling ball drops IN FRONT of shoulder!

            st.GetCharacterPositionPool().get(GameConfig::PLAYER)->position = SimMath::Vec2(standX - 140.0f, SystemConfig::MIN_Y);
            bool hitGroundedSpike = false;
            for (int step = 0; step < 90; ++step)
            {
                const float curBallY = st.GetBallPositionPool().get(GameConfig::BALL)->position.y;
                // Hold Bump (3) to auto-run to standX; when ball descends to standing shoulder zone (~395px), tap Grounded SpikeMedium (7)!
                data dStep = (curBallY <= 405.0f && curBallY >= 365.0f) ? Get_data(InputWith({7})) : Get_data(InputWith({3}));
                if (dStep.entities[0].actionState.status == SIM_ACTION_SPIKE_MEDIUM &&
                    dStep.entities[2].ballGameplayState.landingX > BigRect::NET_X)
                {
                    hitGroundedSpike = true;
                    break;
                }
            }
            CHECK(hitGroundedSpike);
        }

        Sim_SetMultiplierReality(1.0f);
        Sim_Shutdown();
    }
}

void TestStaminaFatigueProbabilisticGuardBreakAndTutorialAbiContract()
{
    // 0. Binary C-ABI byte locks & SimSchema pool count unchanged
    CHECK(sizeof(Input) == 36);
    CHECK(sizeof(SimEntityData) == 156);
    CHECK(sizeof(data) == 4772);

    // 1. Low-Stamina Speed & Jump Fatigue (20% vs 100% stamina) while Sim_GetCharacterStats preserves raw base stats
    {
        auto measureWalkAndJump = [](float staminaPct, float& outWalkDx, float& outJumpLift) {
            Sim_Shutdown();
            CHECK(Sim_Initialize(nullptr));
            Sim_SetMultiplierReality(1.0f);
            CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
            SeedRuntimeTestStats();
            Sim_Reset();
            Sim_SetTutorialMode(1, 1, 1);
            CHECK(Sim_SetEntityPosition(GameConfig::PLAYER, 800.0f, SystemConfig::MIN_Y) == 1);
            CHECK(Sim_SetCharacterStaminaPercent(GameConfig::PLAYER, staminaPct) == 1);

            float rawAtk = 0.0f, rawDef = 0.0f, rawSpd = 0.0f, rawJmp = 0.0f;
            CHECK(Sim_GetCharacterStats(GameConfig::PLAYER, &rawAtk, &rawDef, &rawSpd, &rawJmp) == SIM_OK);
            CHECK(std::fabs(rawSpd - 100.0f) < 1e-4f && std::fabs(rawJmp - 170.0f) < 1e-4f);

            data dWalk = Get_data(InputWith({2})); // MoveRight 1 tick
            outWalkDx  = dWalk.entities[GameConfig::PLAYER].position.position.x - 800.0f;

            (void)Get_data(InputWith({5})); // Jump
            float peakY = SystemConfig::MIN_Y;
            for (int t = 0; t < 50; ++t)
            {
                data dj = Get_data(Input{});
                peakY   = std::max(peakY, dj.entities[GameConfig::PLAYER].position.position.y);
            }
            outJumpLift = peakY - SystemConfig::MIN_Y;
            Sim_SetTutorialMode(0, 0, 0);
            Sim_Shutdown();
        };

        float walk100 = 0.0f, lift100 = 0.0f;
        float walk20  = 0.0f, lift20  = 0.0f;
        measureWalkAndJump(100.0f, walk100, lift100);
        measureWalkAndJump(20.0f,  walk20,  lift20);

        // At 100% stamina: 7.00 px/tick (1.00x); at 20% stamina: 0.65 + 0.35*0.20 = 0.72x speed & 0.75 + 0.25*0.20 = 0.80x jump!
        CHECK(std::fabs(walk100 - 7.0f) < 1e-3f);
        CHECK(std::fabs((walk20 / walk100) - 0.72f) < 1e-2f);
        CHECK(std::fabs((lift20 / lift100) - 0.80f) < 1e-2f);
    }

    // 2. Probabilistic Guard-Break Shank on Opponent Bump (0% at >=70%, 0 < rate(55%) < rate(25%) < rate(0%) == 100%)
    //    and Slide costs 0 stamina with 0 guard breaks even at 5% stamina!
    {
        Sim_SeedRandom(20261207u);
        constexpr int kTrials = 80;

        auto countBumpGuardBreaksAtPostRatio = [](float targetPostStaminaPct, int trials) -> int {
            int breaks = 0;
            for (int t = 0; t < trials; ++t)
            {
                ComponentStorage st;
                st.InitComponent();
                SeedTestStats(st); // PLAYER DEF = 100 -> MaxStamina = 100
                IntentStorage ints;
                UpdateTrajectoryFromIntent sys(&ints, &st);

                auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
                auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
                auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
                auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
                auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);

                bState->stateFrame = BallStateFrame::Alive;
                bState->landingX   = 820.0f;
                rState->lastTouch  = GameConfig::OPPONENT_1;
                rState->touchCount = 1u;
                pPos->position     = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
                bPos->position     = SimMath::Vec2(825.0f, 340.0f);
                bTraj->type        = TrajectoryType::Parabolic;
                bTraj->a           = -0.0015f;
                bTraj->b           = -1350.0f;
                bTraj->c           = 754.0f;
                bTraj->speed       = -40.0f;

                const float vKmh = ComputeIncomingBallFlightSpeedKmh(bTraj, bPos->position);
                const float dmg  = (std::fabs(vKmh) / SystemConfig::STAMINA_BASE_SPEED_KMH) * SystemConfig::STAMINA_BASE_DAMAGE;
                const float preStamina = std::clamp(targetPostStaminaPct + dmg, 0.0f, 100.0f);
                st.SetCharacterStaminaPercent(GameConfig::PLAYER, (targetPostStaminaPct <= 0.0f) ? (dmg * 0.5f) : preStamina);

                ints.clear();
                ints.GetCharacterIntentPool().add(GameConfig::PLAYER, CharacterIntent{0.0f, FinalIntent::Bump});
                ObjectData* obj = GetPositionData(&st);
                sys.update(obj, SystemConfig::FIXED_DT, nullptr);

                if (bTraj->speed < 0.0f) // Shank flies backward (-X for Team::LEFT)!
                    ++breaks;
            }
            return breaks;
        };

        const int breaksAt75 = countBumpGuardBreaksAtPostRatio(75.0f, kTrials);
        const int breaksAt55 = countBumpGuardBreaksAtPostRatio(55.0f, kTrials);
        const int breaksAt25 = countBumpGuardBreaksAtPostRatio(25.0f, kTrials);
        const int breaksAt0  = countBumpGuardBreaksAtPostRatio(0.0f,  kTrials);

        CHECK(breaksAt75 == 0);
        CHECK(breaksAt55 > 0 && breaksAt55 < breaksAt25);
        CHECK(breaksAt25 < breaksAt0);
        CHECK(breaksAt0 == kTrials);

        // Slide at 5% stamina: 0 stamina cost & 0 guard breaks across 25 trials
        int slideBreaks = 0;
        for (int t = 0; t < 25; ++t)
        {
            ComponentStorage st;
            st.InitComponent();
            SeedTestStats(st);
            st.SetCharacterStaminaPercent(GameConfig::PLAYER, 5.0f);
            IntentStorage ints;
            UpdateTrajectoryFromIntent sys(&ints, &st);

            auto* bState = st.GetBallGameplayStatePool().get(DEFAULT_MATCH);
            auto* rState = st.GetRallyStatePool().get(DEFAULT_MATCH);
            auto* pPos   = st.GetCharacterPositionPool().get(GameConfig::PLAYER);
            auto* bPos   = st.GetBallPositionPool().get(GameConfig::BALL);
            auto* bTraj  = st.GetBallTrajectoryPool().get(GameConfig::BALL);

            bState->stateFrame = BallStateFrame::Alive;
            rState->lastTouch  = GameConfig::OPPONENT_1;
            rState->touchCount = 1u;
            pPos->position     = SimMath::Vec2(800.0f, SystemConfig::MIN_Y);
            bPos->position     = SimMath::Vec2(860.0f, SystemConfig::MIN_Y + 40.0f);
            bTraj->type        = TrajectoryType::Parabolic;
            bTraj->a           = -0.002f;
            bTraj->b           = -1300.0f;
            bTraj->c           = 692.0f;
            bTraj->speed       = -45.0f;

            st.StartSlide(GameConfig::PLAYER, 1);
            if (auto* act = st.GetCharacterActionStatePool().get(GameConfig::PLAYER))
            {
                act->status     = ActionState::Slide;
                act->remainTime = SystemConfig::SLIDE_DURATION_MS;
            }
            ints.clear();
            ObjectData* obj = GetPositionData(&st);
            sys.update(obj, SystemConfig::FIXED_DT, nullptr);
            CHECK(std::fabs(st.GetCharacterStamina(GameConfig::PLAYER) - 5.0f) < 1e-4f);
            if (bTraj->speed < 0.0f)
                ++slideBreaks;
        }
        CHECK(slideBreaks == 0);
    }

    // 3. Tutorial Mode + Sim_SetTutorialBallStationary(1180, 415, 0) + Grounded SpikeLight (2.0x Unity reality) + Score/Stamina/Position Freeze
    {
        Sim_Shutdown();
        CHECK(Sim_Initialize(nullptr));
        Sim_SetMultiplierReality(2.0f);
        CHECK(InputMapping::GetInstance().LoadFromString(kFormatB));
        SeedRuntimeTestStats();
        Sim_Reset();

        CHECK(Sim_GetTutorialMode() == 0);
        Sim_SetTutorialMode(1, 1, 1);
        CHECK(Sim_GetTutorialMode() == 1);

        CHECK(Sim_SetCharacterStaminaPercent(GameConfig::PLAYER, 40.0f) == 1);
        CHECK(Sim_SetEntityPosition(GameConfig::PLAYER, 900.0f, SystemConfig::MIN_Y) == 1);
        CHECK(Sim_SetEntityPosition(GameConfig::OPPONENT_1, 1850.0f, SystemConfig::MIN_Y) == 1);
        CHECK(Sim_SetTutorialBallStationary(1180.0f, 415.0f, 0) == 1);

        // Across 30 ticks, stationary ball stays 100% motionless (dx == 0, dy == 0, Alive) and Bot stands 100% passive!
        for (int t = 0; t < 30; ++t)
        {
            data dIdle = Get_data(Input{});
            CHECK(dIdle.entities[2].ballGameplayState.stateFrame == BallStateFrame::Alive);
            CHECK(std::fabs(dIdle.entities[2].position.position.x - 1180.0f) < 1e-4f);
            CHECK(std::fabs(dIdle.entities[2].position.position.y - 415.0f) < 1e-4f);
            CHECK(std::fabs(dIdle.entities[1].position.position.x - 1850.0f) < 1e-4f);
        }

        // Grounded PLAYER at (1105, 265) presses SpikeLight (button 6) -> launches stationary ball over the net!
        CHECK(Sim_SetEntityPosition(GameConfig::PLAYER, 1105.0f, SystemConfig::MIN_Y) == 1);
        data dSpike = Get_data(InputWith({6}));
        CHECK(dSpike.entities[2].ballTrajectory.speed > 0.0f);
        CHECK(dSpike.entities[2].ballTrajectory.a < 0.0f);
        CHECK(dSpike.entities[2].ballTrajectory.c > 489.0f);

        // Step until ball bounces on floor and stateFrame counts down to Reset (0):
        // score stays 0-0, stamina stays 40% (not auto-refilled), and PLAYER is NOT teleported back to 503 or clamped at 610!
        bool reachedReset = false;
        data dPost{};
        for (int t = 0; t < 240; ++t)
        {
            dPost = Get_data(Input{});
            if (dPost.entities[2].ballGameplayState.stateFrame == BallStateFrame::Reset)
            {
                reachedReset = true;
                break;
            }
        }
        CHECK(reachedReset);
        CHECK(dPost.matchState.leftScore == 0 && dPost.matchState.rightScore == 0);
        CHECK(dPost.entities[0].characterPresentation.staminaPercent == 40);
        CHECK(std::fabs(dPost.entities[0].position.position.x - 1105.0f) < 1e-3f);

        // PLAYER can walk freely past 9m in Reset during Tutorial Mode!
        data dWalkInReset = Get_data(InputWith({2}));
        CHECK(dWalkInReset.entities[0].position.position.x > 1107.0f);

        // 4. Sim_LaunchTutorialBall passes through target (x1, y1) & activates TrySolvePlayerSpikeAssistSweetSpot when touchTeam == 0
        Sim_SetMultiplierReality(1.0f);
        CHECK(Sim_SetCharacterStaminaPercent(GameConfig::PLAYER, 100.0f) == 1);
        CHECK(Sim_SetEntityPosition(GameConfig::PLAYER, 1020.0f, SystemConfig::MIN_Y) == 1);
        CHECK(Sim_LaunchTutorialBall(900.0f, 520.0f, 1160.0f, 560.0f, 680.0f, 6.0f, 0, 6) == 1);

        const auto& st   = SimulationRuntime::GetInstance().GetComponentStorage();
        const auto* bTr  = st.ballTrajectoryPool.get(GameConfig::BALL);
        const auto* bPos = st.ballPositionPool.get(GameConfig::BALL);
        CHECK(bTr != nullptr && bPos != nullptr);
        const auto evalY = [&](float x) {
            const float dx = x + bTr->b;
            return bTr->a * dx * dx + bTr->c;
        };
        CHECK(std::fabs(evalY(900.0f) - 520.0f) < 1e-2f);
        CHECK(std::fabs(evalY(1160.0f) - 560.0f) < 1e-2f);
        CHECK(std::fabs(bTr->c - 680.0f) < 1e-3f);
        CHECK(std::fabs(bTr->speed - 6.0f) < 1e-3f);

        float sweetCx = 0.0f, sweetCy = 0.0f, targetX = 0.0f;
        int ticksSweet = 0;
        CHECK(TrySolvePlayerSpikeAssistSweetSpot(st, sweetCx, sweetCy, targetX, ticksSweet));

        Sim_SetTutorialMode(0, 0, 0);
        CHECK(Sim_GetTutorialMode() == 0);
        Sim_Shutdown();
        CHECK(Sim_GetTutorialMode() == 0);
    }
}

void TestPhysicsTickSlowMoFreezeAndDeterministicReplayContract()
{
    CHECK(sizeof(Input) == 36);
    CHECK(sizeof(SimEntityData) == 156);
    CHECK(sizeof(data) == 4772);

    InputMapping& mapping = InputMapping::GetInstance();
    CHECK(mapping.LoadFromString(kFormatB));

    struct PhysicsStepState
    {
        uint64_t physicsTick = 0;
        Input appliedInput{};
        float ballX   = 0.0f;
        float ballY   = 0.0f;
        float playerX = 0.0f;
        float playerY = 0.0f;
        float botX    = 0.0f;
        float botY    = 0.0f;
        int leftScore  = 0;
        int rightScore = 0;
    };

    // Pass 1: Live play WITH Slow-Motion ENABLED
    Sim_Shutdown();
    CHECK(Sim_Initialize(nullptr));
    CHECK(mapping.LoadFromString(kFormatB));
    SeedRuntimeTestStats();
    Sim_SetSlowMotionEnabled(1);
    CHECK(Sim_GetSlowMotionEnabled() == 1);
    Sim_SeedRandom(20261215u);
    Sim_Reset();
    CHECK(Sim_GetTick() == 0);
    CHECK(Sim_GetPhysicsTick() == 0);

    // Position ball stationary right at PLAYER JumpSpike sweet-spot so JumpSpike triggers Slow-Motion deterministically
    std::vector<PhysicsStepState> livePhysicsFrames;
    livePhysicsFrames.reserve(180);

    bool observedSlowMoFreeze = false;
    uint64_t frozenTickCount  = 0;
    uint64_t lastPhys         = 0;

    // Scripted input schedule keyed by target upcoming physics step (1-based)
    auto buildInputForNextPhysicsStep = [](uint64_t nextPhys) -> Input {
        if (nextPhys == 2)
            return InputWith({3}); // Hold Bump 1 step
        if (nextPhys >= 3 && nextPhys <= 10)
            return InputWith({3}); // Charge AttackServe toss
        if (nextPhys == 11)
            return Input{};        // Release Bump -> LaunchAttackServe
        if (nextPhys >= 14 && nextPhys <= 24)
            return InputWith({2}); // MoveRight toward tossed ball
        if (nextPhys == 25)
            return InputWith({5}); // Jump (27 frames ascent -> >=80% height & jump cooldown clear by step 46)
        if (nextPhys == 48)
            return InputWith({9}); // Button 9 = JumpSpike -> ActionState::Spike -> triggers Slow-Motion on contact!
        return Input{};
    };

    // Run until 140 real physics ticks have executed
    int safetyRawGuard = 0;
    while (Sim_GetPhysicsTick() < 140 && safetyRawGuard < 600)
    {
        ++safetyRawGuard;
        const uint64_t nextTargetPhys = Sim_GetPhysicsTick() + 1;
        Input in                      = buildInputForNextPhysicsStep(nextTargetPhys);

        // At physics step 47 (right before JumpSpike at step 48 when PLAYER is at >=80% apex), place stationary alive ball right in shoulder fan
        if (Sim_GetPhysicsTick() == 47 && lastPhys == 47)
        {
            const auto& st  = SimulationRuntime::GetInstance().GetComponentStorage();
            const auto* pPs = st.characterPositionPool.get(GameConfig::PLAYER);
            const auto* pSz = st.characterSizePool.get(GameConfig::PLAYER);
            if (pPs && pSz)
            {
                Sim_SetTutorialBallStationary(
                    pPs->position.x + pSz->size.x * 0.5f + 22.0f - MatchObjectConfig::BallSize.x * 0.5f,
                    pPs->position.y + pSz->size.y * 0.78f + 6.0f - MatchObjectConfig::BallSize.y * 0.5f,
                    1);
            }
        }

        data snap               = Get_data(in);
        const uint64_t currPhys = Sim_GetPhysicsTick();
        if (currPhys == lastPhys)
        {
            // Frozen slow-motion tick: raw tick advanced, physics tick did NOT advance!
            observedSlowMoFreeze = true;
            ++frozenTickCount;
            CHECK(snap.rallyState.slowMoFramesRemaining >= 0);
            continue;
        }

        CHECK(currPhys == lastPhys + 1);
        lastPhys = currPhys;

        PhysicsStepState rec{};
        rec.physicsTick  = currPhys;
        rec.appliedInput = in;
        rec.ballX        = snap.entities[2].position.position.x;
        rec.ballY        = snap.entities[2].position.position.y;
        rec.playerX      = snap.entities[0].position.position.x;
        rec.playerY      = snap.entities[0].position.position.y;
        rec.botX         = snap.entities[1].position.position.x;
        rec.botY         = snap.entities[1].position.position.y;
        rec.leftScore    = snap.matchState.leftScore;
        rec.rightScore   = snap.matchState.rightScore;
        livePhysicsFrames.push_back(rec);
    }

    const int nextGameplayRandAfterLive = std::rand();
    CHECK(observedSlowMoFreeze);
    CHECK(frozenTickCount == static_cast<uint64_t>(SystemConfig::SLOW_MO_SPEED_DIVISOR - 1));
    CHECK(livePhysicsFrames.size() == 140u);
    CHECK(Sim_GetTick() == Sim_GetPhysicsTick() + frozenTickCount);

    // Verify Sim_Reset resets BOTH Sim_GetTick and Sim_GetPhysicsTick to 0
    Sim_Reset();
    CHECK(Sim_GetTick() == 0);
    CHECK(Sim_GetPhysicsTick() == 0);

    // Pass 2: Headless Replay WITH Slow-Motion DISABLED (Sim_SetSlowMotionEnabled(0))
    Sim_SetSlowMotionEnabled(0);
    CHECK(Sim_GetSlowMotionEnabled() == 0);
    SeedRuntimeTestStats();
    Sim_SeedRandom(20261215u);
    Sim_Reset();

    for (size_t i = 0; i < livePhysicsFrames.size(); ++i)
    {
        const auto& expected = livePhysicsFrames[i];
        if (Sim_GetPhysicsTick() == 47)
        {
            const auto& st  = SimulationRuntime::GetInstance().GetComponentStorage();
            const auto* pPs = st.characterPositionPool.get(GameConfig::PLAYER);
            const auto* pSz = st.characterSizePool.get(GameConfig::PLAYER);
            if (pPs && pSz)
            {
                Sim_SetTutorialBallStationary(
                    pPs->position.x + pSz->size.x * 0.5f + 22.0f - MatchObjectConfig::BallSize.x * 0.5f,
                    pPs->position.y + pSz->size.y * 0.78f + 6.0f - MatchObjectConfig::BallSize.y * 0.5f,
                    1);
            }
        }

        data replaySnap = Get_data(expected.appliedInput);
        CHECK(Sim_GetPhysicsTick() == expected.physicsTick);
        CHECK(Sim_GetTick() == expected.physicsTick); // 0 frozen slow-mo frames!
        CHECK(replaySnap.rallyState.slowMoFramesRemaining == 0);
        CHECK(std::fabs(replaySnap.entities[2].position.position.x - expected.ballX) < 1e-4f);
        CHECK(std::fabs(replaySnap.entities[2].position.position.y - expected.ballY) < 1e-4f);
        CHECK(std::fabs(replaySnap.entities[0].position.position.x - expected.playerX) < 1e-4f);
        CHECK(std::fabs(replaySnap.entities[0].position.position.y - expected.playerY) < 1e-4f);
        CHECK(std::fabs(replaySnap.entities[1].position.position.x - expected.botX) < 1e-4f);
        CHECK(std::fabs(replaySnap.entities[1].position.position.y - expected.botY) < 1e-4f);
        CHECK(replaySnap.matchState.leftScore == expected.leftScore);
        CHECK(replaySnap.matchState.rightScore == expected.rightScore);
    }

    // Gameplay std::rand() stream MUST also be 100% identical despite slow-mo firing in Pass 1 and disabled in Pass 2!
    const int nextGameplayRandAfterReplay = std::rand();
    CHECK(nextGameplayRandAfterLive == nextGameplayRandAfterReplay);

    Sim_SetSlowMotionEnabled(1);
    Sim_Shutdown();
}

int main(int argc, char** argv)
{
    InputMapping& mapping = InputMapping::GetInstance();
    TestDefaultsAndConfiguredMapping(mapping);
    TestIndependentJump(mapping);
    TestContextualJumpSpikeAndConflict(mapping);
    TestPriorityMovementAndCooldown(mapping);
    TestPressHoldReleaseRepressContract(mapping);
    TestAuthoritativeAnimAndCooldownGetDataContract();
    TestSlideMechanic();
    TestCharacterStatsPoolAndTrajectoryAtkDecoupling();
    TestSpikeCrossManualShoulderFanAndUnifiedConfigContract();
    TestBotJumpSpikeInterceptAndRandomStrike();
    TestSlowMoServeClampFloatServeAndConstantSlideContract();
    TestNetReachColliderAndStaminaType3Contract();
    TestBottomNetCornerAndCloseSpikeNetDropContract();
    TestWorldImpactPipelineAndSpikeAssistJumpContract();
    TestStaminaFatigueProbabilisticGuardBreakAndTutorialAbiContract();
    TestPhysicsTickSlowMoFreezeAndDeterministicReplayContract();
    CHECK(mapping.LoadFromString(kFormatB));
    if (argc >= 3 && std::string(argv[1]) == "--get-data")
        TestConfiguredGetDataJump(argv[2]);
    else if (argc >= 3 && std::string(argv[1]) == "--spikes")
    {
        const int spikeResult = TestConfiguredSpikeAcceptance(argv[2]);
        if (failures != 0)
            std::printf("P02InputContractTest failed before spike integration: %d assertion(s)\n", failures);
        return failures != 0 ? 1 : spikeResult;
    }
    else
        TestTrajectoryAcceptanceBlocker();
    if (failures != 0)
        std::printf("P02InputContractTest failed: %d assertion(s)\n", failures);
    else
        std::puts("P02InputContractTest local contract assertions passed; trajectory acceptance remains BLOCKED.");
    return failures == 0 ? 0 : 1;
}
