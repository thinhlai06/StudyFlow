# Sơ đồ Lớp Miền (UML Domain Class Diagram)

Sơ đồ mô tả các thực thể miền (Domain Entities), đối tượng giá trị (Value Objects) và hệ phân cấp chiến lược (Strategy Interfaces) độc lập hoàn toàn với FastAPI, SQLAlchemy hay Cloudflare R2. *(Hai bảng thuần hạ tầng `refresh_tokens` và `storage_cleanup_queue` được đặc tả trong [docs/data/erd.md](../data/erd.md) và không đưa vào sơ đồ miền.)*

```mermaid
classDiagram
    class User {
        +UUID id
        +string email
        +string full_name
        +string password_hash
        +UserRole role
        +datetime created_at
        +datetime updated_at
        +is_moderator() bool
    }

    class CampusZone {
        +string code
        +string name
        +int sort_order
    }

    class ZoneEdge {
        +string from_zone_code
        +string to_zone_code
        +int hop_distance
    }

    class ItemCategory {
        +string code
        +string name
        +bool force_blur_found
        +int sort_order
    }

    class Report {
        +UUID id
        +string case_code
        +UUID reporter_id
        +ReportType type
        +ReportStatus status
        +string category_code
        +string zone_code
        +string title
        +string public_description
        +string search_text_ascii
        +string masked_identifier
        +datetime occurred_at
        +string secret_verification_note
        +string private_proof_note
        +HandoverMode handover_mode
        +string desk_name
        +string desk_locker_detail
        +string finder_contact_info
        +string preferred_meetup_note
        +bool blur_public_photo
        +UUID hint_lost_report_id
        +dict text_term_counts
        +datetime resolved_at
        +datetime expires_at
        +datetime media_purged_at
        +datetime created_at
        +datetime updated_at
        +can_edit_sensitive_fields() bool
        +transition_to(new_status) void
    }

    class ReportImage {
        +UUID id
        +UUID report_id
        +string orig_r2_key
        +string blur_r2_key
        +string mime_type
        +int byte_size
        +dict hsv_histogram
        +list edge_orientation_32
        +string phash_hex
        +int sort_order
        +datetime created_at
    }

    class MatchCandidate {
        +UUID id
        +UUID lost_report_id
        +UUID found_report_id
        +float text_score
        +float image_score
        +float context_score
        +float total_score
        +MatchTier confidence_tier
        +bool used_image_weight
        +list public_reasons
        +bool is_dismissed_by_loser
        +string scorer_version
        +datetime computed_at
    }

    class Claim {
        +UUID id
        +UUID found_report_id
        +UUID lost_report_id
        +UUID claimant_id
        +ClaimStatus status
        +ClaimStatus pre_hold_status
        +string proof_text
        +string moderator_note
        +string handover_code
        +datetime handover_expires_at
        +int handover_attempts
        +UUID reviewed_by_id
        +datetime reviewed_at
        +datetime handed_over_at
        +datetime created_at
        +datetime updated_at
        +put_on_hold() void
        +restore_from_hold() void
        +verify_handover_code(input_code, now_utc) bool
    }

    class ClaimEvidenceImage {
        +UUID id
        +UUID claim_id
        +string r2_key
        +string mime_type
        +int byte_size
        +int sort_order
        +datetime created_at
    }

    class Notification {
        +UUID id
        +UUID user_id
        +NotificationType type
        +string title
        +string message
        +string target_url
        +bool is_read
        +datetime created_at
    }

    class AuditLog {
        +UUID id
        +UUID actor_id
        +string actor_role
        +AuditAction action
        +string entity_type
        +UUID entity_id
        +UUID report_id
        +string reason
        +dict metadata
        +datetime created_at
    }

    class IImageScorer {
        <<interface>>
        +score_images(lost_imgs, found_imgs) float
    }

    class LightweightImageScorer {
        +score_images(lost_imgs, found_imgs) float
    }

    class OnnxImageScorer {
        +score_images(lost_imgs, found_imgs) float
    }

    class IMatchScorer {
        <<interface>>
        +score_pair(lost, found) MatchBreakdown
    }

    class MatchingScorerV10 {
        +IImageScorer image_scorer
        +score_pair(lost, found) MatchBreakdown
    }

    class MatchingScorerV11 {
        +IImageScorer image_scorer
        +score_pair(lost, found) MatchBreakdown
        +apply_brand_color_conflict_penalty(lost, found, score) float
    }

    User "1" --> "0..*" Report : creates
    User "1" --> "0..*" Claim : submits
    User "0..1" --> "0..*" Claim : reviews
    User "1" --> "0..*" Notification : receives
    User "0..1" --> "0..*" AuditLog : performs
    ItemCategory "1" --> "0..*" Report : classifies
    CampusZone "0..1" --> "0..*" Report : locates
    CampusZone "1" --> "0..*" ZoneEdge : connects
    Report "0..1" --> "0..*" Report : hints_lost
    Report "1" *-- "0..3" ReportImage : owns
    Report "1" --> "0..*" MatchCandidate : lost_or_found
    Report "1" --> "0..*" Claim : found_report
    Report "0..1" --> "0..*" Claim : linked_lost
    Claim "1" *-- "0..2" ClaimEvidenceImage : attaches
    IImageScorer <|.. LightweightImageScorer
    IImageScorer <|.. OnnxImageScorer
    IMatchScorer <|.. MatchingScorerV10
    IMatchScorer <|.. MatchingScorerV11
    MatchingScorerV10 o-- IImageScorer : uses
    MatchingScorerV11 o-- IImageScorer : uses
```

## Ghi chú thiết kế miền

- `Report` và `Claim` đóng gói toàn bộ luật chuyển trạng thái FSM tại chính lớp miền (xem [state-machines.md](state-machines.md)). Các thuộc tính `expires_at` và `media_purged_at` trên `Report` được kích hoạt ở gói bảo trì `CR-01`.
- Chiến lược hình ảnh `IImageScorer` (`LightweightImageScorer` cho production 512 MB RAM và `OnnxImageScorer` cho đối chứng `US-20`) được gắn (compose) vào `IMatchScorer` (`MatchingScorerV10` và `MatchingScorerV11` ở `CR-01`) để giữ đồng bộ 100% với [pattern-rationale.md](../architecture/pattern-rationale.md).
- `AuditLog` thuộc tầng `platform` (có thêm `report_id` để truy vấn lịch sử theo báo cáo và `actor_id` cho phép `NULL` khi `actor_role='SYSTEM'`) để mọi nghiệp vụ ghi nhật ký trong cùng một giao dịch `IUnitOfWork`.
