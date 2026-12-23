# Runbook: Triển khai Production (Render + Neon + Cloudflare R2)

Hướng dẫn từng bước triển khai **CampusFind** lên bộ hạ tầng 100% miễn phí và xử lý sự cố vận hành. Bảng biến môi trường đầy đủ đồng bộ 100% với [docs/architecture/deployment.md](../architecture/deployment.md).

## 1. Chuẩn bị 3 Dịch vụ Free Tier

### Bước 1: Neon PostgreSQL
1. Tạo database mới `campusfind` trên dự án Neon hiện có (PostgreSQL 16).
2. Lấy 2 chuỗi kết nối (TLS `sslmode=require`):
   - `DATABASE_URL`: chuỗi **pooled** (`-pooler`) dùng cho FastAPI runtime.
   - `DATABASE_DIRECT_URL`: chuỗi **direct** (không qua PgBouncer) dùng cho `alembic upgrade head`.
   - *(Ghi chú driver: Neon sao chép chuỗi dạng `postgresql://...`; ứng dụng và `alembic/env.py` tự động chuẩn hóa tiền tố sang `postgresql+psycopg://` cho SQLAlchemy 2.0 + `psycopg[binary]` v3, và `alembic/env.py` tự lùi về `DATABASE_URL` nếu `DATABASE_DIRECT_URL` không đặt.)*

### Bước 2: Cloudflare R2 Private Bucket (`campusfind`)
1. Tạo bucket tên `campusfind`.
2. **Bắt buộc tắt `Public Development URL` (`r2.dev`)** để chặn tuyệt đối mọi truy cập trực tiếp không có chữ ký (`403 Forbidden`).
3. Tạo R2 API Token quyền `Object Read & Write` giới hạn riêng cho bucket `campusfind`.
4. Kiểm thử kết nối: đảm bảo `PUT`, `Presigned GET` và `DELETE` trả về `200`/`204`, còn gọi thẳng URL không chữ ký trả `403`. *(Khuyến nghị xoay vòng token nếu từng dùng thử trong phiên phát triển.)*

### Bước 3: Render Web Service (Docker)
1. Kết nối kho GitHub vào Render Web Service (gói Free, 512 MB RAM, Docker runtime trỏ tới `ci-cd/docker/Dockerfile`).
2. Cấu hình **Health Check Path:** `/health` (không dùng `/health/ready` để tránh đánh thức Neon liên tục).
3. Khai báo đầy đủ biến môi trường bí mật trên Render Dashboard (không ghi vào repo):
   - `APP_ENV=demo` *(chuyển sang `production` khi vận hành chính thức)*
   - `DATABASE_URL`, `DATABASE_DIRECT_URL`
   - `JWT_SECRET_KEY` (sinh ngẫu nhiên `openssl rand -hex 32`)
   - `COOKIE_SECURE=true`
   - `ALLOWED_ORIGINS=https://<render-host>`
   - `ALLOWED_EMAIL_DOMAINS=` *(để trống ở `demo`; đặt `campus.edu.vn` nếu khóa theo tên miền trường)*
   - `STORAGE_BACKEND=r2`, `R2_ENDPOINT_URL`, `R2_BUCKET_NAME=campusfind`, `R2_REGION=auto`, `R2_ACCESS_KEY_ID`, `R2_SECRET_ACCESS_KEY`
   - `MATCH_THRESHOLD=0.55`, `MATCH_SCORER_VERSION=v1.0`, `MATCH_IMAGE_STRATEGY=lightweight`
   - `SEED_MODERATOR_EMAIL`, `SEED_MODERATOR_PASSWORD` *(dùng chạy seed lần đầu, fail-closed ở `production` nếu thiếu)*
   - `CRON_SECRET` *(bổ sung khi triển khai `CR-01`)*

### Bước 4: Migration Dữ liệu Danh mục & Khởi tạo Tài khoản Lần đầu
1. Khi container khởi động, `entrypoint.sh` chạy `alembic upgrade head` — tự động tạo toàn bộ 13 bảng và gieo sẵn 8 danh mục, 8 khu vực cùng đồ thị `zone_edges` qua Alembic data migration idempotent.
2. Chạy **một lần duy nhất** lệnh khởi tạo tài khoản Kiểm duyệt viên (và 2 tài khoản Sinh viên mẫu nếu `APP_ENV=demo`) từ máy quản trị trỏ tới `DATABASE_DIRECT_URL` (hoặc Render Shell):
   ```powershell
   python -m app.seed
   ```
   *(Khi `APP_ENV=production`, `seed.py` **chỉ** tạo/kiểm tra Moderator theo `SEED_MODERATOR_EMAIL`/`SEED_MODERATOR_PASSWORD`, tuyệt đối không tạo tài khoản sinh viên mật khẩu yếu; thiếu biến môi trường sẽ báo lỗi fail-closed.)*

## 2. Xác minh Sau Triển khai (Post-Deploy Smoke Checklist)

1. Kiểm thử giới hạn RAM tại local trước khi đẩy bản mới:
   ```powershell
   docker build -f ci-cd/docker/Dockerfile -t campusfind:local .
   docker run --rm --memory=512m -p 8000:8000 --env-file .env.campusfind.local campusfind:local
   ```
2. Kiểm tra `GET https://<render-host>/health` (`200 ok`, xác nhận `demoMode`) và `GET https://<render-host>/health/ready` (`database=ok`, `storage=r2`).
3. Mở trang web trên Mobile (`375px–390px`) và Laptop (`1280px`): xác nhận 0 lỗi Console, đăng tin `FOUND` có ảnh nhạy cảm, kiểm tra bảng tin chỉ hiển thị ảnh mờ (`blur.webp`), còn gọi endpoint `variant=orig` bằng Guest trả `401` và bằng tài khoản khác trả `403`.
4. Xác nhận gọi trực tiếp `https://<account>.r2.cloudflarestorage.com/campusfind/...` không chữ ký trả `403`.

## 3. Lịch chạy Tự động `CR-01` (GitHub Actions Daily Cron)

Từ phiên bản `v1.1.0` (`CR-01`), thêm 2 GitHub Repository Secrets: `RENDER_BASE_URL` và `CRON_SECRET`. Workflow `.github/workflows/cr01-daily-expiry.yml` chạy lúc `02:00 ICT` (`19:00 UTC`):
```bash
curl --fail --silent --show-error --max-time 90 --retry 2 --retry-delay 10 \
  -X POST "${RENDER_BASE_URL}/api/v1/internal/cron/expire-reports" \
  -H "X-Cron-Secret: ${CRON_SECRET}"
```

## 4. Xử lý Sự cố Thường gặp

| Triệu chứng | Nguyên nhân | Cách khắc phục |
|---|---|---|
| Trang mở lần đầu chậm 15–30s | Render Free ngủ sau 15 phút & Neon ngủ sau 5 phút | Bình thường; UI hiển thị `ColdStartBanner`. Trước khi demo giảng viên, mở trước `/health/ready` 2 phút. |
| Container restart kèm mã `137` (OOM) | Vượt trần `512 MB RAM` | Kiểm tra chắc chắn không lọt `opencv`/`scikit-learn`/`onnxruntime` vào `Dockerfile`; kiểm `OPENBLAS_NUM_THREADS=1`, `--workers 1`, `Argon2id` `19 MiB`. |
| Lỗi `ModuleNotFoundError: No module named 'psycopg2'` | Chuỗi Neon bắt đầu bằng `postgresql://` chưa đổi sang `postgresql+psycopg://` | Kiểm tra hàm chuẩn hóa URL trong `config.py` và `alembic/env.py`. |
| Lỗi `OperationalError: server closed the connection` | Kết nối cũ tới Neon đã bị đóng sau khi ngủ | Kiểm tra cấu hình `pool_pre_ping=True`, `pool_recycle=240`, `prepare_threshold=None`. |
| Ảnh trả `403` sau 5 phút mở Bàn kiểm duyệt | Presigned URL `orig.webp` hết hạn 5 phút | `BlurredPrivacyImage` tự gọi lại endpoint lấy Presigned URL mới 1 lần; bấm `Tải lại` nếu vẫn lỗi. |
| Đăng nhập xong F5 bị mất phiên trên HTTPS | Thiếu `COOKIE_SECURE=true` hoặc sai proxy header | Kiểm tra `COOKIE_SECURE=true`, `ALLOWED_ORIGINS` và cờ `--proxy-headers --forwarded-allow-ips="*"` của Uvicorn. |
