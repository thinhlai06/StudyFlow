# US-27: StudyLog (nhật ký học chung)

| Mục | Giá trị |
|---|---|
| Module | Focus |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #42 |
| Phụ thuộc | US-02 (không gian ẩn danh, `IOwnerSettings` cho múi giờ), US-04 (`ISubjectLookup`); `LearningDay.StartUtc` (đã có trên `main`, xem [US-21](US-21-decks.md)) |

## Bối cảnh

Mọi phiên học (Pomodoro, ôn thẻ, về sau Stopwatch) ghi vào **một** bảng `StudyLogs`, và streak, thống kê, biểu đồ chỉ đọc từ đó (R4). Port `IStudyLogService` là điểm nối của nhiều người: Dũng (Pomodoro), Quang Anh (ôn thẻ, US-24b), Thịnh (Streak, US-37), Hiếu (trang Hôm nay, US-36). Vì vậy **chữ ký port được chốt ngay trong spec này** và nên merge phần port sớm (Ngày 2) để người khác dựa vào.

## User story

Là học sinh, tôi muốn mọi thời gian học (Pomodoro, ôn thẻ) được ghi vào một nhật ký chung để lịch, streak và thống kê cùng dựa trên một nguồn số liệu.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Kiểu trong port | Port `IStudyLogService` và **mọi kiểu trong chữ ký** nằm ở `StudyFlow.Application.Modules.Focus.Ports`. Không dùng `StudyLogType` của Domain trong chữ ký (module khác không được tham chiếu Domain của Focus): dùng `StudyLogKind` trong `Ports`. |
| Chữ ký port | Xem mục "Port công khai" dưới đây. Đổi chữ ký sau khi giao việc phải báo ở Daily (xem quy tắc sửa spec ở [dor-dod.md](../process/dor-dod.md)). |
| Ngày học | Từ `EndedAtUtc` và múi giờ của chủ sở hữu (`IOwnerSettings`) qua `LearningDay.From`. Phiên vắt qua nửa đêm tính vào **ngày kết thúc** (R3). Không lưu cột ngày. |
| Gom nhóm | Lấy các dòng trong khoảng `EndedAtUtc` (chỉ cột `EndedAtUtc`, `Minutes`, `SubjectId`), **gom trong bộ nhớ** bằng hàm thuần ở Domain, không dùng SQL thô (R1) và không dùng `AT TIME ZONE`. Với trần dữ liệu của bản free, khối lượng này nhỏ. |
| Khóa idempotent | `UNIQUE (OwnerId, SessionKey)` đã có. Kiểm tra dữ liệu trước khi xử lý trùng khóa. Yêu cầu hợp lệ dùng lại cùng `SessionKey` trả bản ghi cũ, **không ghi đè** dù nội dung hợp lệ khác. Hai yêu cầu hợp lệ đồng thời cùng khóa: bên thua gặp lỗi trùng của PostgreSQL (mã `23505`), repository bắt lại rồi đọc bản ghi đã có, nên người gọi không thấy lỗi `500`. |
| `endedAtUtc` | Không được sau thời điểm hiện tại quá 5 phút (lệch đồng hồ máy khách). Không giới hạn quá khứ (Pomodoro làm lại khi mất mạng có thể ghi muộn). |
| `taskId` | Trước US-18, mọi `taskId` khác `null` bị `400`. Từ US-18, chấp nhận ID việc thuộc không gian hiện tại qua `ITaskLookup`; ID không tồn tại hoặc thuộc không gian khác trả `400`. |
| `subjectId` | Kiểm bằng `ISubjectLookup.ExistsAsync` (R1), sai thì `400` ở `subjectId`. |
| Giới hạn khoảng | HTTP: `summary` tối đa 400 ngày. Port: không giới hạn (US-37 cần lịch sử dài), tự giữ bộ nhớ nhỏ vì chỉ lấy ba cột. |
| Số giờ theo môn | Focus hiện thực `ISubjectUsageSource` (`Kind = StudyMinutes`, tổng `Minutes` theo `SubjectId`; [US-04](US-04-subjects.md)) để trang Môn học hiện số giờ. |
| Rate limit | Hợp đồng có mã `429` nhưng US-07 chưa làm: bỏ qua ở US này. |

### Port công khai

```csharp
namespace StudyFlow.Application.Modules.Focus.Ports;

public enum StudyLogKind { Focus, Review }
public enum StudyGroupBy { Day, Week, Subject }

public sealed record RecordStudyLogRequest(
    StudyLogKind Kind, int Minutes, DateTime EndedAtUtc, string SessionKey,
    Guid? SubjectId = null, Guid? TaskId = null);

public sealed record StudyLogEntry(
    Guid Id, StudyLogKind Kind, int Minutes, Guid? SubjectId, Guid? TaskId,
    DateTime EndedAtUtc, string SessionKey);

/// Created = false khi SessionKey đã có: Entry là bản ghi cũ (R4).
public sealed record RecordStudyLogResult(StudyLogEntry Entry, bool Created);

public sealed record StudyMinutes(string Key, int Minutes);
public sealed record StudySummaryResult(StudyGroupBy GroupBy, IReadOnlyList<StudyMinutes> Items, int TotalMinutes);

public interface IStudyLogService
{
    /// Ghi một lượt học, idempotent theo SessionKey. Ném ValidationFailedException khi dữ liệu sai, kể cả khi khóa đã tồn tại.
    Task<RecordStudyLogResult> RecordAsync(RecordStudyLogRequest request, CancellationToken ct);

    /// Tổng phút theo từng ngày học trong [from, toDay] (bao gồm hai đầu). Ngày không có phiên vắng mặt trong kết quả.
    Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesByDayAsync(DateOnly from, DateOnly toDay, CancellationToken ct);

    /// Gom theo ngày, tuần (khóa là ngày Thứ Hai) hoặc môn (khóa là Guid chữ thường; "" là không gắn môn).
    Task<StudySummaryResult> GetSummaryAsync(DateOnly from, DateOnly toDay, StudyGroupBy groupBy, CancellationToken ct);
}
```

Người dùng port: Pomodoro (US-28, qua HTTP), ôn thẻ (US-24b gọi `RecordAsync` với `Kind = Review`), Streak (US-37 gọi `GetMinutesByDayAsync`), Hôm nay (US-36). Thêm vào [module-map.md](../architecture/module-map.md) (đổi "đã định" thành chữ ký chốt).

## Tiêu chí chấp nhận (AC)

1. **Given** yêu cầu hợp lệ (`type` Focus, `minutes` 25, `endedAtUtc`, `sessionKey` mới) **When** `POST /api/studylogs` **Then** trả `201` với bản ghi vừa lưu (có `id`); một dòng mới trong `StudyLogs`.
2. **Given** `sessionKey` đã được ghi **When** gửi lại yêu cầu hợp lệ với cùng khóa (kể cả nội dung hợp lệ khác hoặc gửi nhiều lần) **Then** trả `200` với **bản ghi cũ**. Nếu hai yêu cầu hợp lệ cùng khóa mới đến đồng thời, một yêu cầu nhận `201`, yêu cầu còn lại nhận `200` với cùng bản ghi. Trong DB chỉ có **một** dòng cho khóa đó (R4).
3. **Given** `minutes` ngoài 1 đến 240 hoặc không phải số nguyên, `type` lạ, `sessionKey` ngắn hơn 8 hoặc dài hơn 100 ký tự, `endedAtUtc` thiếu hoặc quá 5 phút trong tương lai **When** ghi **Then** `400` ProblemDetails với lỗi theo đúng trường, kể cả khi `sessionKey` đã tồn tại. Yêu cầu sai không tạo hoặc thay đổi bản ghi.
4. **Given** `subjectId` không thuộc không gian hiện tại, hoặc từ US-18 `taskId` không thuộc không gian hiện tại **When** ghi **Then** trả `400` ở trường đó, không lưu và không tiết lộ dữ liệu có tồn tại ở không gian khác hay không (R1).
5. **Given** các phiên kết thúc lúc 23:59 và 00:00 giờ địa phương liền nhau **When** `GET /api/studylogs/summary?groupBy=day` **Then** phiên 23:59 tính vào ngày hôm đó và phiên 00:00 tính vào ngày hôm sau; phiên bắt đầu 23:50 kết thúc 00:10 tính vào ngày kết thúc (R3).
6. **Given** nhiều phiên trải trên nhiều tuần và môn **When** `groupBy=week` **Then** khóa là ngày Thứ Hai của tuần (định dạng `YYYY-MM-DD`); **When** `groupBy=subject` **Then** khóa là mã môn, phiên không gắn môn có khóa rỗng `""`, sắp theo số phút giảm dần; `groupBy=day` sắp tăng dần theo ngày. Chỉ các khóa có dữ liệu xuất hiện.
7. **Given** `from` sau `to`, khoảng dài hơn 400 ngày, thiếu tham số hoặc sai định dạng ngày **When** gọi `summary` **Then** `400`.
8. **Given** hai không gian ẩn danh **When** A ghi phiên **Then** `summary` của B rỗng; cùng một `sessionKey` ở hai không gian khác nhau đều ghi được (khóa duy nhất theo chủ sở hữu); `IStudyLogService` ở B không đọc được dòng của A.
9. **Given** phiên gắn một môn **When** môn bị xóa **Then** dòng `StudyLog` vẫn còn với `SubjectId = NULL` và vẫn được cộng vào tổng (R4); khi gom theo môn nó vào khóa `""`.
10. **Given** trang `/mon-hoc` **When** môn có phiên học **Then** cột số giờ của môn bằng tổng phút gắn môn đó (qua `ISubjectUsageSource`).
11. **Given** cả bốn người cùng dùng port **When** build **Then** `IStudyLogService` và các kiểu trong chữ ký nằm ở `...Modules.Focus.Ports` và `Architecture.Tests` xanh khi một module khác (ví dụ Cards) tham chiếu chúng.

## API

Khớp [paths/focus.yaml](../api/paths/focus.yaml) và [schemas/focus.yaml](../api/schemas/focus.yaml). Không đổi hợp đồng. Chuỗi enum trả ra là `Focus`, `Review`.

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/studylogs` | Ghi một lượt học. Yêu cầu hợp lệ trả `201` lần đầu và `200` khi `sessionKey` đã có. Yêu cầu sai trả `400` kể cả khi khóa đã có. |
| GET | `/api/studylogs/summary?from=&to=&groupBy=` | Tổng phút theo `day`, `week` hoặc `subject` trong `[from, to]` (ngày theo múi giờ chủ sở hữu). `groupBy` mặc định `day`. |

`GET /api/streak` là US-37. Danh sách các phiên của một ngày (cho khối "Phiên hôm nay") chưa có trong hợp đồng, xem Ngoài phạm vi.

## Dữ liệu

- Bảng `StudyLogs` đã có (`Type`, `Minutes`, `SubjectId`, `TaskId`, `EndedAtUtc`, `SessionKey`, `UNIQUE (OwnerId, SessionKey)`, `CHECK Minutes 1..240`). **Không có migration.**
- Chỉ **thêm**, không sửa, không có endpoint xóa; `StudyLogs` không bao giờ bị xóa theo Subject, Task hay Deck (R4).
- Hàm thuần ở Domain `StudyLogAggregator`: `SumByLearningDay(phiên, múi giờ)`, `SumByWeek` (tuần bắt đầu Thứ Hai), `SumBySubject`; repository chỉ lấy dữ liệu, không chứa quy tắc ngày.

## Giao diện

Không có giao diện trong US này (Pomodoro ở US-28, số giờ ở trang Môn học nhờ `ISubjectUsageSource`).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain), bắt buộc theo AC của backlog: `StudyLogAggregator` với phiên 23:59 và 00:00 (R3), phiên vắt qua nửa đêm, múi giờ khác nhau cho cùng một tập phiên (`Asia/Ho_Chi_Minh`, `America/New_York` qua đổi giờ mùa hè), tuần bắt đầu Thứ Hai kể cả Chủ nhật, ngày không có phiên, tập rỗng; bất biến `StudyLog` (phút 1 đến 240, khóa 8 đến 100 ký tự).
- Test use case với port giả (Application): ghi mới, ghi lại cùng khóa, `endedAtUtc` quá 5 phút tương lai (dùng `IClock` giả), môn không tồn tại, việc không tồn tại; `from` sau `to`; gom đúng theo múi giờ giả.
- Integration test hai không gian ẩn danh (bắt buộc, R1): như AC 8, kể cả cùng `sessionKey` ở hai không gian.
- Integration test: AC 2 với hai request đồng thời (một `201`, một `200`, đúng một dòng); AC 9 (xóa môn, dòng còn); chạy trên PostgreSQL thật để chỉ mục unique có tác dụng (không dùng cơ sở dữ liệu giả trong bộ nhớ).
- Kiểm tay: gọi API bằng công cụ như DevTools hoặc Postman; đối chiếu số trên trang `/mon-hoc`.

## Ngoài phạm vi

- Giao diện đồng hồ (US-28), Timer và Stopwatch (US-29), ôn thẻ ghi phiên (US-24b), Streak (US-37), thống kê và biểu đồ (US-38, US-39).
- Danh sách phiên của một ngày (`GET /api/studylogs?date=`) cho khối "Phiên hôm nay" của trang Tập trung: **chưa có trong hợp đồng**; Hiếu quyết định có đưa vào Sprint sau không.
- Sửa, xóa phiên đã ghi; liên kết `taskId` (US-18); rate limit (US-07).
