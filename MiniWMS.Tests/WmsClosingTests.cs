using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniWMS.Controllers;
using MiniWMS.Data;
using MiniWMS.Endpoints;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Kiểm thử đóng gói InvF_TempPrint, MasterServer, ReportServer, SysModules, MstDealer, InvoiceTempGroup Sync
/// và kiểm chứng PdfSharpCore thuần managed + loại bỏ hoàn toàn CKFinder trong screensCatalog185.js.
/// </summary>
public class WmsClosingTests
{
    private sealed class StubHttpFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new FailHandler());
        private sealed class FailHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
                => throw new HttpRequestException("stub");
        }
    }

    private static async Task<(WebApplication app, HttpClient client, SqliteConnection conn)> StartServerAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));
        builder.Services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        builder.Services.AddSingleton<IHttpClientFactory, StubHttpFactory>();
        builder.Services.AddScoped<IWmsService, WmsService>();
        builder.Services.AddScoped<IInvOperationsService, InvOperationsService>();
        builder.Services.AddScoped<IWave2Service, Wave2Service>();
        builder.Services.AddScoped<IWave3Service, Wave3Service>();
        builder.Services.AddScoped<IWave4Service, Wave4Service>();
        builder.Services.AddScoped<IWave5Service, Wave5Service>();
        builder.Services.AddScoped<IWave6Service, Wave6Service>();
        builder.Services.AddScoped<IWave7Service, Wave7Service>();
        builder.Services.AddScoped<IWave8Service, Wave8Service>();
        builder.Services.AddScoped<IWave9Service, Wave9Service>();
        builder.Services.AddScoped<IWave10Service, Wave10Service>();
        builder.Services.AddScoped<ITurboBService, TurboBService>();
        builder.Services.AddScoped<ITurboBWave2Service, TurboBWave2Service>();
        builder.Services.AddScoped<ITurboBWave3Service, TurboBWave3Service>();
        builder.Services.AddScoped<ITurboBWave4Service, TurboBWave4Service>();
        builder.Services.AddScoped<ITurboBWave5Service, TurboBWave5Service>();
        builder.Services.AddScoped<ITurboBWave6Service, TurboBWave6Service>();
        builder.Services.AddScoped<ITurboBWave7Service, TurboBWave7Service>();
        builder.Services.AddScoped<ITurboBWave8Service, TurboBWave8Service>();
        builder.Services.AddScoped<IMediaLibraryService, MediaLibraryService>();
        builder.Services.AddScoped<IInvOutModalService, InvOutModalService>();
        builder.Services.AddScoped<IWmsEnterpriseService, WmsEnterpriseService>();
        builder.Services.AddScoped<IWmsClosingService, WmsClosingService>();
        builder.Services.AddScoped<WmsExportService>();
        builder.Services.AddControllers().AddApplicationPart(typeof(WmsClosingController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>()); // Idempotent check
        }

        app.MapExportEndpoints();
        app.MapMasterCatalogEndpoints();
        app.MapControllers();
        await app.StartAsync();

        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return (app, new HttpClient { BaseAddress = new Uri(addr) }, conn);
    }

    [Fact]
    public async Task InvFTempPrint_FullCrud_Preview_And_PdfSharpCorePdf_Work()
    {
        var (app, client, conn) = await StartServerAsync();
        try
        {
            var listRes = await client.GetAsync("/api/v1/inv-temp-print");
            Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
            var listJson = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync()).RootElement;
            Assert.True(listJson.GetProperty("totalCount").GetInt32() >= 5);

            var createRes = await client.PostAsJsonAsync("/api/v1/inv-temp-print", new
            {
                IF_TempPrintNo = "PX.A5.TEST01",
                TempPrintType = "PHIEU_XUAT",
                IF_TempPrintName = "Phiếu Xuất Kiểm Thử A5",
                PaperSize = "A5",
                Orientation = "LANDSCAPE",
                TempPrintBody = "ĐƠN VỊ: {{NNTName}}\nPhiếu: {{DocCode}} | Kho: {{WarehouseName}}\n{{LinesTable}}\nTổng tiền: {{TotalAmount}}",
                WatermarkText = "TEST"
            });
            Assert.Equal(HttpStatusCode.OK, createRes.StatusCode);
            var createdId = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync()).RootElement
                .GetProperty("data").GetProperty("id").GetInt32();

            var updRes = await client.PutAsJsonAsync($"/api/v1/inv-temp-print/{createdId}", new
            {
                IF_TempPrintName = "Phiếu Xuất Kiểm Thử A5 Updated",
                IsDefault = true
            });
            Assert.Equal(HttpStatusCode.OK, updRes.StatusCode);

            var pvRes = await client.PostAsJsonAsync($"/api/v1/inv-temp-print/{createdId}/preview", new { });
            Assert.Equal(HttpStatusCode.OK, pvRes.StatusCode);
            var pvText = JsonDocument.Parse(await pvRes.Content.ReadAsStringAsync()).RootElement
                .GetProperty("renderedText").GetString() ?? "";
            Assert.DoesNotContain("{{DocCode}}", pvText);

            var pdfRes = await client.GetAsync($"/api/v1/inv-temp-print/{createdId}/pdf");
            Assert.Equal(HttpStatusCode.OK, pdfRes.StatusCode);
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.True(pdfBytes.Length > 500);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

            var delRes = await client.DeleteAsync($"/api/v1/inv-temp-print/{createdId}");
            Assert.Equal(HttpStatusCode.OK, delRes.StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }

    [Fact]
    public async Task MasterServer_ReportServer_SysModules_MstDealer_And_InvoiceTempGroupSync_Work()
    {
        var (app, client, conn) = await StartServerAsync();
        try
        {
            // MasterServer
            var healthRes = await client.GetAsync("/api/v1/master-server/health");
            Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);
            Assert.True(JsonDocument.Parse(await healthRes.Content.ReadAsStringAsync()).RootElement.GetProperty("ok").GetBoolean());

            var seqRes = await client.PostAsJsonAsync("/api/v1/master-server/seq/next", new { seqType = "OUT" });
            Assert.Equal(HttpStatusCode.OK, seqRes.StatusCode);
            Assert.StartsWith("PX", JsonDocument.Parse(await seqRes.Content.ReadAsStringAsync()).RootElement.GetProperty("nextSeq").GetString());

            // ReportServer
            var rsAudit = await client.GetAsync("/api/v1/report-server/inv-audit");
            Assert.Equal(HttpStatusCode.OK, rsAudit.StatusCode);
            var rsOut = await client.GetAsync("/api/v1/report-server/inv-out");
            Assert.Equal(HttpStatusCode.OK, rsOut.StatusCode);
            var rsInv = await client.GetAsync("/api/v1/report-server/invoices");
            Assert.Equal(HttpStatusCode.OK, rsInv.StatusCode);
            var rsPdf = await client.PostAsJsonAsync("/api/v1/report-server/render-pdf", new { reportType = "INV_AUDIT" });
            Assert.Equal(HttpStatusCode.OK, rsPdf.StatusCode);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(await rsPdf.Content.ReadAsByteArrayAsync(), 0, 5));

            // SysModules CRUD
            var smCreate = await client.PostAsJsonAsync("/api/v1/sys-modules", new { moduleCode = "WMS.TEST", moduleName = "Module Kiểm Thử", qtyInvoice = 100, valCapacity = 5 });
            Assert.Equal(HttpStatusCode.OK, smCreate.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/v1/sys-modules/WMS.TEST", new { moduleName = "Module Kiểm Thử 2" })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/api/v1/sys-modules/WMS.TEST")).StatusCode);

            // MstDealer CRUD + Tree
            var dlCreate = await client.PostAsJsonAsync("/api/v1/mst-dealers", new { dlCode = "DL-TEST-99", dlName = "Đại lý Test 99", dlCodeParent = "DL-MB", provinceCode = "01" });
            Assert.Equal(HttpStatusCode.OK, dlCreate.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/mst-dealers/tree")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/v1/mst-dealers/DL-TEST-99", new { dlName = "Đại lý Test 99 Updated" })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/api/v1/mst-dealers/DL-TEST-99")).StatusCode);

            // InvoiceTempGroup CRUD + Inventory Sync
            var itCreate = await client.PostAsJsonAsync("/api/v1/invoice-temp-groups", new { invoiceTGroupCode = "GTGT-TEST", invoiceTGroupName = "Nhóm VAT Test", vatType = "8%", tempPrintTypeRef = "PHIEU_XUAT" });
            Assert.Equal(HttpStatusCode.OK, itCreate.StatusCode);
            var syncRes = await client.PostAsJsonAsync("/api/v1/invoice-temp-groups/sync-inventory", new { });
            Assert.Equal(HttpStatusCode.OK, syncRes.StatusCode);
            Assert.True(JsonDocument.Parse(await syncRes.Content.ReadAsStringAsync()).RootElement.GetProperty("syncedGroups").GetInt32() >= 4);
            Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync("/api/v1/invoice-temp-groups/GTGT-TEST")).StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }

    [Fact]
    public void ScreensCatalog_HasZeroCkFinder_EnrichedColumns_And_ZeroQuestPdf()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var catalogJs = File.ReadAllText(Path.Combine(root, "clientapp", "src", "data", "screensCatalog185.js"));

        Assert.DoesNotContain("connector.aspx", catalogJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("popup.aspx", catalogJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("popups.aspx", catalogJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("standalone.aspx", catalogJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("plugin/media", catalogJs, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ckfinder", catalogJs, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("InvFTempPrint", catalogJs);
        Assert.Contains("MstDealer", catalogJs);
        Assert.Contains("\"columns\":", catalogJs);

        var csproj = File.ReadAllText(Path.Combine(root, "MiniWMS.csproj"));
        Assert.DoesNotContain("QuestPDF", csproj, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PdfSharpCore", csproj);
    }
}
