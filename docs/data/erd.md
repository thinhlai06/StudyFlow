# ERD (PostgreSQL)

Mô hình dữ liệu của StudyFlow cho mọi bảng thuộc **Must** và **Should đã xếp Sprint 1 đến 3**. Bảng thuộc **Could** (US-10, US-20) được đánh dấu riêng và chỉ tạo khi làm US tương ứng. Chi tiết cột, kiểu, ràng buộc, index và hành vi xóa: [data-dictionary.md](data-dictionary.md).

Nguồn: kế hoạch StudyFlow v5.1 (sheet 7 mục 1) và ghi chú kỹ thuật trong [04-user-stories.md](../ba/04-user-stories.md). Quy tắc dùng chung: [05-business-rules.md](../ba/05-business-rules.md).

## Quy ước chung

- **Tên bảng và cột:** PascalCase (mặc định EF Core), ví dụ `CalendarEvents`, `OwnerId`. Khi viết SQL thô phải bọc dấu ngoặc kép (`"CalendarEvents"`).
- **Khóa chính:** `Id uuid`, do ứng dụng sinh (`Guid.CreateVersion7()`, có thứ tự thời gian nên index gọn). `Owners.Id` chính là mã trong cookie.
- **Cô lập dữ liệu (R1):** mọi bảng **trừ `Owners`** có `OwnerId uuid NOT NULL` tham chiếu `Owners(Id)` và chịu Global Query Filter của EF Core. Để sơ đồ dễ đọc, các cạnh `Owners → từng bảng` được lược đi trong hình bên dưới.
- **`BaseEntity`:** `Id`, `OwnerId`, `CreatedAt`, `UpdatedAt` (cột `IsSample` thêm khi làm US-08, bằng một migration riêng).
- **Thời gian:** `timestamptz` và luôn là UTC (R2). Ngày thuần dùng `date`. Enum lưu `smallint`. Màu `char(7)` (`#RRGGBB`).
- **Index:** `OwnerId` luôn đứng đầu.

## Sơ đồ quan hệ

```mermaid
erDiagram
    Owners {
        uuid Id PK "= ma trong cookie"
        varchar TimeZone "IANA"
        varchar DisplayName
        smallint DailyGoalMin
        smallint StreakThresholdMin
    }

    Subjects {
        uuid Id PK
        uuid OwnerId FK
        varchar Name "unique theo Owner"
        char ColorHex
    }

    CalendarEvents {
        uuid Id PK
        uuid OwnerId FK
        varchar Title
        timestamptz StartUtc
        timestamptz EndUtc
        boolean AllDay
        uuid SubjectId FK "nullable"
        uuid PlanId FK "nullable"
        varchar Rrule "nullable"
    }

    Plans {
        uuid Id PK
        uuid OwnerId FK
        varchar Name
        date StartDate
        date EndDate
        uuid SubjectId FK "nullable"
    }

    TaskLists {
        uuid Id PK
        uuid OwnerId FK
        varchar Name
        char ColorHex
        int SortOrder
    }

    StudyTasks {
        uuid Id PK
        uuid OwnerId FK
        uuid ListId FK
        varchar Title
        timestamptz DueAt "nullable"
        smallint Priority
        uuid SubjectId FK "nullable"
        uuid PlanId FK "nullable"
        timestamptz CompletedAt "nullable"
    }

    Decks {
        uuid Id PK
        uuid OwnerId FK
        varchar Name
        uuid SubjectId FK "nullable"
        smallint NewPerDay
        smallint ReviewPerDay
    }

    Cards {
        uuid Id PK
        uuid OwnerId FK
        uuid DeckId FK
        smallint State "New Learning Review"
        numeric Ease
        int IntervalDays
        timestamptz DueAt
    }

    ReviewLogs {
        uuid Id PK
        uuid OwnerId FK
        uuid CardId FK
        smallint Grade "1 den 4"
        timestamptz ReviewedAt
    }

    StudyLogs {
        uuid Id PK
        uuid OwnerId FK
        smallint Type "Focus Review"
        smallint Minutes
        uuid SubjectId FK "nullable"
        uuid TaskId FK "nullable"
        timestamptz EndedAtUtc
        varchar SessionKey "unique theo Owner"
    }

    MusicItems {
        uuid Id PK
        uuid OwnerId FK
        varchar VideoId "nullable"
        varchar PlaylistId "nullable"
        varchar Title
        int SortOrder
    }

    Subjects ||--o{ CalendarEvents : "gan mon"
    Subjects ||--o{ Plans : "gan mon"
    Subjects ||--o{ StudyTasks : "gan mon"
    Subjects ||--o{ Decks : "gan mon"
    Subjects ||--o{ StudyLogs : "gan mon"
    Plans ||--o{ CalendarEvents : "dai tren lich"
    Plans ||--o{ StudyTasks : "gom viec"
    TaskLists ||--o{ StudyTasks : "chua"
    StudyTasks ||--o{ StudyLogs : "hoc cho viec"
    Decks ||--o{ Cards : "chua"
    Cards ||--o{ ReviewLogs : "lich su on"
```

Tất cả bảng trên (trừ `Owners`) đều có `OwnerId → Owners.Id`. `Owners` được đặt riêng vì không có `OwnerId` và không chịu Global Query Filter.

## Bảng thuộc Could (tạo khi làm US tương ứng)

Cột của hai bảng này là **đề xuất**; nguồn kế hoạch chỉ nêu tên bảng. Người làm US-10 và US-20 chốt lại trong spec của mình.

```mermaid
erDiagram
    StudyTasks ||--o{ SubTasks : "chia nho (US-20)"
    Owners ||--o{ TransferCodes : "ma chuyen may (US-10)"

    SubTasks {
        uuid Id PK
        uuid OwnerId FK
        uuid TaskId FK
        varchar Title
        boolean IsDone
    }

    TransferCodes {
        uuid Id PK
        uuid OwnerId FK
        char CodeHash
        timestamptz ExpiresAt
        timestamptz UsedAt "nullable"
    }
```

## Bảng theo module

| Module | Bảng | US chính |
|---|---|---|
| Platform | `Owners` | US-02, US-05 |
| Subjects | `Subjects` | US-04 |
| Calendar | `CalendarEvents` | US-11, US-12a/b, US-14 |
| Plans | `Plans` | US-13 |
| Tasks | `TaskLists`, `StudyTasks` (Could: `SubTasks`) | US-17, US-18, US-19 (Could: US-20) |
| Cards | `Decks`, `Cards`, `ReviewLogs` | US-21, US-22, US-23, US-24a/b |
| Focus | `StudyLogs` | US-27, US-28, US-37 |
| Music | `MusicItems` | US-32, US-33, US-34 |
| Platform (Could) | `TransferCodes` | US-10 |

Streak, tiến độ Plan, số liệu bộ thẻ (Mới, Đang học, Đến hạn) **không có bảng riêng**: luôn tính bằng truy vấn từ các bảng trên.

## Baseline migration

Migration nền (task S0-11) tạo **trọn bộ bảng Must và Should đã xếp Sprint** ở trên (11 bảng, kể cả `Owners`). `SubTasks`, `TransferCodes` và cột `IsSample` thêm sau, mỗi lần một migration có label `migration` và merge tuần tự (xem [AGENTS.md](../../AGENTS.md)).
