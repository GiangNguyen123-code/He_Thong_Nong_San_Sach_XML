using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class TinTucController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlHelperService _xmlHelper;

    public TinTucController(SqlRepository repo, XmlHelperService xmlHelper)
    {
        _repo = repo;
        _xmlHelper = xmlHelper;
    }

    public IActionResult Index(string? keyword)
    {
        var list = _repo.GetAllTinTucs();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            list = list.Where(t =>
                t.TieuDe.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                t.TomTat.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                t.NoiDung.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        ViewBag.Keyword = keyword;
        return View(list);
    }

    public IActionResult Details(string id)
    {
        var tin = _repo.GetTinTucById(id);
        if (tin == null) return NotFound();
        ViewBag.OtherNews = _repo.GetAllTinTucs().Where(x => x.MaTin != id).Take(4).ToList();
        return View(tin);
    }

    // Trang đọc và hiển thị nguồn cấp RSS 2.0 XML trực tiếp trên giao diện web
    public IActionResult RssFeed(string type = "all")
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var rssXml = _xmlHelper.GenerateRssFeed(baseUrl, type);
        var items = _xmlHelper.ReadRssFeedItems(rssXml);

        ViewBag.FeedType = type;
        ViewBag.RssUrl = $"{baseUrl}/rss" + (type != "all" ? $"?type={type}" : "");
        ViewBag.RawRssXml = rssXml;
        return View(items);
    }
}
