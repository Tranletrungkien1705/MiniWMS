using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

public class HomeController : Controller
{
    // SPA React mặc định ở "/" (client-side, phục vụ trực tiếp không redirect /index.html); Razor cũ giữ ở /Legacy để đối chiếu.
    public IActionResult Index([FromServices] IWebHostEnvironment env)
        => PhysicalFile(Path.Combine(env.WebRootPath, "index.html"), "text/html; charset=utf-8");

    /// <summary>Màn 3 Wave 7: Trang thông tin liên hệ &amp; danh bạ đơn vị (port 1:1 Contact.cshtml — Mst_NNT).</summary>
    [HttpGet]
    public async Task<IActionResult> Contact([FromServices] IWave7Service w7, string? q)
    {
        ViewBag.Q = q;
        ViewBag.Message = "Kênh hỗ trợ kỹ thuật & kinh doanh MiniWMS / Skycic.";
        ViewBag.Nnts = await w7.SearchNntsAsync(q, onlyActive: false);
        return View();
    }
}

public class LegacyController(IWmsService svc) : Controller
{
    public async Task<IActionResult> Index() { ViewBag.Dash = await svc.DashboardAsync(); return View("~/Views/Home/Index.cshtml"); }
}

public class WarehouseController(IWmsService svc) : Controller
{
    public async Task<IActionResult> Index() => View(await svc.WarehousesAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? code, string? address)
    {
        if (string.IsNullOrWhiteSpace(name)) { TempData["Error"] = "Cần tên kho."; return RedirectToAction(nameof(Index)); }
        await svc.CreateWarehouseAsync(new Warehouse { Name = name.Trim(), Code = code ?? "", Address = address });
        TempData["Success"] = "Đã tạo kho.";
        return RedirectToAction(nameof(Index));
    }
}

public class ProductController(IWmsService svc, IWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Danh sách &amp; bộ lọc hàng hóa (port 1:1 BindDataMst_Product.cshtml — Mst_Product).</summary>
    public async Task<IActionResult> Index([FromQuery] ProductFilter filter)
    {
        var all = await svc.ProductsAsync();
        ViewBag.Filter = filter;
        ViewBag.Groups = all.Select(p => p.ProductGrpCode ?? p.Category).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        ViewBag.Brands = all.Select(p => p.BrandCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        return View(await w2.SearchProductsExAsync(filter));
    }

    /// <summary>Cập nhật thông tin hàng hóa kho (port 1:1 ProductInformation_Update.cshtml — Mst_Product).</summary>
    public async Task<IActionResult> Update(int? id, string? code = null)
    {
        var all = await svc.ProductsAsync();
        ViewBag.AllProducts = all;
        Product model;
        if (id.HasValue && id.Value > 0)
            model = await w2.GetProductAsync(id.Value) ?? new Product { ProductType = "PRODUCT", FlagActive = true, FlagBuy = true, FlagSell = true, ValConvert = 1m };
        else if (!string.IsNullOrWhiteSpace(code))
            model = all.FirstOrDefault(p => string.Equals(p.Code, code.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? new Product { ProductType = "PRODUCT", FlagActive = true, FlagBuy = true, FlagSell = true, ValConvert = 1m };
        else if (all.FirstOrDefault() is { } first)
            model = first;
        else
            model = new Product { ProductType = "PRODUCT", FlagActive = true, FlagBuy = true, FlagSell = true, ValConvert = 1m };
        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.AllProducts = await svc.ProductsAsync();
        return View("Update", new Product { ProductType = "PRODUCT", ProductLevelSys = "ROOTPRD", Uom = "cái", VatRateCode = "VAT10", VatRate = 10m, ValConvert = 1m, FlagActive = true, FlagBuy = true, FlagSell = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Product input)
    {
        try
        {
            var saved = await w2.SaveProductAsync(input, Actor());
            TempData["Success"] = $"Đã lưu thông tin hàng hóa {saved.Code} — {saved.Name}.";
            return RedirectToAction(nameof(Update), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return input.Id > 0 ? RedirectToAction(nameof(Update), new { id = input.Id }) : RedirectToAction(nameof(Create));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? code, string uom, int minStock)
    {
        if (string.IsNullOrWhiteSpace(name)) { TempData["Error"] = "Cần tên hàng."; return RedirectToAction(nameof(Index)); }
        await svc.CreateProductAsync(new Product { Name = name.Trim(), Code = code ?? "", ProductCodeUser = code, Uom = string.IsNullOrWhiteSpace(uom) ? "cái" : uom, MinStock = minStock, FlagActive = true, FlagBuy = true, FlagSell = true });
        TempData["Success"] = "Đã tạo mặt hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int[] ids, bool active)
    {
        var r = await w2.SetProductsActiveAsync(ids, active, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int[] ids)
    {
        var r = await w2.DeleteProductsAsync(ids, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class DocController(IWmsService svc) : Controller
{
    public async Task<IActionResult> Index(DocType? type, DocStatus? status)
    {
        ViewBag.Type = type; ViewBag.Status = status;
        return View(await svc.DocsAsync(type, status));
    }

    public async Task<IActionResult> Create(DocType type = DocType.In)
    {
        ViewBag.Type = type;
        ViewBag.Warehouses = await svc.WarehousesAsync();
        ViewBag.Products = await svc.ProductsAsync();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DocType type, int? fromWarehouseId, int? toWarehouseId, string? note, string? refNo,
        int[]? productId, int[]? qty)
    {
        var doc = new StockDoc { Type = type, FromWarehouseId = fromWarehouseId, ToWarehouseId = toWarehouseId, Note = note, RefNo = refNo, CreatedBy = "web" };
        var lines = new List<(int, int, decimal, string?)>();
        for (int i = 0; productId != null && i < productId.Length; i++)
            lines.Add((productId[i], i < (qty?.Length ?? 0) ? qty![i] : 0, 0m, null));
        if (!lines.Any(l => l.Item1 > 0 && l.Item2 != 0)) { TempData["Error"] = "Cần ít nhất 1 dòng hàng."; return RedirectToAction(nameof(Create), new { type }); }
        var id = await svc.CreateDocAsync(doc, lines);
        TempData["Success"] = "Đã tạo phiếu (Nháp). Bấm Ghi sổ để cập nhật tồn.";
        return RedirectToAction(nameof(Detail), new { id });
    }

    public async Task<IActionResult> Detail(int id)
    {
        var d = await svc.GetDocAsync(id);
        if (d == null) return NotFound();
        return View(d);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(int id)
    {
        var (ok, msg) = await svc.PostDocAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try { await svc.CancelDocAsync(id); TempData["Success"] = "Đã hủy phiếu."; }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Detail), new { id });
    }
}

public class InventoryController(IWmsService svc) : Controller
{
    public async Task<IActionResult> Index(int? warehouseId)
    {
        ViewBag.WarehouseId = warehouseId;
        ViewBag.Warehouses = await svc.WarehousesAsync();
        return View(await svc.BalancesAsync(warehouseId));
    }
}

public class OrgController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var orgs = await db.Orgs.IgnoreQueryFilters().OrderBy(o => o.CreatedAt).ToListAsync();
        Request.Cookies.TryGetValue(TenantContext.CookieName, out var curKey);
        ViewBag.CurrentKey = curKey ?? TenantContext.DefaultApiKey;
        return View(orgs);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) { TempData["Error"] = "Cần tên tổ chức."; return RedirectToAction(nameof(Index)); }
        var org = new Org { Name = name.Trim(), ApiKey = "wms_" + Guid.NewGuid().ToString("N") };
        db.Orgs.Add(org); await db.SaveChangesAsync();
        SetCookies(org.ApiKey, org.Name);
        TempData["Success"] = $"Đã tạo & chuyển sang \"{org.Name}\".";
        return RedirectToAction("Index", "Home");
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch(string apiKey)
    {
        var org = await db.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.ApiKey == apiKey);
        if (org == null) { TempData["Error"] = "Không tìm thấy."; return RedirectToAction(nameof(Index)); }
        SetCookies(org.ApiKey, org.Name);
        return RedirectToAction("Index", "Home");
    }
    public IActionResult Reset()
    {
        Response.Cookies.Delete(TenantContext.CookieName); Response.Cookies.Delete("org_name");
        return RedirectToAction("Index", "Home");
    }
    private void SetCookies(string k, string n)
    {
        var o = new CookieOptions { IsEssential = true, Expires = DateTimeOffset.UtcNow.AddDays(30) };
        Response.Cookies.Append(TenantContext.CookieName, k, o); Response.Cookies.Append("org_name", n, o);
    }
}
