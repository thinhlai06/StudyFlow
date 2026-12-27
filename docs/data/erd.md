# Sơ đồ Thực thể Quan hệ (ERD — PostgreSQL)

Sơ đồ mô tả **13 bảng dữ liệu chuẩn v1.0** của CampusFind trong PostgreSQL 18 (Neon). Các trường và chỉ mục bổ sung ở gói bảo trì `CR-01` (`reports.expires_at`, `reports.media_purged_at`, `idx_claims_found_claimant_created`, `REPORT_EXPIRED`) được đánh dấu rõ trong [data-dictionary.md](data-dictionary.md) và [CR-01](../maintenance/CR-01-antispam-expiry-matching-v11.md).

```mermaid
erDiagram
    users {
        uuid id PK
        varchar email UK
        varchar full_name
        text password_hash
        varchar role
        timestamptz created_at
        timestamptz updated_at
    }

    refresh_tokens {
        uuid id PK
        uuid user_id FK
        uuid family_id
        varchar token_hash UK
        uuid replaced_by_id FK
        timestamptz used_at
        timestamptz revoked_at
        timestamptz expires_at
        timestamptz created_at
    }

    item_categories {
        varchar code PK
        varchar name
        boolean force_blur_found
        int sort_order
    }

    campus_zones {
        varchar code PK
        varchar name
        int sort_order
    }

    zone_edges {
        varchar from_zone_code PK,FK
        varchar to_zone_code PK,FK
        int hop_distance
    }

    reports {
        uuid id PK
        varchar case_code UK
        uuid reporter_id FK
        varchar type
        varchar status
        varchar category_code FK
        varchar zone_code FK
        varchar title
        text public_description
        text search_text_ascii
        varchar masked_identifier
        timestamptz occurred_at
        text secret_verification_note
        text private_proof_note
        varchar handover_mode
        varchar desk_name
        varchar desk_locker_detail
        varchar finder_contact_info
        varchar preferred_meetup_note
        boolean blur_public_photo
        uuid hint_lost_report_id FK
        jsonb text_term_counts
        timestamptz resolved_at
        timestamptz expires_at "CR-01"
        timestamptz media_purged_at "CR-01"
        timestamptz created_at
        timestamptz updated_at
    }

    report_images {
        uuid id PK
        uuid report_id FK
        varchar orig_r2_key
        varchar blur_r2_key
        varchar mime_type
        int byte_size
        jsonb hsv_histogram
        jsonb edge_orientation_32
        varchar phash_hex
        jsonb vision_attributes
        int sort_order
        timestamptz created_at
    }

    match_candidates {
        uuid id PK
        uuid lost_report_id FK
        uuid found_report_id FK
        float text_score
        float image_score
        float context_score
        float total_score
        varchar confidence_tier
        boolean used_image_weight
        jsonb public_reasons
        boolean is_dismissed_by_loser
        boolean is_current
        varchar scorer_version
        timestamptz computed_at
    }

    claims {
        uuid id PK
        uuid found_report_id FK
        uuid lost_report_id FK
        uuid claimant_id FK
        varchar status
        varchar pre_hold_status
        text proof_text
        text moderator_note
        varchar handover_code
        timestamptz handover_expires_at
        int handover_attempts
        uuid reviewed_by_id FK
        timestamptz reviewed_at
        timestamptz handed_over_at
        timestamptz created_at
        timestamptz updated_at
    }

    claim_evidence_images {
        uuid id PK
        uuid claim_id FK
        varchar r2_key
        varchar mime_type
        int byte_size
        int sort_order
        timestamptz created_at
    }

    notifications {
        uuid id PK
        uuid user_id FK
        varchar type
        varchar title
        text message
        varchar target_url
        boolean is_read
        timestamptz created_at
    }

    audit_logs {
        uuid id PK
        uuid actor_id FK
        varchar actor_role
        varchar action
        varchar entity_type
        uuid entity_id
        uuid report_id FK
        text reason
        jsonb metadata
        timestamptz created_at
    }

    storage_cleanup_queue {
        uuid id PK
        varchar r2_key
        varchar reason
        int retry_count
        timestamptz created_at
        timestamptz last_attempt_at
    }

    users ||--o{ refresh_tokens : "sessions"
    refresh_tokens |o--o| refresh_tokens : "replaces"
    users ||--o{ reports : "posts"
    users ||--o{ claims : "submits"
    users |o--o{ claims : "reviews"
    users ||--o{ notifications : "receives"
    users |o--o{ audit_logs : "performs"
    item_categories ||--o{ reports : "classifies"
    campus_zones |o--o{ reports : "locates"
    campus_zones ||--o{ zone_edges : "from_zone"
    campus_zones ||--o{ zone_edges : "to_zone"
    reports |o--o{ reports : "hints_lost"
    reports ||--o{ report_images : "has_photos"
    reports ||--o{ match_candidates : "lost_side"
    reports ||--o{ match_candidates : "found_side"
    reports ||--o{ claims : "found_target"
    reports |o--o{ claims : "linked_lost"
    reports |o--o{ audit_logs : "audited_for"
    claims ||--o{ claim_evidence_images : "has_evidence"
```

US-02 tạo `users`, `refresh_tokens` và khóa ngoại từ `audit_logs.actor_id` tới `users.id` với chính sách chặn xóa. Khóa ngoại tới `reports` được tạo ở US-04 cùng bảng đích.

US-03 tạo ba bảng danh mục. Mỗi cặp mã nguồn và đích trong `zone_edges` là duy nhất, hai mã phải khác nhau. Khi xóa khu vực, cả hai khóa ngoại đều xóa theo các cạnh liên quan.

US-04 tạo `reports`, `report_images` và khóa ngoại `audit_logs.report_id` với `ON DELETE SET NULL`. Mỗi báo cáo có tối đa ba vị trí ảnh không trùng nhau.

US-11 tạo bảng `notifications`. Mỗi dòng thuộc đúng một người nhận và bị xóa theo tài khoản. Ghi thông báo trong cùng giao dịch với thay đổi nghiệp vụ.

US-05 sử dụng các cột đã có ở US-04. Một tin nhặt được có thể gợi ý cho một tin mất qua `hint_lost_report_id`. Nhiều tin nhặt được có thể cùng tham chiếu tin mất đó. Ghi liên kết và thông báo cho chủ tin mất trong cùng giao dịch.

US-06 bổ sung mã hồ sơ vào dữ liệu tìm kiếm của các tin đã tạo, giữ nguyên cấu trúc bảng và chỉ mục.

US-07 chỉ đọc quan hệ giữa báo cáo, người đăng và ảnh hiện có. Không cần thay đổi cấu trúc dữ liệu.

US-10 đọc cặp gợi ý từ hai phía và kiểm tra trạng thái của cả hai tin. Chỉ người đăng tin mất có quyền ẩn cặp. Không thay đổi khóa, cột hay chỉ mục.

US-12 tạo `claims` và `claim_evidence_images`. Một yêu cầu tham chiếu một tin nhặt và có thể liên kết một tin mất của người nộp. Hai vị trí ảnh dùng chung cho mọi lần gửi. Rút yêu cầu tạm giữ đồng thời xóa trạng thái trước tạm giữ. Hai chỉ mục duy nhất có điều kiện bảo vệ quyền nhận đồ và ngăn yêu cầu trùng.

US-13 dùng các liên kết hiện có giữa báo cáo, yêu cầu, ảnh, người dùng và cặp khớp. Mỗi quyết định trên yêu cầu ghi cả mã yêu cầu và mã tin nhặt trong nhật ký. Không thêm bảng hay cột.

US-14 dùng chỉ mục duy nhất có điều kiện của US-12 cùng khóa dòng tin nhặt để chỉ duyệt một người. Giao dịch cập nhật yêu cầu, tin, thông báo và nhật ký. Phiếu được dựng khi đọc từ yêu cầu đã duyệt và nơi giữ đồ, không lưu thêm bảng.

US-15 khóa toàn bộ tin liên quan theo mã tăng dần trước khi khóa yêu cầu. Khi tin mất còn mở, các yêu cầu chưa được duyệt cùng liên kết được rút trong giao dịch bàn giao. Bỏ trạng thái trước tạm giữ khi rút hoặc tự đóng. Giữ nguyên các yêu cầu đã được duyệt trên món khác.
