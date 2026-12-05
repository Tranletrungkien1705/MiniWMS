using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 5 FULL 1:1 ROUND-TRIP (10 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave5ApiController(IWave5Service w5, IInvOperationsService inv) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── Màn 1: InvF_InventoryIn Search / Delete / UpdBusinessGroupCode ──

    [HttpGet("inv-in/search")]
    public async Task<IActionResult> SearchInvIn([FromQuery] InvInSearchFilter filter)
    {
        var res = await w5.SearchInvInPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(d => new
            {
                d.Id, ifInvInNo = d.Code, d.ToWarehouseId, invCodeIn = d.ToWarehouse?.Code, invNameIn = d.ToWarehouse?.Name,
                invInType = d.InvType, d.CustomerCode, customerName = d.PartnerName, d.RefNo, d.RefType,
                d.InvoiceNo, d.InvoiceDate, d.InvoiceSign, d.BusinessGroupCode, d.FlagQr, d.UserDeliver,
                d.InvCfCode01, d.InvCfCode02, d.InvCfCode03,
                totalQty = d.TotalQty, totalValInAfterDesc = d.TotalValAfterDesc,
                ifInvInStatus = d.SkycicStatus, remark = d.Note,
                d.CreatedAt, d.CreatedBy, d.ApprovedAt, d.ApprovedBy
            })
        });
    }

    [HttpDelete("inv-in/{id:int}")]
    public async Task<IActionResult> DeleteInvIn(int id)
    {
        var r = await w5.DeleteInvInAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-in/upd-business-group")]
    public async Task<IActionResult> UpdInvInBusinessGroup([FromBody] UpdBusinessGroupReq req)
    {
        var r = await w5.UpdInvInBusinessGroupCodeAsync(req.Ids ?? [], req.BusinessGroupCode ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 2: InvF_InventoryInQR ──

    [HttpGet("inv-in/{id:int}/qr")]
    public async Task<IActionResult> GetInvInQr(int id)
    {
        var doc = await inv.GetInvInAsync(id);
        if (doc == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound", error = "Không tìm thấy phiếu nhập kho." });
        var qrs = await w5.ListInvInQrAsync(id);
        return Ok(new
        {
            docId = doc.Id, ifInvInNo = doc.Code, doc.FlagQr, status = doc.SkycicStatus,
            items = qrs.Select(q => new
            {
                q.Id, q.DocId, q.ProductId, productCode = q.Product?.Code, productCodeUser = q.Product?.ProductCodeUser,
                productName = q.Product?.Name, q.QrCode, q.NetworkId, q.BoxNo, q.CanNo,
                q.ProductLotNo, q.ShiftInCode, q.UserKcs, q.LogLuAt, q.LogLuBy
            })
        });
    }

    [HttpPost("inv-in/{id:int}/qr")]
    public async Task<IActionResult> AddInvInQr(int id, [FromBody] InvInQrInput req)
    {
        try
        {
            var q = await w5.AddInvInQrAsync(id, req, Actor());
            return Ok(new
            {
                ok = true,
                data = new
                {
                    q.Id, q.DocId, q.ProductId, productCode = q.Product?.Code, productName = q.Product?.Name,
                    q.QrCode, q.NetworkId, q.BoxNo, q.CanNo, q.ProductLotNo, q.ShiftInCode, q.UserKcs
                }
            });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    [HttpDelete("inv-in/{id:int}/qr/{qrId:int}")]
    public async Task<IActionResult> DeleteInvInQr(int id, int qrId)
    {
        var r = await w5.DeleteInvInQrAsync(id, qrId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 3: InvF_InventoryInInstLot ──

    [HttpGet("inv-in/{id:int}/lots")]
    public async Task<IActionResult> GetInvInLots(int id)
    {
        var doc = await inv.GetInvInAsync(id);
        if (doc == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound", error = "Không tìm thấy phiếu nhập kho." });
        var lots = await w5.ListInvInLotsAsync(id);
        return Ok(new
        {
            docId = doc.Id, ifInvInNo = doc.Code, status = doc.SkycicStatus,
            items = lots.Select(l => new
            {
                l.Id, l.DocId, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
                l.InvCodeInActual, l.ProductLotNo, l.Qty, l.ProductionDate, l.ExpiredDate, l.ValDateExpired,
                l.Remark, l.Status, l.LogLuAt, l.LogLuBy
            })
        });
    }

    [HttpPost("inv-in/{id:int}/lots")]
    public async Task<IActionResult> SaveInvInLots(int id, [FromBody] InvInLotsSaveReq req)
    {
        try
        {
            var saved = await w5.SaveInvInLotsAsync(id, req.ProductId, req.Lots ?? [], Actor());
            return Ok(new
            {
                ok = true,
                count = saved.Count,
                items = saved.Select(l => new
                {
                    l.Id, l.DocId, l.ProductId, productCode = l.Product?.Code,
                    l.InvCodeInActual, l.ProductLotNo, l.Qty, l.ProductionDate, l.ExpiredDate, l.ValDateExpired, l.Remark, l.Status
                })
            });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    [HttpDelete("inv-in/{id:int}/lots/{lotId:int}")]
    public async Task<IActionResult> DeleteInvInLot(int id, int lotId)
    {
        var r = await w5.DeleteInvInLotAsync(id, lotId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 4: InvF_InventoryInInstSerial ──

    [HttpGet("inv-in/{id:int}/serials")]
    public async Task<IActionResult> GetInvInSerials(int id)
    {
        var doc = await inv.GetInvInAsync(id);
        if (doc == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound", error = "Không tìm thấy phiếu nhập kho." });
        var sers = await w5.ListInvInSerialsAsync(id);
        return Ok(new
        {
            docId = doc.Id, ifInvInNo = doc.Code, status = doc.SkycicStatus,
            items = sers.Select(s => new
            {
                s.Id, s.DocId, s.ProductId, productCode = s.Product?.Code, productName = s.Product?.Name,
                s.InvCodeInActual, s.SerialNo, s.Status, s.LogLuAt, s.LogLuBy
            })
        });
    }

    [HttpPost("inv-in/{id:int}/serials")]
    public async Task<IActionResult> SaveInvInSerials(int id, [FromBody] InvInSerialsSaveReq req)
    {
        try
        {
            var saved = await w5.SaveInvInSerialsAsync(id, req.ProductId, req.Serials ?? [], Actor());
            return Ok(new
            {
                ok = true,
                count = saved.Count,
                items = saved.Select(s => new
                {
                    s.Id, s.DocId, s.ProductId, productCode = s.Product?.Code,
                    s.InvCodeInActual, s.SerialNo, s.Status
                })
            });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    [HttpDelete("inv-in/{id:int}/serials/{serialId:int}")]
    public async Task<IActionResult> DeleteInvInSerial(int id, int serialId)
    {
        var r = await w5.DeleteInvInSerialAsync(id, serialId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 5: InvF_InventoryOut Search / Delete ──

    [HttpGet("inv-out/search")]
    public async Task<IActionResult> SearchInvOut([FromQuery] InvOutSearchFilter filter)
    {
        var res = await w5.SearchInvOutPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(d => new
            {
                d.Id, ifInvOutNo = d.Code, d.FromWarehouseId, invCodeOut = d.FromWarehouse?.Code, invNameOut = d.FromWarehouse?.Name,
                invOutType = d.InvType, d.CustomerCode, customerName = d.PartnerName, d.RefNo, d.RefType,
                profileStatus = d.ProfileStatus ?? "0", d.BusinessGroupCode, d.ShippingCustomerCode, d.ShippingAreaCode,
                d.InvCfCode01, d.InvCfCode02, d.InvCfCode03,
                totalQty = d.TotalQty, totalValOutAfterDesc = d.TotalValAfterDesc, totalValOutAfterVat = d.TotalValAfterVat,
                ifInvOutStatus = d.SkycicStatus, remark = d.Note,
                d.CreatedAt, d.CreatedBy, d.ApprovedAt, d.ApprovedBy
            })
        });
    }

    [HttpDelete("inv-out/{id:int}")]
    public async Task<IActionResult> DeleteInvOut(int id)
    {
        var r = await w5.DeleteInvOutAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-out/upd-business-group")]
    public async Task<IActionResult> UpdInvOutBusinessGroup([FromBody] UpdBusinessGroupReq req)
    {
        var r = await w5.UpdInvOutBusinessGroupCodeAsync(req.Ids ?? [], req.BusinessGroupCode ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 6: InvF_InventoryOut Profile & AttachFile ──

    [HttpGet("inv-out/{id:int}/profile")]
    public async Task<IActionResult> GetInvOutProfile(int id)
    {
        var p = await w5.GetInvOutProfileAsync(id);
        if (p == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", error = "Không tìm thấy phiếu xuất kho." });
        return Ok(new
        {
            docId = p.Doc.Id, ifInvOutNo = p.Doc.Code, profileStatus = p.Doc.ProfileStatus ?? "0",
            remark = p.Doc.Note, status = p.Doc.SkycicStatus,
            files = p.Files.Select(f => new
            {
                f.Id, f.Idx, f.AttachFileName, f.AttachFilePath, f.AttachFileSpec, f.AttachFileDesc,
                f.FlagIsFilePath, f.FlagActive, f.LogLuAt, f.LogLuBy
            })
        });
    }

    [HttpPut("inv-out/{id:int}/profile")]
    public async Task<IActionResult> UpdateInvOutProfile(int id, [FromBody] InvOutProfileSaveReq req)
    {
        try
        {
            var saved = await w5.SaveInvOutProfileAsync(id, req.ProfileStatus, req.Remark, req.Files, Actor(), isPartialUpdate: true);
            return Ok(new
            {
                ok = true,
                docId = saved.Doc.Id,
                ifInvOutNo = saved.Doc.Code,
                profileStatus = saved.Doc.ProfileStatus ?? "0",
                remark = saved.Doc.Note,
                files = saved.Files.Select(f => new
                {
                    f.Id, f.Idx, f.AttachFileName, f.AttachFilePath, f.AttachFileSpec, f.AttachFileDesc,
                    f.FlagIsFilePath, f.FlagActive
                })
            });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    // ── Màn 7: InvF_InventoryOut ShowTonKho ──

    [HttpGet("inv-out/{id:int}/ton-kho")]
    public async Task<IActionResult> GetInvOutTonKho(int id, [FromQuery] int? productId)
    {
        var vm = await w5.GetInvOutTonKhoAsync(id, productId);
        if (vm == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", error = "Không tìm thấy phiếu xuất kho." });
        return Ok(new
        {
            docId = vm.Doc.Id, ifInvOutNo = vm.Doc.Code, status = vm.Doc.SkycicStatus,
            productId = vm.SelectedProduct?.Id, productCode = vm.SelectedProduct?.Code, productName = vm.SelectedProduct?.Name,
            locations = vm.Locations
        });
    }

    [HttpPost("inv-out/{id:int}/ton-kho")]
    public async Task<IActionResult> AllocateInvOutTonKho(int id, [FromBody] InvOutTonKhoAllocReq req)
    {
        var r = await w5.AllocateInvOutTonKhoAsync(id, req.ProductId, req.Allocations ?? [], Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 8: InvF_InventoryCusReturn Search / Delete ──

    [HttpGet("inv-cus-return/search")]
    public async Task<IActionResult> SearchCusReturns([FromQuery] CusReturnSearchFilter filter)
    {
        var res = await w5.SearchCusReturnsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(r => new
            {
                r.Id, ifInvCusReturnNo = r.Code, r.WarehouseId, invCodeIn = r.Warehouse?.Code, invNameIn = r.Warehouse?.Name,
                r.CustomerCode, r.CustomerName, r.RefNo, r.RefType, r.InvoiceNo, r.OrderNo,
                totalQty = r.TotalQty, r.TotalValCusReturn, r.TotalValVat, r.TotalValCusReturnAfterDesc,
                ifInvCusReturnStatus = r.Status.ToString().ToUpperInvariant(), r.PostedDocCode,
                r.Remark, r.CreatedAt, r.CreatedBy, r.ApprovedAt, r.ApprovedBy
            })
        });
    }

    [HttpDelete("inv-cus-return/{id:int}")]
    public async Task<IActionResult> DeleteCusReturn(int id)
    {
        var r = await w5.DeleteCusReturnAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 9: InvF_MoveOrd ShowPopupLo ──

    [HttpGet("inv-move-ord/{id:int}/lots")]
    public async Task<IActionResult> GetMoveOrdLots(int id)
    {
        var vm = await w5.GetMoveOrdLotsAsync(id);
        if (vm == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound", error = "Không tìm thấy lệnh điều chuyển." });
        return Ok(new
        {
            moveOrdId = vm.MoveOrd.Id, ifMoNo = vm.MoveOrd.Code, status = vm.MoveOrd.Status.ToString().ToUpperInvariant(),
            availableLots = vm.AvailableLots.Select(b => new
            {
                b.Id, b.ProductId, productCode = b.Product?.Code, b.InvCode, b.ProductLotNo,
                b.QtyTotalOk, b.ProductionDate, b.ExpiredDate
            }),
            assignedLots = vm.AssignedLots.Select(l => new
            {
                l.Id, l.MoveOrdId, l.ProductId, productCode = l.Product?.Code,
                l.InvCodeOut, l.InvCodeIn, l.ProductLotNo, l.Qty, l.Status
            })
        });
    }

    [HttpPost("inv-move-ord/{id:int}/lots")]
    public async Task<IActionResult> SaveMoveOrdLots(int id, [FromBody] MoveOrdLotsSaveReq req)
    {
        try
        {
            var saved = await w5.SaveMoveOrdLotsAsync(id, req.ProductId, req.Lots ?? [], Actor());
            return Ok(new
            {
                ok = true,
                count = saved.Count,
                items = saved.Select(l => new
                {
                    l.Id, l.MoveOrdId, l.ProductId, productCode = l.Product?.Code,
                    l.InvCodeOut, l.InvCodeIn, l.ProductLotNo, l.Qty, l.Status
                })
            });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    [HttpDelete("inv-move-ord/{id:int}/lots/{lotId:int}")]
    public async Task<IActionResult> DeleteMoveOrdLot(int id, int lotId)
    {
        var r = await w5.DeleteMoveOrdLotAsync(id, lotId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 10: InvFInvAudit GetTonKhoNoKK ──

    [HttpGet("inv-audit/{id:int}/ton-kho-no-kk")]
    public async Task<IActionResult> GetAuditTonKhoNoKK(int id, [FromQuery] string? productCode, [FromQuery] string? invCode)
    {
        try
        {
            var rows = await w5.GetAuditTonKhoNoKKAsync(id, productCode, invCode);
            return Ok(new { auditId = id, count = rows.Count, items = rows });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }

    [HttpPost("inv-audit/{id:int}/ton-kho-no-kk/quick-add")]
    public async Task<IActionResult> QuickAddAuditNoKK(int id, [FromBody] AuditQuickAddReq req)
    {
        try
        {
            var line = await w5.QuickAddAuditNoKKAsync(id, req.ProductId, req.InvCodeActual, req.QtyActual, Actor());
            return Ok(new
            {
                ok = true,
                data = new
                {
                    line.Id, line.AuditId, line.ProductId, productCode = line.Product?.Code,
                    line.InvCodeInit, line.InvCodeActual, line.QtyInit, line.QtyActual, line.FlagAudit, line.InventoryAction
                }
            });
        }
        catch (SkycicBizException ex)
        {
            if (ex.ErrCode == "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound")
                return NotFound(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
            return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message });
        }
    }
}

public sealed record UpdBusinessGroupReq(int[]? Ids, string? BusinessGroupCode);
public sealed record InvInLotsSaveReq(int ProductId, List<InvInLotInput>? Lots);
public sealed record InvInSerialsSaveReq(int ProductId, List<InvInSerialInput>? Serials);
public sealed record InvOutProfileSaveReq(string? ProfileStatus, string? Remark, List<InvOutAttachFileInput>? Files);
public sealed record InvOutTonKhoAllocReq(int ProductId, List<InvOutTonKhoAllocInput>? Allocations);
public sealed record MoveOrdLotsSaveReq(int ProductId, List<MoveOrdLotInput>? Lots);
public sealed record AuditQuickAddReq(int ProductId, string? InvCodeActual, decimal QtyActual);
