# Privacy Policy — Media Control 2027

**Effective date:** December 22, 2026  
**Developer / Publisher:** Farhan Elias (`farhan10`)

Media Control 2027 ("the App") is a lightweight Windows utility that displays and controls media playback currently active on your device.

## Data Collection

**Media Control 2027 does not collect, store, transmit, or share any personal data.**

- **No network access:** The App does not connect to the internet or any remote servers.
- **No analytics or telemetry:** No usage metrics, crash reports, advertising identifiers, or tracking technologies are included.
- **No accounts or sign-ins:** No registration or login is required.

## Local Device APIs Used

To perform its core functionality, the App uses only local Windows APIs on your device:

- **System Media Transport Controls (SMTC):** Reads the currently playing track title, artist, album artwork, source app name, and playback status locally in memory to display the flyout card and send play/pause/next/previous commands. Nothing is saved to disk or sent off your device.
- **Startup Preference:** Uses the official Windows `StartupTask` API (or the current user's Registry Run key in unpackaged builds) solely to remember whether you enabled "Start with Windows".
- **Global Hotkey (`Ctrl + Alt + M`):** Registers a local keyboard shortcut so you can toggle the flyout window.

## Third Parties

Media Control 2027 does not integrate with any third-party analytics, advertising, or cloud services.

## Contact

If you have questions about this privacy policy, please open an issue at:  
https://github.com/faarhaan10/media-control/issues
