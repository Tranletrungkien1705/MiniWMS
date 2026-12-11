using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using PdfSharpCore;
using VinaCore.Core.Pdf;

namespace MiniWMS.Services;

public sealed record TempPrintUpsertReq(
    string? IF_TempPrintNo,
    string? TempPrintType,
    string? IF_TempPrintName,
    string? PaperSize,
    string? Orientation,
    string? TempPrintBody,
    string? PlaceholdersCsv,
    string? NNTName,
    string? NNTAddress,
    string? NNTPhone,
    string? NNTFax,
    string? NNTEmail,
    string? NNTWebsite,
    string? NNTBankName,
    string? NNTAccNo,
    string? WatermarkText,
    bool? IsDefault,
    bool? FlagActive,
    string? Remark);

public sealed record TempPrintPreviewReq(int? DocId, string? DocCode, string? OverrideBody);

public sealed class TempPrintConfigReq
{
    public string? TemplateCode { get; set; }
    public string? IF_TempPrintNo { get; set; }
    public string? TemplateName { get; set; }
    public string? IF_TempPrintName { get; set; }
    public string? DocType { get; set; }
    public string? TempPrintType { get; set; }
    public string? PaperSize { get; set; }
    public string? Orientation { get; set; }
    public string? CompanyHeader { get; set; }
    public string? NNTName { get; set; }
    public string? HeaderTitle { get; set; }
    public bool? ShowLogo { get; set; }
    public bool? ShowQrBarcode { get; set; }
    public bool? ShowSignatures { get; set; }
    public string? FooterNote { get; set; }
    public string? ColumnsJson { get; set; }
    public string? CustomBodyJson { get; set; }
    public string? TempPrintBody { get; set; }
    public string? NNTAddress { get; set; }
    public string? NNTPhone { get; set; }
    public string? NNTBankName { get; set; }
    public string? NNTAccNo { get; set; }
    public string? WatermarkText { get; set; }
    public bool? IsDefault { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public sealed record MstDealerUpsertReq(
    string? DLCode,
    string? DLCodeParent,
    string? NetworkID,
    int? DLLevel,
    string? ProvinceCode,
    string? DLName,
    string? DLType,
    string? DLAddress,
    string? DLPresentBy,
    string? DLGovIDNumber,
    string? DLEmail,
    string? DLPhoneNo,
    string? Remark,
    bool? FlagActive);

public sealed record SysModuleUpsertReq(
    string? ModuleCode,
    string? NetworkID,
    string? SolutionCode,
    string? ModuleName,
    string? Description,
    int? QtyInvoice,
    decimal? ValCapacity,
    bool? FlagActive);

public sealed record InvoiceTempGroupUpsertReq(
    string? InvoiceTGroupCode,
    string? MST,
    string? VATType,
    string? InvoiceTGroupName,
    string? InvoiceTGroupBody,
    string? Spec_Prd_Type,
    string? TempPrintTypeRef,
    string? Remark,
    bool? FlagActive);

public sealed record MasterServerLoginReq(string? UserCode, string? Password);
public sealed record MasterServerSeqReq(string? SeqType, string? Prefix);
public sealed record ReportServerPdfReq(string? ReportType, int? WarehouseId, string? Q);

/// <summary>
/// Dịch vụ đóng trọn các phân hệ còn thiếu trong MiniWMS:
/// InvF_TempPrint (Designer + Live Preview + PdfSharpCore PDF), MasterServer, ReportServer,
/// SysModules, MstDealer, và InvoiceTempGroup Inventory Sync.
/// </summary>
public interface IWmsClosingService
{
    Task<object> GetTempPrintTypesAsync();
    Task<object> ListTempPrintsAsync(string? q, string? tempPrintType, bool? flagActive, int page, int pageSize);
    Task<InvFTempPrint?> GetTempPrintAsync(int id);
    Task<(bool ok, string? error, InvFTempPrint? data)> CreateTempPrintAsync(TempPrintUpsertReq req, string actor);
    Task<(bool ok, string? error, InvFTempPrint? data)> UpdateTempPrintAsync(int id, TempPrintUpsertReq req, string actor);
    Task<(bool ok, string? error)> DeleteTempPrintAsync(int id);
    Task<(bool ok, string? error, object? preview)> PreviewTempPrintAsync(int id, TempPrintPreviewReq? req);
    Task<byte[]?> RenderTempPrintPdfAsync(int id, int? docId = null, string? docCode = null);

    Task<object> ListTempPrintConfigsAsync(string? q, string? docType, bool? flagActive, int page, int pageSize);
    Task<object?> GetTempPrintConfigAsync(int id);
    Task<(bool ok, string? error, object? data)> CreateTempPrintConfigAsync(TempPrintConfigReq req, string actor);
    Task<(bool ok, string? error, object? data)> UpdateTempPrintConfigAsync(int id, TempPrintConfigReq req, string actor);
    Task<(bool ok, string? error, int statusCode)> DeleteTempPrintConfigAsync(int id);
    Task<byte[]?> RenderTempPrintPreviewVinaPdfAsync(int id, int? docId = null, string? docCode = null);

    Task<object> MasterServerLoginAsync(MasterServerLoginReq req);
    Task<object> MasterServerNextSeqAsync(MasterServerSeqReq req);
    Task<object> MasterServerNetworksAsync(string? q);
    Task<object> MasterServerNntAsync(string mst);
    Task<object> MasterServerHealthAsync();

    Task<object> ReportServerInvAuditAsync(int? warehouseId, string? status, string? q);
    Task<object> ReportServerInvOutAsync(int? warehouseId, string? status, string? q);
    Task<object> ReportServerInvoicesAsync(string? mst, string? q);
    Task<object> ReportServerNntAsync(string? q);
    Task<byte[]> RenderReportServerPdfAsync(ReportServerPdfReq req);

    Task<object> ListSysModulesAsync(string? q, string? solutionCode, int page, int pageSize);
    Task<SysModule?> GetSysModuleAsync(string moduleCode);
    Task<(bool ok, string? error, SysModule? data)> CreateSysModuleAsync(SysModuleUpsertReq req, string actor);
    Task<(bool ok, string? error, SysModule? data)> UpdateSysModuleAsync(string moduleCode, SysModuleUpsertReq req, string actor);
    Task<(bool ok, string? error)> DeleteSysModuleAsync(string moduleCode);

    Task<object> ListMstDealersAsync(string? q, string? provinceCode, string? dlType, int page, int pageSize);
    Task<object> GetMstDealerTreeAsync();
    Task<MstDealer?> GetMstDealerAsync(string dlCode);
    Task<(bool ok, string? error, MstDealer? data)> CreateMstDealerAsync(MstDealerUpsertReq req, string actor);
    Task<(bool ok, string? error, MstDealer? data)> UpdateMstDealerAsync(string dlCode, MstDealerUpsertReq req, string actor);
    Task<(bool ok, string? error)> DeleteMstDealerAsync(string dlCode);

    Task<object> ListInvoiceTempGroupsAsync(string? q, string? vatType, int page, int pageSize);
    Task<(bool ok, string? error, InvoiceTempGroup? data)> CreateInvoiceTempGroupAsync(InvoiceTempGroupUpsertReq req, string actor);
    Task<(bool ok, string? error, InvoiceTempGroup? data)> UpdateInvoiceTempGroupAsync(string code, InvoiceTempGroupUpsertReq req, string actor);
    Task<(bool ok, string? error)> DeleteInvoiceTempGroupAsync(string code);
    Task<object> SyncInvoiceTempGroupsWithInventoryAsync(string actor);
}

public sealed class WmsClosingService(AppDbContext db, IWmsService wms) : IWmsClosingService
{
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    private static readonly IReadOnlyList<object> PlaceholderDictionary =
    [
        new { key = "{{NNTName}}", label = "Tên đơn vị phát hành" },
        new { key = "{{NNTAddress}}", label = "Địa chỉ đơn vị" },
        new { key = "{{NNTPhone}}", label = "Điện thoại đơn vị" },
        new { key = "{{DocCode}}", label = "Số chứng từ / Số phiếu" },
        new { key = "{{DocDate}}", label = "Ngày lập chứng từ" },
        new { key = "{{WarehouseName}}", label = "Kho tác nghiệp" },
        new { key = "{{FromWarehouse}}", label = "Kho xuất / Kho nguồn" },
        new { key = "{{ToWarehouse}}", label = "Kho nhận / Kho đích" },
        new { key = "{{PartnerName}}", label = "Khách hàng / Nhà cung cấp" },
        new { key = "{{InvoiceNo}}", label = "Số hóa đơn" },
        new { key = "{{RefNo}}", label = "Số tham chiếu SO/RO" },
        new { key = "{{TotalQty}}", label = "Tổng số lượng" },
        new { key = "{{TotalAmount}}", label = "Tổng thành tiền" },
        new { key = "{{LinesTable}}", label = "Bảng chi tiết hàng hóa" },
        new { key = "{{Note}}", label = "Diễn giải / Ghi chú" },
        new { key = "{{QrPayload}}", label = "Chuỗi QR truy xuất" }
    ];

    private static object Paged<T>(IReadOnlyList<T> all, int page, int pageSize)
    {
        var safeSize = Math.Clamp(pageSize <= 0 ? 15 : pageSize, 1, 200);
        var total = all.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page <= 0 ? 1 : page, 1, pageCount);
        var items = all.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();
        return new { totalCount = total, page = safePage, pageSize = safeSize, pageCount, items };
    }

    private static bool ContainsCI(string? s, string kw)
        => !string.IsNullOrEmpty(s) && s.Contains(kw, StringComparison.OrdinalIgnoreCase);

    // ─────────────────────────────────────────────────────────────────────────
    // 1. InvF_TempPrint (Template Designer, Live Preview & PdfSharpCore Print)
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<object> GetTempPrintTypesAsync()
    {
        var types = await db.MstTempPrintTypes.AsNoTracking().OrderBy(t => t.TempPrintType).ToListAsync();
        return new { types, placeholders = PlaceholderDictionary };
    }

    public async Task<object> ListTempPrintsAsync(string? q, string? tempPrintType, bool? flagActive, int page, int pageSize)
    {
        var rows = await db.InvFTempPrints.AsNoTracking()
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.TempPrintType)
            .ThenBy(x => x.IF_TempPrintNo)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(tempPrintType))
            rows = rows.Where(x => string.Equals(x.TempPrintType, tempPrintType.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (flagActive.HasValue)
            rows = rows.Where(x => x.FlagActive == flagActive.Value).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            rows = rows.Where(x =>
                ContainsCI(x.IF_TempPrintNo, kw) ||
                ContainsCI(x.IF_TempPrintName, kw) ||
                ContainsCI(x.TempPrintType, kw) ||
                ContainsCI(x.NNTName, kw) ||
                ContainsCI(x.Remark, kw)).ToList();
        }
        return Paged(rows, page, pageSize);
    }

    public async Task<InvFTempPrint?> GetTempPrintAsync(int id)
        => await db.InvFTempPrints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string? error, InvFTempPrint? data)> CreateTempPrintAsync(TempPrintUpsertReq req, string actor)
    {
        var no = (req.IF_TempPrintNo ?? "").Trim().ToUpperInvariant();
        var name = (req.IF_TempPrintName ?? "").Trim();
        var type = string.IsNullOrWhiteSpace(req.TempPrintType) ? "PHIEU_NHAP" : req.TempPrintType.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(no))
            no = $"TP.{DateTime.UtcNow:yyMMddHHmmss}";
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Tên mẫu in (IF_TempPrintName) là bắt buộc.", null);
        if (await db.InvFTempPrints.AnyAsync(x => x.IF_TempPrintNo == no))
            return (false, $"Mã mẫu in '{no}' đã tồn tại.", null);

        var makeDefault = req.IsDefault ?? false;
        if (makeDefault)
        {
            var siblings = await db.InvFTempPrints.Where(x => x.TempPrintType == type && x.IsDefault).ToListAsync();
            foreach (var s in siblings) s.IsDefault = false;
        }

        var item = new InvFTempPrint
        {
            IF_TempPrintNo = no,
            NetworkID = "4221896000",
            OrgIDCode = "0100100100",
            TempPrintType = type,
            IF_TempPrintName = name,
            PaperSize = string.IsNullOrWhiteSpace(req.PaperSize) ? "A4" : req.PaperSize.Trim().ToUpperInvariant(),
            Orientation = string.IsNullOrWhiteSpace(req.Orientation) ? "PORTRAIT" : req.Orientation.Trim().ToUpperInvariant(),
            TempPrintBody = string.IsNullOrWhiteSpace(req.TempPrintBody)
                ? "ĐƠN VỊ: {{NNTName}}\nCHỨNG TỪ KHO: {{DocCode}} | Ngày: {{DocDate}}\nKho: {{WarehouseName}} | Đối tác: {{PartnerName}}\n{{LinesTable}}\nTổng SL: {{TotalQty}} | Thành tiền: {{TotalAmount}}\nGhi chú: {{Note}}"
                : req.TempPrintBody,
            PlaceholdersCsv = string.IsNullOrWhiteSpace(req.PlaceholdersCsv)
                ? "{{NNTName}},{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{LinesTable}},{{TotalQty}},{{TotalAmount}},{{Note}}"
                : req.PlaceholdersCsv.Trim(),
            NNTName = string.IsNullOrWhiteSpace(req.NNTName) ? "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC" : req.NNTName.Trim(),
            NNTAddress = req.NNTAddress?.Trim(),
            NNTPhone = req.NNTPhone?.Trim(),
            NNTFax = req.NNTFax?.Trim(),
            NNTEmail = req.NNTEmail?.Trim(),
            NNTWebsite = req.NNTWebsite?.Trim(),
            NNTBankName = req.NNTBankName?.Trim(),
            NNTAccNo = req.NNTAccNo?.Trim(),
            WatermarkText = req.WatermarkText?.Trim(),
            IsDefault = makeDefault,
            FlagActive = req.FlagActive ?? true,
            Remark = req.Remark?.Trim(),
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.InvFTempPrints.Add(item);
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error, InvFTempPrint? data)> UpdateTempPrintAsync(int id, TempPrintUpsertReq req, string actor)
    {
        var item = await db.InvFTempPrints.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, "Không tìm thấy mẫu in kho.", null);

        if (!string.IsNullOrWhiteSpace(req.TempPrintType))
            item.TempPrintType = req.TempPrintType.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(req.IF_TempPrintName))
            item.IF_TempPrintName = req.IF_TempPrintName.Trim();
        if (!string.IsNullOrWhiteSpace(req.PaperSize))
            item.PaperSize = req.PaperSize.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(req.Orientation))
            item.Orientation = req.Orientation.Trim().ToUpperInvariant();
        if (req.TempPrintBody != null) item.TempPrintBody = req.TempPrintBody;
        if (req.PlaceholdersCsv != null) item.PlaceholdersCsv = req.PlaceholdersCsv.Trim();
        if (req.NNTName != null) item.NNTName = req.NNTName.Trim();
        if (req.NNTAddress != null) item.NNTAddress = req.NNTAddress.Trim();
        if (req.NNTPhone != null) item.NNTPhone = req.NNTPhone.Trim();
        if (req.NNTFax != null) item.NNTFax = req.NNTFax.Trim();
        if (req.NNTEmail != null) item.NNTEmail = req.NNTEmail.Trim();
        if (req.NNTWebsite != null) item.NNTWebsite = req.NNTWebsite.Trim();
        if (req.NNTBankName != null) item.NNTBankName = req.NNTBankName.Trim();
        if (req.NNTAccNo != null) item.NNTAccNo = req.NNTAccNo.Trim();
        if (req.WatermarkText != null) item.WatermarkText = req.WatermarkText.Trim();
        if (req.Remark != null) item.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;

        if (req.IsDefault == true)
        {
            var siblings = await db.InvFTempPrints.Where(x => x.TempPrintType == item.TempPrintType && x.Id != item.Id && x.IsDefault).ToListAsync();
            foreach (var s in siblings) s.IsDefault = false;
            item.IsDefault = true;
        }
        else if (req.IsDefault == false)
        {
            item.IsDefault = false;
        }

        item.LogLUDTimeUTC = DateTime.UtcNow;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error)> DeleteTempPrintAsync(int id)
    {
        var item = await db.InvFTempPrints.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, "Không tìm thấy mẫu in kho.");
        db.InvFTempPrints.Remove(item);
        await db.SaveChangesAsync();
        return (true, null);
    }

    private sealed record ResolvedSampleData(
        string DocCode,
        string DocDate,
        string WarehouseName,
        string FromWarehouse,
        string ToWarehouse,
        string PartnerName,
        string InvoiceNo,
        string RefNo,
        decimal TotalQty,
        decimal TotalAmount,
        string Note,
        string QrPayload,
        List<(string Code, string Name, string Uom, decimal Qty, decimal Price, decimal Total)> Lines);

    private async Task<ResolvedSampleData> ResolvePrintSampleAsync(InvFTempPrint tpl, int? docId, string? docCode)
    {
        StockDoc? doc = null;
        if (docId.HasValue)
        {
            doc = await db.Docs.AsNoTracking()
                .Include(d => d.FromWarehouse)
                .Include(d => d.ToWarehouse)
                .Include(d => d.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(d => d.Id == docId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(docCode))
        {
            var c = docCode.Trim();
            doc = await db.Docs.AsNoTracking()
                .Include(d => d.FromWarehouse)
                .Include(d => d.ToWarehouse)
                .Include(d => d.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(d => d.Code == c);
        }

        if (doc == null)
        {
            var wantType = tpl.TempPrintType == "PHIEU_NHAP" ? DocType.In : DocType.Out;
            doc = await db.Docs.AsNoTracking()
                .Include(d => d.FromWarehouse)
                .Include(d => d.ToWarehouse)
                .Include(d => d.Lines).ThenInclude(l => l.Product)
                .Where(d => d.Type == wantType)
                .OrderByDescending(d => d.CreatedAt)
                .FirstOrDefaultAsync();
        }

        if (doc != null)
        {
            var lines = doc.Lines.Select(l => (
                l.Product?.Code ?? $"SP-{l.ProductId}",
                l.Product?.Name ?? "Hàng hóa kho",
                string.IsNullOrWhiteSpace(l.UnitCode) ? (l.Product?.Uom ?? "cái") : l.UnitCode!,
                (decimal)l.Quantity,
                l.UnitPrice,
                l.ValAfterVat > 0 ? l.ValAfterVat : l.Quantity * l.UnitPrice
            )).ToList();

            var whName = doc.ToWarehouse?.Name ?? doc.FromWarehouse?.Name ?? "Kho Trung Tâm";
            var totQty = lines.Sum(x => x.Item4);
            var totAmt = lines.Sum(x => x.Item6);
            return new ResolvedSampleData(
                doc.Code,
                (doc.Date == default ? doc.CreatedAt : doc.Date).ToString("dd/MM/yyyy"),
                whName,
                doc.FromWarehouse?.Name ?? whName,
                doc.ToWarehouse?.Name ?? whName,
                string.IsNullOrWhiteSpace(doc.PartnerName) ? "Đối tác giao nhận nội bộ" : doc.PartnerName!,
                doc.InvoiceNo ?? "—",
                doc.RefNo ?? doc.OrderNo ?? doc.Code,
                totQty,
                totAmt,
                string.IsNullOrWhiteSpace(doc.Note) ? "Phiếu in từ mẫu InvF_TempPrint" : doc.Note!,
                doc.TraceCode ?? $"SKYCIC:{doc.Code}",
                lines);
        }

        return new ResolvedSampleData(
            "PN260801-DEMO",
            DateTime.Now.ToString("dd/MM/yyyy"),
            "Kho Phụ tùng Hà Nội (KHO-HN)",
            "Kho Phụ tùng Hà Nội",
            "Kho Phụ tùng TP.HCM",
            "Hyundai Thành Công Việt Nam",
            "HD-000128",
            "SO-2026-08",
            25,
            6_450_000m,
            "Dữ liệu xem trước mẫu in InvF_TempPrint",
            "SKYCIC:PN260801-DEMO",
            [
                ("PT-LOC-DAU", "Lọc dầu động cơ", "cái", 15, 150_000m, 2_250_000m),
                ("PT-MA-PHANH-TR", "Má phanh trước", "bộ", 10, 420_000m, 4_200_000m)
            ]);
    }

    private static string SubstitutePlaceholders(string templateBody, InvFTempPrint tpl, ResolvedSampleData data)
    {
        var linesText = string.Join("\n", data.Lines.Select((l, idx) =>
            $"{idx + 1}. [{l.Code}] {l.Name} · {l.Qty:0.##} {l.Uom} × {l.Price:#,##0} đ = {l.Total:#,##0} đ"));

        return (templateBody ?? "")
            .Replace("{{NNTName}}", tpl.NNTName ?? "HỆ THỐNG KHO MINIWMS")
            .Replace("{{NNTAddress}}", tpl.NNTAddress ?? "")
            .Replace("{{NNTPhone}}", tpl.NNTPhone ?? "")
            .Replace("{{DocCode}}", data.DocCode)
            .Replace("{{DocDate}}", data.DocDate)
            .Replace("{{WarehouseName}}", data.WarehouseName)
            .Replace("{{FromWarehouse}}", data.FromWarehouse)
            .Replace("{{ToWarehouse}}", data.ToWarehouse)
            .Replace("{{PartnerName}}", data.PartnerName)
            .Replace("{{InvoiceNo}}", data.InvoiceNo)
            .Replace("{{RefNo}}", data.RefNo)
            .Replace("{{TotalQty}}", data.TotalQty.ToString("#,##0.##", ViCulture))
            .Replace("{{TotalAmount}}", data.TotalAmount.ToString("#,##0", ViCulture) + " đ")
            .Replace("{{LinesTable}}", linesText)
            .Replace("{{Note}}", data.Note)
            .Replace("{{QrPayload}}", data.QrPayload);
    }

    public async Task<(bool ok, string? error, object? preview)> PreviewTempPrintAsync(int id, TempPrintPreviewReq? req)
    {
        var tpl = await db.InvFTempPrints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (tpl == null) return (false, "Không tìm thấy mẫu in kho.", null);

        var data = await ResolvePrintSampleAsync(tpl, req?.DocId, req?.DocCode);
        var body = string.IsNullOrWhiteSpace(req?.OverrideBody) ? tpl.TempPrintBody : req!.OverrideBody!;
        var renderedText = SubstitutePlaceholders(body, tpl, data);

        return (true, null, new
        {
            templateId = tpl.Id,
            tempPrintNo = tpl.IF_TempPrintNo,
            tempPrintName = tpl.IF_TempPrintName,
            tempPrintType = tpl.TempPrintType,
            paperSize = tpl.PaperSize,
            orientation = tpl.Orientation,
            watermarkText = tpl.WatermarkText,
            nntName = tpl.NNTName,
            nntAddress = tpl.NNTAddress,
            nntPhone = tpl.NNTPhone,
            nntBank = string.IsNullOrWhiteSpace(tpl.NNTAccNo) ? null : $"{tpl.NNTBankName} - STK: {tpl.NNTAccNo}",
            docCode = data.DocCode,
            docDate = data.DocDate,
            warehouseName = data.WarehouseName,
            partnerName = data.PartnerName,
            totalQty = data.TotalQty,
            totalAmount = data.TotalAmount,
            renderedText,
            lines = data.Lines.Select((l, i) => new
            {
                stt = i + 1,
                code = l.Code,
                name = l.Name,
                uom = l.Uom,
                qty = l.Qty,
                unitPrice = l.Price,
                lineTotal = l.Total
            })
        });
    }

    public async Task<byte[]?> RenderTempPrintPdfAsync(int id, int? docId = null, string? docCode = null)
    {
        var tpl = await db.InvFTempPrints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (tpl == null) return null;

        var data = await ResolvePrintSampleAsync(tpl, docId, docCode);
        var landscape = string.Equals(tpl.Orientation, "LANDSCAPE", StringComparison.OrdinalIgnoreCase);
        var pageSize = tpl.PaperSize.ToUpperInvariant() switch
        {
            "A5" => PageSize.A5,
            "A6" => PageSize.A6,
            _ => PageSize.A4
        };

        var renderedText = SubstitutePlaceholders(tpl.TempPrintBody, tpl, data);

        using var pdf = new ManagedPdfWriter(
            topLabel: tpl.NNTName ?? "HỆ THỐNG QUẢN LÝ KHO MINIWMS",
            title: $"{tpl.IF_TempPrintName} ({tpl.IF_TempPrintNo})",
            subtitle: $"Loại mẫu: {tpl.TempPrintType} · Khổ giấy: {tpl.PaperSize} ({tpl.Orientation}) · Chứng từ: {data.DocCode}",
            metaRight: $"Ngày in: {DateTime.Now:dd/MM/yyyy HH:mm}\nĐT: {tpl.NNTPhone ?? "—"}",
            footerLeft: $"InvF_TempPrint · {tpl.IF_TempPrintNo} · MiniWMS (PdfSharpCore)",
            landscape: landscape,
            pageSize: pageSize,
            margin: pageSize == PageSize.A6 ? 16 : 24,
            drawStandardHeader: true,
            watermark: tpl.WatermarkText);

        pdf.AddInfoBox(
        [
            $"Đơn vị: {tpl.NNTName ?? "MiniWMS"} · Địa chỉ: {tpl.NNTAddress ?? "—"}",
            $"Chứng từ: {data.DocCode} ({data.DocDate}) · Kho: {data.WarehouseName} · Đối tác: {data.PartnerName}",
            $"Số hóa đơn: {data.InvoiceNo} · Tham chiếu: {data.RefNo} · QR: {data.QrPayload}"
        ]);

        // Bảng hàng hóa được vẽ riêng bên dưới → chỉ loại placeholder {{LinesTable}}, giữ nguyên các dòng nội dung đánh số (1., 2., 3. ...)
        var bodyWithoutTable = string.Join("\n",
            SubstitutePlaceholders((tpl.TempPrintBody ?? "").Replace("{{LinesTable}}", ""), tpl, data)
                .Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)));
        if (!string.IsNullOrWhiteSpace(bodyWithoutTable))
            pdf.AddParagraphBlock("Nội dung biểu mẫu đã trộn biến dữ liệu", bodyWithoutTable);

        pdf.AddTable(
            ["STT", "Mã hàng", "Tên hàng", "ĐVT", "Số lượng", "Đơn giá", "Thành tiền VND"],
            [0.45, 1.3, 2.6, 0.7, 0.8, 1.15, 1.35],
            data.Lines.Select((l, idx) => (IReadOnlyList<string>)
            [
                (idx + 1).ToString(),
                l.Code,
                l.Name,
                l.Uom,
                l.Qty.ToString("#,##0.##", ViCulture),
                l.Price.ToString("#,##0", ViCulture),
                l.Total.ToString("#,##0", ViCulture)
            ]).ToList(),
            [false, false, false, false, true, true, true],
            totalRow: ["", "", "TỔNG CỘNG", "", data.TotalQty.ToString("#,##0.##", ViCulture), "", data.TotalAmount.ToString("#,##0", ViCulture) + " đ"]);

        if (pageSize != PageSize.A6)
            pdf.AddFourSignatures("Người lập biểu", "Đối tác giao nhận", "Thủ kho", "Phê duyệt");

        return pdf.Finish();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 1B. Print Template Designer (/api/v1/temp-print) + VinaPdfWriter Preview
    // ─────────────────────────────────────────────────────────────────────────

    private static string NormalizeTempPrintType(string? raw)
    {
        var v = (raw ?? "").Trim().ToUpperInvariant();
        return v switch
        {
            "" or "PNK" or "PHIEU_NHAP" or "IN" => "PHIEU_NHAP",
            "PXK" or "PHIEU_XUAT" or "OUT" => "PHIEU_XUAT",
            "PKK" or "PHIEU_KIEM_KE" or "AUDIT" => "PHIEU_KIEM_KE",
            "TEM_BIN" or "BIN" or "LABEL_BIN" => "TEM_BIN",
            "DCK" or "PHIEU_CHUYEN" or "MOVE" => "PHIEU_CHUYEN",
            "TEM_THUNG" or "BOX" => "TEM_THUNG",
            "TRA_NCC" or "RETURN_SUP" => "TRA_NCC",
            _ => v
        };
    }

    private static string ToShortDocType(string? tempPrintType)
    {
        return (tempPrintType ?? "").Trim().ToUpperInvariant() switch
        {
            "PHIEU_NHAP" or "PNK" => "PNK",
            "PHIEU_XUAT" or "PXK" => "PXK",
            "PHIEU_KIEM_KE" or "PKK" => "PKK",
            "TEM_BIN" => "TEM_BIN",
            "PHIEU_CHUYEN" or "DCK" => "DCK",
            "TEM_THUNG" => "TEM_THUNG",
            "TRA_NCC" => "TRA_NCC",
            var other => other
        };
    }

    private static string GetDocTypeDisplayLabel(string tempPrintType) => NormalizeTempPrintType(tempPrintType) switch
    {
        "PHIEU_NHAP" => "Phiếu nhập kho (PNK)",
        "PHIEU_XUAT" => "Phiếu xuất kho (PXK)",
        "PHIEU_KIEM_KE" => "Phiếu kiểm kê kho (PKK)",
        "TEM_BIN" => "Tem vị trí bin / kệ hàng (TEM_BIN)",
        "PHIEU_CHUYEN" => "Lệnh điều chuyển kho (DCK)",
        "TEM_THUNG" => "Tem thùng / Pallet QR",
        "TRA_NCC" => "Phiếu xuất trả NCC",
        var other => other
    };

    private static string NormalizePaperSize(string? raw)
    {
        var v = (raw ?? "").Trim();
        if (string.IsNullOrEmpty(v)) return "A4";
        if (v.Equals("thermal80", StringComparison.OrdinalIgnoreCase)) return "Thermal80";
        if (v.Equals("label100x50", StringComparison.OrdinalIgnoreCase)) return "Label100x50";
        return v.ToUpperInvariant();
    }

    private static string DefaultHeaderTitleForType(string tempPrintType, string fallbackName) => NormalizeTempPrintType(tempPrintType) switch
    {
        "PHIEU_NHAP" => "PHIẾU NHẬP KHO (MẪU 01-VT)",
        "PHIEU_XUAT" => "PHIẾU XUẤT KHO (MẪU 02-VT)",
        "PHIEU_KIEM_KE" => "PHIẾU KIỂM KÊ HÀNG TỒN KHO",
        "TEM_BIN" => "TEM VỊ TRÍ BIN / KỆ HÀNG KHO",
        "PHIEU_CHUYEN" => "LỆNH ĐIỀU CHUYỂN KHO NỘI BỘ",
        "TEM_THUNG" => "TEM THÙNG CARTON & PALLET QR",
        _ => string.IsNullOrWhiteSpace(fallbackName) ? "CHỨNG TỪ KHO VẬN" : fallbackName.Trim().ToUpperInvariant()
    };

    private static string DefaultColumnsJsonForType(string tempPrintType) => NormalizeTempPrintType(tempPrintType) switch
    {
        "PHIEU_KIEM_KE" => "[\"stt\",\"code\",\"name\",\"uom\",\"binCode\",\"bookQty\",\"actualQty\",\"varianceQty\",\"note\"]",
        "TEM_BIN" => "[\"binCode\",\"zone\",\"aisleRack\",\"capacity\",\"skuAssigned\",\"qrCode\"]",
        _ => "[\"stt\",\"code\",\"name\",\"uom\",\"lotNo\",\"binCode\",\"qty\",\"unitPrice\",\"lineTotal\"]"
    };

    private static IReadOnlyList<string> ParseSelectedColumns(string? columnsJson, string tempPrintType)
    {
        var result = new List<string>();
        var raw = string.IsNullOrWhiteSpace(columnsJson) ? DefaultColumnsJsonForType(tempPrintType) : columnsJson.Trim();
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    if (el.ValueKind == JsonValueKind.String)
                    {
                        var s = el.GetString()?.Trim();
                        if (!string.IsNullOrEmpty(s)) result.Add(s);
                    }
                    else if (el.ValueKind == JsonValueKind.Object)
                    {
                        var enabled = !el.TryGetProperty("visible", out var vis) || vis.ValueKind != JsonValueKind.False;
                        if (!enabled) continue;
                        if (el.TryGetProperty("key", out var kEl) && kEl.ValueKind == JsonValueKind.String)
                        {
                            var s = kEl.GetString()?.Trim();
                            if (!string.IsNullOrEmpty(s)) result.Add(s);
                        }
                    }
                }
            }
        }
        catch
        {
            // Fallback to comma-separated list if non-JSON
            result.AddRange(raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        if (result.Count == 0)
        {
            return JsonSerializer.Deserialize<List<string>>(DefaultColumnsJsonForType(tempPrintType)) ?? ["stt", "code", "name", "qty"];
        }
        return result;
    }

    private static readonly IReadOnlyList<object> AvailableDesignerDocTypes =
    [
        new { code = "PNK", tempPrintType = "PHIEU_NHAP", label = "Phiếu nhập kho (PNK)", defaultPaperSize = "A4" },
        new { code = "PXK", tempPrintType = "PHIEU_XUAT", label = "Phiếu xuất kho (PXK)", defaultPaperSize = "A4" },
        new { code = "PKK", tempPrintType = "PHIEU_KIEM_KE", label = "Phiếu kiểm kê kho (PKK)", defaultPaperSize = "A4" },
        new { code = "TEM_BIN", tempPrintType = "TEM_BIN", label = "Tem vị trí bin / kệ hàng (TEM_BIN)", defaultPaperSize = "Label100x50" },
        new { code = "DCK", tempPrintType = "PHIEU_CHUYEN", label = "Lệnh điều chuyển nội bộ (DCK)", defaultPaperSize = "A4" },
        new { code = "TEM_THUNG", tempPrintType = "TEM_THUNG", label = "Tem thùng / Pallet QR", defaultPaperSize = "A6" }
    ];

    private static readonly IReadOnlyList<object> AvailablePaperSizes =
    [
        new { code = "A4", label = "A4 (210 × 297 mm)" },
        new { code = "A5", label = "A5 (148 × 210 mm)" },
        new { code = "Thermal80", label = "In nhiệt 80mm (Thermal80)" },
        new { code = "Label100x50", label = "Tem nhãn 100 × 50 mm (Label100x50)" },
        new { code = "A6", label = "A6 / Tem thùng (105 × 148 mm)" }
    ];

    private static readonly Dictionary<string, object[]> AvailableColumnsByDocType = new()
    {
        ["PNK"] =
        [
            new { key = "stt", label = "STT" },
            new { key = "code", label = "Mã hàng" },
            new { key = "name", label = "Tên hàng hóa" },
            new { key = "uom", label = "ĐVT" },
            new { key = "lotNo", label = "Số lô / HSD" },
            new { key = "binCode", label = "Vị trí Bin" },
            new { key = "qty", label = "Số lượng" },
            new { key = "unitPrice", label = "Đơn giá" },
            new { key = "lineTotal", label = "Thành tiền" },
            new { key = "note", label = "Ghi chú" }
        ],
        ["PXK"] =
        [
            new { key = "stt", label = "STT" },
            new { key = "code", label = "Mã hàng" },
            new { key = "name", label = "Tên hàng hóa" },
            new { key = "uom", label = "ĐVT" },
            new { key = "lotNo", label = "Số lô FEFO" },
            new { key = "binCode", label = "Vị trí Bin lấy" },
            new { key = "qty", label = "SL Xuất" },
            new { key = "unitPrice", label = "Đơn giá" },
            new { key = "lineTotal", label = "Thành tiền" },
            new { key = "note", label = "Ghi chú" }
        ],
        ["PKK"] =
        [
            new { key = "stt", label = "STT" },
            new { key = "code", label = "Mã hàng" },
            new { key = "name", label = "Tên hàng hóa" },
            new { key = "uom", label = "ĐVT" },
            new { key = "binCode", label = "Vị trí Bin" },
            new { key = "bookQty", label = "Tồn sổ sách" },
            new { key = "actualQty", label = "Thực kiểm" },
            new { key = "varianceQty", label = "Chênh lệch" },
            new { key = "note", label = "Nguyên nhân / Ghi chú" }
        ],
        ["TEM_BIN"] =
        [
            new { key = "binCode", label = "Mã vị trí Bin" },
            new { key = "zone", label = "Khu vực (Zone)" },
            new { key = "aisleRack", label = "Dãy / Kệ / Tầng" },
            new { key = "capacity", label = "Tải trọng / Sức chứa" },
            new { key = "skuAssigned", label = "SKU đang lưu trữ" },
            new { key = "qrCode", label = "Mã QR / Barcode" }
        ]
    };

    private static object ToTempPrintDto(InvFTempPrint x)
    {
        var shortDocType = ToShortDocType(x.TempPrintType);
        var colsJson = string.IsNullOrWhiteSpace(x.ColumnsJson) ? DefaultColumnsJsonForType(x.TempPrintType) : x.ColumnsJson;
        var cols = ParseSelectedColumns(colsJson, x.TempPrintType);
        return new
        {
            id = x.Id,
            templateCode = x.IF_TempPrintNo,
            templateName = x.IF_TempPrintName,
            docType = shortDocType,
            docTypeLabel = GetDocTypeDisplayLabel(x.TempPrintType),
            tempPrintType = x.TempPrintType,
            paperSize = x.PaperSize,
            orientation = x.Orientation,
            companyHeader = x.NNTName ?? "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
            headerTitle = string.IsNullOrWhiteSpace(x.HeaderTitle) ? DefaultHeaderTitleForType(x.TempPrintType, x.IF_TempPrintName) : x.HeaderTitle,
            showLogo = x.ShowLogo,
            showQrBarcode = x.ShowQrBarcode,
            showSignatures = x.ShowSignatures,
            footerNote = x.FooterNote ?? $"Mẫu in {x.IF_TempPrintNo} ({x.PaperSize}) • SkyCIC WMS Pro",
            columnsJson = colsJson,
            columns = cols,
            customBodyJson = x.CustomBodyJson ?? "{}",
            tempPrintBody = x.TempPrintBody,
            nntAddress = x.NNTAddress ?? "",
            nntPhone = x.NNTPhone ?? "",
            nntBankName = x.NNTBankName ?? "",
            nntAccNo = x.NNTAccNo ?? "",
            watermarkText = x.WatermarkText ?? "",
            isDefault = x.IsDefault,
            flagActive = x.FlagActive,
            remark = x.Remark ?? "",
            isSystemSeed = string.Equals(x.LogLUBy, "seed", StringComparison.OrdinalIgnoreCase),
            updatedAt = x.LogLUDTimeUTC,
            updatedBy = x.LogLUBy,
            // Legacy aliases for seamless compatibility
            iF_TempPrintNo = x.IF_TempPrintNo,
            iF_TempPrintName = x.IF_TempPrintName,
            nntName = x.NNTName ?? ""
        };
    }

    public async Task<object> ListTempPrintConfigsAsync(string? q, string? docType, bool? flagActive, int page, int pageSize)
    {
        var rows = await db.InvFTempPrints.AsNoTracking()
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.TempPrintType)
            .ThenBy(x => x.IF_TempPrintNo)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(docType))
        {
            var normFilter = NormalizeTempPrintType(docType);
            rows = rows.Where(x =>
                string.Equals(x.TempPrintType, normFilter, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ToShortDocType(x.TempPrintType), docType.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (flagActive.HasValue)
            rows = rows.Where(x => x.FlagActive == flagActive.Value).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            rows = rows.Where(x =>
                ContainsCI(x.IF_TempPrintNo, kw) ||
                ContainsCI(x.IF_TempPrintName, kw) ||
                ContainsCI(x.TempPrintType, kw) ||
                ContainsCI(ToShortDocType(x.TempPrintType), kw) ||
                ContainsCI(x.HeaderTitle, kw) ||
                ContainsCI(x.NNTName, kw) ||
                ContainsCI(x.Remark, kw)).ToList();
        }

        var dtos = rows.Select(ToTempPrintDto).ToList();
        var safeSize = Math.Clamp(pageSize <= 0 ? 50 : pageSize, 1, 200);
        var total = dtos.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page <= 0 ? 1 : page, 1, pageCount);
        var pagedItems = dtos.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();

        return new
        {
            totalCount = total,
            page = safePage,
            pageSize = safeSize,
            pageCount,
            items = pagedItems,
            availableDocTypes = AvailableDesignerDocTypes,
            availablePaperSizes = AvailablePaperSizes,
            availableColumnsByDocType = AvailableColumnsByDocType,
            placeholders = PlaceholderDictionary
        };
    }

    public async Task<object?> GetTempPrintConfigAsync(int id)
    {
        var item = await db.InvFTempPrints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return item == null ? null : ToTempPrintDto(item);
    }

    public async Task<(bool ok, string? error, object? data)> CreateTempPrintConfigAsync(TempPrintConfigReq req, string actor)
    {
        var code = (req.TemplateCode ?? req.IF_TempPrintNo ?? "").Trim().ToUpperInvariant();
        var name = (req.TemplateName ?? req.IF_TempPrintName ?? "").Trim();
        var rawDocType = req.DocType ?? req.TempPrintType;
        var normType = NormalizeTempPrintType(rawDocType);
        if (string.IsNullOrWhiteSpace(code))
            code = $"{ToShortDocType(normType)}.{DateTime.UtcNow:yyMMddHHmmss}";
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Tên mẫu in (TemplateName) là bắt buộc.", null);
        if (await db.InvFTempPrints.AnyAsync(x => x.IF_TempPrintNo == code))
            return (false, $"Mã mẫu in '{code}' đã tồn tại.", null);

        var makeDefault = req.IsDefault ?? false;
        if (makeDefault)
        {
            var siblings = await db.InvFTempPrints.Where(x => x.TempPrintType == normType && x.IsDefault).ToListAsync();
            foreach (var s in siblings) s.IsDefault = false;
        }

        var paper = NormalizePaperSize(req.PaperSize);
        var orient = string.IsNullOrWhiteSpace(req.Orientation)
            ? (paper.StartsWith("Label", StringComparison.OrdinalIgnoreCase) ? "LANDSCAPE" : "PORTRAIT")
            : req.Orientation.Trim().ToUpperInvariant();
        var company = (req.CompanyHeader ?? req.NNTName)?.Trim();
        if (string.IsNullOrWhiteSpace(company)) company = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC";

        var item = new InvFTempPrint
        {
            IF_TempPrintNo = code,
            NetworkID = "4221896000",
            OrgIDCode = "0100100100",
            TempPrintType = normType,
            IF_TempPrintName = name,
            PaperSize = paper,
            Orientation = orient,
            TempPrintBody = string.IsNullOrWhiteSpace(req.TempPrintBody)
                ? "ĐƠN VỊ: {{NNTName}}\nCHỨNG TỪ: {{DocCode}} | Ngày: {{DocDate}}\nKho: {{WarehouseName}} | Đối tác: {{PartnerName}}\n{{LinesTable}}\nTổng SL: {{TotalQty}} | Thành tiền: {{TotalAmount}}\nGhi chú: {{Note}}"
                : req.TempPrintBody,
            PlaceholdersCsv = "{{NNTName}},{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{LinesTable}},{{TotalQty}},{{TotalAmount}},{{Note}},{{QrPayload}}",
            NNTName = company,
            NNTAddress = string.IsNullOrWhiteSpace(req.NNTAddress) ? "KCN Bắc Thăng Long, Đông Anh, Hà Nội" : req.NNTAddress.Trim(),
            NNTPhone = string.IsNullOrWhiteSpace(req.NNTPhone) ? "024-3880-6688" : req.NNTPhone.Trim(),
            NNTBankName = req.NNTBankName?.Trim(),
            NNTAccNo = req.NNTAccNo?.Trim(),
            WatermarkText = req.WatermarkText?.Trim(),
            HeaderTitle = string.IsNullOrWhiteSpace(req.HeaderTitle) ? DefaultHeaderTitleForType(normType, name) : req.HeaderTitle.Trim(),
            ShowLogo = req.ShowLogo ?? true,
            ShowQrBarcode = req.ShowQrBarcode ?? true,
            ShowSignatures = req.ShowSignatures ?? (normType != "TEM_BIN" && normType != "TEM_THUNG"),
            FooterNote = string.IsNullOrWhiteSpace(req.FooterNote) ? $"Mẫu in {code} ({paper}) • SkyCIC WMS Pro" : req.FooterNote.Trim(),
            ColumnsJson = string.IsNullOrWhiteSpace(req.ColumnsJson) ? DefaultColumnsJsonForType(normType) : req.ColumnsJson.Trim(),
            CustomBodyJson = string.IsNullOrWhiteSpace(req.CustomBodyJson) ? "{}" : req.CustomBodyJson.Trim(),
            IsDefault = makeDefault,
            FlagActive = req.FlagActive ?? true,
            Remark = req.Remark?.Trim(),
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };

        db.InvFTempPrints.Add(item);
        await db.SaveChangesAsync();
        return (true, null, ToTempPrintDto(item));
    }

    public async Task<(bool ok, string? error, object? data)> UpdateTempPrintConfigAsync(int id, TempPrintConfigReq req, string actor)
    {
        var item = await db.InvFTempPrints.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, "Không tìm thấy mẫu in kho.", null);

        var newCode = (req.TemplateCode ?? req.IF_TempPrintNo)?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(newCode) && !string.Equals(newCode, item.IF_TempPrintNo, StringComparison.OrdinalIgnoreCase))
        {
            if (await db.InvFTempPrints.AnyAsync(x => x.IF_TempPrintNo == newCode && x.Id != id))
                return (false, $"Mã mẫu in '{newCode}' đã tồn tại.", null);
            item.IF_TempPrintNo = newCode;
        }

        var newName = (req.TemplateName ?? req.IF_TempPrintName)?.Trim();
        if (!string.IsNullOrWhiteSpace(newName)) item.IF_TempPrintName = newName;

        var rawDocType = req.DocType ?? req.TempPrintType;
        if (!string.IsNullOrWhiteSpace(rawDocType)) item.TempPrintType = NormalizeTempPrintType(rawDocType);
        if (!string.IsNullOrWhiteSpace(req.PaperSize)) item.PaperSize = NormalizePaperSize(req.PaperSize);
        if (!string.IsNullOrWhiteSpace(req.Orientation)) item.Orientation = req.Orientation.Trim().ToUpperInvariant();

        var company = req.CompanyHeader ?? req.NNTName;
        if (company != null) item.NNTName = company.Trim();
        if (req.HeaderTitle != null) item.HeaderTitle = req.HeaderTitle.Trim();
        if (req.ShowLogo.HasValue) item.ShowLogo = req.ShowLogo.Value;
        if (req.ShowQrBarcode.HasValue) item.ShowQrBarcode = req.ShowQrBarcode.Value;
        if (req.ShowSignatures.HasValue) item.ShowSignatures = req.ShowSignatures.Value;
        if (req.FooterNote != null) item.FooterNote = req.FooterNote.Trim();
        if (req.ColumnsJson != null) item.ColumnsJson = req.ColumnsJson.Trim();
        if (req.CustomBodyJson != null) item.CustomBodyJson = req.CustomBodyJson.Trim();
        if (req.TempPrintBody != null) item.TempPrintBody = req.TempPrintBody;
        if (req.NNTAddress != null) item.NNTAddress = req.NNTAddress.Trim();
        if (req.NNTPhone != null) item.NNTPhone = req.NNTPhone.Trim();
        if (req.NNTBankName != null) item.NNTBankName = req.NNTBankName.Trim();
        if (req.NNTAccNo != null) item.NNTAccNo = req.NNTAccNo.Trim();
        if (req.WatermarkText != null) item.WatermarkText = req.WatermarkText.Trim();
        if (req.Remark != null) item.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;

        if (req.IsDefault == true)
        {
            var siblings = await db.InvFTempPrints.Where(x => x.TempPrintType == item.TempPrintType && x.Id != item.Id && x.IsDefault).ToListAsync();
            foreach (var s in siblings) s.IsDefault = false;
            item.IsDefault = true;
        }
        else if (req.IsDefault == false)
        {
            item.IsDefault = false;
        }

        item.LogLUDTimeUTC = DateTime.UtcNow;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, null, ToTempPrintDto(item));
    }

    public async Task<(bool ok, string? error, int statusCode)> DeleteTempPrintConfigAsync(int id)
    {
        var item = await db.InvFTempPrints.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, "Không tìm thấy mẫu in kho.", 404);
        if (item.IsDefault && string.Equals(item.LogLUBy, "seed", StringComparison.OrdinalIgnoreCase))
            return (false, "Không thể xóa mẫu mặc định hệ thống. Hãy bỏ chọn mặc định trước khi xóa.", 400);

        db.InvFTempPrints.Remove(item);
        await db.SaveChangesAsync();
        return (true, null, 200);
    }

    public async Task<byte[]?> RenderTempPrintPreviewVinaPdfAsync(int id, int? docId = null, string? docCode = null)
    {
        var tpl = await db.InvFTempPrints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (tpl == null) return null;

        var normType = NormalizeTempPrintType(tpl.TempPrintType);
        var shortDocType = ToShortDocType(normType);
        var selectedCols = ParseSelectedColumns(tpl.ColumnsJson, normType);
        var companyHeader = string.IsNullOrWhiteSpace(tpl.NNTName) ? "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC" : tpl.NNTName.Trim();
        var systemName = tpl.ShowLogo ? $"[LOGO SKYCIC WMS] {companyHeader}" : companyHeader;
        var headerTitle = string.IsNullOrWhiteSpace(tpl.HeaderTitle)
            ? DefaultHeaderTitleForType(normType, tpl.IF_TempPrintName)
            : tpl.HeaderTitle.Trim();
        var landscape = string.Equals(tpl.Orientation, "LANDSCAPE", StringComparison.OrdinalIgnoreCase);

        var metaLines = new List<string>();
        if (!string.IsNullOrWhiteSpace(tpl.NNTAddress) || !string.IsNullOrWhiteSpace(tpl.NNTPhone))
            metaLines.Add($"Đơn vị: {companyHeader} • ĐC: {tpl.NNTAddress ?? "KCN Bắc Thăng Long, Hà Nội"} • ĐT: {tpl.NNTPhone ?? "024-3880-6688"}");

        var kpis = new List<VinaPdfKpi>();
        var columns = new List<VinaPdfColumn>();
        var rows = new List<IReadOnlyList<string>>();
        string sampleDocCode;
        string qrPayload;
        VinaPdfSignOff? signOff = null;

        if (normType == "TEM_BIN")
        {
            var wh = await db.Warehouses.AsNoTracking().OrderBy(w => w.Id).FirstOrDefaultAsync();
            var whName = wh?.Name ?? "Kho Phụ tùng Hà Nội (KHO-HN)";
            var putaways = await db.WmsPutawayTasks.AsNoTracking()
                .Include(p => p.Product)
                .OrderByDescending(p => p.Id)
                .Take(6)
                .ToListAsync();
            sampleDocCode = "BIN-LABEL-BATCH-01";
            qrPayload = $"BIN|{(wh?.Code ?? "KHO-HN")}|A01-R02-L03|{tpl.IF_TempPrintNo}";

            metaLines.Add($"Kho áp dụng: {whName} • Khổ tem: {tpl.PaperSize} ({tpl.Orientation}) • Chuẩn mã vạch: Code128 & QR");
            if (tpl.ShowQrBarcode)
                metaLines.Add($"QR / BARCODE: ||||| || |||| ||||| [{qrPayload}]");

            var binEntries = putaways.Count > 0
                ? putaways.Select((p, idx) =>
                {
                    var binCode = string.IsNullOrWhiteSpace(p.ActualBinCode)
                        ? (string.IsNullOrWhiteSpace(p.SuggestedBinCode) ? $"A01-R0{idx + 1}-L01" : p.SuggestedBinCode)
                        : p.ActualBinCode!;
                    var prodCode = p.Product?.Code ?? $"SP-{p.ProductId}";
                    var prodName = p.Product?.Name ?? "Hàng hóa kho";
                    return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["binCode"] = binCode,
                        ["zone"] = $"{p.ZoneType} · Zone {(char)('A' + (idx % 3))}",
                        ["aisleRack"] = $"Dãy {idx + 1:D2} / Kệ 0{(idx % 4) + 1} / Tầng 0{(idx % 3) + 1}",
                        ["capacity"] = "500 kg / 40 kiện",
                        ["skuAssigned"] = $"{prodCode} · {prodName} ({p.Qty:0.##})",
                        ["qrCode"] = $"QR:BIN:{binCode}|{prodCode}"
                    };
                }).ToList()
                : new List<Dictionary<string, string>>
                {
                    new(StringComparer.OrdinalIgnoreCase) { ["binCode"] = "A01-R01-L01", ["zone"] = "Zone A - Hàng luân chuyển nhanh", ["aisleRack"] = "Dãy 01 / Kệ 01 / Tầng 01", ["capacity"] = "500 kg / 40 kiện", ["skuAssigned"] = "PT-LOC-DAU · Lọc dầu động cơ", ["qrCode"] = "QR:BIN:A01-R01-L01|PT-LOC-DAU" },
                    new(StringComparer.OrdinalIgnoreCase) { ["binCode"] = "A01-R02-L03", ["zone"] = "Zone A - Phanh & Gầm", ["aisleRack"] = "Dãy 01 / Kệ 02 / Tầng 03", ["capacity"] = "600 kg / 30 bộ", ["skuAssigned"] = "PT-MA-PHANH-TR · Má phanh trước", ["qrCode"] = "QR:BIN:A01-R02-L03|PT-MA-PHANH-TR" },
                    new(StringComparer.OrdinalIgnoreCase) { ["binCode"] = "B02-R01-L02", ["zone"] = "Zone B - Điện & Đèn", ["aisleRack"] = "Dãy 02 / Kệ 01 / Tầng 02", ["capacity"] = "350 kg / 50 hộp", ["skuAssigned"] = "PT-BUGI-IR · Bugi Iridium", ["qrCode"] = "QR:BIN:B02-R01-L02|PT-BUGI-IR" },
                    new(StringComparer.OrdinalIgnoreCase) { ["binCode"] = "C01-R03-L01", ["zone"] = "Zone C - Dầu nhớt & Hóa chất", ["aisleRack"] = "Dãy 03 / Kệ 03 / Tầng 01", ["capacity"] = "800 kg / 20 thùng", ["skuAssigned"] = "PT-DAU-5W30 · Dầu động cơ 5W30", ["qrCode"] = "QR:BIN:C01-R03-L01|PT-DAU-5W30" }
                };

            kpis.Add(new VinaPdfKpi("Mã mẫu tem", tpl.IF_TempPrintNo));
            kpis.Add(new VinaPdfKpi("Khổ tem nhãn", $"{tpl.PaperSize} ({tpl.Orientation})"));
            kpis.Add(new VinaPdfKpi("Số vị trí Bin mẫu", binEntries.Count.ToString()));
            kpis.Add(new VinaPdfKpi("Trạng thái QR/Barcode", tpl.ShowQrBarcode ? "Đang bật" : "Đã tắt"));

            var colDefs = new Dictionary<string, (string Header, double Ratio, bool Right)>(StringComparer.OrdinalIgnoreCase)
            {
                ["binCode"] = ("Mã vị trí Bin", 1.2, false),
                ["zone"] = ("Khu vực (Zone)", 1.6, false),
                ["aisleRack"] = ("Dãy / Kệ / Tầng", 1.5, false),
                ["capacity"] = ("Tải trọng / Sức chứa", 1.2, false),
                ["skuAssigned"] = ("SKU đang lưu trữ", 2.0, false),
                ["qrCode"] = ("Mã QR / Barcode", 1.8, false)
            };

            foreach (var key in selectedCols)
            {
                if (colDefs.TryGetValue(key, out var def))
                    columns.Add(new VinaPdfColumn(def.Header, def.Ratio, def.Right));
            }
            if (columns.Count == 0)
            {
                selectedCols = ["binCode", "zone", "aisleRack", "capacity", "skuAssigned", "qrCode"];
                foreach (var key in selectedCols)
                    columns.Add(new VinaPdfColumn(colDefs[key].Header, colDefs[key].Ratio, colDefs[key].Right));
            }

            foreach (var entry in binEntries)
            {
                var r = new List<string>();
                foreach (var key in selectedCols)
                {
                    if (colDefs.ContainsKey(key))
                        r.Add(entry.TryGetValue(key, out var val) ? val : "—");
                }
                rows.Add(r);
            }

            if (tpl.ShowSignatures)
                signOff = new VinaPdfSignOff("Nhân viên sắp xếp kệ", "(Ký, ghi rõ họ tên)", "Giám sát kho vận", "(Ký, ghi rõ họ tên)");
        }
        else if (normType == "PHIEU_KIEM_KE")
        {
            var audit = await db.InvAudits.AsNoTracking()
                .Include(a => a.Warehouse)
                .Include(a => a.Lines).ThenInclude(l => l.Product)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync();

            sampleDocCode = audit?.Code ?? "KK260801-0001";
            var whName = audit?.Warehouse?.Name ?? "Kho Phụ tùng Hà Nội (KHO-HN)";
            qrPayload = $"PKK|{sampleDocCode}|{tpl.IF_TempPrintNo}";

            metaLines.Add($"Số phiếu kiểm kê: {sampleDocCode} • Ngày kiểm: {(audit?.CreatedAt ?? DateTime.Now):dd/MM/yyyy} • Kho: {whName}");
            if (tpl.ShowQrBarcode)
                metaLines.Add($"QR / BARCODE: ||||| || |||| ||||| [{qrPayload}]");

            var auditRows = (audit?.Lines?.Count ?? 0) > 0
                ? audit!.Lines.Select((l, idx) => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["stt"] = (idx + 1).ToString(),
                    ["code"] = l.Product?.Code ?? $"SP-{l.ProductId}",
                    ["name"] = l.Product?.Name ?? "Hàng hóa kho",
                    ["uom"] = l.Product?.Uom ?? "cái",
                    ["binCode"] = $"A01-R0{(idx % 4) + 1}-L01",
                    ["bookQty"] = l.QtyInit.ToString("#,##0.##", ViCulture),
                    ["actualQty"] = l.QtyActual.ToString("#,##0.##", ViCulture),
                    ["varianceQty"] = (l.QtyActual - l.QtyInit).ToString("+#,##0.##;-#,##0.##;0", ViCulture),
                    ["note"] = l.QtyActual == l.QtyInit ? "Khớp tồn" : "Chênh lệch kiểm đếm"
                }).ToList()
                : new List<Dictionary<string, string>>
                {
                    new(StringComparer.OrdinalIgnoreCase) { ["stt"] = "1", ["code"] = "PT-LOC-DAU", ["name"] = "Lọc dầu động cơ", ["uom"] = "cái", ["binCode"] = "A01-R01-L01", ["bookQty"] = "120", ["actualQty"] = "120", ["varianceQty"] = "0", ["note"] = "Khớp tồn" },
                    new(StringComparer.OrdinalIgnoreCase) { ["stt"] = "2", ["code"] = "PT-MA-PHANH-TR", ["name"] = "Má phanh trước", ["uom"] = "bộ", ["binCode"] = "A01-R02-L03", ["bookQty"] = "45", ["actualQty"] = "44", ["varianceQty"] = "-1", ["note"] = "Thiếu 1 bộ chờ đối soát" },
                    new(StringComparer.OrdinalIgnoreCase) { ["stt"] = "3", ["code"] = "PT-BUGI-IR", ["name"] = "Bugi Iridium cao cấp", ["uom"] = "cái", ["binCode"] = "B02-R01-L02", ["bookQty"] = "200", ["actualQty"] = "202", ["varianceQty"] = "+2", ["note"] = "Thừa do chưa vào sổ trả hàng" }
                };

            var totalBook = audit?.Lines?.Sum(l => l.QtyInit) ?? 365m;
            var totalActual = audit?.Lines?.Sum(l => l.QtyActual) ?? 366m;
            var diff = totalActual - totalBook;

            kpis.Add(new VinaPdfKpi("Số phiếu kiểm kê", sampleDocCode));
            kpis.Add(new VinaPdfKpi("Kho kiểm kê", whName));
            kpis.Add(new VinaPdfKpi("Tồn sổ / Thực kiểm", $"{totalBook:#,##0.##} / {totalActual:#,##0.##}"));
            kpis.Add(new VinaPdfKpi("Tổng chênh lệch", diff.ToString("+#,##0.##;-#,##0.##;0", ViCulture)));

            var colDefs = new Dictionary<string, (string Header, double Ratio, bool Right)>(StringComparer.OrdinalIgnoreCase)
            {
                ["stt"] = ("STT", 0.45, false),
                ["code"] = ("Mã hàng", 1.25, false),
                ["name"] = ("Tên hàng hóa", 2.2, false),
                ["uom"] = ("ĐVT", 0.65, false),
                ["binCode"] = ("Vị trí Bin", 1.1, false),
                ["bookQty"] = ("Tồn sổ sách", 0.95, true),
                ["actualQty"] = ("Thực kiểm", 0.95, true),
                ["varianceQty"] = ("Chênh lệch", 0.95, true),
                ["note"] = ("Ghi chú", 1.5, false)
            };

            foreach (var key in selectedCols)
            {
                if (colDefs.TryGetValue(key, out var def))
                    columns.Add(new VinaPdfColumn(def.Header, def.Ratio, def.Right));
            }
            if (columns.Count == 0)
            {
                selectedCols = ["stt", "code", "name", "uom", "bookQty", "actualQty", "varianceQty"];
                foreach (var key in selectedCols)
                    columns.Add(new VinaPdfColumn(colDefs[key].Header, colDefs[key].Ratio, colDefs[key].Right));
            }

            foreach (var entry in auditRows)
            {
                var r = new List<string>();
                foreach (var key in selectedCols)
                {
                    if (colDefs.ContainsKey(key))
                        r.Add(entry.TryGetValue(key, out var val) ? val : "—");
                }
                rows.Add(r);
            }

            if (tpl.ShowSignatures)
                signOff = new VinaPdfSignOff("Trưởng ban kiểm kê", "(Ký, ghi rõ họ tên)", "Thủ kho / Kế toán trưởng", "(Ký, ghi rõ họ tên)");
        }
        else
        {
            var data = await ResolvePrintSampleAsync(tpl, docId, docCode);
            sampleDocCode = data.DocCode;
            qrPayload = data.QrPayload;

            metaLines.Add($"Số chứng từ: {data.DocCode} • Ngày: {data.DocDate} • Kho: {data.WarehouseName} • Đối tác: {data.PartnerName}");
            if (!string.IsNullOrWhiteSpace(data.InvoiceNo) && data.InvoiceNo != "—")
                metaLines.Add($"Hóa đơn: {data.InvoiceNo} • Tham chiếu: {data.RefNo} • Diễn giải: {data.Note}");
            if (tpl.ShowQrBarcode)
                metaLines.Add($"QR / BARCODE: ||||| || |||| ||||| [{qrPayload}|{tpl.IF_TempPrintNo}]");

            kpis.Add(new VinaPdfKpi("Số chứng từ", data.DocCode));
            kpis.Add(new VinaPdfKpi("Kho tác nghiệp", data.WarehouseName));
            kpis.Add(new VinaPdfKpi("Tổng số lượng", data.TotalQty.ToString("#,##0.##", ViCulture)));
            kpis.Add(new VinaPdfKpi("Tổng giá trị", data.TotalAmount.ToString("#,##0", ViCulture) + " đ"));

            var colDefs = new Dictionary<string, (string Header, double Ratio, bool Right)>(StringComparer.OrdinalIgnoreCase)
            {
                ["stt"] = ("STT", 0.45, false),
                ["code"] = ("Mã hàng", 1.2, false),
                ["name"] = ("Tên hàng hóa", 2.3, false),
                ["uom"] = ("ĐVT", 0.65, false),
                ["lotNo"] = ("Số lô / FEFO", 1.15, false),
                ["binCode"] = ("Vị trí Bin", 1.05, false),
                ["qty"] = ("Số lượng", 0.85, true),
                ["unitPrice"] = ("Đơn giá", 1.1, true),
                ["lineTotal"] = ("Thành tiền", 1.25, true),
                ["note"] = ("Ghi chú", 1.2, false)
            };

            foreach (var key in selectedCols)
            {
                if (colDefs.TryGetValue(key, out var def))
                    columns.Add(new VinaPdfColumn(def.Header, def.Ratio, def.Right));
            }
            if (columns.Count == 0)
            {
                selectedCols = ["stt", "code", "name", "uom", "qty", "unitPrice", "lineTotal"];
                foreach (var key in selectedCols)
                    columns.Add(new VinaPdfColumn(colDefs[key].Header, colDefs[key].Ratio, colDefs[key].Right));
            }

            for (var idx = 0; idx < data.Lines.Count; idx++)
            {
                var l = data.Lines[idx];
                var rowMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["stt"] = (idx + 1).ToString(),
                    ["code"] = l.Code,
                    ["name"] = l.Name,
                    ["uom"] = l.Uom,
                    ["lotNo"] = $"LOT-{DateTime.UtcNow:yyyyMM}-{(idx + 1):D2}",
                    ["binCode"] = $"A01-R0{(idx % 4) + 1}-L01",
                    ["qty"] = l.Qty.ToString("#,##0.##", ViCulture),
                    ["unitPrice"] = l.Price.ToString("#,##0", ViCulture),
                    ["lineTotal"] = l.Total.ToString("#,##0", ViCulture),
                    ["note"] = "Đạt KCS"
                };
                var r = new List<string>();
                foreach (var key in selectedCols)
                {
                    if (colDefs.ContainsKey(key))
                        r.Add(rowMap.TryGetValue(key, out var val) ? val : "—");
                }
                rows.Add(r);
            }

            if (tpl.ShowSignatures)
            {
                signOff = normType == "PHIEU_NHAP"
                    ? new VinaPdfSignOff("Thủ kho nhập", "(Ký, ghi rõ họ tên)", "Người giao hàng / Phụ trách", "(Ký, ghi rõ họ tên)")
                    : normType == "PHIEU_XUAT"
                        ? new VinaPdfSignOff("Thủ kho xuất", "(Ký, ghi rõ họ tên)", "Người nhận hàng / Khách hàng", "(Ký, ghi rõ họ tên)")
                        : new VinaPdfSignOff("Người lập phiếu", "(Ký, ghi rõ họ tên)", "Quản lý kho duyệt", "(Ký, ghi rõ họ tên)");
            }
        }

        var footerNote = string.IsNullOrWhiteSpace(tpl.FooterNote)
            ? $"Mẫu in {tpl.IF_TempPrintNo} ({shortDocType} • {tpl.PaperSize}) • SkyCIC WMS Pro"
            : tpl.FooterNote.Trim();

        var pdfReq = new VinaPdfDocumentRequest
        {
            Title = headerTitle,
            Subtitle = $"Mã mẫu: {tpl.IF_TempPrintNo} • Loại: {GetDocTypeDisplayLabel(normType)} • Khổ giấy: {tpl.PaperSize} ({tpl.Orientation}) • Logo: {(tpl.ShowLogo ? "Bật" : "Tắt")} • QR/Barcode: {(tpl.ShowQrBarcode ? "Bật" : "Tắt")}",
            SystemName = systemName,
            DocumentCode = $"{tpl.IF_TempPrintNo} | {sampleDocCode}",
            Landscape = landscape,
            MetaLines = metaLines,
            Kpis = kpis,
            Columns = columns,
            Rows = rows,
            SignOff = signOff,
            FooterNote = footerNote
        };

        return VinaPdfWriter.Generate(pdfReq);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. MasterServer APIs
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<object> MasterServerLoginAsync(MasterServerLoginReq req)
    {
        var code = (req.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return new { ok = false, errCode = "MasterServer.UserRequired", error = "Cần UserCode." };

        var user = await db.SysUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserCode == code && u.FlagActive);
        if (user == null)
            return new { ok = false, errCode = "MasterServer.UserNotFound", error = $"Không tìm thấy tài khoản '{code}'." };

        var groups = await db.SysUserInGroups.AsNoTracking()
            .Where(g => g.UserCode == user.UserCode)
            .Select(g => g.GroupCode)
            .ToListAsync();

        return new
        {
            ok = true,
            accessToken = $"msv_{Guid.NewGuid():N}",
            user = new { user.UserCode, user.UserName, user.EMail, user.Mst, user.FlagSysAdmin, groups },
            issuedAtUtc = DateTime.UtcNow
        };
    }

    public async Task<object> MasterServerNextSeqAsync(MasterServerSeqReq req)
    {
        var st = (req.SeqType ?? "DOC").Trim().ToUpperInvariant();
        var prefix = string.IsNullOrWhiteSpace(req.Prefix)
            ? st switch
            {
                "IN" or "PN" => "PN",
                "OUT" or "PX" => "PX",
                "MOVE" or "DC" => "DC",
                "AUDIT" or "KK" => "KK",
                "TEMPPRINT" or "TP" => "TP",
                _ => st
            }
            : req.Prefix.Trim().ToUpperInvariant();

        var count = st switch
        {
            "IN" or "PN" => await db.Docs.CountAsync(d => d.Type == DocType.In),
            "OUT" or "PX" => await db.Docs.CountAsync(d => d.Type == DocType.Out),
            "MOVE" or "DC" => await db.InvMoveOrds.CountAsync(),
            "AUDIT" or "KK" => await db.InvAudits.CountAsync(),
            "TEMPPRINT" or "TP" => await db.InvFTempPrints.CountAsync(),
            "DEALER" or "DL" => await db.MstDealers.CountAsync(),
            _ => await db.Docs.CountAsync()
        };

        var nextNo = $"{prefix}{DateTime.Now:yyMMdd}-{(count + 1):D4}";
        return new { ok = true, seqType = st, nextSeq = nextNo, generatedAtUtc = DateTime.UtcNow };
    }

    public async Task<object> MasterServerNetworksAsync(string? q)
    {
        var items = await db.MstNetworks.AsNoTracking().OrderBy(n => n.NetworkId).ToListAsync();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            items = items.Where(n => ContainsCI(n.NetworkId, kw) || ContainsCI(n.NetworkName, kw) || ContainsCI(n.OrgName, kw) || ContainsCI(n.Mst, kw)).ToList();
        }
        return new { count = items.Count, items };
    }

    public async Task<object> MasterServerNntAsync(string mst)
    {
        var code = mst.Trim();
        var nnt = await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(x => x.Mst == code);
        if (nnt != null) return new { found = true, data = nnt };
        var all = await db.MstNnts.AsNoTracking().OrderBy(x => x.Mst).Take(50).ToListAsync();
        return new { found = false, count = all.Count, items = all };
    }

    public async Task<object> MasterServerHealthAsync()
    {
        return new
        {
            ok = true,
            server = "MiniWMS.MasterServer",
            warehouses = await db.Warehouses.CountAsync(),
            products = await db.Products.CountAsync(),
            sysUsers = await db.SysUsers.CountAsync(),
            sysModules = await db.SysModules.CountAsync(),
            dealers = await db.MstDealers.CountAsync(),
            tempPrints = await db.InvFTempPrints.CountAsync(),
            timestampUtc = DateTime.UtcNow
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. ReportServer APIs
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<object> ReportServerInvAuditAsync(int? warehouseId, string? status, string? q)
    {
        var audits = await db.InvAudits.AsNoTracking()
            .Include(a => a.Warehouse)
            .Include(a => a.Lines)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        if (warehouseId.HasValue) audits = audits.Where(a => a.WarehouseId == warehouseId.Value).ToList();
        if (!string.IsNullOrWhiteSpace(status)) audits = audits.Where(a => string.Equals(a.Status.ToString(), status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(q)) audits = audits.Where(a => ContainsCI(a.Code, q.Trim()) || ContainsCI(a.Remark, q.Trim())).ToList();

        var items = audits.Select(a => new
        {
            a.Id,
            a.Code,
            warehouse = a.Warehouse?.Name ?? $"Kho #{a.WarehouseId}",
            status = a.Status.ToString().ToUpperInvariant(),
            cycleStatus = a.CycleStatus,
            lineCount = a.Lines.Count,
            totalVarianceQty = a.TotalVarianceQty,
            totalVarianceValue = a.TotalVarianceValue,
            createdBy = a.CreatedBy,
            createdAt = a.CreatedAt,
            remark = a.Remark
        }).ToList();

        return new
        {
            count = items.Count,
            totalVarianceQty = items.Sum(x => x.totalVarianceQty),
            totalVarianceValue = items.Sum(x => x.totalVarianceValue),
            items
        };
    }

    public async Task<object> ReportServerInvOutAsync(int? warehouseId, string? status, string? q)
    {
        var docs = await db.Docs.AsNoTracking()
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.Out)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        if (warehouseId.HasValue) docs = docs.Where(d => d.FromWarehouseId == warehouseId.Value).ToList();
        if (!string.IsNullOrWhiteSpace(status)) docs = docs.Where(d => string.Equals(d.SkycicStatus, status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(q)) docs = docs.Where(d => ContainsCI(d.Code, q.Trim()) || ContainsCI(d.PartnerName, q.Trim()) || ContainsCI(d.RefNo, q.Trim())).ToList();

        var items = docs.Select(d => new
        {
            d.Id,
            d.Code,
            d.InvType,
            warehouse = d.FromWarehouse?.Name ?? "—",
            d.CustomerCode,
            d.PartnerName,
            d.InvoiceNo,
            d.RefNo,
            totalQty = d.Lines.Sum(l => l.Quantity),
            totalValAfterVat = d.TotalValAfterVat > 0 ? d.TotalValAfterVat : d.Lines.Sum(l => l.Quantity * l.UnitPrice),
            status = d.SkycicStatus,
            createdAt = d.CreatedAt
        }).ToList();

        return new
        {
            count = items.Count,
            totalQty = items.Sum(x => x.totalQty),
            totalValue = items.Sum(x => x.totalValAfterVat),
            items
        };
    }

    public async Task<object> ReportServerInvoicesAsync(string? mst, string? q)
    {
        var docs = await db.Docs.AsNoTracking()
            .Where(d => !string.IsNullOrEmpty(d.InvoiceNo) || d.Type == DocType.Out)
            .OrderByDescending(d => d.CreatedAt)
            .Take(200)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(q))
            docs = docs.Where(d => ContainsCI(d.Code, q.Trim()) || ContainsCI(d.InvoiceNo, q.Trim()) || ContainsCI(d.PartnerName, q.Trim())).ToList();

        var groups = await db.InvoiceTempGroups.AsNoTracking().ToListAsync();
        if (!string.IsNullOrWhiteSpace(mst))
            groups = groups.Where(g => string.Equals(g.MST, mst.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        var items = docs.Select(d => new
        {
            docCode = d.Code,
            docType = d.Type.ToString(),
            invoiceNo = d.InvoiceNo ?? $"HD-{d.Code}",
            invoiceSign = d.InvoiceSign ?? "1C26TYY",
            partnerName = d.PartnerName ?? "Khách hàng kho",
            totalBeforeVat = d.TotalValBeforeVat > 0 ? d.TotalValBeforeVat : d.TotalValue,
            totalVat = d.TotalValVat,
            totalAfterVat = d.TotalValAfterVat > 0 ? d.TotalValAfterVat : d.TotalValue,
            status = d.SkycicStatus,
            syncedAt = d.CreatedAt
        }).ToList();

        return new
        {
            count = items.Count,
            invoiceTempGroupCount = groups.Count,
            totalAmount = items.Sum(x => x.totalAfterVat),
            items
        };
    }

    public async Task<object> ReportServerNntAsync(string? q)
    {
        var items = await db.MstNnts.AsNoTracking().OrderBy(n => n.Mst).ToListAsync();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            items = items.Where(n => ContainsCI(n.Mst, kw) || ContainsCI(n.NntFullName, kw) || ContainsCI(n.ContactName, kw)).ToList();
        }
        return new { count = items.Count, items };
    }

    public async Task<byte[]> RenderReportServerPdfAsync(ReportServerPdfReq req)
    {
        var rtype = (req.ReportType ?? "INV_OUT").Trim().ToUpperInvariant();
        if (rtype == "INV_AUDIT")
        {
            var audits = await db.InvAudits.AsNoTracking().Include(a => a.Warehouse).Include(a => a.Lines).OrderByDescending(a => a.CreatedAt).Take(100).ToListAsync();
            using var pdf = new ManagedPdfWriter(
                "SKYCIC WMS · REPORTSERVER",
                "BÁO CÁO TỔNG HỢP KIỂM KÊ KHO (REPORTSERVER)",
                $"Số phiếu kiểm kê: {audits.Count}",
                $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}",
                "MiniWMS ReportServer · PdfSharpCore");
            pdf.AddTable(
                ["Số phiếu KK", "Kho", "Trạng thái", "Số dòng", "SL Chênh lệch", "Giá trị CL", "Người lập"],
                [1.4, 2.0, 1.0, 0.8, 1.0, 1.3, 1.2],
                audits.Select(a => (IReadOnlyList<string>)
                [
                    a.Code, a.Warehouse?.Name ?? $"Kho #{a.WarehouseId}", a.CycleStatus,
                    a.Lines.Count.ToString(), a.TotalVarianceQty.ToString("#,##0.##", ViCulture),
                    a.TotalVarianceValue.ToString("#,##0", ViCulture), a.CreatedBy
                ]).ToList(),
                [false, false, false, true, true, true, false]);
            return pdf.Finish();
        }

        var balances = await wms.BalancesAsync(req.WarehouseId);
        using var balPdf = new ManagedPdfWriter(
            "SKYCIC WMS · REPORTSERVER",
            "BÁO CÁO TỒN KHO & CHỨNG TỪ XUẤT (REPORTSERVER)",
            $"Tổng bản ghi: {balances.Count}",
            $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}",
            "MiniWMS ReportServer · PdfSharpCore");
        balPdf.AddTable(
            ["Kho", "Mã hàng", "Tên hàng", "ĐVT", "Tồn kho", "Giá trị tồn"],
            [1.6, 1.2, 2.4, 0.7, 1.0, 1.4],
            balances.Take(150).Select(b => (IReadOnlyList<string>)
            [
                b.Warehouse, b.ProductCode, b.ProductName, b.Uom,
                b.Qty.ToString("#,##0", ViCulture), b.Value.ToString("#,##0", ViCulture)
            ]).ToList(),
            [false, false, false, false, true, true]);
        return balPdf.Finish();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. SysModules CRUD
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<object> ListSysModulesAsync(string? q, string? solutionCode, int page, int pageSize)
    {
        var rows = await db.SysModules.AsNoTracking().OrderBy(m => m.ModuleCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(solutionCode))
            rows = rows.Where(m => string.Equals(m.SolutionCode, solutionCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            rows = rows.Where(m => ContainsCI(m.ModuleCode, kw) || ContainsCI(m.ModuleName, kw) || ContainsCI(m.Description, kw)).ToList();
        }
        return Paged(rows, page, pageSize);
    }

    public async Task<SysModule?> GetSysModuleAsync(string moduleCode)
        => await db.SysModules.AsNoTracking().FirstOrDefaultAsync(m => m.ModuleCode == moduleCode.Trim());

    public async Task<(bool ok, string? error, SysModule? data)> CreateSysModuleAsync(SysModuleUpsertReq req, string actor)
    {
        var code = (req.ModuleCode ?? "").Trim().ToUpperInvariant();
        var name = (req.ModuleName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return (false, "ModuleCode và ModuleName là bắt buộc.", null);
        if (await db.SysModules.AnyAsync(m => m.ModuleCode == code))
            return (false, $"ModuleCode '{code}' đã tồn tại.", null);

        var item = new SysModule
        {
            ModuleCode = code,
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "4221896000" : req.NetworkID.Trim(),
            SolutionCode = string.IsNullOrWhiteSpace(req.SolutionCode) ? "VINACORE.WMS" : req.SolutionCode.Trim().ToUpperInvariant(),
            ModuleName = name,
            Description = req.Description?.Trim(),
            QtyInvoice = req.QtyInvoice ?? 0,
            ValCapacity = req.ValCapacity ?? 10m,
            FlagActive = req.FlagActive ?? true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.SysModules.Add(item);
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error, SysModule? data)> UpdateSysModuleAsync(string moduleCode, SysModuleUpsertReq req, string actor)
    {
        var item = await db.SysModules.FirstOrDefaultAsync(m => m.ModuleCode == moduleCode.Trim());
        if (item == null) return (false, $"Không tìm thấy module '{moduleCode}'.", null);
        if (!string.IsNullOrWhiteSpace(req.ModuleName)) item.ModuleName = req.ModuleName.Trim();
        if (!string.IsNullOrWhiteSpace(req.SolutionCode)) item.SolutionCode = req.SolutionCode.Trim().ToUpperInvariant();
        if (req.Description != null) item.Description = req.Description.Trim();
        if (req.QtyInvoice.HasValue) item.QtyInvoice = req.QtyInvoice.Value;
        if (req.ValCapacity.HasValue) item.ValCapacity = req.ValCapacity.Value;
        if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
        item.LogLUDTimeUTC = DateTime.UtcNow;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error)> DeleteSysModuleAsync(string moduleCode)
    {
        var item = await db.SysModules.FirstOrDefaultAsync(m => m.ModuleCode == moduleCode.Trim());
        if (item == null) return (false, $"Không tìm thấy module '{moduleCode}'.");
        db.SysModules.Remove(item);
        await db.SaveChangesAsync();
        return (true, null);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. MstDealer CRUD + Tree
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<object> ListMstDealersAsync(string? q, string? provinceCode, string? dlType, int page, int pageSize)
    {
        var rows = await db.MstDealers.AsNoTracking().OrderBy(d => d.DLLevel).ThenBy(d => d.DLCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(provinceCode))
            rows = rows.Where(d => string.Equals(d.ProvinceCode, provinceCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(dlType))
            rows = rows.Where(d => string.Equals(d.DLType, dlType.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            rows = rows.Where(d => ContainsCI(d.DLCode, kw) || ContainsCI(d.DLName, kw) || ContainsCI(d.DLAddress, kw) || ContainsCI(d.DLPresentBy, kw)).ToList();
        }
        return Paged(rows, page, pageSize);
    }

    public async Task<object> GetMstDealerTreeAsync()
    {
        var rows = await db.MstDealers.AsNoTracking().OrderBy(d => d.DLLevel).ThenBy(d => d.DLCode).ToListAsync();
        return new { count = rows.Count, items = rows };
    }

    public async Task<MstDealer?> GetMstDealerAsync(string dlCode)
        => await db.MstDealers.AsNoTracking().FirstOrDefaultAsync(d => d.DLCode == dlCode.Trim());

    public async Task<(bool ok, string? error, MstDealer? data)> CreateMstDealerAsync(MstDealerUpsertReq req, string actor)
    {
        var code = (req.DLCode ?? "").Trim().ToUpperInvariant();
        var name = (req.DLName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return (false, "DLCode và DLName là bắt buộc.", null);
        if (await db.MstDealers.AnyAsync(d => d.DLCode == code))
            return (false, $"Mã đại lý '{code}' đã tồn tại.", null);

        var parent = string.IsNullOrWhiteSpace(req.DLCodeParent) ? "ALL" : req.DLCodeParent.Trim().ToUpperInvariant();
        if (string.Equals(parent, code, StringComparison.OrdinalIgnoreCase))
            return (false, "Đại lý cha không được trùng chính nó.", null);

        var item = new MstDealer
        {
            DLCode = code,
            DLCodeParent = parent,
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "4221896000" : req.NetworkID.Trim(),
            DLLevel = req.DLLevel ?? (parent == "ALL" ? 0 : 1),
            DLBUCode = parent == "ALL" ? code : $"{parent}.{code}",
            DLBUPattern = parent == "ALL" ? code : $"{parent}/{code}",
            ProvinceCode = req.ProvinceCode?.Trim(),
            DLName = name,
            DLType = string.IsNullOrWhiteSpace(req.DLType) ? "DEALER" : req.DLType.Trim().ToUpperInvariant(),
            DLAddress = req.DLAddress?.Trim(),
            DLPresentBy = req.DLPresentBy?.Trim(),
            DLGovIDNumber = req.DLGovIDNumber?.Trim(),
            DLEmail = req.DLEmail?.Trim(),
            DLPhoneNo = req.DLPhoneNo?.Trim(),
            Remark = req.Remark?.Trim(),
            FlagActive = req.FlagActive ?? true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.MstDealers.Add(item);
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error, MstDealer? data)> UpdateMstDealerAsync(string dlCode, MstDealerUpsertReq req, string actor)
    {
        var item = await db.MstDealers.FirstOrDefaultAsync(d => d.DLCode == dlCode.Trim());
        if (item == null) return (false, $"Không tìm thấy đại lý '{dlCode}'.", null);

        if (!string.IsNullOrWhiteSpace(req.DLName)) item.DLName = req.DLName.Trim();
        if (req.DLCodeParent != null)
        {
            var p = string.IsNullOrWhiteSpace(req.DLCodeParent) ? "ALL" : req.DLCodeParent.Trim().ToUpperInvariant();
            if (string.Equals(p, item.DLCode, StringComparison.OrdinalIgnoreCase))
                return (false, "Đại lý cha không được trùng chính nó.", null);
            item.DLCodeParent = p;
            item.DLBUCode = p == "ALL" ? item.DLCode : $"{p}.{item.DLCode}";
            item.DLBUPattern = p == "ALL" ? item.DLCode : $"{p}/{item.DLCode}";
        }
        if (req.DLLevel.HasValue) item.DLLevel = req.DLLevel.Value;
        if (req.ProvinceCode != null) item.ProvinceCode = req.ProvinceCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.DLType)) item.DLType = req.DLType.Trim().ToUpperInvariant();
        if (req.DLAddress != null) item.DLAddress = req.DLAddress.Trim();
        if (req.DLPresentBy != null) item.DLPresentBy = req.DLPresentBy.Trim();
        if (req.DLGovIDNumber != null) item.DLGovIDNumber = req.DLGovIDNumber.Trim();
        if (req.DLEmail != null) item.DLEmail = req.DLEmail.Trim();
        if (req.DLPhoneNo != null) item.DLPhoneNo = req.DLPhoneNo.Trim();
        if (req.Remark != null) item.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
        item.LogLUDTimeUTC = DateTime.UtcNow;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error)> DeleteMstDealerAsync(string dlCode)
    {
        var item = await db.MstDealers.FirstOrDefaultAsync(d => d.DLCode == dlCode.Trim());
        if (item == null) return (false, $"Không tìm thấy đại lý '{dlCode}'.");
        if (await db.MstDealers.AnyAsync(d => d.DLCodeParent == item.DLCode))
            return (false, $"Đại lý '{item.DLCode}' còn đại lý trực thuộc, không thể xóa.");
        db.MstDealers.Remove(item);
        await db.SaveChangesAsync();
        return (true, null);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 6. InvoiceTempGroup CRUD + Inventory Sync
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<object> ListInvoiceTempGroupsAsync(string? q, string? vatType, int page, int pageSize)
    {
        var rows = await db.InvoiceTempGroups.AsNoTracking().OrderBy(x => x.InvoiceTGroupCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(vatType))
            rows = rows.Where(x => string.Equals(x.VATType, vatType.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            rows = rows.Where(x => ContainsCI(x.InvoiceTGroupCode, kw) || ContainsCI(x.InvoiceTGroupName, kw) || ContainsCI(x.MST, kw) || ContainsCI(x.Spec_Prd_Type, kw)).ToList();
        }
        return Paged(rows, page, pageSize);
    }

    public async Task<(bool ok, string? error, InvoiceTempGroup? data)> CreateInvoiceTempGroupAsync(InvoiceTempGroupUpsertReq req, string actor)
    {
        var code = (req.InvoiceTGroupCode ?? "").Trim().ToUpperInvariant();
        var name = (req.InvoiceTGroupName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            return (false, "InvoiceTGroupCode và InvoiceTGroupName là bắt buộc.", null);
        if (await db.InvoiceTempGroups.AnyAsync(x => x.InvoiceTGroupCode == code))
            return (false, $"Nhóm mẫu hóa đơn '{code}' đã tồn tại.", null);

        var item = new InvoiceTempGroup
        {
            InvoiceTGroupCode = code,
            MST = string.IsNullOrWhiteSpace(req.MST) ? "0100100100" : req.MST.Trim(),
            VATType = string.IsNullOrWhiteSpace(req.VATType) ? "10%" : req.VATType.Trim(),
            InvoiceTGroupName = name,
            InvoiceTGroupBody = req.InvoiceTGroupBody,
            Spec_Prd_Type = req.Spec_Prd_Type?.Trim(),
            TempPrintTypeRef = string.IsNullOrWhiteSpace(req.TempPrintTypeRef) ? "PHIEU_XUAT" : req.TempPrintTypeRef.Trim().ToUpperInvariant(),
            SyncStatus = "PENDING",
            FlagActive = req.FlagActive ?? true,
            Remark = req.Remark?.Trim(),
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.InvoiceTempGroups.Add(item);
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error, InvoiceTempGroup? data)> UpdateInvoiceTempGroupAsync(string code, InvoiceTempGroupUpsertReq req, string actor)
    {
        var item = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == code.Trim());
        if (item == null) return (false, $"Không tìm thấy nhóm mẫu hóa đơn '{code}'.", null);

        if (!string.IsNullOrWhiteSpace(req.InvoiceTGroupName)) item.InvoiceTGroupName = req.InvoiceTGroupName.Trim();
        if (!string.IsNullOrWhiteSpace(req.MST)) item.MST = req.MST.Trim();
        if (!string.IsNullOrWhiteSpace(req.VATType)) item.VATType = req.VATType.Trim();
        if (req.InvoiceTGroupBody != null) item.InvoiceTGroupBody = req.InvoiceTGroupBody;
        if (req.Spec_Prd_Type != null) item.Spec_Prd_Type = req.Spec_Prd_Type.Trim();
        if (req.TempPrintTypeRef != null) item.TempPrintTypeRef = req.TempPrintTypeRef.Trim().ToUpperInvariant();
        if (req.Remark != null) item.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
        item.LogLUDTimeUTC = DateTime.UtcNow;
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, null, item);
    }

    public async Task<(bool ok, string? error)> DeleteInvoiceTempGroupAsync(string code)
    {
        var item = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == code.Trim());
        if (item == null) return (false, $"Không tìm thấy nhóm mẫu hóa đơn '{code}'.");
        db.InvoiceTempGroups.Remove(item);
        await db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<object> SyncInvoiceTempGroupsWithInventoryAsync(string actor)
    {
        var groups = await db.InvoiceTempGroups.Where(g => g.FlagActive).ToListAsync();
        var docs = await db.Docs.AsNoTracking().Include(d => d.Lines).ToListAsync();
        var moveCount = await db.InvMoveOrds.AsNoTracking().CountAsync();
        var retSupCount = await db.InvReturnSups.AsNoTracking().CountAsync();
        var tempPrintTypes = (await db.InvFTempPrints.AsNoTracking().Where(t => t.FlagActive).Select(t => t.TempPrintType).Distinct().ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var syncedResults = new List<object>();

        foreach (var g in groups)
        {
            var vatNum = g.VATType.Replace("%", "").Trim();
            decimal.TryParse(vatNum, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedVat);

            var linkedCount = g.TempPrintTypeRef switch
            {
                "PHIEU_CHUYEN" => moveCount,
                "TRA_NCC" => retSupCount,
                _ => docs.Count(d => d.Type == DocType.Out && (parsedVat == 0 || d.Lines.Any(l => Math.Abs(l.VatRate - parsedVat) < 0.01m) || d.Lines.Count > 0))
            };

            g.SyncedDocCount = linkedCount;
            g.SyncStatus = string.IsNullOrWhiteSpace(g.TempPrintTypeRef) || tempPrintTypes.Contains(g.TempPrintTypeRef)
                ? "SYNCED"
                : "NO_TEMPLATE_MATCH";
            g.LastSyncedAtUtc = now;
            g.LogLUDTimeUTC = now;
            g.LogLUBy = actor;

            syncedResults.Add(new
            {
                g.InvoiceTGroupCode,
                g.InvoiceTGroupName,
                g.VATType,
                g.TempPrintTypeRef,
                g.SyncedDocCount,
                g.SyncStatus,
                g.LastSyncedAtUtc
            });
        }

        await db.SaveChangesAsync();
        return new
        {
            ok = true,
            syncedGroups = syncedResults.Count,
            totalLinkedDocs = groups.Sum(x => x.SyncedDocCount),
            syncedAtUtc = now,
            items = syncedResults
        };
    }
}
