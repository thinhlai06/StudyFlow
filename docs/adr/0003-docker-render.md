# ADR-0003: Docker image chạy trên Render Free Web Service

- Trạng thái: Đang thử nghiệm trên bản thật (đã kiểm khả thi Free + Existing Image ở bước 1.3 ngày 2026-12-09; chờ hoàn tất thiết lập tay và số đo thật ở US-03)
- Ngày: 2026-12-07 (cập nhật kết quả kiểm khả thi: 2026-12-09)
- Người quyết định: Thịnh (SM)

## Bối cảnh

Cần một link thật, miễn phí, HTTPS, để nhóm demo và Hiếu (PO) nghiệm thu trên bản chạy thật. Ứng dụng đóng gói bằng Docker. Điều khoản và giới hạn đọc từ tài liệu chính thức ngày 2026-12-06 (S0-01), chi tiết ở [deployment.md](../architecture/deployment.md). Trạng thái "Đề xuất" vì trang Render Free không nhắc đến việc deploy bằng Docker image, nên chưa kiểm chứng; sẽ chuyển sang "Đã chấp nhận" (hoặc thay bằng ADR mới) sau US-03.

## Quyết định

Chạy Docker image trên **Render, Free Web Service**; deploy tự động khi merge vào `main` và CI xanh. Cơ sở dữ liệu ở Neon ([ADR-0002](0002-postgresql-neon.md)).

Kết quả kiểm khả thi ngày 2026-12-09 (US-03 bước 1.3): Render Free chọn được với **Existing Image** (`runtime: image`), không yêu cầu thẻ thanh toán; giới hạn 0.1 CPU, 512 MB RAM, không đĩa bền vững, không SSH. Nhóm chốt **phương án chính**:
1. GitHub Actions (`cd.yml`) build `ci-cd/docker/Dockerfile` với `ARG GIT_SHA`, gắn hai thẻ `:<sha>` và `:latest`, đẩy lên GHCR (`ghcr.io/thinhlai06/studyflow`, đặt package công khai để Render kéo không cần PAT).
2. Job `deploy` gọi Render Deploy Hook kèm `imgURL` (URL-encode theo SHA), chờ header `X-StudyFlow-Version` trên `/health` khớp `github.sha` để tránh xanh giả khi bản cũ đang chạy, rồi chạy `ci-cd/scripts/smoke-test.sh`.
3. Số đo thật (thời gian deploy, cold start Render + Neon, RAM): *(chờ Thịnh hoàn thành bước tay và điền sau Giai đoạn 5)*.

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
- Việc tiếp theo: hoàn thành các bước tay tạo dịch vụ Render/Neon trong [runbook deploy](../runbooks/deploy.md), đo thời gian deploy, cold start, RAM thực tế ở US-03 Giai đoạn 5 và cập nhật trạng thái sang "Đã chấp nhận".

## Phương án dự phòng

Koyeb, Fly.io hoặc Azure Container Apps (cùng Docker image). Chỉ đổi nơi chạy và biến môi trường.
