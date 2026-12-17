using System.Data;
using System.Security.Cryptography;
using System.Text;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Data;

/// <summary>
/// Repository nghiệp vụ bán nội thất sử dụng ADO.NET thuần + parameterized queries.
/// </summary>
public class FurnitureRepository
{
    private readonly Db _db;

    public FurnitureRepository(Db db)
    {
        _db = db;
    }

    // ==================== DANH MỤC ====================

    public List<DanhMuc> GetCategories()
    {
        const string sql = @"
            SELECT d.MaDanhMuc, d.TenDanhMuc, d.MoTa, COUNT(s.MaSanPham) AS SoSanPham
            FROM DanhMuc d
            LEFT JOIN SanPham s ON s.MaDanhMuc = d.MaDanhMuc AND s.TrangThai <> N'Ngừng bán'
            GROUP BY d.MaDanhMuc, d.TenDanhMuc, d.MoTa
            ORDER BY d.MaDanhMuc";
        var dt = _db.Query(sql);
        return dt.AsEnumerable().Select(r => new DanhMuc
        {
            MaDanhMuc = Convert.ToInt32(r["MaDanhMuc"]),
            TenDanhMuc = r["TenDanhMuc"]?.ToString() ?? "",
            MoTa = r["MoTa"] == DBNull.Value ? null : r["MoTa"]?.ToString(),
            SoSanPham = Convert.ToInt32(r["SoSanPham"])
        }).ToList();
    }

    public DanhMuc? GetCategoryById(int id)
    {
        var dt = _db.Query("SELECT MaDanhMuc, TenDanhMuc, MoTa FROM DanhMuc WHERE MaDanhMuc = @id",
            new() { ["@id"] = id });
        if (dt.Rows.Count == 0) return null;
        var r = dt.Rows[0];
        return new DanhMuc
        {
            MaDanhMuc = Convert.ToInt32(r["MaDanhMuc"]),
            TenDanhMuc = r["TenDanhMuc"]?.ToString() ?? "",
            MoTa = r["MoTa"] == DBNull.Value ? null : r["MoTa"]?.ToString()
        };
    }

    public void SaveCategory(DanhMuc model)
    {
        var p = new Dictionary<string, object?>
        {
            ["@TenDanhMuc"] = model.TenDanhMuc.Trim(),
            ["@MoTa"] = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim()
        };
        if (model.MaDanhMuc == 0)
        {
            _db.Execute("INSERT INTO DanhMuc (TenDanhMuc, MoTa) VALUES (@TenDanhMuc, @MoTa)", p);
        }
        else
        {
            p["@MaDanhMuc"] = model.MaDanhMuc;
            _db.Execute("UPDATE DanhMuc SET TenDanhMuc = @TenDanhMuc, MoTa = @MoTa WHERE MaDanhMuc = @MaDanhMuc", p);
        }
    }

    public (bool ok, string? error) DeleteCategory(int id)
    {
        var cnt = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM SanPham WHERE MaDanhMuc = @id", new() { ["@id"] = id }));
        if (cnt > 0) return (false, $"Không thể xóa danh mục vì đang có {cnt} sản phẩm thuộc danh mục này.");
        _db.Execute("DELETE FROM DanhMuc WHERE MaDanhMuc = @id", new() { ["@id"] = id });
        return (true, null);
    }

    // ==================== SẢN PHẨM ====================

    public List<SanPham> GetProducts(ProductFilterModel? filter = null, bool includeInactive = false)
    {
        var sb = new StringBuilder(@"
            SELECT s.MaSanPham, s.TenSanPham, s.MaDanhMuc, d.TenDanhMuc, s.MoTa,
                   s.GiaBan, s.SoLuongTon, s.HinhAnh, s.Model3D,
                   s.ChatLieu, s.KichThuoc, s.MauSac, s.TrangThai
            FROM SanPham s
            INNER JOIN DanhMuc d ON d.MaDanhMuc = s.MaDanhMuc
            WHERE 1=1 ");
        var p = new Dictionary<string, object?>();

        if (!includeInactive)
        {
            sb.Append(" AND s.TrangThai <> N'Ngừng bán' ");
        }

        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.TuKhoa))
            {
                sb.Append(" AND (s.TenSanPham LIKE @kw OR s.MoTa LIKE @kw OR s.ChatLieu LIKE @kw OR d.TenDanhMuc LIKE @kw) ");
                p["@kw"] = "%" + filter.TuKhoa.Trim() + "%";
            }
            if (filter.MaDanhMuc.HasValue && filter.MaDanhMuc > 0)
            {
                sb.Append(" AND s.MaDanhMuc = @cat ");
                p["@cat"] = filter.MaDanhMuc.Value;
            }
            if (filter.GiaTu.HasValue)
            {
                sb.Append(" AND s.GiaBan >= @giaTu ");
                p["@giaTu"] = filter.GiaTu.Value;
            }
            if (filter.GiaDen.HasValue)
            {
                sb.Append(" AND s.GiaBan <= @giaDen ");
                p["@giaDen"] = filter.GiaDen.Value;
            }
            if (!string.IsNullOrWhiteSpace(filter.ChatLieu))
            {
                sb.Append(" AND s.ChatLieu = @chatLieu ");
                p["@chatLieu"] = filter.ChatLieu.Trim();
            }
            if (!string.IsNullOrWhiteSpace(filter.MauSac))
            {
                sb.Append(" AND s.MauSac = @mauSac ");
                p["@mauSac"] = filter.MauSac.Trim();
            }
            if (filter.ChiCo3D)
            {
                sb.Append(" AND s.Model3D IS NOT NULL AND LTRIM(RTRIM(s.Model3D)) <> '' ");
            }

            sb.Append(filter.SapXep switch
            {
                "gia-tang" => " ORDER BY s.GiaBan ASC, s.MaSanPham DESC ",
                "gia-giam" => " ORDER BY s.GiaBan DESC, s.MaSanPham DESC ",
                "ten-az" => " ORDER BY s.TenSanPham ASC ",
                _ => " ORDER BY s.MaSanPham DESC "
            });
        }
        else
        {
            sb.Append(" ORDER BY s.MaSanPham DESC ");
        }

        var dt = _db.Query(sb.ToString(), p);
        return dt.AsEnumerable().Select(MapProduct).ToList();
    }

    public SanPham? GetProductById(int id)
    {
        const string sql = @"
            SELECT s.MaSanPham, s.TenSanPham, s.MaDanhMuc, d.TenDanhMuc, s.MoTa,
                   s.GiaBan, s.SoLuongTon, s.HinhAnh, s.Model3D,
                   s.ChatLieu, s.KichThuoc, s.MauSac, s.TrangThai
            FROM SanPham s
            INNER JOIN DanhMuc d ON d.MaDanhMuc = s.MaDanhMuc
            WHERE s.MaSanPham = @id";
        var dt = _db.Query(sql, new() { ["@id"] = id });
        return dt.Rows.Count == 0 ? null : MapProduct(dt.Rows[0]);
    }

    public List<SanPham> GetRelatedProducts(int productId, int categoryId, int take = 4)
    {
        string sql = $@"
            SELECT TOP ({take}) s.MaSanPham, s.TenSanPham, s.MaDanhMuc, d.TenDanhMuc, s.MoTa,
                   s.GiaBan, s.SoLuongTon, s.HinhAnh, s.Model3D,
                   s.ChatLieu, s.KichThuoc, s.MauSac, s.TrangThai
            FROM SanPham s
            INNER JOIN DanhMuc d ON d.MaDanhMuc = s.MaDanhMuc
            WHERE s.MaSanPham <> @id AND s.TrangThai <> N'Ngừng bán'
            ORDER BY CASE WHEN s.MaDanhMuc = @cat THEN 0 ELSE 1 END, s.MaSanPham DESC";
        var dt = _db.Query(sql, new() { ["@id"] = productId, ["@cat"] = categoryId });
        return dt.AsEnumerable().Select(MapProduct).ToList();
    }

    public (List<string> materials, List<string> colors) GetDistinctAttributes()
    {
        var dtMat = _db.Query("SELECT DISTINCT ChatLieu FROM SanPham WHERE ChatLieu IS NOT NULL AND LTRIM(RTRIM(ChatLieu)) <> '' ORDER BY ChatLieu");
        var dtCol = _db.Query("SELECT DISTINCT MauSac FROM SanPham WHERE MauSac IS NOT NULL AND LTRIM(RTRIM(MauSac)) <> '' ORDER BY MauSac");
        return (
            dtMat.AsEnumerable().Select(r => r[0]?.ToString() ?? "").ToList(),
            dtCol.AsEnumerable().Select(r => r[0]?.ToString() ?? "").ToList()
        );
    }

    public int SaveProduct(SanPham m)
    {
        var p = new Dictionary<string, object?>
        {
            ["@TenSanPham"] = m.TenSanPham.Trim(),
            ["@MaDanhMuc"] = m.MaDanhMuc,
            ["@MoTa"] = string.IsNullOrWhiteSpace(m.MoTa) ? null : m.MoTa.Trim(),
            ["@GiaBan"] = m.GiaBan,
            ["@SoLuongTon"] = m.SoLuongTon,
            ["@HinhAnh"] = string.IsNullOrWhiteSpace(m.HinhAnh) ? "/images/products/sofa-emerald.svg" : m.HinhAnh.Trim(),
            ["@Model3D"] = string.IsNullOrWhiteSpace(m.Model3D) ? null : m.Model3D.Trim(),
            ["@ChatLieu"] = string.IsNullOrWhiteSpace(m.ChatLieu) ? null : m.ChatLieu.Trim(),
            ["@KichThuoc"] = string.IsNullOrWhiteSpace(m.KichThuoc) ? null : m.KichThuoc.Trim(),
            ["@MauSac"] = string.IsNullOrWhiteSpace(m.MauSac) ? null : m.MauSac.Trim(),
            ["@TrangThai"] = string.IsNullOrWhiteSpace(m.TrangThai) ? "Đang bán" : m.TrangThai.Trim()
        };

        if (m.MaSanPham == 0)
        {
            const string sql = @"
                INSERT INTO SanPham (TenSanPham, MaDanhMuc, MoTa, GiaBan, SoLuongTon, HinhAnh, Model3D, ChatLieu, KichThuoc, MauSac, TrangThai)
                OUTPUT INSERTED.MaSanPham
                VALUES (@TenSanPham, @MaDanhMuc, @MoTa, @GiaBan, @SoLuongTon, @HinhAnh, @Model3D, @ChatLieu, @KichThuoc, @MauSac, @TrangThai)";
            return Convert.ToInt32(_db.Scalar(sql, p));
        }
        else
        {
            p["@MaSanPham"] = m.MaSanPham;
            const string sql = @"
                UPDATE SanPham
                SET TenSanPham = @TenSanPham, MaDanhMuc = @MaDanhMuc, MoTa = @MoTa,
                    GiaBan = @GiaBan, SoLuongTon = @SoLuongTon, HinhAnh = @HinhAnh,
                    Model3D = @Model3D, ChatLieu = @ChatLieu, KichThuoc = @KichThuoc,
                    MauSac = @MauSac, TrangThai = @TrangThai
                WHERE MaSanPham = @MaSanPham";
            _db.Execute(sql, p);
            return m.MaSanPham;
        }
    }

    public (bool ok, string? error) DeleteProduct(int id)
    {
        var cnt = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM ChiTietDonHang WHERE MaSanPham = @id", new() { ["@id"] = id }));
        if (cnt > 0)
            return (false, $"Không thể xóa vì sản phẩm đã xuất hiện trong {cnt} chi tiết đơn hàng. Bạn có thể đổi trạng thái sang 'Ngừng bán'.");

        _db.Execute("DELETE FROM SanPham WHERE MaSanPham = @id", new() { ["@id"] = id });
        return (true, null);
    }

    // ==================== KHÁCH HÀNG & ĐẶT HÀNG ====================

    public List<KhachHang> GetCustomers(string? search = null)
    {
        var sb = new StringBuilder(@"
            SELECT k.MaKhachHang, k.HoTen, k.SoDienThoai, k.Email, k.DiaChi,
                   COUNT(d.MaDonHang) AS SoDonHang,
                   ISNULL(SUM(CASE WHEN d.TrangThai <> N'Đã hủy' THEN d.TongTien ELSE 0 END), 0) AS TongChiTieu
            FROM KhachHang k
            LEFT JOIN DonHang d ON d.MaKhachHang = k.MaKhachHang
            WHERE 1=1 ");
        var p = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            sb.Append(" AND (k.HoTen LIKE @kw OR k.SoDienThoai LIKE @kw OR k.Email LIKE @kw) ");
            p["@kw"] = "%" + search.Trim() + "%";
        }
        sb.Append(" GROUP BY k.MaKhachHang, k.HoTen, k.SoDienThoai, k.Email, k.DiaChi ORDER BY k.MaKhachHang DESC");
        var dt = _db.Query(sb.ToString(), p);
        return dt.AsEnumerable().Select(r => new KhachHang
        {
            MaKhachHang = Convert.ToInt32(r["MaKhachHang"]),
            HoTen = r["HoTen"]?.ToString() ?? "",
            SoDienThoai = r["SoDienThoai"]?.ToString() ?? "",
            Email = r["Email"] == DBNull.Value ? null : r["Email"]?.ToString(),
            DiaChi = r["DiaChi"] == DBNull.Value ? null : r["DiaChi"]?.ToString(),
            SoDonHang = Convert.ToInt32(r["SoDonHang"]),
            TongChiTieu = Convert.ToDecimal(r["TongChiTieu"])
        }).ToList();
    }

    public (bool ok, int maDonHang, string? error) PlaceOrder(CheckoutViewModel checkout)
    {
        if (checkout.Items.Count == 0)
            return (false, 0, "Giỏ hàng đang trống.");

        using var conn = _db.OpenConnection(DbKind.SqlServer);
        using var tx = conn.BeginTransaction();
        try
        {
            // 1. Kiểm tra tồn kho từng sản phẩm
            decimal total = 0;
            var verifiedItems = new List<(int maSp, string tenSp, int sl, decimal gia)>();
            foreach (var item in checkout.Items)
            {
                var dtSp = _db.QueryInTx(conn, tx,
                    "SELECT TenSanPham, GiaBan, SoLuongTon FROM SanPham WHERE MaSanPham = @id",
                    new() { ["@id"] = item.MaSanPham });
                if (dtSp.Rows.Count == 0)
                    throw new InvalidOperationException($"Sản phẩm #{item.MaSanPham} không tồn tại.");

                var r = dtSp.Rows[0];
                string tenSp = r["TenSanPham"].ToString() ?? "";
                decimal gia = Convert.ToDecimal(r["GiaBan"]);
                int ton = Convert.ToInt32(r["SoLuongTon"]);
                if (item.SoLuong <= 0)
                    throw new InvalidOperationException($"Số lượng của '{tenSp}' phải lớn hơn 0.");
                if (ton < item.SoLuong)
                    throw new InvalidOperationException($"Sản phẩm '{tenSp}' chỉ còn {ton} sản phẩm trong kho.");

                total += gia * item.SoLuong;
                verifiedItems.Add((item.MaSanPham, tenSp, item.SoLuong, gia));
            }

            // 2. Tìm hoặc tạo khách hàng theo số điện thoại
            var existingKh = _db.ScalarInTx(conn, tx,
                "SELECT TOP 1 MaKhachHang FROM KhachHang WHERE SoDienThoai = @sdt",
                new() { ["@sdt"] = checkout.SoDienThoai.Trim() });

            int maKh;
            if (existingKh != null)
            {
                maKh = Convert.ToInt32(existingKh);
                _db.ExecuteInTx(conn, tx,
                    "UPDATE KhachHang SET HoTen = @ten, Email = @mail, DiaChi = @dc WHERE MaKhachHang = @id",
                    new()
                    {
                        ["@ten"] = checkout.HoTen.Trim(),
                        ["@mail"] = string.IsNullOrWhiteSpace(checkout.Email) ? null : checkout.Email.Trim(),
                        ["@dc"] = checkout.DiaChi.Trim(),
                        ["@id"] = maKh
                    });
            }
            else
            {
                maKh = Convert.ToInt32(_db.ScalarInTx(conn, tx,
                    @"INSERT INTO KhachHang (HoTen, SoDienThoai, Email, DiaChi)
                      OUTPUT INSERTED.MaKhachHang
                      VALUES (@ten, @sdt, @mail, @dc)",
                    new()
                    {
                        ["@ten"] = checkout.HoTen.Trim(),
                        ["@sdt"] = checkout.SoDienThoai.Trim(),
                        ["@mail"] = string.IsNullOrWhiteSpace(checkout.Email) ? null : checkout.Email.Trim(),
                        ["@dc"] = checkout.DiaChi.Trim()
                    }));
            }

            // 3. Tạo đơn hàng
            int maDh = Convert.ToInt32(_db.ScalarInTx(conn, tx,
                @"INSERT INTO DonHang (MaKhachHang, NgayDat, TongTien, TrangThai)
                  OUTPUT INSERTED.MaDonHang
                  VALUES (@kh, GETDATE(), @tong, N'Chờ xác nhận')",
                new() { ["@kh"] = maKh, ["@tong"] = total }));

            // 4. Tạo chi tiết & trừ tồn kho
            foreach (var vi in verifiedItems)
            {
                _db.ExecuteInTx(conn, tx,
                    @"INSERT INTO ChiTietDonHang (MaDonHang, MaSanPham, SoLuong, DonGia, ThanhTien)
                      VALUES (@dh, @sp, @sl, @dg, @tt)",
                    new()
                    {
                        ["@dh"] = maDh,
                        ["@sp"] = vi.maSp,
                        ["@sl"] = vi.sl,
                        ["@dg"] = vi.gia,
                        ["@tt"] = vi.gia * vi.sl
                    });

                _db.ExecuteInTx(conn, tx,
                    "UPDATE SanPham SET SoLuongTon = SoLuongTon - @sl WHERE MaSanPham = @sp",
                    new() { ["@sl"] = vi.sl, ["@sp"] = vi.maSp });
            }

            tx.Commit();
            return (true, maDh, null);
        }
        catch (Exception ex)
        {
            tx.Rollback();
            return (false, 0, ex.Message);
        }
    }

    public List<DonHang> GetOrders(string? phone = null, int? orderId = null, string? status = null)
    {
        var sb = new StringBuilder(@"
            SELECT d.MaDonHang, d.MaKhachHang, k.HoTen, k.SoDienThoai, k.DiaChi,
                   d.NgayDat, d.TongTien, d.TrangThai
            FROM DonHang d
            INNER JOIN KhachHang k ON k.MaKhachHang = d.MaKhachHang
            WHERE 1=1 ");
        var p = new Dictionary<string, object?>();

        if (!string.IsNullOrWhiteSpace(phone))
        {
            sb.Append(" AND k.SoDienThoai LIKE @sdt ");
            p["@sdt"] = "%" + phone.Trim() + "%";
        }
        if (orderId.HasValue && orderId > 0)
        {
            sb.Append(" AND d.MaDonHang = @id ");
            p["@id"] = orderId.Value;
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            sb.Append(" AND d.TrangThai = @st ");
            p["@st"] = status.Trim();
        }
        sb.Append(" ORDER BY d.MaDonHang DESC");

        var dt = _db.Query(sb.ToString(), p);
        var list = dt.AsEnumerable().Select(r => new DonHang
        {
            MaDonHang = Convert.ToInt32(r["MaDonHang"]),
            MaKhachHang = Convert.ToInt32(r["MaKhachHang"]),
            TenKhachHang = r["HoTen"]?.ToString(),
            SoDienThoai = r["SoDienThoai"]?.ToString(),
            DiaChi = r["DiaChi"] == DBNull.Value ? null : r["DiaChi"]?.ToString(),
            NgayDat = Convert.ToDateTime(r["NgayDat"]),
            TongTien = Convert.ToDecimal(r["TongTien"]),
            TrangThai = r["TrangThai"]?.ToString() ?? ""
        }).ToList();

        foreach (var dh in list)
        {
            dh.ChiTiet = GetOrderDetails(dh.MaDonHang);
        }
        return list;
    }

    public DonHang? GetOrderById(int id) => GetOrders(orderId: id).FirstOrDefault();

    public List<ChiTietDonHang> GetOrderDetails(int maDonHang)
    {
        const string sql = @"
            SELECT c.MaChiTiet, c.MaDonHang, c.MaSanPham, s.TenSanPham, s.HinhAnh,
                   c.SoLuong, c.DonGia, c.ThanhTien
            FROM ChiTietDonHang c
            INNER JOIN SanPham s ON s.MaSanPham = c.MaSanPham
            WHERE c.MaDonHang = @dh
            ORDER BY c.MaChiTiet";
        var dt = _db.Query(sql, new() { ["@dh"] = maDonHang });
        return dt.AsEnumerable().Select(r => new ChiTietDonHang
        {
            MaChiTiet = Convert.ToInt32(r["MaChiTiet"]),
            MaDonHang = Convert.ToInt32(r["MaDonHang"]),
            MaSanPham = Convert.ToInt32(r["MaSanPham"]),
            TenSanPham = r["TenSanPham"]?.ToString(),
            HinhAnh = r["HinhAnh"] == DBNull.Value ? null : r["HinhAnh"]?.ToString(),
            SoLuong = Convert.ToInt32(r["SoLuong"]),
            DonGia = Convert.ToDecimal(r["DonGia"]),
            ThanhTien = Convert.ToDecimal(r["ThanhTien"])
        }).ToList();
    }

    public void UpdateOrderStatus(int maDonHang, string trangThai)
    {
        _db.Execute("UPDATE DonHang SET TrangThai = @st WHERE MaDonHang = @id",
            new() { ["@st"] = trangThai, ["@id"] = maDonHang });
    }

    // ==================== ADMIN DASHBOARD & TÀI KHOẢN ====================

    public void EnsureTaiKhoanSchema()
    {
        _db.Execute(@"
            IF COL_LENGTH('dbo.TaiKhoan', 'HoTen') IS NULL
                ALTER TABLE dbo.TaiKhoan ADD HoTen NVARCHAR(150) NULL;
            IF COL_LENGTH('dbo.TaiKhoan', 'SoDienThoai') IS NULL
                ALTER TABLE dbo.TaiKhoan ADD SoDienThoai VARCHAR(20) NULL;
            IF COL_LENGTH('dbo.TaiKhoan', 'Email') IS NULL
                ALTER TABLE dbo.TaiKhoan ADD Email NVARCHAR(150) NULL;
            IF COL_LENGTH('dbo.TaiKhoan', 'TrangThai') IS NULL
                ALTER TABLE dbo.TaiKhoan ADD TrangThai NVARCHAR(50) NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai_Auto DEFAULT (N'Hoạt động');
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_TaiKhoan_VaiTro' AND OBJECT_NAME(parent_object_id) = 'TaiKhoan')
            BEGIN
                DECLARE @def NVARCHAR(MAX) = OBJECT_DEFINITION(OBJECT_ID('dbo.CK_TaiKhoan_VaiTro'));
                IF @def NOT LIKE '%KhachHang%'
                BEGIN
                    ALTER TABLE dbo.TaiKhoan DROP CONSTRAINT CK_TaiKhoan_VaiTro;
                    ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN (N'Admin', N'NhanVien', N'KhachHang'));
                END
            END");
    }

    public TaiKhoan? Authenticate(string username, string password)
    {
        EnsureTaiKhoanSchema();
        var hash = ComputeSha256(password);
        var dt = _db.Query(
            @"SELECT MaTaiKhoan, TenDangNhap, MatKhauHash, VaiTro, HoTen, SoDienThoai, Email, TrangThai
              FROM TaiKhoan
              WHERE TenDangNhap = @u AND MatKhauHash = @h AND ISNULL(TrangThai, N'Hoạt động') <> N'Khóa'",
            new() { ["@u"] = username.Trim(), ["@h"] = hash });
        if (dt.Rows.Count == 0) return null;
        return MapAccount(dt.Rows[0]);
    }

    public (bool ok, string err) RegisterCustomer(RegisterViewModel model)
    {
        EnsureTaiKhoanSchema();
        var username = model.TenDangNhap.Trim();
        var exists = Convert.ToInt32(_db.Scalar(
            "SELECT COUNT(1) FROM TaiKhoan WHERE TenDangNhap = @u",
            new() { ["@u"] = username }));
        if (exists > 0)
            return (false, "Tên đăng nhập đã tồn tại, vui lòng chọn tên khác.");

        var hash = ComputeSha256(model.MatKhau);
        _db.Execute(@"
            INSERT INTO TaiKhoan (TenDangNhap, MatKhauHash, VaiTro, HoTen, SoDienThoai, Email, TrangThai)
            VALUES (@u, @h, N'KhachHang', @ten, @sdt, @mail, N'Hoạt động')",
            new()
            {
                ["@u"] = username,
                ["@h"] = hash,
                ["@ten"] = model.HoTen.Trim(),
                ["@sdt"] = model.SoDienThoai.Trim(),
                ["@mail"] = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim()
            });

        // Đồng bộ vào bảng KhachHang nếu chưa có SĐT này
        var sdt = model.SoDienThoai.Trim();
        var khObj = _db.Scalar("SELECT TOP 1 MaKhachHang FROM KhachHang WHERE SoDienThoai = @sdt", new() { ["@sdt"] = sdt });
        if (khObj == null || khObj == DBNull.Value)
        {
            _db.Execute(@"
                INSERT INTO KhachHang (HoTen, SoDienThoai, Email, DiaChi)
                VALUES (@ten, @sdt, @mail, @dc)",
                new()
                {
                    ["@ten"] = model.HoTen.Trim(),
                    ["@sdt"] = sdt,
                    ["@mail"] = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                    ["@dc"] = string.IsNullOrWhiteSpace(model.DiaChi) ? null : model.DiaChi.Trim()
                });
        }

        return (true, "");
    }

    public List<TaiKhoan> GetStaffList(string? search = null)
    {
        EnsureTaiKhoanSchema();
        var sb = new StringBuilder(@"
            SELECT MaTaiKhoan, TenDangNhap, MatKhauHash, VaiTro, HoTen, SoDienThoai, Email, TrangThai
            FROM TaiKhoan
            WHERE VaiTro IN (N'Admin', N'NhanVien')");
        var p = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            sb.Append(" AND (TenDangNhap LIKE @q OR HoTen LIKE @q OR SoDienThoai LIKE @q OR Email LIKE @q)");
            p["@q"] = $"%{search.Trim()}%";
        }
        sb.Append(" ORDER BY CASE WHEN VaiTro = N'Admin' THEN 0 ELSE 1 END, MaTaiKhoan ASC");

        var dt = _db.Query(sb.ToString(), p);
        return dt.AsEnumerable().Select(MapAccount).ToList();
    }

    public TaiKhoan? GetStaffById(int id)
    {
        EnsureTaiKhoanSchema();
        var dt = _db.Query(
            @"SELECT MaTaiKhoan, TenDangNhap, MatKhauHash, VaiTro, HoTen, SoDienThoai, Email, TrangThai
              FROM TaiKhoan
              WHERE MaTaiKhoan = @id AND VaiTro IN (N'Admin', N'NhanVien')",
            new() { ["@id"] = id });
        return dt.Rows.Count == 0 ? null : MapAccount(dt.Rows[0]);
    }

    public (bool ok, string err) SaveStaff(NhanVienFormModel model)
    {
        EnsureTaiKhoanSchema();
        var username = model.TenDangNhap.Trim();
        var role = model.VaiTro == "Admin" ? "Admin" : "NhanVien";
        var status = model.TrangThai == "Khóa" ? "Khóa" : "Hoạt động";

        var dupCount = Convert.ToInt32(_db.Scalar(
            "SELECT COUNT(1) FROM TaiKhoan WHERE TenDangNhap = @u AND MaTaiKhoan <> @id",
            new() { ["@u"] = username, ["@id"] = model.MaTaiKhoan }));
        if (dupCount > 0)
            return (false, "Tên đăng nhập đã tồn tại.");

        if (model.MaTaiKhoan == 0)
        {
            if (string.IsNullOrWhiteSpace(model.MatKhau))
                return (false, "Vui lòng nhập mật khẩu cho nhân viên mới.");

            _db.Execute(@"
                INSERT INTO TaiKhoan (TenDangNhap, MatKhauHash, VaiTro, HoTen, SoDienThoai, Email, TrangThai)
                VALUES (@u, @h, @role, @ten, @sdt, @mail, @st)",
                new()
                {
                    ["@u"] = username,
                    ["@h"] = ComputeSha256(model.MatKhau),
                    ["@role"] = role,
                    ["@ten"] = model.HoTen.Trim(),
                    ["@sdt"] = string.IsNullOrWhiteSpace(model.SoDienThoai) ? null : model.SoDienThoai.Trim(),
                    ["@mail"] = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                    ["@st"] = status
                });
        }
        else
        {
            var sql = new StringBuilder(@"
                UPDATE TaiKhoan
                SET TenDangNhap = @u, VaiTro = @role, HoTen = @ten, SoDienThoai = @sdt, Email = @mail, TrangThai = @st");
            var p = new Dictionary<string, object?>
            {
                ["@id"] = model.MaTaiKhoan,
                ["@u"] = username,
                ["@role"] = role,
                ["@ten"] = model.HoTen.Trim(),
                ["@sdt"] = string.IsNullOrWhiteSpace(model.SoDienThoai) ? null : model.SoDienThoai.Trim(),
                ["@mail"] = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                ["@st"] = status
            };
            if (!string.IsNullOrWhiteSpace(model.MatKhau))
            {
                sql.Append(", MatKhauHash = @h");
                p["@h"] = ComputeSha256(model.MatKhau);
            }
            sql.Append(" WHERE MaTaiKhoan = @id AND VaiTro IN (N'Admin', N'NhanVien')");
            _db.Execute(sql.ToString(), p);
        }

        return (true, "");
    }

    public (bool ok, string err) DeleteStaff(int id, string? currentUsername)
    {
        EnsureTaiKhoanSchema();
        var staff = GetStaffById(id);
        if (staff == null) return (false, "Không tìm thấy nhân viên.");
        if (!string.IsNullOrEmpty(currentUsername) &&
            staff.TenDangNhap.Equals(currentUsername, StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Không thể tự xóa tài khoản đang đăng nhập.");
        }

        _db.Execute("DELETE FROM TaiKhoan WHERE MaTaiKhoan = @id", new() { ["@id"] = id });
        return (true, "");
    }

    private static TaiKhoan MapAccount(DataRow r) => new()
    {
        MaTaiKhoan = Convert.ToInt32(r["MaTaiKhoan"]),
        TenDangNhap = r["TenDangNhap"]?.ToString() ?? "",
        MatKhauHash = r["MatKhauHash"]?.ToString() ?? "",
        VaiTro = r["VaiTro"]?.ToString() ?? "KhachHang",
        HoTen = r.Table.Columns.Contains("HoTen") && r["HoTen"] != DBNull.Value ? r["HoTen"]?.ToString() : null,
        SoDienThoai = r.Table.Columns.Contains("SoDienThoai") && r["SoDienThoai"] != DBNull.Value ? r["SoDienThoai"]?.ToString() : null,
        Email = r.Table.Columns.Contains("Email") && r["Email"] != DBNull.Value ? r["Email"]?.ToString() : null,
        TrangThai = r.Table.Columns.Contains("TrangThai") && r["TrangThai"] != DBNull.Value ? r["TrangThai"]?.ToString() ?? "Hoạt động" : "Hoạt động"
    };

    public AdminDashboardViewModel GetDashboardStats()
    {
        EnsureTaiKhoanSchema();
        var staffList = GetStaffList();
        var vm = new AdminDashboardViewModel
        {
            TongSanPham = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM SanPham")),
            TongDanhMuc = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DanhMuc")),
            TongNhanVien = staffList.Count,
            DanhSachNhanVien = staffList.Take(6).ToList(),
            TongDonHang = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DonHang")),
            TongDoanhThu = Convert.ToDecimal(_db.Scalar("SELECT ISNULL(SUM(TongTien), 0) FROM DonHang WHERE TrangThai <> N'Đã hủy'")),
            DonChoXacNhan = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DonHang WHERE TrangThai = N'Chờ xác nhận'")),
            DonHangGanDay = GetOrders().Take(6).ToList()
        };

        var dtCat = _db.Query(@"
            SELECT dm.TenDanhMuc AS Label,
                   COUNT(DISTINCT ct.MaDonHang) AS SoDon,
                   ISNULL(SUM(ct.SoLuong), 0) AS SoLuong,
                   ISNULL(SUM(ct.ThanhTien), 0) AS DoanhThu
            FROM DanhMuc dm
            LEFT JOIN SanPham sp ON sp.MaDanhMuc = dm.MaDanhMuc
            LEFT JOIN ChiTietDonHang ct ON ct.MaSanPham = sp.MaSanPham
            LEFT JOIN DonHang dh ON dh.MaDonHang = ct.MaDonHang AND dh.TrangThai <> N'Đã hủy'
            GROUP BY dm.TenDanhMuc
            ORDER BY DoanhThu DESC");
        vm.DoanhThuTheoDanhMuc = dtCat.AsEnumerable().Select(r => new RevenuePoint
        {
            Label = r["Label"]?.ToString() ?? "",
            SoDon = Convert.ToInt32(r["SoDon"]),
            SoLuong = Convert.ToInt32(r["SoLuong"]),
            DoanhThu = Convert.ToDecimal(r["DoanhThu"])
        }).ToList();

        var dtSp = _db.Query(@"
            SELECT sp.TenSanPham AS Label,
                   COUNT(DISTINCT ct.MaDonHang) AS SoDon,
                   ISNULL(SUM(ct.SoLuong), 0) AS SoLuong,
                   ISNULL(SUM(ct.ThanhTien), 0) AS DoanhThu
            FROM SanPham sp
            INNER JOIN ChiTietDonHang ct ON ct.MaSanPham = sp.MaSanPham
            INNER JOIN DonHang dh ON dh.MaDonHang = ct.MaDonHang AND dh.TrangThai <> N'Đã hủy'
            GROUP BY sp.TenSanPham
            ORDER BY DoanhThu DESC");
        vm.DoanhThuTheoSanPham = dtSp.AsEnumerable().Select(r => new RevenuePoint
        {
            Label = r["Label"]?.ToString() ?? "",
            SoDon = Convert.ToInt32(r["SoDon"]),
            SoLuong = Convert.ToInt32(r["SoLuong"]),
            DoanhThu = Convert.ToDecimal(r["DoanhThu"])
        }).ToList();

        var dtNgay = _db.Query(@"
            SELECT CONVERT(VARCHAR(10), dh.NgayDat, 120) AS NgayIso,
                   FORMAT(dh.NgayDat, 'dd/MM') AS Label,
                   COUNT(DISTINCT dh.MaDonHang) AS SoDon,
                   ISNULL(SUM(ct.SoLuong), 0) AS SoLuong,
                   ISNULL(SUM(ct.ThanhTien), 0) AS DoanhThu
            FROM DonHang dh
            LEFT JOIN ChiTietDonHang ct ON ct.MaDonHang = dh.MaDonHang
            WHERE dh.TrangThai <> N'Đã hủy'
            GROUP BY CONVERT(VARCHAR(10), dh.NgayDat, 120), FORMAT(dh.NgayDat, 'dd/MM')
            ORDER BY NgayIso ASC");
        vm.DoanhThuTheoNgay = dtNgay.AsEnumerable().Select(r => new RevenuePoint
        {
            Label = r["Label"]?.ToString() ?? "",
            SoDon = Convert.ToInt32(r["SoDon"]),
            SoLuong = Convert.ToInt32(r["SoLuong"]),
            DoanhThu = Convert.ToDecimal(r["DoanhThu"])
        }).ToList();

        return vm;
    }

    public AdminRevenueReportViewModel GetRevenueReport(DateTime tuNgay, DateTime denNgay)
    {
        var from = tuNgay.Date;
        var to = denNgay.Date.AddDays(1).AddTicks(-1);
        var p = new Dictionary<string, object?> { ["@from"] = from, ["@to"] = to };

        var vm = new AdminRevenueReportViewModel
        {
            TuNgay = from,
            DenNgay = denNgay.Date,
            TongDonHang = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DonHang WHERE TrangThai <> N'Đã hủy' AND NgayDat BETWEEN @from AND @to", p)),
            DonHoanThanh = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DonHang WHERE TrangThai = N'Hoàn thành' AND NgayDat BETWEEN @from AND @to", p)),
            DonDaHuy = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DonHang WHERE TrangThai = N'Đã hủy' AND NgayDat BETWEEN @from AND @to", p)),
            TongDoanhThu = Convert.ToDecimal(_db.Scalar("SELECT ISNULL(SUM(TongTien), 0) FROM DonHang WHERE TrangThai <> N'Đã hủy' AND NgayDat BETWEEN @from AND @to", p)),
            TongSanPhamBan = Convert.ToInt32(_db.Scalar(@"
                SELECT ISNULL(SUM(ct.SoLuong), 0)
                FROM ChiTietDonHang ct
                INNER JOIN DonHang dh ON dh.MaDonHang = ct.MaDonHang
                WHERE dh.TrangThai <> N'Đã hủy' AND dh.NgayDat BETWEEN @from AND @to", p))
        };

        var dtNgay = _db.Query(@"
            SELECT CONVERT(VARCHAR(10), dh.NgayDat, 120) AS NgayIso,
                   FORMAT(dh.NgayDat, 'dd/MM') AS Label,
                   COUNT(DISTINCT dh.MaDonHang) AS SoDon,
                   ISNULL(SUM(ct.SoLuong), 0) AS SoLuong,
                   ISNULL(SUM(ct.ThanhTien), 0) AS DoanhThu
            FROM DonHang dh
            LEFT JOIN ChiTietDonHang ct ON ct.MaDonHang = dh.MaDonHang
            WHERE dh.TrangThai <> N'Đã hủy' AND dh.NgayDat BETWEEN @from AND @to
            GROUP BY CONVERT(VARCHAR(10), dh.NgayDat, 120), FORMAT(dh.NgayDat, 'dd/MM')
            ORDER BY NgayIso ASC", p);
        vm.DoanhThuTheoNgay = MapRevenuePoints(dtNgay);

        var dtCat = _db.Query(@"
            SELECT dm.TenDanhMuc AS Label,
                   COUNT(DISTINCT dh.MaDonHang) AS SoDon,
                   ISNULL(SUM(ct.SoLuong), 0) AS SoLuong,
                   ISNULL(SUM(ct.ThanhTien), 0) AS DoanhThu
            FROM DanhMuc dm
            LEFT JOIN SanPham sp ON sp.MaDanhMuc = dm.MaDanhMuc
            LEFT JOIN ChiTietDonHang ct ON ct.MaSanPham = sp.MaSanPham
            LEFT JOIN DonHang dh ON dh.MaDonHang = ct.MaDonHang AND dh.TrangThai <> N'Đã hủy' AND dh.NgayDat BETWEEN @from AND @to
            GROUP BY dm.TenDanhMuc
            ORDER BY DoanhThu DESC", p);
        vm.DoanhThuTheoDanhMuc = MapRevenuePoints(dtCat);

        var dtSp = _db.Query(@"
            SELECT TOP 10 sp.TenSanPham AS Label,
                   COUNT(DISTINCT dh.MaDonHang) AS SoDon,
                   ISNULL(SUM(ct.SoLuong), 0) AS SoLuong,
                   ISNULL(SUM(ct.ThanhTien), 0) AS DoanhThu
            FROM SanPham sp
            INNER JOIN ChiTietDonHang ct ON ct.MaSanPham = sp.MaSanPham
            INNER JOIN DonHang dh ON dh.MaDonHang = ct.MaDonHang AND dh.TrangThai <> N'Đã hủy' AND dh.NgayDat BETWEEN @from AND @to
            GROUP BY sp.TenSanPham
            ORDER BY DoanhThu DESC", p);
        vm.DoanhThuTheoSanPham = MapRevenuePoints(dtSp);

        var dtSt = _db.Query(@"
            SELECT TrangThai AS Label,
                   COUNT(1) AS SoDon,
                   0 AS SoLuong,
                   ISNULL(SUM(TongTien), 0) AS DoanhThu
            FROM DonHang
            WHERE NgayDat BETWEEN @from AND @to
            GROUP BY TrangThai
            ORDER BY SoDon DESC", p);
        vm.DoanhThuTheoTrangThai = MapRevenuePoints(dtSt);

        return vm;
    }

    private static List<RevenuePoint> MapRevenuePoints(DataTable dt) =>
        dt.AsEnumerable().Select(r => new RevenuePoint
        {
            Label = r["Label"]?.ToString() ?? "",
            SoDon = Convert.ToInt32(r["SoDon"]),
            SoLuong = Convert.ToInt32(r["SoLuong"]),
            DoanhThu = Convert.ToDecimal(r["DoanhThu"])
        }).ToList();

    public static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static SanPham MapProduct(DataRow r) => new()
    {
        MaSanPham = Convert.ToInt32(r["MaSanPham"]),
        TenSanPham = r["TenSanPham"]?.ToString() ?? "",
        MaDanhMuc = Convert.ToInt32(r["MaDanhMuc"]),
        TenDanhMuc = r.Table.Columns.Contains("TenDanhMuc") ? r["TenDanhMuc"]?.ToString() : null,
        MoTa = r["MoTa"] == DBNull.Value ? null : r["MoTa"]?.ToString(),
        GiaBan = Convert.ToDecimal(r["GiaBan"]),
        SoLuongTon = Convert.ToInt32(r["SoLuongTon"]),
        HinhAnh = r["HinhAnh"] == DBNull.Value ? null : r["HinhAnh"]?.ToString(),
        Model3D = r["Model3D"] == DBNull.Value ? null : r["Model3D"]?.ToString(),
        ChatLieu = r["ChatLieu"] == DBNull.Value ? null : r["ChatLieu"]?.ToString(),
        KichThuoc = r["KichThuoc"] == DBNull.Value ? null : r["KichThuoc"]?.ToString(),
        MauSac = r["MauSac"] == DBNull.Value ? null : r["MauSac"]?.ToString(),
        TrangThai = r["TrangThai"]?.ToString() ?? "Đang bán"
    };
}
