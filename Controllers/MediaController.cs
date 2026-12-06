using Microsoft.AspNetCore.Mvc;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

/// <summary>
/// Controller MVC Thư viện Tệp &amp; Chứng từ Kho — port 1:1 <c>CKFinder</c>
/// (<c>standalone.aspx</c>, <c>popup.aspx</c>, <c>popups.aspx</c>, <c>connector.aspx</c>).
/// </summary>
public class MediaController(IMediaLibraryService media) : Controller
{
    /// <summary>Màn quản lý tệp độc lập (port 1:1 standalone.aspx — CKFinder).</summary>
    public async Task<IActionResult> Standalone(string? folder, string? q)
    {
        ViewBag.Folders = await media.GetFoldersAsync();
        ViewBag.Folder = folder ?? "ALL";
        ViewBag.Q = q;
        return View(await media.SearchAsync(new MediaSearchFilter { Folder = folder, Q = q, PageSize = 50 }));
    }

    /// <summary>Màn chọn tệp dạng popup đơn (port 1:1 popup.aspx — CKFinder).</summary>
    public async Task<IActionResult> Popup(string? folder, string? q)
    {
        ViewBag.Folder = folder ?? "ALL";
        ViewBag.Q = q;
        return View(await media.SearchAsync(new MediaSearchFilter { Folder = folder, Q = q, PageSize = 50 }));
    }

    /// <summary>Màn chọn nhiều tệp dạng popups (port 1:1 popups.aspx — CKFinder).</summary>
    public async Task<IActionResult> Popups(string? folder, string? q)
    {
        ViewBag.Folder = folder ?? "ALL";
        ViewBag.Q = q;
        return View(await media.SearchAsync(new MediaSearchFilter { Folder = folder, Q = q, PageSize = 50 }));
    }

    /// <summary>Endpoint connector liệt kê tệp chuẩn JSON/HTML (port 1:1 connector.aspx — CKFinder).</summary>
    public async Task<IActionResult> Connector(string? folder, string? q)
    {
        var res = await media.SearchAsync(new MediaSearchFilter { Folder = folder, Q = q, PageSize = 100 });
        if (Request.Headers.Accept.Any(a => a != null && a.Contains("json", StringComparison.OrdinalIgnoreCase)))
            return Json(res);
        return View(res);
    }
}
