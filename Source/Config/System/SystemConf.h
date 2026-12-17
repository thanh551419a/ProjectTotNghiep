#pragma once

namespace SystemConfig
{
    // =========================================================
    // WINDOW (Client render only)
    // =========================================================
    static constexpr int WINDOW_WIDTH  = 1920;
    static constexpr int WINDOW_HEIGHT = 1080;

    static constexpr bool FULLSCREEN = false;
    static constexpr bool BORDERLESS = false;
    static constexpr bool RESIZABLE  = false;

    static constexpr const char* WINDOW_TITLE = "The Spike Cross Remaster";

    // =========================================================
    // VIRTUAL / DESIGN RESOLUTION (Game world view)
    // =========================================================

    // dùng để scale world -> client render
    static constexpr float VIRTUAL_WIDTH  = 2720.0f;
    static constexpr float VIRTUAL_HEIGHT = 1540.0f;
    // ~16:9 chuẩn hơn 2760x1040

    // =========================================================
    // ECS SIMULATION
    // =========================================================
    static constexpr int TICK_RATE       = 60;
    static constexpr float FIXED_DT      = 1.0f / 60.0f;
    static constexpr float TIME_PER_FRAME = 1.0f / static_cast<float>(TICK_RATE);

    // =========================================================
    // PHYSICS WORLD SCALE (server authoritative)
    // =========================================================

    static constexpr float PIXELS_PER_METER = 80.0f;

    static constexpr float GRAVITY = -9.81f;

    static constexpr float BASE_ATTACK_STAT         = 100.0f; // Mốc chỉ số tấn công chuẩn (100 -> 1.0x v0)
    static constexpr float BASE_DEFENSE_STAT        = 100.0f; // Mốc chỉ số phòng thủ chuẩn (100 -> 1.0x bán kính Bump)
    static constexpr float BASE_SPEED_STAT          = 100.0f; // Mốc chỉ số tốc độ chuẩn (100 -> 1.0x tốc độ chạy)
    static constexpr float DEFAULT_CHARACTER_WIDTH_PX = 0.5f * PIXELS_PER_METER; // Chiều rộng nhân vật mặc định (40.0px)
    static constexpr float MIN_JUMP_STAT            = 100.0f; // Chỉ số nhảy tối thiểu của nhân vật
    static constexpr float BASE_JUMP_STAT           = 170.0f; // Mốc chỉ số nhảy chuẩn (170 -> BASE_JUMP_TIME_UP = 0.45s) & ngưỡng Boom Jump
    static constexpr float MAX_REF_JUMP_STAT        = 200.0f; // Mốc chỉ số nhảy 200 ứng với độ cao nhảy tối đa 4.00m
    static constexpr float MAX_JUMP_HEIGHT_AT_200_M = 4.00f;  // Độ cao nhảy tối đa (4.00m tính từ Ground = MIN_Y; góc trái dưới đạt max = 4.00m - 1/2 height character)
    static constexpr float BASE_JUMP_TIME_UP        = 0.45f;  // Thời gian bay lên chuẩn (0.45s) tại BASE_JUMP_STAT = 170 (Source of Truth)
    static constexpr float JUMP_UP_TIME             = BASE_JUMP_TIME_UP;
    static constexpr float JUMP_STAT_REF_HEIGHT_M   = 2.50f;  // Chỉ số jumping = 100 tương đương chiều cao nhảy 2m50
    static constexpr int JUMP_FRAME                 = static_cast<int>(JUMP_UP_TIME * TICK_RATE + 0.5f);  // 27 frames tại 60Hz (ứng với BASE_JUMP_STAT = 170)
    // static constexpr float DEFAULT_SPECIAL_JUMP_FACTOR = 1.0f; // Giữ comment để sử dụng cho Special Ability ở giai đoạn sau
    static constexpr float MIN_SPIKE_HEIGHT_RATIO   = 0.80f;  // Phải bay lên đạt ít nhất 80% độ cao nhảy tối đa mới được phép Spike trên không
    static constexpr float JUMP_FAST_TIME_RATIO     = 0.70f;  // 70% thời gian đầu bay lên đi 80% độ cao (và 70% thời gian cuối rơi xuống đi 80% độ cao)
    static constexpr float JUMP_FAST_HEIGHT_RATIO   = 0.80f;  // 80% độ cao ở pha nhanh; 20% độ cao sát đỉnh đi trong 30% thời gian (giả lập treo người trên không)
    static constexpr float JUMP_APEX_HANG_TIME      = 0.10f;  // Đứng yên hoàn toàn ở đỉnh nhảy trong 0.10s (6 frames tại 60Hz)
    static constexpr int   JUMP_APEX_HANG_FRAMES    = static_cast<int>(JUMP_APEX_HANG_TIME * TICK_RATE + 0.5f); // 6 frames tại 60Hz

    // =========================================================
    // COOLDOWN SOURCE-OF-TRUTH ANCHOR (Derived from BASE_JUMP_TIME_UP = 0.45s = 450ms)
    // =========================================================
    static constexpr float COOLDOWN_BASE_TIME_MS    = BASE_JUMP_TIME_UP * 1000.0f;    // 450.0ms
    static constexpr float COOLDOWN_JUMP_RATIO      = JUMP_FAST_TIME_RATIO;           // 0.70f * 450ms = 315.0ms (khớp thời điểm đạt 80% độ cao ở 70% thời gian bay lên)
    static constexpr float COOLDOWN_SPIKE_RATIO     = 1.00f;                          // 1.00f * 450ms = 450.0ms (1 lần đập mỗi cú nhảy)
    static constexpr float COOLDOWN_SET_RATIO       = 0.50f;                          // 0.50f * 450ms = 225.0ms
    static constexpr float COOLDOWN_BUMP_RATIO      = 2.0f / 3.0f;                    // 0.6667f * 450ms = 300.0ms (chỉ cooldown khi chạm bóng)
    static constexpr float COOLDOWN_SERVE_RATIO     = 0.0f;                           // Serve không có cooldown (0.0ms)
    static constexpr float COOLDOWN_SLIDE_RATIO     = 1.75f;                          // 1.75f * 450ms = 787.5ms

    // =========================================================
    // SLIDE MECHANIC CONFIG (1-State Cooldown: Move Phase + Stand-up Phase)
    // =========================================================
    static constexpr float SLIDE_DURATION_MS        = 750.0f;                         // Tổng thời gian Slide (750ms = 45 ticks @ 60Hz)
    static constexpr float SLIDE_MOVE_PHASE_RATIO   = 0.60f;                          // 60% đầu (450ms = 27 ticks): trượt ngang + check AABB dataTemp
    static constexpr float SLIDE_STANDUP_REMAIN_MS  = SLIDE_DURATION_MS * (1.0f - SLIDE_MOVE_PHASE_RATIO); // 40% cuối (300ms = 18 ticks): nằm chờ đứng dậy
    static constexpr float SLIDE_SPEED_MULTIPLIER   = 1.65f;                          // Hệ số tốc độ trượt ngang cố định (không phụ thuộc chỉ số nhân vật)
    static constexpr float SLIDE_HITBOX_HEIGHT_MULT = 2.0f;                           // dataTemp.Height = PlayerWidth * 2, dataTemp.Width = PlayerHeight

    static constexpr float MIN_Y = 265.0f;

    inline float g_multiplierReality = 1.0f;

    inline float GetMultiplierReality()
    {
        return (g_multiplierReality > 0.01f) ? g_multiplierReality : 1.0f;
    }

    inline void SetMultiplierReality(float value)
    {
        g_multiplierReality = (value > 0.01f) ? value : 1.0f;
    }

    inline float GetBallTrajectoryMultiplier()
    {
        return 1.0f + 0.5f * (GetMultiplierReality() - 1.0f);
    }

    inline float ScaleHeightByReality(float rawY)
    {
        return MIN_Y + (rawY - MIN_Y) * GetBallTrajectoryMultiplier();
    }

    inline float ScaleCurvatureAByReality(float rawA)
    {
        return rawA * GetBallTrajectoryMultiplier();
    }

    inline float ScaleAIAttackHeightThreshold(float rawThresholdY)
    {
        return MIN_Y + (rawThresholdY - MIN_Y) * GetMultiplierReality();
    }

    inline constexpr float ClampJumpStat(float rawJumpStat)
    {
        return (rawJumpStat < MIN_JUMP_STAT) ? MIN_JUMP_STAT : rawJumpStat;
    }

    inline constexpr float ComputeJumpUpDurationSeconds(float rawJumpStat)
    {
        const float effectiveJump = ClampJumpStat(rawJumpStat);
        // Công thức: BASE_JUMP_TIME_UP * (jump / BASE_JUMP_STAT) /* * DEFAULT_SPECIAL_JUMP_FACTOR */
        return BASE_JUMP_TIME_UP * (effectiveJump / BASE_JUMP_STAT);
    }

    inline constexpr int ComputeJumpUpFrames(float rawJumpStat)
    {
        return static_cast<int>(ComputeJumpUpDurationSeconds(rawJumpStat) * static_cast<float>(TICK_RATE) + 0.5f);
    }

    inline float ComputeMaxJumpDisplacementAboveMinYPx(float rawJumpStat, float charHeightPx)
    {
        // Ground là MIN_Y.
        // Khi jump = 200 (MAX_REF_JUMP_STAT), nhân vật chỉ nhảy cao 4.00m tính từ Ground = MIN_Y (ở 1.0x reality),
        // tương ứng góc trái dưới (pos->position.y) có độ dịch chuyển tối đa trên MIN_Y nhân theo GetMultiplierReality().
        const float effectiveJump = ClampJumpStat(rawJumpStat);
        const float charHalfHeightPx = 0.5f * charHeightPx;
        const float maxBottomLeftDisplacementAt200Px =
            (MAX_JUMP_HEIGHT_AT_200_M * PIXELS_PER_METER) - charHalfHeightPx;
        const float baseDisplacementPx = (effectiveJump / MAX_REF_JUMP_STAT) * maxBottomLeftDisplacementAt200Px;
        return baseDisplacementPx * GetMultiplierReality();
    }

    inline float ComputeJumpAscentStepDy(float elapsedBeforeSec,
                                         float elapsedAfterSec,
                                         float fullJumpDurationSec,
                                         float totalUpwardDistancePx)
    {
        if (fullJumpDurationSec <= 1e-5f || totalUpwardDistancePx <= 0.0f || elapsedAfterSec <= elapsedBeforeSec)
        {
            return 0.0f;
        }
        const float t0    = (elapsedBeforeSec < 0.0f) ? 0.0f : elapsedBeforeSec;
        const float t1    = (elapsedAfterSec > fullJumpDurationSec) ? fullJumpDurationSec : elapsedAfterSec;
        const float tFast = JUMP_FAST_TIME_RATIO * fullJumpDurationSec;
        const float tSlow = (1.0f - JUMP_FAST_TIME_RATIO) * fullJumpDurationSec;
        const float hFast = JUMP_FAST_HEIGHT_RATIO * totalUpwardDistancePx;
        const float hSlow = (1.0f - JUMP_FAST_HEIGHT_RATIO) * totalUpwardDistancePx;
        const float vFast = (tFast > 1e-6f) ? (hFast / tFast) : 0.0f;
        const float vSlow = (tSlow > 1e-6f) ? (hSlow / tSlow) : 0.0f;

        const float endFast   = (t1 < tFast) ? t1 : tFast;
        const float startFast = (t0 < tFast) ? t0 : tFast;
        const float dtFast    = (endFast > startFast) ? (endFast - startFast) : 0.0f;

        const float startSlow = (t0 > tFast) ? t0 : tFast;
        const float endSlow   = (t1 > tFast) ? t1 : tFast;
        const float dtSlow    = (endSlow > startSlow) ? (endSlow - startSlow) : 0.0f;

        return vFast * dtFast + vSlow * dtSlow;
    }

    inline float ComputeJumpFallStepVy(float currentPosY,
                                       float rawJumpStat,
                                       float charHeightPx,
                                       float dtSec)
    {
        if (currentPosY <= MIN_Y || dtSec <= 0.0f)
        {
            return 0.0f;
        }
        const float totalHeight = ComputeMaxJumpDisplacementAboveMinYPx(rawJumpStat, charHeightPx);
        const float totalDownT  = ComputeJumpUpDurationSeconds(rawJumpStat); // T_down == T_up symmetric
        if (totalHeight <= 1e-5f || totalDownT <= 1e-5f)
        {
            return GRAVITY;
        }

        const float tSlow     = (1.0f - JUMP_FAST_TIME_RATIO) * totalDownT;
        const float tFast     = JUMP_FAST_TIME_RATIO * totalDownT;
        const float hSlow     = (1.0f - JUMP_FAST_HEIGHT_RATIO) * totalHeight;
        const float hFast     = JUMP_FAST_HEIGHT_RATIO * totalHeight;
        const float speedSlow = (tSlow > 1e-6f) ? (hSlow / tSlow) : 0.0f;
        const float speedFast = (tFast > 1e-6f) ? (hFast / tFast) : 0.0f;
        const float kneeY     = MIN_Y + hFast;

        float dropPx = 0.0f;
        if (currentPosY > kneeY && speedSlow > 1e-6f)
        {
            const float distAboveKnee = currentPosY - kneeY;
            const float timeToKnee    = distAboveKnee / speedSlow;
            if (timeToKnee >= dtSec)
            {
                dropPx = speedSlow * dtSec;
            }
            else
            {
                dropPx = distAboveKnee + speedFast * (dtSec - timeToKnee);
            }
        }
        else
        {
            dropPx = speedFast * dtSec;
        }

        const float maxDropToGround = currentPosY - MIN_Y;
        if (dropPx >= maxDropToGround - 1e-3f)
        {
            return -maxDropToGround;
        }
        return -dropPx;
    }

    static constexpr float MIN_X_LEFT = 0.0f + 10.0f;

    static constexpr float MAX_X_LEFT = 1366.0f - 0.5f*PIXELS_PER_METER ;

    static constexpr float MIN_X_RIGHT = (10.0f + VIRTUAL_WIDTH * 0.5f) + 0.05f * PIXELS_PER_METER; // 1374.0f (mép phải của lưới [1366..1374])

    static constexpr float MAX_X_RIGHT = VIRTUAL_WIDTH;

    static constexpr float SPEED = 7.0f;
    static constexpr float SLIDE_STEP_SPEED_PX = SPEED * SLIDE_SPEED_MULTIPLIER; // Hằng số dịch ngang mỗi tick khi Slide (7.0f * 1.65f = 11.55f px/tick)
    // =========================================================
    // COURT (real-world meter unit)
    // =========================================================

    static constexpr float COURT_WIDTH  = 34.0f;
    static constexpr float COURT_HEIGHT = 12.5f;

    // =========================================================
    // DEBUG (client only)
    // =========================================================

    static constexpr bool DEBUG_RENDER = true;
    static constexpr bool SHOW_AABB    = true;
    static constexpr bool SHOW_HITBOX  = true;

    // =========================================================
    // OFFSET (client only)
    // dùng để canh chỉnh big rect cho đẹp
    static constexpr float offsetX = 10.0f;
    static constexpr float offsetY = 265.0f;
    // =========================================================
    // TRAJECTORY CONFIG
    // =========================================================
    static constexpr float MIN_V0 = 4.0f;
    static constexpr float MAX_V0 = 160.0f;
    static constexpr float FIXED_V0_MULTIPLIER = 7.20f;  // Hệ số nhân v0 cố định cho Spike theo ma trận để tốc độ bay thực tế trên sân (px/s) khớp với game mẫu (~3800..5530 px/s ngang, ~4750..6912 px/s toàn đường đi 2D)

    static constexpr float MIN_C = 700.0f;
    static constexpr float MAX_C = 1000.0f;

    static constexpr float RATIO_C = (MAX_C - MIN_C) / (MAX_V0 - MIN_V0);

    // =========================================================
    // SPIKE TRAJECTORY FORWARD PHYSICS CONFIG (Anchored at BASE_ATTACK_STAT = 100)
    // =========================================================
    static constexpr float BASE_SPIKE_APEX_OFFSET_PX = 160.0f; // Mốc tham chiếu độ cao đỉnh parabol chuẩn (2.00m)
    static constexpr float ATK_APEX_DECAY_RATE       = 0.14f;  // Tỉ số giảm nhẹ chiều cao đỉnh khi atk > 100
    static constexpr float ATK_FLATTEN_GROWTH_RATE   = 0.13f;  // Tỉ số duỗi thoải thêm độ mở parabol a khi atk > 100
    static constexpr float ATK_SPEED_BOOST_RATE      = 1.00f;  // Tỉ số boost vận tốc theo chênh lệch atk (1.0 => nhân thẳng atk / 100)

    // =========================================================
    // MANUAL-MODE SHOULDER PIVOT & FACING FAN CONFIG (The Spike Cross)
    // =========================================================
    static constexpr float SPIKE_HEIGHT_PERCENT_CHANGE = 56.0f;  // Dịch tâm Spike từ bụng (0.50*h) lên vai/cổ (0.78*h)
    static constexpr float MIN_DISTANCE                = 16.0f;
    static constexpr float DISTANCE_STEP               = 8.0f;
    static constexpr int   DISTANCE_COUNT              = 5;
    static constexpr float MAX_SPIKE_DISTANCE          = 48.0f;
    static constexpr float MIN_ANGLE                   = -25.0f;
    static constexpr float MAX_SPIKE_ANGLE             = 135.0f;
    static constexpr float ANGLE_STEP                  = 32.0f;
    static constexpr int   ANGLE_COUNT                 = 5;

    // =========================================================
    // PLAYER ASSISTED JUMP-TO-SWEET-SPOT CONFIG (WorldImpact Pipeline)
    // =========================================================
    inline bool g_enableSpikeAssist                          = true;   // Cờ bật/tắt hỗ trợ nhảy đón điểm ngọt Spike cho PLAYER
    static constexpr float SPIKE_ASSIST_SWEET_DX_PX          = 60.0f;  // Khoảng cách ngang tâm vai -> tâm bóng tại điểm ngọt (~31.9% reach, +23.4°)
    static constexpr float SPIKE_ASSIST_SWEET_DY_PX          = 26.0f;  // Độ cao tâm bóng trên tâm vai tại điểm ngọt
    static constexpr float SPIKE_ASSIST_TARGET_JUMP_RATIO    = 1.00f;  // Ưu tiên 100% đỉnh nhảy tối đa để không hạ thấp điểm đón bóng so với tắt hỗ trợ
    static constexpr float SPIKE_ASSIST_MAX_CAPTURE_DX_PX    = 600.0f; // Bán kính bắt hỗ trợ nhảy ngang trên sân trái (7.50m, bao phủ chạy đà vạch 9m)
    static constexpr float SPIKE_ASSIST_MIN_BELOW_SHOULDER_PX = 58.0f; // Cho phép nhân vật Jump cao (200+) vẫn bắt hỗ trợ với bóng Set / Attack Serve thấp
    static constexpr float SPIKE_ASSIST_MAX_ADAPTIVE_DX_PX   = 76.0f;  // Độ mở ngang thích ứng tối đa khi đón bóng dưới vai ở 80% jump

    // =========================================================
    // GROUNDED HOLD-BUMP POSITIONING CONFIG (Bump Receive + Grounded Spike Alignment)
    // =========================================================
    static constexpr float BUMP_ASSIST_STRIKE_HEIGHT_OFFSET_PX    = 14.0f; // Tâm bóng cao hơn tâm vai đứng (+14px -> ~403.8px) tại điểm đón chuẩn
    static constexpr float BUMP_ASSIST_FRONT_SHOULDER_DX_PX       = 44.0f; // Đứng lùi sau bóng 44px tính từ tâm vai để đập dưới đất đạt ô mạnh nhất D1/D2-A1 và đỡ Bump chuẩn (27%)
    static constexpr float BUMP_FRIENDLY_MAX_CONTACT_HEIGHT_RATIO = 0.76f; // Với bóng phe mình (Touch 2/3), giữ Bump chỉ bắt bóng khi hạ xuống tầm ngực/cánh tay (<= 76% chiều cao) để không cướp bóng trên đầu trước khi người chơi bấm đập dưới đất

    // =========================================================
    // DECREASE SIZE CHARACTER
    // =========================================================

    static constexpr float HEIGHT_PERCENT_CHANGE = -20.0f; // giảm 20%
    static constexpr float WIDTH_PERCENT_CHANGE  = 15.0f;  // tăng 15%

    // =========================================================
    // DISTANCE DETECTION
    //=========================================================

    static constexpr float DISTANCE_DETECTION_SET        = 100.0f; // khoảng cách detection của player với ball
    static constexpr float DISTANCE_DETECTION_BUMP       = 42.0f;  // tầm với tay đỡ bước 1 thực tế (42% chiều cao nhân vật)
    static constexpr float BUMP_RECEIVE_BUFF_MIN_KMH     = 80.0f;  // Ngưỡng vận tốc vi phân 2D (km/h) bắt đầu bật cờ buffSpeed (trên Serve=73, Bump=39, SpikeLight<=45)
    static constexpr float BUMP_RECEIVE_BUFF_MAX_KMH     = 200.0f; // Vận tốc vi phân 2D (km/h) đạt hệ số buffSpeed tối đa (ứng với Boss atk=180)
    static constexpr float BUMP_RECEIVE_SPEED_MULTIPLIER = 3.40f;  // Hệ số buffSpeed tối đa khi giữ Bump đón cú đập mạnh của đối phương

    // =========================================================
    // CHARACTER STAMINA CONFIG (Kiểu 3: MaxStamina = DEF, Drain on Opponent Bump Only)
    // =========================================================
    static constexpr float STAMINA_BASE_SPEED_KMH          = 120.0f; // Mốc vận tốc chuẩn 120 km/h gây STAMINA_BASE_DAMAGE
    static constexpr float STAMINA_BASE_DAMAGE             = 20.0f;  // Sát thương thể lực cơ sở tại 120 km/h: dame = (|V_kmh| / 120) * 20
    static constexpr float MIN_EFFECTIVE_MAX_STAMINA       = 50.0f;  // Mức trần tối thiểu của MaxStamina khi DEF > 1.0f
    static constexpr float STAMINA_MIN_SPEED_MULTIPLIER    = 0.65f;  // Hệ số tốc độ di chuyển tại 0% stamina (1.00x -> 0.65x)
    static constexpr float STAMINA_MIN_JUMP_MULTIPLIER     = 0.75f;  // Hệ số chỉ số nhảy tại 0% stamina (1.00x -> 0.75x, kẹp >= MIN_JUMP_STAT)
    static constexpr float STAMINA_GUARD_BREAK_START_RATIO = 0.65f;  // Khi stamina sau đỡ < 65%, tỉ lệ vỡ thể lực tăng tuyến tính 0% -> 100% tại 0%
    static constexpr float SHANK_SPEED_PX_PER_TICK         = 14.0f;  // Tốc độ ngang bóng văng ra biên sau lưng khi vỡ thể lực (stamina == 0)
    static constexpr float SHANK_MIN_APEX_RAW_Y      = 435.0f; // Đỉnh tối thiểu (ở 1.0x reality) của quỹ đạo văng lỗi
    static constexpr float SHANK_APEX_LIFT_PX        = 90.0f;  // Độ nâng đỉnh thêm từ vị trí chạm bóng khi văng lỗi
    static constexpr float SHANK_OUT_OFFSET_PX       = 220.0f; // Độ văng quá vạch biên cuối sân (LEFT_9M - 220 = 430, RIGHT_9M + 220 = 2310)

    // =========================================================
    // FULL-WORLD SLOW-MOTION CONFIG (JumpSpike Ball Contact Only)
    // =========================================================
    static constexpr int SLOW_MO_CHANCE_PERCENT       = 100;  // Tỉ lệ % (0..100) kích hoạt Slow-Motion khi JumpSpike đập trúng bóng
    static constexpr int SLOW_MO_SCORE_CHANCE_PERCENT = 0;    // Tắt Slow-Motion sau khi bóng chạm đất ăn điểm để không bị zoom lần 2 khi bóng nảy ra xa
    static constexpr int SLOW_MO_SCORE_DELAY_MIN_MS   = 100;  // k_min (ms) trễ sau khi ăn điểm
    static constexpr int SLOW_MO_SCORE_DELAY_MAX_MS   = 220;  // k_max (ms) trễ sau khi ăn điểm
    static constexpr int SLOW_MO_DURATION_MS          = 167;  // Thời lượng Slow-Motion (167ms -> (167*60)/1000 = 10 frames ở 60Hz)
    static constexpr int SLOW_MO_SPEED_DIVISOR        = 10;   // Hệ số làm chậm 1/10 (chạy 1 tick, đóng băng 9 ticks)

    inline bool g_enableSlowMotion         = true;  // Cờ bật/tắt hiệu ứng Slow-Motion (tắt khi chạy Headless Replay để khớp 1-1 PhysicsTick)
    inline uint32_t g_slowMoVisualRngState = 1u;    // PRNG độc lập cho hiệu ứng Slow-Motion (không làm trượt chuỗi std::rand() của Gameplay/AI)

    inline void SeedSlowMoVisualRand(uint32_t seed)
    {
        g_slowMoVisualRngState = (seed != 0u) ? seed : 1u;
    }

    inline int NextSlowMoVisualRand()
    {
        g_slowMoVisualRngState = g_slowMoVisualRngState * 1664525u + 1013904223u;
        return static_cast<int>((g_slowMoVisualRngState >> 16) & 0x7FFFu);
    }

    // =========================================================
    // DEAD-BALL GROUND BOUNCE CONFIG (Post-Ground-Impact Parabolic Bounce)
    // =========================================================
    // Khi bóng chạm đất (y <= MIN_Y):
    // - Giai đoạn 1 (Nếu vận tốc đập |speed| > BOUNCE_SPEED_THRESHOLD_K (k), khi atk lớn vượt ngưỡng như atk = 230):
    //   Tăng c lên trước so với đỉnh parabol hiện tại: c = max(c, MIN_Y) + (|speed| / BOUNCE_SPEED_THRESHOLD_K) * BOUNCE_C_MULTIPLIER
    // - Giai đoạn 2 (Nếu |speed| <= BOUNCE_SPEED_THRESHOLD_K ở các lần chạm đất tiếp theo sau khi giảm tốc):
    //   Giảm dần độ cao nảy c theo tỉ lệ giữ lại vận tốc (c = MIN_Y + (c - MIN_Y) * BOUNCE_SPEED_DECAY) cho tới khi hết lực nảy.
    static constexpr float BOUNCE_SPEED_THRESHOLD_K = 57.6f;  // Ngưỡng k (8.0f * FIXED_V0_MULTIPLIER: atk = 180 -> JumpSpike D1/D2 |speed| <= 57.024 <= k; atk = 230 -> |speed| = 59.62..105.98 > k)
    static constexpr float BOUNCE_C_MULTIPLIER      = 120.0f; // Hệ số nhân độ cao tăng thêm của c khi |speed| > k (ở 1.0x reality)
    static constexpr float DecreaseSpeedAfterBounce = 45.0f;  // Mỗi lần bóng chạm đất nảy lên sẽ giảm tốc đi DecreaseSpeedAfterBounce % (0..100)
    static constexpr float BOUNCE_SPEED_DECAY       = (100.0f - DecreaseSpeedAfterBounce) / 100.0f;

    inline float GetBounceCMultiplier()
    {
        return BOUNCE_C_MULTIPLIER * GetBallTrajectoryMultiplier();
    }

    // =========================================================
    // 2-PHASE HOLD-BUMP ATTACK SERVE TOSS CONFIG (Direct RAM Struct: baseA, maxA, baseC, maxC, totalStep, tossV0)
    // =========================================================
    struct SimAttackServeConfig
    {
        float baseA;      // 1.0x reality Source of Truth (thang x10^-3 -> NormalizeAttackServeA)
        float maxA;       // 1.0x reality Source of Truth
        float baseC;      // 1.0x reality Source of Truth
        float maxC;       // 1.0x reality Source of Truth
        float totalStep;  // Tổng số bước giữ nút để tăng từ base tới max: step = (max - base) / totalStep
        float tossV0;     // Tốc độ tung bóng
    };

    inline SimAttackServeConfig g_attackServeConfig = {
        -42.00f,      // baseA (1.0x reality -> ~2.08m tight vertical min-charge span at 2.0x reality)
        -23.00f,      // maxA  (1.0x reality -> ~3.90m max-charge span matching original game's 3.91m, zero splay)
        590.0f,       // baseC (1.0x reality -> 752.5 px min-charge apex at 2.0x reality)
        860.0f,       // maxC  (1.0x reality -> 1157.5 px max-charge apex at 2.0x reality, 2.74m above S-rank max jump)
        54.0f,        // totalStep (0.90s full charge @ 60Hz matching original game's 0.86-0.90s charge)
        46.5f         // tossV0 (1.86 px/tick -> 1.36s ascent to apex & ~2.10s run-up-to-spike matching original game)
    };

    // =========================================================
    // ATTACK SERVE TOSS HOVER (Hold Bump in Reset): fixed hover point at the server's tossing hand.
    // Sprite measurement (Tossing frames 3..8): hand ~ +7.5 sim px in front of pivot, +2.5 sim px above it.
    // Character rect (0.5m x ~2.0m = 40x160 px): ball centre sits at 62.5% of character height (+2.5 px) and
    // GAP_X px in front of the body edge (replaces legacy torso attach GAP 5, y = 50%).
    // Static data-driven; no per-frame table, no ABI/state change.
    // =========================================================
    static constexpr float SERVE_TOSS_HOVER_OFFSET_X       = 7.5f;   // px in front of body edge (flipped for RIGHT serve)
    static constexpr float SERVE_TOSS_HOVER_HEIGHT_RATIO   = 0.625f; // of character height above its feet
    static constexpr float SERVE_TOSS_HOVER_OFFSET_Y       = 2.5f;   // extra px above ratio height

    inline void ComputeServeTossHoverPos(float charX, float charY, float charW, float charH, float ballW,
                                         bool servingRight, float& outX, float& outY)
    {
        outX = servingRight ? (charX - ballW - SERVE_TOSS_HOVER_OFFSET_X)
                            : (charX + charW + SERVE_TOSS_HOVER_OFFSET_X);
        outY = charY + charH * SERVE_TOSS_HOVER_HEIGHT_RATIO + SERVE_TOSS_HOVER_OFFSET_Y;
    }

    inline constexpr float NormalizeAttackServeA(float rawA)
    {
        // Trong hệ tọa độ pixel (2720x1540), hệ số mở a của parabol nằm ở thang 10^-3 (-0.0100f .. -0.0008f).
        // Nếu người dùng nhập theo thang x10^-3 (ví dụ -8, -3, -2 với |rawA| >= 0.1f),
        // tự động nhân 0.001f sang hệ số parabol thực tế để quỹ đạo không bị co thành đường thẳng đứng 14px.
        const float absA    = (rawA >= 0.0f) ? rawA : -rawA;
        const float signedA = (rawA > 0.0f) ? -rawA : rawA;
        return (absA >= 0.1f) ? (signedA * 0.001f) : signedA;
    }

    inline SimAttackServeConfig GetScaledAttackServeConfig()
    {
        return SimAttackServeConfig{
            ScaleCurvatureAByReality(NormalizeAttackServeA(g_attackServeConfig.baseA)),
            ScaleCurvatureAByReality(NormalizeAttackServeA(g_attackServeConfig.maxA)),
            ScaleHeightByReality(g_attackServeConfig.baseC),
            ScaleHeightByReality(g_attackServeConfig.maxC),
            g_attackServeConfig.totalStep,
            g_attackServeConfig.tossV0
        };
    }

    inline float& ATTACK_SERVE_BASE_A     = g_attackServeConfig.baseA;
    inline float& ATTACK_SERVE_MAX_A      = g_attackServeConfig.maxA;
    inline float& ATTACK_SERVE_BASE_C     = g_attackServeConfig.baseC;
    inline float& ATTACK_SERVE_MAX_C      = g_attackServeConfig.maxC;
    inline float& ATTACK_SERVE_TOTAL_STEP = g_attackServeConfig.totalStep;
    inline float& ATTACK_SERVE_TOSS_V0    = g_attackServeConfig.tossV0;

    // =========================================================
    // CAMERA ZOOM-IN vs NORMAL CLASSIFICATION BY BALL LAST ACTION
    // =========================================================
    inline constexpr float CAMERA_ZOOM_IN_ORTHO_RATIO = 0.80f; // Camera -20% (Zoom In) to aim easily
    inline constexpr float CAMERA_NORMAL_ORTHO_RATIO  = 1.00f; // Normal camera to see full trail

    // Returns true if the ball's last action should trigger Camera Zoom-In (-20% OrthoSize),
    // false if it should keep Normal Camera (1.00x OrthoSize) to see the full flight trail.
    inline constexpr bool ShouldZoomInCameraForBallAction(uint8_t lastActCode, int stateFrame)
    {
        if (stateFrame == 0) // Reset (ball back on server's hand)
            return true;
        // ActionState enum (ActionState.h / SimActionState in SpikeNativeApi.h):
        // None=0, Jump=1, Spike=2, Slide=3, Serve=4, Bump=5, Set=6, SpikeLight=7, SpikeMedium=8, SpikeStrong=9
        // Serve(4), Spike(2), SpikeLight(7), SpikeMedium(8), SpikeStrong(9) -> Normal Camera (false), preserved during stateFrame > 0 post-ground bounce!
        if (lastActCode == 2 || lastActCode == 4 || lastActCode == 7 || lastActCode == 8 || lastActCode == 9)
            return false;
        // Bump(5, including LaunchAttackServe), Set(6), None(0) -> Zoom In Camera -20% (true)
        return true;
    }
};
