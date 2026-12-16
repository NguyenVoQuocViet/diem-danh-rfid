/* =====================================================================
   HỆ THỐNG ĐIỂM DANH SINH VIÊN BẰNG THẺ RFID
   Script tạo cơ sở dữ liệu - Microsoft SQL Server (T-SQL)

   Quy ước khóa chính:
     - SinhViens      : PK = MSSV
     - NguoiDungs     : PK = MaND
     - ThietBis       : PK = MaTB  (cũng là deviceId ESP32 gửi lên)
     - LopHocPhans    : PK = MaLHP (kèm thời khóa biểu: thứ, tiết, giờ, phòng)
     - BuoiHocs       : PK = MaBuoiHoc
     - DiemDanhs      : PK = MaDiemDanh
     - ThongBaos      : PK = MaThongBao

   Quy ước Thu (thứ trong tuần): 2=Thứ Hai, 3=Thứ Ba, ... 7=Thứ Bảy.
   ===================================================================== */

IF DB_ID('DiemDanhRFID') IS NULL
    CREATE DATABASE DiemDanhRFID;
GO
USE DiemDanhRFID;
GO

/* Xóa bảng cũ (để chạy lại được) - theo thứ tự phụ thuộc ---------- */
DROP TABLE IF EXISTS dbo.DiemDanhs;
DROP TABLE IF EXISTS dbo.ThongBaos;
DROP TABLE IF EXISTS dbo.BuoiHocs;
DROP TABLE IF EXISTS dbo.LopHocPhans;
DROP TABLE IF EXISTS dbo.NguoiDungs;
DROP TABLE IF EXISTS dbo.ThietBis;
DROP TABLE IF EXISTS dbo.SinhViens;
GO

/* 1) SINH VIÊN - khóa chính là MSSV ------------------------------ */
CREATE TABLE dbo.SinhViens (
    MSSV    NVARCHAR(20)  NOT NULL PRIMARY KEY,
    HoTen   NVARCHAR(100) NOT NULL,
    Lop     NVARCHAR(30)  NULL,
    Nganh   NVARCHAR(50)  NULL,
    Khoa    NVARCHAR(10)  NULL,
    UidThe  NVARCHAR(32)  NULL,          -- mã UID thẻ RFID/NFC đã gán
    Email   NVARCHAR(100) NULL
);
GO

/* 2) NGƯỜI DÙNG - khóa chính MaND -------------------------------- */
-- VaiTro: 0 = SinhVien, 1 = GiangVien, 2 = QuanLy
CREATE TABLE dbo.NguoiDungs (
    MaND         NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenDangNhap  NVARCHAR(50)  NOT NULL,
    MatKhauHash  NVARCHAR(256) NOT NULL,
    HoTen        NVARCHAR(100) NULL,
    VaiTro       INT           NOT NULL DEFAULT 0,
    MSSV         NVARCHAR(20)  NULL,     -- liên kết hồ sơ sinh viên (nếu là SV)
    CONSTRAINT FK_NguoiDungs_SinhViens FOREIGN KEY (MSSV)
        REFERENCES dbo.SinhViens(MSSV),
    CONSTRAINT CK_NguoiDungs_VaiTro CHECK (VaiTro IN (0,1,2))
);
GO

/* 3) THIẾT BỊ - khóa chính MaTB (= deviceId) --------------------- */
CREATE TABLE dbo.ThietBis (
    MaTB           NVARCHAR(50) NOT NULL PRIMARY KEY,
    Phong          NVARCHAR(30) NULL,
    DangHoatDong   BIT          NOT NULL DEFAULT 1,
    LanKetNoiCuoi  DATETIME2    NULL
);
GO

/* 4) LỚP HỌC PHẦN - khóa chính MaLHP, kèm thời khóa biểu --------- */
-- Mỗi dòng = một buổi cố định trong tuần của lớp (theo TKB).
-- Lớp học 2 buổi/tuần -> tạo 2 dòng với MaLHP khác nhau (vd thêm hậu tố ngày).
CREATE TABLE dbo.LopHocPhans (
    MaLHP           NVARCHAR(30)  NOT NULL PRIMARY KEY,
    MaHP            NVARCHAR(20)  NOT NULL,     -- mã học phần, vd INS360
    Nhom            NVARCHAR(10)  NULL,         -- nhóm, vd 04
    TenMon          NVARCHAR(100) NOT NULL,
    MaGV            NVARCHAR(20)  NULL,         -- giảng viên (NguoiDung vai trò GV)
    Thu             INT           NOT NULL,     -- 2..7
    TietBatDau      INT           NULL,
    TietKetThuc     INT           NULL,
    GioBatDau       TIME          NULL,         -- giờ bắt đầu (tham khảo, có thể chỉnh)
    GioKetThuc      TIME          NULL,
    Phong           NVARCHAR(30)  NULL,
    NguongVangToiDa INT           NOT NULL DEFAULT 3,
    CONSTRAINT FK_LopHocPhans_NguoiDungs FOREIGN KEY (MaGV)
        REFERENCES dbo.NguoiDungs(MaND),
    CONSTRAINT CK_LopHocPhans_Thu CHECK (Thu BETWEEN 2 AND 8)
);
GO

/* 5) BUỔI HỌC - khóa chính MaBuoiHoc ----------------------------- */
-- Một lần điểm danh cụ thể của một lớp. Thời gian lớp lấy từ LopHocPhan,
-- bảng này chỉ lưu ngày diễn ra và thời điểm MỞ/ĐÓNG điểm danh thực tế.
-- TrangThai: 0 = ChuaMo, 1 = DangMo, 2 = DaDong
CREATE TABLE dbo.BuoiHocs (
    MaBuoiHoc      INT IDENTITY(1,1) PRIMARY KEY,
    MaLHP          NVARCHAR(30) NOT NULL,
    Ngay           DATE         NOT NULL,
    NgayMo         DATETIME2    NULL,       -- thời điểm giảng viên mở điểm danh
    NgayDong       DATETIME2    NULL,       -- thời điểm đóng điểm danh
    MocDiMuonPhut  INT          NOT NULL DEFAULT 10,
    TrangThai      INT          NOT NULL DEFAULT 0,
    CONSTRAINT FK_BuoiHocs_LopHocPhans FOREIGN KEY (MaLHP)
        REFERENCES dbo.LopHocPhans(MaLHP),
    CONSTRAINT CK_BuoiHocs_TrangThai CHECK (TrangThai IN (0,1,2))
);
GO

/* 6) ĐIỂM DANH - khóa chính MaDiemDanh --------------------------- */
-- TrangThai: 0 = CoMat, 1 = DiMuon, 2 = Vang
CREATE TABLE dbo.DiemDanhs (
    MaDiemDanh   INT IDENTITY(1,1) PRIMARY KEY,
    MaBuoiHoc    INT          NOT NULL,
    MSSV         NVARCHAR(20) NOT NULL,
    ThoiGianCham DATETIME2    NULL,         -- NULL nếu bị đánh vắng khi chốt buổi
    TrangThai    INT          NOT NULL DEFAULT 2,
    MaTB         NVARCHAR(50) NULL,         -- đầu đọc ghi nhận (chống gian lận)
    CONSTRAINT FK_DiemDanhs_BuoiHocs  FOREIGN KEY (MaBuoiHoc) REFERENCES dbo.BuoiHocs(MaBuoiHoc),
    CONSTRAINT FK_DiemDanhs_SinhViens FOREIGN KEY (MSSV)      REFERENCES dbo.SinhViens(MSSV),
    CONSTRAINT FK_DiemDanhs_ThietBis  FOREIGN KEY (MaTB)      REFERENCES dbo.ThietBis(MaTB),
    CONSTRAINT CK_DiemDanhs_TrangThai CHECK (TrangThai IN (0,1,2))
);
GO

/* 7) THÔNG BÁO - khóa chính MaThongBao --------------------------- */
CREATE TABLE dbo.ThongBaos (
    MaThongBao   INT IDENTITY(1,1) PRIMARY KEY,
    MSSV         NVARCHAR(20)  NULL,
    NoiDung      NVARCHAR(500) NOT NULL,
    Kenh         NVARCHAR(20)  NOT NULL DEFAULT N'Email',   -- 'Email' | 'Zalo'
    ThoiGianGui  DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    ThanhCong    BIT           NOT NULL DEFAULT 0,
    CONSTRAINT FK_ThongBaos_SinhViens FOREIGN KEY (MSSV)
        REFERENCES dbo.SinhViens(MSSV)
);
GO

/* =====================================================================
   INDEX & RÀNG BUỘC DUY NHẤT
   ===================================================================== */
-- UID thẻ duy nhất, nhưng cho phép nhiều SV chưa gán thẻ (NULL)
CREATE UNIQUE INDEX UX_SinhViens_UidThe ON dbo.SinhViens(UidThe)
    WHERE UidThe IS NOT NULL;

-- Tên đăng nhập duy nhất
CREATE UNIQUE INDEX UX_NguoiDungs_TenDangNhap ON dbo.NguoiDungs(TenDangNhap);

-- Mỗi sinh viên chỉ có 1 bản ghi điểm danh / buổi (CHẶN TRÙNG)
CREATE UNIQUE INDEX UX_DiemDanhs_Buoi_SinhVien ON dbo.DiemDanhs(MaBuoiHoc, MSSV);

-- Index hỗ trợ truy vấn theo khóa ngoại
CREATE INDEX IX_LopHocPhans_MaGV   ON dbo.LopHocPhans(MaGV);
CREATE INDEX IX_BuoiHocs_MaLHP     ON dbo.BuoiHocs(MaLHP);
CREATE INDEX IX_DiemDanhs_MSSV     ON dbo.DiemDanhs(MSSV);
CREATE INDEX IX_DiemDanhs_MaTB     ON dbo.DiemDanhs(MaTB);
GO

/* =====================================================================
   DỮ LIỆU MẪU (theo thời khóa biểu của nhóm) - có thể xóa
   Lưu ý: MatKhauHash chỉ là chuỗi mẫu; khi làm thật hãy băm bằng
   PasswordHasher của ASP.NET Core. Giờ các tiết là tham khảo, chỉnh lại
   cho đúng lịch trường.
   ===================================================================== */
-- Sinh viên
INSERT INTO dbo.SinhViens (MSSV, HoTen, Lop, Nganh, Khoa, UidThe, Email) VALUES
    (N'66130419', N'Le Tan Danh',    N'66.CNTT', N'Cong nghe thong tin', N'K66', N'A1B2C3D4', N'danh@ntu.edu.vn'),
    (N'66131937', N'Tran Duy Luong',  N'66.CNTT', N'Cong nghe thong tin', N'K66', N'11223344', N'luong@ntu.edu.vn'),
    (N'66133256', N'Nguyen Dinh Tai', N'66.CNTT', N'Cong nghe thong tin', N'K66', N'55667788', N'tai@ntu.edu.vn');

-- Tài khoản
INSERT INTO dbo.NguoiDungs (MaND, TenDangNhap, MatKhauHash, HoTen, VaiTro, MSSV) VALUES
    (N'AD001', N'admin',  N'PLACEHOLDER_HASH', N'Quan ly khoa',     2, NULL),
    (N'GV001', N'gv.huy', N'PLACEHOLDER_HASH', N'Nguyen Huynh Huy', 1, NULL);

-- Thiết bị (mỗi phòng một đầu đọc)
INSERT INTO dbo.ThietBis (MaTB, Phong) VALUES
    (N'ESP_G3103', N'G3.103'),
    (N'ESP_G3104', N'G3.104'),
    (N'ESP_G3303', N'G3.303');

-- Lớp học phần theo TKB (Thu: 3=Thứ Ba, 4=Thứ Tư, 6=Thứ Sáu)
INSERT INTO dbo.LopHocPhans (MaLHP, MaHP, Nhom, TenMon, MaGV, Thu, TietBatDau, TietKetThuc, GioBatDau, GioKetThuc, Phong) VALUES
    (N'INS360-04',    N'INS360', N'04', N'Phan tich thiet ke he thong thong tin', N'GV001', 3, 1, 3, '07:00', '09:35', N'G3.103'),
    (N'SOT355-02-T3', N'SOT355', N'02', N'Phat trien ung dung Web',                N'GV001', 3, 4, 5, '09:40', '11:25', N'G3.103'),
    (N'SOT355-02-T6', N'SOT355', N'02', N'Phat trien ung dung Web',                N'GV001', 6, 4, 5, '09:40', '11:25', N'G3.104'),
    (N'INS335-03',    N'INS335', N'03', N'Thong ke may tinh',                      N'GV001', 6, 1, 3, '07:00', '09:35', N'G3.104'),
    (N'SOT344-01-T3', N'SOT344', N'01', N'Tri tue nhan tao',                       N'GV001', 3, 7, 8, '13:50', '15:35', N'G3.303'),
    (N'SOT344-01-T6', N'SOT344', N'01', N'Tri tue nhan tao',                       N'GV001', 6, 6, 7, '13:00', '14:40', N'G3.302'),
    (N'NEC329-05',    N'NEC329', N'05', N'Mang may tinh',                          N'GV001', 4, 7, 8, '13:50', '15:35', N'G6.104');

-- Một buổi học đang MỞ điểm danh (lớp INS360-04 tại G3.103) để test ngay
INSERT INTO dbo.BuoiHocs (MaLHP, Ngay, NgayMo, MocDiMuonPhut, TrangThai) VALUES
    (N'INS360-04', CAST(SYSDATETIME() AS DATE), SYSDATETIME(), 10, 1);
GO

PRINT N'>> Tao database DiemDanhRFID thanh cong.';
GO
