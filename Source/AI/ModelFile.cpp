#include "ModelFile.h"

#include <cmath>
#include <cstring>
#include <filesystem>
#include <fstream>

namespace
{
constexpr uint32_t kVersion  = 1;
constexpr uint32_t kMaxTrees = 2000;
constexpr uint32_t kMaxNodes = 1000000;
constexpr uint32_t kMaxGolden = 1000;
constexpr float kTolerance   = 1e-5f;

struct Reader
{
    std::ifstream in;

    template <typename T>
    bool Value(T& value)
    {
        return static_cast<bool>(in.read(reinterpret_cast<char*>(&value), sizeof(T)));
    }
    bool Floats(std::vector<float>& out, size_t count)
    {
        out.resize(count);
        return static_cast<bool>(in.read(reinterpret_cast<char*>(out.data()), count * sizeof(float)));
    }
    bool Text(std::string& out)
    {
        uint16_t size = 0;
        if (!Value(size)) return false;
        out.resize(size);
        return static_cast<bool>(in.read(out.data(), size));
    }
};
}  // namespace

bool ModelFile::Load(const std::string& path,
                     const char* const* featureNames,
                     int numFeatures,
                     const char* const* classNames,
                     int numClasses,
                     std::string& error)
{
    _trees.clear();
    _classIndex.clear();
    _numOutputs = numClasses;
    auto fail = [&](const char* why) {
        error = why;
        _trees.clear();
        return false;
    };

    Reader r{std::ifstream(std::filesystem::u8path(path), std::ios::binary)};
    if (!r.in) return fail("khong mo duoc file");

    char magic[4];
    uint32_t version = 0, nFeatures = 0, nClasses = 0, nTrees = 0, nGolden = 0;
    if (!r.in.read(magic, 4) || std::memcmp(magic, "SPKM", 4) != 0) return fail("khong phai file model");
    if (!r.Value(version) || version != kVersion) return fail("version file khong ho tro");
    if (!r.Value(nFeatures) || !r.Value(nClasses) || !r.Value(nTrees) || !r.Value(nGolden))
        return fail("file bi cut");
    if (nFeatures != static_cast<uint32_t>(numFeatures)) return fail("so feature lech");
    if (nClasses == 0 || nClasses > static_cast<uint32_t>(numClasses)) return fail("so lop khong hop le");
    if (nTrees == 0 || nTrees > kMaxTrees) return fail("so cay khong hop le");
    if (nGolden == 0 || nGolden > kMaxGolden) return fail("thieu golden test");

    std::string text;
    if (!r.Text(text) || text != "v1") return fail("schema khong phai v1");
    for (int i = 0; i < numFeatures; ++i)
        if (!r.Text(text) || text != featureNames[i]) return fail("ten hoac thu tu feature lech");
    for (uint32_t i = 0; i < nClasses; ++i)
    {
        if (!r.Text(text)) return fail("file bi cut");
        int found = -1;
        for (int c = 0; c < numClasses; ++c)
            if (text == classNames[c]) found = c;
        if (found < 0) return fail("co lop game khong biet");
        for (int used : _classIndex)
            if (used == found) return fail("lop bi trung");
        _classIndex.push_back(found);
    }

    _trees.resize(nTrees);
    for (Tree& tree : _trees)
    {
        uint32_t nNodes = 0;
        if (!r.Value(nNodes) || nNodes == 0 || nNodes > kMaxNodes) return fail("so node khong hop le");
        tree.nodes.resize(nNodes);
        for (uint32_t i = 0; i < nNodes; ++i)
        {
            Node& node = tree.nodes[i];
            if (!r.Value(node.left) || !r.Value(node.right) || !r.Value(node.feature) || !r.Value(node.threshold))
                return fail("file bi cut");
            if (node.left == -1) continue;
            // Con luôn đứng sau cha (thứ tự của sklearn): chặn được vòng lặp vô hạn.
            const auto valid = [&](int32_t child) { return child > static_cast<int32_t>(i) && child < static_cast<int32_t>(nNodes); };
            if (!valid(node.left) || !valid(node.right) || node.feature < 0 || node.feature >= numFeatures)
                return fail("node hong");
        }
        if (!r.Floats(tree.proba, static_cast<size_t>(nNodes) * nClasses)) return fail("file bi cut");
    }

    std::vector<float> goldenX, goldenProba;
    if (!r.Floats(goldenX, static_cast<size_t>(nGolden) * nFeatures) ||
        !r.Floats(goldenProba, static_cast<size_t>(nGolden) * nClasses))
        return fail("file bi cut");
    if (r.in.peek() != std::ifstream::traits_type::eof()) return fail("file thua du lieu");

    std::vector<float> out(numClasses);
    for (uint32_t i = 0; i < nGolden; ++i)
    {
        PredictProba(&goldenX[static_cast<size_t>(i) * nFeatures], out.data());
        for (uint32_t c = 0; c < nClasses; ++c)
            if (!(std::fabs(out[_classIndex[c]] - goldenProba[static_cast<size_t>(i) * nClasses + c]) <= kTolerance))
                return fail("golden test khong khop");
    }
    return true;
}

void ModelFile::PredictProba(const float* x, float* out) const
{
    for (int c = 0; c < _numOutputs; ++c)
        out[c] = 0.0f;
    const size_t nClasses = _classIndex.size();
    for (const Tree& tree : _trees)
    {
        int32_t node = 0;
        while (tree.nodes[node].left != -1)
        {
            const Node& n = tree.nodes[node];
            node          = (static_cast<double>(x[n.feature]) <= n.threshold) ? n.left : n.right;
        }
        for (size_t c = 0; c < nClasses; ++c)
            out[_classIndex[c]] += tree.proba[static_cast<size_t>(node) * nClasses + c];
    }
    for (int c = 0; c < _numOutputs; ++c)
        out[c] /= static_cast<float>(_trees.size());
}
