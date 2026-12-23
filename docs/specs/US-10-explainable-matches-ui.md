# US-10: Gợi ý Khớp Giải thích theo Bậc 10% & Nút Gửi Xác minh Nhanh

| Mục | Giá trị |
|---|---|
| Module | `matching` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 2 |
| Phụ trách | Thịnh |
| Phụ thuộc | `US-09`, `US-08` |

## Bối cảnh

Sinh viên cần hiểu *vì sao* hệ thống gợi ý một tin nhặt được có thể là đồ của mình để quyết định có gửi Claim hay bỏ qua, nhưng hệ thống không được trả điểm số lẻ chính xác cho sinh viên để tránh Oracle Attack dò màu/đặc điểm ảnh gốc.

## User story

Là sinh viên đã đăng tin báo mất, tôi muốn xem danh sách gợi ý khớp xếp hạng cao nhất kèm lý do dễ hiểu, thước đo 10 vạch làm tròn và nút gửi xác minh hoặc ẩn gợi ý sai để tìm lại đồ nhanh hơn.

## Tiêu chí chấp nhận (AC)

1. **Given** chủ tin `LOST` gọi `GET /api/v1/reports/{id}/matches` **When** có ứng viên `>= 0.55` chưa bị ẩn **Then** trả tối đa 10 gợi ý sắp theo `total_score DESC`, kèm `confidenceTier` (`HIGH`/`MEDIUM`/`POSSIBLE`), `publicReasons`, `studentBreakdown` làm tròn bậc 10% (`0, 10, ..., 100`) và **`moderatorBreakdown = null`**.
2. **Given** `MODERATOR` gọi cùng endpoint **When** phản hồi trả về **Then** điền đầy đủ `moderatorBreakdown` (điểm thực `textScore`, `imageScore`, `contextScore`, `totalScore`); người dùng không phải chủ tin và không phải Moderator nhận `403 Forbidden`.
3. **Given** một trong hai tin không có ảnh (`usedImageWeight=false`) **When** hiển thị thẻ gợi ý **Then** hiện dòng giải thích trung thực *"Tự động điều chỉnh trọng số 70% Văn bản / 30% Ngữ cảnh do chưa có ảnh đối chiếu"* và thước đo ảnh ghi `"Chưa có ảnh"`.
4. **Given** chủ tin `LOST` bấm *"Không phải đồ của tôi"* **When** gọi `POST /api/v1/matches/{matchId}/dismiss` **Then** đánh dấu `is_dismissed_by_loser = true` (`204 No Content`) và gợi ý biến mất khỏi danh sách.
5. **Given** chủ tin bấm *"Đây là đồ của tôi — Gửi xác minh"* **When** mở luồng nộp Claim **Then** truyền sẵn `foundReportId` và tự động liên kết `lostReportId` tương ứng.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/reports/{reportId}/matches` | Lấy danh sách gợi ý khớp có giải thích |
| POST | `/api/v1/matches/{matchId}/dismiss` | Ẩn gợi ý không khớp |

## Dữ liệu & Luật áp dụng

- Bảng `match_candidates`. Tuân thủ `R3`, `R8`, `R11`.

## Giao diện

- Màn hình `/matches` theo `docs/ux/ui-ux-spec.md` mục 4.3: thanh tab phân đoạn tách riêng dưới topbar trên Mobile `390px` (không đè logo), `TenTickMatchMeter` chia 10 vạch, ảnh `FOUND` nhạy cảm vẫn giữ lớp phủ `Đã che mờ`, đủ trạng thái rỗng.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: hàm làm tròn bậc 10% (`round_to_band`), phân tầng `HIGH/MEDIUM/POSSIBLE`, chiếu DTO theo vai trò `USER` vs `MODERATOR`.
- Integration test: quyền sở hữu (`403` người lạ), `USER` không nhận `moderatorBreakdown`, dismiss ẩn gợi ý bền vững sau F5.
- Trình duyệt: kiểm tra `390×844` và `1280×768` với 3 mức tier và trường hợp thiếu ảnh.

## Ngoài phạm vi

- Không tự động gửi Claim thay người dùng.
