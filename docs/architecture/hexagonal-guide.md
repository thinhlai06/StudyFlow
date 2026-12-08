# Hướng dẫn hexagonal

Dành cho người mới vào repo và cho AI agent: đặt code ở đâu, được gọi ai, không được gọi ai. Quyết định gốc: [ADR-0001](../adr/0001-hexagonal.md). Luật tầng và ranh giới module (mục 1 và 2) được ép bằng `tests/StudyFlow.Architecture.Tests` trong CI. Các luật còn lại (giờ, `OwnerId`, SQL thô) do review và integration test bảo vệ.

> **Về các ví dụ.** Các đoạn code dưới đây rút gọn từ module Subjects (US-04, lát cắt mẫu đi đủ 4 tầng) đang có trong repo. Code thật trong `src/StudyFlow.*/Modules/Subjects` là chuẩn; nếu khác ví dụ thì sửa tài liệu này trong cùng PR.

## 1. Luật tầng

```
Domain  <--  Application  <--  Infrastructure
                  ^
                  |
                 Web   (tham chiếu Infrastructure chỉ trong Program.cs)
```

| Tầng | Được tham chiếu | Cấm |
|---|---|---|
| `StudyFlow.Domain` | không gì cả | EF Core, ASP.NET, `DateTime.Now`, `DateTime.UtcNow` |
| `StudyFlow.Application` | Domain | EF Core, ASP.NET, Infrastructure, Web |
| `StudyFlow.Infrastructure` | Application, Domain | Web |
| `StudyFlow.Web` | Application (và Infrastructure ở `Program.cs`) | dùng thẳng `AppDbContext` hay repository ở controller |

## 2. Luật module

- Mỗi tầng có `Modules/{Platform, Subjects, Calendar, Plans, Tasks, Cards, Focus, Music, Today}`.
- Module **không tham chiếu thẳng** module khác. Chỉ được dùng thứ nằm trong namespace `StudyFlow.<Tầng>.Modules.<Tên>.Ports` (port và DTO đi kèm). Phần còn lại của module là riêng tư.
- Mỗi module tự đăng ký DI bằng `AddXxxModule()`. Không sửa `Program.cs`.
- Không khai báo `DbSet` thủ công: dùng `Set<T>()`, mỗi bảng một `IEntityTypeConfiguration` trong thư mục module. `AppDbContext` nạp bằng `ApplyConfigurationsFromAssembly`.

Hệ quả với giao diện: ViewComponent dùng chung (SubjectPicker, widget Hôm nay) được gọi **theo tên trong Razor**; chỉ khi module khác phải tham chiếu kiểu C# của nó thì kiểu đó mới phải nằm trong `...Ports` (xem [module-map.md](module-map.md)).

## 3. Làm gì đặt ở đâu

| Cần làm | Đặt ở | Ví dụ |
|---|---|---|
| Entity, value object, quy tắc nghiệp vụ thuần | Domain | `Subject`, `Sm2Scheduler`, `LearningDay` |
| Một thao tác của người dùng (use case) | Application | `CreateSubject`, `ListSubjects` |
| Giao diện cần từ bên ngoài (DB, giờ, owner) | Application. Port **dùng chung giữa module**: thư mục `Ports`. Port **riêng của module** (như kho lưu): ngay trong thư mục module | `ISubjectLookup` (Ports), `ISubjectRepository` (riêng), `IClock`, `ICurrentOwner` |
| DTO vào/ra | Application | `SubjectDto`, `SubjectInput` |
| Truy vấn EF, repository, migration | Infrastructure | `SubjectRepository`, `SubjectConfiguration` |
| Controller, view, ViewComponent, JS, CSS | Web | `SubjectsApiController`, `Modules/Subjects/Views/Subjects/Index.cshtml`, `subjects.js` |
| Đọc cookie, đặt cookie | Web (hiện thực `ICurrentOwner`) | `CookieCurrentOwner` |

## 4. Ví dụ từng tầng (Subjects)

### Domain

Thuần C#: quy tắc nghiệp vụ không cần DB hay ASP.NET. Hàm kiểm tra trả lời lỗi (hoặc `null`) để Application gom lỗi theo từng trường.

```csharp
namespace StudyFlow.Domain.Modules.Subjects;

public sealed class Subject : BaseEntity
{
    public Subject(string name, string colorHex) { Name = name; ColorHex = colorHex; }

    public string Name { get; private set; } = string.Empty;
    public string ColorHex { get; private set; } = string.Empty;

    // NFC, cắt và gộp khoảng trắng, chặn rỗng, quá 100 ký tự, ký tự điều khiển.
    public static string? NormalizeName(string? input, out string normalized) { /* ... */ }

    public void Rename(string name) { /* ném ArgumentException nếu sai */ }
    public void ChangeColor(string colorHex) { /* chỉ nhận 8 màu của SubjectPalette */ }
}
```

### Application

Use case là một lớp nhỏ, một `HandleAsync`. Chỉ biết port, không biết EF. Lỗi nghiệp vụ là ngoại lệ dùng chung (`NotFoundException`, `ConflictException`, `ValidationFailedException`); Web chuyển thành ProblemDetails.

```csharp
namespace StudyFlow.Application.Modules.Subjects;

// Port riêng của module (không ở Ports): chỉ module này dùng. Các phương thức ghi tự lưu.
public interface ISubjectRepository
{
    Task<IReadOnlyList<Subject>> ListAsync(CancellationToken cancellationToken);
    Task<Subject?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Subject subject, CancellationToken cancellationToken);
    // UpdateAsync, DeleteAsync tương tự
}

public sealed class CreateSubject(ISubjectRepository subjects)
{
    public async Task<SubjectDto> HandleAsync(SubjectInput input, CancellationToken cancellationToken)
    {
        var (name, color) = SubjectRules.Validate(input);                       // 400, lỗi theo trường
        SubjectRules.EnsureNameIsFree(await subjects.ListAsync(cancellationToken), name, exceptId: null); // 409
        var subject = new Subject(name, color);
        await subjects.AddAsync(subject, cancellationToken);
        return new SubjectDto(subject.Id, subject.Name, subject.ColorHex, 0, 0, 0);
    }
}
```

Port **công khai** cho module khác nằm ở `...Modules.Subjects.Ports` (`ISubjectLookup`, `ISubjectUsageSource`, `SubjectRef`); module khác chỉ được dùng những kiểu này.

### Infrastructure

Cấu hình EF một bảng một file; repository dùng `db.Set<T>()` (không có `DbSet` thủ công). Global Query Filter của `AppDbContext` đã lọc theo chủ sở hữu (R1), nên repository không bao giờ nhận `ownerId`.

```csharp
namespace StudyFlow.Infrastructure.Modules.Subjects;

internal sealed class SubjectRepository(AppDbContext db) : ISubjectRepository
{
    public async Task AddAsync(Subject subject, CancellationToken cancellationToken)
    {
        db.Set<Subject>().Add(subject);
        await SaveAsync(cancellationToken);
    }

    // Mẫu dịch lỗi chỉ mục UNIQUE (PostgreSQL SQLSTATE 23505) thành ConflictException, để Application
    // không phải biết EF hay Npgsql. Đây là lưới an toàn khi hai request cùng qua bước kiểm tên.
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException(ISubjectRepository.DuplicateNameMessage);
        }
    }
}
```

### Web

Controller mỏng: nhận DTO, gọi đúng một use case, trả kết quả. Không có `ownerId` ở bất kỳ đâu.

```csharp
namespace StudyFlow.Web.Modules.Subjects;

[ApiController]
[Route("api/subjects")]
public sealed class SubjectsApiController(CreateSubject createSubject /* , ... */) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Create([FromBody] SubjectInput input, CancellationToken cancellationToken)
    {
        var created = await createSubject.HandleAsync(input, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
```

Đăng ký DI: mỗi module tự đăng ký, không sửa `Program.cs`. Phần Infrastructure đăng ký repository và port công khai; phần Web đăng ký use case và `NavItem`:

```csharp
// Infrastructure/Modules/Subjects/SubjectsModule.cs
public static IServiceCollection AddSubjectsModule(this IServiceCollection services)
{
    services.AddScoped<ISubjectRepository, SubjectRepository>();
    services.AddScoped<ISubjectLookup, SubjectLookup>();
    return services;
}

// Web/Modules/Subjects/SubjectsModule.cs
public static IServiceCollection AddSubjectsModule(this IServiceCollection services)
{
    services.AddScoped<CreateSubject>(); /* ListSubjects, GetSubject, UpdateSubject, DeleteSubject */
    return services.AddSingleton(new NavItem("subjects", "Môn học", "journal-text", "/mon-hoc", 70));
}
```

### ViewComponent dùng chung

`SubjectPicker` ở `Web/Modules/Subjects`, view đặt ở `Views/Shared/Components/SubjectPicker/Default.cshtml` để module khác nhúng được (cách tìm view theo module chỉ áp cho controller của chính module). Module khác gọi theo tên: `<vc:subject-picker name="subjectId" selected="@Model.SubjectId" />` và thêm `<partial name="_SubjectPickerAssets" />` vào `Scripts` (xem [components.md](../ux/components.md)).

## 4b. Quy trình thêm một CRUD

Thứ tự bắt buộc (khớp quy trình ở [AGENTS.md](../../AGENTS.md)), lấy Subjects làm mẫu:

1. **Spec** `docs/specs/US-xx-*.md`: AC, API, dữ liệu, giao diện, kiểm thử.
2. **Hợp đồng trước code:** OpenAPI (`docs/api/paths/{module}.yaml`, `schemas`), ERD và data dictionary nếu có bảng mới (một PR một migration).
3. **Test đỏ:** Domain.Tests (quy tắc thuần), Application.Tests (use case với repository giả), Integration.Tests (hai không gian ẩn danh cho R1, hành vi xóa, trùng đồng thời). Chạy và xác nhận chúng đỏ đúng lý do.
4. **Domain:** entity, quy tắc, hằng số.
5. **Application:** port (riêng và công khai), DTO, use case; lỗi bằng ngoại lệ dùng chung.
6. **Infrastructure:** cấu hình EF, repository (kể cả dịch lỗi trùng chỉ mục), hiện thực port công khai, `AddXxxModule()`.
7. **Web:** API controller, trang Razor, JS dùng `textContent`, CSS riêng của module; kiểm tay trên trình duyệt từ 1024px.

## 5. Quy ước đặt tên

| Loại | Quy ước | Ví dụ |
|---|---|---|
| Namespace | `StudyFlow.<Tầng>.Modules.<Module>[.Ports]` | `StudyFlow.Application.Modules.Cards.Ports` |
| Port | `I` + danh từ | `IStudyLogService`, `ICurrentOwner` |
| Use case | động từ + đối tượng | `CreateSubject`, `ReviewCard` |
| Cấu hình EF | `<Entity>Configuration` | `CardConfiguration` |
| Repository | `<Entity>Repository` | `DeckRepository` |
| Endpoint | `/api/<danh-từ-số-nhiều>` | `/api/subjects` |
| Bảng, cột | PascalCase, số nhiều | `CalendarEvents.StartUtc` |

## 6. Quy tắc dễ phạm lỗi

- `OwnerId` chỉ đến từ `ICurrentOwner`. Không có tham số `ownerId` trong controller, request hay use case.
- Giờ lấy từ `IClock`; ngày học dùng `LearningDay.From(utc, tz)`. Không gọi `DateTime.Now` và `DateTime.UtcNow` ngoài `SystemClock`.
- Cần dữ liệu của module khác: xin port công khai của module đó, không tự truy vấn bảng của họ. Chưa có port thì dừng và hỏi chủ module (xem [module-map.md](module-map.md)).
- Không dùng `IgnoreQueryFilters` hay SQL thô khi chưa có Thịnh duyệt.
- Không ghi file ra đĩa.

## 7. Phần nền dùng chung (S0-11)

Đã có trong repo, module chỉ dùng, không sửa (thuộc Thịnh):

| Thành phần | Nơi |
|---|---|
| `BaseEntity` (Id uuid v7, OwnerId, CreatedAt, UpdatedAt), `LearningDay.From(utc, tz)` | `StudyFlow.Domain.SharedKernel` |
| `ICurrentOwner`, `IClock`, `IUnitOfWork` | `StudyFlow.Application.Modules.Platform.Ports` |
| `AppDbContext`: Global Query Filter theo OwnerId, gán OwnerId và thời điểm khi lưu, chặn đổi OwnerId | `StudyFlow.Infrastructure.Persistence` |
| Khóa ngoại **giữa các module** (SubjectId, PlanId, TaskId) | `Persistence/CrossModuleRelationships.cs`, không đặt trong thư mục module để không vi phạm luật ranh giới |
| Quét và gọi mọi `AddXxxModule()` | `ModuleRegistration.AddStudyFlowModules(...)`, gọi một lần ở `Program.cs` |

Cách thêm bảng mới: entity kế thừa `BaseEntity` trong `Domain/Modules/<Tên>`, một `IEntityTypeConfiguration<T>` trong `Infrastructure/Modules/<Tên>` (không tham chiếu kiểu của module khác; khóa ngoại sang module khác xin Thịnh thêm vào `CrossModuleRelationships`), rồi `dotnet ef migrations add <Tên> --project src/StudyFlow.Infrastructure --startup-project src/StudyFlow.Web --output-dir Persistence/Migrations`. Một PR một migration, dán nhãn `migration`, không sửa migration đã merge. `ICurrentOwner` do Web hiện thực bằng `CookieCurrentOwner` (đọc cookie `studyflow_owner`, US-02); `NoCurrentOwner` chỉ còn là mặc định khi chạy ngoài Web (không có không gian: truy vấn trả rỗng, ghi bị từ chối).

## 8. Làm khi phần nền chưa xong

Nhờ port, có thể viết Domain và Application trước với bản giả (fake) trong `Application.Tests`, rồi nối Infrastructure sau. Ví dụ: làm UI ôn thẻ với `Sm2Scheduler` giả khi lõi SM-2 chưa merge.

Nếu mô hình repository riêng cho từng bảng quá nặng, ADR-0001 cho phép use case dùng port `IAppDbContext` (phương án dự phòng). Đổi sang hướng này cần ADR mới.
