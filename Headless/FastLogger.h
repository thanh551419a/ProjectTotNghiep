#pragma once
// Ghi đúng định dạng CSV của DatasetLogger (Source/System/DatasetLogger.cpp) nhưng dùng to_chars + đệm lớn thay
// cho ostream. Chỉ BatchRunner dùng. check_batch_runner.py bắt lỗi nếu lệch dù một byte so với DatasetLogger.
#include <charconv>
#include <cstdio>
#include <string>

class FastLogger
{
public:
    FastLogger(ComponentStorage* cs, IntentStorage* is) : _cs(cs), _is(is) {}
    ~FastLogger() { EndMatch(); }

    // `header` lấy từ DatasetLogger thật (dòng đầu file nó ghi) nên không chép lại danh sách cột.
    bool BeginMatch(const std::string& path, const std::string& matchId, const std::string& header)
    {
        std::error_code ec;
#pragma warning(suppress : 4996)
        _file = std::fopen(path.c_str(), "w");
        _id   = matchId;
        _buf.reserve(kFlush + 4096);
        _buf = header;
        return _file != nullptr;
    }

    void EndMatch()
    {
        if (!_file)
            return;
        Flush();
        std::fclose(_file);
        _file = nullptr;
    }

    void LogFrame(uint64_t frame, float dtMs)
    {
        auto* p     = _cs->GetCharacterPositionPool().get(GameConfig::PLAYER);
        auto* o     = _cs->GetCharacterPositionPool().get(GameConfig::OPPONENT_1);
        auto* ps    = _cs->GetCharacterActionStatePool().get(GameConfig::PLAYER);
        auto* os    = _cs->GetCharacterActionStatePool().get(GameConfig::OPPONENT_1);
        auto* bp    = _cs->GetBallPositionPool().get(GameConfig::BALL);
        auto* t     = _cs->GetBallTrajectoryPool().get(GameConfig::BALL);
        auto* b     = _cs->GetBallGameplayStatePool().get(DEFAULT_MATCH);
        auto* rally = _cs->GetRallyStatePool().get(DEFAULT_MATCH);
        auto* m     = _cs->GetMatchGamePlayStatePool().get(DEFAULT_MATCH);
        if (!_file || !p || !o || !ps || !os || !bp || !t || !b || !rally || !m)
            return;
        const RunModeData& mode = RunMode::Get();
        const ControllerKind left = !mode.botVsBot ? ControllerKind::Human
                                    : (mode.mlAgentEntity == 0 || mode.mlLeftEntity == 0) ? ControllerKind::MlBot
                                                                                          : ControllerKind::RuleBot;
        const ControllerKind right = mode.mlAgentEntity == 3 ? (mode.expertNow ? ControllerKind::Expert : ControllerKind::MlBot)
                                                             : ControllerKind::RuleBot;
        _buf += "3,";
        _buf += _id;
        N(frame); N(dtMs); T(GAME_VERSION);
        N(p->position.x); N(p->position.y); N(static_cast<int>(ps->status)); N(ps->remainTime); N(static_cast<int>(left)); T(mode.playerId);
        N(o->position.x); N(o->position.y); N(static_cast<int>(os->status)); N(os->remainTime); N(static_cast<int>(right)); T(mode.opponentId);
        N(bp->position.x); N(bp->position.y); N(static_cast<int>(t->type)); N(t->speed); N(t->a); N(t->b); N(t->c); N(b->landingX);
        N(b->stateFrame); N(static_cast<int>(b->collisionState)); N(rally->lastTouch); N(static_cast<int>(rally->touchCount));
        N(m->leftScore); N(m->rightScore); N(static_cast<int>(m->servingTeam));
        Intent(GameConfig::PLAYER); Intent(GameConfig::OPPONENT_1);
        N(static_cast<int>(rally->lastTouchKind));
        Character(GameConfig::PLAYER); Character(GameConfig::OPPONENT_1);
        _buf += '\n';
        if (_buf.size() > kFlush)
            Flush();
    }

private:
    static constexpr size_t kFlush = 1u << 20;

    void Flush()
    {
        std::fwrite(_buf.data(), 1, _buf.size(), _file);
        _buf.clear();
    }
    void T(const char* s) { _buf += ','; _buf += s; }
    template <typename V>
    void N(V v)
    {
        char s[48];
        std::to_chars_result r;
        if constexpr (std::is_floating_point_v<V>)
            r = std::to_chars(s, s + sizeof(s), v, std::chars_format::general, 9);  // như setprecision(9)
        else
            r = std::to_chars(s, s + sizeof(s), v);
        _buf += ',';
        _buf.append(s, r.ptr);
    }
    void Intent(int e)
    {
        const auto* i = _is->GetCharacterIntentPool().get(e);
        N(i ? i->moveX : 0.0f);
        N(i ? static_cast<int>(i->finalIntent) : 0);
    }
    void Character(int e)
    {
        auto* air  = _cs->GetCharacterAirborneStatePool().get(e);
        auto* jump = _cs->GetJumpUpFramePool().get(e);
        N(_cs->GetCharacterAttackStat(e)); N(_cs->GetCharacterDefenseStat(e)); N(_cs->GetCharacterSpeedStat(e));
        N(_cs->GetCharacterJumpingStat(e)); N(_cs->GetCharacterStaminaPercent(e)); N(air ? static_cast<int>(air->status) : 0);
        N(jump ? jump->remainingFrames : 0); N(jump ? jump->apexHangTime * 1000.0f : 0.0f);
    }

    ComponentStorage* _cs;
    IntentStorage* _is;
    std::FILE* _file = nullptr;
    std::string _id, _buf;
};
