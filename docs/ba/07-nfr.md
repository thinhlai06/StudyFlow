# 07. Yêu cầu Phi chức năng (Non-Functional Requirements — NFR)

Tập hợp các tiêu chuẩn chất lượng đo lường được cho CampusFind (tương ứng mục 3.3 trong chuẩn SRS IEEE 830).

## 1. Hiệu năng & Giới hạn Tài nguyên

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-01 | Độ trễ API đọc/lọc bảng tin (`GET /api/v1/reports`) | P95 `< 300 ms` (khi container đã nóng, 1.000 bản ghi) | Integration benchmark + chỉ mục `(type, status, occurred_at DESC)` |
| NFR-02 | Độ trễ tính điểm Matching (`S_total`) | P95 `< 250 ms` trên tối đa 200 ứng viên mở | Benchmark trong `evaluate_matching.py` trên CPU đơn luồng |
| NFR-03 | Mức tiêu thụ RAM production trên Render Free | Ổn định `<= 220 MB RSS`, đỉnh `< 350 MB` (trần cứng `512 MB`) | `docker run --memory=512m` + kiểm thử tải đồng thời đăng nhập & upload ảnh |
| NFR-04 | Dung lượng ảnh & băng thông di động | Ảnh nén phía client trước upload `< 600 KB`; backend cắt cứng `5 MB/ảnh` | Kiểm thử upload ảnh 8 MB từ điện thoại qua `<canvas>` & kiểm thử cắt stream 64 KB |
| NFR-05 | Khởi động lạnh (Render Free & Neon) | Giao diện hiện banner thông báo lịch sự khi phản hồi đầu vượt `4 giây`; tự phục hồi khi DB thức | Kiểm thử mô phỏng độ trễ mạng 6s & kiểm thử `pool_pre_ping` |

## 2. Bảo mật & Quyền riêng tư (Security & Privacy)

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-06 | Mã hóa mật khẩu & Phiên đăng nhập | Argon2id (`19 MiB`, `t=2`, `p=1`); JWT `HttpOnly` + `SameSite=Lax` + CSRF token; `Secure=True` ở HTTPS | Unit test cấu hình hash + Integration test cookie flags & CSRF |
| NFR-07 | Chống truy cập trái phép ảnh riêng tư (`orig.webp`, ảnh Claim) | Bucket R2 tắt `r2.dev` (`403` khi gọi trực tiếp); Presigned URL ảnh gốc hạn `5 phút` kèm `private, no-store`; `0` rò rỉ cho Guest/Claimant | Smoke test trực tiếp R2 + Integration test phân quyền ACL |
| NFR-08 | Xóa metadata EXIF/GPS & chống Decompression Bomb | 100% ảnh lưu R2 sạch EXIF/GPS; từ chối ảnh `> 25 MP` hoặc sai magic bytes | Unit test đọc EXIF ảnh kết quả & ảnh giả mạo đuôi file |
| NFR-09 | Toàn vẹn giao dịch & Chống duyệt trùng | 0 trường hợp 2 Claim cùng `APPROVED` trên 1 tin `FOUND` dưới tải đồng thời | Concurrency integration test + PostgreSQL partial unique index |
| NFR-10 | Chính sách lưu giữ & xóa PII | Xóa ngay đối tượng R2 khi gỡ tin `REMOVED`; tự động dọn ảnh của hồ sơ `RESOLVED` sau 30 ngày (`CR-01`) | Integration test `storage_cleanup_queue` + cron test |

## 3. Độ tin cậy, Chất lượng Matching & Khả năng Bảo trì

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-11 | Chất lượng Matching trên bộ chuẩn 36 cặp (v1.0) | Mục tiêu nội bộ Precision `>= 0.80`, Recall `>= 0.80`, F1 `>= 0.80` tại ngưỡng tài liệu hóa (báo cáo trung thực số đo thật) | Chạy tự động `evaluate_matching.py` trong CI |
| NFR-12 | Tính tái lập & Chống rò rỉ dữ liệu | Tập 36 cặp khóa cứng cho v1.0; `CR-01 v1.1` đo độc lập trên cả 36 cặp lẫn 12 cặp unseen holdout | Kiểm tra Git history & báo cáo so sánh `v1.0 vs v1.1 vs onnx` |
| NFR-13 | Kiến trúc mô-đun & Độ phủ kiểm thử | 100% pass `tests/architecture/test_boundaries.py`; độ phủ mã nguồn `domain/` + `application/` `>= 80%` | GitHub Actions CI chặn merge khi đỏ |
| NFR-14 | Khả năng bảo trì (Maintainability) | Đổi chiến lược Matching (`lightweight` ↔ `onnx`) hoặc Storage (`r2` ↔ `local`) chỉ cần đổi cấu hình/adapter, không sửa `domain/` | Architecture test + `US-20` + `CR-01` |

## 4. Khả năng sử dụng & Truy cập (Usability & Accessibility)

| Mã | Tiêu chí | Mục tiêu đo kiểm | Cách xác minh |
|---|---|---|---|
| NFR-15 | Thiết kế Responsive | Không tràn ngang ở `390×844` (Mobile) và `1280×768` / `1440×900` (Laptop); vùng chạm di động `>= 44×44px` | Kiểm thử trình duyệt trực tiếp ở 2 kích thước |
| NFR-16 | Chuẩn tiếp cận WCAG 2.1 AA | Tương phản văn bản `>= 4.5:1`, nút/biểu tượng `>= 3:1`; hộp thoại dùng `<dialog>`/`role="dialog"`; điều hướng bàn phím đầy đủ | `impeccable detect` + kiểm tra bàn phím & tương phản |
| NFR-17 | Tốc độ hoàn thành tác vụ | Người nhặt đăng xong tin `FOUND` trong `< 45 giây` (2 bước, mặc định thông minh) | Diễn tập kiểm thử thực tế với thành viên đóng vai người dùng |
| NFR-18 | Độ sạch giao diện & Nhật ký | 0 lỗi Console, 0 cảnh báo emoji (`check-no-emoji`), 0 tên enum kỹ thuật xuất hiện trên UI tiếng Việt | Script kiểm tra CI + rà soát trình duyệt |
