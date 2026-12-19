# Dare World Radio for Linux

An accessible worldwide internet radio player for Linux desktops, designed with keyboard-first navigation and screen reader (**Orca** / **AT-SPI**) support.

> **Status:** Initial repository setup. Application development is in progress — no releases have been published yet.

## Overview

Dare World Radio brings thousands of internet radio stations from around the world into a clean, fast, and accessible listening experience. This repository hosts the Linux desktop version of the project.

### Planned Features

- Worldwide internet radio station browsing and search
- Reliable audio streaming (GStreamer / PipeWire / PulseAudio)
- Full keyboard navigation and Orca / AT-SPI screen reader accessibility
- MPRIS media controls integration
- Favorites, categories, and recently played stations

## Project Structure

```text
dare-world-radio-linux/
├── src/
│   ├── core/            # Data models, station directory, and settings
│   ├── audio/           # Audio streaming and playback backend
│   └── ui/              # Accessible desktop UI components
├── assets/              # Application icons, .desktop files, and resources
├── packaging/           # Linux packaging configs (AppImage, Flatpak, .deb, .rpm)
├── tests/               # Unit and integration tests
└── docs/                # Architecture and development documentation
```

## Related Repositories

- [Dare World Radio (Windows)](https://github.com/daretadija-code/dare-world-radio)
- [Dare World Radio for Android](https://github.com/daretadija-code/dare-world-radio-android)
- [Dare World Radio for iOS](https://github.com/daretadija-code/dare-world-radio-ios)
- [Dare World Radio for macOS](https://github.com/daretadija-code/dare-world-radio-macos)

## Ownership

Copyright © daretadija-code. All rights reserved.
