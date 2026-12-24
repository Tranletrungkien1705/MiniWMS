using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>Người tự đăng ký MiniSSO (vai User) không lấy được quyền kho, mã băm hay mật khẩu của ai.</summary>
[Collection("VinaProcessEnvironment")] // đổi biến môi trường của cả tiến trình
public class RegisterEscalationTests : IAsyncLifetime
{
    private const string Issuer = "http://sso.invalid";
    private const string Existing = "kien.nguyen@hyundai.vn";
    private const string Stranger = "nguoi.la@ngoai.vn";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("khoa-ky-chi-dung-trong-bai-kiem-tra-32"));
    private static readonly string[] Names = ["ASPNETCORE_ENVIRONMENT", "CONNECTION_STRING", "SSO_AUTHORITY", WmsActorAuth.SecretName];
    private readonly string?[] _old = Names.Select(Environment.GetEnvironmentVariable).ToArray();
    private WebApplicationFactory<TenantContext> _factory = null!;

    public Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={Path.Combine(Path.GetTempPath(), $"miniwms_dk_{Guid.NewGuid():N}.db")}");
        Environment.SetEnvironmentVariable("SSO_AUTHORITY", Issuer);
        Environment.SetEnvironmentVariable(WmsActorAuth.SecretName, "khoa-chi-dung-trong-test");
        _factory = new WebApplicationFactory<TenantContext>().WithWebHostBuilder(b => b.UseEnvironment("Production")
            .ConfigureServices(s => s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
            {
                o.Authority = null;
                o.Configuration = null;
                o.ConfigurationManager = null;
                o.TokenValidationParameters = new TokenValidationParameters { ValidIssuer = Issuer, ValidateAudience = false, IssuerSigningKey = Key, NameClaimType = "name", RoleClaimType = "role" };
            })));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], _old[i]);
    }

    [Fact]
    public async Task VaiUser_DangKyRoiDangNhap_KhongLayDuocQuyenKho()
    {
        using var user = Client("User");
        var before = await UsersAsync();
        Assert.Equal(HttpStatusCode.OK, (await user.PostAsJsonAsync("/api/v1/account/register", Registration(Stranger, "0311222333"))).StatusCode);

        var login = await LoginAsync(user);
        var chat = "chưa có phiên kho";
        if (login.Headers.TryGetValues("Set-Cookie", out var cookies)) // chỉ mang phiên kho, không kèm phiên MiniSSO
        {
            using var session = _factory.CreateClient();
            session.DefaultRequestHeaders.Add("Cookie", cookies.First().Split(';')[0]);
            var res = await session.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo phiếu nhập kho nháp 5 cái" });
            chat = $"{(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}";
            using var both = Client("User");
            both.DefaultRequestHeaders.Add("Cookie", cookies.First().Split(';')[0]);
            var res2 = await both.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo phiếu nhập kho nháp 5 cái" });
            var res3 = await both.PutAsJsonAsync("/api/v1/master/sys-users/" + Existing, new { flagActive = false });
            chat += $"\nkèm phiên User: {(int)res2.StatusCode} {await res2.Content.ReadAsStringAsync()}\nsửa tài khoản người khác: {(int)res3.StatusCode}";
        }
        Assert.False(login.Headers.Contains("Set-Cookie"), "đăng ký xong được cấp ngay cookie kho\ntrợ lý kho: " + chat);
        Assert.False(login.IsSuccessStatusCode, $"đăng nhập: {await login.Content.ReadAsStringAsync()}\ntrợ lý kho: {chat}");

        var created = Assert.Single((await UsersAsync()).ExceptBy(before.Select(u => u.UserCode), u => u.UserCode));
        Assert.False(created.FlagActive);
        Assert.Equal(("0", "0", "0"), (created.FlagSysAdmin, created.FlagNNTAdmin, created.FlagDLAdmin));
        Assert.Null(created.Position);
        Assert.Null(created.DepartmentCode);
        using (var scope = _factory.Services.CreateScope())
            Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().SysUserInGroups.AnyAsync(g => g.UserCode == Stranger));

        // người đăng ký cầm mã kích hoạt của chính mình cũng không tự bật được
        var activate = await user.PostAsync($"/api/v1/w5/register/active-account?uuid={created.Uuid}&networkid={created.NetworkID}", null);
        Assert.Equal(HttpStatusCode.Forbidden, activate.StatusCode);
        Assert.False((await UsersAsync()).Single(u => u.UserCode == Stranger).FlagActive);

        // quản trị viên phải chọn vai lúc bật, sau đó mới vào được
        using var admin = Client("Admin");
        foreach (var path in new[] { "/api/v1/master/sys-users/", "/api/v1/sys-users/" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(path + Stranger, new { flagActive = true })).StatusCode);
        var pending = await LoginAsync(user);
        Assert.False(pending.IsSuccessStatusCode || pending.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/v1/master/sys-users/" + Stranger, new { flagActive = true, departmentCode = "KT" })).StatusCode);
        var ok = await LoginAsync(user);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("Kế toán", Assert.Single((await ok.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("roles").EnumerateArray()).GetString());
    }

    [Fact]
    public async Task KhachVaVaiUser_KhongGhiDeTaiKhoanDaCo_KhongDoiMatKhauNguoiKhac()
    {
        using var user = Client("User");
        using var guest = _factory.CreateClient();
        await SetPasswordAsync(Existing, "Mat-khau-goc-9");
        var before = await SnapshotAsync();

        foreach (var code in new[] { Existing, Existing.ToUpperInvariant() })
            Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsJsonAsync("/api/v1/account/register", Registration(code, "0311222444"))).StatusCode);

        foreach (var (client, status) in new[] { (guest, HttpStatusCode.Unauthorized), (user, HttpStatusCode.Forbidden) })
        {
            Assert.Equal(status, (await client.PostAsJsonAsync("/api/v1/sys-users/change-password-tb", new { userCode = Existing, passNew = "Ke-gian-99", confPass = "Ke-gian-99" })).StatusCode);
            Assert.Equal(status, (await client.PostAsJsonAsync("/api/v1/account/reset", new { userCode = Existing, newPassword = "Ke-gian-99", confirmPassword = "Ke-gian-99" })).StatusCode);
            Assert.Equal(status, (await client.PostAsJsonAsync("/api/v1/account/forget", new { email = Existing, mst = "0100100100", newPassword = "Ke-gian-99" })).StatusCode);
        }

        // quên mật khẩu: cùng một câu dù tài khoản có hay không, không đổi gì
        using var admin = Client("Admin");
        var real = await (await admin.PostAsJsonAsync("/api/v1/account/forget", new { email = Existing, mst = "0100100100", newPassword = "Ke-gian-99" })).Content.ReadAsStringAsync();
        var fake = await (await admin.PostAsJsonAsync("/api/v1/account/forget", new { email = "khong.co@ngoai.vn", mst = "0100100100" })).Content.ReadAsStringAsync();
        Assert.Equal(fake, real);
        Assert.Equal(before, await SnapshotAsync());
    }

    [Fact]
    public async Task MaBamVaMaXacNhan_KhongCoTrongPhanHoiNao()
    {
        const string code = "MA-XAC-NHAN-BI-MAT-77";
        await SetPasswordAsync(Existing, "Mat-khau-goc-9", code);
        var secrets = (await UsersAsync()).SelectMany(u => new[] { u.UserPasswordHash, u.UserPassword, u.VerificationCode }).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
        Assert.Contains(code, secrets);

        // Quét mọi đường đọc không tham số của app, cộng các đường theo mã: thêm đường mới lộ mã băm thì bài này hỏng.
        using var admin = Client("Admin");
        var paths = _factory.Services.GetServices<Microsoft.AspNetCore.Routing.EndpointDataSource>().SelectMany(d => d.Endpoints).OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()?.HttpMethods.Contains("GET") == true)
            .Select(e => "/" + e.RoutePattern.RawText!.TrimStart('/')).Where(p => p.StartsWith("/api/") && !p.Contains('{')).Distinct().ToList();
        Assert.Contains("/api/v1/sys-users-tb", paths);
        paths.AddRange([$"/api/v1/sys-users/{Existing}", "/api/v1/master/sys-users?pageSize=500", $"/api/v1/master/sys-users/{Existing}", "/api/v1/audit-trail?pageSize=500", "/api/v1/sys-groups/SYS_ADMIN"]);
        var leaks = new List<string>();
        foreach (var path in paths)
        {
            using var res = await admin.GetAsync(path);
            await CheckAsync(path, res);
        }
        await CheckAsync("PUT sys-users", await admin.PutAsJsonAsync($"/api/v1/sys-users/{Existing}", new { phoneNo = "0901000999" }));
        await CheckAsync("trợ lý", await admin.PostAsJsonAsync("/api/v1/copilot/chat", new { message = $"Xem người dùng {Existing}" }));
        Assert.True(leaks.Count == 0, "Lộ mã băm hoặc mã xác nhận: " + string.Join(", ", leaks));

        async Task CheckAsync(string name, HttpResponseMessage res)
        {
            var body = await res.Content.ReadAsStringAsync();
            if (secrets.Any(s => body.Contains(s!)) || body.Contains("\"userPasswordHash\"", StringComparison.OrdinalIgnoreCase)) leaks.Add(name);
        }
    }

    [Fact]
    public async Task VaiUser_DocTaiKhoan_KhongThayMaBam()
    {
        const string code = "MA-XAC-NHAN-BI-MAT-78";
        await SetPasswordAsync(Existing, "Mat-khau-goc-9", code);
        var hash = Seeder.HashPassword("Mat-khau-goc-9");
        using var user = Client("User");
        using var guest = _factory.CreateClient();
        var seen = new List<string>();
        foreach (var (name, client) in new[] { ("khách", guest), ("User", user) })
            foreach (var path in new[] { "/api/v1/sys-users-tb", "/api/v1/sys-users/" + Existing })
            {
                using var res = await client.GetAsync(path);
                var body = await res.Content.ReadAsStringAsync();
                seen.Add($"{name} {path}: {(int)res.StatusCode}, mã băm {(body.Contains(hash) ? "LỘ" : "không")}, mã xác nhận {(body.Contains(code) ? "LỘ" : "không")}");
            }
        Assert.True(seen.All(x => !x.Contains("LỘ")), string.Join("\n", seen));
    }

    [Fact]
    public async Task KhoiDongLai_GiuMatKhauQuyenVaTrangThaiKhoa()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = await db.SysUsers.ToListAsync();
        Assert.All(users, u => Assert.False(u.UserPassword == TurboBWave4Seeder.HashPassword("123456") || u.UserPasswordHash == Seeder.HashPassword("123456"), u.UserCode));
        var admins = users.Where(u => u.FlagSysAdmin == "1").ToList();
        Assert.True(admins.Count >= 4);
        foreach (var a in admins)
        {
            a.UserPasswordHash = Seeder.HashPassword("Mat-khau-da-doi-" + a.Id);
            a.FlagActive = false;
            a.FlagSysAdmin = a.FlagNNTAdmin = "0";
        }
        db.SysUserInGroups.RemoveRange(await db.SysUserInGroups.Where(g => g.GroupCode == "SYS_ADMIN" && g.UserCode.Contains("@")).ToListAsync());
        await db.SaveChangesAsync();
        var before = await SnapshotAsync();
        var groups = await db.SysUserInGroups.CountAsync();

        await Seeder.SeedAsync(db); // khởi động lại
        Assert.Equal(before, await SnapshotAsync());
        Assert.Equal(groups, await db.SysUserInGroups.CountAsync());
    }

    [Fact]
    public async Task NhapSaiNhieuLan_ChiChanDungDiaChiDo()
    {
        await SetPasswordAsync(Existing, "Mat-khau-goc-9");
        async Task<HttpResponseMessage> Login(string ip, string password, string code = Existing)
        {
            using var c = Client("User");
            c.DefaultRequestHeaders.Add("CF-Connecting-IP", ip);
            return await c.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = code, passwordLogin = password });
        }

        for (var i = 0; i < 5; i++) Assert.False((await Login("203.0.113.7", "sai-" + i)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login("203.0.113.7", "Mat-khau-goc-9")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login("203.0.113.8", "Mat-khau-goc-9")).StatusCode); // chủ tài khoản ở nơi khác vẫn vào được

        for (var i = 0; i < 30; i++) await Login("203.0.113.9", "sai", $"ma-do-{i}@ngoai.vn");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login("203.0.113.9", "Mat-khau-goc-9")).StatusCode);

        // đường đổi mật khẩu cũng không được dùng để dò
        using var guess = Client("User");
        guess.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.10");
        Task<HttpResponseMessage> Change(string old) => guess.PostAsJsonAsync("/api/v1/sys-users/change-password", new { userCode = Existing, oldPassword = old, newPassword = "Ke-gian-99", confirmPassword = "Ke-gian-99" });
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.BadRequest, (await Change("sai-mat-khau-" + i)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Change("Mat-khau-goc-9")).StatusCode);
    }

    private static object Registration(string email, string mst) => new
    {
        nntFullName = "Công ty Người Lạ", mst, nntAddress = "Hà Nội", presentBy = "A", nntPosition = "Quản lý Thủ kho trưởng", contactName = "B", contactPhone = "0901",
        contactEmail = email, userPassword = "Mat-khau-la-9", confirmPassword = "Mat-khau-la-9", verificationCode = "111",
        flagSysAdmin = "1", flagNNTAdmin = "1", flagActive = true, departmentCode = "KHO", position = "Quản lý Thủ kho", roles = new[] { "Admin" }, groupCode = "SYS_ADMIN"
    };

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client) => client.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = Stranger, passwordLogin = "Mat-khau-la-9" });

    private async Task<string> SnapshotAsync() => string.Join("\n", (await UsersAsync()).Select(u =>
        string.Join("|", u.UserCode, u.UserPasswordHash, u.UserPassword, u.VerificationCode, u.FlagActive, u.FlagSysAdmin, u.FlagNNTAdmin, u.FlagDLAdmin, u.Position, u.DepartmentCode, u.EMail, u.Mst)));

    private async Task<List<SysUser>> UsersAsync()
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().SysUsers.IgnoreQueryFilters().AsNoTracking().OrderBy(u => u.Id).ToListAsync();
    }

    private async Task SetPasswordAsync(string userCode, string password, string? verificationCode = null)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = await db.SysUsers.FirstAsync(x => x.UserCode == userCode);
        u.UserPasswordHash = Seeder.HashPassword(password);
        u.VerificationCode = verificationCode;
        await db.SaveChangesAsync();
    }

    private HttpClient Client(string role)
    {
        var token = new JwtSecurityToken(Issuer, claims: [new Claim("sub", "sso-" + role), new Claim("name", "Người dùng SSO"), new Claim("role", role)],
            expires: DateTime.UtcNow.AddHours(1), signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }
}
