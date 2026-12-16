#pragma once

// [Replay] Đọc file JSON "ai bấm gì ở frame nào" để ReplayRunner mô phỏng lại một trận bằng core.
//
// Nhận ba dạng file:
//   1. Mảng các frame:            [ {"Frame":140, "Player":{...}, "Bot":{...}}, ... ]
//   2. JSON Lines (mỗi dòng 1 frame), đúng dạng một object frame ở trên.
//   3. Object có phần đầu (khuyên dùng, vì core có std::rand nên thiếu seed là mô phỏng lệch):
//      { "version":1, "match_id":"...", "seed":1234, "keep_slowmo":true, "spike_assist":0,
//        "player_id":"P01", "opponent_id":"BOT",
//        "stats": {"player":[atk,def,spd,jump], "bot":[atk,def,spd,jump]},
//        "frames": [ ... ] }
//
// Một frame: "Frame" (số nguyên >= 0, = tick của SimulationRuntime), "Player" và "Bot", mỗi bên có
//   "Action": tên trong enum FinalIntent ("None", "Jump", "Spike", ..., "PrepareAttackServe", "LaunchAttackServe")
//   "Move"  : "None" | "Left" | "Right"
//   "MoveX" : (tuỳ chọn) số thực, dùng NGUYÊN giá trị này thay cho Move - mô phỏng lại chính xác tuyệt đối.
// Frame không có trong file = cả hai bên None/None (không bấm gì). Thiếu "Player"/"Bot" cũng là None.

#include <array>
#include <cstdint>
#include <string>
#include <string_view>
#include <vector>

namespace Replay
{
enum class MoveDir
{
    None,
    Left,
    Right
};

struct SideInput
{
    int finalIntent = 0;  // giá trị enum FinalIntent
    MoveDir move    = MoveDir::None;
    bool hasMoveX   = false;
    float moveX     = 0.0f;

    bool IsEmpty() const { return finalIntent == 0 && move == MoveDir::None && (!hasMoveX || moveX == 0.0f); }
};

struct FrameInput
{
    SideInput player;
    SideInput bot;
};

struct Header
{
    int version = 0;  // 0 = file không có phần đầu (dạng 1 hoặc 2)
    std::string matchId;
    std::string playerId;
    std::string opponentId;
    std::string gameVersion;
    bool hasSeed = false;
    unsigned int seed = 0;
    bool hasKeepSlowMo = false;
    bool keepSlowMo    = true;
    bool hasSpikeAssist = false;
    bool spikeAssist    = false;
    bool hasPlayerStats = false;
    bool hasBotStats    = false;
    std::array<float, 4> playerStats{};
    std::array<float, 4> botStats{};
};

struct ReplayFile
{
    Header header;
    std::vector<FrameInput> frames;  // chỉ số = Frame; frame vắng mặt là None/None
    int frameObjects = 0;            // số object frame thực có trong file

    // Frame lớn nhất có trong file, -1 nếu file không có frame nào.
    long long LastFrame() const { return static_cast<long long>(frames.size()) - 1; }
    const FrameInput* At(uint64_t frame) const { return frame < frames.size() ? &frames[frame] : nullptr; }
};

// Chặn file hỏng làm cạn bộ nhớ: 2.000.000 frame = 9,2 giờ ở 60 tick/s.
constexpr long long kMaxFrame = 2000000;

// Tên <-> giá trị enum FinalIntent. Tên phân biệt hoa thường, đúng như trong FinalIntent.h.
bool ParseIntentName(std::string_view name, int& out);
const char* IntentName(int finalIntent);  // "?" nếu ngoài enum
bool ParseMoveName(std::string_view name, MoveDir& out);
const char* MoveName(MoveDir move);

// Đọc từ chuỗi JSON. Lỗi thì trả về false, `error` có số frame / vị trí gây lỗi, `out` không dùng được.
bool LoadReplayJson(const std::string& text, ReplayFile& out, std::string& error);
bool LoadReplayFile(const std::string& path, ReplayFile& out, std::string& error);
}  // namespace Replay
