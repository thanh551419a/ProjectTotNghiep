# Thuật ngữ / Terms

Mỗi khái niệm một cách gọi, dùng thống nhất trong văn bản, bảng và nhãn hình. Theo quyết định của Chủ sở hữu ngày `17/12/2026`, các khái niệm kỹ thuật dễ phát sinh nhiều bản dịch đồng nghĩa trong phần Game & Nội dung chung được thống nhất sử dụng **thuật ngữ tiếng Anh chuyên ngành** và giải nghĩa tập trung tại mục **DANH MỤC KÍ HIỆU, CHỮ VIẾT TẮT VÀ THUẬT NGỮ TIẾNG ANH** ở đầu báo cáo.

| Dùng / Use | Không dùng / Avoid | Nghĩa, ghi chú / Meaning, note |
|---|---|---|
| `Simulation Runtime` (`Simulation Runtime` C++20) | thư viện thời gian chạy mô phỏng, bộ mô phỏng, Engine vật lý chung chung | Thư viện C++20 độc lập tầng trình diễn (`core-os-lib/Source/`, biên dịch ra `SpikeCrossCore.dll` và `libSpikeCrossCore.so`); tên chính thức của đề tài vẫn giữ tiếng Việt *“thư viện mô phỏng gameplay”* |
| `FIXED_DT` ($\Delta t = 1/60\text{ s}$) | Delta time khung hình khi nói về vật lý C++ | Bước thời gian toán học cố định của một `Tick` mô phỏng (`≈ 16,67 ms`), độc lập với tốc độ lập lịch |
| `TICK_RATE` | FPS vật lý | Tần số lập lịch vòng lặp mô phỏng trong một giây thời gian thực (`60 Hz` khi chơi thật, tăng tốc tự do ở chế độ `Headless`) |
| `FPS` (khung hình hiển thị) | Nhịp mô phỏng khi nói về dựng hình Unity | Số khung hình tầng trình diễn Unity vẽ ra mỗi giây |
| `Tick` & `Frame` (`Action-Log`) | Khung hình khi nói về chỉ số nhịp trong bản tin JSON `Action` | `Tick`: một nhịp cập nhật tất định của `Simulation Runtime`; `Frame`: trường chỉ số `Tick` phát sinh thao tác khác `None` trong gói JSON `Action` |
| `ECS` & `ComponentPool` (`Sparse-Set` / `Pool`) | hồ chứa tập thưa, hồ chứa, `15 pools` | Kiến trúc tách dữ liệu (`15 ComponentPool<T>` dạng `Sparse-Set` chia vào `3` kho lưu trữ) khỏi hành vi xử lý (`System`) |
| `AABB` (`Axis-Aligned Bounding Box`) | hộp va chạm, hộp biên, hộp giới hạn (dùng trộn lẫn) | Khung hình chữ nhật giới hạn va chạm song song trục tọa độ $(x, y, w, h)$ trong `HitboxComponent` |
| `Intent` (`CharacterIntent`) | Lệnh điều khiển trực tiếp | Bản ghi ý định điều khiển trung gian trước khi các hệ thống C++20 kiểm định luật và `Cooldown` |
| `Chunk` | Phòng chơi (`Room`) khi nói về bộ nhớ `ECS` | Đơn vị phân mảnh dữ liệu cục bộ của một trận đấu độc lập |
| `C-ABI` & `Double-Buffer` (`SimulationDataTable`) | Cầu nối DLL chung chung | Hợp đồng nhị phân `extern "C"` `#pragma pack(4)` (`36 B / 156 B / 4.772 B`) kết hợp bảng hai vùng đệm hoán đổi nguyên tử |
| `Snapshot` (`data` / `NativeSimData`) | Gói tin hình ảnh, ảnh chụp | Bản chụp trạng thái phẳng `4.772 B` xuất từ C++20 (`data`) sang Unity C# (`NativeSimData`) |
| `Scene` (`12 Scene`) | 12 cảnh màn hình, 12 cảnh (Scenes), 12 màn hình (dùng trộn lẫn) | Đơn vị cảnh màn hình chức năng độc lập trong cấu hình đóng gói `EditorBuildSettings` của Unity 6 |
| `Headless` | không đầu, không giao diện, không đồ họa (dùng trộn lẫn) | Chế độ thực thi `Simulation Runtime` C++20 độc lập không khởi tạo cửa sổ đồ họa hay runtime Unity |
| `Re-simulation` / `Headless Re-simulation` (`Deterministic Re-simulation`) | tái diễn, tái mô phỏng, `Headless Simulation`, `trình Replay` (dùng trộn lẫn) | Cơ chế nạp lại gói `Start` (kèm `seed`) và chuỗi `Action-Log` vào `Simulation Runtime` ở chế độ `Headless` để khôi phục chính xác trạng thái trận đấu |
| `Serve` vs `Attack Serve` | giao bóng tấn công hai giai đoạn / giao bóng tấn công hai pha / giao bóng 2 pha | `Serve`: phát bóng cơ bản 1 chạm (`FinalIntent = 8`); `Attack Serve`: giao bóng tấn công hai pha giữ – nhả nút `Bump` (`PrepareAttackServe = 12`, `LaunchAttackServe = 13`) |
| `Bump / Set / Spike / Slide` & `DedicatedSpike` | Chuyền hai dựng bóng bổng kiến tạo, phím cảm ứng (cho nút UI chạm) | Bộ kỹ thuật bóng chuyền trên sân và cơ chế nút cảm ứng ngữ cảnh `DedicatedSpike` (dùng `nút` cho UI cảm ứng, `bàn phím` cho PC) |
| `Guard-Break Shank` (`Shank`) | vỡ thể lực, vỡ đỡ bóng, đỡ văng (dùng trộn lẫn) | Hiện tượng bóng bật văng lỗi ra sau lưng khi thể lực sau pha đỡ `< 65%` theo hàm xác suất $P_{\text{shank}}(r_S)$ |
| `Slow-Motion` | chuyển động chậm, cổng làm chậm, làm chậm thế giới, `slow-mo` (dùng trộn lẫn) | Hiệu ứng/cổng làm chậm thế giới `1/10` tốc độ trong `167 ms` khi `Spike` trên không chạm bóng hợp lệ |
| `Gacha` (`ShopScouting`) | Tuyển mộ vs chiêu mộ (dùng trộn lẫn) | Cơ chế rút thẻ cầu thủ ngẫu nhiên theo trọng số `13` bậc hiếm (`1` lượt / `10` lượt bằng Kim cương) |
| `Cầu thủ` (`18` cầu thủ) | vận động viên (dùng trộn lẫn với cầu thủ) | Thống nhất gọi `18` thẻ thi đấu là `cầu thủ`; chỉ dùng `hình nhân vật` cho tài nguyên mỹ thuật 2D |
| `Đá nâng bậc` / `nâng bậc giới hạn` | Đá đột phá / đột phá | Vật phẩm và cơ chế mở trần giới hạn chỉ số cầu thủ (`+1` đến `+5`) |
