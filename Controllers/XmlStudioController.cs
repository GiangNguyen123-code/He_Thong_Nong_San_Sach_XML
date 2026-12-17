using System.Text;
using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

public class XmlStudioController : Controller
{
    private readonly XmlHelperService _xmlHelper;
    private readonly XmlSyncService _xmlSync;

    public XmlStudioController(XmlHelperService xmlHelper, XmlSyncService xmlSync)
    {
        _xmlHelper = xmlHelper;
        _xmlSync = xmlSync;
    }

    private XmlStudioViewModel BuildViewModel(
        string entity,
        string? rawXmlOverride = null,
        XmlValidationResult? validation = null,
        XmlSyncReport? syncReport = null)
    {
        var normalized = XmlHelperService.NormalizeEntity(entity);
        var xmlPath = _xmlHelper.GetXmlPath(normalized);
        if (!System.IO.File.Exists(xmlPath) && normalized != "ChatbotFAQ")
        {
            _xmlHelper.ExportDbToXml(normalized);
        }

        var rawXml = rawXmlOverride ?? _xmlHelper.ReadRawXml(normalized);
        var rawXsd = _xmlHelper.ReadRawXsd(normalized);

        return new XmlStudioViewModel
        {
            SelectedEntity = normalized,
            RawXml = rawXml,
            RawXsd = rawXsd,
            XmlFilePath = $"/xml_data/{normalized}.xml",
            XsdFilePath = $"/xml_data/{normalized}.xsd",
            LastModified = System.IO.File.Exists(xmlPath) ? System.IO.File.GetLastWriteTime(xmlPath) : null,
            FileStatuses = _xmlSync.GetAllEntityStatuses(),
            ValidationResult = validation,
            SyncReport = syncReport
        };
    }

    [HttpGet]
    public IActionResult Index(string entity = "NongSan")
    {
        var vm = BuildViewModel(entity);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ExportDbToXml(string entity)
    {
        if (string.Equals(entity, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var reports = _xmlSync.SyncAllDbToXml();
            int totalRecs = reports.Sum(r => r.RecordCount);
            bool allOk = reports.All(r => r.Success);
            var summary = new XmlSyncReport
            {
                Success = allOk,
                EntityName = "ALL",
                Direction = "SQL Server → Toàn bộ file XML",
                RecordCount = totalRecs,
                Message = $"Đã đồng bộ {reports.Count} bảng SQL Server ra thư mục wwwroot/xml_data/ (tổng cộng {totalRecs} bản ghi). Trạng thái XSD: {(allOk ? "Tất cả hợp lệ 100%" : "Có cảnh báo")}."
            };
            return View("Index", BuildViewModel("NongSan", syncReport: summary));
        }

        var report = _xmlSync.SyncTableDbToXml(entity);
        var vm = BuildViewModel(entity, validation: report.ValidationResult, syncReport: report);
        return View("Index", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ImportXmlToDb(string entity, string rawXml)
    {
        var report = _xmlSync.SyncXmlToDb(entity, rawXml);
        var vm = BuildViewModel(
            entity,
            rawXmlOverride: report.Success ? null : rawXml,
            validation: report.ValidationResult,
            syncReport: report);
        return View("Index", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ValidateXsd(string entity, string rawXml)
    {
        var validation = _xmlHelper.ValidateXmlWithXsd(rawXml, entity);
        var vm = BuildViewModel(entity, rawXmlOverride: rawXml, validation: validation);
        return View("Index", vm);
    }

    [HttpPost]
    public IActionResult ValidateXsdAjax([FromForm] string entity, [FromForm] string rawXml)
    {
        var validation = _xmlHelper.ValidateXmlWithXsd(rawXml, entity);
        return Json(validation);
    }

    [HttpGet]
    public IActionResult SampleInvalidXml(string entity = "NongSan")
    {
        var sample = _xmlSync.GetSampleInvalidXml(entity);
        return Json(new { entity = XmlHelperService.NormalizeEntity(entity), xml = sample });
    }

    [HttpPost]
    public IActionResult RunXPath([FromForm] string entity, [FromForm] string xpath)
    {
        if (string.IsNullOrWhiteSpace(xpath))
            return Json(new { success = false, error = "Vui lòng nhập biểu thức XPath." });

        var (matches, error) = _xmlHelper.EvaluateCustomXPath(entity, xpath.Trim());
        return Json(new
        {
            success = error == null,
            error,
            count = matches.Count,
            matches = matches.Take(50).ToList()
        });
    }

    /// <summary>
    /// Biến đổi XML sang HTML bằng XslCompiledTransform và trả trực tiếp lên trình duyệt.
    /// </summary>
    [HttpGet]
    public IActionResult XsltReport(
        string type = "NongSan",
        string? keyword = null,
        string? maDM = null,
        string? xuatXu = null,
        string? maDH = null,
        string? trangThai = null)
    {
        var parameters = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(keyword)) parameters["keyword"] = keyword.Trim();
        if (!string.IsNullOrWhiteSpace(maDM)) parameters["maDM"] = maDM.Trim();
        if (!string.IsNullOrWhiteSpace(xuatXu)) parameters["xuatXu"] = xuatXu.Trim();
        if (!string.IsNullOrWhiteSpace(maDH)) parameters["maDH"] = maDH.Trim();
        if (!string.IsNullOrWhiteSpace(trangThai)) parameters["trangThai"] = trangThai.Trim();

        var html = _xmlHelper.TransformXsltToHtml(type, parameters);
        return Content(html, "text/html", Encoding.UTF8);
    }
}
