# US-21: Bảo trì `CR-01` — Hết hạn 30 ngày, Anti-Spam Claim `429`, Matching v1.1 & Regression

| Mục | Giá trị |
|---|---|
| Module | `reports` + `claims` + `matching` + `evaluation` |
| Ưu tiên | Must |
| Story point | 4 |
| Sprint | Sprint 3 (sau tag `v1.0.0`) |
| Phụ trách | Thịnh (Matching v1.1 & Regression — 1.5 SP) + Hiếu (Hết hạn 30 ngày & R2 — 1.5 SP) + Quang Anh (Anti-Spam Claim `429` — 1 SP) + Dũng (Cron workflow) |
| Phụ thuộc | Hoàn tất `US-01..US-19` và gắn tag Git `v1.0.0` |

## Bối cảnh

Đây là sản phẩm bắt buộc cho chủ đề **Software Maintenance** (*"maintenance change request with regression tests"*). Thực hiện trên nhánh riêng `maintenance/CR-01-...` sau khi chốt `v1.0.0`, bám sát toàn bộ phân tích tác động trong [CR-01](../maintenance/CR-01-antispam-expiry-matching-v11.md).

## User story

Là đội vận hành CampusFind sau bản phát hành `v1.0.0`, tôi muốn áp dụng gói bảo trì `CR-01` để tự động đóng tin quá 30 ngày kèm dọn ảnh PII trên R2, chống spam Claim bằng giới hạn `429`, và nâng cấp Matching v1.1 giảm dương tính giả mà không làm hỏng bất kỳ chức năng nào của `v1.0.0`.

## Tiêu chí chấp nhận (AC)

1. **Given** migration `CR-01` bổ sung `reports.expires_at` (`created_at + 30 ngày`) **When** tin `OPEN` đã quá 30 ngày **Then** bộ lọc lazy loại tin đó ngay khỏi bảng tin công khai và ứng viên Matching; khi gọi `POST /api/v1/internal/cron/expire-reports` với `X-Cron-Secret` hợp lệ (`hmac.compare_digest`), tin quá hạn chuyển `CLOSED` kèm thông báo, hồ sơ `RESOLVED > 30 ngày` đưa key ảnh vào `storage_cleanup_queue` và xóa trên R2 (idempotent; thiếu `CRON_SECRET` trả fail-closed `503`; sai secret trả `403`).
2. **Given** người dùng đã gửi 3 Claim (không tính `CANCELLED`/`AUTO_CLOSED`) trên cùng 1 món `FOUND`, HOẶC vừa gửi Claim trên món đó trong vòng `< 15 phút` **When** gửi tiếp `POST /api/v1/reports/{id}/claims` **Then** trả **`429 Too Many Requests`** (`ProblemDetails`) kèm header `Retry-After` và UI hiển thị thời gian chờ bằng tiếng Việt; Claim `ON_HOLD` được khôi phục sau `Revoke` **không** bị tính là spam.
3. **Given** `MatchingScorerV11` bổ sung phạt `-0.20` khi cả hai báo cáo nêu rõ thương hiệu hoặc màu sắc mâu thuẫn + từ điển đồng nghĩa mở rộng **When** chạy `evaluate_matching.py` đối chiếu `v1.0` vs `v1.1` trên **cả 36 cặp frozen lẫn 12 cặp unseen holdout mới (`pairs_cr01_holdout.json`)** **Then** xuất `docs/evaluation/report-cr01-comparison.md` chứng minh giảm False Positive Hard-Negative mà không rò rỉ tập test.
4. **Given** bộ kiểm thử hồi quy `backend/tests/regression/test_cr01_regression.py` (tối thiểu 7 kịch bản ở mục 4 của `CR-01`) **When** chạy toàn bộ `pytest` **Then** 100% test `v1.0.0` cũ + test hồi quy + architecture tests xanh hoàn toàn; cập nhật OpenAPI 3.1 (vượt qua Redocly lint) và gắn tag **`v1.1.0`** sau khi merge.

## Hợp đồng API (Delta bổ sung vào OpenAPI ở PR `CR-01`)

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/v1/internal/cron/expire-reports` | Endpoint cron nội bộ hết hạn 30 ngày & dọn R2 (`X-Cron-Secret`) |
| POST | `/api/v1/reports/{foundReportId}/claims` | Bổ sung mã phản hồi `429 Too Many Requests` + `Retry-After` |

## Dữ liệu & Luật áp dụng

- 1 migration Alembic cộng thêm `reports.expires_at` + index `idx_reports_expires` (tương thích ngược).
- Workflow `.github/workflows/cr01-daily-expiry.yml` (`curl --max-time 90 --retry 2`).
- Tuân thủ `R8`, `R9`, `R12`, [ADR-0010](../adr/0010-cr01-maintenance-boundary.md).

## Giao diện

- Thông báo trạng thái `429` thân thiện hiển thị số phút chờ còn lại trên `BlindProofClaimModal`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: `MatchingScorerV11` phạt xung đột hãng/màu và không phạt khi 1 phía không nêu màu; kiểm tra `X-Cron-Secret` fail-closed `503`.
- Regression suite: đủ 7 kịch bản bắt buộc trong `backend/tests/regression/test_cr01_regression.py`.
- CI check: đối chứng `v1.0` vs `v1.1` trên 36 frozen + 12 unseen pairs + 5-fold CV.

## Ngoài phạm vi

- Không thay đổi chữ ký hay hành vi bất kỳ endpoint công khai nào khác của `v1.0.0`.
