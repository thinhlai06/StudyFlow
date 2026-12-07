# ADR-0003: Docker image chạy trên Render Free Web Service

- Trạng thái: Đề xuất (chờ thử deploy thật ở US-03)
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Cần một link thật, miễn phí, HTTPS, để nhóm demo và Hiếu (PO) nghiệm thu trên bản chạy thật. Ứng dụng đóng gói bằng Docker. Điều khoản và giới hạn đọc từ tài liệu chính thức ngày 2026-12-06 (S0-01), chi tiết ở [deployment.md](../architecture/deployment.md). Trạng thái "Đề xuất" vì trang Render Free không nhắc đến việc deploy bằng Docker image, nên chưa kiểm chứng; sẽ chuyển sang "Đã chấp nhận" (hoặc thay bằng ADR mới) sau US-03.

## Quyết định

Chạy Docker image trên **Render, Free Web Service**; deploy tự động khi merge vào `main` và CI xanh. Cơ sở dữ liệu ở Neon ([ADR-0002](0002-postgresql-neon.md)).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Render Free Web Service (chọn) | Miễn phí, HTTPS sẵn, deploy từ GitHub | Ngủ sau 15 phút (thức khoảng 1 phút), 512 MB RAM, 750 giờ mỗi tháng cho cả workspace, đĩa tạm |
| Koyeb | Có gói free, dùng Docker | Cần kiểm tra giới hạn hiện tại |
| Fly.io | Docker, nhiều vùng | Cần thẻ thanh toán khi đăng ký (cần kiểm tra lại) |
| Azure Container Apps | Cùng hệ sinh thái .NET | Cấu hình phức tạp hơn, tài khoản Azure |

## Hệ quả

- Tốt: mở link là dùng, không cần máy chủ riêng; thành viên khác không cần tài khoản Render.
- Đánh đổi: cold start khoảng 1 phút (cộng cold start Neon). Chỉ nên có **một** Free web service trong workspace vì 750 giờ chia cho cả workspace. Không ping giữ thức. Không ghi file ra đĩa.
- Việc tiếp theo: thử deploy ở US-03; đo RAM; ghi cách deploy (build từ Dockerfile hay nhận image) vào spec US-03.

## Phương án dự phòng

Koyeb, Fly.io hoặc Azure Container Apps (cùng Docker image). Chỉ đổi nơi chạy và biến môi trường.
