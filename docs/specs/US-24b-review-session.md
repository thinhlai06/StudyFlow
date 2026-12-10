# US-24b: Phiên ôn thẻ

| Mục | Giá trị |
|---|---|
| Module | Cards |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 2 |
| Người phụ trách | dangquanganh-0909 (Quang Anh) |
| Issue | #73 |
| Phụ thuộc | US-22, [US-24a](US-24a-sm2-scheduler.md) (`Sm2Scheduler`, `Sm2DailyLimit`), [US-27](US-27-studylog.md) (`IStudyLogService`); khung trang Hôm nay của [US-36](US-36-today.md) để thấy widget |

## Bối cảnh

Đây là chỗ người học thực sự ôn: hiện mặt trước, nghĩ, xem đáp án, chấm một trong bốn mức. Lịch ôn do `Sm2Scheduler` tính; thời gian ôn ghi vào `StudyLog` để tính streak (R4). Trong lúc chờ US-24a có thể dựng giao diện và use case với bộ lập lịch giả qua một interface nội bộ, rồi thay bằng bản thật.

## User story

Là học sinh, tôi muốn ôn thẻ theo lặp lại ngắt quãng (SM-2) với 4 mức Again/Hard/Good/Easy để nhớ lâu mà không phải ôn dồn.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Đường dẫn trang | `/the/{id:guid}/on` ôn một bộ. `/the/on` chuyển hướng tới bộ có nhiều thẻ cần ôn nhất hôm nay; không có bộ nào thì về `/the`. Nút "Ôn thẻ đến hạn" ở Hôm nay trỏ tới `/the/on`; US-25 sau này đổi trang này thành ôn trộn mọi bộ. |
| `deckId` | Bắt buộc cho tới US-25: `GET /api/review/queue` thiếu `deckId` trả `400`. |
| Hàng đợi | Thẻ ôn trước: `State` khác `New` và `DueAt` trước 00:00 của ngày học kế tiếp, sắp theo `DueAt` rồi `Id`, lấy tối đa số còn lại của `reviewPerDay`. Sau đó thẻ mới: sắp theo `CreatedAt` rồi `Id`, lấy tối đa số còn lại của `newPerDay`. `doneToday = true` khi hàng đợi rỗng. |
| Đếm đã học hôm nay | Từ `ReviewLogs` của các thẻ trong bộ từ mốc 00:00 ngày học hiện tại (theo múi giờ chủ sở hữu), qua `Sm2DailyLimit`. |
| Chấm thẻ | `Card.ApplyReview(Sm2Result)` đổi các cột lập lịch; ghi một `ReviewLog` (`Grade`, `ReviewedAt` từ `IClock`, `IntervalBefore`, `IntervalAfter`) **trong cùng một lần lưu**. Không chặn chấm thẻ chưa đến hạn (thẻ Again quay lại trong phiên). |
| Đổi hợp đồng | `AnswerResult` thêm `intervals` (khoảng hẹn xem trước **sau** khi chấm) để thẻ quay lại cuối phiên hiện đúng nhãn nút. |
| Nhãn khoảng hẹn | Chuỗi "N ngày" do server tạo. |
| Thời gian phiên | Client cộng thời gian của từng thẻ (từ lúc hiện đến lúc chấm), mỗi thẻ tính tối đa 120 giây; `minutes` = tổng giây chia 60, làm tròn, tối thiểu 1, tối đa 240. Chưa chấm thẻ nào thì không ghi phiên. |
| Ghi phiên | Khi hết hàng đợi, khi bấm "Thoát", và khi rời trang (`pagehide`, `fetch` có `keepalive`). Một lần mở trang dùng một `sessionKey` (`crypto.randomUUID()`), nên gửi lặp không ghi đôi (R4). Sau khi đã ghi mà học tiếp thì dùng khóa mới. |
| `StudyLog` | `Kind = Review`, `EndedAtUtc` = giờ server, `SubjectId` = môn của bộ. `deckId` không tìm thấy (bộ vừa bị xóa) thì vẫn ghi, không gắn môn. |
| Số thẻ của phiên | `StudyLogs` không có cột số thẻ. Số thẻ đã ôn được lưu ở `ReviewLogs` (mỗi lượt một dòng); `cardsReviewed` trong yêu cầu chỉ được kiểm tra, không lưu. Không thêm migration. Đây là cách hiểu AC "ghi phút học và số thẻ" của backlog, cần Hiếu (PO) xác nhận. |
| Nút "Ôn ngay" | Hiện trên DeckCard và trang `/the/{id}` khi bộ có thẻ đến hạn hoặc thẻ mới. Hết hạn mức thì trang ôn hiện "Xong hôm nay". Không có chế độ "Ôn thêm". |

## Tiêu chí chấp nhận (AC)

1. **Given** bộ có thẻ cần ôn **When** bấm "Ôn ngay" **Then** mở trang ôn toàn màn hình (không sidebar) hiện mặt trước của thẻ đầu, tên bộ, tiến độ dạng "1 / 20", nút "Thoát"; mặt sau chưa hiện.
2. **Given** đang xem mặt trước **When** bấm Space hoặc Enter hoặc nút "Hiện đáp án" **Then** hiện mặt sau và bốn nút Again, Hard, Good, Easy, mỗi nút ghi khoảng hẹn kế tiếp và phím 1 đến 4.
3. **Given** đã hiện đáp án **When** bấm 1, 2, 3, 4 (Space là Good) **Then** thẻ được chấm, sang thẻ kế tiếp không tải lại trang; trước khi hiện đáp án, phím 1 đến 4 không có tác dụng; giữ phím không chấm liên tiếp nhiều thẻ.
4. **Given** chấm Again **Then** thẻ đó quay lại cuối phiên với nhãn nút mới; thanh tiến độ chưa tính thẻ đó là xong cho tới khi được chấm Hard, Good hoặc Easy.
5. **Given** chấm một thẻ **When** đọc lại bằng API **Then** `state`, `ease`, `intervalDays`, `reps`, `lapses`, `dueAt` đúng như `Sm2Scheduler`, và có thêm một dòng `ReviewLogs`.
6. **Given** bộ có 30 thẻ mới, `newPerDay` 20 **When** ôn hết **Then** chỉ 20 thẻ mới xuất hiện trong ngày, kể cả khi mở lại trang; sang ngày học kế tiếp còn 10. Tương tự với `reviewPerDay`; đổi hạn mức ở bộ thì áp dụng ngay.
7. **Given** hết hàng đợi **Then** hiện màn "Xong hôm nay" với số thẻ đã ôn, số phút, nút "Về Hôm nay".
8. **Given** đã chấm ít nhất một thẻ **When** phiên kết thúc hoặc bấm "Thoát" **Then** có đúng một dòng `StudyLog` loại `Review` với số phút theo quy tắc trên và môn của bộ; gửi lại cùng `sessionKey` không ghi thêm; không chấm thẻ nào thì không ghi.
9. **Given** lưu một lượt chấm thất bại (mất mạng, lỗi máy chủ) **Then** vẫn ở thẻ đó, có thông báo và nút "Thử lại"; không bỏ qua thẻ. Ghi phiên thất bại thì báo và cho thử lại.
10. **Given** nội dung thẻ có `**đậm**`, danh sách, hoặc `<script>` **Then** hiển thị bằng `renderCardText` như ở US-22, không chạy mã.
11. **Given** hai không gian ẩn danh **When** B gọi `queue` với bộ của A hoặc `answers` với thẻ của A **Then** `404`, dữ liệu A không đổi; trang `/the/{bộ của A}/on` là 404.
12. **Given** trang Hôm nay **Then** widget `DueCards` liệt kê các bộ còn thẻ cần ôn hôm nay (tên, "N đến hạn, M mới", nút "Ôn") và tổng số trong hạn mức; không còn thẻ thì ghi "Không còn thẻ cần ôn hôm nay"; chưa có bộ nào thì gợi ý "Tạo bộ thẻ".

## API

Theo [paths/review.yaml](../api/paths/review.yaml), [schemas/review.yaml](../api/schemas/review.yaml).

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/review/queue?deckId=` | Hàng đợi của một bộ. `400` thiếu `deckId`, `404` bộ không có. |
| POST | `/api/review/answers` | `{ cardId, grade }`. Trả `{ card, requeue, intervals }`. `400`, `404`. |
| POST | `/api/review/sessions` | `{ sessionKey, minutes, cardsReviewed, deckId }`. `204`; `400` khi dữ liệu sai. |

## Dữ liệu

- `Cards`, `ReviewLogs`, `StudyLogs` đã có. **Không có migration.**
- Ghi chú vào [data-dictionary.md](../data/data-dictionary.md): `ReviewLogs.IntervalBefore = 0` nghĩa là lượt ôn đầu của thẻ.

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Ôn thẻ"; [components.md](../ux/components.md), mục "Bộ thẻ và thẻ".

- View dùng `_LayoutBare`; `wwwroot/cards/review.js`, thêm style vào `cards.css`. Dùng lại `card-text.js`.
- Nút bị khóa trong khi gửi. Focus chuyển hợp lý để dùng được hoàn toàn bằng bàn phím; thanh tiến độ có `aria-valuenow`.
- Ba trạng thái: đang tải, "Xong hôm nay", lỗi tải (alert và "Thử lại").
- Widget: ViewComponent `DueCards`, view tại `~/Modules/Cards/Views/Components/DueCards/Default.cshtml` (xem quy ước widget ở [US-36](US-36-today.md)).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Test use case với port giả (Application): thứ tự và hạn mức hàng đợi, chấm thẻ ghi đúng thẻ và `ReviewLog`, ghi phiên gọi `IStudyLogService` đúng `Kind`, môn, khóa.
- Unit test: `Card.ApplyReview`.
- Integration test: AC 5, 6 (đổi giờ giả qua `IClock`), 8, 11 (hai không gian, bắt buộc), 12 (trang `/` chứa widget).
- Kiểm tay trên trình duyệt: AC 1 đến 4, 7, 9, 10; chỉ dùng bàn phím; không lỗi Console.

## Ngoài phạm vi

- Ôn trộn mọi bộ (US-25), hoàn tác lượt chấm (US-26), ôn trước hạn, thống kê, âm thanh hoặc ảnh trên thẻ.
