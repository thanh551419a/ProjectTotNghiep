# 09 — JSON PAYLOAD & CONSOLE LOG EXAMPLES (ALL 3 SINKS — V2.0)

> **LƯU Ý BẢO MẬT:** Toàn bộ mã `game_id`, `user_id`, `session_id` dưới đây là giá trị minh họa chuẩn định dạng, không chứa khóa bí mật hay thông tin định danh thật.

---

## 1. Đầu 2 — Company Tracking Log SDK (`v1.4.1`, `PayloadFormat = Flat`)

Đối chiếu chính xác theo `TrackingPayloadBuilder.cs` của `com.trackinglog.sdk@1.4.1` với cấu hình `IncludeCollectionField = true`, `IncludeActionField = true`, `IncludeUserField = true`, `PayloadFormat = Flat`.

### 1.1. `session_track` — Bắt đầu phiên (`action_name = "start"`)
```json
{
  "collection": "session_track",
  "action": "session_track",
  "game_id": "[COMPANY_GAME_ID]",
  "user": "player_9f3a21c4",
  "session_id": "7d8e9a10b2c34d5e8f90123456789abc",
  "user_id": "player_9f3a21c4",
  "timestamp": 1766016000120,
  "game_version": "1.0.0",
  "build_id": "[BUILD_ID]",
  "platform": "Android",
  "browser": "",
  "device_model": "Samsung SM-S918B",
  "os_version": "Android OS 16 / API-36",
  "type": 0,
  "action_name": "start",
  "start_time": 1766016000120,
  "end_time": null,
  "duration": 0.000
}
```

### 1.2. `level_track` — Bắt đầu màn Chiến dịch PvE (`action_name = "start"`)
```json
{
  "collection": "level_track",
  "action": "level_track",
  "game_id": "[COMPANY_GAME_ID]",
  "user": "player_9f3a21c4",
  "session_id": "7d8e9a10b2c34d5e8f90123456789abc",
  "user_id": "player_9f3a21c4",
  "timestamp": 1766016025400,
  "game_version": "1.0.0",
  "build_id": "[BUILD_ID]",
  "platform": "Android",
  "browser": "",
  "device_model": "Samsung SM-S918B",
  "os_version": "Android OS 16 / API-36",
  "type": 0,
  "attempt_id": 1,
  "level_id": "stage_03",
  "start_time": 1766016025400,
  "end_time": null,
  "duration": 0.000,
  "action_name": "start",
  "action_type": null,
  "lose_reason": null,
  "level_type": "pve_campaign",
  "events": [],
  "result": {}
}
```

### 1.3. `level_track` — Chu kỳ Heartbeat `5 Giây` (`action_name = "in_progress"`, `InProgressDeltaEventsOnly = true`)
```json
{
  "collection": "level_track",
  "action": "level_track",
  "game_id": "[COMPANY_GAME_ID]",
  "user": "player_9f3a21c4",
  "session_id": "7d8e9a10b2c34d5e8f90123456789abc",
  "user_id": "player_9f3a21c4",
  "timestamp": 1766016030412,
  "game_version": "1.0.0",
  "build_id": "[BUILD_ID]",
  "platform": "Android",
  "browser": "",
  "device_model": "Samsung SM-S918B",
  "os_version": "Android OS 16 / API-36",
  "type": 0,
  "attempt_id": 1,
  "level_id": "stage_03",
  "start_time": 1766016025400,
  "end_time": 1766016030412,
  "duration": 5.012,
  "action_name": "in_progress",
  "action_type": null,
  "lose_reason": null,
  "level_type": "pve_campaign",
  "events": [
    {
      "event_name": "match_setup",
      "value": "char_k_tanaka|C|105|stage_03|101|0|1",
      "time_tick": 0.000
    },
    {
      "event_name": "serve_execute",
      "value": "player|attack_serve_air|1|86.4",
      "time_tick": 1.350
    },
    {
      "event_name": "defense_action",
      "value": "bot|bump|78|0|0",
      "time_tick": 2.050
    },
    {
      "event_name": "spike_execute",
      "value": "player|strong|3.38|121.5|1|1",
      "time_tick": 3.720
    },
    {
      "event_name": "rally_point",
      "value": "1|player|in_bounds|1|0|3|4.28",
      "time_tick": 4.280
    }
  ],
  "result": {
    "player_score": 1,
    "bot_score": 0,
    "target_score": 11,
    "rally_count": 1,
    "player_stamina_pct": 100,
    "bot_stamina_pct": 78,
    "stamina_break_count": 0,
    "player_char_id": "char_k_tanaka",
    "player_char_rarity": "C",
    "player_atk": 120,
    "player_def": 90,
    "player_spd": 105,
    "player_jmp": 105,
    "opponent_id": "stage_03",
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
    "pause_count": 0,
    "max_spike_speed_kmh": 121.5,
    "max_spike_height_m": 3.38,
    "tutorial_phase_id": "",
    "tutorial_step_index": 0,
    "tutorial_step_total": 0,
    "tutorial_retry_count": 0,
    "stars_earned": 0,
    "is_first_three_star": 0,
    "gold_earned": 0,
    "upgrade_exp_earned": 0,
    "diamonds_delta": 0,
    "account_level_after": 2,
    "diamonds_balance_after": 15
  }
}
```

### 1.4. `level_track` — Kết thúc Màn đấu Chiến thắng (`action_name = "end"`, `action_type = "win"`)
```json
{
  "collection": "level_track",
  "action": "level_track",
  "game_id": "[COMPANY_GAME_ID]",
  "user": "player_9f3a21c4",
  "session_id": "7d8e9a10b2c34d5e8f90123456789abc",
  "user_id": "player_9f3a21c4",
  "timestamp": 1766016118900,
  "game_version": "1.0.0",
  "build_id": "[BUILD_ID]",
  "platform": "Android",
  "browser": "",
  "device_model": "Samsung SM-S918B",
  "os_version": "Android OS 16 / API-36",
  "type": 0,
  "attempt_id": 1,
  "level_id": "stage_03",
  "start_time": 1766016025400,
  "end_time": 1766016118900,
  "duration": 89.350,
  "action_name": "end",
  "action_type": "win",
  "lose_reason": null,
  "level_type": "pve_campaign",
  "events": [
    {
      "event_name": "match_setup",
      "value": "char_k_tanaka|C|105|stage_03|101|0|1",
      "time_tick": 0.000
    },
    {
      "event_name": "pause",
      "value": "menu",
      "time_tick": 42.100
    },
    {
      "event_name": "resume",
      "value": "4.150",
      "time_tick": 42.100
    },
    {
      "event_name": "rally_point",
      "value": "16|player|in_bounds|11|5|4|6.10",
      "time_tick": 89.350
    }
  ],
  "result": {
    "player_score": 11,
    "bot_score": 5,
    "target_score": 11,
    "rally_count": 16,
    "player_stamina_pct": 54,
    "bot_stamina_pct": 12,
    "stamina_break_count": 1,
    "player_char_id": "char_k_tanaka",
    "player_char_rarity": "C",
    "player_atk": 120,
    "player_def": 90,
    "player_spd": 105,
    "player_jmp": 105,
    "opponent_id": "stage_03",
    "opponent_atk": 70,
    "opponent_def": 110,
    "opponent_spd": 110,
    "opponent_jmp": 115,
    "spike_assist_enabled": 1,
    "jump_count": 19,
    "bump_count": 11,
    "set_count": 8,
    "slide_count": 3,
    "serve_float_count": 3,
    "serve_attack_count": 7,
    "spike_light_count": 2,
    "spike_medium_count": 5,
    "spike_strong_count": 8,
    "pause_count": 1,
    "max_spike_speed_kmh": 126.4,
    "max_spike_height_m": 3.44,
    "tutorial_phase_id": "",
    "tutorial_step_index": 0,
    "tutorial_step_total": 0,
    "tutorial_retry_count": 0,
    "stars_earned": 2,
    "is_first_three_star": 0,
    "gold_earned": 400,
    "upgrade_exp_earned": 210,
    "diamonds_delta": 0,
    "account_level_after": 3,
    "diamonds_balance_after": 16
  }
}
```

---

## 2. Đầu 3 — Enterprise Firebase Analytics (`DebugOnly` Console Format & GA4 Parameters)

Khi ở chế độ mặc định `Mode = DebugOnly`, `FirebaseAnalyticsService` không gửi bất kỳ gói mạng nào về Firebase cá nhân mà xuất dòng log chuẩn hóa dễ lọc trên Unity Console / Logcat:

```text
[FirebaseEnterprise][DebugOnly] event=gacha_pull | params={"pull_count":10,"diamonds_spent":10,"new_chars_count":2,"dup_stones_count":8,"highest_rarity":"A+","overflow_gold":0,"overflow_exp":0,"diamonds_balance_after":25}
[FirebaseEnterprise][DebugOnly] event=material_fusion | params={"source_material_key":"WS - C","source_rarity":"C","target_rarity":"C+","batch_count":2,"stones_spent":6,"stones_created":2}
[FirebaseEnterprise][DebugOnly] event=arena_result | params={"level_id":"pvp_stake_5","rival_id":"rival_storm_ace","stake_diamonds":5,"outcome":"win","diamonds_delta":5,"player_score":11,"bot_score":8,"duration_sec":94}
```

---

## 3. Đầu 1 — Private VPS MongoDB (`Start` / `Action` / `End` Wire Format)

```json
{
  "TypeMsg": "Start",
  "user_id": "player_9f3a21c4",
  "match_id": "player_9f3a21c4_20261812_051025400",
  "Data": {
    "Player": { "atk": 120, "def": 90, "speed": 105, "jump": 105 },
    "Bot": { "atk": 70, "def": 110, "speed": 110, "jump": 115 }
  }
}
```
```json
{
  "TypeMsg": "Action",
  "user_id": "player_9f3a21c4",
  "match_id": "player_9f3a21c4_20261812_051025400",
  "Data": [
    {
      "Frame": 12,
      "Player": { "Move": "None", "Action": "PrepareAttackServe" },
      "Bot": { "Move": "None", "Action": "None" }
    },
    {
      "Frame": 46,
      "Player": { "Move": "Right", "Action": "LaunchAttackServe" },
      "Bot": { "Move": "Left", "Action": "None" }
    }
  ]
}
```
```json
{
  "TypeMsg": "End",
  "user_id": "player_9f3a21c4",
  "match_id": "player_9f3a21c4_20261812_051025400",
  "Data": {
    "Player": { "score": 11 },
    "Bot": { "score": 5 }
  }
}
```
