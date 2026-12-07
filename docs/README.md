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
| `process/sprint-plan.md` | Phân công 3 Sprint | Tạo ở S0-14 |
| [ba/](ba/) | Business Analysis: [product brief](ba/01-product-brief.md), [personas](ba/02-personas-pain-points.md), [phạm vi](ba/03-scope-non-goals.md), [42 dòng backlog](ba/04-user-stories.md), [R1 đến R10](ba/05-business-rules.md), [thuật ngữ](ba/06-glossary.md), [NFR](ba/07-nfr.md) | Có |
| [data/erd.md](data/erd.md), [data/data-dictionary.md](data/data-dictionary.md) | ERD và từ điển dữ liệu (PostgreSQL) | Có |
| [architecture/](architecture/) | [Kiến trúc hệ thống](architecture/system-architecture.md), [hướng dẫn hexagonal](architecture/hexagonal-guide.md), [bản đồ module](architecture/module-map.md), [bảo mật](architecture/security.md), [triển khai](architecture/deployment.md) | Có |
| [adr/0001..0010](adr/) | Các ADR nền (hexagonal, PostgreSQL, Docker + Render, ẩn danh, .NET 10, ...). 0003 và 0010 ở trạng thái Đề xuất | Có |
| [api/openapi.yaml](api/openapi.yaml) | OpenAPI 3.1 tách theo module (`api/paths/`, `api/schemas/`, `api/common/`) | Có |
| [ux/](ux/) | [UI/UX spec](ux/ui-ux-spec.md), [design tokens](ux/design-tokens.md), [components](ux/components.md), [icon guidelines](ux/icon-guidelines.md). Hướng màu và bố cục chờ duyệt | Có (chờ duyệt) |
| [runbooks/](runbooks/local-dev.md) | Chạy local, deploy, xử lý sự cố | Có (local-dev); deploy ở US-03 |
| `specs/US-xx-*.md` | Spec từng user story, viết từ mẫu `_template.md` | Tạo trước khi làm US đó |

Quy ước: ô "Tạo ở S0-xx" nghĩa là file đó chưa tồn tại, task tương ứng sẽ tạo ra nó. Đừng tự tạo trước khi đến task đó.

## Quy ước viết tài liệu

- Không dùng emoji. Ký tự như `→` thì được.
- Mỗi tài liệu có một người sở hữu theo [CODEOWNERS](../.github/CODEOWNERS). Đổi tài liệu của người khác thì báo ở Daily hoặc trong PR.
- Hành vi thay đổi thì cập nhật spec, OpenAPI, ERD trong **cùng PR** với code. Quyết định kiến trúc mới thì thêm ADR.
