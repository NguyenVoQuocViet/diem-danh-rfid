# Hệ thống điểm danh sinh viên bằng thẻ RFID

Dự án dự thi **Cuộc thi Thiết kế phần mềm ứng dụng thực tế năm 2026** – Khoa CNTT, Trường ĐH Nha Trang.

Sinh viên chạm thẻ RFID vào đầu đọc RC522 (gắn ESP32-S3), thiết bị gửi mã thẻ lên web qua WiFi; hệ thống ghi nhận điểm danh theo thời gian thực và cung cấp báo cáo thống kê chuyên cần. Giảng viên chủ động mở/đóng và cài giờ điểm danh cho từng buổi học.

## Công nghệ

| Thành phần | Công nghệ |
|---|---|
| Vi điều khiển & đầu đọc | ESP32-S3 + RC522 (Arduino / thư viện MFRC522) |
| Backend | ASP.NET Core MVC (.NET SDK 10) |
| Truy cập dữ liệu | Entity Framework Core (code-first) |
| Cơ sở dữ liệu | Microsoft SQL Server |
| Giao diện | Razor Views (scaffolding) + Bootstrap |
| Realtime | SignalR |
| Giả lập phần cứng | Wokwi |

## Cấu trúc thư mục

```
DiemDanhRFID/
├── docs/                         # Tài liệu dự án (bản mô tả, chức năng...)
├── firmware/
│   └── esp32-rfid/               # Code ESP32-S3 + cấu hình Wokwi
│       ├── esp32-rfid.ino
│       ├── diagram.json          # Sơ đồ mạch cho Wokwi
│       └── wokwi.toml
└── src/
    └── DiemDanhRFID.Web/         # Dự án ASP.NET Core MVC
        ├── Controllers/
        ├── Models/               # Thực thể EF Core (sinh viên, buổi học...)
        ├── Data/                 # AppDbContext
        ├── Dtos/                 # Dữ liệu nhận từ ESP32
        ├── Hubs/                 # SignalR hub (realtime)
        ├── Services/
        ├── Views/
        └── wwwroot/              # Bootstrap, css, js
```

## Chạy backend (local)

```bash
cd src/DiemDanhRFID.Web
dotnet restore
# Sửa chuỗi kết nối trong appsettings.json cho khớp SQL Server của bạn
dotnet ef database update      # tạo database qua migration
dotnet run
```

Mặc định web chạy ở `https://localhost:5001` (hoặc cổng do dotnet cấp).

## Kết nối ESP32 / Wokwi với backend

1. Đưa backend ra một URL công khai: deploy (Azure App Service) **hoặc** mở localhost bằng `ngrok` / Cloudflare Tunnel.
2. Trong `firmware/esp32-rfid/esp32-rfid.ino`, sửa `BACKEND_URL` và `DEVICE_ID`.
3. Wokwi dùng WiFi `Wokwi-GUEST` (mật khẩu trống) — nạp code vào Wokwi để giả lập.

> Lưu ý: Wokwi chỉ gọi được backend qua URL công khai với gateway miễn phí; gọi thẳng `localhost` cần gói trả phí của Wokwi.

## API chính

| Method | Endpoint | Mô tả |
|---|---|---|
| POST | `/api/attendance` | ESP32 gửi `{ uid, deviceId }`; trả kết quả điểm danh |
| POST | `/api/sessions/{id}/open` | Giảng viên mở điểm danh (đặt giờ) |
| POST | `/api/sessions/{id}/close` | Đóng điểm danh, chốt vắng |

## Trạng thái

Đây là bộ khung khởi tạo. Các model, DbContext, hub SignalR và controller API đã có sẵn ở mức cơ bản; phần nghiệp vụ chi tiết, giao diện Razor và scaffolding CRUD sẽ bổ sung dần theo tài liệu trong `docs/`.
