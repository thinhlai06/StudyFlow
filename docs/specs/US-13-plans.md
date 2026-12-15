# US-13: Plan (kế hoạch học)

| Mục | Giá trị |
|---|---|
| Module | Plans |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 3 (mục Must cuối cùng — ưu tiên làm đầu tuần, xong trước hết Ngày 16) |
| Người phụ trách | dtc235140044 (Hiếu) |
| Issue | #103 |
| Phụ thuộc | US-04 (`ISubjectLookup`, `SubjectPicker`), US-11, US-12a (đã merge); US-18 (#76, cần merge để nối tiến độ việc và chọn Plan trong form việc) |

## Bối cảnh

Học sinh thường có mục tiêu dài hơn một ngày (ví dụ: "Ôn thi giữa kỳ Toán" trong 2 tuần). Plan gom các việc cần làm thuộc cùng mục tiêu, cho biết tiến độ phần trăm, số ngày còn lại và hiển thị khoảng thời gian dạng dải trên Lịch để người học bao quát kế hoạch của mình.

## User story

Là học sinh, tôi muốn tạo kế hoạch học (Plan) có mục tiêu và thời hạn, gắn việc cần làm vào đó và thấy % tiến độ để biết mình đang tới đâu.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Bảng màu | Dùng chung 8 màu cố định của `SubjectPalette` (`#2563EB`, `#DB2777`, `#059669`, `#D97706`, `#7C3AED`, `#DC2626`, `#0891B2`, `#65A30D`) theo [design-tokens.md](../ux/design-tokens.md). |
| Ràng buộc đầu vào | `name` bắt buộc, cắt khoảng trắng, 1 đến 100 ký tự, cấm ký tự điều khiển; `goal` tùy chọn, tối đa 500 ký tự; `startDate` và `endDate` kiểu `DateOnly` (`YYYY-MM-DD`), bắt buộc `endDate >= startDate`; `subjectId` tùy chọn (kiểm thuộc không gian hiện tại qua `ISubjectLookup`, sai trả `400`). |
| Tính tiến độ, `daysLeft`, `overdue` | Không lưu trong DB; tính ở mỗi lần đọc. Ngày "hôm nay" lấy từ `LearningDay.From(clock.UtcNow, tz).Date`. `daysLeft = endDate.DayNumber - today.DayNumber` (âm khi quá hạn). `percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total, MidpointRounding.AwayFromZero)`. `overdue = endDate < today && (total == 0 || done < total)`. |
| Thứ tự danh sách | `GET /api/plans` sắp theo `EndDate` tăng dần, rồi `StartDate`, rồi `Id`. |
| Giao tiếp giữa Plans và Tasks (Hexagonal) | Không tham chiếu chéo trực tiếp. `Plans` công khai port `IPlanLookup` (`ExistsAsync(Guid planId)`) ở `StudyFlow.Application.Modules.Plans.Ports` để `Tasks` (US-18) kiểm `planId` khi tạo/sửa việc. `Tasks` công khai port `IPlanTaskPort` (`GetProgressByPlanIdsAsync`, `DeleteByPlanAsync`) ở `StudyFlow.Application.Modules.Tasks.Ports` để `Plans` lấy `(done, total)` và xóa việc khi `DELETE /api/plans/{id}?tasks=delete`. Nếu `IPlanTaskPort` chưa đăng ký (lúc chờ US-18), `Plans` mặc định trả `(0, 0)` để phát triển song song được. |
| Hành vi xóa Plan | `DELETE /api/plans/{id}?tasks=keep` (mặc định): xóa Plan, mọi việc và sự kiện thuộc Plan được giữ lại với `PlanId = NULL` (khóa ngoại `ON DELETE SET NULL` đã có trong `CrossModuleRelationships`). `tasks=delete`: xóa các việc thuộc Plan qua `IPlanTaskPort.DeleteByPlanAsync(id)` trước rồi xóa Plan; sự kiện lịch của Plan **luôn giữ lại** (`PlanId = NULL`). Tham số `tasks` khác `keep`/`delete` trả `400`. |
| Hiển thị dải Plan trên Lịch (`/lich`) | Không đổi schema `EventOccurrence` của Calendar. Trang `/lich` tải thêm `GET /api/plans` song song với `GET /api/calendar/events` và vẽ các Plan giao với khoảng đang xem thành dải nền/thanh ngang ở phần cả ngày (chỉ đọc, bấm vào mở sang `/plan`). Lỗi tải Plan không làm hỏng trang Lịch. |
| Chọn Plan trong form việc (`/viec`) | Khi US-18 đã merge: form tạo/sửa việc tải `GET /api/plans` vào ô `<select name="planId">` ("Không gắn Plan" + danh sách Plan); `Tasks` bỏ quy tắc chặn `planId != null` và thay bằng kiểm `IPlanLookup.ExistsAsync(planId)` (sai trả `400`). |
| Không migration | Bảng `Plans` và cột `StudyTasks.PlanId`, `CalendarEvents.PlanId` đã có từ baseline migration. |

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng mở `/plan` **When** chưa có Plan nào **Then** hiện trạng thái trống rõ ràng kèm nút "+ Tạo Plan".
2. **Given** bấm "+ Tạo Plan" **When** nhập tên, mục tiêu (tùy chọn), ngày bắt đầu ≤ ngày kết thúc, chọn màu và môn (tùy chọn) rồi lưu **Then** `POST /api/plans` trả `201`, thẻ Plan xuất hiện ngay và còn nguyên sau F5.
3. **Given** nhập tên rỗng/quá 100 ký tự, `endDate < startDate`, màu ngoài bảng màu hoặc `subjectId` không hợp lệ **When** lưu **Then** trả `400` ProblemDetails theo từng trường và hiện lỗi dưới đúng ô.
4. **Given** một Plan có 4 việc gắn vào, trong đó 3 việc đã hoàn thành **When** mở `/plan` **Then** thẻ Plan hiển thị thanh tiến độ `75%` và dòng "3 / 4 việc (75%)"; tick xong việc thứ 4 ở `/viec` rồi quay lại `/plan` thấy `100%` và không bị đánh dấu "Quá hạn" dù đã qua `endDate`.
5. **Given** Plan có `endDate` trước ngày học hôm nay và còn việc chưa xong (hoặc 0 việc) **Then** hiển thị nhãn "Quá hạn" màu đỏ (kèm chữ, không chỉ màu) và `daysLeft < 0`; Plan còn hạn hiển thị "Còn N ngày" (hoặc "Hạn hôm nay" khi `daysLeft == 0`).
6. **Given** bấm Sửa một Plan **When** đổi tên, ngày, màu hoặc môn rồi lưu **Then** `PUT /api/plans/{id}` trả `200` và cập nhật ngay.
7. **Given** bấm Xóa một Plan có việc bên trong **When** chọn "Giữ các việc trong Plan" (`tasks=keep`) **Then** Plan biến mất, các việc vẫn còn ở `/viec` với `planId = null`; **When** chọn "Xóa luôn các việc" (`tasks=delete`) **Then** cả Plan và các việc thuộc Plan đều bị xóa.
8. **Given** Plan từ ngày 15 đến ngày 20 **When** mở `/lich` ở chế độ Tháng hoặc Tuần **Then** thấy dải màu mang tên Plan trải đúng từ ngày 15 đến hết ngày 20; bấm vào mở sang `/plan`.
9. **Given** form tạo/sửa việc ở `/viec` **When** chọn một Plan của mình và lưu **Then** việc gắn đúng `planId` và làm thay đổi tổng số việc của Plan đó; gửi `planId` của không gian khác trả `400`.
10. **Given** hai không gian ẩn danh A và B **When** B gọi `GET`/`PUT`/`DELETE /api/plans/{id của A}` **Then** trả `404`, dữ liệu A không đổi (R1).

## API

Theo [paths/plans.yaml](../api/paths/plans.yaml) và [schemas/plans.yaml](../api/schemas/plans.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/plans` | Danh sách Plan kèm `progress`, `daysLeft`, `overdue`. |
| POST | `/api/plans` | Tạo Plan (`201`, `400`). |
| GET | `/api/plans/{id}` | Xem một Plan (`200`, `404`). |
| PUT | `/api/plans/{id}` | Sửa Plan (`200`, `400`, `404`). |
| DELETE | `/api/plans/{id}?tasks=keep\|delete` | Xóa Plan (`204`, `400`, `404`). |

## Dữ liệu

- Bảng `Plans` đã có (`Name`, `Goal`, `StartDate`, `EndDate`, `ColorHex`, `SubjectId`), kèm check constraint `CK_Plans_EndAfterStart` và `CK_Plans_ColorHex`.
- Khóa ngoại `StudyTasks.PlanId` và `CalendarEvents.PlanId` đều là `ON DELETE SET NULL`. **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Plan".

- Thay thế trang placeholder `Modules/Plans/Views/Plans/Index.cshtml`; thêm `wwwroot/plans/plans.js` và hoàn thiện `wwwroot/plans/plans.css`.
- Mỗi Plan là một thẻ `.sf-card` có chấm màu, tên, môn (nếu có), mục tiêu, thanh tiến độ + text "X / Y việc (Z%)", số ngày còn lại / badge "Quá hạn", nút Sửa và Xóa.
- Modal tạo/sửa dùng `<vc:subject-picker name="subjectId" />` và bộ chọn 8 màu giống Môn học.
- Modal xác nhận xóa hiển thị rõ số việc đang thuộc Plan và hai lựa chọn radio: "Giữ lại các việc (bỏ gắn Plan)" (mặc định) và "Xóa luôn N việc trong Plan".
- Đủ 3 trạng thái: đang tải, trống, lỗi; chèn chữ người dùng bằng `textContent`; chạy tốt cả Sáng và Tối từ 1024px.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `Plan.Create` / `Plan.Update` (tên rỗng, quá dài, `EndDate < StartDate`, màu sai); hàm tính `daysLeft`, `overdue`, `percent` (0 việc, một phần, 100% sau hạn, đúng ngày hạn).
- Test use case với port giả (Application): CRUD Plan, kiểm `ISubjectLookup`, xóa `keep` vs `delete`, `IPlanLookup.ExistsAsync`.
- Integration test (PostgreSQL thật): CRUD `/api/plans`, tiến độ tăng khi tick việc (sau khi nối US-18), `tasks=keep` giữ việc và `tasks=delete` xóa việc, cô lập hai không gian ẩn danh (AC 10).
- Kiểm tay trên trình duyệt: `/plan`, dải Plan trên `/lich`, chọn Plan ở `/viec`; cả Sáng và Tối, không lỗi Console.

## Ngoài phạm vi

- Gắn `planId` thủ công khi tạo sự kiện trên Lịch (chỉ hiện dải Plan).
- Hạn việc hiện trên Lịch (US-15), xuất `.ics` (US-16).
- Chia cột mốc/giai đoạn con bên trong một Plan.
