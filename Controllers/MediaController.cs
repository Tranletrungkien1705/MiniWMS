using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

/// <summary>Ảnh vật tư/hàng hóa lưu bền vững trong DB (bảng MediaAssets). Cùng route gốc với ApiV1MediaController (thư viện tài liệu).</summary>
[Authorize]
[ApiController]
[Route("api/v1/media")]
public class MediaController(AppDbContext db, ITenantContext tenant) : ControllerBase
{
    private const int MaxBase64Chars = 7 * 1024 * 1024; // ~5MB nhị phân
    private static readonly Regex DataUrlRx = new(@"^data:(image/(?:png|jpeg|webp|gif|svg\+xml));base64,([A-Za-z0-9+/=\r\n]+)$", RegexOptions.Compiled);

    public record MediaUploadJson(string? OwnerType, string? OwnerId, string? FileName, string? DataUrl);

    [HttpPost("upload")]
    [Consumes("application/json")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromBody] MediaUploadJson req)
    {
        var m = DataUrlRx.Match(req.DataUrl ?? "");
        if (!m.Success || m.Groups[2].Length > MaxBase64Chars)
            return BadRequest(new { ok = false, error = "Chỉ nhận ảnh PNG/JPEG/WebP/GIF/SVG (data URL base64) tối đa 5MB." });

        var asset = new MediaAsset
        {
            Id = Guid.NewGuid().ToString("N"),
            OwnerType = req.OwnerType?.Trim() ?? "",
            OwnerId = req.OwnerId?.Trim() ?? "",
            ContentType = m.Groups[1].Value,
            Base64Data = m.Groups[2].Value.Replace("\r", "").Replace("\n", ""),
            UpdatedAtUtc = DateTime.UtcNow.ToString("o")
        };
        db.MediaAssets.Add(asset);
        await db.SaveChangesAsync();
        return Ok(new { id = asset.Id, url = "/api/v1/media/" + asset.Id });
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(string id)
    {
        var a = await db.MediaAssets.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();
        // SVG do người dùng tải lên có thể chứa script: sandbox + nosniff chặn thực thi khi mở trực tiếp.
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'; style-src 'unsafe-inline'";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "public, max-age=86400";
        return File(Convert.FromBase64String(a.Base64Data), a.ContentType);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> Delete(string id)
    {
        // Bảng ảnh không có cột tổ chức nên không biết ảnh của ai: chỉ tổ chức gốc được xóa.
        if (tenant.OrgId != TenantContext.DefaultOrgId) return StatusCode(StatusCodes.Status403Forbidden, new { error = SessionTenant.HomeMessage });
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest(new { ok = false, error = "Thiếu mã ảnh." });
        var asset = await db.MediaAssets.FirstOrDefaultAsync(x => x.Id == id);
        if (asset == null)
            return NotFound(new { ok = false, error = "Không tìm thấy ảnh." });
        db.MediaAssets.Remove(asset);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, id });
    }
}
