#include "RallyStateUtils.h"
#include "../../Utils/SimLog.h"

void MoveCharacterTowardLanding(IntentStorage* intentStorage,
                                ComponentStorage* componentStorage,
                                int index,
                                float landingX,
                                float speed)
{
    auto characterPos = componentStorage->GetCharacterPositionPool().get(index);
    if (!characterPos)
        return;

    // Chỉ tự động di chuyển đón bóng khi điểm rơi (landingX) nằm bên phần sân của đội đó.
    const bool isLeftTeam = (index < ChunkConfig::CHARACTER_PER_MATCH / 2);
    if (isLeftTeam)
    {
        if (landingX <= 0.0f || landingX >= BigRect::NET_X)
            return;
    }
    else
    {
        if (landingX < BigRect::NET_X || landingX > SystemConfig::MAX_X_RIGHT)
            return;
    }

    const float targetStandX  = ComputeBumpAssistStandX(*componentStorage, static_cast<Entity>(index), landingX);
    const float dx            = targetStandX - characterPos->position.x;
    const float absDx         = std::abs(dx);
    constexpr float kStopEps  = 0.5f;

    if (absDx <= kStopEps)  // đã tới đúng vị trí đứng đón bóng/đập bóng dưới đất, khóa moveX = 0 để không bị thanh trượt làm lệch
    {
        if (auto* existingIntent = intentStorage->GetCharacterIntentPool().get(index))
        {
            existingIntent->moveX = 0.0f;
        }
        return;
    }

    int direction1 = (characterPos->position.x < targetStandX) ? 1 : -1;
    const float step = std::min(absDx, speed);

    auto& characterIntentPool = intentStorage->GetCharacterIntentPool();
    auto characterIntent      = characterIntentPool.get(index);

    if (characterIntent == nullptr)
    {
        CharacterIntent c;
        c.moveX = step * direction1;
        characterIntentPool.add(index, c);
    }
    else
    {
        characterIntent->moveX = step * direction1;
    }
}

void UpdateRallyTouch(ComponentStorage* componentStorage, int index, int maxCharacterPerSideCourt)
{
    auto rallyState = componentStorage->GetRallyStatePool().get(DEFAULT_MATCH);
    if (!rallyState)
        return;

    if (rallyState->lastTouch / maxCharacterPerSideCourt == index / maxCharacterPerSideCourt)
    {
        rallyState->touchCount++;
    }
    else
    {
        rallyState->touchCount = 1;
    }

    rallyState->lastTouch = index;  // lưu lại entity vừa đánh bóng
}

void ApplyCharacterActionState(ComponentStorage* componentStorage, int index, ActionState lastEvent)
{
    auto charState = componentStorage->GetCharacterActionStatePool().get(index);
    if (!charState)
        return;

    // Trình tự 3 bước chuẩn:
    // 1. Tính thời gian nhảy của nhân vật: jumpTime = BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT)
    const float jumping         = componentStorage->GetEffectiveCharacterJumpingStat(index);
    const float jumpTimeSeconds = SystemConfig::ComputeJumpUpDurationSeconds(jumping);

    // 2. Tính thời gian cooldown dựa trên jumpTime và tỉ lệ cooldown của hành động
    const float cooldownMs      = ActionStateInfo::ComputeCooldownMsFromJumpTime(lastEvent, jumpTimeSeconds);

    // 3. Gán trạng thái và thời gian cooldown
    charState->status           = lastEvent;
    charState->remainTime       = cooldownMs;
}

void LogTrajectoryEvent(std::ofstream* logFile,
                        int frame,
                        int index,
                        ActionState lastEvent,
                        ComponentStorage* componentStorage)
{
    if (!logFile || !logFile->is_open())
        return;

    auto playerPos   = componentStorage->GetCharacterPositionPool().get(GameConfig::PLAYER);
    auto opponentPos = componentStorage->GetCharacterPositionPool().get(GameConfig::OPPONENT_1);

    const char* playerEvent   = (index == GameConfig::PLAYER) ? ActionStateToString(lastEvent) : "None";
    const char* opponentEvent = (index == GameConfig::OPPONENT_1) ? ActionStateToString(lastEvent) : "None";

    (*logFile) << frame << ',' << playerPos->position.x << ',' << playerPos->position.y << ',' << playerEvent << ','
               << opponentPos->position.x << ',' << opponentPos->position.y << ',' << opponentEvent << '\n';
}
