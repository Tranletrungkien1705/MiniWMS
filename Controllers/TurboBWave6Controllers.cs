using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 6 (12 MÀN HÌNH CANONICAL)
// Tách file TurboBWave6* + attribute routing hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>Màn 1 W6: Quản lý License &amp; Mẫu hóa đơn (port 1:1 Home/License.cshtml — Invoice_TempInvoice).</summary>
public class TurboBWave6HomeController(ITurboBWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Home/License")]
    public async Task<IActionResult> License(DateTime? fromdate, DateTime? todate, string? mst, int page = 1, int pageSize = 20)
    {
        var dto = await w6.GetLicenseDashboardAsync(fromdate, todate, mst, page, pageSize);
        return View("~/Views/Home/License.cshtml", dto);
    }

    [HttpPost("/Home/License/CreateTemp")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTemp(
        string? tInvoiceCode, string? mst, string? paymentMethodCode, string? invoiceType,
        string? tInvoiceName, string? formNo, string? sign, int startInvoiceNo = 1,
        int endInvoiceNo = 100, int qtyUsed = 0, string? remark = null, bool flagActive = true)
    {
        try
        {
            var created = await w6.CreateTempInvoiceAsync(new InvoiceTempInvoiceCreateReq
            {
                TInvoiceCode = tInvoiceCode,
                MST = mst,
                PaymentMethodCode = paymentMethodCode,
                InvoiceType = invoiceType,
                TInvoiceName = tInvoiceName,
                FormNo = formNo,
                Sign = sign,
                StartInvoiceNo = startInvoiceNo,
                EndInvoiceNo = endInvoiceNo,
                QtyUsed = qtyUsed,
                Remark = remark,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã thêm mẫu hóa đơn '{created.TInvoiceCode}' ({created.FormNo}/{created.Sign}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(License));
    }

    [HttpPost("/Home/License/Buy")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Buy(string? mst, string? nntName, int initAccountQty = 1, int pack200Qty = 1, int pack500Qty = 0, int pack1000Qty = 0)
    {
        try
        {
            var res = await w6.BuyInvoiceLicenseAsync(new BuyInvoiceLicenseReq
            {
                Mst = mst,
                NntName = nntName,
                InitAccountQty = initAccountQty,
                Pack200Qty = pack200Qty,
                Pack500Qty = pack500Qty,
                Pack1000Qty = pack1000Qty
            }, Actor());
            TempData["Success"] = $"Mua License '{res.License.LicenseKey}' thành công (+{res.QtyInvoices} hóa đơn).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(License));
    }
}

/// <summary>Màn 2 &amp; 3 W6: Phiếu khách hàng trả hàng — Info &amp; LoadLot.</summary>
public class TurboBWave6CusReturnController(ITurboBWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/InvF_InventoryCusReturn/Info_InvF_InventoryCusReturn")]
    public async Task<IActionResult> Info(string? if_invcusreturnno, string? mode)
    {
        var createNew = string.Equals(mode, "create", StringComparison.OrdinalIgnoreCase)
            || (HttpContext?.Request.Query.ContainsKey("if_invcusreturnno") == true && string.IsNullOrWhiteSpace(if_invcusreturnno));
        var dto = await w6.GetCusReturnInfoAsync(if_invcusreturnno, createNew);
        return View("~/Views/InvF_InventoryCusReturn/Info_InvF_InventoryCusReturn.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryCusReturn/Info_InvF_InventoryCusReturn")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInfo(
        string? IF_InvCusReturnNo, string? InvInType, string CustomerCode, string InvCodeIn,
        string? InvoiceNo, string? RefNo, string? RefNoSys, string? RefType, string? Remark)
    {
        try
        {
            var saved = await w6.SaveCusReturnInfoAsync(new CusReturnInfoSaveReq
            {
                IF_InvCusReturnNo = IF_InvCusReturnNo,
                InvInType = InvInType,
                CustomerCode = CustomerCode,
                InvCodeIn = InvCodeIn,
                InvoiceNo = InvoiceNo,
                RefNo = RefNo,
                RefNoSys = RefNoSys,
                RefType = RefType,
                Remark = Remark
            }, Actor());
            TempData["Success"] = $"Đã lưu thông tin phiếu KH trả hàng '{saved.Code}'.";
            return RedirectToAction(nameof(Info), new { if_invcusreturnno = saved.Code });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(Info), new { if_invcusreturnno = IF_InvCusReturnNo });
        }
    }

    [HttpGet("/InvF_InventoryCusReturn/LoadLot")]
    public async Task<IActionResult> LoadLot(string? if_invcusreturnno, string? productCode)
    {
        var rows = await w6.GetCusReturnLotsAsync(if_invcusreturnno, productCode);
        ViewBag.IfInvCusReturnNo = if_invcusreturnno ?? "";
        ViewBag.ProductCode = productCode ?? "";
        var info = await w6.GetCusReturnInfoAsync(if_invcusreturnno);
        ViewBag.Docs = info.AllDocs;
        return View("~/Views/InvF_InventoryCusReturn/LoadLot.cshtml", rows);
    }

    [HttpPost("/InvF_InventoryCusReturn/LoadLot")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLot(
        string if_invcusreturnno, List<string> productCodes, List<string> productLotNos,
        List<string> productionDates, List<string> expiredDates, List<string> invCodeInActuals, List<decimal> qtys)
    {
        try
        {
            var lots = new List<CusReturnLotInputItem>();
            for (int i = 0; i < (productCodes?.Count ?? 0); i++)
            {
                var pc = productCodes![i]?.Trim() ?? "";
                var lot = (productLotNos != null && i < productLotNos.Count) ? (productLotNos[i]?.Trim() ?? "") : "";
                if (string.IsNullOrEmpty(pc) && string.IsNullOrEmpty(lot)) continue;
                lots.Add(new CusReturnLotInputItem
                {
                    ProductCode = pc,
                    ProductLotNo = lot,
                    ProductionDate = (productionDates != null && i < productionDates.Count) ? productionDates[i] : null,
                    ExpiredDate = (expiredDates != null && i < expiredDates.Count) ? expiredDates[i] : null,
                    InvCodeInActual = (invCodeInActuals != null && i < invCodeInActuals.Count) ? invCodeInActuals[i] : null,
                    Qty = (qtys != null && i < qtys.Count) ? qtys[i] : 0m
                });
            }
            var saved = await w6.SaveCusReturnLotsAsync(new SaveCusReturnLotsReq
            {
                IF_InvCusReturnNo = if_invcusreturnno,
                Lots = lots
            }, Actor());
            TempData["Success"] = $"Đã cập nhật {saved.Count} dòng Lô hàng cho phiếu '{if_invcusreturnno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadLot), new { if_invcusreturnno });
    }
}

/// <summary>Màn 4 W6: Bảng chi tiết xuất chéo kho (port 1:1 InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross.cshtml).</summary>
public class TurboBWave6InvOutController(ITurboBWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross")]
    public async Task<IActionResult> LoadExportCrossTable(string? if_invoutno)
    {
        var dto = await w6.GetExportCrossTableAsync(if_invoutno);
        return View("~/Views/InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExportCrossLine(
        string if_invoutno, string productCode, int qty, decimal? upOut, decimal? valOutDesc, string? invCodeOutActual, string? remark)
    {
        try
        {
            await w6.SaveExportCrossLineAsync(new SaveExportCrossLineReq
            {
                IF_InvOutNo = if_invoutno,
                ProductCode = productCode,
                Qty = qty,
                UPOut = upOut,
                ValOutDesc = valOutDesc,
                InvCodeOutActual = invCodeOutActual,
                Remark = remark
            }, Actor());
            TempData["Success"] = $"Đã cập nhật dòng xuất chéo '{productCode}' trên phiếu '{if_invoutno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadExportCrossTable), new { if_invoutno });
    }
}

/// <summary>Màn 5 W6: Tải bảng hàng hóa đa cấp ĐVT (port 1:1 Mst_Product/LoadData.cshtml — Mst_ProductUI).</summary>
public class TurboBWave6ProductController(ITurboBWave6Service w6) : Controller
{
    [HttpGet("/Mst_Product/LoadData")]
    [HttpPost("/Mst_Product/LoadData")]
    public async Task<IActionResult> LoadData(string? prcode, string? q)
    {
        var groups = await w6.LoadProductHierarchyAsync(prcode, q);
        ViewBag.PrCode = prcode ?? "";
        ViewBag.Query = q ?? "";
        return View("~/Views/Mst_Product/LoadData.cshtml", groups);
    }
}

/// <summary>Màn 7 W6: Tải danh sách khách hàng đại lý theo MST (port 1:1 Sys_User/LoadMst_Customer.cshtml).</summary>
public class TurboBWave6SysUserController(ITurboBWave6Service w6) : Controller
{
    [HttpGet("/Sys_User/LoadMst_Customer")]
    [HttpPost("/Sys_User/LoadMst_Customer")]
    public async Task<IActionResult> LoadMst_Customer(string? mst, string? q, bool dealerOnly = true)
    {
        var rows = await w6.LoadCustomersByMstAsync(mst, dealerOnly, q);
        ViewBag.Mst = mst ?? "";
        ViewBag.Query = q ?? "";
        ViewBag.DealerOnly = dealerOnly;
        return View("~/Views/Sys_User/LoadMst_Customer.cshtml", rows);
    }
}

/// <summary>Màn 6, 8, 9, 10, 12 W6: LoadData (Area, CustomerGroup, CustomerSource, District, GovIDType).</summary>
public class TurboBWave6LoadDataController(ITurboBWave6Service w6) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    // Màn 6: LoadMst_Area
    [HttpGet("/LoadData/LoadMst_Area")]
    public async Task<IActionResult> LoadMst_Area(string? q, string? areaCode, string? customerCodeSys)
    {
        var tree = await w6.GetAreaTreeAsync(q, areaCode, customerCodeSys);
        ViewBag.Query = q ?? "";
        ViewBag.AreaCode = areaCode ?? "";
        return View("~/Views/LoadData/LoadMst_Area.cshtml", tree);
    }

    [HttpPost("/LoadData/LoadMst_Area")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateArea(string? areaCode, string? areaCodeParent, string areaName, string? areaDesc, bool flagActive = true)
    {
        try
        {
            var created = await w6.CreateAreaAsync(new MstAreaCreateReq
            {
                AreaCode = areaCode,
                AreaCodeParent = areaCodeParent,
                AreaName = areaName,
                AreaDesc = areaDesc,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã tạo khu vực '{created.AreaCode} — {created.AreaName}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadMst_Area));
    }

    // Màn 8: LoadMst_CustomerGroup
    [HttpGet("/LoadData/LoadMst_CustomerGroup")]
    public async Task<IActionResult> LoadMst_CustomerGroup(string? q, string? customerGrpCode)
    {
        var list = await w6.GetCustomerGroupsAsync(q);
        ViewBag.Query = q ?? "";
        ViewBag.CustomerGrpCode = customerGrpCode ?? "";
        return View("~/Views/LoadData/LoadMst_CustomerGroup.cshtml", list);
    }

    [HttpPost("/LoadData/LoadMst_CustomerGroup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCustomerGroup(string? customerGrpCode, string? customerGrpCodeParent, string customerGrpName, string? customerGrpDesc, bool flagActive = true)
    {
        try
        {
            var created = await w6.CreateCustomerGroupAsync(new MstCustomerGroupCreateReq
            {
                CustomerGrpCode = customerGrpCode,
                CustomerGrpCodeParent = customerGrpCodeParent,
                CustomerGrpName = customerGrpName,
                CustomerGrpDesc = customerGrpDesc,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã tạo nhóm khách hàng '{created.CustomerGrpCode} — {created.CustomerGrpName}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadMst_CustomerGroup));
    }

    // Màn 9: LoadMst_CustomerSource
    [HttpGet("/LoadData/LoadMst_CustomerSource")]
    public async Task<IActionResult> LoadMst_CustomerSource(string? q, string? customerSourceNameActual)
    {
        var list = await w6.GetCustomerSourcesAsync(q);
        ViewBag.Query = q ?? "";
        ViewBag.CustomerSourceNameActual = customerSourceNameActual ?? "";
        return View("~/Views/LoadData/LoadMst_CustomerSource.cshtml", list);
    }

    [HttpPost("/LoadData/LoadMst_CustomerSource")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCustomerSource(string? customerSourceCode, string? customerSourceCodeParent, string customerSourceName, string? customerSourceDesc, bool flagActive = true)
    {
        try
        {
            var created = await w6.CreateCustomerSourceAsync(new MstCustomerSourceCreateReq
            {
                CustomerSourceCode = customerSourceCode,
                CustomerSourceCodeParent = customerSourceCodeParent,
                CustomerSourceName = customerSourceName,
                CustomerSourceDesc = customerSourceDesc,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã tạo nguồn khách hàng '{created.CustomerSourceCode} — {created.CustomerSourceName}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadMst_CustomerSource));
    }

    // Màn 10: LoadMst_District (trả [] khi provinceCode rỗng)
    [HttpGet("/LoadData/LoadMst_District")]
    [HttpPost("/LoadData/LoadMst_District")]
    public async Task<IActionResult> LoadMst_District(string? provinceCode, string? districtCode)
    {
        var districts = await w6.LoadDistrictsByProvinceAsync(provinceCode);
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.DistrictCode = districtCode ?? "";
        ViewBag.Provinces = await w6.GetProvincesAsync();
        return View("~/Views/LoadData/LoadMst_District.cshtml", districts);
    }

    // Màn 12: LoadMst_GovIDType
    [HttpGet("/LoadData/LoadMst_GovIDType")]
    public async Task<IActionResult> LoadMst_GovIDType(string? q, string? govIDType)
    {
        var list = await w6.LoadGovIdTypesAsync(q);
        ViewBag.Query = q ?? "";
        ViewBag.GovIDType = govIDType ?? "";
        return View("~/Views/LoadData/LoadMst_GovIDType.cshtml", list);
    }

    [HttpPost("/LoadData/LoadMst_GovIDType")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGovIDType(string govIDType, string govIDTypeName, string? remark, bool flagActive = true)
    {
        try
        {
            var created = await w6.CreateGovIdTypeAsync(new MstGovIdTypeCreateReq
            {
                GovIDType = govIDType,
                GovIDTypeName = govIDTypeName,
                Remark = remark,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã tạo loại giấy tờ '{created.GovIDType} — {created.GovIDTypeName}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LoadMst_GovIDType));
    }
}

/// <summary>Màn 11 W6: LoadMst_DistrictInSolution (port 1:1 AdminBase/LoadMst_DistrictInSolution.cshtml — trả [] khi provinceCode rỗng).</summary>
public class TurboBWave6AdminBaseController(ITurboBWave6Service w6) : Controller
{
    [HttpGet("/AdminBase/LoadMst_DistrictInSolution")]
    [HttpPost("/AdminBase/LoadMst_DistrictInSolution")]
    public async Task<IActionResult> LoadMst_DistrictInSolution(string? provinceCode)
    {
        var districts = await w6.LoadDistrictsByProvinceAsync(provinceCode);
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.Provinces = await w6.GetProvincesAsync();
        return View("~/Views/AdminBase/LoadMst_DistrictInSolution.cshtml", districts);
    }
}
