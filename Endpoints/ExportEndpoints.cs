using System.Text.RegularExpressions;
using MiniWMS.Services;

namespace MiniWMS.Endpoints;

/// <summary>
/// Minimal API endpoints xuất Excel (.xlsx) và PDF (.pdf) thật cho MiniWMS.
/// </summary>
public static class ExportEndpoints
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string PdfContentType = "application/pdf";

    public static WebApplication MapExportEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/v1/export").RequireAuthorization();

        g.MapPost("/table.xlsx", (TableExportRequest req, WmsExportService svc) =>
        {
            var bytes = svc.ExportTableExcel(req);
            var fileName = SanitizeFileName(req.FileName, "xuat-du-lieu", ".xlsx");
            return Results.File(bytes, XlsxContentType, fileName);
        });

        g.MapPost("/table.pdf", (TableExportRequest req, WmsExportService svc) =>
        {
            var bytes = svc.ExportTablePdf(req);
            var fileName = SanitizeFileName(req.FileName, "bao-cao", ".pdf");
            return Results.File(bytes, PdfContentType, fileName);
        });

        g.MapGet("/inventory.xlsx", async (WmsExportService svc) =>
        {
            var bytes = await svc.ExportInventoryWorkbookAsync();
            return Results.File(bytes, XlsxContentType, $"MiniWMS-TonKho-TongHop-{DateTime.Now:yyyyMMdd}.xlsx");
        });

        g.MapGet("/inventory.pdf", async (WmsExportService svc) =>
        {
            var bytes = await svc.ExportInventorySummaryPdfAsync();
            return Results.File(bytes, PdfContentType, $"MiniWMS-TonKho-TongHop-{DateTime.Now:yyyyMMdd}.pdf");
        });

        g.MapGet("/bi-aging-turnover.xlsx", async (int? warehouseId, string? q, WmsExportService svc) =>
        {
            var bytes = await svc.ExportBiAgingTurnoverExcelAsync(warehouseId, q);
            return Results.File(bytes, XlsxContentType, $"MiniWMS-BI-TuoiTon-VongQuay-{DateTime.Now:yyyyMMdd}.xlsx");
        });

        g.MapGet("/bi-aging-turnover.pdf", async (int? warehouseId, string? q, WmsExportService svc) =>
        {
            var bytes = await svc.ExportBiAgingTurnoverPdfAsync(warehouseId, q);
            return Results.File(bytes, PdfContentType, $"MiniWMS-BI-TuoiTon-VongQuay-{DateTime.Now:yyyyMMdd}.pdf");
        });

        g.MapGet("/invin/{id:int}/slip.pdf", GetInvInSlipAsync);

        g.MapGet("/invout/{id:int}/slip.pdf", GetInvOutSlipAsync);

        return app;
    }

    public static async Task<IResult> GetInvInSlipAsync(int id, WmsExportService svc)
    {
        var bytes = await svc.ExportInvInSlipPdfAsync(id);
        return bytes == null
            ? Results.NotFound(new { error = $"Không tìm thấy phiếu nhập kho #{id}." })
            : Results.File(bytes, PdfContentType, $"PhieuNhapKho-{id}.pdf");
    }

    public static async Task<IResult> GetInvOutSlipAsync(int id, WmsExportService svc)
    {
        var bytes = await svc.ExportInvOutSlipPdfAsync(id);
        return bytes == null
            ? Results.NotFound(new { error = $"Không tìm thấy phiếu xuất kho #{id}." })
            : Results.File(bytes, PdfContentType, $"PhieuXuatKho-{id}.pdf");
    }

    private static string SanitizeFileName(string? raw, string fallback, string ext)
    {
        var baseName = string.IsNullOrWhiteSpace(raw) ? fallback : Path.GetFileNameWithoutExtension(raw.Trim());
        var cleaned = Regex.Replace(baseName, @"[^a-zA-Z0-9\-_]", "-").Trim('-');
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = fallback;
        return cleaned + ext;
    }
}
