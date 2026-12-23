# Kickoff Sprint 2 (Ngày 8 – 14): Matching Đa tín hiệu, Claim Kín & Kiểm duyệt 2 Cột

## Mục tiêu Sprint 2

Hoàn thiện "bộ não" và quy trình bảo vệ riêng tư lõi của CampusFind: tự động xếp hạng gợi ý khớp đa tín hiệu (Văn bản tiếng Việt + Đặc trưng ảnh + Ngữ cảnh), thông báo In-App khi có khớp hoặc đổi trạng thái, nộp/bổ sung/rút Claim bằng chứng kín, và vận hành Bàn làm việc Kiểm duyệt viên 2 cột kèm Lightbox, khóa ACID `ON_HOLD` và mã bàn giao 6 ký tự.

## Kế hoạch theo Ngày

| Ngày | Thịnh (SM) | Hiếu (PO) | Quang Anh | Dũng |
|---|---|---|---|---|
| **8** | Triển khai `matching/domain/` thuần Python: chuẩn hóa `đ->d`, TF-IDF, Center-HSV, HOG-lite 32d, pHash (`US-09`) | Sửa lỗi nhỏ tồn từ S1 (nếu có); phối hợp nối `IImageFeaturePort` khi upload ảnh | Chốt `claims/ports.py` + viết migration bảng `claims`, `claim_evidence_images` kèm 2 partial unique index (`US-12`, `US-14`) | Triển khai `notifications` (bảng, API đọc/đánh dấu đọc, Chuông In-App polling 60s tab visible — `US-11`) |
| **9** | Nối `ReportPublishedEvent` -> `IMatchingService`, `Low-Text Gate`, `Dynamic Weighting` (`US-09`) | Chụp đợt 1 (12 ảnh thật đa phông nền không PII) cho bộ đánh giá `US-19` | Hoàn tất backend `US-12` (gửi/bổ sung/rút Claim, chặn self-claim, ACL ảnh Claim) | Hoàn tất `US-11`; bắt đầu backend `GET /moderation/queue` (nhóm theo món `FOUND`) & case detail (`US-13`) |
| **10** | Hoàn tất `US-09` (kèm test không Oracle leakage) | Chụp đợt 2 (12 ảnh thật + Hard-Negative cùng mặt bàn) & nén WebP `<80 KB` | Giao diện Modal Claim kín + Proof Coach + upload 2 ảnh (`US-12`) | Hoàn tất API `request-info`, `reject`, `audit-logs` & cảnh báo tin `LOST` trùng (`US-13`) |
| **11** | Check-in giữa Sprint; xây API & UI Gợi ý khớp giải thích bậc 10% (`US-10`) | Soạn nháp 36 cặp JSON (`pairs_v1.json`) đúng phân bổ 14/12/10 + `background_corpus.json` | Cài đặt `approve_claim` với khóa `SELECT FOR UPDATE`, `ON_HOLD` (`pre_hold_status`) & mã 6 ký tự Crockford (`US-14`) | Dựng Bàn làm việc Moderator 2 cột (`1280px+`) + Lightbox so sánh song song + Audit Dialog (`US-13`) |
| **12–13** | Hoàn tất `US-10` (Thước đo 10 vạch, nút Dismiss & gửi Claim nhanh); review concurrency test `US-14` | Rà soát 0 PII & 0 EXIF toàn bộ ảnh `US-19`; test luồng ghép khớp đầu-cuối | Hoàn tất `US-14` (kèm test 2 Moderator duyệt song song -> 1 thắng, 1 nhận `409`; test không lộ mã cho Mod) | Hoàn tất `US-13` (modal cảnh báo chưa xem Claim cạnh tranh, không enum kỹ thuật) |
| **14** | Sprint Review trên Render thật; Retrospective | Nghiệm thu `US-09..US-14` theo AC | Kiểm thử trình duyệt Mobile `390px` (Claim + Phiếu nhận) | Kiểm thử trình duyệt Laptop `1280×768` (Bàn kiểm duyệt 2 cột) |

## Điểm kiểm tra Go / No-Go Cuối Sprint 2

- Test đồng thời 2 yêu cầu `approve` chạy xanh 100% trên PostgreSQL thật (`1 × 200`, `1 × 409`).
- Bộ 24 ảnh thật đa phông nền (đã sạch EXIF/PII) sẵn sàng trong nhánh chuẩn bị cho `US-19` đầu Sprint 3.
