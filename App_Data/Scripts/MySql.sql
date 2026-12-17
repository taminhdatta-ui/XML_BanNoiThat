-- ============================================================================
-- NGUYÊN PHÁT FURNITURE - KỊCH BẢN KHỞI TẠO CSDL MYSQL (DÙNG CHO BÀI 9, 11)
-- Bổ sung ràng buộc (PK, FK, UNIQUE, CHECK), Trigger & Dữ liệu mẫu
-- ============================================================================

CREATE DATABASE IF NOT EXISTS `nguyenphat_furniture_xml`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `nguyenphat_furniture_xml`;

SET FOREIGN_KEY_CHECKS = 0;
DROP TRIGGER IF EXISTS `TR_ChiTietDonHang_AfterInsert`;
DROP TRIGGER IF EXISTS `TR_ChiTietDonHang_AfterDelete`;
DROP TABLE IF EXISTS `LichSuGiaSanPham`;
DROP TABLE IF EXISTS `ChiTietDonHang`;
DROP TABLE IF EXISTS `DonHang`;
DROP TABLE IF EXISTS `SanPham`;
DROP TABLE IF EXISTS `DanhMuc`;
DROP TABLE IF EXISTS `KhachHang`;
DROP TABLE IF EXISTS `TaiKhoan`;
SET FOREIGN_KEY_CHECKS = 1;

CREATE TABLE `DanhMuc` (
    `MaDanhMuc` INT NOT NULL AUTO_INCREMENT,
    `TenDanhMuc` VARCHAR(150) NOT NULL,
    `MoTa` VARCHAR(500) NULL,
    PRIMARY KEY (`MaDanhMuc`),
    UNIQUE KEY `UQ_DanhMuc_TenDanhMuc` (`TenDanhMuc`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `SanPham` (
    `MaSanPham` INT NOT NULL AUTO_INCREMENT,
    `TenSanPham` VARCHAR(200) NOT NULL,
    `MaDanhMuc` INT NOT NULL,
    `MoTa` TEXT NULL,
    `GiaBan` DECIMAL(18,0) NOT NULL,
    `SoLuongTon` INT NOT NULL DEFAULT 0,
    `HinhAnh` VARCHAR(300) NULL,
    `Model3D` VARCHAR(300) NULL,
    `ChatLieu` VARCHAR(150) NULL,
    `KichThuoc` VARCHAR(150) NULL,
    `MauSac` VARCHAR(100) NULL,
    `TrangThai` VARCHAR(50) NOT NULL DEFAULT 'Đang bán',
    PRIMARY KEY (`MaSanPham`),
    CONSTRAINT `FK_SanPham_DanhMuc` FOREIGN KEY (`MaDanhMuc`) REFERENCES `DanhMuc`(`MaDanhMuc`) ON UPDATE CASCADE,
    CONSTRAINT `CK_SanPham_GiaBan` CHECK (`GiaBan` >= 0),
    CONSTRAINT `CK_SanPham_SoLuongTon` CHECK (`SoLuongTon` >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `KhachHang` (
    `MaKhachHang` INT NOT NULL AUTO_INCREMENT,
    `HoTen` VARCHAR(150) NOT NULL,
    `SoDienThoai` VARCHAR(20) NOT NULL,
    `Email` VARCHAR(150) NULL,
    `DiaChi` VARCHAR(300) NULL,
    PRIMARY KEY (`MaKhachHang`),
    UNIQUE KEY `UQ_KhachHang_SoDienThoai` (`SoDienThoai`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `DonHang` (
    `MaDonHang` INT NOT NULL AUTO_INCREMENT,
    `MaKhachHang` INT NOT NULL,
    `NgayDat` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `TongTien` DECIMAL(18,0) NOT NULL DEFAULT 0,
    `TrangThai` VARCHAR(50) NOT NULL DEFAULT 'Chờ xác nhận',
    PRIMARY KEY (`MaDonHang`),
    CONSTRAINT `FK_DonHang_KhachHang` FOREIGN KEY (`MaKhachHang`) REFERENCES `KhachHang`(`MaKhachHang`) ON UPDATE CASCADE,
    CONSTRAINT `CK_DonHang_TongTien` CHECK (`TongTien` >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `ChiTietDonHang` (
    `MaChiTiet` INT NOT NULL AUTO_INCREMENT,
    `MaDonHang` INT NOT NULL,
    `MaSanPham` INT NOT NULL,
    `SoLuong` INT NOT NULL,
    `DonGia` DECIMAL(18,0) NOT NULL,
    `ThanhTien` DECIMAL(18,0) NOT NULL,
    PRIMARY KEY (`MaChiTiet`),
    UNIQUE KEY `UQ_ChiTiet_Don_SanPham` (`MaDonHang`, `MaSanPham`),
    CONSTRAINT `FK_ChiTietDonHang_DonHang` FOREIGN KEY (`MaDonHang`) REFERENCES `DonHang`(`MaDonHang`) ON DELETE CASCADE,
    CONSTRAINT `FK_ChiTietDonHang_SanPham` FOREIGN KEY (`MaSanPham`) REFERENCES `SanPham`(`MaSanPham`) ON UPDATE CASCADE,
    CONSTRAINT `CK_ChiTiet_SoLuong` CHECK (`SoLuong` > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `TaiKhoan` (
    `MaTaiKhoan` INT NOT NULL AUTO_INCREMENT,
    `TenDangNhap` VARCHAR(50) NOT NULL,
    `MatKhauHash` VARCHAR(256) NOT NULL,
    `VaiTro` VARCHAR(50) NOT NULL DEFAULT 'KhachHang',
    `HoTen` VARCHAR(150) NULL,
    `SoDienThoai` VARCHAR(20) NULL,
    `Email` VARCHAR(150) NULL,
    `TrangThai` VARCHAR(50) NOT NULL DEFAULT 'Hoạt động',
    PRIMARY KEY (`MaTaiKhoan`),
    UNIQUE KEY `UQ_TaiKhoan_TenDangNhap` (`TenDangNhap`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `DanhMuc` (`MaDanhMuc`, `TenDanhMuc`, `MoTa`) VALUES
(1, 'Phòng khách', 'Sofa nhung, sofa da gỗ tự nhiên, bàn trà, kệ tivi hiện đại'),
(2, 'Phòng ăn', 'Bộ bàn ăn gỗ sồi nguyên khối, ghế ăn thủ công sang trọng'),
(3, 'Phòng ngủ', 'Giường ngủ gỗ óc chó Bắc Mỹ, tủ quần áo cánh lùa, tab đầu giường'),
(4, 'Phòng làm việc', 'Bàn làm việc tối giản, ghế công thái học, kệ hồ sơ'),
(5, 'Tủ & Kệ lưu trữ', 'Tủ giày thông minh, kệ sách đa tầng khung thép gỗ'),
(6, 'Ghế thư giãn & Đọc sách', 'Ghế bành bọc vải nhung, ghế thư giãn kèm đôn gác chân'),
(7, 'Đèn & Decor nội thất', 'Đèn bàn nghệ thuật, bình hoa thủy tinh, cây xanh trang trí');

-- Dữ liệu mẫu MySQL lệch nhẹ so với SQL Server (thiếu vài dòng & khác giá 2 SP) để test Bài 11 đồng bộ 2 chiều qua XML
INSERT INTO `SanPham` (`MaSanPham`, `TenSanPham`, `MaDanhMuc`, `MoTa`, `GiaBan`, `SoLuongTon`, `HinhAnh`, `Model3D`, `ChatLieu`, `KichThuoc`, `MauSac`, `TrangThai`) VALUES
(1, 'Sofa Góc L Emerald Velvet', 1, 'Sofa chữ L nệm mousse D40 đàn hồi cao.', 17900000, 12, '/images/products/sofa-emerald.jpg', '/models/GlamVelvetSofa.glb', 'Gỗ Óc Chó & Vải Nhung', '260 x 165 x 82 cm', 'Xanh Rêu', 'Nổi bật'),
(2, 'Bàn Ăn Gỗ Sồi Nordic 6 Ghế', 2, 'Bộ bàn ăn 6 ghế gỗ sồi Nga nhập khẩu.', 14200000, 10, '/images/products/ban-an-nordic.jpg', '/models/ban-an-go-soi.glb', 'Gỗ Sồi Nga', '180 x 90 x 75 cm', 'Vàng Sồi', 'Nổi bật'),
(3, 'Giường Ngủ Gỗ Óc Chó Verona', 3, 'Giường ngủ king size gỗ óc chó Bắc Mỹ.', 24900000, 7, '/images/products/giuong-verona.jpg', '/models/giuong-ngu-go-oc-cho.glb', 'Gỗ Óc Chó', '200 x 180 x 105 cm', 'Nâu Óc Chó', 'Nổi bật'),
(4, 'Kệ Tivi Bắc Âu Oslo', 1, 'Kệ tivi 2m phong cách Bắc Âu.', 6500000, 14, '/images/products/ke-tivi-oslo.jpg', '/models/ke-tivi-bac-au.glb', 'Gỗ Sồi & MDF Lõi Xanh', '200 x 40 x 52 cm', 'Vàng Sồi', 'Mới'),
(5, 'Bàn Làm Việc Minimalist Oak', 4, 'Bàn làm việc 2 ngăn kéo giấu ray giảm chấn.', 5400000, 22, '/images/products/ban-lam-viec-oak.jpg', '/models/ban-lam-viec-minimal.glb', 'Gỗ Sồi & Thép Sơn Tĩnh Điện', '140 x 70 x 75 cm', 'Nâu Sồi', 'Mới'),
(6, 'Ghế Thư Giãn Classic Lounge', 6, 'Ghế thư giãn kèm đôn gác chân.', 11900000, 11, '/images/products/ghe-thu-gian.jpg', '/models/SheenChair.glb', 'Gỗ Óc Chó & Da Cao Cấp', '84 x 85 x 84 cm', 'Xanh Rêu', 'Nổi bật'),
(7, 'Tủ Giày Thông Minh Heritage', 5, 'Tủ giày gỗ óc chó 4 ngăn tay nắm đồng.', 4300000, 18, '/images/products/tu-giay-heritage.jpg', NULL, 'Gỗ Óc Chó & Đồng Thau', '105 x 34 x 118 cm', 'Nâu Óc Chó', 'Mới'),
(8, 'Sofa Nhung Hoàng Gia Velvet', 1, 'Sofa văng 3 chỗ nhung dệt cao cấp.', 21500000, 8, '/images/products/sofa-velvet-khronos.jpg', '/models/GlamVelvetSofa.glb', 'Vải Nhung Cao Cấp & Gỗ Sồi', '225 x 92 x 80 cm', 'Xanh Ngọc', 'Nổi bật'),
(9, 'Sofa Da Bò Khung Gỗ Sồi', 1, 'Sofa da bò thật kết hợp khung gỗ sồi.', 28900000, 5, '/images/products/sofa-da-go-khronos.jpg', '/models/SheenWoodLeatherSofa.glb', 'Gỗ Sồi & Da Bò Ý', '240 x 95 x 84 cm', 'Nâu Da Bò', 'Đang bán'),
(10, 'Ghế Bành Thư Giãn Sheen', 6, 'Ghế bành đơn phong cách Scandinavian.', 7600000, 15, '/images/products/ghe-sheen-khronos.jpg', '/models/SheenChair.glb', 'Vải Nỉ Bỉ & Gỗ Tần Bì', '78 x 82 x 86 cm', 'Xám Tro', 'Mới');

INSERT INTO `KhachHang` (`MaKhachHang`, `HoTen`, `SoDienThoai`, `Email`, `DiaChi`) VALUES
(1, 'Nguyễn Minh Khang', '0905123456', 'khang.nguyen@gmail.com', '120 Nguyễn Văn Linh, Hải Châu, Đà Nẵng'),
(2, 'Trần Thị Thảo Vy', '0914223344', 'thaovy.tran@gmail.com', '45 Lê Duẩn, Thanh Khê, Đà Nẵng'),
(3, 'Lê Hoàng Phúc', '0935889900', 'phuc.le@gmail.com', '88 Võ Nguyên Giáp, Sơn Trà, Đà Nẵng'),
(4, 'Phạm Ngọc Anh', '0987654321', 'ngocanh.pham@gmail.com', '15 Trần Phú, Hội An, Quảng Nam');

INSERT INTO `TaiKhoan` (`MaTaiKhoan`, `TenDangNhap`, `MatKhauHash`, `VaiTro`) VALUES
(1, 'admin', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', 'Admin');
