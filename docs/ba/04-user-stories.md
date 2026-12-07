# 04. User stories

Danh sách đầy đủ **42 dòng backlog** (40 user story, trong đó US-12 chẻ thành US-12a/12b và US-24 chẻ thành US-24a/24b). Nguồn: kế hoạch StudyFlow v5.1 (sheet 5), do Hiếu (PO) rà và sở hữu.

Spec chi tiết của từng US (Given/When/Then, API, dữ liệu, giao diện, test) nằm ở `docs/specs/US-xx-*.md` và được soạn trước khi US được làm, xem [docs/README.md](../README.md).

## Tổng hợp

| Chỉ số | Giá trị |
|---|---|
| Số dòng backlog | 42 |
| Tổng story point | 98 SP |
| Must | 17 US (19 dòng), 49 SP |
| Should | 17 dòng, 38 SP (trong đó đã xếp Sprint: 16 SP) |
| Could | 6 dòng, 11 SP |

| Sprint | Số dòng | Story point |
|---|---|---|
| Sprint 0 | 1 | 3 |
| Sprint 1 | 9 | 23 |
| Sprint 2 | 8 | 20 |
| Sprint 3 | 8 | 19 |
| Backlog | 16 | 33 |

Ghi chú: Sprint 0 chỉ chứa US-01 (3 SP, thực hiện qua các task S0-04, S0-05, S0-11, S0-12, S0-13) và không tính vào năng lực 21 ngày của Sprint 1 đến 3. Cột Sprint ghi "Backlog" nghĩa là chưa xếp vào Sprint nào.

## Bảng tra nhanh

| ID | Tên | Epic | Module | Ưu tiên | SP | Sprint | Phụ trách |
|---|---|---|---|---|---|---|---|
| US-01 | Nền tảng dự án | E1 | Platform | Must | 3 | Sprint 0 | Thịnh (SM) |
| US-02 | Không gian ẩn danh | E1 | Platform | Must | 3 | Sprint 1 | Thịnh (SM) |
| US-03 | Deploy Docker (Render + Neon) | E1 | Platform | Must | 3 | Sprint 1 | Thịnh (SM) |
| US-04 | Môn học | E1 | Subjects | Must | 2 | Sprint 1 | Thịnh (SM) |
| US-05 | Cài đặt cá nhân | E1 | Platform | Should | 2 | Sprint 3 | Quang Anh (Dev) |
| US-06 | Sao lưu và khôi phục | E1 | Platform | Should | 3 | Sprint 3 | Thịnh (SM) |
| US-07 | Giới hạn tài nguyên và chống lạm dụng | E1 | Platform | Should | 2 | Backlog | Thịnh (SM) |
| US-08 | Dữ liệu mẫu và hướng dẫn nhanh | E1 | Platform | Should | 2 | Backlog | Quang Anh (Dev) |
| US-09 | Giao diện Sáng/Tối | E1 | Platform | Should | 2 | Backlog | Quang Anh (Dev) |
| US-10 | Mã chuyển máy | E1 | Platform | Could | 2 | Backlog | Thịnh (SM) |
| US-11 | Xem lịch Ngày/Tuần/Tháng | E2 | Calendar | Must | 2 | Sprint 1 | Hiếu (PO) |
| US-12a | Sự kiện CRUD bằng form | E2 | Calendar | Must | 3 | Sprint 1 | Hiếu (PO) |
| US-12b | Kéo thả và cảnh báo trùng giờ | E2 | Calendar | Must | 2 | Sprint 2 | Hiếu (PO) |
| US-13 | Plan (kế hoạch học) | E2 | Plans | Must | 3 | Sprint 3 | Hiếu (PO) |
| US-14 | Lặp lịch hàng tuần | E2 | Calendar | Should | 3 | Sprint 3 | Hiếu (PO) |
| US-15 | Hạn việc hiện trên lịch | E2 | Calendar | Should | 2 | Backlog | Hiếu (PO) |
| US-16 | Xuất lịch .ics | E2 | Calendar | Could | 2 | Backlog | Hiếu (PO) |
| US-17 | Danh sách việc | E3 | Tasks | Must | 2 | Sprint 2 | Dũng (Dev) |
| US-18 | Việc cần làm | E3 | Tasks | Must | 3 | Sprint 2 | Dũng (Dev) |
| US-19 | Xem gộp và lọc việc | E3 | Tasks | Should | 2 | Backlog | Dũng (Dev) |
| US-20 | Việc con (checklist) | E3 | Tasks | Could | 2 | Backlog | Dũng (Dev) |
| US-21 | Bộ thẻ | E4 | Cards | Must | 2 | Sprint 1 | Quang Anh (Dev) |
| US-22 | Thẻ CRUD | E4 | Cards | Must | 3 | Sprint 1 | Quang Anh (Dev) |
| US-23 | Nhập thẻ hàng loạt | E4 | Cards | Must | 2 | Sprint 2 | Quang Anh (Dev) |
| US-24a | Bộ lập lịch SM-2 | E4 | Cards | Must | 2 | Sprint 2 | Thịnh (SM) |
| US-24b | Phiên ôn thẻ | E4 | Cards | Must | 3 | Sprint 2 | Quang Anh (Dev) |
| US-25 | Ôn tất cả đến hạn | E4 | Cards | Should | 2 | Sprint 3 | Quang Anh (Dev) |
| US-26 | Hoàn tác câu trả lời | E4 | Cards | Could | 1 | Backlog | Quang Anh (Dev) |
| US-27 | StudyLog (nhật ký học chung) | E5 | Focus | Must | 2 | Sprint 1 | Dũng (Dev) |
| US-28 | Pomodoro | E5 | Focus | Must | 3 | Sprint 1 | Dũng (Dev) |
| US-29 | Timer và Stopwatch | E5 | Focus | Should | 2 | Backlog | Dũng (Dev) |
| US-30 | Đồng hồ thu gọn ở mọi trang | E5 | Focus | Should | 2 | Backlog | Dũng (Dev) |
| US-31 | Nhắc nhở | E5 | Focus | Should | 2 | Backlog | Dũng (Dev) |
| US-32 | Thư viện nhạc | E5 | Music | Should | 2 | Sprint 3 | Dũng (Dev) |
| US-33 | Trình phát nhạc | E5 | Music | Should | 3 | Sprint 3 | Dũng (Dev) |
| US-34 | Playlist gợi ý | E5 | Music | Should | 1 | Sprint 3 | Dũng (Dev) |
| US-35 | Âm thanh nền có sẵn | E5 | Music | Could | 2 | Backlog | Dũng (Dev) |
| US-36 | Trang Hôm nay | E6 | Today | Must | 3 | Sprint 2 | Hiếu (PO) |
| US-37 | Streak | E6 | Focus | Must | 3 | Sprint 2 | Thịnh (SM) |
| US-38 | Tổng quan tuần (KPI) | E6 | Today | Should | 3 | Backlog | Hiếu (PO) |
| US-39 | Biểu đồ giờ học | E6 | Today | Should | 3 | Backlog | Hiếu (PO) |
| US-40 | Thêm nhanh (phím tắt N) | E6 | Platform | Could | 2 | Backlog | Thịnh (SM) |

## E1: Nền tảng & Không gian ẩn danh

### US-01: Nền tảng dự án

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Must | 3 | Sprint 0 | Thịnh (SM) | — |

**User story:** Là nhóm phát triển, chúng tôi muốn có sẵn khung dự án ASP.NET Core chạy được, có layout chung và quy tắc dữ liệu chung để 4 người code song song mà không đè lên nhau.

**Tiêu chí chấp nhận:**

- Solution .NET 10 theo hexagonal: Domain, Application, Infrastructure, Web + 4 project test; build & test bằng 1 lệnh; chạy local bằng dotnet run hoặc docker compose up.
- Architecture tests ép luật tầng và cấm module tham chiếu chéo.
- BaseEntity có OwnerId; EF Core (Npgsql) Global Query Filter lọc theo owner lấy từ port ICurrentOwner; baseline migration đủ bảng cho Sprint 1–3.
- Layout Sidebar + vùng nội dung, responsive, icon từ Bootstrap Icons, không emoji.
- CI trên GitHub chạy build + test + kiểm tra cho mọi PR; có README chạy local.

**Ghi chú kỹ thuật:** Thực hiện qua các task Sprint 0: S0-04 (khung solution), S0-05 (CI), S0-11 (shared kernel + baseline migration), S0-12 (layout), S0-13 (Docker). SP 3 giữ như v4 để so sánh; khối lượng thật ở sheet 4. Không tính vào năng lực 21 ngày.

### US-02: Không gian ẩn danh

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Must | 3 | Sprint 1 | Thịnh (SM) | US-01 |

**User story:** Là học sinh, tôi muốn mở link là dùng được ngay, không cần đăng ký hay đăng nhập, nhưng dữ liệu của tôi vẫn riêng tư với người khác.

**Tiêu chí chấp nhận:**

- Lần đầu truy cập, server sinh mã ẩn danh ngẫu nhiên 128-bit, lưu cookie (HttpOnly, Secure, SameSite=Lax, hạn 1 năm); DB tự migrate.
- Mọi dữ liệu đọc/ghi đều gắn đúng OwnerId: mở 2 trình duyệt khác nhau thì thấy 2 không gian hoàn toàn tách biệt (có test tự động).
- Modal chào mừng (tên hiển thị, có nút Bỏ qua); lần sau vào thẳng trang Hôm nay.
- Khi cookie bị xóa/hết hạn, hệ thống tạo không gian mới và hiện gợi ý về Sao lưu (US-06).

**Ghi chú kỹ thuật:** Adapter Web: middleware đọc/ghi cookie → hiện thực port ICurrentOwner (Application); không bao giờ nhận OwnerId từ client; lưu múi giờ IANA của trình duyệt vào bảng Owners. Integration test 2 không gian.

### US-03: Deploy Docker (Render + Neon)

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Must | 3 | Sprint 1 | Thịnh (SM) | US-01 |

**User story:** Là nhóm phát triển, chúng tôi muốn bản chạy thật trên Internet (miễn phí, có HTTPS, đóng gói Docker) tự cập nhật từ nhánh main để giảng viên và bạn bè mở bằng link và không có bất ngờ ở ngày demo.

**Tiêu chí chấp nhận:**

- Có URL công khai HTTPS (Render cấp sẵn subdomain onrender.com có HTTPS); dữ liệu còn sau restart/redeploy vì DB Neon nằm ngoài container.
- Merge vào main tự deploy (CI xanh → build image → deploy) trong < 10 phút; migration chạy an toàn, không chạy trùng.
- Deploy lần đầu xong trước hết Ngày 3; cuối mỗi Sprint demo trên chính link này.
- Chuỗi kết nối và khóa nằm trong biến môi trường/secret, không commit vào repo.
- Có smoke test sau deploy; ghi rõ trong README thời gian khởi động lại khi dịch vụ free đang ngủ.

**Ghi chú kỹ thuật:** Dockerfile ở ci-cd/docker (từ S0-13); ci-cd/render/render.yaml; .github/workflows/cd.yml: merge main → build image → GHCR → deploy hook Render → chờ /health → smoke test. Neon: connection string trong biến môi trường Render (ConnectionStrings__Default) và GitHub secret. Migration khi khởi động có advisory lock. Dự phòng: Koyeb / Fly.io / Azure Container Apps (cùng image).

### US-04: Môn học

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Subjects | Must | 2 | Sprint 1 | Thịnh (SM) | US-02 |

**User story:** Là học sinh, tôi muốn tạo các môn học/nhãn có màu riêng để lịch, việc cần làm, bộ thẻ và thời gian học đều dùng chung một cách phân loại.

**Tiêu chí chấp nhận:**

- CRUD môn học (tên bắt buộc, màu chọn từ bảng màu có sẵn); không trùng tên trong cùng không gian.
- Có thể tạo nhanh môn mới ngay trong ô chọn môn ở các form khác (gõ tên + Enter).
- Xóa môn có xác nhận; dữ liệu liên quan chuyển về trạng thái 'Không gắn môn' chứ không bị xóa.
- Danh sách môn hiển thị số việc, số thẻ, số giờ học đã gắn.

**Ghi chú kỹ thuật:** Bảng Subjects (Name, ColorHex); SubjectPicker là ViewComponent dùng chung. Là LÁT CẮT MẪU đi đủ 4 tầng hexagonal (Domain → Application port/use case → Infrastructure repository → Web controller/view) để cả nhóm làm theo. Xong trước cuối Ngày 4 vì US-11, 17, 21, 27, 28 cần.

### US-05: Cài đặt cá nhân

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Should | 2 | Sprint 3 | Quang Anh (Dev) | US-02 |

**User story:** Là học sinh, tôi muốn chỉnh vài thiết lập cá nhân (tên hiển thị, mục tiêu phút học mỗi ngày, ngưỡng tính streak) để ứng dụng khớp thói quen của tôi.

**Tiêu chí chấp nhận:**

- Form lưu: tên hiển thị, mục tiêu phút/ngày (mặc định 60), ngưỡng phút để tính 1 ngày streak (mặc định 10), múi giờ (tự nhận, cho đổi).
- Giá trị được trang Hôm nay, Streak và Pomodoro đọc ngay sau khi lưu.
- Validate khoảng giá trị hợp lệ (ví dụ mục tiêu 10–720 phút).

**Ghi chú kỹ thuật:** Lưu trong bảng Owners (DisplayName, DailyGoalMin, StreakThresholdMin, TimeZone); Trước khi có US này, đặt giá trị mặc định trong một class hằng số.

### US-06: Sao lưu và khôi phục

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Should | 3 | Sprint 3 | Thịnh (SM) | US-02; các module có dữ liệu |

**User story:** Là học sinh, tôi muốn sao lưu và khôi phục toàn bộ dữ liệu bằng file JSON và xóa sạch dữ liệu của mình khi cần để không mất công khi đổi máy hoặc xóa cookie.

**Tiêu chí chấp nhận:**

- Nút 'Tải bản sao lưu' tải file JSON chứa toàn bộ dữ liệu của chính người dùng.
- Nút 'Khôi phục': kiểm tra phiên bản và định dạng, xem trước số bản ghi, hỏi xác nhận rồi mới ghi đè; lỗi hiện thông báo rõ.
- Nút 'Xóa toàn bộ dữ liệu của tôi' yêu cầu gõ chữ xác nhận.
- Khôi phục xong vào Hôm nay thấy đúng dữ liệu cũ; mọi ID được ánh xạ lại, không đụng dữ liệu người khác.

**Ghi chú kỹ thuật:** System.Text.Json, trường schemaVersion; khi nhập, bỏ qua OwnerId trong file và gán OwnerId hiện tại; giới hạn dung lượng file upload.

### US-07: Giới hạn tài nguyên và chống lạm dụng

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Should | 2 | Backlog | Thịnh (SM) | US-02 |

**User story:** Là nhóm vận hành, chúng tôi muốn có giới hạn tài nguyên và chống lạm dụng để bản free không bị đầy DB hay bị spam.

**Tiêu chí chấp nhận:**

- Giới hạn số bản ghi mỗi không gian (ví dụ 5.000 thẻ, 2.000 sự kiện, 1.000 việc) và báo lỗi thân thiện khi chạm trần.
- Rate limit cho các endpoint ghi và nhập hàng loạt theo IP và theo OwnerId.
- Job dọn dẹp xóa không gian không hoạt động quá 180 ngày (có ghi chú trong màn hình Cài đặt).

**Ghi chú kỹ thuật:** ASP.NET Core RateLimiter middleware; HostedService dọn dẹp; đếm theo OwnerId.

### US-08: Dữ liệu mẫu và hướng dẫn nhanh

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Should | 2 | Backlog | Quang Anh (Dev) | US-04, US-11, US-18, US-21 |

**User story:** Là người mới vào web, tôi muốn thử ngay với dữ liệu mẫu và xem hướng dẫn nhanh để hiểu cách dùng trong 1 phút.

**Tiêu chí chấp nhận:**

- Nút 'Tạo dữ liệu mẫu' tạo vài môn, sự kiện, việc, bộ thẻ nhỏ; có nút 'Xóa dữ liệu mẫu'.
- Tour hướng dẫn 4–5 bước ở lần đầu, có thể bỏ qua và mở lại trong Cài đặt.

**Ghi chú kỹ thuật:** Seed service tạo dữ liệu gắn cờ IsSample; dùng cho cả buổi demo. Khi làm US này mới thêm cột IsSample vào BaseEntity (migration riêng).

### US-09: Giao diện Sáng/Tối

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Should | 2 | Backlog | Quang Anh (Dev) | US-01 |

**User story:** Là học sinh, tôi muốn đổi giao diện Sáng/Tối để học buổi tối đỡ mỏi mắt.

**Tiêu chí chấp nhận:**

- Nút chuyển nhanh ở Header; toàn bộ trang đổi màu nhất quán, đủ tương phản.
- Nhớ lựa chọn sau khi tải lại trang, mặc định theo cài đặt hệ điều hành.

**Ghi chú kỹ thuật:** CSS variables hoặc Bootstrap data-bs-theme + localStorage + prefers-color-scheme.

### US-10: Mã chuyển máy

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Could | 2 | Backlog | Thịnh (SM) | US-02 |

**User story:** Là học sinh dùng nhiều thiết bị, tôi muốn có mã chuyển máy 1 lần để mở đúng dữ liệu của mình trên máy khác mà không cần đăng nhập.

**Tiêu chí chấp nhận:**

- Máy A bấm 'Tạo mã chuyển máy' nhận mã 8 ký tự hiệu lực 10 phút, dùng 1 lần.
- Máy B nhập mã thì nhận cùng không gian dữ liệu; mã hết hạn hoặc sai nhiều lần thì bị khóa tạm.
- Hiển thị cảnh báo: ai có mã đều vào được dữ liệu.

**Ghi chú kỹ thuật:** Bảng TransferCodes (hash mã, ExpiresAt, UsedAt); rate limit chống đoán mã.

## E2: Lịch & Kế hoạch (Plan)

### US-11: Xem lịch Ngày/Tuần/Tháng

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Calendar | Must | 2 | Sprint 1 | Hiếu (PO) | US-01, US-04 |

**User story:** Là học sinh, tôi muốn xem lịch theo Ngày, Tuần và Tháng như Google Calendar để bao quát thời gian của mình.

**Tiêu chí chấp nhận:**

- Chuyển Ngày/Tuần/Tháng, nút Hôm nay/Trước/Sau; tuần bắt đầu từ Thứ 2; giờ hiển thị theo múi giờ người dùng.
- Sự kiện hiển thị màu theo môn; bấm sự kiện mở xem nhanh chi tiết.
- Chỉ tải sự kiện trong khoảng đang xem (tham số start/end) và hiển thị mượt với vài trăm sự kiện.
- Trên điện thoại tự chuyển sang chế độ Ngày/Danh sách.

**Ghi chú kỹ thuật:** FullCalendar (timeGrid/dayGrid), GET /api/calendar/events?start&end; lưu UTC trong DB, đổi theo múi giờ ở client.

### US-12a: Sự kiện CRUD bằng form

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Calendar | Must | 3 | Sprint 1 | Hiếu (PO) | US-11 |

**User story:** Là học sinh, tôi muốn tạo, sửa, xóa sự kiện trên lịch bằng form để tự lập kế hoạch học của mình.

**Tiêu chí chấp nhận:**

- Bấm hoặc kéo chọn khoảng thời gian trên lịch mở form: tiêu đề, bắt đầu/kết thúc, cả ngày, môn, ghi chú; validate bắt đầu < kết thúc.
- Sửa và xóa (có xác nhận) từ xem nhanh sự kiện; giao diện cập nhật không tải lại trang.
- Dữ liệu lưu UTC, hiển thị đúng múi giờ người dùng.

**Ghi chú kỹ thuật:** POST/PUT/DELETE /api/events; use case trong Application/Modules/Calendar; DTO tách khỏi entity; OwnerId chỉ lấy từ ICurrentOwner. Cung cấp widget TodayEvents cho US-36.

### US-12b: Kéo thả và cảnh báo trùng giờ

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Calendar | Must | 2 | Sprint 2 | Hiếu (PO) | US-12a |

**User story:** Là học sinh, tôi muốn kéo thả và kéo giãn sự kiện để đổi giờ nhanh, và được cảnh báo khi trùng giờ.

**Tiêu chí chấp nhận:**

- Kéo thả đổi giờ/ngày và kéo cạnh để đổi độ dài; lưu ngay và hoàn lại nếu lỗi.
- Cảnh báo (không chặn) khi sự kiện trùng giờ với sự kiện khác.
- Hoạt động trên laptop; trên điện thoại dùng form (US-12a).

**Ghi chú kỹ thuật:** FullCalendar editable/eventDrop/eventResize gọi PUT /api/events/{id}; kiểm tra trùng giờ là hàm thuần trong Domain. Bậc cắt 6: bỏ nếu trễ.

### US-13: Plan (kế hoạch học)

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Plans | Must | 3 | Sprint 3 | Hiếu (PO) | US-12, US-18 |

**User story:** Là học sinh, tôi muốn tạo kế hoạch học (Plan) có mục tiêu và thời hạn, gắn việc cần làm vào đó và thấy % tiến độ để biết mình đang tới đâu.

**Tiêu chí chấp nhận:**

- Tạo/sửa/xóa Plan: tên, mục tiêu (mô tả), ngày bắt đầu – kết thúc, màu, môn (tùy chọn).
- Danh sách Plan hiển thị thanh tiến độ = số việc đã xong / tổng việc thuộc Plan, số ngày còn lại, nhãn Quá hạn khi hết thời hạn.
- Form tạo việc ở US-18 có ô chọn Plan; khoảng thời gian của Plan hiển thị dạng dải trên lịch.
- Xóa Plan có hỏi giữ hay xóa các việc bên trong.

**Ghi chú kỹ thuật:** Bảng Plans (OwnerId, Name, Goal, StartDate, EndDate, ColorHex, SubjectId?); StudyTasks.PlanId và CalendarEvents.PlanId (nullable). Tiến độ tính bằng truy vấn, không lưu.

### US-14: Lặp lịch hàng tuần

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Calendar | Should | 3 | Sprint 3 | Hiếu (PO) | US-12 |

**User story:** Là học sinh, tôi muốn tạo sự kiện lặp lại hàng tuần để nhập thời khóa biểu một lần cho cả học kỳ.

**Tiêu chí chấp nhận:**

- Chọn lặp hàng tuần theo các thứ đã chọn và ngày kết thúc (hoặc số tuần).
- Phạm vi bản này: sửa/xóa áp dụng cho cả chuỗi; chưa hỗ trợ ngoại lệ từng buổi (ngoài phạm vi 3 tuần).
- Chuỗi lặp hiển thị đúng ở cả 3 chế độ xem, kể cả khi đổi giờ mùa hè hoặc múi giờ.

**Ghi chú kỹ thuật:** Lưu RRULE rút gọn (FREQ=WEEKLY;BYDAY;UNTIL), mở rộng ở Domain (hàm thuần, có test múi giờ/đổi giờ mùa hè) theo khoảng start/end. Hiếu làm vì cùng module Lịch với US-12; Thịnh review phần múi giờ.

### US-15: Hạn việc hiện trên lịch

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Calendar | Should | 2 | Backlog | Hiếu (PO) | US-11, US-18 |

**User story:** Là học sinh, tôi muốn thấy hạn nộp của các việc cần làm ngay trên lịch và tick xong từ đó để không phải mở hai nơi.

**Tiêu chí chấp nhận:**

- Việc có ngày hạn hiện thành mục cả ngày trên lịch, đúng màu môn/Plan.
- Tick hoàn thành ngay trên lịch cập nhật cả danh sách việc; việc quá hạn có viền cảnh báo.

**Ghi chú kỹ thuật:** Endpoint lịch trả thêm event type=task; không nhân bản dữ liệu.

### US-16: Xuất lịch .ics

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Calendar | Could | 2 | Backlog | Hiếu (PO) | US-12, US-14 |

**User story:** Là học sinh, tôi muốn xuất lịch ra file .ics để nhập vào Google Calendar.

**Tiêu chí chấp nhận:**

- Tải file .ics gồm sự kiện trong khoảng chọn, hạn của việc và chuỗi lặp; Google Calendar nhập không lỗi tiếng Việt.

**Ghi chú kỹ thuật:** Tự ghép chuỗi iCalendar hoặc thư viện Ical.Net.

## E3: Việc cần làm (To-do)

### US-17: Danh sách việc

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Tasks | Must | 2 | Sprint 2 | Dũng (Dev) | US-02 |

**User story:** Là học sinh, tôi muốn tự tạo nhiều danh sách việc với tên tùy ý (ví dụ Bài tập Toán, Việc cá nhân) để sắp xếp công việc theo cách của mình.

**Tiêu chí chấp nhận:**

- Tạo/đổi tên/đổi màu/xóa danh sách; có sẵn một danh sách mặc định 'Việc của tôi'.
- Xóa danh sách chứa việc phải có xác nhận và hiện số việc sẽ bị xóa.
- Danh sách hiển thị số việc còn lại và thanh tiến độ.

**Ghi chú kỹ thuật:** Bảng TaskLists; CRUD qua use case + fetch; hạn xong Ngày 9 vì US-18 (cùng người) và các widget cần.

### US-18: Việc cần làm

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Tasks | Must | 3 | Sprint 2 | Dũng (Dev) | US-17, US-04 |

**User story:** Là học sinh, tôi muốn thêm, sửa, xóa và tick hoàn thành các việc trong danh sách, có hạn và độ ưu tiên tùy chọn, để không quên bài tập.

**Tiêu chí chấp nhận:**

- Thêm việc bằng ô nhập nhanh 1 dòng; mở rộng được để thêm ghi chú, ngày giờ hạn (tùy chọn), độ ưu tiên (Cao/TB/Thấp), thời lượng dự kiến, môn, Plan.
- Tick hoàn thành không tải lại trang, lưu CompletedAt; bỏ tick được.
- Việc quá hạn có nhãn đỏ, còn dưới 48 giờ có nhãn cam; mặc định sắp xếp: chưa xong trước, hạn gần trước.
- Validate tiêu đề không rỗng và thời lượng > 0 nếu nhập.

**Ghi chú kỹ thuật:** Bảng StudyTasks (ListId, Title, Note, DueAt?, Priority, EstimateMin?, SubjectId?, PlanId?, CompletedAt?); PATCH /api/tasks/{id}/toggle. Hạn xong cuối Ngày 10 (Hôm nay, Plan chờ). Cung cấp widget TodayTasks (ViewComponent) cho US-36.

### US-19: Xem gộp và lọc việc

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Tasks | Should | 2 | Backlog | Dũng (Dev) | US-18 |

**User story:** Là học sinh, tôi muốn xem gộp các việc Hôm nay, Sắp tới, Quá hạn từ mọi danh sách và tìm/lọc nhanh để biết ngay mình cần làm gì.

**Tiêu chí chấp nhận:**

- Bốn tab: Hôm nay, 7 ngày tới, Quá hạn, Đã xong, kèm số lượng.
- Ô tìm kiếm theo tiêu đề/ghi chú và lọc theo môn, ưu tiên, danh sách, Plan; nút Xóa bộ lọc.
- Thông báo trạng thái trống rõ ràng khi không có kết quả.

**Ghi chú kỹ thuật:** LINQ IQueryable + TaskFilterDto; tái dùng cho widget ở trang Hôm nay.

### US-20: Việc con (checklist)

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Tasks | Could | 2 | Backlog | Dũng (Dev) | US-18 |

**User story:** Là học sinh, tôi muốn chia một việc lớn thành checklist các việc con để làm từng bước.

**Tiêu chí chấp nhận:**

- Thêm/sửa/xóa/tick việc con; % hoàn thành của việc cha tự tính và hiện thanh tiến độ.

**Ghi chú kỹ thuật:** Bảng SubTasks (TaskId, Title, IsDone).

## E4: Thẻ ghi nhớ (kiểu Anki)

### US-21: Bộ thẻ

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Must | 2 | Sprint 1 | Quang Anh (Dev) | US-02, US-04 |

**User story:** Là học sinh, tôi muốn tạo các bộ thẻ theo môn hoặc chủ đề để gom tài liệu ôn tập (từ vựng, công thức, định nghĩa) của mình.

**Tiêu chí chấp nhận:**

- CRUD bộ thẻ (tên, mô tả, môn tùy chọn); xóa có xác nhận kèm số thẻ sẽ mất.
- Mỗi bộ hiển thị 3 số: Mới / Đang học / Đến hạn hôm nay.
- Giao diện không phụ thuộc ngôn ngữ; học bất kỳ nội dung nào (từ vựng, lý thuyết, công thức).

**Ghi chú kỹ thuật:** Bảng Decks; số liệu bộ thẻ tính bằng truy vấn nhóm theo trạng thái thẻ (không lưu).

### US-22: Thẻ CRUD

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Must | 3 | Sprint 1 | Quang Anh (Dev) | US-21 |

**User story:** Là học sinh, tôi muốn thêm, sửa, xóa và tìm thẻ (mặt trước/mặt sau) để chuẩn bị nội dung ôn tập.

**Tiêu chí chấp nhận:**

- Form thẻ có mặt trước và mặt sau, hỗ trợ xuống dòng và định dạng cơ bản (in đậm, danh sách); chặn thẻ rỗng.
- Danh sách thẻ trong bộ có phân trang và tìm kiếm theo nội dung.
- Thẻ mới tạo mặc định trạng thái Mới, đến hạn ngay.

**Ghi chú kỹ thuật:** Bảng Cards (DeckId, Front, Back, State, Ease, IntervalDays, Reps, Lapses, DueAt); sanitize HTML nếu cho phép định dạng.

### US-23: Nhập thẻ hàng loạt

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Must | 2 | Sprint 2 | Quang Anh (Dev) | US-22 |

**User story:** Là học sinh, tôi muốn dán hàng loạt từ file hoặc văn bản (mỗi dòng một thẻ) để tạo thẻ nhanh thay vì gõ từng thẻ.

**Tiêu chí chấp nhận:**

- Dán văn bản với dấu phân tách Tab, dấu phẩy hoặc ' - ' (chọn được); xem trước số thẻ và lỗi từng dòng trước khi nhập.
- Nhập được file văn bản xuất từ Anki (Notes in Plain Text, phân tách Tab).
- Phát hiện thẻ trùng mặt trước trong cùng bộ và cho chọn bỏ qua hoặc vẫn thêm.
- Giới hạn tối đa 1.000 thẻ mỗi lần nhập.

**Ghi chú kỹ thuật:** Parser thuần C# trong Domain (có unit test: Tab, dấu phẩy, ' - ', UTF-8 BOM, dòng lỗi); tự tách dòng hoặc CsvHelper. Thịnh review.

### US-24a: Bộ lập lịch SM-2

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Must | 2 | Sprint 2 | Thịnh (SM) | US-22 |

**User story:** Là nhóm phát triển, chúng tôi muốn bộ lập lịch SM-2 thuần có unit test để màn ôn thẻ tính hạn ôn đúng và kiểm chứng được.

**Tiêu chí chấp nhận:**

- Sm2Scheduler.Review(trạng thái thẻ, mức 1–4, now, múi giờ) là hàm thuần trong Domain, theo đúng tham số quy tắc R6.
- Hàm xem trước khoảng hẹn cho cả 4 mức (để nút hiển thị).
- Hàm tính hạn mức mỗi ngày theo ngày học (R7).
- Unit test: từng mức, ease chạm đáy 1.3, thẻ lapse nhiều lần, ngày biên 23:59/00:00.

**Ghi chú kỹ thuật:** Không phụ thuộc EF hay ASP.NET; Quang Anh dùng ở US-24b. Hạn xong cuối Ngày 9.

### US-24b: Phiên ôn thẻ

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Must | 3 | Sprint 2 | Quang Anh (Dev) | US-22, US-24a, US-27 |

**User story:** Là học sinh, tôi muốn ôn thẻ theo lặp lại ngắt quãng (SM-2) với 4 mức Again/Hard/Good/Easy để nhớ lâu mà không phải ôn dồn.

**Tiêu chí chấp nhận:**

- Màn ôn: hiện mặt trước, phím Space hiện đáp án, phím 1-4 chọn Again/Hard/Good/Easy; mỗi nút ghi rõ khoảng hẹn kế tiếp.
- Again đưa thẻ quay lại cuối phiên; hạn mức mỗi ngày: thẻ mới tối đa 20, thẻ ôn tối đa 200 (đổi được); hết hạn mức hiện màn 'Xong hôm nay'.
- Mỗi phiên ôn ghi phút học và số thẻ vào StudyLog (US-27); hiển thị tiến độ phiên (ví dụ 8/20).

**Ghi chú kỹ thuật:** Use case ReviewSession trong Application/Modules/Cards gọi Sm2Scheduler (US-24a) và port IStudyLogService; ReviewLogs ghi từng lượt. Có thể làm UI trước với scheduler giả. Cung cấp widget DueCards cho US-36.

### US-25: Ôn tất cả đến hạn

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Should | 2 | Sprint 3 | Quang Anh (Dev) | US-24 |

**User story:** Là học sinh, tôi muốn ôn tất cả thẻ đến hạn của mọi bộ trong một phiên để mỗi ngày chỉ cần bấm một nút.

**Tiêu chí chấp nhận:**

- Nút 'Ôn tất cả đến hạn' từ trang Hôm nay và trang Thẻ; trộn thẻ các bộ, vẫn tôn trọng hạn mức mỗi ngày của từng bộ.

**Ghi chú kỹ thuật:** Truy vấn hàng đợi hợp nhất qua port của module Cards; tái dùng màn ôn của US-24b.

### US-26: Hoàn tác câu trả lời

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Cards | Could | 1 | Backlog | Quang Anh (Dev) | US-24 |

**User story:** Là học sinh, tôi muốn hoàn tác câu trả lời vừa chọn khi bấm nhầm.

**Tiêu chí chấp nhận:**

- Phím tắt/nút Hoàn tác khôi phục thẻ về trạng thái trước đó và xóa lượt ôn tương ứng.

**Ghi chú kỹ thuật:** Lưu snapshot thẻ trước khi chấm.

## E5: Tập trung & Nhạc nền

### US-27: StudyLog (nhật ký học chung)

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Focus | Must | 2 | Sprint 1 | Dũng (Dev) | US-02, US-04 |

**User story:** Là học sinh, tôi muốn mọi thời gian học (Pomodoro, ôn thẻ) được ghi vào một nhật ký chung để lịch, streak và thống kê cùng dựa trên một nguồn số liệu.

**Tiêu chí chấp nhận:**

- API ghi một lượt học: loại (Focus/Review), số phút, môn, thời điểm kết thúc; phút làm tròn hợp lệ (1–240).
- API truy vấn tổng phút theo ngày/tuần/môn theo múi giờ người dùng.
- Không ghi trùng khi người dùng bấm kết thúc nhiều lần (khóa idempotent theo SessionKey).
- Có unit test cho các hàm cộng theo ngày, kể cả phiên vắt qua nửa đêm.

**Ghi chú kỹ thuật:** Bảng StudyLogs (Type, Minutes, SubjectId?, TaskId?, EndedAtUtc, SessionKey unique theo Owner); IStudyLogService là PORT công khai của module Focus, dùng chung cho Pomodoro, ôn thẻ, Streak, Dashboard. Chốt chữ ký port ngay Ngày 2.

### US-28: Pomodoro

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Focus | Must | 3 | Sprint 1 | Dũng (Dev) | US-04, US-27 |

**User story:** Là học sinh, tôi muốn có đồng hồ Pomodoro (mặc định 25 phút học, 5 phút nghỉ) gắn với một môn để tập trung học và tự ghi giờ học.

**Tiêu chí chấp nhận:**

- Hiển thị đồng hồ đếm ngược lớn với vòng tiến độ; chỉnh được phút học, nghỉ ngắn, nghỉ dài và số chu kỳ trước nghỉ dài.
- Bắt đầu/Tạm dừng/Bỏ qua/Đặt lại; hết giờ phát chuông và đổi tiêu đề tab để không bỏ lỡ.
- Chọn môn đang học; khi xong một chu kỳ học, phút thực học tự ghi vào StudyLog.
- Chạy đúng khi đổi tab hoặc tải lại trang (tính theo mốc thời gian, không đếm tick).

**Ghi chú kỹ thuật:** JS tính theo Date.now() và endAt lưu localStorage; POST /api/studylogs; không dùng setInterval làm nguồn thời gian. Cung cấp widget nút 'Bắt đầu Pomodoro' cho US-36.

### US-29: Timer và Stopwatch

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Focus | Should | 2 | Backlog | Dũng (Dev) | US-28 |

**User story:** Là học sinh, tôi muốn có thêm Timer đếm ngược tùy ý và Stopwatch bấm giờ để làm đề hoặc học không theo Pomodoro.

**Tiêu chí chấp nhận:**

- Tab Timer nhập giờ/phút/giây và báo chuông khi về 0; tab Stopwatch có nút Lưu phiên để ghi giờ vào StudyLog theo môn.
- Chuyển mượt giữa Pomodoro/Timer/Stopwatch.

**Ghi chú kỹ thuật:** Dùng chung module clock.js với Pomodoro.

### US-30: Đồng hồ thu gọn ở mọi trang

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Focus | Should | 2 | Backlog | Dũng (Dev) | US-28 |

**User story:** Là học sinh, tôi muốn thấy đồng hồ thu gọn ở mọi trang khi đang chạy để chuyển sang việc hoặc lịch mà vẫn biết còn bao lâu.

**Tiêu chí chấp nhận:**

- Khi đồng hồ đang chạy, thanh nhỏ ở góc màn hình hiển thị thời gian còn lại và nút tạm dừng/dừng ở mọi trang.
- Trạng thái đồng bộ giữa các tab trình duyệt.

**Ghi chú kỹ thuật:** Partial trong _Layout đọc trạng thái từ localStorage + BroadcastChannel. Ghi chú: trình phát nhạc chỉ chạy ở trang Tập trung.

### US-31: Nhắc nhở

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Focus | Should | 2 | Backlog | Dũng (Dev) | US-28, US-12 |

**User story:** Là học sinh, tôi muốn nhận nhắc nhở khi hết giờ Pomodoro, sắp tới giờ học hoặc có thẻ đến hạn, kể cả khi đang ở tab khác.

**Tiêu chí chấp nhận:**

- Xin quyền Notification khi người dùng bật; thông báo hết giờ, sắp tới sự kiện (trước 10 phút) khi tab đang mở.
- Có công tắc bật/tắt; nếu bị từ chối quyền thì dùng chuông trong trang và đổi tiêu đề tab.
- Ghi rõ trong giao diện: nhắc nhở chỉ hoạt động khi trang web đang mở.

**Ghi chú kỹ thuật:** Notification API + setTimeout theo mốc; không có push từ server ở phạm vi này.

### US-32: Thư viện nhạc

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Music | Should | 2 | Sprint 3 | Dũng (Dev) | US-28 |

**User story:** Là học sinh, tôi muốn thêm nhạc tôi thích từ YouTube bằng cách dán link để nghe ngay trong ứng dụng và không phải mở YouTube (tránh bị cuốn vào video khác).

**Tiêu chí chấp nhận:**

- Dán link video hoặc playlist YouTube; hệ thống kiểm tra hợp lệ, lấy tiêu đề và ảnh bìa rồi lưu vào Thư viện nhạc của người dùng.
- Báo rõ khi video không cho nhúng, bị xóa hoặc link không hợp lệ.
- Xóa/đổi tên bài trong thư viện; giới hạn 50 mục mỗi người.
- Không có tìm kiếm bài hát trong ứng dụng ở phạm vi này (do giới hạn quota YouTube Data API).

**Ghi chú kỹ thuật:** Chỉ tách videoId/playlistId bằng regex rồi tự dựng URL oEmbed; tuyệt đối không fetch URL do người dùng gửi (chống SSRF). Cần thử thực tế oEmbed với video chặn nhúng.

### US-33: Trình phát nhạc

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Music | Should | 3 | Sprint 3 | Dũng (Dev) | US-28, US-32 |

**User story:** Là học sinh, tôi muốn phát nhạc ngay trong trang Tập trung với các nút cơ bản để vừa học vừa nghe mà không rời ứng dụng.

**Tiêu chí chấp nhận:**

- Trình phát nhúng nhỏ (luôn hiển thị) trên trang Tập trung: phát/tạm dừng, bài trước/sau, âm lượng, lặp, ngẫu nhiên.
- Tùy chọn tự tạm dừng nhạc khi vào giờ nghỉ và phát lại khi bắt đầu học.
- Nhớ âm lượng và bài đang nghe; việc phát nhạc luôn do người dùng bấm (trình duyệt chặn tự phát).

**Ghi chú kỹ thuật:** YouTube IFrame Player API (không cần API key); giữ player nhìn thấy và không che/ẩn; điều khoản YouTube cần đọc lại trước khi làm (xem sheet 6).

### US-34: Playlist gợi ý

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Music | Should | 1 | Sprint 3 | Dũng (Dev) | US-32 |

**User story:** Là học sinh mới, tôi muốn có sẵn vài playlist tập trung (lofi, mưa, white noise) để nghe ngay mà chưa cần tìm link.

**Tiêu chí chấp nhận:**

- Có 5–8 mục gợi ý đã kiểm tra là nhúng được; người dùng thêm một mục vào thư viện bằng 1 cú bấm.

**Ghi chú kỹ thuật:** Danh sách seed trong code; kiểm tra từng link nhúng được hay không trước khi đưa vào.

### US-35: Âm thanh nền có sẵn

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Music | Could | 2 | Backlog | Dũng (Dev) | US-28 |

**User story:** Là học sinh, tôi muốn có vài âm thanh nền có sẵn (mưa, cà phê, white noise) hoạt động ổn định không phụ thuộc YouTube.

**Tiêu chí chấp nhận:**

- 2–3 file âm thanh nhẹ, tự lặp liền mạch, có chỉnh âm lượng và tắt nhanh.

**Ghi chú kỹ thuật:** HTML5 audio loop; chọn file có bản quyền cho phép dùng lại.

## E6: Hôm nay, Streak & Thống kê

### US-36: Trang Hôm nay

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Today | Must | 3 | Sprint 2 | Hiếu (PO) | US-11, US-18, US-24, US-27 |

**User story:** Là học sinh, tôi muốn trang Hôm nay cho thấy ngay mình cần làm gì và bắt đầu học chỉ bằng một cú bấm.

**Tiêu chí chấp nhận:**

- Hiển thị: lời chào, vòng tiến độ phút học hôm nay so với mục tiêu, streak, lịch hôm nay, việc hôm nay và quá hạn, số thẻ đến hạn.
- Hai nút nổi bật: 'Bắt đầu Pomodoro' và 'Ôn thẻ đến hạn'.
- Tình huống trống (người mới) có lời gợi ý; nút tạo dữ liệu mẫu chỉ hiện khi US-08 đã làm.
- Mỗi module cung cấp một widget (ViewComponent); trang vẫn mở được nếu một widget lỗi.

**Ghi chú kỹ thuật:** Home/Today ghép các ViewComponent: TodayEvents (Hiếu), TodayTasks (Dũng), DueCards (Quang Anh), GoalRing + StreakBadge (Thịnh); widget lỗi hoặc chưa có thì ẩn, trang vẫn mở.

### US-37: Streak

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Focus | Must | 3 | Sprint 2 | Thịnh (SM) | US-27 |

**User story:** Là học sinh, tôi muốn có chuỗi ngày học liên tiếp (streak) để duy trì thói quen học mỗi ngày.

**Tiêu chí chấp nhận:**

- Một ngày tính vào streak khi tổng phút học (Pomodoro + ôn thẻ) từ StudyLog đạt ngưỡng (mặc định 10 phút).
- Hôm nay chưa đạt thì streak vẫn giữ đến hết ngày và hiện 'Còn X phút để giữ chuỗi'; hết ngày không đạt thì về 0.
- Hiển thị chuỗi hiện tại và chuỗi dài nhất; ranh giới ngày theo múi giờ người dùng.
- Có unit test: qua nửa đêm, đổi múi giờ, bỏ một ngày, ngày đầu tiên.

**Ghi chú kỹ thuật:** StreakCalculator thuần trong Domain (nhận danh sách ngày đủ ngưỡng và 'hôm nay'); không lưu streak, tính lại từ StudyLogs qua port IStudyLogService; cung cấp widget StreakBadge.

### US-38: Tổng quan tuần (KPI)

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Today | Should | 3 | Backlog | Hiếu (PO) | US-27, US-18 |

**User story:** Là học sinh, tôi muốn có bảng tổng quan tuần để biết mình học nhiều hay ít hơn tuần trước.

**Tiêu chí chấp nhận:**

- Thẻ KPI: giờ học tuần này, so với tuần trước (%), số Pomodoro, số thẻ đã ôn, tỷ lệ việc hoàn thành, số việc quá hạn.

**Ghi chú kỹ thuật:** DashboardService dùng StudyLogs, ReviewLogs, StudyTasks.

### US-39: Biểu đồ giờ học

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Today | Should | 3 | Backlog | Hiếu (PO) | US-27, US-04 |

**User story:** Là học sinh, tôi muốn xem biểu đồ giờ học theo ngày và theo môn để biết mình dành thời gian vào đâu.

**Tiêu chí chấp nhận:**

- Biểu đồ cột 7/30 ngày; biểu đồ tròn tỷ lệ giờ học theo môn (đúng màu môn); tooltip rõ; trạng thái trống đẹp.

**Ghi chú kỹ thuật:** Chart.js; GET /api/dashboard/charts.

### US-40: Thêm nhanh (phím tắt N)

| Module | Ưu tiên | SP | Sprint | Phụ trách | Phụ thuộc |
|---|---|---|---|---|---|
| Platform | Could | 2 | Backlog | Thịnh (SM) | US-12, US-18, US-22 |

**User story:** Là học sinh, tôi muốn có nút thêm nhanh (phím tắt N) để ghi một việc, sự kiện hoặc thẻ từ bất kỳ trang nào.

**Tiêu chí chấp nhận:**

- Hộp thoại thêm nhanh với 3 loại; thêm xong không rời trang hiện tại.

**Ghi chú kỹ thuật:** Modal trong _Layout dùng lại API sẵn có.
