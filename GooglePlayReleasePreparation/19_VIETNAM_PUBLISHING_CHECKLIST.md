# 19 — VIETNAM GAME PUBLISHING LEGAL CHECKLIST (NGHỊ ĐỊNH `147/2024/NĐ-CP`)

> **LƯU Ý PHÁP LÝ:** Tài liệu này tổng hợp các yêu cầu kỹ thuật – vận hành đối với hoạt động phát hành trò chơi điện tử trên mạng tại lãnh thổ Việt Nam căn cứ theo **Nghị định số `147/2024/NĐ-CP`** của Chính phủ (có hiệu lực từ ngày `25/12/2024`). Doanh nghiệp sở hữu tài khoản Google Play Console Organization cần đối chiếu trực tiếp với bộ phận pháp chế của mình trước khi mở phân phối tại quốc gia **Việt Nam (`VN`)** trên Google Play.

---

## 1. Phân loại Kỹ thuật Trò chơi (`G1 / G2 / G3 / G4`) theo Điều 37 Nghị định `147/2024/NĐ-CP`

Nghị định `147/2024/NĐ-CP` phân loại trò chơi điện tử trên mạng theo hai trục: **(1) sự tương tác giữa nhiều người chơi với nhau** và **(2) sự tương tác giữa người chơi với hệ thống máy chủ trò chơi của doanh nghiệp**:

| Nhóm | Định nghĩa theo Điều 37 NĐ `147/2024/NĐ-CP` | Đối chiếu với Mã nguồn Thực tế của Dự án |
|---|---|---|
| **`G1`** | Có sự tương tác giữa nhiều người chơi với nhau **đồng thời** thông qua hệ thống máy chủ trò chơi của doanh nghiệp. | **KHÔNG THUỘC `G1`** — Mọi trận đấu trong `PvECampaign` và `PvPArena` đều chạy mô phỏng `1v1` cục bộ với AI Bot C++, không có ghép trận hay trao đổi trạng thái giữa 2 người chơi thật qua máy chủ. |
| **`G2`** | **Chỉ có sự tương tác giữa người chơi với hệ thống máy chủ trò chơi của doanh nghiệp** (không có tương tác giữa người chơi với nhau). | **THUỘC `G2` (Ở cấu hình hiện tại)** — Vì ứng dụng có kết nối tới hệ thống máy chủ đám mây/VPS của đơn vị vận hành (`Firebase Anonymous Auth`, `Cloud Firestore`, và `VPS HTTPS Log Server`) để nhận định danh `user_id` và gửi dữ liệu hoạt động/trận đấu. |
| **`G3`** | Có sự tương tác giữa nhiều người chơi với nhau nhưng không có sự tương tác giữa người chơi với hệ thống máy chủ của doanh nghiệp. | **KHÔNG THUỘC `G3`**. |
| **`G4`** | Trò chơi được tải về qua mạng, **không có** sự tương tác giữa người chơi với nhau và **không có** sự tương tác giữa người chơi với hệ thống máy chủ trò chơi của doanh nghiệp. | Chỉ thuộc `G4` nếu tắt hoàn toàn các kết nối máy chủ trò chơi (chơi offline thuần túy sau khi tải từ Google Play). |

> **Ý nghĩa thực tiễn cho Doanh nghiệp:**
> Trò chơi thuộc nhóm **`G2` (hoặc `G4`)** nên **KHÔNG phải xin Quyết định phê duyệt nội dung, kịch bản trò chơi `G1`** phức tạp, mà áp dụng thủ tục dành cho nhóm **`G2, G3, G4`**:
> 1. Doanh nghiệp có **Giấy chứng nhận cung cấp dịch vụ trò chơi điện tử trên mạng `G2, G3, G4`**.
> 2. Thực hiện thủ tục cấp **Giấy xác nhận thông báo phát hành trò chơi điện tử trên mạng `G2, G3, G4`** cho tựa game `[GAME_NAME]` trước khi chính thức mở tải tại thị trường Việt Nam.
> *(Trường hợp chưa hoàn tất giấy xác nhận tại Việt Nam ở đợt soft-launch đầu tiên, doanh nghiệp trên Google Play Console thường chọn phát hành thử nghiệm tại các quốc gia ngoài Việt Nam trước, và chỉ bật quốc gia `Vietnam` trên Google Play sau khi đã có mã số Giấy xác nhận thông báo phát hành).*

---

## 2. Checklist Yêu cầu Hiển thị & Kỹ thuật Trong Game Khi Phát hành Tại Việt Nam

Nếu doanh nghiệp bật phân phối tại thị trường **Việt Nam** trên Google Play Console, cần kiểm tra các yêu cầu bắt buộc sau của Nghị định `147/2024/NĐ-CP`:

### 2.1. Dán nhãn Phân loại Độ tuổi & Cảnh báo Sức khỏe `180 phút`
- [ ] **Phân loại độ tuổi theo chuẩn Việt Nam (`0+`, `12+`, `16+`, `18+`):**
  - Với nội dung thể thao bóng chuyền 2D không bạo lực, không yếu tố nhạy cảm, game phù hợp mức **`0+` (Mọi lứa tuổi)** hoặc **`12+`** (nếu giữ cơ chế đặt phí thách đấu/tuyển mộ).
  - Hiển thị rõ biểu tượng phân loại độ tuổi (ví dụ `12+`) và số Giấy xác nhận thông báo phát hành ở góc màn hình khởi động / `MainMenu` và trong mô tả cửa hàng tiếng Việt (`14_STORE_LISTING_VI.md`).
- [ ] **Dòng khuyến cáo bắt buộc trong game & trên giao diện tải:**
  - Hiển thị rõ ràng thông điệp:
    > **"Chơi quá 180 phút một ngày sẽ ảnh hưởng xấu đến sức khỏe."**
  - Vị trí hiển thị theo NĐ `147/2024/NĐ-CP`: trên màn hình khởi động/đăng nhập vào game và hiển thị định kỳ trong quá trình chơi (theo quy định hiển thị cảnh báo trong trò chơi).

### 2.2. Quản lý Vật phẩm Ảo & Tiền tệ Ảo (Điều 55 NĐ `147/2024/NĐ-CP`)
- [ ] Vật phẩm ảo, đơn vị ảo, điểm thưởng trong game (Vàng, Kim cương, EXP, thẻ cầu thủ, mảnh ghép):
  - Chỉ được sử dụng trong phạm vi trò chơi theo đúng mục đích đã báo cáo.
  - **Không phải là tài sản, không có giá trị quy đổi ngược thành tiền, thẻ thanh toán, phiếu mua hàng hoặc hiện vật có giá trị giao dịch bên ngoài trò chơi.**
  - **Không cho phép mua bán, trao đổi vật phẩm ảo/điểm thưởng giữa những người chơi với nhau.**
  - *(Đối chiếu mã nguồn hiện tại: **`ĐẠT 100%`** — hoàn toàn không có giao dịch giữa người chơi và không có bất kỳ cơ chế rút/đổi thưởng nào).*

### 2.3. Xác thực Người chơi & Quản lý Thời gian Chơi của Người Dưới `18` Tuổi (Đối chiếu Pháp chế Doanh nghiệp)
- [ ] Nghị định `147/2024/NĐ-CP` quy định các nghĩa vụ đối với doanh nghiệp phát hành game tại Việt Nam liên quan đến xác thực tài khoản người chơi bằng số điện thoại di động tại Việt Nam, lưu trữ thông tin người chơi và giới hạn thời gian chơi đối với người chơi dưới `18` tuổi (không quá `60 phút` cho một trò chơi và không quá `180 phút` một ngày cho tổng các trò chơi của cùng doanh nghiệp).
- [ ] **Hành động của Doanh nghiệp:** Bộ phận pháp chế của doanh nghiệp cần xác nhận phạm vi áp dụng cụ thể đối với nhóm trò chơi `G2` / `G4` không thu phí của công ty:
  - Nếu doanh nghiệp có sẵn **SDK Cổng Phát Hành Nội Bộ (Vietnam Publishing Compliance SDK: cảnh báo 180 phút, nhãn độ tuổi, xác thực SĐT / quản lý giờ chơi)** từng dùng cho các game đã phát hành trước đó trên tài khoản Organization, có thể tích hợp lớp overlay mỏng này ở nhánh `release/google-play` trước khi mở vùng Việt Nam.
  - Nếu doanh nghiệp phát hành quốc tế trước (chưa bật vùng `Vietnam` trong mục *Countries / Regions* của Google Play Console), game chưa chịu ràng buộc cấp giấy xác nhận phát hành nội địa cho tới khi mở phân phối tại Việt Nam.
