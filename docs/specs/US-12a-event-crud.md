# US-12a: Sự kiện CRUD bằng form

| Mục | Giá trị |
|---|---|
| Module | Calendar |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Người phụ trách | dtc235140044 (Hiếu) |
| Issue | #39 |
| Phụ thuộc | US-11 (lịch và API đọc), US-04 (`ISubjectLookup`, `SubjectPicker`) |

## Bối cảnh

Có lịch để xem ([US-11](US-11-calendar-views.md)) nhưng chưa có cách tự đặt lịch học. US này thêm tạo, sửa, xóa sự kiện bằng form, trên cùng trang lịch, không tải lại trang. Kéo thả đổi giờ và cảnh báo trùng giờ để US-12b; lặp hàng tuần để US-14; gắn Plan để US-13.

## User story

Là học sinh, tôi muốn tạo, sửa, xóa sự kiện trên lịch bằng form để tự lập kế hoạch học của mình.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Quy tắc thời gian | Sự kiện có giờ: `endUtc` **sau hẳn** `startUtc` (chặt hơn ràng buộc DB `EndUtc >= StartUtc`, theo AC của backlog). Sự kiện cả ngày: cả hai đúng 00:00:00 UTC và `endUtc` sau `startUtc` ít nhất một ngày (quy ước "ngày trôi nổi" ở [US-11](US-11-calendar-views.md)). Server nhận mọi độ lệch múi giờ ISO 8601 và chuẩn hóa về UTC, luôn trả đuôi `Z`. |
| Form cả ngày | Hiện hai ô ngày (bắt đầu và kết thúc **tính cả ngày cuối**); client đổi sang cận trên không tính (+1 ngày) trước khi gửi, và ngược lại khi mở form sửa. |
| `planId`, `rrule` | Hợp đồng đã có hai trường này, nhưng chưa có Plan (US-13) và lặp lịch (US-14). Tới lúc đó server trả `400` nếu `planId` hoặc `rrule` khác `null` (lỗi ở đúng tên trường: "Chưa hỗ trợ"). US-13, US-14 gỡ giới hạn. Form không có hai ô này. |
| Môn | `subjectId` phải thuộc không gian hiện tại: kiểm bằng `ISubjectLookup.ExistsAsync`, sai thì `400` ở `subjectId` ("Môn không tồn tại"). Khóa ngoại DB chỉ kiểm tồn tại chứ không kiểm chủ sở hữu, nên bước này bắt buộc (R1). |
| Cập nhật | `PUT` thay toàn bộ nội dung (không vá một phần). |
| Trần | 2.000 sự kiện mỗi không gian (R9): vượt thì `LimitExceededException` thành `422`. |
| Xóa | Xóa cứng, không thùng rác, không hoàn tác ở US này. |
| Widget `TodayEvents` | Bản ghi chú kỹ thuật của backlog nhắc widget này; chuyển sang làm cùng US-36 (cùng người, cần chốt dạng widget với trang Hôm nay). |

## Tiêu chí chấp nhận (AC)

1. **Given** chế độ Tuần hoặc Ngày **When** bấm một ô giờ hoặc kéo chọn khoảng **Then** mở form với giờ đã điền (bấm một ô mặc định dài 1 giờ). **Given** chế độ Tháng **When** bấm hoặc kéo chọn các ngày, hoặc bấm "Thêm lịch" **Then** mở form (kéo các ngày thì mặc định "Cả ngày" đúng các ngày đó; nút "Thêm lịch" mặc định giờ làm tròn lên kế tiếp, dài 1 giờ).
2. **Given** form hợp lệ (tiêu đề, bắt đầu, kết thúc, môn tùy chọn, ghi chú tùy chọn) **When** bấm Lưu **Then** modal đóng, sự kiện xuất hiện ngay trên lịch **không tải lại trang**, có toast "Đã lưu"; tải lại trang (F5) vẫn còn đúng giờ.
3. **Given** tiêu đề rỗng hoặc chỉ khoảng trắng, hoặc bắt đầu không trước kết thúc, hoặc tiêu đề dài hơn 200 ký tự, ghi chú dài hơn 2.000 ký tự **When** lưu **Then** lỗi hiện dưới đúng ô ("Giờ kết thúc phải sau giờ bắt đầu"), form giữ nguyên dữ liệu, không gọi tạo.
4. **Given** bật "Cả ngày" **When** lưu **Then** ô giờ ẩn, hai ô ngày hiện; sự kiện hiện ở khu cả ngày đúng các ngày đã chọn, không lệch ngày dù đổi múi giờ máy.
5. **Given** một sự kiện **When** mở xem nhanh rồi bấm Sửa **Then** form mở với dữ liệu hiện có (đủ cả khi sự kiện nằm ngoài khoảng đang xem); sửa và Lưu thì lịch cập nhật không tải lại trang.
6. **Given** xem nhanh **When** bấm Xóa **Then** hiện hộp xác nhận nêu tên sự kiện và "Không thể hoàn tác"; Hủy thì không xóa; Xác nhận thì sự kiện biến mất khỏi lịch kèm toast "Đã xóa".
7. **Given** tạo sự kiện 08:00 ở múi giờ `Asia/Ho_Chi_Minh` **When** đọc lại bằng API **Then** `startUtc` là `...T01:00:00Z`; sau F5 vẫn hiển thị 08:00 (R2).
8. **Given** không gian đã có 2.000 sự kiện **When** tạo thêm **Then** server trả `422` và giao diện báo "Đã đạt tối đa 2.000 sự kiện. Hãy xóa bớt sự kiện cũ."
9. **Given** hai không gian ẩn danh **When** B gọi `GET`, `PUT`, `DELETE /api/events/{id của A}` **Then** nhận `404` và dữ liệu của A không đổi; sự kiện của A không hiện trên lịch của B.
10. **Given** `subjectId` của một môn thuộc không gian khác hoặc không tồn tại **When** tạo hoặc sửa **Then** trả `400` ở `subjectId`, không lưu, không để lộ môn đó có tồn tại hay không.
11. **Given** form có ô môn **When** chọn môn, hoặc gõ tên mới rồi Enter để tạo nhanh **Then** môn được chọn và sự kiện mang màu môn đó; **When** sau đó xóa môn ở `/mon-hoc` **Then** sự kiện vẫn còn và đổi sang màu mặc định.
12. **Given** lưu thất bại do mất mạng hoặc lỗi máy chủ **When** bấm Lưu **Then** toast lỗi không tự tắt, modal giữ nguyên dữ liệu đã nhập.
13. **Given** `planId` hoặc `rrule` khác `null` trong request **When** tạo hoặc sửa **Then** trả `400` như bảng quyết định.

## API

Khớp [paths/calendar.yaml](../api/paths/calendar.yaml) và [schemas/calendar.yaml](../api/schemas/calendar.yaml). Không đổi hợp đồng; ghi thêm vào mô tả `EventInput.endUtc` quy tắc "phải sau `startUtc`" và mô tả `planId`, `rrule` "chưa hỗ trợ cho tới US-13, US-14".

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/events` | Tạo. `201` kèm `Location`. `400` dữ liệu sai, `422` vượt trần. |
| GET | `/api/events/{id}` | Xem một sự kiện (dùng cho form sửa). `404`. |
| PUT | `/api/events/{id}` | Thay toàn bộ. `400`, `404`. |
| DELETE | `/api/events/{id}` | Xóa. `204` hoặc `404`. |

- `title` được cắt khoảng trắng hai đầu; `note` rỗng sau khi cắt thì lưu `null`. Không chứa NUL hay ký tự điều khiển (trừ xuống dòng trong `note`).
- Lỗi theo trường dùng khóa camelCase (`title`, `startUtc`, `endUtc`, `subjectId`, `planId`, `rrule`, `note`).

## Dữ liệu

- Bảng `CalendarEvents` đã có. **Không có migration.** Quy tắc `start < end` thực thi ở Domain và Application; không đổi ràng buộc CHECK của DB.
- `CalendarEvent` (Domain) có hàm tạo và phương thức cập nhật tự kiểm tra bất biến (tiêu đề, thứ tự thời gian, quy ước cả ngày) để mọi đường vào đều qua một chỗ.
- `UpdatedAt` do `AppDbContext` gắn khi lưu.

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Lịch"; hộp thoại xác nhận và toast ở [components.md](../ux/components.md).

- Modal form: nhãn "Tiêu đề (bắt buộc)", "Bắt đầu", "Kết thúc", công tắc "Cả ngày", `SubjectPicker`, "Ghi chú". Dùng `datetime-local` khi không cả ngày, `date` khi cả ngày; đổi qua lại giữ ngày đã chọn. Nút Lưu (primary, có spinner khi đang gửi và khóa nhấn đôi), Hủy.
- Xem nhanh: popover hoặc modal nhỏ có Sửa, Xóa (xóa qua hộp xác nhận chung). Hiện nút "Thêm lịch" trong bảng chi tiết ngày của chế độ Tháng.
- Mọi cập nhật gọi `refetchEvents()`, không tải lại trang. Không dùng `confirm()` của trình duyệt.
- Trạng thái: đang gửi (spinner), lỗi theo trường (`invalid-feedback`, `aria-invalid`, `aria-describedby`), lỗi chung (alert đầu form), lỗi mạng (toast không tự tắt).
- Bàn phím: Esc đóng modal, Enter trong ô tiêu đề gửi form, focus vào ô tiêu đề khi mở, trả focus về sự kiện hoặc nút gọi khi đóng.
- Giá trị gửi lên là UTC ISO 8601: `new Date(giá-trị-datetime-local).toISOString()`. File: `wwwroot/calendar/event-form.js` (thêm mới, không sửa chung `calendar.js` ngoài các điểm móc đã chừa ở US-11).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): bất biến của `CalendarEvent` (tiêu đề rỗng, quá dài, NUL; `end` bằng và trước `start`; cả ngày không đúng 00:00 UTC, cả ngày dài 0 ngày); chuẩn hóa tiêu đề và ghi chú.
- Test use case với port giả (Application): tạo thành công; `subjectId` không tồn tại thì `ValidationFailedException`; vượt trần 2.000 thì `LimitExceededException`; `planId` hoặc `rrule` khác `null` thì `ValidationFailedException`; sửa, xóa không có thì `NotFoundException`; offset `+07:00` được chuẩn hóa về UTC.
- Integration test hai không gian ẩn danh (bắt buộc, R1): A tạo, B `GET/PUT/DELETE` theo id đều `404`, `GET /api/calendar/events` của B rỗng; B gửi `subjectId` của A thì `400`.
- Integration test: vòng đời tạo, đọc, sửa, xóa đầy đủ; cột `StartUtc` trong DB đúng UTC; trần 2.000 (thêm 2.000 dòng bằng `AddRange` rồi `POST`); môn bị xóa thì `SubjectId` của sự kiện về `NULL` và API vẫn trả sự kiện.
- Kiểm tay trên trình duyệt: từng AC 1 đến 12 ở Chrome và một trình duyệt khác (Edge hoặc Firefox); F5 sau mỗi thao tác; tạo ở múi giờ khác rồi xem lại; Tab và Esc trong modal; chuyển cửa sổ ẩn danh để thấy không gian khác không có sự kiện; không lỗi Console.

## Ngoài phạm vi

- Kéo thả, kéo giãn, cảnh báo trùng giờ (US-12b); lặp hàng tuần (US-14); gắn Plan và dải Plan (US-13); hạn việc trên lịch (US-15); xuất `.ics` (US-16).
- Nhắc nhở trước giờ (US-31); phím tắt thêm nhanh N (US-40); hoàn tác sau khi xóa.
- Widget `TodayEvents` (làm cùng US-36).
