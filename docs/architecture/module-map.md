# Bản đồ Module, Port Công khai & Quyền Sở hữu (Module Map)

Tài liệu xác định rõ ranh giới sở hữu giữa 4 thành viên để hạn chế xung đột Git và khóa ranh giới import liên module.

## 1. Bảng phân công Module & Tầng DAG

| Module | Tầng DAG | Chủ sở hữu (DRI) | Phụ thuộc cho phép (chỉ qua `ports.py`) | Bảng PostgreSQL sở hữu |
|---|---|---|---|---|
| `platform` | Tầng 0 | **Thịnh (SM)** | Không phụ thuộc module nghiệp vụ nào | `audit_logs`, `storage_cleanup_queue` |
| `auth` | Tầng 1 | **Thịnh (SM)** | `platform` | `users`, `refresh_tokens` |
| `notifications` | Tầng 1 | **Dũng** | `platform`, `auth.ports.IUserLookup` *(cạnh cùng tầng duy nhất được phép)* | `notifications` |
| `reports` | Tầng 2 | **Hiếu (PO)** *(chính: `US-04, US-05`; Quang Anh phụ trách `US-03, US-07`; Dũng phụ trách `US-06`)* | `platform`, `auth.ports`, `notifications.ports` | `item_categories`, `campus_zones`, `zone_edges`, `reports`, `report_images` |
| `matching` | Tầng 3 | **Thịnh (SM)** | `platform`, `auth.ports`, `reports.ports`, `notifications.ports` | `match_candidates` |
| `claims` | Tầng 3 | **Quang Anh** | `platform`, `auth.ports`, `reports.ports`, `notifications.ports` | `claims`, `claim_evidence_images` |
| `moderation` | Tầng 4 | **Dũng** | `platform`, `auth.ports`, `reports.ports`, `matching.ports`, `claims.ports`, `notifications.ports` | Không sở hữu bảng riêng (điều phối, đọc thống kê & chạy Cron `CR-01`) |
| `evaluation` | Ngoại tuyến | **Thịnh (DRI) + Hiếu** | `matching.ports`, `reports.ports`, `platform.ports` (chỉ chạy CLI/CI) | Không đụng DB production |

## 2. Danh sách Port Công khai (`<module>/ports.py`)

### `platform/ports.py` & `platform/domain/text_norm.py`
- `platform/domain/text_norm.py` *(thuần Python, xuất qua `platform.ports` để `reports` và `matching` dùng chung)*: `normalize_vietnamese_ascii(text) -> str` (`NFC -> lower -> đ/d -> bỏ dấu NFD`), `tokenize_vietnamese(text) -> list[str]`.
- `IClock`: `now_utc() -> datetime`
- `IFileStorage`: `put_bytes(key, data, content_type)`, `delete_objects(keys)`, `presign_get(key, expires_seconds, cache_control)` *(bản local dùng HMAC-signed URL tại `/api/v1/local-storage/{signed_token}`)*
- `IUnitOfWork`: context manager `commit()`, `rollback()`, `flush()`
- `IDomainEventBus`: `publish(event)`, `subscribe(event_type, handler)` *(sự kiện: `ReportPublishedEvent`, `LostReportResolvedEvent`)*
- `IAuditLogger`: `record(actor_id: UUID | None, actor_role: str, action: str, entity_type: str, entity_id: UUID, report_id: UUID | None, reason: str | None, metadata: dict)`
- `IAuditLogReader`: `list_by_report(report_id: UUID) -> list[AuditLogRecord]`, `count_by_report(report_id: UUID) -> int`
- `IStorageCleanupQueue`: `enqueue(r2_keys: list[str], reason: str) -> list[UUID]`, `fetch_pending(limit: int, max_retries: int = 5)`, `pending_batch(after: CleanupItem | None, limit: int)`, `mark_deleted(ids: list[UUID])`, `record_failure(id: UUID, now_utc: datetime)`

### `auth/ports.py`
- `ICurrentUser`: `get_optional() -> AuthenticatedUser | None`, `require_user() -> AuthenticatedUser`, `require_moderator() -> AuthenticatedUser`
- `IUserLookup`: `get_by_id(user_id) -> UserSummary | None`, `get_by_ids(user_ids) -> dict[UUID, UserSummary]`, `list_moderator_ids() -> list[UUID]` *(với `UserSummary(id, email, full_name, role, created_at)`)*

### `notifications/ports.py`
- `INotificationService`: `notify(user_id, notif_type, title, message, target_url)`
- `INotificationBatch.notify_many(deliveries, notif_type, title, message)` tại US-09 nhận các cặp người nhận và đường dẫn. Bộ chuyển đổi `notifications/infrastructure/batch.py` tra người nhận và ghi theo lô trong cùng giao dịch, giữ từng thông báo và một lần gọi cổng email cho mỗi cặp.
- `IEmailSender`: `send(to_email, subject, body)` *(v1.0 dùng `LogEmailSender`)*

### `reports/ports.py`

- Đánh giá ngoại tuyến dùng `LocationGraph` và `category_affinity` để tính ngữ cảnh từ danh mục đối chiếu với seed.
- `IClaimParticipationPort.has_claim(found_id, actor)` kiểm tra xung đột quyền xem ảnh gốc theo R2. Cổng do `reports` định nghĩa và được nối với bộ đọc của `claims` tại `composition_root.py`. Chỉ trả về giá trị đúng hoặc sai.
- `IImageFeaturePort` do `reports` định nghĩa, nối `LightweightImageFeatureAdapter` tại `composition_root.py` từ Sprint 2. `extract_features(image: Image.Image) -> ImageFeatureVector | None` đọc ảnh RGB đã xoay, thu nhỏ và xóa siêu dữ liệu trong phạm vi xử lý của báo cáo. Bộ trích xuất không sửa hoặc giữ ảnh sau khi trả kết quả.
- `ITextFeaturePort` *(outbound port do `reports` định nghĩa, adapter từ `matching` nối ở `composition_root.py`)*: `extract_term_counts(title: str, public_description: str, masked_identifier: str | None, zone_name: str | None) -> dict[str, int]`
- `ICampusCatalogPort`: `get_category(code)`, `get_category_affinity(c1, c2) -> float`, `get_compatible_category_codes(code) -> list[str]`, `get_zone_distance(z1, z2) -> int | None`
- `IReportReadPort`:
  - `get_report_summary(report_id)` và `get_report_summaries(report_ids: list[UUID]) -> dict[UUID, MatchingCandidateReport]`
  - `list_matching_candidates(target_type, compatible_category_codes, min_occurred_at, max_occurred_at, exclude_reporter_id, limit=200, *, source) -> list[MatchingCandidateReport]` *(kèm vector ảnh và `text_term_counts`, dùng tin nguồn để xếp theo khoảng cách thời gian và khóa theo thứ tự mã)*
  - `public_cards(report_ids) -> dict[UUID, dict]` trả các thẻ công khai của tin còn hoạt động.
  - `get_moderation_report_detail(report_id)`
  - `pickup_details(report_id) -> PickupDetails` chỉ mang thông tin nhận đồ theo cách lưu giữ, không mang số tủ hay ghi chú xác minh.
  - `claim_cards(report_ids)` lấy thẻ tin nhặt theo lô, gồm lịch sử. `pickup_locations(report_ids)` chỉ đọc nơi nhận cho những yêu cầu đã duyệt đủ quyền xem phiếu.
  - `list_report_image_r2_keys(report_id) -> list[str]`
  - `get_dashboard_report_stats() -> DashboardReportStats`
- `IReportStatusPort`:
  - `lock_reports_for_update(report_ids: list[UUID])` *(luôn sắp `ORDER BY id ASC`)*
  - `mark_under_verification(found_id)`
  - `mark_open(found_id)` *(được `claims` gọi sau khi xác nhận 0 Claim hoạt động và `status == UNDER_VERIFICATION` / khi `revoke`)*
  - `mark_awaiting_handover(found_id)`
  - `mark_resolved(report_id, resolved_at)`
  - `mark_removed(report_id)` *(chấp nhận cả `LOST` và `FOUND`)*
- `IReportExpiryPort` phục vụ `CR-01`. `lock_due(now, cutoff)` khóa các tin đến hạn theo thứ tự mã. `close(ident, status, now)` đóng tin đang mở. `detach_media(ids, now)` gỡ ảnh và ghi dấu đã xếp hàng trong cùng giao dịch.

### `matching/ports.py`

- Đánh giá ngoại tuyến dùng `TextFeatures`, `compare`, `LightweightImageFeatureAdapter`, `context_score`, `image_score` và `total_score` để áp dụng cùng thuật toán v1.0.
- `IMatchScorer` cung cấp `version`, `text_model(documents)` và `score(text, image, context, left, right)`. Hai chuỗi đối chiếu hãng và màu chỉ gồm tiêu đề và mô tả công khai. Cả ứng dụng và công cụ đánh giá dùng `MatchingScorerV10` hoặc `MatchingScorerV11`.
- `IMatchingService`: `compute_matches_for_report(report_id)`, `get_top_matches_for_moderator(found_report_id) -> list[ModeratorMatchHint]`, `get_match_for_pair(lost_report_id, found_report_id) -> ModeratorMatchHint | None`

### `claims/ports.py`
- `IClaimQueryPort`:
  - `require_independent(found_id, reporter_id)` chặn người tham gia xử lý hồ sơ của chính mình. Truy vấn nhóm hàng đợi chỉ đọc thông tin từ các bảng liên quan để lọc, sắp xếp và phân trang trong một lần truy vấn. Dữ liệu trả qua cổng là các đối tượng bất biến.
  - `list_claims_for_found_report(found_id)`
  - `linked_found_ids(lost_id) -> set[UUID]` (gồm cả yêu cầu đã kết thúc để khóa đủ tin trước khi gỡ liên kết)
  - `count_past_rejections(user_id) -> int`
  - `list_queue_grouped_by_found(status_tab, page, page_size)`
  - `list_finder_handovers(finder_user_id) -> list[FinderHandoverItem]` *(phục vụ `GET /api/v1/me/finder-handovers` — không lộ `handover_code` hay `proof_text`)*
  - `get_dashboard_claim_stats(now_utc) -> DashboardClaimStats`
- `IClaimResolutionPort`:
  - `approve_claim(claim_id, moderator_id, note)`
  - `request_more_info(claim_id, moderator_id, question)`
  - `reject_claim(claim_id, moderator_id, reason)`
  - `revoke_approval(claim_id, moderator_id, reason) -> UUID` (trả mã định danh tin nhặt)
  - `cancel_all_open_claims_for_removed_report(found_id, moderator_id, reason) -> list[str]` *(trả danh sách R2 key `claim_evidence_images` cần đưa vào `storage_cleanup_queue`)*
  - `unlink_removed_lost_report(lost_id)`
- `IClaimMediaPort.collect_evidence_r2_keys_for_reports(report_ids: list[UUID]) -> list[str]` khóa yêu cầu sau khi khóa tin nhặt, gỡ ảnh bằng chứng và trả các khóa để xếp hàng dọn sau 30 ngày.

## 3. Quy tắc kiểm soát tệp dùng chung & Phân quyền Router

- `backend/app/composition_root.py`, `backend/app/main.py`, `ci-cd/`, `alembic/env.py` và `tests/architecture/` là các tệp dùng chung. Tác giả tự rà soát tác động lên các module liên quan và ghi kết quả trong PR.
- **`moderation/presentation/router.py` (Tầng 4)** sở hữu toàn bộ nhóm route `/api/v1/moderation/*` (ủy quyền nghiệp vụ `approve`, `request-info`, `reject`, `revoke` sang `claims.ports.IClaimResolutionPort`) và điều phối endpoint cron `CR-01` `POST /api/v1/internal/cron/expire-reports` (để hợp lệ khi gọi đồng thời `reports`, `claims`, `notifications` và `platform` mà không vi phạm DAG).
- Mọi PR có file migration Alembic mới phải gắn nhãn **`migration`**, vượt qua kiểm tra `alembic heads == 1` và merge tuần tự từng PR một (không sửa migration đã merge).
