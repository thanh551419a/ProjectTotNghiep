#pragma once

struct TrajectoryData
{
    float a = 0.0f;
    float v0 = 0.0f;

    constexpr TrajectoryData() = default;
    constexpr TrajectoryData(float a_, float v0_) : a(a_), v0(v0_) {}
};

struct TrajectoryBoost
{
    float v0Multiplier = 1.0f;
    float aFlattenFactor = 1.0f;

    constexpr TrajectoryBoost() = default;
    constexpr TrajectoryBoost(float v, float a) : v0Multiplier(v), aFlattenFactor(a) {}
};

struct SpikeShotConfig
{
    float apexRatio     = 0.0f;   // % của SystemConfig::BASE_SPIKE_APEX_OFFSET_PX (120px), KHÔNG phải % của y bóng
    float slopeRatio    = 1.0f;   // Hệ số nhân trực tiếp vào độ cong a gốc từ ma trận 5x5
    float typeSpeedMult = 1.0f;   // Hệ số vận tốc riêng theo từng loại đánh (nhân với v0 ma trận)
    bool  oneBranchDown = false;  // false = bay 2 nhánh qua đỉnh (lên rồi xuống), true = cắm thẳng 1 nhánh đi xuống

    constexpr SpikeShotConfig() = default;
    constexpr SpikeShotConfig(float apexR, float slopeR, float speedMult, bool oneBranch)
        : apexRatio(apexR), slopeRatio(slopeR), typeSpeedMult(speedMult), oneBranchDown(oneBranch)
    {
    }
};
