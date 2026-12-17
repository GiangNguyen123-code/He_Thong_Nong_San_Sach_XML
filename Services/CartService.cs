using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using WebBanNongSanXML.Models;

namespace WebBanNongSanXML.Services;

/// <summary>
/// Quản lý giỏ hàng độc lập theo từng tài khoản (TenDangNhap),
/// kết hợp Session theo từng user và lưu trữ bền vững trong wwwroot/xml_data/GioHang.xml
/// để không bị mất giỏ khi đăng xuất/đăng nhập lại và không bị lẫn giỏ giữa các tài khoản.
/// </summary>
public class CartService
{
    private static readonly object FileLock = new();
    private readonly SqlRepository _repo;
    private readonly string _cartXmlPath;

    public CartService(SqlRepository repo, IWebHostEnvironment env)
    {
        _repo = repo;
        var xmlFolder = Path.Combine(env.WebRootPath, "xml_data");
        Directory.CreateDirectory(xmlFolder);
        _cartXmlPath = Path.Combine(xmlFolder, "GioHang.xml");
    }

    public List<CartItem> GetCart(ISession? session, string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return new List<CartItem>();

        var userKey = username.Trim();
        var storedEntries = ReadEntriesFromXml(userKey);
        var hydrated = HydrateFromDatabase(storedEntries);

        // Nếu có sản phẩm đã bị xóa/ngừng bán hoặc vượt tồn kho, đồng bộ lại XML sạch
        if (hydrated.Count != storedEntries.Count ||
            hydrated.Any(h => storedEntries.FirstOrDefault(s => s.MaNS.Equals(h.MaNS, StringComparison.OrdinalIgnoreCase)).SoLuong != h.SoLuong))
        {
            WriteEntriesToXml(userKey, hydrated);
        }

        session?.SaveCartForUser(userKey, hydrated);
        return hydrated;
    }

    public int GetCartCount(ISession? session, string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return 0;

        var userKey = username.Trim();
        var cached = session?.TryGetCartForUser(userKey);
        if (cached != null)
            return cached.Sum(x => x.SoLuong);

        return GetCart(session, userKey).Sum(x => x.SoLuong);
    }

    public void SaveCart(ISession? session, string username, List<CartItem> items)
    {
        if (string.IsNullOrWhiteSpace(username)) return;
        var userKey = username.Trim();

        WriteEntriesToXml(userKey, items);
        session?.SaveCartForUser(userKey, items);
    }

    public void ClearCart(ISession? session, string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return;
        var userKey = username.Trim();

        WriteEntriesToXml(userKey, new List<CartItem>());
        session?.ClearCartForUser(userKey);
    }

    private List<CartItem> HydrateFromDatabase(List<(string MaNS, int SoLuong)> entries)
    {
        var result = new List<CartItem>();
        foreach (var (maNS, qty) in entries)
        {
            if (qty <= 0) continue;
            var ns = _repo.GetNongSanById(maNS);
            if (ns == null || !ns.DangBan || ns.SoLuongTon <= 0) continue;

            result.Add(new CartItem
            {
                MaNS = ns.MaNS,
                TenNS = ns.TenNS,
                DonViTinh = ns.DonViTinh,
                HinhAnh = ns.HinhAnh,
                DonGia = ns.GiaBan,
                SoLuong = Math.Min(qty, ns.SoLuongTon),
                SoLuongTon = ns.SoLuongTon
            });
        }
        return result;
    }

    private List<(string MaNS, int SoLuong)> ReadEntriesFromXml(string username)
    {
        lock (FileLock)
        {
            if (!File.Exists(_cartXmlPath))
                return new List<(string, int)>();

            try
            {
                var doc = XDocument.Load(_cartXmlPath);
                var userNode = doc.Root?.Elements("GioHang")
                    .FirstOrDefault(e => string.Equals(e.Attribute("TenDangNhap")?.Value, username, StringComparison.OrdinalIgnoreCase));

                if (userNode == null) return new List<(string, int)>();

                return userNode.Elements("Item")
                    .Select(i => (
                        MaNS: i.Element("MaNS")?.Value?.Trim() ?? string.Empty,
                        SoLuong: int.TryParse(i.Element("SoLuong")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var q) ? q : 0
                    ))
                    .Where(x => !string.IsNullOrWhiteSpace(x.MaNS) && x.SoLuong > 0)
                    .ToList();
            }
            catch
            {
                return new List<(string, int)>();
            }
        }
    }

    private void WriteEntriesToXml(string username, List<CartItem> items)
    {
        lock (FileLock)
        {
            XDocument doc;
            if (File.Exists(_cartXmlPath))
            {
                try
                {
                    doc = XDocument.Load(_cartXmlPath);
                    if (doc.Root == null || doc.Root.Name != "DanhSachGioHang")
                        doc = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("DanhSachGioHang"));
                }
                catch
                {
                    doc = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("DanhSachGioHang"));
                }
            }
            else
            {
                doc = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("DanhSachGioHang"));
            }

            // Xóa node giỏ hàng cũ của riêng tài khoản này (giữ nguyên giỏ hàng các tài khoản khác)
            doc.Root!.Elements("GioHang")
                .Where(e => string.Equals(e.Attribute("TenDangNhap")?.Value, username, StringComparison.OrdinalIgnoreCase))
                .Remove();

            if (items.Count > 0)
            {
                doc.Root.Add(new XElement("GioHang",
                    new XAttribute("TenDangNhap", username),
                    new XAttribute("CapNhatLuc", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
                    items.Select(i => new XElement("Item",
                        new XElement("MaNS", i.MaNS),
                        new XElement("SoLuong", i.SoLuong.ToString(CultureInfo.InvariantCulture))))));
            }

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                Encoding = new UTF8Encoding(false),
                OmitXmlDeclaration = false
            };
            using var writer = XmlWriter.Create(_cartXmlPath, settings);
            doc.Save(writer);
        }
    }
}
