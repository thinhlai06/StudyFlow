# US-06: Sao lưu và khôi phục

| Mục | Giá trị |
|---|---|
| Module | Platform |
| Ưu tiên | Should |
| Story point | 3 |
| Sprint | Sprint 3 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #107 |
| Phụ thuộc | US-02 (đã merge); các bảng dữ liệu đã có đủ từ baseline migration |

## Bối cảnh

StudyFlow dùng không gian ẩn danh theo cookie trình duyệt. Nếu người học đổi máy, cài lại trình duyệt hoặc xóa cookie thì toàn bộ lịch, việc, thẻ và nhật ký học sẽ không còn truy cập được. Cần cơ chế xuất/nhập toàn bộ dữ liệu bằng tệp JSON trong bộ nhớ (không ghi đĩa trên Render) và nút xóa sạch dữ liệu khi cần.

## User story

Là học sinh, tôi muốn sao lưu và khôi phục toàn bộ dữ liệu bằng file JSON và xóa sạch dữ liệu của mình khi cần để không mất công khi đổi máy hoặc xóa cookie.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Tên trường phiên bản | Dùng `formatVersion` (số nguyên, hiện là `1`) theo [schemas/platform.yaml](../api/schemas/platform.yaml) thay cho `schemaVersion` ghi trong backlog nháp. Từ chối mọi `formatVersion != 1` bằng `400`. |
| Cấu trúc tệp JSON | `{ formatVersion: 1, exportedAt: "<ISO-8601 UTC>", settings: { displayName, timeZone, dailyGoalMin, streakThresholdMin }, data: { subjects, plans, taskLists, studyTasks, calendarEvents, decks, cards, reviewLogs, studyLogs, musicItems } }`. Không xuất `ownerId` trong bất kỳ bản ghi nào; khi nhập, bỏ qua mọi `ownerId` nếu người dùng tự sửa tệp. |
| Phạm vi kiến trúc (Hexagonal) | Port `IBackupStore` đặt ở `Application/Modules/Platform/`. Bản hiện thực `BackupStore` đặt ở `Infrastructure/Persistence/BackupStore.cs` (cùng vị trí với `AppDbContext` và `CrossModuleRelationships`, thuộc Thịnh) để đọc/ghi 10 bảng sở hữu và `Owners` trong một transaction mà không vi phạm `ModuleBoundaryRule` (chỉ áp cho `Modules.*`). |
| Ánh xạ lại ID khi khôi phục | Mọi `id` (UUID) trong tệp chỉ là mã tham chiếu nội bộ tệp. Khi khôi phục, server tạo `Guid.CreateVersion7()` mới cho từng bản ghi và ánh xạ lại toàn bộ khóa ngoại (`subjectId`, `planId`, `listId`, `deckId`, `cardId`, `taskId`) theo đúng thứ tự cha-con. Tham chiếu trỏ tới ID không có trong tệp bị từ chối `400` (trừ khóa ngoại nullable có giá trị `null`). |
| Thứ tự xóa và ghi trong transaction | Toàn bộ khôi phục chạy trong một transaction: xóa dữ liệu cũ của không gian hiện tại (theo thứ tự con trước: `ReviewLogs`, `Cards`, `Decks`, `StudyLogs`, `StudyTasks`, `TaskLists`, `CalendarEvents`, `Plans`, `Subjects`, `MusicItems`) → chèn dữ liệu mới theo thứ tự cha trước → cập nhật `Owners` settings. Lỗi ở bất kỳ bước nào đều rollback sạch, không làm mất dữ liệu cũ. |
| Giới hạn tài nguyên (R9) | Giới hạn dung lượng request khôi phục/xem trước tối đa **5 MB** (vượt quá trả `413` hoặc `422` ProblemDetails). Trần bản ghi khi nhập: tối đa 5.000 thẻ, 2.000 sự kiện, 1.000 việc, 50 mục nhạc (vượt trần trả `422`). Tạo tệp xuất hoàn toàn trong bộ nhớ (`MemoryStream` / `JsonSerializer`), **tuyệt đối không ghi đĩa**. |
| Chuỗi xác nhận xóa | `POST /api/data/erase` yêu cầu `confirmText` sau khi `Trim()` khớp chính xác `"XÓA TOÀN BỘ"`. Khác thì trả `400`, không xóa gì. |
| Hành vi sau khi xóa toàn bộ | Xóa toàn bộ bản ghi ở 10 bảng của không gian hiện tại và đặt lại cài đặt `Owners` về mặc định (`DisplayName = null`, `DailyGoalMin = 60`, `StreakThresholdMin = 10`, giữ `TimeZone`), giữ nguyên cookie `OwnerId` để không phát sinh dòng `Owners` rác. |
| Không migration | Dùng nguyên 11 bảng đã có. |

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng đã có môn học, lịch, Plan, việc, bộ thẻ, thẻ, lịch sử ôn, StudyLog và nhạc **When** bấm "Tải bản sao lưu" (`GET /api/backup`) **Then** trình duyệt tải về tệp `studyflow-backup-YYYYMMDD.json` (`Content-Disposition: attachment`) chứa `formatVersion: 1`, `exportedAt`, `settings` và đầy đủ 10 mảng dữ liệu của đúng chủ sở hữu, không chứa `ownerId`.
2. **Given** người dùng chọn tệp sao lưu hợp lệ **When** gọi `POST /api/backup/preview` **Then** trả `200` với `formatVersion` và `counts` (số bản ghi từng bảng), giao diện hiện bảng xem trước và hỏi xác nhận ghi đè; cơ sở dữ liệu chưa hề thay đổi.
3. **Given** đã xem trước tệp hợp lệ **When** người dùng xác nhận "Khôi phục và ghi đè" (`POST /api/backup/restore`) **Then** toàn bộ dữ liệu cũ của không gian hiện tại được thay bằng dữ liệu trong tệp, mọi ID được sinh mới, mọi liên kết môn/Plan/danh sách/bộ thẻ/thẻ giữ nguyên toàn vẹn; vào trang Hôm nay thấy đúng dữ liệu đã sao lưu.
4. **Given** tệp JSON sai cú pháp, `formatVersion` không phải `1`, thiếu trường bắt buộc, hoặc khóa ngoại nội bộ trỏ tới ID không tồn tại **When** xem trước hoặc khôi phục **Then** trả `400` ProblemDetails tiếng Việt rõ lý do; dữ liệu cũ của không gian hiện tại giữ nguyên không đổi.
5. **Given** tệp sao lưu có số thẻ > 5.000 hoặc sự kiện > 2.000 hoặc việc > 1.000 hoặc nhạc > 50 **When** xem trước hoặc khôi phục **Then** trả `422` ProblemDetails nói rõ trần vượt quá, không ghi DB.
6. **Given** hai không gian ẩn danh A và B **When** xuất sao lưu từ A rồi khôi phục vào B **Then** dữ liệu của A hoàn toàn không bị thay đổi hay trùng khóa chính với B; mọi bản ghi mới thuộc về B (R1).
7. **Given** người dùng mở vùng nguy hiểm "Xóa toàn bộ dữ liệu của tôi" **When** gõ sai chuỗi `"XÓA TOÀN BỘ"` **Then** nút xác nhận vẫn khóa hoặc API trả `400`, dữ liệu không mất.
8. **Given** người dùng gõ đúng `"XÓA TOÀN BỘ"` và xác nhận (`POST /api/data/erase`) **Then** API trả `204`, toàn bộ dữ liệu 10 bảng của không gian hiện tại bị xóa sạch, cài đặt về mặc định; dữ liệu của không gian B không hề bị ảnh hưởng.
9. **Given** không gian ẩn danh có dữ liệu **When** gọi `GET /api/backup/status` **Then** trả về số bản ghi của đúng chủ sở hữu (R1) gồm `totalRecords`, `subjects`, `events`, `tasks`, `decks`, `cards`, `studyLogs` (`401` khi chưa có cookie); trang `/cai-dat` hiển thị tổng bản ghi, mốc sao lưu gần nhất (cập nhật sau khi tải sao lưu hoặc khôi phục thành công, xóa khi xóa toàn bộ) và badge trạng thái (`Đã sao lưu gần đây` / `Nên sao lưu` / `Chưa có dữ liệu`); trang `/` chỉ hiện banner nhắc sao lưu nhẹ khi `totalRecords >= 15` và chưa sao lưu hoặc đã quá 7 ngày (và chưa bấm `"Nhắc lại sau 7 ngày"`), tải sao lưu ngay trên banner ẩn banner tức thì không tải lại trang.

## API

Theo [paths/platform.yaml](../api/paths/platform.yaml) và [schemas/platform.yaml](../api/schemas/platform.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/backup` | Tải tệp JSON sao lưu (`200`, `Content-Disposition: attachment`). |
| GET | `/api/backup/status` | Đếm nhanh tổng số bản ghi của không gian hiện tại (`200`, `401`). |
| POST | `/api/backup/preview` | Kiểm tra tệp và trả số bản ghi từng bảng (`200`, `400`, `422`). |
| POST | `/api/backup/restore` | Khôi phục ghi đè trong transaction (`200`, `400`, `422`). |
| POST | `/api/data/erase` | Xóa toàn bộ dữ liệu khi `confirmText == "XÓA TOÀN BỘ"` (`204`, `400`). |

## Dữ liệu

- 11 bảng đã có trong baseline migration. **Không có migration.**
- Lưu ý `AppDbContext` tự gắn `OwnerId` hiện tại khi chèn mới và lọc theo `OwnerId` khi đọc/xóa (R1).

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Cài đặt" → "Dữ liệu của tôi".

- Đặt trong thẻ "Sao lưu & Khôi phục" trên `/cai-dat` (và một thẻ vùng nguy hiểm tách riêng ở cuối cho "Xóa toàn bộ dữ liệu của tôi").
- Nút "Tải bản sao lưu", ô chọn tệp `.json` cho "Khôi phục" (tự gọi preview, hiện modal bảng số lượng bản ghi + cảnh báo ghi đè trước khi bấm xác nhận).
- Vùng nguy hiểm yêu cầu gõ chính xác `"XÓA TOÀN BỘ"` mới mở nút xóa màu đỏ.
- File JS riêng: `wwwroot/platform/backup.js` (trên `/cai-dat`) và `wwwroot/platform/backup-nudge.js` (banner nhắc trên `/`); toàn bộ văn bản hiển thị dùng `textContent`.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit/Application test:
  - Validate `formatVersion`, cấu trúc JSON, khóa ngoại hỏng, trần R9.
  - Hàm ánh xạ lại toàn bộ ID giữ đúng toàn vẹn quan hệ cha-con và bỏ qua `ownerId` cũ.
  - Kiểm tra chuỗi xác nhận xóa (sai, rỗng, đúng có khoảng trắng đầu cuối).
- Integration test (PostgreSQL thật):
  - Xuất sao lưu từ không gian A có đủ các bảng → khôi phục sang không gian B → kiểm tra dữ liệu B khớp hoàn toàn, ID khác A, dữ liệu A không đổi (R1).
  - Khôi phục tệp lỗi giữa chừng → transaction rollback, dữ liệu cũ của B còn nguyên.
  - `POST /api/data/erase` xóa sạch dữ liệu của A nhưng không đụng dữ liệu của B.
  - `GET /api/backup/status` trả `401` khi chưa có cookie và trả đúng tổng bản ghi từng không gian (R1) (AC 9).
  - Kiểm tra markup và JS an toàn DOM của `#sf-backup-health` trên `/cai-dat` và `#sf-backup-nudge` trên `/` (AC 9).
- Kiểm tay trên trình duyệt: tải tệp, xem trước, khôi phục trên cửa sổ ẩn danh khác, xóa toàn bộ dữ liệu; cả Sáng và Tối, không lỗi Console.

## Ngoài phạm vi

- Mã chuyển máy 1 lần (US-10).
- Khôi phục gộp (merge) dữ liệu với dữ liệu hiện có.
- Sao lưu tự động theo lịch hoặc đồng bộ lên cloud.
- Mã hóa tệp sao lưu bằng mật khẩu.
