using Microsoft.AspNetCore.Mvc;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

[ApiController]
[Route("api/v1")]
public class WmsClosingController(IWmsClosingService svc) : ControllerBase
{
    private string Actor => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── InvF_TempPrint ──

    [HttpGet("inv-temp-print/types")]
    public async Task<IActionResult> GetTempPrintTypes()
        => Ok(await svc.GetTempPrintTypesAsync());

    [HttpGet("inv-temp-print")]
    public async Task<IActionResult> ListTempPrints(
        [FromQuery] string? q,
        [FromQuery] string? tempPrintType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15)
        => Ok(await svc.ListTempPrintsAsync(q, tempPrintType, flagActive, page, pageSize));

    [HttpGet("inv-temp-print/{id:int}")]
    public async Task<IActionResult> GetTempPrint(int id)
    {
        var item = await svc.GetTempPrintAsync(id);
        return item == null ? NotFound(new { error = "Không tìm thấy mẫu in kho." }) : Ok(item);
    }

    [HttpPost("inv-temp-print")]
    public async Task<IActionResult> CreateTempPrint([FromBody] TempPrintUpsertReq req)
    {
        var (ok, err, data) = await svc.CreateTempPrintAsync(req, Actor);
        return ok ? Ok(new { ok = true, data }) : BadRequest(new { ok = false, error = err });
    }

    [HttpPut("inv-temp-print/{id:int}")]
    public async Task<IActionResult> UpdateTempPrint(int id, [FromBody] TempPrintUpsertReq req)
    {
        var (ok, err, data) = await svc.UpdateTempPrintAsync(id, req, Actor);
        if (!ok) return err?.Contains("Không tìm thấy") == true ? NotFound(new { ok = false, error = err }) : BadRequest(new { ok = false, error = err });
        return Ok(new { ok = true, data });
    }

    [HttpDelete("inv-temp-print/{id:int}")]
    public async Task<IActionResult> DeleteTempPrint(int id)
    {
        var (ok, err) = await svc.DeleteTempPrintAsync(id);
        return ok ? Ok(new { ok = true, msg = "Đã xóa mẫu in kho." }) : NotFound(new { ok = false, error = err });
    }

    [HttpPost("inv-temp-print/{id:int}/preview")]
    public async Task<IActionResult> PreviewTempPrint(int id, [FromBody] TempPrintPreviewReq? req)
    {
        var (ok, err, preview) = await svc.PreviewTempPrintAsync(id, req);
        return ok ? Ok(preview) : NotFound(new { ok = false, error = err });
    }

    [HttpGet("inv-temp-print/{id:int}/pdf")]
    [HttpGet("export/temp-print/{id:int}.pdf")]
    public async Task<IActionResult> PrintTempPrintPdf(int id, [FromQuery] int? docId = null, [FromQuery] string? docCode = null)
    {
        var bytes = await svc.RenderTempPrintPdfAsync(id, docId, docCode);
        return bytes == null
            ? NotFound(new { error = $"Không tìm thấy mẫu in #{id}." })
            : File(bytes, "application/pdf", $"MiniWMS-MauIn-{id}.pdf");
    }

    // ── Print Template Designer (/api/v1/temp-print) ──

    [HttpGet("temp-print")]
    public async Task<IActionResult> ListTempPrintConfigs(
        [FromQuery] string? q,
        [FromQuery] string? docType,
        [FromQuery] string? type,
        [FromQuery] string? tempPrintType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        => Ok(await svc.ListTempPrintConfigsAsync(q, docType ?? type ?? tempPrintType, flagActive, page, pageSize));

    [HttpGet("temp-print/{id:int}")]
    public async Task<IActionResult> GetTempPrintConfig(int id)
    {
        var item = await svc.GetTempPrintConfigAsync(id);
        return item == null ? NotFound(new { error = "Không tìm thấy mẫu in kho." }) : Ok(item);
    }

    [HttpPost("temp-print")]
    public async Task<IActionResult> CreateTempPrintConfig([FromBody] TempPrintConfigReq req)
    {
        var (ok, err, data) = await svc.CreateTempPrintConfigAsync(req, Actor);
        return ok ? StatusCode(201, new { ok = true, data }) : BadRequest(new { ok = false, error = err });
    }

    [HttpPut("temp-print/{id:int}")]
    public async Task<IActionResult> UpdateTempPrintConfig(int id, [FromBody] TempPrintConfigReq req)
    {
        var (ok, err, data) = await svc.UpdateTempPrintConfigAsync(id, req, Actor);
        if (!ok) return err?.Contains("Không tìm thấy") == true ? NotFound(new { ok = false, error = err }) : BadRequest(new { ok = false, error = err });
        return Ok(new { ok = true, data });
    }

    [HttpDelete("temp-print/{id:int}")]
    public async Task<IActionResult> DeleteTempPrintConfig(int id)
    {
        var (ok, err, statusCode) = await svc.DeleteTempPrintConfigAsync(id);
        if (!ok) return StatusCode(statusCode, new { ok = false, error = err });
        return Ok(new { ok = true, msg = "Đã xóa mẫu in kho." });
    }

    [HttpGet("temp-print/{id:int}/preview-pdf")]
    public async Task<IActionResult> PreviewTempPrintVinaPdf(int id, [FromQuery] int? docId = null, [FromQuery] string? docCode = null)
    {
        var bytes = await svc.RenderTempPrintPreviewVinaPdfAsync(id, docId, docCode);
        return bytes == null
            ? NotFound(new { error = $"Không tìm thấy mẫu in #{id}." })
            : File(bytes, "application/pdf", $"MiniWMS-TempPrint-{id}-preview.pdf");
    }

    // ── MasterServer ──

    [HttpPost("master-server/login")]
    public async Task<IActionResult> MasterServerLogin([FromBody] MasterServerLoginReq req)
        => Ok(await svc.MasterServerLoginAsync(req));

    [HttpPost("master-server/seq/next")]
    public async Task<IActionResult> MasterServerNextSeq([FromBody] MasterServerSeqReq req)
        => Ok(await svc.MasterServerNextSeqAsync(req));

    [HttpGet("master-server/seq/{seqType}")]
    public async Task<IActionResult> MasterServerNextSeqGet(string seqType, [FromQuery] string? prefix)
        => Ok(await svc.MasterServerNextSeqAsync(new MasterServerSeqReq(seqType, prefix)));

    [HttpGet("master-server/networks")]
    public async Task<IActionResult> MasterServerNetworks([FromQuery] string? q)
        => Ok(await svc.MasterServerNetworksAsync(q));

    [HttpGet("master-server/nnt/{mst}")]
    public async Task<IActionResult> MasterServerNnt(string mst)
        => Ok(await svc.MasterServerNntAsync(mst));

    [HttpGet("master-server/health")]
    public async Task<IActionResult> MasterServerHealth()
        => Ok(await svc.MasterServerHealthAsync());

    // ── ReportServer ──

    [HttpGet("report-server/inv-audit")]
    public async Task<IActionResult> ReportServerInvAudit([FromQuery] int? warehouseId, [FromQuery] string? status, [FromQuery] string? q)
        => Ok(await svc.ReportServerInvAuditAsync(warehouseId, status, q));

    [HttpGet("report-server/inv-out")]
    public async Task<IActionResult> ReportServerInvOut([FromQuery] int? warehouseId, [FromQuery] string? status, [FromQuery] string? q)
        => Ok(await svc.ReportServerInvOutAsync(warehouseId, status, q));

    [HttpGet("report-server/invoices")]
    public async Task<IActionResult> ReportServerInvoices([FromQuery] string? mst, [FromQuery] string? q)
        => Ok(await svc.ReportServerInvoicesAsync(mst, q));

    [HttpGet("report-server/nnt")]
    public async Task<IActionResult> ReportServerNnt([FromQuery] string? q)
        => Ok(await svc.ReportServerNntAsync(q));

    [HttpPost("report-server/render-pdf")]
    public async Task<IActionResult> ReportServerRenderPdf([FromBody] ReportServerPdfReq req)
    {
        var bytes = await svc.RenderReportServerPdfAsync(req);
        return File(bytes, "application/pdf", $"MiniWMS-ReportServer-{DateTime.Now:yyyyMMdd}.pdf");
    }

    // ── SysModules ──

    [HttpGet("sys-modules")]
    public async Task<IActionResult> ListSysModules([FromQuery] string? q, [FromQuery] string? solutionCode, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
        => Ok(await svc.ListSysModulesAsync(q, solutionCode, page, pageSize));

    [HttpGet("sys-modules/{moduleCode}")]
    public async Task<IActionResult> GetSysModule(string moduleCode)
    {
        var item = await svc.GetSysModuleAsync(moduleCode);
        return item == null ? NotFound(new { error = $"Không tìm thấy module '{moduleCode}'." }) : Ok(item);
    }

    [HttpPost("sys-modules")]
    public async Task<IActionResult> CreateSysModule([FromBody] SysModuleUpsertReq req)
    {
        var (ok, err, data) = await svc.CreateSysModuleAsync(req, Actor);
        return ok ? Ok(new { ok = true, data }) : BadRequest(new { ok = false, error = err });
    }

    [HttpPut("sys-modules/{moduleCode}")]
    public async Task<IActionResult> UpdateSysModule(string moduleCode, [FromBody] SysModuleUpsertReq req)
    {
        var (ok, err, data) = await svc.UpdateSysModuleAsync(moduleCode, req, Actor);
        return ok ? Ok(new { ok = true, data }) : NotFound(new { ok = false, error = err });
    }

    [HttpDelete("sys-modules/{moduleCode}")]
    public async Task<IActionResult> DeleteSysModule(string moduleCode)
    {
        var (ok, err) = await svc.DeleteSysModuleAsync(moduleCode);
        return ok ? Ok(new { ok = true, msg = $"Đã xóa module '{moduleCode}'." }) : NotFound(new { ok = false, error = err });
    }

    // ── MstDealer ──

    [HttpGet("mst-dealers")]
    public async Task<IActionResult> ListMstDealers([FromQuery] string? q, [FromQuery] string? provinceCode, [FromQuery] string? dlType, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
        => Ok(await svc.ListMstDealersAsync(q, provinceCode, dlType, page, pageSize));

    [HttpGet("mst-dealers/tree")]
    public async Task<IActionResult> GetMstDealerTree()
        => Ok(await svc.GetMstDealerTreeAsync());

    [HttpGet("mst-dealers/{dlCode}")]
    public async Task<IActionResult> GetMstDealer(string dlCode)
    {
        var item = await svc.GetMstDealerAsync(dlCode);
        return item == null ? NotFound(new { error = $"Không tìm thấy đại lý '{dlCode}'." }) : Ok(item);
    }

    [HttpPost("mst-dealers")]
    public async Task<IActionResult> CreateMstDealer([FromBody] MstDealerUpsertReq req)
    {
        var (ok, err, data) = await svc.CreateMstDealerAsync(req, Actor);
        return ok ? Ok(new { ok = true, data }) : BadRequest(new { ok = false, error = err });
    }

    [HttpPut("mst-dealers/{dlCode}")]
    public async Task<IActionResult> UpdateMstDealer(string dlCode, [FromBody] MstDealerUpsertReq req)
    {
        var (ok, err, data) = await svc.UpdateMstDealerAsync(dlCode, req, Actor);
        if (!ok) return err?.Contains("Không tìm thấy") == true ? NotFound(new { ok = false, error = err }) : BadRequest(new { ok = false, error = err });
        return Ok(new { ok = true, data });
    }

    [HttpDelete("mst-dealers/{dlCode}")]
    public async Task<IActionResult> DeleteMstDealer(string dlCode)
    {
        var (ok, err) = await svc.DeleteMstDealerAsync(dlCode);
        if (!ok) return err?.Contains("Không tìm thấy") == true ? NotFound(new { ok = false, error = err }) : BadRequest(new { ok = false, error = err });
        return Ok(new { ok = true, msg = $"Đã xóa đại lý '{dlCode}'." });
    }

    // ── InvoiceTempGroup Inventory Sync ──

    [HttpGet("invoice-temp-groups")]
    public async Task<IActionResult> ListInvoiceTempGroups([FromQuery] string? q, [FromQuery] string? vatType, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
        => Ok(await svc.ListInvoiceTempGroupsAsync(q, vatType, page, pageSize));

    [HttpPost("invoice-temp-groups")]
    public async Task<IActionResult> CreateInvoiceTempGroup([FromBody] InvoiceTempGroupUpsertReq req)
    {
        var (ok, err, data) = await svc.CreateInvoiceTempGroupAsync(req, Actor);
        return ok ? Ok(new { ok = true, data }) : BadRequest(new { ok = false, error = err });
    }

    [HttpPut("invoice-temp-groups/{code}")]
    public async Task<IActionResult> UpdateInvoiceTempGroup(string code, [FromBody] InvoiceTempGroupUpsertReq req)
    {
        var (ok, err, data) = await svc.UpdateInvoiceTempGroupAsync(code, req, Actor);
        return ok ? Ok(new { ok = true, data }) : NotFound(new { ok = false, error = err });
    }

    [HttpDelete("invoice-temp-groups/{code}")]
    public async Task<IActionResult> DeleteInvoiceTempGroup(string code)
    {
        var (ok, err) = await svc.DeleteInvoiceTempGroupAsync(code);
        return ok ? Ok(new { ok = true, msg = $"Đã xóa nhóm mẫu hóa đơn '{code}'." }) : NotFound(new { ok = false, error = err });
    }

    [HttpPost("invoice-temp-groups/sync-inventory")]
    public async Task<IActionResult> SyncInvoiceTempGroupsWithInventory()
        => Ok(await svc.SyncInvoiceTempGroupsWithInventoryAsync(Actor));
}
