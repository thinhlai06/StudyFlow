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

Là sinh viên đã đăng tin báo mất (hoặc người nhặt muốn xem tin báo mất phù hợp), tôi muốn xem danh sách gợi ý khớp xếp hạng cao nhất kèm lý do dễ hiểu, thước đo 10 vạch làm tròn và nút gửi xác minh hoặc ẩn gợi ý sai để tìm lại đồ nhanh hơn.

## Tiêu chí chấp nhận (AC)

1. **Given** chủ tin `LOST` (hoặc chủ tin `FOUND`) gọi `GET /api/v1/reports/{reportId}/matches` **When** có ứng viên `>= 0.55` chưa bị ẩn **Then** trả `200 OK` (`MatchListResponse` có `threshold`, `scorerVersion` và tối đa 10 mục sắp theo `total_score DESC`), kèm `confidenceTier` liên tục (`HIGH >= 0.80`, `MEDIUM [0.65, 0.80)`, `POSSIBLE [0.55, 0.65)`), `2–4` lý do công khai (`publicReasons`), `studentBreakdown` làm tròn tất định **`ROUND_HALF_UP`** đến bậc 10% (`0, 10, ..., 100`, VD `0.65 -> 70`) và **`moderatorBreakdown = null`**. *(Với chủ tin `FOUND`, `candidateReport` chỉ trả `PublicReportCard` không có `privateProofNote`.)*
2. **Given** `MODERATOR` gọi `GET /api/v1/reports/{reportId}/matches` **When** phản hồi trả về **Then** điền đầy đủ `moderatorBreakdown` (điểm thực `textScore`, `imageScore`, `contextScore`, `totalScore`); Guest nhận `401`, người dùng không phải chủ tin và không phải Moderator nhận `403 Forbidden`, báo cáo không tồn tại nhận `404 Not Found`.
3. **Given** một trong hai tin không có ảnh (`usedImageWeight=false`) **When** hiển thị thẻ gợi ý **Then** hiện dòng giải thích trung thực *"Tự động điều chỉnh trọng số 70% Văn bản / 30% Ngữ cảnh do chưa có ảnh đối chiếu"* và thước đo ảnh ghi `"Chưa có ảnh"`.
4. **Given** chính chủ tin `LOST` (`lost_report.reporter_id`) bấm *"Không phải đồ của tôi"* **When** gọi `POST /api/v1/matches/{matchId}/dismiss` **Then** đánh dấu `is_dismissed_by_loser = true` và trả `204 No Content` (idempotent nếu gọi lại); Finder hoặc người khác gọi nhận `403 Forbidden`, không tồn tại nhận `404 Not Found`.
5. **Given** chủ tin `LOST` bấm *"Đây là đồ của tôi — Gửi xác minh"* **When** mở luồng nộp Claim **Then** truyền sẵn `foundReportId` và tự động liên kết `lostReportId` tương ứng.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/reports/{reportId}/matches` | Lấy danh sách gợi ý khớp có giải thích |
| POST | `/api/v1/matches/{matchId}/dismiss` | Ẩn gợi ý không khớp (chỉ chủ tin `LOST`) |
| GET | `/api/v1/me/reports` | Lấy các trang tin của chủ phiên để chọn tin mất đang mở hoặc tin nhặt đang mở, đang xác minh |

Đọc gợi ý không tính lại. Chỉ hiển thị cặp còn hiệu lực, chưa ẩn ở cả hai chiều và có hai tin còn nhận đối chiếu. Nếu tin nguồn ngừng nhận gợi ý, danh sách rỗng. Khi bằng điểm, xếp theo mã cặp tăng dần.

Thông báo mở `/matches?reportId=...`. Nếu tin không còn trong bộ chọn, báo rõ và cho chọn lại. Nút xác minh mở bước chuẩn bị trên trang tin nhặt với `foundReportId` và `lostReportId`. US-12 tiếp nhận hai mã này để kiểm tra quyền và nộp bằng chứng khi người dùng xác nhận.

## Dữ liệu & Luật áp dụng

- Bảng `match_candidates`. Tuân thủ `R3`, `R8`, `R11`.

## Giao diện

- Màn hình `/matches` theo `docs/ux/ui-ux-spec.md` mục 4.3: bộ chọn tin `LOST` (khi sinh viên có nhiều tin báo mất đang mở) + nút `"Tính lại gợi ý"`, thanh tab phân đoạn tách riêng dưới topbar trên Mobile `375px–390px` (không đè logo), `TenTickMatchMeter` chia 10 vạch, ảnh `FOUND` nhạy cảm vẫn giữ lớp phủ `Đã che mờ`, đủ trạng thái rỗng.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: hàm làm tròn `ROUND_HALF_UP` bậc 10% (`0.65 -> 70`, `0.74 -> 70`, `0.75 -> 80`), ranh giới liên tục `0.649/0.65/0.799/0.80`, chiếu DTO theo vai trò `USER` vs `MODERATOR`.
- Integration test: kiểm đủ `401`/`403`/`404`, `USER` (cả `LOST` & `FOUND` owner) không nhận `moderatorBreakdown`, `dismiss` chặn Finder (`403`) và ẩn bền vững sau F5.
- Trình duyệt: kiểm tra `390×844` và `1280×768` với 3 mức tier và trường hợp thiếu ảnh.

## Ngoài phạm vi

- Không tự động gửi Claim thay người dùng.
