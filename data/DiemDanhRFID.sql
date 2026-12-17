/* =====================================================================
   HỆ THỐNG ĐIỂM DANH SINH VIÊN BẰNG THẺ RFID
   Script tạo cơ sở dữ liệu - SQL Server (T-SQL) - ĐÃ CHUẨN HÓA 3NF

   Danh sách bảng (12 bảng = 11 bảng yêu cầu + bảng Tiets để tách giờ theo tiết):
     Tiets, Lops, SinhViens, NguoiDungs, ThietBis, HocPhans,
     LopHocPhans, LichHocs, DangKyHocPhans, BuoiHocs, DiemDanhs, Logs

   Thu: 2=Thứ Hai ... 7=Thứ Bảy. VaiTro: 0=SinhVien,1=GiangVien,2=QuanLy.
   ===================================================================== */

IF DB_ID('DiemDanhRFID_DB') IS NULL
    CREATE DATABASE DiemDanhRFID_DB;
GO
USE DiemDanhRFID_DB;
GO

/* 1) TIETS - giờ cố định theo tiết (Tiet -> GioBatDau, GioKetThuc) */
CREATE TABLE dbo.Tiets (
    Tiet       INT  NOT NULL PRIMARY KEY,
    GioBatDau  TIME NOT NULL,
    GioKetThuc TIME NOT NULL
);
GO

/* 2) LOPS - lớp sinh hoạt (MaLop -> Nganh, Khoa) ----------------- */
CREATE TABLE dbo.Lops (
    MaLop  NVARCHAR(30) NOT NULL PRIMARY KEY,
    Nganh  NVARCHAR(50) NULL,
    Khoa   NVARCHAR(10) NULL
);
GO

/* 3) SINHVIENS - PK MSSV ---------------------------------------- */
CREATE TABLE dbo.SinhViens (
    MSSV    NVARCHAR(20)  NOT NULL PRIMARY KEY,
    HoTen   NVARCHAR(100) NOT NULL,
    MaLop   NVARCHAR(30)  NULL,
    UidThe  NVARCHAR(32)  NULL,          -- mã UID thẻ RFID/NFC
    Email   NVARCHAR(100) NULL,
    CONSTRAINT FK_SinhViens_Lops FOREIGN KEY (MaLop) REFERENCES dbo.Lops(MaLop)
);
GO

/* 4) NGUOIDUNGS - PK MaND (HoTen chỉ dùng cho GV/Quản lý) -------- */
CREATE TABLE dbo.NguoiDungs (
    MaND         NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenDangNhap  NVARCHAR(50)  NOT NULL,
    MatKhauHash  NVARCHAR(256) NOT NULL,
    HoTen        NVARCHAR(100) NULL,     -- GV/Quản lý; tài khoản SV lấy tên từ SinhViens
    VaiTro       INT           NOT NULL DEFAULT 0,
    MSSV         NVARCHAR(20)  NULL,
    CONSTRAINT FK_NguoiDungs_SinhViens FOREIGN KEY (MSSV) REFERENCES dbo.SinhViens(MSSV),
    CONSTRAINT CK_NguoiDungs_VaiTro CHECK (VaiTro IN (0,1,2))
);
GO

/* 5) THIETBIS - PK MaTB (= deviceId ESP32) ---------------------- */
CREATE TABLE dbo.ThietBis (
    MaTB           NVARCHAR(50) NOT NULL PRIMARY KEY,
    Phong          NVARCHAR(30) NULL,
    DangHoatDong   BIT          NOT NULL DEFAULT 1,
    LanKetNoiCuoi  DATETIME2    NULL
);
GO

/* 6) HOCPHANS - danh mục học phần (MaHP -> TenHP) ---------------- */
CREATE TABLE dbo.HocPhans (
    MaHP      NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenHP     NVARCHAR(100) NOT NULL,
    SoTinChi  INT           NULL
);
GO

/* 7) LOPHOCPHANS - PK MaLHP (không còn tên môn & lịch học) ------- */
CREATE TABLE dbo.LopHocPhans (
    MaLHP           NVARCHAR(30) NOT NULL PRIMARY KEY,
    MaHP            NVARCHAR(20) NOT NULL,
    Nhom            NVARCHAR(10) NULL,
    MaGV            NVARCHAR(20) NULL,     -- giảng viên (NguoiDungs vai trò GV)
    NguongVangToiDa INT          NOT NULL DEFAULT 3,
    CONSTRAINT FK_LopHocPhans_HocPhans  FOREIGN KEY (MaHP) REFERENCES dbo.HocPhans(MaHP),
    CONSTRAINT FK_LopHocPhans_NguoiDungs FOREIGN KEY (MaGV) REFERENCES dbo.NguoiDungs(MaND)
);
GO

/* 8) LICHHOCS - lịch học trong tuần của lớp học phần ------------- */
-- Một LopHocPhan có nhiều LichHoc (nhiều buổi/tuần, phòng có thể khác nhau).
CREATE TABLE dbo.LichHocs (
    MaLich       INT IDENTITY(1,1) PRIMARY KEY,
    MaLHP        NVARCHAR(30) NOT NULL,
    Thu          INT          NOT NULL,     -- 2..7
    TietBatDau   INT          NOT NULL,     -- FK -> Tiets
    TietKetThuc  INT          NOT NULL,     -- FK -> Tiets
    Phong        NVARCHAR(30) NULL,
    CONSTRAINT FK_LichHocs_LopHocPhans FOREIGN KEY (MaLHP)       REFERENCES dbo.LopHocPhans(MaLHP),
    CONSTRAINT FK_LichHocs_TietBatDau  FOREIGN KEY (TietBatDau)  REFERENCES dbo.Tiets(Tiet),
    CONSTRAINT FK_LichHocs_TietKetThuc FOREIGN KEY (TietKetThuc) REFERENCES dbo.Tiets(Tiet),
    CONSTRAINT CK_LichHocs_Thu CHECK (Thu BETWEEN 2 AND 8),
    CONSTRAINT UQ_LichHocs UNIQUE (MaLHP, Thu, TietBatDau)
);
GO

/* 9) DANGKYHOCPHANS - N-N sinh viên <-> lớp học phần ------------- */
CREATE TABLE dbo.DangKyHocPhans (
    MSSV       NVARCHAR(20) NOT NULL,
    MaLHP      NVARCHAR(30) NOT NULL,
    NgayDangKy DATE         NULL,
    CONSTRAINT PK_DangKyHocPhans PRIMARY KEY (MSSV, MaLHP),
    CONSTRAINT FK_DangKy_SinhViens   FOREIGN KEY (MSSV)  REFERENCES dbo.SinhViens(MSSV),
    CONSTRAINT FK_DangKy_LopHocPhans FOREIGN KEY (MaLHP) REFERENCES dbo.LopHocPhans(MaLHP)
);
GO

/* 10) BUOIHOCS - phiên điểm danh thực tế, gắn với 1 lịch học ----- */
-- TrangThai: 0=ChuaMo, 1=DangMo, 2=DaDong
CREATE TABLE dbo.BuoiHocs (
    MaBuoiHoc      INT IDENTITY(1,1) PRIMARY KEY,
    MaLich         INT          NOT NULL,
    Ngay           DATE         NOT NULL,
    NgayMo         DATETIME2    NULL,
    NgayDong       DATETIME2    NULL,
    MocDiMuonPhut  INT          NOT NULL DEFAULT 10,
    TrangThai      INT          NOT NULL DEFAULT 0,
    CONSTRAINT FK_BuoiHocs_LichHocs FOREIGN KEY (MaLich) REFERENCES dbo.LichHocs(MaLich),
    CONSTRAINT CK_BuoiHocs_TrangThai CHECK (TrangThai IN (0,1,2))
);
GO

/* 11) DIEMDANHS - kết quả điểm danh ----------------------------- */
-- TrangThai: 0=CoMat, 1=DiMuon, 2=Vang
CREATE TABLE dbo.DiemDanhs (
    MaDiemDanh   INT IDENTITY(1,1) PRIMARY KEY,
    MaBuoiHoc    INT          NOT NULL,
    MSSV         NVARCHAR(20) NOT NULL,
    ThoiGianCham DATETIME2    NULL,
    TrangThai    INT          NOT NULL DEFAULT 2,
    MaTB         NVARCHAR(50) NULL,     -- đầu đọc ghi nhận (chống gian lận)
    CONSTRAINT FK_DiemDanhs_BuoiHocs  FOREIGN KEY (MaBuoiHoc) REFERENCES dbo.BuoiHocs(MaBuoiHoc),
    CONSTRAINT FK_DiemDanhs_SinhViens FOREIGN KEY (MSSV)      REFERENCES dbo.SinhViens(MSSV),
    CONSTRAINT FK_DiemDanhs_ThietBis  FOREIGN KEY (MaTB)      REFERENCES dbo.ThietBis(MaTB),
    CONSTRAINT CK_DiemDanhs_TrangThai CHECK (TrangThai IN (0,1,2))
);
GO

/* 12) LOGS - nhật ký hệ thống: quét thẻ + mở/đóng điểm danh ----- */
CREATE TABLE dbo.Logs (
    MaLog      INT IDENTITY(1,1) PRIMARY KEY,
    LoaiLog    INT           NOT NULL,         -- 0 = Quét thẻ, 1 = Mở/đóng điểm danh
    ThoiGian   DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    HanhDong   NVARCHAR(30)  NOT NULL,         -- quét thẻ: co_mat|di_muon|...; điểm danh: mo|dong|cai_gio
    NoiDung    NVARCHAR(300) NULL,
    MaND       NVARCHAR(20)  NULL,             -- người mở/đóng điểm danh (giảng viên / quản lý)
    Uid        NVARCHAR(32)  NULL,             -- UID thẻ đã quét
    MaTB       NVARCHAR(50)  NULL,             -- thiết bị gửi lên
    Phong      NVARCHAR(30)  NULL,
    MSSV       NVARCHAR(20)  NULL,
    MaBuoiHoc  INT           NULL,
    CONSTRAINT CK_Logs_LoaiLog CHECK (LoaiLog IN (0,1))
    -- Không đặt khóa ngoại: log giữ nguyên lịch sử kể cả khi dữ liệu gốc bị xóa
);
GO
CREATE INDEX IX_Logs_ThoiGian ON dbo.Logs (ThoiGian);   -- lọc theo ngày, xóa log cũ hơn 1 năm
GO

/* =====================================================================
   INDEX & RÀNG BUỘC DUY NHẤT
   ===================================================================== */
CREATE UNIQUE INDEX UX_SinhViens_UidThe ON dbo.SinhViens(UidThe) WHERE UidThe IS NOT NULL;
CREATE UNIQUE INDEX UX_NguoiDungs_TenDangNhap ON dbo.NguoiDungs(TenDangNhap);
CREATE UNIQUE INDEX UX_DiemDanhs_Buoi_SinhVien ON dbo.DiemDanhs(MaBuoiHoc, MSSV);  -- chặn trùng

CREATE INDEX IX_SinhViens_MaLop     ON dbo.SinhViens(MaLop);
CREATE INDEX IX_LopHocPhans_MaHP    ON dbo.LopHocPhans(MaHP);
CREATE INDEX IX_LopHocPhans_MaGV    ON dbo.LopHocPhans(MaGV);
CREATE INDEX IX_LichHocs_MaLHP      ON dbo.LichHocs(MaLHP);
CREATE INDEX IX_DangKy_MaLHP        ON dbo.DangKyHocPhans(MaLHP);
CREATE INDEX IX_BuoiHocs_MaLich     ON dbo.BuoiHocs(MaLich);
CREATE INDEX IX_DiemDanhs_MSSV      ON dbo.DiemDanhs(MSSV);
CREATE INDEX IX_DiemDanhs_MaTB      ON dbo.DiemDanhs(MaTB);
GO

-- Stored procedure cho phần thống kê / báo cáo chuyên cần.

-- Chuyên cần của MỘT sinh viên, gộp theo lớp học phần (gộp mọi lịch học của lớp đó).
-- Mỗi dòng = một lớp học phần sinh viên đã đăng ký.
-- Chỉ đếm các buổi đã có bản ghi điểm danh của sinh viên:
--   buổi đã đóng (vắng cũng có bản ghi) + buổi đang mở mà sinh viên đã chạm thẻ.
CREATE OR ALTER PROCEDURE dbo.sp_ChuyenCan_SinhVien
    @MSSV NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        lhp.MaLHP,
        hp.TenHP,
        lhp.Nhom,
        gv.HoTen                                                AS GiangVien,
        lhp.NguongVangToiDa,
        SUM(CASE WHEN dd.TrangThai = 0 THEN 1 ELSE 0 END)       AS SoCoMat,
        SUM(CASE WHEN dd.TrangThai = 1 THEN 1 ELSE 0 END)       AS SoDiMuon,
        SUM(CASE WHEN dd.TrangThai = 2 THEN 1 ELSE 0 END)       AS SoVang
    FROM DangKyHocPhans dk
        JOIN LopHocPhans lhp     ON lhp.MaLHP = dk.MaLHP
        JOIN HocPhans hp         ON hp.MaHP = lhp.MaHP
        LEFT JOIN NguoiDungs gv  ON gv.MaND = lhp.MaGV
        -- Điểm danh của sinh viên trong các buổi thuộc lớp học phần này
        LEFT JOIN (
            DiemDanhs dd
            JOIN BuoiHocs b  ON b.MaBuoiHoc = dd.MaBuoiHoc
            JOIN LichHocs l  ON l.MaLich = b.MaLich
        ) ON l.MaLHP = lhp.MaLHP AND dd.MSSV = dk.MSSV
    WHERE dk.MSSV = @MSSV
    GROUP BY lhp.MaLHP, hp.TenHP, lhp.Nhom, gv.HoTen, lhp.NguongVangToiDa
    ORDER BY hp.TenHP;
END
GO

-- Lịch sử từng buổi học của MỘT sinh viên.
-- @MaLHP = NULL → mọi lớp học phần đã đăng ký; có giá trị → chỉ lớp đó.
-- Lấy các buổi đang mở hoặc đã đóng; buổi chưa mở thì bỏ qua.
-- TrangThaiDiemDanh = NULL nghĩa là sinh viên chưa có bản ghi (buổi đang mở mà chưa chạm).
CREATE OR ALTER PROCEDURE dbo.sp_LichSuDiemDanh_SinhVien
    @MSSV  NVARCHAR(20),
    @MaLHP NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        b.MaBuoiHoc,
        b.Ngay,
        l.MaLHP,
        hp.TenHP,
        l.Thu,
        l.TietBatDau,
        l.TietKetThuc,
        tbd.GioBatDau,
        tkt.GioKetThuc,
        l.Phong,
        b.TrangThai     AS TrangThaiBuoi,
        dd.TrangThai    AS TrangThaiDiemDanh,
        dd.ThoiGianCham
    FROM DangKyHocPhans dk
        JOIN LichHocs l      ON l.MaLHP = dk.MaLHP
        JOIN BuoiHocs b      ON b.MaLich = l.MaLich
        JOIN LopHocPhans lhp ON lhp.MaLHP = l.MaLHP
        JOIN HocPhans hp     ON hp.MaHP = lhp.MaHP
        JOIN Tiets tbd       ON tbd.Tiet = l.TietBatDau
        JOIN Tiets tkt       ON tkt.Tiet = l.TietKetThuc
        LEFT JOIN DiemDanhs dd ON dd.MaBuoiHoc = b.MaBuoiHoc AND dd.MSSV = dk.MSSV
    WHERE dk.MSSV = @MSSV
      AND (@MaLHP IS NULL OR dk.MaLHP = @MaLHP)
      AND b.TrangThai IN (1, 2)          -- 1 = đang mở, 2 = đã đóng
    ORDER BY b.Ngay DESC, tbd.GioBatDau DESC;
END
GO

-- =====================================================================
-- Bước 9 — Thống kê theo lớp học phần (giảng viên / quản lý)
-- =====================================================================

-- Tổng hợp chuyên cần của từng lớp học phần (gộp mọi lịch học của lớp).
-- @MaGV = NULL  → mọi lớp (quản lý); có giá trị → chỉ lớp của giảng viên đó.
-- @MaLHP = NULL → mọi lớp; có giá trị → chỉ một lớp.
CREATE OR ALTER PROCEDURE dbo.sp_ThongKe_LopHocPhan
    @MaGV  NVARCHAR(20) = NULL,
    @MaLHP NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        lhp.MaLHP,
        hp.TenHP,
        lhp.Nhom,
        gv.HoTen AS GiangVien,
        lhp.NguongVangToiDa,

        -- Sĩ số = số sinh viên đã đăng ký lớp
        (SELECT COUNT(*) FROM DangKyHocPhans dk WHERE dk.MaLHP = lhp.MaLHP) AS SiSo,

        -- Số buổi đã đóng điểm danh
        (SELECT COUNT(*)
           FROM BuoiHocs b JOIN LichHocs l ON l.MaLich = b.MaLich
          WHERE l.MaLHP = lhp.MaLHP AND b.TrangThai = 2) AS SoBuoiDaDong,

        ISNULL(tk.SoCoMat, 0)  AS SoCoMat,
        ISNULL(tk.SoDiMuon, 0) AS SoDiMuon,
        ISNULL(tk.SoVang, 0)   AS SoVang,

        -- Số sinh viên có số buổi vắng >= ngưỡng
        (SELECT COUNT(*) FROM (
            SELECT d.MSSV
              FROM DiemDanhs d
                JOIN BuoiHocs b ON b.MaBuoiHoc = d.MaBuoiHoc
                JOIN LichHocs l ON l.MaLich = b.MaLich
             WHERE l.MaLHP = lhp.MaLHP AND d.TrangThai = 2
             GROUP BY d.MSSV
            HAVING COUNT(*) >= lhp.NguongVangToiDa
        ) AS svVuot) AS SoSinhVienVuotNguong
    FROM LopHocPhans lhp
        JOIN HocPhans hp        ON hp.MaHP = lhp.MaHP
        LEFT JOIN NguoiDungs gv ON gv.MaND = lhp.MaGV
        -- Đếm có mặt / đi muộn / vắng của cả lớp
        LEFT JOIN (
            SELECT l.MaLHP,
                   SUM(CASE WHEN d.TrangThai = 0 THEN 1 ELSE 0 END) AS SoCoMat,
                   SUM(CASE WHEN d.TrangThai = 1 THEN 1 ELSE 0 END) AS SoDiMuon,
                   SUM(CASE WHEN d.TrangThai = 2 THEN 1 ELSE 0 END) AS SoVang
              FROM DiemDanhs d
                JOIN BuoiHocs b ON b.MaBuoiHoc = d.MaBuoiHoc
                JOIN LichHocs l ON l.MaLich = b.MaLich
             GROUP BY l.MaLHP
        ) AS tk ON tk.MaLHP = lhp.MaLHP
    WHERE (@MaGV IS NULL OR lhp.MaGV = @MaGV)
      AND (@MaLHP IS NULL OR lhp.MaLHP = @MaLHP)
    ORDER BY hp.TenHP, lhp.MaLHP;
END
GO

-- Chuyên cần của từng sinh viên trong MỘT lớp học phần.
CREATE OR ALTER PROCEDURE dbo.sp_ThongKe_SinhVien_LopHocPhan
    @MaLHP NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        sv.MSSV,
        sv.HoTen,
        sv.MaLop,
        lhp.NguongVangToiDa,
        SUM(CASE WHEN dd.TrangThai = 0 THEN 1 ELSE 0 END) AS SoCoMat,
        SUM(CASE WHEN dd.TrangThai = 1 THEN 1 ELSE 0 END) AS SoDiMuon,
        SUM(CASE WHEN dd.TrangThai = 2 THEN 1 ELSE 0 END) AS SoVang
    FROM DangKyHocPhans dk
        JOIN SinhViens sv    ON sv.MSSV = dk.MSSV
        JOIN LopHocPhans lhp ON lhp.MaLHP = dk.MaLHP
        LEFT JOIN (
            DiemDanhs dd
            JOIN BuoiHocs b ON b.MaBuoiHoc = dd.MaBuoiHoc
            JOIN LichHocs l ON l.MaLich = b.MaLich
        ) ON l.MaLHP = dk.MaLHP AND dd.MSSV = dk.MSSV
    WHERE dk.MaLHP = @MaLHP
    GROUP BY sv.MSSV, sv.HoTen, sv.MaLop, lhp.NguongVangToiDa
    ORDER BY sv.MSSV;
END
GO

-- Số có mặt / đi muộn / vắng của từng buổi học trong MỘT lớp học phần (dùng vẽ biểu đồ).
-- Chỉ lấy buổi đang mở hoặc đã đóng, xếp theo thời gian tăng dần.
CREATE OR ALTER PROCEDURE dbo.sp_ThongKe_BuoiHoc_LopHocPhan
    @MaLHP NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        b.MaBuoiHoc,
        b.Ngay,
        l.Thu,
        l.TietBatDau,
        l.TietKetThuc,
        l.Phong,
        b.TrangThai AS TrangThaiBuoi,
        SUM(CASE WHEN dd.TrangThai = 0 THEN 1 ELSE 0 END) AS SoCoMat,
        SUM(CASE WHEN dd.TrangThai = 1 THEN 1 ELSE 0 END) AS SoDiMuon,
        SUM(CASE WHEN dd.TrangThai = 2 THEN 1 ELSE 0 END) AS SoVang
    FROM BuoiHocs b
        JOIN LichHocs l        ON l.MaLich = b.MaLich
        LEFT JOIN DiemDanhs dd ON dd.MaBuoiHoc = b.MaBuoiHoc
    WHERE l.MaLHP = @MaLHP
      AND b.TrangThai IN (1, 2)
    GROUP BY b.MaBuoiHoc, b.Ngay, l.Thu, l.TietBatDau, l.TietKetThuc, l.Phong, b.TrangThai
    ORDER BY b.Ngay, l.TietBatDau;
END
GO

-- Toàn bộ bản ghi điểm danh của MỘT lớp học phần (dùng xuất Excel dạng bảng SV × buổi).
CREATE OR ALTER PROCEDURE dbo.sp_DiemDanh_LopHocPhan
    @MaLHP NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        dd.MaBuoiHoc,
        dd.MSSV,
        dd.TrangThai,
        dd.ThoiGianCham
    FROM DiemDanhs dd
        JOIN BuoiHocs b ON b.MaBuoiHoc = dd.MaBuoiHoc
        JOIN LichHocs l ON l.MaLich = b.MaLich
    WHERE l.MaLHP = @MaLHP;
END
GO

/* =====================================================================
   DỮ LIỆU MẪU (theo thời khóa biểu của nhóm) - có thể xóa
   MatKhauHash là placeholder; giờ các tiết là tham khảo.
   ===================================================================== */
-- Tiết -> giờ (tham khảo, chỉnh theo lịch trường)
INSERT INTO dbo.Tiets (Tiet, GioBatDau, GioKetThuc) VALUES
    (1,'07:00','07:50'),(2,'07:50','08:40'),(3,'08:50','09:40'),(4,'09:50','10:40'),(5,'10:40','11:30'),
    (6,'13:00','13:50'),(7,'13:50','14:40'),(8,'14:50','15:40'),(9,'15:50','16:40'),(10,'16:40','17:30');

-- Lớp sinh hoạt
INSERT INTO dbo.Lops (MaLop, Nganh, Khoa) VALUES
    (N'66.CNPM', N'Công nghệ thông tin', N'K66');

-- Sinh viên
INSERT INTO dbo.SinhViens (MSSV, HoTen, MaLop, UidThe, Email) VALUES
    (N'66130419', N'Lê Tấn Danh',          N'66.CNPM', N'A1B2C3D4', N'danh.lt.66cntt@ntu.edu.vn'),
    (N'66134510', N'Nguyễn Võ Quốc Việt',  N'66.CNPM', N'11223344', N'viet.nvq.66cntt@ntu.edu.vn');

-- Tài khoản (admin & giảng viên)
INSERT INTO dbo.NguoiDungs (MaND, TenDangNhap, MatKhauHash, HoTen, VaiTro, MSSV) VALUES
    (N'AD001', N'10011001', N'PLACEHOLDER_HASH', N'Quản lý khoa',     2, NULL),
    (N'GV001', N'20061605', N'PLACEHOLDER_HASH', N'Nguyễn Huỳnh Huy', 1, NULL);

-- Thiết bị theo phòng
INSERT INTO dbo.ThietBis (MaTB, Phong) VALUES
    (N'ESP_G3103', N'G3.103'), (N'ESP_G3104', N'G3.104'), (N'ESP_G3303', N'G3.303');

-- Danh mục học phần
INSERT INTO dbo.HocPhans (MaHP, TenHP, SoTinChi) VALUES
    (N'INS360', N'Phân tích thiết kế hệ thống thông tin', 3),
    (N'SOT355', N'Phát triển ứng dụng Web', 3),
    (N'INS335', N'Thống kê máy tính', 3),
    (N'SOT344', N'Trí tuệ nhân tạo', 3),
    (N'NEC329', N'Mạng máy tính', 3);

-- Lớp học phần (mỗi học phần 1 dòng, giảng viên GV001)
INSERT INTO dbo.LopHocPhans (MaLHP, MaHP, Nhom, MaGV, NguongVangToiDa) VALUES
    (N'INS360-04', N'INS360', N'04', N'GV001', 3),
    (N'SOT355-02', N'SOT355', N'02', N'GV001', 3),
    (N'INS335-03', N'INS335', N'03', N'GV001', 3),
    (N'SOT344-01', N'SOT344', N'01', N'GV001', 3),
    (N'NEC329-05', N'NEC329', N'05', N'GV001', 3);

-- Lịch học (1 lớp có thể nhiều lịch/tuần)
INSERT INTO dbo.LichHocs (MaLHP, Thu, TietBatDau, TietKetThuc, Phong) VALUES
    (N'INS360-04', 3, 1, 3, N'G3.103'),
    (N'SOT355-02', 3, 4, 5, N'G3.103'),
    (N'SOT355-02', 6, 4, 5, N'G3.104'),
    (N'INS335-03', 6, 1, 3, N'G3.104'),
    (N'SOT344-01', 3, 7, 8, N'G3.303'),
    (N'SOT344-01', 6, 6, 7, N'G3.302'),
    (N'NEC329-05', 4, 7, 8, N'G6.104');

-- Đăng ký học phần (2 SV đăng ký vài lớp)
INSERT INTO dbo.DangKyHocPhans (MSSV, MaLHP, NgayDangKy) VALUES
    (N'66130419', N'INS360-04', '2026-09-01'),
    (N'66130419', N'SOT355-02', '2026-09-01'),
    (N'66134510', N'INS360-04', '2026-09-01'),
    (N'66134510', N'SOT355-02', '2026-09-01');

-- Một buổi đang MỞ điểm danh cho lịch Thứ 3 của INS360-04 (phòng G3.103)
INSERT INTO dbo.BuoiHocs (MaLich, Ngay, NgayMo, MocDiMuonPhut, TrangThai)
SELECT MaLich, CAST(SYSDATETIME() AS DATE), SYSDATETIME(), 10, 1
FROM dbo.LichHocs WHERE MaLHP = N'INS360-04' AND Thu = 3;
GO

PRINT N'>> Tao co so du lieu DiemDanhRFID_DB (3NF) thanh cong.';
GO