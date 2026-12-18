using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ── Filter & DTO models cho Wave 3 ──

public sealed class ProductOutFilter
{
    public string? Q { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductGrpCode { get; set; }
    public int? WarehouseId { get; set; }
    public bool? FlagActive { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed record ProductOutLookupRow(
    int Id,
    string ProductCode,
    string ProductCodeUser,
    string ProductCodeBase,
    string ProductCodeRoot,
    string ProductName,
    string? ProductGrpCode,
    string ProductType,
    string UnitCode,
    decimal ValConvert,
    decimal UpBuy,
    decimal UpSell,
    decimal VatRate,
    int QtyTotalOk,
    string? InvCodeMax,
    bool FlagLot,
    bool FlagSerial,
    bool FlagCombo,
    bool FlagActive);

public sealed class OrderProductSearchFilter
{
    public string? RefNo { get; set; }
    public string? RefType { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductKey { get; set; }
    public int? WarehouseId { get; set; }
}

public sealed record OrderProductSearchRow(
    int OrderId,
    string OrderNo,
    string OrderNoSys,
    string OrderType,
    string? CustomerCode,
    string? CustomerName,
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductCodeBase,
    string ProductCodeRoot,
    string ProductName,
    string UnitCode,
    decimal UpSell,
    decimal ValConvert,
    bool FlagLo,
    bool FlagSerial,
    bool FlagCombo,
    int QtyTotalOk,
    decimal QtyAppr,
    decimal QtyInvOut,
    decimal QtyInvOutAvail);

public sealed class OrderLinePickReq
{
    public int ProductId { get; set; }
    public string? OrderNo { get; set; }
    public string? OrderType { get; set; }
    public decimal Qty { get; set; }
    public decimal? UnitPrice { get; set; }
    public string? ActualLocation { get; set; }
}

public sealed class InvAuditLotInput
{
    public int Id { get; set; }
    public string? InvCodeInit { get; set; }
    public string? InvCodeActual { get; set; }
    public string? ProductLotNo { get; set; }
    public string? ProductLotNoActual { get; set; }
    public decimal QtyInit { get; set; }
    public decimal? QtyActual { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiredDate { get; set; }
    public bool FlagExist { get; set; } = true;
}

public sealed class InvAuditSerialInput
{
    public int Id { get; set; }
    public string? InvCodeInit { get; set; }
    public string? InvCodeActual { get; set; }
    public string? SerialNo { get; set; }
    public string? SerialNoActual { get; set; }
    public string? ProductLotNo { get; set; }
    public bool FlagExist { get; set; } = true;
    public bool IsChecked { get; set; }
}

public sealed class ExportCrossFilter
{
    public string? Q { get; set; }
    public DocStatus? Status { get; set; }
    public int? FromWarehouseId { get; set; }
    public int? ToWarehouseId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

/// <summary>
/// Nghiệp vụ Wave 3 port 1:1 từ VinaWMS (Dev/V10):
/// 1. Lst_Product (InvF_InventoryOut/Lst_Product.cshtml)
/// 2. ProductInformation (InvF_InventoryCusReturn/ProductInformation.cshtml)
/// 3. LoKiemKe (InvFInvAudit/LoKiemKe.cshtml)
/// 4. GetProductSearchOrder (InvF_InventoryOut/GetProductSearchOrder.cshtml)
/// 5. SerialKiemKe (InvFInvAudit/SerialKiemKe.cshtml)
/// 6. ExportCross (InvF_InventoryOut/ExportCross.cshtml)
/// </summary>
public interface IWave3Service
{
    // ── Màn 1: Lst_Product ──
    Task<PagedResult<ProductOutLookupRow>> SearchProductsForOutAsync(ProductOutFilter filter);
    Task<BizOpResult> QuickAddProductToInvOutAsync(int docId, int productId, int qty, decimal? unitPrice, string? actualLocation, string? lotNo, string? serialNo, string actor);

    // ── Màn 2: ProductInformation (InvF_InventoryCusReturn + Lot/Serial) ──
    Task<InvCusReturn?> GetCusReturnInfoAsync(int cusReturnId);
    Task<List<InvCusReturnLot>> GetCusReturnLotsAsync(int cusReturnId, int? productId = null);
    Task<List<InvCusReturnSerial>> GetCusReturnSerialsAsync(int cusReturnId, int? productId = null);
    Task<InvCusReturnLot> SaveCusReturnLotAsync(int cusReturnId, InvCusReturnLot input, string actor);
    Task<BizOpResult> DeleteCusReturnLotAsync(int cusReturnId, int lotId, string actor);
    Task<InvCusReturnSerial> SaveCusReturnSerialAsync(int cusReturnId, InvCusReturnSerial input, string actor);
    Task<BizOpResult> DeleteCusReturnSerialAsync(int cusReturnId, int serialId, string actor);

    // ── Màn 4: GetProductSearchOrder ──
    Task<List<SalesOrder>> ListSalesOrdersAsync(string? q = null, string? orderType = null);
    Task<SalesOrder> CreateSalesOrderAsync(SalesOrder input, List<SalesOrderLine> lines, string actor);
    Task<List<OrderProductSearchRow>> SearchOrderProductsAsync(OrderProductSearchFilter filter);
    Task<BizOpResult> AddOrderProductsToInvOutAsync(int docId, string refNo, string refType, List<OrderLinePickReq> picks, string actor);

    // ── Màn 3 & 5: Kiểm kê kho (InvF_InvAudit + LoKiemKe + SerialKiemKe) ──
    Task<List<InvAudit>> ListAuditsAsync(string? q, InvFormStatus? status, int? warehouseId);
    Task<InvAudit?> GetAuditAsync(int id);
    Task<InvAudit> SaveAuditAsync(InvAudit input, List<InvAuditLine>? lines, bool autoPopulateFromStock, string actor);
    Task<List<InvAuditLot>> GetAuditLotsAsync(int auditId, int? productId, string? lotNo, DateTime? expFrom, DateTime? expTo);
    Task<List<InvAuditLot>> SaveAuditLotsAsync(int auditId, int productId, List<InvAuditLotInput> lots, bool viewOnly, string actor);
    Task<InvAuditLot> UpsertAuditLotAsync(int auditId, int productId, InvAuditLotInput input, bool viewOnly, string actor);
    Task<BizOpResult> DeleteAuditLotAsync(int auditId, int lotId, bool viewOnly, string actor);
    Task<List<InvAuditSerial>> GetAuditSerialsAsync(int auditId, int? productId, string? q);
    Task<List<InvAuditSerial>> SaveAuditSerialsAsync(int auditId, int productId, List<InvAuditSerialInput> serials, bool viewOnly, string actor);
    Task<InvAuditSerial> ScanAuditSerialAsync(int auditId, int productId, string serialNo, string? invCodeActual, bool viewOnly, string actor);
    Task<BizOpResult> DeleteAuditSerialAsync(int auditId, int serialId, bool viewOnly, string actor);
    Task<BizOpResult> ApproveAuditAsync(int id, string actor);
    Task<BizOpResult> FinishAuditAsync(int id, string actor);
    Task<BizOpResult> CancelAuditAsync(int id, string actor);
    Task<List<InvBalanceLot>> ListBalanceLotsAsync(int? warehouseId, int? productId);
    Task<List<InvBalanceSerial>> ListBalanceSerialsAsync(int? warehouseId, int? productId);

    // ── Màn 6: ExportCross (Xuất chéo — đổi KH / tách từ phiếu xuất gốc đã APPROVE) ──
    Task<List<StockDoc>> ListExportCrossAsync(ExportCrossFilter filter);
    Task<List<StockDoc>> ListExportCrossRootCandidatesAsync();
    Task<StockDoc?> GetExportCrossAsync(int id);
    Task<StockDoc> SaveExportCrossAsync(StockDoc input, List<StockDocLine>? lines, string actor, bool isPartialUpdate = false);
    Task<StockDoc> SaveAndApprExportCrossAsync(StockDoc input, List<StockDocLine> lines, string actor);
    Task<BizOpResult> ApproveExportCrossAsync(int id, string actor);
    Task<BizOpResult> CancelExportCrossAsync(int id, string actor);
}

public class Wave3Service(AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2) : IWave3Service
{
    private static readonly HashSet<string> ValidOrderTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ORDERSO", "ORDERDL", "ORDERSR", "RO", "SHIPORDER"
    };

    // ═══════════════════════════════════════════════════════════
    // MÀN 1: Lst_Product — Tra cứu & chọn hàng hóa xuất kho
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<ProductOutLookupRow>> SearchProductsForOutAsync(ProductOutFilter f)
    {
        var query = db.Products.AsQueryable();

        // Exact '=' cho tra mã trực tiếp
        if (!string.IsNullOrWhiteSpace(f.ProductCode))
        {
            var codeUpper = f.ProductCode.Trim().ToUpper();
            query = query.Where(p => p.Code.ToUpper() == codeUpper
                || (p.ProductCodeUser != null && p.ProductCodeUser.ToUpper() == codeUpper));
        }

        if (f.FlagActive.HasValue)
            query = query.Where(p => p.FlagActive == f.FlagActive.Value);

        // EF.Functions.Like cho ASCII; tiếng Việt có dấu (Ắ/Đ...) được lọc bổ sung bằng OrdinalIgnoreCase để tránh bẫy Unicode của SQLite
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(p =>
                EF.Functions.Like(p.Code, pat)
                || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat))
                || EF.Functions.Like(p.Name, pat)
                || (p.Barcode != null && EF.Functions.Like(p.Barcode, pat)));
        }

        var rawList = await query.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.ProductGrpCode))
        {
            var grp = f.ProductGrpCode.Trim();
            rawList = rawList.Where(p =>
                string.Equals(p.ProductGrpCode, grp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.Category, grp, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
        {
            rawList = rawList.Where(p =>
                p.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (p.ProductCodeUser?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || p.Name.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (p.Barcode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var total = rawList.Count;
        var items = rawList.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var balances = await wms.BalancesAsync(f.WarehouseId);
        var stockByProd = balances.GroupBy(b => b.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));
        var whMaxByProd = balances
            .GroupBy(b => b.ProductId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Qty).First().Warehouse);

        var rows = items.Select(p =>
        {
            stockByProd.TryGetValue(p.Id, out var qtyOk);
            whMaxByProd.TryGetValue(p.Id, out var whMax);
            var isCombo = string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase);
            return new ProductOutLookupRow(
                p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.ProductCodeBase ?? p.Code, p.ProductCodeRoot ?? p.Code,
                p.Name, p.ProductGrpCode ?? p.Category, p.ProductType, p.Uom, p.ValConvert <= 0 ? 1m : p.ValConvert,
                p.CostPrice, p.SalePrice, p.VatRate, isCombo ? 0 : qtyOk, whMax,
                p.FlagLot, p.FlagSerial, isCombo, p.FlagActive);
        }).ToList();

        return new PagedResult<ProductOutLookupRow>(rows, total, page, pageSize);
    }

    public async Task<BizOpResult> QuickAddProductToInvOutAsync(int docId, int productId, int qty, decimal? unitPrice, string? actualLocation, string? lotNo, string? serialNo, string actor)
    {
        if (qty <= 0)
            return new(false, "Số lượng xuất phải > 0.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (prod == null)
            return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound");
        if (!prod.FlagActive)
            return new(false, $"Hàng hóa '{prod.Code}' đã ngừng kinh doanh.", "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch");

        return await inv.AddInvOutLineAsync(docId, new StockDocLine
        {
            ProductId = productId,
            Quantity = qty,
            UnitPrice = unitPrice ?? prod.SalePrice,
            UpInv = prod.CostPrice,
            VatRate = prod.VatRate,
            UnitCode = prod.Uom,
            ActualLocation = actualLocation,
            LotNo = lotNo,
            SerialNo = serialNo,
            FlagLot = prod.FlagLot || !string.IsNullOrWhiteSpace(lotNo),
            FlagSerial = prod.FlagSerial || !string.IsNullOrWhiteSpace(serialNo)
        }, actor);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 2: ProductInformation — Lô & Serial KH trả hàng
    // ═══════════════════════════════════════════════════════════

    public Task<InvCusReturn?> GetCusReturnInfoAsync(int cusReturnId) => w2.GetCusReturnAsync(cusReturnId);

    public async Task<List<InvCusReturnLot>> GetCusReturnLotsAsync(int cusReturnId, int? productId = null)
    {
        var q = db.InvCusReturnLots.Include(x => x.Product).Where(x => x.CusReturnId == cusReturnId);
        if (productId.HasValue && productId.Value > 0) q = q.Where(x => x.ProductId == productId.Value);
        return await q.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    }

    public async Task<List<InvCusReturnSerial>> GetCusReturnSerialsAsync(int cusReturnId, int? productId = null)
    {
        var q = db.InvCusReturnSerials.AsNoTracking().Include(x => x.Product).Where(x => x.CusReturnId == cusReturnId);
        if (productId.HasValue && productId.Value > 0) q = q.Where(x => x.ProductId == productId.Value);
        return await q.OrderBy(x => x.Id).ToListAsync();
    }

    public async Task<InvCusReturnLot> SaveCusReturnLotAsync(int cusReturnId, InvCusReturnLot input, string actor)
    {
        var doc = await db.InvCusReturns.Include(d => d.Warehouse).Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == cusReturnId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", "Không tìm thấy phiếu khách hàng trả hàng.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus", "Chỉ được cập nhật Lô khi phiếu đang ở trạng thái PENDING.");
        var prod = input.ProductId > 0 ? await db.Products.FirstOrDefaultAsync(p => p.Id == input.ProductId && p.FlagActive) : null;
        if (prod == null)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch", "Hàng hóa không tồn tại hoặc đã ngừng kinh doanh.");
        if (string.IsNullOrWhiteSpace(input.ProductLotNo))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues", "Số lô (ProductLotNo) không được trống.");
        if (input.Qty <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues", "Số lượng lô trả lại phải > 0.");

        var lotNo = input.ProductLotNo.Trim();
        var now = DateTime.Now;
        var entity = input.Id > 0
            ? await db.InvCusReturnLots.FirstOrDefaultAsync(x => x.Id == input.Id && x.CusReturnId == cusReturnId)
            : await db.InvCusReturnLots.FirstOrDefaultAsync(x => x.CusReturnId == cusReturnId && x.ProductId == input.ProductId && x.ProductLotNo.ToUpper() == lotNo.ToUpper());

        if (entity == null)
        {
            entity = new InvCusReturnLot { CusReturnId = cusReturnId, ProductId = input.ProductId };
            db.InvCusReturnLots.Add(entity);
        }
        entity.ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code;
        entity.ProductLotNo = lotNo;
        entity.Qty = input.Qty;
        entity.InvCodeInActual = string.IsNullOrWhiteSpace(input.InvCodeInActual) ? doc.Warehouse?.Code : input.InvCodeInActual.Trim();
        entity.ProductionDate = input.ProductionDate;
        entity.ExpiredDate = input.ExpiredDate;
        entity.ValDateExpired = input.ExpiredDate.HasValue ? (int)(input.ExpiredDate.Value.Date - DateTime.Today).TotalDays : input.ValDateExpired;
        entity.Status = "PENDING";
        entity.LogLuAt = now;
        entity.LogLuBy = actor;
        await db.SaveChangesAsync();

        await SyncCusReturnLineFromInstAsync(doc, prod, now, actor);
        return await db.InvCusReturnLots.Include(x => x.Product).FirstAsync(x => x.Id == entity.Id);
    }

    public async Task<BizOpResult> DeleteCusReturnLotAsync(int cusReturnId, int lotId, string actor)
    {
        var doc = await db.InvCusReturns.Include(d => d.Warehouse).Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == cusReturnId);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending)
            return new(false, "Chỉ được xóa Lô khi phiếu đang ở trạng thái PENDING.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus");
        var lot = await db.InvCusReturnLots.FirstOrDefaultAsync(x => x.Id == lotId && x.CusReturnId == cusReturnId);
        if (lot == null) return new(false, "Không tìm thấy dòng Lô.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InventoryInInstLotNotFound");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == lot.ProductId);
        db.InvCusReturnLots.Remove(lot);
        await db.SaveChangesAsync();
        if (prod != null) await SyncCusReturnLineFromInstAsync(doc, prod, DateTime.Now, actor);
        return new(true, $"Đã xóa lô {lot.ProductLotNo}.");
    }

    public async Task<InvCusReturnSerial> SaveCusReturnSerialAsync(int cusReturnId, InvCusReturnSerial input, string actor)
    {
        var doc = await db.InvCusReturns.Include(d => d.Warehouse).Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == cusReturnId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", "Không tìm thấy phiếu khách hàng trả hàng.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus", "Chỉ được cập nhật Serial khi phiếu đang ở trạng thái PENDING.");
        var prod = input.ProductId > 0 ? await db.Products.FirstOrDefaultAsync(p => p.Id == input.ProductId && p.FlagActive) : null;
        if (prod == null)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch", "Hàng hóa không tồn tại hoặc đã ngừng kinh doanh.");
        if (string.IsNullOrWhiteSpace(input.SerialNo))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues", "Số Serial không được trống.");

        var sn = input.SerialNo.Trim();
        var snUpper = sn.ToUpper();
        if (await db.InvCusReturnSerials.AnyAsync(x => x.CusReturnId == cusReturnId && x.ProductId == input.ProductId && x.SerialNo.ToUpper() == snUpper && x.Id != input.Id))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnInstSerialTbl_SerialNoExistDtl", $"Serial '{sn}' đã tồn tại trên phiếu trả hàng này.");

        var now = DateTime.Now;
        var entity = new InvCusReturnSerial
        {
            CusReturnId = cusReturnId,
            ProductId = input.ProductId,
            ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
            SerialNo = sn,
            ProductLotNo = input.ProductLotNo?.Trim(),
            InvCodeInActual = string.IsNullOrWhiteSpace(input.InvCodeInActual) ? doc.Warehouse?.Code : input.InvCodeInActual.Trim(),
            Status = "PENDING",
            LogLuAt = now,
            LogLuBy = actor
        };
        db.InvCusReturnSerials.Add(entity);
        await db.SaveChangesAsync();

        await SyncCusReturnLineFromInstAsync(doc, prod, now, actor);
        return await db.InvCusReturnSerials.Include(x => x.Product).FirstAsync(x => x.Id == entity.Id);
    }

    public async Task<BizOpResult> DeleteCusReturnSerialAsync(int cusReturnId, int serialId, string actor)
    {
        var doc = await db.InvCusReturns.Include(d => d.Warehouse).Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == cusReturnId);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending)
            return new(false, "Chỉ được xóa Serial khi phiếu đang ở trạng thái PENDING.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus");
        var ser = await db.InvCusReturnSerials.FirstOrDefaultAsync(x => x.Id == serialId && x.CusReturnId == cusReturnId);
        if (ser == null) return new(false, "Không tìm thấy dòng Serial.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InventoryInInstSerialNotFound");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == ser.ProductId);
        db.InvCusReturnSerials.Remove(ser);
        await db.SaveChangesAsync();
        if (prod != null) await SyncCusReturnLineFromInstAsync(doc, prod, DateTime.Now, actor);
        return new(true, $"Đã xóa Serial {ser.SerialNo}.");
    }

    private async Task SyncCusReturnLineFromInstAsync(InvCusReturn doc, Product prod, DateTime now, string actor)
    {
        var lots = await db.InvCusReturnLots.AsNoTracking().Where(x => x.CusReturnId == doc.Id && x.ProductId == prod.Id).ToListAsync();
        var serials = await db.InvCusReturnSerials.AsNoTracking().Where(x => x.CusReturnId == doc.Id && x.ProductId == prod.Id).ToListAsync();
        var line = doc.Lines.FirstOrDefault(l => l.ProductId == prod.Id);

        if (line == null && lots.Count == 0 && serials.Count == 0) return;

        if (line == null)
        {
            line = new InvCusReturnLine
            {
                CusReturnId = doc.Id,
                ProductId = prod.Id,
                ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                ActualLocation = doc.Warehouse?.Code,
                UnitCode = prod.Uom,
                UpCusReturn = prod.SalePrice,
                UpCusReturnDesc = 0m,
                VatRateCode = prod.VatRateCode,
                VatRate = prod.VatRate,
                StatusDtl = "PENDING"
            };
            doc.Lines.Add(line);
        }

        line.FlagLot = lots.Count > 0 || prod.FlagLot;
        line.LotNo = lots.Count > 0 ? string.Join(", ", lots.Select(x => x.ProductLotNo).Distinct()) : null;
        line.FlagSerial = serials.Count > 0 || prod.FlagSerial;
        line.SerialNo = serials.Count > 0 ? string.Join(", ", serials.Select(x => x.SerialNo).Distinct()) : null;

        var firstLoc = lots.Select(x => x.InvCodeInActual).Concat(serials.Select(x => x.InvCodeInActual))
            .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));
        if (!string.IsNullOrWhiteSpace(firstLoc))
            line.ActualLocation = firstLoc.Trim();

        if (lots.Count > 0) line.Qty = lots.Sum(x => x.Qty);
        else if (serials.Count > 0) line.Qty = serials.Count;

        var afterPerUnit = Math.Max(0m, line.UpCusReturn - line.UpCusReturnDesc);
        line.ValCusReturn = Math.Round(line.Qty * line.UpCusReturn, 2);
        line.ValCusReturnDesc = Math.Round(line.Qty * line.UpCusReturnDesc, 2);
        line.ValVat = Math.Round(line.Qty * afterPerUnit * (line.VatRate / 100m), 2);
        line.ValCusReturnAfterDesc = Math.Round(line.Qty * afterPerUnit + line.ValVat, 2);
        line.LogLuAt = now;
        line.LogLuBy = actor;

        doc.TotalValCusReturn = doc.Lines.Sum(l => l.ValCusReturn);
        doc.TotalValCusReturnDesc = doc.Lines.Sum(l => l.ValCusReturnDesc);
        doc.TotalValVat = doc.Lines.Sum(l => l.ValVat);
        doc.TotalValCusReturnAfterDesc = doc.Lines.Sum(l => l.ValCusReturnAfterDesc);
        doc.UpdatedAt = now; doc.UpdatedBy = actor; doc.LogLuAt = now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 4: GetProductSearchOrder — Tìm hàng theo Đơn hàng / RefNo
    // ═══════════════════════════════════════════════════════════

    public async Task<List<SalesOrder>> ListSalesOrdersAsync(string? q = null, string? orderType = null)
    {
        var query = db.SalesOrders.Include(o => o.Warehouse).Include(o => o.Lines).ThenInclude(l => l.Product).AsQueryable();
        if (!string.IsNullOrWhiteSpace(orderType))
        {
            var ot = orderType.Trim().ToUpper();
            query = query.Where(o => o.OrderType.ToUpper() == ot);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(o => EF.Functions.Like(o.OrderNo, pat)
                || (o.CustomerCode != null && EF.Functions.Like(o.CustomerCode, pat))
                || (o.CustomerName != null && EF.Functions.Like(o.CustomerName, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(o => o.OrderDate).ToListAsync();
    }

    public async Task<SalesOrder> CreateSalesOrderAsync(SalesOrder input, List<SalesOrderLine> lines, string actor)
    {
        // LocalAdapter: Skycic tách module Order riêng (không nằm trong Error.idN.Inventory.cs)
        if (string.IsNullOrWhiteSpace(input.OrderNo))
            throw new SkycicBizException("LocalAdapter.Ord_OrderSO_InvalidOrderNo", "Số đơn hàng (OrderNo / RefNo) không được trống.");
        var orderNo = input.OrderNo.Trim();
        var orderType = string.IsNullOrWhiteSpace(input.OrderType) ? "ORDERSO" : input.OrderType.Trim().ToUpperInvariant();
        if (!ValidOrderTypes.Contains(orderType))
            throw new SkycicBizException("LocalAdapter.Ord_OrderSO_InvalidOrderType", $"OrderType '{orderType}' không hợp lệ.");
        if (await db.SalesOrders.AnyAsync(o => o.OrderNo.ToUpper() == orderNo.ToUpper()))
            throw new SkycicBizException("LocalAdapter.Ord_OrderSO_Duplicate", $"Đơn hàng '{orderNo}' đã tồn tại.");
        if (lines == null || lines.Count == 0)
            throw new SkycicBizException("LocalAdapter.Ord_OrderSO_EmptyLines", "Đơn hàng phải có ít nhất 1 dòng hàng.");

        var prods = await db.Products.ToDictionaryAsync(p => p.Id);
        var so = new SalesOrder
        {
            OrderNo = orderNo,
            OrderNoSys = string.IsNullOrWhiteSpace(input.OrderNoSys) ? $"SYS-{orderNo}" : input.OrderNoSys.Trim(),
            OrderType = orderType,
            CustomerCode = input.CustomerCode?.Trim(),
            CustomerName = input.CustomerName?.Trim(),
            WarehouseId = input.WarehouseId,
            Status = InvFormStatus.Approve,
            OrderDate = input.OrderDate == default ? DateTime.Now : input.OrderDate,
            Remark = input.Remark?.Trim(),
            CreatedBy = actor,
            CreatedAt = DateTime.Now
        };
        foreach (var l in lines)
        {
            if (l.ProductId <= 0 || !prods.TryGetValue(l.ProductId, out var p))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound", $"Hàng hóa Id={l.ProductId} không tồn tại.");
            if (l.QtyAppr <= 0)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues", $"Số lượng đặt hàng của {p.Code} phải > 0.");
            so.Lines.Add(new SalesOrderLine
            {
                ProductId = p.Id,
                UnitCode = string.IsNullOrWhiteSpace(l.UnitCode) ? p.Uom : l.UnitCode.Trim(),
                QtyAppr = l.QtyAppr,
                UpSell = l.UpSell > 0 ? l.UpSell : p.SalePrice,
                Remark = l.Remark?.Trim()
            });
        }
        db.SalesOrders.Add(so);
        await db.SaveChangesAsync();
        return await db.SalesOrders.Include(o => o.Warehouse).Include(o => o.Lines).ThenInclude(l => l.Product).FirstAsync(o => o.Id == so.Id);
    }

    public async Task<List<OrderProductSearchRow>> SearchOrderProductsAsync(OrderProductSearchFilter f)
    {
        var query = db.SalesOrderLines
            .Include(l => l.SalesOrder)
            .Include(l => l.Product)
            .Where(l => l.SalesOrder.Status == InvFormStatus.Approve)
            .AsQueryable();

        // Exact '=' cho RefNo & RefType & ProductCode
        if (!string.IsNullOrWhiteSpace(f.RefNo))
        {
            var rn = f.RefNo.Trim().ToUpper();
            query = query.Where(l => l.SalesOrder.OrderNo.ToUpper() == rn || l.SalesOrder.OrderNoSys.ToUpper() == rn);
        }
        if (!string.IsNullOrWhiteSpace(f.RefType))
        {
            var rt = f.RefType.Trim().ToUpper();
            query = query.Where(l => l.SalesOrder.OrderType.ToUpper() == rt);
        }
        if (!string.IsNullOrWhiteSpace(f.ProductCode))
        {
            var pc = f.ProductCode.Trim().ToUpper();
            query = query.Where(l => l.Product.Code.ToUpper() == pc
                || (l.Product.ProductCodeUser != null && l.Product.ProductCodeUser.ToUpper() == pc));
        }
        // EF.Functions.Like cho ASCII; Unicode lọc bộ nhớ tránh SQLite LIKE phân biệt hoa thường dấu
        var pkTrim = f.ProductKey?.Trim();
        if (!string.IsNullOrWhiteSpace(pkTrim) && pkTrim.All(c => c < 128))
        {
            var pat = $"%{pkTrim}%";
            query = query.Where(l => EF.Functions.Like(l.Product.Code, pat)
                || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, pat))
                || EF.Functions.Like(l.Product.Name, pat));
        }

        var lines = await query.AsNoTracking().OrderBy(l => l.SalesOrder.OrderNo).ThenBy(l => l.Product.Code).ToListAsync();
        if (!string.IsNullOrWhiteSpace(pkTrim) && !pkTrim.All(c => c < 128))
        {
            lines = lines.Where(l =>
                l.Product.Code.Contains(pkTrim, StringComparison.OrdinalIgnoreCase)
                || (l.Product.ProductCodeUser?.Contains(pkTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || l.Product.Name.Contains(pkTrim, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var orderNos = lines.Select(l => l.SalesOrder.OrderNo.ToUpper()).Distinct().ToList();

        // Tính tổng đã xuất thực tế từ các phiếu xuất đã APPROVE (Status == Posted) gắn với RefNo
        var issuedLines = orderNos.Count == 0
            ? new List<(string? RefNo, int ProductId, int Quantity)>()
            : (await db.DocLines
                .Include(dl => dl.Doc)
                .Where(dl => dl.Doc.Type == DocType.Out
                    && dl.Doc.Status == DocStatus.Posted
                    && dl.Doc.RefNo != null
                    && orderNos.Contains(dl.Doc.RefNo.ToUpper()))
                .Select(dl => new { dl.Doc.RefNo, dl.ProductId, dl.Quantity })
                .ToListAsync())
                .Select(x => (x.RefNo, x.ProductId, x.Quantity))
                .ToList();

        var balances = await wms.BalancesAsync(f.WarehouseId);
        var stockByProd = balances.GroupBy(b => b.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        return lines.Select(l =>
        {
            var p = l.Product;
            var so = l.SalesOrder;
            var issued = (decimal)issuedLines
                .Where(x => string.Equals(x.RefNo, so.OrderNo, StringComparison.OrdinalIgnoreCase) && x.ProductId == l.ProductId)
                .Sum(x => x.Quantity);
            var avail = Math.Max(0m, l.QtyAppr - issued);
            stockByProd.TryGetValue(p.Id, out var qtyOk);
            var isCombo = string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase);

            return new OrderProductSearchRow(
                so.Id, so.OrderNo, so.OrderNoSys, so.OrderType, so.CustomerCode, so.CustomerName,
                p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.ProductCodeBase ?? p.Code, p.ProductCodeRoot ?? p.Code,
                p.Name, l.UnitCode ?? p.Uom, l.UpSell, p.ValConvert <= 0 ? 1m : p.ValConvert,
                p.FlagLot, p.FlagSerial, isCombo, isCombo ? 0 : qtyOk, l.QtyAppr, issued, avail);
        }).ToList();
    }

    public async Task<BizOpResult> AddOrderProductsToInvOutAsync(int docId, string refNo, string refType, List<OrderLinePickReq> picks, string actor)
    {
        if (picks == null || picks.Count == 0)
            return new(false, "Không có hàng hóa nào được chọn từ đơn hàng.", "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound");

        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo");
        if (doc.Status != DocStatus.Draft)
            return new(false, "Chỉ thêm hàng từ đơn hàng khi phiếu xuất đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus");

        var pickOrders = picks.Select(x => x.OrderNo?.Trim()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var effectiveRefNo = !string.IsNullOrWhiteSpace(refNo) ? refNo.Trim() : (pickOrders.Count == 1 ? pickOrders[0] : null);
        var orderRows = await SearchOrderProductsAsync(new OrderProductSearchFilter
        {
            RefNo = effectiveRefNo,
            RefType = string.IsNullOrWhiteSpace(refType) ? null : refType,
            WarehouseId = doc.FromWarehouseId
        });
        if (pickOrders.Count > 0)
        {
            var set = new HashSet<string>(pickOrders!, StringComparer.OrdinalIgnoreCase);
            orderRows = orderRows.Where(r => set.Contains(r.OrderNo)).ToList();
        }
        if (orderRows.Count == 0)
            return new(false, $"Không tìm thấy đơn hàng '{effectiveRefNo ?? string.Join(",", pickOrders)}' đã duyệt.", "LocalAdapter.Ord_OrderSO_NotFound");

        var firstOrder = orderRows[0];
        if (string.IsNullOrWhiteSpace(doc.RefNo))
        {
            doc.RefNo = firstOrder.OrderNo;
            doc.RefNoSys = firstOrder.OrderNoSys;
            doc.RefType = firstOrder.OrderType;
            doc.OrderNo = firstOrder.OrderNo;
            doc.OrderNoSys = firstOrder.OrderNoSys;
            doc.OrderType = firstOrder.OrderType;
            if (string.IsNullOrWhiteSpace(doc.CustomerCode) && !string.IsNullOrWhiteSpace(firstOrder.CustomerCode))
            {
                doc.CustomerCode = firstOrder.CustomerCode;
                doc.PartnerName = firstOrder.CustomerName ?? firstOrder.CustomerCode;
            }
            await db.SaveChangesAsync();
        }

        var prodCosts = await db.Products.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.CostPrice);
        int added = 0;
        foreach (var pick in picks)
        {
            if (pick.Qty <= 0 || pick.Qty != Math.Truncate(pick.Qty))
                return new(false, "Số lượng chọn xuất phải là số nguyên dương.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues");
            var row = !string.IsNullOrWhiteSpace(pick.OrderNo)
                ? orderRows.FirstOrDefault(r => r.ProductId == pick.ProductId && string.Equals(r.OrderNo, pick.OrderNo.Trim(), StringComparison.OrdinalIgnoreCase))
                : orderRows.FirstOrDefault(r => r.ProductId == pick.ProductId);
            if (row == null)
                return new(false, $"Hàng hóa Id={pick.ProductId} không thuộc đơn '{pick.OrderNo ?? effectiveRefNo}'.", "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound");
            if (pick.Qty > row.QtyInvOutAvail)
                return new(false, $"Hàng {row.ProductCode} chọn ({pick.Qty}) vượt quá SL còn lại trên đơn ({row.QtyInvOutAvail}).", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues");

            prodCosts.TryGetValue(pick.ProductId, out var costPrice);
            var res = await inv.AddInvOutLineAsync(docId, new StockDocLine
            {
                ProductId = pick.ProductId,
                Quantity = (int)pick.Qty,
                UnitPrice = pick.UnitPrice ?? row.UpSell,
                UpInv = costPrice,
                UnitCode = row.UnitCode,
                ActualLocation = pick.ActualLocation,
                Remark = $"Theo đơn {row.OrderNo}"
            }, actor);
            if (!res.Ok) return res;
            added++;
        }

        return new(true, $"Đã nạp {added} mặt hàng từ đơn {firstOrder.OrderNo} vào phiếu xuất {doc.Code}.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 3 & 5: Kiểm kê kho — InvF_InvAudit, LoKiemKe, SerialKiemKe
    // ═══════════════════════════════════════════════════════════

    public async Task<List<InvAudit>> ListAuditsAsync(string? q, InvFormStatus? status, int? warehouseId)
    {
        var query = db.InvAudits
            .Include(a => a.Warehouse)
            .Include(a => a.Lines)
            .Include(a => a.Lots)
            .Include(a => a.Serials)
            .AsQueryable();
        if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        if (warehouseId.HasValue) query = query.Where(a => a.WarehouseId == warehouseId.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(a => EF.Functions.Like(a.Code, pat)
                || (a.Remark != null && EF.Functions.Like(a.Remark, pat))
                || (a.CreatedBy != null && EF.Functions.Like(a.CreatedBy, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(a => a.CreatedAt).ToListAsync();
    }

    public Task<InvAudit?> GetAuditAsync(int id) =>
        db.InvAudits
            .Include(a => a.Warehouse)
            .Include(a => a.Lines).ThenInclude(l => l.Product)
            .Include(a => a.Lots).ThenInclude(l => l.Product)
            .Include(a => a.Serials).ThenInclude(s => s.Product)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<InvAudit> SaveAuditAsync(InvAudit input, List<InvAuditLine>? lines, bool autoPopulateFromStock, string actor)
    {
        var now = DateTime.Now;
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.WarehouseId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_InvCodeActualNotFound", "Chưa chọn Kho kiểm kê hợp lệ (InvCodeAudit).");

        InvAudit audit;
        var isNew = input.Id <= 0;
        if (!isNew)
        {
            audit = await db.InvAudits.Include(a => a.Lines).Include(a => a.Lots).Include(a => a.Serials)
                .FirstOrDefaultAsync(a => a.Id == input.Id)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
            if (audit.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus",
                    $"Phiếu kiểm kê {audit.Code} đang ở trạng thái {audit.Status.ToString().ToUpperInvariant()}, chỉ cho sửa khi PENDING.");
        }
        else
        {
            var code = string.IsNullOrWhiteSpace(input.Code)
                ? $"KK{now:yyMMdd}-{await db.InvAudits.CountAsync() + 1:D3}"
                : input.Code.Trim();
            if (await db.InvAudits.AnyAsync(a => a.Code.ToUpper() == code.ToUpper()))
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoExist", $"Số phiếu kiểm kê '{code}' đã tồn tại.");
            audit = new InvAudit
            {
                Code = code,
                Status = InvFormStatus.Pending,
                CreatedAt = now,
                CreatedBy = actor,
                UserCodeCreate = string.IsNullOrWhiteSpace(input.UserCodeCreate) ? actor : input.UserCodeCreate.Trim(),
                UserNameCreate = string.IsNullOrWhiteSpace(input.UserNameCreate) ? actor : input.UserNameCreate.Trim()
            };
            db.InvAudits.Add(audit);
        }

        audit.WarehouseId = wh.Id;
        if (input.Remark != null || isNew) audit.Remark = input.Remark?.Trim();
        audit.UpdatedAt = now;
        audit.UpdatedBy = actor;
        audit.LogLuAt = now;
        audit.LogLuBy = actor;

        if (lines != null && lines.Count > 0)
        {
            var prods = await db.Products.ToDictionaryAsync(p => p.Id);
            if (!isNew && audit.Lines.Count > 0)
            {
                db.InvAuditLines.RemoveRange(audit.Lines);
                audit.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                if (!prods.TryGetValue(raw.ProductId, out var p))
                    throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", $"Hàng hóa Id={raw.ProductId} không tồn tại.");
                if (raw.QtyActual < 0 || raw.QtyInit < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTblInvalid", "Số lượng kiểm kê không được âm.");
                var action = ComputeInventoryAction(raw.FlagExist, raw.QtyInit, raw.QtyActual, raw.InvCodeInit ?? wh.Code, raw.InvCodeActual ?? wh.Code);
                audit.Lines.Add(new InvAuditLine
                {
                    ProductId = p.Id,
                    InvCodeInit = string.IsNullOrWhiteSpace(raw.InvCodeInit) ? wh.Code : raw.InvCodeInit.Trim(),
                    InvCodeActual = string.IsNullOrWhiteSpace(raw.InvCodeActual) ? wh.Code : raw.InvCodeActual.Trim(),
                    QtyInit = raw.QtyInit,
                    QtyActual = raw.QtyActual,
                    UpAudit = raw.UpAudit > 0 ? raw.UpAudit : p.CostPrice,
                    ValAudit = raw.QtyActual * (raw.UpAudit > 0 ? raw.UpAudit : p.CostPrice),
                    VatRate = raw.VatRate,
                    UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? p.Uom : raw.UnitCode.Trim(),
                    InventoryAction = action,
                    FlagExist = raw.FlagExist,
                    FlagAudit = true,
                    StatusDtl = "PENDING",
                    Remark = raw.Remark?.Trim(),
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }
        else if (isNew && autoPopulateFromStock)
        {
            var bals = await wms.BalancesAsync(wh.Id);
            var balLots = await db.InvBalanceLots.AsNoTracking().Where(x => x.WarehouseId == wh.Id && x.QtyTotalOk > 0).ToListAsync();
            var balSerials = await db.InvBalanceSerials.AsNoTracking().Where(x => x.WarehouseId == wh.Id && x.Status == "AVAILABLE").ToListAsync();
            var prods = await db.Products.ToDictionaryAsync(p => p.Id);

            foreach (var b in bals)
            {
                prods.TryGetValue(b.ProductId, out var p);
                audit.Lines.Add(new InvAuditLine
                {
                    ProductId = b.ProductId,
                    InvCodeInit = wh.Code,
                    InvCodeActual = wh.Code,
                    QtyInit = b.Qty,
                    QtyActual = b.Qty,
                    UpAudit = b.CostPrice,
                    ValAudit = b.Qty * b.CostPrice,
                    UnitCode = b.Uom,
                    InventoryAction = "NORMAL",
                    FlagExist = true,
                    FlagAudit = false,
                    StatusDtl = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
            foreach (var lot in balLots)
            {
                audit.Lots.Add(new InvAuditLot
                {
                    ProductId = lot.ProductId,
                    InvCodeInit = lot.InvCode,
                    InvCodeActual = lot.InvCode,
                    ProductLotNo = lot.ProductLotNo,
                    ProductLotNoActual = lot.ProductLotNo,
                    QtyInit = lot.QtyTotalOk,
                    QtyActual = lot.QtyTotalOk,
                    ProductionDate = lot.ProductionDate,
                    ExpiredDate = lot.ExpiredDate,
                    FlagExist = true,
                    InventoryAction = "NORMAL",
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
            foreach (var ser in balSerials)
            {
                audit.Serials.Add(new InvAuditSerial
                {
                    ProductId = ser.ProductId,
                    InvCodeInit = ser.InvCode,
                    InvCodeActual = ser.InvCode,
                    SerialNo = ser.SerialNo,
                    SerialNoActual = ser.SerialNo,
                    ProductLotNo = ser.ProductLotNo,
                    FlagExist = true,
                    IsChecked = false,
                    InventoryAction = "NORMAL",
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        return (await GetAuditAsync(audit.Id))!;
    }

    public async Task<List<InvAuditLot>> GetAuditLotsAsync(int auditId, int? productId, string? lotNo, DateTime? expFrom, DateTime? expTo)
    {
        var q = db.InvAuditLots.Include(x => x.Product).Where(x => x.AuditId == auditId);
        if (productId.HasValue && productId.Value > 0) q = q.Where(x => x.ProductId == productId.Value);
        if (!string.IsNullOrWhiteSpace(lotNo))
        {
            var pat = $"%{lotNo.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ProductLotNo, pat)
                || (x.ProductLotNoActual != null && EF.Functions.Like(x.ProductLotNoActual, pat)));
        }
        if (expFrom.HasValue) q = q.Where(x => x.ExpiredDate >= expFrom.Value.Date);
        if (expTo.HasValue) q = q.Where(x => x.ExpiredDate <= expTo.Value.Date);
        return await q.AsNoTracking().OrderBy(x => x.Product.Code).ThenBy(x => x.ProductLotNo).ToListAsync();
    }

    public async Task<List<InvAuditLot>> SaveAuditLotsAsync(int auditId, int productId, List<InvAuditLotInput> lots, bool viewOnly, string actor)
    {
        if (viewOnly)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", "Chế độ chỉ xem (viewonly=1) không cho phép chỉnh sửa Lô kiểm kê.");
        var audit = await db.InvAudits.Include(a => a.Warehouse).Include(a => a.Lines).Include(a => a.Lots)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus",
                $"Phiếu kiểm kê {audit.Code} đã {audit.Status.ToString().ToUpperInvariant()}, không thể sửa Lô thực tế.");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", "Không tìm thấy hàng hóa.");

        var now = DateTime.Now;
        var existingById = audit.Lots.Where(x => x.ProductId == productId).ToDictionary(x => x.Id);
        var seenIds = new HashSet<int>();

        foreach (var item in lots)
        {
            var qtyActual = item.QtyActual ?? 0m;
            if (qtyActual < 0 || item.QtyInit < 0)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", "Số lượng Lô kiểm kê không được âm.");
            var lotNoInit = (item.ProductLotNo ?? item.ProductLotNoActual ?? "").Trim();
            var lotNoActual = (item.ProductLotNoActual ?? item.ProductLotNo ?? "").Trim();
            if (string.IsNullOrWhiteSpace(lotNoInit) && string.IsNullOrWhiteSpace(lotNoActual))
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", "Số lô (ProductLotNo) không được trống.");

            InvAuditLot target;
            if (item.Id > 0 && existingById.TryGetValue(item.Id, out var found))
            {
                target = found;
                seenIds.Add(found.Id);
            }
            else
            {
                target = new InvAuditLot { AuditId = auditId, ProductId = productId, FlagExist = item.FlagExist, QtyInit = item.QtyInit };
                audit.Lots.Add(target);
            }

            target.InvCodeInit = string.IsNullOrWhiteSpace(item.InvCodeInit) ? (target.InvCodeInit ?? audit.Warehouse?.Code) : item.InvCodeInit.Trim();
            target.InvCodeActual = string.IsNullOrWhiteSpace(item.InvCodeActual) ? (qtyActual == 0 ? "" : target.InvCodeInit) : item.InvCodeActual.Trim();
            target.ProductLotNo = string.IsNullOrWhiteSpace(lotNoInit) ? lotNoActual : lotNoInit;
            target.ProductLotNoActual = qtyActual == 0 && target.FlagExist ? "" : lotNoActual;
            target.QtyActual = qtyActual;
            if (item.ProductionDate.HasValue) target.ProductionDate = item.ProductionDate;
            if (item.ExpiredDate.HasValue) target.ExpiredDate = item.ExpiredDate;
            target.ValDateExpired = target.ExpiredDate.HasValue ? (int)(target.ExpiredDate.Value.Date - DateTime.Today).TotalDays : 0;
            target.InventoryAction = ComputeInventoryAction(target.FlagExist, target.QtyInit, target.QtyActual, target.InvCodeInit, target.InvCodeActual);
            target.Status = "PENDING";
            target.LogLuAt = now;
            target.LogLuBy = actor;
        }

        // Xóa các lô phát sinh mới (FlagExist=false) bị loại khỏi danh sách gửi lên
        var toRemove = existingById.Values.Where(x => !x.FlagExist && !seenIds.Contains(x.Id)).ToList();
        if (toRemove.Count > 0) db.InvAuditLots.RemoveRange(toRemove);

        SyncAuditLineFromLots(audit, prod, now, actor);
        audit.UpdatedAt = now; audit.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await GetAuditLotsAsync(auditId, productId, null, null, null);
    }

    public async Task<InvAuditLot> UpsertAuditLotAsync(int auditId, int productId, InvAuditLotInput input, bool viewOnly, string actor)
    {
        if (viewOnly)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", "Chế độ chỉ xem (viewonly=1) không cho phép chỉnh sửa.");
        var audit = await db.InvAudits.Include(a => a.Warehouse).Include(a => a.Lines).Include(a => a.Lots)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus", "Chỉ được cập nhật Lô khi phiếu đang PENDING hoặc APPROVE (chưa FINISH).");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", "Không tìm thấy hàng hóa.");

        var qtyActual = input.QtyActual ?? 0m;
        if (qtyActual < 0 || input.QtyInit < 0)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", "Số lượng thực tế Lô không được âm.");

        var now = DateTime.Now;
        InvAuditLot? entity = input.Id > 0
            ? audit.Lots.FirstOrDefault(x => x.Id == input.Id && x.ProductId == productId)
            : null;
        var lotNo = (input.ProductLotNoActual ?? input.ProductLotNo ?? entity?.ProductLotNoActual ?? entity?.ProductLotNo ?? "").Trim();
        if (string.IsNullOrWhiteSpace(lotNo))
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", "Số lô không được trống.");
        if (entity == null && input.Id <= 0)
            entity = audit.Lots.FirstOrDefault(x => x.ProductId == productId && x.ProductLotNo.ToUpper() == lotNo.ToUpper());

        if (entity == null)
        {
            entity = new InvAuditLot
            {
                AuditId = auditId, ProductId = productId,
                InvCodeInit = string.IsNullOrWhiteSpace(input.InvCodeInit) ? audit.Warehouse?.Code : input.InvCodeInit.Trim(),
                ProductLotNo = lotNo, QtyInit = input.QtyInit, FlagExist = input.FlagExist && input.QtyInit > 0
            };
            audit.Lots.Add(entity);
        }

        entity.ProductLotNoActual = lotNo;
        entity.InvCodeActual = string.IsNullOrWhiteSpace(input.InvCodeActual) ? (entity.InvCodeInit ?? audit.Warehouse?.Code) : input.InvCodeActual.Trim();
        entity.QtyActual = qtyActual;
        if (input.ProductionDate.HasValue) entity.ProductionDate = input.ProductionDate;
        if (input.ExpiredDate.HasValue) entity.ExpiredDate = input.ExpiredDate;
        entity.ValDateExpired = entity.ExpiredDate.HasValue ? (int)(entity.ExpiredDate.Value.Date - DateTime.Today).TotalDays : 0;
        entity.InventoryAction = ComputeInventoryAction(entity.FlagExist, entity.QtyInit, entity.QtyActual, entity.InvCodeInit, entity.InvCodeActual);
        entity.Status = "PENDING";
        entity.LogLuAt = now; entity.LogLuBy = actor;

        SyncAuditLineFromLots(audit, prod, now, actor);
        audit.UpdatedAt = now; audit.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await db.InvAuditLots.Include(x => x.Product).FirstAsync(x => x.Id == entity.Id);
    }

    public async Task<BizOpResult> DeleteAuditLotAsync(int auditId, int lotId, bool viewOnly, string actor)
    {
        if (viewOnly) return new(false, "Chế độ chỉ xem (viewonly=1).", "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        var audit = await db.InvAudits.Include(a => a.Lines).Include(a => a.Lots).FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            return new(false, "Chỉ xóa/reset Lô khi phiếu chưa FINISH/CANCEL.", "ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus");
        var lot = audit.Lots.FirstOrDefault(x => x.Id == lotId);
        if (lot == null) return new(false, "Không tìm thấy dòng Lô kiểm kê.", "ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == lot.ProductId);
        if (lot.FlagExist)
        {
            lot.QtyActual = 0m;
            lot.ProductLotNoActual = "";
            lot.InvCodeActual = "";
            lot.InventoryAction = "OUT";
            lot.LogLuAt = DateTime.Now; lot.LogLuBy = actor;
        }
        else
        {
            db.InvAuditLots.Remove(lot);
            audit.Lots.Remove(lot);
        }
        if (prod != null) SyncAuditLineFromLots(audit, prod, DateTime.Now, actor);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa kiểm kê thực tế lô {lot.ProductLotNo}.");
    }

    public async Task<List<InvAuditSerial>> GetAuditSerialsAsync(int auditId, int? productId, string? q)
    {
        var query = db.InvAuditSerials.Include(x => x.Product).Where(x => x.AuditId == auditId);
        if (productId.HasValue && productId.Value > 0) query = query.Where(x => x.ProductId == productId.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.SerialNo, pat)
                || (x.SerialNoActual != null && EF.Functions.Like(x.SerialNoActual, pat)));
        }
        return await query.AsNoTracking().OrderBy(x => x.Product.Code).ThenBy(x => x.SerialNo).ToListAsync();
    }

    public async Task<List<InvAuditSerial>> SaveAuditSerialsAsync(int auditId, int productId, List<InvAuditSerialInput> serials, bool viewOnly, string actor)
    {
        if (viewOnly)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", "Chế độ chỉ xem (viewonly=1) không cho phép chỉnh sửa Serial kiểm kê.");
        var audit = await db.InvAudits.Include(a => a.Warehouse).Include(a => a.Lines).Include(a => a.Serials)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus", "Chỉ được cập nhật Serial khi phiếu đang PENDING hoặc APPROVE (chưa FINISH).");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", "Không tìm thấy hàng hóa.");

        var dupCheck = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in serials)
        {
            var actual = (s.SerialNoActual ?? s.SerialNo ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(actual) && s.IsChecked && !dupCheck.Add(actual))
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditInstSerialTbl_SerialNoExistDtl", $"Trùng số Serial thực tế '{actual}'.");
        }

        var now = DateTime.Now;
        var existingById = audit.Serials.Where(x => x.ProductId == productId).ToDictionary(x => x.Id);
        var seenIds = new HashSet<int>();

        foreach (var item in serials)
        {
            var serInit = (item.SerialNo ?? item.SerialNoActual ?? "").Trim();
            var serActual = (item.SerialNoActual ?? "").Trim();
            if (string.IsNullOrWhiteSpace(serInit) && string.IsNullOrWhiteSpace(serActual))
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstSerialNotFound", "Số Serial không được trống.");

            InvAuditSerial target;
            if (item.Id > 0 && existingById.TryGetValue(item.Id, out var found))
            {
                target = found;
                seenIds.Add(found.Id);
            }
            else
            {
                target = new InvAuditSerial { AuditId = auditId, ProductId = productId, FlagExist = item.FlagExist, SerialNo = string.IsNullOrWhiteSpace(serInit) ? serActual : serInit };
                audit.Serials.Add(target);
            }

            target.InvCodeInit = string.IsNullOrWhiteSpace(item.InvCodeInit) ? (target.InvCodeInit ?? audit.Warehouse?.Code) : item.InvCodeInit.Trim();
            target.InvCodeActual = string.IsNullOrWhiteSpace(item.InvCodeActual) ? target.InvCodeInit : item.InvCodeActual.Trim();
            target.SerialNoActual = item.IsChecked ? (string.IsNullOrWhiteSpace(serActual) ? target.SerialNo : serActual) : serActual;
            target.ProductLotNo = item.ProductLotNo?.Trim();
            target.IsChecked = item.IsChecked;
            target.InventoryAction = ComputeSerialAction(target.FlagExist, target.IsChecked, target.SerialNoActual, target.InvCodeInit, target.InvCodeActual);
            target.Status = "PENDING";
            target.LogLuAt = now; target.LogLuBy = actor;
        }

        var toRemove = existingById.Values.Where(x => !x.FlagExist && !seenIds.Contains(x.Id)).ToList();
        if (toRemove.Count > 0) db.InvAuditSerials.RemoveRange(toRemove);

        SyncAuditLineFromSerials(audit, prod, now, actor);
        audit.UpdatedAt = now; audit.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await GetAuditSerialsAsync(auditId, productId, null);
    }

    public async Task<InvAuditSerial> ScanAuditSerialAsync(int auditId, int productId, string serialNo, string? invCodeActual, bool viewOnly, string actor)
    {
        if (viewOnly)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", "Chế độ chỉ xem (viewonly=1) không cho phép quét Serial.");
        if (string.IsNullOrWhiteSpace(serialNo))
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstSerialNotFound", "Số Serial quét không được trống.");
        var audit = await db.InvAudits.Include(a => a.Warehouse).Include(a => a.Lines).Include(a => a.Serials)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus", "Chỉ được quét Serial khi phiếu đang PENDING hoặc APPROVE.");
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", "Không tìm thấy hàng hóa.");

        var sn = serialNo.Trim();
        var snUpper = sn.ToUpper();
        var now = DateTime.Now;
        var locActual = string.IsNullOrWhiteSpace(invCodeActual) ? audit.Warehouse?.Code : invCodeActual.Trim();

        var existing = audit.Serials.FirstOrDefault(s => s.ProductId == productId && s.SerialNo.ToUpper() == snUpper);
        if (existing != null)
        {
            if (existing.IsChecked)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditInstSerialTbl_SerialNoExistDtl", $"Serial '{sn}' đã được quét kiểm kê trước đó.");
            existing.IsChecked = true;
            existing.SerialNoActual = sn;
            existing.InvCodeActual = locActual ?? existing.InvCodeInit;
            existing.InventoryAction = ComputeSerialAction(existing.FlagExist, true, existing.SerialNoActual, existing.InvCodeInit, existing.InvCodeActual);
            existing.LogLuAt = now; existing.LogLuBy = actor;
        }
        else
        {
            if (audit.Serials.Any(s => s.ProductId == productId && s.SerialNoActual != null && s.SerialNoActual.ToUpper() == snUpper))
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditInstSerialTbl_SerialNoExistDtl", $"Serial '{sn}' đã tồn tại trong danh sách thực tế.");
            existing = new InvAuditSerial
            {
                AuditId = auditId, ProductId = productId,
                InvCodeInit = locActual, InvCodeActual = locActual,
                SerialNo = sn, SerialNoActual = sn,
                FlagExist = false, IsChecked = true, InventoryAction = "IN", Status = "PENDING",
                LogLuAt = now, LogLuBy = actor
            };
            audit.Serials.Add(existing);
        }

        SyncAuditLineFromSerials(audit, prod, now, actor);
        audit.UpdatedAt = now; audit.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await db.InvAuditSerials.Include(x => x.Product).FirstAsync(x => x.Id == existing.Id);
    }

    public async Task<BizOpResult> DeleteAuditSerialAsync(int auditId, int serialId, bool viewOnly, string actor)
    {
        if (viewOnly) return new(false, "Chế độ chỉ xem (viewonly=1).", "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        var audit = await db.InvAudits.Include(a => a.Lines).Include(a => a.Serials).FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            return new(false, "Chỉ xóa/hủy kiểm kê Serial khi phiếu chưa FINISH/CANCEL.", "ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus");
        var ser = audit.Serials.FirstOrDefault(x => x.Id == serialId);
        if (ser == null) return new(false, "Không tìm thấy dòng Serial.", "ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstSerialNotFound");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == ser.ProductId);
        if (ser.FlagExist)
        {
            ser.IsChecked = false;
            ser.SerialNoActual = "";
            ser.InventoryAction = "OUT";
            ser.LogLuAt = DateTime.Now; ser.LogLuBy = actor;
        }
        else
        {
            db.InvAuditSerials.Remove(ser);
            audit.Serials.Remove(ser);
        }
        if (prod != null) SyncAuditLineFromSerials(audit, prod, DateTime.Now, actor);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa kết quả kiểm kê Serial {ser.SerialNo}.");
    }

    // Biz/Form.cs:85138+ — Approve chuyển PENDING -> APPROVE để cho phép thực hiện kiểm kê (Action); Finish mới chốt tồn
    public async Task<BizOpResult> ApproveAuditAsync(int id, string actor)
    {
        var audit = await db.InvAudits
            .Include(a => a.Lines)
            .Include(a => a.Lots)
            .Include(a => a.Serials)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status != InvFormStatus.Pending)
            return new(false, $"Phiếu kiểm kê đang ở trạng thái {audit.Status.ToString().ToUpperInvariant()}, chỉ duyệt khi PENDING.", "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        if (audit.Lines.Count == 0 && audit.Lots.Count == 0 && audit.Serials.Count == 0)
            return new(false, "Phiếu kiểm kê chưa có dữ liệu hàng hóa / Lô / Serial.", "ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTblNotFound");

        var now = DateTime.Now;
        foreach (var l in audit.Lines)
        {
            l.StatusDtl = "APPROVE";
            l.LogLuAt = now; l.LogLuBy = actor;
        }
        foreach (var lot in audit.Lots) { lot.Status = "APPROVE"; lot.LogLuAt = now; lot.LogLuBy = actor; }
        foreach (var ser in audit.Serials) { ser.Status = "APPROVE"; ser.LogLuAt = now; ser.LogLuBy = actor; }

        audit.Status = InvFormStatus.Approve;
        audit.ApprovedAt = now; audit.ApprovedBy = actor;
        audit.LogLuAt = now; audit.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã duyệt phiếu kiểm kê {audit.Code} (APPROVE). Tiếp tục thực hiện kiểm kê (Action) và Hoàn tất (FINISH) để cân bằng tồn.");
    }

    // Biz/Form.cs:77649-78150 (InvF_InvAudit_FinishX) — Chặn dòng FlagAudit='0', sinh phiếu IN/OUT điều chỉnh & đồng bộ Lô/Serial
    public async Task<BizOpResult> FinishAuditAsync(int id, string actor)
    {
        var audit = await db.InvAudits
            .Include(a => a.Warehouse)
            .Include(a => a.Lines).ThenInclude(l => l.Product)
            .Include(a => a.Lots)
            .Include(a => a.Serials)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status != InvFormStatus.Approve)
            return new(false, $"Chỉ hoàn thành (FINISH) phiếu kiểm kê đã duyệt (APPROVE). Hiện tại: {audit.Status.ToString().ToUpperInvariant()}.", "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        if (audit.Lines.Any(l => !l.FlagAudit))
            return new(false, "Còn dòng hàng hóa chưa kiểm kê thực tế (FlagAudit = 0). Vui lòng xác nhận Đã kiểm trên màn Thực hiện kiểm kê.",
                "ErridnInventory.InvF_InvAudit_Finish_InvF_InvAuditDtlTbl_ExistFlagAudit");

        // Toàn bộ kiểm kê (phiếu IN/OUT điều chỉnh, lô, serial, trạng thái) trong 1 transaction — lỗi giữa chừng sẽ rollback
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;

        var now = DateTime.Now;
        var inLines = new List<(int productId, int qty, decimal unitPrice, string? lot)>();
        var outLines = new List<(int productId, int qty, decimal unitPrice, string? lot)>();

        foreach (var l in audit.Lines)
        {
            var diff = (int)Math.Round(l.QtyActual - l.QtyInit, MidpointRounding.AwayFromZero);
            if (diff > 0) inLines.Add((l.ProductId, diff, l.UpAudit > 0 ? l.UpAudit : l.Product.CostPrice, null));
            else if (diff < 0) outLines.Add((l.ProductId, -diff, l.UpAudit > 0 ? l.UpAudit : l.Product.CostPrice, null));
            l.StatusDtl = "FINISH";
            l.LogLuAt = now; l.LogLuBy = actor;
        }

        if (outLines.Count > 0)
        {
            var outId = await wms.CreateDocAsync(new StockDoc
            {
                Type = DocType.Out, FromWarehouseId = audit.WarehouseId, InvType = "ADJUST",
                InvAudNo = audit.Code, RefType = "ADJUST", RefNo = audit.Code, RefNoSys = audit.Code,
                CustomerCode = "AUDIT-ADJ", PartnerName = "Điều chỉnh kiểm kê", Note = $"Xuất điều chỉnh kiểm kê {audit.Code}",
                CreatedBy = actor, Date = now
            }, outLines);
            var (okOut, msgOut) = await wms.PostDocAsync(outId);
            if (!okOut) return new(false, $"Không thể xuất điều chỉnh kiểm kê: {msgOut}", "ErridnInventory.InvF_InvAudit_Finish");
            var dOut = await wms.GetDocAsync(outId);
            audit.PostedOutDocCode = dOut?.Code;
        }

        if (inLines.Count > 0)
        {
            var inId = await wms.CreateDocAsync(new StockDoc
            {
                Type = DocType.In, ToWarehouseId = audit.WarehouseId, InvType = "AUDITIN",
                InvAudNo = audit.Code, RefType = "AUDITIN", RefNo = audit.Code, RefNoSys = audit.Code,
                CustomerCode = "AUDIT-ADJ", PartnerName = "Điều chỉnh kiểm kê", Note = $"Nhập điều chỉnh kiểm kê {audit.Code}",
                CreatedBy = actor, Date = now
            }, inLines);
            var (okIn, msgIn) = await wms.PostDocAsync(inId);
            if (!okIn) return new(false, $"Không thể nhập điều chỉnh kiểm kê: {msgIn}", "ErridnInventory.InvF_InvAudit_Finish");
            var dIn = await wms.GetDocAsync(inId);
            audit.PostedInDocCode = dIn?.Code;
        }

        // Nhánh MOVE (Form.cs:78608-78830): sinh lệnh điều chuyển nội bộ InvMoveOrd gắn InvAudNo
        var moveAuditLines = audit.Lines
            .Where(l => string.Equals(l.InventoryAction, "MOVE", StringComparison.OrdinalIgnoreCase) && l.QtyActual > 0)
            .ToList();
        if (moveAuditLines.Count > 0)
        {
            var whCode = audit.Warehouse?.Code ?? "DEFAULT";
            var moCode = $"DC-KK-{audit.Code}";
            var mo = new InvMoveOrd
            {
                Code = moCode,
                MoveOrdType = "AUDIT_MOVE",
                FromWarehouseId = audit.WarehouseId,
                ToWarehouseId = audit.WarehouseId,
                InvAudNo = audit.Code,
                Status = InvFormStatus.Approve,
                Remark = $"Điều chuyển vị trí từ kiểm kê {audit.Code}",
                UserCodeCreate = actor,
                UserNameCreate = actor,
                CreatedBy = actor,
                CreatedAt = now,
                ApprovedBy = actor,
                ApprovedAt = now,
                LogLuAt = now,
                LogLuBy = actor
            };
            foreach (var ml in moveAuditLines)
            {
                var up = ml.UpAudit > 0 ? ml.UpAudit : ml.Product.CostPrice;
                var valMove = Math.Round(ml.QtyActual * up, 2);
                var valVat = Math.Round(valMove * ml.VatRate / 100m, 2);
                mo.Lines.Add(new InvMoveOrdLine
                {
                    ProductId = ml.ProductId,
                    InvCodeOut = string.IsNullOrWhiteSpace(ml.InvCodeInit) ? whCode : ml.InvCodeInit.Trim(),
                    InvCodeIn = string.IsNullOrWhiteSpace(ml.InvCodeActual) ? whCode : ml.InvCodeActual.Trim(),
                    Qty = ml.QtyActual,
                    UpMove = up,
                    ValMove = valMove,
                    VatRate = ml.VatRate,
                    ValVat = valVat,
                    ValAfterVat = valMove + valVat,
                    UnitCode = ml.UnitCode ?? ml.Product.Uom,
                    StatusDtl = "APPROVE",
                    Remark = $"MOVE từ kiểm kê {audit.Code}",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
            db.InvMoveOrds.Add(mo);
        }

        foreach (var lot in audit.Lots)
        {
            lot.Status = "FINISH";
            var invInit = string.IsNullOrWhiteSpace(lot.InvCodeInit) ? (audit.Warehouse?.Code ?? "") : lot.InvCodeInit.Trim();
            var invActual = string.IsNullOrWhiteSpace(lot.InvCodeActual) ? invInit : lot.InvCodeActual.Trim();
            var lotNo = string.IsNullOrWhiteSpace(lot.ProductLotNoActual) ? lot.ProductLotNo : lot.ProductLotNoActual;

            if (string.Equals(lot.InventoryAction, "MOVE", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(invInit, invActual, StringComparison.OrdinalIgnoreCase))
            {
                var srcLot = await db.InvBalanceLots.FirstOrDefaultAsync(b => b.WarehouseId == audit.WarehouseId && b.ProductId == lot.ProductId && b.ProductLotNo == lot.ProductLotNo && b.InvCode == invInit);
                if (srcLot != null) { srcLot.QtyTotalOk = Math.Max(0m, srcLot.QtyTotalOk - lot.QtyInit); srcLot.QtyAvailOk = srcLot.QtyTotalOk; srcLot.UpdatedAt = now; srcLot.LogLuBy = actor; }
            }

            var balLot = await db.InvBalanceLots.FirstOrDefaultAsync(b => b.WarehouseId == audit.WarehouseId && b.ProductId == lot.ProductId && b.ProductLotNo == lotNo && b.InvCode == invActual);
            if (balLot == null && lot.QtyActual > 0)
            {
                db.InvBalanceLots.Add(new InvBalanceLot
                {
                    WarehouseId = audit.WarehouseId, InvCode = invActual, ProductId = lot.ProductId,
                    ProductLotNo = lotNo, QtyTotalOk = lot.QtyActual, QtyAvailOk = lot.QtyActual,
                    ProductionDate = lot.ProductionDate, ExpiredDate = lot.ExpiredDate, ValDateExpired = lot.ValDateExpired,
                    UpdatedAt = now, LogLuBy = actor
                });
            }
            else if (balLot != null)
            {
                balLot.QtyTotalOk = lot.QtyActual;
                balLot.QtyAvailOk = Math.Max(0m, lot.QtyActual - balLot.QtyBlockOk);
                balLot.UpdatedAt = now;
                balLot.LogLuBy = actor;
            }
        }

        foreach (var ser in audit.Serials)
        {
            ser.Status = "FINISH";
            var sn = string.IsNullOrWhiteSpace(ser.SerialNoActual) ? ser.SerialNo : ser.SerialNoActual;
            var invCode = string.IsNullOrWhiteSpace(ser.InvCodeActual) ? (ser.InvCodeInit ?? audit.Warehouse?.Code ?? "") : ser.InvCodeActual;
            var balSer = await db.InvBalanceSerials.FirstOrDefaultAsync(b => b.WarehouseId == audit.WarehouseId && b.ProductId == ser.ProductId && b.SerialNo == ser.SerialNo);
            if (ser.InventoryAction == "OUT" || (!ser.IsChecked && ser.FlagExist))
            {
                if (balSer != null) { balSer.Status = "OUT"; balSer.UpdatedAt = now; balSer.LogLuBy = actor; }
            }
            else if (balSer == null && !string.IsNullOrWhiteSpace(sn))
            {
                db.InvBalanceSerials.Add(new InvBalanceSerial
                {
                    WarehouseId = audit.WarehouseId, InvCode = invCode, ProductId = ser.ProductId,
                    SerialNo = sn, ProductLotNo = ser.ProductLotNo, Status = "AVAILABLE", UpdatedAt = now, LogLuBy = actor
                });
            }
            else if (balSer != null)
            {
                balSer.InvCode = invCode;
                balSer.Status = "AVAILABLE";
                balSer.UpdatedAt = now;
                balSer.LogLuBy = actor;
            }
        }

        audit.Status = InvFormStatus.Finish;
        audit.FinishedAt = now; audit.FinishedBy = actor;
        audit.LogLuAt = now; audit.LogLuBy = actor;
        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return new(true, $"Đã hoàn thành kiểm kê {audit.Code} (FINISH) và cân bằng tồn kho.");
    }

    public async Task<BizOpResult> CancelAuditAsync(int id, string actor)
    {
        var audit = await db.InvAudits.FirstOrDefaultAsync(a => a.Id == id);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status != InvFormStatus.Pending)
            return new(false, $"Không thể hủy phiếu kiểm kê đang ở trạng thái {audit.Status.ToString().ToUpperInvariant()}.", "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        var now = DateTime.Now;
        audit.Status = InvFormStatus.Cancel;
        audit.CancelledAt = now; audit.CancelledBy = actor;
        audit.LogLuAt = now; audit.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã hủy phiếu kiểm kê {audit.Code}.");
    }

    public async Task<List<InvBalanceLot>> ListBalanceLotsAsync(int? warehouseId, int? productId)
    {
        var q = db.InvBalanceLots.AsNoTracking().Include(x => x.Warehouse).Include(x => x.Product).AsQueryable();
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId.Value);
        if (productId.HasValue) q = q.Where(x => x.ProductId == productId.Value);
        return await q.OrderBy(x => x.ProductLotNo).ToListAsync();
    }

    public async Task<List<InvBalanceSerial>> ListBalanceSerialsAsync(int? warehouseId, int? productId)
    {
        var q = db.InvBalanceSerials.AsNoTracking().Include(x => x.Warehouse).Include(x => x.Product).AsQueryable();
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId.Value);
        if (productId.HasValue) q = q.Where(x => x.ProductId == productId.Value);
        return await q.OrderBy(x => x.SerialNo).ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 6: ExportCross — Port 1:1 InvF_InventoryOut_SaveAndAppr_CheoX_New20231208 (Form.cs:32100-33050)
    // Nghiệp vụ thật: Đổi khách hàng / Tách 1 phần hoặc toàn bộ từ phiếu xuất gốc đã APPROVE trên CÙNG kho xuất (không trừ tồn lần 2).
    // ═══════════════════════════════════════════════════════════

    public async Task<List<StockDoc>> ListExportCrossAsync(ExportCrossFilter f)
    {
        var query = db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.Out && (d.InvType == "XUATCHEO" || !string.IsNullOrEmpty(d.InvOutNoRoot)));

        if (f.Status.HasValue) query = query.Where(d => d.Status == f.Status.Value);
        if (f.FromWarehouseId.HasValue) query = query.Where(d => d.FromWarehouseId == f.FromWarehouseId.Value);
        if (f.FromDate.HasValue) query = query.Where(d => d.Date >= f.FromDate.Value.Date);
        if (f.ToDate.HasValue) query = query.Where(d => d.Date <= f.ToDate.Value.Date.AddDays(1).AddTicks(-1));
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var qTrim = f.Q.Trim();
            if (qTrim.All(c => c < 128))
            {
                var pat = $"%{qTrim}%";
                query = query.Where(d => EF.Functions.Like(d.Code, pat)
                    || (d.InvOutNoRoot != null && EF.Functions.Like(d.InvOutNoRoot, pat))
                    || (d.CustomerCode != null && EF.Functions.Like(d.CustomerCode, pat))
                    || (d.PartnerName != null && EF.Functions.Like(d.PartnerName, pat))
                    || (d.InvCfCode01 != null && EF.Functions.Like(d.InvCfCode01, pat)));
            }
            else
            {
                var list = await query.AsNoTracking().OrderByDescending(d => d.CreatedAt).ToListAsync();
                return list.Where(d =>
                    d.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                    || (d.InvOutNoRoot?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (d.CustomerCode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (d.PartnerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (d.InvCfCode01?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
            }
        }
        return await query.AsNoTracking().OrderByDescending(d => d.CreatedAt).ToListAsync();
    }

    public Task<List<StockDoc>> ListExportCrossRootCandidatesAsync() =>
        db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.Out
                && d.Status == DocStatus.Posted
                && string.IsNullOrEmpty(d.RefNoSys)
                && string.IsNullOrEmpty(d.InvAudNo))
            .AsNoTracking()
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

    public Task<StockDoc?> GetExportCrossAsync(int id) =>
        db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.Out);

    private async Task<StockDoc> ValidateAndLoadRootForExportCrossAsync(StockDoc input, IEnumerable<StockDocLine>? crossLines)
    {
        if (string.IsNullOrWhiteSpace(input.InvOutNoRoot))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidIF_InvOutNo",
                "Chưa chọn Số phiếu xuất gốc (IF_InvOutNo_Root).");
        if (!string.IsNullOrWhiteSpace(input.OrderNo) || !string.IsNullOrWhiteSpace(input.OrderNoSys))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_ExistOrderNoOutCheo",
                "Phiếu xuất chéo không được gắn OrderNo / OrderNoSys.");
        if (string.IsNullOrWhiteSpace(input.CustomerCode))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidCustomerCode",
                "Chưa chọn Mã khách hàng mới (CustomerCode).");

        var rootCode = input.InvOutNoRoot.Trim().ToUpper();
        var root = await db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Type == DocType.Out && d.Code.ToUpper() == rootCode)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound",
                $"Không tìm thấy phiếu xuất gốc '{input.InvOutNoRoot}'.");

        if (root.Status != DocStatus.Posted)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidStatus",
                $"Phiếu xuất gốc {root.Code} phải ở trạng thái APPROVE mới được xuất chéo (hiện tại: {root.SkycicStatus}).");
        if (!string.IsNullOrWhiteSpace(root.RefNoSys))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_ExistRefNoOutCheo",
                $"Phiếu xuất gốc {root.Code} có RefNoSys='{root.RefNoSys}', không cho phép xuất chéo.");
        if (!string.IsNullOrWhiteSpace(root.InvAudNo))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvAudNoOutCheo",
                $"Phiếu xuất gốc {root.Code} thuộc kiểm kê '{root.InvAudNo}', không cho phép xuất chéo.");

        if (crossLines != null)
        {
            var pickList = crossLines.ToList();
            if (pickList.Count == 0)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidValues",
                    "Phải chọn ít nhất 1 dòng hàng từ phiếu xuất gốc để xuất chéo.");
            var rootQtyByProd = root.Lines.GroupBy(l => l.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
            var reqQtyByProd = new Dictionary<int, int>();
            foreach (var raw in pickList)
            {
                if (raw.ProductId <= 0 || raw.Quantity <= 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidValues",
                        "Số lượng xuất chéo phải > 0.");
                if (!rootQtyByProd.TryGetValue(raw.ProductId, out var rQty))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidValues",
                        $"Hàng hóa Id={raw.ProductId} không có trong phiếu xuất gốc {root.Code}.");
                reqQtyByProd[raw.ProductId] = reqQtyByProd.GetValueOrDefault(raw.ProductId) + raw.Quantity;
                if (reqQtyByProd[raw.ProductId] > rQty)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot",
                        $"Số lượng xuất chéo ({reqQtyByProd[raw.ProductId]}) vượt quá số lượng trên phiếu xuất gốc {root.Code} ({rQty}).");
            }
        }
        return root;
    }

    public async Task<StockDoc> SaveExportCrossAsync(StockDoc input, List<StockDocLine>? lines, string actor, bool isPartialUpdate = false)
    {
        var now = DateTime.Now;
        StockDoc doc;
        var isNew = input.Id <= 0;
        if (!isNew)
        {
            doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == input.Id && d.Type == DocType.Out)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", "Không tìm thấy phiếu xuất chéo.");
            if (doc.Status != DocStatus.Draft)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidStatus",
                    $"Phiếu xuất chéo {doc.Code} đang ở trạng thái {doc.SkycicStatus}, chỉ cho sửa khi PENDING.");
            if (isPartialUpdate)
            {
                if (string.IsNullOrWhiteSpace(input.InvOutNoRoot)) input.InvOutNoRoot = doc.InvOutNoRoot;
                if (string.IsNullOrWhiteSpace(input.CustomerCode)) input.CustomerCode = doc.CustomerCode;
            }
        }
        else
        {
            var code = string.IsNullOrWhiteSpace(input.Code)
                ? $"PXC{now:yyMMdd}-{await db.Docs.CountAsync() + 1:D3}"
                : input.Code.Trim();
            if (await db.Docs.AnyAsync(d => d.Code.ToUpper() == code.ToUpper()))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidIF_InvOutNo", $"Số phiếu xuất '{code}' đã tồn tại.");
            doc = new StockDoc
            {
                Type = DocType.Out,
                Code = code,
                InvType = "XUATCHEO",
                Status = DocStatus.Draft,
                CreatedBy = actor,
                CreatedAt = now,
                Date = input.Date == default ? now : input.Date,
                CodeGuid = Guid.NewGuid().ToString("D")
            };
        }

        var effLines = lines ?? (isNew ? new List<StockDocLine>() : doc.Lines.ToList());
        var root = await ValidateAndLoadRootForExportCrossAsync(input, effLines);

        // Xuất chéo luôn gắn CÙNG kho xuất của phiếu gốc (ToWarehouseId = null)
        doc.FromWarehouseId = root.FromWarehouseId;
        doc.ToWarehouseId = null;
        doc.InvType = "XUATCHEO";
        doc.InvOutNoRoot = root.Code;
        doc.CustomerCode = input.CustomerCode!.Trim();
        if (!isPartialUpdate || input.PartnerName != null)
            doc.PartnerName = string.IsNullOrWhiteSpace(input.PartnerName)
                ? (await db.Customers.Where(c => c.CustomerCode == doc.CustomerCode).Select(c => c.CustomerName).FirstOrDefaultAsync() ?? doc.CustomerCode)
                : input.PartnerName.Trim();
        if (!isPartialUpdate || input.RefNo != null) doc.RefNo = input.RefNo?.Trim();
        if (!isPartialUpdate || input.RefType != null) doc.RefType = input.RefType?.Trim();
        if (!isPartialUpdate || input.InvCfCode01 != null) doc.InvCfCode01 = input.InvCfCode01?.Trim();
        if (!isPartialUpdate || input.InvCfCode02 != null) doc.InvCfCode02 = input.InvCfCode02?.Trim();
        if (!isPartialUpdate || input.InvCfCode03 != null) doc.InvCfCode03 = input.InvCfCode03?.Trim();
        if (!isPartialUpdate || input.Note != null) doc.Note = input.Note?.Trim();
        doc.UpdatedAt = now; doc.UpdatedBy = actor; doc.LogLuAt = now; doc.LogLuBy = actor;

        if (lines != null)
        {
            if (!isNew && doc.Lines.Count > 0)
            {
                db.DocLines.RemoveRange(doc.Lines);
                doc.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                var rLine = root.Lines.First(rl => rl.ProductId == raw.ProductId);
                var up = raw.UnitPrice > 0 ? raw.UnitPrice : rLine.UnitPrice;
                var disc = raw.UnitPriceDesc >= 0 ? raw.UnitPriceDesc : rLine.UnitPriceDesc;
                var vatRate = raw.VatRate > 0 ? raw.VatRate : rLine.VatRate;
                var valOut = Math.Round(raw.Quantity * up, 2);
                var valDesc = Math.Round(raw.Quantity * disc, 2);
                var valAfterDesc = valOut - valDesc;
                var valVat = Math.Round(valAfterDesc * (vatRate / 100m), 2);
                doc.Lines.Add(new StockDocLine
                {
                    ProductId = rLine.ProductId,
                    ProductCodeRoot = rLine.ProductCodeRoot ?? rLine.Product?.Code,
                    ActualLocation = string.IsNullOrWhiteSpace(raw.ActualLocation) ? rLine.ActualLocation : raw.ActualLocation.Trim(),
                    Quantity = raw.Quantity,
                    QtyInv = rLine.QtyInv,
                    UpInv = rLine.UpInv,
                    UnitPrice = up,
                    UnitPriceDesc = disc,
                    UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? rLine.UnitCode : raw.UnitCode.Trim(),
                    VatRate = vatRate,
                    ValBeforeVat = valOut,
                    ValDesc = valDesc,
                    ValAfterDesc = valAfterDesc,
                    ValVat = valVat,
                    ValAfterVat = valAfterDesc + valVat,
                    StatusDtl = "PENDING",
                    Remark = raw.Remark?.Trim(),
                    FlagLot = rLine.FlagLot || !string.IsNullOrWhiteSpace(raw.LotNo),
                    FlagSerial = rLine.FlagSerial || !string.IsNullOrWhiteSpace(raw.SerialNo),
                    LotNo = raw.LotNo?.Trim() ?? rLine.LotNo,
                    SerialNo = raw.SerialNo?.Trim() ?? rLine.SerialNo,
                    LogLuAt = now, LogLuBy = actor, CodeGuid = Guid.NewGuid().ToString("D")
                });
            }
        }

        RecalcDocTotals(doc);
        if (isNew) db.Docs.Add(doc);
        await db.SaveChangesAsync();
        return (await GetExportCrossAsync(doc.Id))!;
    }

    public async Task<StockDoc> SaveAndApprExportCrossAsync(StockDoc input, List<StockDocLine> lines, string actor)
    {
        var root = await ValidateAndLoadRootForExportCrossAsync(input, lines);
        var now = DateTime.Now;
        var custCode = input.CustomerCode!.Trim();
        var custName = string.IsNullOrWhiteSpace(input.PartnerName)
            ? (await db.Customers.Where(c => c.CustomerCode == custCode).Select(c => c.CustomerName).FirstOrDefaultAsync() ?? custCode)
            : input.PartnerName.Trim();

        var pickByProd = lines.GroupBy(l => l.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var rootTotal = root.Lines.Sum(l => l.Quantity);
        var crossTotal = pickByProd.Values.Sum();

        // Trường hợp 1: Chuyển 100% phiếu xuất gốc sang khách hàng mới -> cập nhật trực tiếp phiếu gốc (không tạo phiếu mới, không trừ tồn kho)
        if (crossTotal == rootTotal && root.Lines.All(rl => pickByProd.GetValueOrDefault(rl.ProductId) == rl.Quantity))
        {
            root.CustomerCode = custCode;
            root.PartnerName = custName;
            root.InvType = "XUATCHEO";
            if (!string.IsNullOrWhiteSpace(input.Note)) root.Note = input.Note.Trim();
            if (!string.IsNullOrWhiteSpace(input.InvCfCode01)) root.InvCfCode01 = input.InvCfCode01.Trim();
            if (!string.IsNullOrWhiteSpace(input.InvCfCode02)) root.InvCfCode02 = input.InvCfCode02.Trim();
            if (!string.IsNullOrWhiteSpace(input.InvCfCode03)) root.InvCfCode03 = input.InvCfCode03.Trim();
            root.UpdatedAt = now; root.UpdatedBy = actor; root.LogLuAt = now; root.LogLuBy = actor;
            await db.SaveChangesAsync();
            return (await GetExportCrossAsync(root.Id))!;
        }

        // Trường hợp 2: Tách một phần -> giảm SL trên phiếu gốc và sinh phiếu xuất chéo trạng thái APPROVE (Posted) KHÔNG trừ tồn kho lần 2
        var code = string.IsNullOrWhiteSpace(input.Code)
            ? $"PXC{now:yyMMdd}-{await db.Docs.CountAsync() + 1:D3}"
            : input.Code.Trim();
        if (await db.Docs.AnyAsync(d => d.Code.ToUpper() == code.ToUpper()))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidIF_InvOutNo", $"Số phiếu xuất '{code}' đã tồn tại.");

        var child = new StockDoc
        {
            Type = DocType.Out,
            Code = code,
            FromWarehouseId = root.FromWarehouseId,
            ToWarehouseId = null,
            InvType = "XUATCHEO",
            InvOutNoRoot = root.Code,
            CustomerCode = custCode,
            PartnerName = custName,
            InvCfCode01 = input.InvCfCode01?.Trim(),
            InvCfCode02 = input.InvCfCode02?.Trim(),
            InvCfCode03 = input.InvCfCode03?.Trim(),
            Note = string.IsNullOrWhiteSpace(input.Note) ? $"Tách xuất chéo từ {root.Code}" : input.Note.Trim(),
            Status = DocStatus.Posted,
            CreatedBy = actor, CreatedAt = now,
            ApprovedBy = actor, ApprovedAt = now,
            UpdatedBy = actor, UpdatedAt = now,
            LogLuBy = actor, LogLuAt = now,
            Date = input.Date == default ? now : input.Date,
            CodeGuid = Guid.NewGuid().ToString("D")
        };

        foreach (var raw in lines)
        {
            var rLine = root.Lines.First(rl => rl.ProductId == raw.ProductId);
            rLine.Quantity -= raw.Quantity;
            RecalcLineTotals(rLine);
            if (rLine.Quantity == 0) db.DocLines.Remove(rLine);

            var up = raw.UnitPrice > 0 ? raw.UnitPrice : rLine.UnitPrice;
            var disc = raw.UnitPriceDesc >= 0 ? raw.UnitPriceDesc : rLine.UnitPriceDesc;
            var vatRate = raw.VatRate > 0 ? raw.VatRate : rLine.VatRate;
            var childLine = new StockDocLine
            {
                ProductId = rLine.ProductId,
                ProductCodeRoot = rLine.ProductCodeRoot ?? rLine.Product?.Code,
                ActualLocation = string.IsNullOrWhiteSpace(raw.ActualLocation) ? rLine.ActualLocation : raw.ActualLocation.Trim(),
                Quantity = raw.Quantity,
                QtyInv = rLine.QtyInv,
                UpInv = rLine.UpInv,
                UnitPrice = up,
                UnitPriceDesc = disc,
                UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? rLine.UnitCode : raw.UnitCode.Trim(),
                VatRate = vatRate,
                StatusDtl = "APPROVE",
                Remark = raw.Remark?.Trim(),
                FlagLot = rLine.FlagLot || !string.IsNullOrWhiteSpace(raw.LotNo),
                FlagSerial = rLine.FlagSerial || !string.IsNullOrWhiteSpace(raw.SerialNo),
                LotNo = raw.LotNo?.Trim() ?? rLine.LotNo,
                SerialNo = raw.SerialNo?.Trim() ?? rLine.SerialNo,
                LogLuAt = now, LogLuBy = actor, CodeGuid = Guid.NewGuid().ToString("D")
            };
            RecalcLineTotals(childLine);
            child.Lines.Add(childLine);
        }

        RecalcDocTotals(root);
        root.UpdatedAt = now; root.UpdatedBy = actor; root.LogLuAt = now; root.LogLuBy = actor;
        RecalcDocTotals(child);
        db.Docs.Add(child);
        await db.SaveChangesAsync();
        return (await GetExportCrossAsync(child.Id))!;
    }

    public async Task<BizOpResult> ApproveExportCrossAsync(int id, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất chéo.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, $"Phiếu xuất chéo đang ở trạng thái {doc.SkycicStatus}, chỉ duyệt khi PENDING.", "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched");

        StockDoc root;
        try { root = await ValidateAndLoadRootForExportCrossAsync(doc, doc.Lines); }
        catch (SkycicBizException ex) { return new(false, ex.Message, ex.ErrCode); }

        var now = DateTime.Now;
        var pickByProd = doc.Lines.GroupBy(l => l.ProductId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        foreach (var kv in pickByProd)
        {
            var rLine = root.Lines.First(rl => rl.ProductId == kv.Key);
            rLine.Quantity -= kv.Value;
            RecalcLineTotals(rLine);
            if (rLine.Quantity == 0) db.DocLines.Remove(rLine);
        }
        RecalcDocTotals(root);
        root.UpdatedAt = now; root.UpdatedBy = actor; root.LogLuAt = now; root.LogLuBy = actor;

        doc.Status = DocStatus.Posted;
        doc.ApprovedAt = now; doc.ApprovedBy = actor;
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        doc.LogLuAt = now; doc.LogLuBy = actor;
        foreach (var l in doc.Lines) { l.StatusDtl = "APPROVE"; l.LogLuAt = now; l.LogLuBy = actor; }
        await db.SaveChangesAsync();
        return new(true, $"Đã duyệt tách xuất chéo {doc.Code} từ phiếu gốc {root.Code} (không trừ tồn kho lần 2).");
    }

    public async Task<BizOpResult> CancelExportCrossAsync(int id, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất chéo.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, $"Không thể hủy phiếu xuất chéo ở trạng thái {doc.SkycicStatus}.", "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched");
        var now = DateTime.Now;
        doc.Status = DocStatus.Cancelled;
        doc.CancelledAt = now; doc.CancelledBy = actor;
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        doc.LogLuAt = now; doc.LogLuBy = actor;
        foreach (var l in doc.Lines) { l.StatusDtl = "CANCEL"; l.LogLuAt = now; l.LogLuBy = actor; }
        await db.SaveChangesAsync();
        return new(true, $"Đã hủy phiếu xuất chéo {doc.Code}.");
    }

    private static void RecalcLineTotals(StockDocLine l)
    {
        l.ValBeforeVat = Math.Round(l.Quantity * l.UnitPrice, 2);
        l.ValDesc = Math.Round(l.Quantity * l.UnitPriceDesc, 2);
        l.ValAfterDesc = l.ValBeforeVat - l.ValDesc;
        l.ValVat = Math.Round(l.ValAfterDesc * (l.VatRate / 100m), 2);
        l.ValAfterVat = l.ValAfterDesc + l.ValVat;
    }

    private static void RecalcDocTotals(StockDoc d)
    {
        d.TotalValBeforeVat = d.Lines.Sum(l => l.ValBeforeVat);
        d.TotalValDesc = d.Lines.Sum(l => l.ValDesc);
        d.TotalValAfterDesc = d.Lines.Sum(l => l.ValAfterDesc);
        d.TotalValVat = d.Lines.Sum(l => l.ValVat);
        d.TotalValAfterVat = d.Lines.Sum(l => l.ValAfterVat);
    }

    // ── Helpers nội bộ tính InventoryAction 1:1 với LoKiemKe.cshtml & SerialKiemKe.cshtml ──

    private static string ComputeInventoryAction(bool flagExist, decimal qtyInit, decimal qtyActual, string? invInit, string? invActual)
    {
        if (!flagExist) return "IN";
        if (!string.IsNullOrWhiteSpace(invActual) && !string.Equals(invInit ?? "", invActual, StringComparison.OrdinalIgnoreCase))
            return "MOVE";
        if (qtyActual > qtyInit) return "IN";
        if (qtyActual < qtyInit) return "OUT";
        return "NORMAL";
    }

    private static string ComputeSerialAction(bool flagExist, bool isChecked, string? serActual, string? invInit, string? invActual)
    {
        if (!flagExist) return "IN";
        if (!isChecked || string.IsNullOrWhiteSpace(serActual)) return "OUT";
        if (!string.IsNullOrWhiteSpace(invActual) && !string.Equals(invInit ?? "", invActual, StringComparison.OrdinalIgnoreCase))
            return "MOVE";
        return "NORMAL";
    }

    private static void SyncAuditLineFromLots(InvAudit audit, Product prod, DateTime now, string actor)
    {
        var lots = audit.Lots.Where(x => x.ProductId == prod.Id).ToList();
        var sumInit = lots.Sum(x => x.QtyInit);
        var sumActual = lots.Sum(x => x.QtyActual);
        var line = audit.Lines.FirstOrDefault(x => x.ProductId == prod.Id);
        if (line == null)
        {
            line = new InvAuditLine
            {
                AuditId = audit.Id, ProductId = prod.Id,
                InvCodeInit = audit.Warehouse?.Code, InvCodeActual = audit.Warehouse?.Code,
                QtyInit = sumInit, UpAudit = prod.CostPrice, UnitCode = prod.Uom, FlagExist = lots.Any(x => x.FlagExist), StatusDtl = "PENDING"
            };
            audit.Lines.Add(line);
        }
        line.QtyActual = sumActual;
        line.ValAudit = sumActual * (line.UpAudit > 0 ? line.UpAudit : prod.CostPrice);
        line.FlagAudit = true;
        line.InventoryAction = ComputeInventoryAction(line.FlagExist, line.QtyInit, line.QtyActual, line.InvCodeInit, line.InvCodeActual);
        line.LogLuAt = now; line.LogLuBy = actor;
    }

    private static void SyncAuditLineFromSerials(InvAudit audit, Product prod, DateTime now, string actor)
    {
        var sers = audit.Serials.Where(x => x.ProductId == prod.Id).ToList();
        var sumInit = sers.Count(x => x.FlagExist);
        var sumActual = sers.Count(x => x.IsChecked && !string.IsNullOrWhiteSpace(x.SerialNoActual));
        var line = audit.Lines.FirstOrDefault(x => x.ProductId == prod.Id);
        if (line == null)
        {
            line = new InvAuditLine
            {
                AuditId = audit.Id, ProductId = prod.Id,
                InvCodeInit = audit.Warehouse?.Code, InvCodeActual = audit.Warehouse?.Code,
                QtyInit = sumInit, UpAudit = prod.CostPrice, UnitCode = prod.Uom, FlagExist = sumInit > 0, StatusDtl = "PENDING"
            };
            audit.Lines.Add(line);
        }
        line.QtyActual = sumActual;
        line.ValAudit = sumActual * (line.UpAudit > 0 ? line.UpAudit : prod.CostPrice);
        line.FlagAudit = true;
        line.InventoryAction = ComputeInventoryAction(line.FlagExist, line.QtyInit, line.QtyActual, line.InvCodeInit, line.InvCodeActual);
        line.LogLuAt = now; line.LogLuBy = actor;
    }
}
