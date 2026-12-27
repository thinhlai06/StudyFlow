# CR-04 · Đối chứng màu và hãng công khai

Chạy `python -m evaluation.conflicts` từ gốc kho. Hai phiên bản dùng cùng ảnh, văn bản nền và ngưỡng 0,55. Không gọi dịch vụ bên ngoài.

| Tập | Bản | TP | FP | FN | TN | Precision | Recall | F1 | Accuracy |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 36 gốc | v1.1 | 13 | 8 | 1 | 14 | 61.90% | 92.86% | 74.29% | 75.00% |
| 36 gốc | v1.2 | 13 | 6 | 1 | 16 | 68.42% | 92.86% | 78.79% | 80.56% |
| 12 giữ lại | v1.1 | 6 | 2 | 0 | 4 | 75.00% | 100.00% | 85.71% | 83.33% |
| 12 giữ lại | v1.2 | 6 | 0 | 0 | 6 | 100.00% | 100.00% | 100.00% | 100.00% |

**Đạt điều kiện chọn cho demo** theo [đặc tả](../specs/CR-04-matching.md). Mỗi tập phải giảm số ghép nhầm (FP) và không tăng bỏ sót (FN).

| Cặp đổi dự đoán | v1.1 | v1.2 |
|---|---|---|
| HN-02 | FP | TN |
| HN-05 | FP | TN |
| H-07 | FP | TN |
| H-08 | FP | TN |

Bộ 12 cặp từng dùng cho CR-01, nên đây là kiểm thử hồi quy. Hai tập nhỏ có ảnh lặp. Chưa đánh giá trên tập độc lập mới. Người dùng có thể nhớ sai màu hoặc nêu hãng của phụ kiện. Các trường hợp đó có nguy cơ mất gợi ý.
