# Kế hoạch 3 Sprint

Phân công và mốc kiểm soát cho Sprint 1 đến 3 (mỗi Sprint 7 ngày, tổng 21 ngày). Nguồn: kế hoạch StudyFlow v5.1 (sheet 3) và [backlog](../ba/04-user-stories.md). Sprint 0 (setup) đã xong và không tính vào năng lực 21 ngày. Nghi thức: [scrum.md](scrum.md). Quy tắc cắt khi trễ: mục "Khi trễ tiến độ" của scrum.md.

## Lộ trình

| Sprint | Ngày | Mục tiêu | SP |
|---|---|---|---|
| Sprint 1 | 1 đến 7 | Khung chạy trên Internet: link deploy HTTPS, mở web là có không gian riêng; mỗi luồng có lát cắt đầu (lịch và tạo sự kiện, bộ thẻ và thẻ, Pomodoro ghi giờ học, môn học) | 23 |
| Sprint 2 | 8 đến 14 | Dùng được cho một ngày học: kéo thả sự kiện, danh sách việc, nhập thẻ và ôn SM-2, trang Hôm nay, Streak. Hết Sprint 2: toàn bộ Must trừ Plan chạy trên link thật | 20 |
| Sprint 3 | 15 đến 21 | Plan (Must) đầu tuần, rồi Should theo thứ tự ưu tiên. Feature Freeze chiều Ngày 18; Ngày 19 đến 21 sửa lỗi và diễn tập demo | 19 |

## Phân công

| Sprint | Thịnh (SM): Platform, Môn học, SM-2, Streak | Hiếu (PO): Lịch, Plan, Hôm nay | Quang Anh: Thẻ, Cài đặt | Dũng: Focus, Việc, Nhạc |
|---|---|---|---|---|
| 1 | US-02 Không gian ẩn danh (3), US-03 Deploy (3), US-04 Môn học (2) | US-11 Xem lịch (2), US-12a Sự kiện CRUD (3) | US-21 Bộ thẻ (2), US-22 Thẻ CRUD (3) | US-27 StudyLog (2), US-28 Pomodoro (3) |
| 2 | US-24a Bộ lập lịch SM-2 (2), US-37 Streak (3) | US-12b Kéo thả và trùng giờ (2), US-36 Trang Hôm nay (3) | US-23 Nhập thẻ hàng loạt (2), US-24b Phiên ôn thẻ (3) | US-17 Danh sách việc (2), US-18 Việc cần làm (3) |
| 3 | US-06 Sao lưu và khôi phục (3) | US-13 Plan (3), US-14 Lặp hàng tuần (3) | US-25 Ôn tất cả đến hạn (2), US-05 Cài đặt cá nhân (2) | US-32 Thư viện nhạc (2), US-33 Trình phát (3), US-34 Playlist gợi ý (1) |

Tải theo người (story point): không ai vượt 8 SP trong một Sprint.

| Thành viên | Sprint 1 | Sprint 2 | Sprint 3 | Tổng |
|---|---|---|---|---|
| Thịnh | 8 | 5 | 3 | 16 |
| Hiếu | 5 | 5 | 6 | 16 |
| Quang Anh | 5 | 5 | 4 | 14 |
| Dũng | 5 | 5 | 6 | 16 |
| Cả nhóm | 23 | 20 | 19 | 62 |

Thịnh nhận ít hơn ở Sprint 2 và 3 vì phải kiểm soát quy trình, review PR có migration và đã gánh Sprint 0. Quang Anh còn dư ở Sprint 3: kéo US-09, US-26, US-08 từ Backlog khi đủ chỗ. Các mục Should (US-05, 06, 14, 25, 32, 33, 34) là mục tiêu kéo giãn và bị cắt trước.

## Sprint 1 chi tiết

### Issue và spec

| US | Người | SP | Issue | Spec | Hạn nội bộ |
|---|---|---|---|---|---|
| US-02 Không gian ẩn danh | Thịnh | 3 | #35 | [spec](../specs/US-02-anonymous-space.md) | xong Ngày 3 |
| US-03 Deploy Render và Neon | Thịnh | 3 | #36 | [spec](../specs/US-03-deploy-render-neon.md) | deploy thử Ngày 2 đến 3, xong trước hết Ngày 3 |
| US-04 Môn học (lát cắt mẫu) | Thịnh | 2 | #37 | [spec](../specs/US-04-subjects.md) | xong Ngày 4 |
| US-11 Xem lịch | Hiếu | 2 | #38 | [spec](../specs/US-11-calendar-views.md) | |
| US-12a Sự kiện CRUD | Hiếu | 3 | #39 | [spec](../specs/US-12a-event-crud.md) | |
| US-21 Bộ thẻ | Quang Anh | 2 | #40 | [spec](../specs/US-21-decks.md) | |
| US-22 Thẻ CRUD | Quang Anh | 3 | #41 | [spec](../specs/US-22-cards-crud.md) | |
| US-27 StudyLog | Dũng | 2 | #42 | [spec](../specs/US-27-studylog.md) | chốt port Ngày 2, xong Ngày 3 |
| US-28 Pomodoro | Dũng | 3 | #43 | [spec](../specs/US-28-pomodoro.md) | |

### Việc nền phải xong sớm (chặn người khác)

| Việc | Người | Trước | Vì sao |
|---|---|---|---|
| `LearningDay.StartUtc(TimeZoneInfo)` kèm test biên, đổi giờ mùa hè (PR nhỏ, `chore`). **Đã xong** | Thịnh | Ngày 2 | US-21 và US-27 đếm "đến hạn hôm nay" và gom theo ngày |
| Port `ISubjectLookup`, `ISubjectUsageSource` và `SubjectPicker` (khung chạy được) | Thịnh | Ngày 3 | US-11, 12a, 21, 27, 28 cần chọn môn và kiểm môn |
| `ICurrentOwner` thật, bộ chuyển ngoại lệ thành ProblemDetails, `IOwnerSettings` (phần đầu của US-02) | Thịnh | Ngày 3 | Mọi US có dữ liệu; Dev chưa thể chạy integration test hai không gian nếu thiếu |
| Port `IStudyLogService` và kiểu trong `...Focus.Ports` (chỉ interface và DTO, PR riêng) | Dũng | Ngày 2 | Quang Anh (US-24b), Thịnh (US-37), Hiếu (US-36) dựa vào chữ ký |

Trong lúc chờ US-02 và US-04: Hiếu, Quang Anh, Dũng làm Domain và Application bằng port giả (xem mục 8 của [hexagonal-guide.md](../architecture/hexagonal-guide.md)), viết test đỏ trước, nối Infrastructure khi nền xong.

### Thứ tự gợi ý theo ngày

| Ngày | Việc chính |
|---|---|
| 1 | Sprint Planning và kickoff ([kickoff-sprint-1.md](kickoff-sprint-1.md)). Cả 4 người clone, chạy local, đọc spec của mình. Thịnh pair với Quang Anh và Dũng |
| 2 | Việc nền xong (bảng trên). Deploy thử lần đầu (Thịnh). Mọi người có test đỏ đầu tiên |
| 3 | US-02 và US-03 xong, link deploy có HTTPS. US-27 xong |
| 4 | US-04 xong: lát cắt mẫu để cả nhóm đối chiếu. Check-in giữa Sprint (15 phút) |
| 5 đến 6 | Hoàn thiện lát cắt của từng người, sửa theo review, kiểm tay trên link deploy |
| 7 | Sprint Review (demo trên link deploy), Hiếu nghiệm thu theo AC, Retrospective; hiệu chỉnh "giờ cho 1 SP" |

## Mốc kiểm soát

| Mốc | Đầu ra bắt buộc | Tiêu chí Go / No-Go |
|---|---|---|
| Cuối Sprint 1 (Ngày 7) | Link deploy HTTPS tự cập nhật từ `main`; lát cắt đầu: lịch và sự kiện, bộ thẻ và thẻ, Pomodoro ghi StudyLog, môn học | Hai trình duyệt thấy hai không gian riêng; F5 giữ dữ liệu; CI xanh; cả 4 người có PR được merge |
| Cuối Sprint 2 (Ngày 14) | Một ngày học trọn vẹn trên link thật: tạo việc và sự kiện, ôn thẻ SM-2, Pomodoro, thấy streak ở Hôm nay | SM-2 và Streak có unit test; ôn thẻ đúng hạn mức; kéo thả lưu đúng; Hôm nay vẫn mở khi một widget lỗi |
| Cuối Sprint 3 (Ngày 21) | `main` đạt 100% Must và Should theo tiến độ; README, dữ liệu mẫu, kịch bản demo; báo cáo đóng góp từ Git | Demo một ngày học trên link thật, không lỗi Console hoặc 500; dữ liệu các không gian không lẫn nhau |

Feature Freeze: chiều Ngày 18.

## Rủi ro cần theo dõi ngay từ Sprint 1

| Rủi ro | Phòng ngừa | Người theo dõi | Dấu hiệu |
|---|---|---|---|
| Render hoặc Neon free không ổn định, deploy bằng image không chạy | Deploy thử Ngày 2 đến 3; phương án phụ Render tự build từ Dockerfile; image chạy được ở Koyeb, Fly.io, Azure Container Apps ([US-03](../specs/US-03-deploy-render-neon.md)) | Thịnh | Deploy lỗi hai lần liên tiếp |
| Lẫn dữ liệu giữa các không gian (sai `OwnerId`) | Global Query Filter; integration test hai không gian cho mỗi US; không nhận `OwnerId` từ client | Thịnh | Review thấy truy vấn bỏ bộ lọc, hoặc `IgnoreQueryFilters` |
| Hai Dev mới làm quen hexagonal, PR nhiều vòng sửa | US-04 là lát cắt mẫu; [hexagonal-guide.md](../architecture/hexagonal-guide.md); pair Ngày 1 và 2; spec đã viết sẵn; task tối đa 3 SP | Thịnh, Hiếu | PR quá hai vòng sửa |
| Ước lượng 1 SP quá lạc quan | Đo tốc độ thật cuối Sprint 1; chỉnh lại; cắt theo scrum.md | Thịnh | Hoàn thành dưới 80% SP của Sprint |
| Sai múi giờ hoặc ngày học làm lệch streak và hạn thẻ | `LearningDay` là hàm thuần có test biên; mọi tính theo ngày đi qua nó | Thịnh | Test ngày biên chưa viết |
| Hai PR cùng có migration | Label `migration`, merge tuần tự, không sửa migration đã merge | Thịnh | Hai PR cùng gắn label |
| Một người vắng vì thi hoặc ốm | Buffer 15%; báo sớm ở Daily; mỗi module có người review cố định | Thịnh | Vắng quá hai ngày |
