# ADR-0014 · Đo Gemini độc lập trong bộ công cụ đánh giá

- Đã chấp nhận cho phép đo cục bộ ngày 2026-12-27 theo yêu cầu của chủ dự án.

## Bối cảnh

Hai lần đo qua OpenRouter đều gặp HTTP 429 trước khi nhận thuộc tính. Chưa thể kết luận về hiệu quả. Cần kiểm tra một phương án khác trong cùng điều kiện R2, R3, R8, R10.

## Quyết định

Theo [CR-03](../specs/CR-03-gemini.md), dùng lệnh riêng trong evaluation với hợp đồng IVisionPort, chung cách thu nhỏ ảnh và chấm điểm với CR-02. Không nối Gemini vào ứng dụng. Tệp chạy và ảnh thử nghiệm nằm ngoài bản dựng Render. Không thêm thư viện, tài nguyên hay dịch vụ trả phí.

## Phương án đã cân nhắc

| Phương án | Lợi ích | Hạn chế |
|---|---|---|
| OpenRouter | Khóa giá từng thành phần | Tuyến miễn phí có thể quá tải |
| Gemini trực tiếp | Hỗ trợ ảnh và JSON có cấu trúc | [Chi phí phụ thuộc dự án](https://aistudio.google.com/docs/billing) |
| MobileNet cục bộ | Không gửi ảnh ra ngoài | Đo một công thức ảnh khác theo US-20 |

## Hệ quả

CLI không tự xác minh thanh toán từ khóa Gemini. Cờ xác nhận của người chạy không thể khóa giá phía nhà cung cấp. Dừng nếu dự án hay giá không rõ, đối chiếu lại trước mỗi lần chạy. Tắt lưu yêu cầu bằng store=false, vẫn áp dụng [điều khoản dữ liệu miễn phí](https://aistudio.google.com/docs/terms). Không thể thu hồi dữ liệu đã gửi.

## Phương án dự phòng

Dùng chế độ ngoại tuyến hoặc phát lại. Không chuyển tuyến tự động và không thay đổi [ADR-0013](0013-free-vision.md).
