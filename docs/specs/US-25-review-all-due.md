# US-25: Ôn tất cả đến hạn

| Mục | Giá trị |
|---|---|
| Module | Cards |
| Ưu tiên | Should |
| Story point | 2 |
| Sprint | Sprint 3 |
| Người phụ trách | dangquanganh-0909 (Quang Anh) |
| Issue | #106 |
| Phụ thuộc | US-24a, US-24b (đã merge) |

## Bối cảnh

Ở US-24b, mỗi phiên chỉ ôn một bộ thẻ và `/the/on` tạm chuyển hướng sang bộ có nhiều thẻ nhất. Người học nhiều môn muốn bấm một nút duy nhất "Ôn tất cả đến hạn" từ trang Hôm nay hoặc trang Thẻ để ôn gộp toàn bộ thẻ đến hạn của mọi bộ trong một phiên liền mạch mà vẫn tôn trọng hạn mức mỗi ngày của từng bộ (R7).

## User story

Là học sinh, tôi muốn ôn tất cả thẻ đến hạn của mọi bộ trong một phiên để mỗi ngày chỉ cần bấm một nút.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Đường dẫn `/the/on` | Thay đổi `CardsController.ReviewEntry` (`GET /the/on`) từ chuyển hướng sang render màn "Ôn tất cả đến hạn" (dùng `_LayoutBare`). Trước khi vào thẻ đầu tiên (hoặc ngay trên màn chờ khi còn thẻ), hiển thị tóm tắt các bộ có thẻ cần ôn hôm nay (tên bộ, số thẻ ôn + số thẻ mới còn trong hạn mức) kèm nút "Bắt đầu ôn"; nếu không còn thẻ nào trong hạn mức của mọi bộ thì hiện màn "Xong hôm nay" kèm nút "Về Hôm nay" và "Về Bộ thẻ". |
| Lối vào | Nút "Ôn thẻ đến hạn" ở trang Hôm nay (`/`) đã trỏ tới `/the/on`. Thêm nút "Ôn tất cả đến hạn" trên thanh hành động trang `/the` (hiện khi có ít nhất 1 bộ thẻ). |
| `GET /api/review/queue` không có `deckId` | Bỏ luật trả `400` khi thiếu `deckId` trong `GetReviewQueueQuery`. Khi `deckId == null`: duyệt toàn bộ bộ thẻ của không gian hiện tại; với từng bộ, tính `Sm2DailyLimit.Calculate(todayEntriesOfDeck, deck.NewPerDay, deck.ReviewPerDay)` và chỉ lấy tối đa `RemainingReviewCards` thẻ ôn đến hạn và `RemainingNewCards` thẻ mới của bộ đó (R7). |
| Thứ tự trộn thẻ | Thẻ ôn đến hạn của mọi bộ xếp trước, sắp theo `DueAt` tăng dần rồi `Id` (tự nhiên trộn các bộ theo mức độ gấp). Tiếp theo là thẻ mới của các bộ, trộn xen kẽ theo vòng tròn (round-robin) giữa các bộ theo thứ tự `Deck.CreatedAt`, `Deck.Id` (bên trong mỗi bộ sắp theo `Card.CreatedAt`, `Card.Id`) để một bộ lớn không chiếm trọn đầu phiên. |
| Tổng hạn mức trả về | `newRemaining` và `reviewRemaining` trong `ReviewQueue` là tổng phần còn lại của tất cả các bộ. `doneToday = (cards.Count == 0)`. |
| Tên bộ trên thẻ ôn | Bổ sung trường tùy chọn `deckName` (string) vào `ReviewCard` trong [schemas/review.yaml](../api/schemas/review.yaml) để khi ôn trộn nhiều bộ, màn ôn hiện rõ tên bộ của thẻ đang xem. Tương thích ngược hoàn toàn với US-24b. |
| Ghi `StudyLog` | Tái dùng `POST /api/review/sessions` với `deckId: null` (đã hỗ trợ từ US-24b): ghi một dòng `StudyLog` loại `Review` với `SubjectId = null` và `SessionKey` duy nhất (R4). |
| Không migration | Dùng nguyên bảng `Decks`, `Cards`, `ReviewLogs`, `StudyLogs`. |

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng có 2 bộ thẻ (Toán còn 3 thẻ đến hạn, Anh còn 2 thẻ đến hạn) **When** bấm "Ôn tất cả đến hạn" từ `/the` hoặc "Ôn thẻ đến hạn" từ `/` **Then** mở `/the/on` hiện tóm tắt theo từng bộ (tên bộ, số thẻ ôn, số thẻ mới) và nút "Bắt đầu ôn".
2. **Given** người dùng bấm "Bắt đầu ôn" tại `/the/on` **When** gọi `GET /api/review/queue` (không có `deckId`) **Then** trả đủ 5 thẻ của cả 2 bộ, thẻ ôn đến hạn đứng trước thẻ mới, mỗi thẻ mang `deckName` và hiển thị tên bộ tương ứng trên màn ôn.
3. **Given** bộ A có 30 thẻ mới (`newPerDay = 5`), bộ B có 30 thẻ mới (`newPerDay = 3`) **When** gọi `GET /api/review/queue` không `deckId` **Then** hàng đợi chỉ chứa đúng 5 thẻ mới của A và 3 thẻ mới của B (trộn xen kẽ A-B-A-B-A-B-A-A), không vượt hạn mức của bất kỳ bộ nào (R7).
4. **Given** đang ôn phiên trộn tại `/the/on` **When** bấm Space hiện đáp án và phím 1-4 chấm thẻ (kể cả Again quay lại cuối phiên) **Then** mỗi thẻ được cập nhật SM-2 đúng bộ của nó, ghi `ReviewLogs`, tiến độ phiên cập nhật đúng.
5. **Given** đã chấm ít nhất 1 thẻ ở phiên trộn **When** hoàn tất hoặc bấm "Thoát" **Then** gửi `POST /api/review/sessions` với `deckId: null`, ghi đúng 1 dòng `StudyLog` loại `Review` không gắn môn, idempotent theo `sessionKey`.
6. **Given** mọi bộ đều đã hết thẻ trong hạn mức hôm nay **When** mở `/the/on` **Then** hiện màn "Xong hôm nay" kèm nút "Về Hôm nay" và "Về Bộ thẻ".
7. **Given** hai không gian ẩn danh A và B **When** B gọi `GET /api/review/queue` (không `deckId`) **Then** chỉ trả thẻ thuộc không gian B, tuyệt đối không lẫn thẻ của A (R1).

## API

Theo [paths/review.yaml](../api/paths/review.yaml) và [schemas/review.yaml](../api/schemas/review.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/review/queue` | Không có `deckId`: hàng đợi hợp nhất mọi bộ, tôn trọng hạn mức từng bộ. |
| POST | `/api/review/answers` | Tái dùng nguyên từ US-24b. |
| POST | `/api/review/sessions` | Tái dùng nguyên từ US-24b với `deckId: null`. |

## Dữ liệu

- Bảng `Decks`, `Cards`, `ReviewLogs`, `StudyLogs` đã có. **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Thẻ" (Ôn tất cả đến hạn) và "Ôn thẻ".

- Tái dùng `wwwroot/cards/review.js` (truyền chế độ `deckId = null` qua `data-sf-deck-id=""`) và `cards.css`.
- Màn tóm tắt trước khi ôn liệt kê từng bộ có thẻ cần ôn, rồi chuyển mượt sang thẻ đầu tiên ngay trong trang (không tải lại) khi bấm "Bắt đầu ôn".
- Trên thẻ ôn, hiển thị nhãn nhỏ tên bộ (`deckName`) bằng `textContent`.
- Đủ 3 trạng thái tải, trống ("Xong hôm nay"), lỗi (nút "Thử lại"); dùng được hoàn toàn bằng bàn phím.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Test use case (Application): `GetReviewQueueQuery` với `deckId == null` kiểm chứng hạn mức từng bộ (R7), thứ tự thẻ ôn trước thẻ mới, trộn xen kẽ thẻ mới, `deckName` đúng, và không có bộ/thẻ nào trả `doneToday = true`.
- Integration test (PostgreSQL thật): `GET /api/review/queue` không `deckId` với nhiều bộ có `ReviewLogs` trong ngày; chấm thẻ ở nhiều bộ; ghi `StudyLog` với `deckId = null`; cô lập hai không gian ẩn danh (AC 7).
- Kiểm tay trên trình duyệt: từ `/` và `/the` vào `/the/on`, ôn trọn phiên nhiều bộ bằng bàn phím, kiểm tra Streak/StudyLog sau phiên; cả Sáng và Tối, không lỗi Console.

## Ngoài phạm vi

- Hoàn tác câu trả lời (US-26).
- Tùy chọn chọn lọc vài bộ nhất định để ôn gộp.
- Ôn trước hạn (custom study).
