# ADR-0003: Triển khai 1 Container Render Free + Neon PostgreSQL

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Thịnh, Hiếu

## Bối cảnh

Nhóm đã thiết lập sẵn tài khoản Render Free và Neon Free từ dự án trước. Ứng dụng sử dụng cookie `HttpOnly`, `SameSite=Lax` để lưu phiên JWT; nếu tách Frontend và Backend sang hai tên miền khác nhau sẽ phát sinh cấu hình CORS, `SameSite=None` và lỗi bị chặn cookie bên thứ ba trên Safari/iOS.

## Quyết định

Đóng gói cả bản build `frontend/dist` và Backend FastAPI vào **1 Docker container duy nhất** triển khai trên Render Free (`512 MB RAM`, 1 worker). FastAPI phục vụ `/api/v1/*`, chặn `/api/*` không tồn tại bằng `404 ProblemDetails`, phục vụ `/assets` cache `immutable` 1 năm và SPA fallback `index.html` với `no-cache, no-store`. Cơ sở dữ liệu dùng **Neon Serverless PostgreSQL** với `pool_pre_ping=True`, `pool_recycle=240`, `prepare_threshold=None`.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| 1 Container Render (FastAPI + React build) + Neon | Cùng origin nên `HttpOnly SameSite=Lax` chạy hoàn hảo; 1 chỗ deploy; 0 CORS phức tạp | Render Free ngủ sau 15 phút (cold-start ~15–30s) |
| Tách Cloudflare Pages + Render API | Tận dụng CDN cho tệp tĩnh | Dính cross-domain cookie/CSRF, cấu hình phức tạp hơn cho 21 ngày |

## Hệ quả

- Giao diện phải có banner Cold-Start lịch sự sau 4 giây chờ phản hồi đầu tiên.
- Entrypoint chạy `alembic upgrade head` với 3 lần retry (mỗi lần 5 giây) để chờ Neon thức, vì Render Free không hỗ trợ Pre-Deploy Command.
- `/health` không truy vấn DB để không làm Neon mất chế độ nghỉ; `/health/ready` kiểm DB + R2 khi kiểm thử sau deploy.

## Phương án dự phòng

Image Docker tuân chuẩn OCI có thể chuyển sang Koyeb, Fly.io hoặc Railway chỉ bằng cách thay biến môi trường mà không sửa mã nguồn.
