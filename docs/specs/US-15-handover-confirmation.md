# US-15: Xác nhận Bàn giao 2 Bên (`handover_code`) & Tự động Đóng Tin `LOST` Liên kết

| Mục | Giá trị |
|---|---|
| Module | `claims` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 3 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-14` |

## Bối cảnh

Bàn giao đồ vật chỉ thực sự hoàn tất khi chủ đồ gặp trực tiếp nhân viên quầy hoặc người nhặt, xuất trình Thẻ Sinh viên và đọc mã 6 ký tự để bên giao nhập xác nhận — tránh việc một bên tự bấm hoàn tất ảo.

## User story

Là kiểm duyệt viên (tại quầy) hoặc người nhặt đang giữ đồ, tôi muốn nhập mã bàn giao 6 ký tự do chủ đồ trình tại buổi trao trả để hoàn tất hồ sơ và tự động đóng tin báo mất liên quan.

## Tiêu chí chấp nhận (AC)

1. **Given** Claim đang `APPROVED` và chưa quá hạn 72 giờ **When** đúng tác nhân hợp lệ (`MODERATOR` với `DROPPED_AT_DESK`; `found_report.reporter_id` hoặc `MODERATOR` với `HELD_BY_FINDER`) gửi `POST /api/v1/claims/{claimId}/confirm-handover` với mã khớp `hmac.compare_digest` (và `verifiedStudentId=true` nếu tại quầy) **Then** trong 1 `IUnitOfWork` (khóa `reports ORDER BY id ASC FOR UPDATE` trước `claims`):
   - Claim → `HANDED_OVER`, `handed_over_at = now_utc`.
   - Mọi Claim `ON_HOLD` cùng `FOUND` → `AUTO_CLOSED`.
   - `FOUND` → `RESOLVED`.
   - Nếu có `lost_report_id` đang ở `OPEN`: chuyển `LOST` → `RESOLVED`, đồng thời tự động chuyển `WITHDRAWN` các Claim mở khác có cùng `lost_report_id` (và đưa các `FOUND` khác về `OPEN` nếu hết Claim mở). Nếu `LOST` đã `CLOSED`/`RESOLVED` từ trước → bỏ qua cập nhật `LOST` mà không làm lỗi giao dịch.
   - Ghi `audit_logs` (`CONFIRM_HANDOVER`) và thông báo In-App `HANDOVER_COMPLETED`.
2. **Given** chính Claimant (người giữ mã) hoặc người không liên quan gọi `confirm-handover` **When** gửi request **Then** trả `403 Forbidden` (`R6`).
3. **Given** nhập sai mã bàn giao **When** gọi `confirm-handover` **Then** tăng `handover_attempts` (khóa dòng DB), trả `400 Bad Request` kèm số lần thử còn lại; đạt **5 lần sai liên tiếp** → trả **`423 Locked`** và khóa không cho nhập tiếp.
4. **Given** đã quá `handover_expires_at` (`> 72h`) **When** gọi `confirm-handover` **Then** trả `409 Conflict` nhắc Moderator xem xét gia hạn/thu hồi.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/claims/{claimId}/confirm-handover` | Xác nhận bàn giao thực tế bằng mã 6 ký tự |

## Dữ liệu & Luật áp dụng

- Bảng `claims`, `reports`, `audit_logs`, `notifications`; thực thi `R4`, `R5`, `R6`, `R7`.

## Giao diện

- Chân bàn giao 2 hàng ở Bàn kiểm duyệt (`docs/ux/ui-ux-spec.md` mục 4.4) và thẻ inline *"Nhập mã xác nhận đã trao đồ"* trên trang *"Của tôi → Tin đã đăng"* cho Finder khi `HELD_BY_FINDER`; thanh `ChainOfCustodyStrip` chuyển sáng hoàn toàn chặng `Hoàn tất`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `hmac.compare_digest` chuẩn hóa hoa/thường/khoảng trắng, khóa sau 5 lần sai (`423`), hết hạn 72h (`409`), bỏ qua an toàn khi `LOST` đã `CLOSED`.
- Integration test: Claimant gọi bị `403`, Finder bị `403` với `DROPPED_AT_DESK` nhưng thành công `200` với `HELD_BY_FINDER`, xác minh `ON_HOLD -> AUTO_CLOSED` và tự rút Claim anh em của `LOST`.

## Ngoài phạm vi

- Nút báo sự cố bàn giao (dời sang backlog v1.2 theo quyết định sản phẩm).
