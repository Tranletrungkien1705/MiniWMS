using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using PdfSharpCore;

namespace MiniWMS.Services;

public sealed record TableExportRequest(
    string? Title,
    string? Subtitle,
    string? FileName,
    List<string>? Columns,
    List<Dictionary<string, object?>>? Rows);

/// <summary>
/// Dịch vụ xuất Excel (.xlsx qua ClosedXML) và PDF (.pdf qua PdfSharpCore thuần managed) cho toàn hệ thống MiniWMS.
/// </summary>
public sealed class WmsExportService(AppDbContext db, IWmsService wms, IWmsEnterpriseService? enterprise = null)
{
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly XLColor TealHeaderBg = XLColor.FromHtml("#0F766E");
    private static readonly XLColor ZebraBg = XLColor.FromHtml("#F8FAFC");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#CBD5E1");

    /// <summary>Xuất bất kỳ bảng dữ liệu nào ra tệp Excel .xlsx chuẩn định dạng.</summary>
    public byte[] ExportTableExcel(TableExportRequest req)
    {
        var rows = req.Rows ?? [];
        var cols = ResolveColumns(req.Columns, rows);
        var sheetName = SanitizeSheetName(string.IsNullOrWhiteSpace(req.Title) ? "DuLieu" : req.Title);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(sheetName);

        var dataRows = new List<object?[]>(rows.Count);
        foreach (var row in rows)
        {
            var line = new object?[cols.Count];
            for (var i = 0; i < cols.Count; i++)
            {
                line[i] = TryGetRowValue(row, cols[i]);
            }
            dataRows.Add(line);
        }

        WriteStyledTableSheet(ws, cols.Select(TranslateHeader).ToList(), dataRows);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Từ điển tiêu đề cột kho: key camelCase/PascalCase tiếng Anh → tiêu đề tiếng Việt chuẩn.</summary>
    private static readonly Dictionary<string, string> HeaderDict = new(StringComparer.OrdinalIgnoreCase)
    {
        ["productCode"] = "Mã hàng", ["code"] = "Mã hàng", ["sku"] = "Mã hàng", ["productCodeUser"] = "Mã hàng",
        ["productName"] = "Tên hàng", ["name"] = "Tên hàng",
        ["warehouse"] = "Kho", ["warehouseName"] = "Kho", ["warehouseCode"] = "Mã kho", ["invCode"] = "Mã kho",
        ["location"] = "Vị trí kệ", ["locationCode"] = "Vị trí kệ", ["binCode"] = "Vị trí kệ",
        ["lotNo"] = "Số lô", ["productLotNo"] = "Số lô", ["batchNo"] = "Số lô", ["serialNo"] = "Số serial",
        ["expiredDate"] = "Hạn sử dụng", ["expiryDate"] = "Hạn sử dụng", ["expDate"] = "Hạn sử dụng",
        ["productionDate"] = "Ngày sản xuất",
        ["uom"] = "ĐVT", ["unit"] = "ĐVT", ["unitCode"] = "ĐVT",
        ["qty"] = "Số lượng", ["quantity"] = "Số lượng",
        ["openingQty"] = "Tồn đầu kỳ", ["beginQty"] = "Tồn đầu kỳ", ["opening"] = "Tồn đầu kỳ",
        ["inQty"] = "Nhập trong kỳ", ["qtyIn"] = "Nhập trong kỳ", ["totalIn"] = "Nhập trong kỳ",
        ["outQty"] = "Xuất trong kỳ", ["qtyOut"] = "Xuất trong kỳ", ["totalOut"] = "Xuất trong kỳ",
        ["closingQty"] = "Tồn cuối kỳ", ["endQty"] = "Tồn cuối kỳ", ["closing"] = "Tồn cuối kỳ",
        ["minStock"] = "Định mức tối thiểu",
        ["costPrice"] = "Giá vốn", ["unitCost"] = "Giá vốn", ["unitPrice"] = "Đơn giá", ["price"] = "Đơn giá",
        ["value"] = "Thành tiền VND", ["amount"] = "Thành tiền VND", ["totalAmount"] = "Thành tiền VND", ["total"] = "Thành tiền VND",
        ["docCode"] = "Số chứng từ", ["docNo"] = "Số chứng từ", ["date"] = "Ngày", ["docDate"] = "Ngày chứng từ",
        ["type"] = "Loại", ["status"] = "Trạng thái", ["note"] = "Ghi chú", ["remark"] = "Ghi chú",
        ["partner"] = "Đối tác", ["partnerName"] = "Đối tác", ["customerName"] = "Khách hàng", ["supplierName"] = "Nhà cung cấp",
        ["category"] = "Nhóm hàng", ["productGroup"] = "Nhóm hàng",
        ["createdAt"] = "Ngày tạo", ["createdBy"] = "Người tạo", ["approvedAt"] = "Ngày duyệt", ["approvedBy"] = "Người duyệt",
    };

    private static string TranslateHeader(string key)
        => HeaderDict.TryGetValue(key.Trim(), out var vi) ? vi : key;

    /// <summary>Xuất bất kỳ bảng dữ liệu nào ra tệp PDF A4 tiếng Việt (tự động xoay ngang nếu > 6 cột).</summary>
    public byte[] ExportTablePdf(TableExportRequest req)
    {
        var rows = req.Rows ?? [];
        var cols = ResolveColumns(req.Columns, rows);
        var title = string.IsNullOrWhiteSpace(req.Title) ? "Báo cáo dữ liệu MiniWMS" : req.Title.Trim();
        var subtitle = string.IsNullOrWhiteSpace(req.Subtitle) ? $"Tổng số dòng: {rows.Count}" : req.Subtitle.Trim();
        var landscape = cols.Count > 6;

        using var pdf = new ManagedPdfWriter(
            topLabel: "HỆ THỐNG QUẢN LÝ KHO MINIWMS",
            title: title,
            subtitle: subtitle,
            metaRight: $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}\nSố cột: {cols.Count} · Số dòng: {rows.Count}",
            footerLeft: "MiniWMS · Báo cáo xuất hệ thống (PdfSharpCore)",
            landscape: landscape);

        var weights = Enumerable.Repeat(1.0, cols.Count).ToArray();
        var rightCols = cols.Select(c => rows.Any(r => IsNumericValue(TryGetRowValue(r, c)))).ToArray();
        var tableRows = rows.Select(r => (IReadOnlyList<string>)cols.Select(c => FormatCellText(TryGetRowValue(r, c))).ToList()).ToList();

        pdf.AddTable(cols.Select(TranslateHeader).ToList(), weights, tableRows, rightCols);
        return pdf.Finish();
    }

    /// <summary>Xuất Workbook tổng hợp đa sheet (Tồn kho, Nhập kho, Xuất kho, Điều chuyển, Kiểm kê).</summary>
    public async Task<byte[]> ExportInventoryWorkbookAsync()
    {
        var balances = await wms.BalancesAsync(null);
        var invIns = await db.Docs.AsNoTracking()
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.In)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        var invOuts = await db.Docs.AsNoTracking()
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.Out)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        var moveOrds = await db.InvMoveOrds.AsNoTracking()
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.Lines)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();
        var audits = await db.InvAudits.AsNoTracking()
            .Include(a => a.Warehouse)
            .Include(a => a.Lines)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        using var wb = new XLWorkbook();

        // 1. TonKhoHienTai
        var wsBal = wb.Worksheets.Add("TonKhoHienTai");
        WriteStyledTableSheet(wsBal,
            ["Kho", "Mã hàng", "Tên hàng hóa", "ĐVT", "Tồn kho", "Định mức min", "Giá vốn", "Giá trị tồn", "Cảnh báo"],
            balances.Select(b => new object?[]
            {
                b.Warehouse, b.ProductCode, b.ProductName, b.Uom,
                b.Qty, b.MinStock, b.CostPrice, b.Value,
                b.MinStock > 0 && b.Qty <= b.MinStock ? "Dưới định mức" : "Đạt"
            }).ToList(),
            [24, 16, 32, 10, 12, 14, 16, 18, 16]);

        // 2. PhieuNhapKho
        var wsIn = wb.Worksheets.Add("PhieuNhapKho");
        WriteStyledTableSheet(wsIn,
            ["Số phiếu nhập", "Loại nhập", "Kho nhập", "Mã NCC", "Nhà cung cấp", "Số hóa đơn", "Tổng SL", "Tổng tiền sau VAT", "Trạng thái", "Ngày tạo", "Ghi chú"],
            invIns.Select(d => new object?[]
            {
                d.Code, d.InvType ?? "", FormatWarehouse(d.ToWarehouse), d.CustomerCode ?? "",
                d.PartnerName ?? "", d.InvoiceNo ?? "", d.TotalQty,
                d.TotalValAfterDesc > 0 ? d.TotalValAfterDesc : d.TotalValue,
                d.SkycicStatus, d.CreatedAt.ToString("dd/MM/yyyy HH:mm"), d.Note ?? ""
            }).ToList(),
            [18, 14, 24, 14, 26, 14, 10, 18, 12, 18, 28]);

        // 3. PhieuXuatKho
        var wsOut = wb.Worksheets.Add("PhieuXuatKho");
        WriteStyledTableSheet(wsOut,
            ["Số phiếu xuất", "Loại xuất", "Kho xuất", "Mã KH", "Khách hàng", "Tham chiếu SO/RO", "Tổng SL", "Tổng tiền sau VAT", "Trạng thái", "Ngày tạo", "Ghi chú"],
            invOuts.Select(d => new object?[]
            {
                d.Code, d.InvType ?? "", FormatWarehouse(d.FromWarehouse), d.CustomerCode ?? "",
                d.PartnerName ?? "", d.RefNo ?? d.OrderNo ?? "", d.TotalQty,
                d.TotalValAfterVat > 0 ? d.TotalValAfterVat : d.TotalValue,
                d.SkycicStatus, d.CreatedAt.ToString("dd/MM/yyyy HH:mm"), d.Note ?? ""
            }).ToList(),
            [18, 14, 24, 14, 26, 18, 10, 18, 12, 18, 28]);

        // 4. DieuChuyenKho
        var wsMove = wb.Worksheets.Add("DieuChuyenKho");
        WriteStyledTableSheet(wsMove,
            ["Số lệnh chuyển", "Loại điều chuyển", "Từ kho", "Đến kho", "Tổng SL", "Giá trị chuyển", "Trạng thái", "Ngày tạo", "Ghi chú"],
            moveOrds.Select(m => new object?[]
            {
                m.Code, m.MoveOrdType, FormatWarehouse(m.FromWarehouse), FormatWarehouse(m.ToWarehouse),
                m.TotalQty, m.TotalValMove, m.Status.ToString().ToUpperInvariant(),
                m.CreatedAt.ToString("dd/MM/yyyy HH:mm"), m.Remark ?? ""
            }).ToList(),
            [18, 16, 24, 24, 12, 18, 12, 18, 28]);

        // 5. KiemKeKho
        var wsAudit = wb.Worksheets.Add("KiemKeKho");
        WriteStyledTableSheet(wsAudit,
            ["Số phiếu KK", "Kho kiểm kê", "Số dòng hàng", "Trạng thái", "Người tạo", "Ngày tạo", "Ghi chú"],
            audits.Select(a => new object?[]
            {
                a.Code, FormatWarehouse(a.Warehouse), a.Lines.Count,
                a.Status.ToString().ToUpperInvariant(), a.CreatedBy,
                a.CreatedAt.ToString("dd/MM/yyyy HH:mm"), a.Remark ?? ""
            }).ToList(),
            [18, 24, 14, 14, 18, 18, 30]);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Xuất báo cáo BI Tuổi tồn kho, Hạn dùng FEFO & Vòng quay hàng hóa (.xlsx).</summary>
    public async Task<byte[]> ExportBiAgingTurnoverExcelAsync(int? warehouseId = null, string? q = null)
    {
        var ent = enterprise ?? new WmsEnterpriseService(db, wms);
        var bi = await ent.GetAgingTurnoverBiAsync(warehouseId, q);
        using var wb = new XLWorkbook();

        var wsSummary = wb.Worksheets.Add("TongQuan_BI");
        WriteStyledTableSheet(wsSummary,
            ["Chỉ tiêu BI Kho", "Giá trị"],
            [
                ["Tổng số SKU có tồn", bi.TotalSkus],
                ["Tổng số lượng tồn", bi.TotalOnHandQty],
                ["Tổng giá trị tồn (VNĐ)", bi.TotalStockValue],
                ["Tổng giá vốn xuất 90 ngày (VNĐ)", bi.TotalCogs90d],
                ["Vòng quay hàng tồn bình quân (lần/năm)", bi.AvgTurnover],
                ["Số ngày tồn kho bình quân (DIO)", bi.AvgDioDays],
                ["SKU sắp hết hạn (<= 60 ngày)", bi.ExpiringSoonCount],
                ["SKU tồn chậm / Dead Stock (>= 60 ngày)", bi.DeadStockCount]
            ],
            [42, 22]);

        var wsDetail = wb.Worksheets.Add("TuoiTon_FEFO_VongQuay");
        WriteStyledTableSheet(wsDetail,
            ["Kho", "Mã hàng", "Tên hàng hóa", "ĐVT", "Nhóm ABC", "SL Tồn", "Giá vốn", "Giá trị tồn", "Ngày nhập cuối", "Tuổi tồn (ngày)", "Nhóm tuổi tồn", "HSD gần nhất", "Còn lại (ngày)", "Cảnh báo HSD", "Xuất 90 ngày", "Vòng quay/năm", "DIO (ngày)"],
            bi.Items.Select(x => new object?[]
            {
                x.Warehouse, x.ProductCode, x.ProductName, x.Uom, x.AbcClass,
                x.OnHandQty, x.UnitCost, x.StockValue,
                x.LastInboundDate?.ToString("dd/MM/yyyy") ?? "—",
                x.StockAgeDays, x.AgingBucket,
                x.NearestExpiryDate?.ToString("dd/MM/yyyy") ?? "—",
                x.DaysToExpiry?.ToString() ?? "—",
                x.ExpiryBucket, x.OutboundQty90d, x.AnnualTurnover, x.DioDays
            }).ToList(),
            [20, 14, 28, 10, 10, 12, 14, 16, 14, 14, 14, 14, 14, 14, 14, 14, 12]);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Xuất báo cáo BI Tuổi tồn kho, Hạn dùng FEFO & Vòng quay hàng hóa (.pdf A4 ngang).</summary>
    public async Task<byte[]> ExportBiAgingTurnoverPdfAsync(int? warehouseId = null, string? q = null)
    {
        var ent = enterprise ?? new WmsEnterpriseService(db, wms);
        var bi = await ent.GetAgingTurnoverBiAsync(warehouseId, q);
        var rows = bi.Items.Take(250).ToList();

        using var pdf = new ManagedPdfWriter(
            topLabel: "HỆ THỐNG QUẢN LÝ KHO MINIWMS · PHÂN TÍCH BI",
            title: "BÁO CÁO TUỔI TỒN KHO, HẠN DÙNG FEFO & VÒNG QUAY HÀNG HÓA",
            subtitle: $"Tổng giá trị tồn: {FormatMoneyNumber(bi.TotalStockValue)} đ · Vòng quay TB: {bi.AvgTurnover:0.##}x · DIO: {bi.AvgDioDays:0.#} ngày · Sắp hết hạn: {bi.ExpiringSoonCount} · Tồn chậm: {bi.DeadStockCount}",
            metaRight: $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}\nSố SKU phân tích: {rows.Count}",
            footerLeft: "MiniWMS Enterprise · Báo cáo Tuổi tồn & Vòng quay Hàng hóa (PdfSharpCore)",
            landscape: true);

        pdf.AddTable(
            ["Kho", "Mã hàng", "Tên hàng", "ABC", "Tồn", "Giá trị tồn", "Tuổi tồn", "Hạn FEFO", "Xuất 90N", "Vòng quay"],
            [1.4, 1.0, 2.0, 0.5, 0.7, 1.1, 0.9, 0.9, 0.8, 0.8],
            rows.Select(r => (IReadOnlyList<string>)
            [
                r.Warehouse, r.ProductCode, r.ProductName, r.AbcClass,
                r.OnHandQty.ToString("#,##0", ViCulture), FormatMoneyNumber(r.StockValue),
                r.AgingBucket, r.ExpiryBucket, r.OutboundQty90d.ToString("#,##0", ViCulture), $"{r.AnnualTurnover:0.##}x"
            ]).ToList(),
            [false, false, false, false, true, true, false, false, true, true],
            rows.Select(r => r.ExpiryBucket is "Đã hết hạn" or "<=30 ngày").ToList(),
            emptyText: "Chưa có dữ liệu tồn kho.");

        return pdf.Finish();
    }

    /// <summary>Xuất báo cáo tổng hợp tồn kho toàn hệ thống dạng PDF A4 ngang.</summary>
    public async Task<byte[]> ExportInventorySummaryPdfAsync()
    {
        var balances = await wms.BalancesAsync(null);
        var invInCount = await db.Docs.AsNoTracking().CountAsync(d => d.Type == DocType.In);
        var invOutCount = await db.Docs.AsNoTracking().CountAsync(d => d.Type == DocType.Out);
        var moveOrdCount = await db.InvMoveOrds.AsNoTracking().CountAsync();
        var auditCount = await db.InvAudits.AsNoTracking().CountAsync();

        var totalQty = balances.Sum(b => b.Qty);
        var totalValue = balances.Sum(b => b.Value);
        var lowCount = balances.Count(b => b.MinStock > 0 && b.Qty <= b.MinStock);
        var warehouseCount = balances.Select(b => b.Warehouse).Where(w => !string.IsNullOrWhiteSpace(w)).Distinct().Count();

        using var pdf = new ManagedPdfWriter(
            topLabel: "HỆ THỐNG QUẢN LÝ KHO MINIWMS",
            title: "BÁO CÁO TỔNG HỢP TỒN KHO & VẬN HÀNH",
            subtitle: $"Kho hoạt động: {warehouseCount} · Mặt hàng tồn: {balances.Count} · Cảnh báo dưới định mức: {lowCount}",
            metaRight: $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}\nTổng SL: {totalQty.ToString("#,##0", ViCulture)} · Giá trị: {FormatMoneyNumber(totalValue)} đ\nNhập: {invInCount} · Xuất: {invOutCount} · Chuyển: {moveOrdCount} · Kiểm kê: {auditCount}",
            footerLeft: "MiniWMS · Báo cáo Tổng hợp Tồn kho (PdfSharpCore)",
            landscape: true);

        pdf.AddTable(
            ["Kho", "Mã hàng", "Tên hàng hóa", "ĐVT", "Tồn kho", "ĐM Min", "Giá vốn", "Giá trị tồn", "Trạng thái"],
            [1.6, 1.2, 2.2, 0.7, 0.9, 0.9, 1.1, 1.2, 1.0],
            balances.Select(b => (IReadOnlyList<string>)
            [
                b.Warehouse ?? "—", b.ProductCode ?? "—", b.ProductName ?? "—", b.Uom ?? "—",
                b.Qty.ToString("#,##0", ViCulture), b.MinStock.ToString("#,##0", ViCulture),
                FormatMoneyNumber(b.CostPrice), FormatMoneyNumber(b.Value),
                (b.MinStock > 0 && b.Qty <= b.MinStock) ? "Dưới định mức" : "Đạt"
            ]).ToList(),
            [false, false, false, false, true, true, true, true, false],
            balances.Select(b => b.MinStock > 0 && b.Qty <= b.MinStock).ToList(),
            emptyText: "Không có dữ liệu tồn kho.");

        return pdf.Finish();
    }

    /// <summary>Xuất Phiếu Nhập Kho (Mẫu 01-VT theo TT133/200) dạng PDF A4 chuẩn.</summary>
    public async Task<byte[]?> ExportInvInSlipPdfAsync(int id)
    {
        var doc = await db.Docs.AsNoTracking()
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.In);
        if (doc == null) return null;

        return RenderVoucherSlipPdf(
            isImport: true,
            formCode: "Mẫu số: 01 - VT",
            formTitle: "PHIẾU NHẬP KHO",
            docNo: doc.Code,
            docDate: doc.Date == default ? doc.CreatedAt : doc.Date,
            status: doc.SkycicStatus,
            warehouseText: FormatWarehouse(doc.ToWarehouse),
            warehouseAddress: doc.ToWarehouse?.Address,
            voucherType: doc.InvType ?? "NHAP_MUA",
            partnerCode: doc.CustomerCode,
            partnerName: doc.PartnerName,
            personName: doc.UserDeliver,
            refInfo: string.IsNullOrWhiteSpace(doc.InvoiceNo) ? doc.RefNo : $"HĐ {doc.InvoiceNo}" + (string.IsNullOrWhiteSpace(doc.InvoiceSign) ? "" : $" ({doc.InvoiceSign})"),
            note: doc.Note,
            lines: doc.Lines.Select((l, i) => new SlipLineItem(
                i + 1,
                l.Product?.Code ?? $"SP-{l.ProductId}",
                l.Product?.Name ?? "",
                string.IsNullOrWhiteSpace(l.UnitCode) ? (l.Product?.Uom ?? "cái") : l.UnitCode!,
                l.Quantity,
                l.UnitPrice,
                l.VatRate,
                l.ValAfterDesc > 0 ? l.ValAfterDesc : (l.Quantity * l.UnitPrice * (1 + l.VatRate / 100m))
            )).ToList(),
            totalBeforeVat: doc.TotalValBeforeVat > 0 ? doc.TotalValBeforeVat : doc.Lines.Sum(l => l.Quantity * l.UnitPrice),
            totalVat: doc.TotalValVat > 0 ? doc.TotalValVat : doc.Lines.Sum(l => l.ValVat),
            grandTotal: doc.TotalValAfterDesc > 0 ? doc.TotalValAfterDesc : doc.Lines.Sum(l => l.ValAfterDesc > 0 ? l.ValAfterDesc : l.Quantity * l.UnitPrice));
    }

    /// <summary>Xuất Phiếu Xuất Kho (Mẫu 02-VT theo TT133/200) dạng PDF A4 chuẩn.</summary>
    public async Task<byte[]?> ExportInvOutSlipPdfAsync(int id)
    {
        var doc = await db.Docs.AsNoTracking()
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.Out);
        if (doc == null) return null;

        return RenderVoucherSlipPdf(
            isImport: false,
            formCode: "Mẫu số: 02 - VT",
            formTitle: "PHIẾU XUẤT KHO",
            docNo: doc.Code,
            docDate: doc.Date == default ? doc.CreatedAt : doc.Date,
            status: doc.SkycicStatus,
            warehouseText: FormatWarehouse(doc.FromWarehouse),
            warehouseAddress: doc.FromWarehouse?.Address,
            voucherType: doc.InvType ?? "XUAT_BAN",
            partnerCode: doc.CustomerCode,
            partnerName: doc.PartnerName,
            personName: doc.UserDeliver,
            refInfo: doc.RefNo ?? doc.OrderNo ?? doc.InvoiceNo,
            note: doc.Note,
            lines: doc.Lines.Select((l, i) => new SlipLineItem(
                i + 1,
                l.Product?.Code ?? $"SP-{l.ProductId}",
                l.Product?.Name ?? "",
                string.IsNullOrWhiteSpace(l.UnitCode) ? (l.Product?.Uom ?? "cái") : l.UnitCode!,
                l.Quantity,
                l.UnitPrice,
                l.VatRate,
                l.ValAfterVat > 0 ? l.ValAfterVat : (l.Quantity * l.UnitPrice * (1 + l.VatRate / 100m))
            )).ToList(),
            totalBeforeVat: doc.TotalValBeforeVat > 0 ? doc.TotalValBeforeVat : doc.Lines.Sum(l => l.Quantity * l.UnitPrice),
            totalVat: doc.TotalValVat > 0 ? doc.TotalValVat : doc.Lines.Sum(l => l.ValVat),
            grandTotal: doc.TotalValAfterVat > 0 ? doc.TotalValAfterVat : doc.Lines.Sum(l => l.ValAfterVat > 0 ? l.ValAfterVat : l.Quantity * l.UnitPrice));
    }

    private sealed record SlipLineItem(
        int Index,
        string Code,
        string Name,
        string Unit,
        int Qty,
        decimal UnitPrice,
        decimal VatRate,
        decimal LineTotal);

    private static byte[] RenderVoucherSlipPdf(
        bool isImport,
        string formCode,
        string formTitle,
        string docNo,
        DateTime docDate,
        string status,
        string warehouseText,
        string? warehouseAddress,
        string voucherType,
        string? partnerCode,
        string? partnerName,
        string? personName,
        string? refInfo,
        string? note,
        List<SlipLineItem> lines,
        decimal totalBeforeVat,
        decimal totalVat,
        decimal grandTotal)
    {
        var totalQty = lines.Sum(l => l.Qty);
        var statusVi = status switch
        {
            "APPROVE" or "POSTED" => "Đã duyệt & Ghi sổ",
            "CANCEL" => "Đã hủy",
            _ => "Chờ duyệt"
        };

        using var pdf = new ManagedPdfWriter(
            topLabel: "ĐƠN VỊ: HỆ THỐNG QUẢN LÝ KHO MINIWMS",
            title: formTitle,
            subtitle: $"Số phiếu: {docNo} · Trạng thái: {statusVi}",
            metaRight: formCode,
            footerLeft: $"MiniWMS · In lúc {DateTime.Now:dd/MM/yyyy HH:mm}",
            landscape: false,
            margin: 28,
            drawStandardHeader: false);

        pdf.DrawVoucherBanner(
            companyHeader: "ĐƠN VỊ: HỆ THỐNG QUẢN LÝ KHO MINIWMS",
            warehouseLine: $"Kho {(isImport ? "nhập" : "xuất")}: {warehouseText}",
            addressLine: string.IsNullOrWhiteSpace(warehouseAddress) ? null : $"Địa chỉ: {warehouseAddress}",
            formCode: formCode,
            formTitle: formTitle,
            dateText: $"Ngày {docDate:dd} tháng {docDate:MM} năm {docDate:yyyy}",
            docLine: $"Số phiếu: {docNo}   ·   Trạng thái: {statusVi}");

        pdf.AddInfoBox(
        [
            $"{(isImport ? "Nhà cung cấp" : "Khách hàng / Đơn vị nhận")}: {FormatPartner(partnerCode, partnerName)}   |   {(isImport ? "Loại nhập" : "Loại xuất")}: {voucherType}",
            $"{(isImport ? "Người giao hàng" : "Người nhận hàng")}: {(string.IsNullOrWhiteSpace(personName) ? "—" : personName)}   |   {(isImport ? "Số hóa đơn / Tham chiếu" : "Tham chiếu SO/RO")}: {(string.IsNullOrWhiteSpace(refInfo) ? "—" : refInfo)}",
            $"Diễn giải / Ghi chú: {(string.IsNullOrWhiteSpace(note) ? "—" : note)}"
        ]);

        pdf.AddTable(
            ["STT", "Mã hàng", "Tên hàng hóa", "ĐVT", "SL", "Đơn giá", "VAT%", "Thành tiền"],
            [0.45, 1.3, 2.7, 0.7, 0.8, 1.15, 0.65, 1.35],
            lines.Select(l => (IReadOnlyList<string>)
            [
                l.Index.ToString(), l.Code, l.Name, l.Unit,
                FormatMoneyNumber(l.Qty), FormatMoneyNumber(l.UnitPrice),
                $"{l.VatRate:0.##}%", FormatMoneyNumber(l.LineTotal)
            ]).ToList(),
            [false, false, false, false, true, true, true, true],
            totalRow: ["", "", "CỘNG", "", FormatMoneyNumber(totalQty), "", "Tổng cộng:", $"{FormatMoneyNumber(grandTotal)} đ"]);

        pdf.AddCenteredSummaryLine($"Tiền hàng trước thuế: {FormatMoneyNumber(totalBeforeVat)} đ   ·   Thuế VAT: {FormatMoneyNumber(totalVat)} đ");
        pdf.AddCenteredSummaryLine($"Tổng số tiền thanh toán: {FormatMoneyNumber(grandTotal)} đồng", bold: true, accent: true);
        pdf.AddFourSignatures("Người lập phiếu", isImport ? "Người giao hàng" : "Người nhận hàng", "Thủ kho", "Kế toán trưởng");

        return pdf.Finish();
    }

    private static void WriteStyledTableSheet(
        IXLWorksheet ws,
        IReadOnlyList<string> headers,
        IReadOnlyList<object?[]> rows,
        IReadOnlyList<double>? explicitWidths = null)
    {
        var maxLens = new int[headers.Count];
        for (var c = 0; c < headers.Count; c++)
        {
            maxLens[c] = headers[c].Length;
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Fill.BackgroundColor = TealHeaderBg;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = TealHeaderBg;
        }
        ws.Row(1).Height = 24;
        ws.SheetView.FreezeRows(1);

        for (var r = 0; r < rows.Count; r++)
        {
            var rowIdx = r + 2;
            var rowData = rows[r];
            var bg = r % 2 == 1 ? ZebraBg : XLColor.White;

            for (var c = 0; c < headers.Count; c++)
            {
                var raw = c < rowData.Length ? rowData[c] : null;
                var cell = ws.Cell(rowIdx, c + 1);
                SetCellValue(cell, raw);
                cell.Style.Fill.BackgroundColor = bg;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = BorderColor;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                var len = FormatCellText(raw).Length;
                if (len > maxLens[c]) maxLens[c] = len;
            }
        }

        // Luôn đặt độ rộng cột tường minh để tương thích tốt trên Linux không cần GDI+ autofit
        for (var c = 0; c < headers.Count; c++)
        {
            var w = explicitWidths != null && c < explicitWidths.Count
                ? explicitWidths[c]
                : Math.Clamp(maxLens[c] + 4, 12, 44);
            ws.Column(c + 1).Width = w;
        }
    }

    private static void SetCellValue(IXLCell cell, object? raw)
    {
        if (raw is null)
        {
            cell.Value = "";
            return;
        }

        if (raw is JsonElement je)
        {
            switch (je.ValueKind)
            {
                case JsonValueKind.Null or JsonValueKind.Undefined:
                    cell.Value = "";
                    return;
                case JsonValueKind.Number:
                    if (je.TryGetInt64(out var l))
                    {
                        cell.Value = l;
                        cell.Style.NumberFormat.Format = "#,##0";
                        return;
                    }
                    if (je.TryGetDecimal(out var d))
                    {
                        cell.Value = d;
                        cell.Style.NumberFormat.Format = "#,##0.##";
                        return;
                    }
                    cell.Value = je.GetDouble();
                    cell.Style.NumberFormat.Format = "#,##0.##";
                    return;
                case JsonValueKind.True:
                    cell.Value = "Có";
                    return;
                case JsonValueKind.False:
                    cell.Value = "Không";
                    return;
                default:
                    cell.Value = je.ToString();
                    return;
            }
        }

        switch (raw)
        {
            case int iv:
                cell.Value = iv;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case long lv:
                cell.Value = lv;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case decimal dv:
                cell.Value = dv;
                cell.Style.NumberFormat.Format = "#,##0.##";
                break;
            case double dbv:
                cell.Value = dbv;
                cell.Style.NumberFormat.Format = "#,##0.##";
                break;
            case float fv:
                cell.Value = (double)fv;
                cell.Style.NumberFormat.Format = "#,##0.##";
                break;
            case bool bv:
                cell.Value = bv ? "Có" : "Không";
                break;
            case DateTime dt:
                cell.Value = dt.ToString("dd/MM/yyyy HH:mm");
                break;
            default:
                cell.Value = raw.ToString() ?? "";
                break;
        }
    }

    private static List<string> ResolveColumns(List<string>? requested, List<Dictionary<string, object?>> rows)
    {
        if (requested is { Count: > 0 })
            return requested.Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        if (rows.Count > 0)
            return rows[0].Keys.ToList();
        return ["Dữ liệu"];
    }

    private static object? TryGetRowValue(Dictionary<string, object?> row, string key)
    {
        if (row == null) return null;
        if (row.TryGetValue(key, out var v)) return v;
        foreach (var kv in row)
        {
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        }
        return null;
    }

    private static bool IsNumericValue(object? raw)
    {
        if (raw is JsonElement je) return je.ValueKind == JsonValueKind.Number;
        return raw is int or long or decimal or double or float;
    }

    private static string FormatCellText(object? raw)
    {
        if (raw is null) return "";
        if (raw is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => "",
                JsonValueKind.Number when je.TryGetDecimal(out var d) => FormatMoneyNumber(d),
                JsonValueKind.True => "Có",
                JsonValueKind.False => "Không",
                _ => je.ToString()
            };
        }
        return raw switch
        {
            int i => i.ToString("#,##0", ViCulture),
            long l => l.ToString("#,##0", ViCulture),
            decimal d => FormatMoneyNumber(d),
            double db => FormatMoneyNumber((decimal)db),
            bool b => b ? "Có" : "Không",
            DateTime dt => dt.ToString("dd/MM/yyyy HH:mm"),
            _ => raw.ToString() ?? ""
        };
    }

    private static string FormatMoneyNumber(decimal val)
        => val == Math.Truncate(val)
            ? val.ToString("#,##0", ViCulture)
            : val.ToString("#,##0.##", ViCulture);

    private static string FormatWarehouse(Warehouse? wh)
        => wh == null ? "—" : string.IsNullOrWhiteSpace(wh.Name) ? wh.Code : $"{wh.Code} · {wh.Name}";

    private static string FormatPartner(string? code, string? name)
    {
        if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(name)) return "—";
        if (string.IsNullOrWhiteSpace(code)) return name!;
        if (string.IsNullOrWhiteSpace(name) || string.Equals(code, name, StringComparison.OrdinalIgnoreCase)) return code;
        return $"{code} · {name}";
    }

    private static string SanitizeSheetName(string name)
    {
        var cleaned = Regex.Replace(name, @"[\\/:*?\[\]]", " ").Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "DuLieu";
        return cleaned.Length > 31 ? cleaned[..31].Trim() : cleaned;
    }
}
