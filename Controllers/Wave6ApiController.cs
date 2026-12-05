using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 6 FULL 1:1 ROUND-TRIP (12 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave6ApiController(IWave6Service w6, IWave4Service w4) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── 1. InvF_InventoryOutFG (Approve) ──

    [HttpGet("inv-out-fg/search")]
    public async Task<IActionResult> SearchOutFg([FromQuery] OutFgSearchFilter filter)
    {
        var res = await w6.SearchOutFgsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(MapOutFg)
        });
    }

    [HttpGet("inv-out-fg/{id:int}")]
    public async Task<IActionResult> GetOutFg(int id)
    {
        var fg = await w6.GetOutFgAsync(id);
        return fg == null
            ? NotFound(new { ok = false, errCode = "ErroriNOSInBrand.InvF_InventoryOutFG_CheckDB_InvInFGNoNotFound", error = "Không tìm thấy phiếu xuất kho thành phẩm." })
            : Ok(MapOutFg(fg));
    }

    [HttpPost("inv-out-fg")]
    public async Task<IActionResult> CreateOutFg([FromBody] OutFgSaveInput req)
    {
        try
        {
            var fg = await w6.SaveOutFgAsync(0, req, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapOutFg(fg) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-out-fg/{id:int}")]
    public async Task<IActionResult> UpdateOutFg(int id, [FromBody] OutFgSaveInput req)
    {
        try
        {
            var fg = await w6.SaveOutFgAsync(id, req, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapOutFg(fg) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-out-fg/{id:int}/approve")]
    public async Task<IActionResult> ApproveOutFg(int id, [FromBody] ApproveOutFgReq? req)
    {
        var r = await w6.ApproveOutFgAsync(id, req?.SelectedLineIds, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 2. InvF_InventoryIn/AuthenticationInformation ──

    [HttpPost("inv-in/{id:int}/auth-qr")]
    public async Task<IActionResult> AddAuthQr(int id, [FromBody] AuthQrParseReq req)
    {
        try
        {
            var added = await w6.ParseAndAddQrAsync(id, req.ProductId, req.RawScanText ?? "",
                req.BoxNo, req.CanNo, req.ProductLotNo, req.ShiftInCode, req.UserKcs, Actor());
            return Ok(new
            {
                ok = true,
                count = added.Count,
                items = added.Select(q => new
                {
                    q.Id, q.DocId, q.ProductId, productCode = q.Product?.Code, q.QrCode,
                    q.BoxNo, q.CanNo, q.ProductLotNo, q.ShiftInCode, q.UserKcs
                })
            });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 3. InvF_InventoryOut/BindData_Ord_OrderSO ──

    [HttpGet("inv-out/orders-so")]
    public async Task<IActionResult> SearchOrdOrderSo([FromQuery] OrdOrderSoSearchFilter filter)
    {
        var res = await w6.SearchOrdOrderSoPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(o => new
            {
                o.Id, o.OrderNo, o.OrderNoSys, o.OrderType, o.CustomerCode, o.CustomerName,
                o.OrderCF01, o.OrderCF02, o.OrderCF03, o.OrderCF04, o.OrderCF05,
                o.BusinessGroupCode, o.CreatedBy, o.ApprDTimeUTC, o.ApprBy,
                o.DeliverStatus, o.InvoiceStatus,
                o.TotalValOrderBeforeVat, o.TotalVatVal, o.TotalValOrderAfterVat, o.FlagSynced,
                status = o.Status.ToString().ToUpperInvariant()
            })
        });
    }

    [HttpPost("inv-out/{id:int}/link-order-so")]
    public async Task<IActionResult> LinkOrderSo(int id, [FromBody] LinkOrderSoReq req)
    {
        var r = await w6.LinkOrderSoToInvOutAsync(id, req.OrderNo ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 4. InvF_InventoryOut/BindData_Ser_RO ──

    [HttpGet("inv-out/ser-ro")]
    public async Task<IActionResult> SearchSerRo([FromQuery] SerRoSearchFilter filter)
    {
        var res = await w6.SearchSerRoPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(MapSerRo)
        });
    }

    [HttpGet("inv-out/ser-ro/{id:int}")]
    public async Task<IActionResult> GetSerRo(int id)
    {
        var r = await w6.GetSerRoAsync(id);
        return r == null ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys", error = "Không tìm thấy Ser_RO." }) : Ok(MapSerRo(r));
    }

    [HttpPost("inv-out/ser-ro")]
    public async Task<IActionResult> CreateSerRo([FromBody] SerRoSaveInput req)
    {
        try
        {
            var r = await w6.SaveSerRoAsync(0, req, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapSerRo(r) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-out/ser-ro/{id:int}")]
    public async Task<IActionResult> UpdateSerRo(int id, [FromBody] SerRoSaveInput req)
    {
        try
        {
            var r = await w6.SaveSerRoAsync(id, req, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapSerRo(r) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-out/{id:int}/link-ser-ro")]
    public async Task<IActionResult> LinkSerRo(int id, [FromBody] LinkSerRoReq req)
    {
        var r = await w6.LinkSerRoToInvOutAsync(id, req.RoNo ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 5. InvFInvAudit/BindDataInvF_InvAudit ──

    [HttpGet("inv-audit/bind-data")]
    public async Task<IActionResult> SearchAuditsBindData([FromQuery] AuditSearchFilter filter)
    {
        var res = await w4.SearchAuditsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(a => new
            {
                a.Id, ifInvAudNo = a.Code, invCodeAudit = a.Warehouse?.Code,
                status = a.Status.ToString().ToUpperInvariant(), a.Remark,
                a.CreatedAt, a.CreatedBy, a.ApprovedAt, a.ApprovedBy
            })
        });
    }

    [HttpPost("inv-audit/batch")]
    public async Task<IActionResult> BatchAudit([FromBody] BatchAuditReq req)
    {
        var r = await w6.BatchAuditActionAsync(req.Ids ?? [], req.Op ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 6. Map_UserInNotifyType ──

    [HttpGet("notify-matrix")]
    public async Task<IActionResult> GetNotifyMatrix([FromQuery] string? mst, [FromQuery] string? email)
    {
        var vm = await w6.GetNotifyMatrixAsync(mst, email);
        return Ok(new
        {
            vm.MstList,
            vm.SelectedMst,
            vm.Email,
            users = vm.Users.Select(u => new { u.Id, u.UserCode, u.UserName, u.Mst }),
            notifyTypes = vm.NotifyTypes.Select(t => new { t.Id, t.NotifyType, t.NotifyDesc, t.DefaultActive }),
            mappings = vm.Mappings.Select(m => new { m.Id, m.UserCode, m.NotifyType, m.FlagNotify })
        });
    }

    [HttpPut("notify-matrix")]
    public async Task<IActionResult> SaveNotifyMatrix([FromBody] SaveNotifyMatrixReq req)
    {
        var r = await w6.SaveNotifyMatrixAsync(req.Cells ?? [], req.VisibleUserCodes, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 7. Mst_Brand ──

    [HttpGet("brands/search")]
    public async Task<IActionResult> SearchBrands([FromQuery] BrandSearchFilter filter)
    {
        var res = await w6.SearchBrandsPagedAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(b => new { b.Id, b.BrandCode, b.BrandName, b.NetworkId, b.NetworkBrandCode, b.Remark, b.FlagActive, b.LogLuAt, b.LogLuBy })
        });
    }

    [HttpGet("brands/{brandCode}")]
    public async Task<IActionResult> GetBrand(string brandCode)
    {
        var b = await w6.GetBrandByCodeAsync(brandCode);
        return b == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Brand_SaveX_Input_BrandTblNotFound", error = "Không tìm thấy nhãn hiệu." })
            : Ok(new { b.Id, b.BrandCode, b.BrandName, b.NetworkId, b.NetworkBrandCode, b.Remark, b.FlagActive, b.LogLuAt, b.LogLuBy });
    }

    [HttpPost("brands")]
    public async Task<IActionResult> CreateBrand([FromBody] MstBrandInput req)
    {
        try
        {
            var b = await w6.SaveBrandAsync(req, isNew: true, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = new { b.Id, b.BrandCode, b.BrandName, b.NetworkId, b.NetworkBrandCode, b.Remark, b.FlagActive } });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("brands/{brandCode}")]
    public async Task<IActionResult> UpdateBrand(string brandCode, [FromBody] MstBrandInput req)
    {
        try
        {
            req.BrandCode = brandCode;
            var b = await w6.SaveBrandAsync(req, isNew: false, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = new { b.Id, b.BrandCode, b.BrandName, b.NetworkId, b.NetworkBrandCode, b.Remark, b.FlagActive } });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("brands/delete-multi")]
    public async Task<IActionResult> DeleteMultiBrands([FromBody] DeleteBrandsReq req)
    {
        var r = await w6.DeleteMultiBrandsAsync(req.BrandCodes ?? [], Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 8, 9, 10. Reports ──

    [HttpGet("reports/inventory-balance")]
    public async Task<IActionResult> GetInventoryBalance([FromQuery] RptBalanceFilter filter)
    {
        try
        {
            var res = await w6.GetInventoryBalanceReportAsync(filter);
            return Ok(new { res.ReportDate, res.FlagViewIncode, res.SumTotalValInv, count = res.Rows.Count, items = res.Rows });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("reports/inventory-balance-extend")]
    public async Task<IActionResult> GetInventoryBalanceExtend([FromQuery] RptBalanceFilter filter)
    {
        try
        {
            var rows = await w6.GetInventoryBalanceExtendReportAsync(filter);
            return Ok(new { count = rows.Count, items = rows });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("reports/map-delivery-order")]
    public async Task<IActionResult> GetMapDeliveryOrder([FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
    {
        try
        {
            var res = await w6.GetMapDeliveryOrderReportAsync(dateFrom ?? DateTime.Today.AddDays(-7), dateTo ?? DateTime.Today.AddDays(7));
            return Ok(new { res.DateFrom, res.DateTo, res.Today, dates = res.Dates.Select(d => d.ToString("yyyy-MM-dd")), count = res.Rows.Count, items = res.Rows });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 11. InvFInventoryReturnSup/Combo ──

    [HttpGet("inv-return-sup/combo")]
    public async Task<IActionResult> GetReturnSupCombo([FromQuery] string productCode, [FromQuery] int? warehouseId, [FromQuery] decimal qtyCombo = 1m)
    {
        var rows = await w6.GetBomComboAsync(productCode, warehouseId, qtyCombo);
        return Ok(new { productCode, qtyCombo, count = rows.Count, items = rows });
    }

    [HttpPost("inv-return-sup/{id:int}/combo")]
    public async Task<IActionResult> ApplyReturnSupCombo(int id, [FromBody] ApplyComboReq req)
    {
        var r = await w6.ApplyBomComboToReturnSupAsync(id, req.ProductCode ?? "", req.QtyCombo > 0 ? req.QtyCombo : 1m, req.Picks, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 12. InvF_InventoryOut/ComboAppr ──

    [HttpGet("inv-out/{id:int}/combo-appr")]
    public async Task<IActionResult> GetInvOutComboAppr(int id, [FromQuery] string? productCode)
    {
        var (doc, rows) = await w6.GetInvOutComboApprAsync(id, productCode);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", error = "Không tìm thấy phiếu xuất kho." });
        return Ok(new { docId = doc.Id, ifInvOutNo = doc.Code, status = doc.SkycicStatus, count = rows.Count, items = rows });
    }

    private static object MapOutFg(InvOutFg fg) => new
    {
        fg.Id, ifInvOutFgNo = fg.Code, fg.Mst, fg.FormOutType, fg.InvOutType, fg.InvCode, fg.PmType, fg.WarehouseId,
        fg.InvFOutType, fg.PlateNo, fg.MoocNo, fg.DriverName, fg.DriverPhoneNo, fg.AgentCode, fg.CustomerName, fg.Remark,
        status = fg.SkycicStatus, fg.CreatedAt, fg.CreatedBy, fg.ApprovedAt, fg.ApprovedBy,
        lines = fg.Lines.Select(l => new { l.Id, l.ProductId, l.PartCode, l.PartName, l.Qty, l.StatusDtl, l.Remark })
    };

    private static object MapSerRo(SerRo r) => new
    {
        r.Id, r.RoNo, r.RoNoSys, r.CustomerCodeSys, r.CustomerCode, r.CustomerName, r.CustomerPhoneNo, r.CustomerAddress,
        r.PlateNo, r.Vin, r.ColorCode, r.BrandCode, r.ProductGrpCode, r.ProductGrpName, r.ProductCode, r.EngineNo, r.Km,
        r.CreateName, r.CheckInBy, r.CheckInDTimeUTC, r.AppDTimeUTC, r.PlanedDeliveryDTimeUTC, r.ActualDeliveryDTimeUTC,
        r.RoStatus, r.RepairStatus, r.FlagStop, r.FlagRoRepair, r.TotalValPart, r.TotalValService, r.TotalValRo, r.Remark
    };
}

public sealed record ApproveOutFgReq(int[]? SelectedLineIds);
public sealed record AuthQrParseReq(int ProductId, string? RawScanText, string? BoxNo, string? CanNo, string? ProductLotNo, string? ShiftInCode, string? UserKcs);
public sealed record LinkOrderSoReq(string? OrderNo);
public sealed record LinkSerRoReq(string? RoNo);
public sealed record BatchAuditReq(int[]? Ids, string? Op);
public sealed record SaveNotifyMatrixReq(List<MapNotifyCellInput>? Cells, List<string>? VisibleUserCodes);
public sealed record DeleteBrandsReq(List<string>? BrandCodes);
public sealed record ApplyComboReq(string? ProductCode, decimal QtyCombo, List<BomPickLine>? Picks);
