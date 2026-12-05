using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 3 (Màn 3 & 5): KIỂM KÊ KHO — LoKiemKe & SerialKiemKe
// ═══════════════════════════════════════════════════════════════════════

public class InvAuditController(IWave3Service w3, IWmsService wms, IWave4Service w4, IWave5Service w5, IWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public async Task<IActionResult> Index(string? q, InvFormStatus? status, int? warehouseId)
    {
        ViewBag.Q = q; ViewBag.Status = status; ViewBag.WarehouseId = warehouseId;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w3.ListAuditsAsync(q, status, warehouseId));
    }

    /// <summary>Màn 1 Wave 4: Quản lý phiếu kiểm kê (port 1:1 Audit.cshtml — InvF_InvAudit).</summary>
    public async Task<IActionResult> Audit([FromQuery] AuditSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w4.SearchAuditsPagedAsync(filter));
    }

    /// <summary>Màn 2 Wave 4: Thực hiện kiểm kê & Đã kiểm FlagAudit (port 1:1 Action.cshtml — InvF_InvAuditDtl).</summary>
    public async Task<IActionResult> Action(int? id, string? viewonly)
    {
        var allAudits = await w3.ListAuditsAsync(null, null, null);
        var audit = id.HasValue && id.Value > 0
            ? (await w3.GetAuditAsync(id.Value) ?? new InvAudit())
            : (allAudits.FirstOrDefault(a => a.Status == InvFormStatus.Approve || a.Status == InvFormStatus.Pending) is { } active
                ? (await w3.GetAuditAsync(active.Id) ?? new InvAudit())
                : (allAudits.FirstOrDefault() is { } first ? (await w3.GetAuditAsync(first.Id) ?? new InvAudit()) : new InvAudit()));
        var isViewOnly = viewonly == "1" || audit.Status == InvFormStatus.Finish || audit.Status == InvFormStatus.Cancel;
        ViewBag.AllAudits = allAudits;
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.ViewOnly = isViewOnly ? "1" : "0";
        return View(audit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ExecuteAction(int auditId, int[]? lineId, int[]? productId, string[]? invCodeActual, decimal[]? qtyActual, bool[]? flagAudit)
    {
        var inputs = new List<AuditActionLineInput>();
        for (int i = 0; i < (lineId?.Length ?? 0); i++)
        {
            inputs.Add(new AuditActionLineInput
            {
                LineId = lineId![i],
                ProductId = productId != null && i < productId.Length ? productId[i] : 0,
                InvCodeActual = invCodeActual != null && i < invCodeActual.Length ? invCodeActual[i] : null,
                QtyActual = qtyActual != null && i < qtyActual.Length ? qtyActual[i] : 0m,
                FlagAudit = flagAudit != null && i < flagAudit.Length && flagAudit[i]
            });
        }
        var r = await w4.ExecuteAuditActionAsync(auditId, inputs, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Action), new { id = auditId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddActionLine(int auditId, int productId, string? productCode, decimal qtyActual, string? invCodeActual)
    {
        try
        {
            var saved = await w4.AddOrUpdateAuditLineAsync(auditId, new AuditActionLineInput
            {
                ProductId = productId,
                ProductCode = productCode,
                QtyActual = qtyActual,
                InvCodeActual = invCodeActual,
                FlagAudit = true,
                IsScanAdd = !string.IsNullOrWhiteSpace(productCode)
            }, Actor());
            TempData["Success"] = $"Đã thêm/cập nhật kiểm kê hàng {saved.Product?.Code} (SL thực tế {saved.QtyActual}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Action), new { id = auditId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteActionLine(int auditId, int lineId)
    {
        var r = await w4.DeleteAuditLineAsync(auditId, lineId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Action), new { id = auditId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAudit(InvAudit input, bool autoPopulate = true)
    {
        try
        {
            var saved = await w3.SaveAuditAsync(input, null, autoPopulate, Actor());
            TempData["Success"] = $"Đã tạo phiếu kiểm kê {saved.Code}.";
            return RedirectToAction(nameof(LoKiemKe), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>Màn 3 Wave 3: Kiểm kê Lô (port 1:1 LoKiemKe.cshtml — InvF_InvAuditInstLot).</summary>
    public async Task<IActionResult> LoKiemKe(int? id, int? productId, string? lotNo, DateTime? expFrom, DateTime? expTo, string? viewonly)
    {
        var allAudits = await w3.ListAuditsAsync(null, null, null);
        var audit = id.HasValue && id.Value > 0
            ? (await w3.GetAuditAsync(id.Value) ?? new InvAudit())
            : (allAudits.FirstOrDefault() is { } first ? (await w3.GetAuditAsync(first.Id) ?? new InvAudit()) : new InvAudit());

        var isViewOnly = viewonly == "1" || audit.Status == InvFormStatus.Finish || audit.Status == InvFormStatus.Cancel;
        ViewBag.AllAudits = allAudits;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.ProductId = productId;
        ViewBag.LotNo = lotNo;
        ViewBag.ExpFrom = expFrom;
        ViewBag.ExpTo = expTo;
        ViewBag.ViewOnly = isViewOnly ? "1" : "0";
        ViewBag.Lots = audit.Id > 0 ? await w3.GetAuditLotsAsync(audit.Id, productId, lotNo, expFrom, expTo) : new List<InvAuditLot>();
        ViewBag.BalanceLots = audit.WarehouseId > 0 ? await w3.ListBalanceLotsAsync(audit.WarehouseId, productId) : new List<InvBalanceLot>();
        return View(audit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpsertLot(int auditId, int productId, InvAuditLotInput input, string? viewonly)
    {
        try
        {
            var saved = await w3.UpsertAuditLotAsync(auditId, productId, input, viewonly == "1", Actor());
            TempData["Success"] = $"Đã cập nhật lô {saved.ProductLotNoActual ?? saved.ProductLotNo} ({saved.InventoryAction}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoKiemKe), new { id = auditId, productId, viewonly });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLot(int auditId, int lotId, int? productId, string? viewonly)
    {
        var r = await w3.DeleteAuditLotAsync(auditId, lotId, viewonly == "1", Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(LoKiemKe), new { id = auditId, productId, viewonly });
    }

    /// <summary>Màn 5 Wave 3: Kiểm kê Serial (port 1:1 SerialKiemKe.cshtml — InvF_InvAuditInstSerial).</summary>
    public async Task<IActionResult> SerialKiemKe(int? id, int? productId, string? q, string? type, string? viewonly)
    {
        var allAudits = await w3.ListAuditsAsync(null, null, null);
        var audit = id.HasValue && id.Value > 0
            ? (await w3.GetAuditAsync(id.Value) ?? new InvAudit())
            : (allAudits.FirstOrDefault() is { } first ? (await w3.GetAuditAsync(first.Id) ?? new InvAudit()) : new InvAudit());

        var isViewOnly = viewonly == "1" || audit.Status == InvFormStatus.Finish || audit.Status == InvFormStatus.Cancel;
        ViewBag.AllAudits = allAudits;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.ProductId = productId;
        ViewBag.Q = q;
        ViewBag.AuditType = string.IsNullOrWhiteSpace(type) ? "kiemke" : type;
        ViewBag.ViewOnly = isViewOnly ? "1" : "0";
        ViewBag.Serials = audit.Id > 0 ? await w3.GetAuditSerialsAsync(audit.Id, productId, q) : new List<InvAuditSerial>();
        ViewBag.BalanceSerials = audit.WarehouseId > 0 ? await w3.ListBalanceSerialsAsync(audit.WarehouseId, productId) : new List<InvBalanceSerial>();
        return View(audit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ScanSerial(int auditId, int productId, string serialNo, string? invCodeActual, string? viewonly)
    {
        try
        {
            var saved = await w3.ScanAuditSerialAsync(auditId, productId, serialNo, invCodeActual, viewonly == "1", Actor());
            TempData["Success"] = $"Đã kiểm kê Serial {saved.SerialNoActual ?? saved.SerialNo} ({saved.InventoryAction}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(SerialKiemKe), new { id = auditId, productId, viewonly });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSerial(int auditId, int serialId, int? productId, string? viewonly)
    {
        var r = await w3.DeleteAuditSerialAsync(auditId, serialId, viewonly == "1", Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(SerialKiemKe), new { id = auditId, productId, viewonly });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo)
    {
        var r = await w3.ApproveAuditAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo switch
        {
            "SerialKiemKe" => RedirectToAction(nameof(SerialKiemKe), new { id }),
            "Audit" => RedirectToAction(nameof(Audit)),
            "Action" => RedirectToAction(nameof(Action), new { id }),
            _ => RedirectToAction(nameof(LoKiemKe), new { id })
        };
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(int id, string? returnTo)
    {
        var r = await w3.FinishAuditAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo switch
        {
            "SerialKiemKe" => RedirectToAction(nameof(SerialKiemKe), new { id }),
            "Audit" => RedirectToAction(nameof(Audit)),
            "Action" => RedirectToAction(nameof(Action), new { id }),
            _ => RedirectToAction(nameof(LoKiemKe), new { id })
        };
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo)
    {
        var r = await w3.CancelAuditAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo switch
        {
            "SerialKiemKe" => RedirectToAction(nameof(SerialKiemKe), new { id }),
            "Audit" => RedirectToAction(nameof(Audit)),
            "Action" => RedirectToAction(nameof(Action), new { id }),
            _ => RedirectToAction(nameof(LoKiemKe), new { id })
        };
    }

    /// <summary>Màn 10 Wave 5: Tồn kho chưa kiểm kê (port 1:1 GetTonKhoNoKK.cshtml — InvF_InvAuditDtl).</summary>
    public async Task<IActionResult> TonKhoNoKK(int? id, string? productCode, string? invCode)
    {
        var allAudits = await w3.ListAuditsAsync(null, null, null);
        ViewBag.AllAudits = allAudits;
        ViewBag.ProductCode = productCode;
        ViewBag.InvCode = invCode;
        var audit = id.HasValue && id.Value > 0
            ? (await w3.GetAuditAsync(id.Value) ?? new InvAudit())
            : (allAudits.FirstOrDefault() is { } f ? (await w3.GetAuditAsync(f.Id) ?? new InvAudit()) : new InvAudit());
        ViewBag.Audit = audit;
        var rows = audit.Id > 0 ? await w5.GetAuditTonKhoNoKKAsync(audit.Id, productCode, invCode) : new List<AuditTonKhoNoKKRow>();
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAddNoKK(int auditId, int productId, string? invCodeActual, decimal qtyActual)
    {
        try
        {
            var saved = await w5.QuickAddAuditNoKKAsync(auditId, productId, invCodeActual, qtyActual, Actor());
            TempData["Success"] = $"Đã xác nhận kiểm kê {saved.Product?.Code} (SL thực tế {saved.QtyActual:0.##}).";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(TonKhoNoKK), new { id = auditId });
    }

    /// <summary>Màn 5 Wave 6: Lưới quản lý &amp; thao tác hàng loạt phiếu kiểm kê (port 1:1 BindDataInvF_InvAudit.cshtml — InvF_InvAudit).</summary>
    public async Task<IActionResult> BindDataInvF_InvAudit([FromQuery] AuditSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w4.SearchAuditsPagedAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BatchAction(int[]? ids, string op)
    {
        var r = await w6.BatchAuditActionAsync(ids ?? [], op, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(BindDataInvF_InvAudit));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 3 FULL 1:1 ROUND-TRIP (6 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave3ApiController(IWave3Service w3, IWmsService wms) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── Màn 1: Lst_Product (Chọn & tra cứu hàng hóa xuất kho) ──

    [HttpGet("inv-out/products")]
    public async Task<IActionResult> LookupProductsForOut([FromQuery] ProductOutFilter filter)
    {
        var res = await w3.SearchProductsForOutAsync(filter);
        return Ok(new
        {
            totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount,
            items = res.Items
        });
    }

    [HttpPost("inv-out/{docId:int}/quick-add")]
    public async Task<IActionResult> QuickAddProductToInvOut(int docId, [FromBody] QuickAddOutReq req)
    {
        var r = await w3.QuickAddProductToInvOutAsync(docId, req.ProductId, req.Qty, req.UnitPrice, req.ActualLocation, req.LotNo, req.SerialNo, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 2: ProductInformation (Lô / Serial KH trả hàng) ──

    [HttpGet("inv-cus-return/{id:int}/product-info")]
    public async Task<IActionResult> GetCusReturnProductInfo(int id, [FromQuery] int? productId)
    {
        var doc = await w3.GetCusReturnInfoAsync(id);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", error = "Không tìm thấy phiếu khách hàng trả hàng." });
        var lots = await w3.GetCusReturnLotsAsync(id, productId);
        var serials = await w3.GetCusReturnSerialsAsync(id, productId);
        return Ok(new
        {
            doc.Id, ifInvCusReturnNo = doc.Code, doc.WarehouseId, invCodeIn = doc.Warehouse?.Code,
            doc.CustomerCode, doc.CustomerName, doc.RefNo, doc.RefType,
            status = doc.Status.ToString().ToUpperInvariant(),
            doc.TotalQty, doc.TotalValCusReturn, doc.TotalValCusReturnDesc, doc.TotalValVat, doc.TotalValCusReturnAfterDesc,
            lines = doc.Lines.Select(l => new
            {
                l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
                l.Qty, l.UnitCode, l.ActualLocation, l.UpCusReturn, l.UpCusReturnDesc, l.VatRate,
                l.ValCusReturn, l.ValVat, l.ValCusReturnAfterDesc, l.LotNo, l.SerialNo, l.Remark
            }),
            lots = lots.Select(x => new { x.Id, x.ProductId, productCode = x.Product?.Code, x.ProductLotNo, x.Qty, x.InvCodeInActual, x.ProductionDate, x.ExpiredDate }),
            serials = serials.Select(x => new { x.Id, x.ProductId, productCode = x.Product?.Code, x.SerialNo, x.ProductLotNo, x.InvCodeInActual })
        });
    }

    [HttpPost("inv-cus-return/{id:int}/lots")]
    public async Task<IActionResult> SaveCusReturnLot(int id, [FromBody] CusReturnLotReq req)
    {
        try
        {
            var saved = await w3.SaveCusReturnLotAsync(id, new InvCusReturnLot
            {
                Id = req.Id, ProductId = req.ProductId, ProductLotNo = req.ProductLotNo ?? "",
                Qty = req.Qty, InvCodeInActual = req.InvCodeInActual, ProductionDate = req.ProductionDate, ExpiredDate = req.ExpiredDate
            }, Actor());
            return Ok(new { ok = true, data = new { saved.Id, saved.ProductId, productCode = saved.Product?.Code, saved.ProductLotNo, saved.Qty, saved.InvCodeInActual, saved.ProductionDate, saved.ExpiredDate } });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-cus-return/{id:int}/lots/{lotId:int}")]
    public async Task<IActionResult> DeleteCusReturnLot(int id, int lotId)
    {
        var r = await w3.DeleteCusReturnLotAsync(id, lotId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-cus-return/{id:int}/serials")]
    public async Task<IActionResult> SaveCusReturnSerial(int id, [FromBody] CusReturnSerialReq req)
    {
        try
        {
            var saved = await w3.SaveCusReturnSerialAsync(id, new InvCusReturnSerial
            {
                Id = req.Id, ProductId = req.ProductId, SerialNo = req.SerialNo ?? "",
                ProductLotNo = req.ProductLotNo, InvCodeInActual = req.InvCodeInActual
            }, Actor());
            return Ok(new { ok = true, data = new { saved.Id, saved.ProductId, productCode = saved.Product?.Code, saved.SerialNo, saved.ProductLotNo, saved.InvCodeInActual } });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-cus-return/{id:int}/serials/{serialId:int}")]
    public async Task<IActionResult> DeleteCusReturnSerial(int id, int serialId)
    {
        var r = await w3.DeleteCusReturnSerialAsync(id, serialId, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 4: GetProductSearchOrder (Tìm kiếm hàng hóa từ đơn hàng / RefNo) ──

    [HttpGet("orders")]
    public async Task<IActionResult> ListOrders([FromQuery] string? q, [FromQuery] string? orderType)
    {
        var list = await w3.ListSalesOrdersAsync(q, orderType);
        return Ok(list.Select(o => new
        {
            o.Id, o.OrderNo, o.OrderNoSys, o.OrderType, o.CustomerCode, o.CustomerName, o.WarehouseId,
            status = o.Status.ToString().ToUpperInvariant(), o.OrderDate, o.Remark,
            lines = o.Lines.Select(l => new { l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name, l.UnitCode, l.QtyAppr, l.UpSell })
        }));
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] SalesOrderCreateReq req)
    {
        try
        {
            var lines = (req.Lines ?? []).Select(l => new SalesOrderLine { ProductId = l.ProductId, UnitCode = l.UnitCode, QtyAppr = l.QtyAppr, UpSell = l.UpSell, Remark = l.Remark }).ToList();
            var saved = await w3.CreateSalesOrderAsync(new SalesOrder
            {
                OrderNo = req.OrderNo ?? "", OrderNoSys = req.OrderNoSys ?? "", OrderType = req.OrderType ?? "ORDERSO",
                CustomerCode = req.CustomerCode, CustomerName = req.CustomerName, WarehouseId = req.WarehouseId, Remark = req.Remark
            }, lines, Actor());
            return Ok(new { ok = true, id = saved.Id, orderNo = saved.OrderNo, orderNoSys = saved.OrderNoSys });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("inv-out/search-order-products")]
    public async Task<IActionResult> SearchOrderProducts([FromQuery] OrderProductSearchFilter filter)
        => Ok(await w3.SearchOrderProductsAsync(filter));

    [HttpPost("inv-out/{docId:int}/add-order-products")]
    public async Task<IActionResult> AddOrderProducts(int docId, [FromBody] AddOrderProductsReq req)
    {
        var r = await w3.AddOrderProductsToInvOutAsync(docId, req.RefNo ?? "", req.RefType ?? "", req.Lines ?? [], Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 3 & 5: Kiểm kê kho (InvF_InvAudit, LoKiemKe, SerialKiemKe) ──

    [HttpGet("inv-audit")]
    public async Task<IActionResult> ListAudits([FromQuery] string? q, [FromQuery] InvFormStatus? status, [FromQuery] int? warehouseId)
        => Ok((await w3.ListAuditsAsync(q, status, warehouseId)).Select(MapAuditSummary));

    [HttpGet("inv-audit/{id:int}")]
    public async Task<IActionResult> GetAudit(int id)
    {
        var a = await w3.GetAuditAsync(id);
        return a == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", error = "Không tìm thấy phiếu kiểm kê." })
            : Ok(MapAuditDetail(a));
    }

    [HttpPost("inv-audit")]
    public async Task<IActionResult> CreateAudit([FromBody] InvAuditSaveReq req)
    {
        try
        {
            var lines = req.Lines?.Select(l => new InvAuditLine
            {
                ProductId = l.ProductId, InvCodeInit = l.InvCodeInit, InvCodeActual = l.InvCodeActual,
                QtyInit = l.QtyInit, QtyActual = l.QtyActual, UpAudit = l.UpAudit, Remark = l.Remark, FlagExist = l.FlagExist ?? true
            }).ToList();
            var saved = await w3.SaveAuditAsync(new InvAudit { Code = req.Code ?? "", WarehouseId = req.WarehouseId, Remark = req.Remark },
                lines, req.AutoPopulateFromStock ?? true, Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapAuditDetail(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("inv-audit/{id:int}/lots")]
    public async Task<IActionResult> GetAuditLots(int id, [FromQuery] int? productId, [FromQuery] string? lotNo, [FromQuery] DateTime? expFrom, [FromQuery] DateTime? expTo)
    {
        var list = await w3.GetAuditLotsAsync(id, productId, lotNo, expFrom, expTo);
        return Ok(list.Select(MapAuditLot));
    }

    [HttpPost("inv-audit/{id:int}/lots")]
    public async Task<IActionResult> SaveAuditLots(int id, [FromBody] InvAuditLotBatchReq req)
    {
        try
        {
            var saved = await w3.SaveAuditLotsAsync(id, req.ProductId, req.Lots ?? [], req.ViewOnly, Actor());
            return Ok(new { ok = true, items = saved.Select(MapAuditLot) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-audit/{id:int}/lots/{lotId:int}")]
    public async Task<IActionResult> UpdateAuditLot(int id, int lotId, [FromBody] InvAuditLotPartialReq req)
    {
        try
        {
            var current = (await w3.GetAuditLotsAsync(id, null, null, null, null)).FirstOrDefault(x => x.Id == lotId);
            if (current == null) return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", error = "Không tìm thấy dòng lô." });
            var saved = await w3.UpsertAuditLotAsync(id, current.ProductId, new InvAuditLotInput
            {
                Id = lotId,
                InvCodeInit = req.InvCodeInit ?? current.InvCodeInit,
                InvCodeActual = req.InvCodeActual ?? current.InvCodeActual,
                ProductLotNo = req.ProductLotNo ?? current.ProductLotNo,
                ProductLotNoActual = req.ProductLotNoActual ?? current.ProductLotNoActual ?? current.ProductLotNo,
                QtyInit = req.QtyInit ?? current.QtyInit,
                QtyActual = req.QtyActual ?? current.QtyActual,
                ProductionDate = req.ProductionDate ?? current.ProductionDate,
                ExpiredDate = req.ExpiredDate ?? current.ExpiredDate,
                FlagExist = req.FlagExist ?? current.FlagExist
            }, req.ViewOnly, Actor());
            return Ok(new { ok = true, data = MapAuditLot(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-audit/{id:int}/lots/{lotId:int}")]
    public async Task<IActionResult> DeleteAuditLot(int id, int lotId, [FromQuery] bool viewOnly = false)
    {
        var r = await w3.DeleteAuditLotAsync(id, lotId, viewOnly, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpGet("inv-audit/{id:int}/serials")]
    public async Task<IActionResult> GetAuditSerials(int id, [FromQuery] int? productId, [FromQuery] string? q)
    {
        var list = await w3.GetAuditSerialsAsync(id, productId, q);
        return Ok(list.Select(MapAuditSerial));
    }

    [HttpPost("inv-audit/{id:int}/serials/scan")]
    public async Task<IActionResult> ScanAuditSerial(int id, [FromBody] InvAuditSerialScanReq req)
    {
        try
        {
            var saved = await w3.ScanAuditSerialAsync(id, req.ProductId, req.SerialNo ?? "", req.InvCodeActual, req.ViewOnly, Actor());
            return Ok(new { ok = true, data = MapAuditSerial(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-audit/{id:int}/serials")]
    public async Task<IActionResult> SaveAuditSerials(int id, [FromBody] InvAuditSerialBatchReq req)
    {
        try
        {
            var saved = await w3.SaveAuditSerialsAsync(id, req.ProductId, req.Serials ?? [], req.ViewOnly, Actor());
            return Ok(new { ok = true, items = saved.Select(MapAuditSerial) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpDelete("inv-audit/{id:int}/serials/{serialId:int}")]
    public async Task<IActionResult> DeleteAuditSerial(int id, int serialId, [FromQuery] bool viewOnly = false)
    {
        var r = await w3.DeleteAuditSerialAsync(id, serialId, viewOnly, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-audit/{id:int}/approve")]
    public async Task<IActionResult> ApproveAudit(int id)
    {
        var r = await w3.ApproveAuditAsync(id, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        return Ok(new { ok = true, msg = r.Msg, data = MapAuditDetail((await w3.GetAuditAsync(id))!) });
    }

    [HttpPost("inv-audit/{id:int}/finish")]
    public async Task<IActionResult> FinishAudit(int id)
    {
        var r = await w3.FinishAuditAsync(id, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        return Ok(new { ok = true, msg = r.Msg, data = MapAuditDetail((await w3.GetAuditAsync(id))!) });
    }

    [HttpPost("inv-audit/{id:int}/cancel")]
    public async Task<IActionResult> CancelAudit(int id)
    {
        var r = await w3.CancelAuditAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Màn 6: ExportCross (Phiếu xuất chéo — 1:1 InvF_InventoryOut_SaveAndAppr_CheoX_New20231208) ──

    [HttpGet("inv-out/export-cross")]
    public async Task<IActionResult> ListExportCross([FromQuery] ExportCrossFilter filter)
        => Ok((await w3.ListExportCrossAsync(filter)).Select(MapExportCross));

    [HttpGet("inv-out/export-cross/roots")]
    public async Task<IActionResult> ListExportCrossRoots()
        => Ok((await w3.ListExportCrossRootCandidatesAsync()).Select(MapExportCross));

    [HttpGet("inv-out/export-cross/{id:int}")]
    public async Task<IActionResult> GetExportCross(int id)
    {
        var d = await w3.GetExportCrossAsync(id);
        return d == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", error = "Không tìm thấy phiếu xuất chéo." })
            : Ok(MapExportCross(d));
    }

    [HttpPost("inv-out/export-cross")]
    public async Task<IActionResult> CreateExportCross([FromBody] ExportCrossSaveReq req)
    {
        try
        {
            var lines = await ToExportCrossLinesAsync(req.Lines);
            var saved = await w3.SaveExportCrossAsync(ToExportCrossEntity(req, 0), lines, Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapExportCross(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-out/export-cross/save-and-appr")]
    public async Task<IActionResult> SaveAndApprExportCross([FromBody] ExportCrossSaveReq req)
    {
        try
        {
            var lines = await ToExportCrossLinesAsync(req.Lines) ?? [];
            var saved = await w3.SaveAndApprExportCrossAsync(ToExportCrossEntity(req, 0), lines, Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapExportCross(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-out/export-cross/{id:int}")]
    public async Task<IActionResult> UpdateExportCross(int id, [FromBody] ExportCrossSaveReq req)
    {
        try
        {
            var lines = req.Lines != null ? await ToExportCrossLinesAsync(req.Lines) : null;
            var saved = await w3.SaveExportCrossAsync(ToExportCrossEntity(req, id), lines, Actor(), isPartialUpdate: true);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapExportCross(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-out/export-cross/{id:int}/approve")]
    public async Task<IActionResult> ApproveExportCross(int id)
    {
        var r = await w3.ApproveExportCrossAsync(id, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        return Ok(new { ok = true, msg = r.Msg, data = MapExportCross((await w3.GetExportCrossAsync(id))!) });
    }

    [HttpPost("inv-out/export-cross/{id:int}/cancel")]
    public async Task<IActionResult> CancelExportCross(int id)
    {
        var r = await w3.CancelExportCrossAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Mappers ──

    private static object MapAuditSummary(InvAudit a) => new
    {
        a.Id, ifInvAudNo = a.Code, a.WarehouseId, invCodeAudit = a.Warehouse?.Code, invNameAudit = a.Warehouse?.Name,
        ifInvAuditStatus = a.Status.ToString().ToUpperInvariant(), a.Remark,
        a.CreatedAt, a.CreatedBy, a.ApprovedAt, a.ApprovedBy, a.FinishedAt, a.FinishedBy,
        a.PostedInDocCode, a.PostedOutDocCode,
        lineCount = a.Lines.Count, lotCount = a.Lots.Count, serialCount = a.Serials.Count
    };

    private static object MapAuditDetail(InvAudit a) => new
    {
        a.Id, a.OrgId, ifInvAudNo = a.Code, a.WarehouseId, invCodeAudit = a.Warehouse?.Code, invNameAudit = a.Warehouse?.Name,
        ifInvAuditStatus = a.Status.ToString().ToUpperInvariant(), a.Remark,
        a.UserCodeCreate, a.UserNameCreate, a.CreatedAt, a.CreatedBy, a.UpdatedAt, a.UpdatedBy,
        a.ApprovedAt, a.ApprovedBy, a.FinishedAt, a.FinishedBy, a.CancelledAt, a.CancelledBy,
        a.PostedInDocCode, a.PostedOutDocCode,
        lines = a.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
            l.InvCodeInit, l.InvCodeActual, l.QtyInit, l.QtyActual, l.DiffQty, l.UpAudit, l.ValAudit,
            l.UnitCode, l.InventoryAction, l.FlagExist, l.FlagAudit, l.StatusDtl, l.Remark
        }),
        lots = a.Lots.Select(MapAuditLot),
        serials = a.Serials.Select(MapAuditSerial)
    };

    private static object MapAuditLot(InvAuditLot l) => new
    {
        l.Id, l.AuditId, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
        l.InvCodeInit, l.InvCodeActual, l.ProductLotNo, l.ProductLotNoActual,
        l.QtyInit, l.QtyActual, l.DiffQty, l.ProductionDate, l.ExpiredDate, l.ValDateExpired,
        l.FlagExist, l.InventoryAction, l.Status, l.LogLuAt, l.LogLuBy
    };

    private static object MapAuditSerial(InvAuditSerial s) => new
    {
        s.Id, s.AuditId, s.ProductId, productCode = s.Product?.Code, productName = s.Product?.Name,
        s.InvCodeInit, s.InvCodeActual, s.SerialNo, s.SerialNoActual, s.ProductLotNo,
        s.FlagExist, s.IsChecked, s.InventoryAction, s.Status, s.LogLuAt, s.LogLuBy
    };

    private static object MapExportCross(StockDoc d) => new
    {
        d.Id, ifInvOutNo = d.Code, ifInvOutNoRoot = d.InvOutNoRoot, invOutType = d.InvType,
        invCode = d.FromWarehouse?.Code, fromWarehouseId = d.FromWarehouseId, fromWarehouseName = d.FromWarehouse?.Name,
        invCodeReceive = d.ToWarehouse?.Code, toWarehouseId = d.ToWarehouseId, toWarehouseName = d.ToWarehouse?.Name,
        d.CustomerCode, customerName = d.PartnerName, d.RefNo, d.RefNoSys, d.RefType,
        d.InvCfCode01, d.InvCfCode02, d.InvCfCode03, remark = d.Note,
        status = d.SkycicStatus, d.Date, d.CreatedAt, d.CreatedBy, d.ApprovedAt, d.ApprovedBy,
        d.TotalValBeforeVat, d.TotalValDesc, d.TotalValAfterDesc, d.TotalValVat, d.TotalValAfterVat,
        totalQty = d.TotalQty,
        lines = d.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
            l.UnitCode, qty = l.Quantity, l.QtyInv, upOut = l.UnitPrice, upOutDesc = l.UnitPriceDesc,
            l.VatRate, l.ValBeforeVat, l.ValDesc, l.ValAfterDesc, l.ValVat, l.ValAfterVat,
            l.ActualLocation, l.LotNo, l.SerialNo, l.Remark
        })
    };

    private static StockDoc ToExportCrossEntity(ExportCrossSaveReq r, int id) => new()
    {
        Id = id, Code = r.IfInvOutNo ?? "", InvType = r.InvOutType,
        FromWarehouseId = r.FromWarehouseId, ToWarehouseId = r.ToWarehouseId,
        InvOutNoRoot = r.IfInvOutNoRoot, CustomerCode = r.CustomerCode, PartnerName = r.CustomerName,
        OrderNo = r.OrderNo, OrderNoSys = r.OrderNoSys,
        RefNo = r.RefNo, RefNoSys = r.RefNoSys, RefType = r.RefType,
        InvCfCode01 = r.InvCfCode01, InvCfCode02 = r.InvCfCode02, InvCfCode03 = r.InvCfCode03,
        Note = r.Remark, Date = r.Date ?? default
    };

    private async Task<List<StockDocLine>?> ToExportCrossLinesAsync(List<ExportCrossLineReq>? lines)
    {
        if (lines == null) return null;
        var prods = (await wms.ProductsAsync()).ToDictionary(p => p.Id);
        return lines.Select(l =>
        {
            prods.TryGetValue(l.ProductId, out var p);
            return new StockDocLine
            {
                ProductId = l.ProductId, Quantity = l.Qty, UnitPrice = l.UpOut ?? p?.SalePrice ?? 0m,
                UnitPriceDesc = l.UpOutDesc ?? 0m, VatRate = l.VatRate ?? p?.VatRate ?? 10m,
                UnitCode = l.UnitCode, ActualLocation = l.InvCodeOutActual,
                LotNo = l.LotNo, SerialNo = l.SerialNo, Remark = l.Remark
            };
        }).ToList();
    }
}

// ── Wave 3 API Request DTOs ──

public class QuickAddOutReq
{
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public decimal? UnitPrice { get; set; }
    public string? ActualLocation { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
}

public class CusReturnLotReq
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? ProductLotNo { get; set; }
    public decimal Qty { get; set; }
    public string? InvCodeInActual { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiredDate { get; set; }
}

public class CusReturnSerialReq
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? SerialNo { get; set; }
    public string? ProductLotNo { get; set; }
    public string? InvCodeInActual { get; set; }
}

public class SalesOrderCreateReq
{
    public string? OrderNo { get; set; }
    public string? OrderNoSys { get; set; }
    public string? OrderType { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public int? WarehouseId { get; set; }
    public string? Remark { get; set; }
    public List<SalesOrderLineReq>? Lines { get; set; }
}

public class SalesOrderLineReq
{
    public int ProductId { get; set; }
    public string? UnitCode { get; set; }
    public decimal QtyAppr { get; set; }
    public decimal UpSell { get; set; }
    public string? Remark { get; set; }
}

public class AddOrderProductsReq
{
    public string? RefNo { get; set; }
    public string? RefType { get; set; }
    public List<OrderLinePickReq>? Lines { get; set; }
}

public class InvAuditSaveReq
{
    public string? Code { get; set; }
    public int WarehouseId { get; set; }
    public string? Remark { get; set; }
    public bool? AutoPopulateFromStock { get; set; }
    public List<InvAuditLineReq>? Lines { get; set; }
}

public class InvAuditLineReq
{
    public int ProductId { get; set; }
    public string? InvCodeInit { get; set; }
    public string? InvCodeActual { get; set; }
    public decimal QtyInit { get; set; }
    public decimal QtyActual { get; set; }
    public decimal UpAudit { get; set; }
    public bool? FlagExist { get; set; }
    public string? Remark { get; set; }
}

public class InvAuditLotBatchReq
{
    public int ProductId { get; set; }
    public bool ViewOnly { get; set; }
    public List<InvAuditLotInput>? Lots { get; set; }
}

public class InvAuditLotPartialReq
{
    public string? InvCodeInit { get; set; }
    public string? InvCodeActual { get; set; }
    public string? ProductLotNo { get; set; }
    public string? ProductLotNoActual { get; set; }
    public decimal? QtyInit { get; set; }
    public decimal? QtyActual { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiredDate { get; set; }
    public bool? FlagExist { get; set; }
    public bool ViewOnly { get; set; }
}

public class InvAuditSerialScanReq
{
    public int ProductId { get; set; }
    public string? SerialNo { get; set; }
    public string? InvCodeActual { get; set; }
    public bool ViewOnly { get; set; }
}

public class InvAuditSerialBatchReq
{
    public int ProductId { get; set; }
    public bool ViewOnly { get; set; }
    public List<InvAuditSerialInput>? Serials { get; set; }
}

public class ExportCrossSaveReq
{
    public string? IfInvOutNo { get; set; }
    public string? IfInvOutNoRoot { get; set; }
    public string? InvOutType { get; set; }
    public int? FromWarehouseId { get; set; }
    public int? ToWarehouseId { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderNoSys { get; set; }
    public string? RefNo { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefType { get; set; }
    public string? InvCfCode01 { get; set; }
    public string? InvCfCode02 { get; set; }
    public string? InvCfCode03 { get; set; }
    public string? Remark { get; set; }
    public DateTime? Date { get; set; }
    public List<ExportCrossLineReq>? Lines { get; set; }
}

public class ExportCrossLineReq
{
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public decimal? UpOut { get; set; }
    public decimal? UpOutDesc { get; set; }
    public decimal? VatRate { get; set; }
    public string? UnitCode { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public string? Remark { get; set; }
}
