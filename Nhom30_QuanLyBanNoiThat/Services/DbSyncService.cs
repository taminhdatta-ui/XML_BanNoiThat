using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using MySqlConnector;
using Nhom30_QuanLyBanNoiThat.Models;

namespace Nhom30_QuanLyBanNoiThat.Services;

public class DbSyncService
{
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public static readonly string[] SyncTables =
    [
        "DanhMuc", "SanPham", "KhuyenMai", "DonHang", "ChiTietDonHang"
    ];

    private sealed record SyncTableDef(string TableName, string KeyColumn, string DisplayColumn, string[] Columns);

    private static readonly Dictionary<string, SyncTableDef> TableDefs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DanhMuc"] = new("DanhMuc", "MaDanhMuc", "TenDanhMuc",
            ["MaDanhMuc", "TenDanhMuc", "MoTa"]),
        ["SanPham"] = new("SanPham", "MaSanPham", "TenSanPham",
            ["MaSanPham", "MaDanhMuc", "TenSanPham", "MoTa", "HinhAnhChinh", "Model3D", "GiaBan", "SoLuongTon", "TrangThai"]),
        ["KhuyenMai"] = new("KhuyenMai", "MaKhuyenMai", "MaCode",
            ["MaKhuyenMai", "MaKhachHang", "MaCode", "MoTa", "LoaiGiam", "GiaTriGiam", "NgayKetThuc"]),
        ["DonHang"] = new("DonHang", "MaDonHang", "TenNguoiNhan",
            ["MaDonHang", "MaKhachHang", "MaKhuyenMai", "MaNhanVienGiao", "TenNguoiNhan", "SdtNguoiNhan", "DiaChiGiaoHang", "TongTien", "TrangThaiDon", "NgayTao"]),
        ["ChiTietDonHang"] = new("ChiTietDonHang", "MaChiTietDon", "MaSanPham",
            ["MaChiTietDon", "MaDonHang", "MaSanPham", "SoLuong", "DonGia"])
    };

    public DbSyncService(IConfiguration config, IWebHostEnvironment env)
    {
        _config = config;
        _env = env;
    }

    public SqlConnectionStringBuilder GetDefaultSqlBuilder()
    {
        var raw = _config.GetConnectionString("DefaultConnection")
                  ?? "Server=.;Database=NguyenPhatFurniture_XML;Trusted_Connection=True;TrustServerCertificate=True;";
        return new SqlConnectionStringBuilder(raw);
    }

    public MySqlConnectionStringBuilder GetDefaultMySqlBuilder()
    {
        var raw = _config.GetConnectionString("MySqlConnection")
                  ?? "Server=localhost;Port=3306;Database=nguyenphat_furniture_xml;Uid=root;Pwd=;";
        return new MySqlConnectionStringBuilder(raw);
    }

    public static string BuildSqlConnectionString(string server, string database, bool useWindowsAuth, string? user, string? password)
    {
        var b = new SqlConnectionStringBuilder
        {
            DataSource = string.IsNullOrWhiteSpace(server) ? "." : server.Trim(),
            InitialCatalog = string.IsNullOrWhiteSpace(database) ? "NguyenPhatFurniture_XML" : database.Trim(),
            TrustServerCertificate = true,
            IntegratedSecurity = useWindowsAuth
        };
        if (!useWindowsAuth)
        {
            b.UserID = string.IsNullOrWhiteSpace(user) ? "sa" : user.Trim();
            b.Password = password ?? "";
        }
        return b.ConnectionString;
    }

    public static string BuildMySqlConnectionString(string server, int port, string database, string user, string password)
    {
        var b = new MySqlConnectionStringBuilder
        {
            Server = string.IsNullOrWhiteSpace(server) ? "localhost" : server.Trim(),
            Port = (uint)(port <= 0 ? 3306 : port),
            Database = string.IsNullOrWhiteSpace(database) ? "nguyenphat_furniture_xml" : database.Trim(),
            UserID = string.IsNullOrWhiteSpace(user) ? "root" : user.Trim(),
            Password = password ?? "",
            CharacterSet = "utf8mb4",
            AllowUserVariables = true
        };
        return b.ConnectionString;
    }

    public async Task<(bool Ok, string Message)> TestSqlConnectionAsync(string sqlConnStr)
    {
        try
        {
            var b = new SqlConnectionStringBuilder(sqlConnStr);
            await using var conn = new SqlConnection(sqlConnStr);
            await conn.OpenAsync();
            await using var cmd = new SqlCommand("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';", conn);
            var cnt = Convert.ToInt32(await cmd.ExecuteScalarAsync() ?? 0);
            return (true, $"Kết nối SQL Server ({b.DataSource} / {b.InitialCatalog}) thành công! Hiện có {cnt} bảng.");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể kết nối SQL Server: {ex.Message}");
        }
    }

    public async Task<(bool Ok, string Message)> TestMySqlConnectionAsync(string mySqlConnStr)
    {
        try
        {
            var b = new MySqlConnectionStringBuilder(mySqlConnStr);
            var dbName = b.Database;
            b.Database = "";
            await using var conn = new MySqlConnection(b.ConnectionString);
            await conn.OpenAsync();
            await using var cmd = new MySqlCommand("SELECT VERSION();", conn);
            var version = (await cmd.ExecuteScalarAsync())?.ToString() ?? "MySQL";

            await using var chk = new MySqlCommand("SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = @Db;", conn);
            chk.Parameters.AddWithValue("@Db", dbName);
            var exists = await chk.ExecuteScalarAsync() != null;
            return (true, $"Kết nối MySQL ({b.Server}:{b.Port} • {version}) thành công! Database '{dbName}': {(exists ? "Đã tồn tại" : "Chưa khởi tạo — hãy bấm 'Tạo bảng MySQL'")}.");
        }
        catch (Exception ex)
        {
            return (false, $"Không thể kết nối MySQL: {ex.Message}");
        }
    }

    public async Task<(bool Ok, string Message)> InitializeMySqlSchemaAsync(string mySqlConnStr)
    {
        try
        {
            var b = new MySqlConnectionStringBuilder(mySqlConnStr);
            var dbName = string.IsNullOrWhiteSpace(b.Database) ? "nguyenphat_furniture_xml" : b.Database;
            b.Database = "";

            await using var rootConn = new MySqlConnection(b.ConnectionString);
            await rootConn.OpenAsync();
            await using (var createDb = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{dbName.Replace("`", "")}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", rootConn))
            {
                await createDb.ExecuteNonQueryAsync();
            }

            b.Database = dbName;
            await using var conn = new MySqlConnection(b.ConnectionString);
            await conn.OpenAsync();

            var ddl = @"
                CREATE TABLE IF NOT EXISTS `DanhMuc` (
                    `MaDanhMuc` INT NOT NULL AUTO_INCREMENT,
                    `TenDanhMuc` VARCHAR(100) NOT NULL,
                    `MoTa` VARCHAR(500) NULL,
                    PRIMARY KEY (`MaDanhMuc`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

                CREATE TABLE IF NOT EXISTS `SanPham` (
                    `MaSanPham` INT NOT NULL AUTO_INCREMENT,
                    `MaDanhMuc` INT NOT NULL,
                    `TenSanPham` VARCHAR(200) NOT NULL,
                    `MoTa` TEXT NULL,
                    `HinhAnhChinh` VARCHAR(500) NULL,
                    `Model3D` VARCHAR(500) NULL,
                    `GiaBan` DECIMAL(18,2) NOT NULL DEFAULT 0,
                    `SoLuongTon` INT NOT NULL DEFAULT 0,
                    `TrangThai` TINYINT NOT NULL DEFAULT 1,
                    PRIMARY KEY (`MaSanPham`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

                CREATE TABLE IF NOT EXISTS `KhuyenMai` (
                    `MaKhuyenMai` INT NOT NULL AUTO_INCREMENT,
                    `MaKhachHang` INT NULL,
                    `MaCode` VARCHAR(30) NOT NULL,
                    `MoTa` VARCHAR(300) NULL,
                    `LoaiGiam` VARCHAR(10) NOT NULL,
                    `GiaTriGiam` DECIMAL(18,2) NOT NULL,
                    `NgayKetThuc` DATETIME NOT NULL,
                    PRIMARY KEY (`MaKhuyenMai`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

                CREATE TABLE IF NOT EXISTS `DonHang` (
                    `MaDonHang` INT NOT NULL AUTO_INCREMENT,
                    `MaKhachHang` INT NOT NULL,
                    `MaKhuyenMai` INT NULL,
                    `MaNhanVienGiao` INT NULL,
                    `TenNguoiNhan` VARCHAR(100) NOT NULL,
                    `SdtNguoiNhan` VARCHAR(15) NOT NULL,
                    `DiaChiGiaoHang` VARCHAR(500) NOT NULL,
                    `TongTien` DECIMAL(18,2) NOT NULL,
                    `TrangThaiDon` TINYINT NOT NULL DEFAULT 0,
                    `NgayTao` DATETIME NOT NULL,
                    PRIMARY KEY (`MaDonHang`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

                CREATE TABLE IF NOT EXISTS `ChiTietDonHang` (
                    `MaChiTietDon` INT NOT NULL AUTO_INCREMENT,
                    `MaDonHang` INT NOT NULL,
                    `MaSanPham` INT NOT NULL,
                    `SoLuong` INT NOT NULL,
                    `DonGia` DECIMAL(18,2) NOT NULL,
                    PRIMARY KEY (`MaChiTietDon`)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;";

            await using var cmd = new MySqlCommand(ddl, conn);
            await cmd.ExecuteNonQueryAsync();
            return (true, $"Đã khởi tạo database '{dbName}' và 5 bảng đồng bộ trên MySQL thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi khởi tạo schema MySQL: {ex.Message}");
        }
    }

    public async Task<SyncResultViewModel> RunSyncAsync(string tableName, string direction, bool execute, string sqlConnStr, string mySqlConnStr)
    {
        if (!TableDefs.TryGetValue(tableName, out var def))
        {
            tableName = "SanPham";
            def = TableDefs[tableName];
        }

        bool reverse = string.Equals(direction, "MySqlToSql", StringComparison.OrdinalIgnoreCase);
        var sbSql = new SqlConnectionStringBuilder(sqlConnStr);
        var sbMy = new MySqlConnectionStringBuilder(mySqlConnStr);

        var vm = new SyncResultViewModel
        {
            TableName = def.TableName,
            Direction = reverse ? "MySqlToSql" : "SqlToMySql",
            SourceDb = reverse ? "MySQL" : "SQL Server",
            TargetDb = reverse ? "SQL Server" : "MySQL",
            SqlServer = sbSql.DataSource,
            SqlDatabase = sbSql.InitialCatalog,
            SqlUseWindowsAuth = sbSql.IntegratedSecurity,
            SqlUser = sbSql.UserID,
            SqlPassword = sbSql.Password,
            MySqlServer = sbMy.Server,
            MySqlPort = (int)sbMy.Port,
            MySqlDatabase = sbMy.Database,
            MySqlUser = sbMy.UserID,
            MySqlPassword = sbMy.Password
        };

        var sw = Stopwatch.StartNew();
        try
        {
            vm.Logs.Add($"[1/4] Đọc dữ liệu bảng '{def.TableName}' từ {vm.SourceDb}...");
            var sourceRows = reverse
                ? await LoadFromMySqlAsync(def, mySqlConnStr)
                : await LoadFromSqlServerAsync(def, sqlConnStr);
            vm.Logs.Add($"      → Đã đọc {sourceRows.Count} bản ghi từ {vm.SourceDb}.");

            vm.Logs.Add("[2/4] Xuất dữ liệu ra tệp XML trung gian...");
            var xmlDoc = BuildXml(def, sourceRows);
            var syncDir = Path.Combine(_env.ContentRootPath, "App_Data", "Sync");
            Directory.CreateDirectory(syncDir);
            var midPath = Path.Combine(syncDir, $"Sync_{def.TableName}_{vm.Direction}.xml");
            xmlDoc.Save(midPath);
            vm.IntermediateXmlPath = Path.GetRelativePath(_env.ContentRootPath, midPath);
            vm.IntermediateXmlPreview = xmlDoc.Declaration + Environment.NewLine + xmlDoc.ToString();
            vm.Logs.Add($"      → Đã lưu tệp XML trung gian: {vm.IntermediateXmlPath}");

            vm.Logs.Add($"[3/4] Đọc tệp XML trung gian & đối chiếu với {vm.TargetDb}...");
            var parsedDoc = XDocument.Load(midPath);
            var xmlRows = ParseXml(def, parsedDoc);
            var targetRows = reverse
                ? await LoadFromSqlServerAsync(def, sqlConnStr)
                : await LoadFromMySqlAsync(def, mySqlConnStr);

            vm.Diffs = CompareRows(def, xmlRows, targetRows);
            vm.AddedCount = vm.Diffs.Count(d => d.Action == "ThemMoi");
            vm.UpdatedCount = vm.Diffs.Count(d => d.Action == "CapNhat");
            vm.SkippedCount = vm.Diffs.Count(d => d.Action == "BoQua");
            vm.Logs.Add($"      → Đối chiếu: +{vm.AddedCount} thêm mới, ~{vm.UpdatedCount} cập nhật, ={vm.SkippedCount} bỏ qua.");

            if (execute)
            {
                vm.Logs.Add($"[4/4] Ghi dữ liệu từ XML vào {vm.TargetDb}...");
                if (reverse)
                    await UpsertToSqlServerAsync(def, xmlRows, targetRows, sqlConnStr);
                else
                    await UpsertToMySqlAsync(def, xmlRows, mySqlConnStr);

                vm.Executed = true;
                vm.Logs.Add($"      → Đồng bộ hoàn tất! Thêm mới: {vm.AddedCount}, Cập nhật: {vm.UpdatedCount}, Bỏ qua: {vm.SkippedCount}.");
            }
            else
            {
                vm.Logs.Add($"[4/4] Đang ở chế độ Xem trước (Preview) — chưa ghi vào {vm.TargetDb}.");
            }
        }
        catch (Exception ex)
        {
            vm.Error = ex.Message;
            vm.Logs.Add($"[LỖI] {ex.Message}");
        }
        finally
        {
            sw.Stop();
            vm.ElapsedMs = sw.ElapsedMilliseconds;
        }

        return vm;
    }

    private static async Task<List<Dictionary<string, object?>>> LoadFromSqlServerAsync(SyncTableDef def, string sqlConnStr)
    {
        var rows = new List<Dictionary<string, object?>>();
        var cols = string.Join(", ", def.Columns.Select(c => $"[{c}]"));
        var sql = $"SELECT {cols} FROM dbo.[{def.TableName}] ORDER BY [{def.KeyColumn}]";

        await using var conn = new SqlConnection(sqlConnStr);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < def.Columns.Length; i++)
                row[def.Columns[i]] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    private static async Task<List<Dictionary<string, object?>>> LoadFromMySqlAsync(SyncTableDef def, string mySqlConnStr)
    {
        var rows = new List<Dictionary<string, object?>>();
        var cols = string.Join(", ", def.Columns.Select(c => $"`{c}`"));
        var sql = $"SELECT {cols} FROM `{def.TableName}` ORDER BY `{def.KeyColumn}`;";

        await using var conn = new MySqlConnection(mySqlConnStr);
        await conn.OpenAsync();
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < def.Columns.Length; i++)
                row[def.Columns[i]] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return rows;
    }

    private static XDocument BuildXml(SyncTableDef def, List<Dictionary<string, object?>> rows)
    {
        var root = new XElement(def.TableName + "List",
            new XAttribute("exportedAt", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")));

        foreach (var r in rows)
        {
            var item = new XElement(def.TableName);
            foreach (var col in def.Columns)
            {
                var val = r[col];
                string text = val switch
                {
                    null => "",
                    DateTime dt => dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                    decimal d => d.ToString(CultureInfo.InvariantCulture),
                    IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                    _ => val.ToString() ?? ""
                };
                item.Add(new XElement(col, new XAttribute("isNull", val == null), text));
            }
            root.Add(item);
        }

        return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
    }

    private static List<Dictionary<string, string?>> ParseXml(SyncTableDef def, XDocument doc)
    {
        var list = new List<Dictionary<string, string?>>();
        if (doc.Root == null) return list;

        foreach (var el in doc.Root.Elements(def.TableName))
        {
            var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var col in def.Columns)
            {
                var child = el.Element(col);
                bool isNull = child?.Attribute("isNull")?.Value == "true";
                row[col] = isNull ? null : child?.Value;
            }
            list.Add(row);
        }
        return list;
    }

    private static List<SyncDiffItem> CompareRows(
        SyncTableDef def,
        List<Dictionary<string, string?>> sourceRows,
        List<Dictionary<string, object?>> targetRows)
    {
        var targetMap = targetRows.ToDictionary(
            r => Convert.ToString(r[def.KeyColumn], CultureInfo.InvariantCulture) ?? "",
            r => r);

        var diffs = new List<SyncDiffItem>();
        foreach (var s in sourceRows)
        {
            var key = s[def.KeyColumn] ?? "";
            var name = s[def.DisplayColumn] ?? $"#{key}";
            if (!targetMap.TryGetValue(key, out var t))
            {
                diffs.Add(new SyncDiffItem { Key = key, Name = name, Action = "ThemMoi", Detail = "Chưa có ở CSDL đích" });
                continue;
            }

            var changedCols = new List<string>();
            foreach (var col in def.Columns)
            {
                if (col.Equals(def.KeyColumn, StringComparison.OrdinalIgnoreCase)) continue;
                var sv = NormalizeValue(s[col]);
                var tv = NormalizeValue(t[col]);
                if (!string.Equals(sv, tv, StringComparison.Ordinal))
                    changedCols.Add(col);
            }

            if (changedCols.Count > 0)
                diffs.Add(new SyncDiffItem { Key = key, Name = name, Action = "CapNhat", Detail = "Khác: " + string.Join(", ", changedCols) });
            else
                diffs.Add(new SyncDiffItem { Key = key, Name = name, Action = "BoQua", Detail = "Dữ liệu đã khớp" });
        }
        return diffs;
    }

    private static string NormalizeValue(object? val)
    {
        if (val == null || val == DBNull.Value) return "";
        if (val is DateTime dt) return dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        if (val is decimal d) return d.ToString("0.##", CultureInfo.InvariantCulture);
        var str = val.ToString() ?? "";
        if (decimal.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedDec))
            return parsedDec.ToString("0.##", CultureInfo.InvariantCulture);
        if (DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
            return parsedDt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        return str.Trim();
    }

    private static async Task UpsertToMySqlAsync(SyncTableDef def, List<Dictionary<string, string?>> rows, string mySqlConnStr)
    {
        await using var conn = new MySqlConnection(mySqlConnStr);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            var colList = string.Join(", ", def.Columns.Select(c => $"`{c}`"));
            var paramList = string.Join(", ", def.Columns.Select(c => $"@{c}"));
            var updateList = string.Join(", ", def.Columns
                .Where(c => !c.Equals(def.KeyColumn, StringComparison.OrdinalIgnoreCase))
                .Select(c => $"`{c}` = VALUES(`{c}`)"));

            var sql = $"INSERT INTO `{def.TableName}` ({colList}) VALUES ({paramList}) ON DUPLICATE KEY UPDATE {updateList};";

            foreach (var row in rows)
            {
                await using var cmd = new MySqlCommand(sql, conn, tx);
                foreach (var col in def.Columns)
                {
                    cmd.Parameters.AddWithValue("@" + col, ConvertParameterValue(col, row[col]));
                }
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task UpsertToSqlServerAsync(
        SyncTableDef def, List<Dictionary<string, string?>> rows, List<Dictionary<string, object?>> targetRows, string sqlConnStr)
    {
        var existingKeys = targetRows
            .Select(r => Convert.ToString(r[def.KeyColumn], CultureInfo.InvariantCulture) ?? "")
            .ToHashSet();

        await using var conn = new SqlConnection(sqlConnStr);
        await conn.OpenAsync();
        await using var tx = conn.BeginTransaction();
        try
        {
            var nonKeyCols = def.Columns.Where(c => !c.Equals(def.KeyColumn, StringComparison.OrdinalIgnoreCase)).ToList();
            var updateSet = string.Join(", ", nonKeyCols.Select(c => $"[{c}] = @{c}"));
            var updateSql = $"UPDATE dbo.[{def.TableName}] SET {updateSet} WHERE [{def.KeyColumn}] = @{def.KeyColumn};";

            var allCols = string.Join(", ", def.Columns.Select(c => $"[{c}]"));
            var allParams = string.Join(", ", def.Columns.Select(c => $"@{c}"));
            var insertSql = $"INSERT INTO dbo.[{def.TableName}] ({allCols}) VALUES ({allParams});";

            bool hasNewInserts = rows.Any(r => !existingKeys.Contains(r[def.KeyColumn] ?? ""));
            if (hasNewInserts)
            {
                await using var onCmd = new SqlCommand($"SET IDENTITY_INSERT dbo.[{def.TableName}] ON;", conn, tx);
                await onCmd.ExecuteNonQueryAsync();
            }

            try
            {
                foreach (var row in rows)
                {
                    var key = row[def.KeyColumn] ?? "";
                    var sql = existingKeys.Contains(key) ? updateSql : insertSql;
                    await using var cmd = new SqlCommand(sql, conn, tx);
                    foreach (var col in def.Columns)
                    {
                        cmd.Parameters.AddWithValue("@" + col, ConvertParameterValue(col, row[col]));
                    }
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            finally
            {
                if (hasNewInserts)
                {
                    await using var offCmd = new SqlCommand($"SET IDENTITY_INSERT dbo.[{def.TableName}] OFF;", conn, tx);
                    await offCmd.ExecuteNonQueryAsync();
                }
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static object ConvertParameterValue(string colName, string? raw)
    {
        if (raw == null) return DBNull.Value;
        if (colName.StartsWith("Ma", StringComparison.OrdinalIgnoreCase) && colName != "MaCode")
            return int.Parse(raw, CultureInfo.InvariantCulture);
        if (colName is "SoLuong" or "SoLuongTon")
            return int.Parse(raw, CultureInfo.InvariantCulture);
        if (colName is "TrangThai" or "TrangThaiDon")
            return byte.Parse(raw, CultureInfo.InvariantCulture);
        if (colName is "GiaBan" or "GiaTriGiam" or "TongTien" or "DonGia")
            return decimal.Parse(raw, CultureInfo.InvariantCulture);
        if (colName is "NgayKetThuc" or "NgayTao")
            return DateTime.Parse(raw, CultureInfo.InvariantCulture);
        return raw;
    }
}
