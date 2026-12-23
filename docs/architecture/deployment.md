# Kiến trúc Triển khai & Ngân sách Tài nguyên (Deployment Architecture)

CampusFind được thiết kế để vận hành ổn định, miễn phí 100% trên bộ hạ tầng sẵn có của nhóm: **Render Free + Neon Free + Cloudflare R2 (`campusfind`)**.

## 1. Cấu trúc Container Production (Multi-Stage Dockerfile)

1. **Stage 1 (`node:22-alpine`):** Cài dependencies và chạy `npm run build` sinh `frontend/dist/`.
2. **Stage 2 (`python:3.12-slim`):**
   - Chỉ cài gói production nhẹ (`fastapi`, `uvicorn[standard]`, `sqlalchemy`, `psycopg[binary]`, `alembic`, `pydantic`, `pydantic-settings`, `boto3`, `Pillow`, `numpy`, `imagehash`, `argon2-cffi`, `PyJWT`, `python-multipart`).
   - **Không** cài `opencv-python-headless`, `scikit-learn`, `scipy`, `torch`, `onnxruntime` trong production image.
   - Chép `backend/` và `frontend/dist/` vào image sạch, chạy bằng user không phải root (`appuser`).
   - Đặt biến môi trường kiểm soát RAM: `OPENBLAS_NUM_THREADS=1`, `OMP_NUM_THREADS=1`, `MALLOC_ARENA_MAX=2`, `PYTHONDONTWRITEBYTECODE=1`, `PYTHONUNBUFFERED=1`.

## 2. Ngân sách Bộ nhớ dưới trần 512 MB RAM (Render Free)

| Thành phần | Ước lượng RSS | Biện pháp kiểm soát |
|---|---:|---|
| Python 3.12 + FastAPI + Uvicorn (1 worker) + Pydantic v2 | ~55 MB | `--workers 1`, AnyIO threadpool giới hạn `8` luồng |
| SQLAlchemy 2.0 + `psycopg[binary]` (sync) | ~25 MB | `pool_size=5`, `max_overflow=5`, không tải lazy thừa |
| `boto3` + `botocore` | ~45 MB | Khởi tạo 1 singleton S3 client dùng chung |
| `Pillow` + `numpy` + `imagehash` | ~40 MB | `OPENBLAS_NUM_THREADS=1`, không cài OpenCV/SciPy |
| Đệm xử lý đồng thời (tối đa 2 ảnh WebP + 2 hash Argon2id) | ~80–110 MB | `Semaphore(2)` cho upload ảnh + `BoundedSemaphore(2)` cho Argon2id 19 MiB |
| **Tổng dự kiến (Ổn định / Đỉnh tải)** | **~165–190 MB / <300 MB** | **Còn >200 MB dự phòng dưới trần 512 MB** |

## 3. Khởi động, Migration & Cold-Start

- **Entrypoint script (`ci-cd/docker/entrypoint.sh`):**
  1. Thử chạy `alembic upgrade head` tối đa 3 lần (cách nhau 5 giây) để chịu được nhịp thức giấc của Neon Serverless.
  2. Chạy `exec uvicorn app.main:app --host 0.0.0.0 --port ${PORT:-8000} --workers 1 --proxy-headers --forwarded-allow-ips="*"`.
- **Health Check:**
  - Render Health Check gọi `GET /health` (trả `200 {"status": "ok"}` không chạm DB để không giữ Neon thức liên tục).
  - Kiểm tra sau deploy gọi `GET /health/ready` (chạy `SELECT 1` và kiểm tra cấu hình R2).
- **Trải nghiệm ngủ 15 phút của Render Free:** Frontend hiển thị skeleton trong 4 giây đầu; nếu vượt quá 4 giây tự động hiện banner *"Máy chủ đang khởi động lại từ chế độ chờ (khoảng 15–30 giây)..."* kèm nút thử lại.

## 4. Cấu hình Biến môi trường (Không bao giờ commit giá trị thật)

| Biến môi trường | Ví dụ / Ý nghĩa | Bắt buộc ở Prod |
|---|---|---|
| `APP_ENV` | `local` \| `demo` \| `production` | Có |
| `DATABASE_URL` | Chuỗi Neon pooled (`sslmode=require`) | Có |
| `DATABASE_DIRECT_URL` | Chuỗi Neon direct cho Alembic (tùy chọn) | Khuyến nghị |
| `JWT_SECRET_KEY` | Chuỗi ngẫu nhiên `>= 32` byte | Có |
| `COOKIE_SECURE` | `true` trên HTTPS Render, `false` khi chạy local | Có |
| `STORAGE_BACKEND` | `r2` (prod) \| `local` (dev/test) | Có |
| `R2_ENDPOINT_URL` | `https://<account_id>.r2.cloudflarestorage.com` | Khi `r2` |
| `R2_BUCKET_NAME` | `campusfind` | Khi `r2` |
| `R2_REGION` | `auto` | Khi `r2` |
| `R2_ACCESS_KEY_ID` / `R2_SECRET_ACCESS_KEY` | R2 API Token (xoay vòng định kỳ, tắt `r2.dev`) | Khi `r2` |
| `ALLOWED_EMAIL_DOMAINS` | Rỗng (mở demo) hoặc `campus.edu.vn` | Tùy chọn |
| `MATCH_THRESHOLD` | `0.55` (v1.0) | Có mặc định |
| `CRON_SECRET` | Chuỗi bí mật cho GitHub Actions cron (`CR-01`) | Từ `CR-01` |

Chi tiết từng bước cài đặt và xử lý sự cố xem tại [docs/runbooks/deploy.md](../runbooks/deploy.md).
