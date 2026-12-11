#pragma once

#include "BotProfile.h"
#include <algorithm>

namespace BotProfiles
{
// Lịch phản ứng được cập nhật theo tick mô phỏng, kể cả khi nhân vật đang cooldown.
// Mỗi eventId phải đại diện cho một cú chạm; touchCount riêng không đủ vì có thể reset.
class ProfileTiming
{
public:
    void Reset()
    {
        initialized_ = false;
        eventId_ = 0;
        delay_ = 0;
        interval_ = 0;
        accumulatedMs_ = 0.0f;
    }

    // Chuyển delta thực sang tick 60 Hz; không thay đổi timestep vật lý legacy.
    bool Advance(const BotProfile& profile, unsigned long long eventId, bool active, float deltaMs)
    {
        if (!active)
        {
            Reset();
            return false;
        }
        if (!std::isfinite(deltaMs) || deltaMs <= 0.0f) return false;
        constexpr float tickMs = 1000.0f / 60.0f;
        // Tránh vòng lặp vô hạn nếu ứng dụng nhận delta bất thường khi bị treo.
        accumulatedMs_ += std::min(deltaMs, 1000.0f);
        bool decision = false;
        while (accumulatedMs_ >= tickMs)
        {
            accumulatedMs_ -= tickMs;
            decision = Tick(profile, eventId, true) || decision;
        }
        return decision;
    }

    bool Tick(const BotProfile& profile, unsigned long long eventId, bool active)
    {
        if (!active)
        {
            Reset();
            return false;
        }
        if (!initialized_ || eventId != eventId_)
        {
            initialized_ = true;
            eventId_ = eventId;
            delay_ = profile.reactionDelayFrames;
            interval_ = 0;
        }
        if (delay_ > 0)
        {
            --delay_;
            return false;
        }
        if (interval_ > 0)
        {
            --interval_;
            return false;
        }
        interval_ = profile.decisionIntervalFrames - 1;
        return true;
    }

private:
    bool initialized_ = false;
    unsigned long long eventId_ = 0;
    int delay_ = 0;
    int interval_ = 0;
    float accumulatedMs_ = 0.0f;
};
} // namespace BotProfiles
