# Lập luận Kiến trúc & Mẫu Thiết kế (Architecture & Pattern Rationale)

Tài liệu này giải thích rõ **vì sao CampusFind chọn kiến trúc và 5 mẫu thiết kế cốt lõi** — đáp ứng trực tiếp tiêu chí *"Architecture and pattern rationale"* của môn học.

## 1. Vì sao chọn Hexagonal Modular Monolith thay vì Microservices hoặc FastAPI phẳng?

| Tiêu chí | Modular Monolith Hexagonal (Đã chọn) | Microservices (Core + ML + Queue) | FastAPI phẳng (`routers/services/models`) |
|---|---|---|---|
| **Làm việc song song 4 người** | 4 người sở hữu 4 cụm module độc lập, ranh giới khóa bằng `pytest`, xung đột Git rất thấp | Tách repo/service dễ lệch hợp đồng API & khó chạy local | Dễ sửa đè nhau ở `models.py` và `services.py` |
| **Giới hạn 512 MB RAM Render Free** | 1 container nền `~170–190 MB RSS` (DoD `<= 220 MB`, đỉnh `< 350 MB`), 1 lần thức giấc (cold-start) | 2–3 container nhân đôi thời gian ngủ và lỗi timeout mạng | Nhẹ nhưng khó kiểm soát vòng đời phụ thuộc |
| **Bằng chứng TDD & Bảo trì `CR-01`** | Unit test `domain/` + `application/` chạy <1s không cần DB; `CR-01` thay đổi cục bộ từng adapter/strategy | Nặng công dựng test tích hợp liên service | Phải mock trực tiếp SQLAlchemy/HTTP, dễ vỡ khi bảo trì |
| **Độ sạch khi thay công nghệ** | Đổi `R2 ↔ Local`, `Lightweight ↔ ONNX`, `LogEmail ↔ Resend` không đụng nghiệp vụ | Tốn chi phí tuần tự hóa mạng | Sửa lan khắp các router |

## 2. Năm Mẫu Thiết kế (Design Patterns) áp dụng thực chất

### Pattern 1: Ports & Adapters (Hexagonal Architecture)
- **Vấn đề:** CampusFind phải chạy test CI không có tài khoản Cloudflare R2, hỗ trợ so sánh thuật toán Matching, và có thể nâng cấp gửi email thật sau v1.0.
- **Cách áp dụng:** Tầng `application/` chỉ gọi các giao diện `IFileStorage`, `IClock`, `IImageFeaturePort`, `IEmailSender`, `IReportRepository`. Hạ tầng (`R2FileStorage` vs `LocalDiskStorage`; `SystemClock` vs `FrozenClock`; `LogEmailSender`) cắm vào ở `composition_root.py`.
- **Giá trị đo được:** 100% kiểm thử tự động chạy cục bộ và trên GitHub Actions không cần bí mật cloud; kiểm thử thời hạn 72 giờ và hết hạn 30 ngày tức thì nhờ `FrozenClock`.

### Pattern 2: Strategy Pattern (Matching Engine đa tín hiệu)
- **Vấn đề:** Đề bài yêu cầu kết hợp Text + Image + Context và có tùy chọn pretrained image embeddings, trong khi Render Free giới hạn 512 MB RAM và `CR-01` cần nâng cấp thuật toán Matching v1.1 mà vẫn giữ được bản v1.0 để đối chứng trên cùng bộ dữ liệu.
- **Cách áp dụng:** Hai phiên bản cùng thực hiện `IMatchScorer`. Mỗi phiên bản khởi tạo `TextFeatures` từ từ điển tương ứng. Phần ảnh dùng `IImageScorer`, phần ngữ cảnh dùng chung hàm `context_score`.
  - `LightweightImageScorer` (Center-HSV + 32-dim Sobel HOG-lite + Calibrated pHash) cho production 512 MB RAM.
  - `OnnxImageScorer` (MobileNetV3-Small ONNX) cho bài toán đối chứng `US-20`.
  - `MatchingScorerV10` vs `MatchingScorerV11` (thêm phạt xung đột hãng/màu và từ điển mở rộng trong `CR-01`).
- **Giá trị đo được:** [Báo cáo CR-01](../evaluation/report-cr01-comparison.md) tính lại hai bộ chấm gọn nhẹ và đọc số đo ONNX từ bản lưu US-20 đã xác minh. Trên 36 cặp gốc, F1 tăng từ 0,6842 lên 0,7429. Ứng dụng vẫn chạy được khi không cài ONNX.

### Pattern 3: Finite State Machine (State Pattern / Explicit Transition Table)
- **Vấn đề:** Vòng đời báo cáo `FOUND` (`OPEN → UNDER_VERIFICATION → AWAITING_HANDOVER → RESOLVED/CLOSED/REMOVED`) và `Claim` (10 trạng thái gồm `ON_HOLD` bảo toàn `pre_hold_status`, `REVOKED`, `CANCELLED`, `AUTO_CLOSED`) có nhiều trường hợp biên dễ sinh lỗi dữ liệu mồ côi hoặc cho phép thao tác trái luật.
- **Cách áp dụng:** Định nghĩa bảng chuyển trạng thái tường minh ngay trên thực thể miền `Report` và `Claim`; mọi thao tác đổi trạng thái đều đi qua phương thức miền kiểm tra bất biến trước khi ghi DB.
- **Giá trị đo được:** Ngăn triệt để lỗi sửa/đóng tin khi đang có Claim, lỗi Crash khi `LOST` đã tự đóng trước lúc bàn giao, và bảo toàn nguyên trạng các Claim cạnh tranh khi Moderator thu hồi duyệt.

### Pattern 4: Repository + Unit of Work (ACID Cross-Module Atomicity)
- **Vấn đề:** Một hành động như `approve_claim` hoặc `confirm_handover` cập nhật đồng thời 4 bảng (`reports`, `claims`, `audit_logs`, `notifications`) và phải chống duyệt trùng giữa hai Moderator đồng thời.
- **Cách áp dụng:** Mỗi Use Case mở đúng 1 phiên `IUnitOfWork` (bọc SQLAlchemy Session theo scope request), khóa dòng theo thứ tự chuẩn `reports (ORDER BY id ASC) FOR UPDATE` (gồm `FOUND`, `LOST` và mọi `other_found_ids` liên quan khi tự rút Claim anh em) trước `claims`, các repository chỉ gọi `flush()` và Use Case gọi `commit()` một lần duy nhất (hoặc rollback toàn bộ khi có lỗi `409 Conflict`). Riêng nhánh nhập sai `handover_code` (`R6`), Use Case chủ động gọi `uow.commit()` cho `handover_attempts += 1` trước khi trả `400`/`423` để giữ bền bộ đếm chống brute-force.
- **Giá trị đo được:** Đảm bảo tuyệt đối AG4 (không bao giờ duyệt trùng 2 Claim) và không bao giờ sinh trạng thái nửa vời giữa `reports`, `claims` và `audit_logs`.

### Pattern 5: In-Process Domain Event Bus (Dependency Inversion)
- **Vấn đề:** Khi `reports` tạo/cập nhật tin xong cần kích hoạt `matching` chấm điểm và `notifications` báo tin, nhưng nếu `reports` gọi trực tiếp `matching` sẽ tạo vòng lặp phụ thuộc `reports ⇄ matching` phá vỡ Hexagonal DAG.
- **Cách áp dụng:** Sau khi `reports` lưu thành công bản ghi vào DB, Use Case phát sự kiện `ReportPublishedEvent(report_id)` qua `platform.IDomainEventBus`. Module `matching` đăng ký lắng nghe tại `composition_root.py` để chạy chấm điểm ứng viên.
- **Giá trị đo được:** Xóa sạch phụ thuộc vòng, giữ `tests/architecture/test_boundaries.py` xanh 100%, dễ gắn thêm subscriber sau này (ví dụ ghi thống kê hoặc gửi webhook) mà không sửa code `reports`.
