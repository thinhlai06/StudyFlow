# US-13: Bàn làm việc Kiểm duyệt viên 2 Cột, Lightbox So sánh & Nhật ký Kiểm toán

| Mục | Giá trị |
|---|---|
| Module | `moderation` |
| Ưu tiên | Must |
| Story point | 5 |
| Sprint | Sprint 2 |
| Phụ trách | Dũng |
| Phụ thuộc | `US-07`, `US-10`, `US-11`, `US-12` |

## Bối cảnh

Kiểm duyệt viên cần xử lý chính xác nhiều Claim cạnh tranh cho cùng một món đồ trên laptop (`1280px+`) mà không phải chuyển tab liên tục, không duyệt nhầm khi còn Claim tốt hơn chưa xem, và phát hiện ngay kẻ gian sao chép thông tin từ tin `LOST` công khai.

## User story

Là kiểm duyệt viên, tôi muốn mở bàn làm việc đối chiếu 2 cột nhóm theo món đồ `FOUND` để xem ảnh gốc chưa làm mờ, ghi chú bí mật, tất cả Claim cạnh tranh, so sánh ảnh song song và ghi nhật ký minh bạch mọi quyết định hỏi thêm hoặc từ chối.

## Tiêu chí chấp nhận (AC)

1. **Given** tài khoản `MODERATOR` gọi `GET /api/v1/moderation/queue?tab=...` **When** chọn một trong 4 tab loại trừ lẫn nhau **Then** hàng đợi **nhóm theo món đồ `FOUND`** theo đúng bộ lọc chuẩn (`USER` trả `403`, Guest trả `401`):
   - `PENDING_REVIEW`: `FOUND.status == UNDER_VERIFICATION` và có `>= 1` Claim `PENDING` (sắp ưu tiên `isSensitiveCategory DESC, oldestWaitingAt ASC`; `isOverdue = true` nếu Claim `PENDING` lâu nhất `> 24h`).
   - `NEED_MORE_INFO`: `FOUND.status == UNDER_VERIFICATION`, `0` Claim `PENDING` và `>= 1` Claim `NEED_MORE_INFO` (`isOverdue = true` nếu `> 48h` chờ sinh viên bổ sung).
   - `AWAITING_HANDOVER`: `FOUND.status == AWAITING_HANDOVER` (kèm `handoverExpiresAt`, `approvedClaimantName`; `isOverdue = true` nếu `now_utc > handoverExpiresAt`, tức `> 72h`).
   - `COMPLETED`: `FOUND.status IN ('RESOLVED', 'CLOSED', 'REMOVED')` từng có Claim/kiểm duyệt (`oldestWaitingAt = null`, `isOverdue = false`, sắp `updated_at DESC`).
2. **Given** `MODERATOR` mở `GET /api/v1/moderation/reports/{foundReportId}` **When** tải hồ sơ 2 cột **Then** phản hồi gắn HTTP header `Cache-Control: private, no-store`, trả đầy đủ hồ sơ gốc (`secretVerificationNote`, `deskLockerDetail`, `maskedIdentifier`, `auditLogCount`, ảnh gốc kèm `origUrl` Presigned GET 5 phút) và toàn bộ Claim cạnh tranh kèm `claimantPastRejections` (đếm `status IN ('REJECTED', 'REVOKED')`), `qaHistory`, `linkedLostTitle`, `linkedLostPrivateProofNote`, `linkedLostCreatedBeforeFound`, `linkedMatchBreakdown` (điểm thực), ảnh chứng minh kèm `presignedUrl` 5 phút, **`poachingAlert`** có cấu trúc (kích hoạt khi tồn tại `match_candidates` trên `found_report_id` đạt `confidence_tier == 'HIGH'` với một tin `LOST` đang `OPEN` có `lost.reporter_id != claim.claimant_id`), và **tuyệt đối không trả `handoverCode`** (`R6`).
3. **Given** `MODERATOR` gọi `POST /api/v1/moderation/claims/{claimId}/request-info` hoặc `/reject` kèm `reason` (`10..1000` ký tự; ngắn hơn trả `400`) **When** kiểm tra trạng thái nguồn **Then**:
   - `request-info` **chỉ hợp lệ khi Claim đang `PENDING`** (chuyển sang `NEED_MORE_INFO`, gửi `CLAIM_NEED_MORE_INFO`, ghi `audit_logs` `REQUEST_MORE_INFO`); mọi trạng thái khác (`NEED_MORE_INFO`, `ON_HOLD`, `APPROVED`...) trả **`409 Conflict`**.
   - `reject` **chỉ hợp lệ khi Claim đang `PENDING` hoặc `NEED_MORE_INFO`** (chuyển sang `REJECTED`, gửi `CLAIM_REJECTED`, ghi `audit_logs` `REJECT_CLAIM`, và đưa `FOUND` về `OPEN` nếu không còn Claim hoạt động nào khác); mọi trạng thái khác (`ON_HOLD`, `APPROVED`...) trả **`409 Conflict`**.
   - Không tồn tại trả `404`, Guest trả `401`, `USER` trả `403`.
4. **Given** `MODERATOR` mở Nhật ký kiểm toán `GET /api/v1/moderation/reports/{reportId}/audit-logs` **When** truy vấn theo `audit_logs.report_id = :reportId` (mọi sự kiện kiểm duyệt trên `REPORT` và `CLAIM` đều ghi `report_id`) **Then** trả đầy đủ các sự kiện sắp `created_at DESC` kèm `action` chuẩn (`AuditAction`), `entityType`, `entityId`, `targetSummary` (tên Claimant/mã hồ sơ), hiển thị giờ `HH:mm · DD/MM/YYYY` và **100% tiếng Việt tự nhiên (0 tên enum kỹ thuật theo `ui-ux-spec.md` §5.2)**.
5. **Given** `MODERATOR` mở Lightbox so sánh song song (nút hoặc phím `Z`) **When** đối chiếu ảnh gốc và ảnh chứng minh **Then** hiển thị 2 khung tràn viền 50/50 có zoom `1x / 1.6x / 2.2x` đánh dấu nút đang chọn và ghim ghi chú bí mật dưới chân khung.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/moderation/queue` | Hàng đợi 4 tab loại trừ nhóm theo món `FOUND` |
| GET | `/api/v1/moderation/reports/{foundReportId}` | Hồ sơ đối chiếu 2 cột (`Cache-Control: private, no-store`, không `handoverCode`) |
| POST | `/api/v1/moderation/claims/{claimId}/request-info` | Hỏi thêm bằng chứng (`PENDING -> NEED_MORE_INFO`) + Audit Log |
| POST | `/api/v1/moderation/claims/{claimId}/reject` | Từ chối Claim (`PENDING\|NEED_MORE_INFO -> REJECTED`) + Audit Log |
| GET | `/api/v1/moderation/reports/{reportId}/audit-logs` | Lịch sử kiểm toán trọn hồ sơ (gồm cả sự kiện Claim) |

## Dữ liệu & Luật áp dụng

- Tính thời gian chờ từ lần vào trạng thái hiện tại (`claims.updated_at`). Hồ sơ vừa bổ sung bắt đầu lượt chờ duyệt mới. Đúng 24 giờ, 48 giờ hoặc đúng hạn bàn giao vẫn chưa quá hạn. Xếp các tin chờ bổ sung theo thời điểm chờ tăng dần, tin chờ bàn giao theo hạn tăng dần, dùng mã định danh để ổn định phân trang.
- Theo R2, kiểm duyệt viên là người nhặt hoặc người nộp yêu cầu của cùng tin không xét hồ sơ đó. Ẩn tin khỏi hàng đợi của họ và trả 403 cho hồ sơ, nhật ký và thao tác xét. Người nộp yêu cầu không được cấp ảnh gốc đang che mờ qua API của US-07 dù có vai trò kiểm duyệt viên. Người nhặt vẫn có quyền xem ảnh gốc của mình. Các kiểm duyệt viên khác vẫn xử lý bình thường.
- Cảnh báo dựa trên các cặp còn hiệu lực, kể cả cặp đã ẩn khỏi danh sách gợi ý cá nhân. Chọn tin mất khớp cao nhất của người khác còn mở. Điểm và thông tin liên kết chỉ trả về bàn làm việc.
- Lịch sử được dựng từ mốc độ dài văn bản ghi trong nhật ký mỗi lần hỏi và phần bổ sung đóng dấu giờ Việt Nam của US-12. Thông báo yêu cầu bổ sung và từ chối dẫn về `/reports/{foundReportId}?claimId={claimId}`. Nội dung lý do chỉ nằm trong hồ sơ và nhật ký, không đưa lên thông báo.

- `moderation/presentation/router.py` (Tầng 4 DAG) sở hữu toàn bộ route `/api/v1/moderation/*`, gọi `reports.ports`, `claims.ports`, `matching.ports`, `platform.ports.IAuditLogReader`.
- Tuân thủ `R1`, `R2`, `R3`, `R5`, `R6`, `R11`.

## Giao diện

- Màn hình chuẩn **Ký Gửi Khuôn Viên** (`docs/ux/ui-ux-spec.md` mục 4.4): thanh tiêu đề 1 hàng gọn ở `1280px`, pill Claim cạnh tranh tự xuống dòng có chấm xanh theo dõi phía client cho Claim chưa mở xem, hộp thoại cảnh báo khi bấm duyệt mà chưa xem hết Claim khác, hộp thoại `Yêu cầu bổ sung` nhắc không tiết lộ đặc điểm bí mật, thanh công cụ xếp dọc sạch trên `<768px`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: bộ lọc 4 tab loại trừ nhau, `poachingAlert` có cấu trúc, `claimantPastRejections`, chặn `request-info` trên `NEED_MORE_INFO`/`ON_HOLD` (`409`), chặn `reject` trên `ON_HOLD`/`APPROVED` (`409`), chặn lý do `< 10` ký tự (`400`).
- Integration test: Guest (`401`) và `USER` (`403`) bị chặn trên mọi endpoint `/moderation/*`, response không có `handoverCode`, header `Cache-Control: private, no-store`, `audit_logs` theo `report_id` trả đủ cả sự kiện Claim & Report.
- Trình duyệt: kiểm tra `1280×768` và `1366×820` không tràn ngang, Lightbox phím `Z`/`Esc`, Audit Dialog có backdrop mờ và 0 enum kỹ thuật.

## Ngoài phạm vi

- Thao tác phê duyệt (`approve`) thuộc `US-14`; `revoke` và `remove` thuộc `US-16`.
