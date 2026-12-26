# ADR-0011. Tính pHash bằng Pillow và NumPy trong môi trường triển khai

- Trạng thái đã chấp nhận
- Ngày 2026-12-26
- Người quyết định là chủ kho

## Bối cảnh

[ADR-0007](0007-lightweight-matching-and-onnx-strategy.md) quy định ba tín hiệu ảnh. Khi giải phụ thuộc trên Linux với Python 3.12, ImageHash 5.0.3 yêu cầu SciPy. R10 loại SciPy khỏi container 512 MB.

## Quyết định

US-09 tính pHash 64 bit bằng Pillow và NumPy. Dùng ảnh xám 32×32, biến đổi cosin rời rạc loại II trên hai trục, lấy khối 8×8 tần số thấp và so sánh từng giá trị với trung vị của khối. Đóng gói theo thứ tự hàng. Giữ nguyên hiệu chỉnh theo khoảng cách Hamming và tỷ trọng pHash 0,10 trong điểm ảnh. Không đổi HSV, HOG-lite hoặc ngưỡng matching.

ImageHash chỉ dùng để tạo dữ liệu đối chứng ngoại tuyến khi cần. Không đưa ImageHash, SciPy hoặc ONNX Runtime vào tập phụ thuộc mặc định hoặc ảnh triển khai.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Cài ImageHash trên Render | Dùng trực tiếp hàm đối chứng | Kéo theo SciPy, vi phạm R10 |
| Pillow và NumPy | Tái sử dụng hai gói sẵn có | Phải kiểm tra thứ tự bit, cách lấy trung vị và sai số số học |

## Hệ quả

US-09 phải đối chiếu mã 64 bit trên ảnh cố định, bao gồm ảnh đồng màu và ảnh có biên. Kiểm tra riêng quy tắc bằng trung vị, thời gian xử lý và cách lưu 16 chữ số hệ mười sáu. CI kiểm tra cả phụ thuộc gián tiếp trong ảnh Docker.

## Phương án dự phòng

Nếu mã không khớp mẫu đối chứng, giữ bộ tính đặc trưng ảnh ngoài bản phát hành và sửa sai lệch trước khi chạy benchmark. Không thay đổi nhãn hoặc ngưỡng để che sai số.
