# Từ điển Dữ liệu (PostgreSQL 16 Data Dictionary)

Mọi khóa chính nghiệp vụ dùng `UUID` (`uuid4`), mọi mốc thời gian dùng `TIMESTAMPTZ` lưu UTC (R4), chuỗi enum kiểm tra bằng ràng buộc `CHECK` trong PostgreSQL.

## 1. Bảng `users` (Module `auth`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | Định danh người dùng |
| `email` | `VARCHAR(255)` | `NOT NULL, UNIQUE` | Chuẩn hóa chữ thường, trim |
| `full_name` | `VARCHAR(120)` | `NOT NULL` | Họ tên hiển thị |
| `password_hash` | `TEXT` | `NOT NULL` | Băm Argon2id (`19 MiB, t=2, p=1`) |
| `role` | `VARCHAR(20)` | `NOT NULL, CHECK IN ('USER','MODERATOR')` | Vai trò RBAC (R1) |
| `created_at` / `updated_at` | `TIMESTAMPTZ` | `NOT NULL` | UTC |

## 2. Bảng `refresh_tokens` (Module `auth`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `FK -> users.id ON DELETE CASCADE, NOT NULL` | |
| `family_id` | `UUID` | `NOT NULL` | Nhóm phiên dùng phát hiện reuse token |
| `token_hash` | `VARCHAR(64)` | `NOT NULL, UNIQUE` | SHA-256 hex của refresh token |
| `replaced_by_id` | `UUID` | `NULL` | ID token thay thế khi xoay vòng |
| `used_at` | `TIMESTAMPTZ` | `NULL` | Dùng kiểm tra cửa sổ ân hạn 10 giây đa tab (R1) |
| `revoked_at` | `TIMESTAMPTZ` | `NULL` | Khác NULL khi đã đăng xuất/thu hồi |
| `expires_at` | `TIMESTAMPTZ` | `NOT NULL` | `created_at + 7 ngày` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Index:** `idx_refresh_tokens_family (family_id)`, `idx_refresh_tokens_user (user_id)`.

## 3. Bảng Danh mục & Khu vực (`item_categories`, `campus_zones`, `zone_edges` — Module `reports`)

- `item_categories`: `code PK VARCHAR(40)`, `name VARCHAR(100) NOT NULL`, `force_blur_found BOOLEAN NOT NULL`, `sort_order INT NOT NULL`. Seed 8 dòng (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS` có `force_blur_found = true`; 5 danh mục còn lại `false`).
- `campus_zones`: `code PK VARCHAR(40)`, `name VARCHAR(120) NOT NULL`, `sort_order INT NOT NULL`. Seed 8 khu vực (`LIBRARY`, `HALL_A1`, `HALL_B1`, `LAB_C`, `CANTEEN`, `DORM`, `SPORTS`, `PARKING_GATE`).
- `zone_edges`: `(from_zone_code, to_zone_code) PK`, `hop_distance INT NOT NULL CHECK (hop_distance >= 1)`. Lưu khoảng cách đồ thị giữa các khu vực (`1` = liền kề `0.60`, `2` = trung bình `0.30`, `>=3` = xa `0.15`).

## 4. Bảng `reports` (Module `reports`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `case_code` | `VARCHAR(20)` | `NOT NULL, UNIQUE` | Mã dễ đọc, VD `FND-0142`, `LST-0089` |
| `reporter_id` | `UUID` | `FK -> users.id, NOT NULL` | Chủ tin đăng (từ `ICurrentUser`) |
| `type` | `VARCHAR(10)` | `NOT NULL, CHECK IN ('LOST','FOUND')` | Loại báo cáo |
| `status` | `VARCHAR(25)` | `NOT NULL, CHECK IN ('OPEN','UNDER_VERIFICATION','AWAITING_HANDOVER','RESOLVED','CLOSED','REMOVED')` | Trạng thái FSM (R5, R7) |
| `category_code` | `VARCHAR(40)` | `FK -> item_categories.code, NOT NULL` | |
| `zone_code` | `VARCHAR(40)` | `FK -> campus_zones.code, NULL` | `NULL` = *"Không nhớ rõ khu vực"* (`C_loc = 0.50`) |
| `title` | `VARCHAR(160)` | `NOT NULL` | Tiêu đề công khai |
| `public_description` | `TEXT` | `NOT NULL DEFAULT ''` | Mô tả công khai (không chứa bí mật/SĐT/MSSV đầy đủ) |
| `masked_identifier` | `VARCHAR(40)` | `NULL` | Gợi ý che mã cho `DOCUMENTS_CARDS`, VD `***044` (R2) |
| `occurred_at` | `TIMESTAMPTZ` | `NOT NULL` | Thời điểm ước lượng mất/nhặt (`<= now + 15m`) |
| `secret_verification_note` | `TEXT` | `NULL` | Chỉ dùng cho `FOUND`; ẩn công khai, cấm đưa vào Matching (R2, R3) |
| `private_proof_note` | `TEXT` | `NULL` | Chỉ dùng cho `LOST`; ẩn công khai để chống mạo nhận (R3) |
| `handover_mode` | `VARCHAR(20)` | `NULL, CHECK IN ('DROPPED_AT_DESK','HELD_BY_FINDER')` | Bắt buộc khi `type = 'FOUND'` |
| `desk_name` | `VARCHAR(120)` | `NULL` | Tên quầy/phòng CTSV (mở cho Claimant sau duyệt) |
| `desk_locker_detail` | `VARCHAR(120)` | `NULL` | Số tủ/ngăn nội bộ (CHỈ Moderator xem — R2) |
| `finder_contact_info` | `VARCHAR(160)` | `NULL` | SĐT/Zalo người nhặt khi `HELD_BY_FINDER` (mở 1 chiều sau duyệt) |
| `preferred_meetup_note` | `VARCHAR(200)` | `NULL` | Khung giờ & địa điểm hẹn công cộng trong trường |
| `blur_public_photo` | `BOOLEAN` | `NOT NULL DEFAULT true` | Bắt buộc `true` nếu danh mục `force_blur_found = true` |
| `hint_lost_report_id` | `UUID` | `FK -> reports.id, NULL` | Gán khi tạo `FOUND` qua nút *"Tôi nhặt được món này"* |
| `text_term_counts` | `JSONB` | `NULL` | Lưu sẵn tần suất Word(1,2)-gram + Char 3-gram (chỉ từ trường công khai) |
| `created_at` / `updated_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Indexes:**
  - `idx_reports_feed (type, status, occurred_at DESC)` — tối ưu tìm kiếm công khai và lấy 200 ứng viên Matching.
  - `idx_reports_reporter (reporter_id, created_at DESC)` — tối ưu trang *"Của tôi"* và đếm giới hạn 10 tin `OPEN`/user.
  - `idx_reports_category_zone (category_code, zone_code, status)` — tối ưu lọc đa tiêu chí.
- **Delta `CR-01` (không có ở v1.0):** thêm cột `expires_at TIMESTAMPTZ NULL` + index `idx_reports_expires (status, expires_at)`.

## 5. Bảng `report_images` (Module `reports`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `report_id` | `UUID` | `FK -> reports.id ON DELETE CASCADE, NOT NULL` | Tối đa 3 ảnh/báo cáo |
| `orig_r2_key` | `VARCHAR(255)` | `NOT NULL` | Key R2 của `orig.webp` (đã xóa EXIF) |
| `blur_r2_key` | `VARCHAR(255)` | `NULL` | Key R2 của `blur.webp` (`400px, r=28`, có với `FOUND`) |
| `mime_type` | `VARCHAR(40)` | `NOT NULL DEFAULT 'image/webp'` | |
| `byte_size` | `INT` | `NOT NULL` | Kích thước tệp gốc đã nén WebP |
| `hsv_histogram` | `JSONB` | `NOT NULL` | Vector Center-Weighted HSV chuẩn hóa (~0.6 KB) |
| `edge_orientation_32` | `JSONB` | `NOT NULL` | Vector 32 chiều Sobel HOG-lite chuẩn hóa L2 |
| `phash_hex` | `VARCHAR(16)` | `NOT NULL` | Chuỗi 64-bit Perceptual Hash |
| `sort_order` | `INT` | `NOT NULL DEFAULT 0` | `0..2` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Index:** `idx_report_images_report (report_id, sort_order)`.

## 6. Bảng `match_candidates` (Module `matching`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `lost_report_id` | `UUID` | `FK -> reports.id ON DELETE CASCADE, NOT NULL` | |
| `found_report_id` | `UUID` | `FK -> reports.id ON DELETE CASCADE, NOT NULL` | |
| `text_score` / `image_score` / `context_score` / `total_score` | `DOUBLE PRECISION` | `NOT NULL` (`image_score NULL` nếu thiếu ảnh) | Điểm thực `[0.0, 1.0]` |
| `confidence_tier` | `VARCHAR(16)` | `NOT NULL, CHECK IN ('HIGH','MEDIUM','POSSIBLE')` | `>=0.80` / `>=0.65` / `>=0.55` |
| `used_image_weight` | `BOOLEAN` | `NOT NULL` | `true` = `0.50/0.25/0.25`, `false` = `0.70/0.30` |
| `public_reasons` | `JSONB` | `NOT NULL` | Mảng chuỗi lý do chỉ từ dữ liệu công khai (R3) |
| `is_dismissed_by_loser` | `BOOLEAN` | `NOT NULL DEFAULT false` | Ẩn khi chủ tin `LOST` bấm *"Không phải đồ của tôi"* |
| `scorer_version` | `VARCHAR(16)` | `NOT NULL DEFAULT 'v1.0'` | `'v1.0'` hoặc `'v1.1'` ở `CR-01` |
| `computed_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Unique & Indexes:** `UNIQUE (lost_report_id, found_report_id)`, `idx_match_lost_score (lost_report_id, is_dismissed_by_loser, total_score DESC)`, `idx_match_found_score (found_report_id, total_score DESC)`.

## 7. Bảng `claims` & `claim_evidence_images` (Module `claims`)

| Cột (`claims`) | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `found_report_id` | `UUID` | `FK -> reports.id, NOT NULL` | Phải là `type = 'FOUND'` |
| `lost_report_id` | `UUID` | `FK -> reports.id, NULL` | Tin `LOST` liên kết của chính `claimant_id` |
| `claimant_id` | `UUID` | `FK -> users.id, NOT NULL` | Khác `found_report.reporter_id` |
| `status` | `VARCHAR(20)` | `NOT NULL, CHECK IN ('PENDING','NEED_MORE_INFO','ON_HOLD','APPROVED','HANDED_OVER','REJECTED','REVOKED','WITHDRAWN','AUTO_CLOSED','CANCELLED')` | Trạng thái FSM (R5, R7) |
| `pre_hold_status` | `VARCHAR(20)` | `NULL, CHECK IN ('PENDING','NEED_MORE_INFO')` | Lưu trạng thái gốc trước khi vào `ON_HOLD` |
| `proof_text` | `TEXT` | `NOT NULL` | Bằng chứng nhận dạng + phần bổ sung |
| `moderator_note` | `TEXT` | `NULL` | Câu hỏi bổ sung hoặc lý do từ chối/thu hồi gần nhất |
| `handover_code` | `VARCHAR(6)` | `NULL` | Sinh khi `APPROVED`; chỉ trả cho `claimant_id` (R6) |
| `handover_expires_at` | `TIMESTAMPTZ` | `NULL` | `reviewed_at + 72 giờ` |
| `handover_attempts` | `INT` | `NOT NULL DEFAULT 0` | Khóa ở `>= 5` lần nhập sai |
| `reviewed_by_id` | `UUID` | `FK -> users.id, NULL` | Kiểm duyệt viên ra quyết định |
| `reviewed_at` / `handed_over_at` | `TIMESTAMPTZ` | `NULL` | |
| `created_at` / `updated_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Ràng buộc Partial Unique Index bắt buộc (R5 — bảo đảm AG4):**
  ```sql
  CREATE UNIQUE INDEX uq_claims_one_approved_per_report
    ON claims (found_report_id)
    WHERE status IN ('APPROVED', 'HANDED_OVER');

  CREATE UNIQUE INDEX uq_claims_one_open_per_user_report
    ON claims (found_report_id, claimant_id)
    WHERE status IN ('PENDING', 'NEED_MORE_INFO', 'ON_HOLD', 'APPROVED');
  ```
- **Indexes bổ sung:** `idx_claims_found_status (found_report_id, status, created_at ASC)`, `idx_claims_claimant (claimant_id, created_at DESC)`, `idx_claims_lost_open (lost_report_id) WHERE status IN ('PENDING','NEED_MORE_INFO','ON_HOLD')`.
- `claim_evidence_images`: `id PK`, `claim_id FK ON DELETE CASCADE`, `r2_key VARCHAR(255) NOT NULL`, `mime_type`, `byte_size`, `sort_order INT (0..1)`, `created_at`.

## 8. Bảng `notifications`, `audit_logs`, `storage_cleanup_queue`

- **`notifications` (Module `notifications`):** `id PK`, `user_id FK NOT NULL`, `type VARCHAR(30) NOT NULL` (`MATCH_FOUND`, `CLAIM_SUBMITTED`, `CLAIM_NEED_MORE_INFO`, `CLAIM_APPROVED`, `CLAIM_REJECTED`, `CLAIM_REVOKED`, `HANDOVER_COMPLETED`, `REPORT_REMOVED`, `LOST_HINT_FOUND`), `title VARCHAR(160)`, `message TEXT`, `target_url VARCHAR(255)`, `is_read BOOLEAN DEFAULT false`, `created_at`. Index: `idx_notifications_user_unread (user_id, is_read, created_at DESC)`.
- **`audit_logs` (Module `platform` — append-only):** `id PK`, `actor_id FK NOT NULL`, `actor_role VARCHAR(20)`, `action VARCHAR(40) NOT NULL`, `entity_type VARCHAR(20)`, `entity_id UUID NOT NULL`, `reason TEXT`, `metadata JSONB`, `created_at`. Index: `idx_audit_entity (entity_type, entity_id, created_at DESC)`.
- **`storage_cleanup_queue` (Module `platform`):** `id PK`, `r2_key VARCHAR(255) NOT NULL`, `reason VARCHAR(40)`, `retry_count INT DEFAULT 0`, `created_at`, `last_attempt_at`. Index: `idx_cleanup_created (created_at ASC)`.
