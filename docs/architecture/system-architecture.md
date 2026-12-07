# Kiến trúc hệ thống

Ba mức nhìn theo C4: bối cảnh (ai và hệ thống nào dùng StudyFlow), container (các khối chạy được), component (các tầng và module bên trong). Sơ đồ vẽ bằng Mermaid `flowchart` để GitHub hiển thị trực tiếp.

Quyết định đứng sau: [ADR-0001](../adr/0001-hexagonal.md) đến [ADR-0010](../adr/0010-youtube-music.md). Luật tầng chi tiết: [hexagonal-guide.md](hexagonal-guide.md).

## Mức 1. Bối cảnh

```mermaid
flowchart LR
    U["Học sinh<br/>(trình duyệt, không đăng nhập)"]
    S["StudyFlow<br/>Web app MVC + JSON API"]
    DB[("PostgreSQL<br/>Neon")]
    YT["YouTube<br/>IFrame Player API, oEmbed"]
    GH["GitHub<br/>Actions CI/CD"]
    RD["Render<br/>chạy Docker image"]

    U -- "HTTPS" --> S
    S -- "Npgsql (TLS)" --> DB
    U -- "nhúng trình phát" --> YT
    S -- "lấy tiêu đề video (oEmbed)" --> YT
    GH -- "build, test, deploy" --> RD
    RD -- "chạy" --> S
```

- Người dùng duy nhất là học sinh. Không có tài khoản: mỗi trình duyệt nhận một cookie ẩn danh (xem [security.md](security.md)).
- YouTube chỉ được dùng ở trang Tập trung. Máy chủ **không** tải URL do người dùng gửi (R10).

## Mức 2. Container

```mermaid
flowchart TB
    subgraph Browser["Trình duyệt"]
        UI["Razor view + Bootstrap 5<br/>JS thuần theo module<br/>FullCalendar, Chart.js"]
        YP["YouTube IFrame Player"]
    end

    subgraph Render["Render: Docker container (.NET 10)"]
        WEB["StudyFlow.Web<br/>MVC + JSON API<br/>middleware cookie ẩn danh"]
        APP["StudyFlow.Application<br/>use case + port"]
        DOM["StudyFlow.Domain<br/>SM-2, Streak, LearningDay"]
        INF["StudyFlow.Infrastructure<br/>EF Core, repository, SystemClock"]
    end

    DB[("PostgreSQL (Neon)<br/>một database, mọi OwnerId")]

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
    subgraph Web["StudyFlow.Web (adapter vào)"]
        CT["Controller MVC + API"]
        VC["ViewComponent<br/>(widget Hôm nay)"]
        CO["CurrentOwner<br/>(đọc cookie)"]
        PR["Program.cs<br/>composition root"]
    end

    subgraph Application["StudyFlow.Application"]
        UC["Use case theo module"]
        PO["Port: ICurrentOwner, IClock,<br/>I...Repository, IStudyLogService"]
    end

    subgraph Domain["StudyFlow.Domain"]
        EN["Entity, value object"]
        PU["Logic thuần:<br/>Sm2Scheduler, StreakCalculator,<br/>LearningDay, parser, RRULE"]
    end

    subgraph Infrastructure["StudyFlow.Infrastructure (adapter ra)"]
        DBC["AppDbContext<br/>+ Global Query Filter"]
        RP["Repository, cấu hình EF,<br/>migration"]
        CL["SystemClock"]
        OE["Client oEmbed (nếu dùng)"]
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

### Module và dữ liệu dùng chung

Mỗi tầng chia theo module (`Modules/{Platform, Subjects, Calendar, Plans, Tasks, Cards, Focus, Music, Today}`). Module chỉ gọi nhau qua port công khai. Luồng dữ liệu chính:

```mermaid
flowchart LR
    CARDS["Cards<br/>ôn thẻ"] -- "IStudyLogService" --> SL["Focus<br/>StudyLogs"]
    FOCUS["Focus<br/>Pomodoro"] -- "ghi trực tiếp" --> SL
    SL -- "IStudyLogService (đọc)" --> TODAY["Today<br/>Streak, vòng mục tiêu"]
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
