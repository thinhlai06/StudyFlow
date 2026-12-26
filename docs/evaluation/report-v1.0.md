# Đánh giá ghép tin CampusFind v1.0

Tại ngưỡng **0.55**, bộ chấm phát hiện **13/14** cặp đúng, gợi ý nhầm **11** lần và bỏ sót **1** cặp.

## Phân loại 36 cặp

| Tập | TP | FP | FN | TN | Precision | Recall | F1 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Toàn bộ | 13 | 11 | 1 | 11 | 0.5417 | 0.9286 | 0.6842 |
| Đủ ảnh hai phía (24) | 6 | 9 | 1 | 8 | 0.4000 | 0.8571 | 0.5455 |
| Thiếu ảnh (12) | 7 | 2 | 0 | 3 | 0.7778 | 1.0000 | 0.8750 |

TP là ghép đúng, FP là ghép nhầm, FN là bỏ sót và TN là loại đúng. Tính trên điểm chưa làm tròn sau cổng thời gian và danh mục. Khi đủ ảnh, văn bản, ảnh và ngữ cảnh lần lượt chiếm 50%, 25% và 25%. Khi thiếu ảnh, văn bản chiếm 70% và ngữ cảnh 30%. Hai nhóm có thành phần khác nhau nên không thể suy ra tác dụng riêng của ảnh.

Với mục tiêu ít nhất 0.80 cho từng chỉ số, Precision chưa đạt, Recall đạt và F1 chưa đạt.

## Quét ngưỡng

Ngưỡng chính 0.55 được chọn trước khi đo. Bảng này chỉ dùng để phân tích độ nhạy.

| Ngưỡng | TP | FP | FN | TN | Precision | Recall | F1 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0.35 | 14 | 12 | 0 | 10 | 0.5385 | 1.0000 | 0.7000 |
| 0.40 | 14 | 12 | 0 | 10 | 0.5385 | 1.0000 | 0.7000 |
| 0.45 | 14 | 12 | 0 | 10 | 0.5385 | 1.0000 | 0.7000 |
| 0.50 | 14 | 11 | 0 | 11 | 0.5600 | 1.0000 | 0.7179 |
| 0.55 | 13 | 11 | 1 | 11 | 0.5417 | 0.9286 | 0.6842 |
| 0.60 | 13 | 11 | 1 | 11 | 0.5417 | 0.9286 | 0.6842 |
| 0.65 | 12 | 7 | 2 | 15 | 0.6316 | 0.8571 | 0.7273 |
| 0.70 | 11 | 6 | 3 | 16 | 0.6471 | 0.7857 | 0.7097 |
| 0.75 | 10 | 5 | 4 | 17 | 0.6667 | 0.7143 | 0.6897 |

## Xếp hạng trước khi cắt ngưỡng

**Recall@5 = 1.0000** và **MRR = 1.0000**. Mỗi tin mất dương đối chiếu 36 tin nhặt riêng biệt. Chỉ loại tin nhặt sớm hơn 14 ngày, ưu tiên mã cặp theo thứ tự từ điển khi hòa điểm.

| Truy vấn | Ứng viên qua cổng thời gian | Hạng tin đúng |
|---|---:|---:|
| P-01 | 36 | 1 |
| P-02 | 36 | 1 |
| P-03 | 36 | 1 |
| P-04 | 36 | 1 |
| P-05 | 35 | 1 |
| P-06 | 35 | 1 |
| P-07 | 35 | 1 |
| P-08 | 34 | 1 |
| P-09 | 36 | 1 |
| P-10 | 36 | 1 |
| P-11 | 36 | 1 |
| P-12 | 36 | 1 |
| P-13 | 35 | 1 |
| P-14 | 35 | 1 |

Hạng cao cho biết tin đúng đứng trước các ứng viên khác. Điểm của tin đó vẫn có thể dưới ngưỡng gợi ý. Các cặp âm khó thử khả năng từ chối ghép nhầm trong phân loại, không phải mỗi truy vấn dương đều có một vật gần giống trong kho.

## Phân tích từng lỗi

| Cặp | Lỗi | Văn bản | Ảnh | Ngữ cảnh | Tổng | Đối chiếu mô tả và ảnh |
|---|---|---:|---:|---:|---:|---|
| P-07 | FN | 0.4699 | 0.4345 | 0.8168 | 0.5478 | Hai bên gọi cùng món là con lười và gấu bông. Khác nền, lệch khu vực và hơn hai ngày làm giảm điểm. |
| HN-01 | FP | 0.4233 | 0.6142 | 0.9970 | 0.6145 | Cụm “nhỏ” và “trên bàn” cùng phông gỗ lấn át khác biệt giữa hộp và miếng tròn. |
| HN-02 | FP | 0.7470 | 0.6836 | 0.9985 | 0.7940 | Tên đĩa sứ gần trùng và phông gỗ giống nhau. Hình tròn và hình tim vẫn được ghép. |
| HN-04 | FP | 0.4436 | 0.6058 | 0.9941 | 0.6218 | Hai tiêu đề cùng nhắc mô hình và màu. Đĩa tim khác trụ cao dù nằm trên cùng nền. |
| HN-05 | FP | 0.7666 | 0.6429 | 0.9956 | 0.7929 | Hai đĩa gia vị trùng công dụng và bối cảnh. Hình tim và hình vuông chưa đủ tách biệt. |
| HN-06 | FP | 0.6926 | 0.6802 | 0.9970 | 0.7656 | Cụm “cốc cao không quai” và phông gỗ trùng nhau dù một vật là trụ đỏ. |
| HN-07 | FP | 0.5669 | 0.5538 | 0.9927 | 0.6701 | Cùng mô tả thú nhồi bông. Điểm ngữ cảnh cao bù cho khác biệt giữa khăn đỏ và mũ xanh. |
| HN-08 | FP | 0.7082 | 0.4757 | 0.9985 | 0.7226 | Hai tiêu đề cùng nhắc gấu nâu mặt trắng dù một vật là con lười và một vật đội mũ. |
| HN-09 | FP | 0.5782 | 0.3130 | 0.9970 | 0.6166 | Tên đồ chơi và màu sắc trùng nhau. Điểm ảnh thấp của xe và búp bê chỉ chiếm một phần tư. |
| HN-10 | FP | 0.5591 | 0.3461 | 0.9970 | 0.6153 | Tiêu đề cùng nhắc búp bê thú bông. Ngữ cảnh gần trùng bù cho hình dáng và màu khác nhau. |
| HN-11 | FP | 0.7268 | – | 0.9985 | 0.8083 | Cùng chuột không dây màu đen. Thiếu ảnh nên tiêu đề giống nhau lấn át khác biệt pin liền và pin rời. |
| HN-12 | FP | 0.7734 | – | 0.9956 | 0.8401 | Cùng sổ bìa xanh dây chun. Khi thiếu ảnh, khác biệt về khổ sổ và ruột giấy chưa đủ giảm điểm. |

Các giải thích trên là nhận xét từ dữ liệu và điểm thành phần. CR-01 cần kiểm tra các mô tả mâu thuẫn và đo lại trên tập độc lập sau mốc v1.0.0.

## Độ trễ và bộ nhớ

**P50 = 43.60 ms** và **P95 = 88.77 ms** cho 200 ứng viên, đạt mục tiêu P95 dưới 250 ms. RSS đỉnh của tiến trình đánh giá là **44.54 MiB**.

Một luồng CPU, một lượt làm nóng và 21 lượt đo, phân vị theo hạng gần nhất. Luân phiên 14 truy vấn và lặp các tin nhặt cho đủ 200 ứng viên mỗi lượt. Tính cả dựng vector từ tần suất từ đã lưu. Loại thời gian đọc dữ liệu, trích xuất ảnh, SQL và mạng. Kết quả này không đo độ trễ HTTP hay RSS của dịch vụ Render.

## Phạm vi và tái lập

24 ảnh thật từ [bảng nguồn và giấy phép](labelled-pairs-schema.md) được dùng trong các tình huống giả lập. Bảy cặp dương có ảnh chụp cùng vật khác nền. Sáu cặp âm khó dùng cùng mặt bàn, một số ảnh có nhiều vật. Ảnh được dùng lại giữa một số tình huống âm. Mẫu nhỏ, các cặp không độc lập và chưa đại diện cho tần suất mất đồ thực tế. Chỉ dùng kho mô tả nền để tính IDF.

Chạy `python -m evaluation.evaluate_matching --check` từ gốc kho để kiểm tra. Dùng `python -m evaluation.evaluate_matching --sweep` để đo mới ra đầu ra chuẩn. Xem [giao thức](matching-evaluation-protocol.md) để đối chiếu cách đo.

SHA-256 đầu vào của `lightweight_v10` là `2831879e3047e693f1d1a7c8b76b6e3cdc720be3aacc214581afe9cce93f4b70`. Môi trường và mẫu đo gốc theo byte và nano giây được lưu dưới đây.

```json
{
  "environment": "Windows-10-10.0.19045-SP0 (AMD64), Python 3.12.13, NumPy 2.5.5, Pillow 13.0.0",
  "peak_bytes": 46702592,
  "samples_ns": [
    39764700,
    30280500,
    32900800,
    41391700,
    43931300,
    39874700,
    45533200,
    35842300,
    32340500,
    37544000,
    43602600,
    43588700,
    54582400,
    29964300,
    45263000,
    46841200,
    98391700,
    68103000,
    88768600,
    72213200,
    55014600
  ]
}
```

## US-20 · Đối chứng ảnh trên 36 cặp

Cùng ngưỡng 0,55 và cùng kho nền. Recall@5 tính trước cắt ngưỡng. Mỗi tiến trình đo một luồng CPU, tách thời gian trích đặc trưng của 24 ảnh khỏi giải mã và nạp mô hình.

| Chiến lược | Precision | Recall | F1 | Recall@5 | ms/ảnh | RSS đỉnh (MiB) |
|---|---:|---:|---:|---:|---:|---:|
| lightweight_v10 | 0.5417 | 0.9286 | 0.6842 | 1.0000 | 2.374 | 46.56 |
| onnx_v10 | 0.5600 | 1.0000 | 0.7179 | 1.0000 | 5.300 | 85.98 |

Python 3.12.13, NumPy 2.5.5, Pillow 13.0.0, ONNX Runtime 1.32.0, SHA-256 `6808afe3c911792569f84cd40e958ab2d2e4f2c87cbd0bbefd0315a410c2ea8e`.

### Lỗi của MobileNetV3-Small

| Cặp | Lỗi | Đặc điểm của cặp |
|---|---|---|
| HN-01 | FP | Cụm “nhỏ” và “trên bàn” cùng phông gỗ lấn át khác biệt giữa hộp và miếng tròn. |
| HN-02 | FP | Tên đĩa sứ gần trùng và phông gỗ giống nhau. Hình tròn và hình tim vẫn được ghép. |
| HN-04 | FP | Hai tiêu đề cùng nhắc mô hình và màu. Đĩa tim khác trụ cao dù nằm trên cùng nền. |
| HN-05 | FP | Hai đĩa gia vị trùng công dụng và bối cảnh. Hình tim và hình vuông chưa đủ tách biệt. |
| HN-06 | FP | Cụm “cốc cao không quai” và phông gỗ trùng nhau dù một vật là trụ đỏ. |
| HN-07 | FP | Cùng mô tả thú nhồi bông. Điểm ngữ cảnh cao bù cho khác biệt giữa khăn đỏ và mũ xanh. |
| HN-08 | FP | Hai tiêu đề cùng nhắc gấu nâu mặt trắng dù một vật là con lười và một vật đội mũ. |
| HN-09 | FP | Tên đồ chơi và màu sắc trùng nhau. Điểm ảnh thấp của xe và búp bê chỉ chiếm một phần tư. |
| HN-10 | FP | Tiêu đề cùng nhắc búp bê thú bông. Ngữ cảnh gần trùng bù cho hình dáng và màu khác nhau. |
| HN-11 | FP | Cùng chuột không dây màu đen. Thiếu ảnh nên tiêu đề giống nhau lấn át khác biệt pin liền và pin rời. |
| HN-12 | FP | Cùng sổ bìa xanh dây chun. Khi thiếu ảnh, khác biệt về khổ sổ và ruột giấy chưa đủ giảm điểm. |

Số lỗi đã khắc phục là 1 (P-07).
Số lỗi mới là 0.
Đối chứng chỉ dùng ngoại tuyến. Mẫu nhỏ và có ảnh lặp lại, chưa đủ để đổi chiến lược triển khai.
