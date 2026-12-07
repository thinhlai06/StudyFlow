# 02. Chân dung học sinh và pain point

> **Lưu ý:** các chân dung dưới đây là **giả định của nhóm**, suy ra từ ý tưởng cốt lõi của sản phẩm, **chưa được kiểm chứng với người dùng thật**. Hiếu (PO) cần rà và chỉnh. Nếu có phỏng vấn hay khảo sát, hãy cập nhật tài liệu này.

## Chân dung

### Học sinh ôn thi, nhiều môn

- **Bối cảnh:** học nhiều môn cùng lúc, có bài tập và kiểm tra rải rác theo tuần.
- **Việc cần làm:** biết hôm nay phải làm gì, xếp thời gian học theo môn, không quên hạn nộp.
- **Công cụ đang dùng (giả định):** lịch của điện thoại, ghi chú hoặc sổ tay, ứng dụng to-do riêng.

### Học sinh học thuộc (từ vựng, định nghĩa, công thức)

- **Bối cảnh:** cần nhớ lượng lớn nội dung, hay ôn dồn sát ngày thi.
- **Việc cần làm:** ôn đều mỗi ngày theo lặp lại ngắt quãng, biết hôm nay có bao nhiêu thẻ đến hạn.
- **Công cụ đang dùng (giả định):** ứng dụng thẻ kiểu Anki tách biệt với lịch và to-do.

### Học sinh dễ xao nhãng

- **Bối cảnh:** hay bị cuốn vào mạng xã hội hoặc video khi học.
- **Việc cần làm:** có nhịp học rõ ràng (Pomodoro), nghe nhạc mà không phải mở YouTube, thấy tiến bộ để giữ thói quen.
- **Công cụ đang dùng (giả định):** đồng hồ Pomodoro và nhạc ở ứng dụng khác.

## Pain point và tính năng đáp ứng

| Pain point (giả định) | Hệ quả | Tính năng đáp ứng |
|---|---|---|
| Mỗi công cụ một nơi, dữ liệu không liên thông | Phải nhập và nhìn nhiều chỗ; số giờ học không thống nhất | `StudyLog` dùng chung (US-27), trang Hôm nay (US-36) |
| Không biết hôm nay làm gì trước | Bỏ sót việc, trễ hạn | Trang Hôm nay, lịch, danh sách việc có hạn và ưu tiên (US-11, 17, 18, 36) |
| Lập kế hoạch dài hạn nhưng không theo dõi được tiến độ | Bỏ dở kế hoạch | Plan có thanh tiến độ và số ngày còn lại (US-13) |
| Ôn dồn, quên nhanh | Học xong không nhớ | Thẻ SM-2 với 4 mức và hạn mức mỗi ngày (US-24a/b) |
| Khó giữ thói quen học đều | Bỏ ngày học | Streak và nhắc "còn X phút để giữ chuỗi" (US-37) |
| Dễ xao nhãng khi học | Mất tập trung | Pomodoro (US-28), nhạc trong trang Tập trung (US-32, 33) |
| Ngại đăng ký, lo lộ dữ liệu cá nhân | Không dùng thử | Không đăng nhập, dữ liệu ẩn danh theo cookie (US-02) |
| Đổi máy hoặc xóa cookie là mất dữ liệu | Mất công | Sao lưu/Khôi phục JSON (US-06), mã chuyển máy (US-10) |

## Câu hỏi mở liên quan

- OQ2: ngoài trang Hôm nay, học sinh muốn thấy KPI tuần hay biểu đồ nhất? Người quyết định: Hiếu (PO), trước Planning Sprint 3. Xem [03-scope-non-goals.md](03-scope-non-goals.md) (US-38, US-39 đang ở Backlog).
