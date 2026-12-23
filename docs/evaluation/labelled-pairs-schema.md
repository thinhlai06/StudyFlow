# Đặc tả Schema Bộ Dữ liệu Cặp Gán Nhãn (Labelled Pairs Schema)

Tệp dữ liệu kiểm thử được lưu dưới dạng JSON chuẩn hóa tại:
- `backend/evaluation/dataset/background_corpus.json` (80–100 bản ghi nền ổn định IDF)
- `backend/evaluation/dataset/pairs_v1.json` (36 cặp chuẩn v1.0 bị khóa)
- `backend/evaluation/dataset/pairs_cr01_holdout.json` (12 cặp unseen holdout cho `CR-01`)
- `backend/evaluation/dataset/images/*.webp` (ảnh thật nén `<80 KB/ảnh`, đã xóa EXIF, không PII)

## 1. Cấu trúc một phần tử cặp gán nhãn

```json
{
  "pairId": "P-01",
  "label": 1,
  "difficulty": "positive_multimodal",
  "hasImagesBothSides": true,
  "notes": "Cùng hộp tai nghe bọc ốp xanh rêu, khác phông nền bàn gỗ vs ghế nhựa, viết tắt + không dấu",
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
```

## 2. Quy tắc Kiểm định Dữ liệu (`tests/unit/evaluation/test_dataset_integrity.py`)

Trước khi chạy đánh giá, test tự động xác nhận:
1. `pairs_v1.json` có **đúng 36 cặp**: `14` cặp `label = 1`, `12` cặp `difficulty = "hard_negative"` (`label = 0`), `10` cặp `difficulty = "easy_negative"` (`label = 0`).
2. Có ít nhất **24 cặp** `hasImagesBothSides = true` và **12 cặp** thiếu ảnh ít nhất 1 phía.
3. Mọi đường dẫn trong `imagePaths` đều tồn tại, định dạng WebP hợp lệ, kích thước `<= 100 KB`, **không chứa EXIF GPS**.
4. Không có trường `secretVerificationNote` hay `privateProofNote` xuất hiện trong dữ liệu đầu vào Matching (đảm bảo R3).
5. Không có chuỗi giống SĐT/CCCD/MSSV thật 8–12 chữ số trong văn bản mẫu.
