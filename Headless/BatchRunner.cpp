// BatchRunner = MatchRunner + chạy nhiều trận xen kẽ trong một game-loop (--batch N), bỏ ghi log (--no-log) và
// chọn vật lý như game (--reality 2.0, meta_config.json). Chèn thẳng AIInputSystem.cpp để lưu / nạp được 10 khe
// random của AI theo từng trận mà không phải sửa Source/. Build: Headless/tools/build_batch_runner.bat
#include "../Source/System/AIInputSystem.cpp"
#include "../Source/System/DatasetLogger.h"
#include "FastLogger.h"
#include <fstream>
#include <memory>
#include <vector>
#define SPIKE_BATCH_RUNNER
#include "MatchRunner.cpp"
