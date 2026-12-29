#!/usr/bin/env bash
set -euo pipefail

VERSION="${1:-4.6.5}"
ARCH="amd64"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PUBLISH_DIR="${2:-${ROOT_DIR}/Release/publish-linux-x64}"
OUT_DIR="${3:-${ROOT_DIR}/Release}"
PKG_ROOT="${ROOT_DIR}/Release/deb-staging"
DEB_FILE="${OUT_DIR}/Dare-World-Radio-Linux-${VERSION}-${ARCH}.deb"

rm -rf "${PKG_ROOT}"
mkdir -p \
  "${PKG_ROOT}/DEBIAN" \
  "${PKG_ROOT}/usr/lib/dare-world-radio-linux" \
  "${PKG_ROOT}/usr/bin" \
  "${PKG_ROOT}/usr/share/applications" \
  "${PKG_ROOT}/usr/share/metainfo" \
  "${PKG_ROOT}/usr/share/icons/hicolor/256x256/apps" \
  "${PKG_ROOT}/usr/share/doc/dare-world-radio-linux"

cp -a "${PUBLISH_DIR}/." "${PKG_ROOT}/usr/lib/dare-world-radio-linux/"
chmod 0755 "${PKG_ROOT}/usr/lib/dare-world-radio-linux/dare-world-radio-linux"

cat > "${PKG_ROOT}/usr/bin/dare-world-radio-linux" << 'EOF'
#!/usr/bin/env bash
exec /usr/lib/dare-world-radio-linux/dare-world-radio-linux "$@"
EOF
chmod 0755 "${PKG_ROOT}/usr/bin/dare-world-radio-linux"

cp "${ROOT_DIR}/Installer/dare-world-radio-linux.desktop" "${PKG_ROOT}/usr/share/applications/dare-world-radio-linux.desktop"
cp "${ROOT_DIR}/Installer/org.daresoftware.DareWorldRadioLinux.metainfo.xml" "${PKG_ROOT}/usr/share/metainfo/"
cp "${ROOT_DIR}/Icons/dare-world-radio-linux.png" "${PKG_ROOT}/usr/share/icons/hicolor/256x256/apps/dare-world-radio-linux.png"
cp "${ROOT_DIR}/LICENSE" "${PKG_ROOT}/usr/share/doc/dare-world-radio-linux/LICENSE"
cp "${ROOT_DIR}/COPYRIGHT" "${PKG_ROOT}/usr/share/doc/dare-world-radio-linux/COPYRIGHT"
cp "${ROOT_DIR}/NOTICE" "${PKG_ROOT}/usr/share/doc/dare-world-radio-linux/NOTICE"

INSTALLED_SIZE=$(du -sk "${PKG_ROOT}/usr" | cut -f1)

cat > "${PKG_ROOT}/DEBIAN/control" << EOF
Package: dare-world-radio-linux
Version: ${VERSION}
Section: sound
Priority: optional
Architecture: ${ARCH}
Installed-Size: ${INSTALLED_SIZE}
Maintainer: Darko Tadic <dare.tadija@gmail.com>
Homepage: https://github.com/daretadija-code/dare-world-radio-linux
Depends: libgtk-4-1, libvlc5, vlc-plugin-base, at-spi2-core, xdg-utils, libicu74 | libicu72 | libicu70 | libicu67, libssl3 | libssl1.1
Recommends: orca, libnotify-bin, pulseaudio-utils | pipewire-pulse, vlc-plugin-access-extra
Description: Dare World Radio Linux - Accessible worldwide internet radio player
 Complete, accessible Linux internet radio player by Darko Tadic (Dare Software).
 Includes 85,002 offline radio stations (all countries, complete Balkan/Ex-YU
 and diaspora catalog), 27 languages, all 30 settings tabs, 10-band equalizer,
 independent stream recording, GitHub Releases updater, and native GTK 4
 AT-SPI2 / Orca screen reader accessibility.
EOF

cat > "${PKG_ROOT}/DEBIAN/postinst" << 'EOF'
#!/usr/bin/env bash
set -e
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q /usr/share/applications || true
fi
if command -v gtk-update-icon-cache >/dev/null 2>&1; then
  gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true
fi
EOF
chmod 0755 "${PKG_ROOT}/DEBIAN/postinst"

cat > "${PKG_ROOT}/DEBIAN/postrm" << 'EOF'
#!/usr/bin/env bash
set -e
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q /usr/share/applications || true
fi
if command -v gtk-update-icon-cache >/dev/null 2>&1; then
  gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true
fi
EOF
chmod 0755 "${PKG_ROOT}/DEBIAN/postrm"

mkdir -p "${OUT_DIR}"
dpkg-deb --build --root-owner-group "${PKG_ROOT}" "${DEB_FILE}"
echo "Built DEB package: ${DEB_FILE}"
