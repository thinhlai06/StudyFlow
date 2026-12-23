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

1. **Given** tài khoản `MODERATOR` gọi `GET /api/v1/moderation/queue?tab=PENDING_REVIEW` **When** có nhiều tin `FOUND` đang chờ **Then** hàng đợi **nhóm theo món đồ `FOUND`** (không dàn phẳng từng Claim), sắp ưu tiên nhóm nhạy cảm và thời gian chờ lâu nhất (gắn cờ `isOverdue=true` khi `>24h` chờ duyệt hoặc `>72h` chờ bàn giao); `USER` gọi trả `403`.
2. **Given** `MODERATOR` mở `GET /api/v1/moderation/reports/{foundReportId}` **When** tải hồ sơ 2 cột **Then** trả đầy đủ thông tin gốc (`secretVerificationNote`, `deskLockerDetail`, danh sách ảnh gốc `orig.webp`) và toàn bộ Claim cạnh tranh kèm `claimantPastRejections`, `linkedLostCreatedBeforeFound`, `linkedMatchBreakdown` (điểm thực), **`poachingAlert`** (nếu có tin `LOST` khớp cao của người khác nhưng Claimant không phải chủ tin `LOST` đó), và **tuyệt đối không trả `handoverCode`** (`R6`).
3. **Given** `MODERATOR` gọi `POST /api/v1/moderation/claims/{claimId}/request-info` hoặc `/reject` kèm lý do `>= 10` ký tự **When** Claim đang mở **Then** cập nhật trạng thái (`NEED_MORE_INFO` hoặc `REJECTED`), ghi 1 dòng bất biến vào `audit_logs`, gửi thông báo In-App cho Claimant; nếu từ chối Claim mở cuối cùng thì đưa `FOUND` về `OPEN`.
4. **Given** `MODERATOR` mở Nhật ký kiểm toán `GET /api/v1/moderation/reports/{id}/audit-logs` **When** xem lịch sử **Then** hiển thị đầy đủ các sự kiện theo thứ tự thời gian giảm dần với giờ chính xác `HH:mm · DD/MM/YYYY` và **100% tiếng Việt tự nhiên (0 tên enum kỹ thuật)**.
5. **Given** `MODERATOR` mở Lightbox so sánh song song (nút hoặc phím `Z`) **When** đối chiếu ảnh gốc và ảnh chứng minh **Then** hiển thị 2 khung tràn viền 50/50 có zoom `1x / 1.6x / 2.2x` đánh dấu nút đang chọn và ghim ghi chú bí mật dưới chân khung.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/moderation/queue` | Hàng đợi nhóm theo món `FOUND` |
| GET | `/api/v1/moderation/reports/{foundReportId}` | Hồ sơ đối chiếu 2 cột (không chứa `handoverCode`) |
| POST | `/api/v1/moderation/claims/{claimId}/request-info` | Hỏi thêm bằng chứng + Audit Log |
| POST | `/api/v1/moderation/claims/{claimId}/reject` | Từ chối Claim + Audit Log |
| GET | `/api/v1/moderation/reports/{reportId}/audit-logs` | Lịch sử kiểm toán của hồ sơ |

## Dữ liệu & Luật áp dụng

- Đọc `reports`, `claims`, `match_candidates`, `audit_logs` qua các port công khai (Tầng 4 DAG).
- Tuân thủ `R1`, `R2`, `R3`, `R5`, `R6`, `R11`.

## Giao diện

- Màn hình chuẩn **Ký Gửi Khuôn Viên** (`docs/ux/ui-ux-spec.md` mục 4.4): thanh tiêu đề 1 hàng gọn ở `1280px`, pill Claim cạnh tranh tự xuống dòng có chấm xanh ở Claim chưa xem, hộp thoại cảnh báo khi bấm duyệt mà chưa xem hết Claim khác, hộp thoại `Yêu cầu bổ sung` nhắc không tiết lộ đặc điểm bí mật, thanh công cụ xếp dọc sạch trên `<768px`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: tính cờ `poachingAlert`, sắp ưu tiên SLA `isOverdue`, chặn từ chối khi lý do `< 10` ký tự.
- Integration test: `USER` gọi mọi endpoint `/moderation/*` bị `403`, response không có `handoverCode`, `audit_logs` được ghi nguyên tử cùng giao dịch.
- Trình duyệt: kiểm tra `1280×768` và `1366×820` không tràn ngang, Lightbox phím `Z`/`Esc`, Audit Dialog có backdrop mờ.

## Ngoài phạm vi

- Thao tác phê duyệt (`approve`) thuộc `US-14`; `revoke` và `remove` thuộc `US-16`.
