# ADR-0006: Bảo vệ Riêng tư theo Tầng (Tiered Blind-Proofing) & Quy tắc Thẻ Sinh viên

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Cả nhóm

## Bối cảnh

Hệ thống đồ thất lạc công khai thường thất bại vì hai thái cực: công khai quá mức gây nạn nhận vơ và lộ PII, còn che kín hoàn toàn khiến chủ thật (đặc biệt là 35–50% trường hợp rơi Thẻ Sinh viên) không thể tìm thấy món đồ của mình giữa hàng chục tin giống hệt nhau. Ngoài ra, ảnh mờ yếu (`radius=18` trên `1280px`) vẫn đọc được sticker/chữ và có thể bị giải chập.

## Quyết định

Áp dụng **Tiered Blind-Proofing** cân bằng giữa khả năng tìm thấy và chống nhận vơ:
1. **Guest** được phép xem, tìm kiếm và lọc bảng tin công khai an toàn (không có ảnh gốc nhạy cảm, không liên hệ, không số tủ, không số lượng Claim).
2. **Chính sách che mờ ảnh `FOUND`:** 3 danh mục nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`) bắt buộc `blur_public_photo=true`; 5 danh mục còn lại mặc định bật mờ nhưng người nhặt được phép tắt (`blur_public_photo=false` thì `variant=public` phục vụ ảnh đã xóa EXIF không mờ). Bản `blur.webp` luôn được **thu nhỏ về cạnh dài `<= 400px` rồi áp `GaussianBlur(radius=28)`** (phá hủy chi tiết không thể khôi phục) và không nướng chữ vào ảnh.
3. **Chính sách Thẻ Sinh viên / Giấy tờ (`DOCUMENTS_CARDS`):** Chỉ bắt buộc **che mã sinh viên / số CCCD** (backend kiểm định cứng `masked_identifier` khớp `^\*{2,}[0-9A-Za-z]{2,4}$`, cấm `>= 5` số liên tiếp, VD `***044`), giữ tên người trên thẻ ở thông tin chung để chủ thẻ nhận diện ngay; full MSSV, ngày sinh và ảnh gốc `orig.webp` lưu riêng cho Moderator đối chiếu.
4. **Chống thu hoạch từ tin `LOST`:** Bổ sung `private_proof_note` ẩn trên tin `LOST`, bộ lọc regex cảnh báo PII phía client, và cảnh báo đỏ trên bàn làm việc Moderator khi Claimant không phải tác giả tin `LOST` khớp cao.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| Tiered Blind-Proofing (3 nhóm bắt buộc mờ, che MSSV giữ tên) | Cân bằng tối ưu giữa chống nhận vơ và tỉ lệ tìm lại thẻ SV/đồ phổ thông | Người dùng cần được nhắc không gõ số nhạy cảm vào mô tả công khai (đã có regex cảnh báo) |
| Che mờ bắt buộc 100% và ẩn cả tên trên Thẻ SV | Bảo mật tối đa | Sinh viên phải gửi Claim mù hàng loạt khi có 10–20 thẻ SV trên bảng tin |
| Hiện rõ toàn bộ ảnh `FOUND` công khai | Dễ nhìn | Kẻ gian dễ dàng nhận vơ từ chi tiết trên ảnh (vi phạm AG1) |

## Hệ quả

- Tách biệt hoàn toàn Pydantic DTO theo vai trò (`PublicReportDetail` vs `OwnerReportDetail` vs `ModeratorCaseDetailResponse` vs `ConfirmHandoverResponse`).
- Ảnh gốc `orig.webp` của tin `FOUND` đang che mờ (`blur_public_photo=true`) chỉ cấp Presigned URL 5 phút (`private, no-store`) cho Finder và Moderator.

## Phương án dự phòng

Cờ `force_blur_found` lưu trong bảng `item_categories` nên nhà trường có thể bật bắt buộc mờ cho thêm danh mục bất kỳ lúc nào mà không cần sửa mã nguồn.
