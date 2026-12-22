# US-24a: Bộ lập lịch SM-2

| Mục | Giá trị |
|---|---|
| Module | Cards (lõi do Thịnh sở hữu, xem CODEOWNERS `Sm2*`) |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 2 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #72 |
| Phụ thuộc | US-22 (`Card`, `CardState`, `ReviewGrade`); `LearningDay` (đã có) |

## Bối cảnh

Thẻ đã tạo được ([US-22](US-22-cards-crud.md)) nhưng chưa có lịch ôn. US này viết **hàm thuần** tính lịch ôn theo R6 và hạn mức mỗi ngày theo R7, để màn ôn ([US-24b](US-24b-review-session.md)) chỉ việc gọi. Không có giao diện, không có API, không đụng cơ sở dữ liệu.

## User story

Là nhóm phát triển, chúng tôi muốn bộ lập lịch SM-2 thuần có unit test để màn ôn thẻ tính hạn ôn đúng và kiểm chứng được.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Vị trí | `src/StudyFlow.Domain/Modules/Cards/Sm2Scheduler.cs` và các file `Sm2*.cs` cạnh nó. Không sửa `Card.cs` (phương thức áp kết quả vào thẻ là của US-24b). |
| Chữ ký | `Sm2Scheduler.Review(Sm2State state, ReviewGrade grade, DateTime nowUtc, TimeZoneInfo timeZone)` trả `Sm2Result`; `Sm2Scheduler.PreviewIntervals(Sm2State state)` trả số ngày của cả bốn mức. `Sm2State(CardState State, decimal Ease, int IntervalDays, int Reps, int Lapses)`; `Sm2Result(CardState State, decimal Ease, int IntervalDays, int Reps, int Lapses, DateTime DueAtUtc, bool Requeue)`. |
| Khoảng hẹn | Theo bảng bên dưới. `Reps` là số lần chấm đạt (Hard, Good, Easy) liên tiếp; Again đưa về 0. |
| Hệ số dễ | Khoảng hẹn tính bằng `Ease` **trước** khi cộng trừ; sau đó mới đổi `Ease`. `Ease` không bao giờ dưới 1.30. Không đặt trần cho `Ease`. |
| Làm tròn | `Math.Round(x, MidpointRounding.AwayFromZero)` trên `decimal`, tối thiểu 1 ngày, tối đa 36.500 ngày. |
| Easy luôn dài hơn Good | R6 đọc nguyên văn cho ra Easy 3 ngày trong khi Good 6 ngày ở lần ôn thứ hai. Chốt: Easy = lớn hơn trong hai số `làm tròn(interval x ease x 1.3)` và `khoảng của Good + 1`. Đã ghi vào R6 ở [05-business-rules.md](../ba/05-business-rules.md). |
| Trạng thái | Again thành `Learning`; Hard, Good, Easy thành `Review`. |
| Again | Áp cho mọi thẻ, kể cả thẻ mới: `Lapses + 1`, `Reps = 0`, khoảng 1 ngày, `State = Learning`, `Requeue = true`, và `DueAtUtc = nowUtc` (vẫn nằm trong ngày học hiện tại để thẻ tiếp tục xuất hiện ở hàng đợi `Đang học` khi thoát giữa phiên hoặc tải lại trang, trong phạm vi hạn mức `reviewPerDay` theo R7). |
| Ngày đến hạn | Với `Hard`, `Good`, `Easy`: tính theo **ngày học**, `DueAtUtc` = mốc 00:00 (giờ địa phương) của ngày học hiện tại cộng số ngày khoảng hẹn, tức `new LearningDay(hôm nay.AddDays(n)).StartUtc(timeZone)`. Ôn lúc 23:59 với khoảng 1 ngày thì 00:00 đã đến hạn (R3). Riêng `Again`: giữ `DueAtUtc = nowUtc` (nhỏ hơn mốc 00:00 của ngày học kế tiếp) cho tới khi thẻ được chấm đạt (`Hard`, `Good` hoặc `Easy`); việc có phục vụ lại trong ngày vẫn tuân thủ hạn mức `reviewPerDay` của R7. |
| Đếm hạn mức (R7) | Từ các dòng `ReviewLogs` của **ngày học hiện tại** trong một bộ: thẻ mới đã học = số thẻ khác nhau có ít nhất một dòng `IntervalBefore = 0` (chỉ thẻ chưa từng ôn mới có giá trị 0); thẻ ôn đã học = số thẻ khác nhau còn lại. Một thẻ chấm nhiều lần chỉ tính một lần và chỉ vào một nhóm. Còn lại = `max(0, hạn mức - đã học)`. Viết thành hàm thuần `Sm2DailyLimit`. |
| Ngưỡng "thuộc" | Giữ `CardRules.MatureIntervalDays = 21` (đã chốt ở [US-21](US-21-decks.md)), không đổi. |

### Bảng khoảng hẹn (R6)

| Trạng thái thẻ | Again | Hard | Good | Easy |
|---|---|---|---|---|
| `Reps = 0` | 1 ngày | 1 ngày | 1 ngày | 4 ngày |
| `Reps = 1` | 1 ngày | `interval x 1.2` | 6 ngày | max(`interval x ease x 1.3`, 7) |
| `Reps >= 2` | 1 ngày | `interval x 1.2` | `interval x ease` | max(`interval x ease x 1.3`, Good + 1) |
| Đổi `Ease` | -0.20 | -0.15 | 0 | +0.15 |

## Tiêu chí chấp nhận (AC)

1. **Given** thẻ mới (`Ease` 2.50, khoảng 0, `Reps` 0) **When** chấm từng mức **Then** Again: 1 ngày, ease 2.30, lapses 1, `Learning`, quay lại phiên; Hard: 1 ngày, ease 2.35, reps 1; Good: 1 ngày, ease 2.50, reps 1; Easy: 4 ngày, ease 2.65, reps 1.
2. **Given** thẻ `Reps` 1, khoảng 1, ease 2.50 **Then** Hard 1 ngày; Good 6 ngày; Easy 7 ngày.
3. **Given** thẻ `Reps` 2, khoảng 6, ease 2.50 **Then** Hard 7 ngày (ease 2.35); Good 15 ngày; Easy 20 ngày (ease 2.65); Again về 1 ngày, ease 2.30, lapses cộng 1, reps 0.
4. **Given** ease 1.40 **When** Again **Then** ease 1.30; **Given** ease 1.30 **When** Again hoặc Hard nhiều lần liên tiếp **Then** ease vẫn 1.30 và lapses tăng đúng số lần Again.
5. **Given** múi giờ `Asia/Ho_Chi_Minh` **When** chấm Good thẻ mới lúc 23:59 và lúc 00:00 hôm sau **Then** hai `DueAtUtc` là mốc 00:00 địa phương của hai ngày liền nhau; múi giờ có đổi giờ mùa hè cũng đúng mốc.
6. **Given** bất kỳ trạng thái nào **When** gọi `PreviewIntervals` **Then** bốn số trả về đúng bằng khoảng hẹn mà `Review` cho ra với từng mức; Hard không lớn hơn Good, Good nhỏ hơn Easy (trừ khi cả hai chạm trần 36.500 ngày).
7. **Given** các dòng ôn trong ngày của một bộ (thẻ mới bấm Again rồi Good; thẻ cũ chấm hai lần) **When** đếm hạn mức **Then** thẻ mới tính 1 thẻ mới, thẻ cũ tính 1 thẻ ôn; số còn lại không âm khi hạn mức nhỏ hơn số đã học.
8. **Given** `nowUtc` không phải UTC, mức ngoài 1 đến 4, hoặc `Ease` dưới 1.30 **When** gọi **Then** ném `ArgumentException` (hoặc lớp con).
9. **Given** build **Then** các file mới chỉ phụ thuộc Domain; `Architecture.Tests` xanh.
10. **Given** bất kỳ thẻ nào (Mới, Đang học hoặc Ôn tập) **When** chấm `Again` tại thời điểm `nowUtc` (kể cả biên 23:59 giờ địa phương) **Then** `DueAtUtc == nowUtc` và nhỏ hơn mốc 00:00 của ngày học kế tiếp, trong khi `Hard`, `Good`, `Easy` vẫn trả về mốc 00:00 địa phương của `hôm nay + intervalDays`.

## API

Không có. [US-24b](US-24b-review-session.md) trả khoảng hẹn xem trước thành chuỗi "N ngày".

## Dữ liệu

Không có bảng hay migration. Dùng các cột lập lịch đã có của `Cards` và `ReviewLogs`.

## Giao diện

Không có.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): bảng khoảng hẹn (AC 1 đến 3) dạng `[Theory]`; ease chạm đáy và lapse nhiều lần (AC 4); ngày biên 23:59 và 00:00, đổi giờ mùa hè (AC 5); xem trước khớp kết quả thật và thứ tự giữa các mức (AC 6, quét nhiều tổ hợp ease và khoảng); đếm hạn mức (AC 7); đầu vào sai (AC 8); `Again` giữ `DueAtUtc = nowUtc` trong ngày học hiện tại so với mốc 00:00 địa phương của `Hard`/`Good`/`Easy` (AC 10).
- Không cần integration test và không có kiểm tay trên trình duyệt.

## Ngoài phạm vi

- Gọi từ API, lưu vào cơ sở dữ liệu, màn ôn (US-24b).
- Bước học trong ngày kiểu Anki (1 phút, 10 phút), xáo trộn khoảng hẹn, hoàn tác (US-26), tối ưu tham số.
