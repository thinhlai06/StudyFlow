# Sơ đồ Tuần tự (UML Sequence Diagrams)

Hai luồng phức tạp nhất của CampusFind: (1) Đăng tin `FOUND` + Upload R2 an toàn + Matching đa tín hiệu + Thông báo, và (2) Xác minh kín + Phê duyệt khóa ACID + Bàn giao mã 6 ký tự 2 bên.

## Luồng 1: Đăng tin Nhặt được (`FOUND`), Xử lý Ảnh riêng tư & Gợi ý khớp tự động

```mermaid
sequenceDiagram
    autonumber
    actor Finder as Người nhặt (Mobile)
    participant Web as React SPA (Canvas)
    participant API as Reports API (FastAPI)
    participant Img as IImageFeaturePort
    participant R2 as Cloudflare R2 (Private)
    participant DB as PostgreSQL (IUnitOfWork)
    participant Bus as IDomainEventBus
    participant Match as Matching Engine
    participant Notif as Notifications

    Finder->>Web: Chọn Danh mục, ảnh, khu vực, nơi gửi & ghi chú bí mật
    Web->>Web: Kiểm tra regex PII công khai & nén ảnh <600KB qua Canvas
    Web->>API: POST /api/v1/reports (multipart + X-CSRF-Token)
    API->>Img: Xóa EXIF, kiểm magic bytes, tạo orig.webp + blur.webp (400px, r=28) & trích HSV/HOG-lite/pHash
    API->>R2: PUT orig.webp & blur.webp (NGOÀI giao dịch DB)
    API->>DB: BEGIN -> INSERT reports + report_images -> COMMIT
    Note over API,R2: Nếu COMMIT lỗi: xóa best-effort object vừa PUT trên R2
    API->>Bus: publish(ReportPublishedEvent(found_report_id))
    Bus->>Match: on_report_published(found_report_id)
    Match->>DB: Lấy tối đa 200 tin LOST mở trong +-60 ngày (cùng danh mục/tương hợp)
    Match->>Match: Tính S_text (không dùng secret_note), S_image, S_context, Dynamic Weighting & Low-Text Gate
    Match->>DB: Upsert match_candidates (>= 0.55)
    Match->>Notif: notify_match_found(lost.reporter_id)
    Notif->>DB: INSERT notifications (In-App)
    API-->>Web: 201 Created (PublicReportDTO + presigned blur URL)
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

    Loser->>API: POST /api/v1/reports/{foundId}/claims (proof_text, lost_report_id, <=2 ảnh)
    API->>R2: PUT ảnh bằng chứng Claim (ngoài DB tx)
    API->>DB: SELECT reports FOR UPDATE -> kiểm không self-claim -> INSERT claims (PENDING) -> FOUND sang UNDER_VERIFICATION -> COMMIT
    API-->>Loser: 201 Created (ClaimDTO)

    Mod->>API: GET /api/v1/moderation/reports/{foundId}
    API->>R2: Ký Presigned GET 5 phút (private, no-store) cho orig.webp & ảnh Claim
    API-->>Mod: 200 OK (Ground Truth + Tất cả Claim cạnh tranh + Cảnh báo tin LOST trùng)

    Mod->>API: POST /api/v1/moderation/claims/{claimId}/approve
    API->>DB: BEGIN -> SELECT reports FOR UPDATE -> kiểm chưa có Claim APPROVED
    API->>DB: UPDATE claim -> APPROVED (sinh handover_code 6 ký tự, hạn 72h)
    API->>DB: UPDATE các Claim mở khác -> ON_HOLD (lưu pre_hold_status)
    API->>DB: UPDATE FOUND report -> AWAITING_HANDOVER; INSERT audit_logs + notifications -> COMMIT
    API-->>Mod: 200 OK (KHÔNG trả handover_code cho Moderator)

    Loser->>API: GET /api/v1/claims/{claimId}
    API-->>Loser: 200 OK (Phiếu nhận đồ + handover_code K7M49P + địa điểm quầy/liên hệ)

    Note over Loser,Mod: Gặp mặt tại quầy: Claimant xuất trình Thẻ SV và đọc K7M49P
    Mod->>API: POST /api/v1/claims/{claimId}/confirm-handover (code=K7M49P)
    API->>DB: BEGIN -> SELECT reports (FOUND, LOST ORDER BY id ASC) FOR UPDATE
    API->>API: hmac.compare_digest(code) & kiểm attempts < 5 & chưa hết hạn 72h
    API->>DB: Claim -> HANDED_OVER; các Claim ON_HOLD -> AUTO_CLOSED; FOUND -> RESOLVED
    API->>DB: Nếu LOST đang OPEN -> RESOLVED & tự rút các Claim mở khác của LOST đó
    API->>DB: INSERT audit_logs + notifications -> COMMIT
    API-->>Mod: 200 OK (Hoàn tất bàn giao)
```
