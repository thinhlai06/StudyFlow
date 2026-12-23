# US-03: Danh mục 8 Loại Đồ & Đồ thị Khoảng cách 8 Khu vực Khuôn viên

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Phụ trách | Hiếu |
| Phụ thuộc | `US-01` |

## Bối cảnh

Để lọc bảng tin chuẩn xác và tính điểm ngữ cảnh Matching (`C_cat`, `C_loc`), hệ thống cần bộ danh mục đồ vật và đồ thị kết nối giữa 8 khu vực khuôn viên đại học chuẩn hóa trong cơ sở dữ liệu.

## User story

Là sinh viên hoặc bộ máy Matching, tôi muốn đọc danh sách danh mục đồ vật và 8 khu vực khuôn viên kèm khoảng cách lân cận để chọn nhanh khi đăng tin và tính độ gần khu vực.

## Tiêu chí chấp nhận (AC)

1. **Given** cơ sở dữ liệu đã chạy migration & seed **When** Guest hoặc User gọi `GET /api/v1/catalog/categories` **Then** trả `200 OK` gồm đúng 8 danh mục, trong đó 3 nhóm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`) có `forceBlurFound = true` và 5 nhóm còn lại `false`.
2. **Given** cơ sở dữ liệu đã seed đồ thị 8 khu vực (`LIBRARY`, `HALL_A1`, `HALL_B1`, `LAB_C`, `CANTEEN`, `DORM`, `SPORTS`, `PARKING_GATE`) **When** gọi `GET /api/v1/catalog/zones` **Then** trả `200 OK` kèm danh sách `adjacentZoneCodes` cho từng khu vực.
3. **Given** `ICampusCatalogPort` được gọi bởi module `matching` **When** truy vấn khoảng cách giữa 2 khu vực **Then** trả `0` (cùng khu → `1.0`), `1` (liền kề → `0.60`), `2` (`0.30`), `>=3` (`0.15`), và `None` nếu một phía là `NULL` (*"Không nhớ rõ khu vực"* → `0.50`).
4. **Given** `ICampusCatalogPort.get_category_affinity(c1, c2)` **When** truyền cặp danh mục **Then** trả `1.0` nếu trùng nhau, `0.50` cho cặp gần (`WALLET_MONEY ↔ DOCUMENTS_CARDS`), `0.30` nếu có `OTHER`, và `0.0` cho các cặp khác nhau rõ ràng.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/catalog/categories` | Danh sách 8 danh mục đồ vật (công khai) |
| GET | `/api/v1/catalog/zones` | Danh sách 8 khu vực khuôn viên kèm khu liền kề (công khai) |

## Dữ liệu & Luật áp dụng

- Bảng `item_categories`, `campus_zones`, `zone_edges` (migration có dữ liệu seed cố định).
- Công bố `ICampusCatalogPort` trong `reports/ports.py` cho `matching`.
- Tuân thủ `R2`, `R8`.

## Giao diện

- Hiển thị dạng chip chạm nhanh 1 lần trên Mobile (`390px`), kèm biểu tượng Lucide tương ứng trong `docs/ux/icon-guidelines.md`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: ma trận khoảng cách 8 khu vực đối xứng, xử lý `zone_code = None` (`0.50`), bảng tương hợp 8×8 danh mục.
- Integration test: kiểm tra 2 endpoint GET trả đúng 8 danh mục và 8 khu vực không cần đăng nhập.

## Ngoài phạm vi

- Không làm giao diện CRUD chỉnh sửa động danh mục hay đồ thị khu vực trên web trong v1.0.
