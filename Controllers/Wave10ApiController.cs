using Microsoft.AspNetCore.Mvc;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 10 FINAL-A FULL 1:1 ROUND-TRIP (10 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave10ApiController(IWave10Service w10, AppDbContext db) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult MapBizError(SkycicBizException ex)
    {
        var payload = new { ok = false, errCode = ex.ErrCode, error = ex.Message };
        if (ex.ErrCode.Contains("NotFound", StringComparison.OrdinalIgnoreCase))
            return NotFound(payload);
        if (ex.ErrCode.Contains("Exist", StringComparison.OrdinalIgnoreCase))
            return Conflict(payload);
        return BadRequest(payload);
    }

    // ── 1. InvF_InventoryIn/lstHangHoaXacThuc ──

    [HttpGet("inv-in/{id:int}/lst-hang-hoa-xac-thuc")]
    public async Task<IActionResult> GetLstHangHoaXacThuc(int id, [FromQuery] int? productId, [FromQuery] string? keyword)
    {
        var (doc, items) = await w10.GetLstHangHoaXacThucAsync(id, productId, keyword);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo", error = $"Không tìm thấy phiếu nhập #{id}." });

        return Ok(new
        {
            docId = doc.Id,
            ifInvInNo = doc.Code,
            status = doc.SkycicStatus,
            count = items.Count,
            items = items.Select(q => new
            {
                q.Id, q.DocId, q.ProductId,
                ProductCode = q.Product?.Code ?? "",
                ProductCodeUser = q.Product?.ProductCodeUser ?? q.Product?.Code ?? "",
                ProductName = q.Product?.Name ?? "",
                q.QrCode, q.NetworkId, q.BoxNo, q.CanNo, q.ProductLotNo, q.ShiftInCode, q.UserKcs, q.LogLuAt, q.LogLuBy
            })
        });
    }

    [HttpPost("inv-in/{id:int}/lst-hang-hoa-xac-thuc")]
    public async Task<IActionResult> SaveLstHangHoaXacThuc(int id, [FromBody] SaveHangHoaXacThucReq req)
    {
        try
        {
            var saved = await w10.SaveLstHangHoaXacThucAsync(id, req.Rows ?? [], req.VisibleIds, req.Scoped, Actor());
            return Ok(new
            {
                ok = true,
                count = saved.Count,
                items = saved.Select(q => new
                {
                    q.Id, q.DocId, q.ProductId, ProductCode = q.Product?.Code ?? "",
                    q.QrCode, q.NetworkId, q.BoxNo, q.CanNo, q.ProductLotNo, q.ShiftInCode, q.UserKcs
                })
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    [HttpDelete("inv-in/{id:int}/lst-hang-hoa-xac-thuc/{qrId:int}")]
    public async Task<IActionResult> DeleteHangHoaXacThuc(int id, int qrId)
    {
        var r = await w10.DeleteHangHoaXacThucAsync(id, qrId, Actor());
        if (!r.Ok)
        {
            if (r.ErrCode?.Contains("NotFound", StringComparison.OrdinalIgnoreCase) == true)
                return NotFound(new { ok = false, errCode = r.ErrCode, error = r.Msg });
            return BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
        }
        return Ok(new { ok = true, msg = r.Msg });
    }

    // ── 2. InvF_InventoryOut/lstInvF_InventoryOutDtl ──

    [HttpGet("inv-out/{id:int}/lst-dtl")]
    public async Task<IActionResult> GetInvOutDtl(int id, [FromQuery] string? productCode, [FromQuery] string? keyword)
    {
        var (doc, lines) = await w10.GetInvOutDtlCoverAsync(id, productCode, keyword);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", error = $"Không tìm thấy phiếu xuất #{id}." });

        return Ok(new
        {
            docId = doc.Id,
            ifInvOutNo = doc.Code,
            status = doc.SkycicStatus,
            count = lines.Count,
            lines = lines.Select(l => new
            {
                l.Id, l.DocId, l.ProductId,
                ProductCode = l.Product?.Code ?? "",
                ProductCodeUser = l.Product?.ProductCodeUser ?? l.Product?.Code ?? "",
                ProductCodeRoot = l.ProductCodeRoot ?? l.Product?.Code ?? "",
                ProductName = l.Product?.Name ?? "",
                UnitCode = l.UnitCode ?? l.Product?.Uom ?? "",
                QtyInv = l.QtyInv,
                Qty = l.Quantity,
                InvCodeOutActual = l.ActualLocation,
                UpOut = l.UnitPrice,
                UpOutDesc = l.UnitPriceDesc,
                ValOut = l.ValBeforeVat,
                ValOutDesc = l.ValDesc,
                ValOutAfterDesc = l.ValAfterDesc,
                l.VatRate,
                l.ValVat,
                ValOutAfterVat = l.ValAfterVat,
                l.FlagLot,
                l.FlagSerial,
                l.Remark,
                l.StatusDtl
            })
        });
    }

    [HttpPost("inv-out/{id:int}/lst-dtl")]
    public async Task<IActionResult> SaveInvOutDtl(int id, [FromBody] SaveInvOutDtlReq req)
    {
        try
        {
            var count = await w10.SaveInvOutDtlAsync(id, req.Rows ?? [], req.VisibleLineIds, req.Scoped, Actor());
            return Ok(new { ok = true, totalLines = count });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 3. InvF_InventoryOut/lstInvF_InventoryOutDtlExportCross ──

    [HttpGet("inv-out/{id:int}/lst-dtl-export-cross")]
    public async Task<IActionResult> GetInvOutDtlExportCross(int id, [FromQuery] string? keyword)
    {
        var (doc, lines) = await w10.GetInvOutDtlExportCrossAsync(id, keyword);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", error = $"Không tìm thấy phiếu xuất #{id}." });

        return Ok(new
        {
            docId = doc.Id,
            ifInvOutNo = doc.Code,
            status = doc.SkycicStatus,
            count = lines.Count,
            lines = lines.Select(l => new
            {
                l.Id, l.DocId, l.ProductId,
                ProductCode = l.Product?.Code ?? "",
                ProductName = l.Product?.Name ?? "",
                UnitCode = l.UnitCode ?? l.Product?.Uom ?? "",
                Qty = l.Quantity,
                QtyOut = l.QtyOutCross,
                QtyRemain = l.QtyRemainCross > 0 || l.QtyOutCross > 0 ? l.QtyRemainCross : l.Quantity,
                UpOut = l.UnitPrice,
                UpOutDesc = l.UnitPriceDesc,
                ValOut = l.ValBeforeVat,
                l.Remark
            })
        });
    }

    [HttpPost("inv-out/{id:int}/lst-dtl-export-cross")]
    public async Task<IActionResult> SaveInvOutDtlExportCross(int id, [FromBody] SaveInvOutExportCrossReq req)
    {
        try
        {
            var lines = await w10.SaveInvOutDtlExportCrossAsync(id, req.Rows ?? [], req.VisibleLineIds, req.Scoped, Actor());
            return Ok(new
            {
                ok = true,
                count = lines.Count,
                lines = lines.Select(l => new
                {
                    l.Id, l.ProductId, ProductCode = l.Product?.Code ?? "",
                    Qty = l.Quantity, QtyOut = l.QtyOutCross, QtyRemain = l.QtyRemainCross,
                    UpOut = l.UnitPrice, UpOutDesc = l.UnitPriceDesc, ValOut = l.ValBeforeVat, l.Remark
                })
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 4. Inv_CostPriceHist/Modals ──

    [HttpGet("cost-price-hist/modals/parts")]
    public async Task<IActionResult> SearchReplacementParts([FromQuery] string? maPhuTung, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var res = await w10.SearchReplacementPartsAsync(maPhuTung, page, pageSize);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(p => new { p.Id, p.Code, p.ProductCodeUser, p.Name, p.Uom, p.CostPrice, p.SalePrice })
        });
    }

    [HttpPost("cost-price-hist/modals/add-parts")]
    public async Task<IActionResult> AddPartsToCostPriceHist([FromBody] CostPriceAddPartInput req)
    {
        try
        {
            var added = await w10.AddPartsToCostPriceHistAsync(req, Actor());
            return Ok(new
            {
                ok = true,
                count = added.Count,
                items = added.Select(h => new { h.Id, h.WarehouseId, h.InvCode, h.ProductId, h.ProductCode, h.EffectDTimeUTC, h.UpInv, h.Remark })
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 5. MstBrand/ModalUpdate ──

    [HttpGet("brands/{brandCode}/modal-update")]
    public async Task<IActionResult> GetBrandModal(string brandCode)
    {
        var b = await w10.GetBrandModalAsync(brandCode);
        if (b == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound", error = $"Không tìm thấy nhãn hiệu '{brandCode}'." });
        return Ok(new { b.Id, b.BrandCode, b.BrandName, b.NetworkId, b.NetworkBrandCode, b.Remark, b.FlagActive, b.LogLuAt, b.LogLuBy });
    }

    [HttpPut("brands/{brandCode}/modal-update")]
    public async Task<IActionResult> PutBrandModal(string brandCode, [FromBody] MstBrandInput req)
    {
        try
        {
            req.BrandCode = brandCode;
            var b = await w10.SaveBrandModalAsync(req, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = new { b.Id, b.BrandCode, b.BrandName, b.NetworkId, b.NetworkBrandCode, b.Remark, b.FlagActive } });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 6. InvF_InventoryCusReturn/Model ──

    [HttpGet("inv-cus-return/modals/search")]
    public async Task<IActionResult> SearchCusReturnModel([FromQuery] CusReturnModelFilter filter)
    {
        var res = await w10.SearchCusReturnModelAsync(filter);
        return Ok(new
        {
            warehouses = res.Warehouses.Select(w => new { w.Id, w.Code, w.Name, w.Address }),
            customers = new
            {
                res.Customers.TotalCount, res.Customers.Page, res.Customers.PageSize,
                items = res.Customers.Items.Select(c => new { c.Id, c.CustomerCode, c.CustomerName, c.CustomerPhoneNo, c.CustomerAddress })
            },
            products = new
            {
                res.Products.TotalCount, res.Products.Page, res.Products.PageSize,
                items = res.Products.Items.Select(p => new { p.Id, p.Code, p.ProductCodeUser, p.Name, p.Uom, p.SalePrice })
            },
            orderLines = res.OrderLines.Select(l => new
            {
                l.Id, OrderNo = l.SalesOrder?.OrderNo ?? "", l.ProductId, ProductCode = l.Product?.Code ?? "", ProductName = l.Product?.Name ?? "", Qty = l.QtyAppr, UnitPrice = l.UpSell
            })
        });
    }

    // ── 7. ModalCommon/ProductGetSolution ──

    [HttpGet("modal-common/products-solution")]
    public async Task<IActionResult> GetProductsSolution([FromQuery] string? solutionCode, [FromQuery] string? keyword)
    {
        var items = await w10.SearchProductsForSolutionAsync(solutionCode, keyword);
        return Ok(new
        {
            count = items.Count,
            items = items.Select(p => new { p.Id, p.Code, p.ProductCodeUser, p.Name, p.Uom, p.SolutionCode })
        });
    }

    [HttpPost("modal-common/products-solution")]
    public async Task<IActionResult> AssignProductsSolution([FromBody] ProductSolutionAssignInput req)
    {
        try
        {
            var updated = await w10.AssignProductsSolutionAsync(req, Actor());
            return Ok(new
            {
                ok = true,
                count = updated.Count,
                items = updated.Select(p => new { p.Id, p.Code, p.Name, p.Uom, p.SolutionCode })
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 8. Mst_Product/ProductOtherInformation ──

    [HttpGet("products/{code}/other-info")]
    public async Task<IActionResult> GetProductOtherInfo(string code)
    {
        var (prod, fields, ssccTypes) = await w10.GetProductOtherInfoAsync(null, code);
        if (prod == null)
            return NotFound(new { ok = false, errCode = "ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", error = $"Không tìm thấy hàng hóa '{code}'." });

        return Ok(new
        {
            product = new
            {
                prod.Id, prod.Code, prod.ProductCodeUser, prod.Name,
                prod.ProductNameEn, prod.ProductStd, prod.ProductOrigin, prod.Gtin,
                prod.FlagSerial, prod.FlagLot, prod.ProductExpiry, prod.ProductQuyCach,
                prod.ProductMnfUrl, prod.SsccType, prod.Remark, prod.ProductIntro,
                prod.ProductUserGuide, prod.ProductDrawing,
                prod.CustomField1, prod.CustomField2, prod.CustomField3, prod.CustomField4, prod.CustomField5,
                prod.ListOfPrdDynamicFieldValue, prod.SolutionCode, prod.SalePrice, prod.CostPrice
            },
            customFields = fields.Select(f => new { f.Id, f.ProductCustomFieldCode, f.ProductCustomFieldName, f.DbPhysicalType }),
            ssccTypes = ssccTypes.Select(s => new { s.Id, s.SsccType, s.SsccTypeName })
        });
    }

    [HttpPut("products/{code}/other-info")]
    public async Task<IActionResult> PutProductOtherInfo(string code, [FromBody] ProductOtherInfoInput req)
    {
        try
        {
            var prod = await w10.UpdateProductOtherInfoAsync(code, req, isPartialUpdate: true, Actor());
            return Ok(new
            {
                ok = true,
                data = new
                {
                    prod.Id, prod.Code, prod.Name, prod.ProductNameEn, prod.ProductStd, prod.ProductOrigin,
                    prod.Gtin, prod.FlagSerial, prod.FlagLot, prod.ProductExpiry, prod.ProductQuyCach,
                    prod.ProductMnfUrl, prod.SsccType, prod.Remark, prod.ProductIntro,
                    prod.ProductUserGuide, prod.ProductDrawing,
                    prod.CustomField1, prod.CustomField2, prod.CustomField3, prod.CustomField4, prod.CustomField5,
                    prod.SalePrice, prod.CostPrice
                }
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 9. Report/Rpt_Summary_Out_Pivot ──

    [HttpGet("reports/summary-out-pivot")]
    public async Task<IActionResult> GetSummaryOutPivot([FromQuery] SummaryOutPivotFilter filter)
    {
        try
        {
            var res = await w10.GetSummaryOutPivotAsync(filter);
            return Ok(new
            {
                res.FromDate, res.ToDate, res.WarehouseCodes, res.GrandTotalQty, res.GrandTotalVal,
                res.PagedRows.TotalCount, res.PagedRows.Page, res.PagedRows.PageSize, res.PagedRows.PageCount,
                items = res.PagedRows.Items
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 10. Reports/RptInvF_InventoryOutFGSum ──

    [HttpGet("reports/inv-out-fg-sum")]
    public async Task<IActionResult> GetInvOutFgSum([FromQuery] RptOutFgSumFilter filter)
    {
        try
        {
            var res = await w10.GetInventoryOutFgSumPagedAsync(filter);
            return Ok(new
            {
                res.TotalCount, res.Page, res.PageSize, res.PageCount,
                items = res.Items
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    public sealed class SaveHangHoaXacThucReq
    {
        public List<InvInQrAuthRowInput>? Rows { get; set; }
        public List<int>? VisibleIds { get; set; }
        public bool Scoped { get; set; }
    }

    public sealed class SaveInvOutDtlReq
    {
        public List<InvOutDtlCoverRowInput>? Rows { get; set; }
        public List<int>? VisibleLineIds { get; set; }
        public bool Scoped { get; set; }
    }

    public sealed class SaveInvOutExportCrossReq
    {
        public List<InvOutDtlExportCrossRowInput>? Rows { get; set; }
        public List<int>? VisibleLineIds { get; set; }
        public bool Scoped { get; set; }
    }
}
