using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.XPath;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Services;

/// <summary>
/// Bài 1 & Bài 2: Thao tác dữ liệu sản phẩm nội thất bằng XmlDocument, XmlElement, XmlNode và XPath.
/// </summary>
public class XmlDocumentService
{
    private readonly XmlPathHelper _paths;

    public XmlDocumentService(XmlPathHelper paths)
    {
        _paths = paths;
    }

    public XmlBai1ViewModel LoadAndInspect(string? xpath = null, string? keyword = null)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = new XmlDocument();
        doc.Load(path);

        var vm = new XmlBai1ViewModel
        {
            FilePath = path,
            RawXml = File.ReadAllText(path, Encoding.UTF8),
            SearchKeyword = keyword,
            XPathQuery = string.IsNullOrWhiteSpace(xpath) ? "//SanPham[GiaBan >= 10000000]" : xpath.Trim()
        };

        if (doc.DocumentElement != null)
        {
            int elemCount = 0, attrCount = 0, maxDepth = 0;
            WalkNodes(doc.DocumentElement, 0, vm.Nodes, ref elemCount, ref attrCount, ref maxDepth);
            vm.TotalElements = elemCount;
            vm.TotalAttributes = attrCount;
            vm.MaxDepth = maxDepth;
        }

        // Parse products
        vm.Products = ParseProducts(doc, keyword);

        // Execute XPath query (Bài 1)
        try
        {
            var nav = doc.CreateNavigator();
            var nodes = doc.SelectNodes(vm.XPathQuery);
            if (nodes != null)
            {
                vm.XPathMatchCount = nodes.Count;
                var sb = new StringBuilder();
                foreach (XmlNode node in nodes)
                {
                    sb.AppendLine(FormatXmlNode(node));
                }
                vm.XPathResultXml = sb.Length > 0 ? sb.ToString() : "(Không có node nào khớp biểu thức XPath)";
            }
            else if (nav != null)
            {
                var eval = nav.Evaluate(vm.XPathQuery);
                vm.XPathResultXml = eval?.ToString() ?? "";
            }
        }
        catch (XPathException ex)
        {
            vm.Error = $"Biểu thức XPath không hợp lệ: {ex.Message}";
        }

        return vm;
    }

    public void AddProduct(SanPham sp)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = new XmlDocument();
        doc.Load(path);

        var root = doc.DocumentElement ?? doc.AppendChild(doc.CreateElement("SanPhams"))!;
        int nextId = 1;
        var existingNodes = doc.SelectNodes("//SanPham");
        if (existingNodes != null)
        {
            foreach (XmlNode n in existingNodes)
            {
                if (int.TryParse(n.Attributes?["MaSanPham"]?.Value, out int curId) && curId >= nextId)
                    nextId = curId + 1;
            }
        }

        var elem = doc.CreateElement("SanPham");
        elem.SetAttribute("MaSanPham", (sp.MaSanPham > 0 ? sp.MaSanPham : nextId).ToString());

        AppendChildText(doc, elem, "TenSanPham", sp.TenSanPham);
        AppendChildText(doc, elem, "MaDanhMuc", sp.MaDanhMuc.ToString());
        AppendChildText(doc, elem, "MoTa", sp.MoTa ?? "");
        AppendChildText(doc, elem, "GiaBan", sp.GiaBan.ToString("0", CultureInfo.InvariantCulture));
        AppendChildText(doc, elem, "SoLuongTon", sp.SoLuongTon.ToString());
        AppendChildText(doc, elem, "HinhAnh", string.IsNullOrWhiteSpace(sp.HinhAnh) ? "/images/products/sofa-emerald.svg" : sp.HinhAnh);
        AppendChildText(doc, elem, "Model3D", sp.Model3D ?? "");
        AppendChildText(doc, elem, "ChatLieu", sp.ChatLieu ?? "");
        AppendChildText(doc, elem, "KichThuoc", sp.KichThuoc ?? "");
        AppendChildText(doc, elem, "MauSac", sp.MauSac ?? "");
        AppendChildText(doc, elem, "TrangThai", string.IsNullOrWhiteSpace(sp.TrangThai) ? "Đang bán" : sp.TrangThai);

        root.AppendChild(elem);
        doc.Save(path);
    }

    public bool UpdateProduct(SanPham sp)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = new XmlDocument();
        doc.Load(path);

        var node = doc.SelectSingleNode($"//SanPham[@MaSanPham='{sp.MaSanPham}']");
        if (node == null) return false;

        SetOrCreateChild(doc, node, "TenSanPham", sp.TenSanPham);
        SetOrCreateChild(doc, node, "MaDanhMuc", sp.MaDanhMuc.ToString());
        SetOrCreateChild(doc, node, "MoTa", sp.MoTa ?? "");
        SetOrCreateChild(doc, node, "GiaBan", sp.GiaBan.ToString("0", CultureInfo.InvariantCulture));
        SetOrCreateChild(doc, node, "SoLuongTon", sp.SoLuongTon.ToString());
        SetOrCreateChild(doc, node, "HinhAnh", string.IsNullOrWhiteSpace(sp.HinhAnh) ? "/images/products/sofa-emerald.svg" : sp.HinhAnh);
        SetOrCreateChild(doc, node, "Model3D", sp.Model3D ?? "");
        SetOrCreateChild(doc, node, "ChatLieu", sp.ChatLieu ?? "");
        SetOrCreateChild(doc, node, "KichThuoc", sp.KichThuoc ?? "");
        SetOrCreateChild(doc, node, "MauSac", sp.MauSac ?? "");
        SetOrCreateChild(doc, node, "TrangThai", string.IsNullOrWhiteSpace(sp.TrangThai) ? "Đang bán" : sp.TrangThai);

        doc.Save(path);
        return true;
    }

    public bool DeleteProduct(int maSanPham)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = new XmlDocument();
        doc.Load(path);

        var node = doc.SelectSingleNode($"//SanPham[@MaSanPham='{maSanPham}']");
        if (node?.ParentNode == null) return false;

        node.ParentNode.RemoveChild(node);
        doc.Save(path);
        return true;
    }

    public SanPham? GetById(int maSanPham)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = new XmlDocument();
        doc.Load(path);
        var node = doc.SelectSingleNode($"//SanPham[@MaSanPham='{maSanPham}']");
        return node == null ? null : NodeToProduct(node);
    }

    public void ReloadFromSql()
    {
        _paths.EnsureTableXmlFromSql("SanPham", forceRefresh: true);
    }

    private static List<SanPham> ParseProducts(XmlDocument doc, string? keyword)
    {
        var list = new List<SanPham>();
        var nodes = doc.SelectNodes("//SanPham");
        if (nodes == null) return list;

        var normKw = XmlPathHelper.RemoveDiacritics(keyword ?? "");
        foreach (XmlNode n in nodes)
        {
            var sp = NodeToProduct(n);
            if (!string.IsNullOrWhiteSpace(normKw))
            {
                var hay = XmlPathHelper.RemoveDiacritics($"{sp.MaSanPham} {sp.TenSanPham} {sp.ChatLieu} {sp.MauSac}");
                if (!hay.Contains(normKw)) continue;
            }
            list.Add(sp);
        }
        return list;
    }

    private static SanPham NodeToProduct(XmlNode n)
    {
        int.TryParse(n.Attributes?["MaSanPham"]?.Value ?? n["MaSanPham"]?.InnerText, out int id);
        int.TryParse(n["MaDanhMuc"]?.InnerText, out int catId);
        decimal.TryParse(n["GiaBan"]?.InnerText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal gia);
        int.TryParse(n["SoLuongTon"]?.InnerText, out int ton);

        return new SanPham
        {
            MaSanPham = id,
            TenSanPham = n["TenSanPham"]?.InnerText ?? "",
            MaDanhMuc = catId,
            MoTa = n["MoTa"]?.InnerText,
            GiaBan = gia,
            SoLuongTon = ton,
            HinhAnh = n["HinhAnh"]?.InnerText,
            Model3D = n["Model3D"]?.InnerText,
            ChatLieu = n["ChatLieu"]?.InnerText,
            KichThuoc = n["KichThuoc"]?.InnerText,
            MauSac = n["MauSac"]?.InnerText,
            TrangThai = n["TrangThai"]?.InnerText ?? "Đang bán"
        };
    }

    private static void AppendChildText(XmlDocument doc, XmlNode parent, string name, string value)
    {
        var child = doc.CreateElement(name);
        child.InnerText = value;
        parent.AppendChild(child);
    }

    private static void SetOrCreateChild(XmlDocument doc, XmlNode parent, string name, string value)
    {
        var child = parent[name];
        if (child == null)
        {
            AppendChildText(doc, parent, name, value);
        }
        else
        {
            child.InnerText = value;
        }
    }

    private static void WalkNodes(
        XmlNode node,
        int depth,
        List<XmlTreeNodeInfo> list,
        ref int elemCount,
        ref int attrCount,
        ref int maxDepth)
    {
        if (node.NodeType != XmlNodeType.Element) return;
        elemCount++;
        if (depth > maxDepth) maxDepth = depth;

        var attrs = new List<string>();
        if (node.Attributes != null)
        {
            attrCount += node.Attributes.Count;
            foreach (XmlAttribute a in node.Attributes)
                attrs.Add($"{a.Name}=\"{a.Value}\"");
        }

        string? leafVal = null;
        if (node.ChildNodes.Count == 1 && node.FirstChild?.NodeType == XmlNodeType.Text)
            leafVal = node.InnerText;

        if (list.Count < 180)
        {
            list.Add(new XmlTreeNodeInfo
            {
                Name = node.Name,
                Attributes = string.Join(" ", attrs),
                Value = leafVal ?? "",
                Depth = depth
            });
        }

        foreach (XmlNode child in node.ChildNodes)
            WalkNodes(child, depth + 1, list, ref elemCount, ref attrCount, ref maxDepth);
    }

    private static string FormatXmlNode(XmlNode node)
    {
        var sb = new StringBuilder();
        using var sw = new StringWriter(sb);
        using var xw = XmlWriter.Create(sw, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true });
        node.WriteTo(xw);
        xw.Flush();
        return sb.ToString();
    }
}
