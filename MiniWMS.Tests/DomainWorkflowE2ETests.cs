using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniWMS.Controllers;
using MiniWMS.Data;
using MiniWMS.Endpoints;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Kiểm thử E2E luồng nghiệp vụ kho lõi cho MiniWMS:
/// Receipt Approve -> Putaway Bin Assign -> FEFO Reserve -> Wave Pick &amp; Ship Out
/// + Cycle Count (Submit Blind Count + Batch Approve)
/// + Export Excel (PK) / PDF (%PDF-)
/// + Cô lập khách chưa đăng nhập (Guest 401).
/// </summary>
public sealed class DomainWorkflowE2ETests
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

    private sealed class HeaderConditionalTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var auth = Request.Headers.Authorization.ToString();
            if (!auth.StartsWith("Test ", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "wms-e2e-admin"),
                new Claim("sub", "wms-e2e-admin"),
                new Claim(ClaimTypes.Role, "Admin")
            ], "Test");

            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
        }
    }

    private static async Task<(WebApplication app, HttpClient authClient, HttpClient guestClient, SqliteConnection conn, CycleCountFefoStore fefoStore, string fefoDbPath)> StartE2EServerAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var fefoDbPath = Path.Combine(Path.GetTempPath(), $"miniwms_e2e_fefo_{Guid.NewGuid():N}.db");
        var fefoStore = new CycleCountFefoStore($"Data Source={fefoDbPath}");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, HeaderConditionalTestAuthHandler>("Test", _ => { });
        var requireAuthPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        builder.Services.AddAuthorization(o => o.FallbackPolicy = requireAuthPolicy);

        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));
        builder.Services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        builder.Services.AddSingleton<IHttpClientFactory, StubHttpFactory>();
        builder.Services.AddSingleton<ICache, RedisCache>();
        builder.Services.AddSingleton(fefoStore);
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
        builder.Services.AddScoped<IApprovalMatrixService, ApprovalMatrixService>();
        builder.Services.AddScoped<WmsExportService>();
        builder.Services.AddMiniWmsVinaPlatform($"Data Source={fefoDbPath}");
        builder.Services.AddControllers(o => o.Filters.Add(new AuthorizeFilter(requireAuthPolicy)))
            .AddApplicationPart(typeof(ApiV1Controller).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapExportEndpoints();
        app.MapMasterCatalogEndpoints();
        app.MapCycleCountFefoEndpoints();
        app.MapControllers();

        await app.StartAsync();
        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();

        var authClient = new HttpClient { BaseAddress = new Uri(addr) };
        authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "admin");

        var guestClient = new HttpClient { BaseAddress = new Uri(addr) };

        return (app, authClient, guestClient, conn, fefoStore, fefoDbPath);
    }

    [Fact]
    public async Task E2E_01_ReceiptApprove_PutawayBin_FefoReserve_WavePickAndShip_AndExports()
    {
        var (app, client, _, conn, fefoStore, fefoDbPath) = await StartE2EServerAsync();
        try
        {
            // 1. Lấy kho & hàng hóa khởi tạo
            var whs = await client.GetFromJsonAsync<JsonElement>("/api/v1/warehouses");
            var prods = await client.GetFromJsonAsync<JsonElement>("/api/v1/products");
            var whId = whs[0].GetProperty("id").GetInt32();
            var whCode = whs[0].GetProperty("code").GetString()!;
            var prodId = prods[0].GetProperty("id").GetInt32();
            var prodCode = prods[0].GetProperty("code").GetString()!;
            var lotNo = $"LOT-E2E-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

            // Seed lô tồn kho còn hạn để FEFO Reserve & Wave Pick phân bổ chính xác theo lô
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.InvBalanceLots.Add(new InvBalanceLot
                {
                    WarehouseId = whId,
                    InvCode = $"{whCode}-A1",
                    ProductId = prodId,
                    ProductLotNo = lotNo,
                    ProductionDate = DateTime.Today.AddDays(-5),
                    ExpiredDate = DateTime.Today.AddDays(45),
                    QtyTotalOk = 20m,
                    QtyAvailOk = 20m,
                    QtyBlockOk = 0m
                });
                await db.SaveChangesAsync();
            }

            // 2. Tạo phiếu nhập kho (Receipt) & Post/Approve ghi sổ
            var createInResp = await client.PostAsJsonAsync("/api/v1/docs", new
            {
                type = (int)DocType.In,
                toWarehouseId = whId,
                partnerName = "NCC E2E Test",
                note = "Nhập kho E2E kiểm thử Putaway & Wave",
                lines = new[]
                {
                    new { productId = prodId, quantity = 10, unitPrice = 120000m, lotNo }
                }
            });
            Assert.Equal(HttpStatusCode.OK, createInResp.StatusCode);
            using var inDocJson = JsonDocument.Parse(await createInResp.Content.ReadAsStringAsync());
            var inDocId = inDocJson.RootElement.GetProperty("id").GetInt32();

            var postInResp = await client.PostAsync($"/api/v1/docs/{inDocId}/post", null);
            Assert.Equal(HttpStatusCode.OK, postInResp.StatusCode);

            // 3. Sinh nhiệm vụ Putaway từ phiếu nhập & xác nhận gán Bin
            var genPutResp = await client.PostAsync($"/api/v1/wms-pro/putaway-tasks/from-doc/{inDocId}", null);
            Assert.Equal(HttpStatusCode.OK, genPutResp.StatusCode);
            using var genPutJson = JsonDocument.Parse(await genPutResp.Content.ReadAsStringAsync());
            var putTaskId = genPutJson.RootElement.GetProperty("items")[0].GetProperty("id").GetInt32();

            var binCode = $"{whCode}-BIN-B2";
            var confirmPutResp = await client.PostAsJsonAsync($"/api/v1/wms-pro/putaway-tasks/{putTaskId}/confirm", new
            {
                actualBinCode = binCode
            });
            Assert.Equal(HttpStatusCode.OK, confirmPutResp.StatusCode);

            var putList = await client.GetFromJsonAsync<JsonElement>("/api/v1/wms-pro/putaway-tasks?status=COMPLETED");
            Assert.Contains(putList.GetProperty("items").EnumerateArray(),
                t => t.GetProperty("id").GetInt32() == putTaskId && t.GetProperty("actualBinCode").GetString() == binCode);

            // 4. FEFO Preview & Reserve Stock
            var fefoPrev = await client.GetFromJsonAsync<JsonElement>($"/api/v1/wms-pro/fefo-preview?warehouseId={whId}&productId={prodId}&qty=4");
            Assert.True(fefoPrev.GetProperty("allocatedTotal").GetDecimal() >= 4m);

            var reserveResp = await client.PostAsJsonAsync("/api/v1/wms-pro/reservations", new
            {
                warehouseId = whId,
                productId = prodId,
                qty = 4m,
                refType = "SO",
                refNo = "SO-E2E-001",
                expireHours = 24
            });
            Assert.Equal(HttpStatusCode.OK, reserveResp.StatusCode);
            using var reserveJson = JsonDocument.Parse(await reserveResp.Content.ReadAsStringAsync());
            Assert.True(reserveJson.RootElement.GetProperty("ok").GetBoolean());
            Assert.True(reserveJson.RootElement.GetProperty("items").GetArrayLength() >= 1);

            // 5. Tạo Pick Wave -> Release -> Pick -> Pack -> Ship Out
            var waveResp = await client.PostAsJsonAsync("/api/v1/wms-pro/pick-waves", new
            {
                warehouseId = whId,
                carrierName = "Giao Hàng Nhanh E2E",
                remark = "Wave E2E",
                lines = new[]
                {
                    new { orderNo = "SO-E2E-001", productId = prodId, qty = 3m }
                }
            });
            Assert.Equal(HttpStatusCode.OK, waveResp.StatusCode);
            using var waveJson = JsonDocument.Parse(await waveResp.Content.ReadAsStringAsync());
            var waveData = waveJson.RootElement.GetProperty("data");
            var waveId = waveData.GetProperty("id").GetInt32();
            var tasks = waveData.GetProperty("tasks").EnumerateArray().ToList();
            Assert.NotEmpty(tasks);

            var releaseResp = await client.PostAsync($"/api/v1/wms-pro/pick-waves/{waveId}/release", null);
            Assert.Equal(HttpStatusCode.OK, releaseResp.StatusCode);

            foreach (var task in tasks)
            {
                var taskId = task.GetProperty("id").GetInt32();
                var qtyReq = task.GetProperty("qtyRequested").GetDecimal();
                var pickResp = await client.PostAsJsonAsync($"/api/v1/wms-pro/pick-waves/{waveId}/tasks/{taskId}/pick", new
                {
                    qtyPicked = qtyReq
                });
                Assert.Equal(HttpStatusCode.OK, pickResp.StatusCode);
            }

            var packResp = await client.PostAsJsonAsync($"/api/v1/wms-pro/pick-waves/{waveId}/pack", new
            {
                cartonNo = "CTN-E2E-01",
                ssccCode = "008930000000000001"
            });
            Assert.Equal(HttpStatusCode.OK, packResp.StatusCode);

            var shipResp = await client.PostAsJsonAsync($"/api/v1/wms-pro/pick-waves/{waveId}/ship", new
            {
                carrierName = "Giao Hàng Nhanh E2E",
                vehiclePlate = "29C-888.99",
                trackingNo = "TRK-E2E-001"
            });
            Assert.Equal(HttpStatusCode.OK, shipResp.StatusCode);

            var waveList = await client.GetFromJsonAsync<JsonElement>("/api/v1/wms-pro/pick-waves?status=SHIPPED");
            Assert.Contains(waveList.GetProperty("items").EnumerateArray(),
                w => w.GetProperty("id").GetInt32() == waveId && w.GetProperty("trackingNo").GetString() == "TRK-E2E-001");

            // 6. Export Excel (PK) & PDF (%PDF-) qua HTTP API
            var invXlsx = await client.GetByteArrayAsync("/api/v1/export/inventory.xlsx");
            Assert.Equal(PkZipHeader, invXlsx.Take(4).ToArray());
            using (var wb = new XLWorkbook(new MemoryStream(invXlsx)))
            {
                Assert.True(wb.Worksheets.Count >= 5);
            }

            var invPdf = await client.GetByteArrayAsync("/api/v1/export/inventory.pdf");
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(invPdf, 0, 5));

            var slipPdf = await client.GetByteArrayAsync($"/api/v1/export/invin/{inDocId}/slip.pdf");
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(slipPdf, 0, 5));

            var tableExportReq = new
            {
                title = "Báo cáo Kiểm thử E2E",
                subtitle = $"SKU {prodCode}",
                fileName = "e2e-export",
                columns = new[] { "Mã hàng", "Lô", "Bin" },
                rows = new[]
                {
                    new Dictionary<string, object?> { ["Mã hàng"] = prodCode, ["Lô"] = lotNo, ["Bin"] = binCode }
                }
            };
            var tblXlsxResp = await client.PostAsJsonAsync("/api/v1/export/table.xlsx", tableExportReq);
            Assert.Equal(HttpStatusCode.OK, tblXlsxResp.StatusCode);
            var tblXlsx = await tblXlsxResp.Content.ReadAsByteArrayAsync();
            Assert.Equal(PkZipHeader, tblXlsx.Take(4).ToArray());

            var tblPdfResp = await client.PostAsJsonAsync("/api/v1/export/table.pdf", tableExportReq);
            Assert.Equal(HttpStatusCode.OK, tblPdfResp.StatusCode);
            var tblPdf = await tblPdfResp.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(tblPdf, 0, 5));
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            await fefoStore.DisposeAsync();
            await conn.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(fefoDbPath)) File.Delete(fefoDbPath);
        }
    }

    [Fact]
    public async Task E2E_02_CycleCount_BlindCountAndBatchApprove_And_Guest401Isolation()
    {
        var (app, authClient, guestClient, conn, fefoStore, fefoDbPath) = await StartE2EServerAsync();
        try
        {
            // 1. Cycle Count FEFO: lấy danh sách Bin PENDING_COUNT -> submit-blind-count -> batch-approve
            var binsPayload = await authClient.GetFromJsonAsync<JsonElement>("/api/v1/cycle-count-fefo/bins?status=PENDING_COUNT");
            var pendingBins = binsPayload.GetProperty("items").EnumerateArray().ToList();
            Assert.NotEmpty(pendingBins);

            var targetBin = pendingBins[0];
            var binId = targetBin.GetProperty("id").GetString()!;
            var bookQty = targetBin.GetProperty("bookQty").GetInt32();
            var countedQty = Math.Max(0, bookQty - 2);

            var blindResp = await authClient.PostAsJsonAsync($"/api/v1/cycle-count-fefo/bins/{Uri.EscapeDataString(binId)}/submit-blind-count", new
            {
                countedQty,
                note = "Kiểm kê mù E2E lệch 2 đơn vị",
                counterName = "thukho.e2e"
            });
            Assert.Equal(HttpStatusCode.OK, blindResp.StatusCode);
            using (var blindJson = JsonDocument.Parse(await blindResp.Content.ReadAsStringAsync()))
            {
                Assert.Equal("COUNTED_VARIANCE", blindJson.RootElement.GetProperty("bin").GetProperty("status").GetString());
            }

            var approveResp = await authClient.PostAsJsonAsync("/api/v1/cycle-count-fefo/bins/batch-approve", new
            {
                ids = new[] { binId },
                note = "Phê duyệt điều chỉnh E2E"
            });
            Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
            using (var approveJson = JsonDocument.Parse(await approveResp.Content.ReadAsStringAsync()))
            {
                Assert.Equal(1, approveJson.RootElement.GetProperty("approvedCount").GetInt32());
                Assert.Equal("APPROVED", approveJson.RootElement.GetProperty("items")[0].GetProperty("status").GetString());
            }

            // 2. Cô lập khách (Guest 401) trên các endpoint mutating và export
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.PostAsJsonAsync("/api/v1/warehouses", new { name = "Kho Guest" })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.PostAsJsonAsync("/api/v1/docs", new { type = 1, lines = Array.Empty<object>() })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.PostAsJsonAsync("/api/v1/media/upload", new { ownerType = "Product", dataUrl = "" })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.PostAsJsonAsync("/api/v1/wms-pro/reservations", new { warehouseId = 1, productId = 1, qty = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.PostAsJsonAsync("/api/v1/wms-pro/pick-waves", new { warehouseId = 1, lines = Array.Empty<object>() })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.PostAsJsonAsync("/api/v1/cycle-count-fefo/bins/batch-approve", new { ids = new[] { binId } })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.GetAsync("/api/v1/export/inventory.xlsx")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.GetAsync("/api/v1/export/inventory.pdf")).StatusCode);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            await fefoStore.DisposeAsync();
            await conn.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(fefoDbPath)) File.Delete(fefoDbPath);
        }
    }
}
