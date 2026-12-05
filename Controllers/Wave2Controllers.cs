using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 2.1: KHÁCH HÀNG TRẢ HÀNG — Load_Table_InvF_InventoryCusReturnDtl
// ═══════════════════════════════════════════════════════════════════════

public class InvCusReturnController(IWave2Service w2, IInvOperationsService inv, IWmsService wms, IWave3Service w3, IWave5Service w5) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 8 Wave 5: Danh sách &amp; bộ lọc KH trả hàng (port 1:1 BindDataInvF_InventoryCusReturn.cshtml — InvF_InventoryCusReturn).</summary>
    public async Task<IActionResult> Index([FromQuery] CusReturnSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w5.SearchCusReturnsPagedAsync(filter));
    }

    /// <summary>Màn hình chi tiết KH trả hàng (port 1:1 Load_Table_InvF_InventoryCusReturnDtl.cshtml — InvF_InventoryCusReturnDtl).</summary>
    public async Task<IActionResult> Details(int? id, string? pq)
    {
        await FillViewBagsAsync(pq);
        InvCusReturn doc;
        if (id.HasValue && id.Value > 0)
            doc = await w2.GetCusReturnAsync(id.Value) ?? new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" };
        else if ((await w2.ListCusReturnsAsync(null, null, null)).FirstOrDefault() is { } first)
            doc = await w2.GetCusReturnAsync(first.Id) ?? new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" };
        else
            doc = new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" };
        return View(doc);
    }

    public async Task<IActionResult> Create()
    {
        await FillViewBagsAsync(null);
        return View("Details", new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" });
    }

    private async Task FillViewBagsAsync(string? pq)
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await inv.SearchProductsAsync(pq);
        ViewBag.PQ = pq;
        ViewBag.AllDocs = await w2.ListCusReturnsAsync(null, null, null);
        ViewBag.ApprovedInvOuts = await inv.ListInvOutAsync(null, DocStatus.Posted, null);
        ViewBag.Customers = (await w2.SearchCustomersAsync(new CustomerFilter { PageSize = 200 })).Items;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(InvCusReturn input)
    {
        try
        {
            var saved = await w2.SaveCusReturnAsync(input, null, Actor());
            TempData["Success"] = $"Đã lưu phiếu KH trả hàng {saved.Code}.";
            return RedirectToAction(nameof(Details), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return input.Id > 0 ? RedirectToAction(nameof(Details), new { id = input.Id }) : RedirectToAction(nameof(Create));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLine(int cusReturnId, int productId, decimal qty, decimal upCusReturn, decimal upCusReturnDesc,
        string? vatRateCode, decimal vatRate, string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await w2.AddCusReturnLineAsync(cusReturnId, new InvCusReturnLine
        {
            ProductId = productId, Qty = qty, UpCusReturn = upCusReturn, UpCusReturnDesc = upCusReturnDesc,
            VatRateCode = vatRateCode, VatRate = vatRate, ActualLocation = actualLocation, UnitCode = unitCode,
            LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLine(int cusReturnId, int lineId, decimal qty, decimal upCusReturn, decimal upCusReturnDesc,
        string? vatRateCode, decimal vatRate, string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await w2.UpdateCusReturnLineAsync(cusReturnId, lineId, new InvCusReturnLine
        {
            Qty = qty, UpCusReturn = upCusReturn, UpCusReturnDesc = upCusReturnDesc,
            VatRateCode = vatRateCode, VatRate = vatRate, ActualLocation = actualLocation, UnitCode = unitCode,
            LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLine(int cusReturnId, int lineId)
    {
        var r = await w2.DeleteCusReturnLineAsync(cusReturnId, lineId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo)
    {
        var r = await w2.ApproveCusReturnAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo)
    {
        var r = await w2.CancelCusReturnAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await w5.DeleteCusReturnAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    // ── Wave 3 Màn 2: ProductInformation (Chi tiết hàng hóa + Lô / Serial KH trả hàng) ──

    /// <summary>Màn 2 Wave 3: Chi tiết hàng hóa &amp; Lô/Serial KH trả hàng (port 1:1 ProductInformation.cshtml — InvF_InventoryCusReturnDtl).</summary>
    public async Task<IActionResult> ProductInformation(int? id, int? productId, string? pq)
    {
        await FillViewBagsAsync(pq);
        InvCusReturn doc;
        if (id.HasValue && id.Value > 0)
            doc = await w2.GetCusReturnAsync(id.Value) ?? new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" };
        else if ((await w2.ListCusReturnsAsync(null, null, null)).FirstOrDefault() is { } first)
            doc = await w2.GetCusReturnAsync(first.Id) ?? new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" };
        else
            doc = new InvCusReturn { InvInType = "CUSTOMERRETURN", RefType = "STOCKOUT" };

        ViewBag.ProductId = productId;
        ViewBag.Lots = doc.Id > 0 ? await w3.GetCusReturnLotsAsync(doc.Id, productId) : new List<InvCusReturnLot>();
        ViewBag.Serials = doc.Id > 0 ? await w3.GetCusReturnSerialsAsync(doc.Id, productId) : new List<InvCusReturnSerial>();
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLot(int cusReturnId, InvCusReturnLot input)
    {
        try
        {
            var saved = await w3.SaveCusReturnLotAsync(cusReturnId, input, Actor());
            TempData["Success"] = $"Đã lưu lô trả hàng {saved.ProductLotNo} (SL {saved.Qty:0.##}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ProductInformation), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLot(int cusReturnId, int lotId)
    {
        var r = await w3.DeleteCusReturnLotAsync(cusReturnId, lotId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ProductInformation), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSerial(int cusReturnId, InvCusReturnSerial input)
    {
        try
        {
            var saved = await w3.SaveCusReturnSerialAsync(cusReturnId, input, Actor());
            TempData["Success"] = $"Đã thêm Serial trả hàng {saved.SerialNo}.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ProductInformation), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSerial(int cusReturnId, int serialId)
    {
        var r = await w3.DeleteCusReturnSerialAsync(cusReturnId, serialId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ProductInformation), new { id = cusReturnId });
    }

    /// <summary>Màn 9 Wave 7: Popup chọn khách hàng cho phiếu trả lại (port 1:1 ShowPopupCustomer.cshtml — Mst_Customer).</summary>
    [HttpGet]
    [Route("InvCusReturn/ShowPopupCustomer")]
    [Route("InvF_InventoryCusReturn/ShowPopupCustomer")]
    public async Task<IActionResult> ShowPopupCustomer([FromServices] IWave7Service w7, [FromQuery] PopupCustomerFilter filter, int? cusReturnId)
    {
        ViewBag.Filter = filter;
        ViewBag.CusReturnId = cusReturnId;
        ViewBag.DraftDocs = (await w5.SearchCusReturnsPagedAsync(new CusReturnSearchFilter { Status = InvFormStatus.Pending, PageSize = 50 })).Items;
        return View("ShowPopupCustomer", await w7.SearchPopupCustomersAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvCusReturn/AttachCustomer")]
    [Route("InvF_InventoryCusReturn/AttachCustomer")]
    public async Task<IActionResult> AttachCustomer([FromServices] IWave7Service w7, int cusReturnId, string customerCode)
    {
        var r = await w7.AttachCustomerToCusReturnAsync(cusReturnId, customerCode, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ShowPopupCustomer), new { cusReturnId });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// MVC WAVE 2.4: DANH MỤC KHÁCH HÀNG / NCC — BindDataMst_Customer
// ═══════════════════════════════════════════════════════════════════════

public class CustomerController(IWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Danh sách &amp; bộ lọc khách hàng/NCC (port 1:1 BindDataMst_Customer.cshtml — Mst_Customer).</summary>
    public async Task<IActionResult> Index([FromQuery] CustomerFilter filter, int? editId)
    {
        var all = (await w2.SearchCustomersAsync(new CustomerFilter { PageSize = 200 })).Items;
        ViewBag.Filter = filter;
        ViewBag.Groups = all.Select(c => c.CustomerGrpCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        ViewBag.Sources = all.Select(c => c.CustomerSourceCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        ViewBag.EditModel = editId.HasValue && editId.Value > 0 ? await w2.GetCustomerAsync(editId.Value) : null;
        return View(await w2.SearchCustomersAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Customer input)
    {
        try
        {
            var saved = await w2.SaveCustomerAsync(input, Actor());
            TempData["Success"] = $"Đã lưu khách hàng/NCC {saved.CustomerCode} — {saved.CustomerName}.";
            return RedirectToAction(nameof(Index));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Index), new { editId = input.Id > 0 ? input.Id : (int?)null });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int[] ids, bool active)
    {
        var r = await w2.SetCustomersActiveAsync(ids, active, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int[] ids)
    {
        var r = await w2.DeleteCustomersAsync(ids, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }
}

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 2 FULL 1:1 ROUND-TRIP
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave2ApiController(IWave2Service w2, IWmsService wms) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── 1. InvF_InventoryCusReturn & InvF_InventoryCusReturnDtl ──

    [HttpGet("inv-cus-return")]
    public async Task<IActionResult> ListCusReturns([FromQuery] string? q, [FromQuery] InvFormStatus? status, [FromQuery] int? warehouseId)
        => Ok((await w2.ListCusReturnsAsync(q, status, warehouseId)).Select(MapCusReturnSummary));

    [HttpGet("inv-cus-return/{id:int}")]
    public async Task<IActionResult> GetCusReturn(int id)
    {
        var d = await w2.GetCusReturnAsync(id);
        return d == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", error = "Không tìm thấy phiếu khách hàng trả hàng." })
            : Ok(MapCusReturnDetail(d));
    }

    [HttpPost("inv-cus-return")]
    public async Task<IActionResult> CreateCusReturn([FromBody] InvCusReturnSaveReq req)
    {
        try
        {
            var saved = await w2.SaveCusReturnAsync(ToCusReturnEntity(req, 0), await ToCusReturnLinesAsync(req.Lines), Actor());
            var full = await w2.GetCusReturnAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapCusReturnDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-cus-return/{id:int}")]
    public async Task<IActionResult> UpdateCusReturn(int id, [FromBody] InvCusReturnSaveReq req)
    {
        try
        {
            var saved = await w2.SaveCusReturnAsync(ToCusReturnEntity(req, id), req.Lines != null ? await ToCusReturnLinesAsync(req.Lines) : null, Actor());
            var full = await w2.GetCusReturnAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapCusReturnDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-cus-return/{id:int}/lines")]
    public async Task<IActionResult> AddCusReturnLine(int id, [FromBody] InvCusReturnLineReq req)
    {
        var lines = await ToCusReturnLinesAsync([req]);
        var r = await w2.AddCusReturnLineAsync(id, lines![0], Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await w2.GetCusReturnAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapCusReturnDetail(full!) });
    }

    [HttpPut("inv-cus-return/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> UpdateCusReturnLine(int id, int lineId, [FromBody] InvCusReturnLineReq req)
    {
        var r = await w2.UpdateCusReturnLineAsync(id, lineId, new InvCusReturnLine
        {
            Qty = req.Qty, UpCusReturn = req.UpCusReturn ?? 0m, UpCusReturnDesc = req.UpCusReturnDesc,
            VatRateCode = req.VatRateCode, VatRate = req.Vat, ActualLocation = req.InvCodeInActual,
            UnitCode = req.UnitCode, LotNo = req.LotNo, SerialNo = req.SerialNo,
            FlagLot = req.FlagLot, FlagSerial = req.FlagSerial, Remark = req.Remark
        }, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await w2.GetCusReturnAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapCusReturnDetail(full!) });
    }

    [HttpDelete("inv-cus-return/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> DeleteCusReturnLine(int id, int lineId)
    {
        var r = await w2.DeleteCusReturnLineAsync(id, lineId, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await w2.GetCusReturnAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapCusReturnDetail(full!) });
    }

    [HttpPost("inv-cus-return/{id:int}/approve")]
    public async Task<IActionResult> ApproveCusReturn(int id)
    {
        var r = await w2.ApproveCusReturnAsync(id, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await w2.GetCusReturnAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapCusReturnDetail(full!) });
    }

    [HttpPost("inv-cus-return/{id:int}/cancel")]
    public async Task<IActionResult> CancelCusReturn(int id)
    {
        var r = await w2.CancelCusReturnAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 2. Mst_Product (ProductInformation_Update & BindDataMst_Product) ──

    [HttpGet("products/search")]
    public async Task<IActionResult> SearchProducts([FromQuery] ProductFilter filter)
    {
        var res = await w2.SearchProductsExAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items.Select(MapProductFull) });
    }

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> GetProduct(int id)
    {
        var p = await w2.GetProductAsync(id);
        return p == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Product_CheckDB_ProductNotFound", error = "Không tìm thấy hàng hóa." })
            : Ok(MapProductFull(p));
    }

    [HttpPost("products/save")]
    public async Task<IActionResult> SaveProduct([FromBody] MstProductSaveReq req)
    {
        try
        {
            var saved = await w2.SaveProductAsync(ToProductEntity(req, req.Id), Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapProductFull(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("products/{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] MstProductSaveReq req)
    {
        try
        {
            var saved = await w2.SaveProductAsync(ToProductEntity(req, id), Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapProductFull(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("products/status")]
    public async Task<IActionResult> SetProductsStatus([FromBody] BatchStatusReq req)
    {
        var r = await w2.SetProductsActiveAsync(req.Ids ?? [], req.FlagActive, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpDelete("products/{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var r = await w2.DeleteProductsAsync([id], Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 3. Mst_Customer (BindDataMst_Customer) ──

    [HttpGet("customers")]
    public async Task<IActionResult> SearchCustomers([FromQuery] CustomerFilter filter)
    {
        var res = await w2.SearchCustomersAsync(filter);
        return Ok(new { totalCount = res.TotalCount, page = res.Page, pageSize = res.PageSize, pageCount = res.PageCount, items = res.Items.Select(MapCustomerFull) });
    }

    [HttpGet("customers/{id:int}")]
    public async Task<IActionResult> GetCustomer(int id)
    {
        var c = await w2.GetCustomerAsync(id);
        return c == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Customer_Update_Input_Mst_CustomerTblNotFound", error = "Không tìm thấy khách hàng." })
            : Ok(MapCustomerFull(c));
    }

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] MstCustomerSaveReq req)
    {
        try
        {
            var saved = await w2.SaveCustomerAsync(ToCustomerEntity(req, 0), Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.CustomerCode, data = MapCustomerFull(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("customers/{id:int}")]
    public async Task<IActionResult> UpdateCustomer(int id, [FromBody] MstCustomerSaveReq req)
    {
        try
        {
            var saved = await w2.SaveCustomerAsync(ToCustomerEntity(req, id), Actor());
            return Ok(new { ok = true, id = saved.Id, code = saved.CustomerCode, data = MapCustomerFull(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("customers/status")]
    public async Task<IActionResult> SetCustomersStatus([FromBody] BatchStatusReq req)
    {
        var r = await w2.SetCustomersActiveAsync(req.Ids ?? [], req.FlagActive, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpDelete("customers/{id:int}")]
    public async Task<IActionResult> DeleteCustomer(int id)
    {
        var r = await w2.DeleteCustomersAsync([id], Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Mappers (đủ 100% cột nguồn — chống lỗi câm §12) ──

    private static object MapCusReturnSummary(InvCusReturn r) => new
    {
        r.Id, ifInvCusReturnNo = r.Code, r.InvInType, r.WarehouseId, invCodeIn = r.Warehouse?.Code, invNameIn = r.Warehouse?.Name,
        r.CustomerCode, r.CustomerCodeSys, r.CustomerName, r.InvoiceNo, r.OrderNo, r.OrderType,
        r.RefType, r.RefNo, r.RefNoSys,
        r.TotalValCusReturn, r.TotalValCusReturnDesc, totalValVat = r.TotalValVat, r.TotalValCusReturnAfterDesc,
        totalQty = r.TotalQty, lineCount = r.Lines.Count,
        ifInvCusReturnStatus = r.Status.ToString().ToUpperInvariant(), r.PostedDocCode,
        r.CreatedAt, r.CreatedBy, r.ApprovedAt, r.ApprovedBy
    };

    private static object MapCusReturnDetail(InvCusReturn r) => new
    {
        r.Id, r.OrgId, ifInvCusReturnNo = r.Code, r.InvInType, r.WarehouseId, invCodeIn = r.Warehouse?.Code, invNameIn = r.Warehouse?.Name,
        r.CustomerCode, r.CustomerCodeSys, r.CustomerName, r.OrderNoSys, r.OrderNo, r.OrderType, r.InvoiceNo,
        r.RefNoSys, r.RefNo, r.RefType,
        r.TotalValCusReturn, r.TotalValCusReturnDesc, totalValVat = r.TotalValVat, r.TotalValCusReturnAfterDesc,
        ifInvCusReturnStatus = r.Status.ToString().ToUpperInvariant(), r.Remark, r.PostedDocCode,
        r.CreatedAt, r.CreatedBy, r.UpdatedAt, r.UpdatedBy, r.ApprovedAt, r.ApprovedBy, r.CancelledAt, r.CancelledBy, r.LogLuAt, r.LogLuBy,
        totalQty = r.TotalQty,
        lines = r.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name, productCodeRoot = l.ProductCodeRoot,
            invCodeInActual = l.ActualLocation, unitCode = l.UnitCode, qty = l.Qty,
            upCusReturn = l.UpCusReturn, upCusReturnDesc = l.UpCusReturnDesc, vatRateCode = l.VatRateCode, vat = l.VatRate,
            valCusReturn = l.ValCusReturn, valCusReturnDesc = l.ValCusReturnDesc, valVat = l.ValVat, valCusReturnAfterDesc = l.ValCusReturnAfterDesc,
            statusDtl = l.StatusDtl, remark = l.Remark, flagLot = l.FlagLot, flagSerial = l.FlagSerial,
            lotNo = l.LotNo, serialNo = l.SerialNo, l.LogLuAt, l.LogLuBy
        })
    };

    private static object MapProductFull(Product p) => new
    {
        p.Id, p.OrgId, productCode = p.Code, productCodeUser = p.ProductCodeUser, productLevelSys = p.ProductLevelSys,
        productType = p.ProductType, productGrpCode = p.ProductGrpCode ?? p.Category, category = p.Category,
        brandCode = p.BrandCode, brandName = p.BrandName,
        productName = p.Name, productNameEN = p.ProductNameEn, productBarCode = p.Barcode,
        productCodeNetwork = p.ProductCodeNetwork, productCodeBase = p.ProductCodeBase, productCodeRoot = p.ProductCodeRoot,
        unitCode = p.Uom, flagSerial = p.FlagSerial, flagLot = p.FlagLot, valConvert = p.ValConvert,
        vatRateCode = p.VatRateCode, vatRate = p.VatRate,
        flagSell = p.FlagSell, flagBuy = p.FlagBuy, flagFG = p.FlagFg, flagActive = p.FlagActive,
        upBuy = p.CostPrice, upSell = p.SalePrice, qtyMinSt = p.MinStock, qtyEffSt = p.QtyEffSt, qtyMaxSt = p.MaxStock,
        productStd = p.ProductStd, productExpiry = p.ProductExpiry, productQuyCach = p.ProductQuyCach,
        productOrigin = p.ProductOrigin, productMnfUrl = p.ProductMnfUrl,
        productIntro = p.ProductIntro, productUserGuide = p.ProductUserGuide, productDrawing = p.ProductDrawing,
        remark = p.Remark, gtin = p.Gtin, ssccType = p.SsccType,
        productImagePathList = p.ProductImagePathList, productFilePathList = p.ProductFilePathList,
        listOfPrdDynamicFieldValue = p.ListOfPrdDynamicFieldValue, listAttribute = p.ListAttribute,
        customField1 = p.CustomField1, customField2 = p.CustomField2, customField3 = p.CustomField3,
        customField4 = p.CustomField4, customField5 = p.CustomField5,
        codeGuid = p.CodeGuid, p.DTimeUsed, p.CreatedAt, p.CreatedBy, p.UpdatedAt, p.UpdatedBy, p.LogLuAt, p.LogLuBy
    };

    private static object MapCustomerFull(Customer c) => new
    {
        c.Id, c.OrgId, c.CustomerCodeSys, c.CustomerCode, c.CustomerName, customerNameEN = c.CustomerNameEn,
        c.CustomerType, c.CustomerTypeName, c.CustomerGrpCode, c.CustomerGrpName,
        c.CustomerSourceCode, c.CustomerSourceNameActual, c.CustomerGender, c.CustomerDateOfBirth,
        c.CustomerPhoneNo, c.CustomerMobilePhone, c.CustomerEmail, c.CustomerAddress,
        c.ProvinceCode, c.ProvinceName, c.DistrictCode, c.DistrictName, c.WardCode, c.WardName, c.AreaCode, c.AreaName,
        govIDType = c.GovIdType, govIDTypeName = c.GovIdTypeName, govIDCardNo = c.GovIdCardNo, govIDCardDate = c.GovIdCardDate, govIDCardPlace = c.GovIdCardPlace,
        c.TaxCode, mst = c.Mst, c.BankCode, c.BankName, c.BankAccountNo,
        c.RepresentName, c.RepresentPosition, c.UserCodeOwner,
        c.ContactName, c.ContactPhone, c.ContactEmail, c.Fax, c.Facebook,
        c.InvoiceCustomerName, c.InvoiceOrgName, c.InvoiceCustomerAddress, c.InvoiceEmailSend,
        c.FlagDealer, c.FlagSupplier, c.FlagShipper, c.FlagEndUser, c.FlagBank, c.FlagInsurrance, c.FlagActive,
        c.Remark, c.ListOfCustDynamicFieldValue, c.CodeGuid,
        c.DTimeUsed, c.CreatedAt, c.CreatedBy, c.UpdatedAt, c.UpdatedBy, c.LogLuAt, c.LogLuBy
    };

    private static InvCusReturn ToCusReturnEntity(InvCusReturnSaveReq r, int id) => new()
    {
        Id = id, Code = r.IfInvCusReturnNo ?? "", InvInType = r.InvInType ?? "CUSTOMERRETURN",
        WarehouseId = r.WarehouseId, CustomerCode = r.CustomerCode, CustomerCodeSys = r.CustomerCodeSys,
        CustomerName = r.CustomerName, OrderNoSys = r.OrderNoSys, OrderNo = r.OrderNo, OrderType = r.OrderType,
        InvoiceNo = r.InvoiceNo, RefNoSys = r.RefNoSys, RefNo = r.RefNo, RefType = r.RefType, Remark = r.Remark
    };

    private async Task<List<InvCusReturnLine>?> ToCusReturnLinesAsync(List<InvCusReturnLineReq>? lines)
    {
        if (lines == null) return null;
        var prods = (await wms.ProductsAsync()).ToDictionary(p => p.Id);
        return lines.Select(l =>
        {
            prods.TryGetValue(l.ProductId, out var p);
            return new InvCusReturnLine
            {
                ProductId = l.ProductId, Qty = l.Qty, UpCusReturn = l.UpCusReturn ?? p?.SalePrice ?? 0m,
                UpCusReturnDesc = l.UpCusReturnDesc, VatRateCode = l.VatRateCode, VatRate = l.Vat,
                ActualLocation = l.InvCodeInActual, UnitCode = l.UnitCode, Remark = l.Remark,
                LotNo = l.LotNo, SerialNo = l.SerialNo, FlagLot = l.FlagLot, FlagSerial = l.FlagSerial
            };
        }).ToList();
    }

    private static Product ToProductEntity(MstProductSaveReq r, int id) => new()
    {
        Id = id, Code = r.ProductCode ?? r.ProductCodeUser ?? "", ProductCodeUser = r.ProductCodeUser ?? r.ProductCode,
        ProductLevelSys = r.ProductLevelSys, ProductType = r.ProductType ?? "PRODUCT",
        ProductGrpCode = r.ProductGrpCode, Category = r.ProductGrpCode, BrandCode = r.BrandCode, BrandName = r.BrandName,
        Name = r.ProductName ?? "", ProductNameEn = r.ProductNameEN, Barcode = r.ProductBarCode,
        ProductCodeNetwork = r.ProductCodeNetwork, ProductCodeBase = r.ProductCodeBase, ProductCodeRoot = r.ProductCodeRoot,
        Uom = r.UnitCode ?? "cái", FlagSerial = r.FlagSerial, FlagLot = r.FlagLot, ValConvert = r.ValConvert ?? 1m,
        VatRateCode = r.VatRateCode, VatRate = r.VatRate,
        FlagSell = r.FlagSell ?? true, FlagBuy = r.FlagBuy ?? true, FlagFg = r.FlagFG, FlagActive = r.FlagActive ?? true,
        CostPrice = r.UpBuy, SalePrice = r.UpSell, MinStock = r.QtyMinSt, QtyEffSt = r.QtyEffSt, MaxStock = r.QtyMaxSt,
        ProductStd = r.ProductStd, ProductExpiry = r.ProductExpiry, ProductQuyCach = r.ProductQuyCach,
        ProductOrigin = r.ProductOrigin, ProductMnfUrl = r.ProductMnfUrl,
        ProductIntro = r.ProductIntro, ProductUserGuide = r.ProductUserGuide, ProductDrawing = r.ProductDrawing,
        Remark = r.Remark, Gtin = r.Gtin, SsccType = r.SsccType,
        ProductImagePathList = r.ProductImagePathList, ProductFilePathList = r.ProductFilePathList,
        ListOfPrdDynamicFieldValue = r.ListOfPrdDynamicFieldValue, ListAttribute = r.ListAttribute,
        CustomField1 = r.CustomField1, CustomField2 = r.CustomField2, CustomField3 = r.CustomField3,
        CustomField4 = r.CustomField4, CustomField5 = r.CustomField5
    };

    private static Customer ToCustomerEntity(MstCustomerSaveReq r, int id) => new()
    {
        Id = id, CustomerCodeSys = r.CustomerCodeSys ?? "", CustomerCode = r.CustomerCode ?? "",
        CustomerName = r.CustomerName ?? "", CustomerNameEn = r.CustomerNameEN,
        CustomerType = r.CustomerType, CustomerTypeName = r.CustomerTypeName,
        CustomerGrpCode = r.CustomerGrpCode, CustomerGrpName = r.CustomerGrpName,
        CustomerSourceCode = r.CustomerSourceCode, CustomerSourceNameActual = r.CustomerSourceNameActual,
        CustomerGender = r.CustomerGender, CustomerDateOfBirth = r.CustomerDateOfBirth,
        CustomerPhoneNo = r.CustomerPhoneNo, CustomerMobilePhone = r.CustomerMobilePhone,
        CustomerEmail = r.CustomerEmail, CustomerAddress = r.CustomerAddress,
        ProvinceCode = r.ProvinceCode, ProvinceName = r.ProvinceName,
        DistrictCode = r.DistrictCode, DistrictName = r.DistrictName,
        WardCode = r.WardCode, WardName = r.WardName, AreaCode = r.AreaCode, AreaName = r.AreaName,
        GovIdType = r.GovIDType, GovIdTypeName = r.GovIDTypeName, GovIdCardNo = r.GovIDCardNo,
        GovIdCardDate = r.GovIDCardDate, GovIdCardPlace = r.GovIDCardPlace,
        TaxCode = r.TaxCode, Mst = r.Mst, BankCode = r.BankCode, BankName = r.BankName, BankAccountNo = r.BankAccountNo,
        RepresentName = r.RepresentName, RepresentPosition = r.RepresentPosition, UserCodeOwner = r.UserCodeOwner,
        ContactName = r.ContactName, ContactPhone = r.ContactPhone, ContactEmail = r.ContactEmail,
        Fax = r.Fax, Facebook = r.Facebook,
        InvoiceCustomerName = r.InvoiceCustomerName, InvoiceOrgName = r.InvoiceOrgName,
        InvoiceCustomerAddress = r.InvoiceCustomerAddress, InvoiceEmailSend = r.InvoiceEmailSend,
        FlagDealer = r.FlagDealer, FlagSupplier = r.FlagSupplier, FlagShipper = r.FlagShipper,
        FlagEndUser = r.FlagEndUser, FlagBank = r.FlagBank, FlagInsurrance = r.FlagInsurrance,
        FlagActive = r.FlagActive ?? true, Remark = r.Remark, ListOfCustDynamicFieldValue = r.ListOfCustDynamicFieldValue
    };
}

// ── Wave 2 API Request DTOs ──

public class BatchStatusReq { public int[]? Ids { get; set; } public bool FlagActive { get; set; } }

public class InvCusReturnSaveReq
{
    public string? IfInvCusReturnNo { get; set; }
    public string? InvInType { get; set; }
    public int WarehouseId { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerName { get; set; }
    public string? OrderNoSys { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderType { get; set; }
    public string? InvoiceNo { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefNo { get; set; }
    public string? RefType { get; set; }
    public string? Remark { get; set; }
    public List<InvCusReturnLineReq>? Lines { get; set; }
}

public class InvCusReturnLineReq
{
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public decimal? UpCusReturn { get; set; }
    public decimal UpCusReturnDesc { get; set; }
    public string? VatRateCode { get; set; }
    public decimal Vat { get; set; }
    public string? InvCodeInActual { get; set; }
    public string? UnitCode { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? Remark { get; set; }
}

public class MstProductSaveReq
{
    public int Id { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? ProductLevelSys { get; set; }
    public string? ProductType { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? BrandCode { get; set; }
    public string? BrandName { get; set; }
    public string? ProductName { get; set; }
    public string? ProductNameEN { get; set; }
    public string? ProductBarCode { get; set; }
    public string? ProductCodeNetwork { get; set; }
    public string? ProductCodeBase { get; set; }
    public string? ProductCodeRoot { get; set; }
    public string? UnitCode { get; set; }
    public bool FlagSerial { get; set; }
    public bool FlagLot { get; set; }
    public decimal? ValConvert { get; set; }
    public string? VatRateCode { get; set; }
    public decimal VatRate { get; set; }
    public bool? FlagSell { get; set; }
    public bool? FlagBuy { get; set; }
    public bool FlagFG { get; set; }
    public bool? FlagActive { get; set; }
    public decimal UpBuy { get; set; }
    public decimal UpSell { get; set; }
    public int QtyMinSt { get; set; }
    public int QtyEffSt { get; set; }
    public int QtyMaxSt { get; set; }
    public string? ProductStd { get; set; }
    public string? ProductExpiry { get; set; }
    public string? ProductQuyCach { get; set; }
    public string? ProductOrigin { get; set; }
    public string? ProductMnfUrl { get; set; }
    public string? ProductIntro { get; set; }
    public string? ProductUserGuide { get; set; }
    public string? ProductDrawing { get; set; }
    public string? Remark { get; set; }
    public string? Gtin { get; set; }
    public string? SsccType { get; set; }
    public string? ProductImagePathList { get; set; }
    public string? ProductFilePathList { get; set; }
    public string? ListOfPrdDynamicFieldValue { get; set; }
    public string? ListAttribute { get; set; }
    public string? CustomField1 { get; set; }
    public string? CustomField2 { get; set; }
    public string? CustomField3 { get; set; }
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
}

public class MstCustomerSaveReq
{
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerNameEN { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerTypeName { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerGrpName { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? CustomerSourceNameActual { get; set; }
    public string? CustomerGender { get; set; }
    public string? CustomerDateOfBirth { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? WardCode { get; set; }
    public string? WardName { get; set; }
    public string? AreaCode { get; set; }
    public string? AreaName { get; set; }
    public string? GovIDType { get; set; }
    public string? GovIDTypeName { get; set; }
    public string? GovIDCardNo { get; set; }
    public string? GovIDCardDate { get; set; }
    public string? GovIDCardPlace { get; set; }
    public string? TaxCode { get; set; }
    public string? Mst { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? UserCodeOwner { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Fax { get; set; }
    public string? Facebook { get; set; }
    public string? InvoiceCustomerName { get; set; }
    public string? InvoiceOrgName { get; set; }
    public string? InvoiceCustomerAddress { get; set; }
    public string? InvoiceEmailSend { get; set; }
    public bool FlagDealer { get; set; }
    public bool FlagSupplier { get; set; }
    public bool FlagShipper { get; set; }
    public bool FlagEndUser { get; set; }
    public bool FlagBank { get; set; }
    public bool FlagInsurrance { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? ListOfCustDynamicFieldValue { get; set; }
}
