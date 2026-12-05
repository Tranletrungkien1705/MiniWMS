using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC WAVE 9: 12 MÀN HÌNH PORT 1:1 TỪ 2020.3.SKYCIC.INVENTORY (DEV/V10)
// ═══════════════════════════════════════════════════════════════════════════

public class Wave9AccountController(IWave9Service w9, IWave7Service w7) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 1 Wave 9: Đăng nhập hệ thống (port 1:1 Account/Login.cshtml — Sys_User).</summary>
    [HttpGet]
    [Route("Account/Login")]
    public async Task<IActionResult> Login(string? redirectUrl = null)
    {
        ViewBag.RedirectUrl = string.IsNullOrWhiteSpace(redirectUrl) ? "/" : redirectUrl;
        ViewBag.Users = await w7.ListUsersAsync();
        return View("~/Views/Account/Login.cshtml");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("Account/Login")]
    public async Task<IActionResult> LoginPost(LoginInput input)
    {
        try
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var res = await w9.LoginAsync(input, ip);
            TempData["Success"] = $"Đăng nhập thành công: '{res.UserCode}' ({res.UserName}).";
            return RedirectToAction(nameof(Login), new { redirectUrl = res.RedirectUrl });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Login), new { redirectUrl = input.RedirectUrl });
        }
    }

    /// <summary>Màn 2 Wave 9: Đặt lại mật khẩu (port 1:1 Account/Reset.cshtml — Sys_User).</summary>
    [HttpGet]
    [Route("Account/Reset")]
    public async Task<IActionResult> Reset(string? userCode = null)
    {
        ViewBag.UserCode = userCode ?? "";
        ViewBag.Users = await w7.ListUsersAsync();
        return View("~/Views/Account/Reset.cshtml");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("Account/Reset")]
    public async Task<IActionResult> ResetPost(ResetPasswordInput input)
    {
        try
        {
            var user = await w9.ResetPasswordAsync(input, Actor());
            TempData["Success"] = $"Đã đặt lại mật khẩu cho tài khoản '{user.UserCode}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Reset), new { userCode = input.UserCode });
    }
}

public class Wave9CusReturnController(IWave9Service w9, IWave2Service w2) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 3 Wave 9: Nạp Serial hàng hóa KH trả lại (port 1:1 InvF_InventoryCusReturn/LoadSerial.cshtml — InvF_InventoryCusReturnInstSerial).</summary>
    [HttpGet]
    [Route("InvCusReturn/LoadSerial/{id:int?}")]
    [Route("InvF_InventoryCusReturn/LoadSerial/{id:int?}")]
    public async Task<IActionResult> LoadSerial(int? id, int? productId = null, string? keyword = null)
    {
        var (doc, serials, candidates) = await w9.LoadCusReturnSerialsAsync(id, productId, keyword);
        ViewBag.AllDocs = await w2.ListCusReturnsAsync(null, null, null);
        ViewBag.Serials = serials;
        ViewBag.Candidates = candidates;
        ViewBag.ProductId = productId;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvCusReturn/LoadSerial.cshtml", doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvCusReturn/LoadSerialSave")]
    [Route("InvF_InventoryCusReturn/LoadSerialSave")]
    public async Task<IActionResult> LoadSerialSave(int cusReturnId, int productId, string? serialNosRaw, string? invCodeInActual, string? productLotNo)
    {
        try
        {
            var lines = (serialNosRaw ?? "")
                .Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(sn => new CusReturnSerialRowInput
                {
                    ProductId = productId,
                    SerialNo = sn,
                    InvCodeInActual = invCodeInActual,
                    ProductLotNo = productLotNo
                })
                .ToList();
            var added = await w9.BatchLoadCusReturnSerialsAsync(cusReturnId, lines, Actor());
            TempData["Success"] = $"Đã nạp {added.Count} Serial vào phiếu KH trả hàng.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadSerial), new { id = cusReturnId });
    }
}

public class Wave9AuditController(IWave9Service w9, IWave3Service w3, IWmsService wms) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 4 Wave 9: Danh sách Lô tồn chưa kiểm kê (port 1:1 InvFInvAudit/LoNoKK.cshtml — Inv_InventoryBalanceLot).</summary>
    [HttpGet]
    [Route("InvAudit/LoNoKK/{id:int?}")]
    [Route("InvFInvAudit/LoNoKK/{id:int?}")]
    public async Task<IActionResult> LoNoKK(int? id, int? productId = null, string? keyword = null)
    {
        var (audit, unaudited, existingLots) = await w9.ListBalanceLotsNoKkAsync(id, productId, keyword);
        ViewBag.AllAudits = await w3.ListAuditsAsync(null, null, null);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.UnauditedLots = unaudited;
        ViewBag.ExistingLots = existingLots;
        ViewBag.ProductId = productId;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvAudit/LoNoKK.cshtml", audit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvAudit/AddLoNoKK")]
    [Route("InvFInvAudit/AddLoNoKK")]
    public async Task<IActionResult> AddLoNoKK(int auditId, int[]? balanceLotIds)
    {
        try
        {
            var added = await w9.AddBalanceLotsToAuditAsync(auditId, balanceLotIds ?? [], Actor());
            TempData["Success"] = $"Đã bổ sung {added.Count} Lô chưa kiểm kê vào phiếu kiểm kê.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoNoKK), new { id = auditId });
    }

    /// <summary>Màn 5 Wave 9: Danh sách hàng hóa kiểm kê (port 1:1 InvFInvAudit/LstProduct.cshtml — InvF_InvAuditDtl).</summary>
    [HttpGet]
    [Route("InvAudit/LstProduct/{id:int?}")]
    [Route("InvFInvAudit/LstProduct/{id:int?}")]
    public async Task<IActionResult> LstProduct(int? id, string? keyword = null)
    {
        var (audit, lines) = await w9.ListAuditProductsAsync(id, keyword);
        ViewBag.AllAudits = await w3.ListAuditsAsync(null, null, null);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Audit = audit;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvAudit/LstProduct.cshtml", lines);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvAudit/SaveLstProduct")]
    [Route("InvFInvAudit/SaveLstProduct")]
    public async Task<IActionResult> SaveLstProduct(int auditId, int[]? lineId, int[]? productId, string[]? invCodeActual,
        decimal[]? qtyActual, int[]? checkedLineIds, int[]? visibleLineIds, bool scoped = false)
    {
        try
        {
            var checkedSet = (checkedLineIds ?? []).ToHashSet();
            var rows = new List<AuditProductQuickRowInput>();
            var len = productId?.Length ?? 0;
            for (int i = 0; i < len; i++)
            {
                var lid = (lineId != null && i < lineId.Length && lineId[i] > 0) ? lineId[i] : (int?)null;
                rows.Add(new AuditProductQuickRowInput
                {
                    LineId = lid,
                    ProductId = productId![i],
                    InvCodeActual = invCodeActual != null && i < invCodeActual.Length ? invCodeActual[i] : null,
                    QtyActual = qtyActual != null && i < qtyActual.Length ? qtyActual[i] : 0m,
                    FlagAudit = lid.HasValue && checkedSet.Contains(lid.Value)
                });
            }
            var total = await w9.QuickSaveAuditProductsAsync(auditId, rows, visibleLineIds?.ToList(), scoped, Actor());
            TempData["Success"] = $"Đã cập nhật danh sách hàng kiểm kê ({total} dòng).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LstProduct), new { id = auditId });
    }

    /// <summary>Màn 6 Wave 9: Danh sách hàng hóa ĐÃ kiểm kê (port 1:1 InvFInvAudit/LstProductDaKiem.cshtml — InvF_InvAuditDtl).</summary>
    [HttpGet]
    [Route("InvAudit/LstProductDaKiem/{id:int?}")]
    [Route("InvFInvAudit/LstProductDaKiem/{id:int?}")]
    public async Task<IActionResult> LstProductDaKiem(int? id, string? keyword = null)
    {
        var (audit, lines) = await w9.ListAuditProductsCheckedAsync(id, keyword);
        ViewBag.AllAudits = await w3.ListAuditsAsync(null, null, null);
        ViewBag.Audit = audit;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvAudit/LstProductDaKiem.cshtml", lines);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvAudit/UpdateDaKiem")]
    [Route("InvFInvAudit/UpdateDaKiem")]
    public async Task<IActionResult> UpdateDaKiem(int auditId, int lineId, bool flagAudit, decimal qtyActual, decimal? upAudit, decimal? vatRate)
    {
        try
        {
            await w9.UpdateAuditLineCheckedAsync(auditId, lineId, flagAudit, qtyActual, upAudit, vatRate, Actor());
            TempData["Success"] = $"Đã cập nhật dòng hàng đã kiểm #{lineId}.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LstProductDaKiem), new { id = auditId });
    }
}

public class Wave9CustomerController(IWave9Service w9, IWave2Service w2) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 7 Wave 9: Thông tin chính Khách hàng / NCC (port 1:1 Mst_Customer/MainInformation.cshtml — Mst_Customer).</summary>
    [HttpGet]
    [Route("Customer/MainInformation")]
    [Route("Mst_Customer/MainInformation")]
    public async Task<IActionResult> MainInformation(string? customerCode = null, bool isNew = false)
    {
        var (cust, cTypes, gTypes, provs, dists, wards, areas) = await w9.GetCustomerMainInfoAsync(isNew ? null : customerCode);
        var paged = await w2.SearchCustomersAsync(new CustomerFilter { PageSize = 100 });
        ViewBag.AllCustomers = paged.Items;
        ViewBag.CustomerTypes = cTypes;
        ViewBag.GovIdTypes = gTypes;
        ViewBag.Provinces = provs;
        ViewBag.Districts = dists;
        ViewBag.Wards = wards;
        ViewBag.CustomerAreas = areas;
        ViewBag.IsNew = isNew;
        return View("~/Views/Customer/MainInformation.cshtml", isNew ? new Customer() : (cust ?? new Customer()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("Customer/SaveMainInformation")]
    [Route("Mst_Customer/SaveMainInformation")]
    public async Task<IActionResult> SaveMainInformation(CustomerMainInfoInput input, bool isNew = false)
    {
        try
        {
            var saved = await w9.SaveCustomerMainInfoAsync(input, isNew, isPartialUpdate: false, Actor());
            TempData["Success"] = $"Đã lưu thông tin chính khách hàng '{saved.CustomerCode} — {saved.CustomerName}'.";
            return RedirectToAction(nameof(MainInformation), new { customerCode = saved.CustomerCode });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(MainInformation), new { customerCode = input.CustomerCode, isNew });
        }
    }
}

public class Wave9ProductController(IWave9Service w9) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 8 Wave 9: Thành phần / Định mức nguyên liệu BOM (port 1:1 Mst_Product/ProductIngredient.cshtml — Prd_BOM).</summary>
    [HttpGet]
    [Route("Product/ProductIngredient")]
    [Route("Mst_Product/ProductIngredient")]
    public async Task<IActionResult> ProductIngredient(string? productCode = null, string? keyword = null)
    {
        var (parent, ingredients, catalog) = await w9.GetProductIngredientsAsync(productCode, keyword);
        ViewBag.Parent = parent;
        ViewBag.Catalog = catalog;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/Product/ProductIngredient.cshtml", ingredients);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("Product/SaveIngredient")]
    [Route("Mst_Product/SaveIngredient")]
    public async Task<IActionResult> SaveIngredient(string productCodeParent, string? addProductCode, decimal addQty = 1m,
        string[]? itemCodes = null, decimal[]? itemQtys = null, string[]? visibleCodes = null, string[]? removeCodes = null, bool scoped = false)
    {
        try
        {
            var removeSet = (removeCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var rows = new List<PrdBomRowInput>();
            var len = itemCodes?.Length ?? 0;
            for (int i = 0; i < len; i++)
            {
                var code = itemCodes![i]?.Trim();
                if (string.IsNullOrWhiteSpace(code) || removeSet.Contains(code)) continue;
                rows.Add(new PrdBomRowInput
                {
                    ProductCode = code,
                    Qty = itemQtys != null && i < itemQtys.Length ? itemQtys[i] : 1m,
                    FlagActive = true
                });
            }
            if (!string.IsNullOrWhiteSpace(addProductCode))
            {
                rows.Add(new PrdBomRowInput { ProductCode = addProductCode.Trim(), Qty = addQty > 0 ? addQty : 1m, FlagActive = true });
            }
            var saved = await w9.SaveProductIngredientsAsync(productCodeParent, rows, visibleCodes?.ToList(), scoped, Actor());
            TempData["Success"] = $"Đã cập nhật {saved.Count} thành phần định mức cho '{productCodeParent}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ProductIngredient), new { productCode = productCodeParent });
    }
}

public class InvInventorySecretController(IWave9Service w9) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index(bool? flagUsed = null, bool? flagMap = null, string? genTimesNo = null, string? keyword = null, int page = 1, int recordcount = 10)
        => RecordCount(flagUsed, flagMap, genTimesNo, keyword, page, recordcount);

    /// <summary>Màn 9 Wave 9: Quản lý &amp; đếm tem bí mật QR (port 1:1 Inv_InventorySecret/RecordCount.cshtml — Inv_InventorySecret).</summary>
    [HttpGet]
    [Route("InvInventorySecret/RecordCount")]
    [Route("Inv_InventorySecret/RecordCount")]
    public async Task<IActionResult> RecordCount(bool? flagUsed = null, bool? flagMap = null, string? genTimesNo = null,
        string? keyword = null, int page = 1, int recordcount = 10)
    {
        var res = await w9.SearchInventorySecretsPagedAsync(flagUsed, flagMap, genTimesNo, keyword, page, recordcount);
        ViewBag.FlagUsed = flagUsed;
        ViewBag.FlagMap = flagMap;
        ViewBag.GenTimesNo = genTimesNo ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.RecordCount = recordcount;
        return View("~/Views/InvInventorySecret/RecordCount.cshtml", res);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvInventorySecret/Generate")]
    [Route("Inv_InventorySecret/Generate")]
    public async Task<IActionResult> Generate(int qty = 5, string? genTimesNo = null, string? mst = null, string? remark = null)
    {
        try
        {
            var added = await w9.GenerateSecretsAsync(qty, genTimesNo, mst, remark, Actor());
            TempData["Success"] = $"Đã sinh thành công {added.Count} tem bí mật QR.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(RecordCount));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvInventorySecret/MarkUsed")]
    [Route("Inv_InventorySecret/MarkUsed")]
    public async Task<IActionResult> MarkUsed(string[]? serialNos, bool flagUsed = true)
    {
        try
        {
            var cnt = await w9.MarkSecretsUsedAsync(serialNos?.ToList() ?? [], flagUsed, Actor());
            TempData["Success"] = $"Đã cập nhật trạng thái sử dụng cho {cnt} tem bí mật.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(RecordCount));
    }
}

public class Wave9ReportController(IWave9Service w9, IWmsService wms) : Controller
{
    /// <summary>Màn 10 Wave 9: Báo cáo tồn kho theo Serial (port 1:1 Reports/RptInv_BalanceSerial.cshtml — Inv_InventoryBalanceSerial).</summary>
    [HttpGet]
    [Route("Report/RptInv_BalanceSerial")]
    [Route("Reports/RptInv_BalanceSerial")]
    public async Task<IActionResult> RptInv_BalanceSerial(string? partCode = null, string? invCode = null, string? status = null,
        bool? flagNg = null, string? keyword = null, int page = 1, int pageSize = 20)
    {
        var res = await w9.GetBalanceSerialReportPagedAsync(partCode, invCode, status, flagNg, keyword, page, pageSize);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.PartCode = partCode ?? "";
        ViewBag.InvCode = invCode ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.FlagNg = flagNg;
        ViewBag.Keyword = keyword ?? "";
        ViewBag.PageSize = pageSize;
        return View("~/Views/Report/RptInv_BalanceSerial.cshtml", res);
    }

    /// <summary>Màn 11 Wave 9: Báo cáo Xuất-Nhập-Tồn theo tháng (port 1:1 Reports/RptInv_InventoryBalanceMonth.cshtml — Rpt_InvInventoryBalanceMonth).</summary>
    [HttpGet]
    [Route("Report/RptInv_InventoryBalanceMonth")]
    [Route("Reports/RptInv_InventoryBalanceMonth")]
    public async Task<IActionResult> RptInv_InventoryBalanceMonth(string? fromMonth = null, string? toMonth = null,
        string? invCode = null, string? partCode = null, string? keyword = null, int page = 1, int pageSize = 20)
    {
        var fm = string.IsNullOrWhiteSpace(fromMonth) ? DateTime.Today.ToString("yyyy-MM") : fromMonth;
        var tm = string.IsNullOrWhiteSpace(toMonth) ? fm : toMonth;
        var res = await w9.GetInventoryBalanceMonthPagedAsync(fm, tm, invCode, partCode, keyword, page, pageSize);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.FromMonth = fm;
        ViewBag.ToMonth = tm;
        ViewBag.InvCode = invCode ?? "";
        ViewBag.PartCode = partCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.PageSize = pageSize;
        return View("~/Views/Report/RptInv_InventoryBalanceMonth.cshtml", res);
    }

    /// <summary>Màn 12 Wave 9: Báo cáo tổng hợp nhập kho thành phẩm FG (port 1:1 Reports/RptInvF_InventoryInFGSum.cshtml — Rpt_InvFInventoryInFGSum).</summary>
    [HttpGet]
    [Route("Report/RptInvF_InventoryInFGSum")]
    [Route("Reports/RptInvF_InventoryInFGSum")]
    public async Task<IActionResult> RptInvF_InventoryInFGSum(DateTime? fromDate = null, DateTime? toDate = null,
        string? partCode = null, string? invCode = null, string? keyword = null, int page = 1, int pageSize = 20)
    {
        var res = await w9.GetInventoryInFgSumPagedAsync(fromDate, toDate, partCode, invCode, keyword, page, pageSize);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd") ?? "";
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd") ?? "";
        ViewBag.PartCode = partCode ?? "";
        ViewBag.InvCode = invCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.PageSize = pageSize;
        return View("~/Views/Report/RptInvF_InventoryInFGSum.cshtml", res);
    }
}
