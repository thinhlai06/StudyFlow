# ADR-0006: Chọn .NET 10 LTS thay .NET 9

- Trạng thái: Đã chấp nhận
- Ngày: 2026-12-07
- Người quyết định: Thịnh (SM)

## Bối cảnh

Bản kế hoạch v4 dùng .NET 9. .NET 9 là bản STS, hết hỗ trợ ngày 10/11/2026, tức là đã hết hạn khi dự án chạy. Quyết định đổi được đưa ra trong Sprint 0, trước khi có dòng code nào, nên không tốn công chuyển đổi.

## Quyết định

Dùng **.NET 10 LTS** (C# 14, hỗ trợ đến 11/2028), EF Core 10 và Npgsql 10. Khóa SDK bằng `global.json` (10.0.100, `rollForward: latestFeature`). Ghim các gói NuGet ở dòng 10.0.x trong `Directory.Packages.props` (dòng 11.0.0 mới nhất không dùng cho .NET 10).

## Phương án đã cân nhắc

| Phương án | Ưu điểm | Nhược điểm |
|---|---|---|
| .NET 9 | Nhiều tài liệu | Đã hết hỗ trợ; không nhận bản vá bảo mật |
| .NET 10 LTS (chọn) | Hỗ trợ dài, C# 14 | Mọi máy phải cài SDK 10 và IDE hỗ trợ (Visual Studio 2022 không mở được `net10.0`) |

## Hệ quả

- Tốt: có bản vá bảo mật suốt thời gian dự án và sau đó.
- Đánh đổi: IDE phải là Visual Studio 2026, Rider 2025.3 trở lên, hoặc VS Code với C# Dev Kit. Cả 4 thành viên phải xác nhận máy chạy được `dotnet new mvc -f net10.0` (S0-01).
- Docker image dùng `mcr.microsoft.com/dotnet/sdk:10.0` và `aspnet:10.0`.

## Phương án dự phòng

Không có: không quay lại .NET 9 vì đã hết hỗ trợ.
