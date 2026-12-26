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

Bàn giao đồ vật chỉ thực sự hoàn tất khi chủ đồ gặp trực tiếp nhân viên quầy hoặc người nhặt, xuất trình Thẻ Sinh viên và đọc mã 6 ký tự để bên giao nhập xác nhận — tránh việc một bên tự bấm hoàn tất ảo và tránh lộ bằng chứng bí mật của Claimant cho Người nhặt.

## User story

Là kiểm duyệt viên (tại quầy) hoặc người nhặt đang giữ đồ (`HELD_BY_FINDER`), tôi muốn xem hồ sơ đang chờ bàn giao của mình và nhập mã bàn giao 6 ký tự do chủ đồ trình tại buổi trao trả để hoàn tất hồ sơ và tự động đóng tin báo mất liên quan.

## Tiêu chí chấp nhận (AC)

1. **Given** Người nhặt (`HELD_BY_FINDER`) có tin `FOUND` ở `AWAITING_HANDOVER` **When** gọi `GET /api/v1/me/finder-handovers` **Then** trả `200 OK` (`FinderHandoverListResponse`) gồm `{ claimId, foundReportId, foundCaseCode, foundTitle, claimantDisplayName, handoverExpiresAt, handoverAttempts, maxHandoverAttempts, isHandoverLocked }` — **tuyệt đối không có `handoverCode`, `proofText` hay `evidencePhotos`** (`R2`, `R6`; Guest trả `401`).
2. **Given** Claim đang `APPROVED`, chưa bị khóa (`handover_attempts < 5`) và chưa quá hạn 72 giờ **When** đúng tác nhân hợp lệ (`MODERATOR` với `DROPPED_AT_DESK`; `found_report.reporter_id` hoặc `MODERATOR` với `HELD_BY_FINDER`) gửi `POST /api/v1/claims/{claimId}/confirm-handover` với mã khớp sau chuẩn hóa (xóa khoảng trắng/gạch ngang, chuyển chữ hoa: `"k7m 49p"` → `"K7M49P"`, so bằng `hmac.compare_digest`) và `verifiedStudentId=true` (chỉ bắt buộc khi `DROPPED_AT_DESK`; nếu thiếu/false trả `400` mà **không** tăng `handover_attempts`) **Then** trong 1 `IUnitOfWork`:
   - Truy vấn trước danh sách `other_found_ids` có Claim anh em đang mở cùng `lost_report_id`, rồi khóa **toàn bộ `{found_report_id, lost_report_id, *other_found_ids}` bằng 1 lệnh `SELECT ... FROM reports WHERE id = ANY(...) ORDER BY id ASC FOR UPDATE` TRƯỚC khi khóa `claims`** (`R5` chống Deadlock).
   - Claim → `HANDED_OVER`, `handed_over_at = now_utc`; mọi Claim `ON_HOLD` cùng `FOUND` → `AUTO_CLOSED`; `FOUND` → `RESOLVED` (`resolved_at = now_utc`).
   - Nếu có `lost_report_id` đang ở `OPEN`: chuyển `LOST` → `RESOLVED` (`resolved_at = now_utc`), tự động chuyển `WITHDRAWN` các Claim `PENDING`/`NEED_MORE_INFO`/`ON_HOLD` khác có cùng `lost_report_id` (và đưa các `other_found_ids` tương ứng về `OPEN` nếu đang `UNDER_VERIFICATION` và hết Claim hoạt động). Nếu `LOST` đã `CLOSED`/`RESOLVED` từ trước → bỏ qua cập nhật `LOST` mà không làm lỗi giao dịch.
   - Ghi `audit_logs` (`CONFIRM_HANDOVER`, có `report_id = found_report_id`), gửi thông báo `HANDOVER_COMPLETED` cho **cả Claimant lẫn Finder**, và trả `200 OK` theo schema tối giản **`ConfirmHandoverResponse`** (không trả `proofText`/`evidencePhotos` cho Finder — `R2`).
3. **Given** chính Claimant (người giữ mã) hoặc người không liên quan gọi `confirm-handover` **When** gửi request **Then** trả `403 Forbidden` (`R6`). Thứ tự kiểm tra ưu tiên bắt buộc: `401` (Guest) → `404` (Claim không tồn tại) → `403` (sai vai trò/chủ thể) → `409` (Claim không ở `APPROVED`) → `423` (đã khóa `>= 5` lần) → `409` (quá hạn 72h `HANDOVER_EXPIRED`) → `400` (`DROPPED_AT_DESK` thiếu `verifiedStudentId=true`) → kiểm tra mã.
4. **Given** nhập sai mã bàn giao **When** gọi `confirm-handover` **Then** tăng `handover_attempts += 1` và **bắt buộc gọi `uow.commit()` lưu số lần sai TRƯỚC khi trả lỗi** (không để UoW rollback): lần sai 1–4 trả `400 Bad Request` kèm `remainingAttempts = 5 - handover_attempts`; **lần sai thứ 5** trả **`423 Locked`** và mọi lần gọi tiếp theo lập tức trả `423 Locked`.
5. **Given** đã quá `handover_expires_at` (`> 72h`) **When** gọi `confirm-handover` **Then** trả `409 Conflict` (`HANDOVER_EXPIRED`) nhắc Moderator xem xét thu hồi phê duyệt.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/me/finder-handovers` | Finder (`HELD_BY_FINDER`) lấy danh sách `{claimId}` chờ nhập mã (không lộ mã/bằng chứng) |
| POST | `/api/v1/claims/{claimId}/confirm-handover` | Xác nhận bàn giao thực tế bằng mã 6 ký tự → `ConfirmHandoverResponse` |

## Dữ liệu & Luật áp dụng

- Kiểm tra lại tập tin nhặt liên quan sau khi lấy khóa. Nếu xuất hiện liên kết mới ngoài tập khóa thì hoàn tác và đọc lại trước khi thay đổi dữ liệu. Khi chủ tin tự đánh dấu đã tìm thấy, xử lý `LostReportResolvedEvent` sau giao dịch để tự rút các yêu cầu liên kết còn mở theo sơ đồ trạng thái.
- Chỉ tính lần sai sau khi đã kiểm tra quyền, trạng thái, khóa, thời hạn và xác nhận thẻ tại quầy. Mã thiếu hoặc sai định dạng sau bước này cũng là một lần sai. Ghi chú tùy chọn tối đa 500 ký tự, không cho ghi mã vừa dùng vào nhật ký. Xóa mã đã dùng, không đưa mã vào thông báo.
- Phản hồi trả `linkedLostReportResolved=true` chỉ khi chính giao dịch này giải quyết tin mất. Nếu không có liên kết, không trả trường mã tin mất. Người nhặt xem danh sách cần bàn giao tại `/me`.

- Bảng `claims`, `reports`, `audit_logs`, `notifications`; thực thi `R2`, `R4`, `R5`, `R6`, `R7`.

## Giao diện

- Chân bàn giao 2 hàng ở Bàn kiểm duyệt (`docs/ux/ui-ux-spec.md` mục 4.4) và `FinderHandoverCard` trên trang *"Của tôi → Tin đã đăng"* (nạp từ `/api/v1/me/finder-handovers`) cho Finder khi `HELD_BY_FINDER`; thanh `ChainOfCustodyStrip` chuyển sáng hoàn toàn chặng `Hoàn tất`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: chuẩn hóa `"k7m 49p"` → `"K7M49P"` & `hmac.compare_digest`, thứ tự ưu tiên kiểm tra lỗi (`423` vs `409` vs `400`), bỏ qua an toàn khi `LOST` đã `CLOSED`, `DROPPED_AT_DESK` thiếu `verifiedStudentId` không tăng `handover_attempts`.
- Integration test: **khẳng định nhập sai mã thực sự commit `handover_attempts += 1` xuống PostgreSQL** (4 lần `400` + lần 5 `423` + lần 6 `423`); Claimant gọi bị `403`; Finder gọi `DROPPED_AT_DESK` bị `403`, gọi `HELD_BY_FINDER` thành công `200` với `ConfirmHandoverResponse` không chứa `proofText`; kiểm khóa `{found, lost, *other_found_ids}`, `ON_HOLD -> AUTO_CLOSED`, tự rút Claim anh em của `LOST`, và `HANDOVER_COMPLETED` gửi đủ cả Claimant & Finder.

## Ngoài phạm vi

- Nút báo sự cố bàn giao (dời sang backlog v1.2 theo quyết định sản phẩm).
