using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

/// <summary>Lỗi nghiệp vụ mang đúng mã lỗi canonical TError.ErridnInventory.* từ Skycic Biz/Form.cs.</summary>
public sealed class SkycicBizException(string errCode, string message) : Exception(message)
{
    public string ErrCode { get; } = errCode;
}

/// <summary>Kết quả thao tác nghiệp vụ kèm mã lỗi canonical (khi ok=false).</summary>
public sealed record BizOpResult(bool Ok, string Msg, string? ErrCode = null);

/// <summary>
/// Nghiệp vụ kho lõi port 1:1 từ VinaWMS (Dev/V10):
/// - Nhập kho: Info_InvF_InventoryIn + Load_Table_InvF_InventoryInDtl (StockDoc Type=In + StockDocLine)
/// - Xuất kho: Load_Table_InvF_InventoryOutDtl (StockDoc Type=Out + StockDocLine)
/// - Xuất trả NCC: Load_Table_InvF_InventoryReturnSup (InvReturnSup + InvReturnSupLine)
/// </summary>
public interface IInvOperationsService
{
    // ── Nhập kho (InvF_InventoryIn / InvF_InventoryInDtl) ──
    Task<List<StockDoc>> ListInvInAsync(string? q, DocStatus? status, int? warehouseId);
    Task<StockDoc?> GetInvInAsync(int id);
    Task<StockDoc> SaveInvInAsync(StockDoc input, List<StockDocLine>? lines, string actor);
    Task<BizOpResult> AddInvInLineAsync(int docId, StockDocLine line, string actor);
    Task<BizOpResult> UpdateInvInLineAsync(int docId, int lineId, StockDocLine line, string actor);
    Task<BizOpResult> DeleteInvInLineAsync(int docId, int lineId, string actor);
    Task<BizOpResult> UpdateInvInInvoiceAsync(int docId, string? invoiceNo, DateTime? invoiceDate, string? invoiceSign, string? businessGroupCode, string actor);
    Task<BizOpResult> ApproveInvInAsync(int docId, string actor);
    Task<BizOpResult> CancelInvInAsync(int docId, string actor);

    // ── Xuất kho (InvF_InventoryOut / InvF_InventoryOutDtl) ──
    Task<List<StockDoc>> ListInvOutAsync(string? q, DocStatus? status, int? warehouseId);
    Task<StockDoc?> GetInvOutAsync(int id);
    Task<StockDoc> SaveInvOutAsync(StockDoc input, List<StockDocLine>? lines, string actor);
    Task<BizOpResult> AddInvOutLineAsync(int docId, StockDocLine line, string actor);
    Task<BizOpResult> UpdateInvOutLineAsync(int docId, int lineId, StockDocLine line, string actor);
    Task<BizOpResult> DeleteInvOutLineAsync(int docId, int lineId, string actor);
    Task<BizOpResult> UpdateInvOutInvoiceAsync(int docId, string? invoiceNo, DateTime? invoiceDate, string? invoiceSign, string? businessGroupCode, string actor);
    Task<BizOpResult> ApproveInvOutAsync(int docId, string actor);
    Task<BizOpResult> CancelInvOutAsync(int docId, string actor);

    // ── Xuất trả NCC (InvF_InventoryReturnSup / InvF_InventoryReturnSupDtl) ──
    Task<List<InvReturnSup>> ListReturnSupAsync(string? q, InvFormStatus? status, int? warehouseId);
    Task<InvReturnSup?> GetReturnSupAsync(int id);
    Task<InvReturnSup> SaveReturnSupAsync(InvReturnSup input, List<InvReturnSupLine>? lines, string actor);
    Task<BizOpResult> AddReturnSupLineAsync(int returnSupId, InvReturnSupLine line, string actor);
    Task<BizOpResult> UpdateReturnSupLineAsync(int returnSupId, int lineId, InvReturnSupLine line, string actor);
    Task<BizOpResult> DeleteReturnSupLineAsync(int returnSupId, int lineId, string actor);
    Task<BizOpResult> ApproveReturnSupAsync(int id, string actor);
    Task<BizOpResult> CancelReturnSupAsync(int id, string actor);

    // ── Tra cứu hỗ trợ ──
    Task<List<Product>> SearchProductsAsync(string? q);
    Task<Dictionary<int, int>> StockMapByWarehouseAsync(int warehouseId);
}

public class InvOperationsService(AppDbContext db, IWmsService wms) : IInvOperationsService
{
    private static readonly HashSet<string> ValidInvInRefTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PRINTERORDER", "ADJUST", "PURCHASE", "AUDITIN"
    };

    private static readonly HashSet<string> ValidInvOutRefTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ORDERDL", "ORDERSO", "ORDERSR", "RO", "INVOUT", "ADJUST", "SHIPORDER", "ROPARTOS"
    };

    // ═══════════════════════════════════════════════════════════
    // 1. NHẬP KHO — InvF_InventoryIn & InvF_InventoryInDtl
    // ═══════════════════════════════════════════════════════════

    public async Task<List<StockDoc>> ListInvInAsync(string? q, DocStatus? status, int? warehouseId)
    {
        var query = db.Docs
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.In);
        if (status.HasValue) query = query.Where(d => d.Status == status.Value);
        if (warehouseId.HasValue) query = query.Where(d => d.ToWarehouseId == warehouseId.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(d =>
                EF.Functions.Like(d.Code, pat)
                || (d.PartnerName != null && EF.Functions.Like(d.PartnerName, pat))
                || (d.CustomerCode != null && EF.Functions.Like(d.CustomerCode, pat))
                || (d.InvoiceNo != null && EF.Functions.Like(d.InvoiceNo, pat))
                || (d.RefNo != null && EF.Functions.Like(d.RefNo, pat))
                || (d.InvCfCode01 != null && EF.Functions.Like(d.InvCfCode01, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(d => d.CreatedAt).ToListAsync();
    }

    public Task<StockDoc?> GetInvInAsync(int id) =>
        db.Docs
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.In);

    public async Task<StockDoc> SaveInvInAsync(StockDoc input, List<StockDocLine>? lines, string actor)
    {
        var now = DateTime.Now;
        StockDoc doc;
        var isNew = input.Id <= 0;
        if (!isNew)
        {
            doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == input.Id && d.Type == DocType.In)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo", "Không tìm thấy phiếu nhập kho.");
            // Guard Biz/Form.cs:170286-170296: chỉ sửa phiếu khi PENDING
            if (doc.Status != DocStatus.Draft)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus",
                    $"Phiếu nhập {doc.Code} đang ở trạng thái {doc.SkycicStatus}, chỉ cho sửa khi PENDING.");
        }
        else
        {
            var nextNum = await db.Docs.CountAsync() + 1;
            var code = string.IsNullOrWhiteSpace(input.Code) ? $"PN{now:yyMMdd}-{nextNum:D3}" : input.Code.Trim();
            var codeUpper = code.ToUpper();
            if (await db.Docs.AnyAsync(d => d.Code.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo",
                    $"Số phiếu nhập '{code}' đã tồn tại.");
            doc = new StockDoc
            {
                Type = DocType.In,
                Code = code,
                Status = DocStatus.Draft,
                CreatedAt = now,
                CreatedBy = actor,
                Date = input.Date == default ? now : input.Date,
                CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid
            };
        }

        // Guard Biz/Form.cs:170335 — Mst_InvInType_CheckDB
        if (string.IsNullOrWhiteSpace(input.InvType))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues", "Chưa chọn Loại nhập kho (InvInType).");

        // Guard Biz/Form.cs:170348 — Mst_Inventory_CheckDB
        if (!input.ToWarehouseId.HasValue || input.ToWarehouseId.Value <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues", "Chưa chọn Kho nhập (InvCodeIn).");
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.ToWarehouseId.Value)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues", "Kho nhập không tồn tại.");

        // Guard Biz/Form.cs:170359-170370 — InvF_InventoryIn_SaveX_InvalidCustomerCode
        if (string.IsNullOrWhiteSpace(input.CustomerCode))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidCustomerCode", "Chưa chọn Mã nhà cung cấp (CustomerCode).");

        // Guard Biz/Form.cs:170484-170517 — RefNo => bắt buộc RefNoSys & RefType hợp lệ
        if (!string.IsNullOrWhiteSpace(input.RefNo))
        {
            if (string.IsNullOrWhiteSpace(input.RefNoSys))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidRefNoSys",
                    "Khi có Số tham chiếu (RefNo) bắt buộc phải có RefNoSys.");
            if (string.IsNullOrWhiteSpace(input.RefType))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidRefType",
                    "Khi có Số tham chiếu (RefNo) bắt buộc phải chọn RefType.");
        }
        if (!string.IsNullOrWhiteSpace(input.RefType) && !ValidInvInRefTypes.Contains(input.RefType.Trim()))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidRefType",
                $"RefType '{input.RefType}' không hợp lệ (cho phép: PRINTERORDER, ADJUST, PURCHASE, AUDITIN).");

        doc.ToWarehouseId = wh.Id;
        doc.InvType = input.InvType.Trim();
        doc.InvAudNo = input.InvAudNo?.Trim();
        doc.CustomerCode = input.CustomerCode.Trim();
        doc.PartnerName = string.IsNullOrWhiteSpace(input.PartnerName) ? input.CustomerCode.Trim() : input.PartnerName.Trim();
        doc.CustomerAddress = input.CustomerAddress?.Trim();
        doc.OrderNoSys = input.OrderNoSys?.Trim();
        doc.OrderNo = input.OrderNo?.Trim();
        doc.OrderType = input.OrderType?.Trim();
        doc.RefNoSys = input.RefNoSys?.Trim();
        doc.RefNo = input.RefNo?.Trim();
        doc.RefType = input.RefType?.Trim();
        doc.UserDeliver = input.UserDeliver?.Trim();
        doc.InvoiceNo = input.InvoiceNo?.Trim();
        doc.InvoiceDate = input.InvoiceDate;
        doc.InvoiceSign = input.InvoiceSign?.Trim();
        doc.FlagQr = input.FlagQr;
        doc.FlagSynced = input.FlagSynced;
        doc.BusinessGroupCode = input.BusinessGroupCode?.Trim();
        doc.InvCfCode01 = input.InvCfCode01?.Trim();
        doc.InvCfCode02 = input.InvCfCode02?.Trim();
        doc.InvCfCode03 = input.InvCfCode03?.Trim();
        doc.Note = input.Note?.Trim();
        doc.UpdatedAt = now;
        doc.UpdatedBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;

        if (lines != null)
        {
            var prods = await db.Products.ToDictionaryAsync(p => p.Id);
            if (doc.Id > 0 && doc.Lines.Count > 0)
            {
                db.DocLines.RemoveRange(doc.Lines);
                doc.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                if (raw.ProductId <= 0 || !prods.TryGetValue(raw.ProductId, out var p))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid",
                        $"Hàng hóa ProductId={raw.ProductId} không hợp lệ.");
                if (raw.Quantity <= 0 || raw.UnitPrice < 0 || raw.VatRate < 0 || raw.UnitPriceDesc < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues",
                        $"Dòng hàng {p.Code} có giá trị âm hoặc số lượng <= 0.");
                doc.Lines.Add(BuildInvInLine(raw, p, wh.Code, actor, now));
            }
        }

        RecalcInvInTotals(doc);
        if (isNew) db.Docs.Add(doc);
        await db.SaveChangesAsync();
        return doc;
    }

    public async Task<BizOpResult> AddInvInLineAsync(int docId, StockDocLine line, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.ToWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo");
        if (doc.Status != DocStatus.Draft) return new(false, "Chỉ thêm dòng khi phiếu đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus");
        if (line.ProductId <= 0 || line.Quantity <= 0 || line.UnitPrice < 0 || line.VatRate < 0)
            return new(false, "Số lượng phải > 0, đơn giá và VAT không được âm.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == line.ProductId);
        if (prod == null) return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid");

        var built = BuildInvInLine(line, prod, doc.ToWarehouse?.Code, actor, DateTime.Now);
        doc.Lines.Add(built);
        RecalcInvInTotals(doc);
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã thêm {prod.Code} (SL {built.Quantity}).");
    }

    public async Task<BizOpResult> UpdateInvInLineAsync(int docId, int lineId, StockDocLine line, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.ToWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo");
        if (doc.Status != DocStatus.Draft) return new(false, "Chỉ sửa dòng khi phiếu đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound");
        if (line.Quantity <= 0 || line.UnitPrice < 0 || line.UnitPriceDesc < 0 || line.VatRate < 0)
            return new(false, "Số lượng phải > 0, đơn giá và VAT không được âm.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues");

        var now = DateTime.Now;
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == target.ProductId);
        var built = BuildInvInLine(new StockDocLine
        {
            ProductId = target.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, UnitPriceDesc = line.UnitPriceDesc,
            VatRate = line.VatRate, ActualLocation = line.ActualLocation ?? target.ActualLocation,
            UnitCode = line.UnitCode ?? target.UnitCode, LotNo = line.LotNo, SerialNo = line.SerialNo,
            FlagLot = line.FlagLot, FlagSerial = line.FlagSerial, Remark = line.Remark, QtyReturn = target.QtyReturn, CodeGuid = target.CodeGuid
        }, prod, doc.ToWarehouse?.Code, actor, now);
        target.Quantity = built.Quantity; target.UnitPrice = built.UnitPrice; target.UnitPriceDesc = built.UnitPriceDesc;
        target.VatRate = built.VatRate; target.ValBeforeVat = built.ValBeforeVat; target.ValDesc = built.ValDesc;
        target.ValVat = built.ValVat; target.ValAfterDesc = built.ValAfterDesc; target.ValAfterVat = built.ValAfterVat;
        target.ActualLocation = built.ActualLocation; target.UnitCode = built.UnitCode;
        target.LotNo = built.LotNo; target.SerialNo = built.SerialNo; target.FlagLot = built.FlagLot; target.FlagSerial = built.FlagSerial;
        target.Remark = built.Remark; target.LogLuAt = now; target.LogLuBy = actor;
        RecalcInvInTotals(doc);
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã cập nhật dòng hàng nhập kho.");
    }

    public async Task<BizOpResult> DeleteInvInLineAsync(int docId, int lineId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo");
        if (doc.Status != DocStatus.Draft) return new(false, "Chỉ xóa dòng khi phiếu đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound");
        db.DocLines.Remove(target);
        doc.Lines.Remove(target);
        RecalcInvInTotals(doc);
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã xóa dòng hàng hóa.");
    }

    // Guard Biz/Form.cs:179964-179970 (InvF_InventoryIn_UpdInvoiceInforX):
    // Chỉ cho phép cập nhật thông tin hóa đơn khi phiếu ở trạng thái APPROVE (Posted).
    public async Task<BizOpResult> UpdateInvInInvoiceAsync(int docId, string? invoiceNo, DateTime? invoiceDate, string? invoiceSign, string? businessGroupCode, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_UpdInvoiceInfor");
        if (doc.Status != DocStatus.Posted)
            return new(false, $"Chỉ lưu thông tin HĐ khi phiếu đã duyệt (APPROVE). Hiện tại: {doc.SkycicStatus}.", "ErridnInventory.InvF_InventoryIn_UpdInvoiceInfor");
        doc.InvoiceNo = invoiceNo?.Trim();
        doc.InvoiceDate = invoiceDate;
        doc.InvoiceSign = invoiceSign?.Trim();
        if (businessGroupCode != null) doc.BusinessGroupCode = businessGroupCode.Trim();
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        doc.LogLuAt = DateTime.Now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã lưu thông tin hóa đơn (UpdInvoiceInfor).");
    }

    public async Task<BizOpResult> ApproveInvInAsync(int docId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.ToWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_Appr");
        if (doc.Status != DocStatus.Draft) return new(false, $"Phiếu đang ở trạng thái {doc.SkycicStatus}, không thể duyệt.", "ErridnInventory.InvF_InventoryIn_Appr");
        if (doc.Lines.Count == 0) return new(false, "Phiếu chưa có dòng hàng hóa nhập kho.", "ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound");

        var lots = await db.InvInLots.AsNoTracking().Where(l => l.DocId == docId).ToListAsync();
        var serials = await db.InvInSerials.AsNoTracking().Where(s => s.DocId == docId).ToListAsync();
        foreach (var g in lots.GroupBy(x => x.ProductId))
        {
            var lineQty = doc.Lines.Where(l => l.ProductId == g.Key).Sum(l => (decimal)l.Quantity);
            if (g.Sum(x => x.Qty) != lineQty)
                return new(false, "Tổng số lượng Lô nhập không khớp số lượng trên chi tiết phiếu.", "ErridnInventory.myCheck_InvF_InventoryIn_TotalQtyLot_QtyLOTNoEqualQtyDtl");
        }
        foreach (var g in serials.GroupBy(x => x.ProductId))
        {
            var lineQty = doc.Lines.Where(l => l.ProductId == g.Key).Sum(l => (decimal)l.Quantity);
            if (g.Count() != lineQty)
                return new(false, "Số lượng Serial nhập không khớp số lượng trên chi tiết phiếu.", "ErridnInventory.myCheck_InvF_InventoryIn_TotalQtySerial_QtySerialNoEqualQtyDtl");
        }

        // Ghi sổ và cộng tồn lô phải cùng thành công hoặc cùng không
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;
        doc.ApprovedBy = actor;
        var (ok, msg) = await wms.PostDocAsync(docId);
        if (!ok) return new(false, msg, "ErridnInventory.InvF_InventoryIn_Appr");

        var now = DateTime.Now;
        var whId = doc.ToWarehouseId ?? 0;
        var defLoc = doc.ToWarehouse?.Code ?? "DEFAULT";
        if (whId > 0 && (lots.Count > 0 || serials.Count > 0))
        {
            foreach (var lot in lots)
            {
                var loc = string.IsNullOrWhiteSpace(lot.InvCodeInActual) ? defLoc : lot.InvCodeInActual.Trim();
                var balLot = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                    b.WarehouseId == whId && b.ProductId == lot.ProductId && b.ProductLotNo == lot.ProductLotNo && b.InvCode == loc);
                if (balLot == null)
                {
                    db.InvBalanceLots.Add(new InvBalanceLot
                    {
                        WarehouseId = whId, InvCode = loc, ProductId = lot.ProductId, ProductLotNo = lot.ProductLotNo,
                        QtyTotalOk = lot.Qty, QtyAvailOk = lot.Qty, ProductionDate = lot.ProductionDate,
                        ExpiredDate = lot.ExpiredDate, ValDateExpired = lot.ValDateExpired, UpdatedAt = now, LogLuBy = actor
                    });
                }
                else
                {
                    balLot.QtyTotalOk += lot.Qty;
                    balLot.QtyAvailOk = Math.Max(0m, balLot.QtyTotalOk - balLot.QtyBlockOk);
                    balLot.ProductionDate ??= lot.ProductionDate;
                    balLot.ExpiredDate ??= lot.ExpiredDate;
                    balLot.UpdatedAt = now;
                    balLot.LogLuBy = actor;
                }
                lot.Status = "APPROVE"; lot.LogLuAt = now; lot.LogLuBy = actor;
            }
            foreach (var ser in serials)
            {
                var loc = string.IsNullOrWhiteSpace(ser.InvCodeInActual) ? defLoc : ser.InvCodeInActual.Trim();
                var balSer = await db.InvBalanceSerials.FirstOrDefaultAsync(b =>
                    b.WarehouseId == whId && b.ProductId == ser.ProductId && b.SerialNo == ser.SerialNo);
                if (balSer == null)
                {
                    db.InvBalanceSerials.Add(new InvBalanceSerial
                    {
                        WarehouseId = whId, InvCode = loc, ProductId = ser.ProductId, SerialNo = ser.SerialNo,
                        Status = "AVAILABLE", RefNoType = "INVIN", RefNoPk = doc.Code, UpdatedAt = now, LogLuBy = actor
                    });
                }
                else
                {
                    balSer.InvCode = loc; balSer.Status = "AVAILABLE"; balSer.RefNoType = "INVIN"; balSer.RefNoPk = doc.Code;
                    balSer.UpdatedAt = now; balSer.LogLuBy = actor;
                }
                ser.Status = "APPROVE"; ser.LogLuAt = now; ser.LogLuBy = actor;
            }
            await db.SaveChangesAsync();
        }
        if (tx != null) await tx.CommitAsync();
        return new(true, msg);
    }

    public async Task<BizOpResult> CancelInvInAsync(int docId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return new(false, "Không tìm thấy phiếu nhập kho.", "ErridnInventory.InvF_InventoryIn_Cancel");
        if (doc.Status != DocStatus.Draft)
            return new(false, $"Không thể hủy phiếu đang ở trạng thái {doc.SkycicStatus}.", "ErridnInventory.InvF_InventoryIn_Cancel");
        doc.CancelledBy = actor;
        await wms.CancelDocAsync(docId);
        return new(true, $"Đã hủy phiếu nhập {doc.Code}.");
    }

    // Công thức chuẩn nguồn Views/InvF_InventoryIn/Template_Scripts.cshtml:1032-1034:
    // ValInvIn = UPIn * Qty; ValVAT = UPIn * Qty * (VAT / 100); ValInAfterDesc = ValInvIn + ValVAT.
    // Cho phép UPIn = 0 tường minh (Biz/Form.cs:171140) — không ghi đè 0 bằng CostPrice.
    private static StockDocLine BuildInvInLine(StockDocLine raw, Product? prod, string? whCode, string actor, DateTime now)
    {
        var unitPrice = raw.UnitPrice;
        var valBefore = raw.Quantity * unitPrice;
        var valDesc = raw.Quantity * raw.UnitPriceDesc;
        var valVat = Math.Round(valBefore * (raw.VatRate / 100m), 2);
        var valAfterVat = valBefore + valVat;
        return new StockDocLine
        {
            ProductId = raw.ProductId,
            Quantity = raw.Quantity,
            UnitPrice = unitPrice,
            UnitPriceDesc = raw.UnitPriceDesc,
            VatRate = raw.VatRate,
            ValBeforeVat = valBefore,
            ValDesc = valDesc,
            ValVat = valVat,
            ValAfterDesc = valAfterVat,
            ValAfterVat = valAfterVat,
            QtyReturn = raw.QtyReturn,
            ActualLocation = string.IsNullOrWhiteSpace(raw.ActualLocation) ? whCode : raw.ActualLocation.Trim(),
            UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? (prod?.Uom ?? "cái") : raw.UnitCode.Trim(),
            ProductCodeRoot = string.IsNullOrWhiteSpace(raw.ProductCodeRoot) ? prod?.Code : raw.ProductCodeRoot,
            StatusDtl = "PENDING",
            Remark = raw.Remark?.Trim(),
            LotNo = raw.LotNo?.Trim(),
            FlagLot = raw.FlagLot || !string.IsNullOrWhiteSpace(raw.LotNo),
            FlagSerial = raw.FlagSerial || !string.IsNullOrWhiteSpace(raw.SerialNo),
            SerialNo = raw.SerialNo?.Trim(),
            LogLuAt = now,
            LogLuBy = actor,
            CodeGuid = string.IsNullOrWhiteSpace(raw.CodeGuid) ? Guid.NewGuid().ToString("D") : raw.CodeGuid
        };
    }

    private static void RecalcInvInTotals(StockDoc doc)
    {
        doc.TotalValBeforeVat = doc.Lines.Sum(l => l.ValBeforeVat);
        doc.TotalValDesc = doc.Lines.Sum(l => l.ValDesc);
        doc.TotalValVat = doc.Lines.Sum(l => l.ValVat);
        doc.TotalValAfterDesc = doc.Lines.Sum(l => l.ValAfterDesc);
        doc.TotalValAfterVat = doc.TotalValAfterDesc;
    }

    // ═══════════════════════════════════════════════════════════
    // 2. XUẤT KHO — InvF_InventoryOut & InvF_InventoryOutDtl
    // ═══════════════════════════════════════════════════════════

    public async Task<List<StockDoc>> ListInvOutAsync(string? q, DocStatus? status, int? warehouseId)
    {
        var query = db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.Out);
        if (status.HasValue) query = query.Where(d => d.Status == status.Value);
        if (warehouseId.HasValue) query = query.Where(d => d.FromWarehouseId == warehouseId.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(d =>
                EF.Functions.Like(d.Code, pat)
                || (d.PartnerName != null && EF.Functions.Like(d.PartnerName, pat))
                || (d.CustomerCode != null && EF.Functions.Like(d.CustomerCode, pat))
                || (d.RefNo != null && EF.Functions.Like(d.RefNo, pat))
                || (d.InvoiceNo != null && EF.Functions.Like(d.InvoiceNo, pat))
                || (d.InvCfCode01 != null && EF.Functions.Like(d.InvCfCode01, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(d => d.CreatedAt).ToListAsync();
    }

    public Task<StockDoc?> GetInvOutAsync(int id) =>
        db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == id && d.Type == DocType.Out);

    public async Task<StockDoc> SaveInvOutAsync(StockDoc input, List<StockDocLine>? lines, string actor)
    {
        var now = DateTime.Now;
        StockDoc doc;
        var isNew = input.Id <= 0;
        if (!isNew)
        {
            doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == input.Id && d.Type == DocType.Out)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo", "Không tìm thấy phiếu xuất kho.");
            // Guard Biz/Form.cs:54544-54557: chỉ sửa phiếu khi PENDING
            if (doc.Status != DocStatus.Draft)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus",
                    $"Phiếu xuất {doc.Code} đang ở trạng thái {doc.SkycicStatus}, chỉ cho sửa khi PENDING.");
        }
        else
        {
            var nextNum = await db.Docs.CountAsync() + 1;
            var code = string.IsNullOrWhiteSpace(input.Code) ? $"PX{now:yyMMdd}-{nextNum:D3}" : input.Code.Trim();
            var codeUpper = code.ToUpper();
            if (await db.Docs.AnyAsync(d => d.Code.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo",
                    $"Số phiếu xuất '{code}' đã tồn tại.");
            doc = new StockDoc
            {
                Type = DocType.Out,
                Code = code,
                Status = DocStatus.Draft,
                CreatedAt = now,
                CreatedBy = actor,
                Date = input.Date == default ? now : input.Date,
                CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid
            };
        }

        // Guard Biz/Form.cs:54598 — Mst_InvOutType_CheckDB
        if (string.IsNullOrWhiteSpace(input.InvType))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues", "Chưa chọn Loại xuất kho (InvOutType).");

        // Guard Biz/Form.cs:54611 — Mst_Inventory_CheckDB
        if (!input.FromWarehouseId.HasValue || input.FromWarehouseId.Value <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues", "Chưa chọn Kho xuất (InvCodeOut).");
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.FromWarehouseId.Value)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues", "Kho xuất không tồn tại.");

        // Guard Biz/Form.cs:54622-54633 — InvF_InventoryOut_SaveX_InvalidCustomerCode
        if (string.IsNullOrWhiteSpace(input.CustomerCode))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidCustomerCode", "Chưa chọn Mã khách hàng (CustomerCode).");

        // Guard Biz/Form.cs:54692-54747 — RefNo => bắt buộc RefNoSys & RefType hợp lệ
        if (!string.IsNullOrWhiteSpace(input.RefNo))
        {
            if (string.IsNullOrWhiteSpace(input.RefNoSys))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys",
                    "Khi có Số tham chiếu (RefNo) bắt buộc phải có RefNoSys.");
            if (string.IsNullOrWhiteSpace(input.RefType))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefType",
                    "Khi có Số tham chiếu (RefNo) bắt buộc phải chọn RefType.");
        }
        if (!string.IsNullOrWhiteSpace(input.RefType) && !ValidInvOutRefTypes.Contains(input.RefType.Trim()))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefType",
                $"RefType '{input.RefType}' không hợp lệ (cho phép: ORDERDL, ORDERSO, ORDERSR, RO, INVOUT, ADJUST, SHIPORDER, ROPARTOS).");

        doc.FromWarehouseId = wh.Id;
        doc.InvType = input.InvType.Trim();
        doc.InvAudNo = input.InvAudNo?.Trim();
        doc.CustomerCode = input.CustomerCode.Trim();
        doc.PartnerName = string.IsNullOrWhiteSpace(input.PartnerName) ? input.CustomerCode.Trim() : input.PartnerName.Trim();
        doc.CustomerAddress = input.CustomerAddress?.Trim();
        doc.OrderNoSys = input.OrderNoSys?.Trim();
        doc.OrderNo = input.OrderNo?.Trim();
        doc.OrderType = input.OrderType?.Trim();
        doc.RefNoSys = input.RefNoSys?.Trim();
        doc.RefNo = input.RefNo?.Trim();
        doc.RefType = input.RefType?.Trim();
        doc.UserDeliver = input.UserDeliver?.Trim();
        doc.InvoiceNo = input.InvoiceNo?.Trim();
        doc.InvoiceDate = input.InvoiceDate;
        doc.InvoiceSign = input.InvoiceSign?.Trim();
        doc.ProfileStatus = input.ProfileStatus?.Trim();
        doc.BusinessGroupCode = input.BusinessGroupCode?.Trim();
        doc.FlagSynced = input.FlagSynced;
        doc.FlagCallInBrand = input.FlagCallInBrand;
        doc.FlagNotify = input.FlagNotify;
        doc.InvOutNoRoot = input.InvOutNoRoot?.Trim();
        doc.ShippingCustomerCode = input.ShippingCustomerCode?.Trim();
        doc.ShippingAreaCode = input.ShippingAreaCode?.Trim();
        doc.AreaCode = input.AreaCode?.Trim();
        doc.InvCfCode01 = input.InvCfCode01?.Trim();
        doc.InvCfCode02 = input.InvCfCode02?.Trim();
        doc.InvCfCode03 = input.InvCfCode03?.Trim();
        doc.Note = input.Note?.Trim();
        doc.UpdatedAt = now;
        doc.UpdatedBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;

        if (lines != null)
        {
            var prods = await db.Products.ToDictionaryAsync(p => p.Id);
            var stockMap = await StockMapByWarehouseAsync(wh.Id);
            if (doc.Id > 0 && doc.Lines.Count > 0)
            {
                db.DocLines.RemoveRange(doc.Lines);
                doc.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                if (raw.ProductId <= 0 || !prods.TryGetValue(raw.ProductId, out var p))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid",
                        $"Hàng hóa ProductId={raw.ProductId} không hợp lệ.");
                // Guard Biz/Form.cs:54652-54777: số lượng > 0, đơn giá / giảm giá / VAT >= 0
                if (raw.Quantity <= 0 || raw.UnitPrice < 0 || raw.UnitPriceDesc < 0 || raw.VatRate < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues",
                        $"Dòng hàng {p.Code} có giá trị âm hoặc số lượng <= 0.");
                stockMap.TryGetValue(raw.ProductId, out var qtyInv);
                doc.Lines.Add(BuildInvOutLine(raw, p, qtyInv, wh.Code, actor, now));
            }
        }

        RecalcInvOutTotals(doc);
        if (isNew) db.Docs.Add(doc);
        await db.SaveChangesAsync();
        return doc;
    }

    public async Task<BizOpResult> AddInvOutLineAsync(int docId, StockDocLine line, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.FromWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo");
        if (doc.Status != DocStatus.Draft) return new(false, "Chỉ thêm dòng khi phiếu đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus");
        if (line.ProductId <= 0 || line.Quantity <= 0 || line.UnitPrice < 0 || line.UnitPriceDesc < 0 || line.VatRate < 0)
            return new(false, "Số lượng phải > 0, đơn giá / giảm giá / VAT không được âm.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == line.ProductId);
        if (prod == null) return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid");

        var stockMap = doc.FromWarehouseId.HasValue
            ? await StockMapByWarehouseAsync(doc.FromWarehouseId.Value)
            : new Dictionary<int, int>();
        stockMap.TryGetValue(line.ProductId, out var qtyInv);

        var built = BuildInvOutLine(line, prod, qtyInv, doc.FromWarehouse?.Code, actor, DateTime.Now);
        doc.Lines.Add(built);
        RecalcInvOutTotals(doc);
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã thêm {prod.Code} (SL {built.Quantity}, tồn hiện tại {qtyInv}).");
    }

    public async Task<BizOpResult> UpdateInvOutLineAsync(int docId, int lineId, StockDocLine line, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).Include(d => d.FromWarehouse)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo");
        if (doc.Status != DocStatus.Draft) return new(false, "Chỉ sửa dòng khi phiếu đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound");
        if (line.Quantity <= 0 || line.UnitPrice < 0 || line.UnitPriceDesc < 0 || line.VatRate < 0 || line.UpInv < 0)
            return new(false, "Số lượng phải > 0, đơn giá / giảm giá / VAT không được âm.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues");

        var now = DateTime.Now;
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == target.ProductId);
        var stockMap = doc.FromWarehouseId.HasValue
            ? await StockMapByWarehouseAsync(doc.FromWarehouseId.Value)
            : new Dictionary<int, int>();
        stockMap.TryGetValue(target.ProductId, out var qtyInv);
        var built = BuildInvOutLine(new StockDocLine
        {
            ProductId = target.ProductId, Quantity = line.Quantity, UnitPrice = line.UnitPrice, UnitPriceDesc = line.UnitPriceDesc,
            UpInv = line.UpInv, VatRate = line.VatRate, ActualLocation = line.ActualLocation ?? target.ActualLocation,
            UnitCode = line.UnitCode ?? target.UnitCode, LotNo = line.LotNo, SerialNo = line.SerialNo,
            FlagLot = line.FlagLot, FlagSerial = line.FlagSerial, Remark = line.Remark, CodeGuid = target.CodeGuid
        }, prod, qtyInv, doc.FromWarehouse?.Code, actor, now);
        target.Quantity = built.Quantity; target.UnitPrice = built.UnitPrice; target.UnitPriceDesc = built.UnitPriceDesc;
        target.UpInv = built.UpInv; target.QtyInv = built.QtyInv; target.VatRate = built.VatRate;
        target.ValBeforeVat = built.ValBeforeVat; target.ValDesc = built.ValDesc; target.ValAfterDesc = built.ValAfterDesc;
        target.ValVat = built.ValVat; target.ValAfterVat = built.ValAfterVat;
        target.ActualLocation = built.ActualLocation; target.UnitCode = built.UnitCode;
        target.LotNo = built.LotNo; target.SerialNo = built.SerialNo; target.FlagLot = built.FlagLot; target.FlagSerial = built.FlagSerial;
        target.Remark = built.Remark; target.LogLuAt = now; target.LogLuBy = actor;
        RecalcInvOutTotals(doc);
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã cập nhật dòng hàng xuất kho.");
    }

    public async Task<BizOpResult> DeleteInvOutLineAsync(int docId, int lineId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidIF_InvOutNo");
        if (doc.Status != DocStatus.Draft) return new(false, "Chỉ xóa dòng khi phiếu đang Nháp (PENDING).", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound");
        db.DocLines.Remove(target);
        doc.Lines.Remove(target);
        RecalcInvOutTotals(doc);
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã xóa dòng hàng hóa.");
    }

    // Guard Biz/Form.cs:68545-68790 (InvF_InventoryOut_UpdInvoiceInforX):
    // Chỉ cho phép cập nhật thông tin hóa đơn xuất khi phiếu ở trạng thái APPROVE (Posted).
    public async Task<BizOpResult> UpdateInvOutInvoiceAsync(int docId, string? invoiceNo, DateTime? invoiceDate, string? invoiceSign, string? businessGroupCode, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_UpdInvoiceInfor");
        if (doc.Status != DocStatus.Posted)
            return new(false, $"Chỉ lưu thông tin HĐ xuất khi phiếu đã duyệt (APPROVE). Hiện tại: {doc.SkycicStatus}.", "ErridnInventory.InvF_InventoryOut_UpdInvoiceInfor");
        doc.InvoiceNo = invoiceNo?.Trim();
        doc.InvoiceDate = invoiceDate;
        doc.InvoiceSign = invoiceSign?.Trim();
        if (businessGroupCode != null) doc.BusinessGroupCode = businessGroupCode.Trim();
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        doc.LogLuAt = DateTime.Now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã lưu thông tin hóa đơn xuất (InvF_InventoryOut_UpdInvoiceInfor).");
    }

    public async Task<BizOpResult> ApproveInvOutAsync(int docId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_Appr");
        if (doc.Status != DocStatus.Draft) return new(false, $"Phiếu đang ở trạng thái {doc.SkycicStatus}, không thể duyệt.", "ErridnInventory.InvF_InventoryOut_Appr");
        if (doc.Lines.Count == 0) return new(false, "Phiếu chưa có dòng hàng hóa xuất kho.", "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound");
        // Một transaction duy nhất cho StockDoc (PostDoc) + sổ lô + giải phóng giữ chỗ → không split-brain
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;
        doc.ApprovedBy = actor;
        var (ok, msg) = await wms.PostDocAsync(docId);
        if (!ok) return new(false, msg, "ErridnInventory.InvF_InventoryOut_Appr");

        // Tự động trừ tồn theo lô FEFO (hoặc đúng lô chỉ định) và giải phóng StockReservation nếu có
        if (doc.FromWarehouseId is { } whId)
        {
            // Nếu phiếu có RefNo trùng StockReservation đang giữ -> nhả giữ chỗ trước rồi mới trừ lô, để hàng giữ cho chính đơn này được xuất đúng
            if (!string.IsNullOrWhiteSpace(doc.RefNo))
            {
                var refNo = doc.RefNo.Trim();
                var resList = await db.WmsStockReservations
                    .Where(r => r.WarehouseId == whId && r.RefNo == refNo && r.Status == "RESERVED")
                    .ToListAsync();
                foreach (var r in resList)
                {
                    if (!string.IsNullOrWhiteSpace(r.ProductLotNo) && r.ProductLotNo != "GENERAL")
                    {
                        var rLot = await db.InvBalanceLots.FirstOrDefaultAsync(l => l.WarehouseId == whId && l.ProductId == r.ProductId && l.ProductLotNo == r.ProductLotNo);
                        if (rLot != null)
                        {
                            rLot.QtyBlockOk = Math.Max(0m, rLot.QtyBlockOk - r.QtyReserved);
                            rLot.QtyAvailOk = Math.Max(0m, rLot.QtyTotalOk - rLot.QtyBlockOk);
                        }
                    }
                    r.QtyPicked = r.QtyReserved;
                    r.Status = "PICKED";
                    r.ReleasedAt = DateTime.UtcNow;
                    r.ReleasedBy = actor;
                }
            }
            await db.SaveChangesAsync();

            var today = DateTime.UtcNow.Date;
            foreach (var line in doc.Lines)
            {
                var rem = (decimal)line.Quantity;
                // Tồn khả dụng = QtyTotalOk - QtyBlockOk (phần đã giữ chỗ không được trừ lần nữa)
                var lotsQ = db.InvBalanceLots
                    .Where(l => l.WarehouseId == whId && l.ProductId == line.ProductId && l.QtyTotalOk - l.QtyBlockOk > 0);
                List<InvBalanceLot> orderedLots;
                if (!string.IsNullOrWhiteSpace(line.LotNo))
                {
                    var lotNo = line.LotNo.Trim();
                    var exact = await lotsQ.Where(l => l.ProductLotNo == lotNo).ToListAsync();
                    var expiredExact = exact.FirstOrDefault(l => l.ExpiredDate != null && l.ExpiredDate.Value.Date < today);
                    if (expiredExact != null)
                        return new(false, $"Lô {expiredExact.ProductLotNo} đã hết hạn sử dụng ({expiredExact.ExpiredDate:dd/MM/yyyy}), không được phép xuất kho.", "ErridnInventory.InvF_InventoryOut_Appr_LotExpired");
                    var others = await lotsQ.Where(l => l.ProductLotNo != lotNo).OrderBy(l => l.ExpiredDate == null).ThenBy(l => l.ExpiredDate).ToListAsync();
                    orderedLots = exact.Concat(others).ToList();
                }
                else
                {
                    orderedLots = await lotsQ.OrderBy(l => l.ExpiredDate == null).ThenBy(l => l.ExpiredDate).ThenBy(l => l.ProductionDate).ThenBy(l => l.Id).ToListAsync();
                }

                // Chặn tuyệt đối lô đã hết hạn (ExpiredDate < hôm nay)
                var expiredLots = orderedLots.Where(l => l.ExpiredDate != null && l.ExpiredDate.Value.Date < today).ToList();
                orderedLots = orderedLots.Except(expiredLots).ToList();

                foreach (var lot in orderedLots)
                {
                    if (rem <= 0) break;
                    var take = Math.Min(rem, Math.Max(0m, lot.QtyTotalOk - lot.QtyBlockOk));
                    if (take <= 0) continue;
                    lot.QtyTotalOk = Math.Max(0m, lot.QtyTotalOk - take);
                    lot.QtyAvailOk = Math.Max(0m, lot.QtyTotalOk - lot.QtyBlockOk);
                    lot.UpdatedAt = DateTime.UtcNow;
                    lot.LogLuBy = actor;
                    if (string.IsNullOrWhiteSpace(line.LotNo)) line.LotNo = lot.ProductLotNo;
                    rem -= take;
                }

                if (rem > 0 && expiredLots.Count > 0)
                {
                    var names = string.Join(", ", expiredLots.Select(l => $"{l.ProductLotNo} (HSD {l.ExpiredDate:dd/MM/yyyy})"));
                    return new(false, $"Không đủ tồn lô còn hạn để xuất {line.Quantity}; các lô đã hết hạn sử dụng bị chặn xuất: {names}.", "ErridnInventory.InvF_InventoryOut_Appr_LotExpired");
                }
            }

            await db.SaveChangesAsync();
        }
        if (tx != null) await tx.CommitAsync();
        return new(true, msg);
    }

    public async Task<BizOpResult> CancelInvOutAsync(int docId, string actor)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_Cancel");
        if (doc.Status != DocStatus.Draft)
            return new(false, $"Không thể hủy phiếu xuất đang ở trạng thái {doc.SkycicStatus}.", "ErridnInventory.InvF_InventoryOut_Cancel");
        doc.CancelledBy = actor;
        await wms.CancelDocAsync(docId);
        return new(true, $"Đã hủy phiếu xuất {doc.Code}.");
    }

    // Công thức chuẩn nguồn inventoryout.js:604-654 & InvF_InventoryOutCover.cs:18-52:
    // ValOut = Qty * UPOut; ValOutDesc = Qty * UPOutDesc; ValOutAfterDesc = ValOut - ValOutDesc;
    // ValVAT = ValOutAfterDesc * (VAT / 100); ValOutAfterVAT = ValOutAfterDesc + ValVAT.
    // Cho phép UPOut = 0 tường minh (Biz/Form.cs:55631) — không ghi đè 0 bằng SalePrice.
    private static StockDocLine BuildInvOutLine(StockDocLine raw, Product? prod, int qtyInv, string? whCode, string actor, DateTime now)
    {
        var upOut = raw.UnitPrice;
        var upInv = raw.UpInv;
        var upDesc = raw.UnitPriceDesc >= 0 ? raw.UnitPriceDesc : 0m;
        var valOut = raw.Quantity * upOut;
        var valDesc = raw.Quantity * upDesc;
        var valAfterDesc = Math.Max(0m, valOut - valDesc);
        var valVat = Math.Round(valAfterDesc * (raw.VatRate / 100m), 2);
        var valAfterVat = valAfterDesc + valVat;
        return new StockDocLine
        {
            ProductId = raw.ProductId,
            Quantity = raw.Quantity,
            UnitPrice = upOut,
            UnitPriceDesc = upDesc,
            UpInv = upInv,
            QtyInv = raw.QtyInv > 0 ? raw.QtyInv : qtyInv,
            VatRate = raw.VatRate,
            ValBeforeVat = valOut,
            ValDesc = valDesc,
            ValAfterDesc = valAfterDesc,
            ValVat = valVat,
            ValAfterVat = valAfterVat,
            ActualLocation = string.IsNullOrWhiteSpace(raw.ActualLocation) ? whCode : raw.ActualLocation.Trim(),
            UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? (prod?.Uom ?? "cái") : raw.UnitCode.Trim(),
            ProductCodeRoot = string.IsNullOrWhiteSpace(raw.ProductCodeRoot) ? prod?.Code : raw.ProductCodeRoot,
            StatusDtl = "PENDING",
            Remark = raw.Remark?.Trim(),
            LotNo = raw.LotNo?.Trim(),
            FlagLot = raw.FlagLot || !string.IsNullOrWhiteSpace(raw.LotNo),
            FlagSerial = raw.FlagSerial || !string.IsNullOrWhiteSpace(raw.SerialNo),
            SerialNo = raw.SerialNo?.Trim(),
            LogLuAt = now,
            LogLuBy = actor,
            CodeGuid = string.IsNullOrWhiteSpace(raw.CodeGuid) ? Guid.NewGuid().ToString("D") : raw.CodeGuid
        };
    }

    private static void RecalcInvOutTotals(StockDoc doc)
    {
        doc.TotalValBeforeVat = doc.Lines.Sum(l => l.ValBeforeVat);
        doc.TotalValDesc = doc.Lines.Sum(l => l.ValDesc);
        doc.TotalValAfterDesc = doc.Lines.Sum(l => l.ValAfterDesc);
        doc.TotalValVat = doc.Lines.Sum(l => l.ValVat);
        doc.TotalValAfterVat = doc.Lines.Sum(l => l.ValAfterVat);
    }

    // ═══════════════════════════════════════════════════════════
    // 3. XUẤT TRẢ NCC — InvF_InventoryReturnSup & Dtl
    // ═══════════════════════════════════════════════════════════

    public async Task<List<InvReturnSup>> ListReturnSupAsync(string? q, InvFormStatus? status, int? warehouseId)
    {
        var query = db.InvReturnSups
            .Include(r => r.Warehouse)
            .Include(r => r.Lines)
            .AsQueryable();
        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        if (warehouseId.HasValue) query = query.Where(r => r.WarehouseId == warehouseId.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(r =>
                EF.Functions.Like(r.Code, pat)
                || (r.CustomerName != null && EF.Functions.Like(r.CustomerName, pat))
                || (r.CustomerCode != null && EF.Functions.Like(r.CustomerCode, pat))
                || (r.InvInNo != null && EF.Functions.Like(r.InvInNo, pat))
                || (r.OrderNo != null && EF.Functions.Like(r.OrderNo, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public Task<InvReturnSup?> GetReturnSupAsync(int id) =>
        db.InvReturnSups
            .Include(r => r.Warehouse)
            .Include(r => r.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<InvReturnSup> SaveReturnSupAsync(InvReturnSup input, List<InvReturnSupLine>? lines, string actor)
    {
        var now = DateTime.Now;
        InvReturnSup doc;
        var isNew = input.Id <= 0;
        if (!isNew)
        {
            doc = await db.InvReturnSups.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == input.Id)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo", "Không tìm thấy phiếu xuất trả NCC.");
            // Guard Biz/Form.cs:126006-126018: chỉ sửa phiếu khi PENDING
            if (doc.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidStatus",
                    $"Phiếu trả NCC {doc.Code} đang ở trạng thái {doc.Status.ToString().ToUpperInvariant()}, chỉ sửa khi PENDING.");
        }
        else
        {
            var nextNum = await db.InvReturnSups.CountAsync() + 1;
            var code = string.IsNullOrWhiteSpace(input.Code) ? $"RT{now:yyMMdd}-{nextNum:D3}" : input.Code.Trim();
            var codeUpper = code.ToUpper();
            if (await db.InvReturnSups.AnyAsync(r => r.Code.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo",
                    $"Số phiếu trả NCC '{code}' đã tồn tại.");
            doc = new InvReturnSup
            {
                Code = code,
                Status = InvFormStatus.Pending,
                CreatedAt = now,
                CreatedBy = actor
            };
        }

        // Guard Biz/Form.cs:126049 — Mst_Inventory_CheckDB
        if (input.WarehouseId <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidValues", "Chưa chọn Kho xuất trả (InvCodeOut).");
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.WarehouseId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidValues", "Kho xuất trả không tồn tại.");

        // Guard Biz/Form.cs:126059-126070 — InvF_InventoryReturnSup_SaveX_InvalidCustomerCode
        if (string.IsNullOrWhiteSpace(input.CustomerCode))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidCustomerCode", "Chưa chọn Mã nhà cung cấp (CustomerCode).");

        // Guard Biz/Form.cs:126087-126098 — IF_InvInNo phải tồn tại (exact match) và ở trạng thái APPROVE
        if (!string.IsNullOrWhiteSpace(input.InvInNo))
        {
            var invInCode = input.InvInNo.Trim();
            var invInUpper = invInCode.ToUpper();
            var invIn = await db.Docs.FirstOrDefaultAsync(d => d.Type == DocType.In && d.Code.ToUpper() == invInUpper);
            if (invIn == null || invIn.Status != DocStatus.Posted)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidValues",
                    $"Phiếu nhập gốc '{invInCode}' không tồn tại hoặc chưa ở trạng thái APPROVE.");
        }

        // Guard Biz/Form.cs:126116-126125 — TotalValReturnSupDesc >= 0
        if (input.TotalValReturnSupDesc < 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidValues",
                "Tiền giảm giá (TotalValReturnSupDesc) không được âm.");

        doc.WarehouseId = wh.Id;
        doc.CustomerCode = input.CustomerCode.Trim();
        doc.CustomerName = string.IsNullOrWhiteSpace(input.CustomerName) ? input.CustomerCode.Trim() : input.CustomerName.Trim();
        doc.OrderNo = input.OrderNo?.Trim();
        doc.OrderType = input.OrderType?.Trim();
        doc.InvInNo = input.InvInNo?.Trim();
        doc.TotalValReturnSupDesc = input.TotalValReturnSupDesc;
        doc.Remark = input.Remark?.Trim();
        doc.LogLuAt = now;
        doc.LogLuBy = actor;

        if (lines != null)
        {
            var prods = await db.Products.ToDictionaryAsync(p => p.Id);
            var stockMap = await StockMapByWarehouseAsync(wh.Id);
            if (doc.Id > 0 && doc.Lines.Count > 0)
            {
                db.InvReturnSupLines.RemoveRange(doc.Lines);
                doc.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                if (raw.ProductId <= 0 || !prods.TryGetValue(raw.ProductId, out var p))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InventoryReturnSupDtlTblInvalid",
                        $"Hàng hóa ProductId={raw.ProductId} không hợp lệ.");
                // Guard Biz/Form.cs:126550-126576: Qty <= 0 (và phải nguyên dương đồng bộ sổ tồn) hoặc UPIN / UPReturnSup / UPInv < 0
                if (raw.Qty <= 0 || raw.Qty != Math.Truncate(raw.Qty) || raw.UpIn < 0 || raw.UpReturnSup < 0 || raw.UpInv < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues",
                        $"Dòng hàng {p.Code} có số lượng không phải số nguyên dương hoặc đơn giá âm.");
                stockMap.TryGetValue(raw.ProductId, out var qtyOk);
                doc.Lines.Add(BuildReturnSupLine(raw, p, qtyOk, wh.Code, actor, now));
            }
            // Guard Biz/Form.cs:117813-117940: CheckQtyReturnOverQtyIn khi liên kết IF_InvInNo
            await CheckQtyReturnOverQtyInAsync(doc.InvInNo, doc.Lines);
        }

        RecalcReturnSupTotals(doc);
        if (isNew) db.InvReturnSups.Add(doc);
        await db.SaveChangesAsync();
        return doc;
    }

    public async Task<BizOpResult> AddReturnSupLineAsync(int returnSupId, InvReturnSupLine line, string actor)
    {
        var doc = await db.InvReturnSups.Include(r => r.Lines).Include(r => r.Warehouse)
            .FirstOrDefaultAsync(r => r.Id == returnSupId);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Chỉ thêm dòng khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidStatus");
        if (line.ProductId <= 0 || line.Qty <= 0 || line.Qty != Math.Truncate(line.Qty) || line.UpIn < 0 || line.UpReturnSup < 0 || line.UpInv < 0)
            return new(false, "Số lượng trả phải là số nguyên dương, giá vốn/nhập/trả không được âm.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == line.ProductId);
        if (prod == null) return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InventoryReturnSupDtlTblInvalid");

        var stockMap = await StockMapByWarehouseAsync(doc.WarehouseId);
        stockMap.TryGetValue(line.ProductId, out var qtyOk);

        var built = BuildReturnSupLine(line, prod, qtyOk, doc.Warehouse?.Code, actor, DateTime.Now);
        try { await CheckQtyReturnOverQtyInAsync(doc.InvInNo, doc.Lines.Concat([built])); }
        catch (SkycicBizException ex) { return new(false, ex.Message, ex.ErrCode); }

        doc.Lines.Add(built);
        RecalcReturnSupTotals(doc);
        doc.LogLuAt = DateTime.Now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã thêm {prod.Code} (SL trả {built.Qty}, tồn hiện tại {qtyOk}).");
    }

    public async Task<BizOpResult> UpdateReturnSupLineAsync(int returnSupId, int lineId, InvReturnSupLine line, string actor)
    {
        var doc = await db.InvReturnSups.Include(r => r.Lines).Include(r => r.Warehouse)
            .FirstOrDefaultAsync(r => r.Id == returnSupId);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Chỉ sửa dòng khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InventoryReturnSupDtlTblNotFound");
        if (line.Qty <= 0 || line.Qty != Math.Truncate(line.Qty) || line.UpIn < 0 || line.UpReturnSup < 0 || line.UpInv < 0)
            return new(false, "Số lượng trả phải là số nguyên dương, đơn giá không được âm.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues");

        var now = DateTime.Now;
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == target.ProductId);
        var stockMap = await StockMapByWarehouseAsync(doc.WarehouseId);
        stockMap.TryGetValue(target.ProductId, out var qtyOk);
        var candidate = BuildReturnSupLine(new InvReturnSupLine
        {
            ProductId = target.ProductId, Qty = line.Qty, UpInv = line.UpInv, UpIn = line.UpIn, UpReturnSup = line.UpReturnSup,
            ActualLocation = line.ActualLocation ?? target.ActualLocation, UnitCode = line.UnitCode ?? target.UnitCode,
            LotNo = line.LotNo, SerialNo = line.SerialNo, FlagLot = line.FlagLot, FlagSerial = line.FlagSerial, Remark = line.Remark
        }, prod, qtyOk, doc.Warehouse?.Code, actor, now);
        try { await CheckQtyReturnOverQtyInAsync(doc.InvInNo, doc.Lines.Where(l => l.Id != lineId).Concat([candidate])); }
        catch (SkycicBizException ex) { return new(false, ex.Message, ex.ErrCode); }

        target.Qty = candidate.Qty; target.QtyTotalOk = candidate.QtyTotalOk;
        target.UpInv = candidate.UpInv; target.UpIn = candidate.UpIn; target.UpReturnSup = candidate.UpReturnSup;
        target.ValReturnSup = candidate.ValReturnSup; target.ActualLocation = candidate.ActualLocation; target.UnitCode = candidate.UnitCode;
        target.LotNo = candidate.LotNo; target.SerialNo = candidate.SerialNo; target.FlagLot = candidate.FlagLot; target.FlagSerial = candidate.FlagSerial;
        target.Remark = candidate.Remark; target.LogLuAt = now; target.LogLuBy = actor;
        RecalcReturnSupTotals(doc);
        doc.LogLuAt = now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã cập nhật dòng hàng trả NCC.");
    }

    public async Task<BizOpResult> DeleteReturnSupLineAsync(int returnSupId, int lineId, string actor)
    {
        var doc = await db.InvReturnSups.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == returnSupId);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Chỉ xóa dòng khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InventoryReturnSupDtlTblNotFound");
        db.InvReturnSupLines.Remove(target);
        doc.Lines.Remove(target);
        RecalcReturnSupTotals(doc);
        doc.LogLuAt = DateTime.Now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã xóa dòng hàng hóa.");
    }

    public async Task<BizOpResult> ApproveReturnSupAsync(int id, string actor)
    {
        var doc = await db.InvReturnSups.Include(r => r.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_Appr");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Phiếu không ở trạng thái PENDING.", "ErridnInventory.InvF_InventoryReturnSup_Appr");
        if (doc.Lines.Count == 0) return new(false, "Phiếu chưa có dòng hàng hóa trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InventoryReturnSupDtlTblNotFound");

        // Guard Biz/Form.cs:117813-117940 — kiểm tổng trả <= SL nhập còn lại trên phiếu nhập gốc IF_InvInNo
        try { await CheckQtyReturnOverQtyInAsync(doc.InvInNo, doc.Lines); }
        catch (SkycicBizException ex) { return new(false, ex.Message, ex.ErrCode); }

        // Kiểm tồn kho gom nhóm theo ProductId tránh lọt xuất âm tồn khi có >=2 dòng trùng SP
        var stockMap = await StockMapByWarehouseAsync(doc.WarehouseId);
        foreach (var grp in doc.Lines.GroupBy(l => l.ProductId))
        {
            if (grp.Any(l => l.Qty <= 0 || l.Qty != Math.Truncate(l.Qty)))
                return new(false, "Số lượng trả NCC phải là số nguyên dương.", "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues");
            stockMap.TryGetValue(grp.Key, out var have);
            var totalReq = grp.Sum(l => (int)l.Qty);
            if (totalReq > have)
            {
                var pName = grp.First().Product?.Name ?? grp.Key.ToString();
                return new(false, $"Không đủ tồn để trả NCC: {pName} cần {totalReq}, còn {have}.",
                    "ErridnInventory.InvF_InventoryReturnSup_Appr");
            }
        }

        // Sinh phiếu xuất kho StockDoc (Out) liên kết để giảm tồn thật trong BalancesAsync
        var outDoc = new StockDoc
        {
            Type = DocType.Out,
            FromWarehouseId = doc.WarehouseId,
            InvType = "RETURNSUP",
            RefType = "RETURNSUP",
            RefNo = doc.Code,
            CustomerCode = doc.CustomerCode,
            PartnerName = doc.CustomerName,
            Note = $"Xuất trả NCC từ phiếu {doc.Code}" + (string.IsNullOrWhiteSpace(doc.InvInNo) ? "" : $" (PN gốc: {doc.InvInNo})"),
            CreatedBy = actor,
            ApprovedBy = actor,
            Date = DateTime.Now
        };
        var outLines = doc.Lines.Select(l => (l.ProductId, (int)l.Qty, l.UpReturnSup, l.LotNo)).ToList();
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;
        var outId = await wms.CreateDocAsync(outDoc, outLines);
        var (posted, postMsg) = await wms.PostDocAsync(outId);
        if (!posted) return new(false, $"Không ghi sổ được xuất trả NCC: {postMsg}", "ErridnInventory.InvF_InventoryReturnSup_Appr");

        var postedDoc = await db.Docs.FirstOrDefaultAsync(d => d.Id == outId);
        var now = DateTime.Now;
        doc.Status = InvFormStatus.Approve;
        doc.ApprovedAt = now;
        doc.ApprovedBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;
        doc.PostedDocCode = postedDoc?.Code;
        foreach (var l in doc.Lines)
        {
            l.StatusDtl = "APPROVE";
            l.LogLuAt = now;
            l.LogLuBy = actor;
        }

        // Side-effect 1:1: cập nhật QtyReturn trên phiếu nhập gốc (exact match) nếu có liên kết IF_InvInNo
        if (!string.IsNullOrWhiteSpace(doc.InvInNo))
        {
            var invInUpper = doc.InvInNo.Trim().ToUpper();
            var invIn = await db.Docs.Include(d => d.Lines)
                .FirstOrDefaultAsync(d => d.Type == DocType.In && d.Code.ToUpper() == invInUpper);
            if (invIn != null)
            {
                foreach (var grp in doc.Lines.GroupBy(l => l.ProductId))
                {
                    var rem = grp.Sum(l => l.Qty);
                    foreach (var il in invIn.Lines.Where(x => x.ProductId == grp.Key))
                    {
                        var avail = Math.Max(0m, il.Quantity - il.QtyReturn);
                        var take = Math.Min(avail, rem);
                        il.QtyReturn += take;
                        rem -= take;
                        if (rem <= 0) break;
                    }
                }
            }
        }

        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return new(true, $"Đã duyệt phiếu trả NCC {doc.Code} và ghi sổ phiếu xuất {doc.PostedDocCode}.");
    }

    // Guard Biz/Form.cs:117813-117940 (myCheck_InvF_InventoryReturnSupDtl_CheckQtyReturnOverQtyIn)
    private async Task CheckQtyReturnOverQtyInAsync(string? invInNo, IEnumerable<InvReturnSupLine> lines)
    {
        if (string.IsNullOrWhiteSpace(invInNo)) return;
        var invInUpper = invInNo.Trim().ToUpper();
        var invIn = await db.Docs.Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Type == DocType.In && d.Code.ToUpper() == invInUpper && d.Status == DocStatus.Posted);
        if (invIn == null)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidValues",
                $"Phiếu nhập gốc '{invInNo}' không tồn tại hoặc chưa APPROVE.");

        foreach (var grp in lines.GroupBy(l => l.ProductId))
        {
            var reqQty = grp.Sum(l => l.Qty);
            var inLines = invIn.Lines.Where(il => il.ProductId == grp.Key).ToList();
            var availQty = inLines.Sum(il => (decimal)il.Quantity - il.QtyReturn);
            if (reqQty > availQty)
            {
                var pCode = inLines.FirstOrDefault()?.Product?.Code ?? grp.Key.ToString();
                throw new SkycicBizException("ErridnInventory.myCheck_InvF_InventoryReturnSupDtl_CheckQtyReturnOverQtyIn",
                    $"Hàng hóa {pCode} trả NCC ({reqQty}) vượt quá SL nhập còn lại trên {invIn.Code} ({availQty}).");
            }
        }
    }

    public async Task<BizOpResult> CancelReturnSupAsync(int id, string actor)
    {
        var doc = await db.InvReturnSups.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id);
        if (doc == null) return new(false, "Không tìm thấy phiếu xuất trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_Cancel");
        if (doc.Status == InvFormStatus.Approve)
            return new(false, "Phiếu đã duyệt (APPROVE) — không thể hủy.", "ErridnInventory.InvF_InventoryReturnSup_Cancel");
        if (doc.Status == InvFormStatus.Cancel)
            return new(false, "Phiếu đã ở trạng thái hủy.", "ErridnInventory.InvF_InventoryReturnSup_Cancel");

        var now = DateTime.Now;
        doc.Status = InvFormStatus.Cancel;
        doc.CancelledAt = now;
        doc.CancelledBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;
        foreach (var l in doc.Lines) l.StatusDtl = "CANCEL";
        await db.SaveChangesAsync();
        return new(true, $"Đã hủy phiếu xuất trả NCC {doc.Code}.");
    }

    // Công thức chuẩn nguồn Scripts/mine/InvFInventoryReturnSup.js:152:
    // ValReturnSup = Qty * UPReturnSup. Cho phép đơn giá = 0 tường minh (Biz/Form.cs:126550).
    private static InvReturnSupLine BuildReturnSupLine(InvReturnSupLine raw, Product? prod, int qtyOk, string? whCode, string actor, DateTime now)
    {
        var upInv = raw.UpInv;
        var upIn = raw.UpIn;
        var upRet = raw.UpReturnSup;
        var valRet = Math.Round(raw.Qty * upRet, 2);
        return new InvReturnSupLine
        {
            ProductId = raw.ProductId,
            ActualLocation = string.IsNullOrWhiteSpace(raw.ActualLocation) ? whCode : raw.ActualLocation.Trim(),
            Qty = raw.Qty,
            QtyTotalOk = raw.QtyTotalOk > 0 ? raw.QtyTotalOk : qtyOk,
            UpInv = upInv,
            UpIn = upIn,
            UpReturnSup = upRet,
            ValReturnSup = valRet,
            UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? (prod?.Uom ?? "cái") : raw.UnitCode.Trim(),
            StatusDtl = "PENDING",
            Remark = raw.Remark?.Trim(),
            FlagLot = raw.FlagLot || !string.IsNullOrWhiteSpace(raw.LotNo),
            FlagSerial = raw.FlagSerial || !string.IsNullOrWhiteSpace(raw.SerialNo),
            LotNo = raw.LotNo?.Trim(),
            SerialNo = raw.SerialNo?.Trim(),
            LogLuAt = now,
            LogLuBy = actor
        };
    }

    private static void RecalcReturnSupTotals(InvReturnSup doc)
    {
        doc.TotalValReturnSup = doc.Lines.Sum(l => l.ValReturnSup);
        doc.TotalValReturnSupAfterDesc = Math.Max(0m, doc.TotalValReturnSup - doc.TotalValReturnSupDesc);
    }

    // ═══════════════════════════════════════════════════════════
    // 4. TRA CỨU HỖ TRỢ
    // ═══════════════════════════════════════════════════════════

    public async Task<List<Product>> SearchProductsAsync(string? q)
    {
        var query = db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(p =>
                EF.Functions.Like(p.Code, pat)
                || EF.Functions.Like(p.Name, pat)
                || (p.Barcode != null && EF.Functions.Like(p.Barcode, pat)));
        }
        return await query.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
    }

    public async Task<Dictionary<int, int>> StockMapByWarehouseAsync(int warehouseId)
    {
        var bal = await wms.BalancesAsync(warehouseId);
        return bal.ToDictionary(b => b.ProductId, b => b.Qty);
    }
}
