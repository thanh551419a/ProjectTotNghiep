# ĐẶC TẢ KIẾN TRÚC & BỘ MẪU LOG 3 ĐẦU RA CHO GAME BÓNG CHUYỀN 2D (`[GAME_NAME]`)

- **Đối chiếu chuẩn mẫu Công ty:** Google Spreadsheet `gid=682277213` (*Form chung 55–58 dòng: `Metadata` + `session_track` + `level_track (start/retry, in_progress 5s, end)` + `Mapping & Event Dictionary`*).
- **Đối chiếu mã nguồn thực tế:** `FirebaseTelemetryService.cs`, `FirebaseMatchLogReporter.cs`, `PveLogServerSink.cs`, `SpikeMetaSession.cs`, `SpikeInteractiveTutorialDirector.cs`, `SpikeMatchResultOverlay.cs`, `base_data.json`.
- **Trạng thái codebase:** `100% Read-Only Design` (giữ nguyên bản đóng băng bảo vệ đồ án; sẵn sàng cắm SDK công ty trên nhánh `release/google-play`).

---

## 1. Kiến trúc Tổng thể 3 Đầu Log (`SpikeTelemetryHub` — 1 Nguồn Sự kiện, 3 Bộ Chuyển đổi Độc lập)

Vì **3 hệ thống đích có mục đích sử dụng và giới hạn kỹ thuật hoàn toàn khác nhau**, tuyệt đối không gửi chung 1 cục JSON thô cho cả 3 nơi. Thay vào đó, client gom sự kiện tại một lớp điều phối trung tâm (`SpikeTelemetryHub`) và phân phối ra **3 Adapter (`ISink`)** chạy bất đồng bộ độc lập:

```mermaid
flowchart LR
    subgraph GameRuntime["Unity Client Runtime (60 Hz C++ Core + Meta UI)"]
        Sim["SimulationDataTable\n(60 Hz PhysicsTick, Score, Velocity, Stamina)"]
        Tut["SpikeInteractiveTutorialDirector\n(TutorialStage 1..3 Steps & Retries)"]
        Meta["SpikeMetaDataService & Routers\n(PvE, PvP Stake, Gacha, Upgrade, Pause)"]
        Hub["SpikeTelemetryHub\n(Unified Session & Attempt State)"]
    end

    subgraph Sinks["3 Đầu Ra Độc Lập (Non-Blocking Async Sinks)"]
        S1["Đầu 1: VPS Riêng (AI Training)\nPveLogServerSink (HTTPS -> MongoDB)\n• Gói Start / Action (1000 frames 60Hz) / End"]
        S2["Đầu 2: Server Công Ty (Company SDK)\nCompanyServerLogSink\n• Metadata (10 trường)\n• session_track\n• level_track (start/retry, in_progress 5s, end)\n• events[] pipe-delimited + result{}"]
        S3["Đầu 3: Firebase Công Ty (Analytics)\nCompanyFirebaseAnalyticsSink\n• Eventos phẳng <= 25 params, string <= 100 chars\n• Funnel: tutorial, level, currency, gacha, upgrade"]
    end

    Sim --> Hub
    Tut --> Hub
    Meta --> Hub
    Hub -->|"Frame-level 60 Hz"| S1
    Hub -->|"Semantic Events + 5s Snapshot"| S2
    Hub -->|"Flat Product/UA Events"| S3
```

### Bảng Phân tách Trách nhiệm 3 Đầu Ra

| Tiêu chí | Đầu 1: VPS Riêng (`pve-log-server`) | Đầu 2: Server Công ty (`Company SDK`) | Đầu 3: Firebase Công ty (`Firebase Analytics`) |
|---|---|---|---|
| **Mục đích cốt lõi** | Thu thập chuỗi thao tác vật lý `60 Hz` (`PhysicsTick`) để huấn luyện AI Bot (Decision Tree / Random Forest / DAgger) & Replay 1:1. | Báo cáo hành vi học/chơi chuẩn hóa theo **Form 58 dòng của công ty** (`session_track`, `level_track`, heartbeat `5s`). | Đo phễu người dùng (Retention, Funnel vượt ải, cân bằng kinh tế Vàng/Kim cương, Gacha, UA Marketing). |
| **Tần suất gửi** | Đầu trận (`Start`), mỗi `1,000` frame có thao tác (`Action`), cuối trận (`End`). | Mở/đóng phiên (`session_track`), đầu màn (`start/retry`), **định kỳ mỗi `5 giây`** (`in_progress`), cuối màn (`end`). | Theo từng sự kiện rời rạc (`screen_view`, `level_start`, `level_end`, `gacha_pull`, `spend_virtual_currency`, ...). |
| **Có gửi log từng frame 60 Hz không?** | **CÓ** (chỉ các `PhysicsTick` mà Player hoặc Bot có nhấn nút/di chuyển). | **KHÔNG TUYỆT ĐỐI** (quy tắc công ty cấm spam theo frame; chỉ ghi sự kiện có ý nghĩa `serve`, `spike`, `save`, `rally_point`, ...). | **KHÔNG TUYỆT ĐỐI** (Firebase giới hạn `500` loại event, `25` params/event, `100` ký tự/value). |
| **Định danh `user_id`** | Dùng chung `user_id` chính thức (ưu tiên UID từ SDK Công ty / Firebase Auth Công ty; fallback `dev_<24hex>` nếu offline). | `user_id` do hệ thống tài khoản / SDK của công ty cấp (hoặc truyền Firebase UID nếu công ty dùng guest). | `FirebaseAnalytics.SetUserId(user_id)` đồng bộ cùng mã với Đầu 2. |

---

## 2. Đặc tả Đầu 2 — Mẫu Log Server Công ty (Chuẩn Form `gid=682277213` — 58 Dòng)

*(Bản bảng tính sẵn sàng import lên Google Sheets nằm tại [02_SHEET_LOG_FORM_CHUAN_CONG_TY.csv](file:///y:/Learn/ProjectTotNghiep/GooglePlayReleasePreparation/Telemetry_3Sinks_Spec/02_SHEET_LOG_FORM_CHUAN_CONG_TY.csv) và file Excel 3 sheet [SPIKE_VOLLEYBALL_COMPANY_LOG_SPEC.xlsx](file:///y:/Learn/ProjectTotNghiep/GooglePlayReleasePreparation/Telemetry_3Sinks_Spec/SPIKE_VOLLEYBALL_COMPANY_LOG_SPEC.xlsx)).*

### 2.1. Khối `Mọi Event (Metadata)` — Tự động đính kèm vào đầu mọi bản tin gửi qua SDK Công ty

| ParamKey | Kiểu | Quy ước Giá trị Thực tế trong Game Bóng Chuyền | Khi nào Gửi |
|---|---|---|---|
| `session_id` | `string` | UUID v4 sinh mới mỗi lần khởi động ứng dụng (hoặc lấy từ SDK công ty nếu SDK tự quản lý phiên). | Tự động đính kèm mọi event. |
| `user_id` | `string` | Mã người chơi từ SDK Công ty / Firebase Auth Công ty (khớp `^[A-Za-z0-9_-]{1,64}$`). | Tự động đính kèm mọi event. |
| `timestamp` | `timestamp (ms)` | `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` (số nguyên `long` 13 chữ số). | Thời điểm chính xác phát sinh gói tin. |
| `game_id` | `string` | Mã định danh game do danh mục hệ thống công ty cấp (ví dụ `"VOLLEY_2D_01"` — **Dev lấy mã chính thức từ công ty, không tự sinh ngẫu nhiên**). | Tự động đính kèm mọi event. |
| `game_version` | `string` | `Application.version` (ví dụ `"1.0.0"`). | Tự động đính kèm mọi event. |
| `build_id` | `string` | Mã bản build (ví dụ `"vc1_20261226"` hoặc `AndroidBundleVersionCode`). | Tự động đính kèm mọi event. |
| `platform` | `string` | `"Android"`, `"Windows"`, `"iOS"` (chuẩn hóa từ `Application.platform`). | Tự động đính kèm mọi event. |
| `browser` | `string` | Gửi `"null"` (hoặc `null` theo chuẩn SDK công ty cho bản cài đặt Native Android APK/AAB). | Tự động đính kèm mọi event. |
| `device_model` | `string` | `SystemInfo.deviceModel` (ví dụ `"Samsung SM-S918B"`). | Tự động đính kèm mọi event. |
| `os_version` | `string` | `SystemInfo.operatingSystem` (ví dụ `"Android OS 16 / API-36"`). | Tự động đính kèm mọi event. |

---

### 2.2. Khối `session_track` — Quản lý Vòng đời Phiên Ứng dụng

| ParamKey | Kiểu | Giá trị & Quy tắc Tính | Khi nào Gửi |
|---|---|---|---|
| `action_name` | `string` | `"start"` khi `MainMenu` và dịch vụ dữ liệu đã nạp xong sẵn sàng tương tác; `"end"` khi đóng ứng dụng (`OnApplicationQuit`) hoặc phiên bị thu hồi nếu SDK hỗ trợ. | Lúc sẵn sàng tương tác đầu phiên & lúc kết thúc phiên. |
| `session_id` | `string` | Trùng khớp `metadata.session_id`. | Cùng bản tin `session_track`. |
| `start_time` | `timestamp (ms)` | Unix ms lúc bắt đầu phiên. | Cùng bản tin `session_track`. |
| `end_time` | `timestamp (ms) \| null` | `null` khi `action_name = "start"`; Unix ms thực tế khi `action_name = "end"`. | Cùng bản tin `session_track`. |
| `duration` | `float (second)` | `0` khi `"start"`; tổng số giây ứng dụng hoạt động ở **foreground** (trừ toàn bộ thời gian ẩn ra background `OnApplicationPause(true)`). | Cùng bản tin `session_track`. |

---

### 2.3. Khối `level_track` — Chuẩn hóa `level_id`, `level_type`, `attemp_id` và 3 Pha (`start/retry`, `in_progress`, `end`)

> **Lưu ý chính tả khóa chuẩn của SDK Công ty:** Giữ nguyên tên trường **`attemp_id`** (không có chữ `t` ở cuối) theo đúng quy ước tất cả các sheet trong tài liệu gốc của công ty để tránh lệch parser phía Server công ty.

#### Quy hoạch bảng mã `level_id` & `level_type` từ dữ liệu thật (`base_data.json` & `SpikeMetaSession.cs`):

| Chế độ chơi | `level_type` | Danh sách `level_id` chuẩn | Điều kiện `win` / `lose` |
|---|---|---|---|
| **Hướng dẫn Tân thủ (3 màn)** | `"tutorial"` | `stage_tut_01` (Đỡ Bump, Thể lực thấp & Slide)<br>`stage_tut_02` (Đập bóng tĩnh Light/Med/Strong)<br>`stage_tut_03` (Nhảy đập lưới & 5 quả chuyền Set điểm ngọt) | `win`: Hoàn thành đủ bài tập cuối của màn.<br>`lose`: Không áp dụng (`null` — sai thao tác chỉ tạo `tutorial_step_retry` trong cùng lượt).<br>`quit_level` / `quit_app`: Bấm thoát về Menu, chuyển màn hoặc tắt app giữa chừng. |
| **Chiến dịch PvE (8 màn)** | `"pve_campaign"` | `stage_01`, `stage_02`, `stage_03`, `stage_04`, `stage_05`, `stage_06`, `stage_07`, `stage_08` | `win`: `playerScore >= 11` (trước Bot).<br>`lose`: `botScore >= 11` -> `lose_reason = "opponent_target_score"`.<br>`quit_level` / `quit_app`: Bấm Restart trong Pause, bấm Exit về Menu hoặc đóng app khi trận chưa chạm 11 điểm. |
| **Đấu trường AI Rival (4 hạng mức phí)** | `"pvp_arena"` | `pvp_stake_3`, `pvp_stake_5`, `pvp_stake_8`, `pvp_stake_10` *(mã đối thủ `rival_*` ghi trong `match_setup` & `result.opponent_id`)* | `win`: `playerScore >= 11` (nhận `2x` Kim cương).<br>`lose`: `botScore >= 11` -> `lose_reason = "opponent_target_score"`.<br>`quit_level` / `quit_app`: Thoát giữa trận / đóng app (bị xử mất cọc escrow, vẫn gửi `action_type = "quit_level"` hoặc `"quit_app"` đúng chuẩn). |
| **Đấu Tự do / Exhibition** | `"exhibition"` | `exhibition_01` | `win`: `playerScore >= 15`; `lose`: `botScore >= 15` (`"opponent_target_score"`). |

#### Bảng đối chiếu giá trị 12 trường của `level_track` qua 3 thời điểm gửi:

| Trường (`ParamKey`) | Kiểu | Pha 1: `start` / `retry` (Khi vào sân) | Pha 2: `in_progress` (Định kỳ mỗi `5 giây` thực chơi) | Pha 3: `end` (Khi thắng, thua, Restart, thoát màn, tắt app) |
|---|---|---|---|---|
| `attemp_id` | `integer` | Đếm riêng theo từng `level_id` trong phiên (lưu bền vững theo `PlayerPrefs` hoặc theo phiên tùy chuẩn SDK công ty): lần đầu vào `level_id` = `1` (`action_name="start"`), mỗi lần bấm **Chơi lại / Vào lại cùng `level_id`** tăng `+1` (`action_name="retry"`). Mở Pause rồi Tiếp tục **không** tăng. | Giữ nguyên `attemp_id` của lượt hiện tại. | Giữ nguyên `attemp_id` của lượt hiện tại (lượt retry kế tiếp mới `+1`). |
| `level_id` | `string` | Mã chuẩn bảng trên (VD: `"stage_01"`, `"stage_tut_01"`, `"pvp_stake_5"`). | Trùng với lúc `start/retry`. | Trùng với lúc `start/retry`. |
| `start_time` | `timestamp (ms)` | Unix ms lúc bắt đầu lượt đấu. | Giữ nguyên Unix ms lúc `start/retry` của lượt này. | Giữ nguyên Unix ms lúc `start/retry` của lượt này. |
| `end_time` | `timestamp (ms) \| null` | `null` | `null` (trận đấu đang diễn ra). | Unix ms thực tế lúc kết thúc trận / bấm thoát / đóng app. |
| `duration` | `float` | `0` | Tổng số giây thực chơi tích lũy từ đầu lượt (**không cộng** thời gian mở bảng Pause/Settings và thời gian ẩn app ra background; **có cộng** thời gian slow-motion theo thời gian thực trên sân). | Tổng số giây thực chơi tích lũy của cả lượt (không tính thời gian Pause/background). |
| `action_name` | `string` | `"start"` (lần đầu vào `level_id`) hoặc `"retry"` (chơi lại `level_id` đó). *Chú ý: Nếu bấm Restart giữa trận, phải gửi gói `end` (`quit_level`) chốt lượt cũ trước, rồi mới gửi gói `retry` mở lượt mới với `attemp_id + 1`!* | `"in_progress"` | `"end"` |
| `action_type` | `string \| null` | `null` | `null` | `"win"`, `"lose"`, `"quit_level"`, hoặc `"quit_app"`. |
| `lose_reason` | `string \| null` | `null` | `null` | Chỉ có giá trị khi `action_type == "lose"`: `"opponent_target_score"`. Nếu `win`, `quit_level`, `quit_app` thì gửi `null`. |
| `level_type` | `string` | `"tutorial"`, `"pve_campaign"`, `"pvp_arena"`, `"exhibition"`. | Đồng nhất với `start/retry`. | Đồng nhất với `start/retry`. |
| `is_game` | `boolean \| null` | `null` (chưa phát sinh thao tác người chơi). | `null` nếu người chơi treo máy chưa bấm gì; chuyển sang `true` ngay khi có thao tác điều khiển thật đầu tiên (kéo thanh di chuyển hoặc bấm nút kỹ năng). | `true` nếu có thao tác chơi thật. Nếu kết thúc `win` mà `is_game == null` -> ép về `false`. Nếu `quit_level`/`quit_app` khi chưa bấm gì -> giữ `null`. |
| `events` | `Array OBJ` | `[]` (mảng rỗng). | **Mảng delta** chỉ chứa các sự kiện mới xảy ra trong `5 giây` vừa qua (rỗng `[]` nếu không có). Khi đang ở màn Pause thì tạm dừng bộ đếm `5 giây`. | **Mảng tổng hợp toàn bộ sự kiện của cả lượt đấu** (từ giây `0` tới lúc `end`). *Lưu ý phân tích: Dùng gói `end` làm bản tổng kết HOẶC ghép các gói `in_progress`, không cộng chồng cả hai.* |
| `result` | `Object` | `{}` (object rỗng). | Ảnh chụp nhanh (snapshot) tỉ số, thể lực và bộ đếm kỹ năng tính đến giây hiện tại (xem المục 2.5). | Tổng kết cuối trận: tỉ số, sao, thống kê kỹ năng và phần thưởng nhận được (xem Mục 2.5). |

---

### 2.4. Từ điển `events[]` Chuẩn hóa cho Game Bóng Chuyền 2D (`{ event_name, value, time_tick }`)

Tuân thủ nghiêm ngặt quy ước của công ty tại `Sheet 3 & Sheet 4`:
- Mỗi phần tử trong `events` có đúng 3 khóa: `event_name` (`string`, `snake_case`), `value` (`string`, các trường nối với nhau bằng ký tự `|` theo đúng thứ tự cố định, trường không áp dụng ghi `null`, số thập phân dùng dấu chấm `.`, **không nhét JSON object lồng bên trong `value`**), và `time_tick` (`float`, giây thực chơi tính từ lúc `start/retry`, không tính thời gian Pause).
- **Không ghi log theo từng frame `60 Hz`** — chỉ ghi tại thời điểm chuyển trạng thái hoặc thực hiện kỹ năng thực sự.

| STT | `event_name` | Cú pháp `value` (thứ tự trường nối bằng `\|`) | Khi nào ghi vào `events[]` | Ví dụ `value` thực tế | Ý nghĩa phân tích cho Game Design / Data |
|---:|---|---|---|---|---|
| 1 | `match_setup` | `player_char_id\|player_rarity\|player_ovr\|opponent_id\|opponent_ovr\|stake_diamonds\|spike_assist` | Ghi 1 lần duy nhất khi khởi tạo trận đấu (`time_tick = 0.0`). `stake_diamonds = 0` nếu là PvE/Tutorial; `spike_assist = 1` (bật) hoặc `0` (tắt). | `char_k_tanaka\|C\|100\|stage_01_bot\|69\|0\|1` | Biết cấu hình sức mạnh người chơi mang vào màn so với độ khó Bot và tỉ lệ bật hỗ trợ đập bóng. |
| 2 | `serve_execute` | `actor\|serve_kind\|rally_index\|ball_speed_kmh` | Khi `Player` hoặc `Bot` thực hiện cú phát bóng hợp lệ mở đầu pha bóng (`Serve` thường hoặc `LaunchAttackServe` nhảy phát bóng). `actor` = `player`/`bot`; `serve_kind` = `float_serve` / `attack_serve_air` / `attack_serve_ground`. | `player\|attack_serve_air\|1\|86.4` | Đo tỉ lệ người chơi thành thạo kỹ năng nâng cao *2-Phase Attack Serve* so với phát bóng cơ bản. |
| 3 | `spike_execute` | `actor\|spike_mode\|contact_height_m\|ball_speed_kmh\|assist_used\|slow_mo` | Khi `Player` hoặc `Bot` chạm bóng thực hiện cú đập (`SpikeLight`, `SpikeMedium`, `SpikeStrong`). `assist_used` = `1`/`0`; `slow_mo` = `1`/`0`. | `player\|strong\|3.38\|121.5\|1\|1` | Đo chất lượng canh điểm ngọt bật nhảy (`>= 80%` độ cao), lực đập ưa thích và uy lực cú đập (`km/h`, `m`). |
| 4 | `defense_action` | `actor\|skill_kind\|stamina_pct_after\|stamina_broken\|buff_speed_used` | Khi `Player` hoặc `Bot` chạm bóng phòng thủ/kiến tạo bằng `bump`, `set`, hoặc `slide`. `stamina_broken = 1` nếu cạn thể lực bị văng bóng hỏng; `buff_speed_used = 1` nếu kích hoạt bứt tốc cứu bóng khi giữ `Bump`. | `player\|bump\|42.0\|0\|1` | Đánh giá áp lực của Bot lên thanh máu/thể lực người chơi và tần suất phải dùng `Slide` / `BuffSpeed` cứu bóng. |
| 5 | `spike_mode_switch` | `from_mode\|to_mode\|switch_method` | Khi người chơi đổi chế độ lực đập (`light` / `medium` / `strong`) qua thao tác giữ-kéo nút `DedicatedSpike` (`hold_drag`) hoặc bấm nút chọn nhanh (`direct_tap`). | `medium\|strong\|hold_drag` | Đánh giá UX cụm nút chọn 3 kiểu lực đập bóng trên màn hình cảm ứng. |
| 6 | `rally_point` | `rally_index\|scorer\|end_cause\|player_score\|bot_score\|touch_count\|rally_sec` | Ghi mỗi khi kết thúc 1 pha bóng có bên ghi điểm (`stateFrame > 0` chốt điểm). `scorer` = `player`/`bot`; `end_cause` = `in_bounds` / `out_of_bounds` / `net_fault` / `max_touches` / `stamina_shank`. | `1\|player\|in_bounds\|1\|0\|4\|7.20` | Tái hiện toàn bộ diễn biến rượt đuổi tỉ số, độ dài trung bình mỗi pha bóng (rally length) và nguyên nhân mất điểm chính. |
| 7 | `tutorial_step_pass` | `phase_id\|rep_done\|rep_required\|skill_tag` | *(Chỉ trong `TutorialStage1..3`)* Ghi mỗi khi người chơi hoàn thành 1 bước/nhiệm vụ trong checklist hướng dẫn. | `T1_C_SLIDE\|2\|2\|slide` | Đo phễu rớt người chơi mới (onboarding drop-off) chính xác tới từng bài tập nhỏ của 3 màn Tutorial. |
| 8 | `tutorial_step_retry` | `phase_id\|fail_reason` | *(Chỉ trong `TutorialStage1..3`)* Ghi mỗi khi người chơi làm trượt nhịp và hệ thống Tutorial phát bóng lại để tập lại (`missed_floor`, `need_slide`, `wrong_spike_mode`, `hit_net`, `missed_sweet_spot`). | `T3_B_SWEET_SPOT\|missed_sweet_spot` | Phát hiện bước hướng dẫn nào đang quá khó khiến tân thủ bị kẹt phải làm lại nhiều lần. |
| 9 | `pause` | `reason` | Khi trận đấu chuyển sang tạm dừng (`Time.timeScale = 0f`): `reason = menu` (bấm nút Pause/Settings trên HUD) hoặc `focus_lost` (ẩn ứng dụng ra background / khóa màn hình). | `menu` | Chuẩn hóa loại trừ thời gian chết khỏi `duration` và `time_tick`. |
| 10 | `resume` | `pause_duration_sec` | Khi người chơi bấm Tiếp tục trở lại sân đấu; `value` là số giây đã tạm dừng tính theo `unscaledTime`. | `3.85` | Đối chiếu tổng thời gian gián đoạn trong một trận đấu. |

---

### 2.5. Schema Đối tượng `result` trong `level_track` (`in_progress` 5s & `end`)

- Khi `action_name` là `"start"` hoặc `"retry"`: gửi `"result": {}`.
- Khi `action_name` là `"in_progress"` (mỗi `5s`) hoặc `"end"`: gửi đầy đủ snapshot các chỉ số tích lũy của lượt đấu hiện tại:

```json
{
  "player_score": 11,
  "bot_score": 7,
  "target_score": 11,
  "rally_count": 18,
  "player_stamina_pct": 64.5,
  "bot_stamina_pct": 38.0,
  "player_char_id": "char_k_tanaka",
  "player_char_rarity": "C",
  "player_atk": 130,
  "player_def": 100,
  "player_spd": 110,
  "player_jmp": 120,
  "opponent_id": "stage_03_iron_libero",
  "opponent_atk": 70,
  "opponent_def": 110,
  "opponent_spd": 110,
  "opponent_jmp": 115,
  "spike_assist_enabled": 1,
  "jump_count": 14,
  "bump_count": 11,
  "set_count": 9,
  "slide_count": 3,
  "serve_float_count": 4,
  "serve_attack_count": 5,
  "spike_light_count": 2,
  "spike_medium_count": 4,
  "spike_strong_count": 6,
  "max_spike_speed_kmh": 124.8,
  "max_spike_height_m": 3.45,
  "stamina_break_count": 1,
  "pause_count": 0,
  "tutorial_phase_id": null,
  "tutorial_step_index": 0,
  "tutorial_step_total": 0,
  "tutorial_retry_count": 0,
  "stars_earned": 3,
  "is_first_three_star": 1,
  "gold_earned": 400,
  "upgrade_exp_earned": 210,
  "account_exp_earned": 270,
  "diamonds_delta": 1,
  "account_level_after": 3
}
```
*(Ghi chú: Ở các gói `in_progress` giữa trận, nhóm trường phần thưởng cuối trận `stars_earned`, `gold_earned`, `upgrade_exp_earned`, `account_exp_earned`, `diamonds_delta` để giá trị `0`, và chỉ điền giá trị thực nhận tại gói `end` sau khi `SpikeMetaDataService` chốt kết quả trận đấu).*

---

## 3. Đặc tả Đầu 3 — Bộ Sự kiện Chuẩn cho Firebase Công ty (`Firebase Analytics`)

Ngoài vòng lặp trong sân đấu đã được Đầu 2 (`level_track`) ghi nhận chi tiết, game của bạn có **hệ thống Meta-Game rất giàu tính năng** (`ShopScouting` Gacha, `PlayerUpgrade`, `Breakthrough`, `PvPArena` đặt phí Kim cương, `Custom HUD`). Đầu 3 (`CompanyFirebaseAnalyticsSink`) bắn các sự kiện phẳng chuẩn Google Analytics for Firebase (`<= 10` tham số ngắn gọn/sự kiện) lên **Firebase của công ty**:

| STT | Tên Event Firebase (`snake_case`) | Tham số (`Parameters` — kiểu `string` / `long` / `double`) | Thời điểm kích hoạt & Hook C# |
|---:|---|---|---|
| 1 | `login` *(Chuẩn GA4)* | `method`: `"anonymous"` (hoặc `"company_sdk"`), `is_first_play`: `0\|1` | Khi khởi tạo xong `user_id` đầu phiên (`FirebaseTelemetryService.cs`). |
| 2 | `screen_view` *(Chuẩn GA4)* | `screen_name`, `screen_class` (`MainMenu`, `PvECampaign`, `PvPArena`, `ShopScouting`, `PlayerManagement`, `PlayerUpgrade`, `InventoryVault`, `GameplayStage`, `TutorialStage1..3`) | Mỗi khi `SceneManager.sceneLoaded` chuyển màn hình. |
| 3 | `tutorial_begin` *(Chuẩn GA4)* | `tutorial_id`: `"stage_tut_01"`, `entry_source`: `"first_boot"` \| `"menu_replay"` | Khi bắt đầu vào `TutorialStage1`. |
| 4 | `tutorial_step_complete` | `tutorial_id`, `phase_id` (`T1_A`..`T3_B`), `retry_count`, `elapsed_sec` | Khi vượt qua từng bước trong `SpikeInteractiveTutorialDirector.cs`. |
| 5 | `tutorial_complete` *(Chuẩn GA4)* | `total_retries`, `language` (`"vi"` \| `"en"`) | Khi hoàn thành trọn vẹn màn cuối `TutorialStage3` (`hasCompletedTutorial = true`). |
| 6 | `level_start` *(Chuẩn GA4)* | `level_name` (`stage_01`, `pvp_stake_5`, ...), `level_type`, `attempt_id`, `char_id`, `char_ovr`, `stake_diamonds` | Đồng bộ ngay thời điểm phát `level_track (start/retry)`. |
| 7 | `level_end` *(Chuẩn GA4)* | `level_name`, `level_type`, `attempt_id`, `success` (`1\|0`), `action_type` (`win`/`lose`/`quit_level`), `player_score`, `bot_score`, `stars`, `duration_sec` | Đồng bộ ngay thời điểm phát `level_track (end)`. |
| 8 | `earn_virtual_currency` *(Chuẩn GA4)* | `virtual_currency_name` (`"gold"` \| `"upgrade_exp"` \| `"diamonds"`), `value` (`long`), `source` (`"pve_clear"` \| `"first_3star"` \| `"account_levelup"` \| `"pvp_win"` \| `"gacha_overflow"`) | Khi người chơi nhận tài nguyên trong `SpikeMetaDataService.cs`. |
| 9 | `spend_virtual_currency` *(Chuẩn GA4)* | `virtual_currency_name` (`"gold"` \| `"upgrade_exp"` \| `"diamonds"`), `value` (`long`), `item_name` (`"stat_upgrade"` \| `"gacha_x1"` \| `"gacha_x10"` \| `"pvp_entry"`) | Khi trừ tài nguyên nâng cấp, quay Gacha hoặc vào Đấu trường (`SpikeMetaDataService.cs`). |
| 10 | `gacha_pull` | `pull_count` (`1` \| `10`), `diamonds_spent`, `new_chars_count`, `dup_stones_count`, `highest_rarity` (`"D-"`..`"S"`), `remaining_diamonds` | Ngay sau khi `ShopScoutingScenePresenter.cs` nhận `RecruitmentOutcome` / `BatchRecruitmentOutcome`. |
| 11 | `character_upgrade` | `char_id`, `rarity`, `stat_type` (`"atk"` \| `"def"` \| `"spd"` \| `"jmp"`), `direction` (`"up"` \| `"down"`), `old_val`, `new_val`, `gold_cost`, `exp_cost` | Khi nâng hoặc giảm chỉ số trong `PlayerUpgradeScenePresenter.cs`. |
| 12 | `character_breakthrough` | `char_id`, `rarity`, `new_bt_tier` (`1..5`), `material_key`, `stones_used`, `new_ovr` | Khi đột phá bậc nhân vật bằng đá mảnh ghép trong `PlayerUpgradeScenePresenter.cs`. |
| 13 | `character_equip` | `prev_char_id`, `new_char_id`, `new_rarity`, `new_ovr` | Khi chọn cầu thủ ra sân chính trong `PlayerManagementScenePresenter.cs`. |
| 14 | `settings_update` | `language`, `spike_assist` (`1\|0`), `move_slider_scale`, `custom_hud_saved` (`1\|0`) | Khi đóng hộp thoại Settings / lưu bố cục nút cảm ứng `ActionButtonLayoutController.cs`. |

---

## 4. Đặc tả Đầu 1 — VPS Riêng (`pve-log-server` — Giữ nguyên 100% Hợp đồng Huấn luyện AI)

Đầu 1 giữ nguyên hoàn toàn cấu trúc **3 gói JSON (`Start`, `Action`, `End`)** đã triển khai tại `PveLogServerSink.cs` (ghi vào MongoDB `pve_logs`, collection `match.<user_id>.<match_id>`):
- **`TypeMsg: "Start"`**: `{ user_id, match_id, Data: { Player: {atk, def, speed, jump}, Bot: {atk, def, speed, jump} } }` (`_id = -1`).
- **`TypeMsg: "Action"`**: Mảng tối đa `1,000` khung hình vật lý thực (`Frame = Sim_GetPhysicsTick() - basePhysicsTick`) có phát sinh di chuyển (`None`/`Left`/`Right`) hoặc kỹ năng (`Action`), bỏ qua các tick đóng băng slow-motion và các tick đứng yên hoàn toàn.
- **`TypeMsg: "End"`**: `{ user_id, match_id, Data: { Player: {score}, Bot: {score} } }` (`_id = Long.MAX_VALUE`).
- **Điểm nâng cấp bảo mật duy nhất trước khi lên Google Play (`P0-03` / `P1-03`):** Không đóng gói tệp `pve_log_config.local.json` chứa khóa tĩnh vào `.aab`, và trỏ endpoint VPS qua tên miền HTTPS có chứng chỉ SSL công cộng (Let's Encrypt / Cloudflare).

---

## 5. Ví dụ Gói JSON Thực tế Gửi Lên Server Công ty (Đầu 2)

### 5.1. Gói `level_track` lúc Bắt đầu Màn PvE (`action_name = "start"`)
```json
{
  "event": "level_track",
  "metadata": {
    "session_id": "c7f192d0-8e4b-4c2a-9a61-5182e09d441b",
    "user_id": "u_98a7bc6512f4",
    "timestamp": 1766002800125,
    "game_id": "[COMPANY_ASSIGNED_GAME_ID]",
    "game_version": "1.0.0",
    "build_id": "1",
    "platform": "Android",
    "browser": null,
    "device_model": "Samsung SM-S918B",
    "os_version": "Android OS 16 / API-36"
  },
  "payload": {
    "attemp_id": 1,
    "level_id": "stage_03",
    "start_time": 1766002800125,
    "end_time": null,
    "duration": 0,
    "action_name": "start",
    "action_type": null,
    "lose_reason": null,
    "level_type": "pve_campaign",
    "is_game": null,
    "events": [],
    "result": {}
  }
}
```

### 5.2. Gói `level_track` Định kỳ Mỗi `5 Giây` (`action_name = "in_progress"`)
```json
{
  "event": "level_track",
  "metadata": {
    "session_id": "c7f192d0-8e4b-4c2a-9a61-5182e09d441b",
    "user_id": "u_98a7bc6512f4",
    "timestamp": 1766002805130,
    "game_id": "[COMPANY_ASSIGNED_GAME_ID]",
    "game_version": "1.0.0",
    "build_id": "1",
    "platform": "Android",
    "browser": null,
    "device_model": "Samsung SM-S918B",
    "os_version": "Android OS 16 / API-36"
  },
  "payload": {
    "attemp_id": 1,
    "level_id": "stage_03",
    "start_time": 1766002800125,
    "end_time": null,
    "duration": 5.0,
    "action_name": "in_progress",
    "action_type": null,
    "lose_reason": null,
    "level_type": "pve_campaign",
    "is_game": true,
    "events": [
      {
        "event_name": "match_setup",
        "value": "char_k_tanaka|C|115|stage_03_iron_libero|101|0|1",
        "time_tick": 0.0
      },
      {
        "event_name": "serve_execute",
        "value": "player|attack_serve_air|1|88.2",
        "time_tick": 1.45
      },
      {
        "event_name": "defense_action",
        "value": "bot|bump|76.0|0|0",
        "time_tick": 2.10
      },
      {
        "event_name": "spike_execute",
        "value": "player|strong|3.40|119.5|1|1",
        "time_tick": 3.85
      },
      {
        "event_name": "rally_point",
        "value": "1|player|in_bounds|1|0|3|4.32",
        "time_tick": 4.32
      }
    ],
    "result": {
      "player_score": 1,
      "bot_score": 0,
      "target_score": 11,
      "rally_count": 1,
      "player_stamina_pct": 100.0,
      "bot_stamina_pct": 76.0,
      "player_char_id": "char_k_tanaka",
      "player_char_rarity": "C",
      "player_atk": 130,
      "player_def": 100,
      "player_spd": 110,
      "player_jmp": 120,
      "opponent_id": "stage_03_iron_libero",
      "opponent_atk": 70,
      "opponent_def": 110,
      "opponent_spd": 110,
      "opponent_jmp": 115,
      "spike_assist_enabled": 1,
      "jump_count": 2,
      "bump_count": 0,
      "set_count": 0,
      "slide_count": 0,
      "serve_float_count": 0,
      "serve_attack_count": 1,
      "spike_light_count": 0,
      "spike_medium_count": 0,
      "spike_strong_count": 1,
      "max_spike_speed_kmh": 119.5,
      "max_spike_height_m": 3.4,
      "stamina_break_count": 0,
      "pause_count": 0,
      "tutorial_phase_id": null,
      "tutorial_step_index": 0,
      "tutorial_step_total": 0,
      "tutorial_retry_count": 0,
      "stars_earned": 0,
      "is_first_three_star": 0,
      "gold_earned": 0,
      "upgrade_exp_earned": 0,
      "account_exp_earned": 0,
      "diamonds_delta": 0,
      "account_level_after": 2
    }
  }
}
```

---

## 6. Thiết kế Giao diện C# Để Cắm SDK Công ty Ngay Khi Bàn giao (Sau Bảo vệ)

Khi tích hợp trên nhánh `release/google-play`, chúng ta chỉ cần thêm 1 interface mỏng `ICompanyAnalyticsSdkBridge` để bạn nhét hàm gọi SDK của công ty vào đúng 2 dòng mà không cần sửa lại logic thu thập trong game:

```csharp
public interface ICompanyAnalyticsSdkBridge
{
    // Lấy user_id và session_id nếu SDK công ty tự cấp; trả null nếu dùng chung Firebase Auth UID
    string TryGetCompanyUserId();
    string TryGetCompanySessionId();

    // Bắn gói session_track và level_track chuẩn 58 dòng lên Server Công ty (Đầu 2)
    void TrackSession(SessionTrackPayload payload);
    void TrackLevel(LevelTrackPayload payload);
}
```

Toàn bộ danh sách các vị trí gắn hook vào script C# hiện có của dự án đã được lập bảng chi tiết tại tệp [03_SHEET_MAPPING_AND_EVENT_DICTIONARY.csv](file:///y:/Learn/ProjectTotNghiep/GooglePlayReleasePreparation/Telemetry_3Sinks_Spec/03_SHEET_MAPPING_AND_EVENT_DICTIONARY.csv).
