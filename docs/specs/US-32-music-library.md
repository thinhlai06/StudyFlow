# US-32: Thư viện nhạc

| Mục | Giá trị |
|---|---|
| Module | Music |
| Ưu tiên | Should |
| Story point | 2 |
| Sprint | Sprint 3 |
| Người phụ trách | phamdungx1303-dev (Dũng) |
| Issue | #108 |
| Phụ thuộc | US-28 (đã merge); ưu tiên hoàn thành US-18 (#76) trước hoặc song song |

## Bối cảnh

Học sinh hay mở tab YouTube riêng để nghe nhạc lofi khi học bằng Pomodoro và dễ bị cuốn sang video đề xuất khác. Thư viện nhạc cho phép dán link video hoặc playlist YouTube để lưu danh sách nhạc tập trung của riêng mình ngay trong StudyFlow, không cần khóa API và an toàn trước SSRF (R10, [ADR-0010](../adr/0010-youtube-music.md)).

## User story

Là học sinh, tôi muốn thêm nhạc tôi thích từ YouTube bằng cách dán link để nghe ngay trong ứng dụng và không phải mở YouTube (tránh bị cuốn vào video khác).

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Tách ID chống SSRF (R10) | Lớp thuần `YouTubeLinkParser` trong `Domain/Modules/Music`. Chỉ chấp nhận tên miền YouTube hợp lệ (`youtube.com`, `www.youtube.com`, `m.youtube.com`, `music.youtube.com`, `youtu.be`) với scheme `http`/`https`. Tách `VideoId` (`^[A-Za-z0-9_-]{11}$`) hoặc `PlaylistId` (`^[A-Za-z0-9_-]{10,64}$`). Tuyệt đối **không bao giờ** gọi HTTP tới URL do người dùng nhập. |
| Ưu tiên khi link có cả `v` và `list` | Nếu đường dẫn là `/playlist` và có `list=` → lưu dạng **Playlist** (`PlaylistId` có giá trị, `VideoId = null`). Nếu đường dẫn là `/watch`, `/shorts/{id}`, `/live/{id}`, `/embed/{id}`, hoặc `youtu.be/{id}` → lưu dạng **Video** (`VideoId` có giá trị, `PlaylistId = null`), bỏ qua các tham số thừa (`t`, `si`, `index`, `list=RD...`). Link không khớp trả `400` ở trường `url`. |
| Lấy tiêu đề và ảnh bìa qua oEmbed | Port `IYouTubeMetadataClient` ở `Application/Modules/Music`; bản hiện thực `YouTubeOEmbedClient` ở `Infrastructure/Modules/Music` dùng `IHttpClientFactory`, timeout **5 giây**, không follow redirect sang tên miền ngoài YouTube. Server **tự dựng** URL oEmbed cố định: `https://www.youtube.com/oembed?url=https://www.youtube.com/watch?v={videoId}&format=json` (hoặc `playlist?list={playlistId}`). Ảnh bìa tự dựng từ `videoId` (`https://i.ytimg.com/vi/{videoId}/hqdefault.jpg`) hoặc lấy `thumbnail_url` của oEmbed chỉ khi host là `i.ytimg.com` / `i9.ytimg.com`. |
| Xử lý phản hồi oEmbed | `200`: lấy `title` (nếu người dùng không nhập `title` riêng). `401` hoặc `403`: trả `400` ("Video hoặc playlist này không cho phép nhúng."). `404`: trả `400` ("Không tìm thấy video hoặc playlist YouTube (có thể đã bị xóa hoặc để riêng tư)."). Lỗi mạng / timeout / `429` / `5xx` (có thể xảy ra trên IP dùng chung của Render): nếu người dùng đã nhập `title` thì vẫn cho lưu; nếu để trống `title` thì dùng tên dự phòng `"Video YouTube"` / `"Playlist YouTube"` kèm thông báo nhẹ để người dùng đổi tên sau, tránh làm hỏng trải nghiệm trên bản free. |
| Không cần khóa API | oEmbed công khai và YouTube IFrame Player API không yêu cầu API key, không tốn quota YouTube Data API v3, không cần cấu hình thêm biến môi trường trên Render. |
| Trần tài nguyên (R9) | Tối đa **50 mục** mỗi không gian ẩn danh; thêm mục thứ 51 trả `422` ProblemDetails nói rõ giới hạn 50 mục. |
| Đổi tên và sắp xếp | `PUT /api/music/{id}` đổi `Title` (1 đến 200 ký tự, cắt khoảng trắng, cấm ký tự điều khiển). `SortOrder` gán tăng dần khi thêm (`max + 1`); `GET /api/music` sắp theo `SortOrder`, rồi `CreatedAt`, rồi `Id`. |
| Không migration | Bảng `MusicItems` đã có sẵn từ baseline migration (kèm check constraint `CK_MusicItems_OneSource`). |

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng dán link YouTube hợp lệ (`watch?v=...`, `youtu.be/...`, `shorts/...`, `music.youtube.com/watch?v=...`, `playlist?list=...`, link có tham số thừa `t=`, `si=`) **When** gọi `POST /api/music` **Then** trả `201`, lưu đúng `videoId` hoặc `playlistId`, lấy được tiêu đề và ảnh bìa, hiển thị trong thư viện và giữ nguyên sau F5.
2. **Given** người dùng dán link không phải YouTube (ví dụ `http://localhost:8080`, `http://169.254.169.254`, `https://evil.com/watch?v=dQw4w9WgXcQ`, chuỗi rác) **When** gọi `POST /api/music` **Then** bị từ chối ngay ở Domain bằng `400` ở trường `url`, server không phát sinh bất kỳ HTTP request nào ra ngoài (R10).
3. **Given** oEmbed trả `401`/`403` (chặn nhúng) hoặc `404` (bị xóa/riêng tư) **When** gọi `POST /api/music` **Then** trả `400` ProblemDetails với thông báo tiếng Việt rõ nguyên nhân, không lưu vào DB.
4. **Given** một mục đã có trong thư viện **When** đổi tên (`PUT /api/music/{id}`) **Then** trả `200` và cập nhật tiêu đề; nhập tên rỗng hoặc quá 200 ký tự trả `400`.
5. **Given** một mục trong thư viện **When** bấm Xóa và xác nhận (`DELETE /api/music/{id}`) **Then** trả `204` và mục biến mất khỏi danh sách; hủy xác nhận thì giữ nguyên.
6. **Given** không gian hiện tại đã có đủ 50 mục nhạc **When** thêm mục thứ 51 **Then** trả `422` ProblemDetails nói rõ giới hạn 50 mục (R9).
7. **Given** hai không gian ẩn danh A và B **When** B gọi `GET /api/music`, `PUT /api/music/{id của A}`, `DELETE /api/music/{id của A}` **Then** B không thấy nhạc của A và nhận `404` khi sửa/xóa mục của A (R1).

## API

Theo [paths/music.yaml](../api/paths/music.yaml) và [schemas/music.yaml](../api/schemas/music.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/music` | Danh sách thư viện nhạc (tối đa 50 mục, sắp theo `sortOrder`). |
| POST | `/api/music` | Thêm video/playlist từ link YouTube (`201`, `400`, `422`). |
| PUT | `/api/music/{id}` | Đổi tên mục (`200`, `400`, `404`). |
| DELETE | `/api/music/{id}` | Xóa mục (`204`, `404`). |

## Dữ liệu

- Bảng `MusicItems` đã có (`VideoId varchar(11)`, `PlaylistId varchar(64)`, `Title varchar(200)`, `ThumbUrl varchar(300)`, `SortOrder int`, constraint `CK_MusicItems_OneSource` đảm bảo đúng một trong `VideoId` và `PlaylistId` khác `NULL`). **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Tập trung" → phần nhạc nền.

- Đặt trong khối thư viện nhạc trên trang `/tap-trung` (tách trong module `Music` bằng ViewComponent `MusicPanel`, nhúng theo tên trong `Focus/Views/Focus/Index.cshtml` để không vi phạm `ModuleBoundaryRule`).
- Form dán link YouTube + ô tên tùy chọn + nút "Thêm"; danh sách mục có ảnh bìa (hoặc icon thay thế nếu playlist không có ảnh), tiêu đề (`textContent`), nút Đổi tên và Xóa (có hộp thoại xác nhận).
- Đủ 3 trạng thái: đang tải, trống ("Chưa có bài nhạc nào. Dán link YouTube để thêm."), lỗi.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `YouTubeLinkParser` với đầy đủ dạng link hợp lệ (chuẩn, rút gọn, shorts, music, playlist, tham số thừa) và không hợp lệ (rỗng, localhost, IP nội bộ, domain giả mạo, ID sai độ dài); bất biến `MusicItem`.
- Test use case với port giả (Application): `AddMusicItem`, `RenameMusicItem`, `DeleteMusicItem`, `ListMusicItems` với `IYouTubeMetadataClient` giả (200, 401/403, 404, timeout) và trần 50 mục.
- Integration test (PostgreSQL thật, thay `IYouTubeMetadataClient` bằng bản giả để CI không gọi Internet): CRUD `/api/music`, chạm trần 50 mục trả `422`, cô lập hai không gian ẩn danh (AC 7).
- Kiểm tay trên trình duyệt: dán link thật và link chặn nhúng, đổi tên, xóa trên `/tap-trung`; cả Sáng và Tối, không lỗi Console.

## Ngoài phạm vi

- Tìm kiếm bài hát trực tiếp trên YouTube (không dùng YouTube Data API v3 do giới hạn quota).
- Trình phát nhúng YouTube (US-33).
- Danh sách playlist gợi ý (US-34).
- Lưu trữ hay tải tệp âm thanh lên server.
