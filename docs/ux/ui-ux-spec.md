# Đặc tả UI/UX

Sơ đồ trang, bố cục chung và hình dạng từng màn hình của StudyFlow. Màu, chữ, khoảng cách: [design-tokens.md](design-tokens.md). Thành phần: [components.md](components.md). Icon: [icon-guidelines.md](icon-guidelines.md). Yêu cầu từng tính năng: [docs/ba/04-user-stories.md](../ba/04-user-stories.md).

> **Trạng thái và nguồn gốc.** Thiết kế soạn từ AC của các US, tài liệu chính thức của Bootstrap và WCAG, và các ứng dụng và mẫu công khai đã tra (mục "Nguồn tham khảo" ở cuối). **Chưa kiểm chứng với người dùng thật.** Không mở được file Figma Community hay thư viện v0 (cần đăng nhập hoặc là trang chạy bằng JavaScript), nên không sao chép bố cục điểm ảnh từ mẫu nào. Wireframe dưới đây là **bố cục**, không phải bản vẽ chi tiết; có bản mẫu trực quan để xem. Spec chi tiết của từng US được phép tinh chỉnh bố cục, miễn cập nhật tài liệu này trước khi code.

## Nguyên tắc

1. **Một việc chính mỗi màn hình.** Mở trang là biết làm gì tiếp (nút chính nổi bật, nút phụ chìm hơn).
2. **Mở link là dùng.** Không đăng nhập; lần đầu chỉ có một modal chào (tên hiển thị, có "Bỏ qua").
3. **Tiếng Việt, ngắn, động từ rõ.** Nút là hành động ("Thêm việc", không phải "OK"). Lỗi nói nguyên nhân và cách sửa.
4. **Không bất ngờ khi xóa.** Mọi xóa và ghi đè hỏi xác nhận, nêu rõ hệ quả (xem [components.md](components.md)).
5. **Điện thoại là công dân hạng nhất.** Thiết kế và kiểm ở **375px** cùng laptop. Vùng chạm tối thiểu 44px.
6. **Ba trạng thái luôn có:** đang tải, trống, lỗi.
7. **Dễ tiếp cận:** bàn phím dùng được mọi chức năng, thấy focus, tương phản đạt chuẩn, không dựa vào màu đơn thuần, không emoji.

## Sơ đồ trang

| Mục menu | Đường dẫn | Nội dung | Module | US chính |
|---|---|---|---|---|
| Hôm nay | `/` (trang mặc định) | Tổng quan ngày: mục tiêu, streak, lịch, việc, thẻ | Today | US-36, 37 |
| Lịch | `/lich` | FullCalendar Ngày, Tuần, Tháng; tạo, sửa sự kiện | Calendar | US-11, 12a/b, 14 |
| Plan | `/plan` | Danh sách Plan, tiến độ | Plans | US-13 |
| Việc | `/viec` | Danh sách việc và việc cần làm | Tasks | US-17, 18 |
| Thẻ | `/the` | Danh sách bộ thẻ; vào bộ để quản lý thẻ, nhập hàng loạt | Cards | US-21, 22, 23 |
| (con của Thẻ) | `/the/{bo}/on` | Phiên ôn thẻ (toàn màn hình) | Cards | US-24b, 25 |
| Tập trung | `/tap-trung` | Pomodoro, nhạc nền | Focus, Music | US-28, 32, 33, 34 |
| Môn học | `/mon-hoc` | Quản lý môn, số việc, số thẻ, số giờ | Subjects | US-04 |
| Cài đặt | `/cai-dat` | Tên, mục tiêu, ngưỡng streak, múi giờ, sao lưu và khôi phục, xóa dữ liệu | Platform | US-05, 06 |

Đường dẫn trang là đề xuất (tiếng Việt không dấu, ngắn); đường dẫn API nằm ở [openapi.yaml](../api/openapi.yaml). Menu do mỗi module đăng ký bằng `NavItem`; module không sửa layout chung.

## Bố cục chung

```
Laptop (từ 992px)
+------------+--------------------------------------------------+
| StudyFlow  |  Tiêu đề trang                       [nút chính] |
|            |                                                  |
| > Hôm nay  |  Nội dung                                        |
|   Lịch     |                                                  |
|   Plan     |                                                  |
|   Việc     |                                                  |
|   Thẻ      |                                                  |
|   Tập trung|                                                  |
|   Môn học  |                                                  |
|   Cài đặt  |                                                  |
+------------+--------------------------------------------------+
  232px cố định          phần còn lại, đệm 32px
```

```
Điện thoại (375px)
+------------------------------+
| [=]  StudyFlow       [nút]   |   thanh trên cùng, cao 56px
+------------------------------+
| Tiêu đề trang                |
| Nội dung một cột             |
|                              |
+------------------------------+
[=] mở menu trượt từ trái (offcanvas) với cùng 8 mục
```

- Sidebar rộng 232px từ `lg` trở lên, nền `--sf-surface`, viền phải. Mục đang chọn có nền tint và chữ primary.
- Dưới `lg`, sidebar thành menu trượt (`offcanvas`) mở bằng nút ba gạch ở thanh trên; chọn mục thì tự đóng.
- Logo và tên ứng dụng ở đầu sidebar. Cuối sidebar có nút đổi Sáng/Tối khi US-09 được làm.
- Phần nội dung: tiêu đề trang `h1` bên trái, nút hành động chính bên phải (điện thoại: dưới tiêu đề, rộng hết cạnh).
- Cả ứng dụng có đúng **một `h1` mỗi trang**, có liên kết "Bỏ qua đến nội dung" ở đầu trang cho bàn phím.

## Màn hình

### Hôm nay (US-36, 37)

```
Chào buổi sáng, Minh                   [Bắt đầu Pomodoro] [Ôn thẻ đến hạn]
Thứ Hai, 7 tháng 12. Hôm nay bạn có 3 việc, 2 lịch và 18 thẻ.

+--------------------------+  +--------------------------+
| (vòng) 42 / 60 phút      |  | (lửa) 12 ngày            |
| Còn 18 phút đạt mục tiêu |  | Dài nhất: 21 ngày        |
+--------------------------+  +--------------------------+

+----------------+ +----------------+ +----------------+
| Lịch hôm nay   | | Việc cần làm   | | Thẻ đến hạn    |
| . Toán 08:00   | | [ ] Bài Hóa    | | 18 thẻ         |
| . Anh 19:30    | | [ ] Đọc Văn    | | IELTS  12 + 5  |
+----------------+ +----------------+ +----------------+
```

- Mỗi khối là một widget (ViewComponent) của module sở hữu. **Widget lỗi hoặc chưa có thì ẩn**, trang vẫn mở.
- Hai nút nổi bật ở đầu: "Bắt đầu Pomodoro" (primary) và "Ôn thẻ đến hạn" (outline). Không có thẻ đến hạn thì nút thứ hai ẩn.
- **Người mới (trống):** thay các khối bằng lời gợi ý ngắn: tạo môn đầu tiên, thêm việc, tạo bộ thẻ. Nút "Tạo dữ liệu mẫu" chỉ hiện khi US-08 đã làm.
- Điện thoại: các khối xếp một cột theo thứ tự mục tiêu, streak, lịch, việc, thẻ.
- Từ `xl`: ba cột cho ba khối dưới.

### Lịch (US-11, 12a/b, 14)

```
[<] [Hôm nay] [>]    Tháng 12, 2026       [Ngày] [Tuần] [Tháng]  [+ Thêm sự kiện]
+----+----+----+----+----+----+----+
| T2 | T3 | T4 | T5 | T6 | T7 | CN |
|    |    |    |    |    |    |    |
+----+----+----+----+----+----+----+
```

- Bấm hoặc kéo chọn khoảng trên lịch mở **form sự kiện** (modal): tiêu đề, bắt đầu, kết thúc, cả ngày, môn (SubjectPicker), lặp hàng tuần (US-14: chọn các thứ và ngày kết thúc), ghi chú. Kiểm tra bắt đầu trước kết thúc.
- Bấm sự kiện mở **xem nhanh** (popover hoặc modal nhỏ) với nút Sửa và Xóa (có xác nhận; với sự kiện lặp nói rõ "xóa cả chuỗi").
- Kéo thả đổi giờ, kéo cạnh đổi độ dài (laptop); lưu ngay, hoàn lại nếu lỗi; báo "Trùng giờ" nhưng không chặn.
- Điện thoại: chỉ chế độ Ngày hoặc Danh sách; thêm sự kiện bằng nút và form (không kéo thả).
- Tuần bắt đầu thứ Hai; giờ theo múi giờ người dùng.

### Plan (US-13)

```
Plan                                              [+ Tạo Plan]
+--------------------------------------------------------------+
| (chấm) Ôn thi giữa kỳ                    Còn 9 ngày          |
| Mục tiêu: đạt 8.0 Toán                                       |
| [=========-------]  7 / 12 việc (58%)                        |
+--------------------------------------------------------------+
```

- Mỗi Plan là một thẻ: tên, môn, mục tiêu, thanh tiến độ và chữ "7 / 12 việc", số ngày còn lại; hết hạn mà chưa xong hiện nhãn "Quá hạn".
- Tạo và sửa bằng modal. Xóa Plan hỏi: "Giữ các việc trong Plan" hoặc "Xóa luôn các việc".
- Khoảng thời gian Plan hiện dạng dải trên Lịch.

### Việc (US-17, 18)

```
Việc                                      [+ Danh sách mới]
[Việc của tôi] [Hóa] [Văn]        (tab hoặc cột trái từ md)
+--------------------------------------------------------------+
| [+ Thêm việc, gõ rồi nhấn Enter...                         ] |
| [ ] Nộp bài Hóa chương 3     Hóa   [Quá hạn]    Cao        |
| [ ] Đọc lại bài Văn 12       Văn   [Sắp đến]    Vừa        |
| [x] Làm 20 câu Lý            Lý    (đã xong)               |
+--------------------------------------------------------------+
```

- Ô nhập nhanh một dòng ở đầu; mở rộng để thêm ghi chú, hạn, ưu tiên, thời lượng, môn, Plan.
- Tick xong không tải lại trang; bỏ tick được. Mặc định: chưa xong trước, hạn gần trước.
- Mỗi danh sách hiện "còn X việc" và thanh tiến độ nhỏ. Điện thoại: danh sách chuyển sang bộ chọn ở đầu trang.
- Xóa danh sách hiện số việc sẽ bị xóa.

### Thẻ (US-21, 22, 23)

```
Thẻ                       [Ôn tất cả đến hạn] [+ Bộ thẻ mới]
+--------------------------------------------------------------+
| Từ vựng IELTS   (chấm) Anh      Mới 5 | Đang học 8 | Đến hạn 12   [Ôn] |
| Công thức Hóa   (chấm) Hóa      Mới 0 | Đang học 3 | Đến hạn 6    [Ôn] |
+--------------------------------------------------------------+
```

- **Ôn tất cả đến hạn (US-25):** màn tổng hợp liệt kê thẻ đến hạn **gom theo bộ** (tên bộ, số thẻ mới, số thẻ ôn trong hạn mức hôm nay) rồi một nút "Bắt đầu ôn" trộn các bộ.
- Trong một bộ: danh sách thẻ có tìm kiếm và phân trang, nút "Thêm thẻ" và "Nhập hàng loạt".
- **Thêm thẻ:** form mặt trước, mặt sau, hỗ trợ xuống dòng, in đậm, danh sách; chặn thẻ rỗng.
- **Nhập hàng loạt (US-23):** dán văn bản, chọn dấu phân tách (Tab, dấu phẩy, " - "), xem trước ("48 thẻ hợp lệ, 2 trùng, lỗi ở dòng 7"), chọn bỏ qua hoặc vẫn thêm thẻ trùng, rồi mới nhập. Tối đa 1.000 thẻ mỗi lần.

### Ôn thẻ (US-24b, 25)

Toàn màn hình, không sidebar (nút "Thoát" ở góc trái). Mô tả chi tiết ở [components.md](components.md), mục "Bộ thẻ và thẻ".

```
[< Thoát]       Từ vựng IELTS  8 / 20 thẻ
[=========------------------------]
+--------------------------------------+
|            Đang học                  |
|          ubiquitous                  |
+--------------------------------------+
        [ Hiện đáp án (Space) ]
-- sau khi hiện --
[Again 1 ngày] [Hard 3 ngày] [Good 6 ngày] [Easy 10 ngày]
   phím 1          phím 2        phím 3        phím 4
```

- **Phím tắt** (theo thói quen của Anki): Space hoặc Enter hiện đáp án; 1, 2, 3, 4 chấm Again, Hard, Good, Easy; sau khi đã hiện đáp án, Space cũng là Good. Mỗi nút luôn ghi khoảng hẹn kế tiếp.
- Again đưa thẻ về cuối phiên. Hết hạn mức mỗi ngày: màn "Xong hôm nay" (tổng số thẻ, số phút, nút "Về Hôm nay").
- Màn ôn ẩn menu để tập trung; "Thoát" luôn thấy được.
- Kết thúc phiên ghi phút học vào StudyLog.

### Tập trung (US-28, 32, 33, 34)

```
Tập trung
+-----------------------------+   +-----------------------------+
|       (vòng tiến độ)        |   | Nhạc nền                    |
|          24:35              |   | [ trình phát YouTube, luôn  |
|        Đang học             |   |   hiển thị, tối thiểu       |
|  Môn: [Toán            v]   |   |   200x200, nên 480x270 ]    |
|  [ Bắt đầu ]  [Bỏ qua]      |   | [|<] [>] [>|]  âm lượng     |
|  Chu kỳ 2 / 4               |   | Thư viện: + Dán link        |
+-----------------------------+   +-----------------------------+
```

- Thiết lập Pomodoro (phút học, nghỉ ngắn, nghỉ dài, số chu kỳ) thu gọn trong "Tùy chỉnh".
- Hết giờ phát chuông và đổi tiêu đề tab. Chạy đúng khi đổi tab hoặc tải lại.
- Nhạc: dán link YouTube, hiện tiêu đề và ảnh bìa; báo rõ khi link không hợp lệ hoặc không nhúng được. Người dùng tự bấm phát. **Trình phát không bị che, không có lớp phủ đè lên.** Điện thoại: đồng hồ trên, nhạc dưới.

### Môn học (US-04)

Danh sách môn: chấm màu, tên, số việc, số thẻ, số giờ học. Thêm, sửa, xóa bằng modal; chọn màu từ 8 màu cố định. Xóa môn hỏi xác nhận và nói rõ dữ liệu chuyển về "Không gắn môn".

### Cài đặt (US-05, 06)

- **Hồ sơ:** tên hiển thị, mục tiêu phút mỗi ngày (10 đến 720), ngưỡng phút tính streak, múi giờ (tự nhận, cho đổi).
- **Dữ liệu của tôi:** "Tải bản sao lưu" (JSON), "Khôi phục" (chọn tệp, xem trước số bản ghi, xác nhận mới ghi đè), "Xóa toàn bộ dữ liệu của tôi" (gõ chữ xác nhận, nút nguy hiểm tách riêng ở cuối).
- Gợi ý nên sao lưu hiện khi hệ thống phát hiện cookie mới (US-02).

## Modal chào lần đầu (US-02)

Chào mừng ngắn: ô "Tên hiển thị" (tùy chọn), nút "Bắt đầu" và "Bỏ qua". Một dòng giải thích: "Không cần đăng ký. Dữ liệu lưu theo trình duyệt này; hãy sao lưu trong Cài đặt." Lần sau vào thẳng Hôm nay.

## Trạng thái toàn cục

| Tình huống | Cách xử lý |
|---|---|
| Máy chủ đang thức dậy | Màn chờ có chữ "Đang đánh thức máy chủ, vui lòng chờ khoảng 1 phút" |
| Mất mạng | Banner trên cùng "Mất kết nối. Thay đổi chưa được lưu." thao tác ghi tạm khóa |
| Lỗi 404 (đối tượng không có hoặc của không gian khác) | Trang "Không tìm thấy" kèm nút về Hôm nay |
| Lỗi 500 | Trang lỗi thân thiện, có mã tra cứu (`traceId`), nút Thử lại |
| Vượt trần tài nguyên (R9) | Thông báo nói rõ trần và gợi ý dọn bớt |

## Nội dung và giọng văn

- Xưng "bạn", câu ngắn, không đùa cợt trong thông báo lỗi.
- Ngày giờ theo kiểu Việt: "Thứ Hai, 7 tháng 12"; giờ 24 giờ ("19:30").
- Số ít nghìn dùng dấu chấm ("1.000 thẻ").
- Mức đánh giá thẻ giữ tên Again, Hard, Good, Easy theo US, kèm khoảng hẹn bằng tiếng Việt.

## Kiểm tra một màn hình xong (Definition of Done cho UI)

- Mở ở **375px** và laptop: không tràn ngang, không chữ bị cắt.
- Dùng được bằng bàn phím, thấy focus, thứ tự Tab hợp lý.
- Đủ ba trạng thái tải, trống, lỗi.
- Không lỗi Console; không emoji; icon qua TagHelper.
- Cả Sáng và Tối đọc được (khi US-09 có).

## Nguồn tham khảo và điều rút ra

Đã đọc ngày 2026-12-07. Chỉ ghi những gì **thật sự đọc được** ở trang công khai.

| Nguồn | Điều đọc được | Áp dụng |
|---|---|---|
| [Bootstrap 5.3: Color modes](https://getbootstrap.com/docs/5.3/customize/color-modes/) | `data-bs-theme` đặt trên `<html>` hoặc từng thành phần; đổi màu bằng biến CSS dùng chung; Bootstrap không có sẵn nút đổi chế độ | Sáng/Tối bằng `data-bs-theme`; tự làm nút đổi (US-09); gán token vào biến `--bs-*` ([design-tokens.md](design-tokens.md)) |
| [Anki: Studying](https://docs.ankiweb.net/studying.html) | Bốn nút Again, Hard, Good, Easy; mỗi nút ghi khoảng hẹn kế tiếp; phím 1 đến 4; Space hoặc Enter hiện đáp án; có thể chỉ dùng hai nút; màn tổng quan cho thấy số thẻ đến hạn | Màn ôn thẻ và phím tắt như trên. Chế độ hai nút chưa nằm trong phạm vi |
| [Mẫu flashcard của Lovable](https://lovable.dev/en/templates/apps/education/flashcard-app) (trang giới thiệu, không phải bản vẽ) | Ôn toàn màn hình ẩn menu; màn "đến hạn hôm nay" gom theo bộ; sửa thẻ ngay trong dòng | Ôn ẩn menu; "Ôn tất cả" gom theo bộ. Sửa thẻ ngay trong dòng để dành cho spec US-22 cân nhắc |
| [Mẫu Timer Dashboard (bài viết của RapidDev)](https://rapidevelopers.com/v0-template/timer-dashboard) | Đồng hồ là phần tử chính của trang; trình duyệt làm chậm `setInterval` ở tab nền, nên tính giờ từ mốc bắt đầu | Đồng hồ Pomodoro là khối lớn nhất của trang Tập trung; tính theo `Date.now()` và `endAt` (đã có ở US-28). Chưa mở bản mẫu v0 gốc |
| [Mẫu Study Planner của Base44](https://base44.com/templates/apps/view/starter-study-planner-532bc666) | Môn học có màu; việc có hạn, ưu tiên, thời lượng; timer ghi phút theo môn; chế độ xem Hôm nay | Khớp hướng đã chọn (màu môn, Hôm nay, ghi giờ theo môn). Đếm ngược kỳ thi và biểu đồ chưa nằm trong phạm vi |
| [WCAG 2.2: Target Size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) | Tối thiểu 24x24 px (AA); mức nâng cao 44x44 px | Dự án dùng **44px** cho mọi điều khiển |

Đã tìm nhưng **không đọc được nội dung thiết kế**: các kit trên Figma Community, Creative Market, Gumroad (bán hoặc cần đăng nhập) và thư viện mẫu v0 (trang chạy bằng JavaScript). Vì vậy bản thiết kế này **không** là bản chép lại từ các kit đó. Nếu nhóm có file Figma muốn bám theo, đưa ảnh chụp hoặc liên kết xuất công khai để đối chiếu và cập nhật tài liệu này.
