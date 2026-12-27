// NHIỀU TRẬN TRONG MỘT GAME-LOOP, MỘT THREAD (được MatchRunner.cpp chèn vào khi build BatchRunner).
//
// Mỗi trận giữ bộ component pool riêng (SimulationRuntime): pool nhân vật 6 phần tử, pool bóng / trận 1 phần tử
// (ChunkConfig). Một vòng lặp đi qua mọi trận, mỗi trận tiến `quantum` tick. Không gộp nhiều trận vào MỘT
// ComponentStorage vì core gọi thẳng DEFAULT_MATCH và có mảng cố định 6 phần tử - phải sửa Source/.
//
// Trạng thái toàn cục phải đổi theo trận: std::rand (BatchPrefix.h), 10 khe random của AI, seed và expertNow.
// Kiểm chứng: Headless/tools/check_batch_runner.py - log phải trùng từng byte với chạy lần lượt.
struct SlotSeed
{
    unsigned int mul, add;
};
// Bảng (mul, add) của từng khe trong AIInputSystem.cpp; sai một số là check_batch_runner.py báo lệch.
constexpr SlotSeed kSlotSeeds[10] = {{1u, 0u},           {2654435761u, 1u}, {1597334677u, 5u},  {3266489917u, 3u},
                                     {1103515245u, 11u}, {2869860233u, 7u}, {2246822519u, 17u}, {3735928559u, 19u},
                                     {2246822519u, 29u}, {2654435789u, 23u}};

// Dòng tiêu đề do chính DatasetLogger ghi ra: đổi schema ở Source/ thì ở đây tự theo.
inline const std::string& LogHeader(const std::string& dir, SimulationRuntime& rt)
{
    static const std::string header = [&] {
        const std::string id = "_header_" + std::to_string(std::random_device{}());
        const auto path      = std::filesystem::path(dir) / (id + ".csv");
        {
            DatasetLogger probe(rt.GetStorageForRender(), const_cast<IntentStorage*>(&rt.GetIntentStorage()));
            probe.BeginMatch(dir, id);
        }
        std::string line;
        {
            std::ifstream in(path);
            std::getline(in, line);
        }
        std::error_code ec;
        std::filesystem::remove(path, ec);
        return line + "\n";
    }();
    return header;
}

struct BatchMatch
{
    SimulationRuntime rt;
    std::unique_ptr<FastLogger> logger;
    std::string id;
    int index            = -1;  // -1: hết trận để chạy
    unsigned int seed    = 0;
    unsigned int rand    = 0;
    bool expertNow       = false;
    uint64_t lastTick    = 0;
    MatchResult result;
    std::mt19937 rng[10];
};

inline void Enter(BatchMatch& b)
{
    RunModeData& mode = RunMode::Get();
    mode.seed         = b.seed;
    mode.expertNow    = b.expertNow;
    g_spikeRandState  = b.rand;
    for (int i = 0; i < 10; ++i)
        EpochRng(i, kSlotSeeds[i].mul, kSlotSeeds[i].add) = b.rng[i];
}

inline void Leave(BatchMatch& b)
{
    b.expertNow = RunMode::Get().expertNow;
    b.rand      = g_spikeRandState;
    for (int i = 0; i < 10; ++i)
        b.rng[i] = EpochRng(i, kSlotSeeds[i].mul, kSlotSeeds[i].add);
}

inline void BeginBatchMatch(BatchMatch& b, const Options& o, int index)
{
    RunModeData& mode = RunMode::Get();
    b.index           = index;
    b.seed            = o.seed + static_cast<unsigned int>(index);
    b.result          = MatchResult{};
    b.lastTick        = 0;
    char id[128];
    std::snprintf(id, sizeof(id), "%s_s%u_%s", o.tag.c_str(), b.seed, mode.playerId);
    b.id      = id;
    mode.seed = b.seed;
    ++mode.seedEpoch;
    for (int i = 0; i < 10; ++i)  // gieo lại cả 10 khe theo seed trận, như gieo ở lần rút đầu tiên
        EpochRng(i, kSlotSeeds[i].mul, kSlotSeeds[i].add);
    std::srand(b.seed);
    b.rt.Reset();
    ApplyStats(b.rt, o, b.seed);
    if (!o.noLog)
    {
        b.logger = std::make_unique<FastLogger>(b.rt.GetStorageForRender(),
                                                const_cast<IntentStorage*>(&b.rt.GetIntentStorage()));
        if (!b.logger->BeginMatch((std::filesystem::path(o.out) / (b.id + ".csv")).string(), b.id, LogHeader(o.out, b.rt)))
        {
            std::fprintf(stderr, "Khong ghi duoc log vao %s\n", o.out.c_str());
            std::exit(5);
        }
        b.rt.SetPreApplyHook([&b](uint64_t tick) {
            b.lastTick = tick;
            b.logger->LogFrame(tick, FRAME_DELTA_SEC * 1000.0f);
        });
    }
}

// Chạy tối đa `quantum` tick; true = trận xong.
inline bool StepBatchMatch(BatchMatch& b, const Options& o)
{
    ComponentStorage* storage = b.rt.GetStorageForRender();
    auto* match               = storage->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    for (int q = 0; q < o.quantum; ++q)
    {
        if (b.result.frames >= o.maxFrames)
            return true;
        b.rt.Update(FRAME_DELTA_SEC);
        if (match->finished)
        {
            b.result.finished = true;
            return true;
        }
        if (!o.keepSlowMo && storage->GetSlowMoFramesRemaining() > 0)
            storage->TriggerSlowMotion(0);
        ++b.result.frames;
    }
    return b.result.frames >= o.maxFrames;
}

inline void EndBatchMatch(BatchMatch& b)
{
    b.rt.SetPreApplyHook(nullptr);
    auto* match    = b.rt.GetStorageForRender()->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    b.result.left  = match->leftScore;
    b.result.right = match->rightScore;
    if (b.logger)
    {
        if (b.result.finished)
        {
            const_cast<IntentStorage*>(&b.rt.GetIntentStorage())->clear();
            b.logger->LogFrame(b.lastTick + 1, FRAME_DELTA_SEC * 1000.0f);
        }
        b.logger.reset();
    }
}

inline int RunBatch(const Options& o)
{
    std::vector<std::unique_ptr<BatchMatch>> slots;
    std::vector<MatchResult> results(o.matches);
    std::vector<std::string> ids(o.matches);
    int next      = 0;
    const auto t0 = std::chrono::steady_clock::now();
    for (int i = 0; i < std::min(o.batch, o.matches); ++i)
    {
        slots.push_back(std::make_unique<BatchMatch>());
        if (!slots.back()->rt.Initialize(nullptr))
            return 4;
        slots.back()->rt.SetLeftBotEnabled(true);
    }
    SystemConfig::SetMultiplierReality(o.reality);  // Initialize đặt lại 1.0 mỗi lần tạo runtime
    for (auto& s : slots)
    {
        BeginBatchMatch(*s, o, next++);
        Leave(*s);
    }
    for (size_t live = slots.size(); live > 0;)  // game-loop: mỗi vòng, mọi trận tiến một nhịp
    {
        for (auto& s : slots)
        {
            if (s->index < 0)
                continue;
            Enter(*s);
            if (StepBatchMatch(*s, o))
            {
                EndBatchMatch(*s);
                results[s->index] = s->result;
                ids[s->index]     = s->id;
                if (next < o.matches)
                    BeginBatchMatch(*s, o, next++);  // trận xong thì nạp trận mới vào đúng chỗ đó
                else
                {
                    s->index = -1;
                    --live;
                }
            }
            Leave(*s);
        }
    }
    const double sec = std::chrono::duration<double>(std::chrono::steady_clock::now() - t0).count();
    int left = 0, right = 0;
    long long frames = 0;
    for (int i = 0; i < o.matches; ++i)
    {
        const MatchResult& r = results[i];
        left += r.left;
        right += r.right;
        frames += r.frames;
        std::printf("  %s: %s %d - %d bot ML, %lld frame%s\n", ids[i].c_str(), LeftName(o), r.left, r.right, r.frames,
                    r.finished ? "" : " (dung vi max-frames)");
    }
    std::printf("TONG: %s %d - %d bot ML\n", LeftName(o), left, right);
    std::printf("TOC DO: %lld tick trong %.2f s = %.0f tick/s, %zu tran cung luc, 1 thread\n", frames, sec, frames / sec,
                slots.size());
    return 0;
}
