// [Replay] Unit test cho ReplayFile (đọc JSON đầu vào của ReplayRunner). Chạy: ReplayFileTest.exe
// Không dùng framework: mỗi CHECK sai in dòng lỗi, cuối cùng exit code = số lỗi.

#include "ReplayFile.h"
#include "Gameplay/FinalIntent.h"

#include <cstdio>
#include <string>

namespace
{
int g_failed = 0;
int g_checks = 0;

#define CHECK(cond)                                                                \
    do                                                                             \
    {                                                                              \
        ++g_checks;                                                                \
        if (!(cond))                                                               \
        {                                                                          \
            ++g_failed;                                                            \
            std::printf("FAIL %s:%d  %s\n", __FILE__, __LINE__, #cond);            \
        }                                                                          \
    } while (0)

using namespace Replay;

bool Load(const std::string& text, ReplayFile& f, std::string& err) { return LoadReplayJson(text, f, err); }

void TestIntentNames()
{
    int v = -1;
    CHECK(ParseIntentName("None", v) && v == 0);
    CHECK(ParseIntentName("PrepareAttackServe", v) && v == static_cast<int>(FinalIntent::PrepareAttackServe));
    CHECK(ParseIntentName("LaunchAttackServe", v) && v == static_cast<int>(FinalIntent::LaunchAttackServe));
    CHECK(ParseIntentName("SpikeStrong", v) && v == static_cast<int>(FinalIntent::SpikeStrong));
    CHECK(!ParseIntentName("spike", v));  // phân biệt hoa thường
    CHECK(!ParseIntentName("", v));
    // Tên <-> số đi một vòng cho mọi giá trị enum.
    for (int i = 0; i <= static_cast<int>(FinalIntent::LaunchAttackServe); ++i)
        CHECK(ParseIntentName(IntentName(i), v) && v == i);
    CHECK(std::string(IntentName(99)) == "?");
    MoveDir m;
    CHECK(ParseMoveName("Left", m) && m == MoveDir::Left);
    CHECK(ParseMoveName("Right", m) && m == MoveDir::Right);
    CHECK(ParseMoveName("None", m) && m == MoveDir::None);
    CHECK(!ParseMoveName("left", m));
}

void TestUserFormatSingleObject()
{
    // Đúng ví dụ người dùng đưa (một frame).
    ReplayFile f;
    std::string err;
    CHECK(Load(R"({"Bot":{"Action":"None","Move":"None"},"Frame":140,
                   "Player":{"Action":"PrepareAttackServe","Move":"None"}})",
               f, err));
    CHECK(f.frameObjects == 1);
    CHECK(f.LastFrame() == 140);
    CHECK(f.header.version == 0 && !f.header.hasSeed);
    CHECK(f.At(140)->player.finalIntent == static_cast<int>(FinalIntent::PrepareAttackServe));
    CHECK(f.At(140)->bot.IsEmpty());
    CHECK(f.At(0)->player.IsEmpty() && f.At(139)->bot.IsEmpty());  // frame vắng mặt = None/None
    CHECK(f.At(141) == nullptr);
}

void TestArraySparseAndMoves()
{
    ReplayFile f;
    std::string err;
    CHECK(Load(R"([
        {"Frame":0,  "Player":{"Action":"None","Move":"Left"}},
        {"Frame":5,  "Player":{"Action":"Jump","Move":"Right"}, "Bot":{"Action":"Spike","Move":"None"}},
        {"Frame":3,  "Bot":{"Action":"None","Move":"Left","MoveX":-7.5}}
    ])",
               f, err));
    CHECK(err.empty());
    CHECK(f.frameObjects == 3 && f.LastFrame() == 5);
    CHECK(f.At(0)->player.move == MoveDir::Left);
    CHECK(f.At(5)->player.finalIntent == static_cast<int>(FinalIntent::Jump));
    CHECK(f.At(5)->player.move == MoveDir::Right);
    CHECK(f.At(5)->bot.finalIntent == static_cast<int>(FinalIntent::Spike));
    CHECK(f.At(3)->bot.hasMoveX && f.At(3)->bot.moveX == -7.5f);
    CHECK(f.At(4)->player.IsEmpty());  // không theo thứ tự, thiếu frame 4: vẫn đúng
}

void TestJsonLines()
{
    ReplayFile f;
    std::string err;
    CHECK(Load("{\"Frame\":1,\"Player\":{\"Action\":\"Bump\",\"Move\":\"None\"}}\r\n\r\n"
               "{\"Frame\":2,\"Bot\":{\"Action\":\"Set\",\"Move\":\"Right\"}}\n",
               f, err));
    CHECK(f.frameObjects == 2);
    CHECK(f.At(1)->player.finalIntent == static_cast<int>(FinalIntent::Bump));
    CHECK(f.At(2)->bot.move == MoveDir::Right);
}

void TestHeader()
{
    ReplayFile f;
    std::string err;
    CHECK(Load(R"({"version":1, "match_id":"m1", "seed":4294967295, "keep_slowmo":false, "spike_assist":1,
                   "player_id":"P01", "opponent_id":"BOT",
                   "stats":{"player":[180,100,100,170], "bot":[180,100,100,100]},
                   "frames":[{"Frame":0}]})",
               f, err));
    CHECK(f.header.version == 1 && f.header.matchId == "m1");
    CHECK(f.header.hasSeed && f.header.seed == 4294967295u);
    CHECK(f.header.hasKeepSlowMo && !f.header.keepSlowMo);
    CHECK(f.header.hasSpikeAssist && f.header.spikeAssist);
    CHECK(f.header.playerId == "P01" && f.header.opponentId == "BOT");
    CHECK(f.header.hasPlayerStats && f.header.playerStats[3] == 170.0f);
    CHECK(f.header.hasBotStats && f.header.botStats[0] == 180.0f);
    CHECK(f.At(0)->player.IsEmpty());
}

void TestErrors()
{
    ReplayFile f;
    std::string err;
    // Tên hành động sai: báo đúng frame.
    CHECK(!Load(R"([{"Frame":7,"Player":{"Action":"Spke","Move":"None"}}])", f, err));
    CHECK(err.find("frame 7") != std::string::npos && err.find("Spke") != std::string::npos);
    // Move sai.
    CHECK(!Load(R"([{"Frame":1,"Bot":{"Action":"None","Move":"Up"}}])", f, err));
    // Frame trùng.
    CHECK(!Load(R"([{"Frame":2},{"Frame":2}])", f, err));
    CHECK(err.find("hai lan") != std::string::npos);
    // Frame âm, quá lớn, không phải số nguyên, thiếu.
    CHECK(!Load(R"([{"Frame":-1}])", f, err));
    CHECK(!Load(R"([{"Frame":99999999}])", f, err));
    CHECK(!Load(R"([{"Frame":1.5}])", f, err));
    CHECK(!Load(R"([{"Player":{}}])", f, err));
    // Kiểu sai.
    CHECK(!Load(R"([{"Frame":1,"Player":"Jump"}])", f, err));
    CHECK(!Load(R"([{"Frame":1,"Player":{"Action":3}}])", f, err));
    CHECK(!Load(R"([{"Frame":1,"Player":{"MoveX":"7"}}])", f, err));
    // Phần đầu sai.
    CHECK(!Load(R"({"version":2,"frames":[{"Frame":0}]})", f, err));
    CHECK(!Load(R"({"version":1,"seed":-3,"frames":[{"Frame":0}]})", f, err));
    CHECK(!Load(R"({"version":1,"stats":{"player":[1,2,3]},"frames":[{"Frame":0}]})", f, err));
    CHECK(!Load(R"({"version":1})", f, err));
    // Rỗng / JSON hỏng.
    CHECK(!Load("[]", f, err));
    CHECK(!Load("[{\"Frame\":1", f, err));
    CHECK(!Load("", f, err));
    CHECK(!Load("{\"Frame\":1}\n{\"Frame\":oops}", f, err));
    CHECK(err.find("dong 2") != std::string::npos);
    // Lỗi thì không để lại dữ liệu dở dang.
    CHECK(f.frames.empty() && f.frameObjects == 0);
}

void TestNullMeansNone()
{
    ReplayFile f;
    std::string err;
    CHECK(Load(R"([{"Frame":0,"Player":null,"Bot":{"Action":null,"Move":null}}])", f, err));
    CHECK(f.At(0)->player.IsEmpty() && f.At(0)->bot.IsEmpty());
}
}  // namespace

int main()
{
    TestIntentNames();
    TestUserFormatSingleObject();
    TestArraySparseAndMoves();
    TestJsonLines();
    TestHeader();
    TestErrors();
    TestNullMeansNone();
    std::printf("ReplayFileTest: %d check, %d loi\n", g_checks, g_failed);
    return g_failed;
}
