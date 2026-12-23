# Sơ đồ Máy Trạng thái (UML State Machines)

Mọi chuyển đổi trạng thái trong CampusFind được khóa cứng trong lớp miền (`Report`, `Claim`) và thực thi bên trong `IUnitOfWork` kèm khóa hàng `SELECT ... FOR UPDATE` theo thứ tự `reports (id ASC)` trước `claims` (R5, R7).

## 1. Máy trạng thái Báo cáo Nhặt được (`FOUND Report`)

```mermaid
stateDiagram-v2
    [*] --> OPEN : Tạo tin FOUND
    OPEN --> UNDER_VERIFICATION : Nhận Claim đầu tiên
    OPEN --> CLOSED : Người nhặt tự đóng (hoặc hết hạn 30 ngày ở CR-01)
    OPEN --> REMOVED : Moderator gỡ tin vi phạm

    UNDER_VERIFICATION --> OPEN : Tất cả Claim bị rút hoặc từ chối
    UNDER_VERIFICATION --> AWAITING_HANDOVER : Moderator duyệt 1 Claim (các Claim khác sang ON_HOLD)
    UNDER_VERIFICATION --> REMOVED : Moderator gỡ tin (mọi Claim mở sang CANCELLED)

    AWAITING_HANDOVER --> RESOLVED : Xác nhận mã handover_code hợp lệ
    AWAITING_HANDOVER --> UNDER_VERIFICATION : Moderator Revoke & còn Claim ON_HOLD được khôi phục
    AWAITING_HANDOVER --> OPEN : Moderator Revoke & không còn Claim nào khác
    AWAITING_HANDOVER --> REMOVED : Moderator gỡ tin do sự cố nghiêm trọng / vi phạm

    RESOLVED --> [*]
    CLOSED --> [*]
    REMOVED --> [*]
```

## 2. Máy trạng thái Báo cáo Mất đồ (`LOST Report`)

```mermaid
stateDiagram-v2
    [*] --> OPEN : Tạo tin LOST
    OPEN --> RESOLVED : Chủ tin xác nhận đã tìm thấy HOẶC Claim liên kết hoàn tất bàn giao
    OPEN --> CLOSED : Chủ tin tự đóng (hoặc hết hạn 30 ngày ở CR-01)
    OPEN --> REMOVED : Moderator gỡ tin vi phạm

    RESOLVED --> [*]
    CLOSED --> [*]
    REMOVED --> [*]
```

## 3. Máy trạng thái Yêu cầu Nhận đồ (`Claim`)

```mermaid
stateDiagram-v2
    [*] --> PENDING : Claimant nộp Claim

    PENDING --> NEED_MORE_INFO : Moderator hỏi thêm bằng chứng
    PENDING --> APPROVED : Moderator phê duyệt (khóa ACID)
    PENDING --> ON_HOLD : Claim khác trên cùng FOUND được duyệt (lưu pre_hold_status=PENDING)
    PENDING --> REJECTED : Moderator từ chối
    PENDING --> WITHDRAWN : Claimant tự rút (hoặc LOST liên kết đã RESOLVED ở tin khác)
    PENDING --> CANCELLED : Tin FOUND bị Moderator gỡ (REMOVED)

    NEED_MORE_INFO --> PENDING : Claimant gửi bằng chứng bổ sung
    NEED_MORE_INFO --> APPROVED : Moderator phê duyệt trực tiếp
    NEED_MORE_INFO --> ON_HOLD : Claim khác được duyệt (lưu pre_hold_status=NEED_MORE_INFO)
    NEED_MORE_INFO --> REJECTED : Moderator từ chối
    NEED_MORE_INFO --> WITHDRAWN : Claimant tự rút
    NEED_MORE_INFO --> CANCELLED : Tin FOUND bị Moderator gỡ (REMOVED)

    ON_HOLD --> PENDING : Moderator Revoke (khi pre_hold_status=PENDING)
    ON_HOLD --> NEED_MORE_INFO : Moderator Revoke (khi pre_hold_status=NEED_MORE_INFO)
    ON_HOLD --> AUTO_CLOSED : Claim thắng hoàn tất HANDED_OVER
    ON_HOLD --> WITHDRAWN : Claimant tự rút
    ON_HOLD --> CANCELLED : Tin FOUND bị Moderator gỡ (REMOVED)

    APPROVED --> HANDED_OVER : Xác nhận mã handover_code thành công
    APPROVED --> REVOKED : Moderator thu hồi duyệt (quá 72h / sai Thẻ SV / lỗi duyệt)
    APPROVED --> CANCELLED : Tin FOUND bị Moderator gỡ (REMOVED)

    HANDED_OVER --> [*]
    REJECTED --> [*]
    REVOKED --> [*]
    WITHDRAWN --> [*]
    AUTO_CLOSED --> [*]
    CANCELLED --> [*]
```

## 4. Bảng kiểm bất biến chuyển trạng thái (Domain Invariants)

| Tình huống biên | Hành vi bắt buộc | Mã lỗi nếu vi phạm |
|---|---|---|
| Finder sửa `secret_verification_note` / `images` / `handover_mode` hoặc tự `CLOSED` khi `FOUND != OPEN` | Cấm hoàn toàn (R7) | `409 Conflict` |
| Claimant gửi Claim thứ 2 khi đang có Claim `PENDING` / `NEED_MORE_INFO` / `ON_HOLD` / `APPROVED` trên cùng `FOUND` | Bị chặn bởi `uq_claims_one_open_per_user_report` (R5) | `409 Conflict` |
| Hai Moderator duyệt song song 2 Claim khác nhau trên cùng 1 `FOUND` | Chỉ 1 giao dịch thắng; giao dịch còn lại báo xung đột (R5) | `409 Conflict` |
| Xác nhận bàn giao khi `lost_report` liên kết đã bị chủ tin đóng `CLOSED` trước đó | Vẫn đóng `FOUND -> RESOLVED` thành công, bỏ qua cập nhật `LOST` (không crash giao dịch) | `200 OK` |
| Claimant nhập mã `confirm-handover` của chính mình | Cấm tuyệt đối (chống tự xác nhận — R6) | `403 Forbidden` |
| Nhập sai `handover_code` quá 5 lần hoặc quá hạn 72 giờ | Khóa mã, yêu cầu Moderator kiểm tra hoặc Revoke (R6) | `423 Locked` / `409 Conflict` |
