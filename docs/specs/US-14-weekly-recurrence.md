# US-14: Lặp lịch hàng tuần

| Mục | Giá trị |
|---|---|
| Module | Calendar |
| Ưu tiên | Should |
| Story point | 3 |
| Sprint | Sprint 3 |
| Người phụ trách | dtc235140044 (Hiếu) |
| Issue | #104 |
| Phụ thuộc | US-11, US-12a, US-12b (đã merge); làm sau US-13 (Must) |

## Bối cảnh

Học sinh có thời khóa biểu lặp cố định hàng tuần trong cả học kỳ (ví dụ Toán sáng Thứ 2 và Thứ 4 đến hết tháng 5). Thay vì nhập tay hàng chục sự kiện rời rạc, người dùng cần nhập một lần với quy tắc lặp hàng tuần và xem đúng trên cả 3 chế độ Ngày/Tuần/Tháng lẫn widget Lịch hôm nay.

## User story

Là học sinh, tôi muốn tạo sự kiện lặp lại hàng tuần để nhập thời khóa biểu một lần cho cả học kỳ.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Cú pháp RRULE (R8) | Chỉ chấp nhận tập con chuẩn hóa: `FREQ=WEEKLY;BYDAY=<danh-sách-thứ>;UNTIL=<YYYYMMDD>T235959Z` hoặc `FREQ=WEEKLY;BYDAY=<danh-sách-thứ>;COUNT=<N>`. Danh sách thứ gồm 1 đến 7 mã không trùng trong `{MO,TU,WE,TH,FR,SA,SU}`. Bắt buộc có **đúng một** trong `UNTIL` hoặc `COUNT` (không chấp nhận lặp vô hạn để tránh nổ chuỗi). Giới hạn an toàn: `COUNT` từ 1 đến 200; `UNTIL` không trước ngày bắt đầu sự kiện và cách ngày bắt đầu tối đa 730 ngày (2 năm). |
| Múi giờ & đổi giờ mùa hè (DST) | `WeeklyRrule` là lớp thuần trong `Domain/Modules/Calendar`. Khi mở rộng một sự kiện có giờ (`AllDay == false`) theo `TimeZoneInfo` của chủ sở hữu (`IOwnerSettings`): đổi `StartUtc` sang giờ địa phương để lấy `TimeOnly` và thời lượng `EndUtc - StartUtc`; với từng ngày hợp lệ của `BYDAY`, ghép ngày đó với `TimeOnly` địa phương rồi đổi lại về UTC. Nếu giờ địa phương rơi vào khoảng trống DST (spring-forward), dịch tiến sang phút hợp lệ ngay sau khoảng trống; nếu mơ hồ (fall-back), lấy lần đầu tiên. Sự kiện cả ngày (`AllDay == true`) mở rộng theo ngày nổi `00:00:00Z`, giữ nguyên số ngày `EndUtc - StartUtc`. |
| Mở rộng theo khoảng `[start, end)` | `ListCalendarOccurrences` truy vấn mọi sự kiện thường giao `[start, end)` **cộng thêm** các sự kiện có `Rrule != null` và `StartUtc < end`, rồi mở rộng trong bộ nhớ bằng `WeeklyRrule.Expand(...)` chỉ giữ các lần xuất hiện giao `[start, end)`. Mỗi lần xuất hiện trả `recurring: true` và cùng `eventId` của sự kiện gốc. |
| Trùng giờ (US-12b) | Chuyển logic kiểm trùng giờ sang chạy trên **danh sách lần xuất hiện đã mở rộng** (không chỉ theo `EventId`), để nếu buổi Thứ 2 bị trùng giờ nhưng buổi Thứ 4 không trùng thì chỉ buổi Thứ 2 mang `overlaps: true`. |
| Widget Lịch hôm nay (US-36) | `GetTodayEvents` cũng mở rộng các sự kiện lặp cho ngày học hiện tại theo múi giờ người dùng, để lịch lặp xuất hiện đúng trên trang Hôm nay. |
| Sửa, kéo thả và xóa (R8) | Phạm vi bản này **áp dụng cho cả chuỗi** (chưa hỗ trợ ngoại lệ từng buổi). Mở xem nhanh sự kiện lặp hiện nhãn "Lặp hàng tuần (T2, T4...)". Bấm Sửa nạp lại đúng quy tắc lặp; bấm Xóa hiện xác nhận ghi rõ "Xóa toàn bộ chuỗi sự kiện lặp này?". Khi kéo thả/kéo giãn một buổi lặp trên lịch: đổi giờ/thời lượng của sự kiện gốc (cả chuỗi dịch theo) và hiện toast "Đã cập nhật giờ cho cả chuỗi lặp". |
| Kiểm tra đầu vào | `EventRules` bỏ quy tắc chặn `rrule != null` ở US-12a; thay bằng kiểm tra `WeeklyRrule.TryParse(rrule)` (sai trả `400` ở trường `rrule`). |
| Không migration | Cột `CalendarEvents.Rrule` (`varchar(200)`) đã có từ baseline migration. |

## Tiêu chí chấp nhận (AC)

1. **Given** mở form tạo sự kiện trên `/lich` **When** bật "Lặp hàng tuần", chọn Thứ 2 và Thứ 4, nhập ngày kết thúc (hoặc số tuần/số buổi) và lưu **Then** `POST /api/events` lưu `rrule` hợp lệ, trả `201`, và chuỗi xuất hiện đúng các Thứ 2, Thứ 4 trong giới hạn ở cả 3 chế độ Ngày, Tuần, Tháng.
2. **Given** một sự kiện lặp hàng tuần lúc 09:00 ở múi giờ có đổi giờ mùa hè (ví dụ `America/New_York`, tuần qua mốc chuyển DST) **When** gọi `GET /api/calendar/events` cho khoảng chứa tuần đó **Then** mọi lần xuất hiện đều là 09:00 giờ địa phương (UTC tự đổi tương ứng, không lệch 1 tiếng).
3. **Given** gửi `rrule` sai định dạng (ví dụ `FREQ=DAILY`, thiếu `BYDAY`, thiếu cả `UNTIL` lẫn `COUNT`, có cả hai, `COUNT > 200`, `UNTIL` trước ngày bắt đầu hoặc quá 2 năm) **When** gọi `POST`/`PUT /api/events` **Then** trả `400` ProblemDetails ở trường `rrule`.
4. **Given** sự kiện lặp Thứ 2 lúc 08:00-09:00 và một sự kiện đơn vào Thứ 2 tuần thứ hai lúc 08:30-09:30 **When** xem lịch tháng **Then** chỉ lần xuất hiện Thứ 2 tuần thứ hai có `overlaps: true`, các Thứ 2 khác `overlaps: false`.
5. **Given** bấm vào một buổi của chuỗi lặp **When** bấm Sửa và đổi tiêu đề hoặc bỏ lặp (`rrule = null`) **Then** `PUT /api/events/{id}` cập nhật cả chuỗi; **When** bấm Xóa và xác nhận (thấy rõ chữ "cả chuỗi") **Then** `DELETE /api/events/{id}` xóa toàn bộ chuỗi.
6. **Given** sự kiện lặp có buổi rơi vào hôm nay **When** mở trang Hôm nay (`/`) **Then** widget `TodayEvents` hiển thị đúng buổi học đó với giờ địa phương.
7. **Given** hai không gian ẩn danh A và B **When** A tạo chuỗi lặp **Then** B không thấy bất kỳ lần xuất hiện nào của A và không sửa/xóa được sự kiện gốc của A (`404`, R1).

## API

Dùng nguyên endpoint ở [paths/calendar.yaml](../api/paths/calendar.yaml) và [schemas/calendar.yaml](../api/schemas/calendar.yaml) (cập nhật mô tả `EventInput.rrule` bỏ câu "Chưa hỗ trợ cho tới US-14"):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/calendar/events?start=&end=` | Trả danh sách `EventOccurrence` đã mở rộng chuỗi lặp (`recurring: true`). |
| POST | `/api/events` | Tạo sự kiện kèm `rrule` tùy chọn (`201`, `400`). |
| PUT | `/api/events/{id}` | Sửa sự kiện (áp dụng cả chuỗi). |
| DELETE | `/api/events/{id}` | Xóa sự kiện (xóa cả chuỗi). |

## Dữ liệu

- Bảng `CalendarEvents` đã có cột `Rrule varchar(200)`. **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Lịch".

- Trong modal sự kiện (`wwwroot/calendar/event-form.js`): thêm phần "Lặp lại" (Không lặp / Hàng tuần); khi chọn Hàng tuần hiện 7 nút chọn thứ (T2 đến CN, vùng bấm ≥ 44px) và chọn kết thúc theo "Đến ngày" (mặc định +12 tuần) hoặc "Sau N buổi".
- Trong xem nhanh sự kiện: hiện dòng mô tả quy tắc lặp tiếng Việt (ví dụ "Hàng tuần vào T2, T4 đến 31/05/2027").
- Hộp thoại xóa ghi rõ hậu quả xóa cả chuỗi.
- Thịnh review phần xử lý múi giờ và DST trước khi merge.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `WeeklyRrule` parse hợp lệ/không hợp lệ, mở rộng theo `UNTIL` và `COUNT`, qua mốc spring-forward & fall-back của `America/New_York` và `Europe/London`, múi giờ `Asia/Ho_Chi_Minh`, sự kiện cả ngày lặp, kiểm trùng giờ trên occurrence mở rộng.
- Test use case (Application): `ListCalendarOccurrences`, `GetTodayEvents`, `CreateEvent`, `UpdateEvent` với `rrule`.
- Integration test (PostgreSQL thật): tạo chuỗi lặp, truy vấn `[start, end)`, sửa/xóa cả chuỗi, cô lập hai không gian ẩn danh (AC 7).
- Kiểm tay trên trình duyệt: tạo, xem ở 3 chế độ Ngày/Tuần/Tháng, trang Hôm nay, sửa, kéo thả, xóa cả chuỗi; cả Sáng và Tối, không lỗi Console.

## Ngoài phạm vi

- Ngoại lệ từng buổi (sửa hoặc xóa riêng một buổi trong chuỗi).
- Lặp hàng ngày, hàng tháng, hàng năm hoặc khoảng cách `INTERVAL > 1`.
- Xuất lịch `.ics` (US-16).
