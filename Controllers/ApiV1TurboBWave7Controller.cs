using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 7 (12 MÀN HÌNH CANONICAL TỪ Z -> A)
// Tách file ApiV1TurboBWave7Controller.cs + Partial PUT anti-wipe + 0 mã lỗi bịa.
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1/w7")]
[Produces("application/json")]
public class ApiV1TurboBWave7Controller(ITurboBWave7Service w7) : ControllerBase
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult BizError(SkycicBizException ex)
    {
        var payload = new { error = ex.Message, errorCode = ex.ErrCode };
        if (ex.ErrCode.EndsWith("NotFound", StringComparison.OrdinalIgnoreCase))
            return NotFound(payload);
        if (ex.ErrCode.EndsWith("Exist", StringComparison.OrdinalIgnoreCase)
            || ex.ErrCode.EndsWith("InvalidStatus", StringComparison.OrdinalIgnoreCase)
            || ex.ErrCode.EndsWith("StatusNotMatched", StringComparison.OrdinalIgnoreCase))
            return Conflict(payload);
        return BadRequest(payload);
    }

    // Màn 1: InvF_InventoryOut/TabXacThuc
    [HttpGet("inv-out/qr")]
    public async Task<IActionResult> GetInvOutQr([FromQuery] string? ifInvOutNo, [FromQuery] string? qrCode, [FromQuery] string? productCode)
        => Ok(await w7.GetTabXacThucAsync(ifInvOutNo, qrCode, productCode));

    [HttpPost("inv-out/qr")]
    public async Task<IActionResult> AddInvOutQr([FromBody] InvOutQrCreateReq req)
    {
        try { return Ok(await w7.AddInvOutQrAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("inv-out/qr/{id:int}")]
    public async Task<IActionResult> UpdateInvOutQrPartial(int id, [FromBody] InvOutQrPartialReq req)
    {
        try { return Ok(await w7.UpdateInvOutQrPartialAsync(id, req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpDelete("inv-out/qr/{id:int}")]
    public async Task<IActionResult> DeleteInvOutQr(int id)
    {
        try { await w7.DeleteInvOutQrAsync(id); return Ok(new { deleted = true, id }); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 2: ModalCommon/ShowTonKhoPhanBo
    [HttpGet("modal/ton-kho-phan-bo")]
    public async Task<IActionResult> GetTonKhoPhanBo([FromQuery] string? ifInvOutNo, [FromQuery] string? productCode, [FromQuery] string? productCodeBase, [FromQuery] string? invBUPattern, [FromQuery] decimal? qty)
        => Ok(await w7.GetTonKhoPhanBoAsync(ifInvOutNo, productCode, productCodeBase, invBUPattern, qty));

    [HttpPost("modal/ton-kho-phan-bo")]
    public async Task<IActionResult> SaveTonKhoPhanBo([FromBody] SaveTonKhoPhanBoReq req)
    {
        try { return Ok(await w7.SaveTonKhoPhanBoAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 3: InvF_InventoryCusReturn/showInvCodeInActualCombo
    [HttpGet("cus-return/inv-code-actual-combo")]
    public async Task<IActionResult> GetCusReturnInvActualCombo([FromQuery] string? ifInvCusReturnNo, [FromQuery] string? productCode, [FromQuery] string? invBUPattern)
        => Ok(await w7.GetCusReturnInvActualAsync(ifInvCusReturnNo, productCode, invBUPattern, isCombo: true));

    [HttpPost("cus-return/inv-code-actual-combo")]
    public async Task<IActionResult> SaveCusReturnInvActualCombo([FromBody] SaveCusReturnInvActualReq req)
    {
        req.IsCombo = true;
        try { return Ok(await w7.SaveCusReturnInvActualAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 4: InvF_InventoryCusReturn/showInvCodeInActual
    [HttpGet("cus-return/inv-code-actual")]
    public async Task<IActionResult> GetCusReturnInvActual([FromQuery] string? ifInvCusReturnNo, [FromQuery] string? productCode, [FromQuery] string? invBUPattern)
        => Ok(await w7.GetCusReturnInvActualAsync(ifInvCusReturnNo, productCode, invBUPattern, isCombo: false));

    [HttpPost("cus-return/inv-code-actual")]
    public async Task<IActionResult> SaveCusReturnInvActual([FromBody] SaveCusReturnInvActualReq req)
    {
        req.IsCombo = false;
        try { return Ok(await w7.SaveCusReturnInvActualAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("cus-return/inv-code-actual/{lineId:int}")]
    public async Task<IActionResult> UpdateCusReturnInvActualPartial(int lineId, [FromBody] CusReturnInvActualPartialReq req)
    {
        try { return Ok(await w7.UpdateCusReturnInvActualLinePartialAsync(lineId, req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 5: Notification/Setting
    [HttpGet("notification/setting")]
    public async Task<IActionResult> GetNotificationSetting([FromQuery] string? userCode)
        => Ok(await w7.GetNotificationSettingAsync(userCode));

    [HttpPost("notification/setting")]
    public async Task<IActionResult> SaveNotificationSetting([FromBody] SaveNotificationSettingReq req)
    {
        try { return Ok(await w7.SaveNotificationSettingAsync(req, Actor(), isPartial: false)); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("notification/setting")]
    public async Task<IActionResult> UpdateNotificationSettingPartial([FromBody] SaveNotificationSettingReq req)
    {
        try { return Ok(await w7.SaveNotificationSettingAsync(req, Actor(), isPartial: true)); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 6: InvF_InventoryCusReturn/SearchProductInOrder
    [HttpGet("cus-return/products-in-order")]
    public async Task<IActionResult> SearchProductInOrder(
        [FromQuery] string? customerCode, [FromQuery] string? refNo, [FromQuery] string? refType,
        [FromQuery] string? productCode, [FromQuery] string? productName, [FromQuery] string? invCode,
        [FromQuery] int page = 1, [FromQuery] int recordCount = 10)
        => Ok(await w7.SearchProductInOrderAsync(customerCode, refNo, refType, productCode, productName, invCode, page, recordCount));

    // Màn 7: InvFInventoryReturnSup/SearchProductInInvIn
    [HttpGet("return-sup/products-in-inv-in")]
    public async Task<IActionResult> SearchProductInInvIn(
        [FromQuery] string? customerCode, [FromQuery] string? ifInvInNo,
        [FromQuery] string? productCode, [FromQuery] string? productName,
        [FromQuery] int page = 1, [FromQuery] int recordCount = 10)
        => Ok(await w7.SearchProductInInvInAsync(customerCode, ifInvInNo, productCode, productName, page, recordCount));

    // Màn 8: InvFInvAudit/SearchProduct
    [HttpGet("inv-audit/search-products")]
    public async Task<IActionResult> SearchAuditProducts(
        [FromQuery] string? productCode, [FromQuery] string? productGroup, [FromQuery] string? invBUPattern,
        [FromQuery] int page = 1, [FromQuery] int recordCount = 10)
        => Ok(await w7.SearchAuditProductsAsync(productCode, productGroup, invBUPattern, page, recordCount));

    // Màn 9: InvF_InventoryCusReturn/SearchInvInType
    [HttpGet("cus-return/search-inv-in-type")]
    public async Task<IActionResult> SearchInvInType([FromQuery] string? txtSearch, [FromQuery] int page = 1, [FromQuery] int recordCount = 10)
        => Ok(await w7.SearchInvInTypesAsync(txtSearch, page, recordCount));

    // Màn 10: InvF_InventoryCusReturn/SearchInventoryIn
    [HttpGet("cus-return/search-inventory-in")]
    public async Task<IActionResult> SearchInventoryIn([FromQuery] string? txtSearch, [FromQuery] int page = 1, [FromQuery] int recordCount = 10)
        => Ok(await w7.SearchInventoriesInAsync(txtSearch, page, recordCount));

    // Màn 11: InvF_InventoryCusReturn/SearchCustomer
    [HttpGet("cus-return/search-customer")]
    public async Task<IActionResult> SearchCustomer([FromQuery] string? txtSearch, [FromQuery] int page = 1, [FromQuery] int recordCount = 10)
        => Ok(await w7.SearchCustomersAsync(txtSearch, page, recordCount));

    // Màn 12: Report/RptSv_Rpt_InvoiceSummary_01
    [HttpGet("reports/invoice-summary-01")]
    public async Task<IActionResult> GetInvoiceSummary01(
        [FromQuery] string? fromDate, [FromQuery] string? toDate, [FromQuery] string? mst, [FromQuery] string? invoiceType,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try { return Ok(await w7.GetInvoiceSummaryReportAsync(fromDate, toDate, mst, invoiceType, page, pageSize)); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPost("reports/invoice-summary-01")]
    public async Task<IActionResult> SaveInvoiceSummary01([FromBody] InvoiceSummarySaveReq req)
    {
        try { return Ok(await w7.SaveInvoiceSummaryAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("reports/invoice-summary-01/{id:int}")]
    public async Task<IActionResult> UpdateInvoiceSummary01Partial(int id, [FromBody] InvoiceSummaryPartialReq req)
    {
        try { return Ok(await w7.UpdateInvoiceSummaryPartialAsync(id, req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }
}
