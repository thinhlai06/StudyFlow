# Kickoff Sprint 1 (Ngày 1 – 7 · 9 US · 26 SP): Nền tảng, Bảo mật R2, Bảng tin & Thông báo

## Mục tiêu Sprint 1

Dựng khung chạy thật trên Internet (1 container Render + Neon PostgreSQL + Cloudflare R2 Private bucket `campusfind`) với kiến trúc Hexagonal DAG 4 tầng sạch, hoàn chỉnh xác thực JWT Cookie + RBAC 2 vai trò, danh mục 8 loại đồ / 8 khu vực, CRUD báo cáo `LOST`/`FOUND` có ảnh che mờ riêng tư, tìm kiếm tiếng Việt công khai và Trung tâm Thông báo In-App (`US-11`, mở khóa trực tiếp `US-05` AC#6) trên giao diện **Ký Gửi Khuôn Viên**.

## Phân công Sprint 1 (Tổng 26 SP · Mọi thành viên `<= 7 SP`)

- **Thịnh (6 SP):** `US-01` (3), `US-02` (3)
- **Hiếu (7 SP):** `US-04` (3), `US-05` (4)
- **Quang Anh (7 SP):** `US-03` (2), `US-07` (2), `US-08` (3)
- **Dũng (6 SP):** `US-06` (3), `US-11` (3)

## Kế hoạch theo Ngày

| Ngày | Thịnh (SM · 6 SP) | Hiếu (PO · 7 SP) | Quang Anh (7 SP) | Dũng (6 SP) |
|---|---|---|---|---|
| **1** | Dựng `platform/ports.py` (kèm `text_norm.py`, `IAuditLogReader`), `tests/architecture/`, Docker & CI (`US-01`) | Chốt hợp đồng `reports/ports.py` + `NoOpImageFeatureAdapter` (cho cột vector nullable ở S1) | Migration data seed 8 danh mục + 8 khu vực + `zone_edges` & API catalog (`US-03`) | Chốt `notifications/ports.py` (`INotificationService`, `IEmailSender`) & migration bảng `notifications` (`US-11`) |
| **2** | Hoàn tất `R2FileStorage` + `LocalDiskStorage` (HMAC local endpoint), deploy Render + smoke `docker run --memory=512m` (`US-01`) | Viết TDD & cài đặt backend `US-04` (`LOST` CRUD, `private_proof_note`, self-close/resolve) | Hoàn tất `US-03`; dựng Design Tokens **Ký Gửi Khuôn Viên** & `AppShell` (`US-08`) | Cài đặt backend `US-11` (API danh sách, đánh dấu đọc, `read-all`, `LogEmailSender`) + test ACL `403`/`404` |
| **3** | Hoàn tất `US-02` (Argon2id 19 MiB, JWT Cookie `Secure`, CSRF, 10s refresh grace, `python -m app.seed`); tái kiểm `512m` | Hoàn tất `US-04` (backend + form `LOST`); bắt đầu `US-05` (`FOUND` + EXIF strip + `400px r=28` blur) | Hoàn tất `ColdStartBanner`, `BlurredPrivacyImage`, Mobile Bottom Bar (`US-08`) | Hoàn tất UI Chuông Thông báo `NotificationPopover` (`US-11`); viết TDD `search_text_ascii` (`đ -> d`) & `pg_trgm` (`US-06`) |
| **4** | Check-in giữa Sprint; review PR `US-03`, `US-04`, `US-08`, `US-11` | Tiếp tục `US-05` (upload R2 ngoài DB tx, `masked_identifier` regex guard, nối `INotificationService` cho `hintLostReportId`) | Hoàn tất `US-08`; bắt đầu `US-07` (Chi tiết phân tầng riêng tư `PublicReportDetail` vs `OwnerReportDetail` + nút *"Tôi nhặt được món này"*) | Cài đặt backend `GET /api/v1/reports` (lọc đa tiêu chí, `matchSnippet`, phân trang, test không lộ bí mật — `US-06`) |
| **5–6** | Review bảo mật `orig.webp` ACL, `POST/DELETE images`, R2 cleanup queue; chuẩn bị khung `matching` cho Sprint 2 | Hoàn tất `US-05` (kèm `<canvas>` nén `<= 1280px` & PII guard) | Hoàn tất `US-07` (kiểm thử Guest/User/Owner tách biệt DTO) | Kết nối frontend bảng tin & bộ lọc với `US-06`, kiểm thử Mobile `375px–390px` & Desktop `1280px` |
| **7** | Demo trên link HTTPS Render; kiểm tra `RSS <= 220 MB`; Sprint Review & Retrospective | Nghiệm thu 9 US Sprint 1 theo từng AC | Tự rà soát & dọn lỗi nhỏ | Tự rà soát & xác nhận 0 lỗi Console |

## Điểm kiểm tra Go / No-Go Cuối Sprint 1

- `GET /health` (có `demoMode`) và `GET /health/ready` trên Render trả `200 OK` (`storage=r2`).
- Gọi trực tiếp link R2 không chữ ký trả `403`; gọi `variant=orig` trên `FOUND` đang che mờ bằng Guest trả `401`, User khác trả `403`.
- Tạo `FOUND` kèm `hintLostReportId` sinh thông báo In-App `LOST_HINT_FOUND` thật trên Chuông thông báo.
- Mọi PR đều có bằng chứng tự rà soát và chỉ hợp nhất sau khi CI đạt trên đúng SHA.
