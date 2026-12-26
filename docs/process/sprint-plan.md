# Kế hoạch 3 Sprint (21 Ngày · 21 US · 68 SP)

Lộ trình phát triển **CampusFind** gồm **18 Must (61 SP) + 3 Should (7 SP) = 21 User Stories (68 SP)** sau bước chuẩn bị Sprint 0.

## 0. Tiền điều kiện Sprint 0 (`S0-01..S0-05` · 1–2 ngày · 0 SP)

Sprint 0 tách bạch rõ với `US-01` (3 SP ở Sprint 1) để tránh trùng lặp công việc, phân bổ đều 5 task theo tỷ lệ **Thịnh 40% (`2/5`), Hiếu 20% (`1/5`), Dũng 20% (`1/5`), Quang Anh 20% (`1/5`)**:

| Mã | Issue | Công việc Sprint 0 (Dọn mã cũ, Hạ tầng & Khung rỗng) | Phụ trách | Tiêu chí hoàn tất (Exit Criteria) |
|---|---|---|---|---|
| `S0-01` | `#145` | Loại bỏ toàn bộ mã nguồn dự án cũ khỏi `main` | Thịnh (`@thinhlai06`) | Không còn `.sln`, `.csproj`, `src/`, `tests/`, `design-system/` cũ trên `main` |
| `S0-02` | `#146` | Hợp nhất nhánh `docs/campusfind-foundation` vào `main` & cập nhật `README.md`, `CLAUDE.md`, hướng dẫn AI | Hiếu (`@dtc235140044`) | `main` chứa `AGENTS.md` và 88 tệp trong `docs/` (89 tệp nền), Redocly đạt và `0` emoji |
| `S0-03` | `#147` | Cập nhật `.github` templates, `CODEOWNERS`, Branch Protection & tạo 21 GitHub Issues (`US-01..US-21`) | Dũng (`@phamdungx1303-dev`) | Cấm push trực tiếp `main`, đủ 21 issue gắn Milestone/Label/Assignee |
| `S0-04` | `#148` | Cấp phát Neon PostgreSQL `campusfind`, Cloudflare R2 Private (tắt `r2.dev`), Render Free 512 MB & `.env.example` | Thịnh (`@thinhlai06`) | Biến môi trường sẵn sàng trên Render; gọi trực tiếp R2 trả `403`, không lộ secret |
| `S0-05` | `#149` | Dựng khung Monorepo rỗng `backend/` (FastAPI) + `frontend/` (React) + Docker 512 MB & CI GitHub Actions | Quang Anh (`@dangquanganh-0909`) | `pytest`, `npm lint/test/build`, `redocly lint`, `check-no-emoji` & `docker build` xanh |

*(Bắt đầu từ Sprint 1, **`US-01` (3 SP)** cài đặt mã nguồn thực tế cho `platform/ports.py`, `R2FileStorage`/`LocalDiskStorage`, migration `audit_logs` + `storage_cleanup_queue`, `/health`, `/health/ready`, SPA routing, `test_boundaries.py` và smoke test `docker run --memory=512m` trên Render.)*

## 1. Tổng quan Lộ trình 3 Sprint

| Sprint | Ngày | Mục tiêu cốt lõi | Tổng SP |
|---|---|---|---:|
| **Sprint 1** | Ngày 1–7 | Sản phẩm chạy sống trên HTTPS (Render + Neon + R2 Private): đăng ký/đăng nhập RBAC, 8 danh mục & 8 khu vực, đăng & quản lý tin `LOST`/`FOUND` với ảnh che mờ/che MSSV, tìm kiếm tiếng Việt không dấu (Guest & User), Trung tâm Thông báo In-App (`US-11` — tháo chặn `US-05` AC#6) trên giao diện Ký Gửi Khuôn Viên | 26 |
| **Sprint 2** | Ngày 8–14 | Khép kín vòng lặp thông minh & kiểm duyệt: Matching Engine v1.0, gợi ý khớp giải thích bậc 10%, nộp/bổ sung/rút Claim kín, Bàn làm việc Kiểm duyệt viên 2 cột + Lightbox + khóa ACID `ON_HOLD` + mã bàn giao 6 ký tự; đồng thời hoàn thiện tuyển chọn 24 ảnh thật & gán nhãn 36 cặp cho `US-19` | 23 |
| **Sprint 3** | Ngày 15–21 | Hoàn tất bàn giao 2 bên, thu hồi duyệt & gỡ tin, Trang cá nhân, Dashboard thống kê, chạy runner đánh giá 36 cặp (+ đối chứng ONNX), gắn tag **`v1.0.0`** chiều Ngày 18, thực thi bảo trì **`CR-01`** (`v1.1.0`) kèm 12 cặp unseen holdout & Regression Tests, diễn tập demo | 19 |
| **Tổng** | **21 ngày** | **18 Must (61 SP) + 3 Should (7 SP) = 21 US** | **68** |

## 2. Bảng Phân công & Cân tải 4 Thành viên (Tối đa 8 SP/người/Sprint · Chính xác 68.0 SP)

| Thành viên | Sprint 1 (26 SP) | Sprint 2 (23 SP) | Sprint 3 (19 SP) | Tổng SP |
|---|---|---|---|---:|
| **Thịnh (SM)** (`platform`, `auth`, `matching`, `eval`) | `US-01` (3), `US-02` (3) — **6.0 SP** | `US-09` (5), `US-10` (3) — **8.0 SP** | `US-19` runner & báo cáo (2.0/4, DRI), `US-20` ONNX (2), `US-21` CR-01 Matching v1.1 + Regression (1.5/4, DRI) — **5.5 SP** | **19.5** |
| **Hiếu (PO)** (`reports` writes, dataset 36+12, PO QA) | `US-04` (3), `US-05` (4) — **7.0 SP** | `US-19` tuyển chọn 24 ảnh thật không PII & gán nhãn 36 cặp (2.0/4) + nghiệm thu PO S1/S2 — **2.0 SP** | `US-21` CR-01 hết hạn 30 ngày, dọn R2 & 12 cặp unseen holdout (sau tag `v1.0.0`) (1.0/4) + nghiệm thu PO `v1.0.0`/`v1.1.0` — **1.0 SP** | **10.0** |
| **Quang Anh** (`claims`, `reports` catalog/detail, shell) | `US-03` (2), `US-07` (2), `US-08` (3) — **7.0 SP** | `US-12` (4), `US-14` (4) — **8.0 SP** | `US-15` (3), `US-17` (2), `US-21` CR-01 chống spam Claim `429` (1.0/4) — **6.0 SP** | **21.0** |
| **Dũng** (`moderation`, `notifications`, `reports` feed) | `US-06` (3), `US-11` (3) — **6.0 SP** | `US-13` (5) — **5.0 SP** | `US-16` (3), `US-18` (3), `US-21` CR-01 GitHub Actions cron + thông báo `REPORT_EXPIRED` + UI `429` (0.5/4) — **6.5 SP** | **17.5** |
| **Tổng cột** | **26.0 SP** | **23.0 SP** | **19.0 SP** | **68.0 SP** |

*(Ghi chú cân bằng tải: Hiếu đảm nhiệm thêm công việc PO/BA xuyên suốt 3 Sprint gồm viết kịch bản kiểm thử nghiệm thu toàn bộ 21 US, rà nguồn, giấy phép và thông tin riêng tư của 24 ảnh gốc cùng tập kiểm chứng sau phát hành, và dẫn kịch bản demo — do đó tải code được giữ gọn ở S2–S3 để không vượt 3 giờ/ngày. Mọi thành viên trong mọi Sprint đều `<= 8.0 SP`.)*

## 3. Việc Nền Phải Xong Sớm (Chống Chặn Chéo)

| Hạng mục nền | Phụ trách | Hạn xong | Mở khóa cho |
|---|---|---|---|
| `platform/ports.py` (`IClock`, `IFileStorage`, `IUnitOfWork`, `IDomainEventBus`, `IAuditLogger`, `IAuditLogReader`, `text_norm.py`) + `tests/architecture/` | Thịnh | Ngày 2 (S1) | Toàn bộ 6 module chạy TDD & arch test |
| `notifications/ports.py` (`INotificationService`, `IEmailSender`) | Dũng | Ngày 2 (S1) | `reports` (`US-05` AC#6 `LOST_HINT_FOUND`), `matching`, `claims` |
| `auth/ports.py` (`ICurrentUser`, `IUserLookup`) + `python -m app.seed` | Thịnh | Ngày 3 (S1) | `reports`, `claims`, `moderation`, `notifications` |
| `reports/ports.py` (`IImageFeaturePort`, `ITextFeaturePort`, `ICampusCatalogPort`, `IReportReadPort`, `IReportStatusPort`) + `NoOpImageFeatureAdapter` (S1) | Hiếu + Quang Anh | Ngày 4 (S1) | `matching` (`US-09`), `claims` (`US-12`), `moderation` (`US-13`) |
| `claims/ports.py` (`IClaimQueryPort`, `IClaimResolutionPort`) | Quang Anh | Ngày 8 (S2) | `moderation` (`US-13`, `US-16`) |
| 24 ảnh thật đa phông nền (đã xóa EXIF, không PII) + nháp `pairs_v1.json` & `background_corpus.json` | Hiếu (cùng cả nhóm hỗ trợ đồ vật) | Ngày 14 (cuối S2) | `US-19` chạy báo cáo ngay đầu Sprint 3 |

## 4. Mốc Kiểm soát (Milestones & Go/No-Go)

| Mốc | Thời điểm | Tiêu chí Go / No-Go |
|---|---|---|
| **M1 — Cuối Sprint 1** | Chiều Ngày 7 | Link HTTPS Render sống; `docker run --memory=512m` đạt (`RSS <= 220 MB` ổn định); đăng tin `FOUND` có ảnh nhạy cảm chỉ hiện `blur.webp`, `orig.webp` chặn `401`/`403` với Guest/User khác; tìm kiếm tiếng Việt không dấu và Trung tâm Thông báo In-App chạy đúng trên Mobile `375px–390px` & Desktop `1280px`. |
| **M2 — Cuối Sprint 2** | Chiều Ngày 14 | Luồng đầu-cuối chạy mượt trên link thật: đăng `LOST` → đăng `FOUND` → nhận thông báo khớp → gửi Claim kín → Moderator đối chiếu 2 cột + Lightbox → Duyệt (`ON_HOLD` các Claim khác, không lộ `handover_code` cho Mod) → Claimant thấy Phiếu nhận đồ + mã 6 ký tự; 24 ảnh thật & `pairs_v1.json` sẵn sàng. |
| **M3 — Feature Freeze `v1.0.0`** | **17:00 Ngày 18** | Hoàn tất **100% Must (`US-01..US-16, US-19`)** + các Should hoàn thành (`US-17, US-18, US-20`), xuất xong `docs/evaluation/report-v1.0.md` (36 cặp), CI xanh 100%, **gắn tag Git `v1.0.0`**. |
| **M4 — Hoàn tất `CR-01` (`v1.1.0`) & Demo** | Ngày 19–21 | Merge nhánh `maintenance/CR-01-...` (qua các sub-PR đã được tự rà soát), `tests/regression/` xanh 100%, đối chứng `v1.0 vs v1.1` trên 36 frozen + 12 unseen holdout pairs (tạo sau `v1.0.0`), gắn tag **`v1.1.0`**, hoàn tất Review/Retrospective & diễn tập demo. |

## 5. Ma trận Rủi ro & Biện pháp Giảm thiểu

| Rủi ro | Dấu hiệu sớm | Biện pháp phòng ngừa |
|---|---|---|
| Vượt trần 512 MB RAM trên Render | RSS container vượt ngưỡng cảnh báo **`> 300 MB`** khi test tải | Cấm `opencv`/`scikit-learn`/`torch` ở production; chạy smoke test `docker run --memory=512m` ngay Ngày 2–3 Sprint 1; dùng `Argon2id` 19 MiB & `Semaphore(2)`. |
| Xung đột migration Alembic | 2 PR mở cùng lúc gắn nhãn `migration` | Merge tuần tự từng PR `migration`, rebase & kiểm tra CI `alembic heads == 1` dưới sự điều phối của Thịnh (SM). |
| Lộ ảnh gốc `orig.webp` hoặc `handover_code` | Test phân quyền thất bại hoặc thiếu DTO tách biệt | Bắt buộc tách DTO theo vai trò (`PublicReportDetail` vs `OwnerReportDetail`, `ConfirmHandoverResponse` tối giản) và có test ACL cho mọi endpoint ảnh/Claim. |
| Chụp ảnh đánh giá 36 cặp trùng phông nền bàn | `S_image` của Hard-Negative cao bất thường (`>0.75`) | Tuân thủ quy tắc Cross-Background ở `docs/evaluation/matching-evaluation-protocol.md` và rà soát ảnh vào cuối Sprint 2. |
| Chậm tiến độ trước Feature Freeze 17:00 Ngày 18 | Check-in Tối Ngày 16 còn tồn >4 SP nhóm Must | Kích hoạt cắt giảm 3 bước nhóm Should theo đúng thứ tự ở `scrum.md`: `US-20` ONNX → biểu đồ phụ `US-18` → bộ lọc nâng cao `US-17`; giữ nguyên 100% 18 Must và `CR-01`. |
