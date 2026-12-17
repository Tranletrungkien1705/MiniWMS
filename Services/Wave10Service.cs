using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// DTO & FILTER MODELS — WAVE 10 FINAL-A (10 MÀN 1:1 VinaWMS)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class InvInQrAuthRowInput
{
    public int? Id { get; set; }
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string QrCode { get; set; } = "";
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string? ProductLotNo { get; set; }
    public string? ShiftInCode { get; set; }
    public string? UserKcs { get; set; }
    public string? NetworkId { get; set; }
}

public sealed class InvOutDtlCoverRowInput
{
    public int? LineId { get; set; }
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? UnitCode { get; set; }
    public int Qty { get; set; }
    public string? InvCodeOutActual { get; set; }
    public decimal UpOut { get; set; }
    public decimal UpOutDesc { get; set; }
    public decimal VatRate { get; set; }
    public string? Remark { get; set; }
}

public sealed class InvOutDtlExportCrossRowInput
{
    public int? LineId { get; set; }
    public int ProductId { get; set; }
    public decimal QtyOut { get; set; }
    public decimal UpOut { get; set; }
    public decimal UpOutDesc { get; set; }
    public string? Remark { get; set; }
}

public sealed class CostPriceAddPartInput
{
    public int WarehouseId { get; set; }
    public DateTime EffectDTimeUtc { get; set; }
    public List<CostPricePartRowInput> Parts { get; set; } = [];
}

public sealed class CostPricePartRowInput
{
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public decimal UpInv { get; set; }
    public string? Remark { get; set; }
}

public sealed class CusReturnModelFilter
{
    public string? InvCodeSearch { get; set; }
    public string? CustomerCodeSearch { get; set; }
    public string? ProductName { get; set; }
    public string? RefNo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class CusReturnModelSearchResult
{
    public List<Warehouse> Warehouses { get; set; } = [];
    public PagedResult<Customer> Customers { get; set; } = new([], 0, 1, 10);
    public PagedResult<Product> Products { get; set; } = new([], 0, 1, 10);
    public List<SalesOrderLine> OrderLines { get; set; } = [];
}

public sealed class ProductSolutionAssignInput
{
    public string SolutionCode { get; set; } = "";
    public List<string> ProductCodes { get; set; } = [];
}

public sealed class ProductOtherInfoInput
{
    public string? ProductNameEn { get; set; }
    public string? ProductStd { get; set; }
    public string? ProductOrigin { get; set; }
    public string? Gtin { get; set; }
    public bool? FlagSerial { get; set; }
    public bool? FlagLot { get; set; }
    public string? ProductExpiry { get; set; }
    public string? ProductQuyCach { get; set; }
    public string? ProductMnfUrl { get; set; }
    public string? SsccType { get; set; }
    public string? Remark { get; set; }
    public string? ProductIntro { get; set; }
    public string? ProductUserGuide { get; set; }
    public string? ProductDrawing { get; set; }
    public string? CustomField1 { get; set; }
    public string? CustomField2 { get; set; }
    public string? CustomField3 { get; set; }
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
    public string? ListOfPrdDynamicFieldValue { get; set; }
}

public sealed class SummaryOutPivotFilter
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? WarehouseId { get; set; }
    public string? ProductCode { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class SummaryOutPivotRow
{
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public Dictionary<string, int> QtyByWarehouse { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, decimal> ValByWarehouse { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public int TotalQty { get; set; }
    public decimal TotalVal { get; set; }
}

public sealed class SummaryOutPivotResult
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public List<string> WarehouseCodes { get; set; } = [];
    public PagedResult<SummaryOutPivotRow> PagedRows { get; set; } = new([], 0, 1, 20);
    public int GrandTotalQty { get; set; }
    public decimal GrandTotalVal { get; set; }
}

public sealed class RptOutFgSumFilter
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? PartCode { get; set; }
    public string? Mst { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class RptOutFgSumRow
{
    public string InvCode { get; set; } = "";
    public string? DlCode { get; set; }
    public string? AgentCode { get; set; }
    public string AgentName { get; set; } = "";
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public decimal TotalQtyOut { get; set; }
}

public interface IWave10Service
{
    // 1. InvF_InventoryIn/lstHangHoaXacThuc.cshtml
    Task<(StockDoc? doc, List<InvInQr> items)> GetLstHangHoaXacThucAsync(int? docId, int? productId, string? keyword);
    Task<List<InvInQr>> SaveLstHangHoaXacThucAsync(int docId, List<InvInQrAuthRowInput> rows, List<int>? visibleIds, bool scoped, string actor);
    Task<BizOpResult> DeleteHangHoaXacThucAsync(int docId, int qrId, string actor);

    // 2. InvF_InventoryOut/lstInvF_InventoryOutDtl.cshtml
    Task<(StockDoc? doc, List<StockDocLine> lines)> GetInvOutDtlCoverAsync(int? docId, string? productCode, string? keyword);
    Task<int> SaveInvOutDtlAsync(int docId, List<InvOutDtlCoverRowInput> rows, List<int>? visibleLineIds, bool scoped, string actor);

    // 3. InvF_InventoryOut/lstInvF_InventoryOutDtlExportCross.cshtml
    Task<(StockDoc? doc, List<StockDocLine> lines)> GetInvOutDtlExportCrossAsync(int? docId, string? keyword);
    Task<List<StockDocLine>> SaveInvOutDtlExportCrossAsync(int docId, List<InvOutDtlExportCrossRowInput> rows, List<int>? visibleLineIds, bool scoped, string actor);

    // 4. Inv_CostPriceHist/Modals.cshtml
    Task<PagedResult<Product>> SearchReplacementPartsAsync(string? maPhuTung, int page = 1, int pageSize = 20);
    Task<List<InvCostPriceHist>> AddPartsToCostPriceHistAsync(CostPriceAddPartInput input, string actor);

    // 5. MstBrand/ModalUpdate.cshtml
    Task<MstBrand?> GetBrandModalAsync(string brandCode);
    Task<MstBrand> SaveBrandModalAsync(MstBrandInput input, bool isPartialUpdate, string actor);

    // 6. InvF_InventoryCusReturn/Model.cshtml
    Task<CusReturnModelSearchResult> SearchCusReturnModelAsync(CusReturnModelFilter filter);

    // 7. ModalCommon/ProductGetSolution.cshtml
    Task<List<Product>> SearchProductsForSolutionAsync(string? solutionCode, string? keyword);
    Task<List<Product>> AssignProductsSolutionAsync(ProductSolutionAssignInput input, string actor);

    // 8. Mst_Product/ProductOtherInformation.cshtml
    Task<(Product? product, List<ProductCustomField> customFields, List<MstSsccType> ssccTypes)> GetProductOtherInfoAsync(int? productId, string? productCode);
    Task<Product> UpdateProductOtherInfoAsync(string productCode, ProductOtherInfoInput input, bool isPartialUpdate, string actor);

    // 9. Report/Rpt_Summary_Out_Pivot.cshtml
    Task<SummaryOutPivotResult> GetSummaryOutPivotAsync(SummaryOutPivotFilter filter);

    // 10. Reports/RptInvF_InventoryOutFGSum.cshtml
    Task<PagedResult<RptOutFgSumRow>> GetInventoryOutFgSumPagedAsync(RptOutFgSumFilter filter);
}

public class Wave10Service(AppDbContext db, IWmsService wms) : IWave10Service
{
    private static string EscapeLike(string raw) =>
        raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    // ─────────────────────────────────────────────────────────────────────
    // 1. InvF_InventoryIn/lstHangHoaXacThuc.cshtml — InvF_InventoryInQR
    // ─────────────────────────────────────────────────────────────────────

    public async Task<(StockDoc? doc, List<InvInQr> items)> GetLstHangHoaXacThucAsync(int? docId, int? productId, string? keyword)
    {
        StockDoc? doc = docId.HasValue && docId.Value > 0
            ? await db.Docs.Include(d => d.ToWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(d => d.Id == docId.Value && d.Type == DocType.In)
            : await db.Docs.Include(d => d.ToWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
                .Where(d => d.Type == DocType.In).OrderByDescending(d => d.Id).FirstOrDefaultAsync();

        if (doc == null) return (null, []);

        var q = db.InvInQrs.Include(x => x.Product).Where(x => x.DocId == doc.Id);
        if (productId.HasValue && productId.Value > 0)
            q = q.Where(x => x.ProductId == productId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{EscapeLike(keyword)}%";
            q = q.Where(x =>
                EF.Functions.Like(x.QrCode, pat, "\\")
                || (x.BoxNo != null && EF.Functions.Like(x.BoxNo, pat, "\\"))
                || (x.CanNo != null && EF.Functions.Like(x.CanNo, pat, "\\"))
                || (x.ProductLotNo != null && EF.Functions.Like(x.ProductLotNo, pat, "\\"))
                || (x.Product != null && (EF.Functions.Like(x.Product.Code, pat, "\\") || EF.Functions.Like(x.Product.Name, pat, "\\"))));
        }

        var items = await q.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        return (doc, items);
    }

    public async Task<List<InvInQr>> SaveLstHangHoaXacThucAsync(int docId, List<InvInQrAuthRowInput> rows, List<int>? visibleIds, bool scoped, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo", $"Không tìm thấy phiếu nhập #{docId}.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus",
                $"Phiếu nhập {doc.Code} ở trạng thái {doc.SkycicStatus}, không được sửa danh sách QR.");
        if (rows == null)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InventoryInQRNotFound", "Danh sách mã xác thực trống.");

        var allProducts = await db.Products.AsNoTracking().ToListAsync();
        var byId = allProducts.ToDictionary(p => p.Id);
        var byCode = allProducts.ToDictionary(p => p.Code.ToUpperInvariant());

        // Validate trước khi vào ghi để chống ghi dở dang
        var seenQr = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<(InvInQrAuthRowInput row, Product prod, string qr)>();
        foreach (var r in rows)
        {
            var qr = (r.QrCode ?? "").Trim();
            if (string.IsNullOrWhiteSpace(qr))
                throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", "Mã xác thực (QRCode) không được để trống.");
            if (!seenQr.Add(qr))
                throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", $"Trùng mã xác thực '{qr}' trong danh sách gửi lên.");

            Product? prod = r.ProductId > 0 && byId.TryGetValue(r.ProductId, out var p1) ? p1
                : (!string.IsNullOrWhiteSpace(r.ProductCode) && byCode.TryGetValue(r.ProductCode.Trim().ToUpperInvariant(), out var p2) ? p2 : null);
            if (prod == null)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SyncFromCarSvX_Mst_ProductTblNotFound",
                    $"Không tìm thấy hàng hóa cho mã QR '{qr}'.");

            normalized.Add((r, prod, qr));
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var existingAll = await db.InvInQrs.Where(x => x.DocId == doc.Id).ToListAsync();
            var keepSet = visibleIds != null ? new HashSet<int>(visibleIds) : new HashSet<int>();
            var toRemove = scoped
                ? existingAll.Where(x => keepSet.Contains(x.Id) && !normalized.Any(n => n.row.Id == x.Id)).ToList()
                : existingAll.Where(x => !normalized.Any(n => n.row.Id == x.Id)).ToList();

            if (toRemove.Count > 0)
                db.InvInQrs.RemoveRange(toRemove);

            var remainingOutside = existingAll.Except(toRemove)
                .Where(x => !normalized.Any(n => n.row.Id == x.Id))
                .Select(x => x.QrCode.ToUpperInvariant())
                .ToHashSet();

            var now = DateTime.Now;
            foreach (var (r, prod, qr) in normalized)
            {
                if (remainingOutside.Contains(qr.ToUpperInvariant()))
                    throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode",
                        $"Mã xác thực '{qr}' đã tồn tại ở dòng khác trong phiếu {doc.Code}.");

                if (r.Id.HasValue && r.Id.Value > 0 && existingAll.FirstOrDefault(x => x.Id == r.Id.Value) is { } cur)
                {
                    cur.ProductId = prod.Id;
                    cur.QrCode = qr;
                    cur.BoxNo = string.IsNullOrWhiteSpace(r.BoxNo) ? null : r.BoxNo.Trim();
                    cur.CanNo = string.IsNullOrWhiteSpace(r.CanNo) ? null : r.CanNo.Trim();
                    cur.ProductLotNo = string.IsNullOrWhiteSpace(r.ProductLotNo) ? null : r.ProductLotNo.Trim();
                    cur.ShiftInCode = string.IsNullOrWhiteSpace(r.ShiftInCode) ? null : r.ShiftInCode.Trim();
                    cur.UserKcs = string.IsNullOrWhiteSpace(r.UserKcs) ? null : r.UserKcs.Trim();
                    cur.NetworkId = string.IsNullOrWhiteSpace(r.NetworkId) ? cur.NetworkId : r.NetworkId.Trim();
                    cur.LogLuAt = now;
                    cur.LogLuBy = actor;
                }
                else
                {
                    db.InvInQrs.Add(new InvInQr
                    {
                        DocId = doc.Id,
                        ProductId = prod.Id,
                        QrCode = qr,
                        NetworkId = string.IsNullOrWhiteSpace(r.NetworkId) ? "NET-MINIWMS-01" : r.NetworkId.Trim(),
                        BoxNo = string.IsNullOrWhiteSpace(r.BoxNo) ? null : r.BoxNo.Trim(),
                        CanNo = string.IsNullOrWhiteSpace(r.CanNo) ? null : r.CanNo.Trim(),
                        ProductLotNo = string.IsNullOrWhiteSpace(r.ProductLotNo) ? null : r.ProductLotNo.Trim(),
                        ShiftInCode = string.IsNullOrWhiteSpace(r.ShiftInCode) ? null : r.ShiftInCode.Trim(),
                        UserKcs = string.IsNullOrWhiteSpace(r.UserKcs) ? null : r.UserKcs.Trim(),
                        LogLuAt = now,
                        LogLuBy = actor
                    });
                }
            }

            doc.UpdatedAt = now;
            doc.UpdatedBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return await db.InvInQrs.AsNoTracking().Include(x => x.Product).Where(x => x.DocId == doc.Id).OrderBy(x => x.Id).ToListAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<BizOpResult> DeleteHangHoaXacThucAsync(int docId, int qrId, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo");
        if (doc.Status != DocStatus.Draft)
            return new(false, $"Phiếu {doc.Code} đang ở trạng thái {doc.SkycicStatus}, không cho xóa QR.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus");

        var item = await db.InvInQrs.FirstOrDefaultAsync(x => x.Id == qrId && x.DocId == doc.Id);
        if (item == null)
            return new(false, "Không tìm thấy dòng QR cần xóa.", "ErridnInventory.OSEtem_InvF_InventoryIn_DelQRCodeX_InventoryInQRNotFound");

        db.InvInQrs.Remove(item);
        doc.UpdatedAt = DateTime.Now;
        doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa mã xác thực '{item.QrCode}'.");
    }

    // ─────────────────────────────────────────────────────────────────────
    // 2. InvF_InventoryOut/lstInvF_InventoryOutDtl.cshtml — InvF_InventoryOutDtl
    // ─────────────────────────────────────────────────────────────────────

    public async Task<(StockDoc? doc, List<StockDocLine> lines)> GetInvOutDtlCoverAsync(int? docId, string? productCode, string? keyword)
    {
        StockDoc? doc = docId.HasValue && docId.Value > 0
            ? await db.Docs.Include(d => d.FromWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(d => d.Id == docId.Value && d.Type == DocType.Out)
            : await db.Docs.Include(d => d.FromWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
                .Where(d => d.Type == DocType.Out).OrderByDescending(d => d.Id).FirstOrDefaultAsync();

        if (doc == null) return (null, []);

        IEnumerable<StockDocLine> lines = doc.Lines;
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pc = productCode.Trim().ToUpperInvariant();
            lines = lines.Where(l => (l.Product?.Code ?? "").ToUpperInvariant() == pc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            lines = lines.Where(l =>
                (l.Product?.Code?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)
                || (l.Product?.Name?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)
                || (l.ActualLocation?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)
                || (l.Remark?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        return (doc, lines.OrderBy(l => l.Id).ToList());
    }

    public async Task<int> SaveInvOutDtlAsync(int docId, List<InvOutDtlCoverRowInput> rows, List<int>? visibleLineIds, bool scoped, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", $"Không tìm thấy phiếu xuất #{docId}.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus",
                $"Phiếu xuất {doc.Code} đang ở trạng thái {doc.SkycicStatus}, chỉ cho sửa khi PENDING.");
        if (rows == null || rows.Count == 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound", "Danh sách chi tiết hàng hóa xuất kho trống.");

        var allProducts = await db.Products.AsNoTracking().ToListAsync();
        var byId = allProducts.ToDictionary(p => p.Id);
        var byCode = allProducts.ToDictionary(p => p.Code.ToUpperInvariant());
        var stockMap = doc.FromWarehouseId.HasValue
            ? (await wms.BalancesAsync(doc.FromWarehouseId.Value)).ToDictionary(b => b.ProductId, b => b.Qty)
            : new Dictionary<int, int>();

        var prepared = new List<(InvOutDtlCoverRowInput row, Product prod)>();
        foreach (var r in rows)
        {
            if (r.Qty <= 0 || r.UpOut < 0 || r.UpOutDesc < 0 || r.VatRate < 0)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid",
                    "Số lượng xuất phải > 0 và đơn giá/giảm giá/VAT không được âm.");
            var prod = r.ProductId > 0 && byId.TryGetValue(r.ProductId, out var p1) ? p1
                : (!string.IsNullOrWhiteSpace(r.ProductCode) && byCode.TryGetValue(r.ProductCode.Trim().ToUpperInvariant(), out var p2) ? p2 : null);
            if (prod == null)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound",
                    $"Không tìm thấy hàng hóa '{r.ProductCode ?? r.ProductId.ToString()}'.");
            prepared.Add((r, prod));
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var keepVisible = visibleLineIds != null ? new HashSet<int>(visibleLineIds) : new HashSet<int>();
            var submittedIds = prepared.Where(x => x.row.LineId.HasValue && x.row.LineId.Value > 0).Select(x => x.row.LineId!.Value).ToHashSet();

            var toRemove = scoped
                ? doc.Lines.Where(l => keepVisible.Contains(l.Id) && !submittedIds.Contains(l.Id)).ToList()
                : doc.Lines.Where(l => !submittedIds.Contains(l.Id)).ToList();

            if (toRemove.Count > 0)
            {
                db.DocLines.RemoveRange(toRemove);
                foreach (var rem in toRemove) doc.Lines.Remove(rem);
            }

            var now = DateTime.Now;
            foreach (var (r, prod) in prepared)
            {
                var line = r.LineId.HasValue && r.LineId.Value > 0 ? doc.Lines.FirstOrDefault(l => l.Id == r.LineId.Value) : null;
                var valBefore = r.Qty * r.UpOut;
                var valDesc = r.Qty * r.UpOutDesc;
                var valAfterDesc = valBefore - valDesc;
                if (valAfterDesc < 0) valAfterDesc = 0m;
                var valVat = Math.Round(valAfterDesc * r.VatRate / 100m, 2);
                var valAfterVat = valAfterDesc + valVat;
                var qtyInv = stockMap.TryGetValue(prod.Id, out var qStock) ? qStock : 0;

                if (line != null)
                {
                    line.ProductId = prod.Id;
                    line.ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code;
                    line.UnitCode = string.IsNullOrWhiteSpace(r.UnitCode) ? prod.Uom : r.UnitCode.Trim();
                    line.Quantity = r.Qty;
                    line.QtyInv = qtyInv;
                    line.UpInv = prod.CostPrice;
                    line.UnitPrice = r.UpOut;
                    line.UnitPriceDesc = r.UpOutDesc;
                    line.VatRate = r.VatRate;
                    line.ValBeforeVat = valBefore;
                    line.ValDesc = valDesc;
                    line.ValAfterDesc = valAfterDesc;
                    line.ValVat = valVat;
                    line.ValAfterVat = valAfterVat;
                    line.ActualLocation = string.IsNullOrWhiteSpace(r.InvCodeOutActual) ? line.ActualLocation : r.InvCodeOutActual.Trim();
                    line.Remark = r.Remark?.Trim();
                    line.FlagLot = prod.FlagLot;
                    line.FlagSerial = prod.FlagSerial;
                    line.LogLuAt = now;
                    line.LogLuBy = actor;
                }
                else
                {
                    doc.Lines.Add(new StockDocLine
                    {
                        DocId = doc.Id,
                        ProductId = prod.Id,
                        ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                        UnitCode = string.IsNullOrWhiteSpace(r.UnitCode) ? prod.Uom : r.UnitCode.Trim(),
                        Quantity = r.Qty,
                        QtyInv = qtyInv,
                        UpInv = prod.CostPrice,
                        UnitPrice = r.UpOut,
                        UnitPriceDesc = r.UpOutDesc,
                        VatRate = r.VatRate,
                        ValBeforeVat = valBefore,
                        ValDesc = valDesc,
                        ValAfterDesc = valAfterDesc,
                        ValVat = valVat,
                        ValAfterVat = valAfterVat,
                        ActualLocation = string.IsNullOrWhiteSpace(r.InvCodeOutActual) ? doc.FromWarehouse?.Code : r.InvCodeOutActual.Trim(),
                        Remark = r.Remark?.Trim(),
                        FlagLot = prod.FlagLot,
                        FlagSerial = prod.FlagSerial,
                        StatusDtl = doc.SkycicStatus,
                        CodeGuid = Guid.NewGuid().ToString("D"),
                        LogLuAt = now,
                        LogLuBy = actor
                    });
                }
            }

            doc.TotalValBeforeVat = doc.Lines.Sum(l => l.ValBeforeVat);
            doc.TotalValDesc = doc.Lines.Sum(l => l.ValDesc);
            doc.TotalValAfterDesc = doc.Lines.Sum(l => l.ValAfterDesc);
            doc.TotalValVat = doc.Lines.Sum(l => l.ValVat);
            doc.TotalValAfterVat = doc.Lines.Sum(l => l.ValAfterVat);
            doc.UpdatedAt = now;
            doc.UpdatedBy = actor;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return doc.Lines.Count;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // 3. InvF_InventoryOut/lstInvF_InventoryOutDtlExportCross.cshtml
    // ─────────────────────────────────────────────────────────────────────

    public async Task<(StockDoc? doc, List<StockDocLine> lines)> GetInvOutDtlExportCrossAsync(int? docId, string? keyword)
    {
        var (doc, lines) = await GetInvOutDtlCoverAsync(docId, null, keyword);
        return (doc, lines);
    }

    public async Task<List<StockDocLine>> SaveInvOutDtlExportCrossAsync(int docId, List<InvOutDtlExportCrossRowInput> rows, List<int>? visibleLineIds, bool scoped, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).ThenInclude(l => l.Product).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", $"Không tìm thấy phiếu xuất #{docId}.");
        if (doc.Status == DocStatus.Cancelled)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus",
                $"Phiếu xuất {doc.Code} đã hủy, không thể cập nhật xuất chéo.");
        if (rows == null || rows.Count == 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound", "Không có dòng xuất chéo nào được gửi lên.");

        var keepSet = visibleLineIds != null ? new HashSet<int>(visibleLineIds) : [];
        foreach (var r in rows)
        {
            if (r.QtyOut < 0 || r.UpOut < 0 || r.UpOutDesc < 0)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid",
                    "Số lượng xuất chéo và đơn giá không được âm.");
            var line = (r.LineId.HasValue && r.LineId.Value > 0
                    ? doc.Lines.FirstOrDefault(l => l.Id == r.LineId.Value)
                    : doc.Lines.FirstOrDefault(l => l.ProductId == r.ProductId))
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound",
                    $"Không tìm thấy dòng chi tiết xuất kho #{r.LineId ?? r.ProductId}.");

            if (scoped && keepSet.Count > 0 && !keepSet.Contains(line.Id))
                continue;

            if (r.QtyOut > line.Quantity)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot",
                    $"Số lượng xuất chéo ({r.QtyOut:0.##}) vượt quá số lượng ban đầu ({line.Quantity}) của hàng {line.Product?.Code}.");
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            foreach (var r in rows)
            {
                var line = r.LineId.HasValue && r.LineId.Value > 0
                    ? doc.Lines.FirstOrDefault(l => l.Id == r.LineId.Value)
                    : doc.Lines.FirstOrDefault(l => l.ProductId == r.ProductId);
                if (line == null) continue;
                if (scoped && keepSet.Count > 0 && !keepSet.Contains(line.Id)) continue;

                line.QtyOutCross = r.QtyOut;
                line.QtyRemainCross = Math.Max(0m, line.Quantity - r.QtyOut);
                line.UnitPrice = r.UpOut;
                line.UnitPriceDesc = r.UpOutDesc;
                line.ValBeforeVat = r.QtyOut * r.UpOut;
                line.ValDesc = r.QtyOut * r.UpOutDesc;
                line.ValAfterDesc = Math.Max(0m, line.ValBeforeVat - line.ValDesc);
                line.ValVat = Math.Round(line.ValAfterDesc * line.VatRate / 100m, 2);
                line.ValAfterVat = line.ValAfterDesc + line.ValVat;
                line.Remark = r.Remark?.Trim();
                line.LogLuAt = now;
                line.LogLuBy = actor;
            }

            doc.UpdatedAt = now;
            doc.UpdatedBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return doc.Lines.OrderBy(l => l.Id).ToList();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // 4. Inv_CostPriceHist/Modals.cshtml — Tìm kiếm phụ tùng thay thế
    // ─────────────────────────────────────────────────────────────────────

    public async Task<PagedResult<Product>> SearchReplacementPartsAsync(string? maPhuTung, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.Products.Where(p => p.FlagActive && p.ProductType == "PRODUCT");
        if (!string.IsNullOrWhiteSpace(maPhuTung))
        {
            var pat = $"%{EscapeLike(maPhuTung)}%";
            q = q.Where(p =>
                EF.Functions.Like(p.Code, pat, "\\")
                || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat, "\\"))
                || EF.Functions.Like(p.Name, pat, "\\"));
        }
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(p => p.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new(items, total, page, pageSize);
    }

    public async Task<List<InvCostPriceHist>> AddPartsToCostPriceHistAsync(CostPriceAddPartInput input, string actor)
    {
        if (input.WarehouseId <= 0)
            throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid", "Chưa chọn kho áp dụng giá vốn.");
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.WarehouseId)
            ?? throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid", "Kho không tồn tại.");
        if (input.Parts == null || input.Parts.Count == 0)
            throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid", "Chưa chọn phụ tùng nào.");

        var prods = await db.Products.AsNoTracking().ToListAsync();
        var byId = prods.ToDictionary(p => p.Id);
        var byCode = prods.ToDictionary(p => p.Code.ToUpperInvariant());

        var prepared = new List<(Product prod, decimal upInv, string? remark)>();
        foreach (var r in input.Parts)
        {
            if (r.UpInv < 0)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid", "Giá vốn không được âm.");
            var prod = r.ProductId > 0 && byId.TryGetValue(r.ProductId, out var p1) ? p1
                : (!string.IsNullOrWhiteSpace(r.ProductCode) && byCode.TryGetValue(r.ProductCode.Trim().ToUpperInvariant(), out var p2) ? p2 : null);
            if (prod == null)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound",
                    $"Không tìm thấy phụ tùng '{r.ProductCode ?? r.ProductId.ToString()}'.");
            prepared.Add((prod, r.UpInv, r.Remark?.Trim()));
        }

        var eff = input.EffectDTimeUtc == default ? DateTime.Now : input.EffectDTimeUtc;
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            var added = new List<InvCostPriceHist>();
            foreach (var (prod, upInv, remark) in prepared)
            {
                var entity = new InvCostPriceHist
                {
                    WarehouseId = wh.Id,
                    InvCode = wh.Code,
                    ProductId = prod.Id,
                    ProductCode = prod.Code,
                    ProductCodeUser = prod.ProductCodeUser ?? prod.Code,
                    EffectDTimeUTC = eff,
                    UpInv = upInv,
                    Remark = remark,
                    CreatedAt = now,
                    CreatedBy = actor,
                    LogLuAt = now,
                    LogLuBy = actor
                };
                db.InvCostPriceHists.Add(entity);
                added.Add(entity);
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return added;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // 5. MstBrand/ModalUpdate.cshtml — Mst_Brand
    // ─────────────────────────────────────────────────────────────────────

    public Task<MstBrand?> GetBrandModalAsync(string brandCode)
    {
        var code = (brandCode ?? "").Trim().ToUpperInvariant();
        return string.IsNullOrEmpty(code)
            ? Task.FromResult<MstBrand?>(null)
            : db.MstBrands.FirstOrDefaultAsync(b => b.BrandCode.ToUpper() == code);
    }

    public async Task<MstBrand> SaveBrandModalAsync(MstBrandInput input, bool isPartialUpdate, string actor)
    {
        var code = (input.BrandCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound", "Mã nhãn hiệu không được để trống.");

        var codeUpper = code.ToUpperInvariant();
        var brand = await db.MstBrands.FirstOrDefaultAsync(b => b.BrandCode.ToUpper() == codeUpper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound", $"Không tìm thấy nhãn hiệu '{code}'.");

        if (!isPartialUpdate || input.BrandName != null)
        {
            var name = (input.BrandName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new SkycicBizException("ErridnInventory.Mst_Brand_Update_InvalidBrandName", "Tên nhãn hiệu không được để trống.");
            brand.BrandName = name;
        }
        if (!isPartialUpdate || input.NetworkBrandCode != null)
            brand.NetworkBrandCode = string.IsNullOrWhiteSpace(input.NetworkBrandCode) ? null : input.NetworkBrandCode.Trim();
        if (!isPartialUpdate || input.Remark != null)
            brand.Remark = string.IsNullOrWhiteSpace(input.Remark) ? null : input.Remark.Trim();
        if (input.FlagActive.HasValue)
            brand.FlagActive = input.FlagActive.Value;

        brand.LogLuAt = DateTime.Now;
        brand.LogLuBy = actor;
        await db.SaveChangesAsync();
        return brand;
    }

    // ─────────────────────────────────────────────────────────────────────
    // 6. InvF_InventoryCusReturn/Model.cshtml
    // ─────────────────────────────────────────────────────────────────────

    public async Task<CusReturnModelSearchResult> SearchCusReturnModelAsync(CusReturnModelFilter filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var whQ = db.Warehouses.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.InvCodeSearch))
        {
            var pat = $"%{EscapeLike(filter.InvCodeSearch)}%";
            whQ = whQ.Where(w => EF.Functions.Like(w.Code, pat, "\\") || EF.Functions.Like(w.Name, pat, "\\"));
        }
        var warehouses = await whQ.AsNoTracking().OrderBy(w => w.Code).Take(50).ToListAsync();

        var custQ = db.Customers.Where(c => c.FlagActive);
        if (!string.IsNullOrWhiteSpace(filter.CustomerCodeSearch))
        {
            var pat = $"%{EscapeLike(filter.CustomerCodeSearch)}%";
            custQ = custQ.Where(c =>
                EF.Functions.Like(c.CustomerCode, pat, "\\")
                || EF.Functions.Like(c.CustomerName, pat, "\\")
                || (c.CustomerPhoneNo != null && EF.Functions.Like(c.CustomerPhoneNo, pat, "\\")));
        }
        var custTotal = await custQ.CountAsync();
        var custItems = await custQ.AsNoTracking().OrderBy(c => c.CustomerCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var prodQ = db.Products.Where(p => p.FlagActive);
        if (!string.IsNullOrWhiteSpace(filter.ProductName))
        {
            var pat = $"%{EscapeLike(filter.ProductName)}%";
            prodQ = prodQ.Where(p =>
                EF.Functions.Like(p.Code, pat, "\\")
                || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat, "\\"))
                || EF.Functions.Like(p.Name, pat, "\\"));
        }
        var prodTotal = await prodQ.CountAsync();
        var prodItems = await prodQ.AsNoTracking().OrderBy(p => p.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var ordQ = db.SalesOrderLines.Include(l => l.SalesOrder).Include(l => l.Product).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.RefNo))
        {
            var refUpper = filter.RefNo.Trim().ToUpperInvariant();
            ordQ = ordQ.Where(l => l.SalesOrder != null && l.SalesOrder.OrderNo.ToUpper() == refUpper);
        }
        if (!string.IsNullOrWhiteSpace(filter.ProductName))
        {
            var pat = $"%{EscapeLike(filter.ProductName)}%";
            ordQ = ordQ.Where(l => l.Product != null && (EF.Functions.Like(l.Product.Code, pat, "\\") || EF.Functions.Like(l.Product.Name, pat, "\\")));
        }
        var orderLines = await ordQ.AsNoTracking().OrderBy(l => l.Id).Take(50).ToListAsync();

        return new CusReturnModelSearchResult
        {
            Warehouses = warehouses,
            Customers = new(custItems, custTotal, page, pageSize),
            Products = new(prodItems, prodTotal, page, pageSize),
            OrderLines = orderLines
        };
    }

    // ─────────────────────────────────────────────────────────────────────
    // 7. ModalCommon/ProductGetSolution.cshtml — Mst_Product.SolutionCode
    // ─────────────────────────────────────────────────────────────────────

    public async Task<List<Product>> SearchProductsForSolutionAsync(string? solutionCode, string? keyword)
    {
        var q = db.Products.Where(p => p.FlagActive);
        if (!string.IsNullOrWhiteSpace(solutionCode))
        {
            var sc = solutionCode.Trim().ToUpperInvariant();
            q = q.Where(p => p.SolutionCode != null && p.SolutionCode.ToUpper() == sc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{EscapeLike(keyword)}%";
            q = q.Where(p => EF.Functions.Like(p.Code, pat, "\\") || EF.Functions.Like(p.Name, pat, "\\"));
        }
        return await q.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
    }

    public async Task<List<Product>> AssignProductsSolutionAsync(ProductSolutionAssignInput input, string actor)
    {
        var sc = (input.SolutionCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(sc))
            throw new SkycicBizException("ErrProductCenter.Mst_Product_Update_Input_Mst_ProductTblInvalid", "Mã giải pháp (SolutionCode) không được trống.");
        if (input.ProductCodes == null || input.ProductCodes.Count == 0)
            throw new SkycicBizException("ErrProductCenter.Mst_Product_Update_Input_Mst_ProductTblNotFound", "Chưa chọn hàng hóa nào để gán giải pháp.");

        var normalizedCodes = input.ProductCodes.Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant()).Distinct().ToList();
        var prods = await db.Products.Where(p => normalizedCodes.Contains(p.Code.ToUpper())).ToListAsync();
        if (prods.Count == 0)
            throw new SkycicBizException("ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", "Không tìm thấy hàng hóa hợp lệ.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            foreach (var p in prods)
            {
                p.SolutionCode = sc;
                p.UpdatedAt = now;
                p.UpdatedBy = actor;
                p.LogLuAt = now;
                p.LogLuBy = actor;
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return prods.OrderBy(p => p.Code).ToList();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // 8. Mst_Product/ProductOtherInformation.cshtml
    // ─────────────────────────────────────────────────────────────────────

    public async Task<(Product? product, List<ProductCustomField> customFields, List<MstSsccType> ssccTypes)> GetProductOtherInfoAsync(int? productId, string? productCode)
    {
        Product? prod = null;
        if (productId.HasValue && productId.Value > 0)
            prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId.Value);
        else if (!string.IsNullOrWhiteSpace(productCode))
        {
            var cu = productCode.Trim().ToUpperInvariant();
            prod = await db.Products.FirstOrDefaultAsync(p => p.Code.ToUpper() == cu);
        }
        else
            prod = await db.Products.OrderBy(p => p.Id).FirstOrDefaultAsync();

        var customFields = await db.ProductCustomFields.AsNoTracking().Where(f => f.FlagActive).OrderBy(f => f.ProductCustomFieldCode).ToListAsync();
        var ssccTypes = await db.MstSsccTypes.AsNoTracking().Where(s => s.FlagActive).OrderBy(s => s.SsccType).ToListAsync();
        return (prod, customFields, ssccTypes);
    }

    public async Task<Product> UpdateProductOtherInfoAsync(string productCode, ProductOtherInfoInput input, bool isPartialUpdate, string actor)
    {
        var cu = (productCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(cu))
            throw new SkycicBizException("ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", "Mã hàng hóa không được trống.");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code.ToUpper() == cu)
            ?? throw new SkycicBizException("ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", $"Không tìm thấy hàng hóa '{productCode}'.");

        if (!string.IsNullOrWhiteSpace(input.SsccType))
        {
            var sc = input.SsccType.Trim().ToUpperInvariant();
            var exists = await db.MstSsccTypes.AnyAsync(s => s.SsccType.ToUpper() == sc && s.FlagActive);
            if (!exists)
                throw new SkycicBizException("ErrProductCenter.Mst_Product_Update_Input_Mst_ProductTblInvalid", $"Loại SSCC '{input.SsccType}' không tồn tại.");
        }

        if (!isPartialUpdate || input.ProductNameEn != null) prod.ProductNameEn = string.IsNullOrWhiteSpace(input.ProductNameEn) ? null : input.ProductNameEn.Trim();
        if (!isPartialUpdate || input.ProductStd != null) prod.ProductStd = string.IsNullOrWhiteSpace(input.ProductStd) ? null : input.ProductStd.Trim();
        if (!isPartialUpdate || input.ProductOrigin != null) prod.ProductOrigin = string.IsNullOrWhiteSpace(input.ProductOrigin) ? null : input.ProductOrigin.Trim();
        if (!isPartialUpdate || input.Gtin != null) prod.Gtin = string.IsNullOrWhiteSpace(input.Gtin) ? null : input.Gtin.Trim();
        if (input.FlagSerial.HasValue) prod.FlagSerial = input.FlagSerial.Value;
        if (input.FlagLot.HasValue) prod.FlagLot = input.FlagLot.Value;
        if (!isPartialUpdate || input.ProductExpiry != null) prod.ProductExpiry = string.IsNullOrWhiteSpace(input.ProductExpiry) ? null : input.ProductExpiry.Trim();
        if (!isPartialUpdate || input.ProductQuyCach != null) prod.ProductQuyCach = string.IsNullOrWhiteSpace(input.ProductQuyCach) ? null : input.ProductQuyCach.Trim();
        if (!isPartialUpdate || input.ProductMnfUrl != null) prod.ProductMnfUrl = string.IsNullOrWhiteSpace(input.ProductMnfUrl) ? null : input.ProductMnfUrl.Trim();
        if (!isPartialUpdate || input.SsccType != null) prod.SsccType = string.IsNullOrWhiteSpace(input.SsccType) ? null : input.SsccType.Trim();
        if (!isPartialUpdate || input.Remark != null) prod.Remark = string.IsNullOrWhiteSpace(input.Remark) ? null : input.Remark.Trim();
        if (!isPartialUpdate || input.ProductIntro != null) prod.ProductIntro = string.IsNullOrWhiteSpace(input.ProductIntro) ? null : input.ProductIntro.Trim();
        if (!isPartialUpdate || input.ProductUserGuide != null) prod.ProductUserGuide = string.IsNullOrWhiteSpace(input.ProductUserGuide) ? null : input.ProductUserGuide.Trim();
        if (!isPartialUpdate || input.ProductDrawing != null) prod.ProductDrawing = string.IsNullOrWhiteSpace(input.ProductDrawing) ? null : input.ProductDrawing.Trim();
        if (!isPartialUpdate || input.CustomField1 != null) prod.CustomField1 = string.IsNullOrWhiteSpace(input.CustomField1) ? null : input.CustomField1.Trim();
        if (!isPartialUpdate || input.CustomField2 != null) prod.CustomField2 = string.IsNullOrWhiteSpace(input.CustomField2) ? null : input.CustomField2.Trim();
        if (!isPartialUpdate || input.CustomField3 != null) prod.CustomField3 = string.IsNullOrWhiteSpace(input.CustomField3) ? null : input.CustomField3.Trim();
        if (!isPartialUpdate || input.CustomField4 != null) prod.CustomField4 = string.IsNullOrWhiteSpace(input.CustomField4) ? null : input.CustomField4.Trim();
        if (!isPartialUpdate || input.CustomField5 != null) prod.CustomField5 = string.IsNullOrWhiteSpace(input.CustomField5) ? null : input.CustomField5.Trim();
        if (!isPartialUpdate || input.ListOfPrdDynamicFieldValue != null) prod.ListOfPrdDynamicFieldValue = string.IsNullOrWhiteSpace(input.ListOfPrdDynamicFieldValue) ? null : input.ListOfPrdDynamicFieldValue.Trim();

        var now = DateTime.Now;
        prod.UpdatedAt = now;
        prod.UpdatedBy = actor;
        prod.LogLuAt = now;
        prod.LogLuBy = actor;
        await db.SaveChangesAsync();
        return prod;
    }

    // ─────────────────────────────────────────────────────────────────────
    // 9. Report/Rpt_Summary_Out_Pivot.cshtml
    // ─────────────────────────────────────────────────────────────────────

    public async Task<SummaryOutPivotResult> GetSummaryOutPivotAsync(SummaryOutPivotFilter filter)
    {
        var fromDate = (filter.FromDate ?? DateTime.Today.AddMonths(-1)).Date;
        var toDate = (filter.ToDate ?? DateTime.Today).Date;
        if (toDate < fromDate)
            throw new SkycicBizException("ErridnInventory.Rpt_InvFInventoryOutFGSum", "Ngày đến phải lớn hơn hoặc bằng ngày từ.");

        var toEnd = toDate.AddDays(1).AddTicks(-1);
        var warehouses = await db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync();
        var whById = warehouses.ToDictionary(w => w.Id);

        var docsQuery = db.Docs
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.Out && d.Status == DocStatus.Posted && d.Date >= fromDate && d.Date <= toEnd);
        if (filter.WarehouseId.HasValue && filter.WarehouseId.Value > 0)
            docsQuery = docsQuery.Where(d => d.FromWarehouseId == filter.WarehouseId.Value);

        var docs = await docsQuery.AsNoTracking().ToListAsync();
        var prodFilterUpper = string.IsNullOrWhiteSpace(filter.ProductCode) ? null : filter.ProductCode.Trim().ToUpperInvariant();

        var rowMap = new Dictionary<string, SummaryOutPivotRow>(StringComparer.OrdinalIgnoreCase);
        var activeWh = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var d in docs)
        {
            var whCode = d.FromWarehouseId.HasValue && whById.TryGetValue(d.FromWarehouseId.Value, out var wh) ? wh.Code : "KHAC";
            foreach (var l in d.Lines)
            {
                var pc = l.Product?.Code ?? $"P{l.ProductId}";
                if (prodFilterUpper != null && pc.ToUpperInvariant() != prodFilterUpper) continue;

                activeWh.Add(whCode);
                if (!rowMap.TryGetValue(pc, out var row))
                {
                    row = new SummaryOutPivotRow
                    {
                        ProductCode = pc,
                        ProductName = l.Product?.Name ?? pc,
                        UnitCode = l.UnitCode ?? l.Product?.Uom ?? "cái"
                    };
                    rowMap[pc] = row;
                }
                row.QtyByWarehouse[whCode] = row.QtyByWarehouse.GetValueOrDefault(whCode) + l.Quantity;
                var lineVal = l.ValAfterDesc > 0 ? l.ValAfterDesc : l.Quantity * l.UnitPrice;
                row.ValByWarehouse[whCode] = row.ValByWarehouse.GetValueOrDefault(whCode) + lineVal;
                row.TotalQty += l.Quantity;
                row.TotalVal += lineVal;
            }
        }

        var whCodes = (filter.WarehouseId.HasValue && whById.TryGetValue(filter.WarehouseId.Value, out var selWh))
            ? new List<string> { selWh.Code }
            : warehouses.Select(w => w.Code).Where(c => activeWh.Contains(c) || activeWh.Count == 0).ToList();

        var allRows = rowMap.Values.OrderBy(r => r.ProductCode).ToList();
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var pageItems = allRows.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new SummaryOutPivotResult
        {
            FromDate = fromDate,
            ToDate = toDate,
            WarehouseCodes = whCodes,
            PagedRows = new(pageItems, allRows.Count, page, pageSize),
            GrandTotalQty = allRows.Sum(r => r.TotalQty),
            GrandTotalVal = allRows.Sum(r => r.TotalVal)
        };
    }

    // ─────────────────────────────────────────────────────────────────────
    // 10. Reports/RptInvF_InventoryOutFGSum.cshtml
    // ─────────────────────────────────────────────────────────────────────

    public async Task<PagedResult<RptOutFgSumRow>> GetInventoryOutFgSumPagedAsync(RptOutFgSumFilter filter)
    {
        var fromDate = (filter.FromDate ?? DateTime.Today.AddMonths(-1)).Date;
        var toDate = (filter.ToDate ?? DateTime.Today).Date;
        if (toDate < fromDate)
            throw new SkycicBizException("ErridnInventory.Rpt_InvFInventoryOutFGSum", "Ngày đến phải >= ngày từ.");
        var toEnd = toDate.AddDays(1).AddTicks(-1);

        var q = db.InvOutFgs
            .Include(x => x.Lines)
            .Where(x => x.Status == InvFormStatus.Approve && (x.ApprovedAt ?? x.CreatedAt) >= fromDate && (x.ApprovedAt ?? x.CreatedAt) <= toEnd);

        if (!string.IsNullOrWhiteSpace(filter.Mst))
        {
            var mstVal = filter.Mst.Trim();
            q = q.Where(x => x.Mst != null && x.Mst == mstVal);
        }

        var docs = await q.AsNoTracking().ToListAsync();
        var nntMap = (await db.MstNnts.AsNoTracking().ToListAsync()).ToDictionary(n => n.Mst ?? "", n => n.NntFullName, StringComparer.OrdinalIgnoreCase);
        var partFilter = string.IsNullOrWhiteSpace(filter.PartCode) || filter.PartCode.Equals("Tất cả", StringComparison.OrdinalIgnoreCase)
            ? null : filter.PartCode.Trim().ToUpperInvariant();
        var searchKw = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim();

        var grouped = new Dictionary<(string InvCode, string PartCode, string AgentName), RptOutFgSumRow>();
        foreach (var d in docs)
        {
            var invCode = d.InvCode ?? "";
            var agentName = !string.IsNullOrWhiteSpace(d.CustomerName)
                ? d.CustomerName!
                : (!string.IsNullOrWhiteSpace(d.Mst) && nntMap.TryGetValue(d.Mst, out var fn) ? fn : (d.Mst ?? ""));

            foreach (var l in d.Lines)
            {
                if (partFilter != null && l.PartCode.ToUpperInvariant() != partFilter) continue;
                if (searchKw != null
                    && !invCode.Contains(searchKw, StringComparison.OrdinalIgnoreCase)
                    && !l.PartCode.Contains(searchKw, StringComparison.OrdinalIgnoreCase)
                    && !(l.PartName ?? "").Contains(searchKw, StringComparison.OrdinalIgnoreCase)
                    && !agentName.Contains(searchKw, StringComparison.OrdinalIgnoreCase))
                    continue;

                var key = (invCode, l.PartCode, agentName);
                if (!grouped.TryGetValue(key, out var row))
                {
                    row = new RptOutFgSumRow
                    {
                        InvCode = invCode,
                        DlCode = d.DlCode,
                        AgentCode = d.AgentCode,
                        AgentName = agentName,
                        PartCode = l.PartCode,
                        PartName = l.PartName ?? l.PartCode,
                        TotalQtyOut = 0m
                    };
                    grouped[key] = row;
                }
                row.TotalQtyOut += l.Qty;
            }
        }

        var allRows = grouped.Values.OrderBy(r => r.InvCode).ThenBy(r => r.PartCode).ToList();
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var items = allRows.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new(items, allRows.Count, page, pageSize);
    }
}
