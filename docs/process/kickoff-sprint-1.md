# Kickoff Sprint 1 (Ngày 1 – 7): Nền tảng, Bảo mật R2 & Bảng tin Công khai

## Mục tiêu Sprint 1

Dựng khung chạy thật trên Internet (1 container Render + Neon PostgreSQL + Cloudflare R2 Private bucket `campusfind`) với kiến trúc Hexagonal DAG 4 tầng sạch, hoàn chỉnh xác thực JWT Cookie + RBAC 2 vai trò, danh mục 8 loại đồ / 8 khu vực, CRUD báo cáo `LOST`/`FOUND` có ảnh che mờ riêng tư và tìm kiếm tiếng Việt công khai trên giao diện **Ký Gửi Khuôn Viên**.

## Kế hoạch theo Ngày

| Ngày | Thịnh (SM) | Hiếu (PO) | Quang Anh | Dũng |
|---|---|---|---|---|
| **1** | Khởi tạo `platform/ports.py`, `tests/architecture/`, Docker & CI (`US-01`) | Thiết kế migration & seed 8 danh mục + 8 khu vực + `zone_edges` (`US-03`) | Dựng `frontend/` Design Tokens **Ký Gửi Khuôn Viên** & `AppShell` (`US-08`) | Chốt `notifications/ports.py` + hỗ trợ spec & test bảng tin (`US-06`) |
| **2** | Hoàn tất `R2FileStorage` + `LocalDiskStorage`, deploy thử Render + smoke `512m` (`US-01`) | Hoàn tất `US-03` & chốt `reports/ports.py` | Hoàn tất `ColdStartBanner`, `BlurredPrivacyImage`, Mobile Bottom Bar (`US-08`) | Viết TDD tìm kiếm tiếng Việt không dấu (`đ -> d`) & lọc đa tiêu chí (`US-06`) |
| **3** | Hoàn tất `US-02` (Argon2id 19 MiB, JWT Cookie, CSRF, 10s refresh grace, seed accounts) | Bắt đầu `US-04` (`LOST` CRUD + `private_proof_note`) | Bắt đầu `US-07` (Chi tiết phân tầng riêng tư + nút *"Tôi nhặt được món này"*) | Cài đặt backend `GET /api/v1/reports` + phân trang + test không lộ bí mật (`US-06`) |
| **4** | Check-in giữa Sprint; review PR `US-03`, `US-04`, `US-08` | Hoàn tất `US-04`; bắt đầu `US-05` (`FOUND` + EXIF strip + `400px r=28` blur + che MSSV) | Hoàn tất `US-08` & tiếp tục `US-07` | Kết nối frontend bảng tin & bộ lọc với `US-06` |
| **5–6** | Review bảo mật `orig.webp` ACL & R2 upload ngoài DB tx; chuẩn bị port cho Sprint 2 | Hoàn tất `US-05` (kèm `<canvas>` nén ảnh & PII regex guard) | Hoàn tất `US-07` (kiểm thử Guest/User/Owner tách biệt DTO) | Hoàn tất `US-06`, kiểm thử trình duyệt Mobile `390px` & Desktop `1280px` |
| **7** | Demo trên link HTTPS Render; chạy `512m` load test; Retrospective & hiệu chỉnh SP | Nghiệm thu 8 US Sprint 1 theo từng AC | Review chéo & dọn lỗi nhỏ | Review chéo & xác nhận 0 lỗi Console |

## Điểm kiểm tra Go / No-Go Cuối Sprint 1

- `GET /health` và `GET /health/ready` trên Render trả `200 OK` (`storage=r2`).
- Gọi trực tiếp link R2 không chữ ký trả `403`; gọi `variant=orig` bằng Guest hoặc User khác trả `403`.
- Cả 4 thành viên đều có PR được review chéo và merge xanh CI.
