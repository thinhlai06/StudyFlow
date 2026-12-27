# CR-02 · Thử nghiệm thuộc tính ảnh công khai

Ngày 2026-12-27, sau v1.1.0, chủ dự án yêu cầu đo xem thông tin về vật thể có giảm ghép nhầm hay không. [Phạm vi đã duyệt, AC1–AC5](../specs/CR-02-free-vision.md) và [quyết định](../adr/0013-free-vision.md) giới hạn thử nghiệm ở máy cục bộ.

## Tác động và hoàn tác

Reports nhận đồng ý khi tạo tin, bổ sung cờ khả dụng ở danh mục và migration 0010_vision cho report_images. Matching tách phiên bản kết hợp, evaluation dùng lại công thức. UI thay đổi ở hai biểu mẫu tạo tin. Giữ nguyên xác thực, quyền riêng tư, giao dịch, quy tắc chấm nền, dọn ảnh và hạn mức R1–R12. Tương thích dữ liệu cũ qua cột cho phép NULL và trường API tùy chọn.

Để hoàn tác, tắt VISION_ENABLED và khởi động lại. Tính lại các cặp đã chấm ở phiên bản thử nghiệm vì mỗi cặp chỉ giữ một hàng hiện hành. Có thể chạy lại mã cũ với cột mới. Chỉ hạ migration sau khi duyệt việc mất thuộc tính thử nghiệm. Không thể thu hồi dữ liệu phía nhà cung cấp.

## Hồi quy và bằng chứng

Chạy tests/regression, kiểm tra đường đi đăng tin, cập nhật quyền, tính lại, dọn ảnh, AC1–AC5 ngoại tuyến và hai tập ảnh đã khóa. [Issue #202](https://github.com/thinhlai06/StudyFlow/issues/202) liên kết PR và CI. Chưa phát hành phiên bản mới.
