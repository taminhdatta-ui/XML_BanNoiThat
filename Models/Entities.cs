using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất_XML.Models;

// ==================== DOMAIN ENTITIES ====================

public class DanhMuc
{
    public int MaDanhMuc { get; set; }

    [Required(ErrorMessage = "Tên danh mục không được để trống")]
    [StringLength(150)]
    public string TenDanhMuc { get; set; } = "";

    [StringLength(500)]
    public string? MoTa { get; set; }

    public int SoSanPham { get; set; }
}

public class SanPham
{
    public int MaSanPham { get; set; }

    [Required(ErrorMessage = "Tên sản phẩm không được để trống")]
    [StringLength(200)]
    public string TenSanPham { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn danh mục")]
    public int MaDanhMuc { get; set; }

    public string? TenDanhMuc { get; set; }

    public string? MoTa { get; set; }

    [Required(ErrorMessage = "Giá bán không được để trống")]
    [Range(0, 1000000000, ErrorMessage = "Giá bán phải >= 0")]
    public decimal GiaBan { get; set; }

    [Required(ErrorMessage = "Số lượng tồn không được để trống")]
    [Range(0, 100000, ErrorMessage = "Số lượng tồn phải >= 0")]
    public int SoLuongTon { get; set; }

    [StringLength(300)]
    public string? HinhAnh { get; set; }

    [StringLength(300)]
    public string? Model3D { get; set; }

    [StringLength(150)]
    public string? ChatLieu { get; set; }

    [StringLength(150)]
    public string? KichThuoc { get; set; }

    [StringLength(100)]
    public string? MauSac { get; set; }

    [StringLength(50)]
    public string TrangThai { get; set; } = "Đang bán";
}

public class KhachHang
{
    public int MaKhachHang { get; set; }

    [Required(ErrorMessage = "Họ tên không được để trống")]
    [StringLength(150)]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Số điện thoại không được để trống")]
    [RegularExpression(@"^(0|\+84)[0-9]{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
    public string SoDienThoai { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? DiaChi { get; set; }

    public int SoDonHang { get; set; }
    public decimal TongChiTieu { get; set; }
}

public class DonHang
{
    public int MaDonHang { get; set; }
    public int MaKhachHang { get; set; }
    public string? TenKhachHang { get; set; }
    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }
    public DateTime NgayDat { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = "Chờ xác nhận";
    public List<ChiTietDonHang> ChiTiet { get; set; } = new();
}

public class ChiTietDonHang
{
    public int MaChiTiet { get; set; }
    public int MaDonHang { get; set; }
    public int MaSanPham { get; set; }
    public string? TenSanPham { get; set; }
    public string? HinhAnh { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}

public class TaiKhoan
{
    public int MaTaiKhoan { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string MatKhauHash { get; set; } = "";
    public string VaiTro { get; set; } = "Admin";
    public string? HoTen { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string TrangThai { get; set; } = "Hoạt động";
}

// ==================== STORE VIEWMODELS ====================

public class HomeViewModel
{
    public List<DanhMuc> DanhMucs { get; set; } = new();
    public List<SanPham> SanPhamNoiBat { get; set; } = new();
    public List<SanPham> SanPhamMoi { get; set; } = new();
    public int TongSanPham { get; set; }
    public int TongMoHinh3D { get; set; }
    public int TongDonHang { get; set; }
    public bool DbReady { get; set; } = true;
    public string? DbError { get; set; }
}

public class ProductFilterModel
{
    public string? TuKhoa { get; set; }
    public int? MaDanhMuc { get; set; }
    public decimal? GiaTu { get; set; }
    public decimal? GiaDen { get; set; }
    public string? ChatLieu { get; set; }
    public string? MauSac { get; set; }
    public bool ChiCo3D { get; set; }
    public string? SapXep { get; set; }
}

public class ProductListViewModel
{
    public ProductFilterModel Filter { get; set; } = new();
    public List<SanPham> SanPhams { get; set; } = new();
    public List<DanhMuc> DanhMucs { get; set; } = new();
    public List<string> ChatLieus { get; set; } = new();
    public List<string> MauSacs { get; set; } = new();
}

public class ProductDetailViewModel
{
    public SanPham SanPham { get; set; } = new();
    public List<SanPham> SanPhamLienQuan { get; set; } = new();
}

public class CartItem
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = "";
    public string? HinhAnh { get; set; }
    public string? ChatLieu { get; set; }
    public string? MauSac { get; set; }
    public decimal GiaBan { get; set; }
    public int SoLuong { get; set; }
    public decimal ThanhTien => GiaBan * SoLuong;
}

public class CheckoutViewModel
{
    public List<CartItem> Items { get; set; } = new();
    public decimal TongTien => Items.Sum(x => x.ThanhTien);

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^(0|\+84)[0-9]{8,10}$", ErrorMessage = "Số điện thoại phải gồm 9-11 số")]
    public string SoDienThoai { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
    public string DiaChi { get; set; } = "";
}

public class OrderHistoryViewModel
{
    public string? SoDienThoai { get; set; }
    public int? MaDonHang { get; set; }
    public List<DonHang> DonHangs { get; set; } = new();
}

// ==================== ADMIN VIEWMODELS ====================

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    public string MatKhau { get; set; } = "";
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [StringLength(150)]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập từ 3-50 ký tự")]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$", ErrorMessage = "Tên đăng nhập chỉ gồm chữ, số và _ . -")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^(0|\+84)[0-9]{8,10}$", ErrorMessage = "Số điện thoại phải gồm 9-11 số")]
    public string SoDienThoai { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? DiaChi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string MatKhau { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
    [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu xác nhận không khớp")]
    public string XacNhanMatKhau { get; set; } = "";
}

public class NhanVienFormModel
{
    public int MaTaiKhoan { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập từ 3-50 ký tự")]
    public string TenDangNhap { get; set; } = "";

    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string? MatKhau { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [StringLength(150)]
    public string HoTen { get; set; } = "";

    [StringLength(20)]
    public string? SoDienThoai { get; set; }

    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    [StringLength(150)]
    public string? Email { get; set; }

    [Required]
    public string VaiTro { get; set; } = "NhanVien";

    [Required]
    public string TrangThai { get; set; } = "Hoạt động";
}

public class RevenuePoint
{
    public string Label { get; set; } = "";
    public int SoDon { get; set; }
    public int SoLuong { get; set; }
    public decimal DoanhThu { get; set; }
}

public class AdminDashboardViewModel
{
    public int TongSanPham { get; set; }
    public int TongDanhMuc { get; set; }
    public int TongNhanVien { get; set; }
    public int TongDonHang { get; set; }
    public decimal TongDoanhThu { get; set; }
    public int DonChoXacNhan { get; set; }
    public List<TaiKhoan> DanhSachNhanVien { get; set; } = new();
    public List<DonHang> DonHangGanDay { get; set; } = new();
    public List<RevenuePoint> DoanhThuTheoNgay { get; set; } = new();
    public List<RevenuePoint> DoanhThuTheoDanhMuc { get; set; } = new();
    public List<RevenuePoint> DoanhThuTheoSanPham { get; set; } = new();
}

public class AdminRevenueReportViewModel
{
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public decimal TongDoanhThu { get; set; }
    public int TongDonHang { get; set; }
    public int DonHoanThanh { get; set; }
    public int DonDaHuy { get; set; }
    public int TongSanPhamBan { get; set; }
    public decimal GiaTriTrungBinhDon => TongDonHang > 0 ? Math.Round(TongDoanhThu / TongDonHang, 0) : 0;
    public List<RevenuePoint> DoanhThuTheoNgay { get; set; } = new();
    public List<RevenuePoint> DoanhThuTheoDanhMuc { get; set; } = new();
    public List<RevenuePoint> DoanhThuTheoSanPham { get; set; } = new();
    public List<RevenuePoint> DoanhThuTheoTrangThai { get; set; } = new();
}

// ==================== XML CENTER & CHATBOT ====================

public class XmlTreeNodeInfo
{
    public string Name { get; set; } = "";
    public string Attributes { get; set; } = "";
    public string Value { get; set; } = "";
    public int Depth { get; set; }
}

public class XmlBai1ViewModel
{
    public string FilePath { get; set; } = "";
    public string RawXml { get; set; } = "";
    public int TotalElements { get; set; }
    public int TotalAttributes { get; set; }
    public int MaxDepth { get; set; }
    public string XPathQuery { get; set; } = "//SanPham[GiaBan >= 10000000]";
    public string? XPathResultXml { get; set; }
    public int XPathMatchCount { get; set; }
    public List<XmlTreeNodeInfo> Nodes { get; set; } = new();
    public List<SanPham> Products { get; set; } = new();
    public string? SearchKeyword { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
}

public class LinqQueryResult
{
    public string Title { get; set; } = "";
    public string CodeSnippet { get; set; } = "";
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}

public class SyncDiffRow
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Action { get; set; } = ""; // ThemMoi, CapNhat, BoQua
    public string Detail { get; set; } = "";
}

public class SyncResultViewModel
{
    public string SourceDb { get; set; } = "SqlServer";
    public string TargetDb { get; set; } = "MySql";
    public string TableName { get; set; } = "SanPham";
    public string IntermediateXmlPath { get; set; } = "";
    public string IntermediateXmlPreview { get; set; } = "";
    public int AddedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
    public long ElapsedMs { get; set; }
    public bool Executed { get; set; }
    public string? Error { get; set; }
    public List<SyncDiffRow> Diffs { get; set; } = new();
    public List<string> Logs { get; set; } = new();
}

public class ChatRequest
{
    public string Message { get; set; } = "";
}

public class ChatSuggestedProduct
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = "";
    public decimal GiaBan { get; set; }
    public string? HinhAnh { get; set; }
    public string? ChatLieu { get; set; }
    public bool CoMoHinh3D { get; set; }
    public string Url { get; set; } = "";
}

public class ChatResponse
{
    public string Reply { get; set; } = "";
    public string Mode { get; set; } = "Database"; // AI hoặc Database fallback
    public List<ChatSuggestedProduct> Products { get; set; } = new();
}
