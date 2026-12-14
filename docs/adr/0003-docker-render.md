# ADR-0003: Docker image chạy trên Render Free Web Service

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07 (cập nhật số đo thật và chốt: 2026-12-13)
- Người quyết định: Thịnh (SM)

## Bối cảnh

Cần một link thật, miễn phí, HTTPS, để nhóm demo và Hiếu (PO) nghiệm thu trên bản chạy thật. Ứng dụng đóng gói bằng Docker. Điều khoản và giới hạn đọc từ tài liệu chính thức ngày 2026-12-06 (S0-01), chi tiết ở [deployment.md](../architecture/deployment.md). Trạng thái "Đề xuất" vì trang Render Free không nhắc đến việc deploy bằng Docker image, nên chưa kiểm chứng; sẽ chuyển sang "Đã chấp nhận" (hoặc thay bằng ADR mới) sau US-03.

## Quyết định

Chạy Docker image trên **Render, Free Web Service**; deploy tự động khi merge vào `main` và CI xanh. Cơ sở dữ liệu ở Neon ([ADR-0002](0002-postgresql-neon.md)).

Kết quả kiểm khả thi ngày 2026-12-09 (US-03 bước 1.3): Render Free chọn được với **Existing Image** (`runtime: image`), không yêu cầu thẻ thanh toán; giới hạn 0.1 CPU, 512 MB RAM, không đĩa bền vững, không SSH. Nhóm chốt **phương án chính**:
1. GitHub Actions (`cd.yml`) build `ci-cd/docker/Dockerfile` với `ARG GIT_SHA`, gắn hai thẻ `:<sha>` và `:latest`, đẩy lên GHCR (`ghcr.io/thinhlai06/studyflow`, đặt package công khai để Render kéo không cần PAT).
2. Job `deploy` gọi Render Deploy Hook kèm `imgURL` (URL-encode theo SHA), chờ header `X-StudyFlow-Version` trên `/health` khớp `github.sha` để tránh xanh giả khi bản cũ đang chạy, rồi chạy `ci-cd/scripts/smoke-test.sh`.
3. Số đo thật: dịch vụ chạy tại `https://studyflow-2j33.onrender.com`; tổng thời gian từ merge đến smoke test xanh khoảng 2 phút (2026-12-10, PR #66 GitHub Actions); khởi động container khoảng 18 giây (2026-12-10, image production chạy local với giới hạn 512 MB RAM và 0.1 CPU); thời gian thức dậy khi dịch vụ ngủ (cold start) là 23,53 giây (2026-12-13, gọi `GET /health` bằng `curl` trả `200`); RAM ổn định ở mức 52 MiB lúc rảnh và 80 MiB sau tải, không OOM (2026-12-10, image production chạy local giới hạn 512 MB và 0.1 CPU). Kết luận: Render Free + Neon Free đáp ứng đầy đủ yêu cầu US-03.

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
- Việc tiếp theo: thiết lập tay, kiểm tra deploy và đo đạc đã hoàn tất ở US-03; ADR được chuyển sang trạng thái "Đã chấp nhận".

## Phương án dự phòng

Koyeb, Fly.io hoặc Azure Container Apps (cùng Docker image). Chỉ đổi nơi chạy và biến môi trường.
