# Kế hoạch 3 Sprint (21 Ngày · 21 US · 68 SP)

Lộ trình phát triển **CampusFind** sau Sprint 0 (thiết lập khung monorepo FastAPI + React, Docker, CI, kiến trúc DAG 4 tầng và cấu hình Render + Neon + Cloudflare R2 `campusfind`).

## 1. Tổng quan Lộ trình

| Sprint | Ngày | Mục tiêu cốt lõi | Tổng SP |
|---|---|---|---:|
| **Sprint 1** | Ngày 1–7 | Sản phẩm chạy sống trên HTTPS (Render + Neon + R2 Private): đăng ký/đăng nhập RBAC, 8 danh mục & 8 khu vực, đăng & quản lý tin `LOST`/`FOUND` với ảnh che mờ/che MSSV, tìm kiếm tiếng Việt không dấu (Guest & User) trên giao diện Ký Gửi Khuôn Viên | 23 |
| **Sprint 2** | Ngày 8–14 | Khép kín vòng lặp thông minh & kiểm duyệt: Matching Engine v1.0, gợi ý khớp giải thích bậc 10%, thông báo In-App, nộp/bổ sung/rút Claim kín, Bàn làm việc Kiểm duyệt viên 2 cột + Lightbox + khóa ACID `ON_HOLD` + mã bàn giao 6 ký tự | 24 |
| **Sprint 3** | Ngày 15–21 | Hoàn tất bàn giao 2 bên, thu hồi duyệt & gỡ tin, Dashboard thống kê, đánh giá 36 cặp ảnh thật (+ đối chứng ONNX), gắn tag **`v1.0.0`**, thực thi bảo trì **`CR-01`** (`v1.1.0`) kèm Regression Tests & diễn tập demo | 21 |

## 2. Bảng Phân công & Cân tải 4 Thành viên (Tối đa 8 SP/người/Sprint)

| Thành viên | Sprint 1 (23 SP) | Sprint 2 (24 SP) | Sprint 3 (21 SP) | Tổng |
|---|---|---|---|---:|
| **Thịnh (SM)** (`platform`, `auth`, `matching`, `eval`) | `US-01` (3), `US-02` (3) — **6 SP** | `US-09` (5), `US-10` (3) — **8 SP** | `US-19` runner/báo cáo (2/4), `US-20` ONNX (2), `US-21` CR-01 Matching v1.1 + Regression (1.5/4) — **5.5 SP** | **19.5** |
| **Hiếu (PO)** (`reports`, ảnh đánh giá) | `US-03` (2), `US-04` (3), `US-05` (4) — **9 SP** *(hoặc chuyển `US-06` cho Hiếu đầu S2; xem ghi chú dưới)* | `US-06` tìm kiếm nâng cao / hỗ trợ `reports` integration + bắt đầu chụp 24 ảnh thật không PII cho `US-19` — **5 SP** | `US-19` bộ ảnh & gán nhãn 36+12 cặp (2/4), `US-21` CR-01 hết hạn 30 ngày & dọn R2 (1.5/4) — **3.5 SP** | **17.5** |
| **Quang Anh** (`claims`, frontend shell) | `US-06` frontend tìm kiếm/lọc (3), `US-07` chi tiết riêng tư (2), `US-08` khung UX Ký Gửi Khuôn Viên (3) — **8 SP** | `US-12` nộp/bổ sung/rút Claim (4), `US-14` khóa ACID, `ON_HOLD` & mã 6 ký tự (4) — **8 SP** | `US-15` xác nhận bàn giao 2 bên (3), `US-17` theo dõi cá nhân (2), `US-21` CR-01 chống spam `429` (1/4) — **6 SP** | **22.0** |
| **Dũng** (`moderation`, `notifications`) | Hỗ trợ kiểm thử tích hợp & hoàn thiện UI `US-06`/`US-08` + chuẩn bị khung `notifications` (`ports.py`) | `US-11` Thông báo In-App (3), `US-13` Bàn làm việc Moderator 2 cột + Lightbox + Audit Log (5) — **8 SP** | `US-16` Revoke & Gỡ tin vi phạm (3), `US-18` Dashboard Moderator (3) — **6 SP** | **14.0+** |

*(Lưu ý phân bổ thực tế Sprint 1: Hiếu làm `US-03` (2) + `US-04` (3) + `US-05` (4) = 9 SP nặng về backend upload R2 nên Dũng phối hợp trực tiếp với Hiếu nhận trọn phần backend `US-06` (3 SP — tìm kiếm tiếng Việt không dấu & lọc phân trang) trong khi Quang Anh tập trung `US-07` (2) + `US-08` (3) = 5 SP. Khi đó tải Sprint 1 cân đều: Thịnh 6 SP, Hiếu 7–9 SP, Dũng 3–5 SP + chốt sớm `notifications/ports.py`, Quang Anh 5–6 SP!)*

## 3. Việc Nền Phải Xong Sớm (Chống Chặn Chéo)

| Hạng mục nền | Phụ trách | Hạn xong | Mở khóa cho |
|---|---|---|---|
| `platform/ports.py` (`IClock`, `IFileStorage`, `IUnitOfWork`, `IDomainEventBus`, `IAuditLogger`) + `tests/architecture/` | Thịnh | Ngày 2 (S1) | Toàn bộ 6 module chạy TDD & arch test |
| `auth/ports.py` (`ICurrentUser`, `IUserLookup`) + seed Moderator/Student | Thịnh | Ngày 3 (S1) | `reports`, `claims`, `moderation`, `notifications` |
| `reports/ports.py` (`IImageFeaturePort`, `ICampusCatalogPort`, `IReportReadPort`, `IReportStatusPort`) | Hiếu | Ngày 4 (S1) | `matching` (`US-09`), `claims` (`US-12`), `moderation` (`US-13`) |
| `notifications/ports.py` (`INotificationService`, `IEmailSender`) | Dũng | Ngày 5 (S1) | `reports` (`hint_lost`), `matching` (`US-09`), `claims` (`US-14`) |
| `claims/ports.py` (`IClaimQueryPort`, `IClaimResolutionPort`) | Quang Anh | Ngày 9 (S2) | `moderation` (`US-13`, `US-16`) |
| 24 ảnh thật đa phông nền (đã xóa EXIF, không PII) cho tập 36 cặp | Hiếu + cả nhóm | Ngày 14 (cuối S2) | `US-19` chạy báo cáo ngay đầu Sprint 3 |

## 4. Mốc Kiểm soát (Milestones & Go/No-Go)

| Mốc | Thời điểm | Tiêu chí Go / No-Go |
|---|---|---|
| **M1 — Cuối Sprint 1** | Chiều Ngày 7 | Link HTTPS Render sống; `docker run --memory=512m` đạt; đăng tin `FOUND` có ảnh nhạy cảm chỉ hiện `blur.webp`, `orig.webp` chặn `403` với Guest/User khác; tìm kiếm tiếng Việt không dấu chạy đúng trên Mobile `390px` & Desktop `1280px`. |
| **M2 — Cuối Sprint 2** | Chiều Ngày 14 | Luồng đầu-cuối chạy mượt trên link thật: đăng `LOST` → đăng `FOUND` → nhận thông báo khớp → gửi Claim kín → Moderator đối chiếu 2 cột + Lightbox → Duyệt (`ON_HOLD` các Claim khác, không lộ `handover_code` cho Mod) → Claimant thấy Phiếu nhận đồ + mã 6 ký tự. |
| **M3 — Feature Freeze `v1.0.0`** | Chiều Ngày 18 | Hoàn tất `US-15..US-20`, chạy xong báo cáo đánh giá 36 cặp (Precision/Recall/F1/Recall@5/MRR), toàn bộ CI xanh và **gắn tag Git `v1.0.0`**. |
| **M4 — Hoàn tất `CR-01` (`v1.1.0`) & Demo** | Ngày 19–21 | Merge PR `maintenance/CR-01-...` sau review chéo, bộ `tests/regression/` xanh 100%, báo cáo đối chứng `v1.0 vs v1.1` trên 36 frozen + 12 unseen pairs, gắn tag **`v1.1.0`**, hoàn thiện tài liệu & diễn tập demo. |

## 5. Ma trận Rủi ro & Biện pháp Giảm thiểu

| Rủi ro | Dấu hiệu sớm | Biện pháp phòng ngừa |
|---|---|---|
| Vượt trần 512 MB RAM trên Render | RSS container vượt `320 MB` khi test tải | Cấm `opencv`/`scikit-learn`/`torch` ở production; test `docker run --memory=512m` ngay Ngày 3 Sprint 1; dùng `Argon2id` 19 MiB & `Semaphore(2)`. |
| Xung đột migration Alembic | 2 PR mở cùng lúc gắn nhãn `migration` | Merge tuần tự từng PR `migration` dưới sự điều phối của Thịnh (SM). |
| Lộ ảnh gốc `orig.webp` hoặc `handover_code` | Test phân quyền thất bại hoặc thiếu DTO tách biệt | Bắt buộc tách Pydantic DTO theo vai trò và có test ACL cho mọi endpoint ảnh/Claim. |
| Chụp ảnh đánh giá 36 cặp trùng phông nền bàn | `S_image` của Hard-Negative cao bất thường (`>0.75`) | Tuân thủ quy tắc Cross-Background ở `docs/evaluation/matching-evaluation-protocol.md` và rà soát ảnh vào cuối Sprint 2. |
| Chậm tiến độ trước Feature Freeze Ngày 18 | Sprint 2 còn tồn >4 SP chưa merge | Cắt theo thứ tự ở `scrum.md` (`US-20` ONNX → biểu đồ phụ `US-18`), giữ nguyên 100% nhóm Must và `CR-01`. |
