# US-06: Xem, Tìm kiếm Tiếng Việt & Lọc Bảng tin Công khai (Guest & User)

| Mục | Giá trị |
|---|---|
| Module | `reports` |
| Ưu tiên | Must |
| Story point | 3 |
| Sprint | Sprint 1 |
| Phụ trách | Dũng *(read-path bảng tin `reports`)* |
| Phụ thuộc | `US-03`, `US-04`, `US-05` |

## Bối cảnh

Sinh viên mất đồ cần kiểm tra nhanh bảng tin khuôn viên ngay khi mở link (kể cả chưa đăng nhập), gõ từ khóa không dấu như `"thu vien"`, `"vi da"`, `"tai nghe"` và lọc theo danh mục, khu vực, ngày.

## User story

Là khách chưa đăng nhập hoặc sinh viên, tôi muốn tìm kiếm tiếng Việt (có dấu và không dấu) và lọc bảng tin công khai theo loại tin, danh mục, khu vực và khoảng ngày để nhanh chóng phát hiện món đồ của mình.

## Tiêu chí chấp nhận (AC)

1. **Given** bảng tin có đủ các trạng thái `OPEN`, `UNDER_VERIFICATION`, `AWAITING_HANDOVER`, `RESOLVED`, `CLOSED`, `REMOVED` **When** gọi `GET /api/v1/reports` (mặc định `includeResolved=false`) **Then** chỉ trả tin `OPEN` và `UNDER_VERIFICATION` (ẩn hoàn toàn `CLOSED`/`REMOVED`), sắp theo `created_at DESC` có phân trang `page`/`pageSize` (`1..50`).
2. **Given** truyền `includeResolved=true` **When** gọi `GET /api/v1/reports` **Then** trả thêm tin `AWAITING_HANDOVER` và `RESOLVED` (chỉ đọc), vẫn loại bỏ `CLOSED`/`REMOVED`.
3. **Given** tin `FOUND` có tiêu đề `"Ví da đen ở Giảng đường A1"` và mô tả `"Nhặt gần bàn đọc tầng 2"` **When** tìm `q=vi da giang duong` hoặc `q=đồng hồ` / `q=dong ho` **Then** truy vấn chuẩn hóa qua `platform/domain/text_norm.py` (`đ -> d` + NFD) và khớp **AND theo từng từ** trên cột `search_text_ascii` (ghép từ `title`, `public_description`, `case_code`, `masked_identifier`, tên khu vực — **tuyệt đối không tìm trên `secret_verification_note` hay `private_proof_note`**). Khi `q` khớp vào `public_description` mà không khớp `title`, phản hồi điền `PublicReportCard.matchSnippet` (`<= 160` ký tự trích từ `public_description` để UI hiển thị `"Khớp mô tả: ..."`).
4. **Given** lọc kết hợp `type`, `categoryCode`, `zoneCode`, `dateFrom`, `dateTo` **When** gọi API **Then** `dateFrom`/`dateTo` (định dạng `YYYY-MM-DD`) được đổi sang biên ngày `Asia/Ho_Chi_Minh` (`00:00:00+07:00` .. `23:59:59.999+07:00`) quy về UTC lọc trên cột `occurred_at`, trả đúng tập giao kèm `meta` phân trang; nếu `dateFrom > dateTo` hoặc `page`/`pageSize` sai biên trả `400 Bad Request`.
5. **Given** tin `FOUND` đang ở `UNDER_VERIFICATION` **When** hiển thị trên bảng tin công khai **Then** chỉ hiện nhãn `"Đang xác minh"` và **không bao giờ trả hay hiển thị số lượng Claim**.

## Hợp đồng API

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/v1/reports` | Tìm kiếm & lọc bảng tin công khai (Guest & User) |

## Dữ liệu & Luật áp dụng

- `backend/app/modules/reports/domain/feed.py` chuẩn hóa và kiểm định bộ lọc. Nối trong `application/reports.py`, `infrastructure/reports.py` và `presentation/reports.py`. Migration `0006_search_case_code.py` thêm mã hồ sơ viết thường vào cuối văn bản tìm kiếm hiện có. Khi đăng và sửa, lưu mã đúng một lần. Không thêm mã vào đặc trưng so khớp.
- Tìm từng từ theo chuỗi con không dấu. Bỏ dấu câu và khoảng trống, không coi dấu phần trăm hoặc gạch dưới là ký tự đại diện. Trích đoạn chứa từ trong mô tả mà tiêu đề không có. Lọc đến trước đầu ngày tiếp theo theo giờ Việt Nam. Khi trùng thời điểm tạo thì sắp mã định danh giảm dần. Trang vượt phạm vi trả danh sách rỗng kèm tổng.
- Kiểm thử tại `backend/tests/unit/test_feed_policy.py` và `backend/tests/integration/test_feed.py`.

- Tận dụng chỉ mục `idx_reports_public_created (status, created_at DESC)`, `idx_reports_search_trgm` (`GIN pg_trgm` trên `search_text_ascii`), `idx_reports_feed` và `idx_reports_category_zone`.
- Tuân thủ `R2`, `R3`, `R4`, `R8` (`đ -> d`), `R11`.

## Giao diện

- `frontend/src/app/App.tsx` và `App.css` cùng kiểm thử `App.test.tsx` thay màn hình tạm bằng `features/reports/PublicFeed.tsx`, `feed.css` và `PublicFeed.test.tsx`. Lưu tìm kiếm và bộ lọc trên đường dẫn để quay lại từ trang chi tiết. Thay đổi điều kiện đưa về trang đầu. Kiểm thử tích hợp trang chủ `frontend/src/features/auth/AuthPage.test.tsx` bổ sung phản hồi bảng tin rỗng khi kiểm tra đăng xuất ngoại tuyến.

- Màn hình chính chuẩn **Ký Gửi Khuôn Viên** (`docs/ux/ui-ux-spec.md` mục 4.1): thanh lọc trái (Desktop) / thanh chip ngang (Mobile `375px–390px`), nút xóa tìm kiếm `X` truy cập được, đoạn trích `"Khớp mô tả: ..."` từ `matchSnippet`, checkbox `includeResolved`, phân trang, đủ trạng thái skeleton, Cold-Start và Empty State có nút `Xóa bộ lọc` + `Đăng tin báo mất`.

## Kiểm thử (TDD — Viết trước khi code)

- Unit test: chuẩn hóa truy vấn tiếng Việt (`đ/Đ -> d`), khớp AND đa từ, tạo `matchSnippet`, kiểm tra không khớp chuỗi nằm trong `secret_verification_note`/`private_proof_note`, quy đổi biên ngày `UTC+7`.
- Integration test: tổ hợp bộ lọc đa tiêu chí, `includeResolved`, `dateFrom > dateTo -> 400`, kiểm tra Guest không nhận trường bí mật hay `claimCount`.
- Trình duyệt: kiểm tra `390×844` và `1280×768` không tràn ngang, không cắt chữ tên khu vực tiếng Việt.

## Ngoài phạm vi

- Không áp dụng lọc `expires_at` 30 ngày trong v1.0 (thuộc `CR-01` / `US-21`).
