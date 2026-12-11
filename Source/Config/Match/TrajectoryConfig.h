#pragma once
#include <cmath>
#include "TrajectoryData.h"
#include "../System/SystemConf.h"
#include "../../ECSCore/States/ActionState.h"


namespace TrajectoryConfig
{
    using SystemConfig::DISTANCE_COUNT;
    using SystemConfig::ANGLE_COUNT;
    using SystemConfig::MIN_DISTANCE;
    using SystemConfig::DISTANCE_STEP;
    using SystemConfig::MAX_SPIKE_DISTANCE;
    using SystemConfig::MIN_ANGLE;
    using SystemConfig::MAX_SPIKE_ANGLE;
    using SystemConfig::ANGLE_STEP;

    constexpr float DECREASE_C_FOR_BUMP  = 10.0f;
    constexpr float DECREASE_C_FOR_SET   = 40.0f;
    constexpr float DECREASE_C_FOR_SPIKE = 0.0f;

    // =====================================================
    // 1.0x SOURCE-OF-TRUTH SUPPORT & BOUNCE TRAJECTORY PRESETS
    // =====================================================
    constexpr TrajectoryData BUMP_BASE           = TrajectoryData(-0.0060f, 120.0f);
    constexpr TrajectoryData BOT_CLEAR_BUMP_BASE = TrajectoryData(-0.0028f, 125.0f);
    constexpr TrajectoryData SET_BASE            = TrajectoryData(-8.0f, 3.0f);
    constexpr TrajectoryData SERVE_BASE          = TrajectoryData(-0.0045f, 100.0f);
    constexpr TrajectoryBoost SERVE_BOOST        = TrajectoryBoost(5.0f, 5.0f);

    // =====================================================
    // NORMAL SERVE TRAJECTORY CONFIG (Constant Speed, NetTop + 50px Float & Option A Jump-Float)
    // =====================================================
    constexpr float SERVE_NET_CLEARANCE_PX     = 50.0f;   // Đỉnh chuẩn trên mép lưới: netTop (489) + 50 = 539 px (ở 1.0x reality)
    constexpr float SERVE_MIN_NET_CLEARANCE_PX = 10.0f;   // Độ hở an toàn tối thiểu trên toàn dải [minNetBallX, maxNetBallX]
    constexpr float SERVE_ZONE_BALL_X_MIN_LEFT = 55.0f;   // Bóng X sát tường trái (pos.x=10 + charW=40 + gap=5)
    constexpr float SERVE_ZONE_BALL_X_MAX_LEFT = 655.0f;  // Bóng X sát vạch 9m trái (pos.x=610 + charW=40 + gap=5)
    constexpr float SERVE_TARGET_LAND_MIN_X    = 1965.0f; // Điểm rơi mục tiêu gần nhất bên sân phải (trong [1370..2090])
    constexpr float SERVE_TARGET_LAND_MAX_X    = 2045.0f; // Điểm rơi mục tiêu sâu nhất bên sân phải (an toàn trước vạch 2090)

    constexpr float NET_BOUNCE_A_BASE                = -0.005f;
    constexpr float NET_TOP_BOUNCE_OFFSET_Y_BASE     = 70.0f;
    constexpr float NET_SIDE_BOUNCE_SPEED_RATIO      = 0.40f; // Giữ 40% tốc độ ngang khi đập trúng thân lưới để bóng rơi gần chân lưới
    constexpr float DEAD_BALL_NET_SIDE_DAMPING       = 0.35f; // Giảm chấn ngang khi bóng chết (stateFrame > 0) nảy chạm thân lưới
    constexpr float LINEAR_FALLBACK_PARABOLIC_A_BASE = -0.005f;

    // =====================================================
    // TABLE[D][A] — Ma trận tham chiếu trung tính tại mốc atk = 100 (1.0x reality):
    // - Distance D0..D4 : MIN_DISTANCE = 16%, step = 8%, gate <= MAX_SPIKE_DISTANCE = 48% (tâm vai +56% -> 0.78*h)
    // - Angle A0..A4    : MIN_ANGLE = -25°, step = 32°, gate <= MAX_SPIKE_ANGLE = +135° (local theo hướng mặt)
    // - a  : Độ cong chuẩn trung tính (1/px)
    // - v0 : Vận tốc ngang tiêu chuẩn (px/tick @ 60Hz, ứng với typeSpeedMult = 1.00f và atk = 100)
    // =====================================================
    constexpr TrajectoryData Table[DISTANCE_COUNT][ANGLE_COUNT] = {
        {{-0.00340f, 17.5f}, {-0.00280f, 19.5f}, {-0.00245f, 18.5f}, {-0.00216f, 16.8f}, {-0.00172f, 14.2f}},
        {{-0.00370f, 20.2f}, {-0.00300f, 22.8f}, {-0.00262f, 21.2f}, {-0.00230f, 19.0f}, {-0.00180f, 15.6f}},
        {{-0.00400f, 22.8f}, {-0.00320f, 26.0f}, {-0.00280f, 24.2f}, {-0.00244f, 21.4f}, {-0.00188f, 17.0f}},
        {{-0.00386f, 21.5f}, {-0.00308f, 24.4f}, {-0.00268f, 22.6f}, {-0.00235f, 20.0f}, {-0.00182f, 16.2f}},
        {{-0.00354f, 18.2f}, {-0.00288f, 20.5f}, {-0.00252f, 19.2f}, {-0.00220f, 17.2f}, {-0.00174f, 14.5f}}
    };

    constexpr float SPIKE_POWER_ATK_THRESHOLD = 170.0f;
    constexpr float SERVE_SPIKE_APEX_FACTOR   = 1.12f; // Nâng nhẹ đỉnh để cú nhảy phát bóng từ vạch 9m (touchCount == 0) qua lưới an toàn
    constexpr float SERVE_SPIKE_SLOPE_FACTOR  = 0.85f; // Duỗi thoải độ cong cho cú nhảy phát bóng từ vạch 9m (touchCount == 0)

    // =====================================================
    // CẤU HÌNH HỆ SỐ CHO 5 KIỂU ĐÁNH TẤN CÔNG (Neo thuần túy theo BASE_SPIKE_APEX_OFFSET_PX = 160px & Table[5][5])
    // =====================================================
    constexpr SpikeShotConfig SPIKE_LIGHT_CONFIG  = SpikeShotConfig(0.45f, 1.92f, 0.16f, false);
    constexpr SpikeShotConfig SPIKE_MEDIUM_CONFIG = SpikeShotConfig(1.03f, 0.67f, 1.00f, false);
    constexpr SpikeShotConfig SPIKE_STRONG_CONFIG = SpikeShotConfig(0.74f, 0.54f, 1.75f, false);
    constexpr SpikeShotConfig SPIKE_NORMAL_CONFIG = SpikeShotConfig(0.00f, 0.41f, 1.40f, true);
    constexpr SpikeShotConfig SPIKE_POWER_CONFIG  = SpikeShotConfig(0.12f, 0.30f, 1.80f, true);

    inline constexpr SpikeShotConfig GetSpikeShotConfig(ActionState action, float atk)
    {
        switch (action)
        {
        case ActionState::SpikeLight:
            return SPIKE_LIGHT_CONFIG;
        case ActionState::SpikeMedium:
            return SPIKE_MEDIUM_CONFIG;
        case ActionState::SpikeStrong:
            return SPIKE_STRONG_CONFIG;
        case ActionState::Spike:
        default:
            return (atk >= SPIKE_POWER_ATK_THRESHOLD) ? SPIKE_POWER_CONFIG : SPIKE_NORMAL_CONFIG;
        }
    }

    inline constexpr bool IsWithinSpikeContactFan(float distancePercent, float localAngleDeg)
    {
        return distancePercent >= 0.0f &&
               distancePercent <= MAX_SPIKE_DISTANCE &&
               localAngleDeg >= MIN_ANGLE &&
               localAngleDeg <= MAX_SPIKE_ANGLE;
    }

    inline int GetDistanceIndex(float distancePercent)
    {
        int index = static_cast<int>((distancePercent - MIN_DISTANCE) / DISTANCE_STEP);

        if (index < 0)
            index = 0;

        if (index >= DISTANCE_COUNT)
            index = DISTANCE_COUNT - 1;

        return index;
    }

    inline int GetAngleIndex(float localAngleDeg)
    {
        int index = static_cast<int>(std::floor((localAngleDeg - MIN_ANGLE) / ANGLE_STEP));

        if (index < 0)
            index = 0;

        if (index >= ANGLE_COUNT)
            index = ANGLE_COUNT - 1;

        return index;
    }

    inline TrajectoryData GetRawFromMatrix(float distancePercent, float localAngleDeg)
    {
        if (!IsWithinSpikeContactFan(distancePercent, localAngleDeg))
        {
            return TrajectoryData(0.0f, 0.0f);
        }

        const int d = GetDistanceIndex(distancePercent);
        const int a = GetAngleIndex(localAngleDeg);
        return Table[d][a];
    }


    inline TrajectoryData ScaleTrajectoryData(const TrajectoryData& raw)
    {
        return TrajectoryData(SystemConfig::ScaleCurvatureAByReality(raw.a), raw.v0);
    }

    inline TrajectoryData Get(float distancePercent, float localAngleDeg)
    {
        if (!IsWithinSpikeContactFan(distancePercent, localAngleDeg))
        {
            return TrajectoryData({0.0f, 0.0f});
        }

        int d = GetDistanceIndex(distancePercent);
        int a = GetAngleIndex(localAngleDeg);

        return ScaleTrajectoryData(Table[d][a]);
    }

    inline TrajectoryData GetByIndex(int x, int y)
    {
        return ScaleTrajectoryData(Table[x][y]);
    }

    inline TrajectoryData GetBump()         { return ScaleTrajectoryData(BUMP_BASE); }
    inline TrajectoryData GetBotClearBump() { return ScaleTrajectoryData(BOT_CLEAR_BUMP_BASE); }
    inline TrajectoryData GetSet()          { return ScaleTrajectoryData(SET_BASE); }
    inline TrajectoryData GetServe()        { return ScaleTrajectoryData(SERVE_BASE); }

    inline constexpr TrajectoryBoost GetServeBoost() { return SERVE_BOOST; }

    inline float GetNetBounceA()               { return SystemConfig::ScaleCurvatureAByReality(NET_BOUNCE_A_BASE); }
    inline float GetNetTopBounceOffsetY()      { return NET_TOP_BOUNCE_OFFSET_Y_BASE * SystemConfig::GetBallTrajectoryMultiplier(); }
    inline float GetLinearFallbackParabolicA() { return SystemConfig::ScaleCurvatureAByReality(LINEAR_FALLBACK_PARABOLIC_A_BASE); }

}  // namespace TrajectoryConfig
