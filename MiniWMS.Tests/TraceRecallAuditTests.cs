using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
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

public sealed class TraceRecallAuditTests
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

    private sealed class HeaderTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var auth = Request.Headers.Authorization.ToString();
            if (!auth.StartsWith("Test ", StringComparison.OrdinalIgnoreCase))
                return Task.FromResult(AuthenticateResult.NoResult());

            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "trace-audit-tester"),
                new Claim("sub", "trace-audit-tester"),
                new Claim(ClaimTypes.Role, "Admin")
            ], "Test");

            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
        }
    }

    private static async Task<(AppDbContext db, LotGenealogyService genSvc, AuditTrailService audSvc, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        var audSvc = new AuditTrailService(db);
        var genSvc = new LotGenealogyService(db, audSvc);
        return (db, genSvc, audSvc, conn);
    }

    [Fact]
    public async Task TraceGenealogy_MultiHopBfs_LinksReceivingBinPalletWavePxkAndDealers()
    {
        var (_, genSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var both = await genSvc.TraceGenealogyAsync("LOT-2607-A1", "BOTH", 8);
            Assert.True(both.Found);
            Assert.True(both.Nodes.Count >= 6);
            Assert.True(both.Edges.Count >= 6);
            Assert.Contains(both.Nodes, n => n.NodeType == "RECEIVING_PNK" && n.NodeId == "PN260801-001");
            Assert.Contains(both.Nodes, n => n.NodeType == "PUTAWAY_BIN" && n.NodeId == "KHO-HN-A1");
            Assert.Contains(both.Nodes, n => n.NodeType == "PALLET_SSCC" && n.NodeId == "PLT-HN-001");
            Assert.Contains(both.Nodes, n => n.NodeType == "OUTBOUND_PXK" && n.NodeId == "PX260810-001");
            Assert.Contains(both.Nodes, n => n.NodeType == "DEALER");
            Assert.True(both.BlastRadius.ImpactedDealersCount >= 2);
            Assert.Single(both.BinStocks);
            Assert.Equal(100m, both.BinStocks[0].QtyTotalOk);
            Assert.Equal(95m, both.BinStocks[0].QtyAvailOk);

            // Backward trace from dealer PX260810-001 reaches PN260801-001 / supplier
            var backward = await genSvc.TraceGenealogyAsync("PX260810-001", "BACKWARD", 8);
            Assert.True(backward.Found);
            Assert.Contains(backward.Nodes, n => n.NodeType == "SUPPLIER_PO");
            Assert.Contains(backward.Nodes, n => n.NodeType == "RECEIVING_PNK" && n.NodeId == "PN260801-001");

            // Serial trace resolves SN-ACQUY-2608-901
            var serialTrace = await genSvc.TraceGenealogyAsync("SN-ACQUY-2608-901", "BOTH", 8);
            Assert.True(serialTrace.Found);
            Assert.Contains(serialTrace.Nodes, n => n.NodeType == "PUTAWAY_BIN" && n.NodeId == "KHO-HN-A1");
        }
    }

    [Fact]
    public async Task SimulateAndQuarantineRecall_TransactionallyBlocksStockAndWritesAuditTrail()
    {
        var (db, genSvc, audSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var (okSim, _, campaign, trace) = await genSvc.SimulateRecallAsync(new SimulateRecallRequest
            {
                TargetLotOrSerial = "LOT-2607-A1",
                Title = "Test Thu hồi Lọc dầu LOT-2607-A1",
                Severity = "CRITICAL",
                Reason = "Kiểm tra van áp suất lô A1",
                Direction = "BOTH"
            }, "qa.lead@vinawms.vn");

            Assert.True(okSim);
            Assert.NotNull(campaign);
            Assert.NotNull(trace);
            Assert.Equal("SIMULATED", campaign!.Status);
            Assert.Equal(100m, campaign.InStockQty);
            Assert.True(campaign.ImpactedDealersCount >= 2);

            var (okQrt, _, quarantinedCamp, updatedStocks) = await genSvc.QuarantineRecallAsync(
                campaign.Id,
                new QuarantineRecallRequest
                {
                    BinCodes = ["KHO-HN-A1"],
                    Reason = "Cách ly khẩn cấp toàn bộ tồn KHO-HN-A1"
                },
                "wh.manager@vinawms.vn");

            Assert.True(okQrt);
            Assert.NotNull(quarantinedCamp);
            Assert.Equal("QUARANTINED", quarantinedCamp!.Status);
            Assert.Equal(100m, quarantinedCamp.QuarantinedQty);
            Assert.Single(updatedStocks);
            Assert.Equal(0m, updatedStocks[0].QtyAvailOk);
            Assert.Equal(100m, updatedStocks[0].QtyBlockOk);

            // Verify persisted in InvBalanceLots & Quarantine edge added
            var lotDb = await db.InvBalanceLots.AsNoTracking().FirstAsync(l => l.ProductLotNo == "LOT-2607-A1");
            Assert.Equal(0m, lotDb.QtyAvailOk);
            Assert.Equal(100m, lotDb.QtyBlockOk);

            var postTrace = await genSvc.TraceGenealogyAsync("LOT-2607-A1", "FORWARD", 8);
            Assert.Contains(postTrace.Nodes, n => n.NodeType == "QUARANTINE_HOLD");

            // Verify EntityAuditLog recorded both InvBalanceLot quarantine and RecallCampaign
            var lotAudits = await db.EntityAuditLogs.AsNoTracking()
                .Where(a => a.EntityType == "InvBalanceLot" && a.EntityId == "LOT-2607-A1" && a.Action == "QUARANTINE")
                .ToListAsync();
            Assert.Single(lotAudits);
            var diffDetail = await audSvc.GetDiffAsync(lotAudits[0].Id);
            Assert.NotNull(diffDetail);
            Assert.Contains(diffDetail!.FieldChanges, fc => fc.Field == "qtyAvailOk" && fc.ChangeType == "MODIFIED");
            Assert.Contains(diffDetail.FieldChanges, fc => fc.Field == "qtyBlockOk" && fc.ChangeType == "MODIFIED");
        }
    }

    [Fact]
    public async Task TraceRecallAndAuditEndpoints_WorkOverAuthenticatedHttpAndExposeDiffAndDryRunPreview()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var fefoDbPath = Path.Combine(Path.GetTempPath(), $"miniwms_tra_{Guid.NewGuid():N}.db");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, HeaderTestAuthHandler>("Test", _ => { });
        var requireAuthPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        builder.Services.AddAuthorization(o => o.FallbackPolicy = requireAuthPolicy);

        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));
        builder.Services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        builder.Services.AddSingleton<IHttpClientFactory, StubHttpFactory>();
        builder.Services.AddSingleton<ICache, RedisCache>();
        builder.Services.AddSingleton(new CycleCountFefoStore($"Data Source={fefoDbPath}"));
        builder.Services.AddScoped<IWmsService, WmsService>();
        builder.Services.AddScoped<IInvOperationsService, InvOperationsService>();
        builder.Services.AddScoped<IAuditTrailService, AuditTrailService>();
        builder.Services.AddScoped<ILotGenealogyService, LotGenealogyService>();
        builder.Services.AddControllers(o => o.Filters.Add(new AuthorizeFilter(requireAuthPolicy)))
            .AddApplicationPart(typeof(TraceRecallAuditController).Assembly);

        var app = builder.Build();
        try
        {
            using (var scope = app.Services.CreateScope())
            {
                await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            }

            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            using var client = new HttpClient { BaseAddress = new Uri(addr) };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "admin");
            using var guest = new HttpClient { BaseAddress = new Uri(addr) };

            // Guest must get 401
            var guestTrace = await guest.GetAsync("/api/v1/trace/genealogy/LOT-2607-A1");
            Assert.Equal(HttpStatusCode.Unauthorized, guestTrace.StatusCode);
            var guestAudit = await guest.GetAsync("/api/v1/audit-trail");
            Assert.Equal(HttpStatusCode.Unauthorized, guestAudit.StatusCode);

            // 1. GET /api/v1/trace/genealogy/{lotOrSerial}
            var traceJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/trace/genealogy/LOT-2607-A1?direction=BOTH");
            Assert.True(traceJson.GetProperty("found").GetBoolean());
            Assert.True(traceJson.GetProperty("nodes").GetArrayLength() >= 6);

            // 2. POST /api/v1/recalls/simulate
            var simRes = await client.PostAsJsonAsync("/api/v1/recalls/simulate", new
            {
                targetLotOrSerial = "LOT-2608-B1",
                title = "HTTP Simulate LOT-2608-B1",
                severity = "HIGH",
                reason = "Test HTTP simulation",
                direction = "BOTH"
            });
            simRes.EnsureSuccessStatusCode();
            var simJson = await simRes.Content.ReadFromJsonAsync<JsonElement>();
            var campaignId = simJson.GetProperty("campaign").GetProperty("id").GetInt32();

            // 3. POST /api/v1/recalls/{id}/quarantine
            var qrtRes = await client.PostAsJsonAsync($"/api/v1/recalls/{campaignId}/quarantine", new
            {
                reason = "HTTP Quarantine Hold Test"
            });
            qrtRes.EnsureSuccessStatusCode();
            var qrtJson = await qrtRes.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("QUARANTINED", qrtJson.GetProperty("campaign").GetProperty("status").GetString());
            Assert.True(qrtJson.GetProperty("updatedStocks").GetArrayLength() >= 1);

            // 4. GET /api/v1/audit-trail
            var auditListRes = await client.GetFromJsonAsync<JsonElement>("/api/v1/audit-trail?entityType=InvBalanceLot&page=1&pageSize=20");
            var items = auditListRes.GetProperty("items");
            Assert.True(items.GetArrayLength() >= 1);
            var firstEntryId = items[0].GetProperty("id").GetInt32();

            // 5. GET /api/v1/audit-trail/{entryId}/diff
            var diffJson = await client.GetFromJsonAsync<JsonElement>($"/api/v1/audit-trail/{firstEntryId}/diff");
            Assert.Equal(firstEntryId, diffJson.GetProperty("id").GetInt32());
            Assert.True(diffJson.GetProperty("before").ValueKind == JsonValueKind.Object);
            Assert.True(diffJson.GetProperty("after").ValueKind == JsonValueKind.Object);
            Assert.True(diffJson.GetProperty("fieldChanges").GetArrayLength() >= 1);

            // 6. POST /api/v1/audit-trail/{entryId}/restore-preview
            var previewRes = await client.PostAsync($"/api/v1/audit-trail/{firstEntryId}/restore-preview", null);
            previewRes.EnsureSuccessStatusCode();
            var previewJson = await previewRes.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(previewJson.GetProperty("ok").GetBoolean());
            Assert.True(previewJson.GetProperty("dryRun").GetBoolean());
            Assert.True(previewJson.GetProperty("restoreChanges").GetArrayLength() >= 1);
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            await conn.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(fefoDbPath)) File.Delete(fefoDbPath);
        }
    }
}
