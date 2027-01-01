# Dare World Radio Linux 4.7.1

**Release Date:** 2026-12-31  
**Platforms Synchronized:** Windows, Android & Linux (`4.7.1`)  
**License:** GNU GPL-3.0-only (`Darko Tadić — Dare Software`)

## What's Fixed
- **Favorites Next / Previous navigation (including 1 favorite, e.g. AVAZ Radio):** Unified Favorites queue tracking (`PlaybackQueueNavigator`) ensures multi-favorite lists wrap cleanly without duplicates, and when only one favorite exists, pressing **Next** or **Previous** seamlessly switches to a different station from the catalog with an Orca / AT-SPI2 announcement instead of staying stuck on the same station.
- **Automatic skipping of broken radio streams (`AutoSkipBrokenStation`):** Fully wired `AutoSkipCoordinator` into Linux playback error handling alongside improved LibVLC unexpected-stop detection, per-session drop guards, fast-fail for dead servers that never delivered audio, offline checks, loop protection (max 10 consecutive skips), and catalog fallback when all stations in the active queue fail.

## What's Improved & Added (Precise Linux Packages & Repo Alignment)
- **Debian / Ubuntu / Mint (`.deb`):** `Dare-World-Radio-Linux-4.7.1-amd64.deb` with precise `Depends`/`Recommends`/`Suggests` for Debian 12/13 & Ubuntu 22.04–26.04, `DEBIAN/md5sums`, and DEP-5 `copyright`.
- **Fedora / RHEL / openSUSE (`.rpm`):** `Dare-World-Radio-Linux-4.7.1-1.x86_64.rpm` built via `Installer/build-rpm.sh`, with native RPM detection in `UpdateService` and download statistics tracking across Windows, Android, and Linux.
- **Universal AppImage (`.AppImage`):** `Dare-World-Radio-Linux-4.7.1-x86_64.AppImage` with embedded AppStream `metainfo.xml`.
- **Portable Archive (`.tar.gz`):** `Dare-World-Radio-Linux-4.7.1-Portable-linux-x64.tar.gz` with `run-portable.sh`, `install-desktop-entry.sh`, `uninstall-desktop-entry.sh`, and `README-PORTABLE.txt`.
- **Arch Linux & Flatpak:** Added `Installer/PKGBUILD` and `Installer/org.daresoftware.DareWorldRadioLinux.yml`.
- **Three-Platform Repository Alignment:** Added `AGENTS.md`, updated `README.md`, synchronized `version.json`, `Database/version-history.json` (56 releases), and all 27 localization files identically with Windows and Android `4.7.1`.
