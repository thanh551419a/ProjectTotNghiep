# Kế hoạch đồ án / Thesis plan

Trạng thái / Status: nháp / draft

> **Ghi chú phương pháp & thể thức:**
> - **Tên đề tài chính thức:** `Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi` (Học viện Công nghệ Bưu chính Viễn thông — Khoa Công nghệ Thông tin)
> - **Cơ sở định dạng:** Dựa trên profile cộng đồng cho Học viện Công nghệ Bưu chính Viễn thông (PTIT) tại `.thesis/profile.md`, **không phải quy định chính thức của Học viện**; nếu Khoa hoặc GVHD có quy định riêng thì quy định đó ghi đè profile này.
> - **Ánh xạ từ sản phẩm hiện có (`post-work mapping`):** Dự án nhánh Core C++20 ECS + Unity 6 Client (`v2.3.0`) và bộ tiền xử lý dữ liệu AI đã được xây dựng trước khi lập bảng kế hoạch này. Vì vậy, mọi ngưỡng đánh giá định lượng phải có cơ sở độc lập (nhu cầu kỹ thuật như chu kỳ `16.67 ms` của `60 Hz`, giới hạn phần cứng, hoặc hệ thống đối chiếu); nếu đặt ngưỡng sau khi đã đo thì bắt buộc đánh dấu `post hoc` trong cả kế hoạch lẫn nội dung báo cáo.

## Phân công nhóm 3 sinh viên / Group ownership

| Mã thành viên | Họ và tên & MSSV | Nhánh kỹ thuật phụ trách | Các chương / mục dự kiến chắp bút & ký `sign-off.md` |
|---|---|---|---|
| SV1 (Owner kho mã này) | `[MISSING: Họ tên & MSSV SV1]` | Lõi mô phỏng C++20 ECS + Hợp đồng C-ABI + Ứng dụng khách Unity 6 (Windows & Android) | `[MISSING: xác nhận mục cụ thể]` |
| SV2 | `[MISSING: Họ tên & MSSV SV2]` | Hệ thống Backend Luồng Kép (Firebase Analytics + VPS Linux/Java/MySQL nhận log CSV & quản lý dữ liệu Account) + Dashboard thống kê sau phát hành | `[MISSING: xác nhận mục cụ thể]` |
| SV3 | `[MISSING: Họ tên & MSSV SV3]` | Pipeline huấn luyện Bot AI học hành vi người chơi (Behavior Cloning, Random Forest, DAgger `v10`) & tích hợp `BotProfile` C++ | `[MISSING: xác nhận mục cụ thể]` |

## Chuỗi luận điểm / Claim chain

Trạng thái / State: `have`, `partial`, `missing`. Ghi `post hoc` cho ngưỡng đặt sau khi đo.
Mark a threshold set after measuring as `post hoc`.

| Mục tiêu / Objective | Phụ trách / Owner | Yêu cầu / Requirement | Artifact | Đánh giá, bằng chứng / Evaluation, evidence | Mục / Section | Trạng thái / State |
|---|---|---|---|---|---|---|
| **O1.** Xây dựng lõi mô phỏng bóng chuyền C++20 ECS xác định, độc lập engine đồ họa, có khả năng chạy đa trận không đầu (headless) | SV1 | **R1.** Đảm bảo bất biến một chiều `Input -> Intent -> Systems -> Components/State` ở tần số cố định `60 Hz` (`16.67 ms/tick`), xử lý đầy đủ quỹ đạo parabol giải tích, va chạm lưới quét liên tục, nảy sàn 2 giai đoạn, giao bóng tấn công 2 pha và luật tính điểm/xoay vòng | `A1`, `A2` | Kiểm thử đơn vị & hợp đồng C++ (`P02InputContractTest`, `SimulationArchTest`, `SimulationNativeTest`), kiểm thử tính xác định hạt giống & đặt lại trạng thái (`Diagnostics/T01_reset_consistency.json`, `T02_neutrality.json`, `T03_seed_determinism.json`), nhật ký kịch bản `S01..S14` | Chương 3, Chương 4, Chương 5 | `have` |
| **O1.** *(Hiệu năng headless)* | SV1 | **R2.** Hiệu năng mô phỏng đa trận đồng thời ở chế độ không đầu đạt ngưỡng `[MISSING: cơ sở đặt ngưỡng thời gian tick / thông lượng / bộ nhớ; xác nhận con số 10.000 trận đồng thời, >200 ticks/s, ~400 MB RAM trong AI_START_HERE.md có tệp benchmark/log gốc nào và ngưỡng được đặt trước hay post hoc]` | `A1`, `A9` | `[MISSING: tệp mã nguồn benchmark đa trận và tệp log kết quả đo thực tế trên cấu hình máy cụ thể]` | Chương 3, Chương 5 | `missing` |
| **O2.** Thiết kế hợp đồng nhị phân C-ABI đa nền tảng và tầng trình diễn Unity 6 tách biệt hoàn toàn khỏi logic gameplay | SV1 | **R3.** Khóa bố cục bộ nhớ `#pragma pack(4)` (`36B` đầu vào, `156B` thực thể kèm `20B` union, `4772B` bản chụp) dùng chung một mã nguồn C++ cho Windows `x86_64` (`.dll`, hỗ trợ nạp nóng Shadow-Copy) và Android `arm64-v8a` (`.so`), đồng thời xuất đầy đủ bản chụp JSON có lược đồ kiểm chứng bit-exact | `A3`, `A5` | Kiểm tra tĩnh `static_assert` lúc biên dịch + kiểm tra động `NativeAbiLayout.Validate()`, báo cáo phủ trường `Diagnostics/coverage_report.json` (`68` checkpoints, `13` pools, `0` lỗi) và `Diagnostics/U01_managed_decoder_contract.json` (`Tools/UnityDecoderHarness`) | Chương 3, Chương 4, Chương 5 | `have` |
| **O2.** *(Ứng dụng khách Unity 6)* | SV1 | **R4.** Tầng trình diễn Unity 6 (`6000.5.8f1` URP) tiêu thụ bản chụp qua bảng hai bộ đệm `SimulationDataTable` và chuỗi micro-consumers theo thứ tự xác định (`[-100..32000]`), không tự tính vật lý/va chạm, vận hành ổn định trên PC và Android với ngưỡng khung hình `[MISSING: cơ sở ngưỡng FPS mục tiêu, ví dụ 60 FPS theo nhịp mô phỏng 60 Hz, và log đo trên thiết bị Android thật]` | `A4`, `A5` | Bộ kiểm thử chấp nhận tự động `P02` (đầu vào), `P03` (hoạt ảnh & camera Cinemachine), `P04` (phản hồi bóng & âm thanh đa âm 8 kênh), `unity_qa_run.log` + `[MISSING: số liệu đo FPS/bộ nhớ/thời gian khung hình trên Windows & thiết bị Android thực tế]` | Chương 3, Chương 4, Chương 5 | `partial` |
| **O3.** Xây dựng hệ thống hậu phương luồng kép (Firebase + VPS tự thuê) và Dashboard thống kê sau phát hành | SV2 | **R5.** Tách luồng thống kê người dùng về Firebase và luồng nhận nhật ký thao tác người chơi (phục vụ tái diễn tất định cho huấn luyện AI qua HTTPS REST API) kèm lưu trữ dữ liệu tài khoản game về VPS Linux/MySQL 8 (chống trùng, lưu tệp gốc trước – ghi DB sau, chịu tải >= 20 kết nối đồng thời), đồng thời xây dựng Dashboard hợp nhất dữ liệu từ cả VPS và Firebase | `A6` | Đã kiểm thử độc lập qua client kiểm thử (`20` kết nối đồng thời, `OK_CSV_ONLY` tự hồi phục, kiểm tra `SHA-256` API, luồng Firebase & Dashboard); phần tích hợp trực tiếp vào bản dựng Unity đang ở giai đoạn hoàn thiện cuối; `[MISSING: mã nguồn/tài liệu chi tiết phần Firebase, bảng Account và Dashboard của SV2]` | Chương 1, Chương 3, Chương 4, Chương 5 | `partial` |
| **O4.** Xây dựng pipeline huấn luyện Bot AI học từ hành vi người chơi (Behavior Cloning + DAgger) điều khiển qua ranh giới `CharacterIntent` | SV3 | **R6.** Trích xuất 21 đặc trưng đối xứng qua lưới, huấn luyện `Random Forest` kết hợp vòng tự học `DAgger` với `MatchRunner` headless & chuyên gia quy tắc (`model v10 vòng 2`), xuất ngược sang C++ kèm bộ lọc an toàn và `BotProfile` đa phong cách | `A7`, `A8` | Đã có mục lục & đặc tả chi tiết từ SV3 (`ProjectTotNghiep-AI`, golden test Python–C++, kết quả `v10 vòng 2` và phân tích kết quả âm); `[MISSING: đường dẫn tệp bảng số liệu gốc để đăng ký vào claims.csv khi ghép nội dung]` | Chương 1, Chương 2, Chương 3, Chương 4, Chương 5 | `partial` |
| **O5.** Tích hợp kiến trúc chịu lỗi 3 phân hệ (Core+Client, Server, AI) và tích hợp viễn trắc (Firebase) | Cả nhóm | **R7.** Đảm bảo nhánh Core+Client chạy độc lập hoàn chỉnh (offline/PvE) và ghép nối liền mạch với nhánh Server cùng nhánh AI thông qua đúng hợp đồng `C-ABI` và `CharacterIntent` | `A1`–`A8` | Kiểm thử tích hợp liên phân hệ + `[MISSING: bằng chứng tích hợp cuối giữa Core+Client với Server của SV2, AI 3 cấp độ của SV3 và cấu hình/log sự kiện Firebase nếu đưa vào báo cáo]` | Chương 3, Chương 4, Chương 5 | `partial` |

## Artifact

| Mã / ID | Loại / Type | Vị trí, phiên bản / Location, version |
|---|---|---|
| `A1` | Mã nguồn lõi mô phỏng C++20 ECS | `core-os-lib/Source/` (`v2.3.0`: `ECSCore/`, `System/`, `Config/`, `Utils/`, `SimMath/`) |
| `A2` | Bộ kiểm thử C++ & dữ liệu chẩn đoán JSONL | `core-os-lib/Source/Simulation/CMakeLists.txt` (`P02InputContractTest`, `SimulationArchTest`, `SimulationNativeTest`, `SimSnapshotCoverageTest`, `SimDiagRunner`) và `Diagnostics/` (`S01..S14`, `T01..T03`, `coverage_report.json`) |
| `A3` | Hợp đồng C-ABI & thư viện nhị phân đa nền tảng | `core-os-lib/Source/Simulation/SimulationApi.*`, `SpikeNativeApi.*`, `SpikeCrossCore.dll` (Windows `x86_64`), `libSpikeCrossCore.so` (Android `arm64-v8a`) |
| `A4` | Ứng dụng khách trình diễn Unity 6 | `presentation layer/TheSpike/My project/Assets/` (Unity `6000.5.8f1` URP, `SpikeNativeBridge.cs`, `SimulationDataTable.cs`, `SimulationEntityReader.cs`, `CameraFollow.cs`, `BallFeedbackPresenter.cs`, `SpikeInputAdapter.cs`) |
| `A5` | Bộ kiểm thử giải mã C# & chấp nhận Unity | `Tools/UnityDecoderHarness/`, `Diagnostics/U01_managed_decoder_contract.json`, `unity_qa_run.log`, các trình chạy kiểm thử `P02`, `P03`, `P04` trong Unity |
| `A6` | Mã nguồn & kết quả đo kiểm nhánh Server | `[MISSING: đường dẫn kho mã / thư mục của SV2]` |
| `A7` | Quy trình tiền xử lý dữ liệu pha bóng & AI cơ sở | `AI/` (`main.py`, `SeperateRally.py`, `filter_rally_dataset.py`, `normalize_dataset.py`, `Create_recoveryPoint.py`, `FinalRallyDataSet/`) và `core-os-lib/Source/System/AIInputSystem.cpp` |
| `A8` | Mã nguồn huấn luyện/suy luận & thực nghiệm AI 3 cấp độ | `[MISSING: đường dẫn kho mã / notebook / bảng kết quả đánh giá của SV3]` |
| `A9` | Trình đo kiểm hiệu năng mô phỏng đa trận (Headless Benchmark) | `[MISSING: đường dẫn tệp mã nguồn benchmark 10.000 trận đồng thời và tệp log kết quả]` |

## Sai khác giữa tài liệu cũ và tệp thực tế đã phát hiện / Noted doc-vs-file drift

- **Số điểm kiểm tra trong `SimSnapshotCoverageTest`:** Các tệp tài liệu tổng quan (`AI_READ_SCOPE.md`, `SIMULATION_SYSTEM_FLOW.md`, `THE_SPIKE_NATIVE_API.md`) ghi `67/67 checkpoints`, nhưng tệp kết quả thực tế `Diagnostics/coverage_report.json` ghi `"checkpoints": 68, "pools": 13, "pass": true` (cập nhật thêm kiểm chứng `CharacterStatsComponent` và 3 trường của `JumpUpFrameComponent`). Khi viết báo cáo sẽ lấy theo tệp kết quả và mã nguồn thực tế của phiên bản chốt.
- **Kích thước quả bóng (`BallSize`):** `COMPONENT_STORAGE_DATA_MAP.md` mục `§5` (phần cũ) còn ghi `(16.8, 16.8)`, trong khi cấu hình thực tế `v2.3.0` (`MatchObjectConfig.h` và mục `§1.3` đã cập nhật) là `28.8 x 28.8 px` (`0.36 m`). Cần đọc trực tiếp `MatchObjectConfig.h` và `SystemConf.h` khi trích dẫn hằng số vào Chương 3–4.

## Phạm vi KHÔNG thực hiện & các giả định / Out-of-scope & assumptions

1. **Không thực hiện trong phạm vi đồ án hiện tại (trừ khi nhóm xác nhận khác):**
   - Chưa mở khóa điều khiển đầy đủ thể thức `3v3` trong gameplay thực tế (các slot thực thể `1, 2, 4, 5`, động tác `Feint`, `Block`, `Slide` mới dừng ở khung dữ liệu chờ sẵn cho giai đoạn mở rộng).
   - Không xây dựng engine vật lý vật rắn đa năng 3D (chủ đích dùng mô hình quỹ đạo giải tích xác định phục vụ tốc độ mô phỏng lớn và tính kiểm soát gameplay).
   - Trong nhánh C++ Core hiện tại, `DEFAULT_MATCH = 0` phục vụ cấu hình chạy 1 trận trên client; `[MISSING: xác nhận nhánh Server của SV2 đã mở rộng quản lý đa Chunk/Match như thế nào để ghi chính xác ranh giới giữa hai nhánh]`.
2. **Các chủ đích thiết kế không được nhầm là lỗi khi trình bày trong Chương 4–5:**
   - Tách riêng `ballPositionPool` (`key 7`) khỏi `characterPositionPool` (`keys 0..5`) để giữ căn chỉnh chỉ mục đặc `0..5` đồng nhất giữa các pool nhân vật.
   - Thông số `OPPONENT_1.AttackPower = 20.0f` trong cấu hình kiểm thử cơ sở để tạo bóng bổng chậm phục vụ kiểm thử cú đập (`Spike`).
3. **Giả định cần kiểm tra:**
   - Giả định cùng một mã nguồn C++ cho kết quả xác định giống hệt nhau giữa Windows `x86_64` (MSVC) và Android `arm64-v8a` (Clang NDK) với số thực dấu phẩy động IEEE-754 — cần kiểm tra xem nhóm có thực nghiệm đối chiếu chéo hai kiến trúc CPU hay giới hạn tuyên bố xác định trong cùng một nền tảng máy chủ.

## Còn thiếu / Gaps

| Cần gì / What is needed | Lấy từ đâu / Where from | Thuộc mục / For section |
|---|---|---|
| Tên đề tài chính thức (Việt/Anh), tên Khoa tại PTIT, tên GVHD, họ tên & MSSV của 3 sinh viên và bảng phân công chương mục | Đề cương đăng ký với Khoa / xác nhận của nhóm | Trang bìa, Phân công công việc, Mở đầu |
| Quy định chính thức của Khoa tại PTIT về cấu trúc chương mục và giới hạn số trang (nếu có trong `Tài liệu/` hoặc từ GVHD) | Văn bản hướng dẫn của Khoa / thư mục `Tài liệu/` | `.thesis/config.json`, Toàn đồ án |
| Mã nguồn/tài liệu kiến trúc thực tế và kết quả thực nghiệm của **Nhánh 2 — Server** (SV2) | Kho mã hoặc báo cáo thành phần của SV2 | Chương 2, Chương 3, Chương 4, Chương 5 |
| Mã nguồn huấn luyện/suy luận và bảng số liệu đánh giá của **Nhánh 3 — AI 3 cấp độ** (SV3), cùng vai trò tích hợp Firebase (nếu có) | Kho mã, notebook huấn luyện hoặc kết quả thực nghiệm của SV3 | Chương 2, Chương 3, Chương 4, Chương 5 |
| Mã nguồn/lệnh chạy và tệp log gốc cho con số benchmark headless (`10,000` trận đồng thời, `200+ ticks/s`, `~400 MB RAM`, cấu hình CPU/RAM máy đo) | Thư mục benchmark của SV1 / SV2 | Chương 5 (`evidence/claims.csv`) |
| Số liệu đo hiệu năng thực tế của Unity 6 Client trên Windows & thiết bị Android (FPS trung bình, `1% low`, RAM, kích thước APK) | Log profiler / đo kiểm thực tế của nhóm (nhóm tự chạy hoặc xác nhận lại) | Chương 5 (`evidence/claims.csv`) |
| Danh mục tài liệu tham khảo & các hệ thống/trò chơi tương tự nhóm dùng để đối chiếu | Tài liệu nhóm đã đọc (The Spike gốc, kiến trúc ECS/EnTT/Unity DOTS, netcode GGPO/Server-Authoritative...) | Chương 1, Chương 2, Tài liệu tham khảo |

## Độ dài / Length

Giới hạn / Limit: tối thiểu / minimum `[MISSING: hỏi Khoa/GVHD — tham khảo PTIT-VT1 cho nhóm 3 SV là >= 90 trang]`, tối đa / maximum `[MISSING]` trang / pages (nguồn / source: `[MISSING]`)

| Chương / Chapter | Số trang dự kiến / Planned pages |
|---|---|
| Mở đầu (Đặt vấn đề, mục tiêu, phạm vi, đóng góp, bố cục) | `[MISSING: phân bổ sau khi biết tổng số trang quy định]` |
| Chương 1. Tổng quan bài toán và khảo sát các hệ thống liên quan | `[MISSING]` |
| Chương 2. Cơ sở lý thuyết và công nghệ sử dụng (ECS, C-ABI, Unity 6 URP, Netcode Server-Authoritative, Học máy cho Game AI) | `[MISSING]` |
| Chương 3. Phân tích và thiết kế hệ thống tổng thể (Kiến trúc 3 phân hệ, Lõi mô phỏng C++20, Hợp đồng C-ABI, Client Unity, Server, AI) | `[MISSING]` |
| Chương 4. Hiện thực hóa hệ thống (Chi tiết cài đặt từng phân hệ, xử lý các bài toán kỹ thuật trọng tâm) | `[MISSING]` |
| Chương 5. Kiểm thử và đánh giá kết quả (Kiểm thử hợp đồng/logic 0 FAIL, hiệu năng headless & client, mạng Server, đánh giá AI 3 cấp độ) | `[MISSING]` |
| Kết luận và hướng phát triển | `[MISSING]` |

## Thứ tự và mốc / Order and milestones

| Mốc / Milestone | Ngày / Date | Gặp giảng viên / Advisor meeting |
|---|---|---|
| Chốt tên đề tài, khung chương mục, bảng phân công 3 thành viên và gom đủ hiện vật Server + AI | `[MISSING]` | `[MISSING]` |
| Hoàn thành bản thảo Chương 1, Chương 2 và Chương 3 (Phân tích & Thiết kế) | `[MISSING]` | `[MISSING]` |
| Hoàn thành bản thảo Chương 4 (Hiện thực hóa) và thu thập đầy đủ bảng số liệu vào `evidence/claims.csv` | `[MISSING]` | `[MISSING]` |
| Hoàn thành Chương 5 (Kiểm thử & Đánh giá), Mở đầu, Kết luận và chạy rà soát độc lập (`bachelor-thesis-review`) | `[MISSING]` | `[MISSING]` |
| Cả 3 thành viên tự đọc, ký `docs/sign-off.md` và xuất bản in (Word / LaTeX) nộp GVHD | `[MISSING]` | `[MISSING]` |

## Quyết định của giảng viên / Advisor's decision

Sinh viên tự ghi. Công cụ AI không ghi thay.
The student records this. An AI tool must not write it.
