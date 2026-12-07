# US-22: Thẻ CRUD

| Mục | Giá trị |
|---|---|
| Module | Cards |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Người phụ trách | dangquanganh-0909 (Quang Anh) |
| Issue | #41 |
| Phụ thuộc | US-21 (bộ thẻ, `/the`, khuôn module Cards) |

## Bối cảnh

Bộ thẻ ([US-21](US-21-decks.md)) cần nội dung. US này làm trang bên trong một bộ: thêm, sửa, xóa, tìm thẻ có mặt trước và mặt sau. Thẻ mới tạo chưa có lịch ôn: lịch SM-2 (US-24a) và màn ôn (US-24b) làm ở Sprint 2, nhưng **các cột lập lịch của `Cards` phải được khởi tạo đúng ngay từ bây giờ** để Sprint 2 dùng được dữ liệu cũ.

## User story

Là học sinh, tôi muốn thêm, sửa, xóa và tìm thẻ (mặt trước/mặt sau) để chuẩn bị nội dung ôn tập.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Định dạng nội dung | Lưu **văn bản thuần**, không lưu HTML. Cú pháp nhẹ: xuống dòng được giữ nguyên; `**chữ**` là **in đậm** (cặp trên cùng một dòng, không lồng nhau); các dòng liền nhau bắt đầu bằng `- ` hoặc `* ` là một **danh sách**. Mọi thứ khác là chữ thường: ký tự như `<script>` hiện nguyên văn như chữ, **không bao giờ** được diễn giải thành HTML. |
| Hiển thị an toàn | Một hàm JS duy nhất `renderCardText(container, text)` ở `wwwroot/cards/card-text.js` dựng DOM bằng `createElement` và `textContent`, **không dùng `innerHTML`, không `Html.Raw`**. US-24b dùng lại đúng hàm này. Không cần thư viện làm sạch HTML vì không có HTML nào được lưu (đáp ứng SEC-9). Đây là cách chốt điểm "sanitize HTML nếu cho phép định dạng" của backlog. |
| Kiểm tra nội dung | Mặt trước và mặt sau: sau khi cắt khoảng trắng hai đầu phải khác rỗng; tối đa 2.000 ký tự mỗi mặt (tính sau khi cắt); không chứa NUL (PostgreSQL không lưu được ký tự này). Giữ nguyên xuống dòng bên trong (chuẩn hóa `\r\n` thành `\n`). |
| Thẻ mới | `State = New`, `Ease = 2.50`, `IntervalDays = 0`, `Reps = 0`, `Lapses = 0`, `DueAt` = thời điểm tạo lấy từ `IClock` (đến hạn ngay, theo data-dictionary). Hằng số khởi tạo nằm ở một chỗ trong Domain (`Card.CreateNew`) để US-24a dùng lại. |
| Sửa thẻ | `PUT` chỉ đổi `front` và `back`; **không đụng** `State`, `Ease`, `IntervalDays`, `Reps`, `Lapses`, `DueAt` (sửa lỗi chính tả không làm mất lịch ôn). |
| Tìm kiếm | `q` cắt khoảng trắng, tối đa 200 ký tự, so khớp **chứa** trong mặt trước hoặc mặt sau, **không phân biệt hoa thường** (`ILIKE`), có thoát các ký tự `%`, `_`, `\` của người dùng để chúng được hiểu là chữ thường. **Phân biệt dấu**: gõ "toan" không khớp "toán". Tìm không dấu là cải tiến sau (cần phần mở rộng `unaccent` của PostgreSQL và một migration). |
| Phân trang | `page` từ 1, `pageSize` mặc định 50, tối đa 200. Sắp **mới tạo trước** (`Id` giảm dần; `Id` là UUID v7 nên theo thời gian). |
| Trần | 5.000 thẻ mỗi không gian (R9, tính trên **toàn bộ** các bộ): vượt thì `LimitExceededException` thành `422`. |
| Chuyển thẻ sang bộ khác | Không có ở US này. |

## Tiêu chí chấp nhận (AC)

1. **Given** bộ chưa có thẻ **When** mở `/the/{id}` **Then** thấy trạng thái trống ("Bộ thẻ chưa có thẻ", gợi ý, nút "Thêm thẻ") và tiêu đề trang là tên bộ kèm ba số của bộ.
2. **Given** form thêm thẻ **When** nhập mặt trước và mặt sau hợp lệ rồi lưu **Then** thẻ xuất hiện đầu danh sách **không tải lại trang**; nút "Lưu và thêm tiếp" giữ modal mở, xóa nội dung, đưa focus về mặt trước.
3. **Given** mặt trước hoặc mặt sau rỗng (kể cả chỉ có khoảng trắng) hoặc dài hơn 2.000 ký tự **When** lưu **Then** lỗi hiện dưới đúng ô, không tạo thẻ.
4. **Given** nội dung có xuống dòng, `**đậm**` và các dòng `- mục` **When** lưu và hiển thị **Then** xuống dòng được giữ, chữ đậm hiện đậm, các dòng gạch đầu dòng thành danh sách; thanh công cụ "Đậm" và "Danh sách" chèn đúng dấu vào vùng đang chọn; ô xem trước dưới form khớp hiển thị cuối.
5. **Given** nội dung `<img src=x onerror=alert(1)>` hoặc `<script>alert(1)</script>` **When** lưu và hiển thị ở danh sách, form sửa và xem trước **Then** hiện đúng các ký tự đó như chữ, không có mã nào chạy, API trả lại chuỗi y nguyên.
6. **Given** thẻ vừa tạo **When** đọc bằng API **Then** `state = New`, `ease = 2.5`, `intervalDays = 0`, `reps = 0`, `lapses = 0`, `dueAt` bằng thời điểm tạo; bộ trong `/the` tăng số "Mới" thêm 1.
7. **Given** một thẻ đã có lịch ôn (dữ liệu mẫu có `IntervalDays = 6`) **When** sửa mặt trước **Then** nội dung đổi, `intervalDays`, `ease`, `reps`, `lapses`, `state`, `dueAt` giữ nguyên.
8. **Given** một thẻ **When** bấm Xóa rồi xác nhận **Then** thẻ biến mất không tải lại, số liệu bộ giảm đúng, lịch sử ôn của thẻ (nếu có) mất theo; Hủy thì không xóa.
9. **Given** bộ có hơn 50 thẻ **When** mở **Then** hiện trang đầu 50 thẻ, thanh phân trang ("Trang 1 / 3", Trước, Sau) và tổng số thẻ; chuyển trang không tải lại toàn trang.
10. **Given** ô tìm kiếm **When** gõ "ubiq" (chờ khoảng 300 ms sau phím cuối) **Then** chỉ còn thẻ có "ubiq" ở mặt trước hoặc sau, không phân biệt hoa thường; gõ `100%` tìm đúng chữ "100%" chứ không khớp mọi thẻ; không khớp thì hiện "Không có thẻ khớp" kèm nút "Xóa tìm kiếm".
11. **Given** không gian đã có 5.000 thẻ (tổng các bộ) **When** thêm thẻ **Then** `422` và giao diện báo "Đã đạt tối đa 5.000 thẻ. Hãy xóa bớt thẻ không cần."
12. **Given** hai không gian ẩn danh **When** B gọi `GET/PUT/DELETE /api/cards/{id của A}` hoặc `GET/POST /api/decks/{id bộ của A}/cards` **Then** đều `404`, dữ liệu A không đổi; tìm kiếm của B không bao giờ trả thẻ của A.
13. **Given** mất mạng hoặc lỗi máy chủ **When** lưu **Then** toast lỗi không tự tắt, modal giữ nguyên nội dung đã nhập.

## API

Khớp [paths/cards.yaml](../api/paths/cards.yaml), [schemas/cards.yaml](../api/schemas/cards.yaml). Không đổi hợp đồng; thêm vào mô tả `front` và `back`: "văn bản thuần, hỗ trợ `**đậm**` và danh sách bằng `- `, không phải HTML".

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/decks/{deckId}/cards?q=&page=&pageSize=` | Một trang thẻ của bộ (`CardPage`: `items`, `page`, `pageSize`, `totalItems`). `404` nếu bộ không có. |
| POST | `/api/decks/{deckId}/cards` | Thêm thẻ. `201` kèm `Location`; `400`; `404` (bộ); `422` (trần). |
| GET | `/api/cards/{id}` | Xem một thẻ. `404`. |
| PUT | `/api/cards/{id}` | Sửa `front`, `back`. `400`, `404`. |
| DELETE | `/api/cards/{id}` | Xóa. `204`, `404`. |

`q` dài hơn 200 ký tự hoặc `pageSize` ngoài 1 đến 200 là `400`.

## Dữ liệu

- Bảng `Cards` và `ReviewLogs` đã có. **Không có migration.** Chỉ mục `(OwnerId, DeckId, DueAt)` đã có; không thêm chỉ mục cho tìm kiếm (trần 5.000 thẻ nên quét tuần tự chấp nhận được).
- Truy vấn tìm kiếm dùng `EF.Functions.ILike` với mẫu đã thoát, **không dùng SQL thô** (R1, AGENTS.md).
- Đếm trần 5.000 là một truy vấn đếm trong cùng use case trước khi thêm.
- Xóa thẻ: `CASCADE` xuống `ReviewLogs` (đã có ở DB).

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Thẻ"; phân trang ở [components.md](../ux/components.md), mục "Phân trang và danh sách dài".

- Trang `/the/{id}`: tên bộ (h1), ba số, nút "Thêm thẻ" (primary). Ô tìm kiếm có nhãn. Danh sách dạng bảng nhẹ: mặt trước, mặt sau (cắt hai dòng, đầy đủ trong form sửa), nhãn trạng thái ("Mới", "Đang học", "Thuộc" theo [US-21](US-21-decks.md)), ngày đến hạn, nút Sửa và Xóa dạng icon 44px có `aria-label`.
- Modal thẻ: hai ô nhiều dòng "Mặt trước (bắt buộc)" và "Mặt sau (bắt buộc)", đếm ký tự khi gần 2.000, thanh công cụ hai nút "Đậm" (`type-bold`) và "Danh sách" (`list-ul`), vùng xem trước. Nút "Lưu", "Lưu và thêm tiếp", "Hủy".
- Nút "Nhập hàng loạt" (US-23) và "Ôn ngay" (US-24b) chưa hiện.
- Ba trạng thái: đang tải (khung xương), trống (bộ chưa có thẻ; tìm không có kết quả), lỗi tải (alert và "Thử lại").
- `wwwroot/cards/card-text.js` là hàm hiển thị dùng chung; `cards.js` cho trang. Không `innerHTML` với dữ liệu người dùng.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `Card.CreateNew` (giá trị khởi tạo), kiểm tra nội dung (rỗng, chỉ khoảng trắng, đúng 2.000 và 2.001 ký tự, NUL, `\r\n` thành `\n`), sửa nội dung không đổi các cột lập lịch.
- Test use case với port giả (Application): thêm thẻ (bộ không có thì `NotFoundException`, trần 5.000 thì `LimitExceededException`), sửa, xóa; phân trang đúng `page` và `pageSize`; `q` dài quá thì `ValidationFailedException`; hàm thoát mẫu `ILIKE` cho `%`, `_`, `\`.
- Integration test hai không gian ẩn danh (bắt buộc, R1): như AC 12 cho cả bốn endpoint và tìm kiếm.
- Integration test: tìm không phân biệt hoa thường, thoát `%` và `_`, phân biệt dấu; chuỗi `<script>` và `**` lưu và đọc lại y nguyên; thẻ sửa giữ nguyên các cột lập lịch; trần 5.000 (thêm 5.000 dòng bằng `AddRange` rồi `POST`); thẻ mới có đúng các giá trị khởi tạo.
- Kiểm tay trên trình duyệt: AC 1 đến 11 và 13; gõ XSS ở form, danh sách, xem trước; phân trang với hơn 50 thẻ (tạo bằng script local, không commit); Tab, Esc, focus trả về nút gọi; không lỗi Console.

## Ngoài phạm vi

- Nhập hàng loạt, phát hiện thẻ trùng mặt trước (US-23); lịch SM-2, màn ôn (US-24a, US-24b); hoàn tác khi ôn (US-26).
- Chuyển thẻ sang bộ khác, ảnh, âm thanh, thẻ điền chỗ trống; HTML hoặc Markdown đầy đủ; tìm không dấu.
- Hạn mức mỗi ngày trên hàng đợi (US-24b).
