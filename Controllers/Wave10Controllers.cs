using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC WAVE 10 FINAL-A: 10 MÀN HÌNH PORT 1:1 TỪ 2020.3.SKYCIC.INVENTORY
// ═══════════════════════════════════════════════════════════════════════════

public class Wave10InvInController(IWave10Service w10, IInvOperationsService inv, IWmsService wms) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 1 Wave 10: Danh sách hàng hóa xác thực QR nhập kho (port 1:1 lstHangHoaXacThuc.cshtml — InvF_InventoryInQR).</summary>
    [HttpGet]
    [Route("InvIn/LstHangHoaXacThuc/{id:int?}")]
    [Route("InvF_InventoryIn/lstHangHoaXacThuc/{id:int?}")]
    public async Task<IActionResult> LstHangHoaXacThuc(int? id, int? productId = null, string? keyword = null)
    {
        var (doc, items) = await w10.GetLstHangHoaXacThucAsync(id, productId, keyword);
        ViewBag.AllDocs = await inv.ListInvInAsync(null, null, null);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.ProductId = productId;
        ViewBag.Keyword = keyword ?? "";
        ViewBag.Items = items;
        return View("~/Views/InvIn/LstHangHoaXacThuc.cshtml", doc ?? new StockDoc { Type = DocType.In });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvIn/LstHangHoaXacThucSave")]
    [Route("InvF_InventoryIn/lstHangHoaXacThucSave")]
    public async Task<IActionResult> LstHangHoaXacThucSave(
        int docId, int[]? rowId, int[]? rowProductId, string[]? qrCode, string[]? boxNo, string[]? canNo,
        string[]? productLotNo, string[]? shiftInCode, string[]? userKcs, int[]? visibleIds, bool scoped = false)
    {
        try
        {
            var rows = new List<InvInQrAuthRowInput>();
            for (int i = 0; i < (qrCode?.Length ?? 0); i++)
            {
                var q = qrCode![i]?.Trim();
                if (string.IsNullOrWhiteSpace(q)) continue;
                rows.Add(new InvInQrAuthRowInput
                {
                    Id = rowId != null && i < rowId.Length && rowId[i] > 0 ? rowId[i] : null,
                    ProductId = rowProductId != null && i < rowProductId.Length ? rowProductId[i] : 0,
                    QrCode = q,
                    BoxNo = boxNo != null && i < boxNo.Length ? boxNo[i] : null,
                    CanNo = canNo != null && i < canNo.Length ? canNo[i] : null,
                    ProductLotNo = productLotNo != null && i < productLotNo.Length ? productLotNo[i] : null,
                    ShiftInCode = shiftInCode != null && i < shiftInCode.Length ? shiftInCode[i] : null,
                    UserKcs = userKcs != null && i < userKcs.Length ? userKcs[i] : null
                });
            }
            var saved = await w10.SaveLstHangHoaXacThucAsync(docId, rows, visibleIds?.ToList(), scoped, Actor());
            TempData["Success"] = $"Đã lưu {saved.Count} mã xác thực QR cho phiếu nhập.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LstHangHoaXacThuc), new { id = docId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvIn/LstHangHoaXacThucDelete")]
    [Route("InvF_InventoryIn/lstHangHoaXacThucDelete")]
    public async Task<IActionResult> LstHangHoaXacThucDelete(int docId, int qrId)
    {
        var r = await w10.DeleteHangHoaXacThucAsync(docId, qrId, Actor());
        TempData[r.Ok ? "Success" : "Error"] = r.Ok ? r.Msg : $"[{r.ErrCode}] {r.Msg}";
        return RedirectToAction(nameof(LstHangHoaXacThuc), new { id = docId });
    }
}

public class Wave10InvOutController(IWave10Service w10, IInvOperationsService inv, IWmsService wms) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 2 Wave 10: Lưới chi tiết hàng hóa xuất kho (port 1:1 lstInvF_InventoryOutDtl.cshtml — InvF_InventoryOutDtl).</summary>
    [HttpGet]
    [Route("InvOut/LstInvF_InventoryOutDtl/{id:int?}")]
    [Route("InvF_InventoryOut/lstInvF_InventoryOutDtl/{id:int?}")]
    public async Task<IActionResult> LstInvFInventoryOutDtl(int? id, string? productCode = null, string? keyword = null)
    {
        var (doc, lines) = await w10.GetInvOutDtlCoverAsync(id, productCode, keyword);
        ViewBag.AllDocs = await inv.ListInvOutAsync(null, null, null);
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.StockMap = doc?.FromWarehouseId is int whId ? await inv.StockMapByWarehouseAsync(whId) : new Dictionary<int, int>();
        ViewBag.Lines = lines;
        ViewBag.ProductCode = productCode ?? "";
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvOut/LstInvFInventoryOutDtl.cshtml", doc ?? new StockDoc { Type = DocType.Out });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvOut/LstInvF_InventoryOutDtlSave")]
    [Route("InvF_InventoryOut/lstInvF_InventoryOutDtlSave")]
    public async Task<IActionResult> LstInvFInventoryOutDtlSave(
        int docId, int[]? lineId, int[]? productId, string[]? unitCode, int[]? qty,
        string[]? invCodeOutActual, decimal[]? upOut, decimal[]? upOutDesc, decimal[]? vatRate, string[]? remark,
        int[]? visibleLineIds, bool scoped = false)
    {
        try
        {
            var rows = new List<InvOutDtlCoverRowInput>();
            for (int i = 0; i < (productId?.Length ?? 0); i++)
            {
                if (productId![i] <= 0) continue;
                rows.Add(new InvOutDtlCoverRowInput
                {
                    LineId = lineId != null && i < lineId.Length && lineId[i] > 0 ? lineId[i] : null,
                    ProductId = productId[i],
                    UnitCode = unitCode != null && i < unitCode.Length ? unitCode[i] : null,
                    Qty = qty != null && i < qty.Length ? qty[i] : 0,
                    InvCodeOutActual = invCodeOutActual != null && i < invCodeOutActual.Length ? invCodeOutActual[i] : null,
                    UpOut = upOut != null && i < upOut.Length ? upOut[i] : 0m,
                    UpOutDesc = upOutDesc != null && i < upOutDesc.Length ? upOutDesc[i] : 0m,
                    VatRate = vatRate != null && i < vatRate.Length ? vatRate[i] : 0m,
                    Remark = remark != null && i < remark.Length ? remark[i] : null
                });
            }
            var count = await w10.SaveInvOutDtlAsync(docId, rows, visibleLineIds?.ToList(), scoped, Actor());
            TempData["Success"] = $"Đã lưu lưới chi tiết xuất kho ({count} dòng).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LstInvFInventoryOutDtl), new { id = docId });
    }

    /// <summary>Màn 3 Wave 10: Lưới chi tiết xuất chéo kho (port 1:1 lstInvF_InventoryOutDtlExportCross.cshtml — InvF_InventoryOutDtl).</summary>
    [HttpGet]
    [Route("InvOut/LstInvF_InventoryOutDtlExportCross/{id:int?}")]
    [Route("InvF_InventoryOut/lstInvF_InventoryOutDtlExportCross/{id:int?}")]
    public async Task<IActionResult> LstInvFInventoryOutDtlExportCross(int? id, string? keyword = null)
    {
        var (doc, lines) = await w10.GetInvOutDtlExportCrossAsync(id, keyword);
        ViewBag.AllDocs = await inv.ListInvOutAsync(null, null, null);
        ViewBag.Lines = lines;
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/InvOut/LstInvFInventoryOutDtlExportCross.cshtml", doc ?? new StockDoc { Type = DocType.Out });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvOut/LstInvF_InventoryOutDtlExportCrossSave")]
    [Route("InvF_InventoryOut/lstInvF_InventoryOutDtlExportCrossSave")]
    public async Task<IActionResult> LstInvFInventoryOutDtlExportCrossSave(
        int docId, int[]? lineId, int[]? productId, decimal[]? qtyOut, decimal[]? upOut, decimal[]? upOutDesc, string[]? remark,
        int[]? visibleLineIds, bool scoped = false)
    {
        try
        {
            var rows = new List<InvOutDtlExportCrossRowInput>();
            for (int i = 0; i < (lineId?.Length ?? 0); i++)
            {
                rows.Add(new InvOutDtlExportCrossRowInput
                {
                    LineId = lineId![i],
                    ProductId = productId != null && i < productId.Length ? productId[i] : 0,
                    QtyOut = qtyOut != null && i < qtyOut.Length ? qtyOut[i] : 0m,
                    UpOut = upOut != null && i < upOut.Length ? upOut[i] : 0m,
                    UpOutDesc = upOutDesc != null && i < upOutDesc.Length ? upOutDesc[i] : 0m,
                    Remark = remark != null && i < remark.Length ? remark[i] : null
                });
            }
            var saved = await w10.SaveInvOutDtlExportCrossAsync(docId, rows, visibleLineIds?.ToList(), scoped, Actor());
            TempData["Success"] = $"Đã cập nhật xuất chéo ({saved.Count} dòng).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(LstInvFInventoryOutDtlExportCross), new { id = docId });
    }
}

public class Wave10CostPriceHistController(IWave10Service w10, IWmsService wms) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 4 Wave 10: Modal tìm kiếm phụ tùng thay thế nạp vào giá vốn (port 1:1 Modals.cshtml — Inv_CostPriceHist).</summary>
    [HttpGet]
    [Route("InvCostPriceHist/Modals")]
    [Route("Inv_CostPriceHist/Modals")]
    public async Task<IActionResult> Modals(string? maPhuTung = null, int page = 1, int pageSize = 20)
    {
        ViewBag.MaPhuTung = maPhuTung ?? "";
        ViewBag.Warehouses = await wms.WarehousesAsync();
        return View("~/Views/InvCostPriceHist/Modals.cshtml", await w10.SearchReplacementPartsAsync(maPhuTung, page, pageSize));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("InvCostPriceHist/ModalsAddPhuTung")]
    [Route("Inv_CostPriceHist/ModalsAddPhuTung")]
    public async Task<IActionResult> ModalsAddPhuTung(int warehouseId, DateTime effectDTimeUtc, int[]? selectedProductIds, int[]? rowProductIds, decimal[]? upInv, string[]? remark, string? maPhuTung)
    {
        try
        {
            var selSet = (selectedProductIds ?? []).ToHashSet();
            var priceByProd = new Dictionary<int, (decimal up, string? rmk)>();
            for (int i = 0; i < (rowProductIds?.Length ?? 0); i++)
            {
                var pid = rowProductIds![i];
                priceByProd[pid] = (
                    upInv != null && i < upInv.Length ? upInv[i] : 0m,
                    remark != null && i < remark.Length ? remark[i] : "Nạp từ Modals phụ tùng"
                );
            }
            var parts = new List<CostPricePartRowInput>();
            foreach (var pid in selSet)
            {
                var (up, rmk) = priceByProd.TryGetValue(pid, out var v) ? v : (0m, "Nạp từ Modals phụ tùng");
                parts.Add(new CostPricePartRowInput { ProductId = pid, UpInv = up, Remark = rmk });
            }
            var added = await w10.AddPartsToCostPriceHistAsync(new CostPriceAddPartInput
            {
                WarehouseId = warehouseId,
                EffectDTimeUtc = effectDTimeUtc,
                Parts = parts
            }, Actor());
            TempData["Success"] = $"Đã nạp {added.Count} phụ tùng vào bảng giá vốn.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Modals), new { maPhuTung });
    }
}

public class Wave10BrandController(IWave10Service w10, IWave6Service w6) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 5 Wave 10: Modal cập nhật nhãn hiệu (port 1:1 ModalUpdate.cshtml — Mst_Brand).</summary>
    [HttpGet]
    [Route("MstBrand/ModalUpdate")]
    [Route("Mst_Brand/ModalUpdate")]
    public async Task<IActionResult> ModalUpdate(string? brandCode = null)
    {
        var all = (await w6.SearchBrandsPagedAsync(new BrandSearchFilter { PageSize = 100 })).Items;
        ViewBag.AllBrands = all;
        var brand = !string.IsNullOrWhiteSpace(brandCode)
            ? await w10.GetBrandModalAsync(brandCode)
            : all.FirstOrDefault();
        return View("~/Views/MstBrand/ModalUpdate.cshtml", brand ?? new MstBrand());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("MstBrand/ModalUpdateSave")]
    [Route("Mst_Brand/ModalUpdateSave")]
    public async Task<IActionResult> ModalUpdateSave(string brandCode, string brandName, string? networkBrandCode, string? remark, bool flagActive = true, bool saveAndCreate = false)
    {
        try
        {
            var b = await w10.SaveBrandModalAsync(new MstBrandInput
            {
                BrandCode = brandCode,
                BrandName = brandName,
                NetworkBrandCode = networkBrandCode,
                Remark = remark,
                FlagActive = flagActive
            }, isPartialUpdate: false, Actor());
            TempData["Success"] = $"Cập nhật nhãn hiệu '{b.BrandCode}' thành công.";
            return RedirectToAction(nameof(ModalUpdate), new { brandCode = saveAndCreate ? null : b.BrandCode });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(ModalUpdate), new { brandCode });
        }
    }
}

public class Wave10CusReturnController(IWave10Service w10) : Controller
{
    /// <summary>Màn 6 Wave 10: Bộ modal tra cứu KH trả hàng (port 1:1 Model.cshtml — InvF_InventoryCusReturn).</summary>
    [HttpGet]
    [Route("InvCusReturn/Model")]
    [Route("InvF_InventoryCusReturn/Model")]
    public async Task<IActionResult> Model([FromQuery] CusReturnModelFilter filter)
    {
        ViewBag.Filter = filter;
        return View("~/Views/InvCusReturn/Model.cshtml", await w10.SearchCusReturnModelAsync(filter));
    }
}

public class Wave10ModalCommonController(IWave10Service w10) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 7 Wave 10: Chọn hàng hóa theo giải pháp (port 1:1 ProductGetSolution.cshtml — Mst_Product).</summary>
    [HttpGet]
    [Route("ModalCommon/ProductGetSolution")]
    public async Task<IActionResult> ProductGetSolution(string? solutionCode = null, string? keyword = null)
    {
        ViewBag.SolutionCode = solutionCode ?? "SOL-WMS-V10";
        ViewBag.Keyword = keyword ?? "";
        return View("~/Views/ModalCommon/ProductGetSolution.cshtml", await w10.SearchProductsForSolutionAsync(null, keyword));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("ModalCommon/ProductGetSolutionSave")]
    public async Task<IActionResult> ProductGetSolutionSave(string solutionCode, string[]? productCodes)
    {
        try
        {
            var updated = await w10.AssignProductsSolutionAsync(new ProductSolutionAssignInput
            {
                SolutionCode = solutionCode,
                ProductCodes = productCodes?.ToList() ?? []
            }, Actor());
            TempData["Success"] = $"Đã gán giải pháp '{solutionCode}' cho {updated.Count} hàng hóa.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ProductGetSolution), new { solutionCode });
    }
}

public class Wave10ProductController(IWave10Service w10, IWmsService wms) : Controller
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 8 Wave 10: Thông tin khác sản phẩm (port 1:1 ProductOtherInformation.cshtml — Mst_Product).</summary>
    [HttpGet]
    [Route("Product/ProductOtherInformation/{id:int?}")]
    [Route("Mst_Product/ProductOtherInformation/{id:int?}")]
    public async Task<IActionResult> ProductOtherInformation(int? id, string? code = null)
    {
        var (prod, fields, ssccTypes) = await w10.GetProductOtherInfoAsync(id, code);
        ViewBag.AllProducts = await wms.ProductsAsync();
        ViewBag.CustomFields = fields;
        ViewBag.SsccTypes = ssccTypes;
        return View("~/Views/Product/ProductOtherInformation.cshtml", prod ?? new Product());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Route("Product/ProductOtherInformationSave")]
    [Route("Mst_Product/ProductOtherInformationSave")]
    public async Task<IActionResult> ProductOtherInformationSave(int productId, string productCode, ProductOtherInfoInput input)
    {
        try
        {
            var updated = await w10.UpdateProductOtherInfoAsync(productCode, input, isPartialUpdate: false, Actor());
            TempData["Success"] = $"Đã lưu thông tin khác cho sản phẩm '{updated.Code}'.";
            return RedirectToAction(nameof(ProductOtherInformation), new { id = updated.Id });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return RedirectToAction(nameof(ProductOtherInformation), new { id = productId, code = productCode });
        }
    }
}

public class Wave10ReportController(IWave10Service w10, IWmsService wms, IWave8Service w8) : Controller
{
    /// <summary>Màn 9 Wave 10: Báo cáo tổng hợp xuất kho Pivot (port 1:1 Rpt_Summary_Out_Pivot.cshtml — Rpt_Summary_Out_Pivot).</summary>
    [HttpGet]
    [Route("Report/Rpt_Summary_Out_Pivot")]
    public async Task<IActionResult> Rpt_Summary_Out_Pivot([FromQuery] SummaryOutPivotFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        try
        {
            return View("~/Views/Report/Rpt_Summary_Out_Pivot.cshtml", await w10.GetSummaryOutPivotAsync(filter));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View("~/Views/Report/Rpt_Summary_Out_Pivot.cshtml", new SummaryOutPivotResult());
        }
    }

    /// <summary>Màn 10 Wave 10: Báo cáo tổng hợp xuất kho thành phẩm FG (port 1:1 RptInvF_InventoryOutFGSum.cshtml — Rpt_InvFInventoryOutFGSum).</summary>
    [HttpGet]
    [Route("Report/RptInvF_InventoryOutFGSum")]
    [Route("Reports/RptInvF_InventoryOutFGSum")]
    public async Task<IActionResult> RptInvF_InventoryOutFGSum([FromQuery] RptOutFgSumFilter filter)
    {
        filter.FromDate ??= DateTime.Today.AddMonths(-1);
        filter.ToDate ??= DateTime.Today;
        ViewBag.Filter = filter;
        ViewBag.Products = await wms.ProductsAsync();
        ViewBag.Nnts = await w8.ListNntsForDropdownAsync(null, null, true);
        try
        {
            return View("~/Views/Report/RptInvF_InventoryOutFGSum.cshtml", await w10.GetInventoryOutFgSumPagedAsync(filter));
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
            return View("~/Views/Report/RptInvF_InventoryOutFGSum.cshtml", new PagedResult<RptOutFgSumRow>([], 0, 1, 20));
        }
    }
}
