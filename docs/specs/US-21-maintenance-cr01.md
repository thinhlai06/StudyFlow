# US-21: Bảo trì `CR-01` — Hết hạn 30 ngày, Anti-Spam Claim `429`, Matching v1.1 & Regression

| Mục | Giá trị |
|---|---|
| Module | `moderation` + `reports` + `claims` + `matching` + `notifications` + `platform` + `evaluation` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 3 (thực thi trên nhánh `maintenance/CR-01-...` sau tag `v1.0.0`) |
| Phụ trách | **Thịnh (DRI — Matching v1.1 & Regression, 1.5 SP)** + **Hiếu (Hết hạn 30d, R2 purge & 12 holdout, 1.0 SP)** + **Quang Anh (Anti-Spam Claim `429`, 1.0 SP)** + **Dũng (Cron workflow, `REPORT_EXPIRED` & UI `429`, 0.5 SP)** |
| Phụ thuộc | Hoàn tất `US-01..US-19` và gắn tag Git `v1.0.0` |

## Bối cảnh

Đây là sản phẩm bắt buộc cho chủ đề **Software Maintenance** (*"maintenance change request with regression tests"*). Thực hiện trên nhánh phát hành `maintenance/CR-01-antispam-expiry-matching-v11` (gồm các sub-PR được tự rà soát riêng) sau khi chốt `v1.0.0`, bám sát toàn bộ phân tích tác động trong [CR-01](../maintenance/CR-01-antispam-expiry-matching-v11.md).

## User story

Là đội vận hành CampusFind sau bản phát hành `v1.0.0`, tôi muốn áp dụng gói bảo trì `CR-01` để tự động đóng tin quá 30 ngày kèm dọn ảnh PII idempotent trên R2, chống spam Claim bằng giới hạn `429`, và nâng cấp Matching v1.1 giảm dương tính giả mà không làm hỏng bất kỳ chức năng nào của `v1.0.0`.

## Tiêu chí chấp nhận (AC)

1. **Given** migration `CR-01` bổ sung `reports.expires_at` (`created_at + 30 ngày`), `reports.media_purged_at`, các chỉ mục `idx_reports_expires`, `idx_reports_media_purge`, `idx_claims_found_claimant_created`, và mở rộng `CHECK` cho `notifications.type` (`REPORT_EXPIRED`) + `audit_logs.action` (`EXPIRE_REPORTS_CRON`) **When** tin `OPEN` quá 30 ngày **Then** bộ lọc lazy loại tin đó ngay khỏi bảng tin công khai và ứng viên Matching; khi gọi `POST /api/v1/internal/cron/expire-reports` (đặt tại tầng 4 `moderation`, miễn kiểm CSRF cookie, bảo vệ bởi `X-Cron-Secret` so qua `hmac.compare_digest` — thiếu biến `CRON_SECRET` trả fail-closed `503`, thiếu/sai header trả `403`) **Then** thực thi idempotent: (a) đóng `OPEN -> CLOSED` cho tin quá hạn + gửi thông báo `REPORT_EXPIRED`; (b) thu thập cả `report_images` lẫn `claim_evidence_images` của các hồ sơ `media_purged_at IS NULL` ở `RESOLVED` (`resolved_at <= now - 30d`) hoặc `CLOSED` (`updated_at <= now - 30d`), ghi vào `storage_cleanup_queue` và đặt `media_purged_at = now_utc` trong cùng giao dịch DB; (c) quét xóa R2 và trả `200 OK { expiredReportsCount, purgedReportsCount, queuedStorageKeys, deletedStorageKeys, failedStorageKeys }`.
2. **Given** người dùng gửi `POST /api/v1/reports/{foundReportId}/claims` **When** hệ thống kiểm tra quy tắc **Then** giữ nguyên thứ tự kiểm `v1.0` trước (**active Claim trùng trả `409 Conflict` TRƯỚC khi kiểm `CR-01` `429`**); sau đó kiểm tra lịch sử bảng `claims` (loại trừ `CANCELLED` và `AUTO_CLOSED`): đạt `>= 3` lần trên cùng món `FOUND` trả `429 Too Many Requests` (`code="CLAIM_MAX_ATTEMPTS_REACHED"`, không có `Retry-After`); lần gửi gần nhất `< 15 phút` trả `429` (`code="CLAIM_COOLDOWN_ACTIVE"`) kèm header `Retry-After` (số giây còn lại) và UI hiển thị thời gian chờ bằng tiếng Việt. Claim `ON_HOLD` được khôi phục sau `Revoke` **không** bị tính là spam.
3. **Given** `MatchingScorerV11` (bật/tắt hoàn tác tức thì qua `MATCH_SCORER_VERSION=v1.0|v1.1`) bổ sung trích xuất hãng & màu có **phân cấp màu tương thích** (`"xanh"` tương thích `"xanh dương"`/`"xanh lá/rêu"`, `"xám"` tương thích `"bạc"` — không phạt oan `P-01`), kiểm tra tập rời nhau và áp **1 lần phạt phẳng `-0.20`** sau `Low-Text Gate` (chặn dưới `0.0`) khi có xung đột màu hoặc hãng + từ điển đồng nghĩa mở rộng **When** chạy `python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --holdout backend/evaluation/dataset/pairs_cr01_holdout.json --compare-scorers lightweight_v10,lightweight_v11 --cv-folds 5 --output docs/evaluation/report-cr01-comparison.md` (với `pairs_cr01_holdout.json` tạo độc lập sau tag `v1.0.0`) **Then** xuất báo cáo chứng minh giảm False Positive Hard-Negative trên cả 36 frozen lẫn 12 unseen holdout mà không rò rỉ tập test.
4. **Given** bộ kiểm thử hồi quy `backend/tests/regression/test_cr01_regression.py` (đủ **10 kịch bản** tại mục 4 của `CR-01`) **When** chạy toàn bộ `pytest` **Then** 100% test `v1.0.0` cũ + 10 test hồi quy + `test_boundaries.py` xanh hoàn toàn; cập nhật OpenAPI 3.1 (vượt qua Redocly lint), merge các sub-PR đã được tự rà soát vào `maintenance/CR-01-...` rồi merge `main` và gắn tag **`v1.1.0`**.

## Hợp đồng API (Delta bổ sung vào OpenAPI ở PR `CR-01`)

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/internal/cron/expire-reports` | Endpoint cron nội bộ hết hạn 30 ngày & dọn R2 idempotent (`X-Cron-Secret`) |
| POST | `/api/v1/reports/{foundReportId}/claims` | Kích hoạt mã lỗi `429` (`CLAIM_MAX_ATTEMPTS_REACHED` / `CLAIM_COOLDOWN_ACTIVE` + `Retry-After`) |

## Dữ liệu & Luật áp dụng

- 1 migration Alembic cộng thêm `reports.expires_at`, `reports.media_purged_at`, 3 chỉ mục và mở rộng `CHECK` cho `REPORT_EXPIRED`/`EXPIRE_REPORTS_CRON` (tương thích ngược hoàn toàn).
- Workflow `.github/workflows/cr01-daily-expiry.yml` (`curl --fail --max-time 90 --retry 2`).
- Tuân thủ `R5`, `R8`, `R9`, `R12`, [ADR-0010](../adr/0010-cr01-maintenance-boundary.md).

## Giao diện

- Thông báo trạng thái `429` thân thiện hiển thị số phút chờ còn lại từ `Retry-After` trên `BlindProofClaimModal`, và hiển thị biểu tượng `Clock` cho thông báo `REPORT_EXPIRED` trên `NotificationPopover`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `MatchingScorerV11` phạt phẳng `-0.20` (không cộng dồn `-0.40`), tương thích phân cấp `"xanh"`/`"xanh rêu"` (`P-01`), không phạt khi 1 phía không nêu màu/hãng; kiểm tra `X-Cron-Secret` fail-closed `503` & `403`.
- Regression suite: đủ **10 kịch bản** bắt buộc trong `backend/tests/regression/test_cr01_regression.py` (bao gồm `409` active trước `429`, CSRF vẫn bật sau khi thêm route cron, cron idempotent 2 lần chạy).
- CI check: đối chứng `v1.0` vs `v1.1` trên 36 frozen + 12 unseen holdout + Stratified 5-fold CV (`seed=42`).

## Ngoài phạm vi

- Không thay đổi hay xóa bất kỳ trường dữ liệu/chữ ký hiện có nào của các endpoint `v1.0.0`.
