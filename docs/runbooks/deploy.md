# Runbook: Triển khai Production (Render + Neon + Cloudflare R2)

Hướng dẫn triển khai **CampusFind** trên hạ tầng sẵn có. Xem [bảng biến môi trường](../architecture/deployment.md) trước khi chuyển ứng dụng.

## Kiểm tra hạn mức trước khi triển khai

Hạn mức tham chiếu ngày 26/12/2026. Kiểm tra số đã dùng trong kỳ và phần dùng chung với ứng dụng khác. Nếu chưa kiểm soát được nguy cơ vượt hạn mức, dừng triển khai và tiếp tục thử với PostgreSQL cục bộ cùng `LocalDiskStorage`. Không nâng gói hay mua thêm dung lượng.

| Dịch vụ | Hạn mức miễn phí | Khi vượt hạn mức |
|---|---|---|
| [Render Free](https://render.com/docs/free) trên Hobby | 750 giờ chạy, [5 GB truyền ra](https://render.com/docs/outbound-bandwidth) và [500 phút build Starter](https://render.com/docs/build-pipeline) mỗi tháng cho cả workspace | Hết giờ chạy thì dịch vụ Free tạm dừng. Băng thông và phút build vượt mức có thể phát sinh phí. |
| [Neon Free](https://neon.com/docs/introduction/plans) | Mỗi dự án có 1 GB PostgreSQL, 100 CU-giờ và 5 GB truyền ra mỗi tháng. Các database dùng chung hạn mức dự án. | Hết dung lượng thì thao tác cần thêm chỗ sẽ thất bại. Hết giờ tính toán hoặc lưu lượng thì máy chủ tạm dừng. |
| [Cloudflare R2 Standard](https://developers.cloudflare.com/r2/pricing/) | Mỗi tháng có 10 GB-tháng, 1 triệu thao tác lớp A và 10 triệu thao tác lớp B. Truyền ra miễn phí. | Phần vượt mức có thể tính phí. Lớp Infrequent Access không có hạn mức miễn phí này. |

## 1. Chuẩn bị 3 Dịch vụ Free Tier

### Bước 1: Neon PostgreSQL
1. Dùng lại dự án Neon hiện có ([PostgreSQL 18](../adr/0012-postgresql-18.md)). Kiểm tra database riêng `campusfind`. Nếu chưa có, chỉ tạo trong dự án này sau khi được chủ kho duyệt. Giữ nguyên `neondb` của StudyFlow.
2. Lấy 2 chuỗi kết nối (TLS `sslmode=require`):
   - `DATABASE_URL`: chuỗi **pooled** (`-pooler`) dùng cho FastAPI runtime.
   - `DATABASE_DIRECT_URL`: chuỗi **direct** (không qua PgBouncer) dùng cho `alembic upgrade head`.
   - *(Ghi chú driver: Neon sao chép chuỗi dạng `postgresql://...`; ứng dụng và `alembic/env.py` tự động chuẩn hóa tiền tố sang `postgresql+psycopg://` cho SQLAlchemy 2.0 + `psycopg[binary]` v3, và `alembic/env.py` tự lùi về `DATABASE_URL` nếu `DATABASE_DIRECT_URL` không đặt.)*

### Bước 2: Cloudflare R2 Private Bucket (`campusfind`)
1. Dùng lại bucket `campusfind` với lớp lưu trữ Standard.
2. [Kiểm tra cả hai đường công khai](https://developers.cloudflare.com/r2/buckets/public-buckets/) trong Settings. Phải tắt `Public Development URL` (`r2.dev`) và không gắn tên miền công khai. Mã lỗi của API S3 không xác nhận được hai thiết lập này.
3. Xác minh R2 API Token hiện có mang quyền `Object Read & Write` giới hạn riêng cho bucket `campusfind`.
4. Kiểm thử kết nối: đảm bảo `PUT`, `Presigned GET` và `DELETE` trả về `200`/`204`, còn gọi thẳng URL không chữ ký trả `403`. *(Khuyến nghị xoay vòng token nếu từng dùng thử trong phiên phát triển.)*

### Bước 3: Render Web Service (Docker)
1. Dùng lại Render Web Service Free 512 MB. Khi còn chạy image StudyFlow, giữ nguyên nguồn triển khai. Chỉ chuyển nguồn sang nhánh `main` của kho CampusFind với `ci-cd/docker/Dockerfile` sau khi kiểm tra biến môi trường, xác nhận cả hai kết nối trỏ tới `campusfind` và được chủ kho duyệt. [Thay đổi nguồn trên Render sẽ kích hoạt triển khai ngay](https://render.com/changelog/change-your-services-backing-repo-or-image-in-the-render-dashboard).
2. Cấu hình **Health Check Path:** `/health` (không dùng `/health/ready` để tránh đánh thức Neon liên tục).
3. Khai báo đầy đủ biến môi trường bí mật trên Render Dashboard (không ghi vào repo):
   - `APP_ENV=demo` *(chuyển sang `production` khi vận hành chính thức)*
   - `DATABASE_URL`, `DATABASE_DIRECT_URL`
   - `JWT_SECRET_KEY` (sinh ngẫu nhiên `openssl rand -hex 32`)
   - `COOKIE_SECURE=true`
   - `ALLOWED_ORIGINS=https://<render-host>`
   - `ALLOWED_EMAIL_DOMAINS=` *(để trống ở `demo`; đặt `campus.edu.vn` nếu khóa theo tên miền trường)*
   - `STORAGE_BACKEND=r2`, `R2_ENDPOINT_URL`, `R2_BUCKET_NAME=campusfind`, `R2_REGION=auto`, `R2_ACCESS_KEY_ID`, `R2_SECRET_ACCESS_KEY`
   - `MATCH_THRESHOLD=0.55`, `MATCH_SCORER_VERSION=v1.2` cho demo sau [đối chứng CR-04](../evaluation/report-cr04.md), `MATCH_IMAGE_STRATEGY=lightweight`. Giữ nhận diện ảnh bên ngoài tắt. Khi hoàn tác dùng `v1.1` hoặc `v1.0`, khởi động lại và tính lại các tin đang mở.
   - `SEED_MODERATOR_EMAIL`, `SEED_MODERATOR_PASSWORD` *(dùng chạy seed lần đầu, fail-closed ở `production` nếu thiếu)*
   - `CRON_SECRET` *(bổ sung khi triển khai `CR-01`)*

### Bước 4: Migration Dữ liệu Danh mục & Khởi tạo Tài khoản Lần đầu
1. Khi container khởi động, `entrypoint.sh` chạy `alembic upgrade head` — tự động tạo toàn bộ 13 bảng và gieo sẵn 8 danh mục, 8 khu vực cùng đồ thị `zone_edges` qua Alembic data migration idempotent.
2. Chỉ sau khi được phép triển khai, chạy lệnh khởi tạo tài khoản Kiểm duyệt viên từ máy quản trị trỏ tới `DATABASE_DIRECT_URL`. Nếu `APP_ENV=demo`, đặt riêng `SEED_STUDENT_PASSWORD` để tạo hai tài khoản Sinh viên mẫu. Không dùng chung mật khẩu với Kiểm duyệt viên. Không đưa mật khẩu vào bản build giao diện.
   ```powershell
   python -m app.seed
   ```
   *(Khi `APP_ENV=production`, `seed.py` **chỉ** tạo/kiểm tra Moderator theo `SEED_MODERATOR_EMAIL`/`SEED_MODERATOR_PASSWORD`, tuyệt đối không tạo tài khoản sinh viên mật khẩu yếu; thiếu biến môi trường sẽ báo lỗi fail-closed.)*

## 2. Xác minh Sau Triển khai (Post-Deploy Smoke Checklist)

1. Trước khi đẩy bản mới, khởi động riêng dịch vụ `postgres` theo [hướng dẫn cục bộ](local-dev.md). Trong tệp `.env` dành cho lần thử này, đặt máy chủ của `DATABASE_URL` là `postgres` và cổng `5432` trong mạng Compose, để trống `DATABASE_DIRECT_URL`. Kiểm tra lại đích trước khi chạy vì entrypoint tự áp dụng migration. Không nạp cấu hình cloud.
   ```powershell
   docker build -f ci-cd/docker/Dockerfile -t campusfind:local .
   docker run --rm --memory=512m --network campusfind_default -p 127.0.0.1:8000:8000 --env-file .env -e APP_ENV=local -e STORAGE_BACKEND=local -e LOCAL_STORAGE_DIR=/tmp/campusfind campusfind:local
   ```
2. Kiểm tra `GET https://<render-host>/health` (`200 ok`, xác nhận `demoMode`) và `GET https://<render-host>/health/ready` (`database=ok`, `storage=r2`).
3. Mở trang web trên Mobile (`375px–390px`) và Laptop (`1280px`): xác nhận 0 lỗi Console, đăng tin `FOUND` có ảnh nhạy cảm, kiểm tra bảng tin chỉ hiển thị ảnh mờ (`blur.webp`), còn gọi endpoint `variant=orig` bằng Guest trả `401` và bằng tài khoản khác trả `403`.
4. Xác nhận gọi trực tiếp `https://<account>.r2.cloudflarestorage.com/campusfind/...` không chữ ký trả `403`.

### Kiểm tra bộ nhớ mà không nâng gói

Trong Logs của dịch vụ, lọc `worker_memory` sau khi khởi động, trong lúc thử đăng nhập và tải ảnh, rồi sau khi tải kết thúc. Chia `rss_kib` và `peak_kib` cho 1.024 để đọc MiB. Kiểm tra nhiều mẫu ổn định không quá 220 MiB và đỉnh dưới 350 MiB trên cùng tiến trình. Đỉnh tính từ lúc worker khởi động và đặt lại khi tiến trình khởi động lại. Đây là RSS của worker. Cần kiểm tra riêng giới hạn toàn container bằng Docker. Nếu không thấy mẫu, ghi chưa đo được. Không dùng dịch vụ giữ máy thức để thu số liệu.

## 3. Lịch chạy Tự động `CR-01` (GitHub Actions Daily Cron)

Lịch `.github/workflows/cr01-daily-expiry.yml` đặt lúc 02:00 giờ Việt Nam (19:00 UTC ngày trước). Tác vụ mặc định tắt. Chỉ sau khi nghiệm thu môi trường đích, cấu hình hai bí mật kho GitHub là `RENDER_BASE_URL` (gốc HTTPS của dịch vụ Render, không kèm đường dẫn) và `CRON_SECRET` (trùng cấu hình máy chủ). Đặt biến kho `CAMPUSFIND_CRON_ENABLED=true` khi muốn chạy. Đặt lại thành `false` để dừng. Không dùng thông tin cloud để thử ở local hoặc CI.

Khi đã bật, tác vụ báo lỗi nếu thiếu cấu hình, sai địa chỉ hoặc không nhận HTTP 200. Không theo chuyển hướng. Ví dụ lệnh trên máy vận hành đã cấu hình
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
