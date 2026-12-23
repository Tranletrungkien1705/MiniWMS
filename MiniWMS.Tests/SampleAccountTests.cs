using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using MiniWMS.Data;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>Ở máy chủ thật: tài khoản mẫu không vào được bằng mật khẩu có trong mã nguồn, quản trị viên vào bằng MiniSSO vẫn đặt lại được mật khẩu.</summary>
[Collection("VinaProcessEnvironment")] // đổi biến môi trường của cả tiến trình
public class SampleAccountTests
{
    private const string Issuer = "http://127.0.0.1:9";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("khoa-ky-chi-dung-trong-bai-kiem-tra-32"));

    [Fact]
    public async Task TaiKhoanMau_BiTuChoi_QuanTriQuaSsoDatLaiMatKhauDuoc()
    {
        var oldEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        try
        {
            Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={Path.Combine(Path.GetTempPath(), $"miniwms_mau_{Guid.NewGuid():N}.db")}");
            Environment.SetEnvironmentVariable("SSO_AUTHORITY", Issuer);
            await using var factory = new WebApplicationFactory<TenantContext>().WithWebHostBuilder(b => b.UseEnvironment("Production")
                .ConfigureServices(s => s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
                {
                    o.Authority = null;
                    o.Configuration = null;
                    o.ConfigurationManager = null;
                    o.TokenValidationParameters = new TokenValidationParameters { ValidIssuer = Issuer, ValidateAudience = false, IssuerSigningKey = Key, NameClaimType = "name", RoleClaimType = "role" };
                })));
            using var admin = Client(factory, "Admin");
            using var staff = Client(factory, "Thủ kho");
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var user = await db.SysUsers.FirstAsync(u => u.UserCode == "kien.nguyen@hyundai.vn");
                Assert.NotEqual(Seeder.HashPassword("Skycic@123"), user.UserPasswordHash); // bộ nạp sinh mật khẩu ngẫu nhiên
                user.UserPasswordHash = Seeder.HashPassword("Skycic@123"); // cơ sở dữ liệu cũ còn mật khẩu mẫu
                await db.SaveChangesAsync();
            }

            Task<HttpResponseMessage> Login(string password) => staff.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = "kien.nguyen@hyundai.vn", passwordLogin = password });
            Task<HttpResponseMessage> Reset(HttpClient who) => who.PostAsJsonAsync("/api/v1/account/reset", new { userCode = "kien.nguyen@hyundai.vn", newPassword = "Mat-khau-moi-1", confirmPassword = "Mat-khau-moi-1" });

            Assert.False((await Login("Skycic@123")).IsSuccessStatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Reset(staff)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Reset(admin)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Login("Mat-khau-moi-1")).StatusCode);
        }
        finally { Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", oldEnv); }
    }

    private static HttpClient Client(WebApplicationFactory<TenantContext> factory, string role)
    {
        var token = new JwtSecurityToken(Issuer, claims: [new Claim("sub", "sso-" + role), new Claim("name", "Người dùng SSO"), new Claim("role", role)],
            expires: DateTime.UtcNow.AddHours(1), signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }
}
