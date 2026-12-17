# KIỂM TOÁN & CHUẨN HÓA ĐỒNG NHẤT THUẬT NGỮ TIẾNG ANH PHẦN GAME (`09_GAME_TERMINOLOGY_AUDIT.md`)

Tài liệu này ghi nhận kết quả kiểm toán `12` nhóm khái niệm phần Game từng bị diễn đạt bằng `2`–`6` từ tiếng Việt khác nhau, cùng kết quả **thực thi chuẩn hóa toàn bộ sang thuật ngữ tiếng Anh chuyên ngành kèm bảng giải nghĩa ở đầu báo cáo** theo quyết định của Chủ sở hữu (*"dùng từ tiếng anh thay thế toàn bộ, và thêm phần viết tắt giải nghĩa ở đầu báo cáo là được"*).

---

## 1. Bổ sung bảng giải nghĩa tập trung ở đầu báo cáo

Tại phần đầu của `THESIS_MERGE_OUTPUT/merged/BAO_CAO_MERGED.md` & `BAO_CAO_MERGED.docx` (ngay sau Danh mục bảng biểu, đánh số trang La Mã), chương **`DANH MỤC KÍ HIỆU, CHỮ VIẾT TẮT VÀ THUẬT NGỮ TIẾNG ANH`** đã được nâng cấp thành `3` bảng tra cứu chuẩn:
1. **`1. Danh mục các chữ viết tắt` (`29` mục):** Bao gồm đầy đủ `AABB`, `ACK`, `AI`, `API`, `APK`, `BC`, `BSON`, `C-ABI`, `DAgger`, `DLL`, `ECS`, `FPS`, `FR / NFR`, `GC`, `GDD`, `HUD`, `HTTPS`, `IL2CPP`, `JSON`, `MB / Se / WS`, `NDK`, `OVR`, `P/Invoke`, `PvE / PvP`, `REST`, `TCP / TLS`, `UC / UML`, `URP`, `VPS`.
2. **`2. Danh mục các thuật ngữ tiếng Anh chuyên ngành sử dụng thống nhất` (`21` mục):** Định nghĩa tường minh ngữ nghĩa kỹ thuật và quy ước hệ thống của `Action-Log`, `Attack Serve`, `Bump / Set / Spike / Slide`, `Chunk`, `ComponentPool (Sparse-Set)`, `Cooldown`, `DedicatedSpike`, `Double-Buffer`, `Frame (Action-Log)`, `Gacha (ShopScouting)`, `Guard-Break Shank (Shank)`, `Headless`, `Intent (CharacterIntent)`, `Rally`, `Re-simulation / Headless Re-simulation`, `Scene`, `Serve`, `Simulation Runtime`, `Slow-Motion`, `Snapshot (data / NativeSimData)`, `Tick`.
3. **`3. Danh mục các ký hiệu toán học và đơn vị mô phỏng` (`9` dòng ký hiệu).**

---

## 2. Bảng kết quả chuẩn hóa 12 nhóm từ vựng đồng nghĩa (`103` vị trí cập nhật, `0` từ cũ còn sót)

*(Phạm vi áp dụng: toàn bộ `7` phân vùng phần Game và các đoạn nhắc tới Game ở Nội dung chung; giữ nguyên `100%` tên đề tài tiếng Việt chính thức và không can thiệp vào văn bản riêng của phân hệ AI/Server).*

| Mã | Các biến thể tiếng Việt cũ từng dùng lẫn lộn | Thuật ngữ chuẩn duy nhất sau khi đồng bộ | Kết quả quét kiểm chứng tự động hậu xử lý |
|---|---|---|---|
| **`T01`** | `tái diễn`, `tái mô phỏng`, `Re-simulation`, `Headless Re-simulation`, `Headless Simulation`, `trình Replay` | **`Re-simulation` / `Headless Re-simulation`** (`Deterministic Re-simulation`) | **`0` từ `tái diễn / tái mô phỏng / Headless Simulation / trình Replay` còn sót** |
| **`T02`** | `không giao diện`, `không đầu`, `không đồ họa` | **`Headless`** (chế độ `Headless`) | **`0` từ `không giao diện / không đầu / không đồ họa` còn sót** |
| **`T03`** | `hộp va chạm`, `hộp biên`, `hộp giới hạn` | **`AABB`** (khung `AABB`) | **`0` từ `hộp va chạm / hộp biên / hộp giới hạn` còn sót** |
| **`T04`** | Dùng chữ `khung hình` cho trường chỉ số nhịp trong bản tin JSON `Action` (`Mở đầu MT2`, `4.1.5`) | **`Frame`** (`bản ghi Frame`, `1.000 Frame`); giữ chữ `khung hình` riêng cho `FPS` đồ họa Unity | **`0` vị trí dùng lẫn `khung hình` cho `Action-Log Frame`** |
| **`T05`** | `hồ chứa tập thưa`, `15 hồ chứa`, `pool`, `15 pools` | **`ComponentPool`** (cấu trúc **`Sparse-Set`**, gọi ngắn là **`Pool`**) | **`0` từ `hồ chứa` hay `15 pools` còn sót** |
| **`T06`** | `Tuyển mộ / tuyển mộ` trộn lẫn với `Chiêu mộ / chiêu mộ` | **`Gacha`** (`ShopScouting`, `quay Gacha`) | **`0` từ `tuyển mộ / chiêu mộ` còn sót trong thân bài** |
| **`T07`** | `vận động viên` (`4` chỗ) và `nhân vật` (tiêu đề `3.1.4, 4.1.3`) trộn với `cầu thủ` (`44` chỗ) | **`cầu thủ`** (`18` cầu thủ, `6` khe cầu thủ); giữ `hình nhân vật` cho mỹ thuật 2D | **`0` từ `vận động viên` còn sót** |
| **`T08`** | `vỡ thể lực`, `vỡ đỡ bóng`, `miễn nhiễm đỡ văng` | **`Guard-Break Shank`** ($P_{\text{shank}}$) | **`0` từ `vỡ thể lực / vỡ đỡ bóng / đỡ văng` còn sót** |
| **`T09`** | `giao bóng tấn công hai giai đoạn`, `giao bóng tấn công hai pha`, `giao bóng 2 pha` | **`Attack Serve`** (phân biệt rõ với phát bóng cơ bản **`Serve`**) | **`0` cụm `giao bóng tấn công / giao bóng 2 pha` còn sót** |
| **`T10`** | `chuyển động chậm`, `cổng làm chậm 1/10`, `cổng chuyển động chậm 1/10`, `làm chậm thế giới`, `slow-mo` | **`Slow-Motion`** (`cổng Slow-Motion 1/10`, `pha Slow-Motion`) | **`0` cụm `chuyển động chậm / cổng làm chậm / làm chậm thế giới / slow-mo` còn sót** |
| **`T11`** | `thư viện thời gian chạy mô phỏng`, `bộ mô phỏng`, `lõi C++` (thiếu `20`); `12 cảnh màn hình / 12 cảnh / 12 cảnh (Scenes) / 12 màn hình` | **`Simulation Runtime` C++20** (giữ tên đề tài chính thức); **`12 Scene`** | **`0` cụm `thư viện thời gian chạy mô phỏng / bộ mô phỏng / lõi C++ thiếu 20 / 12 cảnh / 12 màn hình` còn sót** |
| **`T12`** | `phím cảm ứng`, `phím đỡ bóng`, `Chuyền hai dựng bóng bổng kiến tạo`, `` `data` (`4.772 B`) `` | **`nút cảm ứng` / `nút Bump` / `DedicatedSpike`**; **`Chuyền dựng bóng kiến tạo (Set)`**; **`` `data` / `NativeSimData` (`4.772 B`) ``** | **`0` cụm cũ còn sót** |
