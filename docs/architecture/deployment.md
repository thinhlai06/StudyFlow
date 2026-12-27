# Kiến trúc Triển khai & Ngân sách Tài nguyên (Deployment Architecture)

CampusFind dùng lại Render Free, dự án Neon Free chạy [PostgreSQL 18](../adr/0012-postgresql-18.md) và bucket riêng tư Cloudflare R2 Standard `campusfind`. Đối chiếu mức dùng của cả tài khoản trước khi triển khai theo [runbook](../runbooks/deploy.md). Render và R2 có thể tính phí khi vượt hạn mức.

## 1. Cấu trúc Container Production (Multi-Stage Dockerfile)

1. **Stage 1 (`node:22-alpine`):** Cài dependencies và chạy `npm run build` sinh `frontend/dist/`.
2. **Stage 2 (`python:3.12-slim`):**
   - Chỉ cài gói production nhẹ (`fastapi`, `uvicorn[standard]`, `sqlalchemy`, `psycopg[binary]`, `alembic`, `pydantic`, `pydantic-settings`, `boto3`, `Pillow`, `numpy`, `argon2-cffi`, `PyJWT`, `python-multipart`).
   - **Không** cài `opencv-python-headless`, `scikit-learn`, `scipy`, `torch`, `onnxruntime` trong production image.
   - Cài đặt package nội bộ `backend/` (khai báo top-level package `app` và `evaluation` trong `backend/pyproject.toml`), chép `frontend/dist/` vào image sạch, chạy bằng user không phải root (`appuser`).
   - Đặt biến môi trường kiểm soát RAM: `OPENBLAS_NUM_THREADS=1`, `OMP_NUM_THREADS=1`, `MALLOC_ARENA_MAX=2`, `PYTHONDONTWRITEBYTECODE=1`, `PYTHONUNBUFFERED=1`.

## 2. Ngân sách Bộ nhớ dưới trần 512 MB RAM (Render Free)

| Thành phần | Ước lượng RSS | Biện pháp kiểm soát |
|---|---:|---|
| Python 3.12 + FastAPI + Uvicorn (1 worker) + Pydantic v2 | ~55 MB | `--workers 1`, AnyIO threadpool giới hạn `8` luồng |
| SQLAlchemy 2.0 + `psycopg[binary]` (sync) | ~25 MB | `pool_size=5`, `max_overflow=5`, không tải lazy thừa |
| `boto3` + `botocore` | ~45 MB | Khởi tạo 1 singleton S3 client dùng chung |
| `Pillow` + `numpy` | ~40 MB | `OPENBLAS_NUM_THREADS=1`, không cài OpenCV/SciPy |
| Đệm xử lý đồng thời (tối đa 2 ảnh WebP + 2 hash Argon2id) | ~80–110 MB | `Semaphore(2)` cho upload ảnh + `BoundedSemaphore(2)` cho Argon2id 19 MiB |
| **Tổng dự kiến (Nền / DoD ổn định / Đỉnh tải)** | **~170–190 MB / `<= 220 MB` / `< 350 MB`** | **Cảnh báo sớm ở `> 300 MB`, còn `> 160 MB` dự phòng dưới trần `512 MB`** |

### Đo bộ nhớ của worker Linux (US-01 AC3)

Ở chế độ demo và production, mỗi tiến trình lấy mẫu khi nhận `GET /health` tối đa một lần mỗi 60 giây. `backend/app/modules/platform/infrastructure/memory.py` đọc riêng `VmRSS` và `VmHWM` của `/proc/self/status`. Ghi hai số theo KiB vào nhật ký Uvicorn, cảnh báo khi RSS vượt 307.200 KiB hoặc lần đầu thấy đỉnh vượt mốc đó. Không ghi nội dung tệp, biến môi trường hoặc thông tin yêu cầu. Nếu không đọc được số đo, bỏ qua mẫu. Không đổi HTTP, DB hay nhịp thăm dò.

## 3. Khởi động, Migration, Seed & Cold-Start

- **Entrypoint script (`ci-cd/docker/entrypoint.sh`):**
  1. Thử chạy `alembic upgrade head` tối đa 3 lần (cách nhau 5 giây) để chịu được nhịp thức giấc của Neon Serverless. `alembic/env.py` ưu tiên `DATABASE_DIRECT_URL` (lùi về `DATABASE_URL` khi local/CI) và tự chuẩn hóa tiền tố `postgresql://` → `postgresql+psycopg://`.
  2. Migration dữ liệu idempotent tự động gieo sẵn 8 `item_categories`, 8 `campus_zones` và `zone_edges`. Tài khoản khởi tạo (`MODERATOR` + demo users ở `local`/`demo`) được tạo qua lệnh riêng `python -m app.seed` (fail-closed ở `production` nếu thiếu `SEED_MODERATOR_*`).
  3. Chạy `exec uvicorn app.main:app --host 0.0.0.0 --port ${PORT:-8000} --workers 1 --no-access-log --proxy-headers --forwarded-allow-ips="*"`. Tắt nhật ký truy cập để tránh lưu các đường dẫn ảnh đã ký.
- **Health Check:**
  - Render Health Check gọi `GET /health` (trả `200 {"status": "ok", "demoMode": <bool>}` không chạm DB để không giữ Neon thức liên tục, đồng thời cho phép SPA đọc cờ `demoMode` runtime).
  - Kiểm tra sau deploy gọi `GET /health/ready` (chạy `SELECT 1` và kiểm tra cấu hình R2).
- **Cơ chế lưu ảnh cục bộ (`STORAGE_BACKEND=local`):** Ghi file vào `LOCAL_STORAGE_DIR` (`backend/.local_storage`, gitignored) và đăng ký route nội bộ chỉ-khi-local `GET /api/v1/local-storage/{signed_token}` xác thực chữ ký HMAC-SHA256, thời hạn `exp` và phát đúng header `Cache-Control`. Tuyệt đối không đăng ký route này khi `STORAGE_BACKEND=r2`.
- **Trải nghiệm ngủ 15 phút của Render Free:** Frontend hiển thị skeleton trong 4 giây đầu; nếu vượt quá 4 giây tự động hiện banner *"Máy chủ đang khởi động lại từ chế độ chờ (khoảng 15–30 giây)..."* kèm nút thử lại.

## 4. Bảng Biến môi trường Chuẩn (Đồng nhất với `docs/runbooks/deploy.md`)

| Biến môi trường | Ví dụ / Ý nghĩa | Bắt buộc ở Prod |
|---|---|---|
| `APP_ENV` | `local` \| `demo` \| `production` | Có |
| `DATABASE_URL` | Chuỗi Neon pooled (`sslmode=require`; tự chuẩn hóa sang `postgresql+psycopg://`) | Có |
| `DATABASE_DIRECT_URL` | Chuỗi Neon direct cho Alembic (lùi về `DATABASE_URL` nếu không đặt) | Khuyến nghị |
| `JWT_SECRET_KEY` | Chuỗi ngẫu nhiên `>= 32` byte | Có |
| `COOKIE_SECURE` | `true` trên HTTPS Render, `false` khi chạy local | Có |
| `ALLOWED_ORIGINS` | `https://<render-host>` (local: `http://localhost:5173,http://localhost:8000`) | Có |
| `ALLOWED_EMAIL_DOMAINS` | Rỗng (mở demo) hoặc `campus.edu.vn` | Tùy chọn |
| `STORAGE_BACKEND` | `r2` (prod) \| `local` (dev/test) | Có |
| `LOCAL_STORAGE_DIR` | `backend/.local_storage` | Khi `local` |
| `R2_ENDPOINT_URL` | `https://<account_id>.r2.cloudflarestorage.com` | Khi `r2` |
| `R2_BUCKET_NAME` | `campusfind` | Khi `r2` |
| `R2_REGION` | `auto` | Khi `r2` |
| `R2_ACCESS_KEY_ID` / `R2_SECRET_ACCESS_KEY` | R2 API Token (xoay vòng định kỳ, tắt `r2.dev`) | Khi `r2` |
| `MATCH_THRESHOLD` | `0.55` cho cả hai bộ chấm, cố định trong miền nghiệp vụ | Không đọc từ môi trường |
| `MATCH_SCORER_VERSION` | `v1.0`, `v1.1` hoặc [`v1.2`](../specs/CR-04-matching.md), đọc khi khởi động tiến trình | Mặc định `v1.0` |
| `MATCH_IMAGE_STRATEGY` | `lightweight` (prod) \| `onnx` (local/CI đối chứng `US-20`) | Có mặc định |
| `SEED_MODERATOR_EMAIL` / `SEED_MODERATOR_PASSWORD` | Tài khoản Kiểm duyệt viên khởi tạo qua `python -m app.seed` (fail-closed ở `production`) | Khi chạy seed |
| `CRON_SECRET` | Chuỗi bí mật cho GitHub Actions cron (`CR-01`, fail-closed `503` nếu thiếu) | Từ `CR-01` |

Lịch GitHub Actions chỉ chạy khi biến kho `CAMPUSFIND_CRON_ENABLED` bằng `true`. Dùng [quy trình vận hành](../runbooks/deploy.md) sau khi nghiệm thu môi trường đích.

Chi tiết từng bước cài đặt và xử lý sự cố xem tại [docs/runbooks/deploy.md](../runbooks/deploy.md).
