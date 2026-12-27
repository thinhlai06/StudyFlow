# Đặc tả Giao diện & Trải nghiệm Người dùng (UI/UX Spec — Hệ Thị Giác Ký Gửi Khuôn Viên)

Hệ thị giác **Ký Gửi Khuôn Viên** được thiết kế và kiểm định qua quy trình *Operate* của Impeccable (kiểm thử trực tiếp trình duyệt ở `390×844` và `1280×768` với `0` lỗi console; sản phẩm triển khai được kiểm tra WCAG 2.1 AA bằng Lighthouse Accessibility `>= 90` / `axe-core`).

## 1. Triết lý & Điểm nhấn đặc trưng (*Signature Moves*)

- **Bối cảnh vật lý thực tế:** Sinh viên thao tác một tay ngoài trời sáng ban ngày trên điện thoại (`375px–390px`), Kiểm duyệt viên làm việc tập trung trên laptop (`1280px–1440px`). Do đó sử dụng chế độ **Sáng ban ngày (Daylight Light)** trên nền giấy không tráng ấm (`#F9F8F5`) kết hợp vỏ điều hướng **Postal Indigo (`#172554`)** và nút hành động chính **Spruce Teal (`#0F766E`)**.
- **Ba điểm nhấn nhận diện sản phẩm:**
  1. **Thanh Chuỗi Lưu Giữ Trực Tiếp (`Chain-of-Custody Strip`):**
     - Với `FOUND`: 4 chặng động — Chặng 1 đổi nhãn theo `handoverMode` (`"Tiếp nhận quầy"` khi `DROPPED_AT_DESK` vs `"Người nhặt tạm giữ"` khi `HELD_BY_FINDER`) → `"Đối chiếu"` → `"Chờ trao trả"` → `"Hoàn tất"`.
     - Với `LOST`: thu gọn thành 2 chặng (`"Đang tìm kiếm"` → `"Đã tìm thấy"`).
     - Với trạng thái kết thúc `CLOSED` / `REMOVED`: thay bằng dải trạng thái kết thúc màu `--cf-ink-muted` / `--cf-rust` để không gây hiểu lầm tiến độ đang chạy.
  2. **Thước đo độ khớp chia 10 vạch (`10-Tick Calibrated Meters`):** Trực quan hóa điểm thành phần làm tròn `ROUND_HALF_UP` bậc 10% (`~80%`, `~90%`) cho sinh viên mà không gây hiểu nhầm độ chính xác tuyệt đối hay lộ điểm lẻ chống Oracle Attack.
  3. **Trục so sánh ngang tầm mắt (Matched Comparative Axis):** Cột trái (Hồ sơ gốc + Ghi chú bí mật) và cột phải (Bằng chứng Claim) đặt thẳng hàng ngang trên màn hình `1280px+`, đi kèm Lightbox đối chiếu ảnh song song tràn khung không viền trang trí thừa.

## 2. Kỷ luật Hoàn thiện (Craft Floor — Bắt buộc khi code React/CSS)

- **Tuyệt đối không dùng thanh viền trái dày (`border-left: 4px`)** trên hộp cảnh báo/ghi chú — dùng viền 4 cạnh `1px` sắc nét + nền pha sắc nhẹ + biểu tượng dẫn đầu.
- **Tuyệt đối không dùng dòng kicker/eyebrow in hoa nhỏ** phía trên tiêu đề — dùng tiêu đề trực diện kết hợp badge trạng thái gọn.
- **Không lồng thẻ trong thẻ (nested cards):** Chia các vùng thông tin bên trong panel bằng dải phẳng (`band`) ngăn bởi đường kẻ mảnh `1px` (`--cf-rule`).
- **Trên nền màu, chữ phụ phải pha sắc theo màu nền** (`--cf-teal-ink-2`, `--cf-rust-ink-2`, `--cf-ochre-ink-2`, `--cf-indigo-ink-2`), không dùng chữ xám chung chung.
- **Không lộ tên enum/cột kỹ thuật:** Mọi trạng thái, nhật ký và thông báo lỗi dùng 100% tiếng Việt tự nhiên (bảng ánh xạ đầy đủ ở mục 5).
- **Không dùng emoji:** Toàn bộ biểu tượng lấy từ `lucide-react` (`strokeWidth={1.75}`).

## 3. Kiến trúc Điều hướng theo Vai trò

| Vai trò | Di động (`375px–640px`) | Laptop / Desktop (`>= 1024px`) |
|---|---|---|
| **Guest** | Topbar `54px` (`CampusFind` + `Đăng nhập`); Bottom bar 3 mục (`Bảng tin`, `+ Đăng tin` mở Login giữ `?next=`, `Tài khoản`) | Vỏ Postal Indigo `56px`: Logo + `Bảng tin`, nút `Đăng nhập` & `Đăng ký` |
| **Student (`USER`)** | Topbar `54px` (`CampusFind` + Chuông thông báo); Bottom bar 4 mục `>=44px` (`Bảng tin`, `Gợi ý khớp`, `+ Đăng tin`, `Của tôi`) | Vỏ Postal Indigo `56px`: Logo + `Bảng tin`, `Gợi ý khớp (N)`, `Của tôi`; phải: `+ Đăng tin` (Teal) + Chuông + Menu tài khoản |
| **Moderator** | Topbar `54px` (`CampusFind` + nút nhanh `Tổng quan` + Chuông); Bottom bar 4 mục ưu tiên trực quầy (`Hàng đợi`, `Bàn giao`, `Bảng tin`, `Tổng quan`); trên `<768px` thanh công cụ Bàn kiểm duyệt xếp dọc sạch không đè nút | Vỏ Postal Indigo `56px` + Thanh điều hướng bên trái gọn (`Hàng đợi`, `Tổng quan`, `Bảng tin`; thu gọn biểu tượng khi mở Bàn kiểm duyệt 2 cột `1280px+`) |

Tên trợ năng của nút tài khoản gồm “Tài khoản” và tên người dùng nếu tên đó đang hiển thị. Khi chỉ có biểu tượng, nút giữ tên “Tài khoản”. Chuông có tên “Thông báo” kèm số trên huy hiệu khi có tin chưa đọc. Khi hiện “9+”, mô tả trợ năng cho biết số chính xác. Khi đã đọc hết, bỏ huy hiệu và mô tả số lượng. Trên điện thoại, cả liên kết đến tin báo mất trong phần đối chiếu của kiểm duyệt viên cũng phải có vùng chạm tối thiểu 44 × 44 px.

## 4. Đặc tả Đầy đủ Các Luồng Màn hình

### 4.1. Bảng tin Công khai & Tìm kiếm (`/` — Mobile `375px–390px` & Desktop `1280px`)
- Ô tìm kiếm tiếng Việt không dấu/có dấu có nút xóa `X` truy cập được bằng bàn phím; khi kết quả khớp nằm ở mô tả công khai, hiển thị dòng trích dẫn `"Khớp mô tả: ..."` lấy từ `PublicReportCard.matchSnippet`.
- Thanh lọc gọn: Loại (`Tất cả` / `Báo mất` / `Nhặt được`), Danh mục, Khu vực, khoảng ngày (`dateFrom`–`dateTo`), checkbox `"Hiện cả đồ đã trao trả"` (`includeResolved`), và phân trang rõ số trang/tổng tin.
- Thẻ tin ngang (ảnh trái `84×84px` / `76×76px` di động):
  - Ảnh `FOUND` nhạy cảm hoặc bật che mờ: hiển thị `blur.webp` + lớp phủ HTML/CSS nhẹ (`Shield` + `"Đã che mờ"` hoặc `"Che MSSV"`). **Không nướng chữ vào file ảnh.**
  - Xếp tầng thông tin: Dòng 1 nhãn loại + mã hồ sơ + thời gian ghim góc phải; Dòng 2 tiêu đề (tối đa 2 dòng); Dòng 3 badge `MSSV ***044` (nếu `DOCUMENTS_CARDS`); Dòng 4 khu vực; Dòng 5 danh mục + hình thức giữ (`Gửi tại Quầy CTSV` / `Người nhặt giữ`).
  - Trạng thái `UNDER_VERIFICATION` chỉ hiện nhãn `"Đang xác minh"`, **tuyệt đối không lộ số lượng Claim**.

### 4.2. Form Đăng tin 2 bước (`<45 giây`) & Chỉnh sửa Báo cáo (`/reports/new`, `/reports/:id/edit`)
- Khi bấm `+ Đăng tin`, hiện 2 thẻ lựa chọn rành mạch (`Tôi nhặt được đồ` — Teal vs `Tôi bị mất đồ` — trung tính ấm).
- **Đăng tin `FOUND` (2 bước):**
  - Bước 1: Đặt **1. Danh mục** lên trước **2. Ảnh chụp** (đổi danh mục không làm nhảy cuộn trang; tự động nén `<canvas>` cạnh dài `<= 1280px`, `< 600 KB`); nếu đi từ nút *"Tôi nhặt được món này"* trên tin `LOST`, hiện banner ngữ cảnh gọn cho `hintLostReportId`; `PiiGuardTextarea` cảnh báo nội tuyến chuỗi 8–12 số (phải xóa số trước bước 2 của tin nhặt được, từ khóa không kèm số có thể xác nhận ngoại lệ).
  - Bước 2: Chọn hình thức giữ (`DROPPED_AT_DESK` vs `HELD_BY_FINDER`) + ô `Ghi chú bí mật` có chip gợi ý theo danh mục (bắt buộc khi nhóm nhạy cảm + `HELD_BY_FINDER`).
- **Đăng tin `LOST`:** Chọn danh mục, khu vực (có tùy chọn `"Không nhớ rõ khu vực"` = `null`), thời điểm ước lượng (gợi ý không vượt tương lai 15 phút), tiêu đề & mô tả công khai (`PiiGuardTextarea`), hộp riêng tư **`Ghi chú chứng minh riêng`** (`privateProofNote`, có `NoticeBanner` giải thích sẽ ẩn hoàn toàn khỏi bảng tin công khai để chống kẻ gian đọc trộm), và tải tối đa 3 ảnh.
- **Chỉnh sửa (`/reports/:id/edit`):** Nạp từ `OwnerReportDetail.ownerDetails`. Nếu là tin `FOUND` đã rời `OPEN`, hiển thị `NoticeBanner` vàng giải thích các trường đối chiếu/ảnh/lưu giữ đã khóa (`disabled`, chỉ đọc — `R7`); khi còn `OPEN`, cho phép thêm/xóa ảnh qua `POST/DELETE /reports/{id}/images`.

### 4.3. Gợi ý Khớp Giải thích, Nộp Claim Kín & Trang Cá nhân (`/matches`, `/me`)
- **Gợi ý khớp (`/matches`):** Nếu sinh viên có nhiều tin `LOST` đang mở, hiển thị bộ chọn tin `LOST` ở đầu trang cùng nút `"Tính lại gợi ý"` (`POST /matches/recompute`). Mỗi thẻ gợi ý hiển thị 1 trong 3 phân tầng (`Khớp rất cao`, `Khớp khá cao`, `Có thể trùng khớp`), 2–4 lý do công khai, khối mở rộng **Thước đo 10 vạch (`ROUND_HALF_UP` bậc 10%)**, nút `"Gửi yêu cầu nhận đồ"` và nút `"Không phải đồ của tôi"` (`dismiss`). Khi thiếu ảnh hiển thị chú thích trung thực `70% Văn bản / 30% Ngữ cảnh`.
- **Nộp / Bổ sung Claim (`BlindProofClaimModal`):** Tự gắn `lostReportId` nếu đi từ Gợi ý khớp; chip gợi ý theo danh mục; chỉ báo độ chi tiết thời gian thực; chọn tối đa 2 ảnh tích lũy có thumbnail xóa được. Khi nhận `429` (`CR-01`), hiển thị `NoticeBanner` đỏ nêu rõ đã vượt 3 lần hoặc đếm ngược thời gian chờ từ header `Retry-After`.
- **Trang `Của tôi` (`/me`)** gồm hai tab phân đoạn *Tin đã đăng* và *Yêu cầu nhận đồ*, phân trang riêng. Ghim phiếu nhận đồ ở đầu trang trên cả hai tab. Khi chưa có dữ liệu, dùng nút *Đăng tin mới* hoặc *Tìm trên bảng tin* tương ứng.
  - *Tin tôi đã đăng:* Danh sách từ `/me/reports` kèm nút `Sửa`, `Đóng tin` (và nút `"Tôi đã tìm thấy đồ rồi"` cho `LOST` đang `OPEN`). Khi có tin `FOUND` dạng `HELD_BY_FINDER` ở `AWAITING_HANDOVER` (đọc từ `GET /api/v1/me/finder-handovers`), hiển thị **`FinderHandoverCard`** ngay trong mục đó: tên người được duyệt, hạn 72h, ô nhập mã 6 ký tự, số lượt còn lại (`400`), trạng thái khóa sau 5 lần sai (`423`) hoặc hết hạn 72h (`409`).
  - *Yêu cầu nhận đồ của tôi:* Ghim các **Phiếu nhận đồ (`APPROVED`)** lên đầu trang (dải `--cf-teal-bg` có địa điểm quầy hoặc liên hệ Finder đã mở khóa, mã `K7M 49P` cỡ `28px`, nút `Sao chép mã`, cảnh báo đỏ cấm gửi mã qua Zalo trước khi gặp, trạng thái khóa mã nếu `isHandoverLocked=true`); với `NEED_MORE_INFO` hiện rõ câu hỏi của Moderator + nút `Bổ sung bằng chứng`; với `PENDING`/`NEED_MORE_INFO`/`ON_HOLD` có nút `Rút yêu cầu` kèm hộp thoại xác nhận.

### 4.4. Bàn làm việc Kiểm duyệt viên 2 Cột, Modals & Dashboard (`/moderation/*` — Laptop `1280px+`)
- **Hàng đợi (`/moderation/queue`):** 4 tab loại trừ lẫn nhau (`Chờ duyệt`, `Chờ bổ sung`, `Chờ bàn giao`, `Đã hoàn tất`), nhóm theo món `FOUND`, sắp ưu tiên nhóm nhạy cảm và quá hạn `>24h` / `>72h`.
- **Bàn làm việc 2 cột (`/moderation/reports/:id`):**
  - Thanh tiêu đề case 1 hàng (`← Hàng đợi`, `#FND-0142`, tiêu đề, 1 nhãn trạng thái, nút `Nhật ký kiểm toán (N)` đọc từ `auditLogCount`, nút `Gỡ tin`).
  - **Cột trái (`45%`):** Ảnh gốc chưa làm mờ (`origUrl` 5 phút) + nút mở Lightbox so sánh song song (`Z`) + Hộp Ghi chú bí mật + Thông tin nội bộ (số tủ, người nhặt).
  - **Cột phải (`55%`):** Danh sách Claim cạnh tranh dạng pill tự xuống dòng (chấm xanh ở Claim chưa xem) + `PoachingAlert` đỏ có cấu trúc + tín hiệu xanh nếu `linkedLostCreatedBeforeFound=true` (kèm `linkedLostPrivateProofNote`) + lịch sử Q&A (`qaHistory`) & ảnh chứng minh + chân thao tác ghim đáy:
    - Modal `Phê duyệt`: liệt kê các Claim sẽ sang Tạm giữ và cảnh báo vàng nếu còn Claim cạnh tranh chưa mở xem.
    - Modal `Hỏi thêm bằng chứng` (`request-info`): nhắc cảnh báo vàng **không tiết lộ chi tiết từ Ghi chú bí mật trong câu hỏi** (`>= 10` ký tự).
    - Modal `Từ chối` (`reject`) & Modal `Gỡ tin vi phạm` (`remove`): ô lý do bắt buộc `>= 10` ký tự + xác nhận hành động (nhắc rõ gỡ `FOUND` sẽ hủy các Claim mở và xóa ảnh R2).
    - Khi `Chờ bàn giao`: Chân bàn giao xếp **2 hàng gọn** (Hàng 1: checkbox *"Đã đối chiếu Thẻ SV"* + nút `Thu hồi phê duyệt`; Hàng 2: ô nhập `Mã 6 ký tự` + nút `Xác nhận đã trao trả`) — **không bao giờ hiển thị `handover_code`**. Modal `Thu hồi phê duyệt` mở với ô lý do **trống hoàn toàn** kèm chip mẫu.
    - Dialog `Nhật ký kiểm toán`: nền tối mờ, hiển thị giờ `HH:mm · DD/MM/YYYY`, người thao tác, nhãn hành động tiếng Việt và `targetSummary` (tên Claimant / mã hồ sơ).
- **Dashboard Thống kê (`/moderation/dashboard` — `US-18`):** Dải chỉ số KPI phẳng theo hàng ngang (tỉ lệ trao trả, đang mở, chờ duyệt, chờ bàn giao, quá hạn `>72h` tô màu `--cf-rust` có nút nhảy thẳng sang tab `Chờ bàn giao`), kết hợp 2 khối thanh ngang phân bố theo 8 danh mục và 8 khu vực.

### 4.5. Đăng nhập / Đăng ký, Chi tiết Báo cáo & Trung tâm Thông báo (`/login`, `/register`, `/reports/:id`, `NotificationPopover`)
- **Đăng nhập / Đăng ký (`/login`, `/register`):** Hỗ trợ `?next=` kèm banner giải thích ngắn khi Guest bị chuyển hướng; khi `GET /health` trả `demoMode: true`, hiển thị `NoticeBanner` cảnh báo môi trường demo học thuật và nút điền nhanh **chỉ cho tài khoản Sinh viên** (tuyệt đối không điền sẵn mật khẩu Moderator); xử lý rõ lỗi `401`, `409`, `429`.
- **Chi tiết Báo cáo (`/reports/:id`):** Hiển thị `ChainOfCustodyStrip`, thư viện ảnh (chủ tin `FOUND` đang che mờ có nút bật/tắt `Xem ảnh gốc của tôi` gọi `variant=orig`), banner trấn an màu Indigo khi `FOUND` ở `UNDER_VERIFICATION` (*"Món đồ đang có yêu cầu xác minh; bạn vẫn có thể gửi hồ sơ nếu là chủ sở hữu thực sự"*), nút `"Tôi nhặt được món này"` trên tin `LOST` (mở form `FOUND` gắn sẵn `hintLostReportId`), và thanh hành động `Sửa` / `Đóng tin` / `"Đã tìm thấy đồ"` cho chính chủ tin.
- **Trung tâm Thông báo (`NotificationPopover`):** Nút chuông trên Topbar kèm chấm đếm chưa đọc (`1..9`, `9+`); desktop mở dropdown phẳng `360px`, mobile `375px–390px` mở sheet rộng toàn màn hình; hiển thị biểu tượng Lucide theo loại thông báo, nút `"Đánh dấu đã đọc tất cả"`, bấm 1 mục đánh dấu đọc rồi điều hướng `targetUrl`; polling mỗi `60 giây` **chỉ khi tab đang hiển thị (`document.visibilityState === 'visible'`)**.

## 5. Bảng Ánh xạ Nhãn Tiếng Việt Chuẩn (Cấm lộ Enum kỹ thuật)

### 5.1. Trạng thái Báo cáo (`ReportStatus`) & Yêu cầu nhận đồ (`ClaimStatus`)

| Giá trị kỹ thuật | Nhãn hiển thị UI | Ngữ nghĩa màu token |
|---|---|---|
| `OPEN` | Đang mở *(ẩn trên thẻ feed để đỡ rối)* | `--cf-teal` |
| `UNDER_VERIFICATION` | Đang xác minh | `--cf-indigo-ink` |
| `AWAITING_HANDOVER` | Chờ bàn giao | `--cf-ochre` |
| `RESOLVED` | Đã trao trả (`FOUND`) / Đã tìm thấy (`LOST`) | `--cf-teal` |
| `CLOSED` | Đã đóng | `--cf-ink-muted` |
| `REMOVED` | Đã gỡ bỏ | `--cf-rust` |
| `PENDING` | Chờ duyệt | `--cf-indigo-ink` |
| `NEED_MORE_INFO` | Chờ bổ sung bằng chứng | `--cf-ochre` |
| `ON_HOLD` | Tạm giữ *(đợi hoàn tất bàn giao)* | `--cf-ink-muted` |
| `APPROVED` | Đã phê duyệt — Chờ nhận đồ | `--cf-teal` |
| `HANDED_OVER` | Đã trao trả thành công | `--cf-teal` |
| `REJECTED` | Không được duyệt | `--cf-rust` |
| `REVOKED` | Đã thu hồi phê duyệt | `--cf-rust` |
| `WITHDRAWN` | Đã rút yêu cầu | `--cf-ink-muted` |
| `AUTO_CLOSED` | Đóng tự động *(đã trao chủ sở hữu)* | `--cf-ink-muted` |
| `CANCELLED` | Đã hủy *(tin báo đã bị gỡ)* | `--cf-ink-muted` |

### 5.2. Hành động Nhật ký (`AuditAction`), Vai trò (`UserRole`), Hình thức bàn giao, Phân tầng Khớp & Tab Kiểm duyệt

| Nhóm enum | Giá trị kỹ thuật | Nhãn hiển thị UI tiếng Việt |
|---|---|---|
| `AuditAction` | `APPROVE_CLAIM` | Phê duyệt yêu cầu nhận đồ |
| `AuditAction` | `REQUEST_MORE_INFO` | Yêu cầu bổ sung bằng chứng |
| `AuditAction` | `REJECT_CLAIM` | Từ chối yêu cầu nhận đồ |
| `AuditAction` | `REVOKE_APPROVAL` | Thu hồi phê duyệt |
| `AuditAction` | `CONFIRM_HANDOVER` | Xác nhận bàn giao hoàn tất |
| `AuditAction` | `REMOVE_REPORT` | Gỡ báo cáo vi phạm |
| `AuditAction` *(CR-01)* | `EXPIRE_REPORTS_CRON` | Hệ thống tự đóng tin quá hạn 30 ngày |
| `UserRole` / `AuditActorRole` | `USER` / `MODERATOR` / `SYSTEM` | Sinh viên/Cán bộ · Kiểm duyệt viên · Hệ thống |
| `HandoverMode` | `DROPPED_AT_DESK` / `HELD_BY_FINDER` | Gửi tại Quầy CTSV · Người nhặt tạm giữ |
| `MatchConfidenceTier` | `HIGH` / `MEDIUM` / `POSSIBLE` | Khớp rất cao · Khớp khá cao · Có thể trùng khớp |
| `ModerationQueueTab` | `PENDING_REVIEW` / `NEED_MORE_INFO` / `AWAITING_HANDOVER` / `COMPLETED` | Chờ duyệt · Chờ bổ sung · Chờ bàn giao · Đã hoàn tất |

## 6. Bảy Trạng thái Hệ thống Bắt buộc

1. **Loading (`0–4s`):** Skeleton đúng chiều cao thẻ thật để chống giật bố cục (CLS = 0).
2. **Render Cold-Start (`>4s`):** Banner vàng đất lịch sự kèm spinner xoay và nút `"Thử lại"` giải thích máy chủ miễn phí đang khởi động lại trong 15–30 giây.
3. **Trống / Không có kết quả lọc:** Giải thích rõ + nút `Xóa bộ lọc` và nút `Đăng tin báo mất`.
4. **Chưa có gợi ý khớp:** Thông báo nhẹ hệ thống sẽ gửi thông báo ngay khi có tin phù hợp.
5. **Lỗi/Hết hạn Presigned URL ảnh:** Tự thử làm mới 1 lần; nếu vẫn lỗi hiện khung trung tính `ImageOff` + nút `Tải lại`.
6. **Xung đột đồng thời (`409 Conflict`):** Banner đỏ đầu Bàn kiểm duyệt thông báo có Kiểm duyệt viên khác vừa cập nhật kèm nút `Tải lại trạng thái`.
7. **Giới hạn tần suất (`429 Too Many Requests`):** Hiện thông báo thời gian chờ cụ thể (từ header `Retry-After`) bằng tiếng Việt.
