using System.Data;
using Microsoft.Data.SqlClient;
using Nhom30_QuanLyBanNoiThat.Models;

namespace Nhom30_QuanLyBanNoiThat.Services;

public class FurnitureRepository
{
    private readonly SqlHelper _db;

    public FurnitureRepository(SqlHelper db)
    {
        _db = db;
    }

    // ==================== DANH MUC ====================
    public async Task<List<DanhMuc>> GetCategoriesAsync(string? keyword = null)
    {
        var sql = @"
            SELECT d.MaDanhMuc, d.TenDanhMuc, d.MoTa,
                   (SELECT COUNT(*) FROM dbo.SanPham s WHERE s.MaDanhMuc = d.MaDanhMuc) AS SoSanPham
            FROM dbo.DanhMuc d
            WHERE (@Kw IS NULL OR d.TenDanhMuc LIKE N'%' + @Kw + N'%' OR ISNULL(d.MoTa, N'') LIKE N'%' + @Kw + N'%')
            ORDER BY d.MaDanhMuc";
        return await _db.QueryAsync(sql, r => new DanhMuc
        {
            MaDanhMuc = r.GetInt32(0),
            TenDanhMuc = r.GetString(1),
            MoTa = r.IsDBNull(2) ? null : r.GetString(2),
            SoSanPham = r.GetInt32(3)
        }, new SqlParameter("@Kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim()));
    }

    public async Task<DanhMuc?> GetCategoryAsync(int id) =>
        await _db.QuerySingleAsync("SELECT MaDanhMuc, TenDanhMuc, MoTa FROM dbo.DanhMuc WHERE MaDanhMuc = @Id", r => new DanhMuc
        {
            MaDanhMuc = r.GetInt32(0),
            TenDanhMuc = r.GetString(1),
            MoTa = r.IsDBNull(2) ? null : r.GetString(2)
        }, new SqlParameter("@Id", id));

    public Task<int> CreateCategoryAsync(DanhMuc model) =>
        _db.ExecuteAsync("INSERT INTO dbo.DanhMuc (TenDanhMuc, MoTa) VALUES (@Ten, @MoTa)",
            new SqlParameter("@Ten", model.TenDanhMuc.Trim()),
            new SqlParameter("@MoTa", (object?)model.MoTa?.Trim() ?? DBNull.Value));

    public Task<int> UpdateCategoryAsync(DanhMuc model) =>
        _db.ExecuteAsync("UPDATE dbo.DanhMuc SET TenDanhMuc = @Ten, MoTa = @MoTa WHERE MaDanhMuc = @Id",
            new SqlParameter("@Id", model.MaDanhMuc),
            new SqlParameter("@Ten", model.TenDanhMuc.Trim()),
            new SqlParameter("@MoTa", (object?)model.MoTa?.Trim() ?? DBNull.Value));

    public Task<int> DeleteCategoryAsync(int id) =>
        _db.ExecuteAsync("DELETE FROM dbo.DanhMuc WHERE MaDanhMuc = @Id", new SqlParameter("@Id", id));

    // ==================== SAN PHAM ====================
    public async Task<List<SanPham>> GetProductsAsync(string? keyword = null, int? maDanhMuc = null, bool onlyActive = false, decimal? minPrice = null, decimal? maxPrice = null, string? sort = null)
    {
        var orderClause = sort switch
        {
            "gia-tang" => "ORDER BY p.GiaBan ASC",
            "gia-giam" => "ORDER BY p.GiaBan DESC",
            "ten-az" => "ORDER BY p.TenSanPham ASC",
            _ => "ORDER BY p.MaSanPham DESC"
        };

        var sql = $@"
            SELECT p.MaSanPham, p.MaDanhMuc, c.TenDanhMuc, p.TenSanPham, p.MoTa,
                   p.HinhAnhChinh, p.Model3D, p.GiaBan, p.SoLuongTon, p.TrangThai,
                   ISNULL(dg.SaoTB, 0), ISNULL(dg.SoDG, 0)
            FROM dbo.SanPham p
            JOIN dbo.DanhMuc c ON c.MaDanhMuc = p.MaDanhMuc
            OUTER APPLY (
                SELECT CAST(AVG(CAST(SoSao AS DECIMAL(3,2))) AS DECIMAL(3,2)) AS SaoTB, COUNT(*) AS SoDG
                FROM dbo.DanhGia r WHERE r.MaSanPham = p.MaSanPham
            ) dg
            WHERE (@OnlyActive = 0 OR p.TrangThai = 1)
              AND (@MaDM IS NULL OR p.MaDanhMuc = @MaDM)
              AND (@MinPrice IS NULL OR p.GiaBan >= @MinPrice)
              AND (@MaxPrice IS NULL OR p.GiaBan <= @MaxPrice)
              AND (@Kw IS NULL OR p.TenSanPham LIKE N'%' + @Kw + N'%' OR c.TenDanhMuc LIKE N'%' + @Kw + N'%' OR ISNULL(p.MoTa, N'') LIKE N'%' + @Kw + N'%')
            {orderClause}";

        return await _db.QueryAsync(sql, MapSanPham,
            new SqlParameter("@OnlyActive", onlyActive ? 1 : 0),
            new SqlParameter("@MaDM", (object?)maDanhMuc ?? DBNull.Value),
            new SqlParameter("@MinPrice", (object?)minPrice ?? DBNull.Value),
            new SqlParameter("@MaxPrice", (object?)maxPrice ?? DBNull.Value),
            new SqlParameter("@Kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim()));
    }

    public async Task<SanPham?> GetProductAsync(int id)
    {
        const string sql = @"
            SELECT p.MaSanPham, p.MaDanhMuc, c.TenDanhMuc, p.TenSanPham, p.MoTa,
                   p.HinhAnhChinh, p.Model3D, p.GiaBan, p.SoLuongTon, p.TrangThai,
                   ISNULL(dg.SaoTB, 0), ISNULL(dg.SoDG, 0)
            FROM dbo.SanPham p
            JOIN dbo.DanhMuc c ON c.MaDanhMuc = p.MaDanhMuc
            OUTER APPLY (
                SELECT CAST(AVG(CAST(SoSao AS DECIMAL(3,2))) AS DECIMAL(3,2)) AS SaoTB, COUNT(*) AS SoDG
                FROM dbo.DanhGia r WHERE r.MaSanPham = p.MaSanPham
            ) dg
            WHERE p.MaSanPham = @Id";
        return await _db.QuerySingleAsync(sql, MapSanPham, new SqlParameter("@Id", id));
    }

    private static SanPham MapSanPham(SqlDataReader r) => new()
    {
        MaSanPham = r.GetInt32(0),
        MaDanhMuc = r.GetInt32(1),
        TenDanhMuc = r.GetString(2),
        TenSanPham = r.GetString(3),
        MoTa = r.IsDBNull(4) ? null : r.GetString(4),
        HinhAnhChinh = r.IsDBNull(5) ? null : r.GetString(5),
        Model3D = r.IsDBNull(6) ? null : r.GetString(6),
        GiaBan = r.GetDecimal(7),
        SoLuongTon = r.GetInt32(8),
        TrangThai = r.GetByte(9),
        SaoTrungBinh = r.GetDecimal(10),
        SoDanhGia = r.GetInt32(11)
    };

    public Task<int> CreateProductAsync(SanPham p) =>
        _db.ExecuteAsync(@"
            INSERT INTO dbo.SanPham (MaDanhMuc, TenSanPham, MoTa, HinhAnhChinh, Model3D, GiaBan, SoLuongTon, TrangThai)
            VALUES (@DM, @Ten, @MoTa, @Anh, @M3D, @Gia, @Ton, @TT)",
            new SqlParameter("@DM", p.MaDanhMuc),
            new SqlParameter("@Ten", p.TenSanPham.Trim()),
            new SqlParameter("@MoTa", (object?)p.MoTa?.Trim() ?? DBNull.Value),
            new SqlParameter("@Anh", (object?)p.HinhAnhChinh?.Trim() ?? DBNull.Value),
            new SqlParameter("@M3D", (object?)p.Model3D?.Trim() ?? DBNull.Value),
            new SqlParameter("@Gia", p.GiaBan),
            new SqlParameter("@Ton", p.SoLuongTon),
            new SqlParameter("@TT", p.TrangThai));

    public Task<int> UpdateProductAsync(SanPham p) =>
        _db.ExecuteAsync(@"
            UPDATE dbo.SanPham
            SET MaDanhMuc = @DM, TenSanPham = @Ten, MoTa = @MoTa, HinhAnhChinh = @Anh,
                Model3D = @M3D, GiaBan = @Gia, SoLuongTon = @Ton, TrangThai = @TT
            WHERE MaSanPham = @Id",
            new SqlParameter("@Id", p.MaSanPham),
            new SqlParameter("@DM", p.MaDanhMuc),
            new SqlParameter("@Ten", p.TenSanPham.Trim()),
            new SqlParameter("@MoTa", (object?)p.MoTa?.Trim() ?? DBNull.Value),
            new SqlParameter("@Anh", (object?)p.HinhAnhChinh?.Trim() ?? DBNull.Value),
            new SqlParameter("@M3D", (object?)p.Model3D?.Trim() ?? DBNull.Value),
            new SqlParameter("@Gia", p.GiaBan),
            new SqlParameter("@Ton", p.SoLuongTon),
            new SqlParameter("@TT", p.TrangThai));

    public Task<int> UpdateProductStockAsync(int maSanPham, int soLuongTon) =>
        _db.ExecuteAsync("UPDATE dbo.SanPham SET SoLuongTon = @Ton WHERE MaSanPham = @Id",
            new SqlParameter("@Id", maSanPham),
            new SqlParameter("@Ton", Math.Max(0, soLuongTon)));

    public Task<int> DeleteProductAsync(int id) =>
        _db.ExecuteAsync("DELETE FROM dbo.SanPham WHERE MaSanPham = @Id", new SqlParameter("@Id", id));

    // ==================== NGUOI DUNG & VAI TRO ====================
    public async Task<List<VaiTro>> GetRolesAsync() =>
        await _db.QueryAsync("SELECT MaVaiTro, TenVaiTro, MoTa FROM dbo.VaiTro ORDER BY MaVaiTro", r => new VaiTro
        {
            MaVaiTro = r.GetInt32(0),
            TenVaiTro = r.GetString(1),
            MoTa = r.IsDBNull(2) ? null : r.GetString(2)
        });

    public async Task<List<NguoiDung>> GetUsersAsync(string? keyword = null, string? roleFilter = null)
    {
        const string sql = @"
            SELECT u.MaNguoiDung, u.MaVaiTro, r.TenVaiTro, u.Email, u.MatKhau,
                   u.HoTen, u.SoDienThoai, u.DiaChi, u.TrangThai,
                   kh.GioiTinh, nv.MaNhanVien, nv.ChucVu
            FROM dbo.NguoiDung u
            JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
            LEFT JOIN dbo.KhachHang kh ON kh.MaNguoiDung = u.MaNguoiDung
            LEFT JOIN dbo.NhanVien nv ON nv.MaNguoiDung = u.MaNguoiDung
            WHERE (@Role IS NULL OR r.TenVaiTro = @Role)
              AND (@Kw IS NULL OR u.HoTen LIKE N'%' + @Kw + N'%' OR u.Email LIKE '%' + @Kw + '%' OR u.SoDienThoai LIKE '%' + @Kw + '%' OR ISNULL(nv.MaNhanVien, '') LIKE '%' + @Kw + '%')
            ORDER BY u.MaNguoiDung DESC";
        return await _db.QueryAsync(sql, r => new NguoiDung
        {
            MaNguoiDung = r.GetInt32(0),
            MaVaiTro = r.GetInt32(1),
            TenVaiTro = r.GetString(2),
            Email = r.GetString(3),
            MatKhau = r.GetString(4),
            HoTen = r.GetString(5),
            SoDienThoai = r.GetString(6),
            DiaChi = r.IsDBNull(7) ? null : r.GetString(7),
            TrangThai = r.GetByte(8),
            GioiTinh = r.IsDBNull(9) ? null : r.GetString(9),
            MaNhanVien = r.IsDBNull(10) ? null : r.GetString(10),
            ChucVu = r.IsDBNull(11) ? null : r.GetString(11)
        },
        new SqlParameter("@Role", string.IsNullOrWhiteSpace(roleFilter) ? DBNull.Value : roleFilter),
        new SqlParameter("@Kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim()));
    }

    public async Task<int> CreateUserAsync(UserFormViewModel model)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = conn.BeginTransaction();
        try
        {
            var roleNameObj = await new SqlCommand("SELECT TenVaiTro FROM dbo.VaiTro WHERE MaVaiTro = @R", conn, tx)
            {
                Parameters = { new SqlParameter("@R", model.MaVaiTro) }
            }.ExecuteScalarAsync();
            var roleName = roleNameObj?.ToString() ?? "";

            var insertCmd = new SqlCommand(@"
                INSERT INTO dbo.NguoiDung (MaVaiTro, Email, MatKhau, HoTen, SoDienThoai, DiaChi, TrangThai)
                VALUES (@Role, @Email, @Pass, @HoTen, @SDT, @DiaChi, @TT);
                SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx);
            insertCmd.Parameters.AddWithValue("@Role", model.MaVaiTro);
            insertCmd.Parameters.AddWithValue("@Email", model.Email.Trim());
            insertCmd.Parameters.AddWithValue("@Pass", string.IsNullOrWhiteSpace(model.MatKhau) ? "123456" : model.MatKhau);
            insertCmd.Parameters.AddWithValue("@HoTen", model.HoTen.Trim());
            insertCmd.Parameters.AddWithValue("@SDT", model.SoDienThoai.Trim());
            insertCmd.Parameters.AddWithValue("@DiaChi", (object?)model.DiaChi?.Trim() ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("@TT", model.TrangThai);
            int newId = (int)(await insertCmd.ExecuteScalarAsync())!;

            if (roleName == RoleNames.KhachHang)
            {
                var khCmd = new SqlCommand("INSERT INTO dbo.KhachHang (MaNguoiDung, GioiTinh) VALUES (@Id, @GT)", conn, tx);
                khCmd.Parameters.AddWithValue("@Id", newId);
                khCmd.Parameters.AddWithValue("@GT", (object?)model.GioiTinh ?? "O");
                await khCmd.ExecuteNonQueryAsync();
            }
            else if (roleName is RoleNames.NhanVienKho or RoleNames.NhanVienGiaoHang)
            {
                var maNv = string.IsNullOrWhiteSpace(model.MaNhanVien) ? $"NV{newId:D3}" : model.MaNhanVien.Trim();
                var chucVu = string.IsNullOrWhiteSpace(model.ChucVu) ? RoleNames.ToDisplayName(roleName) : model.ChucVu.Trim();
                var nvCmd = new SqlCommand("INSERT INTO dbo.NhanVien (MaNguoiDung, MaNhanVien, ChucVu) VALUES (@Id, @MaNV, @CV)", conn, tx);
                nvCmd.Parameters.AddWithValue("@Id", newId);
                nvCmd.Parameters.AddWithValue("@MaNV", maNv);
                nvCmd.Parameters.AddWithValue("@CV", chucVu);
                await nvCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return newId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateUserAsync(UserFormViewModel model)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = conn.BeginTransaction();
        try
        {
            var roleNameObj = await new SqlCommand("SELECT TenVaiTro FROM dbo.VaiTro WHERE MaVaiTro = @R", conn, tx)
            {
                Parameters = { new SqlParameter("@R", model.MaVaiTro) }
            }.ExecuteScalarAsync();
            var roleName = roleNameObj?.ToString() ?? "";

            var sql = string.IsNullOrWhiteSpace(model.MatKhau)
                ? @"UPDATE dbo.NguoiDung SET MaVaiTro=@Role, Email=@Email, HoTen=@HoTen, SoDienThoai=@SDT, DiaChi=@DiaChi, TrangThai=@TT WHERE MaNguoiDung=@Id"
                : @"UPDATE dbo.NguoiDung SET MaVaiTro=@Role, Email=@Email, MatKhau=@Pass, HoTen=@HoTen, SoDienThoai=@SDT, DiaChi=@DiaChi, TrangThai=@TT WHERE MaNguoiDung=@Id";

            var cmd = new SqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@Id", model.MaNguoiDung);
            cmd.Parameters.AddWithValue("@Role", model.MaVaiTro);
            cmd.Parameters.AddWithValue("@Email", model.Email.Trim());
            if (!string.IsNullOrWhiteSpace(model.MatKhau)) cmd.Parameters.AddWithValue("@Pass", model.MatKhau);
            cmd.Parameters.AddWithValue("@HoTen", model.HoTen.Trim());
            cmd.Parameters.AddWithValue("@SDT", model.SoDienThoai.Trim());
            cmd.Parameters.AddWithValue("@DiaChi", (object?)model.DiaChi?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TT", model.TrangThai);
            await cmd.ExecuteNonQueryAsync();

            if (roleName == RoleNames.KhachHang)
            {
                await new SqlCommand("DELETE FROM dbo.NhanVien WHERE MaNguoiDung = @Id", conn, tx) { Parameters = { new SqlParameter("@Id", model.MaNguoiDung) } }.ExecuteNonQueryAsync();
                var existsKh = (int)(await new SqlCommand("SELECT COUNT(*) FROM dbo.KhachHang WHERE MaNguoiDung = @Id", conn, tx) { Parameters = { new SqlParameter("@Id", model.MaNguoiDung) } }.ExecuteScalarAsync())!;
                if (existsKh == 0)
                {
                    var insKh = new SqlCommand("INSERT INTO dbo.KhachHang (MaNguoiDung, GioiTinh) VALUES (@Id, @GT)", conn, tx);
                    insKh.Parameters.AddWithValue("@Id", model.MaNguoiDung);
                    insKh.Parameters.AddWithValue("@GT", (object?)model.GioiTinh ?? "O");
                    await insKh.ExecuteNonQueryAsync();
                }
                else
                {
                    var updKh = new SqlCommand("UPDATE dbo.KhachHang SET GioiTinh = @GT WHERE MaNguoiDung = @Id", conn, tx);
                    updKh.Parameters.AddWithValue("@Id", model.MaNguoiDung);
                    updKh.Parameters.AddWithValue("@GT", (object?)model.GioiTinh ?? "O");
                    await updKh.ExecuteNonQueryAsync();
                }
            }
            else if (roleName is RoleNames.NhanVienKho or RoleNames.NhanVienGiaoHang)
            {
                var maNv = string.IsNullOrWhiteSpace(model.MaNhanVien) ? $"NV{model.MaNguoiDung:D3}" : model.MaNhanVien.Trim();
                var chucVu = string.IsNullOrWhiteSpace(model.ChucVu) ? RoleNames.ToDisplayName(roleName) : model.ChucVu.Trim();
                var existsNv = (int)(await new SqlCommand("SELECT COUNT(*) FROM dbo.NhanVien WHERE MaNguoiDung = @Id", conn, tx) { Parameters = { new SqlParameter("@Id", model.MaNguoiDung) } }.ExecuteScalarAsync())!;
                if (existsNv == 0)
                {
                    var insNv = new SqlCommand("INSERT INTO dbo.NhanVien (MaNguoiDung, MaNhanVien, ChucVu) VALUES (@Id, @MaNV, @CV)", conn, tx);
                    insNv.Parameters.AddWithValue("@Id", model.MaNguoiDung);
                    insNv.Parameters.AddWithValue("@MaNV", maNv);
                    insNv.Parameters.AddWithValue("@CV", chucVu);
                    await insNv.ExecuteNonQueryAsync();
                }
                else
                {
                    var updNv = new SqlCommand("UPDATE dbo.NhanVien SET MaNhanVien = @MaNV, ChucVu = @CV WHERE MaNguoiDung = @Id", conn, tx);
                    updNv.Parameters.AddWithValue("@Id", model.MaNguoiDung);
                    updNv.Parameters.AddWithValue("@MaNV", maNv);
                    updNv.Parameters.AddWithValue("@CV", chucVu);
                    await updNv.ExecuteNonQueryAsync();
                }
            }
            else
            {
                await new SqlCommand("DELETE FROM dbo.NhanVien WHERE MaNguoiDung = @Id", conn, tx) { Parameters = { new SqlParameter("@Id", model.MaNguoiDung) } }.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public Task<int> ToggleUserStatusAsync(int id) =>
        _db.ExecuteAsync("UPDATE dbo.NguoiDung SET TrangThai = CASE WHEN TrangThai = 1 THEN 0 ELSE 1 END WHERE MaNguoiDung = @Id",
            new SqlParameter("@Id", id));

    public Task<int> DeleteUserAsync(int id) =>
        _db.ExecuteAsync(@"
            DELETE FROM dbo.NhanVien WHERE MaNguoiDung = @Id;
            DELETE FROM dbo.KhachHang WHERE MaNguoiDung = @Id;
            DELETE FROM dbo.NguoiDung WHERE MaNguoiDung = @Id;", new SqlParameter("@Id", id));

    public async Task<int> SendNotificationAsync(int userId, string title, string? content) =>
        await _db.ExecuteAsync("INSERT INTO dbo.ThongBao (MaNguoiDung, TieuDe, NoiDung) VALUES (@Uid, @T, @N)",
            new SqlParameter("@Uid", userId),
            new SqlParameter("@T", title.Trim()),
            new SqlParameter("@N", (object?)content?.Trim() ?? DBNull.Value));

    public async Task<List<ThongBao>> GetNotificationsAsync(int userId, int top = 10) =>
        await _db.QueryAsync($@"
            SELECT TOP ({top}) MaThongBao, MaNguoiDung, TieuDe, NoiDung, NgayTao
            FROM dbo.ThongBao WHERE MaNguoiDung = @Uid ORDER BY NgayTao DESC", r => new ThongBao
        {
            MaThongBao = r.GetInt64(0),
            MaNguoiDung = r.GetInt32(1),
            TieuDe = r.GetString(2),
            NoiDung = r.IsDBNull(3) ? null : r.GetString(3),
            NgayTao = r.GetDateTime(4)
        }, new SqlParameter("@Uid", userId));

    // ==================== KHUYEN MAI ====================
    public async Task<List<KhuyenMai>> GetPromotionsAsync(string? keyword = null, int? customerId = null, bool onlyValidForCustomer = false)
    {
        var sql = @"
            SELECT k.MaKhuyenMai, k.MaKhachHang, u.HoTen, k.MaCode, k.MoTa, k.LoaiGiam, k.GiaTriGiam, k.NgayKetThuc
            FROM dbo.KhuyenMai k
            LEFT JOIN dbo.NguoiDung u ON u.MaNguoiDung = k.MaKhachHang
            WHERE (@Kw IS NULL OR k.MaCode LIKE '%' + @Kw + '%' OR ISNULL(k.MoTa, N'') LIKE N'%' + @Kw + N'%' OR ISNULL(u.HoTen, N'') LIKE N'%' + @Kw + N'%')
              AND (@OnlyCust = 0 OR ((k.MaKhachHang IS NULL OR k.MaKhachHang = @CustId) AND k.NgayKetThuc >= SYSDATETIME()))
            ORDER BY k.MaKhuyenMai DESC";
        return await _db.QueryAsync(sql, r => new KhuyenMai
        {
            MaKhuyenMai = r.GetInt32(0),
            MaKhachHang = r.IsDBNull(1) ? null : r.GetInt32(1),
            TenKhachHang = r.IsDBNull(2) ? null : r.GetString(2),
            MaCode = r.GetString(3),
            MoTa = r.IsDBNull(4) ? null : r.GetString(4),
            LoaiGiam = r.GetString(5),
            GiaTriGiam = r.GetDecimal(6),
            NgayKetThuc = r.GetDateTime(7)
        },
        new SqlParameter("@Kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim()),
        new SqlParameter("@OnlyCust", onlyValidForCustomer ? 1 : 0),
        new SqlParameter("@CustId", (object?)customerId ?? DBNull.Value));
    }

    public async Task<KhuyenMai?> GetPromotionAsync(int id) =>
        await _db.QuerySingleAsync("SELECT MaKhuyenMai, MaKhachHang, NULL, MaCode, MoTa, LoaiGiam, GiaTriGiam, NgayKetThuc FROM dbo.KhuyenMai WHERE MaKhuyenMai = @Id", r => new KhuyenMai
        {
            MaKhuyenMai = r.GetInt32(0),
            MaKhachHang = r.IsDBNull(1) ? null : r.GetInt32(1),
            MaCode = r.GetString(3),
            MoTa = r.IsDBNull(4) ? null : r.GetString(4),
            LoaiGiam = r.GetString(5),
            GiaTriGiam = r.GetDecimal(6),
            NgayKetThuc = r.GetDateTime(7)
        }, new SqlParameter("@Id", id));

    public Task<int> CreatePromotionAsync(KhuyenMai km) =>
        _db.ExecuteAsync(@"
            INSERT INTO dbo.KhuyenMai (MaKhachHang, MaCode, MoTa, LoaiGiam, GiaTriGiam, NgayKetThuc)
            VALUES (@KH, @Code, @MoTa, @Loai, @Val, @End)",
            new SqlParameter("@KH", (object?)km.MaKhachHang ?? DBNull.Value),
            new SqlParameter("@Code", km.MaCode.Trim().ToUpperInvariant()),
            new SqlParameter("@MoTa", (object?)km.MoTa?.Trim() ?? DBNull.Value),
            new SqlParameter("@Loai", km.LoaiGiam),
            new SqlParameter("@Val", km.GiaTriGiam),
            new SqlParameter("@End", km.NgayKetThuc));

    public Task<int> UpdatePromotionAsync(KhuyenMai km) =>
        _db.ExecuteAsync(@"
            UPDATE dbo.KhuyenMai
            SET MaKhachHang=@KH, MaCode=@Code, MoTa=@MoTa, LoaiGiam=@Loai, GiaTriGiam=@Val, NgayKetThuc=@End
            WHERE MaKhuyenMai=@Id",
            new SqlParameter("@Id", km.MaKhuyenMai),
            new SqlParameter("@KH", (object?)km.MaKhachHang ?? DBNull.Value),
            new SqlParameter("@Code", km.MaCode.Trim().ToUpperInvariant()),
            new SqlParameter("@MoTa", (object?)km.MoTa?.Trim() ?? DBNull.Value),
            new SqlParameter("@Loai", km.LoaiGiam),
            new SqlParameter("@Val", km.GiaTriGiam),
            new SqlParameter("@End", km.NgayKetThuc));

    public Task<int> DeletePromotionAsync(int id) =>
        _db.ExecuteAsync("DELETE FROM dbo.KhuyenMai WHERE MaKhuyenMai = @Id", new SqlParameter("@Id", id));

    // ==================== DON HANG ====================
    public async Task<List<DonHang>> GetOrdersAsync(string? keyword = null, byte? status = null, int? customerId = null, int? shipperId = null)
    {
        const string sql = @"
            SELECT o.MaDonHang, o.MaKhachHang, kh.HoTen, o.MaKhuyenMai, km.MaCode,
                   o.MaNhanVienGiao, nv.HoTen, o.TenNguoiNhan, o.SdtNguoiNhan,
                   o.DiaChiGiaoHang, o.TongTien, o.TrangThaiDon, o.NgayTao
            FROM dbo.DonHang o
            JOIN dbo.NguoiDung kh ON kh.MaNguoiDung = o.MaKhachHang
            LEFT JOIN dbo.KhuyenMai km ON km.MaKhuyenMai = o.MaKhuyenMai
            LEFT JOIN dbo.NguoiDung nv ON nv.MaNguoiDung = o.MaNhanVienGiao
            WHERE (@Status IS NULL OR o.TrangThaiDon = @Status)
              AND (@CustId IS NULL OR o.MaKhachHang = @CustId)
              AND (@ShipId IS NULL OR o.MaNhanVienGiao = @ShipId)
              AND (@Kw IS NULL OR CAST(o.MaDonHang AS VARCHAR(20)) LIKE '%' + @Kw + '%'
                   OR o.TenNguoiNhan LIKE N'%' + @Kw + N'%'
                   OR kh.HoTen LIKE N'%' + @Kw + N'%'
                   OR o.SdtNguoiNhan LIKE '%' + @Kw + '%'
                   OR o.DiaChiGiaoHang LIKE N'%' + @Kw + N'%')
            ORDER BY o.NgayTao DESC";
        return await _db.QueryAsync(sql, MapDonHang,
            new SqlParameter("@Status", (object?)status ?? DBNull.Value),
            new SqlParameter("@CustId", (object?)customerId ?? DBNull.Value),
            new SqlParameter("@ShipId", (object?)shipperId ?? DBNull.Value),
            new SqlParameter("@Kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim()));
    }

    public async Task<DonHang?> GetOrderWithDetailsAsync(int id)
    {
        const string sql = @"
            SELECT o.MaDonHang, o.MaKhachHang, kh.HoTen, o.MaKhuyenMai, km.MaCode,
                   o.MaNhanVienGiao, nv.HoTen, o.TenNguoiNhan, o.SdtNguoiNhan,
                   o.DiaChiGiaoHang, o.TongTien, o.TrangThaiDon, o.NgayTao
            FROM dbo.DonHang o
            JOIN dbo.NguoiDung kh ON kh.MaNguoiDung = o.MaKhachHang
            LEFT JOIN dbo.KhuyenMai km ON km.MaKhuyenMai = o.MaKhuyenMai
            LEFT JOIN dbo.NguoiDung nv ON nv.MaNguoiDung = o.MaNhanVienGiao
            WHERE o.MaDonHang = @Id";
        var order = await _db.QuerySingleAsync(sql, MapDonHang, new SqlParameter("@Id", id));
        if (order == null) return null;

        order.ChiTiets = await _db.QueryAsync(@"
            SELECT ct.MaChiTietDon, ct.MaDonHang, ct.MaSanPham, sp.TenSanPham, sp.HinhAnhChinh, sp.Model3D, ct.SoLuong, ct.DonGia
            FROM dbo.ChiTietDonHang ct
            JOIN dbo.SanPham sp ON sp.MaSanPham = ct.MaSanPham
            WHERE ct.MaDonHang = @Id", r => new ChiTietDonHang
        {
            MaChiTietDon = r.GetInt32(0),
            MaDonHang = r.GetInt32(1),
            MaSanPham = r.GetInt32(2),
            TenSanPham = r.GetString(3),
            HinhAnhChinh = r.IsDBNull(4) ? null : r.GetString(4),
            Model3D = r.IsDBNull(5) ? null : r.GetString(5),
            SoLuong = r.GetInt32(6),
            DonGia = r.GetDecimal(7)
        }, new SqlParameter("@Id", id));

        return order;
    }

    private static DonHang MapDonHang(SqlDataReader r) => new()
    {
        MaDonHang = r.GetInt32(0),
        MaKhachHang = r.GetInt32(1),
        TenKhachHang = r.GetString(2),
        MaKhuyenMai = r.IsDBNull(3) ? null : r.GetInt32(3),
        MaCode = r.IsDBNull(4) ? null : r.GetString(4),
        MaNhanVienGiao = r.IsDBNull(5) ? null : r.GetInt32(5),
        TenNhanVienGiao = r.IsDBNull(6) ? null : r.GetString(6),
        TenNguoiNhan = r.GetString(7),
        SdtNguoiNhan = r.GetString(8),
        DiaChiGiaoHang = r.GetString(9),
        TongTien = r.GetDecimal(10),
        TrangThaiDon = r.GetByte(11),
        NgayTao = r.GetDateTime(12)
    };

    public async Task<int> PlaceOrderXmlAsync(int customerId, string receiverName, string phone, string address, string itemsXml, string? maCode)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("dbo.sp_DatHangXml", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@MaKhachHang", customerId);
        cmd.Parameters.AddWithValue("@TenNguoiNhan", receiverName.Trim());
        cmd.Parameters.AddWithValue("@SdtNguoiNhan", phone.Trim());
        cmd.Parameters.AddWithValue("@DiaChiGiaoHang", address.Trim());
        cmd.Parameters.Add(new SqlParameter("@ItemsXml", SqlDbType.Xml) { Value = itemsXml });
        cmd.Parameters.AddWithValue("@MaCode", string.IsNullOrWhiteSpace(maCode) ? DBNull.Value : maCode.Trim().ToUpperInvariant());
        var outParam = new SqlParameter("@MaDonHang", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outParam);

        await cmd.ExecuteNonQueryAsync();
        return (int)outParam.Value;
    }

    public async Task UpdateOrderStatusAndShipperAsync(int orderId, byte newStatus, int? shipperId = null)
    {
        await _db.ExecuteAsync(@"
            UPDATE dbo.DonHang
            SET TrangThaiDon = @Status,
                MaNhanVienGiao = COALESCE(@Shipper, MaNhanVienGiao)
            WHERE MaDonHang = @Id",
            new SqlParameter("@Id", orderId),
            new SqlParameter("@Status", newStatus),
            new SqlParameter("@Shipper", (object?)shipperId ?? DBNull.Value));

        var order = await GetOrderWithDetailsAsync(orderId);
        if (order != null)
        {
            await SendNotificationAsync(
                order.MaKhachHang,
                $"Cập nhật đơn hàng #{orderId}",
                $"Đơn hàng #{orderId} đã chuyển sang trạng thái: {OrderStatusHelper.GetLabel(newStatus)}.");
        }
    }

    public async Task<bool> CancelCustomerOrderAsync(int orderId, int customerId)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var tx = conn.BeginTransaction();
        try
        {
            var checkCmd = new SqlCommand("SELECT TrangThaiDon FROM dbo.DonHang WHERE MaDonHang = @Id AND MaKhachHang = @Kh", conn, tx);
            checkCmd.Parameters.AddWithValue("@Id", orderId);
            checkCmd.Parameters.AddWithValue("@Kh", customerId);
            var statusObj = await checkCmd.ExecuteScalarAsync();
            if (statusObj == null || Convert.ToByte(statusObj) != 0)
            {
                await tx.RollbackAsync();
                return false;
            }

            await new SqlCommand(@"
                UPDATE sp
                SET sp.SoLuongTon = sp.SoLuongTon + ct.SoLuong
                FROM dbo.SanPham sp
                JOIN dbo.ChiTietDonHang ct ON ct.MaSanPham = sp.MaSanPham
                WHERE ct.MaDonHang = @Id", conn, tx)
            {
                Parameters = { new SqlParameter("@Id", orderId) }
            }.ExecuteNonQueryAsync();

            await new SqlCommand("UPDATE dbo.DonHang SET TrangThaiDon = 5 WHERE MaDonHang = @Id", conn, tx)
            {
                Parameters = { new SqlParameter("@Id", orderId) }
            }.ExecuteNonQueryAsync();

            await tx.CommitAsync();
            await SendNotificationAsync(customerId, $"Đã hủy đơn hàng #{orderId}", "Đơn hàng của bạn đã được hủy và hoàn lại số lượng tồn kho.");
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ==================== DANH GIA ====================
    public async Task<List<DanhGia>> GetReviewsAsync(string? keyword = null, int? productId = null, int? orderId = null)
    {
        const string sql = @"
            SELECT dg.MaDanhGia, dg.MaSanPham, sp.TenSanPham, dg.MaKhachHang, u.HoTen,
                   dg.MaDonHang, dg.SoSao, dg.BinhLuan, dg.NgayTao
            FROM dbo.DanhGia dg
            JOIN dbo.SanPham sp ON sp.MaSanPham = dg.MaSanPham
            JOIN dbo.NguoiDung u ON u.MaNguoiDung = dg.MaKhachHang
            WHERE (@SP IS NULL OR dg.MaSanPham = @SP)
              AND (@DH IS NULL OR dg.MaDonHang = @DH)
              AND (@Kw IS NULL OR sp.TenSanPham LIKE N'%' + @Kw + N'%' OR u.HoTen LIKE N'%' + @Kw + N'%' OR ISNULL(dg.BinhLuan, N'') LIKE N'%' + @Kw + N'%')
            ORDER BY dg.NgayTao DESC";
        return await _db.QueryAsync(sql, r => new DanhGia
        {
            MaDanhGia = r.GetInt32(0),
            MaSanPham = r.GetInt32(1),
            TenSanPham = r.GetString(2),
            MaKhachHang = r.GetInt32(3),
            TenKhachHang = r.GetString(4),
            MaDonHang = r.GetInt32(5),
            SoSao = r.GetByte(6),
            BinhLuan = r.IsDBNull(7) ? null : r.GetString(7),
            NgayTao = r.GetDateTime(8)
        },
        new SqlParameter("@SP", (object?)productId ?? DBNull.Value),
        new SqlParameter("@DH", (object?)orderId ?? DBNull.Value),
        new SqlParameter("@Kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim()));
    }

    public Task<int> CreateReviewAsync(int maSanPham, int maKhachHang, int maDonHang, byte soSao, string? binhLuan) =>
        _db.ExecuteAsync(@"
            INSERT INTO dbo.DanhGia (MaSanPham, MaKhachHang, MaDonHang, SoSao, BinhLuan)
            VALUES (@SP, @KH, @DH, @Sao, @BL)",
            new SqlParameter("@SP", maSanPham),
            new SqlParameter("@KH", maKhachHang),
            new SqlParameter("@DH", maDonHang),
            new SqlParameter("@Sao", soSao),
            new SqlParameter("@BL", (object?)binhLuan?.Trim() ?? DBNull.Value));

    public Task<int> DeleteReviewAsync(int id) =>
        _db.ExecuteAsync("DELETE FROM dbo.DanhGia WHERE MaDanhGia = @Id", new SqlParameter("@Id", id));

    // ==================== CHATBOT ====================
    public async Task<List<TinNhanChatbot>> GetChatHistoryAsync(int? userId = null, int limit = 60)
    {
        var sql = $@"
            SELECT TOP ({limit}) c.MaTinNhan, c.MaNguoiDung, u.HoTen, c.NguoiGui, c.NoiDung,
                   c.MaSanPhamGoiY, sp.TenSanPham, sp.GiaBan, sp.Model3D, c.NgayGui
            FROM dbo.TinNhanChatbot c
            LEFT JOIN dbo.NguoiDung u ON u.MaNguoiDung = c.MaNguoiDung
            LEFT JOIN dbo.SanPham sp ON sp.MaSanPham = c.MaSanPhamGoiY
            WHERE (@Uid IS NULL OR c.MaNguoiDung = @Uid)
            ORDER BY c.NgayGui ASC, c.MaTinNhan ASC";
        return await _db.QueryAsync(sql, r => new TinNhanChatbot
        {
            MaTinNhan = r.GetInt64(0),
            MaNguoiDung = r.IsDBNull(1) ? null : r.GetInt32(1),
            TenNguoiDung = r.IsDBNull(2) ? "Khách vãng lai" : r.GetString(2),
            NguoiGui = r.GetString(3),
            NoiDung = r.GetString(4),
            MaSanPhamGoiY = r.IsDBNull(5) ? null : r.GetInt32(5),
            TenSanPhamGoiY = r.IsDBNull(6) ? null : r.GetString(6),
            GiaSanPhamGoiY = r.IsDBNull(7) ? null : r.GetDecimal(7),
            Model3DGoiY = r.IsDBNull(8) ? null : r.GetString(8),
            NgayGui = r.GetDateTime(9)
        }, new SqlParameter("@Uid", (object?)userId ?? DBNull.Value));
    }

    public async Task SaveChatMessageAsync(int? userId, string sender, string content, int? suggestedProductId = null)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("dbo.sp_LuuTinNhanChat", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@MaNguoiDung", (object?)userId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@NguoiGui", sender);
        cmd.Parameters.AddWithValue("@NoiDung", content.Trim());
        cmd.Parameters.AddWithValue("@MaSanPhamGoiY", (object?)suggestedProductId ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    // ==================== DASHBOARD STATS ====================
    public async Task<DashboardViewModel> BuildDashboardAsync(NguoiDung user)
    {
        var vm = new DashboardViewModel
        {
            CurrentUser = user,
            ThongBaos = await GetNotificationsAsync(user.MaNguoiDung, 8),
            TongSanPham = Convert.ToInt32(await _db.ExecuteScalarAsync("SELECT COUNT(*) FROM dbo.SanPham") ?? 0),
            TongDanhMuc = Convert.ToInt32(await _db.ExecuteScalarAsync("SELECT COUNT(*) FROM dbo.DanhMuc") ?? 0),
            TongNguoiDung = Convert.ToInt32(await _db.ExecuteScalarAsync("SELECT COUNT(*) FROM dbo.NguoiDung") ?? 0),
            TongDanhGia = Convert.ToInt32(await _db.ExecuteScalarAsync("SELECT COUNT(*) FROM dbo.DanhGia") ?? 0),
            SanPhamSapHet = (await GetProductsAsync()).Where(x => x.SoLuongTon <= 10).Take(5).ToList()
        };

        if (user.TenVaiTro == RoleNames.KhachHang)
        {
            var myOrders = await GetOrdersAsync(customerId: user.MaNguoiDung);
            vm.TongDonHang = myOrders.Count;
            vm.DonChoXuLy = myOrders.Count(o => o.TrangThaiDon < 4);
            vm.DoanhThuHoanThanh = myOrders.Where(o => o.TrangThaiDon == 4).Sum(o => o.TongTien);
            vm.DonHangGanDay = myOrders.Take(6).ToList();
            vm.VoucherCuaToi = await GetPromotionsAsync(customerId: user.MaNguoiDung, onlyValidForCustomer: true);
            vm.DanhMucs = await GetCategoriesAsync();
            vm.SanPhams = await GetProductsAsync(onlyActive: true);
        }
        else
        {
            var allOrders = await GetOrdersAsync();
            vm.TongDonHang = allOrders.Count;
            vm.DonChoXuLy = allOrders.Count(o => o.TrangThaiDon is 0 or 1 or 2);
            vm.DoanhThuHoanThanh = allOrders.Where(o => o.TrangThaiDon == 4).Sum(o => o.TongTien);
            vm.DonHangGanDay = allOrders.Take(6).ToList();
        }

        return vm;
    }
}
