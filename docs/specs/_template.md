# US-xx: Tên user story

<!-- Đổi tên file thành US-xx-ten-ngan.md (tiếng Anh, chữ thường, gạch nối). Xóa các comment khi viết xong. -->

| Mục | Giá trị |
|---|---|
| Module | <!-- Platform / Subjects / Calendar / Plans / Tasks / Cards / Focus / Music / Today --> |
| Ưu tiên | <!-- Must / Should / Could --> |
| Story point | <!-- 1 / 2 / 3 / 5 --> |
| Sprint | <!-- Sprint 1 / 2 / 3 --> |
| Người phụ trách | <!-- GitHub username --> |
| Issue | #<!-- số --> |
| Phụ thuộc | <!-- US hoặc task phải xong trước --> |

## Bối cảnh

<!-- Vì sao cần tính năng này? Người dùng đang gặp vấn đề gì? Tối đa vài câu. -->

## User story

Là học sinh, tôi muốn ... để ...

## Tiêu chí chấp nhận (AC)

<!-- Mỗi AC kiểm thử được trên trình duyệt, viết dạng Given/When/Then. Đánh số để PR tick từng mục. -->

1. **Given** ... **When** ... **Then** ...
2. **Given** ... **When** ... **Then** ...

## API

<!-- Endpoint, request, response, mã lỗi. Phải khớp docs/api/paths/{module}.yaml.
     Không có OwnerId trong request. Lỗi dạng ProblemDetails. Thời gian ISO 8601 UTC.
     Nếu chỉ là trang MVC không có API thì ghi "Không có API". -->

| Method | Đường dẫn | Mô tả |
|---|---|---|
| | | |

## Dữ liệu

<!-- Bảng, cột, ràng buộc, index (OwnerId đứng đầu), hành vi xóa. Phải khớp docs/data/erd.md.
     Có migration thì ghi rõ và gắn label "migration" cho PR. -->

## Giao diện

<!-- Màn hình, thành phần, trạng thái trống / lỗi / loading, responsive (375px), phím tắt.
     Icon lấy từ Bootstrap Icons, không emoji. Trỏ tới mục tương ứng trong docs/ux/ui-ux-spec.md. -->

## Kiểm thử

<!-- Liệt kê test cần viết TRƯỚC khi code. -->

- Unit test (Domain): 
- Test use case với port giả (Application): 
- Integration test hai không gian ẩn danh (nếu có dữ liệu mới): 
- Kiểm tra tay trên trình duyệt: 

## Ngoài phạm vi

<!-- Những gì cố ý KHÔNG làm trong US này để tránh làm lan. -->

-
