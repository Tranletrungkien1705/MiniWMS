using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 7 (12 MÀN HÌNH CANONICAL TỪ Z -> A)
// Tách file TurboBWave7* + attribute routing hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>Màn 1 &amp; 2 W7: TabXacThuc (InvF_InventoryOutQR) &amp; ShowTonKhoPhanBo (Inv_InventoryBalance).</summary>
public class TurboBWave7OutModalController(ITurboBWave7Service w7) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    // Màn 1: InvF_InventoryOut/TabXacThuc
    [HttpGet("/InvF_InventoryOut/TabXacThuc")]
    public async Task<IActionResult> TabXacThuc(string? if_invoutno, string? qrCode, string? productCode)
    {
        var dto = await w7.GetTabXacThucAsync(if_invoutno, qrCode, productCode);
        ViewBag.QrFilter = qrCode;
        ViewBag.ProductFilter = productCode;
        return View("~/Views/InvF_InventoryOut/TabXacThuc.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryOut/TabXacThuc/Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQr(string if_invoutno, string qrCode, string productCode, string? boxNo, string? canNo, string qrType = "PRODUCT")
    {
        try
        {
            var created = await w7.AddInvOutQrAsync(new InvOutQrCreateReq
            {
                IF_InvOutNo = if_invoutno,
                QRCode = qrCode,
                ProductCode = productCode,
                BoxNo = boxNo,
                CanNo = canNo,
                QRType = qrType
            }, Actor());
            TempData["Success"] = $"Đã thêm mã xác thực QR '{created.QRCode}' cho phiếu '{created.IF_InvOutNo}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(TabXacThuc), new { if_invoutno });
    }

    [HttpPost("/InvF_InventoryOut/TabXacThuc/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQr(int id, string? if_invoutno)
    {
        try
        {
            await w7.DeleteInvOutQrAsync(id);
            TempData["Success"] = $"Đã xóa mã xác thực QR #{id}.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(TabXacThuc), new { if_invoutno });
    }

    // Màn 2: ModalCommon/ShowTonKhoPhanBo
    [HttpGet("/ModalCommon/ShowTonKhoPhanBo")]
    public async Task<IActionResult> ShowTonKhoPhanBo(string? if_invoutno, string? productCode, string? productCodeBase, string? invBUPattern, decimal? qty)
    {
        var dto = await w7.GetTonKhoPhanBoAsync(if_invoutno, productCode, productCodeBase, invBUPattern, qty);
        return View("~/Views/ModalCommon/ShowTonKhoPhanBo.cshtml", dto);
    }

    [HttpPost("/ModalCommon/ShowTonKhoPhanBo/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTonKhoPhanBo(string if_invoutno, string productCode, string? productCodeBase, [FromForm] List<string> invCodes, [FromForm] List<decimal> qtyOuts)
    {
        try
        {
            var allocs = new List<TonKhoPhanBoAllocInput>();
            for (var i = 0; i < Math.Min(invCodes.Count, qtyOuts.Count); i++)
            {
                if (!string.IsNullOrWhiteSpace(invCodes[i]))
                    allocs.Add(new TonKhoPhanBoAllocInput { InvCode = invCodes[i], QtyOut = qtyOuts[i] });
            }
            await w7.SaveTonKhoPhanBoAsync(new SaveTonKhoPhanBoReq
            {
                IF_InvOutNo = if_invoutno,
                ProductCode = productCode,
                ProductCodeBase = productCodeBase,
                Allocations = allocs
            }, Actor());
            TempData["Success"] = $"Đã lưu phân bổ tồn kho xuất cho '{productCode}' trên phiếu '{if_invoutno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowTonKhoPhanBo), new { if_invoutno, productCode, productCodeBase });
    }
}

/// <summary>Màn 3, 4, 6, 9, 10, 11 W7: Các màn hình thao tác &amp; tìm kiếm trên InvF_InventoryCusReturn.</summary>
public class TurboBWave7CusReturnController(ITurboBWave7Service w7) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    // Màn 3: InvF_InventoryCusReturn/showInvCodeInActualCombo
    [HttpGet("/InvF_InventoryCusReturn/showInvCodeInActualCombo")]
    public async Task<IActionResult> ShowInvCodeInActualCombo(string? if_invcusreturnno, string? productCode, string? invBUPattern)
    {
        var dto = await w7.GetCusReturnInvActualAsync(if_invcusreturnno, productCode, invBUPattern, isCombo: true);
        return View("~/Views/InvF_InventoryCusReturn/showInvCodeInActualCombo.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryCusReturn/showInvCodeInActualCombo/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInvCodeInActualCombo(string if_invcusreturnno, string productCode, [FromForm] List<string> invCodes, [FromForm] List<decimal> qtys)
    {
        try
        {
            var list = new List<CusReturnInvActualInput>();
            for (var i = 0; i < Math.Min(invCodes.Count, qtys.Count); i++)
            {
                if (!string.IsNullOrWhiteSpace(invCodes[i]))
                    list.Add(new CusReturnInvActualInput { InvCodeInActual = invCodes[i], Qty = qtys[i] });
            }
            await w7.SaveCusReturnInvActualAsync(new SaveCusReturnInvActualReq
            {
                IF_InvCusReturnNo = if_invcusreturnno,
                ProductCode = productCode,
                IsCombo = true,
                Locations = list
            }, Actor());
            TempData["Success"] = $"Đã lưu vị trí nhập thực tế Combo '{productCode}' trên phiếu '{if_invcusreturnno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowInvCodeInActualCombo), new { if_invcusreturnno, productCode });
    }

    // Màn 4: InvF_InventoryCusReturn/showInvCodeInActual
    [HttpGet("/InvF_InventoryCusReturn/showInvCodeInActual")]
    public async Task<IActionResult> ShowInvCodeInActual(string? if_invcusreturnno, string? productCode, string? invBUPattern)
    {
        var dto = await w7.GetCusReturnInvActualAsync(if_invcusreturnno, productCode, invBUPattern, isCombo: false);
        return View("~/Views/InvF_InventoryCusReturn/showInvCodeInActual.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryCusReturn/showInvCodeInActual/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInvCodeInActual(string if_invcusreturnno, string productCode, [FromForm] List<string> invCodes, [FromForm] List<decimal> qtys)
    {
        try
        {
            var list = new List<CusReturnInvActualInput>();
            for (var i = 0; i < Math.Min(invCodes.Count, qtys.Count); i++)
            {
                if (!string.IsNullOrWhiteSpace(invCodes[i]))
                    list.Add(new CusReturnInvActualInput { InvCodeInActual = invCodes[i], Qty = qtys[i] });
            }
            await w7.SaveCusReturnInvActualAsync(new SaveCusReturnInvActualReq
            {
                IF_InvCusReturnNo = if_invcusreturnno,
                ProductCode = productCode,
                IsCombo = false,
                Locations = list
            }, Actor());
            TempData["Success"] = $"Đã lưu vị trí nhập thực tế '{productCode}' trên phiếu '{if_invcusreturnno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowInvCodeInActual), new { if_invcusreturnno, productCode });
    }

    // Màn 6: InvF_InventoryCusReturn/SearchProductInOrder
    [HttpGet("/InvF_InventoryCusReturn/SearchProductInOrder")]
    public async Task<IActionResult> SearchProductInOrder(
        string? customercode, string? refno, string? reftype, string? productcode, string? productname, string? invcode,
        string? if_invcusreturnno, int page = 1, int recordcount = 10)
    {
        var paged = await w7.SearchProductInOrderAsync(customercode, refno, reftype, productcode, productname, invcode, page, recordcount);
        ViewBag.CustomerCode = customercode;
        ViewBag.RefNo = refno;
        ViewBag.RefType = reftype;
        ViewBag.ProductCode = productcode;
        ViewBag.ProductName = productname;
        ViewBag.InvCode = invcode;
        ViewBag.IfInvCusReturnNo = if_invcusreturnno;
        return View("~/Views/InvF_InventoryCusReturn/SearchProductInOrder.cshtml", paged);
    }

    [HttpPost("/InvF_InventoryCusReturn/SearchProductInOrder/AddLines")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddOrderLines(string if_invcusreturnno, [FromForm] List<string> selectedProducts)
    {
        try
        {
            var added = await w7.AddOrderProductsToCusReturnAsync(if_invcusreturnno, selectedProducts, Actor());
            TempData["Success"] = $"Đã nạp {added} hàng hóa từ đơn hàng vào phiếu '{if_invcusreturnno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(SearchProductInOrder), new { if_invcusreturnno });
    }

    // Màn 9: InvF_InventoryCusReturn/SearchInvInType
    [HttpGet("/InvF_InventoryCusReturn/SearchInvInType")]
    public async Task<IActionResult> SearchInvInType(string? txtsearch, string? if_invcusreturnno, int page = 1, int recordcount = 10)
    {
        var paged = await w7.SearchInvInTypesAsync(txtsearch, page, recordcount);
        ViewBag.TxtSearch = txtsearch;
        ViewBag.IfInvCusReturnNo = if_invcusreturnno;
        return View("~/Views/InvF_InventoryCusReturn/SearchInvInType.cshtml", paged);
    }

    [HttpPost("/InvF_InventoryCusReturn/SearchInvInType/Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyInvInType(string if_invcusreturnno, string invInType, string? txtsearch)
    {
        try
        {
            var doc = await w7.ApplyInvInTypeToCusReturnAsync(if_invcusreturnno, invInType, Actor());
            TempData["Success"] = $"Đã chọn Loại nhập '{doc.InvInType}' cho phiếu '{doc.Code}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(SearchInvInType), new { txtsearch, if_invcusreturnno });
    }

    // Màn 10: InvF_InventoryCusReturn/SearchInventoryIn
    [HttpGet("/InvF_InventoryCusReturn/SearchInventoryIn")]
    public async Task<IActionResult> SearchInventoryIn(string? txtsearch, string? if_invcusreturnno, int page = 1, int recordcount = 10)
    {
        var paged = await w7.SearchInventoriesInAsync(txtsearch, page, recordcount);
        ViewBag.TxtSearch = txtsearch;
        ViewBag.IfInvCusReturnNo = if_invcusreturnno;
        return View("~/Views/InvF_InventoryCusReturn/SearchInventoryIn.cshtml", paged);
    }

    [HttpPost("/InvF_InventoryCusReturn/SearchInventoryIn/Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyInventoryIn(string if_invcusreturnno, string invCodeIn, string? txtsearch)
    {
        try
        {
            var doc = await w7.ApplyInventoryToCusReturnAsync(if_invcusreturnno, invCodeIn, Actor());
            TempData["Success"] = $"Đã gán Kho nhập '{invCodeIn}' cho phiếu '{doc.Code}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(SearchInventoryIn), new { txtsearch, if_invcusreturnno });
    }

    // Màn 11: InvF_InventoryCusReturn/SearchCustomer
    [HttpGet("/InvF_InventoryCusReturn/SearchCustomer")]
    public async Task<IActionResult> SearchCustomer(string? txtsearch, string? if_invcusreturnno, int page = 1, int recordcount = 10)
    {
        var paged = await w7.SearchCustomersAsync(txtsearch, page, recordcount);
        ViewBag.TxtSearch = txtsearch;
        ViewBag.IfInvCusReturnNo = if_invcusreturnno;
        return View("~/Views/InvF_InventoryCusReturn/SearchCustomer.cshtml", paged);
    }

    [HttpPost("/InvF_InventoryCusReturn/SearchCustomer/Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCustomer(string if_invcusreturnno, string customerCode, string? txtsearch)
    {
        try
        {
            var doc = await w7.ApplyCustomerToCusReturnAsync(if_invcusreturnno, customerCode, Actor());
            TempData["Success"] = $"Đã chọn khách hàng '{doc.CustomerCode} — {doc.CustomerName}' cho phiếu '{doc.Code}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(SearchCustomer), new { txtsearch, if_invcusreturnno });
    }
}

/// <summary>Màn 5, 7, 8, 12 W7: Notification/Setting, ReturnSup/SearchProductInInvIn, Audit/SearchProduct, Report/RptSv_Rpt_InvoiceSummary_01.</summary>
public class TurboBWave7CommonController(ITurboBWave7Service w7) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    // Màn 5: Notification/Setting
    [HttpGet("/Notification/Setting")]
    public async Task<IActionResult> NotificationSetting(string? userCode)
    {
        var dto = await w7.GetNotificationSettingAsync(userCode);
        return View("~/Views/Notification/Setting.cshtml", dto);
    }

    [HttpPost("/Notification/Setting")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNotificationSetting(
        string? userCode, string? networkId, bool sound = false, bool popup = false,
        [FromForm] List<string>? solutionCodes = null, [FromForm] List<string>? typeCodes = null, [FromForm] List<string>? enabledKeys = null)
    {
        try
        {
            var enabledSet = new HashSet<string>(enabledKeys ?? [], StringComparer.OrdinalIgnoreCase);
            var items = new List<NotificationSettingItemInput>();
            var scs = solutionCodes ?? [];
            var tcs = typeCodes ?? [];
            for (var i = 0; i < Math.Min(scs.Count, tcs.Count); i++)
            {
                var key = $"{scs[i]}|{tcs[i]}";
                items.Add(new NotificationSettingItemInput
                {
                    SolutionCode = scs[i],
                    TypeCode = tcs[i],
                    Enable = enabledSet.Contains(key)
                });
            }
            await w7.SaveNotificationSettingAsync(new SaveNotificationSettingReq
            {
                UserCode = userCode,
                NetworkId = networkId,
                Sound = sound,
                Popup = popup,
                Items = items
            }, Actor());
            TempData["Success"] = "Đã lưu cấu hình nhận thông báo thành công.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(NotificationSetting), new { userCode });
    }

    // Màn 7: InvFInventoryReturnSup/SearchProductInInvIn
    [HttpGet("/InvFInventoryReturnSup/SearchProductInInvIn")]
    public async Task<IActionResult> SearchProductInInvIn(
        string? customercode, string? if_invinno, string? productcode, string? productname,
        string? if_invreturnsupno, int page = 1, int recordcount = 10)
    {
        var paged = await w7.SearchProductInInvInAsync(customercode, if_invinno, productcode, productname, page, recordcount);
        ViewBag.CustomerCode = customercode;
        ViewBag.IfInvInNo = if_invinno;
        ViewBag.ProductCode = productcode;
        ViewBag.ProductName = productname;
        ViewBag.IfInvReturnSupNo = if_invreturnsupno;
        return View("~/Views/InvFInventoryReturnSup/SearchProductInInvIn.cshtml", paged);
    }

    [HttpPost("/InvFInventoryReturnSup/SearchProductInInvIn/AddLines")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddInvInLines(string if_invreturnsupno, [FromForm] List<string> selectedProducts)
    {
        try
        {
            var added = await w7.AddInvInProductsToReturnSupAsync(if_invreturnsupno, selectedProducts, Actor());
            TempData["Success"] = $"Đã nạp {added} hàng hóa từ phiếu nhập vào phiếu xuất trả NCC '{if_invreturnsupno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(SearchProductInInvIn), new { if_invreturnsupno });
    }

    // Màn 8: InvFInvAudit/SearchProduct
    [HttpGet("/InvFInvAudit/SearchProduct")]
    public async Task<IActionResult> AuditSearchProduct(
        string? productcode, string? productgroup, string? invBUPattern, string? if_invaudno, int page = 1, int recordcount = 10)
    {
        var paged = await w7.SearchAuditProductsAsync(productcode, productgroup, invBUPattern, page, recordcount);
        ViewBag.ProductCode = productcode;
        ViewBag.ProductGroup = productgroup;
        ViewBag.InvBUPattern = invBUPattern;
        ViewBag.IfInvAudNo = if_invaudno;
        return View("~/Views/InvFInvAudit/SearchProduct.cshtml", paged);
    }

    [HttpPost("/InvFInvAudit/SearchProduct/AddLines")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAuditLines(string if_invaudno, [FromForm] List<string> selectedProducts)
    {
        try
        {
            var added = await w7.AddProductsToAuditAsync(if_invaudno, selectedProducts, Actor());
            TempData["Success"] = $"Đã thêm {added} hàng hóa vào phiếu kiểm kê '{if_invaudno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(AuditSearchProduct), new { if_invaudno });
    }

    // Màn 12: Report/RptSv_Rpt_InvoiceSummary_01
    [HttpGet("/Report/RptSv_Rpt_InvoiceSummary_01")]
    public async Task<IActionResult> RptInvoiceSummary01(string? fromdate, string? todate, string? mst, string? invoiceType, int page = 1, int pageSize = 20)
    {
        try
        {
            var dto = await w7.GetInvoiceSummaryReportAsync(fromdate, todate, mst, invoiceType, page, pageSize);
            return View("~/Views/Report/RptSv_Rpt_InvoiceSummary_01.cshtml", dto);
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View("~/Views/Report/RptSv_Rpt_InvoiceSummary_01.cshtml", new InvoiceSummaryDashboardDto
            {
                FromDate = fromdate ?? $"{DateTime.UtcNow.Year}-01-01",
                ToDate = todate ?? $"{DateTime.UtcNow.Year}-12-31",
                MstFilter = mst,
                InvoiceTypeFilter = invoiceType
            });
        }
    }

    [HttpPost("/Report/RptSv_Rpt_InvoiceSummary_01/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRptInvoiceSummary01(
        string month, string mst, string formNo, string sign, string invoiceType = "01GTKT",
        string? nntFullName = null, string? nntAddress = null,
        int startInvoiceNo = 1, int endInvoiceNo = 100, int invoiceNoFrom = 1, int invoiceNoTo = 10,
        int totalUsed = 9, int totalDel = 1, string? listInvoiceNoDel = null)
    {
        try
        {
            var saved = await w7.SaveInvoiceSummaryAsync(new InvoiceSummarySaveReq
            {
                Month = month,
                MST = mst,
                FormNo = formNo,
                Sign = sign,
                InvoiceType = invoiceType,
                NNTFullName = nntFullName,
                NNTAddress = nntAddress,
                StartInvoiceNo = startInvoiceNo,
                EndInvoiceNo = endInvoiceNo,
                InvoiceNoFrom = invoiceNoFrom,
                InvoiceNoTo = invoiceNoTo,
                TotalUsed = totalUsed,
                TotalDel = totalDel,
                ListInvoiceNoDel = listInvoiceNoDel
            }, Actor());
            TempData["Success"] = $"Đã lưu dòng báo cáo sử dụng hóa đơn '{saved.FormNo}/{saved.Sign}' ({saved.Month}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(RptInvoiceSummary01), new { mst });
    }
}
