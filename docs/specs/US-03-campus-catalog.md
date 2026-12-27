# US-03: Danh mục 8 Loại Đồ & Đồ thị Khoảng cách 8 Khu vực Khuôn viên

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Phụ trách | Quang Anh *(sub-task module `reports`)* |
| Phụ thuộc | `US-01` |

## Bối cảnh

Để lọc bảng tin chuẩn xác và tính điểm ngữ cảnh Matching (`C_cat`, `C_loc`), hệ thống cần bộ danh mục đồ vật và đồ thị kết nối giữa 8 khu vực khuôn viên đại học chuẩn hóa trong cơ sở dữ liệu ngay từ lúc migration chạy.

## User story

Là sinh viên hoặc bộ máy Matching, tôi muốn đọc danh sách danh mục đồ vật và 8 khu vực khuôn viên kèm khoảng cách lân cận để chọn nhanh khi đăng tin và tính độ gần khu vực.

## Tiêu chí chấp nhận (AC)

1. **Given** cơ sở dữ liệu đã chạy Alembic data migration idempotent (`ON CONFLICT DO NOTHING`) **When** Guest hoặc User gọi `GET /api/v1/catalog/categories` **Then** trả `200 OK` gồm đúng 8 danh mục theo `sortOrder`, trong đó 3 nhóm nhạy cảm (`ELECTRONICS`, `WALLET_MONEY`, `DOCUMENTS_CARDS`) có `forceBlurFound = true` và 5 nhóm còn lại (`KEYS`, `BAGS_BACKPACKS`, `BOOKS_STATIONERY`, `CLOTHING_ACCESSORIES`, `OTHER`) có `forceBlurFound = false`.
2. **Given** cơ sở dữ liệu đã gieo sẵn đồ thị 8 khu vực và bảng `zone_edges` đối xứng 2 chiều `(A, B)` & `(B, A)` **When** gọi `GET /api/v1/catalog/zones` **Then** trả `200 OK` gồm đúng 8 khu vực chuẩn theo bảng bên dưới kèm `adjacentZoneCodes` (các khu `hop_distance = 1`).
3. **Given** `ICampusCatalogPort.get_zone_distance(z1, z2)` được gọi bởi module `matching` **When** truy vấn khoảng cách giữa 2 khu vực **Then** trả `0` (cùng khu → `1.0`), `1` (liền kề → `0.60`), `2` (`0.30`), `>= 3` (`0.15`), và `None` nếu một phía là `NULL` (*"Không nhớ rõ khu vực"* → `0.50`).
4. **Given** `ICampusCatalogPort.get_category_affinity(c1, c2)` **When** truyền cặp danh mục bất kỳ **Then** áp dụng đúng hàm xác định: `c1 == c2 -> 1.0`; `{c1, c2} == {"WALLET_MONEY", "DOCUMENTS_CARDS"} -> 0.50`; `c1 != c2` và `"OTHER" in {c1, c2} -> 0.30`; mọi cặp khác → `0.0`.

## Dữ liệu Chuẩn Bắt buộc (Gieo qua Alembic Data Migration)

### 8 Danh mục Đồ vật (`item_categories`)
1. `ELECTRONICS` — Thiết bị điện tử (`force_blur_found = true`)
2. `WALLET_MONEY` — Ví & Tiền mặt (`force_blur_found = true`)
3. `DOCUMENTS_CARDS` — Giấy tờ & Thẻ sinh viên (`force_blur_found = true`)
4. `KEYS` — Chìa khóa & Thẻ từ (`false`)
5. `BAGS_BACKPACKS` — Ba lô & Túi xách (`false`)
6. `BOOKS_STATIONERY` — Sách vở & Dụng cụ học tập (`false`)
7. `CLOTHING_ACCESSORIES` — Đồ cá nhân & Phụ kiện (`false`)
8. `OTHER` — Đồ vật khác (`false`)

### Đồ thị Chuẩn 8 Khu vực Khuôn viên (`campus_zones` & `zone_edges`, `hop_distance = 1`)

| `sortOrder` | `code` | Tên tiếng Việt (`name`) | Khu vực liền kề (`hop_distance = 1`) |
|---:|---|---|---|
| 1 | `LIBRARY` | Thư viện Trung tâm | `HALL_A1`, `HALL_B1`, `CANTEEN` |
| 2 | `HALL_A1` | Giảng đường A1 | `LIBRARY`, `HALL_B1`, `LAB_C`, `PARKING_GATE` |
| 3 | `HALL_B1` | Giảng đường B1 | `LIBRARY`, `HALL_A1`, `LAB_C`, `CANTEEN` |
| 4 | `LAB_C` | Khu Phòng Lab C | `HALL_A1`, `HALL_B1`, `SPORTS` |
| 5 | `CANTEEN` | Căng tin Trung tâm | `LIBRARY`, `HALL_B1`, `DORM`, `SPORTS` |
| 6 | `DORM` | Ký túc xá | `CANTEEN`, `SPORTS`, `PARKING_GATE` |
| 7 | `SPORTS` | Khu Thể thao & Sân tập | `LAB_C`, `CANTEEN`, `DORM` |
| 8 | `PARKING_GATE` | Nhà xe & Cổng trường | `HALL_A1`, `DORM` |

*(Khoảng cách ngắn nhất `hop_distance >= 2` tính bằng BFS trên đồ thị liên thông vô hướng trên và lưu sẵn đối xứng cả hai chiều trong `zone_edges` hoặc tính xác định tại `LocationGraph`.)*

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/catalog/categories` | Danh sách 8 danh mục đồ vật (công khai) |
| GET | `/api/v1/catalog/zones` | Danh sách 8 khu vực khuôn viên kèm khu liền kề (công khai) |

## Dữ liệu & Luật áp dụng

- `0003_catalog.py` gieo 13 cạnh kề theo cả hai chiều. `LocationGraph` tính trước khoảng cách bằng BFS cho mỗi tập dữ liệu nạp từ cơ sở dữ liệu. Khoảng cách xa nhất của bản đồ chuẩn là 2. Kiểm thử đường dài 3 bước dùng đồ thị riêng. US-09 quy đổi khoảng cách thành điểm.
- Trong `backend/app/modules/reports/`, dùng `catalog.py` ở từng lớp domain, application, infrastructure và presentation. Nối bộ đọc tại `composition_root.py`. `get_category` trả `None` khi không tìm thấy. Danh mục tương hợp gồm các mã có điểm dương, theo thứ tự hiển thị. Hai API và danh sách lân cận cùng sắp theo `sortOrder` tăng dần.

- Migration tạo bảng `item_categories`, `campus_zones`, `zone_edges` (kèm `FK ON DELETE CASCADE` & `CHECK (from_zone_code <> to_zone_code)`) và gieo dữ liệu chuẩn idempotent.
- Công bố `ICampusCatalogPort` (`get_category`, `get_category_affinity`, `get_compatible_category_codes`, `get_zone_distance`) trong `reports/ports.py`.
- Tuân thủ `R2`, `R8`.

## Giao diện

- `frontend/src/features/reports/CatalogFields.tsx` và `catalog.css` cung cấp bộ chọn dùng lại cho biểu mẫu đăng tin. Trang chủ dùng hai bộ lọc danh mục và khu vực của [bảng tin US-06](US-06-public-feed-search.md). Lựa chọn lọc nằm trong URL. Quy tắc che mờ và danh sách khu liền kề được cung cấp qua API danh mục và khu vực.

- Hiển thị dạng chip chạm nhanh 1 lần trên Mobile (`375px–390px`), kèm đúng 1 biểu tượng Lucide duy nhất cho mỗi danh mục theo `docs/ux/icon-guidelines.md`.

## Kiểm thử (TDD — Viết trước khi code)

- Trình duyệt: chọn danh mục và khu vực trên bảng tin, kiểm tra tham số URL. Trên biểu mẫu đăng tin, dùng chuột và bàn phím chọn từng nhóm, kiểm tra đủ tám danh mục, tám khu vực và tùy chọn không nhớ khu vực khi báo mất.

- Unit test: tính đối xứng đồ thị 8 khu vực (`d(A,B) == d(B,A)`), đủ các mức `0/1/2/3`, xử lý `zone_code = None` (`0.50`), bảng tương hợp 8×8 danh mục (gồm `OTHER <-> OTHER = 1.0`, `OTHER <-> KEYS = 0.30`, `WALLET_MONEY <-> DOCUMENTS_CARDS = 0.50`).
- Integration test: kiểm tra migration idempotent (chạy lại không lỗi) và 2 endpoint GET trả đúng 8 danh mục và 8 khu vực không cần đăng nhập.

## Ngoài phạm vi

- Không làm giao diện CRUD chỉnh sửa động danh mục hay đồ thị khu vực trên web trong v1.0.
