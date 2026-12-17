# THE SPIKE — Native API (v2) contract

Library: `SpikeCrossCore` — `SpikeCrossCore.dll` (Windows x64, Unity Editor/Standalone) and
`libSpikeCrossCore.so` (Android arm64-v8a). Both are built from the **same** CMake object library
(`SpikeSimObjects`, [CMakeLists.txt](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/CMakeLists.txt))
containing the real ECS systems; there is no platform-specific gameplay code.
Header: [SpikeNativeApi.h](file:///y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation/SpikeNativeApi.h).

The contract was derived **after** the standalone study (Phase 1/2): every exported field corresponds to
a field inventoried in [COMPONENT_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/COMPONENT_STORAGE_DATA_MAP.md)
and [STATE_STORAGE_DATA_MAP.md](file:///y:/Learn/ProjectTotNghiep/STATE_STORAGE_DATA_MAP.md).

> [!NOTE]
> **Coexistence of Primary `60 Hz` Blittable Struct ABI (`Get_data`) and API v2 JSON Contract (`v2.3.0`, `2026-11-25`):**
> - **Primary `60 Hz` Unity Runtime Path (`SimulationApi.h`):** Unity's `SpikeSimulationManager` calls `extern "C" data Get_data(Input)` (`36B` input -> `4772B` blittable snapshot with `4x 156B` entities, `20B` `SimBallTrajectoryData | SimCharacterPresentationData` union, `slowMoFramesRemaining` @ `+673`, `spikeContactHeight` @ `+674`, plus live RAM tuning `Sim_GetAttackServeConfigPtr()` and `Sim_Get/SetCharacterStats`). See [AI_READ_SCOPE.md §2](file:///y:/Learn/ProjectTotNghiep/AI_READ_SCOPE.md) for the complete byte-offset table.
> - **API v2 Full-World JSON & Schema Path (`SpikeNativeApi.h`, documented below):** Used by `SimDiagRunner`, `SimSnapshotCoverageTest`, standalone `.NET` `UnityDecoderHarness`, and Unity's `F1` diagnostics overlay (`SimSnapshotDiagnosticsOverlay`). `core-os-lib/Source/README.md` §11 recommends exposing only what a client needs for network packets, whereas this diagnostic JSON contract intentionally exports 100% of authoritative world pools for bit-exact schema verification. Nothing in either snapshot is writable by the client.

---

## 1. ABI rules

* `extern "C"`, `cdecl`, exported with `__declspec(dllexport)` (Windows) / `visibility("default")` (Android).
* Only C scalars, `char*` buffers and the legacy POD structs cross the boundary. No C++ classes, STL
  layouts, allocator internals or internal pointers are exposed.
* **Threading:** single-threaded. All functions must be called from the same thread (Unity main thread).
* **Ownership:** all buffers are caller-owned. The library never returns pointers to internal memory.
* **Lifetime:** one process-wide simulation instance (`SimulationRuntime` singleton).

## 2. Functions

| Function | Returns | Contract |
|---|---|---|
| `bool Sim_Initialize(const char* configJsonPath)` | true on success | Idempotent. `configJsonPath` may be NULL/empty (defaults). Loads `InputMapping.json` if given, builds storages, tick = 0. |
| `void Sim_Reset()` | – | Restores the exact initial state (proven: `T01_reset_consistency.json`), clears intents, resets `TestTrajectory` globals, tick = 0. |
| `void Sim_SetInput(uint32 entity, uint32 buttonMask, float axisX)` | – | Latches input for entity 0 (`SIM_BUTTON_*`). `pressed = mask & ~previousMask`. **Call once before every `Sim_Update`** (pressed edges stay latched until the next call). |
| `void Sim_Update(float dt)` | – | Advances exactly one tick (fixed 1/60 s expected; positions are per tick, `dt` only scales action cooldowns). If the match is finished, returns before any system and does not advance the tick. |
| `int32 Sim_GetSnapshotJson(char* buf, int32 cap, int32* required)` | status | Complete snapshot (§3). |
| `int32 Sim_GetSchemaJson(char* buf, int32 cap, int32* required)` | status | Machine-readable schema (§4). Works before Initialize. |
| `int32 Sim_GetLastError(char* buf, int32 cap, int32* required)` | status | Last error text (UTF-8, may be empty). |
| `int32 Sim_GetApiVersion()` | 2 | Native API version. |
| `int32 Sim_GetSnapshotSchemaVersion()` | 1 | Snapshot schema version. |
| `uint64 Sim_GetTick()` | ticks | Ticks executed since Initialize/Reset. |
| `int32 Sim_SetDiagnostics(uint32 flags, const char* path)` | status | Development JSONL diagnostics ([Diagnostics/README.md](file:///y:/Learn/ProjectTotNghiep/Diagnostics/README.md)). `flags = 0` or `path = NULL` disables. Read-only (proven: `T02_neutrality.json`). |
| `int32 Sim_RequestDiagnosticSnapshot(uint64 tick)` | `SIM_OK` | Emit one full snapshot record into the diagnostics stream at `tick`. |
| `void Sim_SetLegacyLogEnabled(int32 enabled)` | – | Toggle legacy per-tick text logs (default enabled). |
| `void Sim_SeedRandom(uint32 seed)` | – | Seeds `std::rand` used by the AI attack choice (optional, for reproducible runs). |
| `void Sim_Shutdown()` | – | Destroys systems and empties storages; `Sim_Initialize` may be called again. |
| `void Sim_GetSnapshot(SimSnapshot*)` | – | **Legacy v1 struct API**, kept for compatibility (subset of fields). New clients use the JSON snapshot. |

### 2.1 Status codes

| Code | Value | Meaning |
|---|---|---|
| `SIM_OK` | 0 | success, buffer filled (NUL-terminated) |
| `SIM_ERR_NOT_INITIALIZED` | −1 | `Sim_GetSnapshotJson` before `Sim_Initialize` (`*required = 0`) |
| `SIM_ERR_BUFFER_TOO_SMALL` | −2 | `cap < *required`; **nothing written** (never truncated) |
| `SIM_ERR_INVALID_ARGUMENT` | −3 | negative capacity / payload > INT32_MAX |
| `SIM_ERR_IO` | −4 | diagnostics file cannot be opened |

### 2.2 Buffer protocol (all `*Json` / `GetLastError` functions)

```c
int32_t required = 0;
Sim_GetSnapshotJson(NULL, 0, &required);          // -> SIM_ERR_BUFFER_TOO_SMALL, required = bytes incl. NUL
char* buf = malloc(required);
int32_t rc = Sim_GetSnapshotJson(buf, required, &required);   // -> SIM_OK
// if rc == SIM_ERR_BUFFER_TOO_SMALL (state changed in between) -> grow to `required` and retry
```

`required` always includes the terminating NUL. Verified by `SimSnapshotCoverageTest` (size query,
too-small buffer left untouched, exact-size buffer accepted, not-initialized code).

**Consistency:** the snapshot is serialized from one tick in one call (single-threaded runtime); it is
never assembled from separately captured pieces. Repeated calls without a state change return identical
bytes (cached by state version).

## 3. Snapshot format — `TheSpike.SimSnapshot`, `schemaVersion` 1

UTF-8 JSON object. Floats are written with round-trip precision; non-finite floats as the strings
`"NaN"`, `"+Inf"`, `"-Inf"` (never dropped). Enums are integers (names in the schema). Coordinates:
world pixels, origin bottom-left, +x right, +y up; positions are AABB bottom-left corners.

```text
{
  "schema": "TheSpike.SimSnapshot", "schemaVersion": 1, "apiVersion": 2,
  "initialized": true, "tick": <uint64>, "chunk": 0, "matchId": 0,
  "entities": [                                  // ids 0..7 always listed (role table), plus any extra key found in a pool
    {"id": 0, "role": "PLAYER", "team": "LEFT", "controller": "human",
     "components": {                             // ONLY the pools that contain this entity (absent ≠ zero)
        "characterPositionPool":   {"position": {"x": 330.0, "y": 265.0}},
        "characterSizePool":       {"size": {"x": 40.0, "y": 160.0}},
        "jumpUpFramePool":         {"remainingFrames": 0},
        "characterActionStatePool":{"status": 0, "remainTime": 0.0}}},
    ...
    {"id": 6, "role": "NET",  ..., "components": {}},          // net has no components (geometry in "world")
    {"id": 7, "role": "BALL", ..., "components": {
        "ballPositionPool": {"position": {...}},
        "ballTrajectoryPool": {"type": 1, "speed": 0.0, "a": 0.0, "b": 0.0, "c": 0.0}}}
  ],
  "matches": [ {"matchId": 0, "states": {
        "ballGameplayStatePool": {"landingX", "stateFrame", "collisionState"},
        "matchStatePool": {"leftScore", "rightScore", "servingTeam", "leftServingEntity",
                           "rightServingEntity", "finished", "matchWinner"},
        "rallyStatePool": {"lastTouch", "touchCount"} } } ],
  "intents": {"lifetime": "tick", "producedByTick": <uint64|null>,      // null after Initialize/Reset
              "pools": {"characterIntentPool": [{"entity": 0, "value": {"moveX", "finalIntent"}}],
                        "ballIntentPool": [], "velocityIntentPool": [{"entity", "value": {"vx", "vy"}}]}},
  "matchData": {"characterStatStorage": {"loaded": false, "readBySimulation": false,
                "matchStatPool": [{"matchId": 0, "value": {"stats": [6 × {AttackPower, DefensePower, Speed, JumpPower}]}}]}},
  "pools": [ {"name", "storage", "type", "key", "section", "lifetime", "count", "keys": [...]}, ... 13 pools ],
  "globals": {"testTrajectory": {"frame", "AttackPower"},
              "input": {"entity", "holdingButtons", "pressedButtons", "moveAxisX", "prevButtonMask"},
              "inputMapping": {"playerSpeed", "aiSpeed", "aiAttackHeightThreshold"},
              "runtime": {"lastUpdateFrozenByVictory"}},
  "world": {"netPosition", "netSize", "ballSize", "netEntity", "netHasComponents",
            "court": {...}, "physics": {...}, "rules": {...}, "actionCooldownMs": [10]}
}
```

Rules:
* **Absent vs zero:** a component that an entity does not have is absent from `components`
  (e.g. NET has `{}`); a present component with value 0 is written as 0.
* **Pool table:** `pools[]` lists every pool with its live `count` and `keys` (dense entries only;
  sparse arrays and vector capacity are never serialized).
* **Intents** keep their real lifetime: they are the intents produced by tick `producedByTick` and
  are replaced at the next `Sim_Update`; they are not persistent state.
* Typical size: ~6.4 KB (`T01`: 6379 bytes at reset; `T02`: 6486–6523 bytes mid-match).

Full field semantics: COMPONENT/STATE data maps. Example payloads: any `snapshot` record in
`Diagnostics/*.jsonl` (`data` field).

## 4. Schema — `Sim_GetSchemaJson`

Keys: `schema`, `schemaVersion`, `apiVersion`, `coordinateSystem`, `nonFiniteFloatEncoding`,
`types[]` (`name`, `declaredFieldCount`, recursive `fields[]` with `kind`, `cType`, `transition`),
`enums[]` (`name`, `underlying`, `values[]`), `pools[]`, `excluded[]` (what is deliberately not
exported and why: `ComponentStorage::sizeTemp`, pool sparse/capacity, dead `StateStorage`/`Storage`,
Axmol-only `TestTrajectory` members, derived `GetPositionData` cache, `width/height` union aliases).
Clients use it to validate that every received field is known and to report unknown ones.

## 5. Validation evidence

| Check | Result |
|---|---|
| Every serialized field equals storage (bit-exact), absent ≠ zero, capacity excluded, intents lifetime, reset | `Diagnostics/coverage_report.json` — 67 checkpoints, 12 types, 13 pools, 0 failures, 0 unaccounted |
| Field-count drift | compile-time `static_assert` on each type's aggregate field count in `SimSnapshotCoverageTest.cpp` |
| Determinism / neutrality / reset | `T01`, `T02`, `T03` in `Diagnostics/` |

## 6. Versioning

* `apiVersion` changes when exports or their semantics change (v1 = struct only, v2 = JSON contract).
* `schemaVersion` changes when the JSON layout changes; clients must reject an unexpected major version.
* Adding a field to a component requires updating `SimSchema.h` (`Visit`), which the static asserts enforce.
