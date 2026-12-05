using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 8 FINAL-B (9 MÀN HÌNH S→T CANONICAL)
// Tách file ApiV1TurboBWave8Controller.cs + Partial PUT anti-wipe + 0 mã lỗi bịa.
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1/w8")]
[Produces("application/json")]
public class ApiV1TurboBWave8Controller(ITurboBWave8Service w8) : ControllerBase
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

    // Màn 1: Inv_CostPriceHist/Templates
    [HttpGet("cost-price-hist")]
    public async Task<IActionResult> GetCostPriceHist([FromQuery] string? productCode, [FromQuery] string? invCode, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await w8.GetCostPriceHistTemplatesAsync(productCode, invCode, q, page, pageSize));

    [HttpPost("cost-price-hist")]
    public async Task<IActionResult> SaveCostPriceHist([FromBody] CostPriceHistSaveReq req)
    {
        try { return Ok(await w8.SaveCostPriceHistAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("cost-price-hist/{id:int}")]
    public async Task<IActionResult> UpdateCostPriceHistPartial(int id, [FromBody] CostPriceHistPartialReq req)
    {
        try { return Ok(await w8.UpdateCostPriceHistPartialAsync(id, req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpDelete("cost-price-hist/{id:int}")]
    public async Task<IActionResult> DeleteCostPriceHist(int id)
    {
        try { await w8.DeleteCostPriceHistAsync(id); return Ok(new { deleted = true, id }); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 2 & 3: InvF_InventoryOut/TemplateExportCross & Template_ScriptsExportCross
    [HttpGet("inv-out/export-cross")]
    public async Task<IActionResult> GetExportCross([FromQuery] string? ifInvOutNo)
        => Ok(await w8.GetExportCrossTemplateAsync(ifInvOutNo));

    [HttpPost("inv-out/export-cross")]
    public async Task<IActionResult> SaveExportCrossBatch([FromBody] ExportCrossBatchSaveReq req)
    {
        try { return Ok(await w8.SaveExportCrossBatchAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPost("inv-out/attach-files")]
    public async Task<IActionResult> AddAttachFile([FromBody] AttachFileCreateReq req)
    {
        try { return Ok(await w8.AddAttachFileAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("inv-out/attach-files/{id:int}")]
    public async Task<IActionResult> UpdateAttachFilePartial(int id, [FromBody] AttachFilePartialReq req)
    {
        try { return Ok(await w8.UpdateAttachFilePartialAsync(id, req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpDelete("inv-out/attach-files/{id:int}")]
    public async Task<IActionResult> DeleteAttachFile(int id)
    {
        try { await w8.DeleteAttachFileAsync(id); return Ok(new { deleted = true, id }); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 4: InvFInventoryReturnSup/Template_Scripts
    [HttpGet("return-sup/template-scripts")]
    public async Task<IActionResult> GetReturnSupScripts([FromQuery] string? ifInvReturnSupNo)
        => Ok(await w8.GetReturnSupTemplateScriptsAsync(ifInvReturnSupNo));

    [HttpPost("return-sup/template-scripts")]
    public async Task<IActionResult> SaveReturnSupScripts([FromBody] ReturnSupBatchSaveReq req)
    {
        try { return Ok(await w8.SaveReturnSupTemplateScriptsAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 5: InvFInvAudit/Template
    [HttpGet("inv-audit/template")]
    public async Task<IActionResult> GetAuditTemplate([FromQuery] string? ifInvAudNo)
        => Ok(await w8.GetAuditTemplateAsync(ifInvAudNo));

    [HttpPost("inv-audit/template")]
    public async Task<IActionResult> SaveAuditTemplate([FromBody] AuditTemplateSaveReq req)
    {
        try { return Ok(await w8.SaveAuditTemplateAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPut("inv-audit/template/{id:int}")]
    public async Task<IActionResult> UpdateAuditTemplatePartial(int id, [FromBody] AuditTemplatePartialReq req)
    {
        try { return Ok(await w8.UpdateAuditTemplatePartialAsync(id, req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    [HttpPost("inv-audit/template/apply")]
    public async Task<IActionResult> ApplyAuditTemplate([FromQuery] string templateCode, [FromQuery] string ifInvAudNo)
    {
        try { return Ok(new { appliedLines = await w8.ApplyAuditTemplateToAuditAsync(templateCode, ifInvAudNo, Actor()) }); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 6: InvF_InventoryCusReturn/showOptionProductInOrder
    [HttpGet("cus-return/option-products-order")]
    public async Task<IActionResult> GetOptionProductInOrder([FromQuery] string? customerCodeSys, [FromQuery] string? ifInvOutNo, [FromQuery] string? ifInvCusReturnNo, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await w8.GetOptionProductInOrderAsync(customerCodeSys, ifInvOutNo, ifInvCusReturnNo, q, page, pageSize));

    [HttpPost("cus-return/option-products-order/apply")]
    public async Task<IActionResult> ApplyOptionProductInOrder([FromQuery] string ifInvCusReturnNo, [FromQuery] string? ifInvOutNo, [FromBody] List<string> productCodes)
    {
        try { return Ok(new { added = await w8.ApplyOptionProductInOrderAsync(ifInvCusReturnNo, ifInvOutNo, productCodes, Actor()) }); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 7: InvFInventoryReturnSup/showOptionProductInInvIn
    [HttpGet("return-sup/option-products-inv-in")]
    public async Task<IActionResult> GetOptionProductInInvIn([FromQuery] string? customerCodeSys, [FromQuery] string? ifInvInNo, [FromQuery] string? ifInvReturnSupNo, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await w8.GetOptionProductInInvInAsync(customerCodeSys, ifInvInNo, ifInvReturnSupNo, q, page, pageSize));

    [HttpPost("return-sup/option-products-inv-in/apply")]
    public async Task<IActionResult> ApplyOptionProductInInvIn([FromQuery] string ifInvReturnSupNo, [FromQuery] string? ifInvInNo, [FromBody] List<string> productCodes)
    {
        try { return Ok(new { added = await w8.ApplyOptionProductInInvInAsync(ifInvReturnSupNo, ifInvInNo, productCodes, Actor()) }); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 8: InvF_InventoryIn/showInvCodeInActual_Old
    [HttpGet("inv-in/inv-code-actual-old")]
    public async Task<IActionResult> GetInvInActualOld([FromQuery] string? ifInvInNo, [FromQuery] string? productCode, [FromQuery] string? flagHideBtn)
        => Ok(await w8.GetInvInActualOldAsync(ifInvInNo, productCode, flagHideBtn));

    [HttpPost("inv-in/inv-code-actual-old")]
    public async Task<IActionResult> SaveInvInActualOld([FromBody] InvInActualOldSaveReq req)
    {
        try { return Ok(await w8.SaveInvInLocationsOldAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }

    // Màn 9: InvF_InventoryIn/Scripts
    [HttpGet("inv-in/scripts")]
    public async Task<IActionResult> GetInvInScripts([FromQuery] string? ifInvInNo, [FromQuery] string? viewType)
        => Ok(await w8.GetInvInScriptsAsync(ifInvInNo, viewType));

    [HttpPost("inv-in/scripts/status")]
    public async Task<IActionResult> ChangeInvInStatus([FromBody] InvInStatusChangeReq req)
    {
        try { return Ok(await w8.ChangeInvInStatusAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BizError(ex); }
    }
}
