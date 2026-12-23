# Bản đồ Module, Port Công khai & Quyền Sở hữu (Module Map)

Tài liệu xác định rõ ranh giới sở hữu giữa 4 thành viên để hạn chế xung đột Git và khóa ranh giới import liên module.

## 1. Bảng phân công Module & Tầng DAG

| Module | Tầng DAG | Chủ sở hữu | Phụ thuộc cho phép (chỉ qua `ports.py`) | Bảng PostgreSQL sở hữu |
|---|---|---|---|---|
| `platform` | Tầng 0 | **Thịnh (SM)** | Không phụ thuộc module nghiệp vụ nào | `audit_logs`, `storage_cleanup_queue` |
| `auth` | Tầng 1 | **Thịnh (SM)** | `platform` | `users`, `refresh_tokens` |
| `notifications` | Tầng 1 | **Dũng** | `platform`, `auth.ports` | `notifications` |
| `reports` | Tầng 2 | **Hiếu (PO)** | `platform`, `auth.ports`, `notifications.ports` | `item_categories`, `campus_zones`, `zone_edges`, `reports`, `report_images` |
| `matching` | Tầng 3 | **Thịnh (SM)** | `platform`, `reports.ports`, `notifications.ports` | `match_candidates` |
| `claims` | Tầng 3 | **Quang Anh** | `platform`, `auth.ports`, `reports.ports`, `notifications.ports` | `claims`, `claim_evidence_images` |
| `moderation` | Tầng 4 | **Dũng** | `platform`, `auth.ports`, `reports.ports`, `matching.ports`, `claims.ports`, `notifications.ports` | Không sở hữu bảng riêng (điều phối & đọc thống kê) |
| `evaluation` | Ngoại tuyến | **Thịnh + Hiếu** | `matching.domain` (chỉ chạy CLI/CI) | Không đụng DB production |

## 2. Danh sách Port Công khai (`<module>/ports.py`)

### `platform/ports.py`
- `IClock`: `now_utc() -> datetime`
- `IFileStorage`: `put_bytes(key, data, content_type)`, `delete_objects(keys)`, `presign_get(key, expires_seconds, cache_control)`
- `IUnitOfWork`: context manager `commit()`, `rollback()`, `flush()`
- `IDomainEventBus`: `publish(event)`, `subscribe(event_type, handler)`
- `IAuditLogger`: `record(actor_id, actor_role, action, entity_type, entity_id, reason, metadata)`
- `IStorageCleanupQueue`: `enqueue(r2_keys)`, `fetch_pending(limit)`, `mark_deleted(ids)`

### `auth/ports.py`
- `ICurrentUser`: `get_optional() -> AuthenticatedUser | None`, `require_user() -> AuthenticatedUser`, `require_moderator() -> AuthenticatedUser`
- `IUserLookup`: `get_by_id(user_id) -> UserSummary | None`, `get_by_ids(user_ids) -> dict[UUID, UserSummary]`

### `notifications/ports.py`
- `INotificationService`: `notify(user_id, notif_type, title, message, target_url)`
- `IEmailSender`: `send(to_email, subject, body)` *(v1.0 dùng `LogEmailSender`)*

### `reports/ports.py`
- `IImageFeaturePort` *(outbound port do `reports` định nghĩa, adapter từ `matching` nối ở `composition_root.py`)*: `extract_features(image_bytes) -> ImageFeatureVector`
- `ICampusCatalogPort`: `get_category(code)`, `get_category_affinity(c1, c2) -> float`, `get_zone_distance(z1, z2) -> int | None`
- `IReportReadPort`: `get_report_summary(report_id)`, `list_matching_candidates(target_type, category_code, min_occurred_at, limit=200)`, `get_moderation_report_detail(report_id)`
- `IReportStatusPort`: `lock_reports_for_update(report_ids: list[UUID])`, `mark_under_verification(found_id)`, `mark_open_if_no_active_claims(found_id)`, `mark_awaiting_handover(found_id)`, `mark_resolved(report_id)`, `mark_removed(found_id)`

### `matching/ports.py`
- `IMatchingService`: `compute_matches_for_report(report_id)`, `get_top_matches_for_moderator(found_report_id) -> list[ModeratorMatchHint]`

### `claims/ports.py`
- `IClaimQueryPort`: `list_claims_for_found_report(found_id)`, `count_past_rejections(user_id) -> int`, `list_queue_grouped_by_found(status_tab, page, page_size)`
- `IClaimResolutionPort`: `approve_claim(claim_id, moderator_id, note)`, `request_more_info(claim_id, moderator_id, question)`, `reject_claim(claim_id, moderator_id, reason)`, `revoke_approval(claim_id, moderator_id, reason)`, `cancel_all_open_claims_for_removed_report(found_id, moderator_id, reason)`

## 3. Quy tắc kiểm soát tệp dùng chung

- `backend/app/composition_root.py`, `backend/app/main.py`, `ci-cd/`, `alembic/env.py` và `tests/architecture/` do **Thịnh (SM)** phụ trách rà soát.
- Mọi PR có file migration Alembic mới phải gắn nhãn **`migration`** và merge tuần tự từng PR một (không sửa migration đã merge vào nhánh chính).
