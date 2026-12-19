using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 1 (10 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiTurboBController(ITurboBService tb) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── Màn 1: Rpt_InvF_InventoryOutDtl ──
    [HttpGet("reports/inv-out-dtl")]
    public async Task<IActionResult> GetRptInvOutDtl([FromQuery] RptInvOutDtlFilter filter)
    {
        var res = await tb.GetRptInvOutDtlAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            sumQty = res.SumQty,
            sumUPInv = res.SumUPInv,
            sumTotalUPInv = res.SumTotalUPInv,
            items = res.Page.Items
        });
    }

    // ── Màn 2: WG_Rpt_Inv_InventoryBalance ──
    [HttpGet("dashboard-rpt/inventory-balance")]
    public async Task<IActionResult> GetWgInventoryBalance([FromQuery] string? invCodes, [FromQuery] string? q, [FromQuery] string? productGrpCode)
    {
        var list = string.IsNullOrWhiteSpace(invCodes)
            ? null
            : invCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var items = await tb.GetWgInventoryBalanceAsync(new WgInvBalanceFilter { InvCodes = list, Q = q, ProductGrpCode = productGrpCode });
        return Ok(new { totalCount = items.Count, items });
    }

    // ── Màn 3: WG_Rpt_Summary_In_Pivot ──
    [HttpGet("dashboard-rpt/summary-in-pivot")]
    public async Task<IActionResult> GetWgSummaryInPivot([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string? invCodes, [FromQuery] string? invInOutType, [FromQuery] string? q)
    {
        var list = string.IsNullOrWhiteSpace(invCodes)
            ? null
            : invCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var items = await tb.GetWgSummaryInPivotAsync(new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = list, InvInOutType = invInOutType, Q = q });
        return Ok(new { totalCount = items.Count, items });
    }

    // ── Màn 4: WG_Rpt_Summary_Out_Pivot ──
    [HttpGet("dashboard-rpt/summary-out-pivot")]
    public async Task<IActionResult> GetWgSummaryOutPivot([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string? invCodes, [FromQuery] string? invInOutType, [FromQuery] string? q)
    {
        var list = string.IsNullOrWhiteSpace(invCodes)
            ? null
            : invCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var items = await tb.GetWgSummaryOutPivotAsync(new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = list, InvInOutType = invInOutType, Q = q });
        return Ok(new { totalCount = items.Count, items });
    }

    // ── Màn 5: Mst_ColumnConfigGroup ──
    [HttpGet("column-config-groups")]
    public async Task<IActionResult> ListColumnConfigGroups([FromQuery] MstMasterFilter filter)
    {
        var res = await tb.SearchColumnConfigGroupsAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("column-config-groups/{code}")]
    public async Task<IActionResult> GetColumnConfigGroup(string code)
    {
        var item = await tb.GetColumnConfigGroupAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_ColumnConfigGroup_CheckDB_ColumnConfigGrpCodeNotFound", error = $"Không tìm thấy nhóm '{code}'." })
            : Ok(item);
    }

    [HttpPost("column-config-groups")]
    public async Task<IActionResult> CreateColumnConfigGroup([FromBody] MstColumnConfigGroup input)
    {
        try
        {
            var saved = await tb.CreateColumnConfigGroupAsync(input, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("column-config-groups/{code}")]
    public async Task<IActionResult> UpdateColumnConfigGroup(string code, [FromBody] MstColumnConfigGroupUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateColumnConfigGroupAsync(code, req, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("column-config-groups/{code}")]
    public async Task<IActionResult> DeleteColumnConfigGroup(string code)
    {
        var r = await tb.DeleteColumnConfigGroupAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 6: Mst_Inventory ──
    [HttpGet("mst-inventories")]
    public async Task<IActionResult> ListMstInventories([FromQuery] MstMasterFilter filter)
    {
        var res = await tb.SearchMstInventoriesAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("mst-inventories/{invCode}")]
    public async Task<IActionResult> GetMstInventory(string invCode)
    {
        var item = await tb.GetMstInventoryAsync(invCode);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound", error = $"Không tìm thấy kho '{invCode}'." })
            : Ok(item);
    }

    [HttpPost("mst-inventories")]
    public async Task<IActionResult> CreateMstInventory([FromBody] MstInventory input)
    {
        try
        {
            var saved = await tb.CreateMstInventoryAsync(input, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("mst-inventories/{invCode}")]
    public async Task<IActionResult> UpdateMstInventory(string invCode, [FromBody] MstInventoryUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateMstInventoryAsync(invCode, req, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("mst-inventories/{invCode}")]
    public async Task<IActionResult> DeleteMstInventory(string invCode)
    {
        var r = await tb.DeleteMstInventoryAsync(invCode, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 7: Mst_InventoryLevelType ──
    [HttpGet("inv-level-types")]
    public async Task<IActionResult> ListInvLevelTypes([FromQuery] MstMasterFilter filter)
    {
        var res = await tb.SearchInventoryLevelTypesAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("inv-level-types/{code}")]
    public async Task<IActionResult> GetInvLevelType(string code)
    {
        var item = await tb.GetInventoryLevelTypeAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_InventoryLevelType_CheckDB_InvLevelTypeNotFound", error = $"Không tìm thấy cấp kho '{code}'." })
            : Ok(item);
    }

    [HttpPost("inv-level-types")]
    public async Task<IActionResult> CreateInvLevelType([FromBody] MstInventoryLevelType input)
    {
        try
        {
            var saved = await tb.CreateInventoryLevelTypeAsync(input, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-level-types/{code}")]
    public async Task<IActionResult> UpdateInvLevelType(string code, [FromBody] MstInventoryLevelTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInventoryLevelTypeAsync(code, req, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-level-types/{code}")]
    public async Task<IActionResult> DeleteInvLevelType(string code)
    {
        var r = await tb.DeleteInventoryLevelTypeAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 8: Mst_InventoryType ──
    [HttpGet("inv-types")]
    public async Task<IActionResult> ListInvTypes([FromQuery] MstMasterFilter filter)
    {
        var res = await tb.SearchInventoryTypesAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("inv-types/{code}")]
    public async Task<IActionResult> GetInvType(string code)
    {
        var item = await tb.GetInventoryTypeAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_InventoryType_CheckDB_InvTypeNotFound", error = $"Không tìm thấy loại kho '{code}'." })
            : Ok(item);
    }

    [HttpPost("inv-types")]
    public async Task<IActionResult> CreateInvType([FromBody] MstInventoryType input)
    {
        try
        {
            var saved = await tb.CreateInventoryTypeAsync(input, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-types/{code}")]
    public async Task<IActionResult> UpdateInvType(string code, [FromBody] MstInventoryTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInventoryTypeAsync(code, req, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-types/{code}")]
    public async Task<IActionResult> DeleteInvType(string code)
    {
        var r = await tb.DeleteInventoryTypeAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 9: Mst_InvInType ──
    [HttpGet("inv-in-types")]
    public async Task<IActionResult> ListInvInTypes([FromQuery] MstMasterFilter filter)
    {
        var res = await tb.SearchInvInTypesAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("inv-in-types/{code}")]
    public async Task<IActionResult> GetInvInType(string code)
    {
        var item = await tb.GetInvInTypeAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_InvInType_CheckDB_InvInTypeNotFound", error = $"Không tìm thấy loại nhập kho '{code}'." })
            : Ok(item);
    }

    [HttpPost("inv-in-types")]
    public async Task<IActionResult> CreateInvInType([FromBody] MstInvInType input)
    {
        try
        {
            var saved = await tb.CreateInvInTypeAsync(input, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-in-types/{code}")]
    public async Task<IActionResult> UpdateInvInType(string code, [FromBody] MstInvInTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInvInTypeAsync(code, req, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-in-types/{code}")]
    public async Task<IActionResult> DeleteInvInType(string code)
    {
        var r = await tb.DeleteInvInTypeAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 10: Mst_InvOutType ──
    [HttpGet("inv-out-types")]
    public async Task<IActionResult> ListInvOutTypes([FromQuery] MstMasterFilter filter)
    {
        var res = await tb.SearchInvOutTypesAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("inv-out-types/{code}")]
    public async Task<IActionResult> GetInvOutType(string code)
    {
        var item = await tb.GetInvOutTypeAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_InvOutType_CheckDB_InvOutTypeNotFound", error = $"Không tìm thấy loại xuất kho '{code}'." })
            : Ok(item);
    }

    [HttpPost("inv-out-types")]
    public async Task<IActionResult> CreateInvOutType([FromBody] MstInvOutType input)
    {
        try
        {
            var saved = await tb.CreateInvOutTypeAsync(input, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-out-types/{code}")]
    public async Task<IActionResult> UpdateInvOutType(string code, [FromBody] MstInvOutTypeUpdateReq req)
    {
        try
        {
            var saved = await tb.UpdateInvOutTypeAsync(code, req, Actor());
            return Ok(new { ok = true, data = saved });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-out-types/{code}")]
    public async Task<IActionResult> DeleteInvOutType(string code)
    {
        var r = await tb.DeleteInvOutTypeAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }
}
