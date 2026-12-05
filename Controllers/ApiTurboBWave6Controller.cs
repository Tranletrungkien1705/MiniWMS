using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 6 (12 MÀN HÌNH CANONICAL)
// Tách file TurboBWave6* + Partial PUT anti-wipe + 0 mã lỗi bịa.
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1/w6")]
[Produces("application/json")]
public class ApiTurboBWave6Controller(ITurboBWave6Service w6) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // Màn 1: Home/License
    [HttpGet("home/license")]
    public async Task<IActionResult> GetLicense([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string? mst, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await w6.GetLicenseDashboardAsync(fromDate, toDate, mst, page, pageSize));

    [HttpPost("home/license/temp-invoices")]
    public async Task<IActionResult> CreateTempInvoice([FromBody] InvoiceTempInvoiceCreateReq req)
    {
        try { return Ok(await w6.CreateTempInvoiceAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("home/license/temp-invoices/{tInvoiceCode}")]
    public async Task<IActionResult> UpdateTempInvoicePartial(string tInvoiceCode, [FromBody] InvoiceTempInvoicePartialReq req)
    {
        try { return Ok(await w6.UpdateTempInvoicePartialAsync(tInvoiceCode, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPost("home/license/buy")]
    public async Task<IActionResult> BuyLicense([FromBody] BuyInvoiceLicenseReq req)
    {
        try { return Ok(await w6.BuyInvoiceLicenseAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 2: InvF_InventoryCusReturn/Info_InvF_InventoryCusReturn
    [HttpGet("cus-return/info")]
    public async Task<IActionResult> GetCusReturnInfo([FromQuery] string? ifInvCusReturnNo, [FromQuery] bool createNew = false)
    {
        var dto = await w6.GetCusReturnInfoAsync(ifInvCusReturnNo, createNew);
        return Ok(new
        {
            dto.ViewType,
            header = new
            {
                dto.Header.Id,
                dto.Header.Code,
                dto.Header.InvInType,
                dto.Header.WarehouseId,
                dto.Header.CustomerCode,
                dto.Header.CustomerCodeSys,
                dto.Header.CustomerName,
                dto.Header.InvoiceNo,
                dto.Header.RefNo,
                dto.Header.RefNoSys,
                dto.Header.RefType,
                dto.Header.Remark,
                status = dto.Header.Status.ToString().ToUpperInvariant(),
                dto.Header.TotalValCusReturn,
                dto.Header.TotalValCusReturnDesc,
                dto.Header.TotalValVat,
                dto.Header.TotalValCusReturnAfterDesc
            },
            allDocs = dto.AllDocs.Select(d => new { d.Code, status = d.Status.ToString().ToUpperInvariant(), d.CustomerCode, d.RefNo }),
            lines = dto.Lines.Select(l => new
            {
                l.Id,
                productCode = l.Product?.Code,
                productName = l.Product?.Name,
                l.ActualLocation,
                l.UnitCode,
                l.Qty,
                l.UpCusReturn,
                l.ValCusReturnAfterDesc
            })
        });
    }

    [HttpPost("cus-return/info")]
    public async Task<IActionResult> SaveCusReturnInfo([FromBody] CusReturnInfoSaveReq req)
    {
        try
        {
            var s = await w6.SaveCusReturnInfoAsync(req, Actor());
            return Ok(new { s.Id, s.Code, s.InvInType, s.WarehouseId, s.CustomerCode, s.CustomerCodeSys, s.CustomerName, s.InvoiceNo, s.RefNo, s.RefNoSys, s.RefType, s.Remark, status = s.Status.ToString().ToUpperInvariant() });
        }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("cus-return/{ifInvCusReturnNo}/info")]
    public async Task<IActionResult> UpdateCusReturnInfoPartial(string ifInvCusReturnNo, [FromBody] CusReturnInfoPartialReq req)
    {
        try
        {
            var s = await w6.UpdateCusReturnInfoPartialAsync(ifInvCusReturnNo, req, Actor());
            return Ok(new { s.Id, s.Code, s.InvInType, s.WarehouseId, s.CustomerCode, s.CustomerCodeSys, s.CustomerName, s.InvoiceNo, s.RefNo, s.RefNoSys, s.RefType, s.Remark, status = s.Status.ToString().ToUpperInvariant() });
        }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 3: InvF_InventoryCusReturn/LoadLot
    [HttpGet("cus-return/lots")]
    public async Task<IActionResult> GetCusReturnLots([FromQuery] string? ifInvCusReturnNo, [FromQuery] string? productCode)
        => Ok(await w6.GetCusReturnLotsAsync(ifInvCusReturnNo, productCode));

    [HttpPost("cus-return/lots")]
    public async Task<IActionResult> SaveCusReturnLots([FromBody] SaveCusReturnLotsReq req)
    {
        try { return Ok(await w6.SaveCusReturnLotsAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 4: InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross
    [HttpGet("inv-out/export-cross-table")]
    public async Task<IActionResult> GetExportCrossTable([FromQuery] string? ifInvOutNo)
        => Ok(await w6.GetExportCrossTableAsync(ifInvOutNo));

    [HttpPost("inv-out/export-cross-table")]
    public async Task<IActionResult> SaveExportCrossLine([FromBody] SaveExportCrossLineReq req)
    {
        try { return Ok(await w6.SaveExportCrossLineAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 5: Mst_Product/LoadData
    [HttpGet("products/load-data")]
    public async Task<IActionResult> LoadProductHierarchy([FromQuery] string? prcode, [FromQuery] string? q)
        => Ok(await w6.LoadProductHierarchyAsync(prcode, q));

    // Màn 6: LoadData/LoadMst_Area
    [HttpGet("load-data/areas")]
    public async Task<IActionResult> GetAreas([FromQuery] string? q, [FromQuery] string? areaCode, [FromQuery] string? customerCodeSys, [FromQuery] bool activeOnly = false)
        => Ok(await w6.GetAreaTreeAsync(q, areaCode, customerCodeSys, activeOnly));

    [HttpPost("load-data/areas")]
    public async Task<IActionResult> CreateArea([FromBody] MstAreaCreateReq req)
    {
        try { return Ok(await w6.CreateAreaAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("load-data/areas/{areaCode}")]
    public async Task<IActionResult> UpdateAreaPartial(string areaCode, [FromBody] MstAreaPartialReq req)
    {
        try { return Ok(await w6.UpdateAreaPartialAsync(areaCode, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpDelete("load-data/areas/{areaCode}")]
    public async Task<IActionResult> DeleteArea(string areaCode)
    {
        try { await w6.DeleteAreaAsync(areaCode); return Ok(new { success = true }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 7: Sys_User/LoadMst_Customer
    [HttpGet("sys-user/customers")]
    public async Task<IActionResult> LoadCustomers([FromQuery] string? mst, [FromQuery] bool dealerOnly = true, [FromQuery] string? q = null)
        => Ok(await w6.LoadCustomersByMstAsync(mst, dealerOnly, q));

    // Màn 8: LoadData/LoadMst_CustomerGroup (parent + self-cycle)
    [HttpGet("load-data/customer-groups")]
    public async Task<IActionResult> GetCustomerGroups([FromQuery] string? q, [FromQuery] bool activeOnly = false)
        => Ok(await w6.GetCustomerGroupsAsync(q, activeOnly));

    [HttpPost("load-data/customer-groups")]
    public async Task<IActionResult> CreateCustomerGroup([FromBody] MstCustomerGroupCreateReq req)
    {
        try { return Ok(await w6.CreateCustomerGroupAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("load-data/customer-groups/{code}")]
    public async Task<IActionResult> UpdateCustomerGroupPartial(string code, [FromBody] MstCustomerGroupPartialReq req)
    {
        try { return Ok(await w6.UpdateCustomerGroupPartialAsync(code, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpDelete("load-data/customer-groups/{code}")]
    public async Task<IActionResult> DeleteCustomerGroup(string code)
    {
        try { await w6.DeleteCustomerGroupAsync(code); return Ok(new { success = true }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 9: LoadData/LoadMst_CustomerSource (parent + self-cycle)
    [HttpGet("load-data/customer-sources")]
    public async Task<IActionResult> GetCustomerSources([FromQuery] string? q, [FromQuery] bool activeOnly = false)
        => Ok(await w6.GetCustomerSourcesAsync(q, activeOnly));

    [HttpPost("load-data/customer-sources")]
    public async Task<IActionResult> CreateCustomerSource([FromBody] MstCustomerSourceCreateReq req)
    {
        try { return Ok(await w6.CreateCustomerSourceAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("load-data/customer-sources/{code}")]
    public async Task<IActionResult> UpdateCustomerSourcePartial(string code, [FromBody] MstCustomerSourcePartialReq req)
    {
        try { return Ok(await w6.UpdateCustomerSourcePartialAsync(code, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpDelete("load-data/customer-sources/{code}")]
    public async Task<IActionResult> DeleteCustomerSource(string code)
    {
        try { await w6.DeleteCustomerSourceAsync(code); return Ok(new { success = true }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 10 & 11: LoadMst_District & LoadMst_DistrictInSolution (trả [] khi provinceCode rỗng)
    [HttpGet("load-data/provinces")]
    public async Task<IActionResult> GetProvinces()
        => Ok(await w6.GetProvincesAsync());

    [HttpGet("load-data/districts")]
    public async Task<IActionResult> LoadDistricts([FromQuery] string? provinceCode, [FromQuery] string? q = null, [FromQuery] bool activeOnly = true)
        => Ok(await w6.LoadDistrictsByProvinceAsync(provinceCode, q, activeOnly));

    [HttpGet("admin-base/districts")]
    public async Task<IActionResult> LoadDistrictsInSolution([FromQuery] string? provinceCode, [FromQuery] string? q = null, [FromQuery] bool activeOnly = true)
        => Ok(await w6.LoadDistrictsByProvinceAsync(provinceCode, q, activeOnly));

    [HttpPost("load-data/districts")]
    public async Task<IActionResult> CreateDistrict([FromBody] MstDistrictCreateReq req)
    {
        try { return Ok(await w6.CreateDistrictAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("load-data/districts/{districtCode}")]
    public async Task<IActionResult> UpdateDistrictPartial(string districtCode, [FromBody] MstDistrictPartialReq req)
    {
        try { return Ok(await w6.UpdateDistrictPartialAsync(districtCode, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 12: LoadData/LoadMst_GovIDType
    [HttpGet("load-data/gov-id-types")]
    public async Task<IActionResult> LoadGovIdTypes([FromQuery] string? q = null, [FromQuery] bool activeOnly = false)
        => Ok(await w6.LoadGovIdTypesAsync(q, activeOnly));

    [HttpPost("load-data/gov-id-types")]
    public async Task<IActionResult> CreateGovIdType([FromBody] MstGovIdTypeCreateReq req)
    {
        try { return Ok(await w6.CreateGovIdTypeAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPut("load-data/gov-id-types/{govIdType}")]
    public async Task<IActionResult> UpdateGovIdTypePartial(string govIdType, [FromBody] MstGovIdTypePartialReq req)
    {
        try { return Ok(await w6.UpdateGovIdTypePartialAsync(govIdType, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }
}
