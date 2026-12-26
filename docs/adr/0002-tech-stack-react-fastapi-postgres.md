# ADR-0002: Stack React (Vite + TypeScript) + FastAPI (Sync SQLAlchemy 2.0) + PostgreSQL

- Trạng thái đã chấp nhận. [ADR-0012](0012-postgresql-18.md) thay thế phần phiên bản PostgreSQL.
- Ngày: 2026-12-23
- Người quyết định: Cả nhóm

## Bối cảnh

Đề bài gợi ý React hoặc Flutter; FastAPI; PostgreSQL hoặc Firebase; TF-IDF hoặc embeddings. Nhóm cần stack thuận tiện làm thuật toán xử lý văn bản/ảnh tiếng Việt bằng Python, hỗ trợ giao dịch ACID mạnh (`SELECT ... FOR UPDATE`, `PARTIAL UNIQUE INDEX`) và triển khai Responsive Web không phải duy trì 2 bộ build di động.

## Quyết định

Chọn **React + Vite + TypeScript** cho Frontend, **Python 3.12 + FastAPI + Sync SQLAlchemy 2.0 (`psycopg[binary]`) + Alembic** cho Backend (endpoint `def` đồng bộ kết hợp giới hạn AnyIO threadpool = `8`), và **PostgreSQL 16 (Neon Free)**.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| React + FastAPI (Sync) + PostgreSQL | Đúng stack gợi ý; Python mạnh về TF-IDF/Pillow/numpy; PostgreSQL mạnh về lọc đa điều kiện & khóa ACID; không lỗi trộn async/sync với boto3/Pillow | Cần kiểm soát RAM Python dưới 512 MB |
| Flutter + FastAPI + PostgreSQL | App mobile gốc | Nặng chi phí học, build CI và QA trên 2 nền tảng cho 4 người/21 ngày |
| React + FastAPI + Firebase | Sẵn Auth/Storage | Yếu lọc đa điều kiện, khó viết `PARTIAL UNIQUE INDEX`, khó chạy integration test offline trên CI |

## Hệ quả

- Chuẩn hóa Sync SQLAlchemy + `def` endpoints loại bỏ hoàn toàn nguy cơ block event loop của Uvicorn 1 worker khi chạy `Pillow`, `numpy`, `boto3` hay `Argon2id`.
- Mọi thành viên chạy test PostgreSQL thật trên Docker local mà không phụ thuộc dịch vụ cloud.

## Phương án dự phòng

Không cần thay đổi stack; nếu sau này cần I/O đồng thời hàng nghìn kết nối, có thể chuyển từng endpoint đọc sang async driver mà giữ nguyên tầng `domain/`.
