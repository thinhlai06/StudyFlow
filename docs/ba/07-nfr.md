# 07. Yêu cầu Phi chức năng, Giao diện Bên ngoài & Giả định (SRS IEEE 830)

Tài liệu đặc tả các tiêu chuẩn chất lượng đo lường được (IEEE 830 §3.3), Yêu cầu Giao diện Bên ngoài (IEEE 830 §3.1) và Giả định/Phụ thuộc (IEEE 830 §2.5) cho CampusFind.

## 1. Hiệu năng & Giới hạn Tài nguyên

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-01 | Độ trễ API đọc/lọc bảng tin (`GET /api/v1/reports`) | P95 `< 300 ms` (khi container đã nóng, 1.000 bản ghi) | Integration benchmark + chỉ mục `idx_reports_public_created` & `pg_trgm` |
| NFR-02 | Độ trễ tính điểm Matching (`S_total`) | P95 `< 250 ms` trên tối đa 200 ứng viên mở | Benchmark trong `evaluate_matching.py` trên CPU đơn luồng |
| NFR-03 | Mức tiêu thụ RAM production trên Render Free | Nền `~170–190 MB RSS`; trần ổn định DoD `<= 220 MB RSS`; cảnh báo sớm `> 300 MB`; đỉnh `< 350 MB` (trần cứng `512 MB`) | `docker run --memory=512m` + kiểm thử tải đồng thời đăng nhập & upload ảnh |
| NFR-04 | Dung lượng ảnh & băng thông di động | Ảnh nén `<canvas>` phía client cạnh dài `<= 1280px`, `< 600 KB`; backend cắt cứng `5 MB/ảnh` | Kiểm thử upload ảnh 8 MB từ điện thoại qua `<canvas>` & kiểm thử cắt stream 64 KB |
| NFR-05 | Khởi động lạnh (Render Free & Neon) | Giao diện hiện banner thông báo lịch sự khi phản hồi đầu vượt `4 giây`; tự phục hồi khi DB thức | Kiểm thử mô phỏng độ trễ mạng 6s & kiểm thử `pool_pre_ping` |

## 2. Bảo mật & Quyền riêng tư (Security & Privacy)

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-06 | Mã hóa mật khẩu & Phiên đăng nhập | Argon2id (`19 MiB`, `t=2`, `p=1`); JWT `HttpOnly` + `SameSite=Lax` + CSRF token; `Secure=True` ở HTTPS | Unit test cấu hình hash + Integration test cookie flags & CSRF |
| NFR-07 | Chống truy cập trái phép ảnh riêng tư (`orig.webp` đang che mờ, ảnh Claim) | Bucket R2 tắt `r2.dev` (`403` khi gọi trực tiếp); Presigned URL ảnh gốc hạn `5 phút` kèm `private, no-store`; `0` rò rỉ cho Guest (`401`) / User khác / Claimant (`403`) | Smoke test trực tiếp R2 + Integration test phân quyền ACL |
| NFR-08 | Xóa metadata EXIF/GPS & chống Decompression Bomb | 100% ảnh lưu R2 sạch EXIF/GPS; từ chối ảnh `> 25 MP` hoặc sai magic bytes | Unit test đọc EXIF ảnh kết quả & ảnh giả mạo đuôi file |
| NFR-09 | Toàn vẹn giao dịch & Chống duyệt trùng | 0 trường hợp 2 Claim cùng `APPROVED` trên 1 tin `FOUND` dưới tải đồng thời | Concurrency integration test + PostgreSQL partial unique index |
| NFR-10 | Chính sách lưu giữ & xóa PII | Xóa ngay `report_images` & `claim_evidence_images` trên R2 khi gỡ tin `REMOVED`; tự động dọn ảnh của hồ sơ `RESOLVED`/`CLOSED` sau 30 ngày (`CR-01`) | Integration test `storage_cleanup_queue` + cron idempotency test |

## 3. Độ tin cậy, Chất lượng Matching & Khả năng Bảo trì

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-11 | Chất lượng Matching trên bộ chuẩn 36 cặp (v1.0) | Mục tiêu nội bộ Precision `>= 0.80`, Recall `>= 0.80`, F1 `>= 0.80` tại ngưỡng tài liệu hóa `0.55` (báo cáo trung thực số đo thật) | Chạy tự động `python -m evaluation.evaluate_matching` trong CI |
| NFR-12 | Tính tái lập & Chống rò rỉ dữ liệu | Tập 36 cặp khóa cứng cho v1.0; `CR-01 v1.1` đo độc lập trên cả 36 cặp lẫn 12 cặp unseen holdout tạo sau tag `v1.0.0` | Kiểm tra Git history & báo cáo so sánh `v1.0 vs v1.1 vs onnx` |
| NFR-13 | Kiến trúc mô-đun & Độ phủ kiểm thử | 100% pass `tests/architecture/test_boundaries.py`; độ phủ mã nguồn `domain/` + `application/` `>= 80%` | GitHub Actions CI chặn merge khi đỏ |
| NFR-14 | Khả năng bảo trì (Maintainability) | Đổi chiến lược Matching (`lightweight` ↔ `onnx`, `v1.0` ↔ `v1.1`) hoặc Storage (`r2` ↔ `local`) chỉ cần đổi cấu hình/adapter, không sửa `domain/` | Architecture test + `US-20` + `CR-01` |

## 4. Khả năng sử dụng & Truy cập (Usability & Accessibility)

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-15 | Thiết kế Responsive | Không tràn ngang ở `375px–390px` (Mobile) và `1280×768` / `1440×900` (Laptop); vùng chạm di động `>= 44×44px` | Kiểm thử trình duyệt trực tiếp ở 2 kích thước |
| NFR-16 | Chuẩn tiếp cận WCAG 2.1 AA | Tương phản văn bản `>= 4.5:1`, nút/biểu tượng `>= 3:1`; hộp thoại dùng `<dialog>`/`role="dialog"`; điều hướng bàn phím đầy đủ | Chrome Lighthouse Accessibility (`>= 90`) / `axe-core` + kiểm tra bàn phím & tương phản |
| NFR-17 | Tốc độ hoàn thành tác vụ | Người nhặt đăng xong tin `FOUND` trong `< 45 giây` (2 bước, mặc định thông minh) | Diễn tập kiểm thử thực tế với thành viên đóng vai người dùng |
| NFR-18 | Độ sạch giao diện & Nhật ký | 0 lỗi Console, 0 cảnh báo emoji (`check-no-emoji`), 0 tên enum kỹ thuật xuất hiện trên UI tiếng Việt | Script kiểm tra CI + rà soát trình duyệt |

## 5. Yêu cầu Giao diện Bên ngoài (IEEE 830 §3.1 — External Interfaces)

- **Giao diện người dùng (UI):** Ứng dụng web responsive tiếng Việt thiết kế theo hệ thị giác **Ký Gửi Khuôn Viên** (chi tiết tại [docs/ux/ui-ux-spec.md](../ux/ui-ux-spec.md) và [docs/ux/design-tokens.md](../ux/design-tokens.md)), hỗ trợ Chrome/Edge/Safari/Firefox bản hiện đại trên di động và máy tính.
- **Giao diện phần cứng:** Sử dụng camera và thư viện ảnh của điện thoại qua thẻ `<input type="file" accept="image/*">`, xử lý nén ảnh bằng HTML5 `<canvas>` trên trình duyệt trước khi gửi lên mạng di động.
- **Giao diện phần mềm:**
  - **Neon PostgreSQL 18:** Kết nối qua SQLAlchemy 2.0 đồng bộ + `psycopg[binary]` (tự chuẩn hóa `postgresql+psycopg://`, SSL bắt buộc trên production, Alembic migration dùng `DATABASE_DIRECT_URL or DATABASE_URL`).
  - **Cloudflare R2 (`campusfind`):** Tương tác qua giao thức S3 SigV4 (`boto3`) với `r2.dev` tắt hoàn toàn; môi trường local/CI thay bằng `LocalDiskStorage` phục vụ URL ký HMAC nội bộ.
  - **GitHub Actions Cron (`CR-01`):** Gọi HTTPS `POST /api/v1/internal/cron/expire-reports` mang header `X-Cron-Secret` mỗi ngày.
  - **Cổng gửi Email (`IEmailSender`):** Giao diện mở rộng trong `notifications/ports.py`; bản v1.0 gắn `LogEmailSender`, sẵn sàng cắm adapter HTTP (Resend/Brevo) ở v1.2.
- **Giao diện truyền thông:** HTTPS/TLS 1.2+, REST JSON (`application/json`), tải tệp `multipart/form-data`, chuẩn hóa lỗi RFC 9457 (`application/problem+json`), Cookie `HttpOnly` + `X-CSRF-Token`, và Presigned S3 GET URL ngắn hạn.

## 6. Giả định & Phụ thuộc (IEEE 830 §2.5 — Assumptions & Dependencies)

1. **Hạ tầng gói miễn phí:** Dịch vụ Render Free (`512 MB RAM`, 1 container đơn lẻ) tự ngủ sau 15 phút không có truy cập và có đĩa tạm ephemeral; Neon Free tự ngủ sau thời gian nhàn rỗi; Cloudflare R2 Free giới hạn 10 GB lưu trữ/tháng.
2. **Đánh đổi bộ đếm rate-limit v1.0:** Middleware rate-limit in-memory của v1.0 sẽ đặt lại về 0 khi container Render khởi động lại; các quy tắc giới hạn nghiệp vụ bền vững (như chống spam Claim ở `CR-01`) luôn dựa vào dữ liệu PostgreSQL.
3. **Độ lệch lịch chạy Cron:** GitHub Actions `schedule` có thể trễ tự nhiên `±5–15 phút`; do đó việc ẩn tin quá hạn 30 ngày dùng bộ lọc lazy khi đọc kết hợp cron dọn dẹp hằng ngày mang tính idempotent.
4. **Vận hành thực tế tại quầy:** Quy trình `DROPPED_AT_DESK` giả định có nhân sự Phòng CTSV / Thư viện được cấp tài khoản `MODERATOR` trực kiểm tra Thẻ Sinh viên thực tế khi trao trả đồ.
5. **Trình duyệt hỗ trợ:** Người dùng sử dụng trình duyệt hỗ trợ chuẩn HTML5 `<canvas>`, `WebP` và Cookies `SameSite=Lax`.
