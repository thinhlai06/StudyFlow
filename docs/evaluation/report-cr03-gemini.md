# CR-03 · Ghép đúng thêm một cặp nhờ Gemini

Ngày 27/12/2026, [Gemini 3.5 Flash-Lite](https://aistudio.google.com/docs/models/gemini-3.5-flash-lite) trả về thuộc tính hợp lệ cho cả 26 ảnh. Ở v1.1, số cặp phân loại đúng tăng từ **27 lên 28 trong 36 cặp gốc**. Trên 12 cặp giữ lại vẫn đúng 10. Số lần ghép nhầm giữ nguyên trên cả hai tập.

## Kết quả ở ngưỡng 0,55

Giữ nguyên 80 văn bản nền, [công thức CR-02](../specs/CR-02-free-vision.md) và toàn bộ mẫu số. Các cặp không dùng được thuộc tính vẫn nhận điểm nền. TP là ghép đúng, FP là ghép nhầm, FN là bỏ sót và TN là loại đúng.

| Tập | Cách chấm | TP | FP | FN | TN | Precision | Recall | F1 | Accuracy |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 36 gốc | v1.0 | 13 | 11 | 1 | 11 | 54,17% | 92,86% | 68,42% | 66,67% |
| 36 gốc | v1.0 + Gemini | 14 | 11 | 0 | 11 | 56,00% | 100% | 71,79% | 69,44% |
| 36 gốc | v1.1 | 13 | 8 | 1 | 14 | 61,90% | 92,86% | 74,29% | 75,00% |
| 36 gốc | v1.1 + Gemini | 14 | 8 | 0 | 14 | 63,64% | 100% | 77,78% | 77,78% |
| 12 giữ lại | v1.0 có hoặc không có Gemini | 6 | 6 | 0 | 0 | 50,00% | 100% | 66,67% | 50,00% |
| 12 giữ lại | v1.1 có hoặc không có Gemini | 6 | 2 | 0 | 4 | 75,00% | 100% | 85,71% | 83,33% |

Chênh lệch tính bằng điểm phần trăm trước khi làm tròn.

| Tập | So với nền | Precision | Recall | F1 | Accuracy |
|---|---|---:|---:|---:|---:|
| 36 gốc | v1.0 | +1,83 | +7,14 | +3,37 | +2,78 |
| 36 gốc | v1.1 | +1,73 | +7,14 | +3,49 | +2,78 |
| 12 giữ lại | Cả hai phiên bản | 0 | 0 | 0 | 0 |

## Vì sao chỉ có một cặp thay đổi?

- 14 ảnh gốc đủ điều kiện tạo thành 11 cặp có thể so sánh. Cổng thời gian loại EN-05 trước bước chấm, còn 10 cặp thực sự dùng thuộc tính.
- Chỉ P-07 chuyển từ bỏ sót sang ghép đúng. Điểm tăng từ 0,54767 lên 0,61836 ở v1.1 và từ 0,54777 lên 0,61846 ở v1.0. Kết quả đạt [giới hạn đã tính trước](report-cr02-vision.md) cho công thức và bộ ảnh này.
- 12 ảnh giữ lại đủ điều kiện thuộc sáu cặp dương đã được nhận đúng. Sáu cặp âm vẫn dùng điểm nền do giới hạn quyền sử dụng ảnh. Chưa có bằng chứng Gemini giảm ghép nhầm hay giúp tổng quát hóa. Giữ nguyên thuật toán trên Render.

## Đối chiếu và chi phí

Kiểm tra Free tier của dự án, [giá Standard](https://aistudio.google.com/docs/pricing#gemini-3.5-flash-lite) và hạn mức trước khi chạy. Hạn mức quan sát được cho model này là 15 yêu cầu/phút, 250.000 token đầu vào/phút và 500 yêu cầu/ngày. Phép đo dùng 26 yêu cầu phân tích ảnh, không chuyển tuyến hay thử lại. Hạn mức và giá có thể thay đổi.

Từ gốc kho, dùng `python -m evaluation.gemini` để đo nền và `python -m evaluation.gemini --replay` để dùng bộ nhớ đệm trên máy đã đo. Lần phát lại cho kết quả trùng khớp ở cả bốn phép so sánh. Đã đếm lại từng dự đoán và đối chiếu TP/FP/FN/TN. Máy khác chưa có bộ nhớ đệm sẽ chỉ thấy kết quả nền.

Chỉ chạy trực tuyến sau khi thỏa [các điều kiện CR-03](../specs/CR-03-gemini.md). Kết quả mới từ mô hình từ xa có thể khác. Không đưa khóa hoặc bộ nhớ đệm vào Git.
