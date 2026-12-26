# ADR-0004: Lưu trữ Ảnh Riêng tư trên Cloudflare R2 (Private Bucket + Presigned URL)

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Cả nhóm

## Bối cảnh

Đĩa cục bộ của Render Free là đĩa tạm (mất sạch file mỗi khi restart/ngủ). CampusFind cần lưu ảnh gốc `orig.webp`, ảnh mờ `blur.webp` và ảnh bằng chứng Claim mà **tuyệt đối không để lộ link ảnh gốc công khai** (AG1, AG3). Nhóm đã khởi tạo và kiểm thử kết nối sống thành công với bucket Cloudflare R2 tên `campusfind`.

## Quyết định

Sử dụng **Cloudflare R2** (`campusfind`) qua giao diện S3 (`boto3` chữ ký `SigV4`) đằng sau port `IFileStorage` (`R2FileStorage` ở production, `LocalDiskStorage` cho dev/test). **Bắt buộc tắt `Public Development URL` (`r2.dev`)** để bucket ở chế độ Private 100%. Mọi lượt xem ảnh đi qua API kiểm quyền trả **Presigned GET URL** ngắn hạn (15 phút cho ảnh công khai/mờ; 5 phút kèm `ResponseCacheControl="private, no-store"` cho `orig.webp` và ảnh Claim).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Cloudflare R2 Private (`campusfind`) | 10 GB-tháng miễn phí với Standard, 0 phí egress, chuẩn S3 SigV4, cấp URL có chữ ký sau khi kiểm quyền | Cần kiểm tra cả đường công khai lẫn quyền token và tách upload ngoài giao dịch DB |
| Cloudinary Free | Có sẵn biến đổi ảnh URL | Khó kiểm quyền ảnh gốc riêng tư miễn phí chặt như Private S3 |
| Lưu byte WebP trong Neon PostgreSQL | Không cần dịch vụ thứ 3 | Dùng chung 1 GB của dự án với các bảng nghiệp vụ |

## Hệ quả

- Upload lên R2 luôn thực hiện **ngoài** giao dịch DB; xóa tệp ghi vào `storage_cleanup_queue` trong cùng giao dịch DB để tránh tệp PII mồ côi.
- Mọi ảnh bị nén/resize ở trình duyệt (`<canvas>`) trước khi gửi và xóa sạch EXIF/GPS trên server trước khi đưa lên R2.

## Phương án dự phòng

Vì toàn bộ mã nghiệp vụ chỉ gọi `IFileStorage`, có thể chuyển sang bất kỳ S3-compatible storage nào (Backblaze B2, MinIO, AWS S3, Supabase Storage) bằng cách thay biến môi trường endpoint/credentials.
