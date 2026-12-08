using Microsoft.AspNetCore.Mvc;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

/// <summary>
/// REST API v1 cho Enterprise WMS Execution:
/// FEFO Allocation &amp; Stock Reservation, Bin Putaway, Cycle-Count Variance Approval,
/// Pick-Pack-Ship Wave Workflow &amp; Inventory Aging / Turnover BI.
/// </summary>
[ApiController]
[Route("api/v1/wms-pro")]
[Produces("application/json")]
public class ApiV1WmsEnterpriseController(IWmsEnterpriseService ent) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    // ── 1. FEFO Allocation & Stock Reservation ──

    [HttpGet("fefo-preview")]
    public async Task<IActionResult> PreviewFefo([FromQuery] int warehouseId, [FromQuery] int productId, [FromQuery] decimal qty = 1)
    {
        if (warehouseId <= 0 || productId <= 0)
            return BadRequest(new { ok = false, error = "Cần chọn Kho và Hàng hóa." });
        return Ok(await ent.PreviewFefoAsync(warehouseId, productId, qty));
    }

    [HttpGet("reservations")]
    public async Task<IActionResult> ListReservations([FromQuery] string? status, [FromQuery] int? warehouseId)
        => Ok(new { items = await ent.ListReservationsAsync(status, warehouseId) });

    [HttpPost("reservations")]
    public async Task<IActionResult> ReserveStock([FromBody] ReserveStockReq req)
    {
        var (ok, msg, items) = await ent.ReserveStockAsync(req, Actor());
        return ok ? Ok(new { ok, msg, items }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("reservations/{id:int}/release")]
    public async Task<IActionResult> ReleaseReservation(int id)
    {
        var r = await ent.ReleaseReservationAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    // ── 2. Bin Putaway Tasks ──

    [HttpGet("putaway-tasks")]
    public async Task<IActionResult> ListPutawayTasks([FromQuery] string? status, [FromQuery] int? warehouseId)
        => Ok(new { items = await ent.ListPutawayTasksAsync(status, warehouseId) });

    [HttpPost("putaway-tasks/from-doc/{docId:int}")]
    public async Task<IActionResult> GeneratePutawayFromDoc(int docId)
    {
        var (ok, msg, items) = await ent.GeneratePutawayTasksFromDocAsync(docId, Actor());
        return ok ? Ok(new { ok, msg, items }) : BadRequest(new { ok, error = msg });
    }

    public sealed class ConfirmPutawayReq { public string? ActualBinCode { get; set; } }

    [HttpPost("putaway-tasks/{id:int}/confirm")]
    public async Task<IActionResult> ConfirmPutaway(int id, [FromBody] ConfirmPutawayReq? req)
    {
        var r = await ent.ConfirmPutawayTaskAsync(id, req?.ActualBinCode ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    // ── 3. Cycle-Count Variance Approval (Draft -> Counted -> Approved -> Adjusted) ──

    [HttpGet("cycle-counts")]
    public async Task<IActionResult> ListCycleCounts([FromQuery] string? cycleStatus, [FromQuery] int? warehouseId)
        => Ok(new { items = await ent.ListCycleCountsAsync(cycleStatus, warehouseId) });

    [HttpPost("cycle-counts/{id:int}/submit-count")]
    public async Task<IActionResult> SubmitCycleCount(int id, [FromBody] SubmitCycleCountReq req)
    {
        var r = await ent.SubmitCycleCountAsync(id, req, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    [HttpPost("cycle-counts/{id:int}/approve-variance")]
    public async Task<IActionResult> ApproveCycleCountVariance(int id, [FromBody] ApproveVarianceReq? req)
    {
        var r = await ent.ApproveCycleCountVarianceAsync(id, req?.VarianceNote, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    [HttpPost("cycle-counts/{id:int}/adjust")]
    public async Task<IActionResult> AdjustCycleCount(int id)
    {
        var r = await ent.AdjustCycleCountAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    // ── 4. Pick-Pack-Ship Wave Workflow ──

    [HttpGet("pick-waves")]
    public async Task<IActionResult> ListPickWaves([FromQuery] string? status, [FromQuery] int? warehouseId)
        => Ok(new { items = await ent.ListPickWavesAsync(status, warehouseId) });

    [HttpPost("pick-waves")]
    public async Task<IActionResult> CreatePickWave([FromBody] CreatePickWaveReq req)
    {
        var (ok, msg, wave) = await ent.CreatePickWaveAsync(req, Actor());
        return ok ? Ok(new { ok, msg, data = wave }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("pick-waves/{id:int}/release")]
    public async Task<IActionResult> ReleasePickWave(int id)
    {
        var r = await ent.ReleasePickWaveAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    [HttpPost("pick-waves/{id:int}/tasks/{taskId:int}/pick")]
    public async Task<IActionResult> PickTask(int id, int taskId, [FromBody] PickTaskConfirmReq req)
    {
        var r = await ent.PickWaveTaskAsync(id, taskId, req.QtyPicked, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    [HttpPost("pick-waves/{id:int}/pack")]
    public async Task<IActionResult> PackWave(int id, [FromBody] PackWaveReq req)
    {
        var r = await ent.PackPickWaveAsync(id, req.CartonNo, req.SsccCode, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    [HttpPost("pick-waves/{id:int}/ship")]
    public async Task<IActionResult> ShipWave(int id, [FromBody] ShipWaveReq req)
    {
        var r = await ent.ShipPickWaveAsync(id, req, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    [HttpPost("pick-waves/{id:int}/deliver")]
    public async Task<IActionResult> DeliverWave(int id, [FromBody] DeliverWaveReq req)
    {
        var r = await ent.DeliverPickWaveAsync(id, req.PodSignedBy, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, error = r.Msg });
    }

    // ── 5. Inventory Aging & Turnover BI Report ──

    [HttpGet("bi/aging-turnover")]
    public async Task<IActionResult> GetAgingTurnoverBi([FromQuery] int? warehouseId, [FromQuery] string? q)
        => Ok(await ent.GetAgingTurnoverBiAsync(warehouseId, q));
}
