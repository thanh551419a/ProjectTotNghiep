#pragma once

#include "../ECSCore/IntentStorage/IntentStorage.h"
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#include "../Config/Match/MatchEntityConfig.h"
#include "../Config/Match/MatchRuleConfig.h"
#include "../Config/Match/BigRect.h"
#include "../Config/Match/MatchObjectConfig.h"
#include "Trajectory/TrajectoryMath.h"
#include "../System/TrajectoryTestConfig.h"
#include "../AI/ProfileTiming.h"
#include <random>
#include <memory>
#include <string>

class AIInputSystem
{
public:
    // self = nhân vật mà hệ thống này điều khiển. Mọi luật bên dưới được lật theo phía sân
    // của nhân vật đó, nên dùng được cho cả OPPONENT_1 (phải) và PLAYER (trái, chế độ bot-vs-bot).
    AIInputSystem(IntentStorage* intentStorage, ComponentStorage* componentStorage,
                  GameConfig::Entity self = GameConfig::OPPONENT_1);

    void update(float deltaMs = 1000.0f / 60.0f);
    // Core mới (SimulationRuntime::Reset) gọi khi bắt đầu trận mới: xoá trạng thái theo lượt bóng.
    void Reset();
    static bool RunModelGoldenTest();

private:
    // Bot tự quyết ý định của frame này (toàn bộ logic luật + model). update() gọi hàm này, hoặc ở chế độ
    // [Replay] thì gọi rồi ghi đè bằng ý định trong file (RunModeData::replay).
    void Decide(float deltaMs);

    // ============================================================
    // XU HƯỚNG CỦA BÓNG (dùng cho phase PHÒNG THỦ)
    // ============================================================
    enum class BallTrend
    {
        TowardPlayerOrBlocked,  // case 1: landingX bên sân Player, HOẶC bị lưới chặn -> chưa phải bóng của AI
        TowardBotCourt,         // case 2: landingX trong sân AI, quỹ đạo qua lưới sạch -> phải phòng thủ
        GoingOutOfBounds        // case 3: landingX bên sân AI nhưng ra ngoài biên -> kệ, khỏi đuổi theo
    };

    // Cấu hình 1 phương án tấn công (Light / Medium / Strong), y hệt thông số
    // dùng trong UpdateTrajectoryFromIntent.cpp để mô phỏng đúng kết quả thật.
    // [Core mới] Một phương án đập = intent + ActionState. Quỹ đạo không còn là hằng số
    // (a, v0, boost) mà tính từ ma trận khoảng cách/góc + chỉ số Attack, y hệt TryHitSpike
    // trong UpdateTrajectoryFromIntent.cpp (xem BuildAttackTrajectory).
    struct AttackOption
    {
        FinalIntent intent;
        ActionState action;
    };

private:
    IntentStorage* _intentStorage       = nullptr;
    ComponentStorage* _componentStorage = nullptr;
    BotProfiles::ProfileTiming _profileTiming;
    std::mt19937 _profileRng;
    uint64_t _profileContactSerial = 0;
    bool _profileContactSeen = false;
    float _profileLandingError = 0.0f;
    float _profileTargetX = 0.0f;
    // [Bot Easy] Lỗi thực hiện của profile (missProb, spikeNetProb, slowPhase...), rút thăm theo _profileRng.
    bool _profileMissThis = false;      // lần chạm hiện tại: đỡ hụt
    bool _profileSpikeFailThis = false; // lần chạm hiện tại: cú đập hỏng
    bool _profileSpikeInsteadThis = false; // lần chạm hiện tại: đập thay cho Bump/Set
    int _profileSlowFrames = 0;         // đếm frame tới lần rút thăm pha chậm tiếp theo
    bool _profileSlowPhase = false;
    float _profileSlowAccum = 0.0f;
    // Áp các lỗi thực hiện lên intent cuối của frame (chỉ khi có profile).
    void ApplyProfileFaults(const BotProfiles::BotProfile& profile, CharacterIntent& intent, PositionComponent* ballPos);

    // ---------------- cấu hình theo phía sân (tính một lần trong constructor) ----------------
    GameConfig::Entity _self = GameConfig::OPPONENT_1;
    bool _onLeft        = false;  // nhân vật đứng sân trái hay phải
    Team _myTeam        = Team::RIGHT;
    float _readyX       = 0.0f;   // vị trí thủ thế giữa sân mình
    int _attackDirection = -1;    // hướng đánh, y hệt "direction = (index < 3) ? 1 : -1"
    float _myOuterLineX = 0.0f;   // vạch biên 9m phía sân mình
    float _oppOuterLineX = 0.0f;  // vạch biên 9m phía sân đối phương

    // Cú CHẠM BÓNG gần nhất mà chính nhân vật này thực hiện trong lượt hiện tại.
    // RallyState chỉ lưu lastTouch (ai chạm) và touchCount (mấy lần), KHÔNG lưu loại cú,
    // nên phải tự theo dõi. Đặt lại về None ngay khi người khác chạm bóng.
    FinalIntent _lastOwnContact = FinalIntent::None;

    // [Train] Nhân vật này do model điều khiển (sân phải mlAgentEntity, hoặc sân trái mlLeftEntity).
    bool IsMlAgent() const;
    // Model riêng của sân trái (RunMode::leftModelFile), nạp lần đầu dùng. Null = model chung.
    std::shared_ptr<class ModelFile> _ownModel;
    std::string _ownModelPath;

    // ---------------- NHẢY ĐẬP SAU CÚ SET CỦA MÌNH (xem ADR-012) ----------------
    // Model quyết định CÓ đánh và đánh CÚ GÌ; còn LÚC NÀO nhảy thì do vật lý, vì model
    // học từng frame không học được thời điểm của một hành động hiếm và ngẫu nhiên.
    bool _jumpDrawnForSet = false;  // đã rút thăm "có nhảy đập không" cho cú Set này chưa
    bool _jumpPlanned     = false;  // kết quả rút thăm: sẽ nhảy đập
    bool _airSpikePending = false;  // đã nhảy theo kế hoạch, chờ bóng vào vùng để đập
    int _framesSinceJump  = 0;

    // ---------------- CHUYÊN GIA GHI ĐIỂM (vòng tự học, hướng B - ADR-015 repo AI) ----------------
    // Ở chế độ MatchRunner, mỗi LƯỢT CẦM BÓNG của bot ML được giao cho chuyên gia với xác suất
    // RunMode::Get().expertProb. Lượt đó chuyên gia quyết định hành động thay model; log ghi
    // controller = Expert để phía AI học theo (giống DAgger, người giành quyền thay bằng chuyên gia).
    // expertProb = 0 (mặc định, MyGame) thì không bao giờ kích hoạt.
    bool _expertThisPossession = false;
    int _expertPossessionKey   = -100;
    bool _expertQuickThisPossession = false;  // lượt này chuyên gia đập nhanh (đập ngay quả đầu)
    bool _expertSetSeen        = false;  // đã rút thăm "Set xong có nhảy không" cho cú Set hiện tại chưa
    bool _expertGroundThisSet  = false;
    // [Train core mới] Chiến thuật chuyên gia của lượt cầm bóng (xem RunMode::expertPlace...).
    enum class ExpertTactic : int { Normal = 0, Place, OneTouch, BumpOver };
    ExpertTactic _expertTactic = ExpertTactic::Normal;
    int _placeZone             = 0;  // 0 sát lưới, 1 giữa sân, 2 cuối sân
    int _placeWait             = 0;  // số frame đã chờ trên không để có cú rơi đúng vùng  // cú Set này đập từ mặt đất thay vì nhảy
    // Đập ngay quả đầu (RunMode::mlQuickSpike): rút thăm một lần mỗi khi đối thủ chạm bóng.
    int _quickPossessionKey    = -1;
    bool _quickThisPossession  = false;

    // Lượt cầm bóng mới thì rút thăm có giao cho chuyên gia không. Trả về: lượt này chuyên gia điều khiển.
    bool UpdateExpertPossession(const RallyState* rally, const BallGamePlayState* ball, const MatchState* match);

    // Hành động chuyên gia chọn ở frame này. `ruleIntent` = quyết định của luật gốc (giữ khi không có gì hơn).
    FinalIntent ExpertDecide(FinalIntent ruleIntent, const RallyState* rally, const BallGamePlayState* ball,
                             PositionComponent* ballPos, PositionComponent* selfPos);

    // Cú đập tốt nhất: trong các cú rơi TRONG sân đối phương, cú có "khoảng dư" lớn nhất =
    // khoảng cách đối thủ -> điểm rơi - quãng đường đối thủ chạy được trong lúc bóng bay - tầm với.
    // Khoảng dư > 0: đối thủ không kịp đón. Không cú nào rơi trong sân thì dùng PickAttackIntent.
    // varied = true (chuyên gia): rút thăm giữa các cú có khoảng dư > 0 thay vì luôn lấy cú tốt nhất.
    FinalIntent BestSpike(PositionComponent* ballPos, float* marginOut, bool varied = false) const;

    // Mô phỏng một cú đập: điểm rơi và số frame bóng bay tới lúc chạm đất (không đổi state thật).
    // stepOut (nếu có) = quãng bóng đi mỗi frame theo trục x.
    void SimulateAttack(const AttackOption& option, PositionComponent* ballPos, float& landingX, int& frames,
                        float* stepOut = nullptr) const;

    // ---------------- chỉ dùng ở chế độ bot-vs-bot ----------------
    // Lệch nhẹ khỏi điểm rơi, đổi mỗi lần bóng được chạm. Xem ChaseOffset() trong .cpp.
    float _chaseOffset               = 0.0f;
    GameConfig::Entity _lastSeenTouch = GameConfig::NONE;

    // Trả về độ lệch cho lần đón bóng hiện tại, đổi số mới khi bóng vừa được ai đó chạm.
    float ChaseOffset(const RallyState* rallyState);

    // Điểm rơi này có nằm trong sân MÌNH không (để biết bóng có phải của mình).
    bool LandsOnMySide(float landingX) const;

    // Điểm rơi này có nằm TRONG sân đối phương không (để chọn cú đánh hợp lệ).
    bool LandsInsideOpponentCourt(float landingX) const;

    // ---------------- PHÒNG THỦ ----------------

    // Bóng có bay qua khỏi lưới một cách "sạch" (cao hơn mép trên của lưới tại
    // vị trí lưới) hay không, dựa trên đúng quỹ đạo parabol hiện tại của bóng.
    bool CrossesNetCleanly(BallTrajectoryComponent* ballTrajectory, PositionComponent* ballPos) const;

    // Phân loại xu hướng bay của bóng thành 1 trong 3 nhóm ở trên.
    BallTrend ClassifyBallTrend(BallGamePlayState* ballGameplayState,
                                BallTrajectoryComponent* ballTrajectory,
                                PositionComponent* ballPos) const;

    // ---------------- TẤN CÔNG ----------------

    // Đội mình đã dùng hết số chạm cho phép chưa.
    //
    // touchLimit = 1 cho bot luật (hành vi gốc: AI chỉ 1 chạm mỗi lượt nhận bóng).
    // Khi model AI điều khiển thì dùng MAX_TOUCH_PER_TEAM, bằng đúng quyền của người chơi -
    // nếu không thì bot không bao giờ có lượt chạm thứ hai để mà Set hay Jump, và model học
    // được hai hành động đó cũng vô dụng (đo được: Set/Jump F1 = 1.00 offline nhưng 0 lần
    // dùng trong 5 trận đấu với người).
    bool HasUsedItsTouch(const RallyState* rallyState, int touchLimit) const;

    // Dự đoán landingX nếu AI thực hiện phương án tấn công này, dùng công thức
    // y hệt UpdateNewTrajectory nhưng KHÔNG làm thay đổi state thật (chỉ mô phỏng).
    float PredictAttackLandingX(const AttackOption& option, PositionComponent* ballPos) const;

    // [Core mới] Dựng quỹ đạo cú đập nếu nhân vật đứng ở (selfX, selfY) và bóng ở ballPos.
    // Chép đúng TryHitSpike: vai bị lưới chắn -> false; ngoài quạt ma trận -> false;
    // quỹ đạo không qua được mép lưới -> false.
    bool BuildAttackTrajectory(const AttackOption& option, float selfX, float selfY, const SimMath::Vec2& ballPos,
                               BallTrajectoryComponent& out) const;

    // [Core mới] Nhân vật ở (selfX, selfY) có ĐẬP chạm được bóng ở (ballX, ballY) không:
    // bóng trong quạt đập (khoảng cách/góc của ma trận) và vai không bị lưới chắn.
    bool SpikeContactAt(float selfX, float selfY, float ballX, float ballY) const;

    // Mỗi frame: xét cả 3 phương án Light/Medium/Strong, chỉ giữ lại phương án
    // nào rơi TRONG sân đối phương, rồi random 1 phương án trong danh sách đó.
    FinalIntent PickAttackIntent(PositionComponent* ballPos) const;

    // Bảng 3 phương án tấn công, dùng chung cho PickAttackIntent và action masking.
    // Thông số phải y hệt UpdateTrajectoryFromIntent.cpp, nếu lệch thì mô phỏng sai điểm rơi.
    static const AttackOption* AttackOptions();

    // ACTION MASKING: cú đập này có thật sự rơi trong sân đối phương không?
    //
    // Model học từ dữ liệu KHÔNG đảm bảo hành động hợp lệ - nó chỉ nhìn vị trí rồi trả về một
    // cú, không mô phỏng vật lý. Thiếu lớp chặn này thì model có thể chọn cú bay ra ngoài biên
    // trong đúng tình huống mà luật biết tránh, tức là bot ML tệ hơn bot luật.
    bool SpikeLandsInCourt(FinalIntent spike, PositionComponent* ballPos) const;
    // [Train core mới] Cú đập (trong 3 cú) rơi trong sân đối phương VÀ đúng vùng `zone`; None nếu không có.
    FinalIntent PlacedSpike(PositionComponent* ballPos, int zone) const;
    // [Train core mới] Bump lúc này đưa bóng qua lưới và rơi trong sân đối phương (chỉ sân phải).
    bool BumpOverLandsIn(PositionComponent* ballPos) const;

    // ---------------- VÙNG DETECT ----------------

    // Khoảng cách tâm-bóng tới tâm-nhân-vật, tính theo % CHIỀU CAO nhân vật.
    //
    // Chép đúng công thức của DetectPlayerBall() trong TrajectoryMath.cpp - kể cả phần
    // tâm bị lệch bởi HEIGHT_PERCENT_CHANGE / WIDTH_PERCENT_CHANGE. Nếu lệch công thức
    // thì masking cho qua những cú mà game sẽ bỏ, hoặc chặn những cú game cho phép.
    // Trả về số âm nếu storage chưa sẵn sàng.
    float BallDetectPercent() const;

    // Cùng công thức, nhưng cho vị trí GIẢ ĐỊNH của nhân vật và bóng (dùng khi mô phỏng).
    float DetectPercentAt(float selfX, float selfY, float ballX, float ballY) const;

    // Nếu bấm Jump NGAY frame này, sau bao nhiêu frame bóng lọt vào vùng đập (< 50%)?
    // Mô phỏng đúng cơ chế của game: nhân vật lên JUMP_FRAME frame, mỗi frame +9,81 px
    // (frame đầu +19,62), rồi rơi 9,81 px/frame; bóng đi x += speed, y = a(x+b)^2 + c.
    // Trả về -1 nếu cả cú nhảy không gặp bóng.
    int FramesUntilAirContact() const;
    // Đứng yên tại chỗ thì bóng (đang bay parabol) có đi qua vùng đập từ mặt đất không: số frame tới lúc
    // chạm, -1 nếu không. Dùng cho "đập ngay quả đầu": chỉ nhịn Set khi chắc sẽ có lúc đập được.
    int FramesUntilGroundSpike() const;

    // Bóng có đang trong vùng detect của intent này không. Mỗi loại cú một bán kính:
    // Spike* < 50%, Bump <= 60%, Set <= 100% chiều cao nhân vật.
    bool BallInDetectZone(FinalIntent intent) const;
};
