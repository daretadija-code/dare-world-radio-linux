#!/usr/bin/env bash
set -euo pipefail

VERSION="${1:-4.6.5}"
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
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
touch "${STAGE_DIR}/portable.flag"
chmod 0755 "${STAGE_DIR}/dare-world-radio-linux"

cat > "${STAGE_DIR}/run-portable.sh" << 'EOF'
#!/usr/bin/env bash
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec "${HERE}/dare-world-radio-linux" "$@"
EOF
chmod 0755 "${STAGE_DIR}/run-portable.sh"

mkdir -p "${OUT_DIR}"
tar -czf "${TAR_FILE}" -C "${ROOT_DIR}/Release" "$(basename "${STAGE_DIR}")"
echo "Built Portable archive: ${TAR_FILE}"
