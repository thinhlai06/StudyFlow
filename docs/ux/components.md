# Thành phần giao diện

Các thành phần dùng chung, dựng trên Bootstrap 5 với token ở [design-tokens.md](design-tokens.md) và icon ở [icon-guidelines.md](icon-guidelines.md). Mỗi thành phần ghi: mục đích, cấu tạo (lớp Bootstrap), trạng thái, và module sở hữu. Cần thành phần mới dùng chung: xin chủ Platform; thành phần chỉ một module dùng thì để trong thư mục module (`wwwroot/{module}/`, `Views/{Module}/`).

Bản mẫu trực quan đã duyệt (2026-12-07) là hình mẫu cho mọi thành phần dưới đây; khi khác nhau, tài liệu này và token là chuẩn, vì bản mẫu vẽ bằng SVG và CSS rời. Chỗ bản mẫu lệch quy tắc có ghi "Lệch bản mẫu".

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

`div.card` nền `--sf-surface`, viền 1px `--sf-border`, bo `--sf-radius-lg` (14px), đệm 20px. Tiêu đề khối là `h2` cỡ 1rem đậm 600; bên phải tiêu đề có thể có liên kết nhỏ đậm màu `--sf-primary-text` ("Xem lịch", "Xem tất cả"). Không đổ bóng. Dùng cho các widget Hôm nay, khối danh sách, khối cài đặt.

## Thẻ chỉ số (StatCard)

Hàng đầu của trang Hôm nay có **4 thẻ chỉ số** bằng nhau, tự xuống dòng khi hẹp (`flex: 1 1 220px`). Mỗi thẻ gồm, từ trên xuống:

1. Nhãn nhỏ màu `--sf-muted` ở trái, ô icon vuông 36px bo 10px ở phải (nền nhẹ và icon màu nét của cùng một trạng thái).
2. Số lớn 32px đậm (`tabular-nums`) kèm đơn vị màu `--sf-muted` ngay cạnh ("42 / 60 phút", "12 ngày").
3. Một thanh nhỏ cao 8px: thanh tiến độ, hoặc dải 7 đoạn, hoặc thanh phân bố.
4. Một dòng trạng thái 13px đậm, màu chữ của trạng thái, **luôn là câu có nghĩa** ("Còn 18 phút nữa là đạt mục tiêu").

| Thẻ | Số lớn | Thanh | Dòng trạng thái |
|---|---|---|---|
| Học hôm nay (primary) | phút đã học / mục tiêu | tiến độ primary | còn bao nhiêu phút để đạt mục tiêu |
| Chuỗi học (warning) | số ngày streak | 7 đoạn cho 7 ngày gần nhất: đoạn đã đạt ngưỡng tô màu warning, đoạn chưa đạt tô `--sf-border` | "Đã đủ ngưỡng 10 phút hôm nay" hoặc "Còn X phút để giữ chuỗi" |
| Việc cần làm (danger) | số việc còn lại | tiến độ success: đã xong trên tổng | "1 việc quá hạn" (ẩn khi không có) |
| Thẻ đến hạn (success) | số thẻ cần ôn | phân bố: đến hạn (primary), mới (success), học lại (danger) | "12 đến hạn, 5 mới, 1 học lại" |

Thanh và dải có `role="progressbar"` hoặc `aria-label` mô tả ("Đã xong 4 trên 7 việc"). Màu thẻ chỉ là nhấn nhẹ, mọi ý nghĩa đều có chữ.

## Nút chọn dạng segmented (SegmentedControl)

Nhóm 2 đến 4 lựa chọn loại trừ nhau, dùng cho: khoảng thời gian biểu đồ ("7 ngày", "30 ngày"), chế độ Pomodoro ("Học", "Nghỉ ngắn", "Nghỉ dài"), bộ lọc Việc ("Tất cả", "Hôm nay", "Quá hạn", "Đã xong"), kiểu xem lịch ("Tháng", "Tuần", "Ngày").

- Khung nền `--sf-surface-alt`, đệm 3 đến 4px, bo `--sf-radius`; mục đang chọn nền `--sf-surface`, viền `--sf-border`, chữ `--sf-text` đậm 700; mục còn lại chữ `--sf-muted`.
- Là nhóm `role="tablist"`, mỗi mục `role="tab"` có `aria-selected`; mũi tên trái phải đổi mục. Chiều cao mục tối thiểu 40px (vùng chạm 44px gồm cả khoảng đệm). Lệch bản mẫu: một số mục trong bản mẫu cao dưới 44px, khi code phải đủ 44px ở điện thoại.
- Không dùng cho điều hướng giữa các trang (dùng menu).

## Ô nhập và biểu mẫu

- Nhãn luôn nằm trên ô, là thẻ `label` gắn đúng `for`. Không dùng placeholder thay nhãn.
- Viền ô `--sf-border-control`, bo `--sf-radius-sm`. Cùng quy tắc cho **checkbox**: viền `--sf-border-control`, không dùng `--sf-border-strong` (lệch bản mẫu: bản mẫu vẽ checkbox bằng viền nhạt 1.5:1, không đạt 3:1). Lỗi: viền `--sf-danger`, thông báo ngay dưới ô (`invalid-feedback`), `aria-invalid="true"`, `aria-describedby` trỏ tới thông báo.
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

## Dòng việc (TaskRow)

Dùng ở trang Việc và widget Hôm nay. Cao tối thiểu 56px, từ trái sang phải: ô tick vuông 24px bo 7px, dải màu môn 4px x 30px, khối chữ (tiêu đề đậm 600, dòng phụ 13px ghi môn và hạn), nhãn hạn hoặc ưu tiên dạng viên thuốc.

- Ô tick là `button role="checkbox"` có `aria-checked` và `aria-label` ("Đánh dấu xong: ..."). **Vùng bấm bao quanh tối thiểu 44x44px** dù ô vẽ chỉ 24px (lệch bản mẫu: bản mẫu chỉ làm nút 24px).
- Đã xong: ô tô `--sf-success` kèm dấu tick, tiêu đề gạch ngang và chuyển `--sf-muted`, nhãn đổi thành "Xong". Bỏ tick được; không tải lại trang.
- Trang Việc gom theo nhóm **Quá hạn**, **Hôm nay**, **Sắp tới**, mỗi nhóm một thẻ khối có tiêu đề chữ hoa nhỏ 13px, đậm, giãn chữ, màu chữ của trạng thái (danger, warning, muted). Nhóm rỗng thì ẩn cả thẻ. Dòng tóm tắt "Đã xong 2 trên 5 việc" ở bên phải thanh bộ lọc.

## Biểu đồ cột 7 ngày (WeekBars)

Trên trang Hôm nay, thẻ rộng gấp đôi thẻ lịch. Dữ liệu từ `StudyLog` (R4), gom theo `LearningDay`.

- Tiêu đề "Thời gian học 7 ngày qua", dòng phụ "Tổng 302 phút, trung bình 43 phút mỗi ngày", bên phải là SegmentedControl 7 ngày / 30 ngày (30 ngày dùng cùng thành phần với 30 cột, cột hẹp hơn, nhãn thưa).
- Mỗi cột bo 8px ở hai góc trên, rộng tối đa 44px, cao theo phút; **con số phút nằm ngay trên đầu cột**, nhãn ngày ở dưới (T3, T4, ..., "Hôm nay"). Hôm nay đậm và màu `--sf-primary-text`.
- Cột đạt mục tiêu và cột hôm nay tô `--sf-primary`; cột chưa đạt tô `--sf-primary-muted`. Đường mục tiêu nét đứt `--sf-border-strong` kèm nhãn chữ "Mục tiêu 60 phút" ở bên phải.
- Có `role="img"` và `aria-label` tóm tắt; ngày không học vẫn có cột tối thiểu 3px và số 0.
- Dùng Chart.js hoặc SVG; Chart.js phải lấy màu từ token qua `getComputedStyle`, không gắn cứng. Khi không có dữ liệu: trạng thái trống ("Chưa có phiên học nào, bắt đầu một Pomodoro").

## Dòng lịch (TimelineRow)

Dùng ở widget Lịch hôm nay: giờ bắt đầu 13px `--sf-muted` rộng 44px, dải màu môn 4px, tiêu đề đậm và dòng "08:00 đến 09:30". Không có nền riêng cho dòng; khoảng cách 10px. Điện thoại: giờ vẫn ở cột trái.

## Vòng tiến độ (ProgressRing, Platform)

Có hai kích cỡ, cùng cấu tạo SVG tròn: vòng nền `--sf-border`, vòng tiến độ `--sf-primary`, bo đầu nét, bắt đầu từ 12 giờ.

| Nơi dùng | Đường kính | Nét | Nội dung giữa vòng |
|---|---|---|---|
| Hôm nay trên điện thoại | 88px | 11 | số phút đã học và "/ 60 phút" |
| Đồng hồ Pomodoro | 260px | 12 | số đếm ngược 60px, dưới là pha ("Đang tập trung") |

Có `role="img"` và `aria-label` đầy đủ ("42 trên 60 phút"). Trên laptop, trang Hôm nay dùng thanh tiến độ trong StatCard thay vòng. Đạt mục tiêu: vòng và thanh đổi sang `--sf-success` kèm chữ "Đạt mục tiêu". Pomodoro: vòng `--sf-primary` khi học, `--sf-success` khi nghỉ.

## Streak (StreakBadge, Focus)

Trên laptop là StatCard "Chuỗi học" (ô icon `fire` nền cảnh báo nhạt, số ngày lớn "12 ngày", dải 7 đoạn). Ở đáy sidebar có thêm thẻ nhỏ "Chuỗi 12 ngày / Giữ nhịp nhé"; điện thoại hiện viên thuốc "fire 12" ở thanh trên cùng. Chi tiết "Dài nhất: 21 ngày" nằm ở trang Hôm nay. Chưa đủ ngưỡng hôm nay: dòng "Còn X phút để giữ chuỗi" (màu cảnh báo, có chữ). Streak 0: "Bắt đầu chuỗi mới hôm nay".

## Bộ thẻ và thẻ (Cards)

- **Thẻ bộ thẻ (DeckCard):** lưới thẻ khối, `flex: 1 1 300px`. Đầu thẻ: ô icon 44px nền `--sf-primary-tint`, tên bộ (h2 17px đậm), dòng "Tiếng Anh, 120 thẻ". Giữa: **thanh phân bố** 8px chia ba đoạn thuộc (`--sf-success`), đang học (`--sf-primary`), mới (`--sf-primary-muted`) kèm ba số có nhãn chữ "thuộc / đang học / mới". Đáy (ngăn bằng viền): dòng "17 thẻ đến hạn" (primary) hoặc "Đã ôn xong hôm nay" (success), nút "Ôn ngay" (primary) hoặc "Ôn thêm" (viền) khi không còn thẻ đến hạn. Ngưỡng "thuộc" (khoảng hẹn từ bao nhiêu ngày) do spec US-21 chốt; ghi cùng công thức SM-2 ở US-24a.
- **Màn ôn thẻ:** một thẻ lớn ở giữa (rộng tối đa 640px). Trên cùng: nút Thoát, tên bộ, "8 / 20 thẻ", thanh tiến độ (`progress`, có `aria-valuenow`). Mặt trước hiện sẵn; nút lớn "Hiện đáp án (Space)" (Space hoặc Enter đều được). Sau khi hiện, thay bằng **4 nút bằng nhau** Again, Hard, Good, Easy, mỗi nút ghi khoảng hẹn kế tiếp và phím 1 đến 4 (sau khi đã hiện đáp án, Space cũng là Good). Màu nút theo thứ tự đỏ nhạt, cam nhạt, indigo nhạt, lục nhạt, nhưng **luôn kèm chữ**.
- Hết hạn mức: màn "Xong hôm nay" với số thẻ đã ôn, số phút, nút "Về Hôm nay".
- Thẻ lớn bo `--sf-radius-xl`, nền `--sf-surface`, chữ mặt trước 30px đậm; có nhãn trạng thái ("Đang học", "Mới") dạng viên thuốc primary-tint. Mặt sau hiện dưới đường kẻ, chữ 20px.
- Điện thoại: bốn nút xếp lưới 2x2; thẻ dùng hết chiều rộng.

## Đồng hồ Pomodoro (Focus)

Trang chia hai cột (từ `lg`): cột trái rộng gấp đôi là thẻ đồng hồ, cột phải là "Phiên hôm nay" và nhạc.

- **Thẻ đồng hồ** căn giữa, từ trên xuống: SegmentedControl **Học / Nghỉ ngắn / Nghỉ dài** (đổi chế độ thì đặt lại về đầu); vòng tiến độ 260px với số đếm ngược 60px đậm `tabular-nums` và dòng pha bên dưới ("Sẵn sàng", "Đang tập trung", "Đang nghỉ", "Tạm dừng"); hàng nút: **Đặt lại** (tròn 48px, icon), nút chính **Bắt đầu / Tạm dừng / Tiếp tục** (cao 56px, tối thiểu 176px, bo 14px, icon phát hoặc dừng), **Bỏ qua** (tròn 48px, icon); dưới cùng, cách bằng đường kẻ: chip môn đang học (SubjectPicker) và "Phiên 3 / 4 trước khi nghỉ dài".
- **Phiên hôm nay:** danh sách môn, giờ bắt đầu, số phút; cuối là tổng "42 / 60 phút".
- **Nhạc nền:** thẻ gập một dòng (ô icon `music-note-beamed`, tên, "Mở"). Khi mở, trình phát YouTube hiện **đầy đủ, không bị che**, tối thiểu 200x200px, nên 480x270 trở lên (xem [ADR-0010](../adr/0010-youtube-music.md)); thẻ gập trong bản mẫu chỉ là trạng thái đóng.
- Giờ tính từ mốc `endAt` và `Date.now()`, **không đếm tick**: tab nền làm chậm `setInterval`. Bản mẫu đếm bằng `setInterval` cho đơn giản, đừng chép theo.
- Thiết lập (phút học, nghỉ ngắn, nghỉ dài, số chu kỳ) thu gọn trong "Tùy chỉnh". Hết giờ: chuông và đổi tiêu đề tab. Mỗi phiên học xong ghi một `StudyLog` (R4).

## Lịch (FullCalendar)

- Dùng giao diện của FullCalendar nhưng gán màu bằng token: nền ô `--sf-surface`, đường kẻ `--sf-border`. Ngày hôm nay: số ngày nằm trong **hình tròn 26px nền `--sf-primary`**, chữ `--sf-on-primary`, đậm. Ngày đang chọn: ô viền và nền `--sf-primary-tint`.
- Chế độ Tháng trên laptop: ô cao tối thiểu 68px, mỗi ngày có tối đa 3 **chấm 6px** màu môn dưới số ngày; bên phải là **bảng chi tiết ngày** (tiêu đề "Ngày 7 tháng 12 (hôm nay)", số lịch, danh sách lịch của ngày với dải màu môn, trạng thái trống "Ngày này chưa có lịch", nút gạch đứt "Thêm lịch"). Bấm ô là chọn ngày; bấm đúp hoặc nút "Thêm lịch" mở form.
- Điều khiển trên cùng: hai nút vuông 40px (Tháng trước, Tháng sau) cạnh tiêu đề tháng, SegmentedControl Tháng / Tuần / Ngày bên phải.
- Sự kiện: nền là **màu môn pha nhạt**, chữ `--sf-text`, chấm hoặc dải màu môn đậm bên cạnh; sự kiện không gắn môn dùng `--sf-primary`. Không chỉ dựa vào màu để phân biệt: tiêu đề luôn hiển thị.
- Thanh công cụ: nút Trước, Sau, "Hôm nay", chọn Ngày, Tuần, Tháng. Tuần bắt đầu thứ Hai.
- Điện thoại (dưới 768px): tự chuyển sang chế độ Ngày hoặc Danh sách.
- Cảnh báo trùng giờ: viền cam kèm biểu tượng `exclamation-triangle` và chữ "Trùng giờ" trong chi tiết, không chặn.

## Thanh tab đáy (điện thoại)

Dưới `lg`, sidebar được thay bằng thanh tab cố định ở đáy, **5 mục**: Hôm nay, Lịch, Việc, Thẻ, Tập trung. Mỗi mục cao tối thiểu 52px: icon 20px trong viên thuốc 48x28px (mục đang chọn nền `--sf-primary-tint`, chữ và icon `--sf-primary-text`, đậm) và nhãn 11px bên dưới; `aria-current="page"`. Thanh có viền trên `--sf-border`, nền `--sf-surface`; nội dung chừa đệm đáy tối thiểu 96px. Thanh trên cùng chỉ có logo ở trái và viên thuốc streak ở phải. Plan, Môn học, Cài đặt chưa có chỗ trong bản mẫu: xem "Điểm còn mở" ở [ui-ux-spec.md](ui-ux-spec.md).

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
