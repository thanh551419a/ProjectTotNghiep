#pragma once

#include "BotProfile.h"

#include <cmath>
#include <filesystem>
#include <fstream>
#include <map>
#include <sstream>
#include <string>

// Đọc "vector độ khó" từ file text, mỗi dòng `ten=gia_tri`, dòng bắt đầu bằng # là chú thích.
// Phải có đủ `version=1` và 11 tham số; thiếu, thừa, trùng hoặc ngoài khoảng thì từ chối cả file.
namespace BotProfiles
{
inline bool LoadProfileFile(const std::string& path, BotProfile& out, std::string& error)
{
    std::ifstream in(std::filesystem::u8path(path));
    if (!in)
    {
        error = "khong mo duoc file";
        return false;
    }

    std::map<std::string, double> values;
    std::string line;
    while (std::getline(in, line))
    {
        while (!line.empty() && (line.back() == '\r' || line.back() == ' ' || line.back() == '\t'))
            line.pop_back();
        if (line.empty() || line[0] == '#') continue;
        const auto eq = line.find('=');
        std::istringstream number(eq == std::string::npos ? std::string() : line.substr(eq + 1));
        number.imbue(std::locale::classic());
        double value = 0.0;
        if (!(number >> value) || !(number >> std::ws).eof() || !std::isfinite(value))
        {
            error = "dong khong hop le: " + line;
            return false;
        }
        if (!values.emplace(line.substr(0, eq), value).second)
        {
            error = "tham so bi trung: " + line;
            return false;
        }
    }

    // Lấy một tham số, kiểm tra khoảng cho phép rồi bỏ khỏi map.
    const auto take = [&](const char* name, double min, double max, bool integer) -> double {
        const auto it = values.find(name);
        if (it == values.end() || it->second < min || it->second > max ||
            (integer && it->second != std::floor(it->second)))
        {
            if (error.empty()) error = std::string("thieu hoac ngoai khoang: ") + name;
            return min;
        }
        const double value = it->second;
        values.erase(it);
        return value;
    };

    error.clear();
    BotProfile p{};
    p.id = "custom";
    take("version", 1, 1, true);
    p.actThreshold            = static_cast<float>(take("actThreshold", 0, 1, false));
    p.temperature             = static_cast<float>(take("temperature", 0.1, 20, false));
    p.decisionIntervalFrames  = static_cast<int>(take("decisionIntervalFrames", 1, 30, true));
    p.reactionDelayFrames     = static_cast<int>(take("reactionDelayFrames", 0, 60, true));
    p.landingErrorPx          = static_cast<float>(take("landingErrorPx", 0, 300, false));
    p.modelDecidesJump        = take("modelDecidesJump", 0, 1, true) == 1;
    p.modelJumpThreshold      = static_cast<float>(take("modelJumpThreshold", 0, 1, false));
    p.jumpAfterSetProbability = static_cast<float>(take("jumpAfterSetProbability", 0, 1, false));
    p.actionWeights.bump      = static_cast<float>(take("weightBump", 0.01, 10, false));
    p.actionWeights.set       = static_cast<float>(take("weightSet", 0.01, 10, false));
    p.actionWeights.spike     = static_cast<float>(take("weightSpike", 0.01, 10, false));
    // [Bot Easy] Lỗi thực hiện: KHÔNG bắt buộc (file cũ vẫn hợp lệ), thiếu thì dùng mặc định "không lỗi".
    const auto optional = [&](const char* name, double fallback, double min, double max) -> double {
        return values.count(name) ? take(name, min, max, false) : fallback;
    };
    p.missProb      = static_cast<float>(optional("missProb", 0, 0, 1));
    p.spikeNetProb  = static_cast<float>(optional("spikeNetProb", 0, 0, 1));
    p.noJump        = optional("noJump", 0, 0, 1) >= 0.5;
    p.slowPhaseProb = static_cast<float>(optional("slowPhaseProb", 0, 0, 1));
    p.slowFactor    = static_cast<float>(optional("slowFactor", 1, 0.05, 1));
    p.spikeInsteadProb = static_cast<float>(optional("spikeInsteadProb", 0, 0, 1));
    if (error.empty() && !values.empty()) error = "tham so la: " + values.begin()->first;
    if (!error.empty()) return false;
    out = p;
    return true;
}
}  // namespace BotProfiles
