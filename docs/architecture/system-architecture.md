# Kiến trúc Hệ thống (C4 Model)

Tài liệu mô tả kiến trúc **CampusFind** theo 3 mức C4 (Context, Container, Component). Các quyết định kiến trúc đứng sau được ghi trong [ADR-0001](../adr/0001-hexagonal-modular-monolith.md) đến [ADR-0010](../adr/0010-cr01-maintenance-boundary.md).

## Mức 1. Bối cảnh (System Context)

```mermaid
flowchart LR
    G["Khách (Guest)"]
    S["Sinh viên / Cán bộ (USER)"]
    M["Kiểm duyệt viên (MODERATOR)"]
    CF["CampusFind Web App"]
    DB[("Neon PostgreSQL")]
    R2[("Cloudflare R2 Private")]
    GH["GitHub Actions (CI/CD + CR-01 Cron)"]
    RD["Render Free"]

    G -- "HTTPS (Tìm kiếm công khai)" --> CF
    G -- "Presigned GET (Ảnh công khai/mờ)" --> R2
    S -- "HTTPS (Đăng tin, Matching, Claim)" --> CF
    M -- "HTTPS (Kiểm duyệt 2 cột, Bàn giao)" --> CF
    S -- "Presigned GET (Ảnh công khai/mờ & ảnh của mình)" --> R2
    M -- "Presigned GET 5 phút (Ảnh gốc & Claim)" --> R2
    CF -- "TLS SQL" --> DB
    CF -- "S3 SigV4 API" --> R2
    GH -- "Build, Test, Deploy & Daily Cron" --> RD
    RD -- "Vận hành container" --> CF
```

## Mức 2. Container

```mermaid
flowchart TB
    subgraph Client["Trình duyệt (Mobile 375px-390px & Laptop 1280px+)"]
        SPA["React + Vite + TypeScript + Lucide Icons"]
        Canvas["Canvas Client-Side Image Resizer (<=1280px, <600 KB)"]
    end

    subgraph Container["Render: 1 Container Docker Python 3.12 (512 MB RAM)"]
        API["FastAPI Presentation Layer (/api/v1/* + SPA Static)"]
        APP["Application Layer (Use Cases & Public Ports)"]
        DOM["Domain Layer (Entities, FSM, Pure Matching Math)"]
        INF["Infrastructure Layer (SQLAlchemy 2.0, R2 S3, Argon2id)"]
    end

    PG[("Neon PostgreSQL 16")]
    R2[("Cloudflare R2 (campusfind, Private)")]

    SPA --> Canvas
    SPA -- "HTTPS JSON + Cookie HttpOnly + CSRF" --> API
    API --> APP
    APP --> DOM
    INF --> APP
    INF --> DOM
    INF -- "psycopg sync" --> PG
    INF -- "boto3 SigV4" --> R2
    API -.->|"chỉ nối DI tại composition_root.py"| INF
```

| Khối | Công nghệ | Vai trò & Giới hạn |
|---|---|---|
| Frontend (`frontend/`) | React, Vite, TypeScript, CSS Design Tokens (**Ký Gửi Khuôn Viên**), Lucide Icons | Giao diện responsive mobile-first + bàn làm việc 2 cột; gọi API tương đối `/api/v1/*` (dev qua Vite proxy). |
| Backend (`backend/`) | Python 3.12, FastAPI, Pydantic v2, **Sync SQLAlchemy 2.0**, Alembic, `Pillow`, `numpy`, `imagehash`, `boto3`, `argon2-cffi` | Modular Monolith Hexagonal 1 tiến trình (`uvicorn --workers 1`, AnyIO threadpool `8`), nền `~170–190 MB RSS` (DoD ổn định `<= 220 MB`, đỉnh `< 350 MB`). |
| PostgreSQL | Neon Free (512 MB) | Lưu toàn bộ 13 bảng nghiệp vụ, vector đặc trưng ảnh JSONB (~1 KB/ảnh), `audit_logs`, `storage_cleanup_queue`. |
| Object Storage | Cloudflare R2 Private (`campusfind`, tắt `r2.dev`) | Lưu `orig.webp`, `blur.webp` và ảnh bằng chứng Claim; truy cập duy nhất bằng Presigned GET ngắn hạn. |

## Mức 3. Component & Đồ thị Phụ thuộc DAG 4 Tầng

Hệ thống chia thành **1 hạt nhân dùng chung (`platform`) và 6 module nghiệp vụ** tổ chức theo đồ thị có hướng không vòng lặp (**Strict 4-Tier Acyclic DAG**), được khóa tự động bằng `tests/architecture/test_boundaries.py`:

```mermaid
flowchart TB
    MOD["Tầng 4: moderation (Hàng đợi 2 cột, Duyệt/Thu hồi/Gỡ tin, Đọc Audit, Dashboard & CR-01 Cron)"]
    MAT["Tầng 3: matching (TF-IDF + Image + Context Strategy, Candidates)"]
    CLM["Tầng 3: claims (Claim, FSM ON_HOLD, Khóa ACID, Handover Code)"]
    REP["Tầng 2: reports (CRUD Lost/Found, R2 Upload/Blur, Search, Catalog)"]
    AUT["Tầng 1: auth (Register, Login, JWT Cookie, RBAC)"]
    NTF["Tầng 1: notifications (In-App Center, IEmailSender Port)"]
    PLT["Tầng 0: platform (IClock, IFileStorage, IUnitOfWork, IDomainEventBus, IAuditLogger/Reader, text_norm, storage_cleanup_queue)"]

    MOD --> MAT & CLM & REP & AUT & NTF & PLT
    MAT --> REP & AUT & NTF & PLT
    CLM --> REP & AUT & NTF & PLT
    REP --> AUT & NTF & PLT
    NTF --> AUT & PLT
    AUT --> PLT
```

## Luồng xử lý một Request chuẩn

1. Trình duyệt gửi request kèm cookie `access_token` (`HttpOnly`) và `X-CSRF-Token` (với thao tác ghi).
2. Dependency `ICurrentUser` giải mã JWT và xác thực vai trò (`USER` hoặc `MODERATOR`); endpoint công khai cho phép `None` (Guest).
3. Router FastAPI (hàm `def` đồng bộ, chạy trên AnyIO threadpool giới hạn `8` luồng) ánh xạ request DTO `camelCase` sang Command/Query của tầng `application/`.
4. Use Case điều phối Entity tầng `domain/` và các Port (Repository, `IFileStorage`, `IAuditLogger`, `IDomainEventBus`), gọi `uow.commit()` đúng một lần ở biên Use Case.
5. Nếu xảy ra ngoại lệ miền (`DomainError`, `NotFoundError`, `ConflictError`, `ForbiddenError`), bộ xử lý toàn cục trả về **RFC 9457 `ProblemDetails`** (`application/problem+json`).

## Chiến lược Phục vụ SPA & API trong 1 Container

1. Đăng ký `/health`, `/health/ready` và toàn bộ router `/api/v1/*` trước tiên (riêng `/api/v1/local-storage/{signed_token}` chỉ đăng ký khi `STORAGE_BACKEND=local`).
2. Đăng ký route chặn `/api/{path:path}` trả về `404 application/problem+json` (tuyệt đối không để SPA fallback nuốt lỗi API thành `200 index.html`).
3. Mount `/assets` của React build với `Cache-Control: public, max-age=31536000, immutable`.
4. SPA catch-all trả `frontend/dist/index.html` kèm `Cache-Control: no-cache, no-store, must-revalidate` (có kiểm tra chống path-traversal).
