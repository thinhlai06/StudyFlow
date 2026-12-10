# US-09: Giao diện Sáng/Tối

| Mục | Giá trị |
|---|---|
| Module | Platform |
| Ưu tiên | Should (kéo từ Backlog vào Sprint 2 ngày 2026-12-10; cắt trước các mục Must nếu trễ) |
| Story point | 2 |
| Sprint | Sprint 2 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #80 |
| Phụ thuộc | Layout và design tokens (đã có); issue #67 (lịch chưa nhận màu theo token) phải xong để trang Lịch đạt AC |

## Bối cảnh

Phần nền đã có từ Sprint 0: `wwwroot/css/tokens.css` có đủ bảng màu sáng và tối, `wwwroot/js/theme-init.js` đặt `data-bs-theme` trước khi vẽ trang theo lựa chọn đã lưu hoặc theo hệ điều hành. Người dùng **chưa có nút để đổi**, và chưa ai rà các trang ở chế độ tối.

## User story

Là học sinh, tôi muốn đổi giao diện Sáng/Tối để học buổi tối đỡ mỏi mắt.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Vị trí nút | Đáy sidebar (theo [ui-ux-spec.md](../ux/ui-ux-spec.md)). Backlog ghi "ở Header", nhưng layout không có header chung cho mọi trang còn sidebar thì có. |
| Kiểu nút | Một nút hai trạng thái, vùng bấm 44px, có chữ: đang sáng thì "Giao diện tối" (icon `moon-stars`), đang tối thì "Giao diện sáng" (icon `sun`). |
| Lưu lựa chọn | `localStorage` khóa `sf-theme` (`light` hoặc `dark`), như `theme-init.js` đang đọc. Không lưu ở server, không có API. Trình duyệt chặn `localStorage` thì nút vẫn đổi được trong trang hiện tại, không lỗi. |
| Mặc định | Chưa chọn thì theo `prefers-color-scheme`, và đổi theo ngay khi hệ điều hành đổi. Đã bấm nút thì giữ lựa chọn. |
| Nhiều tab | Tab khác đổi theo qua sự kiện `storage`. |
| Báo cho thành phần khác | Khi đổi, bắn sự kiện `sf:theme-change` trên `document` để thành phần tự vẽ màu bằng JS (nếu có) cập nhật. |
| Trang không có sidebar | Trang lỗi và trang ôn thẻ (`_LayoutBare`) theo lựa chọn đã lưu nhưng không có nút. |
| Sửa màu | Chỉ dùng token `--sf-*`. Chỗ nào của module khác còn sai ở chế độ tối thì mở issue cho chủ module, trừ sửa nhỏ một dòng màu được chủ module đồng ý trên PR. |

## Tiêu chí chấp nhận (AC)

1. **Given** bất kỳ trang nào có sidebar **When** bấm nút **Then** cả trang đổi sáng hoặc tối ngay, không tải lại; chữ và icon của nút đổi theo.
2. **Given** đã chọn tối **When** tải lại hoặc sang trang khác **Then** vẫn tối và không nháy trắng trước khi vẽ.
3. **Given** chưa chọn lần nào **Then** theo cài đặt hệ điều hành; đổi cài đặt hệ điều hành thì trang đổi theo.
4. **Given** đã chọn **When** hệ điều hành đổi **Then** giữ lựa chọn của người dùng.
5. **Given** hai tab đang mở **When** đổi ở tab này **Then** tab kia đổi theo.
6. **Given** `localStorage` bị chặn **Then** nút vẫn đổi được, không lỗi Console.
7. **Given** chế độ tối **When** đi qua mọi trang đã có (Hôm nay, Lịch, Plan, Việc, Thẻ và trang trong bộ, Tập trung, Môn học, Cài đặt, trang lỗi) kể cả modal, toast, ô chọn môn **Then** không có vùng nền trắng sót lại, chữ đạt tương phản 4.5:1 (chữ lớn và viền ô nhập 3:1), thông tin không chỉ dựa vào màu.
8. **Given** chỉ dùng bàn phím **Then** Tab tới được nút, thấy focus, Enter hoặc Space đổi được.

## API

Không có.

## Dữ liệu

Không đổi. **Không có migration.**

## Giao diện

- Nút đặt trong `Views/Shared/Components/Sidebar/Default.cshtml`, đẩy xuống đáy sidebar; style ở `wwwroot/css/site.css`.
- Logic ở `wwwroot/js/theme-toggle.js`, nạp từ `_Layout.cshtml`; `theme-init.js` giữ nguyên vai trò đặt theme sớm.
- Thuộc tính `data-bs-theme="light"` viết cứng trên `<html>` chỉ là giá trị ban đầu, script đè lên trước khi vẽ.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Integration test: mọi trang có sidebar chứa nút (có nhãn chữ) và nạp `theme-init.js` trong `<head>` trước CSS.
- Kiểm tay trên trình duyệt: AC 1 đến 8; giả lập `prefers-color-scheme` bằng DevTools; kiểm tương phản bằng DevTools; rà ở 1024px; không lỗi Console.

## Ngoài phạm vi

- Lưu theme theo không gian ở server (US-05 xét sau), nhiều bảng màu, tự đổi theo giờ, chế độ tương phản cao riêng.
