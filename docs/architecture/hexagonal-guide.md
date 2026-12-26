# Hướng dẫn Kiến trúc Hexagonal (Python FastAPI + React)

Tài liệu hướng dẫn thực hành hằng ngày cho 4 thành viên để mã nguồn sạch, chạy TDD không cần DB và vượt qua `tests/architecture/test_boundaries.py` ngay từ lần đầu.

## 1. Cấu trúc thư mục chuẩn của một Module (`backend/app/modules/<name>/`)

```text
backend/
├── pyproject.toml                # Khai báo 2 top-level package: app và evaluation
├── evaluation/                   # CLI chạy benchmark 36+12 cặp (python -m evaluation.evaluate_matching)
└── app/
    ├── composition_root.py       # Nơi DUY NHẤT nối adapter hạ tầng vào port
    ├── main.py                   # Khởi tạo FastAPI, lifespan, middleware, SPA static
    ├── seed.py                   # python -m app.seed (chỉ tạo tài khoản Moderator/Demo, fail-closed ở prod)
    └── modules/
        ├── platform/             # Tầng 0: Shared Kernel
        │   ├── domain/           # text_norm.py (đ -> d + NFD dùng chung)
        │   ├── ports.py          # IClock, IFileStorage, IUnitOfWork, IDomainEventBus, IAuditLogger/Reader
        │   ├── events.py         # ReportPublishedEvent, LostReportResolvedEvent
        │   ├── errors.py         # DomainError, NotFoundError, ConflictError, ForbiddenError
        │   └── infrastructure/   # SQLAlchemy session/UoW, R2FileStorage, LocalDiskStorage, AuditRepo
        ├── auth/                 # Tầng 1
        ├── notifications/        # Tầng 1
        ├── reports/              # Tầng 2
        ├── matching/             # Tầng 3
        ├── claims/               # Tầng 3
        └── moderation/           # Tầng 4
            ├── ports.py          # Hợp đồng công khai DUY NHẤT module khác được import
            ├── domain/           # Thuần Python: Entities, Value Objects, FSM, thuật toán
            ├── application/      # Use Cases (Command/Query handlers) chỉ phụ thuộc domain & ports
            ├── infrastructure/   # SQLAlchemy models, Repositories, external clients
            └── presentation/     # FastAPI routers & Pydantic camelCase schemas
```

## 2. 6 Luật Kiến trúc Bắt buộc (Khóa bởi `pytest`)

1. **Tầng `domain/` thuần khiết 100%:** Cấm import `fastapi`, `sqlalchemy`, `boto3`, `starlette`, `psycopg` trong bất kỳ file nào thuộc `*/domain/*`. Logic FSM (`Report`, `Claim`), chuẩn hóa tiếng Việt (`đ -> d`), TF-IDF, Center-HSV/HOG-lite/pHash và `LocationGraph` đều chạy unit test trong mili-giây không cần Postgres.
2. **Tầng `application/` chỉ phụ thuộc `domain/` và `ports.py`:** Không import ORM model hay adapter hạ tầng.
3. **Giao tiếp liên module duy nhất qua `ports.py`:** Module A chỉ được import từ `app.modules.<B>.ports` (interface và DTO bất biến `@dataclass(frozen=True)`). Các hàm thuần của `platform.domain` được xuất lại qua `platform.ports`, không bao giờ import `domain/`, `application/` hay `infrastructure/` của module nghiệp vụ B.
   Dùng tên gói chuẩn `app` hoặc import tương đối. Không dùng tiền tố `backend.app` hay nạp module động trong các module nghiệp vụ và nền tảng vì không thể xác minh đầy đủ quan hệ phụ thuộc khi phân tích tĩnh.
4. **Tuân thủ DAG 4 tầng 1 chiều:**
   - `platform` (0) ← `auth`, `notifications` (1) ← `reports` (2) ← `matching`, `claims` (3) ← `moderation` (4).
   - `notifications -> auth.ports.IUserLookup` là **cạnh cùng tầng (Tầng 1 → Tầng 1) duy nhất** được phép trong `test_boundaries.py`.
   - Cấm `reports` import `matching` hoặc `claims` (dùng Dependency Inversion `IImageFeaturePort`, `ITextFeaturePort` + `ReportPublishedEvent`/`LostReportResolvedEvent`).
   - Cấm `matching` và `claims` import lẫn nhau; cấm bất kỳ module nào import `moderation`.
5. **Chỉ nối DI ở `composition_root.py`:** Các adapter cụ thể (`R2FileStorage`, `LightweightImageFeatureAdapter`, `SqlAlchemyReportRepository`) chỉ được lắp ráp tại `composition_root.py`.
6. **Một giao dịch `IUnitOfWork` cho mỗi Use Case:** Repository chỉ gọi `session.flush()`; chỉ Use Case cấp cao nhất gọi `uow.commit()`.
   - **Ngoại lệ an ninh bắt buộc (R6 — `confirm_handover`):** Khi người dùng nhập sai `handover_code`, Use Case **PHẢI gọi `uow.commit()` để lưu `handover_attempts += 1` TRƯỚC khi trả/ném lỗi `400` hoặc `423 Locked`**. Nếu để `DomainError` làm UoW rollback, bộ đếm chống brute-force 5 lần sẽ bị vô hiệu hóa!

## 3. Cách viết Test theo TDD không chờ module khác

Khi phát triển `claims` (Quang Anh) hoặc `moderation` (Dũng) trong lúc module khác đang làm song song:
1. Tạo Fake/Stub thực thi `IReportStatusPort`, `IAuditLogger`, `INotificationService`, `IClock` trong `tests/unit/<module>/fakes.py`.
2. Viết unit test đỏ cho mọi AC của Use Case trong `tests/unit/<module>/`.
3. Cài đặt `domain/` và `application/` để unit test xanh.
4. Khi module hạ tầng sẵn sàng, viết integration test chạy trên PostgreSQL Docker thật (`tests/integration/<module>/`) kiểm tra ràng buộc DB, `SELECT ... FOR UPDATE`, RBAC và quyền riêng tư `orig.webp`.

## 4. Kiến trúc Frontend (`frontend/src/`)

```text
frontend/src/
├── app/                 # Router, AuthProvider, QueryClient (single-flight refresh mutex)
├── shared/              # Design tokens CSS, API client, Lucide wrapper, ColdStartBanner, Dialog
└── features/
    ├── auth/            # Login, Register, Demo student quick-fill
    ├── reports/         # Feed, Search/Filter, 2-step Found/Lost Intake, Canvas compressor, PII regex
    ├── matching/        # Match list, 10-tick calibrated meters, Dismiss
    ├── claims/          # Blind-proof Claim modal, Proof coach, Pickup slip, Handover input (Finder)
    ├── moderation/      # Grouped Queue, 2-Column Workbench, Dual-Pane Lightbox, Audit Drawer, Dashboard
    └── notifications/   # Bell dropdown, Unread polling (60s visible tab only)
```

Mọi yêu cầu API dùng đường dẫn tương đối `/api/v1/...` và tự động gắn `X-CSRF-Token` đọc từ cookie `csrf_token`.
