using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC WAVE 8: LoadData, AdminBase, InvCusReturn/LoadProduct, InvIn/LoadQRCode,
//             SysGroup, MstUserMapInventory
// ═══════════════════════════════════════════════════════════════════════════

public class LoadDataController(IWave8Service w8) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index() => LoadMst_Province();

    /// <summary>Màn 1 Wave 8: Chi cục thuế theo Quận/Huyện (port 1:1 LoadMst_GovTaxID.cshtml — Mst_GovTaxID).</summary>
    [HttpGet]
    public async Task<IActionResult> LoadMst_GovTaxID(string? districtCode = null, string? provinceCode = null, string? keyword = null)
    {
        ViewBag.DistrictCode = districtCode ?? "";
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.Provinces = await w8.ListProvincesAsync(null, onlyActive: false);
        ViewBag.Districts = await w8.ListDistrictsAsync(provinceCode, null, onlyActive: false);
        ViewBag.Items = await w8.ListGovTaxIdsAsync(districtCode, provinceCode, keyword, onlyActive: false);
        return View("LoadMst_GovTaxID");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMst_GovTaxID(GovTaxIdInput input, bool isNew = true)
    {
        try
        {
            var saved = await w8.SaveGovTaxIdAsync(input, isNew, isPartialUpdate: !isNew, Actor());
            TempData["Success"] = $"Đã lưu cơ quan thuế '{saved.GovTaxId} — {saved.GovTaxName}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadMst_GovTaxID), new { districtCode = input.DistrictCode, provinceCode = input.ProvinceCode });
    }

    /// <summary>Màn 3 Wave 8: Danh sách đơn vị/tổ chức theo NetworkID (port 1:1 LoadMst_NNT.cshtml — Mst_NNT).</summary>
    [HttpGet]
    public async Task<IActionResult> LoadMst_NNT(string? networkId = null, string? keyword = null)
    {
        ViewBag.NetworkId = networkId ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.Items = await w8.ListNntsForDropdownAsync(networkId, keyword, onlyActive: false);
        return View("LoadMst_NNT");
    }

    /// <summary>Màn 4 Wave 8: Chọn phụ tùng dịch vụ / gói bảo dưỡng (port 1:1 LoadMst_PhuTung_SerPack.cshtml — Mst_Product).</summary>
    [HttpGet]
    public async Task<IActionResult> LoadMst_PhuTung_SerPack(string? keyword = null, int page = 1, int pageSize = 10)
    {
        ViewBag.Keyword = keyword ?? "";
        ViewBag.PageSize = pageSize;
        var res = await w8.SearchPhuTungSerPackPagedAsync(keyword, page, pageSize);
        return View("LoadMst_PhuTung_SerPack", res);
    }

    /// <summary>Màn 5 Wave 8: Danh mục Tỉnh / Thành phố (port 1:1 LoadMst_Province.cshtml — Mst_Province).</summary>
    [HttpGet]
    public async Task<IActionResult> LoadMst_Province(string? provinceCode = null, string? keyword = null)
    {
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.Items = await w8.ListProvincesAsync(keyword, onlyActive: false);
        return View("LoadMst_Province");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMst_Province(ProvinceInput input, bool isNew = true)
    {
        try
        {
            var saved = await w8.SaveProvinceAsync(input, isNew, isPartialUpdate: !isNew, Actor());
            TempData["Success"] = $"Đã lưu tỉnh/TP '{saved.ProvinceCode} — {saved.ProvinceName}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadMst_Province), new { provinceCode = input.ProvinceCode });
    }

    /// <summary>Màn 6 Wave 8: Danh mục Phường / Xã kiểm FK Tỉnh &amp; Huyện (port 1:1 LoadMst_Ward.cshtml — Mst_Ward).</summary>
    [HttpGet]
    public async Task<IActionResult> LoadMst_Ward(string? provinceCode = null, string? districtCode = null, string? wardCode = null, string? keyword = null)
    {
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.DistrictCode = districtCode ?? "";
        ViewBag.WardCode = wardCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.Provinces = await w8.ListProvincesAsync(null, onlyActive: false);
        ViewBag.Districts = await w8.ListDistrictsAsync(provinceCode, null, onlyActive: false);
        ViewBag.Items = await w8.ListWardsAsync(provinceCode, districtCode, keyword, onlyActive: false);
        return View("LoadMst_Ward");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMst_Ward(WardInput input, bool isNew = true)
    {
        try
        {
            var saved = await w8.SaveWardAsync(input, isNew, isPartialUpdate: !isNew, Actor());
            TempData["Success"] = $"Đã lưu phường/xã '{saved.WardCode} — {saved.WardName}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadMst_Ward), new { provinceCode = input.ProvinceCode, districtCode = input.DistrictCode, wardCode = input.WardCode });
    }
}

public class AdminBaseController(IWave8Service w8) : Controller
{
    public Task<IActionResult> Index() => LoadMst_GovTaxIDInSolution();

    /// <summary>Màn 2 Wave 8: Chi cục thuế trong Solution (port 1:1 LoadMst_GovTaxIDInSolution.cshtml — Mst_GovTaxID).</summary>
    [HttpGet]
    public async Task<IActionResult> LoadMst_GovTaxIDInSolution(string? districtCode = null, string? provinceCode = null, string? keyword = null)
    {
        ViewBag.DistrictCode = districtCode ?? "";
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.Provinces = await w8.ListProvincesAsync(null, onlyActive: true);
        ViewBag.Districts = await w8.ListDistrictsAsync(provinceCode, null, onlyActive: true);
        ViewBag.Items = await w8.ListGovTaxIdsAsync(districtCode, provinceCode, keyword, onlyActive: true);
        return View("LoadMst_GovTaxIDInSolution");
    }
}

public class Wave8InvHooksController(IWave8Service w8, IInvOperationsService inv, IWave2Service w2) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 7 Wave 8: Nạp lưới hàng hóa KH trả lại (port 1:1 LoadProduct.cshtml — InvF_InventoryCusReturnDtl).</summary>
    [HttpGet]
    [Route("InvCusReturn/LoadProduct/{id:int?}")]
    [Route("InvF_InventoryCusReturn/LoadProduct/{id:int?}")]
    public async Task<IActionResult> LoadProduct(int? id, string? keyword = null)
    {
        var (doc, rows, catalog) = await w8.LoadCusReturnProductsAsync(id, keyword);
        ViewBag.AllDocs = await w2.ListCusReturnsAsync(null, null, null);
        ViewBag.Rows = rows;
        ViewBag.Catalog = catalog;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvCusReturn/LoadProduct.cshtml", doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvCusReturn/LoadProductSave")]
    [Route("InvF_InventoryCusReturn/LoadProductSave")]
    public async Task<IActionResult> LoadProductSave(int cusReturnId, string? productCode, string? unitCode,
        decimal qty, string? invCodeInActual, decimal upCusReturn, decimal upCusReturnDesc, decimal vatRate = 10m, string? remark = null)
    {
        try
        {
            var (_, existingRows, _) = await w8.LoadCusReturnProductsAsync(cusReturnId, null);
            var list = existingRows.Select(r => new CusReturnLoadProductInput
            {
                ProductCode = r.ProductCodeRoot,
                UnitCode = r.UnitCode,
                Qty = r.Qty,
                InvCodeInActual = r.InvCodeInActual,
                UpCusReturn = r.UpCusReturn,
                UpCusReturnDesc = r.UpCusReturnDesc,
                VatRate = r.VatRate,
                Remark = r.Remark
            }).ToList();

            if (!string.IsNullOrWhiteSpace(productCode))
            {
                list.Add(new CusReturnLoadProductInput
                {
                    ProductCode = productCode.Trim(),
                    UnitCode = unitCode,
                    Qty = qty,
                    InvCodeInActual = invCodeInActual,
                    UpCusReturn = upCusReturn,
                    UpCusReturnDesc = upCusReturnDesc,
                    VatRate = vatRate,
                    Remark = remark
                });
            }
            await w8.SaveCusReturnLoadedProductsAsync(cusReturnId, list, Actor());
            TempData["Success"] = "Đã nạp danh sách hàng hóa vào phiếu KH trả hàng.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadProduct), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvCusReturn/LoadProductUpdateUnit")]
    [Route("InvF_InventoryCusReturn/LoadProductUpdateUnit")]
    public async Task<IActionResult> LoadProductUpdateUnit(int cusReturnId, int lineId, string unitCode)
    {
        try
        {
            var (_, existingRows, _) = await w8.LoadCusReturnProductsAsync(cusReturnId, null);
            var list = existingRows.Select(r => new CusReturnLoadProductInput
            {
                ProductCode = r.ProductCodeRoot,
                UnitCode = r.LineId == lineId && !string.IsNullOrWhiteSpace(unitCode) ? unitCode.Trim() : r.UnitCode,
                Qty = r.Qty,
                InvCodeInActual = r.InvCodeInActual,
                UpCusReturn = r.UpCusReturn,
                UpCusReturnDesc = r.UpCusReturnDesc,
                VatRate = r.VatRate,
                Remark = r.Remark
            }).ToList();
            await w8.SaveCusReturnLoadedProductsAsync(cusReturnId, list, Actor());
            TempData["Success"] = "Đã cập nhật đơn vị tính dòng hàng.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadProduct), new { id = cusReturnId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvCusReturn/LoadProductDeleteLine")]
    [Route("InvF_InventoryCusReturn/LoadProductDeleteLine")]
    public async Task<IActionResult> LoadProductDeleteLine(int cusReturnId, int lineId)
    {
        try
        {
            var (_, existingRows, _) = await w8.LoadCusReturnProductsAsync(cusReturnId, null);
            var list = existingRows.Where(r => r.LineId != lineId).Select(r => new CusReturnLoadProductInput
            {
                ProductCode = r.ProductCodeRoot,
                UnitCode = r.UnitCode,
                Qty = r.Qty,
                InvCodeInActual = r.InvCodeInActual,
                UpCusReturn = r.UpCusReturn,
                UpCusReturnDesc = r.UpCusReturnDesc,
                VatRate = r.VatRate,
                Remark = r.Remark
            }).ToList();
            await w8.SaveCusReturnLoadedProductsAsync(cusReturnId, list, Actor());
            TempData["Success"] = "Đã xóa dòng hàng hóa khỏi phiếu KH trả hàng.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadProduct), new { id = cusReturnId });
    }

    /// <summary>Màn 8 Wave 8: Nạp hàng loạt mã xác thực QR nhập kho (port 1:1 LoadQRCode.cshtml — InvF_InventoryInQR).</summary>
    [HttpGet]
    [Route("InvIn/LoadQRCode/{id:int?}")]
    [Route("InvF_InventoryIn/LoadQRCode/{id:int?}")]
    public async Task<IActionResult> LoadQRCode(int? id, string? keyword = null)
    {
        var (doc, rows) = await w8.LoadInvInQrCodesAsync(id, keyword);
        ViewBag.AllDocs = await inv.ListInvInAsync(null, null, null);
        ViewBag.Products = (await w8.SearchPhuTungSerPackPagedAsync(null, 1, 100)).Items;
        ViewBag.Rows = rows;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvIn/LoadQRCode.cshtml", doc);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvIn/BatchLoadQRCode")]
    [Route("InvF_InventoryIn/BatchLoadQRCode")]
    public async Task<IActionResult> BatchLoadQRCode(int docId, int? defaultProductId, string? rawText)
    {
        try
        {
            var added = await w8.BatchLoadQrCodesAsync(docId, defaultProductId, rawText, null, Actor());
            TempData["Success"] = $"Đã nạp thành công {added.Count} mã QR xác thực.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(LoadQRCode), new { id = docId });
    }
}

public class SysGroupController(IWave8Service w8) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index() => GetSysObject();

    /// <summary>Màn 9 Wave 8: Gán Menu - Button vào nhóm (port 1:1 GetSysObject.cshtml — Sys_Object / Sys_Access).</summary>
    [HttpGet]
    [Route("SysGroup/GetSysObject")]
    [Route("Sys_Group/GetSysObject")]
    public async Task<IActionResult> GetSysObject(string? groupCode = null, string? keyword = null)
    {
        var (group, visibleObjects, assignedCodes, allGroups) = await w8.GetSysGroupObjectsAsync(groupCode ?? "", keyword);
        ViewBag.Group = group;
        ViewBag.GroupCode = group?.GroupCode ?? groupCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.AllGroups = allGroups;
        ViewBag.AssignedCodes = assignedCodes;
        return View("GetSysObject", visibleObjects);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("SysGroup/SaveObjectInGroup")]
    [Route("Sys_Group/SaveObjectInGroup")]
    public async Task<IActionResult> SaveObjectInGroup(string groupCode, string? keyword,
        List<string>? selectedCodes, List<string>? visibleCodes, bool scoped = false)
    {
        try
        {
            var (total, funcs) = await w8.SaveSysGroupObjectsAsync(groupCode, selectedCodes ?? [], visibleCodes, scoped, Actor());
            TempData["Success"] = $"Đã lưu phân quyền nhóm '{groupCode}': {total} đối tượng (gồm {funcs} FUNC mở rộng từ MENU).";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(GetSysObject), new { groupCode, keyword });
    }

    /// <summary>Màn 10 Wave 8: Gán người dùng vào nhóm (port 1:1 GetSysUser.cshtml — Sys_UserInGroup).</summary>
    [HttpGet]
    [Route("SysGroup/GetSysUser")]
    [Route("Sys_Group/GetSysUser")]
    public async Task<IActionResult> GetSysUser(string? groupCode = null, string? keyword = null)
    {
        var (group, visibleUsers, assignedUserCodes, allGroups) = await w8.GetSysGroupUsersAsync(groupCode ?? "", keyword);
        ViewBag.Group = group;
        ViewBag.GroupCode = group?.GroupCode ?? groupCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.AllGroups = allGroups;
        ViewBag.AssignedUserCodes = assignedUserCodes;
        return View("GetSysUser", visibleUsers);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("SysGroup/SaveUserInGroup")]
    [Route("Sys_Group/SaveUserInGroup")]
    public async Task<IActionResult> SaveUserInGroup(string groupCode, string? keyword,
        List<string>? selectedUserCodes, List<string>? visibleCodes, bool scoped = false)
    {
        try
        {
            var total = await w8.SaveSysGroupUsersAsync(groupCode, selectedUserCodes ?? [], visibleCodes, scoped, Actor());
            TempData["Success"] = $"Đã lưu {total} người dùng vào nhóm '{groupCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(GetSysUser), new { groupCode, keyword });
    }
}

public class MstUserMapInventoryController(IWave8Service w8) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public Task<IActionResult> Index() => GetUserMapInventory();

    /// <summary>Màn 11 Wave 8: Phân quyền người dùng theo kho (port 1:1 GetUserMapInventory.cshtml — Mst_UserMapInventory).</summary>
    [HttpGet]
    [Route("MstUserMapInventory/GetUserMapInventory")]
    [Route("Mst_UserMapInventory/GetUserMapInventory")]
    public async Task<IActionResult> GetUserMapInventory(string? invCode = null, string? keyword = null)
    {
        var (wh, visibleUsers, mappings, allWarehouses) = await w8.GetUserMapInventoryAsync(invCode ?? "", keyword);
        ViewBag.Warehouse = wh;
        ViewBag.InvCode = wh?.Code ?? invCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        ViewBag.AllWarehouses = allWarehouses;
        ViewBag.Mappings = mappings;
        return View("GetUserMapInventory", visibleUsers);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("MstUserMapInventory/SaveUserMapInventory")]
    [Route("Mst_UserMapInventory/SaveUserMapInventory")]
    public async Task<IActionResult> SaveUserMapInventory(string invCode, string? keyword,
        List<string>? selectedUserCodes, List<string>? visibleCodes, string? remarkDefault, bool scoped = false)
    {
        try
        {
            var remarkClean = string.IsNullOrWhiteSpace(remarkDefault) ? null : remarkDefault.Trim();
            var rows = (selectedUserCodes ?? []).Select(uc => new UserMapInvSaveRow { UserCode = uc, Remark = remarkClean }).ToList();
            var total = await w8.SaveUserMapInventoryAsync(invCode, rows, visibleCodes, scoped, Actor());
            TempData["Success"] = $"Đã phân quyền {total} người dùng cho kho '{invCode}'.";
        }
        catch (SkycicBizException ex) { TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}"; }
        return RedirectToAction(nameof(GetUserMapInventory), new { invCode, keyword });
    }
}
