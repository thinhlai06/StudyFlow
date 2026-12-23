# US-01: Nền tảng Hexagonal DAG, CI, Arch Tests & Deploy Render/Neon/R2

| Mục | Giá trị |
|---|---|
| Module | `platform` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Thịnh |
| Phụ thuộc | Không (việc nền đầu tiên) |

## Bối cảnh

Nhóm cần một khung monorepo (FastAPI + React) chạy thật trên gói miễn phí Render + Neon + Cloudflare R2 (`campusfind`) ngay trong 3 ngày đầu để cả 4 thành viên nối module song song mà không vượt trần 512 MB RAM hay phá biên giới kiến trúc.

## User story

Là thành viên nhóm phát triển, tôi muốn có khung Hexagonal DAG 4 tầng, CI tự động và link triển khai HTTPS trên Render + Neon + R2 Private để kiểm thử và demo liên tục mọi tính năng trên môi trường thật.

## Tiêu chí chấp nhận (AC)

1. **Given** kho mã nguồn có `backend/` và `frontend/` **When** chạy `pytest backend/tests/architecture` **Then** kiểm thử khóa thành công 3 luật: `domain/` không import hạ tầng, giao tiếp liên module chỉ qua `ports.py`, và không vi phạm thứ tự DAG 4 tầng.
2. **Given** `platform/ports.py` định nghĩa `IClock`, `IFileStorage`, `IUnitOfWork`, `IDomainEventBus`, `IAuditLogger`, `IStorageCleanupQueue` **When** chạy local/CI với `STORAGE_BACKEND=local` **Then** toàn bộ test chạy xanh không cần khóa R2 hay Internet.
3. **Given** container xây từ multi-stage `ci-cd/docker/Dockerfile` **When** chạy `docker run --memory=512m` và gọi `GET /health` + `GET /health/ready` **Then** container khởi động thành công (chạy `alembic upgrade head` tối đa 3 lần retry), `/health` trả `200 ok` không chạm DB, `/health/ready` trả `200 {database: ok, storage: r2}`, RSS ổn định `< 220 MB`.
4. **Given** trình duyệt mở đường dẫn bất kỳ như `/reports/123` vs `/api/v1/does-not-exist` **When** gửi request tới FastAPI **Then** `/reports/123` trả `index.html` (`Cache-Control: no-cache, no-store`), còn `/api/v1/does-not-exist` trả `404 application/problem+json` (không bị SPA fallback nuốt).
5. **Given** bucket R2 `campusfind` đã tắt `r2.dev` **When** gọi trực tiếp URL object không chữ ký **Then** R2 trả `403 Forbidden`.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/health` | Kiểm tra sống (liveness, không truy vấn DB) |
| GET | `/health/ready` | Kiểm tra sẵn sàng (DB `SELECT 1` + cấu hình R2) |

## Dữ liệu & Luật áp dụng

- Tạo migration gốc gồm bảng `audit_logs` và `storage_cleanup_queue` (khớp `docs/data/data-dictionary.md`).
- Tuân thủ `R4`, `R9`, `R10` (sync SQLAlchemy, `pool_pre_ping=True`, `prepare_threshold=None`, AnyIO threadpool = `8`, `OPENBLAS_NUM_THREADS=1`).

## Giao diện

- Phục vụ bản build React `frontend/dist` từ cùng origin với `/api/v1/*`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `test_boundaries.py` (cố tình import chéo nội bộ phải fail), `test_problem_details_handler.py`, `test_local_disk_storage.py`.
- Integration test: `test_health_endpoints.py`, `test_spa_vs_api_404.py`, `test_storage_cleanup_queue.py`.
- Smoke test vận hành: `docker run --memory=512m`, kiểm tra `GET /health/ready` trên Render HTTPS.

## Ngoài phạm vi

- Không cài `opencv`, `scikit-learn`, `torch` hay `onnxruntime` vào Dockerfile production.
