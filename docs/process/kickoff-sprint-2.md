# Kickoff và Sprint Planning 2

Chương trình khởi động Sprint 2 (Ngày 8, 45 phút, cả 4 người; Thịnh chủ trì, Hiếu trình bày ưu tiên và AC). Kế hoạch: [sprint-plan.md](sprint-plan.md). Nghi thức chung: [scrum.md](scrum.md).

## Mục tiêu của buổi

- Mỗi người biết việc của mình, đã đọc spec và issue, biết mình đang chặn ai và chờ ai.
- Chốt những điểm spec đề xuất cần người xác nhận.

## Chuẩn bị trước buổi (khoảng 30 phút, mỗi người)

1. Kéo `main` mới nhất; `dotnet build` và `dotnet test` xanh.
2. Đọc spec của **bạn** (bảng ở [sprint-plan.md](sprint-plan.md), mục Sprint 2 chi tiết) và issue tương ứng.
3. Đọc quy ước widget ở [US-36](../specs/US-36-today.md) nếu US của bạn có widget (US-18, US-24b, US-37).
4. Đọc [module-map.md](../architecture/module-map.md) phần port mới.

## Chương trình (45 phút)

| Phút | Nội dung | Ai |
|---|---|---|
| 0 đến 8 | Nhìn lại Sprint 1: đã demo gì, việc tồn (issue #67 đến #70 và số đo US-03) | Thịnh |
| 8 đến 18 | Mục tiêu Sprint 2: "một ngày học trọn vẹn" trên link thật; AC từng US và phần không làm | Hiếu |
| 18 đến 28 | Phụ thuộc và việc nền: khung Hôm nay, `Sm2Scheduler`, danh sách việc; quy ước widget | Thịnh |
| 28 đến 40 | Các điểm cần chốt (bảng dưới), xác nhận người nhận | Cả nhóm |
| 40 đến 45 | Mỗi người nói bước đầu tiên hôm nay | Thịnh |

## Điểm cần chốt trong buổi

Các quyết định dưới đây đã viết vào spec dưới dạng đề xuất. Không đồng ý thì sửa spec trước khi code (theo [dor-dod.md](dor-dod.md), mục "Sửa spec sau khi đã giao việc").

| Điểm | Spec | Người quyết |
|---|---|---|
| Số thẻ của phiên ôn không lưu vào `StudyLogs` mà lấy từ `ReviewLogs` (backlog ghi "ghi phút học và số thẻ vào StudyLog") | US-24b | Hiếu |
| Easy luôn dài hơn Good ít nhất 1 ngày (bổ sung R6) | US-24a | Thịnh, Hiếu |
| Trang Hôm nay chưa có biểu đồ 7 ngày và chưa làm `GET /api/today` | US-36 | Hiếu |
| Nút Sáng/Tối đặt ở đáy sidebar (backlog ghi "ở Header") | US-09 | Hiếu |
| Danh sách mặc định xóa được; xóa hết thì tạo lại | US-17 | Dũng, Hiếu |
| Bộ lọc Hôm nay, Quá hạn trên trang Việc để US-19 | US-18 | Hiếu |
| Sự kiện cả ngày không tính trùng giờ | US-12b | Hiếu |

## Quy ước làm việc

Giữ như Sprint 1 ([kickoff-sprint-1.md](kickoff-sprint-1.md), mục "Quy ước làm việc trong Sprint"). Nhắc lại: PR dưới khoảng 400 dòng (US lớn thì tách nhiều PR), test viết trước, không thêm dòng ghi công AI.
