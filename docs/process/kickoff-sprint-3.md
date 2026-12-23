# Kickoff Sprint 3 (Ngày 15 – 21): Bàn giao 2 Bên, Đánh giá 36 Cặp, Tag `v1.0.0` & Bảo trì `CR-01`

## Mục tiêu Sprint 3

Hoàn tất vòng đời trao trả (`confirm-handover`, `revoke`, `remove`, trang cá nhân, Dashboard Moderator), hoàn thiện báo cáo thực nghiệm **36 cặp** (+ đối chứng ONNX), **chốt Feature Freeze & gắn tag `v1.0.0` vào chiều Ngày 18**, sau đó triển khai trọn vẹn Yêu cầu Bảo trì **`CR-01`** (`v1.1.0`) kèm bộ `tests/regression/` và diễn tập demo.

## Kế hoạch theo Ngày

| Ngày | Thịnh (SM) | Hiếu (PO) | Quang Anh | Dũng |
|---|---|---|---|---|
| **15** | Xây CLI `evaluate_matching.py` chạy tái lập 36 cặp, xuất bảng ngưỡng, Recall@5, MRR & độ trễ (`US-19`) | Hoàn thiện `pairs_v1.json`, `background_corpus.json` & test kiểm định dataset (`US-19`) | Cài đặt `US-15` (`confirm-handover`, khóa 5 lần sai, hạn 72h, đóng đồng thời `FOUND` + `LOST`, tự rút Claim anh em) | Cài đặt `US-16` (`revoke` khôi phục `pre_hold_status` & `remove` chuyển `CANCELLED` + xếp hàng đợi xóa R2) |
| **16** | Xuất `docs/evaluation/report-v1.0.md` từ số đo thật; bắt đầu `US-20` (optional `.[eval-onnx]` MobileNetV3 A/B) | Chuẩn bị 12 cặp unseen holdout (`pairs_cr01_holdout.json`) giữ kín cho `CR-01` | Hoàn tất `US-15` & cài đặt `US-17` (Trang *"Của tôi"*: Tin đăng + ô nhập mã của Finder + Yêu cầu nhận + Phiếu nhận) | Hoàn tất `US-16` & bắt đầu `US-18` (Dashboard thống kê tỷ lệ trao trả & quá hạn >72h) |
| **17** | Hoàn tất `US-20` (so sánh `lightweight_v10` vs `onnx_v10`); rà soát toàn hệ thống chuẩn bị `v1.0.0` | Kiểm thử nghiệm thu toàn bộ `US-01..US-20` trên bản dựng staging/Render | Hoàn tất `US-17` & chạy test hồi quy đầu-cuối cho luồng Claim | Hoàn tất `US-18` & kiểm thử Laptop `1280×768` |
| **18** | **Feature Freeze 17:00:** Merge sạch PR cuối của v1.0, CI xanh 100%, **gắn tag Git `v1.0.0`** | Nghiệm thu mốc `v1.0.0` | Hỗ trợ sửa lỗi nhỏ trước tag `v1.0.0` | Hỗ trợ sửa lỗi nhỏ trước tag `v1.0.0` |
| **19** | Mở nhánh `maintenance/CR-01-...`: cài `MatchingScorerV11` + chạy đối chứng 36 frozen & 12 unseen pairs (`US-21`) | Cài phần `CR-01`: migration `expires_at`, lọc lazy & endpoint cron hết hạn 30 ngày + dọn R2 (`US-21`) | Cài phần `CR-01`: chống spam Claim (`>=3 lần` / cooldown `15 phút` → `429 Retry-After`) (`US-21`) | Viết GitHub Actions `cr01-daily-expiry.yml` + thông báo hết hạn & rà soát UI `429` (`US-21`) |
| **20** | Hoàn thiện `tests/regression/test_cr01_regression.py` + `report-cr01-comparison.md`; Review chéo & Merge `CR-01` → **tag `v1.1.0`** | Kiểm thử toàn bộ luồng trên link Render thật sau deploy `v1.1.0` | Kiểm tra bảo mật & 0 lỗi Console trên Mobile `390px` | Kiểm tra Bàn kiểm duyệt & Dashboard trên Laptop `1280px` |
| **21** | Đóng gói báo cáo Git/PR/TDD/Architecture/Evaluation; **Diễn tập Demo trọn vẹn** | Dẫn kịch bản Demo theo góc nhìn người dùng | Trình bày phần bảo mật Claim & FSM | Trình bày phần Bàn kiểm duyệt 2 cột & Audit Log |

## Thứ tự Cắt giảm nếu trễ trước Ngày 18

1. Cắt `US-20` (ONNX đối chứng — vẫn giữ nguyên chiến lược nhẹ & báo cáo 36+12 cặp).
2. Rút gọn biểu đồ phụ của `US-18` (giữ các thẻ KPI bắt buộc & danh sách quá hạn 72h).
3. **Tuyệt đối không cắt:** `US-15`, `US-16`, `US-19` (36 cặp), tag `v1.0.0` và `US-21` (`CR-01` + Regression Tests).
