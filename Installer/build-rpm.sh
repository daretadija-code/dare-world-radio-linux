#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DEFAULT_VERSION="$(python3 -c "import json; print(json.load(open('${ROOT_DIR}/version.json'))['version'])" 2>/dev/null || echo '4.7.1')"
VERSION="${1:-${DEFAULT_VERSION}}"
RELEASE_NUM="1"
ARCH="x86_64"
PUBLISH_DIR_INPUT="${2:-${ROOT_DIR}/Release/publish-linux-x64}"
OUT_DIR_INPUT="${3:-${ROOT_DIR}/Release}"
PUBLISH_DIR="$(cd "${PUBLISH_DIR_INPUT}" && pwd)"
mkdir -p "${OUT_DIR_INPUT}"
OUT_DIR="$(cd "${OUT_DIR_INPUT}" && pwd)"
RPM_TOP="${ROOT_DIR}/Release/rpmbuild"
RPM_OUT="${OUT_DIR}/Dare-World-Radio-Linux-${VERSION}-${RELEASE_NUM}.${ARCH}.rpm"

if ! command -v rpmbuild >/dev/null 2>&1; then
  echo "ERROR: rpmbuild not found in PATH. Install 'rpm' package (Debian/Ubuntu: sudo apt install rpm; Fedora: sudo dnf install rpm-build)." >&2
  exit 1
fi

rm -rf "${RPM_TOP}"
mkdir -p "${RPM_TOP}"/{BUILD,BUILDROOT,RPMS,SOURCES,SPECS,SRPMS}

SPEC_FILE="${RPM_TOP}/SPECS/dare-world-radio-linux.spec"
cat > "${SPEC_FILE}" << EOF
%global debug_package %{nil}
%global __strip /bin/true
%global __os_install_post %{nil}
AutoReqProv: no

Name:           dare-world-radio-linux
Version:        ${VERSION}
Release:        ${RELEASE_NUM}
Summary:        Accessible worldwide internet radio player for Linux (85,002 offline stations, GTK 4 / Orca)
License:        GPL-3.0-only
URL:            https://github.com/daretadija-code/dare-world-radio-linux
ExclusiveArch:  x86_64

Requires:       gtk4
Requires:       at-spi2-core
Requires:       xdg-utils
Recommends:     vlc-libs
Recommends:     orca
Recommends:     libnotify

%description
Dare World Radio Linux is a complete, accessible worldwide internet radio player
by Darko Tadic (Dare Software). Includes 85,002 offline radio stations (complete
Balkan/Ex-YU and diaspora catalog), 27 languages, all 30 settings tabs, 10-band
equalizer, independent stream recording, unified favorites navigation, reliable
broken-stream auto-skip, GitHub Releases updater, and native GTK 4 AT-SPI2 / Orca
screen reader accessibility.

%install
mkdir -p %{buildroot}/usr/lib/dare-world-radio-linux
mkdir -p %{buildroot}/usr/bin
mkdir -p %{buildroot}/usr/share/applications
mkdir -p %{buildroot}/usr/share/metainfo
mkdir -p %{buildroot}/usr/share/icons/hicolor/256x256/apps
mkdir -p %{buildroot}/usr/share/doc/dare-world-radio-linux

cp -a "${PUBLISH_DIR}/." %{buildroot}/usr/lib/dare-world-radio-linux/
chmod 0755 %{buildroot}/usr/lib/dare-world-radio-linux/dare-world-radio-linux

cat > %{buildroot}/usr/bin/dare-world-radio-linux << 'WRAPPER'
#!/usr/bin/env bash
set -e
exec /usr/lib/dare-world-radio-linux/dare-world-radio-linux "\$@"
WRAPPER
chmod 0755 %{buildroot}/usr/bin/dare-world-radio-linux

cp "${ROOT_DIR}/Installer/dare-world-radio-linux.desktop" %{buildroot}/usr/share/applications/dare-world-radio-linux.desktop
cp "${ROOT_DIR}/Installer/org.daresoftware.DareWorldRadioLinux.metainfo.xml" %{buildroot}/usr/share/metainfo/
cp "${ROOT_DIR}/Icons/dare-world-radio-linux.png" %{buildroot}/usr/share/icons/hicolor/256x256/apps/dare-world-radio-linux.png
cp "${ROOT_DIR}/LICENSE" %{buildroot}/usr/share/doc/dare-world-radio-linux/LICENSE
cp "${ROOT_DIR}/COPYRIGHT" %{buildroot}/usr/share/doc/dare-world-radio-linux/COPYRIGHT
cp "${ROOT_DIR}/NOTICE" %{buildroot}/usr/share/doc/dare-world-radio-linux/NOTICE

%post
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q /usr/share/applications || true
fi
if command -v gtk-update-icon-cache >/dev/null 2>&1; then
  gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true
fi

%postun
if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q /usr/share/applications || true
fi
if command -v gtk-update-icon-cache >/dev/null 2>&1; then
  gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true
fi

%files
/usr/bin/dare-world-radio-linux
/usr/lib/dare-world-radio-linux
/usr/share/applications/dare-world-radio-linux.desktop
/usr/share/metainfo/org.daresoftware.DareWorldRadioLinux.metainfo.xml
/usr/share/icons/hicolor/256x256/apps/dare-world-radio-linux.png
/usr/share/doc/dare-world-radio-linux
EOF

rpmbuild --define "_topdir ${RPM_TOP}" --target "${ARCH}" -bb "${SPEC_FILE}"

BUILT_RPM="$(find "${RPM_TOP}/RPMS" -name '*.rpm' -type f | head -n 1)"
if [[ -z "${BUILT_RPM}" ]]; then
  echo "ERROR: rpmbuild finished without producing an RPM file." >&2
  exit 1
fi

mkdir -p "${OUT_DIR}"
cp "${BUILT_RPM}" "${RPM_OUT}"
echo "Built RPM package: ${RPM_OUT}"
