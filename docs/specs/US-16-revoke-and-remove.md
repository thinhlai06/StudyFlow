# US-16: Kiểm duyệt viên Thu hồi Duyệt (`Revoke`) & Gỡ Tin Vi phạm (`Remove`)

| Mục | Giá trị |
|---|---|
| Module | `moderation` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 3 |
| Phụ trách | Dũng |
| Phụ thuộc | `US-13`, `US-14` |

## Bối cảnh

Trong thực tế, người được duyệt có thể quá 72 giờ không đến quầy hoặc xuất trình Thẻ Sinh viên sai thông tin; ngược lại một số tin đăng có thể là tin giả/spam, lộ PII hoặc người nhặt mất liên lạc. Hệ thống cần hai cơ chế xử lý minh bạch khác nhau để không làm oan người dùng vô tội và dọn sạch ảnh PII trên Cloudflare R2.

## User story

Là kiểm duyệt viên, tôi muốn thu hồi quyết định phê duyệt để khôi phục nguyên trạng các yêu cầu cạnh tranh, hoặc gỡ bỏ tin vi phạm và xóa sạch ảnh lưu trữ kèm nhật ký kiểm toán.

## Tiêu chí chấp nhận (AC)

1. **Given** Claim đang ở `APPROVED` (`FOUND` đang `AWAITING_HANDOVER`) **When** `MODERATOR` gọi `POST /api/v1/moderation/claims/{claimId}/revoke` kèm `reason` (`10..1000` ký tự; ngắn hơn trả `400`) **Then** trong 1 `IUnitOfWork` (khóa `reports FOR UPDATE` trước `claims`):
   - Claim chọn → `REVOKED`, đặt `handover_code = NULL` và `handover_expires_at = NULL` (mã cũ lập tức hết hiệu lực).
   - Mọi Claim đang `ON_HOLD` trên cùng `FOUND` được **khôi phục về đúng `pre_hold_status`** (`PENDING` hoặc `NEED_MORE_INFO`) và xóa `pre_hold_status = NULL`.
   - `FOUND` quay về `UNDER_VERIFICATION` (nếu có Claim khôi phục) hoặc `OPEN` (nếu không còn Claim nào).
   - Ghi `audit_logs` (`REVOKE_APPROVAL`, kèm `report_id = found_report_id`) và gửi thông báo In-App `CLAIM_REVOKED` cho **Claimant bị thu hồi** VÀ cho **Finder (nếu `handover_mode == HELD_BY_FINDER`** để người nhặt không tiếp tục trao đồ). Trả `200 OK` (`ModeratorCaseDetailResponse`). Guest trả `401`, `USER` trả `403`, không tồn tại trả `404`, Claim không ở `APPROVED` trả `409 Conflict`.
2. **Given** bất kỳ báo cáo `LOST` hoặc `FOUND` nào chưa ở trạng thái `REMOVED` (bao gồm cả `CLOSED`/`RESOLVED` cần gỡ khẩn cấp do lộ PII — khớp `docs/uml/state-machines.md`) **When** `MODERATOR` gọi `POST /api/v1/moderation/reports/{reportId}/remove` kèm `reason` (`10..1000` ký tự) **Then**:
   - Báo cáo → `REMOVED` (ẩn ngay khỏi bảng tin công khai và ứng viên Matching; gọi lại trên tin đã `REMOVED` trả `409 Conflict`).
   - Nếu là `FOUND`: toàn bộ Claim mở (`PENDING`, `NEED_MORE_INFO`, `ON_HOLD`, `APPROVED`) chuyển sang **`CANCELLED`** (trung tính, không tính lỗi cho Claimant), gửi thông báo `REPORT_REMOVED` cho **cả `report.reporter_id` lẫn tất cả các Claimant bị `CANCELLED`**.
   - Nếu là `LOST`: gỡ liên kết `claims.lost_report_id = NULL` trên mọi Claim đang tham chiếu (không hủy các Claim hợp lệ), gửi `REPORT_REMOVED` cho `report.reporter_id`.
   - Ghi toàn bộ `orig_r2_key`, `blur_r2_key` (`report_images`) và `r2_key` (`claim_evidence_images` nếu có) vào `storage_cleanup_queue` (`reason='REPORT_REMOVED'`) trong cùng giao dịch DB; ngay sau commit thử xóa trên Storage (xóa thành công thì `mark_deleted`, lỗi thì gọi `record_failure` tăng `retry_count` để cron quét lại — `R9`).
   - Ghi `audit_logs` (`REMOVE_REPORT`, `report_id = report.id`). Guest `401`, `USER` `403`, không tồn tại `404`.
3. **Given** modal `Thu hồi phê duyệt` trên UI **When** Moderator mở modal **Then** ô nhập lý do bắt đầu **trống hoàn toàn** kèm các chip mẫu bấm nhanh (*"Quá 72 giờ không đến"*, *"Sai Thẻ SV"*, *"Sai sót đối chiếu"*), không điền sẵn văn bản gây bấm nhầm.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/moderation/claims/{claimId}/revoke` | Thu hồi duyệt & khôi phục `ON_HOLD` |
| POST | `/api/v1/moderation/reports/{reportId}/remove` | Gỡ tin vi phạm (`LOST`/`FOUND`), xử lý Claim & dọn ảnh R2 |

## Dữ liệu & Luật áp dụng

- Bảng `reports`, `claims`, `audit_logs`, `notifications`, `storage_cleanup_queue`.
- Tuân thủ `R5`, `R7`, `R9`, `R11`.

- Cả hai thao tác yêu cầu kiểm duyệt viên độc lập, CSRF hợp lệ và lý do đã bỏ khoảng trắng hai đầu. Không gửi lý do nội bộ trong thông báo. Thu hồi được cả khi mã hết hạn hoặc khóa.
- Khi gỡ tin mất, lấy danh sách các tin nhặt liên quan, khóa đầy đủ theo thứ tự tăng dần rồi đọc lại. Nếu phát sinh liên kết chưa khóa, kết thúc giao dịch và lấy lại toàn bộ khóa theo R5 trước khi sửa yêu cầu.
- Gỡ tin nhặt vô hiệu hóa mã và xóa trạng thái tạm giữ trên yêu cầu bị hủy. Gỡ hàng ảnh trong giao dịch ghi hàng đợi để không ký URL mới khi xóa tệp lỗi. URL đã cấp có thể còn hiệu lực đến khi xóa thành công hoặc hết hạn.

## Giao diện

- Cho phép gỡ ngay từ chi tiết tin với kiểm duyệt viên độc lập, kể cả tin mất hoặc tin chưa có yêu cầu. Cảnh báo hậu quả trước khi xác nhận. Hủy rồi mở lại phải nhập lý do mới.

- Tích hợp ngay trong Bàn kiểm duyệt 2 cột (`docs/ux/ui-ux-spec.md` mục 4.4); sau khi thu hồi duyệt, `ChainOfCustodyStrip` tự lùi về chặng `Đối chiếu` và Audit Dialog ghi mốc giờ `HH:mm` bằng tiếng Việt tự nhiên.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `pre_hold_status` khôi phục chính xác đồng thời 1 Claim về `PENDING` và 1 Claim về `NEED_MORE_INFO`, `handover_code = NULL`, từ chối `reason < 10` (`400`), `remove` trên tin đã `REMOVED` (`409`).
- Integration test: kiểm tra `Revoke` gửi `CLAIM_REVOKED` cho cả Claimant và Finder (`HELD_BY_FINDER`), mã cũ không dùng được; kiểm tra `Remove` trên `FOUND` (hủy Claim `CANCELLED`, thông báo chủ tin + Claimant, xóa ảnh cả `report_images` & `claim_evidence_images`, mô phỏng lỗi R2 giữ lại trong `storage_cleanup_queue`) và `Remove` trên `LOST` (unlink `lost_report_id`, không hủy Claim).

## Ngoài phạm vi

- Không khôi phục lại báo cáo đã `REMOVED`.
