# 03. Phạm vi và ngoài phạm vi

Phạm vi theo MoSCoW lấy từ backlog (xem [04-user-stories.md](04-user-stories.md)). Thời gian làm là Sprint 0 (setup) cộng 3 Sprint x 7 ngày = 21 ngày, 4 người, mỗi người 3 giờ mỗi ngày.

## Must: 17 US (19 dòng), 49 SP

Cam kết phải xong. Điều kiện tối thiểu để đạt: US-01, 02, 03, 24a/b, 27, 28 chạy trên link thật và cả 4 thành viên có PR được merge.

- US-01 Nền tảng dự án (3 SP, Sprint 0, Thịnh (SM))
- US-02 Không gian ẩn danh (3 SP, Sprint 1, Thịnh (SM))
- US-03 Deploy Docker (Render + Neon) (3 SP, Sprint 1, Thịnh (SM))
- US-04 Môn học (2 SP, Sprint 1, Thịnh (SM))
- US-11 Xem lịch Ngày/Tuần/Tháng (2 SP, Sprint 1, Hiếu (PO))
- US-12a Sự kiện CRUD bằng form (3 SP, Sprint 1, Hiếu (PO))
- US-12b Kéo thả và cảnh báo trùng giờ (2 SP, Sprint 2, Hiếu (PO))
- US-13 Plan (kế hoạch học) (3 SP, Sprint 3, Hiếu (PO))
- US-17 Danh sách việc (2 SP, Sprint 2, Dũng (Dev))
- US-18 Việc cần làm (3 SP, Sprint 2, Dũng (Dev))
- US-21 Bộ thẻ (2 SP, Sprint 1, Quang Anh (Dev))
- US-22 Thẻ CRUD (3 SP, Sprint 1, Quang Anh (Dev))
- US-23 Nhập thẻ hàng loạt (2 SP, Sprint 2, Quang Anh (Dev))
- US-24a Bộ lập lịch SM-2 (2 SP, Sprint 2, Thịnh (SM))
- US-24b Phiên ôn thẻ (3 SP, Sprint 2, Quang Anh (Dev))
- US-27 StudyLog (nhật ký học chung) (2 SP, Sprint 1, Dũng (Dev))
- US-28 Pomodoro (3 SP, Sprint 1, Dũng (Dev))
- US-36 Trang Hôm nay (3 SP, Sprint 2, Hiếu (PO))
- US-37 Streak (3 SP, Sprint 2, Thịnh (SM))

## Should đã xếp Sprint: 7 dòng, 16 SP

Mục tiêu kéo giãn, cắt theo thứ tự cắt giảm bên dưới nếu trễ.

- US-05 Cài đặt cá nhân (2 SP, Sprint 3, Quang Anh (Dev))
- US-06 Sao lưu và khôi phục (3 SP, Sprint 3, Thịnh (SM))
- US-14 Lặp lịch hàng tuần (3 SP, Sprint 3, Hiếu (PO))
- US-25 Ôn tất cả đến hạn (2 SP, Sprint 3, Quang Anh (Dev))
- US-32 Thư viện nhạc (2 SP, Sprint 3, Dũng (Dev))
- US-33 Trình phát nhạc (3 SP, Sprint 3, Dũng (Dev))
- US-34 Playlist gợi ý (1 SP, Sprint 3, Dũng (Dev))

## Should còn trong Backlog: 10 dòng, 22 SP

- US-07 Giới hạn tài nguyên và chống lạm dụng (2 SP, Backlog, Thịnh (SM))
- US-08 Dữ liệu mẫu và hướng dẫn nhanh (2 SP, Backlog, Quang Anh (Dev))
- US-09 Giao diện Sáng/Tối (2 SP, Backlog, Quang Anh (Dev))
- US-15 Hạn việc hiện trên lịch (2 SP, Backlog, Hiếu (PO))
- US-19 Xem gộp và lọc việc (2 SP, Backlog, Dũng (Dev))
- US-29 Timer và Stopwatch (2 SP, Backlog, Dũng (Dev))
- US-30 Đồng hồ thu gọn ở mọi trang (2 SP, Backlog, Dũng (Dev))
- US-31 Nhắc nhở (2 SP, Backlog, Dũng (Dev))
- US-38 Tổng quan tuần (KPI) (3 SP, Backlog, Hiếu (PO))
- US-39 Biểu đồ giờ học (3 SP, Backlog, Hiếu (PO))

## Could (Backlog): 6 dòng, 11 SP

- US-10 Mã chuyển máy (2 SP, Backlog, Thịnh (SM))
- US-16 Xuất lịch .ics (2 SP, Backlog, Hiếu (PO))
- US-20 Việc con (checklist) (2 SP, Backlog, Dũng (Dev))
- US-26 Hoàn tác câu trả lời (1 SP, Backlog, Quang Anh (Dev))
- US-35 Âm thanh nền có sẵn (2 SP, Backlog, Dũng (Dev))
- US-40 Thêm nhanh (phím tắt N) (2 SP, Backlog, Thịnh (SM))

## Ngoài phạm vi trong 3 tuần (non-goals)

| Hạng mục | Thay thế hoặc ghi chú |
|---|---|
| Tự động xếp lịch | Người dùng tự lập plan và tự xếp lịch. |
| Tài khoản, đăng nhập, đồng bộ tự động | Thay bằng Sao lưu/Khôi phục JSON (US-06) và mã chuyển máy (US-10, Could). |
| PWA, app di động, giao diện tối ưu cho điện thoại (quyết định 2026-12-07: chỉ làm web cho laptop), nhắc khi đã đóng trang | Nhắc nhở chỉ hoạt động khi trang đang mở (US-31). |
| Tìm bài hát trong ứng dụng | Quota YouTube Data API quá thấp; thay bằng dán link (US-32). |
| GPA, ghi chú nhanh, đính kèm tài liệu | Không thuộc vòng lặp cốt lõi. |
| Ngoại lệ từng buổi của lịch lặp | US-14 chỉ hỗ trợ sửa hoặc xóa cả chuỗi (R8). |
| Nhạc chạy xuyên trang | Trình phát chỉ ở trang Tập trung vì ứng dụng MVC tải lại trang khi điều hướng (R10). |

## Thứ tự cắt giảm khi trễ (cắt từ trên xuống)

| Bậc | Hạng mục cắt | Hậu quả hoặc thay thế | Điều kiện kích hoạt |
|---|---|---|---|
| 1 | US-34 Playlist gợi ý (1 SP) và US-25 Ôn tất cả (2 SP) | Người dùng tự dán link; ôn từng bộ. | Cuối Sprint 2 mà Must của Sprint 2 chưa xong 100%. |
| 2 | US-05 Cài đặt cá nhân (2 SP) | Dùng giá trị mặc định (60 phút, ngưỡng 10 phút, múi giờ tự nhận). | Đầu Sprint 3 còn nợ Must. |
| 3 | US-32 và US-33 Nhạc YouTube (5 SP) | Bỏ trình phát; có thể thay bằng US-35 âm thanh có sẵn. Cũng là bậc cắt nếu điều khoản YouTube không cho phép. | Ngày 15 chưa xong Plan, hoặc điều khoản rủi ro. |
| 4 | US-14 Lặp hàng tuần (3 SP) | Nhập thời khóa biểu thủ công. | Ngày 17 chưa có bản chạy. |
| 5 | US-06 Sao lưu/Khôi phục (3 SP) | Ghi rõ trong giao diện: xóa cookie là mất dữ liệu. | Ngày 18 (Feature Freeze) chưa xong. |
| 6 | Đơn giản hóa Must: bỏ US-12b (kéo thả); US-13 bỏ dải thời hạn trên lịch | Giữ giá trị cốt lõi, giảm thao tác. Tuyệt đối không cắt US-01, 02, 03, 24a/b, 27, 28. | Must trễ quá 3 SP ở Ngày 14. |
