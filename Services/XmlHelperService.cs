using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;
using WebBanNongSanXML.Models;

namespace WebBanNongSanXML.Services;

public class XmlHelperService
{
    private static readonly XNamespace XsiNs = "http://www.w3.org/2001/XMLSchema-instance";
    private const string VnUpper = "ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠƯẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼẾỀỂỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪỬỮỰỲỴỶỸ";
    private const string VnLower = "abcdefghijklmnopqrstuvwxyzàáâãèéêìíòóôõùúăđĩũơưạảấầẩẫậắằẳẵặẹẻẽếềểễệỉịọỏốồổỗộớờởỡợụủứừửữựỳỵỷỹ";

    private readonly SqlRepository _repo;
    private readonly IWebHostEnvironment _env;

    public string XmlDataFolder => Path.Combine(_env.WebRootPath, "xml_data");

    public XmlHelperService(SqlRepository repo, IWebHostEnvironment env)
    {
        _repo = repo;
        _env = env;
        Directory.CreateDirectory(XmlDataFolder);
    }

    public string GetXmlPath(string entityName) => Path.Combine(XmlDataFolder, $"{NormalizeEntity(entityName)}.xml");
    public string GetXsdPath(string entityName) => Path.Combine(XmlDataFolder, $"{NormalizeEntity(entityName)}.xsd");

    public static string NormalizeEntity(string entityName) => entityName.Trim() switch
    {
        var s when s.Equals("DanhMuc", StringComparison.OrdinalIgnoreCase) => "DanhMuc",
        var s when s.Equals("NongSan", StringComparison.OrdinalIgnoreCase) => "NongSan",
        var s when s.Equals("TaiKhoan", StringComparison.OrdinalIgnoreCase) => "TaiKhoan",
        var s when s.Equals("DonHang", StringComparison.OrdinalIgnoreCase) => "DonHang",
        var s when s.Equals("TinTuc", StringComparison.OrdinalIgnoreCase) => "TinTuc",
        var s when s.Equals("ChatbotFAQ", StringComparison.OrdinalIgnoreCase) => "ChatbotFAQ",
        _ => throw new ArgumentException($"Thực thể XML không được hỗ trợ: {entityName}")
    };

    public string ReadRawXml(string entityName)
    {
        var path = GetXmlPath(entityName);
        return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : string.Empty;
    }

    public string ReadRawXsd(string entityName)
    {
        var path = GetXsdPath(entityName);
        return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : string.Empty;
    }

    private static string SerializeDocument(XDocument doc)
    {
        var settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            Encoding = new UTF8Encoding(false),
            OmitXmlDeclaration = false
        };
        using var ms = new MemoryStream();
        using (var writer = XmlWriter.Create(ms, settings))
        {
            doc.Save(writer);
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    // =========================================================================
    // 1. EXPORT DATABASE -> XML
    // =========================================================================
    public XmlSyncReport ExportDbToXml(string entityName)
    {
        var entity = NormalizeEntity(entityName);
        if (entity == "ChatbotFAQ")
        {
            var rawFaq = ReadRawXml("ChatbotFAQ");
            var valFaq = ValidateXmlWithXsd(rawFaq, "ChatbotFAQ");
            return new XmlSyncReport
            {
                Success = valFaq.IsValid,
                EntityName = entity,
                Direction = "XML (Static)",
                RecordCount = File.Exists(GetXmlPath(entity)) ? XDocument.Load(GetXmlPath(entity)).Descendants("FAQ").Count() : 0,
                Message = "ChatbotFAQ.xml là tệp tri thức XML thuần (không có bảng SQL riêng).",
                ValidationResult = valFaq
            };
        }

        XDocument doc;
        int count;

        switch (entity)
        {
            case "DanhMuc":
                var dms = _repo.GetAllDanhMucs();
                count = dms.Count;
                doc = new XDocument(
                    new XDeclaration("1.0", "utf-8", null),
                    new XElement("DanhSachDanhMuc",
                        new XAttribute(XNamespace.Xmlns + "xsi", XsiNs),
                        new XAttribute(XsiNs + "noNamespaceSchemaLocation", "DanhMuc.xsd"),
                        dms.Select(d => new XElement("DanhMuc",
                            new XElement("MaDM", d.MaDM),
                            new XElement("TenDM", d.TenDM),
                            new XElement("MoTa", d.MoTa)))));
                break;

            case "NongSan":
                var nss = _repo.GetAllNongSans();
                count = nss.Count;
                doc = new XDocument(
                    new XDeclaration("1.0", "utf-8", null),
                    new XElement("DanhSachNongSan",
                        new XAttribute(XNamespace.Xmlns + "xsi", XsiNs),
                        new XAttribute(XsiNs + "noNamespaceSchemaLocation", "NongSan.xsd"),
                        nss.Select(n => new XElement("NongSan",
                            new XElement("MaNS", n.MaNS),
                            new XElement("TenNS", n.TenNS),
                            new XElement("MaDM", n.MaDM),
                            new XElement("TenDM", n.TenDM),
                            new XElement("DonViTinh", n.DonViTinh),
                            new XElement("GiaBan", n.GiaBan.ToString("0", CultureInfo.InvariantCulture)),
                            new XElement("SoLuongTon", n.SoLuongTon.ToString(CultureInfo.InvariantCulture)),
                            new XElement("XuatXu", n.XuatXu),
                            new XElement("MoTa", n.MoTa),
                            new XElement("HinhAnh", n.HinhAnh),
                            new XElement("LuotBan", n.LuotBan.ToString(CultureInfo.InvariantCulture)),
                            new XElement("DangBan", n.DangBan ? "true" : "false")))));
                break;

            case "TaiKhoan":
                var tks = _repo.GetAllTaiKhoans();
                count = tks.Count;
                doc = new XDocument(
                    new XDeclaration("1.0", "utf-8", null),
                    new XElement("DanhSachTaiKhoan",
                        new XAttribute(XNamespace.Xmlns + "xsi", XsiNs),
                        new XAttribute(XsiNs + "noNamespaceSchemaLocation", "TaiKhoan.xsd"),
                        tks.Select(t => new XElement("TaiKhoan",
                            new XElement("TenDangNhap", t.TenDangNhap),
                            new XElement("MatKhau", t.MatKhau),
                            new XElement("HoTen", t.HoTen),
                            new XElement("Email", t.Email),
                            new XElement("SDT", t.SDT),
                            new XElement("DiaChi", t.DiaChi),
                            new XElement("Quyen", t.Quyen)))));
                break;

            case "DonHang":
                var dhs = _repo.GetAllDonHangs();
                count = dhs.Count;
                doc = BuildOrdersXDocument(dhs);
                break;

            case "TinTuc":
                var tins = _repo.GetAllTinTucs();
                count = tins.Count;
                doc = new XDocument(
                    new XDeclaration("1.0", "utf-8", null),
                    new XElement("DanhSachTinTuc",
                        new XAttribute(XNamespace.Xmlns + "xsi", XsiNs),
                        new XAttribute(XsiNs + "noNamespaceSchemaLocation", "TinTuc.xsd"),
                        tins.Select(t => new XElement("TinTuc",
                            new XElement("MaTin", t.MaTin),
                            new XElement("TieuDe", t.TieuDe),
                            new XElement("TomTat", t.TomTat),
                            new XElement("NoiDung", t.NoiDung),
                            new XElement("NgayDang", t.NgayDang.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
                            new XElement("HinhAnh", t.HinhAnh)))));
                break;

            default:
                throw new ArgumentException($"Không hỗ trợ xuất bảng {entity}");
        }

        var xmlString = SerializeDocument(doc);
        var xmlPath = GetXmlPath(entity);
        File.WriteAllText(xmlPath, xmlString, new UTF8Encoding(false));

        var validation = ValidateXmlWithXsd(xmlString, entity);
        return new XmlSyncReport
        {
            Success = validation.IsValid,
            EntityName = entity,
            Direction = "SQL Server → XML",
            RecordCount = count,
            Message = validation.IsValid
                ? $"Đã xuất thành công {count} bản ghi từ bảng [{entity}] ra file {entity}.xml (đạt chuẩn XSD)."
                : $"Đã xuất {count} bản ghi nhưng phát hiện cảnh báo XSD: {validation.Summary}",
            ValidationResult = validation
        };
    }

    public XDocument BuildOrdersXDocument(IEnumerable<DonHang> orders)
    {
        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("DanhSachDonHang",
                new XAttribute(XNamespace.Xmlns + "xsi", XsiNs),
                new XAttribute(XsiNs + "noNamespaceSchemaLocation", "DonHang.xsd"),
                orders.Select(d => new XElement("DonHang",
                    new XElement("MaDH", d.MaDH),
                    new XElement("TenDangNhap", d.TenDangNhap),
                    new XElement("HoTenKhach", d.HoTenKhach),
                    new XElement("NgayDat", d.NgayDat.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)),
                    new XElement("TongTien", d.TongTien.ToString("0", CultureInfo.InvariantCulture)),
                    new XElement("DiaChiGiao", d.DiaChiGiao),
                    new XElement("TrangThai", d.TrangThai),
                    new XElement("ChiTietDonHangs",
                        d.ChiTietDonHangs.Select(ct => new XElement("ChiTietDonHang",
                            new XElement("MaNS", ct.MaNS),
                            new XElement("TenNS", ct.TenNS),
                            new XElement("SoLuong", ct.SoLuong.ToString(CultureInfo.InvariantCulture)),
                            new XElement("DonGia", ct.DonGia.ToString("0", CultureInfo.InvariantCulture)),
                            new XElement("ThanhTien", ct.ThanhTien.ToString("0", CultureInfo.InvariantCulture)))))))));
    }

    public XmlValidationResult ValidateNewOrderWithXsd(DonHang newOrder)
    {
        var doc = BuildOrdersXDocument(new[] { newOrder });
        var xml = SerializeDocument(doc);
        return ValidateXmlWithXsd(xml, "DonHang");
    }

    // =========================================================================
    // 2. IMPORT XML -> DATABASE (CÓ KIỂM ĐỊNH XSD TRƯỚC KHI CẬP NHẬT)
    // =========================================================================
    public XmlSyncReport ImportXmlToDb(string entityName, string? rawXmlOverride = null)
    {
        var entity = NormalizeEntity(entityName);
        var xmlPath = GetXmlPath(entity);
        var xmlContent = !string.IsNullOrWhiteSpace(rawXmlOverride)
            ? rawXmlOverride
            : (File.Exists(xmlPath) ? File.ReadAllText(xmlPath, Encoding.UTF8) : string.Empty);

        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            return new XmlSyncReport
            {
                Success = false,
                EntityName = entity,
                Direction = "XML → SQL Server",
                Message = $"Không tìm thấy nội dung XML cho {entity}."
            };
        }

        // Bước 1: Kiểm định tính hợp lệ bằng XSD
        var validation = ValidateXmlWithXsd(xmlContent, entity);
        if (!validation.IsValid)
        {
            return new XmlSyncReport
            {
                Success = false,
                EntityName = entity,
                Direction = "XML → SQL Server",
                Message = $"Từ chối cập nhật vào SQL Server! File XML vi phạm lược đồ {entity}.xsd ({validation.Errors.Count} lỗi).",
                ValidationResult = validation
            };
        }

        // Nếu là ChatbotFAQ thì chỉ lưu lại file XML hợp lệ
        if (entity == "ChatbotFAQ")
        {
            File.WriteAllText(xmlPath, xmlContent, new UTF8Encoding(false));
            var faqCount = XDocument.Parse(xmlContent).Descendants("FAQ").Count();
            return new XmlSyncReport
            {
                Success = true,
                EntityName = entity,
                Direction = "XML Studio → ChatbotFAQ.xml",
                RecordCount = faqCount,
                Message = $"Đã lưu thành công {faqCount} câu hỏi tư vấn vào ChatbotFAQ.xml (đạt chuẩn XSD).",
                ValidationResult = validation
            };
        }

        // Bước 2: Phân tích XML bằng LINQ to XML và cập nhật vào SQL Server
        try
        {
            var doc = XDocument.Parse(xmlContent);
            int count = 0;

            switch (entity)
            {
                case "DanhMuc":
                    foreach (var el in doc.Root!.Elements("DanhMuc"))
                    {
                        _repo.UpsertDanhMuc(new DanhMuc
                        {
                            MaDM = el.Element("MaDM")!.Value.Trim(),
                            TenDM = el.Element("TenDM")!.Value.Trim(),
                            MoTa = el.Element("MoTa")?.Value ?? string.Empty
                        });
                        count++;
                    }
                    break;

                case "NongSan":
                    foreach (var el in doc.Root!.Elements("NongSan"))
                    {
                        _repo.UpsertNongSan(new NongSan
                        {
                            MaNS = el.Element("MaNS")!.Value.Trim(),
                            TenNS = el.Element("TenNS")!.Value.Trim(),
                            MaDM = el.Element("MaDM")!.Value.Trim(),
                            DonViTinh = el.Element("DonViTinh")!.Value.Trim(),
                            GiaBan = decimal.Parse(el.Element("GiaBan")!.Value, CultureInfo.InvariantCulture),
                            SoLuongTon = int.Parse(el.Element("SoLuongTon")!.Value, CultureInfo.InvariantCulture),
                            XuatXu = el.Element("XuatXu")!.Value.Trim(),
                            MoTa = el.Element("MoTa")?.Value ?? string.Empty,
                            HinhAnh = el.Element("HinhAnh")?.Value ?? "/images/products/default.svg",
                            LuotBan = int.Parse(el.Element("LuotBan")!.Value, CultureInfo.InvariantCulture),
                            DangBan = bool.Parse(el.Element("DangBan")!.Value)
                        });
                        count++;
                    }
                    break;

                case "TaiKhoan":
                    foreach (var el in doc.Root!.Elements("TaiKhoan"))
                    {
                        _repo.UpsertTaiKhoan(new TaiKhoan
                        {
                            TenDangNhap = el.Element("TenDangNhap")!.Value.Trim(),
                            MatKhau = el.Element("MatKhau")!.Value,
                            HoTen = el.Element("HoTen")!.Value.Trim(),
                            Email = el.Element("Email")!.Value.Trim(),
                            SDT = el.Element("SDT")!.Value.Trim(),
                            DiaChi = el.Element("DiaChi")?.Value ?? string.Empty,
                            Quyen = el.Element("Quyen")!.Value.Trim()
                        });
                        count++;
                    }
                    break;

                case "DonHang":
                    foreach (var el in doc.Root!.Elements("DonHang"))
                    {
                        var order = new DonHang
                        {
                            MaDH = el.Element("MaDH")!.Value.Trim(),
                            TenDangNhap = el.Element("TenDangNhap")!.Value.Trim(),
                            NgayDat = DateTime.Parse(el.Element("NgayDat")!.Value, CultureInfo.InvariantCulture),
                            TongTien = decimal.Parse(el.Element("TongTien")!.Value, CultureInfo.InvariantCulture),
                            DiaChiGiao = el.Element("DiaChiGiao")!.Value.Trim(),
                            TrangThai = el.Element("TrangThai")!.Value.Trim(),
                            ChiTietDonHangs = el.Element("ChiTietDonHangs")?.Elements("ChiTietDonHang").Select(ct => new ChiTietDonHang
                            {
                                MaDH = el.Element("MaDH")!.Value.Trim(),
                                MaNS = ct.Element("MaNS")!.Value.Trim(),
                                SoLuong = int.Parse(ct.Element("SoLuong")!.Value, CultureInfo.InvariantCulture),
                                DonGia = decimal.Parse(ct.Element("DonGia")!.Value, CultureInfo.InvariantCulture),
                                ThanhTien = decimal.Parse(ct.Element("ThanhTien")!.Value, CultureInfo.InvariantCulture)
                            }).ToList() ?? new List<ChiTietDonHang>()
                        };
                        _repo.UpsertDonHangWithItems(order);
                        count++;
                    }
                    break;

                case "TinTuc":
                    foreach (var el in doc.Root!.Elements("TinTuc"))
                    {
                        _repo.UpsertTinTuc(new TinTuc
                        {
                            MaTin = el.Element("MaTin")!.Value.Trim(),
                            TieuDe = el.Element("TieuDe")!.Value.Trim(),
                            TomTat = el.Element("TomTat")!.Value.Trim(),
                            NoiDung = el.Element("NoiDung")!.Value.Trim(),
                            NgayDang = DateTime.Parse(el.Element("NgayDang")!.Value, CultureInfo.InvariantCulture),
                            HinhAnh = el.Element("HinhAnh")?.Value ?? "/images/news/tin-cong-nghe-xml.svg"
                        });
                        count++;
                    }
                    break;
            }

            // Lưu XML sạch và đồng bộ lại từ DB để đồng nhất dữ liệu liên kết
            ExportDbToXml(entity);

            return new XmlSyncReport
            {
                Success = true,
                EntityName = entity,
                Direction = "XML → SQL Server",
                RecordCount = count,
                Message = $"Đã kiểm định XSD hợp lệ và cập nhật thành công {count} bản ghi từ {entity}.xml vào SQL Server!",
                ValidationResult = validation
            };
        }
        catch (Exception ex)
        {
            return new XmlSyncReport
            {
                Success = false,
                EntityName = entity,
                Direction = "XML → SQL Server",
                Message = $"Lỗi khi ghi vào SQL Server (kiểm tra khóa ngoại/dữ liệu): {ex.Message}",
                ValidationResult = validation
            };
        }
    }

    // =========================================================================
    // 3. VALIDATE XML VỚI XSD (XmlSchemaSet) - BÁO LỖI CHI TIẾT DÒNG / CỘT
    // =========================================================================
    public XmlValidationResult ValidateXmlWithXsd(string xmlContent, string entityName)
    {
        var entity = NormalizeEntity(entityName);
        var xsdFile = $"{entity}.xsd";
        var xsdPath = GetXsdPath(entity);

        var result = new XmlValidationResult
        {
            EntityName = entity,
            SchemaFile = xsdFile
        };

        if (!File.Exists(xsdPath))
        {
            result.Errors.Add(new XmlValidationError
            {
                LineNumber = 0,
                LinePosition = 0,
                Severity = "Error",
                Message = $"Không tìm thấy tệp lược đồ {xsdFile} tại thư mục wwwroot/xml_data/."
            });
            return result;
        }

        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            result.Errors.Add(new XmlValidationError
            {
                LineNumber = 1,
                LinePosition = 1,
                Severity = "Error",
                Message = "Nội dung XML đang trống."
            });
            return result;
        }

        try
        {
            var schemas = new XmlSchemaSet();
            schemas.Add(string.Empty, xsdPath);
            schemas.Compile();

            var settings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                Schemas = schemas,
                DtdProcessing = DtdProcessing.Prohibit,
                ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings
            };

            settings.ValidationEventHandler += (_, args) =>
            {
                result.Errors.Add(new XmlValidationError
                {
                    LineNumber = args.Exception?.LineNumber ?? 0,
                    LinePosition = args.Exception?.LinePosition ?? 0,
                    Severity = args.Severity.ToString(),
                    Message = args.Message
                });
            };

            using var sr = new StringReader(xmlContent);
            using var reader = XmlReader.Create(sr, settings);
            while (reader.Read()) { }
        }
        catch (XmlException xmlEx)
        {
            result.Errors.Add(new XmlValidationError
            {
                LineNumber = xmlEx.LineNumber,
                LinePosition = xmlEx.LinePosition,
                Severity = "SyntaxError",
                Message = $"Lỗi cú pháp XML (Well-formedness): {xmlEx.Message}"
            });
        }
        catch (Exception ex)
        {
            result.Errors.Add(new XmlValidationError
            {
                LineNumber = 0,
                LinePosition = 0,
                Severity = "Error",
                Message = ex.Message
            });
        }

        return result;
    }

    // =========================================================================
    // 4. BIẾN ĐỔI XML SANG HTML BẰNG XSLT (XslCompiledTransform + <xsl:param>)
    // =========================================================================
    public string TransformXsltToHtml(string xsltType, Dictionary<string, string>? parameters = null)
    {
        var (xmlFile, xsltFile) = xsltType.Trim() switch
        {
            var s when s.Equals("NongSan", StringComparison.OrdinalIgnoreCase) || s.Equals("DanhSachNongSan", StringComparison.OrdinalIgnoreCase)
                => ("NongSan.xml", "DanhSachNongSan.xslt"),
            var s when s.Equals("DonHang", StringComparison.OrdinalIgnoreCase) || s.Equals("ChiTietDonHang", StringComparison.OrdinalIgnoreCase)
                => ("DonHang.xml", "ChiTietDonHang.xslt"),
            var s when s.Equals("TinTuc", StringComparison.OrdinalIgnoreCase) || s.Equals("DanhSachTinTuc", StringComparison.OrdinalIgnoreCase)
                => ("TinTuc.xml", "DanhSachTinTuc.xslt"),
            _ => throw new ArgumentException($"Mẫu XSLT không tồn tại: {xsltType}")
        };

        var xmlPath = Path.Combine(XmlDataFolder, xmlFile);
        var xsltPath = Path.Combine(XmlDataFolder, xsltFile);

        if (!File.Exists(xmlPath))
        {
            ExportDbToXml(Path.GetFileNameWithoutExtension(xmlFile));
        }

        var transform = new XslCompiledTransform();
        transform.Load(xsltPath);

        var args = new XsltArgumentList();
        if (parameters != null)
        {
            foreach (var kv in parameters)
            {
                args.AddParam(kv.Key, string.Empty, kv.Value ?? string.Empty);
            }
        }

        using var sw = new StringWriter();
        using var xmlReader = XmlReader.Create(xmlPath);
        transform.Transform(xmlReader, args, sw);
        return sw.ToString();
    }

    // =========================================================================
    // 5. TÌM KIẾM & LỌC NÔNG SẢN TRỰC TIẾP TRÊN XML BẰNG XPATH & LINQ TO XML
    // =========================================================================
    public List<NongSan> SearchByXPath(
        string? keyword,
        string? maDM,
        string? xuatXu,
        decimal? giaMin,
        decimal? giaMax,
        string? sortBy,
        out string executedXPath,
        bool onlyActive = true)
    {
        var xmlPath = GetXmlPath("NongSan");
        if (!File.Exists(xmlPath))
        {
            ExportDbToXml("NongSan");
        }

        var predicates = new List<string>();
        if (onlyActive)
        {
            predicates.Add("DangBan = 'true'");
        }
        if (!string.IsNullOrWhiteSpace(maDM))
        {
            predicates.Add($"MaDM = {XPathLiteral(maDM.Trim())}");
        }
        if (!string.IsNullOrWhiteSpace(xuatXu))
        {
            var xxLower = xuatXu.Trim().ToLowerInvariant();
            predicates.Add($"contains(translate(XuatXu, '{VnUpper}', '{VnLower}'), {XPathLiteral(xxLower)})");
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kwLower = keyword.Trim().ToLowerInvariant();
            var lit = XPathLiteral(kwLower);
            predicates.Add($"(contains(translate(TenNS, '{VnUpper}', '{VnLower}'), {lit}) or contains(translate(XuatXu, '{VnUpper}', '{VnLower}'), {lit}) or contains(translate(MoTa, '{VnUpper}', '{VnLower}'), {lit}) or contains(translate(MaNS, '{VnUpper}', '{VnLower}'), {lit}))");
        }
        if (giaMin.HasValue && giaMin.Value > 0)
        {
            predicates.Add($"number(GiaBan) >= {giaMin.Value.ToString("0", CultureInfo.InvariantCulture)}");
        }
        if (giaMax.HasValue && giaMax.Value > 0)
        {
            predicates.Add($"number(GiaBan) <= {giaMax.Value.ToString("0", CultureInfo.InvariantCulture)}");
        }

        var execXPath = predicates.Count > 0
            ? $"/DanhSachNongSan/NongSan[{string.Join(" and ", predicates)}]"
            : "/DanhSachNongSan/NongSan";

        // Hiển thị biểu thức XPath gọn gàng, dễ đọc cho người dùng & giảng viên
        executedXPath = execXPath
            .Replace($"'{VnUpper}'", "$VN_UPPER")
            .Replace($"'{VnLower}'", "$VN_LOWER");

        var doc = XDocument.Load(xmlPath);
        var matchedElements = doc.XPathSelectElements(execXPath);

        var results = matchedElements.Select(el => new NongSan
        {
            MaNS = el.Element("MaNS")?.Value ?? string.Empty,
            TenNS = el.Element("TenNS")?.Value ?? string.Empty,
            MaDM = el.Element("MaDM")?.Value ?? string.Empty,
            TenDM = el.Element("TenDM")?.Value ?? string.Empty,
            DonViTinh = el.Element("DonViTinh")?.Value ?? string.Empty,
            GiaBan = decimal.TryParse(el.Element("GiaBan")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var g) ? g : 0,
            SoLuongTon = int.TryParse(el.Element("SoLuongTon")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var t) ? t : 0,
            XuatXu = el.Element("XuatXu")?.Value ?? string.Empty,
            MoTa = el.Element("MoTa")?.Value ?? string.Empty,
            HinhAnh = el.Element("HinhAnh")?.Value ?? "/images/products/default.svg",
            LuotBan = int.TryParse(el.Element("LuotBan")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var lb) ? lb : 0,
            DangBan = bool.TryParse(el.Element("DangBan")?.Value, out var db) && db
        });

        results = sortBy switch
        {
            "gia_asc" => results.OrderBy(x => x.GiaBan),
            "gia_desc" => results.OrderByDescending(x => x.GiaBan),
            "ten_asc" => results.OrderBy(x => x.TenNS),
            _ => results.OrderByDescending(x => x.LuotBan)
        };

        return results.ToList();
    }

    public List<string> GetDistinctOriginsFromXml()
    {
        var xmlPath = GetXmlPath("NongSan");
        if (!File.Exists(xmlPath)) ExportDbToXml("NongSan");
        var doc = XDocument.Load(xmlPath);
        return doc.XPathSelectElements("/DanhSachNongSan/NongSan[DangBan='true']/XuatXu")
            .Select(x => x.Value.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .OrderBy(x => x)
            .ToList();
    }

    public (List<string> Matches, string? Error) EvaluateCustomXPath(string entityName, string xpathExpression)
    {
        try
        {
            var xmlPath = GetXmlPath(entityName);
            if (!File.Exists(xmlPath)) ExportDbToXml(entityName);

            var xmlDoc = new XmlDocument();
            xmlDoc.Load(xmlPath);
            var nav = xmlDoc.CreateNavigator()!;
            var result = nav.Evaluate(xpathExpression);
            var matches = new List<string>();

            if (result is XPathNodeIterator iterator)
            {
                while (iterator.MoveNext())
                {
                    matches.Add(iterator.Current?.OuterXml ?? iterator.Current?.Value ?? string.Empty);
                }
            }
            else if (result != null)
            {
                matches.Add(Convert.ToString(result, CultureInfo.InvariantCulture) ?? string.Empty);
            }

            return (matches, null);
        }
        catch (Exception ex)
        {
            return (new List<string>(), $"Biểu thức XPath không hợp lệ: {ex.Message}");
        }
    }

    private static string XPathLiteral(string value)
    {
        if (!value.Contains('\'')) return $"'{value}'";
        if (!value.Contains('"')) return $"\"{value}\"";
        var parts = value.Split('\'');
        return "concat(" + string.Join(", \"'\", ", parts.Select(p => $"'{p}'")) + ")";
    }

    // =========================================================================
    // 6. TẠO & ĐỌC NGUỒN CẤP RSS 2.0 XML (/rss)
    // =========================================================================
    public string GenerateRssFeed(string baseUrl, string type = "all")
    {
        baseUrl = baseUrl.TrimEnd('/');
        var nsPath = GetXmlPath("NongSan");
        var tinPath = GetXmlPath("TinTuc");
        if (!File.Exists(nsPath)) ExportDbToXml("NongSan");
        if (!File.Exists(tinPath)) ExportDbToXml("TinTuc");

        XNamespace atomNs = "http://www.w3.org/2005/Atom";
        var items = new List<XElement>();

        if (type.Equals("all", StringComparison.OrdinalIgnoreCase) || type.Equals("tintuc", StringComparison.OrdinalIgnoreCase))
        {
            var tinDoc = XDocument.Load(tinPath);
            foreach (var t in tinDoc.Descendants("TinTuc").OrderByDescending(x => x.Element("NgayDang")?.Value))
            {
                var maTin = t.Element("MaTin")?.Value ?? string.Empty;
                var tieuDe = t.Element("TieuDe")?.Value ?? string.Empty;
                var tomTat = t.Element("TomTat")?.Value ?? string.Empty;
                var ngay = DateTime.TryParse(t.Element("NgayDang")?.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                    ? dt : DateTime.Now;
                var link = $"{baseUrl}/TinTuc/Details/{maTin}";

                items.Add(new XElement("item",
                    new XElement("title", $"[Tin nông nghiệp] {tieuDe}"),
                    new XElement("link", link),
                    new XElement("guid", new XAttribute("isPermaLink", "true"), link),
                    new XElement("category", "Tin tức nông nghiệp sạch"),
                    new XElement("pubDate", ngay.ToString("R", CultureInfo.InvariantCulture)),
                    new XElement("description", tomTat)));
            }
        }

        if (type.Equals("all", StringComparison.OrdinalIgnoreCase) || type.Equals("nongsan", StringComparison.OrdinalIgnoreCase))
        {
            var nsDoc = XDocument.Load(nsPath);
            var topProducts = nsDoc.Descendants("NongSan")
                .Where(x => string.Equals(x.Element("DangBan")?.Value, "true", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => int.TryParse(x.Element("LuotBan")?.Value, out var lb) ? lb : 0)
                .Take(10);

            foreach (var n in topProducts)
            {
                var maNS = n.Element("MaNS")?.Value ?? string.Empty;
                var tenNS = n.Element("TenNS")?.Value ?? string.Empty;
                var gia = decimal.TryParse(n.Element("GiaBan")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var g) ? g : 0;
                var dvt = n.Element("DonViTinh")?.Value ?? string.Empty;
                var xuatXu = n.Element("XuatXu")?.Value ?? string.Empty;
                var moTa = n.Element("MoTa")?.Value ?? string.Empty;
                var ton = n.Element("SoLuongTon")?.Value ?? "0";
                var link = $"{baseUrl}/NongSan/Details/{maNS}";

                items.Add(new XElement("item",
                    new XElement("title", $"[Nông sản mới] {tenNS} - {gia:N0}đ/{dvt}"),
                    new XElement("link", link),
                    new XElement("guid", new XAttribute("isPermaLink", "true"), link),
                    new XElement("category", n.Element("TenDM")?.Value ?? "Nông sản sạch"),
                    new XElement("pubDate", DateTime.UtcNow.ToString("R", CultureInfo.InvariantCulture)),
                    new XElement("description", $"Xuất xứ: {xuatXu} | Giá bán: {gia:N0} VNĐ/{dvt} | Còn lại: {ton}. {moTa}")));
            }
        }

        var rssDoc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("rss",
                new XAttribute("version", "2.0"),
                new XAttribute(XNamespace.Xmlns + "atom", atomNs),
                new XElement("channel",
                    new XElement("title", "Nông Sản Sạch Việt Nam XML - Nguồn cấp RSS 2.0"),
                    new XElement("link", baseUrl),
                    new XElement("description", "Cập nhật nông sản đặc sản Việt Nam mới nhất & tin tức nông nghiệp sạch VietGAP — Đồ án Công nghệ XML Nhóm 15 (Lớp 126CNX02 - ĐH SPKT Đà Nẵng)."),
                    new XElement("language", "vi-VN"),
                    new XElement("lastBuildDate", DateTime.UtcNow.ToString("R", CultureInfo.InvariantCulture)),
                    new XElement("generator", "ASP.NET Core 10 XmlHelperService RSS 2.0 Generator"),
                    new XElement(atomNs + "link",
                        new XAttribute("href", $"{baseUrl}/rss"),
                        new XAttribute("rel", "self"),
                        new XAttribute("type", "application/rss+xml")),
                    items)));

        return SerializeDocument(rssDoc);
    }

    public List<RssFeedItem> ReadRssFeedItems(string rssXml)
    {
        var list = new List<RssFeedItem>();
        if (string.IsNullOrWhiteSpace(rssXml)) return list;

        var doc = XDocument.Parse(rssXml);
        foreach (var item in doc.Descendants("item"))
        {
            list.Add(new RssFeedItem
            {
                Title = item.Element("title")?.Value ?? string.Empty,
                Link = item.Element("link")?.Value ?? "#",
                Description = item.Element("description")?.Value ?? string.Empty,
                Category = item.Element("category")?.Value ?? "Chung",
                PubDate = item.Element("pubDate")?.Value ?? string.Empty,
                Guid = item.Element("guid")?.Value ?? string.Empty
            });
        }
        return list;
    }
}
