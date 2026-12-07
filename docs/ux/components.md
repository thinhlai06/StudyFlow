# Thành phần giao diện

Các thành phần dùng chung, dựng trên Bootstrap 5 với token ở [design-tokens.md](design-tokens.md) và icon ở [icon-guidelines.md](icon-guidelines.md). Mỗi thành phần ghi: mục đích, cấu tạo (lớp Bootstrap), trạng thái, và module sở hữu. Cần thành phần mới dùng chung: xin chủ Platform; thành phần chỉ một module dùng thì để trong thư mục module (`wwwroot/{module}/`, `Views/{Module}/`).

Quy ước chung: chữ tiếng Việt; vùng chạm tối thiểu 44x44px; thấy được focus (viền 2px `--sf-primary`); mỗi vùng dữ liệu có đủ **ba trạng thái**: đang tải, trống, lỗi.

## Nút

| Loại | Lớp | Dùng cho |
|---|---|---|
| Chính | `btn btn-primary` | Hành động chính của màn hình (một nút chính mỗi vùng) |
| Phụ | `btn btn-outline-primary` | Hành động phụ, ví dụ "Ôn thẻ đến hạn" cạnh "Bắt đầu Pomodoro" |
| Trung tính | `btn btn-outline-secondary` | Hủy, đóng |
| Nguy hiểm | `btn btn-danger` | Xác nhận xóa trong hộp thoại |
| Chữ | `btn btn-link` | Hành động nhẹ trong dòng |
| Chỉ icon | `btn btn-outline-secondary btn-icon` | Có `aria-label` và `title` |

Trạng thái: mặc định, hover, focus, `disabled`, đang xử lý (spinner nhỏ `spinner-border-sm`, nút tạm khóa để tránh bấm đúp, giữ nguyên chiều rộng). Nút chữ luôn là động từ: "Lưu", "Thêm việc", "Xóa môn".

## Thẻ khối (card)

`div.card` nền `--sf-surface`, viền `--sf-border`, bo `--sf-radius-lg`, đệm 20px. Tiêu đề khối là `h2` cỡ 1rem đậm. Không đổ bóng. Dùng cho các widget Hôm nay, khối danh sách, khối cài đặt.

## Ô nhập và biểu mẫu

- Nhãn luôn nằm trên ô, là thẻ `label` gắn đúng `for`. Không dùng placeholder thay nhãn.
- Viền ô `--sf-border-control`, bo `--sf-radius-sm`. Lỗi: viền `--sf-danger`, thông báo ngay dưới ô (`invalid-feedback`), `aria-invalid="true"`, `aria-describedby` trỏ tới thông báo.
- Lỗi từ API (`ProblemDetails.errors`) gắn vào đúng trường theo tên (camelCase); lỗi chung hiện ở `alert alert-danger` đầu biểu mẫu.
- Bắt buộc: ghi "(bắt buộc)" trong nhãn, không chỉ dùng dấu sao.
- Chọn ngày giờ: dùng `input type="datetime-local"`; giá trị gửi API là UTC ISO 8601, hiển thị theo múi giờ người dùng.
- Trên điện thoại, biểu mẫu một cột; nút Lưu nằm cuối, rộng hết cạnh.

## SubjectPicker (module Subjects, dùng chung)

ViewComponent chọn môn, dùng trong form sự kiện, việc, Plan, bộ thẻ, Pomodoro.

- Hiện ô chọn với chấm màu môn trước tên. Lựa chọn đầu: "Không gắn môn".
- Gõ tên rồi Enter khi chưa có môn đó thì **tạo nhanh môn mới** (màu lấy lần lượt từ bảng màu môn), rồi chọn luôn (US-04).
- Trạng thái: đang tải danh sách, danh sách trống (gợi ý "Gõ tên để tạo môn đầu tiên"), lỗi tạo (trùng tên: "Môn này đã có").
- Bàn phím: mũi tên chọn, Enter xác nhận, Esc đóng.

## Hộp thoại xác nhận

Mọi thao tác **xóa** và **ghi đè** đi qua modal Bootstrap (`modal`, `modal-dialog-centered`), không dùng `confirm()` của trình duyệt.

- Tiêu đề nêu việc: "Xóa môn Toán?".
- Nội dung nêu **hệ quả cụ thể**: "12 việc và 3 bộ thẻ sẽ chuyển về Không gắn môn." / "Bộ thẻ này có 240 thẻ sẽ bị xóa." (US-04, US-17, US-21).
- Hai nút: "Hủy" (trung tính, nhận focus mặc định) và nút hành động màu `danger` có chữ rõ ("Xóa môn").
- Thao tác không thể hoàn tác nặng (xóa toàn bộ dữ liệu, US-06): bắt người dùng **gõ chữ xác nhận** trước khi nút bật.
- Esc và bấm nền = Hủy. Focus được giữ trong modal.

## Thông báo nhanh (toast)

Bootstrap `toast`, góc dưới bên phải (điện thoại: sát đáy, rộng hết chiều ngang trừ lề). Dùng cho kết quả thao tác không chặn: "Đã lưu", "Đã xóa việc", lỗi mạng.

- Thành công tự tắt sau 4 giây; **lỗi không tự tắt** cho đến khi người dùng đóng.
- Có `role="status"` (thành công) hoặc `role="alert"` (lỗi). Xóa được hoàn tác (nếu có) kèm nút "Hoàn tác" trong 6 giây.
- Không dùng toast cho lỗi cần quyết định; dùng `alert` trong trang hoặc modal.

## Trạng thái đang tải, trống, lỗi

| Trạng thái | Cách hiển thị |
|---|---|
| Đang tải | Khung xương (skeleton) cùng hình dạng nội dung; nếu dưới 300 ms thì không hiện. Nút đang xử lý có spinner nhỏ |
| Trống | Icon lớn màu `--sf-muted`, một tiêu đề, một dòng gợi ý, một nút hành động. Ví dụ Việc: "Chưa có việc nào" / "Thêm việc đầu tiên để bắt đầu" / [Thêm việc] |
| Lỗi tải | `alert alert-danger` có chữ rõ nguyên nhân, nút "Thử lại" (`arrow-repeat`); không để trang trắng. Lỗi 429: nói rõ "Thao tác quá nhanh, thử lại sau X giây" |
| Lỗi một widget (Hôm nay) | Widget đó **ẩn**, trang vẫn mở; không hiện lỗi kỹ thuật |
| Ngoại tuyến hoặc máy chủ đang thức dậy | Dịch vụ free ngủ sau 15 phút: lần đầu có thể chờ khoảng 1 phút. Hiện "Đang đánh thức máy chủ, vui lòng chờ khoảng 1 phút" thay vì trang trắng |

## Nhãn hạn việc và độ ưu tiên

Badge dạng viên thuốc (`badge rounded-pill`) **luôn có chữ**, màu theo trạng thái:

| Tình huống | Chữ | Màu |
|---|---|---|
| Quá hạn | "Quá hạn" | danger |
| Còn dưới 48 giờ | "Sắp đến" | warning |
| Bình thường | Không nhãn, hiện ngày giờ hạn | |
| Ưu tiên | "Cao", "Vừa", "Thấp" | Cao: danger; Vừa: primary tint; Thấp: surface-alt |

## Vòng mục tiêu (GoalRing, Platform)

SVG tròn đường kính 120px, nét 10px: vòng nền `--sf-border`, vòng tiến độ `--sf-primary`, bo đầu nét. Giữa vòng ghi số phút đã học to, dưới là "/ 60 phút". Có `role="img"` và `aria-label` đầy đủ ("42 trên 60 phút"). Đạt mục tiêu: vòng đổi sang `--sf-success` kèm chữ "Đạt mục tiêu".

## Streak (StreakBadge, Focus)

Icon `fire` màu cam trong vòng tròn nền cảnh báo nhạt, số ngày lớn ("12 ngày"), dòng phụ "Dài nhất: 21 ngày". Chưa đủ ngưỡng hôm nay: dòng "Còn X phút để giữ chuỗi" (màu cảnh báo, có chữ). Streak 0: "Bắt đầu chuỗi mới hôm nay".

## Bộ thẻ và thẻ (Cards)

- **Dòng bộ thẻ:** tên, môn (chấm màu), ba số "Mới / Đang học / Đến hạn" có nhãn chữ, nút "Ôn" (primary khi có thẻ đến hạn, ẩn khi không).
- **Màn ôn thẻ:** một thẻ lớn ở giữa (rộng tối đa 640px). Trên cùng: nút Thoát, tên bộ, "8 / 20 thẻ", thanh tiến độ (`progress`, có `aria-valuenow`). Mặt trước hiện sẵn; nút lớn "Hiện đáp án (Space)" (Space hoặc Enter đều được). Sau khi hiện, thay bằng **4 nút bằng nhau** Again, Hard, Good, Easy, mỗi nút ghi khoảng hẹn kế tiếp và phím 1 đến 4 (sau khi đã hiện đáp án, Space cũng là Good). Màu nút theo thứ tự đỏ nhạt, cam nhạt, indigo nhạt, lục nhạt, nhưng **luôn kèm chữ**.
- Hết hạn mức: màn "Xong hôm nay" với số thẻ đã ôn, số phút, nút "Về Hôm nay".
- Điện thoại: bốn nút xếp lưới 2x2; thẻ dùng hết chiều rộng.

## Đồng hồ Pomodoro (Focus)

Đồng hồ là khối lớn nhất của trang. Giờ tính từ mốc `endAt` và `Date.now()`, không đếm tick (tab nền làm chậm `setInterval`). Số đếm ngược lớn (tối thiểu 64px) có `tabular-nums` trong vòng tiến độ; dưới là chọn môn (SubjectPicker), nút lớn "Bắt đầu" và nút phụ "Tạm dừng", "Bỏ qua", "Đặt lại". Pha hiện tại ghi bằng chữ ("Đang học", "Nghỉ ngắn", "Nghỉ dài"). Hết giờ: chuông và đổi tiêu đề tab. Người dùng có thể bật nhạc ở khối cạnh bên (trình phát YouTube luôn hiển thị, không bị che, tối thiểu 200x200px, nên 480x270 trở lên; xem [ADR-0010](../adr/0010-youtube-music.md)).

## Lịch (FullCalendar)

- Dùng giao diện của FullCalendar nhưng gán màu bằng token: nền ô `--sf-surface`, đường kẻ `--sf-border`, hôm nay nền `--sf-primary-tint`.
- Sự kiện: nền là **màu môn pha nhạt**, chữ `--sf-text`, chấm hoặc dải màu môn đậm bên cạnh; sự kiện không gắn môn dùng `--sf-primary`. Không chỉ dựa vào màu để phân biệt: tiêu đề luôn hiển thị.
- Thanh công cụ: nút Trước, Sau, "Hôm nay", chọn Ngày, Tuần, Tháng. Tuần bắt đầu thứ Hai.
- Điện thoại (dưới 768px): tự chuyển sang chế độ Ngày hoặc Danh sách.
- Cảnh báo trùng giờ: viền cam kèm biểu tượng `exclamation-triangle` và chữ "Trùng giờ" trong chi tiết, không chặn.

## Thanh tiến độ

`progress` cao 8px bo tròn; Plan hiện "7 / 12 việc (58%)" và "Còn 9 ngày" bằng chữ cạnh thanh. Quá hạn có nhãn "Quá hạn" kèm màu danger.

## Phân trang và danh sách dài

Danh sách thẻ trong bộ và việc dùng phân trang (`pagination`) theo API (`page`, `pageSize`), kèm ô tìm kiếm. Dưới 768px rút gọn còn Trước, Sau và "Trang 2 / 8".

## Menu điều hướng

Xem [ui-ux-spec.md](ui-ux-spec.md), mục "Bố cục chung". Mục đang chọn: nền `--sf-primary-tint`, chữ `--sf-primary-text`, đậm 600, có `aria-current="page"`.

## Cách một module thêm thành phần của mình

1. Dựng bằng lớp Bootstrap và token trên; không đặt mã màu cứng.
2. CSS và JS riêng đặt ở `wwwroot/{module}/`; không sửa CSS chung.
3. Có đủ trạng thái tải, trống, lỗi và kiểm tra ở 375px.
4. Nếu thành phần sẽ được module khác dùng, cung cấp dưới dạng ViewComponent công khai và ghi vào [module-map.md](../architecture/module-map.md).
