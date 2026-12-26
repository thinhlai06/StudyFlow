# Giao thức Đánh giá Thuật toán Matching (Evaluation Protocol — 36 + 12 Cặp)

Tài liệu quy định phương pháp đo lường khoa học, tái lập được và **chống rò rỉ dữ liệu (zero data leakage)** cho bộ máy xếp hạng khớp của CampusFind — đáp ứng yêu cầu đề bài *"evaluate matching on at least 30 labelled report pairs using precision and recall at a documented threshold"*.

## 1. Cấu trúc Tập dữ liệu Đánh giá

### A. Tập chuẩn khóa cứng cho `v1.0` (`pairs_v1.json` — đúng 36 cặp)
Phân bổ bắt buộc nhằm kiểm tra đồng thời độ nhạy (Recall) và khả năng lọc dương tính giả khó (Hard Negatives), sử dụng thống nhất 3 giá trị `difficulty`: `"positive"`, `"hard_negative"`, `"easy_negative"`:
- **14 cặp Positive (`label = 1`, `difficulty = "positive"`):** Cùng một món đồ thật (khác cách diễn đạt tự nhiên giữa người mất và người nhặt, có trường hợp dùng từ đồng nghĩa như `ví ↔ bóp`, `thẻ sv ↔ mssv`, viết thiếu dấu, nhớ lệch khu vực liền kề hoặc lệch thời gian 1–5 ngày).
- **12 cặp Hard-Negative (`label = 0`, `difficulty = "hard_negative"`):** **Cùng danh mục**, cùng khu vực hoặc cùng ngày nhưng **khác món đồ** (khác màu, khác hãng, khác kích thước hoặc cùng đặt trên một phông nền mặt bàn!).
- **10 cặp Easy-Negative (`label = 0`, `difficulty = "easy_negative"`):** Khác loại đồ, khác màu/khu vực hoặc vi phạm trật tự thời gian (`Δ = found.occurred_at - lost.occurred_at < -14 ngày`).
- **Tỷ lệ ảnh thật vs thiếu ảnh (chính xác `24 + 12 = 36`):**
  - **Đúng 24 cặp đa phương thức (`hasImagesBothSides = true`):** Chọn **24 ảnh thật có giấy phép** từ [bảng nguồn](labelled-pairs-schema.md) (ba lô, giày, thú bông, đồ chơi và đồ dùng trên bàn), xóa EXIF, nén WebP mục tiêu **`< 80 KB/ảnh`** (ngưỡng CI chặn cứng **`<= 100 KB/ảnh`**, tổng `< 2 MB` trong `backend/evaluation/dataset/images/`).
  - **Đúng 12 cặp thiếu ảnh (`hasImagesBothSides = false`):** Thiếu ảnh ở ít nhất 1 phía để kiểm chứng **Dynamic Weighting (`0.70 Text + 0.30 Context`)**.

### B. Tập kiểm chứng khái quát hóa cho `CR-01` (`pairs_cr01_holdout.json` — đúng 12 cặp mới)
- Gồm **6 cặp Positive (`difficulty = "positive"`)** (dùng biến thể đồng nghĩa và diễn đạt mới) và **6 cặp Hard-Negative (`difficulty = "hard_negative"`)** (xung đột rõ thương hiệu/màu sắc) được tạo **độc lập sau mốc tag `v1.0.0`** và tuyệt đối không dùng để chỉnh tham số v1.0.
- Khi đánh giá **`CR-01` (`Matching v1.1`)**, báo cáo bắt buộc xuất kết quả tách riêng trên:
  1. Tập 36 cặp khóa cứng (`v1.0` vs `v1.1` vs `onnx`),
  2. Tập 12 cặp unseen holdout (`v1.0` vs `v1.1`), và
  3. **Stratified 5-fold out-of-fold cross-validation** (`seed=42`, tiêu chí chọn ngưỡng: cực đại hóa `F1`, hòa thì ưu tiên `Precision` cao hơn) trên toàn bộ 48 cặp khi kiểm chứng hiệu chỉnh ngưỡng.

### Nguồn ảnh, thời điểm khóa và giới hạn của CR-01

Chốt nhãn lúc `2026-12-26T16:19:09Z`, sau tag `v1.0.0` và trước khi chấm điểm. Dấu SHA-256 là `2eda8e83976b8a636de2a0dbeebbab5ee10bec007a8460a24bdafe9bece383d8`. Khởi tạo hàm băm với JSON UTF-8 chuẩn LF, sau đó nối lần lượt giá trị băm SHA-256 dạng byte của 24 WebP theo thứ tự tên tệp. Ảnh được xoay theo hướng gốc, thu nhỏ tối đa 420 px, bỏ siêu dữ liệu và nén lại. Mô tả và bối cảnh khuôn viên là giả lập.

- H-01 đến H-06 dùng 12 ảnh của Nataniel Ruiz từ [DreamBooth](https://huggingface.co/datasets/google/dreambooth), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Xem [ghi công gốc](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/references_and_licenses.txt). Tên `candleNN.webp`, `duck_toyNN.webp` và `fancy_bootNN.webp` tương ứng với `dataset/<tên thư mục>/NN.jpg` tại cùng phiên bản nguồn. Mỗi vật có bốn góc chụp, tạo hai cặp khác nền. Sáu cặp này chỉ đại diện cho ba vật.
- H-07 đến H-12 dùng 12 khung mới từ [OCTScenes](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) của Yinxuan Huang, Tonglin Chen, Zhimeng Shen, Jinghao Huang, Bin Li và Xiangyang Xue, [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/). Chỉ dùng cho đánh giá học thuật phi thương mại. Tệp `oct_XXXX_YY.webp` lấy từ `256x256/XXXX_YY.png`. Hai vật khác màu trên cùng kiểu bàn tạo một cặp âm khó. Loại vật và bối cảnh có thể trùng với bộ gốc.
- Khóa ngưỡng 0,55 và mức phạt 0,20 trước khi đo. Không dùng kết quả 12 cặp để điều chỉnh từ điển, tham số hay nhãn. Kiểm tra chéo riêng trên 48 cặp phân tầng theo nhãn và chọn ngưỡng trên bốn phần huấn luyện trong lưới 0,35–0,75 bước 0,05. Nếu hòa cả F1 và Precision, chọn ngưỡng nhỏ nhất. Mỗi cặp chỉ được tính điểm kiểm tra một lần. Việc chia theo cặp có thể lặp vật hoặc ảnh giữa các phần nên không suy rộng sang quần thể vật thể độc lập.

## 2. Quy tắc Chọn ảnh Chống Rò rỉ Phông nền (Cross-Background Rule)

Để tránh lỗi `Center-HSV` chỉ nhận diện màu mặt bàn thay vì vật thể:
1. Hai ảnh của một **cặp Positive** bắt buộc chụp ở **2 bối cảnh/phông nền và góc sáng khác nhau** (ví dụ: ảnh `LOST` chụp trên bàn gỗ sáng, ảnh `FOUND` chụp trên nền gạch xám hoặc mặt ghế nhựa).
2. Ít nhất 6 cặp **Hard-Negative** phải chụp **2 đồ vật khác nhau trên cùng một mặt bàn** để thử thách bộ lọc màu và biên cạnh.
3. **Tuyệt đối không chụp giấy tờ thật** (CCCD, thẻ ngân hàng, thẻ SV thật có MSSV rõ); dùng thẻ mô phỏng hoặc che mờ số thật trước khi đưa vào repo.

## 3. Hằng số Toán học & Quy tắc Chạy Tái lập (Đồng nhất R8)

- **Chuẩn hóa & công thức thành phần:**
  - Văn bản: `platform/domain/text_norm.py` (`đ -> d` trước NFD), `S_text = max(sim(accented), 0.95 * sim(ascii))`.
  - Ảnh (`lightweight`): `CenterHSV` (`8×4×4 = 128` bin trên vùng trung tâm 60%, so bằng **Histogram Intersection**), `EdgeOrientation32` (cosine 32 chiều Sobel), `CalibratedPHash = max(0.0, (1 - hamming/64 - 0.55) / 0.45)`. Nhiều ảnh: `0.75 * max_pair + 0.25 * mean_top2` (khi `n_pairs == 1`, `mean_top2 = max_pair`).
  - Thời gian: **`Δ = (found.occurred_at - lost.occurred_at)` tính theo ngày** (loại nếu `Δ < -14`).
- **Tập IDF nền cố định (`background_corpus.json`):** Gồm 80–100 mô tả báo cáo khuôn viên tổng hợp cố định dùng để tính trọng số IDF ổn định (không fit IDF trên tập test).
- **Bảng tham số CLI chuẩn (`python -m evaluation.evaluate_matching`):**

| Cờ CLI | Mặc định | Ý nghĩa |
|---|---|---|
| `--dataset <path>` | `backend/evaluation/dataset/pairs_v1.json` | Tập cặp đánh giá chính |
| `--background-corpus <path>` | `backend/evaluation/dataset/background_corpus.json` | Kho 80–100 văn bản nền tính IDF |
| `--scorer <name>` | `lightweight_v10` | `lightweight_v10` \| `onnx_v10` \| `lightweight_v11` |
| `--compare-scorers <list>` | *(tùy chọn)* | Chạy đối chiếu nhiều bộ chấm điểm trên cùng tập (VD `lightweight_v10,onnx_v10`) |
| `--threshold <float>` | `0.55` | Ngưỡng phân loại khóa trước cho báo cáo chính |
| `--sweep` | `false` | Quét ngưỡng từ `0.35` đến `0.75` bước `0.05` |
| `--holdout <path>` | *(tùy chọn)* | Chạy đánh giá tách biệt thêm trên 12 cặp unseen (`CR-01`) |
| `--cv-folds <int>` | `0` | Khi đặt `5`, chạy Stratified 5-fold CV (`seed=42`) trên 36+12 cặp |
| `--output <path>` | *(stdout)* | Xuất báo cáo Markdown (VD `docs/evaluation/report-v1.0.md`) |
| `--check` | `false` | Chế độ kiểm định CI (exit code khác 0 nếu lỗi schema/dataset) |

Khi phân loại, áp dụng cổng danh mục và thời gian như v1.0. Khi xếp hạng chỉ giữ cổng thời gian, nếu điểm bằng nhau ưu tiên mã cặp theo thứ tự từ điển. Mỗi ứng viên là một tin riêng. Không dùng ảnh vật đích của truy vấn dương cho tin nhặt gây nhiễu. Các tin âm có thể dùng chung ảnh trong ngữ cảnh giả lập khác nhau.

Lệnh sinh báo cáo đo một lượt làm nóng rồi 21 lượt chấm 200 ứng viên luân phiên từ 36 tin, một luồng CPU, tính cả tạo vector từ tần suất từ đã lưu. Dùng phân vị theo hạng gần nhất. Lưu mẫu thô theo nano giây, RSS đỉnh theo byte và môi trường đo trong báo cáo. Lệnh `--check` kiểm định dữ liệu, tính lại toàn bộ chỉ số và bảng quét, dựng lại các phân vị và RSS từ mẫu đã khóa rồi so sánh toàn văn. Không lấy thời gian chạy trên máy CI khác để so bằng tuyệt đối với mẫu đã lưu. CI kiểm tra dấu SHA-256 của đầu vào và báo cáo trong kiểm thử. Mẫu đo chỉ đại diện cho tiến trình CLI.

Để xem số đo mới, chạy `python -m evaluation.evaluate_matching --sweep` hoặc dùng `--output` với một tệp riêng. Chế độ `--check` chỉ xác nhận bản lưu v1.0, kể cả khi chỉ định đường dẫn khác. Dấu SHA-256 của mẫu đo tính trên khối JSON UTF-8 gốc (LF, bỏ hai dòng đánh dấu Markdown và ký tự xuống dòng cuối). Dấu đầu vào tính trên chuỗi các giá trị băm SHA-256 dạng byte của tệp cặp, kho nền (UTF-8, LF) rồi các WebP theo thứ tự tên tệp.

Với Sobel, chia hướng vô dấu thành tám khoảng nửa mở trái đóng, phải mở trên [0°, 180°). Góc 45° thuộc ô 2 và 135° thuộc ô 6 khi đếm từ 0. Gán đúng các hướng trục và đường chéo từ thành phần gradient nguyên để sai số làm tròn của hàm lượng giác trên các CPU không đẩy cạnh sang ô trước. Không thay đổi trọng số hay kích thước vector.

### Vận hành CR-01

Dùng `MATCH_SCORER_VERSION=v1.1` để bật, hoặc `v1.0` (mặc định) để hoàn tác. Nạp lại cấu hình khi khởi động tiến trình, không cần xây lại ảnh Docker hoặc chuyển đổi cơ sở dữ liệu. Các tần suất lưu sẵn vẫn theo v1.0. Phiên bản mới dựng lại tần suất từ trường công khai khi đọc. Cả người dùng và kiểm duyệt viên chỉ thấy điểm cùng phiên bản. Sau khi đổi cấu hình, tính lại gợi ý cho tin cũ để cập nhật điểm. Việc tính lại giữ mã cặp, trạng thái ẩn và không lặp thông báo.

Chạy lệnh trong [báo cáo đối chứng](report-cr01-comparison.md) để tái tạo bảng. Thêm `--check` để so sánh toàn văn mà không ghi đè. Khi chạy riêng `--scorer lightweight_v11`, chỉ đo trên 36 cặp gốc. Dùng `--check` không kèm đối chứng để kiểm tra bản lưu v1.0.

### Đối chứng ảnh ngoại tuyến (US-20)

Cài `pip install -e "backend[eval-onnx]"` trong môi trường riêng. Tải [MobileNetV3-Small đã bỏ lớp phân loại](https://huggingface.co/t9749/mobilenetv3-small-features-onnx/tree/044b5f56cbeaad1be711b9b49d8dc6e62ca6a1d6) từ [trọng số timm](https://huggingface.co/timm/mobilenetv3_small_100.lamb_in1k). Tệp `mnv3s_feat_fp16.onnx` có 3.064.598 byte, tác giả công bố giấy phép Apache-2.0. Kiểm tra SHA-256 `6808afe3c911792569f84cd40e958ab2d2e4f2c87cbd0bbefd0315a410c2ea8e`, đặt `ONNX_MODEL_PATH` trỏ tới tệp ngoài Git. Không cần tải PyTorch.

```sh
python -m evaluation.evaluate_matching --dataset backend/evaluation/dataset/pairs_v1.json --compare-scorers lightweight_v10,onnx_v10 --threshold 0.55 --output docs/evaluation/report-v1.0.md
```

Giữ nguyên toàn bộ báo cáo US-19 ở đầu tệp và kiểm tra dấu băm riêng trước khi nối bảng. Khi đã có phụ lục, lệnh trên in bảng vừa đo ra màn hình và giữ nguyên bản lưu. Dùng đường dẫn khác để lưu lần đo mới. Mỗi chiến lược chạy trong một tiến trình CPU riêng, một luồng, làm nóng một ảnh rồi tính trung bình thời gian trích đặc trưng trên 24 ảnh RGB đã giải mã. RSS là đỉnh tiến trình gồm cả runtime. Không so trực tiếp với thời gian chấm 200 ứng viên từ vector lưu sẵn.

Kiểm thử khóa SHA-256 phần gốc `b9cc6c29a592b927c16810a684941efb565b4fa9efb988bdccdf86db13650534` và toàn tệp sau khi nối `e3eafb359d74365e63c2c4397371acc6a19f94cac91ab97002a7e8640673cf93`. Lệnh `--check` tính lại phần gốc và kiểm tra toàn tệp mà không cần tải mô hình. Chạy `pytest backend/tests/unit/evaluation -m onnx` để đo lại hai lần với mô hình thật.

Đổi kích thước toàn ảnh về 224×224 khớp thẻ mô hình. Chuẩn hóa RGB theo ImageNet, dùng vector 1.024 chiều chuẩn L2, chặn cosine trong [0, 1]. Trộn 70% cosine với 30% giao histogram màu như US-09. Giữ nguyên cách gộp nhiều ảnh, trọng số tín hiệu, cổng lọc, ngưỡng và xếp hạng. Không ghi embedding vào PostgreSQL. Khi bật `MATCH_IMAGE_STRATEGY=onnx` ở local mà thiếu tệp hoặc thư viện, ứng dụng cảnh báo và dùng bộ gọn nhẹ. Lệnh đối chứng phải dừng nếu không thể thực hiện đúng chiến lược.

## 4. Chỉ số Báo cáo Bắt buộc (`docs/evaluation/report-v1.0.md` sinh ở `US-19`)

1. **Ma trận nhầm lẫn (Confusion Matrix):** `TP`, `FP`, `FN`, `TN` tại ngưỡng tài liệu hóa (`0.55`).
2. **Chỉ số phân loại cặp:** `Precision`, `Recall`, `F1-Score` — kèm bảng quét ngưỡng `0.35..0.75` (bước `0.05`).
3. **Phân tách nhóm:** Báo cáo riêng cho đúng 24 cặp đa phương thức vs đúng 12 cặp thiếu ảnh (chứng minh Dynamic Weighting hoạt động).
4. **Chỉ số xếp hạng truy hồi (Retrieval Ranking — `Recall@5` & `MRR`):**
   - **Tập truy vấn:** `14` tin `LOST` của các cặp Positive (`P-01..P-14`).
   - **Kho ứng viên:** Toàn bộ `36` tin `FOUND` phân biệt từ `pairs_v1.json`, chấm điểm **trước khi cắt ngưỡng `0.55`** (chỉ áp bộ lọc cổng thời gian `Δ >= -14 ngày`), xếp hạng giảm dần theo `S_total` để tính hạng của tin `FOUND` đúng.
5. **Độ trễ & RAM:** Thời gian P50/P95 tính điểm trên 200 ứng viên ở 1 luồng CPU và mức RSS đỉnh.
6. **So sánh A/B (`US-20` & `CR-01`):** Bảng đối chiếu trực tiếp `lightweight_v10` vs `onnx_v10` vs `lightweight_v11` (kèm phân tích từng ca False Positive / False Negative cụ thể).

> **Mục tiêu chất lượng nội bộ (DoD):** Precision `>= 0.80`, Recall `>= 0.80`, F1 `>= 0.80`, độ trễ P95 `< 250 ms`. Mọi con số trong báo cáo phải là **kết quả thực xuất ra từ script**, nghiêm cấm sửa tay (AG5).
