using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ── DTO & Filter Models cho Wave 5 (10 màn hình 1:1 Skycic) ──

public sealed class InvInSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvInNo { get; set; }
    public int? WarehouseId { get; set; }
    public string? InvInType { get; set; }
    public string? CustomerCode { get; set; }
    public string? RefNo { get; set; }
    public string? InvoiceNo { get; set; }
    public string? BusinessGroupCode { get; set; }
    public string? ProductCode { get; set; }
    public DocStatus? Status { get; set; }
    public bool? FlagQr { get; set; }
    public DateTime? CreateDTimeFrom { get; set; }
    public DateTime? CreateDTimeTo { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public DateTime? InvoiceDateFrom { get; set; }
    public DateTime? InvoiceDateTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class InvInQrInput
{
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string QrCode { get; set; } = "";
    public string? NetworkId { get; set; }
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string? ProductLotNo { get; set; }
    public string? ShiftInCode { get; set; }
    public string? UserKcs { get; set; }
}

public sealed class InvInLotInput
{
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCodeInActual { get; set; }
    public string ProductLotNo { get; set; } = "";
    public decimal Qty { get; set; }
    public DateTime? ProductionDate { get; set; }
    public DateTime? ExpiredDate { get; set; }
    public string? Remark { get; set; }
}

public sealed class InvInSerialInput
{
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCodeInActual { get; set; }
    public string SerialNo { get; set; } = "";
}

public sealed class InvOutSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvOutNo { get; set; }
    public int? WarehouseId { get; set; }
    public string? InvOutType { get; set; }
    public string? CustomerCode { get; set; }
    public string? RefNo { get; set; }
    public string? ProfileStatus { get; set; }
    public string? BusinessGroupCode { get; set; }
    public DocStatus? Status { get; set; }
    public DateTime? CreateDTimeFrom { get; set; }
    public DateTime? CreateDTimeTo { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class InvOutAttachFileInput
{
    public string AttachFileName { get; set; } = "";
    public string? AttachFilePath { get; set; }
    public string? AttachFileSpec { get; set; }
    public string? AttachFileDesc { get; set; }
    public bool FlagIsFilePath { get; set; } = true;
    public bool FlagActive { get; set; } = true;
}

public sealed class InvOutProfileView
{
    public StockDoc Doc { get; set; } = new();
    public List<InvOutAttachFile> Files { get; set; } = [];
}

public sealed record InvOutTonKhoLocationRow(
    string InvCode,
    decimal QtyTotalOk,
    decimal QtyAllocated,
    decimal QtyAvailForDoc);

public sealed record InvOutTonKhoView(
    StockDoc Doc,
    Product? SelectedProduct,
    List<InvOutTonKhoLocationRow> Locations);

public sealed class InvOutTonKhoAllocInput
{
    public string InvCode { get; set; } = "";
    public decimal QtyOut { get; set; }
}

public sealed class CusReturnSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvCusReturnNo { get; set; }
    public int? WarehouseId { get; set; }
    public string? CustomerCode { get; set; }
    public string? RefNo { get; set; }
    public string? InvoiceNo { get; set; }
    public string? OrderNo { get; set; }
    public string? ProductCode { get; set; }
    public InvFormStatus? Status { get; set; }
    public DateTime? CreateDTimeFrom { get; set; }
    public DateTime? CreateDTimeTo { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class MoveOrdLotInput
{
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCodeOut { get; set; }
    public string? InvCodeIn { get; set; }
    public string ProductLotNo { get; set; } = "";
    public decimal Qty { get; set; }
}

public sealed record MoveOrdLotsView(
    InvMoveOrd MoveOrd,
    List<InvBalanceLot> AvailableLots,
    List<InvMoveOrdLot> AssignedLots);

public sealed record AuditTonKhoNoKKRow(
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    string InvCode,
    decimal QtyTotalOk,
    decimal QtyInit,
    decimal QtyActual,
    bool InAuditLines,
    bool FlagAudit,
    string StatusText);

/// <summary>
/// Dịch vụ Wave 5 — port 1:1 10 màn hình nghiệp vụ kho/phiếu thật từ VinaWMS (Dev/V10):
/// 1. InvF_InventoryIn/BindDataInvF_InventoryIn.cshtml
/// 2. InvF_InventoryIn/Load_Table_InvF_InventoryInQR.cshtml
/// 3. InvF_InventoryIn/Lo.cshtml
/// 4. InvF_InventoryIn/Serial.cshtml
/// 5. InvF_InventoryOut/BindDataInFInventoryOut.cshtml
/// 6. InvF_InventoryOut/ShowPopupProFile.cshtml
/// 7. InvF_InventoryOut/ShowTonKho.cshtml
/// 8. InvF_InventoryCusReturn/BindDataInvF_InventoryCusReturn.cshtml
/// 9. InvF_MoveOrd/ShowPopupLo.cshtml
/// 10. InvFInvAudit/GetTonKhoNoKK.cshtml
/// </summary>
public interface IWave5Service
{
    // Màn 1: InvF_InventoryIn Search / Delete / BusinessGroupCode
    Task<PagedResult<StockDoc>> SearchInvInPagedAsync(InvInSearchFilter filter);
    Task<BizOpResult> DeleteInvInAsync(int id, string actor);
    Task<BizOpResult> UpdInvInBusinessGroupCodeAsync(int[] ids, string businessGroupCode, string actor);

    // Màn 2: InvF_InventoryInQR
    Task<List<InvInQr>> ListInvInQrAsync(int docId);
    Task<InvInQr> AddInvInQrAsync(int docId, InvInQrInput input, string actor);
    Task<BizOpResult> DeleteInvInQrAsync(int docId, int qrId, string actor);

    // Màn 3: InvF_InventoryInInstLot
    Task<List<InvInLot>> ListInvInLotsAsync(int docId);
    Task<List<InvInLot>> SaveInvInLotsAsync(int docId, int productId, List<InvInLotInput> lots, string actor);
    Task<BizOpResult> DeleteInvInLotAsync(int docId, int lotId, string actor);

    // Màn 4: InvF_InventoryInInstSerial
    Task<List<InvInSerial>> ListInvInSerialsAsync(int docId);
    Task<List<InvInSerial>> SaveInvInSerialsAsync(int docId, int productId, List<InvInSerialInput> serials, string actor);
    Task<BizOpResult> DeleteInvInSerialAsync(int docId, int serialId, string actor);

    // Màn 5: InvF_InventoryOut Search / Delete / BusinessGroupCode
    Task<PagedResult<StockDoc>> SearchInvOutPagedAsync(InvOutSearchFilter filter);
    Task<BizOpResult> DeleteInvOutAsync(int id, string actor);
    Task<BizOpResult> UpdInvOutBusinessGroupCodeAsync(int[] ids, string businessGroupCode, string actor);

    // Màn 6: InvF_InventoryOut Profile & AttachFile
    Task<InvOutProfileView?> GetInvOutProfileAsync(int docId);
    Task<InvOutProfileView> SaveInvOutProfileAsync(int docId, string? profileStatus, string? remark,
        List<InvOutAttachFileInput>? files, string actor, bool isPartialUpdate = false);

    // Màn 7: InvF_InventoryOut ShowTonKho (phân bổ tồn theo vị trí)
    Task<Dictionary<string, decimal>> GetLocationStockAsync(int warehouseId, string defaultLoc, int productId);
    Task<InvOutTonKhoView?> GetInvOutTonKhoAsync(int docId, int? productId);
    Task<BizOpResult> AllocateInvOutTonKhoAsync(int docId, int productId, List<InvOutTonKhoAllocInput> allocations, string actor);

    // Màn 8: InvF_InventoryCusReturn Search / Delete
    Task<PagedResult<InvCusReturn>> SearchCusReturnsPagedAsync(CusReturnSearchFilter filter);
    Task<BizOpResult> DeleteCusReturnAsync(int id, string actor);

    // Màn 9: InvF_MoveOrd ShowPopupLo
    Task<MoveOrdLotsView?> GetMoveOrdLotsAsync(int moveOrdId);
    Task<List<InvMoveOrdLot>> SaveMoveOrdLotsAsync(int moveOrdId, int productId, List<MoveOrdLotInput> lots, string actor);
    Task<BizOpResult> DeleteMoveOrdLotAsync(int moveOrdId, int lotId, string actor);

    // Màn 10: InvFInvAudit GetTonKhoNoKK
    Task<List<AuditTonKhoNoKKRow>> GetAuditTonKhoNoKKAsync(int auditId, string? productCode, string? invCode);
    Task<InvAuditLine> QuickAddAuditNoKKAsync(int auditId, int productId, string? invCodeActual, decimal qtyActual, string actor);
}

public class Wave5Service(AppDbContext db, IWmsService wms, IInvOperationsService inv) : IWave5Service
{
    private static bool IsAscii(string s) => s.All(c => c < 128);

    private async Task<Product?> ResolveProductAsync(int productId, string? productCode)
    {
        if (productId > 0) return await db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var code = productCode.Trim().ToUpper();
            return await db.Products.FirstOrDefaultAsync(p => p.Code.ToUpper() == code || (p.ProductCodeUser != null && p.ProductCodeUser.ToUpper() == code));
        }
        return null;
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 1: InvF_InventoryIn/BindDataInvF_InventoryIn.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<StockDoc>> SearchInvInPagedAsync(InvInSearchFilter f)
    {
        var query = db.Docs
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.In);

        if (!string.IsNullOrWhiteSpace(f.IfInvInNo))
        {
            var patIn = $"%{f.IfInvInNo.Trim()}%";
            if (IsAscii(f.IfInvInNo.Trim())) query = query.Where(d => EF.Functions.Like(d.Code, patIn));
        }
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            query = query.Where(d => d.ToWarehouseId == f.WarehouseId.Value);
        if (!string.IsNullOrWhiteSpace(f.InvInType))
        {
            var t = f.InvInType.Trim().ToUpper();
            query = query.Where(d => d.InvType != null && d.InvType.ToUpper() == t);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerCode))
        {
            var cc = f.CustomerCode.Trim().ToUpper();
            query = query.Where(d => d.CustomerCode != null && d.CustomerCode.ToUpper() == cc);
        }
        if (!string.IsNullOrWhiteSpace(f.RefNo))
        {
            var patRef = $"%{f.RefNo.Trim()}%";
            if (IsAscii(f.RefNo.Trim())) query = query.Where(d => d.RefNo != null && EF.Functions.Like(d.RefNo, patRef));
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceNo))
        {
            var invNo = f.InvoiceNo.Trim().ToUpper();
            query = query.Where(d => d.InvoiceNo != null && d.InvoiceNo.ToUpper() == invNo);
        }
        if (!string.IsNullOrWhiteSpace(f.BusinessGroupCode))
        {
            var bg = f.BusinessGroupCode.Trim().ToUpper();
            query = query.Where(d => d.BusinessGroupCode != null && d.BusinessGroupCode.ToUpper() == bg);
        }
        if (!string.IsNullOrWhiteSpace(f.ProductCode) && IsAscii(f.ProductCode.Trim()))
        {
            var patProd = $"%{f.ProductCode.Trim()}%";
            query = query.Where(d => d.Lines.Any(l => l.Product != null && (EF.Functions.Like(l.Product.Code, patProd) || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, patProd)))));
        }
        if (f.Status.HasValue)
            query = query.Where(d => d.Status == f.Status.Value);
        if (f.FlagQr.HasValue)
            query = query.Where(d => d.FlagQr == f.FlagQr.Value);
        if (f.CreateDTimeFrom.HasValue)
            query = query.Where(d => d.CreatedAt >= f.CreateDTimeFrom.Value.Date);
        if (f.CreateDTimeTo.HasValue)
            query = query.Where(d => d.CreatedAt <= f.CreateDTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (f.ApprDTimeFrom.HasValue)
            query = query.Where(d => d.ApprovedAt != null && d.ApprovedAt >= f.ApprDTimeFrom.Value.Date);
        if (f.ApprDTimeTo.HasValue)
            query = query.Where(d => d.ApprovedAt != null && d.ApprovedAt <= f.ApprDTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (f.InvoiceDateFrom.HasValue)
            query = query.Where(d => d.InvoiceDate != null && d.InvoiceDate >= f.InvoiceDateFrom.Value.Date);
        if (f.InvoiceDateTo.HasValue)
            query = query.Where(d => d.InvoiceDate != null && d.InvoiceDate <= f.InvoiceDateTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(d => EF.Functions.Like(d.Code, pat)
                || (d.CustomerCode != null && EF.Functions.Like(d.CustomerCode, pat))
                || (d.PartnerName != null && EF.Functions.Like(d.PartnerName, pat))
                || (d.InvoiceNo != null && EF.Functions.Like(d.InvoiceNo, pat))
                || (d.RefNo != null && EF.Functions.Like(d.RefNo, pat))
                || (d.InvCfCode01 != null && EF.Functions.Like(d.InvCfCode01, pat))
                || (d.Note != null && EF.Functions.Like(d.Note, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.IfInvInNo) && !IsAscii(f.IfInvInNo.Trim()))
            list = list.Where(d => d.Code.Contains(f.IfInvInNo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(f.RefNo) && !IsAscii(f.RefNo.Trim()))
            list = list.Where(d => d.RefNo?.Contains(f.RefNo.Trim(), StringComparison.OrdinalIgnoreCase) ?? false).ToList();
        if (!string.IsNullOrWhiteSpace(f.ProductCode) && !IsAscii(f.ProductCode.Trim()))
        {
            var pc = f.ProductCode.Trim();
            list = list.Where(d => d.Lines.Any(l => l.Product != null && (l.Product.Code.Contains(pc, StringComparison.OrdinalIgnoreCase) || (l.Product.ProductCodeUser?.Contains(pc, StringComparison.OrdinalIgnoreCase) ?? false)))).ToList();
        }
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(d =>
                d.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (d.CustomerCode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.PartnerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.InvoiceNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.RefNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.InvCfCode01?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.Note?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<StockDoc>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<BizOpResult> DeleteInvInAsync(int id, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.In);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound");
        if (doc.Status != DocStatus.Draft && doc.Status != DocStatus.Cancelled)
            return new(false, $"Chỉ xóa phiếu nhập ở trạng thái PENDING hoặc CANCEL (hiện tại: {doc.SkycicStatus}).",
                "ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched");

        var qrs = await db.InvInQrs.Where(x => x.DocId == id).ToListAsync();
        var lots = await db.InvInLots.Where(x => x.DocId == id).ToListAsync();
        var sers = await db.InvInSerials.Where(x => x.DocId == id).ToListAsync();
        db.InvInQrs.RemoveRange(qrs);
        db.InvInLots.RemoveRange(lots);
        db.InvInSerials.RemoveRange(sers);
        db.DocLines.RemoveRange(doc.Lines);
        db.Docs.Remove(doc);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa phiếu nhập kho {doc.Code}.");
    }

    public async Task<BizOpResult> UpdInvInBusinessGroupCodeAsync(int[] ids, string businessGroupCode, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound");
        if (string.IsNullOrWhiteSpace(businessGroupCode))
            return new(false, "Mã nhóm nghiệp vụ (CN) không được trống.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo");

        var docs = await db.Docs.Where(d => d.Type == DocType.In && ids.Contains(d.Id)).ToListAsync();
        if (docs.Count == 0)
            return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound");

        var now = DateTime.Now;
        var bg = businessGroupCode.Trim();
        foreach (var d in docs)
        {
            d.BusinessGroupCode = bg;
            d.UpdatedAt = now;
            d.UpdatedBy = actor;
            d.LogLuAt = now;
            d.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, $"Đã cập nhật CN '{bg}' cho {docs.Count} phiếu nhập kho.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 2: InvF_InventoryIn/Load_Table_InvF_InventoryInQR.cshtml
    // ═══════════════════════════════════════════════════════════

    public Task<List<InvInQr>> ListInvInQrAsync(int docId) =>
        db.InvInQrs.AsNoTracking().Include(q => q.Product)
            .Where(q => q.DocId == docId)
            .OrderBy(q => q.Id)
            .ToListAsync();

    public async Task<InvInQr> AddInvInQrAsync(int docId, InvInQrInput input, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound", "Không tìm thấy phiếu nhập kho.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched",
                $"Chỉ cập nhật mã QR khi phiếu ở trạng thái PENDING (hiện tại: {doc.SkycicStatus}).");
        if (string.IsNullOrWhiteSpace(input.QrCode))
            throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound", "Mã xác thực (QRCode) không được để trống.");

        var prod = await ResolveProductAsync(input.ProductId, input.ProductCode)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid", "Hàng hóa không hợp lệ.");

        var qr = input.QrCode.Trim();
        if (await db.InvInQrs.AnyAsync(x => x.DocId == docId && x.QrCode == qr))
            throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound",
                $"Mã QR '{qr}' đã tồn tại trên phiếu {doc.Code}.");

        var now = DateTime.Now;
        var entity = new InvInQr
        {
            DocId = docId,
            ProductId = prod.Id,
            QrCode = qr,
            NetworkId = string.IsNullOrWhiteSpace(input.NetworkId) ? "MINI-WMS" : input.NetworkId.Trim(),
            BoxNo = input.BoxNo?.Trim(),
            CanNo = input.CanNo?.Trim(),
            ProductLotNo = input.ProductLotNo?.Trim(),
            ShiftInCode = input.ShiftInCode?.Trim(),
            UserKcs = input.UserKcs?.Trim(),
            LogLuAt = now,
            LogLuBy = actor
        };
        db.InvInQrs.Add(entity);
        doc.FlagQr = true;
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        doc.LogLuAt = now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return await db.InvInQrs.Include(x => x.Product).FirstAsync(x => x.Id == entity.Id);
    }

    public async Task<BizOpResult> DeleteInvInQrAsync(int docId, int qrId, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, "Chỉ xóa mã QR khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched");

        var entity = await db.InvInQrs.FirstOrDefaultAsync(x => x.DocId == docId && x.Id == qrId);
        if (entity == null)
            return new(false, "Không tìm thấy mã QR cần xóa.", "ErridnInventory.OSEtem_InvF_InventoryIn_DelQRCodeX_InventoryInQRNotFound");

        db.InvInQrs.Remove(entity);
        await db.SaveChangesAsync();

        doc.FlagQr = await db.InvInQrs.AnyAsync(x => x.DocId == docId);
        doc.LogLuAt = DateTime.Now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa mã QR '{entity.QrCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 3: InvF_InventoryIn/Lo.cshtml (InvF_InventoryInInstLot)
    // ═══════════════════════════════════════════════════════════

    public Task<List<InvInLot>> ListInvInLotsAsync(int docId) =>
        db.InvInLots.AsNoTracking().Include(l => l.Product)
            .Where(l => l.DocId == docId)
            .OrderBy(l => l.ProductId).ThenBy(l => l.Id)
            .ToListAsync();

    public async Task<List<InvInLot>> SaveInvInLotsAsync(int docId, int productId, List<InvInLotInput> lots, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.ToWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound", "Không tìm thấy phiếu nhập kho.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched",
                $"Chỉ khai báo Lô khi phiếu đang ở trạng thái PENDING (hiện tại: {doc.SkycicStatus}).");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid", "Hàng hóa không tồn tại.");

        var docLineQty = doc.Lines.Where(l => l.ProductId == productId).Sum(l => (decimal)l.Quantity);
        if (docLineQty <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound",
                $"Hàng {prod.Code} chưa có trong bảng chi tiết phiếu nhập.");

        var existingForProd = await db.InvInLots.Where(x => x.DocId == docId && x.ProductId == productId).ToListAsync();
        db.InvInLots.RemoveRange(existingForProd);

        var now = DateTime.Now;
        var defLoc = doc.ToWarehouse?.Code ?? "DEFAULT";
        var dup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var added = new List<InvInLot>();
        foreach (var raw in lots ?? [])
        {
            if (string.IsNullOrWhiteSpace(raw.ProductLotNo) || raw.Qty <= 0)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues",
                    "Số lô không được trống và số lượng lô phải > 0.");
            var lotNo = raw.ProductLotNo.Trim();
            var invLoc = string.IsNullOrWhiteSpace(raw.InvCodeInActual) ? defLoc : raw.InvCodeInActual.Trim();
            if (!dup.Add($"{lotNo}||{invLoc}"))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvF_InventoryInInstLotTbl_LotNoExistDtl",
                    $"Trùng số lô '{lotNo}' tại vị trí '{invLoc}' trên phiếu nhập {doc.Code}.");

            int valDays = raw.ExpiredDate.HasValue
                ? Math.Max(0, (int)(raw.ExpiredDate.Value.Date - DateTime.Today).TotalDays)
                : 0;
            var item = new InvInLot
            {
                DocId = docId,
                ProductId = productId,
                InvCodeInActual = invLoc,
                ProductLotNo = lotNo,
                Qty = raw.Qty,
                ProductionDate = raw.ProductionDate,
                ExpiredDate = raw.ExpiredDate,
                ValDateExpired = valDays,
                Remark = raw.Remark?.Trim(),
                Status = "PENDING",
                LogLuAt = now,
                LogLuBy = actor
            };
            added.Add(item);
        }

        if (added.Count > 0 && added.Sum(x => x.Qty) != docLineQty)
            throw new SkycicBizException("ErridnInventory.myCheck_InvF_InventoryIn_TotalQtyLot_QtyLOTNoEqualQtyDtl",
                $"Tổng SL các lô ({added.Sum(x => x.Qty)}) phải bằng SL dòng chi tiết ({docLineQty}).");

        db.InvInLots.AddRange(added);
        var lotSummary = added.Count > 0 ? string.Join(",", added.Select(x => x.ProductLotNo)) : null;
        foreach (var l in doc.Lines.Where(x => x.ProductId == productId))
        {
            l.FlagLot = added.Count > 0;
            l.LotNo = lotSummary;
            l.LogLuAt = now; l.LogLuBy = actor;
        }
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await db.InvInLots.AsNoTracking().Include(x => x.Product).Where(x => x.DocId == docId && x.ProductId == productId).ToListAsync();
    }

    public async Task<BizOpResult> DeleteInvInLotAsync(int docId, int lotId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, "Chỉ xóa Lô khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched");
        var lot = await db.InvInLots.FirstOrDefaultAsync(x => x.DocId == docId && x.Id == lotId);
        if (lot == null)
            return new(false, "Không tìm thấy dòng Lô.", "ErridnInventory.InvF_InventoryIn_SaveX_InvF_InventoryInInstLotTbl_LotNoExistDtl");

        db.InvInLots.Remove(lot);
        await db.SaveChangesAsync();

        var remaining = await db.InvInLots.Where(x => x.DocId == docId && x.ProductId == lot.ProductId).Select(x => x.ProductLotNo).ToListAsync();
        foreach (var l in doc.Lines.Where(x => x.ProductId == lot.ProductId))
        {
            l.LotNo = remaining.Count > 0 ? string.Join(",", remaining) : null;
            l.LogLuAt = DateTime.Now; l.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa lô '{lot.ProductLotNo}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 4: InvF_InventoryIn/Serial.cshtml (InvF_InventoryInInstSerial)
    // ═══════════════════════════════════════════════════════════

    public Task<List<InvInSerial>> ListInvInSerialsAsync(int docId) =>
        db.InvInSerials.AsNoTracking().Include(s => s.Product)
            .Where(s => s.DocId == docId)
            .OrderBy(s => s.ProductId).ThenBy(s => s.Id)
            .ToListAsync();

    public async Task<List<InvInSerial>> SaveInvInSerialsAsync(int docId, int productId, List<InvInSerialInput> serials, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.ToWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound", "Không tìm thấy phiếu nhập kho.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched",
                $"Chỉ khai báo Serial khi phiếu đang ở trạng thái PENDING (hiện tại: {doc.SkycicStatus}).");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid", "Hàng hóa không tồn tại.");

        var docLineQty = doc.Lines.Where(l => l.ProductId == productId).Sum(l => (decimal)l.Quantity);
        if (docLineQty <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound",
                $"Hàng {prod.Code} chưa có trong bảng chi tiết phiếu nhập.");

        var existingForProd = await db.InvInSerials.Where(x => x.DocId == docId && x.ProductId == productId).ToListAsync();
        db.InvInSerials.RemoveRange(existingForProd);

        var now = DateTime.Now;
        var defLoc = doc.ToWarehouse?.Code ?? "DEFAULT";
        var whId = doc.ToWarehouseId ?? 0;
        var dup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var added = new List<InvInSerial>();
        foreach (var raw in serials ?? [])
        {
            if (string.IsNullOrWhiteSpace(raw.SerialNo))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues", "Số Serial không được để trống.");
            var sn = raw.SerialNo.Trim();
            if (!dup.Add(sn))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvF_InventoryInInstSerialTbl_SerialNoExistDtl",
                    $"Trùng số Serial '{sn}' trên phiếu nhập {doc.Code}.");

            if (whId > 0 && await db.InvBalanceSerials.AnyAsync(b => b.WarehouseId == whId && b.ProductId == productId && b.SerialNo == sn && b.Status == "AVAILABLE"))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvF_InventoryInInstSerialTbl_SerialExistInInv",
                    $"Serial '{sn}' đã tồn tại khả dụng trong kho.");

            added.Add(new InvInSerial
            {
                DocId = docId,
                ProductId = productId,
                InvCodeInActual = string.IsNullOrWhiteSpace(raw.InvCodeInActual) ? defLoc : raw.InvCodeInActual.Trim(),
                SerialNo = sn,
                Status = "PENDING",
                LogLuAt = now,
                LogLuBy = actor
            });
        }

        if (added.Count > 0 && added.Count != docLineQty)
            throw new SkycicBizException("ErridnInventory.myCheck_InvF_InventoryIn_TotalQtySerial_QtySerialNoEqualQtyDtl",
                $"Số lượng Serial ({added.Count}) phải bằng SL dòng chi tiết ({docLineQty}).");

        db.InvInSerials.AddRange(added);
        var serSummary = added.Count > 0 ? string.Join(",", added.Select(x => x.SerialNo)) : null;
        foreach (var l in doc.Lines.Where(x => x.ProductId == productId))
        {
            l.FlagSerial = added.Count > 0;
            l.SerialNo = serSummary;
            l.LogLuAt = now; l.LogLuBy = actor;
        }
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await db.InvInSerials.AsNoTracking().Include(x => x.Product).Where(x => x.DocId == docId && x.ProductId == productId).ToListAsync();
    }

    public async Task<BizOpResult> DeleteInvInSerialAsync(int docId, int serialId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, "Chỉ xóa Serial khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched");
        var ser = await db.InvInSerials.FirstOrDefaultAsync(x => x.DocId == docId && x.Id == serialId);
        if (ser == null)
            return new(false, "Không tìm thấy Serial.", "ErridnInventory.InvF_InventoryIn_SaveX_InvF_InventoryInInstSerialTbl_SerialNoExistDtl");

        db.InvInSerials.Remove(ser);
        await db.SaveChangesAsync();

        var remaining = await db.InvInSerials.Where(x => x.DocId == docId && x.ProductId == ser.ProductId).Select(x => x.SerialNo).ToListAsync();
        foreach (var l in doc.Lines.Where(x => x.ProductId == ser.ProductId))
        {
            l.SerialNo = remaining.Count > 0 ? string.Join(",", remaining) : null;
            l.LogLuAt = DateTime.Now; l.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa Serial '{ser.SerialNo}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 5: InvF_InventoryOut/BindDataInFInventoryOut.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<StockDoc>> SearchInvOutPagedAsync(InvOutSearchFilter f)
    {
        var query = db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.Out);

        if (!string.IsNullOrWhiteSpace(f.IfInvOutNo))
        {
            var c = f.IfInvOutNo.Trim().ToUpper();
            query = query.Where(d => d.Code.ToUpper() == c);
        }
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            query = query.Where(d => d.FromWarehouseId == f.WarehouseId.Value);
        if (!string.IsNullOrWhiteSpace(f.InvOutType))
        {
            var t = f.InvOutType.Trim().ToUpper();
            query = query.Where(d => d.InvType != null && d.InvType.ToUpper() == t);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerCode))
        {
            var cc = f.CustomerCode.Trim().ToUpper();
            query = query.Where(d => d.CustomerCode != null && d.CustomerCode.ToUpper() == cc);
        }
        if (!string.IsNullOrWhiteSpace(f.RefNo))
        {
            var rn = f.RefNo.Trim().ToUpper();
            query = query.Where(d => d.RefNo != null && d.RefNo.ToUpper() == rn);
        }
        if (!string.IsNullOrWhiteSpace(f.ProfileStatus))
        {
            var ps = f.ProfileStatus.Trim();
            query = query.Where(d => (d.ProfileStatus ?? "0") == ps);
        }
        if (!string.IsNullOrWhiteSpace(f.BusinessGroupCode))
        {
            var bg = f.BusinessGroupCode.Trim().ToUpper();
            query = query.Where(d => d.BusinessGroupCode != null && d.BusinessGroupCode.ToUpper() == bg);
        }
        if (f.Status.HasValue)
            query = query.Where(d => d.Status == f.Status.Value);
        if (f.CreateDTimeFrom.HasValue)
            query = query.Where(d => d.CreatedAt >= f.CreateDTimeFrom.Value.Date);
        if (f.CreateDTimeTo.HasValue)
            query = query.Where(d => d.CreatedAt <= f.CreateDTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (f.ApprDTimeFrom.HasValue)
            query = query.Where(d => d.ApprovedAt != null && d.ApprovedAt >= f.ApprDTimeFrom.Value.Date);
        if (f.ApprDTimeTo.HasValue)
            query = query.Where(d => d.ApprovedAt != null && d.ApprovedAt <= f.ApprDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(d => EF.Functions.Like(d.Code, pat)
                || (d.CustomerCode != null && EF.Functions.Like(d.CustomerCode, pat))
                || (d.PartnerName != null && EF.Functions.Like(d.PartnerName, pat))
                || (d.RefNo != null && EF.Functions.Like(d.RefNo, pat))
                || (d.InvoiceNo != null && EF.Functions.Like(d.InvoiceNo, pat))
                || (d.InvCfCode01 != null && EF.Functions.Like(d.InvCfCode01, pat))
                || (d.Note != null && EF.Functions.Like(d.Note, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(d =>
                d.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (d.CustomerCode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.PartnerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.RefNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.InvoiceNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.InvCfCode01?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (d.Note?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<StockDoc>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<BizOpResult> DeleteInvOutAsync(int id, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.Out);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (doc.Status != DocStatus.Draft && doc.Status != DocStatus.Cancelled)
            return new(false, $"Chỉ xóa phiếu xuất ở trạng thái PENDING hoặc CANCEL (hiện tại: {doc.SkycicStatus}).",
                "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched");

        var files = await db.InvOutAttachFiles.Where(f => f.DocId == id).ToListAsync();
        db.InvOutAttachFiles.RemoveRange(files);
        db.DocLines.RemoveRange(doc.Lines);
        db.Docs.Remove(doc);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa phiếu xuất kho {doc.Code}.");
    }

    public async Task<BizOpResult> UpdInvOutBusinessGroupCodeAsync(int[] ids, string businessGroupCode, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (string.IsNullOrWhiteSpace(businessGroupCode))
            return new(false, "Mã nhóm nghiệp vụ (CN) không được trống.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo");

        var docs = await db.Docs.Where(d => d.Type == DocType.Out && ids.Contains(d.Id)).ToListAsync();
        if (docs.Count == 0)
            return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");

        var now = DateTime.Now;
        var bg = businessGroupCode.Trim();
        foreach (var d in docs)
        {
            d.BusinessGroupCode = bg;
            d.UpdatedAt = now;
            d.UpdatedBy = actor;
            d.LogLuAt = now;
            d.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, $"Đã cập nhật CN '{bg}' cho {docs.Count} phiếu xuất kho.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 6: InvF_InventoryOut/ShowPopupProFile.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<InvOutProfileView?> GetInvOutProfileAsync(int docId)
    {
        var doc = await db.Docs.AsNoTracking().Include(d => d.FromWarehouse).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return null;
        var files = await db.InvOutAttachFiles.AsNoTracking().Where(f => f.DocId == docId).OrderBy(f => f.Idx).ThenBy(f => f.Id).ToListAsync();
        return new InvOutProfileView { Doc = doc, Files = files };
    }

    public async Task<InvOutProfileView> SaveInvOutProfileAsync(int docId, string? profileStatus, string? remark,
        List<InvOutAttachFileInput>? files, string actor, bool isPartialUpdate = false)
    {
        var doc = await db.Docs.Include(d => d.FromWarehouse).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound", "Không tìm thấy phiếu xuất kho.");
        if (doc.Status != DocStatus.Posted && doc.Status != DocStatus.Cancelled)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched",
                $"Chỉ cập nhật hồ sơ khi phiếu xuất ở trạng thái APPROVE hoặc CANCEL (hiện tại: {doc.SkycicStatus}).");

        var now = DateTime.Now;
        if (!isPartialUpdate || profileStatus != null)
            doc.ProfileStatus = string.IsNullOrWhiteSpace(profileStatus) ? "0" : profileStatus.Trim();
        if (!isPartialUpdate || remark != null)
            doc.Note = remark?.Trim();
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        doc.LogLuAt = now; doc.LogLuBy = actor;

        if (files != null)
        {
            var old = await db.InvOutAttachFiles.Where(f => f.DocId == docId).ToListAsync();
            db.InvOutAttachFiles.RemoveRange(old);
            int idx = 1;
            foreach (var f in files)
            {
                if (string.IsNullOrWhiteSpace(f.AttachFileName))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_UpdProfileX_InvF_InventoryOutAttachFileTblNotFound",
                        "Tên tệp đính kèm không được để trống.");
                db.InvOutAttachFiles.Add(new InvOutAttachFile
                {
                    DocId = docId,
                    Idx = idx++,
                    AttachFileName = f.AttachFileName.Trim(),
                    AttachFilePath = f.AttachFilePath?.Trim(),
                    AttachFileSpec = f.AttachFileSpec?.Trim(),
                    AttachFileDesc = f.AttachFileDesc?.Trim(),
                    FlagIsFilePath = f.FlagIsFilePath,
                    FlagActive = f.FlagActive,
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        return (await GetInvOutProfileAsync(docId))!;
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 7: InvF_InventoryOut/ShowTonKho.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<Dictionary<string, decimal>> GetLocationStockAsync(int warehouseId, string defaultLoc, int productId)
    {
        // Tính tồn khả dụng theo vị trí từ StockDocLines đã ghi sổ + bổ sung chênh lệch theo mặc định
        var postedLines = await db.DocLines
            .AsNoTracking()
            .Include(l => l.Doc)
            .Where(l => l.ProductId == productId && l.Doc.Status == DocStatus.Posted
                && (l.Doc.ToWarehouseId == warehouseId || l.Doc.FromWarehouseId == warehouseId))
            .ToListAsync();

        var map = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in postedLines)
        {
            var loc = string.IsNullOrWhiteSpace(l.ActualLocation) ? defaultLoc : l.ActualLocation.Trim();
            if (l.Doc.ToWarehouseId == warehouseId && (l.Doc.Type == DocType.In || l.Doc.Type == DocType.Transfer))
                map[loc] = map.GetValueOrDefault(loc) + l.Quantity;
            if (l.Doc.FromWarehouseId == warehouseId && (l.Doc.Type == DocType.Out || l.Doc.Type == DocType.Transfer))
                map[loc] = map.GetValueOrDefault(loc) - l.Quantity;
        }
        // Bảo đảm tổng vị trí khớp sổ tồn kho thực tế của WmsService
        var stockMap = await inv.StockMapByWarehouseAsync(warehouseId);
        var whTotal = (decimal)stockMap.GetValueOrDefault(productId, 0);
        if (whTotal <= 0)
            return new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var pos = map.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
        if (pos.Count == 0)
        {
            pos[defaultLoc] = whTotal;
            return pos;
        }
        var sumPos = pos.Values.Sum();
        if (sumPos > whTotal)
        {
            var clamped = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var rem = whTotal;
            foreach (var kv in pos.OrderBy(k => k.Key))
            {
                if (rem <= 0) break;
                var take = Math.Min(kv.Value, rem);
                if (take > 0) { clamped[kv.Key] = take; rem -= take; }
            }
            return clamped;
        }
        if (sumPos < whTotal)
            pos[defaultLoc] = pos.GetValueOrDefault(defaultLoc, 0m) + (whTotal - sumPos);
        return pos;
    }

    public async Task<InvOutTonKhoView?> GetInvOutTonKhoAsync(int docId, int? productId)
    {
        var doc = await db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return null;

        var selectedId = productId ?? doc.Lines.FirstOrDefault()?.ProductId;
        var selectedProd = selectedId.HasValue ? await db.Products.FirstOrDefaultAsync(p => p.Id == selectedId.Value) : null;
        var rows = new List<InvOutTonKhoLocationRow>();
        if (doc.FromWarehouseId.HasValue && selectedProd != null)
        {
            var defLoc = doc.FromWarehouse?.Code ?? "DEFAULT";
            var locMap = await GetLocationStockAsync(doc.FromWarehouseId.Value, defLoc, selectedProd.Id);
            var allocatedByLoc = doc.Lines
                .Where(l => l.ProductId == selectedProd.Id)
                .GroupBy(l => string.IsNullOrWhiteSpace(l.ActualLocation) ? defLoc : l.ActualLocation.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Sum(x => (decimal)x.Quantity), StringComparer.OrdinalIgnoreCase);

            foreach (var loc in locMap.Keys.Union(allocatedByLoc.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(x => x))
            {
                var totalOk = locMap.GetValueOrDefault(loc, 0m);
                var alloc = allocatedByLoc.GetValueOrDefault(loc, 0m);
                rows.Add(new InvOutTonKhoLocationRow(loc, totalOk, alloc, Math.Max(0m, totalOk - alloc)));
            }
        }
        return new InvOutTonKhoView(doc, selectedProd, rows);
    }

    public async Task<BizOpResult> AllocateInvOutTonKhoAsync(int docId, int productId, List<InvOutTonKhoAllocInput> allocations, string actor)
    {
        var doc = await db.Docs.Include(d => d.FromWarehouse).Include(d => d.Lines)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, $"Chỉ phân bổ tồn vị trí khi phiếu ở trạng thái PENDING (hiện tại: {doc.SkycicStatus}).",
                "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched");
        if (!doc.FromWarehouseId.HasValue)
            return new(false, "Phiếu xuất chưa chọn kho xuất.", "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualNotFound");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (prod == null)
            return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound");

        var valid = (allocations ?? []).Where(a => !string.IsNullOrWhiteSpace(a.InvCode) && a.QtyOut > 0).ToList();
        if (valid.Count == 0)
            return new(false, "Vui lòng nhập SL xuất > 0 cho ít nhất 1 vị trí.", "ErridnInventory.InvF_InventoryOut_ApprX");

        var defLoc = doc.FromWarehouse?.Code ?? "DEFAULT";
        var locStock = await GetLocationStockAsync(doc.FromWarehouseId.Value, defLoc, productId);
        foreach (var g in valid.GroupBy(a => a.InvCode.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            decimal totalQtyOut = 0m;
            foreach (var a in g)
            {
                if (a.QtyOut != Math.Truncate(a.QtyOut))
                    return new(false, "Số lượng phân bổ xuất phải là số nguyên dương.", "ErridnInventory.InvF_InventoryOut_ApprX");
                totalQtyOut += a.QtyOut;
            }
            var avail = locStock.GetValueOrDefault(g.Key, 0m);
            if (totalQtyOut > avail)
                return new(false, $"Vị trí '{g.Key}' chỉ còn tồn {avail:0.##}, không đủ xuất {totalQtyOut:0.##}.",
                    "ErridnInventory.InvF_InventoryOut_ApprX");
        }

        // Giữ nguyên đơn giá/VAT từ dòng hiện tại của sản phẩm trên phiếu (nếu có)
        var template = doc.Lines.FirstOrDefault(l => l.ProductId == productId);
        var upOut = template?.UnitPrice ?? prod.SalePrice;
        var upDesc = template?.UnitPriceDesc ?? 0m;
        var vatRate = template?.VatRate ?? prod.VatRate;
        var upInv = template?.UpInv > 0 ? template.UpInv : prod.CostPrice;

        var oldLines = doc.Lines.Where(l => l.ProductId == productId).ToList();
        db.DocLines.RemoveRange(oldLines);
        foreach (var ol in oldLines) doc.Lines.Remove(ol);

        var now = DateTime.Now;
        foreach (var a in valid)
        {
            var qty = (int)a.QtyOut;
            var loc = a.InvCode.Trim();
            var valOut = qty * upOut;
            var valDesc = qty * upDesc;
            var valAfterDesc = Math.Max(0m, valOut - valDesc);
            var valVat = Math.Round(valAfterDesc * vatRate / 100m, 2);
            doc.Lines.Add(new StockDocLine
            {
                ProductId = prod.Id,
                Quantity = qty,
                UnitPrice = upOut,
                UnitPriceDesc = upDesc,
                UpInv = upInv,
                QtyInv = locStock.GetValueOrDefault(loc, 0m),
                UnitCode = prod.Uom,
                ActualLocation = loc,
                ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                VatRate = vatRate,
                ValBeforeVat = valOut,
                ValDesc = valDesc,
                ValAfterDesc = valAfterDesc,
                ValVat = valVat,
                ValAfterVat = valAfterDesc + valVat,
                StatusDtl = "PENDING",
                FlagLot = prod.FlagLot,
                FlagSerial = prod.FlagSerial,
                CodeGuid = Guid.NewGuid().ToString("D"),
                LogLuAt = now,
                LogLuBy = actor
            });
        }

        doc.TotalValBeforeVat = doc.Lines.Sum(l => l.ValBeforeVat);
        doc.TotalValDesc = doc.Lines.Sum(l => l.ValDesc);
        doc.TotalValAfterDesc = doc.Lines.Sum(l => l.ValAfterDesc);
        doc.TotalValVat = doc.Lines.Sum(l => l.ValVat);
        doc.TotalValAfterVat = doc.Lines.Sum(l => l.ValAfterVat);
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã phân bổ {valid.Sum(x => x.QtyOut):0.##} {prod.Uom} {prod.Code} qua {valid.Count} vị trí.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 8: InvF_InventoryCusReturn/BindDataInvF_InventoryCusReturn.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<InvCusReturn>> SearchCusReturnsPagedAsync(CusReturnSearchFilter f)
    {
        var query = db.InvCusReturns
            .Include(r => r.Warehouse)
            .Include(r => r.Lines).ThenInclude(l => l.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IfInvCusReturnNo) && IsAscii(f.IfInvCusReturnNo.Trim()))
        {
            var patCode = $"%{f.IfInvCusReturnNo.Trim()}%";
            query = query.Where(r => EF.Functions.Like(r.Code, patCode));
        }
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            query = query.Where(r => r.WarehouseId == f.WarehouseId.Value);
        if (!string.IsNullOrWhiteSpace(f.CustomerCode))
        {
            var cc = f.CustomerCode.Trim().ToUpper();
            query = query.Where(r => r.CustomerCode != null && r.CustomerCode.ToUpper() == cc);
        }
        if (!string.IsNullOrWhiteSpace(f.RefNo))
        {
            var rn = f.RefNo.Trim().ToUpper();
            query = query.Where(r => r.RefNo != null && r.RefNo.ToUpper() == rn);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceNo))
        {
            var invNo = f.InvoiceNo.Trim().ToUpper();
            query = query.Where(r => r.InvoiceNo != null && r.InvoiceNo.ToUpper() == invNo);
        }
        if (!string.IsNullOrWhiteSpace(f.OrderNo) && IsAscii(f.OrderNo.Trim()))
        {
            var patOrd = $"%{f.OrderNo.Trim()}%";
            query = query.Where(r => r.OrderNo != null && EF.Functions.Like(r.OrderNo, patOrd));
        }
        if (!string.IsNullOrWhiteSpace(f.ProductCode) && IsAscii(f.ProductCode.Trim()))
        {
            var patProd = $"%{f.ProductCode.Trim()}%";
            query = query.Where(r => r.Lines.Any(l => l.Product != null && (EF.Functions.Like(l.Product.Code, patProd) || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, patProd)))));
        }
        if (f.Status.HasValue)
            query = query.Where(r => r.Status == f.Status.Value);
        if (f.CreateDTimeFrom.HasValue)
            query = query.Where(r => r.CreatedAt >= f.CreateDTimeFrom.Value.Date);
        if (f.CreateDTimeTo.HasValue)
            query = query.Where(r => r.CreatedAt <= f.CreateDTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (f.ApprDTimeFrom.HasValue)
            query = query.Where(r => r.ApprovedAt != null && r.ApprovedAt >= f.ApprDTimeFrom.Value.Date);
        if (f.ApprDTimeTo.HasValue)
            query = query.Where(r => r.ApprovedAt != null && r.ApprovedAt <= f.ApprDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(r => EF.Functions.Like(r.Code, pat)
                || (r.CustomerCode != null && EF.Functions.Like(r.CustomerCode, pat))
                || (r.CustomerName != null && EF.Functions.Like(r.CustomerName, pat))
                || (r.RefNo != null && EF.Functions.Like(r.RefNo, pat))
                || (r.InvoiceNo != null && EF.Functions.Like(r.InvoiceNo, pat))
                || (r.OrderNo != null && EF.Functions.Like(r.OrderNo, pat))
                || (r.Remark != null && EF.Functions.Like(r.Remark, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.IfInvCusReturnNo) && !IsAscii(f.IfInvCusReturnNo.Trim()))
            list = list.Where(r => r.Code.Contains(f.IfInvCusReturnNo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(f.OrderNo) && !IsAscii(f.OrderNo.Trim()))
            list = list.Where(r => r.OrderNo?.Contains(f.OrderNo.Trim(), StringComparison.OrdinalIgnoreCase) ?? false).ToList();
        if (!string.IsNullOrWhiteSpace(f.ProductCode) && !IsAscii(f.ProductCode.Trim()))
        {
            var pc = f.ProductCode.Trim();
            list = list.Where(r => r.Lines.Any(l => l.Product != null && (l.Product.Code.Contains(pc, StringComparison.OrdinalIgnoreCase) || (l.Product.ProductCodeUser?.Contains(pc, StringComparison.OrdinalIgnoreCase) ?? false)))).ToList();
        }
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(r =>
                r.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (r.CustomerCode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.CustomerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.RefNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.InvoiceNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.OrderNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.Remark?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<InvCusReturn>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<BizOpResult> DeleteCusReturnAsync(int id, string actor)
    {
        var doc = await db.InvCusReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending && doc.Status != InvFormStatus.Cancel)
            return new(false, $"Chỉ xóa phiếu KH trả hàng ở trạng thái PENDING hoặc CANCEL (hiện tại: {doc.Status.ToString().ToUpperInvariant()}).",
                "ErridnInventory.InvF_InventoryCusReturn_CheckDB_StatusNotMatched");

        var lots = await db.InvCusReturnLots.Where(x => x.CusReturnId == id).ToListAsync();
        var sers = await db.InvCusReturnSerials.Where(x => x.CusReturnId == id).ToListAsync();
        db.InvCusReturnLots.RemoveRange(lots);
        db.InvCusReturnSerials.RemoveRange(sers);
        db.InvCusReturnLines.RemoveRange(doc.Lines);
        db.InvCusReturns.Remove(doc);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa phiếu KH trả hàng {doc.Code}.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 9: InvF_MoveOrd/ShowPopupLo.cshtml (InvF_MoveOrdInstLot)
    // ═══════════════════════════════════════════════════════════

    public async Task<MoveOrdLotsView?> GetMoveOrdLotsAsync(int moveOrdId)
    {
        var mo = await db.InvMoveOrds
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.Lines).ThenInclude(l => l.Product)
            .Include(m => m.Lots).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(m => m.Id == moveOrdId);
        if (mo == null) return null;

        var prodIds = mo.Lines.Select(l => l.ProductId).Distinct().ToList();
        var availLots = await db.InvBalanceLots
            .AsNoTracking()
            .Include(b => b.Product)
            .Where(b => b.WarehouseId == mo.FromWarehouseId && b.QtyTotalOk > 0 && (prodIds.Count == 0 || prodIds.Contains(b.ProductId)))
            .OrderBy(b => b.ProductId).ThenBy(b => b.ProductLotNo)
            .ToListAsync();

        return new MoveOrdLotsView(mo, availLots, mo.Lots);
    }

    public async Task<List<InvMoveOrdLot>> SaveMoveOrdLotsAsync(int moveOrdId, int productId, List<MoveOrdLotInput> lots, string actor)
    {
        var mo = await db.InvMoveOrds
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.Lines)
            .Include(m => m.Lots)
            .FirstOrDefaultAsync(m => m.Id == moveOrdId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound", "Không tìm thấy lệnh điều chuyển.");
        if (mo.Status != InvFormStatus.Pending)
            throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_CheckDB_StatusNotMatched",
                $"Chỉ khai báo Lô điều chuyển khi ở trạng thái PENDING (hiện tại: {mo.Status.ToString().ToUpperInvariant()}).");

        var lineQty = mo.Lines.Where(l => l.ProductId == productId).Sum(l => l.Qty);
        if (lineQty <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTblNotFound",
                "Hàng hóa chưa có trong dòng chi tiết lệnh điều chuyển.");

        var old = mo.Lots.Where(l => l.ProductId == productId).ToList();
        db.InvMoveOrdLots.RemoveRange(old);
        foreach (var o in old) mo.Lots.Remove(o);

        var now = DateTime.Now;
        var defOut = mo.Lines.FirstOrDefault(l => l.ProductId == productId)?.InvCodeOut ?? mo.FromWarehouse?.Code ?? "";
        var defIn = mo.Lines.FirstOrDefault(l => l.ProductId == productId)?.InvCodeIn ?? mo.ToWarehouse?.Code ?? "";
        var dup = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var added = new List<InvMoveOrdLot>();

        foreach (var raw in lots ?? [])
        {
            if (string.IsNullOrWhiteSpace(raw.ProductLotNo) || raw.Qty <= 0)
                throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_MoveOrdInstLotNotFound", "Thông tin Lô điều chuyển không hợp lệ.");
            var lotNo = raw.ProductLotNo.Trim();
            var srcLoc = string.IsNullOrWhiteSpace(raw.InvCodeOut) ? defOut : raw.InvCodeOut.Trim();
            if (!dup.Add($"{lotNo}||{srcLoc}"))
                throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdInstLotTbl_LotNoExistDtl",
                    $"Trùng số lô '{lotNo}' tại vị trí '{srcLoc}' trên lệnh điều chuyển.");

            var balLot = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                b.WarehouseId == mo.FromWarehouseId && b.ProductId == productId && b.ProductLotNo == lotNo && b.InvCode == srcLoc);
            if (balLot == null || raw.Qty > balLot.QtyTotalOk)
                throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_MoveOrdInstLotNotFound",
                    balLot == null
                        ? $"Lô '{lotNo}' tại '{srcLoc}' không tồn tại trong tồn kho."
                        : $"Lô '{lotNo}' tại '{srcLoc}' chỉ còn tồn {balLot.QtyTotalOk:0.##}, không đủ điều chuyển {raw.Qty:0.##}.");

            added.Add(new InvMoveOrdLot
            {
                MoveOrdId = moveOrdId,
                ProductId = productId,
                InvCodeOut = srcLoc,
                InvCodeIn = string.IsNullOrWhiteSpace(raw.InvCodeIn) ? defIn : raw.InvCodeIn.Trim(),
                ProductLotNo = lotNo,
                Qty = raw.Qty,
                Status = "PENDING",
                LogLuAt = now,
                LogLuBy = actor
            });
        }

        if (added.Count > 0 && added.Sum(x => x.Qty) != lineQty)
            throw new SkycicBizException("ErridnInventory.myCheck_InvF_MoveOrd_TotalQtyLot_QtyLOTNoEqualQtyDtl",
                $"Tổng số lượng Lô ({added.Sum(x => x.Qty)}) phải bằng số lượng trên dòng chi tiết ({lineQty}).");

        foreach (var a in added) mo.Lots.Add(a);
        foreach (var l in mo.Lines.Where(x => x.ProductId == productId)) { l.FlagLot = added.Count > 0; l.LogLuAt = now; l.LogLuBy = actor; }
        mo.UpdatedAt = now; mo.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return await db.InvMoveOrdLots.AsNoTracking().Include(x => x.Product).Where(x => x.MoveOrdId == moveOrdId && x.ProductId == productId).ToListAsync();
    }

    public async Task<BizOpResult> DeleteMoveOrdLotAsync(int moveOrdId, int lotId, string actor)
    {
        var mo = await db.InvMoveOrds.FirstOrDefaultAsync(m => m.Id == moveOrdId);
        if (mo == null)
            return new(false, "Không tìm thấy lệnh điều chuyển.", "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound");
        if (mo.Status != InvFormStatus.Pending)
            return new(false, "Chỉ xóa Lô khi lệnh ở trạng thái PENDING.", "ErridnInventory.InvF_MoveOrd_CheckDB_StatusNotMatched");
        var lot = await db.InvMoveOrdLots.FirstOrDefaultAsync(l => l.MoveOrdId == moveOrdId && l.Id == lotId);
        if (lot == null)
            return new(false, "Không tìm thấy dòng Lô điều chuyển.", "ErridnInventory.InvF_MoveOrd_SaveX_MoveOrdInstLotNotFound");

        db.InvMoveOrdLots.Remove(lot);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa lô '{lot.ProductLotNo}' khỏi lệnh điều chuyển.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 10: InvFInvAudit/GetTonKhoNoKK.cshtml (Tồn kho chưa kiểm kê)
    // ═══════════════════════════════════════════════════════════

    public async Task<List<AuditTonKhoNoKKRow>> GetAuditTonKhoNoKKAsync(int auditId, string? productCode, string? invCode)
    {
        var audit = await db.InvAudits
            .Include(a => a.Warehouse)
            .Include(a => a.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");

        var whCode = audit.Warehouse?.Code ?? "DEFAULT";
        var stockMap = await inv.StockMapByWarehouseAsync(audit.WarehouseId);
        var products = await db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        var lineByProd = audit.Lines.GroupBy(l => l.ProductId).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<AuditTonKhoNoKKRow>();
        foreach (var p in products)
        {
            var sysQty = (decimal)stockMap.GetValueOrDefault(p.Id, 0);
            lineByProd.TryGetValue(p.Id, out var pLines);

            if (pLines != null && pLines.Count > 0)
            {
                foreach (var l in pLines.Where(x => !x.FlagAudit))
                {
                    var loc = l.InvCodeActual ?? l.InvCodeInit ?? whCode;
                    rows.Add(new AuditTonKhoNoKKRow(
                        p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.Name, l.UnitCode ?? p.Uom,
                        loc, sysQty, l.QtyInit, l.QtyActual, true, false, "Chưa xác nhận Đã kiểm (FlagAudit=0)"));
                }
            }
            else if (sysQty > 0)
            {
                var locStock = await GetLocationStockAsync(audit.WarehouseId, whCode, p.Id);
                if (locStock.Count > 0)
                {
                    foreach (var kv in locStock.OrderBy(k => k.Key))
                    {
                        rows.Add(new AuditTonKhoNoKKRow(
                            p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.Name, p.Uom,
                            kv.Key, kv.Value, kv.Value, kv.Value, false, false, "Có tồn kho nhưng chưa đưa vào phiếu"));
                    }
                }
                else
                {
                    rows.Add(new AuditTonKhoNoKKRow(
                        p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.Name, p.Uom,
                        whCode, sysQty, sysQty, sysQty, false, false, "Có tồn kho nhưng chưa đưa vào phiếu"));
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pc = productCode.Trim();
            rows = rows.Where(r => r.ProductCode.Contains(pc, StringComparison.OrdinalIgnoreCase)
                || r.ProductCodeUser.Contains(pc, StringComparison.OrdinalIgnoreCase)
                || r.ProductName.Contains(pc, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(invCode))
        {
            var ic = invCode.Trim();
            rows = rows.Where(r => r.InvCode.Contains(ic, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return rows;
    }

    public async Task<InvAuditLine> QuickAddAuditNoKKAsync(int auditId, int productId, string? invCodeActual, decimal qtyActual, string actor)
    {
        var audit = await db.InvAudits.Include(a => a.Warehouse).Include(a => a.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
        if (audit.Status != InvFormStatus.Pending && audit.Status != InvFormStatus.Approve)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched",
                $"Không thể cập nhật dòng chưa kiểm kê khi phiếu ở trạng thái {audit.Status.ToString().ToUpperInvariant()}.");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", "Hàng hóa không tồn tại.");
        if (qtyActual < 0)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTblInvalid", "Số lượng kiểm kê không được âm.");

        var now = DateTime.Now;
        var stockMap = await inv.StockMapByWarehouseAsync(audit.WarehouseId);
        var sysQty = (decimal)stockMap.GetValueOrDefault(productId, 0);
        var whCode = audit.Warehouse?.Code ?? "DEFAULT";
        var loc = string.IsNullOrWhiteSpace(invCodeActual) ? whCode : invCodeActual.Trim();

        var existing = audit.Lines.FirstOrDefault(l => l.ProductId == productId && !l.FlagAudit
            && string.Equals(l.InvCodeInit ?? whCode, loc, StringComparison.OrdinalIgnoreCase))
            ?? audit.Lines.FirstOrDefault(l => l.ProductId == productId && !l.FlagAudit);
        if (existing != null)
        {
            existing.InvCodeActual = loc;
            existing.QtyActual = qtyActual;
            existing.ValAudit = Math.Round(qtyActual * existing.UpAudit, 2);
            existing.InventoryAction = existing.FlagExist
                ? (!string.Equals(loc, existing.InvCodeInit ?? whCode, StringComparison.OrdinalIgnoreCase) && qtyActual == existing.QtyInit
                    ? "MOVE"
                    : (qtyActual > existing.QtyInit ? "IN" : qtyActual < existing.QtyInit ? "OUT" : "NORMAL"))
                : "IN";
            existing.FlagAudit = true;
            existing.LogLuAt = now; existing.LogLuBy = actor;
            await db.SaveChangesAsync();
            return existing;
        }

        var line = new InvAuditLine
        {
            AuditId = auditId,
            ProductId = productId,
            InvCodeInit = whCode,
            InvCodeActual = loc,
            QtyInit = sysQty,
            QtyActual = qtyActual,
            UpAudit = prod.CostPrice,
            ValAudit = Math.Round(qtyActual * prod.CostPrice, 2),
            VatRate = prod.VatRate,
            UnitCode = prod.Uom,
            InventoryAction = sysQty > 0 && !string.Equals(loc, whCode, StringComparison.OrdinalIgnoreCase) && qtyActual == sysQty
                ? "MOVE"
                : (qtyActual > sysQty ? "IN" : qtyActual < sysQty ? "OUT" : "NORMAL"),
            FlagExist = sysQty > 0,
            FlagAudit = true,
            StatusDtl = "PENDING",
            LogLuAt = now,
            LogLuBy = actor
        };
        audit.Lines.Add(line);
        await db.SaveChangesAsync();
        return await db.InvAuditLines.Include(l => l.Product).FirstAsync(l => l.Id == line.Id);
    }
}
