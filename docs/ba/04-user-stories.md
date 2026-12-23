# 04. Backlog User Stories & Ánh xạ SRS (IEEE 830)

Tài liệu này gom toàn bộ **21 User Stories (68 SP)** của CampusFind chia theo 6 Epic, đồng thời cung cấp **Ma trận Truy vết Yêu cầu (RTM — Requirements Traceability Matrix)** ánh xạ chuẩn IEEE 830 từ Yêu cầu Chức năng (`FR-01..FR-14`) đến User Story, Endpoint OpenAPI và Bộ kiểm thử bắt buộc.

## 1. Tổng hợp theo Epic

| Epic | Tên Epic | Số US | Tổng SP | Module liên quan |
|---|---|---:|---:|---|
| E1 | Nền tảng, Xác thực & Giao diện Ký Gửi Khuôn Viên | 3 | 9 | `platform`, `auth`, `frontend` |
| E2 | Quản lý Báo cáo Lost/Found, Ảnh riêng tư & Tìm kiếm | 5 | 14 | `reports`, `platform` |
| E3 | Xếp hạng Gợi ý khớp đa tín hiệu & Đánh giá 36+12 cặp | 4 | 14 | `matching`, `evaluation` |
| E4 | Thông báo In-App & Quy trình Xác minh Quyền sở hữu (Claim) | 4 | 14 | `notifications`, `claims` |
| E5 | Bàn làm việc Kiểm duyệt viên, Nhật ký & Thống kê | 4 | 13 | `moderation`, `platform` |
| E6 | Bảo trì phần mềm (`CR-01`) & Kiểm thử Hồi quy | 1 | 4 | `reports`, `claims`, `matching`, `evaluation` |
| **Tổng** | **6 Epic** | **21** | **68** | **6 module + `platform` + `evaluation`** |

## 2. Danh sách 21 User Stories (Sprint 1 – 3)

| ID | Epic | Tên User Story | Ưu tiên | SP | Sprint | Phụ trách | Spec |
|---|---|---|---|---:|---|---|---|
| US-01 | E1 | Nền tảng Hexagonal DAG, CI, Arch Tests & Deploy Render/Neon/R2 | Must | 3 | Sprint 1 | Thịnh | [spec](../specs/US-01-platform-deploy.md) |
| US-02 | E1 | Đăng ký, Đăng nhập JWT Cookie `HttpOnly` & Phân quyền RBAC | Must | 3 | Sprint 1 | Thịnh | [spec](../specs/US-02-auth-rbac.md) |
| US-03 | E2 | Danh mục 8 loại đồ & Đồ thị khoảng cách 8 khu vực khuôn viên | Must | 2 | Sprint 1 | Hiếu | [spec](../specs/US-03-campus-catalog.md) |
| US-04 | E2 | Đăng, sửa và đóng tin báo mất (`LOST`) kèm ghi chú chứng minh riêng | Must | 3 | Sprint 1 | Hiếu | [spec](../specs/US-04-lost-reports.md) |
| US-05 | E2 | Đăng và quản lý tin nhặt được (`FOUND`) với ảnh che mờ R2 & bảo vệ PII | Must | 4 | Sprint 1 | Hiếu | [spec](../specs/US-05-found-reports-privacy.md) |
| US-06 | E2 | Xem, tìm kiếm tiếng Việt không dấu và lọc bảng tin công khai (Guest & User) | Must | 3 | Sprint 1 | Hiếu | [spec](../specs/US-06-public-feed-search.md) |
| US-07 | E2 | Xem chi tiết báo cáo phân tầng riêng tư & nút *"Tôi nhặt được món này"* | Must | 2 | Sprint 1 | Quang Anh | [spec](../specs/US-07-report-detail-privacy.md) |
| US-08 | E1 | Khung giao diện Responsive Ký Gửi Khuôn Viên & Trạng thái Cold-Start | Must | 3 | Sprint 1 | Quang Anh | [spec](../specs/US-08-responsive-shell-ux.md) |
| US-09 | E3 | Trích xuất đặc trưng ảnh (Center-HSV, HOG-lite, pHash) & Matching Engine v1.0 | Must | 5 | Sprint 2 | Thịnh | [spec](../specs/US-09-matching-engine-v1.md) |
| US-10 | E3 | Hiển thị gợi ý khớp giải thích theo bậc 10% & gửi xác minh nhanh | Must | 3 | Sprint 2 | Thịnh | [spec](../specs/US-10-explainable-matches-ui.md) |
| US-11 | E4 | Trung tâm Thông báo In-App (khớp mới, trạng thái Claim) & cổng `IEmailSender` | Must | 3 | Sprint 2 | Dũng | [spec](../specs/US-11-inapp-notifications.md) |
| US-12 | E4 | Gửi, bổ sung và rút Yêu cầu nhận đồ (Claim) kèm bằng chứng riêng tư | Must | 4 | Sprint 2 | Quang Anh | [spec](../specs/US-12-private-claim-submission.md) |
| US-13 | E5 | Bàn làm việc Kiểm duyệt viên 2 cột, Lightbox so sánh & Nhật ký kiểm toán | Must | 5 | Sprint 2 | Dũng | [spec](../specs/US-13-moderator-workbench.md) |
| US-14 | E4 | Phê duyệt Claim với khóa ACID, trạng thái `ON_HOLD` & Mã bàn giao 6 ký tự | Must | 4 | Sprint 2 | Quang Anh | [spec](../specs/US-14-claim-approval-handover-code.md) |
| US-15 | E4 | Xác nhận bàn giao 2 bên (`handover_code`) & tự động đóng tin `LOST` liên kết | Must | 3 | Sprint 3 | Quang Anh | [spec](../specs/US-15-handover-confirmation.md) |
| US-16 | E5 | Kiểm duyệt viên thu hồi duyệt (`Revoke`) khôi phục `ON_HOLD` & gỡ tin vi phạm | Must | 3 | Sprint 3 | Dũng | [spec](../specs/US-16-revoke-and-remove.md) |
| US-17 | E5 | Trang cá nhân theo dõi báo cáo, yêu cầu nhận đồ & phiếu bàn giao | Should | 2 | Sprint 3 | Quang Anh | [spec](../specs/US-17-personal-tracking.md) |
| US-18 | E5 | Dashboard thống kê tỷ lệ trao trả & hàng đợi quá hạn cho Kiểm duyệt viên | Should | 3 | Sprint 3 | Dũng | [spec](../specs/US-18-moderator-dashboard.md) |
| US-19 | E3 | Bộ dữ liệu 36 cặp ảnh thật & Báo cáo đánh giá Precision/Recall/F1 | Must | 4 | Sprint 3 | Thịnh + Hiếu | [spec](../specs/US-19-matching-evaluation-36-pairs.md) |
| US-20 | E3 | Chiến lược ảnh ONNX MobileNetV3 tùy chọn (so sánh A/B local/CI) | Should | 2 | Sprint 3 | Thịnh | [spec](../specs/US-20-optional-onnx-strategy.md) |
| US-21 | E6 | Bảo trì `CR-01`: Hết hạn 30 ngày, Anti-Spam Claim `429`, Matching v1.1 & Regression | Must | 4 | Sprint 3 | Thịnh + Hiếu + Quang Anh | [spec](../specs/US-21-maintenance-cr01.md) |

## 3. Ma trận Truy vết Yêu cầu SRS (RTM — IEEE 830)

| Mã SRS | Yêu cầu chức năng (từ Đề bài CampusFind) | User Stories | Endpoint chính (OpenAPI 3.1) | Kiểm thử xác minh |
|---|---|---|---|---|
| FR-01 | Đăng ký, đăng nhập và phân quyền Sinh viên / Kiểm duyệt viên | US-02 | `POST /api/v1/auth/register`, `/login`, `/refresh`, `/logout`, `GET /me` | Unit Argon2id/JWT + Integration RBAC & refresh grace window |
| FR-02 | Quản lý danh mục đồ vật và 8 khu vực khuôn viên kèm đồ thị khoảng cách | US-03 | `GET /api/v1/catalog/categories`, `/zones` | Unit LocationGraph + Integration seed catalog |
| FR-03 | Tạo, sửa, đóng báo cáo Mất (`LOST`) và Nhặt (`FOUND`) kèm tối đa 3 ảnh | US-04, US-05 | `POST/PATCH /api/v1/reports`, `POST /api/v1/reports/{id}/close` | Unit FSM/Blur/EXIF + Integration R2 mock & immutability lock |
| FR-04 | Bảo vệ ảnh gốc `FOUND`, che MSSV trên thẻ SV, ẩn liên hệ & bí mật | US-05, US-07 | `GET /api/v1/reports/{id}`, `GET /api/v1/reports/{id}/images/{imgId}/url` | Security test: Guest/Other-User/Claimant bị `403` với `orig.webp` |
| FR-05 | Tìm kiếm (có dấu & không dấu) và lọc theo loại, danh mục, khu vực, ngày | US-06 | `GET /api/v1/reports` | Integration filter + tiếng Việt `đ/d` + phân trang |
| FR-06 | Xếp hạng khớp đa tín hiệu (Text + Image + Context + Dynamic Weighting) | US-09, US-20 | `GET /api/v1/reports/{id}/matches`, `POST /api/v1/reports/{id}/matches/recompute` | Unit `S_text`/`S_image`/`S_context`/Low-Text Gate + Oracle test |
| FR-07 | Hiển thị gợi ý khớp giải thích theo bậc 10% (Sinh viên) & đầy đủ (Moderator) | US-10 | `GET /api/v1/reports/{id}/matches`, `POST /api/v1/matches/{id}/dismiss` | Integration DTO projection test theo vai trò |
| FR-08 | Thông báo người dùng khi có khớp tiềm năng & thay đổi trạng thái Claim | US-11 | `GET /api/v1/notifications`, `PATCH /api/v1/notifications/{id}/read` | Integration event-driven notification + unread count |
| FR-09 | Nộp, bổ sung, rút Claim quyền sở hữu riêng tư kèm ảnh chứng minh | US-12 | `POST /api/v1/reports/{id}/claims`, `POST /api/v1/claims/{id}/supplement`, `/withdraw` | Integration self-claim block, partial unique index, evidence ACL |
| FR-10 | Bàn làm việc Kiểm duyệt viên 2 cột đối chiếu, duyệt/hỏi thêm/từ chối & Audit | US-13, US-14 | `GET /api/v1/moderation/queue`, `POST /api/v1/moderation/claims/{id}/approve\|request-info\|reject` | Concurrency test 2 Moderator duyệt song song (`409`), Audit Log |
| FR-11 | Mã bàn giao 6 ký tự 2 bên, xác nhận trao trả & tự đóng tin `LOST` | US-14, US-15 | `POST /api/v1/claims/{id}/confirm-handover` | Integration brute-force lockout (5 lần), actor RBAC, atomic `RESOLVED` |
| FR-12 | Thu hồi duyệt khôi phục `ON_HOLD` (`pre_hold_status`) & gỡ tin vi phạm | US-16 | `POST /api/v1/moderation/claims/{id}/revoke`, `POST /api/v1/moderation/reports/{id}/remove` | Integration restore `NEED_MORE_INFO` & R2 cleanup enqueue |
| FR-13 | Theo dõi trạng thái cá nhân, thống kê & đánh giá ≥ 30 cặp (Precision/Recall) | US-17, US-18, US-19 | `GET /api/v1/me/reports`, `/me/claims`, `GET /api/v1/moderation/dashboard` | Reproducible eval script `evaluate_matching.py` (36 cặp) |
| FR-14 | Bảo trì `CR-01`: hết hạn 30 ngày, chống spam Claim `429`, Matching v1.1 | US-21 | `POST /api/v1/internal/cron/expire-reports` (CR-01 delta) | `tests/regression/` + 36 frozen & 12 unseen holdout pairs |
