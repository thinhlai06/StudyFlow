# Runbook: Chạy Cục bộ & Kiểm thử (Local Development)

Tài liệu hướng dẫn thiết lập môi trường chạy local cho người phát triển. **Không cần tài khoản đám mây hay khóa Cloudflare R2** để phát triển và chạy toàn bộ kiểm thử tự động.

## Phạm vi khung S0-05

Tại S0-05 chỉ có `GET /health` và trang khởi động Vite. Chạy hai lệnh cài đặt và khởi động của từng phần dưới đây. Chưa cần database, migration, seed hoặc R2 để kiểm tra `/health`. Kiểm tra sẵn sàng và phục vụ giao diện từ FastAPI bắt đầu ở US-01.

Các kiểm thử ban đầu gồm `backend/tests/integration/test_health_skeleton.py`, `backend/tests/unit/test_config.py` và `frontend/src/app/App.test.tsx`. Vite dùng `frontend/index.html`, `src/main.tsx`, `src/app/App.tsx` và `src/app/App.css`, cấu hình qua `vite.config.ts`, `tsconfig.json` và `eslint.config.js`. Cài đặt tái lập bằng `package-lock.json`.

## 1. Yêu cầu môi trường

- Python `3.12+` (khuyến nghị `venv` hoặc `uv`)
- Node.js `22+` và `npm`
- Docker Desktop chạy PostgreSQL 18 cục bộ tại `127.0.0.1:5433`.

Theo [ADR-0012](../adr/0012-postgresql-18.md), Compose dùng volume mới `campusfind-db-18` tại `/var/lib/postgresql`. Lần chạy đầu sẽ có database trống. Dữ liệu của PostgreSQL 16 vẫn ở volume `campusfind-db`. Không gắn volume cũ cho bản 18 và không xóa volume khi chuyển phiên bản.

## 2. Khởi chạy nhanh (Full Stack Local)

1. Tạo file `.env` cục bộ từ `.env.example` (tuyệt đối không commit `.env` lên Git):
   - `APP_ENV=local`
   - `COOKIE_SECURE=false`
   - `ALLOWED_ORIGINS=http://localhost:5173,http://localhost:8000` *(cho phép kiểm tra CSRF `Origin` qua Vite proxy)*
   - `STORAGE_BACKEND=local`
   - `LOCAL_STORAGE_DIR=backend/.local_storage` *(đã được chặn trong `.gitignore`)*
   - `DATABASE_URL` — Điền địa chỉ PostgreSQL cục bộ theo cấu hình Docker Compose (cổng `5433` trên máy chủ). Để trống `DATABASE_DIRECT_URL` khi dùng chung kết nối này cho Alembic. Không dùng Neon khi chạy kiểm thử.
   - `JWT_SECRET_KEY` — Tạo khóa ngẫu nhiên riêng trên máy, tối thiểu 32 byte.
   - `SEED_MODERATOR_EMAIL=mod@campusfind.local`
   - `SEED_MODERATOR_PASSWORD` — Mật khẩu riêng cho tài khoản kiểm duyệt thử nghiệm trên máy.
2. Đặt biến `POSTGRES_PASSWORD` trong phiên shell bằng mật khẩu chỉ dành cho PostgreSQL cục bộ. Dùng cùng mật khẩu trong `DATABASE_URL`, tên người dùng và cơ sở dữ liệu đều là `campusfind`. Giữ địa chỉ kết nối ngoài Git. Khởi động PostgreSQL cục bộ bằng lệnh sau.
   ```powershell
   docker compose -f ci-cd/docker/docker-compose.yml up -d postgres
   ```
3. Cài đặt Backend (editable package khai báo cả `app` và `evaluation` trong `backend/pyproject.toml`), chạy migration (đã tự động gieo sẵn 8 danh mục, 8 khu vực & `zone_edges`) và gieo tài khoản demo (1 Moderator + 2 Student):
   ```powershell
   python -m venv .venv
   .\.venv\Scripts\Activate.ps1
   pip install -e "backend[dev]"
   alembic -c backend/alembic.ini upgrade head
   python -m app.seed
   uvicorn app.main:app --app-dir backend --reload --port 8000
   ```
   *(Cơ chế ảnh cục bộ: khi `STORAGE_BACKEND=local`, ứng dụng tự động đăng ký route nội bộ `GET /api/v1/local-storage/{signed_token}` — **KHÔNG** đăng ký khi `STORAGE_BACKEND=r2`. `LocalDiskStorage.presign_get(...)` sinh chữ ký HMAC-SHA256 kèm hạn `exp` và phản hồi đúng `Cache-Control: private, no-store` cho `orig.webp`/ảnh Claim, giúp kiểm thử ACL & hết hạn Presigned URL giống hệt Cloudflare R2.)*
4. Khởi chạy Frontend (Vite proxy `/api` và `/health` sang `http://localhost:8000` giữ nguyên `Origin` để giữ chung cookie):
   ```powershell
   npm --prefix frontend ci
   npm --prefix frontend run dev
   ```
5. Mở trình duyệt tại `http://localhost:5173`, kiểm tra sức khỏe API tại `http://localhost:8000/health/ready`.

## 3. Lệnh Kiểm thử Bắt buộc trước khi mở PR

```powershell
# 1. Unit, Integration & Architecture Boundary Tests
pytest backend/tests

# 2. Frontend lint, test & production build
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build

# 3. Kiểm tra hợp đồng OpenAPI 3.1
npx --yes @redocly/cli@2.87.0 lint docs/api/openapi.yaml

# 4. Kiểm tra không emoji trong UI và tài liệu (tương thích Windows PowerShell 5.1)
powershell -ExecutionPolicy Bypass -File ci-cd/scripts/check-no-emoji.ps1

# 5. Chạy đánh giá Matching 36 cặp (từ Sprint 3)
python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json
```

## 4. Tách kiểm thử cục bộ khỏi nghiệm thu dịch vụ thật

Local và CI dùng PostgreSQL cục bộ và `STORAGE_BACKEND=local`. Không nạp cấu hình Neon hoặc khóa R2 vào các lần chạy này. Kiểm tra dịch vụ thật thuộc [quy trình triển khai](deploy.md) và cần xác minh hạn mức trước.

## 5. Cài đặt gói Đối chứng ONNX (Tùy chọn cho `US-20`)

Chỉ cài trên máy cá nhân hoặc job CI riêng — **không thêm vào `Dockerfile` production**:
```powershell
pip install -e "backend[eval-onnx]"
python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --scorer onnx_v10
```
