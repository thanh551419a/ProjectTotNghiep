#pragma once

// [Replay] Cầu nối ReplayFile -> AIInputSystem (qua RunModeData::replay). Mỗi tick, AIInputSystem của
// từng nhân vật hỏi IntentFor() và ghi đúng ý định trả về vào IntentStorage.
//
// Đổi Move thành moveX như bộ điều khiển gốc của từng bên:
//   - PLAYER (sân trái): giống PlayerInputSystem = tốc độ người chơi x (chỉ số tốc độ hiệu lực / 100).
//   - OPPONENT_1 (sân phải): giống AIInputSystem = SystemConfig::SPEED.
// Có "MoveX" trong file thì dùng nguyên giá trị đó.
//
// Việc phụ PlayerInputSystem làm ngoài ý định mà replay làm lại: cờ "đang chuẩn bị giao bóng tấn công"
// (PrepareAttackServe bật, LaunchAttackServe tắt, hết lúc chờ giao bóng của sân trái thì tắt).
// CHƯA làm lại: hỗ trợ đập bóng (WorldImpactIntent) - file ghi khi bật hỗ trợ đập sẽ lệch ở cú nhảy đập.

#include "Config/Match/RunMode.h"
#include "ReplayFile.h"

#include <cstdint>
#include <vector>

class ComponentStorage;

namespace Replay
{
class ReplayDriver final : public ReplayIntentSource
{
public:
    // shadowPlayer / shadowBot: bên đó lúc ghi là bot -> bot vẫn tự quyết rồi bị ghi đè (xem ShadowBot).
    ReplayDriver(const ReplayFile& file, bool shadowPlayer, bool shadowBot)
        : _file(file), _queried(file.frames.size(), 0), _shadowPlayer(shadowPlayer), _shadowBot(shadowBot)
    {
    }

    void Attach(ComponentStorage* storage) { _storage = storage; }
    // Gọi ngay TRƯỚC mỗi SimulationRuntime::Update với runtime.GetTick().
    void BeginTick(uint64_t tick) { _tick = tick; }

    bool IntentFor(int entity, float& moveX, int& finalIntent) override;
    bool ShadowBot(int entity) const override;
    void OnBotDecided(int entity, float moveX, int finalIntent) override;

    struct SideStats
    {
        long long actions = 0;    // frame có Action khác None đã đưa vào mô phỏng
        long long moveFrames = 0; // frame có moveX khác 0
        long long dropped = 0;    // frame có input trong file nhưng không tick nào hỏi tới
        long long mismatches = 0; // chế độ shadow: frame bot tự quyết HÀNH ĐỘNG khác file (dấu hiệu đã lệch)
    };
    struct Summary
    {
        SideStats player;
        SideStats bot;
        std::vector<long long> droppedFrames;  // tối đa 20 frame đầu tiên bị bỏ
        std::vector<long long> mismatchFrames; // tối đa 20 frame đầu tiên bot quyết khác file
    };
    // Gọi sau khi chạy xong.
    Summary Summarize() const;

private:
    float MoveX(int entity, const SideInput& side) const;
    void UpdateAttackServeFlag(int finalIntent);

    const ReplayFile& _file;
    ComponentStorage* _storage = nullptr;
    uint64_t _tick             = 0;
    std::vector<uint8_t> _queried;  // bit 1 = PLAYER đã hỏi frame này, bit 2 = OPPONENT_1
    bool _shadowPlayer = false;
    bool _shadowBot    = false;
    // Ý định bot vừa tự quyết ở tick hiện tại (chế độ shadow), so với file trong IntentFor.
    bool _hasDecided[2] = {false, false};
    int _decidedIntent[2]  = {0, 0};
    SideStats _player;
    SideStats _bot;
    std::vector<long long> _mismatchFrames;
};
}  // namespace Replay
