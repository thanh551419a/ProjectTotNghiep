# 17 — GOOGLE PLAY CONSOLE APP ACCESS & REVIEWER INSTRUCTIONS

Tài liệu này cung cấp nội dung khai báo mục **Policy -> App content -> App access** và ghi chú gửi đội ngũ kiểm duyệt viên của Google Play (bằng tiếng Anh chuẩn theo quy trình xét duyệt quốc tế của Google Play, kèm bản giải nghĩa tiếng Việt cho doanh nghiệp).

---

## 1. Khai báo Mục `App Access` trên Google Play Console

- **Câu hỏi:** *Does your app have any restricted parts that require login credentials, memberships, location access, or other forms of authentication?*
- **Lựa chọn bắt buộc:**
  - `[x]` **`All functionality in my app is available without any access restrictions.`**
- **Căn cứ kỹ thuật từ mã nguồn:**
  - Trò chơi không có màn hình bắt buộc đăng nhập bằng tài khoản/mật khẩu, không chặn theo vùng địa lý IP, không khóa tính năng sau tường thu phí (paywall).
  - `FirebaseTelemetryService.cs` chỉ tự động tạo mã phiên ẩn danh ngầm qua `SignInAnonymouslyAsync()`; ngay cả khi môi trường máy ảo kiểm duyệt của Google không có mạng hoặc chặn Firebase, toàn bộ 12 Scene (MainMenu, Tutorial 1–3, PvE Campaign, PvP Arena vs AI, Shop Scouting, Player Management, Player Upgrade, Inventory) vẫn khởi chạy và chơi bình thường `100%` bằng dữ liệu cục bộ!

---

## 2. Văn bản Ghi chú Đính kèm cho Kiểm duyệt viên (Copy-Paste vào Ghi chú Release / Reviewer Notes nếu được hỏi)

### Bản Tiếng Anh (Dùng để điền trên Google Play Console)

```text
REVIEWER NOTES FOR [GAME_NAME]:

1. No Login Required:
   - All game modes and screens are immediately accessible upon launch without any username, password, phone number, or social login.
   - Background analytics/telemetry uses automatic Firebase Anonymous Authentication and degrades gracefully if offline.

2. Single-Player & Arena Mode Clarification ("PvP Arena"):
   - All matches in both "PvE Campaign" and "Arena / PvP Arena" are 1v1 skill-based volleyball matches played locally against deterministic AI bots (explicitly labeled "VS AI RIVAL" in-game).
   - No second human player or matchmaking wait time is required to test any mode.

3. Virtual Currencies & Scouting (Zero Real-Money Purchases):
   - All virtual currencies (Gold, Diamonds, and EXP) are earned 100% free through gameplay progression (clearing PvE stages and leveling up).
   - There are NO real-money in-app purchases (IAP), NO external payment links, and NO cash-out or real-world value exchange mechanisms anywhere in the app.
   - Character scouting drop rates (tiers D- through S) are transparently displayed inside the Scouting screen.

4. Quick Testing Path (2 minutes):
   - Tap "Tutorial" from the Main Menu to test the 3 interactive control lessons, OR tap "PvE Campaign" -> Stage 1 -> "Play" to immediately enter a full 60 Hz 2D volleyball match.
```

### Bản Giải nghĩa Tiếng Việt (Dành cho Doanh nghiệp Đối chiếu)

1. **Không yêu cầu tài khoản đăng nhập:** Mọi chế độ chơi mở sẵn ngay từ màn hình chính, không cần cấp tài khoản test cho Google.
2. **Làm rõ chế độ Đấu trường (`PvP Arena`):** Giải thích rõ với kiểm duyệt viên rằng đối thủ trong Đấu trường là **AI Rival** điều khiển bởi máy tính ngay trên thiết bị, nhờ đó kiểm duyệt viên không bị hiểu nhầm là tính năng ghép trận mạng đang lỗi hay thiếu người chơi, và luôn vào trận test được ngay lập tức.
3. **Làm rõ tiền tệ ảo Kim cương & Chiêu mộ nhân vật:** Khẳng định rõ Kim cương kiếm miễn phí 100% khi chơi, không có cổng thanh toán tiền thật ngoài luồng, không có quy đổi tiền thật và đã hiển thị bảng tỉ lệ rơi Gacha minh bạch.
4. **Đường dẫn kiểm thử nhanh trong 2 phút:** Chỉ dẫn đường đi ngắn nhất từ `Main Menu` vào `Tutorial` hoặc `PvE Campaign -> Stage 1` để rút ngắn thời gian duyệt bản phát hành.
