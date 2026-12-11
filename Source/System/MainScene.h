#pragma once

#include "axmol.h"
using namespace ax;
#include "../Config/System/SystemConf.h"
#include "../UI/RectSystem.h"
#include "../Input/InputListener.h"
#include "../Simulation/SimulationRuntime.h"
#include <memory>

// MainScene = vỏ Axmol bọc quanh core mô phỏng (SimulationRuntime, không phụ thuộc Axmol).
// Vòng đời mỗi frame:
//   1. InputListener (Axmol) -> bitmask nút  -> SimulationRuntime::SetInput
//   2. SimulationRuntime::Update(FIXED_DT)  -> toàn bộ pipeline ECS (AI, quỹ đạo, luật, điểm)
//   3. RectSystem vẽ lại từ ComponentStorage -> Axmol render (luôn ở CUỐI frame)
class MainScene : public ax::Scene
{
public:
    bool init() override;
    void update(float delta) override;
    void onExit() override;

    CREATE_FUNC(MainScene);

private:
    void SeedMatchCharacterStats();
    SimInputFrame ReadKeyboard() const;

    std::unique_ptr<SimulationRuntime> _runtime;
    RectSystem* _rectSystem = nullptr;
    InputListener* _input   = nullptr;
    int _victoryHoldFrames  = 0;  // đếm frame đứng hình sau khi có đội thắng, rồi tự sang trận mới

    // Tua nhanh (SPIKE_TICK_RATE=N): chạy N tick mô phỏng mỗi giây thật, mỗi tick vẫn FIXED_DT nên
    // vật lý/AI y hệt; chỉ dồn nhiều tick vào một frame vẽ. Mặc định = TICK_RATE (1 tick / frame như cũ).
    void ReportSpeed(bool force);
    int _tickRate          = SystemConfig::TICK_RATE;
    double _tickBudget     = 0.0;
    double _realSeconds    = 0.0;   // thời gian thực đã chạy
    long long _ticks       = 0;     // tổng tick mô phỏng
    long long _frames      = 0;     // tổng frame vẽ
    int _matchesDone       = 0;
    double _lastReport     = 0.0;
    double _matchStartReal = 0.0;
    long long _matchStartTick = 0;
};
