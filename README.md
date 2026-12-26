# CampusFind

CampusFind giúp sinh viên và nhân viên trường tìm lại đồ thất lạc. Người mất có thể nhận ra món đồ qua thông tin công khai và gửi bằng chứng riêng cho kiểm duyệt viên.

## Ba luồng chính

1. **Đăng tin mất hoặc nhặt được.** Người đăng chọn một trong 8 danh mục, đánh dấu khu vực trong khuôn viên và nhập thời gian theo giờ Việt Nam. Trình duyệt nén ảnh trước khi tải lên.
2. **Tìm tin phù hợp.** Hệ thống kết hợp văn bản tiếng Việt có dấu hoặc không dấu, đặc trưng ảnh, thời gian và vị trí để gợi ý kèm lý do. [Giao thức đánh giá](docs/evaluation/matching-evaluation-protocol.md) quy định 36 cặp ảnh thật cố định cho phiên bản 1.0 và 12 cặp mới để kiểm tra phiên bản 1.1.
3. **Xác minh và bàn giao.** Ảnh nhạy cảm được làm mờ. Kiểm duyệt viên đối chiếu bằng chứng riêng với thông tin người nhặt cung cấp. Khi yêu cầu được duyệt, người nhận dùng mã 6 ký tự để xác nhận bàn giao với bên giữ đồ.

## Kiến trúc

[Kiến trúc hệ thống](docs/architecture/system-architecture.md) dùng React, Vite và TypeScript cho giao diện. FastAPI phục vụ API và giao diện đã biên dịch trong một container Render 512 MB. SQLAlchemy kết nối Neon PostgreSQL 16. Ảnh được lưu riêng tư trên Cloudflare R2.

## Bắt đầu

Sprint 0 cung cấp khung FastAPI, trang khởi động React và bộ kiểm tra CI. Các luồng nghiệp vụ ở trên thuộc [kế hoạch Sprint](docs/process/sprint-plan.md).

Với Python 3.12 và Node.js 22.12 trở lên, mở hai cửa sổ dòng lệnh ở thư mục gốc. Trong môi trường Python riêng, chạy phần API bằng các lệnh sau.

```sh
python -m pip install -e "backend[dev]"
python -m uvicorn app.main:app --port 8000
```

Ở cửa sổ thứ hai, chạy giao diện.

```sh
npm --prefix frontend ci
npm --prefix frontend run dev
```

Mở [trang khởi động](http://localhost:5173) và kiểm tra [tình trạng API](http://localhost:5173/health). Cả hai hoạt động ngay trên máy, không cần khóa đám mây.

- Đọc [quy tắc làm việc](AGENTS.md) và [mục lục tài liệu](docs/README.md) trước khi thay đổi dự án.
- Xem [hướng dẫn chạy cục bộ](docs/runbooks/local-dev.md) để chuẩn bị PostgreSQL và lưu trữ ảnh trên máy.
- Dùng [hướng dẫn triển khai](docs/runbooks/deploy.md) để kiểm tra cấu hình Render, Neon và R2.
