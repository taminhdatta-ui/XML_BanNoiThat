-- ============================================================================
-- NGUYÊN PHÁT FURNITURE - KỊCH BẢN KHỞI TẠO CSDL SQL SERVER
-- Bổ sung: Ràng buộc (PK, FK, UNIQUE, CHECK, DEFAULT), Triggers & Dữ liệu mẫu phong phú
-- Có thể chạy lại nhiều lần an toàn trong SSMS hoặc sqlcmd (-f 65001)
-- ============================================================================

IF DB_ID(N'NguyenPhatFurniture_XML') IS NULL
BEGIN
    CREATE DATABASE [NguyenPhatFurniture_XML];
END
GO

USE [NguyenPhatFurniture_XML];
GO

-- Xóa trigger & bảng cũ theo thứ tự phụ thuộc
IF OBJECT_ID(N'dbo.TR_ChiTietDonHang_DongBoTongTien', N'TR') IS NOT NULL DROP TRIGGER dbo.TR_ChiTietDonHang_DongBoTongTien;
IF OBJECT_ID(N'dbo.TR_DonHang_HuyDon_HoanKho', N'TR') IS NOT NULL DROP TRIGGER dbo.TR_DonHang_HuyDon_HoanKho;
IF OBJECT_ID(N'dbo.TR_SanPham_LichSuGia', N'TR') IS NOT NULL DROP TRIGGER dbo.TR_SanPham_LichSuGia;
GO

IF OBJECT_ID(N'dbo.LichSuGiaSanPham', N'U') IS NOT NULL DROP TABLE dbo.LichSuGiaSanPham;
IF OBJECT_ID(N'dbo.ChiTietDonHang', N'U') IS NOT NULL DROP TABLE dbo.ChiTietDonHang;
IF OBJECT_ID(N'dbo.DonHang', N'U') IS NOT NULL DROP TABLE dbo.DonHang;
IF OBJECT_ID(N'dbo.SanPham', N'U') IS NOT NULL DROP TABLE dbo.SanPham;
IF OBJECT_ID(N'dbo.DanhMuc', N'U') IS NOT NULL DROP TABLE dbo.DanhMuc;
IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NOT NULL DROP TABLE dbo.KhachHang;
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL DROP TABLE dbo.TaiKhoan;
GO

-- 1. Bảng DanhMuc
CREATE TABLE dbo.DanhMuc (
    MaDanhMuc INT IDENTITY(1,1) NOT NULL,
    TenDanhMuc NVARCHAR(150) NOT NULL,
    MoTa NVARCHAR(500) NULL,
    CONSTRAINT PK_DanhMuc PRIMARY KEY (MaDanhMuc),
    CONSTRAINT UQ_DanhMuc_TenDanhMuc UNIQUE (TenDanhMuc)
);
GO

-- 2. Bảng SanPham (đầy đủ PK, FK, CHECK, DEFAULT)
CREATE TABLE dbo.SanPham (
    MaSanPham INT IDENTITY(1,1) NOT NULL,
    TenSanPham NVARCHAR(200) NOT NULL,
    MaDanhMuc INT NOT NULL,
    MoTa NVARCHAR(MAX) NULL,
    GiaBan DECIMAL(18,0) NOT NULL,
    SoLuongTon INT NOT NULL CONSTRAINT DF_SanPham_SoLuongTon DEFAULT (0),
    HinhAnh NVARCHAR(300) NULL,
    Model3D NVARCHAR(300) NULL,
    ChatLieu NVARCHAR(150) NULL,
    KichThuoc NVARCHAR(150) NULL,
    MauSac NVARCHAR(100) NULL,
    TrangThai NVARCHAR(50) NOT NULL CONSTRAINT DF_SanPham_TrangThai DEFAULT (N'Đang bán'),
    CONSTRAINT PK_SanPham PRIMARY KEY (MaSanPham),
    CONSTRAINT FK_SanPham_DanhMuc FOREIGN KEY (MaDanhMuc)
        REFERENCES dbo.DanhMuc(MaDanhMuc) ON UPDATE CASCADE,
    CONSTRAINT CK_SanPham_GiaBan CHECK (GiaBan >= 0),
    CONSTRAINT CK_SanPham_SoLuongTon CHECK (SoLuongTon >= 0),
    CONSTRAINT CK_SanPham_TrangThai CHECK (TrangThai IN (N'Đang bán', N'Nổi bật', N'Mới', N'Hết hàng', N'Ngừng bán'))
);
GO

-- 3. Bảng KhachHang (SĐT duy nhất)
CREATE TABLE dbo.KhachHang (
    MaKhachHang INT IDENTITY(1,1) NOT NULL,
    HoTen NVARCHAR(150) NOT NULL,
    SoDienThoai VARCHAR(20) NOT NULL,
    Email NVARCHAR(150) NULL,
    DiaChi NVARCHAR(300) NULL,
    CONSTRAINT PK_KhachHang PRIMARY KEY (MaKhachHang),
    CONSTRAINT UQ_KhachHang_SoDienThoai UNIQUE (SoDienThoai),
    CONSTRAINT CK_KhachHang_SDT CHECK (LEN(SoDienThoai) >= 9)
);
GO

-- 4. Bảng DonHang
CREATE TABLE dbo.DonHang (
    MaDonHang INT IDENTITY(1,1) NOT NULL,
    MaKhachHang INT NOT NULL,
    NgayDat DATETIME NOT NULL CONSTRAINT DF_DonHang_NgayDat DEFAULT (GETDATE()),
    TongTien DECIMAL(18,0) NOT NULL CONSTRAINT DF_DonHang_TongTien DEFAULT (0),
    TrangThai NVARCHAR(50) NOT NULL CONSTRAINT DF_DonHang_TrangThai DEFAULT (N'Chờ xác nhận'),
    CONSTRAINT PK_DonHang PRIMARY KEY (MaDonHang),
    CONSTRAINT FK_DonHang_KhachHang FOREIGN KEY (MaKhachHang)
        REFERENCES dbo.KhachHang(MaKhachHang) ON UPDATE CASCADE,
    CONSTRAINT CK_DonHang_TongTien CHECK (TongTien >= 0),
    CONSTRAINT CK_DonHang_TrangThai CHECK (TrangThai IN (N'Chờ xác nhận', N'Đang giao', N'Hoàn thành', N'Đã hủy'))
);
GO

-- 5. Bảng ChiTietDonHang
CREATE TABLE dbo.ChiTietDonHang (
    MaChiTiet INT IDENTITY(1,1) NOT NULL,
    MaDonHang INT NOT NULL,
    MaSanPham INT NOT NULL,
    SoLuong INT NOT NULL,
    DonGia DECIMAL(18,0) NOT NULL,
    ThanhTien DECIMAL(18,0) NOT NULL,
    CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaChiTiet),
    CONSTRAINT FK_ChiTietDonHang_DonHang FOREIGN KEY (MaDonHang)
        REFERENCES dbo.DonHang(MaDonHang) ON DELETE CASCADE,
    CONSTRAINT FK_ChiTietDonHang_SanPham FOREIGN KEY (MaSanPham)
        REFERENCES dbo.SanPham(MaSanPham) ON UPDATE CASCADE,
    CONSTRAINT UQ_ChiTiet_Don_SanPham UNIQUE (MaDonHang, MaSanPham),
    CONSTRAINT CK_ChiTiet_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT CK_ChiTiet_DonGia CHECK (DonGia >= 0),
    CONSTRAINT CK_ChiTiet_ThanhTien CHECK (ThanhTien >= 0)
);
GO

-- 6. Bảng TaiKhoan
CREATE TABLE dbo.TaiKhoan (
    MaTaiKhoan INT IDENTITY(1,1) NOT NULL,
    TenDangNhap VARCHAR(50) NOT NULL,
    MatKhauHash VARCHAR(256) NOT NULL,
    VaiTro NVARCHAR(50) NOT NULL CONSTRAINT DF_TaiKhoan_VaiTro DEFAULT (N'KhachHang'),
    HoTen NVARCHAR(150) NULL,
    SoDienThoai VARCHAR(20) NULL,
    Email NVARCHAR(150) NULL,
    TrangThai NVARCHAR(50) NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT (N'Hoạt động'),
    CONSTRAINT PK_TaiKhoan PRIMARY KEY (MaTaiKhoan),
    CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE (TenDangNhap),
    CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN (N'Admin', N'NhanVien', N'KhachHang'))
);
GO

-- 7. Bảng LichSuGiaSanPham (phục vụ Trigger ghi nhật ký thay đổi giá)
CREATE TABLE dbo.LichSuGiaSanPham (
    MaLog INT IDENTITY(1,1) PRIMARY KEY,
    MaSanPham INT NOT NULL,
    GiaCu DECIMAL(18,0) NOT NULL,
    GiaMoi DECIMAL(18,0) NOT NULL,
    NgayThayDoi DATETIME NOT NULL DEFAULT (GETDATE()),
    CONSTRAINT FK_LichSuGia_SanPham FOREIGN KEY (MaSanPham)
        REFERENCES dbo.SanPham(MaSanPham) ON DELETE CASCADE
);
GO

-- ============================================================================
-- TRIGGERS NGHIỆP VỤ
-- ============================================================================

-- Trigger 1: Tự động cập nhật DonHang.TongTien khi thêm/sửa/xóa ChiTietDonHang
CREATE TRIGGER dbo.TR_ChiTietDonHang_DongBoTongTien
ON dbo.ChiTietDonHang
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    ;WITH AffectedOrders AS (
        SELECT MaDonHang FROM inserted
        UNION
        SELECT MaDonHang FROM deleted
    )
    UPDATE dh
    SET TongTien = ISNULL((
        SELECT SUM(ct.ThanhTien)
        FROM dbo.ChiTietDonHang ct
        WHERE ct.MaDonHang = dh.MaDonHang
    ), 0)
    FROM dbo.DonHang dh
    INNER JOIN AffectedOrders ao ON ao.MaDonHang = dh.MaDonHang;
END;
GO

-- Trigger 2: Khi cập nhật trạng thái đơn sang 'Đã hủy', tự động hoàn tồn kho cho sản phẩm
CREATE TRIGGER dbo.TR_DonHang_HuyDon_HoanKho
ON dbo.DonHang
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(TrangThai)
    BEGIN
        UPDATE sp
        SET sp.SoLuongTon = sp.SoLuongTon + ct.SoLuong
        FROM dbo.SanPham sp
        INNER JOIN dbo.ChiTietDonHang ct ON ct.MaSanPham = sp.MaSanPham
        INNER JOIN inserted i ON i.MaDonHang = ct.MaDonHang
        INNER JOIN deleted d ON d.MaDonHang = i.MaDonHang
        WHERE i.TrangThai = N'Đã hủy' AND d.TrangThai <> N'Đã hủy';
    END
END;
GO

-- Trigger 3: Ghi nhận lịch sử mỗi khi giá bán sản phẩm thay đổi
CREATE TRIGGER dbo.TR_SanPham_LichSuGia
ON dbo.SanPham
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(GiaBan)
    BEGIN
        INSERT INTO dbo.LichSuGiaSanPham (MaSanPham, GiaCu, GiaMoi)
        SELECT i.MaSanPham, d.GiaBan, i.GiaBan
        FROM inserted i
        INNER JOIN deleted d ON d.MaSanPham = i.MaSanPham
        WHERE i.GiaBan <> d.GiaBan;
    END
END;
GO

-- ============================================================================
-- DỮ LIỆU MẪU PHONG PHÚ (7 Danh mục, 16 Sản phẩm có ảnh thật & mô hình 3D thật,
-- 14 Khách hàng, 16 Đơn hàng, 30 Chi tiết đơn hàng)
-- ============================================================================

SET IDENTITY_INSERT dbo.DanhMuc ON;
INSERT INTO dbo.DanhMuc (MaDanhMuc, TenDanhMuc, MoTa) VALUES
(1, N'Phòng khách', N'Sofa nhung, sofa da gỗ tự nhiên, bàn trà, kệ tivi hiện đại'),
(2, N'Phòng ăn', N'Bộ bàn ăn gỗ sồi nguyên khối, ghế ăn thủ công sang trọng'),
(3, N'Phòng ngủ', N'Giường ngủ gỗ óc chó Bắc Mỹ, tủ quần áo cánh lùa, tab đầu giường'),
(4, N'Phòng làm việc', N'Bàn làm việc tối giản, ghế công thái học, kệ hồ sơ'),
(5, N'Tủ & Kệ lưu trữ', N'Tủ giày thông minh, kệ sách đa tầng khung thép gỗ'),
(6, N'Ghế thư giãn & Đọc sách', N'Ghế bành bọc vải nhung, ghế thư giãn kèm đôn gác chân'),
(7, N'Đèn & Decor nội thất', N'Đèn bàn nghệ thuật, bình hoa thủy tinh, cây xanh trang trí');
SET IDENTITY_INSERT dbo.DanhMuc OFF;
GO

SET IDENTITY_INSERT dbo.SanPham ON;
INSERT INTO dbo.SanPham (MaSanPham, TenSanPham, MaDanhMuc, MoTa, GiaBan, SoLuongTon, HinhAnh, Model3D, ChatLieu, KichThuoc, MauSac, TrangThai) VALUES
(1,  N'Sofa Góc L Emerald Velvet',        1, N'Sofa chữ L nệm mousse D40 đàn hồi cao, bọc vải nhung xanh rêu sang trọng, chân gỗ óc chó tự nhiên.', 18500000, 14, N'/images/products/sofa-emerald.jpg',       N'/models/GlamVelvetSofa.glb',          N'Gỗ Óc Chó & Vải Nhung',       N'260 x 165 x 82 cm', N'Xanh Rêu',      N'Nổi bật'),
(2,  N'Bàn Ăn Gỗ Sồi Nordic 6 Ghế',      2, N'Bộ bàn ăn 6 ghế chế tác từ gỗ sồi Nga nhập khẩu, xử lý chống mối mọt, giữ trọn vân gỗ ấm áp.',        14200000, 10, N'/images/products/ban-an-nordic.jpg',      N'/models/ban-an-go-soi.glb',           N'Gỗ Sồi Nga',                  N'180 x 90 x 75 cm',  N'Vàng Sồi',      N'Nổi bật'),
(3,  N'Giường Ngủ Gỗ Óc Chó Verona',     3, N'Giường ngủ king size gỗ óc chó Bắc Mỹ kết hợp tựa đầu bọc nệm êm ái, kết cấu mộng gỗ chắc chắn.',       24900000,  7, N'/images/products/giuong-verona.jpg',      N'/models/giuong-ngu-go-oc-cho.glb',    N'Gỗ Óc Chó',                   N'200 x 180 x 105 cm',N'Nâu Óc Chó',    N'Nổi bật'),
(4,  N'Kệ Tivi Bắc Âu Oslo',             1, N'Kệ tivi 2m với 2 hộc tủ đóng mở giảm chấn và 2 ngăn mở tiện dụng cho phòng khách hiện đại.',            6800000, 16, N'/images/products/ke-tivi-oslo.jpg',       N'/models/ke-tivi-bac-au.glb',          N'Gỗ Sồi & MDF Lõi Xanh',       N'200 x 40 x 52 cm',  N'Vàng Sồi',      N'Mới'),
(5,  N'Bàn Làm Việc Minimalist Oak',     4, N'Bàn làm việc 2 ngăn kéo giấu ray giảm chấn, mặt bàn rộng cho 2 màn hình, chân thép sơn tĩnh điện.',      5400000, 22, N'/images/products/ban-lam-viec-oak.jpg',   N'/models/ban-lam-viec-minimal.glb',    N'Gỗ Sồi & Thép Sơn Tĩnh Điện', N'140 x 70 x 75 cm',  N'Nâu Sồi',       N'Mới'),
(6,  N'Ghế Thư Giãn Classic Lounge',     6, N'Ghế thư giãn kèm đôn gác chân, vỏ gỗ óc chó uốn cong ép nhiệt kết hợp da bò tổng hợp cao cấp.',        11900000, 11, N'/images/products/ghe-thu-gian.jpg',       N'/models/SheenChair.glb',              N'Gỗ Óc Chó & Da Cao Cấp',      N'84 x 85 x 84 cm',   N'Xanh Rêu',      N'Nổi bật'),
(7,  N'Tủ Giày Thông Minh Heritage',     5, N'Tủ giày gỗ óc chó 4 ngăn tay nắm đồng xước, tối ưu không gian lối vào căn hộ.',                       4300000, 18, N'/images/products/tu-giay-heritage.jpg',   NULL,                                   N'Gỗ Óc Chó & Đồng Thau',       N'105 x 34 x 118 cm', N'Nâu Óc Chó',    N'Mới'),
(8,  N'Sofa Nhung Hoàng Gia Velvet',     1, N'Sofa văng 3 chỗ đường nét uốn lượn mềm mại, chất liệu nhung dệt cao cấp bắt sáng tự nhiên.',           21500000,  8, N'/images/products/sofa-velvet-khronos.jpg',N'/models/GlamVelvetSofa.glb',          N'Vải Nhung Cao Cấp & Gỗ Sồi',  N'225 x 92 x 80 cm',  N'Xanh Ngọc',     N'Nổi bật'),
(9,  N'Sofa Da Bò Khung Gỗ Sồi',         1, N'Sofa da bò thật kết hợp khung gỗ sồi chạm khắc tinh xảo, phù hợp biệt thự và phòng khách rộng.',        28900000,  5, N'/images/products/sofa-da-go-khronos.jpg', N'/models/SheenWoodLeatherSofa.glb',    N'Gỗ Sồi & Da Bò Ý',            N'240 x 95 x 84 cm',  N'Nâu Da Bò',     N'Đang bán'),
(10, N'Ghế Bành Thư Giãn Sheen',         6, N'Ghế bành đơn phong cách Scandinavian, vải dệt mềm thoáng khí, tựa lưng ôm trọn cột sống.',              7600000, 15, N'/images/products/ghe-sheen-khronos.jpg',  N'/models/SheenChair.glb',              N'Vải Nỉ Bỉ & Gỗ Tần Bì',       N'78 x 82 x 86 cm',   N'Xám Tro',       N'Mới'),
(11, N'Ghế Armchair Cổ Điển Damask',     6, N'Ghế armchair họa tiết cổ điển sang trọng, khung gỗ tự nhiên chạm trổ thủ công.',                         9400000,  9, N'/images/products/ghe-damask-khronos.jpg', N'/models/ChairDamaskPurplegold.glb',   N'Gỗ Dẻ Gai & Gấm Damask',      N'74 x 78 x 96 cm',   N'Tím Ánh Kim',   N'Đang bán'),
(12, N'Đèn Bàn Nghệ Thuật Iridescence',  7, N'Đèn bàn trang trí chao thủy tinh ánh sắc kết hợp chân đồng tạo điểm nhấn ấm áp cho phòng ngủ.',        2950000, 24, N'/images/products/den-ban-khronos.jpg',    N'/models/IridescenceLamp.glb',         N'Thủy Tinh & Đồng Thau',       N'32 x 32 x 52 cm',   N'Ánh Đồng',      N'Mới'),
(13, N'Bình Hoa Thủy Tinh Pha Lê Decor', 7, N'Bình hoa thủy tinh trong suốt kèm cụm hoa trang trí đặt bàn ăn hoặc kệ console.',                     1650000, 30, N'/images/products/binh-hoa-khronos.jpg',   N'/models/GlassVaseFlowers.glb',        N'Thủy Tinh Pha Lê',            N'22 x 22 x 38 cm',   N'Trong Suốt',    N'Đang bán'),
(14, N'Cây Trang Trí Nội Thất Ceramic',  7, N'Chậu cây xanh trang trí phong thủy cho phòng khách và góc làm việc thêm sức sống.',                    1850000, 20, N'/images/products/cay-canh-khronos.jpg',   N'/models/DiffuseTransmissionPlant.glb',N'Gốm Sứ & Lá Nhựa Cao Cấp',    N'35 x 35 x 72 cm',   N'Xanh Lá',       N'Đang bán'),
(15, N'Tủ Quần Áo Cánh Lùa Bamboo',      3, N'Tủ quần áo 2 cánh lùa tiết kiệm diện tích, kết hợp nan mây đan thoáng khí và thanh treo nhôm.',       16500000,  6, N'/images/products/tu-quan-ao-bamboo.svg', N'/models/tu-quan-ao-canh-lua.glb',     N'Gỗ Tần Bì & Mây Tự Nhiên',    N'180 x 60 x 210 cm', N'Nâu Sáng',      N'Đang bán'),
(16, N'Kệ Sách Đứng 5 Tầng Forest',      5, N'Kệ sách 5 tầng khung thép sơn tĩnh điện xanh rêu kết hợp đợt gỗ cao su ghép thanh.',                   3200000, 25, N'/images/products/ke-sach-forest.svg',     NULL,                                   N'Gỗ Cao Su & Thép',            N'80 x 30 x 175 cm',  N'Xanh Rêu',      N'Đang bán');
SET IDENTITY_INSERT dbo.SanPham OFF;
GO

SET IDENTITY_INSERT dbo.KhachHang ON;
INSERT INTO dbo.KhachHang (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi) VALUES
(1,  N'Nguyễn Minh Khang',  '0905123456', N'khang.nguyen@gmail.com',  N'120 Nguyễn Văn Linh, Hải Châu, Đà Nẵng'),
(2,  N'Trần Thị Thảo Vy',   '0914223344', N'thaovy.tran@gmail.com',   N'45 Lê Duẩn, Thanh Khê, Đà Nẵng'),
(3,  N'Lê Hoàng Phúc',      '0935889900', N'phuc.le@gmail.com',       N'88 Võ Nguyên Giáp, Sơn Trà, Đà Nẵng'),
(4,  N'Phạm Ngọc Anh',      '0987654321', N'ngocanh.pham@gmail.com',  N'15 Trần Phú, Hội An, Quảng Nam'),
(5,  N'Võ Quốc Bảo',        '0906778899', N'bao.vo@gmail.com',        N'210 Điện Biên Phủ, Thanh Khê, Đà Nẵng'),
(6,  N'Đặng Thu Hà',        '0978112233', N'ha.dang@gmail.com',       N'32 Phan Châu Trinh, Hải Châu, Đà Nẵng'),
(7,  N'Huỳnh Tấn Phát',     '0918445566', N'phat.huynh@gmail.com',    N'74 Ngô Quyền, Sơn Trà, Đà Nẵng'),
(8,  N'Bùi Khánh Linh',     '0932556677', N'linh.bui@gmail.com',      N'19 Quang Trung, Hải Châu, Đà Nẵng'),
(9,  N'Trương Gia Huy',     '0909334455', N'huy.truong@gmail.com',    N'102 Hùng Vương, Hải Châu, Đà Nẵng'),
(10, N'Ngô Bảo Trâm',       '0912667788', N'tram.ngo@gmail.com',      N'56 Nguyễn Hữu Thọ, Cẩm Lệ, Đà Nẵng'),
(11, N'Đoàn Đức Thịnh',     '0945778811', N'thinh.doan@gmail.com',    N'18 Lý Thường Kiệt, Hải Châu, Đà Nẵng'),
(12, N'Lý Thanh Nhã',       '0968990011', N'nha.ly@gmail.com',        N'90 Hoàng Diệu, Hải Châu, Đà Nẵng'),
(13, N'Hoàng Anh Tuấn',     '0938114477', N'tuan.hoang@gmail.com',    N'145 Tôn Đức Thắng, Liên Chiểu, Đà Nẵng'),
(14, N'Phan Mỹ Duyên',      '0977225588', N'duyen.phan@gmail.com',    N'27 Núi Thành, Hải Châu, Đà Nẵng');
SET IDENTITY_INSERT dbo.KhachHang OFF;
GO

SET IDENTITY_INSERT dbo.DonHang ON;
INSERT INTO dbo.DonHang (MaDonHang, MaKhachHang, NgayDat, TongTien, TrangThai) VALUES
(1,  1,  DATEADD(DAY, -24, GETDATE()), 0, N'Hoàn thành'),
(2,  2,  DATEADD(DAY, -22, GETDATE()), 0, N'Hoàn thành'),
(3,  3,  DATEADD(DAY, -20, GETDATE()), 0, N'Hoàn thành'),
(4,  4,  DATEADD(DAY, -18, GETDATE()), 0, N'Hoàn thành'),
(5,  5,  DATEADD(DAY, -16, GETDATE()), 0, N'Đã hủy'),
(6,  6,  DATEADD(DAY, -14, GETDATE()), 0, N'Hoàn thành'),
(7,  7,  DATEADD(DAY, -12, GETDATE()), 0, N'Hoàn thành'),
(8,  8,  DATEADD(DAY, -10, GETDATE()), 0, N'Hoàn thành'),
(9,  9,  DATEADD(DAY, -8,  GETDATE()), 0, N'Hoàn thành'),
(10, 10, DATEADD(DAY, -6,  GETDATE()), 0, N'Hoàn thành'),
(11, 11, DATEADD(DAY, -5,  GETDATE()), 0, N'Đang giao'),
(12, 12, DATEADD(DAY, -4,  GETDATE()), 0, N'Đang giao'),
(13, 13, DATEADD(DAY, -3,  GETDATE()), 0, N'Đang giao'),
(14, 14, DATEADD(DAY, -2,  GETDATE()), 0, N'Chờ xác nhận'),
(15, 1,  DATEADD(DAY, -1,  GETDATE()), 0, N'Chờ xác nhận'),
(16, 3,  GETDATE(),                    0, N'Hoàn thành');
SET IDENTITY_INSERT dbo.DonHang OFF;
GO

-- Trigger TR_ChiTietDonHang_DongBoTongTien sẽ tự động tính TongTien cho cả 16 đơn hàng!
SET IDENTITY_INSERT dbo.ChiTietDonHang ON;
INSERT INTO dbo.ChiTietDonHang (MaChiTiet, MaDonHang, MaSanPham, SoLuong, DonGia, ThanhTien) VALUES
(1,  1,  1,  1, 18500000, 18500000),
(2,  1,  12, 2,  2950000,  5900000),
(3,  2,  2,  1, 14200000, 14200000),
(4,  2,  13, 2,  1650000,  3300000),
(5,  3,  3,  1, 24900000, 24900000),
(6,  4,  4,  1,  6800000,  6800000),
(7,  4,  6,  1, 11900000, 11900000),
(8,  5,  15, 1, 16500000, 16500000),
(9,  6,  5,  1,  5400000,  5400000),
(10, 6,  7,  1,  4300000,  4300000),
(11, 7,  8,  1, 21500000, 21500000),
(12, 7,  14, 2,  1850000,  3700000),
(13, 8,  9,  1, 28900000, 28900000),
(14, 9,  10, 2,  7600000, 15200000),
(15, 9,  12, 1,  2950000,  2950000),
(16, 10, 11, 1,  9400000,  9400000),
(17, 10, 16, 2,  3200000,  6400000),
(18, 11, 1,  1, 18500000, 18500000),
(19, 11, 13, 1,  1650000,  1650000),
(20, 12, 3,  1, 24900000, 24900000),
(21, 12, 12, 1,  2950000,  2950000),
(22, 13, 2,  1, 14200000, 14200000),
(23, 13, 4,  1,  6800000,  6800000),
(24, 14, 6,  1, 11900000, 11900000),
(25, 14, 14, 1,  1850000,  1850000),
(26, 15, 5,  2,  5400000, 10800000),
(27, 15, 16, 1,  3200000,  3200000),
(28, 16, 8,  1, 21500000, 21500000),
(29, 16, 10, 1,  7600000,  7600000),
(30, 16, 13, 1,  1650000,  1650000);
SET IDENTITY_INSERT dbo.ChiTietDonHang OFF;
GO

-- Tài khoản mặc định: admin / admin123 ; nhanvien / nv123
SET IDENTITY_INSERT dbo.TaiKhoan ON;
INSERT INTO dbo.TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhauHash, VaiTro, HoTen, SoDienThoai, Email, TrangThai) VALUES
(1, 'admin', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', N'Admin', N'Quản trị viên Hệ thống', '0905688999', 'admin@nguyenphat.vn', N'Hoạt động'),
(2, 'nhanvien', '70ae1c421727d20eb63385ae5763f2d798dc4c0bd66663bdf0f13e7512f5767f', N'NhanVien', N'Nguyễn Văn An', '0905112233', 'nhanvien@nguyenphat.vn', N'Hoạt động');
SET IDENTITY_INSERT dbo.TaiKhoan OFF;
GO
