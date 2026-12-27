# ADR-0013 · Phân tích ảnh tùy chọn ngoài giao dịch

- Trạng thái đã chấp nhận cho thử nghiệm cục bộ
- Ngày 2026-12-27
- Người quyết định là chủ dự án

## Bối cảnh

Màu nền giống nhau có thể khiến hai đồ vật khác nhau được ghép nhầm. Thử nghiệm cần giữ nguyên ngân sách 512 MB, không chi tiền và bảo vệ ảnh riêng.

## Quyết định

Dùng cổng IVisionPort của reports. composition_root nối bộ chuyển đổi OpenRouter của matching khi cấu hình hợp lệ. Sau khi lưu thành công, phân tích một bản thu nhỏ đã được đồng ý bên ngoài giao dịch. Khóa lại tin và kiểm tra phiên bản trước khi ghi thuộc tính vào hàng ảnh. Sau đó phát sự kiện ghép tin. Áp dụng [đặc tả](../specs/CR-02-free-vision.md) cho cả chấm trực tuyến và đo ngoại tuyến.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Hạn chế |
|---|---|---|
| Chỉ tính cục bộ | Riêng tư, tái lập | Khó nhận biết loại vật trên cùng nền |
| [Gemma 4 31B miễn phí](https://openrouter.ai/google/gemma-4-31b-it:free) | Hỗ trợ ảnh, [giới hạn giá từng thành phần](https://openrouter.ai/docs/guides/routing/provider-selection) | Hạn mức dùng chung, có thể lưu ảnh, kết quả có thể thay đổi |
| API Gemini trực tiếp | Hỗ trợ ảnh | [Phụ thuộc thanh toán dự án](https://ai.google.dev/gemini-api/docs/billing) |

## Hệ quả

Mỗi tin đồng ý có thể chậm thêm khi đăng. [Thông tin khóa](https://openrouter.ai/docs/api/reference/limits) chỉ chứng minh một phần điều kiện chi phí. Chủ tài khoản phải xác nhận phần còn lại, gồm không liên kết thanh toán, tự nạp hoặc BYOK. Không có cam kết giá tương lai. Không có bộ phát hiện thông tin cá nhân tự động, người đăng phải duyệt ảnh. Dữ liệu miễn phí có thể được lưu và dùng cải thiện mô hình.

## Phương án dự phòng

Tắt cờ kích hoạt, khởi động lại và tính lại bằng phiên bản nền. Không đổi nhà cung cấp. Không yêu cầu khóa để vận hành ứng dụng thông thường.
