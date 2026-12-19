using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 2 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiTurboBWave2Controller(ITurboBWave2Service w2) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── Màn 1: Rpt_InventoryInDtl ──
    [HttpGet("reports/inv-in-dtl")]
    public async Task<IActionResult> GetRptInventoryInDtl([FromQuery] RptInventoryInDtlFilter filter)
    {
        var res = await w2.GetRptInventoryInDtlAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            sumQty = res.SumQty,
            sumValInvIn = res.SumValInvIn,
            sumValVAT = res.SumValVAT,
            sumValInAfterDesc = res.SumValInAfterDesc,
            items = res.Page.Items
        });
    }

    // ── Màn 2: Rpt_Inv_InventoryBalance ──
    [HttpGet("reports/inv-balance")]
    public async Task<IActionResult> GetRptInvBalance([FromQuery] RptInvBalanceFilter filter)
    {
        var res = await w2.GetRptInvInventoryBalanceAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            sumTotalValInv = res.SumTotalValInv,
            items = res.Page.Items
        });
    }

    // ── Màn 3: Rpt_InvF_WarehouseCard ──
    [HttpGet("reports/warehouse-card")]
    public async Task<IActionResult> GetRptWarehouseCard([FromQuery] RptWarehouseCardFilter filter)
    {
        var res = await w2.GetRptInvFWarehouseCardAsync(filter);
        return Ok(new
        {
            totalCount = res.Page.TotalCount,
            page = res.Page.Page,
            pageSize = res.Page.PageSize,
            pageCount = res.Page.PageCount,
            openingBalance = res.OpeningBalance,
            closingBalance = res.ClosingBalance,
            items = res.Page.Items
        });
    }

    // ── Màn 4: Rpt_Inventory_In_Out_Inv ──
    [HttpGet("reports/in-out-inv")]
    public async Task<IActionResult> GetRptInOutInv([FromQuery] RptInOutInvFilter filter)
    {
        var res = await w2.GetRptInventoryInOutInvAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 5: Rpt_Inv_InventoryBalance_Minimum ──
    [HttpGet("reports/inv-balance-minimum")]
    public async Task<IActionResult> GetRptInvBalanceMinimum([FromQuery] RptInvBalanceMinimumFilter filter)
    {
        var res = await w2.GetRptInvInventoryBalanceMinimumAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 6: Rpt_Inv_InventoryBalance_StorageTime ──
    [HttpGet("reports/inv-balance-storagetime")]
    public async Task<IActionResult> GetRptInvBalanceStorageTime([FromQuery] RptInvBalanceStorageTimeFilter filter)
    {
        var res = await w2.GetRptInvInventoryBalanceStorageTimeAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    // ── Màn 7: Mst_Unit ──
    [HttpGet("mst-units")]
    public async Task<IActionResult> ListUnits([FromQuery] MstMasterFilter filter)
    {
        var res = await w2.SearchUnitsAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("mst-units/{code}")]
    public async Task<IActionResult> GetUnit(string code)
    {
        var item = await w2.GetUnitAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Unit_CheckDB_UnitCodeNotFound", error = $"Không tìm thấy đơn vị '{code}'." })
            : Ok(item);
    }

    [HttpPost("mst-units")]
    public async Task<IActionResult> CreateUnit([FromBody] MstUnit input)
    {
        try { return Ok(new { ok = true, data = await w2.CreateUnitAsync(input, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("mst-units/{code}")]
    public async Task<IActionResult> UpdateUnit(string code, [FromBody] MstUnitUpdateReq req)
    {
        try { return Ok(new { ok = true, data = await w2.UpdateUnitAsync(code, req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("mst-units/{code}")]
    public async Task<IActionResult> DeleteUnit(string code)
    {
        var r = await w2.DeleteUnitAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 8: Mst_CustomerGroup ──
    [HttpGet("mst-customer-groups")]
    public async Task<IActionResult> ListCustomerGroups([FromQuery] MstMasterFilter filter)
    {
        var res = await w2.SearchCustomerGroupsAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("mst-customer-groups/{code}")]
    public async Task<IActionResult> GetCustomerGroup(string code)
    {
        var item = await w2.GetCustomerGroupAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_CustomerGroup_CheckDB_OrganNotFound", error = $"Không tìm thấy nhóm khách hàng '{code}'." })
            : Ok(item);
    }

    [HttpPost("mst-customer-groups")]
    public async Task<IActionResult> CreateCustomerGroup([FromBody] MstCustomerGroup input)
    {
        try { return Ok(new { ok = true, data = await w2.CreateCustomerGroupAsync(input, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("mst-customer-groups/{code}")]
    public async Task<IActionResult> UpdateCustomerGroup(string code, [FromBody] MstCustomerGroupUpdateReq req)
    {
        try { return Ok(new { ok = true, data = await w2.UpdateCustomerGroupAsync(code, req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("mst-customer-groups/{code}")]
    public async Task<IActionResult> DeleteCustomerGroup(string code)
    {
        var r = await w2.DeleteCustomerGroupAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 9: Mst_CustomerSource ──
    [HttpGet("mst-customer-sources")]
    public async Task<IActionResult> ListCustomerSources([FromQuery] MstMasterFilter filter)
    {
        var res = await w2.SearchCustomerSourcesAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("mst-customer-sources/{code}")]
    public async Task<IActionResult> GetCustomerSource(string code)
    {
        var item = await w2.GetCustomerSourceAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_CustomerSource_CheckDB_OrganNotFound", error = $"Không tìm thấy nguồn khách hàng '{code}'." })
            : Ok(item);
    }

    [HttpPost("mst-customer-sources")]
    public async Task<IActionResult> CreateCustomerSource([FromBody] MstCustomerSource input)
    {
        try { return Ok(new { ok = true, data = await w2.CreateCustomerSourceAsync(input, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("mst-customer-sources/{code}")]
    public async Task<IActionResult> UpdateCustomerSource(string code, [FromBody] MstCustomerSourceUpdateReq req)
    {
        try { return Ok(new { ok = true, data = await w2.UpdateCustomerSourceAsync(code, req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("mst-customer-sources/{code}")]
    public async Task<IActionResult> DeleteCustomerSource(string code)
    {
        var r = await w2.DeleteCustomerSourceAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 10: Mst_ProductGroup ──
    [HttpGet("mst-product-groups")]
    public async Task<IActionResult> ListProductGroups([FromQuery] MstMasterFilter filter)
    {
        var res = await w2.SearchProductGroupsAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("mst-product-groups/{code}")]
    public async Task<IActionResult> GetProductGroup(string code)
    {
        var item = await w2.GetProductGroupAsync(code);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_ProductGroup_CheckDB_ProductGroupNotFound", error = $"Không tìm thấy nhóm hàng hóa '{code}'." })
            : Ok(item);
    }

    [HttpPost("mst-product-groups")]
    public async Task<IActionResult> CreateProductGroup([FromBody] MstProductGroup input)
    {
        try { return Ok(new { ok = true, data = await w2.CreateProductGroupAsync(input, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("mst-product-groups/{code}")]
    public async Task<IActionResult> UpdateProductGroup(string code, [FromBody] MstProductGroupUpdateReq req)
    {
        try { return Ok(new { ok = true, data = await w2.UpdateProductGroupAsync(code, req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("mst-product-groups/{code}")]
    public async Task<IActionResult> DeleteProductGroup(string code)
    {
        var r = await w2.DeleteProductGroupAsync(code, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 11: Mst_UserMapInventory ──
    [HttpGet("user-map-inventory/{invCode}")]
    public async Task<IActionResult> GetUserMapInventory(string invCode)
        => Ok(new { invCode, items = await w2.GetUserMapInventoryByInvAsync(invCode) });

    [HttpPost("user-map-inventory")]
    public async Task<IActionResult> SaveUserMapInventory([FromBody] UserMapInventorySaveReq req)
    {
        try { return Ok(new { ok = true, items = await w2.SaveUserMapInventoryAsync(req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── Màn 12: Sys_Group + Sys_UserInGroup + Sys_Access ──
    [HttpGet("sys-groups")]
    public async Task<IActionResult> ListSysGroups([FromQuery] MstMasterFilter filter)
    {
        var res = await w2.SearchSysGroupsAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items });
    }

    [HttpGet("sys-groups/{groupCode}")]
    public async Task<IActionResult> GetSysGroup(string groupCode)
    {
        var item = await w2.GetSysGroupAsync(groupCode);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", error = $"Không tìm thấy nhóm '{groupCode}'." })
            : Ok(new
            {
                group = item,
                users = await w2.GetUsersInGroupAsync(groupCode),
                accesses = await w2.GetAccessByGroupAsync(groupCode)
            });
    }

    [HttpPost("sys-groups")]
    public async Task<IActionResult> CreateSysGroup([FromBody] SysGroup input)
    {
        try { return Ok(new { ok = true, data = await w2.CreateSysGroupAsync(input, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("sys-groups/{groupCode}")]
    public async Task<IActionResult> UpdateSysGroup(string groupCode, [FromBody] SysGroupUpdateReq req)
    {
        try { return Ok(new { ok = true, data = await w2.UpdateSysGroupAsync(groupCode, req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("sys-groups/{groupCode}")]
    public async Task<IActionResult> DeleteSysGroup(string groupCode)
    {
        var r = await w2.DeleteSysGroupAsync(groupCode, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("sys-groups/{groupCode}/users")]
    public async Task<IActionResult> SaveGroupUsers(string groupCode, [FromBody] List<string> userCodes)
    {
        try { return Ok(new { ok = true, items = await w2.SaveUsersInGroupAsync(new SysGroupUsersSaveReq { GroupCode = groupCode, UserCodes = userCodes }, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("sys-groups/{groupCode}/access")]
    public async Task<IActionResult> SaveGroupAccess(string groupCode, [FromBody] List<string> objectCodes)
    {
        try { return Ok(new { ok = true, items = await w2.SaveAccessByGroupAsync(new SysGroupAccessSaveReq { GroupCode = groupCode, ObjectCodes = objectCodes }, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }
}
