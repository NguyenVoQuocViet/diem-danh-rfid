# Ngữ cảnh dự án — Hệ thống điểm danh RFID (dùng cho Claude Code)

> Lưu file này ở gốc repo với tên `CLAUDE.md` để Claude Code tự nạp mỗi phiên.
> Làm theo từng bước ở mục "KẾ HOẠCH". Mỗi bước có prompt mẫu để dán.

## 1. Tổng quan
Hệ thống điểm danh sinh viên bằng thẻ RFID/NFC. Sinh viên chạm thẻ vào đầu đọc
(ESP32) tại phòng; thiết bị gửi UID + mã thiết bị lên web qua WiFi; web ghi nhận
điểm danh realtime và thống kê chuyên cần. Giảng viên tự mở/đóng và cài giờ điểm
danh cho từng buổi. (Đồ án dự thi — Khoa CNTT, ĐH Nha Trang.)

## 2. Công nghệ (bắt buộc tuân thủ)
- Backend: **ASP.NET Core MVC**, **.NET SDK 10**.
- Dữ liệu: **Entity Framework Core** + **Microsoft SQL Server** (database `DiemDanhRFID_DB`).
- Giao diện: **Razor Views** (ưu tiên scaffolding) + **Bootstrap**.
- Realtime: **SignalR**.
- Triển khai: **Azure App Service** + **Azure SQL Database** (xem mục 9).
- Phần cứng: ESP32 + đầu đọc thẻ (firmware đã có — xem mục 3). Ngôn ngữ nội dung: **tiếng Việt**.

## 3. Trạng thái hiện tại
- ✅ **Database SQL Server đã tạo xong** bằng `DiemDanhRFID.sql` (đã chuẩn hóa 3NF, 12 bảng — mục 4).
- ✅ **Firmware ESP32 đã có** (2 bản): `esp32-pn532.ino` (ESP32 + PN532) và
  `esp32s3-rc522.ino` (ESP32-S3 + RC522). Cả hai gửi `POST /api/attendance` với body
  `{ "uid": "...", "deviceId": "<MaTB>" }` và nhận `{ ketQua, tenSinhVien, thongBao }`.
- ⏳ **Backend / API / Frontend: CHƯA làm** — bắt đầu từ Bước 1 trong KẾ HOẠCH.
- Chưa có project .NET nào; sẽ tạo mới và map model khớp database đã tồn tại.

## 4. Lược đồ cơ sở dữ liệu (ĐÃ TẠO — model EF phải khớp đúng, 3NF)
Database `DiemDanhRFID_DB`. Khóa chính dùng mã nghiệp vụ (không dùng Id identity cho
các bảng danh mục). Enum lưu dạng int.

1. **Tiets** — PK `Tiet`(int). `GioBatDau`(time), `GioKetThuc`(time). (Giờ cố định theo tiết.)
2. **Lops** — PK `MaLop`. `Nganh`, `Khoa`. (Lớp sinh hoạt.)
3. **SinhViens** — PK `MSSV`. `HoTen`, `MaLop`(FK→Lops), `UidThe`(unique khi ≠ null), `Email`.
4. **NguoiDungs** — PK `MaND`. `TenDangNhap`(unique), `MatKhauHash`, `HoTen`(chỉ cho GV/QL),
   `VaiTro`(0=SinhVien,1=GiangVien,2=QuanLy), `MSSV`(FK→SinhViens, null).
5. **ThietBis** — PK `MaTB` (= deviceId ESP32). `Phong`, `DangHoatDong`, `LanKetNoiCuoi`.
6. **HocPhans** — PK `MaHP`. `TenHP`, `SoTinChi`. (Danh mục học phần.)
7. **LopHocPhans** — PK `MaLHP`. `MaHP`(FK→HocPhans), `Nhom`, `MaGV`(FK→NguoiDungs.MaND),
   `NguongVangToiDa`. (KHÔNG chứa tên môn & lịch học.)
8. **LichHocs** — PK `MaLich`(int identity). `MaLHP`(FK), `Thu`(2..7),
   `TietBatDau`(FK→Tiets), `TietKetThuc`(FK→Tiets), `Phong`. Unique `(MaLHP,Thu,TietBatDau)`.
   Một lớp học phần có NHIỀU lịch học/tuần.
9. **DangKyHocPhans** — PK kết hợp `(MSSV, MaLHP)`. `NgayDangKy`. FK→SinhViens, LopHocPhans.
   (Quan hệ N-N sinh viên ↔ lớp học phần = danh sách đăng ký.)
10. **BuoiHocs** — PK `MaBuoiHoc`(int identity). `MaLich`(FK→LichHocs), `Ngay`(date),
    `NgayMo`(datetime), `NgayDong`(datetime), `MocDiMuonPhut`(int),
    `TrangThai`(0=ChuaMo,1=DangMo,2=DaDong). (Gắn với 1 lịch học; suy ra lớp/phòng qua LichHocs.)
11. **DiemDanhs** — PK `MaDiemDanh`(int identity). `MaBuoiHoc`(FK), `MSSV`(FK),
    `ThoiGianCham`(datetime null), `TrangThai`(0=CoMat,1=DiMuon,2=Vang), `MaTB`(FK null).
    **Unique `(MaBuoiHoc, MSSV)`** để chặn trùng.
12. **Logs** — PK `MaLog`(int identity). `LoaiLog`(0=QuetThe,1=DiemDanh), `ThoiGian`, `HanhDong`,
    `NoiDung`, `MaND`, `Uid`, `MaTB`, `Phong`, `MSSV`, `MaBuoiHoc` (không FK). Thay cho bảng ThongBaos cũ;
    log cũ hơn 1 năm tự xóa (xem `sql/doi-ThongBaos-thanh-Logs.sql`).

## 5. Hợp đồng API cho ESP32 (không đổi tên trường)
- `POST /api/attendance` — body `{ "uid": string, "deviceId": string }` (deviceId = MaTB).
- Trả JSON: `{ "ketQua": string, "tenSinhVien": string, "thongBao": string }`.
  - `ketQua` ∈ `co_mat | di_muon | da_diem_danh | ngoai_gio | chua_dang_ky | the_la`.

## 6. Quy tắc nghiệp vụ điểm danh
Khi nhận `{uid, deviceId}`:
1. Tra `ThietBis` theo `MaTB = deviceId` → lấy `Phong`; không có → `the_la`. Cập nhật `LanKetNoiCuoi`.
2. Tra `SinhViens` theo `UidThe = uid` → `MSSV`; không có → `the_la`.
3. Tìm `BuoiHocs` đang `DangMo` mà `LichHocs.Phong` (qua `MaLich`) = `ThietBis.Phong`;
   không có → `ngoai_gio`. Từ đây suy ra `MaLHP` (qua `LichHocs`).
4. Kiểm tra `DangKyHocPhans(MSSV, MaLHP)`: sinh viên chưa đăng ký lớp → `chua_dang_ky`.
5. Đã có `DiemDanhs` cho (buổi, SV) → `da_diem_danh`.
6. Phân loại: `ThoiGianCham <= NgayMo + MocDiMuonPhut` → `CoMat` (co_mat), ngược lại `DiMuon` (di_muon).
7. Lưu `DiemDanhs` (kèm `MaTB`), đẩy SignalR `DiemDanhMoi` xuống web, trả kết quả cho ESP32.

Mở điểm danh: giảng viên tạo/chọn `BuoiHocs`, đặt `NgayMo` + `MocDiMuonPhut`, set `TrangThai=DangMo`.
Đóng điểm danh: set `TrangThai=DaDong`, `NgayDong=now`; với mọi SV trong `DangKyHocPhans`
của `MaLHP` tương ứng mà chưa có bản ghi → tạo `DiemDanhs` trạng thái `Vang`.
Thống kê vắng: gộp theo `MaLHP` (join `BuoiHocs→LichHocs→MaLHP`), **không tách theo lịch**;
cảnh báo khi số buổi vắng ≥ `NguongVangToiDa`.

## 7. Phân quyền
- Giảng viên (VaiTro=1): chỉ thấy/điều khiển `LopHocPhans` có `MaGV` = mình.
- Sinh viên (VaiTro=0): chỉ xem chuyên cần bản thân.
- Quản lý (VaiTro=2): toàn quyền quản lý dữ liệu & báo cáo.
- Chặn mở hai buổi `DangMo` cùng lúc trên cùng một phòng.

## 8. Quy ước code
- Đặt tên lớp/bảng/cột đúng như mục 4 để EF map trúng database có sẵn.
- **Database đã tồn tại**: KHÔNG tạo migration ghi đè. Hãy map model vào DB hiện có
  (cấu hình `HasKey`, `ToTable`, quan hệ, unique index) — hoặc scaffold DbContext từ DB
  rồi tinh chỉnh. Nếu dùng migration, chỉ dùng để đồng bộ, không drop/tạo lại bảng.
- Mật khẩu băm bằng `PasswordHasher` của ASP.NET Core (dữ liệu mẫu đang là placeholder).
- Chuỗi kết nối đọc qua key `DefaultConnection` (xem mục 9 cho dev vs prod).
- Các giá trị enum lưu đúng số như mục 4.
- **Kiến trúc**: logic nghiệp vụ đặt trong folder `Services/` (mỗi service có interface +
  class, đăng ký DI trong `Program.cs`); controller chỉ nhận request và gọi service.
  Ví dụ: `Services/DiemDanhService` (điểm danh, mở/đóng), `Services/ThongKeService`
  (thống kê). CRUD các bảng danh mục để **scaffolding** sinh thẳng vào controller,
  KHÔNG cần service. Cấu trúc: `Controllers/ Services/ Models/ Data/ Hubs/ Dtos/ Views/`.
- **Truy cập dữ liệu (hướng LAI)**:
  - CRUD các bảng danh mục + nghiệp vụ điểm danh → dùng **EF Core** (LINQ / scaffolding).
  - Phần **thống kê / báo cáo** → viết bằng **stored procedure** trong SQL Server, gọi
    từ `Services/ThongKeService` qua `FromSqlRaw` (map vào **keyless entity** cho kết quả
    tổng hợp). Truyền tham số bằng `FromSqlInterpolated`/`SqlParameter` để chống SQL injection.
  - Đặt file script SP kèm repo (vd `sql/stored-procedures.sql`) để chạy trên cả local & Azure.

## 9. Triển khai online (Azure) — cấu hình connection string
Online dùng **Azure SQL Database** (SQL Server quản lý trên cloud); web chạy trên
**Azure App Service**. Database vẫn là SQL Server nên code/model KHÔNG đổi — chỉ đổi
chuỗi kết nối theo môi trường.

- **Dev (máy cá nhân)** — để trong `appsettings.Development.json` (đã bị .gitignore):
  `Server=localhost;Database=DiemDanhRFID_DB;Trusted_Connection=True;TrustServerCertificate=True;`
- **Prod (Azure)** — SQL authentication + mã hóa:
  `Server=tcp:<ten>.database.windows.net,1433;Database=DiemDanhRFID_DB;User Id=<user>;Password=<pwd>;Encrypt=True;`
- **KHÔNG commit** chuỗi prod/mật khẩu. Đặt qua cấu hình host: Azure App Service →
  Settings → Connection strings (tên `DefaultConnection`, type SQLAzure). ASP.NET Core
  tự đọc và đè lên appsettings; `Program.cs` chỉ gọi `GetConnectionString("DefaultConnection")`,
  không phân nhánh cứng theo môi trường.
- Mở **firewall** Azure SQL cho App Service (bật "Allow Azure services" hoặc thêm IP).
- Tạo schema trên Azure SQL **một lần**: chạy `DiemDanhRFID.sql` (hoặc `dotnet ef database
  update` trỏ tới Azure). Local và prod dùng chung script/model.
- **SignalR**: bật **WebSockets** cho App Service (Configuration → General settings);
  nếu chạy nhiều instance thì cân nhắc Azure SignalR Service.
- URL `https://<app>.azurewebsites.net` dùng làm `BACKEND_URL` cho ESP32 và "link chạy
  thử" trong hồ sơ dự thi.

---

# KẾ HOẠCH — làm từng bước (mỗi bước một phiên Claude Code)

### Bước 1 — Tạo project & kết nối database
> "Đọc `CLAUDE.md`. Tạo project ASP.NET Core MVC (.NET 10) tên DiemDanhRFID.Web, cài
> EF Core SqlServer, cấu hình chuỗi kết nối `DefaultConnection` tới database
> `DiemDanhRFID_DB` (đã tồn tại). Chạy thử build và kiểm tra kết nối DB."

### Bước 2 — Model EF Core + DbContext khớp 12 bảng
> "Tạo các model EF Core và `AppDbContext` khớp đúng 12 bảng ở mục 4 của `CLAUDE.md`
> (khóa MSSV/MaND/MaTB/MaLHP..., khóa kết hợp cho DangKyHocPhans, FK và unique index).
> Dùng database hiện có, KHÔNG tạo migration ghi đè. Build thử và đọc được dữ liệu mẫu."

### Bước 3 — API nhận điểm danh + SignalR
> "Viết `AttendanceApiController` cho `POST /api/attendance` theo hợp đồng API (mục 5)
> và quy tắc nghiệp vụ (mục 6): tra thiết bị→phòng, tra SV theo UID, tìm buổi đang mở
> theo phòng, kiểm tra đăng ký, chặn trùng, phân loại Có mặt/Muộn. Đặt TOÀN BỘ nghiệp vụ
> trong `Services/DiemDanhService` (có interface, đăng ký DI); controller chỉ gọi service.
> Thêm `DiemDanhHub` (SignalR) đẩy sự kiện `DiemDanhMoi`. Trả JSON đúng trường."

### Bước 4 — Trang điểm danh realtime (giảng viên)
> "Tạo trang giảng viên hiển thị realtime danh sách sinh viên vừa chạm thẻ cho buổi
> đang mở, dùng SignalR client (JS) lắng nghe `DiemDanhMoi`. Giao diện Bootstrap."

### Bước 5 — Mở/đóng & cài giờ điểm danh (giảng viên)
> "Thêm chức năng giảng viên: tạo/chọn buổi học từ lịch, Mở/Đóng điểm danh, đặt
> `NgayMo` và `MocDiMuonPhut`; khi đóng thì đánh Vắng cho SV đã đăng ký mà chưa chạm.
> Chặn mở trùng buổi trên cùng phòng. Đặt logic trong `Services/DiemDanhService`.
> Áp phân quyền (mục 7)."

### Bước 6 — CRUD quản lý (scaffolding)
> "Dùng scaffolding tạo CRUD cho: Lops, SinhViens (gán UID thẻ), HocPhans, LopHocPhans,
> LichHocs (thứ/tiết/phòng), ThietBis, DangKyHocPhans. Tùy biến Razor + Bootstrap."

### Bước 7 — Đăng nhập & phân quyền
> "Thêm đăng nhập (cookie auth) và phân quyền 3 vai trò theo mục 7, băm mật khẩu bằng
> PasswordHasher. Chặn truy cập trang theo vai trò."

### Bước 8 — Trang sinh viên
> "Tạo trang cho sinh viên xem phần trăm chuyên cần theo lớp học phần (gộp các lịch),
> lịch sử buổi, và cảnh báo khi số buổi vắng ≥ `NguongVangToiDa`."

### Bước 9 — Thống kê & xuất báo cáo
> "Tạo trang thống kê chuyên cần theo lớp học phần (biểu đồ) và xuất danh sách điểm
> danh ra Excel/PDF. Phần tổng hợp viết bằng **stored procedure** SQL Server (lưu ở
> `sql/stored-procedures.sql`), gọi qua `FromSqlRaw` + keyless entity trong
> `Services/ThongKeService`. CRUD vẫn để EF như các bước trước."

### Bước 10 (tùy chọn) — Thông báo & chống gian lận
> "Thêm gửi thông báo Zalo/Email khi vắng, ghi log vào `ThongBaos`; log thiết bị/phòng,
> chặn chạm ngoài khung giờ để chống gian lận."

### Bước 11 — Triển khai lên Azure
> "Cấu hình và deploy DiemDanhRFID.Web lên Azure App Service + Azure SQL Database theo
> mục 9 của `CLAUDE.md`: tạo Azure SQL, chạy schema từ `DiemDanhRFID.sql`, đặt connection
> string `DefaultConnection` (SQL auth, Encrypt=True) qua Connection strings của App
> Service (không commit mật khẩu), mở firewall, bật WebSockets cho SignalR, rồi publish.
> Lấy URL `https://<app>.azurewebsites.net` để điền vào `BACKEND_URL` của ESP32."

> Mẹo: mỗi bước xong hãy commit. Nếu Claude Code đi lệch lược đồ DB, nhắc nó đọc lại
> mục 4; nếu lệch nghiệp vụ, nhắc đọc lại mục 6. Để sẵn `DiemDanhRFID.sql` và các file
> `.ino` trong repo để Claude Code tham chiếu.