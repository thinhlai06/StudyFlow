# Kế hoạch 3 Sprint

Phân công và mốc kiểm soát cho Sprint 1 đến 3 (mỗi Sprint 7 ngày, tổng 21 ngày). Nguồn: kế hoạch StudyFlow v5.1 (sheet 3) và [backlog](../ba/04-user-stories.md). Sprint 0 (setup) đã xong và không tính vào năng lực 21 ngày. Nghi thức: [scrum.md](scrum.md). Quy tắc cắt khi trễ: mục "Khi trễ tiến độ" của scrum.md.

## Lộ trình

| Sprint | Ngày | Mục tiêu | SP |
|---|---|---|---|
| Sprint 1 | 1 đến 7 | Khung chạy trên Internet: link deploy HTTPS, mở web là có không gian riêng; mỗi luồng có lát cắt đầu (lịch và tạo sự kiện, bộ thẻ và thẻ, Pomodoro ghi giờ học, môn học) | 23 |
| Sprint 2 | 8 đến 14 | Dùng được cho một ngày học: kéo thả sự kiện, danh sách việc, nhập thẻ và ôn SM-2, trang Hôm nay, Streak, giao diện Sáng/Tối. Hết Sprint 2: toàn bộ Must trừ Plan chạy trên link thật | 22 |
| Sprint 3 | 15 đến 21 | Plan (Must) đầu tuần, rồi Should theo thứ tự ưu tiên. Feature Freeze chiều Ngày 18; Ngày 19 đến 21 sửa lỗi và diễn tập demo | 19 |

## Phân công

| Sprint | Thịnh (SM): Platform, Môn học, SM-2, Streak | Hiếu (PO): Lịch, Plan, Hôm nay | Quang Anh: Thẻ, Cài đặt | Dũng: Focus, Việc, Nhạc |
|---|---|---|---|---|
| 1 | US-02 Không gian ẩn danh (3), US-03 Deploy (3), US-04 Môn học (2) | US-11 Xem lịch (2), US-12a Sự kiện CRUD (3) | US-21 Bộ thẻ (2), US-22 Thẻ CRUD (3) | US-27 StudyLog (2), US-28 Pomodoro (3) |
| 2 | US-24a Bộ lập lịch SM-2 (2), US-37 Streak (3), US-09 Sáng/Tối (2) | US-12b Kéo thả và trùng giờ (2), US-36 Trang Hôm nay (3) | US-23 Nhập thẻ hàng loạt (2), US-24b Phiên ôn thẻ (3) | US-17 Danh sách việc (2), US-18 Việc cần làm (3) |
| 3 | US-06 Sao lưu và khôi phục (3) | US-13 Plan (3), US-14 Lặp hàng tuần (3) | US-25 Ôn tất cả đến hạn (2), US-05 Cài đặt cá nhân (2) | US-32 Thư viện nhạc (2), US-33 Trình phát (3), US-34 Playlist gợi ý (1) |

Tải theo người (story point): không ai vượt 8 SP trong một Sprint.

| Thành viên | Sprint 1 | Sprint 2 | Sprint 3 | Tổng |
|---|---|---|---|---|
| Thịnh | 8 | 7 | 3 | 18 |
| Hiếu | 5 | 5 | 6 | 16 |
| Quang Anh | 5 | 5 | 4 | 14 |
| Dũng | 5 | 5 | 6 | 16 |
| Cả nhóm | 23 | 22 | 19 | 64 |

Thịnh nhận ít hơn ở Sprint 3 vì phải kiểm soát quy trình, review PR có migration và đã gánh Sprint 0; US-09 được kéo vào Sprint 2 ngày 2026-12-10. Quang Anh còn dư ở Sprint 3: kéo US-26, US-08 từ Backlog khi đủ chỗ. Các mục Should (US-05, 06, 14, 25, 32, 33, 34) là mục tiêu kéo giãn và bị cắt trước.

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

## Sprint 2 chi tiết

### Issue và spec

| US | Người | SP | Issue | Spec | Hạn nội bộ |
|---|---|---|---|---|---|
| US-09 Giao diện Sáng/Tối | Thịnh | 2 | #80 | [spec](../specs/US-09-theme.md) | xong Ngày 13 |
| US-12b Kéo thả và trùng giờ | Hiếu | 2 | #77 | [spec](../specs/US-12b-drag-overlap.md) | |
| US-17 Danh sách việc | Dũng | 2 | #75 | [spec](../specs/US-17-task-lists.md) | xong Ngày 9 |
| US-18 Việc cần làm | Dũng | 3 | #76 | [spec](../specs/US-18-tasks.md) | xong Ngày 10 |
| US-23 Nhập thẻ hàng loạt | Quang Anh | 2 | #74 | [spec](../specs/US-23-card-import.md) | |
| US-24a Bộ lập lịch SM-2 | Thịnh | 2 | #72 | [spec](../specs/US-24a-sm2-scheduler.md) | xong Ngày 9 |
| US-24b Phiên ôn thẻ | Quang Anh | 3 | #73 | [spec](../specs/US-24b-review-session.md) | xong Ngày 12 |
| US-36 Trang Hôm nay | Hiếu | 3 | #78 | [spec](../specs/US-36-today.md) | khung Ngày 9, xong Ngày 13 |
| US-37 Streak | Thịnh | 3 | #79 | [spec](../specs/US-37-streak.md) | xong Ngày 11 |

### Việc tồn từ Sprint 1 (làm trước, Ngày 8)

| Issue | Việc | Người |
|---|---|---|
| #67 | Lịch: màu theo giao diện và thông báo lỗi tiếng Việt (chặn US-12b và AC chế độ tối của US-09) | Hiếu |
| #68 | Pomodoro: các lỗi nhỏ sau review | Dũng |
| #69 | Favicon, cache-busting tài nguyên dùng chung, vùng chạm ô chọn môn | Thịnh |
| #70 | Thẻ: cache-busting tài nguyên | Quang Anh |
| #71 | Điền URL và số đo deploy của US-03 | Thịnh |

### Việc nền phải xong sớm (chặn người khác)

| Việc | Người | Trước | Vì sao |
|---|---|---|---|
| Khung trang Hôm nay: hai hàng widget, mỗi widget tự cô lập lỗi (PR nhỏ của US-36) | Hiếu | Ngày 9 | US-18, US-24b, US-37 cần chỗ để thấy và kiểm widget của mình |
| `Sm2Scheduler` và `Sm2DailyLimit` (US-24a) | Thịnh | Ngày 9 | US-24b gọi trực tiếp |
| Danh sách việc (US-17) | Dũng | Ngày 9 | US-18 làm tiếp trên đó |

Trong lúc chờ: Quang Anh làm US-23 trước, rồi dựng màn ôn với bộ lập lịch giả; Thịnh làm lõi `StreakCalculator` bằng unit test.

### Thứ tự gợi ý theo ngày

| Ngày | Việc chính |
|---|---|
| 8 | Sprint Planning ([kickoff-sprint-2.md](kickoff-sprint-2.md)); xử lý việc tồn; viết test đỏ đầu tiên |
| 9 | Xong khung Hôm nay, US-24a, US-17 |
| 10 | Xong US-18; US-23 mở PR; US-12b |
| 11 | Xong US-37. Check-in giữa Sprint (15 phút) |
| 12 | Xong US-24b |
| 13 | Xong US-36 và US-09; đi thử "một ngày học" trên link thật, sửa lỗi |
| 14 | Sprint Review, Hiếu nghiệm thu theo AC, Retrospective |

## Sprint 3 chi tiết

### Issue và spec

| US | Người | SP | Issue | Spec | Hạn nội bộ |
|---|---|---|---|---|---|
| US-13 Plan (kế hoạch học) | Hiếu | 3 | #103 | [spec](../specs/US-13-plans.md) | **Must**, xong trước hết Ngày 16 |
| US-14 Lặp lịch hàng tuần | Hiếu | 3 | #104 | [spec](../specs/US-14-weekly-recurrence.md) | trước Feature Freeze Ngày 18 |
| US-05 Cài đặt cá nhân | Quang Anh | 2 | #105 | [spec](../specs/US-05-personal-settings.md) | trước Feature Freeze Ngày 18 |
| US-25 Ôn tất cả đến hạn | Quang Anh | 2 | #106 | [spec](../specs/US-25-review-all-due.md) | trước Feature Freeze Ngày 18 |
| US-06 Sao lưu và khôi phục | Thịnh | 3 | #107 | [spec](../specs/US-06-backup-restore.md) | trước Feature Freeze Ngày 18 |
| US-32 Thư viện nhạc | Dũng | 2 | #108 | [spec](../specs/US-32-music-library.md) | xong Ngày 16 (chặn US-33, US-34) |
| US-33 Trình phát nhạc | Dũng | 3 | #109 | [spec](../specs/US-33-music-player.md) | trước Feature Freeze Ngày 18 |
| US-34 Playlist gợi ý | Dũng | 1 | #110 | [spec](../specs/US-34-suggested-playlists.md) | trước Feature Freeze Ngày 18 |

### Việc tồn từ Sprint 2 (đóng ngay Ngày 15)

| Issue | Việc | Người |
|---|---|---|
| #76 | US-18 Việc cần làm (Must — chặn phần nối tiến độ việc của US-13) | Dũng |
| #98 | UI Refactor Bộ thẻ và màn Ôn thẻ SM-2 | Quang Anh |
| #99 | UI Refactor Việc cần làm và Tập trung | Dũng |

### Việc nền phải xong sớm

| Việc | Người | Trước | Vì sao |
|---|---|---|---|
| Đóng US-18 (#76) và chốt port `IPlanTaskPort` | Dũng | Ngày 15 | US-13 cần đọc tiến độ việc và xóa việc khi `tasks=delete` |
| Port `IPlanLookup` và lõi CRUD của US-13 | Hiếu | Ngày 16 | Mục Must cuối cùng; form việc US-18 dùng `IPlanLookup` để chọn Plan |
| Xác nhận OQ4 và cập nhật [ADR-0010](../adr/0010-youtube-music.md) | Dũng, Thịnh | Ngày 15 | Chốt điều khoản YouTube trước khi code US-33 |

### Thứ tự gợi ý theo ngày

| Ngày | Việc chính |
|---|---|
| 15 | Sprint Planning ([kickoff-sprint-3.md](kickoff-sprint-3.md)); đóng `#76` (US-18); Hiếu làm US-13; Quang Anh làm US-25; Thịnh làm US-06; Dũng chốt OQ4 |
| 16 | Xong US-13 (100% Must hoàn tất); Dũng xong US-32; Quang Anh xong US-25, sang US-05 |
| 17 | Hiếu làm US-14 (Thịnh review DST/múi giờ); Dũng làm US-33 và US-34; Thịnh xong US-06 |
| 18 | Hoàn thiện và merge các PR còn lại; **Feature Freeze chiều Ngày 18** |
| 19 đến 20 | Sửa lỗi toàn hệ thống, chạy thử toàn bộ luồng trên link Render thật, kiểm tra cô lập hai không gian và không lỗi Console |
| 21 | Hoàn thiện README, kịch bản demo, diễn tập demo trên link thật và báo cáo đóng góp từ Git |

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
