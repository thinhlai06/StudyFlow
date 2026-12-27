# CR-02 · Ghép tin với thuộc tính ảnh tùy chọn

[Issue #202](https://github.com/thinhlai06/StudyFlow/issues/202) sau US-04, US-05, US-09, US-19 và US-21. Người đăng có thể cho phân tích một ảnh đồ vật để tìm vật tương tự trong bản chạy cục bộ. Xem [ADR-0013](../adr/0013-free-vision.md).

## AC1. Phạm vi và chi phí

- Chỉ dùng khi chạy cục bộ với kho ảnh cục bộ, chiến lược nhẹ, bật rõ ràng, có khóa máy chủ và xác nhận tài khoản chưa gắn thanh toán, chưa mua tín dụng, không tự nạp, không BYOK. Mặc định tắt, khóa cứng ở demo, production và CI. Không tự đọc khóa khi chạy kiểm thử.
- Trước mỗi ảnh kiểm tra GET /key (Free, chi phí và BYOK bằng 0, còn hạn mức) và danh mục endpoint của đúng mô hình, yêu cầu hỗ trợ ảnh và giá bằng 0. Chỉ gửi đến Google AI Studio qua OpenRouter với google/gemma-4-31b-it:free, max_price bằng 0 cho prompt, completion, image, request. Cấm đổi tuyến, công cụ và thử lại tự động.
- Một lượt tại một thời điểm, cách nhau ít nhất 3,1 giây giữa các lần suy luận, tối đa 48 lượt mỗi tiến trình. Khi bận, thiếu điều kiện, lỗi HTTP, hết thời gian hoặc dữ liệu không hợp lệ, giữ điểm cục bộ. Dừng gọi tiếp khi lỗi tài khoản, giá, 402 hay 429. Không ghi log yêu cầu, phản hồi hay khóa.

## AC2. Quyền riêng tư

- GET /api/v1/catalog/categories có thể trả visionAvailable cho năm nhóm cho phép. POST /api/v1/reports nhận visionConsent mặc định false. Chỉ khi người đăng đánh dấu cho ảnh đầu tiên, xác nhận ảnh đồ vật không có thông tin cá nhân, ảnh công khai không bị làm mờ và danh mục hợp lệ mới được gửi sau khi tạo tin thành công. Cấm cả LOST và FOUND thuộc nhóm thiết bị điện tử, ví tiền, giấy tờ. Kiểm tra lại ở máy chủ. Không bao giờ gửi ghi chú, tên tệp, nhãn, liên kết, ảnh riêng hay ảnh xác minh.
- Chỉ gửi bản thu nhỏ tối đa 384 px, bỏ siêu dữ liệu. Lưu bốn thuộc tính thuộc bộ từ vựng đóng (loại vật, màu, chất liệu, họa tiết), không nhận văn bản tự do. Không trả thuộc tính trong DTO. Đổi nhóm, bật làm mờ, xóa ảnh hoặc dọn dữ liệu theo R9 phải loại bỏ thuộc tính. Không gửi lại khi sửa, thêm ảnh, tính lại hoặc xử lý sự kiện. Không giữ giao dịch khi gọi mạng. Lỗi phân tích không làm mất tin.
- Trên cả hai biểu mẫu, ẩn khi không đủ điều kiện, mặc định bỏ chọn, đổi ảnh đầu hoặc danh mục phải xin lại. Nêu khả năng nhà cung cấp lưu và dùng ảnh cho huấn luyện. Không thể thu hồi ảnh đã gửi từ phía nhà cung cấp.

## AC3. Đối chiếu

- Không thay đổi v1.0, v1.1 hay R8. Dùng mã riêng v1.0+vision hoặc v1.1+vision khi bật để tách kết quả lưu sẵn. Chỉ thay điểm từng cặp ảnh đủ dữ liệu trước bước lấy hai điểm tốt nhất. Gọi L là điểm ảnh nhẹ, A là tỷ lệ trùng có trọng số trên các thuộc tính hai bên cùng biết. Trọng số loại vật 4, màu 3, chất liệu 2 và họa tiết 1. Cần ít nhất hai thuộc tính so được, loại bỏ unknown kể cả khi hai bên cùng unknown.
- Điểm ảnh thử nghiệm bằng 0,5 L + 0,5 A. Nếu không đủ dữ liệu thì trả nguyên L. Giữ nguyên các cổng, ngưỡng 0,55, trọng số tín hiệu, cách làm tròn và phân quyền. Không dùng kết quả này để xác minh quyền sở hữu.

## AC4. Đo lường

Chạy python -m evaluation.vision trên 36 cặp gốc và 12 cặp giữ lại, kiểm dấu kiểm trước mọi cuộc gọi. Mặc định ngoại tuyến. Chỉ dùng --live với ảnh công khai đã duyệt. Dùng cùng bộ chấm với ứng dụng, cùng 80 văn bản nền. Chốt công thức trước khi đo. Tách v1.0 và v1.1, báo số ảnh, số cặp được áp dụng, TP/FP/FN/TN, Precision, Recall, F1, Accuracy cùng chênh lệch điểm phần trăm trên toàn tập. Khi không có cặp đủ điều kiện, ghi chưa đo được. Không điều chỉnh theo nhãn hoặc loại cặp thất bại khỏi mẫu số.

## AC5. Kiểm chứng

Kiểm thử ngoại tuyến bằng HTTP giả lập, PostgreSQL cục bộ, kiểm thử hồi quy, kiến trúc, giao diện hai kích thước, Redocly, lint, build và kiểm tra biểu tượng. Chưa triển khai hay bật trên Render.
