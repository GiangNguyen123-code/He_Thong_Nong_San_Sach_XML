using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class TaiKhoanController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlHelperService _xmlHelper;
    private readonly CartService _cartService;

    public TaiKhoanController(SqlRepository repo, XmlHelperService xmlHelper, CartService cartService)
    {
        _repo = repo;
        _xmlHelper = xmlHelper;
        _cartService = cartService;
    }

    [HttpGet]
    public IActionResult DangNhap(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DangNhap(string tenDangNhap, string matKhau, string? returnUrl = null)
    {
        var user = _repo.Authenticate(tenDangNhap ?? "", matKhau ?? "");
        if (user == null)
        {
            TempData["Error"] = "Tên đăng nhập hoặc mật khẩu không chính xác.";
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        HttpContext.Session.SetUser(user);
        _cartService.GetCart(HttpContext.Session, user.TenDangNhap);
        TempData["Success"] = $"Chào mừng {user.HoTen} ({user.Quyen}) đã đăng nhập thành công!";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return user.Quyen.Equals("Admin", StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult DangKy()
    {
        return View(new TaiKhoan());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DangKy(TaiKhoan model)
    {
        model.Quyen = "KhachHang";
        if (!ModelState.IsValid)
            return View(model);

        if (_repo.GetTaiKhoanByUsername(model.TenDangNhap.Trim()) != null)
        {
            ModelState.AddModelError(nameof(model.TenDangNhap), "Tên đăng nhập này đã tồn tại.");
            return View(model);
        }

        _repo.UpsertTaiKhoan(model);
        var sync = _xmlHelper.ExportDbToXml("TaiKhoan");
        HttpContext.Session.SetUser(model);
        TempData["Success"] = $"Đăng ký thành công tài khoản {model.TenDangNhap}! {(sync.Success ? "Đã đồng bộ TaiKhoan.xml đạt chuẩn XSD." : "")}";
        return RedirectToAction("Index", "Home");
    }

    public IActionResult DangXuat()
    {
        var currentUser = HttpContext.Session.GetUserName();
        if (!string.IsNullOrWhiteSpace(currentUser))
        {
            // Chỉ xóa cache Session (giữ nguyên giỏ hàng đã lưu trong GioHang.xml cho tài khoản này)
            HttpContext.Session.ClearCartForUser(currentUser);
        }
        HttpContext.Session.ClearUser();
        TempData["Success"] = "Bạn đã đăng xuất thành công. Giỏ hàng của bạn đã được lưu lại cho lần đăng nhập tiếp theo.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult HoSo()
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
            return RedirectToAction(nameof(DangNhap), new { returnUrl = Url.Action(nameof(HoSo)) });

        var user = _repo.GetTaiKhoanByUsername(username);
        if (user == null) return RedirectToAction(nameof(DangXuat));
        return View(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult HoSo(TaiKhoan model)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username)) return RedirectToAction(nameof(DangNhap));

        var existing = _repo.GetTaiKhoanByUsername(username);
        if (existing == null) return RedirectToAction(nameof(DangXuat));

        model.TenDangNhap = existing.TenDangNhap;
        model.Quyen = existing.Quyen;
        if (string.IsNullOrWhiteSpace(model.MatKhau))
            model.MatKhau = existing.MatKhau;

        _repo.UpsertTaiKhoan(model);
        _xmlHelper.ExportDbToXml("TaiKhoan");
        HttpContext.Session.SetUser(model);
        TempData["Success"] = "Đã cập nhật hồ sơ cá nhân và đồng bộ TaiKhoan.xml.";
        return RedirectToAction(nameof(HoSo));
    }
}
