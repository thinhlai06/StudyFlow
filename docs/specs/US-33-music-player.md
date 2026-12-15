# US-33: Trình phát nhạc

| Mục | Giá trị |
|---|---|
| Module | Music |
| Ưu tiên | Should |
| Story point | 3 |
| Sprint | Sprint 3 |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #109 |
| Phụ thuộc | US-28 (đã merge), [US-32](US-32-music-library.md); Dũng xác nhận OQ4 và cập nhật [ADR-0010](../adr/0010-youtube-music.md) trước khi code |

## Bối cảnh

Sau khi có thư viện nhạc (US-32), người học cần phát nhạc ngay trên trang `/tap-trung` cạnh đồng hồ Pomodoro mà không rời ứng dụng, tuân thủ nghiêm ngặt điều khoản YouTube IFrame Player API ([ADR-0010](../adr/0010-youtube-music.md), R10).

## User story

Là học sinh, tôi muốn phát nhạc ngay trong trang Tập trung với các nút cơ bản để vừa học vừa nghe mà không rời ứng dụng.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Tuân thủ điều khoản YouTube (ADR-0010, R10) | Dùng **YouTube IFrame Player API** chính thức (`https://www.youtube.com/iframe_api`, không cần API key). Khung player **luôn hiển thị** trên trang `/tap-trung` với kích thước tối thiểu `200x200` px (khuyến nghị tỷ lệ `16:9` chiếm đủ chiều rộng cột phải, ví dụ `320x180` trở lên hoặc `360x203`). **Cấm** ẩn (`display: none`, `visibility: hidden`, `opacity: 0`), **cấm** đặt bất kỳ overlay hay nút nào đè lên khung video. Mọi nút điều khiển của StudyFlow đặt **bên ngoài** khung player. |
| Giải quyết mâu thuẫn tự phát / nghỉ Pomodoro | Không tự phát khi mới tải trang (người dùng phải tự bấm Phát hoặc chọn bài). Khi bật công tắc "Tự tạm dừng khi vào giờ nghỉ": lúc Pomodoro chuyển sang `short-break` hoặc `long-break`, trình phát **tự gọi `pauseVideo()`** nếu đang phát; lúc Pomodoro quay lại phiên `focus`, nếu người dùng đã từng tương tác với player trong phiên trang này thì thử `playVideo()`, đồng thời nếu trình duyệt chặn tự phát hoặc player không chuyển sang trạng thái đang phát thì hiển thị nút nổi bật **"Phát tiếp nhạc"** (không báo lỗi giả, không im lặng bỏ qua). |
| Giao tiếp Focus <-> Music không vi phạm Hexagonal | `Focus/Views/Focus/Index.cshtml` chỉ nhúng `<vc:music-panel />` theo tên (không tham chiếu C# sang module `Music`). Đồng hồ Pomodoro (`wwwroot/focus/pomodoro.js`) phát sự kiện DOM `window.dispatchEvent(new CustomEvent('sf:pomodoro-state', { detail: { phase, running } }))`; `wwwroot/music/music-player.js` lắng nghe sự kiện này. Hai module hoàn toàn độc lập về C#. |
| Điều khiển cơ bản | Phát / Tạm dừng, Bài trước / Bài sau (theo danh sách thư viện hiện có), Thanh chỉnh âm lượng (0 đến 100) + nút tắt tiếng, Nút Lặp (tắt / lặp 1 bài / lặp danh sách), Nút Ngẫu nhiên (shuffle). Hỗ trợ cả mục đơn (`loadVideoById`) và playlist (`loadPlaylist({ listType: 'playlist', list: playlistId })`). |
| Lưu trạng thái cục bộ | Lưu trong `localStorage` (`sf.music.prefs`): `volume` (mặc định 60), `muted`, `lastItemId`, `loopMode`, `shuffle`, `autoPauseOnBreak` (mặc định `true`). Sau F5, khôi phục âm lượng, công tắc và chọn sẵn bài đang nghe ở trạng thái chờ bấm Phát. |
| Xử lý lỗi phát từ YouTube | Lắng nghe sự kiện `onError` của YT.Player (mã `100` video không tồn tại, `101`/`150` chủ video tắt nhúng): hiển thị thông báo tiếng Việt rõ ràng dưới khung player (kèm nút "Chuyển bài tiếp" nếu thư viện còn bài khác), không làm treo trang. |
| Không có API mới / Không migration | Toàn bộ đọc/ghi danh sách dùng API của US-32 (`/api/music`). **Không có migration.** |

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng mở `/tap-trung` đã có ít nhất 1 bài trong thư viện **When** bấm chọn một bài hoặc bấm nút Phát **Then** YouTube IFrame Player nạp và phát đúng video (hoặc playlist); khung video luôn hiển thị rõ (`≥ 200x200` px) và không có phần tử nào che đè lên.
2. **Given** nhạc đang phát **When** bấm Tạm dừng, Bài sau, Bài trước, kéo thanh âm lượng, bật Lặp hoặc Ngẫu nhiên **Then** player phản hồi tương ứng và giao diện nút cập nhật đúng trạng thái (dùng được bằng bàn phím, vùng bấm ≥ 44px).
3. **Given** người dùng chỉnh âm lượng 35% và đang chọn bài số 2 **When** tải lại trang (F5) **Then** âm lượng vẫn là 35%, bài số 2 vẫn được chọn sẵn và **không tự phát** cho tới khi người dùng bấm.
4. **Given** công tắc "Tự tạm dừng khi vào giờ nghỉ" đang bật và nhạc đang phát **When** Pomodoro chuyển sang Nghỉ ngắn hoặc Nghỉ dài **Then** nhạc tự tạm dừng; **When** Pomodoro bắt đầu lại phiên Học **Then** nhạc phát lại hoặc hiện nút "Phát tiếp nhạc" nếu trình duyệt chặn tự phát.
5. **Given** một bài trong thư viện sau này bị chủ video khóa nhúng hoặc xóa (`onError` 100/101/150) **When** chọn phát bài đó **Then** hiện thông báo tiếng Việt rõ ràng và cho phép chuyển sang bài khác, không lỗi JS Console.
6. **Given** thư viện đang trống **When** mở `/tap-trung` **Then** khối trình phát hiện trạng thái trống gọn gàng, gợi ý dán link YouTube (US-32) hoặc chọn playlist gợi ý (US-34).
7. **Given** kiểm tra kiến trúc (`StudyFlow.Architecture.Tests`) **Then** mọi test ranh giới module đều xanh (Focus và Music không tham chiếu chéo C#).

## API

Không thêm endpoint mới; dùng `GET /api/music` của US-32.

## Dữ liệu

Không có bảng hoặc cột mới. Trạng thái người dùng (âm lượng, bài cuối, lặp, ngẫu nhiên, tự tạm dừng khi nghỉ) lưu trong `localStorage` của trình duyệt.

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Tập trung"; [ADR-0010](../adr/0010-youtube-music.md).

- ViewComponent `MusicPanel` đặt tại `Modules/Music/Components/MusicPanelViewComponent.cs`, view tại `Modules/Music/Views/Components/MusicPanel/Default.cshtml`, nhúng vào cột phải của `/tap-trung` bên dưới thẻ "Hôm nay".
- Các file tĩnh: `wwwroot/music/music-player.js`, `wwwroot/music/music.css` (nạp có `asp-append-version="true"`).
- Nút điều khiển dùng Bootstrap Icons qua `<icon>`, không emoji, vùng bấm tối thiểu 44px, đủ độ tương phản ở cả giao diện Sáng và Tối.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit/Architecture test: `Architecture.Tests` xác nhận không có tham chiếu chéo C# giữa `Focus` và `Music`.
- Integration test: `GET /tap-trung` trả `200` và render đúng khung `MusicPanel` với các thuộc tính `data-sf-music-*`.
- Kiểm tay trên trình duyệt (Chrome/Edge, độ rộng 1024px+, cả Sáng và Tối):
  - AC 1 đến 6 với video đơn, playlist, và video lỗi nhúng.
  - Đo kích thước khung player (`>= 200x200` px), xác nhận không bị che bởi modal/toast/nút.
  - Xác nhận không có lỗi Console.

## Ngoài phạm vi

- Phát nhạc liên tục khi chuyển sang trang khác (ứng dụng MVC tải lại trang khi điều hướng, xem R10).
- Âm thanh nền có sẵn không phụ thuộc YouTube (US-35, phương án dự phòng nếu OQ4 không đạt).
- Bộ chỉnh âm (equalizer), lời bài hát, tìm kiếm YouTube.
