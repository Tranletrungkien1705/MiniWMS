using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using VinaCore.Core.Copilot;

namespace MiniWMS.Services;

/// <summary>
/// Signed HttpOnly session actor cookie and role mapper for MiniWMS Copilot & RBAC.
/// </summary>
public static class WmsActorAuth
{
    public const string CookieName = "vc_wms_actor";

    public const string SecretName = "VINACORE_ACTOR_SECRET";
    public const string MissingKeyMessage = "Máy chủ chưa cấu hình khóa ký phiên. Quản trị viên cần đặt biến môi trường " + SecretName + ".";

    /// <summary>Khóa ký phiên; null khi máy chủ chưa cấu hình. Mã nguồn công khai nên khóa viết sẵn chỉ dùng khi phát triển.</summary>
    public static byte[]? ResolveKey(Func<string, string?> env)
    {
        var raw = env(SecretName);
        // Chuỗi kết nối chỉ thay được khóa khi có mật khẩu trong đó; đường dẫn tệp SQLite thì ai cũng đoán ra.
        if (string.IsNullOrWhiteSpace(raw))
            raw = new[] { env("CONNECTION_STRING"), env("DATABASE_URL") }.FirstOrDefault(s => s is not null && Regex.IsMatch(s, @"(password|pwd)\s*=\s*[^;\s]+|://[^:/@]+:[^@]+@", RegexOptions.IgnoreCase));
        if (string.IsNullOrWhiteSpace(raw) && string.Equals(env("ASPNETCORE_ENVIRONMENT") ?? env("DOTNET_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase))
            raw = "miniwms-development-only";
        return string.IsNullOrWhiteSpace(raw) ? null : SHA256.HashData(Encoding.UTF8.GetBytes($"MiniWMS|{raw}"));
    }

    private static byte[]? Key(HttpContext? http)
    {
        var key = ResolveKey(Environment.GetEnvironmentVariable);
        if (key is null)
            http?.RequestServices?.GetService<ILoggerFactory>()?.CreateLogger(nameof(WmsActorAuth)).LogError("Từ chối phiên đăng nhập nội bộ: thiếu biến môi trường {Variable}.", SecretName);
        return key;
    }

    private sealed record SignedSessionPayload(
        string UserId,
        string? Email,
        string? FullName,
        string[] Roles,
        long ExpiresAtUnix);

    public static async Task<string[]> ResolveRolesForUserAsync(AppDbContext db, SysUser user, CancellationToken ct = default)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (string.Equals(user.FlagSysAdmin, "1", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Admin");
            roles.Add("QL Kho vận");
            roles.Add("Thủ kho");
        }
        if (string.Equals(user.FlagNNTAdmin, "1", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("QL Kho vận");
            roles.Add("Thủ kho");
        }

        var groups = await db.SysUserInGroups.AsNoTracking()
            .Where(g => g.UserCode == user.UserCode)
            .Select(g => g.GroupCode)
            .ToListAsync(ct);

        foreach (var g in groups)
        {
            if (g.Contains("ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                roles.Add("Admin");
                roles.Add("QL Kho vận");
                roles.Add("Thủ kho");
            }
            else if (g.Contains("MANAGER", StringComparison.OrdinalIgnoreCase) || g.Contains("QL", StringComparison.OrdinalIgnoreCase))
            {
                roles.Add("QL Kho vận");
                roles.Add("Thủ kho");
            }
            else if (g.Contains("KHO", StringComparison.OrdinalIgnoreCase) || g.Contains("WMS", StringComparison.OrdinalIgnoreCase))
            {
                roles.Add("Thủ kho");
            }
            else if (g.Contains("KE_TOAN", StringComparison.OrdinalIgnoreCase) || g.Contains("ACCT", StringComparison.OrdinalIgnoreCase))
            {
                roles.Add("Kế toán");
            }
        }

        var dept = user.DepartmentCode ?? string.Empty;
        var pos = user.Position ?? string.Empty;
        if (dept.Contains("KHO", StringComparison.OrdinalIgnoreCase) || pos.Contains("Thủ kho", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Thủ kho");
            if (pos.Contains("trưởng", StringComparison.OrdinalIgnoreCase) || pos.Contains("Quản lý", StringComparison.OrdinalIgnoreCase))
            {
                roles.Add("QL Kho vận");
            }
        }
        else if (dept.Contains("KT", StringComparison.OrdinalIgnoreCase) || pos.Contains("Kế toán", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Kế toán");
        }

        if (roles.Count == 0)
        {
            roles.Add("Thủ kho");
        }

        return roles.ToArray();
    }

    public const string ChooseRoleMessage = "Hãy chọn bộ phận, chức vụ hoặc nhóm quyền cho người dùng trước khi bật tài khoản.";

    /// <summary>Tài khoản chưa có vai nào thì chưa được bật.</summary>
    public static async Task<bool> HasRoleAsync(AppDbContext db, SysUser user) =>
        user.FlagSysAdmin == "1" || user.FlagNNTAdmin == "1" || !string.IsNullOrWhiteSpace(user.DepartmentCode) || !string.IsNullOrWhiteSpace(user.Position)
        || await db.SysUserInGroups.AnyAsync(g => g.UserCode == user.UserCode);

    /// <summary>Trả về false, không cấp cookie, khi máy chủ chưa có khóa ký phiên.</summary>
    public static bool IssueCookie(HttpResponse response, string userId, string? email, string? fullName, IEnumerable<string> roles, bool rememberMe = true)
    {
        var key = Key(response.HttpContext);
        if (key is null) return false;

        var payload = new SignedSessionPayload(
            UserId: userId,
            Email: email,
            FullName: fullName,
            Roles: roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            ExpiresAtUnix: DateTimeOffset.UtcNow.Add(rememberMe ? TimeSpan.FromDays(7) : TimeSpan.FromHours(12)).ToUnixTimeSeconds());

        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        var b64 = Base64UrlEncode(jsonBytes);
        var sig = ComputeSignature(key, b64);
        var token = $"{b64}.{sig}";

        response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = rememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(12)
        });
        return true;
    }

    public static void ClearCookie(HttpResponse response)
    {
        response.Cookies.Delete(CookieName, new CookieOptions { Path = "/" });
    }

    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            return VinaCopilotEndpoints.DefaultResolveActor(http, null);
        }

        if (http.Request.Cookies.TryGetValue(CookieName, out var rawToken) && TryVerifyToken(http, rawToken, out var parsed) && parsed is not null)
        {
            return new CopilotActorContext(
                UserId: parsed.UserId,
                Email: parsed.Email,
                FullName: parsed.FullName,
                Roles: parsed.Roles.Length > 0 ? parsed.Roles : ["Thủ kho"],
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        return new CopilotActorContext(
            UserId: "guest",
            Email: null,
            FullName: "Khách truy cập",
            Roles: ["Guest"],
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    private static bool TryVerifyToken(HttpContext http, string? rawToken, out SignedSessionPayload? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(rawToken)) return false;

        var parts = rawToken.Split('.', 2);
        if (parts.Length != 2) return false;

        var key = Key(http);
        if (key is null) return false;
        var expectedSig = ComputeSignature(key, parts[0]);
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[1]), Encoding.ASCII.GetBytes(expectedSig)))
        {
            return false;
        }

        try
        {
            var json = Base64UrlDecode(parts[0]);
            var parsed = JsonSerializer.Deserialize<SignedSessionPayload>(json);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.UserId)) return false;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > parsed.ExpiresAtUnix) return false;
            payload = parsed;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ComputeSignature(byte[] key, string data)
    {
        using var hmac = new HMACSHA256(key);
        return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string s)
    {
        var padded = s.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod > 0) padded = padded.PadRight(padded.Length + (4 - mod), '=');
        return Convert.FromBase64String(padded);
    }
}
