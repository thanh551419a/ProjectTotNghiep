// [Replay] ReplayRunner: mô phỏng lại một trận từ file JSON "ai bấm gì ở frame nào", bằng đúng
// SimulationRuntime của game (core-os-lib), KHÔNG cửa sổ, KHÔNG Axmol - chạy độc lập như MatchRunner.
//
// Cách dùng:
//   ReplayRunner.exe --in tran.json --out <thư mục> [--match-id ID] [--seed S] [--keep-slowmo 0|1]
//                    [--player-stats a,d,s,j] [--bot-stats a,d,s,j] [--tail N] [--max-frames N]
//                    [--left-controller human|rulebot|mlbot] [--right-controller human|rulebot|mlbot]
//                    [--player-id ID] [--opponent-id ID] [--ml-quick-spike P] [--no-json]
//
// Bên nào lúc ghi là BOT (--left/--right-controller rulebot|mlbot) thì bot vẫn tự quyết rồi bị ghi đè bằng
// ý định trong file: bot luật rút std::rand của core, bỏ qua nó là chuỗi random của core lệch. Muốn khớp thì
// chạy với cùng bot lúc ghi (cùng model SPIKE_MODEL_FILE, profile SPIKE_BOT_PROFILE, --ml-quick-spike).
// Báo cáo đếm frame bot tự quyết khác file (*_mismatches): khác 0 nghĩa là mô phỏng đã lệch từ frame đó.
//
// Ra 3 file trong --out:
//   <match_id>.csv          log schema v3 (DatasetLogger), cùng định dạng log MatchRunner/game -> repo AI đọc được ngay
//   <match_id>_replay.json  từng frame: input đã đưa vào + trạng thái nhân vật, bóng, tỉ số. File này cũng là
//                           một file đầu vào hợp lệ (có MoveX chính xác) để chạy lại.
//   <match_id>_report.txt   tóm tắt: số frame, số hành động, input bị bỏ (slow-mo / hết trận), cảnh báo.
//
// Mỗi giá trị lấy theo thứ tự: tham số dòng lệnh > phần đầu file JSON > mặc định.
// Core có std::rand (thời gian chờ sau điểm, slow-mo, đỡ vỡ) nên PHẢI đúng seed lúc ghi thì mới khớp.

#include "Config/Match/DatasetLogConfig.h"
#include "Config/Match/RunMode.h"
#include "Replay/ReplayDriver.h"
#include "Replay/ReplayFile.h"
#include "Simulation/SimulationRuntime.h"
#include "System/DatasetLogger.h"

#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <string>
#include <vector>

namespace
{
constexpr float FRAME_DELTA_SEC = SystemConfig::FIXED_DT;

// Mặc định = MatchRunner / MainScene.
constexpr float kDefaultPlayerStats[4] = {180.0f, 100.0f, 100.0f, 170.0f};
constexpr float kDefaultBotStats[4]    = {180.0f, 100.0f, 100.0f, 100.0f};

enum class Controller
{
    Human,
    RuleBot,
    MlBot
};

struct Options
{
    std::string in;
    std::string out;
    std::string matchId;
    std::string playerId;
    std::string opponentId;
    bool hasSeed = false;
    unsigned int seed = 0;
    int keepSlowMo = -1;  // -1 = lấy theo file
    bool hasPlayerStats = false;
    bool hasBotStats    = false;
    float playerStats[4]{};
    float botStats[4]{};
    long long tail      = 0;
    long long maxFrames = 0;  // 0 = frame cuối trong file + 1 + tail
    Controller left     = Controller::Human;
    Controller right    = Controller::MlBot;
    float mlQuickSpike  = -1.0f;  // <0: như MatchRunner (0, hoặc biến môi trường SPIKE_ML_QUICK_SPIKE)
    bool writeJson      = true;
};

bool ParseStats(const char* text, float out[4])
{
    return std::sscanf(text, "%f,%f,%f,%f", &out[0], &out[1], &out[2], &out[3]) == 4 && out[0] > 0 && out[1] > 0 &&
           out[2] > 0 && out[3] > 0;
}

bool ParseController(const std::string& text, Controller& out)
{
    if (text == "human")
        out = Controller::Human;
    else if (text == "rulebot")
        out = Controller::RuleBot;
    else if (text == "mlbot")
        out = Controller::MlBot;
    else
        return false;
    return true;
}

void Usage()
{
    std::fprintf(stderr,
                 "Cach dung: ReplayRunner --in tran.json --out <thu muc> [--match-id ID] [--seed S] [--keep-slowmo 0|1]\n"
                 "  [--player-stats a,d,s,j] [--bot-stats a,d,s,j] [--tail N] [--max-frames N]\n"
                 "  [--left-controller human|rulebot|mlbot] [--right-controller human|rulebot|mlbot]\n"
                 "  [--player-id ID] [--opponent-id ID] [--ml-quick-spike P] [--no-json]\n");
}

bool Parse(int argc, char** argv, Options& o)
{
    for (int i = 1; i < argc; ++i)
    {
        const std::string a = argv[i];
        const bool hasValue = i + 1 < argc;
        bool ok             = true;
        if (a == "--in" && hasValue)
            o.in = argv[++i];
        else if (a == "--out" && hasValue)
            o.out = argv[++i];
        else if (a == "--match-id" && hasValue)
            o.matchId = argv[++i];
        else if (a == "--player-id" && hasValue)
            o.playerId = argv[++i];
        else if (a == "--opponent-id" && hasValue)
            o.opponentId = argv[++i];
        else if (a == "--seed" && hasValue)
        {
            o.hasSeed = true;
            o.seed    = static_cast<unsigned int>(std::strtoul(argv[++i], nullptr, 10));
        }
        else if (a == "--keep-slowmo" && hasValue)
            o.keepSlowMo = std::atoi(argv[++i]) != 0 ? 1 : 0;
        else if (a == "--player-stats" && hasValue)
            ok = o.hasPlayerStats = ParseStats(argv[++i], o.playerStats);
        else if (a == "--bot-stats" && hasValue)
            ok = o.hasBotStats = ParseStats(argv[++i], o.botStats);
        else if (a == "--tail" && hasValue)
            o.tail = std::atoll(argv[++i]);
        else if (a == "--max-frames" && hasValue)
            o.maxFrames = std::atoll(argv[++i]);
        else if (a == "--left-controller" && hasValue)
            ok = ParseController(argv[++i], o.left);
        else if (a == "--right-controller" && hasValue)
            ok = ParseController(argv[++i], o.right);
        else if (a == "--ml-quick-spike" && hasValue)
            o.mlQuickSpike = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--no-json")
            o.writeJson = false;
        else
            ok = false;
        if (!ok)
        {
            std::fprintf(stderr, "Tham so sai: %s\n", a.c_str());
            Usage();
            return false;
        }
    }
    if (o.in.empty() || o.out.empty() || o.tail < 0 || o.maxFrames < 0)
    {
        Usage();
        return false;
    }
    return true;
}

// Ghi <match_id>_replay.json theo từng frame, cùng thời điểm với dòng CSV (trước bước Apply của tick).
class ReplayJsonWriter
{
public:
    bool Open(const std::string& path, const std::string& matchId, unsigned int seed, bool keepSlowMo,
              const float playerStats[4], const float botStats[4])
    {
        _f = std::fopen(path.c_str(), "wb");
        if (!_f)
            return false;
        std::fprintf(_f,
                     "{\"version\":1,\"source\":\"ReplayRunner\",\"match_id\":\"%s\",\"seed\":%u,\"keep_slowmo\":%s,\n"
                     "\"stats\":{\"player\":[%.9g,%.9g,%.9g,%.9g],\"bot\":[%.9g,%.9g,%.9g,%.9g]},\n\"frames\":[",
                     matchId.c_str(), seed, keepSlowMo ? "true" : "false", playerStats[0], playerStats[1],
                     playerStats[2], playerStats[3], botStats[0], botStats[1], botStats[2], botStats[3]);
        return true;
    }

    void Frame(uint64_t tick, ComponentStorage& cs, IntentStorage& is)
    {
        if (!_f)
            return;
        const auto* ballPos = cs.GetBallPositionPool().get(GameConfig::BALL);
        const auto* ball    = cs.GetBallGameplayStatePool().get(DEFAULT_MATCH);
        const auto* match   = cs.GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
        const auto* rally   = cs.GetRallyStatePool().get(DEFAULT_MATCH);
        if (!ballPos || !ball || !match || !rally)
            return;
        std::fprintf(_f, "%s\n{\"Frame\":%llu,", _first ? "" : ",", static_cast<unsigned long long>(tick));
        _first = false;
        Side("Player", GameConfig::PLAYER, cs, is);
        std::fputc(',', _f);
        Side("Bot", GameConfig::OPPONENT_1, cs, is);
        std::fprintf(_f,
                     ",\"Ball\":{\"X\":%.9g,\"Y\":%.9g,\"StateFrame\":%d,\"LandingX\":%.9g},"
                     "\"Score\":[%d,%d],\"ServingTeam\":%d,\"LastTouch\":%u,\"TouchCount\":%d}",
                     ballPos->position.x, ballPos->position.y, static_cast<int>(ball->stateFrame), ball->landingX,
                     static_cast<int>(match->leftScore), static_cast<int>(match->rightScore),
                     static_cast<int>(match->servingTeam), static_cast<unsigned>(rally->lastTouch),
                     static_cast<int>(rally->touchCount));
    }

    void Close()
    {
        if (!_f)
            return;
        std::fprintf(_f, "\n]}\n");
        std::fclose(_f);
        _f = nullptr;
    }

    ~ReplayJsonWriter() { Close(); }

private:
    void Side(const char* key, GameConfig::Entity e, ComponentStorage& cs, IntentStorage& is)
    {
        const auto* intent = is.GetCharacterIntentPool().get(e);
        const float moveX  = intent ? intent->moveX : 0.0f;
        const int action   = intent ? static_cast<int>(intent->finalIntent) : 0;
        const auto* pos    = cs.GetCharacterPositionPool().get(e);
        const auto* state  = cs.GetCharacterActionStatePool().get(e);
        const char* move   = moveX < 0.0f ? "Left" : moveX > 0.0f ? "Right" : "None";
        std::fprintf(_f,
                     "\"%s\":{\"Action\":\"%s\",\"Move\":\"%s\",\"MoveX\":%.9g,\"X\":%.9g,\"Y\":%.9g,"
                     "\"ActionState\":%d,\"ActionRemainMs\":%.9g,\"Stamina\":%d}",
                     key, Replay::IntentName(action), move, moveX, pos ? pos->position.x : 0.0f,
                     pos ? pos->position.y : 0.0f, state ? static_cast<int>(state->status) : 0,
                     state ? state->remainTime : 0.0f, static_cast<int>(cs.GetCharacterStaminaPercent(e)));
    }

    std::FILE* _f = nullptr;
    bool _first   = true;
};

const char* ControllerName(Controller c)
{
    return c == Controller::Human ? "human" : c == Controller::RuleBot ? "rulebot" : "mlbot";
}
}  // namespace

int main(int argc, char** argv)
{
    Options o;
    if (!Parse(argc, argv, o))
        return 2;

    Replay::ReplayFile file;
    std::string error;
    if (!Replay::LoadReplayFile(o.in, file, error))
    {
        std::fprintf(stderr, "Doc %s that bai: %s\n", o.in.c_str(), error.c_str());
        return 2;
    }
    const Replay::Header& h = file.header;

    // ---- Gộp cấu hình: dòng lệnh > file > mặc định ----
    std::vector<std::string> warnings;
    const std::string matchId = !o.matchId.empty()   ? o.matchId
                                : !h.matchId.empty() ? h.matchId
                                                     : std::filesystem::path(o.in).stem().string();
    unsigned int seed = 1;
    const char* seedFrom = "mac dinh";
    if (o.hasSeed)
    {
        seed     = o.seed;
        seedFrom = "dong lenh";
    }
    else if (h.hasSeed)
    {
        seed     = h.seed;
        seedFrom = "file";
    }
    else
        warnings.push_back("Khong co seed (file va dong lenh): dung seed 1. Core co std::rand nen tran co the lech "
                           "so voi luc ghi (thoi gian cho sau diem, slow-mo, do vo).");
    const bool keepSlowMo = o.keepSlowMo >= 0 ? o.keepSlowMo != 0 : h.hasKeepSlowMo ? h.keepSlowMo : true;
    float playerStats[4], botStats[4];
    for (int i = 0; i < 4; ++i)
    {
        playerStats[i] = o.hasPlayerStats   ? o.playerStats[i]
                         : h.hasPlayerStats ? h.playerStats[i]
                                            : kDefaultPlayerStats[i];
        botStats[i] = o.hasBotStats ? o.botStats[i] : h.hasBotStats ? h.botStats[i] : kDefaultBotStats[i];
    }
    if (h.hasSpikeAssist && h.spikeAssist)
        warnings.push_back("File ghi luc BAT ho tro dap bong (spike_assist): replay chua lam lai phan ho tro nay, "
                           "cu nhay dap co the lech.");
    const std::string playerId   = !o.playerId.empty() ? o.playerId : !h.playerId.empty() ? h.playerId : "REPLAY";
    const std::string opponentId = !o.opponentId.empty()   ? o.opponentId
                                   : !h.opponentId.empty() ? h.opponentId
                                                           : "BOT";
    const long long frameLimit = o.maxFrames > 0 ? o.maxFrames : file.LastFrame() + 1 + o.tail;

    // ---- Chế độ chạy: đặt TRƯỚC khi tạo hệ thống nào (như MatchRunner) ----
    Replay::ReplayDriver driver(file, o.left != Controller::Human, o.right != Controller::Human);
    RunModeData& mode = RunMode::Get();
    mode.dagger       = false;
    mode.botVsBot     = o.left != Controller::Human;  // chỉ ảnh hưởng cột p_controller (bot đã tắt quyết định)
    mode.mlLeftEntity = o.left == Controller::MlBot ? 0 : -1;
    mode.mlAgentEntity = o.right == Controller::MlBot ? 3 : -1;
    mode.playerId      = playerId.c_str();
    mode.opponentId    = opponentId.c_str();
    mode.seed          = seed;
    if (o.mlQuickSpike >= 0.0f)
        mode.mlQuickSpike = o.mlQuickSpike;
    else if (mode.mlQuickSpike < 0.0f)
        mode.mlQuickSpike = 0.0f;  // như MatchRunner
    mode.replay        = &driver;

    SimulationRuntime runtime;
    if (!runtime.Initialize(nullptr))
    {
        std::fprintf(stderr, "SimulationRuntime::Initialize that bai\n");
        return 4;
    }
    runtime.SetLeftBotEnabled(true);  // sân trái đi qua AIInputSystem -> lấy ý định từ replay

    // Đúng thứ tự PlayMatch của MatchRunner: seed -> Reset -> chỉ số.
    ++mode.seedEpoch;
    std::srand(seed);
    runtime.Reset();
    runtime.SetCharacterStats(GameConfig::PLAYER, playerStats[0], playerStats[1], playerStats[2], playerStats[3]);
    runtime.SetCharacterStats(GameConfig::TEAMMATE_1, 92.0f, 100.0f, 100.0f, 100.0f);
    runtime.SetCharacterStats(GameConfig::TEAMMATE_2, 180.0f, 100.0f, 100.0f, 100.0f);
    runtime.SetCharacterStats(GameConfig::OPPONENT_1, botStats[0], botStats[1], botStats[2], botStats[3]);
    runtime.SetCharacterStats(GameConfig::OPPONENT_2, 97.0f, 100.0f, 100.0f, 100.0f);
    runtime.SetCharacterStats(GameConfig::OPPONENT_3, 175.0f, 100.0f, 100.0f, 100.0f);

    ComponentStorage* storage = runtime.GetStorageForRender();
    IntentStorage* intents    = const_cast<IntentStorage*>(&runtime.GetIntentStorage());
    driver.Attach(storage);

    std::error_code ec;
    std::filesystem::create_directories(o.out, ec);
    const std::filesystem::path outDir(o.out);
    // Không ghi đè chính file đầu vào (vd chạy lại file _replay.json vào cùng thư mục, cùng match_id).
    for (const char* suffix : {".csv", "_replay.json", "_report.txt"})
    {
        if (std::filesystem::equivalent(outDir / (matchId + suffix), o.in, ec))
        {
            std::fprintf(stderr, "File ra %s%s trung file dau vao: doi --out hoac --match-id\n", matchId.c_str(), suffix);
            return 2;
        }
    }

    DatasetLogger logger(storage, intents);
    logger.BeginMatch(o.out, matchId);
    if (!logger.IsOpen())
    {
        std::fprintf(stderr, "Khong mo duoc file log trong %s\n", o.out.c_str());
        return 4;
    }
    logger.SetOpponentHumanControlled(o.right == Controller::Human);
    ReplayJsonWriter json;
    if (o.writeJson &&
        !json.Open((outDir / (matchId + "_replay.json")).string(), matchId, seed, keepSlowMo, playerStats, botStats))
    {
        std::fprintf(stderr, "Khong mo duoc file JSON trong %s\n", o.out.c_str());
        return 4;
    }

    const float dtMs  = FRAME_DELTA_SEC * 1000.0f;
    uint64_t lastTick = 0;
    runtime.SetPreApplyHook([&](uint64_t tick) {
        lastTick = tick;
        logger.LogFrame(tick, dtMs);
        if (o.writeJson)
            json.Frame(tick, *storage, *intents);
    });

    auto* match     = storage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    long long steps = 0;
    bool finished   = false;
    for (; steps < frameLimit; ++steps)
    {
        driver.BeginTick(runtime.GetTick());
        runtime.Update(FRAME_DELTA_SEC);
        if (match->finished)
        {
            finished = true;
            break;
        }
        if (!keepSlowMo && storage->GetSlowMoFramesRemaining() > 0)
            storage->TriggerSlowMotion(0);  // như MatchRunner: mỗi tick là một bước mô phỏng thật
    }
    runtime.SetPreApplyHook(nullptr);
    // Như MatchRunner: điểm quyết định trận chưa có trong log -> thêm một dòng trạng thái cuối, không intent.
    if (finished)
    {
        intents->clear();
        logger.LogFrame(lastTick + 1, dtMs);
        if (o.writeJson)
            json.Frame(lastTick + 1, *storage, *intents);
    }
    logger.EndMatch();
    json.Close();
    mode.replay = nullptr;

    // ---- Báo cáo ----
    const Replay::ReplayDriver::Summary s = driver.Summarize();
    if (s.player.dropped + s.bot.dropped > 0)
        warnings.push_back("Co input trong file khong duoc dua vao mo phong (roi vao tick slow-mo dung hinh, "
                           "hoac sau khi tran da ket thuc / qua --max-frames): xem dropped_frames.");
    if (s.player.mismatches + s.bot.mismatches > 0)
        warnings.push_back("Bot tu quyet khac file o mot so frame (xem mismatch_frames): mo phong da lech tu frame "
                           "dau tien do. Kiem tra seed, chi so, slow-mo, model/profile cua bot luc ghi.");
    if (!finished && file.LastFrame() + 1 + o.tail > frameLimit)
        warnings.push_back("Dung vi --max-frames truoc frame cuoi cua file.");

    const std::string reportPath = (outDir / (matchId + "_report.txt")).string();
    std::FILE* rep               = std::fopen(reportPath.c_str(), "wb");
    for (std::FILE* f : {rep, stdout})
    {
        if (!f)
            continue;
        std::fprintf(f, "input: %s\n", o.in.c_str());
        std::fprintf(f, "match_id: %s\n", matchId.c_str());
        std::fprintf(f, "file_version: %d\n", h.version);
        std::fprintf(f, "seed: %u (%s)\n", seed, seedFrom);
        std::fprintf(f, "keep_slowmo: %d\n", keepSlowMo ? 1 : 0);
        std::fprintf(f, "player_stats: %g,%g,%g,%g\n", playerStats[0], playerStats[1], playerStats[2], playerStats[3]);
        std::fprintf(f, "bot_stats: %g,%g,%g,%g\n", botStats[0], botStats[1], botStats[2], botStats[3]);
        std::fprintf(f, "controllers: left=%s right=%s\n", ControllerName(o.left), ControllerName(o.right));
        std::fprintf(f, "frame_objects_in_file: %d\n", file.frameObjects);
        std::fprintf(f, "last_frame_in_file: %lld\n", file.LastFrame());
        std::fprintf(f, "ticks_run: %llu\n", static_cast<unsigned long long>(runtime.GetTick()));
        std::fprintf(f, "finished: %d\n", finished ? 1 : 0);
        std::fprintf(f, "score: %d - %d\n", static_cast<int>(match->leftScore), static_cast<int>(match->rightScore));
        std::fprintf(f, "ml_quick_spike: %g\n", mode.mlQuickSpike);
        std::fprintf(f, "player_actions: %lld\nplayer_move_frames: %lld\nplayer_dropped: %lld\nplayer_mismatches: %lld\n",
                     s.player.actions, s.player.moveFrames, s.player.dropped, s.player.mismatches);
        std::fprintf(f, "bot_actions: %lld\nbot_move_frames: %lld\nbot_dropped: %lld\nbot_mismatches: %lld\n",
                     s.bot.actions, s.bot.moveFrames, s.bot.dropped, s.bot.mismatches);
        std::fprintf(f, "mismatch_frames:");
        for (long long fr : s.mismatchFrames)
            std::fprintf(f, " %lld", fr);
        std::fprintf(f, "\n");
        std::fprintf(f, "dropped_frames:");
        for (long long fr : s.droppedFrames)
            std::fprintf(f, " %lld", fr);
        std::fprintf(f, "%s\n", s.player.dropped + s.bot.dropped > static_cast<long long>(s.droppedFrames.size())
                                    ? " ..."
                                    : "");
        std::fprintf(f, "outputs: %s.csv%s, %s_report.txt\n", matchId.c_str(),
                     o.writeJson ? (", " + matchId + "_replay.json").c_str() : "", matchId.c_str());
        for (const std::string& w : warnings)
            std::fprintf(f, "WARNING: %s\n", w.c_str());
    }
    if (rep)
        std::fclose(rep);
    return 0;
}
