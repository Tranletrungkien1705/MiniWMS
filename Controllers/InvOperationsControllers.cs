using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// MVC 1 & 2: NHẬP KHO — Info_InvF_InventoryIn + Load_Table_InvF_InventoryInDtl
// ═══════════════════════════════════════════════════════════════════════

public class InvInController(IInvOperationsService inv, IWmsService wms, IWave5Service w5, IWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 1 Wave 5: Danh sách &amp; bộ lọc phiếu nhập kho (port 1:1 BindDataInvF_InventoryIn.cshtml — InvF_InventoryIn).</summary>
    public async Task<IActionResult> Index([FromQuery] InvInSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w5.SearchInvInPagedAsync(filter));
    }

    /// <summary>Màn 1: Thông tin phiếu nhập kho (port 1:1 Info_InvF_InventoryIn.cshtml — InvF_InventoryIn).</summary>
    public async Task<IActionResult> Info(int? id)
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        StockDoc doc;
        if (id.HasValue && id.Value > 0)
        {
            doc = await inv.GetInvInAsync(id.Value) ?? new StockDoc { Type = DocType.In };
        }
        else
        {
            var list = await inv.ListInvInAsync(null, null, null);
            doc = list.FirstOrDefault() is { } first
                ? (await inv.GetInvInAsync(first.Id) ?? new StockDoc { Type = DocType.In })
                : new StockDoc { Type = DocType.In, InvType = "NHAP_MUA" };
        }
        ViewBag.AllDocs = await inv.ListInvInAsync(null, null, null);
        return View(doc);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.AllDocs = await inv.ListInvInAsync(null, null, null);
        return View("Info", new StockDoc { Type = DocType.In, InvType = "NHAP_MUA", Date = DateTime.Now });
    }

    /// <summary>Màn 2: Bảng chi tiết hàng hóa nhập kho (port 1:1 Load_Table_InvF_InventoryInDtl.cshtml — InvF_InventoryInDtl).</summary>
    public async Task<IActionResult> Details(int? id, string? pq)
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await inv.SearchProductsAsync(pq);
        ViewBag.PQ = pq;
        ViewBag.AllDocs = await inv.ListInvInAsync(null, null, null);
        StockDoc? doc = id.HasValue && id.Value > 0
            ? await inv.GetInvInAsync(id.Value)
            : (await inv.ListInvInAsync(null, null, null)).FirstOrDefault() is { } first
                ? await inv.GetInvInAsync(first.Id)
                : null;
        if (doc == null)
        {
            TempData["Error"] = "Chưa có phiếu nhập kho nào. Hãy tạo phiếu mới trước.";
            return RedirectToAction(nameof(Create));
        }
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInfo(StockDoc input)
    {
        try
        {
            var saved = await inv.SaveInvInAsync(input, null, Actor());
            TempData["Success"] = $"Đã lưu phiếu nhập {saved.Code}.";
            return RedirectToAction(nameof(Info), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return input.Id > 0 ? RedirectToAction(nameof(Info), new { id = input.Id }) : RedirectToAction(nameof(Create));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInvoice(int id, string? invoiceNo, DateTime? invoiceDate, string? invoiceSign, string? businessGroupCode)
    {
        var r = await inv.UpdateInvInInvoiceAsync(id, invoiceNo, invoiceDate, invoiceSign, businessGroupCode, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Info), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLine(int docId, int productId, int quantity, decimal unitPrice, decimal vatRate,
        string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await inv.AddInvInLineAsync(docId, new StockDocLine
        {
            ProductId = productId, Quantity = quantity, UnitPrice = unitPrice, VatRate = vatRate,
            ActualLocation = actualLocation, UnitCode = unitCode, LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLine(int docId, int lineId, int quantity, decimal unitPrice, decimal unitPriceDesc, decimal vatRate,
        string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await inv.UpdateInvInLineAsync(docId, lineId, new StockDocLine
        {
            Quantity = quantity, UnitPrice = unitPrice, UnitPriceDesc = unitPriceDesc, VatRate = vatRate,
            ActualLocation = actualLocation, UnitCode = unitCode, LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLine(int docId, int lineId)
    {
        var r = await inv.DeleteInvInLineAsync(docId, lineId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo)
    {
        var r = await inv.ApproveInvInAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo switch
        {
            "Index" => RedirectToAction(nameof(Index)),
            "Details" => RedirectToAction(nameof(Details), new { id }),
            _ => RedirectToAction(nameof(Info), new { id })
        };
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo)
    {
        var r = await inv.CancelInvInAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo switch
        {
            "Index" => RedirectToAction(nameof(Index)),
            "Details" => RedirectToAction(nameof(Details), new { id }),
            _ => RedirectToAction(nameof(Info), new { id })
        };
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await w5.DeleteInvInAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdBusinessGroupCode(int[]? ids, string businessGroupCode)
    {
        var r = await w5.UpdInvInBusinessGroupCodeAsync(ids ?? [], businessGroupCode, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Màn 2 Wave 5: Mã QR xác thực nhập kho (port 1:1 Load_Table_InvF_InventoryInQR.cshtml — InvF_InventoryInQR).</summary>
    public async Task<IActionResult> QrCode(int? id)
    {
        var allDocs = await inv.ListInvInAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        ViewBag.Products = await wms.ProductsAsync();
        var doc = id.HasValue && id.Value > 0
            ? await inv.GetInvInAsync(id.Value)
            : (allDocs.FirstOrDefault(d => d.Status == DocStatus.Draft) ?? allDocs.FirstOrDefault()) is { } f ? await inv.GetInvInAsync(f.Id) : null;
        doc ??= new StockDoc { Type = DocType.In };
        ViewBag.Qrs = doc.Id > 0 ? await w5.ListInvInQrAsync(doc.Id) : new List<InvInQr>();
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQrCode(int docId, int productId, string qrCode, string? networkId,
        string? boxNo, string? canNo, string? productLotNo, string? shiftInCode, string? userKcs)
    {
        try
        {
            var saved = await w5.AddInvInQrAsync(docId, new InvInQrInput
            {
                ProductId = productId, QrCode = qrCode, NetworkId = networkId,
                BoxNo = boxNo, CanNo = canNo, ProductLotNo = productLotNo, ShiftInCode = shiftInCode, UserKcs = userKcs
            }, Actor());
            TempData["Success"] = $"Đã thêm mã QR '{saved.QrCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(QrCode), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQrCode(int docId, int qrId)
    {
        var r = await w5.DeleteInvInQrAsync(docId, qrId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(QrCode), new { id = docId });
    }

    /// <summary>Màn 3 Wave 5: Danh sách Lô nhập kho (port 1:1 Lo.cshtml — InvF_InventoryInInstLot).</summary>
    public async Task<IActionResult> Lo(int? id)
    {
        var allDocs = await inv.ListInvInAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        var doc = id.HasValue && id.Value > 0
            ? await inv.GetInvInAsync(id.Value)
            : (allDocs.FirstOrDefault(d => d.Status == DocStatus.Draft) ?? allDocs.FirstOrDefault()) is { } f ? await inv.GetInvInAsync(f.Id) : null;
        doc ??= new StockDoc { Type = DocType.In };
        ViewBag.Lots = doc.Id > 0 ? await w5.ListInvInLotsAsync(doc.Id) : new List<InvInLot>();
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLots(int docId, int productId, string[]? productLotNo, decimal[]? qty,
        string[]? invCodeInActual, DateTime?[]? productionDate, DateTime?[]? expiredDate, string[]? remark)
    {
        try
        {
            var list = new List<InvInLotInput>();
            for (int i = 0; i < (productLotNo?.Length ?? 0); i++)
            {
                if (!string.IsNullOrWhiteSpace(productLotNo![i]))
                {
                    list.Add(new InvInLotInput
                    {
                        ProductId = productId,
                        ProductLotNo = productLotNo[i],
                        Qty = qty != null && i < qty.Length ? qty[i] : 0m,
                        InvCodeInActual = invCodeInActual != null && i < invCodeInActual.Length ? invCodeInActual[i] : null,
                        ProductionDate = productionDate != null && i < productionDate.Length ? productionDate[i] : null,
                        ExpiredDate = expiredDate != null && i < expiredDate.Length ? expiredDate[i] : null,
                        Remark = remark != null && i < remark.Length ? remark[i] : null
                    });
                }
            }
            var saved = await w5.SaveInvInLotsAsync(docId, productId, list, Actor());
            TempData["Success"] = $"Đã lưu {saved.Count} dòng Lô nhập kho.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Lo), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLot(int docId, int lotId)
    {
        var r = await w5.DeleteInvInLotAsync(docId, lotId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Lo), new { id = docId });
    }

    /// <summary>Màn 4 Wave 5: Danh sách Serial nhập kho (port 1:1 Serial.cshtml — InvF_InventoryInInstSerial).</summary>
    public async Task<IActionResult> Serial(int? id)
    {
        var allDocs = await inv.ListInvInAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        var doc = id.HasValue && id.Value > 0
            ? await inv.GetInvInAsync(id.Value)
            : (allDocs.FirstOrDefault(d => d.Status == DocStatus.Draft) ?? allDocs.FirstOrDefault()) is { } f ? await inv.GetInvInAsync(f.Id) : null;
        doc ??= new StockDoc { Type = DocType.In };
        ViewBag.Serials = doc.Id > 0 ? await w5.ListInvInSerialsAsync(doc.Id) : new List<InvInSerial>();
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSerials(int docId, int productId, string[]? serialNo, string[]? invCodeInActual)
    {
        try
        {
            var list = new List<InvInSerialInput>();
            for (int i = 0; i < (serialNo?.Length ?? 0); i++)
            {
                if (!string.IsNullOrWhiteSpace(serialNo![i]))
                {
                    list.Add(new InvInSerialInput
                    {
                        ProductId = productId,
                        SerialNo = serialNo[i],
                        InvCodeInActual = invCodeInActual != null && i < invCodeInActual.Length ? invCodeInActual[i] : null
                    });
                }
            }
            var saved = await w5.SaveInvInSerialsAsync(docId, productId, list, Actor());
            TempData["Success"] = $"Đã lưu {saved.Count} Serial nhập kho.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Serial), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSerial(int docId, int serialId)
    {
        var r = await w5.DeleteInvInSerialAsync(docId, serialId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Serial), new { id = docId });
    }

    /// <summary>Màn 2 Wave 6: Thông tin xác thực hàng hóa nhập kho (port 1:1 AuthenticationInformation.cshtml — InvF_InventoryInQR).</summary>
    public async Task<IActionResult> AuthenticationInformation(int? id)
    {
        var allDocs = await inv.ListInvInAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        var targetId = id.HasValue && id.Value > 0 ? id.Value : (allDocs.FirstOrDefault()?.Id ?? 0);
        var doc = targetId > 0 ? (await inv.GetInvInAsync(targetId) ?? new StockDoc { Type = DocType.In }) : new StockDoc { Type = DocType.In };
        ViewBag.Products = doc.Lines.Select(l => l.Product).Where(p => p != null).DistinctBy(p => p!.Id).Cast<Product>().ToList();
        if (((List<Product>)ViewBag.Products).Count == 0) ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Qrs = doc.Id > 0 ? await w5.ListInvInQrAsync(doc.Id) : new List<InvInQr>();
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAuthQr(int docId, int productId, string rawScanText,
        string? boxNo, string? canNo, string? productLotNo, string? shiftInCode, string? userKcs)
    {
        try
        {
            var added = await w6.ParseAndAddQrAsync(docId, productId, rawScanText, boxNo, canNo, productLotNo, shiftInCode, userKcs, Actor());
            TempData["Success"] = $"Đã thêm {added.Count} mã xác thực QR.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(AuthenticationInformation), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAuthQr(int docId, int qrId)
    {
        var r = await w5.DeleteInvInQrAsync(docId, qrId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(AuthenticationInformation), new { id = docId });
    }

    /// <summary>Màn 10 Wave 7: Popup cập nhật CN phiếu nhập kho (port 1:1 ShowPopupInvF_InventoryIn_UpdBusinessGroupCode.cshtml — InvF_InventoryIn).</summary>
    [HttpGet]
    [Route("InvIn/ShowPopupInvF_InventoryIn_UpdBusinessGroupCode")]
    [Route("InvF_InventoryIn/ShowPopupInvF_InventoryIn_UpdBusinessGroupCode")]
    public async Task<IActionResult> ShowPopupInvF_InventoryIn_UpdBusinessGroupCode([FromServices] IWave7Service w7, [FromQuery] int[]? ids)
    {
        ViewBag.BusinessGroups = await w7.ListBusinessGroupsAsync("DV");
        var docs = await w7.ListDocsForBusinessGroupPopupAsync(DocType.In, ids);
        return View("ShowPopupInvF_InventoryIn_UpdBusinessGroupCode", docs);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvIn/InvF_InventoryIn_UpdMultiBusinessGroupCode")]
    [Route("InvF_InventoryIn/InvF_InventoryIn_UpdMultiBusinessGroupCode")]
    public async Task<IActionResult> InvF_InventoryIn_UpdMultiBusinessGroupCode([FromServices] IWave7Service w7,
        int[]? docId, string[]? businessGroupCode)
    {
        var items = new List<UpdBusinessGroupItemInput>();
        for (int i = 0; i < (docId?.Length ?? 0); i++)
        {
            items.Add(new UpdBusinessGroupItemInput
            {
                DocId = docId![i],
                BusinessGroupCode = businessGroupCode != null && i < businessGroupCode.Length ? businessGroupCode[i] : null
            });
        }
        var r = await w7.UpdMultiBusinessGroupAsync(DocType.In, items, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ShowPopupInvF_InventoryIn_UpdBusinessGroupCode), new { ids = docId });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// MVC 3: XUẤT KHO — Load_Table_InvF_InventoryOutDtl
// ═══════════════════════════════════════════════════════════════════════

public class InvOutController(IInvOperationsService inv, IWmsService wms, IWave3Service w3, IWave2Service w2, IWave5Service w5, IWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 5 Wave 5: Danh sách &amp; bộ lọc phiếu xuất kho (port 1:1 BindDataInFInventoryOut.cshtml — InvF_InventoryOut).</summary>
    public async Task<IActionResult> Index([FromQuery] InvOutSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w5.SearchInvOutPagedAsync(filter));
    }

    /// <summary>Màn 3: Bảng chi tiết hàng hóa xuất kho (port 1:1 Load_Table_InvF_InventoryOutDtl.cshtml — InvF_InventoryOutDtl).</summary>
    public async Task<IActionResult> Details(int? id, string? pq)
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await inv.SearchProductsAsync(pq);
        ViewBag.PQ = pq;
        ViewBag.AllDocs = await inv.ListInvOutAsync(null, null, null);
        StockDoc doc;
        if (id.HasValue && id.Value > 0)
            doc = await inv.GetInvOutAsync(id.Value) ?? new StockDoc { Type = DocType.Out, InvType = "XUAT_BAN" };
        else if ((await inv.ListInvOutAsync(null, null, null)).FirstOrDefault() is { } first)
            doc = await inv.GetInvOutAsync(first.Id) ?? new StockDoc { Type = DocType.Out, InvType = "XUAT_BAN" };
        else
            doc = new StockDoc { Type = DocType.Out, InvType = "XUAT_BAN" };

        ViewBag.StockMap = doc.FromWarehouseId.HasValue
            ? await inv.StockMapByWarehouseAsync(doc.FromWarehouseId.Value)
            : new Dictionary<int, int>();
        return View(doc);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.AllDocs = await inv.ListInvOutAsync(null, null, null);
        ViewBag.StockMap = new Dictionary<int, int>();
        return View("Details", new StockDoc { Type = DocType.Out, InvType = "XUAT_BAN", Date = DateTime.Now });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(StockDoc input)
    {
        try
        {
            var saved = await inv.SaveInvOutAsync(input, null, Actor());
            TempData["Success"] = $"Đã lưu phiếu xuất {saved.Code}.";
            return RedirectToAction(nameof(Details), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return input.Id > 0 ? RedirectToAction(nameof(Details), new { id = input.Id }) : RedirectToAction(nameof(Create));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLine(int docId, int productId, int quantity, decimal unitPrice, decimal unitPriceDesc,
        decimal upInv, decimal vatRate, string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await inv.AddInvOutLineAsync(docId, new StockDocLine
        {
            ProductId = productId, Quantity = quantity, UnitPrice = unitPrice, UnitPriceDesc = unitPriceDesc, UpInv = upInv,
            VatRate = vatRate, ActualLocation = actualLocation, UnitCode = unitCode, LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLine(int docId, int lineId, int quantity, decimal unitPrice, decimal unitPriceDesc,
        decimal upInv, decimal vatRate, string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await inv.UpdateInvOutLineAsync(docId, lineId, new StockDocLine
        {
            Quantity = quantity, UnitPrice = unitPrice, UnitPriceDesc = unitPriceDesc, UpInv = upInv,
            VatRate = vatRate, ActualLocation = actualLocation, UnitCode = unitCode, LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInvoice(int id, string? invoiceNo, DateTime? invoiceDate, string? invoiceSign, string? businessGroupCode)
    {
        var r = await inv.UpdateInvOutInvoiceAsync(id, invoiceNo, invoiceDate, invoiceSign, businessGroupCode, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLine(int docId, int lineId)
    {
        var r = await inv.DeleteInvOutLineAsync(docId, lineId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo)
    {
        var r = await inv.ApproveInvOutAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo)
    {
        var r = await inv.CancelInvOutAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await w5.DeleteInvOutAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdBusinessGroupCode(int[]? ids, string businessGroupCode)
    {
        var r = await w5.UpdInvOutBusinessGroupCodeAsync(ids ?? [], businessGroupCode, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Màn 6 Wave 5: Cập nhật hồ sơ &amp; tệp đính kèm xuất kho (port 1:1 ShowPopupProFile.cshtml — InvF_InventoryOutAttachFile).</summary>
    public async Task<IActionResult> Profile(int? id)
    {
        var allDocs = await inv.ListInvOutAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        var targetId = id.HasValue && id.Value > 0 ? id.Value : (allDocs.FirstOrDefault()?.Id ?? 0);
        var model = targetId > 0 ? (await w5.GetInvOutProfileAsync(targetId) ?? new InvOutProfileView()) : new InvOutProfileView();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(int docId, string? profileStatus, string? remark, List<InvOutAttachFileInput>? files)
    {
        try
        {
            var validFiles = (files ?? []).Where(f => !string.IsNullOrWhiteSpace(f.AttachFileName)).ToList();
            var saved = await w5.SaveInvOutProfileAsync(docId, profileStatus, remark, validFiles, Actor());
            TempData["Success"] = $"Đã cập nhật hồ sơ phiếu xuất {saved.Doc.Code} ({saved.Files.Count} tệp).";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(Profile), new { id = docId });
    }

    /// <summary>Màn 7 Wave 5: Phân bổ tồn kho theo vị trí xuất (port 1:1 ShowTonKho.cshtml — InvF_InventoryOutDtl).</summary>
    public async Task<IActionResult> TonKho(int? id, int? productId)
    {
        var allDocs = await inv.ListInvOutAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        ViewBag.Products = await wms.ProductsAsync();
        var targetId = id.HasValue && id.Value > 0
            ? id.Value
            : (allDocs.FirstOrDefault(d => d.Status == DocStatus.Draft)?.Id ?? allDocs.FirstOrDefault()?.Id ?? 0);
        var model = targetId > 0 ? await w5.GetInvOutTonKhoAsync(targetId, productId) : null;
        model ??= new InvOutTonKhoView(new StockDoc { Type = DocType.Out }, null, []);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AllocateTonKho(int docId, int productId, string[]? invCode, decimal[]? qtyOut)
    {
        var allocs = new List<InvOutTonKhoAllocInput>();
        for (int i = 0; i < (invCode?.Length ?? 0); i++)
        {
            var q = qtyOut != null && i < qtyOut.Length ? qtyOut[i] : 0m;
            if (!string.IsNullOrWhiteSpace(invCode![i]) && q > 0)
                allocs.Add(new InvOutTonKhoAllocInput { InvCode = invCode[i], QtyOut = q });
        }
        var r = await w5.AllocateInvOutTonKhoAsync(docId, productId, allocs, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(TonKho), new { id = docId, productId });
    }

    // ── Wave 3 Màn 1: Lst_Product (Chọn & tra cứu hàng hóa xuất kho) ──

    /// <summary>Màn 1 Wave 3: Tra cứu &amp; chọn hàng hóa xuất kho (port 1:1 Lst_Product.cshtml — Mst_Product / InvF_InventoryOutDtl).</summary>
    public async Task<IActionResult> Lst_Product(int? docId, [FromQuery] ProductOutFilter filter)
    {
        var allProds = await wms.ProductsAsync();
        var draftDocs = await inv.ListInvOutAsync(null, DocStatus.Draft, null);
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Groups = allProds.Select(p => p.ProductGrpCode ?? p.Category).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        ViewBag.DraftDocs = draftDocs;
        ViewBag.DocId = docId ?? draftDocs.FirstOrDefault()?.Id;
        return View(await w3.SearchProductsForOutAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAddToOut(int docId, int productId, int qty, decimal? unitPrice, string? actualLocation, string? lotNo, string? serialNo)
    {
        var r = await w3.QuickAddProductToInvOutAsync(docId, productId, qty, unitPrice, actualLocation, lotNo, serialNo, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    // ── Wave 3 Màn 4: GetProductSearchOrder (Tìm kiếm hàng hóa từ Đơn hàng / RefNo) ──

    /// <summary>Màn 4 Wave 3: Tìm kiếm hàng hóa theo đơn hàng/RefNo (port 1:1 GetProductSearchOrder.cshtml — Rpt_OrderSummary_TotalProductForInv).</summary>
    public async Task<IActionResult> GetProductSearchOrder(int? docId, [FromQuery] OrderProductSearchFilter filter)
    {
        var orders = await w3.ListSalesOrdersAsync();
        var draftDocs = await inv.ListInvOutAsync(null, DocStatus.Draft, null);
        ViewBag.Filter = filter;
        ViewBag.Orders = orders;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.DraftDocs = draftDocs;
        ViewBag.DocId = docId ?? draftDocs.FirstOrDefault()?.Id;
        return View(await w3.SearchOrderProductsAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddOrderProducts(int docId, string refNo, string refType, int[] productId, decimal[] qty, string[]? rowOrderNo, string[]? rowOrderType)
    {
        var picks = new List<OrderLinePickReq>();
        for (int i = 0; i < (productId?.Length ?? 0); i++)
        {
            var q = qty != null && i < qty.Length ? qty[i] : 0m;
            if (productId![i] > 0 && q > 0)
            {
                picks.Add(new OrderLinePickReq
                {
                    ProductId = productId[i],
                    Qty = q,
                    OrderNo = rowOrderNo != null && i < rowOrderNo.Length ? rowOrderNo[i] : refNo,
                    OrderType = rowOrderType != null && i < rowOrderType.Length ? rowOrderType[i] : refType
                });
            }
        }
        var r = await w3.AddOrderProductsToInvOutAsync(docId, refNo, refType, picks, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = docId });
    }

    // ── Wave 3 Màn 6: ExportCross (Phiếu xuất chéo — tách/đổi KH từ phiếu xuất gốc) ──

    /// <summary>Màn 6 Wave 3: Phiếu xuất chéo (port 1:1 ExportCross.cshtml — InvF_InventoryOut).</summary>
    public async Task<IActionResult> ExportCross(int? id, [FromQuery] ExportCrossFilter filter)
    {
        var list = await w3.ListExportCrossAsync(filter);
        ViewBag.Filter = filter;
        ViewBag.List = list;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.RootCandidates = await w3.ListExportCrossRootCandidatesAsync();
        ViewBag.Customers = (await w2.SearchCustomersAsync(new CustomerFilter { FlagActive = true, PageSize = 200 })).Items;
        StockDoc doc = id.HasValue && id.Value > 0
            ? (await w3.GetExportCrossAsync(id.Value) ?? new StockDoc { Type = DocType.Out, InvType = "XUATCHEO", Date = DateTime.Now })
            : (id == 0 ? new StockDoc { Type = DocType.Out, InvType = "XUATCHEO", Date = DateTime.Now }
                       : (list.FirstOrDefault() is { } first ? await w3.GetExportCrossAsync(first.Id) ?? new StockDoc { Type = DocType.Out, InvType = "XUATCHEO", Date = DateTime.Now }
                                                             : new StockDoc { Type = DocType.Out, InvType = "XUATCHEO", Date = DateTime.Now }));
        return View(doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExportCross(StockDoc input, int[]? productId, int[]? qty, bool saveAndAppr = false)
    {
        try
        {
            var lines = new List<StockDocLine>();
            if (productId != null && qty != null)
            {
                for (int i = 0; i < productId.Length; i++)
                {
                    var q = i < qty.Length ? qty[i] : 0;
                    if (productId[i] > 0 && q > 0)
                        lines.Add(new StockDocLine { ProductId = productId[i], Quantity = q });
                }
            }
            var saved = saveAndAppr
                ? await w3.SaveAndApprExportCrossAsync(input, lines, Actor())
                : await w3.SaveExportCrossAsync(input, lines.Count > 0 ? lines : null, Actor());
            TempData["Success"] = saveAndAppr
                ? $"Đã lưu & duyệt xuất chéo {saved.Code} thành công."
                : $"Đã lưu nháp phiếu xuất chéo {saved.Code}.";
            return RedirectToAction(nameof(ExportCross), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(ExportCross), new { id = input.Id > 0 ? input.Id : 0 });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveExportCross(int id)
    {
        var r = await w3.ApproveExportCrossAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ExportCross), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelExportCross(int id)
    {
        var r = await w3.CancelExportCrossAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ExportCross), new { id });
    }

    /// <summary>Màn 3 Wave 6: Danh sách đơn hàng SO (port 1:1 BindData_Ord_OrderSO.cshtml — Ord_OrderSO).</summary>
    public async Task<IActionResult> BindData_Ord_OrderSO([FromQuery] OrdOrderSoSearchFilter filter, int? docId)
    {
        ViewBag.Filter = filter;
        ViewBag.DocId = docId;
        ViewBag.DraftDocs = (await inv.ListInvOutAsync(null, DocStatus.Draft, null)).ToList();
        return View(await w6.SearchOrdOrderSoPagedAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkOrderSo(int docId, string orderNo)
    {
        var r = await w6.LinkOrderSoToInvOutAsync(docId, orderNo, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(BindData_Ord_OrderSO), new { docId });
    }

    /// <summary>Màn 4 Wave 6: Danh sách lệnh sửa chữa RO (port 1:1 BindData_Ser_RO.cshtml — Ser_RO).</summary>
    public async Task<IActionResult> BindData_Ser_RO([FromQuery] SerRoSearchFilter filter, int? docId)
    {
        ViewBag.Filter = filter;
        ViewBag.DocId = docId;
        ViewBag.DraftDocs = (await inv.ListInvOutAsync(null, DocStatus.Draft, null)).ToList();
        return View(await w6.SearchSerRoPagedAsync(filter));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkSerRo(int docId, string roNo)
    {
        var r = await w6.LinkSerRoToInvOutAsync(docId, roNo, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(BindData_Ser_RO), new { docId });
    }

    /// <summary>Màn 12 Wave 6: Thành phần Combo phiếu xuất kho (port 1:1 ComboAppr.cshtml — InvF_InventoryOutDtl).</summary>
    public async Task<IActionResult> ComboAppr(int? id, string? productCode)
    {
        var allDocs = await inv.ListInvOutAsync(null, null, null);
        ViewBag.AllDocs = allDocs;
        var targetId = id.HasValue && id.Value > 0 ? id.Value
            : (allDocs.FirstOrDefault(d => d.Code.Contains("CB", StringComparison.OrdinalIgnoreCase))?.Id ?? allDocs.FirstOrDefault()?.Id ?? 0);
        var (doc, rows) = targetId > 0 ? await w6.GetInvOutComboApprAsync(targetId, productCode) : (null, new List<InvOutComboApprRow>());
        ViewBag.Doc = doc ?? new StockDoc { Type = DocType.Out };
        ViewBag.ProductCode = productCode;
        return View(rows);
    }

    /// <summary>Bộ popup chọn Đơn hàng SO / Lệnh RO / Vật tư theo đơn (port 1:1 Modal.cshtml — InvF_InventoryOut).</summary>
    public async Task<IActionResult> Modal([FromServices] IInvOutModalService modalSvc, string? orderNo)
    {
        ViewBag.Orders = (await w6.SearchOrdOrderSoPagedAsync(new OrdOrderSoSearchFilter { PageSize = 20 })).Items;
        ViewBag.Ros = (await w6.SearchSerRoPagedAsync(new SerRoSearchFilter { PageSize = 20 })).Items;
        ViewBag.OrderNo = orderNo;
        var lines = string.IsNullOrWhiteSpace(orderNo) ? [] : await modalSvc.GetProductsByOrderAsync(orderNo, null);
        return View(lines);
    }

    /// <summary>Màn 11 Wave 7: Popup cập nhật CN phiếu xuất kho (port 1:1 ShowPopupInvF_InventoryOut_UpdBusinessGroupCode.cshtml — InvF_InventoryOut).</summary>
    [HttpGet]
    [Route("InvOut/ShowPopupInvF_InventoryOut_UpdBusinessGroupCode")]
    [Route("InvF_InventoryOut/ShowPopupInvF_InventoryOut_UpdBusinessGroupCode")]
    public async Task<IActionResult> ShowPopupInvF_InventoryOut_UpdBusinessGroupCode([FromServices] IWave7Service w7, [FromQuery] int[]? ids)
    {
        ViewBag.BusinessGroups = await w7.ListBusinessGroupsAsync("DV");
        var docs = await w7.ListDocsForBusinessGroupPopupAsync(DocType.Out, ids);
        return View("ShowPopupInvF_InventoryOut_UpdBusinessGroupCode", docs);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvOut/InvF_InventoryOut_UpdMultiBusinessGroupCode")]
    [Route("InvF_InventoryOut/InvF_InventoryOut_UpdMultiBusinessGroupCode")]
    public async Task<IActionResult> InvF_InventoryOut_UpdMultiBusinessGroupCode([FromServices] IWave7Service w7,
        int[]? docId, string[]? businessGroupCode)
    {
        var items = new List<UpdBusinessGroupItemInput>();
        for (int i = 0; i < (docId?.Length ?? 0); i++)
        {
            items.Add(new UpdBusinessGroupItemInput
            {
                DocId = docId![i],
                BusinessGroupCode = businessGroupCode != null && i < businessGroupCode.Length ? businessGroupCode[i] : null
            });
        }
        var r = await w7.UpdMultiBusinessGroupAsync(DocType.Out, items, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(ShowPopupInvF_InventoryOut_UpdBusinessGroupCode), new { ids = docId });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// MVC 4: XUẤT TRẢ NCC — Load_Table_InvF_InventoryReturnSup
// ═══════════════════════════════════════════════════════════════════════

public class InvReturnSupController(IInvOperationsService inv, IWmsService wms, IWave4Service w4, IWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 6 Wave 4: Danh sách phiếu xuất trả NCC (port 1:1 BindDataInvFInventoryReturnSup.cshtml — InvF_InventoryReturnSup).</summary>
    public async Task<IActionResult> Index([FromQuery] ReturnSupSearchFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View(await w4.SearchReturnSupsPagedAsync(filter));
    }

    /// <summary>Màn 4: Bảng chi tiết phiếu xuất trả NCC (port 1:1 Load_Table_InvF_InventoryReturnSup.cshtml — InvF_InventoryReturnSupDtl).</summary>
    public async Task<IActionResult> Details(int? id, string? pq)
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await inv.SearchProductsAsync(pq);
        ViewBag.PQ = pq;
        ViewBag.AllDocs = await inv.ListReturnSupAsync(null, null, null);
        ViewBag.ApprovedInvIns = await inv.ListInvInAsync(null, DocStatus.Posted, null);
        InvReturnSup doc;
        if (id.HasValue && id.Value > 0)
            doc = await inv.GetReturnSupAsync(id.Value) ?? new InvReturnSup();
        else if ((await inv.ListReturnSupAsync(null, null, null)).FirstOrDefault() is { } first)
            doc = await inv.GetReturnSupAsync(first.Id) ?? new InvReturnSup();
        else
            doc = new InvReturnSup();

        ViewBag.StockMap = doc.WarehouseId > 0
            ? await inv.StockMapByWarehouseAsync(doc.WarehouseId)
            : new Dictionary<int, int>();
        return View(doc);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.AllDocs = await inv.ListReturnSupAsync(null, null, null);
        ViewBag.ApprovedInvIns = await inv.ListInvInAsync(null, DocStatus.Posted, null);
        ViewBag.StockMap = new Dictionary<int, int>();
        return View("Details", new InvReturnSup());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(InvReturnSup input)
    {
        try
        {
            var saved = await inv.SaveReturnSupAsync(input, null, Actor());
            TempData["Success"] = $"Đã lưu phiếu xuất trả NCC {saved.Code}.";
            return RedirectToAction(nameof(Details), new { id = saved.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return input.Id > 0 ? RedirectToAction(nameof(Details), new { id = input.Id }) : RedirectToAction(nameof(Create));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLine(int returnSupId, int productId, decimal qty, decimal upIn, decimal upReturnSup,
        decimal upInv, string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await inv.AddReturnSupLineAsync(returnSupId, new InvReturnSupLine
        {
            ProductId = productId, Qty = qty, UpIn = upIn, UpReturnSup = upReturnSup, UpInv = upInv,
            ActualLocation = actualLocation, UnitCode = unitCode, LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = returnSupId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLine(int returnSupId, int lineId, decimal qty, decimal upIn, decimal upReturnSup,
        decimal upInv, string? actualLocation, string? unitCode, string? lotNo, string? serialNo, string? remark)
    {
        var r = await inv.UpdateReturnSupLineAsync(returnSupId, lineId, new InvReturnSupLine
        {
            Qty = qty, UpIn = upIn, UpReturnSup = upReturnSup, UpInv = upInv,
            ActualLocation = actualLocation, UnitCode = unitCode, LotNo = lotNo, SerialNo = serialNo, Remark = remark
        }, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = returnSupId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLine(int returnSupId, int lineId)
    {
        var r = await inv.DeleteReturnSupLineAsync(returnSupId, lineId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Details), new { id = returnSupId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnTo)
    {
        var r = await inv.ApproveReturnSupAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnTo)
    {
        var r = await inv.CancelReturnSupAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return returnTo == "Index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await w4.DeleteReturnSupAsync(id, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Màn 11 Wave 6: Thành phần hàng hóa Combo xuất trả NCC (port 1:1 Combo.cshtml — Prd_BOM).</summary>
    public async Task<IActionResult> Combo(int? returnSupId, string? productCode, int? warehouseId, decimal qtyCombo = 1m)
    {
        var allDocs = await inv.ListReturnSupAsync(null, null, null);
        var pendingDocs = allDocs.Where(d => d.Status == InvFormStatus.Pending).ToList();
        var prods = await wms.ProductsAsync();
        var combos = prods.Where(p => string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase)).ToList();
        if (combos.Count == 0) combos = prods.Take(5).ToList();

        var selCode = !string.IsNullOrWhiteSpace(productCode) ? productCode.Trim() : (combos.FirstOrDefault()?.Code ?? "");
        var selProd = combos.FirstOrDefault(p => p.Code == selCode);
        ViewBag.Combos = combos;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.PendingDocs = pendingDocs;
        ViewBag.ReturnSupId = returnSupId ?? pendingDocs.FirstOrDefault()?.Id;
        ViewBag.WarehouseId = warehouseId;
        ViewBag.ProductCode = selCode;
        ViewBag.ProductCodeUser = selProd?.ProductCodeUser ?? selCode;
        ViewBag.ProductName = selProd?.Name ?? "";
        ViewBag.QtyCombo = qtyCombo > 0 ? qtyCombo : 1m;
        var rows = !string.IsNullOrWhiteSpace(selCode)
            ? await w6.GetBomComboAsync(selCode, warehouseId, qtyCombo > 0 ? qtyCombo : 1m)
            : new List<PrdBomUiRow>();
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCombo(int returnSupId, string productCode, decimal qtyCombo, int[]? productId, decimal[]? qty, string[]? invCodeOutActual)
    {
        var picks = new List<BomPickLine>();
        for (int i = 0; i < (productId?.Length ?? 0); i++)
        {
            picks.Add(new BomPickLine
            {
                ProductId = productId![i],
                Qty = qty != null && i < qty.Length ? qty[i] : 0m,
                InvCodeOutActual = invCodeOutActual != null && i < invCodeOutActual.Length ? invCodeOutActual[i] : null
            });
        }
        var r = await w6.ApplyBomComboToReturnSupAsync(returnSupId, productCode, qtyCombo, picks, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(Combo), new { returnSupId, productCode, qtyCombo });
    }
}

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — FULL 1:1 ROUND-TRIP (POST / PUT / GET / APPROVE / CANCEL)
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class InvOperationsApiController(IInvOperationsService inv, IWmsService wms) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── 1. InvF_InventoryIn & InvF_InventoryInDtl ──

    [HttpGet("inv-in")]
    public async Task<IActionResult> ListInvIn([FromQuery] string? q, [FromQuery] DocStatus? status, [FromQuery] int? warehouseId)
        => Ok((await inv.ListInvInAsync(q, status, warehouseId)).Select(MapInvInSummary));

    [HttpGet("inv-in/{id:int}")]
    public async Task<IActionResult> GetInvIn(int id)
    {
        var d = await inv.GetInvInAsync(id);
        return d == null ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo", error = "Không tìm thấy phiếu nhập kho." })
                         : Ok(MapInvInDetail(d));
    }

    [HttpPost("inv-in")]
    public async Task<IActionResult> CreateInvIn([FromBody] InvInSaveReq req)
    {
        try
        {
            var saved = await inv.SaveInvInAsync(ToInvInEntity(req, 0), await ToInvInLinesAsync(req.Lines), Actor());
            var full = await inv.GetInvInAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapInvInDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-in/{id:int}")]
    public async Task<IActionResult> UpdateInvIn(int id, [FromBody] InvInSaveReq req)
    {
        try
        {
            var saved = await inv.SaveInvInAsync(ToInvInEntity(req, id), req.Lines != null ? await ToInvInLinesAsync(req.Lines) : null, Actor());
            var full = await inv.GetInvInAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapInvInDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-in/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> UpdateInvInLine(int id, int lineId, [FromBody] InvInLineReq req)
    {
        var r = await inv.UpdateInvInLineAsync(id, lineId, new StockDocLine
        {
            Quantity = req.Qty, UnitPrice = req.UpIn ?? 0m, UnitPriceDesc = req.UpInDesc, VatRate = req.Vat,
            ActualLocation = req.InvCodeInActual, UnitCode = req.UnitCode, LotNo = req.LotNo, SerialNo = req.SerialNo,
            FlagLot = req.FlagLot, FlagSerial = req.FlagSerial, Remark = req.Remark
        }, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await inv.GetInvInAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapInvInDetail(full!) });
    }

    [HttpPut("inv-in/{id:int}/invoice")]
    public async Task<IActionResult> UpdateInvInInvoice(int id, [FromBody] InvInInvoiceReq req)
    {
        var r = await inv.UpdateInvInInvoiceAsync(id, req.InvoiceNo, req.InvoiceDate, req.InvoiceSign, req.BusinessGroupCode, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await inv.GetInvInAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapInvInDetail(full!) });
    }

    [HttpPost("inv-in/{id:int}/approve")]
    public async Task<IActionResult> ApproveInvIn(int id)
    {
        var r = await inv.ApproveInvInAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-in/{id:int}/cancel")]
    public async Task<IActionResult> CancelInvIn(int id)
    {
        var r = await inv.CancelInvInAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 2. InvF_InventoryOut & InvF_InventoryOutDtl ──

    [HttpGet("inv-out")]
    public async Task<IActionResult> ListInvOut([FromQuery] string? q, [FromQuery] DocStatus? status, [FromQuery] int? warehouseId)
        => Ok((await inv.ListInvOutAsync(q, status, warehouseId)).Select(MapInvOutSummary));

    [HttpGet("inv-out/{id:int}")]
    public async Task<IActionResult> GetInvOut(int id)
    {
        var d = await inv.GetInvOutAsync(id);
        return d == null ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo", error = "Không tìm thấy phiếu xuất kho." })
                         : Ok(MapInvOutDetail(d));
    }

    [HttpPost("inv-out")]
    public async Task<IActionResult> CreateInvOut([FromBody] InvOutSaveReq req)
    {
        try
        {
            var saved = await inv.SaveInvOutAsync(ToInvOutEntity(req, 0), await ToInvOutLinesAsync(req.Lines), Actor());
            var full = await inv.GetInvOutAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapInvOutDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-out/{id:int}")]
    public async Task<IActionResult> UpdateInvOut(int id, [FromBody] InvOutSaveReq req)
    {
        try
        {
            var saved = await inv.SaveInvOutAsync(ToInvOutEntity(req, id), req.Lines != null ? await ToInvOutLinesAsync(req.Lines) : null, Actor());
            var full = await inv.GetInvOutAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapInvOutDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-out/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> UpdateInvOutLine(int id, int lineId, [FromBody] InvOutLineReq req)
    {
        var curDoc = await inv.GetInvOutAsync(id);
        var curLine = curDoc?.Lines.FirstOrDefault(l => l.Id == lineId);
        var r = await inv.UpdateInvOutLineAsync(id, lineId, new StockDocLine
        {
            Quantity = req.Qty, UnitPrice = req.UpOut ?? curLine?.UnitPrice ?? 0m, UnitPriceDesc = req.UpOutDesc,
            UpInv = req.UpInv ?? curLine?.UpInv ?? 0m,
            VatRate = req.Vat, ActualLocation = req.InvCodeOutActual, UnitCode = req.UnitCode, LotNo = req.LotNo,
            SerialNo = req.SerialNo, FlagLot = req.FlagLot, FlagSerial = req.FlagSerial, Remark = req.Remark
        }, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await inv.GetInvOutAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapInvOutDetail(full!) });
    }

    [HttpPut("inv-out/{id:int}/invoice")]
    public async Task<IActionResult> UpdateInvOutInvoice(int id, [FromBody] InvInInvoiceReq req)
    {
        var r = await inv.UpdateInvOutInvoiceAsync(id, req.InvoiceNo, req.InvoiceDate, req.InvoiceSign, req.BusinessGroupCode, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await inv.GetInvOutAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapInvOutDetail(full!) });
    }

    [HttpPost("inv-out/{id:int}/approve")]
    public async Task<IActionResult> ApproveInvOut(int id)
    {
        var r = await inv.ApproveInvOutAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-out/{id:int}/cancel")]
    public async Task<IActionResult> CancelInvOut(int id)
    {
        var r = await inv.CancelInvOutAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 3. InvF_InventoryReturnSup & InvF_InventoryReturnSupDtl ──

    [HttpGet("inv-return-sup")]
    public async Task<IActionResult> ListReturnSup([FromQuery] string? q, [FromQuery] InvFormStatus? status, [FromQuery] int? warehouseId)
        => Ok((await inv.ListReturnSupAsync(q, status, warehouseId)).Select(MapReturnSupSummary));

    [HttpGet("inv-return-sup/{id:int}")]
    public async Task<IActionResult> GetReturnSup(int id)
    {
        var d = await inv.GetReturnSupAsync(id);
        return d == null ? NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo", error = "Không tìm thấy phiếu xuất trả NCC." })
                         : Ok(MapReturnSupDetail(d));
    }

    [HttpPost("inv-return-sup")]
    public async Task<IActionResult> CreateReturnSup([FromBody] InvReturnSupSaveReq req)
    {
        try
        {
            var saved = await inv.SaveReturnSupAsync(ToReturnSupEntity(req, 0), await ToReturnSupLinesAsync(req.Lines), Actor());
            var full = await inv.GetReturnSupAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapReturnSupDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-return-sup/{id:int}")]
    public async Task<IActionResult> UpdateReturnSup(int id, [FromBody] InvReturnSupSaveReq req)
    {
        try
        {
            var saved = await inv.SaveReturnSupAsync(ToReturnSupEntity(req, id), req.Lines != null ? await ToReturnSupLinesAsync(req.Lines) : null, Actor());
            var full = await inv.GetReturnSupAsync(saved.Id);
            return Ok(new { ok = true, id = saved.Id, code = saved.Code, data = MapReturnSupDetail(full!) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-return-sup/{id:int}/lines/{lineId:int}")]
    public async Task<IActionResult> UpdateReturnSupLine(int id, int lineId, [FromBody] InvReturnSupLineReq req)
    {
        var r = await inv.UpdateReturnSupLineAsync(id, lineId, new InvReturnSupLine
        {
            Qty = req.Qty, UpInv = req.UpInv ?? 0m, UpIn = req.UpIn ?? 0m, UpReturnSup = req.UpReturnSup ?? 0m,
            ActualLocation = req.InvCodeOutActual, UnitCode = req.UnitCode, LotNo = req.LotNo, SerialNo = req.SerialNo,
            FlagLot = req.FlagLot, FlagSerial = req.FlagSerial, Remark = req.Remark
        }, Actor());
        if (!r.Ok) return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        var full = await inv.GetReturnSupAsync(id);
        return Ok(new { ok = true, msg = r.Msg, data = MapReturnSupDetail(full!) });
    }

    [HttpPost("inv-return-sup/{id:int}/approve")]
    public async Task<IActionResult> ApproveReturnSup(int id)
    {
        var r = await inv.ApproveReturnSupAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-return-sup/{id:int}/cancel")]
    public async Task<IActionResult> CancelReturnSup(int id)
    {
        var r = await inv.CancelReturnSupAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── Mappers (đủ 100% cột nguồn — chống lỗi câm §12) ──

    private static object MapInvInSummary(StockDoc d) => new
    {
        d.Id, ifInvInNo = d.Code, invInType = d.InvType, warehouseId = d.ToWarehouseId, invCodeIn = d.ToWarehouse?.Code, invNameIn = d.ToWarehouse?.Name,
        customerCode = d.CustomerCode, customerName = d.PartnerName, invoiceNo = d.InvoiceNo, invoiceDate = d.InvoiceDate, invoiceSign = d.InvoiceSign,
        refType = d.RefType, refNo = d.RefNo, invFCFInCode01 = d.InvCfCode01, invFCFInCode02 = d.InvCfCode02, invFCFInCode03 = d.InvCfCode03,
        businessGroupCode = d.BusinessGroupCode, totalValIn = d.TotalValBeforeVat, totalValVat = d.TotalValVat, totalValInAfterDesc = d.TotalValAfterDesc,
        totalQty = d.TotalQty, lineCount = d.Lines.Count, ifInvInStatus = d.SkycicStatus, d.CreatedAt, d.CreatedBy, d.ApprovedAt, d.ApprovedBy
    };

    private static object MapInvInDetail(StockDoc d) => new
    {
        d.Id, d.OrgId, ifInvInNo = d.Code, invInType = d.InvType, warehouseId = d.ToWarehouseId,
        invCodeIn = d.ToWarehouse?.Code, invNameIn = d.ToWarehouse?.Name, ifInvAudNo = d.InvAudNo,
        customerCode = d.CustomerCode, customerName = d.PartnerName, customerAddress = d.CustomerAddress,
        orderNoSys = d.OrderNoSys, orderNo = d.OrderNo, orderType = d.OrderType,
        refNoSys = d.RefNoSys, refNo = d.RefNo, refType = d.RefType, userDeliver = d.UserDeliver,
        invoiceNo = d.InvoiceNo, invoiceDate = d.InvoiceDate, invoiceSign = d.InvoiceSign,
        invFCFInCode01 = d.InvCfCode01, invFCFInCode02 = d.InvCfCode02, invFCFInCode03 = d.InvCfCode03,
        flagQR = d.FlagQr, flagSynced = d.FlagSynced, businessGroupCode = d.BusinessGroupCode,
        totalValIn = d.TotalValBeforeVat, totalValInDesc = d.TotalValDesc, totalValVat = d.TotalValVat, totalValInAfterDesc = d.TotalValAfterDesc,
        remark = d.Note, ifInvInStatus = d.SkycicStatus,
        d.CreatedAt, d.CreatedBy, d.UpdatedAt, d.UpdatedBy, d.ApprovedAt, d.ApprovedBy, d.CancelledAt, d.CancelledBy, d.LogLuAt, d.LogLuBy, d.CodeGuid,
        totalQty = d.TotalQty,
        lines = d.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name, productCodeRoot = l.ProductCodeRoot,
            unitCode = l.UnitCode, qty = l.Quantity, qtyReturn = l.QtyReturn, invCodeInActual = l.ActualLocation,
            upIn = l.UnitPrice, upInDesc = l.UnitPriceDesc, vat = l.VatRate, valInvIn = l.ValBeforeVat, valInDesc = l.ValDesc,
            valVat = l.ValVat, valInAfterDesc = l.ValAfterDesc, statusDtl = l.StatusDtl, remark = l.Remark,
            flagLot = l.FlagLot, flagSerial = l.FlagSerial, lotNo = l.LotNo, serialNo = l.SerialNo, l.LogLuAt, l.LogLuBy, l.CodeGuid
        })
    };

    private static object MapInvOutSummary(StockDoc d) => new
    {
        d.Id, ifInvOutNo = d.Code, invOutType = d.InvType, warehouseId = d.FromWarehouseId, invCodeOut = d.FromWarehouse?.Code, invNameOut = d.FromWarehouse?.Name,
        customerCode = d.CustomerCode, customerName = d.PartnerName, refType = d.RefType, refNo = d.RefNo,
        invoiceNo = d.InvoiceNo, profileStatus = d.ProfileStatus, businessGroupCode = d.BusinessGroupCode,
        invFCFOutCode01 = d.InvCfCode01, invFCFOutCode02 = d.InvCfCode02, invFCFOutCode03 = d.InvCfCode03,
        totalValOut = d.TotalValBeforeVat, totalValOutDesc = d.TotalValDesc, totalValOutAfterDesc = d.TotalValAfterDesc,
        totalValVat = d.TotalValVat, totalValOutAfterVat = d.TotalValAfterVat,
        totalQty = d.TotalQty, lineCount = d.Lines.Count, ifInvOutStatus = d.SkycicStatus, d.CreatedAt, d.CreatedBy, d.ApprovedAt, d.ApprovedBy
    };

    private static object MapInvOutDetail(StockDoc d) => new
    {
        d.Id, d.OrgId, ifInvOutNo = d.Code, invOutType = d.InvType, warehouseId = d.FromWarehouseId,
        invCodeOut = d.FromWarehouse?.Code, invNameOut = d.FromWarehouse?.Name, ifInvAudNo = d.InvAudNo,
        customerCode = d.CustomerCode, customerName = d.PartnerName, customerAddress = d.CustomerAddress,
        orderNoSys = d.OrderNoSys, orderNo = d.OrderNo, orderType = d.OrderType,
        refNoSys = d.RefNoSys, refNo = d.RefNo, refType = d.RefType, useReceive = d.UserDeliver,
        invoiceNo = d.InvoiceNo, invoiceDate = d.InvoiceDate, invoiceSign = d.InvoiceSign,
        profileStatus = d.ProfileStatus, businessGroupCode = d.BusinessGroupCode,
        shippingCustomerCode = d.ShippingCustomerCode, shippingAreaCode = d.ShippingAreaCode, areaCode = d.AreaCode,
        ifInvOutNoRoot = d.InvOutNoRoot, flagCallInBrand = d.FlagCallInBrand, flagNotify = d.FlagNotify, flagSynced = d.FlagSynced,
        invFCFOutCode01 = d.InvCfCode01, invFCFOutCode02 = d.InvCfCode02, invFCFOutCode03 = d.InvCfCode03,
        totalValOut = d.TotalValBeforeVat, totalValOutDesc = d.TotalValDesc, totalValOutAfterDesc = d.TotalValAfterDesc,
        totalValVat = d.TotalValVat, totalValOutAfterVat = d.TotalValAfterVat,
        remark = d.Note, ifInvOutStatus = d.SkycicStatus,
        d.CreatedAt, d.CreatedBy, d.UpdatedAt, d.UpdatedBy, d.ApprovedAt, d.ApprovedBy, d.CancelledAt, d.CancelledBy, d.LogLuAt, d.LogLuBy, d.CodeGuid,
        totalQty = d.TotalQty,
        lines = d.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name, productCodeRoot = l.ProductCodeRoot,
            unitCode = l.UnitCode, qtyInv = l.QtyInv, qty = l.Quantity, invCodeOutActual = l.ActualLocation,
            upInv = l.UpInv, upOut = l.UnitPrice, upOutDesc = l.UnitPriceDesc, vat = l.VatRate,
            valOut = l.ValBeforeVat, valOutDesc = l.ValDesc, valOutAfterDesc = l.ValAfterDesc, valVat = l.ValVat, valOutAfterVat = l.ValAfterVat,
            statusDtl = l.StatusDtl, remark = l.Remark, flagLot = l.FlagLot, flagSerial = l.FlagSerial,
            lotNo = l.LotNo, serialNo = l.SerialNo, l.LogLuAt, l.LogLuBy, l.CodeGuid
        })
    };

    private static object MapReturnSupSummary(InvReturnSup r) => new
    {
        r.Id, ifInvReturnSupNo = r.Code, warehouseId = r.WarehouseId, invCodeOut = r.Warehouse?.Code, invNameOut = r.Warehouse?.Name,
        r.CustomerCode, r.CustomerName, r.OrderNo, r.OrderType, ifInvInNo = r.InvInNo,
        r.TotalValReturnSup, r.TotalValReturnSupDesc, r.TotalValReturnSupAfterDesc,
        totalQty = r.TotalQty, lineCount = r.Lines.Count,
        ifReturnSupStatus = r.Status.ToString().ToUpperInvariant(), r.PostedDocCode, r.CreatedAt, r.CreatedBy, r.ApprovedAt, r.ApprovedBy
    };

    private static object MapReturnSupDetail(InvReturnSup r) => new
    {
        r.Id, r.OrgId, ifInvReturnSupNo = r.Code, warehouseId = r.WarehouseId, invCodeOut = r.Warehouse?.Code, invNameOut = r.Warehouse?.Name,
        r.CustomerCode, r.CustomerName, r.OrderNo, r.OrderType, ifInvInNo = r.InvInNo,
        r.TotalValReturnSup, r.TotalValReturnSupDesc, r.TotalValReturnSupAfterDesc,
        ifReturnSupStatus = r.Status.ToString().ToUpperInvariant(), r.Remark, r.PostedDocCode,
        r.CreatedAt, r.CreatedBy, r.ApprovedAt, r.ApprovedBy, r.CancelledAt, r.CancelledBy, r.LogLuAt, r.LogLuBy,
        totalQty = r.TotalQty,
        lines = r.Lines.Select(l => new
        {
            l.Id, l.ProductId, productCode = l.Product?.Code, productName = l.Product?.Name,
            invCodeOutActual = l.ActualLocation, unitCode = l.UnitCode, qtyTotalOk = l.QtyTotalOk, qty = l.Qty,
            upInv = l.UpInv, upIn = l.UpIn, upReturnSup = l.UpReturnSup, valReturnSup = l.ValReturnSup,
            statusDtl = l.StatusDtl, remark = l.Remark, flagLot = l.FlagLot, flagSerial = l.FlagSerial,
            lotNo = l.LotNo, serialNo = l.SerialNo, l.LogLuAt, l.LogLuBy
        })
    };

    private static StockDoc ToInvInEntity(InvInSaveReq r, int id) => new()
    {
        Id = id, Type = DocType.In, Code = r.IfInvInNo ?? "", ToWarehouseId = r.WarehouseId, InvType = r.InvInType,
        InvAudNo = r.IfInvAudNo, CustomerCode = r.CustomerCode, PartnerName = r.CustomerName, CustomerAddress = r.CustomerAddress,
        OrderNoSys = r.OrderNoSys, OrderNo = r.OrderNo, OrderType = r.OrderType,
        RefNoSys = r.RefNoSys, RefNo = r.RefNo, RefType = r.RefType, UserDeliver = r.UserDeliver,
        InvoiceNo = r.InvoiceNo, InvoiceDate = r.InvoiceDate, InvoiceSign = r.InvoiceSign,
        FlagQr = r.FlagQr, FlagSynced = r.FlagSynced, BusinessGroupCode = r.BusinessGroupCode,
        InvCfCode01 = r.InvFCFInCode01, InvCfCode02 = r.InvFCFInCode02, InvCfCode03 = r.InvFCFInCode03, Note = r.Remark
    };

    private async Task<List<StockDocLine>?> ToInvInLinesAsync(List<InvInLineReq>? lines)
    {
        if (lines == null) return null;
        var prods = (await wms.ProductsAsync()).ToDictionary(p => p.Id);
        return lines.Select(l =>
        {
            prods.TryGetValue(l.ProductId, out var p);
            return new StockDocLine
            {
                ProductId = l.ProductId, Quantity = l.Qty, UnitPrice = l.UpIn ?? p?.CostPrice ?? 0m, UnitPriceDesc = l.UpInDesc,
                VatRate = l.Vat, ActualLocation = l.InvCodeInActual, UnitCode = l.UnitCode,
                Remark = l.Remark, LotNo = l.LotNo, SerialNo = l.SerialNo, FlagLot = l.FlagLot, FlagSerial = l.FlagSerial
            };
        }).ToList();
    }

    private static StockDoc ToInvOutEntity(InvOutSaveReq r, int id) => new()
    {
        Id = id, Type = DocType.Out, Code = r.IfInvOutNo ?? "", FromWarehouseId = r.WarehouseId, InvType = r.InvOutType,
        InvAudNo = r.IfInvAudNo, CustomerCode = r.CustomerCode, PartnerName = r.CustomerName, CustomerAddress = r.CustomerAddress,
        OrderNoSys = r.OrderNoSys, OrderNo = r.OrderNo, OrderType = r.OrderType,
        RefNoSys = r.RefNoSys, RefNo = r.RefNo, RefType = r.RefType, UserDeliver = r.UseReceive,
        InvoiceNo = r.InvoiceNo, InvoiceDate = r.InvoiceDate, InvoiceSign = r.InvoiceSign,
        ProfileStatus = r.ProfileStatus, BusinessGroupCode = r.BusinessGroupCode,
        ShippingCustomerCode = r.ShippingCustomerCode, ShippingAreaCode = r.ShippingAreaCode, AreaCode = r.AreaCode,
        InvOutNoRoot = r.IfInvOutNoRoot, FlagCallInBrand = r.FlagCallInBrand, FlagNotify = r.FlagNotify, FlagSynced = r.FlagSynced,
        InvCfCode01 = r.InvFCFOutCode01, InvCfCode02 = r.InvFCFOutCode02, InvCfCode03 = r.InvFCFOutCode03, Note = r.Remark
    };

    private async Task<List<StockDocLine>?> ToInvOutLinesAsync(List<InvOutLineReq>? lines)
    {
        if (lines == null) return null;
        var prods = (await wms.ProductsAsync()).ToDictionary(p => p.Id);
        return lines.Select(l =>
        {
            prods.TryGetValue(l.ProductId, out var p);
            return new StockDocLine
            {
                ProductId = l.ProductId, Quantity = l.Qty, UnitPrice = l.UpOut ?? p?.SalePrice ?? 0m, UnitPriceDesc = l.UpOutDesc,
                UpInv = l.UpInv ?? p?.CostPrice ?? 0m, VatRate = l.Vat, ActualLocation = l.InvCodeOutActual, UnitCode = l.UnitCode,
                Remark = l.Remark, LotNo = l.LotNo, SerialNo = l.SerialNo, FlagLot = l.FlagLot, FlagSerial = l.FlagSerial
            };
        }).ToList();
    }

    private static InvReturnSup ToReturnSupEntity(InvReturnSupSaveReq r, int id) => new()
    {
        Id = id, Code = r.IfInvReturnSupNo ?? "", WarehouseId = r.WarehouseId,
        CustomerCode = r.CustomerCode, CustomerName = r.CustomerName,
        OrderNo = r.OrderNo, OrderType = r.OrderType, InvInNo = r.IfInvInNo,
        TotalValReturnSupDesc = r.TotalValReturnSupDesc, Remark = r.Remark
    };

    private async Task<List<InvReturnSupLine>?> ToReturnSupLinesAsync(List<InvReturnSupLineReq>? lines)
    {
        if (lines == null) return null;
        var prods = (await wms.ProductsAsync()).ToDictionary(p => p.Id);
        return lines.Select(l =>
        {
            prods.TryGetValue(l.ProductId, out var p);
            var upInv = l.UpInv ?? p?.CostPrice ?? 0m;
            var upIn = l.UpIn ?? upInv;
            return new InvReturnSupLine
            {
                ProductId = l.ProductId, Qty = l.Qty, UpInv = upInv, UpIn = upIn, UpReturnSup = l.UpReturnSup ?? upIn,
                ActualLocation = l.InvCodeOutActual, UnitCode = l.UnitCode, Remark = l.Remark,
                LotNo = l.LotNo, SerialNo = l.SerialNo, FlagLot = l.FlagLot, FlagSerial = l.FlagSerial
            };
        }).ToList();
    }
}

// ── API Request DTOs ──
public class InvInSaveReq
{
    public string? IfInvInNo { get; set; }
    public string? InvInType { get; set; }
    public int? WarehouseId { get; set; }
    public string? IfInvAudNo { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerAddress { get; set; }
    public string? OrderNoSys { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderType { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefNo { get; set; }
    public string? RefType { get; set; }
    public string? UserDeliver { get; set; }
    public string? InvoiceNo { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public string? InvoiceSign { get; set; }
    public bool FlagQr { get; set; }
    public bool FlagSynced { get; set; }
    public string? BusinessGroupCode { get; set; }
    public string? InvFCFInCode01 { get; set; }
    public string? InvFCFInCode02 { get; set; }
    public string? InvFCFInCode03 { get; set; }
    public string? Remark { get; set; }
    public List<InvInLineReq>? Lines { get; set; }
}
public class InvInLineReq
{
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public decimal? UpIn { get; set; }
    public decimal UpInDesc { get; set; }
    public decimal Vat { get; set; }
    public string? InvCodeInActual { get; set; }
    public string? UnitCode { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? Remark { get; set; }
}
public class InvInInvoiceReq
{
    public string? InvoiceNo { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public string? InvoiceSign { get; set; }
    public string? BusinessGroupCode { get; set; }
}
public class InvOutSaveReq
{
    public string? IfInvOutNo { get; set; }
    public string? InvOutType { get; set; }
    public int? WarehouseId { get; set; }
    public string? IfInvAudNo { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerAddress { get; set; }
    public string? OrderNoSys { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderType { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefNo { get; set; }
    public string? RefType { get; set; }
    public string? UseReceive { get; set; }
    public string? InvoiceNo { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public string? InvoiceSign { get; set; }
    public string? ProfileStatus { get; set; }
    public string? BusinessGroupCode { get; set; }
    public string? ShippingCustomerCode { get; set; }
    public string? ShippingAreaCode { get; set; }
    public string? AreaCode { get; set; }
    public string? IfInvOutNoRoot { get; set; }
    public bool FlagCallInBrand { get; set; }
    public bool FlagNotify { get; set; }
    public bool FlagSynced { get; set; }
    public string? InvFCFOutCode01 { get; set; }
    public string? InvFCFOutCode02 { get; set; }
    public string? InvFCFOutCode03 { get; set; }
    public string? Remark { get; set; }
    public List<InvOutLineReq>? Lines { get; set; }
}
public class InvOutLineReq
{
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public decimal? UpInv { get; set; }
    public decimal? UpOut { get; set; }
    public decimal UpOutDesc { get; set; }
    public decimal Vat { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? UnitCode { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? Remark { get; set; }
}
public class InvReturnSupSaveReq
{
    public string? IfInvReturnSupNo { get; set; }
    public int WarehouseId { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderType { get; set; }
    public string? IfInvInNo { get; set; }
    public decimal TotalValReturnSupDesc { get; set; }
    public string? Remark { get; set; }
    public List<InvReturnSupLineReq>? Lines { get; set; }
}
public class InvReturnSupLineReq
{
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public decimal? UpInv { get; set; }
    public decimal? UpIn { get; set; }
    public decimal? UpReturnSup { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? UnitCode { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? Remark { get; set; }
}
