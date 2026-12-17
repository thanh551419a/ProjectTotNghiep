# 22 — AI CODING AGENT IMPLEMENTATION HANDOVER PROMPT (POST-THESIS DEFENSE)

> **CHỈ DẪN QUAN TRỌNG CHO CHỦ DỰ ÁN:**
> - **KHÔNG chạy prompt này trước hoặc trong kỳ bảo vệ đồ án tốt nghiệp.**
> - Sau khi bảo vệ đồ án thành công, hãy điền đầy đủ bảng thông tin xác nhận tại `23_USER_CONFIRMATIONS.md`, sau đó sao chép nguyên văn khối prompt bên dưới giao cho **AI Coding Agent** để thực thi toàn bộ giai đoạn chuyển đổi sang bản phát hành Google Play một cách an toàn và kiểm chứng được từng bước.

---

```markdown
# TASK: EXECUTE GOOGLE PLAY RELEASE PREPARATION (P0 & P1 ONLY) ON ISOLATED `release/google-play` BRANCH

## 1. Mission & Strict Boundaries
You are executing the post-thesis-defense Google Play release engineering phase for the 2D volleyball project located at `Y:\Learn\ProjectTotNghiep`.

A complete audit and specification suite already exists in:
`Y:\Learn\ProjectTotNghiep\GooglePlayReleasePreparation\`

### Mandatory Guardrails (Zero Exceptions)
1. **Context Window Optimization:** Do NOT crawl the entire codebase or read all 25 markdown files at once. Before starting each phase below, read **ONLY** `21_RELEASE_BLOCKERS.md`, `23_USER_CONFIRMATIONS.md`, and the single specific specification file referenced for that phase.
2. **Preserve Frozen Thesis Baseline:**
   - Before touching ANY file, inspect `git status` in both `Y:\Learn\ProjectTotNghiep` (root repo) and `Y:\Learn\ProjectTotNghiep\core-os-lib` (nested C++ repo).
   - Commit or stash/tag the exact thesis defense state as `v1.0-thesis-defense` ONLY after confirming with the user, then create and switch both repositories to a dedicated branch named **`release/google-play`**.
   - Never modify the thesis defense branch (`workspace-root` or `core-os-lib`).
3. **Scope Lock (`P0` & `P1` Only):**
   - Implement ONLY the verified `P0` (`P0-01`..`P0-06`) and `P1` (`P1-01`..`P1-06`) items (plus the 2-line targetSdk=36 / installLocation=Auto lock from `P2-01` inside `BuildAndroidAab`).
   - Do **NOT** refactor namespaces, C# class names, MonoBehaviour script names/GUIDs, C ABI structs (`36B / 156B / 4772B`), ECS systems, or `libSpikeCrossCore.so` library name.
   - Do **NOT** alter any gameplay physics, cooldowns, trajectories, AI behavior, or economy math.
4. **Zero Secrets in Git:**
   - Never write keystore passwords, alias passwords, API keys, or `.jks`/`.keystore` files into Git-tracked files or documentation.
   - Read signing credentials exclusively from process environment variables (`ANDROID_KEYSTORE_PATH`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`) during `BuildAndroidAab()`, clearing in-memory `PlayerSettings.Android.keystorePass` and `keyaliasPass` inside a `finally` block.
5. **No Automatic Store Upload:**
   - Build and locally verify the signed `.aab` and `*.symbols.zip` artifacts, then STOP and report verification evidence. Do NOT upload to Google Play Production.

---

## 2. Pre-Flight Check (`STOP IF MISSING`)
Read `GooglePlayReleasePreparation/23_USER_CONFIRMATIONS.md` first. Confirm that the user has provided:
1. Final commercial `[GAME_NAME]` and `[PUBLISHER_COMPANY_NAME]`.
2. Final Android Package Name (`[NEW_PACKAGE_NAME]`, e.g., `com.<company>.<game>`).
3. Updated `google-services.json` registered to `[NEW_PACKAGE_NAME]` (with Upload Key SHA-1/SHA-256).
4. Replacement `5440x2720` court background PNG and `512x512` / Adaptive App Icon PNGs (plus confirmation on remaining `UNKNOWN` assets in `08_ASSET_LICENSE_INVENTORY.csv`).
5. Public HTTPS URLs for `PRIVACY_POLICY_URL` and `DATA_DELETION_REQUEST_URL`.
6. Decision on `PveLogServerSink` (Disable for Store v1.0 vs HTTPS CA domain) and `AD_ID` permission (Keep & declare vs Remove).

If any mandatory input above is missing, ask the user concisely before running the dependent step.

---

## 3. Staged Implementation, Verification & Rollback Plan

Execute the following 5 stages sequentially. Run the stage verification gate after EVERY stage before proceeding to the next.

### Stage 1 — Native C++ `16 KB` ELF Page Size Fix (`P0-01`)
- **Read:** `GooglePlayReleasePreparation/03_NATIVE_16KB_AUDIT.md`.
- **Action:**
  1. In `core-os-lib/Source/Simulation/CMakeLists.txt`, add `if(ANDROID) target_link_options(SpikeCrossCore PRIVATE "-Wl,-z,max-page-size=16384") endif()`.
  2. Rebuild `libSpikeCrossCore.so` (`arm64-v8a`, `Release`, `c++_static`) using Unity's bundled NDK `r27c` and copy the freshly built `.so` to `presentation layer/TheSpike/My project/Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`.
- **Verification Gate:**
  - Run `llvm-readelf -l` on `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` -> every `LOAD` segment MUST show `Align = 0x4000`.
  - Run `P02InputContractTest.exe` and `SimSnapshotCoverageTest.exe` -> MUST pass with `0 FAIL`.
- **Rollback:** `git -C core-os-lib checkout -- Source/Simulation/CMakeLists.txt` and restore previous `libSpikeCrossCore.so`.

### Stage 2 — Secret Removal, Manifest Cleanup & Telemetry Hardening (`P0-03`, `P1-01`, `P1-02`, `P1-03`)
- **Read:** `GooglePlayReleasePreparation/02_ANDROID_RELEASE_READINESS.md` (§4.3–§4.5) and `09_PRIVACY_DATA_FLOW.md`.
- **Action:**
  1. Move/delete `Assets/StreamingAssets/pve_log_config.local.json` out of `Assets/StreamingAssets/` so it can NEVER be packaged into APK/AAB. Apply the user's confirmed production setting for `PveLogServerConfig.cs` (disable by default on Store build or switch to verified HTTPS domain without static secret).
  2. Remove unused `"com.unity.purchasing": "4.15.1"` from `Packages/manifest.json` and delete `Assets/Resources/BillingMode.json` (+ `.meta`) to eliminate `com.android.vending.BILLING`.
  3. Apply the user's `AD_ID` choice (keep for Firebase Analytics declaration, or add `tools:node="remove"` in `Assets/Plugins/Android/AndroidManifest.xml`).
- **Verification Gate:** Compile Unity C# scripts with `0` compiler errors.
- **Rollback:** `git checkout -- "presentation layer/TheSpike/My project/Packages/" "presentation layer/TheSpike/My project/Assets/Resources/BillingMode.json*" "presentation layer/TheSpike/My project/Assets/Scripts/Telemetry/"`.

### Stage 3 — Commercial Rebranding, Backgrounds & Policy UI (`P0-04`, `P0-05`, `P0-06`, `P1-06`)
- **Read:** `GooglePlayReleasePreparation/06_BRANDING_REPLACEMENT_PLAN.md`, `07_BACKGROUND_REPLACEMENT_SPEC.md`, and `13_GOOGLE_PLAY_POLICY_AUDIT.md`.
- **Action:**
  1. **Update `Assets/Editor/GameBuilder.cs` FIRST** (`TargetCompanyName`, `TargetApplicationIdentifier`, `DefaultAppIconAssetPath`) so `[InitializeOnLoadMethod]` syncs the NEW brand instead of overwriting back to `SpikeCrossStudio` / `com.projecttotnghiep.thespikecross`.
  2. Update `ProjectSettings.asset` (`productName`, `companyName`, `applicationIdentifier`, new App Icon, explicit `AndroidTargetSdkVersion = 36`, `AndroidPreferredInstallLocation = Auto`).
  3. Replace `Assets/google-services.json` with the new Firebase config matching `[NEW_PACKAGE_NAME]` and ensure `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml` updates cleanly (remove stale `Assets/StreamingAssets/google-services-desktop.json` from Android packaging).
  4. Update player-facing title in `MainMenuScenePresenter.cs` to `[GAME_NAME]` (remove `"THE SPIKE CROSS"` and `"REMASTERED"`), and update `PvPArenaScenePresenter.cs` UI labels from `"WAGER"` / `"POT"` to tournament terminology (`"ARENA DUEL"` / `"ENTRY FEE"` / `"PRIZE"` — `P1-06`) without touching match or escrow logic.
  5. Overwrite both `volleyball-full-court-no-lines-5440x2720.png` files in-place (`Assets/Art/Background/` and `Assets/Resources/Background/`) preserving their `.meta` GUIDs, `PPU = 160`, and `Pivot = (0.5, 0.5)`, and remove unused legacy backgrounds from `Assets/Resources/` (`arena_gym.png`, `arena_stadium.png`, `MetaUI/*.jpg`) per `07_BACKGROUND_REPLACEMENT_SPEC.md`.
  6. Add in-app **Privacy Policy** URL button, visible anonymous **`User ID` (with Copy)**, and two-step **`Delete Account & Data`** action in the Settings UI (`P0-05`: deletes Firestore `users/{uid}` record / requests deletion, calls `FirebaseAuth.CurrentUser.DeleteAsync()`, clears local JSON saves & `PlayerPrefs`, and reinitializes clean local state).
- **Verification Gate:** Verify `0` missing scripts across all 12 scenes, `0` C# compile errors, and test Settings + Court Background alignment in Play Mode.
- **Rollback:** `git checkout --` the modified presentation/settings files on `release/google-play`.

### Stage 4 — Signed Release `.aab` + Native Debug Symbols Build (`P0-02`, `P1-04`)
- **Read:** `GooglePlayReleasePreparation/04_KEYSTORE_AND_SIGNING_GUIDE.md` and `05_AAB_BUILD_GUIDE.md`.
- **Action:**
  1. Add `GameBuilder.BuildAndroidAab()` enforcing `buildAppBundle = true`, `androidCreateSymbols = AndroidCreateSymbols.Public`, `BuildOptions.None`, pre-build check blocking any `*.local.json` in `StreamingAssets`, and environment-variable Upload Keystore signing (`ANDROID_KEYSTORE_*`) with `finally` password cleanup.
  2. Execute batchmode `.aab` build into `Y:\Learn\ProjectTotNghiep\Release\Android\`.
- **Verification Gate (Stage 5):**
  - Run `powershell -ExecutionPolicy Bypass -File "Y:\Learn\ProjectTotNghiep\GooglePlayReleasePreparation\tools\verify_android_release.ps1" -ArtifactPath "<path-to-built.aab>"`.
  - Confirm:
    1. `13/13` `.so` files inside `.aab` have `LOAD Align = 0x4000` (`16 KB` PASS).
    2. Signed with Upload Keystore (NOT `CN=Android Debug`).
    3. `0` leaked `pve_log_config.local.json` or secret keys inside `.aab`.
    4. `com.android.vending.BILLING` is ABSENT from merged manifest.
    5. `*.symbols.zip` exists alongside `.aab`.
    6. `git status` confirms zero untracked keystores or committed secrets.

Report the complete verification output and stop for human QA testing on physical Android + `16 KB` Emulator per `18_RELEASE_QA_CHECKLIST.md`.
```
