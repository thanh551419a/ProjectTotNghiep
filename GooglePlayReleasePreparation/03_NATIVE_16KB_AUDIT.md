# 03 — NATIVE 16 KB MEMORY PAGE SIZE & ELF ALIGNMENT AUDIT

## 1. Yêu cầu Chính thức của Google Play & Android 15/16+

Theo tài liệu chính thức của **Android Developers** (*Support 16 KB page sizes*) và **Google Play Policy**:
- Các thiết bị Android 64-bit đời mới chạy Android 15 (API 35) và Android 16 (API 36) trở đi có thể sử dụng kích thước trang bộ nhớ nhân (kernel memory page size) **`16 KB` (`16,384 bytes` = `0x4000`)** thay vì `4 KB` (`0x1000`) truyền thống.
- Mọi ứng dụng chứa mã native (`.so` C/C++/IL2CPP) nhắm tới **API level 35 trở lên** trên Google Play **bắt buộc** phải đáp ứng đồng thời 2 điều kiện:
  1. **ELF Segment Alignment:** Mọi `PT_LOAD` (`LOAD`) segment bên trong tất cả các tệp `.so` 64-bit (`arm64-v8a`, `x86_64`) phải có trường `p_align >= 0x4000` (`16384`). Nếu bất kỳ `.so` nào có `p_align = 0x1000`, `dlopen()` (`DllImport("SpikeCrossCore")`) sẽ thất bại ngay khi khởi chạy trên thiết bị `16 KB` với lỗi `ELF TLS/LOAD segment alignment is not 16KB-aligned`, gây crash hoặc treo màn hình trận đấu, đồng thời bị Google Play Console chặn phát hành.
  2. **Uncompressed Shared Library ZIP Alignment:** Khi đóng gói với `android:extractNativeLibs="false"` (mặc định của Android App Bundle `.aab` trên AGP `8.5.1+` / `9.0.0`), các tệp `.so` không nén trong APK sinh ra phải được căn lề ở ranh giới `16 KB` (`zipalign -P 16 4`).

---

## 2. Kết quả Kiểm toán Thực tế `13/13` Thư viện `.so` (`llvm-readelf -l`)

Công cụ kiểm tra: `llvm-readelf.exe` từ Android NDK `r27c` (`27.2.12479018`) đi kèm Unity `6000.5.8f1`, chạy trực tiếp trên toàn bộ thư viện trích xuất từ `Release/Android/TheSpikeCross-v1.0-arm64.apk` (`lib/arm64-v8a/`) và tệp gốc `Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`.

| STT | Thư viện Native (`arm64-v8a`) | Nguồn gốc | Kích thước trong APK | `LOAD` Segment `p_align` | Kết quả `16 KB` |
|---:|---|---|---:|---|---|
| 1 | `libSpikeCrossCore.so` | **C++20 Simulation Core (`core-os-lib`)** | `1,259,952 B` | **`0x1000` (`4 KB`)** | **FAIL (`P0-01`)** |
| 2 | `libunity.so` | Unity `6000.5.8f1` Engine | `19,990,208 B` | `0x4000` (`16 KB`) | **PASS** |
| 3 | `libil2cpp.so` | Unity `6000.5.8f1` IL2CPP Scripting | `33,341,288 B` | `0x4000` (`16 KB`) | **PASS** |
| 4 | `libmain.so` | Unity Android Entry Point | `17,528 B` | `0x4000` (`16 KB`) | **PASS** |
| 5 | `libgame.so` | Unity `GameActivity` Bridge | `714,416 B` | `0x4000` (`16 KB`) | **PASS** |
| 6 | `libswappywrapper.so` | Android Frame Pacing (Swappy) | `151,128 B` | `0x4000` (`16 KB`) | **PASS** |
| 7 | `libc++_shared.so` | Android NDK `r27c` C++ Runtime | `1,291,680 B` | `0x4000` (`16 KB`) | **PASS** |
| 8 | `lib_burst_generated.so` | Unity Burst Compiler | `102,424 B` | `0x4000` (`16 KB`) | **PASS** |
| 9 | `libdatastore_shared_counter.so` | AndroidX DataStore (Firebase Auth/Analytics) | `12,800 B` | `0x4000` (`16 KB`) | **PASS** |
| 10 | `libFirebaseCppApp-14_2_0.so` | Firebase Unity SDK `14.2.0` Core | `4,202,448 B` | `0x4000` (`16 KB`) | **PASS** |
| 11 | `libFirebaseCppAuth.so` | Firebase Unity SDK `14.2.0` Auth | `2,169,360 B` | `0x4000` (`16 KB`) | **PASS** |
| 12 | `libFirebaseCppAnalytics.so` | Firebase Unity SDK `14.2.0` Analytics | `169,376 B` | `0x4000` (`16 KB`) | **PASS** |
| 13 | `libFirebaseCppFirestore.so` | Firebase Unity SDK `14.2.0` Firestore | `6,064,344 B` | `0x4000` (`16 KB`) | **PASS** |

> **Nhận xét tích cực:** Toàn bộ chuỗi thư viện bên thứ ba (Unity `6000.5.8f1` và Firebase Unity SDK `14.2.0`) **đã đạt chuẩn `16 KB` (`0x4000`) 100%**, do đó **không cần nâng cấp phiên bản Unity hay Firebase SDK**. Duy nhất thư viện nội bộ `libSpikeCrossCore.so` cần bổ sung 1 dòng cờ linker CMake!

---

## 3. Bằng chứng Kỹ thuật Chi tiết trên `libSpikeCrossCore.so`

### 3.1. Bảng Program Headers hiện tại (`llvm-readelf -l`)
Cả bản đóng gói trong APK và bản mới nhất tại `presentation layer/TheSpike/My project/Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so` (`6,631,528 B`, `SHA256: F87C337C751E71A5143F57899E31C88BEB2EA76315FA7F21ACDF3DE6CC617C32`) đều có cùng cấu trúc `LOAD` segments căn lề `0x1000`:

```text
Elf file type is DYN (Shared object file)
Entry point 0x57070
Program Headers:
  Type           Offset   VirtAddr           PhysAddr           FileSiz  MemSiz   Flg Align
  LOAD           0x000000 0x0000000000000000 0x0000000000000000 0x1166f0 0x1166f0 R E 0x1000
  LOAD           0x1166f0 0x00000000001176f0 0x00000000001176f0 0x007c20 0x007e30 RW  0x1000
  LOAD           0x11e310 0x0000000000120310 0x0000000000120310 0x000070 0x000ad0 RW  0x1000
  TLS            0x1166f0 0x00000000001176f0 0x00000000001176f0 0x000000 0x000008 R   0x8
  GNU_RELRO      0x1166f0 0x00000000001176f0 0x00000000001176f0 0x007910 0x007910 R   0x1
```

### 3.2. Phụ thuộc Động (`DT_NEEDED` từ `llvm-readelf -d`)
`libSpikeCrossCore.so` chỉ phụ thuộc vào 3 thư viện hệ thống chuẩn của Android Bionic (`c++_static` đã nhúng tĩnh):
- `libm.so`
- `libdl.so`
- `libc.so`

Không có bất kỳ phụ thuộc tĩnh `.a` bên ngoài nào bị biên dịch cứng với hằng số `PAGE_SIZE = 4096`. Kiểm tra mã nguồn `core-os-lib/Source/**` cũng xác nhận lõi mô phỏng C++20 chỉ dùng bộ cấp phát chuẩn (`std::vector`, stack/heap C++) và **không hề gọi `mmap`, `mprotect`, hay dùng macro `PAGE_SIZE` / `4096`**.

### 3.3. Nguyên nhân Gốc rễ trong `CMakeLists.txt` & `CMakeCache.txt`
- Trong `Release/build_android_arm64/CMakeCache.txt`, `libSpikeCrossCore.so` được cấu hình bằng Android NDK `r27c` (`27.2.12479018`).
- Trên NDK `r27` (trước NDK `r28`), trình liên kết `ld.lld` vẫn giữ mặc định `max-page-size=4096` cho `aarch64-linux-android` trừ khi truyền `ANDROID_SUPPORT_FLEXIBLE_PAGE_SIZES=ON` vào toolchain CMake hoặc truyền trực tiếp `-Wl,-z,max-page-size=16384` vào `target_link_options`.
- Trong `core-os-lib/Source/Simulation/CMakeLists.txt` (`L29-L82`), target `SpikeCrossCore` hiện chưa khai báo tùy chọn này.

---

## 4. Kiểm toán ZIP Alignment & `extractNativeLibs`

- Chạy `zipalign -c -v 4` và `zipalign -c -P 16 -v 4` trên `Release/Android/TheSpikeCross-v1.0-arm64.apk`: **`Verification successful`**.
- **Lưu ý quan trọng khi chuyển sang `.aab`:**
  - Trong APK hiện tại, `aapt2 dump xmltree AndroidManifest.xml` cho thấy `android:extractNativeLibs="true"` và cả 13 tệp `.so` đều ở trạng thái **`Compressed` (Deflate)**. Vì `zipalign -P 16` chỉ kiểm tra ranh giới `16 KB` trên các tệp `.so` **không nén (`Stored`)**, việc APK vượt qua `zipalign -P 16` chưa chứng minh được cấu hình không nén của AAB.
  - Khi xuất **`.aab`** với Android Gradle Plugin `9.0.0` (đi kèm Unity `6000.5.8f1`), Play App Signing sẽ phân phối split APK với `.so` không nén được căn lề `16 KB` tự động bởi AGP `9.0.0` / `bundletool`. Tuy nhiên, bước kiểm chứng bằng `bundletool build-apks` + `zipalign -c -P 16 -v 4` trên split APK sinh từ `.aab` là **bắt buộc** trong giai đoạn triển khai sau bảo vệ.

---

## 5. Phương án Khắc phục Tối thiểu (Zero Gameplay Impact)

> **Chỉ thực hiện trên nhánh `release/google-play` sau khi hoàn thành bảo vệ đồ án tốt nghiệp.**

### Bước 1 — Cập nhật `core-os-lib/Source/Simulation/CMakeLists.txt`
Ngay sau khối `add_library(SpikeCrossCore SHARED ...)` (khoảng dòng `56`), thêm khối cấu hình linker cho Android:

```cmake
if(ANDROID)
    # Google Play mandatory 16 KB memory page size compatibility (ELF PT_LOAD p_align = 0x4000)
    target_link_options(SpikeCrossCore PRIVATE
        "-Wl,-z,max-page-size=16384"
    )
endif()
```

### Bước 2 — Cấu hình lại & Biên dịch bằng NDK `r27c`
```powershell
$ndk = "C:/Program Files/Unity/Hub/Editor/6000.5.8f1/Editor/Data/PlaybackEngines/AndroidPlayer/NDK"
cmake -S "Y:/Learn/ProjectTotNghiep/core-os-lib/Source/Simulation" `
      -B "Y:/Learn/ProjectTotNghiep/Release/build_android_arm64" `
      -G Ninja `
      -DCMAKE_TOOLCHAIN_FILE="$ndk/build/cmake/android.toolchain.cmake" `
      -DANDROID_ABI=arm64-v8a `
      -DANDROID_PLATFORM=android-26 `
      -DANDROID_STL=c++_static `
      -DANDROID_SUPPORT_FLEXIBLE_PAGE_SIZES=ON `
      -DCMAKE_BUILD_TYPE=Release

cmake --build "Y:/Learn/ProjectTotNghiep/Release/build_android_arm64" --config Release
```
*(Ghi chú: Nâng `ANDROID_PLATFORM` từ `android-24` lên `android-26` để đồng bộ với `minSdkVersion = 26` của Unity `ProjectSettings.asset`, hoặc giữ `android-24` vẫn hoàn toàn tương thích).*

### Bước 3 — Lưu giữ bản `.so` có Debug Symbols & Copy vào Unity
- Bản `libSpikeCrossCore.so` sinh ra chứa đầy đủ `.debug_*` và `.symtab` (~`6.6 MB`). Copy tệp này vào `presentation layer/TheSpike/My project/Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so`.
- Khi Unity build `.aab` với `EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public`, Unity sẽ tự động tách bảng ký hiệu của `libSpikeCrossCore.so`, `libil2cpp.so`, `libunity.so` vào tệp `*-symbols.zip` (để tải lên Google Play Console phục vụ đọc stack trace C++ nếu có crash) và strip gọn bản `.so` bên trong `.aab` xuống ~`1.26 MB`.

### Bước 4 — Lệnh Kiểm chứng Bắt buộc (`PASS` Criteria)
```powershell
$readelf = "C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Data\PlaybackEngines\AndroidPlayer\NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-readelf.exe"
& $readelf -l "Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project\Assets\Plugins\Android\libs\arm64-v8a\libSpikeCrossCore.so"
```
- **Tiêu chí đạt (`PASS`):** Tất cả các dòng `LOAD` đều kết thúc bằng **`0x4000`** (không còn bất kỳ dòng `LOAD` nào có `0x1000`).
- **Tác động lên Gameplay / ABI:** **`0%`**. Thay đổi này chỉ dịch chuyển padding căn lề trang giữa các segment mã máy và dữ liệu trong tệp ELF `.so`, không thay đổi bất kỳ phép toán dấu phẩy động, tốc độ tick `60 Hz` hay byte offset nào của C ABI (`36B / 156B / 4772B`).
