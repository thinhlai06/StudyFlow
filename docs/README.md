# Tài liệu CampusFind

Mục lục và thứ tự đọc chuẩn cho thành viên nhóm và AI agent của dự án **CampusFind – Smart Campus Lost and Found Application**. Dự án tuân theo quy trình **spec-driven** và **contract-first**: đặc tả nghiệp vụ, hợp đồng OpenAPI 3.1 và mô hình dữ liệu luôn được chốt trước khi viết mã nguồn.

Quy ước ngôn ngữ: tài liệu trong `docs/` viết bằng **tiếng Việt**; mã nguồn, tên file, OpenAPI, bảng dữ liệu, commit và [AGENTS.md](../AGENTS.md) viết bằng **tiếng Anh**; giao diện ứng dụng dùng **tiếng Việt** hoàn toàn và **không dùng emoji**.

## Thứ tự đọc

1. [AGENTS.md](../AGENTS.md): hợp đồng làm việc bắt buộc cho người và AI agent
2. [process/git-workflow.md](process/git-workflow.md): nhánh, commit, PR, tự rà soát và tag phát hành
3. [process/dor-dod.md](process/dor-dod.md): Definition of Ready và Definition of Done
4. [ba/](ba/01-product-brief.md): sản phẩm, chân dung người dùng, phạm vi, SRS & 21 User Stories, 12 quy tắc nghiệp vụ (R1–R12), NFR
5. [uml/](uml/use-case-diagram.md): 5 mô hình UML (Use Case, Domain Class, Sequence, State Machines, Deployment)
6. [architecture/](architecture/system-architecture.md) và [adr/](adr/0001-hexagonal-modular-monolith.md) trình bày kiến trúc Hexagonal DAG 4 tầng, lập luận Design Patterns, bảo mật riêng tư và 14 ADR
7. [data/](data/erd.md) và [api/openapi.yaml](api/openapi.yaml): ERD, từ điển dữ liệu PostgreSQL và OpenAPI 3.1
8. [ux/](ux/ui-ux-spec.md): hệ thị giác **Ký Gửi Khuôn Viên**, design tokens, component và quy tắc icon
9. [evaluation/](evaluation/matching-evaluation-protocol.md) và [maintenance/](maintenance/CR-01-antispam-expiry-matching-v11.md): giao thức đánh giá Matching 36+12 cặp và Yêu cầu bảo trì `CR-01`
10. [specs/](specs/_template.md): đặc tả chi tiết từng User Story (`US-01` đến `US-21`)

## Mục lục tổng thể

| Thư mục / Tệp | Nội dung chính | Đáp ứng đầu ra môn học |
|---|---|---|
| [ba/01-product-brief.md](ba/01-product-brief.md) .. [07-nfr.md](ba/07-nfr.md) | Product brief, Personas, Scope (`18 Must / 3 Should`), 21 User Stories (68 SP) + Ma trận truy vết RTM (IEEE 830 SRS), Quy tắc R1–R12, Thuật ngữ, NFR, Giao diện bên ngoài & Giả định | SRS, Backlog & Estimates |
| [uml/](uml/use-case-diagram.md) | [Use Case](uml/use-case-diagram.md), [Domain Class](uml/domain-class-diagram.md), [Sequence](uml/sequence-matching-verification.md), [State Machines](uml/state-machines.md), [Deployment](uml/deployment-diagram.md) | UML Models |
| [architecture/](architecture/system-architecture.md) | [System Architecture C4](architecture/system-architecture.md), [Hexagonal Guide](architecture/hexagonal-guide.md), [Pattern Rationale](architecture/pattern-rationale.md), [Module Map](architecture/module-map.md), [Security & Privacy](architecture/security-privacy.md), [Deployment](architecture/deployment.md) | Architecture & Pattern Rationale, Privacy Workflow |
| [adr/](adr/0000-template.md) | Mẫu ADR + [ADR-0001](adr/0001-hexagonal-modular-monolith.md) đến [ADR-0014](adr/0014-gemini-benchmark.md) | Architecture Decisions |
| [data/](data/erd.md) | [ERD (PostgreSQL)](data/erd.md), [Từ điển dữ liệu](data/data-dictionary.md) | Data Design |
| [api/openapi.yaml](api/openapi.yaml) | Hợp đồng OpenAPI 3.1 tách theo `paths/`, `schemas/`, `common/` (kiểm tra bằng Redocly CLI) | API Contract |
| [ux/](ux/ui-ux-spec.md) | [UI/UX Spec](ux/ui-ux-spec.md), [Design Tokens](ux/design-tokens.md), [Components](ux/components.md), [Icon Guidelines](ux/icon-guidelines.md) | Responsive UI/UX |
| [evaluation/](evaluation/matching-evaluation-protocol.md) | [Giao thức đánh giá Matching](evaluation/matching-evaluation-protocol.md), [Schema và nguồn ảnh](evaluation/labelled-pairs-schema.md), [Kết quả v1.0](evaluation/report-v1.0.md), [Đối chứng CR-01](evaluation/report-cr01-comparison.md) | Matching Evaluation Report |
| [maintenance/](maintenance/change-request-process.md) | [Quy trình Bảo trì](maintenance/change-request-process.md), [CR-01 Anti-Spam, Hết hạn 30 ngày & Matching v1.1](maintenance/CR-01-antispam-expiry-matching-v11.md) | Maintenance CR & Regression Tests |
| [process/](process/sprint-plan.md) | [Git Workflow](process/git-workflow.md), [DoR/DoD](process/dor-dod.md), [Scrum](process/scrum.md), [Sprint Plan](process/sprint-plan.md), [Kickoff S1](process/kickoff-sprint-1.md), [S2](process/kickoff-sprint-2.md), [S3](process/kickoff-sprint-3.md) | SE Lifecycle, Git & Review Evidence |
| [runbooks/](runbooks/local-dev.md) | [Chạy local & test](runbooks/local-dev.md), [Hướng dẫn triển khai Render/Neon/R2](runbooks/deploy.md) | Deployment Guide |
| [specs/](specs/_template.md) | Mẫu spec + 21 đặc tả User Story Sprint 1, 2, 3 | TDD & Acceptance Criteria |

## Thử nghiệm sau v1.1.0

[Hồ sơ CR-02](maintenance/CR-02-free-vision.md) · [Đặc tả](specs/CR-02-free-vision.md) · [ADR-0013](adr/0013-free-vision.md) · [Kết quả và cách chạy](evaluation/report-cr02-vision.md)

[Đối chứng Gemini CR-03](specs/CR-03-gemini.md) · [ADR-0014](adr/0014-gemini-benchmark.md) · [Kết quả](evaluation/report-cr03-gemini.md)

[Lọc xung đột màu và hãng CR-04](specs/CR-04-matching.md) · [Đối chứng v1.1 và v1.2](evaluation/report-cr04.md)

## Danh sách Spec Sprint 1 (Ngày 1–7 · 9 US · 26 SP)

| Spec | Module | Ưu tiên | SP | Phụ trách |
|---|---|---|---|---|
| [US-01 Nền tảng, CI, Arch Tests & Deploy Render/Neon/R2](specs/US-01-platform-deploy.md) | `platform` | Must | 3 | Thịnh |
| [US-02 Đăng ký, Đăng nhập JWT Cookie & RBAC](specs/US-02-auth-rbac.md) | `auth` | Must | 3 | Thịnh |
| [US-03 Danh mục đồ vật & Đồ thị 8 khu vực khuôn viên](specs/US-03-campus-catalog.md) | `reports` | Must | 2 | Quang Anh |
| [US-04 Đăng và quản lý tin báo mất (LOST)](specs/US-04-lost-reports.md) | `reports` | Must | 3 | Hiếu |
| [US-05 Đăng và quản lý tin nhặt được (FOUND) kèm che mờ & R2](specs/US-05-found-reports-privacy.md) | `reports` | Must | 4 | Hiếu |
| [US-06 Tìm kiếm và lọc bảng tin công khai (Guest & User)](specs/US-06-public-feed-search.md) | `reports` | Must | 3 | Dũng |
| [US-07 Xem chi tiết báo cáo phân tầng riêng tư & báo nhặt nhanh](specs/US-07-report-detail-privacy.md) | `reports` | Must | 2 | Quang Anh |
| [US-08 Khung giao diện Ký Gửi Khuôn Viên & Trạng thái Cold-Start](specs/US-08-responsive-shell-ux.md) | `frontend` | Must | 3 | Quang Anh |
| [US-11 Trung tâm Thông báo In-App & Cổng IEmailSender](specs/US-11-inapp-notifications.md) | `notifications` | Must | 3 | Dũng |

## Danh sách Spec Sprint 2 (Ngày 8–14 · 5 US + Phần 1 US-19 · 23 SP)

| Spec | Module | Ưu tiên | SP | Phụ trách |
|---|---|---|---|---|
| [US-09 Trích xuất đặc trưng ảnh & Matching Engine đa tín hiệu v1.0](specs/US-09-matching-engine-v1.md) | `matching` | Must | 5 | Thịnh |
| [US-10 Gợi ý khớp giải thích theo bậc & nút gửi xác minh nhanh](specs/US-10-explainable-matches-ui.md) | `matching` | Must | 3 | Thịnh |
| [US-12 Gửi, bổ sung & rút Claim bằng chứng riêng tư](specs/US-12-private-claim-submission.md) | `claims` | Must | 4 | Quang Anh |
| [US-13 Bàn làm việc Kiểm duyệt viên 2 cột, Lightbox & Nhật ký](specs/US-13-moderator-workbench.md) | `moderation` | Must | 5 | Dũng |
| [US-14 FSM ON_HOLD, Khóa chống duyệt trùng & Mã bàn giao 6 ký tự](specs/US-14-claim-approval-handover-code.md) | `claims` | Must | 4 | Quang Anh |
| [US-19 (Phần 1/2: Chọn 24 ảnh thật không PII & gán nhãn 36 cặp)](specs/US-19-matching-evaluation-36-pairs.md) | `evaluation` | Must | 2/4 | Hiếu (cùng Thịnh DRI) |

## Danh sách Spec Sprint 3 (Ngày 15–21 · 6 US + Phần 2 US-19 · 19 SP)

| Spec | Module | Ưu tiên | SP | Phụ trách |
|---|---|---|---|---|
| [US-15 Xác nhận bàn giao 2 bên & tự động đóng tin LOST liên kết](specs/US-15-handover-confirmation.md) | `claims` | Must | 3 | Quang Anh |
| [US-16 Kiểm duyệt viên thu hồi duyệt (Revoke) & gỡ tin vi phạm](specs/US-16-revoke-and-remove.md) | `moderation` | Must | 3 | Dũng |
| [US-17 Theo dõi trạng thái báo cáo, yêu cầu & phiếu nhận đồ cá nhân](specs/US-17-personal-tracking.md) | `claims` | Should | 2 | Quang Anh |
| [US-18 Dashboard thống kê & cảnh báo quá hạn cho Kiểm duyệt viên](specs/US-18-moderator-dashboard.md) | `moderation` | Should | 3 | Dũng |
| [US-19 (Phần 2/2: Runner tái lập & Báo cáo Precision/Recall/F1)](specs/US-19-matching-evaluation-36-pairs.md) | `evaluation` | Must | 2/4 | Thịnh (DRI) + Hiếu |
| [US-20 Chiến lược ONNX Image Embedding tùy chọn (so sánh A/B)](specs/US-20-optional-onnx-strategy.md) | `matching` | Should | 2 | Thịnh |
| [US-21 Bảo trì CR-01 (Hết hạn 30 ngày, Anti-Spam 429, Matching v1.1 & Regression)](specs/US-21-maintenance-cr01.md) | Liên module | Must | 4 | Thịnh (DRI) + Hiếu + Quang Anh + Dũng |
