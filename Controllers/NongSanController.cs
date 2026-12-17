using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class NongSanController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlHelperService _xmlHelper;

    public NongSanController(SqlRepository repo, XmlHelperService xmlHelper)
    {
        _repo = repo;
        _xmlHelper = xmlHelper;
    }

    // Tìm kiếm & lọc trực tiếp trên file NongSan.xml bằng XPath / LINQ to XML
    public IActionResult Index(string? keyword, string? maDM, string? xuatXu, decimal? giaMin, decimal? giaMax, string? sortBy)
    {
        var results = _xmlHelper.SearchByXPath(keyword, maDM, xuatXu, giaMin, giaMax, sortBy, out var executedXPath, onlyActive: true);

        var vm = new ProductFilterViewModel
        {
            Keyword = keyword,
            MaDM = maDM,
            XuatXu = xuatXu,
            GiaMin = giaMin,
            GiaMax = giaMax,
            SortBy = sortBy ?? "banchay",
            ExecutedXPath = executedXPath,
            DanhMucs = _repo.GetAllDanhMucs(),
            XuatXus = _xmlHelper.GetDistinctOriginsFromXml(),
            Results = results
        };
        return View(vm);
    }

    public IActionResult Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return RedirectToAction(nameof(Index));
        var product = _repo.GetNongSanById(id);
        if (product == null) return NotFound();

        ViewBag.Related = _repo.GetAllNongSans(onlyActive: true)
            .Where(x => x.MaDM == product.MaDM && x.MaNS != product.MaNS)
            .Take(4)
            .ToList();

        return View(product);
    }
}
