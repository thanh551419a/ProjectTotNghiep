#include "ReplayFile.h"

#include "Gameplay/FinalIntent.h"
#include "RapidJson/document.h"
#include "RapidJson/error/en.h"

#include <fstream>
#include <sstream>

namespace Replay
{
namespace
{
// Đúng thứ tự enum FinalIntent (Source/Gameplay/FinalIntent.h). Thêm giá trị vào enum thì thêm vào đây.
constexpr const char* kIntentNames[] = {"None",        "Jump",        "Spike",       "Feint",
                                        "Block",       "Bump",        "Slide",       "Set",
                                        "Serve",       "SpikeLight",  "SpikeMedium", "SpikeStrong",
                                        "PrepareAttackServe", "LaunchAttackServe"};
constexpr int kIntentCount = static_cast<int>(sizeof(kIntentNames) / sizeof(kIntentNames[0]));
static_assert(kIntentCount == static_cast<int>(FinalIntent::LaunchAttackServe) + 1,
              "kIntentNames phai khop enum FinalIntent");

using rapidjson::Value;

std::string FrameLabel(long long frame) { return frame < 0 ? std::string("?") : std::to_string(frame); }

bool ParseSide(const Value& obj, const char* key, SideInput& side, long long frame, std::string& error)
{
    side = SideInput{};
    auto it = obj.FindMember(key);
    if (it == obj.MemberEnd() || it->value.IsNull())
        return true;  // thiếu cả bên = không bấm gì
    if (!it->value.IsObject())
    {
        error = "frame " + FrameLabel(frame) + ": \"" + key + "\" phai la object";
        return false;
    }
    const Value& v = it->value;
    auto action = v.FindMember("Action");
    if (action != v.MemberEnd() && !action->value.IsNull())
    {
        if (!action->value.IsString() || !ParseIntentName(action->value.GetString(), side.finalIntent))
        {
            error = "frame " + FrameLabel(frame) + ": " + key + ".Action khong phai ten FinalIntent hop le";
            if (action->value.IsString())
                error += std::string(" (\"") + action->value.GetString() + "\")";
            return false;
        }
    }
    auto move = v.FindMember("Move");
    if (move != v.MemberEnd() && !move->value.IsNull())
    {
        if (!move->value.IsString() || !ParseMoveName(move->value.GetString(), side.move))
        {
            error = "frame " + FrameLabel(frame) + ": " + key + ".Move phai la None, Left hoac Right";
            return false;
        }
    }
    auto moveX = v.FindMember("MoveX");
    if (moveX != v.MemberEnd() && !moveX->value.IsNull())
    {
        if (!moveX->value.IsNumber())
        {
            error = "frame " + FrameLabel(frame) + ": " + key + ".MoveX phai la so";
            return false;
        }
        side.hasMoveX = true;
        side.moveX    = static_cast<float>(moveX->value.GetDouble());
    }
    return true;
}

bool ParseFrame(const Value& v, ReplayFile& out, std::vector<char>& seen, std::string& error, const std::string& where)
{
    if (!v.IsObject())
    {
        error = where + ": moi frame phai la mot object";
        return false;
    }
    auto f = v.FindMember("Frame");
    if (f == v.MemberEnd() || !f->value.IsInt64())
    {
        error = where + ": thieu \"Frame\" hoac \"Frame\" khong phai so nguyen";
        return false;
    }
    const long long frame = f->value.GetInt64();
    if (frame < 0 || frame > kMaxFrame)
    {
        error = where + ": Frame " + std::to_string(frame) + " ngoai khoang 0.." + std::to_string(kMaxFrame);
        return false;
    }
    FrameInput input;
    if (!ParseSide(v, "Player", input.player, frame, error) || !ParseSide(v, "Bot", input.bot, frame, error))
        return false;

    const auto index = static_cast<size_t>(frame);
    if (index >= out.frames.size())
    {
        out.frames.resize(index + 1);
        seen.resize(index + 1, 0);
    }
    if (seen[index])
    {
        error = "frame " + std::to_string(frame) + " xuat hien hai lan";
        return false;
    }
    seen[index]       = 1;
    out.frames[index] = input;
    ++out.frameObjects;
    return true;
}

bool ParseFrameArray(const Value& arr, ReplayFile& out, std::string& error)
{
    std::vector<char> seen;
    for (rapidjson::SizeType i = 0; i < arr.Size(); ++i)
        if (!ParseFrame(arr[i], out, seen, error, "phan tu thu " + std::to_string(i)))
            return false;
    return true;
}

bool ReadString(const Value& obj, const char* key, std::string& out, std::string& error)
{
    auto it = obj.FindMember(key);
    if (it == obj.MemberEnd() || it->value.IsNull())
        return true;
    if (!it->value.IsString())
    {
        error = std::string("\"") + key + "\" phai la chuoi";
        return false;
    }
    out = it->value.GetString();
    return true;
}

bool ReadFlag(const Value& obj, const char* key, bool& has, bool& value, std::string& error)
{
    auto it = obj.FindMember(key);
    if (it == obj.MemberEnd() || it->value.IsNull())
        return true;
    if (it->value.IsBool())
        value = it->value.GetBool();
    else if (it->value.IsInt())
        value = it->value.GetInt() != 0;
    else
    {
        error = std::string("\"") + key + "\" phai la true/false hoac 0/1";
        return false;
    }
    has = true;
    return true;
}

bool ReadStats(const Value& stats, const char* key, bool& has, std::array<float, 4>& out, std::string& error)
{
    auto it = stats.FindMember(key);
    if (it == stats.MemberEnd() || it->value.IsNull())
        return true;
    const Value& a = it->value;
    if (!a.IsArray() || a.Size() != 4)
    {
        error = std::string("stats.") + key + " phai la mang 4 so [atk, def, spd, jump]";
        return false;
    }
    for (rapidjson::SizeType i = 0; i < 4; ++i)
    {
        if (!a[i].IsNumber() || a[i].GetDouble() <= 0.0)
        {
            error = std::string("stats.") + key + " chi nhan so duong";
            return false;
        }
        out[i] = static_cast<float>(a[i].GetDouble());
    }
    has = true;
    return true;
}

bool ParseHeader(const Value& doc, ReplayFile& out, std::string& error)
{
    Header& h = out.header;
    auto version = doc.FindMember("version");
    if (version == doc.MemberEnd() || !version->value.IsInt() || version->value.GetInt() != 1)
    {
        error = "file dang object phai co \"version\": 1";
        return false;
    }
    h.version = 1;
    if (!ReadString(doc, "match_id", h.matchId, error) || !ReadString(doc, "player_id", h.playerId, error) ||
        !ReadString(doc, "opponent_id", h.opponentId, error) || !ReadString(doc, "game_version", h.gameVersion, error))
        return false;
    auto seed = doc.FindMember("seed");
    if (seed != doc.MemberEnd() && !seed->value.IsNull())
    {
        if (!seed->value.IsUint())
        {
            error = "\"seed\" phai la so nguyen khong am (32 bit)";
            return false;
        }
        h.hasSeed = true;
        h.seed    = seed->value.GetUint();
    }
    if (!ReadFlag(doc, "keep_slowmo", h.hasKeepSlowMo, h.keepSlowMo, error) ||
        !ReadFlag(doc, "spike_assist", h.hasSpikeAssist, h.spikeAssist, error))
        return false;
    auto stats = doc.FindMember("stats");
    if (stats != doc.MemberEnd() && !stats->value.IsNull())
    {
        if (!stats->value.IsObject())
        {
            error = "\"stats\" phai la object {\"player\":[...], \"bot\":[...]}";
            return false;
        }
        if (!ReadStats(stats->value, "player", h.hasPlayerStats, h.playerStats, error) ||
            !ReadStats(stats->value, "bot", h.hasBotStats, h.botStats, error))
            return false;
    }
    auto frames = doc.FindMember("frames");
    if (frames == doc.MemberEnd() || !frames->value.IsArray())
    {
        error = "thieu mang \"frames\"";
        return false;
    }
    return ParseFrameArray(frames->value, out, error);
}

bool ParseJsonLines(const std::string& text, ReplayFile& out, std::string& error)
{
    std::vector<char> seen;
    std::istringstream in(text);
    std::string line;
    int lineNo = 0;
    while (std::getline(in, line))
    {
        ++lineNo;
        if (line.find_first_not_of(" \t\r") == std::string::npos)
            continue;
        rapidjson::Document doc;
        doc.Parse(line.c_str());
        if (doc.HasParseError())
        {
            error = "dong " + std::to_string(lineNo) + ": JSON loi (" +
                    rapidjson::GetParseError_En(doc.GetParseError()) + ")";
            return false;
        }
        if (!ParseFrame(doc, out, seen, error, "dong " + std::to_string(lineNo)))
            return false;
    }
    return true;
}
}  // namespace

bool ParseIntentName(std::string_view name, int& out)
{
    for (int i = 0; i < kIntentCount; ++i)
    {
        if (name == kIntentNames[i])
        {
            out = i;
            return true;
        }
    }
    return false;
}

const char* IntentName(int finalIntent)
{
    return finalIntent >= 0 && finalIntent < kIntentCount ? kIntentNames[finalIntent] : "?";
}

bool ParseMoveName(std::string_view name, MoveDir& out)
{
    if (name == "None")
        out = MoveDir::None;
    else if (name == "Left")
        out = MoveDir::Left;
    else if (name == "Right")
        out = MoveDir::Right;
    else
        return false;
    return true;
}

const char* MoveName(MoveDir move)
{
    switch (move)
    {
        case MoveDir::Left: return "Left";
        case MoveDir::Right: return "Right";
        default: return "None";
    }
}

bool LoadReplayJson(const std::string& text, ReplayFile& out, std::string& error)
{
    out = ReplayFile{};
    error.clear();
    rapidjson::Document doc;
    doc.Parse(text.c_str());
    bool ok = false;
    if (doc.HasParseError())
    {
        // Nhiều object nối nhau = JSON Lines.
        if (doc.GetParseError() != rapidjson::kParseErrorDocumentRootNotSingular)
        {
            error = "JSON loi o byte " + std::to_string(doc.GetErrorOffset()) + " (" +
                    rapidjson::GetParseError_En(doc.GetParseError()) + ")";
            return false;
        }
        ok = ParseJsonLines(text, out, error);
    }
    else if (doc.IsArray())
        ok = ParseFrameArray(doc, out, error);
    else if (doc.IsObject() && doc.HasMember("frames"))
        ok = ParseHeader(doc, out, error);
    else if (doc.IsObject())
    {
        std::vector<char> seen;  // file chỉ có đúng một frame
        ok = ParseFrame(doc, out, seen, error, "frame duy nhat");
    }
    else
        error = "goc file phai la mang frame, object frame hoac object co \"frames\"";
    if (ok && out.frameObjects == 0)
    {
        error = "file khong co frame nao";
        ok    = false;
    }
    if (!ok)
        out = ReplayFile{};
    return ok;
}

bool LoadReplayFile(const std::string& path, ReplayFile& out, std::string& error)
{
    std::ifstream in(path, std::ios::binary);
    if (!in)
    {
        error = "khong mo duoc file " + path;
        return false;
    }
    std::ostringstream buf;
    buf << in.rdbuf();
    std::string text = buf.str();
    if (text.size() >= 3 && static_cast<unsigned char>(text[0]) == 0xEF && static_cast<unsigned char>(text[1]) == 0xBB &&
        static_cast<unsigned char>(text[2]) == 0xBF)
        text.erase(0, 3);  // BOM UTF-8 (file lưu bằng Notepad / PowerShell)
    return LoadReplayJson(text, out, error);
}
}  // namespace Replay
