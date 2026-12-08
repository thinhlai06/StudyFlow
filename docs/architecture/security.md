# Bảo mật

StudyFlow không có tài khoản: quyền truy cập dữ liệu chỉ dựa vào một mã ngẫu nhiên trong cookie. Vì vậy phần quan trọng nhất là **cô lập giữa các không gian** (R1) và **không tin dữ liệu từ client**. Quyết định gốc: [ADR-0004](../adr/0004-anonymous-owner-space.md). Yêu cầu phi chức năng: [07-nfr.md](../ba/07-nfr.md).

## Mô hình mối đe dọa (rút gọn)

| Mối đe dọa | Hậu quả | Biện pháp |
|---|---|---|
| Đoán hoặc liệt kê mã không gian | Đọc dữ liệu người khác | Mã 128-bit ngẫu nhiên an toàn mật mã, do server sinh |
| Client gửi `OwnerId` giả trong query, body, header | Ghi hoặc đọc dữ liệu người khác | `OwnerId` chỉ lấy từ `ICurrentOwner`; không có tham số `ownerId` ở API |
| Quên điều kiện `OwnerId` ở một truy vấn | Rò dữ liệu chéo | Global Query Filter trên mọi entity; cấm `IgnoreQueryFilters` và SQL thô nếu chưa có review |
| Lộ cookie (XSS, mạng) | Chiếm không gian | `HttpOnly`, `Secure`, `SameSite=Lax`; CSP; HTTPS |
| Người dùng gửi URL để server tải (SSRF) | Truy cập mạng nội bộ | Chỉ tách ID YouTube bằng regex, tự dựng URL; không tải URL của người dùng (R10) |
| Spam tạo dữ liệu, nhập hàng loạt | Cạn 1 GB của Neon, treo 512 MB RAM | Trần tài nguyên theo không gian (R9), rate limit |
| Lộ bí mật trong repo công khai | Mất database | gitleaks trong CI, `.gitignore` chặn `.env*`, chuỗi kết nối chỉ ở biến môi trường |
| Mất cookie | Mất dữ liệu | Sao lưu và khôi phục JSON (US-06), mã chuyển máy (US-10, Could) |

## Cookie ẩn danh (US-02)

| Thuộc tính | Giá trị | Lý do |
|---|---|---|
| Nội dung | Mã 128-bit ngẫu nhiên do server sinh (`RandomNumberGenerator`), cũng là `Owners.Id` | Không đoán được |
| `HttpOnly` | bật | JS không đọc được |
| `Secure` | bật (trừ môi trường phát triển chạy HTTP) | Chỉ gửi qua HTTPS |
| `SameSite` | `Lax` | Chống gửi chéo site cho request thay đổi dữ liệu |
| Hạn | 1 năm, gia hạn khi truy cập | Giữ không gian lâu |

Luồng: nếu request không có cookie hợp lệ, server tạo `Owner` mới và đặt cookie. Nếu cookie có nhưng không khớp `Owners.Id` nào, coi như chưa có và tạo mới (không tạo theo giá trị client gửi).

Cookie là thông tin định danh, **không phải bí mật chia sẻ**: ai có cookie thì có toàn quyền không gian đó. Mã chuyển máy (US-10) vì vậy phải ngắn hạn, dùng một lần, lưu dạng băm.

## Cô lập dữ liệu (R1)

1. Mọi entity (trừ `Owners`) kế thừa `BaseEntity` có `OwnerId`.
2. `AppDbContext` áp Global Query Filter `e.OwnerId == currentOwner.OwnerId` cho mọi entity đó.
3. Khi lưu, `OwnerId` được gán từ `ICurrentOwner`, bỏ qua giá trị bất kỳ trong entity do code khác đặt.
4. **Cấm** `IgnoreQueryFilters()` và SQL thô (`FromSqlRaw`, `ExecuteSqlRaw`) nếu chưa có Thịnh duyệt. Ngoại lệ dự kiến: tra cứu `TransferCodes` ở US-10 (người dùng ở máy mới chưa có cookie).
5. **Mỗi US có dữ liệu mới phải có 1 integration test**: tạo dữ liệu ở không gian A, đọc ở không gian B, kết quả phải rỗng (và sửa/xóa theo `Id` của A từ B phải trả 404).
6. Kiểm tay: mở cửa sổ thường và cửa sổ ẩn danh, tạo dữ liệu một bên, bên kia không thấy.

Test mở một đường truy cập thứ hai (ví dụ SQL thô) chỉ chạy được khi chứng minh vẫn lọc theo `OwnerId`.

## Chống SSRF và nhạc YouTube (R10)

- Chỉ nhận link video hoặc playlist YouTube. Tách ID bằng regex trong Domain (thuần, có test link rút gọn, link có tham số, link sai).
- Từ ID, server tự dựng URL (oEmbed, thumbnail) từ **tên miền cố định**; không bao giờ truyền URL do người dùng cung cấp vào `HttpClient`.
- Không lưu URL do người dùng nhập, chỉ lưu `VideoId` hoặc `PlaylistId` đã kiểm tra định dạng.
- Client oEmbed có timeout ngắn, không theo chuyển hướng ra tên miền khác.

## Tài nguyên và lạm dụng (R9)

- Trần mỗi không gian: 5.000 thẻ, 2.000 sự kiện, 1.000 việc, 50 mục nhạc. Vượt trần: lỗi `ProblemDetails` thân thiện.
- Rate limit cho endpoint ghi và nhập hàng loạt theo IP và theo `OwnerId` (US-07, đang ở Backlog; nếu chưa làm thì trần R9 là lớp chặn duy nhất, cần ghi rõ ở PR).
- Dọn không gian không hoạt động quá 180 ngày (US-07).
- Giới hạn kích thước request và độ dài chuỗi ở DTO (khớp độ dài cột trong [data-dictionary.md](../data/data-dictionary.md)).

## Header và nội dung

- HTTPS do Render cung cấp; app đặt HSTS ở môi trường production.
- Header đề xuất: `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin` (YouTube yêu cầu Referer cho trình phát nhúng), `Content-Security-Policy` cho phép `youtube.com` ở `frame-src` và `script-src` cần thiết cho IFrame API.
- Razor tự mã hóa HTML; không dùng `Html.Raw` với dữ liệu người dùng. JS dùng `textContent` thay vì `innerHTML` cho nội dung người dùng.
- Mọi endpoint thay đổi dữ liệu dùng `POST`, `PUT`, `PATCH`, `DELETE`; kết hợp `SameSite=Lax` để giảm CSRF. Đã chốt ở US-02: **không dùng anti-forgery token**, vì cookie `SameSite=Lax` chặn gửi chéo site và mọi thao tác ghi dùng JSON (`Content-Type: application/json`). Xem lại nếu có form Razor thay đổi dữ liệu.

## Bí mật và cấu hình

- Chuỗi kết nối và khóa chỉ nằm trong biến môi trường (Render, GitHub Actions secrets). Không commit, không in ra log, không dán vào issue hay PR (repo công khai).
- `appsettings.*.local.json` và `.env*` bị `.gitignore` chặn. CI chạy gitleaks trên các commit của PR.
- Dev local chỉ dùng PostgreSQL local trong Docker, không cần khóa đám mây.

## Quyền riêng tư

- Không thu thập danh tính. `DisplayName` là tùy chọn, do người dùng tự nhập.
- Không dùng cookie bên thứ ba của chính ứng dụng. Trình phát YouTube nhúng có thể đặt cookie của YouTube; ghi chú này cần nằm ở trang Cài đặt hoặc chân trang khi làm US-32.
- Xóa dữ liệu: người dùng có thể xóa toàn bộ không gian (xóa `Owners` kéo theo `CASCADE`), nếu US liên quan được làm.
