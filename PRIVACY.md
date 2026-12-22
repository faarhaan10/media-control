# Privacy Policy & Terms of Use — Media Control 2027

**Effective date:** December 22, 2026  
**Developer / Publisher:** Farhan Elias (`farhan10`)

By installing, launching, or using **Media Control 2027** ("the App"), you acknowledge and agree to this Privacy Policy and Terms of Use.

---

## 1. Data Collection (Zero Personal Data Collected)

**Media Control 2027 does not collect, store, transmit, sell, or share any personal data.**

- **No network access:** The App operates completely offline and does not connect to the internet or any remote servers.
- **No analytics or telemetry:** No usage tracking, crash reporting, advertising identifiers, cookies, or diagnostic uploads are included in the App.
- **No accounts or sign-ins:** No registration, email address, or personal information is requested or required.

---

## 2. Local Device APIs Used

To provide its core functionality, the App interacts strictly with local Windows APIs on your device:

- **System Media Transport Controls (SMTC):** Reads the currently active track title, artist, album artwork, source application name, and playback state **in memory only** to display the flyout card and send play, pause, next, and previous commands. None of this information is saved to disk, logged, or sent off your device.
- **System Tray, Global Hotkey & Window Focus:** Uses local Windows desktop APIs (`NotifyIcon`, `RegisterHotKey` for `Ctrl + Alt + M`, and `EnumWindows` / `SetForegroundWindow`) solely to display the tray icon, respond to your hotkey, and bring the active media application window to the foreground when you click the banner.
- **Startup Preference:** Uses the official Windows `StartupTask` API (or the current user's Registry `Run` key in unpackaged/GitHub builds) solely to remember whether you enabled "Start with Windows."

---

## 3. Third-Party Applications & Platform Services

- **Third-Party Media Apps:** The App works alongside third-party media players and browsers (such as Chrome, Edge, Firefox, Spotify, VLC, Apple Music, or Windows Media Player) through Windows' standard media controls. **Media Control 2027 is not affiliated with, endorsed by, or responsible for** those third-party applications, their content, their availability, their privacy practices, or any changes they or Windows may make that affect compatibility.
- **Microsoft Store & Platform Data:** If you install the App through the Microsoft Store, Microsoft may independently collect download statistics, crash data, or platform telemetry under your Windows privacy settings and Microsoft's own Privacy Statement. The Developer has no control over Microsoft's data collection.

---

## 4. Voluntary Use & Assumption of Risk

**You choose to download, install, and use Media Control 2027 completely voluntarily and at your own discretion and risk.** If you do not agree with these terms, simply do not install or use the App (or uninstall it at any time).

---

## 5. "AS IS" Disclaimer & Limitation of Liability

- **No Warranties:** To the maximum extent permitted by applicable law, the App is provided **"AS IS"** and **"AS AVAILABLE"**, without warranties of any kind—whether express, implied, or statutory—including but not limited to implied warranties of merchantability, fitness for a particular purpose, reliability, compatibility, or non-infringement.
- **No Liability:** To the maximum extent permitted by applicable law, in no event shall the Developer or Publisher be liable for any direct, indirect, incidental, special, consequential, or exemplary damages (including loss of data, interruption of work, system or software issues, or incompatibility with other applications or OS updates) arising out of or related to the use of, or inability to use, the App—even if advised of the possibility of such damages.
- **No Guaranteed Maintenance:** The Developer is under no obligation to provide ongoing support, bug fixes, feature additions, or updates, and reserves the right to modify, suspend, or discontinue the App (or any feature) at any time without prior notice.

---

## 6. Children's Privacy

Because Media Control 2027 collects no personal information from anyone, it does not knowingly collect personal data from children under the age of 13 (or the equivalent minimum age in your jurisdiction).

---

## 7. Updates to This Policy

This Privacy Policy and Terms of Use may be updated from time to time. Changes will be posted at this URL with an updated effective date. Your continued use of the App after any update constitutes acceptance of the revised terms.

---

## 8. Contact

For questions, bug reports, or privacy inquiries, please open an issue on GitHub:  
https://github.com/faarhaan10/media-control/issues
