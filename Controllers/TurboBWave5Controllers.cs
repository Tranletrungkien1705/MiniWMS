using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 5 (12 MÀN HÌNH CANONICAL)
// Tách file + dùng attribute routing để không xung đột với master / Wave 4.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>Màn 1 W5: Giới thiệu hệ thống (port 1:1 Home/About.cshtml — Home).</summary>
public class TurboBWave5HomeController(ITurboBWave5Service w5) : Controller
{
    [HttpGet("/Home/About")]
    public async Task<IActionResult> About()
    {
        var summary = await w5.GetAboutSummaryAsync();
        ViewBag.Message = summary.Message;
        return View("~/Views/Home/About.cshtml", summary);
    }
}

/// <summary>Màn 2 W5: Kích hoạt tài khoản đăng ký (port 1:1 Register/ActiveAccount.cshtml — Sys_User).</summary>
public class TurboBWave5RegisterController(ITurboBWave5Service w5) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Register/ActiveAccount")]
    public async Task<IActionResult> ActiveAccount(string? uuid, string? networkid)
    {
        var res = new ActiveAccountResult { Uuid = uuid, NetworkId = networkid, Domain = "/Home/About" };
        if (!string.IsNullOrWhiteSpace(uuid) && !string.IsNullOrWhiteSpace(networkid))
        {
            try
            {
                res = await w5.ActivateAccountAsync(uuid, networkid, Actor());
                ViewBag.Success = "1";
            }
            catch (SkycicBizException ex)
            {
                ViewBag.Success = "0";
                ViewBag.DetailErr = $"[{ex.ErrCode}] {ex.Message}";
                res.DetailErr = ViewBag.DetailErr;
            }
        }
        else
        {
            ViewBag.Success = "0";
            ViewBag.DetailErr = "";
        }
        return View("~/Views/Register/ActiveAccount.cshtml", res);
    }

    [HttpPost("/Register/ActiveAccount")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveAccountPost(string uuid, string networkid)
    {
        var res = new ActiveAccountResult { Uuid = uuid, NetworkId = networkid, Domain = "/Home/About" };
        try
        {
            res = await w5.ActivateAccountAsync(uuid, networkid, Actor());
            ViewBag.Success = "1";
            TempData["Success"] = $"Kích hoạt thành công tài khoản '{res.UserCode}' trên mạng '{res.NetworkId}'!";
        }
        catch (SkycicBizException ex)
        {
            ViewBag.Success = "0";
            ViewBag.DetailErr = $"[{ex.ErrCode}] {ex.Message}";
            res.DetailErr = ViewBag.DetailErr;
            TempData["Error"] = ViewBag.DetailErr;
        }
        return View("~/Views/Register/ActiveAccount.cshtml", res);
    }
}

/// <summary>Màn 3 W5: Thông tin bổ sung khách hàng (port 1:1 Mst_Customer/AdditionalInformation.cshtml — Mst_Customer).</summary>
public class TurboBWave5CustomerController(ITurboBWave5Service w5) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Mst_Customer/AdditionalInformation")]
    public async Task<IActionResult> AdditionalInformation(string? customerCode, string view = "edit")
    {
        var data = await w5.GetCustomerAdditionalInfoAsync(customerCode);
        ViewBag.View = string.IsNullOrWhiteSpace(view) ? "edit" : view.Trim().ToLowerInvariant();
        return View("~/Views/Mst_Customer/AdditionalInformation.cshtml", data);
    }

    [HttpPost("/Mst_Customer/AdditionalInformation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAdditionalInformation(
        string customerCode,
        string? representName, string? representPosition, string? govIdCardNo, string? govIdType,
        string? bankAccountNo, string? bankName, string? contactName, string? contactPhone,
        string? contactEmail, string? fax, string? customerDateOfBirth, string? facebook,
        string? invoiceCustomerName, string? invoiceOrgName, string? mst,
        string? invoiceCustomerAddress, string? invoiceEmailSend,
        List<string>? dynKeys, List<string>? dynValues)
    {
        try
        {
            Dictionary<string, string>? dynDict = null;
            if (dynKeys != null && dynKeys.Count > 0)
            {
                dynDict = new Dictionary<string, string>();
                for (int i = 0; i < dynKeys.Count; i++)
                {
                    var k = dynKeys[i]?.Trim() ?? "";
                    if (string.IsNullOrEmpty(k)) continue;
                    var v = (dynValues != null && i < dynValues.Count) ? (dynValues[i]?.Trim() ?? "") : "";
                    dynDict[k] = v;
                }
            }

            var saved = await w5.UpdateCustomerAdditionalInfoPartialAsync(customerCode, new CustomerAdditionalInfoPartialReq
            {
                RepresentName = representName,
                RepresentPosition = representPosition,
                GovIdCardNo = govIdCardNo,
                GovIdType = govIdType,
                BankAccountNo = bankAccountNo,
                BankName = bankName,
                ContactName = contactName,
                ContactPhone = contactPhone,
                ContactEmail = contactEmail,
                Fax = fax,
                CustomerDateOfBirth = customerDateOfBirth,
                Facebook = facebook,
                InvoiceCustomerName = invoiceCustomerName,
                InvoiceOrgName = invoiceOrgName,
                Mst = mst,
                InvoiceCustomerAddress = invoiceCustomerAddress,
                InvoiceEmailSend = invoiceEmailSend,
                CustomDataDict = dynDict
            }, Actor());
            TempData["Success"] = $"Đã lưu thông tin bổ sung khách hàng '{saved.CustomerCode}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(AdditionalInformation), new { customerCode, view = "edit" });
    }
}

/// <summary>Màn 4 W5: Tạo lại mật khẩu (port 1:1 Account/Forget.cshtml — Sys_User).</summary>
public class TurboBWave5AccountController(ITurboBWave5Service w5) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Account/Forget")]
    public IActionResult Forget(string? redirectUrl)
    {
        ViewBag.RedirectUrl = redirectUrl ?? "/Home/About";
        return View("~/Views/Account/Forget.cshtml");
    }

    [HttpPost("/Account/Forget")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgetPost(string email, string mst, string? newPassword, string? redirectUrl)
    {
        ViewBag.RedirectUrl = redirectUrl ?? "/Home/About";
        try
        {
            var res = await w5.ResetPasswordByForgetAsync(new ForgetPasswordReq
            {
                Email = email,
                Mst = mst,
                NewPassword = newPassword
            }, Actor());
            TempData["Success"] = res.Message;
            ViewBag.ForgetResult = res;
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return View("~/Views/Account/Forget.cshtml");
    }
}

/// <summary>Màn 5 W5: Tra cứu &amp; cập nhật định mức BOM sản phẩm (port 1:1 Mst_Product/GetBOM.cshtml — Prd_BOM).</summary>
public class TurboBWave5ProductController(ITurboBWave5Service w5, IWmsService wms) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Mst_Product/GetBOM")]
    public async Task<IActionResult> GetBOM(string? prdid)
    {
        ViewBag.PrdId = prdid ?? "";
        ViewBag.Products = await wms.ProductsAsync();
        var items = await w5.GetBomAsync(prdid);
        return View("~/Views/Mst_Product/GetBOM.cshtml", items);
    }

    [HttpPost("/Mst_Product/GetBOM")]
    public async Task<IActionResult> GetBOMPost(string? prdid = "")
    {
        var items = await w5.GetBomAsync(prdid);
        return Json(new { Success = true, Data = items });
    }

    [HttpPost("/Mst_Product/SaveBOM")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBOM(string productCodeParent, List<string>? childProductCodes, List<decimal>? qtys)
    {
        try
        {
            var reqItems = new List<BomItemReq>();
            var count = childProductCodes?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                var c = childProductCodes![i]?.Trim() ?? "";
                if (string.IsNullOrEmpty(c)) continue;
                var q = (qtys != null && i < qtys.Count) ? qtys[i] : 1m;
                reqItems.Add(new BomItemReq { ProductCode = c, Qty = q });
            }
            await w5.SaveBomAsync(productCodeParent, reqItems, Actor());
            TempData["Success"] = $"Đã lưu định mức BOM cho '{productCodeParent}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(GetBOM), new { prdid = productCodeParent });
    }
}

/// <summary>Màn 6-10 W5: Cụm Popup/Modal tìm kiếm dùng chung (port 1:1 ModalCommon/*.cshtml).</summary>
public class TurboBWave5ModalCommonController(ITurboBWave5Service w5) : Controller
{
    /// <summary>Màn 6 W5: Tìm kiếm khách hàng (port 1:1 GetCustomerSearch.cshtml — Mst_Customer).</summary>
    [HttpGet("/ModalCommon/GetCustomerSearch")]
    [HttpPost("/ModalCommon/GetCustomerSearch")]
    public async Task<IActionResult> GetCustomerSearch(string? customerkey, string? format)
    {
        ViewBag.CustomerKey = customerkey ?? "";
        var items = await w5.SearchCustomersAsync(customerkey);
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
            return Json(new { Success = true, Items = items });
        return View("~/Views/ModalCommon/GetCustomerSearch.cshtml", items);
    }

    /// <summary>Màn 7 W5: Tìm kiếm kho xuất (port 1:1 GetInvOutSearch.cshtml — Mst_Inventory).</summary>
    [HttpGet("/ModalCommon/GetInvOutSearch")]
    [HttpPost("/ModalCommon/GetInvOutSearch")]
    public async Task<IActionResult> GetInvOutSearch(string? invoutSearch, string? selectid, string? format)
    {
        ViewBag.InvOutSearch = invoutSearch ?? "";
        ViewBag.SelectId = selectid ?? "InvCodeOut";
        var items = await w5.SearchInvOutWarehousesAsync(invoutSearch);
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
            return Json(new { Success = true, Items = items });
        return View("~/Views/ModalCommon/GetInvOutSearch.cshtml", items);
    }

    /// <summary>Màn 8 W5: Tìm kiếm loại xuất kho (port 1:1 GetInvOutTypeSearch.cshtml — Mst_InvOutType).</summary>
    [HttpGet("/ModalCommon/GetInvOutTypeSearch")]
    [HttpPost("/ModalCommon/GetInvOutTypeSearch")]
    public async Task<IActionResult> GetInvOutTypeSearch(string? keyword, string? format)
    {
        ViewBag.Keyword = keyword ?? "";
        var items = await w5.SearchInvOutTypesAsync(keyword);
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
            return Json(new { Success = true, Items = items });
        return View("~/Views/ModalCommon/GetInvOutTypeSearch.cshtml", items);
    }

    /// <summary>Màn 9 W5: Danh sách đơn vị tính quy đổi theo hàng hóa (port 1:1 GetLstUnitCodeByProduct.cshtml — Mst_ProductUI).</summary>
    [HttpGet("/ModalCommon/GetLstUnitCodeByProduct")]
    [HttpPost("/ModalCommon/GetLstUnitCodeByProduct")]
    public async Task<IActionResult> GetLstUnitCodeByProduct(string? productCode, string? format)
    {
        ViewBag.ProductCode = productCode ?? "";
        var items = await w5.GetLstUnitCodeByProductAsync(productCode);
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
            return Json(new { Success = true, Items = items });
        return View("~/Views/ModalCommon/GetLstUnitCodeByProduct.cshtml", items);
    }

    /// <summary>Màn 10 W5: Tìm kiếm hàng hóa không qua đơn hàng (port 1:1 GetProductSearch.cshtml — Mst_ProductUI).</summary>
    [HttpGet("/ModalCommon/GetProductSearch")]
    [HttpPost("/ModalCommon/GetProductSearch")]
    public async Task<IActionResult> GetProductSearch(string? productkey, string? productcodeuser, string? format)
    {
        ViewBag.ProductKey = productkey ?? "";
        var items = await w5.SearchProductsAsync(productkey, productcodeuser);
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
            return Json(new { Success = true, Items = items });
        return View("~/Views/ModalCommon/GetProductSearch.cshtml", items);
    }
}

/// <summary>Màn 11 W5: Import Excel chi tiết nhập kho thành phẩm (port 1:1 InvF_InventoryInFG/ImportExcel.cshtml — InvF_InventoryInFGDtl).</summary>
public class TurboBWave5InventoryInFGController(ITurboBWave5Service w5, ITurboBWave4Service w4) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/InvF_InventoryInFG/ImportExcel")]
    public async Task<IActionResult> ImportExcel(string? ifinvinfgno)
    {
        var docs = await w4.GetInventoryInFGsAsync();
        var targetNo = string.IsNullOrWhiteSpace(ifinvinfgno) ? (docs.FirstOrDefault()?.IF_InvInFGNo ?? "") : ifinvinfgno.Trim();
        var doc = string.IsNullOrEmpty(targetNo) ? null : await w4.GetInventoryInFGAsync(targetNo);
        ViewBag.Docs = docs;
        ViewBag.Parts = await w5.GetPartsAsync();
        ViewBag.IF_InvInFGNo = targetNo;
        var rows = (doc?.Details ?? []).Select(d => new ImportInFgRowResult
        {
            IF_InvInFGNo = d.IF_InvInFGNo,
            PartCode = d.PartCode,
            PartName = d.PartName ?? d.PartCode,
            Qty = d.Qty,
            ProductionDate = d.ProductionDate ?? DateTime.UtcNow.Date,
            FormInType = d.FormInType ?? "NHAP_TP",
            IF_InvInFGStatusDtl = d.IF_InvInFGStatusDtl ?? "PENDING"
        }).ToList();
        return View("~/Views/InvF_InventoryInFG/ImportExcel.cshtml", rows);
    }

    [HttpPost("/InvF_InventoryInFG/ImportExcel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportExcelPost(string? ifInvInFgNo, bool persistToDoc,
        List<string>? partCodes, List<decimal>? qtys, List<string>? productionDates)
    {
        var req = new ImportInFgBatchReq
        {
            IF_InvInFGNo = ifInvInFgNo,
            PersistToDoc = persistToDoc,
            Rows = []
        };
        var count = partCodes?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            req.Rows.Add(new ImportInFgRowReq
            {
                PartCode = partCodes![i] ?? "",
                Qty = (qtys != null && i < qtys.Count) ? qtys[i] : 0m,
                ProductionDate = (productionDates != null && i < productionDates.Count) ? productionDates[i] : null
            });
        }
        try
        {
            var imported = await w5.ImportExcelInFgAsync(req, Actor());
            TempData["Success"] = $"Đã import hợp lệ {imported.Count} dòng thành phẩm vào phiếu '{imported.FirstOrDefault()?.IF_InvInFGNo}'.";
            ViewBag.Docs = await w4.GetInventoryInFGsAsync();
            ViewBag.Parts = await w5.GetPartsAsync();
            ViewBag.IF_InvInFGNo = imported.FirstOrDefault()?.IF_InvInFGNo ?? ifInvInFgNo;
            return View("~/Views/InvF_InventoryInFG/ImportExcel.cshtml", imported);
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(ImportExcel), new { ifinvinfgno = ifInvInFgNo });
        }
    }
}

/// <summary>Màn 12 W5: Tính giá vốn hàng hóa theo kỳ &amp; kho (port 1:1 Inv_CostPriceHist/Inv_CostPriceHist_Calc.cshtml — Inv_CostPriceHist).</summary>
public class TurboBWave5CostPriceHistController(ITurboBWave5Service w5, IWmsService wms) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Inv_CostPriceHist/Inv_CostPriceHist_Calc")]
    public async Task<IActionResult> Inv_CostPriceHist_Calc(string? invCode, string? fromDate, string? toDate)
    {
        ViewBag.Inventories = await w5.SearchInvOutWarehousesAsync(null);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.History = await w5.GetCostPriceHistsAsync(invCode);
        ViewBag.InvCode = invCode ?? "I";
        ViewBag.FromDate = string.IsNullOrWhiteSpace(fromDate) ? DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd") : fromDate;
        ViewBag.ToDate = string.IsNullOrWhiteSpace(toDate) ? DateTime.UtcNow.ToString("yyyy-MM-dd") : toDate;
        return View("~/Views/Inv_CostPriceHist/Inv_CostPriceHist_Calc.cshtml", new List<CostPriceCalcRowDto>());
    }

    [HttpPost("/Inv_CostPriceHist/Inv_CostPriceHist_Calc")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inv_CostPriceHist_CalcPost(
        string invCode, string effectDTimeUTCFrom, string effectDTimeUTCTo,
        string? remark, bool flagAllProduct, List<string>? productCodes)
    {
        ViewBag.Inventories = await w5.SearchInvOutWarehousesAsync(null);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.History = await w5.GetCostPriceHistsAsync(invCode);
        ViewBag.InvCode = invCode;
        ViewBag.FromDate = effectDTimeUTCFrom;
        ViewBag.ToDate = effectDTimeUTCTo;
        ViewBag.Remark = remark;
        ViewBag.FlagAllProduct = flagAllProduct;
        try
        {
            var rows = await w5.CalcCostPriceHistAsync(new CostPriceCalcReq
            {
                InvCode = invCode,
                EffectDTimeUTCFrom = effectDTimeUTCFrom,
                EffectDTimeUTCTo = effectDTimeUTCTo,
                CalcPeriodName = remark,
                FlagAllProduct = flagAllProduct,
                ProductCodes = productCodes
            }, Actor());
            return View("~/Views/Inv_CostPriceHist/Inv_CostPriceHist_Calc.cshtml", rows);
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View("~/Views/Inv_CostPriceHist/Inv_CostPriceHist_Calc.cshtml", new List<CostPriceCalcRowDto>());
        }
    }

    [HttpPost("/Inv_CostPriceHist/SaveCalc")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCalc(string invCode, string effectDTimeUTCFrom, string effectDTimeUTCTo,
        string? remark, bool flagAllProduct, List<string>? productCodes, List<decimal>? upInvs, List<string>? selectedProductCodes)
    {
        try
        {
            var selectedSet = (selectedProductCodes ?? [])
                .Select(x => (x ?? "").Trim())
                .Where(x => x.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var items = new List<CostPriceSaveItemReq>();
            var count = productCodes?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                var pc = productCodes![i]?.Trim() ?? "";
                if (string.IsNullOrEmpty(pc)) continue;
                if (!selectedSet.Contains(pc)) continue;
                items.Add(new CostPriceSaveItemReq
                {
                    ProductCode = pc,
                    UPInv = (upInvs != null && i < upInvs.Count) ? upInvs[i] : 0m,
                    EffectDTimeUTC = effectDTimeUTCFrom,
                    InvCode = invCode,
                    Remark = remark
                });
            }
            var saved = await w5.SaveCostPriceHistCalcAsync(new CostPriceSaveReq
            {
                InvCode = invCode,
                EffectDTimeUTCFrom = effectDTimeUTCFrom,
                EffectDTimeUTCTo = effectDTimeUTCTo,
                Remark = remark,
                FlagAllProduct = flagAllProduct,
                Items = items
            }, Actor());
            TempData["Success"] = $"Đã lưu thành công {saved.Count} bản ghi giá vốn kỳ tính.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Inv_CostPriceHist_Calc), new { invCode, fromDate = effectDTimeUTCFrom, toDate = effectDTimeUTCTo });
    }
}
