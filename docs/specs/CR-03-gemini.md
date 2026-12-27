# CR-03 · Đối chứng ảnh Gemini cục bộ

[Issue #204](https://github.com/thinhlai06/StudyFlow/issues/204) sau [CR-02](CR-02-free-vision.md). [ADR-0014](../adr/0014-gemini-benchmark.md) giới hạn thay đổi ở phép đo. Không đổi API, cơ sở dữ liệu, giao diện, quyền riêng tư hoặc nhà cung cấp của ứng dụng.

## AC1. Người chạy xác nhận chi phí

Dùng `python -m evaluation.gemini` từ gốc kho. Mặc định ngoại tuyến. Chỉ `--live --confirm-free-tier` mới cho đọc GEMINI_API_KEY từ tệp thường .env.vision.local ngoài Git. Không nhận khóa qua tham số, môi trường tiến trình hoặc cấu hình OpenRouter. Từ chối khi thiếu khóa, thiếu xác nhận, chạy trên CI, Render, môi trường khác local hoặc dùng kho ảnh khác local.

Trước mỗi lần chạy thật, đối chiếu đúng khóa ở [AI Studio](https://aistudio.google.com/api-keys), kiểm tra Free tier chưa gắn thanh toán, [hạn mức](https://aistudio.google.com/rate-limit) và [giá Standard](https://aistudio.google.com/docs/pricing#gemini-3.5-flash-lite) miễn phí cả đầu vào lẫn đầu ra. Cờ xác nhận áp dụng cho một lần chạy, bao gồm quyền chuyển 26 ảnh công khai cho Google. Nếu chưa chắc bất kỳ điều kiện nào, chỉ chạy ngoại tuyến. Google có thể dùng dữ liệu miễn phí để cải thiện sản phẩm.

## AC2. Dữ liệu tối thiểu

Kiểm tra hai tập bất biến, chốt thêm dấu kiểm trên chính 26 ảnh trong bộ nhớ trước khi gọi. Giữ danh sách ảnh và câu lệnh CR-02. Mỗi POST chỉ gửi một ảnh JPEG cạnh dài tối đa 384 px đã bỏ siêu dữ liệu, câu lệnh và cấu hình đầu ra. Cấm tên tệp, URL, nhãn, văn bản tin, ảnh riêng, ảnh nhạy cảm và bằng chứng. Chỉ nhận đủ bốn thuộc tính hợp lệ trong từ vựng đóng. Không lưu phản hồi thô.

## AC3. Giới hạn và dừng

Chỉ dùng gemini-3.5-flash-lite Standard qua HTTPS generateContent, không công cụ, chuyển hướng, đổi model hay thử lại. Tối đa 26 lượt tuần tự, nghỉ 4,2 giây giữa hai lượt. Dừng khi lỗi HTTP, hết thời gian hoặc kết quả sai. Chỉ thông báo loại lỗi an toàn, giữ kết quả đã nhận. Không ghi khóa, yêu cầu hoặc phản hồi vào log. Tách tệp .worktrees/cr03-gemini-cache.json và khóa bộ nhớ đệm theo model, câu lệnh, phiên bản xử lý và nội dung. `--replay` đọc lại mà không cần khóa hay mạng.

## AC4. Báo cáo

Giữ R8, công thức AC3 của CR-02, 80 văn bản nền và ngưỡng 0,55. Chạy cả v1.0 và v1.1 trên đủ 36 và 12 cặp. Báo số ảnh, số cặp áp dụng, TP/FP/FN/TN, Precision, Recall, F1, Accuracy và chênh lệch điểm phần trăm. Giữ điểm nền cho cặp thiếu dữ liệu. Nếu không có cặp áp dụng, để trống kết quả kết hợp và chênh lệch. Kiểm thử hoàn toàn ngoại tuyến. Ghi rõ độ phủ thực tế khi có kết quả.
