# Từ điển Dữ liệu (PostgreSQL 18 Data Dictionary)

Mọi khóa chính nghiệp vụ dùng `UUID` (`uuid4`), mọi mốc thời gian dùng `TIMESTAMPTZ` lưu UTC (R4), chuỗi enum kiểm tra bằng ràng buộc `CHECK` trong PostgreSQL. Migration đầu tiên bật `CREATE EXTENSION IF NOT EXISTS pg_trgm;` để tối ưu tìm kiếm tiếng Việt không dấu `search_text_ascii`.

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
| `replaced_by_id` | `UUID` | `FK -> refresh_tokens.id ON DELETE SET NULL, NULL` | ID token thay thế khi xoay vòng |
| `used_at` | `TIMESTAMPTZ` | `NULL` | Dùng kiểm tra cửa sổ ân hạn 10 giây đa tab (R1) |
| `revoked_at` | `TIMESTAMPTZ` | `NULL` | Thời điểm xoay hoặc thu hồi. Chỉ phiên đã xoay có `replaced_by_id` và nhóm còn hiệu lực mới được hưởng ân hạn. |
| `expires_at` | `TIMESTAMPTZ` | `NOT NULL` | `created_at + 7 ngày` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Index:** `idx_refresh_tokens_family (family_id)`, `idx_refresh_tokens_user (user_id)`.

## 3. Bảng Danh mục & Khu vực (`item_categories`, `campus_zones`, `zone_edges` — Module `reports`)

*Dữ liệu tĩnh cho 3 bảng này được gieo tự động bằng **Alembic data migration idempotent** (`ON CONFLICT DO NOTHING`) để mọi môi trường Local/CI/Neon đều có sẵn ngay sau `alembic upgrade head`.*

- `item_categories`: `code PK VARCHAR(40)`, `name VARCHAR(100) NOT NULL`, `force_blur_found BOOLEAN NOT NULL`, `sort_order INT NOT NULL`. Gieo 8 dòng (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS` có `force_blur_found = true`; 5 danh mục còn lại `false`).
- `campus_zones`: `code PK VARCHAR(40)`, `name VARCHAR(120) NOT NULL`, `sort_order INT NOT NULL`. Gieo 8 khu vực (`LIBRARY`, `HALL_A1`, `HALL_B1`, `LAB_C`, `CANTEEN`, `DORM`, `SPORTS`, `PARKING_GATE`).
- `zone_edges`:
  - Phiên bản đầu lưu 26 dòng cho 13 cạnh hai chiều, mỗi dòng cách một bước. Tính đường đi ngắn nhất bằng BFS khi nạp danh mục. Không lưu cạnh từ một khu đến chính nó hoặc mã cho khu vực không nhớ rõ.
  - `from_zone_code VARCHAR(40) NOT NULL FK -> campus_zones.code ON DELETE CASCADE`
  - `to_zone_code VARCHAR(40) NOT NULL FK -> campus_zones.code ON DELETE CASCADE`
  - `hop_distance INT NOT NULL CHECK (hop_distance >= 1)`
  - `PRIMARY KEY (from_zone_code, to_zone_code)`, `CHECK (from_zone_code <> to_zone_code)`.
  - **Quy ước lưu trữ đối xứng:** Mỗi cạnh vô hướng `(A, B)` trong đồ thị 8 khu vực lưu **đối xứng cả 2 chiều `(A, B)` và `(B, A)`** để truy vấn `WHERE from_zone_code = :z1 AND to_zone_code = :z2` đạt `O(1)` không cần `OR`. (Chi tiết đồ thị 8 khu vực ở `US-03`.)

## 4. Bảng `reports` (Module `reports`)

US-04 dùng ít nhất bốn chữ số cho mã hồ sơ. Từ 10000 trở đi giữ đủ chữ số của sequence. Ảnh tin mất không làm mờ. Ghi chú riêng không tham gia văn bản tìm kiếm hay tần suất từ.

Sinh `case_code` bằng `nextval` trên hai sequence PostgreSQL độc lập là `found_case_code_seq` và `lost_case_code_seq`. Thêm tiền tố `FND-` hoặc `LST-` sau khi đệm số 0 ở đầu nếu mã có dưới bốn chữ số.

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `case_code` | `VARCHAR(20)` | `NOT NULL, UNIQUE` | Mã dễ đọc sinh từ sequence, VD `FND-0142`, `LST-0089` |
| `reporter_id` | `UUID` | `FK -> users.id ON DELETE RESTRICT, NOT NULL` | Chủ tin đăng (từ `ICurrentUser`) |
| `type` | `VARCHAR(10)` | `NOT NULL, CHECK IN ('LOST','FOUND')` | Loại báo cáo |
| `status` | `VARCHAR(25)` | `NOT NULL, CHECK IN ('OPEN','UNDER_VERIFICATION','AWAITING_HANDOVER','RESOLVED','CLOSED','REMOVED')` | Trạng thái FSM (R5, R7) |
| `category_code` | `VARCHAR(40)` | `FK -> item_categories.code ON DELETE RESTRICT, NOT NULL` | |
| `zone_code` | `VARCHAR(40)` | `FK -> campus_zones.code ON DELETE RESTRICT, NULL` | `NULL` = *"Không nhớ rõ khu vực"* (`C_loc = 0.50`) |
| `title` | `VARCHAR(160)` | `NOT NULL` | Tiêu đề công khai |
| `public_description` | `TEXT` | `NOT NULL DEFAULT ''` | Mô tả công khai (không chứa bí mật/SĐT/MSSV đầy đủ) |
| `search_text_ascii` | `TEXT` | `NOT NULL DEFAULT ''` | Chuỗi công khai đã chuẩn hóa qua `platform/domain/text_norm.py` (`đ->d` + bỏ dấu NFD) ghép từ `title`, `public_description`, `masked_identifier`, tên khu vực và `case_code` viết thường ở cuối. Không chứa trường bí mật. |
| `masked_identifier` | `VARCHAR(40)` | `NULL` | Gợi ý che mã cho `DOCUMENTS_CARDS`, VD `***044` (R2) |
| `occurred_at` | `TIMESTAMPTZ` | `NOT NULL` | Thời điểm ước lượng mất/nhặt (`[now - 365d, now + 15m]`) |
| `secret_verification_note` | `TEXT` | `NULL` | Chỉ dùng cho `FOUND`; ẩn công khai, cấm đưa vào tìm kiếm/Matching (R2, R3) |
| `private_proof_note` | `TEXT` | `NULL` | Chỉ dùng cho `LOST`; ẩn công khai để chống mạo nhận (R3) |
| `handover_mode` | `VARCHAR(20)` | `NULL, CHECK IN ('DROPPED_AT_DESK','HELD_BY_FINDER')` | Bắt buộc khi `type = 'FOUND'` |
| `desk_name` | `VARCHAR(120)` | `NULL` | Tên quầy/phòng CTSV (mở cho Claimant sau duyệt) |
| `desk_locker_detail` | `VARCHAR(120)` | `NULL` | Số tủ/ngăn nội bộ (CHỈ Moderator & chủ tin xem — R2) |
| `finder_contact_info` | `VARCHAR(160)` | `NULL` | SĐT/Zalo người nhặt khi `HELD_BY_FINDER` (mở 1 chiều sau duyệt) |
| `preferred_meetup_note` | `VARCHAR(200)` | `NULL` | Khung giờ & địa điểm hẹn công cộng trong trường |
| `blur_public_photo` | `BOOLEAN` | `NOT NULL DEFAULT true` | Bắt buộc `true` nếu danh mục `force_blur_found = true` |
| `hint_lost_report_id` | `UUID` | `FK -> reports.id ON DELETE SET NULL, NULL` | Gán khi tạo `FOUND` qua nút *"Tôi nhặt được món này"* |
| `text_term_counts` | `JSONB` | `NULL` | Lưu sẵn tần suất Word(1,2)-gram + Char 3-gram (chỉ từ trường công khai; cập nhật qua `ITextFeaturePort`) |
| `resolved_at` | `TIMESTAMPTZ` | `NULL` | Ghi nhận mốc chuyển sang `RESOLVED` (phục vụ thống kê & `CR-01` dọn ảnh sau 30 ngày) |
| `expires_at` | `TIMESTAMPTZ` | `NULL` | CR-01 đặt bằng thời điểm tạo cộng 720 giờ khi đăng, cập nhật bù tin đang mở. Giá trị trống không giới hạn thời gian. |
| `media_purged_at` | `TIMESTAMPTZ` | `NULL` | Thời điểm đưa các khóa ảnh vào hàng đợi và gỡ liên kết ảnh cùng giao dịch. Trạng thái xóa thực tế theo hàng đợi. |
| `created_at` / `updated_at` | `TIMESTAMPTZ` | `NOT NULL` | UTC |

- **Table-level `CHECK` invariants:**
  - `chk_reports_found_handover`: `(type = 'FOUND' AND handover_mode IS NOT NULL) OR (type = 'LOST' AND handover_mode IS NULL)`
  - `chk_reports_lost_status`: `type <> 'LOST' OR status NOT IN ('UNDER_VERIFICATION', 'AWAITING_HANDOVER')`
  - `chk_reports_secret_side`: `(type = 'LOST' AND secret_verification_note IS NULL) OR (type = 'FOUND' AND private_proof_note IS NULL)`
  - `chk_reports_desk_required`: `handover_mode <> 'DROPPED_AT_DESK' OR desk_name IS NOT NULL`
  - `chk_reports_finder_contact_required`: `handover_mode <> 'HELD_BY_FINDER' OR finder_contact_info IS NOT NULL`
  - `chk_reports_no_self_hint`: `hint_lost_report_id IS NULL OR hint_lost_report_id <> id`
- **Indexes:**
  - `idx_reports_public_created (status, created_at DESC)` — tối ưu phân trang mặc định bảng tin công khai (`US-06`).
  - `idx_reports_search_trgm` (`USING GIN (search_text_ascii gin_trgm_ops)`) — tối ưu tìm kiếm tiếng Việt không dấu/có dấu (`US-06`).
  - `idx_reports_feed (type, status, occurred_at DESC)` — tối ưu lấy 200 ứng viên Matching và lọc ngày.
  - `idx_reports_reporter (reporter_id, created_at DESC)` — tối ưu trang *"Của tôi"* và đếm giới hạn 10 tin `OPEN`/user.
  - `idx_reports_category_zone (category_code, zone_code, status)` — tối ưu lọc đa tiêu chí.
- **Delta `CR-01` (không có ở v1.0):** thêm 2 cột `expires_at TIMESTAMPTZ NULL` và `media_purged_at TIMESTAMPTZ NULL` (bảo đảm cron dọn R2 sau 30 ngày là idempotent tuyệt đối); thêm chỉ mục `idx_reports_expires (status, expires_at)` và `idx_reports_media_purge (status, resolved_at, updated_at) WHERE media_purged_at IS NULL`.

## 5. Bảng `report_images` (Module `reports`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `report_id` | `UUID` | `FK -> reports.id ON DELETE CASCADE, NOT NULL` | Tối đa 3 ảnh/báo cáo |
| `orig_r2_key` | `VARCHAR(255)` | `NOT NULL` | Key R2 của `orig.webp` (đã xóa EXIF) |
| `blur_r2_key` | `VARCHAR(255)` | `NULL` | Khóa của `blur.webp` (cạnh dài tối đa 400 px, bán kính 28). Tạo cho mọi ảnh nhặt được để có thể bật che mờ ngay khi đổi danh mục. Không có ở tin mất. |
| `mime_type` | `VARCHAR(40)` | `NOT NULL DEFAULT 'image/webp'` | |
| `byte_size` | `INT` | `NOT NULL, CHECK (byte_size > 0 AND byte_size <= 5242880)` | Kích thước tệp gốc đã nén WebP |
| `hsv_histogram` | `JSONB` | `NULL` | Vector Center-Weighted HSV `8×4×4` (~0.6 KB); `NULL` khi chạy `NoOpImageFeatureAdapter` ở Sprint 1 và được điền đầy đủ từ `US-09` (Sprint 2) |
| `edge_orientation_32` | `JSONB` | `NULL` | Vector 32 chiều Sobel HOG-lite chuẩn hóa L2 (tương tự `hsv_histogram`) |
| `phash_hex` | `VARCHAR(16)` | `NULL` | Chuỗi 64-bit Perceptual Hash (tương tự `hsv_histogram`) |
| `vision_attributes` | `JSONB` | `NULL` | CR-02, chỉ ảnh đầu đồng ý, bốn mã kind, color, material, pattern. Không lưu phản hồi thô. Xóa khi đổi danh mục, che ảnh hoặc xóa hàng. |
| `sort_order` | `INT` | `NOT NULL DEFAULT 0, CHECK (sort_order BETWEEN 0 AND 2)` | `0..2` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Unique & Index:** `UNIQUE (report_id, sort_order)`, `idx_report_images_report (report_id, sort_order)`.

## 6. Bảng `match_candidates` (Module `matching`)

| Cột | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `lost_report_id` | `UUID` | `FK -> reports.id ON DELETE CASCADE, NOT NULL` | |
| `found_report_id` | `UUID` | `FK -> reports.id ON DELETE CASCADE, NOT NULL` | |
| `text_score` | `DOUBLE PRECISION` | `NOT NULL, CHECK (text_score BETWEEN 0.0 AND 1.0)` | |
| `image_score` | `DOUBLE PRECISION` | `NULL, CHECK (image_score IS NULL OR image_score BETWEEN 0.0 AND 1.0)` | `NULL` nếu thiếu ảnh |
| `context_score` | `DOUBLE PRECISION` | `NOT NULL, CHECK (context_score BETWEEN 0.0 AND 1.0)` | |
| `total_score` | `DOUBLE PRECISION` | `NOT NULL, CHECK (total_score BETWEEN 0.0 AND 1.0)` | |
| `confidence_tier` | `VARCHAR(16)` | `NOT NULL, CHECK IN ('HIGH','MEDIUM','POSSIBLE')` | `>=0.80` / `[0.65,0.80)` / `[0.55,0.65)` |
| `used_image_weight` | `BOOLEAN` | `NOT NULL` | `true` = `0.50/0.25/0.25`, `false` = `0.70/0.30` |
| `public_reasons` | `JSONB` | `NOT NULL` | Mảng chuỗi lý do chỉ từ dữ liệu công khai (R3) |
| `is_dismissed_by_loser` | `BOOLEAN` | `NOT NULL DEFAULT false` | Chỉ chủ tin mất được đặt thành đúng. Ẩn cặp ở cả hai chiều, giữ nguyên khi tính lại và khi ẩn nhiều lần. |
| `is_current` | `BOOLEAN` | `NOT NULL DEFAULT true` | Lần tính gần nhất vẫn xếp cặp vào nhóm đạt ngưỡng. Cặp hết hiệu lực giữ mã và cờ ẩn để tránh thông báo trùng. Khi đọc luôn kiểm tra cả trạng thái hai tin. |
| `scorer_version` | `VARCHAR(16)` | `NOT NULL DEFAULT 'v1.0'` | `v1.0`, `v1.1` hoặc `v1.2` theo `MATCH_SCORER_VERSION`. Thử nghiệm CR-02 trên máy phát triển thêm hậu tố `+vision`. Ghi rõ phiên bản mỗi lần tính lại và chỉ đọc điểm cùng phiên bản. |
| `computed_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Table-level `CHECK`, Unique & Indexes:** `CHECK (lost_report_id <> found_report_id)`, `UNIQUE (lost_report_id, found_report_id)`, `idx_match_lost_score (lost_report_id, is_dismissed_by_loser, total_score DESC)`, `idx_match_found_score (found_report_id, total_score DESC)`.

## 7. Bảng `claims` & `claim_evidence_images` (Module `claims`)

| Cột (`claims`) | Kiểu | Ràng buộc | Ghi chú |
|---|---|---|---|
| `id` | `UUID` | `PK` | |
| `found_report_id` | `UUID` | `FK -> reports.id ON DELETE RESTRICT, NOT NULL` | Phải là `type = 'FOUND'` |
| `lost_report_id` | `UUID` | `FK -> reports.id ON DELETE SET NULL, NULL` | Tin `LOST` liên kết của chính `claimant_id` |
| `claimant_id` | `UUID` | `FK -> users.id ON DELETE RESTRICT, NOT NULL` | Khác `found_report.reporter_id` |
| `status` | `VARCHAR(20)` | `NOT NULL, CHECK IN ('PENDING','NEED_MORE_INFO','ON_HOLD','APPROVED','HANDED_OVER','REJECTED','REVOKED','WITHDRAWN','AUTO_CLOSED','CANCELLED')` | Trạng thái FSM (R5, R7) |
| `pre_hold_status` | `VARCHAR(20)` | `NULL, CHECK IN ('PENDING','NEED_MORE_INFO')` | Lưu trạng thái gốc trước khi vào `ON_HOLD` |
| `proof_text` | `TEXT` | `NOT NULL` | Lần đầu 15–2000 ký tự. Mỗi lần bổ sung 10–2000 ký tự kèm mốc giờ Việt Nam. Không cắt lịch sử theo giới hạn của từng lần nhập. |
| `moderator_note` | `TEXT` | `NULL` | Câu hỏi bổ sung hoặc lý do từ chối/thu hồi gần nhất |
| `handover_code` | `VARCHAR(6)` | `NULL` | Sinh khi `APPROVED` từ bộ 31 ký tự và đặt lại số lần thử về 0. Đặt `NULL` khi `REVOKED`. Chỉ trả cho `claimant_id` theo R6. Không chép vào thông báo hoặc nhật ký. |
| `handover_expires_at` | `TIMESTAMPTZ` | `NULL` | `reviewed_at + 72 giờ` |
| `handover_attempts` | `INT` | `NOT NULL DEFAULT 0, CHECK (handover_attempts >= 0)` | Ghi từng lần sai trước khi trả lỗi, khóa từ lần thứ 5. Khi bàn giao xong giữ số lần thử và thời điểm bàn giao, xóa mã đã dùng. |
| `reviewed_by_id` | `UUID` | `FK -> users.id ON DELETE SET NULL, NULL` | Kiểm duyệt viên ra quyết định |
| `reviewed_at` / `handed_over_at` | `TIMESTAMPTZ` | `NULL` | Thời điểm xét và thời điểm bàn giao. Hỏi hoặc từ chối cập nhật người duyệt và thời điểm xét. Khi hỏi, `audit_logs.metadata.proofLength` là số ký tự trước khi bổ sung, không chứa bản sao bằng chứng. |
| `created_at` / `updated_at` | `TIMESTAMPTZ` | `NOT NULL` | |

- **Table-level `CHECK` invariants:**
  - `chk_claims_pre_hold_consistency`: `(status = 'ON_HOLD') = (pre_hold_status IS NOT NULL)`
  - `chk_claims_distinct_reports`: `lost_report_id IS NULL OR lost_report_id <> found_report_id`
- **Ràng buộc Partial Unique Index bắt buộc (R5 — bảo đảm AG4):**
  ```sql
  CREATE UNIQUE INDEX uq_claims_one_approved_per_report
    ON claims (found_report_id)
    WHERE status IN ('APPROVED', 'HANDED_OVER');

  CREATE UNIQUE INDEX uq_claims_one_open_per_user_report
    ON claims (found_report_id, claimant_id)
    WHERE status IN ('PENDING', 'NEED_MORE_INFO', 'ON_HOLD', 'APPROVED');
  ```
- **Indexes bổ sung:**
  - `idx_claims_found_status (found_report_id, status, created_at ASC)`
  - `idx_claims_claimant (claimant_id, created_at DESC)`
    - Trang cá nhân lọc theo người nộp trong phiên trước khi đếm. Ưu tiên yêu cầu đã duyệt, tiếp theo sắp xếp theo `created_at DESC, id DESC` rồi mới phân trang. Không lưu bản sao phiếu nhận đồ.
  - `idx_claims_lost_open (lost_report_id) WHERE lost_report_id IS NOT NULL AND status IN ('PENDING','NEED_MORE_INFO','ON_HOLD')`
- **Delta `CR-01` (Chống spam Claim `429`):** Không thêm bảng/cột mới; truy vấn trực tiếp lịch sử bảng `claims` hỗ trợ bởi chỉ mục **`idx_claims_found_claimant_created (found_report_id, claimant_id, created_at DESC)`**.
  Sau khi khóa tin, đếm số dòng và lấy thời điểm tạo gần nhất của cùng người gửi trên tin đó, loại cả yêu cầu bị hủy và tự đóng. Khôi phục yêu cầu tạm giữ không tạo dòng mới hay đổi thời điểm tạo.
- **Bảng `claim_evidence_images`:**
  - Khóa riêng `claims/{claimId}/{imageId}.webp`. Chỉ cấp liên kết 300 giây cho người nộp và kiểm duyệt viên. Không dùng khóa này trên thẻ công khai.
  - `id UUID PK`, `claim_id UUID FK -> claims.id ON DELETE CASCADE NOT NULL`, `r2_key VARCHAR(255) NOT NULL`, `mime_type VARCHAR(40) NOT NULL DEFAULT 'image/webp'`, `byte_size INT NOT NULL CHECK (byte_size > 0 AND byte_size <= 5242880)`, `sort_order INT NOT NULL CHECK (sort_order IN (0, 1))`, `created_at TIMESTAMPTZ NOT NULL`.
  - **Unique & Index:** `UNIQUE (claim_id, sort_order)`, `idx_claim_evidence_claim (claim_id, sort_order)`.

## 8. Bảng `notifications`, `audit_logs`, `storage_cleanup_queue`

- **`notifications` (Module `notifications`):**
  - `id UUID PK`, `user_id UUID FK -> users.id ON DELETE CASCADE NOT NULL`, `type VARCHAR(30) NOT NULL CHECK IN ('MATCH_FOUND','CLAIM_SUBMITTED','CLAIM_SUPPLEMENTED','CLAIM_NEED_MORE_INFO','CLAIM_APPROVED','CLAIM_REJECTED','CLAIM_REVOKED','HANDOVER_COMPLETED','REPORT_REMOVED','LOST_HINT_FOUND')` *(Delta `CR-01`: bổ sung `'REPORT_EXPIRED'`)*, `title VARCHAR(160) NOT NULL`, `message TEXT NOT NULL`, `target_url VARCHAR(255) NOT NULL`, `is_read BOOLEAN NOT NULL DEFAULT false`, `created_at TIMESTAMPTZ NOT NULL`.
  - **Index:** `idx_notifications_user_unread (user_id, is_read, created_at DESC)`.
  - `target_url` chỉ trỏ tới giao diện trong ứng dụng. Không lưu ghi chú riêng, bằng chứng, thông tin liên hệ hay mã bàn giao trong thông báo. `is_read` chỉ chuyển từ chưa đọc sang đã đọc.
- **`audit_logs` (Module `platform` — append-only):**
  - Migration gốc tạo hai cột UUID cho người thao tác và hồ sơ. US-02 thêm khóa ngoại `actor_id` sau khi tạo `users`. US-04 thêm khóa ngoại `report_id` sau khi tạo `reports`. Chặn sửa, xóa và làm trống nhật ký ở PostgreSQL. Chỉ cho phép thao tác đặt `report_id` về NULL do khóa ngoại khi xóa bản ghi cha.
  - `id UUID PK`, `actor_id UUID FK -> users.id ON DELETE RESTRICT NULL` *(chỉ `NULL` khi `actor_role = 'SYSTEM'`)*, `actor_role VARCHAR(20) NOT NULL CHECK IN ('USER','MODERATOR','SYSTEM')`, `action VARCHAR(40) NOT NULL`, `entity_type VARCHAR(20) NOT NULL CHECK IN ('REPORT','CLAIM')`, `entity_id UUID NOT NULL`, `report_id UUID FK -> reports.id ON DELETE SET NULL NULL` *(luôn điền `found_report_id` hoặc `report_id` để truy vấn trọn bộ lịch sử 1 hồ sơ)*, `reason TEXT NULL`, `metadata JSONB NOT NULL DEFAULT '{}'`, `created_at TIMESTAMPTZ NOT NULL`.
  - **Giá trị chuẩn `AuditAction` (`CHECK` constraint):** `'APPROVE_CLAIM'`, `'REQUEST_MORE_INFO'`, `'REJECT_CLAIM'`, `'REVOKE_APPROVAL'`, `'CONFIRM_HANDOVER'`, `'REMOVE_REPORT'` *(Delta `CR-01`: `'EXPIRE_REPORTS_CRON'`)*.
  - **Indexes:** `idx_audit_report (report_id, created_at DESC)`, `idx_audit_entity (entity_type, entity_id, created_at DESC)`.
- **`storage_cleanup_queue` (Module `platform`):**
  - `id UUID PK`, `r2_key VARCHAR(255) NOT NULL`, `reason VARCHAR(40) NOT NULL` (`'IMAGE_DELETED'`, `'REPORT_REMOVED'`, `'PII_30D_PURGE'`), `retry_count INT NOT NULL DEFAULT 0 CHECK (retry_count >= 0)`, `created_at TIMESTAMPTZ NOT NULL`, `last_attempt_at TIMESTAMPTZ NULL`.
- US-16 ghi từng khóa ảnh duy nhất vào hàng đợi và xóa hàng ảnh tương ứng trong cùng giao dịch để ngừng cấp URL. Với tin nhặt, bao gồm ảnh bằng chứng cả ở yêu cầu đã kết thúc. Với tin mất, chỉ xóa ảnh tin mất. Sau commit, xóa đúng các hàng đợi đã xử lý thành công theo ID. Nếu kho lỗi, giữ hàng, tăng `retry_count` và ghi `last_attempt_at`. Trạng thái `REMOVED` ngăn gỡ lặp ở v1.0.
  - **Index:** `idx_cleanup_created (created_at ASC)`.

## Thống kê cho kiểm duyệt viên (US-18)

Đọc cùng một ảnh chụp dữ liệu, không lưu bảng tổng hợp. Đếm tin đang mở hoặc đang xác minh của cả hai loại. Chỉ tin nhặt được dùng để tính số chờ bàn giao, số đã trao trả và tỷ lệ đã trao trả trên tổng tin nhặt chưa bị gỡ. Cả hai phân bố loại tin đã gỡ, giữ đủ tám dòng theo `sort_order`. Tin chưa xác định khu vực vẫn đóng góp vào danh mục.

Đếm từng yêu cầu chờ duyệt hoặc chờ bổ sung, không đếm yêu cầu tạm giữ. Chỉ yêu cầu đã duyệt có `handover_expires_at < now_utc` mới quá hạn. Thống kê toàn trường không chứa mã bàn giao hay dữ liệu nhận dạng.

## Quyền đọc chi tiết (US-07)

`isOwner` và `canSubmitClaim` được tính từ phiên hiện hành, chủ tin, loại và trạng thái báo cáo. Không lưu các cờ này trong bảng. Chỉ chính chủ nhận `ownerDetails` qua API chi tiết thông thường.
