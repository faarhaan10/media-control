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
- [x] Sign up for a free Individual Developer account at [storedeveloper.microsoft.com](https://storedeveloper.microsoft.com) (no $19 fee; Microsoft account + government ID/selfie verification)
- [ ] Confirm identity verification is approved
- [ ] Decide on final Store app name (note: `MediaControll` has two `l`s — decide whether to keep it, fix to `MediaControl`, or pick a brand name like `MediaCard` / `TrayPlay` / `MiniMedia`)
- [ ] Reserve the app name in Microsoft Partner Center

## Phase 2 — Code Changes Required for Store Certification
- [x] **First-launch visibility:** Automatically show the flyout card on launch (skipped on silent auto-start) and wake/show the existing instance when launched again
- [x] **Store-compliant auto-start:** Uses `Windows.ApplicationModel.StartupTask` when running with MSIX package identity, keeping the `HKCU\...\Run` Registry fallback for unpackaged/GitHub builds
- [ ] **Optional polish:**
  - [ ] Tiny Settings dialog/view (custom global hotkey, app version / About)
  - [ ] Friendly notice if `Ctrl + Alt + M` is already claimed by another app
  - [ ] Graceful error handling / logging review

## Phase 3 — Branding & Store Assets
- [x] Create app icon (`Assets/AppIcon.ico` with 16, 24, 32, 48, 64, 128, 256 px)
- [x] Generate required MSIX / Store tile PNGs via `scripts/generate-assets.ps1`:
  - [x] `Square44x44Logo` (scale-100, scale-200, and targetsize 24/48 unplated)
  - [x] `StoreLogo` (`50×50`, scale-200, scale-400)
  - [x] `Square150x150Logo` (`150×150`, scale-200)
  - [x] `Wide310x150Logo` (`310×150`)
  - [x] `Square310x310Logo` (`310×310`)
  - [x] `SplashScreen` (`620×300`)
- [ ] Capture 2–4 clean Windows 11 screenshots (e.g., flyout playing music, empty state, tray icon)

## Phase 4 — MSIX Packaging & Certification
- [x] Add `Packaging/Package.appxmanifest` with:
  - [x] `runFullTrust` restricted capability (required for packaged Win32/WPF desktop apps)
  - [x] `uap5:StartupTask` declaration for Store-compliant auto-start (`MediaControllStartup`)
  - [ ] Replace placeholder `Name` and `Publisher` with exact Partner Center values
- [x] Add self-contained packaging script (`scripts/build-msix.ps1`)
- [x] Install Windows SDK (`10.0.26100.7705` — provides `makeappx.exe` and WACK `appcert.exe`)
- [x] Verify self-contained test MSIX build (`dist\MediaControll_win-x64.msix` packed cleanly with 0 errors)
- [ ] Rebuild `.msix` with final Partner Center identity, test installing/uninstalling locally, and run **Windows App Certification Kit (WACK)**

## Phase 5 — Store Listing & Submission
- [x] Add Privacy Policy (`PRIVACY.md` — zero data collected; link via GitHub)
- [x] Add MIT `LICENSE`
- [x] Draft Store listing copy (`STORE_LISTING.md` — descriptions, features, keywords, category)
- [ ] Complete IARC age rating questionnaire & support contact info in Partner Center
- [ ] Upload `.msix`, screenshots, and metadata to Partner Center
- [ ] Submit for Microsoft Store certification review
