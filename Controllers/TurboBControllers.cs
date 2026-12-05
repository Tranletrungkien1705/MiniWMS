using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 1 (10 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

public partial class ReportController(ITurboBService tb, IWmsService wms) : Controller
{
    /// <summary>Màn 1 Turbo-B: Báo cáo tổng hợp xuất chi tiết (port 1:1 BindData_Rpt_InvF_InventoryOutDtl.cshtml — Rpt_InvF_InventoryOutDtl).</summary>
    public async Task<IActionResult> Rpt_InvF_InventoryOutDtl([FromQuery] RptInvOutDtlFilter filter)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue)
            filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        var prods = await wms.ProductsAsync();
        ViewBag.Filter = filter;
        ViewBag.ProductGroups = prods.Select(p => p.ProductGrpCode ?? p.Category)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x).ToList();
        return View(await tb.GetRptInvOutDtlAsync(filter));
    }

    public async Task<IActionResult> BindData_Rpt_InvF_InventoryOutDtl([FromQuery] RptInvOutDtlFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindData_Rpt_InvF_InventoryOutDtl", await tb.GetRptInvOutDtlAsync(filter));
    }
}

public partial class DashboardRptController(ITurboBService tb, IWmsService wms) : Controller
{
    private static List<string>? ParseInvCodes(string? invCodes)
        => string.IsNullOrWhiteSpace(invCodes)
            ? null
            : invCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    /// <summary>Màn 2 Turbo-B: Widget Báo cáo tồn kho (port 1:1 BindData_WG_Rpt_Inv_InventoryBalance.cshtml — Rpt_Inv_InventoryBalance).</summary>
    public async Task<IActionResult> WG_Rpt_Inv_InventoryBalance(string? invCodes, string? q, string? productGrpCode)
    {
        var filter = new WgInvBalanceFilter { InvCodes = ParseInvCodes(invCodes), Q = q, ProductGrpCode = productGrpCode };
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.InvCodes = invCodes;
        ViewBag.Q = q;
        return View(await tb.GetWgInventoryBalanceAsync(filter));
    }

    public async Task<IActionResult> BindData_WG_Rpt_Inv_InventoryBalance(string? invCodes, string? q, string? productGrpCode)
    {
        var filter = new WgInvBalanceFilter { InvCodes = ParseInvCodes(invCodes), Q = q, ProductGrpCode = productGrpCode };
        return PartialView("BindData_WG_Rpt_Inv_InventoryBalance", await tb.GetWgInventoryBalanceAsync(filter));
    }

    /// <summary>Màn 3 Turbo-B: Widget Báo cáo nhập kho theo tháng (port 1:1 BindData_WG_Rpt_Summary_In_Pivot.cshtml — Rpt_Summary_In_Out_Pivot).</summary>
    public async Task<IActionResult> WG_Rpt_Summary_In_Pivot(DateTime? fromDate, DateTime? toDate, string? invCodes, string? invInOutType, string? q)
    {
        var filter = new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = ParseInvCodes(invCodes), InvInOutType = invInOutType, Q = q };
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Filter = filter;
        ViewBag.InvCodes = invCodes;
        return View(await tb.GetWgSummaryInPivotAsync(filter));
    }

    public async Task<IActionResult> BindData_WG_Rpt_Summary_In_Pivot(DateTime? fromDate, DateTime? toDate, string? invCodes, string? invInOutType, string? q)
    {
        var filter = new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = ParseInvCodes(invCodes), InvInOutType = invInOutType, Q = q };
        return PartialView("BindData_WG_Rpt_Summary_In_Pivot", await tb.GetWgSummaryInPivotAsync(filter));
    }

    /// <summary>Màn 4 Turbo-B: Widget Báo cáo xuất kho theo tháng (port 1:1 BindData_WG_Rpt_Summary_Out_Pivot.cshtml — Rpt_Summary_In_Out_Pivot).</summary>
    public async Task<IActionResult> WG_Rpt_Summary_Out_Pivot(DateTime? fromDate, DateTime? toDate, string? invCodes, string? invInOutType, string? q)
    {
        var filter = new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = ParseInvCodes(invCodes), InvInOutType = invInOutType, Q = q };
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Filter = filter;
        ViewBag.InvCodes = invCodes;
        return View(await tb.GetWgSummaryOutPivotAsync(filter));
    }

    public async Task<IActionResult> BindData_WG_Rpt_Summary_Out_Pivot(DateTime? fromDate, DateTime? toDate, string? invCodes, string? invInOutType, string? q)
    {
        var filter = new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = ParseInvCodes(invCodes), InvInOutType = invInOutType, Q = q };
        return PartialView("BindData_WG_Rpt_Summary_Out_Pivot", await tb.GetWgSummaryOutPivotAsync(filter));
    }
}

public class Mst_ColumnConfigGroupController(ITurboBService tb) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 5 Turbo-B: Nhóm cấu hình hiển thị số thập phân (port 1:1 BindDataMst_ColumnConfigGroup.cshtml — Mst_ColumnConfigGroup).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await tb.SearchColumnConfigGroupsAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_ColumnConfigGroup([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_ColumnConfigGroup", await tb.SearchColumnConfigGroupsAsync(filter));
    }

    public async Task<IActionResult> Update(string code)
    {
        var item = await tb.GetColumnConfigGroupAsync(code);
        if (item == null) { TempData["Error"] = $"Không tìm thấy nhóm '{code}'."; return RedirectToAction(nameof(Index)); }
        return View(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstColumnConfigGroup input)
    {
        try
        {
            var saved = await tb.CreateColumnConfigGroupAsync(input, Actor());
            TempData["Success"] = $"Đã tạo nhóm cấu hình '{saved.ColumnConfigGrpCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string columnConfigGrpCode, MstColumnConfigGroupUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateColumnConfigGroupAsync(columnConfigGrpCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật nhóm cấu hình '{saved.ColumnConfigGrpCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await tb.DeleteColumnConfigGroupAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_InventoryController(ITurboBService tb) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 6 Turbo-B: Quản lý kho 1:1 (port 1:1 BindDataMst_Inventory.cshtml — Mst_Inventory).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.LevelTypes = (await tb.SearchInventoryLevelTypesAsync(new MstMasterFilter { PageSize = 100 })).Items;
        ViewBag.InvTypes = (await tb.SearchInventoryTypesAsync(new MstMasterFilter { PageSize = 100 })).Items;
        ViewBag.AllInventories = (await tb.SearchMstInventoriesAsync(new MstMasterFilter { PageSize = 200 })).Items;
        return View(await tb.SearchMstInventoriesAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_Inventory([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_Inventory", await tb.SearchMstInventoriesAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstInventory input)
    {
        try
        {
            var saved = await tb.CreateMstInventoryAsync(input, Actor());
            TempData["Success"] = $"Đã tạo kho '{saved.InvCode} — {saved.InvName}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string invCode, MstInventoryUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateMstInventoryAsync(invCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật kho '{saved.InvCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invCode)
    {
        var r = await tb.DeleteMstInventoryAsync(invCode, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_InventoryLevelTypeController(ITurboBService tb) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 7 Turbo-B: Danh mục Cấp kho (port 1:1 BindDataMst_InventoryLevelType.cshtml — Mst_InventoryLevelType).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await tb.SearchInventoryLevelTypesAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_InventoryLevelType([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_InventoryLevelType", await tb.SearchInventoryLevelTypesAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstInventoryLevelType input)
    {
        try
        {
            var saved = await tb.CreateInventoryLevelTypeAsync(input, Actor());
            TempData["Success"] = $"Đã tạo cấp kho '{saved.InvLevelType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string invLevelType, MstInventoryLevelTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInventoryLevelTypeAsync(invLevelType, req, Actor());
            TempData["Success"] = $"Đã cập nhật cấp kho '{saved.InvLevelType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invLevelType)
    {
        var r = await tb.DeleteInventoryLevelTypeAsync(invLevelType, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_InventoryTypeController(ITurboBService tb) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 8 Turbo-B: Danh mục Loại kho (port 1:1 BindDataMst_InventoryType.cshtml — Mst_InventoryType).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await tb.SearchInventoryTypesAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_InventoryType([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_InventoryType", await tb.SearchInventoryTypesAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstInventoryType input)
    {
        try
        {
            var saved = await tb.CreateInventoryTypeAsync(input, Actor());
            TempData["Success"] = $"Đã tạo loại kho '{saved.InvType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string invType, MstInventoryTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInventoryTypeAsync(invType, req, Actor());
            TempData["Success"] = $"Đã cập nhật loại kho '{saved.InvType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invType)
    {
        var r = await tb.DeleteInventoryTypeAsync(invType, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_InvInTypeController(ITurboBService tb) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 9 Turbo-B: Danh mục Loại nhập kho (port 1:1 BindDataMst_InvInType.cshtml — Mst_InvInType).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await tb.SearchInvInTypesAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_InvInType([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_InvInType", await tb.SearchInvInTypesAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstInvInType input)
    {
        try
        {
            var saved = await tb.CreateInvInTypeAsync(input, Actor());
            TempData["Success"] = $"Đã tạo loại nhập kho '{saved.InvInType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string invInType, MstInvInTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInvInTypeAsync(invInType, req, Actor());
            TempData["Success"] = $"Đã cập nhật loại nhập kho '{saved.InvInType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invInType)
    {
        var r = await tb.DeleteInvInTypeAsync(invInType, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

public class Mst_InvOutTypeController(ITurboBService tb) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 10 Turbo-B: Danh mục Loại xuất kho (port 1:1 BindDataMst_InvOutType.cshtml — Mst_InvOutType).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await tb.SearchInvOutTypesAsync(filter));
    }

    public async Task<IActionResult> BindDataMst_InvOutType([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMst_InvOutType", await tb.SearchInvOutTypesAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstInvOutType input)
    {
        try
        {
            var saved = await tb.CreateInvOutTypeAsync(input, Actor());
            TempData["Success"] = $"Đã tạo loại xuất kho '{saved.InvOutType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string invOutType, MstInvOutTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInvOutTypeAsync(invOutType, req, Actor());
            TempData["Success"] = $"Đã cập nhật loại xuất kho '{saved.InvOutType}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invOutType)
    {
        var r = await tb.DeleteInvOutTypeAsync(invOutType, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}
