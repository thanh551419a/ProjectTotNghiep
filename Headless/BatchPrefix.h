#pragma once
// Chỉ dùng cho BatchRunner (cl /FI): thay std::rand của core bằng bộ sinh CÙNG công thức với CRT của MSVC nhưng
// có trạng thái đọc/ghi được, để mỗi trận chạy xen kẽ giữ chuỗi random riêng. Không sửa file nào trong Source/.
#include <cstdlib>
#include <algorithm>
#include <random>
inline unsigned int g_spikeRandState = 1u;
inline int SpikeRand()
{
    g_spikeRandState = g_spikeRandState * 214013u + 2531011u;
    return static_cast<int>((g_spikeRandState >> 16) & 0x7fffu);
}
inline void SpikeSrand(unsigned int seed) { g_spikeRandState = seed; }
namespace std
{
using ::SpikeRand;
using ::SpikeSrand;
}
#define rand SpikeRand
#define srand SpikeSrand
