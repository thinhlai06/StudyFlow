# US-18: Việc cần làm

| Mục | Giá trị |
|---|---|
| Module | Tasks |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 2 (hạn nội bộ: hết Ngày 10) |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #76 |
| Phụ thuộc | [US-17](US-17-task-lists.md), US-04 (`ISubjectLookup`, `SubjectPicker`); khung trang Hôm nay của [US-36](US-36-today.md) để thấy widget |

## Bối cảnh

Có danh sách rồi thì cần việc bên trong: thêm nhanh, đặt hạn, tick xong. Trang Hôm nay cần biết việc nào đến hạn hoặc quá hạn.

## User story

Là học sinh, tôi muốn thêm, sửa, xóa và tick hoàn thành các việc trong danh sách, có hạn và độ ưu tiên tùy chọn, để không quên bài tập.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Ưu tiên | Hợp đồng dùng `Low`, `Normal`, `High`; Domain đang đặt tên `Medium`. Đổi tên enum Domain thành `Normal` (giá trị lưu vẫn là 1, **không có migration**). Chữ trên giao diện: "Thấp", "Vừa", "Cao". |
| Nhãn hạn | Hàm thuần ở Domain, chỉ cho việc chưa xong: `DueAt` trước hiện tại là "Quá hạn"; còn dưới 48 giờ là "Sắp đến"; còn lại không có nhãn. |
| Sắp xếp | Chưa xong trước; trong đó hạn gần trước, không có hạn xếp cuối, rồi ưu tiên cao trước, rồi `Id`. Đã xong sắp theo `CompletedAt` mới nhất trước. |
| `planId` | Trước US-13, GET trả `400` ở trường `planId` nếu gửi tham số này. POST và PUT trả `400` nếu gửi `planId` khác `null`. |
| Kiểm chủ sở hữu | `listId` và `subjectId` phải thuộc không gian hiện tại, sai thì `400` ở đúng trường, không tiết lộ có tồn tại hay không (R1). |
| Trần | 1.000 việc mỗi không gian (R9): `422`. |
| Tick | `PATCH /api/tasks/{id}/toggle` đặt hoặc xóa `CompletedAt` theo `IClock`. |
| Nối với StudyLog | Thêm port `ITaskLookup.ExistsAsync(taskId)` ở `...Modules.Tasks.Ports`; `StudyLogService` (Focus) dùng nó thay cho việc chặn mọi `taskId` ([US-27](US-27-studylog.md)). Chưa có giao diện chọn việc khi học. |
| Số việc theo môn | Tasks hiện thực `ISubjectUsageSource` (`Kind = Tasks`): mọi việc gắn môn. |
| Lọc và gom nhóm | Trang hiển thị việc của **danh sách đang chọn**: phần chưa xong, rồi phần "Đã xong (N)" thu gọn. Bộ lọc Hôm nay, Quá hạn và xem gộp là US-19. |

## Tiêu chí chấp nhận (AC)

1. **Given** ô nhập nhanh **When** gõ tiêu đề rồi Enter **Then** việc được thêm vào danh sách đang chọn (ưu tiên Vừa, không hạn), ô được xóa và giữ focus.
2. **Given** nút mở rộng hoặc "Sửa" **Then** nhập được ghi chú, ngày giờ hạn, ưu tiên, thời lượng dự kiến, môn; lưu xong hiển thị đúng sau F5 (giờ hạn theo máy người dùng, lưu UTC).
3. **Given** một việc **When** tick **Then** không tải lại trang, `completedAt` được lưu, việc chuyển sang "Đã xong"; bỏ tick thì quay lại.
4. **Given** các việc hạn hôm qua, sau 10 giờ, sau 3 ngày và không hạn **Then** lần lượt có nhãn "Quá hạn" (đỏ), "Sắp đến" (cam), không nhãn, không nhãn; thứ tự đúng quy tắc sắp xếp.
5. **Given** tiêu đề rỗng hoặc quá 200 ký tự, ghi chú quá 2.000, thời lượng 0, âm hoặc quá 1.440 **Then** lỗi dưới đúng ô, không lưu.
6. **Given** nút Xóa **When** xác nhận **Then** việc mất; Hủy thì giữ.
7. **Given** 1.000 việc **When** thêm **Then** `422` và thông báo nói rõ trần.
8. **Given** môn gắn với việc bị xóa **Then** việc còn, không gắn môn; trang `/mon-hoc` hiện đúng số việc theo môn.
9. **Given** `POST /api/studylogs` có `taskId` của mình **Then** `201`; `taskId` của người khác hoặc không tồn tại **Then** `400`; xóa việc thì dòng `StudyLog` còn với `taskId` rỗng.
10. **Given** hai không gian ẩn danh **Then** B không đọc, sửa, tick, xóa được việc của A (`404`), không thêm được việc vào danh sách của A (`400`).
11. **Given** trang Hôm nay **Then** widget `TodayTasks` hiện việc chưa xong đã quá hạn hoặc đến hạn trong ngày học hiện tại (mọi danh sách, tối đa 5 dòng, quá hạn trước), dòng đầu ghi "N việc, M quá hạn", liên kết "Xem tất cả"; không có thì ghi "Hôm nay không có việc đến hạn" kèm liên kết thêm việc.
12. **Given** lưu hoặc tick thất bại **Then** giao diện trả về trạng thái cũ và có toast lỗi.

## API

Theo [paths/tasks.yaml](../api/paths/tasks.yaml): `GET`, `POST /api/tasks`; `GET`, `PUT`, `DELETE /api/tasks/{id}`; `PATCH /api/tasks/{id}/toggle`.

## Dữ liệu

Bảng `StudyTasks` đã có. **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Việc"; [components.md](../ux/components.md), mục "Dòng việc" và "Nhãn hạn việc". Danh sách phân trang theo API. File `wwwroot/tasks/tasks.js`. Chữ người dùng nhập chèn bằng `textContent`. Widget: ViewComponent `TodayTasks`, view tại `~/Modules/Tasks/Views/Components/TodayTasks/Default.cshtml`, chỉ đọc (không tick trên trang Hôm nay).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): nhãn hạn (đúng biên 48 giờ và đúng bằng hiện tại), sắp xếp, bất biến của `StudyTask`.
- Test use case với port giả: thêm, sửa, tick hai chiều, kiểm `listId`, `subjectId`, `planId`, trần.
- Integration test: AC 7, 8, 9, 10 (hai không gian, bắt buộc), 11.
- Kiểm tay trên trình duyệt: AC 1 đến 6 và 12, dùng bàn phím, không lỗi Console.

## Ngoài phạm vi

- Xem gộp và lọc (US-19), việc con (US-20), hạn việc trên lịch (US-15), gắn Plan (US-13), lặp việc, nhắc nhở.
