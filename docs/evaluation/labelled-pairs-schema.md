# Đặc tả Schema Bộ Dữ liệu Cặp Gán Nhãn (Labelled Pairs Schema)

Tệp dữ liệu kiểm thử được lưu dưới dạng JSON chuẩn hóa (`camelCase`) tại:
- `backend/evaluation/dataset/background_corpus.json` (80–100 bản ghi nền ổn định IDF)
- `backend/evaluation/dataset/pairs_v1.json` (đúng 36 cặp chuẩn v1.0 bị khóa)
- `backend/evaluation/dataset/pairs_cr01_holdout.json` (đúng 12 cặp unseen holdout cho `CR-01`, tạo sau tag `v1.0.0`)
- `backend/evaluation/dataset/images/*.webp` (ảnh thật nén mục tiêu `< 80 KB/ảnh`, ngưỡng CI chặn cứng `<= 100 KB/ảnh`, đã xóa EXIF, không PII)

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
