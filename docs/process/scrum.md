# Quy trình Scrum Rút gọn (3 Sprint × 7 Ngày)

Nhóm 4 thành viên áp dụng Scrum rút gọn tối ưu cho tiến độ 21 ngày (mỗi thành viên ~3 giờ/ngày).

## 1. Vai trò trong Nhóm

- **Thịnh — Scrum Master (SM) & Tech Lead:** Điều phối nghi thức, giữ sạch kiến trúc Hexagonal DAG 4 tầng, review PR `migration` và bảo mật, phụ trách `platform`, `auth`, `matching`, `evaluation`.
- **Hiếu — Product Owner (PO) & BA Lead:** Quản lý Backlog, nghiệm thu AC theo góc nhìn sinh viên/kiểm duyệt viên, phụ trách `reports` và thu thập ảnh thật không PII cho bộ đánh giá.
- **Quang Anh — Developer:** Phụ trách `claims` (FSM `ON_HOLD`, khóa ACID, mã bàn giao), khung Responsive Shell (`US-08`) và phần Anti-Spam Claim của `CR-01`.
- **Dũng — Developer:** Phụ trách `moderation` (bàn làm việc 2 cột, Lightbox, Audit Log, Dashboard) và `notifications` (In-App Notification Center).

## 2. Nghi thức trong Mỗi Sprint (7 Ngày)

| Nghi thức | Thời điểm | Thời lượng | Đầu ra |
|---|---|---|---|
| Sprint Planning | Sáng Ngày 1 của Sprint | 45 phút | Chốt danh sách US, thứ tự port chặn nhau, hạn nội bộ |
| Daily Standup (nhắn/họp ngắn) | 21:00 hằng ngày | 10 phút | Hôm nay xong gì, mai làm gì, đang bị chặn ở port/migration nào |
| Check-in Giữa Sprint | Tối Ngày 4 của Sprint | 15 phút | So tiến độ thực tế với mục tiêu, kích hoạt cắt giảm sớm nếu cần |
| Sprint Review & Demo | Chiều Ngày 7 | 30 phút | Demo trực tiếp trên link Render thật; PO nghiệm thu từng AC |
| Sprint Retrospective | Ngay sau Review | 15 phút | 1 điều làm tốt, 1 điều sửa ngay ở Sprint sau; hiệu chỉnh năng suất SP |

## 3. Quy tắc Xử lý Khi Trễ Tiến độ (Thứ tự Cắt giảm An toàn)

Nếu đến tối Ngày 4 tỷ lệ hoàn thành dưới 50% hoặc gặp rủi ro kỹ thuật:
1. **Giữ nguyên 100% nhóm Must cốt lõi** (đặc biệt: Auth, CRUD Lost/Found + R2 Blur, Matching + Đánh giá 36 cặp, Claim kín, Moderator 2 cột + Handover Code + Audit Log, và `CR-01` + Regression Tests).
2. **Thứ tự cắt giảm Should khi thiếu thời gian:** cắt trước `US-20` (đối chứng ONNX, giữ nguyên `lightweight` cho báo cáo 36+12 cặp) → rút gọn biểu đồ nâng cao của `US-18` (giữ KPI thẻ đếm) → rút gọn bộ lọc nâng cao của `US-17` (giữ tab danh sách & Phiếu nhận đồ).
3. **Không bao giờ cắt** kiểm thử tự động, kiểm thử phân quyền `orig.webp`, hay quy trình review chéo.
