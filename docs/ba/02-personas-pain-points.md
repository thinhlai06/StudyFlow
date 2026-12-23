# 02. Chân dung Người dùng & Nỗi đau (Personas & Pain Points)

CampusFind phục vụ **4 nhóm tác nhân** có hoàn cảnh sử dụng, áp lực tâm lý và thiết bị hoàn toàn khác nhau. Mọi quyết định về UX, bảo mật và luồng API đều phải trả lời được nỗi đau của các nhóm này.

## 1. Sinh viên bị mất đồ — "Nguyễn Minh Anh" (Người mất đang lo lắng)

- **Bối cảnh & Thiết bị:** Sinh viên năm 3, vừa rời tiết 4 ở Giảng đường A1 mới phát hiện rơi hộp tai nghe AirPods Pro 2 hoặc thẻ sinh viên. Đang đi bộ ngoài trời nắng, dùng điện thoại `390px` bằng một tay trên mạng 4G.
- **Nỗi đau chính:**
  1. Không nhớ chính xác rơi ở Giảng đường A1 hay dọc lối sang Thư viện Trung tâm, đôi khi vài ngày sau mới phát hiện mất đồ (sạc laptop, ô, chìa khóa dự phòng).
  2. Thấy tin báo nhặt bị che mờ hoàn toàn nên không biết cái nào giống đồ mình, đặc biệt khi có hàng chục thẻ sinh viên bị nhặt được.
  3. Lo lắng nếu đăng ảnh rõ và đặc điểm chi tiết lên bảng tin công khai sẽ bị kẻ xấu đọc trộm rồi giả danh đi nhận mất.
- **Kỳ vọng ở CampusFind:** Tìm nhanh theo tiếng Việt không dấu ngay cả khi chưa đăng nhập; đăng tin mất trong <1 phút; nhận gợi ý khớp có giải thích dễ hiểu; được hướng dẫn ghi bằng chứng xác minh cụ thể và nhận mã bàn giao rõ ràng.

## 2. Sinh viên / Cán bộ nhặt được đồ — "Trần Quốc Bảo" (Người nhặt bận rộn)

- **Bối cảnh & Thiết bị:** Sinh viên năm 4 nhặt được chiếc ví da ở Căng tin hoặc hộp tai nghe tại Thư viện lúc sắp vào ca học tiếp theo. Chỉ có **40–60 giây** trên điện thoại trước khi phải cất máy.
- **Nỗi đau chính:**
  1. Nếu biểu mẫu quá dài hoặc ảnh chụp 8 MB từ điện thoại bị báo lỗi dung lượng, Bảo sẽ bỏ cuộc và chụp đăng đại lên nhóm Facebook lớp.
  2. Bảo **sợ lộ số điện thoại/Zalo cá nhân** bị làm phiền hoặc bị người lạ nhắn tin nhận vơ tranh cãi.
  3. Khi đã gửi đồ tại Quầy Phòng CTSV (`DROPPED_AT_DESK`), Bảo không mở ví ra xem bên trong nên không phải lúc nào cũng viết được nhiều đặc điểm bí mật.
- **Kỳ vọng ở CampusFind:** Form 2 bước gọn nhẹ (chọn danh mục → chụp ảnh tự nén trên trình duyệt → chọn nơi gửi đồ), tự động che mờ ảnh nhạy cảm và cảnh báo ngay nếu lỡ gõ số MSSV/SĐT vào ô mô tả công khai.

## 3. Kiểm duyệt viên — "Lê Hoàng Dũng" (Cán bộ Phòng CTSV / Trực quầy Đồ thất lạc)

- **Bối cảnh & Thiết bị:** Nhân viên trực Quầy Đồ thất lạc tại Phòng CTSV / Thư viện, làm việc trên laptop `1280×768` hoặc `1366×768`, phải xử lý hàng chục yêu cầu nhận đồ mỗi tuần, trong đó một món đồ giá trị (tai nghe, ví) thường có 2–5 sinh viên gửi Claim cùng lúc.
- **Nỗi đau chính:**
  1. Nếu hàng đợi hiển thị danh sách Claim phẳng theo thứ tự đến trước, Dũng rất dễ duyệt nhầm Claim yếu đến sớm mà bỏ sót chủ thật nộp sau kèm ảnh hóa đơn/tin báo mất đăng từ trước.
  2. Phải mở nhiều tab qua lại để so ảnh gốc với ảnh chứng minh của sinh viên; dễ bị kẻ gian lừa bằng cách sao chép mô tả từ tin báo mất công khai.
  3. Khi người được duyệt không đến nhận sau 72 giờ hoặc sai Thẻ Sinh viên tại quầy, nếu hủy duyệt làm mất luôn bằng chứng của các sinh viên khác thì cực kỳ phiền hà.
- **Kỳ vọng ở CampusFind:** Bàn làm việc **2 cột nhóm theo món đồ `FOUND`**, đặt ảnh gốc + ghi chú bí mật ngang tầm mắt với bằng chứng người nhận, có Lightbox so sánh ảnh song song, tự động cảnh báo khi còn yêu cầu chưa xem hoặc có dấu hiệu nhận vơ chéo tin `LOST`, và cơ chế **Tạm giữ (`ON_HOLD`)** khôi phục nguyên trạng khi phải thu hồi duyệt.

## 4. Khách chưa đăng nhập (Guest)

- **Bối cảnh:** Sinh viên hoặc phụ huynh vừa nghe tin mất đồ, mở link CampusFind từ mã QR dán ở bảng tin tòa nhà để kiểm tra nhanh xem có ai nhặt được chưa trước khi tốn công tạo tài khoản.
- **Nỗi đau & Ràng buộc:** Cần tìm kiếm/lọc ngay lập tức nhưng hệ thống tuyệt đối không được để lộ ảnh gốc đồ nhạy cảm, mã MSSV đầy đủ, số tủ lưu trữ hay SĐT người đăng cho khách vãng lai. Khi bấm gửi yêu cầu xác minh hoặc đăng tin, luồng đăng nhập phải giữ nguyên đường dẫn `?next=` để quay lại đúng món đồ đang xem.

## Bảng tổng hợp thiết bị & ưu tiên trải nghiệm

| Tác nhân | Thiết bị ưu tiên | Thời gian hoàn thành tác vụ lõi | Rủi ro lớn nhất nếu thiết kế kém |
|---|---|---|---|
| Người mất (Student) | Mobile `390px` & Desktop | Tìm đồ <20s · Gửi Claim <60s | Bỏ qua đồ thật do ảnh mờ khó phân biệt hoặc bị kẻ gian nhận vơ mất |
| Người nhặt (Finder) | Mobile `390px` | Đăng tin `FOUND` <45s | Quay về đăng Facebook gây lộ PII |
| Kiểm duyệt viên (Moderator) | Laptop `1280px–1440px` | Đối chiếu & ra quyết định <90s/món | Duyệt nhầm người, duyệt trùng 2 Claim, mất bằng chứng khi thu hồi |
| Khách (Guest) | Mobile `390px` | Tìm kiếm <15s | Tường đăng nhập quá gắt làm mất người dùng mới hoặc lộ PII công khai |
