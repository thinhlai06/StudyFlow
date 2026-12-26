# Sơ đồ Triển khai (UML Deployment Diagram)

Mô hình triển khai trong [hạn mức miễn phí](../runbooks/deploy.md) gồm 1 Docker container duy nhất trên Render, cơ sở dữ liệu Neon PostgreSQL và kho lưu trữ ảnh riêng tư Cloudflare R2.

```mermaid
flowchart TB
    subgraph ClientNode["Thiết bị Người dùng (Mobile 390px & Laptop 1280px+)"]
        Browser["Trình duyệt Web (React + Vite SPA, Canvas nén ảnh trước upload)"]
    end

    subgraph RenderNode["Render Free Web Service (1 Docker Container · 512 MB RAM · 1 Worker)"]
        Entry["Entrypoint: alembic upgrade head (retry 3x) -> uvicorn --workers 1"]
        FastAPI["FastAPI App (Sync SQLAlchemy 2.0 + AnyIO 8 threads)"]
        Static["Tệp tĩnh React build (/assets immutable + SPA fallback no-cache)"]
        MatchCore["Lightweight Matching (Pure Python + NumPy + Pillow)"]
        FastAPI --- Static
        FastAPI --- MatchCore
    end

    subgraph NeonNode["Neon Serverless PostgreSQL (Free · 1 GB/dự án · TLS)"]
        PG[("PostgreSQL 18 (pool_pre_ping, pool_recycle=240, prepare_threshold=None)")]
    end

    subgraph CloudflareNode["Cloudflare R2 (Private Bucket: campusfind · 10 GB-tháng · 0 phí egress)"]
        R2[("Private S3 Storage (r2.dev TẮT hoàn toàn, orig.webp & blur.webp)")]
    end

    subgraph GitHubNode["GitHub Actions (CI/CD & CR-01 Cron)"]
        CI["CI Pipeline (pytest, arch tests, Redocly lint, build, 512MB smoke)"]
        Cron["Daily Cron (CR-01: POST /api/v1/internal/cron/expire-reports)"]
    end

    Browser -- "HTTPS (API /api/v1/* + SPA)" --> FastAPI
    Browser -- "HTTPS GET (Presigned URL 5m / 15m)" --> R2
    FastAPI -- "TLS PostgreSQL" --> PG
    FastAPI -- "S3 SigV4 (PUT / DELETE / Sign GET)" --> R2
    CI -. "Kiểm tra trước khi triển khai" .-> RenderNode
    Cron -- "HTTPS + X-Cron-Secret (CR-01)" --> FastAPI
```

## Đặc điểm vận hành cốt lõi

- **Không có lỗi CORS hay mất Cookie xuyên tên miền:** React SPA và FastAPI cùng chạy dưới một nguồn gốc HTTPS trên Render nên cookie `HttpOnly`, `SameSite=Lax` hoạt động ổn định trên cả iOS Safari và desktop.
- **Không lưu tệp dài hạn trên đĩa Render:** Toàn bộ ảnh gốc, ảnh làm mờ và ảnh bằng chứng Claim đi thẳng vào Cloudflare R2 Private bucket `campusfind`.
- **Chiến lược ONNX (`US-20`) nằm ngoài container production:** Gói `.[eval-onnx]` chỉ cài trên máy cục bộ/CI khi chạy báo cáo so sánh đối chứng để bảo vệ biên an toàn `512 MB RAM` trên Render.
