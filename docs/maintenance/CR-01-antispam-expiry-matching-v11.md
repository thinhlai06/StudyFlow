# CR-01: Tự động Hết hạn 30 ngày, Chống Spam Claim (429) & Nâng cấp Matching v1.1

| Mục | Giá trị |
|---|---|
| Mã CR | `CR-01` (ánh xạ `US-21`, 4 SP) |
| Phiên bản gốc → Đích | `v1.0.0` → `v1.1.0` |
| Trạng thái | Đã duyệt kế hoạch (triển khai sau khi gắn tag `v1.0.0` ở Sprint 3) |
| Chủ trì & Phối hợp | Thịnh (Matching v1.1 + Regression Suite), Hiếu (Hết hạn 30 ngày + dọn R2), Quang Anh (Chống spam Claim `429`), Dũng (Thông báo hết hạn + Cron workflow) |

## 1. Nguồn kích hoạt & Vấn đề cần giải quyết sau `v1.0.0`

Sau khi hoàn thiện `v1.0.0` và chạy báo cáo thực nghiệm Matching trên 36 cặp:
1. **Tồn đọng dữ liệu cũ & rủi ro lưu giữ PII lâu dài:** Tin `OPEN` để quên hàng tháng làm phình tập ứng viên Matching; ảnh gốc của hồ sơ `RESOLVED` lưu mãi trên Cloudflare R2 tiềm ẩn rủi ro quyền riêng tư.
2. **Lạm dụng gửi Claim dò đáp án:** Ở `v1.0.0`, người dùng rút Claim (`WITHDRAWN`) hoặc bị từ chối (`REJECTED`) có thể gửi lại liên tục nhiều lần trong vài phút để thử vận may trên cùng một món `FOUND`.
3. **Dương tính giả nhóm Hard-Negative (xung đột hãng/màu):** Các cặp cùng danh mục (ví dụ `AirPods màu trắng` vs `Tai nghe Sony màu đen`) có thể vượt ngưỡng `0.55` nếu mô tả cùng khu vực và thời gian gần nhau.

## 2. Phạm vi 3 Thay đổi Delta (So với `v1.0.0`)

### Thay đổi 1: Tự động hết hạn tin `OPEN` quá 30 ngày & Dọn ảnh R2 (`reports` + `platform`)
- **Migration mới (`alembic`):** Thêm cột `reports.expires_at TIMESTAMPTZ NULL` (mặc định `created_at + 30 ngày` cho tin mới; backfill cho tin `OPEN` hiện có) và index `idx_reports_expires (status, expires_at)`.
- **Lọc lazy tức thì:** Truy vấn bảng tin công khai và ứng viên Matching thêm điều kiện `(expires_at IS NULL OR expires_at > now_utc)`.
- **Endpoint nội bộ mới (chỉ xuất hiện từ `CR-01`):** `POST /api/v1/internal/cron/expire-reports`
  - Xác thực bằng header `X-Cron-Secret` so sánh qua `hmac.compare_digest` (miễn kiểm CSRF cookie; **fail-closed `503`** nếu biến `CRON_SECRET` chưa cấu hình).
  - Thực hiện idempotent: (a) chuyển tin `OPEN` có `expires_at <= now_utc` sang `CLOSED` và gửi thông báo In-App cho chủ tin; (b) đưa object R2 của các hồ sơ `RESOLVED` quá 30 ngày vào `storage_cleanup_queue`; (c) quét và xóa các key tồn đọng trong `storage_cleanup_queue` trên Cloudflare R2.
- **GitHub Actions Cron:** Lập lịch chạy `0 19 * * *` UTC (02:00 sáng giờ Việt Nam) dùng `curl --fail --max-time 90 --retry 2` để chịu được Render cold-start.

### Thay đổi 2: Chống Spam Claim Nghiệp vụ (`claims`)
- Trong Use Case `submit_claim`: kiểm tra lịch sử bảng `claims` theo `(found_report_id, claimant_id)`:
  1. Nếu tổng số Claim đã gửi (trừ trạng thái `CANCELLED` và `AUTO_CLOSED`) đạt **`>= 3` lần** trên cùng một món `FOUND` → trả **`429 Too Many Requests`** (`CLAIM_MAX_ATTEMPTS_REACHED`).
  2. Nếu lần gửi gần nhất trên cùng món `FOUND` cách hiện tại **`< 15 phút`** → trả **`429 Too Many Requests`** kèm header `Retry-After` (số giây còn lại) và thông báo tiếng Việt thân thiện trên UI.
- Không ảnh hưởng các Claim vô tội bị tạm giữ `ON_HOLD` và khôi phục khi Moderator `Revoke` (vì không tạo bản ghi Claim mới).

### Thay đổi 3: Nâng cấp Matching v1.1 (`matching` + `evaluation`)
- Tạo chiến lược `MatchingScorerV11` kế thừa `IMatchScorer` (giữ nguyên `MatchingScorerV10` để đối chứng):
  1. **Trích xuất thuộc tính hãng & màu công khai:** Áp dụng bộ từ điển chuẩn hóa màu cơ bản (`đen, trắng, xanh dương, xanh lá/rêu, đỏ, hồng, nâu, xám, bạc, vàng`) và nhóm hãng phổ biến (`apple/airpods/iphone, samsung, sony, dell, asus, casio, lock&lock, honda, yamaha`).
  2. **Phạt xung đột tường minh (`-0.20`):** Nếu cả `LOST` và `FOUND` đều nêu rõ màu hoặc hãng khác nhau hoàn toàn (ví dụ `trắng` vs `đen`, `apple` vs `sony`) → áp dụng phạt `-0.20` (chặn dưới `0.0`) và ghi nhận không phải lỗi cho trường hợp một phía không nêu màu/hãng.
  3. **Mở rộng từ điển đồng nghĩa khuôn viên** và kiểm tra hiệu chỉnh ngưỡng qua 5-fold CV.
- **Kiểm chứng chống Overfitting:** Chạy `evaluate_matching.py` đối chiếu trực tiếp `v1.0` vs `v1.1` trên cả **36 cặp frozen v1.0** lẫn **12 cặp unseen holdout mới (`pairs_cr01_holdout.json`)** và lưu kết quả tại `docs/evaluation/report-cr01-comparison.md`.

## 3. Phân tích Tác động & Kế hoạch Hoàn tác

| Hạng mục | Tác động | Tương thích ngược & Hoàn tác |
|---|---|---|
| Cơ sở dữ liệu | 1 migration cộng thêm cột `expires_at` (nullable) | Hoàn toàn tương thích ngược với code `v1.0.0`; hoàn tác bằng `alembic downgrade -1` hoặc đặt `CRON_SECRET` trống. |
| API OpenAPI | Bổ sung 1 endpoint nội bộ `/api/v1/internal/cron/expire-reports` và mã `429` trên `POST /claims` | Không đổi chữ ký hay trường dữ liệu trả về của bất kỳ endpoint `v1.0.0` nào. |
| Matching | Bật bằng cấu hình `MATCH_SCORER_VERSION=v1.1` | Hoàn tác tức thì về `v1.0` bằng đổi biến môi trường `MATCH_SCORER_VERSION=v1.0` không cần deploy lại. |

## 4. Bộ Kiểm thử Hồi quy Bắt buộc (`backend/tests/regression/test_cr01_regression.py`)

Mọi kiểm thử sau phải chạy **XANH 100%** sau khi áp dụng `CR-01`:
1. `test_v10_public_feed_and_search_unchanged`: Tin mới (`< 30 ngày`) vẫn hiển thị, lọc và tìm kiếm tiếng Việt không dấu đúng như `v1.0.0`.
2. `test_v10_privacy_blur_and_orig_acl_intact`: Guest/User/Claimant vẫn bị `403` khi truy cập `orig.webp`; thẻ SV vẫn che MSSV.
3. `test_v10_claim_approve_on_hold_revoke_restore_no_spam_penalty`: Claim `ON_HOLD` được khôi phục sau `Revoke` không bị tính là vi phạm giới hạn 3 lần của `CR-01`.
4. `test_v10_handover_code_and_lost_auto_resolve_intact`: Luồng bàn giao 6 ký tự và tự đóng `LOST` vẫn nguyên vẹn.
5. `test_cr01_30day_expiry_lazy_and_cron_idempotent`: Tin quá 30 ngày biến mất ngay khỏi feed/Matching và cron gọi 2 lần liên tiếp cho kết quả đồng nhất.
6. `test_cr01_claim_antispam_returns_429_with_retry_after`: Gửi quá 3 lần hoặc trong vòng 15 phút nhận `429 ProblemDetails`.
7. `test_cr01_matching_v11_reduces_hard_negative_fp_without_hurting_recall`: Xác nhận `v1.1` giảm False Positive xung đột màu/hãng trên 12 cặp unseen holdout mà không làm tụt Recall trên 36 cặp frozen.
