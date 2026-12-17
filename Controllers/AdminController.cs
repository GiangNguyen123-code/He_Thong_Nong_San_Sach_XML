using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class AdminController : Controller
{
    private readonly SqlRepository _repo;
    private readonly XmlHelperService _xmlHelper;
    private readonly XmlSyncService _xmlSync;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        SqlRepository repo,
        XmlHelperService xmlHelper,
        XmlSyncService xmlSync,
        IWebHostEnvironment env)
    {
        _repo = repo;
        _xmlHelper = xmlHelper;
        _xmlSync = xmlSync;
        _env = env;
    }

    private IActionResult? EnsureAdmin()
    {
        if (!HttpContext.Session.IsAdmin())
        {
            TempData["Warning"] = "Khu vực Quản trị yêu cầu đăng nhập tài khoản quyền Admin (VD: admin / 123456).";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Request.Path + Request.QueryString });
        }
        return null;
    }

    private string CollectModelErrors()
    {
        var errs = ModelState
            .Where(kv => kv.Value?.Errors.Count > 0)
            .SelectMany(kv => kv.Value!.Errors.Select(e =>
                string.IsNullOrWhiteSpace(e.ErrorMessage) ? kv.Key : $"{kv.Key}: {e.ErrorMessage}"))
            .ToList();
        return errs.Count > 0 ? string.Join(" | ", errs) : "Dữ liệu không hợp lệ.";
    }

    private List<string> GetGalleryImages(string subfolder)
    {
        var list = new List<string>();
        foreach (var root in new[] { Path.Combine("images", subfolder), Path.Combine("uploads", subfolder) })
        {
            var full = Path.Combine(_env.WebRootPath, root);
            if (!Directory.Exists(full)) continue;
            var webRootPrefix = "/" + root.Replace('\\', '/');
            foreach (var f in Directory.GetFiles(full))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext is ".svg" or ".png" or ".jpg" or ".jpeg" or ".webp")
                {
                    list.Add($"{webRootPrefix}/{Path.GetFileName(f)}");
                }
            }
        }
        return list.OrderBy(x => x).ToList();
    }

    private async Task<string?> SaveUploadedOrPastedImageAsync(IFormFile? imageFile, string? imageBase64, string subfolder, string prefix)
    {
        var safePrefix = Regex.Replace(prefix ?? "img", @"[^A-Za-z0-9_-]", "").ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(safePrefix)) safePrefix = "img";
        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", subfolder);
        Directory.CreateDirectory(uploadDir);

        // Ưu tiên 1: Ảnh dán từ Clipboard (Ctrl+V) hoặc kéo thả (DataURL base64)
        if (!string.IsNullOrWhiteSpace(imageBase64) && imageBase64.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            var match = Regex.Match(imageBase64, @"^data:image/(png|jpeg|jpg|webp|svg\+xml);base64,(.+)$", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var ext = match.Groups[1].Value.ToLowerInvariant() switch
                {
                    "jpeg" => ".jpg",
                    "svg+xml" => ".svg",
                    var e => "." + e
                };
                var bytes = Convert.FromBase64String(match.Groups[2].Value);
                if (bytes.Length > 0 && bytes.Length <= 5 * 1024 * 1024)
                {
                    var fileName = $"{safePrefix}_{Guid.NewGuid():N}{ext}";
                    var savePath = Path.Combine(uploadDir, fileName);
                    await System.IO.File.WriteAllBytesAsync(savePath, bytes);
                    return $"/uploads/{subfolder}/{fileName}";
                }
            }
        }

        // Ưu tiên 2: File tải lên qua IFormFile
        if (imageFile != null && imageFile.Length > 0 && imageFile.Length <= 5 * 1024 * 1024)
        {
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".svg")
            {
                var fileName = $"{safePrefix}_{Guid.NewGuid():N}{ext}";
                var savePath = Path.Combine(uploadDir, fileName);
                await using var stream = new FileStream(savePath, FileMode.Create);
                await imageFile.CopyToAsync(stream);
                return $"/uploads/{subfolder}/{fileName}";
            }
        }

        return null;
    }

    public IActionResult Index()
    {
        if (EnsureAdmin() is { } redir) return redir;

        var products = _repo.GetAllNongSans();
        var orders = _repo.GetAllDonHangs();
        var vm = new AdminDashboardViewModel
        {
            TongDanhMuc = _repo.GetAllDanhMucs().Count,
            TongNongSan = products.Count,
            TongDonHang = orders.Count,
            DonChoXacNhan = orders.Count(o => o.TrangThai == "ChoXacNhan"),
            TongTaiKhoan = _repo.GetAllTaiKhoans().Count,
            TongTinTuc = _repo.GetAllTinTucs().Count,
            DoanhThuHoanThanh = orders.Where(o => o.TrangThai == "HoanThanh").Sum(o => o.TongTien),
            DonHangMoiNhat = orders.Take(5).ToList(),
            SapHetHang = products.Where(p => p.SoLuongTon <= 45).OrderBy(p => p.SoLuongTon).Take(5).ToList(),
            XmlStatuses = _xmlSync.GetAllEntityStatuses()
        };
        return View(vm);
    }

    // ======================== CRUD DANH MỤC ========================
    public IActionResult DanhMuc(string? editId = null)
    {
        if (EnsureAdmin() is { } redir) return redir;
        ViewBag.EditItem = !string.IsNullOrWhiteSpace(editId) ? _repo.GetDanhMucById(editId) : null;
        return View(_repo.GetAllDanhMucs());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SaveDanhMuc(DanhMuc model)
    {
        if (EnsureAdmin() is { } redir) return redir;
        model.MoTa ??= string.Empty;
        ModelState.Remove(nameof(model.MoTa));

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Không thể lưu danh mục: " + CollectModelErrors();
            return RedirectToAction(nameof(DanhMuc));
        }

        try
        {
            _repo.UpsertDanhMuc(model);
            var sync = _xmlHelper.ExportDbToXml("DanhMuc");
            _xmlHelper.ExportDbToXml("NongSan");
            TempData["Success"] = $"Đã lưu danh mục [{model.MaDM}] vào SQL Server. {sync.Message}";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi khi lưu danh mục: " + ex.Message;
        }
        return RedirectToAction(nameof(DanhMuc));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteDanhMuc(string id)
    {
        if (EnsureAdmin() is { } redir) return redir;
        if (_repo.DeleteDanhMuc(id, out var err))
        {
            _xmlHelper.ExportDbToXml("DanhMuc");
            TempData["Success"] = $"Đã xóa danh mục [{id}] và đồng bộ DanhMuc.xml.";
        }
        else
        {
            TempData["Error"] = err;
        }
        return RedirectToAction(nameof(DanhMuc));
    }

    // ======================== CRUD NÔNG SẢN ========================
    public IActionResult NongSan(string? editId = null)
    {
        if (EnsureAdmin() is { } redir) return redir;
        ViewBag.DanhMucs = _repo.GetAllDanhMucs();
        ViewBag.EditItem = !string.IsNullOrWhiteSpace(editId) ? _repo.GetNongSanById(editId) : null;
        ViewBag.ProductGallery = GetGalleryImages("products");
        return View(_repo.GetAllNongSans());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNongSan(NongSan model, IFormFile? imageFile, string? imageBase64)
    {
        if (EnsureAdmin() is { } redir) return redir;

        model.MaNS = (model.MaNS ?? string.Empty).Trim();
        model.TenNS = (model.TenNS ?? string.Empty).Trim();
        model.MaDM = (model.MaDM ?? string.Empty).Trim();
        model.DonViTinh = (model.DonViTinh ?? string.Empty).Trim();
        model.XuatXu = (model.XuatXu ?? string.Empty).Trim();
        model.MoTa ??= string.Empty;
        model.TenDM ??= string.Empty;

        // Các trường không bắt buộc nhập trực tiếp từ form
        ModelState.Remove(nameof(model.TenDM));
        ModelState.Remove(nameof(model.MoTa));
        ModelState.Remove(nameof(model.HinhAnh));

        if (!Regex.IsMatch(model.MaNS, @"^[A-Za-z0-9_-]{2,20}$"))
        {
            ModelState.AddModelError(nameof(model.MaNS), "Mã nông sản phải dài 2-20 ký tự, chỉ gồm chữ không dấu, số, gạch ngang hoặc gạch dưới (VD: NS16).");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Không thể lưu nông sản: " + CollectModelErrors();
            return RedirectToAction(nameof(NongSan));
        }

        try
        {
            var savedImg = await SaveUploadedOrPastedImageAsync(imageFile, imageBase64, "products", model.MaNS);
            if (!string.IsNullOrWhiteSpace(savedImg))
            {
                model.HinhAnh = savedImg;
            }
            else if (string.IsNullOrWhiteSpace(model.HinhAnh))
            {
                model.HinhAnh = "/images/products/default.svg";
            }

            _repo.UpsertNongSan(model);
            var sync = _xmlHelper.ExportDbToXml("NongSan");
            TempData["Success"] = $"Đã lưu nông sản [{model.MaNS} - {model.TenNS}] vào SQL Server. {sync.Message}";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi khi lưu nông sản: " + ex.Message;
        }

        return RedirectToAction(nameof(NongSan));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteNongSan(string id)
    {
        if (EnsureAdmin() is { } redir) return redir;
        if (_repo.DeleteNongSan(id, out var err))
        {
            _xmlHelper.ExportDbToXml("NongSan");
            TempData["Success"] = $"Đã xóa nông sản [{id}] và đồng bộ NongSan.xml.";
        }
        else
        {
            TempData["Error"] = err;
        }
        return RedirectToAction(nameof(NongSan));
    }

    // ======================== QUẢN LÝ ĐƠN HÀNG ========================
    public IActionResult DonHang(string? trangThai = null)
    {
        if (EnsureAdmin() is { } redir) return redir;
        var list = _repo.GetAllDonHangs();
        if (!string.IsNullOrWhiteSpace(trangThai))
            list = list.Where(x => x.TrangThai.Equals(trangThai, StringComparison.OrdinalIgnoreCase)).ToList();
        ViewBag.FilterStatus = trangThai;
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateDonHangTrangThai(string maDH, string trangThai, string? diaChiGiao = null)
    {
        if (EnsureAdmin() is { } redir) return redir;
        var validStatuses = new[] { "ChoXacNhan", "DangGiao", "HoanThanh", "DaHuy" };
        if (!validStatuses.Contains(trangThai))
        {
            TempData["Error"] = "Trạng thái đơn hàng không hợp lệ.";
            return RedirectToAction(nameof(DonHang));
        }

        _repo.UpdateOrderStatus(maDH, trangThai, diaChiGiao);
        var sync = _xmlHelper.ExportDbToXml("DonHang");
        TempData["Success"] = $"Đã cập nhật đơn hàng [{maDH}] sang trạng thái [{trangThai}]. {sync.Message}";
        return RedirectToAction(nameof(DonHang));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteDonHang(string id)
    {
        if (EnsureAdmin() is { } redir) return redir;
        _repo.DeleteDonHang(id);
        _xmlHelper.ExportDbToXml("DonHang");
        TempData["Success"] = $"Đã xóa đơn hàng [{id}] và đồng bộ DonHang.xml.";
        return RedirectToAction(nameof(DonHang));
    }

    // ======================== CRUD TIN TỨC ========================
    public IActionResult TinTuc(string? editId = null)
    {
        if (EnsureAdmin() is { } redir) return redir;
        ViewBag.EditItem = !string.IsNullOrWhiteSpace(editId) ? _repo.GetTinTucById(editId) : null;
        ViewBag.NewsGallery = GetGalleryImages("news");
        return View(_repo.GetAllTinTucs());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTinTuc(TinTuc model, IFormFile? imageFile, string? imageBase64)
    {
        if (EnsureAdmin() is { } redir) return redir;

        model.MaTin = (model.MaTin ?? string.Empty).Trim();
        ModelState.Remove(nameof(model.HinhAnh));

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Không thể lưu tin tức: " + CollectModelErrors();
            return RedirectToAction(nameof(TinTuc));
        }

        try
        {
            if (model.NgayDang == default) model.NgayDang = DateTime.Now;
            var savedImg = await SaveUploadedOrPastedImageAsync(imageFile, imageBase64, "news", model.MaTin);
            if (!string.IsNullOrWhiteSpace(savedImg))
                model.HinhAnh = savedImg;
            else if (string.IsNullOrWhiteSpace(model.HinhAnh))
                model.HinhAnh = "/images/news/tin-cong-nghe-xml.svg";

            _repo.UpsertTinTuc(model);
            var sync = _xmlHelper.ExportDbToXml("TinTuc");
            TempData["Success"] = $"Đã lưu tin tức [{model.MaTin}] vào SQL Server. {sync.Message}";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi khi lưu tin tức: " + ex.Message;
        }
        return RedirectToAction(nameof(TinTuc));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteTinTuc(string id)
    {
        if (EnsureAdmin() is { } redir) return redir;
        _repo.DeleteTinTuc(id);
        _xmlHelper.ExportDbToXml("TinTuc");
        TempData["Success"] = $"Đã xóa tin tức [{id}] và đồng bộ TinTuc.xml.";
        return RedirectToAction(nameof(TinTuc));
    }

    // ======================== CRUD TÀI KHOẢN ========================
    public IActionResult TaiKhoan(string? editId = null)
    {
        if (EnsureAdmin() is { } redir) return redir;
        ViewBag.EditItem = !string.IsNullOrWhiteSpace(editId) ? _repo.GetTaiKhoanByUsername(editId) : null;
        return View(_repo.GetAllTaiKhoans());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SaveTaiKhoan(TaiKhoan model)
    {
        if (EnsureAdmin() is { } redir) return redir;
        model.DiaChi ??= string.Empty;
        ModelState.Remove(nameof(model.DiaChi));

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Không thể lưu tài khoản: " + CollectModelErrors();
            return RedirectToAction(nameof(TaiKhoan));
        }

        try
        {
            _repo.UpsertTaiKhoan(model);
            var sync = _xmlHelper.ExportDbToXml("TaiKhoan");
            TempData["Success"] = $"Đã lưu tài khoản [{model.TenDangNhap}] vào SQL Server. {sync.Message}";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi khi lưu tài khoản: " + ex.Message;
        }
        return RedirectToAction(nameof(TaiKhoan));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteTaiKhoan(string id)
    {
        if (EnsureAdmin() is { } redir) return redir;
        if (string.Equals(id, HttpContext.Session.GetUserName(), StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Không thể tự xóa tài khoản Admin đang đăng nhập.";
            return RedirectToAction(nameof(TaiKhoan));
        }

        if (_repo.DeleteTaiKhoan(id, out var err))
        {
            _xmlHelper.ExportDbToXml("TaiKhoan");
            TempData["Success"] = $"Đã xóa tài khoản [{id}] và đồng bộ TaiKhoan.xml.";
        }
        else
        {
            TempData["Error"] = err;
        }
        return RedirectToAction(nameof(TaiKhoan));
    }
}
