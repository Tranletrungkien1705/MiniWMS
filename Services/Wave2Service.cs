using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

public sealed record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize)
{
    public int PageCount => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}

public sealed class ProductFilter
{
    public string? Q { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? BrandCode { get; set; }
    public string? ProductType { get; set; }          // PRODUCT / SERVICE / COMBO hoặc csv "PRODUCT,SERVICE"
    public bool? FlagActive { get; set; }
    public bool? FlagBuy { get; set; }
    public bool? FlagSell { get; set; }
    public bool? FlagLot { get; set; }
    public bool? FlagSerial { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed class CustomerFilter
{
    public string? Q { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? Mst { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public bool? FlagDealer { get; set; }
    public bool? FlagSupplier { get; set; }
    public bool? FlagShipper { get; set; }
    public bool? FlagEndUser { get; set; }
    public bool? FlagBank { get; set; }
    public bool? FlagInsurrance { get; set; }
    public bool? FlagActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// Nghiệp vụ Wave 2 port 1:1 từ VinaWMS (Dev/V10):
/// - Khách hàng trả hàng vào kho: Load_Table_InvF_InventoryCusReturnDtl (InvCusReturn + InvCusReturnLine)
/// - Hàng hóa kho: ProductInformation_Update + BindDataMst_Product (Product mở rộng Mst_Product)
/// - Khách hàng / NCC / Đối tác: BindDataMst_Customer (Customer / Mst_Customer)
/// </summary>
public interface IWave2Service
{
    // ── 1. Khách hàng trả hàng (InvF_InventoryCusReturn / Dtl / Cover) ──
    Task<List<InvCusReturn>> ListCusReturnsAsync(string? q, InvFormStatus? status, int? warehouseId);
    Task<InvCusReturn?> GetCusReturnAsync(int id);
    Task<InvCusReturn> SaveCusReturnAsync(InvCusReturn input, List<InvCusReturnLine>? lines, string actor);
    Task<BizOpResult> AddCusReturnLineAsync(int cusReturnId, InvCusReturnLine line, string actor);
    Task<BizOpResult> UpdateCusReturnLineAsync(int cusReturnId, int lineId, InvCusReturnLine line, string actor);
    Task<BizOpResult> DeleteCusReturnLineAsync(int cusReturnId, int lineId, string actor);
    Task<BizOpResult> ApproveCusReturnAsync(int id, string actor);
    Task<BizOpResult> CancelCusReturnAsync(int id, string actor);

    // ── 2. Danh mục hàng hóa kho (Mst_Product) ──
    Task<PagedResult<Product>> SearchProductsExAsync(ProductFilter filter);
    Task<Product?> GetProductAsync(int id);
    Task<Product> SaveProductAsync(Product input, string actor);
    Task<BizOpResult> SetProductsActiveAsync(int[] ids, bool active, string actor);
    Task<BizOpResult> DeleteProductsAsync(int[] ids, string actor);

    // ── 3. Danh mục khách hàng / NCC / Đối tác (Mst_Customer) ──
    Task<PagedResult<Customer>> SearchCustomersAsync(CustomerFilter filter);
    Task<Customer?> GetCustomerAsync(int id);
    Task<Customer> SaveCustomerAsync(Customer input, string actor);
    Task<BizOpResult> SetCustomersActiveAsync(int[] ids, bool active, string actor);
    Task<BizOpResult> DeleteCustomersAsync(int[] ids, string actor);
}

public class Wave2Service(AppDbContext db, IWmsService wms) : IWave2Service
{
    private static readonly HashSet<string> ValidCusReturnRefTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "STOCKOUT", "ORDERDL", "ORDERSO", "ORDERSR", "RO"
    };

    private static readonly HashSet<string> ValidProductTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PRODUCT", "SERVICE", "COMBO"
    };

    // ═══════════════════════════════════════════════════════════
    // 1. KHÁCH HÀNG TRẢ HÀNG — InvF_InventoryCusReturn & Dtl/Cover
    // ═══════════════════════════════════════════════════════════

    public async Task<List<InvCusReturn>> ListCusReturnsAsync(string? q, InvFormStatus? status, int? warehouseId)
    {
        var query = db.InvCusReturns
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
                || (r.CustomerCode != null && EF.Functions.Like(r.CustomerCode, pat))
                || (r.CustomerName != null && EF.Functions.Like(r.CustomerName, pat))
                || (r.RefNo != null && EF.Functions.Like(r.RefNo, pat))
                || (r.InvoiceNo != null && EF.Functions.Like(r.InvoiceNo, pat))
                || (r.Remark != null && EF.Functions.Like(r.Remark, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public Task<InvCusReturn?> GetCusReturnAsync(int id) =>
        db.InvCusReturns
            .Include(r => r.Warehouse)
            .Include(r => r.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<InvCusReturn> SaveCusReturnAsync(InvCusReturn input, List<InvCusReturnLine>? lines, string actor)
    {
        var now = DateTime.Now;
        InvCusReturn doc;
        var isNew = input.Id <= 0;
        if (!isNew)
        {
            doc = await db.InvCusReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == input.Id)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidIF_InvCusReturnNo",
                    "Không tìm thấy phiếu khách hàng trả hàng.");
            // Guard Biz/Form.cs:115914-115926: chỉ sửa khi PENDING
            if (doc.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus",
                    $"Phiếu KH trả hàng {doc.Code} đang ở trạng thái {doc.Status.ToString().ToUpperInvariant()}, chỉ sửa khi PENDING.");
        }
        else
        {
            var nextNum = await db.InvCusReturns.CountAsync() + 1;
            var code = string.IsNullOrWhiteSpace(input.Code) ? $"KH{now:yyMMdd}-{nextNum:D3}" : input.Code.Trim();
            var codeUpper = code.ToUpper();
            if (await db.InvCusReturns.AnyAsync(r => r.Code.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidIF_InvCusReturnNo",
                    $"Số phiếu KH trả hàng '{code}' đã tồn tại.");
            doc = new InvCusReturn
            {
                Code = code,
                Status = InvFormStatus.Pending,
                CreatedAt = now,
                CreatedBy = actor
            };
        }

        // Guard Biz/Form.cs:115969 — Kho nhập tồn tại
        if (input.WarehouseId <= 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues",
                "Chưa chọn Kho nhập (InvCodeIn).");
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.WarehouseId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues",
                "Kho nhập không tồn tại.");

        // Guard Biz/Form.cs:115979-115990 — CustomerCode bắt buộc
        if (string.IsNullOrWhiteSpace(input.CustomerCode))
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode",
                "Chưa chọn Mã khách hàng (CustomerCode).");

        // Guard Biz/Form.cs:116009-116060 — Tổng giá trị không âm
        if (input.TotalValCusReturn < 0 || input.TotalValCusReturnDesc < 0 || input.TotalValCusReturnAfterDesc < 0 || input.TotalValVat < 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues",
                "Tổng giá trị phiếu khách hàng trả hàng không được âm.");

        // Guard Biz/Form.cs:100002-100053 & 116063-116111 — RefNo => bắt buộc RefNoSys & RefType hợp lệ
        var refNo = input.RefNo?.Trim();
        var refNoSys = input.RefNoSys?.Trim();
        var refType = input.RefType?.Trim();
        if (!string.IsNullOrWhiteSpace(refNo))
        {
            if (string.IsNullOrWhiteSpace(refNoSys))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidRefSys",
                    "Khi có Số tham chiếu / Phiếu xuất (RefNo) bắt buộc phải có RefNoSys.");
            if (string.IsNullOrWhiteSpace(refType) || !ValidCusReturnRefTypes.Contains(refType))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvlidRefType",
                    $"RefType '{refType}' không hợp lệ (cho phép: STOCKOUT, ORDERDL, ORDERSO, ORDERSR, RO).");

            if (refType.Equals("STOCKOUT", StringComparison.OrdinalIgnoreCase))
            {
                await ValidateLinkedInvOutAsync(refNo);
            }
        }
        else if (!string.IsNullOrWhiteSpace(refType) && !ValidCusReturnRefTypes.Contains(refType))
        {
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvlidRefType",
                $"RefType '{refType}' không hợp lệ (cho phép: STOCKOUT, ORDERDL, ORDERSO, ORDERSR, RO).");
        }

        doc.InvInType = string.IsNullOrWhiteSpace(input.InvInType) ? "CUSTOMERRETURN" : input.InvInType.Trim();
        doc.WarehouseId = wh.Id;
        doc.CustomerCode = input.CustomerCode.Trim();
        doc.CustomerCodeSys = string.IsNullOrWhiteSpace(input.CustomerCodeSys) ? input.CustomerCode.Trim() : input.CustomerCodeSys.Trim();
        doc.CustomerName = string.IsNullOrWhiteSpace(input.CustomerName) ? input.CustomerCode.Trim() : input.CustomerName.Trim();
        doc.OrderNoSys = input.OrderNoSys?.Trim();
        doc.OrderNo = input.OrderNo?.Trim();
        doc.OrderType = input.OrderType?.Trim();
        doc.InvoiceNo = input.InvoiceNo?.Trim();
        doc.RefNoSys = refNoSys;
        doc.RefNo = refNo;
        doc.RefType = refType;
        doc.Remark = input.Remark?.Trim();
        doc.UpdatedAt = now;
        doc.UpdatedBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;

        if (lines != null)
        {
            var prods = await db.Products.ToDictionaryAsync(p => p.Id);
            if (doc.Id > 0 && doc.Lines.Count > 0)
            {
                db.InvCusReturnLines.RemoveRange(doc.Lines);
                doc.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                if (raw.ProductId <= 0 || !prods.TryGetValue(raw.ProductId, out var p))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound",
                        $"Hàng hóa ProductId={raw.ProductId} không tồn tại.");
                if (!p.FlagActive)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch",
                        $"Hàng hóa {p.Code} đã ngừng kinh doanh.");
                if (raw.Qty <= 0 || raw.Qty != Math.Truncate(raw.Qty) || raw.UpCusReturn < 0 || raw.UpCusReturnDesc < 0 || raw.UpCusReturnDesc > raw.UpCusReturn || raw.VatRate < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues",
                        $"Dòng hàng {p.Code} có số lượng không phải số nguyên dương hoặc đơn giá/giảm giá/VAT không hợp lệ.");
                doc.Lines.Add(BuildCusReturnLine(raw, p, wh.Code, actor, now));
            }
        }

        if (!string.IsNullOrWhiteSpace(doc.RefNo) && string.Equals(doc.RefType, "STOCKOUT", StringComparison.OrdinalIgnoreCase) && doc.Lines.Count > 0)
            await CheckCusReturnQtyOverInvOutAsync(doc.RefNo, doc.Lines, doc.Id);

        RecalcCusReturnTotals(doc);
        if (isNew) db.InvCusReturns.Add(doc);
        await db.SaveChangesAsync();
        return doc;
    }

    public async Task<BizOpResult> AddCusReturnLineAsync(int cusReturnId, InvCusReturnLine line, string actor)
    {
        var doc = await db.InvCusReturns.Include(r => r.Lines).Include(r => r.Warehouse)
            .FirstOrDefaultAsync(r => r.Id == cusReturnId);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Chỉ thêm dòng khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus");
        if (line.ProductId <= 0 || line.Qty <= 0 || line.Qty != Math.Truncate(line.Qty) || line.UpCusReturn < 0 || line.UpCusReturnDesc < 0 || line.UpCusReturnDesc > line.UpCusReturn || line.VatRate < 0)
            return new(false, "Số lượng trả phải là số nguyên dương, giá nhập/giảm giá/VAT không hợp lệ.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == line.ProductId);
        if (prod == null) return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound");
        if (!prod.FlagActive) return new(false, $"Hàng hóa {prod.Code} đã ngừng kinh doanh.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch");

        var now = DateTime.Now;
        var built = BuildCusReturnLine(line, prod, doc.Warehouse?.Code, actor, now);
        if (!string.IsNullOrWhiteSpace(doc.RefNo) && string.Equals(doc.RefType, "STOCKOUT", StringComparison.OrdinalIgnoreCase))
        {
            try { await CheckCusReturnQtyOverInvOutAsync(doc.RefNo, doc.Lines.Concat([built]), doc.Id); }
            catch (SkycicBizException ex) { return new(false, ex.Message, ex.ErrCode); }
        }

        doc.Lines.Add(built);
        RecalcCusReturnTotals(doc);
        doc.UpdatedAt = now; doc.UpdatedBy = actor; doc.LogLuAt = now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã thêm {prod.Code} (SL KH trả {built.Qty}).");
    }

    public async Task<BizOpResult> UpdateCusReturnLineAsync(int cusReturnId, int lineId, InvCusReturnLine line, string actor)
    {
        var doc = await db.InvCusReturns.Include(r => r.Lines).Include(r => r.Warehouse)
            .FirstOrDefaultAsync(r => r.Id == cusReturnId);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Chỉ sửa dòng khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvFInventoryInDtlTblNotFound");
        if (line.Qty <= 0 || line.Qty != Math.Truncate(line.Qty) || line.UpCusReturn < 0 || line.UpCusReturnDesc < 0 || line.UpCusReturnDesc > line.UpCusReturn || line.VatRate < 0)
            return new(false, "Số lượng phải là số nguyên dương, giá/giảm giá/VAT không hợp lệ.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues");

        var now = DateTime.Now;
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == target.ProductId);
        var candidate = BuildCusReturnLine(new InvCusReturnLine
        {
            ProductId = target.ProductId, Qty = line.Qty, UpCusReturn = line.UpCusReturn, UpCusReturnDesc = line.UpCusReturnDesc,
            VatRateCode = line.VatRateCode ?? target.VatRateCode, VatRate = line.VatRate,
            ActualLocation = line.ActualLocation ?? target.ActualLocation, UnitCode = line.UnitCode ?? target.UnitCode,
            LotNo = line.LotNo, SerialNo = line.SerialNo, FlagLot = line.FlagLot, FlagSerial = line.FlagSerial, Remark = line.Remark
        }, prod, doc.Warehouse?.Code, actor, now);

        if (!string.IsNullOrWhiteSpace(doc.RefNo) && string.Equals(doc.RefType, "STOCKOUT", StringComparison.OrdinalIgnoreCase))
        {
            try { await CheckCusReturnQtyOverInvOutAsync(doc.RefNo, doc.Lines.Where(l => l.Id != lineId).Concat([candidate]), doc.Id); }
            catch (SkycicBizException ex) { return new(false, ex.Message, ex.ErrCode); }
        }

        target.Qty = candidate.Qty; target.UpCusReturn = candidate.UpCusReturn; target.UpCusReturnDesc = candidate.UpCusReturnDesc;
        target.VatRateCode = candidate.VatRateCode; target.VatRate = candidate.VatRate;
        target.ValCusReturn = candidate.ValCusReturn; target.ValCusReturnDesc = candidate.ValCusReturnDesc;
        target.ValVat = candidate.ValVat; target.ValCusReturnAfterDesc = candidate.ValCusReturnAfterDesc;
        target.ActualLocation = candidate.ActualLocation; target.UnitCode = candidate.UnitCode;
        target.LotNo = candidate.LotNo; target.SerialNo = candidate.SerialNo; target.FlagLot = candidate.FlagLot; target.FlagSerial = candidate.FlagSerial;
        target.Remark = candidate.Remark; target.LogLuAt = now; target.LogLuBy = actor;
        RecalcCusReturnTotals(doc);
        doc.UpdatedAt = now; doc.UpdatedBy = actor; doc.LogLuAt = now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã cập nhật dòng hàng khách hàng trả.");
    }

    public async Task<BizOpResult> DeleteCusReturnLineAsync(int cusReturnId, int lineId, string actor)
    {
        var doc = await db.InvCusReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == cusReturnId);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending) return new(false, "Chỉ xóa dòng khi phiếu đang PENDING.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus");
        var target = doc.Lines.FirstOrDefault(l => l.Id == lineId);
        if (target == null) return new(false, "Không tìm thấy dòng hàng.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvFInventoryInDtlTblNotFound");
        db.InvCusReturnLines.Remove(target);
        doc.Lines.Remove(target);
        RecalcCusReturnTotals(doc);
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor; doc.LogLuAt = DateTime.Now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, "Đã xóa dòng hàng hóa.");
    }

    // Biz/Form.cs:114665-114760 & 107824-107840 (InvF_InventoryCusReturn_ApprX_New20230609)
    public async Task<BizOpResult> ApproveCusReturnAsync(int id, string actor)
    {
        var doc = await db.InvCusReturns.Include(r => r.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending)
            return new(false, $"Phiếu đang ở trạng thái {doc.Status.ToString().ToUpperInvariant()}, chỉ duyệt khi PENDING.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_StatusNotMatched");
        if (doc.Lines.Count == 0)
            return new(false, "Phiếu chưa có dòng hàng hóa khách hàng trả lại.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvFInventoryInDtlTblNotFound");

        if (doc.Lines.Any(l => l.Qty <= 0 || l.Qty != Math.Truncate(l.Qty)))
            return new(false, "Số lượng trả phải là số nguyên dương.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues");

        // Kiểm tra & đối soát Lô/Serial nếu phiếu có khai báo InvCusReturnLots / InvCusReturnSerials
        var retLots = await db.InvCusReturnLots.AsNoTracking().Where(x => x.CusReturnId == doc.Id).ToListAsync();
        var retSerials = await db.InvCusReturnSerials.AsNoTracking().Where(x => x.CusReturnId == doc.Id).ToListAsync();
        foreach (var line in doc.Lines)
        {
            var pLots = retLots.Where(x => x.ProductId == line.ProductId).ToList();
            if (pLots.Count > 0 && pLots.Sum(x => x.Qty) != line.Qty)
                return new(false, $"Tổng SL lô trả ({pLots.Sum(x => x.Qty)}) khác SL dòng hàng {line.Product?.Code} ({line.Qty}).",
                    "ErridnInventory.myCheck_InvF_InventoryCusReturn_TotalQtyLot_QtyLOTNoEqualQtyDtl");
            var pSers = retSerials.Where(x => x.ProductId == line.ProductId).ToList();
            if (pSers.Count > 0 && pSers.Count != line.Qty)
                return new(false, $"Số lượng Serial trả ({pSers.Count}) khác SL dòng hàng {line.Product?.Code} ({line.Qty}).",
                    "ErridnInventory.myCheck_InvF_InventoryCusReturn_TotalQtySerial_QtySerialNoEqualQtyDtl");
        }

        // Kiểm liên kết InvF_InventoryOut (RefType=STOCKOUT) + chặn trả vượt SL đã xuất
        if (!string.IsNullOrWhiteSpace(doc.RefNo) && string.Equals(doc.RefType, "STOCKOUT", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await ValidateLinkedInvOutAsync(doc.RefNo);
                await CheckCusReturnQtyOverInvOutAsync(doc.RefNo, doc.Lines, doc.Id);
            }
            catch (SkycicBizException ex)
            {
                return new(false, ex.Message, ex.ErrCode);
            }
        }

        // Side-effect 1:1: sinh & ghi sổ StockDoc (Type = In) để TĂNG TỒN KHO THẬT trong WmsService.BalancesAsync
        var inDoc = new StockDoc
        {
            Type = DocType.In,
            ToWarehouseId = doc.WarehouseId,
            InvType = "CUSTOMERRETURN",
            RefType = "CUSRETURN",
            RefNo = doc.Code,
            RefNoSys = doc.Code,
            CustomerCode = doc.CustomerCode,
            PartnerName = doc.CustomerName,
            InvoiceNo = doc.InvoiceNo,
            Note = $"Nhập kho từ phiếu KH trả hàng {doc.Code}" + (string.IsNullOrWhiteSpace(doc.RefNo) ? "" : $" (PX gốc: {doc.RefNo})"),
            CreatedBy = actor,
            ApprovedBy = actor,
            Date = DateTime.Now
        };
        var inLines = doc.Lines.Select(l => (l.ProductId, (int)l.Qty, l.UpCusReturn, l.LotNo)).ToList();
        var inId = await wms.CreateDocAsync(inDoc, inLines);
        var (posted, postMsg) = await wms.PostDocAsync(inId);
        if (!posted) return new(false, $"Không ghi sổ được nhập hàng trả: {postMsg}", "ErridnInventory.InvF_InventoryCusReturn_Appr");

        var postedDoc = await db.Docs.FirstOrDefaultAsync(d => d.Id == inId);
        var now = DateTime.Now;
        doc.Status = InvFormStatus.Approve;
        doc.ApprovedAt = now;
        doc.ApprovedBy = actor;
        doc.UpdatedAt = now;
        doc.UpdatedBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;
        doc.PostedDocCode = postedDoc?.Code;
        foreach (var l in doc.Lines)
        {
            l.StatusDtl = "APPROVE";
            l.LogLuAt = now;
            l.LogLuBy = actor;
        }
        // Đồng bộ tăng tồn Lô & khôi phục/tạo Serial khi duyệt KH trả hàng (ProductInformation -> Balance)
        var whCode = (await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == doc.WarehouseId))?.Code ?? "DEFAULT";
        foreach (var rl in retLots)
        {
            var invCode = string.IsNullOrWhiteSpace(rl.InvCodeInActual) ? whCode : rl.InvCodeInActual.Trim();
            var balLot = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                b.WarehouseId == doc.WarehouseId && b.ProductId == rl.ProductId
                && b.ProductLotNo == rl.ProductLotNo && b.InvCode == invCode);
            if (balLot == null)
            {
                db.InvBalanceLots.Add(new InvBalanceLot
                {
                    WarehouseId = doc.WarehouseId, InvCode = invCode, ProductId = rl.ProductId,
                    ProductLotNo = rl.ProductLotNo, QtyTotalOk = rl.Qty, QtyAvailOk = rl.Qty,
                    ProductionDate = rl.ProductionDate, ExpiredDate = rl.ExpiredDate,
                    ValDateExpired = rl.ValDateExpired, UpdatedAt = now, LogLuBy = actor
                });
            }
            else
            {
                balLot.QtyTotalOk += rl.Qty;
                balLot.QtyAvailOk += rl.Qty;
                balLot.UpdatedAt = now;
                balLot.LogLuBy = actor;
            }
            rl.Status = "APPROVE";
            rl.LogLuAt = now;
            rl.LogLuBy = actor;
        }
        foreach (var rs in retSerials)
        {
            var invCode = string.IsNullOrWhiteSpace(rs.InvCodeInActual) ? whCode : rs.InvCodeInActual.Trim();
            var balSer = await db.InvBalanceSerials.FirstOrDefaultAsync(b =>
                b.WarehouseId == doc.WarehouseId && b.ProductId == rs.ProductId && b.SerialNo == rs.SerialNo);
            if (balSer == null)
            {
                db.InvBalanceSerials.Add(new InvBalanceSerial
                {
                    WarehouseId = doc.WarehouseId, InvCode = invCode, ProductId = rs.ProductId,
                    SerialNo = rs.SerialNo, ProductLotNo = rs.ProductLotNo, Status = "AVAILABLE",
                    RefNoType = "CUSRETURN", RefNoPk = doc.Code, UpdatedAt = now, LogLuBy = actor
                });
            }
            else
            {
                balSer.InvCode = invCode;
                balSer.Status = "AVAILABLE";
                balSer.RefNoType = "CUSRETURN";
                balSer.RefNoPk = doc.Code;
                balSer.UpdatedAt = now;
                balSer.LogLuBy = actor;
            }
            rs.Status = "APPROVE";
            rs.LogLuAt = now;
            rs.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, $"Đã duyệt phiếu KH trả hàng {doc.Code} và ghi sổ tăng tồn {doc.PostedDocCode}.");
    }

    // Biz/Form.cs:112022-112140 (InvF_InventoryCusReturn_CancelX)
    public async Task<BizOpResult> CancelCusReturnAsync(int id, string actor)
    {
        var doc = await db.InvCusReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id);
        if (doc == null) return new(false, "Không tìm thấy phiếu khách hàng trả hàng.", "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending)
            return new(false, $"Phiếu đang ở trạng thái {doc.Status.ToString().ToUpperInvariant()} — chỉ hủy khi PENDING.", "ErridnInventory.InvF_InventoryCusReturn_Cancel");

        var now = DateTime.Now;
        doc.Status = InvFormStatus.Cancel;
        doc.CancelledAt = now;
        doc.CancelledBy = actor;
        doc.UpdatedAt = now;
        doc.UpdatedBy = actor;
        doc.LogLuAt = now;
        doc.LogLuBy = actor;
        foreach (var l in doc.Lines)
        {
            l.StatusDtl = "CANCEL";
            l.LogLuAt = now;
            l.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, $"Đã hủy phiếu khách hàng trả hàng {doc.Code}.");
    }

    private async Task<StockDoc> ValidateLinkedInvOutAsync(string refNo)
    {
        var refUpper = refNo.Trim().ToUpper();
        var invOut = await db.Docs.Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Type == DocType.Out && d.Code.ToUpper() == refUpper);
        if (invOut == null)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound",
                $"Phiếu xuất kho gốc '{refNo}' không tồn tại.");
        if (invOut.Status != DocStatus.Posted)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched",
                $"Phiếu xuất kho gốc '{refNo}' đang ở trạng thái {invOut.SkycicStatus}, bắt buộc phải APPROVE.");
        return invOut;
    }

    // Guard Biz/Form.cs:107824-107840 (ErridnInventory.InvF_InventoryCusReturnAppr_InvalidQtyReturn)
    private async Task CheckCusReturnQtyOverInvOutAsync(string refNo, IEnumerable<InvCusReturnLine> lines, int excludeCusReturnId)
    {
        var invOut = await ValidateLinkedInvOutAsync(refNo);
        var refUpper = refNo.Trim().ToUpper();
        var priorApprovedLines = await db.InvCusReturnLines
            .Include(l => l.CusReturn)
            .AsNoTracking()
            .Where(l => l.CusReturn.Status == InvFormStatus.Approve
                && l.CusReturn.Id != excludeCusReturnId
                && l.CusReturn.RefNo != null
                && l.CusReturn.RefNo.ToUpper() == refUpper)
            .ToListAsync();

        foreach (var grp in lines.GroupBy(l => l.ProductId))
        {
            var reqQty = grp.Sum(l => l.Qty);
            var outQty = (decimal)invOut.Lines.Where(ol => ol.ProductId == grp.Key).Sum(ol => ol.Quantity);
            var returnedQty = priorApprovedLines.Where(pl => pl.ProductId == grp.Key).Sum(pl => pl.Qty);
            var availQty = Math.Max(0m, outQty - returnedQty);
            if (reqQty > availQty)
            {
                var pCode = invOut.Lines.FirstOrDefault(ol => ol.ProductId == grp.Key)?.Product?.Code ?? grp.Key.ToString();
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturnAppr_InvalidQtyReturn",
                    $"Hàng hóa {pCode} trả lại ({reqQty}) vượt quá SL còn có thể trả từ phiếu xuất {invOut.Code} (đã xuất {outQty}, đã trả {returnedQty}, còn {availQty}).");
            }
        }
    }

    // Công thức chuẩn nguồn Views/InvF_InventoryCusReturn/Template_Scripts.cshtml:1121-1145:
    // ValCusReturn = Qty * (UPCusReturn - UPCusReturnDesc)
    // ValVAT = ValCusReturn * (VAT / 100)
    // ValCusReturnAfterDesc = ValCusReturn + ValVAT
    private static InvCusReturnLine BuildCusReturnLine(InvCusReturnLine raw, Product? prod, string? whCode, string actor, DateTime now)
    {
        var up = raw.UpCusReturn;
        var upDesc = raw.UpCusReturnDesc;
        var vatRate = raw.VatRate;
        var vatCode = string.IsNullOrWhiteSpace(raw.VatRateCode) ? InferVatCode(vatRate) : raw.VatRateCode.Trim();
        var valBefore = Math.Round(raw.Qty * (up - upDesc), 2);
        var valDesc = Math.Round(raw.Qty * upDesc, 2);
        var valVat = Math.Round(valBefore * (vatRate / 100m), 2);
        var valAfter = valBefore + valVat;
        return new InvCusReturnLine
        {
            ProductId = raw.ProductId,
            ProductCodeRoot = string.IsNullOrWhiteSpace(raw.ProductCodeRoot) ? prod?.Code : raw.ProductCodeRoot.Trim(),
            ActualLocation = string.IsNullOrWhiteSpace(raw.ActualLocation) ? whCode : raw.ActualLocation.Trim(),
            Qty = raw.Qty,
            UnitCode = string.IsNullOrWhiteSpace(raw.UnitCode) ? (prod?.Uom ?? "cái") : raw.UnitCode.Trim(),
            UpCusReturn = up,
            UpCusReturnDesc = upDesc,
            VatRateCode = vatCode,
            VatRate = vatRate,
            ValCusReturn = valBefore,
            ValCusReturnDesc = valDesc,
            ValVat = valVat,
            ValCusReturnAfterDesc = valAfter,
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

    private static void RecalcCusReturnTotals(InvCusReturn doc)
    {
        doc.TotalValCusReturn = doc.Lines.Sum(l => l.ValCusReturn);
        doc.TotalValCusReturnDesc = doc.Lines.Sum(l => l.ValCusReturnDesc);
        doc.TotalValVat = doc.Lines.Sum(l => l.ValVat);
        doc.TotalValCusReturnAfterDesc = doc.Lines.Sum(l => l.ValCusReturnAfterDesc);
    }

    private static string InferVatCode(decimal vatRate) => vatRate switch
    {
        0m => "VAT0",
        5m => "VAT5",
        8m => "VAT8",
        10m => "VAT10",
        _ => $"VAT{vatRate:0}"
    };

    private static decimal ParseVatRateFromCode(string? vatCode, decimal fallback) => (vatCode ?? "").Trim().ToUpperInvariant() switch
    {
        "VAT0" or "KCT" => 0m,
        "VAT5" => 5m,
        "VAT8" => 8m,
        "VAT10" => 10m,
        _ => fallback
    };

    // ═══════════════════════════════════════════════════════════
    // 2. HÀNG HÓA KHO — Mst_Product (ProductInformation_Update & BindDataMst_Product)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<Product>> SearchProductsExAsync(ProductFilter f)
    {
        var query = db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var pat = $"%{f.Q.Trim()}%";
            query = query.Where(p =>
                EF.Functions.Like(p.Code, pat)
                || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat))
                || EF.Functions.Like(p.Name, pat)
                || (p.ProductNameEn != null && EF.Functions.Like(p.ProductNameEn, pat))
                || (p.Barcode != null && EF.Functions.Like(p.Barcode, pat))
                || (p.Gtin != null && EF.Functions.Like(p.Gtin, pat)));
        }
        if (!string.IsNullOrWhiteSpace(f.ProductGrpCode))
        {
            var grp = f.ProductGrpCode.Trim().ToUpper();
            query = query.Where(p =>
                (p.ProductGrpCode != null && p.ProductGrpCode.ToUpper() == grp)
                || (p.Category != null && p.Category.ToUpper() == grp));
        }
        if (!string.IsNullOrWhiteSpace(f.BrandCode))
        {
            var br = f.BrandCode.Trim().ToUpper();
            query = query.Where(p => p.BrandCode != null && p.BrandCode.ToUpper() == br);
        }
        if (!string.IsNullOrWhiteSpace(f.ProductType))
        {
            var types = f.ProductType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.ToUpperInvariant()).ToList();
            if (types.Count > 0)
                query = query.Where(p => types.Contains(p.ProductType.ToUpper()));
        }
        if (f.FlagActive.HasValue) query = query.Where(p => p.FlagActive == f.FlagActive.Value);
        if (f.FlagBuy.HasValue) query = query.Where(p => p.FlagBuy == f.FlagBuy.Value);
        if (f.FlagSell.HasValue) query = query.Where(p => p.FlagSell == f.FlagSell.Value);
        if (f.FlagLot.HasValue) query = query.Where(p => p.FlagLot == f.FlagLot.Value);
        if (f.FlagSerial.HasValue) query = query.Where(p => p.FlagSerial == f.FlagSerial.Value);

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var total = await query.CountAsync();
        var items = await query.AsNoTracking().OrderBy(p => p.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Product>(items, total, page, pageSize);
    }

    public Task<Product?> GetProductAsync(int id) => db.Products.FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Product> SaveProductAsync(Product input, string actor)
    {
        var now = DateTime.Now;
        var codeUser = !string.IsNullOrWhiteSpace(input.ProductCodeUser) ? input.ProductCodeUser.Trim() : input.Code?.Trim() ?? "";
        var code = !string.IsNullOrWhiteSpace(input.Code) ? input.Code.Trim() : codeUser;
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Product_Create_Input_Mst_ProductTblInvalid",
                "Mã hàng hóa (ProductCodeUser) không được trống.");
        if (string.IsNullOrWhiteSpace(input.Name))
            throw new SkycicBizException("ErridnInventory.Mst_Product_Save_InvalidProductName",
                "Tên hàng hóa (ProductName) không được trống.");

        var prdType = string.IsNullOrWhiteSpace(input.ProductType) ? "PRODUCT" : input.ProductType.Trim().ToUpperInvariant();
        if (!ValidProductTypes.Contains(prdType))
            throw new SkycicBizException("ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_InvalidProductType",
                $"Loại hàng '{input.ProductType}' không hợp lệ (cho phép: PRODUCT, SERVICE, COMBO).");

        if (input.CostPrice < 0 || input.SalePrice < 0 || input.MinStock < 0 || input.MaxStock < 0 || input.QtyEffSt < 0 || input.VatRate < 0)
            throw new SkycicBizException("ErridnInventory.Mst_Product_Create_Input_Mst_ProductTblInvalid",
                "Giá mua, giá bán, thuế VAT và định mức tồn kho không được âm.");
        if (input.MaxStock > 0 && input.MinStock > input.MaxStock)
            throw new SkycicBizException("ErridnInventory.Mst_Product_Create_Input_Mst_ProductTblInvalid",
                $"Tồn kho nhỏ nhất ({input.MinStock}) không được lớn hơn tồn kho tối đa ({input.MaxStock}).");

        var valConvert = input.ValConvert <= 0 ? 1m : input.ValConvert;
        // Guard Mst_Product_Update.js:112 — Cờ quản lý Serial không có đơn vị quy đổi
        if (input.FlagSerial && valConvert != 1m)
            throw new SkycicBizException("ErridnInventory.Mst_Product_Create_Input_Mst_ProductTblInvalid",
                "Hàng quản lý theo Serial không được có hệ số quy đổi ĐVT khác 1.");

        var codeUpper = code.ToUpper();
        Product entity;
        if (input.Id > 0)
        {
            entity = await db.Products.FirstOrDefaultAsync(p => p.Id == input.Id)
                ?? throw new SkycicBizException("ErridnInventory.Mst_Product_CheckDB_ProductNotFound",
                    $"Không tìm thấy hàng hóa Id={input.Id}.");
            if (await db.Products.AnyAsync(p => p.Id != input.Id && p.Code.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.Mst_Product_CheckDB_ProductExist",
                    $"Mã hàng hóa '{code}' đã tồn tại.");
        }
        else
        {
            if (await db.Products.AnyAsync(p => p.Code.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.Mst_Product_CheckDB_ProductExist",
                    $"Mã hàng hóa '{code}' đã tồn tại.");
            entity = new Product
            {
                CreatedAt = now,
                CreatedBy = actor,
                CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid
            };
            db.Products.Add(entity);
        }

        var grp = !string.IsNullOrWhiteSpace(input.ProductGrpCode) ? input.ProductGrpCode.Trim() : input.Category?.Trim();
        var vatCode = string.IsNullOrWhiteSpace(input.VatRateCode) ? InferVatCode(input.VatRate) : input.VatRateCode.Trim().ToUpperInvariant();
        var vatRate = input.VatRate > 0 ? input.VatRate : ParseVatRateFromCode(vatCode, 0m);

        entity.Code = code;
        entity.ProductCodeUser = string.IsNullOrWhiteSpace(codeUser) ? code : codeUser;
        entity.ProductLevelSys = string.IsNullOrWhiteSpace(input.ProductLevelSys) ? "ROOTPRD" : input.ProductLevelSys.Trim();
        entity.ProductType = prdType;
        entity.ProductGrpCode = grp;
        entity.Category = grp;
        entity.BrandCode = input.BrandCode?.Trim();
        entity.BrandName = string.IsNullOrWhiteSpace(input.BrandName) ? input.BrandCode?.Trim() : input.BrandName.Trim();
        entity.Name = input.Name.Trim();
        entity.ProductNameEn = input.ProductNameEn?.Trim();
        entity.Barcode = input.Barcode?.Trim();
        entity.ProductCodeNetwork = input.ProductCodeNetwork?.Trim();
        entity.ProductCodeBase = string.IsNullOrWhiteSpace(input.ProductCodeBase) ? code : input.ProductCodeBase.Trim();
        entity.ProductCodeRoot = string.IsNullOrWhiteSpace(input.ProductCodeRoot) ? code : input.ProductCodeRoot.Trim();
        entity.Uom = string.IsNullOrWhiteSpace(input.Uom) ? "cái" : input.Uom.Trim();
        entity.FlagSerial = input.FlagSerial;
        entity.FlagLot = input.FlagLot;
        entity.ValConvert = valConvert;
        entity.VatRateCode = vatCode;
        entity.VatRate = vatRate;
        entity.FlagSell = input.FlagSell;
        entity.FlagBuy = input.FlagBuy;
        entity.FlagFg = input.FlagFg;
        entity.FlagActive = input.FlagActive;
        entity.CostPrice = input.CostPrice;
        entity.SalePrice = input.SalePrice;
        entity.MinStock = input.MinStock;
        entity.QtyEffSt = input.QtyEffSt;
        entity.MaxStock = input.MaxStock;
        entity.ProductStd = input.ProductStd?.Trim();
        entity.ProductExpiry = input.ProductExpiry?.Trim();
        entity.ProductQuyCach = input.ProductQuyCach?.Trim();
        entity.ProductOrigin = input.ProductOrigin?.Trim();
        entity.ProductMnfUrl = input.ProductMnfUrl?.Trim();
        entity.ProductIntro = input.ProductIntro?.Trim();
        entity.ProductUserGuide = input.ProductUserGuide?.Trim();
        entity.ProductDrawing = input.ProductDrawing?.Trim();
        entity.Remark = input.Remark?.Trim();
        entity.Gtin = input.Gtin?.Trim();
        entity.SsccType = input.SsccType?.Trim();
        entity.ImageUrl = input.ImageUrl?.Trim();
        entity.ProductImagePathList = input.ProductImagePathList?.Trim();
        entity.ProductFilePathList = input.ProductFilePathList?.Trim();
        entity.ListOfPrdDynamicFieldValue = input.ListOfPrdDynamicFieldValue?.Trim();
        entity.ListAttribute = input.ListAttribute?.Trim();
        entity.CustomField1 = input.CustomField1?.Trim();
        entity.CustomField2 = input.CustomField2?.Trim();
        entity.CustomField3 = input.CustomField3?.Trim();
        entity.CustomField4 = input.CustomField4?.Trim();
        entity.CustomField5 = input.CustomField5?.Trim();
        entity.UpdatedAt = now;
        entity.UpdatedBy = actor;
        entity.LogLuAt = now;
        entity.LogLuBy = actor;

        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<BizOpResult> SetProductsActiveAsync(int[] ids, bool active, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn hàng hóa nào.", "ErridnInventory.Mst_Product_CheckDB_ProductNotFound");
        var list = await db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
        if (list.Count == 0)
            return new(false, "Không tìm thấy hàng hóa được chọn.", "ErridnInventory.Mst_Product_CheckDB_ProductNotFound");
        var now = DateTime.Now;
        foreach (var p in list)
        {
            p.FlagActive = active;
            p.UpdatedAt = now; p.UpdatedBy = actor; p.LogLuAt = now; p.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, active ? $"Đã mở kinh doanh {list.Count} hàng hóa." : $"Đã ngừng kinh doanh {list.Count} hàng hóa.");
    }

    public async Task<BizOpResult> DeleteProductsAsync(int[] ids, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn hàng hóa để xóa.", "ErridnInventory.Mst_Product_CheckDB_ProductNotFound");
        var list = await db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
        if (list.Count == 0)
            return new(false, "Không tìm thấy hàng hóa.", "ErridnInventory.Mst_Product_CheckDB_ProductNotFound");

        foreach (var p in list)
        {
            var inUse = await db.DocLines.AnyAsync(l => l.ProductId == p.Id)
                || await db.InvReturnSupLines.AnyAsync(l => l.ProductId == p.Id)
                || await db.InvCusReturnLines.AnyAsync(l => l.ProductId == p.Id);
            if (inUse)
                return new(false, $"Hàng hóa '{p.Code}' đã phát sinh chứng từ kho, không thể xóa — hãy chuyển Ngừng kinh doanh.",
                    "ErridnInventory.Mst_Product_Delete_InvalidDTimeUsed");
        }
        db.Products.RemoveRange(list);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa {list.Count} hàng hóa.");
    }

    // ═══════════════════════════════════════════════════════════
    // 3. KHÁCH HÀNG / NCC / ĐỐI TÁC — Mst_Customer (BindDataMst_Customer)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<Customer>> SearchCustomersAsync(CustomerFilter f)
    {
        var query = db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var pat = $"%{f.Q.Trim()}%";
            query = query.Where(c =>
                EF.Functions.Like(c.CustomerCode, pat)
                || EF.Functions.Like(c.CustomerName, pat)
                || (c.CustomerAddress != null && EF.Functions.Like(c.CustomerAddress, pat))
                || (c.CustomerPhoneNo != null && EF.Functions.Like(c.CustomerPhoneNo, pat))
                || (c.CustomerMobilePhone != null && EF.Functions.Like(c.CustomerMobilePhone, pat))
                || (c.ContactEmail != null && EF.Functions.Like(c.ContactEmail, pat))
                || (c.Mst != null && EF.Functions.Like(c.Mst, pat)));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerGrpCode))
        {
            var grps = f.CustomerGrpCode.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant()).ToList();
            if (grps.Count > 0)
                query = query.Where(c => c.CustomerGrpCode != null && grps.Contains(c.CustomerGrpCode.ToUpper()));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerType))
        {
            var types = f.CustomerType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant()).ToList();
            if (types.Count > 0)
                query = query.Where(c => c.CustomerType != null && types.Contains(c.CustomerType.ToUpper()));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerSourceCode))
        {
            var srcs = f.CustomerSourceCode.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant()).ToList();
            if (srcs.Count > 0)
                query = query.Where(c => c.CustomerSourceCode != null && srcs.Contains(c.CustomerSourceCode.ToUpper()));
        }
        if (!string.IsNullOrWhiteSpace(f.Mst))
        {
            var pat = $"%{f.Mst.Trim()}%";
            query = query.Where(c => (c.Mst != null && EF.Functions.Like(c.Mst, pat)) || (c.TaxCode != null && EF.Functions.Like(c.TaxCode, pat)));
        }
        if (!string.IsNullOrWhiteSpace(f.Mobile))
        {
            var pat = $"%{f.Mobile.Trim()}%";
            query = query.Where(c => (c.CustomerMobilePhone != null && EF.Functions.Like(c.CustomerMobilePhone, pat))
                || (c.CustomerPhoneNo != null && EF.Functions.Like(c.CustomerPhoneNo, pat))
                || (c.ContactPhone != null && EF.Functions.Like(c.ContactPhone, pat)));
        }
        if (!string.IsNullOrWhiteSpace(f.Email))
        {
            var pat = $"%{f.Email.Trim()}%";
            query = query.Where(c => (c.ContactEmail != null && EF.Functions.Like(c.ContactEmail, pat))
                || (c.CustomerEmail != null && EF.Functions.Like(c.CustomerEmail, pat))
                || (c.InvoiceEmailSend != null && EF.Functions.Like(c.InvoiceEmailSend, pat)));
        }
        if (f.FlagDealer == true) query = query.Where(c => c.FlagDealer);
        if (f.FlagSupplier == true) query = query.Where(c => c.FlagSupplier);
        if (f.FlagShipper == true) query = query.Where(c => c.FlagShipper);
        if (f.FlagEndUser == true) query = query.Where(c => c.FlagEndUser);
        if (f.FlagBank == true) query = query.Where(c => c.FlagBank);
        if (f.FlagInsurrance == true) query = query.Where(c => c.FlagInsurrance);
        if (f.FlagActive.HasValue) query = query.Where(c => c.FlagActive == f.FlagActive.Value);

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var total = await query.CountAsync();
        var items = await query.AsNoTracking().OrderBy(c => c.CustomerCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Customer>(items, total, page, pageSize);
    }

    public Task<Customer?> GetCustomerAsync(int id) => db.Customers.FirstOrDefaultAsync(c => c.Id == id);

    public async Task<Customer> SaveCustomerAsync(Customer input, string actor)
    {
        var now = DateTime.Now;
        var code = input.CustomerCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Customer_Create_Input_Mst_CustomerTblInvalid",
                "Mã khách hàng (CustomerCode) không được trống.");
        if (string.IsNullOrWhiteSpace(input.CustomerName))
            throw new SkycicBizException("ErridnInventory.Mst_Customer_Create_Input_Mst_CustomerTblInvalid",
                "Tên khách hàng (CustomerName) không được trống.");

        // Guard Mst_Customer.js:119-138 & Master.cs:38770 — Kiểm tra định dạng email nếu có nhập
        if (!string.IsNullOrWhiteSpace(input.ContactEmail) && !IsValidEmail(input.ContactEmail))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerNNT_Create_InvalidContactEmail",
                $"Email liên hệ '{input.ContactEmail}' không hợp lệ.");
        if (!string.IsNullOrWhiteSpace(input.CustomerEmail) && !IsValidEmail(input.CustomerEmail))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerNNT_Create_InvalidContactEmail",
                $"Email khách hàng '{input.CustomerEmail}' không hợp lệ.");
        if (!string.IsNullOrWhiteSpace(input.InvoiceEmailSend) && !IsValidEmail(input.InvoiceEmailSend))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerNNT_Create_InvalidContactEmail",
                $"Email nhận hóa đơn '{input.InvoiceEmailSend}' không hợp lệ.");

        var codeUpper = code.ToUpper();
        Customer entity;
        if (input.Id > 0)
        {
            entity = await db.Customers.FirstOrDefaultAsync(c => c.Id == input.Id)
                ?? throw new SkycicBizException("ErridnInventory.Mst_Customer_Update_Input_Mst_CustomerTblNotFound",
                    $"Không tìm thấy khách hàng Id={input.Id}.");
            if (await db.Customers.AnyAsync(c => c.Id != input.Id && c.CustomerCode.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.Mst_Customer_Update_Input_Mst_CustomerTblInvalid",
                    $"Mã khách hàng '{code}' đã tồn tại.");
        }
        else
        {
            if (await db.Customers.AnyAsync(c => c.CustomerCode.ToUpper() == codeUpper))
                throw new SkycicBizException("ErridnInventory.Mst_Customer_Create_Input_Mst_CustomerTblInvalid",
                    $"Mã khách hàng '{code}' đã tồn tại.");
            var seq = await db.Customers.CountAsync() + 1;
            var sysCode = string.IsNullOrWhiteSpace(input.CustomerCodeSys)
                ? $"CTMS.{now:yyyyMMdd}.{seq:D4}"
                : input.CustomerCodeSys.Trim();
            if (await db.Customers.AnyAsync(c => c.CustomerCodeSys.ToUpper() == sysCode.ToUpper()))
                sysCode = $"CTMS.{now:yyyyMMdd}.{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

            entity = new Customer
            {
                CustomerCodeSys = sysCode,
                CreatedAt = now,
                CreatedBy = actor,
                CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid
            };
            db.Customers.Add(entity);
        }

        var custName = input.CustomerName.Trim();
        var custType = string.IsNullOrWhiteSpace(input.CustomerType) ? "CANHAN" : input.CustomerType.Trim().ToUpperInvariant();
        var custTypeName = !string.IsNullOrWhiteSpace(input.CustomerTypeName)
            ? input.CustomerTypeName.Trim()
            : custType == "TOCHUC" ? "Tổ chức" : "Cá nhân";

        entity.CustomerCode = code;
        entity.CustomerName = custName;
        entity.CustomerNameEn = input.CustomerNameEn?.Trim();
        entity.CustomerType = custType;
        entity.CustomerTypeName = custTypeName;
        entity.CustomerGrpCode = input.CustomerGrpCode?.Trim();
        entity.CustomerGrpName = string.IsNullOrWhiteSpace(input.CustomerGrpName) ? input.CustomerGrpCode?.Trim() : input.CustomerGrpName.Trim();
        entity.CustomerSourceCode = input.CustomerSourceCode?.Trim();
        entity.CustomerSourceNameActual = string.IsNullOrWhiteSpace(input.CustomerSourceNameActual) ? input.CustomerSourceCode?.Trim() : input.CustomerSourceNameActual.Trim();
        entity.CustomerGender = input.CustomerGender?.Trim();
        entity.CustomerDateOfBirth = input.CustomerDateOfBirth?.Trim();
        entity.CustomerPhoneNo = input.CustomerPhoneNo?.Trim();
        entity.CustomerMobilePhone = input.CustomerMobilePhone?.Trim();
        entity.CustomerEmail = input.CustomerEmail?.Trim();
        entity.CustomerAddress = input.CustomerAddress?.Trim();
        entity.ProvinceCode = input.ProvinceCode?.Trim();
        entity.ProvinceName = string.IsNullOrWhiteSpace(input.ProvinceName) ? input.ProvinceCode?.Trim() : input.ProvinceName.Trim();
        entity.DistrictCode = input.DistrictCode?.Trim();
        entity.DistrictName = string.IsNullOrWhiteSpace(input.DistrictName) ? input.DistrictCode?.Trim() : input.DistrictName.Trim();
        entity.WardCode = input.WardCode?.Trim();
        entity.WardName = string.IsNullOrWhiteSpace(input.WardName) ? input.WardCode?.Trim() : input.WardName.Trim();
        entity.AreaCode = input.AreaCode?.Trim();
        entity.AreaName = string.IsNullOrWhiteSpace(input.AreaName) ? input.AreaCode?.Trim() : input.AreaName.Trim();
        entity.GovIdType = input.GovIdType?.Trim();
        entity.GovIdTypeName = string.IsNullOrWhiteSpace(input.GovIdTypeName) ? input.GovIdType?.Trim() : input.GovIdTypeName.Trim();
        entity.GovIdCardNo = input.GovIdCardNo?.Trim();
        entity.GovIdCardDate = input.GovIdCardDate?.Trim();
        entity.GovIdCardPlace = input.GovIdCardPlace?.Trim();
        entity.Mst = string.IsNullOrWhiteSpace(input.Mst) ? input.TaxCode?.Trim() : input.Mst.Trim();
        entity.TaxCode = string.IsNullOrWhiteSpace(input.TaxCode) ? entity.Mst : input.TaxCode.Trim();
        entity.BankCode = input.BankCode?.Trim();
        entity.BankName = input.BankName?.Trim();
        entity.BankAccountNo = input.BankAccountNo?.Trim();
        entity.RepresentName = input.RepresentName?.Trim();
        entity.RepresentPosition = input.RepresentPosition?.Trim();
        entity.UserCodeOwner = string.IsNullOrWhiteSpace(input.UserCodeOwner) ? actor : input.UserCodeOwner.Trim();
        entity.ContactName = input.ContactName?.Trim();
        entity.ContactPhone = input.ContactPhone?.Trim();
        entity.ContactEmail = input.ContactEmail?.Trim();
        entity.Fax = input.Fax?.Trim();
        entity.Facebook = input.Facebook?.Trim();
        // Auto-default thông tin xuất hóa đơn theo Mst_Customer.js:145-166
        entity.InvoiceCustomerName = string.IsNullOrWhiteSpace(input.InvoiceCustomerName) ? entity.ContactName : input.InvoiceCustomerName.Trim();
        entity.InvoiceOrgName = string.IsNullOrWhiteSpace(input.InvoiceOrgName) ? entity.CustomerName : input.InvoiceOrgName.Trim();
        entity.InvoiceCustomerAddress = string.IsNullOrWhiteSpace(input.InvoiceCustomerAddress) ? entity.CustomerAddress : input.InvoiceCustomerAddress.Trim();
        entity.InvoiceEmailSend = string.IsNullOrWhiteSpace(input.InvoiceEmailSend) ? entity.ContactEmail : input.InvoiceEmailSend.Trim();
        entity.FlagDealer = input.FlagDealer;
        entity.FlagSupplier = input.FlagSupplier;
        entity.FlagShipper = input.FlagShipper;
        entity.FlagEndUser = input.FlagEndUser;
        entity.FlagBank = input.FlagBank;
        entity.FlagInsurrance = input.FlagInsurrance;
        entity.FlagActive = input.FlagActive;
        entity.Remark = input.Remark?.Trim();
        entity.ListOfCustDynamicFieldValue = input.ListOfCustDynamicFieldValue?.Trim();
        entity.UpdatedAt = now;
        entity.UpdatedBy = actor;
        entity.LogLuAt = now;
        entity.LogLuBy = actor;

        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<BizOpResult> SetCustomersActiveAsync(int[] ids, bool active, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn khách hàng nào.", "ErridnInventory.Mst_Customer_Update_Input_Mst_CustomerTblNotFound");
        var list = await db.Customers.Where(c => ids.Contains(c.Id)).ToListAsync();
        if (list.Count == 0)
            return new(false, "Không tìm thấy khách hàng.", "ErridnInventory.Mst_Customer_Update_Input_Mst_CustomerTblNotFound");
        var now = DateTime.Now;
        foreach (var c in list)
        {
            c.FlagActive = active;
            c.UpdatedAt = now; c.UpdatedBy = actor; c.LogLuAt = now; c.LogLuBy = actor;
        }
        await db.SaveChangesAsync();
        return new(true, active ? $"Đã kích hoạt {list.Count} khách hàng." : $"Đã ngừng hoạt động {list.Count} khách hàng.");
    }

    public async Task<BizOpResult> DeleteCustomersAsync(int[] ids, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn khách hàng để xóa.", "ErridnInventory.Mst_Customer_Delete_Input_Mst_CustomerTblNotFound");
        var list = await db.Customers.Where(c => ids.Contains(c.Id)).ToListAsync();
        if (list.Count == 0)
            return new(false, "Không tìm thấy khách hàng.", "ErridnInventory.Mst_Customer_Delete_Input_Mst_CustomerTblNotFound");

        foreach (var c in list)
        {
            var cu = c.CustomerCode.ToUpper();
            var inUse = await db.Docs.AnyAsync(d => d.CustomerCode != null && d.CustomerCode.ToUpper() == cu)
                || await db.InvReturnSups.AnyAsync(r => r.CustomerCode != null && r.CustomerCode.ToUpper() == cu)
                || await db.InvCusReturns.AnyAsync(r => r.CustomerCode != null && r.CustomerCode.ToUpper() == cu);
            if (inUse)
                return new(false, $"Khách hàng/NCC '{c.CustomerCode}' đã phát sinh chứng từ kho, không thể xóa.",
                    "ErridnInventory.Mst_Customer_Delete_Input_Mst_CustomerTblInvalid");
        }
        db.Customers.RemoveRange(list);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa {list.Count} khách hàng.");
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var trimmed = email.Trim();
            var addr = new MailAddress(trimmed);
            return addr.Address == trimmed && trimmed.Contains('.');
        }
        catch { return false; }
    }
}
