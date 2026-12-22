# US-28: Pomodoro

| Mục | Giá trị |
|---|---|
| Module | Focus |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #43 |
| Phụ thuộc | US-04 (`SubjectPicker`), US-27 (`POST /api/studylogs`, `GET /api/studylogs/summary`), US-02 (`GET /api/settings` cho mục tiêu ngày) |

## Bối cảnh

Pomodoro là cách chính để sinh giờ học, và giờ học là nguồn của streak ([US-37](../ba/04-user-stories.md)) và thống kê. Đồng hồ chạy hoàn toàn ở trình duyệt, chỉ gọi máy chủ để ghi phút học khi xong một chu kỳ. Điểm khó là **độ chính xác khi đổi tab, tải lại trang, hoặc tab bị trình duyệt làm chậm** (REL-6), nên spec này quy định rõ cách tính giờ.

## User story

Là học sinh, tôi muốn có đồng hồ Pomodoro (mặc định 25 phút học, 5 phút nghỉ) gắn với một môn để tập trung học và tự ghi giờ học.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Nguồn thời gian | Thời gian còn lại luôn tính bằng `endAt - Date.now()`. **Không** đếm số lần tick của `setInterval`; `setInterval` (khoảng 250 ms) hoặc `requestAnimationFrame` chỉ để vẽ lại. Mọi phép tính nằm trong hàm thuần nhận `now` làm tham số để kiểm bằng tay và sau này kiểm bằng test tự động. |
| Lưu trạng thái | `localStorage` khóa `studyflow.pomodoro.v1`: chế độ, trạng thái (`idle`, `running`, `paused`), `endAt` (mili giây), `remainingMs` khi tạm dừng, thời gian học đã tích lũy của phiên, `cycle`, `sessionKey`, `subjectId`, `taskId`. Tải lại trang dựng lại đúng trạng thái. Hỗ trợ deep-link `/tap-trung?taskId={id}&subjectId={id}` khi đồng hồ đang `idle`. |
| Hết hạn lúc vắng mặt | Khi mở trang mà `endAt` đã qua: trễ **không quá 5 phút** thì hoàn tất phiên bình thường (ghi và chuyển pha); trễ hơn thì **hủy phiên, không ghi** và báo "Phiên trước đã hết hạn khi bạn không mở trang". Tránh ghi giờ học không có thật khi người dùng đóng tab rồi bỏ đi. |
| Phút ghi vào StudyLog | `round(thời gian học thực tế / 60 giây)`, **không tính lúc tạm dừng**. Hết giờ trọn vẹn thì bằng đúng số phút đặt. Dưới 30 giây (làm tròn ra 0) thì không ghi. Tối đa 240. |
| "Bỏ qua" và "Đặt lại" | Theo #123: khi đang chạy hoặc tạm dừng, cả hai nút đều yêu cầu xác nhận. **Bỏ qua** chuyển pha, **Đặt lại** về đầu pha; cả hai không ghi StudyLog. Chỉ phiên học hết giờ tự nhiên mới ghi và được tính vào chu kỳ. Đổi chế độ khi đã học từ 60 giây vẫn cần xác nhận. |
| `sessionKey` | `pomodoro-<UUID>` sinh bằng `crypto.randomUUID()` lúc bắt đầu pha Học đầu tiên của phiên, giữ cho tới khi ghi xong hoặc hủy. Nhờ idempotent (R4), gửi lại nhiều lần an toàn. |
| Ghi thất bại | Lỗi mạng hoặc `5xx` hoặc `429`: đẩy vào hàng đợi `studyflow.pomodoro.pending` trong `localStorage`, tự gửi lại khi tải trang và mỗi 30 giây khi trang còn mở. `400` ở `subjectId` hoặc `taskId` (môn/việc đã bị xóa): bỏ trường không hợp lệ rồi gửi lại để không mất phút học. Các `400` khác: bỏ khỏi hàng đợi và hiện toast lỗi. |
| Chuyển pha | Hết pha thì tự chuyển sang pha kế ở trạng thái **sẵn sàng (chưa chạy)**, người dùng bấm Bắt đầu. Sau mỗi `N` phiên học (mặc định 4) là nghỉ dài, rồi đếm lại từ 1. Chỉ cập nhật số phiên sau pha nghỉ nối tiếp một phiên học đủ thời lượng ghi StudyLog. Chọn thủ công pha nghỉ không đổi số phiên. |
| Chuông | Tạo bằng Web Audio (`AudioContext`, hai đến ba tiếng bíp), **không dùng tệp âm thanh** (không rủi ro bản quyền, không tệp tĩnh). Trình duyệt chỉ cho phát sau thao tác người dùng: khởi tạo và `resume()` `AudioContext` khi bấm Bắt đầu hoặc khi người dùng bấm chuột hay phím lần đầu sau khi khôi phục đồng hồ đang chạy và chưa tắt tiếng. Có nút tắt tiếng, nhớ lựa chọn. |
| Tiêu đề tab | Đang chạy: `[24:35] Học - StudyFlow`; hết giờ: `Hết giờ - StudyFlow` cho tới khi người dùng quay lại tab hoặc thao tác. |
| Cài đặt Pomodoro | Lưu ở `localStorage` (không lên máy chủ; Cài đặt cá nhân ở US-05 chỉ gồm tên, mục tiêu, ngưỡng, múi giờ). Học 1 đến 120 phút (mặc định 25), nghỉ ngắn 1 đến 60 (5), nghỉ dài 1 đến 120 (15), số phiên trước nghỉ dài 1 đến 10 (4). Báo lỗi ngay khi nhập và chỉ lưu giá trị hợp lệ khi xác nhận thay đổi ô. Đổi khi đang chạy chỉ áp dụng từ pha kế. |
| Hai tab cùng mở | Không đồng bộ (US-30 làm sau). Nếu cả hai cùng hoàn tất, `sessionKey` giống nhau nên chỉ ghi một dòng. |
| "Phiên hôm nay" | Khối này hiện **tổng** "Hôm nay 42 / 60 phút" từ `summary` và `dailyGoalMin`. Dùng `timeZone` của không gian từ `GET /api/settings` để xác định ngày học (R3), kể cả khi múi giờ trình duyệt khác. Khi qua ngày học mới trong lúc trang đang mở, tự tải tổng của ngày mới. |

## Tiêu chí chấp nhận (AC)

1. **Given** vào `/tap-trung` **When** trang tải xong **Then** thấy đồng hồ đếm ngược lớn (mặc định 25:00) trong vòng tiến độ, ba chế độ Học / Nghỉ ngắn / Nghỉ dài, chip chọn môn, dòng "Phiên 1 / 4 trước khi nghỉ dài" và "Hôm nay X / Y phút".
2. **Given** đồng hồ sẵn sàng **When** bấm Bắt đầu, Tạm dừng, Tiếp tục, Bỏ qua, Đặt lại **Then** mỗi nút hoạt động đúng như bảng quyết định; nút chính đổi chữ Bắt đầu, Tạm dừng, Tiếp tục.
3. **Given** đồng hồ đang chạy **When** đổi sang tab khác 2 phút rồi quay lại, hoặc để tab nền bị trình duyệt làm chậm **Then** thời gian còn lại đúng theo giờ thật, sai lệch không quá 1 giây.
4. **Given** đồng hồ đang chạy **When** tải lại trang (F5) hoặc mở lại trong cùng trình duyệt **Then** tiếp tục đúng thời gian còn lại, đúng chế độ, môn và số phiên; **Given** đã tạm dừng **Then** vẫn tạm dừng đúng phần còn lại.
5. **Given** pha Học chạy hết giờ **When** về 0 **Then** phát chuông, tiêu đề tab đổi thành "Hết giờ", đồng hồ chuyển sang pha nghỉ (sẵn sàng), và một `StudyLog` được ghi (`type` Focus, phút đúng số đặt, `subjectId` là môn đang chọn, `endedAtUtc` là lúc hết giờ), tổng "Hôm nay" tăng đúng số phút, và hiện thông báo số phút đã ghi sau khi API xác nhận thành công.
6. **Given** đã chọn môn (SubjectPicker, có thể tạo nhanh môn mới) **When** hết một phiên **Then** phiên ghi cho môn đó; không chọn môn thì ghi không gắn môn; lựa chọn môn được nhớ sau khi tải lại trang.
7. **Given** Tùy chỉnh (phút học, nghỉ ngắn, nghỉ dài, số phiên trước nghỉ dài) **When** nhập giá trị hợp lệ **Then** áp dụng cho pha kế và được nhớ; giá trị ngoài khoảng bị chặn với thông báo ngay dưới ô.
8. **Given** pha đang chạy hoặc tạm dừng **When** bấm Bỏ qua hoặc Đặt lại **Then** hiện hộp xác nhận; Hủy giữ nguyên phiên, xác nhận chuyển pha hoặc đặt lại mà không ghi StudyLog.
9. **Given** gửi ghi lỗi do mất mạng **When** mạng có lại hoặc tải lại trang **Then** bản ghi được gửi lại tự động và chỉ có đúng **một** dòng StudyLog cho phiên đó (kể cả khi bấm hoàn tất nhiều lần hoặc hai tab).
10. **Given** mở trang khi phiên đã hết hạn lúc vắng mặt **When** trễ không quá 5 phút **Then** phiên được ghi; trễ hơn thì không ghi và có thông báo.
11. **Given** môn đang chọn bị xóa ở tab khác **When** hết phiên và ghi **Then** phiên vẫn được ghi, không kèm môn.
12. **Given** người dùng không cho phép phát âm thanh hoặc tắt tiếng **When** hết giờ **Then** vẫn đổi tiêu đề tab và hiện thông báo trong trang (không phụ thuộc chuông).
13. **Given** trang Tập trung **When** kiểm tra **Then** có đúng một `h1`, mọi nút có nhãn truy cập, thao tác chính dùng được bằng bàn phím, vùng bấm tối thiểu 44px, vòng tiến độ có chữ thay thế (số phút còn lại), không lỗi Console.
14. **Given** người dùng có việc chưa hoàn thành **When** chọn việc ở ô "Việc đang làm (tùy chọn)" (tải từ `GET /api/tasks/open`, lọc theo môn đang chọn) hoặc mở từ nút `Tập trung` trên `/viec` (`/tap-trung?taskId={id}&subjectId={id}`) **Then** `taskId` được lưu cùng trạng thái đồng hồ, gửi kèm trong `POST /api/studylogs` khi hết phiên học tự nhiên, và hiện lời nhắc gọn kèm nút "Đánh dấu đã xong" (`PATCH /api/tasks/{id}/toggle`) ngay trên trang Tập trung.

## API

Thêm `GET /api/tasks/open` (module Tasks) và gọi lại các endpoint đã có của spec khác:

| Method | Đường dẫn | Dùng để |
|---|---|---|
| POST | `/api/studylogs` | Ghi phiên khi xong pha Học ([US-27](US-27-studylog.md)). |
| GET | `/api/studylogs/summary?from=&to=&groupBy=day` | Lấy tổng phút hôm nay. `from` và `to` cùng là ngày hiện tại theo `timeZone` của không gian, định dạng `YYYY-MM-DD`. |
| GET | `/api/settings` | Lấy `dailyGoalMin` và `timeZone` ([US-02](US-02-anonymous-space.md)). |
| GET | `/api/tasks/open` | Lấy danh sách rút gọn việc chưa hoàn thành (lọc tùy chọn theo `subjectId`) để gắn vào phiên Pomodoro. |
| PATCH | `/api/tasks/{id}/toggle` | Đánh dấu hoàn thành việc ngay sau khi kết thúc phiên tập trung. |

Máy chủ **không giữ trạng thái đồng hồ**.

**Giới hạn đã biết (#68):** Nếu `endedAtUtc` do máy khách gửi vượt giờ máy chủ hơn 5 phút, StudyLog trả `400` tại `endedAtUtc` theo US-27. Pomodoro báo lỗi và bỏ bản ghi khỏi hàng đợi theo quy tắc xử lý `400`. Phiên bản này chưa bù lệch đồng hồ máy khách.

## Dữ liệu

Không có bảng hay migration mới. Chỉ ghi vào `StudyLogs` qua API của US-27. Trạng thái đồng hồ, cài đặt Pomodoro và hàng đợi gửi lại nằm ở `localStorage` của trình duyệt.

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Tập trung"; [components.md](../ux/components.md), mục "Đồng hồ Pomodoro". Bản mẫu `docs/ux/prototype/Focus.dc.html` đếm bằng `setInterval`: **đừng chép cách đếm đó**, chỉ chép bố cục.

- Hai cột từ `lg`: thẻ đồng hồ (rộng gấp đôi) và cột phải "Hôm nay X / Y phút". Thẻ nhạc để Sprint 3 (US-32 đến US-34); không vẽ khung rỗng.
- Thẻ đồng hồ: SegmentedControl ba chế độ, vòng tiến độ SVG 260px, số đếm ngược 60px đậm `tabular-nums`, dòng pha ("Sẵn sàng", "Đang tập trung", "Đang nghỉ", "Tạm dừng"), nút Đặt lại (tròn 48px), nút chính (cao 56px), nút Bỏ qua (tròn 48px), chip môn (SubjectPicker), dòng "Phiên 3 / 4". Nút icon có `aria-label` ("Đặt lại", "Bỏ qua").
- Mục "Tùy chỉnh" thu gọn: bốn ô số, nút tắt tiếng.
- Chỉ đọc số cho trình đọc màn hình khi đổi pha (vùng `aria-live="polite"`), không đọc từng giây.
- Trạng thái: đang tải tổng hôm nay (khung xương nhỏ, lỗi thì hiện thông báo và nút Thử lại, đồng hồ vẫn dùng được), lỗi ghi (toast không tự tắt kèm ghi chú "sẽ tự gửi lại"), xác nhận bỏ phiên.
- File: `Modules/Focus/Views/Focus/Index.cshtml`, `wwwroot/focus/pomodoro-core.js` (hàm thuần: tính còn lại, chuyển pha, tích lũy phút), `pomodoro.js` (giao diện, `localStorage`, gửi API), `focus.css`. Không `innerHTML` với dữ liệu người dùng (tên môn).
- Nút "Bắt đầu Pomodoro" ở trang Hôm nay (US-36) chỉ là liên kết tới `/tap-trung`; không làm ở US này.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code. Phần lõi giờ là JavaScript nên tách ở `pomodoro-core.js` thành hàm thuần (nhận `now`), để khi nhóm thêm bộ test JS thì kiểm được ngay; trong Sprint này kiểm bằng kịch bản tay dưới đây (ghi kết quả từng dòng vào PR).

- Unit test (Domain), test use case (Application): không có (không có logic server mới). Phần ghi nằm ở US-27.
- Integration test hai không gian ẩn danh: không thêm dữ liệu mới nên không áp dụng; US-27 đã có.
- Integration test trang: `GET /tap-trung` trả `200`, có đúng một `h1`, có thẻ `SubjectPicker`, tham chiếu `pomodoro.js`.
- Kịch bản kiểm tay (bắt buộc, theo AC):

| # | Thao tác | Kỳ vọng |
|---|---|---|
| T1 | Đặt học 1 phút, Bắt đầu, chờ hết | Chuông, tiêu đề đổi, chuyển nghỉ, đúng một dòng `StudyLog` 1 phút (xem Network) |
| T2 | Chạy rồi chuyển sang tab khác 90 giây | Quay lại còn đúng giờ thật (sai lệch tối đa 1 giây) |
| T3 | Chạy rồi F5 ba lần | Giờ, chế độ, môn, số phiên giữ nguyên |
| T4 | Tạm dừng 30 giây rồi Tiếp tục | Thời gian tạm dừng không bị trừ |
| T5 | Ngắt mạng bằng DevTools, hết giờ, bật mạng, F5 | Có đúng một dòng, không trùng |
| T6 | Chạy 1 phút rồi đóng tab, mở lại sau 2 phút; mở lại sau 10 phút | Trường hợp đầu ghi bình thường, trường hợp sau hủy kèm thông báo |
| T7 | Bỏ qua hoặc Đặt lại ngay sau khi bắt đầu, sau 29 giây, 30 giây, 59 giây và 10 phút; thử khi tạm dừng. | Hộp xác nhận xuất hiện; Hủy giữ phiên; xác nhận không ghi StudyLog. |
| T8 | Xóa môn đang chọn ở tab khác rồi hết giờ | Vẫn ghi, không kèm môn |
| T9 | Tab nền tắt tiếng; trình duyệt chặn âm thanh | Vẫn đổi tiêu đề và có thông báo trong trang |
| T10 | Cửa sổ ẩn danh | Không gian khác, tổng hôm nay bắt đầu từ 0 |

- Kiểm tra bằng bàn phím (Tab qua mọi nút, Space hoặc Enter kích hoạt), laptop 1024px không tràn ngang, Sáng và Tối khi có US-09, không lỗi Console.
- Khi múi giờ trình duyệt và `timeZone` của không gian cho hai ngày khác nhau, kiểm tra `from` và `to` trong Network cùng là ngày học của không gian và khối "Hôm nay" hiển thị tổng phút của ngày đó (AC1, AC5).

## Ngoài phạm vi

- Timer, Stopwatch (US-29); đồng hồ thu gọn ở mọi trang và đồng bộ giữa các tab (US-30); thông báo hệ thống (US-31).
- Nhạc và trình phát YouTube (US-32 đến US-34).
- Danh sách "Phiên hôm nay" (cần endpoint liệt kê phiên, chưa có trong hợp đồng).
- Tự bắt đầu pha kế, lưu cài đặt Pomodoro lên máy chủ.
