#!/usr/bin/env bash
# Smoke test sau deploy (US-03 AC 6) va cho phien ban moi (P1).
# Cach dung:
#   BASE_URL=http://127.0.0.1:5080 bash ci-cd/scripts/smoke-test.sh
#   BASE_URL=https://... EXPECTED_VERSION=<sha> WAIT_SECONDS=600 bash ci-cd/scripts/smoke-test.sh
set -euo pipefail

if [ -z "${BASE_URL:-}" ]; then
  echo "LOI: Thieu bien moi truong BASE_URL (vi du: BASE_URL=http://127.0.0.1:5080)." >&2
  exit 1
fi

BASE_URL="${BASE_URL%/}"
EXPECTED_VERSION="${EXPECTED_VERSION:-}"
WAIT_SECONDS="${WAIT_SECONDS:-600}"

if ! [[ "$WAIT_SECONDS" =~ ^[0-9]+$ ]] || [ "$WAIT_SECONDS" -le 0 ]; then
  echo "LOI: WAIT_SECONDS phai la so nguyen duong, hien tai: $WAIT_SECONDS" >&2
  exit 1
fi

tmp_dir="$(mktemp -d)"
cleanup() {
  rm -rf "$tmp_dir"
}
trap cleanup EXIT

headers_file="$tmp_dir/headers.txt"
body_file="$tmp_dir/body.txt"
curl_cfg="$tmp_dir/curl.cfg"

extract_version_header() {
  tr -d '\r' < "$headers_file" \
    | awk '{ low = tolower($0); if (low ~ /^x-studyflow-version:/) { sub(/^[^:]+:[ \t]*/, ""); val = $0 } } END { print val }'
}

# Buoc 1/4: Cho /health tra 200 (va khop X-StudyFlow-Version neu co EXPECTED_VERSION).
start_ts="$(date +%s)"
deadline=$((start_ts + WAIT_SECONDS))
sleep_sec=2
last_status="000"
last_version=""

echo "Kiem tra /health tai ${BASE_URL} (cho toi da ${WAIT_SECONDS}s)..."
while true; do
  : > "$headers_file"
  : > "$body_file"
  last_status="$(curl -sS --max-time 15 -D "$headers_file" -o "$body_file" -w "%{http_code}" "${BASE_URL}/health" || true)"
  if [ -z "$last_status" ]; then
    last_status="000"
  fi
  last_version="$(extract_version_header || true)"

  if [ "$last_status" = "200" ]; then
    if [ -z "$EXPECTED_VERSION" ] || [ "$last_version" = "$EXPECTED_VERSION" ]; then
      if [ -n "$EXPECTED_VERSION" ]; then
        echo "OK [Buoc 1/4]: GET /health -> 200, X-StudyFlow-Version khop (${last_version})."
      else
        echo "OK [Buoc 1/4]: GET /health -> 200 (X-StudyFlow-Version=${last_version:-<khong co>})."
      fi
      break
    fi
    echo "  /health -> 200 nhung X-StudyFlow-Version='${last_version}' != '${EXPECTED_VERSION}', tiep tuc cho..."
  else
    echo "  /health -> HTTP ${last_status}, tiep tuc cho..."
  fi

  now_ts="$(date +%s)"
  if [ "$now_ts" -ge "$deadline" ]; then
    if [ "$last_status" != "200" ]; then
      echo "LOI [Buoc 1/4]: GET /health khong dat 200 trong ${WAIT_SECONDS}s (trang thai cuoi: HTTP ${last_status})." >&2
    else
      echo "LOI [Buoc 1/4]: Header X-StudyFlow-Version khong khop trong ${WAIT_SECONDS}s (nhan '${last_version}', ky vong '${EXPECTED_VERSION}')." >&2
    fi
    exit 1
  fi

  remaining=$((deadline - now_ts))
  wait_now="$sleep_sec"
  if [ "$wait_now" -gt "$remaining" ]; then
    wait_now="$remaining"
  fi
  sleep "$wait_now"

  if [ "$sleep_sec" -lt 15 ]; then
    sleep_sec=$((sleep_sec * 2))
    if [ "$sleep_sec" -gt 15 ]; then
      sleep_sec=15
    fi
  fi
done

# Buoc 2/4: GET / tra 200 va Set-Cookie studyflow_owner du co HttpOnly, Secure, SameSite=Lax.
: > "$headers_file"
: > "$body_file"
home_status="$(curl -sS --max-time 30 -D "$headers_file" -o "$body_file" -w "%{http_code}" "${BASE_URL}/" || true)"
if [ -z "$home_status" ]; then
  home_status="000"
fi
if [ "$home_status" != "200" ]; then
  echo "LOI [Buoc 2/4]: GET / tra ve HTTP ${home_status} (ky vong 200)." >&2
  exit 1
fi

set_cookie_line="$(tr -d '\r' < "$headers_file" \
  | awk '{ low = tolower($0); if (low ~ /^set-cookie:[ \t]*studyflow_owner=/) { sub(/^[^:]+:[ \t]*/, ""); print; exit } }')"

if [ -z "$set_cookie_line" ]; then
  echo "LOI [Buoc 2/4]: GET / khong tra ve Set-Cookie cho studyflow_owner." >&2
  exit 1
fi

cookie_prefix="studyflow_owner="
cookie_pair="${set_cookie_line%%;*}"
if [[ "$cookie_pair" != "${cookie_prefix}"* ]] || [ "${#cookie_pair}" -le "${#cookie_prefix}" ]; then
  echo "LOI [Buoc 2/4]: Gia tri Set-Cookie studyflow_owner khong hop le." >&2
  exit 1
fi

attrs_lower="$(printf '%s' "$set_cookie_line" | tr '[:upper:]' '[:lower:]')"
missing_flags=()
if ! printf '%s' "$attrs_lower" | grep -Eq '(^|;[[:space:]]*)httponly([[:space:]]*;|$)'; then
  missing_flags+=("HttpOnly")
fi
if ! printf '%s' "$attrs_lower" | grep -Eq '(^|;[[:space:]]*)secure([[:space:]]*;|$)'; then
  missing_flags+=("Secure")
fi
if ! printf '%s' "$attrs_lower" | grep -Eq '(^|;[[:space:]]*)samesite=lax([[:space:]]*;|$)'; then
  missing_flags+=("SameSite=Lax")
fi

if [ "${#missing_flags[@]}" -gt 0 ]; then
  echo "LOI [Buoc 2/4]: Cookie studyflow_owner thieu co bat buoc: ${missing_flags[*]}." >&2
  exit 1
fi
echo "OK [Buoc 2/4]: GET / -> 200, Set-Cookie studyflow_owner co HttpOnly, Secure, SameSite=Lax."

# Buoc 3/4: GET /api/settings kem cookie tra 200.
# Ghi cookie qua file cau hinh curl de khong lo trong danh sach tham so tien trinh.
umask 077
printf 'header = "Cookie: %s"\n' "$cookie_pair" > "$curl_cfg"
settings_auth_status="$(curl -sS --max-time 30 -K "$curl_cfg" -o /dev/null -w "%{http_code}" "${BASE_URL}/api/settings" || true)"
if [ -z "$settings_auth_status" ]; then
  settings_auth_status="000"
fi
if [ "$settings_auth_status" != "200" ]; then
  echo "LOI [Buoc 3/4]: GET /api/settings kem cookie tra ve HTTP ${settings_auth_status} (ky vong 200)." >&2
  exit 1
fi
echo "OK [Buoc 3/4]: GET /api/settings kem cookie -> 200."

# Buoc 4/4: GET /api/settings khong cookie tra 401.
settings_unauth_status="$(curl -sS --max-time 30 -o /dev/null -w "%{http_code}" "${BASE_URL}/api/settings" || true)"
if [ -z "$settings_unauth_status" ]; then
  settings_unauth_status="000"
fi
if [ "$settings_unauth_status" != "401" ]; then
  echo "LOI [Buoc 4/4]: GET /api/settings khong cookie tra ve HTTP ${settings_unauth_status} (ky vong 401)." >&2
  exit 1
fi
echo "OK [Buoc 4/4]: GET /api/settings khong cookie -> 401."

echo "SMOKE TEST DAT: Tat ca 4 buoc deu xanh."
