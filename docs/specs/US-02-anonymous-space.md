# US-02: Không gian ẩn danh

| Mục | Giá trị |
|---|---|
| Module | Platform |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #35 |
| Phụ thuộc | US-01 (đã xong: `AppDbContext`, `Owner`, `ICurrentOwner` mặc định `NoCurrentOwner`) |

## Bối cảnh

StudyFlow không có đăng nhập. Mỗi trình duyệt cần một không gian riêng, tách hẳn với người khác ([ADR-0004](../adr/0004-anonymous-owner-space.md), R1). Khung hiện tại đã có bộ lọc `OwnerId` nhưng `ICurrentOwner` luôn trả `Guid.Empty`, nên chưa lưu được gì. US này nối cookie ẩn danh vào `ICurrentOwner`, lưu múi giờ của trình duyệt (R2), chào người mới, và cho cơ sở dữ liệu tự migrate để bản chạy thật không cần bước tay. Mọi US có dữ liệu (US-04 trở đi) phụ thuộc vào đây.

## User story

Là học sinh, tôi muốn mở link là dùng được ngay, không cần đăng ký hay đăng nhập, nhưng dữ liệu của tôi vẫn riêng tư với người khác.

## Quyết định đã chốt trong spec

| Điểm | Quyết định | Lý do |
|---|---|---|
| Tên cookie | `studyflow_owner` | Khớp OpenAPI (`securitySchemes.anonymousSpace`). |
| Giá trị cookie | `Owners.Id` ở dạng 32 ký tự hex (`Guid.ToString("N")`), sinh bằng `RandomNumberGenerator` (16 byte). Giá trị cookie chưa đúng định dạng hoặc bằng `Guid.Empty` thì coi như không có. | 128-bit, không đoán được (SEC-3). |
| Ai được tạo không gian | Chỉ **yêu cầu `GET` tới trang MVC** (không thuộc `/api`). Yêu cầu `/api/*` hoặc phương thức khác mà thiếu cookie hợp lệ trả `401` ProblemDetails, **không** tạo không gian. `/health`, file tĩnh và trang lỗi `/loi/*` không bao giờ tạo. | Tránh bot hoặc request lạ làm đầy DB 1 GB của Neon (rate limit và dọn dẹp để US-07). |
| Cách gắn vào pipeline | `IAsyncResourceFilter` đăng ký qua `MvcOptions.Filters` trong `AddPlatformModule()` (Web). **Không sửa `Program.cs`.** `ErrorController` gắn thuộc tính bỏ qua bộ lọc. | Filter chỉ chạy cho action MVC nên file tĩnh và `/health` không bị đụng; chạy trước model binding. |
| `ICurrentOwner` thật | `CookieCurrentOwner` (scoped, Web) đọc từ `OwnerAccessor` mà filter đã điền; đăng ký **thay thế** `NoCurrentOwner`. | Nguồn duy nhất của `OwnerId` (R1). |
| Gia hạn cookie và `LastSeenAt` | Khi `LastSeenAt` cũ hơn 1 giờ: cập nhật `LastSeenAt` và đặt lại cookie (hạn trượt 1 năm). | Tránh ghi DB mỗi request. |
| Cờ `Secure` | Bật khi môi trường không phải `Development`. Docker local (`Production`, HTTP trên `localhost`) vẫn chạy với Chrome, Edge, Firefox; Safari từ chối cookie `Secure` trên HTTP thì dùng `dotnet run`. | SEC-3, SEC-4. |
| Chống CSRF | **Không dùng anti-forgery token.** Cookie `SameSite=Lax` chặn gửi chéo site cho `POST`, `PATCH`, `PUT`, `DELETE`; mọi thao tác ghi dùng JSON (`Content-Type: application/json`) nên form chéo site không gửi được. | Chốt điểm "cân nhắc anti-forgery" ở [security.md](../architecture/security.md). Xem lại nếu có form Razor thay đổi dữ liệu. |
| Nhận biết "cookie bị xóa" | Server chỉ biết "chưa có cookie" (giống lần đầu). Dùng cờ `localStorage` `studyflow.welcomed` làm gợi ý phía client: có cờ mà server vừa tạo không gian mới thì hiện gợi ý sao lưu. Xóa cả cookie và `localStorage` thì không phân biệt được với người mới, và chấp nhận điều đó. | Thêm một cookie đánh dấu cũng bị xóa cùng lúc nên không giúp gì thêm. |
| Migrate khi khởi động | Chạy `Database.Migrate()` lúc khởi động, bật bằng cấu hình `Database:MigrateOnStartup` (mặc định `true`). Hai bản chạy cùng lúc: dựa vào khóa migration có sẵn của EF Core 9 trở lên, **kiểm chứng bằng test**, không tự viết SQL khóa. Migrate lỗi, kể cả thiếu `ConnectionStrings:Default`, thì ứng dụng dừng, không chạy với schema sai. Job `docker-build` trong CI (không có DB) đặt `Database__MigrateOnStartup=false`. | Chốt điểm "chưa quyết" ở [local-dev.md](../runbooks/local-dev.md). |

## Tiêu chí chấp nhận (AC)

1. **Given** trình duyệt chưa có cookie `studyflow_owner` **When** mở `/` **Then** server tạo `Owners` mới (Id 128-bit ngẫu nhiên), trả `Set-Cookie: studyflow_owner=<32 hex>; Path=/; Max-Age=31536000; HttpOnly; SameSite=Lax` (kèm `Secure` ngoài `Development`) và trang Hôm nay mở bình thường.
2. **Given** cookie hợp lệ của một `Owners` có sẵn **When** mở trang bất kỳ **Then** dùng đúng không gian đó, không tạo thêm `Owners`; `LastSeenAt` và cookie chỉ được làm mới khi `LastSeenAt` cũ hơn 1 giờ.
3. **Given** cookie có định dạng hợp lệ nhưng không khớp `Owners` nào (ví dụ DB đã reset), hoặc có giá trị rác **When** mở trang **Then** server tạo `Owners` mới với Id **do server sinh** (không dùng giá trị client gửi), đặt cookie mới, và trang hiện gợi ý ở AC 8.
4. **Given** hai trình duyệt khác nhau (hai cookie) **When** A lưu dữ liệu (ví dụ đổi tên hiển thị) **Then** B không thấy, và `GET` bằng cookie của B không bao giờ trả dữ liệu của A (integration test hai không gian, R1).
5. **Given** request có `ownerId` trong query, body hoặc header **When** server xử lý **Then** giá trị đó bị bỏ qua hoàn toàn; chỉ `ICurrentOwner` quyết định chủ sở hữu.
6. **Given** không gian vừa được tạo **When** trang tải xong **Then** JavaScript gửi `PATCH /api/settings` với múi giờ IANA của trình duyệt (`Intl.DateTimeFormat().resolvedOptions().timeZone`) đúng một lần; server lưu vào `Owners.TimeZone`. Tên múi giờ sai bị từ chối `400`, giữ mặc định `Asia/Ho_Chi_Minh`. Về sau chỉ người dùng đổi được múi giờ (US-05), trình duyệt không ghi đè.
7. **Given** không gian vừa được tạo, trình duyệt chưa có `studyflow.welcomed` **When** vào Hôm nay **Then** hiện modal chào: ô "Tên hiển thị" (tùy chọn, tối đa 50 ký tự), nút "Bắt đầu" (lưu tên nếu có) và "Bỏ qua". Đóng bằng cách nào cũng đặt `studyflow.welcomed`; lần sau vào thẳng Hôm nay, không hiện lại.
8. **Given** trình duyệt có `studyflow.welcomed` nhưng server vừa tạo không gian mới (cookie mất, hết hạn hoặc DB reset) **When** vào bất kỳ trang nào **Then** hiện banner đóng được: "Không tìm thấy dữ liệu cũ của trình duyệt này, nên đã tạo không gian mới. Hãy sao lưu thường xuyên trong Cài đặt." Liên kết tới Cài đặt chỉ cần trỏ `/cai-dat`; chức năng sao lưu do US-06.
9. **Given** cơ sở dữ liệu trống **When** ứng dụng khởi động với `Database:MigrateOnStartup=true` **Then** đủ bảng được tạo rồi ứng dụng mới nhận request; **Given** hai bản ứng dụng khởi động cùng lúc trên cùng DB **Then** cả hai chạy bình thường, bảng không bị tạo trùng; **Given** migrate lỗi **Then** tiến trình dừng và log nêu rõ lý do, không in chuỗi kết nối.
10. **Given** request `GET /health`, file tĩnh, `/loi/404`, hoặc `/api/*` không cookie **When** server xử lý **Then** không có dòng `Owners` nào được tạo; riêng `/api/*` trả `401` ProblemDetails (tiếng Việt, ví dụ "Chưa có không gian. Hãy mở trang chủ trước.").
11. **Given** không gian có sẵn **When** `GET /api/settings` **Then** trả đủ `displayName`, `timeZone`, `dailyGoalMin` (mặc định 60), `streakThresholdMin` (mặc định 10); **When** `PATCH /api/settings` **Then** chỉ các trường có trong body được đổi, kiểm tra khoảng giá trị đúng OpenAPI, `displayName: null` hoặc chuỗi rỗng sau khi cắt khoảng trắng thì xóa tên.

## API

Khớp [paths/platform.yaml](../api/paths/platform.yaml). Làm ở US này: `GET` và `PATCH /api/settings`. Backup và erase thuộc US-06.

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/settings` | Cài đặt hiện tại của không gian. |
| PATCH | `/api/settings` | Cập nhật một phần: `displayName`, `timeZone`, `dailyGoalMin`, `streakThresholdMin`. |

- Lỗi `400` dạng `ValidationProblemDetails`, khóa lỗi là tên trường camelCase. Body rỗng `{}` là `400`. Trường lạ bị bỏ qua.
- `timeZone` hợp lệ khi `TimeZoneInfo.FindSystemTimeZoneById` chấp nhận (tên IANA). Image Docker phải có dữ liệu múi giờ; **có test chạy trong container** (xem Kiểm thử).
- `displayName`: cắt khoảng trắng hai đầu, tối đa 50 ký tự, không chứa ký tự điều khiển hay NUL.
- Mọi endpoint `/api/*` thiếu không gian hợp lệ trả `401` ProblemDetails. **Cần làm cùng PR:** thêm dòng `401` vào mục "Quy ước" của [openapi.yaml](../api/openapi.yaml) và đổi mô tả cookie từ "tên tạm thời" thành tên chốt `studyflow_owner`.

## Dữ liệu

- Dùng bảng `Owners` đã có (S0-11). **Không có migration mới**, không đổi cột.
- Cookie lưu `Owners.Id`; không lưu gì khác trong cookie.
- `Owners.TimeZone` mặc định `Asia/Ho_Chi_Minh`, cập nhật một lần ở AC 6.
- Dọn không gian bỏ hoang dựa vào `LastSeenAt` thuộc US-07 (Backlog), chưa cần chỉ mục.

Phần mềm cần thêm (gợi ý đặt tên, người làm có thể điều chỉnh miễn đúng tầng):

| Tầng | Thành phần |
|---|---|
| Domain | `Owner` có sẵn; thêm phương thức đổi `DisplayName`, `TimeZone`, `DailyGoalMin`, `StreakThresholdMin` (kèm kiểm tra khoảng giá trị). |
| Application (`Modules/Platform/Ports`) | `IOwnerResolver` (tìm hoặc tạo không gian theo giá trị cookie, trả `OwnerResolution`), `IOwnerSettings` (`GetAsync`, `UpdateAsync`), `OwnerSettingsDto`, bốn ngoại lệ dùng chung `NotFoundException` (404), `ConflictException` (409), `LimitExceededException` (422), `ValidationFailedException` (400, mang lỗi theo từng trường). US-02 là US đầu tiên cần lỗi nên thêm cả bốn cùng bộ chuyển ngoại lệ thành ProblemDetails (Web, `IAsyncExceptionFilter` đăng ký qua `MvcOptions.Filters` và chỉ áp cho `/api`, tiêu đề tiếng Việt, kèm `traceId`; không dùng `IExceptionHandler` vì `Program.cs` chỉ bật `UseExceptionHandler` ngoài Development và không được sửa); các US sau chỉ ném ngoại lệ. |
| Infrastructure | `OwnerRepository` (đọc, ghi `Owners`, không qua Global Query Filter vì `Owners` không có `OwnerId`), bộ chạy migration khi khởi động. |
| Web | `OwnerResourceFilter`, `OwnerAccessor`, `CookieCurrentOwner`, `SettingsApiController`, partial modal chào và banner trong `_Layout`, `wwwroot/platform/space.js`. |

`IOwnerSettings` là port công khai: module khác (Focus, Cards, Today) đọc múi giờ và ngưỡng qua đây, không đọc bảng `Owners`. Thêm vào [module-map.md](../architecture/module-map.md) trong cùng PR.

## Giao diện

Màn hình: modal chào lần đầu và banner khi mất không gian; mô tả ở [ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Modal chào lần đầu". Trang Cài đặt (form) thuộc US-05.

- Modal Bootstrap, `modal-dialog-centered`, tiêu đề "Chào mừng đến StudyFlow", một dòng: "Không cần đăng ký. Dữ liệu lưu theo trình duyệt này; hãy sao lưu trong Cài đặt." Nhãn "Tên hiển thị (tùy chọn)", nút chính "Bắt đầu", nút phụ "Bỏ qua". Focus vào ô tên khi mở; Esc là "Bỏ qua".
- Banner dùng `alert alert-warning alert-dismissible` ở đầu vùng nội dung, có icon `exclamation-triangle` qua IconTagHelper.
- Trạng thái lỗi: lưu tên thất bại thì hiện lỗi trong modal (`invalid-feedback`), không đóng modal. Đang lưu: nút "Bắt đầu" có spinner.
- Chữ tiếng Việt, không emoji.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `Owner` đổi cài đặt đúng khoảng (`dailyGoalMin` 10 đến 720, `streakThresholdMin` 1 đến 120, tên tối đa 50); `OwnerCookie.TryParse` từ chối `null`, rỗng, không phải hex 32 ký tự, `Guid.Empty`.
- Test use case với port giả (Application): tìm hoặc tạo (không cookie, cookie biết, cookie không biết thì Id mới khác Id client gửi); `LastSeenAt` chỉ cập nhật khi cũ hơn 1 giờ (dùng `IClock` giả); `UpdateSettings` một phần, `displayName` rỗng thành `null`, múi giờ sai.
- Integration test (WebApplicationFactory + Postgres thật):
  - **AC 4, 5:** hai không gian: A đổi tên, B đọc `GET /api/settings` không thấy; thêm `?ownerId=<của A>` vào request của B vẫn không đọc được A.
  - AC 1, 2, 3, 10: kiểm thuộc tính cookie, số dòng `Owners` trước và sau.
  - AC 9: DB trống rồi khởi động; hai host cùng lúc trên một DB mới đều lên được.
  - AC 11: ranh giới từng trường.
  - Bộ chuyển ngoại lệ: mỗi trong bốn ngoại lệ dùng chung cho đúng mã (400, 404, 409, 422) với `Content-Type: application/problem+json`, có `traceId`, không lộ stack trace.
  - Test trong container: `docker compose` chạy `PATCH /api/settings {"timeZone":"Asia/Ho_Chi_Minh"}` trả `200` (chứng minh image có tzdata).
- Kiểm tay trên trình duyệt: cửa sổ thường và cửa sổ ẩn danh thấy hai không gian khác nhau; DevTools Application thấy cờ cookie; xóa cookie thì ra không gian mới kèm banner; modal chỉ hiện một lần.

## Ngoài phạm vi

- Trang Cài đặt và form hồ sơ (US-05); sao lưu, khôi phục, xóa dữ liệu (US-06); mã chuyển máy (US-10).
- Rate limit, trần số không gian và dọn không gian bỏ hoang (US-07).
- Dữ liệu mẫu và tour hướng dẫn (US-08), đổi giao diện Sáng/Tối (US-09).
- Anti-forgery token, đăng nhập, bất kỳ dạng tài khoản nào.
