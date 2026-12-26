# ADR-0010: Tách Biên giới v1.0 & Bảo trì `CR-01` (GitHub Actions Cron + 12 Cặp Holdout)

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Thịnh, Hiếu

## Bối cảnh

Đề bài yêu cầu minh chứng đầy đủ về **Software Maintenance**: *"maintenance change request with regression tests"*, đồng thời yêu cầu đánh giá Matching khoa học. Nếu trộn tính năng bảo trì vào v1.0 ngay từ đầu hoặc chỉnh sửa thuật toán Matching v1.1 rồi đo lại trên đúng 36 cặp đã nhìn thấy lỗi sẽ làm mất ý nghĩa bảo trì và gây overfitting. Ngoài ra, Render Free không có cron job miễn phí và không chạy Celery/Redis.

## Quyết định

1. **Ranh giới phát hành rõ ràng:** Hoàn thành toàn bộ 18/18 Must (`US-01..US-16, US-19`) cùng các Should hoàn thành, chốt kiểm thử, chạy báo cáo đánh giá trên **36 cặp v1.0 bị khóa (frozen)** và gắn tag Git **`v1.0.0`** tại Feature Freeze 17:00 Ngày 18.
2. **Triển khai Bảo trì `CR-01` (`US-21`) trên nhánh phát hành `maintenance/CR-01-...` (gồm các sub-PR đã được tự rà soát)** để phát hành **`v1.1.0`** gồm đúng 3 thay đổi:
   - Tự động hết hạn tin `OPEN` quá 30 ngày (`expires_at` + lọc lazy lúc đọc + bổ sung loại thông báo `REPORT_EXPIRED` + **GitHub Actions Daily Cron** gọi `POST /api/v1/internal/cron/expire-reports` đặt tại tầng 4 `moderation` để điều phối hợp lệ cả `reports` và `claims`, bảo vệ bởi `X-Cron-Secret` so bằng `hmac.compare_digest`, fail-closed `503` nếu thiếu bí mật, đồng thời quét `storage_cleanup_queue` và xóa idempotent cả `report_images` lẫn `claim_evidence_images` của hồ sơ `RESOLVED`/`CLOSED + 30 ngày` dựa trên `resolved_at`/`media_purged_at`).
   - Chống spam Claim nghiệp vụ (tối đa 3 lần gửi/1 tin `FOUND`/người dùng + cooldown 15 phút → `429 Too Many Requests` kèm header `Retry-After`, kiểm tra `409` active claim trước `429` để không hồi quy `v1.0`, hỗ trợ bởi chỉ mục `idx_claims_found_claimant_created`).
   - Nâng cấp **Matching v1.1** (phạt xung đột hãng/màu `-0.20` có phân cấp màu `"xanh"`, mở rộng từ điển đồng nghĩa và hiệu chỉnh ngưỡng) đo kiểm trên **cả 36 cặp frozen lẫn 12 cặp unseen holdout mới tạo sau tag `v1.0.0`** (tổng 48 cặp) kèm bộ **`tests/regression/`** xác nhận 100% tính năng `v1.0.0` không hồi quy.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Tách tag `v1.0.0` → `CR-01` (`v1.1.0`) + GitHub Actions Cron + 12 unseen pairs | Minh chứng chuẩn mực vòng đời bảo trì SE, 0 đồng chi phí cron, đánh giá ML không rò rỉ | Cần quản lý kỷ luật mốc Feature Freeze ngày 18 |
| Chạy Celery + Redis cho hết hạn 30 ngày | Quen thuộc cho hệ thống lớn | Vượt trần 512 MB RAM và tốn dịch vụ Redis trả phí |
| Nhồi hết vào v1.0 rồi tự viết CR giả trên giấy | Không phải tách PR | Thiếu bằng chứng Git, PR và Regression Test thực tế |

## Hệ quả

- Tài liệu chính (`ba/`, `data/`, `api/`) ghi nhận rõ trạng thái nền v1.0 và đánh dấu tường minh các phần bổ sung ở [CR-01](../maintenance/CR-01-antispam-expiry-matching-v11.md).
- Workflow cron GitHub Actions cấu hình `curl --max-time 90 --retry 2` để chịu được thời gian thức dậy của Render Free.

## Phương án dự phòng

Ngay cả khi GitHub Actions cron chậm lịch vài giờ, cơ chế **lazy filter** (`WHERE expires_at IS NULL OR expires_at > now_utc`) vẫn đảm bảo tin quá 30 ngày lập tức biến mất khỏi bảng tin công khai và ứng viên Matching.
