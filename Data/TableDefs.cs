namespace Website_BánNộiThất_XML.Data;

public class TableDef
{
    public string Name { get; init; } = "";
    public string PrimaryKey { get; init; } = "";
    public bool HasIdentity { get; init; } = true;
    public string[] Columns { get; init; } = Array.Empty<string>();
    public string DisplayNameColumn { get; init; } = "";
}

public static class TableDefs
{
    public static readonly Dictionary<string, TableDef> All = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DanhMuc"] = new TableDef
        {
            Name = "DanhMuc",
            PrimaryKey = "MaDanhMuc",
            DisplayNameColumn = "TenDanhMuc",
            Columns = new[] { "MaDanhMuc", "TenDanhMuc", "MoTa" }
        },
        ["SanPham"] = new TableDef
        {
            Name = "SanPham",
            PrimaryKey = "MaSanPham",
            DisplayNameColumn = "TenSanPham",
            Columns = new[] { "MaSanPham", "TenSanPham", "MaDanhMuc", "MoTa", "GiaBan", "SoLuongTon", "HinhAnh", "Model3D", "ChatLieu", "KichThuoc", "MauSac", "TrangThai" }
        },
        ["KhachHang"] = new TableDef
        {
            Name = "KhachHang",
            PrimaryKey = "MaKhachHang",
            DisplayNameColumn = "HoTen",
            Columns = new[] { "MaKhachHang", "HoTen", "SoDienThoai", "Email", "DiaChi" }
        },
        ["DonHang"] = new TableDef
        {
            Name = "DonHang",
            PrimaryKey = "MaDonHang",
            DisplayNameColumn = "MaDonHang",
            Columns = new[] { "MaDonHang", "MaKhachHang", "NgayDat", "TongTien", "TrangThai" }
        },
        ["ChiTietDonHang"] = new TableDef
        {
            Name = "ChiTietDonHang",
            PrimaryKey = "MaChiTiet",
            DisplayNameColumn = "MaChiTiet",
            Columns = new[] { "MaChiTiet", "MaDonHang", "MaSanPham", "SoLuong", "DonGia", "ThanhTien" }
        },
        ["TaiKhoan"] = new TableDef
        {
            Name = "TaiKhoan",
            PrimaryKey = "MaTaiKhoan",
            DisplayNameColumn = "TenDangNhap",
            Columns = new[] { "MaTaiKhoan", "TenDangNhap", "MatKhauHash", "VaiTro" }
        }
    };

    public static readonly string[] OrderedForExport =
    {
        "DanhMuc", "SanPham", "KhachHang", "DonHang", "ChiTietDonHang"
    };

    public static TableDef Get(string tableName) =>
        All.TryGetValue(tableName, out var def)
            ? def
            : throw new ArgumentException($"Bảng '{tableName}' không hợp lệ.");
}
