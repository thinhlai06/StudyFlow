# Runbook: Chạy Cục bộ & Kiểm thử (Local Development)

Tài liệu hướng dẫn thiết lập môi trường chạy local cho cả 4 thành viên. **Không cần tài khoản đám mây hay khóa Cloudflare R2** để phát triển và chạy toàn bộ kiểm thử tự động.

## 1. Yêu cầu môi trường

- Python `3.12+` (khuyến nghị `venv` hoặc `uv`)
- Node.js `22+` và `npm`
- Docker Desktop (chạy PostgreSQL 16 cục bộ; dùng cổng `5433` nếu cổng `5432` đã bị chiếm trên Windows)

## 2. Khởi chạy nhanh (Full Stack Local)

1. Tạo file `.env` cục bộ từ `.env.example` (tuyệt đối không commit `.env` lên Git):
   - `APP_ENV=local`
   - `COOKIE_SECURE=false`
   - `STORAGE_BACKEND=local` (lưu ảnh vào thư mục tạm bỏ qua bởi `.gitignore`)
   - `DATABASE_URL=postgresql+psycopg://postgres:postgres@localhost:5433/campusfind`
   - `JWT_SECRET_KEY=dev-only-secret-change-in-production-32bytes`
2. Khởi động PostgreSQL local:
   ```powershell
   docker compose -f ci-cd/docker/docker-compose.yml up -d postgres
   ```
3. Cài đặt Backend, chạy migration và seed dữ liệu mẫu (8 danh mục, 8 khu vực, 1 Moderator + 2 Student demo):
   ```powershell
   python -m venv .venv
   .\.venv\Scripts\Activate.ps1
   pip install -e "backend[dev]"
   alembic -c backend/alembic.ini upgrade head
   python -m backend.app.seed
   uvicorn app.main:app --app-dir backend --reload --port 8000
   ```
4. Khởi chạy Frontend (Vite tự proxy `/api` sang `http://localhost:8000` để giữ chung origin cookie):
   ```powershell
   npm --prefix frontend install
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

# 4. Kiểm tra không emoji trong UI và tài liệu
pwsh -File ci-cd/scripts/check-no-emoji.ps1

# 5. Chạy đánh giá Matching 36 cặp (từ Sprint 3)
python -m backend.evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json
```

## 4. Kiểm thử Kết nối Cloudflare R2 Cục bộ (Tùy chọn)

- Lưu cấu hình R2 riêng tư trong tệp bị `.gitignore` chặn (ví dụ `.env.campusfind.local`), đặt `STORAGE_BACKEND=r2`.
- Không bao giờ in hoặc commit `R2_ACCESS_KEY_ID` hay `R2_SECRET_ACCESS_KEY`.

## 5. Cài đặt gói Đối chứng ONNX (Tùy chọn cho `US-20`)

Chỉ cài trên máy cá nhân hoặc job CI riêng — **không thêm vào `Dockerfile` production**:
```powershell
pip install -e "backend[eval-onnx]"
python -m backend.evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --scorer onnx_v10
```
