namespace WebBanNongSanXML.Models;

public class XmlValidationError
{
    public int LineNumber { get; set; }
    public int LinePosition { get; set; }
    public string Severity { get; set; } = "Error";
    public string Message { get; set; } = string.Empty;
}

public class XmlValidationResult
{
    public bool IsValid => Errors.Count == 0;
    public string EntityName { get; set; } = string.Empty;
    public string SchemaFile { get; set; } = string.Empty;
    public List<XmlValidationError> Errors { get; set; } = new();
    public string Summary => IsValid
        ? $"Hợp lệ 100%! Tài liệu XML tuân thủ đầy đủ lược đồ {SchemaFile}."
        : $"Phát hiện {Errors.Count} lỗi vi phạm lược đồ {SchemaFile}.";
}

public class XmlSyncReport
{
    public bool Success { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty; // DB -> XML | XML -> DB
    public int RecordCount { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public XmlValidationResult? ValidationResult { get; set; }
}

public class RssFeedItem
{
    public string Title { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string PubDate { get; set; } = string.Empty;
    public string Guid { get; set; } = string.Empty;
}

public class HomeViewModel
{
    public List<DanhMuc> DanhMucs { get; set; } = new();
    public List<NongSan> BanChayNhat { get; set; } = new();
    public List<NongSan> DangBan { get; set; } = new();
    public List<TinTuc> TinTucMoi { get; set; } = new();
    public int TongSanPham { get; set; }
    public int TongDanhMuc { get; set; }
    public int TongDonHang { get; set; }
    public int TongFileXml { get; set; }
}

public class ProductFilterViewModel
{
    public string? Keyword { get; set; }
    public string? MaDM { get; set; }
    public string? XuatXu { get; set; }
    public decimal? GiaMin { get; set; }
    public decimal? GiaMax { get; set; }
    public string? SortBy { get; set; }
    public string ExecutedXPath { get; set; } = string.Empty;
    public List<DanhMuc> DanhMucs { get; set; } = new();
    public List<string> XuatXus { get; set; } = new();
    public List<NongSan> Results { get; set; } = new();
}

public class XmlStudioViewModel
{
    public string SelectedEntity { get; set; } = "NongSan";
    public string RawXml { get; set; } = string.Empty;
    public string RawXsd { get; set; } = string.Empty;
    public string XmlFilePath { get; set; } = string.Empty;
    public string XsdFilePath { get; set; } = string.Empty;
    public DateTime? LastModified { get; set; }
    public List<XmlEntityFileStatus> FileStatuses { get; set; } = new();
    public XmlValidationResult? ValidationResult { get; set; }
    public XmlSyncReport? SyncReport { get; set; }
    public string? XsltType { get; set; }
    public string? XsltKeyword { get; set; }
    public string? XsltFilter2 { get; set; }
    public string? XsltHtmlOutput { get; set; }
    public string? XPathQuery { get; set; }
    public List<string>? XPathMatches { get; set; }
    public string? XPathError { get; set; }
}

public class XmlEntityFileStatus
{
    public string EntityKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string XmlFileName { get; set; } = string.Empty;
    public string XsdFileName { get; set; } = string.Empty;
    public bool XmlExists { get; set; }
    public bool XsdExists { get; set; }
    public long SizeBytes { get; set; }
    public DateTime? LastUpdated { get; set; }
    public bool SupportsDbSync { get; set; } = true;
}

public class AdminDashboardViewModel
{
    public int TongDanhMuc { get; set; }
    public int TongNongSan { get; set; }
    public int TongDonHang { get; set; }
    public int DonChoXacNhan { get; set; }
    public int TongTaiKhoan { get; set; }
    public int TongTinTuc { get; set; }
    public decimal DoanhThuHoanThanh { get; set; }
    public List<DonHang> DonHangMoiNhat { get; set; } = new();
    public List<NongSan> SapHetHang { get; set; } = new();
    public List<XmlEntityFileStatus> XmlStatuses { get; set; } = new();
}

public class ChatbotRequest
{
    public string Message { get; set; } = string.Empty;
}

public class ChatbotResponse
{
    public string Reply { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty; // ChatbotFAQ.xml | NongSan.xml | Combined
    public List<ChatbotProductSuggestion> Products { get; set; } = new();
    public List<string> Suggestions { get; set; } = new();
}

public class ChatbotProductSuggestion
{
    public string MaNS { get; set; } = string.Empty;
    public string TenNS { get; set; } = string.Empty;
    public decimal GiaBan { get; set; }
    public string DonViTinh { get; set; } = string.Empty;
    public int SoLuongTon { get; set; }
    public string XuatXu { get; set; } = string.Empty;
}
