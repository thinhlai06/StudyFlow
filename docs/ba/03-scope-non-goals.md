# 03. Phạm vi & Ngoài phạm vi (Scope & Non-Goals)

## 1. Phân loại phạm vi theo MoSCoW (Phiên bản v1.0 & Bảo trì CR-01)

### Must Have (Bắt buộc hoàn thành — 18 US, 61 SP)
1. **Nền tảng & Hạ tầng (`US-01`, `US-02`):** Khung Hexagonal DAG 4 tầng, CI tự động, kiểm thử biên giới kiến trúc, triển khai 1 container Render + Neon PostgreSQL + Cloudflare R2 Private; đăng ký/đăng nhập Email + Password (`Argon2id` 19 MiB), JWT Cookie `HttpOnly`, bảo vệ CSRF, phân quyền 2 vai trò (`USER`, `MODERATOR`).
2. **Danh mục & Báo cáo Lost/Found (`US-03` đến `US-07`):** 8 danh mục đồ vật + 8 khu vực khuôn viên kèm ma trận khoảng cách (và tùy chọn *"Không nhớ rõ khu vực"*); CRUD báo cáo `LOST` và `FOUND`; nén ảnh trên trình duyệt (`<= 1280px`, `< 600 KB`), xóa EXIF/GPS trên server, làm mờ bắt buộc cho 3 nhóm nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`), che MSSV trên thẻ sinh viên nhưng giữ tên hiển thị để chủ thẻ tự nhận diện; tìm kiếm & lọc công khai (cả Guest và User) không dấu/có dấu; xem chi tiết phân tầng riêng tư và nút *"Tôi nhặt được món này"*.
3. **Giao diện Responsive chuẩn Ký Gửi Khuôn Viên (`US-08`):** Khung Mobile `375px–390px` + Laptop `1280px–1440px`, thanh Chuỗi Lưu Giữ 4 chặng, trạng thái skeleton và banner Render Cold-Start.
4. **Matching đa tín hiệu & Đánh giá ≥ 30 cặp (`US-09`, `US-10`, `US-19`):** Bộ chấm điểm lai thuần Python + `numpy` + `Pillow` + `imagehash` (TF-IDF tiếng Việt + Center-HSV + 32-dim Sobel HOG-lite + Calibrated pHash + Ngữ cảnh + Dynamic Weighting + Low-Text Gate); hiển thị phân tầng tin cậy + vạch phân rã bậc 10% cho sinh viên (điểm thực cho Moderator); bộ **36 cặp gán nhãn có ảnh thật không PII** + script tự động xuất báo cáo Precision/Recall/F1/Recall@5/MRR.
5. **Thông báo In-App & Quy trình Xác minh Kín (`US-11` Sprint 1; `US-12..US-14` Sprint 2; `US-15..US-16` Sprint 3):** Trung tâm thông báo In-App; gửi/bổ sung/rút Claim bằng chứng riêng tư; Bàn làm việc Kiểm duyệt viên 2 cột nhóm theo món đồ `FOUND`, Lightbox so sánh ảnh song song, cảnh báo nhận vơ chéo tin `LOST`, khóa giao dịch ACID + `PARTIAL UNIQUE INDEX` chống duyệt trùng, trạng thái `ON_HOLD` bảo toàn `pre_hold_status`, mã bàn giao 6 ký tự 2 bên (`handover_code`), xác nhận bàn giao đóng đồng thời `FOUND` và `LOST`, thu hồi duyệt (`Revoke`) và gỡ tin vi phạm (`Removed`) kèm Audit Log.
6. **Bảo trì & Kiểm thử hồi quy (`US-21` / `CR-01`):** Yêu cầu thay đổi chính thức sau tag `v1.0.0` (hết hạn tin quá 30 ngày + dọn ảnh R2, chống spam Claim `429`, Matching v1.1 + 12 cặp unseen holdout) kèm bộ Regression Test Suite xanh 100%.

### Should Have (Mục tiêu hoàn thiện Sprint 3 — 3 US, 7 SP)
- `US-17`: Trang cá nhân theo dõi tập trung tin đã đăng, yêu cầu nhận đồ và phiếu nhận đồ (`handover_code`) + nhập mã bàn giao cho người nhặt giữ đồ.
- `US-18`: Dashboard thống kê tổng quan cho Kiểm duyệt viên (tỉ lệ trao trả thành công, hàng đợi quá hạn 24h/72h, phân bố theo khu vực/danh mục).
- `US-20`: Chiến lược ảnh ONNX (`MobileNetV3-Small`, gói cài phụ `.[eval-onnx]` chạy local/CI) để lập bảng so sánh đối chứng A/B với chiến lược gọn nhẹ trong báo cáo đánh giá.

### Could Have / Backlog v1.2 (Ngoài cam kết 21 ngày)
- Gửi email thật qua adapter HTTP (Resend/Brevo) gắn vào cổng `IEmailSender` đã chuẩn bị sẵn.
- Nút *"Báo sự cố bàn giao"* 1 trường ghi chú trên Claim `APPROVED` khi người nhặt hẹn nhưng không phản hồi.
- Xác thực email khi đăng ký và luồng quên mật khẩu.
- Giao diện quản trị `ADMIN` chỉnh sửa động danh mục, đồ thị khu vực và cấp quyền Kiểm duyệt viên.
- Tự động gợi ý danh mục/màu sắc bằng AI ngay lúc tải ảnh lên.

## 2. Ngoài phạm vi cứng (Explicit Non-Goals)

- **Không phát triển ứng dụng di động native (Flutter / iOS / Android):** Dùng Responsive Web để cả 4 thành viên tập trung một bộ mã nguồn thống nhất và triển khai tức thì.
- **Không xây dựng chat thời gian thực (WebSocket) giữa người mất và người nhặt:** Tránh giao dịch ngoài kiểm duyệt, lộ danh tính hoặc lừa đảo đòi tiền chuộc.
- **Không tích hợp bản đồ GPS / Google Maps:** Dùng mô hình 8 khu vực khuôn viên chuẩn hóa có đồ thị khoảng cách ổn định, không cần API trả phí và bảo vệ quyền riêng tư vị trí.
- **Không xử lý tiền thưởng hậu tạ, thanh toán hay giao vận bên thứ ba.**
- **Không tích hợp SSO thực tế của một trường cụ thể** (chỉ cung cấp biến môi trường `ALLOWED_EMAIL_DOMAINS` để bật giới hạn đuôi email khi cần).

## 3. Phản mục tiêu (Anti-Goals — Coi là thất bại dù hệ thống chạy được)

1. **AG1 – Lộ tài nguyên riêng tư:** Người không có quyền xem được ảnh gốc `orig.webp` của tin `FOUND` nhạy cảm/đang che mờ, đọc `secret_verification_note`, đọc số MSSV/CCCD đầy đủ, đọc số tủ lưu trữ nội bộ, hoặc nhìn thấy `handover_code` khi không phải chủ sở hữu đã được duyệt.
2. **AG2 – Tràn RAM Render Free (`>512 MB`):** Cài đặt thư viện nặng (`torch`, `tensorflow`, `opencv`, `scikit-learn`) vào container production làm container bị OOM-kill.
3. **AG3 – Mất ảnh hoặc tồn đọng ảnh PII mồ côi:** Lưu ảnh lên đĩa tạm Render thay vì Cloudflare R2, hoặc gỡ tin vi phạm nhưng không xóa ảnh trên R2.
4. **AG4 – Duyệt trùng 2 Claim hoặc hỏng trạng thái FSM:** Thiếu khóa hàng `SELECT ... FOR UPDATE` hoặc thiếu `PARTIAL UNIQUE INDEX` dưới DB.
5. **AG5 – Số liệu đánh giá Matching thiếu trung thực/rò rỉ tập test:** Tự điền số Precision/Recall bằng tay hoặc tinh chỉnh `CR-01` rồi báo cáo cải thiện chỉ trên cùng 36 cặp đã dùng để dò lỗi.
6. **AG6 – Lộ bí mật trên kho Git công khai:** Đẩy khóa Cloudflare R2, JWT secret hoặc chuỗi kết nối Neon lên Git.
