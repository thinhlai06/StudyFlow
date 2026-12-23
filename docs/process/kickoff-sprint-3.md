# Kickoff Sprint 3 (Ngày 15 – 21 · 6 US + Phần 2 US-19 · 19 SP): Bàn giao 2 Bên, Đánh giá 36 Cặp, Tag `v1.0.0` & Bảo trì `CR-01`

## Mục tiêu Sprint 3

Hoàn tất vòng đời trao trả (`confirm-handover`, `revoke`, `remove`, trang cá nhân, Dashboard Moderator), hoàn thiện báo cáo thực nghiệm **36 cặp** (+ đối chứng ONNX), **chốt Feature Freeze & gắn tag `v1.0.0` lúc 17:00 Ngày 18**, sau đó triển khai trọn vẹn Yêu cầu Bảo trì **`CR-01`** (`v1.1.0`) kèm 12 cặp unseen holdout và bộ `tests/regression/`, kết thúc bằng Sprint Review, Retrospective và diễn tập demo.

## Phân công Sprint 3 (Tổng 19 SP · Mọi thành viên `<= 6.5 SP`)

- **Thịnh (5.5 SP):** `US-19` Phần 2/2 runner & báo cáo (2.0/4 SP, DRI), `US-20` ONNX (2 SP), `US-21` CR-01 Matching v1.1 + Regression (1.5/4 SP, DRI)
- **Hiếu (1.0 SP + PO QA `v1.0.0`/`v1.1.0`):** `US-21` CR-01 hết hạn 30 ngày + dọn R2 (`media_purged_at`) & tạo 12 cặp unseen holdout **sau tag `v1.0.0`** (1.0/4 SP)
- **Quang Anh (6.0 SP):** `US-15` (3 SP), `US-17` (2 SP), `US-21` CR-01 chống spam Claim `429` (1.0/4 SP)
- **Dũng (6.5 SP):** `US-16` (3 SP), `US-18` (3 SP), `US-21` CR-01 GitHub Actions cron + thông báo `REPORT_EXPIRED` + UI `429` (0.5/4 SP)

## Kế hoạch theo Ngày

| Ngày | Thịnh (SM · 5.5 SP) | Hiếu (PO · 1.0 SP + QA) | Quang Anh (6.0 SP) | Dũng (6.5 SP) |
|---|---|---|---|---|
| **15** | Xây CLI `python -m evaluation.evaluate_matching` chạy tái lập 36 cặp, xuất bảng ngưỡng, Recall@5, MRR & độ trễ (`US-19` Phần 2) | Chạy & chốt `test_dataset_integrity.py` xác thực `pairs_v1.json` + `background_corpus.json` (`US-19`) | Cài đặt `US-15` (`GET /me/finder-handovers`, `confirm-handover` trả `ConfirmHandoverResponse`, commit số lần sai trước `400`/`423`, khóa `{found, lost, *other_found_ids} ORDER BY id ASC`) | Cài đặt `US-16` (`revoke` khôi phục `pre_hold_status` + báo Finder, `remove` chuyển `CANCELLED` / unlink `LOST` + xếp `storage_cleanup_queue`) |
| **16** | Xuất `docs/evaluation/report-v1.0.md` từ số đo thật; bắt đầu `US-20` (optional `.[eval-onnx]` MobileNetV3 A/B); **Check-in giữa Sprint 3 (tối Ngày 16)** | Rà soát tiến độ các Must trước mốc Feature Freeze Ngày 18 *(chưa tạo bộ 12 holdout để tránh rò rỉ trước `v1.0.0`)* | Hoàn tất `US-15`; cài đặt `US-17` (Trang *"Của tôi"*: Tin đăng + ô nhập mã của Finder từ `/me/finder-handovers` + Yêu cầu nhận + Phiếu nhận ghim đầu trang) | Hoàn tất `US-16`; bắt đầu `US-18` (Dashboard thống kê tỷ lệ trao trả & hàng đợi quá hạn >24h / >72h) |
| **17** | Hoàn tất `US-20` (so sánh `lightweight_v10` vs `onnx_v10`); rà soát toàn hệ thống chuẩn bị `v1.0.0` | Kiểm thử nghiệm thu toàn bộ `US-01..US-20` trên bản dựng staging/Render | Hoàn tất `US-17` & chạy test hồi quy đầu-cuối cho luồng Claim | Hoàn tất `US-18` & kiểm thử Laptop `1280×768` |
| **18** | **Feature Freeze 17:00:** Merge sạch PR cuối của v1.0, CI xanh 100%, **gắn tag Git `v1.0.0`** | Nghiệm thu mốc `v1.0.0`; bắt đầu tạo nhánh `CR-01` để chuẩn bị 12 cặp unseen holdout | Hỗ trợ sửa lỗi nhỏ trước tag `v1.0.0` | Hỗ trợ sửa lỗi nhỏ trước tag `v1.0.0` |
| **19** | Mở nhánh `maintenance/CR-01-...`: cài sub-PR `CR-01c` (`MatchingScorerV11` + phân cấp màu `"xanh"` + phạt `-0.20`) (`US-21`) | Sub-PR `CR-01a`: migration `expires_at`/`resolved_at`/`media_purged_at` + `REPORT_EXPIRED`, endpoint cron dọn R2 (`report_images` + `claim_evidence_images`), và tạo độc lập 12 cặp unseen `pairs_cr01_holdout.json` (`US-21`) | Sub-PR `CR-01b`: chống spam Claim (`>=3 lần` / cooldown `15 phút` → `429 Retry-After`, kiểm `409` active trước `429`) (`US-21`) | Sub-PR `CR-01d`: GitHub Actions `cr01-daily-expiry.yml`, thông báo `REPORT_EXPIRED` & UI `429` trong `BlindProofClaimModal` (`US-21`) |
| **20** | Hoàn thiện `tests/regression/test_cr01_regression.py` + `report-cr01-comparison.md` (36 frozen + 12 unseen); review chéo các sub-PR & merge `CR-01` → **tag `v1.1.0`** | Kiểm thử toàn bộ luồng trên link Render thật sau deploy `v1.1.0` | Kiểm tra bảo mật & 0 lỗi Console trên Mobile `375px–390px` | Kiểm tra Bàn kiểm duyệt & Dashboard trên Laptop `1280px` |
| **21** | Đóng gói bằng chứng Git/PR/TDD/Arch/Eval; **Sprint 3 Review, Retrospective & Diễn tập Demo** | Dẫn kịch bản Demo theo góc nhìn người dùng | Trình bày phần bảo mật Claim & FSM | Trình bày phần Bàn kiểm duyệt 2 cột & Audit Log |

## Thứ tự Cắt giảm nếu trễ tại Check-in Tối Ngày 16

1. Cắt `US-20` (ONNX đối chứng — vẫn giữ nguyên chiến lược nhẹ & báo cáo 36+12 cặp).
2. Rút gọn biểu đồ phụ của `US-18` (giữ các thẻ KPI bắt buộc & danh sách quá hạn 72h).
3. Rút gọn bộ lọc nâng cao của `US-17` (giữ danh sách 3 tab, Phiếu nhận đồ & ô nhập mã của Finder).
4. **Tuyệt đối không cắt:** 18/18 Must (bao gồm `US-15`, `US-16`, `US-19` 36 cặp), tag `v1.0.0` và `US-21` (`CR-01` + Regression Tests).
