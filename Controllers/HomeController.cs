using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class HomeController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlSyncService _xmlSync;

    public HomeController(SqlRepository repo, XmlSyncService xmlSync)
    {
        _repo = repo;
        _xmlSync = xmlSync;
    }

    public IActionResult Index()
    {
        var allProducts = _repo.GetAllNongSans(onlyActive: true);
        var vm = new HomeViewModel
        {
            DanhMucs = _repo.GetAllDanhMucs(),
            BanChayNhat = allProducts.OrderByDescending(p => p.LuotBan).Take(8).ToList(),
            DangBan = allProducts.OrderBy(p => p.MaNS).ToList(),
            TinTucMoi = _repo.GetAllTinTucs().Take(3).ToList(),
            TongSanPham = allProducts.Count,
            TongDanhMuc = _repo.GetAllDanhMucs().Count,
            TongDonHang = _repo.GetAllDonHangs().Count,
            TongFileXml = _xmlSync.GetAllEntityStatuses().Count(s => s.XmlExists)
        };
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
