#pragma once

#include <cstdint>
#include <string>
#include <vector>

// Random Forest đọc từ file .bin do spike_ai.export_cpp (repo AI) tạo, để đổi model không phải
// build lại. Bố cục file: xem render_model_file() trong export_cpp.py.
class ModelFile
{
public:
    // Chỉ trả về true khi file hợp lệ, đúng schema v1, đúng thứ tự feature, mọi lớp đều nằm
    // trong `classNames` và golden test khớp. Xác suất đầu ra được xếp theo thứ tự `classNames`.
    bool Load(const std::string& path,
              const char* const* featureNames,
              int numFeatures,
              const char* const* classNames,
              int numClasses,
              std::string& error);

    // `out` có đúng numClasses phần tử đã truyền vào Load.
    void PredictProba(const float* x, float* out) const;

private:
    struct Node
    {
        int32_t left;
        int32_t right;
        int32_t feature;
        double threshold;
    };
    struct Tree
    {
        std::vector<Node> nodes;
        std::vector<float> proba;
    };

    std::vector<Tree> _trees;
    std::vector<int> _classIndex;  // lớp thứ i trong file -> vị trí trong classNames
    int _numOutputs = 0;
};
