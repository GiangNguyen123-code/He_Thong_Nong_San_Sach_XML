using System.ComponentModel.DataAnnotations;

namespace WebBanNongSanXML.Models;

public class DanhMuc
{
    [Required(ErrorMessage = "Vui lòng nhập mã danh mục")]
    [StringLength(20)]
    public string MaDM { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
    [StringLength(100)]
    public string TenDM { get; set; } = string.Empty;

    [StringLength(500)]
    public string MoTa { get; set; } = string.Empty;
}

public class NongSan
{
    [Required(ErrorMessage = "Vui lòng nhập mã nông sản")]
    [StringLength(20)]
    public string MaNS { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên nông sản")]
    [StringLength(150)]
    public string TenNS { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn danh mục")]
    [StringLength(20)]
    public string MaDM { get; set; } = string.Empty;

    public string TenDM { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập đơn vị tính")]
    [StringLength(50)]
    public string DonViTinh { get; set; } = string.Empty;

    [Range(1, 999999999, ErrorMessage = "Giá bán phải lớn hơn 0")]
    public decimal GiaBan { get; set; }

    [Range(0, 999999, ErrorMessage = "Số lượng tồn không được âm")]
    public int SoLuongTon { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập xuất xứ")]
    [StringLength(100)]
    public string XuatXu { get; set; } = string.Empty;

    public string MoTa { get; set; } = string.Empty;

    [StringLength(300)]
    public string HinhAnh { get; set; } = "/images/products/default.svg";

    [Range(0, int.MaxValue)]
    public int LuotBan { get; set; }

    public bool DangBan { get; set; } = true;
}

public class TaiKhoan
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    [StringLength(50, MinimumLength = 3)]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [StringLength(100, MinimumLength = 4)]
    public string MatKhau { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [StringLength(120)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [StringLength(20)]
    public string SDT { get; set; } = string.Empty;

    [StringLength(300)]
    public string DiaChi { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Quyen { get; set; } = "KhachHang";
}

public class DonHang
{
    [Required]
    [StringLength(20)]
    public string MaDH { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string TenDangNhap { get; set; } = string.Empty;

    public string HoTenKhach { get; set; } = string.Empty;

    public DateTime NgayDat { get; set; } = DateTime.Now;

    public decimal TongTien { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
    [StringLength(300)]
    public string DiaChiGiao { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string TrangThai { get; set; } = "ChoXacNhan";

    public List<ChiTietDonHang> ChiTietDonHangs { get; set; } = new();
}

public class ChiTietDonHang
{
    public string MaDH { get; set; } = string.Empty;
    public string MaNS { get; set; } = string.Empty;
    public string TenNS { get; set; } = string.Empty;
    public string HinhAnh { get; set; } = string.Empty;
    public string DonViTinh { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}

public class TinTuc
{
    [Required(ErrorMessage = "Vui lòng nhập mã tin")]
    [StringLength(20)]
    public string MaTin { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề")]
    [StringLength(250)]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tóm tắt")]
    [StringLength(500)]
    public string TomTat { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập nội dung")]
    public string NoiDung { get; set; } = string.Empty;

    public DateTime NgayDang { get; set; } = DateTime.Now;

    [StringLength(300)]
    public string HinhAnh { get; set; } = "/images/news/tin-cong-nghe-xml.svg";
}

public class CartItem
{
    public string MaNS { get; set; } = string.Empty;
    public string TenNS { get; set; } = string.Empty;
    public string DonViTinh { get; set; } = string.Empty;
    public string HinhAnh { get; set; } = string.Empty;
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public int SoLuongTon { get; set; }
    public decimal ThanhTien => DonGia * SoLuong;
}
