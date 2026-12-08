# US-21: Bộ thẻ

| Mục | Giá trị |
|---|---|
| Module | Cards |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Người phụ trách | dangquanganh-0909 (Quang Anh) |
| Issue | #40 |
| Phụ thuộc | US-02 (không gian ẩn danh), US-04 (`ISubjectLookup`, `SubjectPicker`, `ISubjectUsageSource`); việc nền nhỏ của Thịnh: hàm đổi ngày học về mốc UTC (xem bảng quyết định) |

## Bối cảnh

Thẻ ghi nhớ là một trong hai trụ của sản phẩm (cùng Pomodoro). Trước khi có thẻ cần có **bộ thẻ** để gom theo môn hoặc chủ đề. US này làm trang `/the` liệt kê bộ thẻ với ba con số của từng bộ. Thẻ nằm trong bộ ([US-22](US-22-cards-crud.md)), thuật toán ôn ([US-24a](../ba/04-user-stories.md), Sprint 2) chưa có, nên US này chỉ đếm, không lập lịch.

## User story

Là học sinh, tôi muốn tạo các bộ thẻ theo môn hoặc chủ đề để gom tài liệu ôn tập (từ vựng, công thức, định nghĩa) của mình.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Ngưỡng "thuộc" | Thẻ đã học có `IntervalDays >= 21` là **thuộc**. Hằng số `CardRules.MatureIntervalDays = 21` đặt ở Domain của Cards (theo quy ước "mature" của Anki). Spec US-24a của Thịnh có thể đổi giá trị nhưng phải giữ **một hằng số duy nhất** và cập nhật tài liệu này. Chốt điểm mở "Ngưỡng thuộc" ở [ui-ux-spec.md](../ux/ui-ux-spec.md). |
| Cách đếm | Cho mỗi bộ: **Mới** = thẻ `State = New`. **Đang học** = `State` khác `New` và `IntervalDays < 21`. **Thuộc** = `State` khác `New` và `IntervalDays >= 21`. **Đến hạn hôm nay** = `State` khác `New` và `DueAt` trước 00:00 của ngày học kế tiếp (tính theo múi giờ của chủ sở hữu, R2 và R3; thẻ trễ hạn cũng tính). Thẻ Mới **không** tính vào "đến hạn" (chúng vào hàng đợi theo hạn mức `NewPerDay` ở US-24b). Mới + Đang học + Thuộc luôn bằng tổng số thẻ. |
| Đổi hợp đồng API | `DeckCounts` thêm trường `mature` (số nguyên, bắt buộc) để vẽ thanh phân bố thuộc / đang học / mới. Sửa [schemas/cards.yaml](../api/schemas/cards.yaml) trong PR của US này (kèm mô tả bốn trường như trên). Tổng số thẻ của bộ = `new + learning + mature`, không thêm trường tổng. |
| Mốc ngày | Cần `LearningDay.StartUtc(TimeZoneInfo)` (mốc UTC của 00:00 ngày học) trong `StudyFlow.Domain.SharedKernel`. Hàm là phương thức thể hiện `new LearningDay(date).StartUtc(zone)`, đã có sẵn trên `main` (kèm test biên và đổi giờ mùa hè; ngày đổi giờ dài 23 hoặc 25 giờ); US-21 và US-27 cùng dùng. Hạn đến hạn là `LearningDay.From(now, tz)` cộng 1 ngày rồi `StartUtc`. |
| Tên bộ | Chuẩn hóa như tên môn ([US-04](US-04-subjects.md): NFC, cắt và gộp khoảng trắng, 1 đến 100 ký tự). **Cho phép trùng tên** (chỉ mục `(OwnerId, Name)` của bảng không duy nhất). |
| Hạn mức mỗi ngày | `newPerDay` 0 đến 1.000 (mặc định 20), `reviewPerDay` 0 đến 10.000 (mặc định 200) theo hợp đồng. Form ẩn trong mục "Tùy chọn ôn tập" thu gọn. Việc dùng hạn mức là của US-24b. |
| Số thẻ theo môn | Cards hiện thực `ISubjectUsageSource` (`Kind = Cards`): số thẻ của các bộ gắn từng môn. Đăng ký trong `AddCardsModule()`. |
| Nút "Ôn ngay" | Ẩn ở US này (màn ôn là US-24b). Hàng đáy thẻ bộ chỉ hiện chữ trạng thái. |

## Tiêu chí chấp nhận (AC)

1. **Given** không gian chưa có bộ thẻ **When** mở `/the` **Then** thấy trạng thái trống (icon lớn, "Chưa có bộ thẻ", gợi ý, nút "Tạo bộ thẻ").
2. **Given** modal tạo bộ **When** nhập tên (bắt buộc), mô tả (tùy chọn), môn (tùy chọn) rồi lưu **Then** bộ xuất hiện ngay trên trang **không tải lại**, ba số là 0 / 0 / 0.
3. **Given** tên rỗng, dài hơn 100 ký tự, mô tả dài hơn 500, hạn mức ngoài khoảng, hoặc môn không thuộc không gian **When** lưu **Then** lỗi hiện dưới đúng ô, không tạo.
4. **Given** một bộ **When** sửa tên, mô tả, môn hoặc hạn mức rồi lưu **Then** thẻ bộ cập nhật không tải lại; các thẻ trong bộ không đổi.
5. **Given** bộ có 240 thẻ **When** bấm Xóa **Then** hộp xác nhận nêu "Bộ thẻ này có 240 thẻ sẽ bị xóa", Hủy nhận focus trước; xác nhận thì bộ, toàn bộ thẻ và lịch sử ôn của nó biến mất.
6. **Given** bộ có 10 thẻ Mới, 5 thẻ khoảng hẹn 6 ngày, 3 thẻ khoảng hẹn 30 ngày (trong đó 2 thẻ hẹn 6 ngày và 1 thẻ hẹn 30 ngày đã đến hạn) **When** xem `/the` **Then** thẻ bộ ghi 10 mới, 5 đang học, 3 thuộc, 3 đến hạn, và thanh phân bố chia đúng ba đoạn **kèm chữ** "thuộc / đang học / mới" với số.
7. **Given** múi giờ chủ sở hữu `Asia/Ho_Chi_Minh` **When** một thẻ có `DueAt` 23:30 giờ địa phương hôm nay và một thẻ 00:30 ngày mai **Then** chỉ thẻ đầu tính là đến hạn hôm nay (R3, kiểm đúng biên 23:59 và 00:00).
8. **Given** nội dung tên và mô tả bằng tiếng Việt có dấu, tiếng Nhật, công thức (ví dụ `H₂O`, `E = mc²`) **When** lưu rồi tải lại **Then** hiển thị nguyên vẹn; giao diện không giả định ngôn ngữ nào.
9. **Given** hai không gian ẩn danh **When** A tạo bộ **Then** B không thấy; `GET/PUT/DELETE /api/decks/{id của A}` từ B là `404`; B gửi `subjectId` của A thì `400`.
10. **Given** bộ gắn một môn **When** hiển thị **Then** thẻ bộ ghi "Tên môn, N thẻ"; **When** môn bị xóa **Then** bộ còn nguyên và hiện không kèm môn; **When** mở `/mon-hoc` **Then** số thẻ của môn bằng tổng thẻ các bộ gắn môn đó.
11. **Given** `GET /api/decks` **When** có nhiều bộ **Then** sắp theo tên không phân biệt hoa thường, theo văn hóa `vi-VN` (cùng quy tắc với môn), và số liệu của mọi bộ lấy bằng **một** truy vấn gom nhóm (không đếm từng bộ một).

## API

Khớp [paths/cards.yaml](../api/paths/cards.yaml); riêng `DeckCounts.mature` là thay đổi hợp đồng nói ở trên.

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/decks` | Mọi bộ thẻ, mỗi bộ kèm `counts` (`new`, `learning`, `mature`, `due`). |
| POST | `/api/decks` | Tạo. `201` kèm `Location`; `400`. |
| GET | `/api/decks/{id}` | Xem một bộ. `404`. |
| PUT | `/api/decks/{id}` | Sửa kể cả `newPerDay`, `reviewPerDay` (thay toàn bộ). `400`, `404`. |
| DELETE | `/api/decks/{id}` | Xóa kéo theo thẻ và lịch sử ôn. `204`, `404`. |

Phần quản lý thẻ trong bộ (`/api/decks/{deckId}/cards`, `/api/cards/{id}`) là US-22; nhập hàng loạt là US-23.

## Dữ liệu

- Bảng `Decks` đã có (`Name`, `Description`, `SubjectId`, `NewPerDay`, `ReviewPerDay`). **Không có migration.**
- Số liệu không lưu, tính bằng truy vấn nhóm theo `DeckId` trên `Cards` (chỉ mục `(OwnerId, DeckId, DueAt)` và `(OwnerId, State, DueAt)` đã có).
- Quy tắc đếm là hàm thuần ở Domain (`DeckCounts.From(...)` nhận danh sách trạng thái thẻ và mốc ngày), truy vấn SQL viết cùng điều kiện; test tích hợp so hai bên trên cùng dữ liệu.
- Xóa bộ: `CASCADE` xuống `Cards` rồi `ReviewLogs` (đã có ở DB). `StudyLogs` không bị xóa (R4).

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Thẻ"; [components.md](../ux/components.md), mục "Bộ thẻ và thẻ" (DeckCard).

- Lưới DeckCard: ô icon 44px, tên (h2 17px), dòng "Tiếng Anh, 120 thẻ", thanh phân bố 8px ba đoạn có chữ kèm số, đáy ngăn bằng viền với dòng "17 thẻ đến hạn" hoặc "Không còn thẻ đến hạn hôm nay" (lệch nhẹ bản mẫu vì chưa biết người dùng đã ôn hôm nay hay chưa). Nút Sửa và Xóa dạng icon 44px có `aria-label`.
- Tên bộ là liên kết tới `/the/{id}` (trang của US-22). Trước khi US-22 merge liên kết này chưa hoạt động; chấp nhận được vì cùng Sprint.
- Nút "Nhập hàng loạt" (US-23) và "Ôn ngay" (US-24b) **chưa hiện**.
- Modal tạo/sửa: "Tên bộ (bắt buộc)", "Mô tả", `SubjectPicker`, mục thu gọn "Tùy chọn ôn tập" (thẻ mới mỗi ngày, thẻ ôn mỗi ngày). Modal xóa theo mẫu xác nhận chung.
- Ba trạng thái: đang tải (khung xương), trống, lỗi tải (alert và "Thử lại"). Lỗi ghi: toast không tự tắt.
- Chữ tiếng Việt, icon qua IconTagHelper, không emoji. File: `Modules/Cards/Views/Cards/Index.cshtml`, `wwwroot/cards/decks.js`, `cards.css`. JS dùng `textContent` cho tên và mô tả.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `DeckCounts.From` (đủ nhóm, ranh giới đúng 20 và 21 ngày, thẻ New không tính "đến hạn", thẻ trễ hạn tính, `DueAt` đúng bằng mốc ngày kế tiếp thì **không** tính); chuẩn hóa tên bộ; khoảng của `newPerDay`, `reviewPerDay`.
- Test use case với port giả (Application): tạo, sửa, xóa bộ; môn không tồn tại thì `ValidationFailedException`; xóa không có thì `NotFoundException`; mốc ngày tính từ `IClock` giả và múi giờ giả của `IOwnerSettings`.
- Integration test hai không gian ẩn danh (bắt buộc, R1): như AC 9, kèm `ISubjectUsageSource` chỉ đếm thẻ của không gian hiện tại.
- Integration test đếm: dữ liệu AC 6 và AC 7 chèn trực tiếp vào DB, so `GET /api/decks` với kỳ vọng; xóa bộ thì thẻ và `ReviewLogs` mất, `StudyLogs` còn; xóa môn thì `SubjectId` của bộ về `NULL`.
- Kiểm tay trên trình duyệt: AC 1 đến 5, 8, 10; mở cửa sổ ẩn danh để thấy không gian khác trống; Tab và Esc trong modal; không lỗi Console.

## Ngoài phạm vi

- Quản lý thẻ trong bộ (US-22), nhập hàng loạt (US-23), lịch SM-2 và màn ôn (US-24a, US-24b), ôn tất cả đến hạn (US-25).
- Thư mục lồng nhau, chia sẻ bộ thẻ, xuất bộ thẻ, ảnh hoặc âm thanh trên thẻ.
- Trần số bộ thẻ (R9 không liệt kê, US-07 xét sau).
