using System.Data;
using System.Globalization;
using System.Xml.Linq;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Data;

/// <summary>
/// Chuyển đổi DataTable <-> XML bằng LINQ to XML, so sánh dữ liệu và Upsert giao dịch.
/// </summary>
public class TableService
{
    private readonly Db _db;

    public TableService(Db db)
    {
        _db = db;
    }

    public DataTable LoadTable(string tableName, DbKind kind = DbKind.SqlServer)
    {
        var def = TableDefs.Get(tableName);
        string cols = string.Join(", ", def.Columns);
        string sql = $"SELECT {cols} FROM {def.Name} ORDER BY {def.PrimaryKey}";
        var dt = _db.Query(sql, null, kind);
        dt.TableName = def.Name;
        return dt;
    }

    public XDocument ToXml(DataTable dt, TableDef def)
    {
        string rootName = def.Name + "s";
        var root = new XElement(rootName);

        foreach (DataRow row in dt.Rows)
        {
            var item = new XElement(def.Name);
            if (dt.Columns.Contains(def.PrimaryKey) && row[def.PrimaryKey] != DBNull.Value)
            {
                item.SetAttributeValue(def.PrimaryKey, FormatValue(row[def.PrimaryKey]));
            }

            foreach (var col in def.Columns)
            {
                if (col.Equals(def.PrimaryKey, StringComparison.OrdinalIgnoreCase)) continue;
                if (!dt.Columns.Contains(col)) continue;
                var val = row[col] == DBNull.Value ? "" : FormatValue(row[col]);
                item.Add(new XElement(col, val));
            }
            root.Add(item);
        }

        return new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
    }

    public DataTable XmlToDataTable(XDocument doc, TableDef def)
    {
        var dt = new DataTable(def.Name);
        foreach (var col in def.Columns)
        {
            dt.Columns.Add(col, typeof(string));
        }

        var items = doc.Descendants(def.Name);
        foreach (var item in items)
        {
            var row = dt.NewRow();
            foreach (var col in def.Columns)
            {
                var attr = item.Attribute(col);
                var elem = item.Element(col);
                row[col] = attr?.Value ?? elem?.Value ?? "";
            }
            dt.Rows.Add(row);
        }
        return dt;
    }

    public List<SyncDiffRow> Compare(DataTable source, DataTable target, TableDef def)
    {
        var targetByKey = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
        foreach (DataRow tr in target.Rows)
        {
            var key = FormatValue(tr[def.PrimaryKey]);
            targetByKey[key] = tr;
        }

        var diffs = new List<SyncDiffRow>();
        foreach (DataRow sr in source.Rows)
        {
            var key = FormatValue(sr[def.PrimaryKey]);
            var name = !string.IsNullOrEmpty(def.DisplayNameColumn) && source.Columns.Contains(def.DisplayNameColumn)
                ? FormatValue(sr[def.DisplayNameColumn])
                : key;

            if (!targetByKey.TryGetValue(key, out var tr))
            {
                diffs.Add(new SyncDiffRow
                {
                    Key = key,
                    Name = name,
                    Action = "ThemMoi",
                    Detail = "Chưa có ở CSDL đích — sẽ thêm mới"
                });
                continue;
            }

            var changedCols = new List<string>();
            foreach (var col in def.Columns)
            {
                if (col.Equals(def.PrimaryKey, StringComparison.OrdinalIgnoreCase)) continue;
                if (!source.Columns.Contains(col) || !target.Columns.Contains(col)) continue;
                var sv = NormalizeForCompare(sr[col]);
                var tv = NormalizeForCompare(tr[col]);
                if (!string.Equals(sv, tv, StringComparison.Ordinal))
                {
                    changedCols.Add($"{col}: '{tv}' → '{sv}'");
                }
            }

            if (changedCols.Count > 0)
            {
                diffs.Add(new SyncDiffRow
                {
                    Key = key,
                    Name = name,
                    Action = "CapNhat",
                    Detail = string.Join("; ", changedCols.Take(3)) + (changedCols.Count > 3 ? $" (+{changedCols.Count - 3} cột)" : "")
                });
            }
            else
            {
                diffs.Add(new SyncDiffRow
                {
                    Key = key,
                    Name = name,
                    Action = "BoQua",
                    Detail = "Dữ liệu đã khớp"
                });
            }
        }

        return diffs;
    }

    public (int added, int updated, int skipped, List<string> errors) Upsert(DbKind kind, TableDef def, DataTable rows)
    {
        int added = 0, updated = 0, skipped = 0;
        var errors = new List<string>();

        using var conn = _db.OpenConnection(kind);
        using var tx = conn.BeginTransaction();

        bool identityEnabled = false;
        try
        {
            for (int i = 0; i < rows.Rows.Count; i++)
            {
                var row = rows.Rows[i];
                try
                {
                    var keyRaw = row[def.PrimaryKey]?.ToString()?.Trim();
                    bool hasKey = int.TryParse(keyRaw, out int keyInt) && keyInt > 0;

                    bool exists = false;
                    if (hasKey)
                    {
                        var countObj = _db.ScalarInTx(
                            conn, tx,
                            $"SELECT COUNT(1) FROM {def.Name} WHERE {def.PrimaryKey} = @pk",
                            new Dictionary<string, object?> { ["@pk"] = keyInt });
                        exists = Convert.ToInt32(countObj) > 0;
                    }

                    if (exists)
                    {
                        var nonPkCols = def.Columns.Where(c => !c.Equals(def.PrimaryKey, StringComparison.OrdinalIgnoreCase)).ToList();
                        var setClause = string.Join(", ", nonPkCols.Select(c => $"{c} = @{c}"));
                        var sql = $"UPDATE {def.Name} SET {setClause} WHERE {def.PrimaryKey} = @{def.PrimaryKey}";
                        var p = BuildParams(def, row, includePk: true);

                        // Kiểm tra có thay đổi thật không trước khi đếm
                        var existingDt = _db.QueryInTx(
                            conn, tx,
                            $"SELECT {string.Join(", ", def.Columns)} FROM {def.Name} WHERE {def.PrimaryKey} = @pk",
                            new Dictionary<string, object?> { ["@pk"] = keyInt });

                        if (existingDt.Rows.Count > 0 && IsSameRow(existingDt.Rows[0], row, def))
                        {
                            skipped++;
                            continue;
                        }

                        _db.ExecuteInTx(conn, tx, sql, p);
                        updated++;
                    }
                    else
                    {
                        if (hasKey && def.HasIdentity)
                        {
                            if (kind == DbKind.SqlServer && !identityEnabled)
                            {
                                _db.ExecuteInTx(conn, tx, $"SET IDENTITY_INSERT {def.Name} ON;");
                                identityEnabled = true;
                            }

                            var cols = string.Join(", ", def.Columns);
                            var vals = string.Join(", ", def.Columns.Select(c => "@" + c));
                            var sql = $"INSERT INTO {def.Name} ({cols}) VALUES ({vals})";
                            _db.ExecuteInTx(conn, tx, sql, BuildParams(def, row, includePk: true));
                            added++;
                        }
                        else
                        {
                            var nonPkCols = def.Columns.Where(c => !c.Equals(def.PrimaryKey, StringComparison.OrdinalIgnoreCase)).ToList();
                            var cols = string.Join(", ", nonPkCols);
                            var vals = string.Join(", ", nonPkCols.Select(c => "@" + c));
                            var sql = $"INSERT INTO {def.Name} ({cols}) VALUES ({vals})";
                            _db.ExecuteInTx(conn, tx, sql, BuildParams(def, row, includePk: false));
                            added++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"Dòng {i + 1}: {ex.Message}");
                }
            }

            if (kind == DbKind.SqlServer && identityEnabled)
            {
                _db.ExecuteInTx(conn, tx, $"SET IDENTITY_INSERT {def.Name} OFF;");
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return (added, updated, skipped, errors);
    }

    private static bool IsSameRow(DataRow dbRow, DataRow xmlRow, TableDef def)
    {
        foreach (var col in def.Columns)
        {
            if (col.Equals(def.PrimaryKey, StringComparison.OrdinalIgnoreCase)) continue;
            var a = NormalizeForCompare(dbRow[col]);
            var b = NormalizeForCompare(xmlRow.Table.Columns.Contains(col) ? xmlRow[col] : "");
            if (!string.Equals(a, b, StringComparison.Ordinal)) return false;
        }
        return true;
    }

    private static Dictionary<string, object?> BuildParams(TableDef def, DataRow row, bool includePk)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var col in def.Columns)
        {
            if (!includePk && col.Equals(def.PrimaryKey, StringComparison.OrdinalIgnoreCase)) continue;
            var raw = row.Table.Columns.Contains(col) ? row[col] : DBNull.Value;
            dict["@" + col] = ConvertParamValue(col, raw);
        }
        return dict;
    }

    private static object? ConvertParamValue(string col, object? raw)
    {
        if (raw == null || raw == DBNull.Value) return null;
        var s = raw.ToString()?.Trim();
        if (string.IsNullOrEmpty(s))
        {
            if (col is "MoTa" or "HinhAnh" or "Model3D" or "ChatLieu" or "KichThuoc" or "MauSac" or "Email" or "DiaChi")
                return null;
            return "";
        }

        if (col is "MaDanhMuc" or "MaSanPham" or "MaKhachHang" or "MaDonHang" or "MaChiTiet" or "MaTaiKhoan" or "SoLuongTon" or "SoLuong")
        {
            if (int.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out int iv)) return iv;
        }
        if (col is "GiaBan" or "TongTien" or "DonGia" or "ThanhTien")
        {
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal dv)) return dv;
        }
        if (col is "NgayDat")
        {
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime dt)) return dt;
            if (DateTime.TryParse(s, out dt)) return dt;
        }
        return s;
    }

    private static string FormatValue(object? val)
    {
        if (val == null || val == DBNull.Value) return "";
        if (val is DateTime dt) return dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        if (val is decimal dec) return dec.ToString("0.##", CultureInfo.InvariantCulture);
        return Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
    }

    private static string NormalizeForCompare(object? val)
    {
        var s = FormatValue(val).Trim();
        if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
        {
            return d.ToString("0.##", CultureInfo.InvariantCulture);
        }
        return s;
    }
}
