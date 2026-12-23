# US-14: Phê duyệt Claim với Khóa ACID, Trạng thái `ON_HOLD` & Mã Bàn giao 6 Ký tự

| Mục | Giá trị |
|---|---|
| Module | `claims` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 2 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-12`, `US-13` |

## Bối cảnh

Phê duyệt một Claim là điểm chuyển giao quyền sở hữu nhạy cảm nhất trong toàn hệ thống: phải đảm bảo tuyệt đối không duyệt trùng 2 người, không làm mất bằng chứng của các Claim cạnh tranh vô tội phòng khi cần thu hồi, và cấp mã bàn giao 6 ký tự bảo mật chỉ riêng chủ đồ biết.

## User story

Là kiểm duyệt viên, tôi muốn phê duyệt một Claim duy nhất cho mỗi món đồ trong giao dịch khóa an toàn để mở Phiếu nhận đồ kèm mã 6 ký tự cho chủ sở hữu và tạm giữ nguyên trạng các yêu cầu cạnh tranh khác.

## Tiêu chí chấp nhận (AC)

1. **Given** `MODERATOR` gọi `POST /api/v1/moderation/claims/{claimId}/approve` trên Claim `PENDING` hoặc `NEED_MORE_INFO` **When** thực thi trong 1 `IUnitOfWork` **Then**:
   - Khóa dòng `reports` (`SELECT ... FOR UPDATE`) trước `claims`.
   - Sinh `handover_code` 6 ký tự Crockford bằng `secrets.choice`, đặt `handover_expires_at = now_utc + 72h`, `handover_attempts = 0`.
   - Chuyển Claim chọn sang `APPROVED`, chuyển mọi Claim `PENDING`/`NEED_MORE_INFO` khác của cùng `FOUND` sang **`ON_HOLD`** (lưu chính xác trạng thái gốc vào **`pre_hold_status`**).
   - Chuyển `FOUND` sang `AWAITING_HANDOVER`, ghi `audit_logs` (`APPROVE_CLAIM`) và gửi thông báo In-App `CLAIM_APPROVED` cho Claimant (và cho Finder nếu `HELD_BY_FINDER`).
2. **Given** 2 Kiểm duyệt viên đồng thời gửi `approve` trên 2 Claim khác nhau của cùng 1 `FOUND` **When** chạy song song **Then** đúng 1 request thành công (`200 OK`) và request còn lại nhận **`409 Conflict`** (được bảo đảm bởi cả `SELECT ... FOR UPDATE` lẫn `uq_claims_one_approved_per_report`).
3. **Given** Claim đã `APPROVED` **When** `MODERATOR` hoặc `Finder` đọc hồ sơ **Then** **tuyệt đối không có `handoverCode`** trong JSON response; **When** chính `claimant_id` gọi `GET /api/v1/claims/{claimId}` **Then** nhận `pickupSlip` gồm `handoverCode`, `handoverExpiresAt`, `deskName` (không lộ `deskLockerDetail`) hoặc `finderContactInfo` + `preferredMeetupNote` (`HELD_BY_FINDER`).
4. **Given** trên UI Bàn kiểm duyệt còn Claim cạnh tranh chưa mở xem **When** `MODERATOR` bấm `Phê duyệt trao trả` **Then** modal xác nhận hiện cảnh báo vàng chỉ rõ tên Claim chưa xem kèm nút quay lại xem trước khi duyệt.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/moderation/claims/{claimId}/approve` | Phê duyệt Claim (khóa ACID, `ON_HOLD`, mã 6 ký tự) |
| GET | `/api/v1/claims/{claimId}` | Claimant xem chi tiết Claim & Phiếu nhận đồ (`handoverCode`) |

## Dữ liệu & Luật áp dụng

- Bảng `claims`, `reports`, `audit_logs`, `notifications`; thực thi `R2`, `R5`, `R6`, `R7`.

## Giao diện

- `PickupSlipBand` cho Claimant (`docs/ux/components.md`) hiển thị mã lớn `JetBrains Mono`, nút `Sao chép mã` và cảnh báo đỏ chống gửi mã qua Zalo khi `HELD_BY_FINDER`.
- Ở Bàn kiểm duyệt, sau khi duyệt thanh `ChainOfCustodyStrip` chuyển sang `Chờ trao trả` và chân thao tác xếp 2 hàng gọn không tràn ở `1280px` (xử lý lỗi `409` bằng banner đỏ + nút `Tải lại trạng thái`).

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: bảng ký tự Crockford không có `0/O/1/I/L`, lưu đúng `pre_hold_status` cho cả `PENDING` và `NEED_MORE_INFO`, tính `handover_expires_at = +72h`.
- Integration test (bắt buộc): chạy 2 luồng đồng thời duyệt 2 Claim cùng `FOUND` (khẳng định `1 × 200`, `1 × 409`); kiểm định `handoverCode` chỉ có ở `GET /claims/{id}` của Claimant và bằng `null`/không tồn tại ở Moderator & Finder.

## Ngoài phạm vi

- Xác nhận nhập mã bàn giao hoàn tất (`confirm-handover`) thuộc `US-15`.
