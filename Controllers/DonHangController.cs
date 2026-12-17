using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class DonHangController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlHelperService _xmlHelper;

    public DonHangController(SqlRepository repo, XmlHelperService xmlHelper)
    {
        _repo = repo;
        _xmlHelper = xmlHelper;
    }

    public IActionResult CuaToi()
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            TempData["Warning"] = "Vui lòng đăng nhập để xem lịch sử đơn hàng của bạn.";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(CuaToi)) });
        }

        var orders = _repo.GetAllDonHangs(username);
        return View(orders);
    }

    public IActionResult ChiTiet(string id)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(ChiTiet), new { id }) });
        }

        var order = _repo.GetDonHangById(id);
        if (order == null) return NotFound();

        if (!HttpContext.Session.IsAdmin() &&
            !order.TenDangNhap.Equals(username, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Bạn không có quyền xem đơn hàng này.";
            return RedirectToAction(nameof(CuaToi));
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult HuyDon(string id)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
            return RedirectToAction("DangNhap", "TaiKhoan");

        if (_repo.CancelOrderByCustomer(id, username, out var msg))
        {
            _xmlHelper.ExportDbToXml("DonHang");
            _xmlHelper.ExportDbToXml("NongSan");
            TempData["Success"] = msg + " Đã đồng bộ lại DonHang.xml & NongSan.xml.";
        }
        else
        {
            TempData["Error"] = msg;
        }

        return RedirectToAction(nameof(CuaToi));
    }
}
