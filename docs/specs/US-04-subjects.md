# US-04: Môn học (lát cắt mẫu đi đủ 4 tầng)

| Mục | Giá trị |
|---|---|
| Module | Subjects |
| Ưu tiên | Must |
| Story point | 2 |
| Sprint | Sprint 1 |
| Người phụ trách | thinhlai06 (Thịnh) |
| Issue | #37 |
| Phụ thuộc | US-02 (`ICurrentOwner` thật, bộ chuyển ngoại lệ thành ProblemDetails) |

## Bối cảnh

Lịch, việc, bộ thẻ, Pomodoro và thống kê đều phân loại theo môn. Module Subjects là nguồn duy nhất của cách phân loại đó, nên US-11, 21, 27, 28 đều chờ nó. Đây cũng là **lát cắt mẫu**: làm trọn Domain, Application, Infrastructure, Web cho một bảng đơn giản để ba người còn lại sao chép cách đặt file, tên, kiểu test. Hạn: xong trước cuối Ngày 4.

## User story

Là học sinh, tôi muốn tạo các môn học/nhãn có màu riêng để lịch, việc cần làm, bộ thẻ và thời gian học đều dùng chung một cách phân loại.

## Quyết định đã chốt trong spec

| Điểm | Quyết định |
|---|---|
| Bảng màu | 8 màu cố định ở [design-tokens.md](../ux/design-tokens.md), mục "Bảng màu môn học": `#2563EB`, `#DB2777`, `#059669`, `#D97706`, `#7C3AED`, `#DC2626`, `#0891B2`, `#65A30D` (lưu màu sáng, viết hoa). Đặt trong Domain thành hằng số `SubjectPalette`; server từ chối màu ngoài bảng (`400`, lỗi ở `colorHex`). Chế độ Tối đổi màu ở client, DB không lưu. |
| Chuẩn hóa tên | Thứ tự: chuẩn hóa Unicode về dạng NFC, cắt khoảng trắng hai đầu, gộp mọi dãy khoảng trắng bên trong thành một dấu cách. Từ chối chuỗi rỗng, dài trên 100 ký tự, hoặc chứa ký tự điều khiển hay NUL. NFC cần vì bàn phím macOS có thể gửi chữ có dấu dạng tổ hợp. |
| Trùng tên | So sánh sau chuẩn hóa, **không phân biệt hoa thường** (`OrdinalIgnoreCase`): "Toán" và "toán" là trùng, "Toan" và "Toán" là khác. Kiểm ở Application (đọc tên các môn của không gian rồi so trong bộ nhớ). Chỉ mục `UNIQUE (OwnerId, Name)` ở DB là lưới an toàn cho trùng đúng từng ký tự; vi phạm chỉ mục thì trả `409` như trên. Không thêm migration. |
| Thứ tự danh sách | Theo tên, không phân biệt hoa thường, theo văn hóa `vi-VN` ("Anh", "Địa lý", "Hóa", "Toán"). Sắp trong bộ nhớ ở Application để kết quả không phụ thuộc collation của PostgreSQL. |
| Trần số môn | Không đặt (R9 không liệt kê môn). US-07 xét sau. |
| Số liệu trong danh sách | `taskCount`, `cardCount`, `studyMinutes` **không do Subjects tự truy vấn** bảng của module khác. Subjects công bố port `ISubjectUsageSource`; module Tasks, Cards, Focus mỗi nơi hiện thực port này cho dữ liệu của mình. Chưa có nguồn nào thì trả `0`. |
| Tạo nhanh | Dùng chính `POST /api/subjects`. Màu: client chọn màu đầu tiên trong bảng chưa có môn nào dùng, hết thì quay vòng theo số môn hiện có. |

## Tiêu chí chấp nhận (AC)

1. **Given** không gian chưa có môn **When** mở `/mon-hoc` **Then** thấy trạng thái trống ("Chưa có môn học", gợi ý, nút "Thêm môn").
2. **Given** modal thêm môn **When** nhập tên hợp lệ, chọn một trong 8 màu rồi lưu **Then** môn xuất hiện trong danh sách không tải lại trang, kèm chấm màu, tên, số việc, số thẻ, số giờ học (ban đầu 0).
3. **Given** tên rỗng hoặc chỉ khoảng trắng, hoặc dài hơn 100 ký tự, hoặc màu ngoài bảng **When** lưu **Then** hiện lỗi dưới đúng ô (`invalid-feedback`), không tạo môn.
4. **Given** đã có môn "Toán" **When** thêm "toán" hoặc " Toán " **Then** báo "Môn này đã có", không tạo; thêm "Toan" thì được.
5. **Given** một môn **When** sửa tên hoặc màu **Then** danh sách cập nhật; đổi sang tên của môn khác bị chặn như AC 4; giữ nguyên tên của chính nó thì không bị coi là trùng.
6. **Given** ô chọn môn (SubjectPicker) trong một form bất kỳ **When** gõ một tên chưa có rồi nhấn Enter **Then** môn mới được tạo (màu theo quy tắc ở bảng quyết định) và được chọn luôn; gõ tên đã có (không phân biệt hoa thường) thì chọn môn đó, không tạo trùng.
7. **Given** môn đang có việc, thẻ hoặc giờ học gắn vào **When** bấm Xóa **Then** modal xác nhận nêu rõ hệ quả ("12 việc và 3 bộ thẻ sẽ chuyển về Không gắn môn", lấy số từ danh sách), nút "Hủy" nhận focus trước.
8. **Given** xác nhận xóa **When** hoàn tất **Then** môn biến mất; các sự kiện, Plan, việc, bộ thẻ và **StudyLog** từng gắn môn vẫn còn với `SubjectId = NULL` (StudyLog không bao giờ bị xóa theo, R4).
9. **Given** hai không gian ẩn danh **When** A tạo môn **Then** B không thấy trong danh sách, không đọc, sửa hay xóa được theo `id` (`404`); B tạo môn cùng tên với A vẫn được.
10. **Given** danh sách môn **When** có nguồn số liệu (Cards, Focus, về sau Tasks) **Then** mỗi môn hiện đúng số việc, số thẻ (thẻ thuộc các bộ gắn môn đó) và số giờ học (tổng phút StudyLog chia 60, hiển thị "1 giờ 25 phút" hoặc "40 phút").

## API

Khớp [paths/subjects.yaml](../api/paths/subjects.yaml) và [schemas/subjects.yaml](../api/schemas/subjects.yaml), không đổi hợp đồng.

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/subjects` | Tất cả môn của không gian, sắp theo tên, kèm số liệu. |
| POST | `/api/subjects` | Tạo môn. `201` kèm `Location`. `400` dữ liệu sai, `409` trùng tên. |
| GET | `/api/subjects/{id}` | Xem một môn. `404` nếu không có hoặc thuộc không gian khác. |
| PUT | `/api/subjects/{id}` | Sửa tên, màu. `400`, `404`, `409`. |
| DELETE | `/api/subjects/{id}` | Xóa. `204`, hoặc `404`. |

Khi làm, bổ sung mô tả `colorHex` trong [schemas/subjects.yaml](../api/schemas/subjects.yaml): "một trong 8 màu của bảng màu môn" (hợp đồng chỉ nêu mẫu hex).

### Port công khai của module

Đặt ở `StudyFlow.Application.Modules.Subjects.Ports`. **Chữ ký chốt ở đây**, các module khác dựa vào ngay từ Ngày 1; muốn đổi thì báo ở Daily.

```csharp
public sealed record SubjectRef(Guid Id, string Name, string ColorHex);

/// Tra cứu môn trong không gian hiện tại (Global Query Filter đã lọc theo chủ sở hữu).
public interface ISubjectLookup
{
    /// Dùng để kiểm SubjectId do client gửi: khóa ngoại chỉ kiểm tồn tại, không kiểm chủ sở hữu (R1).
    Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct);

    /// Trả các môn có trong danh sách id; id không có (hoặc của không gian khác) thì vắng mặt trong kết quả.
    Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct);
}

public enum SubjectUsageKind { Tasks, Cards, StudyMinutes }

/// Module khác hiện thực để Subjects hiện số liệu mà không đọc bảng của họ. Mỗi nguồn trả toàn bộ môn có dữ liệu.
public interface ISubjectUsageSource
{
    SubjectUsageKind Kind { get; }
    Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct);
}
```

Ai hiện thực `ISubjectUsageSource`: Cards (`Kind = Cards`, đếm thẻ qua `Decks.SubjectId`) ở US-21; Focus (`Kind = StudyMinutes`, tổng `Minutes` theo `SubjectId`) ở US-27; Tasks (`Kind = Tasks`) ở US-18 (Sprint 2). Mỗi module đăng ký hiện thực trong `AddXxxModule()` của Infrastructure. Cập nhật [module-map.md](../architecture/module-map.md) (đổi `ISubjectLookup` từ "đề xuất" thành "đã chốt", thêm `ISubjectUsageSource`).

## Dữ liệu

- Bảng `Subjects` đã có (S0-11): `Name varchar(100)`, `ColorHex char(7)`, `UNIQUE (OwnerId, Name)`. **Không có migration mới.**
- Khóa ngoại `SubjectId` ở các bảng khác là `SET NULL` (đã có ở `CrossModuleRelationships`); AC 8 kiểm chứng điều này.
- Chuẩn hóa tên ở Domain (`Subject.NormalizeName`), kiểm trùng ở Application, chỉ mục ở DB.

## Giao diện

Màn hình `/mon-hoc` ([ui-ux-spec.md](../ux/ui-ux-spec.md), mục "Môn học") và thành phần `SubjectPicker` ([components.md](../ux/components.md)).

- Danh sách: chấm màu, tên, "12 việc", "3 bộ thẻ" hiển thị bằng số thẻ, "5 giờ 20 phút". Nút "Thêm môn" ở đầu trang, mỗi dòng có Sửa và Xóa (nút icon đủ 44px, có `aria-label`).
- Modal thêm/sửa: ô tên (nhãn "Tên môn (bắt buộc)"), lưới 8 màu chọn bằng nút radio có nhãn truy cập tên màu ("Xanh dương"), nút Lưu và Hủy.
- Modal xóa: theo [components.md](../ux/components.md), mục "Hộp thoại xác nhận".
- Ba trạng thái: đang tải (khung xương), trống, lỗi tải (alert kèm "Thử lại"); lỗi ghi hiện toast lỗi không tự tắt.
- **SubjectPicker** là ViewComponent công khai, gọi theo tên trong Razor: `<vc:subject-picker name="subjectId" selected="@Model.SubjectId" />`. Sinh một ô nhập ẩn `name` giữ id môn (rỗng là "Không gắn môn") và bắn sự kiện `sf:subject-change` (`detail: { id, name, colorHex }`) khi đổi. Hành vi bàn phím theo components.md. Có đủ trạng thái đang tải, trống ("Gõ tên để tạo môn đầu tiên"), lỗi.
- Màu môn chỉ là chấm, dải, nền; tên môn luôn có chữ. Bảng đổi màu sáng sang tối đặt trong `wwwroot/subjects/subjects.css`.
- File: `Modules/Subjects/Views/...`, `wwwroot/subjects/subjects.js`, `subject-picker.js`, `subjects.css`. JS dùng `textContent`, không `innerHTML` với tên môn.

## Mẫu để cả nhóm làm theo

Cấu trúc file (tên là chuẩn của repo; các module khác dùng cùng khuôn):

```
Domain/Modules/Subjects/        Subject.cs  SubjectPalette.cs
Application/Modules/Subjects/   CreateSubject.cs UpdateSubject.cs DeleteSubject.cs ListSubjects.cs GetSubject.cs
                                SubjectDto.cs SubjectInput.cs
Application/Modules/Subjects/Ports/  ISubjectRepository.cs ISubjectLookup.cs ISubjectUsageSource.cs
Infrastructure/Modules/Subjects/    SubjectConfiguration.cs SubjectRepository.cs SubjectLookup.cs SubjectsModule.cs
Web/Modules/Subjects/           SubjectsController.cs (trang)  SubjectsApiController.cs  SubjectPickerViewComponent.cs
                                SubjectsModule.cs  Views/
tests/ Domain.Tests  Application.Tests  Integration.Tests (mỗi nơi một thư mục Subjects)
```

Khi xong, sửa [hexagonal-guide.md](../architecture/hexagonal-guide.md): bỏ lưu ý "chưa có file nào trong số này" và thay các ví dụ bằng code thật nếu khác; thêm mục "Quy trình thêm một CRUD" ngắn (thứ tự: spec, OpenAPI, test đỏ, Domain, Application, Infrastructure, Web).

## Kiểm thử

Viết trước, thấy đỏ rồi mới code.

- Unit test (Domain): `Subject.NormalizeName` (NFC so với NFD của "Toán", cắt và gộp khoảng trắng, NUL và ký tự điều khiển, rỗng, 100 so với 101 ký tự); `SubjectPalette.IsValid` (đủ 8 màu, chữ thường vẫn nhận và chuẩn hóa thành chữ hoa, màu lạ bị từ chối).
- Test use case với port giả (Application): tạo thành công; trùng tên khác hoa thường, khác dạng NFC/NFD thì `ConflictException`; màu sai thì `ValidationFailedException`; sửa giữ nguyên tên của chính nó; sửa sang tên của môn khác thì Conflict; xóa môn không có thì `NotFoundException`; danh sách gộp số liệu từ nhiều `ISubjectUsageSource` giả, và trả `0` khi không có nguồn; thứ tự `vi-VN` ("Anh", "Địa lý", "Hóa", "Toán").
- Integration test hai không gian ẩn danh (bắt buộc, R1): A tạo môn, B không thấy trong `GET`, `GET/PUT/DELETE /api/subjects/{id của A}` từ B đều `404`; B tạo cùng tên với A thành công; `ISubjectLookup.ExistsAsync(id của A)` ở không gian B là `false`.
- Integration test hành vi xóa (AC 8): thêm trực tiếp một `StudyLog` và một `Deck` có `SubjectId`, xóa môn qua API, đọc lại thấy cả hai còn và `SubjectId` là `NULL`.
- Integration test trùng đúng từng ký tự do hai request đồng thời: một `201`, một `409`, không `500`.
- Kiểm tra tay: modal thêm, sửa, xóa; tạo nhanh trong SubjectPicker (cần một form đã nhúng nó, dùng trang thử hoặc form của US-11 khi có); chuyển Sáng/Tối (khi US-09 có) thấy chấm màu đổi; tab bàn phím qua danh sách và modal; không lỗi Console.

## Ngoài phạm vi

- Trần số môn, rate limit (US-07); sắp xếp tay hoặc kéo thả thứ tự môn.
- Bảng màu tùy chọn ngoài 8 màu; môn con hoặc nhóm môn.
- Nguồn số liệu `Tasks` (US-18) và hiện thực `ISubjectUsageSource` của Cards, Focus (US-21, US-27).
- Trang thống kê theo môn (US-39).
