# 05. Quy tắc Nghiệp vụ Dùng chung (R1 đến R12)

Đây là hợp đồng bất biến xuyên suốt các module của CampusFind. Thay đổi bất kỳ quy tắc nào phải thống nhất trong cuộc họp Daily, cập nhật đồng bộ tài liệu này, spec liên quan, sơ đồ UML và bổ sung kiểm thử tự động tương ứng.

| Mã | Tên quy tắc | Module áp dụng |
|---|---|---|
| R1 | Xác thực, Phiên đăng nhập & Phân quyền RBAC | `auth`, tất cả endpoint ghi/riêng tư |
| R2 | Bảo vệ riêng tư theo tầng (Tiered Blind-Proofing) & R2 Private | `reports`, `claims`, `moderation`, `platform` |
| R3 | Chống rò rỉ dữ liệu bí mật & Oracle Attack trong Matching | `matching`, `reports`, `moderation` |
| R4 | Thời gian UTC & Múi giờ Việt Nam (`Asia/Ho_Chi_Minh`) | Tất cả module |
| R5 | Toàn vẹn FSM, Thứ tự khóa chuẩn & Chỉ mục duy nhất | `claims`, `reports`, `moderation` |
| R6 | Mã bàn giao 2 bên (`handover_code`) & Chống dò mã | `claims`, `moderation` |
| R7 | Khóa bất biến báo cáo & Thu hồi duyệt không hủy bằng chứng (`ON_HOLD`) | `reports`, `claims`, `moderation` |
| R8 | Chuẩn hóa tiếng Việt, Trọng số động & Giao thức đánh giá không rò rỉ | `matching`, `evaluation` |
| R9 | Đồng bộ Cloudflare R2 & Chính sách xóa dữ liệu PII | `platform`, `reports`, `claims`, `moderation` |
| R10 | Kỷ luật 512 MB RAM, Luồng đồng bộ & Độ bền kết nối Neon | `platform`, `reports`, `matching`, `auth` |
| R11 | Chuẩn giao diện Ký Gửi Khuôn Viên & Ngôn ngữ tiếng Việt | `frontend` |
| R12 | Giới hạn tần suất nền (v1.0), Demo an toàn & Ranh giới `CR-01` | `platform`, `auth`, `reports`, `claims` |

---

## R1: Xác thực, Phiên đăng nhập & Phân quyền RBAC

- Hệ thống có đúng 2 vai trò trong v1.0: `USER` (Sinh viên/Cán bộ) và `MODERATOR` (seed qua CLI/migration).
- Mật khẩu băm bằng **Argon2id** cấu hình tiết kiệm RAM chuẩn OWASP (`memory_cost=19456`, `time_cost=2`, `parallelism=1`), chạy sau `BoundedSemaphore(2)` toàn cục.
- Access Token JWT hạn **15 phút** (`HttpOnly`, `SameSite=Lax`, `Path=/api`); Refresh Token xoay vòng hạn **7 ngày** (`HttpOnly`, `SameSite=Lax`, `Path=/api/v1/auth`, lưu hash trong `refresh_tokens` kèm `family_id`); `csrf_token` (`HttpOnly=False`, `Path=/`) đối chiếu bằng `hmac.compare_digest` với header `X-CSRF-Token` trên mọi thao tác ghi đã đăng nhập.
- **Chống đá đăng xuất đa tab:** Khi xoay vòng Refresh Token, khóa dòng bằng `SELECT ... FOR UPDATE`; nếu token cũ bị gửi lại trong **cửa sổ ân hạn 10 giây**, không thu hồi family; nếu gửi lại sau >10 giây, thu hồi toàn bộ `family_id`.
- Không bao giờ tin `userId` hoặc `role` từ client; danh tính chỉ đọc qua port `ICurrentUser`.
- **Kiểm thử bắt buộc:** Unit test Argon2id/JWT; Integration test RBAC (`401`/`403`), CSRF fail (`403`) và xoay vòng token đa tab.

## R2: Bảo vệ riêng tư theo tầng (Tiered Blind-Proofing) & R2 Private

- Bucket Cloudflare R2 `campusfind` bắt buộc ở chế độ **Private hoàn toàn (tắt `r2.dev`)**.
- Mọi ảnh tải lên bị giới hạn `<= 5 MB`, tối đa 3 ảnh/báo cáo và 2 ảnh/Claim, kiểm tra magic bytes (`JPEG`, `PNG`, `WEBP`), xóa sạch metadata EXIF/GPS và nén về `WebP` (cạnh dài `<= 1280px`).
- **Chính sách che mờ ảnh `FOUND`:**
  - 3 danh mục nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`): **bắt buộc** `blur_public_photo = true` (không cho tắt).
  - 5 danh mục còn lại (`KEYS`, `BAGS_BACKPACKS`, `BOOKS_STATIONERY`, `CLOTHING_ACCESSORIES`, `OTHER`): mặc định `true`, người nhặt được phép tắt.
  - Ảnh mờ `blur.webp` tạo bằng cách thu nhỏ xuống tối đa **`400px`** rồi áp `GaussianBlur(radius=28)` (phá hủy chi tiết tần số cao, không thể đảo ngược); **tuyệt đối không nướng chữ vào ảnh mờ**.
- **Chính sách Thẻ Sinh viên / Giấy tờ (`DOCUMENTS_CARDS`):** Chỉ bắt buộc **che mã sinh viên / số CCCD** trên bảng tin công khai (ví dụ hiển thị gợi ý `MSSV ***044`), tên người trên thẻ có thể giữ trong tiêu đề/mô tả công khai để chủ thật nhận diện ngay; ảnh gốc `orig.webp` và full MSSV/ngày sinh luôn ẩn cho Kiểm duyệt viên đối chiếu.
- **Kiểm soát Presigned URL:**
  - `blur.webp` và ảnh `LOST`: Presigned GET 15 phút (`public, max-age=600`).
  - `orig.webp` của `FOUND`: **CHỈ** cấp Presigned GET 5 phút (`private, no-store`) cho `found_report.reporter_id` và `MODERATOR` (không cấp cho Claimant, kể cả `APPROVED`).
  - Ảnh bằng chứng Claim: **CHỈ** cấp cho `claim.claimant_id` và `MODERATOR` (không cấp cho Finder).
- **Ẩn thông tin liên hệ & tủ lưu trữ:** Không bao giờ trả email/SĐT người đăng trên bảng tin công khai (cả `LOST` lẫn `FOUND`). Với `DROPPED_AT_DESK`, feed công khai chỉ hiện khu vực chung; sau duyệt chỉ mở tên quầy và giờ trực cho Claimant (số tủ/ngăn nội bộ chỉ Kiểm duyệt viên thấy). Với `HELD_BY_FINDER`, liên hệ người nhặt chỉ mở một chiều cho Claimant sau duyệt.
- **Kiểm thử bắt buộc:** Integration test chứng minh Guest, User khác và Claimant `APPROVED` nhận `403` khi gọi endpoint lấy URL `orig.webp`; Finder nhận `403` khi truy cập ảnh bằng chứng Claim; kiểm tra DTO công khai không chứa trường bí mật.

## R3: Chống rò rỉ dữ liệu bí mật & Oracle Attack trong Matching

- `secret_verification_note` (của `FOUND`) và `private_proof_note` (của `LOST`) **tuyệt đối không được đưa vào corpus Text Matching** và không bao giờ xuất hiện trong `match_reasons` trả về cho sinh viên.
- Sinh viên chỉ nhận **3 phân tầng tin cậy** (`HIGH >= 0.80`, `MEDIUM 0.65–0.79`, `POSSIBLE 0.55–0.64`) cùng điểm thành phần **làm tròn bậc 10%** (`0.1` step) và lý do từ dữ liệu công khai. Điểm thực chi tiết (`0.86`, `S_text`, `S_image`, `S_context`) chỉ cấp cho `MODERATOR` và script đánh giá ngoại tuyến.
- Khi có tin `LOST` công khai khớp cao do người khác đăng trước đó nhưng Claimant không phải chủ tin `LOST` ấy, hệ thống hiển thị **Cảnh báo chống nhận vơ** trên bàn làm việc của Kiểm duyệt viên.
- **Kiểm thử bắt buộc:** Unit test khẳng định thay đổi `secret_verification_note` không làm đổi điểm `S_total`; Integration test so sánh DTO trả về cho `USER` (làm tròn 10%) vs `MODERATOR` (điểm thực).

## R4: Thời gian UTC & Múi giờ Việt Nam

- Mọi cột thời gian lưu PostgreSQL kiểu `TIMESTAMPTZ` (UTC ISO 8601 hậu tố `Z`). Giao diện nhập và hiển thị theo múi giờ `Asia/Ho_Chi_Minh` (`UTC+7`).
- Mọi logic kiểm tra hạn 72h, độ trễ thời gian Matching `C_time` và hết hạn 30 ngày phải đọc giờ qua port `IClock`, không gọi `datetime.now()` trực tiếp trong Domain/Application.
- `occurred_at` của báo cáo không được vượt quá `now_utc + 15 phút`.
- **Kiểm thử bắt buộc:** Unit test `C_time` qua ranh giới ngày `UTC` vs `ICT (UTC+7)` và `handover_expires_at` mốc đúng 72 giờ.

## R5: Toàn vẹn FSM, Thứ tự khóa chuẩn & Chỉ mục duy nhất

- Cấm tự gửi Claim lên tin `FOUND` do chính mình đăng (`claimant_id != found_report.reporter_id`), cấm gửi Claim lên tin `LOST`, cấm gắn `lost_report_id` không thuộc `claimant_id` hoặc không ở trạng thái `OPEN`.
- **Chỉ mục duy nhất dưới PostgreSQL (đảm bảo AG4 tuyệt đối):**
  - `uq_claims_one_approved_per_report`: tối đa 1 Claim có `status IN ('APPROVED', 'HANDED_OVER')` trên mỗi `found_report_id`.
  - `uq_claims_one_open_per_user_report`: tối đa 1 Claim đang hoạt động (`PENDING`, `NEED_MORE_INFO`, `ON_HOLD`, `APPROVED`) trên mỗi cặp `(found_report_id, claimant_id)`.
- **Thứ tự khóa chống Deadlock:** Mọi Use Case thay đổi trạng thái (`submit`, `withdraw`, `approve`, `reject`, `revoke`, `confirm-handover`, `remove`) phải khóa dòng `reports` (`SELECT ... FOR UPDATE`, sắp `id ASC` nếu khóa đồng thời `FOUND` và `LOST`) **TRƯỚC** khi khóa bảng `claims`.
- **Kiểm thử bắt buộc:** Integration test chạy 2 luồng `approve` song song trên 2 Claim khác nhau của cùng 1 `FOUND` (chỉ 1 thành công `200`, luồng còn lại `409 Conflict`).

## R6: Mã bàn giao 2 bên (`handover_code`) & Chống dò mã

- Sinh ngẫu nhiên mật mã học (`secrets.choice`) gồm **6 ký tự** thuộc bảng 32 ký tự Crockford không nhầm lẫn (`ABCDEFGHJKMNPQRSTUVWXYZ23456789`).
- Hiệu lực **72 giờ** (`handover_expires_at`). Khóa xác nhận sau **5 lần nhập sai** (`handover_attempts`, so sánh bằng `hmac.compare_digest`).
- **Quy tắc hiển thị một phía:** `handover_code` **CHỈ** được trả trong DTO của `claim.claimant_id` khi `claim.status == 'APPROVED'`. Tuyệt đối không trả cho Finder hay Moderator.
- **Quyền nhập mã xác nhận (`confirm-handover`):**
  - `DROPPED_AT_DESK`: chỉ `MODERATOR`.
  - `HELD_BY_FINDER`: `found_report.reporter_id` (Finder) hoặc `MODERATOR`.
  - Claimant gọi trực tiếp nhận `403 Forbidden`.
- Khi xác nhận hợp lệ: Claim → `HANDED_OVER`, mọi Claim `ON_HOLD` cùng món → `AUTO_CLOSED`, `FOUND` → `RESOLVED`; nếu có `lost_report_id` đang `OPEN` → `RESOLVED` và tự rút (`WITHDRAWN`) các Claim mở khác của cùng `lost_report_id` đó (tính lại trạng thái `FOUND` tương ứng).
- **Kiểm thử bắt buộc:** Integration test khóa sau 5 lần sai, Claimant gọi bị `403`, Finder/Moderator không thấy mã trong response GET, và đóng đồng bộ `FOUND` + `LOST`.

## R7: Khóa bất biến báo cáo & Thu hồi duyệt không hủy bằng chứng (`ON_HOLD`)

- Khi báo cáo `FOUND` rời trạng thái `OPEN` (`UNDER_VERIFICATION`, `AWAITING_HANDOVER`, `RESOLVED`, `CLOSED`, `REMOVED`), cấm sửa `secret_verification_note`, `images`, `category`, `handover_mode` và cấm người nhặt tự đóng (`CLOSED` → `409 Conflict`).
- Khi Kiểm duyệt viên duyệt Claim A, mọi Claim đang ở `PENDING` hoặc `NEED_MORE_INFO` trên cùng `FOUND` chuyển sang **`ON_HOLD`** và lưu lại trạng thái trước đó vào cột **`pre_hold_status`**.
- Khi Kiểm duyệt viên gọi `REVOKE_APPROVAL` (bắt buộc nhập lý do `>= 10` ký tự): Claim A → `REVOKED`, mọi Claim `ON_HOLD` được **khôi phục về đúng `pre_hold_status`** (`PENDING` hoặc `NEED_MORE_INFO`), báo cáo `FOUND` quay về `UNDER_VERIFICATION` (nếu còn Claim mở) hoặc `OPEN` (nếu không còn).
- Khi Kiểm duyệt viên gỡ tin `REMOVED` (ví dụ tin giả hoặc người nhặt bỏ trốn), mọi Claim mở chuyển sang **`CANCELLED`** (trung tính, không tính lỗi cho Claimant).
- **Kiểm thử bắt buộc:** Unit + Integration test đủ chuỗi `Approve → ON_HOLD → Revoke → Restore exact pre_hold_status` và `Remove → CANCELLED`.

## R8: Chuẩn hóa tiếng Việt, Trọng số động & Giao thức Đánh giá Không Rò Rỉ

- Tiền xử lý văn bản: Unicode NFC → chữ thường → **đổi tường minh `đ -> d` trước khi tách dấu NFD** → loại stop-words báo mất/nhặt → chuẩn hóa từ đồng nghĩa khuôn viên → tính **`S_text = max(sim(accented), 0.95 * sim(ascii))`** trên Word (1,2)-gram + Char 3-gram (tối đa 2.000 term, `title` trọng số ×2).
- Đặc trưng ảnh production (`lightweight`, 0 OpenCV): **`S_image = 0.55 * CenterHSV + 0.35 * EdgeOrientation32 + 0.10 * CalibratedPHash`**, ghép nhiều ảnh bằng `0.75 * max_pair + 0.25 * mean_top2`.
- Ngữ cảnh: `S_context = 0.45 * C_cat(8x8 affinity) + 0.30 * C_loc(8-zone graph, NULL=0.50) + 0.25 * C_time(Δ>=0: exp(-Δ/7); -14<=Δ<0: 0.65*exp(Δ/3))`. Lọc bỏ cặp `Δ < -14 ngày`; tối đa 200 ứng viên gần nhất trong `±60 ngày`.
- **Dynamic Weighting & Low-Text Gate:** Có ảnh 2 phía `0.50 Text + 0.25 Image + 0.25 Context`; thiếu ảnh ít nhất 1 phía `0.70 Text + 0.30 Context`. Nếu `S_text < 0.15` và (thiếu ảnh hoặc `S_image < 0.40`) → đóng trần `S_total <= 0.45`. Ngưỡng v1.0 cố định trước khi đánh giá: **`MATCH_THRESHOLD = 0.55`**.
- Bộ **36 cặp v1.0** giữ nguyên (frozen), chụp ảnh thật **khác phông nền cho Positive** và **cùng phông nền cho Hard-Negative**. `CR-01` bổ sung **12 cặp unseen holdout** để chứng minh khái quát hóa không overfitting.
- **Kiểm thử bắt buộc:** Unit test `đ/d`, bất đối xứng `C_time`, Low-Text Gate, Dynamic Weighting và chạy tái lập `evaluate_matching.py`.

## R9: Đồng bộ Cloudflare R2 & Chính sách Xóa dữ liệu PII

- Upload ảnh lên R2 luôn thực hiện **bên ngoài** giao dịch DB; nếu commit DB thất bại, thực hiện best-effort xóa các key vừa upload.
- Xóa ảnh, gỡ tin `REMOVED` hoặc dọn lưu trữ (`RESOLVED + 30 ngày` ở `CR-01`) phải ghi key vào bảng `storage_cleanup_queue` trong cùng giao dịch DB, thử xóa ngay sau commit và quét lại qua cron hằng ngày.
- **Kiểm thử bắt buộc:** Integration test mô phỏng lỗi R2 khi xóa tin đảm bảo hàng đợi `storage_cleanup_queue` giữ lại key cần dọn.

## R10: Kỷ luật 512 MB RAM, Luồng đồng bộ & Độ bền kết nối Neon

- Không cài `torch`, `tensorflow`, `opencv-python-headless`, `scikit-learn`, `scipy` vào container production.
- Backend dùng **sync SQLAlchemy 2.0** + endpoint `def` thường + giới hạn AnyIO threadpool = `8`; đặt `OPENBLAS_NUM_THREADS=1`, `OMP_NUM_THREADS=1`, `MALLOC_ARENA_MAX=2`; `Image.MAX_IMAGE_PIXELS = 25_000_000`; `Semaphore(2)` cho xử lý ảnh.
- Engine Neon bật `pool_pre_ping=True`, `pool_recycle=240`, `pool_size=5`, `max_overflow=5`, `prepare_threshold=None`.
- Tách `/health` (liveness không truy vấn DB) và `/health/ready` (kiểm tra DB + R2).
- **Kiểm thử bắt buộc:** Smoke test `docker run --memory=512m` ở Sprint 1.

## R11: Chuẩn giao diện Ký Gửi Khuôn Viên & Ngôn ngữ tiếng Việt

- Không dùng emoji trong toàn bộ UI và tài liệu; chỉ dùng **Lucide Icons** thống nhất độ dày nét (`1.75px`).
- Không lộ tên enum/cột kỹ thuật (`ON_HOLD`, `REVOKED`, `pre_hold_status`, `SELECT FOR UPDATE`) trong văn bản giao diện hay nhật ký người dùng.
- Tuân thủ nghiêm ngặt chuẩn Impeccable đã duyệt: không dùng `border-left` dày trang trí hộp cảnh báo, không dùng kicker in hoa trên tiêu đề, không lồng thẻ trong thẻ, kích thước chạm di động `>= 44×44px`, ô nhập di động `>= 16px`, tương phản tối thiểu WCAG AA (`4.5:1`).
- Luôn có đủ trạng thái: loading skeleton, Render Cold-Start (`>4s`), empty state, error recovery (`409`/`429`) và hỏng ảnh presigned.

## R12: Giới hạn tần suất nền (v1.0), Demo an toàn & Ranh giới `CR-01`

- Phiên bản `v1.0` áp dụng middleware rate-limit in-memory cho hạ tầng: Auth `10 req/phút/IP`, tạo Report `5 tin/giờ/user` (tối đa 10 tin `OPEN`/user), upload ảnh `20 ảnh/giờ/user`.
- Chế độ `APP_ENV=demo` hiện banner cảnh báo học thuật và chỉ cho điền nhanh tài khoản Sinh viên (không điền nhanh mật khẩu Moderator công khai).
- Quy tắc nghiệp vụ chống spam Claim (`3 lần/tin/user + cooldown 15 phút -> 429`), hết hạn tin 30 ngày (`expires_at`) và Matching v1.1 thuộc **phạm vi `CR-01`** sau tag `v1.0.0`.
