# Quy ước Git và Pull Request

Áp dụng cho cả 4 thành viên và mọi AI agent. Luồng: **nhánh mới → Pull Request → `main`** (GitHub flow). Không có nhánh `develop`.

## Nhánh

- `main` là nhánh duy nhất lâu dài, luôn chạy được. Mỗi lần merge vào `main` sẽ tự deploy lên link thật (từ US-03).
- Mọi task tạo nhánh mới từ `main` mới nhất. Nhánh sống ngắn (1 đến 2 ngày), tự xóa sau khi merge.

| Loại | Mẫu tên | Ví dụ |
|---|---|---|
| Tính năng | `feature/US-xx-mo-ta` | `feature/US-24b-review-session` |
| Sửa lỗi | `fix/US-xx-mo-ta` | `fix/US-28-timer-drift` |
| Việc kỹ thuật | `chore/S0-xx-mo-ta` | `chore/S0-05-ci` |
| Tài liệu | `docs/S0-xx-mo-ta` | `docs/S0-03-agents-md` |

## Bảo vệ `main`

- Cấm push hoặc commit thẳng vào `main`, cấm force-push và xóa `main`, áp dụng cả admin.
- Bắt buộc có PR. CI phải xanh mới merge được. Các check bắt buộc (workflow `.github/workflows/ci.yml`):
  - `Build and test`: restore, build, unit test, architecture test, integration test (có Postgres service container)
  - `No emoji`: không có emoji trong `src/` và `docs/ux/` (`ci-cd/scripts/check-no-emoji.sh` hoặc `.ps1`)
  - `OpenAPI lint`: Redocly lint `docs/api/openapi.yaml` (cấu hình ở `redocly.yaml`)
  - `Secret scan`: gitleaks quét lịch sử git
  - `PR title`: tiêu đề có dạng `[US-xx] ...` hoặc `[S0-xx] ...`
- CI chạy cho **mọi PR**, kể cả PR xếp chồng (base là nhánh của PR khác, không phải `main`). Khi PR nền merge và GitHub tự đổi base về `main`, kết quả CI của commit hiện tại vẫn còn hiệu lực; chỉ cần đẩy commit mới (ví dụ merge `main` vào nhánh) khi muốn chạy lại trên nền mới.
- **Không bắt buộc approve** để merge (quy trình mang tính tương đối, chỉ CI xanh là điều kiện cứng). Vẫn nên nhờ một thành viên khác xem PR, nhất là PR có migration hoặc đụng module của người khác; người tạo PR không tự approve PR của mình.
- **Chỉ dùng Squash merge.** Nhánh tự xóa sau khi merge.
- Người tạo PR (hoặc AI agent làm việc cho họ) có thể squash merge khi CI xanh, nếu chủ repo đã cho phép bằng lời; AI agent không tự quyết định merge. Review sau khi merge vẫn được khuyến khích.

## Commit

Định dạng: `type(ID): mô tả ngắn bằng tiếng Anh`

Các `type`: `feat`, `fix`, `ui`, `refactor`, `test`, `docs`, `chore`, `ci`.

Ví dụ: `feat(US-24a): add SM-2 scheduler`, `ci(S0-05): add build and test workflow`.

**Không thêm `Co-Authored-By` hay bất kỳ dòng ghi công AI nào** vào commit, PR hoặc issue. Lịch sử Git dùng để đánh giá đóng góp cá nhân của từng thành viên.

## Pull Request

- Viết **bằng tiếng Việt**: tiêu đề, mô tả, checklist, ghi chú.
- Tiêu đề: `[US-xx] Mô tả` hoặc `[S0-xx] Mô tả` (CI kiểm tra).
- Điền theo [template](../../.github/PULL_REQUEST_TEMPLATE.md): ID task, mô tả issue tối đa 100 từ, thay đổi chính, checklist AC và DoD, `Closes #<số issue>`.
- PR nhỏ, dưới khoảng 400 dòng. Review trong 24 giờ. Người review ưu tiên là chủ module liên quan (theo [CODEOWNERS](../../.github/CODEOWNERS)).
- Có migration thì gắn label `migration`, merge tuần tự, không sửa migration đã merge.

## Đồng bộ hằng ngày

```
git switch main
git pull
git switch <nhánh-của-bạn>
git rebase main
```

Trước khi mở PR: rebase `main` lần cuối, chạy `dotnet build` và `dotnet test`.

## Không được commit

`bin/`, `obj/`, `.vs/`, file `.env*`, `appsettings.*.local.json`, chuỗi kết nối, khóa API, chứng chỉ. Repo này **public**. Công cụ quét secret (gitleaks) chặn trong CI.
