# Đặc tả Schema Bộ Dữ liệu Cặp Gán Nhãn (Labelled Pairs Schema)

Tệp dữ liệu kiểm thử được lưu dưới dạng JSON chuẩn hóa (`camelCase`) tại:
- `backend/evaluation/dataset/background_corpus.json` (80–100 bản ghi nền ổn định IDF)
- `backend/evaluation/dataset/pairs_v1.json` (đúng 36 cặp chuẩn v1.0 bị khóa)
- `backend/evaluation/dataset/pairs_cr01_holdout.json` (đúng 12 cặp unseen holdout cho `CR-01`, tạo sau tag `v1.0.0`)
- `backend/evaluation/dataset/images/*.webp` (ảnh thật nén mục tiêu `< 80 KB/ảnh`, ngưỡng CI chặn cứng `<= 100 KB/ảnh`, đã xóa EXIF, không PII)

- `backend/evaluation/dataset/images_cr01/*.webp` dành riêng cho 12 cặp H-01 đến H-12 (phiên bản `cr01`). Dùng cùng lược đồ, đổi tiền tố đường dẫn thành `images_cr01/` để giữ nguyên 24 tệp và dấu kiểm thư mục gốc. 24 ảnh riêng biệt, sáu cặp dương và sáu cặp âm khó. Xem nguồn và hạn chế trong [giao thức](matching-evaluation-protocol.md).

## 1. Cấu trúc tệp `pairs_v1.json` & `pairs_cr01_holdout.json`

Tệp dùng đối tượng gốc `{ "datasetVersion": "...", "pairs": [ ... ] }`:

```json
{
  "datasetVersion": "v1.0",
  "pairs": [
    {
      "pairId": "P-01",
      "label": 1,
      "difficulty": "positive",
      "hasImagesBothSides": true,
      "notes": "Cùng hộp tai nghe bọc ốp xanh rêu, khác phông nền bàn gỗ vs nền gạch, viết tắt + không dấu",
      "lost": {
        "categoryCode": "ELECTRONICS",
        "zoneCode": "HALL_A1",
        "title": "Roi tai nghe airpods pro op xanh reu",
        "publicDescription": "Bi roi sau tiet 4 khu giang duong A1 gan loi sang thu vien",
        "occurredAt": "2026-12-10T03:30:00Z",
        "imagePaths": ["images/p01_lost_wood.webp"]
      },
      "found": {
        "categoryCode": "ELECTRONICS",
        "zoneCode": "LIBRARY",
        "title": "Nhat duoc hop sac tai nghe khong day mau trang",
        "publicDescription": "Nhat o ban doc tang 2 Thu vien, co boc op silicon mau xanh",
        "occurredAt": "2026-12-10T04:15:00Z",
        "imagePaths": ["images/p01_found_tile.webp"]
      }
    }
  ]
}
```

- Giá trị chuẩn cho `difficulty`: chỉ một trong 3 giá trị **`"positive"`** (`label = 1`), **`"hard_negative"`** (`label = 0`), **`"easy_negative"`** (`label = 0`).
- Quy ước `pairId`: `P-01..P-14`, `HN-01..HN-12`, `EN-01..EN-10` cho `pairs_v1.json`; `H-01..H-12` cho `pairs_cr01_holdout.json`.

## 2. Cấu trúc tệp `background_corpus.json` (Kho IDF nền cố định)

```json
{
  "corpusVersion": "v1.0",
  "documents": [
    {
      "docId": "BG-001",
      "categoryCode": "BAGS_BACKPACKS",
      "zoneCode": "LIBRARY",
      "title": "Quen balo den dung vo bai tap tang 3 thu vien",
      "publicDescription": "Balo vai den co moc khoa hinh meo, de quen gan quay muon sach"
    }
  ]
}
```

- Bắt buộc gồm `80` đến `100` phần tử phân bố đều trên 8 danh mục và 8 khu vực, không trùng nguyên văn các cặp kiểm thử và không chứa PII thật.

## 3. Quy tắc Kiểm định Dữ liệu (`tests/unit/evaluation/test_dataset_integrity.py`)

Trước khi chạy đánh giá, test tự động xác nhận:
1. `pairs_v1.json` có **đúng 36 cặp**: `14` cặp `difficulty = "positive"` (`label = 1`), `12` cặp `difficulty = "hard_negative"` (`label = 0`), `10` cặp `difficulty = "easy_negative"` (`label = 0`).
2. `pairs_v1.json` có **đúng 24 cặp** `hasImagesBothSides = true` (và cả `lost.imagePaths` lẫn `found.imagePaths` khác rỗng) và **đúng 12 cặp** `hasImagesBothSides = false` (thiếu ảnh ít nhất 1 phía).
3. Nếu tồn tại `pairs_cr01_holdout.json` (`CR-01`): có **đúng 12 cặp** (`H-01..H-12`), gồm `6` `positive` và `6` `hard_negative`, không trùng `pairId` hay đường dẫn ảnh với `pairs_v1.json`.
4. `background_corpus.json` có `80 <= len(documents) <= 100` với đầy đủ `docId`, `categoryCode`, `title`, `publicDescription`.
5. Mọi đường dẫn trong `imagePaths` đều tồn tại, định dạng WebP hợp lệ, kích thước **`<= 100 KB`** (mục tiêu nén `< 80 KB`), **không chứa EXIF GPS**.
6. Không có khóa bí mật nào (`secretVerificationNote`, `secret_verification_note`, `privateProofNote`, `private_proof_note`) xuất hiện trong dữ liệu đầu vào Matching (đảm bảo R3).
7. Không có chuỗi giống SĐT/CCCD/MSSV thật `8–12` chữ số trong văn bản mẫu.

## 4. Nguồn và phạm vi sử dụng của 24 ảnh v1.0

Các tình huống và thời điểm mất, nhặt là giả lập. Ảnh là ảnh thật công bố trước đó. Các ảnh đã được đổi hướng theo EXIF nếu cần, thu nhỏ, bỏ siêu dữ liệu và chuyển sang WebP. Không thay nền hay ghép vật thể. Tên tệp dưới đây tính từ `backend/evaluation/dataset/images/`.

- Dòng 1–16 thuộc [DreamBooth](https://huggingface.co/datasets/google/dreambooth), theo [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Danh sách tác giả ảnh](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/references_and_licenses.txt). N. Ruiz, Y. Li, V. Jampani, Y. Pritch, M. Rubinstein và K. Aberman, [DreamBooth](https://arxiv.org/abs/2208.12242), CVPR 2023. Chỉ dùng ảnh chụp của nhóm nghiên cứu.
- Dòng 17–24 thuộc [OCTScenes](https://huggingface.co/datasets/Yinxuan/OCTScenes), của Yinxuan Huang, Tonglin Chen, Zhimeng Shen, Jinghao Huang, Bin Li và Xiangyang Xue, [OCTScenes](https://arxiv.org/abs/2306.09682), 2023. [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/) chỉ cho phép sử dụng phi thương mại. Tám ảnh này chỉ phục vụ đánh giá học thuật. Tên khung hình trong bảng xác định tệp PNG trong kho nén gốc. Các khung chụp cùng bàn gỗ, có thể chứa nhiều vật. Mô tả nêu vật đích.
- Các giấy phép ảnh được giữ riêng với giấy phép mã nguồn. Khi phân phối lại cần giữ ghi công, đường dẫn giấy phép, điều kiện phi thương mại tương ứng và ghi rõ thay đổi. Không có sự bảo trợ của các tác giả.

| STT | Tệp WebP | Nguồn gốc | Tác giả | Phông hoặc vật đích |
|---|---|---|---|---|
| 1 | `backpack_dog02.webp` | [backpack_dog/02.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/backpack_dog/02.jpg) | Yuanzhen Li | bàn gỗ trong nhà |
| 2 | `backpack_dog03.webp` | [backpack_dog/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/backpack_dog/03.jpg) | Yuanzhen Li | hàng rào ngoài trời |
| 3 | `colorful_sneaker00.webp` | [colorful_sneaker/00.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/colorful_sneaker/00.jpg) | Nataniel Ruiz | bờ nước |
| 4 | `colorful_sneaker03.webp` | [colorful_sneaker/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/colorful_sneaker/03.jpg) | Nataniel Ruiz | ghế xanh |
| 5 | `shiny_sneaker00.webp` | [shiny_sneaker/00.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/shiny_sneaker/00.jpg) | Nataniel Ruiz | tảng đá |
| 6 | `shiny_sneaker03.webp` | [shiny_sneaker/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/shiny_sneaker/03.jpg) | Nataniel Ruiz | bãi cỏ |
| 7 | `wolf_plushie00.webp` | [wolf_plushie/00.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/wolf_plushie/00.jpg) | Nataniel Ruiz | tảng đá |
| 8 | `wolf_plushie03.webp` | [wolf_plushie/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/wolf_plushie/03.jpg) | Nataniel Ruiz | ghế xanh |
| 9 | `robot_toy01.webp` | [robot_toy/01.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/robot_toy/01.jpg) | Varun Jampani | bàn nan gỗ |
| 10 | `robot_toy04.webp` | [robot_toy/04.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/robot_toy/04.jpg) | Varun Jampani | đá ngoài trời |
| 11 | `rc_car00.webp` | [rc_car/00.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/rc_car/00.jpg) | Varun Jampani | bờ tường ngoài trời |
| 12 | `rc_car03.webp` | [rc_car/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/rc_car/03.jpg) | Varun Jampani | đệm trong nhà |
| 13 | `grey_sloth_plushie03.webp` | [grey_sloth_plushie/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/grey_sloth_plushie/03.jpg) | Nataniel Ruiz | ghế xanh |
| 14 | `grey_sloth_plushie00.webp` | [grey_sloth_plushie/00.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/grey_sloth_plushie/00.jpg) | Nataniel Ruiz | bãi cỏ |
| 15 | `bear_plushie04.webp` | [bear_plushie/04.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/bear_plushie/04.jpg) | Nataniel Ruiz | tường gạch |
| 16 | `monster_toy03.webp` | [monster_toy/03.jpg](https://github.com/google/dreambooth/blob/4f887af7970a06fc0cd3adaa1d0b368547d6a1d0/dataset/monster_toy/03.jpg) | Varun Jampani | nắp xe |
| 17 | `oct_0860_28.webp` | [256x256/0860_28.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | hộp gỗ |
| 18 | `oct_3004_48.webp` | [256x256/3004_48.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | đĩa tròn trắng |
| 19 | `oct_1829_34.webp` | [256x256/1829_34.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | cốc xanh |
| 20 | `oct_3705_54.webp` | [256x256/3705_54.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | đĩa trái tim |
| 21 | `oct_0086_55.webp` | [256x256/0086_55.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | lọ hoa |
| 22 | `oct_2803_16.webp` | [256x256/2803_16.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | khối trụ dẹt hồng |
| 23 | `oct_3440_42.webp` | [256x256/3440_42.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | khối trụ cao đỏ |
| 24 | `oct_0626_16.webp` | [256x256/0626_16.png](https://huggingface.co/datasets/Yinxuan/OCTScenes/blob/05fa938bdf94461f1935b373a2cbf995aeb795be/256x256/image_256x256_00) | Nhóm OCTScenes | đĩa vuông vàng |
