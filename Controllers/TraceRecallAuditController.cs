using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

/// <summary>
/// REST API v1 cho Phả hệ Lô hàng &amp; Mô phỏng Thu hồi (erp-recall-simulation-lot-genealogy)
/// và Nhật ký Kiểm toán cấp trường (erp-audit-trail-field-diff).
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class TraceRecallAuditController(
    ILotGenealogyService genealogySvc,
    IAuditTrailService auditSvc) : ControllerBase
{
    private string Actor() =>
        User?.Identity?.Name
        ?? User?.FindFirstValue("email")
        ?? User?.FindFirstValue("sub")
        ?? "api";

    // ── 1. Lot Genealogy & Mock Recall ──

    [HttpGet("trace/genealogy")]
    public async Task<IActionResult> GetGenealogyCatalog(CancellationToken ct)
    {
        var data = await genealogySvc.ListCatalogAsync(ct);
        return Ok(data);
    }

    [HttpGet("trace/genealogy/{lotOrSerial}")]
    public async Task<IActionResult> TraceGenealogy(
        string lotOrSerial,
        [FromQuery] string? direction = "BOTH",
        [FromQuery] int maxDepth = 8,
        CancellationToken ct = default)
    {
        var decoded = Uri.UnescapeDataString(lotOrSerial ?? "");
        var res = await genealogySvc.TraceGenealogyAsync(decoded, direction, maxDepth, ct);
        return Ok(res);
    }

    [HttpGet("recalls")]
    public async Task<IActionResult> ListRecalls(CancellationToken ct)
    {
        var items = await genealogySvc.ListCampaignsAsync(ct);
        return Ok(new { items, total = items.Count });
    }

    [HttpPost("recalls/simulate")]
    public async Task<IActionResult> SimulateRecall([FromBody] SimulateRecallRequest req, CancellationToken ct)
    {
        var (ok, msg, campaign, trace) = await genealogySvc.SimulateRecallAsync(req, Actor(), ct);
        return ok
            ? Ok(new { ok = true, msg, campaign, trace })
            : BadRequest(new { ok = false, error = msg, trace });
    }

    [HttpPost("recalls/{id:int}/quarantine")]
    public async Task<IActionResult> QuarantineRecall(int id, [FromBody] QuarantineRecallRequest? req, CancellationToken ct)
    {
        var (ok, msg, campaign, updatedStocks) = await genealogySvc.QuarantineRecallAsync(id, req ?? new QuarantineRecallRequest(), Actor(), ct);
        if (!ok && campaign == null && msg.Contains("Không tìm thấy", StringComparison.OrdinalIgnoreCase))
            return NotFound(new { ok = false, error = msg });

        return ok
            ? Ok(new { ok = true, msg, campaign, updatedStocks })
            : BadRequest(new { ok = false, error = msg, campaign });
    }

    // ── 2. Enterprise Audit Trail & Field-Level Diff ──

    [HttpGet("audit-trail")]
    public async Task<IActionResult> ListAuditTrail(
        [FromQuery] string? entityType,
        [FromQuery] string? entityId,
        [FromQuery] string? actor,
        [FromQuery] string? action,
        [FromQuery] string? q,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
    {
        var data = await auditSvc.QueryAsync(entityType, entityId, actor, action, q, from, to, page, pageSize, ct);
        return Ok(data);
    }

    [HttpGet("audit-trail/{entryId:int}/diff")]
    public async Task<IActionResult> GetAuditDiff(int entryId, CancellationToken ct)
    {
        var detail = await auditSvc.GetDiffAsync(entryId, ct);
        return detail == null
            ? NotFound(new { ok = false, error = "Không tìm thấy bản ghi nhật ký kiểm toán." })
            : Ok(detail);
    }

    [HttpPost("audit-trail/{entryId:int}/restore-preview")]
    public async Task<IActionResult> PreviewAuditRestore(int entryId, CancellationToken ct)
    {
        var preview = await auditSvc.PreviewRestoreAsync(entryId, ct);
        return preview == null
            ? NotFound(new { ok = false, error = "Không tìm thấy bản ghi nhật ký kiểm toán để xem trước khôi phục." })
            : Ok(preview);
    }
}
