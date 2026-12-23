# 04. Backlog User Stories & Ánh xạ SRS (IEEE 830)

Tài liệu này gom toàn bộ **21 User Stories (18 Must = 61 SP, 3 Should = 7 SP — tổng 68 SP)** của CampusFind chia theo 6 Epic, đồng thời cung cấp **Ma trận Truy vết Yêu cầu (RTM — Requirements Traceability Matrix)** ánh xạ chuẩn IEEE 830 từ Yêu cầu Chức năng (`FR-01..FR-18`) đến User Story, Quy tắc nghiệp vụ (`R1–R12`), Endpoint OpenAPI 3.1 và Bộ kiểm thử bắt buộc.

## 1. Tổng hợp theo Epic

| Epic | Tên Epic | Số US | Tổng SP | Module liên quan |
|---|---|---:|---:|---|
| E1 | Nền tảng, Xác thực & Giao diện Ký Gửi Khuôn Viên | 3 | 9 | `platform`, `auth`, `frontend` |
| E2 | Quản lý Báo cáo Lost/Found, Ảnh riêng tư & Tìm kiếm | 5 | 14 | `reports`, `platform` |
| E3 | Xếp hạng Gợi ý khớp đa tín hiệu & Đánh giá 36+12 cặp | 4 | 14 | `matching`, `evaluation` |
| E4 | Thông báo In-App, Xác minh Quyền sở hữu (Claim) & Theo dõi Cá nhân | 5 | 16 | `notifications`, `claims` |
| E5 | Bàn làm việc Kiểm duyệt viên, Nhật ký & Thống kê | 3 | 11 | `moderation`, `platform` |
| E6 | Bảo trì phần mềm (`CR-01`) & Kiểm thử Hồi quy | 1 | 4 | `reports`, `claims`, `matching`, `notifications`, `evaluation` |
| **Tổng** | **6 Epic** | **21** | **68** | **6 module + `platform` + `evaluation`** |

## 2. Danh sách 21 User Stories (Sprint 1: 26 SP · Sprint 2: 23 SP · Sprint 3: 19 SP)

| ID | Epic | Tên User Story | Ưu tiên | SP | Sprint | Phụ trách (DRI) | Spec |
|---|---|---|---|---:|---|---|---|
| US-01 | E1 | Nền tảng Hexagonal DAG, CI, Arch Tests & Deploy Render/Neon/R2 | Must | 3 | Sprint 1 | Thịnh | [spec](../specs/US-01-platform-deploy.md) |
| US-02 | E1 | Đăng ký, Đăng nhập JWT Cookie `HttpOnly` & Phân quyền RBAC | Must | 3 | Sprint 1 | Thịnh | [spec](../specs/US-02-auth-rbac.md) |
| US-03 | E2 | Danh mục 8 loại đồ & Đồ thị khoảng cách 8 khu vực khuôn viên | Must | 2 | Sprint 1 | Quang Anh | [spec](../specs/US-03-campus-catalog.md) |
| US-04 | E2 | Đăng, sửa và đóng/hoàn tất tin báo mất (`LOST`) kèm ghi chú chứng minh riêng | Must | 3 | Sprint 1 | Hiếu | [spec](../specs/US-04-lost-reports.md) |
| US-05 | E2 | Đăng và quản lý tin nhặt được (`FOUND`) với ảnh che mờ R2 & bảo vệ PII | Must | 4 | Sprint 1 | Hiếu | [spec](../specs/US-05-found-reports-privacy.md) |
| US-06 | E2 | Xem, tìm kiếm tiếng Việt không dấu và lọc bảng tin công khai (Guest & User) | Must | 3 | Sprint 1 | Dũng | [spec](../specs/US-06-public-feed-search.md) |
| US-07 | E2 | Xem chi tiết báo cáo phân tầng riêng tư & nút *"Tôi nhặt được món này"* | Must | 2 | Sprint 1 | Quang Anh | [spec](../specs/US-07-report-detail-privacy.md) |
| US-08 | E1 | Khung giao diện Responsive Ký Gửi Khuôn Viên & Trạng thái Cold-Start | Must | 3 | Sprint 1 | Quang Anh | [spec](../specs/US-08-responsive-shell-ux.md) |
| US-11 | E4 | Trung tâm Thông báo In-App (khớp mới, trạng thái Claim) & cổng `IEmailSender` | Must | 3 | Sprint 1 | Dũng | [spec](../specs/US-11-inapp-notifications.md) |
| US-09 | E3 | Trích xuất đặc trưng ảnh (Center-HSV, HOG-lite, pHash) & Matching Engine v1.0 | Must | 5 | Sprint 2 | Thịnh | [spec](../specs/US-09-matching-engine-v1.md) |
| US-10 | E3 | Hiển thị gợi ý khớp giải thích theo bậc 10% & gửi xác minh nhanh | Must | 3 | Sprint 2 | Thịnh | [spec](../specs/US-10-explainable-matches-ui.md) |
| US-12 | E4 | Gửi, bổ sung và rút Yêu cầu nhận đồ (Claim) kèm bằng chứng riêng tư | Must | 4 | Sprint 2 | Quang Anh | [spec](../specs/US-12-private-claim-submission.md) |
| US-13 | E5 | Bàn làm việc Kiểm duyệt viên 2 cột, Lightbox so sánh & Nhật ký kiểm toán | Must | 5 | Sprint 2 | Dũng | [spec](../specs/US-13-moderator-workbench.md) |
| US-14 | E4 | Phê duyệt Claim với khóa ACID, trạng thái `ON_HOLD` & Mã bàn giao 6 ký tự | Must | 4 | Sprint 2 | Quang Anh | [spec](../specs/US-14-claim-approval-handover-code.md) |
| US-15 | E4 | Xác nhận bàn giao 2 bên (`handover_code`) & tự động đóng tin `LOST` liên kết | Must | 3 | Sprint 3 | Quang Anh | [spec](../specs/US-15-handover-confirmation.md) |
| US-16 | E5 | Kiểm duyệt viên thu hồi duyệt (`Revoke`) khôi phục `ON_HOLD` & gỡ tin vi phạm | Must | 3 | Sprint 3 | Dũng | [spec](../specs/US-16-revoke-and-remove.md) |
| US-17 | E4 | Trang cá nhân theo dõi báo cáo, yêu cầu nhận đồ & phiếu bàn giao | Should | 2 | Sprint 3 | Quang Anh | [spec](../specs/US-17-personal-tracking.md) |
| US-18 | E5 | Dashboard thống kê tỷ lệ trao trả & hàng đợi quá hạn cho Kiểm duyệt viên | Should | 3 | Sprint 3 | Dũng | [spec](../specs/US-18-moderator-dashboard.md) |
| US-19 | E3 | Bộ dữ liệu 36 cặp ảnh thật & Báo cáo đánh giá Precision/Recall/F1 | Must | 4 | Sprint 2–3 | Thịnh (DRI 2 SP S3) + Hiếu (2 SP S2) | [spec](../specs/US-19-matching-evaluation-36-pairs.md) |
| US-20 | E3 | Chiến lược ảnh ONNX MobileNetV3 tùy chọn (so sánh A/B local/CI) | Should | 2 | Sprint 3 | Thịnh | [spec](../specs/US-20-optional-onnx-strategy.md) |
| US-21 | E6 | Bảo trì `CR-01`: Hết hạn 30 ngày, Anti-Spam Claim `429`, Matching v1.1 & Regression | Must | 4 | Sprint 3 | Thịnh (DRI 1.5) + Hiếu (1.0) + Quang Anh (1.0) + Dũng (0.5) | [spec](../specs/US-21-maintenance-cr01.md) |

## 3. Ma trận Truy vết Yêu cầu SRS (RTM — IEEE 830)

| Mã SRS | Yêu cầu chức năng (SRS CampusFind) | User Stories | Quy tắc | Endpoint chính (OpenAPI 3.1) | Kiểm thử xác minh |
|---|---|---|---|---|---|
| FR-01 | Khung nền tảng Hexagonal DAG, kiểm tra sức khỏe container, lưu trữ R2/Local & Audit/Cleanup | US-01 | R4, R9, R10 | `GET /health`, `GET /health/ready` | `tests/architecture/test_boundaries.py`, smoke `docker run --memory=512m` |
| FR-02 | Đăng ký, đăng nhập phiên cookie xoay vòng & phân quyền Sinh viên / Kiểm duyệt viên | US-02 | R1, R12 | `POST /api/v1/auth/register`, `/login`, `/refresh`, `/logout`, `GET /api/v1/auth/me` | Unit Argon2id/JWT + Integration RBAC, CSRF, 10s refresh grace |
| FR-03 | Quản lý danh mục 8 loại đồ và 8 khu vực khuôn viên kèm đồ thị khoảng cách | US-03 | R4, R8 | `GET /api/v1/catalog/categories`, `GET /api/v1/catalog/zones` | Unit `LocationGraph` + Integration seed catalog migration |
| FR-04 | Tạo, sửa, quản lý ảnh và đóng/hoàn tất báo cáo Mất (`LOST`) & Nhặt (`FOUND`) | US-04, US-05 | R2, R4, R7, R9 | `POST /api/v1/reports`, `PATCH /api/v1/reports/{reportId}`, `POST/DELETE /api/v1/reports/{reportId}/images(/{imageId})`, `POST /api/v1/reports/{reportId}/close` | Unit FSM/Blur/EXIF + Integration R2 mock, MSSV guard & `R7` lock |
| FR-05 | Bảo vệ ảnh gốc `FOUND`, che MSSV trên thẻ SV, ẩn liên hệ, số tủ & ghi chú bí mật | US-05, US-07 | R2, R3 | `GET /api/v1/reports/{reportId}`, `GET /api/v1/reports/{reportId}/images/{imageId}/url` | Security ACL test: Guest/Other-User/Claimant bị `401`/`403` với `orig.webp` |
| FR-06 | Tìm kiếm tiếng Việt (có dấu & không dấu `đ/d`) và lọc công khai theo loại, danh mục, khu vực, ngày | US-06 | R3, R4 | `GET /api/v1/reports` | Integration filter, `search_text_ascii` (`đ/d`), `matchSnippet`, phân trang |
| FR-07 | Khung giao diện Responsive Ký Gửi Khuôn Viên (`375px–390px` & `1280px–1440px`) & xử lý Cold-Start | US-08 | R11, R12 | `GET /health` (`demoMode`), `POST /api/v1/auth/refresh` | Frontend unit/render tests + live browser QA 2 viewport (`0` lỗi Console) |
| FR-08 | Trung tâm thông báo In-App khi có khớp tiềm năng, gợi ý nhặt hoặc thay đổi trạng thái Claim | US-11 | R4, R11 | `GET /api/v1/notifications`, `PATCH /api/v1/notifications/{notificationId}/read`, `POST /api/v1/notifications/read-all` | Integration event-driven notification, unread count & `403`/`404` ACL |
| FR-09 | Xếp hạng khớp đa tín hiệu (Text tiếng Việt + Ảnh nhẹ/ONNX + Ngữ cảnh + Trọng số động) | US-09, US-20 | R3, R8, R10 | `GET /api/v1/reports/{reportId}/matches`, `POST /api/v1/reports/{reportId}/matches/recompute` | Unit `S_text`/`S_image`/`S_context`/Low-Text Gate + Anti-Oracle test |
| FR-10 | Hiển thị gợi ý khớp giải thích bậc 10% (Sinh viên) & điểm thực (Moderator), bỏ qua gợi ý | US-10 | R3, R11 | `GET /api/v1/reports/{reportId}/matches`, `POST /api/v1/matches/{matchId}/dismiss` | Integration DTO projection test theo vai trò (`ROUND_HALF_UP`) |
| FR-11 | Nộp, bổ sung, xem và rút Claim quyền sở hữu riêng tư kèm ảnh chứng minh | US-12 | R2, R5, R12 | `POST /api/v1/reports/{foundReportId}/claims`, `GET /api/v1/claims/{claimId}`, `POST /api/v1/claims/{claimId}/supplement`, `/withdraw`, `GET /api/v1/claims/{claimId}/evidence/{imageId}/url` | Integration self-claim block, partial unique index, evidence ACL |
| FR-12 | Bàn làm việc Kiểm duyệt viên 2 cột, Lightbox so sánh, hỏi thêm/từ chối & Nhật ký kiểm toán | US-13 | R2, R3, R5, R11 | `GET /api/v1/moderation/queue`, `GET /api/v1/moderation/reports/{foundReportId}`, `POST /api/v1/moderation/claims/{claimId}/request-info\|reject`, `GET /api/v1/moderation/reports/{reportId}/audit-logs` | Integration RBAC, anti-poaching alert, audit trail & Laptop `1280px` QA |
| FR-13 | Phê duyệt Claim với khóa ACID, bảo toàn `ON_HOLD` (`pre_hold_status`) & sinh mã 6 ký tự | US-14 | R5, R6, R7 | `POST /api/v1/moderation/claims/{claimId}/approve` | Concurrency test 2 Moderator duyệt song song (`1 × 200`, `1 × 409`), mã ẩn với Mod |
| FR-14 | Xác nhận bàn giao 2 bên (`handover_code`), chống dò 5 lần & đóng đồng bộ `FOUND` + `LOST` | US-15 | R5, R6 | `GET /api/v1/me/finder-handovers`, `POST /api/v1/claims/{claimId}/confirm-handover` | Integration commit-on-wrong-code lockout (`423`), privacy-safe response, atomic `RESOLVED` |
| FR-15 | Thu hồi duyệt (`Revoke`) khôi phục chính xác `pre_hold_status` & gỡ tin vi phạm (`Removed`) | US-16 | R5, R7, R9 | `POST /api/v1/moderation/claims/{claimId}/revoke`, `POST /api/v1/moderation/reports/{reportId}/remove` | Integration restore `NEED_MORE_INFO` vs `PENDING`, `CANCELLED` & R2 cleanup queue |
| FR-16 | Trang cá nhân theo dõi báo cáo, yêu cầu nhận đồ, phiếu mã bàn giao & ô nhập mã cho Finder | US-17 | R2, R6, R11 | `GET /api/v1/me/reports`, `GET /api/v1/me/claims`, `GET /api/v1/me/finder-handovers` | Integration DTO isolation (no `handoverCode` for Finder) + Mobile `390px` QA |
| FR-17 | Dashboard thống kê tỷ lệ trao trả, hàng đợi quá hạn 24h/72h & phân bố danh mục/khu vực | US-18 | R4, R11 | `GET /api/v1/moderation/dashboard` | Integration exact metric counts + `401`/`403` RBAC |
| FR-18 | Đánh giá khoa học bộ 36 cặp ảnh thật (v1.0) & Bảo trì `CR-01` (Hết hạn 30d, Anti-Spam `429`, Matching v1.1 + 12 holdout) | US-19, US-21 | R8, R9, R12 | CLI `python -m evaluation.evaluate_matching`, `POST /api/v1/internal/cron/expire-reports` (CR-01) | `test_dataset_integrity.py`, `tests/regression/test_cr01_regression.py` |
