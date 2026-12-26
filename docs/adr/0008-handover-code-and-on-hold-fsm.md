# ADR-0008: Cơ chế Xác minh Hai bên (`handover_code`), Trạng thái `ON_HOLD` & Khóa ACID

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-23
- Người quyết định: Quang Anh, Dũng, Thịnh

## Bối cảnh

Quy trình xác minh quyền sở hữu có 3 rủi ro nghiệp vụ nghiêm trọng: (1) hai Kiểm duyệt viên duyệt trùng 2 Claim khác nhau trên cùng món `FOUND`; (2) nếu Claimant vừa nhận mã vừa tự nhập mã thì không chứng minh được đã gặp mặt thật; (3) nếu việc duyệt 1 Claim tự động chuyển hẳn các Claim cạnh tranh về `REJECTED` vĩnh viễn thì khi Moderator thu hồi duyệt (`Revoke`), bằng chứng của chủ thật bị xóa sạch và đốt hạn mức chống spam.

## Quyết định

1. **Khóa kép chống duyệt trùng & chống Deadlock:** Mọi thao tác đổi trạng thái khóa dòng `reports (ORDER BY id ASC) FOR UPDATE` (riêng `confirm-handover` truy vấn trước `other_found_ids` có Claim anh em cùng `lost_report_id` để khóa trọn tập `{found_report_id, lost_report_id, *other_found_ids}` theo `id ASC`) trước khi khóa `claims`, kèm `PARTIAL UNIQUE INDEX uq_claims_one_approved_per_report` dưới PostgreSQL.
2. **Trạng thái `ON_HOLD` + `pre_hold_status`:** Khi duyệt Claim A, các Claim đang mở khác (`PENDING`, `NEED_MORE_INFO`) chuyển sang `ON_HOLD` và lưu trạng thái cũ vào `pre_hold_status`. Nếu hoàn tất bàn giao → `AUTO_CLOSED`; nếu Moderator gọi `REVOKE_APPROVAL` → khôi phục từng Claim về đúng `pre_hold_status` (và đặt `handover_code = NULL`). Khi Moderator gỡ tin `REMOVED` → chuyển Claim mở sang `CANCELLED` (trung tính).
3. **Mã bàn giao 2 bên (`handover_code`):** Sinh 6 ký tự thuộc bảng **31 ký tự Crockford không nhầm lẫn** (`ABCDEFGHJKMNPQRSTUVWXYZ23456789`, loại `0, 1, I, L, O`, tổng `31^6 ≈ 887,5 triệu` tổ hợp), hạn 72 giờ, tối đa 5 lần nhập sai (`hmac.compare_digest` sau chuẩn hóa khoảng trắng/chữ hoa; **bắt buộc `uow.commit()` số lần sai `handover_attempts += 1` trước khi trả `400`/`423`**), **chỉ hiển thị cho Claimant đã `APPROVED`**. Người nhập xác nhận là **Moderator** (`DROPPED_AT_DESK`) hoặc **Finder / Moderator** (`HELD_BY_FINDER`); Claimant bị `403`, và response `ConfirmHandoverResponse` tối giản không trả `proofText` cho Finder.

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| `ON_HOLD` (`pre_hold_status`) + Mã 2 bên + Khóa kép DB | Không mất bằng chứng khi Revoke; chứng minh gặp mặt thật; tuyệt đối không duyệt trùng | Thêm 1 cột `pre_hold_status` và 2 trạng thái rõ ràng trong FSM |
| Auto-reject vĩnh viễn + Claimant tự bấm "Đã nhận đồ" | Ít trạng thái hơn | Mất bằng chứng chủ thật khi Revoke; Claimant có thể bấm nhận nhầm hoặc không chứng minh được tại quầy |

## Hệ quả

- Khi `confirm-handover` thành công trên Claim có `lost_report_id` đang `OPEN`, cả `FOUND` và `LOST` chuyển `RESOLVED` trong 1 giao dịch và tự rút (`WITHDRAWN`) các Claim mở khác cùng trỏ vào `lost_report_id` đó.
- Giao diện người dùng dịch toàn bộ trạng thái sang tiếng Việt tự nhiên, không bao giờ lộ tên enum nội bộ.

## Phương án dự phòng

Nếu Claimant làm mất điện thoại/không nhớ mã, Moderator có quyền `Revoke` kèm lý do và hướng dẫn nộp lại hoặc xác minh lại có ghi đầy đủ `audit_logs`.
