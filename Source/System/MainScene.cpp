#include "MainScene.h"
#include "../Config/Match/RunMode.h"
#include "../Config/Match/MatchRuleConfig.h"
#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <cstdarg>

using namespace ax;

namespace
{
// Sau khi có đội đạt SCORE_TO_WIN, giữ màn hình 2 giây rồi bắt đầu trận mới.
constexpr int VICTORY_HOLD_FRAMES = SystemConfig::TICK_RATE * 2;
// Tỉ lệ lượt cầm bóng bot model đập ngay quả đầu thay vì Set (RunMode::mlQuickSpike). Đổi lúc chạy:
// SPIKE_ML_QUICK_SPIKE=0..1. Mặc định 0,5: đo 40 trận model v2 vs bot luật (seed 8800000), lượt đánh thẳng quả đầu
// 0 -> 9%, 0,5 -> 31%, 1,0 -> 75% (1,0 lại đơn điệu: 45% là đánh thẳng L, J gần như mất). 0,5 đa dạng nhất:
// entropy chuỗi chạm 2,60 bit (0: 2,29; 1,0: 2,13), J/K/L 29/43/28%, vẫn thắng bot luật 600-0.
constexpr float GAME_ML_QUICK_SPIKE = 0.5f;
// Báo tốc độ: game là ứng dụng cửa sổ (không có stderr), nên ghi vào file SPIKE_SPEED_LOG nếu có.
void SpeedLog(const char* fmt, ...)
{
#pragma warning(suppress : 4996)
    static FILE* out = [] { const char* p = std::getenv("SPIKE_SPEED_LOG"); return p && *p ? std::fopen(p, "w") : stderr; }();
    if (!out) return;
    va_list args;
    va_start(args, fmt);
    std::vfprintf(out, fmt, args);
    va_end(args);
    std::fflush(out);
}
}  // namespace

void MainScene::SeedMatchCharacterStats()
{
    // Chỉ số nhân vật cho bản chạy độc lập (giữ đúng như MainScene của core).
    _runtime->SetCharacterStats(GameConfig::PLAYER,     180.0f, 100.0f, 100.0f, 170.0f);
    _runtime->SetCharacterStats(GameConfig::TEAMMATE_1,  92.0f, 100.0f, 100.0f, 100.0f);
    _runtime->SetCharacterStats(GameConfig::TEAMMATE_2, 180.0f, 100.0f, 100.0f, 100.0f);
    _runtime->SetCharacterStats(GameConfig::OPPONENT_1, 180.0f, 100.0f, 100.0f, 100.0f);
    _runtime->SetCharacterStats(GameConfig::OPPONENT_2,  97.0f, 100.0f, 100.0f, 100.0f);
    _runtime->SetCharacterStats(GameConfig::OPPONENT_3, 175.0f, 100.0f, 100.0f, 100.0f);
}

bool MainScene::init()
{
    if (!Scene::init())
        return false;

    // ---- AI (giữ từ bản Axmol cũ): model + độ khó đọc từ file lúc chạy ----
    // Content/ai/spike_model.bin nếu có, không thì dùng header model biên dịch sẵn.
    auto* fu = FileUtils::getInstance();
    if (fu->isFileExist("ai/spike_model.bin"))
        RunMode::Get().modelFile = fu->fullPathForFilename("ai/spike_model.bin");
    // Content/ai/bot_profile.txt, trừ khi biến môi trường đã chọn. File hỏng thì dùng mức dễ.
    auto& mode = RunMode::Get();
    if (!mode.botProfile && !mode.expertOriginal && fu->isFileExist("ai/bot_profile.txt") &&
        !RunMode::UseProfileFile(mode, fu->fullPathForFilename("ai/bot_profile.txt")))
        mode.botProfile = BotProfiles::Find("rookie_balanced");

    if (mode.mlQuickSpike < 0.0f)
        mode.mlQuickSpike = GAME_ML_QUICK_SPIKE;

    // ---- Core mô phỏng ----
    _runtime = std::make_unique<SimulationRuntime>();
    if (!_runtime->Initialize(nullptr))
    {
        AXLOG("[MainScene] SimulationRuntime::Initialize that bai");
        return false;
    }
    SeedMatchCharacterStats();
    // SPIKE_BOT_VS_BOT=1: sân trái do bot luật điều khiển (xem bot luật đấu bot model), bỏ bàn phím.
    if (mode.botVsBot)
        _runtime->SetLeftBotEnabled(true);

    // SPIKE_TICK_RATE=N (vd 1000): tua nhanh N tick mô phỏng / giây thật, frame vẽ vẫn 60 Hz.
#pragma warning(suppress : 4996)
    if (const char* rate = std::getenv("SPIKE_TICK_RATE"); rate && *rate)
        _tickRate = std::clamp(std::atoi(rate), 1, 100000);
    SpeedLog("[MainScene] tick rate %d tick/s (vat ly %d Hz)\n", _tickRate, SystemConfig::TICK_RATE);

    // ---- Axmol: input + render ----
    _input      = InputListener::Create(this);
    _rectSystem = new RectSystem(this, _runtime->GetStorageForRender());

    scheduleUpdate();
    return true;
}

SimInputFrame MainScene::ReadKeyboard() const
{
    // Cùng bảng phím như PlayerInputSystem::update(InputFrame) của core.
    SimInputFrame f;
    const auto& in = _input->GetFrameInput();
    auto held = [&](EventKeyboard::KeyCode k) {
        return std::find(in.holdingKeys.begin(), in.holdingKeys.end(), k) != in.holdingKeys.end();
    };
    auto pressed = [&](EventKeyboard::KeyCode k) {
        return std::find(in.pressedKeys.begin(), in.pressedKeys.end(), k) != in.pressedKeys.end();
    };
    auto bit = [](SimButton b) { return static_cast<uint32_t>(b); };

    if (held(EventKeyboard::KeyCode::KEY_A))          f.holdingButtons |= bit(SimButton::MoveLeft);
    if (held(EventKeyboard::KeyCode::KEY_D))          f.holdingButtons |= bit(SimButton::MoveRight);
    if (held(EventKeyboard::KeyCode::KEY_LEFT_SHIFT)) f.holdingButtons |= bit(SimButton::Bump);

    if (pressed(EventKeyboard::KeyCode::KEY_SPACE)) f.pressedButtons |= bit(SimButton::JumpSpike);
    if (pressed(EventKeyboard::KeyCode::KEY_S))     f.pressedButtons |= bit(SimButton::Set);
    if (pressed(EventKeyboard::KeyCode::KEY_T))     f.pressedButtons |= bit(SimButton::Serve);
    if (pressed(EventKeyboard::KeyCode::KEY_J))     f.pressedButtons |= bit(SimButton::SpikeLight);
    if (pressed(EventKeyboard::KeyCode::KEY_K))     f.pressedButtons |= bit(SimButton::SpikeMedium);
    if (pressed(EventKeyboard::KeyCode::KEY_L))     f.pressedButtons |= bit(SimButton::SpikeStrong);

    const bool left  = (f.holdingButtons & bit(SimButton::MoveLeft)) != 0;
    const bool right = (f.holdingButtons & bit(SimButton::MoveRight)) != 0;
    f.moveAxisX      = (left == right) ? 0.0f : (left ? -1.0f : 1.0f);
    return f;
}

void MainScene::update(float delta)
{
    // 1. Input: SetInput tự suy ra pressed/released từ cạnh lên/xuống của mask, nên gộp
    //    nút "nhấn" (Space, S, T, J, K, L) vào mask của frame này.
    const SimInputFrame f = ReadKeyboard();
    _runtime->SetInput(GameConfig::PLAYER, f.holdingButtons | f.pressedButtons, f.moveAxisX);

    // 2. Số tick mô phỏng của frame này. Mặc định 1 tick / frame (AppDelegate đặt animationInterval =
    //    FIXED_DT) như cũ. Tua nhanh: dồn _tickRate * delta tick, chặn trên để máy chậm không bị cuốn.
    int ticks = 1;
    if (_tickRate > SystemConfig::TICK_RATE)
    {
        _tickBudget += static_cast<double>(_tickRate) * delta;
        ticks        = static_cast<int>(_tickBudget);
        _tickBudget -= ticks;
        const int cap = std::max(1, _tickRate / 10);
        if (ticks > cap)
        {
            ticks       = cap;
            _tickBudget = 0.0;
        }
    }

    for (int i = 0; i < ticks; ++i)
    {
        _runtime->Update(SystemConfig::FIXED_DT);
        ++_ticks;

        // Hết trận: core đóng băng thế giới; giữ màn hình một lúc rồi sang trận mới.
        const auto* match = _runtime->GetStorageForRender()->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
        if (match && match->finished)
        {
            if (++_victoryHoldFrames >= VICTORY_HOLD_FRAMES)
            {
                ++_matchesDone;
                SpeedLog("[MainScene] Tran %d: %d - %d, %lld tick, %.1f s that\n", _matchesDone,
                             match->leftScore, match->rightScore, _ticks - _matchStartTick,
                             _realSeconds - _matchStartReal);
                _runtime->Reset();
                SeedMatchCharacterStats();
                _victoryHoldFrames = 0;
                _matchStartTick    = _ticks;
                _matchStartReal    = _realSeconds;
            }
        }
    }
    ++_frames;
    _realSeconds += delta;
    ReportSpeed(false);

    // 3. Render ở CUỐI frame, từ trạng thái vừa mô phỏng xong.
    _rectSystem->update(SystemConfig::FIXED_DT * 1000.0f * ticks);
}

void MainScene::ReportSpeed(bool force)
{
    if (!force && _realSeconds - _lastReport < 5.0)
        return;
    _lastReport = _realSeconds;
    if (_realSeconds <= 0.0)
        return;
    SpeedLog("[TOC DO] %.1f s that: %lld tick = %.0f tick/s (x%.1f thoi gian thuc), %.0f frame ve/s, %d tran xong\n",
                 _realSeconds, _ticks, _ticks / _realSeconds,
                 _ticks / _realSeconds / SystemConfig::TICK_RATE, _frames / _realSeconds, _matchesDone);
}

void MainScene::onExit()
{
    ReportSpeed(true);
    if (_runtime)
        _runtime->Shutdown();
    Scene::onExit();
}
