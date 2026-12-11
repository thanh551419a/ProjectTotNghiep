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
};

inline constexpr BotProfile profiles[] = {
    {"rookie_balanced", 0.55f, 5.0f, 3, 9, 70.0f, false, 0.30f, 0.10f, {1.0f, 1.0f, 1.0f}, false},
    {"normal_balanced", 0.44f, 4.0f, 2, 5, 60.0f, true, 0.50f, 0.0f, {1.0f, 1.0f, 1.0f}, false},
    {"advanced_balanced", 0.36f, 3.5f, 1, 2, 5.0f, true, 0.40f, 0.0f, {1.0f, 1.0f, 1.0f}, false},
    {"advanced_aggressive", 0.36f, 3.5f, 1, 2, 5.0f, true, 0.40f, 0.0f, {0.75f, 1.10f, 1.35f}, false},
    {"advanced_defensive", 0.36f, 3.5f, 1, 2, 5.0f, true, 0.40f, 0.0f, {1.50f, 1.30f, 0.75f}, false},
    {"expert_original", 0.30f, 3.0f, 1, 0, 0.0f, true, 0.30f, 0.314f, {1.0f, 1.0f, 1.0f}, true},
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
           p.actionWeights.set > 0.0f && p.actionWeights.spike > 0.0f;
}
} // namespace BotProfiles
