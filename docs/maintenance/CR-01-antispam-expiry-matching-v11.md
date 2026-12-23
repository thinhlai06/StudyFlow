# CR-01: Tự động Hết hạn 30 ngày, Chống Spam Claim (429) & Nâng cấp Matching v1.1

| Mục | Giá trị |
|---|---|
| Mã CR | `CR-01` (ánh xạ `US-21`, 4 SP) |
| Ngày lập | 2026-12-23 *(bản kế hoạch đã duyệt; thực thi sau mốc tag `v1.0.0`)* |
| Phiên bản gốc → Đích | `v1.0.0` → `v1.1.0` |
| Trạng thái | Đã duyệt kế hoạch (triển khai trên nhánh phát hành `maintenance/CR-01-...` sau khi gắn tag `v1.0.0`) |
| Chủ trì & Phối hợp | **Thịnh (DRI — 1.5 SP: Matching v1.1 + Regression Suite)**, Hiếu (1.0 SP: Hết hạn 30 ngày + dọn R2 + 12 holdout), Quang Anh (1.0 SP: Chống spam Claim `429`), Dũng (0.5 SP: Cron workflow + thông báo `REPORT_EXPIRED` + UI `429`) |

## 1. Nguồn kích hoạt & Vấn đề cần giải quyết sau `v1.0.0`

Sau khi hoàn thiện `v1.0.0` và chạy báo cáo thực nghiệm Matching trên 36 cặp:
1. **Tồn đọng dữ liệu cũ & rủi ro lưu giữ PII lâu dài:** Tin `OPEN` để quên hàng tháng làm phình tập ứng viên Matching; ảnh gốc của hồ sơ `RESOLVED` và `CLOSED` (gồm cả `report_images` lẫn `claim_evidence_images`) lưu mãi trên Cloudflare R2 tiềm ẩn rủi ro quyền riêng tư.
2. **Lạm dụng gửi Claim dò đáp án:** Ở `v1.0.0`, người dùng rút Claim (`WITHDRAWN`) hoặc bị từ chối (`REJECTED`) có thể gửi lại liên tục nhiều lần trong vài phút để thử vận may trên cùng một món `FOUND`.
3. **Dương tính giả nhóm Hard-Negative (xung đột hãng/màu):** Các cặp cùng danh mục (ví dụ `AirPods màu trắng` vs `Tai nghe Sony màu đen`) có thể vượt ngưỡng `0.55` nếu mô tả cùng khu vực và thời gian gần nhau.

## 2. Phạm vi 3 Thay đổi Delta (So với `v1.0.0`)

### Thay đổi 1: Tự động hết hạn tin `OPEN` quá 30 ngày & Dọn ảnh R2 Idempotent (`moderation` điều phối `reports` + `claims` + `notifications` + `platform`)
- **Migration mới (`alembic`):**
  - Thêm cột `reports.expires_at TIMESTAMPTZ NULL` (mặc định `created_at + 30 ngày` cho tin mới; backfill cho tin `OPEN` hiện có) và cột `reports.media_purged_at TIMESTAMPTZ NULL` (bảo đảm cron dọn R2 idempotent tuyệt đối).
  - Thêm chỉ mục `idx_reports_expires (status, expires_at)` và `idx_reports_media_purge (status, resolved_at, updated_at) WHERE media_purged_at IS NULL`.
  - Cập nhật ràng buộc `CHECK` của `notifications.type` bổ sung **`REPORT_EXPIRED`** và `audit_logs.action` bổ sung **`EXPIRE_REPORTS_CRON`**.
- **Lọc lazy tức thì:** Truy vấn bảng tin công khai và ứng viên Matching thêm điều kiện `(expires_at IS NULL OR expires_at > now_utc)`.
- **Endpoint nội bộ mới (đặt tại Tầng 4 `moderation` để gọi hợp lệ cả `reports` và `claims` không vi phạm DAG):** `POST /api/v1/internal/cron/expire-reports`
  - Xác thực bằng header `X-Cron-Secret` so sánh qua `hmac.compare_digest` (miễn kiểm CSRF cookie; **fail-closed `503`** nếu biến `CRON_SECRET` chưa cấu hình; trả **`403 Forbidden`** nếu sai/thiếu header).
  - Thực hiện idempotent theo thứ tự khóa `R5`:
    1. Chuyển tin `OPEN` có `expires_at <= now_utc` sang `CLOSED` và gửi thông báo In-App loại `REPORT_EXPIRED` cho chủ tin.
    2. Tìm các hồ sơ chưa dọn ảnh (`media_purged_at IS NULL`) đã ở `RESOLVED` (`resolved_at <= now_utc - 30 ngày`) hoặc `CLOSED` (`updated_at <= now_utc - 30 ngày`): thu thập toàn bộ key từ **cả `report_images` lẫn `claim_evidence_images`**, ghi vào `storage_cleanup_queue` (`reason='PII_30D_PURGE'`) và đặt `media_purged_at = now_utc` trong cùng giao dịch DB (gọi lần 2 không xếp hàng trùng!).
    3. Quét và xóa các key tồn đọng trong `storage_cleanup_queue` trên Cloudflare R2 (cập nhật `retry_count`/`last_attempt_at` nếu lỗi).
  - **Response `200 OK`:** `{ "expiredReportsCount": int, "purgedReportsCount": int, "queuedStorageKeys": int, "deletedStorageKeys": int, "failedStorageKeys": int }`.
- **GitHub Actions Cron:** Workflow `.github/workflows/cr01-daily-expiry.yml` chạy `0 19 * * *` UTC (02:00 sáng giờ Việt Nam) dùng `curl --fail --max-time 90 --retry 2` để chịu được Render cold-start.

### Thay đổi 2: Chống Spam Claim Nghiệp vụ (`claims`)
- **Migration index:** Thêm chỉ mục `idx_claims_found_claimant_created (found_report_id, claimant_id, created_at DESC)`.
- **Thứ tự kiểm tra chống hồi quy `v1.0` trong Use Case `submit_claim`:**
  1. Giữ nguyên thứ tự kiểm tra `v1.0` trước: không self-claim (`403`), `FOUND` ở `OPEN`/`UNDER_VERIFICATION` (`409`), và **không có Claim đang hoạt động (`409 Conflict`)** — tuyệt đối kiểm `409` active TRƯỚC `CR-01` `429`!
  2. Kiểm tra lịch sử bảng `claims` theo `(found_report_id, claimant_id)`:
     - Tổng số Claim đã gửi (trừ `CANCELLED` và `AUTO_CLOSED`) đạt **`>= 3` lần** trên cùng món `FOUND` → trả **`429 Too Many Requests`** (`ProblemDetails.code = "CLAIM_MAX_ATTEMPTS_REACHED"`, không có `Retry-After`).
     - Lần gửi gần nhất trên cùng món `FOUND` cách hiện tại **`< 15 phút`** → trả **`429 Too Many Requests`** (`ProblemDetails.code = "CLAIM_COOLDOWN_ACTIVE"`) kèm header **`Retry-After`** (số giây còn lại) và thông báo tiếng Việt thân thiện trong `BlindProofClaimModal`.
- Không ảnh hưởng các Claim vô tội bị tạm giữ `ON_HOLD` và khôi phục khi Moderator `Revoke` (vì không tạo bản ghi Claim mới).

### Thay đổi 3: Nâng cấp Matching v1.1 (`matching` + `evaluation`)
- Tạo chiến lược `MatchingScorerV11` kế thừa `IMatchScorer` (giữ nguyên `MatchingScorerV10` để đối chứng):
  1. **Trích xuất thuộc tính hãng & màu công khai có phân cấp màu:**
     - Màu chuẩn hóa kèm **quan hệ tương thích phân cấp** để tránh phạt oan mô tả tổng quát (như cặp `P-01` `"ốp xanh rêu"` vs `"ốp silicon màu xanh"`): `"xanh"` tương thích với cả `"xanh dương"` và `"xanh lá/rêu"`; `"xám"` tương thích với `"bạc"`.
     - Nhóm hãng phổ biến (`apple/airpods/iphone`, `samsung`, `sony`, `dell`, `asus`, `casio`, `lock&lock`, `honda`, `yamaha`).
  2. **Phạt xung đột tường minh phẳng `-0.20` (áp sau Low-Text Gate):**
     - Với màu và hãng, dùng kiểm tra tập rời nhau có phân cấp: chỉ coi là xung đột khi cả 2 phía đều nêu rõ thuộc tính (`A != ∅ && B != ∅`) và không có phần tử tương thích chung (`compatible(A, B) == ∅`).
     - Nếu xung đột màu **HOẶC** xung đột hãng → áp dụng **1 lần phạt phẳng `-0.20`** (không cộng dồn thành `-0.40`, chặn dưới `0.0`); nếu một phía không nêu màu/hãng thì không phạt.
  3. **Mở rộng từ điển đồng nghĩa khuôn viên** và kiểm tra hiệu chỉnh ngưỡng qua Stratified 5-fold CV (`seed=42`).
- **Kiểm chứng chống Overfitting:** Chạy `python -m evaluation.evaluate_matching` đối chiếu trực tiếp `v1.0` vs `v1.1` trên cả **36 cặp frozen v1.0** lẫn **12 cặp unseen holdout mới (`pairs_cr01_holdout.json`, tạo sau tag `v1.0.0`)** và lưu kết quả tại `docs/evaluation/report-cr01-comparison.md`.

## 3. Phân tích Tác động & Kế hoạch Hoàn tác

| Hạng mục | Tác động | Tương thích ngược & Hoàn tác |
|---|---|---|
| Cơ sở dữ liệu | 1 migration cộng thêm `reports.expires_at`, `reports.media_purged_at`, 3 index và mở rộng `CHECK` (`REPORT_EXPIRED`, `EXPIRE_REPORTS_CRON`) | Hoàn toàn tương thích ngược với dữ liệu `v1.0.0`; hoàn tác bằng `alembic downgrade -1` hoặc đặt `CRON_SECRET` trống. |
| API OpenAPI | Bổ sung 1 endpoint nội bộ `/api/v1/internal/cron/expire-reports`, bổ sung enum `REPORT_EXPIRED` vào `NotificationType` và mã lỗi `429` (`CLAIM_*`) trên `POST /claims` | Không đổi hay xóa bất kỳ trường dữ liệu/chữ ký hiện có nào của `v1.0.0`. |
| Quy tắc Nghiệp vụ | Mở rộng `R5` (khóa `expire-reports`), `R8` (`MatchingScorerV11`), `R9` (`RESOLVED/CLOSED + 30d` gồm cả `claim_evidence_images`), `R12` (DB-backed Claim `429`) | Giữ nguyên toàn bộ bất biến bảo mật & FSM của `v1.0.0`. |
| Matching | Bật bằng cấu hình `MATCH_SCORER_VERSION=v1.1` | Hoàn tác tức thì về `v1.0` bằng đổi biến môi trường `MATCH_SCORER_VERSION=v1.0` không cần deploy lại. |
| Frontend | `BlindProofClaimModal` hiển thị đếm ngược `Retry-After` khi `429`; `NotificationPopover` hiển thị biểu tượng `Clock` cho `REPORT_EXPIRED` | Không làm thay đổi luồng hợp lệ của `v1.0.0`. |

## 4. Bộ Kiểm thử Hồi quy Bắt buộc (`backend/tests/regression/test_cr01_regression.py`)

Mọi kiểm thử sau phải chạy **XANH 100%** sau khi áp dụng `CR-01`:
1. `test_v10_public_feed_and_search_unchanged`: Tin mới (`< 30 ngày`) vẫn hiển thị, lọc và tìm kiếm tiếng Việt không dấu đúng như `v1.0.0`.
2. `test_v10_privacy_blur_and_orig_acl_intact`: Guest (`401`)/User/Claimant (`403`) vẫn bị chặn khi truy cập `orig.webp`; thẻ SV vẫn che MSSV.
3. `test_v10_claim_approve_on_hold_revoke_restore_no_spam_penalty`: Claim `ON_HOLD` được khôi phục sau `Revoke` không bị tính là vi phạm giới hạn 3 lần của `CR-01`.
4. `test_v10_handover_code_and_lost_auto_resolve_intact`: Luồng bàn giao 6 ký tự và tự đóng `LOST` vẫn nguyên vẹn.
5. `test_v10_active_claim_409_precedes_cr01_429`: Người dùng đang có Claim mở gửi trùng trong vòng 15 phút vẫn nhận `409 Conflict` (không bị đổi thành `429`).
6. `test_v10_csrf_still_enforced_after_cron_route`: Mọi endpoint ghi của người dùng vẫn đòi hỏi `X-CSRF-Token` sau khi thêm route cron miễn CSRF.
7. `test_cr01_cron_auth_fail_closed_503_and_403`: Thiếu `CRON_SECRET` trả `503`; sai `X-Cron-Secret` trả `403`.
8. `test_cr01_30day_expiry_lazy_and_cron_idempotent`: Tin quá 30 ngày biến mất ngay khỏi feed/Matching, cron chạy 2 lần liên tiếp không gửi trùng `REPORT_EXPIRED` và không xếp hàng trùng `storage_cleanup_queue` (nhờ `media_purged_at`), dọn cả `report_images` lẫn `claim_evidence_images`.
9. `test_cr01_claim_antispam_returns_429_with_retry_after`: Gửi quá 3 lần nhận `429 CLAIM_MAX_ATTEMPTS_REACHED`; gửi trong 15 phút nhận `429 CLAIM_COOLDOWN_ACTIVE` kèm header `Retry-After`.
10. `test_cr01_matching_v11_reduces_hard_negative_fp_without_hurting_recall`: Xác nhận `v1.1` giảm False Positive xung đột màu/hãng trên 12 cặp unseen holdout mà không làm tụt Recall trên 36 cặp frozen (kể cả `P-01` `"xanh rêu"` vs `"xanh"`).

## 5. Bằng chứng Xác minh (Hoàn thiện khi đóng PR `CR-01` → tag `v1.1.0`)

- **Nhánh & Sub-PRs:** `maintenance/CR-01-antispam-expiry-matching-v11` (liên kết sub-PR `CR-01a`, `CR-01b`, `CR-01c`, `CR-01d` kèm người review chéo từng sub-PR).
- **Kết quả CI:** Link chạy GitHub Actions xanh 100% (`pytest backend/tests`, `tests/regression/`, `tests/architecture/`, `redocly lint`, `frontend build/test`, `check-no-emoji`).
- **Kết quả Benchmark đối chứng:** Tệp `docs/evaluation/report-cr01-comparison.md` (xuất từ CLI ở `US-21`: bảng `v1.0` vs `v1.1` trên 36 frozen + 12 unseen + Stratified 5-fold CV).
- **Tag phát hành:** `v1.0.0` (trước CR-01) → `v1.1.0` (sau khi merge CR-01).
