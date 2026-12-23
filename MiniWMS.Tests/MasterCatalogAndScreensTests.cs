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
/// Kiểm thử tích hợp HTTP end-to-end cho 27 bảng Danh mục Master, 26+ Báo cáo Kho (31+4+6 view gốc),
/// xuất Excel (.xlsx) / PDF (.pdf), và kiểm chứng 185 màn hình 1:1 không còn branding cũ.
/// </summary>
public class MasterCatalogAndScreensTests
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

    private sealed class TestAuthHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : Microsoft.AspNetCore.Authentication.AuthenticationHandler<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<Microsoft.AspNetCore.Authentication.AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new System.Security.Claims.ClaimsIdentity(new[]
            {
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "wms-tester"),
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Admin")
            }, "Test");
            return Task.FromResult(Microsoft.AspNetCore.Authentication.AuthenticateResult.Success(
                new Microsoft.AspNetCore.Authentication.AuthenticationTicket(new System.Security.Claims.ClaimsPrincipal(identity), "Test")));
        }
    }

    private static async Task<(WebApplication app, HttpClient client, SqliteConnection conn)> StartTestServerAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services.AddAuthentication("Test")
            .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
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
        builder.Services.AddControllers().AddApplicationPart(typeof(ApiTurboBController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapExportEndpoints();
        app.MapMasterCatalogEndpoints();
        app.MapControllers();

        await app.StartAsync();
        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var client = new HttpClient { BaseAddress = new Uri(addr) };
        return (app, client, conn);
    }

    private static async Task AssertCrudRoundTripAsync(
        HttpClient client,
        string baseUrl,
        object createPayload,
        object updatePayload,
        string searchQuery,
        Func<JsonElement, string> extractKey)
    {
        var createRes = await client.PostAsJsonAsync(baseUrl, createPayload);
        var createBody = await createRes.Content.ReadAsStringAsync();
        Assert.True(createRes.IsSuccessStatusCode, $"POST {baseUrl} failed: {createRes.StatusCode} {createBody}");

        var createJson = JsonDocument.Parse(createBody).RootElement;
        var createdObj = createJson.TryGetProperty("data", out var d) ? d : createJson;
        var key = extractKey(createdObj);
        Assert.False(string.IsNullOrWhiteSpace(key), $"Empty key from POST {baseUrl}: {createBody}");

        var listRes = await client.GetAsync($"{baseUrl}?q={Uri.EscapeDataString(searchQuery)}");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var listJson = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(listJson.GetProperty("items").GetArrayLength() >= 1, $"GET {baseUrl}?q={searchQuery} returned 0 items");

        var updRes = await client.PutAsJsonAsync($"{baseUrl}/{Uri.EscapeDataString(key)}", updatePayload);
        var updBody = await updRes.Content.ReadAsStringAsync();
        Assert.True(updRes.IsSuccessStatusCode, $"PUT {baseUrl}/{key} failed: {updRes.StatusCode} {updBody}");

        var delRes = await client.DeleteAsync($"{baseUrl}/{Uri.EscapeDataString(key)}");
        var delBody = await delRes.Content.ReadAsStringAsync();
        Assert.True(delRes.IsSuccessStatusCode, $"DELETE {baseUrl}/{key} failed: {delRes.StatusCode} {delBody}");
    }

    [Fact]
    public async Task MasterCatalog_Summary_And_AllNewCrudEndpoints_Work()
    {
        var (app, client, conn) = await StartTestServerAsync();
        try
        {
            var sumRes = await client.GetAsync("/api/v1/master/catalog-summary");
            Assert.Equal(HttpStatusCode.OK, sumRes.StatusCode);
            var sumJson = JsonDocument.Parse(await sumRes.Content.ReadAsStringAsync()).RootElement;
            Assert.True(sumJson.GetProperty("totalTables").GetInt32() >= 25);
            var counts = sumJson.GetProperty("counts");
            foreach (var p in counts.EnumerateObject())
            {
                Assert.True(p.Value.GetInt32() > 0, $"Master table '{p.Name}' should be seeded (>0 rows)");
            }

            // Full Create -> Search -> Update -> Delete round-trip across all Master endpoints
            await AssertCrudRoundTripAsync(client, "/api/v1/master/warehouses",
                new { code = "KHO-TEST-99", name = "Kho Test 99", address = "Hà Nội", keeper = "Tester" },
                new { name = "Kho Test 99 Updated", keeper = "Tester 2" },
                "KHO-TEST-99", el => el.GetProperty("id").GetInt32().ToString());

            await AssertCrudRoundTripAsync(client, "/api/v1/master/user-map-inventories",
                new { invCode = "KHO-HN", userCode = "test.user@miniwms.vn", remark = "Test map" },
                new { remark = "Test map updated" },
                "test.user@miniwms.vn", el => el.GetProperty("id").GetInt32().ToString());

            await AssertCrudRoundTripAsync(client, "/api/v1/master/areas",
                new { areaCode = "KV-TEST-99", areaName = "Khu vực Test 99", areaCodeParent = "KV-VN", areaLevel = 1 },
                new { areaName = "Khu vực Test 99 Updated" },
                "KV-TEST-99", el => el.GetProperty("areaCode").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/provinces",
                new { provinceCode = "P99", provinceName = "Tỉnh Test 99" },
                new { provinceName = "Tỉnh Test 99 Updated" },
                "P99", el => el.GetProperty("provinceCode").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/districts",
                new { districtCode = "D999", provinceCode = "01", districtName = "Quận Test 999" },
                new { districtName = "Quận Test 999 Updated" },
                "D999", el => el.GetProperty("districtCode").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/wards",
                new { wardCode = "W9999", provinceCode = "01", districtCode = "001", wardName = "Phường Test 9999" },
                new { wardName = "Phường Test 9999 Updated" },
                "W9999", el => el.GetProperty("wardCode").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/gov-id-types",
                new { govIdType = "PASSPORT_T", govIdTypeName = "Hộ chiếu Test" },
                new { govIdTypeName = "Hộ chiếu Test Updated" },
                "PASSPORT_T", el => el.GetProperty("govIdType").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/gov-tax-ids",
                new { govTaxId = "9999999", govTaxName = "Chi cục Thuế Test", provinceCode = "01" },
                new { govTaxName = "Chi cục Thuế Test Updated" },
                "9999999", el => el.GetProperty("govTaxId").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/nnts",
                new { mst = "0999888777", nntFullName = "Công ty Test 999" },
                new { nntFullName = "Công ty Test 999 Updated" },
                "0999888777", el => el.GetProperty("mst").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/sys-users",
                new { userCode = "test.wms@miniwms.vn", userName = "Test User WMS", password = "mat-khau-thu", position = "Thủ kho" },
                new { userName = "Test User WMS Updated", position = "Trưởng kho" },
                "test.wms@miniwms.vn", el => el.GetProperty("userCode").GetString()!);

            await AssertCrudRoundTripAsync(client, "/api/v1/master/sys-access",
                new { groupCode = "GRP_TEST", objectCode = "MENU_TEST" },
                new { objectCode = "MENU_TEST_2" },
                "GRP_TEST", el => el.GetProperty("id").GetInt32().ToString());

            await AssertCrudRoundTripAsync(client, "/api/v1/master/notify-map",
                new { userCode = "test.wms@miniwms.vn", notifyType = "INV_OUT", flagNotify = true },
                new { flagNotify = false },
                "test.wms@miniwms.vn", el => el.GetProperty("id").GetInt32().ToString());

            await AssertCrudRoundTripAsync(client, "/api/v1/master/inventory-secrets",
                new { serialNo = "SN-TEST-999", secretNo = "SEC-999", remark = "Test secret" },
                new { flagUsed = true, remark = "Updated" },
                "SN-TEST-999", el => el.GetProperty("serialNo").GetString()!);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }

    [Fact]
    public async Task All_26_ReportEndpoints_And_Xlsx_Pdf_Exports_Work()
    {
        var (app, client, conn) = await StartTestServerAsync();
        try
        {
            string[] endpoints =
            [
                "/api/v1/reports/inv-balance",
                "/api/v1/reports/inv-in-dtl",
                "/api/v1/reports/inv-out-dtl",
                "/api/v1/reports/warehouse-card?ProductCodeUser=PT-LOC-DAU",
                "/api/v1/reports/in-out-inv",
                "/api/v1/reports/inv-balance-minimum",
                "/api/v1/reports/inv-balance-storagetime",
                "/api/v1/reports/inv-balance-leaf",
                "/api/v1/reports/inv-balance-storage-month",
                "/api/v1/reports/inv-balance-extend",
                "/api/v1/reports/inv-bal-lot-expired",
                "/api/v1/reports/balance-serial",
                "/api/v1/reports/balance-month",
                "/api/v1/reports/summary-in-out",
                "/api/v1/reports/summary-in-pivot",
                "/api/v1/reports/summary-out-pivot",
                "/api/v1/reports/summary-in-out-sup-pivot",
                "/api/v1/reports/summary-in-and-return-sup",
                "/api/v1/reports/summary-qty-inv-period",
                "/api/v1/reports/map-delivery-order-tb",
                "/api/v1/reports/inv-in-fg-sum",
                "/api/v1/reports/inv-out-fg-sum",
                "/api/v1/reports/invoice-summary-01",
                "/api/v1/dashboard-rpt/inventory-balance",
                "/api/v1/dashboard-rpt/summary-in-pivot",
                "/api/v1/dashboard-rpt/summary-out-pivot",
            ];

            foreach (var ep in endpoints)
            {
                var res = await client.GetAsync(ep);
                var body = await res.Content.ReadAsStringAsync();
                Assert.True(res.IsSuccessStatusCode, $"Report endpoint {ep} failed: {res.StatusCode} {body}");
            }

            var exportPayload = new
            {
                title = "Báo cáo Kiểm thử Master",
                subtitle = "MiniWMS",
                fileName = "kiem-thu.xlsx",
                columns = new[] { "Mã", "Tên", "Số lượng" },
                rows = new[]
                {
                    new Dictionary<string, object?> { ["Mã"] = "M01", ["Tên"] = "Mặt hàng 01", ["Số lượng"] = 50 }
                }
            };

            var xlsxRes = await client.PostAsJsonAsync("/api/v1/export/table.xlsx", exportPayload);
            Assert.Equal(HttpStatusCode.OK, xlsxRes.StatusCode);
            var xlsxBytes = await xlsxRes.Content.ReadAsByteArrayAsync();
            Assert.Equal(PkZipHeader, xlsxBytes.Take(4).ToArray());

            var pdfRes = await client.PostAsJsonAsync("/api/v1/export/table.pdf", exportPayload);
            Assert.Equal(HttpStatusCode.OK, pdfRes.StatusCode);
            var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }

    [Fact]
    public void PureReactSpa_HasZeroStaticScreens_ZeroCshtml_ZeroIframe_ZeroLegacyBranding()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var wwwrootDir = Path.Combine(root, "wwwroot");
        var screensDir = Path.Combine(wwwrootDir, "screens");
        var viewsDir = Path.Combine(root, "Views");
        var clientSrcDir = Path.Combine(root, "clientapp", "src");

        // 100% Pure React SPA: không còn thư mục Views (.cshtml) hay wwwroot/screens/*.html
        Assert.False(Directory.Exists(screensDir), $"Static HTML screens dir must be deleted: {screensDir}");
        Assert.False(Directory.Exists(viewsDir), $"Legacy MVC Views dir must be deleted: {viewsDir}");
        Assert.True(0 == Directory.GetFiles(root, "*.cshtml", SearchOption.AllDirectories)
            .Count(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")));
        var htmlFiles = Directory.GetFiles(wwwrootDir, "*.html", SearchOption.AllDirectories);
        Assert.Single(htmlFiles);
        Assert.Equal("index.html", Path.GetFileName(htmlFiles[0]), StringComparer.OrdinalIgnoreCase);

        // Catalog 185 màn hình đã chuyển sang React SPA routes (không còn htmlPage)
        var catalogJs = File.ReadAllText(Path.Combine(clientSrcDir, "data", "screensCatalog185.js"));
        var provMatches = System.Text.RegularExpressions.Regex.Matches(catalogJs, "\"provenance\":\\s*\"(port 1:1 [^\"]+)\"");
        Assert.Equal(185, provMatches.Count);
        Assert.DoesNotContain("/screens/", catalogJs, StringComparison.OrdinalIgnoreCase);

        // Verify zero idocNet / eCore branding and zero <iframe> in wwwroot & clientapp/src
        foreach (var dir in new[] { wwwrootDir, clientSrcDir })
        {
            foreach (var file in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext is not (".html" or ".js" or ".jsx" or ".css")) continue;
                var content = File.ReadAllText(file);
                Assert.DoesNotContain("idocnet", content, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("ecore", content, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("<iframe", content, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
