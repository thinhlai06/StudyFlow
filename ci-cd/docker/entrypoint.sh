#!/bin/sh
set -eu

# The initial scaffold has no revisions and needs no database to serve /health.
if [ ! -d backend/alembic/versions ]; then
    echo "Missing Alembic versions directory" >&2
    exit 1
fi
for revision in backend/alembic/versions/*.py; do
    [ -f "$revision" ] || break
    retries=0
    until alembic -c backend/alembic.ini upgrade head; do
        if [ "$retries" -ge 3 ]; then
            echo "Database migration failed" >&2
            exit 1
        fi
        retries=$((retries + 1))
        sleep 5
    done
    break
done

exec uvicorn app.main:app --host 0.0.0.0 --port "${PORT:-8000}" \
    --workers 1 --proxy-headers --forwarded-allow-ips="*"
