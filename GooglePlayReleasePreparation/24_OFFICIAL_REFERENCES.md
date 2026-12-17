# 24 — OFFICIAL POLICY & TECHNICAL REFERENCES (VERIFIED DECEMBER 2026)

Toàn bộ kết luận kỹ thuật và chính sách trong bộ hồ sơ `GooglePlayReleasePreparation/` được đối chiếu trực tiếp với các tài liệu chính thức mới nhất từ **Google Play**, **Android Developers**, **Google Firebase**, **Unity Technologies** và quy định pháp luật hiện hành tại **Việt Nam**:

---

## 1. Google Play Console & Developer Program Policies

1. **Target API Level Requirements for Google Play Apps (API 35 / Android 16 API 36 Mandate — Aug 31, 2026):**
   - https://support.google.com/googleplay/android-developer/answer/11926878
   - https://developer.android.com/google/play/requirements/target-sdk
2. **Google Play User Data Policy & Privacy Policy Requirements:**
   - https://support.google.com/googleplay/android-developer/answer/10144311
3. **Understanding Google Play's Data Safety Section:**
   - https://support.google.com/googleplay/android-developer/answer/10787469
4. **Google Play App Account & Data Deletion Requirements:**
   - https://support.google.com/googleplay/android-developer/answer/13327111
5. **Advertising ID Policy & Play Console Declaration (`com.google.android.gms.permission.AD_ID`):**
   - https://support.google.com/googleplay/android-developer/answer/6048248
6. **Intellectual Property, Impersonation & Misleading Claims Policies:**
   - https://support.google.com/googleplay/android-developer/answer/9888072 (Impersonation)
   - https://support.google.com/googleplay/android-developer/answer/9888074 (Intellectual Property)
   - https://support.google.com/googleplay/android-developer/answer/9888379 (Deceptive Behavior & Misleading Claims)
7. **Payments, Virtual Currencies, Randomized Virtual Items (Gacha Odds Disclosure) & Real-Money Gambling / Simulated Gambling:**
   - https://support.google.com/googleplay/android-developer/answer/9858738 (Payments & Randomized Virtual Items)
   - https://support.google.com/googleplay/android-developer/answer/9877032 (Real-Money Gambling, Games, and Contests)
8. **Target Audience, Families Policy & IARC Content Ratings:**
   - https://support.google.com/googleplay/android-developer/answer/9893335 (Target Audience and Content)
   - https://support.google.com/googleplay/android-developer/answer/9859655 (Content Ratings / IARC)
9. **Google Play Store Listing & Graphic Asset Specifications (`512x512` Icon, `1024x500` Feature Graphic, Screenshots, Character Limits):**
   - https://support.google.com/googleplay/android-developer/answer/9866151
10. **Play App Signing & Organization Account Verification Requirements:**
    - https://support.google.com/googleplay/android-developer/answer/9842756 (Use Play App Signing)
    - https://support.google.com/googleplay/android-developer/answer/13628312 (Developer Verification for Organizations)

---

## 2. Android Developers — `16 KB` Page Size, NDK & App Bundles

11. **Support `16 KB` Page Sizes on Android (ELF `0x4000` Alignment, CMake `-Wl,-z,max-page-size=16384`, `zipalign -P 16`, `16 KB` Emulator Testing):**
    - https://developer.android.com/guide/practices/page-sizes
12. **About Android App Bundles (`.aab`) & `bundletool` Testing:**
    - https://developer.android.com/guide/app-bundle
    - https://developer.android.com/tools/bundletool
13. **Android Network Security Configuration & Cleartext Traffic Default (`targetSdkVersion >= 28`):**
    - https://developer.android.com/privacy-and-security/security-config

---

## 3. Google Firebase Official Documentation

14. **Prepare for Google Play Data Disclosure Requirements (Firebase Android / Unity SDK Data Collection Mapping):**
    - https://firebase.google.com/docs/android/play-data-disclosure
15. **Firebase Anonymous Authentication & Deleting a User Account (`FirebaseUser.DeleteAsync`):**
    - https://firebase.google.com/docs/auth/unity/anonymous-auth
    - https://firebase.google.com/docs/auth/unity/manage-users#delete_a_user
16. **Cloud Firestore Security Rules (`request.auth.uid` Isolation):**
    - https://firebase.google.com/docs/firestore/security/get-started

---

## 4. Unity 6 (`6000.x`) Android Manual

17. **Unity 6 Android Build Settings, App Bundle (`.aab`), Native Debug Symbols & `16 KB` Page Size Support:**
    - https://docs.unity3d.com/6000.0/Documentation/Manual/android-build-settings.html
    - https://docs.unity3d.com/6000.0/Documentation/Manual/android-symbols.html
    - https://docs.unity3d.com/6000.0/Documentation/Manual/android-keystore-manager.html

---

## 5. Quy định Pháp luật Việt Nam về Phát hành Trò chơi Điện tử Trên Mạng

18. **Nghị định số `147/2024/NĐ-CP` ngày `09/11/2024` của Chính phủ về quản lý, cung cấp, sử dụng dịch vụ Internet và thông tin trên mạng (Chương IV — Trò chơi điện tử trên mạng, Điều `37` đến Điều `59`, có hiệu lực từ `25/12/2024`):**
    - Phân loại trò chơi `G1, G2, G3, G4` (Điều 37).
    - Điều kiện và thủ tục cấp Giấy chứng nhận, Giấy xác nhận thông báo phát hành trò chơi `G2, G3, G4` (Mục 2 Chương IV, Điều 48–52).
    - Dán nhãn phân loại trò chơi theo độ tuổi (`0+`, `12+`, `16+`, `18+`) và hiển thị khuyến cáo *"Chơi quá 180 phút một ngày sẽ ảnh hưởng xấu đến sức khỏe"* (Điều 38, Điều 53).
    - Quy định về vật phẩm ảo, đơn vị ảo, điểm thưởng không quy đổi thành tiền hoặc tài sản giao dịch ngoài trò chơi (Điều 55).
    - Cổng Thông tin điện tử Chính phủ: https://vanban.chinhphu.vn/?pageid=27160&docid=211761
