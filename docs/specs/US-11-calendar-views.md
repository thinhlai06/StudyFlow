# US-11: Xem lịch Ngày/Tuần/Tháng

| Mục | Giá trị |
|---|---|
| Module | Calendar |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Người phụ trách | dtc235140044 (Hiếu) |
| Issue | #38 |
| Phụ thuộc | US-01 (đã xong), US-04 (`ISubjectLookup` để lấy màu môn; chữ ký chốt ở [US-04](US-04-subjects.md)) |

## Bối cảnh

Học sinh cần nhìn bao quát thời gian của mình như Google Calendar. US này chỉ **xem** lịch (đọc dữ liệu, hiển thị ba chế độ). Tạo, sửa, xóa sự kiện là [US-12a](US-12a-event-crud.md), làm ngay sau. Tách như vậy để giao diện lịch và API đọc xong sớm, các việc còn lại gắn vào.

## User story

Là học sinh, tôi muốn xem lịch theo Ngày, Tuần và Tháng như Google Calendar để bao quát thời gian của mình.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Thư viện | FullCalendar 6 (gói `index.global.min.js` có dayGrid, timeGrid, interaction) và ngôn ngữ `vi`, **lưu trong repo qua LibMan** như Bootstrap (không dùng CDN). Ghi phiên bản 6.1.x đã dùng vào PR. `libman.json` do Thịnh sở hữu: báo ở Daily khi thêm. |
| Múi giờ hiển thị | `timeZone: 'local'` (múi giờ của trình duyệt). Lúc vào web lần đầu, múi giờ trình duyệt đã được lưu vào `Owners.TimeZone` (US-02), nên hai giá trị khớp trừ khi người dùng tự đổi múi giờ trong Cài đặt. Lệch trong trường hợp đó là hạn chế đã biết, không xử lý ở US này. |
| Sự kiện cả ngày | Lưu và trả dạng **ngày trôi nổi**: `startUtc` là 00:00 UTC của ngày bắt đầu, `endUtc` là 00:00 UTC của ngày **sau** ngày cuối (cận trên không tính). Không đổi múi giờ. Client đưa cho FullCalendar chuỗi ngày `YYYY-MM-DD` (cắt 10 ký tự đầu của `startUtc`, `endUtc`). Nhờ vậy sự kiện cả ngày không nhảy ngày khi đổi múi giờ. Ghi vào [data-dictionary.md](../data/data-dictionary.md), mục `CalendarEvents`, trong PR của US này. |
| Điều kiện thuộc khoảng | Sự kiện `[s, e)` thuộc khoảng xem `[a, b)` khi `s < b` và (`e > a` hoặc (`s = e` và `s >= a`)). Hàm thuần trong Domain (`CalendarEvent.OverlapsRange`), truy vấn DB viết cùng điều kiện. |
| Lặp lịch | Chưa có (US-14). `recurring` luôn `false`, cột `Rrule` bị bỏ qua khi đọc. |
| Trùng giờ | Chưa có (US-12b). `overlaps` luôn `false`. |
| Phần tạo sự kiện | Nút "Thêm lịch" và thao tác bấm, kéo chọn do US-12a thêm. US này để sẵn chỗ (xem Giao diện). |

## Tiêu chí chấp nhận (AC)

1. **Given** vào `/lich` **When** trang tải xong **Then** thấy chế độ Tháng của tháng hiện tại, tuần bắt đầu **Thứ Hai**, chữ tiếng Việt, ngày hôm nay là hình tròn nền primary.
2. **Given** lịch đang mở **When** bấm Trước, Sau, Hôm nay hoặc chọn Ngày, Tuần, Tháng **Then** khung nhìn và tiêu đề đổi đúng ("Tháng 12, 2026"), tiêu đề tuần và ngày theo kiểu Việt.
3. **Given** mỗi lần đổi khoảng xem **When** lịch tải dữ liệu **Then** chỉ gọi `GET /api/calendar/events?start&end` với đúng khoảng đang hiển thị; sự kiện ngoài khoảng không được tải.
4. **Given** một sự kiện lưu `2026-12-07T01:00:00Z` **When** trình duyệt ở múi giờ `Asia/Ho_Chi_Minh` **Then** hiển thị 08:00; **Given** sự kiện cả ngày ngày 7 tháng 12 **Then** luôn nằm ở ngày 7, dù múi giờ trình duyệt là gì.
5. **Given** sự kiện gắn một môn **When** hiển thị **Then** có màu của môn (nền là màu môn pha nhạt, chấm hoặc dải màu đậm); không gắn môn thì dùng màu primary; **tiêu đề sự kiện luôn hiện chữ**, không chỉ dựa vào màu.
6. **Given** một sự kiện trên lịch **When** bấm hoặc nhấn Enter khi đang focus **Then** mở xem nhanh: tiêu đề, ngày giờ (hoặc "Cả ngày"), môn kèm chấm màu, ghi chú nếu có. Nút Sửa và Xóa do US-12a thêm.
7. **Given** chế độ Tháng trên màn từ 992px **When** chọn một ngày **Then** bảng chi tiết bên phải liệt kê sự kiện của ngày đó (dải màu môn, giờ, tiêu đề); ngày không có sự kiện hiện "Ngày này chưa có lịch".
8. **Given** tháng có 300 sự kiện **When** mở **Then** lịch hiển thị đủ và thao tác chuyển tháng vẫn mượt; API trả trong dưới 1 giây khi đo ở local (có test).
9. **Given** hai không gian ẩn danh **When** A có sự kiện **Then** lịch của B không hiện và API của B không trả sự kiện của A.
10. **Given** API lỗi hoặc mất mạng **When** tải lịch **Then** hiện `alert` rõ nguyên nhân kèm nút "Thử lại"; không để trang trắng.
11. **Given** `start` hoặc `end` thiếu, sai định dạng, `start >= end`, hoặc khoảng dài hơn 400 ngày **When** gọi API **Then** trả `400` ProblemDetails.

## API

Khớp [paths/calendar.yaml](../api/paths/calendar.yaml), [schemas/calendar.yaml](../api/schemas/calendar.yaml) (bổ sung `subjectName` và `note` vào `EventOccurrence` để phục vụ xem nhanh ở AC 6).

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/calendar/events?start=&end=` | Các lần xuất hiện nằm trong `[start, end)`, `start` và `end` là ISO 8601 UTC, sắp theo `startUtc` rồi `eventId`. |

- Mỗi phần tử: `eventId`, `title`, `startUtc`, `endUtc`, `allDay`, `recurring` (`false`), `subjectId`, `subjectName` (lấy từ `ISubjectLookup.GetManyAsync`, `null` nếu không gắn môn hoặc môn không còn), `colorHex` (lấy từ `ISubjectLookup.GetManyAsync`, `null` nếu không gắn môn hoặc môn không còn), `note` (`null` nếu không có), `overlaps` (`false`).
- Tối đa 2.000 phần tử (trần R9 của sự kiện) nên trả mảng, không phân trang.
- Lỗi: `400`. Mọi lỗi ProblemDetails theo [US-02](US-02-anonymous-space.md).

## Dữ liệu

- Chỉ **đọc** bảng `CalendarEvents` (đã có). **Không có migration.** Chỉ mục `(OwnerId, StartUtc)` đã có.
- Không đọc bảng `Subjects` trực tiếp: lấy màu qua `ISubjectLookup` (luật ranh giới module).
- Cập nhật [data-dictionary.md](../data/data-dictionary.md): ghi quy ước sự kiện cả ngày ở bảng quyết định trên.

## Giao diện

Mục "Lịch" ở [ui-ux-spec.md](../ux/ui-ux-spec.md) và "Lịch (FullCalendar)" ở [components.md](../ux/components.md).

- Thanh trên: hai nút vuông 40px (Trước, Sau), tiêu đề khoảng, nút "Hôm nay", SegmentedControl Tháng / Tuần / Ngày. Dùng thanh công cụ tự dựng gọi `prev()`, `next()`, `today()`, `changeView()` để khớp thiết kế (không dùng thanh mặc định của FullCalendar).
- Màu qua token CSS, không mã màu cứng; chế độ Tối dùng bảng đổi màu môn từ [US-04](US-04-subjects.md). Nền sự kiện: `color-mix` giữa màu môn và `--sf-surface`.
- Tháng: mỗi ngày tối đa 3 chấm màu môn dưới số ngày; ô cao tối thiểu 68px. Tuần, Ngày: lưới giờ, cuộn đến khoảng 07:00 khi mở, có vạch giờ hiện tại.
- Bảng chi tiết ngày (AC 7) có nút gạch đứt "Thêm lịch" **ẩn** cho tới khi làm US-12a; quick view có vùng hành động rỗng để US-12a điền Sửa và Xóa.
- Trạng thái: đang tải (khung xương nếu quá 300 ms), lỗi (alert và "Thử lại"), trống (bảng chi tiết ngày).
- Bàn phím: nút thanh công cụ là `<button>`, sự kiện focus được và mở bằng Enter. Vùng bấm tối thiểu 44px cho nút điều khiển.
- File: `Modules/Calendar/Views/Calendar/Index.cshtml`, `wwwroot/calendar/calendar.js`, `calendar.css` (không sửa CSS chung).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `CalendarEvent.OverlapsRange` các biên: kết thúc đúng lúc khoảng bắt đầu (không thuộc), bắt đầu đúng lúc khoảng kết thúc (không thuộc), bao trùm, nằm trọn trong, sự kiện độ dài 0 ở đầu và ở cuối khoảng.
- Test use case với port giả (Application): từ chối thiếu hoặc sai thứ tự `start`, `end`, khoảng dài hơn 400 ngày, thời điểm không phải UTC; gắn đúng `colorHex` từ `ISubjectLookup` giả; môn không còn thì `null`; sắp xếp.
- Integration test hai không gian ẩn danh (bắt buộc, R1): thêm sự kiện cho A bằng `AppDbContext`, B gọi API nhận mảng rỗng.
- Integration test: sự kiện cả ngày trả `...T00:00:00Z` đúng quy ước; 500 sự kiện trong một tháng trả dưới 1 giây; sự kiện nằm ngoài khoảng không có trong kết quả.
- Kiểm tay trên trình duyệt: ba chế độ, chuyển khoảng, Network chỉ có một request đúng khoảng; đổi múi giờ hệ điều hành rồi mở lại để thấy giờ đổi còn sự kiện cả ngày thì không; chưa có US-12a thì thêm dữ liệu bằng script SQL local hoặc `dotnet test` helper (không commit dữ liệu mẫu); lỗi mạng bằng DevTools Offline; Tab bàn phím; không lỗi Console.

## Ngoài phạm vi

- Tạo, sửa, xóa sự kiện (US-12a); kéo thả, đổi độ dài, cảnh báo trùng giờ (US-12b).
- Lặp hàng tuần (US-14), dải thời gian của Plan (US-13), hạn việc trên lịch (US-15), xuất `.ics` (US-16).
- Widget `TodayEvents` cho trang Hôm nay (làm cùng US-36).
- Nhớ chế độ xem lần trước, đồng bộ múi giờ Cài đặt với lịch.
