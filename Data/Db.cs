using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;

namespace Website_BánNộiThất_XML.Data;

/// <summary>
/// Lớp truy cập CSDL dùng ADO.NET thuần (DbConnection, DbCommand, DataTable).
/// Hỗ trợ song song SQL Server và MySQL với parameterized query @ten.
/// </summary>
public class Db
{
    private readonly DbFactories _factories;

    public Db(DbFactories factories)
    {
        _factories = factories;
    }

    public DbConnection OpenConnection(DbKind kind = DbKind.SqlServer, bool serverLevel = false)
    {
        var factory = _factories.GetFactory(kind);
        var conn = factory.CreateConnection() ?? throw new InvalidOperationException("Không tạo được DbConnection.");
        conn.ConnectionString = serverLevel
            ? _factories.GetServerLevelConnectionString(kind)
            : _factories.GetConnectionString(kind);
        conn.Open();
        return conn;
    }

    public (bool ok, string? error) TryPing(DbKind kind = DbKind.SqlServer)
    {
        try
        {
            using var conn = OpenConnection(kind);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public DataTable Query(string sql, Dictionary<string, object?>? parameters = null, DbKind kind = DbKind.SqlServer)
    {
        using var conn = OpenConnection(kind);
        using var cmd = CreateCommand(conn, sql, parameters);
        using var reader = cmd.ExecuteReader();
        var dt = new DataTable();
        dt.Load(reader);
        return dt;
    }

    public int Execute(string sql, Dictionary<string, object?>? parameters = null, DbKind kind = DbKind.SqlServer)
    {
        using var conn = OpenConnection(kind);
        using var cmd = CreateCommand(conn, sql, parameters);
        return cmd.ExecuteNonQuery();
    }

    public object? Scalar(string sql, Dictionary<string, object?>? parameters = null, DbKind kind = DbKind.SqlServer)
    {
        using var conn = OpenConnection(kind);
        using var cmd = CreateCommand(conn, sql, parameters);
        var val = cmd.ExecuteScalar();
        return val == DBNull.Value ? null : val;
    }

    public int ExecuteInTx(DbConnection conn, DbTransaction tx, string sql, Dictionary<string, object?>? parameters = null)
    {
        using var cmd = CreateCommand(conn, sql, parameters, tx);
        return cmd.ExecuteNonQuery();
    }

    public object? ScalarInTx(DbConnection conn, DbTransaction tx, string sql, Dictionary<string, object?>? parameters = null)
    {
        using var cmd = CreateCommand(conn, sql, parameters, tx);
        var val = cmd.ExecuteScalar();
        return val == DBNull.Value ? null : val;
    }

    public DataTable QueryInTx(DbConnection conn, DbTransaction tx, string sql, Dictionary<string, object?>? parameters = null)
    {
        using var cmd = CreateCommand(conn, sql, parameters, tx);
        using var reader = cmd.ExecuteReader();
        var dt = new DataTable();
        dt.Load(reader);
        return dt;
    }

    public int RunScript(string scriptContent, DbKind kind = DbKind.SqlServer)
    {
        using var conn = OpenConnection(kind, serverLevel: true);
        if (kind == DbKind.SqlServer)
        {
            var batches = Regex.Split(scriptContent, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            int executed = 0;
            foreach (var batch in batches)
            {
                var trimmed = batch.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;
                using var cmd = conn.CreateCommand();
                cmd.CommandText = trimmed;
                cmd.CommandTimeout = 120;
                cmd.ExecuteNonQuery();
                executed++;
            }
            return executed;
        }
        else
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = scriptContent;
            cmd.CommandTimeout = 120;
            return cmd.ExecuteNonQuery();
        }
    }

    private static DbCommand CreateCommand(
        DbConnection conn,
        string sql,
        Dictionary<string, object?>? parameters,
        DbTransaction? tx = null)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = tx;
        if (parameters != null)
        {
            foreach (var kv in parameters)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = kv.Key.StartsWith('@') ? kv.Key : "@" + kv.Key;
                p.Value = kv.Value ?? DBNull.Value;
                cmd.Parameters.Add(p);
            }
        }
        return cmd;
    }
}
