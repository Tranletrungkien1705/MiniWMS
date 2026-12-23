using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>Người dùng thường không tự nâng quyền hay đổi mật khẩu của người khác được.</summary>
public class UserAdminGuardTests
{
    [Theory]
    [InlineData("PUT", "/api/v1/master/sys-users/a", "Thủ kho", 403)]
    [InlineData("PUT", "/api/v1/master/sys-users/a", "Admin", 200)]
    [InlineData("POST", "/api/v1/sys-groups/KHO/users", "", 403)]
    [InlineData("GET", "/api/v1/master/sys-users/a", "", 200)]
    [InlineData("POST", "/api/v1/account/reset", "Thủ kho", 403)]
    [InlineData("POST", "/api/v1/account/reset", "Admin", 200)]
    [InlineData("POST", "/api/v1/sys-users/change-password-tb", "Thủ kho", 403)]
    [InlineData("POST", "/api/v1/sys-users/change-password", "Thủ kho", 200)]
    public async Task ChiQuanTriVienDuocQuanLyTaiKhoan(string method, string path, string role, int status)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.Path = path;
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(role == "" ? [new Claim("sub", "u1")] : [new Claim("sub", "u1"), new Claim("role", role)], "Test"));
        await UserAdminGuard.Run(ctx, () => Task.CompletedTask);
        Assert.Equal(status, ctx.Response.StatusCode);
    }
}
