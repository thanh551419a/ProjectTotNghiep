# Model AI của bot (random forest, định dạng `.bin` của `Source/AI/ModelFile.cpp`)

Train ở repo ProjectTotNghiep-AI (`models/<tên>/spike_ai_action_random_forest.bin`). Bot đứng sân phải,
chạy với `--ml-quick-spike 0.5`. Số liệu đo ở `reports/results/2026-12-15` và `2026-12-16` của repo AI.

| File | Mức | Model gốc | Profile (`Source/AI/BotProfile.h`) | Thắng bot luật (240 trận) | % điểm bot / người chơi giả lập |
|---|---|---|---|---|---|
| `model_easy.bin` | Easy | `easy_bc_v1_20261214-011443` | `easy_weak` | 1 | 20,9% |
| `model_medium.bin` | Medium | `medium_bc_v1_w10_20261214-012238` | `medium` | 106 | 31,8% |
| `spike_model.bin` | Hard (game nạp mặc định) | `selfplay_core_v2_20261211-020031/iter01` | không | 240 | 77,2% |
| `model_expert.bin` | Expert | `expert_core_v1_k6s2_20261215` | không | 240 | 82–84% |

Hiện game chỉ tự nạp `spike_model.bin` (`MainScene.cpp`); các file còn lại dùng qua biến môi trường
`SPIKE_MODEL_FILE` (+ `SPIKE_BOT_PROFILE`) cho tới khi có API chọn model theo mức.
