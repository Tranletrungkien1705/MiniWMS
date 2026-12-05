using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 2 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

public partial class ReportController
{
    private async Task LoadReportLookupsAsync()
    {
        var whs = await wms.WarehousesAsync();
        var prods = await wms.ProductsAsync();
        ViewBag.Warehouses = whs;
        ViewBag.Products = prods;
        ViewBag.ProductGroups = prods.Select(p => p.ProductGrpCode ?? p.Category)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x).ToList();
    }

    /// <summary>Màn 1 W2: Báo cáo tổng hợp nhập (port 1:1 BindDataRpt_InventoryInDtl.cshtml — Rpt_InventoryInDtl).</summary>
    public async Task<IActionResult> Rpt_InventoryInDtl([FromQuery] RptInventoryInDtlFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue) filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w2.GetRptInventoryInDtlAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_InventoryInDtl([FromQuery] RptInventoryInDtlFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_InventoryInDtl", await w2.GetRptInventoryInDtlAsync(filter));
    }

    /// <summary>Màn 2 W2: Báo cáo tồn kho (port 1:1 BindDataRpt_Inv_InventoryBalance.cshtml — Rpt_Inv_InventoryBalance).</summary>
    public async Task<IActionResult> Rpt_Inv_InventoryBalance([FromQuery] RptInvBalanceFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        if (!filter.ReportDateUTC.HasValue) filter.ReportDateUTC = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w2.GetRptInvInventoryBalanceAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_Inv_InventoryBalancePartial([FromQuery] RptInvBalanceFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        ViewBag.Filter = filter;
        return PartialView("_BindDataRpt_Inv_InventoryBalancePartial", await w2.GetRptInvInventoryBalanceAsync(filter));
    }

    /// <summary>Màn 3 W2: Thẻ kho (port 1:1 BindDataRpt_InvF_WarehouseCard.cshtml — Rpt_InvF_WarehouseCard).</summary>
    public async Task<IActionResult> Rpt_InvF_WarehouseCard([FromQuery] RptWarehouseCardFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue) filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w2.GetRptInvFWarehouseCardAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_InvF_WarehouseCard([FromQuery] RptWarehouseCardFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_InvF_WarehouseCard", await w2.GetRptInvFWarehouseCardAsync(filter));
    }

    /// <summary>Màn 4 W2: Báo cáo nhập xuất tồn (port 1:1 BindDataRpt_Inventory_In_Out_Inv.cshtml — Rpt_Inventory_In_Out_Inv).</summary>
    public async Task<IActionResult> Rpt_Inventory_In_Out_Inv([FromQuery] RptInOutInvFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue) filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        if (!filter.ApprDTimeUTCTo.HasValue) filter.ApprDTimeUTCTo = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w2.GetRptInventoryInOutInvAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_Inventory_In_Out_Inv([FromQuery] RptInOutInvFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_Inventory_In_Out_Inv", await w2.GetRptInventoryInOutInvAsync(filter));
    }

    /// <summary>Màn 5 W2: Báo cáo chạm tồn tối thiểu (port 1:1 BindDataRpt_Inv_InventoryBalance_Minimum.cshtml — Rpt_Inv_InventoryBalance_Minimum).</summary>
    public async Task<IActionResult> Rpt_Inv_InventoryBalance_Minimum([FromQuery] RptInvBalanceMinimumFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        if (!filter.ToDate.HasValue) filter.ToDate = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w2.GetRptInvInventoryBalanceMinimumAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_Inv_InventoryBalance_Minimum([FromQuery] RptInvBalanceMinimumFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_Inv_InventoryBalance_Minimum", await w2.GetRptInvInventoryBalanceMinimumAsync(filter));
    }

    /// <summary>Màn 6 W2: Báo cáo tuổi tồn kho (port 1:1 BindDataRpt_Inv_InventoryBalance_StorageTime.cshtml — Rpt_Inv_InventoryBalance_StorageTime).</summary>
    public async Task<IActionResult> Rpt_Inv_InventoryBalance_StorageTime([FromQuery] RptInvBalanceStorageTimeFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        if (!filter.ToDate.HasValue) filter.ToDate = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w2.GetRptInvInventoryBalanceStorageTimeAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_Inv_InventoryBalance_StorageTime([FromQuery] RptInvBalanceStorageTimeFilter filter, [FromServices] ITurboBWave2Service w2)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_Inv_InventoryBalance_StorageTime", await w2.GetRptInvInventoryBalanceStorageTimeAsync(filter));
    }
}

public class Mst_UnitController(ITurboBWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 7 W2: Danh mục Đơn vị tính (port 1:1 Mst_Unit_Info.cshtml — Mst_Unit).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await w2.SearchUnitsAsync(filter));
    }

    public async Task<IActionResult> Mst_Unit_Info(string? code)
    {
        var item = string.IsNullOrWhiteSpace(code) ? new MstUnit() : (await w2.GetUnitAsync(code) ?? new MstUnit());
        return PartialView("Mst_Unit_Info", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstUnit input)
    {
        try
        {
            var saved = await w2.CreateUnitAsync(input, Actor());
            TempData["Success"] = $"Đã tạo đơn vị '{saved.UnitCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string unitCode, MstUnitUpdateReq req)
    {
        try
        {
            var saved = await w2.UpdateUnitAsync(unitCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật đơn vị '{saved.UnitCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await w2.DeleteUnitAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_CustomerGroupController(ITurboBWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 8 W2: Nhóm khách hàng (port 1:1 Mst_CustomerGroup_Info.cshtml — Mst_CustomerGroup).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await w2.SearchCustomerGroupsAsync(filter));
    }

    public async Task<IActionResult> Mst_CustomerGroup_Info(string? code)
    {
        var item = string.IsNullOrWhiteSpace(code) ? new MstCustomerGroup() : (await w2.GetCustomerGroupAsync(code) ?? new MstCustomerGroup());
        return PartialView("Mst_CustomerGroup_Info", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstCustomerGroup input)
    {
        try
        {
            var saved = await w2.CreateCustomerGroupAsync(input, Actor());
            TempData["Success"] = $"Đã tạo nhóm khách hàng '{saved.CustomerGrpCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string customerGrpCode, MstCustomerGroupUpdateReq req)
    {
        try
        {
            var saved = await w2.UpdateCustomerGroupAsync(customerGrpCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật nhóm khách hàng '{saved.CustomerGrpCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await w2.DeleteCustomerGroupAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_CustomerSourceController(ITurboBWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 9 W2: Nguồn khách hàng (port 1:1 Mst_CustomerSource_Info.cshtml — Mst_CustomerSource).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await w2.SearchCustomerSourcesAsync(filter));
    }

    public async Task<IActionResult> Mst_CustomerSource_Info(string? code)
    {
        var item = string.IsNullOrWhiteSpace(code) ? new MstCustomerSource() : (await w2.GetCustomerSourceAsync(code) ?? new MstCustomerSource());
        return PartialView("Mst_CustomerSource_Info", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstCustomerSource input)
    {
        try
        {
            var saved = await w2.CreateCustomerSourceAsync(input, Actor());
            TempData["Success"] = $"Đã tạo nguồn khách hàng '{saved.CustomerSourceCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string customerSourceCode, MstCustomerSourceUpdateReq req)
    {
        try
        {
            var saved = await w2.UpdateCustomerSourceAsync(customerSourceCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật nguồn khách hàng '{saved.CustomerSourceCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await w2.DeleteCustomerSourceAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_ProductGroupSubController(ITurboBWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 10 W2: Nhóm hàng hóa (port 1:1 BindDataMst_ProductGroup.cshtml — Mst_ProductGroup).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Parents = (await w2.SearchProductGroupsAsync(new MstMasterFilter { PageSize = 200 })).Items;
        return View(await w2.SearchProductGroupsAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_ProductGroup([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_ProductGroup", await w2.SearchProductGroupsAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstProductGroup input)
    {
        try
        {
            var saved = await w2.CreateProductGroupAsync(input, Actor());
            TempData["Success"] = $"Đã tạo nhóm hàng '{saved.ProductGrpCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string productGrpCode, MstProductGroupUpdateReq req)
    {
        try
        {
            var saved = await w2.UpdateProductGroupAsync(productGrpCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật nhóm hàng '{saved.ProductGrpCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await w2.DeleteProductGroupAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_UserMapInventoryController(ITurboBService tb, ITurboBWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 11 W2: Phân quyền kho (port 1:1 GetUserMapInventory.cshtml — Mst_UserMapInventory).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter, string? invCode)
    {
        ViewBag.Filter = filter;
        var invs = await tb.SearchMstInventoriesAsync(filter);
        var selectedInv = !string.IsNullOrWhiteSpace(invCode) ? invCode : invs.Items.FirstOrDefault()?.InvCode ?? "KHO-HN";
        ViewBag.SelectedInvCode = selectedInv;
        ViewBag.SysUsers = await w2.GetSysUsersAsync();
        ViewBag.MappedUsers = await w2.GetUserMapInventoryByInvAsync(selectedInv);
        return View(invs);
    }

    public async Task<IActionResult> GetUserMapInventory(string invCode)
    {
        ViewBag.SelectedInvCode = invCode;
        ViewBag.MappedUsers = await w2.GetUserMapInventoryByInvAsync(invCode);
        return PartialView("GetUserMapInventory", await w2.GetSysUsersAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUserMapInventory(string invCode, List<string>? userCodes, string? remark)
    {
        try
        {
            var saved = await w2.SaveUserMapInventoryAsync(new UserMapInventorySaveReq
            {
                InvCode = invCode,
                UserCodes = userCodes ?? [],
                Remark = remark
            }, Actor());
            TempData["Success"] = $"Đã gán {saved.Count} người dùng vào kho '{invCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index), new { invCode });
    }
}

public class Sys_GroupController(ITurboBWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 12 W2: Quản lý Nhóm người dùng (port 1:1 GetSysUser.cshtml — Sys_Group).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter, string? groupCode)
    {
        ViewBag.Filter = filter;
        var groups = await w2.SearchSysGroupsAsync(filter);
        var sel = !string.IsNullOrWhiteSpace(groupCode) ? groupCode : groups.Items.FirstOrDefault()?.GroupCode ?? "SYS_ADMIN";
        ViewBag.SelectedGroupCode = sel;
        ViewBag.SysUsers = await w2.GetSysUsersAsync();
        ViewBag.UsersInGroup = await w2.GetUsersInGroupAsync(sel);
        ViewBag.SysObjects = await w2.GetSysObjectsAsync();
        ViewBag.AccessInGroup = await w2.GetAccessByGroupAsync(sel);
        return View(groups);
    }

    public async Task<IActionResult> GetSysUser(string groupCode)
    {
        ViewBag.SelectedGroupCode = groupCode;
        ViewBag.UsersInGroup = await w2.GetUsersInGroupAsync(groupCode);
        return PartialView("GetSysUser", await w2.GetSysUsersAsync());
    }

    public async Task<IActionResult> GetSysObject(string groupCode)
    {
        ViewBag.SelectedGroupCode = groupCode;
        ViewBag.AccessInGroup = await w2.GetAccessByGroupAsync(groupCode);
        return PartialView("GetSysObject", await w2.GetSysObjectsAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SysGroup input)
    {
        try
        {
            var saved = await w2.CreateSysGroupAsync(input, Actor());
            TempData["Success"] = $"Đã tạo nhóm người dùng '{saved.GroupCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string groupCode, SysGroupUpdateReq req)
    {
        try
        {
            var saved = await w2.UpdateSysGroupAsync(groupCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật nhóm người dùng '{saved.GroupCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index), new { groupCode });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await w2.DeleteSysGroupAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUserInGroup(string groupCode, List<string>? userCodes)
    {
        try
        {
            var saved = await w2.SaveUsersInGroupAsync(new SysGroupUsersSaveReq { GroupCode = groupCode, UserCodes = userCodes ?? [] }, Actor());
            TempData["Success"] = $"Đã gán {saved.Count} người dùng vào nhóm '{groupCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index), new { groupCode });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveObjectInGroup(string groupCode, List<string>? objectCodes)
    {
        try
        {
            var saved = await w2.SaveAccessByGroupAsync(new SysGroupAccessSaveReq { GroupCode = groupCode, ObjectCodes = objectCodes ?? [] }, Actor());
            TempData["Success"] = $"Đã gán {saved.Count} chức năng vào nhóm '{groupCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index), new { groupCode });
    }
}
