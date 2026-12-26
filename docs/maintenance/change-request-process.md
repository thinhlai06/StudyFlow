# Quy trình Quản lý Thay đổi & Bảo trì Phần mềm (Change Request Process)

Tài liệu quy định quy trình xử lý Yêu cầu Thay đổi (Change Request — CR) sau khi chốt phiên bản `v1.0.0`, đảm bảo đầy đủ bằng chứng cho chủ đề **Software Maintenance** và **Software Testing** của môn học.

## 1. Vòng đời một Change Request

```mermaid
flowchart LR
    T["1. Tín hiệu / Vấn đề thực tế sau v1.0.0"] --> CR["2. Lập hồ sơ CR (Tác động & Kế hoạch hoàn tác)"]
    CR --> REV["3. Xác nhận phạm vi và tác động của CR"]
    REV --> BR["4. Tạo nhánh maintenance/CR-xx từ tag v1.0.0"]
    BR --> REG["5. Viết Regression Tests + Tests mới (TDD)"]
    REG --> IMP["6. Cài đặt thay đổi & chạy Benchmark đối chứng"]
    IMP --> PR["7. PR tự rà soát, CI xanh 100% -> Merge & tag v1.1.0"]
```

## 2. Cấu trúc Bắt buộc của một Hồ sơ CR

1. **Định danh & Nguồn kích hoạt:** Mã `CR-xx`, ngày lập, nguyên nhân gốc phát sinh từ phản hồi người dùng, vận hành thực tế hoặc phân tích lỗi báo cáo `v1.0.0`.
2. **Phân tích Tác động (Impact Analysis):** Danh sách rõ các module, bảng DB (migration), endpoint OpenAPI, luật nghiệp vụ (`R1–R12`) và giao diện bị ảnh hưởng.
3. **Tính Tương thích Ngược & Kế hoạch Hoàn tác (Backward Compatibility & Rollback):** Chứng minh các API/dữ liệu `v1.0.0` không bị phá vỡ và nêu rõ cách hoàn tác nếu phát sinh lỗi trên production.
4. **Kế hoạch Kiểm thử Hồi quy (Regression Test Plan):** Danh sách kịch bản `tests/regression/` xác nhận 100% luồng cốt lõi `v1.0.0` vẫn xanh sau khi áp dụng CR.
5. **Bằng chứng Xác minh:** Liên kết PR, kết quả CI, kết quả benchmark trước/sau và tag Git phát hành mới (`v1.0.0` → `v1.1.0`).
