# Đặc tả Giao diện & Trải nghiệm Người dùng (UI/UX Spec — Hệ Thị Giác Ký Gửi Khuôn Viên)

Hệ thị giác **Ký Gửi Khuôn Viên** được chọn và kiểm định qua quy trình thiết kế *Operate* của Impeccable (`impeccable detect --json` = `0` cảnh báo, kiểm thử trực tiếp trình duyệt ở `390×844` và `1280×768` với `0` lỗi console).

## 1. Triết lý & Điểm nhấn đặc trưng (*Signature Moves*)

- **Bối cảnh vật lý thực tế:** Sinh viên thao tác một tay ngoài trời sáng ban ngày trên điện thoại (`375px–390px`), Kiểm duyệt viên làm việc tập trung trên laptop (`1280px–1440px`). Do đó sử dụng chế độ **Sáng ban ngày (Daylight Light)** trên nền giấy không tráng ấm (`#F9F8F5`) kết hợp vỏ điều hướng **Postal Indigo (`#172554`)** và nút hành động chính **Spruce Teal (`#0F766E`)**.
- **Ba điểm nhấn nhận diện sản phẩm:**
  1. **Thanh Chuỗi Lưu Giữ Trực Tiếp (`Chain-of-Custody Strip`):** Thanh 4 chặng (`Tiếp nhận quầy → Đối chiếu → Chờ trao trả → Hoàn tất`) hiển thị ngay dưới vỏ điều hướng trên các màn hình hồ sơ, Claim và Bàn kiểm duyệt.
  2. **Thước đo độ khớp chia 10 vạch (`10-Tick Calibrated Meters`):** Trực quan hóa điểm thành phần làm tròn bậc 10% (`~80%`, `~90%`) cho sinh viên mà không gây hiểu nhầm độ chính xác tuyệt đối hay lộ điểm lẻ chống Oracle Attack.
  3. **Trục so sánh ngang tầm mắt (Matched Comparative Axis):** Cột trái (Hồ sơ gốc + Ghi chú bí mật) và cột phải (Bằng chứng Claim) đặt thẳng hàng ngang trên màn hình `1280px+`, đi kèm Lightbox đối chiếu ảnh song song tràn khung không viền trang trí thừa.

## 2. Kỷ luật Hoàn thiện (Craft Floor — Bắt buộc khi code React/CSS)

- **Tuyệt đối không dùng thanh viền trái dày (`border-left: 4px`)** trên hộp cảnh báo/ghi chú — dùng viền 4 cạnh `1px` sắc nét + nền pha sắc nhẹ + biểu tượng dẫn đầu.
- **Tuyệt đối không dùng dòng kicker/eyebrow in hoa nhỏ** phía trên tiêu đề — dùng tiêu đề trực diện kết hợp badge trạng thái gọn.
- **Không lồng thẻ trong thẻ (nested cards):** Chia các vùng thông tin bên trong panel bằng dải phẳng (`band`) ngăn bởi đường kẻ mảnh `1px` (`--cf-rule`).
- **Trên nền màu, chữ phụ phải pha sắc theo màu nền** (ví dụ `--cf-teal-ink-2` trên nền `--cf-teal-bg`), không dùng chữ xám chung chung.
- **Không lộ tên enum/cột kỹ thuật:** Mọi trạng thái, nhật ký và thông báo lỗi dùng 100% tiếng Việt tự nhiên (bảng ánh xạ ở mục 5).
- **Không dùng emoji:** Toàn bộ biểu tượng lấy từ `lucide-react` (`strokeWidth={1.75}`).

## 3. Kiến trúc Điều hướng theo Vai trò

| Vai trò | Di động (`375px–640px`) | Laptop / Desktop (`>= 1024px`) |
|---|---|---|
| **Guest** | Topbar `54px` (`CampusFind` + `Đăng nhập`); Bottom bar 3 mục (`Bảng tin`, `+ Đăng tin` mở Login giữ `?next=`, `Tài khoản`) | Vỏ Postal Indigo `56px`: Logo + `Bảng tin`, nút `Đăng nhập` & `Đăng ký` |
| **Student (`USER`)** | Topbar `54px` (`CampusFind` + Chuông thông báo); Bottom bar 4 mục `>=44px` (`Bảng tin`, `Gợi ý khớp`, `+ Đăng tin`, `Của tôi`) | Vỏ Postal Indigo `56px`: Logo + `Bảng tin`, `Gợi ý khớp (N)`, `Của tôi`; phải: `+ Đăng tin` (Teal) + Chuông + Menu tài khoản |
| **Moderator** | Topbar `54px` + Bottom bar 4 mục ưu tiên trực quầy (`Hàng đợi`, `Bàn giao`, `Bảng tin`, `Tài khoản`); trên `<768px` thanh công cụ Bàn kiểm duyệt xếp dọc sạch không đè nút | Vỏ Postal Indigo `56px` + Thanh điều hướng bên trái gọn (thu gọn biểu tượng khi mở Bàn kiểm duyệt 2 cột `1280px+`) |

## 4. Đặc tả 4 Luồng Màn hình Trọng tâm

### 4.1. Bảng tin Công khai & Tìm kiếm (`/` — Mobile `390px` & Desktop `1280px`)
- Ô tìm kiếm tiếng Việt không dấu/có dấu có nút xóa `×` truy cập được bằng bàn phím; khi kết quả khớp nằm ở phần mô tả ẩn, hiển thị dòng trích dẫn `"Khớp mô tả: ..."`.
- Thẻ tin ngang (ảnh trái `84×84px` / `76×76px` di động):
  - Ảnh `FOUND` nhạy cảm hoặc bật che mờ: hiển thị `blur.webp` + lớp phủ HTML/CSS nhẹ (`shield` + `"Đã che mờ"` hoặc `"Che MSSV"`). **Không nướng chữ vào file ảnh.**
  - Xếp tầng thông tin: Dòng 1 nhãn loại + mã hồ sơ + thời gian ghim góc phải; Dòng 2 tiêu đề (tối đa 2 dòng); Dòng 3 badge `MSSV ***044` (nếu `DOCUMENTS_CARDS`); Dòng 4 khu vực; Dòng 5 danh mục + hình thức giữ (`Gửi tại Quầy CTSV` / `Người nhặt giữ`).
  - Trạng thái `UNDER_VERIFICATION` chỉ hiện nhãn `"Đang xác minh"`, **tuyệt đối không lộ số lượng Claim**.

### 4.2. Form Đăng tin 2 bước (`<45 giây`)
- Khi bấm `+ Đăng tin`, hiện 2 thẻ lựa chọn rành mạch (`Tôi nhặt được đồ` — Teal vs `Tôi bị mất đồ` — trung tính ấm).
- **Bước 1 (`FOUND`):** Đặt **1. Danh mục** lên trước **2. Ảnh chụp** (vì Danh mục quyết định khóa che mờ) — đổi danh mục không được làm nhảy cuộn trang; tự động nén ảnh qua `<canvas>` trước upload; ô mô tả chạy bộ kiểm regex số 8–12 chữ số (`SĐT/MSSV/CCCD`) hiện cảnh báo nội tuyến trong hộp thoại (chặn bước 2 nếu chưa xóa hoặc chưa xác nhận; không dùng toast đáy che nút).
- **Bước 2 (`FOUND`):** Chọn hình thức giữ (`Đã gửi tại Quầy Đồ Thất Lạc / Phòng CTSV` vs `Tôi đang tạm giữ`) + ô `Ghi chú bí mật` có chip gợi ý theo danh mục.

### 4.3. Gợi ý Khớp Giải thích & Nộp Claim Kín (`/matches`, `/claims`)
- Thanh điều hướng phụ (segmented tabs) tách riêng dưới topbar trên di động để không va chạm logo ở `390px`.
- Mỗi thẻ gợi ý khớp hiển thị 1 trong 3 phân tầng (`Khớp rất cao`, `Khớp khá cao`, `Có thể trùng khớp`), 2–4 thẻ lý do công khai và khối mở rộng **Thước đo 10 vạch làm tròn bậc 10%**. Khi thiếu ảnh hiển thị chú thích trung thực về trọng số `70% Văn bản / 30% Ngữ cảnh`.
- Form Claim kín tự động gắn tin `LOST` liên kết, có chip chèn gợi ý chi tiết + chỉ báo độ chi tiết thời gian thực + khu vực chọn tối đa 2 ảnh có xem trước thumbnail.
- Trang `Của tôi` hiển thị lại bằng chứng đã gửi khi `PENDING`, câu hỏi của Moderator khi `NEED_MORE_INFO`, và **Phiếu nhận đồ** khi `APPROVED` (tại quầy: ẩn số tủ nội bộ; người nhặt giữ: hiện liên hệ đã mở khóa + nút `Sao chép mã` + cảnh báo đỏ cấm gửi mã qua Zalo trước khi cầm đồ).

### 4.4. Bàn làm việc Kiểm duyệt viên 2 Cột (`/moderation/reports/:id` — Laptop `1280px+`)
- Hàng đợi mặc định **nhóm theo món đồ `FOUND`**, ưu tiên nhóm nhạy cảm và quá hạn `>24h` / `>72h`.
- Thanh tiêu đề case gọn 1 hàng (`← Hàng đợi`, `#FND-0142`, tiêu đề, 1 nhãn trạng thái, nút `Nhật ký kiểm toán (N)`, `Gỡ tin`).
- **Cột trái (`45%`):** Ảnh gốc chưa làm mờ (`orig.webp` Private R2) + nút mở Lightbox so sánh song song (`Z`) + Hộp Ghi chú bí mật + Thông tin nội bộ (số tủ, người nhặt).
- **Cột phải (`55%`):** Danh sách Claim cạnh tranh dạng pill tự xuống dòng (không thanh cuộn kép, chấm xanh ở Claim chưa xem) + Cảnh báo đỏ nếu người gửi không phải chủ tin `LOST` khớp cao + Tín hiệu xanh nếu đăng tin `LOST` trước khi nhặt + Bằng chứng & ảnh chứng minh + Chân thao tác ghim đáy:
  - Khi duyệt: Modal xác nhận liệt kê các Claim sẽ sang Tạm giữ và **cảnh báo vàng nếu còn Claim cạnh tranh chưa mở xem**.
  - Khi `Chờ bàn giao`: Chân bàn giao xếp **2 hàng gọn** (Hàng 1: checkbox *"Đã đối chiếu Thẻ SV"* + nút `Thu hồi phê duyệt`; Hàng 2: ô nhập `Mã 6 ký tự` + nút `Xác nhận đã trao trả`) — đảm bảo không bao giờ cắt nút ở `1280px` và **không bao giờ hiển thị `handover_code`**.
  - Modal `Thu hồi phê duyệt` mở với ô lý do **trống hoàn toàn** kèm chip mẫu (tránh bấm nhầm lý do dựng sẵn).
  - Ngăn kéo/Dialog Nhật ký kiểm toán có nền tối mờ và hiển thị giờ chính xác `HH:mm · DD/MM/YYYY`.

## 5. Bảng Ánh xạ Nhãn Tiếng Việt Chuẩn (Cấm lộ Enum kỹ thuật)

| Giá trị kỹ thuật | Nhãn hiển thị UI | Ngữ nghĩa màu token |
|---|---|---|
| `OPEN` | Đang mở *(ẩn trên thẻ feed để đỡ rối)* | `--cf-teal` |
| `UNDER_VERIFICATION` | Đang xác minh | `--cf-indigo` |
| `AWAITING_HANDOVER` | Chờ bàn giao | `--cf-ochre` |
| `RESOLVED` | Đã trao trả (`FOUND`) / Đã tìm thấy (`LOST`) | `--cf-teal` |
| `CLOSED` | Đã đóng | `--cf-muted` |
| `REMOVED` | Đã gỡ bỏ | `--cf-rust` |
| `PENDING` | Chờ duyệt | `--cf-indigo` |
| `NEED_MORE_INFO` | Chờ bổ sung bằng chứng | `--cf-ochre` |
| `ON_HOLD` | Tạm giữ *(đợi hoàn tất bàn giao)* | `--cf-muted` |
| `APPROVED` | Đã phê duyệt — Chờ nhận đồ | `--cf-teal` |
| `HANDED_OVER` | Đã trao trả thành công | `--cf-teal` |
| `REJECTED` | Không được duyệt | `--cf-rust` |
| `REVOKED` | Đã thu hồi phê duyệt | `--cf-rust` |
| `WITHDRAWN` | Đã rút yêu cầu | `--cf-muted` |
| `AUTO_CLOSED` | Đóng tự động *(đã trao chủ sở hữu)* | `--cf-muted` |
| `CANCELLED` | Đã hủy *(tin báo đã bị gỡ)* | `--cf-muted` |

## 6. Bảy Trạng thái Hệ thống Bắt buộc

1. **Loading (`0–4s`):** Skeleton đúng chiều cao thẻ thật để chống giật bố cục (CLS = 0).
2. **Render Cold-Start (`>4s`):** Banner vàng đất lịch sự kèm spinner xoay và nút `"Thử lại"` giải thích máy chủ miễn phí đang khởi động lại trong 15–30 giây.
3. **Trống / Không có kết quả lọc:** Giải thích rõ + nút `Xóa bộ lọc` và nút `Đăng tin báo mất`.
4. **Chưa có gợi ý khớp:** Thông báo nhẹ hệ thống sẽ gửi thông báo ngay khi có tin phù hợp.
5. **Lỗi/Hết hạn Presigned URL ảnh:** Tự thử làm mới 1 lần; nếu vẫn lỗi hiện khung trung tính `image-off` + nút `Tải lại`.
6. **Xung đột đồng thời (`409 Conflict`):** Banner đỏ đầu Bàn kiểm duyệt thông báo có Kiểm duyệt viên khác vừa cập nhật kèm nút `Tải lại trạng thái`.
7. **Giới hạn tần suất (`429 Too Many Requests`):** Hiện thông báo thời gian chờ cụ thể bằng tiếng Việt.
