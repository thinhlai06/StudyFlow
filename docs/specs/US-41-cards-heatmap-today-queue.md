# US-41: Bản đồ nhiệt ôn thẻ (Review Heatmap) & Hàng đợi hôm nay kiểu Anki

| Mục | Giá trị |
|---|---|
| Module | Cards |
| Ưu tiên | Must (nâng cấp trải nghiệm lõi) |
| Story point | 3 |
| Sprint | Sprint 3+ |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #135 |
| Phụ thuộc | US-21 (`Deck`, `DeckCounts`), US-24a (`Sm2DailyLimit`), US-24b (`ReviewLog`, `IReviewLogRepository`), US-02 (`ICurrentOwner`, `IOwnerSettings`, `IClock`) |

## Bối cảnh

Trang `/the` hiện chỉ hiển thị tổng phân bố thẻ của cả bộ (`Thuộc / Đang học / Mới`, US-21). Khi người dùng có nhiều bộ thẻ với hạn mức ngày (`NewPerDay`, `ReviewPerDay`), họ không thấy ngay hôm nay mỗi bộ còn bao nhiêu thẻ **Mới / Đang học / Đến hạn** cần học (như 3 cột `New / Learn / Due` của Anki), và cũng không có **Bản đồ nhiệt ôn thẻ (Review Heatmap)** theo năm để nhìn nhịp ôn tập đều đặn và giữ chuỗi.

## User story

Là học sinh dùng thẻ ghi nhớ hằng ngày, tôi muốn thấy ngay 3 chỉ số hàng đợi hôm nay (**Mới / Đang học / Đến hạn**) trên từng bộ thẻ kèm thanh độ thuộc tổng, và xem **Bản đồ nhiệt ôn thẻ theo năm** giống Anki ngay tại trang `/the` để biết chính xác cần ôn bao nhiêu thẻ hôm nay và theo dõi thói quen ôn thẻ lâu dài.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Giữ nguyên hợp đồng `DeckCounts` (US-21) | Giữ nguyên 4 trường `counts: { new, learning, mature, due }` trên `Deck` (`new + learning + mature = tổng thẻ`). Thêm trường bắt buộc `todayQueue: { new, learn, due }` trên `Deck` để biểu diễn hàng đợi cần học hôm nay mà không phá vỡ bất kỳ test/client cũ nào của US-21. |
| Cách tính `todayQueue` (`DeckTodayCounts`) | Hàm thuần `DeckTodayCounts.Calculate(DeckCounts counts, Sm2DailyLimitUsage usage)` trong Domain của `Cards`. Trong đó `DeckCounts` có thêm thuộc tính nội bộ/mặc định `LearningDue` (số thẻ `State == CardState.Learning && DueAt < nextLearningDayStartUtc`, mặc định `0` để tương thích ngược) và `ReviewDue = Due - LearningDue`. Áp hạn mức hôm nay (`usage`): `New = min(counts.New, usage.RemainingNewCards)`, `Learn = min(counts.LearningDue, usage.RemainingReviewCards)`, `Due = min(counts.ReviewDue, max(0, usage.RemainingReviewCards - Learn))`. Bất biến: `New + Learn + Due` luôn đúng bằng tổng số thẻ trong hàng đợi hôm nay của bộ (`GetReviewQueueQuery`, trong đó `ListDueCardsAsync` cũng ưu tiên `CardState.Learning` trước `CardState.Review`). |
| Nguồn dữ liệu Heatmap | Đọc toàn bộ mốc `ReviewedAt` (UTC) của bảng `ReviewLogs` thuộc không gian hiện tại (Global Query Filter, R1), quy đổi sang ngày học bằng `LearningDay.From(reviewedAtUtc, timeZone)` (R2, R3). Không cần migration mới; tái dùng chỉ mục `(OwnerId, ReviewedAt)` đã có trên `ReviewLogs`. |
| API Heatmap | `GET /api/review/heatmap?year=YYYY` (module Cards, `ReviewApiController`). Tham số `year` tùy chọn; thiếu thì lấy năm hiện tại theo ngày học của chủ sở hữu (`today.Date.Year`). Giá trị hợp lệ: từ `2000` đến `today.Date.Year`; ngoài khoảng trả `400 ProblemDetails` với lỗi ở trường `year`. |
| Chỉ số Heatmap (khớp Anki Review Heatmap) | Tính bằng hàm thuần `ReviewHeatmapCalculator.Calculate(IEnumerable<DateTime> reviewedAtUtc, DateTime nowUtc, TimeZoneInfo timeZone, int year)` trong Domain: (1) `todayReviewed`: tổng số lượt chấm (`ReviewLogs`) trong ngày học hôm nay; (2) `days`: mảng các ngày trong `year` có `count > 0` (`date` dạng `YYYY-MM-DD`, `count`, `level` 1–4); (3) `dailyAverage`: tổng lượt ôn trong `year` chia cho số ngày có ôn trong `year`, làm tròn `MidpointRounding.AwayFromZero` (`0` nếu chưa ôn ngày nào trong năm); (4) `daysLearnedPercent`: phần trăm ngày có ít nhất 1 lượt ôn trên tổng số ngày đã trôi qua trong `year` (nếu `year == today.Year` thì mẫu số là `today.DayOfYear`, nếu `year < today.Year` thì là `365` hoặc `366`), làm tròn nguyên `0..100`; (5) `longestStreak`: chuỗi ngày ôn thẻ liên tiếp dài nhất (≥ 1 lượt ôn/ngày) trên toàn bộ lịch sử của chủ sở hữu; (6) `currentStreak`: chuỗi ngày ôn thẻ liên tiếp kết thúc ở hôm nay, hoặc ở hôm qua nếu hôm nay chưa ôn (cùng quy tắc giữ chuỗi đến hết ngày như R5); (7) `minYear` / `maxYear`: `maxYear = today.Year`, `minYear = min(today.Year, năm sớm nhất có ReviewLog)`. |
| Phân mức màu `level` (0–4) | `0` khi `count == 0`; khi `count > 0`, tính ngưỡng dựa trên trung vị / tứ phân vị hoặc mốc trực quan ổn định so với `maxCount` của năm: nếu `maxCount <= 4` thì `level = count`, ngược lại chia 4 bậc đều `ceil(count * 4.0 / maxCount)` kẹp trong `1..4` (luôn bảo đảm ngày có ≥ 1 lượt ôn đạt tối thiểu `level = 1` và ngày cao nhất đạt `level = 4`). |
| Giao diện `/the` | (1) Khối **Nhật ký ôn thẻ** (`#sf-review-heatmap`) đặt cố định phía trên danh sách bộ thẻ để không bị trôi xuống dưới khi người dùng tạo nhiều bộ thẻ; gồm: dòng tóm tắt `Đã ôn X lượt thẻ hôm nay`, bộ điều hướng năm (`<`, năm, `>`, bấm vào năm để về năm hiện tại), lưới lịch CSS Grid 7 hàng (`T2`–`CN` ghim trái) × 52–54 cột tuần với nhãn tháng `Th1`–`Th12`, ô hôm nay viền nổi bật (tự cuộn vào khung ở `1024px`), tooltip khi di chuột/focus, thang chú giải `Ít → Nhiều`, và 4 ô thống kê: *Trung bình ngày*, *Ngày đã học*, *Chuỗi dài nhất*, *Chuỗi hiện tại*. (2) Mỗi `DeckCard` bên dưới hiển thị cụm 3 chỉ số hàng đợi hôm nay **Mới** (xanh dương `--sf-primary-text`) / **Đang học** (cam `--sf-warning-text`) / **Đến hạn** (xanh lá `--sf-success-text`) với số `0` làm mờ gọn gàng, giữ nguyên thanh phân bố độ thuộc tổng 3 đoạn + chú giải (`thuộc / đang học / mới`). Nút `Ôn ngay` và bộ lọc `Chỉ bộ đến hạn` dựa trên `todayQueue.new + todayQueue.learn + todayQueue.due > 0`. |
| Ràng buộc kỹ thuật & kiểm thử | Không màu hex cứng trong `cards.css` (dùng CSS variables + `color-mix`), không `<svg>` inline trong Razor view (dùng CSS Grid + `<icon>` TagHelper), không `innerHTML` trong JS, không emoji, không `DateTime.UtcNow` ngoài `SystemClock`, không `OwnerId` từ client. |

## Tiêu chí chấp nhận (AC)

1. **Given** một bộ thẻ có 30 thẻ `New`, 3 thẻ `Learning` đến hạn hôm nay, 5 thẻ `Review` đến hạn hôm nay, hạn mức `NewPerDay = 20`, `ReviewPerDay = 6`, và hôm nay đã học 2 thẻ mới cùng 1 thẻ ôn **When** gọi `GET /api/decks` (và `GET /api/decks/{id}`) **Then** `counts` giữ nguyên tổng (`new: 30, learning: ..., due: 8`) và `todayQueue` trả đúng `{ new: 18, learn: 3, due: 2 }`.
2. **Given** một bộ thẻ đã học hết hạn mức ngày (`RemainingNew = 0`, `RemainingReview = 0`) dù vẫn còn thẻ `New` hoặc `Due` **When** gọi `GET /api/decks` **Then** `todayQueue` là `{ new: 0, learn: 0, due: 0 }`; trên `/the` thẻ bộ hiển thị `Đã ôn xong hôm nay` và ẩn nút `Ôn ngay`.
3. **Given** chủ sở hữu ở múi giờ `Asia/Ho_Chi_Minh` có các `ReviewLogs` rải qua biên nửa đêm `23:59` và `00:00` địa phương, và có chuỗi ôn liên tiếp nhiều ngày **When** gọi `GET /api/review/heatmap` **Then** gom đúng số lượt ôn theo ngày học địa phương (R2, R3), trả đúng `todayReviewed`, `dailyAverage`, `daysLearnedPercent`, `longestStreak`, `currentStreak` và danh sách `days`.
4. **Given** hôm nay chưa ôn thẻ nào nhưng hôm qua và hôm kia đều có ít nhất 1 lượt ôn **When** gọi `GET /api/review/heatmap` **Then** `todayReviewed == 0` và `currentStreak == 2` (giữ chuỗi đến hết ngày học).
5. **Given** gọi `GET /api/review/heatmap?year=2024` (năm nhuận) hoặc năm trước đó **When** truy vấn **Then** `daysLearnedPercent` chia theo đúng số ngày của năm đó (`366` cho 2024, `365` cho năm không nhuận); `year` ngoài khoảng `[2000, năm hiện tại]` trả `400 ProblemDetails` với lỗi trường `year`.
6. **Given** hai không gian ẩn danh A và B (R1) **When** A có lịch sử ôn thẻ nhiều ngày **Then** B gọi `GET /api/review/heatmap` thấy hoàn toàn trống (`todayReviewed: 0`, `days: []`, `currentStreak: 0`, `longestStreak: 0`) và `GET /api/decks` của B không chứa dữ liệu của A.
7. **Given** người dùng mở `/the` trên laptop (`1440×900` Light và `1024×768` Dark) **When** xem danh sách bộ thẻ và bản đồ nhiệt **Then** mỗi `DeckCard` hiển thị rõ 3 chỉ số `Mới / Đang học / Đến hạn` hôm nay + thanh độ thuộc tổng; bản đồ nhiệt hiển thị đầy đủ lưới năm, điều hướng năm `< / Năm nay / >`, tooltip ngày/lượt ôn, 4 chỉ số tổng kết, trạng thái tải/lỗi (có `Thử lại`), không vỡ bố cục, `0` lỗi Console, `0` emoji, `0` màu hex cứng trong `cards.css`.

## API

Cập nhật [docs/api/schemas/cards.yaml](../api/schemas/cards.yaml), [docs/api/schemas/review.yaml](../api/schemas/review.yaml), [docs/api/paths/review.yaml](../api/paths/review.yaml), [docs/api/openapi.yaml](../api/openapi.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/decks` | Mở rộng `Deck` thêm trường `todayQueue` (`DeckTodayQueue`: `new`, `learn`, `due`). |
| GET | `/api/decks/{id}` | Mở rộng `Deck` thêm `todayQueue`. |
| PUT | `/api/decks/{id}` | Trả `Deck` kèm `todayQueue` cập nhật theo hạn mức mới. |
| POST | `/api/decks` | Trả `Deck` mới với `todayQueue: { new: 0, learn: 0, due: 0 }`. |
| GET | `/api/review/heatmap` | Tham số query tùy chọn `year` (số nguyên). Trả `ReviewHeatmap` (`year`, `minYear`, `maxYear`, `today`, `todayReviewed`, `dailyAverage`, `daysLearnedPercent`, `longestStreak`, `currentStreak`, `days`). `400` nếu `year` không hợp lệ. |

## Dữ liệu

- **Không có migration.** Tái dùng bảng `Cards` và `ReviewLogs` cùng các chỉ mục sẵn có (`(OwnerId, DeckId, DueAt)` và `(OwnerId, ReviewedAt)`).
- `DeckRepository` bổ sung đếm `LearningDue` (`c.State == CardState.Learning && c.DueAt < nextLearningDayStartUtc`) ngay trong cùng câu truy vấn gom nhóm duy nhất (không phát sinh N+1 query).
- `IReviewLogRepository` bổ sung `ListReviewedAtUtcAsync(CancellationToken)` trả danh sách `DateTime` (UTC) của các `ReviewLogs` thuộc chủ sở hữu hiện tại (chỉ select 1 cột `ReviewedAt`, `AsNoTracking()`).

## Kiểm thử

Viết trước theo TDD, chạy thấy đỏ rồi mới triển khai:

- **Domain unit tests:**
  - `DeckTodayQueueTests` (kiểm thử `DeckTodayCounts`): đầy đủ trường hợp AC 1, AC 2, giới hạn `NewPerDay`/`ReviewPerDay`, ưu tiên `Learn` trước `Due` trong trần `ReviewPerDay`, `LearningDue` biên ngày.
  - `ReviewHeatmapCalculatorTests`: rỗng, biên nửa đêm `23:59`/`00:00` múi giờ `Asia/Ho_Chi_Minh`, chuỗi hiện tại khi hôm nay chưa ôn (AC 4) vs bỏ lỡ hôm qua, chuỗi dài nhất vắt qua năm mới (`31/12` → `01/01`), năm nhuận `2024` (366 ngày) vs năm hiện tại (`DayOfYear`), phân mức màu `level` 1–4, validate `year` không hợp lệ.
- **Application unit tests:**
  - `GetReviewHeatmapTests`: mặc định năm hiện tại theo `IClock` + `IOwnerSettings`, truyền năm hợp lệ, truyền năm ngoài khoảng ném `ValidationFailedException("year", ...)`.
  - Cập nhật & mở rộng `ListDecksTests`, `UpdateDeckTests`: kiểm chứng `todayQueue` khớp `Sm2DailyLimit` và chỉ gọi truy vấn gom nhóm 1 lần.
- **Integration tests (PostgreSQL):**
  - `ReviewHeatmapTests`: ghi `ReviewLogs` qua biên ngày và nhiều ngày khác nhau, kiểm chứng `GET /api/review/heatmap`, `?year=...`, `400` khi `year` sai, và **cô lập 2 không gian ẩn danh (R1)** (AC 6).
  - Mở rộng `DeckCountsQueryTests`: kiểm chứng SQL `LearningDue` + `todayQueue` qua `GET /api/decks` khớp hoàn toàn với tính toán Domain kể cả sau khi đã chấm một số thẻ trong ngày.
  - Mở rộng `CardsPageMarkupTests`: kiểm chứng markup `data-sf-today-new` / `learn` / `due`, `#sf-review-heatmap`, `heatmap.js` không `innerHTML`, `cards.css` không màu hex cứng, trang `/the` không inline `<svg>`.
- **Browser QA + Impeccable audit/polish:** Kiểm tra trực tiếp trên localhost ở Light `1440×900` và Dark `1024×768`.
