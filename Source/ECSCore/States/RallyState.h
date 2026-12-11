#pragma once
#include <cstdint>

#include "ActionState.h"


struct RallyState
{
    Entity lastTouch = GameConfig::NONE;

    uint8_t touchCount = 0;

    // [AI] Chỉ để AI đọc, không tham gia luật chơi.
    // contactSerial: số thứ tự cú chạm, giữ qua reset pha bóng (AI dùng để biết có cú chạm mới).
    // lastTouchKind: loại cú chạm gần nhất (Set / Bump / Spike...), feature của model.
    uint64_t contactSerial    = 0;
    ActionState lastTouchKind = ActionState::None;

    void Reset() { const auto serial = contactSerial; *this = RallyState{}; contactSerial = serial; }
};
