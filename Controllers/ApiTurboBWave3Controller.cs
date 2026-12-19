using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 3 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiTurboBWave3Controller(ITurboBWave3Service w3) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── Màn 1: Rpt_Inv_InventoryBalance_ByInvCodeLeaf ──
    [HttpGet("reports/inv-balance-leaf")]
    public async Task<IActionResult> GetRptInvBalanceByLeaf([FromQuery] RptInvBalanceByInvCodeLeafFilter filter)
    {
        var res = await w3.GetRptInvInventoryBalanceByInvCodeLeafAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            sumTotalValInv = res.SumTotalValInv,
            sumInvPercent = res.SumInvPercent,
            items = res.Page.Items
        });
    }

    // ── Màn 2: Rpt_Inv_InventoryBalance_ByStorageMonth ──
    [HttpGet("reports/inv-balance-storage-month")]
    public async Task<IActionResult> GetRptInvBalanceByStorageMonth([FromQuery] RptInvBalanceByStorageMonthFilter filter)
    {
        var res = await w3.GetRptInvInventoryBalanceByStorageMonthAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            sumTotalValInv = res.SumTotalValInv,
            sumInvPercent = res.SumInvPercent,
            items = res.Page.Items
        });
    }

    // ── Màn 3: Rpt_Inv_InventoryBalance_Extend ──
    [HttpGet("reports/inv-balance-extend")]
    public async Task<IActionResult> GetRptInvBalanceExtend([FromQuery] RptInvBalanceExtendFilter filter)
    {
        var res = await w3.GetRptInvInventoryBalanceExtendAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 4: Rpt_InvBalLot_MaxExpiredDateByInv ──
    [HttpGet("reports/inv-bal-lot-expired")]
    public async Task<IActionResult> GetRptInvBalLotExpired([FromQuery] RptInvBalLotMaxExpiredFilter filter)
    {
        var res = await w3.GetRptInvBalLotMaxExpiredDateByInvAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 5: Rpt_MapDeliveryOrder_ByInvFIOut ──
    [HttpGet("reports/map-delivery-order-tb")]
    public async Task<IActionResult> GetRptMapDeliveryOrder([FromQuery] RptMapDeliveryOrderFilter filter)
    {
        var res = await w3.GetRptMapDeliveryOrderByInvFIOutAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            todayDate = res.TodayDate.ToString("yyyy-MM-dd"),
            listDates = res.ListDates.Select(d => d.ToString("yyyy-MM-dd")),
            items = res.Page.Items
        });
    }

    // ── Màn 6: Rpt_Summary_In_Out ──
    [HttpGet("reports/summary-in-out")]
    public async Task<IActionResult> GetRptSummaryInOut([FromQuery] RptSummaryInOutFilter filter)
    {
        var res = await w3.GetRptSummaryInOutAsync(filter);
        return Ok(new
        {
            yearRpt = res.YearRpt,
            productCodeUser = res.ProductCodeUser,
            productName = res.ProductName,
            unitCode = res.UnitCode,
            items = res.Rows
        });
    }

    // ── Màn 7: Rpt_Summary_In_Out_Sup_Pivot ──
    [HttpGet("reports/summary-in-out-sup-pivot")]
    public async Task<IActionResult> GetRptSummaryInOutSupPivot([FromQuery] RptSummaryInOutSupPivotFilter filter)
    {
        var res = await w3.GetRptSummaryInOutSupPivotAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 8: Rpt_Summary_In_Pivot ──
    [HttpGet("reports/summary-in-pivot")]
    public async Task<IActionResult> GetRptSummaryInPivot([FromQuery] RptSummaryInPivotFilter filter)
    {
        var res = await w3.GetRptSummaryInPivotAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 9: Rpt_Summary_InAndReturnSup ──
    [HttpGet("reports/summary-in-and-return-sup")]
    public async Task<IActionResult> GetRptSummaryInAndReturnSup([FromQuery] RptSummaryInAndReturnSupFilter filter)
    {
        var res = await w3.GetRptSummaryInAndReturnSupAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 10: Rpt_Summary_QtyInvByPeriod ──
    [HttpGet("reports/summary-qty-inv-period")]
    public async Task<IActionResult> GetRptSummaryQtyInvByPeriod([FromQuery] RptSummaryQtyInvByPeriodFilter filter)
    {
        var res = await w3.GetRptSummaryQtyInvByPeriodAsync(filter);
        return Ok(new
        {
            yearRpt = res.YearRpt,
            productCodeUser = res.ProductCodeUser,
            productName = res.ProductName,
            unitCode = res.UnitCode,
            mu_UnitName = res.mu_UnitName,
            items = res.Rows
        });
    }

    // ── Màn 11: Mst_Brand ──
    [HttpGet("mst-brands")]
    public async Task<IActionResult> ListBrands([FromQuery] MstMasterFilter filter)
    {
        var res = await w3.SearchBrandsAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("mst-brands/{brandCode}")]
    public async Task<IActionResult> GetBrand(string brandCode)
    {
        var item = await w3.GetBrandAsync(brandCode);
        return item == null
            ? NotFound(new { error = $"Không tìm thấy nhãn hiệu '{brandCode}'.", errorCode = "ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound" })
            : Ok(item);
    }

    [HttpPost("mst-brands")]
    public async Task<IActionResult> CreateBrand([FromBody] MstBrand input)
    {
        try
        {
            var created = await w3.CreateBrandAsync(input, Actor());
            return CreatedAtAction(nameof(GetBrand), new { brandCode = created.BrandCode }, created);
        }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("mst-brands/{brandCode}")]
    public async Task<IActionResult> UpdateBrand(string brandCode, [FromBody] MstBrandUpdateReq req)
    {
        try { return Ok(await w3.UpdateBrandAsync(brandCode, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpDelete("mst-brands/{brandCode}")]
    public async Task<IActionResult> DeleteBrand(string brandCode)
    {
        var r = await w3.DeleteBrandAsync(brandCode, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : NotFound(new { ok = false, error = r.Msg, errorCode = r.ErrCode });
    }

    // ── Màn 12: Sys_Access / GetFunction ──
    [HttpGet("sys-access/menus")]
    public async Task<IActionResult> GetSysMenus()
        => Ok(new { items = await w3.GetSysMenusAsync() });

    [HttpGet("sys-access/functions/{menuCode}")]
    public async Task<IActionResult> GetMenuFunctions(string menuCode)
        => Ok(new
        {
            menuCode,
            assigned = await w3.GetMenuFunctionsAsync(menuCode),
            allFuncs = await w3.GetSysFuncsAsync(),
            groups = await w3.GetMenuGroupAccessAsync(menuCode)
        });

    [HttpPost("sys-access/functions")]
    public async Task<IActionResult> SaveMenuFunctions([FromBody] SysAccessMenuFuncSaveReq req)
    {
        try { return Ok(new { ok = true, items = await w3.SaveMenuFunctionsAsync(req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }
}
