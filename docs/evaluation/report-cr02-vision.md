# CR-02 · Đóng góp của thuộc tính ảnh vào ghép tin

## Phạm vi phép đo

Chạy trên máy cục bộ, ngưỡng 0,55, 80 văn bản nền. Đã kiểm dấu kiểm của cả hai tập. Đây là phép đo lại đường cơ sở và phân tích khoảng điểm. **Chưa có kết quả từ API**. Không suy diễn mức cải thiện từ dữ liệu kiểm thử giả lập.

| Tập | Phiên bản nền | TP | FP | FN | TN | Precision | Recall | F1 | Accuracy |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 36 gốc | v1.0 | 13 | 11 | 1 | 11 | 54,17% | 92,86% | 68,42% | 66,67% |
| 36 gốc | v1.1 | 13 | 8 | 1 | 14 | 61,90% | 92,86% | 74,29% | 75,00% |
| 12 giữ lại | v1.0 | 6 | 6 | 0 | 0 | 50,00% | 100% | 66,67% | 50,00% |
| 12 giữ lại | v1.1 | 6 | 2 | 0 | 4 | 75,00% | 100% | 85,71% | 83,33% |

## Độ phủ và giới hạn diễn giải

Đã xem 48 ảnh. Chỉ dùng ảnh đồ vật công khai từ DreamBooth được liệt kê trong [nguồn ảnh gốc](labelled-pairs-schema.md) và [nguồn ảnh giữ lại](matching-evaluation-protocol.md). Loại hai ảnh thiết bị điện tử. Giữ 20 ảnh OCTScenes có giấy phép phi thương mại trên máy vì chưa xác minh được việc tái sử dụng bởi nhà cung cấp. Nhãn, tên tệp, văn bản và đường dẫn không tham gia yêu cầu suy luận.

| Tập | Ảnh có thể gửi | Cặp có hai ảnh hợp lệ | Cặp qua cổng ngữ cảnh | Cặp đã dùng API |
|---|---:|---:|---:|---:|
| 36 gốc | 14/24 | 11 | 10 | 0 |
| 12 giữ lại | 12/24 | 6 | 6 | 0 |

EN-05 bị loại bởi thời gian bất kể điểm ảnh. Sáu cặp đủ điều kiện trong tập giữ lại đều là cặp dương. Vì thế tập này không kiểm tra được khả năng giảm ghép nhầm bằng thuộc tính ảnh. Các cặp khác vẫn được tính bằng thuật toán nền.

Với mỗi cặp đủ điều kiện (một ảnh mỗi bên), thay phần tương đồng thuộc tính lần lượt bằng 0 rồi 1. Điểm tổng không giảm theo độ tương đồng khi các tín hiệu khác không đổi. Chỉ P-07 có khoảng điểm cắt ngưỡng, từ 0,49346 đến 0,61846 ở v1.0 và từ 0,49336 đến 0,61836 ở v1.1. Nếu P-07 đổi từ bỏ sót thành đúng, Accuracy tăng tối đa 1/36, tức **2,78 điểm phần trăm** trên tập gốc. Tập giữ lại không có cặp nào có thể đổi phân loại. Đây là **giới hạn toán học theo công thức đã chốt**, không đánh giá khả năng nhận dạng của mô hình, điểm liên tục hoặc thay đổi thứ hạng. Cần thêm cặp âm khó đủ quyền sử dụng trước khi cân nhắc triển khai.

## Cách chạy lại

Từ gốc kho sau khi cài backend, chạy `python -m evaluation.vision` để đối chiếu ngoại tuyến, không đọc khóa. Các trường hybrid và delta_pp bằng null nếu không có cặp nào được chấm kết hợp. Khi có dữ liệu, so sánh từng phiên bản với chính nó trên toàn tập. delta_pp tính bằng 100 lần chênh lệch tỷ lệ.

Chỉ dùng `python -m evaluation.vision --live` sau khi chủ tài khoản xác nhận đầy đủ [điều kiện miễn phí](../adr/0013-free-vision.md) và đồng ý chuyển các ảnh trên. Đặt OPENROUTER_API_KEY cùng VISION_FREE_ACCOUNT_CONFIRMED=true trong .env.vision.local ngoài Git. Không bật tự nạp hay mua tín dụng. Kiểm tra [hạn mức hiện hành](https://openrouter.ai/docs/api/reference/limits) trước phép đo. Phiên bản miễn phí có thể bị thu hồi.

Lệnh --live ghi dần bốn thuộc tính hợp lệ theo dấu kiểm nội dung, mô hình và câu lệnh tại .worktrees/cr02-vision-cache.json. Chạy `python -m evaluation.vision --replay` để tính lại từ bộ nhớ đệm mà không gọi mạng. Không gửi lại ảnh đã lưu thành công. Mô hình từ xa có thể thay đổi giữa các lần chạy độc lập.

Để thử giao diện cục bộ, đặt cùng hai biến vào môi trường tiến trình backend và thêm VISION_ENABLED=true, APP_ENV=local, STORAGE_BACKEND=local. Chạy migration đến head trước khi khởi động. Giữ cấu hình mặc định trên Render và CI. Mỗi lần đăng phải đồng ý riêng cho đúng ảnh. Tắt VISION_ENABLED và khởi động lại để quay về chấm cục bộ.
