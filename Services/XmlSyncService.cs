using WebBanNongSanXML.Models;

namespace WebBanNongSanXML.Services;

/// <summary>
/// Dịch vụ điều phối đồng bộ dữ liệu hai chiều SQL Server <-> XML (wwwroot/xml_data/).
/// </summary>
public class XmlSyncService
{
    private readonly XmlHelperService _xmlHelper;
    private readonly ILogger<XmlSyncService> _logger;

    private static readonly (string Key, string DisplayName, bool DbBacked)[] Entities =
    {
        ("DanhMuc", "Danh mục nông sản", true),
        ("NongSan", "Sản phẩm nông sản", true),
        ("TaiKhoan", "Tài khoản người dùng", true),
        ("DonHang", "Đơn hàng & Chi tiết", true),
        ("TinTuc", "Tin tức nông nghiệp", true),
        ("ChatbotFAQ", "Dữ liệu hỏi đáp Chatbot", false)
    };

    public XmlSyncService(XmlHelperService xmlHelper, ILogger<XmlSyncService> logger)
    {
        _xmlHelper = xmlHelper;
        _logger = logger;
    }

    public List<XmlSyncReport> SyncAllDbToXml()
    {
        var reports = new List<XmlSyncReport>();
        foreach (var (key, _, dbBacked) in Entities)
        {
            if (!dbBacked) continue;
            try
            {
                reports.Add(_xmlHelper.ExportDbToXml(key));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi đồng bộ bảng {Entity} ra XML.", key);
                reports.Add(new XmlSyncReport
                {
                    Success = false,
                    EntityName = key,
                    Direction = "SQL Server → XML",
                    Message = $"Lỗi đồng bộ: {ex.Message}"
                });
            }
        }
        return reports;
    }

    public XmlSyncReport SyncTableDbToXml(string entityName) => _xmlHelper.ExportDbToXml(entityName);

    public XmlSyncReport SyncXmlToDb(string entityName, string? rawXmlOverride = null)
        => _xmlHelper.ImportXmlToDb(entityName, rawXmlOverride);

    public List<XmlEntityFileStatus> GetAllEntityStatuses()
    {
        var list = new List<XmlEntityFileStatus>();
        foreach (var (key, display, dbBacked) in Entities)
        {
            var xmlPath = _xmlHelper.GetXmlPath(key);
            var xsdPath = _xmlHelper.GetXsdPath(key);
            var fi = File.Exists(xmlPath) ? new FileInfo(xmlPath) : null;
            list.Add(new XmlEntityFileStatus
            {
                EntityKey = key,
                DisplayName = display,
                XmlFileName = $"{key}.xml",
                XsdFileName = $"{key}.xsd",
                XmlExists = fi != null,
                XsdExists = File.Exists(xsdPath),
                SizeBytes = fi?.Length ?? 0,
                LastUpdated = fi?.LastWriteTime,
                SupportsDbSync = dbBacked
            });
        }
        return list;
    }

    /// <summary>
    /// Tạo nhanh mẫu XML vi phạm ràng buộc XSD để giảng viên & sinh viên demo kiểm định dòng/cột ngay trên XML Studio.
    /// </summary>
    public string GetSampleInvalidXml(string entityName) => XmlHelperService.NormalizeEntity(entityName) switch
    {
        "NongSan" => """
<?xml version="1.0" encoding="utf-8"?>
<DanhSachNongSan xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="NongSan.xsd">
  <NongSan>
    <MaNS></MaNS>
    <TenNS>Dâu Tây Test Lỗi XSD</TenNS>
    <MaDM>DM01</MaDM>
    <DonViTinh>Hộp 500g</DonViTinh>
    <GiaBan>-50000</GiaBan>
    <SoLuongTon>-10</SoLuongTon>
    <XuatXu>Đà Lạt</XuatXu>
    <LuotBan>0</LuotBan>
    <DangBan>khong_hop_le</DangBan>
  </NongSan>
</DanhSachNongSan>
""",
        "DonHang" => """
<?xml version="1.0" encoding="utf-8"?>
<DanhSachDonHang xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="DonHang.xsd">
  <DonHang>
    <MaDH>DH999</MaDH>
    <TenDangNhap>khachhang1</TenDangNhap>
    <NgayDat>ngay-sai-dinh-dang</NgayDat>
    <TongTien>-1000</TongTien>
    <DiaChiGiao>Đà Nẵng</DiaChiGiao>
    <TrangThai>TrangThaiKhongTonTai</TrangThai>
    <ChiTietDonHangs>
      <ChiTietDonHang>
        <MaNS>NS01</MaNS>
        <SoLuong>0</SoLuong>
        <DonGia>-20000</DonGia>
        <ThanhTien>0</ThanhTien>
      </ChiTietDonHang>
    </ChiTietDonHangs>
  </DonHang>
</DanhSachDonHang>
""",
        "TaiKhoan" => """
<?xml version="1.0" encoding="utf-8"?>
<DanhSachTaiKhoan xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="TaiKhoan.xsd">
  <TaiKhoan>
    <TenDangNhap>ab</TenDangNhap>
    <MatKhau>12</MatKhau>
    <HoTen>Người Dùng Lỗi</HoTen>
    <Email>email-khong-co-a-cong</Email>
    <SDT>abc123</SDT>
    <Quyen>SuperHacker</Quyen>
  </TaiKhoan>
</DanhSachTaiKhoan>
""",
        "TinTuc" => """
<?xml version="1.0" encoding="utf-8"?>
<DanhSachTinTuc xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="TinTuc.xsd">
  <TinTuc>
    <MaTin></MaTin>
    <TieuDe>Ngắn</TieuDe>
    <TomTat>OK</TomTat>
    <NoiDung>Ngắn</NoiDung>
    <NgayDang>2026/99/99</NgayDang>
  </TinTuc>
</DanhSachTinTuc>
""",
        "DanhMuc" => """
<?xml version="1.0" encoding="utf-8"?>
<DanhSachDanhMuc xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="DanhMuc.xsd">
  <DanhMuc>
    <MaDM></MaDM>
    <TenDM>A</TenDM>
    <MoTa>Thiếu mã danh mục hợp lệ</MoTa>
  </DanhMuc>
</DanhSachDanhMuc>
""",
        _ => """
<?xml version="1.0" encoding="utf-8"?>
<DanhSachFAQ xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="ChatbotFAQ.xsd">
  <FAQ>
    <MaFAQ></MaFAQ>
    <TuKhoa></TuKhoa>
    <CauHoi>?</CauHoi>
    <CauTraLoi>No</CauTraLoi>
  </FAQ>
</DanhSachFAQ>
"""
    };
}
