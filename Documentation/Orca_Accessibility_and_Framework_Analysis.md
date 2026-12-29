# Orca Screen Reader Accessibility & UI Toolkit Analysis (GTK 4 vs Avalonia)

## 1. Why Native GTK 4 (`GirCore.Gtk-4.0`) Was Chosen Over Avalonia UI for Linux

Before implementing the UI layer, we evaluated Linux AT-SPI2 / Orca compatibility across C# Linux UI toolkits:

1. **Avalonia UI Linux AT-SPI Status:**
   - Although Avalonia provides cross-platform `AutomationPeer` abstractions, real-world Linux AT-SPI2 integration with modern **Orca** has documented critical regressions (including null root desktop parent registration where Orca ignores focus/window events, and silent `Tab` navigation in window activation scenarios).
   - Shipping an accessibility-critical radio player for blind and low-vision Linux users on top of an unreliable AT-SPI bridge would jeopardize core usability.

2. **Native GTK 4 via GirCore (`GirCore.Gtk-4.0`) in C# .NET 10:**
   - Every control (`Gtk.ApplicationWindow`, `Gtk.PopoverMenuBar`, `Gtk.Notebook`, `Gtk.ListBox`, `Gtk.SearchEntry`, `Gtk.Button`, `Gtk.CheckButton`, `Gtk.Scale`, `Gtk.DropDown`, `Gtk.TextView`) is a genuine native GTK 4 widget backed by **GTK `GtkAccessible` (W3C ARIA)** directly over **AT-SPI2 D-Bus** — the primary reference toolkit tested by the Orca screen reader team.
   - Supports native `gtk_accessible_announce` (GTK 4.14+) dynamically loaded via `NativeLibrary` with graceful fallback on GTK 4.6–4.12 (Ubuntu 22.04 / Debian 12) plus a dedicated accessible live status bar.

## 2. Implemented Orca & Keyboard Accessibility Features

- **100% Keyboard Operation:** Every section, station action, player control, recording control, dialog, and all 30 settings tabs can be reached and operated via `Tab` / `Shift+Tab`, Arrow keys, `Enter`, `Space`, `Escape`, `Ctrl+PageUp` / `Ctrl+PageDown`, and global shortcuts.
- **Orca Shortcut Conflict Protection:** `ShortcutService.ConflictsWithOrca` explicitly guards against Orca desktop/laptop modifier keys (`Insert`, `KP_Insert`, `CapsLock`) and GNOME's Orca toggle (`Alt+Super+S`), verified by automated unit tests.
- **Dedicated Screen Reader Shortcuts:**
  - `F11`: Announces currently playing station, track title, and volume level.
  - `Shift+F11`: Announces live audio codec/bitrate/sample-rate quality and recording status.
- **High-Contrast & Enhanced Focus Ring CSS:** Settings Tab 4 provides High Contrast Mode, configurable font scaling (`10..24 px`), and `3px` high-visibility keyboard focus outlines.

## 3. Verification Status (Honest Engineering Disclosure)

- **Automated Verification Performed:**
  - Unit tests verify all 30 settings tabs' localized accessible titles across all 27 languages, zero shortcut conflicts with Orca, and high-contrast CSS rules (`Source/DareWorldRadio.Linux.Tests/DareWorldRadioLinuxTests.cs`).
  - Headless Linux CI (`Tests/verify_atspi.py` on Ubuntu 24.04 with `xvfb-run`, `dbus-run-session`, `at-spi-bus-launcher`, and `pyatspi`) launches the compiled binary and verifies live AT-SPI2 desktop registration, window frames, buttons, and named controls in the real AT-SPI2 registry.
- **What Requires Human Desktop Testing:**
  - Automated CI confirms AT-SPI2 object registration and naming on real Linux, but live speech synthesis ergonomics with a human listener running **Orca** on GNOME/MATE/XFCE should still be tested directly on a Linux desktop before declaring subjective speech-flow perfection.
