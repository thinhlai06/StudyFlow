# US-36: Trang Hôm nay

| Mục | Giá trị |
|---|---|
| Module | Today (widget `TodayEvents` thuộc Calendar) |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 2 (khung trang xong hết Ngày 9; hoàn thiện Ngày 13) |
| Người phụ trách | dtc235140044 (Hiếu) |
| Issue | #78 |
| Phụ thuộc | US-11, US-12a (sự kiện), US-02 (`IOwnerSettings`). Các widget khác đến từ [US-37](US-37-streak.md), [US-18](US-18-tasks.md), [US-24b](US-24b-review-session.md) |

## Bối cảnh

`/` là trang mở đầu tiên. Mỗi module tự vẽ một khối (widget); trang Hôm nay chỉ ghép lại. Làm **khung trang trước** để người khác thấy widget của mình ngay khi merge: widget chưa tồn tại thì khung tự ẩn.

## User story

Là học sinh, tôi muốn trang Hôm nay cho thấy ngay mình cần làm gì và bắt đầu học chỉ bằng một cú bấm.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Quy ước widget | Mỗi widget là một ViewComponent **không tham số**, tên cố định, tự đọc dữ liệu của module mình và trả `View("~/Modules/<Module>/Views/Components/<Tên>/Default.cshtml", model)` (đường dẫn đầy đủ vì trang gọi thuộc module khác). Gốc của mỗi widget là `<section class="card h-100">` có tiêu đề `h2` và liên kết "Xem ..." nếu có. Widget tự lo trạng thái trống. Cột và khoảng cách do trang Hôm nay quyết định. |
| Gọi widget | Trang gọi **theo tên** (`Component.InvokeAsync("TodayTasks")`), không tham chiếu kiểu C# của module khác. |
| Cô lập lỗi | Mỗi lời gọi nằm trong khối `try/catch` riêng: lỗi (kể cả widget chưa tồn tại) thì ghi log và không hiện khối đó; không hiện thông báo kỹ thuật. Hủy yêu cầu (`OperationCanceledException`) không bị nuốt. |
| Bố cục | Hàng 1: `GoalRing`, `StreakBadge`. Hàng 2: `TodayEvents`, `TodayTasks`, `DueCards`. Dưới `xl` mỗi hàng xếp thành hai cột. Biểu đồ 7 ngày là US-39, không làm. |
| Nút đầu trang | "Bắt đầu Pomodoro" (chính) tới `/tap-trung`; "Ôn thẻ đến hạn" (viền) tới `/the/on` (US-24b xử lý khi không còn thẻ). Trước khi US-24b merge, nút thứ hai trỏ tới `/the`. |
| Lời chào | Theo giờ địa phương của không gian: trước 12:00 "Chào buổi sáng", 12:00 đến trước 18:00 "Chào buổi chiều", còn lại "Chào buổi tối", kèm tên hiển thị; không có tên thì "Xin chào". Dòng phụ: ngày dạng "Thứ Hai, 7 tháng 12". |
| Người mới | Không có màn riêng: từng widget hiện trạng thái trống kèm lời gợi ý và liên kết tạo dữ liệu. Nút tạo dữ liệu mẫu chỉ khi US-08 làm. |
| `TodayEvents` | Sự kiện có giờ giao với ngày học hiện tại và sự kiện cả ngày chứa ngày đó. Cả ngày xếp trước, còn lại theo giờ bắt đầu. Tối đa 6 dòng; còn nữa thì ghi "và N sự kiện khác". Giờ hiển thị theo múi giờ của không gian. |
| `GET /api/today` | **Chưa làm** ở US này (trang dựng ở server, không có AC cần làm mới tại chỗ). Hợp đồng được ghi chú là để dành. |

## Tiêu chí chấp nhận (AC)

1. **Given** mở `/` **Then** thấy lời chào đúng buổi và tên, ngày hôm nay, hai nút "Bắt đầu Pomodoro" và "Ôn thẻ đến hạn"; bấm một lần là tới đúng trang.
2. **Given** đã có đủ widget **Then** thấy phút học so với mục tiêu, streak, lịch hôm nay, việc hôm nay và quá hạn, thẻ đến hạn, theo bố cục trên.
3. **Given** một widget ném lỗi (ví dụ dịch vụ phút học hỏng) **Then** trang vẫn trả `200`, các khối khác hiện bình thường, khối lỗi bị ẩn, có dòng log.
4. **Given** một widget chưa được cài **Then** trang vẫn mở.
5. **Given** người mới **Then** mỗi khối có lời gợi ý và liên kết hành động; không khối nào trống trơn.
6. **Given** sự kiện lúc 08:00 hôm nay, 23:30 hôm qua kéo tới 00:30 hôm nay, 00:00 ngày mai, và một sự kiện cả ngày hôm nay **Then** widget lịch hiện sự kiện cả ngày, sự kiện vắt đêm và 08:00; không hiện sự kiện ngày mai.
7. **Given** múi giờ không gian khác múi giờ máy chủ **Then** "hôm nay", lời chào và giờ theo múi giờ không gian.
8. **Given** hai không gian ẩn danh **Then** trang của B không hiện dữ liệu của A.
9. **Given** màn hình 1024px **Then** không tràn ngang; dùng được bằng bàn phím.
10. **Given** widget `Việc hôm nay` trên `/` có việc cần làm **When** tick vào checkbox hoàn thành của một dòng việc **Then** gọi `PATCH /api/tasks/{id}/toggle` không tải lại trang, ẩn mượt dòng việc, cập nhật pill số lượng (`X việc, Y quá hạn`) và trạng thái trống tức thì, hiện toast kèm nút **Hoàn tác** để khôi phục đúng vị trí, và giữ đồng bộ sau khi F5 (cô lập R1 giữa hai không gian).

## API

Không có API mới.

## Dữ liệu

Không có bảng. **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Hôm nay". File: `Modules/Today/Views/Today/Index.cshtml`, `wwwroot/today/today.css`; widget lịch ở `Modules/Calendar/`; widget việc hôm nay ở `Modules/Tasks/Views/Components/TodayTasks/Default.cshtml` và `wwwroot/tasks/today-tasks.js`.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test: lời chào theo giờ và múi giờ (đúng biên 12:00, 18:00); chọn và sắp sự kiện hôm nay (AC 6); `GetTodayTasks` trả đủ `Id`, cờ quá hạn và giới hạn 5 dòng hiển thị (AC 10).
- Integration test: AC 3 (thay dịch vụ của một widget bằng bản ném lỗi trong `WebApplicationFactory`), AC 4, 6, 8 (hai không gian, bắt buộc), AC 10 (tick hoàn thành trực tiếp, Hoàn tác, trạng thái trống, cô lập hai không gian và kiểm tra JS an toàn DOM).
- Kiểm tay trên link deploy: một ngày học trọn vẹn (tạo việc và sự kiện, ôn thẻ, Pomodoro, thấy streak).

## Ngoài phạm vi

- Biểu đồ và KPI (US-38, US-39), kéo sắp xếp hoặc ẩn widget, tự làm mới không tải lại, dữ liệu mẫu (US-08), tự khởi động đồng hồ khi bấm nút.
