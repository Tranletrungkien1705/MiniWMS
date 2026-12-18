using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniWMS.Data;
using MiniWMS.Endpoints;
using MiniWMS.Models;
using MiniWMS.Services;
using Serilog;
using VinaCore.Core;
using VinaCore.Core.Auth;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;   // giá»¯ claim gá»‘c (role/name/tenant) tá»« MiniSSO
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
FleetObs.ConfigureLogger("miniwms");

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.WebHost.UseUrls($"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8080"}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=miniwms.db";
var usePostgres = DbUtil.IsPostgres(conn);
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddScoped<ITenantContext, TenantContext>();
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
builder.Services.AddScoped<IAuditTrailService, AuditTrailService>();
builder.Services.AddScoped<ILotGenealogyService, LotGenealogyService>();
builder.Services.AddScoped<WmsExportService>();
builder.Services.AddHostedService<MediaGarbageCollectorService>();
builder.Services.AddSingleton(new CycleCountFefoStore(usePostgres ? DbUtil.ToNpgsql(conn) : conn));
builder.Services.AddMiniWmsVinaPlatform(conn);
builder.Services.Configure<ForwardedHeadersOptions>(opts =>
{
    opts.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    opts.KnownNetworks.Clear();
    opts.KnownProxies.Clear();
});
builder.Services.AddHttpClient();   // gá»i MiniTrace khi ghi sá»• phiáº¿u
// SSO chung: tin token do MiniSSO cáº¥p (OIDC RS256). Authority tá»± náº¡p discovery + JWKS.
var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY")?.TrimEnd('/')
    ?? throw new InvalidOperationException("Thiáº¿u biáº¿n mĂ´i trÆ°á»ng báº¯t buá»™c SSO_AUTHORITY (URL MiniSSO).");
var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? string.Empty;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = ssoAuthority;
    o.RequireHttpsMetadata = ssoAuthority.StartsWith("https");
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = ssoAuthority,
        ValidateAudience = false, ValidateLifetime = true, NameClaimType = "name", RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken))
                ctx.Token = cookieToken;
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization(o =>
{
    // Máº·c Ä‘á»‹nh khĂ³a toĂ n bá»™ endpoint; chá»‰ AllowAnonymous tÆ°á»ng minh Ä‘Æ°á»£c má»Ÿ.
    o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});
builder.Services.AddFleetObs();
builder.Services.AddControllers(o =>
{
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter(
        new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
});

var app = builder.Build();

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger)
{
    using var scope = services.CreateScope();
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    logger.LogInformation("Khá»Ÿi táº¡o cÆ¡ sá»Ÿ dá»¯ liá»‡u MiniWMS hoĂ n táº¥t.");
}

if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    await InitializeDatabaseAsync(app.Services, app.Logger);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lá»—i khi seed dá»¯ liá»‡u PostgreSQL trĂªn ná»n (láº§n {Attempt}/2).", attempt);
                    if (attempt < 2)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(3));
                    }
                }
            }
        });
    });
}
else
{
    await InitializeDatabaseAsync(app.Services, app.Logger);
}

app.UseForwardedHeaders();
app.UseFleetObs();
FleetObs.ReportLicense(ssoAuthority, "miniwms");
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();   // static cháº¡y trÆ°á»›c UseAuthorization â†’ khĂ´ng bá»‹ FallbackPolicy cháº·n 401
app.UseVinaSsoSilentRefresh();
app.UseAuthentication();
app.UseAuthorization();

// SSO chung: endpoint xĂ¡c thá»±c báº±ng token MiniSSO (Ä‘Äƒng nháº­p 1 láº§n dĂ¹ng chung fleet).
app.MapGet("/api/whoami", (ClaimsPrincipal u) => Results.Ok(new
{
    app = "miniwms",
    sub = u.FindFirst("sub")?.Value, name = u.Identity?.Name ?? u.FindFirst("name")?.Value,
    email = u.FindFirst("email")?.Value, tenant = u.FindFirst("tenant")?.Value,
    roles = u.FindAll("role").Select(c => c.Value)
})).RequireAuthorization();

app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
    o.LegacyPasswordClientSecret = ssoClientSecret;
});

app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/healthz"))
    {
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        if (!string.IsNullOrWhiteSpace(key))
        {
            using var lookup = app.Services.CreateScope();
            var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
            var org = await ldb.Orgs.FirstOrDefaultAsync(o => o.ApiKey == key);
            if (org != null) ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
        }
    }
    await next();
});

app.MapGet("/healthz", () => "ok").AllowAnonymous();
app.MapGet("/health", () => "ok").AllowAnonymous();

// API tá»“n kho (MiniDMS kiá»ƒm tra tá»“n trÆ°á»›c khi bĂ¡n)
app.MapGet("/api/balance", async (int? warehouseId, IWmsService svc) =>
    Results.Ok((await svc.BalancesAsync(warehouseId)).Select(b => new { b.Warehouse, b.ProductCode, b.ProductName, b.Uom, b.Qty })));

// API tĂ­ch há»£p: MiniDMS giao Ä‘Æ¡n â†’ xuáº¥t kho theo mĂ£ SP (chung mĂ£ danh má»¥c PIM). Best-effort.
app.MapPost("/api/ext/issue", async (HttpContext http, IssueDto dto, IWmsService svc, MiniWMS.Data.AppDbContext db) =>
{
    // Báº¯t buá»™c: ngÆ°á»i dĂ¹ng Ä‘Ă£ xĂ¡c thá»±c HOáº¶C X-Api-Key há»£p lá»‡ khá»›p Org trong DB (tuyá»‡t Ä‘á»‘i khĂ´ng má»Ÿ áº©n danh).
    if (http.User.Identity?.IsAuthenticated != true)
    {
        var apiKey = http.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(apiKey) || !await db.Orgs.IgnoreQueryFilters().AnyAsync(o => o.ApiKey == apiKey))
            return Results.Json(new { ok = false, error = "YĂªu cáº§u xĂ¡c thá»±c hoáº·c X-Api-Key há»£p lá»‡." }, statusCode: 401);
    }
    var wh = await db.Warehouses.OrderBy(w => w.Id).FirstOrDefaultAsync();
    if (wh == null) return Results.BadRequest(new { ok = false, error = "ChÆ°a cĂ³ kho." });
    var lines = new List<(int, int, decimal, string?)>();
    var missing = new List<string>();
    foreach (var l in dto.Lines ?? [])
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Code == l.Code);
        if (p != null && l.Qty > 0) lines.Add((p.Id, l.Qty, p.SalePrice, dto.RefNo));
        else if (p == null) missing.Add(l.Code);
    }
    if (lines.Count == 0) return Results.Ok(new { ok = false, msg = "KhĂ´ng máº·t hĂ ng nĂ o khá»›p mĂ£ trong WMS.", missing });
    var doc = new MiniWMS.Models.StockDoc { Type = MiniWMS.Models.DocType.Out, FromWarehouseId = wh.Id, PartnerName = dto.PartnerName, RefNo = dto.RefNo, Note = "Xuáº¥t bĂ¡n (MiniDMS)" };
    var id = await svc.CreateDocAsync(doc, lines);
    var (posted, msg) = await svc.PostDocAsync(id);
    var d = await svc.GetDocAsync(id);
    return Results.Ok(new { ok = posted, docCode = d!.Code, posted, msg, traceCode = d.TraceCode, warehouse = wh.Name, missing });
});

app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cáº§n Name." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "wms_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org); await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey });
});

// Import kho tháº­t tá»« DB nguá»“n (dedupe theo Code)
app.MapPost("/api/import/warehouses", async (List<ImportWhDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "KhĂ´ng cĂ³ dá»¯ liá»‡u." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId;
    var existCodes = db.Warehouses.Where(w => w.OrgId == orgId).Select(w => w.Code).ToHashSet();
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.Code)) { skipped++; continue; }
        if (existCodes.Contains(row.Code.Trim())) { skipped++; continue; }
        db.Warehouses.Add(new Warehouse { OrgId = orgId, Code = row.Code.Trim(), Name = row.Name?.Trim() ?? row.Code.Trim(), Address = row.Address, Keeper = row.Keeper });
        existCodes.Add(row.Code.Trim()); added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
});

// Import váº­t tÆ°/phá»¥ tĂ¹ng tháº­t tá»« DB nguá»“n (dedupe theo Code)
app.MapPost("/api/import/products", async (List<ImportProductDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "KhĂ´ng cĂ³ dá»¯ liá»‡u." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId;
    var existCodes = db.Products.Where(p => p.OrgId == orgId).Select(p => p.Code).ToHashSet();
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.Code)) { skipped++; continue; }
        var code = row.Code.Trim();
        if (existCodes.Contains(code)) { skipped++; continue; }
        db.Products.Add(new Product
        {
            OrgId = orgId, Code = code, Name = row.Name?.Trim() ?? code,
            Uom = row.Uom?.Trim() ?? "cĂ¡i", Category = row.Category,
            CostPrice = row.CostPrice, SalePrice = row.SalePrice,
            MinStock = row.MinStock, MaxStock = row.MaxStock
        });
        existCodes.Add(code); added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
});

app.MapExportEndpoints();
app.MapMasterCatalogEndpoints();
app.MapCycleCountFefoEndpoints();
app.UseVinaCorePlatform();
app.MapControllers();
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();

record RegisterOrgDto(string Name);
record IssueDto(string? RefNo, string? PartnerName, List<IssueLine>? Lines);
record IssueLine(string Code, int Qty);
record ImportWhDto(string? Code, string? Name, string? Address, string? Keeper);
record ImportProductDto(string? Code, string? Name, string? Uom, string? Category, decimal CostPrice, decimal SalePrice, int MinStock, int MaxStock);
