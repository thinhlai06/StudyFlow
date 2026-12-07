# 06. Thuật ngữ

## Quy trình và nhóm

| Thuật ngữ | Ý nghĩa |
|---|---|
| US (User Story) | Một yêu cầu viết theo mẫu "Là học sinh, tôi muốn... để...". Mã `US-xx`. |
| AC (Acceptance Criteria) | Tiêu chí chấp nhận: điều kiện kiểm thử được trên trình duyệt để coi một US là đạt. |
| SP (Story Point) | Đơn vị ước lượng độ lớn công việc. Không quá 5 cho một US, lớn hơn thì chẻ. |
| MoSCoW | Mức ưu tiên: Must (phải có), Should (nên có), Could (có thì tốt). |
| SM, PO | Scrum Master (Thịnh) và Product Owner (Hiếu). |
| Sprint | Chu kỳ 7 ngày. Sprint 0 là giai đoạn setup trước Ngày 1. |
| DoR, DoD | Definition of Ready (sẵn sàng làm) và Definition of Done (hoàn thành). Xem `docs/process/dor-dod.md`. |
| ADR | Architecture Decision Record: ghi một quyết định kiến trúc. |
| Spec | Đặc tả chi tiết của một US trong `docs/specs/`, viết trước khi code. |
| Feature Freeze | Chiều Ngày 18: ngừng thêm tính năng, chỉ sửa lỗi. |

## Sản phẩm

| Thuật ngữ | Ý nghĩa |
|---|---|
| Không gian (owner space) | Vùng dữ liệu ẩn danh của một trình duyệt, định danh bằng mã ngẫu nhiên 128-bit lưu trong cookie. |
| `OwnerId` | Mã của không gian. Chỉ do server cấp và đọc qua `ICurrentOwner`, không bao giờ nhận từ client (R1). |
| Môn học (Subject) | Nhãn có tên và màu, dùng chung cho sự kiện, việc, bộ thẻ và giờ học. |
| Sự kiện (CalendarEvent) | Một mục trên lịch, có thể lặp hàng tuần. |
| Plan | Kế hoạch học có mục tiêu và thời hạn, gom các việc cần làm; tiến độ tính từ số việc đã xong. |
| Danh sách việc (TaskList), việc (StudyTask) | Nhóm các việc cần làm, và một việc có hạn, độ ưu tiên, thời lượng dự kiến. |
| Bộ thẻ (Deck), thẻ (Card) | Nhóm các thẻ ghi nhớ; một thẻ có mặt trước, mặt sau và trạng thái ôn. |
| SM-2 | Thuật toán lặp lại ngắt quãng để tính khoảng cách ôn kế tiếp (R6). |
| Again, Hard, Good, Easy | 4 mức đánh giá khi ôn thẻ (Grade 1 đến 4). |
| Ease | Hệ số dễ của thẻ, ban đầu 2.5, tối thiểu 1.3. |
| Lapse | Số lần quên thẻ (bấm Again). |
| Hạn mức mỗi ngày | Số thẻ mới (20) và thẻ ôn (200) tối đa mỗi ngày mỗi bộ (R7). |
| Pomodoro | Phương pháp học theo chu kỳ học và nghỉ (mặc định 25 phút học, 5 phút nghỉ). |
| StudyLog | Nhật ký chung của mọi phiên học (R4). Nguồn duy nhất cho giờ học, streak, biểu đồ. |
| `SessionKey` | Khóa duy nhất của một phiên học để không ghi trùng. |
| Streak | Số ngày học liên tiếp đạt ngưỡng phút (mặc định 10), tính lại từ StudyLog (R5). |
| Ngày học (learning day) | Ngày theo múi giờ của người dùng, ranh giới 00:00 (R3). |
| `LearningDay.From(utc, tz)` | Hàm thuần đổi thời điểm UTC sang ngày học theo múi giờ IANA. |
| Widget (Hôm nay) | Một `ViewComponent` do mỗi module cung cấp cho trang Hôm nay; widget lỗi thì ẩn, trang vẫn mở. |
| RRULE | Quy tắc lặp rút gọn của sự kiện, dạng `FREQ=WEEKLY;BYDAY;UNTIL` (R8). |

## Kiến trúc

| Thuật ngữ | Ý nghĩa |
|---|---|
| Hexagonal (Ports and Adapters) | Kiến trúc đặt lõi nghiệp vụ ở giữa, giao tiếp ra ngoài qua port; adapter hiện thực port. |
| Domain | Lõi thuần: entity, value object, logic như SM-2 và Streak. Không phụ thuộc framework. |
| Application | Use case và port. Chỉ phụ thuộc Domain. |
| Infrastructure | Adapter ra: EF Core, repository, đồng hồ hệ thống, HTTP client. |
| Web | Adapter vào: controller MVC và API, view, ViewComponent, composition root. |
| Port | Giao diện (interface) do Application định nghĩa, ví dụ `ICurrentOwner`, `IClock`, `IStudyLogService`. |
| Port công khai | Port nằm trong namespace `...Modules.<Tên>.Ports`; là cách duy nhất để module này dùng module khác. |
| Module | Một lát cắt theo nghiệp vụ (Platform, Subjects, Calendar, Plans, Tasks, Cards, Focus, Music, Today) nằm trong từng project. |
| Global Query Filter | Bộ lọc EF Core tự thêm điều kiện `OwnerId` vào mọi truy vấn. |
| Composition root | Nơi duy nhất nối các tầng với nhau (`Program.cs`). |
| Baseline migration | Migration đầu tiên tạo sẵn toàn bộ bảng Must và Should đã xếp Sprint (task S0-11). |
