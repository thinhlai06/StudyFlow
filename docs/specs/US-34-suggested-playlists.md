# US-34: Playlist gợi ý

| Mục | Giá trị |
|---|---|
| Module | Music |
| Ưu tiên | Should |
| Story point | 1 |
| Sprint | Sprint 3 |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #110 |
| Phụ thuộc | [US-32](US-32-music-library.md) |

## Bối cảnh

Người mới vào trang `/tap-trung` thường chưa có sẵn link YouTube để nghe ngay. Một danh sách nhỏ gồm 5 đến 8 mục tập trung gợi ý (lofi, tiếng mưa, white noise, piano không lời) đã kiểm tra nhúng được giúp người học có nhạc ngay bằng 1 cú bấm.

## User story

Là học sinh mới, tôi muốn có sẵn vài playlist tập trung (lofi, mưa, white noise) để nghe ngay mà chưa cần tìm link.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Nguồn dữ liệu gợi ý | Danh sách tĩnh (seed) trong code tại `Domain/Modules/Music/SuggestedMusicCatalog.cs`, gồm **5 đến 8 mục** (tối thiểu có đủ nhóm: Lofi học bài, Tiếng mưa, White noise, Piano/Không lời). Không tạo bảng DB riêng, không gọi Internet khi phục vụ `GET /api/music/suggestions`. |
| Kiểm chứng link trước khi merge | Dũng phải kiểm tra thực tế từng `videoId` / `playlistId` trong danh sách seed trên trình duyệt (nhúng được qua YouTube IFrame Player API, không bị lỗi 101/150) trước khi mở PR. |
| Cách thêm vào thư viện | Bấm "Thêm" ở một mục gợi ý trên giao diện sẽ gọi `POST /api/music` với URL dựng từ `videoId`/`playlistId` và `title` của mục gợi ý đó (giữ nguyên toàn bộ luồng kiểm tra R10 và trần 50 mục R9 của US-32). |
| Chống thêm trùng trên UI | Giao diện so sánh danh sách gợi ý với thư viện hiện tại của người dùng theo `videoId` / `playlistId`: mục nào đã có trong thư viện thì đổi nút thành trạng thái "Đã có" (disabled). |
| Không migration | Không thay đổi cơ sở dữ liệu. |

## Tiêu chí chấp nhận (AC)

1. **Given** gọi `GET /api/music/suggestions` **When** thành công **Then** trả `200` với mảng từ 5 đến 8 mục đúng schema `SuggestedMusic` (`title`, đúng một trong `videoId` hoặc `playlistId` hợp lệ theo regex R10).
2. **Given** người dùng mở khối nhạc trên `/tap-trung` **When** xem khu vực "Gợi ý tập trung" **Then** thấy 5 đến 8 mục gợi ý với tên tiếng Việt rõ ràng và nút "Thêm" (1 cú bấm).
3. **Given** bấm "Thêm" ở một mục gợi ý chưa có trong thư viện **When** `POST /api/music` trả `201` **Then** mục đó xuất hiện ngay trong thư viện cá nhân, nút chuyển sang "Đã có" và phát được trên trình phát (US-33).
4. **Given** thư viện đã đủ 50 mục **When** bấm "Thêm" một mục gợi ý **Then** hiện thông báo rõ đã đạt giới hạn 50 mục (từ `422` của US-32).
5. **Given** tải danh sách gợi ý gặp lỗi mạng **Then** hiển thị thông báo lỗi nhẹ kèm nút "Thử lại", không làm hỏng thư viện cá nhân hoặc đồng hồ Pomodoro.

## API

Theo [paths/music.yaml](../api/paths/music.yaml) và [schemas/music.yaml](../api/schemas/music.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/music/suggestions` | Trả mảng 5 đến 8 `SuggestedMusic` cố định (`200`). |

## Dữ liệu

Không có bảng mới. Danh sách nằm ở `SuggestedMusicCatalog` trong Domain. **Không có migration.**

## Giao diện

- Đặt thành một khối gọn ("Gợi ý tập trung") trong `MusicPanel` trên trang `/tap-trung`, mở rộng/thu gọn được hoặc nằm ngay dưới danh sách thư viện (đặc biệt nổi bật khi thư viện đang trống).
- Mỗi mục gợi ý có tên tiếng Việt (`textContent`) và nút "Thêm" / nhãn "Đã có" (vùng bấm ≥ 44px, dùng `<icon name="plus-lg" />` / `<icon name="check2" />`, không emoji).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `SuggestedMusicCatalog.Items` có từ 5 đến 8 phần tử; mỗi phần tử có tên hợp lệ và đúng 1 trong `VideoId` (11 ký tự hợp lệ) hoặc `PlaylistId` (10-64 ký tự hợp lệ); không có ID trùng nhau.
- Integration test: `GET /api/music/suggestions` trả `200` với JSON khớp schema.
- Kiểm tay trên trình duyệt: kiểm tra từng mục gợi ý thêm được bằng 1 cú bấm, trạng thái "Đã có" giữ nguyên sau F5, và phát thực tế được bằng YouTube IFrame Player (không lỗi 101/150).

## Ngoài phạm vi

- Lưu danh sách gợi ý trong cơ sở dữ liệu hay trang quản trị gợi ý.
- Gợi ý cá nhân hóa theo thói quen nghe.
- Tìm kiếm bài hát YouTube.
