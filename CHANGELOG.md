# Changelog — Dare World Radio Linux

## [4.7.1] - 2026-12-31 (Windows, Android & Linux — Favorites Navigation, Auto-Skip & Precise Linux Packages)
- **Fixed Next / Previous Navigation in Favorites (including single-favorite queues)**: Added unified Favorites queue tracking (`PlaybackQueueNavigator`) in `DareWorldRadio.Core` and `MainWindow`. When only one favorite station is added (e.g. AVAZ Radio), **Next** / **Previous** seamlessly transitions to a different working station from the catalog with clear Orca / AT-SPI2 announcements instead of replaying the same station.
- **Implemented Reliable Auto-Skip for Broken Radio Streams (`AutoSkipBrokenStation`)**: Wired `AutoSkipCoordinator` into `MainWindow` and enhanced `RadioPlayerService` with unexpected LibVLC `Stopped` detection, per-session drop guards, offline checks, fast-fail for initially dead servers, loop protection (max 10 consecutive skips), and automatic catalog fallback with Orca announcements.
- **Added Precise Linux Packages & Repository Alignment**: Upgraded `.deb` (precise Debian/Ubuntu dependencies, `md5sums`, DEP-5 copyright), added native `.rpm` (`Installer/build-rpm.sh` for Fedora/RHEL/openSUSE), upgraded `.AppImage` (embedded AppStream metadata) and Portable `.tar.gz` (`install-desktop-entry.sh`, `README-PORTABLE.txt`), added Arch `PKGBUILD`, Flatpak manifest, `UpdateDeliveryMode.RpmPackage`, `LinuxRpm` stats tracking, `AGENTS.md`, dynamic CI versioning, and synchronized `version-history.json` and all 27 localizations with Windows and Android 4.7.1.

## [4.7.0] - 2026-12-29 (Final Planned 2026 Release - Windows, Android & Linux)
- **What's New - Per-Section Copy Buttons**: Settings Tab 13 and the full What's New dialog now display every published version with structured sections (*What's New*, *What's Fixed*, *What's Changed*, *What's Removed*) and a dedicated **Copy** (*Kopiraj*) button next to each section.
- **Full Orca / AT-SPI2 Accessibility**: Every per-section Copy button exposes a clear version-qualified accessible name and triggers spoken confirmation upon copying.
- **Three-Platform Parity**: Aligned four-section bucketing, copy text formatting, all 27 localizations, and byte-identical ersion-history.json (55 releases) with Windows and Android 4.7.0.
## [4.6.7] - 2026-12-29

### Added & Improved
- **Restored & Unified Copy Stream URL (Windows, Linux & Android)**:
  - Added a native GTK 4 accessible station context menu (`Menu` key, `Shift+F10`, and right-click) with **Kopiraj URL adresu / Copy Stream URL**, Play, Favorite, Record, Share, and Open Website.
  - Added `Copy Stream URL` (`app.copy-stream-url`) to the top `Stations` menu bar alongside the toolbar button and `Ctrl+Shift+C` shortcut.
  - Upgraded `CopySelectedUrl` with full stream URL validation (`UrlResolved` -> `Url` -> `BackupUrl1` -> `BackupUrl2`), clipboard status verification, visible status bar feedback, and localized Orca / AT-SPI2 announcements across all 27 languages.
- **Version History**: Unified `version-history.json` updated to `4.6.7` across Linux, Windows, and Android.

## [4.6.6] - 2026-12-29

### Added & Synchronized (Windows, Android & Linux Full 3-Platform Parity)
- **Tab 14 — Download & Update Statistics (14/30):** Fully synchronized with Windows and Android 4.6.6 — structured Orca/AT-SPI2-accessible cards showing unified GitHub release downloads for Windows (Setup EXE, Portable ZIP, Update ZIP), Android (APK), and Linux (`.deb`, `.AppImage`, Portable `.tar.gz`), latest version + release date per platform, updates comparison table with per-version counts & dates across all three platforms, complete release history, summary copy, and CSV export.
- **Tab 13 — What's New:** Unified clean UTF-8 `version-history.json` synchronized identically across Windows, Android, and Linux (complete release history v1.0.0 – v4.6.6) with inline platform filters (All, Windows, Android, Linux, Shared), search, "View All Changes" toggle, copy single version, and copy all versions.
- **Tab 8 — Updates:** Automatic update checking alongside direct manual package download access and clear installation procedures for all three platforms (Windows Setup EXE & Portable ZIP, Android APK, Linux `.deb`, `.AppImage`, and Portable `.tar.gz`).
- **Accessibility & Packaging:** Verified Orca / AT-SPI2 accessibility tree, 30 unique settings tabs (zero duplicates), 27 languages, and 4.6.6 `.deb`, `.AppImage`, and Portable `.tar.gz` packages.

## [4.6.5] - 2026-12-28

### Added (Linux Edition)
- Complete native Linux desktop application built with **C# .NET 10**, **GTK 4 (`GirCore.Gtk-4.0`)**, **LibVLC (`LibVLCSharp 3.9.1`)**, and **SQLite (`Microsoft.Data.Sqlite`)**.
- Full **Orca screen reader / AT-SPI2** native accessibility via GTK 4 `GtkAccessible`, `gtk_accessible_announce` (GTK 4.14+ with graceful fallback on GTK 4.6–4.12), complete keyboard-only operation, high-contrast/focus-ring CSS themes, and Orca shortcut conflict protection (`Insert`, `CapsLock`, `Alt+Super+S`).
- Complete offline **85,002-station SQLite catalog** (`Database/catalog.db.gz`, 244 countries, 3,972 cities) with zero mandatory Radio Browser API dependency, including full **Balkan / Ex-YU** support (Serbia, Croatia, Bosnia & Herzegovina, Montenegro, North Macedonia, Slovenia, cities, and diaspora).
- All **30 functional settings tabs** matching Dare World Radio Windows & Android 4.6.5 in exact order, titles, and capabilities, adapted natively for Linux (XDG directories, XDG Autostart, PipeWire/PulseAudio/ALSA sink selection, AES-256-GCM + POSIX `0600` secret storage).
- All **27 languages** (English default, Serbian Latin, Serbian Cyrillic, Arabic RTL, and 23 more).
- Dedicated **What's New** feature accessible from the Main Menu and Settings Tab 13, reading `Database/version-history.json` with Linux/Windows/Android/Shared filters.
- Independent LibVLC stream recording (MP3, AAC, OGG, WAV, FLAC, Opus, track splitting, scheduled recordings, `systemd-inhibit` sleep prevention) that never interferes with playback.
- Calibrated 4.6.5 perceptual volume curve with clip-free 70% default volume and 10-band ISO equalizer (18 presets).
- GitHub Releases updater (`daretadija-code/dare-world-radio-linux`) with strict SHA-256 verification that preserves user database, favorites, recordings, and settings.
- Separate GitHub Releases download statistics tracking for Linux (`.deb`, `.AppImage`, `.tar.gz`), Windows (`Setup EXE`, `Portable ZIP`, `Update ZIP`), and Android (`APK`).
- Automated GitHub Actions Linux CI pipeline building and verifying `.deb` (64-bit `amd64`), `.AppImage`, and Portable `.tar.gz` packages, plus live headless AT-SPI2 accessibility tree verification (`Tests/verify_atspi.py`).
