# Hướng dẫn hexagonal

Dành cho người mới vào repo và cho AI agent: đặt code ở đâu, được gọi ai, không được gọi ai. Quyết định gốc: [ADR-0001](../adr/0001-hexagonal.md). Luật tầng và ranh giới module (mục 1 và 2) được ép bằng `tests/StudyFlow.Architecture.Tests` trong CI. Các luật còn lại (giờ, `OwnerId`, SQL thô) do review và integration test bảo vệ.

> **Lưu ý về ví dụ.** Các đoạn code dưới đây là **minh họa** theo module Subjects (US-04, lát cắt mẫu đi đủ 4 tầng). Chưa có file nào trong số này trong repo. Khi làm US-04, code thật là chuẩn; nếu khác ví dụ thì sửa tài liệu này trong cùng PR.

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
| Giao diện cần từ bên ngoài (DB, giờ, owner) | Application, thư mục `Ports` | `ISubjectRepository`, `IClock`, `ICurrentOwner` |
| DTO vào/ra | Application | `SubjectDto`, `CreateSubjectRequest` |
| Truy vấn EF, repository, migration | Infrastructure | `SubjectRepository`, `SubjectConfiguration` |
| Controller, view, ViewComponent, JS, CSS | Web | `SubjectsController`, `Subjects/Index.cshtml` |
| Đọc cookie, đặt cookie | Web (hiện thực `ICurrentOwner`) | `CookieCurrentOwner` |

## 4. Ví dụ từng tầng (Subjects)

### Domain

```csharp
namespace StudyFlow.Domain.Modules.Subjects;

public sealed class Subject : BaseEntity
{
    public string Name { get; private set; }
    public string ColorHex { get; private set; }

    public Subject(string name, string colorHex)
    {
        Name = Normalize(name);
        ColorHex = colorHex;
    }

    public static string Normalize(string name) => name.Trim();
}
```

Không có `using` nào của EF hay ASP.NET.

### Application

```csharp
namespace StudyFlow.Application.Modules.Subjects.Ports;

public interface ISubjectRepository
{
    Task<IReadOnlyList<Subject>> ListAsync(CancellationToken ct);
    Task<bool> NameExistsAsync(string name, CancellationToken ct);
    Task AddAsync(Subject subject, CancellationToken ct);
}
```

```csharp
namespace StudyFlow.Application.Modules.Subjects;

public sealed class CreateSubject(ISubjectRepository repo)
{
    public async Task<SubjectDto> HandleAsync(CreateSubjectRequest req, CancellationToken ct)
    {
        var name = Subject.Normalize(req.Name);
        if (await repo.NameExistsAsync(name, ct))
            throw new ConflictException("Tên môn đã tồn tại.");

        var subject = new Subject(name, req.ColorHex);
        await repo.AddAsync(subject, ct);
        return SubjectDto.From(subject);
    }
}
```

Use case không nhận `OwnerId` từ request. `OwnerId` được gán khi lưu, lấy từ `ICurrentOwner` (R1).

### Infrastructure

```csharp
namespace StudyFlow.Infrastructure.Modules.Subjects;

internal sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> b)
    {
        b.ToTable("Subjects");
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.ColorHex).HasColumnType("char(7)").IsRequired();
        b.HasIndex(x => new { x.OwnerId, x.Name }).IsUnique();
    }
}
```

```csharp
internal sealed class SubjectRepository(AppDbContext db) : ISubjectRepository
{
    public async Task<IReadOnlyList<Subject>> ListAsync(CancellationToken ct) =>
        await db.Set<Subject>().OrderBy(s => s.Name).ToListAsync(ct);
    // Global Query Filter đã lọc theo OwnerId, không viết thêm điều kiện.
}
```

### Web

```csharp
namespace StudyFlow.Web.Modules.Subjects;

[ApiController, Route("api/subjects")]
public sealed class SubjectsApiController(CreateSubject create) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Post(CreateSubjectRequest req, CancellationToken ct) =>
        Created(string.Empty, await create.HandleAsync(req, ct));
}
```

Đăng ký module:

```csharp
public static IServiceCollection AddSubjectsModule(this IServiceCollection s)
{
    s.AddScoped<CreateSubject>();
    s.AddScoped<ISubjectRepository, SubjectRepository>();
    return s;
}
```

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
