# US-12: Gửi, Bổ sung và Rút Yêu cầu Nhận đồ (`Claim`) Kèm Bằng chứng Riêng tư

| Mục | Giá trị |
|---|---|
| Module | `claims` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 2 |
| Phụ trách | Quang Anh |
| Phụ thuộc | `US-05`, `US-07`, `US-11` |

## Bối cảnh

Để ngăn nhận vơ mà không mở chat trực tiếp giữa hai bên, người mất cần nộp một hồ sơ bằng chứng kín (văn bản đặc điểm riêng + tối đa 2 ảnh hóa đơn/cài đặt Bluetooth/ảnh cũ) chỉ hiển thị cho bản thân và Kiểm duyệt viên.

## User story

Là sinh viên bị mất đồ, tôi muốn gửi, bổ sung khi được hỏi thêm và rút yêu cầu nhận đồ (Claim) kèm ảnh chứng minh riêng tư để chứng minh quyền sở hữu với Kiểm duyệt viên mà không lo lộ thông tin cho người khác.

## Tiêu chí chấp nhận (AC)

1. **Given** sinh viên đã đăng nhập xem một tin `FOUND` ở trạng thái `OPEN` hoặc `UNDER_VERIFICATION` **When** gọi `POST /api/v1/reports/{foundReportId}/claims` với `proofText >= 15` ký tự, tùy chọn `lostReportId` (phải thuộc chính `claimant_id`, loại `LOST`, trạng thái `OPEN`) và `0..2` ảnh `<= 5 MB` **Then** upload ảnh (đã xóa EXIF) lên R2 ngoài DB tx, khóa dòng `reports FOR UPDATE`, tạo Claim (`PENDING`), chuyển tin `FOUND` sang `UNDER_VERIFICATION` nếu đang `OPEN`, và trả `201 Created`.
2. **Given** người nhặt tự gửi Claim lên chính tin `FOUND` của mình, hoặc gửi Claim lên tin `LOST`, hoặc đã có 1 Claim đang hoạt động (`PENDING`/`NEED_MORE_INFO`/`ON_HOLD`/`APPROVED`) trên cùng món `FOUND` **When** gọi `POST /claims` **Then** từ chối với `400`/`403`/`409 Conflict` (`R5`, khóa bởi `uq_claims_one_open_per_user_report`).
3. **Given** Claim đang ở `NEED_MORE_INFO` **When** Claimant gọi `POST /api/v1/claims/{claimId}/supplement` kèm `additionalProof` và ảnh bổ sung (tổng không quá 2 ảnh) **Then** nối thêm bằng chứng, chuyển Claim quay lại `PENDING` và thông báo hàng đợi Kiểm duyệt.
4. **Given** Claim đang ở `PENDING`, `NEED_MORE_INFO` hoặc `ON_HOLD` **When** Claimant gọi `POST /api/v1/claims/{claimId}/withdraw` **Then** khóa `reports FOR UPDATE`, chuyển Claim sang `WITHDRAWN`; nếu tin `FOUND` không còn Claim mở nào khác thì tự động đưa `FOUND` về `OPEN`.
5. **Given** ảnh bằng chứng Claim **When** Finder, Guest hoặc User khác gọi `GET /api/v1/claims/{claimId}/evidence/{imageId}/url` **Then** trả `401`/`403 Forbidden`; chỉ `claimant_id` và `MODERATOR` nhận Presigned GET 5 phút (`private, no-store`).

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports/{foundReportId}/claims` | Nộp Claim kín kèm tối đa 2 ảnh |
| POST | `/api/v1/claims/{claimId}/supplement` | Bổ sung bằng chứng khi `NEED_MORE_INFO` |
| POST | `/api/v1/claims/{claimId}/withdraw` | Rút Claim |
| GET | `/api/v1/claims/{claimId}/evidence/{imageId}/url` | Presigned URL 5m private cho ảnh chứng minh |

## Dữ liệu & Luật áp dụng

- Migration bảng `claims` và `claim_evidence_images` kèm 2 partial unique index (`uq_claims_one_approved_per_report`, `uq_claims_one_open_per_user_report`).
- Tuân thủ `R2`, `R5`, `R7`, `R9`, `R11`.

## Giao diện

- `BlindProofClaimModal` (`docs/ux/components.md`): tự chọn `lostReportId`, chip gợi ý theo danh mục, chỉ báo độ chi tiết thời gian thực, xem trước thumbnail ảnh đính kèm, hiển thị lại nội dung đã gửi ở trạng thái `Chờ duyệt`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: chặn self-claim, chặn Claim lên `LOST`, kiểm FSM `NEED_MORE_INFO -> PENDING`, `WITHDRAWN` trả `FOUND` về `OPEN`.
- Integration test: partial unique index chặn gửi trùng song song, ACL ảnh bằng chứng chặn Finder & User khác (`403`), rollback xóa ảnh R2 khi DB lỗi.
- Trình duyệt: nộp, bổ sung và rút Claim mượt trên Mobile `390×844` và Desktop `1280×768`.

## Ngoài phạm vi

- Giới hạn 3 lần gửi/tin + cooldown 15 phút (`429`) được triển khai ở `CR-01` (`US-21`).
