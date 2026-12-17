using System.Globalization;
using System.Text;
using System.Xml.Linq;
using Website_BánNộiThất_XML.Data;

namespace Website_BánNộiThất_XML.Services;

public class XmlPathHelper
{
    private readonly IWebHostEnvironment _env;
    private readonly TableService _tableService;

    public XmlPathHelper(IWebHostEnvironment env, TableService tableService)
    {
        _env = env;
        _tableService = tableService;
    }

    public string AppDataDir => Path.Combine(_env.ContentRootPath, "App_Data");
    public string XmlDir => Path.Combine(AppDataDir, "Xml");
    public string XsltDir => Path.Combine(AppDataDir, "Xslt");
    public string ReportsDir => Path.Combine(AppDataDir, "Reports");
    public string ScriptsDir => Path.Combine(AppDataDir, "Scripts");
    public string MauDir => Path.Combine(AppDataDir, "Mau");

    public string GetXmlPath(string fileName)
    {
        Directory.CreateDirectory(XmlDir);
        return Path.Combine(XmlDir, fileName);
    }

    public string GetReportPath(string fileName)
    {
        Directory.CreateDirectory(ReportsDir);
        return Path.Combine(ReportsDir, fileName);
    }

    public string GetXsltPath(string fileName) => Path.Combine(XsltDir, fileName);
    public string GetScriptPath(string fileName) => Path.Combine(ScriptsDir, fileName);
    public string GetMauPath(string fileName) => Path.Combine(MauDir, fileName);

    public string EnsureTableXmlFromSql(string tableName, bool forceRefresh = false)
    {
        var path = GetXmlPath($"{tableName}.xml");
        if (forceRefresh || !File.Exists(path))
        {
            var def = TableDefs.Get(tableName);
            var dt = _tableService.LoadTable(tableName, DbKind.SqlServer);
            var doc = _tableService.ToXml(dt, def);
            doc.Save(path);
        }
        return path;
    }

    public static string RemoveDiacritics(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch switch
                {
                    'đ' => 'd',
                    'Đ' => 'D',
                    _ => ch
                });
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
