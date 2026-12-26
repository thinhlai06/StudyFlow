# Đối chứng ghép tin CampusFind v1.1

## Kết quả tại ngưỡng 0,55

Hai bộ chấm dùng cùng 80 văn bản nền và cùng ảnh. Phiên bản mới mở rộng từ đồng nghĩa và trừ 0,20 một lần sau cổng văn bản khi màu hoặc hãng công khai xung đột. Điểm được chặn dưới tại 0.

| Tập | Bộ chấm | TP | FP | FN | TN | FP âm khó | Precision | Recall | F1 |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 36 gốc | lightweight_v10 | 13 | 11 | 1 | 11 | 11 | 0.5417 | 0.9286 | 0.6842 |
| 36 gốc | lightweight_v11 | 13 | 8 | 1 | 14 | 8 | 0.6190 | 0.9286 | 0.7429 |
| 12 giữ lại | lightweight_v10 | 6 | 6 | 0 | 0 | 6 | 0.5000 | 1.0000 | 0.6667 |
| 12 giữ lại | lightweight_v11 | 6 | 2 | 0 | 4 | 2 | 0.7500 | 1.0000 | 0.8571 |

FP là ghép nhầm, FN là bỏ sót. Số cặp âm khó bị ghép nhầm thay đổi từ **11 xuống 8** trên 12 cặp âm khó gốc và từ **6 xuống 2** trên sáu cặp âm khó giữ lại.

### Đối chiếu trên 36 cặp gốc

| Bộ chấm | Precision | Recall | F1 | Recall@5 |
|---|---:|---:|---:|---:|
| lightweight_v10 | 0.5417 | 0.9286 | 0.6842 | 1.0000 |
| lightweight_v11 | 0.6190 | 0.9286 | 0.7429 | 1.0000 |
| onnx_v10 | 0.5600 | 1.0000 | 0.7179 | 1.0000 |

Dòng ONNX lấy từ [phép đo US-20 đã khóa](report-v1.0.md) sau khi kiểm dấu SHA-256. Hai dòng còn lại được tính lại. Recall@5 được đo trước khi cắt ngưỡng.

## Các cặp có ít nhất một dự đoán sai

| Cặp | v1.0 | v1.1 | Văn bản v1.1 | Ảnh | Ngữ cảnh | Đặc điểm đối chiếu |
|---|---|---|---:|---:|---:|---|
| P-07 | FN 0.5478 | FN 0.5477 | 0.4697 | 0.4345 | 0.8168 | Cùng thú bông, ghế và cỏ. |
| HN-01 | FP 0.6145 | FP 0.6147 | 0.4237 | 0.6142 | 0.9970 | Hộp gỗ và khối tròn hồng trên cùng bàn. |
| HN-02 | FP 0.7940 | FP 0.5939 | 0.7467 | 0.6836 | 0.9985 | Đĩa tròn và đĩa tim cùng bàn. |
| HN-04 | FP 0.6218 | TN 0.4218 | 0.4437 | 0.6058 | 0.9941 | Đĩa tim và khối trụ cao cùng bàn. |
| HN-05 | FP 0.7929 | FP 0.5929 | 0.7666 | 0.6429 | 0.9956 | Đĩa tim và đĩa vuông cùng bàn. |
| HN-06 | FP 0.7656 | FP 0.5656 | 0.6926 | 0.6802 | 0.9970 | Cốc xanh và trụ đỏ cùng bàn. |
| HN-07 | FP 0.6701 | TN 0.4702 | 0.5672 | 0.5538 | 0.9927 | Sói xám và gấu nâu. |
| HN-08 | FP 0.7226 | FP 0.7226 | 0.7082 | 0.4757 | 0.9985 | Lười và gấu có điểm giống về màu lông. |
| HN-09 | FP 0.6166 | FP 0.6310 | 0.6070 | 0.3130 | 0.9970 | Xe và búp bê. |
| HN-10 | FP 0.6153 | TN 0.4153 | 0.5590 | 0.3461 | 0.9970 | Gấu và thú len. |
| HN-11 | FP 0.8083 | FP 0.8083 | 0.7268 | – | 0.9985 | Khác kiểu pin. |
| HN-12 | FP 0.8401 | FP 0.8402 | 0.7736 | – | 0.9956 | Hai loại ruột sổ. |
| H-07 | FP 0.7768 | FP 0.5773 | 0.7228 | 0.6652 | 0.9985 | Lập phương cam và bóng trắng. |
| H-08 | FP 0.7660 | FP 0.5661 | 0.6732 | 0.7208 | 0.9970 | Nón vàng và chóp tím. |
| H-09 | FP 0.6806 | TN 0.4806 | 0.5728 | 0.5810 | 0.9956 | Bóng trắng và chóp tím. |
| H-10 | FP 0.7405 | TN 0.5405 | 0.6692 | 0.6250 | 0.9985 | Nón vàng và lập phương cam. |
| H-11 | FP 0.7221 | TN 0.5218 | 0.5692 | 0.7517 | 0.9970 | Lập phương cam và lăng trụ vàng. |
| H-12 | FP 0.6771 | TN 0.4771 | 0.5309 | 0.6509 | 0.9956 | Chóp tím và lăng trụ vàng. |

## Kiểm tra chéo phân tầng trên 48 cặp

Hạt giống 42. Mỗi lượt chọn ngưỡng trên bốn phần huấn luyện từ 0,35 đến 0,75 bước 0,05, ưu tiên F1 rồi Precision rồi ngưỡng thấp nhất. Gộp dự đoán của năm phần kiểm tra, mỗi cặp đúng một lần. Kết quả này chỉ để phân tích độ nhạy, không thay đổi ngưỡng chính.

| Bộ chấm | Ngưỡng từng lượt | TP | FP | FN | TN | Precision | Recall | F1 |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| lightweight_v10 | 0.65, 0.50, 0.65, 0.50, 0.50 | 18 | 16 | 2 | 12 | 0.5294 | 0.9000 | 0.6667 |
| lightweight_v11 | 0.65, 0.65, 0.65, 0.60, 0.65 | 18 | 4 | 2 | 24 | 0.8182 | 0.9000 | 0.8571 |

## Giới hạn và tái lập

Tại ngưỡng 0,55, Precision của v1.1 ở cả hai tập và F1 trên tập gốc vẫn dưới mục tiêu 0,80. Hai cặp H-07 và H-08 có mô tả gần nhau, cùng bối cảnh và điểm ảnh cao nên vẫn vượt ngưỡng sau phạt. Với sáu cặp dương giữ lại, chỉ một lần bỏ sót đã làm Recall giảm khoảng 0,167. Ba vật cho sáu cặp dương, trong khi toàn bộ cặp âm giữ lại cùng kiểu nền bàn và khác màu. Việc chia theo cặp có thể lặp vật giữa các phần. Chưa thể suy ra độ chính xác trên toàn khuôn viên hoặc hiệu quả riêng của nhận diện hãng.

Tập giữ lại được chốt sau tag v1.0.0. Xem [nguồn, giấy phép và cách khóa](matching-evaluation-protocol.md).

- SHA-256 bộ gốc và kho nền `2831879e3047e693f1d1a7c8b76b6e3cdc720be3aacc214581afe9cce93f4b70`
- SHA-256 bộ giữ lại `2eda8e83976b8a636de2a0dbeebbab5ee10bec007a8460a24bdafe9bece383d8`

```sh
python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --holdout backend/evaluation/dataset/pairs_cr01_holdout.json --compare-scorers lightweight_v10,lightweight_v11 --cv-folds 5 --output docs/evaluation/report-cr01-comparison.md
```
