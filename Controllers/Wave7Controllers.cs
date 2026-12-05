using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 7: Register, SysUser, Account, ModalCommon, InvInFg
// ═══════════════════════════════════════════════════════════════════════

public class RegisterController(IWave7Service w7) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index() => BuyPackage();

    /// <summary>Màn 1 Wave 7: Chọn gói dịch vụ &amp; thanh toán (port 1:1 BuyPackage.cshtml — OS_Inos_Package / Inos_LicOrder).</summary>
    [HttpGet]
    public async Task<IActionResult> BuyPackage()
    {
        ViewBag.Packages = await w7.ListPackagesAsync(onlyActive: true);
        ViewBag.Orders = await w7.ListLicOrdersAsync();
        return View("BuyPackage");
    }

    /// <summary>Màn 5 Wave 7: Tạo Network + Org mới (port 1:1 CreateNetwork.cshtml — Mst_NNT / Inos_LicOrder).</summary>
    [HttpGet]
    public async Task<IActionResult> CreateNetwork(string? promote = null)
    {
        ViewBag.Promote = promote ?? "";
        ViewBag.Packages = await w7.ListPackagesAsync(onlyActive: true);
        ViewBag.Orders = await w7.ListLicOrdersAsync();
        return View("CreateNetwork");
    }

    /// <summary>Màn 6 Wave 7: Tạo Network không tạo Org mới (port 1:1 CreateNetworkNoCreateOrg.cshtml — Mst_NNT / Inos_LicOrder).</summary>
    [HttpGet]
    public async Task<IActionResult> CreateNetworkNoCreateOrg(string? inosNetwork = "NET-MINIWMS-01", string? promote = null)
    {
        ViewBag.InosNetwork = inosNetwork ?? "NET-MINIWMS-01";
        ViewBag.Promote = promote ?? "";
        ViewBag.Packages = await w7.ListPackagesAsync(onlyActive: true);
        ViewBag.Orders = await w7.ListLicOrdersAsync();
        return View("CreateNetworkNoCreateOrg");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitOrder(CreateLicOrderInput input, bool createOrg, string returnAction = "BuyPackage")
    {
        try
        {
            var ord = await w7.CreateLicOrderAsync(input, createOrg, Actor());
            TempData["Success"] = $"Đã tạo đơn hàng '{ord.OrderCode}' — Tổng thanh toán: {ord.TotalCost:N0} VND ({ord.PaymentMethod}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(returnAction);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(string orderCode, string? paymentMethod, string returnAction = "BuyPackage")
    {
        try
        {
            var ord = await w7.UpdateLicOrderAsync(orderCode, new UpdateLicOrderInput
            {
                PaymentMethod = paymentMethod,
                Status = "APPROVED"
            }, Actor());
            TempData["Success"] = $"Đã xác nhận thanh toán đơn '{ord.OrderCode}' ({ord.PaymentMethod}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(returnAction);
    }
}

public class SysUserController(IWave7Service w7) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index() => ChangePassword();

    /// <summary>Màn 2 Wave 7: Đổi mật khẩu người dùng (port 1:1 ChangePassword.cshtml — Sys_User).</summary>
    [HttpGet]
    [Route("SysUser/ChangePassword")]
    [Route("Sys_User/ChangePassword")]
    public async Task<IActionResult> ChangePassword()
    {
        ViewBag.Users = await w7.ListUsersAsync();
        return View("ChangePassword");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("SysUser/ChangePassword")]
    [Route("Sys_User/ChangePassword")]
    public async Task<IActionResult> ChangePasswordPost(ChangePasswordInput input)
    {
        var r = await w7.ChangePasswordAsync(input, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ChangePassword));
    }
}

public class AccountController(IWave7Service w7) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index() => Create();

    /// <summary>Màn 4 Wave 7: Đăng ký tài khoản &amp; tổ chức mới (port 1:1 Create.cshtml — Mst_NNT / Sys_User).</summary>
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Nnts = await w7.SearchNntsAsync(null, onlyActive: false);
        return View("Create");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AccountRegisterInput input)
    {
        try
        {
            var (nnt, user) = await w7.RegisterAccountAsync(input, Actor());
            TempData["Success"] = $"Đăng ký thành công tổ chức '{nnt.NntFullName}' (MST {nnt.Mst}) và tài khoản '{user.UserCode}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Create));
    }
}

public class ModalCommonController(IWave7Service w7) : Controller
{
    public Task<IActionResult> Index([FromQuery] PopupCustomerFilter filter) => Customer(filter);

    /// <summary>Màn 7 Wave 7: Modal danh sách &amp; chọn khách hàng dùng chung (port 1:1 Customer.cshtml — Mst_Customer).</summary>
    [HttpGet]
    public async Task<IActionResult> Customer([FromQuery] PopupCustomerFilter filter)
    {
        ViewBag.Filter = filter;
        return View("Customer", await w7.SearchPopupCustomersAsync(filter));
    }
}

public class InvInFgController(IWave7Service w7, IWmsService wms) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index(int? id, [FromQuery] InFgSearchFilter filter) => Detail(id, filter);

    /// <summary>Màn 8 Wave 7: Chi tiết phiếu nhập kho thành phẩm (port 1:1 Detail.cshtml — InvF_InventoryInFG).</summary>
    [HttpGet]
    [Route("InvInFg/Detail/{id:int?}")]
    [Route("InvF_InventoryInFG/Detail/{id:int?}")]
    public async Task<IActionResult> Detail(int? id, [FromQuery] InFgSearchFilter filter)
    {
        var paged = await w7.SearchInFgsPagedAsync(filter);
        ViewBag.Filter = filter;
        ViewBag.PagedInFgs = paged;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        var model = id.HasValue && id.Value > 0
            ? (await w7.GetInFgAsync(id.Value) ?? new InvInFg())
            : (paged.Items.FirstOrDefault() is { } first ? (await w7.GetInFgAsync(first.Id) ?? first) : new InvInFg());
        return View("Detail", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvInFg/CreateDraft")]
    [Route("InvF_InventoryInFG/CreateDraft")]
    public async Task<IActionResult> CreateDraft(string? code, string? formInType, int? warehouseId,
        int? productId, decimal qty = 1m, DateTime? productionDate = null, string? remark = null, string? serialsCsv = null)
    {
        try
        {
            var prods = await wms.ProductsAsync();
            var prod = productId.HasValue && productId > 0 ? prods.FirstOrDefault(p => p.Id == productId.Value) : prods.FirstOrDefault();
            var lines = prod != null
                ? new List<InFgLineInput> { new() { ProductId = prod.Id, PartCode = prod.Code, PartName = prod.Name, Qty = qty > 0 ? qty : 1m, ProductionDate = productionDate ?? DateTime.Today } }
                : [];
            var serials = string.IsNullOrWhiteSpace(serialsCsv)
                ? null
                : serialsCsv.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            var saved = await w7.SaveInFgAsync(0, new InFgSaveInput
            {
                Code = code, FormInType = formInType, WarehouseId = warehouseId, Remark = remark, Lines = lines, Serials = serials
            }, false, Actor());
            TempData["Success"] = $"Đã tạo phiếu nhập kho thành phẩm '{saved.Code}'.";
            return RedirectToAction(nameof(Detail), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Detail));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvInFg/Approve")]
    [Route("InvF_InventoryInFG/Approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var r = await w7.ApproveInFgAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Detail), new { id });
    }
}
