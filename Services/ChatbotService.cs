using System.Globalization;
using System.Text;
using System.Xml.Linq;
using WebBanNongSanXML.Models;

namespace WebBanNongSanXML.Services;

/// <summary>
/// Chatbot tư vấn khách hàng đọc trực tiếp dữ liệu từ ChatbotFAQ.xml và tra cứu giá/tồn kho từ NongSan.xml.
/// </summary>
public class ChatbotService
{
    private readonly XmlHelperService _xmlHelper;

    public ChatbotService(XmlHelperService xmlHelper)
    {
        _xmlHelper = xmlHelper;
    }

    public ChatbotResponse Ask(string message)
    {
        var defaultSuggestions = new List<string>
        {
            "Giá gạo ST25 bao nhiêu?",
            "Sản phẩm bán chạy nhất?",
            "Nông sản Đà Lạt có gì?",
            "Phí giao hàng như thế nào?",
            "Cách hủy đơn hàng?"
        };

        if (string.IsNullOrWhiteSpace(message))
        {
            return new ChatbotResponse
            {
                Reply = "Bạn hãy nhập câu hỏi về nông sản, giá bán, tồn kho hoặc chính sách mua hàng nhé!",
                Source = "ChatbotFAQ.xml",
                Suggestions = defaultSuggestions
            };
        }

        var normalizedMsg = RemoveDiacritics(message.ToLowerInvariant().Trim());
        var products = LoadProductsFromXml();
        var faqs = LoadFaqsFromXml();

        // 1. Hỏi sản phẩm bán chạy
        if (normalizedMsg.Contains("ban chay") || normalizedMsg.Contains("hot") || normalizedMsg.Contains("noi bat") || normalizedMsg.Contains("mua nhieu"))
        {
            var top = products.Where(p => p.DangBan).OrderByDescending(p => p.LuotBan).Take(4).ToList();
            return new ChatbotResponse
            {
                Reply = $"Dưới đây là Top {top.Count} nông sản bán chạy nhất (tra cứu trực tiếp từ NongSan.xml):",
                Source = "NongSan.xml",
                Products = top.Select(ToSuggestion).ToList(),
                Suggestions = new List<string> { "Giá sầu riêng Ri6?", "Sản phẩm giá rẻ nhất?", "Chính sách giao hàng?" }
            };
        }

        // 2. Hỏi sản phẩm giá rẻ / dưới X
        if (normalizedMsg.Contains("gia re") || normalizedMsg.Contains("re nhat") || normalizedMsg.Contains("tiet kiem"))
        {
            var cheap = products.Where(p => p.DangBan).OrderBy(p => p.GiaBan).Take(4).ToList();
            return new ChatbotResponse
            {
                Reply = "Các sản phẩm nông sản sạch có mức giá tốt nhất hiện tại (từ NongSan.xml):",
                Source = "NongSan.xml",
                Products = cheap.Select(ToSuggestion).ToList(),
                Suggestions = defaultSuggestions
            };
        }

        // 3. Tra cứu nông sản cụ thể trong NongSan.xml theo tên, xuất xứ, danh mục hoặc mã
        var matchedProducts = FindMatchingProducts(products, normalizedMsg);

        // 4. Tra cứu câu hỏi FAQ trong ChatbotFAQ.xml
        var matchedFaq = FindBestFaq(faqs, normalizedMsg);

        if (matchedProducts.Count > 0 && matchedFaq.HasValue)
        {
            var sb = new StringBuilder();
            sb.AppendLine(matchedFaq.Value.CauTraLoi);
            sb.AppendLine();
            sb.Append($"Đồng thời tôi tìm thấy {matchedProducts.Count} nông sản liên quan trong NongSan.xml:");
            return new ChatbotResponse
            {
                Reply = sb.ToString(),
                Source = "ChatbotFAQ.xml + NongSan.xml",
                Products = matchedProducts.Take(4).Select(ToSuggestion).ToList(),
                Suggestions = defaultSuggestions
            };
        }

        if (matchedProducts.Count > 0)
        {
            var first = matchedProducts[0];
            var reply = matchedProducts.Count == 1
                ? $"Thông tin tra cứu trực tiếp từ NongSan.xml: **{first.TenNS}** ({first.XuatXu}) có giá **{first.GiaBan:N0}đ / {first.DonViTinh}**, hiện còn **{first.SoLuongTon}** trong kho (đã bán {first.LuotBan} lượt)."
                : $"Tôi tìm thấy {matchedProducts.Count} nông sản phù hợp trong NongSan.xml (cập nhật giá & tồn kho thực tế):";

            return new ChatbotResponse
            {
                Reply = reply,
                Source = "NongSan.xml",
                Products = matchedProducts.Take(4).Select(ToSuggestion).ToList(),
                Suggestions = new List<string> { "Phí giao hàng như thế nào?", "Cách đặt hàng và thanh toán?", "Sản phẩm bán chạy nhất?" }
            };
        }

        if (matchedFaq.HasValue)
        {
            return new ChatbotResponse
            {
                Reply = matchedFaq.Value.CauTraLoi,
                Source = $"ChatbotFAQ.xml ({matchedFaq.Value.MaFAQ})",
                Suggestions = defaultSuggestions
            };
        }

        return new ChatbotResponse
        {
            Reply = "Xin lỗi, tôi chưa tìm thấy thông tin chính xác cho câu hỏi này trong ChatbotFAQ.xml và NongSan.xml. Bạn có thể hỏi tên nông sản cụ thể (như Gạo ST25, Dâu tây Đà Lạt, Sầu riêng Ri6, Cà phê Arabica, Mật ong...) hoặc chọn gợi ý bên dưới!",
            Source = "ChatbotFAQ.xml",
            Suggestions = defaultSuggestions
        };
    }

    private List<NongSan> LoadProductsFromXml()
    {
        var path = _xmlHelper.GetXmlPath("NongSan");
        if (!File.Exists(path)) _xmlHelper.ExportDbToXml("NongSan");
        var doc = XDocument.Load(path);
        return doc.Descendants("NongSan").Select(el => new NongSan
        {
            MaNS = el.Element("MaNS")?.Value ?? "",
            TenNS = el.Element("TenNS")?.Value ?? "",
            MaDM = el.Element("MaDM")?.Value ?? "",
            TenDM = el.Element("TenDM")?.Value ?? "",
            DonViTinh = el.Element("DonViTinh")?.Value ?? "",
            GiaBan = decimal.TryParse(el.Element("GiaBan")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var g) ? g : 0,
            SoLuongTon = int.TryParse(el.Element("SoLuongTon")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var t) ? t : 0,
            XuatXu = el.Element("XuatXu")?.Value ?? "",
            LuotBan = int.TryParse(el.Element("LuotBan")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var lb) ? lb : 0,
            DangBan = bool.TryParse(el.Element("DangBan")?.Value, out var db) && db
        }).ToList();
    }

    private List<(string MaFAQ, string TuKhoa, string CauHoi, string CauTraLoi)> LoadFaqsFromXml()
    {
        var path = _xmlHelper.GetXmlPath("ChatbotFAQ");
        if (!File.Exists(path)) return new();
        var doc = XDocument.Load(path);
        return doc.Descendants("FAQ").Select(el => (
            el.Element("MaFAQ")?.Value ?? "",
            el.Element("TuKhoa")?.Value ?? "",
            el.Element("CauHoi")?.Value ?? "",
            el.Element("CauTraLoi")?.Value ?? ""
        )).ToList();
    }

    private static List<NongSan> FindMatchingProducts(List<NongSan> products, string normalizedMsg)
    {
        var stopWords = new HashSet<string>
        {
            "gia", "bao", "nhieu", "tien", "con", "hang", "khong", "ton", "kho", "mua", "ban",
            "san", "pham", "nong", "co", "gi", "loai", "nao", "cho", "hoi", "ve", "la", "o", "dau",
            "toi", "muon", "tim", "xem", "thong", "tin", "cua", "va", "nhung", "cac"
        };

        var tokens = normalizedMsg
            .Split(new[] { ' ', ',', '.', '?', '!', '-', '/', ':', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2 && !stopWords.Contains(t))
            .Distinct()
            .ToList();

        if (tokens.Count == 0) return new List<NongSan>();

        var scored = new List<(NongSan Product, int Score)>();
        foreach (var p in products.Where(x => x.DangBan))
        {
            var searchable = RemoveDiacritics($"{p.MaNS} {p.TenNS} {p.TenDM} {p.XuatXu}".ToLowerInvariant());
            int score = 0;

            // Khớp cụm từ dài ưu tiên cao
            if (searchable.Contains(normalizedMsg)) score += 10;

            foreach (var tok in tokens)
            {
                if (searchable.Contains(tok))
                {
                    score += tok.Length >= 4 ? 3 : 2;
                }
            }

            if (score >= 2)
                scored.Add((p, score));
        }

        return scored
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Product.LuotBan)
            .Select(x => x.Product)
            .ToList();
    }

    private static (string MaFAQ, string TuKhoa, string CauHoi, string CauTraLoi)? FindBestFaq(
        List<(string MaFAQ, string TuKhoa, string CauHoi, string CauTraLoi)> faqs,
        string normalizedMsg)
    {
        (string MaFAQ, string TuKhoa, string CauHoi, string CauTraLoi)? best = null;
        int bestScore = 0;

        var paddedMsg = $" {System.Text.RegularExpressions.Regex.Replace(normalizedMsg, @"[^\p{L}\p{N}]+", " ").Trim()} ";
        foreach (var faq in faqs)
        {
            int score = 0;
            var keywords = faq.TuKhoa.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var kw in keywords)
            {
                var normKw = RemoveDiacritics(kw.Trim().ToLowerInvariant());
                if (!string.IsNullOrWhiteSpace(normKw) && paddedMsg.Contains($" {normKw} "))
                {
                    score += normKw.Length + 3;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = faq;
            }
        }

        return bestScore > 0 ? best : null;
    }

    private static ChatbotProductSuggestion ToSuggestion(NongSan p) => new()
    {
        MaNS = p.MaNS,
        TenNS = p.TenNS,
        GiaBan = p.GiaBan,
        DonViTinh = p.DonViTinh,
        SoLuongTon = p.SoLuongTon,
        XuatXu = p.XuatXu
    };

    private static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in normalized)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (uc != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
    }
}
