# Hướng dẫn icon

Chỉ dùng **Bootstrap Icons**, **cấm emoji** (xem [ADR-0007](../adr/0007-bootstrap-icons-no-emoji.md)). CI quét emoji trong `src/` và `docs/ux/`. Token màu: [design-tokens.md](design-tokens.md).

## Cách dùng

- Chèn icon bằng **icon TagHelper** của dự án (tạo ở S0-12; tên thẻ chốt ở đó, ví dụ `<sf-icon name="calendar3" />`). Không viết `<i class="bi ...">` rải rác và không dán SVG tự vẽ.
- Thư viện nằm trong `wwwroot` (vendored, quản lý bằng LibMan), không tải từ CDN.
- Chọn icon theo **bảng dưới đây** để mọi module nhất quán. Cần icon chưa có trong bảng: chọn tên từ Bootstrap Icons, thêm một dòng vào bảng trong cùng PR.

## Quy tắc

| Mục | Quy tắc |
|---|---|
| Kích thước | 16px trong chữ và badge; 20px trong menu và nút; 24px cho nút icon đơn; 32px trở lên chỉ cho trạng thái trống và khối nhấn mạnh |
| Màu | Mặc định `currentColor`, kế thừa màu chữ. Không đặt màu riêng cho icon trừ icon trạng thái (thành công, cảnh báo, lỗi) và streak |
| Kiểu | Dùng bản **outline** (không có hậu tố `-fill`) cho điều hướng và nút; bản `-fill` chỉ để biểu thị đang bật (ví dụ ngôi sao đã chọn, nút phát) |
| Trang trí | Icon đi kèm chữ: `aria-hidden="true"` |
| Chỉ có icon (nút không chữ) | Bắt buộc có `aria-label` bằng tiếng Việt và `title` (tooltip). Vùng chạm tối thiểu 44x44px |
| Khoảng cách | Icon và chữ cách nhau 8px (`gap-2`) |
| Không dùng icon làm tín hiệu duy nhất | Trạng thái quá hạn, lỗi phải có chữ kèm theo |

## Điều hướng chính (sidebar và thanh tab đáy)

Tám mục ở sidebar (từ `lg`). Thanh tab đáy trên điện thoại dùng 5 mục đầu tiên có trong bảng: Hôm nay, Lịch, Việc, Thẻ, Tập trung; icon 20px trong viên thuốc 48x28px.


| Mục | Tên hiển thị | Icon Bootstrap Icons |
|---|---|---|
| Hôm nay | Hôm nay | `house` |
| Lịch | Lịch | `calendar3` |
| Plan | Plan | `flag` |
| Việc | Việc | `check2-square` |
| Thẻ | Thẻ | `card-text` |
| Tập trung | Tập trung | `stopwatch` |
| Môn học | Môn học | `journal-text` |
| Cài đặt | Cài đặt | `gear` |

## Hành động chung

| Hành động | Icon | Ghi chú |
|---|---|---|
| Thêm | `plus-lg` | Nút "Thêm ..." luôn có chữ kèm |
| Sửa | `pencil` | |
| Xóa | `trash3` | Luôn qua hộp xác nhận |
| Đóng | `x-lg` | Nút đóng modal, toast |
| Lưu, xong | `check-lg` | |
| Quay lại | `chevron-left` | |
| Trước, sau (lịch, phân trang) | `chevron-left`, `chevron-right` | |
| Thêm tùy chọn | `three-dots` | Menu thao tác của một dòng |
| Tìm kiếm | `search` | |
| Tải về, sao lưu | `download` | |
| Khôi phục, tải lên | `upload` | |
| Làm mới, thử lại | `arrow-repeat` | |
| Thông tin | `info-circle` | |
| Cảnh báo | `exclamation-triangle` | |
| Lỗi | `x-circle` | |
| Thành công | `check-circle` | |
| Sáng, tối | `sun`, `moon-stars` | US-09 |

## Theo tính năng

| Tính năng | Icon | Ghi chú |
|---|---|---|
| Streak | `fire` | Màu cam của streak, kèm số ngày bằng chữ |
| Mục tiêu phút học | `bullseye` | |
| Pomodoro, đồng hồ | `stopwatch` | |
| Phát, tạm dừng, bỏ qua | `play-fill`, `pause-fill`, `skip-end-fill` | Dạng `-fill` vì là điều khiển trạng thái |
| Đặt lại | `arrow-counterclockwise` | |
| Nhắc nhở | `bell` | US-31 |
| Việc quá hạn | `exclamation-circle` | Kèm nhãn chữ "Quá hạn" |
| Hạn việc | `clock` | |
| Ưu tiên | `flag` (cao: có màu) | Kèm chữ Cao, Vừa, Thấp |
| Bộ thẻ | `collection` | |
| Thẻ ghi nhớ | `card-text` | |
| Hiện đáp án | `eye` | |
| Nhạc | `music-note-beamed` | |
| Lặp lịch hàng tuần | `repeat` | |
| Đính kèm môn | `bookmark` | Chấm màu môn thay cho icon khi có màu |
| Sao lưu và khôi phục | `download`, `upload` | |
| Xóa toàn bộ dữ liệu | `trash3` | Màu lỗi, có xác nhận gõ chữ |
| Logo ứng dụng | `book` | Trong ô vuông bo 9px nền primary, icon màu `--sf-on-primary` |
| Ô icon của thẻ chỉ số | `stopwatch`, `fire`, `check2-square`, `card-text` | Ô 36px bo 10px, nền nhẹ và icon màu nét của trạng thái ([components.md](components.md)) |
| Ô icon của bộ thẻ | `card-text` | Ô 44px nền `--sf-primary-tint`, icon `--sf-primary` |
| Dấu tick của việc xong | `check-lg` | Nét dày 3px, trong ô 24px |
| Ngày tháng trước, sau | `chevron-left`, `chevron-right` | Nút vuông 40px đến 44px |

## Trạng thái trống

Dùng icon 32 đến 48px màu `--sf-muted`, một dòng tiêu đề, một dòng gợi ý và một nút hành động. Ví dụ: Việc trống `check2-square`; Thẻ trống `collection`; Lịch trống `calendar3`; Nhạc trống `music-note-beamed`.
