# Kickoff và Sprint Planning 3

Chương trình khởi động Sprint 3 (Ngày 15, 45 phút, cả 4 người; Thịnh chủ trì, Hiếu trình bày ưu tiên và AC). Kế hoạch: [sprint-plan.md](sprint-plan.md). Nghi thức chung: [scrum.md](scrum.md).

## Mục tiêu của buổi

- Chốt dứt điểm phần tồn từ Sprint 2 (nhất là US-18 `#76` vì chặn một phần US-13).
- Đưa mục **Must cuối cùng** (US-13 Plan) lên ưu tiên số 1 đầu tuần để xong trước hết Ngày 16.
- Mọi người xác nhận spec Sprint 3, các port liên module mới và mốc **Feature Freeze chiều Ngày 18**.

## Chuẩn bị trước buổi (khoảng 30 phút, mỗi người)

1. Kéo `main` mới nhất; `dotnet build` và `dotnet test` xanh.
2. Đọc spec của **bạn** (bảng ở [sprint-plan.md](sprint-plan.md), mục Sprint 3 chi tiết) và issue tương ứng (`#103` đến `#110`).
3. Đọc [module-map.md](../architecture/module-map.md) phần port mới (`IPlanLookup`, `IPlanTaskPort`, `IBackupStore`).
4. Dũng đọc lại điều khoản YouTube cho câu hỏi mở OQ4 trong [ADR-0010](../adr/0010-youtube-music.md).

## Chương trình (45 phút)

| Phút | Nội dung | Ai |
|---|---|---|
| 0 đến 8 | Nhìn lại Sprint 2: 8/9 US đã merge; chốt ngày đóng việc tồn `#76` (US-18), `#98`, `#99` | Thịnh |
| 8 đến 18 | Mục tiêu Sprint 3: 100% Must (US-13) + Should theo thứ tự ưu tiên; Feature Freeze chiều Ngày 18; Ngày 19 đến 21 sửa lỗi và diễn tập demo | Hiếu |
| 18 đến 28 | Chốt port giữa Plans và Tasks (`IPlanLookup`, `IPlanTaskPort`), cấu trúc sao lưu (US-06), và OQ4 cho Nhạc YouTube (ADR-0010) | Thịnh, Dũng |
| 28 đến 40 | Xác nhận các điểm đã chốt trong spec (bảng dưới) và thứ tự cắt giảm nếu trễ | Cả nhóm |
| 40 đến 45 | Mỗi người chốt bước đầu tiên hôm nay | Thịnh |

## Điểm cần chốt trong buổi

| Điểm | Spec | Người quyết |
|---|---|---|
| Dùng `formatVersion: 1` theo OpenAPI (thay cho `schemaVersion` ở backlog nháp) và chuỗi xác nhận xóa `"XÓA TOÀN BỘ"` | US-06 | Thịnh, Hiếu |
| Dải Plan trên `/lich` tải song song `GET /api/plans` ở client (không đổi schema `EventOccurrence`) | US-13 | Hiếu, Thịnh |
| Quy tắc lặp R8 bắt buộc có `UNTIL` (≤ 2 năm) hoặc `COUNT` (≤ 200), không cho lặp vô hạn | US-14 | Hiếu, Thịnh |
| Bổ sung trường tùy chọn `deckName` trong `ReviewCard` để hiện tên bộ khi ôn trộn | US-25 | Quang Anh, Hiếu |
| OQ4 (ADR-0010): player luôn hiển thị ≥ 200x200px không che; tự tạm dừng khi nghỉ được, vào lại giờ học thử phát hoặc hiện nút "Phát tiếp nhạc" nếu trình duyệt chặn | US-33 | Dũng, Hiếu |
| US-05 chỉ sửa giao diện trên `/cai-dat`, giữ nguyên API `/api/settings` đã có từ US-02; Thịnh review | US-05 | Quang Anh, Thịnh |

## Thứ tự cắt giảm nếu trễ (theo scrum.md)

1. Giữ bằng mọi giá: **US-18** (tồn Sprint 2, Must) và **US-13** (Plan, Must).
2. Nếu thiếu thời gian trước Feature Freeze chiều Ngày 18, cắt theo thứ tự từ mục ưu tiên thấp nhất: US-34 → US-33/US-32 (hoặc thay bằng US-35 nếu vướng OQ4) → US-14 → US-25 → US-05 → US-06.
3. Không mở tính năng mới sau chiều Ngày 18; dành Ngày 19 đến 21 cho sửa lỗi, kiểm thử trên link Render thật và diễn tập demo.
