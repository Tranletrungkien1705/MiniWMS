using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 4 (Màn 3 & 4): GIÁ VỐN — Inv_CostPriceHist & Calc
// ═══════════════════════════════════════════════════════════════════════

public class InvCostPriceHistController(IWave4Service w4, IWmsService wms) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 3 Wave 4: Lịch sử / Bảng giá vốn (port 1:1 BindDataInv_CostPriceHist.cshtml — Inv_CostPriceHist).</summary>
    public async Task<IActionResult> Index([FromQuery] CostPriceHistFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        return View(await w4.SearchCostPriceHistAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMulti(int warehouseId, int productId, DateTime effectDTimeUTC, decimal upInv, string? remark)
    {
        try
        {
            var saved = await w4.AddMultiCostPriceHistAsync(
                [new CostPriceHistInput { WarehouseId = warehouseId, ProductId = productId, EffectDTimeUTC = effectDTimeUTC, UpInv = upInv, Remark = remark }],
                Actor());
            TempData["Success"] = $"Đã thêm giá vốn mới ({saved.Count} dòng).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdMulti(int[] id, decimal[] upInv, string[]? remark, bool flagIsCurrent = true)
    {
        try
        {
            var list = new List<CostPriceHistUpdateInput>();
            for (int i = 0; i < (id?.Length ?? 0); i++)
            {
                if (id![i] > 0)
                {
                    list.Add(new CostPriceHistUpdateInput
                    {
                        Id = id[i],
                        UpInv = upInv != null && i < upInv.Length ? upInv[i] : 0m,
                        Remark = remark != null && i < remark.Length ? remark[i] : null
                    });
                }
            }
            var updated = await w4.UpdMultiCostPriceHistAsync(list, Actor());
            TempData["Success"] = $"Đã cập nhật giá vốn ({updated.Count} bản ghi).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Index), new { FlagIsCurrent = flagIsCurrent });
    }

    /// <summary>Màn 4 Wave 4: Tính giá vốn bình quân gia quyền kỳ (port 1:1 BindDataInv_CostPriceHist_Calc.cshtml — Inv_CostPriceHist).</summary>
    public async Task<IActionResult> Calc([FromQuery] CostPriceCalcFilter filter)
    {
        filter.EffectDTimeFrom ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        filter.EffectDTimeTo ??= DateTime.Today;
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        try
        {
            return View(await w4.CalcCostPriceHistAsync(filter));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View(new List<CostPriceCalcRow>());
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCalc(DateTime effectDTimeUtc, int[] warehouseId, string[] invCode, int[] productId, decimal[] upInv, string[]? remark)
    {
        try
        {
            var items = new List<CostPriceCalcSaveItem>();
            for (int i = 0; i < (productId?.Length ?? 0); i++)
            {
                if (productId![i] > 0 && warehouseId != null && i < warehouseId.Length)
                {
                    items.Add(new CostPriceCalcSaveItem
                    {
                        WarehouseId = warehouseId[i],
                        InvCode = invCode != null && i < invCode.Length ? invCode[i] : null,
                        ProductId = productId[i],
                        UpInv = upInv != null && i < upInv.Length ? upInv[i] : 0m,
                        Remark = remark != null && i < remark.Length ? remark[i] : null
                    });
                }
            }
            var saved = await w4.SaveCalcCostPriceHistAsync(effectDTimeUtc, items, Actor());
            TempData["Success"] = $"Đã lưu kết quả tính giá vốn ({saved.Count} bản ghi) hiệu lực {effectDTimeUtc:dd/MM/yyyy}.";
            return RedirectToAction(nameof(Index));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Calc));
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 4 (Màn 5): LỆNH ĐIỀU CHUYỂN KHO — InvF_MoveOrd
// ═══════════════════════════════════════════════════════════════════════

public class InvMoveOrdController(IWave4Service w4, IWmsService wms, IWave5Service w5) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 5 Wave 4: Danh sách lệnh điều chuyển kho (port 1:1 BindDataInvF_MoveOrd.cshtml — InvF_MoveOrd).</summary>
    public async Task<IActionResult> Index([FromQuery] MoveOrdSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w4.SearchMoveOrdsPagedAsync(filter));
    }

    public async Task<IActionResult> Details(int? id)
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.AllDocs = (await w4.SearchMoveOrdsPagedAsync(new MoveOrdSearchFilter { PageSize = 50 })).Items;
        InvMoveOrd mo = id.HasValue && id.Value > 0
            ? (await w4.GetMoveOrdAsync(id.Value) ?? new InvMoveOrd())
            : new InvMoveOrd();
        return View(mo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(InvMoveOrd input, int[]? productId, decimal[]? qty, decimal[]? upMove, decimal[]? vatRate,
        string[]? invCodeOutActual, string[]? invCodeInActual, string[]? lineRemark)
    {
        try
        {
            var lines = new List<InvMoveOrdLine>();
            for (int i = 0; i < (productId?.Length ?? 0); i++)
            {
                var q = qty != null && i < qty.Length ? qty[i] : 0m;
                if (productId![i] > 0 && q > 0)
                {
                    lines.Add(new InvMoveOrdLine
                    {
                        ProductId = productId[i],
                        Qty = q,
                        UpMove = upMove != null && i < upMove.Length ? upMove[i] : 0m,
                        VatRate = vatRate != null && i < vatRate.Length ? vatRate[i] : 0m,
                        InvCodeOut = invCodeOutActual != null && i < invCodeOutActual.Length ? invCodeOutActual[i] : null,
                        InvCodeIn = invCodeInActual != null && i < invCodeInActual.Length ? invCodeInActual[i] : null,
                        Remark = lineRemark != null && i < lineRemark.Length ? lineRemark[i] : null
                    });
                }
            }
            var saved = await w4.SaveMoveOrdAsync(input, lines, null, null, Actor());
            TempData["Success"] = $"Đã lưu lệnh điều chuyển {saved.Code}.";
            return RedirectToAction(nameof(Details), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Details), new { id = input.Id > 0 ? input.Id : (int?)null });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo)
    {
        var r = await w4.ApproveMoveOrdAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo)
    {
        var r = await w4.CancelMoveOrdAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await w4.DeleteMoveOrdAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Màn 9 Wave 5: Danh sách Lô điều chuyển kho (port 1:1 ShowPopupLo.cshtml — InvF_MoveOrdInstLot).</summary>
    public async Task<IActionResult> Lo(int? id)
    {
        var allDocs = (await w4.SearchMoveOrdsPagedAsync(new MoveOrdSearchFilter { PageSize = 50 })).Items;
        ViewBag.AllDocs = allDocs;
        var targetId = id.HasValue && id.Value > 0 ? id.Value : (allDocs.FirstOrDefault()?.Id ?? 0);
        var model = targetId > 0 ? await w5.GetMoveOrdLotsAsync(targetId) : null;
        model ??= new MoveOrdLotsView(new InvMoveOrd(), [], []);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLots(int moveOrdId, int productId, string[]? productLotNo, decimal[]? qty,
        string[]? invCodeOut, string[]? invCodeIn)
    {
        try
        {
            var list = new List<MoveOrdLotInput>();
            for (int i = 0; i < (productLotNo?.Length ?? 0); i++)
            {
                if (!string.IsNullOrWhiteSpace(productLotNo![i]))
                {
                    list.Add(new MoveOrdLotInput
                    {
                        ProductId = productId,
                        ProductLotNo = productLotNo[i],
                        Qty = qty != null && i < qty.Length ? qty[i] : 0m,
                        InvCodeOut = invCodeOut != null && i < invCodeOut.Length ? invCodeOut[i] : null,
                        InvCodeIn = invCodeIn != null && i < invCodeIn.Length ? invCodeIn[i] : null
                    });
                }
            }
            var saved = await w5.SaveMoveOrdLotsAsync(moveOrdId, productId, list, Actor());
            TempData["Success"] = $"Đã lưu {saved.Count} dòng Lô điều chuyển.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Lo), new { id = moveOrdId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLot(int moveOrdId, int lotId)
    {
        var r = await w5.DeleteMoveOrdLotAsync(moveOrdId, lotId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Lo), new { id = moveOrdId });
    }

    /// <summary>Màn 12 Wave 7: Popup chọn vị trí xuất/nhập điều chuyển (port 1:1 ShowPopupInvInOut.cshtml — Inv_InventoryBalance).</summary>
    [HttpGet]
    [Route("InvMoveOrd/ShowPopupInvInOut")]
    [Route("InvF_MoveOrd/ShowPopupInvInOut")]
    public async Task<IActionResult> ShowPopupInvInOut([FromServices] IWave7Service w7, int? moveOrdId, string? productCode, string? buPatternOut, string? buPatternIn)
    {
        var prods = await wms.ProductsAsync();
        var pc = string.IsNullOrWhiteSpace(productCode) ? (prods.FirstOrDefault()?.Code ?? "") : productCode.Trim();
        ViewBag.Products = prods;
        ViewBag.DraftMoveOrds = (await w4.SearchMoveOrdsPagedAsync(new MoveOrdSearchFilter { Status = InvFormStatus.Pending, PageSize = 50 })).Items;
        ViewBag.MoveOrdId = moveOrdId;
        ViewBag.BuPatternOut = buPatternOut;
        ViewBag.BuPatternIn = buPatternIn;
        return View("ShowPopupInvInOut", await w7.GetMoveOrdInvInOutPopupAsync(pc, buPatternOut, buPatternIn));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvMoveOrd/ApplyInvInOut")]
    [Route("InvF_MoveOrd/ApplyInvInOut")]
    public async Task<IActionResult> ApplyInvInOut([FromServices] IWave7Service w7, int moveOrdId, string productCode,
        string[]? invCodeOut, string[]? invCodeIn, decimal[]? dtlQtyMove)
    {
        var rows = new List<MoveOrdInvInOutRowInput>();
        for (int i = 0; i < (invCodeOut?.Length ?? 0); i++)
        {
            var q = dtlQtyMove != null && i < dtlQtyMove.Length ? dtlQtyMove[i] : 0m;
            var ii = invCodeIn != null && i < invCodeIn.Length ? invCodeIn[i] : "";
            if (q <= 0 || string.IsNullOrWhiteSpace(ii)) continue;
            rows.Add(new MoveOrdInvInOutRowInput { InvCodeOut = invCodeOut![i], InvCodeIn = ii, Qty = q });
        }
        var r = await w7.ApplyMoveOrdInvInOutAsync(moveOrdId, productCode, rows, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ShowPopupInvInOut), new { moveOrdId, productCode });
    }
}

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
