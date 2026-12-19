namespace Nhom30_QuanLyBanNoiThat.Models;

public static class RoleNames
{
    public const string QuanTri = "QuanTri";
    public const string ChuShop = "ChuShop";
    public const string NhanVienKho = "NhanVienKho";
    public const string NhanVienGiaoHang = "NhanVienGiaoHang";
    public const string KhachHang = "KhachHang";

    public static string ToDisplayName(string? role) => role switch
    {
        QuanTri => "Admin",
        ChuShop => "Nhân viên",
        NhanVienKho => "Nhân viên",
        NhanVienGiaoHang => "Nhân viên",
        KhachHang => "Khách hàng",
        _ => role ?? "Không xác định"
    };

    public static bool IsStaff(string? role) =>
        role is ChuShop or NhanVienKho or NhanVienGiaoHang;
}

public static class OrderStatusHelper
{
    public static string GetLabel(byte status) => status switch
    {
        0 => "Chờ xác nhận",
        1 => "Đã xác nhận",
        2 => "Đang chuẩn bị",
        3 => "Đang giao",
        4 => "Hoàn thành",
        5 => "Đã hủy",
        _ => "Không rõ"
    };

    public static string GetBadgeClass(byte status) => status switch
    {
        0 => "badge-soft-warning",
        1 => "badge-soft-info",
        2 => "badge-soft-primary",
        3 => "badge-soft-indigo",
        4 => "badge-soft-success",
        5 => "badge-soft-danger",
        _ => "badge-soft-secondary"
    };
}

public class VaiTro
{
    public int MaVaiTro { get; set; }
    public string TenVaiTro { get; set; } = string.Empty;
    public string? MoTa { get; set; }
}

public class NguoiDung
{
    public int MaNguoiDung { get; set; }
    public int MaVaiTro { get; set; }
    public string TenVaiTro { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MatKhau { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? DiaChi { get; set; }
    public byte TrangThai { get; set; } = 1;
    public string? GioiTinh { get; set; }
    public string? MaNhanVien { get; set; }
    public string? ChucVu { get; set; }
}

public class ThongBao
{
    public long MaThongBao { get; set; }
    public int MaNguoiDung { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string? NoiDung { get; set; }
    public DateTime NgayTao { get; set; }
}

public class DanhMuc
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public int SoSanPham { get; set; }
}

public class SanPham
{
    public int MaSanPham { get; set; }
    public int MaDanhMuc { get; set; }
    public string? TenDanhMuc { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? HinhAnhChinh { get; set; }
    public string? Model3D { get; set; }
    public decimal GiaBan { get; set; }
    public int SoLuongTon { get; set; }
    public byte TrangThai { get; set; } = 1;
    public decimal SaoTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
}

public class KhuyenMai
{
    public int MaKhuyenMai { get; set; }
    public int? MaKhachHang { get; set; }
    public string? TenKhachHang { get; set; }
    public string MaCode { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string LoaiGiam { get; set; } = "PERCENT";
    public decimal GiaTriGiam { get; set; }
    public DateTime NgayKetThuc { get; set; }
}

public class DonHang
{
    public int MaDonHang { get; set; }
    public int MaKhachHang { get; set; }
    public string? TenKhachHang { get; set; }
    public int? MaKhuyenMai { get; set; }
    public string? MaCode { get; set; }
    public int? MaNhanVienGiao { get; set; }
    public string? TenNhanVienGiao { get; set; }
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SdtNguoiNhan { get; set; } = string.Empty;
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public byte TrangThaiDon { get; set; }
    public DateTime NgayTao { get; set; }
    public List<ChiTietDonHang> ChiTiets { get; set; } = new();
}

public class ChiTietDonHang
{
    public int MaChiTietDon { get; set; }
    public int MaDonHang { get; set; }
    public int MaSanPham { get; set; }
    public string? TenSanPham { get; set; }
    public string? HinhAnhChinh { get; set; }
    public string? Model3D { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien => SoLuong * DonGia;
}

public class DanhGia
{
    public int MaDanhGia { get; set; }
    public int MaSanPham { get; set; }
    public string? TenSanPham { get; set; }
    public int MaKhachHang { get; set; }
    public string? TenKhachHang { get; set; }
    public int MaDonHang { get; set; }
    public byte SoSao { get; set; }
    public string? BinhLuan { get; set; }
    public DateTime NgayTao { get; set; }
}

public class TinNhanChatbot
{
    public long MaTinNhan { get; set; }
    public int? MaNguoiDung { get; set; }
    public string? TenNguoiDung { get; set; }
    public string NguoiGui { get; set; } = "USER";
    public string NoiDung { get; set; } = string.Empty;
    public int? MaSanPhamGoiY { get; set; }
    public string? TenSanPhamGoiY { get; set; }
    public decimal? GiaSanPhamGoiY { get; set; }
    public string? Model3DGoiY { get; set; }
    public DateTime NgayGui { get; set; }
}
