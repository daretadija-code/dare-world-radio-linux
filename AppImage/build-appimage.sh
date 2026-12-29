#!/usr/bin/env bash
set -euo pipefail

VERSION="${1:-4.6.5}"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PUBLISH_DIR="${2:-${ROOT_DIR}/Release/publish-linux-x64}"
OUT_DIR="${3:-${ROOT_DIR}/Release}"
APPDIR="${ROOT_DIR}/Release/DareWorldRadioLinux.AppDir"
APPIMAGE_FILE="${OUT_DIR}/Dare-World-Radio-Linux-${VERSION}-x86_64.AppImage"

rm -rf "${APPDIR}"
mkdir -p \
  "${APPDIR}/usr/lib/dare-world-radio-linux" \
  "${APPDIR}/usr/bin" \
  "${APPDIR}/usr/share/applications" \
  "${APPDIR}/usr/share/icons/hicolor/256x256/apps"

cp -a "${PUBLISH_DIR}/." "${APPDIR}/usr/lib/dare-world-radio-linux/"
chmod 0755 "${APPDIR}/usr/lib/dare-world-radio-linux/dare-world-radio-linux"

cp "${ROOT_DIR}/Installer/dare-world-radio-linux.desktop" "${APPDIR}/dare-world-radio-linux.desktop"
cp "${ROOT_DIR}/Installer/dare-world-radio-linux.desktop" "${APPDIR}/usr/share/applications/dare-world-radio-linux.desktop"
cp "${ROOT_DIR}/Icons/dare-world-radio-linux.png" "${APPDIR}/dare-world-radio-linux.png"
cp "${ROOT_DIR}/Icons/dare-world-radio-linux.png" "${APPDIR}/.DirIcon"
cp "${ROOT_DIR}/Icons/dare-world-radio-linux.png" "${APPDIR}/usr/share/icons/hicolor/256x256/apps/dare-world-radio-linux.png"

cat > "${APPDIR}/AppRun" << 'EOF'
#!/usr/bin/env bash
SELF="$(readlink -f "$0")"
HERE="$(dirname "$SELF")"
export APPDIR="${HERE}"
exec "${HERE}/usr/lib/dare-world-radio-linux/dare-world-radio-linux" "$@"
EOF
chmod 0755 "${APPDIR}/AppRun"

mkdir -p "${OUT_DIR}"
if command -v appimagetool >/dev/null 2>&1; then
  ARCH=x86_64 appimagetool --appimage-extract-and-run "${APPDIR}" "${APPIMAGE_FILE}"
  chmod 0755 "${APPIMAGE_FILE}"
  echo "Built AppImage: ${APPIMAGE_FILE}"
else
  echo "ERROR: appimagetool not found in PATH." >&2
  exit 1
fi
