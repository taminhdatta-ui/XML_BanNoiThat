using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Services;

/// <summary>
/// Chatbot tư vấn nội thất thông minh: truy vấn CSDL thực tế và hỗ trợ AI API (nếu cấu hình API Key).
/// </summary>
public class ChatbotService
{
    private readonly FurnitureRepository _repo;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpFactory;

    public ChatbotService(FurnitureRepository repo, IConfiguration config, IHttpClientFactory httpFactory)
    {
        _repo = repo;
        _config = config;
        _httpFactory = httpFactory;
    }

    public async Task<ChatResponse> AskAsync(string userMessage)
    {
        var msg = (userMessage ?? "").Trim();
        if (string.IsNullOrWhiteSpace(msg))
        {
            return new ChatResponse
            {
                Mode = "Database",
                Reply = "Xin chào! Em là trợ lý tư vấn nội thất **Nguyên Phát Furniture**. Anh/chị đang tìm sofa, bàn ăn, giường ngủ, hay cần tư vấn theo ngân sách nào ạ?"
            };
        }

        List<SanPham> allProducts;
        List<DanhMuc> allCategories;
        try
        {
            allProducts = _repo.GetProducts();
            allCategories = _repo.GetCategories();
        }
        catch (Exception ex)
        {
            return new ChatResponse
            {
                Mode = "Database",
                Reply = $"Hiện hệ thống chưa kết nối được CSDL sản phẩm ({ex.Message}). Vui lòng kiểm tra SQL Server trong mục Trung tâm XML -> Bài 12."
            };
        }

        // Lọc các sản phẩm phù hợp nhất từ CSDL theo ngữ cảnh câu hỏi
        var matched = FindRelevantProducts(msg, allProducts, allCategories);

        // Nếu có API Key (User Secrets / env var) -> gọi AI API với dữ liệu thật từ CSDL
        var apiKey = _config["AiSettings:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var aiReply = await TryCallAiApiAsync(apiKey, msg, matched.Count > 0 ? matched : allProducts.Take(6).ToList());
            if (!string.IsNullOrWhiteSpace(aiReply))
            {
                return new ChatResponse
                {
                    Mode = "AI + Database",
                    Reply = aiReply,
                    Products = ToSuggested(matched.Take(4))
                };
            }
        }

        // Chế độ dự phòng (hoặc mặc định khi chưa cấu hình API Key): tư vấn thông minh trực tiếp từ CSDL
        return BuildDatabaseAdvisorResponse(msg, allProducts, allCategories, matched);
    }

    private static List<SanPham> FindRelevantProducts(string msg, List<SanPham> products, List<DanhMuc> categories)
    {
        var norm = XmlPathHelper.RemoveDiacritics(msg);
        var (minBudget, maxBudget) = ParseBudget(norm);

        var scored = new List<(SanPham sp, int score)>();
        var tokens = Regex.Split(norm, @"[\s,.;:!?]+")
            .Where(t => t.Length >= 2 && t is not ("toi" or "muon" or "tim" or "mua" or "cho" or "xem" or "gia" or "bao" or "nhieu" or "tu" or "van" or "san" or "pham" or "noi" or "that"))
            .ToList();

        foreach (var sp in products)
        {
            int score = 0;
            var hay = XmlPathHelper.RemoveDiacritics($"{sp.TenSanPham} {sp.TenDanhMuc} {sp.ChatLieu} {sp.MauSac} {sp.MoTa}");

            foreach (var tk in tokens)
            {
                if (hay.Contains(tk)) score += 3;
            }

            foreach (var dm in categories)
            {
                var dmNorm = XmlPathHelper.RemoveDiacritics(dm.TenDanhMuc);
                if (norm.Contains(dmNorm) && sp.MaDanhMuc == dm.MaDanhMuc)
                    score += 5;
            }

            if (minBudget.HasValue || maxBudget.HasValue)
            {
                bool inRange = (!minBudget.HasValue || sp.GiaBan >= minBudget.Value)
                            && (!maxBudget.HasValue || sp.GiaBan <= maxBudget.Value);
                if (inRange) score += 4;
                else score -= 6;
            }

            if (norm.Contains("3d") && !string.IsNullOrWhiteSpace(sp.Model3D))
                score += 3;

            if (score > 0) scored.Add((sp, score));
        }

        return scored
            .OrderByDescending(x => x.score)
            .ThenBy(x => x.sp.GiaBan)
            .Select(x => x.sp)
            .ToList();
    }

    private static (decimal? min, decimal? max) ParseBudget(string norm)
    {
        // Hỗ trợ các cụm như "duoi 10 trieu", "duoi 10tr", "tu 5 den 15 trieu", "tam 15 trieu", "tren 20 trieu"
        var rangeMatch = Regex.Match(norm, @"tu\s*(\d+(?:[.,]\d+)?)\s*(?:tr|trieu)?\s*(?:den|-|toi)\s*(\d+(?:[.,]\d+)?)\s*(tr|trieu)?");
        if (rangeMatch.Success)
        {
            decimal a = ParseMillion(rangeMatch.Groups[1].Value, true);
            decimal b = ParseMillion(rangeMatch.Groups[2].Value, true);
            return (Math.Min(a, b), Math.Max(a, b));
        }

        var underMatch = Regex.Match(norm, @"(?:duoi|<=|nho hon|toi da)\s*(\d+(?:[.,]\d+)?)\s*(tr|trieu|m)?");
        if (underMatch.Success)
            return (null, ParseMillion(underMatch.Groups[1].Value, true));

        var overMatch = Regex.Match(norm, @"(?:tren|>=|lon hon|tu)\s*(\d+(?:[.,]\d+)?)\s*(tr|trieu|m)");
        if (overMatch.Success)
            return (ParseMillion(overMatch.Groups[1].Value, true), null);

        var aroundMatch = Regex.Match(norm, @"(?:tam|khoang|ngan sach|gia)\s*(\d+(?:[.,]\d+)?)\s*(tr|trieu|m)");
        if (aroundMatch.Success)
        {
            decimal mid = ParseMillion(aroundMatch.Groups[1].Value, true);
            return (mid * 0.65m, mid * 1.25m);
        }

        return (null, null);
    }

    private static decimal ParseMillion(string numStr, bool isMillion)
    {
        numStr = numStr.Replace(',', '.');
        if (decimal.TryParse(numStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var val))
        {
            return isMillion && val < 1000 ? val * 1_000_000m : val;
        }
        return 0m;
    }

    private static ChatResponse BuildDatabaseAdvisorResponse(
        string rawMsg,
        List<SanPham> allProducts,
        List<DanhMuc> categories,
        List<SanPham> matched)
    {
        var norm = XmlPathHelper.RemoveDiacritics(rawMsg);

        // Chào hỏi
        if (Regex.IsMatch(norm, @"^(xin chao|chao|hello|hi|alo)\b"))
        {
            var catNames = string.Join(", ", categories.Select(c => c.TenDanhMuc));
            return new ChatResponse
            {
                Mode = "Database",
                Reply = $"Chào anh/chị đến với **Nguyên Phát Furniture**! Hiện cửa hàng có **{allProducts.Count} sản phẩm** thuộc các danh mục: {catNames}.\nAnh/chị có thể hỏi em theo nhu cầu, ví dụ: *\"Tư vấn sofa dưới 15 triệu\"*, *\"Bàn ăn gỗ sồi kích thước bao nhiêu?\"*, hoặc *\"Sản phẩm nào có xem 3D?\"*.",
                Products = ToSuggested(allProducts.Where(p => p.TrangThai == "Nổi bật").Take(3))
            };
        }

        // Hỏi thông số cụ thể (kích thước, chất liệu, giá, màu, tương tự) khi tìm thấy sản phẩm rõ ràng
        if (matched.Count > 0)
        {
            var top = matched[0];
            var sb = new StringBuilder();
            if (norm.Contains("kich thuoc") || norm.Contains("size"))
            {
                sb.AppendLine($"Thông tin kích thước cho **{top.TenSanPham}**: **{top.KichThuoc ?? "Đang cập nhật"}**.");
                sb.AppendLine($"Chất liệu: {top.ChatLieu}, màu {top.MauSac}, giá **{top.GiaBan:N0} đ**.");
            }
            else if (norm.Contains("chat lieu") || norm.Contains("go gi") || norm.Contains("lam bang"))
            {
                sb.AppendLine($"**{top.TenSanPham}** được làm từ **{top.ChatLieu ?? "Gỗ tự nhiên cao cấp"}**, màu **{top.MauSac}**, kích thước {top.KichThuoc}. Giá bán: **{top.GiaBan:N0} đ**.");
            }
            else if (norm.Contains("tuong tu") || norm.Contains("goi y them"))
            {
                var similar = allProducts.Where(p => p.MaSanPham != top.MaSanPham && p.MaDanhMuc == top.MaDanhMuc).Take(3).ToList();
                if (similar.Count == 0) similar = matched.Skip(1).Take(3).ToList();
                sb.AppendLine($"Ngoài **{top.TenSanPham}**, anh/chị có thể tham khảo các mẫu tương tự trong cùng nhóm **{top.TenDanhMuc}** dưới đây:");
                return new ChatResponse
                {
                    Mode = "Database",
                    Reply = sb.ToString().Trim(),
                    Products = ToSuggested(similar)
                };
            }
            else
            {
                sb.AppendLine($"Em tìm thấy **{matched.Count} sản phẩm** phù hợp với yêu cầu của anh/chị từ kho dữ liệu hiện tại:");
                foreach (var p in matched.Take(3))
                {
                    var badge3d = !string.IsNullOrWhiteSpace(p.Model3D) ? " (Có xem 3D)" : "";
                    sb.AppendLine($"• **{p.TenSanPham}** — {p.GiaBan:N0} đ | {p.ChatLieu} | KT: {p.KichThuoc}{badge3d}");
                }
            }

            return new ChatResponse
            {
                Mode = "Database",
                Reply = sb.ToString().Trim(),
                Products = ToSuggested(matched.Take(4))
            };
        }

        // Hỏi sản phẩm giá rẻ / tiết kiệm
        if (norm.Contains("gia re") || norm.Contains("tiet kiem") || norm.Contains("thap nhat"))
        {
            var cheapest = allProducts.OrderBy(p => p.GiaBan).Take(3).ToList();
            return new ChatResponse
            {
                Mode = "Database",
                Reply = "Đây là các mẫu nội thất có mức giá tốt nhất hiện có tại **Nguyên Phát Furniture**:",
                Products = ToSuggested(cheapest)
            };
        }

        // Mặc định gợi ý sản phẩm nổi bật
        var featured = allProducts.Where(p => p.TrangThai == "Nổi bật").Take(3).ToList();
        return new ChatResponse
        {
            Mode = "Database",
            Reply = "Em chưa tìm thấy sản phẩm khớp chính xác từ khóa vừa rồi. Anh/chị thử nêu tên món đồ (sofa, bàn ăn, giường, tủ, kệ tivi...) hoặc mức ngân sách (vd: *dưới 10 triệu*). Dưới đây là một số mẫu nổi bật tại showroom:",
            Products = ToSuggested(featured)
        };
    }

    private async Task<string?> TryCallAiApiAsync(string apiKey, string userMsg, List<SanPham> contextProducts)
    {
        try
        {
            var provider = (_config["AiSettings:Provider"] ?? "Gemini").Trim();
            var model = (_config["AiSettings:Model"] ?? "gemini-2.5-flash").Trim();
            var catalogSummary = string.Join("\n", contextProducts.Select(p =>
                $"- ID {p.MaSanPham}: {p.TenSanPham} | Danh mục: {p.TenDanhMuc} | Giá: {p.GiaBan:N0}đ | Chất liệu: {p.ChatLieu} | KT: {p.KichThuoc} | Màu: {p.MauSac} | 3D: {(!string.IsNullOrWhiteSpace(p.Model3D) ? "Có" : "Không")}"));

            var systemPrompt = $"Bạn là chuyên viên tư vấn nội thất của Nguyên Phát Furniture. Chỉ tư vấn dựa trên danh sách sản phẩm thực tế sau:\n{catalogSummary}\nTrả lời ngắn gọn, lịch sự bằng tiếng Việt, nêu rõ tên, giá, chất liệu, kích thước và mời khách bấm vào thẻ sản phẩm để xem chi tiết hoặc trải nghiệm 3D.";

            var client = _httpFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(12);

            if (provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
            {
                var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                var body = new
                {
                    model = string.IsNullOrEmpty(model) ? "gpt-4o-mini" : model,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userMsg }
                    },
                    temperature = 0.4
                };
                req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                var resp = await client.SendAsync(req);
                if (!resp.IsSuccessStatusCode) return null;
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            }
            else
            {
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";
                var body = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[] { new { text = systemPrompt + "\n\nKhách hàng hỏi: " + userMsg } }
                        }
                    }
                };
                var resp = await client.PostAsync(url, new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));
                if (!resp.IsSuccessStatusCode) return null;
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                return doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            }
        }
        catch
        {
            return null;
        }
    }

    private static List<ChatSuggestedProduct> ToSuggested(IEnumerable<SanPham> items) =>
        items.Select(p => new ChatSuggestedProduct
        {
            MaSanPham = p.MaSanPham,
            TenSanPham = p.TenSanPham,
            GiaBan = p.GiaBan,
            HinhAnh = p.HinhAnh,
            ChatLieu = p.ChatLieu,
            CoMoHinh3D = !string.IsNullOrWhiteSpace(p.Model3D),
            Url = $"/SanPham/ChiTiet/{p.MaSanPham}"
        }).ToList();
}
