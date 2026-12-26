# Quy trình Scrum Rút gọn (3 Sprint × 7 Ngày)

Kế hoạch ban đầu ước tính 21 ngày sau Sprint 0 cho 4 người, mỗi người khoảng 3 giờ/ngày. Khi phát triển cá nhân, một người đảm nhiệm mọi vai trò, tự đối chiếu tiêu chí nghiệm thu và ghi kết quả theo [quy trình Git](git-workflow.md). Phân công và lịch dưới đây là cơ sở ước lượng ban đầu.

## 1. Vai trò trong Nhóm

- **Thịnh — Scrum Master (SM) & Tech Lead:** Điều phối nghi thức, giữ sạch kiến trúc Hexagonal DAG 4 tầng, review PR `migration` và bảo mật (`R1–R10, R12`), phụ trách `platform`, `auth`, `matching`, `evaluation` (DRI `US-19`) và DRI điều phối bảo trì `CR-01` (`US-21`).
- **Hiếu — Product Owner (PO) & BA Lead:** Quản lý Backlog, nghiệm thu AC theo góc nhìn sinh viên/kiểm duyệt viên, phụ trách luồng ghi & bảo mật ảnh của `reports` (`US-04`, `US-05`), thu thập ảnh thật không PII & gán nhãn bộ 36+12 cặp đánh giá (`US-19`, `CR-01`), và phần hết hạn 30 ngày + dọn R2 của `CR-01`.
- **Quang Anh — Developer:** Phụ trách `claims` (FSM `ON_HOLD`, khóa ACID, mã bàn giao, `US-17` theo dõi cá nhân, chống spam `429` của `CR-01`), phần danh mục & chi tiết phân tầng của `reports` (`US-03`, `US-07`), và khung Responsive Shell (`US-08`).
- **Dũng — Developer:** Phụ trách `moderation` (bàn làm việc 2 cột, Lightbox, Audit Log, Revoke/Remove, Dashboard), `notifications` (`US-11` In-App Notification Center ngay Sprint 1), phần bảng tin & tìm kiếm tiếng Việt của `reports` (`US-06`), và workflow Cron + thông báo hết hạn + UI `429` của `CR-01`.

## 2. Nghi thức trong Mỗi Sprint (7 Ngày)

| Nghi thức | Thời điểm | Thời lượng | Đầu ra |
|---|---|---|---|
| Sprint Planning | Sáng Ngày 1 của Sprint | 45 phút | Chốt danh sách US, thứ tự port chặn nhau, hạn nội bộ |
| Daily Standup (nhắn/họp ngắn) | 21:00 hằng ngày | 10 phút | Hôm nay xong gì, mai làm gì, đang bị chặn ở port/migration nào |
| Check-in Giữa Sprint | Tối Ngày 4 (S1: Ngày 4; S2: Ngày 11; **S3: Tối Ngày 16** — trước Feature Freeze) | 15 phút | So tiến độ thực tế với mục tiêu, kích hoạt cắt giảm Should sớm nếu cần |
| Sprint Review & Demo | Chiều Ngày 7 (S1: Ngày 7; S2: Ngày 14; S3: Ngày 21 kèm Diễn tập Demo) | 30 phút | Demo trực tiếp trên link Render thật; PO nghiệm thu từng AC |
| Sprint Retrospective | Ngay sau Review | 15 phút | 1 điều làm tốt, 1 điều sửa ngay ở Sprint sau; hiệu chỉnh năng suất SP |

### Nhịp đặc thù của Sprint 3 (Ngày 15 – 21)

- **Tối Ngày 16:** Check-in giữa Sprint 3 (sớm hơn 2 ngày để kịp kích hoạt cắt giảm nhóm `Should` trước Feature Freeze).
- **17:00 Ngày 18 (Feature Freeze `v1.0.0`):** Merge sạch toàn bộ 18/18 Must + các Should đã hoàn thành, CI xanh 100%, gắn tag **`v1.0.0`** trên `main`.
- **Ngày 19 – 20 (Bảo trì `CR-01` → `v1.1.0`):** Mở nhánh `maintenance/CR-01-...` sau tag `v1.0.0`, hợp nhất các sub-PR đã được tự rà soát, chạy xanh bộ `tests/regression/` và đối chứng 36 frozen + 12 unseen holdout pairs, gắn tag **`v1.1.0`**.
- **Ngày 21:** Sprint 3 Review, Retrospective cuối dự án và Diễn tập Demo hoàn chỉnh.

## 3. Quy tắc Xử lý Khi Trễ Tiến độ (Thứ tự Cắt giảm An toàn)

Nếu đến mốc Check-in Giữa Sprint tỷ lệ hoàn thành dưới 50% hoặc gặp rủi ro kỹ thuật:
1. **Giữ nguyên 100% nhóm Must cốt lõi (18 US — 61 SP)** (Auth, CRUD Lost/Found + R2 Blur, Tìm kiếm công khai, Thông báo In-App, Matching + Đánh giá 36 cặp, Claim kín, Moderator 2 cột + Handover Code + Audit Log + Revoke/Remove, và `CR-01` + Regression Tests).
2. **Thứ tự cắt giảm 3 US nhóm Should khi thiếu thời gian:**
   1. Cắt trước `US-20` (đối chứng ONNX, giữ nguyên chiến lược `lightweight` cho báo cáo 36+12 cặp).
   2. Rút gọn biểu đồ nâng cao của `US-18` (giữ các thẻ KPI bắt buộc và danh sách quá hạn 72h).
   3. Rút gọn bộ lọc nâng cao của `US-17` (giữ danh sách 3 tab, Phiếu nhận đồ và ô nhập mã của Finder).
3. **Không bao giờ cắt** kiểm thử tự động, kiểm thử phân quyền `orig.webp`, kiểm thử đồng thời ACID, hay quy trình tự rà soát.
