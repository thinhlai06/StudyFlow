# US-17: Danh sách việc

| Mục | Giá trị |
|---|---|
| Module | Tasks |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 2 (hạn nội bộ: hết Ngày 9, vì US-18 chờ) |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #75 |
| Phụ thuộc | US-02 (không gian ẩn danh) |

## Bối cảnh

Trang `/viec` đang là trang chờ. US này làm các **danh sách việc** (ví dụ "Bài tập Toán", "Việc cá nhân"); việc bên trong danh sách là [US-18](US-18-tasks.md). Bảng `TaskLists` đã có.

## User story

Là học sinh, tôi muốn tự tạo nhiều danh sách việc với tên tùy ý để sắp xếp công việc theo cách của mình.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Danh sách mặc định | Không thêm cột và **không có migration**. Khi `GET /api/task-lists` thấy không gian chưa có danh sách nào thì tạo "Việc của tôi" (màu đầu bảng màu, `SortOrder` 0). Nó là danh sách thường: đổi tên, đổi màu, xóa được; xóa hết thì lần tải sau tạo lại. |
| Chống tạo đôi | Mã của danh sách mặc định suy ra từ không gian (16 byte đầu của `SHA-256("task-list:" + OwnerId)`), nên hai yêu cầu đồng thời đụng khóa chính: bên thua bắt lỗi trùng của PostgreSQL (`23505`) rồi đọc lại. `OwnerId` lấy từ `ICurrentOwner`, không bao giờ trả ra ngoài. |
| Tên | Chuẩn hóa như tên môn (NFC, cắt và gộp khoảng trắng, 1 đến 100 ký tự). Cho phép trùng tên. |
| Màu | `#RRGGBB`; giao diện cho chọn 8 màu của bảng màu môn. |
| Thứ tự | POST tự đặt `SortOrder` = lớn nhất + 1 (hoặc 0 nếu chưa có danh sách). PUT nhận `sortOrder` tùy chọn, giữ nguyên thứ tự nếu thiếu. Chưa có giao diện sắp xếp lại. |
| Số liệu | `remaining` = số việc chưa xong, `total` = tổng việc; lấy bằng **một** truy vấn gom nhóm. Tiến độ = đã xong chia tổng; tổng 0 thì thanh rỗng. |
| Xóa | Xóa cứng, việc trong danh sách mất theo (`CASCADE`); giờ học đã ghi vẫn còn (R4). |

## Tiêu chí chấp nhận (AC)

1. **Given** không gian mới **When** mở `/viec` **Then** thấy sẵn danh sách "Việc của tôi" đang được chọn; mở lại hoặc hai tab cùng mở không tạo thêm danh sách trùng.
2. **Given** nút "Thêm danh sách" **When** nhập tên, chọn màu rồi lưu **Then** danh sách xuất hiện và được chọn, không tải lại trang.
3. **Given** một danh sách **When** đổi tên hoặc màu **Then** cập nhật ngay; F5 vẫn đúng.
4. **Given** tên rỗng, dài hơn 100 ký tự, hoặc màu sai định dạng **Then** lỗi dưới đúng ô, không lưu (`400`).
5. **Given** danh sách có 5 việc **When** bấm Xóa **Then** hộp xác nhận ghi "Danh sách này có 5 việc sẽ bị xóa", "Hủy" nhận focus; xác nhận thì danh sách và việc mất.
6. **Given** xóa danh sách cuối cùng **Then** trang hiện lại "Việc của tôi" trống.
7. **Given** danh sách có 7 việc, 4 đã xong **Then** hiện "còn 3 việc" và thanh tiến độ 4/7 có nhãn chữ.
8. **Given** hai không gian ẩn danh **Then** B không thấy danh sách của A; `PUT/DELETE /api/task-lists/{id của A}` là `404`.

## API

Theo [paths/tasks.yaml](../api/paths/tasks.yaml): `GET`, `POST /api/task-lists`; `PUT`, `DELETE /api/task-lists/{id}`. POST dùng dữ liệu tên và màu. PUT có thể gửi thêm `sortOrder`.

## Dữ liệu

Bảng `TaskLists` đã có. **Không có migration.** Cập nhật [data-dictionary.md](../data/data-dictionary.md): chốt cách nhận biết danh sách mặc định như trên. `TaskList` cần một cách đặt `Id` cho danh sách mặc định; nếu phải sửa `BaseEntity` thì chỉ mở `Id` thành `protected init` (file dùng chung, báo Thịnh).

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Việc". Danh sách việc chọn bằng tab ở đầu trang, mỗi tab ghi "còn X việc"; thanh tiến độ của danh sách đang chọn. Modal thêm, sửa; modal xác nhận xóa. Vùng việc hiện trạng thái trống "Chưa có việc nào" (US-18 thay). File: `Modules/Tasks/Views/Tasks/Index.cshtml`, `wwwroot/tasks/lists.js`, `tasks.css`. Ba trạng thái tải, trống, lỗi.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): chuẩn hóa tên, kiểm màu.
- Test use case với port giả: tạo mặc định khi rỗng, không tạo khi đã có, tạo, sửa, xóa.
- Integration test: AC 1 với hai yêu cầu đồng thời trên PostgreSQL thật; AC 5, 7 (chèn việc trực tiếp); AC 8 (hai không gian, bắt buộc).
- Kiểm tay trên trình duyệt: AC 1 đến 6; Tab, Esc trong modal; không lỗi Console.

## Ngoài phạm vi

- Việc bên trong danh sách (US-18), sắp xếp lại bằng kéo thả, xem gộp nhiều danh sách (US-19), chia sẻ danh sách.
