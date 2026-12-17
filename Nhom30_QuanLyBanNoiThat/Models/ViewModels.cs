using System.ComponentModel.DataAnnotations;

namespace Nhom30_QuanLyBanNoiThat.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    public string MatKhau { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(4, ErrorMessage = "Mật khẩu tối thiểu 4 ký tự.")]
    [DataType(DataType.Password)]
    public string MatKhau { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "Số điện thoại 9-15 ký tự số.")]
    public string SoDienThoai { get; set; } = string.Empty;

    [StringLength(300)]
    public string? DiaChi { get; set; }

    public string? GioiTinh { get; set; } = "O";
}

public class HomeViewModel
{
    public List<DanhMuc> DanhMucs { get; set; } = new();
    public List<SanPham> SanPhams { get; set; } = new();
    public List<KhuyenMai> KhuyenMais { get; set; } = new();
    public int? SelectedDanhMuc { get; set; }
    public string? SearchKeyword { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Sort { get; set; }
    public int CartCount { get; set; }
}

public class ProductDetailPageViewModel
{
    public SanPham SanPham { get; set; } = new();
    public List<DanhGia> DanhGias { get; set; } = new();
    public List<SanPham> SanPhamTuongTu { get; set; } = new();
}

public class DashboardViewModel
{
    public NguoiDung CurrentUser { get; set; } = new();
    public List<ThongBao> ThongBaos { get; set; } = new();
    public List<DonHang> DonHangGanDay { get; set; } = new();
    public List<SanPham> SanPhamSapHet { get; set; } = new();
    public List<KhuyenMai> VoucherCuaToi { get; set; } = new();
    public List<DanhMuc> DanhMucs { get; set; } = new();
    public List<SanPham> SanPhams { get; set; } = new();

    public int TongSanPham { get; set; }
    public int TongDanhMuc { get; set; }
    public int TongDonHang { get; set; }
    public int DonChoXuLy { get; set; }
    public int TongNguoiDung { get; set; }
    public int TongDanhGia { get; set; }
    public decimal DoanhThuHoanThanh { get; set; }
}

public class CartItemViewModel
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string? HinhAnhChinh { get; set; }
    public decimal GiaBan { get; set; }
    public int SoLuong { get; set; }
    public int SoLuongTon { get; set; }
    public decimal ThanhTien => GiaBan * SoLuong;
}

public class CheckoutViewModel
{
    public List<CartItemViewModel> Items { get; set; } = new();
    public List<KhuyenMai> AvailableVouchers { get; set; } = new();

    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    public string TenNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    public string SdtNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
    public string DiaChiGiaoHang { get; set; } = string.Empty;

    public string? MaCode { get; set; }
    public string? GeneratedItemsXml { get; set; }
}

public class UserFormViewModel
{
    public int MaNguoiDung { get; set; }

    [Required(ErrorMessage = "Chọn vai trò.")]
    public int MaVaiTro { get; set; }

    [Required(ErrorMessage = "Nhập email.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? MatKhau { get; set; }

    [Required(ErrorMessage = "Nhập họ tên.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "SĐT phải từ 9-15 chữ số.")]
    public string SoDienThoai { get; set; } = string.Empty;

    public string? DiaChi { get; set; }
    public byte TrangThai { get; set; } = 1;
    public string? MaNhanVien { get; set; }
    public string? ChucVu { get; set; }
    public string? GioiTinh { get; set; }
}

public class OrderDetailViewModel
{
    public DonHang DonHang { get; set; } = new();
    public List<NguoiDung> Shippers { get; set; } = new();
    public List<DanhGia> ExistingReviews { get; set; } = new();
    public string? OrderXmlPreview { get; set; }
}

public class XmlCenterViewModel
{
    public string SelectedTable { get; set; } = "SanPham";
    public string? ExportedXml { get; set; }
    public string? TransformedHtml { get; set; }
    public string? XPathQuery { get; set; }
    public string? XPathResultXml { get; set; }
    public string? ImportTarget { get; set; } = "SanPham";
    public string? UploadedXml { get; set; }
    public bool? ValidationPassed { get; set; }
    public List<string> ValidationMessages { get; set; } = new();
    public string? ImportStatusMessage { get; set; }
    public List<Dictionary<string, string>> ParsedPreviewRows { get; set; } = new();
}

public class SyncDiffItem
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Action { get; set; } = ""; // ThemMoi | CapNhat | BoQua
    public string Detail { get; set; } = "";
}

public class SyncResultViewModel
{
    public string TableName { get; set; } = "SanPham";
    public string Direction { get; set; } = "SqlToMySql";
    public string SourceDb { get; set; } = "SQL Server";
    public string TargetDb { get; set; } = "MySQL";
    public bool Executed { get; set; }
    public string? Error { get; set; }
    public int AddedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
    public long ElapsedMs { get; set; }
    public string? IntermediateXmlPath { get; set; }
    public string? IntermediateXmlPreview { get; set; }
    public List<string> Logs { get; set; } = new();
    public List<SyncDiffItem> Diffs { get; set; } = new();

    public string SqlServer { get; set; } = ".";
    public string SqlDatabase { get; set; } = "NguyenPhatFurniture_XML";
    public bool SqlUseWindowsAuth { get; set; } = true;
    public string SqlUser { get; set; } = "";
    public string SqlPassword { get; set; } = "";

    public string MySqlServer { get; set; } = "localhost";
    public int MySqlPort { get; set; } = 3306;
    public string MySqlDatabase { get; set; } = "nguyenphat_furniture_xml";
    public string MySqlUser { get; set; } = "root";
    public string MySqlPassword { get; set; } = "";
}
