using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using PdfSharpCore;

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
            SolutionCode = string.IsNullOrWhiteSpace(req.SolutionCode) ? "SKYCIC.WMS" : req.SolutionCode.Trim().ToUpperInvariant(),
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
