using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 4 FULL 1:1 ROUND-TRIP (6 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave4ApiController(IWave4Service w4, IWave3Service w3, IWmsService wms) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    // ── Màn 1 & 2: InvFInvAudit/Audit & Action ──

    [HttpGet("inv-audit/search")]
    public async Task<IActionResult> SearchAudits([FromQuery] AuditSearchFilter filter)
    {
        var res = await w4.SearchAuditsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(a => new
            {
                a.Id, ifInvAudNo = a.Code, a.WarehouseId, invCodeAudit = a.Warehouse?.Code, invNameAudit = a.Warehouse?.Name,
                ifInvAuditStatus = a.Status.ToString().ToUpperInvariant(), a.Remark,
                a.UserCodeCreate, a.UserNameCreate, a.CreatedAt, a.CreatedBy, a.ApprovedAt, a.ApprovedBy, a.FinishedAt, a.FinishedBy,
                lineCount = a.Lines.Count, auditedLineCount = a.Lines.Count(l => l.FlagAudit)
            })
        });
    }

    [HttpPost("inv-audit/{id:int}/action")]
    public async Task<IActionResult> ExecuteAuditAction(int id, [FromBody] AuditActionReq req)
    {
        var r = await w4.ExecuteAuditActionAsync(id, req.Lines ?? [], Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var audit = await w3.GetAuditAsync(id);
        return Ok(new
        {
            ok = true, msg = r.Msg,
            data = new
            {
                audit!.Id, ifInvAudNo = audit.Code, status = audit.Status.ToString().ToUpperInvariant(),
                lines = audit.Lines.Select(l => new
                {
                    l.Id, l.ProductId, productCode = l.Product?.Code, l.InvCodeInit, l.InvCodeActual,
                    l.QtyInit, l.QtyActual, l.DiffQty, l.FlagExist, l.FlagAudit, l.InventoryAction, l.ValAudit, l.Remark
                })
            }
        });
    }

    [HttpPost("inv-audit/{id:int}/lines")]
    public async Task<IActionResult> AddOrUpdateAuditLine(int id, [FromBody] AuditActionLineInput req)
    {
        try
        {
            var l = await w4.AddOrUpdateAuditLineAsync(id, req, Actor());
            return Ok(new
            {
                ok = true,
                data = new
                {
                    l.Id, l.AuditId, l.ProductId, productCode = l.Product?.Code,
                    l.InvCodeInit, l.InvCodeActual, l.QtyInit, l.QtyActual, l.DiffQty, l.FlagExist, l.FlagAudit, l.InventoryAction
                }
            });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-audit/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> DeleteAuditLine(int id, int lineId)
    {
        var r = await w4.DeleteAuditLineAsync(id, lineId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 3 & 4: Inv_CostPriceHist & Calc ──

    [HttpGet("cost-price-hist")]
    public async Task<IActionResult> SearchCostPriceHist([FromQuery] CostPriceHistFilter filter)
    {
        var res = await w4.SearchCostPriceHistAsync(filter);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.PageCount, flagIsCurrent = filter.FlagIsCurrent, items = res.Items });
    }

    [HttpPost("cost-price-hist/add-multi")]
    public async Task<IActionResult> AddMultiCostPriceHist([FromBody] List<CostPriceHistInput> items)
    {
        try
        {
            var saved = await w4.AddMultiCostPriceHistAsync(items, Actor());
            return Ok(new { ok = true, count = saved.Count, items = saved.Select(x => new { x.Id, x.WarehouseId, x.InvCode, x.ProductId, x.ProductCodeUser, x.EffectDTimeUTC, x.UpInv, x.Remark }) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("cost-price-hist/upd-multi")]
    public async Task<IActionResult> UpdMultiCostPriceHist([FromBody] List<CostPriceHistUpdateInput> items)
    {
        try
        {
            var updated = await w4.UpdMultiCostPriceHistAsync(items, Actor());
            return Ok(new { ok = true, count = updated.Count, items = updated.Select(x => new { x.Id, x.InvCode, x.ProductId, productCode = x.Product?.Code, x.EffectDTimeUTC, x.UpInv, x.Remark }) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("cost-price-hist/calc")]
    public async Task<IActionResult> CalcCostPriceHist([FromQuery] CostPriceCalcFilter filter)
    {
        try { return Ok(await w4.CalcCostPriceHistAsync(filter)); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("cost-price-hist/calc/save")]
    public async Task<IActionResult> SaveCalcCostPriceHist([FromBody] CostPriceCalcSaveReq req)
    {
        try
        {
            var saved = await w4.SaveCalcCostPriceHistAsync(req.EffectDTimeUtc ?? DateTime.Today, req.Items ?? [], Actor());
            return Ok(new { ok = true, count = saved.Count, items = saved.Select(x => new { x.Id, x.WarehouseId, x.InvCode, x.ProductId, x.EffectDTimeUTC, x.UpInv, x.Remark }) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── Màn 5: InvF_MoveOrd (Lệnh điều chuyển kho) ──

    [HttpGet("inv-move-ord")]
    public async Task<IActionResult> SearchMoveOrds([FromQuery] MoveOrdSearchFilter filter)
    {
        var res = await w4.SearchMoveOrdsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(MapMoveOrdSummary)
        });
    }

    [HttpGet("inv-move-ord/{id:int}")]
    public async Task<IActionResult> GetMoveOrd(int id)
    {
        var mo = await w4.GetMoveOrdAsync(id);
        return mo == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound", error = "Không tìm thấy lệnh điều chuyển." })
            : Ok(MapMoveOrdDetail(mo));
    }

    [HttpPost("inv-move-ord")]
    public async Task<IActionResult> CreateMoveOrd([FromBody] MoveOrdSaveReq req)
    {
        try
        {
            var (lines, lots, serials) = await ToMoveOrdChildrenAsync(req);
            var saved = await w4.SaveMoveOrdAsync(ToMoveOrdEntity(req, 0), lines, lots, serials, Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapMoveOrdDetail(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-move-ord/{id:int}")]
    public async Task<IActionResult> UpdateMoveOrd(int id, [FromBody] MoveOrdSaveReq req)
    {
        try
        {
            var (lines, lots, serials) = await ToMoveOrdChildrenAsync(req);
            var saved = await w4.SaveMoveOrdAsync(ToMoveOrdEntity(req, id), lines, lots, serials, Actor(), isPartialUpdate: true);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapMoveOrdDetail(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-move-ord/{id:int}/approve")]
    public async Task<IActionResult> ApproveMoveOrd(int id)
    {
        var r = await w4.ApproveMoveOrdAsync(id, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        return Ok(new { ok = true, msg = r.Msg, data = MapMoveOrdDetail((await w4.GetMoveOrdAsync(id))!) });
    }

    [HttpPost("inv-move-ord/{id:int}/cancel")]
    public async Task<IActionResult> CancelMoveOrd(int id)
    {
        var r = await w4.CancelMoveOrdAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpDelete("inv-move-ord/{id:int}")]
    public async Task<IActionResult> DeleteMoveOrd(int id)
    {
        var r = await w4.DeleteMoveOrdAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 6: InvFInventoryReturnSup (Paged Search & Delete) ──

    [HttpGet("inv-return-sup/search")]
    public async Task<IActionResult> SearchReturnSups([FromQuery] ReturnSupSearchFilter filter)
    {
        var res = await w4.SearchReturnSupsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(r => new
            {
                r.Id, ifInvReturnSupNo = r.Code, r.WarehouseId, invCodeOut = r.Warehouse?.Code, invNameOut = r.Warehouse?.Name,
                r.CustomerCode, r.CustomerName, r.OrderNo, r.OrderType, ifInvInNo = r.InvInNo,
                r.TotalValReturnSup, r.TotalValReturnSupDesc, r.TotalValReturnSupAfterDesc,
                totalQty = r.TotalQty, lineCount = r.Lines.Count,
                ifReturnSupStatus = r.Status.ToString().ToUpperInvariant(), r.PostedDocCode,
                r.CreatedAt, r.CreatedBy, r.ApprovedAt, r.ApprovedBy
            })
        });
    }

    [HttpDelete("inv-return-sup/{id:int}")]
    public async Task<IActionResult> DeleteReturnSup(int id)
    {
        var r = await w4.DeleteReturnSupAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Helpers & Mappers ──

    private static InvMoveOrd ToMoveOrdEntity(MoveOrdSaveReq r, int id) => new()
    {
        Id = id,
        Code = r.IfMoNo ?? "",
        MoveOrdType = r.MoveOrdType ?? (id > 0 ? "" : "CHUYEN_KHO"),
        FromWarehouseId = r.FromWarehouseId,
        ToWarehouseId = r.ToWarehouseId,
        InvAudNo = r.InvAudNo,
        Remark = r.Remark
    };

    private async Task<(List<InvMoveOrdLine>? lines, List<InvMoveOrdLot>? lots, List<InvMoveOrdSerial>? serials)> ToMoveOrdChildrenAsync(MoveOrdSaveReq req)
    {
        var prods = (await wms.ProductsAsync()).ToDictionary(p => p.Id);
        List<InvMoveOrdLine>? lines = req.Lines?.Select(l =>
        {
            prods.TryGetValue(l.ProductId, out var p);
            return new InvMoveOrdLine
            {
                ProductId = l.ProductId,
                Qty = l.Qty,
                UpMove = l.UpMove ?? 0m,
                VatRate = l.VatRate ?? 0m,
                UnitCode = l.UnitCode ?? p?.Uom,
                InvCodeOut = l.InvCodeOutActual ?? req.InvCodeOut,
                InvCodeIn = l.InvCodeInActual ?? req.InvCodeIn,
                FlagLot = l.FlagLot,
                FlagSerial = l.FlagSerial,
                Remark = l.Remark
            };
        }).ToList();

        List<InvMoveOrdLot>? lots = req.Lots?.Select(l => new InvMoveOrdLot
        {
            ProductId = l.ProductId,
            InvCodeOut = l.InvCodeOutActual ?? req.InvCodeOut,
            InvCodeIn = l.InvCodeInActual ?? req.InvCodeIn,
            ProductLotNo = l.ProductLotNo ?? "",
            Qty = l.Qty
        }).ToList();

        List<InvMoveOrdSerial>? serials = req.Serials?.Select(s => new InvMoveOrdSerial
        {
            ProductId = s.ProductId,
            InvCodeOut = s.InvCodeOutActual ?? req.InvCodeOut,
            InvCodeIn = s.InvCodeInActual ?? req.InvCodeIn,
            SerialNo = s.SerialNo ?? "",
            ProductLotNo = s.ProductLotNo
        }).ToList();

        return (lines, lots, serials);
    }

    private static object MapMoveOrdSummary(InvMoveOrd m) => new
    {
        m.Id, ifMoNo = m.Code, m.MoveOrdType, m.FromWarehouseId, fromWarehouseCode = m.FromWarehouse?.Code, fromWarehouseName = m.FromWarehouse?.Name,
        m.ToWarehouseId, toWarehouseCode = m.ToWarehouse?.Code, toWarehouseName = m.ToWarehouse?.Name,
        m.InvAudNo, flagMoved = m.Status == InvFormStatus.Approve, m.PostedDocCode, m.Remark,
        status = m.Status.ToString().ToUpperInvariant(), totalQty = m.TotalQty, totalValMove = m.TotalValMove,
        lineCount = m.Lines.Count, m.CreatedAt, m.CreatedBy, m.ApprovedAt, m.ApprovedBy
    };

    private static object MapMoveOrdDetail(InvMoveOrd m) => new
    {
        m.Id, m.OrgId, ifMoNo = m.Code, m.MoveOrdType, m.FromWarehouseId, fromWarehouseCode = m.FromWarehouse?.Code, fromWarehouseName = m.FromWarehouse?.Name,
        m.ToWarehouseId, toWarehouseCode = m.ToWarehouse?.Code, toWarehouseName = m.ToWarehouse?.Name,
        m.InvAudNo, flagMoved = m.Status == InvFormStatus.Approve, m.PostedDocCode, m.Remark,
        status = m.Status.ToString().ToUpperInvariant(), totalQty = m.TotalQty, totalValMove = m.TotalValMove,
        m.CreatedAt, m.CreatedBy, m.UpdatedAt, m.UpdatedBy, m.ApprovedAt, m.ApprovedBy, m.CancelledAt, m.CancelledBy,
        lines = m.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
            l.InvCodeOut, l.InvCodeIn, l.Qty, l.UpMove, l.ValMove, l.VatRate, l.ValVat, l.ValAfterVat,
            l.UnitCode, l.FlagLot, l.FlagSerial, l.StatusDtl, l.Remark
        }),
        lots = m.Lots.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, l.InvCodeOut, l.InvCodeIn,
            l.ProductLotNo, l.Qty, l.Status
        }),
        serials = m.Serials.Select(s => new
        {
            s.Id, s.ProductId, productCode = s.Product?.Code, s.InvCodeOut, s.InvCodeIn,
            s.SerialNo, s.ProductLotNo, s.Status
        })
    };
}

// ── Wave 4 API Request DTOs ──

public class AuditActionReq
{
    public List<AuditActionLineInput>? Lines { get; set; }
}

public class CostPriceCalcSaveReq
{
    public DateTime? EffectDTimeUtc { get; set; }
    public List<CostPriceCalcSaveItem>? Items { get; set; }
}

public class MoveOrdSaveReq
{
    public string? IfMoNo { get; set; }
    public string? MoveOrdType { get; set; }
    public string? InvAudNo { get; set; }
    public int FromWarehouseId { get; set; }
    public int ToWarehouseId { get; set; }
    public string? InvCodeOut { get; set; }
    public string? InvCodeIn { get; set; }
    public string? Remark { get; set; }
    public List<MoveOrdLineReq>? Lines { get; set; }
    public List<MoveOrdLotReq>? Lots { get; set; }
    public List<MoveOrdSerialReq>? Serials { get; set; }
}

public class MoveOrdLineReq
{
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public decimal? UpMove { get; set; }
    public decimal? VatRate { get; set; }
    public string? UnitCode { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? InvCodeInActual { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? Remark { get; set; }
}

public class MoveOrdLotReq
{
    public int ProductId { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? InvCodeInActual { get; set; }
    public string? ProductLotNo { get; set; }
    public decimal Qty { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiredDate { get; set; }
}

public class MoveOrdSerialReq
{
    public int ProductId { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? InvCodeInActual { get; set; }
    public string? SerialNo { get; set; }
    public string? ProductLotNo { get; set; }
}
