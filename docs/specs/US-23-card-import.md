# US-23: Nhập thẻ hàng loạt

| Mục | Giá trị |
|---|---|
| Module | Cards |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 2 |
| Người phụ trách | dangquanganh-0909 (Quang Anh) |
| Issue | #74 |
| Phụ thuộc | [US-22](US-22-cards-crud.md) (`Card.CreateNew`, `Card.NormalizeContent`, trang `/the/{id}`) |

## Bối cảnh

Gõ từng thẻ rất chậm. Người học thường đã có danh sách từ vựng trong Excel, ghi chú hoặc Anki. US này cho dán văn bản (hoặc chọn tệp văn bản), xem trước rồi mới nhập.

## User story

Là học sinh, tôi muốn dán hàng loạt từ file hoặc văn bản (mỗi dòng một thẻ) để tạo thẻ nhanh thay vì gõ từng thẻ.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Parser | Hàm thuần `CardImportParser` trong Domain của Cards, tự viết (không thêm thư viện). Đầu vào: văn bản và dấu phân tách; đầu ra: các dòng hợp lệ và danh sách lỗi theo số dòng. |
| Chuẩn bị văn bản | Bỏ BOM UTF-8; chấp nhận `\r\n`, `\n`, `\r`; bỏ qua dòng trống. Với `Tab`, các dòng bắt đầu bằng `#` **trước dòng dữ liệu đầu tiên** là tiêu đề của tệp Anki và bị bỏ qua. |
| `Tab` | Cột 1 là mặt trước, cột 2 là mặt sau, các cột sau (ví dụ thẻ gắn nhãn của Anki) bỏ qua. |
| `Comma`, `DashSpaced` | Cắt ở dấu phân tách **đầu tiên**; phần còn lại là mặt sau (nên `apple, quả táo, trái cây` cho mặt sau `quả táo, trái cây`). `DashSpaced` là chuỗi " - " (có khoảng trắng hai bên). |
| Dấu nháy | Với `Tab` và `Comma`, trường bọc trong `"..."` được đọc kiểu CSV: giữ xuống dòng và dấu phân tách bên trong, `""` là một dấu nháy. Số dòng báo lỗi là dòng bắt đầu của bản ghi. |
| Kiểm tra | Mỗi mặt dùng `Card.NormalizeContent` (khác rỗng, tối đa 2.000 ký tự, không NUL). Thiếu dấu phân tách, thiếu mặt, thiếu dấu nháy đóng là lỗi của dòng đó. Trả tối đa 100 lỗi đầu tiên. |
| Trùng | So mặt trước đã chuẩn hóa, dạng NFC, không phân biệt hoa thường, với thẻ **trong cùng bộ** và với các dòng phía trước trong chính văn bản dán. `Skip` (mặc định) bỏ qua; `AddAnyway` thêm cả. |
| Giới hạn | Văn bản tối đa 2.000.000 ký tự và tối đa 1.000 dòng dữ liệu mỗi lần: vượt thì `400` ở `text`. Tổng thẻ sau nhập vượt 5.000 (R9) thì `422`, **không thêm thẻ nào**. |
| Dòng lỗi | Khi nhập, dòng hợp lệ vẫn được thêm, dòng lỗi bị bỏ qua. `skipped` = số trùng bị bỏ + số dòng lỗi. |
| Tệp | Trình duyệt đọc tệp (`FileReader`, UTF-8) rồi đưa nội dung vào ô văn bản. Server không nhận tệp và không ghi đĩa. |
| Rate limit | Hợp đồng có `429` nhưng US-07 chưa làm: bỏ qua ở US này. |
| Thứ tự | Không hứa giữ đúng thứ tự dòng khi ôn thẻ mới (cùng thời điểm tạo). |

## Tiêu chí chấp nhận (AC)

1. **Given** trang một bộ **When** bấm "Nhập hàng loạt" **Then** mở hộp thoại có ô văn bản, nút chọn tệp, chọn dấu phân tách (Tab, dấu phẩy, " - "), nút "Xem trước".
2. **Given** văn bản hợp lệ theo từng dấu phân tách (kể cả có BOM) **When** xem trước **Then** thấy số thẻ hợp lệ, số trùng, lỗi theo số dòng; **chưa** có thẻ nào được tạo.
3. **Given** tệp xuất từ Anki "Notes in Plain Text" (có dòng `#separator:tab`, trường nhiều dòng trong dấu nháy, cột nhãn) **When** chọn tệp và nhập **Then** mặt trước và sau đúng, không có thẻ rác từ dòng tiêu đề.
4. **Given** dòng thiếu dấu phân tách hoặc thiếu một mặt **Then** dòng đó vào danh sách lỗi kèm số dòng; các dòng khác vẫn nhập được.
5. **Given** thẻ trùng mặt trước trong bộ hoặc lặp trong văn bản **When** chọn "Bỏ qua thẻ trùng" **Then** không thêm; **When** chọn "Vẫn thêm" **Then** thêm cả.
6. **Given** xem trước có thẻ hợp lệ **When** bấm "Nhập N thẻ" **Then** thẻ được tạo với lịch như thẻ mới (US-22), danh sách và số liệu bộ cập nhật không tải lại, có thông báo "Đã thêm X thẻ, bỏ qua Y".
7. **Given** hơn 1.000 dòng dữ liệu **Then** báo "Tối đa 1.000 thẻ mỗi lần", không nhập được.
8. **Given** không gian sẽ vượt 5.000 thẻ **When** nhập **Then** `422`, không thẻ nào được thêm, thông báo nói rõ trần.
9. **Given** đổi nội dung hoặc dấu phân tách sau khi xem trước **Then** nút "Nhập" bị khóa tới khi xem trước lại.
10. **Given** hai không gian ẩn danh **When** B gọi xem trước hoặc nhập vào bộ của A **Then** `404`, bộ của A không đổi.

## API

Theo [paths/cards.yaml](../api/paths/cards.yaml): `POST /api/decks/{deckId}/cards/import/preview` và `POST /api/decks/{deckId}/cards/import` với `{ text, separator, duplicates }`.

## Dữ liệu

Bảng `Cards` đã có. **Không có migration.** Thêm tất cả trong một lần lưu (nguyên tử).

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Thẻ". File `wwwroot/cards/import.js`. Gợi ý trong hộp thoại: "Xuất từ Anki: chọn Notes in Plain Text, bỏ chọn kèm HTML." Nội dung xem trước và lỗi chèn bằng `textContent`. Có trạng thái đang gửi, lỗi mạng (toast không tự tắt, giữ nguyên văn bản đã dán).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain), bắt buộc: Tab, dấu phẩy, " - ", BOM, tiêu đề Anki, trường trong dấu nháy nhiều dòng, dòng lỗi, mặt quá 2.000 ký tự, phát hiện trùng, trần 1.000.
- Test use case với port giả: hai chính sách trùng, trần 5.000 không thêm gì, bộ không có.
- Integration test: AC 6, 8, 10 (hai không gian, bắt buộc).
- Kiểm tay trên trình duyệt: AC 1, 3 (một tệp Anki thật hoặc tự tạo đúng định dạng), 9; không lỗi Console.
- Thịnh review parser.

## Ngoài phạm vi

- Xuất bộ thẻ, nhập `.apkg`, ảnh và âm thanh, HTML, nhập vào nhiều bộ cùng lúc.
