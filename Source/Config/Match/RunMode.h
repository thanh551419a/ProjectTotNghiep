#pragma once

#include "DatasetLogConfig.h"
#include "MatchRuleConfig.h"
#include "../../AI/BotProfile.h"
#include "../../AI/BotProfileFile.h"

#include <cstdlib>
#include <cstdio>
#include <string>

// CHẾ ĐỘ CHẠY, đọc lúc chạy thay vì hằng số lúc biên dịch.
//
// Vì sao: trước đây đổi giữa "người vs bot" và "bot vs bot" phải sửa MatchRuleConfig rồi build lại,
// và cái exe đang chơi bị đổi theo. Giờ:
//   - MyGame.exe dùng GIÁ TRỊ MẶC ĐỊNH dưới đây = đúng các hằng số trong MatchRuleConfig /
//     DatasetLogConfig, nên chơi y như cũ (mặc định: người vs bot ML).
//   - MatchRunner.exe (Headless/MatchRunner.cpp, chạy không cửa sổ) ghi đè các trường này
//     theo tham số dòng lệnh TRƯỚC khi tạo bất kỳ hệ thống nào.
//
// Không có luật chơi nào ở đây - chỉ là ai điều khiển nhân vật nào và ghi log ra sao.

// [Replay] Nguồn ý định đọc từ file (Headless/ReplayRunner). Khi RunModeData::replay khác null, mọi
// AIInputSystem ghi đúng ý định nguồn trả về cho nhân vật của nó (cùng chỗ, cùng bước 3 của tick như
// PlayerInputSystem/AIInputSystem). IntentFor trả false = frame này nhân vật không bấm gì.
// Game và MatchRunner không đặt trường này nên chạy y như cũ.
struct ReplayIntentSource
{
    virtual ~ReplayIntentSource() = default;
    virtual bool IntentFor(int entity, float& moveX, int& finalIntent) = 0;
    // true = lúc ghi, bên này là BOT: vẫn cho bot tự quyết như thường rồi mới ghi đè bằng ý định trong
    // file. Bắt buộc, vì bot luật rút std::rand - chính bộ random của core (thời gian chờ sau điểm,
    // slow-mo, đỡ vỡ) - nên bỏ qua bot là chuỗi random của core lệch đi. false = người chơi: chỉ lấy từ file.
    virtual bool ShadowBot(int /*entity*/) const { return false; }
    // Ý định bot tự quyết ở chế độ ShadowBot, trước khi bị ghi đè: khác file = dấu hiệu mô phỏng đã lệch.
    virtual void OnBotDecided(int /*entity*/, float /*moveX*/, int /*finalIntent*/) {}
};

struct RunModeData
{
    ReplayIntentSource* replay = nullptr;
    const BotProfiles::BotProfile* botProfile = nullptr; // nullptr = policy legacy
    // [Đánh giá người chơi] NGƯỜI CHƠI GIẢ LẬP ở sân trái (chỉ MatchRunner): profile kỹ năng riêng
    // (--left-profile-file) và có dùng chuyên gia ghi điểm làm "đầu óc" hay không (--left-expert).
    const BotProfiles::BotProfile* leftProfile = nullptr;
    bool leftExpert = false;
    bool expertOriginal = false; // chỉ true khi chọn profile bất biến một cách tường minh
    bool botVsBot      = MatchRuleConfig::ENABLE_BOT_VS_BOT;  // sân trái do bot luật điều khiển
    bool dagger        = MatchRuleConfig::DAGGER_SESSION;     // người giành quyền sân phải bằng phím Player 2
    int mlAgentEntity  = MatchRuleConfig::ML_AGENT_ENTITY;    // nhân vật dùng model: -1 tắt, 0 trái, 3 phải
    // [Train] Sân trái cũng do model điều khiển (đối thủ mạnh hơn bot luật): 0 = PLAYER, -1 tắt.
    // Dùng model RIÊNG leftModelFile (.bin), thường là model tốt nhất vòng trước. Không có lượt chuyên gia.
    int mlLeftEntity   = -1;
    std::string leftModelFile;
    unsigned int seed  = 20261010u;                           // seed rút thăm của bot ML (AIInputSystem)
    // Tăng mỗi khi bắt đầu trận mới với seed mới (MatchRunner): mọi bộ random của AI gieo lại theo seed,
    // nên một trận chạy lại riêng lẻ vẫn ra đúng log cũ. Game thường để 0 (gieo một lần như trước).
    unsigned long long seedEpoch = 0;
    const char* playerId   = DatasetLogConfig::PLAYER_ID;     // ID ghi vào log, cột p_player_id
    const char* opponentId = DatasetLogConfig::OPPONENT_ID;   // cột o_player_id

    // Chuyên gia ghi điểm (AIInputSystem::ExpertDecide). Xác suất mỗi lượt cầm bóng của bot ML
    // được giao cho chuyên gia. 0 = tắt (MyGame luôn 0); MatchRunner đặt qua --expert-prob.
    float expertProb = 0.0f;
    // Đa dạng cách ghi điểm của chuyên gia: tỉ lệ cú Set xong KHÔNG nhảy (đập từ mặt đất), và có rút thăm
    // giữa các cú đập chắc ăn hay không. MatchRunner: --expert-ground-after-set P, --expert-varied 0|1.
    float expertGroundAfterSet = 0.25f;
    bool expertVaried          = true;
    // [Bot Medium] Chuyên gia "nới": cú đập chọn ngẫu nhiên ĐỀU trong các cú qua lưới + rơi trong sân
    // (không xét đối thủ có đỡ kịp không), không đập ngay khi có khoảng dư, không ưu tiên SpikeStrong
    // trên không - luôn Set -> Jump -> Spike. MatchRunner: --expert-style relaxed. Mặc định tắt = như trước.
    bool expertRelaxed         = false;
    // Tỉ lệ lượt cầm bóng chuyên gia "đập nhanh": quả đầu vào vùng detect là đập luôn (nếu có cú qua lưới,
    // vào sân), không Set. MatchRunner: --expert-quick-spike P. Mặc định 0 = như trước.
    float expertQuickSpike     = 0.0f;
    // Trên không chuyên gia ưu tiên SpikeStrong nếu rơi chắc trong sân (SpikeMedium trên không gần như
    // không ghi điểm). MatchRunner: --expert-air-strong 0|1. Mặc định tắt = như trước.
    bool expertAirStrong       = false;
    // Chuyên gia chỉ Set quả đầu khi đứng cách lưới >= ngần này px (chờ bóng đi sâu); 0 = như trước.
    // MatchRunner: --expert-set-min-dist D.
    float expertSetMinDist     = 0.0f;
    // Bot ML chỉ nhảy sau cú Set đứng cách lưới >= jumpFarDist px, với xác suất jumpFarProb (thay cho
    // jumpAfterSetProb). 0 = tắt, như trước. MatchRunner: --jump-far-dist D --jump-far-prob P.
    float jumpFarDist          = 0.0f;
    // Model quyết có nhảy sau Set (P(Jump) > modelJumpThreshold ở một frame nào đó), vật lý chọn frame nhảy;
    // thay cho rút thăm jumpAfterSetProb. MatchRunner: --model-decides-jump 0|1 --model-jump-threshold T.
    // Mặc định BẬT từ 23/10/2026 (game chính dùng model v10 vòng 2); tắt bằng --model-decides-jump 0.
    // File model .bin đọc lúc chạy; rỗng thì dùng header. SPIKE_MODEL_FILE được ưu tiên hơn.
    std::string modelFile;
    bool modelDecidesJump      = true;
    float modelJumpThreshold   = 0.3f;
    // Quy ước chuyên gia theo khoảng cách tới lưới lúc Set (px): xa thì Set -> Jump -> Spike, gần thì đập
    // nhanh (expertQuickSpike) hoặc Set -> đập từ đất. 0 = tắt. MatchRunner: --expert-far-dist D.
    float expertFarDist        = 0.0f;
    float jumpFarProb          = 0.0f;
    float jumpNearProb         = 0.0f;  // xác suất nhảy sau cú Set GẦN lưới khi jumpFarDist > 0
    // Đập nhanh chỉ khi khoảng dư (đối thủ chạy tới điểm rơi) > ngưỡng này; -1e8 = mọi cú vào sân.
    // MatchRunner: --expert-quick-min-margin M.
    float expertQuickMinMargin = -1e8f;
    // [Train core mới] Chiêu mới cho lượt chuyên gia, rút thăm MỘT chiến thuật mỗi lượt cầm bóng (tổng <= 1):
    //  expertPlace    : đánh điểm rơi - chọn trước vùng (sát lưới / giữa sân / cuối sân), chỉ đập cú rơi đúng vùng,
    //                   trên không được chờ tối đa expertPlaceMaxWait frame cho tới khi có cú như vậy.
    //  expertOneTouch : đập một chạm - quả đầu không Set mà nhảy đập thẳng quả đối phương đánh sang.
    //  expertBumpOver : đẩy bóng qua lưới bằng Bump (sân phải: GetBotClearBump) khi bóng chắc rơi trong sân.
    // MatchRunner: --expert-place P --expert-one-touch P --expert-bump-over P --expert-place-wait N.
    float expertPlace       = 0.0f;
    float expertOneTouch    = 0.0f;
    float expertBumpOver    = 0.0f;
    int expertPlaceMaxWait  = 3;
    // ĐẬP NGAY QUẢ ĐẦU cho bot model (không phải chuyên gia): xác suất mỗi lượt cầm bóng bot không Set
    // quả đối phương đánh sang mà chờ bóng vào tầm rồi đập luôn từ mặt đất; lực J/K/L vẫn do model chọn.
    // Chỉ chờ khi đứng yên cũng chạm được bóng, không thì chơi như thường. -1 = chưa đặt: MyGame dùng
    // GAME_ML_QUICK_SPIKE (MainScene), MatchRunner dùng 0. Ghi đè: SPIKE_ML_QUICK_SPIKE / --ml-quick-spike P.
    float mlQuickSpike      = -1.0f;
    // Lượt đập ngay được nhảy đập quả đầu trên không (khi kịp) thay vì chỉ đập từ mặt đất. --ml-quick-air 0|1.
    bool mlQuickAir         = true;
    // Lượt đập ngay được đập quả đầu từ mặt đất. Mặc định TẮT: từ đất gần như chỉ cú K vào sân, rơi sâu, ghi điểm
    // 0-1% và kéo % điểm thắng trước model v1 từ 92,6% xuống ~80% (đo 40 trận, 11/12/2026). --ml-quick-ground 0|1.
    bool mlQuickGround      = false;
    // Frame hiện tại sân bot ML có đang do chuyên gia điều khiển không - AIInputSystem ghi,
    // DatasetLogger đọc để ghi o_controller = Expert (3).
    bool expertNow = false;

    // Luật nhảy của bot ML (AIInputSystem, ADR-012 repo AI). Mặc định = cách bắt chước người chơi:
    // sau cú Set của mình nhảy với xác suất 31,4%, model không tự đề xuất Jump.
    // MatchRunner đổi được qua --jump-after-set P và --model-may-jump 0|1 để đo đối chứng.
    float jumpAfterSetProb = 0.314f;
    bool modelMayJump      = false;
    // Luật chặn cú đập của bot ML: true = kiểm tra qua lưới + cách vạch cuối một bước bay (đã sửa 21/10),
    // false = cách cũ. MatchRunner: --safe-spike-mask 0|1 để đo đối chứng.
    bool safeSpikeMask     = true;
    // Cú đập do LUẬT GỐC chọn (PickAttackIntent) cho bot ML cũng dùng phép kiểm tra đã sửa. Bot luật không đổi.
    // MatchRunner: --safe-rule-attack 0|1.
    bool safeRuleAttack    = true;

    // Thư mục con trong Logs/ để ghi dataset. Xem bot-vs-bot có cửa sổ thì ghi riêng, không trộn
    // vào Logs/v1 (dữ liệu người chơi).
    const char* logSubdir = DatasetLogConfig::SUBDIR;
};

namespace RunMode
{
// Đọc biến môi trường MỘT LẦN lúc khởi động, để mở MyGame ở chế độ khác mà không sửa code / build lại
// (run_botvsbot.bat). Không đặt biến nào thì giữ nguyên mặc định = game như cũ (người vs bot ML).
//   SPIKE_BOT_VS_BOT=1        sân trái là bot luật, xem hai bot đánh nhau; log vào Logs/auto/xem_truc_tiep
//   SPIKE_JUMP_AFTER_SET=1.0  xác suất bot ML nhảy sau cú Set của mình (mặc định 0,314)
//   SPIKE_MODEL_DECIDES_JUMP=0  tắt "model tự quyết nhảy" (mặc định bật), quay về rút thăm 31,4%
// Áp vector độ khó từ file. File hỏng thì trả về false và giữ nguyên `data`.
inline bool UseProfileFile(RunModeData& data, const std::string& path)
{
    static BotProfiles::BotProfile custom;
    std::string error;
    if (!BotProfiles::LoadProfileFile(path, custom, error))
    {
        std::fprintf(stderr, "Bot profile file %s: %s\n", path.c_str(), error.c_str());
        return false;
    }
    data.botProfile = &custom;
    std::fprintf(stderr, "Bot profile: file %s\n", path.c_str());
    return true;
}

inline RunModeData FromEnvironment()
{
    RunModeData data;
#pragma warning(suppress : 4996)
    const char* profileName = std::getenv("SPIKE_BOT_PROFILE");
    if (profileName && *profileName)
    {
        const auto* profile = BotProfiles::Find(profileName);
        if (!profile || !BotProfiles::IsValid(*profile))
        {
            std::fprintf(stderr, "Invalid SPIKE_BOT_PROFILE: %s\n", profileName);
            std::abort();
        }
        // Expert đi qua chính đường legacy, không tiêu thụ thêm RNG.
        if (!profile->legacy) data.botProfile = profile;
        else data.expertOriginal = true;
        std::fprintf(stderr, "Bot profile: %s\n", profile->id);
    }
    else
    {
#pragma warning(suppress : 4996)
        const char* file = std::getenv("SPIKE_BOT_PROFILE_FILE");
        if (!file || !*file)
            std::fprintf(stderr, "Bot profile: legacy (default)\n");
        else if (!UseProfileFile(data, file))
            std::abort();
    }
#pragma warning(suppress : 4996)
    const char* botVsBot = std::getenv("SPIKE_BOT_VS_BOT");
    if (botVsBot && botVsBot[0] == '1')
    {
        data.botVsBot   = true;
        data.playerId   = "BOTRULE";
        data.opponentId = "BOT";
        data.logSubdir  = "auto/xem_truc_tiep";
    }
#pragma warning(suppress : 4996)
    const char* quick = std::getenv("SPIKE_ML_QUICK_SPIKE");
    if (quick && quick[0] != '\0')
        data.mlQuickSpike = static_cast<float>(std::atof(quick));
#pragma warning(suppress : 4996)
    const char* jump = std::getenv("SPIKE_JUMP_AFTER_SET");
    if (jump && jump[0] != '\0')
        data.jumpAfterSetProb = static_cast<float>(std::atof(jump));
#pragma warning(suppress : 4996)
    const char* decides = std::getenv("SPIKE_MODEL_DECIDES_JUMP");
    if (decides && decides[0] != '\0')
        data.modelDecidesJump = decides[0] == '1';
    if (data.expertOriginal)
    {
        data.modelDecidesJump = true;
        data.modelJumpThreshold = 0.3f;
        data.modelMayJump = false;
        data.safeSpikeMask = true;
        data.safeRuleAttack = true;
        data.jumpFarDist = 0.0f;
    }
    return data;
}

// Một thể hiện duy nhất cho cả chương trình (inline + static cục bộ, C++17).
inline RunModeData& Get()
{
    static RunModeData data = FromEnvironment();
    return data;
}
}  // namespace RunMode
