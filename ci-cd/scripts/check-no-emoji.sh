#!/usr/bin/env bash
# Kiem tra khong co emoji trong ma nguon va tai lieu giao dien.
# Cach dung: ci-cd/scripts/check-no-emoji.sh [thu_muc ...]   (mac dinh: frontend/src backend/app docs)
# Thoat 0 neu sach, 1 neu thay emoji. Ky tu nhu "->" (U+2192) KHONG bi coi la emoji.
set -euo pipefail

export LC_ALL=C.UTF-8
cd "$(dirname "$0")/../.."

if [ "$#" -gt 0 ]; then
  dirs=("$@")
else
  dirs=(frontend/src backend/app docs)
fi

# Emoji: bieu tuong U+1F000-1FBFF, Misc Symbols + Dingbats U+2600-27BF, ngoi sao/mui ten emoji,
# bo chon bieu tuong U+FE0F va ky tu noi ZWJ U+200D.
pattern='[\x{1F000}-\x{1FBFF}\x{2600}-\x{27BF}\x{2B50}\x{2B06}\x{FE0F}\x{200D}]'

found=0
for dir in "${dirs[@]}"; do
  if [ ! -d "$dir" ]; then
    echo "Bo qua (khong ton tai): $dir"
    found=1
    continue
  fi
  if grep -rnIP "$pattern" "$dir" \
      --exclude-dir=__pycache__ --exclude-dir=node_modules --exclude-dir=.venv; then
    found=1
  elif [ "$?" -ne 1 ]; then
    exit 2
  fi
done

if [ "$found" -ne 0 ]; then
  echo
  echo "LOI: tim thay emoji o tren. Hay dung Lucide (xem docs/ux/icon-guidelines.md)." >&2
  exit 1
fi

echo "OK: khong co emoji trong: ${dirs[*]}"
