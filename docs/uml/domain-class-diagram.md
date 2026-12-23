# Sơ đồ Lớp Miền (UML Domain Class Diagram)

Sơ đồ mô tả các thực thể miền (Domain Entities), đối tượng giá trị (Value Objects) và giao diện chiến lược (Strategy Interfaces) độc lập hoàn toàn với FastAPI, SQLAlchemy hay Cloudflare R2.

```mermaid
classDiagram
    class User {
        +UUID id
        +string email
        +string full_name
        +string password_hash
        +UserRole role
        +datetime created_at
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
    }

    class Report {
        +UUID id
        +UUID reporter_id
        +ReportType type
        +ReportStatus status
        +string category_code
        +string zone_code
        +string title
        +string public_description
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
        +can_edit_sensitive_fields() bool
        +transition_to(new_status) void
    }

    class ReportImage {
        +UUID id
        +UUID report_id
        +string orig_r2_key
        +string blur_r2_key
        +dict hsv_histogram
        +list edge_orientation_32
        +string phash_hex
        +int sort_order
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
        +put_on_hold() void
        +restore_from_hold() void
        +verify_handover_code(input_code, now_utc) bool
    }

    class ClaimEvidenceImage {
        +UUID id
        +UUID claim_id
        +string r2_key
        +int sort_order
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
        +string reason
        +dict metadata
        +datetime created_at
    }

    class IMatchScorer {
        <<interface>>
        +score_pair(lost, found) MatchBreakdown
    }

    class LightweightMatchScorer {
        +score_text(lost, found) float
        +score_image(lost_imgs, found_imgs) float
        +score_context(lost, found) float
    }

    class OnnxMatchScorer {
        +score_image(lost_imgs, found_imgs) float
    }

    User "1" --> "0..*" Report : creates
    User "1" --> "0..*" Claim : submits
    User "1" --> "0..*" Notification : receives
    User "1" --> "0..*" AuditLog : performs
    ItemCategory "1" --> "0..*" Report : classifies
    CampusZone "0..1" --> "0..*" Report : locates
    CampusZone "1" --> "0..*" ZoneEdge : connects
    Report "1" *-- "0..3" ReportImage : owns
    Report "1" --> "0..*" MatchCandidate : lost_or_found
    Report "1" --> "0..*" Claim : found_report
    Claim "1" *-- "0..2" ClaimEvidenceImage : attaches
    IMatchScorer <|.. LightweightMatchScorer
    IMatchScorer <|.. OnnxMatchScorer
```

## Ghi chú thiết kế miền

- `Report` và `Claim` đóng gói toàn bộ luật chuyển trạng thái FSM tại chính lớp miền (xem [state-machines.md](state-machines.md)).
- `IMatchScorer` là giao diện Strategy giúp chuyển đổi minh bạch giữa `LightweightMatchScorer` (production 512 MB RAM) và `OnnxMatchScorer` (đối chứng thực nghiệm `US-20`) mà không thay đổi bất kỳ lớp Application nào.
- `AuditLog` thuộc tầng `platform` để mọi nghiệp vụ quan trọng ghi nhật ký trong cùng một giao dịch `IUnitOfWork`.
