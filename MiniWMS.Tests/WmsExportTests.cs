using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Endpoints;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Kiểm thử xuất Excel (.xlsx via ClosedXML) và PDF (.pdf via PdfSharpCore thuần managed) thật cho MiniWMS.
/// </summary>
public class WmsExportTests
{
    private static readonly byte[] PkZipHeader = [0x50, 0x4B, 0x03, 0x04];

    private sealed class StubHttpFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new FailHandler());
        private sealed class FailHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
                => throw new HttpRequestException("stub");
        }
    }

    private static (AppDbContext db, WmsService wms, WmsExportService exportSvc, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        var wms = new WmsService(db, new StubHttpFactory());
        var exportSvc = new WmsExportService(db, wms);
        return (db, wms, exportSvc, conn);
    }

    [Fact]
    public void ExportTableExcel_ProducesValidXlsx_WithPkHeader_AndLoadsInClosedXml()
    {
        var (_, _, exportSvc, conn) = NewEnv();
        using (conn)
        {
            var jsonRow = JsonSerializer.Deserialize<Dictionary<string, object?>>(
                """{"Kho":"KHO-HN","Mã hàng":"PT-LOC-DAU","Tên hàng":"Lọc dầu động cơ","Tồn kho":120,"Đơn giá":150000,"Đạt":true}""")!;

            var bytes = exportSvc.ExportTableExcel(new TableExportRequest(
                Title: "Tồn kho hiện tại",
                Subtitle: "Test",
                FileName: "ton-kho.xlsx",
                Columns: ["Kho", "Mã hàng", "Tên hàng", "Tồn kho", "Đơn giá", "Đạt"],
                Rows: [jsonRow]));

            Assert.True(bytes.Length > 100);
            Assert.Equal(PkZipHeader, bytes.Take(4).ToArray());

            using var wb = new XLWorkbook(new MemoryStream(bytes));
            Assert.Single(wb.Worksheets);
            var ws = wb.Worksheet(1);
            Assert.Equal("Tồn kho hiện tại", ws.Name);
            Assert.Equal("Kho", ws.Cell(1, 1).GetString());
            Assert.Equal(1, ws.SheetView.SplitRow);
            Assert.Equal(XLColor.FromHtml("#0F766E"), ws.Cell(1, 1).Style.Fill.BackgroundColor);
            Assert.True(ws.Column(1).Width >= 12);
            Assert.Equal("PT-LOC-DAU", ws.Cell(2, 2).GetString());
            Assert.Equal(120, ws.Cell(2, 4).GetDouble());
            Assert.Equal("Có", ws.Cell(2, 6).GetString());
        }
    }

    [Fact]
    public void ExportTablePdf_ProducesValidPdf_PortraitAndAutoLandscape()
    {
        var (_, _, exportSvc, conn) = NewEnv();
        using (conn)
        {
            var smallRows = new List<Dictionary<string, object?>>
            {
                new() { ["Mã"] = "SP01", ["Tên"] = "Lọc dầu", ["SL"] = 10 }
            };
            var portraitBytes = exportSvc.ExportTablePdf(new TableExportRequest("Báo cáo A4 dọc", null, "a4.pdf", null, smallRows));
            Assert.True(portraitBytes.Length > 500);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(portraitBytes, 0, 5));

            var wideRow = new Dictionary<string, object?>
            {
                ["C1"] = "V1", ["C2"] = "V2", ["C3"] = "V3", ["C4"] = "V4",
                ["C5"] = "V5", ["C6"] = "V6", ["C7"] = 12345
            };
            var landscapeBytes = exportSvc.ExportTablePdf(new TableExportRequest("Báo cáo A4 ngang", null, "a4-wide.pdf", null, [wideRow]));
            Assert.True(landscapeBytes.Length > 500);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(landscapeBytes, 0, 5));
        }
    }

    [Fact]
    public async Task ExportInventoryWorkbookAsync_ProducesFiveValidSheets()
    {
        var (db, _, exportSvc, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var bytes = await exportSvc.ExportInventoryWorkbookAsync();
            Assert.Equal(PkZipHeader, bytes.Take(4).ToArray());

            using var wb = new XLWorkbook(new MemoryStream(bytes));
            var names = wb.Worksheets.Select(w => w.Name).ToList();
            Assert.Equal(
                ["TonKhoHienTai", "PhieuNhapKho", "PhieuXuatKho", "DieuChuyenKho", "KiemKeKho"],
                names);

            Assert.True(wb.Worksheet("TonKhoHienTai").RowsUsed().Count() >= 2);
            Assert.True(wb.Worksheet("PhieuNhapKho").RowsUsed().Count() >= 2);
            Assert.True(wb.Worksheet("PhieuXuatKho").RowsUsed().Count() >= 2);
            Assert.Equal(1, wb.Worksheet("TonKhoHienTai").SheetView.SplitRow);
        }
    }

    [Fact]
    public async Task ExportInventorySummaryPdfAsync_ProducesValidPdf()
    {
        var (db, _, exportSvc, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var pdfBytes = await exportSvc.ExportInventorySummaryPdfAsync();
            Assert.True(pdfBytes.Length > 1000);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        }
    }

    [Fact]
    public async Task ExportSlips_ProduceRealPdf_And_Return404OnInvalidId()
    {
        var (db, _, exportSvc, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var inDoc = await db.Docs.FirstAsync(d => d.Type == DocType.In);
            var outDoc = await db.Docs.FirstAsync(d => d.Type == DocType.Out);

            var inPdf = await exportSvc.ExportInvInSlipPdfAsync(inDoc.Id);
            Assert.NotNull(inPdf);
            Assert.True(inPdf!.Length > 1000);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(inPdf, 0, 5));

            var outPdf = await exportSvc.ExportInvOutSlipPdfAsync(outDoc.Id);
            Assert.NotNull(outPdf);
            Assert.True(outPdf!.Length > 1000);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(outPdf, 0, 5));

            // Invalid ID & cross-type ID -> null & 404 from endpoints
            Assert.Null(await exportSvc.ExportInvInSlipPdfAsync(999999));
            Assert.Null(await exportSvc.ExportInvInSlipPdfAsync(outDoc.Id));
            Assert.Null(await exportSvc.ExportInvOutSlipPdfAsync(999999));
            Assert.Null(await exportSvc.ExportInvOutSlipPdfAsync(inDoc.Id));

            var notFoundIn = await ExportEndpoints.GetInvInSlipAsync(999999, exportSvc);
            var statusIn = Assert.IsAssignableFrom<IStatusCodeHttpResult>(notFoundIn);
            Assert.Equal(404, statusIn.StatusCode);

            var notFoundOut = await ExportEndpoints.GetInvOutSlipAsync(999999, exportSvc);
            var statusOut = Assert.IsAssignableFrom<IStatusCodeHttpResult>(notFoundOut);
            Assert.Equal(404, statusOut.StatusCode);
        }
    }
}
