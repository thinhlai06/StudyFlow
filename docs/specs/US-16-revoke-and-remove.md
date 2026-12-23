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

Trong thực tế, người được duyệt có thể quá 72 giờ không đến quầy hoặc xuất trình Thẻ Sinh viên sai thông tin; ngược lại một số tin đăng có thể là tin giả/spam hoặc người nhặt mất liên lạc. Hệ thống cần hai cơ chế xử lý minh bạch khác nhau để không làm oan người dùng vô tội và dọn sạch ảnh PII trên Cloudflare R2.

## User story

Là kiểm duyệt viên, tôi muốn thu hồi quyết định phê duyệt để khôi phục nguyên trạng các yêu cầu cạnh tranh, hoặc gỡ bỏ tin vi phạm và xóa sạch ảnh lưu trữ kèm nhật ký kiểm toán.

## Tiêu chí chấp nhận (AC)

1. **Given** Claim đang ở `APPROVED` (`FOUND` đang `AWAITING_HANDOVER`) **When** `MODERATOR` gọi `POST /api/v1/moderation/claims/{claimId}/revoke` kèm `reason >= 10` ký tự **Then** trong 1 `IUnitOfWork` (khóa `reports FOR UPDATE`):
   - Claim chọn → `REVOKED` (xóa hiệu lực `handover_code`).
   - Mọi Claim đang `ON_HOLD` trên cùng `FOUND` được **khôi phục về đúng `pre_hold_status`** (`PENDING` hoặc `NEED_MORE_INFO`) và xóa `pre_hold_status = NULL`.
   - `FOUND` quay về `UNDER_VERIFICATION` (nếu có Claim khôi phục) hoặc `OPEN` (nếu không còn Claim nào).
   - Ghi `audit_logs` (`REVOKE_APPROVAL`) và thông báo In-App cho Claimant bị thu hồi.
2. **Given** bất kỳ báo cáo `LOST` hoặc `FOUND` nào chưa `REMOVED` **When** `MODERATOR` gọi `POST /api/v1/moderation/reports/{reportId}/remove` kèm `reason >= 10` ký tự **Then**:
   - Báo cáo → `REMOVED` (ẩn ngay khỏi bảng tin công khai và ứng viên Matching).
   - Toàn bộ Claim mở (`PENDING`, `NEED_MORE_INFO`, `ON_HOLD`, `APPROVED`) chuyển sang **`CANCELLED`** (trung tính, không tính lỗi cho Claimant) và thông báo `REPORT_REMOVED`.
   - Ghi toàn bộ `orig_r2_key`, `blur_r2_key` của báo cáo và `r2_key` ảnh Claim (nếu có) vào `storage_cleanup_queue` trong cùng giao dịch DB rồi thực hiện xóa ngay trên Cloudflare R2 sau commit (`R9`).
   - Ghi `audit_logs` (`REMOVE_REPORT`).
3. **Given** modal `Thu hồi phê duyệt` trên UI **When** Moderator mở modal **Then** ô nhập lý do bắt đầu **trống hoàn toàn** kèm các chip mẫu bấm nhanh (*"Quá 72 giờ không đến"*, *"Sai Thẻ SV"*, *"Sai sót đối chiếu"*), không điền sẵn văn bản gây bấm nhầm.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/moderation/claims/{claimId}/revoke` | Thu hồi duyệt & khôi phục `ON_HOLD` |
| POST | `/api/v1/moderation/reports/{reportId}/remove` | Gỡ tin vi phạm, hủy Claim & dọn ảnh R2 |

## Dữ liệu & Luật áp dụng

- Bảng `reports`, `claims`, `audit_logs`, `notifications`, `storage_cleanup_queue`.
- Tuân thủ `R5`, `R7`, `R9`, `R11`.

## Giao diện

- Tích hợp ngay trong Bàn kiểm duyệt 2 cột (`docs/ux/ui-ux-spec.md` mục 4.4); sau khi thu hồi duyệt, `ChainOfCustodyStrip` tự lùi về chặng `Đối chiếu` và Audit Dialog ghi mốc giờ `HH:mm` bằng tiếng Việt tự nhiên.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `pre_hold_status` khôi phục chính xác đồng thời 1 Claim về `PENDING` và 1 Claim về `NEED_MORE_INFO`; từ chối `reason < 10` ký tự.
- Integration test: kiểm tra `Revoke` (sau đó không còn dùng được `handover_code` cũ); kiểm tra `Remove` đưa đủ key ảnh vào `storage_cleanup_queue` và xóa khỏi storage mock.

## Ngoài phạm vi

- Không khôi phục lại báo cáo đã `REMOVED`.
