using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class GioHangController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlHelperService _xmlHelper;
    private readonly CartService _cartService;

    public GioHangController(SqlRepository repo, XmlHelperService xmlHelper, CartService cartService)
    {
        _repo = repo;
        _xmlHelper = xmlHelper;
        _cartService = cartService;
    }

    public IActionResult Index()
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            TempData["Warning"] = "Vui lòng đăng nhập tài khoản để xem giỏ hàng của bạn.";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index)) });
        }

        var cart = _cartService.GetCart(HttpContext.Session, username);
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Add(string maNS, int soLuong = 1, string? returnUrl = null)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            TempData["Warning"] = "Bạn phải đăng nhập vào tài khoản trước khi thêm sản phẩm vào giỏ hàng!";
            var backUrl = (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                ? returnUrl
                : Url.Action("Details", "NongSan", new { id = maNS });
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = backUrl });
        }

        if (soLuong < 1) soLuong = 1;
        var ns = _repo.GetNongSanById(maNS);
        if (ns == null || !ns.DangBan)
        {
            TempData["Error"] = "Sản phẩm không tồn tại hoặc đã ngừng bán.";
            return RedirectToAction("Index", "NongSan");
        }

        if (ns.SoLuongTon <= 0)
        {
            TempData["Error"] = $"Sản phẩm {ns.TenNS} hiện đang hết hàng.";
            return RedirectToAction("Details", "NongSan", new { id = maNS });
        }

        var cart = _cartService.GetCart(HttpContext.Session, username);
        var existing = cart.FirstOrDefault(x => x.MaNS == ns.MaNS);
        if (existing != null)
        {
            existing.SoLuong = Math.Min(ns.SoLuongTon, existing.SoLuong + soLuong);
            existing.SoLuongTon = ns.SoLuongTon;
            existing.DonGia = ns.GiaBan;
        }
        else
        {
            cart.Add(new CartItem
            {
                MaNS = ns.MaNS,
                TenNS = ns.TenNS,
                DonViTinh = ns.DonViTinh,
                HinhAnh = ns.HinhAnh,
                DonGia = ns.GiaBan,
                SoLuong = Math.Min(ns.SoLuongTon, soLuong),
                SoLuongTon = ns.SoLuongTon
            });
        }

        _cartService.SaveCart(HttpContext.Session, username, cart);
        TempData["Success"] = $"Đã thêm \"{ns.TenNS}\" (SL: {soLuong}) vào giỏ hàng của tài khoản {username}!";
        TempData["ShowCartLink"] = true;

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Update(string maNS, int soLuong)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            TempData["Warning"] = "Vui lòng đăng nhập tài khoản để thao tác với giỏ hàng.";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index)) });
        }

        var cart = _cartService.GetCart(HttpContext.Session, username);
        var item = cart.FirstOrDefault(x => x.MaNS == maNS);
        if (item != null)
        {
            if (soLuong <= 0)
            {
                cart.Remove(item);
            }
            else
            {
                var dbProd = _repo.GetNongSanById(maNS);
                int maxQty = dbProd?.SoLuongTon ?? item.SoLuongTon;
                item.SoLuong = Math.Min(soLuong, Math.Max(1, maxQty));
                item.SoLuongTon = maxQty;
            }
            _cartService.SaveCart(HttpContext.Session, username, cart);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(string maNS)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            TempData["Warning"] = "Vui lòng đăng nhập tài khoản để thao tác với giỏ hàng.";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Index)) });
        }

        var cart = _cartService.GetCart(HttpContext.Session, username);
        cart.RemoveAll(x => x.MaNS == maNS);
        _cartService.SaveCart(HttpContext.Session, username, cart);
        TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Checkout()
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
        {
            TempData["Warning"] = "Vui lòng đăng nhập tài khoản khách hàng để tiến hành đặt mua.";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Checkout)) });
        }

        var cart = _cartService.GetCart(HttpContext.Session, username);
        if (cart.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng của bạn đang trống.";
            return RedirectToAction(nameof(Index));
        }

        var user = _repo.GetTaiKhoanByUsername(username);
        ViewBag.User = user;
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Checkout(string diaChiGiao)
    {
        var username = HttpContext.Session.GetUserName();
        if (string.IsNullOrWhiteSpace(username))
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action(nameof(Checkout)) });

        var cart = _cartService.GetCart(HttpContext.Session, username);
        if (cart.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng đang trống.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(diaChiGiao) || diaChiGiao.Trim().Length < 5)
        {
            TempData["Error"] = "Vui lòng nhập địa chỉ giao hàng chi tiết (tối thiểu 5 ký tự).";
            ViewBag.User = _repo.GetTaiKhoanByUsername(username);
            return View(cart);
        }

        var user = _repo.GetTaiKhoanByUsername(username);
        var maDH = _repo.GenerateNextMaDH();

        var order = new DonHang
        {
            MaDH = maDH,
            TenDangNhap = username,
            HoTenKhach = user?.HoTen ?? username,
            NgayDat = DateTime.Now,
            DiaChiGiao = diaChiGiao.Trim(),
            TrangThai = "ChoXacNhan",
            ChiTietDonHangs = cart.Select(c => new ChiTietDonHang
            {
                MaDH = maDH,
                MaNS = c.MaNS,
                TenNS = c.TenNS,
                SoLuong = c.SoLuong,
                DonGia = c.DonGia,
                ThanhTien = c.ThanhTien
            }).ToList()
        };
        order.TongTien = order.ChiTietDonHangs.Sum(x => x.ThanhTien);

        // Bước 1: Kiểm định hợp lệ bằng DonHang.xsd trước khi lưu SQL Server & DonHang.xml
        var validation = _xmlHelper.ValidateNewOrderWithXsd(order);
        if (!validation.IsValid)
        {
            TempData["Error"] = "Đơn hàng không đạt chuẩn lược đồ DonHang.xsd: " +
                                string.Join("; ", validation.Errors.Select(e => $"Dòng {e.LineNumber}: {e.Message}"));
            ViewBag.User = user;
            return View(cart);
        }

        try
        {
            // Bước 2: Lưu vào SQL Server trong transaction (cập nhật tồn kho + lượt bán)
            _repo.CreateDonHangTransaction(order);

            // Bước 3: Đồng bộ ngay ra DonHang.xml và NongSan.xml
            _xmlHelper.ExportDbToXml("DonHang");
            _xmlHelper.ExportDbToXml("NongSan");

            // Chỉ xóa giỏ hàng của riêng tài khoản vừa đặt hàng xong
            _cartService.ClearCart(HttpContext.Session, username);
            TempData["Success"] = $"Đặt hàng thành công! Mã đơn hàng {maDH} đã được kiểm định hợp lệ qua DonHang.xsd, lưu SQL Server và đồng bộ ra DonHang.xml.";
            return RedirectToAction("ChiTiet", "DonHang", new { id = maDH });
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể đặt hàng: " + ex.Message;
            ViewBag.User = user;
            return View(cart);
        }
    }
}
