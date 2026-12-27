// MatchRunner (core mới): bot luật (sân trái) vs bot ML (sân phải), KHÔNG cửa sổ, KHÔNG Axmol.
// Chạy đúng SimulationRuntime mà game (MainScene) và DLL Unity dùng, và ghi log dataset schema v3
// (DatasetLogger) cho vòng tự học bên repo AI (python -m spike_ai.selfplay).
//
// Cách dùng (giữ y tham số bản Axmol cũ, selfplay.py gọi được như trước):
//   MatchRunner.exe --out <thư mục log> [--matches 10] [--max-frames 54000] [--seed 1] [--tag auto]
//                   [--left-stats 180,100,100,170] [--right-stats 180,100,100,100] [--random-stats] [--keep-slowmo]
//
// Mỗi trận có seed RIÊNG = seed + chỉ số trận: std::rand của core, mọi bộ random của AI và profile đều gieo
// lại theo seed đó, nên chạy lại riêng một trận (vd --seed 5 --matches 1) ra đúng log như trong lô.

#include "Config/Match/MatchRuleConfig.h"
#include "Config/Match/RunMode.h"
#include "Config/Match/DatasetLogConfig.h"
#include "Simulation/SimulationRuntime.h"
#include "System/DatasetLogger.h"

#include <chrono>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <filesystem>
#include <random>
#include <string>

namespace
{
constexpr float FRAME_DELTA_SEC = SystemConfig::FIXED_DT;

struct Options
{
    std::string out;
    int matches            = 10;
    long long maxFrames    = 54000;  // ~15 phút; chặn pha bóng vô tận giữa hai bot
    unsigned int seed      = 1;
    std::string tag        = "auto";
    std::string leftProfileFile;  // --left-profile-file: người chơi giả lập sân trái (profile kỹ năng)
    int leftExpert = 0;           // --left-expert 1: người chơi giả lập dùng chuyên gia làm đầu óc
    std::string leftModel;  // --left-model: sân trái do model (.bin) này điều khiển thay bot luật
    float expertProb       = 0.0f;  // xac suat giao luot cam bong cua bot ML cho chuyen gia
    float jumpAfterSet     = -1.0f; // <0: giu mac dinh cua game (0,314)
    int modelMayJump       = -1;    // <0: giu mac dinh cua game (khong)
    float expertGround     = -1.0f; // <0: giu mac dinh (0,25)
    int expertVaried       = -1;    // <0: giu mac dinh (co)
    int expertRelaxed      = -1;    // --expert-style relaxed|best; <0: giu mac dinh (best)
    int safeSpikeMask      = -1;    // <0: giu mac dinh (co)
    int safeRuleAttack     = -1;    // <0: giu mac dinh (co)
    float expertQuick      = -1.0f; // <0: giu mac dinh (0)
    float expertPlace      = 0.0f;  // chiêu mới (RunMode::expertPlace...)
    float expertOneTouch   = 0.0f;
    float expertBumpOver   = 0.0f;
    float mlQuickSpike     = 0.0f;  // bot model đập ngay quả đầu (RunMode::mlQuickSpike)
    int mlQuickAir         = -1;    // -1 = giữ mặc định RunMode
    int mlQuickGround      = -1;
    int expertPlaceWait    = -1;
    bool hasQuickMin       = false;
    int expertAirStrong    = -1;    // <0: giu mac dinh (tat)
    float expertSetMinDist = -1.0f; // <0: giu mac dinh (0)
    float jumpFarDist      = -1.0f; // <0: giu mac dinh (tat)
    float jumpFarProb      = -1.0f;
    float jumpNearProb     = -1.0f;
    int modelDecidesJump   = -1;
    float modelJumpThresh  = -1.0f;
    float expertFarDist    = -1.0f;
    float quickMinMargin   = 0.0f;
    // [Core mới] chỉ số nhân vật mỗi bên: atk,def,spd,jump (mặc định = MainScene của game)
    float leftStats[4]     = {180.0f, 100.0f, 100.0f, 170.0f};
    float rightStats[4]    = {180.0f, 100.0f, 100.0f, 100.0f};
    bool randomStats       = false;  // rút ngẫu nhiên chỉ số mỗi trận (theo seed trận)
    bool keepSlowMo        = false;  // mặc định TẮT slow-mo: không phí tick, không có frame đứng hình
#ifdef SPIKE_BATCH_RUNNER
    int batch     = 16;     // --batch: số trận chạy xen kẽ trong một game-loop
    int quantum   = 64;     // --quantum: số tick mỗi trận tiến trong một vòng lặp
    bool noLog    = false;  // --no-log: chỉ cần tỉ số (đo đấu)
    float reality = 1.0f;   // --reality: multiplierReality; game thật = 2.0 (meta_config.json)
#endif
};

// Tên bên trái trong dòng kết quả (selfplay.py chỉ in lại dòng TONG, không phân tích chữ).
static const char* LeftName(const Options& o) { return o.leftModel.empty() ? "bot luat" : "model trai"; }

bool ParseStats(const char* text, float out[4])
{
    return std::sscanf(text, "%f,%f,%f,%f", &out[0], &out[1], &out[2], &out[3]) == 4;
}

bool Parse(int argc, char** argv, Options& o)
{
    for (int i = 1; i < argc; ++i)
    {
        const std::string a = argv[i];
        const bool hasValue = i + 1 < argc;
        if (a == "--out" && hasValue)
            o.out = argv[++i];
        else if (a == "--matches" && hasValue)
            o.matches = std::atoi(argv[++i]);
        else if (a == "--max-frames" && hasValue)
            o.maxFrames = std::atoll(argv[++i]);
        else if (a == "--seed" && hasValue)
            o.seed = static_cast<unsigned int>(std::strtoul(argv[++i], nullptr, 10));
        else if (a == "--tag" && hasValue)
            o.tag = argv[++i];
        else if (a == "--expert-prob" && hasValue)
            o.expertProb = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--jump-after-set" && hasValue)
            o.jumpAfterSet = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--model-may-jump" && hasValue)
            o.modelMayJump = std::atoi(argv[++i]);
        else if (a == "--expert-ground-after-set" && hasValue)
            o.expertGround = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-varied" && hasValue)
            o.expertVaried = std::atoi(argv[++i]);
        else if (a == "--expert-style" && hasValue)
        {
            const std::string style = argv[++i];
            if (style != "relaxed" && style != "best")
            {
                std::fprintf(stderr, "--expert-style phai la relaxed hoac best, khong phai %s\n", style.c_str());
                return false;
            }
            o.expertRelaxed = style == "relaxed" ? 1 : 0;
        }
        else if (a == "--safe-spike-mask" && hasValue)
            o.safeSpikeMask = std::atoi(argv[++i]);
        else if (a == "--safe-rule-attack" && hasValue)
            o.safeRuleAttack = std::atoi(argv[++i]);
        else if (a == "--expert-quick-spike" && hasValue)
            o.expertQuick = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-place" && hasValue)
            o.expertPlace = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-one-touch" && hasValue)
            o.expertOneTouch = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-bump-over" && hasValue)
            o.expertBumpOver = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--ml-quick-spike" && hasValue)
            o.mlQuickSpike = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--ml-quick-air" && hasValue)
            o.mlQuickAir = std::atoi(argv[++i]);
        else if (a == "--ml-quick-ground" && hasValue)
            o.mlQuickGround = std::atoi(argv[++i]);
        else if (a == "--expert-place-wait" && hasValue)
            o.expertPlaceWait = std::atoi(argv[++i]);
        else if (a == "--jump-far-dist" && hasValue)
            o.jumpFarDist = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--model-decides-jump" && hasValue)
            o.modelDecidesJump = std::atoi(argv[++i]);
        else if (a == "--model-jump-threshold" && hasValue)
            o.modelJumpThresh = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-far-dist" && hasValue)
            o.expertFarDist = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--jump-near-prob" && hasValue)
            o.jumpNearProb = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--jump-far-prob" && hasValue)
            o.jumpFarProb = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-set-min-dist" && hasValue)
            o.expertSetMinDist = static_cast<float>(std::atof(argv[++i]));
        else if (a == "--expert-air-strong" && hasValue)
            o.expertAirStrong = std::atoi(argv[++i]);
        else if (a == "--left-stats" && hasValue)
        {
            if (!ParseStats(argv[++i], o.leftStats))
                return false;
        }
        else if (a == "--right-stats" && hasValue)
        {
            if (!ParseStats(argv[++i], o.rightStats))
                return false;
        }
        else if (a == "--random-stats")
            o.randomStats = true;
        else if (a == "--left-profile-file" && hasValue)
            o.leftProfileFile = argv[++i];
        else if (a == "--left-expert" && hasValue)
            o.leftExpert = std::atoi(argv[++i]);
        else if (a == "--left-model" && hasValue)
            o.leftModel = argv[++i];
        else if (a == "--keep-slowmo")
            o.keepSlowMo = true;
#ifdef SPIKE_BATCH_RUNNER
        else if (a == "--batch" && hasValue)
            o.batch = std::max(1, std::atoi(argv[++i]));
        else if (a == "--quantum" && hasValue)
            o.quantum = std::max(1, std::atoi(argv[++i]));
        else if (a == "--no-log")
            o.noLog = true;
        else if (a == "--reality" && hasValue)
            o.reality = static_cast<float>(std::atof(argv[++i]));
#endif
        else if (a == "--expert-quick-min-margin" && hasValue)
        {
            o.hasQuickMin    = true;
            o.quickMinMargin = static_cast<float>(std::atof(argv[++i]));
        }
        else
        {
            std::fprintf(stderr, "Tham so khong hop le: %s\n", a.c_str());
            return false;
        }
    }
    if (o.out.empty() || o.matches <= 0 || o.maxFrames <= 0)
    {
        std::fprintf(stderr,
                     "Cach dung: MatchRunner --out <thu muc> [--matches N] [--max-frames F] [--seed S] [--tag T] [--expert-prob P]\n"
                     "  [--jump-after-set P] [--model-may-jump 0|1]\n"
                     "  [--left-stats atk,def,spd,jump] [--right-stats atk,def,spd,jump] [--random-stats] [--keep-slowmo]\n"
                     "  [--left-model file.bin]  (san trai = model nay thay bot luat)\n"
                     "  [--left-profile-file f.txt] [--left-expert 0|1]  (nguoi choi gia lap san trai)\n"
                     "  [--expert-style relaxed|best]  (relaxed = chuyen gia nhe cho bot Medium)\n"
                     "  [--expert-place P] [--expert-one-touch P] [--expert-bump-over P] [--expert-place-wait N] [--ml-quick-spike P] [--ml-quick-air 0|1] [--ml-quick-ground 0|1]\n");
        return false;
    }
    return true;
}

struct MatchResult
{
    int left         = 0;
    int right        = 0;
    long long frames = 0;
    bool finished    = false;  // có bên đạt SCORE_TO_WIN (không phải dừng vì max-frames)
};

void ApplyStats(SimulationRuntime& rt, const Options& o, unsigned int matchSeed)
{
    float l[4], r[4];
    std::memcpy(l, o.leftStats, sizeof(l));
    std::memcpy(r, o.rightStats, sizeof(r));
    if (o.randomStats)
    {
        // Phủ dải chỉ số để model v3 học được ảnh hưởng của chỉ số (Attack/Defense/Speed 80-180, Jump 100-200).
        std::mt19937 rng(matchSeed * 2246822519u + 13u);
        std::uniform_real_distribution<float> base(80.0f, 180.0f), jump(100.0f, 200.0f);
        for (float* s : {l, r})
        {
            s[0] = base(rng);
            s[1] = base(rng);
            s[2] = base(rng);
            s[3] = jump(rng);
        }
    }
    // Chỉ 2 nhân vật thi đấu; 4 nhân vật còn lại giữ như MainScene để không đổi gì khác.
    rt.SetCharacterStats(GameConfig::PLAYER, l[0], l[1], l[2], l[3]);
    rt.SetCharacterStats(GameConfig::TEAMMATE_1, 92.0f, 100.0f, 100.0f, 100.0f);
    rt.SetCharacterStats(GameConfig::TEAMMATE_2, 180.0f, 100.0f, 100.0f, 100.0f);
    rt.SetCharacterStats(GameConfig::OPPONENT_1, r[0], r[1], r[2], r[3]);
    rt.SetCharacterStats(GameConfig::OPPONENT_2, 97.0f, 100.0f, 100.0f, 100.0f);
    rt.SetCharacterStats(GameConfig::OPPONENT_3, 175.0f, 100.0f, 100.0f, 100.0f);
}

MatchResult PlayMatch(SimulationRuntime& rt, const Options& o, const std::string& matchId, unsigned int matchSeed)
{
    // Seed theo trận: gieo TRƯỚC Reset (Reset gieo lại random của AI theo RunMode::seed).
    RunModeData& mode = RunMode::Get();
    mode.seed         = matchSeed;
    ++mode.seedEpoch;
    std::srand(matchSeed);

    rt.Reset();
    ApplyStats(rt, o, matchSeed);
    ComponentStorage* storage = rt.GetStorageForRender();

    IntentStorage* intents = const_cast<IntentStorage*>(&rt.GetIntentStorage());
    DatasetLogger logger(storage, intents);
    const float dtMs   = FRAME_DELTA_SEC * 1000.0f;
    uint64_t lastTick  = 0;
    if (DatasetLogConfig::ENABLE)
    {
        logger.BeginMatch(o.out, matchId);
        logger.SetOpponentHumanControlled(false);
        rt.SetPreApplyHook([&logger, &lastTick, dtMs](uint64_t tick) {
            lastTick = tick;
            logger.LogFrame(tick, dtMs);
        });
    }

    MatchResult r;
    auto* match = storage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    for (; r.frames < o.maxFrames; ++r.frames)
    {
        rt.Update(FRAME_DELTA_SEC);
        if (match->finished)
        {
            r.finished = true;
            break;
        }
        if (!o.keepSlowMo && storage->GetSlowMoFramesRemaining() > 0)
            storage->TriggerSlowMotion(0);  // tắt slow-mo: mỗi tick đều là một bước mô phỏng thật
    }
    rt.SetPreApplyHook(nullptr);
    // Log ghi TRƯỚC bước tính điểm của frame, nên điểm quyết định trận (frame cuối) chưa có trong log.
    // Ghi thêm một dòng trạng thái cuối, không intent nào (không sinh nhãn hành động giả).
    if (r.finished && DatasetLogConfig::ENABLE)
    {
        intents->clear();
        logger.LogFrame(lastTick + 1, dtMs);
    }
    r.left  = match->leftScore;
    r.right = match->rightScore;
    logger.EndMatch();
    return r;
}
#ifdef SPIKE_BATCH_RUNNER
#include "BatchLoop.inl"
#endif
}  // namespace

int main(int argc, char** argv)
{
#ifdef SPIKE_AI_BASELINE_V10
    if (!AIInputSystem::RunModelGoldenTest())
    {
        std::fprintf(stderr, "V10 GOLDEN TEST FAIL\n");
        return 3;
    }
    std::fprintf(stderr, "V10 GOLDEN TEST PASS\n");
#endif
    Options o;
    if (!Parse(argc, argv, o))
        return 2;

    std::error_code ec;
    std::filesystem::create_directories(o.out, ec);

    // Chế độ: bot luật (trái) vs bot ML (phải), không DAgger. Phải đặt TRƯỚC khi tạo hệ thống nào.
    RunModeData& mode  = RunMode::Get();
    if (mode.expertOriginal &&
        (o.expertProb != 0.0f || o.jumpAfterSet >= 0.0f || o.modelMayJump > 0 ||
         o.jumpFarDist > 0.0f || o.jumpFarProb >= 0.0f || o.jumpNearProb >= 0.0f ||
         o.modelDecidesJump == 0 || (o.modelJumpThresh >= 0.0f && o.modelJumpThresh != 0.3f) ||
         o.safeSpikeMask == 0 || o.safeRuleAttack == 0))
    {
        std::fprintf(stderr, "expert_original khong cho phep thay doi policy v10\n");
        return 2;
    }
    mode.botVsBot      = true;
    mode.dagger        = false;
    mode.mlAgentEntity = 3;
    mode.seed          = o.seed;
    mode.playerId      = "BOTRULE";
    mode.opponentId    = "MLAUTO";
    if (!o.leftModel.empty())
    {
        // Đối thủ mạnh hơn: sân trái do model khác (thường là model tốt nhất vòng trước) điều khiển.
        mode.mlLeftEntity  = 0;
        mode.leftModelFile = o.leftModel;
        mode.playerId      = "MLLEFT";
        std::fprintf(stderr, "San trai: model %s\n", o.leftModel.c_str());
    }
    if (!o.leftProfileFile.empty())
    {
        // [Đánh giá người chơi] Người chơi giả lập: profile kỹ năng cho sân trái (đọc như file profile bot).
        static BotProfiles::BotProfile leftProfile;
        std::string error;
        if (!BotProfiles::LoadProfileFile(o.leftProfileFile, leftProfile, error))
        {
            std::fprintf(stderr, "Left profile file %s: %s\n", o.leftProfileFile.c_str(), error.c_str());
            return 2;
        }
        mode.leftProfile = &leftProfile;
        mode.playerId    = "SIMPLAYER";
    }
    mode.leftExpert    = o.leftExpert != 0;
    mode.expertProb    = o.expertProb;
    if (o.jumpAfterSet >= 0.0f)
        mode.jumpAfterSetProb = o.jumpAfterSet;
    if (o.modelMayJump >= 0)
        mode.modelMayJump = o.modelMayJump != 0;
    if (o.expertGround >= 0.0f)
        mode.expertGroundAfterSet = o.expertGround;
    if (o.expertVaried >= 0)
        mode.expertVaried = o.expertVaried != 0;
    if (o.expertRelaxed >= 0)
        mode.expertRelaxed = o.expertRelaxed != 0;
    if (o.safeSpikeMask >= 0)
        mode.safeSpikeMask = o.safeSpikeMask != 0;
    if (o.safeRuleAttack >= 0)
        mode.safeRuleAttack = o.safeRuleAttack != 0;
    mode.expertPlace    = o.expertPlace;
    mode.expertOneTouch = o.expertOneTouch;
    mode.expertBumpOver = o.expertBumpOver;
    if (mode.mlQuickSpike < 0.0f || o.mlQuickSpike > 0.0f)  // biến môi trường SPIKE_ML_QUICK_SPIKE vẫn dùng được
        mode.mlQuickSpike = o.mlQuickSpike;
    if (o.mlQuickAir >= 0)
        mode.mlQuickAir = o.mlQuickAir != 0;
    if (o.mlQuickGround >= 0)
        mode.mlQuickGround = o.mlQuickGround != 0;
    if (o.expertPlaceWait >= 0)
        mode.expertPlaceMaxWait = o.expertPlaceWait;
    if (o.expertQuick >= 0.0f)
        mode.expertQuickSpike = o.expertQuick;
    if (o.hasQuickMin)
        mode.expertQuickMinMargin = o.quickMinMargin;
    if (o.expertAirStrong >= 0)
        mode.expertAirStrong = o.expertAirStrong != 0;
    if (o.expertSetMinDist >= 0.0f)
        mode.expertSetMinDist = o.expertSetMinDist;
    if (o.jumpFarDist >= 0.0f)
        mode.jumpFarDist = o.jumpFarDist;
    if (o.jumpFarProb >= 0.0f)
        mode.jumpFarProb = o.jumpFarProb;
    if (o.jumpNearProb >= 0.0f)
        mode.jumpNearProb = o.jumpNearProb;
    if (o.modelDecidesJump >= 0)
        mode.modelDecidesJump = o.modelDecidesJump != 0;
    if (o.modelJumpThresh >= 0.0f)
        mode.modelJumpThreshold = o.modelJumpThresh;
    if (o.expertFarDist >= 0.0f)
        mode.expertFarDist = o.expertFarDist;
#ifdef SPIKE_BATCH_RUNNER
    return RunBatch(o);
#endif
    SimulationRuntime runtime;
    if (!runtime.Initialize(nullptr))
    {
        std::fprintf(stderr, "SimulationRuntime::Initialize that bai\n");
        return 4;
    }
    runtime.SetLeftBotEnabled(true);  // sân trái: bot luật (mlAgentEntity = 3 -> chỉ sân phải dùng model)

    std::printf("MatchRunner: %d tran, toi da %lld frame/tran, seed %u, chuyen gia %.2f, ghi vao %s\n", o.matches,
                o.maxFrames, o.seed, o.expertProb, o.out.c_str());
    int wonLeft = 0, wonRight = 0;
    long long totalFrames = 0;
    double totalSec       = 0.0;
    for (int m = 0; m < o.matches; ++m)
    {
        char id[128];
        const unsigned int matchSeed = o.seed + static_cast<unsigned int>(m);
        // Tên trận chỉ phụ thuộc seed trận: chạy lẻ một trận ra đúng file như trong lô.
        std::snprintf(id, sizeof(id), "%s_s%u_%s", o.tag.c_str(), matchSeed, mode.playerId);
        const auto t0 = std::chrono::steady_clock::now();
        const MatchResult r = PlayMatch(runtime, o, id, matchSeed);
        const double sec = std::chrono::duration<double>(std::chrono::steady_clock::now() - t0).count();
        wonLeft += r.left;
        wonRight += r.right;
        totalFrames += r.frames;
        totalSec += sec;
        std::printf("  %s: %s %d - %d bot ML, %lld frame%s, %.1f s, %.0f tick/s\n", id, LeftName(o), r.left, r.right, r.frames,
                    r.finished ? "" : " (dung vi max-frames)", sec, sec > 0.0 ? r.frames / sec : 0.0);
        std::fflush(stdout);
    }
    std::printf("TONG: %s %d - %d bot ML\n", LeftName(o), wonLeft, wonRight);
    // Dòng riêng: selfplay.py chỉ đọc dòng bắt đầu bằng TONG.
    std::printf("TOC DO: %lld tick trong %.1f s = %.0f tick/s (gap %.0f lan thoi gian thuc 60 tick/s)\n", totalFrames,
                totalSec, totalSec > 0.0 ? totalFrames / totalSec : 0.0,
                totalSec > 0.0 ? totalFrames / totalSec / 60.0 : 0.0);
    return 0;
}
