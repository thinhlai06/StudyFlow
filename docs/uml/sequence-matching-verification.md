# Sơ đồ Tuần tự (UML Sequence Diagrams)

Hai luồng phức tạp nhất của CampusFind: (1) Đăng tin `FOUND` + Upload R2 an toàn + Matching đa tín hiệu + Thông báo, và (2) Xác minh kín + Phê duyệt khóa ACID + Bàn giao mã 6 ký tự 2 bên.

## Luồng 1: Đăng tin Nhặt được (`FOUND`), Xử lý Ảnh riêng tư & Gợi ý khớp tự động

```mermaid
sequenceDiagram
    autonumber
    actor Finder as Người nhặt (Mobile)
    participant Web as React SPA (Canvas)
    participant API as Reports API (FastAPI)
    participant Priv as Reports Privacy Processor
    participant Feat as IImageFeaturePort & ITextFeaturePort
    participant R2 as Cloudflare R2 (Private)
    participant DB as PostgreSQL (IUnitOfWork)
    participant Bus as IDomainEventBus
    participant Match as Matching Engine
    participant Notif as Notifications

    Finder->>Web: Chọn Danh mục, ảnh, khu vực, nơi gửi & ghi chú bí mật
    Web->>Web: Kiểm tra regex PII công khai & nén ảnh <=1280px (<600KB) qua Canvas
    Web->>API: POST /api/v1/reports (multipart + X-CSRF-Token)
    API->>Priv: Kiểm magic bytes, xóa EXIF/GPS, tạo orig.webp & blur.webp (400px, r=28)
    API->>Feat: Trích đặc trưng ảnh (HSV/HOG-lite/pHash) & text_term_counts (chỉ trường công khai)
    API->>R2: PUT orig.webp & blur.webp (NGOÀI giao dịch DB)
    API->>DB: BEGIN -> INSERT reports (kèm search_text_ascii) + report_images -> COMMIT
    Note over API,R2: Nếu COMMIT lỗi thì xóa best-effort các object vừa PUT trên R2
    API->>Bus: publish(ReportPublishedEvent(found_report_id))
    Note over Bus,Match: Xử lý best-effort sau khi reports đã COMMIT (lỗi Matching không rollback tin vừa tạo)
    Bus->>Match: on_report_published(found_report_id)
    Match->>DB: Lấy tối đa 200 tin LOST mở trong +-60 ngày (tương hợp danh mục, khác reporter_id)
    Match->>Match: Tính S_text (không dùng secret_note), S_image, S_context, Dynamic Weighting & Low-Text Gate
    Match->>DB: Upsert match_candidates (>= 0.55)
    Match->>Notif: notify_match_found(lost.reporter_id)
    Notif->>DB: INSERT notifications (In-App)
    API-->>Web: 201 Created (OwnerReportDetail + presigned URL)
```

## Luồng 2: Nộp Claim Kín, Kiểm duyệt 2 Cột (ACID) & Bàn giao 2 Bên

```mermaid
sequenceDiagram
    autonumber
    actor Loser as Người mất (Claimant)
    actor Mod as Kiểm duyệt viên
    participant API as Claims & Moderation API
    participant R2 as Cloudflare R2 (Private)
    participant DB as PostgreSQL (IUnitOfWork)
    participant Notif as Notifications

    Loser->>API: POST /api/v1/reports/{foundId}/claims (proofText, lostReportId, <=2 ảnh)
    API->>R2: PUT ảnh bằng chứng Claim (ngoài DB tx)
    API->>DB: SELECT reports FOR UPDATE -> kiểm không self-claim & lostReportId thuộc Claimant (OPEN) -> INSERT claims (PENDING) -> FOUND sang UNDER_VERIFICATION
    API->>Notif: Gửi CLAIM_SUBMITTED tới các MODERATOR (qua IUserLookup.list_moderator_ids) -> COMMIT
    API-->>Loser: 201 Created (ClaimDetailResponse)

    Mod->>API: GET /api/v1/moderation/reports/{foundId}
    API->>R2: Ký Presigned GET 5 phút (private, no-store) cho orig.webp & ảnh Claim
    API-->>Mod: 200 OK (ModeratorCaseDetailResponse kèm URL 5 phút + Cảnh báo tin LOST trùng)

    Mod->>API: POST /api/v1/moderation/claims/{claimId}/approve
    API->>DB: BEGIN -> SELECT reports FOR UPDATE -> kiểm chưa có Claim APPROVED
    API->>DB: UPDATE claim -> APPROVED (sinh handover_code 6 ký tự 31-char Crockford, hạn 72h)
    API->>DB: UPDATE các Claim mở khác -> ON_HOLD (lưu pre_hold_status)
    API->>DB: UPDATE FOUND -> AWAITING_HANDOVER + INSERT audit_logs & notifications -> COMMIT
    API-->>Mod: 200 OK (ModeratorCaseDetailResponse, KHÔNG trả handover_code cho Moderator)

    Loser->>API: GET /api/v1/claims/{claimId}
    API-->>Loser: 200 OK (Phiếu nhận đồ + handover_code K7M49P + địa điểm quầy hoặc liên hệ Finder)

    Note over Loser,Mod: Gặp mặt tại quầy: Claimant xuất trình Thẻ SV và đọc mã K7M49P
    Mod->>API: POST /api/v1/claims/{claimId}/confirm-handover (code=K7M49P, verifiedStudentId=true)
    API->>DB: Tìm other_found_ids có Claim mở cùng lost_report_id -> BEGIN -> SELECT reports (FOUND, LOST, other_found_ids ORDER BY id ASC) FOR UPDATE
    API->>API: Chuẩn hóa mã & hmac.compare_digest(code), kiểm attempts < 5 & chưa quá hạn 72h
    alt Mã sai (attempts < 5 hoặc đạt 5 lần)
        API->>DB: UPDATE claims SET handover_attempts = handover_attempts + 1 -> COMMIT
        API-->>Mod: 400 Bad Request (còn lượt) hoặc 423 Locked (đủ 5 lần sai)
    else Mã hợp lệ
        API->>DB: Claim -> HANDED_OVER, ON_HOLD -> AUTO_CLOSED, FOUND -> RESOLVED (set resolved_at)
        API->>DB: Nếu LOST đang OPEN -> RESOLVED, tự rút Claim mở anh em & tính lại trạng thái other_found_ids
        API->>DB: INSERT audit_logs & notifications -> COMMIT
        API-->>Mod: 200 OK (ConfirmHandoverResponse tối giản, không lộ proofText cho Finder)
    end
```
