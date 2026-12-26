# Kickoff Sprint 2 (Ngày 8 – 14 · 5 US + Phần 1 US-19 · 23 SP): Matching Đa tín hiệu, Claim Kín & Kiểm duyệt 2 Cột

## Mục tiêu Sprint 2

Hoàn thiện "bộ não" và quy trình bảo vệ riêng tư lõi của CampusFind: tự động xếp hạng gợi ý khớp đa tín hiệu (Văn bản tiếng Việt + Đặc trưng ảnh + Ngữ cảnh), hiển thị giải thích bậc 10%, nộp/bổ sung/rút Claim bằng chứng kín, vận hành Bàn làm việc Kiểm duyệt viên 2 cột kèm Lightbox, khóa ACID `ON_HOLD` và mã bàn giao 6 ký tự; đồng thời hoàn thiện bộ 24 ảnh thật không PII & gán nhãn 36 cặp sẵn sàng cho `US-19`.

## Phân công Sprint 2 (Tổng 23 SP · Mọi thành viên `<= 8 SP`)

- **Thịnh (8 SP):** `US-09` (5), `US-10` (3)
- **Hiếu (2 SP + PO QA S1/S2):** `US-19` Phần 1/2 (2.0/4 SP — chọn 24 ảnh thật có giấy phép, đa phông nền không PII & gán nhãn `pairs_v1.json` + `background_corpus.json`)
- **Quang Anh (8 SP):** `US-12` (4), `US-14` (4)
- **Dũng (5 SP):** `US-13` (5)

## Kế hoạch theo Ngày

| Ngày | Thịnh (SM · 8 SP) | Hiếu (PO · 2 SP + QA) | Quang Anh (8 SP) | Dũng (5 SP) |
|---|---|---|---|---|
| **8** | Cài `matching/domain/` thuần Python: TF-IDF (`platform/domain/text_norm.py`), Center-HSV `8×4×4`, HOG-lite 32d, `CalibratedPHash` (`US-09`) | Phối hợp nối `IImageFeaturePort` & `ITextFeaturePort` thật vào `composition_root.py` thay `NoOp` S1 | Chốt `claims/ports.py` + migration bảng `claims`, `claim_evidence_images` kèm 2 partial unique index (`US-12`, `US-14`) | Dựng backend `GET /moderation/queue` (4 tab lọc rõ ràng, nhóm theo `FOUND`) & `GET /moderation/reports/{foundReportId}` (`US-13`) |
| **9** | Nối `ReportPublishedEvent` → `IMatchingService`, `Low-Text Gate`, `Dynamic Weighting`, `Δ = found - lost` (`US-09`) | Chọn ảnh đợt 1 (12 ảnh thật đa phông nền không PII cho Positive & Hard-Negative — `US-19` Phần 1) | Hoàn tất backend `US-12` (gửi/bổ sung/rút Claim, chặn self-claim, tích lũy tối đa 2 ảnh, ACL ảnh Claim) | Cài đặt `moderation/presentation/router.py` (`request-info`, `reject`, `audit-logs` theo `report_id`, cảnh báo `poachingAlert` — `US-13`) |
| **10** | Hoàn tất `US-09` (kèm test không Oracle leakage & `recompute` rate limit) | Chọn ảnh đợt 2 (12 ảnh thật còn lại, xóa EXIF, nén WebP mục tiêu `< 80 KB` / cứng `<= 100 KB`) | Giao diện Modal Claim kín + Proof Coach + upload 2 ảnh (`US-12`) | Dựng Bàn làm việc Moderator 2 cột (`1280px+`) + hàng đợi 4 tab (`US-13`) |
| **11** | Check-in giữa Sprint; xây API & UI Gợi ý khớp giải thích bậc 10% (`ROUND_HALF_UP`) & nút Dismiss (`US-10`) | Soạn 36 cặp JSON (`pairs_v1.json` 14/12/10 + `24` đủ ảnh + `12` thiếu ảnh) & `background_corpus.json` (80–100 mẫu) | Cài đặt `IClaimResolutionPort.approve_claim` với khóa `SELECT FOR UPDATE`, `ON_HOLD` (`pre_hold_status`) & mã 6 ký tự 31-char Crockford (`US-14`) | Cài Lightbox so sánh song song ảnh gốc vs bằng chứng + `AuditTrailDialog` (tiếng Việt 100%, không lộ enum) (`US-13`) |
| **12–13** | Hoàn tất `US-10` (Thước đo 10 vạch, nút gửi Claim nhanh); review concurrency test `US-14` | Rà soát `0` PII & `0` EXIF toàn bộ 24 ảnh; kiểm thử vòng lặp ghép khớp trên staging | Hoàn tất `US-14` (nối router `/moderation/claims/{claimId}/approve`, test 2 Moderator duyệt song song → `1×200`, `1×409`; test ẩn mã với Mod) | Hoàn tất `US-13` (modal cảnh báo chưa xem Claim cạnh tranh, cảnh báo không lộ ghi chú bí mật khi hỏi thêm) |
| **14** | Sprint Review trên Render thật; Retrospective | Nghiệm thu `US-09, 10, 12, 13, 14` & bàn giao bộ dữ liệu 36 cặp cho đầu S3 | Kiểm thử trình duyệt Mobile `375px–390px` (Claim + Phiếu nhận) | Kiểm thử trình duyệt Laptop `1280×768` (Bàn kiểm duyệt 2 cột) |

## Điểm kiểm tra Go / No-Go Cuối Sprint 2

- Test đồng thời 2 yêu cầu `approve` chạy xanh 100% trên PostgreSQL thật (`1 × 200`, `1 × 409`).
- Bộ 24 ảnh thật đa phông nền (đã sạch EXIF/PII) và `pairs_v1.json` + `background_corpus.json` sẵn sàng để chạy `US-19` đầu Sprint 3.
