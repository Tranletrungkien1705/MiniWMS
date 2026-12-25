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

public sealed class ApprovalMatrixTests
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
                new Claim(ClaimTypes.Name, "approval-tester"),
                new Claim("sub", "approval-tester"),
                new Claim(ClaimTypes.Role, "Admin")
            ], "Test");

            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
        }
    }

    private static async Task<(AppDbContext db, ApprovalMatrixService svc, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        var wms = new WmsService(db, new StubHttpFactory());
        var inv = new InvOperationsService(db, wms);
        var svc = new ApprovalMatrixService(db, inv);
        return (db, svc, conn);
    }

    [Fact]
    public async Task MatrixTierMatching_MatchesExpectedTiersForPnkPxkKiemKeAndHuyHang()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var pnkLow = await svc.MatchRuleAsync("PNK", 25_000_000m);
            Assert.NotNull(pnkLow);
            Assert.Single(pnkLow!.Steps);

            var pnkHigh = await svc.MatchRuleAsync("inv-in", 80_000_000m);
            Assert.NotNull(pnkHigh);
            Assert.Equal(2, pnkHigh!.Steps.Count);
            Assert.Equal("QL Kho vận", pnkHigh.Steps[0].Role);
            Assert.Equal("Kế toán trưởng", pnkHigh.Steps[1].Role);

            var pnkCritical = await svc.MatchRuleAsync("PNK", 250_000_000m);
            Assert.NotNull(pnkCritical);
            Assert.Equal(3, pnkCritical!.Steps.Count);

            var pxkHigh = await svc.MatchRuleAsync("inv-out", 75_000_000m);
            Assert.NotNull(pxkHigh);
            Assert.Equal(2, pxkHigh!.Steps.Count);

            var kkHigh = await svc.MatchRuleAsync("inv-audit", 15_000_000m);
            Assert.NotNull(kkHigh);
            Assert.Equal(2, kkHigh!.Steps.Count);

            var huyHigh = await svc.MatchRuleAsync("HUY_HANG", 12_000_000m);
            Assert.NotNull(huyHigh);
            Assert.Equal(3, huyHigh!.Steps.Count);
        }
    }

    [Fact]
    public async Task Submit_L1Approve_L2FinalApprove_TransitionsToApprovedAndLogsDecisions()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var (okSub, _, inst) = await svc.SubmitAsync(new SubmitApprovalReq(
                DocType: "PNK",
                DocId: "DOC-PN-500",
                DocCode: "PN-2026-500",
                Amount: 95_000_000m,
                Metadata: new { warehouse = "KHO-HN" }), "thukho.hn");

            Assert.True(okSub);
            Assert.NotNull(inst);
            Assert.Equal("PENDING", inst!.Status);
            Assert.Equal(1, inst.CurrentLevel);
            Assert.Equal(2, inst.TotalLevels);
            Assert.Equal("QL Kho vận", inst.CurrentStepRole);

            var (okL1, _, afterL1) = await svc.DecideAsync(inst.Id, new DecideApprovalReq("Approve", Comment: "Đủ chứng từ nhập"), "qlkho.hn");
            Assert.True(okL1);
            Assert.NotNull(afterL1);
            Assert.Equal("PENDING", afterL1!.Status);
            Assert.Equal(2, afterL1.CurrentLevel);
            Assert.Equal("Kế toán trưởng", afterL1.CurrentStepRole);

            var (okL2, _, afterL2) = await svc.DecideAsync(inst.Id, new DecideApprovalReq("Approve", Comment: "Hợp lệ hạch toán"), "ktt.hn");
            Assert.True(okL2);
            Assert.NotNull(afterL2);
            Assert.Equal("APPROVED", afterL2!.Status);
            Assert.NotNull(afterL2.CompletedAtUtc);
            Assert.Equal(3, afterL2.DecisionLogs.Count); // SUBMIT + APPROVE L1 + APPROVE L2
        }
    }

    [Fact]
    public async Task DeniedReason_ChanNguoiKhongCoVai_TuDuyet_VaDuyetHaiCapLien()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var (_, _, inst) = await svc.SubmitAsync(new SubmitApprovalReq("PNK", "DOC-PN-503", "PN-2026-503", 95_000_000m), "lap@x.vn");
            string? Why(string action, string actor, params string[] roles) => ApprovalWorkflowEngine.DeniedReason(inst!, action, actor, roles);

            Assert.NotNull(Why("Approve", "a@x.vn"));
            Assert.NotNull(Why("Reject", "a@x.vn", "User"));
            Assert.NotNull(Why("approve", "LAP@x.vn", "Manager"));
            Assert.Null(Why("Return", "lap@x.vn", "Manager"));
            Assert.Null(Why("Approve", "lap@x.vn", "Admin"));
            Assert.Null(Why("Approve", "ql@x.vn", "Manager"));

            (_, _, inst) = await svc.DecideAsync(inst!.Id, new DecideApprovalReq("Approve"), "ql@x.vn");
            Assert.NotNull(Why("Approve", "ql@x.vn", "Manager"));
            Assert.Null(Why("Approve", "ktt@x.vn", "Accountant"));
        }
    }

    [Fact]
    public async Task Reject_RequiresMandatoryComment_AndMarksRejected()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var (okSub, _, inst) = await svc.SubmitAsync(new SubmitApprovalReq(
                DocType: "PXK",
                DocId: "DOC-PX-501",
                DocCode: "PX-2026-501",
                Amount: 65_000_000m), "sales.hn");
            Assert.True(okSub);

            var (failOk, failMsg, _) = await svc.DecideAsync(inst!.Id, new DecideApprovalReq("Reject", Comment: "   "), "qlkho.hn");
            Assert.False(failOk);
            Assert.Contains("lý do", failMsg, StringComparison.OrdinalIgnoreCase);

            var (okRej, _, afterRej) = await svc.DecideAsync(inst.Id, new DecideApprovalReq("Reject", Comment: "Sai mã khách hàng và vượt hạn mức công nợ"), "qlkho.hn");
            Assert.True(okRej);
            Assert.Equal("REJECTED", afterRej!.Status);
            Assert.Contains(afterRej.DecisionLogs, l => l.Decision == "REJECT" && l.Comment.Contains("công nợ"));
        }
    }

    [Fact]
    public async Task Delegate_AssignsDelegatedTo_AndAppearsInDelegatedInbox()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var (okSub, _, inst) = await svc.SubmitAsync(new SubmitApprovalReq(
                DocType: "KIEM_KE",
                DocId: "DOC-KK-502",
                DocCode: "KK-2026-502",
                Amount: 19_000_000m), "thukho.hcm");
            Assert.True(okSub);

            var (okDel, _, afterDel) = await svc.DecideAsync(
                inst!.Id,
                new DecideApprovalReq("Delegate", DelegateTo: "phogiamdoc.kho@vinawms.vn", Comment: "Ủy quyền khi đi công tác"),
                "qlkho.hcm");

            Assert.True(okDel);
            Assert.Equal("PENDING", afterDel!.Status);
            Assert.Equal("phogiamdoc.kho@vinawms.vn", afterDel.DelegatedTo);
            Assert.Contains(afterDel.DecisionLogs, l => l.Decision == "DELEGATE");

            var inboxObj = await svc.GetInboxAsync("delegated", "phogiamdoc.kho@vinawms.vn", ["QL Kho vận"]);
            var json = JsonSerializer.SerializeToElement(inboxObj, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var items = json.GetProperty("items").EnumerateArray().ToList();
            Assert.Contains(items, i => i.GetProperty("docCode").GetString() == "KK-2026-502");
        }
    }

    [Fact]
    public async Task EscalateOverdue_EscalatesTimedOutInstancesAndLogsDecision()
    {
        var (db, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var (okSub, _, inst) = await svc.SubmitAsync(new SubmitApprovalReq(
                DocType: "PNK",
                DocId: "DOC-PN-503",
                DocCode: "PN-2026-503",
                Amount: 85_000_000m), "thukho.hn");
            Assert.True(okSub);

            var entity = await db.ApprovalInstances.FirstAsync(i => i.Id == inst!.Id);
            entity.DueAtUtc = DateTime.UtcNow.AddHours(-3);
            await db.SaveChangesAsync();

            var (escCount, escItems) = await svc.EscalateOverdueAsync("sla-watchdog");
            Assert.True(escCount >= 1);
            var target = escItems.First(i => i.Id == inst!.Id);
            Assert.Equal("Kế toán trưởng", target.CurrentStepRole);
            Assert.True(target.EscalatedCount >= 1);
            Assert.Contains(target.DecisionLogs, l => l.Decision == "ESCALATE");
        }
    }

    [Fact]
    public async Task HttpApi_ApprovalMatrixAndReplenishmentEndpoints_WorkEndToEnd()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var fefoDbPath = Path.Combine(Path.GetTempPath(), $"miniwms_apr_{Guid.NewGuid():N}.db");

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
        builder.Services.AddScoped<IApprovalMatrixService, ApprovalMatrixService>();
        builder.Services.AddControllers(o => o.Filters.Add(new AuthorizeFilter(requireAuthPolicy)))
            .AddApplicationPart(typeof(ApprovalMatrixController).Assembly);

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
            var guestRes = await guest.GetAsync("/api/v1/approval-matrix/rules");
            Assert.Equal(HttpStatusCode.Unauthorized, guestRes.StatusCode);

            // GET rules
            var rulesRes = await client.GetFromJsonAsync<JsonElement>("/api/v1/approval-matrix/rules");
            Assert.True(rulesRes.GetProperty("items").GetArrayLength() >= 6);

            // POST + PUT rule
            var createRuleRes = await client.PostAsJsonAsync("/api/v1/approval-matrix/rules", new
            {
                docType = "PNK",
                ruleName = "Test Rule 500M",
                minAmount = 500_000_000m,
                isActive = true,
                steps = new[]
                {
                    new { level = 1, role = "QL Kho vận", timeoutHours = 6, escalateToRole = "Giám đốc" },
                    new { level = 2, role = "Giám đốc", timeoutHours = 12, escalateToRole = "Ban Tổng Giám đốc" }
                }
            });
            createRuleRes.EnsureSuccessStatusCode();
            var createdRuleJson = await createRuleRes.Content.ReadFromJsonAsync<JsonElement>();
            var ruleId = createdRuleJson.GetProperty("rule").GetProperty("id").GetInt32();

            var updRuleRes = await client.PutAsJsonAsync($"/api/v1/approval-matrix/rules/{ruleId}", new
            {
                docType = "PNK",
                ruleName = "Test Rule 500M Updated",
                minAmount = 500_000_000m,
                isActive = true,
                steps = new[]
                {
                    new { level = 1, role = "QL Kho vận", timeoutHours = 4, escalateToRole = "Giám đốc" }
                }
            });
            updRuleRes.EnsureSuccessStatusCode();

            // Submit + Decide + Inbox + Escalate
            var subRes = await client.PostAsJsonAsync("/api/v1/approvals/submit", new
            {
                docType = "PNK",
                docId = "9001",
                docCode = "PN-HTTP-9001",
                amount = 65_000_000m
            });
            subRes.EnsureSuccessStatusCode();
            var subJson = await subRes.Content.ReadFromJsonAsync<JsonElement>();
            var instId = subJson.GetProperty("instance").GetProperty("id").GetInt32();

            var inboxRes = await client.GetFromJsonAsync<JsonElement>("/api/v1/approvals/inbox?scope=pending_me");
            Assert.True(inboxRes.GetProperty("items").GetArrayLength() >= 1);

            var dec1 = await client.PostAsJsonAsync($"/api/v1/approvals/{instId}/decide", new { action = "Approve", comment = "OK L1" });
            dec1.EnsureSuccessStatusCode();
            var dec2 = await client.PostAsJsonAsync($"/api/v1/approvals/{instId}/decide", new { action = "Approve", comment = "OK L2" });
            dec2.EnsureSuccessStatusCode();
            var dec2Json = await dec2.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("APPROVED", dec2Json.GetProperty("instance").GetProperty("status").GetString());

            var escRes = await client.PostAsync("/api/v1/approvals/escalate-overdue", null);
            escRes.EnsureSuccessStatusCode();

            // Replenishment plan + receipt draft
            var planRes = await client.GetFromJsonAsync<JsonElement>("/api/v1/replenishment/plan");
            Assert.True(planRes.TryGetProperty("summary", out _));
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
