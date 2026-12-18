using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// SERVICE LAYER — TURBO-B WAVE 7 (12 MÀN HÌNH CANONICAL TỪ Z -> A)
// Tách file TurboBWave7* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

#region DTOs & Request Models

public sealed class PagedResultW7<T>
{
    public List<T> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; } = 1;
}

// Màn 1: TabXacThuc (InvF_InventoryOutQR)
public sealed class TabXacThucViewDto
{
    public string IF_InvOutNo { get; set; } = "";
    public string Status { get; set; } = "PENDING";
    public string ViewType { get; set; } = "edit";
    public List<string> OutDocCodes { get; set; } = [];
    public List<Product> Products { get; set; } = [];
    public List<InvFInventoryOutQR> Items { get; set; } = [];
}

public sealed class InvOutQrCreateReq
{
    public string IF_InvOutNo { get; set; } = "";
    public string QRCode { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string QRType { get; set; } = "TEM";
}

public sealed class InvOutQrPartialReq
{
    public string? ProductCode { get; set; }
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string? QRType { get; set; }
}

// Màn 2: ShowTonKhoPhanBo (Inv_InventoryBalance)
public sealed class TonKhoPhanBoRowDto
{
    public string InvCode { get; set; } = "";
    public decimal QtyTotalOK { get; set; }
    public decimal QtyAvailOK { get; set; }
    public decimal QtyOut { get; set; }
}

public sealed class TonKhoPhanBoViewDto
{
    public string IF_InvOutNo { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string InvBUPattern { get; set; } = "";
    public decimal RequestedQty { get; set; }
    public List<Product> Products { get; set; } = [];
    public List<string> OutDocCodes { get; set; } = [];
    public List<TonKhoPhanBoRowDto> Rows { get; set; } = [];
}

public sealed class SaveTonKhoPhanBoReq
{
    public string IF_InvOutNo { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string? ProductCodeBase { get; set; }
    public List<TonKhoPhanBoAllocInput> Allocations { get; set; } = [];
}

public sealed class TonKhoPhanBoAllocInput
{
    public string InvCode { get; set; } = "";
    public decimal QtyOut { get; set; }
}

// Màn 3 & 4: showInvCodeInActualCombo & showInvCodeInActual
public sealed class CusReturnInvActualLineDto
{
    public int LineId { get; set; }
    public string InvCodeInActual { get; set; } = "";
    public decimal Qty { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal UPSell { get; set; }
    public decimal QtyRoot { get; set; }
}

public sealed class CusReturnInvActualViewDto
{
    public string IF_InvCusReturnNo { get; set; } = "";
    public string IF_InvCusReturnStatus { get; set; } = "PENDING";
    public string ViewType { get; set; } = "edit";
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal TargetQty { get; set; }
    public string InvBUPattern { get; set; } = "";
    public bool IsCombo { get; set; }
    public List<InvCusReturn> Docs { get; set; } = [];
    public List<Product> Products { get; set; } = [];
    public List<MstInventory> Inventories { get; set; } = [];
    public List<CusReturnInvActualLineDto> Lines { get; set; } = [];
}

public sealed class SaveCusReturnInvActualReq
{
    public string IF_InvCusReturnNo { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public bool IsCombo { get; set; }
    public List<CusReturnInvActualInput> Locations { get; set; } = [];
}

public sealed class CusReturnInvActualInput
{
    public string InvCodeInActual { get; set; } = "";
    public decimal Qty { get; set; }
    public string? UnitCode { get; set; }
    public string? Remark { get; set; }
}

public sealed class CusReturnInvActualPartialReq
{
    public string? InvCodeInActual { get; set; }
    public decimal? Qty { get; set; }
    public string? Remark { get; set; }
}

// Màn 5: Notification/Setting
public sealed class NotificationSettingViewDto
{
    public NotificationSettingEntity Setting { get; set; } = new();
    public List<NotificationSettingItemEntity> SystemItems { get; set; } = [];
    public List<NotificationSettingItemEntity> SolutionItems { get; set; } = [];
}

public sealed class SaveNotificationSettingReq
{
    public string? UserCode { get; set; }
    public string? NetworkId { get; set; }
    public bool? Sound { get; set; }
    public bool? Popup { get; set; }
    public List<NotificationSettingItemInput>? Items { get; set; }
}

public sealed class NotificationSettingItemInput
{
    public string SolutionCode { get; set; } = "";
    public string? SolutionName { get; set; }
    public string TypeCode { get; set; } = "";
    public string? Description { get; set; }
    public bool Enable { get; set; }
}

// Màn 6: InvF_InventoryCusReturn/SearchProductInOrder
public sealed class ProductInOrderRowDto
{
    public string ProductCode { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string RefNo { get; set; } = "";
    public string RefType { get; set; } = "";
    public string? CustomerCode { get; set; }
    public decimal UPBuy { get; set; }
    public decimal QtyOrder { get; set; }
    public decimal QtyOut { get; set; }
    public decimal QtyReturnRemain { get; set; }
    public string InvCodeSuggest { get; set; } = "";
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public bool FlagCombo { get; set; }
}

// Màn 7: InvFInventoryReturnSup/SearchProductInInvIn
public sealed class ProductInInvInRowDto
{
    public string IF_InvInNo { get; set; } = "";
    public string? CustomerCode { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal UPIn { get; set; }
    public decimal Qty { get; set; }
    public decimal QtyReturn { get; set; }
    public decimal ValConvert { get; set; } = 1m;
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
}

// Màn 8: InvFInvAudit/SearchProduct
public sealed class AuditSearchProductRowDto
{
    public int ProductId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string? ProductGrpCode { get; set; }
    public string UnitCode { get; set; } = "";
    public decimal QtyTotalOK { get; set; }
    public string InvCodeMax { get; set; } = "";
    public decimal CostPrice { get; set; }
}

// Màn 12: RptSv_Rpt_InvoiceSummary_01
public sealed class InvoiceSummaryDashboardDto
{
    public PagedResultW7<RptSvRptInvoiceSummary01> Paged { get; set; } = new();
    public string FromDate { get; set; } = "";
    public string ToDate { get; set; } = "";
    public string? MstFilter { get; set; }
    public string? InvoiceTypeFilter { get; set; }
    public int TotalIssuedSum { get; set; }
    public int TotalUsedSum { get; set; }
    public int TotalDelSum { get; set; }
}

public sealed class InvoiceSummarySaveReq
{
    public string Month { get; set; } = "";
    public string MST { get; set; } = "";
    public string FormNo { get; set; } = "";
    public string Sign { get; set; } = "";
    public string InvoiceType { get; set; } = "01GTKT";
    public string? NNTFullName { get; set; }
    public string? NNTAddress { get; set; }
    public int StartInvoiceNo { get; set; } = 1;
    public int EndInvoiceNo { get; set; } = 100;
    public int InvoiceNoFrom { get; set; } = 1;
    public int InvoiceNoTo { get; set; } = 10;
    public int TotalUsed { get; set; }
    public int TotalDel { get; set; }
    public string? ListInvoiceNoDel { get; set; }
}

public sealed class InvoiceSummaryPartialReq
{
    public string? InvoiceType { get; set; }
    public string? NNTFullName { get; set; }
    public string? NNTAddress { get; set; }
    public int? InvoiceNoFrom { get; set; }
    public int? InvoiceNoTo { get; set; }
    public int? TotalUsed { get; set; }
    public int? TotalDel { get; set; }
    public string? ListInvoiceNoDel { get; set; }
}

#endregion

public interface ITurboBWave7Service
{
    // Màn 1: InvF_InventoryOut/TabXacThuc
    Task<TabXacThucViewDto> GetTabXacThucAsync(string? ifInvOutNo, string? qrCode, string? productCode);
    Task<InvFInventoryOutQR> AddInvOutQrAsync(InvOutQrCreateReq req, string actor);
    Task<InvFInventoryOutQR> UpdateInvOutQrPartialAsync(int id, InvOutQrPartialReq req, string actor);
    Task DeleteInvOutQrAsync(int id);

    // Màn 2: ModalCommon/ShowTonKhoPhanBo
    Task<TonKhoPhanBoViewDto> GetTonKhoPhanBoAsync(string? ifInvOutNo, string? productCode, string? productCodeBase, string? invBUPattern, decimal? qty);
    Task<TonKhoPhanBoViewDto> SaveTonKhoPhanBoAsync(SaveTonKhoPhanBoReq req, string actor);

    // Màn 3 & 4: InvF_InventoryCusReturn/showInvCodeInActualCombo & showInvCodeInActual
    Task<CusReturnInvActualViewDto> GetCusReturnInvActualAsync(string? ifInvCusReturnNo, string? productCode, string? invBUPattern, bool isCombo);
    Task<CusReturnInvActualViewDto> SaveCusReturnInvActualAsync(SaveCusReturnInvActualReq req, string actor);
    Task<CusReturnInvActualLineDto> UpdateCusReturnInvActualLinePartialAsync(int lineId, CusReturnInvActualPartialReq req, string actor);

    // Màn 5: Notification/Setting
    Task<NotificationSettingViewDto> GetNotificationSettingAsync(string? userCode);
    Task<NotificationSettingViewDto> SaveNotificationSettingAsync(SaveNotificationSettingReq req, string actor, bool isPartial = false);

    // Màn 6: InvF_InventoryCusReturn/SearchProductInOrder
    Task<PagedResultW7<ProductInOrderRowDto>> SearchProductInOrderAsync(string? customerCode, string? refNo, string? refType, string? productCode, string? productName, string? invCode, int page = 1, int recordCount = 10);
    Task<int> AddOrderProductsToCusReturnAsync(string ifInvCusReturnNo, List<string> productCodes, string actor);

    // Màn 7: InvFInventoryReturnSup/SearchProductInInvIn
    Task<PagedResultW7<ProductInInvInRowDto>> SearchProductInInvInAsync(string? customerCode, string? ifInvInNo, string? productCode, string? productName, int page = 1, int recordCount = 10);
    Task<int> AddInvInProductsToReturnSupAsync(string ifInvReturnSupNo, List<string> productCodes, string actor);

    // Màn 8: InvFInvAudit/SearchProduct
    Task<PagedResultW7<AuditSearchProductRowDto>> SearchAuditProductsAsync(string? productCode, string? productGroup, string? invBUPattern, int page = 1, int recordCount = 10);
    Task<int> AddProductsToAuditAsync(string ifInvAudNo, List<string> productCodes, string actor);

    // Màn 9: InvF_InventoryCusReturn/SearchInvInType
    Task<PagedResultW7<MstInvInType>> SearchInvInTypesAsync(string? txtSearch, int page = 1, int recordCount = 10);
    Task<InvCusReturn> ApplyInvInTypeToCusReturnAsync(string ifInvCusReturnNo, string invInType, string actor);

    // Màn 10: InvF_InventoryCusReturn/SearchInventoryIn
    Task<PagedResultW7<MstInventory>> SearchInventoriesInAsync(string? txtSearch, int page = 1, int recordCount = 10);
    Task<InvCusReturn> ApplyInventoryToCusReturnAsync(string ifInvCusReturnNo, string invCodeIn, string actor);

    // Màn 11: InvF_InventoryCusReturn/SearchCustomer
    Task<PagedResultW7<Customer>> SearchCustomersAsync(string? txtSearch, int page = 1, int recordCount = 10);
    Task<InvCusReturn> ApplyCustomerToCusReturnAsync(string ifInvCusReturnNo, string customerCode, string actor);

    // Màn 12: Report/RptSv_Rpt_InvoiceSummary_01
    Task<InvoiceSummaryDashboardDto> GetInvoiceSummaryReportAsync(string? fromDate, string? toDate, string? mst, string? invoiceType, int page = 1, int pageSize = 20);
    Task<RptSvRptInvoiceSummary01> SaveInvoiceSummaryAsync(InvoiceSummarySaveReq req, string actor);
    Task<RptSvRptInvoiceSummary01> UpdateInvoiceSummaryPartialAsync(int id, InvoiceSummaryPartialReq req, string actor);
}

public sealed class TurboBWave7Service(AppDbContext db, ITenantContext tenant) : ITurboBWave7Service
{
    private static string LikePat(string q) => $"%{q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";

    private static PagedResultW7<T> Paginate<T>(IReadOnlyList<T> all, int page, int recordCount)
    {
        var safeSize = Math.Clamp(recordCount, 1, 200);
        var total = all.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page, 1, totalPages);
        return new PagedResultW7<T>
        {
            Items = all.Skip((safePage - 1) * safeSize).Take(safeSize).ToList(),
            Page = safePage,
            PageSize = safeSize,
            TotalCount = total,
            TotalPages = totalPages
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 1: InvF_InventoryOut/TabXacThuc (InvF_InventoryOutQR)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<TabXacThucViewDto> GetTabXacThucAsync(string? ifInvOutNo, string? qrCode, string? productCode)
    {
        var outDocs = await db.Docs.AsNoTracking()
            .Where(d => d.Type == DocType.Out)
            .OrderByDescending(d => d.Id)
            .ToListAsync();
        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync();

        var docNo = !string.IsNullOrWhiteSpace(ifInvOutNo)
            ? ifInvOutNo.Trim()
            : outDocs.FirstOrDefault(d => d.Status == DocStatus.Draft)?.Code ?? outDocs.FirstOrDefault()?.Code ?? "";

        var targetDoc = outDocs.FirstOrDefault(d => d.Code == docNo);
        var query = db.InvFInventoryOutQRs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(docNo))
        {
            query = query.Where(q => q.IF_InvOutNo == docNo);
        }
        if (!string.IsNullOrWhiteSpace(qrCode))
        {
            var pat = LikePat(qrCode);
            query = query.Where(q => EF.Functions.Like(q.QRCode, pat, "\\")
                                  || (q.BoxNo != null && EF.Functions.Like(q.BoxNo, pat, "\\"))
                                  || (q.CanNo != null && EF.Functions.Like(q.CanNo, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pc = productCode.Trim();
            query = query.Where(q => q.ProductCode == pc);
        }

        var items = await query.AsNoTracking().OrderByDescending(q => q.Id).ToListAsync();
        var status = targetDoc == null ? "PENDING"
            : targetDoc.Status == DocStatus.Posted ? "APPROVE"
            : targetDoc.Status == DocStatus.Cancelled ? "CANCEL"
            : "PENDING";

        return new TabXacThucViewDto
        {
            IF_InvOutNo = docNo,
            Status = status,
            ViewType = status == "PENDING" ? "edit" : "detail",
            OutDocCodes = outDocs.Select(d => d.Code).ToList(),
            Products = products,
            Items = items
        };
    }

    public async Task<InvFInventoryOutQR> AddInvOutQrAsync(InvOutQrCreateReq req, string actor)
    {
        var docNo = (req.IF_InvOutNo ?? "").Trim();
        if (string.IsNullOrEmpty(docNo))
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, "Số phiếu xuất kho không được trống.");

        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == docNo && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{docNo}'.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu xuất '{docNo}' không ở trạng thái PENDING.");

        var qr = (req.QRCode ?? "").Trim();
        if (string.IsNullOrEmpty(qr))
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InventoryOutQRNotFound, "Mã tra cứu QRCode không được trống.");

        var qrType = string.IsNullOrWhiteSpace(req.QRType) ? "TEM" : req.QRType.Trim().ToUpperInvariant();
        if (qrType is not ("TEM" or "BOX" or "CARTON"))
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InventoryOutQRTbl_InvalidQRType, $"Loại mã QR '{qrType}' không hợp lệ (TEM/BOX/CARTON).");

        var pCode = (req.ProductCode ?? "").Trim();
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");
        if (!prod.FlagActive)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{prod.Code}' đang ngừng hoạt động.");

        if (await db.InvFInventoryOutQRs.AnyAsync(q => q.IF_InvOutNo == docNo && q.QRCode == qr))
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, $"Mã QR '{qr}' đã tồn tại trên phiếu '{docNo}'.");

        var entity = new InvFInventoryOutQR
        {
            OrgId = tenant.OrgId,
            IF_InvOutNo = docNo,
            QRCode = qr,
            NetworkID = "NET-HTC-01",
            ProductCode = prod.Code,
            BoxNo = string.IsNullOrWhiteSpace(req.BoxNo) ? null : req.BoxNo.Trim(),
            CanNo = string.IsNullOrWhiteSpace(req.CanNo) ? null : req.CanNo.Trim(),
            QRType = qrType,
            mp_ProductCodeUser = prod.ProductCodeUser ?? prod.Code,
            mp_ProductName = prod.Name,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.InvFInventoryOutQRs.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<InvFInventoryOutQR> UpdateInvOutQrPartialAsync(int id, InvOutQrPartialReq req, string actor)
    {
        var cur = await db.InvFInventoryOutQRs.FirstOrDefaultAsync(q => q.Id == id)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InventoryOutQRNotFound, $"Không tìm thấy dòng QR #{id}.");

        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == cur.IF_InvOutNo && d.Type == DocType.Out);
        if (doc != null && doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu xuất '{cur.IF_InvOutNo}' không ở trạng thái PENDING.");

        if (req.QRType != null)
        {
            var qrType = req.QRType.Trim().ToUpperInvariant();
            if (qrType is not ("TEM" or "BOX" or "CARTON"))
                throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InventoryOutQRTbl_InvalidQRType, $"Loại mã QR '{qrType}' không hợp lệ (TEM/BOX/CARTON).");
            cur.QRType = qrType;
        }
        if (req.ProductCode != null)
        {
            var pCode = req.ProductCode.Trim();
            var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
                ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");
            if (!prod.FlagActive)
                throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{prod.Code}' đang ngừng hoạt động.");
            cur.ProductCode = prod.Code;
            cur.mp_ProductCodeUser = prod.ProductCodeUser ?? prod.Code;
            cur.mp_ProductName = prod.Name;
        }
        if (req.BoxNo != null) cur.BoxNo = string.IsNullOrWhiteSpace(req.BoxNo) ? null : req.BoxNo.Trim();
        if (req.CanNo != null) cur.CanNo = string.IsNullOrWhiteSpace(req.CanNo) ? null : req.CanNo.Trim();

        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task DeleteInvOutQrAsync(int id)
    {
        var cur = await db.InvFInventoryOutQRs.FirstOrDefaultAsync(q => q.Id == id)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InventoryOutQRNotFound, $"Không tìm thấy dòng QR #{id}.");

        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == cur.IF_InvOutNo && d.Type == DocType.Out);
        if (doc != null && doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu xuất '{cur.IF_InvOutNo}' không ở trạng thái PENDING.");

        db.InvFInventoryOutQRs.Remove(cur);
        await db.SaveChangesAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 2: ModalCommon/ShowTonKhoPhanBo (Inv_InventoryBalance)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<TonKhoPhanBoViewDto> GetTonKhoPhanBoAsync(string? ifInvOutNo, string? productCode, string? productCodeBase, string? invBUPattern, decimal? qty)
    {
        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync();
        var outDocs = await db.Docs.AsNoTracking().Where(d => d.Type == DocType.Out).OrderByDescending(d => d.Id).Select(d => d.Code).ToListAsync();

        var pKey = !string.IsNullOrWhiteSpace(productCode) ? productCode.Trim()
            : !string.IsNullOrWhiteSpace(productCodeBase) ? productCodeBase.Trim()
            : products.FirstOrDefault()?.Code ?? "";
        var prod = products.FirstOrDefault(p => p.Code == pKey || p.ProductCodeBase == pKey || p.ProductCodeUser == pKey);
        var baseCode = !string.IsNullOrWhiteSpace(productCodeBase) ? productCodeBase.Trim() : (prod?.ProductCodeBase ?? prod?.Code ?? pKey);
        var docNo = !string.IsNullOrWhiteSpace(ifInvOutNo) ? ifInvOutNo.Trim() : (outDocs.FirstOrDefault() ?? "");

        var rows = await BuildBalanceRowsAsync(prod, baseCode, docNo, invBUPattern);

        return new TonKhoPhanBoViewDto
        {
            IF_InvOutNo = docNo,
            ProductCode = prod?.Code ?? pKey,
            ProductCodeBase = baseCode,
            ProductCodeUser = prod?.ProductCodeUser ?? pKey,
            ProductName = prod?.Name ?? pKey,
            InvBUPattern = invBUPattern?.Trim() ?? "",
            RequestedQty = qty ?? 0m,
            Products = products,
            OutDocCodes = outDocs,
            Rows = rows
        };
    }

    private async Task<List<TonKhoPhanBoRowDto>> BuildBalanceRowsAsync(Product? prod, string baseCode, string docNo, string? invBUPattern)
    {
        if (prod == null) return [];

        var valConvert = prod.ValConvert > 0 ? prod.ValConvert : 1m;

        // Lọc danh sách vị trí kho theo InvBUPattern nếu có
        var invQuery = db.MstInventories.AsNoTracking().Where(i => i.FlagActive);
        var hasPattern = !string.IsNullOrWhiteSpace(invBUPattern);
        if (hasPattern)
        {
            var pat = LikePat(invBUPattern!);
            invQuery = invQuery.Where(i => i.InvBuPattern != null && EF.Functions.Like(i.InvBuPattern, pat, "\\"));
        }
        var allowedInvs = await invQuery.Select(i => i.InvCode).ToListAsync();
        if (hasPattern && allowedInvs.Count == 0) return [];
        var allowedSet = hasPattern ? new HashSet<string>(allowedInvs, StringComparer.OrdinalIgnoreCase) : null;

        // Tra tồn theo chính Product lẫn ProductCodeBase (SP L2PRD quy đổi qua ValConvert)
        var effectiveBase = !string.IsNullOrWhiteSpace(baseCode) ? baseCode : (prod.ProductCodeBase ?? prod.Code);
        var baseProd = !string.Equals(effectiveBase, prod.Code, StringComparison.OrdinalIgnoreCase)
            ? await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Code == effectiveBase)
            : null;
        var targetProdId = prod.Id;

        var byLoc = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var usedBase = false;
        var lots = await db.InvBalanceLots.AsNoTracking()
            .Where(l => l.ProductId == targetProdId && l.QtyTotalOk > 0)
            .ToListAsync();
        if (lots.Count == 0 && baseProd != null)
        {
            lots = await db.InvBalanceLots.AsNoTracking()
                .Where(l => l.ProductId == baseProd.Id && l.QtyTotalOk > 0)
                .ToListAsync();
            usedBase = lots.Count > 0;
        }
        foreach (var l in lots)
        {
            if (allowedSet != null && !allowedSet.Contains(l.InvCode)) continue;
            byLoc[l.InvCode] = byLoc.GetValueOrDefault(l.InvCode) + l.QtyTotalOk;
        }

        if (byLoc.Count == 0)
        {
            var postedLines = await db.DocLines.AsNoTracking()
                .Include(l => l.Doc)
                .Where(l => l.ProductId == targetProdId && l.Doc != null && l.Doc.Status == DocStatus.Posted)
                .ToListAsync();
            if (postedLines.Count == 0 && baseProd != null)
            {
                postedLines = await db.DocLines.AsNoTracking()
                    .Include(l => l.Doc)
                    .Where(l => l.ProductId == baseProd.Id && l.Doc != null && l.Doc.Status == DocStatus.Posted)
                    .ToListAsync();
                usedBase = postedLines.Count > 0;
            }
            foreach (var l in postedLines)
            {
                var loc = string.IsNullOrWhiteSpace(l.ActualLocation) ? "KHO-HN-A1" : l.ActualLocation!;
                if (allowedSet != null && !allowedSet.Contains(loc)) continue;
                var delta = l.Doc.Type == DocType.In ? (decimal)l.Quantity : l.Doc.Type == DocType.Out ? -(decimal)l.Quantity : 0m;
                byLoc[loc] = byLoc.GetValueOrDefault(loc) + delta;
            }
        }

        var existingAllocs = string.IsNullOrWhiteSpace(docNo)
            ? new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            : (await db.InvInventoryBalanceAllocs.AsNoTracking()
                .Where(a => a.IF_InvOutNo == docNo && a.ProductCode == prod.Code)
                .ToListAsync())
              .ToDictionary(a => a.InvCode, a => a.QtyOut, StringComparer.OrdinalIgnoreCase);

        var result = new List<TonKhoPhanBoRowDto>();
        foreach (var kv in byLoc.Where(k => k.Value > 0).OrderByDescending(k => k.Value))
        {
            var converted = usedBase ? Math.Round(kv.Value / valConvert, 2) : kv.Value;
            result.Add(new TonKhoPhanBoRowDto
            {
                InvCode = kv.Key,
                QtyTotalOK = converted,
                QtyAvailOK = converted,
                QtyOut = existingAllocs.TryGetValue(kv.Key, out var qOut) ? qOut : 0m
            });
        }
        return result;
    }

    public async Task<TonKhoPhanBoViewDto> SaveTonKhoPhanBoAsync(SaveTonKhoPhanBoReq req, string actor)
    {
        var docNo = (req.IF_InvOutNo ?? "").Trim();
        var pCode = (req.ProductCode ?? "").Trim();
        if (string.IsNullOrEmpty(docNo))
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, "Số phiếu xuất kho không được trống.");

        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == docNo && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{docNo}'.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu xuất '{docNo}' không ở trạng thái PENDING.");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");

        var currentRows = await BuildBalanceRowsAsync(prod, req.ProductCodeBase ?? prod.Code, docNo, null);
        if (currentRows.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.Inv_InventoryBalance_GetByInvProductX_Inv_InventoryBalanceTblNotFound, $"Không có tồn kho khả dụng cho hàng hóa '{prod.Code}'.");

        var balMap = currentRows.ToDictionary(r => r.InvCode, r => r.QtyTotalOK, StringComparer.OrdinalIgnoreCase);
        var cleanAllocs = (req.Allocations ?? []).Where(a => !string.IsNullOrWhiteSpace(a.InvCode)).ToList();
        if (cleanAllocs.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, "Danh sách phân bổ tồn kho không được trống.");

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            foreach (var a in cleanAllocs)
            {
                var loc = a.InvCode.Trim();
                if (a.QtyOut < 0)
                    throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, $"Số lượng xuất tại '{loc}' không được âm.");
                if (!balMap.TryGetValue(loc, out var avail))
                    throw new SkycicBizException(Wave7ErrorCodes.Inv_InventoryBalance_GetByInvProductX_Inv_InventoryBalanceTblNotFound, $"Vị trí '{loc}' không có tồn kho của '{prod.Code}'.");
                if (a.QtyOut > avail)
                    throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, $"Số lượng phân bổ xuất ({a.QtyOut}) vượt tồn khả dụng ({avail}) tại '{loc}'.");
            }

            // Scoped=true: chỉ xóa phân bổ thuộc (docNo, prod.Code)
            var olds = await db.InvInventoryBalanceAllocs
                .Where(x => x.IF_InvOutNo == docNo && x.ProductCode == prod.Code)
                .ToListAsync();
            db.InvInventoryBalanceAllocs.RemoveRange(olds);

            foreach (var a in cleanAllocs.Where(x => x.QtyOut > 0))
            {
                var loc = a.InvCode.Trim();
                var avail = balMap[loc];
                db.InvInventoryBalanceAllocs.Add(new InvInventoryBalanceAlloc
                {
                    OrgId = tenant.OrgId,
                    IF_InvOutNo = docNo,
                    ProductCode = prod.Code,
                    ProductCodeBase = req.ProductCodeBase ?? prod.ProductCodeBase ?? prod.Code,
                    InvCode = loc,
                    QtyTotalOK = avail,
                    QtyAvailOK = avail,
                    QtyOut = a.QtyOut,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = actor
                });
            }

            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return await GetTonKhoPhanBoAsync(docNo, prod.Code, req.ProductCodeBase, null, null);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 3 & 4: showInvCodeInActualCombo & showInvCodeInActual
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<CusReturnInvActualViewDto> GetCusReturnInvActualAsync(string? ifInvCusReturnNo, string? productCode, string? invBUPattern, bool isCombo)
    {
        var docs = await db.InvCusReturns.AsNoTracking().OrderByDescending(d => d.Id).ToListAsync();
        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync();

        var docNo = !string.IsNullOrWhiteSpace(ifInvCusReturnNo)
            ? ifInvCusReturnNo.Trim()
            : docs.FirstOrDefault(d => d.Status == InvFormStatus.Pending)?.Code ?? docs.FirstOrDefault()?.Code ?? "";
        var doc = docs.FirstOrDefault(d => d.Code == docNo);

        var invQuery = db.MstInventories.AsNoTracking().Where(i => i.FlagActive);
        if (!string.IsNullOrWhiteSpace(invBUPattern))
        {
            var pat = LikePat(invBUPattern);
            invQuery = invQuery.Where(i => i.InvBuPattern != null && EF.Functions.Like(i.InvBuPattern, pat, "\\"));
        }
        var inventories = await invQuery.AsNoTracking().OrderBy(i => i.InvCode).ToListAsync();

        var pKey = !string.IsNullOrWhiteSpace(productCode)
            ? productCode.Trim()
            : (isCombo ? products.FirstOrDefault(p => p.ProductType == "COMBO")?.Code : null) ?? products.FirstOrDefault()?.Code ?? "";
        var prod = products.FirstOrDefault(p => p.Code == pKey || p.ProductCodeUser == pKey);

        var lines = new List<CusReturnInvActualLineDto>();
        if (doc != null && prod != null)
        {
            var dbLines = await db.InvCusReturnLines.AsNoTracking()
                .Include(l => l.Product)
                .Where(l => l.CusReturnId == doc.Id && l.ProductId == prod.Id)
                .OrderBy(l => l.Id)
                .ToListAsync();
            lines = dbLines.Select(l => new CusReturnInvActualLineDto
            {
                LineId = l.Id,
                InvCodeInActual = l.ActualLocation ?? "",
                Qty = l.Qty,
                ProductCode = l.Product.Code,
                ProductCodeRoot = l.ProductCodeRoot ?? l.Product.ProductCodeRoot ?? l.Product.Code,
                ProductCodeUser = l.Product.ProductCodeUser ?? l.Product.Code,
                ProductName = l.Product.Name,
                UnitCode = l.UnitCode ?? l.Product.Uom,
                UPSell = l.UpCusReturn,
                QtyRoot = l.Qty
            }).ToList();
        }

        var status = doc == null ? "PENDING" : doc.Status.ToString().ToUpperInvariant();
        return new CusReturnInvActualViewDto
        {
            IF_InvCusReturnNo = docNo,
            IF_InvCusReturnStatus = status,
            ViewType = status == "PENDING" ? "edit" : "detail",
            ProductCode = prod?.Code ?? pKey,
            ProductName = prod != null ? $"{prod.ProductCodeUser ?? prod.Code} - {prod.Name}" : pKey,
            TargetQty = lines.Sum(l => l.Qty),
            InvBUPattern = invBUPattern?.Trim() ?? "",
            IsCombo = isCombo,
            Docs = docs,
            Products = products,
            Inventories = inventories,
            Lines = lines
        };
    }

    public async Task<CusReturnInvActualViewDto> SaveCusReturnInvActualAsync(SaveCusReturnInvActualReq req, string actor)
    {
        var docNo = (req.IF_InvCusReturnNo ?? "").Trim();
        if (string.IsNullOrEmpty(docNo))
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, "Số phiếu KH trả hàng không được trống.");

        var doc = await db.InvCusReturns.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{docNo}'.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");

        var pCode = (req.ProductCode ?? "").Trim();
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");
        if (!prod.FlagActive)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound, $"Hàng hóa '{prod.Code}' đang ngừng hoạt động.");

        var locs = req.Locations ?? [];
        if (locs.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, "Danh sách vị trí nhập thực tế không được trống.");

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var seenLocs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in locs)
            {
                var invCode = (l.InvCodeInActual ?? "").Trim();
                if (string.IsNullOrEmpty(invCode))
                    throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, "Mã vị trí nhập thực tế không được trống.");
                if (!seenLocs.Add(invCode))
                    throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, $"Không thể chọn trùng vị trí '{invCode}'.");
                var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == invCode)
                    ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, $"Không tìm thấy vị trí kho '{invCode}'.");
                if (!inv.FlagActive)
                    throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualFlagActiveNotMath, $"Vị trí kho '{invCode}' đang ngừng hoạt động.");
                if (l.Qty <= 0)
                    throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, $"Số lượng tại vị trí '{invCode}' phải > 0.");
            }

            // Scoped=true: chỉ thay thế các dòng của đúng (doc.Id, prod.Id)
            var olds = await db.InvCusReturnLines.Where(x => x.CusReturnId == doc.Id && x.ProductId == prod.Id).ToListAsync();
            db.InvCusReturnLines.RemoveRange(olds);

            foreach (var l in locs)
            {
                var unitPrice = prod.SalePrice;
                var val = l.Qty * unitPrice;
                var vat = Math.Round(val * prod.VatRate / 100m, 2);
                db.InvCusReturnLines.Add(new InvCusReturnLine
                {
                    OrgId = tenant.OrgId,
                    CusReturnId = doc.Id,
                    ProductId = prod.Id,
                    ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                    ActualLocation = l.InvCodeInActual.Trim(),
                    Qty = l.Qty,
                    UnitCode = string.IsNullOrWhiteSpace(l.UnitCode) ? prod.Uom : l.UnitCode.Trim(),
                    UpCusReturn = unitPrice,
                    VatRateCode = prod.VatRateCode ?? "VAT10",
                    VatRate = prod.VatRate,
                    ValCusReturn = val,
                    ValVat = vat,
                    ValCusReturnAfterDesc = val + vat,
                    StatusDtl = "PENDING",
                    Remark = l.Remark?.Trim(),
                    FlagLot = prod.FlagLot,
                    FlagSerial = prod.FlagSerial,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = actor
                });
            }

            await db.SaveChangesAsync();

            var allLines = await db.InvCusReturnLines.AsNoTracking().Where(x => x.CusReturnId == doc.Id).ToListAsync();
            doc.TotalValCusReturn = allLines.Sum(x => x.ValCusReturn);
            doc.TotalValCusReturnDesc = allLines.Sum(x => x.ValCusReturnDesc);
            doc.TotalValVat = allLines.Sum(x => x.ValVat);
            doc.TotalValCusReturnAfterDesc = allLines.Sum(x => x.ValCusReturnAfterDesc);
            doc.UpdatedAt = DateTime.UtcNow;
            doc.UpdatedBy = actor;
            await db.SaveChangesAsync();

            if (tx != null) await tx.CommitAsync();
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return await GetCusReturnInvActualAsync(doc.Code, prod.Code, null, req.IsCombo);
    }

    public async Task<CusReturnInvActualLineDto> UpdateCusReturnInvActualLinePartialAsync(int lineId, CusReturnInvActualPartialReq req, string actor)
    {
        var line = await db.InvCusReturnLines.Include(l => l.CusReturn).Include(l => l.Product)
            .FirstOrDefaultAsync(l => l.Id == lineId)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy dòng chi tiết #{lineId}.");

        if (line.CusReturn.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{line.CusReturn.Code}' không ở trạng thái PENDING.");

        if (req.InvCodeInActual != null)
        {
            var invCode = req.InvCodeInActual.Trim();
            var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == invCode)
                ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, $"Không tìm thấy vị trí kho '{invCode}'.");
            if (!inv.FlagActive)
                throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualFlagActiveNotMath, $"Vị trí kho '{invCode}' đang ngừng hoạt động.");
            var dupSibling = await db.InvCusReturnLines.AnyAsync(l =>
                l.CusReturnId == line.CusReturnId && l.ProductId == line.ProductId && l.Id != line.Id && l.ActualLocation == invCode);
            if (dupSibling)
                throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, $"Vị trí nhập '{invCode}' đã tồn tại trên dòng khác của cùng hàng hóa.");
            line.ActualLocation = invCode;
        }
        if (req.Qty.HasValue)
        {
            if (req.Qty.Value <= 0)
                throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, "Số lượng phải > 0.");
            line.Qty = req.Qty.Value;
            line.ValCusReturn = line.Qty * (line.UpCusReturn - line.UpCusReturnDesc);
            line.ValVat = Math.Round(line.ValCusReturn * line.VatRate / 100m, 2);
            line.ValCusReturnAfterDesc = line.ValCusReturn + line.ValVat;
        }
        if (req.Remark != null) line.Remark = req.Remark.Trim();
        line.LogLuAt = DateTime.UtcNow;
        line.LogLuBy = actor;

        await db.SaveChangesAsync();

        var allHeaderLines = await db.InvCusReturnLines.AsNoTracking().Where(x => x.CusReturnId == line.CusReturnId).ToListAsync();
        line.CusReturn.TotalValCusReturn = allHeaderLines.Sum(x => x.ValCusReturn);
        line.CusReturn.TotalValCusReturnDesc = allHeaderLines.Sum(x => x.ValCusReturnDesc);
        line.CusReturn.TotalValVat = allHeaderLines.Sum(x => x.ValVat);
        line.CusReturn.TotalValCusReturnAfterDesc = allHeaderLines.Sum(x => x.ValCusReturnAfterDesc);
        line.CusReturn.UpdatedAt = DateTime.UtcNow;
        line.CusReturn.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new CusReturnInvActualLineDto
        {
            LineId = line.Id,
            InvCodeInActual = line.ActualLocation ?? "",
            Qty = line.Qty,
            ProductCode = line.Product.Code,
            ProductCodeRoot = line.ProductCodeRoot ?? line.Product.Code,
            ProductCodeUser = line.Product.ProductCodeUser ?? line.Product.Code,
            ProductName = line.Product.Name,
            UnitCode = line.UnitCode ?? line.Product.Uom,
            UPSell = line.UpCusReturn,
            QtyRoot = line.Qty
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 5: Notification/Setting
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<NotificationSettingViewDto> GetNotificationSettingAsync(string? userCode)
    {
        var uc = string.IsNullOrWhiteSpace(userCode) ? "seed" : userCode.Trim();
        var setting = await db.NotificationSettings.Include(s => s.Items).FirstOrDefaultAsync(s => s.UserCode == uc);

        if (setting == null)
        {
            return new NotificationSettingViewDto
            {
                Setting = new NotificationSettingEntity { UserCode = uc, NetworkId = "NET-HTC-01", Sound = true, Popup = true }
            };
        }

        // Khớp NotificationController.Setting (Website): loại bỏ CUSTOMERCENTER/PRODUCTCENTER và tách System vs Solution
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CUSTOMERCENTER", "CUSCENTER", "PRODUCTCENTER", "PRDCENTER"
        };
        var visible = setting.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.SolutionCode) && !excluded.Contains(i.SolutionCode))
            .OrderBy(i => i.Id)
            .ToList();

        return new NotificationSettingViewDto
        {
            Setting = setting,
            SystemItems = visible.Where(i => string.Equals(i.SolutionCode, "System", StringComparison.OrdinalIgnoreCase)).ToList(),
            SolutionItems = visible.Where(i => !string.Equals(i.SolutionCode, "System", StringComparison.OrdinalIgnoreCase)).ToList()
        };
    }

    public async Task<NotificationSettingViewDto> SaveNotificationSettingAsync(SaveNotificationSettingReq req, string actor, bool isPartial = false)
    {
        var uc = (req.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            throw new SkycicBizException(Wave7ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, "Mã người dùng không được trống.");

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var setting = await db.NotificationSettings.Include(s => s.Items).FirstOrDefaultAsync(s => s.UserCode == uc);
            if (setting == null)
            {
                setting = new NotificationSettingEntity
                {
                    OrgId = tenant.OrgId,
                    NetworkId = string.IsNullOrWhiteSpace(req.NetworkId) ? "NET-HTC-01" : req.NetworkId.Trim(),
                    UserCode = uc,
                    UserId = 1,
                    Sound = req.Sound ?? true,
                    Popup = req.Popup ?? true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = actor
                };
                db.NotificationSettings.Add(setting);
                await db.SaveChangesAsync();
            }
            else
            {
                if (req.Sound.HasValue) setting.Sound = req.Sound.Value;
                if (req.Popup.HasValue) setting.Popup = req.Popup.Value;
                if (req.NetworkId != null) setting.NetworkId = req.NetworkId.Trim();
                setting.LogLUDTimeUTC = DateTime.UtcNow;
                setting.LogLUBy = actor;
            }

            if (req.Items != null)
            {
                foreach (var it in req.Items)
                {
                    if (string.IsNullOrWhiteSpace(it.SolutionCode) || string.IsNullOrWhiteSpace(it.TypeCode)) continue;
                    var sc = it.SolutionCode.Trim();
                    var tc = it.TypeCode.Trim();
                    var existing = setting.Items.FirstOrDefault(x =>
                        string.Equals(x.SolutionCode, sc, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(x.TypeCode, tc, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        existing.Enable = it.Enable;
                        if (!isPartial && !string.IsNullOrWhiteSpace(it.SolutionName)) existing.SolutionName = it.SolutionName.Trim();
                        if (!isPartial && it.Description != null) existing.Description = it.Description.Trim();
                        existing.LogLUDTimeUTC = DateTime.UtcNow;
                        existing.LogLUBy = actor;
                    }
                    else
                    {
                        db.NotificationSettingItems.Add(new NotificationSettingItemEntity
                        {
                            OrgId = tenant.OrgId,
                            NotificationSettingId = setting.Id,
                            NetworkId = setting.NetworkId,
                            SolutionCode = sc,
                            SolutionName = string.IsNullOrWhiteSpace(it.SolutionName) ? sc : it.SolutionName.Trim(),
                            TypeCode = tc,
                            Description = it.Description?.Trim(),
                            Enable = it.Enable,
                            LogLUDTimeUTC = DateTime.UtcNow,
                            LogLUBy = actor
                        });
                    }
                }
            }

            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return await GetNotificationSettingAsync(uc);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 6: InvF_InventoryCusReturn/SearchProductInOrder
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResultW7<ProductInOrderRowDto>> SearchProductInOrderAsync(
        string? customerCode, string? refNo, string? refType, string? productCode, string? productName, string? invCode,
        int page = 1, int recordCount = 10)
    {
        var query = db.SalesOrderLines.AsNoTracking()
            .Include(l => l.SalesOrder)
            .Include(l => l.Product)
            .Where(l => l.SalesOrder.Status == InvFormStatus.Approve && l.Product.FlagActive);

        if (!string.IsNullOrWhiteSpace(customerCode))
        {
            var cc = customerCode.Trim();
            query = query.Where(l => l.SalesOrder.CustomerCode == cc);
        }
        if (!string.IsNullOrWhiteSpace(refNo))
        {
            var rn = refNo.Trim();
            query = query.Where(l => l.SalesOrder.OrderNo == rn || l.SalesOrder.OrderNoSys == rn);
        }
        if (!string.IsNullOrWhiteSpace(refType))
        {
            var rt = refType.Trim();
            query = query.Where(l => l.SalesOrder.OrderType == rt);
        }
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pat = LikePat(productCode);
            query = query.Where(l => EF.Functions.Like(l.Product.Code, pat, "\\")
                                  || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(productName))
        {
            var pat = LikePat(productName);
            query = query.Where(l => EF.Functions.Like(l.Product.Name, pat, "\\"));
        }

        var lines = await query.AsNoTracking().OrderByDescending(l => l.SalesOrder.OrderDate).ThenBy(l => l.Product.Code).ToListAsync();

        // Tính SL đã xuất theo (OrderNo, ProductId) và SL đã trả lại từ InvCusReturnLines (tránh SumAsync decimal SQLite)
        var outLines = await db.DocLines.AsNoTracking()
            .Include(d => d.Doc)
            .Where(d => d.Doc != null && d.Doc.Type == DocType.Out && d.Doc.Status == DocStatus.Posted)
            .ToListAsync();
        var cusRetLines = await db.InvCusReturnLines.AsNoTracking()
            .Include(c => c.CusReturn)
            .Where(c => c.CusReturn.Status != InvFormStatus.Cancel)
            .ToListAsync();

        var defaultInv = await db.MstInventories.AsNoTracking().Where(i => i.FlagActive && i.FlagInOut).OrderBy(i => i.InvCode).Select(i => i.InvCode).FirstOrDefaultAsync() ?? "";
        var whMap = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Code);

        var rows = new List<ProductInOrderRowDto>();
        foreach (var l in lines)
        {
            var matchedOut = outLines
                .Where(d => d.ProductId == l.ProductId && (string.IsNullOrWhiteSpace(d.Doc.OrderNo) || string.Equals(d.Doc.OrderNo, l.SalesOrder.OrderNo, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            var qtyOut = matchedOut.Sum(d => (decimal)d.Quantity);
            var alreadyReturned = cusRetLines
                .Where(c => c.ProductId == l.ProductId && string.Equals(c.CusReturn.OrderNo, l.SalesOrder.OrderNo, StringComparison.OrdinalIgnoreCase))
                .Sum(c => c.Qty);
            var effectiveOut = qtyOut > 0 ? Math.Min(qtyOut, l.QtyAppr) : l.QtyAppr;
            var remain = Math.Max(0m, effectiveOut - alreadyReturned);
            var suggestLoc = !string.IsNullOrWhiteSpace(invCode)
                ? invCode.Trim()
                : matchedOut.Select(d => d.ActualLocation).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))
                  ?? (l.SalesOrder.WarehouseId.HasValue && whMap.TryGetValue(l.SalesOrder.WarehouseId.Value, out var whc) ? whc : defaultInv);

            rows.Add(new ProductInOrderRowDto
            {
                ProductCode = l.Product.Code,
                ProductCodeRoot = l.Product.ProductCodeRoot ?? l.Product.Code,
                ProductCodeBase = l.Product.ProductCodeBase ?? l.Product.Code,
                ProductCodeUser = l.Product.ProductCodeUser ?? l.Product.Code,
                ProductName = l.Product.Name,
                UnitCode = l.UnitCode ?? l.Product.Uom,
                RefNo = l.SalesOrder.OrderNo,
                RefType = l.SalesOrder.OrderType,
                CustomerCode = l.SalesOrder.CustomerCode,
                UPBuy = l.UpSell > 0 ? l.UpSell : l.Product.SalePrice,
                QtyOrder = l.QtyAppr,
                QtyOut = effectiveOut,
                QtyReturnRemain = remain,
                InvCodeSuggest = suggestLoc,
                FlagLot = l.Product.FlagLot,
                FlagSerial = l.Product.FlagSerial,
                FlagCombo = l.Product.ProductType == "COMBO"
            });
        }

        return Paginate(rows, page, recordCount);
    }

    public async Task<int> AddOrderProductsToCusReturnAsync(string ifInvCusReturnNo, List<string> productCodes, string actor)
    {
        var docNo = (ifInvCusReturnNo ?? "").Trim();
        var doc = await db.InvCusReturns.Include(x => x.Warehouse).FirstOrDefaultAsync(x => x.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{docNo}'.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");

        var codes = (productCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (codes.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound, "Chưa chọn hàng hóa nào để thêm.");

        var prods = await db.Products.AsNoTracking().Where(p => codes.Contains(p.Code)).ToListAsync();
        if (prods.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound, "Không tìm thấy hàng hóa hợp lệ.");

        var added = 0;
        var loc = doc.Warehouse != null ? $"{doc.Warehouse.Code}-A1" : "KHO-HN-A1";
        foreach (var p in prods)
        {
            if (await db.InvCusReturnLines.AnyAsync(l => l.CusReturnId == doc.Id && l.ProductId == p.Id)) continue;
            var val = p.SalePrice;
            var vat = Math.Round(val * p.VatRate / 100m, 2);
            db.InvCusReturnLines.Add(new InvCusReturnLine
            {
                OrgId = tenant.OrgId,
                CusReturnId = doc.Id,
                ProductId = p.Id,
                ProductCodeRoot = p.ProductCodeRoot ?? p.Code,
                ActualLocation = loc,
                Qty = 1m,
                UnitCode = p.Uom,
                UpCusReturn = p.SalePrice,
                VatRateCode = p.VatRateCode ?? "VAT10",
                VatRate = p.VatRate,
                ValCusReturn = val,
                ValVat = vat,
                ValCusReturnAfterDesc = val + vat,
                StatusDtl = "PENDING",
                FlagLot = p.FlagLot,
                FlagSerial = p.FlagSerial,
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            });
            added++;
        }
        await db.SaveChangesAsync();

        var allCusRetLines = await db.InvCusReturnLines.AsNoTracking().Where(l => l.CusReturnId == doc.Id).ToListAsync();
        doc.TotalValCusReturn = allCusRetLines.Sum(x => x.ValCusReturn);
        doc.TotalValCusReturnDesc = allCusRetLines.Sum(x => x.ValCusReturnDesc);
        doc.TotalValVat = allCusRetLines.Sum(x => x.ValVat);
        doc.TotalValCusReturnAfterDesc = allCusRetLines.Sum(x => x.ValCusReturnAfterDesc);
        doc.UpdatedAt = DateTime.UtcNow;
        doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return added;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 7: InvFInventoryReturnSup/SearchProductInInvIn
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResultW7<ProductInInvInRowDto>> SearchProductInInvInAsync(
        string? customerCode, string? ifInvInNo, string? productCode, string? productName, int page = 1, int recordCount = 10)
    {
        var query = db.DocLines.AsNoTracking()
            .Include(l => l.Doc)
            .Include(l => l.Product)
            .Where(l => l.Doc.Type == DocType.In && l.Doc.Status == DocStatus.Posted && l.Product.FlagActive);

        if (!string.IsNullOrWhiteSpace(ifInvInNo))
        {
            var invInExact = ifInvInNo.Trim();
            query = query.Where(l => l.Doc.Code == invInExact);
        }
        if (!string.IsNullOrWhiteSpace(customerCode))
        {
            var cc = customerCode.Trim();
            query = query.Where(l => l.Doc.CustomerCode == cc);
        }
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pat = LikePat(productCode);
            query = query.Where(l => EF.Functions.Like(l.Product.Code, pat, "\\")
                                  || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(productName))
        {
            var pat = LikePat(productName);
            query = query.Where(l => EF.Functions.Like(l.Product.Name, pat, "\\"));
        }

        var lines = await query.AsNoTracking().OrderByDescending(l => l.Doc.Date).ThenBy(l => l.Product.Code).ToListAsync();
        var retSupLines = await db.InvReturnSupLines.AsNoTracking()
            .Include(r => r.ReturnSup)
            .Where(r => r.ReturnSup.Status != InvFormStatus.Cancel)
            .ToListAsync();

        // Chuẩn InvFInventoryReturnSupController.SearchProductInInvIn: gộp tổng Qty theo ProductCode
        var grouped = new Dictionary<string, ProductInInvInRowDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in lines)
        {
            var p = l.Product;
            if (!grouped.TryGetValue(p.Code, out var row))
            {
                var returned = retSupLines
                    .Where(r => r.ProductId == p.Id && (string.IsNullOrWhiteSpace(r.ReturnSup.InvInNo) || string.Equals(r.ReturnSup.InvInNo, l.Doc.Code, StringComparison.OrdinalIgnoreCase)))
                    .Sum(r => r.Qty);
                row = new ProductInInvInRowDto
                {
                    IF_InvInNo = l.Doc.Code,
                    CustomerCode = l.Doc.CustomerCode,
                    ProductCode = p.Code,
                    ProductCodeBase = p.ProductCodeBase ?? p.Code,
                    ProductCodeUser = p.ProductCodeUser ?? p.Code,
                    ProductName = p.Name,
                    UnitCode = l.UnitCode ?? p.Uom,
                    UPIn = l.UnitPrice > 0 ? l.UnitPrice : p.CostPrice,
                    Qty = 0m,
                    QtyReturn = returned,
                    ValConvert = p.ValConvert > 0 ? p.ValConvert : 1m,
                    FlagLot = p.FlagLot,
                    FlagSerial = p.FlagSerial
                };
                grouped[p.Code] = row;
            }
            row.Qty += l.Quantity;
        }

        return Paginate(grouped.Values.OrderBy(r => r.ProductCode).ToList(), page, recordCount);
    }

    public async Task<int> AddInvInProductsToReturnSupAsync(string ifInvReturnSupNo, List<string> productCodes, string actor)
    {
        var docNo = (ifInvReturnSupNo ?? "").Trim();
        var doc = await db.InvReturnSups.Include(r => r.Warehouse).FirstOrDefaultAsync(r => r.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu xuất trả NCC '{docNo}'.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryReturnSup_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");

        var codes = (productCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (codes.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, "Chưa chọn hàng hóa nào để thêm.");

        var prods = await db.Products.AsNoTracking().Where(p => codes.Contains(p.Code)).ToListAsync();
        if (prods.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, "Không tìm thấy hàng hóa hợp lệ.");

        var added = 0;
        var loc = doc.Warehouse != null ? $"{doc.Warehouse.Code}-A1" : "KHO-HN-A1";
        foreach (var p in prods)
        {
            if (await db.InvReturnSupLines.AnyAsync(l => l.ReturnSupId == doc.Id && l.ProductId == p.Id)) continue;
            db.InvReturnSupLines.Add(new InvReturnSupLine
            {
                OrgId = tenant.OrgId,
                ReturnSupId = doc.Id,
                ProductId = p.Id,
                ActualLocation = loc,
                Qty = 1m,
                QtyTotalOk = 1m,
                UpInv = p.CostPrice,
                UpIn = p.CostPrice,
                UpReturnSup = p.CostPrice,
                ValReturnSup = p.CostPrice,
                UnitCode = p.Uom,
                StatusDtl = "PENDING",
                FlagLot = p.FlagLot,
                FlagSerial = p.FlagSerial,
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            });
            added++;
        }
        await db.SaveChangesAsync();

        var allRetSupLines = await db.InvReturnSupLines.AsNoTracking().Where(l => l.ReturnSupId == doc.Id).ToListAsync();
        var sumRet = allRetSupLines.Sum(x => x.ValReturnSup);
        doc.TotalValReturnSup = sumRet;
        doc.TotalValReturnSupAfterDesc = Math.Max(0m, sumRet - doc.TotalValReturnSupDesc);
        doc.LogLuAt = DateTime.UtcNow;
        doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return added;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 8: InvFInvAudit/SearchProduct
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResultW7<AuditSearchProductRowDto>> SearchAuditProductsAsync(
        string? productCode, string? productGroup, string? invBUPattern, int page = 1, int recordCount = 10)
    {
        var query = db.Products.AsNoTracking().Where(p => p.FlagActive && p.ProductType == "PRODUCT");
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pat = LikePat(productCode);
            query = query.Where(p => EF.Functions.Like(p.Code, pat, "\\")
                                  || EF.Functions.Like(p.Name, pat, "\\")
                                  || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(productGroup))
        {
            var grp = productGroup.Trim();
            query = query.Where(p => p.ProductGrpCode == grp || p.Category == grp);
        }

        var prods = await query.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        var invQuery = db.MstInventories.AsNoTracking().Where(i => i.FlagActive);
        var hasPattern = !string.IsNullOrWhiteSpace(invBUPattern);
        if (hasPattern)
        {
            var pat = LikePat(invBUPattern!);
            invQuery = invQuery.Where(i => i.InvBuPattern != null && EF.Functions.Like(i.InvBuPattern, pat, "\\"));
        }
        var allowedInvs = await invQuery.Select(i => i.InvCode).ToListAsync();
        if (hasPattern && allowedInvs.Count == 0)
            return Paginate<AuditSearchProductRowDto>([], page, recordCount);
        var allowedSet = hasPattern ? new HashSet<string>(allowedInvs, StringComparer.OrdinalIgnoreCase) : null;

        var allLots = await db.InvBalanceLots.AsNoTracking().Where(l => l.QtyTotalOk > 0).ToListAsync();
        var allDocLines = await db.DocLines.AsNoTracking().Include(d => d.Doc).Where(d => d.Doc.Status == DocStatus.Posted).ToListAsync();
        var baseMap = await db.Products.AsNoTracking().ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.OrdinalIgnoreCase);

        var rows = new List<AuditSearchProductRowDto>();
        foreach (var p in prods)
        {
            var valConvert = p.ValConvert > 0 ? p.ValConvert : 1m;
            var baseCode = p.ProductCodeBase ?? p.Code;
            var baseId = 0;
            var hasBase = !string.Equals(baseCode, p.Code, StringComparison.OrdinalIgnoreCase) && baseMap.TryGetValue(baseCode, out baseId);
            var lookupIds = hasBase ? new[] { p.Id, baseId } : new[] { p.Id };

            var lotList = allLots.Where(l => l.ProductId == p.Id && (allowedSet == null || allowedSet.Contains(l.InvCode))).ToList();
            if (lotList.Count == 0 && hasBase)
                lotList = allLots.Where(l => l.ProductId == lookupIds[1] && (allowedSet == null || allowedSet.Contains(l.InvCode))).ToList();

            decimal qty;
            string invMax;
            if (lotList.Count > 0)
            {
                var rawQty = lotList.Sum(l => l.QtyTotalOk);
                qty = lotList[0].ProductId == p.Id ? rawQty : Math.Round(rawQty / valConvert, 2);
                invMax = lotList.OrderByDescending(l => l.QtyTotalOk).First().InvCode;
            }
            else
            {
                var pLines = allDocLines.Where(d =>
                    d.ProductId == p.Id &&
                    (allowedSet == null || allowedSet.Contains(string.IsNullOrWhiteSpace(d.ActualLocation) ? "KHO-HN-A1" : d.ActualLocation!))).ToList();
                var usedBase = false;
                if (pLines.Count == 0 && hasBase)
                {
                    pLines = allDocLines.Where(d =>
                        d.ProductId == lookupIds[1] &&
                        (allowedSet == null || allowedSet.Contains(string.IsNullOrWhiteSpace(d.ActualLocation) ? "KHO-HN-A1" : d.ActualLocation!))).ToList();
                    usedBase = true;
                }
                var rawQty = pLines.Sum(d => d.Doc.Type == DocType.In ? (decimal)d.Quantity : d.Doc.Type == DocType.Out ? -(decimal)d.Quantity : 0m);
                qty = usedBase ? Math.Round(rawQty / valConvert, 2) : rawQty;
                invMax = pLines.Select(d => d.ActualLocation).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? (allowedInvs.FirstOrDefault() ?? "KHO-HN-A1");
            }

            rows.Add(new AuditSearchProductRowDto
            {
                ProductId = p.Id,
                ProductCode = p.Code,
                ProductCodeUser = p.ProductCodeUser ?? p.Code,
                ProductName = p.Name,
                ProductGrpCode = p.ProductGrpCode ?? p.Category,
                UnitCode = p.Uom,
                QtyTotalOK = Math.Max(0m, qty),
                InvCodeMax = invMax,
                CostPrice = p.CostPrice
            });
        }

        return Paginate(rows, page, recordCount);
    }

    public async Task<int> AddProductsToAuditAsync(string ifInvAudNo, List<string> productCodes, string actor)
    {
        var docNo = (ifInvAudNo ?? "").Trim();
        var audit = await db.InvAudits.Include(a => a.Warehouse).FirstOrDefaultAsync(a => a.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, $"Không tìm thấy phiếu kiểm kê '{docNo}'.");
        if (audit.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InvAudit_CheckDB_StatusNotMatched, $"Phiếu kiểm kê '{docNo}' không ở trạng thái PENDING.");

        var codes = (productCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (codes.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound, "Chưa chọn hàng hóa nào để thêm vào phiếu kiểm kê.");

        var prods = await db.Products.AsNoTracking().Where(p => codes.Contains(p.Code)).ToListAsync();
        if (prods.Count == 0)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound, "Không tìm thấy hàng hóa hợp lệ.");

        var loc = audit.Warehouse != null ? $"{audit.Warehouse.Code}-A1" : "KHO-HN-A1";
        var added = 0;
        foreach (var p in prods)
        {
            if (await db.InvAuditLines.AnyAsync(l => l.AuditId == audit.Id && l.ProductId == p.Id)) continue;
            db.InvAuditLines.Add(new InvAuditLine
            {
                OrgId = tenant.OrgId,
                AuditId = audit.Id,
                ProductId = p.Id,
                InvCodeInit = loc,
                InvCodeActual = loc,
                QtyInit = 0m,
                QtyActual = 0m,
                UpAudit = p.CostPrice,
                ValAudit = 0m,
                VatRate = p.VatRate,
                UnitCode = p.Uom,
                InventoryAction = "NORMAL",
                FlagExist = true,
                FlagAudit = false,
                StatusDtl = "PENDING",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            });
            added++;
        }
        await db.SaveChangesAsync();
        return added;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 9: InvF_InventoryCusReturn/SearchInvInType
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResultW7<MstInvInType>> SearchInvInTypesAsync(string? txtSearch, int page = 1, int recordCount = 10)
    {
        var query = db.MstInvInTypes.AsNoTracking().Where(t => t.FlagActive);
        if (!string.IsNullOrWhiteSpace(txtSearch))
        {
            var pat = LikePat(txtSearch);
            query = query.Where(t => EF.Functions.Like(t.InvInType, pat, "\\") || EF.Functions.Like(t.InvInTypeName, pat, "\\"));
        }
        var all = await query.AsNoTracking().OrderBy(t => t.InvInType).ToListAsync();
        return Paginate(all, page, recordCount);
    }

    public async Task<InvCusReturn> ApplyInvInTypeToCusReturnAsync(string ifInvCusReturnNo, string invInType, string actor)
    {
        var docNo = (ifInvCusReturnNo ?? "").Trim();
        var doc = await db.InvCusReturns.FirstOrDefaultAsync(x => x.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{docNo}'.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");

        var code = (invInType ?? "").Trim();
        var found = await db.MstInvInTypes.FirstOrDefaultAsync(t => t.InvInType == code)
            ?? throw new SkycicBizException(Wave7ErrorCodes.Mst_InvInType_CheckDB_InvInTypeNotFound, $"Không tìm thấy loại nhập kho '{code}'.");
        if (!found.FlagActive)
            throw new SkycicBizException(Wave7ErrorCodes.Mst_InvInType_CheckDB_FlagActiveNotMatched, $"Loại nhập kho '{code}' đang ngừng hoạt động.");

        doc.InvInType = found.InvInType;
        doc.UpdatedAt = DateTime.UtcNow;
        doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return doc;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 10: InvF_InventoryCusReturn/SearchInventoryIn
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResultW7<MstInventory>> SearchInventoriesInAsync(string? txtSearch, int page = 1, int recordCount = 10)
    {
        // Chuẩn InvF_InventoryCusReturnController.SearchInventoryIn: FlagActive = '1' and FlagIn_Out = '1'
        var query = db.MstInventories.AsNoTracking().Where(i => i.FlagActive && i.FlagInOut);
        if (!string.IsNullOrWhiteSpace(txtSearch))
        {
            var pat = LikePat(txtSearch);
            query = query.Where(i => EF.Functions.Like(i.InvCode, pat, "\\") || EF.Functions.Like(i.InvName, pat, "\\"));
        }
        var all = await query.AsNoTracking().OrderBy(i => i.InvCode).ToListAsync();
        return Paginate(all, page, recordCount);
    }

    public async Task<InvCusReturn> ApplyInventoryToCusReturnAsync(string ifInvCusReturnNo, string invCodeIn, string actor)
    {
        var docNo = (ifInvCusReturnNo ?? "").Trim();
        var doc = await db.InvCusReturns.FirstOrDefaultAsync(x => x.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{docNo}'.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");

        var code = (invCodeIn ?? "").Trim();
        var mstInv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == code)
            ?? throw new SkycicBizException(Wave7ErrorCodes.Mst_Inventory_CheckDB_InventoryNotFound, $"Không tìm thấy kho '{code}'.");
        if (!mstInv.FlagActive || !mstInv.FlagInOut)
            throw new SkycicBizException(Wave7ErrorCodes.Mst_Inventory_CheckDB_InventoryStatusNotMatched, $"Kho '{code}' ngừng hoạt động hoặc không cho phép nhập/xuất (FlagInOut=false).");

        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == code);
        if (wh != null) doc.WarehouseId = wh.Id;
        doc.UpdatedAt = DateTime.UtcNow;
        doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return doc;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 11: InvF_InventoryCusReturn/SearchCustomer
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResultW7<Customer>> SearchCustomersAsync(string? txtSearch, int page = 1, int recordCount = 10)
    {
        var query = db.Customers.AsNoTracking().Where(c => c.FlagActive);
        if (!string.IsNullOrWhiteSpace(txtSearch))
        {
            var pat = LikePat(txtSearch);
            query = query.Where(c => EF.Functions.Like(c.CustomerCode, pat, "\\")
                                  || EF.Functions.Like(c.CustomerName, pat, "\\")
                                  || EF.Functions.Like(c.CustomerCodeSys, pat, "\\"));
        }
        var all = await query.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync();
        return Paginate(all, page, recordCount);
    }

    public async Task<InvCusReturn> ApplyCustomerToCusReturnAsync(string ifInvCusReturnNo, string customerCode, string actor)
    {
        var docNo = (ifInvCusReturnNo ?? "").Trim();
        var doc = await db.InvCusReturns.FirstOrDefaultAsync(x => x.Code == docNo)
            ?? throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{docNo}'.");
        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");

        var cc = (customerCode ?? "").Trim();
        var cust = await db.Customers.FirstOrDefaultAsync(c => c.CustomerCodeSys == cc || c.CustomerCode == cc)
            ?? throw new SkycicBizException(Wave7ErrorCodes.Mst_Customer_CheckDB_CustomerNotFound, $"Không tìm thấy khách hàng '{cc}'.");
        if (!cust.FlagActive)
            throw new SkycicBizException(Wave7ErrorCodes.Mst_Customer_CheckDB_FlagActiveNotMatched, $"Khách hàng '{cust.CustomerCode}' đang ngừng hoạt động.");

        doc.CustomerCode = cust.CustomerCode;
        doc.CustomerCodeSys = cust.CustomerCodeSys;
        doc.CustomerName = cust.CustomerName;
        doc.UpdatedAt = DateTime.UtcNow;
        doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return doc;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 12: Report/RptSv_Rpt_InvoiceSummary_01
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<InvoiceSummaryDashboardDto> GetInvoiceSummaryReportAsync(
        string? fromDate, string? toDate, string? mst, string? invoiceType, int page = 1, int pageSize = 20)
    {
        var now = DateTime.UtcNow;
        var from = string.IsNullOrWhiteSpace(fromDate) ? $"{now.Year}-01-01" : fromDate.Trim();
        var to = string.IsNullOrWhiteSpace(toDate) ? $"{now.Year}-12-31" : toDate.Trim();

        if (string.Compare(from, to, StringComparison.Ordinal) > 0)
            throw new SkycicBizException(Wave7ErrorCodes.myCheck_Invoice_TempInvoice_Invoice_InvalidValue, "Ngày bắt đầu không được lớn hơn ngày kết thúc.");

        var query = db.RptSvRptInvoiceSummaries.AsNoTracking()
            .Where(r => string.Compare(r.Month, from) >= 0 && string.Compare(r.Month, to) <= 0);

        if (!string.IsNullOrWhiteSpace(mst))
        {
            var mstExact = mst.Trim();
            query = query.Where(r => r.MST == mstExact);
        }
        if (!string.IsNullOrWhiteSpace(invoiceType))
        {
            var typeExact = invoiceType.Trim();
            query = query.Where(r => r.InvoiceType == typeExact);
        }

        var all = await query.AsNoTracking().OrderByDescending(r => r.Month).ThenBy(r => r.MST).ThenBy(r => r.FormNo).ToListAsync();
        return new InvoiceSummaryDashboardDto
        {
            Paged = Paginate(all, page, pageSize),
            FromDate = from,
            ToDate = to,
            MstFilter = mst?.Trim(),
            InvoiceTypeFilter = invoiceType?.Trim(),
            TotalIssuedSum = all.Sum(x => x.TotalIssued),
            TotalUsedSum = all.Sum(x => x.TotalUsed),
            TotalDelSum = all.Sum(x => x.TotalDel)
        };
    }

    public async Task<RptSvRptInvoiceSummary01> SaveInvoiceSummaryAsync(InvoiceSummarySaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.FormNo))
            throw new SkycicBizException(Wave7ErrorCodes.Invoice_TempInvoice_SaveX_InvalidFormNo, "Mẫu số hóa đơn (FormNo) không được trống.");
        if (string.IsNullOrWhiteSpace(req.Sign))
            throw new SkycicBizException(Wave7ErrorCodes.Invoice_TempInvoice_SaveX_InvalidSign, "Ký hiệu hóa đơn (Sign) không được trống.");
        if (string.IsNullOrWhiteSpace(req.Month) || string.IsNullOrWhiteSpace(req.MST)
            || req.EndInvoiceNo < req.StartInvoiceNo || req.InvoiceNoTo < req.InvoiceNoFrom
            || req.TotalUsed < 0 || req.TotalDel < 0)
        {
            throw new SkycicBizException(Wave7ErrorCodes.myCheck_Invoice_TempInvoice_Invoice_InvalidValue, "Thông tin kỳ báo cáo, MST hoặc dải số hóa đơn không hợp lệ.");
        }

        var month = req.Month.Trim();
        var mst = req.MST.Trim();
        var formNo = req.FormNo.Trim();
        var sign = req.Sign.Trim().ToUpperInvariant();
        var invType = string.IsNullOrWhiteSpace(req.InvoiceType) ? "01GTKT" : req.InvoiceType.Trim().ToUpperInvariant();
        var totalIssued = Math.Max(0, req.EndInvoiceNo - req.StartInvoiceNo + 1);
        var invTotal = req.TotalUsed + req.TotalDel;

        var cur = await db.RptSvRptInvoiceSummaries
            .FirstOrDefaultAsync(r => r.Month == month && r.MST == mst && r.FormNo == formNo && r.Sign == sign);
        if (cur == null)
        {
            cur = new RptSvRptInvoiceSummary01
            {
                OrgId = tenant.OrgId,
                Month = month,
                MST = mst,
                FormNo = formNo,
                Sign = sign,
                InvoiceType = invType,
                NNTFullName = req.NNTFullName?.Trim(),
                NNTAddress = req.NNTAddress?.Trim(),
                StartInvoiceNo = req.StartInvoiceNo,
                EndInvoiceNo = req.EndInvoiceNo,
                TotalIssued = totalIssued,
                InvoiceNoFrom = req.InvoiceNoFrom,
                InvoiceNoTo = req.InvoiceNoTo,
                InvoiceTotal = invTotal,
                TotalUsed = req.TotalUsed,
                TotalDel = req.TotalDel,
                ListInvoiceNoDel = req.ListInvoiceNoDel?.Trim(),
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = actor
            };
            db.RptSvRptInvoiceSummaries.Add(cur);
        }
        else
        {
            cur.InvoiceType = invType;
            if (req.NNTFullName != null) cur.NNTFullName = req.NNTFullName.Trim();
            if (req.NNTAddress != null) cur.NNTAddress = req.NNTAddress.Trim();
            cur.StartInvoiceNo = req.StartInvoiceNo;
            cur.EndInvoiceNo = req.EndInvoiceNo;
            cur.TotalIssued = totalIssued;
            cur.InvoiceNoFrom = req.InvoiceNoFrom;
            cur.InvoiceNoTo = req.InvoiceNoTo;
            cur.InvoiceTotal = invTotal;
            cur.TotalUsed = req.TotalUsed;
            cur.TotalDel = req.TotalDel;
            if (req.ListInvoiceNoDel != null) cur.ListInvoiceNoDel = req.ListInvoiceNoDel.Trim();
            cur.LogLUDTimeUTC = DateTime.UtcNow;
            cur.LogLUBy = actor;
        }
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<RptSvRptInvoiceSummary01> UpdateInvoiceSummaryPartialAsync(int id, InvoiceSummaryPartialReq req, string actor)
    {
        var cur = await db.RptSvRptInvoiceSummaries.FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new SkycicBizException(Wave7ErrorCodes.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound, $"Không tìm thấy bản ghi báo cáo #{id}.");

        var nextFrom = req.InvoiceNoFrom ?? cur.InvoiceNoFrom;
        var nextTo = req.InvoiceNoTo ?? cur.InvoiceNoTo;
        var nextUsed = req.TotalUsed ?? cur.TotalUsed;
        var nextDel = req.TotalDel ?? cur.TotalDel;
        if (nextTo < nextFrom || nextUsed < 0 || nextDel < 0)
            throw new SkycicBizException(Wave7ErrorCodes.myCheck_Invoice_TempInvoice_Invoice_InvalidValue, "Dải số hoặc số lượng sử dụng/xóa bỏ không hợp lệ.");

        if (req.InvoiceType != null) cur.InvoiceType = req.InvoiceType.Trim().ToUpperInvariant();
        if (req.NNTFullName != null) cur.NNTFullName = req.NNTFullName.Trim();
        if (req.NNTAddress != null) cur.NNTAddress = req.NNTAddress.Trim();
        cur.InvoiceNoFrom = nextFrom;
        cur.InvoiceNoTo = nextTo;
        cur.TotalUsed = nextUsed;
        cur.TotalDel = nextDel;
        cur.InvoiceTotal = nextUsed + nextDel;
        if (req.ListInvoiceNoDel != null) cur.ListInvoiceNoDel = req.ListInvoiceNoDel.Trim();
        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;

        await db.SaveChangesAsync();
        return cur;
    }
}
