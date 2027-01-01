#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DEFAULT_VERSION="$(python3 -c "import json; print(json.load(open('${ROOT_DIR}/version.json'))['version'])" 2>/dev/null || echo '4.7.1')"
VERSION="${1:-${DEFAULT_VERSION}}"
PUBLISH_DIR="${2:-${ROOT_DIR}/Release/publish-linux-x64}"
OUT_DIR="${3:-${ROOT_DIR}/Release}"
STAGE_DIR="${ROOT_DIR}/Release/Dare-World-Radio-Linux-${VERSION}-Portable-linux-x64"
TAR_FILE="${OUT_DIR}/Dare-World-Radio-Linux-${VERSION}-Portable-linux-x64.tar.gz"

rm -rf "${STAGE_DIR}"
mkdir -p "${STAGE_DIR}"
cp -a "${PUBLISH_DIR}/." "${STAGE_DIR}/"
cp "${ROOT_DIR}/LICENSE" "${STAGE_DIR}/LICENSE"
cp "${ROOT_DIR}/COPYRIGHT" "${STAGE_DIR}/COPYRIGHT"
cp "${ROOT_DIR}/NOTICE" "${STAGE_DIR}/NOTICE"
cp "${ROOT_DIR}/Icons/dare-world-radio-linux.png" "${STAGE_DIR}/dare-world-radio-linux.png"
touch "${STAGE_DIR}/portable.flag"
chmod 0755 "${STAGE_DIR}/dare-world-radio-linux"

cat > "${STAGE_DIR}/run-portable.sh" << 'EOF'
#!/usr/bin/env bash
set -e
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec "${HERE}/dare-world-radio-linux" "$@"
EOF
chmod 0755 "${STAGE_DIR}/run-portable.sh"

cat > "${STAGE_DIR}/install-desktop-entry.sh" << 'EOF'
#!/usr/bin/env bash
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_DIR="${HOME}/.local/share/applications"
ICON_DIR="${HOME}/.local/share/icons/hicolor/256x256/apps"
mkdir -p "${APP_DIR}" "${ICON_DIR}"
cp "${HERE}/dare-world-radio-linux.png" "${ICON_DIR}/dare-world-radio-linux.png"
cat > "${APP_DIR}/dare-world-radio-linux-portable.desktop" << DESKTOP
[Desktop Entry]
Type=Application
Version=1.0
Name=Dare World Radio Linux (Portable)
GenericName=Internet Radio Player
Comment=Accessible worldwide internet radio player for Linux (Portable)
Exec="${HERE}/run-portable.sh" %u
Icon=dare-world-radio-linux
Terminal=false
Categories=AudioVideo;Audio;Player;Network;
StartupNotify=true
StartupWMClass=org.daresoftware.DareWorldRadioLinux
DESKTOP
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q "${APP_DIR}" || true
fi
echo "Installed user desktop entry: ${APP_DIR}/dare-world-radio-linux-portable.desktop"
EOF
chmod 0755 "${STAGE_DIR}/install-desktop-entry.sh"

cat > "${STAGE_DIR}/uninstall-desktop-entry.sh" << 'EOF'
#!/usr/bin/env bash
set -euo pipefail
rm -f "${HOME}/.local/share/applications/dare-world-radio-linux-portable.desktop"
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q "${HOME}/.local/share/applications" || true
fi
echo "Removed user desktop entry."
EOF
chmod 0755 "${STAGE_DIR}/uninstall-desktop-entry.sh"

cat > "${STAGE_DIR}/README-PORTABLE.txt" << EOF
Dare World Radio Linux ${VERSION} (Portable x86_64)
Author: Darko Tadic (Dare Software)
License: GNU GPL-3.0-only
Repository: https://github.com/daretadija-code/dare-world-radio-linux

Quick Start:
  ./run-portable.sh

Optional Application Menu Shortcut (user-only, no root required):
  ./install-desktop-entry.sh

Runtime Dependencies:
  GTK 4 (libgtk-4-1 / gtk4), LibVLC (libvlc5 / vlc-libs), AT-SPI2 (at-spi2-core).
  Recommended: Orca screen reader, PipeWire / PulseAudio.

Portable Mode:
  Because 'portable.flag' is present in this directory, all settings, favorites,
  history, logs, and recordings are stored inside the local Data/ subfolder.
EOF

mkdir -p "${OUT_DIR}"
tar -czf "${TAR_FILE}" -C "${ROOT_DIR}/Release" "$(basename "${STAGE_DIR}")"
echo "Built Portable archive: ${TAR_FILE}"
