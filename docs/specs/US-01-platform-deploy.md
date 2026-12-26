# US-01: Nền tảng Hexagonal DAG, CI, Arch Tests & Deploy Render/Neon/R2

| Mục | Giá trị |
|---|---|
| Module | `platform` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Thịnh |
| Phụ thuộc | Tiền điều kiện Sprint 0 (`S0-01..S0-05` / `#145..#149`) |

## Phạm vi nghiệm thu

- #152 triển khai trên máy phát triển và CI với PostgreSQL 18, gồm kiểm tra không đăng ký đường dẫn kho cục bộ khi chọn R2. Các US sau được dùng nền tảng này khi PR đã hợp nhất.
- #148 tiếp tục theo dõi nghiệm thu HTTPS trên Render, Neon, phân quyền R2 và phản hồi 403 thực tế của AC5. Chưa chuyển dịch vụ, chạy migration trên Neon hay kiểm thử bằng tài khoản thật.

## Bối cảnh

Nhóm cần một khung monorepo (`backend/` + `frontend/`) chạy thật trên gói miễn phí Render + Neon + Cloudflare R2 (`campusfind`) ngay trong 2–3 ngày đầu để cả 4 thành viên nối module song song mà không vượt trần 512 MB RAM hay phá biên giới kiến trúc.

## User story

Là thành viên nhóm phát triển, tôi muốn có khung Hexagonal DAG 4 tầng, CI tự động và link triển khai HTTPS trên Render + Neon + R2 Private để kiểm thử và demo liên tục mọi tính năng trên môi trường thật.

## Tiêu chí chấp nhận (AC)

1. **Given** kho mã nguồn có `backend/` (khai báo top-level package `app` và `evaluation` trong `backend/pyproject.toml`) và `frontend/` **When** chạy `pytest backend/tests/architecture` **Then** kiểm thử khóa thành công 3 luật: `domain/` không import hạ tầng, giao tiếp liên module chỉ qua `ports.py` (hàm thuần của `platform` cũng được xuất qua `ports.py`), và tuân thủ DAG 4 tầng (`notifications -> auth.ports` là cạnh cùng tầng duy nhất được phép; `matching` được phép đọc `auth.ports`).
2. **Given** `platform/ports.py` định nghĩa `IClock`, `IFileStorage`, `IUnitOfWork`, `IDomainEventBus`, `IAuditLogger`, `IAuditLogReader`, `IStorageCleanupQueue` cùng `platform/domain/text_norm.py` (`đ -> d` + NFD) **When** chạy local/CI với `STORAGE_BACKEND=local` (`LOCAL_STORAGE_DIR`) **Then** `LocalDiskStorage.presign_get(...)` trả URL ký HMAC-SHA256 phục vụ qua route nội bộ chỉ-khi-local `GET /api/v1/local-storage/{signed_token}` (kiểm hạn `exp` và phát đúng `Cache-Control`), và toàn bộ test chạy xanh không cần khóa R2 hay Internet.
3. **Given** container xây từ multi-stage `ci-cd/docker/Dockerfile` **When** chạy `docker run --memory=512m` và gọi `GET /health` + `GET /health/ready` **Then** entrypoint chạy `alembic upgrade head` (tối đa 3 lần retry, tự chuẩn hóa `postgresql://` → `postgresql+psycopg://`, ưu tiên `DATABASE_DIRECT_URL or DATABASE_URL`), `/health` trả `200 {"status": "ok", "demoMode": <bool>}` không chạm DB, `/health/ready` trả `200 {"status": "ok", "demoMode": <bool>, "database": "ok", "storage": "r2"|"local"}` (hoặc `503 ProblemDetails` khi DB/Storage lỗi), và RSS ổn định `<= 220 MB` (đỉnh `< 350 MB`).
4. **Given** trình duyệt mở đường dẫn `/reports/123` vs `/api/v1/does-not-exist` hay `/api/unknown` **When** gửi request tới FastAPI **Then** `/reports/123` trả `index.html` (`Cache-Control: no-cache, no-store`), còn mọi đường dẫn `/api/{path:path}` không khớp route đều trả `404 application/problem+json` (không bị SPA fallback nuốt).
5. **Given** *(Smoke test triển khai thực trên Render + Cloudflare R2)* bucket R2 `campusfind` đã tắt `r2.dev` **When** gọi trực tiếp URL object không chữ ký **Then** R2 trả `403 Forbidden`, và route `/api/v1/local-storage/*` không được đăng ký khi `STORAGE_BACKEND=r2` (`404`).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/health` | Kiểm tra sống (liveness, trả `status` & `demoMode`, không truy vấn DB) |
| GET | `/health/ready` | Kiểm tra sẵn sàng (DB `SELECT 1` + cấu hình R2/Local; `503` khi lỗi) |
| GET | `/api/v1/local-storage/{signed_token}` | Chỉ ở local/CI, trả WebP, 403 khi chữ ký sai hoặc hết hạn, 404 khi ảnh không tồn tại. |

## Dữ liệu & Luật áp dụng

- Migration `0001_platform.py` tạo cột UUID, thêm khóa ngoại trong migration tạo bảng đích theo từ điển dữ liệu. Chỉ cho ghi nối tiếp nhật ký.
- `platform/infrastructure/database.py` cung cấp giao dịch, nhật ký và hàng đợi. `storage.py` cung cấp kho cục bộ và R2. `platform/presentation/http.py` xử lý lỗi và ảnh. Dùng khóa HMAC ngẫu nhiên riêng cho tiến trình cục bộ, URL tương đối cùng origin hết hiệu lực khi khởi động lại. Không ghi access log chứa URL ảnh.
- Liveness hoạt động độc lập. Readiness yêu cầu truy vấn thành công và ghi được tệp tạm trong thư mục local hoặc đủ cấu hình R2 hợp lệ. Không gọi R2 thật khi thăm dò. Không dùng kho đĩa ở production.

- Tạo migration gốc bật `CREATE EXTENSION IF NOT EXISTS pg_trgm;`, tạo bảng `audit_logs` (kèm `report_id`, `CHECK` trên `action`/`entity_type`/`actor_role`) và `storage_cleanup_queue` (khớp `docs/data/data-dictionary.md`).
- Tuân thủ `R4`, `R9`, `R10` (sync SQLAlchemy, `pool_pre_ping=True`, `prepare_threshold=None`, AnyIO threadpool = `8`, `OPENBLAS_NUM_THREADS=1`).

## Giao diện

- Phục vụ bản build React `frontend/dist` từ cùng origin với `/api/v1/*`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `test_boundaries.py` (cố tình import chéo nội bộ phải fail), `test_text_norm.py` (`đ/Đ -> d`), `test_problem_details_handler.py`, `test_local_disk_storage.py` (ký HMAC, hết hạn `exp`, header `Cache-Control`).
- Integration test: `test_health_endpoints.py` (`200` + `503`), `test_spa_vs_api_404.py`, `test_storage_cleanup_queue.py`, `test_audit_log_reader.py`.
- Smoke test vận hành (ngoài pytest local): `docker run --memory=512m`, kiểm tra `GET /health/ready` trên Render HTTPS và xác nhận R2 trực tiếp trả `403`.

## Ngoài phạm vi

- Không cài `opencv`, `scikit-learn`, `torch` hay `onnxruntime` vào Dockerfile production.
