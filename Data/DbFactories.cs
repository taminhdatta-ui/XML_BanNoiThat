using System.Data.Common;
using Microsoft.Data.SqlClient;
using MySqlConnector;

namespace Website_BánNộiThất_XML.Data;

public enum DbKind
{
    SqlServer,
    MySql
}

public class DbFactories
{
    private readonly IConfiguration _config;

    public DbFactories(IConfiguration config)
    {
        _config = config;
    }

    public DbProviderFactory GetFactory(DbKind kind) => kind switch
    {
        DbKind.SqlServer => SqlClientFactory.Instance,
        DbKind.MySql => MySqlConnectorFactory.Instance,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public string GetConnectionString(DbKind kind)
    {
        var key = kind == DbKind.SqlServer ? "Database:SqlServer" : "Database:MySql";
        return _config[key] ?? throw new InvalidOperationException($"Thiếu chuỗi kết nối {key} trong appsettings.json");
    }

    public string GetServerLevelConnectionString(DbKind kind)
    {
        var raw = GetConnectionString(kind);
        if (kind == DbKind.SqlServer)
        {
            var builder = new SqlConnectionStringBuilder(raw)
            {
                InitialCatalog = "master"
            };
            return builder.ConnectionString;
        }
        else
        {
            var builder = new MySqlConnectionStringBuilder(raw)
            {
                Database = ""
            };
            return builder.ConnectionString;
        }
    }
}
