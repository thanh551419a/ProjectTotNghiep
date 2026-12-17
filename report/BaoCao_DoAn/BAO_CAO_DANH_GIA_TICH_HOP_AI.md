# BÁO CÁO ĐÁNH GIÁ MỨC ĐỘ SẴN SÀNG TÍCH HỢP HỆ THỐNG AI (`feat/dong` ↔ LÕI MÔ PHỎNG C++ & UNITY CLIENT)

**Đề tài:** Xây dựng game bóng chuyền 2D tích hợp bot AI học từ hành vi người chơi  
**Đối tượng phân tích:** Nhánh mã nguồn AI `origin/feat/dong` (commit `cc11596d`, dựa trên nền `e09bfa2`, cập nhật `23/10/2026`, liên kết kho huấn luyện `duydong0201/ProjectTotNghiep-AI`) đối chiếu với kiến trúc hiện hành trên nhánh chính (`core-os-lib/Source/` + `Unity 6 Presentation Layer`).  
**Phạm vi:** Phân tích kỹ thuật chỉ đọc (Read-Only Assessment); không sửa mã nguồn và không merge nhánh `feat/dong`.

---

## 1. Xác định chính xác bản chất toán học và định dạng dữ liệu của Mô hình AI

Để tránh nhầm lẫn khái niệm khi thiết kế giao diện truyền nhận giữa **Server → Unity → C-ABI → C++**, cần phân biệt rạch ròi 4 thực thể dữ liệu hoàn toàn khác nhau trong hệ thống:

1. **Vector đặc trưng trạng thái (Feature Vector — $\mathbf{x} \in \mathbb{R}^{21}$ hoặc $\mathbb{R}^{27}$):**
   - Là vector số thực `float[21]` (`MlFeaturesV1`) hoặc `float[27]` (`MlFeaturesV2`) biểu diễn trạng thái tức thời của trận đấu tại một khung hình dưới góc nhìn đã đối xứng hóa qua lưới (`x' = 2 * NET_X - x` với `NET_X = 1370.0f` khi Bot đứng sân phải).
   - Vector này **do lõi C++ tự trích xuất trực tiếp từ `ComponentStorage` ở mỗi tick `60 Hz`**, **không phải** dữ liệu tải từ Server về.
2. **Vector nhúng (Embedding Vector):**
   - Là biểu diễn không gian ẩn liên tục thường gặp trong mạng nơ-ron sâu (Deep Learning / Representation Learning) để mã hóa phong cách người chơi hoặc trạng thái tiềm ẩn.
   - **Xác nhận từ mã nguồn `origin/feat/dong`:** Hệ thống AI hiện tại **KHÔNG sử dụng mạng nơ-ron và KHÔNG tồn tại bất kỳ Embedding Vector nào**. Việc gọi dữ liệu mô hình nạp từ ngoài vào là "vector đã train" hay "embedding vector" là không chính xác về bản chất cấu trúc dữ liệu.
3. **Cấu trúc mô hình cây quyết định / rừng ngẫu nhiên đã huấn luyện (Trained Decision Tree / Random Forest Model Parameters):**
   - Trong `origin/feat/dong:Source/AI/Generated/spike_ai_action_random_forest.h` (`473.695` dòng mã C++, dung lượng tệp nguồn `~20 MB`), mô hình thực tế là một **Rừng ngẫu nhiên (`RandomForestClassifier` xuất từ `scikit-learn`)** gồm:
     - `kNumFeatures = 21` đặc trưng đầu vào (`MlFeaturesV1`).
     - `kNumClasses = 9` lớp hành động đầu ra (`"Bump"`, `"Jump"`, `"None"`, `"Serve"`, `"Set"`, `"Spike"`, `"SpikeLight"`, `"SpikeMedium"`, `"SpikeStrong"`).
     - `kNumTrees = 100` cây quyết định nhị phân (`kTree0` .. `kTree99`).
   - Mỗi cây quyết định $t \in \{0..99\}$ được biểu diễn bằng hai mảng tĩnh:
     - Mảng nút cấu trúc `struct Node { int left; int right; int feature; double threshold; }` (`24 byte/node` do căn chỉnh bộ nhớ `double`, trong đó `left == -1` đánh dấu nút lá; phép rẽ nhánh kiểm tra `static_cast<double>(x[node.feature]) <= node.threshold`).
     - Bảng phân phối xác suất tại từng nút `float proba[numNodes][9]` (`36 byte/node`, lưu xác suất hậu nghiệm của 9 lớp tại các nút lá).
   - Ngoài ra tệp header còn kèm `kNumGolden = 20` cặp vector kiểm chứng `(kGoldenX[20][21], kGoldenProba[20][9])` trong hàm `RunGoldenTest()` để đối soát sai số dấu phẩy động giữa Python (`scikit-learn`) và C++ (`<= 1e-5f`).
4. **Vector xác suất dự đoán đầu ra của mô hình (Output Action Probability Vector — $\mathbf{p} \in [0, 1]^9$):**
   - Hàm `PredictProba(const float* x, float* out)` duyệt 100 cây từ gốc đến lá và lấy trung bình cộng phân phối xác suất 9 lớp, sau đó `AIInputSystem` biến đổi tiếp thành một `CharacterIntent { float moveX; FinalIntent finalIntent; }`.

---

## 2. Đánh giá khả năng tích hợp Decision Tree / Random Forest vào `AIInputSystem`

### 2.1. Tính tương thích ở ranh giới kiến trúc ECS (`CharacterIntent`)
- **Rất thuận lợi về ranh giới kiến trúc:** Cả phiên bản hiện hành (`HEAD`) lẫn nhánh `feat/dong` đều tuân thủ nghiêm ngặt bất biến một chiều của lõi ECS:
  $$\text{ComponentStorage (Read-Only)} \longrightarrow \text{AIInputSystem::update()} \longrightarrow \text{IntentStorage::characterIntentPool[entity]}$$
  `AIInputSystem` không ghi trực tiếp vào `PositionComponent` hay `BallTrajectoryComponent`, mà chỉ phát sinh duy nhất `CharacterIntent { moveX, finalIntent }`.
- **Chi phí tính toán suy luận (Inference Latency) ở nhịp `60 Hz`:**
  - Một cây quyết định nhị phân cân bằng có độ sâu $D \approx 12..20$ chỉ cần tối đa ~20 phép so sánh `double` cho mỗi cây. Với `100` cây (`Random Forest`), một lần gọi `PredictProba` chỉ thực hiện khoảng `1.500–2.000` phép so sánh nhánh và `900` phép cộng `float` trên nút lá — tốn vài micro-giây trên CPU PC hoặc ARM64 di động, dư sức đáp ứng ngân sách `16,67 ms/tick` (`60 Hz`). Với **Decision Tree đơn lẻ** (`kNumTrees = 1`), chi phí giảm thêm 100 lần nhưng độ mượt phân phối xác suất khi lấy mẫu theo nhiệt độ (`temperature = 3.0`) sẽ kém hơn Random Forest.
- **Cơ chế điều khiển lai (Hybrid Rule + ML + Action Masking) trên nhánh `feat/dong`:**
  - **Di chuyển ngang (`moveX`):** Vẫn do bộ luật giải tích quyết định (đuổi theo `landingX` khi bóng qua lưới sạch sang sân mình, hoặc lùi về vị trí thủ thế `_readyX`). Mô hình ML **chỉ quyết định hành động đánh/nhảy (`finalIntent`)**, không xuất `moveX`.
  - **Lấy mẫu hành động có kiểm soát:** Khi nhân vật không bị khóa hồi chiêu (`remainTime <= 0`), mô hình tính xác suất 9 lớp. Nếu $P(\text{ra tay}) = 1 - P(\text{None}) > 0,3$, hệ thống làm phẳng phân phối theo nhiệt độ $T = 3,0$ ($w'_c = p_c^{1/T}$) để tránh suy biến vào một cú đánh duy nhất (`argmax` làm `SpikeMedium` chiếm tới `97,1%`), đồng thời cho phép mô hình tự quyết định bật nhảy sau cú `Set` khi $P(\text{Jump}) > 0,3$.
  - **Lớp mặt nạ an toàn vật lý (`Action Masking`):** Chặn mọi đề xuất bất hợp lệ của mô hình (chỉ `Serve` khi `stateFrame == 0` và đúng lượt giao; chỉ chạm bóng khi nằm trong `BallInDetectZone`; chỉ chọn cú `Spike*` nếu mô phỏng thử qua lưới sạch và rơi trong sân cách biên cuối ít nhất một bước bay — `safeSpikeMask`).
  - **Mở giới hạn số chạm cho Bot ML:** Nhánh `feat/dong` nâng giới hạn chạm của đội Bot từ `1` chạm (của Bot luật cũ) lên `MAX_TOUCH_PER_TEAM = 3` chạm để Bot có thể thực hiện chuỗi phối hợp `Bump/Set -> Jump -> Spike`.

---

## 3. Phân tích sự sai lệch môi trường vật lý giữa nhánh huấn luyện (`feat/dong`) và lõi Runtime hiện tại (`HEAD`)

Đây là **phát hiện kỹ thuật quan trọng nhất** của đợt đánh giá này: nhánh `feat/dong` được tách từ commit cũ `e09bfa2` (môi trường Axmol tháng 10/2026), trong khi lõi C++ hiện tại trên `HEAD` đã trải qua hàng loạt nâng cấp cơ học lớn. Như chính tác giả nhánh AI đã cảnh báo trong `docs/ai-changes/README.md` mục 6 (*"AIInputSystem và MlFeaturesV1 chép lại công thức của game để dự đoán. Sửa bên game mà không sửa theo thì bot dự đoán sai một cách âm thầm"*), hiện đang tồn tại **7 điểm bất tương thích vật lý trực tiếp**:

**Bảng 3.1. Các sai lệch vật lý và trạng thái giữa môi trường huấn luyện `feat/dong` và lõi C++ hiện hành (`HEAD`)**

| Thành phần cơ học | Môi trường nhánh AI (`origin/feat/dong`) | Lõi mô phỏng hiện tại (`HEAD` — Unity DLL/SO) | Hệ quả nếu ghép trực tiếp model cũ vào lõi hiện tại |
|---|---|---|---|
| **1. Kích thước bóng (`BallSize`)** | `0.21m × 80 = 16.8 × 16.8 px` (`MatchObjectConfig.h`). | `0.36m × 80 = 28.8 × 28.8 px` + trừ bán kính bóng trong `DetectPlayerBall`. | Bán kính va chạm lưới và vùng tiếp xúc bóng–nhân vật lệch `12 px`, làm `BallInDetectZone` và `CrossesNetCleanly` của AI tính sai biên chạm. |
| **2. Động học nhảy & Ngưỡng đập trên không `80%`** | Nhảy tuyến tính cố định `JUMP_FRAME = 30` ticks (`+19.62` tick đầu, `+9.81 px/tick` các tick sau), rơi `-9.81 px/tick`; **không có** khóa độ cao `80%` và **không phụ thuộc** chỉ số `Jump` của nhân vật. | Nhảy 2 pha phi tuyến theo chỉ số `Jump` (`BASE_JUMP_STAT = 170 -> 0.45s = 27 frames`, `70%` thời gian đầu lên `80%` độ cao + `0.10s` treo đỉnh `JUMP_APEX_HANG_TIME`), khóa cứng cú đập trên không khi chưa đạt `>= 80%` độ cao (`MIN_SPIKE_HEIGHT_RATIO = 0.80f`), cắt pha bay lên khi chạm bóng. | Hàm `FramesUntilAirContact()` của `feat/dong` dự đoán sai hoàn toàn thời điểm bấm `Jump` sau cú `Set`, khiến Bot bật nhảy lệch nhịp hoặc phát lệnh `Spike` khi chưa đủ `80%` độ cao nên bị lõi từ chối. |
| **3. Công thức quỹ đạo `Spike` & Hệ số `MultiplierReality`** | Quỹ đạo cố định theo hằng tĩnh `TrajectoryConfig` + `TestTrajectory::AttackPower` (`150/180`), `multiplierReality` chưa tồn tại (`= 1.0`). | Quỹ đạo biến thiên liên tục theo chỉ số `atk` thực của nhân vật (`Sim_SetCharacterStats`, `FIXED_V0_MULTIPLIER = 7.20f`, `ATK_APEX_DECAY_RATE`, `ATK_FLATTEN_GROWTH_RATE`) và nhân tỷ lệ với `multiplierReality = 2.0` từ `StreamingAssets/meta_config.json`! | `AttackOptions()`, `PredictAttackLandingX()` và `SpikeLandsInCourt()` trong `feat/dong` dùng bộ tham số cũ nên tính sai điểm rơi của cả 3 cú `SpikeLight/Medium/Strong`, làm mặt nạ `safeSpikeMask` chặn nhầm cú hợp lệ hoặc cho qua cú bay ra ngoài biên. |
| **4. Bán kính nhận bóng `Bump` & Hồi chiêu theo tiếp xúc** | `DISTANCE_DETECTION_BUMP = 60.0f` (%); thời gian hồi chiêu tĩnh (`150/200/300 ms`). | `DISTANCE_DETECTION_BUMP = 42.0f` (%); tâm đập dịch lên vai (`SPIKE_HEIGHT_PERCENT_CHANGE = 56.0f` với quạt góc `-25°..135°`); hồi chiêu động theo chỉ số nhảy và chỉ kích hoạt khi thực sự chạm bóng. | Mô hình và `BallInDetectZone(Bump)` tưởng bóng đã vào vùng `60%` nên ra lệnh `Bump` quá sớm ngoài vùng `42%`. |
| **5. Cơ chế Thể lực (`Stamina`), Vỡ bóng (`Shank`) & `Slide`** | **Chưa tồn tại** trong `feat/dong`. | Đỡ cú đập nặng làm tụt thể lực (`MaxStamina = DEF`), giảm tốc độ chạy tới `-35%`, giảm sức nhảy tới `-25%`, có xác suất đỡ văng lỗi ra biên khi thể lực `< 65%`, và có kỹ năng cứu bóng `Slide` tốn `0` thể lực. | Vector đặc trưng 21/27 chiều chưa có `self_stamina` / `opp_stamina`; tập nhãn 9 lớp của model chưa có lớp `"Slide"`. |
| **6. Giao bóng tấn công 2 pha (`Prepare/LaunchAttackServe`)** | Chưa tồn tại (`FinalIntent` chỉ từ `0..11`). | `FinalIntent` có thêm `PrepareAttackServe (13)` và `LaunchAttackServe (14)`; khi người chơi tung bóng giao tấn công, `stateFrame = Alive (-1)` nhưng `touchCount = 0`. | Khi người chơi thực hiện giao bóng tấn công, trạng thái `(BALL_ALIVE = 1, TOUCH_COUNT = 0)` là trạng thái ngoài phân phối (out-of-distribution) chưa từng xuất hiện trong tập huấn luyện cũ. |
| **7. Cổng chuyển động chậm (`Slow-Motion Gate`)** | Chưa tồn tại. | Đóng băng `9/10` nhịp (`167 ms`, hệ số `1/10`) khi `Spike` chạm bóng hợp lệ (thoát sớm trước bước `IntentStorage.clear()`). | Tương thích tự nhiên vì `AIInputSystem` đặt sau cổng Slow-Motion, nên chỉ chạy ở các nhịp thế giới thực sự tiến bước. |

**Kết luận về tính tương thích dữ liệu huấn luyện:** Mô hình `v10 vòng 2` trên nhánh `feat/dong` chứng minh phương pháp huấn luyện (Imitation Learning + DAgger + Self-Play với Chuyên gia + Hybrid Safety Masking) hoạt động hiệu quả trên vật lý cũ, nhưng **bắt buộc phải đồng bộ lại các hàm dự đoán vật lý trong `AIInputSystem` theo `SystemConf.h` mới và huấn luyện lại (retrain) mô hình trên lõi mô phỏng `HEAD` hiện tại** trước khi đưa vào bản phát hành Unity.

---

## 4. Đánh giá khả năng tải nhận và cập nhật nóng (Hot-Update) Mô hình từ Server qua Unity và C-ABI mà không đổi logic mô phỏng

### 4.1. Tại sao cơ chế `#include` biên dịch tĩnh hiện tại của `feat/dong` không hỗ trợ nhận model từ Server?
Trên nhánh `feat/dong`, mô hình Random Forest được xuất bằng `export_cpp.py` thành tệp header C++ `spike_ai_action_random_forest.h` (`~20 MB` mã nguồn, biên dịch cứng thành mảng hằng `constexpr` bên trong tệp thực thi `.dll`/`.so`). Cách làm này có hai hạn chế lớn khi đưa lên kiến trúc Client–Server–Unity:
1. **Không thể cập nhật model từ Server ở thời gian chạy (Runtime):** Muốn đổi model phải biên dịch lại `SpikeCrossCore.dll` và `libSpikeCrossCore.so`, sau đó đóng gói lại toàn bộ bản cài `.apk` Android để phát hành lại.
2. **Chi phí kích thước và bộ nhớ khi nhúng tĩnh:** Tệp header văn bản `~20 MB` làm tăng mạnh thời gian biên dịch C++ và kích thước nhị phân; hơn nữa, trong `kTree0..kTree99` hiện tại, bảng `proba[numNodes][9]` cấp phát cả cho các nút rẽ nhánh bên trong (vốn không bao giờ được đọc xác suất, chỉ nút lá `left == -1` mới được đọc) và dùng `double` 8 byte cho ngưỡng so sánh của các đặc trưng `float` 4 byte.

### 4.2. Thiết kế luồng truyền nhận và cập nhật động `Server → Unity → C-ABI → C++ → AIInputSystem` (Không sửa logic mô phỏng)

Kiến trúc hiện tại **hoàn toàn cho phép** nạp và thay thế nóng (hot-swap) mô hình Decision Tree / Random Forest ở thời gian chạy mà **không chạm vào bất kỳ hệ thống vật lý, quỹ đạo hay luật thi đấu nào**, thông qua thiết kế bộ giải mã cây phẳng (Flat Compact Forest Buffer) như sau:

1. **Định dạng tuần tự hóa mô hình tối ưu để truyền qua mạng (Binary `.srf` hoặc JSON/MsgPack nén `gzip`):**
   - Mỗi nút cây phẳng `CompactTreeNode` chỉ cần **`16 byte`** (`#pragma pack(4)`):
     - `int32_t left` (`-1` nếu là nút lá).
     - `int32_t rightOrLeafProbaOffset` (chỉ số nút con phải nếu là nút trong; hoặc chỉ số dòng trong bảng xác suất lá `leafProba` nếu `left == -1`).
     - `int32_t featureIndex` (`0..26`).
     - `float threshold` (4 byte `float32`, đồng nhất với `float x[kNumFeatures]`).
   - Với `100` cây × trung bình `~1.000` nút/cây (`~500` nút lá/cây):
     - Mảng nút: `100.000 × 16 B ≈ 1,60 MB`.
     - Bảng xác suất chỉ lưu cho **nút lá**: `50.000 × 9 × 4 B ≈ 1,80 MB` (hoặc lượng tử hóa `uint16_t` chỉ còn `0,90 MB`).
     - Tổng dung lượng nhị phân toàn bộ rừng 100 cây giảm từ `~20 MB` mã nguồn xuống chỉ còn **`~2,5–3,4 MB` RAM** (và khi nén `gzip` để tải qua HTTPS từ Server chỉ còn **`~0,6–1,0 MB`**!).
2. **Luồng dữ liệu đầu-cuối (`Server → Unity → C-ABI → C++ → AIInputSystem`):**
   - **Bước 1 (Server → Unity C#):** Server cung cấp endpoint phân phối model (ví dụ `GET /api/v1/models/latest` trả metadata `{ model_id, schema_version, sha256, download_url }` và tải gói nhị phân qua HTTPS). Unity lưu cache tệp model vào `Application.persistentDataPath/ai_models/<model_id>.srf` (kèm một bản mặc định đóng gói sẵn trong `StreamingAssets/` để chơi offline 100%).
   - **Bước 2 (Unity C# → C-ABI):** Giữa các trận đấu (hoặc trước khi gọi `Sim_Reset()`), Unity đọc mảng `byte[]` của tệp model, ghim con trỏ (`fixed (byte* ptr = bytes)`) và gọi hàm C-ABI mới:
     ```cpp
     SIM_API int32_t Sim_LoadAiModelFromMemory(const uint8_t* data, uint32_t byteLength);
     SIM_API int32_t Sim_ClearAiModel(void); // Quay về Bot luật cơ sở
     SIM_API int32_t Sim_GetLoadedAiModelVersion(char* outBuf, int32_t bufSize);
     ```
   - **Bước 3 (C++ Kiểm định & Hot-Swap nguyên tử):** Lõi C++ kiểm tra magic header, phiên bản lược đồ đặc trưng (`schema_version == 1` hoặc `2`), kích thước biên mảng (chống truy cập ngoài vùng nhớ `featureIndex < kNumFeatures`, chỉ số nút con hợp lệ, đồ thị không chu trình), chạy `RunGoldenTest()` nhúng ngay trong phần đầu tệp nhị phân. Nếu đạt `100%`, `SimulationRuntime` trỏ `std::shared_ptr<const RuntimeRandomForestModel>` sang bản mới; nếu tệp lỗi hoặc không có mạng, `AIInputSystem` tự động rơi về (fallback) chế độ Bot luật giải tích hiện có.
   - **Bước 4 (`AIInputSystem::update()` suy luận mỗi nhịp `60 Hz`):** Trích xuất vector đặc trưng `x` từ `ComponentStorage` → gọi `activeModel->PredictProba(x, proba)` trên vùng nhớ phẳng trong RAM → qua bộ lọc `Action Masking` vật lý mới → ghi `CharacterIntent` vào `IntentStorage`. Toàn bộ 15 bước còn lại của `SimulationRuntime::Update` không thay đổi một dòng lệnh nào.

---

## 5. Đánh giá khả năng tái tạo dữ liệu huấn luyện từ Log thao tác người chơi bằng Headless Simulation

Ý tưởng kiến trúc *"Client chỉ gửi log thao tác nhẹ (`Start`, `Action`, `End`) về Server; hệ thống huấn luyện AI tải log thao tác từ Server rồi chạy qua C++ Headless Simulation để tái tạo toàn bộ 37 cột trạng thái `DatasetLogger`"* là **khả thi về nguyên lý kiến trúc**, nhưng ở trạng thái hiện tại đang **chưa thể chạy khớp nếu không bổ sung 4 điều kiện tất định sau**:

1. **Tách biệt giữa `Headless/MatchRunner.cpp` hiện có và bộ `Headless Replay Runner` còn thiếu:**
   - `Headless/MatchRunner.cpp` trên nhánh `feat/dong` hiện là công cụ **tự chơi Bot-đấu-Bot (`BotRule` vs `MlBot`/`Expert`)** với `noInput{}` (chạy 20.000 frame trong ~0,3 giây), **chưa có bộ đọc chuỗi thao tác JSON (`Start`, `Action`, `End`) từ API Server để phát lại trận đấu của người chơi**.
2. **Mất mát thông tin chuyển đổi từ nút bấm thô sang `CharacterIntent` nếu schema gói `Action` không đồng bộ:**
   - Gói `Action` mục tiêu chỉ lưu mỗi frame 1 chuỗi `Action` và 1 chuỗi `Move` (`None | Left | Right`).
   - Trong khi đó, lõi C++ xử lý **cạnh lên (`pressedButtons`), trạng thái đang giữ (`holdingButtons`) và cạnh xuống (`releasedButtons`)** của từng nút (đặc biệt là giữ/thả nút `Bump` trong 60 bước để tích lực giao bóng tấn công 2 pha `PrepareAttackServe -> LaunchAttackServe`, hoặc nút ngữ cảnh `JumpSpike`).
   - Nếu Client ghi `FinalIntent` đã được lõi C++ chốt sau bước 3–4 (như `DatasetLogger` làm) thì khi Replay không thể đưa ngược vào `Sim_SetInput` như nút bấm thô, mà phải bơm vào một chế độ `ReplayIntentInjection`; ngược lại, nếu muốn Replay qua `Sim_SetInput(buttonMask)`, gói `Action` phải biểu diễn đầy đủ tổ hợp nút đang giữ ở frame đó (hoặc quy ước rõ `Action` là nút bấm đầu vào).
3. **Đồng bộ đầy đủ tham số đầu trận trong gói `Start`:**
   - Phải biết chính xác: `atk, def, speed, jump` kiểu `float` của cả hai bên, `multiplierReality` (`2.0`), `enableSpikeAssist` (`true`/`false`), `servingTeam` ban đầu, `targetScore` (`11` ở Meta hay `15` ở Exhibition) và `game_version` (mã commit lõi C++).
4. **Tính không tất định từ `std::rand()` của Bot trong trận gốc:**
   - Nếu phía Bot đã có quyết định được ghi sẵn trong `Action.Data[i].Bot` của log gửi về Server, thì khi Replay **phải phát lại trực tiếp thao tác `Bot` đã ghi trong log** thay vì gọi lại `AIInputSystem` với `std::rand()` (tránh hiện tượng một sai khác ngẫu nhiên ở frame $k$ làm toàn bộ quỹ đạo trận đấu từ frame $k+1$ phân kỳ hoàn toàn).

---

## 6. Tổng hợp mức độ sẵn sàng hiện tại và Danh mục thành phần còn thiếu

**Bảng 6.1. Đánh giá mức độ sẵn sàng theo từng lớp thành phần**

| Thành phần / Giao diện | Trạng thái hiện tại | Mức độ sẵn sàng |
|---|---|---|
| Ranh giới ECS `ComponentStorage -> AIInputSystem -> CharacterIntent` | Đã triển khai sạch ở cả `HEAD` và `feat/dong`. | **Sẵn sàng cao** |
| Bộ trích xuất đặc trưng `MlFeaturesV1` (21 chiều) / `MlFeaturesV2` (27 chiều) và bộ suy luận rừng ngẫu nhiên C++ | Đã triển khai và kiểm chứng `RunGoldenTest()` trên `feat/dong`. | **Đã có nguyên mẫu chạy tốt trên vật lý cũ** |
| Tương thích vật lý giữa model `feat/dong` và lõi C++ `HEAD` | Lệch 7 nhóm cơ học (`BallSize 28.8`, nhảy 2 pha + khóa `80%`, `atk` động + `multiplierReality=2.0`, `Bump 42%`, `Stamina/Shank`, `Slide`, `AttackServe`). | **Chưa tương thích — Cần đồng bộ công thức & huấn luyện lại** |
| Giao diện C-ABI nạp/cập nhật model động từ Unity (`Sim_LoadAiModelFromMemory`) | Chưa có trong `SimulationApi.h` / `SpikeNativeApi.h` (hiện `feat/dong` nhúng tĩnh header C++ `~20 MB`). | **Còn thiếu — Cần bổ sung** |
| API phân phối model từ Server xuống Unity Client | Báo cáo Server chỉ có 4 API `GET` đọc log cho nhóm AI (`Bảng 3.5`), **chưa có endpoint lưu trữ và phân phối tệp model đã huấn luyện** xuống Game Client. | **Còn thiếu — Cần bổ sung** |
| Trình tái tạo trạng thái Headless từ log JSON Server (`ReplayRunner`) | `MatchRunner.cpp` mới hỗ trợ tự chơi Bot-vs-Bot xuất CSV trực tiếp, chưa đọc JSON `Start/Action/End` từ Server. | **Còn thiếu — Cần bổ sung** |

---

## 7. Lộ trình tích hợp khuyến nghị (Recommended Integration Approach)

Để tích hợp thành công theo kiến trúc chuẩn mà không phá vỡ sự ổn định của bản game Unity/Android hiện tại, nhóm nên thực hiện tuần tự 4 bước kỹ thuật ở giai đoạn tích hợp tiếp theo:

1. **Bước 1 — Chuẩn hóa hợp đồng Log & Tái tạo Headless (`Client ↔ Server ↔ Replay`):**
   - Cập nhật `MatchRallyLogClient.cs` gửi đúng 3 gói `Start / Action / End` qua HTTPS (hoặc TCP bền vững theo thống nhất với nhóm Server), mở rộng danh sách `Action` trên Server bao phủ đủ 14 `FinalIntent` của C++.
   - Xây dựng `HeadlessReplayRunner` liên kết trực tiếp với `SpikeSimObjects` của nhánh `HEAD`, nhận gói `Start + chuỗi Action` của một trận để phát lại tất định (dùng cả thao tác `Player` và `Bot` đã ghi trong log) và xuất ra tệp CSV 37 cột chuẩn `DatasetLogger` cho pipeline Python.
2. **Bước 2 — Đồng bộ hóa bộ dự đoán vật lý & Mở rộng đặc trưng Schema v3 cho lõi `HEAD`:**
   - Cập nhật các hàm `AttackOptions()`, `DetectPercentAt()`, `FramesUntilAirContact()` và `SpikeLandsInCourt()` trong `AIInputSystem` gọi trực tiếp các hàm dùng chung của `SystemConfig` và `TrajectoryMath` (thay vì chép tay hằng số cũ), đảm bảo tự động khớp với `BallSize = 28.8`, nhảy 2 pha `80%`, chỉ số `atk/jump` động và `multiplierReality`.
   - Bổ sung đặc trưng thể lực (`self_stamina_pct`, `opp_stamina_pct`) và lớp hành động `"Slide"` khi huấn luyện lại mô hình Random Forest trên lõi mới.
3. **Bước 3 — Chuyển đổi định dạng xuất Model từ Header C++ `20 MB` sang Tệp nhị phân phẳng `.srf` (`~2,5 MB`):**
   - Viết thêm hàm `export_binary.py` bên kho Python để xuất cây phẳng `CompactTreeNode (16B)` + bảng xác suất lá + 20 mẫu `GoldenTest` kèm mã kiểm tra `CRC32/SHA-256`.
4. **Bước 4 — Bổ sung cổng C-ABI nạp Model trong RAM & Cơ chế Fallback an toàn:**
   - Thêm `Sim_LoadAiModelFromMemory(const uint8_t* ptr, uint32_t len)` vào `SimulationApi.h` và `SpikeNativeBridge.cs`.
   - Đóng gói sẵn 1 tệp model chuẩn đã qua kiểm thử vào `Assets/StreamingAssets/default_ai_model.srf` để game luôn chạy offline hoàn chỉnh; khi có kết nối mạng, Unity tải bản cập nhật model mới từ Server (qua HTTPS), xác thực chữ ký/kích thước và nạp nóng vào RAM trước khi bắt đầu trận mà không cần cập nhật lại APK.
