# US-12b: Kéo thả và cảnh báo trùng giờ

| Mục | Giá trị |
|---|---|
| Module | Calendar |
| Ưu tiên | Must (cắt ở bậc 6 nếu trễ) |
| Story point | 2 |
| Sprint | Sprint 2 |
| Người phụ trách | dtc235140044 (Hiếu) |
| Issue | #77 |
| Phụ thuộc | [US-12a](US-12a-event-crud.md); sửa xong lỗi giao diện lịch ở issue #67 |

## Bối cảnh

Đổi giờ một sự kiện hiện phải mở form. US này cho kéo thả, kéo cạnh để đổi độ dài, và báo (không chặn) khi hai sự kiện trùng giờ.

## User story

Là học sinh, tôi muốn kéo thả và kéo giãn sự kiện để đổi giờ nhanh, và được cảnh báo khi trùng giờ.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Lưu khi kéo | Client `GET /api/events/{id}` rồi `PUT` lại **toàn bộ** nội dung với giờ mới (không dựng thân yêu cầu từ dữ liệu của FullCalendar), để không làm mất trường nào. |
| Lỗi | Gọi `info.revert()` và hiện toast lỗi không tự tắt. |
| Đổi giữa cả ngày và có giờ | Thả từ khu cả ngày xuống ô giờ: sự kiện dài 1 giờ. Thả sự kiện có giờ lên khu cả ngày: cả ngày đúng một ngày, theo quy ước "ngày trôi nổi" của [US-11](US-11-calendar-views.md). |
| Chế độ Tháng | Kéo sang ngày khác giữ nguyên giờ. |
| Định nghĩa trùng giờ | Hàm thuần ở Domain: hai sự kiện **có giờ** trùng khi `a.Start < b.End` và `b.Start < a.End`. Chạm mép (kết thúc 9:00, bắt đầu 9:00) không phải trùng. Sự kiện cả ngày không tham gia. |
| Nơi tính | Server tính `overlaps` cho các sự kiện trong khoảng đang trả (`GET /api/calendar/events`). Trùng với sự kiện nằm hoàn toàn ngoài khoảng đó không được tính. |
| Cảnh báo | Sự kiện trùng có viền màu cảnh báo và biểu tượng `exclamation-triangle`; xem nhanh ghi "Trùng giờ". Sau khi kéo hoặc lưu form mà sự kiện bị trùng thì thêm toast "Đã lưu, có trùng giờ". Không bao giờ chặn. |

## Tiêu chí chấp nhận (AC)

1. **Given** chế độ Tuần hoặc Ngày **When** kéo sự kiện sang giờ hoặc ngày khác **Then** lưu ngay không tải lại trang; F5 thấy giờ mới.
2. **Given** kéo cạnh dưới **Then** độ dài đổi và được lưu.
3. **Given** chế độ Tháng **When** kéo sang ngày khác **Then** ngày đổi, giờ giữ nguyên; sự kiện cả ngày không lệch ngày.
4. **Given** thả giữa khu cả ngày và ô giờ **Then** chuyển đúng theo bảng quyết định.
5. **Given** lưu thất bại (mất mạng, `404` vì đã xóa ở tab khác) **Then** sự kiện về chỗ cũ và có thông báo; không hiện thông báo kỹ thuật tiếng Anh.
6. **Given** hai sự kiện 08:00 đến 09:00 và 08:30 đến 10:00 **Then** cả hai có `overlaps = true` và dấu hiệu trùng; 09:00 đến 10:00 cạnh 08:00 đến 09:00 thì không; sự kiện cả ngày không bị đánh dấu.
7. **Given** kéo sự kiện hết trùng **Then** dấu cảnh báo của cả hai biến mất.
8. **Given** sự kiện giữ nguyên môn và ghi chú **When** kéo **Then** môn và ghi chú không đổi.
9. **Given** laptop dùng chuột **Then** kéo, thả, kéo cạnh hoạt động; vẫn sửa được bằng form (bàn phím).

## API

Không đổi đường dẫn. `PUT /api/events/{id}` đã có; trường `overlaps` đã có trong `EventOccurrence`, nay có giá trị thật theo định nghĩa trên.

## Dữ liệu

Không đổi. **Không có migration.**

## Giao diện

[components.md](../ux/components.md), mục "Lịch (FullCalendar)". Bật `editable`, xử lý `eventDrop` và `eventResize` trong file riêng `wwwroot/calendar/event-drag.js`.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): hàm trùng giờ (lồng nhau, giao một phần, chạm mép, cả ngày, ba sự kiện).
- Integration test: `GET /api/calendar/events` trả `overlaps` đúng (AC 6); hai không gian: sự kiện của A không làm sự kiện của B bị đánh dấu.
- Kiểm tay trên trình duyệt: AC 1 đến 5, 7 đến 9 ở Chrome và một trình duyệt khác; tắt mạng để thử hoàn lại.

## Ngoài phạm vi

- Lặp hàng tuần (US-14), chặn trùng giờ, gợi ý giờ trống, hoàn tác sau khi kéo, kéo thả trên điện thoại.
