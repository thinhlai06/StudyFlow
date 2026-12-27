# CR-04 · Giảm gợi ý khi mô tả công khai mâu thuẫn

Ngày 27/12/2026, #207. Tiếp nối US-21 AC3. Một cặp có mô tả gần giống, cùng khu vực và thời gian có thể vượt 0,55 ngay cả sau khi trừ 0,20. Mục tiêu là giảm số lần gợi ý sai mà không tăng bỏ sót trên từng tập đánh giá.

## Tiêu chí chấp nhận

1. Chiến lược v1.2 dùng chính văn bản công khai, từ điển, phân cấp màu, đặc trưng, trọng số và điểm sau phạt của v1.1. Nếu cả hai tin có tập hãng hoặc màu khác rỗng và rời nhau, chặn trên ở 0,45 như cổng văn bản R8. Không cộng dồn mức phạt. Giữ điểm v1.1 nếu không có xung đột, khi mô tả không chắc chắn hoặc phủ định (ví dụ “không rõ”, “có thể”, “không phải”). Không dùng các từ đa nghĩa như “ghi chú”, “cam kết” hoặc “den” không có dấu chỉ màu làm căn cứ duy nhất để chặn. Màu chung và màu con tương thích, nhiều màu có phần giao không xung đột. Chỉ so sánh tiêu đề và mô tả công khai, tuyệt đối không đọc ghi chú riêng, nhãn, tên tệp hoặc mã cặp.
2. Chạy `python -m evaluation.conflicts` từ gốc kho và ghi kết quả vào [báo cáo](../evaluation/report-cr04.md). Đối chiếu dấu kiểm dữ liệu, giữ ngưỡng 0,55 và tách riêng 36 cặp gốc với 12 cặp CR-01. Chỉ đề xuất v1.2 cho demo khi FP giảm và FN không tăng so với v1.1 ở **từng tập**. Không hiệu chỉnh theo tập giữ lại, không coi 12 cặp đã dùng trước đó là mẫu mới. Giữ nguyên các báo cáo lịch sử.
3. Chọn bằng `MATCH_SCORER_VERSION=v1.2`. Qua cùng cổng chấm điểm cho sự kiện đăng tin, tính lại, gợi ý và kiểm duyệt. Tin dưới ngưỡng không phát thông báo. Chỉ đọc hàng cùng phiên bản. Phần thử nghiệm nhận diện ảnh CR-02 vẫn chỉ ở local, mặc định tắt. Không thêm API, migration, phụ thuộc hay dịch vụ. Kiểm thử hồi quy điểm, dữ liệu riêng, lấy lại danh sách và phiên bản cũ.

## Vận hành và hoàn tác

Triển khai demo với chiến lược ảnh nhẹ. Nếu nhận thấy bỏ sót do mô tả phụ kiện hoặc màu người dùng nhớ sai, trả biến phiên bản về v1.1 hoặc v1.0 rồi khởi động lại. Tin cũ phải chọn tính lại để thấy kết quả theo phiên bản mới. Không chạy tính lại hàng loạt. Giữ bộ đếm đặc trưng gốc, cờ đã ẩn và cơ chế chống thông báo trùng. Không suy rộng kết quả mẫu nhỏ thành cam kết độ chính xác ngoài thực tế.
