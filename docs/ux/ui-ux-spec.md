# Đặc tả UI/UX

Sơ đồ trang, bố cục chung và hình dạng từng màn hình của StudyFlow. Màu, chữ, khoảng cách: [design-tokens.md](design-tokens.md). Thành phần: [components.md](components.md). Icon: [icon-guidelines.md](icon-guidelines.md). Yêu cầu từng tính năng: [docs/ba/04-user-stories.md](../ba/04-user-stories.md).

> **Trạng thái và nguồn gốc.** Bản mẫu trực quan (Hôm nay, Tập trung, Việc, Lịch, Bộ thẻ, Ôn thẻ; có Sáng và Tối) **đã được duyệt ngày 2026-12-07**; tài liệu này mô tả đúng bản đó, rồi bổ sung phần mà bản mẫu không vẽ (trạng thái, lỗi, form, phím tắt). Bản mẫu nằm ngoài repo (canvas thiết kế riêng); wireframe và bảng trong `docs/ux/` là bản lưu trong repo. Thiết kế soạn từ AC của các US, tài liệu chính thức của Bootstrap và WCAG, và một số mẫu công khai đã xem (mục "Nguồn tham khảo" ở cuối). **Chưa kiểm chứng với người dùng thật.** Wireframe là **bố cục**, không phải bản vẽ chi tiết. Spec chi tiết của từng US được phép tinh chỉnh bố cục, miễn cập nhật tài liệu này trước khi code.

## Nguyên tắc

1. **Một việc chính mỗi màn hình.** Mở trang là biết làm gì tiếp (nút chính nổi bật, nút phụ chìm hơn).
2. **Mở link là dùng.** Không đăng nhập; lần đầu chỉ có một modal chào (tên hiển thị, có "Bỏ qua").
3. **Tiếng Việt, ngắn, động từ rõ.** Nút là hành động ("Thêm việc", không phải "OK"). Lỗi nói nguyên nhân và cách sửa.
4. **Không bất ngờ khi xóa.** Mọi xóa và ghi đè hỏi xác nhận, nêu rõ hệ quả (xem [components.md](components.md)).
5. **Thiết kế cho laptop.** Chiều rộng từ **1024px**; không làm riêng cho điện thoại (quyết định 2026-12-07). Bản mẫu có một màn 375px vẽ trước đó nay **bỏ**, không dùng làm chuẩn. Nút và vùng bấm cao 44px cho dễ bấm.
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
  232px cố định          phần còn lại, đệm 28px trên, 32px hai bên
```

Cuối sidebar có thẻ nhỏ "Chuỗi 12 ngày / Giữ nhịp nhé" (icon `fire`), đẩy xuống đáy bằng `margin-top: auto`.

- Sidebar rộng 232px từ `lg` trở lên, cố định `100vh` (`sticky`), nền `--sf-sidebar-bg`, viền phải. Menu chia hai nhóm rõ ràng (**Học tập**: Hôm nay, Lịch, Plan, Việc, Thẻ, Tập trung; **Tổ chức**: Môn học, Cài đặt); đáy sidebar là `.sf-sidebar-footer` cho thẻ Streak và nút đổi Sáng/Tối. Mục đang chọn có nền `--sf-primary-tint` và chữ `--sf-primary-text`.
- Sidebar luôn hiện, không thu gọn thành menu trượt hay thanh tab (không hỗ trợ điện thoại). Cửa sổ hẹp dưới 1024px không được tối ưu.
- Logo và tên ứng dụng ở đầu sidebar. Cuối sidebar có nút đổi Sáng/Tối ([US-09](../specs/US-09-theme.md)).
- Phần nội dung: tiêu đề trang `h1` bên trái (28px, đậm 700) với một dòng phụ `--sf-muted` bên dưới; nút hành động bên phải. Nút chính dùng nền primary, nút phụ viền `--sf-border-strong` chữ `--sf-primary-text`, cao 44px, bo 10px, có icon 18px.
- Cả ứng dụng có đúng **một `h1` mỗi trang**, có liên kết "Bỏ qua đến nội dung" ở đầu trang cho bàn phím.

## Màn hình

### Hôm nay (US-36, 37)

```
Chào buổi sáng, Minh                   [Bắt đầu Pomodoro] [Ôn thẻ đến hạn]
Thứ Hai, 7 tháng 12

+--------------------------------+ +--------------------------------+
| Học hôm nay                    | | Chuỗi học                      |
| 42 / 60 phút   [=====----]     | | 12 ngày      [=======]         |
| còn 18 phút nữa                | | Dài nhất: 21 ngày              |
+--------------------------------+ +--------------------------------+

+-------------------+ +-----------------------+ +---------------------+
| Lịch hôm nay      | | Việc cần làm          | | Bộ thẻ cần ôn       |
| 08:00 Toán        | | 3 việc, 1 quá hạn     | | 18 thẻ              |
| 14:00 Hóa         | | Bài Hóa    [Quá hạn]  | | IELTS 12 + 5   [Ôn] |
| Xem lịch          | | Xem tất cả            | | Xem bộ thẻ          |
+-------------------+ +-----------------------+ +---------------------+
```

- Hàng đầu là hai **thẻ chỉ số** (xem [components.md](components.md), "Thẻ chỉ số"), hàng sau là **Lịch hôm nay**, **Việc cần làm**, **Bộ thẻ cần ôn** ([US-36](../specs/US-36-today.md)). Biểu đồ cột 7 ngày thuộc US-39, chưa làm. Mỗi khối là một widget (ViewComponent) của module sở hữu; mỗi khối có liên kết "Xem ..." sang trang đầy đủ. **Widget lỗi hoặc chưa có thì ẩn**, trang vẫn mở.
- Hai nút ở đầu: "Bắt đầu Pomodoro" (primary) và "Ôn thẻ đến hạn" (viền). Nút thứ hai luôn hiện; không còn thẻ thì trang ôn đưa về trang Thẻ ([US-24b](../specs/US-24b-review-session.md)).
- **Người mới (trống):** mỗi khối hiện lời gợi ý ngắn kèm liên kết (thêm lịch, thêm việc, tạo bộ thẻ). Nút "Tạo dữ liệu mẫu" chỉ hiện khi US-08 đã làm.
- Dưới `xl`, mỗi hàng còn hai cột; từ `xl` như hình.
- Chào theo giờ: "Chào buổi sáng" (trước 12:00), "Chào buổi chiều" (12:00 đến 18:00), "Chào buổi tối" (sau đó); không có tên thì chỉ "Xin chào".

### Lịch (US-11, 12a/b, 14)

```
[<] [>]  Tháng 12, 2026                [Tháng] [Tuần] [Ngày]  [+ Thêm lịch]
+--------------------------------------+  +----------------------+
| T2   T3   T4   T5   T6   T7   CN     |  | Ngày 7 tháng 12      |
| ( )  .    .    ...  ...  ...  ..     |  | 3 lịch               |
|  (chấm màu môn dưới số ngày)         |  | | 08:00 Toán         |
+--------------------------------------+  | | 14:00 Hóa          |
                                          | [+ Thêm lịch]        |
                                          +----------------------+
```

- Từ `lg`, chế độ Tháng có **bảng chi tiết ngày** bên phải; ngày hôm nay là hình tròn primary, ngày đang chọn có viền và nền tint (xem [components.md](components.md), mục Lịch).

- Bấm hoặc kéo chọn khoảng trên lịch mở **form sự kiện** (modal): tiêu đề, bắt đầu, kết thúc, cả ngày, môn (SubjectPicker), lặp hàng tuần (US-14: chọn các thứ và ngày kết thúc), ghi chú. Kiểm tra bắt đầu trước kết thúc.
- Bấm sự kiện mở **xem nhanh** (popover hoặc modal nhỏ) với nút Sửa và Xóa (có xác nhận; với sự kiện lặp nói rõ "xóa cả chuỗi").
- Kéo thả đổi giờ, kéo cạnh đổi độ dài (laptop); lưu ngay, hoàn lại nếu lỗi; báo "Trùng giờ" nhưng không chặn.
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
Việc cần làm                                          [+ Thêm việc]
[Tất cả] [Hôm nay] [Quá hạn] [Đã xong]          Đã xong 2 trên 5 việc
+--------------------------------------------------------------+
| QUÁ HẠN                                                      |
| [ ] | Nộp bài Hóa chương 3     Hóa, hạn hôm qua   [Quá hạn]  |
+--------------------------------------------------------------+
| HÔM NAY                                                      |
| [ ] | Đọc lại bài Văn 12       Văn, hạn 17:00     [Cao]      |
| [ ] | Ôn 30 từ vựng IELTS      Anh, hạn 21:00     [Vừa]      |
+--------------------------------------------------------------+
| SẮP TỚI                                                      |
| [ ] | Làm 20 câu trắc nghiệm Lý                   [Vừa]      |
+--------------------------------------------------------------+
```

- Nút "Thêm việc" ở đầu trang mở form (tiêu đề, ghi chú, hạn, ưu tiên, thời lượng, môn, Plan). Ô nhập nhanh một dòng (gõ rồi Enter) vẫn được phép như tinh chỉnh khi làm US-17; bản mẫu không vẽ.
- Bộ lọc và gom nhóm dưới đây làm ở US-19; [US-18](../specs/US-18-tasks.md) chỉ chia "chưa xong" và "Đã xong" trong danh sách đang chọn. Bộ lọc là SegmentedControl: **Tất cả** (chưa xong), **Hôm nay**, **Quá hạn**, **Đã xong**. Việc chia nhóm Quá hạn, Hôm nay, Sắp tới (xem "Dòng việc" ở [components.md](components.md)); nhóm rỗng ẩn; lọc ra không còn gì thì hiện trạng thái trống ("Không có việc nào ở mục này").
- Tick xong không tải lại trang; bỏ tick được; việc xong chuyển vào "Đã xong". Trong nhóm: hạn gần trước.
- Danh sách việc (US-17: nhiều danh sách) chọn ở đầu trang bằng tab; mỗi danh sách ghi "còn X việc". Xóa danh sách hiện số việc sẽ bị xóa.

### Thẻ (US-21, 22, 23)

```
Thẻ ghi nhớ                  [Nhập hàng loạt] [+ Tạo bộ thẻ]
+----------------------+ +----------------------+
| (icon) Từ vựng IELTS | | (icon) Công thức Hóa |
| Tiếng Anh, 120 thẻ   | | Hóa học, 40 thẻ      |
| [===thuộc==|học|mới] | | [==thuộc=|học|mới]   |
| 64 thuộc 38 học 18   | | 22 thuộc 14 học 4    |
|----------------------| |----------------------|
| 17 thẻ đến hạn [Ôn ngay] | 6 thẻ đến hạn [Ôn ngay] |
+----------------------+ +----------------------+
```

- Mỗi bộ là một **DeckCard** (xem [components.md](components.md), mục "Bộ thẻ và thẻ"). Bộ không còn thẻ đến hạn hiện "Đã ôn xong hôm nay" và nút "Ôn thêm" (viền).
- Nút "Nhập hàng loạt" thay cho "Nhập CSV" trong bản mẫu, để khớp AC của US-23 (dán văn bản có dấu phân tách).
- **Ôn tất cả đến hạn (US-25):** màn tổng hợp liệt kê thẻ đến hạn **gom theo bộ** (tên bộ, số thẻ mới, số thẻ ôn trong hạn mức hôm nay) rồi một nút "Bắt đầu ôn" trộn các bộ. Bản mẫu chưa vẽ màn này; lối vào là nút "Ôn thẻ đến hạn" ở Hôm nay.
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
+---------------------------------+   +----------------------------+
| [ Học | Nghỉ ngắn | Nghỉ dài ]  |   | Phiên hôm nay              |
|        (vòng 260px)             |   | | Toán        08:00  25 ph |
|            24:35                |   | | Tiếng Anh   10:15  25 ph |
|        Đang tập trung           |   | Tổng hôm nay 42 / 60 phút  |
|  (reset) [ Tạm dừng ] (skip)    |   +----------------------------+
|  ---------------------------    |   | (nhạc) Lofi học bài   [Mở] |
|  (chấm) Từ vựng IELTS  Phiên 3/4|   +----------------------------+
+---------------------------------+
```

- Cấu tạo thẻ đồng hồ, danh sách phiên và thẻ nhạc: [components.md](components.md), mục "Đồng hồ Pomodoro". Đổi chế độ thì đặt lại đồng hồ; nút chính đổi chữ Bắt đầu, Tạm dừng, Tiếp tục.
- Thiết lập Pomodoro (phút học, nghỉ ngắn, nghỉ dài, số chu kỳ) thu gọn trong "Tùy chỉnh".
- Hết giờ phát chuông và đổi tiêu đề tab. Chạy đúng khi đổi tab hoặc tải lại.
- Nhạc: dán link YouTube, hiện tiêu đề và ảnh bìa; báo rõ khi link không hợp lệ hoặc không nhúng được. Người dùng tự bấm phát. **Trình phát không bị che, không có lớp phủ đè lên.** Điện thoại: đồng hồ trên, phiên và nhạc dưới.

### Môn học (US-04)

Lưới thẻ 3 cột (`.sf-subject-grid`), mỗi môn là một `.sf-card` có dải viền trên `4px` theo màu môn, chấm màu, tên môn, nút Sửa/Xóa và dải thống kê 3 cột (số việc, số thẻ, số giờ học) trên nền `--sf-surface-alt`. Thêm, sửa, xóa bằng modal; chọn màu từ 8 màu cố định. Xóa môn hỏi xác nhận và nói rõ dữ liệu chuyển về "Không gắn môn".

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

- Mở ở laptop (1024px và rộng hơn): không tràn ngang, không chữ bị cắt.
- Dùng được bằng bàn phím, thấy focus, thứ tự Tab hợp lý.
- Đủ ba trạng thái tải, trống, lỗi.
- Không lỗi Console; không emoji; icon qua TagHelper.
- Cả Sáng và Tối đọc được (khi US-09 có). Cột biểu đồ, thanh phân bố và dải màu môn vẫn phải có chữ hoặc số đi kèm.
- Vùng bấm của ô tick, nút icon và mục của SegmentedControl đủ 44px (bản mẫu có chỗ nhỏ hơn).

## Điểm còn mở (bản mẫu chưa trả lời)

| Điểm | Đề xuất tạm | Ai chốt |
|---|---|---|
| Biểu đồ 30 ngày | Dùng cùng thành phần, 30 cột hẹp, nhãn thưa; có thể để Should | Spec US-37 hoặc story thống kê |
| Ngưỡng "thuộc" của thẻ trong thanh phân bố | Đã chốt: khoảng hẹn từ 21 ngày ([US-21](../specs/US-21-decks.md)); US-24a giữ cùng một hằng số | Đã xong |
| Màn "Ôn tất cả đến hạn" (US-25) và màn "Xong hôm nay" | Mô tả bằng chữ ở trên; chưa có bản vẽ | Spec US-25 |
| Cột chưa đạt mục tiêu có độ tương phản 1.5:1 | Chấp nhận vì có số trên đầu cột; xem ghi chú ở [design-tokens.md](design-tokens.md) | S0-12 |
| Trang Plan, Cài đặt | Chỉ có mô tả chữ | Spec US-13, US-05 (Môn học và modal chào đã có spec: [US-04](../specs/US-04-subjects.md), [US-02](../specs/US-02-anonymous-space.md)) |

## Nguồn tham khảo và điều rút ra

Đã đọc ngày 2026-12-07. Chỉ ghi những gì **thật sự đọc được** ở trang công khai.

| Nguồn | Điều đọc được | Áp dụng |
|---|---|---|
| Figma Community: "Dashboard Design Concept" (tác giả Darya Pchelintseva; trang ghi 313 lượt thích, 18,8k người dùng; xem ảnh xem trước qua trình duyệt) | Thanh bên trái với icon và dấu chọn nhỏ, lời chào "Welcome Back" kèm dòng phụ, hàng bốn thẻ chỉ số có số lớn và chênh lệch xanh hoặc đỏ, biểu đồ đường có chú giải và chọn khoảng, nhiều khoảng trắng, viền mảnh, một màu nhấn xanh | Hàng bốn thẻ chỉ số, lời chào kèm dòng phụ, thẻ biểu đồ có chọn khoảng, viền mảnh thay bóng. Không sao chép bố cục điểm ảnh hay tài nguyên của file |
| Figma Community: Pomodoro timer có phần cài đặt (trang ghi khoảng 1,7k người dùng) | Ba chế độ Focus, Break, Rest dạng tab, số đếm rất lớn, khu cài đặt tách riêng | Nút chọn Học / Nghỉ ngắn / Nghỉ dài, số đếm 60px, thiết lập thu gọn trong "Tùy chỉnh" |
| [shadcn/ui: Dashboard](https://ui.shadcn.com/) (mẫu công khai, xem qua trình duyệt) | Thẻ chỉ số có chênh lệch, nút chọn khoảng dạng segmented, sidebar có nhóm, viền thay đổ bóng | Thẻ chỉ số, SegmentedControl, viền 1px, không bóng |
| [Tabler](https://tabler.io/) (UI kit dựng trên Bootstrap 5, giấy phép MIT) | Thẻ, bảng và biểu mẫu Bootstrap 5, có chuyển Sáng/Tối | Xác nhận hướng Bootstrap 5 là đủ đẹp. Dùng Tabler làm nền CSS là quyết định kiến trúc, **chưa chốt**, cần chủ Platform |
| [Bootstrap 5.3: Color modes](https://getbootstrap.com/docs/5.3/customize/color-modes/) | `data-bs-theme` đặt trên `<html>` hoặc từng thành phần; đổi màu bằng biến CSS dùng chung; Bootstrap không có sẵn nút đổi chế độ | Sáng/Tối bằng `data-bs-theme`; tự làm nút đổi (US-09); gán token vào biến `--bs-*` ([design-tokens.md](design-tokens.md)) |
| [Anki: Studying](https://docs.ankiweb.net/studying.html) | Bốn nút Again, Hard, Good, Easy; mỗi nút ghi khoảng hẹn kế tiếp; phím 1 đến 4; Space hoặc Enter hiện đáp án; có thể chỉ dùng hai nút; màn tổng quan cho thấy số thẻ đến hạn | Màn ôn thẻ và phím tắt như trên. Chế độ hai nút chưa nằm trong phạm vi |
| [Mẫu flashcard của Lovable](https://lovable.dev/en/templates/apps/education/flashcard-app) (trang giới thiệu, không phải bản vẽ) | Ôn toàn màn hình ẩn menu; màn "đến hạn hôm nay" gom theo bộ; sửa thẻ ngay trong dòng | Ôn ẩn menu; "Ôn tất cả" gom theo bộ. Sửa thẻ ngay trong dòng để dành cho spec US-22 cân nhắc |
| [Mẫu Timer Dashboard (bài viết của RapidDev)](https://rapidevelopers.com/v0-template/timer-dashboard) | Đồng hồ là phần tử chính của trang; trình duyệt làm chậm `setInterval` ở tab nền, nên tính giờ từ mốc bắt đầu | Đồng hồ Pomodoro là khối lớn nhất của trang Tập trung; tính theo `Date.now()` và `endAt` (đã có ở US-28). Chưa mở bản mẫu v0 gốc |
| [Mẫu Study Planner của Base44](https://base44.com/templates/apps/view/starter-study-planner-532bc666) | Môn học có màu; việc có hạn, ưu tiên, thời lượng; timer ghi phút theo môn; chế độ xem Hôm nay | Khớp hướng đã chọn (màu môn, Hôm nay, ghi giờ theo môn). Đếm ngược kỳ thi và biểu đồ chưa nằm trong phạm vi |
| [WCAG 2.2: Target Size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) | Tối thiểu 24x24 px (AA); mức nâng cao 44x44 px | Dự án dùng **44px** cho mọi điều khiển |

Cách tham khảo: chỉ xem ảnh xem trước công khai của mẫu có nhiều người dùng, rút ra **mẫu bố cục và cách tổ chức thông tin**; không tải, không sao chép tài nguyên. Các mẫu flashcard trên Figma Community chỉ có khoảng 1k người dùng hoặc ít hơn nên không dùng làm chuẩn. **Không xem được** Dribbble và thư viện mẫu v0 (trình duyệt tự động bị chặn hoặc cần đăng nhập), Creative Market và Gumroad (bán hoặc cần đăng nhập). Bản thiết kế này **không** là bản chép lại từ bất kỳ kit nào; nếu nhóm có file Figma muốn bám theo, đưa ảnh chụp hoặc liên kết xuất công khai để đối chiếu và cập nhật tài liệu này.
