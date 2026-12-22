# MediaControll
An ultra-minimal compact dark-card Windows 11 media controller that lives in your system tray and works with any app supporting Windows System Media Transport Controls (Spotify, Chrome, Edge, Firefox, VLC, Apple Music, Media Player, and more).

## Features
- **Minimal dark flyout card** (`344 × 108 px`): album art, source label, track title, artist, and **Previous / Play-Pause / Next** buttons only.
- **Dynamic tray icon:** changes between **Playing** (two rounded pause bars + green dot), **Paused** (rounded play triangle), and **Idle** (muted note), adapting to light/dark Windows taskbar themes.
- **Global hotkey:** `Ctrl + Alt + M` toggles the flyout from anywhere.
- **Start with Windows:** toggle directly from the tray right-click menu.
- **Single-instance wake-up:** prevents duplicate tray icons and reveals the flyout if launched again.
- **Store-ready auto-start:** uses `Windows.ApplicationModel.StartupTask` when packaged as MSIX, with Registry fallback for unpackaged builds.

## Controls

| Action | Behavior |
| --- | --- |
| **Tray Left-click** | Toggle flyout card |
| **Tray Double-click** | Play / Pause |
| **Tray Middle-click** | Play / Pause |
| **Tray Right-click** | Context menu (`Play`/`Pause`, `Next`, `Previous`, `Start with Windows`, `Exit`) |
| **Click album art / track title** *(flyout open)* | Open / focus the playing app (e.g., Chrome, Spotify) |
| **`Ctrl + Alt + M`** | Toggle flyout globally |
| **`Esc`** *(flyout open)* | Hide flyout |
| **`Space`** *(flyout open)* | Play / Pause |
| **`←` / `→`** *(flyout open)* | Previous / Next track |

## Build & Run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows 10/11.

```powershell
# Build Release
dotnet build -c Release

# Publish runnable output to .\publish\
dotnet publish -c Release -o publish

# Run
.\publish\MediaControll.exe
```

## Publishing & Legal

- Microsoft Store publishing checklist: [STORE_PUBLISHING.md](STORE_PUBLISHING.md)
- Store listing copy: [STORE_LISTING.md](STORE_LISTING.md)
- Privacy policy: [PRIVACY.md](PRIVACY.md)
- License: [MIT](LICENSE)
