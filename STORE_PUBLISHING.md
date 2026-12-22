# Microsoft Store Publishing Tracker

A living checklist tracking everything needed to publish **MediaControll** to the Microsoft Store.

---

## Current Status

### Already Done
- [x] Core Windows 11 system tray app (C# / WPF on .NET 10)
- [x] Native SMTC integration (works with Spotify, Chrome, Edge, Firefox, VLC, etc.)
- [x] Minimal dark flyout card (album art, source label, title, artist, Prev / Play-Pause / Next)
- [x] Dynamic theme-aware tray icon (`Idle`, `Paused`, `Playing`) + tooltip
- [x] Single-click tray icon to toggle flyout (with deactivate debounce)
- [x] Double-click and middle-click tray icon for Play/Pause
- [x] Right-click dark context menu (Play/Pause, Next, Previous, Start with Windows, Exit)
- [x] Global hotkey (`Ctrl + Alt + M`) to toggle flyout
- [x] Single-instance mutex protection
- [x] Clickable banner (album art / track title) to focus the playing app
- [x] Local Git repository & GitHub-ready files (`.gitignore`, `README.md`)
- [x] Push repository to GitHub

### Pending
- [ ] Complete Phases 1–5 below when ready for Store submission

---

## Phase 1 — Account & Naming
- [ ] Sign up for a free Individual Developer account at [storedeveloper.microsoft.com](https://storedeveloper.microsoft.com) (no $19 fee; Microsoft account + government ID/selfie verification)
- [ ] Wait for identity verification approval
- [ ] Decide on final Store app name (note: `MediaControll` has two `l`s — decide whether to keep it, fix to `MediaControl`, or pick a brand name like `MediaCard` / `TrayPlay` / `MiniMedia`)
- [ ] Reserve the app name in Microsoft Partner Center

## Phase 2 — Code Changes Required for Store Certification
- [ ] **First-launch visibility:** Automatically show the flyout card on launch (and wake/toggle the existing instance if launched again) so reviewers and users see UI immediately when clicking **Open** in the Store
- [ ] **Store-compliant auto-start:** Implement `Windows.ApplicationModel.StartupTask` when running with package identity (MSIX), keeping the `HKCU\...\Run` Registry fallback only for unpackaged/GitHub builds
- [ ] **Optional polish:**
  - [ ] Tiny Settings dialog/view (custom global hotkey, app version / About)
  - [ ] Friendly notice if `Ctrl + Alt + M` is already claimed by another app
  - [ ] Graceful error handling / logging review

## Phase 3 — Branding & Store Assets
- [ ] Create app icon (`.ico` with 16, 24, 32, 48, 64, 128, 256 px)
- [ ] Generate required MSIX / Store tile PNGs:
  - [ ] `Square44x44Logo` (and targetsize variants)
  - [ ] `StoreLogo` (`50×50`)
  - [ ] `Square150x150Logo` (`150×150`)
  - [ ] `Wide310x150Logo` (`310×150`)
  - [ ] `Square310x310Logo` (`310×310`)
- [ ] Capture 2–4 clean Windows 11 screenshots (e.g., flyout playing music, empty state, tray icon)

## Phase 4 — MSIX Packaging & Certification
- [ ] Add `Package.appxmanifest` (or Windows Application Packaging Project) with:
  - [ ] `runFullTrust` restricted capability (required for packaged Win32/WPF desktop apps)
  - [ ] `uap5:StartupTask` declaration for Store-compliant auto-start
  - [ ] Proper publisher identity matching Partner Center
- [ ] Build a **self-contained** `.msixupload` / `.msix` bundle (so users do not need .NET 10 installed separately)
- [ ] Test installing and uninstalling the `.msix` locally
- [ ] Run the **Windows App Certification Kit (WACK)** and resolve any warnings/failures

## Phase 5 — Store Listing & Submission
- [ ] Host a simple Privacy Policy page (e.g., `PRIVACY.md` in the GitHub repo or GitHub Pages) stating zero personal data is collected or transmitted
- [ ] Write Store listing:
  - [ ] Short & clear description
  - [ ] Feature bullets & keyboard/mouse controls
  - [ ] Search keywords & category (Utilities & tools / Music)
- [ ] Complete IARC age rating questionnaire & support contact info
- [ ] Upload `.msixupload`, screenshots, and metadata to Partner Center
- [ ] Submit for Microsoft Store certification review
