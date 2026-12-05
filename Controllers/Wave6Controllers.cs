using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 6: InvOutFg (Approve), Map_UserInNotifyType, MstBrand, Reports
// ═══════════════════════════════════════════════════════════════════════

public class InvOutFgController(IWave6Service w6, IWmsService wms) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public async Task<IActionResult> Index([FromQuery] OutFgSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View("Approve", await LoadApproveVmAsync(null, filter));
    }

    /// <summary>Màn 1 Wave 6: Duyệt phiếu xuất kho thành phẩm (port 1:1 Approve.cshtml — InvF_InventoryOutFG).</summary>
    public async Task<IActionResult> Approve(int? id, [FromQuery] OutFgSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await LoadApproveVmAsync(id, filter));
    }

    private async Task<InvOutFg> LoadApproveVmAsync(int? id, OutFgSearchFilter filter)
    {
        var paged = await w6.SearchOutFgsPagedAsync(filter);
        ViewBag.AllOutFgs = paged.Items;
        ViewBag.PagedOutFgs = paged;
        if (id.HasValue && id.Value > 0)
            return await w6.GetOutFgAsync(id.Value) ?? new InvOutFg();
        var pending = paged.Items.FirstOrDefault(x => x.Status == InvFormStatus.Pending) ?? paged.Items.FirstOrDefault();
        return pending != null ? (await w6.GetOutFgAsync(pending.Id) ?? pending) : new InvOutFg();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approved(int id, int[]? selectedLineIds)
    {
        var r = await w6.ApproveOutFgAsync(id, selectedLineIds, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Approve), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDraft(string? code, string? formOutType, int? warehouseId,
        string? plateNo, string? driverName, string? customerName, int? productId, decimal qty = 1m)
    {
        try
        {
            var prods = await wms.ProductsAsync();
            var prod = productId.HasValue && productId > 0 ? prods.FirstOrDefault(p => p.Id == productId.Value) : prods.FirstOrDefault();
            var lines = prod != null
                ? new List<OutFgLineInput> { new() { ProductId = prod.Id, PartCode = prod.Code, PartName = prod.Name, Qty = qty > 0 ? qty : 1m } }
                : [];
            var saved = await w6.SaveOutFgAsync(0, new OutFgSaveInput
            {
                Code = code, FormOutType = formOutType, WarehouseId = warehouseId,
                PlateNo = plateNo, DriverName = driverName, CustomerName = customerName, Lines = lines
            }, false, Actor());
            TempData["Success"] = $"Đã tạo phiếu xuất thành phẩm '{saved.Code}'.";
            return RedirectToAction(nameof(Approve), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Approve));
        }
    }
}

public class MapUserInNotifyTypeController(IWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index(string? mst, string? email) => BindDataMap_UserInNotifyType(mst, email);

    /// <summary>Màn 6 Wave 6: Phân quyền nhận thông báo (port 1:1 BindDataMap_UserInNotifyType.cshtml — Map_UserInNotifyType).</summary>
    [HttpGet]
    [Route("MapUserInNotifyType/BindDataMap_UserInNotifyType")]
    [Route("Map_UserInNotifyType")]
    [Route("Map_UserInNotifyType/BindDataMap_UserInNotifyType")]
    public async Task<IActionResult> BindDataMap_UserInNotifyType(string? mst, string? email)
    {
        var vm = await w6.GetNotifyMatrixAsync(mst, email);
        return View("BindDataMap_UserInNotifyType", vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("MapUserInNotifyType/SaveData")]
    [Route("Map_UserInNotifyType/SaveData")]
    public async Task<IActionResult> SaveData(string? mst, string? email, string[]? visibleUserCodes, List<MapNotifyCellInput>? cells)
    {
        var r = await w6.SaveNotifyMatrixAsync(cells ?? [], visibleUserCodes?.ToList(), Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(BindDataMap_UserInNotifyType), new { mst, email });
    }
}

public partial class MstBrandController : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 7 Wave 6: Danh mục nhãn hiệu (port 1:1 BindDataMstBrand.cshtml — Mst_Brand).</summary>
    public async Task<IActionResult> BindDataMstBrand([FromQuery] BrandSearchFilter filter, [FromServices] IWave6Service w6)
    {
        ViewBag.Filter = filter;
        return View("BindDataMstBrand", await w6.SearchBrandsPagedAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string brandCode, string brandName, string? networkBrandCode, string? remark, [FromServices] IWave6Service w6, bool flagActive = true)
    {
        try
        {
            var b = await w6.SaveBrandAsync(new MstBrandInput
            {
                BrandCode = brandCode, BrandName = brandName, NetworkBrandCode = networkBrandCode,
                Remark = remark, FlagActive = flagActive
            }, isNew: true, isPartialUpdate: false, Actor());
            TempData["Success"] = $"Tạo mới nhãn hiệu '{b.BrandCode}' thành công!";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(BindDataMstBrand));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(string brandCode, string brandName, string? networkBrandCode, string? remark, [FromServices] IWave6Service w6, bool flagActive = true)
    {
        try
        {
            var b = await w6.SaveBrandAsync(new MstBrandInput
            {
                BrandCode = brandCode, BrandName = brandName, NetworkBrandCode = networkBrandCode,
                Remark = remark, FlagActive = flagActive
            }, isNew: false, isPartialUpdate: false, Actor());
            TempData["Success"] = $"Cập nhật nhãn hiệu '{b.BrandCode}' thành công!";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(BindDataMstBrand));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMulti(string[]? brandCodes, [FromServices] IWave6Service w6)
    {
        var r = await w6.DeleteMultiBrandsAsync(brandCodes?.ToList() ?? [], Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(BindDataMstBrand));
    }
}

public partial class ReportController
{
    /// <summary>Màn 8 Wave 6: Báo cáo tồn kho (port 1:1 BindDataRpt_Inv_InventoryBalance.cshtml — Rpt_Inv_InventoryBalance).</summary>
    public async Task<IActionResult> BindDataRpt_Inv_InventoryBalance([FromQuery] RptBalanceFilter filter, [FromServices] IWave6Service w6)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Groups = (await wms.ProductsAsync()).Select(p => p.ProductGrpCode ?? p.Category).Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().OrderBy(g => g).ToList();
        try
        {
            return View(await w6.GetInventoryBalanceReportAsync(filter));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View(new RptBalanceResult(DateTime.Today, filter.FlagViewIncode, 0m, []));
        }
    }

    /// <summary>Màn 9 Wave 6: Báo cáo tồn kho mở rộng (port 1:1 BindDataRpt_Inv_InventoryBalance_Extend.cshtml — Rpt_Inv_InventoryBalance_Extend).</summary>
    public async Task<IActionResult> BindDataRpt_Inv_InventoryBalance_Extend([FromQuery] RptBalanceFilter filter, [FromServices] IWave6Service w6)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Groups = (await wms.ProductsAsync()).Select(p => p.ProductGrpCode ?? p.Category).Where(g => !string.IsNullOrWhiteSpace(g)).Distinct().OrderBy(g => g).ToList();
        try
        {
            return View(await w6.GetInventoryBalanceExtendReportAsync(filter));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View(new List<RptBalanceExtendRow>());
        }
    }

    /// <summary>Màn 10 Wave 6: Báo cáo tổng hợp giao hàng theo phiếu xuất (port 1:1 BindDataRpt_MapDeliveryOrder_ByInvFIOut.cshtml — Rpt_MapDeliveryOrder_ByInvFIOut).</summary>
    public async Task<IActionResult> BindDataRpt_MapDeliveryOrder_ByInvFIOut(DateTime? dateFrom, DateTime? dateTo, [FromServices] IWave6Service w6)
    {
        var dFrom = dateFrom ?? DateTime.Today.AddDays(-7);
        var dTo = dateTo ?? DateTime.Today.AddDays(7);
        ViewBag.DateFrom = dFrom;
        ViewBag.DateTo = dTo;
        try
        {
            return View(await w6.GetMapDeliveryOrderReportAsync(dFrom, dTo));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View(new RptMapDeliveryResult(dFrom, dTo, DateTime.Today, [], []));
        }
    }
}
