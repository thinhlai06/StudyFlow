# Kiến trúc Bảo mật & Quyền riêng tư (Security & Privacy)

Quyền riêng tư và khả năng chống nhận vơ là trục cốt lõi của CampusFind. Tài liệu này tóm tắt mô hình đe dọa (Threat Model) và biện pháp kỹ thuật tương ứng (ánh xạ R1, R2, R3, R6, R9, R12).

## 1. Mô hình Đe dọa & Biện pháp Phòng thủ

| Mối đe dọa | Kịch bản tấn công thực tế | Biện pháp kỹ thuật bắt buộc trong CampusFind |
|---|---|---|
| **Nhận vơ từ ảnh công khai (Opportunistic Poaching)** | Kẻ gian nhìn ảnh rõ đồ `FOUND` (ví, tai nghe, thẻ SV) rồi chép đặc điểm đi gửi Claim | 3 nhóm nhạy cảm bắt buộc che mờ; 5 nhóm còn lại mặc định bật mờ; thu nhỏ `<= 400px` trước khi áp `GaussianBlur(radius=28)` phá hủy chi tiết tần số cao; không nướng chữ vào ảnh; bucket R2 tắt `r2.dev` hoàn toàn (`403` trực tiếp). |
| **Thu hoạch bí mật từ tin `LOST` công khai** | Người mất đăng ảnh rõ + chi tiết bí mật lên tin `LOST`; kẻ gian chép toàn bộ để nộp Claim vào tin `FOUND` trước người mất | Tin `LOST` có ô `private_proof_note` ẩn khỏi bảng tin + cảnh báo không đăng bí mật công khai; Bàn làm việc Kiểm duyệt viên tự động hiện **Cảnh báo Đỏ** nếu Claimant không phải chủ tin `LOST` khớp cao đã đăng trước đó. |
| **Tấn công dò điểm (Matching Oracle Attack)** | Kẻ gian tạo nhiều tin `LOST` với ảnh mẫu đủ màu (đỏ, đen, xanh...) để dò màu ẩn của tin `FOUND` qua điểm `S_image` | `secret_verification_note` loại khỏi corpus Matching; Sinh viên chỉ thấy phân tầng tin cậy + thanh làm tròn bậc 10% (`~80%`); giới hạn tạo tin `5 tin/giờ/user` (tối đa 10 tin `OPEN`). |
| **Lộ ảnh gốc `orig.webp` hoặc ảnh Claim** | Claimant đã `APPROVED` (hoặc Guest) gọi API lấy Presigned URL ảnh gốc; trình duyệt máy phòng Lab lưu cache đĩa | Endpoint lấy URL kiểm tra ACL chặt: `orig.webp` chỉ cấp cho `found_report.reporter_id` + `MODERATOR`; ảnh Claim chỉ cấp cho `claimant_id` + `MODERATOR`; Presigned GET hạn 5 phút kèm `ResponseCacheControl="private, no-store"`. |
| **Lộ PII trên Thẻ Sinh viên & Mô tả công khai** | Người nhặt gõ nguyên MSSV/CCCD/SĐT vào tiêu đề hoặc mô tả công khai | Với `DOCUMENTS_CARDS`: che mã sinh viên (`***044`), giữ tên người trên thẻ để dễ nhận diện; client chạy bộ kiểm regex số 8–12 chữ số/SĐT/MSSV/CCCD chặn chuyển bước khi chưa xóa hoặc xác nhận; xóa sạch EXIF/GPS trên mọi ảnh tải lên. |
| **Dò mã bàn giao & lừa gửi mã qua Zalo** | Người nhặt không trung thực đoán mã 6 ký tự hoặc dụ sinh viên nhắn mã qua Zalo trước khi gặp | Mã Crockford 32 ký tự (`31^6`–`32^6` tổ hợp), hạn 72h, khóa sau 5 lần nhập sai (`hmac.compare_digest`), chỉ trả cho Claimant (ẩn hoàn toàn khỏi Finder/Moderator); Claimant không được tự gọi `confirm-handover`; cảnh báo đỏ trên Phiếu nhận đồ. |
| **Duyệt trùng 2 Claim đồng thời** | Hai Kiểm duyệt viên bấm Duyệt 2 Claim khác nhau cùng lúc trên 1 tin `FOUND` | `SELECT ... FOR UPDATE` trên dòng `reports` trước `claims` + `PARTIAL UNIQUE INDEX uq_claims_one_approved_per_report` dưới PostgreSQL. |
| **Đánh cắp phiên (XSS / CSRF) & Đá đăng xuất đa tab** | Đọc JWT từ `localStorage`; tấn công CSRF; hai tab cùng refresh token | Lưu Access/Refresh JWT trong cookie `HttpOnly`, `SameSite=Lax`, `Secure` (prod); bắt buộc `X-CSRF-Token` + kiểm `Origin`/`Referer` trên mọi thao tác ghi; single-flight mutex ở React + cửa sổ ân hạn 10s khi xoay vòng Refresh Token. |
| **DoS RAM (`Argon2id` / Decompression Bomb / R2 Quota)** | Gửi đồng loạt login hoặc ảnh 48 MP giả mạo làm sập container 512 MB RAM hay đầy 10 GB R2 | `Argon2id` `19 MiB` sau `BoundedSemaphore(2)`; `Image.MAX_IMAGE_PIXELS = 25_000_000`; cắt stream 5 MB; `Semaphore(2)` xử lý ảnh; rate limit in-memory cho Auth/Reports/Uploads; Anti-spam Claim `429` ở `CR-01`. |
| **Tồn đọng dữ liệu ảnh PII sau khi xong việc** | Ảnh CMND/Thẻ SV nằm mãi trên Cloudflare R2 sau khi gỡ tin hoặc đã trả đồ | Xóa ngay object R2 (qua `storage_cleanup_queue`) khi Moderator gỡ tin `REMOVED`, và dọn tự động ảnh của hồ sơ `RESOLVED` quá 30 ngày trong cron `CR-01`. |

## 2. Ma trận Phân quyền Tách biệt DTO (Zero Field Leakage)

Hệ thống dùng các Pydantic response schema tách biệt hoàn toàn theo ngữ cảnh — không tái sử dụng một schema chung rồi lọc bằng `if/else` dễ quên:
- `PublicReportCardDTO` / `PublicReportDetailDTO`: **không khai báo** các trường `secret_verification_note`, `private_proof_note`, `desk_locker_detail`, `finder_contact_info`, `orig_r2_key`, `claim_count`.
- `OwnerReportDetailDTO`: bổ sung trường do chính chủ tin đã nhập (`secret_verification_note` cho Finder hoặc `private_proof_note` cho Loser), không chứa thông tin người dùng khác.
- `ClaimantPickupSlipDTO`: chỉ xuất hiện khi `claim.status == 'APPROVED'` và `current_user.id == claim.claimant_id`; mở `handover_code`, `desk_name` (KHÔNG lộ `desk_locker_detail`) hoặc `finder_contact_info` + `preferred_meetup_note`.
- `ModeratorCaseDetailDTO`: chỉ trả cho vai trò `MODERATOR`; gồm `secret_verification_note`, `desk_locker_detail`, danh sách đầy đủ Claim cạnh tranh, điểm Matching thực và cảnh báo tin `LOST` trùng, nhưng **tuyệt đối không có trường `handover_code`**.
