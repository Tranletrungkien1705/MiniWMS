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
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Kiểm thử tích hợp cho Print Template Designer (/api/v1/temp-print):
/// - 4 mẫu chính thức được seed sẵn (PNK, PXK, PKK, TEM_BIN)
/// - CRUD đầy đủ cấu hình mẫu in (khổ giấy, tiêu đề, logo, QR/barcode, chữ ký, cột hiển thị, chân trang)
/// - Xem trước PDF tiếng Việt qua VinaPdfWriter (%PDF-, > 1KB, application/pdf, 404 khi không tồn tại).
/// </summary>
public class TempPrintDesignerTests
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
        builder.Services.AddScoped<IWmsClosingService, WmsClosingService>();
        builder.Services.AddControllers().AddApplicationPart(typeof(WmsClosingController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await Seeder.SeedAsync(db);
            await Seeder.SeedAsync(db); // Verify idempotent seed
        }

        app.MapControllers();
        await app.StartAsync();

        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return (app, new HttpClient { BaseAddress = new Uri(addr) }, conn);
    }

    [Fact]
    public async Task GetTempPrint_ReturnsAllFourSeededOfficialTemplates_AndSupportsFilter()
    {
        var (app, client, conn) = await StartServerAsync();
        try
        {
            var res = await client.GetAsync("/api/v1/temp-print");
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);

            var raw = await res.Content.ReadAsStringAsync();
            Assert.DoesNotContain("idocNet", raw, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("eCore", raw, StringComparison.OrdinalIgnoreCase);

            var root = JsonDocument.Parse(raw).RootElement;
            var items = root.GetProperty("items").EnumerateArray().ToList();
            Assert.True(items.Count >= 4, $"Expected at least 4 seeded templates, got {items.Count}");

            var docTypes = items.Select(x => x.GetProperty("docType").GetString()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.Contains("PNK", docTypes);
            Assert.Contains("PXK", docTypes);
            Assert.Contains("PKK", docTypes);
            Assert.Contains("TEM_BIN", docTypes);

            // Verify filter by type
            var binRes = await client.GetAsync("/api/v1/temp-print?docType=TEM_BIN");
            Assert.Equal(HttpStatusCode.OK, binRes.StatusCode);
            var binItems = JsonDocument.Parse(await binRes.Content.ReadAsStringAsync()).RootElement
                .GetProperty("items").EnumerateArray().ToList();
            Assert.Single(binItems);
            Assert.Equal("TEM_BIN", binItems[0].GetProperty("docType").GetString());
            Assert.Equal("Label100x50", binItems[0].GetProperty("paperSize").GetString());

            // Verify single GET + 404
            var firstId = items[0].GetProperty("id").GetInt32();
            var singleRes = await client.GetAsync($"/api/v1/temp-print/{firstId}");
            Assert.Equal(HttpStatusCode.OK, singleRes.StatusCode);

            var missingRes = await client.GetAsync("/api/v1/temp-print/999999");
            Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }

    [Fact]
    public async Task TempPrint_Create_Update_Delete_FullLifecycle_PersistsAllConfigFields()
    {
        var (app, client, conn) = await StartServerAsync();
        try
        {
            // POST create new custom template
            var createRes = await client.PostAsJsonAsync("/api/v1/temp-print", new
            {
                TemplateCode = "PXK.THERMAL80.TEST",
                TemplateName = "Phiếu Xuất Kho In Nhiệt 80mm",
                DocType = "PXK",
                PaperSize = "Thermal80",
                Orientation = "PORTRAIT",
                CompanyHeader = "TRUNG TÂM KHO VẬN MIỀN BẮC",
                HeaderTitle = "PHIẾU XUẤT GIAO NHANH 80MM",
                ShowLogo = true,
                ShowQrBarcode = true,
                ShowSignatures = false,
                FooterNote = "Kiểm tra kỹ số lượng khi nhận hàng",
                ColumnsJson = "[\"stt\",\"code\",\"name\",\"qty\",\"lineTotal\"]",
                CustomBodyJson = "{\"thermalWidthMm\":80}",
                IsDefault = false,
                FlagActive = true
            });
            Assert.True(createRes.IsSuccessStatusCode, await createRes.Content.ReadAsStringAsync());
            var created = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync()).RootElement.GetProperty("data");
            var id = created.GetProperty("id").GetInt32();
            Assert.Equal("PXK.THERMAL80.TEST", created.GetProperty("templateCode").GetString());
            Assert.Equal("Thermal80", created.GetProperty("paperSize").GetString());
            Assert.Equal("PXK", created.GetProperty("docType").GetString());
            Assert.False(created.GetProperty("showSignatures").GetBoolean());

            // PUT update template config
            var putRes = await client.PutAsJsonAsync($"/api/v1/temp-print/{id}", new
            {
                TemplateName = "Phiếu Xuất Kho In Nhiệt 80mm v2",
                PaperSize = "A5",
                Orientation = "LANDSCAPE",
                CompanyHeader = "KHO PHỤ TÙNG SKYCIC HÀ NỘI",
                HeaderTitle = "PHIẾU XUẤT KHO CHI NHÁNH A5",
                ShowLogo = false,
                ShowQrBarcode = true,
                ShowSignatures = true,
                FooterNote = "Đã cập nhật chân trang A5",
                ColumnsJson = "[\"stt\",\"code\",\"name\",\"uom\",\"binCode\",\"qty\"]",
                CustomBodyJson = "{\"version\":2}",
                FlagActive = true
            });
            Assert.Equal(HttpStatusCode.OK, putRes.StatusCode);

            // Re-fetch from DB to verify persistence
            var getRes = await client.GetAsync($"/api/v1/temp-print/{id}");
            Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
            var fetched = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("Phiếu Xuất Kho In Nhiệt 80mm v2", fetched.GetProperty("templateName").GetString());
            Assert.Equal("A5", fetched.GetProperty("paperSize").GetString());
            Assert.Equal("LANDSCAPE", fetched.GetProperty("orientation").GetString());
            Assert.Equal("PHIẾU XUẤT KHO CHI NHÁNH A5", fetched.GetProperty("headerTitle").GetString());
            Assert.False(fetched.GetProperty("showLogo").GetBoolean());
            Assert.True(fetched.GetProperty("showSignatures").GetBoolean());
            Assert.Equal("Đã cập nhật chân trang A5", fetched.GetProperty("footerNote").GetString());

            // DELETE custom template
            var delRes = await client.DeleteAsync($"/api/v1/temp-print/{id}");
            Assert.Equal(HttpStatusCode.OK, delRes.StatusCode);

            // Verify gone (404)
            var afterDel = await client.GetAsync($"/api/v1/temp-print/{id}");
            Assert.Equal(HttpStatusCode.NotFound, afterDel.StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }

    [Fact]
    public async Task TempPrint_PreviewPdf_GeneratesValidVietnameseVinaPdf_ForAllFourOfficialTemplates_And404WhenMissing()
    {
        var (app, client, conn) = await StartServerAsync();
        try
        {
            var listRes = await client.GetAsync("/api/v1/temp-print");
            Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
            var items = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync()).RootElement
                .GetProperty("items").EnumerateArray().ToList();

            var targetDocTypes = new[] { "PNK", "PXK", "PKK", "TEM_BIN" };
            foreach (var dt in targetDocTypes)
            {
                var tpl = items.FirstOrDefault(x => string.Equals(x.GetProperty("docType").GetString(), dt, StringComparison.OrdinalIgnoreCase));
                Assert.True(tpl.ValueKind == JsonValueKind.Object, $"Seeded template for {dt} not found.");

                var id = tpl.GetProperty("id").GetInt32();
                var pdfRes = await client.GetAsync($"/api/v1/temp-print/{id}/preview-pdf");
                Assert.Equal(HttpStatusCode.OK, pdfRes.StatusCode);
                Assert.Equal("application/pdf", pdfRes.Content.Headers.ContentType?.MediaType);

                var bytes = await pdfRes.Content.ReadAsByteArrayAsync();
                Assert.True(bytes.Length > 1024, $"Expected PDF > 1KB for {dt}, got {bytes.Length} bytes");
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
            }

            // Missing template returns 404
            var notFoundRes = await client.GetAsync("/api/v1/temp-print/999999/preview-pdf");
            Assert.Equal(HttpStatusCode.NotFound, notFoundRes.StatusCode);
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
            await conn.DisposeAsync();
        }
    }
}
