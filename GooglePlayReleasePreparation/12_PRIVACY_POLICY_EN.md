# PRIVACY POLICY — [GAME_NAME] (DRAFT)

- **Effective Date:** `[EFFECTIVE_DATE_YYYY_MM_DD]`
- **Last Updated:** `[LAST_UPDATED_YYYY_MM_DD]`
- **Publisher / Data Controller:** `[COMPANY_LEGAL_NAME]`
- **Registered Address:** `[COMPANY_REGISTERED_ADDRESS]`
- **Privacy Contact Email:** `[PRIVACY_CONTACT_EMAIL]`
- **Data Deletion Request URL:** `[DATA_DELETION_REQUEST_URL]`

This Privacy Policy explains how **`[COMPANY_LEGAL_NAME]`** ("we", "us", or "our") collects, uses, stores, and safeguards information when you download, install, and play the mobile game **`[GAME_NAME]`** (the "Game").

---

## 1. Information We Collect

The Game does **not** ask you to register with your real name, email address, phone number, contacts, photos, microphone, or precise GPS location. When you play the Game, the following technical and gameplay data is collected automatically:

### 1.1. Anonymous Identifiers and Device Metadata
- **Anonymous User ID (`user_id`):** Upon first launch, *Firebase Anonymous Authentication* generates a random, pseudonymous identifier not linked to your real-world identity to distinguish application sessions across devices.
- **Device & Analytics Identifiers:** Firebase App-Instance ID and Google Advertising ID (`AD_ID`), subject to your Android system privacy settings.
- **Technical Device Information:** Device model, Android operating system version, system language, platform, application version, engine version, and coarse country/region location inferred automatically from your network IP address.

### 1.2. App Activity and Gameplay Telemetry
- **Navigation and Session Events:** App launch timestamps, session duration, visited in-game screens (`screen_view`), and match start/end events.
- **Volleyball Match Logs:** Pseudonymous match identifier (`match_id`), in-match character attributes (`ATK`, `DEF`, `SPD`, `JMP`), frame-level gameplay action inputs during matches (left/right movement and volleyball actions such as bump, set, serve, jump, spike, and slide for both player and AI bot), and final match scores.

### 1.3. Locally Stored Progression Data
- Your single-player game progression — including in-game virtual currencies (Gold, Diamonds, EXP), unlocked characters, stat upgrades, campaign stage stars, and audio/control preferences — is stored locally within the Game's private storage directory on your device.

---

## 2. How We Use Information

We process the collected data solely for the following purposes:
1. **Core Game Operation:** Initializing pseudonymous sessions and maintaining reliable performance across Android devices.
2. **Analytics and Gameplay Balancing:** Measuring stage completion rates, match outcomes, and technical stability to improve player experience.
3. **AI Bot Research and Training:** Pseudonymous match action logs (`Start`, `Action`, and `End` packets) are analyzed offline on our backend servers to train and improve the tactical behavior of in-game computer-controlled AI opponents.

---

## 3. Service Providers and Data Sharing

We **do not sell** or rent user data to data brokers or third-party advertising networks. Collected data is processed exclusively through:
- **Google Firebase (Google LLC):** Used as our cloud service provider for *Firebase Anonymous Authentication*, *Cloud Firestore*, and *Google Analytics for Firebase*. Learn more in Google's Privacy Policy: https://policies.google.com/privacy
- **`[COMPANY_LEGAL_NAME]` Backend Telemetry Server:** Securely stores pseudonymous match gameplay logs for internal analytics and AI opponent training.

We may disclose information only when legally required to comply with applicable laws, regulations, or valid legal processes.

---

## 4. Data Security and Retention

- **Encryption in Transit:** All network communication leaving your device to Google Firebase and our backend server is encrypted via **HTTPS / TLS**.
- **Data Retention:** Pseudonymous data associated with your `User ID` is retained while you actively use the Game and for up to **`[RETENTION_PERIOD_E.G._24_MONTHS]`** of inactivity, unless you request deletion earlier. Thereafter, records are permanently deleted or irreversibly aggregated.

---

## 5. Your Rights and Account / Data Deletion

You have full control over data associated with your installation:
1. **In-App Account & Data Deletion:** Navigate to **Settings -> Privacy / Delete Account & Data** `[CONFIRM_IN_APP_MENU_PATH]` to permanently delete your anonymous `User ID`, server-side device/match records, and local save progress.
2. **Web / Email Deletion Request (Without Reinstalling the Game):** Visit **`[DATA_DELETION_REQUEST_URL]`** or contact **`[PRIVACY_CONTACT_EMAIL]`** with your in-game `User ID` (viewable in Settings). We will process and complete server-side data deletion within **`[DELETION_SLA_E.G._30_DAYS]`** calendar days.
3. **Resetting or Deleting Your Advertising ID:** You can reset or delete your Google Advertising ID at any time under **Android Settings -> Google -> Privacy & security -> Ads**.

---

## 6. Children's Privacy

The Game is intended for players aged **`[MINIMUM_AGE_E.G._13]` and older** and is not directed to children under the age of 13 (or the applicable minimum age of digital consent in your jurisdiction). We do not knowingly collect personal information from children. If you believe a child has submitted data through the Game, please contact **`[PRIVACY_CONTACT_EMAIL]`** for prompt removal.

---

## 7. Changes to This Policy & Contact Us

We may update this Privacy Policy periodically to reflect technical or legal updates. The latest version will always remain accessible at our published Privacy Policy URL with an updated effective date.

For any privacy inquiries or deletion requests, please contact:
- **Entity:** `[COMPANY_LEGAL_NAME]`
- **Email:** `[PRIVACY_CONTACT_EMAIL]`
- **Website:** `[COMPANY_WEBSITE_URL]`
