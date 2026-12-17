using System.Text;
using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class RssController : Controller
{
    private readonly XmlHelperService _xmlHelper;

    public RssController(XmlHelperService xmlHelper)
    {
        _xmlHelper = xmlHelper;
    }

    /// <summary>
    /// Endpoint chuẩn RSS 2.0 XML: /rss (hỗ trợ ?type=all|nongsan|tintuc)
    /// </summary>
    [HttpGet("/rss")]
    public IActionResult Feed(string type = "all")
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var rssXml = _xmlHelper.GenerateRssFeed(baseUrl, type);
        return Content(rssXml, "application/rss+xml", Encoding.UTF8);
    }
}
