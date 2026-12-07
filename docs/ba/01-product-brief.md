# 01. Product brief

## Tầm nhìn

**StudyFlow** là ứng dụng web giúp học sinh quản lý thời gian và ghi nhớ kiến thức. Mở link là dùng, **không đăng ký, không đăng nhập**. Mỗi trình duyệt có một không gian dữ liệu ẩn danh riêng nhờ cookie (US-02).

## Ý tưởng cốt lõi

Học sinh thường dùng nhiều công cụ rời rạc: lịch, danh sách việc, thẻ ghi nhớ kiểu Anki, đồng hồ Pomodoro, nhạc tập trung, ứng dụng đếm chuỗi ngày học. StudyFlow gom các công cụ này vào một nơi và cho chúng **dùng chung dữ liệu**: học một phiên thì tự cộng vào streak, thống kê và lịch; thẻ đến hạn hiện ngay ở trang Hôm nay.

Nguồn dữ liệu chung đó là `StudyLog` (R4): mọi phiên học (Pomodoro, ôn thẻ, Stopwatch) ghi một dòng, và streak, KPI, biểu đồ chỉ đọc từ đây.

## Vòng lặp sản phẩm

```
Lên kế hoạch  →  Tập trung  →  Ghi nhớ  →  Nhìn lại
(Lịch, Plan,     (Pomodoro,    (Thẻ SM-2)   (Streak, Hôm nay,
 To-do)           nhạc)                      thống kê)
```

| Giai đoạn | Tính năng | Epic |
|---|---|---|
| Lên kế hoạch | Lịch Ngày/Tuần/Tháng, sự kiện, Plan, lặp hàng tuần, danh sách việc | E2, E3 |
| Tập trung | Pomodoro, nhạc YouTube dán link, StudyLog | E5 |
| Ghi nhớ | Bộ thẻ, nhập hàng loạt, ôn thẻ SM-2 với 4 mức | E4 |
| Nhìn lại | Trang Hôm nay, Streak, thống kê tuần | E6 |

Nền tảng chung (không gian ẩn danh, deploy, môn học, cài đặt, sao lưu) thuộc E1.

## Loại ứng dụng

- Web app, giao diện **tiếng Việt**, thiết kế cho laptop (từ 1024px), **không** tối ưu cho điện thoại. Không làm PWA.
- Dữ liệu ẩn danh theo cookie. Khi cookie mất thì không gian mất, thay thế bằng Sao lưu/Khôi phục JSON (US-06) và mã chuyển máy (US-10, Could).
- Nhắc nhở chỉ hoạt động khi trang đang mở.

## Phạm vi và nguồn lực

- 40 user story (42 dòng backlog), 98 SP. Cam kết 17 US Must (49 SP). Chi tiết: [03-scope-non-goals.md](03-scope-non-goals.md), [04-user-stories.md](04-user-stories.md).
- Sprint 0 (setup) cộng 3 Sprint x 7 ngày. 4 thành viên, mỗi người 3 giờ mỗi ngày.

## Chỉ số thành công của dự án

Thang tự đánh giá nội bộ của nhóm (không phải rubric của giảng viên), 100 điểm:

| Tiêu chí | Trọng số |
|---|---|
| Sản phẩm chạy trên link thật và hoàn thành Must | 40% |
| Chất lượng kỹ thuật và bảo mật dữ liệu ẩn danh | 20% |
| Trải nghiệm và thiết kế | 15% |
| Demo và tài liệu | 15% |
| Quy trình và đóng góp | 10% |

**Điều kiện tối thiểu để "Đạt":** US-01, 02, 03, 24a/b, 27, 28 chạy trên link thật và cả 4 thành viên có PR được merge.

| Mức | Dấu hiệu chính |
|---|---|
| Đạt | Link chạy được, vòng lặp lõi dùng được; ít nhất 12/17 US Must. |
| Tốt | 17/17 US Must trên link thật đúng AC; Hôm nay, Streak, ôn thẻ SM-2 chạy trơn tru; test hai không gian ẩn danh, unit test SM-2 và Streak. |
| Xuất sắc | Must cộng ít nhất 3 Should (ví dụ Sao lưu, Nhạc, Lặp lịch); không lỗi khi demo; kiến trúc hexagonal sạch. |

## Ràng buộc chính

- Triển khai miễn phí: Render (Web Service, Docker) và Neon (PostgreSQL). Dịch vụ ngủ sau khoảng 15 phút không truy cập, mở lại mất khoảng 1 phút (xem `docs/architecture/deployment.md`, tạo ở S0-08).
- .NET 10 LTS, kiến trúc hexagonal, spec-driven (xem [AGENTS.md](../../AGENTS.md)).
- Dữ liệu của người dùng phải tách biệt hoàn toàn giữa các không gian (R1).
