# US-14: Phê duyệt Claim với Khóa ACID, Trạng thái `ON_HOLD` & Mã Bàn giao 6 Ký tự

| Mục | Giá trị |
|---|---|
| Module | `claims` *(nghiệp vụ lõi `IClaimResolutionPort.approve_claim` & `GET /claims/{claimId}`; route `/moderation/claims/{claimId}/approve` nối mỏng tại `moderation/presentation/router.py`)* |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 2 |
| Phụ trách | Quang Anh *(rà soát lớp router `moderation`)* |
| Phụ thuộc | `US-12`, `US-13` |

## Bối cảnh

Phê duyệt một Claim là điểm chuyển giao quyền sở hữu nhạy cảm nhất trong toàn hệ thống: phải đảm bảo tuyệt đối không duyệt trùng 2 người, không làm mất bằng chứng của các Claim cạnh tranh vô tội phòng khi cần thu hồi, và cấp mã bàn giao 6 ký tự bảo mật chỉ riêng chủ đồ biết.

## User story

Là kiểm duyệt viên, tôi muốn phê duyệt một Claim duy nhất cho mỗi món đồ trong giao dịch khóa an toàn để mở Phiếu nhận đồ kèm mã 6 ký tự cho chủ sở hữu và tạm giữ nguyên trạng các yêu cầu cạnh tranh khác.

## Tiêu chí chấp nhận (AC)

1. **Given** `MODERATOR` gọi `POST /api/v1/moderation/claims/{claimId}/approve` trên Claim `PENDING` hoặc `NEED_MORE_INFO` **When** thực thi trong 1 `IUnitOfWork` (ủy quyền sang `claims.ports.IClaimResolutionPort.approve_claim`) **Then**:
   - Khóa dòng `reports` (`SELECT ... FOR UPDATE`) trước `claims`.
   - Sinh `handover_code` 6 ký tự thuộc bảng **31 ký tự Crockford không nhầm lẫn** (`ABCDEFGHJKMNPQRSTUVWXYZ23456789`, bỏ `0, 1, I, L, O`, mẫu `^[A-HJ-KM-NP-Z2-9]{6}$`, `31^6` tổ hợp) bằng `secrets.choice`, đặt `handover_expires_at = now_utc + 72h`, `handover_attempts = 0`.
   - Chuyển Claim chọn sang `APPROVED`, chuyển mọi Claim `PENDING`/`NEED_MORE_INFO` khác của cùng `FOUND` sang **`ON_HOLD`** (lưu chính xác trạng thái gốc vào **`pre_hold_status`**).
   - Chuyển `FOUND` sang `AWAITING_HANDOVER`, ghi `audit_logs` (`APPROVE_CLAIM`, kèm `report_id = found_report_id`) và gửi thông báo In-App `CLAIM_APPROVED` cho Claimant (và cho Finder nếu `HELD_BY_FINDER` — thông báo cho Finder **tuyệt đối không chứa `handover_code`**).
   - Trả `200 OK` (`ModeratorCaseDetailResponse` không chứa `handoverCode`). Guest trả `401`, `USER` trả `403`, không tồn tại trả `404`, Claim không ở `PENDING|NEED_MORE_INFO` hoặc `FOUND` đã có Claim `APPROVED` trả `409 Conflict`.
2. **Given** 2 Kiểm duyệt viên đồng thời gửi `approve` trên 2 Claim khác nhau của cùng 1 `FOUND` **When** chạy song song **Then** đúng 1 request thành công (`200 OK`) và request còn lại nhận **`409 Conflict`** (được bảo đảm bởi cả `SELECT ... FOR UPDATE` lẫn `uq_claims_one_approved_per_report`).
3. **Given** Claim đã `APPROVED` **When** `MODERATOR` hoặc `Finder` đọc bất kỳ API nào **Then** **tuyệt đối không có `handoverCode`** trong JSON response; **When** chính `claimant_id` gọi `GET /api/v1/claims/{claimId}` **Then** nhận `200 OK` (`ClaimDetailResponse` có `pickupSlip` gồm `handoverCode`, `handoverExpiresAt`, `deskName` — không lộ `deskLockerDetail`, hoặc `finderContactInfo` + `preferredMeetupNote` khi `HELD_BY_FINDER`). Khi `status != APPROVED`, `pickupSlip` luôn là `null`. Guest gọi `GET /claims/{claimId}` trả `401`, người không phải `claimant_id` (kể cả Finder & Moderator) trả `403`, không tồn tại trả `404`.
4. **Given** trên UI Bàn kiểm duyệt còn Claim cạnh tranh chưa mở xem **When** `MODERATOR` bấm `Phê duyệt trao trả` **Then** modal xác nhận hiện cảnh báo vàng chỉ rõ tên Claim chưa xem kèm nút quay lại xem trước khi duyệt.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/moderation/claims/{claimId}/approve` | Phê duyệt Claim (khóa ACID, `ON_HOLD`, mã 6 ký tự; route đặt ở `moderation`) |
| GET | `/api/v1/claims/{claimId}` | Claimant xem chi tiết Claim & Phiếu nhận đồ (`handoverCode`) |

## Dữ liệu & Luật áp dụng

- Ghi chú phê duyệt là tùy chọn, tối đa 500 ký tự. Lưu ghi chú trong nhật ký kiểm duyệt, không thay thế câu hỏi trước đó và không đưa vào thông báo. Không lưu mã vào nhật ký hay đường dẫn.
- Người nhận mở phiếu tại `/reports/{foundReportId}?claimId={claimId}`. Nếu người nhặt đang giữ đồ, thông báo cho họ dẫn đến tin đã đăng. Phiếu chỉ trả trong hồ sơ cá nhân của người nộp có vai trò người dùng, không trả mã cho tài khoản kiểm duyệt kể cả khi kiêm người nộp.
- Nếu hai yêu cầu duyệt cùng đến, giao dịch lấy được khóa trước quyết định. Giao dịch còn lại đọc lại trạng thái sau khi lấy khóa và trả 409, không gửi thêm thông báo. Giao diện yêu cầu tải lại trạng thái.

- Bảng `claims`, `reports`, `audit_logs`, `notifications`; giữ sạch DAG (`claims` Tầng 3 không import `moderation` Tầng 4). Thực thi `R2`, `R5`, `R6`, `R7`.

## Giao diện

- `PickupSlipBand` cho Claimant (`docs/ux/components.md`) hiển thị mã lớn `--cf-font-mono`, nút `Sao chép mã` và cảnh báo đỏ chống gửi mã qua Zalo khi `HELD_BY_FINDER`.
- Ở Bàn kiểm duyệt, sau khi duyệt thanh `ChainOfCustodyStrip` chuyển sang `Chờ trao trả` và chân thao tác xếp 2 hàng gọn không tràn ở `1280px` (xử lý lỗi `409` bằng banner đỏ + nút `Tải lại trạng thái`).

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: bảng 31 ký tự Crockford không có `0/O/1/I/L` (`len == 31`), lưu đúng `pre_hold_status` cho cả `PENDING` và `NEED_MORE_INFO`, tính `handover_expires_at = +72h`, thông báo Finder không chứa `handover_code`.
- Integration test (bắt buộc): chạy 2 luồng đồng thời duyệt 2 Claim cùng `FOUND` (khẳng định `1 × 200`, `1 × 409`); kiểm định `handoverCode` chỉ có ở `GET /claims/{claimId}` của Claimant (`pickupSlip = null` khi chưa `APPROVED`), `403` cho Finder/Moderator/User khác trên `GET /claims/{claimId}`, và không tồn tại trường `handoverCode` ở response của Moderator.

## Ngoài phạm vi

- Xác nhận nhập mã bàn giao hoàn tất (`confirm-handover`) thuộc `US-15`.
