using System.Net;
using System.Net.Http.Json;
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
using VinaCore.Core;
using Xunit;

namespace MiniWMS.Tests;

public sealed class WmsCopilotAndConsentTests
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

    private static async Task<(WebApplication app, HttpClient client, SqliteConnection efConn, string dbPath)> StartServerAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"miniwms_vc_{Guid.NewGuid():N}.db");
        var efConn = new SqliteConnection("DataSource=:memory:");
        await efConn.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(efConn));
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
        builder.Services.AddMiniWmsVinaPlatform($"Data Source={dbPath}");
        builder.Services.AddControllers().AddApplicationPart(typeof(Wave9ApiController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        app.MapExportEndpoints();
        app.MapMasterCatalogEndpoints();
        app.UseVinaCorePlatform();
        app.MapControllers();
        await app.StartAsync();

        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
        return (app, new HttpClient(handler) { BaseAddress = new Uri(addr) }, efConn, dbPath);
    }

    private static async Task CleanupAsync(WebApplication app, HttpClient client, SqliteConnection efConn, string dbPath)
    {
        client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
        await efConn.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
    }

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void CauHinhKhoaPhien()
    {
        Environment.SetEnvironmentVariable(WmsActorAuth.SecretName, "khoa-chi-dung-trong-test");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development"); // tài khoản mẫu chỉ đăng nhập được ở máy phát triển
    }

    [Theory]
    [InlineData("Production", null, null, false)]
    [InlineData(null, null, null, false)]
    [InlineData("Production", null, "Data Source=/data/app.db", false)]
    [InlineData("Production", "khoa-rieng", null, true)]
    [InlineData("Production", null, "Host=db;Username=u;Password=x1", true)]
    [InlineData("Production", null, "postgres://u:x1@db/app", true)]
    [InlineData("Development", null, null, true)]
    public void KhoaPhien_NgoaiMayPhatTrien_KhongDungKhoaVietSan(string? moiTruong, string? khoa, string? ketNoi, bool co) =>
        Assert.Equal(co, WmsActorAuth.ResolveKey(ten => ten switch { "ASPNETCORE_ENVIRONMENT" => moiTruong, WmsActorAuth.SecretName => khoa, "DATABASE_URL" => ketNoi, _ => null }) is not null);

    [Fact]
    public void ThieuKhoaPhien_KhongCapCookie()
    {
        // Các biến này có thể có sẵn trên máy chạy test nên tạm bỏ hết.
        string[] ten = [WmsActorAuth.SecretName, "CONNECTION_STRING", "DATABASE_URL", "ASPNETCORE_ENVIRONMENT", "DOTNET_ENVIRONMENT"];
        var cu = ten.Select(Environment.GetEnvironmentVariable).ToArray();
        try
        {
            foreach (var t in ten) Environment.SetEnvironmentVariable(t, null);
            var http = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            Assert.False(WmsActorAuth.IssueCookie(http.Response, "u1", null, "U1", ["Admin"]));
            Assert.False(http.Response.Headers.ContainsKey("Set-Cookie"));
        }
        finally
        {
            for (var i = 0; i < ten.Length; i++) Environment.SetEnvironmentVariable(ten[i], cu[i]);
        }
    }

    [Fact]
    public async Task ConsentEndpoints_Policy_And_Accept400And200_Work()
    {
        var (app, client, efConn, dbPath) = await StartServerAsync();
        try
        {
            var policyRes = await client.GetAsync("/api/v1/consent/policy");
            Assert.Equal(HttpStatusCode.OK, policyRes.StatusCode);
            var policyJson = JsonDocument.Parse(await policyRes.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("2026.1", policyJson.GetProperty("policyVersion").GetString());

            var badRes = await client.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                userId = "thukho@wms.vn",
                email = "thukho@wms.vn",
                fullName = "Nguyễn Văn Kho",
                systemCode = "MiniWMS",
                consentProfileAndLogin = false,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);

            var okRes = await client.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                userId = "thukho@wms.vn",
                email = "thukho@wms.vn",
                fullName = "Nguyễn Văn Kho",
                systemCode = "MiniWMS",
                consentProfileAndLogin = true,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
            var saved = JsonDocument.Parse(await okRes.Content.ReadAsStringAsync()).RootElement;
            Assert.True(saved.GetProperty("consentProfileAndLogin").GetBoolean());
            Assert.True(saved.GetProperty("consentPreferencesAndAiHistory").GetBoolean());
        }
        finally
        {
            await CleanupAsync(app, client, efConn, dbPath);
        }
    }

    [Fact]
    public async Task WmsCopilot_EnforcesRbac_ExecutesRealDbTools_And_ConfirmsBeforeWrite()
    {
        var (app, guestClient, efConn, dbPath) = await StartServerAsync();
        try
        {
            // 1. Unauthenticated Guest -> empty allowedTools & 401 Unauthorized on chat
            var guestMetaRes = await guestClient.GetAsync("/api/v1/copilot/meta");
            Assert.Equal(HttpStatusCode.OK, guestMetaRes.StatusCode);
            var guestMeta = JsonDocument.Parse(await guestMetaRes.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("WmsCopilot", guestMeta.GetProperty("persona").GetProperty("botName").GetString());
            var guestTools = guestMeta.GetProperty("allowedTools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToList();
            Assert.Empty(guestTools);

            var rbacBlock = await guestClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo phiếu nhập kho nháp 5 cái" });
            Assert.Equal(HttpStatusCode.Unauthorized, rbacBlock.StatusCode);

            // 2. Login as seeded warehouse manager/admin kien.nguyen@hyundai.vn
            var addr = guestClient.BaseAddress!;
            var authHandler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
            using var authClient = new HttpClient(authHandler) { BaseAddress = addr };
            var loginRes = await authClient.PostAsJsonAsync("/api/v1/account/login", new
            {
                userCodeLogin = "kien.nguyen@hyundai.vn",
                passwordLogin = "Skycic@123",
                rememberMe = true
            });
            Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

            var authMetaRes = await authClient.GetAsync("/api/v1/copilot/meta");
            Assert.Equal(HttpStatusCode.OK, authMetaRes.StatusCode);
            var authTools = JsonDocument.Parse(await authMetaRes.Content.ReadAsStringAsync()).RootElement
                .GetProperty("allowedTools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToList();
            Assert.Equal(4, authTools.Count);

            // Read tools against real DB
            var fefoRes = await authClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kiểm tra tồn kho FEFO" });
            Assert.Equal(HttpStatusCode.OK, fefoRes.StatusCode);
            Assert.Equal("check_stock_fefo", JsonDocument.Parse(await fefoRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            var lowRes = await authClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Cảnh báo hàng tồn thấp dưới định mức" });
            Assert.Equal(HttpStatusCode.OK, lowRes.StatusCode);
            Assert.Equal("list_low_stock_alerts", JsonDocument.Parse(await lowRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            // Confirm-Before-Write for create_stock_receipt_draft
            int countBefore;
            using (var scope = app.Services.CreateScope())
            {
                countBefore = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Docs.CountAsync();
            }

            var draftChat = await authClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo phiếu nhập kho nháp 7 cái" });
            Assert.Equal(HttpStatusCode.OK, draftChat.StatusCode);
            var draftJson = JsonDocument.Parse(await draftChat.Content.ReadAsStringAsync()).RootElement;
            var actionId = draftJson.GetProperty("pendingAction").GetProperty("actionId").GetString();
            Assert.False(string.IsNullOrWhiteSpace(actionId));

            // Still unchanged in DB before Confirm!
            using (var scope = app.Services.CreateScope())
            {
                Assert.Equal(countBefore, await scope.ServiceProvider.GetRequiredService<AppDbContext>().Docs.CountAsync());
            }

            // Guest cannot hijack/confirm another user's pending action (401 Unauthorized)
            var hijackRes = await guestClient.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
            Assert.Equal(HttpStatusCode.Unauthorized, hijackRes.StatusCode);

            // Owner confirms -> real StockDoc persisted in DB
            var confirmRes = await authClient.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
            Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);
            var confirmJson = JsonDocument.Parse(await confirmRes.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("create_stock_receipt_draft", confirmJson.GetProperty("toolExecuted").GetString());
            var createdCode = confirmJson.GetProperty("entityCode").GetString();
            Assert.False(string.IsNullOrWhiteSpace(createdCode));

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                Assert.Equal(countBefore + 1, await db.Docs.CountAsync());
                Assert.True(await db.Docs.AnyAsync(d => d.Code == createdCode));
            }
        }
        finally
        {
            await CleanupAsync(app, guestClient, efConn, dbPath);
        }
    }
}
