#pragma once

#include <cstring>
#include <cmath>

// Các profile thử nghiệm chỉ thay đổi policy, không thay đổi model v10.
namespace BotProfiles
{
struct ActionWeights
{
    float bump;
    float set;
    float spike;
};

struct BotProfile
{
    const char* id;
    float actThreshold;
    float temperature;
    int decisionIntervalFrames;
    int reactionDelayFrames;
    float landingErrorPx;
    bool modelDecidesJump;
    float modelJumpThreshold;
    float jumpAfterSetProbability;
    ActionWeights actionWeights;
    bool legacy;
    // [Bot Easy] Lỗi thực hiện, mặc định 0/false = không đổi gì cho các profile cũ.
    float missProb = 0.0f;      // mỗi lần bóng đổi người chạm: xác suất lần này "đỡ hụt" (không bấm dù bóng trong vùng)
    float spikeNetProb = 0.0f;  // xác suất một lần đập bị hỏng: chọn cú không vào sân (đâm lưới / ra ngoài) hoặc đập trượt
    bool noJump = false;        // không bao giờ nhảy (không có Set -> Jump -> Spike)
    float slowPhaseProb = 0.0f; // mỗi ~1 giây rút thăm: xác suất rơi vào pha di chuyển chậm
    float slowFactor = 1.0f;    // trong pha chậm chỉ giữ phím di chuyển ở tỉ lệ frame này (0.5 = chạy nửa tốc độ)
    // Mỗi lần bóng đổi người chạm: xác suất lần này ĐẬP thay cho Bump/Set (cú đập hợp lệ của bot luật, chờ
    // bóng vào tầm đập nếu đứng yên bóng vẫn sẽ vào tầm). Cho bot học từ bot luật (gần như chỉ Bump) có cú đập.
    float spikeInsteadProb = 0.0f;
};

inline constexpr BotProfile profiles[] = {
    {"rookie_balanced", 0.55f, 5.0f, 3, 9, 70.0f, false, 0.30f, 0.10f, {1.0f, 1.0f, 1.0f}, false},
    {"normal_balanced", 0.44f, 4.0f, 2, 5, 60.0f, true, 0.50f, 0.0f, {1.0f, 1.0f, 1.0f}, false},
    {"advanced_balanced", 0.36f, 3.5f, 1, 2, 5.0f, true, 0.40f, 0.0f, {1.0f, 1.0f, 1.0f}, false},
    {"advanced_aggressive", 0.36f, 3.5f, 1, 2, 5.0f, true, 0.40f, 0.0f, {0.75f, 1.10f, 1.35f}, false},
    {"advanced_defensive", 0.36f, 3.5f, 1, 2, 5.0f, true, 0.40f, 0.0f, {1.50f, 1.30f, 0.75f}, false},
    {"expert_original", 0.30f, 3.0f, 1, 0, 0.0f, true, 0.30f, 0.314f, {1.0f, 1.0f, 1.0f}, true},
    // Bot Easy (model easy_bc_v1): phản xạ như bot gốc, nhưng có lỗi thực hiện - đỡ hụt 20% lần chạm, 35% cú đập
    // hỏng (đâm lưới/ra ngoài/trượt), không nhảy, 40% thời gian chạy ở 50% tốc độ. Chỉnh 14/12/2026 bằng đo
    // 50 trận vs bot luật (seed 4200000): 30,8% điểm. Thử: thêm độ trễ/lệch kiểu rookie thì rơi xuống 7-15%.
    // 15/12/2026: đỡ hụt 20% -> 50% để Easy vẫn yếu hơn Medium mới (Medium bị làm yếu, xem dưới). 300 người
    // chơi giả lập x 2 trận: Easy 30,8% -> 19,1% điểm (Medium mới 28,0%).
    {"easy_weak", 0.30f, 3.0f, 1, 0, 0.0f, false, 0.30f, 0.0f, {1.0f, 1.0f, 1.0f}, false,
     0.50f, 0.35f, true, 0.40f, 0.50f, 0.25f},  // spikeInsteadProb 0.25 -> ~14% lượt kết thúc bằng cú đập
    // Bot Medium (model medium_bc_v1_w10): phòng thủ kém bot luật một chút (trễ 2 frame, lệch điểm rơi ±25 px,
    // 20% thời gian chạy 70% tốc độ), ít Set (trọng số 0.5) và chỉ 20% cú Set nhảy đập -> phần lớn lượt
    // cầm bóng kết thúc bằng Spike/Bump. Đo 14/12/2026, 50 trận vs bot luật: chuỗi Set-Jump-Spike 19,8%
    // lượt cầm bóng, cú cuối Spike 87% / Bump 13%; phòng thủ vs Hard sân trái 96,8% (bot luật/Hard 99,9%).
    // 15/12/2026: thêm đỡ hụt 30% để Medium chỉ thắng bot luật ~100/240 trận (trước: 240/240). Đo 3 bộ seed
    // x 240 trận (9600000 / 9700000 / 9800000): thắng 99 / 104 / 95. Người chơi giả lập: 52,2% -> 28,0% điểm.
    {"medium", 0.30f, 3.0f, 1, 2, 25.0f, false, 0.30f, 0.20f, {1.5f, 0.5f, 1.5f}, false,
     0.30f, 0.0f, false, 0.20f, 0.70f},
};

inline const BotProfile* Find(const char* id)
{
    if (!id) return nullptr;
    for (const auto& profile : profiles)
        if (std::strcmp(profile.id, id) == 0) return &profile;
    return nullptr;
}

inline bool IsValid(const BotProfile& p)
{
    return p.id && *p.id && p.actThreshold >= 0.0f && p.actThreshold <= 1.0f &&
           std::isfinite(p.temperature) && p.temperature > 0.0f && p.decisionIntervalFrames > 0 && p.reactionDelayFrames >= 0 &&
           std::isfinite(p.landingErrorPx) && p.landingErrorPx >= 0.0f && p.modelJumpThreshold >= 0.0f && p.modelJumpThreshold <= 1.0f &&
           p.jumpAfterSetProbability >= 0.0f && p.jumpAfterSetProbability <= 1.0f &&
           std::isfinite(p.actionWeights.bump) && std::isfinite(p.actionWeights.set) &&
           std::isfinite(p.actionWeights.spike) && p.actionWeights.bump > 0.0f &&
           p.actionWeights.set > 0.0f && p.actionWeights.spike > 0.0f &&
           p.missProb >= 0.0f && p.missProb <= 1.0f && p.spikeNetProb >= 0.0f && p.spikeNetProb <= 1.0f &&
           p.slowPhaseProb >= 0.0f && p.slowPhaseProb <= 1.0f && p.slowFactor > 0.0f && p.slowFactor <= 1.0f &&
           p.spikeInsteadProb >= 0.0f && p.spikeInsteadProb <= 1.0f;
}
} // namespace BotProfiles
