using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniWMS.Services;

public sealed record TableExportRequest(
    string? Title,
    string? Subtitle,
    string? FileName,
    List<string>? Columns,
    List<Dictionary<string, object?>>? Rows);

/// <summary>
/// Dịch vụ xuất Excel (.xlsx qua ClosedXML) và PDF (.pdf qua QuestPDF) cho toàn hệ thống MiniWMS.
/// </summary>
public sealed class WmsExportService(AppDbContext db, IWmsService wms, IWmsEnterpriseService? enterprise = null)
{
    private static readonly string PdfFont = OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial";
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly XLColor TealHeaderBg = XLColor.FromHtml("#0F766E");
    private static readonly XLColor ZebraBg = XLColor.FromHtml("#F8FAFC");
    private static readonly XLColor BorderColor = XLColor.FromHtml("#CBD5E1");
    private const string PdfTeal = "#0F766E";
    private const string PdfTealSoft = "#F0FDFA";
    private const string PdfSlate = "#475569";
    private const string PdfBorder = "#CBD5E1";

    static WmsExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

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

        WriteStyledTableSheet(ws, cols, dataRows);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Xuất bất kỳ bảng dữ liệu nào ra tệp PDF A4 tiếng Việt (tự động xoay ngang nếu > 6 cột).</summary>
    public byte[] ExportTablePdf(TableExportRequest req)
    {
        var rows = req.Rows ?? [];
        var cols = ResolveColumns(req.Columns, rows);
        var title = string.IsNullOrWhiteSpace(req.Title) ? "Báo cáo dữ liệu MiniWMS" : req.Title.Trim();
        var subtitle = string.IsNullOrWhiteSpace(req.Subtitle) ? $"Tổng số dòng: {rows.Count}" : req.Subtitle.Trim();
        var pageSize = cols.Count > 6 ? PageSizes.A4.Landscape() : PageSizes.A4;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Column(left =>
                        {
                            left.Item().Text("HỆ THỐNG QUẢN LÝ KHO MINIWMS")
                                .FontSize(8).Bold().FontColor(PdfTeal);
                            left.Item().PaddingTop(2).Text(title)
                                .FontSize(14).Bold().FontColor("#0F172A");
                            left.Item().PaddingTop(2).Text(subtitle)
                                .FontSize(8.5f).FontColor(PdfSlate);
                        });
                        r.ConstantItem(150).AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")
                                .FontSize(8).FontColor(PdfSlate);
                            right.Item().AlignRight().Text($"Số cột: {cols.Count} · Số dòng: {rows.Count}")
                                .FontSize(8).FontColor(PdfSlate);
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(PdfTeal);
                    col.Item().PaddingBottom(8);
                });

                page.Content().Element(content =>
                {
                    if (rows.Count == 0)
                    {
                        content.PaddingTop(20).AlignCenter().Text("Không có dữ liệu để hiển thị.")
                            .FontSize(10).Italic().FontColor(PdfSlate);
                        return;
                    }

                    content.Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            for (var i = 0; i < cols.Count; i++)
                                c.RelativeColumn();
                        });

                        table.Header(h =>
                        {
                            foreach (var colName in cols)
                            {
                                h.Cell().Background(PdfTeal).Border(0.5f).BorderColor(PdfTeal)
                                    .PaddingVertical(5).PaddingHorizontal(4)
                                    .Text(colName).Bold().FontSize(8).FontColor("#FFFFFF");
                            }
                        });

                        for (var rIdx = 0; rIdx < rows.Count; rIdx++)
                        {
                            var row = rows[rIdx];
                            var bg = rIdx % 2 == 1 ? "#F8FAFC" : "#FFFFFF";
                            for (var cIdx = 0; cIdx < cols.Count; cIdx++)
                            {
                                var raw = TryGetRowValue(row, cols[cIdx]);
                                var formatted = FormatCellText(raw);
                                var cell = table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder)
                                    .PaddingVertical(4).PaddingHorizontal(4);

                                if (IsNumericValue(raw))
                                    cell.AlignRight().Text(formatted).FontSize(8);
                                else
                                    cell.Text(formatted).FontSize(8);
                            }
                        }
                    });
                });

                page.Footer().PaddingTop(6).Row(r =>
                {
                    r.RelativeItem().Text("MiniWMS · Báo cáo xuất hệ thống").FontSize(7.5f).FontColor(PdfSlate);
                    r.RelativeItem().AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(7.5f).FontColor(PdfSlate);
                        x.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(PdfSlate);
                        x.Span(" / ").FontSize(7.5f).FontColor(PdfSlate);
                        x.TotalPages().FontSize(7.5f).Bold().FontColor(PdfSlate);
                    });
                });
            });
        });

        return doc.GeneratePdf();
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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(20);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Column(left =>
                        {
                            left.Item().Text("HỆ THỐNG QUẢN LÝ KHO MINIWMS · PHÂN TÍCH BI").FontSize(8).Bold().FontColor(PdfTeal);
                            left.Item().PaddingTop(2).Text("BÁO CÁO TUỔI TỒN KHO, HẠN DÙNG FEFO & VÒNG QUAY HÀNG HÓA").FontSize(13).Bold();
                            left.Item().PaddingTop(2).Text($"Tổng giá trị tồn: {FormatMoneyNumber(bi.TotalStockValue)} đ · Vòng quay TB: {bi.AvgTurnover:0.##}x · DIO: {bi.AvgDioDays:0.#} ngày · Sắp hết hạn: {bi.ExpiringSoonCount} · Tồn chậm: {bi.DeadStockCount}")
                                .FontSize(8f).FontColor(PdfSlate);
                        });
                        r.ConstantItem(150).AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor(PdfSlate);
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1.5f).LineColor(PdfTeal);
                    col.Item().PaddingBottom(6);
                });

                page.Content().Element(content =>
                {
                    if (rows.Count == 0)
                    {
                        content.PaddingTop(20).AlignCenter().Text("Chưa có dữ liệu tồn kho.").FontSize(10).Italic().FontColor(PdfSlate);
                        return;
                    }
                    content.Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(1.4f); // Kho
                            c.RelativeColumn(1.0f); // Mã
                            c.RelativeColumn(2.0f); // Tên
                            c.RelativeColumn(0.5f); // ABC
                            c.RelativeColumn(0.7f); // SL
                            c.RelativeColumn(1.1f); // Giá trị
                            c.RelativeColumn(0.9f); // Nhóm tuổi
                            c.RelativeColumn(0.9f); // HSD
                            c.RelativeColumn(0.8f); // Xuất 90d
                            c.RelativeColumn(0.8f); // Vòng quay
                        });
                        var headers = new[] { "Kho", "Mã hàng", "Tên hàng", "ABC", "Tồn", "Giá trị tồn", "Tuổi tồn", "Hạn FEFO", "Xuất 90N", "Vòng quay" };
                        table.Header(h =>
                        {
                            foreach (var colName in headers)
                                h.Cell().Background(PdfTeal).Border(0.5f).BorderColor(PdfTeal).Padding(4).Text(colName).Bold().FontSize(7.5f).FontColor("#FFFFFF");
                        });

                        for (var i = 0; i < rows.Count; i++)
                        {
                            var r = rows[i];
                            var warn = r.ExpiryBucket is "Đã hết hạn" or "<=30 ngày";
                            var bg = warn ? "#FEF2F2" : (i % 2 == 1 ? "#F8FAFC" : "#FFFFFF");
                            IContainer Cell(IContainer x) => x.Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(3.5f).PaddingHorizontal(4);

                            Cell(table.Cell()).Text(r.Warehouse).FontSize(7.5f);
                            Cell(table.Cell()).Text(r.ProductCode).Bold().FontSize(7.5f);
                            Cell(table.Cell()).Text(r.ProductName).FontSize(7.5f);
                            Cell(table.Cell()).AlignCenter().Text(r.AbcClass).Bold().FontSize(7.5f);
                            Cell(table.Cell()).AlignRight().Text(r.OnHandQty.ToString("#,##0", ViCulture)).FontSize(7.5f);
                            Cell(table.Cell()).AlignRight().Text(FormatMoneyNumber(r.StockValue)).FontSize(7.5f);
                            Cell(table.Cell()).AlignCenter().Text(r.AgingBucket).FontSize(7.5f);
                            Cell(table.Cell()).AlignCenter().Text(r.ExpiryBucket).FontSize(7.5f).FontColor(warn ? "#B91C1C" : "#334155");
                            Cell(table.Cell()).AlignRight().Text(r.OutboundQty90d.ToString("#,##0", ViCulture)).FontSize(7.5f);
                            Cell(table.Cell()).AlignRight().Text($"{r.AnnualTurnover:0.##}x").Bold().FontSize(7.5f);
                        }
                    });
                });

                page.Footer().PaddingTop(6).Row(r =>
                {
                    r.RelativeItem().Text("MiniWMS Enterprise · Báo cáo Tuổi tồn & Vòng quay Hàng hóa").FontSize(7.5f).FontColor(PdfSlate);
                    r.RelativeItem().AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(7.5f).FontColor(PdfSlate);
                        x.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(PdfSlate);
                        x.Span(" / ").FontSize(7.5f).FontColor(PdfSlate);
                        x.TotalPages().FontSize(7.5f).Bold().FontColor(PdfSlate);
                    });
                });
            });
        });
        return doc.GeneratePdf();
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

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Column(left =>
                        {
                            left.Item().Text("HỆ THỐNG QUẢN LÝ KHO MINIWMS")
                                .FontSize(8).Bold().FontColor(PdfTeal);
                            left.Item().PaddingTop(2).Text("BÁO CÁO TỔNG HỢP TỒN KHO & VẬN HÀNH")
                                .FontSize(14).Bold().FontColor("#0F172A");
                            left.Item().PaddingTop(2).Text($"Kho hoạt động: {warehouseCount} · Mặt hàng tồn: {balances.Count} · Cảnh báo dưới định mức: {lowCount}")
                                .FontSize(8.5f).FontColor(PdfSlate);
                        });
                        r.ConstantItem(220).AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}")
                                .FontSize(8).FontColor(PdfSlate);
                            right.Item().AlignRight().Text($"Tổng SL: {totalQty.ToString("#,##0", ViCulture)} · Giá trị: {FormatMoneyNumber(totalValue)} đ")
                                .FontSize(8).Bold().FontColor(PdfTeal);
                            right.Item().AlignRight().Text($"Nhập: {invInCount} · Xuất: {invOutCount} · Chuyển: {moveOrdCount} · Kiểm kê: {auditCount}")
                                .FontSize(7.5f).FontColor(PdfSlate);
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(PdfTeal);
                    col.Item().PaddingBottom(8);
                });

                page.Content().Element(content =>
                {
                    if (balances.Count == 0)
                    {
                        content.PaddingTop(20).AlignCenter().Text("Không có dữ liệu tồn kho.")
                            .FontSize(10).Italic().FontColor(PdfSlate);
                        return;
                    }

                    content.Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(1.6f);
                            c.RelativeColumn(1.2f);
                            c.RelativeColumn(2.2f);
                            c.RelativeColumn(0.7f);
                            c.RelativeColumn(0.9f);
                            c.RelativeColumn(0.9f);
                            c.RelativeColumn(1.1f);
                            c.RelativeColumn(1.2f);
                            c.RelativeColumn(1.0f);
                        });

                        var headers = new[] { "Kho", "Mã hàng", "Tên hàng hóa", "ĐVT", "Tồn kho", "ĐM Min", "Giá vốn", "Giá trị tồn", "Trạng thái" };
                        table.Header(h =>
                        {
                            foreach (var colName in headers)
                            {
                                h.Cell().Background(PdfTeal).Border(0.5f).BorderColor(PdfTeal)
                                    .PaddingVertical(5).PaddingHorizontal(4)
                                    .Text(colName).Bold().FontSize(8).FontColor("#FFFFFF");
                            }
                        });

                        for (var i = 0; i < balances.Count; i++)
                        {
                            var b = balances[i];
                            var isLow = b.MinStock > 0 && b.Qty <= b.MinStock;
                            var bg = isLow ? "#FEF2F2" : (i % 2 == 1 ? "#F8FAFC" : "#FFFFFF");

                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).Text(b.Warehouse ?? "—").FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).Text(b.ProductCode ?? "—").Bold().FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).Text(b.ProductName ?? "—").FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(b.Uom ?? "—").FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).AlignRight().Text(b.Qty.ToString("#,##0", ViCulture)).Bold().FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).AlignRight().Text(b.MinStock.ToString("#,##0", ViCulture)).FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).AlignRight().Text(FormatMoneyNumber(b.CostPrice)).FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).AlignRight().Text(FormatMoneyNumber(b.Value)).FontSize(8);
                            table.Cell().Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(isLow ? "Dưới định mức" : "Đạt").FontSize(8).FontColor(isLow ? "#B91C1C" : "#047857");
                        }
                    });
                });

                page.Footer().PaddingTop(6).Row(r =>
                {
                    r.RelativeItem().Text("MiniWMS · Báo cáo Tổng hợp Tồn kho").FontSize(7.5f).FontColor(PdfSlate);
                    r.RelativeItem().AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(7.5f).FontColor(PdfSlate);
                        x.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(PdfSlate);
                        x.Span(" / ").FontSize(7.5f).FontColor(PdfSlate);
                        x.TotalPages().FontSize(7.5f).Bold().FontColor(PdfSlate);
                    });
                });
            });
        });

        return doc.GeneratePdf();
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

        var pdfDoc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(9.5f).FontColor("#0F172A"));

                page.Content().Column(col =>
                {
                    // Header: Thông tư 133/200
                    col.Item().Row(r =>
                    {
                        r.RelativeItem(3).Column(left =>
                        {
                            left.Item().Text("ĐƠN VỊ: HỆ THỐNG QUẢN LÝ KHO MINIWMS")
                                .Bold().FontSize(9.5f).FontColor(PdfTeal);
                            left.Item().Text($"Kho {(isImport ? "nhập" : "xuất")}: {warehouseText}")
                                .FontSize(8.5f).FontColor("#334155");
                            if (!string.IsNullOrWhiteSpace(warehouseAddress))
                                left.Item().Text($"Địa chỉ: {warehouseAddress}").FontSize(8).FontColor(PdfSlate);
                        });
                        r.RelativeItem(2).AlignRight().Column(right =>
                        {
                            right.Item().AlignCenter().Text(formCode).Bold().FontSize(9.5f);
                            right.Item().AlignCenter().Text("(Ban hành theo Thông tư 133/2016/TT-BTC").FontSize(7.5f).Italic().FontColor(PdfSlate);
                            right.Item().AlignCenter().Text("và Thông tư 200/2014/TT-BTC)").FontSize(7.5f).Italic().FontColor(PdfSlate);
                        });
                    });

                    col.Item().PaddingTop(10).AlignCenter().Text(formTitle).Bold().FontSize(16).FontColor(PdfTeal);
                    col.Item().AlignCenter().Text($"Ngày {docDate:dd} tháng {docDate:MM} năm {docDate:yyyy}").Italic().FontSize(9.5f);
                    col.Item().PaddingTop(2).AlignCenter().Text($"Số phiếu: {docNo}   ·   Trạng thái: {statusVi}").Bold().FontSize(9.5f);

                    // Info block
                    col.Item().PaddingTop(10).Background(PdfTealSoft).Border(0.75f).BorderColor("#99F6E4").Padding(8).Column(info =>
                    {
                        info.Spacing(3);
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text(t =>
                            {
                                t.Span(isImport ? "Nhà cung cấp: " : "Khách hàng / Đơn vị nhận: ").Bold();
                                t.Span(FormatPartner(partnerCode, partnerName));
                            });
                            r.ConstantItem(190).Text(t =>
                            {
                                t.Span(isImport ? "Loại nhập: " : "Loại xuất: ").Bold();
                                t.Span(voucherType);
                            });
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text(t =>
                            {
                                t.Span(isImport ? "Người giao hàng: " : "Người nhận hàng: ").Bold();
                                t.Span(string.IsNullOrWhiteSpace(personName) ? "—" : personName);
                            });
                            r.ConstantItem(190).Text(t =>
                            {
                                t.Span(isImport ? "Số hóa đơn / Tham chiếu: " : "Tham chiếu SO/RO: ").Bold();
                                t.Span(string.IsNullOrWhiteSpace(refInfo) ? "—" : refInfo);
                            });
                        });
                        info.Item().Text(t =>
                        {
                            t.Span("Diễn giải / Ghi chú: ").Bold();
                            t.Span(string.IsNullOrWhiteSpace(note) ? "—" : note);
                        });
                    });

                    // Items table
                    col.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);   // STT
                            c.ConstantColumn(82);   // Mã hàng
                            c.RelativeColumn(3);    // Tên hàng
                            c.ConstantColumn(44);   // ĐVT
                            c.ConstantColumn(52);   // SL
                            c.ConstantColumn(74);   // Đơn giá
                            c.ConstantColumn(38);   // VAT
                            c.ConstantColumn(86);   // Thành tiền
                        });

                        table.Header(h =>
                        {
                            static void HeaderCell(IContainer cell, string text, bool right = false)
                            {
                                var c = cell.Background(PdfTeal).Border(0.5f).BorderColor(PdfTeal).Padding(5);
                                if (right) c.AlignRight().Text(text).Bold().FontSize(8.5f).FontColor("#FFFFFF");
                                else c.Text(text).Bold().FontSize(8.5f).FontColor("#FFFFFF");
                            }

                            HeaderCell(h.Cell(), "STT");
                            HeaderCell(h.Cell(), "Mã hàng");
                            HeaderCell(h.Cell(), "Tên hàng hóa");
                            HeaderCell(h.Cell(), "ĐVT");
                            HeaderCell(h.Cell(), "Số lượng", right: true);
                            HeaderCell(h.Cell(), "Đơn giá", right: true);
                            HeaderCell(h.Cell(), "VAT%", right: true);
                            HeaderCell(h.Cell(), "Thành tiền", right: true);
                        });

                        foreach (var l in lines)
                        {
                            var bg = l.Index % 2 == 0 ? "#F8FAFC" : "#FFFFFF";
                            IContainer Cell(IContainer c) => c.Background(bg).Border(0.5f).BorderColor(PdfBorder).PaddingVertical(4).PaddingHorizontal(5);

                            Cell(table.Cell()).AlignCenter().Text(l.Index.ToString()).FontSize(8.5f);
                            Cell(table.Cell()).Text(l.Code).Bold().FontSize(8.5f);
                            Cell(table.Cell()).Text(l.Name).FontSize(8.5f);
                            Cell(table.Cell()).AlignCenter().Text(l.Unit).FontSize(8.5f);
                            Cell(table.Cell()).AlignRight().Text(FormatMoneyNumber(l.Qty)).Bold().FontSize(8.5f);
                            Cell(table.Cell()).AlignRight().Text(FormatMoneyNumber(l.UnitPrice)).FontSize(8.5f);
                            Cell(table.Cell()).AlignRight().Text($"{l.VatRate:0.##}%").FontSize(8.5f);
                            Cell(table.Cell()).AlignRight().Text(FormatMoneyNumber(l.LineTotal)).Bold().FontSize(8.5f);
                        }

                        // Totals footer row inside table
                        table.Cell().ColumnSpan(4).Background("#F1F5F9").Border(0.5f).BorderColor(PdfBorder)
                            .Padding(5).AlignRight().Text("CỘNG").Bold().FontSize(9);
                        table.Cell().Background("#F1F5F9").Border(0.5f).BorderColor(PdfBorder)
                            .Padding(5).AlignRight().Text(FormatMoneyNumber(totalQty)).Bold().FontSize(9);
                        table.Cell().ColumnSpan(2).Background("#F1F5F9").Border(0.5f).BorderColor(PdfBorder)
                            .Padding(5).AlignRight().Text("Tổng cộng:").Bold().FontSize(9);
                        table.Cell().Background("#F1F5F9").Border(0.5f).BorderColor(PdfBorder)
                            .Padding(5).AlignRight().Text($"{FormatMoneyNumber(grandTotal)} đ").Bold().FontSize(9).FontColor(PdfTeal);
                    });

                    // Summary breakdown
                    col.Item().PaddingTop(8).AlignRight().Column(sum =>
                    {
                        sum.Item().Text($"Tiền hàng trước thuế: {FormatMoneyNumber(totalBeforeVat)} đ   ·   Thuế VAT: {FormatMoneyNumber(totalVat)} đ")
                            .FontSize(8.5f).FontColor(PdfSlate);
                        sum.Item().PaddingTop(2).Text($"Tổng số tiền thanh toán: {FormatMoneyNumber(grandTotal)} đồng")
                            .Bold().FontSize(10).FontColor(PdfTeal);
                    });

                    // Signatures (4 columns)
                    col.Item().PaddingTop(18).Row(sig =>
                    {
                        static void SigCol(IContainer container, string roleTitle)
                        {
                            container.Column(c =>
                            {
                                c.Item().AlignCenter().Text(roleTitle).Bold().FontSize(9);
                                c.Item().AlignCenter().Text("(Ký, họ tên)").Italic().FontSize(8).FontColor(PdfSlate);
                                c.Item().PaddingTop(44).AlignCenter().Text(".................................").FontSize(8).FontColor("#94A3B8");
                            });
                        }

                        SigCol(sig.RelativeItem(), "Người lập phiếu");
                        SigCol(sig.RelativeItem(), isImport ? "Người giao hàng" : "Người nhận hàng");
                        SigCol(sig.RelativeItem(), "Thủ kho");
                        SigCol(sig.RelativeItem(), "Kế toán trưởng");
                    });
                });

                page.Footer().Row(r =>
                {
                    r.RelativeItem().Text($"MiniWMS · In lúc {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(7.5f).FontColor(PdfSlate);
                    r.RelativeItem().AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(7.5f).FontColor(PdfSlate);
                        x.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(PdfSlate);
                        x.Span(" / ").FontSize(7.5f).FontColor(PdfSlate);
                        x.TotalPages().FontSize(7.5f).Bold().FontColor(PdfSlate);
                    });
                });
            });
        });

        return pdfDoc.GeneratePdf();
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
