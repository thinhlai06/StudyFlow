#!/bin/sh
set -eu

attempt=1
until alembic -c backend/alembic.ini upgrade head; do
    if [ "$attempt" -ge 3 ]; then
        echo "Database migration failed" >&2
        exit 1
    fi
    attempt=$((attempt + 1))
    sleep 5
done

exec uvicorn app.main:app --host 0.0.0.0 --port "${PORT:-8000}" \
    --workers 1 --no-access-log --proxy-headers --forwarded-allow-ips="*"
