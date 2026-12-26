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

1. **Given** sinh viên đã đăng nhập xem một tin `FOUND` ở trạng thái `OPEN` hoặc `UNDER_VERIFICATION` **When** gọi `POST /api/v1/reports/{foundReportId}/claims` với `proofText` (`15..2000` ký tự), tùy chọn `lostReportId` (phải thuộc chính `claimant_id`, loại `LOST`, trạng thái `OPEN`) và `0..2` ảnh `<= 5 MB` **Then** upload ảnh (đã xóa EXIF) lên R2 ngoài DB tx, khóa dòng `reports FOR UPDATE`, tạo Claim (`PENDING`), chuyển tin `FOUND` sang `UNDER_VERIFICATION` nếu đang `OPEN`, gửi thông báo `CLAIM_SUBMITTED` tới tất cả tài khoản `MODERATOR` (qua `IUserLookup.list_moderator_ids()` — **không** gửi cho Finder để giữ Blind-Proofing), và trả `201 Created` (`ClaimDetailResponse`).
2. **Given** yêu cầu gửi Claim vi phạm bất biến **When** gọi `POST /api/v1/reports/{foundReportId}/claims` **Then** trả đúng mã lỗi chuẩn hóa:
   - `400 Bad Request`: `proofText < 15` ký tự, quá `2` ảnh, sai magic bytes, hoặc mục tiêu là tin `LOST`.
   - `403 Forbidden`: tự gửi Claim lên chính tin `FOUND` của mình (self-claim) hoặc gắn `lostReportId` thuộc người dùng khác.
   - `404 Not Found`: `foundReportId` hoặc `lostReportId` không tồn tại (hoặc `FOUND` đã `CLOSED`/`REMOVED`).
   - `409 Conflict`: `FOUND` không ở `OPEN`/`UNDER_VERIFICATION` (`AWAITING_HANDOVER`/`RESOLVED`), `lostReportId` không ở `OPEN`, hoặc đã có 1 Claim đang hoạt động (`PENDING`/`NEED_MORE_INFO`/`ON_HOLD`/`APPROVED`) trên cùng món `FOUND` (`uq_claims_one_open_per_user_report`).
   - `429 Too Many Requests`: vượt giới hạn tải ảnh `20 ảnh/giờ/user` (`R12`).
3. **Given** Claim đang ở `NEED_MORE_INFO` **When** chính `claimant_id` gọi `POST /api/v1/claims/{claimId}/supplement` kèm `additionalProof` (`10..2000` ký tự) và ảnh bổ sung (tổng tích lũy `existing + new <= 2`, vượt trả `400`) **Then** nối thêm bằng chứng theo định dạng chuẩn `"\n\n--- Bổ sung ({DD/MM/YYYY HH:mm ICT}) ---\n{additionalProof}"` vào `proof_text` (giữ nguyên các câu hỏi cũ trong `audit_logs` cho `qaHistory`), chuyển Claim quay lại `PENDING`, gửi thông báo `CLAIM_SUPPLEMENTED` tới `reviewed_by_id` (hoặc tất cả `MODERATOR` nếu trống) và trả `200 OK` (người khác trả `403`, không tồn tại trả `404`, sai trạng thái trả `409`, vượt hạn ảnh trả `429`).
4. **Given** Claim đang ở `PENDING`, `NEED_MORE_INFO` hoặc `ON_HOLD` **When** chính `claimant_id` gọi `POST /api/v1/claims/{claimId}/withdraw` **Then** khóa `reports FOR UPDATE`, chuyển Claim sang `WITHDRAWN` (`200 OK`); chỉ khi `FOUND.status == UNDER_VERIFICATION` và không còn Claim hoạt động nào khác mới đưa `FOUND` về `OPEN` (**rút một Claim đang `ON_HOLD` giữ nguyên `FOUND` ở `AWAITING_HANDOVER`**). Người khác trả `403`, không tồn tại trả `404`, rút Claim đang `APPROVED` hoặc đã kết thúc trả `409 Conflict`.
5. **Given** ảnh bằng chứng Claim **When** Guest gọi `GET /api/v1/claims/{claimId}/evidence/{imageId}/url` **Then** trả `401 Unauthorized`; Finder hoặc User khác nhận `403 Forbidden`; chỉ `claimant_id` và `MODERATOR` nhận `200 OK` Presigned GET 5 phút kèm `Cache-Control: private, no-store`.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/reports/{foundReportId}/claims` | Nộp Claim kín kèm tối đa 2 ảnh |
| POST | `/api/v1/claims/{claimId}/supplement` | Bổ sung bằng chứng khi `NEED_MORE_INFO` (tích lũy `<= 2` ảnh) |
| POST | `/api/v1/claims/{claimId}/withdraw` | Rút Claim (`PENDING`/`NEED_MORE_INFO`/`ON_HOLD`) |
| GET | `/api/v1/claims/{claimId}` | Chỉ người gửi đăng nhập được xem lại bằng chứng và câu hỏi của mình. Người khác nhận 403, hồ sơ không tồn tại nhận 404 |
| GET | `/api/v1/claims/{claimId}/evidence/{imageId}/url` | Presigned URL 5m `private, no-store` cho ảnh chứng minh |

## Dữ liệu & Luật áp dụng

- **Migration sở hữu:** Bảng `claims` và `claim_evidence_images` kèm `CHECK` bất biến (`(status='ON_HOLD') = (pre_hold_status IS NOT NULL)`, `handover_attempts >= 0`) và 2 partial unique index (`uq_claims_one_approved_per_report`, `uq_claims_one_open_per_user_report`).
- Công bố `IClaimQueryPort` và `IClaimResolutionPort` trong `claims/ports.py`. Tuân thủ `R2`, `R5`, `R7`, `R9`, `R11`, `R12`.

## Giao diện

- Từ tin nhặt hoặc gợi ý khớp, người dùng mở biểu mẫu trên trang chi tiết. Khi nộp xong, trang dùng `/reports/{foundReportId}?claimId=...` để tải lại đúng hồ sơ sau khi làm mới. Chỉ chấp nhận hồ sơ thuộc tin đang xem. Bổ sung khi có câu hỏi và xác nhận trước khi rút. Trang tổng hợp cá nhân thuộc US-17.
- Thông báo nội bộ cho kiểm duyệt viên trỏ tới `/moderation/reports/{foundReportId}`, không chứa nội dung bằng chứng. Ảnh tải lên dùng chung giới hạn và bộ xử lý ảnh của báo cáo, lưu ngoài giao dịch và dọn nếu không ghi được hồ sơ.

- Người nhặt không nhận thông báo hoặc xem ảnh bằng chứng trên tin mình đăng, kể cả khi tài khoản có vai trò kiểm duyệt (AC5, R2).
- `BlindProofClaimModal` (`docs/ux/components.md`): tự chọn `lostReportId`, chip gợi ý theo danh mục, chỉ báo độ chi tiết thời gian thực, xem trước thumbnail ảnh đính kèm, hiển thị lại nội dung đã gửi ở trạng thái `Chờ duyệt`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: từng mã lỗi `400`/`403`/`404`/`409`/`429`, định dạng nối `additionalProof`, tích lũy ảnh `> 2 -> 400`, rút `ON_HOLD` không làm hỏng `AWAITING_HANDOVER`.
- Integration test: partial unique index chặn gửi trùng song song, `CLAIM_SUBMITTED` gửi cho Moderator (không gửi Finder), `CLAIM_SUPPLEMENTED`, ACL ảnh bằng chứng chặn Finder & User khác (`403`), rollback xóa ảnh R2 khi DB lỗi.
- Trình duyệt: nộp, bổ sung và rút Claim mượt trên Mobile `390×844` và Desktop `1280×768`.

## Ngoài phạm vi

- Giới hạn 3 lần gửi/tin + cooldown 15 phút (`429`) được triển khai ở `CR-01` (`US-21`).
