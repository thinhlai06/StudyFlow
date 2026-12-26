FROM node:22-alpine AS frontend
WORKDIR /build
COPY frontend/package*.json ./
RUN npm ci --no-fund --no-audit
COPY frontend/ ./
RUN npm run build

FROM python:3.12-slim
ENV OPENBLAS_NUM_THREADS=1 OMP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 \
    PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
WORKDIR /srv
COPY backend/ ./backend/
RUN pip install --no-cache-dir ./backend && pip check \
    && useradd --create-home --user-group appuser \
    && install -d -o appuser -g appuser /srv/backend/.local_storage
COPY --from=frontend /build/dist ./frontend/dist
COPY --chmod=755 ci-cd/docker/entrypoint.sh /usr/local/bin/entrypoint.sh
USER appuser
EXPOSE 8000
ENTRYPOINT ["/usr/local/bin/entrypoint.sh"]
