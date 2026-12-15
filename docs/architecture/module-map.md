# Bản đồ module

Ai sở hữu module nào, bảng nào, cung cấp port và widget nào. Chủ module là người duy nhất sửa module đó (xem [CODEOWNERS](../../.github/CODEOWNERS)); cần sửa module khác thì dừng và hỏi chủ module.

Nguồn: kế hoạch v5.1, sheet 1 mục 2 và ghi chú kỹ thuật trong [04-user-stories.md](../ba/04-user-stories.md).

## Bảng module

| Module | Chủ | Bảng | US chính | Port công khai | Widget Hôm nay |
|---|---|---|---|---|---|
| Platform | Thịnh | `Owners` | US-01, 02, 03, 05, 06, 09 | `ICurrentOwner`, `IClock`, `IOwnerSettings` (đọc múi giờ, mục tiêu, ngưỡng streak; US-02) | |
| Subjects | Thịnh | `Subjects` | US-04 | `ISubjectLookup`, `ISubjectUsageSource` (chữ ký chốt ở [US-04](../specs/US-04-subjects.md)) và `SubjectPicker` (ViewComponent dùng chung) | |
| Calendar | Hiếu | `CalendarEvents` | US-11, 12a/b, 14, 15 | (chưa cần) | `TodayEvents` |
| Plans | Hiếu | `Plans` | US-13 | `IPlanLookup` ([US-13](../specs/US-13-plans.md)) | |
| Today | Hiếu | không có bảng | US-36 | | Trang ghép các widget |
| Tasks | Dũng | `TaskLists`, `StudyTasks` | US-17, 18, 19 | `ITaskLookup` ([US-18](../specs/US-18-tasks.md)), `IPlanTaskPort` ([US-13](../specs/US-13-plans.md)) | `TodayTasks` |
| Focus | Dũng (US-37 Streak: Thịnh) | `StudyLogs` | US-27, 28, 37 | `IStudyLogService` (chữ ký chốt ở [US-27](../specs/US-27-studylog.md)) | `GoalRing`, `StreakBadge` |
| Music | Dũng | `MusicItems` | US-32, 33, 34 | ViewComponent `MusicPanel` nhúng theo tên ở trang `/tap-trung` ([US-32](../specs/US-32-music-library.md), [US-33](../specs/US-33-music-player.md)) | |
| Cards | Quang Anh | `Decks`, `Cards`, `ReviewLogs` | US-21, 22, 23, 24a/b | (chưa cần) | `DueCards` |

Ghi chú:

- Lõi thuần **SM-2** (`Sm2Scheduler`, nằm trong Domain của module Cards) và **Streak** (`StreakCalculator`, module Focus) do **Thịnh** sở hữu dù nằm trong module của người khác (CODEOWNERS). Chủ module chỉ gọi, không sửa.
- Các port ghi "đề xuất" chưa có trong kế hoạch gốc. Người làm US liên quan chốt tên và chữ ký trong spec, rồi cập nhật bảng này.
- Cột "chưa cần" nghĩa là hiện không module nào dùng module đó; khi có nhu cầu, thêm port vào namespace `...Modules.<Tên>.Ports`.

## Port dùng chung (đã định trong kế hoạch)

| Port | Tầng | Nghĩa | Hiện thực ở |
|---|---|---|---|
| `ICurrentOwner` | Application, Platform | Trả `OwnerId` của request hiện tại. Nguồn duy nhất của `OwnerId` (R1). | Web (đọc cookie) |
| `IClock` | Application, Platform | Thời điểm hiện tại (UTC), để test được. | Infrastructure (`SystemClock`) |
| `IStudyLogService` | Application, Focus | Ghi một phiên học (idempotent theo `SessionKey`), đọc số phút theo ngày học và gom theo ngày, tuần, môn. Mọi kiểu trong chữ ký nằm ở `...Modules.Focus.Ports`. | Infrastructure |
| `ISubjectLookup` | Application, Subjects | Kiểm một `SubjectId` có thuộc không gian hiện tại không (`ExistsAsync`, vì khóa ngoại không kiểm chủ sở hữu, R1) và tra tên, màu theo danh sách id (`GetManyAsync`). Đã chốt ở [US-04](../specs/US-04-subjects.md). | Infrastructure (`SubjectLookup`) |
| `ISubjectUsageSource` | Application, Subjects | Mỗi module có dữ liệu gắn môn hiện thực một nguồn đếm theo môn (`Kind` = `Tasks`, `Cards` hoặc `StudyMinutes`) để Subjects hiện số việc, số thẻ, số phút mà không đọc bảng của họ. Cards (US-21), Focus (US-27), Tasks (US-18) hiện thực, đăng ký ở `AddXxxModule()` của Infrastructure. Chưa có nguồn nào thì Subjects trả 0. | Infrastructure của từng module |
| `IOwnerSettings` | Application, Platform | Đọc múi giờ, mục tiêu phút và ngưỡng streak của không gian hiện tại (US-02). | Application (use case `OwnerSettings`, dùng `IOwnerRepository`) |
| `ITaskLookup` | Application, Tasks | Kiểm một việc có thuộc không gian hiện tại không (`ExistsAsync`), dùng khi gắn `taskId` vào `StudyLog` ([US-18](../specs/US-18-tasks.md)). | Infrastructure |
| `IPlanLookup` | Application, Plans | Kiểm một Plan có thuộc không gian hiện tại không (`ExistsAsync`), dùng khi gắn `planId` vào việc ([US-13](../specs/US-13-plans.md)). | Infrastructure |
| `IPlanTaskPort` | Application, Tasks | Đếm `(done, total)` theo danh sách `PlanId` và xóa việc thuộc Plan khi `DELETE /api/plans/{id}?tasks=delete` ([US-13](../specs/US-13-plans.md)). | Infrastructure |
| `IOwnerResolver` | Application, Platform | Tìm hoặc tạo không gian theo giá trị cookie (chỉ Web dùng, ở bộ lọc `OwnerResourceFilter`). | Application (`ResolveOwner`) |
| Ngoại lệ dùng chung | Application, Platform | `NotFoundException` (404), `ConflictException` (409), `LimitExceededException` (422), `ValidationFailedException` (400, lỗi theo trường). Mọi module chỉ ném ngoại lệ; Web chuyển thành ProblemDetails. | Web (`ApiExceptionFilter`) |

## Phụ thuộc giữa module

```mermaid
flowchart LR
    Cards -- "ghi phiên ôn" --> Focus
    Focus -- "kiểm việc (US-18)" --> Tasks
    Today -- "đọc Streak, phút học" --> Focus
    Today -- "widget" --> Calendar
    Today -- "widget" --> Tasks
    Today -- "widget" --> Cards
    Plans -- "tiến độ từ việc" --> Tasks
    Calendar -- "việc có hạn (US-15)" --> Tasks
    Calendar -- "SubjectPicker" --> Subjects
    Plans -- "SubjectPicker" --> Subjects
    Tasks -- "SubjectPicker" --> Subjects
    Cards -- "SubjectPicker" --> Subjects
    Focus -- "SubjectPicker" --> Subjects
```

Ý nghĩa: mũi tên đi từ module **cần** đến module **cung cấp**. Cạnh `Cards` đến `Focus` đi qua port `IStudyLogService`; cạnh "widget" và "SubjectPicker" đi qua ViewComponent công khai (xem lưu ý bên dưới). Mọi mũi tên giữa hai module khác nhau phải đi qua port công khai hoặc ViewComponent công khai, và Architecture.Tests kiểm tra điều đó.

## Lưu ý về ViewComponent dùng chung

Luật của Architecture.Tests chỉ cho module khác tham chiếu **kiểu C# nằm trong namespace `...Modules.<Tên>.Ports`**. Vì vậy:

- Widget và SubjectPicker được gọi **theo tên trong file Razor** (`<vc:subject-picker>` hoặc `Component.InvokeAsync("TodayTasks")`), không tham chiếu class bằng C# ở module khác.
- Nếu một module bắt buộc phải tham chiếu kiểu C# của module khác (ví dụ model của widget), kiểu đó phải nằm trong namespace `...Ports` của module cung cấp.
- Chủ module kiểm tra bằng cách chạy Architecture.Tests; nếu luật chặn nhầm một cách dùng hợp lý, mở issue cho Thịnh thay vì lách luật.

## Trang Hôm nay ghép widget

Trang Hôm nay (US-36) ghép các `ViewComponent` do mỗi module cung cấp. Một widget lỗi hoặc chưa có thì **ẩn**, trang vẫn mở. Quy ước viết widget (không tham số, view đặt trong module của mình và trả bằng đường dẫn đầy đủ) ở [US-36](../specs/US-36-today.md).

| Widget | Chủ | Hiển thị |
|---|---|---|
| `GoalRing` | Thịnh (module Focus) | Tiến độ phút học so với mục tiêu ngày |
| `StreakBadge` | Thịnh | Chuỗi ngày học hiện tại, nhắc "còn X phút để giữ chuỗi" |
| `TodayEvents` | Hiếu | Lịch hôm nay |
| `TodayTasks` | Dũng | Việc hôm nay và quá hạn |
| `DueCards` | Quang Anh | Số thẻ đến hạn, nút vào ôn |

`GoalRing` và `StreakBadge` thuộc US-37 (module Focus) do Thịnh làm, nên module Focus có hai người đóng góp: Dũng (StudyLog, Pomodoro) và Thịnh (Streak). Hai phần nằm ở file riêng, không sửa chung file.

## Menu

Menu sidebar sinh từ `NavItem` (`StudyFlow.Application.Modules.Platform.Ports`) mà mỗi module đăng ký trong `AddXxxModule()` của Web: `services.AddSingleton(new NavItem("calendar", "Lịch", "calendar3", "/lich", 20))` (khóa, nhãn, tên Bootstrap Icons, đường dẫn, thứ tự). Module không sửa layout chung (shared layout thuộc Thịnh). View của module đặt ở `src/StudyFlow.Web/Modules/<Tên>/Views/...`; view chung ở `Views/Shared`.

## Quy tắc thêm port mới

1. Viết vào spec của US cần port, nêu module cung cấp và module dùng.
2. Chủ module cung cấp đồng ý (comment trên issue).
3. Đặt port và DTO trong `StudyFlow.Application.Modules.<Tên>.Ports`.
4. Cập nhật bảng ở trên trong cùng PR.
