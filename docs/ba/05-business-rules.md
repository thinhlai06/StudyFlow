# 05. Quy tắc nghiệp vụ dùng chung (R1 đến R10)

Hợp đồng dùng chung giữa các module. Nguồn: kế hoạch StudyFlow v5.1 (sheet 7). **Thay đổi bất kỳ quy tắc nào phải báo ở Daily** và cập nhật tài liệu này, spec liên quan, và test bắt buộc tương ứng.

| Mã | Tên | Áp dụng cho |
|---|---|---|
| R1 | Cô lập dữ liệu | Tất cả module |
| R2 | Thời gian & múi giờ | Lịch, StudyLog, Streak, Thẻ |
| R3 | Ngày học | Streak, Thẻ, Hôm nay |
| R4 | StudyLog là nguồn số liệu | US-27, US-28, US-24a/b, US-37, US-38–US-39 |
| R5 | Streak | US-37 |
| R6 | Lịch ôn SM-2 (biến thể kiểu Anki) | US-24a/b |
| R7 | Hạn mức mỗi ngày | US-24a/b, US-25 |
| R8 | Lặp lịch (phạm vi bản này) | US-14 |
| R9 | Giới hạn tài nguyên | US-07 |
| R10 | Nhạc YouTube | US-32, US-33 |

## R1: Cô lập dữ liệu

OwnerId đến từ cookie phía server, không bao giờ từ client. Mọi truy vấn qua Global Query Filter; cấm IgnoreQueryFilters và SQL thô khi chưa có review của Thịnh (SM). OwnerId chỉ lấy qua port ICurrentOwner.

- **Áp dụng cho:** Tất cả module
- **Kiểm thử bắt buộc:** Test hai không gian cho mỗi US có dữ liệu mới.

## R2: Thời gian & múi giờ

Lưu UTC trong DB. Client gửi múi giờ IANA khi vào web lần đầu; hiển thị đổi về giờ địa phương ở client. Mọi tính toán theo ngày dùng hàm chung ToLearningDay(utc, tz).

- **Áp dụng cho:** Lịch, StudyLog, Streak, Thẻ
- **Kiểm thử bắt buộc:** Unit test qua nửa đêm và đổi múi giờ.

## R3: Ngày học

Ngày học = ngày theo múi giờ người dùng, ranh giới 00:00. Phiên vắt qua nửa đêm được tính vào ngày kết thúc.

- **Áp dụng cho:** Streak, Thẻ, Hôm nay
- **Kiểm thử bắt buộc:** Test biên 23:59 và 00:00.

## R4: StudyLog là nguồn số liệu

Mọi phiên học (Pomodoro hoàn tất, phiên ôn thẻ, Stopwatch lưu) ghi một dòng StudyLog với SessionKey duy nhất để không ghi trùng. Streak, KPI, biểu đồ chỉ đọc từ đây.

- **Áp dụng cho:** US-27, US-28, US-24a/b, US-37, US-38–US-39
- **Kiểm thử bắt buộc:** Test ghi trùng cùng SessionKey chỉ có 1 dòng.

## R5: Streak

Một ngày tính khi tổng Minutes trong ngày ≥ ngưỡng (mặc định 10). Hôm nay chưa đạt vẫn giữ chuỗi đến hết ngày. Chuỗi hiện tại = số ngày đạt liên tiếp tính lùi từ hôm nay (hoặc từ hôm qua nếu hôm nay chưa đạt). Không lưu streak, tính lại từ StudyLog.

- **Áp dụng cho:** US-37
- **Kiểm thử bắt buộc:** Test: ngày đầu, bỏ 1 ngày, qua nửa đêm, đổi múi giờ.

## R6: Lịch ôn SM-2 (biến thể kiểu Anki)

Tham số khởi điểm, nhóm có thể chỉnh nhưng phải có test: ease ban đầu 2.5, tối thiểu 1.3. Thẻ mới: Good lần 1 → 1 ngày, lần 2 → 6 ngày; Easy lần đầu → 4 ngày. Sau đó interval = làm tròn(interval x ease). Hard: interval x 1.2 và ease − 0.15. Easy: interval x ease x 1.3 và ease + 0.15. Again: về 1 ngày, ease − 0.20, lapses + 1, trạng thái `Learning`, giữ `DueAtUtc = nowUtc` (trong ngày học hiện tại để tiếp tục nằm trong hàng đợi `Đang học` khi thoát giữa phiên miễn bộ thẻ còn hạn mức `reviewPerDay` theo R7), và thẻ quay lại cuối phiên. Easy luôn dài hơn Good ít nhất 1 ngày; khoảng hẹn tính bằng ease trước khi cộng trừ; chi tiết ở [US-24a](../specs/US-24a-sm2-scheduler.md).

- **Áp dụng cho:** US-24a/b
- **Kiểm thử bắt buộc:** xUnit: từng mức, ease chạm đáy, thẻ lapse nhiều lần.

## R7: Hạn mức mỗi ngày

Tối đa 20 thẻ mới và 200 thẻ ôn/ngày/bộ (đổi được). Hàng đợi: thẻ ôn đến hạn trước, thẻ mới sau. Hết hạn mức hiện màn 'Xong hôm nay'.

- **Áp dụng cho:** US-24a/b, US-25
- **Kiểm thử bắt buộc:** Test đếm theo ngày học.

## R8: Lặp lịch (phạm vi bản này)

Chỉ lặp hàng tuần theo các thứ chọn + ngày kết thúc. Sửa/xóa áp dụng cho cả chuỗi. Mở rộng chuỗi ở server theo khoảng start/end.

- **Áp dụng cho:** US-14
- **Kiểm thử bắt buộc:** Test chuỗi qua đổi giờ mùa hè và múi giờ.

## R9: Giới hạn tài nguyên

Trần mỗi không gian: 5.000 thẻ, 2.000 sự kiện, 1.000 việc, 50 mục nhạc. Rate limit endpoint ghi/nhập hàng loạt. Dọn không gian không hoạt động quá 180 ngày.

- **Áp dụng cho:** US-07
- **Kiểm thử bắt buộc:** Test chạm trần trả lỗi thân thiện.

## R10: Nhạc YouTube

Chỉ nhận link video/playlist; tách ID bằng regex và tự dựng URL, không fetch URL do người dùng gửi (chống SSRF). Player luôn hiển thị, không che/ẩn. Trình phát chỉ ở trang Tập trung vì ứng dụng MVC tải lại trang khi điều hướng. OwnerId chỉ lấy qua port ICurrentOwner.

- **Áp dụng cho:** US-32, US-33
- **Kiểm thử bắt buộc:** Test regex với link rút gọn, link có tham số, link sai.
