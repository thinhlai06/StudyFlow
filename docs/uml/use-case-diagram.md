# Sơ đồ Use Case (UML Use Case Diagram)

Sơ đồ mô tả phạm vi chức năng và phân quyền tác nhân của **CampusFind** (v1.0 và phần mở rộng bảo trì `CR-01`). Sử dụng Mermaid `flowchart` để hiển thị trực tiếp trên GitHub.

```mermaid
flowchart LR
    GUEST["Khách chưa đăng nhập (Guest)"]
    USER["Sinh viên / Cán bộ (USER)"]
    MOD["Kiểm duyệt viên (MODERATOR)"]
    DEV["Kỹ sư / CI Pipeline (CLI)"]
    CRON["Lịch trình tự động (GitHub Actions CR-01)"]

    subgraph SYS["Hệ thống CampusFind"]
        UC1["UC-01: Xem, tìm kiếm & lọc bảng tin công khai"]
        UC2["UC-02: Xem chi tiết báo cáo theo tầng riêng tư"]
        UC3["UC-03: Đăng ký & Đăng nhập tài khoản"]
        UC4["UC-04: Đăng, sửa, đóng/hoàn tất tin báo mất (LOST)"]
        UC5["UC-05: Đăng & quản lý tin nhặt được (FOUND) kèm ảnh mờ"]
        UC6["UC-06: Xem gợi ý khớp giải thích theo bậc 10%"]
        UC7["UC-07: Nhận & đọc thông báo In-App"]
        UC8["UC-08: Gửi, bổ sung & rút Claim bằng chứng riêng tư"]
        UC9["UC-09: Xác nhận bàn giao mã 6 ký tự (Người nhặt giữ)"]
        UC10["UC-10: Theo dõi tin, Claim & Phiếu nhận đồ cá nhân"]
        UC11["UC-11: Đối chiếu 2 cột & Duyệt / Hỏi thêm / Từ chối Claim"]
        UC12["UC-12: Xác nhận bàn giao tại quầy (Mã 6 ký tự)"]
        UC13["UC-13: Thu hồi duyệt (Revoke) & Gỡ tin vi phạm"]
        UC14["UC-14: Xem Nhật ký kiểm toán & Dashboard thống kê"]
        UC15["UC-15: Chạy đánh giá Matching 36+12 cặp (CLI)"]
        UC16["UC-16: Hết hạn tin quá 30 ngày & dọn ảnh R2 (CR-01)"]
    end

    GUEST --> UC1
    GUEST --> UC2
    GUEST --> UC3

    USER --> UC1
    USER --> UC2
    USER --> UC3
    USER --> UC4
    USER --> UC5
    USER --> UC6
    USER --> UC7
    USER --> UC8
    USER --> UC9
    USER --> UC10

    MOD --> UC1
    MOD --> UC2
    MOD --> UC3
    MOD --> UC4
    MOD --> UC5
    MOD --> UC6
    MOD --> UC7
    MOD --> UC8
    MOD --> UC10
    MOD --> UC11
    MOD --> UC12
    MOD --> UC13
    MOD --> UC14

    DEV --> UC15
    CRON --> UC16
```

*(Ghi chú: Tài khoản `MODERATOR` kế thừa đầy đủ các thao tác cơ bản của `USER` khi tự đăng tin mất/nhặt hoặc xem thông báo, đồng thời có đặc quyền trên toàn bộ luồng kiểm duyệt `UC-11..UC-14`.)*

## Tóm tắt ma trận quyền theo tác nhân

| Nhóm chức năng | Guest | Student/Staff (`USER`) | Moderator (`MODERATOR`) |
|---|---|---|---|
| Xem/lọc feed công khai (ảnh `FOUND` đang che mờ, không PII) | Có | Có | Có |
| Đăng tin `LOST` / `FOUND`, gửi Claim, xem gợi ý khớp cá nhân | Không (chuyển Login giữ `?next=`) | Có | Có |
| Xem ảnh gốc `orig.webp` của tin `FOUND` đang che mờ (`blur_public_photo=true`) | Không (`401`) | Chỉ người nhặt của chính tin đó (`403` với người khác & Claimant) | Tất cả tin `FOUND` |
| Xem ảnh bằng chứng Claim & ghi chú bí mật `secret_verification_note` | Không (`401`) | Chỉ chủ sở hữu tương ứng (`403` với người khác) | Tất cả Claim & `FOUND` |
| Duyệt / Hỏi thêm / Từ chối / Thu hồi duyệt / Gỡ tin vi phạm | Không (`401`) | Không (`403`) | Có (ghi `audit_logs`) |
| Nhập mã `handover_code` xác nhận trao trả | Không (`401`) | Chỉ Finder khi `HELD_BY_FINDER` (`403` với Claimant) | Luôn có quyền (`DROPPED_AT_DESK` & hỗ trợ) |
| Nhận mã `handover_code` trên Phiếu nhận đồ | Không | Chỉ Claimant đã `APPROVED` | Không bao giờ thấy trước |
