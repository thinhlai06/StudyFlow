# Tài liệu StudyFlow

Mục lục và thứ tự đọc cho người và AI agent. Dự án làm theo hướng **spec-driven**: spec, hợp đồng API và dữ liệu có trước, code viết sau.

Ngôn ngữ: tài liệu bằng **tiếng Việt**. Tên file, identifier, OpenAPI và commit bằng **tiếng Anh**. [AGENTS.md](../AGENTS.md) bằng tiếng Anh.

## Thứ tự đọc

1. [AGENTS.md](../AGENTS.md): luật làm việc ngắn gọn cho mọi người và AI agent
2. [process/git-workflow.md](process/git-workflow.md): nhánh, commit, PR
3. [process/dor-dod.md](process/dor-dod.md): khi nào một task sẵn sàng và khi nào xong
4. [ba/](ba/): sản phẩm, user story, quy tắc nghiệp vụ
5. `architecture/` và `adr/`: kiến trúc hexagonal và các quyết định (task S0-08)
6. `data/`, `api/`: ERD, data dictionary, OpenAPI (task S0-07, S0-09)
7. `ux/`: giao diện, design tokens, icon (task S0-10)
8. `specs/US-xx-*.md`: spec của đúng user story bạn đang làm

## Mục lục

| Thư mục / file | Nội dung | Trạng thái |
|---|---|---|
| [process/git-workflow.md](process/git-workflow.md) | Quy ước Git, nhánh, commit, PR, đồng bộ hằng ngày | Có |
| [process/dor-dod.md](process/dor-dod.md) | Definition of Ready và Definition of Done | Có |
| [process/scrum.md](process/scrum.md) | Nghi thức Scrum rút gọn 7 ngày/Sprint | Có |
| [specs/_template.md](specs/_template.md) | Mẫu spec cho một user story | Có |
| [adr/0000-template.md](adr/0000-template.md) | Mẫu ADR (quyết định kiến trúc) | Có |
| [process/sprint-plan.md](process/sprint-plan.md) | Phân công 3 Sprint, việc nền, mốc kiểm soát | Có |
| [process/kickoff-sprint-1.md](process/kickoff-sprint-1.md) | Chương trình khởi động Sprint 1 và việc Ngày 1 đến 2 | Có |
| [process/kickoff-sprint-2.md](process/kickoff-sprint-2.md) | Chương trình khởi động Sprint 2 và các điểm cần chốt | Có |
| [process/kickoff-sprint-3.md](process/kickoff-sprint-3.md) | Chương trình khởi động Sprint 3, mốc Feature Freeze và thứ tự cắt giảm | Có |
| [ba/](ba/) | Business Analysis: [product brief](ba/01-product-brief.md), [personas](ba/02-personas-pain-points.md), [phạm vi](ba/03-scope-non-goals.md), [42 dòng backlog](ba/04-user-stories.md), [R1 đến R10](ba/05-business-rules.md), [thuật ngữ](ba/06-glossary.md), [NFR](ba/07-nfr.md) | Có |
| [data/erd.md](data/erd.md), [data/data-dictionary.md](data/data-dictionary.md) | ERD và từ điển dữ liệu (PostgreSQL) | Có |
| [architecture/](architecture/) | [Kiến trúc hệ thống](architecture/system-architecture.md), [hướng dẫn hexagonal](architecture/hexagonal-guide.md), [bản đồ module](architecture/module-map.md), [bảo mật](architecture/security.md), [triển khai](architecture/deployment.md) | Có |
| [adr/0001..0010](adr/) | Các ADR nền (hexagonal, PostgreSQL, Docker + Render, ẩn danh, .NET 10, ...). 0003 và 0010 ở trạng thái Đề xuất | Có |
| [api/openapi.yaml](api/openapi.yaml) | OpenAPI 3.1 tách theo module (`api/paths/`, `api/schemas/`, `api/common/`) | Có |
| [ux/](ux/) | [UI/UX spec](ux/ui-ux-spec.md), [design tokens](ux/design-tokens.md), [components](ux/components.md), [icon guidelines](ux/icon-guidelines.md). Hướng màu và bố cục chờ duyệt | Có (chờ duyệt) |
| [runbooks/](runbooks/local-dev.md) | Chạy local, deploy, xử lý sự cố | Có (local-dev); deploy ở US-03 |
| [specs/](specs/_template.md) | Spec từng user story, viết từ mẫu `_template.md`. Sprint 1, Sprint 2 và Sprint 3 đã có đủ spec (xem ba bảng bên dưới) | Có (Sprint 1, 2, 3) |

Quy ước: ô "Tạo ở S0-xx" nghĩa là file đó chưa tồn tại, task tương ứng sẽ tạo ra nó. Đừng tự tạo trước khi đến task đó.

## Quy ước viết tài liệu

- Không dùng emoji. Ký tự như `→` thì được.
- Mỗi tài liệu có một người sở hữu theo [CODEOWNERS](../.github/CODEOWNERS). Đổi tài liệu của người khác thì báo ở Daily hoặc trong PR.
- Hành vi thay đổi thì cập nhật spec, OpenAPI, ERD trong **cùng PR** với code. Quyết định kiến trúc mới thì thêm ADR.

## Spec Sprint 1

| Spec | Module | Người phụ trách | Issue |
|---|---|---|---|
| [US-02 Không gian ẩn danh](specs/US-02-anonymous-space.md) | Platform | Thịnh | #35 |
| [US-03 Deploy Render và Neon](specs/US-03-deploy-render-neon.md) | Platform | Thịnh | #36 |
| [US-04 Môn học (lát cắt mẫu)](specs/US-04-subjects.md) | Subjects | Thịnh | #37 |
| [US-11 Xem lịch Ngày/Tuần/Tháng](specs/US-11-calendar-views.md) | Calendar | Hiếu | #38 |
| [US-12a Sự kiện CRUD bằng form](specs/US-12a-event-crud.md) | Calendar | Hiếu | #39 |
| [US-21 Bộ thẻ](specs/US-21-decks.md) | Cards | Quang Anh | #40 |
| [US-22 Thẻ CRUD](specs/US-22-cards-crud.md) | Cards | Quang Anh | #41 |
| [US-27 StudyLog](specs/US-27-studylog.md) | Focus | Dũng | #42 |
| [US-28 Pomodoro](specs/US-28-pomodoro.md) | Focus | Dũng | #43 |

## Spec Sprint 2

| Spec | Module | Người phụ trách | Issue |
|---|---|---|---|
| [US-09 Giao diện Sáng/Tối](specs/US-09-theme.md) | Platform | Thịnh | #80 |
| [US-12b Kéo thả và trùng giờ](specs/US-12b-drag-overlap.md) | Calendar | Hiếu | #77 |
| [US-17 Danh sách việc](specs/US-17-task-lists.md) | Tasks | Dũng | #75 |
| [US-18 Việc cần làm](specs/US-18-tasks.md) | Tasks | Dũng | #76 |
| [US-23 Nhập thẻ hàng loạt](specs/US-23-card-import.md) | Cards | Quang Anh | #74 |
| [US-24a Bộ lập lịch SM-2](specs/US-24a-sm2-scheduler.md) | Cards | Thịnh | #72 |
| [US-24b Phiên ôn thẻ](specs/US-24b-review-session.md) | Cards | Quang Anh | #73 |
| [US-36 Trang Hôm nay](specs/US-36-today.md) | Today | Hiếu | #78 |
| [US-37 Streak](specs/US-37-streak.md) | Focus | Thịnh | #79 |

## Spec Sprint 3

| Spec | Module | Người phụ trách | Issue |
|---|---|---|---|
| [US-13 Plan (kế hoạch học)](specs/US-13-plans.md) | Plans | Hiếu | #103 |
| [US-14 Lặp lịch hàng tuần](specs/US-14-weekly-recurrence.md) | Calendar | Hiếu | #104 |
| [US-05 Cài đặt cá nhân](specs/US-05-personal-settings.md) | Platform | Quang Anh | #105 |
| [US-25 Ôn tất cả đến hạn](specs/US-25-review-all-due.md) | Cards | Quang Anh | #106 |
| [US-06 Sao lưu và khôi phục](specs/US-06-backup-restore.md) | Platform | Thịnh | #107 |
| [US-32 Thư viện nhạc](specs/US-32-music-library.md) | Music | Dũng | #108 |
| [US-33 Trình phát nhạc](specs/US-33-music-player.md) | Music | Dũng | #109 |
| [US-34 Playlist gợi ý](specs/US-34-suggested-playlists.md) | Music | Dũng | #110 |
