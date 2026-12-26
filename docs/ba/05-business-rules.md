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

- Hệ thống có đúng 2 vai trò trong v1.0: `USER` (Sinh viên/Cán bộ) và `MODERATOR` (seed qua `python -m app.seed` từ biến môi trường `SEED_MODERATOR_*`).
- Mật khẩu tối thiểu **8 ký tự**, băm bằng **Argon2id** cấu hình tiết kiệm RAM chuẩn OWASP (`memory_cost=19456`, `time_cost=2`, `parallelism=1`), chạy sau `BoundedSemaphore(2)` toàn cục. Nếu biến môi trường `ALLOWED_EMAIL_DOMAINS` được cấu hình (khác rỗng), đăng ký chỉ chấp nhận email thuộc các tên miền trong danh sách đó.
- Access Token JWT hạn **15 phút** (`HttpOnly`, `SameSite=Lax`, `Path=/api`, `Secure=True` khi chạy HTTPS / `APP_ENV != local`); Refresh Token xoay vòng hạn **7 ngày** (`HttpOnly`, `SameSite=Lax`, `Path=/api/v1/auth`, `Secure=True` khi HTTPS, lưu SHA-256 hash trong `refresh_tokens` kèm `family_id`); `csrf_token` (`HttpOnly=False`, `Path=/`) đối chiếu bằng `hmac.compare_digest` với header `X-CSRF-Token` trên mọi thao tác ghi đã đăng nhập (kết hợp kiểm tra `Origin`/`Referer` cho phép).
- **Chống đá đăng xuất đa tab:** Khi xoay vòng Refresh Token (`POST /api/v1/auth/refresh` xác thực bằng `refresh_token` cookie + `X-CSRF-Token`, không đòi hỏi `access_token` còn hạn), khóa dòng bằng `SELECT ... FOR UPDATE`; nếu token cũ bị gửi lại trong **cửa sổ ân hạn 10 giây** (`revoked_at` cách hiện tại `<= 10s`), không thu hồi family mà trả `200 OK` cấp lại `access_token` mới giữ nguyên token thay thế; nếu gửi lại sau `> 10 giây`, thu hồi toàn bộ `family_id` và trả `401`.
- Không bao giờ tin `user_id` hoặc `role` từ client; danh tính chỉ đọc qua port `ICurrentUser`.
- **Kiểm thử bắt buộc:** Unit test Argon2id/JWT/độ dài mật khẩu/`ALLOWED_EMAIL_DOMAINS`; Integration test RBAC (`401`/`403`), CSRF fail (`403`), `Secure` flag, và xoay vòng token đa tab (trong 10s vs sau 10s).

## R2: Bảo vệ riêng tư theo tầng (Tiered Blind-Proofing) & R2 Private

- Bucket Cloudflare R2 `campusfind` bắt buộc ở chế độ **Private hoàn toàn (tắt `r2.dev`)**.
- Mọi ảnh tải lên bị giới hạn `<= 5 MB` (client nén `<canvas>` cạnh dài `<= 1280px`, `< 600 KB`), tối đa 3 ảnh/báo cáo và 2 ảnh tích lũy/Claim, kiểm tra magic bytes (`JPEG`, `PNG`, `WEBP`), xóa sạch metadata EXIF/GPS và nén về `WebP` (cạnh dài `<= 1280px`).
- **Chính sách che mờ ảnh `FOUND`:**
  - 3 danh mục nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`): **bắt buộc** `blur_public_photo = true` (server cưỡng chế `true`, bỏ qua nỗ lực gửi `false`).
  - 5 danh mục còn lại (`KEYS`, `BAGS_BACKPACKS`, `BOOKS_STATIONERY`, `CLOTHING_ACCESSORIES`, `OTHER`): mặc định `true`, người nhặt được phép tắt (`blur_public_photo = false`).
  - Ảnh mờ `blur.webp` tạo bằng cách thu nhỏ xuống tối đa **`400px`** rồi áp `GaussianBlur(radius=28)` (phá hủy chi tiết tần số cao, không thể đảo ngược); **tuyệt đối không nướng chữ vào ảnh mờ**.
- **Yêu cầu `secret_verification_note` trên `FOUND`:** Bắt buộc (`>= 10` ký tự) khi danh mục thuộc 3 nhóm nhạy cảm VÀ `handover_mode == HELD_BY_FINDER`; tùy chọn khi `DROPPED_AT_DESK` (vì người nhặt có thể đã gửi ngay cho quầy mà không mở kiểm tra).
- **Chính sách Thẻ Sinh viên / Giấy tờ (`DOCUMENTS_CARDS`):** Bắt buộc **che mã sinh viên / số CCCD** trên bảng tin công khai (ví dụ `***044`). Backend kiểm định cứng trên `masked_identifier` (khi khác rỗng phải khớp mẫu `^\*{2,}[0-9A-Za-z]{2,4}$` và cấm chứa chuỗi `>= 5` chữ số liên tiếp, trả `422` nếu vi phạm); giao diện đồng thời cảnh báo tức thì nếu phát hiện chuỗi 8–12 số (MSSV/CCCD/SĐT) trong `title` hoặc `public_description`. Tên chủ thẻ có thể giữ công khai để sinh viên nhận diện ngay; ảnh gốc `orig.webp` và full MSSV/ngày sinh luôn ẩn cho Kiểm duyệt viên đối chiếu.
- **Kiểm soát Presigned URL:**
  - Ảnh `LOST` và `FOUND` khi `blur_public_photo = true` gọi `variant=public`: cấp Presigned GET 15 phút (`public, max-age=600`) trỏ đến ảnh công khai / `blur.webp`.
  - `FOUND` thuộc 5 danh mục không nhạy cảm khi người nhặt chủ động đặt `blur_public_photo = false`: gọi `variant=public` cấp Presigned GET 15 phút trỏ đến ảnh đã xóa EXIF không làm mờ (`orig.webp`).
  - Gọi `variant=orig` trên `FOUND` đang `blur_public_photo = true`: **CHỈ** cấp Presigned GET 5 phút (`Cache-Control: private, no-store`) cho `found_report.reporter_id` và `MODERATOR` (Guest nhận `401`, User khác và Claimant kể cả `APPROVED` nhận `403`).
  - Ảnh bằng chứng Claim (`GET /claims/{claimId}/evidence/{imageId}/url`): **CHỈ** cấp Presigned GET 5 phút (`private, no-store`) cho `claim.claimant_id` và `MODERATOR` (Finder nhận `403`).
- **Ẩn thông tin liên hệ & tủ lưu trữ:** Không bao giờ trả email/SĐT người đăng trên bảng tin công khai (cả `LOST` lẫn `FOUND`). Với `DROPPED_AT_DESK`, feed công khai chỉ hiện khu vực chung; sau duyệt chỉ mở tên quầy và giờ trực cho Claimant (số tủ/ngăn nội bộ `desk_locker_detail` chỉ Kiểm duyệt viên và chủ tin thấy). Với `HELD_BY_FINDER`, `finder_contact_info` chỉ mở một chiều cho Claimant sau khi Claim `APPROVED`.
- **Kiểm thử bắt buộc:** Integration test chứng minh Guest (`401`), User khác (`403`) và Claimant `APPROVED` (`403`) bị chặn với `orig.webp` của `FOUND` đang che mờ; Finder nhận `403` với ảnh Claim; `masked_identifier` từ chối chuỗi số chưa che (`422`); kiểm tra DTO công khai không chứa trường bí mật.

## R3: Chống rò rỉ dữ liệu bí mật & Oracle Attack trong Matching

- `secret_verification_note` (của `FOUND`) và `private_proof_note` (của `LOST`) **tuyệt đối không được đưa vào bảng tin công khai, tìm kiếm công khai (`GET /api/v1/reports?q=`), `search_text_ascii`, corpus Text Matching hay `match_reasons`** trả về cho sinh viên.
- Sinh viên chỉ nhận **3 phân tầng tin cậy liên tục không khe hở**: **`HIGH` (`>= 0.80`)**, **`MEDIUM` (`[0.65, 0.80)`)**, **`POSSIBLE` (`[0.55, 0.65)`)** cùng điểm thành phần làm tròn theo quy tắc tất định **`ROUND_HALF_UP` đến bậc `0.1` (10%)** và lý do từ dữ liệu công khai. Điểm thực chi tiết (`0.86`, `S_text`, `S_image`, `S_context`) chỉ cấp cho `MODERATOR` và script đánh giá ngoại tuyến.
- Khi có tin `LOST` công khai khớp cao do người khác đăng trước đó nhưng Claimant không phải chủ tin `LOST` ấy, hệ thống hiển thị **Cảnh báo chống nhận vơ (`poachingAlert`)** trên bàn làm việc của Kiểm duyệt viên.
- **Kiểm thử bắt buộc:** Unit test khẳng định thay đổi `secret_verification_note` không làm đổi điểm `S_total` và test biên `0.649/0.65/0.799/0.80` + `ROUND_HALF_UP(0.65) == 0.7`; Integration test tìm kiếm công khai không khớp ghi chú bí mật và so sánh DTO `USER` vs `MODERATOR`.

## R4: Thời gian UTC & Múi giờ Việt Nam

- Mọi cột thời gian lưu PostgreSQL kiểu `TIMESTAMPTZ` (UTC ISO 8601 hậu tố `Z`). Giao diện nhập và hiển thị theo múi giờ `Asia/Ho_Chi_Minh` (`UTC+7`); tham số lọc `dateFrom`/`dateTo` dạng `YYYY-MM-DD` được đổi sang biên `00:00:00+07:00` đến `23:59:59.999+07:00` rồi quy về UTC trước khi truy vấn `occurred_at`.
- Mọi logic kiểm tra hạn 72h, độ trễ thời gian Matching `C_time` và hết hạn 30 ngày phải đọc giờ qua port `IClock`, không gọi `datetime.now()` trực tiếp trong Domain/Application.
- `occurred_at` của báo cáo phải nằm trong khoảng **`[now_utc - 365 ngày, now_utc + 15 phút]`** (trả `422` nếu ngoài biên).
- **Kiểm thử bắt buộc:** Unit test `C_time` qua ranh giới ngày `UTC` vs `ICT (UTC+7)`, kiểm tra biên `occurred_at` và `handover_expires_at` mốc đúng 72 giờ.

## R5: Toàn vẹn FSM, Thứ tự khóa chuẩn & Chỉ mục duy nhất

- Cấm tự gửi Claim lên tin `FOUND` do chính mình đăng (`claimant_id != found_report.reporter_id`), cấm gửi Claim lên tin `LOST`, chỉ chấp nhận Claim mới khi `FOUND.status IN ('OPEN', 'UNDER_VERIFICATION')`, và cấm gắn `lost_report_id` không thuộc `claimant_id` hoặc không ở trạng thái `OPEN`.
- **Chỉ mục duy nhất dưới PostgreSQL (đảm bảo AG4 tuyệt đối):**
  - `uq_claims_one_approved_per_report`: tối đa 1 Claim có `status IN ('APPROVED', 'HANDED_OVER')` trên mỗi `found_report_id`.
  - `uq_claims_one_open_per_user_report`: tối đa 1 Claim đang hoạt động (`PENDING`, `NEED_MORE_INFO`, `ON_HOLD`, `APPROVED`) trên mỗi cặp `(found_report_id, claimant_id)`.
- **Thứ tự khóa chống Deadlock:** Mọi Use Case thay đổi trạng thái báo cáo hoặc Claim (`submit`, `supplement`, `withdraw`, `close`, `request-info`, `approve`, `reject`, `revoke`, `confirm-handover`, `remove`, `expire-reports`) phải khóa dòng `reports` (`SELECT ... FOR UPDATE`, sắp `ORDER BY id ASC` khi khóa nhiều báo cáo — bao gồm `FOUND`, `LOST` và mọi `other_found_ids` có Claim anh em cần tự rút trong `confirm-handover`) **TRƯỚC** khi khóa bảng `claims`.
- **Kiểm thử bắt buộc:** Integration test chạy 2 luồng `approve` song song trên 2 Claim khác nhau của cùng 1 `FOUND` (`1 × 200`, `1 × 409 Conflict`) và race giữa `close` với `submit_claim`.

## R6: Mã bàn giao 2 bên (`handover_code`) & Chống dò mã

- Sinh ngẫu nhiên mật mã học (`secrets.choice`) gồm **6 ký tự** thuộc bảng **31 ký tự Crockford không nhầm lẫn** (`ABCDEFGHJKMNPQRSTUVWXYZ23456789`, loại bỏ `0, 1, I, L, O`, mẫu `^[A-HJ-KM-NP-Z2-9]{6}$`, tổng `31^6 ≈ 887,5 triệu` tổ hợp).
- Trước khi đối chiếu bằng `hmac.compare_digest`, backend chuẩn hóa mã đầu vào bằng cách xóa khoảng trắng/dấu gạch ngang và chuyển chữ hoa (`"k7m 49p"` → `"K7M49P"`).
- Hiệu lực **72 giờ** (`handover_expires_at`). Khóa xác nhận sau **5 lần nhập sai** (`handover_attempts >= 5`). **Bắt buộc `uow.commit()` số lần sai `handover_attempts += 1` trước khi trả lỗi `400` (sai mã, kèm `remainingAttempts`) hoặc `423 Locked` (khóa sau lần sai thứ 5)** — không để UoW rollback làm mất bộ đếm chống brute-force! Khi quá hạn 72h trả `409 Conflict` (`HANDOVER_EXPIRED`). Để khôi phục sau `423` hoặc quá hạn 72h, Kiểm duyệt viên phải `REVOKE_APPROVAL` và rà soát lại.
- **Quy tắc hiển thị một phía:** `handover_code` **CHỈ** được trả trong DTO của `claim.claimant_id` khi `claim.status == 'APPROVED'`. Tuyệt đối không trả cho Finder (kể cả trên `/me/finder-handovers`) hay Moderator.
- **Quyền nhập mã xác nhận (`confirm-handover`):**
  - `DROPPED_AT_DESK`: chỉ `MODERATOR` (bắt buộc `verifiedStudentId = true`).
  - `HELD_BY_FINDER`: `found_report.reporter_id` (Finder) hoặc `MODERATOR`.
  - Claimant gọi trực tiếp nhận `403 Forbidden`.
  - Response trả về `ConfirmHandoverResponse` tối giản, tuyệt đối không trả `proofText`/`evidencePhotos` cho Finder.
- Khi xác nhận hợp lệ: Claim → `HANDED_OVER`, mọi Claim `ON_HOLD` cùng món → `AUTO_CLOSED`, `FOUND` → `RESOLVED` (`resolved_at = now_utc`); nếu có `lost_report_id` đang `OPEN` → `RESOLVED` (`resolved_at = now_utc`) và tự rút (`WITHDRAWN`) các Claim đang ở `PENDING`/`NEED_MORE_INFO`/`ON_HOLD` khác cùng `lost_report_id` (đồng thời đưa các `FOUND` tương ứng về `OPEN` nếu không còn Claim hoạt động nào).
- **Kiểm thử bắt buộc:** Integration test commit số lần sai & khóa `423` sau 5 lần, chuẩn hóa khoảng trắng `"K7M 49P"`, Claimant gọi bị `403`, Finder/Moderator không thấy `handover_code`, Finder không thấy `proofText` trong response `confirm-handover`, và đóng đồng bộ `FOUND` + `LOST` + Claim anh em.

## R7: Khóa bất biến báo cáo & Thu hồi duyệt không hủy bằng chứng (`ON_HOLD`)

- Khi báo cáo `FOUND` rời trạng thái `OPEN` (`UNDER_VERIFICATION`, `AWAITING_HANDOVER`, `RESOLVED`, `CLOSED`, `REMOVED`), cấm sửa mọi trường ảnh hưởng đối chiếu hoặc lưu giữ (`secret_verification_note`, `blur_public_photo`, `images`, `category_code`, `handover_mode`, `desk_name`, `desk_locker_detail`, `finder_contact_info`, `preferred_meetup_note`) và cấm người nhặt tự đóng (`CLOSED` → `409 Conflict`). Báo cáo `LOST` khi đã rời `OPEN` (`RESOLVED`, `CLOSED`, `REMOVED`) cũng khóa hoàn toàn thao tác `PATCH`/thêm xóa ảnh (`409`).
- Khi Kiểm duyệt viên duyệt Claim A, mọi Claim đang ở `PENDING` hoặc `NEED_MORE_INFO` trên cùng `FOUND` chuyển sang **`ON_HOLD`** và lưu lại trạng thái trước đó vào cột **`pre_hold_status`**.
- Khi Kiểm duyệt viên gọi `REVOKE_APPROVAL` (bắt buộc nhập lý do `>= 10` ký tự): Claim A → `REVOKED` (`handover_code = NULL`), mọi Claim `ON_HOLD` được **khôi phục về đúng `pre_hold_status`** (`PENDING` hoặc `NEED_MORE_INFO`), báo cáo `FOUND` quay về `UNDER_VERIFICATION` (nếu còn Claim mở) hoặc `OPEN` (nếu không còn); gửi thông báo cho Claimant và cho Finder (nếu `HELD_BY_FINDER`).
- Khi Kiểm duyệt viên gỡ tin `REMOVED` (ví dụ tin giả, lộ PII hoặc người nhặt bỏ trốn): nếu là `FOUND`, mọi Claim mở chuyển sang **`CANCELLED`** (trung tính, không tính lỗi cho Claimant); nếu là `LOST`, gỡ liên kết `claims.lost_report_id = NULL` trên các Claim đang tham chiếu (không hủy Claim hợp lệ).
- **Kiểm thử bắt buộc:** Unit + Integration test đủ chuỗi `Approve → ON_HOLD → Revoke → Restore exact pre_hold_status`, khóa `PATCH`/`POST images`/`DELETE images` sau khi `FOUND != OPEN`, và `Remove FOUND -> CANCELLED` / `Remove LOST -> unlink`.

## R8: Chuẩn hóa tiếng Việt, Trọng số động & Giao thức Đánh giá Không Rò Rỉ

- Tiền xử lý văn bản (cài đặt dùng chung tại `platform/domain/text_norm.py`): Unicode NFC → chữ thường → **đổi tường minh `đ -> d` trước khi tách dấu NFD** → loại stop-words báo mất/nhặt → chuẩn hóa từ đồng nghĩa khuôn viên → tính **`S_text = max(sim(accented), 0.95 * sim(ascii))`** trên Word (1,2)-gram + Char 3-gram (tối đa 2.000 term, `title` trọng số ×2).
- Đặc trưng ảnh production (`lightweight`, 0 OpenCV): **`S_image = 0.55 * CenterHSV + 0.35 * EdgeOrientation32 + 0.10 * CalibratedPHash`**, trong đó `CenterHSV` dùng histogram HSV `8×4×4 = 128` bin trên vùng trung tâm 60% so bằng Histogram Intersection, `EdgeOrientation32` là vector 32 chiều Sobel cosine similarity, và `CalibratedPHash = max(0.0, (1 - hamming/64 - 0.55) / 0.45)`. Ghép nhiều ảnh bằng `0.75 * max_pair + 0.25 * mean_top2` (khi chỉ có 1 cặp ảnh `n_pairs == 1`, `mean_top2 = max_pair`).
- Ngữ cảnh: đặt **`Δ = (found.occurred_at - lost.occurred_at)` tính theo ngày** (số thực dương nếu nhặt sau khi mất). `S_context = 0.45 * C_cat(8x8 affinity) + 0.30 * C_loc(8-zone graph, NULL=0.50) + 0.25 * C_time(Δ>=0: exp(-Δ/7); -14<=Δ<0: 0.65*exp(Δ/3))`. Lọc bỏ cặp `Δ < -14 ngày` và cặp cùng `reporter_id`; tối đa 200 ứng viên gần nhất trong cửa sổ `±60 ngày`.
- **Dynamic Weighting & Low-Text Gate:** Có ảnh 2 phía `0.50 Text + 0.25 Image + 0.25 Context`; thiếu ảnh ít nhất 1 phía `0.70 Text + 0.30 Context`. Nếu `S_text < 0.15` và (thiếu ảnh hoặc `S_image < 0.40`) → đóng trần `S_total <= 0.45`. Ngưỡng v1.0 cố định trước khi đánh giá: **`MATCH_THRESHOLD = 0.55`**.
- Bộ **36 cặp v1.0** giữ nguyên (frozen), chụp ảnh thật **khác phông nền cho Positive** và **cùng phông nền cho Hard-Negative**. `CR-01` tạo độc lập **12 cặp unseen holdout** sau mốc tag `v1.0.0` để chứng minh khái quát hóa không overfitting.
- **Kiểm thử bắt buộc:** Unit test `đ/d`, dấu `Δ = found - lost`, `CalibratedPHash`, `n_pairs == 1`, Low-Text Gate, Dynamic Weighting và chạy tái lập `python -m evaluation.evaluate_matching`.

## R9: Đồng bộ Cloudflare R2 & Chính sách Xóa dữ liệu PII

- Upload ảnh lên R2 luôn thực hiện **bên ngoài** giao dịch DB; nếu commit DB thất bại, thực hiện best-effort xóa các key vừa upload.
- Xóa ảnh (`DELETE /reports/{id}/images/{imgId}`), gỡ tin `REMOVED` hoặc dọn lưu trữ PII (`RESOLVED + 30 ngày` và `CLOSED + 30 ngày` ở `CR-01`) phải ghi toàn bộ R2 key của cả **`report_images`** lẫn **`claim_evidence_images`** vào bảng `storage_cleanup_queue` trong cùng giao dịch DB (kèm `reason` và đánh dấu `media_purged_at` để đảm bảo idempotent), thử xóa ngay sau commit và quét lại qua cron hằng ngày.
- **Kiểm thử bắt buộc:** Integration test mô phỏng lỗi R2 khi xóa tin đảm bảo hàng đợi `storage_cleanup_queue` giữ lại key cần dọn và tăng `retry_count`.

## R10: Kỷ luật 512 MB RAM, Luồng đồng bộ & Độ bền kết nối Neon

- Tuyệt đối không ghi tệp bền vững xuống đĩa Render (đĩa ephemeral; lưu trữ ảnh dùng R2 ở production và `LocalDiskStorage` chỉ ở local/CI).
- Không cài `torch`, `tensorflow`, `opencv-python-headless`, `scikit-learn`, `scipy` vào container production.
- **Ngân sách bộ nhớ thống nhất (trần cứng 512 MB):** nền kỳ vọng `~170–190 MB RSS`, trần ổn định DoD `<= 220 MB RSS`, ngưỡng cảnh báo sớm `> 300 MB`, đỉnh tối đa `< 350 MB`.
- Backend dùng **sync SQLAlchemy 2.0** + endpoint `def` thường + giới hạn AnyIO threadpool = `8`; đặt `OPENBLAS_NUM_THREADS=1`, `OMP_NUM_THREADS=1`, `MALLOC_ARENA_MAX=2`; `Image.MAX_IMAGE_PIXELS = 25_000_000`; `Semaphore(2)` cho xử lý ảnh.
- Engine Neon tự chuẩn hóa `postgresql://` → `postgresql+psycopg://`, bật `pool_pre_ping=True`, `pool_recycle=240`, `pool_size=5`, `max_overflow=5`, `prepare_threshold=None`.
- Tách `/health` (liveness không truy vấn DB, có kèm `demoMode`) và `/health/ready` (kiểm tra DB + R2).
- **Kiểm thử bắt buộc:** Smoke test `docker run --memory=512m` ở Sprint 1.

## R11: Chuẩn giao diện Ký Gửi Khuôn Viên & Ngôn ngữ tiếng Việt

- Không dùng emoji trong toàn bộ UI và tài liệu; chỉ dùng **Lucide Icons** thống nhất độ dày nét (`1.75px`).
- Không lộ tên enum/cột kỹ thuật (`ON_HOLD`, `REVOKED`, `pre_hold_status`, `APPROVE_CLAIM`, `SELECT FOR UPDATE`) trong văn bản giao diện hay nhật ký người dùng.
- Tuân thủ nghiêm ngặt chuẩn Impeccable đã duyệt: không dùng `border-left` dày trang trí hộp cảnh báo, không dùng kicker in hoa trên tiêu đề, không lồng thẻ trong thẻ, kích thước chạm di động `>= 44×44px`, ô nhập di động `>= 16px`, tương phản tối thiểu WCAG AA (`4.5:1`).
- Luôn có đủ trạng thái: loading skeleton, Render Cold-Start (`>4s`), empty state, error recovery (`409`/`423`/`429`) và hỏng ảnh presigned.

## R12: Giới hạn tần suất nền (v1.0), Demo an toàn & Ranh giới `CR-01`

- Phiên bản `v1.0` áp dụng middleware rate-limit in-memory sliding-window cho hạ tầng:
  - Auth: `10 req/phút/IP` trên `POST /api/v1/auth/login` và `POST /api/v1/auth/register` (không áp lên `/auth/refresh` để tránh chặn đa tab).
  - Tạo báo cáo: `5 tin/giờ/user` (tối đa 10 tin `OPEN`/user).
  - Upload ảnh: `20 ảnh/giờ/user` tính tổng số tệp ảnh tải lên qua `POST /api/v1/reports`, `POST /api/v1/reports/{id}/images`, `POST /api/v1/reports/{id}/claims` và `POST /api/v1/claims/{id}/supplement`.
  - Tính lại gợi ý khớp (`POST /api/v1/reports/{id}/matches/recompute`): `5 req/phút/user`.
  - *(Ghi chú kiến trúc: bộ đếm in-memory v1.0 tự reset khi container Render Free ngủ/khởi động lại; đây là đánh đổi có chủ đích cho gói Free 1 container, vì vậy quy tắc nghiệp vụ chống spam Claim ở `CR-01` truy vấn trực tiếp lịch sử bảng `claims` dưới PostgreSQL.)*
- Chế độ `APP_ENV=demo` (đọc runtime qua `GET /health` -> `demoMode: true`) hiện banner cảnh báo học thuật và chỉ cho điền nhanh tài khoản Sinh viên (không điền nhanh mật khẩu Moderator công khai).
- Quy tắc nghiệp vụ chống spam Claim (`3 lần/tin/user + cooldown 15 phút -> 429` có `Retry-After`), hết hạn tin 30 ngày (`expires_at` + `media_purged_at` + `REPORT_EXPIRED`) và Matching v1.1 thuộc **phạm vi `CR-01`** sau tag `v1.0.0`.
