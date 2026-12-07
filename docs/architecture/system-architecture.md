# Kiến trúc hệ thống

Ba mức nhìn theo C4: bối cảnh (ai và hệ thống nào dùng StudyFlow), container (các khối chạy được), component (các tầng và module bên trong). Sơ đồ vẽ bằng Mermaid `flowchart` để GitHub hiển thị trực tiếp.

Quyết định đứng sau: [ADR-0001](../adr/0001-hexagonal.md) đến [ADR-0010](../adr/0010-youtube-music.md). Luật tầng chi tiết: [hexagonal-guide.md](hexagonal-guide.md).

## Mức 1. Bối cảnh

```mermaid
flowchart LR
    U["Học sinh"]
    S["StudyFlow"]
    DB[("PostgreSQL Neon")]
    YT["YouTube"]
    GH["GitHub Actions"]
    RD["Render"]

    U -- "HTTPS" --> S
    S -- "Npgsql, TLS" --> DB
    U -- "nhúng trình phát" --> YT
    S -- "oEmbed lấy tiêu đề" --> YT
    GH -- "build, test, deploy" --> RD
    RD -- "chạy" --> S
```

- Người dùng duy nhất là học sinh. Không có tài khoản: mỗi trình duyệt nhận một cookie ẩn danh (xem [security.md](security.md)).
- YouTube chỉ được dùng ở trang Tập trung. Máy chủ **không** tải URL do người dùng gửi (R10).

## Mức 2. Container

```mermaid
flowchart TB
    subgraph Browser["Trình duyệt"]
        UI["Razor, Bootstrap, JS"]
        YP["YouTube Player"]
    end

    subgraph Render["Render: một container .NET 10"]
        WEB["Web"]
        APP["Application"]
        DOM["Domain"]
        INF["Infrastructure"]
    end

    DB[("PostgreSQL Neon")]

    UI -- "HTML, fetch JSON" --> WEB
    UI --- YP
    WEB --> APP
    APP --> DOM
    INF --> APP
    INF --> DOM
    INF -- "Npgsql" --> DB
    WEB -. "chỉ trong Program.cs" .-> INF
```

Bốn project .NET nằm trong **một** container và một tiến trình. Không có message broker, cache ngoài hay dịch vụ nền: phù hợp 512 MB RAM của gói free.

| Container | Công nghệ | Vai trò |
|---|---|---|
| Trình duyệt | Razor, Bootstrap 5, Bootstrap Icons, FullCalendar, Chart.js, JS thuần | Hiển thị, gọi API bằng `fetch`. Múi giờ IANA gửi lên khi vào web lần đầu (R2). |
| Web | ASP.NET Core MVC + JSON API | Controller, view, ViewComponent, cookie ẩn danh, composition root. |
| Application, Domain, Infrastructure | .NET 10, EF Core 10, Npgsql | Xem mức 3. |
| PostgreSQL | Neon free | Lưu trữ duy nhất. Cô lập theo `OwnerId` bằng Global Query Filter (R1). |

## Mức 3. Component

Hướng mũi tên là hướng phụ thuộc. `Web` chỉ tham chiếu `Infrastructure` trong `Program.cs`.

```mermaid
flowchart LR
    subgraph Web["Web (adapter vào)"]
        CT["Controller"]
        VC["ViewComponent"]
        CO["CurrentOwner"]
        PR["Program.cs"]
    end

    subgraph Application["Application"]
        UC["Use case"]
        PO["Port"]
    end

    subgraph Domain["Domain"]
        EN["Entity"]
        PU["Logic thuần"]
    end

    subgraph Infrastructure["Infrastructure (adapter ra)"]
        DBC["AppDbContext"]
        RP["Repository"]
        CL["SystemClock"]
        OE["Client oEmbed"]
    end

    CT --> UC
    VC --> UC
    CO -. "hiện thực ICurrentOwner" .-> PO
    UC --> PO
    UC --> EN
    UC --> PU
    RP -. "hiện thực port" .-> PO
    CL -. "hiện thực IClock" .-> PO
    DBC --> EN
    PR --> RP
```

Nội dung từng khối ở mức component:

| Khối | Chứa |
|---|---|
| Web | Controller MVC và API, ViewComponent (widget Hôm nay), `CurrentOwner` (đọc cookie, hiện thực `ICurrentOwner`), `Program.cs` (composition root) |
| Application | Use case theo module và port (`ICurrentOwner`, `IClock`, `I...Repository`, `IStudyLogService`) |
| Domain | Entity, value object, logic thuần: `Sm2Scheduler`, `StreakCalculator`, `LearningDay`, parser, RRULE |
| Infrastructure | `AppDbContext` kèm Global Query Filter, repository, cấu hình EF, migration, `SystemClock`, client oEmbed (nếu dùng) |

### Module và dữ liệu dùng chung

Mỗi tầng chia theo module (`Modules/{Platform, Subjects, Calendar, Plans, Tasks, Cards, Focus, Music, Today}`). Module chỉ gọi nhau qua port công khai. Luồng dữ liệu chính:

```mermaid
flowchart LR
    CARDS["Cards"] -- "IStudyLogService" --> SL["StudyLogs"]
    FOCUS["Focus"] -- "ghi trực tiếp" --> SL
    SL -- "IStudyLogService đọc" --> TODAY["Today"]
    CAL["Calendar"] -- "widget" --> TODAY
    TASKS["Tasks"] -- "widget" --> TODAY
    CARDS -- "widget" --> TODAY
```

Mọi phiên học ghi đúng một dòng `StudyLog` có `SessionKey` duy nhất (R4). Streak và thống kê chỉ đọc từ đó (R5). Danh sách port công khai và chủ sở hữu: [module-map.md](module-map.md).

## Luồng một request

1. Trình duyệt gửi request kèm cookie ẩn danh.
2. Middleware đọc cookie; nếu chưa có thì tạo `Owner` mới và đặt cookie (US-02). `ICurrentOwner` trả `OwnerId` cho phần còn lại của request.
3. Controller gọi use case trong Application. Use case dùng port, không biết EF Core.
4. Repository (Infrastructure) truy vấn qua `AppDbContext`; Global Query Filter tự thêm `WHERE OwnerId = @owner`.
5. Kết quả trả về dạng DTO. Lỗi trả `ProblemDetails`. Thời điểm là ISO 8601 UTC.

## Ràng buộc vận hành

- Không ghi file ra đĩa (đĩa của Render là tạm thời). Sao lưu là JSON tải về từ bộ nhớ (US-06).
- Một instance duy nhất, không có trạng thái trong bộ nhớ cần giữ qua lần khởi động lại.
- Dịch vụ free ngủ sau khoảng 15 phút không truy cập: lần mở đầu mất khoảng 1 phút. Xem [deployment.md](deployment.md).
