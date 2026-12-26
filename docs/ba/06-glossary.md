# 06. Bảng Thuật ngữ (Glossary)

Thống nhất cách gọi giữa tài liệu tiếng Việt, giao diện người dùng và mã nguồn/API tiếng Anh.

| Thuật ngữ tiếng Việt | Tên kỹ thuật / Mã nguồn | Giải nghĩa trong CampusFind |
|---|---|---|
| Tin báo mất | `LOST` (`ReportType.LOST`) | Báo cáo do người bị mất đồ đăng để tìm lại và nhận gợi ý khớp tự động. |
| Tin nhặt được | `FOUND` (`ReportType.FOUND`) | Báo cáo do người nhặt được đồ (hoặc nhân viên quầy) đăng lên hệ thống. |
| Bảo vệ riêng tư theo tầng | Tiered Blind-Proofing | Cơ chế bất đối xứng thông tin: bảng tin công khai ẩn ảnh gốc nhạy cảm, ghi chú bí mật, số tủ và liên hệ; người nhận phải tự chứng minh để Kiểm duyệt viên đối chiếu. |
| Che mờ ảnh công khai | `blur_public_photo` / `blur.webp` / `orig.webp` | Cơ chế tạo bản ảnh thu nhỏ `400px` + `GaussianBlur(radius=28)` (`blur.webp`) hiển thị công khai và khóa ảnh gốc (`orig.webp`) chỉ cho Người nhặt và Kiểm duyệt viên. |
| Mã nhận dạng đã che | `masked_identifier` | Phần đuôi mã sinh viên/giấy tờ đã che phần đầu (VD `***044`) để chủ thật nhận diện trên bảng tin mà không lộ full MSSV/CCCD. |
| Gợi ý tin mất liên quan | `hint_lost_report_id` | Tham chiếu tùy chọn từ tin `FOUND` sang tin `LOST` khi người nhặt bấm *"Tôi nhặt được món này"* trên tin mất để thông báo nhanh cho người mất. |
| Ghi chú bí mật | `secret_verification_note` | Đặc điểm nhận dạng riêng của đồ `FOUND` do người nhặt nhập, chỉ Kiểm duyệt viên và chủ tin thấy; không bao giờ đưa vào tìm kiếm hay Matching. |
| Ghi chú chứng minh riêng | `private_proof_note` | Đặc điểm riêng của đồ `LOST` do người mất lưu kín (ẩn khỏi bảng tin công khai) để chống kẻ gian đọc tin mất rồi mạo danh Claim. |
| Gửi tại quầy | `DROPPED_AT_DESK` | Hình thức bàn giao khi người nhặt đã gửi món đồ tại Quầy Đồ Thất Lạc / Phòng CTSV có Kiểm duyệt viên trực. |
| Người nhặt tạm giữ | `HELD_BY_FINDER` | Hình thức bàn giao khi người nhặt giữ đồ tạm thời và chỉ mở liên hệ một chiều cho chủ đồ sau khi Kiểm duyệt viên phê duyệt. |
| Trạng thái báo cáo | `OPEN`, `UNDER_VERIFICATION`, `AWAITING_HANDOVER`, `RESOLVED`, `CLOSED`, `REMOVED` | Vòng đời báo cáo: Đang mở → Đang đối chiếu → Chờ bàn giao → Đã trao trả / Đã tìm thấy → Đã đóng / Hết hạn → Đã gỡ vi phạm. |
| Yêu cầu nhận đồ | `Claim` | Hồ sơ xác minh quyền sở hữu (bằng chứng văn bản + tối đa 2 ảnh chứng minh) do sinh viên gửi lên một tin `FOUND`. |
| Trạng thái Claim | `PENDING`, `NEED_MORE_INFO`, `ON_HOLD`, `APPROVED`, `HANDED_OVER`, `REJECTED`, `WITHDRAWN`, `REVOKED`, `AUTO_CLOSED`, `CANCELLED` | Vòng đời hồ sơ xác minh từ lúc chờ duyệt, cần bổ sung, tạm giữ cạnh tranh, đã duyệt đến hoàn tất/đóng/thu hồi/hủy trung tính. |
| Tạm giữ (khi cạnh tranh) | `ON_HOLD` (+ `pre_hold_status`) | Trạng thái bảo toàn của các Claim cạnh tranh khi một Claim khác trên cùng món `FOUND` đang `APPROVED`; tự động khôi phục về `pre_hold_status` nếu Moderator thu hồi duyệt. |
| Mã bàn giao 6 ký tự | `handover_code` | Mã 6 ký tự thuộc bảng 31 ký tự Crockford không nhầm lẫn chỉ cấp cho Claimant đã được duyệt để trình trực tiếp tại buổi nhận đồ cho Moderator hoặc Finder nhập xác nhận hoàn tất. |
| Thu hồi phê duyệt | `REVOKE_APPROVAL` / `REVOKED` | Thao tác của Kiểm duyệt viên hủy quyết định duyệt (do quá 72 giờ không đến hoặc sai thẻ SV), ghi nhật ký và mở lại các Claim đang `ON_HOLD`. |
| Chuỗi lưu giữ trực tiếp | Chain-of-Custody Strip | Thanh 4 chặng (`Tiếp nhận quầy / Người nhặt tạm giữ → Đối chiếu → Chờ trao trả → Hoàn tất`) — điểm nhấn thị giác đặc trưng của hệ giao diện Ký Gửi Khuôn Viên. |
| Trọng số động | Dynamic Weighting | Cơ chế tự điều chỉnh trọng số Matching khi thiếu ảnh (`0.70 Text + 0.30 Context`) so với khi đủ ảnh 2 phía (`0.50 Text + 0.25 Image + 0.25 Context`). |
| Cổng văn bản tối thiểu | Low-Text Gate | Luật chặn trần điểm `<= 0.45` nếu độ tương đồng văn bản quá thấp (`S_text < 0.15`) và không có hình ảnh đủ mạnh, tránh dương tính giả cùng khu vực/ngày. |
| Tấn công dò điểm | Oracle Attack | Hành vi kẻ xấu đăng nhiều tin `LOST` giả để dò màu sắc/đặc điểm ẩn của tin `FOUND` thông qua điểm số Matching lẻ. |
| Khởi động lạnh | Render Cold-Start | Độ trễ ~15–45 giây ở yêu cầu đầu tiên khi dịch vụ gói Render Free tự đánh thức sau 15 phút không có truy cập. |
| Lỗi chuẩn RFC 9457 | `ProblemDetails` (`application/problem+json`) | Định dạng phản hồi lỗi thống nhất toàn API gồm `type`, `title`, `status`, `detail`, `code`, `errors`. |
| Cổng Thời gian & Giao dịch | `IClock` / `IUnitOfWork` | Hai port cốt lõi trong `platform/ports.py` bảo đảm logic thời gian kiểm thử được và giao dịch ACID đồng nhất. |
| Nhật ký kiểm toán | `audit_logs` / Audit Trail | Bảng ghi chỉ thêm (append-only) lưu mọi hành động kiểm duyệt, duyệt/từ chối/thu hồi/gỡ tin kèm tác nhân, thời điểm UTC và lý do. |
| Hàng đợi dọn tệp lưu trữ | `storage_cleanup_queue` | Bảng lưu các object key Cloudflare R2 cần xóa sau khi xóa ảnh, gỡ tin hoặc hết hạn lưu trữ PII. |
| Yêu cầu bảo trì CR-01 | Maintenance Change Request `CR-01` | Gói thay đổi chính thức sau bản phát hành `v1.0.0` (lên `v1.1.0`), đi kèm phân tích tác động và bộ Regression Test Suite. |
