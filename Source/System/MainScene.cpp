#include "MainScene.h"
#include "../Config/Match/RunMode.h"
#include "../Config/Match/MatchRuleConfig.h"
#include <algorithm>

using namespace ax;

namespace
{
// Sau khi có đội đạt SCORE_TO_WIN, giữ màn hình 2 giây rồi bắt đầu trận mới.
constexpr int VICTORY_HOLD_FRAMES = SystemConfig::TICK_RATE * 2;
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

    // ---- Core mô phỏng ----
    _runtime = std::make_unique<SimulationRuntime>();
    if (!_runtime->Initialize(nullptr))
    {
        AXLOG("[MainScene] SimulationRuntime::Initialize that bai");
        return false;
    }
    SeedMatchCharacterStats();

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

void MainScene::update(float /*delta*/)
{
    // 1. Input: SetInput tự suy ra pressed/released từ cạnh lên/xuống của mask, nên gộp
    //    nút "nhấn" (Space, S, T, J, K, L) vào mask của frame này.
    const SimInputFrame f = ReadKeyboard();
    _runtime->SetInput(GameConfig::PLAYER, f.holdingButtons | f.pressedButtons, f.moveAxisX);

    // 2. Mô phỏng 1 tick cố định (AppDelegate đặt animationInterval = FIXED_DT).
    _runtime->Update(SystemConfig::FIXED_DT);

    // Hết trận: core đóng băng thế giới; giữ màn hình một lúc rồi sang trận mới.
    const auto* match = _runtime->GetStorageForRender()->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
    if (match && match->finished)
    {
        if (++_victoryHoldFrames >= VICTORY_HOLD_FRAMES)
        {
            AXLOG("[MainScene] Ket thuc tran %d - %d, sang tran moi", match->leftScore, match->rightScore);
            _runtime->Reset();
            SeedMatchCharacterStats();
            _victoryHoldFrames = 0;
        }
    }

    // 3. Render ở CUỐI frame, từ trạng thái vừa mô phỏng xong.
    _rectSystem->update(SystemConfig::FIXED_DT * 1000.0f);
}

void MainScene::onExit()
{
    if (_runtime)
        _runtime->Shutdown();
    Scene::onExit();
}
