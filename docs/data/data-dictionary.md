# Data dictionary (PostgreSQL)

Mô tả từng bảng: cột, kiểu, ràng buộc, index, hành vi khi xóa. Sơ đồ quan hệ: [erd.md](erd.md). Quy tắc nghiệp vụ: [05-business-rules.md](../ba/05-business-rules.md).

## Quy ước

| Mục | Quy ước |
|---|---|
| Tên | PascalCase cho bảng và cột (mặc định EF Core). SQL thô phải bọc `"..."`. |
| Khóa chính | `Id uuid`, ứng dụng sinh bằng `Guid.CreateVersion7()`. Riêng `Owners.Id` là mã trong cookie. |
| Cô lập (R1) | Mọi bảng trừ `Owners` có `OwnerId uuid NOT NULL`, khóa ngoại tới `Owners(Id)` `ON DELETE CASCADE`, và Global Query Filter. |
| Cột chung | `CreatedAt`, `UpdatedAt` kiểu `timestamptz NOT NULL` (UTC). Cột `IsSample boolean` thêm khi làm US-08. |
| Thời gian (R2) | `timestamptz`, luôn UTC. Ngày thuần (không giờ) dùng `date`. |
| Enum | Lưu `smallint`, ánh xạ sang enum trong Domain. |
| Màu | `char(7)`, dạng `#RRGGBB`, ràng buộc `CHECK (ColorHex ~ '^#[0-9A-Fa-f]{6}$')`. |
| Index | Cột đầu tiên của mọi index là `OwnerId`. |
| Cấu hình EF | Mỗi bảng một `IEntityTypeConfiguration`, không khai báo `DbSet` thủ công. |

Các bảng dưới đây bỏ qua các cột chung (`Id`, `OwnerId`, `CreatedAt`, `UpdatedAt`) để đỡ lặp, trừ `Owners`.

## Hạn mức dữ liệu (R9)

Chặn ở tầng Application, trả lỗi ProblemDetails khi vượt.

| Đối tượng | Tối đa mỗi không gian |
|---|---|
| Thẻ (`Cards`) | 5000 |
| Sự kiện (`CalendarEvents`) | 2000 |
| Việc (`StudyTasks`) | 1000 |
| Mục nhạc (`MusicItems`) | 50 |

## Hành vi khi xóa (tóm tắt)

| Xóa | Ảnh hưởng |
|---|---|
| `Owners` | Xóa hết dữ liệu của không gian (`CASCADE`). |
| `Subjects` | Các bản ghi tham chiếu (sự kiện, Plan, việc, bộ thẻ, StudyLog) giữ nguyên, `SubjectId` thành `NULL` (`SET NULL`). |
| `Plans` | Sự kiện và việc của Plan giữ nguyên, `PlanId` thành `NULL` (`SET NULL`). Nếu người dùng chọn xóa cả việc trong Plan (US-13), tầng Application xóa các việc đó trước khi xóa Plan. |
| `TaskLists` | Xóa các việc trong danh sách (`CASCADE`). |
| `StudyTasks` | `StudyLogs.TaskId` thành `NULL` (`SET NULL`). |
| `Decks` | Xóa thẻ của bộ (`CASCADE`), kéo theo `ReviewLogs`. |
| `Cards` | Xóa `ReviewLogs` của thẻ (`CASCADE`). |

`StudyLogs` không bao giờ bị xóa khi xóa Subject, Task hay Deck: đó là nguồn duy nhất của streak và thống kê (R4).

## Điểm cần chốt trong spec

Kế hoạch gốc chưa nêu các điểm sau; người làm US liên quan chốt trong spec rồi cập nhật tài liệu này:

| Điểm | Gợi ý | US |
|---|---|---|
| Cách nhận biết danh sách việc mặc định "Việc của tôi" (không có cột `IsDefault`) | Đã chốt: tạo khi không gian chưa có danh sách nào, mã suy ra từ không gian để không tạo đôi, không thêm cột ([US-17](../specs/US-17-task-lists.md)) | US-17 |
| Tên cookie và cách xử lý cookie hết hạn so với `Owners.LastSeenAt` | Đã chốt: cookie `studyflow_owner`, làm mới cookie và `LastSeenAt` khi cũ hơn 1 giờ ([US-02](../specs/US-02-anonymous-space.md)) | US-02 |
| Dọn không gian bỏ hoang sau 180 ngày | Dựa vào `Owners.LastSeenAt`, có thể cần chỉ mục phụ | US-07 |

---

## Owners (module Platform)

Một dòng cho mỗi không gian ẩn danh. Không có `OwnerId`, không chịu Global Query Filter.

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Id` | `uuid` | không | | PK. Mã 128-bit do server sinh ngẫu nhiên an toàn, lưu trong cookie (R1). |
| `CreatedAt` | `timestamptz` | không | | |
| `LastSeenAt` | `timestamptz` | không | | Cập nhật khi có truy cập. |
| `TimeZone` | `varchar(64)` | không | `'Asia/Ho_Chi_Minh'` | Tên múi giờ IANA, dùng cho `LearningDay.From(utc, tz)` (R3). |
| `DisplayName` | `varchar(50)` | có | | Tên hiển thị tùy chọn (US-05). |
| `DailyGoalMin` | `smallint` | không | `60` | Mục tiêu phút học mỗi ngày. Khoảng cho phép: 10 đến 720 (US-05). |
| `StreakThresholdMin` | `smallint` | không | `10` | Ngưỡng phút để tính một ngày vào streak (R5). Khoảng cho phép: 1 đến 120 (đề xuất). |

Index: PK `Id`. Chỉ mục phụ trên `LastSeenAt` chỉ cần khi làm dọn dẹp không gian bỏ hoang (chưa có trong phạm vi).

## Subjects (module Subjects)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Name` | `varchar(100)` | không | | Tên môn. |
| `ColorHex` | `char(7)` | không | | Màu lấy từ bảng màu môn học (xem UI spec, task S0-10). |

Index và ràng buộc:
- `UNIQUE (OwnerId, Name)`: không trùng tên trong cùng không gian. So sánh không phân biệt hoa thường do tầng Application chuẩn hóa tên trước khi lưu.

## CalendarEvents (module Calendar)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Title` | `varchar(200)` | không | | |
| `StartUtc` | `timestamptz` | không | | |
| `EndUtc` | `timestamptz` | không | | `CHECK (EndUtc >= StartUtc)`. |
| `AllDay` | `boolean` | không | `false` | Sự kiện cả ngày. |
| `SubjectId` | `uuid` | có | | FK `Subjects(Id)` `SET NULL`. |
| `PlanId` | `uuid` | có | | FK `Plans(Id)` `SET NULL`. |
| `Rrule` | `varchar(200)` | có | | Dạng rút gọn `FREQ=WEEKLY;BYDAY=...;UNTIL=...` hoặc `COUNT=...` (R8). `NULL` là không lặp. |
| `Note` | `varchar(2000)` | có | | |

Index:
- `(OwnerId, StartUtc)`: truy vấn lịch theo khoảng thời gian.
- `(OwnerId, PlanId)`.

Các lần lặp của `Rrule` được **mở rộng khi đọc**, không lưu thành nhiều dòng.

Quy ước sự kiện cả ngày (`AllDay = true`, "ngày trôi nổi", US-11): `StartUtc` là `00:00:00Z` của ngày bắt đầu, `EndUtc` là `00:00:00Z` của ngày **sau** ngày cuối (cận trên không tính), không đổi theo múi giờ. Client cắt 10 ký tự đầu (`YYYY-MM-DD`) khi hiển thị để sự kiện cả ngày không bị lệch ngày khi đổi múi giờ.

## Plans (module Plans)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Name` | `varchar(100)` | không | | |
| `Goal` | `varchar(500)` | có | | Mục tiêu của Plan. |
| `StartDate` | `date` | không | | Ngày học theo múi giờ của chủ sở hữu. |
| `EndDate` | `date` | không | | `CHECK (EndDate >= StartDate)`. |
| `ColorHex` | `char(7)` | không | | |
| `SubjectId` | `uuid` | có | | FK `Subjects(Id)` `SET NULL`. |

Index: `(OwnerId, EndDate)`.

Tiến độ Plan **không lưu**: bằng số `StudyTasks` có `CompletedAt` khác `NULL` chia tổng số việc có `PlanId` đó. Số ngày còn lại tính từ `EndDate` và ngày học hiện tại.

## TaskLists (module Tasks)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Name` | `varchar(100)` | không | | |
| `ColorHex` | `char(7)` | không | | |
| `SortOrder` | `integer` | không | `0` | Thứ tự hiển thị. |

Index: `(OwnerId, SortOrder)`.

Khi chưa có danh sách nào, GET tạo "Việc của tôi" với màu đầu bảng màu môn và `SortOrder = 0`. ID lấy 16 byte đầu của `SHA-256("task-list:" + OwnerId)` để hai yêu cầu đồng thời dùng chung khóa chính. Danh sách này đổi tên, đổi màu và xóa như các danh sách khác.

## StudyTasks (module Tasks)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `ListId` | `uuid` | không | | FK `TaskLists(Id)` `CASCADE`. |
| `Title` | `varchar(200)` | không | | |
| `Note` | `varchar(2000)` | có | | |
| `DueAt` | `timestamptz` | có | | Hạn hoàn thành (UTC). |
| `Priority` | `smallint` | không | `1` | Enum: 0 Thấp, 1 Vừa, 2 Cao. |
| `EstimateMin` | `smallint` | có | | Thời lượng dự kiến (phút), 1 đến 1440. |
| `SubjectId` | `uuid` | có | | FK `Subjects(Id)` `SET NULL`. |
| `PlanId` | `uuid` | có | | FK `Plans(Id)` `SET NULL`. |
| `CompletedAt` | `timestamptz` | có | | `NULL` là chưa xong. |
| `SortOrder` | `integer` | không | `0` | Thứ tự trong danh sách. |

Index:
- `(OwnerId, ListId, SortOrder)`.
- `(OwnerId, DueAt)`: trang Hôm nay lấy việc đến hạn.
- `(OwnerId, PlanId)`: tính tiến độ Plan.

## Decks (module Cards)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Name` | `varchar(100)` | không | | |
| `Description` | `varchar(500)` | có | | |
| `SubjectId` | `uuid` | có | | FK `Subjects(Id)` `SET NULL`. |
| `NewPerDay` | `smallint` | không | `20` | Số thẻ mới tối đa mỗi ngày (R7). |
| `ReviewPerDay` | `smallint` | không | `200` | Số thẻ ôn tối đa mỗi ngày (R7). |

Index: `(OwnerId, Name)`.

Số liệu Mới, Đang học, Đến hạn của bộ thẻ **không lưu**, tính từ `Cards`.

## Cards (module Cards)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `DeckId` | `uuid` | không | | FK `Decks(Id)` `CASCADE`. |
| `Front` | `varchar(2000)` | không | | Mặt trước. |
| `Back` | `varchar(2000)` | không | | Mặt sau. |
| `State` | `smallint` | không | `0` | Enum: 0 New, 1 Learning, 2 Review. |
| `Ease` | `numeric(4,2)` | không | `2.50` | Hệ số dễ (SM-2), tối thiểu 1.30 (R6). |
| `IntervalDays` | `integer` | không | `0` | Khoảng cách ôn hiện tại (ngày). |
| `Reps` | `integer` | không | `0` | Số lần ôn thành công liên tiếp. |
| `Lapses` | `integer` | không | `0` | Số lần quên (Again). |
| `DueAt` | `timestamptz` | không | | Thời điểm đến hạn ôn. Thẻ mới: thời điểm tạo. |

Index:
- `(OwnerId, DeckId, DueAt)`: lấy thẻ đến hạn của một bộ.
- `(OwnerId, State, DueAt)`: đếm thẻ đến hạn toàn không gian cho trang Hôm nay.

Giới hạn: tối đa 5000 thẻ mỗi không gian (R9).

## ReviewLogs (module Cards)

Mỗi lần chấm một thẻ ghi một dòng, dùng cho lịch sử, thống kê ôn tập và đếm hạn mức mỗi ngày (R7). Giờ học của phiên ôn vẫn đi qua `StudyLogs` (R4). `IntervalBefore = 0` nghĩa là lượt ôn đầu của thẻ ([US-24a](../specs/US-24a-sm2-scheduler.md)).

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `CardId` | `uuid` | không | | FK `Cards(Id)` `CASCADE`. |
| `Grade` | `smallint` | không | | 1 Again, 2 Hard, 3 Good, 4 Easy. `CHECK (Grade BETWEEN 1 AND 4)`. |
| `ReviewedAt` | `timestamptz` | không | | |
| `IntervalBefore` | `integer` | không | | Khoảng cách trước khi chấm (ngày). |
| `IntervalAfter` | `integer` | không | | Khoảng cách sau khi chấm (ngày). |

Index: `(OwnerId, CardId, ReviewedAt)` và `(OwnerId, ReviewedAt)`.

## StudyLogs (module Focus)

Nguồn duy nhất cho giờ học, streak, biểu đồ (R4). Chỉ thêm, không sửa.

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `Type` | `smallint` | không | | Enum: 0 Focus (Pomodoro, Stopwatch), 1 Review (ôn thẻ). |
| `Minutes` | `smallint` | không | | Số phút của phiên. `CHECK (Minutes BETWEEN 1 AND 240)` (US-27). |
| `SubjectId` | `uuid` | có | | FK `Subjects(Id)` `SET NULL`. |
| `TaskId` | `uuid` | có | | FK `StudyTasks(Id)` `SET NULL`. Từ US-18, chỉ nhận ID việc thuộc không gian hiện tại. |
| `EndedAtUtc` | `timestamptz` | không | | Thời điểm kết thúc phiên. Ngày học suy ra bằng `LearningDay.From(EndedAtUtc, tz)` (R3). |
| `SessionKey` | `varchar(100)` | không | | Khóa phiên do client sinh để chống ghi trùng. |

Index và ràng buộc:
- `UNIQUE (OwnerId, SessionKey)`: ghi lại cùng phiên là idempotent, trả về bản ghi cũ (R4).
- `(OwnerId, EndedAtUtc)`: tính streak và thống kê theo khoảng ngày.

Không lưu cột "ngày học" riêng, vì múi giờ của chủ sở hữu có thể đổi (R3).

## MusicItems (module Music)

| Cột | Kiểu | Null | Mặc định | Ghi chú |
|---|---|---|---|---|
| `VideoId` | `varchar(11)` | có | | ID video YouTube, trích bằng regex (R10). |
| `PlaylistId` | `varchar(64)` | có | | ID playlist YouTube, trích bằng regex (R10). |
| `Title` | `varchar(200)` | không | | |
| `ThumbUrl` | `varchar(300)` | có | | URL ảnh video do máy chủ dựng từ ID hoặc ảnh playlist HTTPS từ oEmbed (chỉ i.ytimg.com và i9.ytimg.com). |
| `SortOrder` | `integer` | không | `0` | |

Ràng buộc: `CHECK ((VideoId IS NULL) <> (PlaylistId IS NULL))` (đúng một trong hai). Chỉ lưu ID, **không lưu URL do người dùng nhập** và không bao giờ tải URL đó về (R10).

Index: `(OwnerId, SortOrder)`. Tối đa 50 mục mỗi không gian (R9).

---

## Bảng thuộc Could (đề xuất, chốt lại trong spec)

Chỉ tạo khi làm US tương ứng, mỗi bảng một migration riêng. Cột dưới đây là gợi ý ban đầu.

### SubTasks (US-20)

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| `TaskId` | `uuid` | không | FK `StudyTasks(Id)` `CASCADE`. |
| `Title` | `varchar(200)` | không | |
| `IsDone` | `boolean` | không | Mặc định `false`. |
| `SortOrder` | `integer` | không | |

### TransferCodes (US-10)

| Cột | Kiểu | Null | Ghi chú |
|---|---|---|---|
| `CodeHash` | `char(64)` | không | Băm SHA-256 của mã chuyển máy, **không lưu mã gốc**. `UNIQUE`. |
| `ExpiresAt` | `timestamptz` | không | Mã hết hạn ngắn. |
| `UsedAt` | `timestamptz` | có | `NULL` là chưa dùng; mã chỉ dùng một lần. |

Bảng này cần cách tra cứu **không theo `OwnerId`** (người dùng ở máy mới chưa có cookie), nên người làm US-10 phải xin Thịnh duyệt cách vượt Global Query Filter trước khi viết code (xem R1 trong [AGENTS.md](../../AGENTS.md)).
