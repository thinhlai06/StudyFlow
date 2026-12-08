# Kickoff và Sprint Planning 1

Chương trình khởi động Sprint 1 (Ngày 1, 45 phút, cả 4 người; Thịnh chủ trì, Hiếu trình bày ưu tiên và AC). Kế hoạch 3 Sprint: [sprint-plan.md](sprint-plan.md). Nghi thức chung: [scrum.md](scrum.md).

## Mục tiêu của buổi

- Mỗi người biết việc của mình, đọc được spec và issue của nó, và chạy được dự án trên máy.
- Cả nhóm thống nhất cách làm: nhánh, PR, review, dùng AI agent.
- Chốt những điểm mà spec đã đề xuất cần người xác nhận.

## Chuẩn bị trước buổi (khoảng 40 phút, mỗi người)

Đọc theo thứ tự:

1. [AGENTS.md](../../AGENTS.md) (ngắn, 10 phút)
2. [git-workflow.md](git-workflow.md) và [dor-dod.md](dor-dod.md), kể cả mục "Sửa spec sau khi đã giao việc"
3. [hexagonal-guide.md](../architecture/hexagonal-guide.md) và [module-map.md](../architecture/module-map.md)
4. Spec của **bạn** (liệt kê ở [sprint-plan.md](sprint-plan.md), mục Issue và spec) và issue tương ứng
5. Bất kỳ quy tắc R nào được spec nhắc ([05-business-rules.md](../ba/05-business-rules.md))

Và chạy được dự án: làm theo "Bắt đầu trong 10 phút" ở [README.md](../../README.md). Cần: `dotnet build` xanh, `dotnet test` xanh (với PostgreSQL), mở được http://localhost:5080.

## Chương trình (45 phút)

| Phút | Nội dung | Ai |
|---|---|---|
| 0 đến 5 | Mục tiêu Sprint 1: có link deploy HTTPS, mỗi người có một lát cắt chạy được đầu đến cuối | Thịnh |
| 5 đến 15 | Sản phẩm và phạm vi: học sinh, một "ngày học trọn vẹn", AC của 9 US, điều không làm (Ngoài phạm vi trong spec) | Hiếu |
| 15 đến 25 | Cách làm việc: spec-driven (spec, hợp đồng, test đỏ, code), nhánh → PR → `main`, CI xanh là điều kiện merge, squash merge, CODEOWNERS; hexagonal và ranh giới module; `OwnerId` chỉ từ `ICurrentOwner` | Thịnh |
| 25 đến 35 | Việc nền và thứ tự phụ thuộc: bảng "Việc nền phải xong sớm" và "Thứ tự gợi ý theo ngày" ở sprint-plan.md; ai chặn ai; ai pair với ai Ngày 1 và 2 | Thịnh |
| 35 đến 42 | Xác nhận SP và người nhận từng US; những điểm cần quyết định (bảng dưới) | Cả nhóm |
| 42 đến 45 | Chốt: mỗi người nói bước đầu tiên của mình hôm nay; giờ Daily | Thịnh |

## Điểm cần chốt trong buổi

Các quyết định này nằm trong spec dưới dạng đề xuất; nếu ai không đồng ý, sửa spec trước khi code (theo quy tắc sửa spec).

| Điểm | Spec | Người quyết |
|---|---|---|
| Cách deploy: image qua GHCR hay Render tự build; thử thật Ngày 2 đến 3 | US-03 | Thịnh |
| Không tạo không gian cho `/api/*`; không dùng anti-forgery token | US-02 | Thịnh |
| Ngưỡng "thuộc" của thẻ là khoảng hẹn từ 21 ngày | US-21 | Quang Anh, Hiếu |
| Nội dung thẻ lưu văn bản thuần với `**đậm**` và `- ` (không lưu HTML) | US-22 | Quang Anh, Hiếu |
| Lịch hiển thị theo múi giờ trình duyệt; sự kiện cả ngày lưu dạng ngày trôi nổi | US-11, US-12a | Hiếu, Thịnh |
| Khối "Phiên hôm nay" chỉ hiện tổng phút (chưa có API liệt kê phiên) | US-28 | Hiếu |
| Phiên Pomodoro hết hạn lúc vắng mặt quá 5 phút thì hủy | US-28 | Dũng, Hiếu |

## Ngày 1 và Ngày 2: pair và xác nhận spec

- **Pair**: Thịnh pair với Quang Anh và Dũng (hai buổi, khoảng 90 phút mỗi buổi): đi qua một lát cắt nhỏ từ Domain đến Web, viết một test đỏ rồi cho xanh. Hiếu làm Domain và Application của lịch bằng port giả trong lúc chờ US-04.
- **Xác nhận spec** (chủ module): đọc xong, để lại một bình luận trên issue của mình: "Đã đọc spec, xác nhận" hoặc danh sách điểm cần sửa, kèm PR sửa spec nếu có. Hạn: hết Ngày 2.
- **Duyệt AC** (Hiếu): bình luận trên từng issue của Sprint 1 khi AC đúng hoặc cần sửa. Hạn: hết Ngày 2.
- Spec sai hoặc thiếu: sửa theo [dor-dod.md](dor-dod.md), mục "Sửa spec sau khi đã giao việc"; báo ở Daily nếu ảnh hưởng người khác.

## Quy ước làm việc trong Sprint

- Daily mỗi ngày cùng khung giờ: hôm qua làm gì, hôm nay làm gì, vướng gì. Bị chặn quá 30 phút thì báo ngay.
- PR dưới khoảng 400 dòng, tiêu đề `[US-xx] ...` bằng tiếng Việt, ghi `Closes #<số issue>`. Rebase `main` trước khi mở PR; chạy `dotnet build` và `dotnet test`.
- Review trong 24 giờ; người review ưu tiên là chủ module theo [CODEOWNERS](../../.github/CODEOWNERS). Không bắt buộc approve, nhưng nên có người khác xem trước hoặc sau khi merge; merge khi CI xanh.
- Dùng AI agent được, nhưng: đọc [AGENTS.md](../../AGENTS.md); không dán chuỗi kết nối hay khóa vào agent; **không thêm** `Co-Authored-By` hay dòng ghi công AI vào commit, PR, issue (lịch sử Git dùng để đánh giá đóng góp từng người); bạn vẫn chịu trách nhiệm hiểu và kiểm tra đoạn code đó.
- Có migration: gắn label `migration`, hỏi ở Daily nếu đã có PR khác cũng có migration.
- Bị vướng spec, kiến trúc hay cần file của module khác: dừng và hỏi (đừng đoán, đừng lách luật Architecture.Tests).

## Sau buổi

Thịnh cập nhật Sprint Goal vào mô tả milestone *Sprint 1*, và ghi lại những điểm đã chốt hoặc đã sửa spec vào issue tương ứng.
