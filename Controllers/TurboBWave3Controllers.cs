using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 3 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

public partial class ReportController
{
    /// <summary>Màn 1 W3: Báo cáo tồn kho theo kho lá (port 1:1 Rpt_Inv_InventoryBalance_ByInvCodeLeaf.cshtml — Rpt_Inv_InventoryBalance).</summary>
    public async Task<IActionResult> Rpt_Inv_InventoryBalance_ByInvCodeLeaf([FromQuery] RptInvBalanceByInvCodeLeafFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.ReportDateUTC.HasValue) filter.ReportDateUTC = DateTime.Today;
        ViewBag.Filter = filter;
        return View(await w3.GetRptInvInventoryBalanceByInvCodeLeafAsync(filter));
    }

    /// <summary>Màn 2 W3: Báo cáo tồn kho theo tháng lưu trữ (port 1:1 Rpt_Inv_InventoryBalance_ByStorageMonth.cshtml — Rpt_Inv_InventoryBalance).</summary>
    public async Task<IActionResult> Rpt_Inv_InventoryBalance_ByStorageMonth([FromQuery] RptInvBalanceByStorageMonthFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.ReportDateUTC.HasValue) filter.ReportDateUTC = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptInvInventoryBalanceByStorageMonthAsync(filter));
    }

    /// <summary>Màn 3 W3: Báo cáo tồn kho mở rộng (port 1:1 BindDataRpt_Inv_InventoryBalance_Extend.cshtml — Rpt_Inv_InventoryBalance_Extend).</summary>
    public async Task<IActionResult> Rpt_Inv_InventoryBalance_Extend([FromQuery] RptInvBalanceExtendFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.ReportDateUTC.HasValue) filter.ReportDateUTC = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptInvInventoryBalanceExtendAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_Inv_InventoryBalance_Extend([FromQuery] RptInvBalanceExtendFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_Inv_InventoryBalance_Extend", await w3.GetRptInvInventoryBalanceExtendAsync(filter));
    }

    /// <summary>Màn 4 W3: Báo cáo hạn sử dụng hàng hóa theo lô (port 1:1 Rpt_InvBalLot_MaxExpiredDateByInv.cshtml — Rpt_InvBalLot_MaxExpiredDateByInv).</summary>
    public async Task<IActionResult> Rpt_InvBalLot_MaxExpiredDateByInv([FromQuery] RptInvBalLotMaxExpiredFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptInvBalLotMaxExpiredDateByInvAsync(filter));
    }

    /// <summary>Màn 5 W3: Bản đồ lệnh giao hàng theo phiếu xuất (port 1:1 BindDataRpt_MapDeliveryOrder_ByInvFIOut.cshtml — Rpt_MapDeliveryOrder_ByInvFIOut).</summary>
    public async Task<IActionResult> Rpt_MapDeliveryOrder_ByInvFIOut([FromQuery] RptMapDeliveryOrderFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.DateFrom.HasValue) filter.DateFrom = DateTime.Today.AddDays(-7);
        if (!filter.DateTo.HasValue) filter.DateTo = DateTime.Today.AddDays(7);
        ViewBag.Filter = filter;
        return View(await w3.GetRptMapDeliveryOrderByInvFIOutAsync(filter));
    }

    public async Task<IActionResult> BindDataRpt_MapDeliveryOrder_ByInvFIOut([FromQuery] RptMapDeliveryOrderFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataRpt_MapDeliveryOrder_ByInvFIOut", await w3.GetRptMapDeliveryOrderByInvFIOutAsync(filter));
    }

    /// <summary>Màn 6 W3: Báo cáo tổng hợp Nhập - Xuất theo kỳ 12 tháng (port 1:1 Rpt_Summary_In_Out.cshtml — Rpt_Summary_In_Out).</summary>
    public async Task<IActionResult> Rpt_Summary_In_Out([FromQuery] RptSummaryInOutFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.YearRpt.HasValue) filter.YearRpt = DateTime.Today.Year;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptSummaryInOutAsync(filter));
    }

    /// <summary>Màn 7 W3: Báo cáo lịch sử giao dịch Nhập - Xuất theo đối tác (port 1:1 Rpt_Summary_In_Out_Sup_Pivot.cshtml — Rpt_Summary_In_Out_Sup_Pivot).</summary>
    public async Task<IActionResult> Rpt_Summary_In_Out_Sup_Pivot([FromQuery] RptSummaryInOutSupPivotFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue) filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        if (!filter.ApprDTimeUTCTo.HasValue) filter.ApprDTimeUTCTo = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Customers = await w3.GetCustomersAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptSummaryInOutSupPivotAsync(filter));
    }

    /// <summary>Màn 8 W3: Báo cáo tổng hợp nhập kho Pivot (port 1:1 Rpt_Summary_In_Pivot.cshtml — Rpt_Summary_In_Out_Pivot).</summary>
    public async Task<IActionResult> Rpt_Summary_In_Pivot([FromQuery] RptSummaryInPivotFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue) filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        if (!filter.ApprDTimeUTCTo.HasValue) filter.ApprDTimeUTCTo = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptSummaryInPivotAsync(filter));
    }

    /// <summary>Màn 9 W3: Báo cáo tổng hợp Nhập kho và Xuất trả NCC (port 1:1 Rpt_Summary_InAndReturnSup.cshtml — Rpt_Summary_InAndReturnSup).</summary>
    public async Task<IActionResult> Rpt_Summary_InAndReturnSup([FromQuery] RptSummaryInAndReturnSupFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.ApprDTimeUTCFrom.HasValue) filter.ApprDTimeUTCFrom = DateTime.Today.AddMonths(-2);
        if (!filter.ApprDTimeUTCTo.HasValue) filter.ApprDTimeUTCTo = DateTime.Today;
        await LoadReportLookupsAsync();
        ViewBag.Customers = await w3.GetCustomersAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptSummaryInAndReturnSupAsync(filter));
    }

    /// <summary>Màn 10 W3: Báo cáo tồn kho theo kỳ 12 tháng (port 1:1 Rpt_Summary_QtyInvByPeriod.cshtml — Rpt_Summary_QtyInvByPeriod).</summary>
    public async Task<IActionResult> Rpt_Summary_QtyInvByPeriod([FromQuery] RptSummaryQtyInvByPeriodFilter filter, [FromServices] ITurboBWave3Service w3)
    {
        if (!filter.YearRpt.HasValue) filter.YearRpt = DateTime.Today.Year;
        await LoadReportLookupsAsync();
        ViewBag.Filter = filter;
        return View(await w3.GetRptSummaryQtyInvByPeriodAsync(filter));
    }
}

public class MstBrandController(ITurboBWave3Service w3) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 11 W3: Danh mục Nhãn hàng (port 1:1 BindDataMstBrand.cshtml — Mst_Brand).</summary>
    public async Task<IActionResult> Index([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return View(await w3.SearchBrandsAsync(filter));
    }

    public async Task<IActionResult> BindDataMstBrand([FromQuery] MstMasterFilter filter)
    {
        ViewBag.Filter = filter;
        return PartialView("BindDataMstBrand", await w3.SearchBrandsAsync(filter));
    }

    public async Task<IActionResult> ModalCreate()
        => PartialView("ModalCreate", new MstBrand());

    public async Task<IActionResult> ModalUpdate(string? code)
    {
        var item = string.IsNullOrWhiteSpace(code) ? new MstBrand() : (await w3.GetBrandAsync(code) ?? new MstBrand());
        return PartialView("ModalCreate", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstBrand input)
    {
        try
        {
            var saved = await w3.CreateBrandAsync(input, Actor());
            TempData["Success"] = $"Đã tạo nhãn hiệu '{saved.BrandCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string brandCode, MstBrandUpdateReq req)
    {
        try
        {
            var saved = await w3.UpdateBrandAsync(brandCode, req, Actor());
            TempData["Success"] = $"Đã cập nhật nhãn hiệu '{saved.BrandCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string code)
    {
        var r = await w3.DeleteBrandAsync(code, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMulti(List<string> brandCodes)
    {
        var count = await w3.DeleteBrandsMultiAsync(brandCodes, Actor());
        TempData[count > 0 ? "Success" : "Error"] = count > 0
            ? $"Đã xóa {count} nhãn hiệu."
            : "Vui lòng chọn ít nhất một nhãn hiệu để xóa.";
        return RedirectToAction(nameof(Index));
    }
}

public class Sys_AccessController(ITurboBWave3Service w3) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 12 W3: Phân quyền Menu &amp; Gán FUNC vào Menu (port 1:1 GetFunction.cshtml — Sys_Access).</summary>
    public async Task<IActionResult> Index(string? menuCode)
    {
        var menus = await w3.GetSysMenusAsync();
        var selected = string.IsNullOrWhiteSpace(menuCode)
            ? (menus.FirstOrDefault()?.ObjectCode ?? "")
            : menuCode.Trim().ToUpperInvariant();

        ViewBag.SelectedMenu = selected;
        ViewBag.SysFuncs = await w3.GetSysFuncsAsync();
        ViewBag.AssignedFuncs = string.IsNullOrWhiteSpace(selected) ? new List<string>() : await w3.GetMenuFunctionsAsync(selected);
        ViewBag.GroupAccess = string.IsNullOrWhiteSpace(selected) ? new List<SysMenuGroupAccessRow>() : await w3.GetMenuGroupAccessAsync(selected);
        return View(menus);
    }

    public async Task<IActionResult> GetFunction(string objectcode)
    {
        ViewBag.ObjectCode = objectcode;
        ViewBag.SelectedList = string.IsNullOrWhiteSpace(objectcode) ? new List<string>() : await w3.GetMenuFunctionsAsync(objectcode);
        return PartialView("GetFunction", await w3.GetSysFuncsAsync());
    }

    public async Task<IActionResult> ShowDetailData(string objectcode)
    {
        ViewBag.ObjectCode = objectcode;
        return PartialView("ShowDetailData", string.IsNullOrWhiteSpace(objectcode) ? new List<SysMenuGroupAccessRow>() : await w3.GetMenuGroupAccessAsync(objectcode));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFuncObjectInMenu(string menuCode, List<string>? functionCodes)
    {
        try
        {
            var saved = await w3.SaveMenuFunctionsAsync(new SysAccessMenuFuncSaveReq(menuCode, functionCodes ?? []), Actor());
            TempData["Success"] = $"Đã gán {saved.Count} chức năng vào menu '{menuCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Index), new { menuCode });
    }
}
