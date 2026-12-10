# US-37: Streak

| Mục | Giá trị |
|---|---|
| Module | Focus (phần Streak do Thịnh sở hữu) |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 2 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #79 |
| Phụ thuộc | [US-27](US-27-studylog.md), US-02 (`IOwnerSettings`); khung trang Hôm nay của [US-36](US-36-today.md) để thấy widget |

## Bối cảnh

Chuỗi ngày học là động lực quay lại mỗi ngày. Số liệu chỉ lấy từ `StudyLog` (R4) và không lưu riêng (R5). US này cũng làm hai widget đầu trang Hôm nay: mục tiêu phút (`GoalRing`) và chuỗi (`StreakBadge`).

## User story

Là học sinh, tôi muốn có chuỗi ngày học liên tiếp (streak) để duy trì thói quen học mỗi ngày.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Hàm thuần | `StreakCalculator` trong `src/StudyFlow.Domain/Modules/Focus/Streak*.cs`: nhận tập ngày đã đạt ngưỡng và "hôm nay", trả chuỗi hiện tại và chuỗi dài nhất. Ngày sau hôm nay bị bỏ qua. |
| Chuỗi hiện tại | Đếm lùi liên tiếp từ hôm nay nếu hôm nay đạt, ngược lại từ hôm qua (R5). |
| Ngày đạt | Tổng phút của ngày học (`Focus` và `Review`) lớn hơn hoặc bằng `StreakThresholdMin`. Đổi ngưỡng hay múi giờ thì tính lại toàn bộ. |
| Lấy dữ liệu | `IStudyLogService.GetMinutesByDayAsync(2000-01-01, hôm nay)`. Không SQL thô, không bảng mới, không cache. |
| Mã | Use case và ViewComponent đặt ở file riêng của module Focus (không sửa file Pomodoro, StudyLog của Dũng). |
| `GoalRing` | Nằm ở module Focus cạnh `StreakBadge` (cần phút học và mục tiêu), hiển thị dạng thẻ chỉ số với thanh tiến độ, không vẽ vòng trên laptop. |
| Sidebar | Thẻ chuỗi ở đáy sidebar **chưa làm**. |

## Tiêu chí chấp nhận (AC)

1. **Given** chưa có phiên nào **Then** chuỗi hiện tại và dài nhất là 0.
2. **Given** hôm nay đạt ngưỡng lần đầu **Then** chuỗi là 1.
3. **Given** đạt 3 ngày liền tới hôm qua, hôm nay chưa đạt **Then** chuỗi vẫn là 3, `minutesLeft` bằng ngưỡng trừ số phút hôm nay; hôm nay đạt thì thành 4.
4. **Given** bỏ một ngày **Then** chuỗi hiện tại đếm lại từ sau ngày bỏ; chuỗi dài nhất giữ giá trị cũ.
5. **Given** tổng phút trong ngày là nhiều phiên nhỏ, gồm cả ôn thẻ **Then** cộng dồn; đúng bằng ngưỡng thì tính đạt.
6. **Given** phiên kết thúc 23:59 và 00:00 giờ địa phương **Then** thuộc hai ngày khác nhau; cùng dữ liệu với múi giờ khác cho kết quả theo múi giờ đó.
7. **Given** đổi ngưỡng từ 10 lên 30 phút **Then** chuỗi tính lại ngay theo ngưỡng mới.
8. **Given** `GET /api/streak` **Then** trả đủ `current`, `longest`, `minutesToday`, `thresholdMin`, `minutesLeft` (không âm), `todayReached`.
9. **Given** trang Hôm nay **Then** `StreakBadge` hiện số ngày, "Dài nhất: N ngày", dải 7 ngày gần nhất (đoạn đạt được tô, kèm mô tả bằng chữ), và một dòng: "Đã đủ ngưỡng X phút hôm nay", hoặc "Còn X phút để giữ chuỗi", hoặc (chuỗi 0) "Bắt đầu chuỗi mới hôm nay".
10. **Given** trang Hôm nay, đã học 42 trên mục tiêu 60 phút **Then** `GoalRing` hiện "42 / 60 phút", thanh tiến độ và "Còn 18 phút nữa là đạt mục tiêu"; đạt rồi thì thanh màu thành công và chữ "Đạt mục tiêu".
11. **Given** hai không gian ẩn danh **Then** phiên học của A không làm đổi streak hay phút của B.

## API

`GET /api/streak` theo [paths/focus.yaml](../api/paths/focus.yaml). Không đổi hợp đồng.

## Dữ liệu

Chỉ đọc `StudyLogs`. **Không có migration**, không lưu streak.

## Giao diện

[components.md](../ux/components.md), mục "Thẻ chỉ số" và "Streak". ViewComponent `GoalRing`, `StreakBadge`; view tại `~/Modules/Focus/Views/Components/<Tên>/Default.cshtml` (quy ước widget ở [US-36](US-36-today.md)).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain), bắt buộc: qua nửa đêm, đổi múi giờ, bỏ một ngày, ngày đầu tiên, hôm nay chưa đạt, chuỗi dài nhất ở quá khứ, ngày tương lai bị bỏ qua.
- Test use case với port giả (`IClock`, `IOwnerSettings`, `IStudyLogService`): AC 3, 7, 8.
- Integration test: AC 8, 11 (hai không gian, bắt buộc), AC 9 và 10 trên trang `/`.
- Kiểm tay: chạy một Pomodoro 1 phút rồi xem trang Hôm nay.

## Ngoài phạm vi

- Đóng băng chuỗi, huy hiệu, thông báo, lịch sử dạng lưới, biểu đồ (US-39), thẻ chuỗi ở sidebar.
