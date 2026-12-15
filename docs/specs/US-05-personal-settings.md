# US-05: Cài đặt cá nhân

| Mục | Giá trị |
|---|---|
| Module | Platform |
| Ưu tiên | Should |
| Story point | 2 |
| Sprint | Sprint 3 |
| Người phụ trách | dangquanganh-0909 (Quang Anh) |
| Issue | #105 |
| Phụ thuộc | US-02 (`GET`/`PATCH /api/settings`, `IOwnerSettings`, `OwnerSettingsRules` đã có trên `main`) |

## Bối cảnh

API đọc và cập nhật cài đặt cá nhân (`GET`/`PATCH /api/settings`) cùng bộ kiểm tra `OwnerSettingsRules` đã được xây sẵn ở US-02, nhưng trang `/cai-dat` hiện chỉ là thẻ chờ. Người học cần một biểu mẫu hoàn chỉnh để chỉnh tên hiển thị, mục tiêu phút học mỗi ngày, ngưỡng giữ chuỗi streak và múi giờ mà không cần đăng nhập.

## User story

Là học sinh, tôi muốn chỉnh vài thiết lập cá nhân (tên hiển thị, mục tiêu phút học mỗi ngày, ngưỡng tính streak, múi giờ) để ứng dụng khớp thói quen của tôi.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Phạm vi sở hữu | `Modules/Platform` thuộc Thịnh; Quang Anh chỉ sửa phần thẻ "Hồ sơ & Mục tiêu" trong `Modules/Platform/Views/Settings/Index.cshtml`, thêm `wwwroot/platform/settings.js` (và `settings.css` nếu cần) cùng test tích hợp. Không đổi hợp đồng `SettingsApiController` hay `OwnerSettingsRules`; Thịnh review PR. |
| Ràng buộc giá trị | Giữ đúng hằng số đã có trong `OwnerSettingsRules` và `docs/api/schemas/platform.yaml`: `displayName` tối đa 50 ký tự (chuỗi rỗng thành `null`, cấm ký tự điều khiển); `dailyGoalMin` từ 10 đến 720 (mặc định 60); `streakThresholdMin` từ 1 đến 120 (mặc định 10); `timeZone` là tên IANA hợp lệ tối đa 64 ký tự. |
| Chọn múi giờ | Danh sách `<select>` gồm các múi giờ IANA phổ biến (đứng đầu là `Asia/Ho_Chi_Minh`, `Asia/Bangkok`, `Asia/Singapore`, `Asia/Tokyo`, `Asia/Seoul`, `UTC`, `Europe/London`, `America/New_York`, `America/Los_Angeles`, `Australia/Sydney`); nếu múi giờ đã lưu hoặc múi giờ trình duyệt không nằm trong danh sách thì tự thêm một `<option>` tương ứng để không bao giờ mất giá trị. Có nút "Tự nhận theo trình duyệt" dùng `Intl.DateTimeFormat().resolvedOptions().timeZone`. |
| Hiệu lực ngay | Không lưu cache phía client; sau khi `PATCH /api/settings` trả `200`, trang Hôm nay (`GoalRing`, `StreakBadge`, lời chào), `/api/streak`, và Pomodoro đọc trực tiếp từ `IOwnerSettings` ở lần tải/gọi kế tiếp. |
| Gửi dữ liệu | Form gửi `PATCH /api/settings` với `Content-Type: application/json` (khớp lớp chống CSRF của US-02). |
| Không migration | Bảng `Owners` đã có đủ 4 cột. |

## Tiêu chí chấp nhận (AC)

1. **Given** người dùng mở `/cai-dat` **When** trang tải xong **Then** thẻ "Hồ sơ & Mục tiêu" hiển thị đúng giá trị hiện tại từ `GET /api/settings`: tên hiển thị, mục tiêu phút/ngày, ngưỡng streak, múi giờ IANA.
2. **Given** người dùng sửa tên thành "Minh", mục tiêu 90 phút, ngưỡng streak 15 phút, múi giờ `Asia/Tokyo` **When** bấm "Lưu cài đặt" **Then** `PATCH /api/settings` trả `200`, hiện thông báo lưu thành công và giữ đúng giá trị sau khi tải lại trang (F5).
3. **Given** đã lưu tên "Minh", mục tiêu 90 phút và ngưỡng streak 15 phút **When** mở trang Hôm nay (`/`) hoặc gọi `GET /api/streak` **Then** lời chào có tên "Minh", `GoalRing` tính theo mục tiêu 90 phút, `StreakBadge` và `/api/streak` tính theo ngưỡng 15 phút và múi giờ mới.
4. **Given** người dùng xóa trống ô tên hiển thị **When** bấm "Lưu cài đặt" **Then** gửi `displayName: null`, lưu thành công và trang Hôm nay quay về lời chào không tên.
5. **Given** người dùng bấm nút "Tự nhận theo trình duyệt" **When** trình duyệt cung cấp múi giờ IANA **Then** ô múi giờ chuyển sang đúng múi giờ của trình duyệt (người dùng vẫn phải bấm "Lưu cài đặt" để ghi).
6. **Given** nhập mục tiêu 9 hoặc 721, ngưỡng streak 0 hoặc 121, tên quá 50 ký tự hoặc múi giờ không hợp lệ **When** gửi biểu mẫu **Then** `PATCH /api/settings` trả `400` ProblemDetails theo từng trường và giao diện hiện lỗi rõ dưới đúng ô, không ghi đè dữ liệu cũ.
7. **Given** lưu thất bại do mất mạng hoặc lỗi máy chủ **Then** giữ nguyên giá trị đang nhập, mở khóa nút Lưu và hiện thông báo lỗi kèm hướng dẫn thử lại.
8. **Given** hai không gian ẩn danh A và B **When** A đổi cài đặt trên `/cai-dat` **Then** cài đặt của B không thay đổi (R1).

## API

Dùng nguyên API đã có ở [paths/platform.yaml](../api/paths/platform.yaml) và [schemas/platform.yaml](../api/schemas/platform.yaml):

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/settings` | Đọc cài đặt hiện tại (`200`). |
| PATCH | `/api/settings` | Cập nhật một phần hoặc toàn bộ (`200`, `400` lỗi theo trường). |

## Dữ liệu

- Bảng `Owners` đã có (`DisplayName`, `DailyGoalMin`, `StreakThresholdMin`, `TimeZone`). **Không có migration.**

## Giao diện

[ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Cài đặt".

- Giữ bố cục thẻ `.sf-card` tối đa `780px` trong `Modules/Platform/Views/Settings/Index.cshtml`; giữ nguyên phần thẻ "Sao lưu & Khôi phục" cho US-06.
- Bốn trường rõ nhãn, chữ gợi ý đơn vị ("10 đến 720 phút", "1 đến 120 phút"), vùng bấm nút tối thiểu 44px, dùng Bootstrap Icons qua `<icon>`, không emoji.
- Đủ 3 trạng thái: đang tải (disable form khi tải ban đầu), lỗi tải (có nút "Thử lại"), đang lưu (khóa nút Lưu để tránh bấm đúp).
- Chữ người dùng nhập gán qua `value` / `textContent`, không dùng `innerHTML`.
- Hoạt động đọc tốt ở cả giao diện Sáng và Tối, từ 1024px trở lên.

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `OwnerSettingsRules` đã có từ US-02; bổ sung nếu còn thiếu biên 1/120 hoặc 10/720.
- Integration test:
  - `GET /cai-dat` chứa đầy đủ form và trường nhập hợp lệ.
  - Luồng end-to-end: `PATCH /api/settings` đổi mục tiêu và ngưỡng streak → kiểm tra `GET /` (lời chào, `GoalRing`) và `GET /api/streak` phản ánh ngay.
  - Validate biên (9, 721, 0, 121, tên 51 ký tự, múi giờ sai) trả `400` với `errors` đúng tên trường.
  - Cô lập hai không gian ẩn danh (AC 8).
- Kiểm tay trên trình duyệt: AC 1 đến 7 ở độ rộng 1024px+, cả Sáng và Tối, chỉ dùng bàn phím, không lỗi Console.

## Ngoài phạm vi

- Sao lưu, khôi phục và xóa toàn bộ dữ liệu (US-06).
- Chuyển giao diện Sáng/Tối (đã xong ở US-09).
- Dữ liệu mẫu và hướng dẫn nhanh (US-08), mã chuyển máy (US-10).
