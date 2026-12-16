#include "ReplayDriver.h"

#include "Config/System/SystemConf.h"
#include "ECSCore/ComponentStorage/ComponentStorage.h"
#include "Gameplay/FinalIntent.h"
#include "Input/InputMapping.h"

namespace Replay
{
float ReplayDriver::MoveX(int entity, const SideInput& side) const
{
    if (side.hasMoveX)
        return side.moveX;
    if (side.move == MoveDir::None)
        return 0.0f;
    float speed = SystemConfig::SPEED;  // AIInputSystem
    if (entity == GameConfig::PLAYER && _storage != nullptr)
    {
        // Đúng công thức PlayerInputSystem.
        const float base      = SystemConfig::BASE_SPEED_STAT;
        const float statSpeed = _storage->GetEffectiveCharacterSpeedStat(GameConfig::PLAYER);
        speed = InputMapping::GetInstance().GetPlayerSpeed() * (base > 0.0f ? statSpeed / base : 0.0f);
    }
    return side.move == MoveDir::Left ? -speed : speed;
}

void ReplayDriver::UpdateAttackServeFlag(int finalIntent)
{
    if (_storage == nullptr)
        return;
    const auto* ball  = _storage->GetBallGameplayStatePool().get(DEFAULT_MATCH);
    const auto* match = _storage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    const bool serveReset = ball != nullptr && ball->stateFrame == BallStateFrame::Reset && match != nullptr &&
                            match->servingTeam == Team::LEFT;
    if (!serveReset || finalIntent == static_cast<int>(FinalIntent::LaunchAttackServe))
        _storage->SetPreparingAttackServe(false);
    else if (finalIntent == static_cast<int>(FinalIntent::PrepareAttackServe))
        _storage->SetPreparingAttackServe(true);
}

bool ReplayDriver::ShadowBot(int entity) const
{
    return entity == GameConfig::PLAYER ? _shadowPlayer : entity == GameConfig::OPPONENT_1 ? _shadowBot : false;
}

void ReplayDriver::OnBotDecided(int entity, float /*moveX*/, int finalIntent)
{
    const int i = entity == GameConfig::PLAYER ? 0 : 1;
    _hasDecided[i]    = true;
    _decidedIntent[i] = finalIntent;
}

bool ReplayDriver::IntentFor(int entity, float& moveX, int& finalIntent)
{
    const bool isPlayer = entity == GameConfig::PLAYER;
    if (!isPlayer && entity != GameConfig::OPPONENT_1)
        return false;  // core chỉ có hai nhân vật thi đấu

    const FrameInput* frame = _file.At(_tick);
    if (frame != nullptr)
        _queried[_tick] |= isPlayer ? 1 : 2;
    const SideInput none{};
    const SideInput& side = frame ? (isPlayer ? frame->player : frame->bot) : none;

    moveX       = MoveX(entity, side);
    finalIntent = side.finalIntent;
    if (isPlayer && !_shadowPlayer)  // chỉ người chơi (PlayerInputSystem) mới bật/tắt cờ này
        UpdateAttackServeFlag(finalIntent);

    SideStats& stats = isPlayer ? _player : _bot;
    const int i      = isPlayer ? 0 : 1;
    if (_hasDecided[i])
    {
        _hasDecided[i] = false;
        // Chỉ so HÀNH ĐỘNG. moveX trong log là giá trị SAU các hệ khác (tự chạy tới điểm rơi sau cú đỡ -
        // RallyStateUtils, đi về vị trí sau mỗi điểm - FramePreparationSystem), không phải giá trị bot quyết.
        if (_decidedIntent[i] != finalIntent)
        {
            ++stats.mismatches;
            if (_mismatchFrames.size() < 20)
                _mismatchFrames.push_back(static_cast<long long>(_tick));
        }
    }
    if (finalIntent != 0)
        ++stats.actions;
    if (moveX != 0.0f)
        ++stats.moveFrames;
    return moveX != 0.0f || finalIntent != 0;
}

ReplayDriver::Summary ReplayDriver::Summarize() const
{
    Summary s;
    s.player = _player;
    s.bot    = _bot;
    s.mismatchFrames = _mismatchFrames;
    for (size_t f = 0; f < _file.frames.size(); ++f)
    {
        const bool lostPlayer = !_file.frames[f].player.IsEmpty() && !(_queried[f] & 1);
        const bool lostBot    = !_file.frames[f].bot.IsEmpty() && !(_queried[f] & 2);
        s.player.dropped += lostPlayer ? 1 : 0;
        s.bot.dropped += lostBot ? 1 : 0;
        if ((lostPlayer || lostBot) && s.droppedFrames.size() < 20)
            s.droppedFrames.push_back(static_cast<long long>(f));
    }
    return s;
}
}  // namespace Replay
