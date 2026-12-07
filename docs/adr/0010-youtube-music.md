# ADR-0010: Nhạc nền bằng YouTube IFrame Player, dán link

- Trạng thái: Đề xuất (chờ trả lời OQ4 trước US-33)
- Ngày: 2026-12-07
- Người quyết định: Dũng (chủ module Music), Thịnh (SM duyệt)

## Bối cảnh

Học sinh muốn nghe nhạc ngay trong trang Tập trung mà không mở YouTube riêng (US-32, US-33, Should). Cần dùng nội dung YouTube đúng điều khoản. Câu hỏi mở **OQ4**: điều khoản YouTube có cho phép trình phát thu nhỏ không; nếu không thì cắt US-32 và US-33, làm US-35.

Nguồn đã đọc ngày 2026-12-07 (các trang của Google, có thể đổi; cần đọc lại bản gốc trước khi làm US-33):
- [Required Minimum Functionality](https://developers.google.com/youtube/terms/required-minimum-functionality)
- [Developer Policies](https://developers.google.com/youtube/terms/developer-policies)
- [IFrame Player API](https://developers.google.com/youtube/iframe_api_reference)
- [Quota cost](https://developers.google.com/youtube/v3/determine_quota_cost)

Điểm chính từ các trang đó:

| Chủ đề | Nội dung |
|---|---|
| Kích thước | Viewport tối thiểu 200x200 px; player có điều khiển phải đủ lớn để hiện đủ điều khiển; khuyến nghị 16:9 từ 480x270 |
| Che phủ | Không đặt overlay, khung hay phần tử hình ảnh nào đè lên player, kể cả điều khiển |
| Chạy nền | Tóm tắt Developer Policies nêu cấm tính năng phát âm thanh hoặc video từ player nền; cũng cấm tách riêng thành phần âm thanh hoặc video |
| Tự phát | Không được tự phát trước khi player hiện thấy hơn một nửa; không quá một player tự phát cùng lúc; trình duyệt có thể chặn tự phát |
| oEmbed | Các trang trên không nhắc oEmbed. Thử gọi oEmbed không cần khóa vẫn trả JSON có tiêu đề, nhưng điều khoản **chưa nói rõ** có cho phép dùng hay không |
| Quota tìm kiếm | `search.list` mặc định 100 lượt mỗi ngày cho cả dự án |

## Quyết định

1. Dùng **YouTube IFrame Player API** (không cần khóa API). Người dùng dán link video hoặc playlist; server tách ID bằng regex trong Domain và tự dựng URL, **không tải URL do người dùng gửi** (R10).
2. **Không làm tìm kiếm trong ứng dụng** vì quota 100 lượt mỗi ngày cho cả dự án.
3. **Player luôn hiển thị**, đủ lớn (tối thiểu 200x200, nên 480x270), **không che, không ẩn, không phát nền**; không đặt nút hay lớp phủ đè lên player. Nút điều khiển riêng của ứng dụng nằm **bên ngoài** vùng player.
4. Người dùng bấm phát; ứng dụng không tự phát. Tự tạm dừng khi vào giờ nghỉ là tùy chọn; phát lại ở giờ học chỉ khi trình duyệt cho phép.
5. Player chỉ ở trang Tập trung vì ứng dụng MVC tải lại trang khi điều hướng.
6. Tiêu đề video lấy qua oEmbed từ tên miền cố định của YouTube, có timeout; nếu không lấy được thì cho người dùng đặt tên. Nếu OQ4 xác định oEmbed không được phép thì bỏ bước này.
7. Chỉ lưu `VideoId` hoặc `PlaylistId`, tiêu đề, thumbnail do ứng dụng dựng từ ID. Không lưu hay tải về nội dung âm thanh hoặc video.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| IFrame Player, dán link (chọn) | Không cần khóa API, đúng cách YouTube cho nhúng | Phải giữ player hiển thị; trình duyệt chặn tự phát |
| Tìm kiếm bằng YouTube Data API | Tiện cho người dùng | Quota 100 lượt mỗi ngày cho cả dự án |
| Tải hoặc phát âm thanh riêng | Phát nền được | Vi phạm điều khoản (tách âm thanh, tải nội dung) |
| Nhạc nền tự lưu (file) | Không phụ thuộc YouTube | Bản quyền; không ghi file ra đĩa trên Render |
| Không có nhạc (US-35, bậc cắt 3) | Không rủi ro điều khoản | Mất tính năng giữ tập trung |

## Hệ quả

- Tốt: không cần khóa; chi phí bằng 0.
- Đánh đổi: player chiếm chỗ trên trang Tập trung và không chạy nền khi sang trang khác.
- Việc phải làm trước US-33: Dũng đọc lại bản gốc các trang trên, trả lời OQ4 bằng văn bản ở issue, rồi cập nhật ADR này sang "Đã chấp nhận" (hoặc thay bằng ADR mới).
- **Mâu thuẫn trong AC của US-33** cần Hiếu (PO) và Dũng chốt: AC vừa cho "tự tạm dừng khi vào giờ nghỉ và phát lại khi bắt đầu học", vừa nói "việc phát nhạc luôn do người dùng bấm" (trình duyệt chặn tự phát). Đề xuất: tự tạm dừng được; **phát lại cần người dùng bấm** (có nút nổi bật khi vào giờ học).
- Rủi ro: điều khoản đổi. Bậc cắt 3 trong kế hoạch: bỏ trình phát hoặc thay bằng US-35.

## Phương án dự phòng

Cắt US-32 và US-33, làm US-35 (theo kế hoạch cắt giảm).
