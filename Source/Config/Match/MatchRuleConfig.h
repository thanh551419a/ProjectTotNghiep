#pragma once
namespace MatchRuleConfig
{
    constexpr int MAX_TOUCH_PER_TEAM      = 3;
    constexpr int MAX_TOUCH_PER_CHARACTER = 1;

    constexpr int SCORE_TO_WIN = 15;
    constexpr bool ENABLE_BOT          = true;
    constexpr bool ENABLE_DOUBLE_TOUCH = true;
    constexpr bool ENABLE_NET_FAULT    = true;

    // ===== [AI] cấu hình bot ML (giữ từ bản Axmol cũ) =====
    // DAGGER_SESSION: buổi thu dữ liệu người giành quyền. Chơi bình thường để false.
    constexpr bool DAGGER_SESSION    = false;
    // Bot-vs-bot cố định lúc build (MatchRunner đặt lúc chạy qua RunMode).
    constexpr bool ENABLE_BOT_VS_BOT = DAGGER_SESSION;
    // Nhân vật dùng model ML: -1 tắt model (cả hai bên luật), 0 = PLAYER, 3 = OPPONENT_1.
    constexpr int ML_AGENT_ENTITY    = 3;
    // Số frame đệm trước khi trả quyền cho bot sau khi người thôi bấm (DAgger).
    constexpr int TAKEOVER_GRACE_FRAMES = 20;
}  // namespace MatchRuleConfig
