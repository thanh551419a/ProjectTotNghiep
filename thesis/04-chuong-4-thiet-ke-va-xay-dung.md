# CHƯƠNG 4. THIẾT KẾ VÀ XÂY DỰNG HỆ THỐNG

Chương 4 trình bày các quyết định kiến trúc, mô hình toán học, thuật toán cốt lõi và kết quả xây dựng hệ thống. Trọng tâm học thuật lớn nhất của chương được đặt vào **Lõi mô phỏng C++20 và các thuật toán cơ học – vật lý bóng chuyền** (Mục 4.1.1, 4.1.2 và 4.3.5), tiếp nối bởi thiết kế kiến trúc **Tầng trình diễn tương tác trên Unity 6** (Mục 4.1.3, 4.1.4 và 4.1.6), **Giao diện tích hợp nhị phân C-ABI** (Mục 4.1.5) và tổng hợp kiến trúc của **Phân hệ Server** (Mục 4.2).

## 4.1. Thiết kế và xây dựng phần Game

### 4.1.1. Kiến trúc lõi mô phỏng và tổ chức các thành phần

#### a) Bài toán kiến trúc và định hướng tách rời bộ mô phỏng

Trong một hệ thống trò chơi vừa phục vụ người chơi thời gian thực trên nhiều nền tảng (Windows, Android), vừa cung cấp môi trường tái tạo dữ liệu và đánh giá đối thủ học máy (Bot AI), việc đặt trạng thái trận đấu bên trong các đối tượng cảnh (`GameObject` / `MonoBehaviour`) của công cụ đồ họa gây ra sự phụ thuộc chặt vào bộ lập lịch khung hình và bộ thu gom rác (GC). Để giải quyết tận gốc bài toán này, toàn bộ thế giới bóng chuyền được thiết kế thành một **thư viện thời gian chạy mô phỏng C++20 độc lập (*Simulation Runtime*)** tuân thủ nguyên lý luồng dữ liệu một chiều:

$$\text{Đầu vào thô} \longrightarrow \text{Ý định (Intent)} \longrightarrow \text{Hệ thống kiểm định ECS} \longrightarrow \text{Trạng thái có thẩm quyền} \longrightarrow \text{Bản chụp xuất ra}$$

Theo kiến trúc này, bộ dựng hình Unity, trình tái diễn nhật ký không giao diện hay bộ huấn luyện AI đều chỉ là các bộ thích nghi bên ngoài (*adapters*) gắn vào cùng một lõi tính toán. Hơn nữa, dữ liệu của một trận đấu được gom về một đơn vị lưu trữ cô lập theo định danh trận (hiện vận hành trên phân đoạn trận mặc định và định hướng mở rộng tự nhiên sang mô hình đa phân đoạn song song trên nhiều luồng công tác mà không chia sẻ biến toàn cục khả biến).

#### b) Tổ chức lưu trữ ECS tập thưa và sự phân tách Ý định – Trạng thái

Thay vì cấp phát rời rạc từng đối tượng cầu thủ hay quả bóng trên vùng nhớ động, lõi mô phỏng quản lý toàn bộ thực thể qua các định danh số nguyên cố định (gồm 6 khe vận động viên chia đều cho hai phe để phục vụ chế độ 1 đấu 1 hiện tại và dự phòng đội hình 3 đấu 3, cùng thực thể lưới và thực thể bóng) trên ba kho lưu trữ tách biệt theo vòng đời dữ liệu như thể hiện trên Hình 4.1.

![Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage.](../docs/diagrams/BD03_KienTrucECS_ComponentStorage.png)

*Hình 4.1. Biểu đồ lớp kiến trúc ECS, kho thành phần tập thưa ComponentStorage và kho ý định IntentStorage.*

Kiến trúc lưu trữ trên Hình 4.1 được xây dựng dựa trên ba quyết định kỹ thuật cốt lõi:

1. **Cấu trúc hồ chứa tập thưa (`ComponentPool<T>`) chi phí $O(1)$ không phân mảnh:** Mỗi loại thành phần được lưu trong một hồ chứa tập thưa gồm mảng ánh xạ chỉ mục thưa kết hợp hai mảng đặc liên tiếp (`denseEntities` và `denseComponents`). Mọi thao tác tra cứu, gắn mới hoặc gỡ thành phần bằng kỹ thuật hoán đổi phần tử cuối (*swap-back*) đều thực hiện trong thời gian hằng số $O(1)$ mà không phát sinh cấp phát vùng nhớ động trong suốt trận đấu. Khi tuần tự hóa trạng thái để kiểm thử, bộ xuất chỉ duyệt trên mảng đặc chứa dữ liệu thực tế, loại bỏ hoàn toàn các ô nhớ dư thừa.
2. **Phân tách ba tầng lưu trữ theo tần suất biến đổi:**
   - *Kho chỉ số trận đấu (`CharacterStatStorage`):* Lưu bốn chỉ số gốc (Tấn công, Phòng thủ, Tốc độ, Bật nhảy) gần như bất biến trong suốt trận.
   - *Kho trạng thái bền vững (`ComponentStorage`):* Là nơi duy nhất nắm giữ chân lý vật lý và luật đấu qua các nhịp, bao gồm các hồ chứa vị trí nhân vật, kích thước hộp va chạm, vị trí bóng, bộ đếm xung lực nhảy, tham số parabol của bóng, trạng thái hồi chiêu – thể lực, cùng ba bản ghi trạng thái cấp trận đấu (tỷ số – quyền giao bóng, bộ đếm chạm bóng trong pha và trạng thái vòng đời bóng). Việc tách riêng hồ chứa vị trí bóng khỏi hồ chứa vị trí nhân vật là chủ đích thiết kế giúp các hệ thống động học cầu thủ duyệt thẳng qua mảng đặc nhân vật mà không tốn lệnh rẽ nhánh lọc thực thể bóng.
   - *Kho ý định tạm thời (`IntentStorage`):* Chỉ chứa các yêu cầu di chuyển ngang, ý định hành động tức thời và vector vận tốc rơi của riêng nhịp hiện tại. Kho này luôn được xóa sạch ở đầu mỗi nhịp mới.
3. **Bất biến một điểm ghi (*Single-Commit Discipline*):** Không một bộ thu nhận đầu vào nào từ người chơi hay từ `AIInputSystem` được phép ghi trực tiếp vào tọa độ nhân vật, tham số đường bay hay điểm số. Mọi tác nhân điều khiển đều buộc phải phát sinh bản ghi `CharacterIntent`; chỉ các hệ thống tích hợp vật lý ở nửa sau của chu trình nhịp mới có quyền cập nhật `ComponentStorage` sau khi đã kiểm tra toàn bộ ràng buộc luật và hồi chiêu.

#### c) Vòng lặp bước thời gian cố định 60 Hz và tính tất định

Để loại bỏ sự phụ thuộc vào tốc độ quét màn hình (60 Hz, 90 Hz hay 120 Hz trên các dòng điện thoại khác nhau), bộ điều phối mô phỏng khóa chặt bước thời gian vật lý cố định $\Delta t = 1/60\text{ s}$ ($\approx 16,67\text{ ms}$). Mọi phép tích hợp vị trí đều tính trực tiếp theo đơn vị mô phỏng trên mỗi nhịp, còn thời gian hồi chiêu tính theo mili-giây cố định $\Delta t \times 1000$. Chu trình thực thi chi tiết của một nhịp mô phỏng được mô tả trên Hình 4.2 và tổng quát hóa bằng mã giả tại **Thuật toán 4.1**.

![Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS.](../docs/diagrams/BD04_ChuTrinhTick60Hz_ThuTuHeThongECS.png)

*Hình 4.2. Biểu đồ hoạt động chu trình Nhịp mô phỏng 60 Hz và thứ tự thực thi 16 bước hệ thống ECS.*

Thiết kế bốn pha trên Hình 4.2 giải quyết hai vấn đề tinh tế của mô phỏng trò chơi hành động trước khi đi vào trình tự mã giả tại **Thuật toán 4.1**:
- **Đồng bộ hóa chuyển động chậm toàn thế giới (*Full-World Slow-Motion Gate*):** Khi cú đập hợp lệ kích hoạt hiệu ứng nhấn mạnh khoảnh khắc chạm bóng (167 ms với hệ số chia nhịp $D_{\text{slow}} = 10$), thay vì thu nhỏ $\Delta t$ gây sai lệch bước tích phân parabol, cổng kiểm soát chỉ thực thi 1 nhịp vật lý chuẩn trên mỗi 10 nhịp đồng hồ và đóng băng đồng bộ cầu thủ, bóng cùng bộ đếm hồi chiêu ở 9 nhịp còn lại. Bộ chốt đầu vào vẫn ghi nhận thao tác nhấn mới của người chơi trong các nhịp đóng băng để không bỏ lỡ phản xạ phòng thủ, đồng thời xóa bộ đếm về 0 ngay khi bóng chạm sàn.
- **Giải quyết phản xạ va chạm trước bước cam kết tọa độ:** Hệ thống phản xạ va chạm lưới chạy *trước* bước dịch chuyển bóng, phối hợp với cơ chế kẹp biên quét ngang ở nhịp liền trước để bảo đảm chỉ có duy nhất Pha D thay đổi `PositionComponent`.

```text
Thuật toán 4.1: Chu trình một nhịp mô phỏng tất định 60 Hz (UpdateTick)
Đầu vào / Đầu ra: Trạng thái bền vững S_t, phím bấm u_t (dt = 1/60 s) -> S_{t+1} và Snapshot
-----------------------------------------------------------------------------------------------
1.  if MatchReachedTargetScore(S_t.matchState) then MarkFinished(S_t); return FreezeSnapshot(S_t)
2.  LatchRawPlayerInput(u_t)                                // Lưu phím nhấn mới cả trong nhịp slow-mo
3.  if S_t.slowMoRemaining > 0 then
4.      S_t.slowMoRemaining <- S_t.slowMoRemaining - 1
5.      if (S_t.slowMoRemaining mod D_slow) != 0 then return ExportSnapshot(S_t)
6.  IntentStorage.Clear(); FramePreparationSystem(S_t)      // Pha B: Chuẩn bị pha & thu thập ý định
7.  PlayerInputSystem(u_t, S_t) -> IntentStorage.characterIntent[PLAYER]
8.  AIInputSystem(S_t)          -> IntentStorage.characterIntent[OPPONENT]
9.  UpdateActionCooldownAndStaminaRecovery(S_t, dt)
10. JumpStartSystem(IntentStorage, S_t); RebuildSpatialCache(S_t)   // Pha C: Động học & quỹ đạo
11. UpdateTrajectoryFromIntent(IntentStorage, S_t)          // Kiểm định chạm bóng, sinh (a, b, c, v_x)
12. UpdateTrajectoryByCollision(S_t); VelocityIntentSystem(S_t)
13. ApplyCharacterKinematics(IntentStorage, S_t, dt)        // Pha D: Cam kết tọa độ & xét luật đấu
14. ApplyBallTrajectoryAndSweptNetClamp(S_t)
15. GameRuleEvaluationSystem(S_t); S_t.frameNumber <- S_t.frameNumber + 1
16. return ExportSnapshot(S_t)
```

---

### 4.1.2. Thiết kế xử lý hành động, vật lý và luật thi đấu

Mục này trình bày bốn nhóm thuật toán cốt lõi tạo nên chiều sâu chiến thuật và độ ổn định vật lý của lõi mô phỏng C++20.

#### a) Động học nhảy hai pha phi tuyến từng khúc, cổng đập bóng 80% và giao bóng tấn công

**Bài toán đặt ra:** Nếu mô phỏng cú nhảy của vận động viên bằng gia tốc trọng trường hằng số từ lúc rời mặt đất, vận tốc đầu pha vừa phải khiến cảm giác bật nhảy thiếu sức bứt phá, trong khi việc cho phép thực hiện lệnh đập bóng (`Spike`) ngay khi vừa nhấc chân khỏi sàn tạo ra các pha đập bóng sát đất phi thực tế. Ngược lại, nếu đặt ngưỡng khóa độ cao đập bóng ở mức cao trên cung parabol trọng trường thông thường, những cầu thủ mới có chỉ số bật nhảy thấp sẽ có khoảng thời gian lưu không trên ngưỡng quá ngắn để người chơi kịp nhấn nút trên màn hình cảm ứng.

**Mô hình toán học và giải pháp đề xuất:** Hệ thống thiết kế mô hình **động học nhảy hai pha vận tốc từng khúc đối xứng kết hợp khoảng treo đỉnh (*Two-Phase Piecewise Kinematics with Apex Hang*)**, neo trực tiếp vào chỉ số bật nhảy $J$ của cầu thủ. Với mức sàn tối thiểu $J_{\min} = 100$, mốc chuẩn $J_{\text{base}} = 170$ (ứng với thời gian bay lên chuẩn $T_{\text{base}} = 0,45\text{ s}$) và mốc tham chiếu trần $J_{\max} = 200$ (ứng với tầm cao cực đại $H_{\max} = 4,00\text{ m}$ của đỉnh hộp biên cầu thủ có chiều cao $h_c$), thời gian pha bay lên $T_{\text{up}}(J)$ và độ dịch chuyển cực đại của chân cầu thủ $\Delta Y_{\max}(J, h_c)$ được xác định bởi:

$$T_{\text{up}}(J) = T_{\text{base}} \cdot \frac{\max(J, J_{\min})}{J_{\text{base}}}, \qquad \Delta Y_{\max}(J, h_c) = \frac{\max(J, J_{\min})}{J_{\max}}\left(H_{\max}\cdot s_{\text{px}} - \frac{h_c}{2}\right) \tag{4.1}$$

Thay vì dùng một vận tốc duy nhất, khoảng thời gian bay lên $T_{\text{up}}$ được chia tại điểm gãy $(\alpha_t = 0,70;\; \alpha_h = 0,80)$:
- **Pha bứt tốc đầu cú nhảy ($70\%$ thời gian đầu):** Cầu thủ đi hết $80\%$ độ cao cực đại với vận tốc lớn $v_{\text{fast}} = \frac{0,80\,\Delta Y_{\max}}{0,70\,T_{\text{up}}}$, nhanh chóng đưa nhân vật vượt qua mặt lưới.
- **Pha giảm tốc cận đỉnh ($30\%$ thời gian cuối) và Treo đỉnh ($T_{\text{hang}} = 0,10\text{ s}$, tương ứng 6 nhịp):** Cầu thủ đi nốt $20\%$ độ cao còn lại với vận tốc chậm hơn $v_{\text{slow}} = \frac{0,20\,\Delta Y_{\max}}{0,30\,T_{\text{up}}} = \frac{7}{12}v_{\text{fast}}$, sau đó giữ nguyên độ cao cực đại trong $T_{\text{hang}} = 0,10\text{ s}$ trước khi rơi xuống theo hai pha đối xứng ($T_{\text{down}} = T_{\text{up}}$, chậm ở $20\%$ đỉnh đầu và rơi nhanh ở $80\%$ cuối về mặt sàn $y_{\min}$).

Điểm thiết kế quan trọng là **ngưỡng mở khóa lệnh đập bóng trên không** được đặt trùng khít với điểm gãy $\alpha_h = 80\%$ độ cao cực đại ($y \ge y_{\min} + 0,80\,\Delta Y_{\max}$), đồng thời thời gian hồi chiêu cơ sở của động tác bật nhảy cũng được neo đúng bằng $0,70 \times 450\text{ ms} = 315\text{ ms}$. Nhờ sự đồng bộ này, tổng cửa sổ thời gian hợp lệ $W_{\text{hit}}(J)$ mà cầu thủ lưu lại trong vùng được phép đập bóng $[80\%, 100\%]$ (gồm pha cận đỉnh khi lên, pha treo đỉnh và pha cận đỉnh khi xuống) tuân theo công thức tuyến tính tường minh:

$$W_{\text{hit}}(J) = 2(1 - \alpha_t)T_{\text{up}}(J) + T_{\text{hang}} = 0,60\,T_{\text{up}}(J) + 0,10\text{ (giây)} \tag{4.2}$$

Khi cầu thủ thực hiện cú đập trúng bóng trên không, hệ thống lập tức hủy phần xung lực bay lên còn dư (*ascent cancellation*) để chuyển sang pha tiếp đất tự nhiên, ngăn hiện tượng nhân vật tiếp tục trôi lên sau khi đã vung tay dứt điểm. Bảng 4.1 định lượng các thông số động học nhảy tính từ công thức (4.1)–(4.2) ở ba mốc chỉ số tiêu biểu.

**Bảng 4.1. Phân tích động học nhảy hai pha và cửa sổ thời gian đập bóng hợp lệ theo chỉ số bật nhảy**

| Chỉ số bật nhảy ($J$) | Thời gian bay lên $T_{\text{up}}$ (s) | Thời điểm đạt ngưỡng đập 80% ($0,70\,T_{\text{up}}$) | Tổng thời gian lưu không $2T_{\text{up}} + T_{\text{hang}}$ (s) | Cửa sổ đập bóng hợp lệ $W_{\text{hit}}$ trong vùng $[80\%, 100\%]$ (s) | Ý nghĩa cân bằng gameplay |
|---:|---:|---:|---:|---:|---|
| **100** (Tân thủ) | 0,265 s (~16 nhịp) | 0,185 s | 0,630 s | **0,259 s** (~15,5 nhịp) | Vẫn bảo đảm trên 250 ms phản xạ cho người chơi mới nhờ khoảng treo đỉnh 0,10 s. |
| **170** (Mốc chuẩn) | 0,450 s (27 nhịp) | 0,315 s | 1,000 s | **0,370 s** (~22,2 nhịp) | Khớp chính xác mốc hồi chiêu chuẩn 450 ms và ngưỡng bật nhảy uy lực. |
| **200** (Đỉnh cao) | 0,529 s (~32 nhịp) | 0,371 s | 1,159 s | **0,418 s** (~25,1 nhịp) | Mở rộng tầm với tới 4,00 m và kéo dài thời gian chọn góc đánh trên không thêm 61% so với tân thủ. |

Song song với cú nhảy trên sân, cơ chế **giao bóng tấn công hai giai đoạn (*Two-Phase Hold-Bump Attack Serve*)** mở rộng chiều sâu mở đầu pha bóng: ở trạng thái chuẩn bị phát bóng (`stateFrame = 0`), khi người chơi nhấn giữ phím đỡ bóng, lõi mô phỏng phát ý định `PrepareAttackServe` để nội suy tuyến tính bộ tham số tung bóng $(a, c)$ từ cung thấp tới cung cao qua $N_{\text{step}} = 60$ nhịp (1,00 giây giữ phím) trong khi vẫn giữ bóng trên tay tung ($v_x = 0$). Ngay khi nhả phím (`LaunchAttackServe`), bóng được phóng lên không ở trạng thái bóng sống (`stateFrame = -1`) với quyền chạm gần nhất gán cho người giao bóng nhưng giữ bộ đếm chạm của đội bằng $0$. Quy tắc biên đặc biệt cho phép người giao bóng **bật nhảy từ sau vạch cuối sân 9 m bay vượt vào trong sân trên không** để đập trái bóng vừa tung (nâng số chạm lên 1); nếu cầu thủ rơi xuống mặt sàn mà chưa chạm bóng (`touchCount = 0`), vị trí ngang lập tức bị kẹp lùi về vạch 9 m để ngăn hành vi lợi dụng tung bóng để xâm nhập sân sớm.

#### b) Mô hình đánh đổi chiến thuật giữa thể lực phòng thủ và trượt cứu bóng hai pha

**Bài toán đặt ra:** Nếu động tác đỡ bước một (`Bump`) luôn thành công vô điều kiện trước mọi cú đập mạnh, bên phòng thủ có thể đứng yên chịu trận vô hạn khiến chỉ số Tấn công và Phòng thủ mất giá trị đối kháng; nhưng nếu khóa cứng nhân vật mỗi lần bấm trượt nút đỡ bóng, trải nghiệm điều khiển sẽ trở nên nặng nề.

**Mô hình toán học và giải pháp đề xuất:** Trước hết, thời gian hồi chiêu 300 ms của động tác `Bump` được thiết kế **chỉ kích hoạt khi có tiếp xúc thực sự với quả bóng**, giúp người chơi bấm đón sớm không bị phạt khóa di chuyển. Thứ hai, mỗi cầu thủ có bể thể lực tối đa gắn với chỉ số Phòng thủ $S_{\max} = \max(\text{DEF}, 50)$. Khi đỡ trực diện cú đánh từ đối phương có vận tốc quy đổi $|V_{\text{km/h}}|$, lượng thể lực tiêu hao $\Delta S$ tỷ lệ thuận với uy lực bóng:

$$\Delta S = 20 \cdot \frac{|V_{\text{km/h}}|}{120}, \qquad r_S = \frac{S_{\text{sau}}}{S_{\max}} \in [0, 1] \tag{4.3}$$

Khi tỷ lệ thể lực còn lại $r_S$ suy giảm, tốc độ chạy ngang suy giảm tuyến tính trong đoạn $[0,65;\, 1,00]$ và sức bật hiệu dụng suy giảm trong đoạn $[0,75;\, 1,00]$. Đặc biệt, khi thể lực sau pha đỡ tụt xuống dưới ngưỡng an toàn $r_{\text{th}} = 0,65$, xác suất **vỡ thể lực làm bóng văng lỗi ra ngoài biên sau lưng (*Guard-Break Shank*)** tăng tuyến tính theo hàm:

$$P_{\text{shank}}(r_S) = \begin{cases} 0, & \text{nếu } r_S \ge 0,65 \\ 1 - \dfrac{r_S}{0,65}, & \text{nếu } 0 \le r_S < 0,65 \end{cases} \tag{4.4}$$

Để tạo lối thoát kỹ năng khi cạn thể lực hoặc bóng rơi xa tầm đứng, kỹ thuật **trượt cứu bóng (`Slide`)** gồm hai pha liên tiếp trong 750 ms: $60\%$ đầu (450 ms) lao ngang sát sàn ở tốc độ $1,65\times$ tốc độ cơ sở kèm hộp va chạm xoay ngang mở rộng mà **không tốn thể lực và miễn nhiễm đỡ văng**; $40\%$ cuối (300 ms) nằm trượt hồi tư thế đứng dậy. Luồng xử lý tích hợp động học và thể lực được thể hiện trên Hình 4.3 và tóm tắt tại **Thuật toán 4.2**.

![Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật.](../docs/diagrams/BD06_XuLyInput_HanhDong_DiChuyen_NhanVat.png)

*Hình 4.3. Biểu đồ hoạt động xử lý đầu vào, hành động, thể lực và di chuyển nhân vật.*

```text
Thuật toán 4.2: Kiểm định hành động cầu thủ, nhảy hai pha và giải quyết thể lực phòng thủ
Đầu vào / Đầu ra: Ý định (moveX, intent), cầu thủ C_e, bóng B -> Cập nhật C_e và quỹ đạo B
-----------------------------------------------------------------------------------------------
1.  if C_e.isGrounded and C_e.cooldownMs <= 0 then
2.      if intent == Jump then
3.          J_eff <- max(J_min, C_e.jumpStat * Lerp(0.75, 1.00, C_e.staminaRatio))
4.          InitTwoPhaseJump(C_e, T_up(J_eff), DeltaY_max(J_eff, C_e.height))
5.      else if intent == Slide then StartTwoPhaseSlide(C_e, 750 ms, moveRatio = 0.60, mult = 1.65)
6.  else if (not C_e.isGrounded) and C_e.cooldownMs <= 0 and IsAirStrike(intent) then
7.      if (C_e.pos.y - y_min) >= 0.80 * C_e.maxJumpDisp and InShoulderPolarFan(C_e, B) then
8.          CancelRemainingJumpAscent(C_e); ApplyForwardSpikeTrajectory(B, intent, C_e.attackStat)
9.          C_e.cooldownMs <- 450 ms; TriggerWorldSlowMotion(10 ticks)
10. if intent == Bump and CheckContactAABB(C_e, B) then
11.     if LastHitterIsOpponent(B, C_e) then
12.         DrainStamina(C_e, 20 * (abs(B.speedKmh) / 120))
13.         if C_e.staminaRatio < 0.65 and Random01() < (1 - C_e.staminaRatio / 0.65) then
14.             ApplyOutwardShankParabola(B); C_e.cooldownMs <- 300 ms; return
15.     ApplyDefensiveBumpParabola(B); C_e.cooldownMs <- 300 ms   // Chỉ hồi chiêu khi chạm bóng
```

#### c) Khởi tạo parabol an toàn số học, bắt tay quét lưới mỏng và nảy sàn hai giai đoạn

**Bài toán đặt ra:** Khi mô phỏng quả bóng bay với tốc độ đập lớn (tới trên 90 px/nhịp) tương tác với tấm lưới giữa sân chỉ dày $8,0\text{ px}$ ($0,10\text{ m}$, trải trên đoạn $[1366,0;\, 1374,0]$ và cao tới $y_{\text{net}} = 489,0\text{ px}$), ba lỗi số học và hình học nghiêm trọng rất dễ xuất hiện:
1. *Lỗi miền căn bậc hai (`NaN`):* Với các cú đập chúi gắt có cấu hình hạ thấp đỉnh cung bóng một tỷ lệ phần trăm (`decreaseC`), nếu thực hiện phép hạ đỉnh *sau* bước kẹp đỉnh $c \ge y_0$, giá trị $c$ mới có thể tụt xuống thấp hơn tung độ điểm chạm $y_0$, làm biểu thức $(y_0 - c)/a$ trong công thức (2.3) nhận giá trị âm (vì $a < 0$) và sinh nghiệm `NaN` làm hỏng toàn bộ tọa độ trận đấu.
2. *Hiện tượng xuyên lưới (*tunneling*):* Với quả bóng rộng $w_b = 28,8\text{ px}$, dải hoành độ góc dưới-trái của bóng gây giao cắt với lưới chỉ rộng $[x_{L}, x_{R}] = [1337,2;\, 1374,0]$ (bề rộng $36,8\text{ px}$). Một cú đập có $|v_x| = 60\text{ px/nhịp}$ sẽ nhảy vọt từ bên trái $x_t < 1337,2$ sang thẳng bên phải $x_{t+1} > 1374,0$ chỉ trong một nhịp, bỏ qua hoàn toàn phép kiểm tra hộp biên AABB rời rạc.
3. *Kẹt góc trên của lưới (*upper-corner deadlock*):* Khi bóng sượt qua sát góc trên của lưới, việc phân loại sai giữa va chạm băng trên (bóng nảy vồng tiếp sang sân đối phương) và va chạm mặt bên (bóng dội ngược lại sân nhà) hoặc đặt bóng nằm ngoài hộp biên sau khi kẹp sẽ khiến hệ thống phản xạ không kích hoạt hoặc kẹt lặp vô hạn.

**Mô hình toán học và thuật toán giải quyết:** Lõi mô phỏng xử lý triệt để cả ba bài toán bằng chuỗi quy tắc giải tích khép kín (Hình 4.4 và **Thuật toán 4.3**):

- **Tâm quạt tọa độ cực tại khớp vai và khởi tạo parabol không thể sinh `NaN`:** Khi xét chạm bóng đập trên không, gốc quy chiếu của cầu thủ được tịnh tiến từ tâm thân người ($0,50\,h_c$) lên khớp vai ($0,78\,h_c$), phân vùng khoảng cách chuẩn hóa $d \in [16\%, 48\%]h_c$ và góc quạt $\theta \in [-25^\circ, 135^\circ]$ thành ma trận tra cứu tham số $(a_{\text{raw}}, v_{0}, \text{decreaseC})$, sau đó biến đổi theo chỉ số Tấn công (tăng vận tốc ngang, duỗi thoải độ mở $a$ và hạ nhẹ đỉnh $c$ khi $\text{ATK} > 100$). Quy tắc bất biến số học được áp đặt là **luôn trừ lượng hạ đỉnh `decreaseC` trước, rồi mới thực hiện phép kẹp trần dưới** $c \leftarrow \max(c_{\text{raw}}(1 - \delta_c),\, y_0)$. Nhờ vậy, bất đẳng thức $y_0 - c \le 0$ với $a < 0$ luôn đúng tuyệt đối trên tập số thực dấu phẩy động, triệt tiêu hoàn toàn nguy cơ xuất hiện `NaN`.
- **Giao thức bắt tay đoạn quét liên tục (*Swept Segment-to-AABB Handshake*):** Trong bước tích hợp đường bay từ $(x_t, y_t)$ sang $(x_{t+1}, y_{t+1})$ với $x_{\text{enter}} = \min(x_t, x_{t+1})$ và $x_{\text{exit}} = \max(x_t, x_{t+1})$, nếu đoạn quét $[x_{\text{enter}}, x_{\text{exit}}]$ giao với dải lưới mở rộng $[x_L, x_R] = [1337,2;\, 1374,0]$, hệ thống nội suy tung độ bóng tại biên vào của vùng lưới. Nếu quỹ đạo cắt ở độ cao dưới đỉnh lưới ($y < y_{\text{net}}$), thay vì cho bóng bay xuyên qua, bộ tích hợp **kẹp tọa độ bóng lùi $\varepsilon = 0,05\text{ px}$ vào bên trong dải hộp biên lưới** ($[1337,25;\, 1373,95]$): trường hợp đi từ phía trên xuống mặt băng đỉnh ($y_t \ge y_{\text{net}}$ và tung độ tại điểm vào $\ge y_{\text{net}}$) thì neo tại đỉnh $y = y_{\text{net}}$; trường hợp đập vào thân lưới thì neo tại mép biên ngang với $y \le y_{\text{net}} - 0,2$. Phép kẹp lệch trong $\varepsilon = 0,05\text{ px}$ này đóng vai trò một *tín hiệu bắt tay hình học*: ở đầu nhịp kế tiếp, phép xét `CheckAABB` trong hệ thống phản xạ va chạm chắc chắn trả về `true`, từ đó phân loại mặt va chạm theo tiêu chuẩn **độ xuyên lấp cực tiểu** ($\text{overlapTop} \le \text{overlapSide} \Rightarrow$ nảy parabol qua băng trên; ngược lại $\Rightarrow$ đảo dấu $v_x$ dội ngược khỏi mặt bên).
![Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm.](../docs/diagrams/BD07_QuyDaoBong_VaChamLuoi_NaySan_TinhDiem.png)

*Hình 4.4. Biểu đồ hoạt động tính toán quỹ đạo bóng parabol, xét va chạm lưới quét ngang, nảy sàn hai giai đoạn và chấm điểm.*

Ngay khi bóng chạm sàn ($y \le y_{\min}$) ở trạng thái bóng sống trên Hình 4.4, điểm số được ghi nhận tức thời nhưng quả bóng chuyển sang cửa sổ đếm lùi $N_{\text{fly}} = 50$ nhịp nảy tự nhiên với hệ số giữ vận tốc ngang $\eta = 0,55$ mỗi lần chạm đất. Để phản ánh đúng động năng của cú đập cực mạnh có $|v_x| > k = 57,6\text{ px/nhịp}$ (vốn có cung bay dẹt, tức $c$ ban đầu thấp), đỉnh nảy $c_{\text{new}}$ tuân theo mô hình hai giai đoạn trước khi trình bày gộp tại **Thuật toán 4.3**:

$$c_{\text{new}} = \begin{cases} \max(c, y_{\min}) + \dfrac{|v_x|}{k}\cdot M_{\text{bounce}}, & \text{nếu } |v_x| > k \;\text{ (Giai đoạn 1: bật nảy giải phóng động năng đập)} \\[6pt] y_{\min} + (c - y_{\min})\cdot \eta, & \text{nếu } |v_x| \le k \;\text{ (Giai đoạn 2: tắt dần độ cao tới khi lăn sát sàn)} \end{cases} \tag{4.5}$$

với $M_{\text{bounce}} = 120,0\text{ px}$ và $v_x \leftarrow \eta\, v_x$; khi đếm lùi về $0$, tham số quỹ đạo được xóa sạch để gắn bóng về tay người giao pha mới.

```text
Thuật toán 4.3: Tích hợp quỹ đạo bóng parabol, bắt tay quét lưới mỏng và nảy sàn hai giai đoạn
Đầu vào / Đầu ra: Vị trí bóng (x_t, y_t), parabol (a, b, c, v_x), stateFrame -> (x_{t+1}, y_{t+1})
-----------------------------------------------------------------------------------------------
1.  if stateFrame == 0 or a == 0 then v_x <- 0; return
2.  x_next <- x_t + v_x;  y_next <- a * (x_next + b)^2 + c
3.  if max(x_t, x_next) > x_L and min(x_t, x_next) < x_R then       // Đoạn quét cắt dải lưới mỏng
4.      x_edge <- (v_x > 0) ? x_L : x_R;  y_at_edge <- a * (x_edge + b)^2 + c
5.      if min(y_t, y_next) < y_net and y_at_edge < y_net + eps_top then
6.          if y_t >= y_net and y_at_edge >= y_net then             // Neo 0.05 px vào băng đỉnh lưới
7.              x_next <- Clamp(x_next, x_L + 0.05, x_R - 0.05); y_next <- y_net
8.          else                                                    // Neo 0.05 px vào mặt bên lưới
9.              x_next <- (v_x > 0) ? (x_L + 0.05) : (x_R - 0.05); y_next <- min(y_at_edge, y_net - 0.20)
10. if y_next <= y_min then                                         // Nảy sàn hai giai đoạn hậu điểm
11.     y_next <- y_min
12.     if stateFrame > 0 then
13.         c <- (abs(v_x) > k) ? (max(c, y_min) + (abs(v_x)/k)*M_bounce) : (y_min + (c - y_min)*0.55)
14.         v_x <- 0.55 * v_x;  b <- -x_next + sgn(v_x) * sqrt((y_min - c) / a)
15. (x_{t+1}, y_{t+1}) <- (x_next, y_next)
```

#### d) Máy trạng thái vòng đời trận đấu, luật chấm điểm và tái diễn không giao diện

Toàn bộ diễn biến một trận đấu được điều phối bởi máy trạng thái hữu hạn thông qua biến trạng thái pha bóng `stateFrame` kết hợp bộ đếm chạm `RallyState` và bảng điểm `MatchState` (Hình 4.5):
- **Trạng thái chuẩn bị phát bóng (`stateFrame = 0` — `Reset`):** Đặt lại vị trí đội hình hai phe, xóa hồi chiêu, gắn bóng vào tay người giao bóng tại vạch cuối sân ($x = 330$ bên trái hoặc $x = 2410$ bên phải) và mở sẵn quỹ đạo dự báo giao bóng tấn công cơ sở.
- **Trạng thái bóng sống (`stateFrame = -1` — `Alive`):** Kích hoạt khi người giao thực hiện phát bóng thường hoặc nhả nút tung bóng tấn công. Mỗi lần một cầu thủ chạm bóng hợp lệ, nếu người chạm cùng phe với lần chạm trước thì `touchCount` tăng thêm 1, nếu khác phe (bóng đã sang sân) thì `touchCount` đặt lại về 1. Hệ thống đánh giá luật ngay cuối mỗi nhịp:
  - Nếu một phe để `touchCount > 3`, phe đối diện lập tức giành điểm.
  - Nếu bóng chạm mặt sàn ($y \le y_{\min}$), điểm số được phân định theo vùng hoành độ rơi so với tâm lưới $x_{\text{net}} = 1370$ và hai vạch biên dọc $[x_{\text{left,9m}}, x_{\text{right,9m}}] = [650, 2090]$: bóng rơi *trong sân đối phương* thì phe chạm bóng cuối ghi điểm; bóng rơi *ngoài biên* hoặc rơi *ngay trên phần sân nhà của người chạm cuối* thì đối phương ghi điểm.
- **Trạng thái hậu ghi điểm (`stateFrame = 50..1`) và Kết thúc trận (`Finished`):** Ngay khi có điểm, hệ thống cộng điểm, chuyển quyền giao bóng cho đội vừa ghi điểm, xóa chuyển động chậm và khởi động bộ đếm lùi 50 nhịp cho bóng nảy tự nhiên theo công thức (4.5) trước khi quay về `stateFrame = 0`. Khi điểm số một bên đạt ngưỡng mục tiêu, cổng kiểm tra đầu nhịp khóa trạng thái `finished = true` và công bố đội thắng cuộc.

![Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng.](../docs/diagrams/BD08_MayTrangThai_TranDau_PhaBong_NhanVat.png)

*Hình 4.5. Biểu đồ trạng thái vòng đời trận đấu và pha bóng trong lõi mô phỏng.*

**Ý nghĩa đối với tái diễn trận đấu không đầu (*Headless Match Reconstruction*) và huấn luyện AI:** Vì toàn bộ các thuật toán 4.1, 4.2 và 4.3 chỉ sử dụng số học dấu phẩy động tất định trên bước thời gian cố định $\Delta t = 1/60\text{ s}$ và không gọi bất kỳ hàm thời gian thực hay đối tượng đồ họa nào của Unity, một bản ghi trận đấu dài 3.000 nhịp (50 giây thi đấu) không cần lưu 3.000 bản chụp vật lý. Khi trình tái diễn không đầu nạp cùng cấu hình bốn chỉ số đầu trận, cùng hạt giống ngẫu nhiên cho biểu thức xác suất (4.4) và phát lại đúng chuỗi ý định theo chỉ số nhịp, lõi C++20 tái tạo chính xác từng tọa độ bóng $(x_t, y_t)$, điểm rơi $x_{\text{land}}$, thể lực $r_S$ và điểm chạm bóng với tốc độ hàng chục nghìn nhịp mỗi giây trên một nhân CPU, cung cấp nguồn dữ liệu sạch cho quy trình học bắt chước và tự chơi đối đầu của phân hệ AI.

---

### 4.1.3. Thiết kế nhân vật, đội hình và tiến trình người chơi

Ở tầng ứng dụng ngoài trận đấu, hệ thống tiến trình người chơi được thiết kế theo kiến trúc hướng dữ liệu cấu hình (*data-driven*): toàn bộ hồ sơ vận động viên, bảng trọng số chiêu mộ, biểu phí nâng cấp và thông số đối thủ của các màn chơi được tách thành các tệp JSON tĩnh nạp khi khởi chạy, tách rời dữ liệu cân bằng kinh tế khỏi mã lệnh giao diện. Quy mô và quy tắc nghiệp vụ của hệ thống tiến trình được tổng hợp tại Bảng 4.2.

**Bảng 4.2. Tổng hợp thiết kế hệ thống cầu thủ, kinh tế nâng cấp và chế độ chơi**

| Phân hệ nghiệp vụ | Cơ chế thiết kế và ràng buộc toàn vẹn | Quy mô triển khai |
|---|---|---|
| **Hồ sơ cầu thủ & Bậc hiếm** | Mỗi cầu thủ thuộc một vị trí chuyên môn, có bộ bốn chỉ số khởi điểm, trần từng chỉ số và tổng bể điểm tiềm năng tối đa tăng theo bậc hiếm. | 18 cầu thủ thuộc 3 vị trí (WS, MB, Se) trên 13 bậc hiếm (D- đến S). |
| **Nâng cấp & Ghép đá** | Kiểm tra kép cả trần từng chỉ số lẫn tổng bể điểm khi nâng bằng Vàng + EXP; dùng Đá nâng bậc cùng hạng mở mốc giới hạn và ghép đá tỷ lệ 3 đổi 1. | 4 chỉ số cơ bản (tự động tính OVR); 5 mốc nâng bậc (+1..+5); 13 hạng đá. |
| **Tuyển mộ (Gacha)** | Rút ngẫu nhiên có trọng số cho lượt lẻ và gói 10 lượt ưu đãi 10%; tự động quy đổi thẻ trùng sang đá nâng bậc và khóa bảo vệ cầu thủ cuối cùng đang ra sân. | Gói 1 lượt (50 Kim cương) và 10 lượt (450 Kim cương). |
| **Chiến dịch & Đấu cược** | Tích hợp 3 màn hướng dẫn tương tác đầu lộ trình PvE (luôn cấp 3 sao), nối tiếp bởi 8 màn chiến dịch chấm 1–3 sao theo hiệu số điểm và đấu trường cược nhân đôi. | 11 màn Chiến dịch PvE; 6 đối thủ Đấu trường (cược 3–10 Kim cương). |

Để bảo vệ dữ liệu tiến trình cục bộ trên thiết bị di động trước tình huống mất nguồn hoặc đóng ứng dụng đột ngột, tầng lưu trữ áp dụng giao thức **ghi tệp nguyên tử có bản sao lưu (`.tmp -> .bak -> main`)**: hồ sơ JSON mới luôn được ghi và xả bộ đệm hoàn chỉnh ra tệp tạm trước, sau đó tệp chính hợp lệ hiện tại được chuyển sang tệp dự phòng `.bak` rồi mới đổi tên tệp tạm thành tệp chính. Khi khởi động ứng dụng, nếu tệp chính không vượt qua bước kiểm tra cú pháp, hệ thống tự động khôi phục từ bản `.bak` gần nhất.

---

### 4.1.4. Thiết kế giao diện, điều khiển và hiệu ứng phản hồi

Tầng trình diễn trên Unity 6 được kiến trúc hóa như một **bộ quan sát phi trạng thái vật lý (*stateless gameplay observer*)**: Unity không chạy bộ giải va chạm `Rigidbody2D` cho bóng hay nhân vật, cũng không tự suy diễn trạng thái hoạt ảnh từ tọa độ hiển thị, mà tiêu thụ hoàn toàn các trường trạng thái đã được lõi C++20 kiểm định ở mỗi nhịp để điều khiển bốn thành phần trải nghiệm người chơi:

1. **Máy trạng thái điều khiển cảm ứng ngữ cảnh:** Phím hành động chính tự động chuyển ngữ cảnh giữa lệnh *Bật nhảy* khi chân chạm sàn và lệnh *Đập bóng* khi ở trên không, đồng thời khóa lệnh đập khi cầu thủ đang cầm bóng chờ giao (`stateFrame = 0`) để ngăn phát hoạt ảnh sai luật. Để giải quyết bài toán chọn ba mức lực đập (bỏ nhỏ, tiêu chuẩn, đập mạnh) mà không làm chật màn hình điện thoại, bộ thu nhận đầu vào phân biệt giữa thao tác *chạm nhả nhanh* (thực thi ngay chế độ đập hiện hành) và thao tác *nhấn giữ trên 0,22 giây kèm vuốt chọn hướng* (đổi chế độ lực đập trực quan mà không làm cướp cò cú đánh khi nhả ngón tay). Chế độ tạm dừng hai tầng cũng cho phép người chơi kéo thả vị trí và thay đổi tỷ lệ kích thước cụm phím cảm ứng linh hoạt.
2. **Đồng bộ hoạt ảnh nhân vật với dòng thời gian thị giác độc lập:** Mã hoạt ảnh (`animId`), phần trăm hồi chiêu và phần trăm thể lực của từng cầu thủ được truyền trực tiếp từ lõi C++ sang bộ điều khiển hoạt ảnh của Unity. Đặc biệt, trong 167 ms diễn ra chuyển động chậm toàn thế giới (khi lõi vật lý giảm xuống $1/10$ tốc độ để tạo điểm nhấn cú đập), nếu khóa cứng tốc độ phát hoạt ảnh theo cùng tỷ lệ $1/10$ thì hình ảnh nhân vật trên màn hình sẽ bị khựng rời rạc; do đó tầng trình diễn tách riêng dòng thời gian làm chậm vừa phải cho bộ phát hoạt ảnh để chuyển động vung tay vẫn mượt mà, đồng thời đặt lại sạch toàn bộ trạng thái hoạt ảnh khi chuyển cảnh nhằm triệt tiêu hiện tượng lưu dư ảnh giữa hai màn chơi.
3. **Hệ thống máy quay ảo kép và phản hồi nghe nhìn:** Hai máy quay ảo Cinemachine phối hợp tự động dựa trên trường hành động chạm bóng gần nhất (`lastAct`) do lõi C++ xuất ra: thu phóng gần ($0,80\times$ khung nhìn) trong giai đoạn chuẩn bị giao bóng, đỡ bước một và chuyền dựng để người chơi dễ căn góc đánh; mở rộng toàn cảnh ($1,00\times$) khi phát bóng hoặc đập bóng để bao quát trọn vệt bay tốc độ cao; và chuyển mượt sang máy quay cận cảnh trong khoảnh khắc đập bóng chuyển động chậm rồi lập tức trả về góc rộng ngay khi bóng chạm sàn. Đi kèm là đường chấm dự báo quỹ đạo giao bóng đọc trực tiếp tham số $(a, b, c)$ từ lõi C++, hiệu ứng sóng chấn động – bụi sàn tại điểm nổ bóng và bộ trộn âm thanh đa kênh không ngắt tiếng.
4. **Tổ chức cảnh hướng dẫn trực quan và bản địa hóa Việt – Anh:** Trên ba cảnh hướng dẫn tương tác, toàn bộ hộp thoại chỉ dẫn cỡ chữ lớn phù hợp với màn hình di động cùng hình bóng nét viền (*outline silhouette*) gợi ý vị trí đứng được bố trí trực tiếp trên cây phân cấp của cảnh thay vì sinh ngầm bằng mã lệnh, kết hợp bảng từ điển song ngữ cho phép đổi tức thời Tiếng Việt $\leftrightarrow$ Tiếng Anh trên toàn bộ 12 màn hình. Kết quả hiển thị trực quan của hệ thống phản hồi quỹ đạo – chấn động – thông số đập bóng, chuyển đổi nút ngữ cảnh và hộp thoại tạm dừng trong trận đấu được minh họa trên Hình 4.6.

![Hình 4.6. Phản hồi thị giác trực tiếp trên sân (vệt đuôi bóng, sóng chấn động sàn, thông số vận tốc – độ cao chạm, nút ngữ cảnh SPIKE) và hộp thoại Tạm dừng.](../docs/screenshots/composites/FIG05_PhanHoiQuyDao_TocDoDap_Va_TamDung.png)

*Hình 4.6. Phản hồi thị giác trực tiếp trên sân (vệt đuôi bóng, sóng chấn động sàn, thông số vận tốc – độ cao chạm, nút ngữ cảnh SPIKE) và hộp thoại Tạm dừng.*

---

### 4.1.5. Thiết kế lưu trữ dữ liệu và kết nối C++ - Unity

Ranh giới kết nối giữa môi trường quản lý bộ nhớ C# của Unity 6 và thư viện mã gốc C++20 `SpikeCrossCore` ở tần số 60 lần/giây được thực hiện thông qua **Hợp đồng giao diện nhị phân C (C-ABI)** kết hợp kiến trúc **bảng trạng thái hai bộ đệm (*Double-Buffered Snapshot Table*)** như thể hiện trên biểu đồ tuần tự Hình 4.7.

![Hình 4.7. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6.](../docs/diagrams/BD05_GiaoTiepABI_Unity_Cpp_VaTrinhDien.png)

*Hình 4.7. Biểu đồ tuần tự giao tiếp qua Hợp đồng giao diện nhị phân C (C-ABI) và cập nhật Tầng trình diễn Unity 6.*

Cơ chế giao tiếp trên Hình 4.7 được tóm lược ở mức kiến trúc tại Bảng 4.3 và vận hành chặt chẽ trên ba nguyên tắc (chi tiết bố cục độ lệch byte, danh mục nguyên mẫu hàm `extern "C"` và bảng mã hành động được đặt tại Phụ lục A.1 – A.3):

**Bảng 4.3. Tóm tắt kiến trúc hợp đồng dữ liệu nhị phân C-ABI giữa Unity 6 và lõi C++20**

| Khối dữ liệu giao tiếp | Chiều truyền & Tần suất | Nội dung ngữ nghĩa mức kiến trúc | Đặc tính quản lý bộ nhớ |
|---|---|---|---|
| **Gói lệnh đầu vào (`Input`)** | Unity C# $\rightarrow$ C++20 (60 Hz) | Số lượng phím đang kích hoạt và mảng cố định tối đa 8 mã thao tác trong nhịp. | Bản ghi phẳng 36 B truyền theo giá trị, 0 cấp phát động. |
| **Bản ghi thực thể (`SimEntityData`)** | Nằm trong bản chụp C++20 $\rightarrow$ Unity | Hộp biên, vận tốc, cờ chạm đất và vùng `union` đa hình (tham số parabol cho bóng hoặc hoạt ảnh – hồi chiêu – thể lực cho cầu thủ). | Bản ghi phẳng 156 B căn chỉnh 4 byte đồng nhất đa nền tảng. |
| **Bản chụp toàn trận (`NativeSimData`)** | C++20 $\rightarrow$ Unity C# (60 Hz) | Trạng thái 4 thực thể hoạt động trên sân, tỷ số, lượt giao, bộ đếm slow-mo và độ cao điểm đập bóng. | Bản ghi phẳng 4.772 B ghi trực tiếp vào bảng hai bộ đệm, 0 B GC/nhịp. |

1. **Hợp đồng dữ liệu phẳng không sinh rác bộ nhớ:** Toàn bộ các cấu trúc trong Bảng 4.3 chỉ chứa kiểu số nguyên và số thực dấu phẩy động kích thước cố định được kiểm chứng tĩnh bằng `static_assert` lúc biên dịch. Vì không sử dụng chuỗi ký tự động hay con trỏ đối tượng quản lý, mỗi lần gọi P/Invoke ở nhịp 60 Hz thực hiện sao chép khối nhớ cố định mà không phát sinh bất kỳ đối tượng nào trên bộ thu gom rác (GC) của C#.
2. **Luồng cập nhật hai bộ đệm một nhà sản xuất – nhiều bộ tiêu thụ:** Ở đầu mỗi nhịp cố định, bộ điều phối mô phỏng phía Unity thu thập trạng thái phím bấm từ bộ thích nghi đầu vào, gọi hàm `Get_data` xuống lõi C++20 để nhận bản chụp mới ghi vào *bộ đệm sau* của `SimulationDataTable`, rồi thực hiện hoán đổi nguyên tử thành *bộ đệm trước* đã công bố. Sau bước hoán đổi này, các bộ trình diễn phía Unity lần lượt đọc chỉ-đọc (*read-only*) từ bản chụp đã công bố theo thứ tự tất định: bộ đọc thực thể cập nhật vị trí và hoạt ảnh trước, tiếp theo là bộ hiệu ứng bóng – âm thanh, hệ thống máy quay và cuối cùng là giao diện bảng điểm HUD.
3. **Tương thích nhị phân đa nền tảng:** Cùng một giao diện C-ABI được biên dịch thành thư viện liên kết động `SpikeCrossCore.dll` trên Windows (`x86_64`, đồng thời hỗ trợ nạp qua bản sao bóng để cập nhật nóng trong quá trình phát triển trên Editor) và thư viện chia sẻ `libSpikeCrossCore.so` qua Android NDK (`arm64-v8a`) liên kết trực tiếp với mã C++ sinh bởi Unity IL2CPP trên điện thoại.

---

### 4.1.6. Kết quả xây dựng và đóng gói trò chơi

Từ nguồn mã C++20 và dự án Unity 6 thống nhất, sản phẩm được đóng gói hoàn chỉnh trên cả hai nền tảng mục tiêu là máy tính Windows (`x86_64`) và thiết bị di động Android (`arm64-v8a` APK với bộ biên dịch AOT IL2CPP), bao gồm đầy đủ 12 cảnh màn hình chia làm 7 cảnh sảnh – tiến trình ngoài trận và 5 cảnh sân thi đấu – hướng dẫn tương tác (danh mục chỉ số đóng gói 12 cảnh xem tại Phụ lục A.5).

Một quyết định kỹ thuật quan trọng trong khâu đóng gói đa nền tảng là **chuyển dữ liệu hình học mặt sân phối cảnh 2,5D sang cấu hình JSON nạp lúc chạy**: thay vì phụ thuộc vào việc tuần tự hóa trực tiếp các thành phần lưới tứ giác tùy biến vào tệp cảnh nhị phân của Unity (vốn dễ gây lỗi giải tuần tự hóa dữ liệu cảnh ở luồng nạp trước của Android IL2CPP), toàn bộ tọa độ đỉnh, màu sắc và thứ tự lớp vẽ đã căn chỉnh của bốn cảnh sân đấu được trích xuất thành các tài nguyên văn bản JSON độc lập đóng gói sẵn trong ứng dụng. Khi nạp cảnh, hệ thống khởi tạo lại lưới mặt sân một cách tất định và lũy đẳng, bảo toàn tuyệt đối diện mạo sân đấu trên cả Windows lẫn điện thoại Android.

---

## 4.2. Thiết kế và xây dựng phần Server

*(Ghi chú phạm vi: Nội dung mục 4.2 tổng hợp kiến trúc từ báo cáo kỹ thuật nhánh Server; cấu hình chỉ mục và tham số vận hành chi tiết đặt tại Phụ lục B).*

### 4.2.1. Kiến trúc server và giao thức truyền log

Dịch vụ thu thập nhật ký được xây dựng bằng Java 17 theo kiến trúc ba lớp tách biệt luồng ghi và luồng đọc: (1) **tầng tiếp nhận** dùng nhóm luồng cố định (`FixedThreadPool`) giải mã bản tin UTF-8 và kiểm duyệt lược đồ `Start`, `Action`, `End`; (2) **tầng lưu trữ bền vững** ghi lũy đẳng vào MongoDB kết hợp bộ ghi dự phòng ra tệp dòng JSON (`.jsonl`) khi cơ sở dữ liệu tạm gián đoạn; và (3) **tầng API chỉ đọc** xác thực bằng khóa `X-API-Key` cấp dữ liệu phân trang cho hệ thống huấn luyện AI. Luồng tương tác toàn trình từ ứng dụng khách qua máy chủ tới trình tái diễn không giao diện được thể hiện trên Hình 4.8.

![Hình 4.8. Biểu đồ tuần tự luồng thu thập nhật ký thao tác Start / Action / End, chống trùng MongoDB, ghi dự phòng và tái tạo dữ liệu không đầu.](../docs/diagrams/BD09_ThuThapLog_StartActionEnd_VaTaiTaoHeadless.png)

*Hình 4.8. Biểu đồ tuần tự luồng thu thập nhật ký thao tác Start / Action / End, chống trùng MongoDB, ghi dự phòng và tái tạo dữ liệu không đầu.*

### 4.2.2. Thiết kế cơ sở dữ liệu và quan hệ thực thể

Cơ sở dữ liệu **MongoDB 8.0** tách dữ liệu thành hai tập hợp liên kết qua `match_id` để tránh giới hạn kích thước tài liệu BSON 16 MB và giảm tranh chấp khi chèn từng lô khung hình, như tóm tắt tại Bảng 4.4.

**Bảng 4.4. Mô hình hai tập hợp dữ liệu và hệ thống chỉ mục trên MongoDB (theo thiết kế nhánh Server)**

| Tập hợp | Trường dữ liệu lưu trữ chính | Chỉ mục chính | Vai trò kiến trúc |
|---|---|---|---|
| **`matches`** | `match_id`, `user_id`, `status` (`started`, `ended`, `abandoned`), chỉ số `player` và `bot`, tỷ số cuối trận, tổng số khung và dấu thời gian. | Chỉ mục duy nhất trên `match_id`; chỉ mục phụ trên `status`, `created_at`. | Định danh duy nhất mỗi trận; lọc nhanh các trận đã hoàn tất cho nhánh AI và rà quét trận bỏ dở. |
| **`frames`** | `match_id`, số thứ tự nhịp `frame`, cặp thao tác `{action, move}` của `player` và `bot`. | Chỉ mục duy nhất ghép trên cặp `(match_id, frame)`. | Chặn tự động mọi khung hình gửi trùng ngay tại tầng lưu trữ và tăng tốc đọc phân trang theo thứ tự nhịp. |

### 4.2.3. Xử lý tiếp nhận, lưu CSV và nhập MySQL

*(Ghi chú đối chiếu đề cương: Tiêu đề giữ theo khung đề cương nhóm; thiết kế thực tế sử dụng tệp dự phòng `.jsonl` và cơ sở dữ liệu MongoDB).* Khi gói tin hợp lệ đi vào tầng lưu trữ, gói `Start` thực hiện `upsert` hồ sơ trận kèm bốn chỉ số hai bên; gói `Action` chèn lô tài liệu vào `frames` với chế độ không thứ tự (`ordered = false`); và gói `End` cập nhật điểm số chung cuộc đồng thời chuyển trạng thái trận sang `ended`.

### 4.2.4. Chống trùng và phục hồi khi cơ sở dữ liệu gián đoạn

Nhờ chỉ mục duy nhất ghép `(match_id, frame)` kết hợp chèn lô không thứ tự, khi gặp gói `Action` gửi lặp từ mạng di động, MongoDB chỉ bỏ qua các khung hình trùng khóa và vẫn ghi trọn vẹn các khung mới trong cùng lô. Trường hợp MongoDB ngừng phản hồi, gói tin được nối vào tệp `.jsonl` trên đĩa (`OK_PENDING`) để tiến trình nền định kỳ nhập lại các tệp đã đóng vào cơ sở dữ liệu sau khi kết nối khôi phục.

### 4.2.5. Cài đặt, cấu hình và triển khai trên VPS

Dịch vụ được đóng gói dạng JAR độc lập vận hành cùng MongoDB 8.0 trên máy chủ ảo **VPS Ubuntu 24.04** (2 vCPU, 2 GB RAM), giới hạn vùng nhớ Java Heap 512 MB và bộ đệm cơ sở dữ liệu ~0,5 GB, giám sát tự khởi động lại bằng `systemd`, khóa cổng cơ sở dữ liệu nội bộ qua tường lửa và tách toàn bộ thông tin nhạy cảm ra tệp cấu hình ngoài (Phụ lục B.3).

---

## 4.3. Thiết kế và xây dựng phần AI

### 4.3.1. Thiết kế tập dữ liệu, đặc trưng và nhãn hành động

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.2. Xây dựng pipeline tiền xử lý và huấn luyện

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.3. Xây dựng chuyên gia quy tắc và vòng học bắt chước

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.4. Thiết kế bot lai và các luật kiểm tra an toàn

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.5. Xuất và tích hợp mô hình vào game C++

*(Ghi chú phạm vi: Quy trình xuất mô hình từ Python thuộc phần việc của thành viên AI; tiểu mục này trình bày thiết kế kiến trúc tiếp nhận và thực thi mô hình bên trong lõi mô phỏng C++20 của phân hệ Game).*

Trong chu trình 60 Hz của lõi mô phỏng (**Thuật toán 4.1**, dòng 13), `AIInputSystem` chỉ giao tiếp với phần còn lại của thế giới ECS thông qua việc đọc trạng thái hiện tại và ghi ra một bản ghi `CharacterIntent` cho cầu thủ đối phương. Bộ suy luận rừng ngẫu nhiên 100 cây viết bằng C++ thuần chỉ cần thực hiện các phép duyệt nút so sánh ngưỡng với chi phí dưới $0,05\text{ ms}$ mỗi nhịp (chiếm chưa tới $0,3\%$ ngân sách $16,67\text{ ms}$). Tuy nhiên, để có thể cập nhật mô hình huấn luyện mới từ máy chủ xuống ứng dụng di động mà không phải biên dịch lại thư viện gốc C++ hay gói APK, đồ án thiết kế kiến trúc nạp mô hình nhị phân động qua cổng C-ABI như trình bày trên Hình 4.9.

![Hình 4.9. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI.](../docs/diagrams/BD10_PhanPhoiModel_VaTichHopAIInputSystem.png)

*Hình 4.9. Biểu đồ tuần tự kiến trúc phân phối mô hình Random Forest nhị phân và tích hợp vào AIInputSystem qua C-ABI.*

Cơ chế tích hợp trên Hình 4.9 bảo đảm tính an toàn thời gian chạy thông qua ba lớp bảo vệ (quy cách khung tệp nhị phân phẳng `.srf` đặt tại Phụ lục A.4):
1. **Tuần tự hóa mảng phẳng thân thiện bộ nhớ đệm:** Toàn bộ 100 cây quyết định được đóng gói thành mảng phẳng các nút phân nhánh 12 byte và bảng xác suất lá liên tiếp (dung lượng ~3,4 MB chưa nén, ~1 MB khi truyền qua HTTPS), đi kèm phần đầu định danh phiên bản lược đồ đặc trưng và 20 cặp vector – đầu ra chuẩn (`Golden Test`).
2. **Tự kiểm chứng chéo trước khi hoán đổi nguyên tử:** Khi Unity tải tệp mô hình đã xác thực mã băm và truyền vùng đệm byte xuống C++ qua giao diện C-ABI, lõi C++ kiểm tra mã phiên bản đặc trưng và chạy đối chiếu ngay 20 mẫu `Golden Test`. Chỉ khi sai số xác suất tuyệt đối so với kết quả chuẩn Python nhỏ hơn $10^{-5}$ trên toàn bộ mẫu thử, con trỏ mô hình hoạt động trong `AIInputSystem` mới được hoán đổi ở ranh giới giữa hai nhịp mô phỏng.
3. **Suy luận lai có mặt nạ vật lý và tự động quay lui (*Fallback*):** Ở mỗi nhịp thi đấu, vector đặc trưng trích xuất từ `ComponentStorage` đi qua rừng cây để cho phân phối xác suất 9 hành động, sau đó nhân với mặt nạ kiểm tra hợp lệ vật lý (như cổng độ cao đập 80% và trạng thái hồi chiêu) trước khi phát sinh `CharacterIntent`. Nếu chưa có tệp mô hình ngoại vi hoặc tệp không khớp phiên bản vật lý, `AIInputSystem` tự động vận hành bằng bộ điều khiển quy tắc giải tích sẵn có, bảo đảm trận đấu luôn diễn ra liền mạch.

### 4.3.6. Cấu hình hành vi và độ khó của bot

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

### 4.3.7. Xây dựng công cụ tự chơi và đánh giá đối đầu

*(Nội dung chi tiết thuộc phạm vi thành viên phụ trách phân hệ AI — giữ nguyên đề mục để hợp nhất báo cáo nhóm).*

---

## 4.4. Tích hợp và trình diễn hệ thống

### 4.4.1. Kết quả kết nối giữa các phân hệ

Tại thời điểm hoàn thành báo cáo, ranh giới **Lõi mô phỏng C++20 $\leftrightarrow$ Tầng trình diễn Unity 6** đã được tích hợp hoàn chỉnh và đóng gói vận hành ổn định trên Windows cùng Android. Ở hai ranh giới liên phân hệ, nhóm đã hoàn tất đối chiếu kỹ thuật để thống nhất lược đồ nhật ký ba gói JSON truyền qua HTTPS REST API về kho chống trùng MongoDB của nhánh Server, đồng thời thiết lập hoàn chỉnh ranh giới `CharacterIntent` và giao thức nạp mô hình `.srf` có kiểm chứng `Golden Test` để sẵn sàng ghép nối mô hình Random Forest ngay sau bước huấn luyện lại trên bộ thông số vật lý hợp nhất.

### 4.4.2. Môi trường chạy và kịch bản trình diễn

Gói sản phẩm chạy độc lập trên máy tính Windows 10/11 (`x86_64`) và điện thoại Android (`arm64-v8a`) theo kịch bản trình diễn liên hoàn: khởi động sảnh chính và đổi tức thời ngôn ngữ Việt $\leftrightarrow$ Anh; chiêu mộ cầu thủ 10 lượt, nâng chỉ số, nâng bậc và ghép đá 3 đổi 1; vượt qua 3 màn hướng dẫn tương tác đầu chiến dịch PvE (nhận tự động 3 sao); thi đấu trận chính thức và trận đặt cược Kim cương có đầy đủ giao bóng tấn công hai pha, nhảy hai pha đập bóng chuyển động chậm, suy giảm thể lực, trượt cứu bóng và tùy chỉnh bố cục nút cảm ứng; cuối cùng khởi động lại ứng dụng để xác nhận tiến trình được khôi phục nguyên vẹn.

## 4.5. Kết luận chương

Chương 4 đã trình bày trọng tâm đóng góp kỹ thuật của đồ án thông qua kiến trúc lõi mô phỏng tất định C++20 ECS 60 Hz, các mô hình toán học và thuật toán nhảy hai pha, thể lực phòng thủ, quỹ đạo parabol không lỗi `NaN` cùng giao thức bắt tay quét lưới mỏng, kết hợp với tầng trình diễn phi trạng thái trên Unity 6, cầu nối nhị phân C-ABI hai bộ đệm và kiến trúc nạp mô hình AI an toàn. Tính đúng đắn và độ ổn định của toàn bộ các thiết kế này được kiểm chứng thực nghiệm tại Chương 5.
