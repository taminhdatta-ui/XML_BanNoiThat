using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.SqlClient;
using Nhom30_QuanLyBanNoiThat.Models;

namespace Nhom30_QuanLyBanNoiThat.Services;

public class AuthService
{
    private readonly SqlHelper _db;

    public AuthService(SqlHelper db)
    {
        _db = db;
    }

    public async Task<NguoiDung?> AuthenticateAsync(string email, string password)
    {
        const string sql = @"
            SELECT u.MaNguoiDung, u.MaVaiTro, r.TenVaiTro, u.Email, u.MatKhau,
                   u.HoTen, u.SoDienThoai, u.DiaChi, u.TrangThai,
                   kh.GioiTinh, nv.MaNhanVien, nv.ChucVu
            FROM dbo.NguoiDung u
            JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
            LEFT JOIN dbo.KhachHang kh ON kh.MaNguoiDung = u.MaNguoiDung
            LEFT JOIN dbo.NhanVien nv ON nv.MaNguoiDung = u.MaNguoiDung
            WHERE u.Email = @Email AND u.MatKhau = @MatKhau";

        return await _db.QuerySingleAsync(sql, reader => new NguoiDung
        {
            MaNguoiDung = reader.GetInt32(0),
            MaVaiTro = reader.GetInt32(1),
            TenVaiTro = reader.GetString(2),
            Email = reader.GetString(3),
            MatKhau = reader.GetString(4),
            HoTen = reader.GetString(5),
            SoDienThoai = reader.GetString(6),
            DiaChi = reader.IsDBNull(7) ? null : reader.GetString(7),
            TrangThai = reader.GetByte(8),
            GioiTinh = reader.IsDBNull(9) ? null : reader.GetString(9),
            MaNhanVien = reader.IsDBNull(10) ? null : reader.GetString(10),
            ChucVu = reader.IsDBNull(11) ? null : reader.GetString(11)
        },
        new SqlParameter("@Email", email.Trim()),
        new SqlParameter("@MatKhau", password));
    }

    public async Task<NguoiDung?> GetUserByIdAsync(int userId)
    {
        const string sql = @"
            SELECT u.MaNguoiDung, u.MaVaiTro, r.TenVaiTro, u.Email, u.MatKhau,
                   u.HoTen, u.SoDienThoai, u.DiaChi, u.TrangThai,
                   kh.GioiTinh, nv.MaNhanVien, nv.ChucVu
            FROM dbo.NguoiDung u
            JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
            LEFT JOIN dbo.KhachHang kh ON kh.MaNguoiDung = u.MaNguoiDung
            LEFT JOIN dbo.NhanVien nv ON nv.MaNguoiDung = u.MaNguoiDung
            WHERE u.MaNguoiDung = @Id";

        return await _db.QuerySingleAsync(sql, reader => new NguoiDung
        {
            MaNguoiDung = reader.GetInt32(0),
            MaVaiTro = reader.GetInt32(1),
            TenVaiTro = reader.GetString(2),
            Email = reader.GetString(3),
            MatKhau = reader.GetString(4),
            HoTen = reader.GetString(5),
            SoDienThoai = reader.GetString(6),
            DiaChi = reader.IsDBNull(7) ? null : reader.GetString(7),
            TrangThai = reader.GetByte(8),
            GioiTinh = reader.IsDBNull(9) ? null : reader.GetString(9),
            MaNhanVien = reader.IsDBNull(10) ? null : reader.GetString(10),
            ChucVu = reader.IsDBNull(11) ? null : reader.GetString(11)
        }, new SqlParameter("@Id", userId));
    }

    public async Task<int> RegisterCustomerAsync(RegisterViewModel model)
    {
        await using var conn = _db.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("dbo.sp_DangKyTaiKhoan", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@Email", model.Email.Trim());
        cmd.Parameters.AddWithValue("@MatKhau", model.MatKhau);
        cmd.Parameters.AddWithValue("@HoTen", model.HoTen.Trim());
        cmd.Parameters.AddWithValue("@SoDienThoai", model.SoDienThoai.Trim());
        cmd.Parameters.AddWithValue("@DiaChi", string.IsNullOrWhiteSpace(model.DiaChi) ? DBNull.Value : model.DiaChi.Trim());
        var outParam = new SqlParameter("@MaNguoiDung", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outParam);

        await cmd.ExecuteNonQueryAsync();
        int newId = (int)outParam.Value;

        if (!string.IsNullOrWhiteSpace(model.GioiTinh))
        {
            await _db.ExecuteAsync(
                "UPDATE dbo.KhachHang SET GioiTinh = @GT WHERE MaNguoiDung = @Id",
                new SqlParameter("@GT", model.GioiTinh),
                new SqlParameter("@Id", newId));
        }
        return newId;
    }

    public static ClaimsPrincipal BuildPrincipal(NguoiDung user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.TenVaiTro),
            new("RoleDisplay", RoleNames.ToDisplayName(user.TenVaiTro))
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    public static int GetCurrentUserId(ClaimsPrincipal user)
    {
        var val = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(val, out var id) ? id : 0;
    }
}
