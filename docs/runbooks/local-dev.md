# Runbook: Chạy Cục bộ & Kiểm thử (Local Development)

Tài liệu hướng dẫn thiết lập môi trường chạy local cho người phát triển. **Không cần tài khoản đám mây hay khóa Cloudflare R2** để phát triển và chạy toàn bộ kiểm thử tự động.

## Phạm vi US-01

Từ US-01, chạy `docker compose -f ci-cd/docker/docker-compose.yml up --build` sau khi đặt mật khẩu PostgreSQL cục bộ ở bước 2. Mở `http://localhost:8000`. Container tự chạy migration, dùng volume ảnh riêng và phục vụ bản build Vite. Các bước 3–5 bên dưới dành cho chạy trực tiếp trên máy.

`GET /health` trả trạng thái tiến trình ngay cả khi thiếu DB. `GET /health/ready` cần PostgreSQL và thư mục ảnh ghi được. Mỗi lần khởi động lại, cần xin liên kết ảnh cục bộ mới vì khóa ký chỉ tồn tại trong tiến trình. Không bật nhật ký truy cập chứa liên kết đã ký.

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
   - `SEED_STUDENT_PASSWORD` — Mật khẩu mẫu khác với mật khẩu kiểm duyệt viên, dài 8–128 ký tự.
2. Đặt biến `POSTGRES_PASSWORD` trong phiên shell bằng mật khẩu chỉ dành cho PostgreSQL cục bộ. Dùng cùng mật khẩu trong `DATABASE_URL`, tên người dùng và cơ sở dữ liệu đều là `campusfind`. Giữ địa chỉ kết nối ngoài Git. Khởi động PostgreSQL cục bộ bằng lệnh sau.
   ```powershell
   docker compose -f ci-cd/docker/docker-compose.yml up -d postgres
   ```
3. Cài đặt backend và chạy migration từ thư mục gốc. US-01 tạo nhật ký và hàng đợi dọn ảnh. Khởi tạo tài khoản thuộc US-02 và danh mục thuộc US-03.
   ```powershell
   python -m venv .venv
   .\.venv\Scripts\Activate.ps1
   pip install -e "backend[dev]"
   alembic -c backend/alembic.ini upgrade head
   python -m app.seed
   uvicorn app.main:app --app-dir backend --reload --port 8000 --no-access-log
   ```
   *(Cơ chế ảnh cục bộ: khi `STORAGE_BACKEND=local`, ứng dụng tự động đăng ký route nội bộ `GET /api/v1/local-storage/{signed_token}` — **KHÔNG** đăng ký khi `STORAGE_BACKEND=r2`. `LocalDiskStorage.presign_get(...)` sinh chữ ký HMAC-SHA256 kèm hạn `exp` và phản hồi đúng `Cache-Control: private, no-store` cho `orig.webp`/ảnh Claim, giúp kiểm thử ACL & hết hạn Presigned URL giống hệt Cloudflare R2.)*
4. Khởi chạy Frontend (Vite proxy `/api` và `/health` sang `http://localhost:8000` giữ nguyên `Origin` để giữ chung cookie):
   ```powershell
   npm --prefix frontend ci
   npm --prefix frontend run dev
   ```
5. Mở trình duyệt tại `http://localhost:5173`, kiểm tra sức khỏe API tại `http://localhost:8000/health/ready`.

Tại US-02, đặt thêm `SEED_STUDENT_PASSWORD` trong tệp môi trường cục bộ khi gieo dữ liệu mẫu. Hai địa chỉ `student1@campusfind.local` và `student2@campusfind.local` chỉ được tạo khi chạy lệnh gieo ở local hoặc demo. Lệnh không đổi mật khẩu hoặc nâng quyền tài khoản đã tồn tại. Khi chạy trực tiếp ở local mà chưa đặt khóa JWT, ứng dụng tạo khóa tạm và phiên truy cập phải được làm mới sau khi khởi động lại. Ở demo và production phải đặt khóa riêng ít nhất 32 byte. Đường dẫn giao diện là `/login` và `/register`.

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

Local và CI dùng PostgreSQL cục bộ và `STORAGE_BACKEND=local`. Chạy migration trước pytest trên DB thử nghiệm riêng, trống dữ liệu nghiệp vụ, tại địa chỉ loopback. Kiểm thử dùng giao dịch lồng nhau và hoàn tác khi kết thúc. Không nạp cấu hình Neon hoặc khóa R2 vào các lần chạy này. Kiểm tra dịch vụ thật thuộc [quy trình triển khai](deploy.md) và cần xác minh hạn mức trước.

## 5. Cài đặt gói Đối chứng ONNX (Tùy chọn cho `US-20`)

Chỉ cài trên máy cá nhân hoặc job CI riêng — **không thêm vào `Dockerfile` production**:
```powershell
pip install -e "backend[eval-onnx]"
python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --scorer onnx_v10
```
