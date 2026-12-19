using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize(Roles = "QuanTri")]
public class SyncController : Controller
{
    private const string SessionSqlKey = "NP_SQL_CONN";
    private const string SessionMySqlKey = "NP_MYSQL_CONN";
    private readonly DbSyncService _sync;

    public SyncController(DbSyncService sync)
    {
        _sync = sync;
    }

    private string GetCurrentSqlConnStr()
    {
        var saved = HttpContext.Session.GetString(SessionSqlKey);
        if (!string.IsNullOrWhiteSpace(saved)) return saved;
        return _sync.GetDefaultSqlBuilder().ConnectionString;
    }

    private string GetCurrentMySqlConnStr()
    {
        var saved = HttpContext.Session.GetString(SessionMySqlKey);
        if (!string.IsNullOrWhiteSpace(saved)) return saved;
        return _sync.GetDefaultMySqlBuilder().ConnectionString;
    }

    public async Task<IActionResult> Index(string table = "SanPham", string direction = "SqlToMySql")
    {
        var vm = await _sync.RunSyncAsync(table, direction, execute: false, GetCurrentSqlConnStr(), GetCurrentMySqlConnStr());
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfigureConnections(
        string sqlServer, string sqlDatabase, bool sqlUseWindowsAuth, string? sqlUser, string? sqlPassword,
        string mySqlServer, int mySqlPort, string mySqlDatabase, string mySqlUser, string? mySqlPassword,
        string actionType = "testBoth", string table = "SanPham", string direction = "SqlToMySql")
    {
        var sqlConn = DbSyncService.BuildSqlConnectionString(sqlServer, sqlDatabase, sqlUseWindowsAuth, sqlUser, sqlPassword);
        var mySqlConn = DbSyncService.BuildMySqlConnectionString(mySqlServer, mySqlPort, mySqlDatabase, mySqlUser, mySqlPassword ?? "");

        HttpContext.Session.SetString(SessionSqlKey, sqlConn);
        HttpContext.Session.SetString(SessionMySqlKey, mySqlConn);

        if (actionType == "testSql")
        {
            var (ok, msg) = await _sync.TestSqlConnectionAsync(sqlConn);
            TempData[ok ? "Success" : "Error"] = msg;
        }
        else if (actionType == "testMySql")
        {
            var (ok, msg) = await _sync.TestMySqlConnectionAsync(mySqlConn);
            TempData[ok ? "Success" : "Error"] = msg;
        }
        else if (actionType == "initMySql")
        {
            var (ok, msg) = await _sync.InitializeMySqlSchemaAsync(mySqlConn);
            TempData[ok ? "Success" : "Error"] = msg;
        }
        else
        {
            var (okSql, msgSql) = await _sync.TestSqlConnectionAsync(sqlConn);
            var (okMy, msgMy) = await _sync.TestMySqlConnectionAsync(mySqlConn);
            if (okSql && okMy)
                TempData["Success"] = $"{msgSql} | {msgMy}";
            else
                TempData["Error"] = $"SQL Server: {msgSql} | MySQL: {msgMy}";
        }

        return RedirectToAction(nameof(Index), new { table, direction });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Execute(string table = "SanPham", string direction = "SqlToMySql")
    {
        var vm = await _sync.RunSyncAsync(table, direction, execute: true, GetCurrentSqlConnStr(), GetCurrentMySqlConnStr());
        return View(nameof(Index), vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncAll(string direction = "SqlToMySql")
    {
        var sqlConn = GetCurrentSqlConnStr();
        var mySqlConn = GetCurrentMySqlConnStr();
        var summary = new List<string>();
        bool hasErr = false;

        foreach (var tbl in DbSyncService.SyncTables)
        {
            var res = await _sync.RunSyncAsync(tbl, direction, execute: true, sqlConn, mySqlConn);
            if (!string.IsNullOrEmpty(res.Error))
            {
                hasErr = true;
                summary.Add($"{tbl}: Lỗi ({res.Error})");
                break;
            }
            summary.Add($"{tbl}: +{res.AddedCount} / ~{res.UpdatedCount} / ={res.SkippedCount}");
        }

        TempData[hasErr ? "Error" : "Success"] = (hasErr ? "Đồng bộ toàn bộ gặp lỗi: " : "Đồng bộ toàn bộ 5 bảng thành công! ") + string.Join(" | ", summary);
        return RedirectToAction(nameof(Index), new { table = "SanPham", direction });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadXml(string table = "SanPham", string direction = "SqlToMySql")
    {
        var vm = await _sync.RunSyncAsync(table, direction, execute: false, GetCurrentSqlConnStr(), GetCurrentMySqlConnStr());
        if (string.IsNullOrWhiteSpace(vm.IntermediateXmlPreview))
            return BadRequest(vm.Error ?? "Không tạo được XML trung gian.");

        return File(Encoding.UTF8.GetBytes(vm.IntermediateXmlPreview), "application/xml", $"Sync_{vm.TableName}_{vm.Direction}.xml");
    }
}
