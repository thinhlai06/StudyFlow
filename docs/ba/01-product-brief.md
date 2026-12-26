# 01. Product Brief (Tóm tắt Sản phẩm)

## Tầm nhìn

**CampusFind** là ứng dụng web thông minh hỗ trợ sinh viên và cán bộ trong khuôn viên đại học tìm lại đồ thất lạc nhanh chóng thông qua **xếp hạng gợi ý khớp đa tín hiệu tiếng Việt** và **quy trình xác minh quyền sở hữu bảo vệ riêng tư có kiểm duyệt**.

## Vấn đề thực tế

Tại hầu hết các trường đại học hiện nay, việc tìm đồ rơi và trả đồ nhặt được diễn ra rời rạc qua nhóm Facebook/Zalo hoặc hộp đồ tại các phòng bảo vệ:
1. **Tin đăng trôi nhanh và không chuẩn hóa:** Mô tả tự do, thiếu phân loại khu vực/danh mục khiến người mất rất khó rà soát sau vài giờ.
2. **Rủi ro nhận vơ và lộ dữ liệu cá nhân (PII):** Đăng ảnh gốc rõ nét của ví, điện thoại, thẻ sinh viên hoặc công khai số điện thoại tạo cơ hội cho kẻ xấu mạo nhận hoặc quấy rối.
3. **Thiếu minh bạch chuỗi lưu giữ:** Không biết món đồ đang ở quầy nào, đã có ai xác minh hay chưa, và không có nhật ký kiểm toán khi trao trả.

## Giải pháp cốt lõi

CampusFind gom trọn chuỗi nghiệp vụ thành một vòng lặp an toàn khép kín:

```
Đăng tin (LOST / FOUND)  →  Gợi ý khớp đa tín hiệu  →  Xác minh kín (Claim)  →  Kiểm duyệt 2 cột  →  Bàn giao mã 6 ký tự
(Che mờ ảnh nhạy cảm,       (Text tiếng Việt + Ảnh      (Bằng chứng bí mật,     (Ảnh gốc + Ghi chú     (Xác nhận 2 bên,
 che MSSV, ẩn liên hệ)       nhẹ + Ngữ cảnh khuôn viên)  ảnh chứng minh riêng)   bí mật vs Claim)       tự đóng tin LOST)
```

| Giai đoạn | Tính năng chủ chốt | Module sở hữu |
|---|---|---|
| Tiếp nhận & Tìm kiếm | Đăng tin `LOST`/`FOUND` (<45 giây), nén ảnh client, xóa EXIF, che mờ ảnh nhạy cảm trên R2, lọc công khai | `reports`, `platform` |
| Xếp hạng gợi ý khớp | TF-IDF tiếng Việt (có dấu & không dấu) + Center-HSV/HOG-lite/pHash + Đồ thị 8 khu vực & Thời gian | `matching`, `evaluation` |
| Xác minh & Thông báo | Thông báo In-App khi có khớp/đổi trạng thái, gửi Claim bí mật, giữ trạng thái `ON_HOLD` khi cạnh tranh | `claims`, `notifications` |
| Kiểm duyệt & Bàn giao | Bàn làm việc 2 cột, cảnh báo nhận vơ chéo tin `LOST`, Lightbox so sánh, mã `handover_code` 2 bên, Audit Log | `moderation`, `claims`, `platform` |

## Loại ứng dụng & Thiết bị mục tiêu

- **Responsive Web App** (React + Vite + TypeScript phục vụ chung trong 1 container FastAPI): tối ưu thao tác một tay cho **Mobile (`375px–390px`)** khi sinh viên chụp ảnh/tìm đồ ngoài khuôn viên, và tối ưu không gian mật độ cao cho **Laptop (`1280px–1440px`)** của Kiểm duyệt viên.
- Giao diện và thuật toán xử lý **100% tiếng Việt** (hỗ trợ có dấu và không dấu).
- Không dùng emoji trong giao diện hay tài liệu; sử dụng bộ biểu tượng **Lucide Icons** và hệ thị giác **Ký Gửi Khuôn Viên**.

## Phạm vi, Nguồn lực & Lịch trình

- **21 User Stories** (**18 Must = 61 SP**, **3 Should = 7 SP** — tổng **68 SP**) trải trên **3 Sprint × 7 ngày (21 ngày)** sau Sprint 0 thiết lập khung nền (`26 SP + 23 SP + 19 SP`).
- **4 thành viên:** Thịnh (SM/Tech Lead), Hiếu (PO/BA Lead), Quang Anh (Dev), Dũng (Dev), trung bình 3 giờ/ngày/người.
- Feature Freeze chiều Ngày 18; Ngày 19–21 dành cho kiểm thử tích hợp, triển khai yêu cầu bảo trì **`CR-01`** trên nhánh riêng sau tag `v1.0.0` và diễn tập demo.

## Tiêu chí thành công (Đáp ứng trọn vẹn Rubric môn học)

| Tiêu chí | Trọng số tham chiếu | Minh chứng bắt buộc |
|---|---|---|
| Ứng dụng chạy thực trên Internet & hoàn thành 18/18 Must | 35% | Link HTTPS Render + Neon + Cloudflare R2 Private, không lỗi Console/500 |
| Thuật toán Matching & Báo cáo đánh giá ≥ 30 cặp | 20% | Bộ 36 cặp v1.0 (+ 12 cặp unseen cho `CR-01`), script tái lập Precision/Recall/F1 |
| Quy trình xác minh bảo vệ riêng tư & Chất lượng kiểm thử | 20% | Kiểm thử cách ly quyền `orig.webp`, khóa duyệt trùng ACID, TDD & Architecture tests |
| Kiến trúc, Mẫu thiết kế & Bộ tài liệu SRS/UML | 15% | Hexagonal DAG 4 tầng, Pattern Rationale, 5 sơ đồ UML, 10 ADR, OpenAPI 3.1 |
| Quản lý Git, Code Review & Bảo trì (`CR-01` + Regression) | 10% | Lịch sử PR kèm bằng chứng tự rà soát và CI, tag `v1.0.0` → `v1.1.0`, Regression tests xanh 100% |

## Ràng buộc hạ tầng

- **Vận hành trong [hạn mức miễn phí](../runbooks/deploy.md)** với 1 container Render Web Service (`512 MB RAM`, đĩa tạm, ngủ sau 15 phút), Neon PostgreSQL 18 (`1 GB/dự án`) và Cloudflare R2 bucket `campusfind` (chế độ Private, tắt `r2.dev`, Standard 10 GB-tháng, 0 phí băng thông ra).
- Duy trì mức tiêu thụ bộ nhớ nền `~170–190 MB RSS` (trần ổn định DoD `<= 220 MB`, cảnh báo sớm `> 300 MB`, đỉnh `< 350 MB` trong trần cứng `512 MB`), không đóng gói `torch`/`opencv`/`scikit-learn` vào image production.
