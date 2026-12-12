using Microsoft.AspNetCore.Mvc;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═════════════════════════════════════════════════════════════════════════════
// THIN REST CONTROLLERS — CKFINDER MEDIA LIBRARY & INV-OUT MODAL (MODAL.CSHTML)
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>
/// API Thư viện Tài liệu &amp; Ảnh kho — port 1:1 <c>CKFinder</c>
/// (<c>connector.aspx</c>, <c>standalone.aspx</c>, <c>popup.aspx</c>, <c>popups.aspx</c>).
/// </summary>
[ApiController]
[Route("api/v1/media")]
[Produces("application/json")]
public class ApiV1MediaController(IMediaLibraryService media) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    /// <summary>Tìm kiếm danh sách tệp tài liệu theo thư mục và từ khóa.</summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] MediaSearchFilter filter)
    {
        var res = await media.SearchAsync(filter);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.PageCount, items = res.Items });
    }

    /// <summary>Lấy danh sách thư mục và số lượng tệp trong từng thư mục.</summary>
    [HttpGet("folders")]
    public async Task<IActionResult> Folders()
        => Ok(new { items = await media.GetFoldersAsync() });

    /// <summary>Tạo hoặc đăng ký tệp tài liệu qua JSON payload (hỗ trợ Base64 hoặc URL ngoài).</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MediaUploadInput input)
    {
        try
        {
            var dto = await media.CreateAsync(input, Actor());
            return Ok(new { ok = true, data = dto });
        }
        catch (SkycicBizException ex)
        {
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    /// <summary>Tải tệp tin vật lý lên từ trình duyệt (multipart/form-data, tối đa 5MB).</summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")] // JSON upload ảnh vật tư nằm ở MediaController
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, [FromForm] string? folder, [FromForm] string? refEntity, [FromForm] string? refCode, [FromForm] string? remark)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { ok = false, errCode = "ErridnInventory.CKFinder_EmptyFile", error = "Vui lòng chọn tệp tin để tải lên." });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var dto = await media.CreateAsync(new MediaUploadInput
        {
            Folder = folder ?? "/ChungTuKho",
            FileName = file.FileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            ContentBase64 = Convert.ToBase64String(ms.ToArray()),
            RefEntity = refEntity,
            RefCode = refCode,
            Remark = remark
        }, Actor());
        return Ok(new { ok = true, data = dto });
    }

    /// <summary>Tải về hoặc xem trước tệp tài liệu theo ID (redirect thẳng Cloudflare R2 CDN nếu đã lưu R2).</summary>
    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id, [FromQuery] bool download = false)
    {
        var (file, bytes, contentType) = await media.GetDownloadAsync(id);
        if (file == null) return NotFound(new { ok = false, error = "Không tìm thấy tệp tài liệu." });
        if (VinaCore.Core.Media.CloudflareR2EdgeUploader.IsCloudflareR2Url(file.UrlPath))
            return Redirect(download
                ? VinaCore.Core.Media.CloudflareR2EdgeUploader.BuildDownloadUrl(file.UrlPath, file.FileName)
                : file.UrlPath);
        return File(bytes, contentType);
    }

    /// <summary>Xóa tệp tài liệu khỏi thư viện.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await media.DeleteAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : NotFound(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }
}

/// <summary>
/// API chi tiết dòng hàng hóa cho bộ Modal Xuất kho — port 1:1 <c>InvF_InventoryOut/Modal.cshtml</c>
/// (<c>SearchOrd_OrderSODtlModal</c>, <c>SearchRODtlModal</c>, <c>ShowProductByOrder</c>).
/// </summary>
[ApiController]
[Route("api/v1/inv-out")]
[Produces("application/json")]
public class ApiV1InvOutModalController(IInvOutModalService modalSvc) : ControllerBase
{
    /// <summary>Lấy danh sách dòng hàng hóa thuộc Đơn hàng bán (Ord_OrderSO) kèm tồn kho và SL còn phải xuất.</summary>
    [HttpGet("orders-so/{orderNo}/lines")]
    public async Task<IActionResult> GetOrderSoLines(string orderNo, [FromQuery] int? warehouseId)
    {
        var items = await modalSvc.GetOrderSoLinesAsync(orderNo, warehouseId);
        return Ok(new { orderNo, count = items.Count, items });
    }

    /// <summary>Lấy danh sách dòng vật tư thuộc Lệnh sửa chữa (Ser_RO) kèm tồn kho và SL còn phải xuất.</summary>
    [HttpGet("ser-ro/{roNo}/lines")]
    public async Task<IActionResult> GetSerRoLines(string roNo, [FromQuery] int? warehouseId)
    {
        var items = await modalSvc.GetSerRoLinesAsync(roNo, warehouseId);
        return Ok(new { roNo, count = items.Count, items });
    }

    /// <summary>Lấy danh sách hàng hóa theo số đơn hàng / lệnh sửa chữa (ShowProductByOrder).</summary>
    [HttpGet("products-by-order")]
    public async Task<IActionResult> GetProductsByOrder([FromQuery] string orderNo, [FromQuery] int? warehouseId)
    {
        var items = await modalSvc.GetProductsByOrderAsync(orderNo, warehouseId);
        return Ok(new { orderNo, count = items.Count, items });
    }
}
