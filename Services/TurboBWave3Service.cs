using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// FILTER & DTO MODELS — TURBO-B WAVE 3 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

// ── Màn 1: Rpt_Inv_InventoryBalance_ByInvCodeLeaf ──
public sealed class RptInvBalanceByInvCodeLeafFilter
{
    public DateTime? ReportDateUTC { get; set; }
    public string? BusinessGroupCode { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalanceByInvCodeLeafRow(
    Guid OrgID,
    string InvCode,
    string InvName,
    decimal TotalValInv,
    decimal InvPercent);

public sealed record RptInvBalanceByInvCodeLeafResult(
    PagedResult<RptInvBalanceByInvCodeLeafRow> Page,
    decimal SumTotalValInv,
    decimal SumInvPercent);

// ── Màn 2: Rpt_Inv_InventoryBalance_ByStorageMonth ──
public sealed class RptInvBalanceByStorageMonthFilter
{
    public DateTime? ReportDateUTC { get; set; }
    public string? ProductGroupCode { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalanceByStorageMonthRow(
    Guid OrgID,
    string ProductGrpCode,
    string ProductGrpName,
    string ProductGrpDesc,
    string StorageMonth,
    string StorageMonthName,
    decimal TotalValInv,
    decimal InvPercent);

public sealed record RptInvBalanceByStorageMonthResult(
    PagedResult<RptInvBalanceByStorageMonthRow> Page,
    decimal SumTotalValInv,
    decimal SumInvPercent);

// ── Màn 3: Rpt_Inv_InventoryBalance_Extend ──
public sealed class RptInvBalanceExtendFilter
{
    public DateTime? ReportDateUTC { get; set; }
    public string? InvCodes { get; set; }
    public string? ProductGroupCode { get; set; }
    public string? ProductCode { get; set; }
    public bool FlagShowPopup { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalanceExtendRow(
    Guid OrgID,
    string ListInvCode,
    string ProductCode,
    string mp_ProductCodeBase,
    string mp_ProductCodeRoot,
    string mp_ProductCodeUser,
    string mp_ProductName,
    string? mp_ProductNameEN,
    bool mp_FlagLot,
    bool mp_FlagSerial,
    string mp_ProductType,
    string mp_UnitCode,
    decimal mp_ValConvert,
    decimal QtyTotalOK,
    decimal QtyBlockOK,
    decimal QtyAvailOK,
    decimal QtyBackOrder,
    decimal QtyStockExt,
    int QtyMinSt,
    int QtyMaxSt);

// ── Màn 4: Rpt_InvBalLot_MaxExpiredDateByInv ──
public sealed class RptInvBalLotMaxExpiredFilter
{
    public string? InvCodes { get; set; }
    public string? ProductGroupCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalLotMaxExpiredRow(
    Guid OrgID,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    string ProductLotNo,
    string InvCode,
    string ProductGrpCode,
    string ProductGrpName,
    DateTime? LastInInvDate,
    DateTime? MaxExpiredDate,
    int QtyDayInv,
    decimal TotalQtyTotalOK,
    decimal TotalQtyBlockOK,
    decimal TotalQtyAvailOK);

// ── Màn 5: Rpt_MapDeliveryOrder_ByInvFIOut ──
public sealed class RptMapDeliveryOrderFilter
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? AreaCode { get; set; }
    public string? CustomerCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptMapDeliveryOrderCell(
    string RptDate,
    decimal Qty,
    bool IsDelay);

public sealed record RptMapDeliveryOrderRow(
    string? AreaCode,
    string? AreaCodeUser,
    string? AreaName,
    string? CustomerCodeSys,
    string? CustomerCode,
    string? CustomerName,
    string IF_InvOutNo,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    decimal Qty,
    string IF_InvOutStatus,
    string? ProfileStatus,
    DateTime CreateDTimeUTC,
    string Rpt_Date,
    bool IsDelay);

public sealed record RptMapDeliveryOrderResult(
    PagedResult<RptMapDeliveryOrderRow> Page,
    List<DateTime> ListDates,
    DateTime TodayDate);

// ── Màn 6: Rpt_Summary_In_Out ──
public sealed class RptSummaryInOutFilter
{
    public int? YearRpt { get; set; }
    public string? ProductCodeUser { get; set; }
}

public sealed record RptSummaryInOutRow(
    Guid OrgID,
    string ProductCode,
    string ActionRpt,
    decimal TotalQtyT1,
    decimal TotalQtyT2,
    decimal TotalQtyT3,
    decimal TotalQtyT4,
    decimal TotalQtyT5,
    decimal TotalQtyT6,
    decimal TotalQtyT7,
    decimal TotalQtyT8,
    decimal TotalQtyT9,
    decimal TotalQtyT10,
    decimal TotalQtyT11,
    decimal TotalQtyT12);

public sealed record RptSummaryInOutResult(
    int YearRpt,
    string? ProductCodeUser,
    string? ProductName,
    string? UnitCode,
    List<RptSummaryInOutRow> Rows);

// ── Màn 7: Rpt_Summary_In_Out_Sup_Pivot ──
public sealed class RptSummaryInOutSupPivotFilter
{
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public string? InvCodes { get; set; }
    public string? ProductGroupCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? CustomerCodeSys { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptSummaryInOutSupPivotRow(
    string DocNo,
    DateTime? ApprDateUTC,
    string InvCode,
    string InvName,
    string? CustomerCodeSys,
    string? CustomerCode,
    string? CustomerName,
    string? AreaCode,
    string? AreaName,
    string? ProvinceCode,
    string? ProvinceName,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string InventoryAction,
    string InventoryActionDesc,
    string? Inv_In_Out_Type,
    string? Inv_In_Out_TypeDesc,
    string? ProductGrpCode,
    string? ProductGrpName,
    string? ProductGrpDesc,
    decimal Qty,
    string UnitCode,
    string mu_UnitName,
    string? InvInType,
    string? InvInTypeName,
    string? InvOutType,
    string? InvOutTypeName);

// ── Màn 8: Rpt_Summary_In_Pivot ──
public sealed class RptSummaryInPivotFilter
{
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public string? InvCodes { get; set; }
    public string? ProductGroupCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptSummaryInPivotRow(
    string DocNo,
    DateTime? ApprDateUTC,
    string InvCode,
    string InvName,
    string? CustomerCodeSys,
    string? CustomerCode,
    string? CustomerName,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string InventoryAction,
    string InventoryActionDesc,
    string? Inv_In_Out_Type,
    string? Inv_In_Out_TypeDesc,
    string? ProductGrpCode,
    string? ProductGrpName,
    string? ProductGrpDesc,
    decimal Qty,
    string UnitCode,
    string UnitName,
    string? InvInType,
    string? InvInTypeName);

// ── Màn 9: Rpt_Summary_InAndReturnSup ──
public sealed class RptSummaryInAndReturnSupFilter
{
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? ProductCodeUser { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptSummaryInAndReturnSupRow(
    Guid OrgID,
    string ProductCode,
    string ProductCodeUser,
    string CustomerCode,
    string CustomerCodeSys,
    string CustomerName,
    decimal TotalQtyIn,
    decimal TotalQtyReturn,
    decimal TotalQtyRemain);

// ── Màn 10: Rpt_Summary_QtyInvByPeriod ──
public sealed class RptSummaryQtyInvByPeriodFilter
{
    public int? YearRpt { get; set; }
    public string? ProductCodeUser { get; set; }
}

public sealed record RptSummaryQtyInvByPeriodRow(
    Guid OrgID,
    string ProductCode,
    string ProductCodeBase,
    decimal QtyTotalInv_T1,
    decimal QtyTotalInv_T2,
    decimal QtyTotalInv_T3,
    decimal QtyTotalInv_T4,
    decimal QtyTotalInv_T5,
    decimal QtyTotalInv_T6,
    decimal QtyTotalInv_T7,
    decimal QtyTotalInv_T8,
    decimal QtyTotalInv_T9,
    decimal QtyTotalInv_T10,
    decimal QtyTotalInv_T11,
    decimal QtyTotalInv_T12);

public sealed record RptSummaryQtyInvByPeriodResult(
    int YearRpt,
    string? ProductCodeUser,
    string? ProductName,
    string? UnitCode,
    string? mu_UnitName,
    List<RptSummaryQtyInvByPeriodRow> Rows);

// ── Màn 11: Mst_Brand (partial PUT) ──
public sealed class MstBrandUpdateReq
{
    public string? BrandName { get; set; }
    public string? NetworkBrandCode { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

// ── Màn 12: Sys_Access/GetFunction ──
public sealed class SysAccessMenuFuncSaveReq
{
    public string MenuCode { get; set; } = "";
    public List<string> FunctionCodes { get; set; } = [];

    public SysAccessMenuFuncSaveReq() { }
    public SysAccessMenuFuncSaveReq(string menuCode, List<string> functionCodes)
    {
        MenuCode = menuCode;
        FunctionCodes = functionCodes;
    }
}

public sealed record SysMenuGroupAccessRow(
    string GroupCode,
    string GroupName,
    bool FlagActive);

public interface ITurboBWave3Service
{
    // 10 Báo cáo (Màn 1–10)
    Task<RptInvBalanceByInvCodeLeafResult> GetRptInvInventoryBalanceByInvCodeLeafAsync(RptInvBalanceByInvCodeLeafFilter f);
    Task<RptInvBalanceByStorageMonthResult> GetRptInvInventoryBalanceByStorageMonthAsync(RptInvBalanceByStorageMonthFilter f);
    Task<PagedResult<RptInvBalanceExtendRow>> GetRptInvInventoryBalanceExtendAsync(RptInvBalanceExtendFilter f);
    Task<PagedResult<RptInvBalLotMaxExpiredRow>> GetRptInvBalLotMaxExpiredDateByInvAsync(RptInvBalLotMaxExpiredFilter f);
    Task<RptMapDeliveryOrderResult> GetRptMapDeliveryOrderByInvFIOutAsync(RptMapDeliveryOrderFilter f);
    Task<RptSummaryInOutResult> GetRptSummaryInOutAsync(RptSummaryInOutFilter f);
    Task<PagedResult<RptSummaryInOutSupPivotRow>> GetRptSummaryInOutSupPivotAsync(RptSummaryInOutSupPivotFilter f);
    Task<PagedResult<RptSummaryInPivotRow>> GetRptSummaryInPivotAsync(RptSummaryInPivotFilter f);
    Task<PagedResult<RptSummaryInAndReturnSupRow>> GetRptSummaryInAndReturnSupAsync(RptSummaryInAndReturnSupFilter f);
    Task<RptSummaryQtyInvByPeriodResult> GetRptSummaryQtyInvByPeriodAsync(RptSummaryQtyInvByPeriodFilter f);

    // Màn 11: Mst_Brand
    Task<PagedResult<MstBrand>> SearchBrandsAsync(MstMasterFilter f);
    Task<MstBrand?> GetBrandAsync(string brandCode);
    Task<MstBrand> CreateBrandAsync(MstBrand input, string actor);
    Task<MstBrand> UpdateBrandAsync(string brandCode, MstBrandUpdateReq req, string actor);
    Task<BizOpResult> DeleteBrandAsync(string brandCode, string actor);
    Task<int> DeleteBrandsMultiAsync(List<string> brandCodes, string actor);

    // Màn 12: Sys_Access / GetFunction
    Task<List<SysObject>> GetSysMenusAsync();
    Task<List<SysObject>> GetSysFuncsAsync();
    Task<List<string>> GetMenuFunctionsAsync(string menuCode);
    Task<List<SysObjectInMenu>> SaveMenuFunctionsAsync(SysAccessMenuFuncSaveReq req, string actor);
    Task<List<SysMenuGroupAccessRow>> GetMenuGroupAccessAsync(string menuCode);
    Task<List<Customer>> GetCustomersAsync();
}

public sealed class TurboBWave3Service(AppDbContext db) : ITurboBWave3Service
{
    private static string NormCode(string? s) => (s ?? "").Trim().ToUpperInvariant();

    private static string RemoveDiacritics(string text)
    {
        var norm = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(norm.Length);
        foreach (var c in norm)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c == 'đ' ? 'd' : c == 'Đ' ? 'D' : c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool MatchText(string? source, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        if (string.IsNullOrEmpty(source)) return false;
        return RemoveDiacritics(source).Contains(RemoveDiacritics(query.Trim()), StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> SplitCsvCodes(string? csv)
        => string.IsNullOrWhiteSpace(csv)
            ? []
            : csv.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .Select(NormCode)
                 .Distinct()
                 .ToList();

    private static DateTime DocEffectiveTime(StockDoc d) => d.ApprovedAt ?? d.Date;

    // ═══════════════════════════════════════════════════════════
    // MÀN 1: Rpt_Inv_InventoryBalance_ByInvCodeLeaf
    // ═══════════════════════════════════════════════════════════

    public async Task<RptInvBalanceByInvCodeLeafResult> GetRptInvInventoryBalanceByInvCodeLeafAsync(RptInvBalanceByInvCodeLeafFilter f)
    {
        var asOf = (f.ReportDateUTC ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var warehouses = await db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync();
        var mstInvs = await db.MstInventories.AsNoTracking().ToListAsync();
        var flagInOutInvs = mstInvs.Where(m => m.FlagInOut).ToList();
        var parentCodes = flagInOutInvs
            .Where(m => !string.IsNullOrWhiteSpace(m.InvCodeParent))
            .Select(m => NormCode(m.InvCodeParent!))
            .ToHashSet();
        var leafMstCodes = flagInOutInvs
            .Where(m => !parentCodes.Contains(NormCode(m.InvCode)))
            .Select(m => NormCode(m.InvCode))
            .ToHashSet();

        var products = await db.Products.AsNoTracking().ToDictionaryAsync(p => p.Id);
        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync();

        var docQuery = docs.Where(d => DocEffectiveTime(d) <= asOf);
        if (!string.IsNullOrWhiteSpace(f.BusinessGroupCode))
        {
            var bg = NormCode(f.BusinessGroupCode);
            docQuery = docQuery.Where(d => NormCode(d.BusinessGroupCode) == bg);
        }

        // Tính tồn kho theo (WarehouseId, ProductId)
        var balMap = new Dictionary<(int whId, int prodId), decimal>();
        foreach (var d in docQuery)
        {
            foreach (var l in d.Lines)
            {
                if (d.ToWarehouseId.HasValue)
                {
                    var key = (d.ToWarehouseId.Value, l.ProductId);
                    balMap[key] = balMap.GetValueOrDefault(key) + l.Quantity;
                }
                if (d.FromWarehouseId.HasValue)
                {
                    var key = (d.FromWarehouseId.Value, l.ProductId);
                    balMap[key] = balMap.GetValueOrDefault(key) - l.Quantity;
                }
            }
        }

        var orgId = warehouses.FirstOrDefault()?.OrgId ?? Guid.Empty;
        var leafWhs = mstInvs.Count > 0
            ? warehouses.Where(w => leafMstCodes.Contains(NormCode(w.Code)) || (!mstInvs.Any(m => NormCode(m.InvCode) == NormCode(w.Code)) && !parentCodes.Contains(NormCode(w.Code)))).ToList()
            : warehouses;

        var rawRows = new List<(string InvCode, string InvName, decimal TotalValInv)>();
        foreach (var wh in leafWhs)
        {
            decimal totalVal = 0m;
            foreach (var kv in balMap.Where(x => x.Key.whId == wh.Id && x.Value != 0m))
            {
                var cost = products.TryGetValue(kv.Key.prodId, out var pr) ? pr.CostPrice : 0m;
                totalVal += Math.Round(kv.Value * cost, 0);
            }
            if (totalVal > 0m || balMap.Any(x => x.Key.whId == wh.Id))
                rawRows.Add((wh.Code, wh.Name, totalVal));
        }

        var grandTotal = rawRows.Sum(r => r.TotalValInv);
        var rows = rawRows
            .Select(r => new RptInvBalanceByInvCodeLeafRow(
                orgId,
                r.InvCode,
                r.InvName,
                r.TotalValInv,
                grandTotal > 0m ? Math.Round(r.TotalValInv / grandTotal * 100m, 2) : 0m))
            .OrderByDescending(r => r.TotalValInv)
            .ThenBy(r => r.InvCode)
            .ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var paged = new PagedResult<RptInvBalanceByInvCodeLeafRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);

        return new RptInvBalanceByInvCodeLeafResult(paged, grandTotal, rows.Sum(r => r.InvPercent));
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 2: Rpt_Inv_InventoryBalance_ByStorageMonth
    // ═══════════════════════════════════════════════════════════

    private static (string Code, string Name, int Order) ClassifyStorageMonth(int storageDay)
    {
        if (storageDay < 90) return ("0TO3MONTH", "< 3 tháng", 1);
        if (storageDay < 180) return ("3TO6MONTH", "3-6 tháng", 2);
        if (storageDay < 360) return ("6TO12MONTH", "6 tháng - 1 năm", 3);
        if (storageDay < 720) return ("12TO24MONTH", "1-2 năm", 4);
        return ("24TOXMONTH", ">2 năm", 5);
    }

    public async Task<RptInvBalanceByStorageMonthResult> GetRptInvInventoryBalanceByStorageMonthAsync(RptInvBalanceByStorageMonthFilter f)
    {
        var asOf = (f.ReportDateUTC ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var products = await db.Products.AsNoTracking().ToListAsync();
        var groups = await db.MstProductGroups.AsNoTracking().ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g);
        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync();

        var validDocs = docs.Where(d => DocEffectiveTime(d) <= asOf).ToList();
        var qtyByProd = new Dictionary<int, decimal>();
        var lastInByProd = new Dictionary<int, DateTime>();

        foreach (var d in validDocs)
        {
            var eff = DocEffectiveTime(d);
            foreach (var l in d.Lines)
            {
                if (d.ToWarehouseId.HasValue)
                {
                    qtyByProd[l.ProductId] = qtyByProd.GetValueOrDefault(l.ProductId) + l.Quantity;
                    if (d.Type == DocType.In && (!lastInByProd.TryGetValue(l.ProductId, out var prev) || eff > prev))
                        lastInByProd[l.ProductId] = eff;
                }
                if (d.FromWarehouseId.HasValue)
                    qtyByProd[l.ProductId] = qtyByProd.GetValueOrDefault(l.ProductId) - l.Quantity;
            }
        }

        var grpFilter = string.IsNullOrWhiteSpace(f.ProductGroupCode) ? null : NormCode(f.ProductGroupCode);
        var orgId = products.FirstOrDefault()?.OrgId ?? Guid.Empty;

        var buckets = new Dictionary<(string grpCode, string storageMonth), (string grpName, string grpDesc, string storageName, int order, decimal val)>();
        foreach (var p in products)
        {
            var grpCode = NormCode(p.ProductGrpCode ?? p.Category ?? "KHAC");
            if (grpFilter != null && grpCode != grpFilter) continue;

            var qty = qtyByProd.GetValueOrDefault(p.Id);
            if (qty <= 0m) continue;

            var lastIn = lastInByProd.TryGetValue(p.Id, out var dIn) ? dIn : p.CreatedAt;
            var storageDays = Math.Max(0, (int)(asOf.Date - lastIn.Date).TotalDays);
            var (smCode, smName, smOrder) = ClassifyStorageMonth(storageDays);
            var val = Math.Round(qty * p.CostPrice, 0);

            groups.TryGetValue(grpCode, out var grpInfo);
            var grpName = grpInfo?.ProductGrpName ?? p.ProductGrpCode ?? p.Category ?? "Khác";
            var grpDesc = grpInfo?.ProductGrpDesc ?? grpName;

            var key = (grpCode, smCode);
            if (buckets.TryGetValue(key, out var cur))
                buckets[key] = (cur.grpName, cur.grpDesc, cur.storageName, cur.order, cur.val + val);
            else
                buckets[key] = (grpName, grpDesc, smName, smOrder, val);
        }

        var grandTotal = buckets.Values.Sum(x => x.val);
        var rows = buckets
            .OrderBy(kv => kv.Value.order)
            .ThenBy(kv => kv.Key.grpCode)
            .Select(kv => new RptInvBalanceByStorageMonthRow(
                orgId,
                kv.Key.grpCode,
                kv.Value.grpName,
                kv.Value.grpDesc,
                kv.Key.storageMonth,
                kv.Value.storageName,
                kv.Value.val,
                grandTotal > 0m ? Math.Round(kv.Value.val / grandTotal * 100m, 2) : 0m))
            .ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var paged = new PagedResult<RptInvBalanceByStorageMonthRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);

        return new RptInvBalanceByStorageMonthResult(paged, grandTotal, rows.Sum(r => r.InvPercent));
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 3: Rpt_Inv_InventoryBalance_Extend
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvBalanceExtendRow>> GetRptInvInventoryBalanceExtendAsync(RptInvBalanceExtendFilter f)
    {
        var asOf = (f.ReportDateUTC ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var invCodesFilter = SplitCsvCodes(f.InvCodes);
        var grpFilter = string.IsNullOrWhiteSpace(f.ProductGroupCode) ? null : NormCode(f.ProductGroupCode);

        var warehouses = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id);
        var products = await db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status != DocStatus.Cancelled)
            .ToListAsync();

        var rows = new List<RptInvBalanceExtendRow>();
        foreach (var p in products)
        {
            if (grpFilter != null && NormCode(p.ProductGrpCode ?? p.Category) != grpFilter) continue;
            if (!string.IsNullOrWhiteSpace(f.ProductCode) &&
                !MatchText(p.Code, f.ProductCode) &&
                !MatchText(p.ProductCodeUser, f.ProductCode) &&
                !MatchText(p.Name, f.ProductCode))
                continue;

            decimal qtyTotalOk = 0m;
            decimal qtyBlockOk = 0m;
            decimal qtyBackOrder = 0m;
            var whCodesWithQty = new HashSet<string>();

            foreach (var d in docs)
            {
                if (DocEffectiveTime(d) > asOf) continue;
                foreach (var l in d.Lines.Where(x => x.ProductId == p.Id))
                {
                    var toWhCode = d.ToWarehouseId.HasValue && warehouses.TryGetValue(d.ToWarehouseId.Value, out var tw) ? NormCode(tw.Code) : null;
                    var fromWhCode = d.FromWarehouseId.HasValue && warehouses.TryGetValue(d.FromWarehouseId.Value, out var fw) ? NormCode(fw.Code) : null;

                    bool matchTo = toWhCode != null && (invCodesFilter.Count == 0 || invCodesFilter.Contains(toWhCode));
                    bool matchFrom = fromWhCode != null && (invCodesFilter.Count == 0 || invCodesFilter.Contains(fromWhCode));

                    if (d.Status == DocStatus.Posted)
                    {
                        if (matchTo) { qtyTotalOk += l.Quantity; whCodesWithQty.Add(toWhCode!); }
                        if (matchFrom) { qtyTotalOk -= l.Quantity; whCodesWithQty.Add(fromWhCode!); }
                    }
                    else if (d.Status == DocStatus.Draft)
                    {
                        if (d.Type == DocType.Out && matchFrom) qtyBlockOk += l.Quantity;
                        if (d.Type == DocType.In && matchTo) qtyBackOrder += l.Quantity;
                    }
                }
            }

            var qtyAvailOk = qtyTotalOk - qtyBlockOk;
            var qtyStockExt = qtyAvailOk + qtyBackOrder;
            var listInv = whCodesWithQty.Count > 0
                ? string.Join(",", whCodesWithQty.OrderBy(x => x))
                : string.Join(",", warehouses.Values.Select(w => w.Code).OrderBy(x => x));

            rows.Add(new RptInvBalanceExtendRow(
                p.OrgId,
                listInv,
                p.Code,
                p.ProductCodeBase ?? p.Code,
                p.ProductCodeRoot ?? p.Code,
                p.ProductCodeUser ?? p.Code,
                p.Name,
                p.ProductNameEn,
                p.FlagLot,
                p.FlagSerial,
                p.ProductType,
                p.Uom,
                p.ValConvert <= 0m ? 1m : p.ValConvert,
                qtyTotalOk,
                qtyBlockOk,
                qtyAvailOk,
                qtyBackOrder,
                qtyStockExt,
                p.MinStock,
                p.MaxStock));
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptInvBalanceExtendRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 4: Rpt_InvBalLot_MaxExpiredDateByInv
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvBalLotMaxExpiredRow>> GetRptInvBalLotMaxExpiredDateByInvAsync(RptInvBalLotMaxExpiredFilter f)
    {
        var invCodesFilter = SplitCsvCodes(f.InvCodes);
        var grpFilter = string.IsNullOrWhiteSpace(f.ProductGroupCode) ? null : NormCode(f.ProductGroupCode);

        var lots = await db.InvBalanceLots
            .AsNoTracking()
            .Include(l => l.Warehouse)
            .Include(l => l.Product)
            .OrderBy(l => l.ExpiredDate ?? DateTime.MaxValue)
            .ThenBy(l => l.ProductLotNo)
            .ToListAsync();

        var groups = await db.MstProductGroups.AsNoTracking().ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g.ProductGrpName);

        var lastInDocs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted && d.Type == DocType.In)
            .ToListAsync();

        var lastInByLot = new Dictionary<(int prodId, string lotNo), DateTime>();
        var lastInByProd = new Dictionary<int, DateTime>();
        foreach (var d in lastInDocs)
        {
            var eff = DocEffectiveTime(d);
            foreach (var l in d.Lines)
            {
                if (!lastInByProd.TryGetValue(l.ProductId, out var pDate) || eff > pDate)
                    lastInByProd[l.ProductId] = eff;
                if (!string.IsNullOrWhiteSpace(l.LotNo))
                {
                    var key = (l.ProductId, NormCode(l.LotNo));
                    if (!lastInByLot.TryGetValue(key, out var lDate) || eff > lDate)
                        lastInByLot[key] = eff;
                }
            }
        }

        var rows = new List<RptInvBalLotMaxExpiredRow>();
        foreach (var lot in lots)
        {
            var p = lot.Product;
            if (p == null) continue;
            var whCode = NormCode(lot.Warehouse?.Code ?? lot.InvCode);
            if (invCodesFilter.Count > 0 && !invCodesFilter.Contains(whCode) && !invCodesFilter.Contains(NormCode(lot.InvCode)))
                continue;

            var grpCode = NormCode(p.ProductGrpCode ?? p.Category ?? "");
            if (grpFilter != null && grpCode != grpFilter) continue;

            if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) &&
                !MatchText(p.Code, f.ProductCodeUser) &&
                !MatchText(p.ProductCodeUser, f.ProductCodeUser) &&
                !MatchText(p.Name, f.ProductCodeUser) &&
                !MatchText(lot.ProductLotNo, f.ProductCodeUser))
                continue;

            var lastIn = lastInByLot.TryGetValue((p.Id, NormCode(lot.ProductLotNo)), out var dtLot)
                ? dtLot
                : (lastInByProd.TryGetValue(p.Id, out var dtProd) ? dtProd : lot.ProductionDate ?? lot.UpdatedAt);

            var qtyDayInv = Math.Max(0, (int)(DateTime.Today - lastIn.Date).TotalDays);
            var grpName = groups.TryGetValue(grpCode, out var gn) ? gn : (p.ProductGrpCode ?? p.Category ?? "");

            rows.Add(new RptInvBalLotMaxExpiredRow(
                lot.OrgId,
                p.Code,
                p.ProductCodeUser ?? p.Code,
                p.Name,
                p.Uom,
                lot.ProductLotNo,
                lot.Warehouse?.Code ?? lot.InvCode,
                p.ProductGrpCode ?? p.Category ?? "",
                grpName,
                lastIn,
                lot.ExpiredDate,
                qtyDayInv,
                lot.QtyTotalOk,
                lot.QtyBlockOk,
                Math.Max(0m, lot.QtyTotalOk - lot.QtyBlockOk)));
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptInvBalLotMaxExpiredRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 5: Rpt_MapDeliveryOrder_ByInvFIOut
    // ═══════════════════════════════════════════════════════════

    public async Task<RptMapDeliveryOrderResult> GetRptMapDeliveryOrderByInvFIOutAsync(RptMapDeliveryOrderFilter f)
    {
        var today = DateTime.Today;
        var from = (f.DateFrom ?? today.AddDays(-7)).Date;
        var to = (f.DateTo ?? today.AddDays(7)).Date;
        if (to < from) to = from;
        if ((to - from).TotalDays > 60) to = from.AddDays(60);

        var listDates = Enumerable.Range(0, (to - from).Days + 1).Select(d => from.AddDays(d)).ToList();

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.Out && d.Status != DocStatus.Cancelled)
            .OrderByDescending(d => d.Date)
            .ToListAsync();

        var customers = await db.Customers.AsNoTracking().ToListAsync();
        var cusByCode = customers
            .Where(c => !string.IsNullOrWhiteSpace(c.CustomerCode))
            .GroupBy(c => NormCode(c.CustomerCode))
            .ToDictionary(g => g.Key, g => g.First());
        var cusBySys = customers
            .Where(c => !string.IsNullOrWhiteSpace(c.CustomerCodeSys))
            .GroupBy(c => NormCode(c.CustomerCodeSys))
            .ToDictionary(g => g.Key, g => g.First());

        var rows = new List<RptMapDeliveryOrderRow>();
        foreach (var d in docs)
        {
            var rptDate = d.Date.Date;
            if (rptDate < from || rptDate > to) continue;

            Customer? cus = null;
            if (!string.IsNullOrWhiteSpace(d.CustomerCode))
            {
                var cNorm = NormCode(d.CustomerCode);
                if (!cusByCode.TryGetValue(cNorm, out cus))
                    cusBySys.TryGetValue(cNorm, out cus);
            }

            var areaCode = d.AreaCode ?? d.ShippingAreaCode ?? cus?.AreaCode ?? "";
            if (!string.IsNullOrWhiteSpace(f.AreaCode) && NormCode(areaCode) != NormCode(f.AreaCode)) continue;

            var cusCode = cus?.CustomerCode ?? d.CustomerCode ?? "";
            var cusName = cus?.CustomerName ?? d.PartnerName ?? "";
            if (!string.IsNullOrWhiteSpace(f.CustomerCode) &&
                !MatchText(cusCode, f.CustomerCode) &&
                !MatchText(cusName, f.CustomerCode))
                continue;

            foreach (var l in d.Lines)
            {
                var p = l.Product;
                var pUser = p.ProductCodeUser ?? p.Code;
                if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) &&
                    !MatchText(pUser, f.ProductCodeUser) &&
                    !MatchText(p.Name, f.ProductCodeUser))
                    continue;

                var status = d.SkycicStatus;
                var isDelay = status == "PENDING" && d.CreatedAt.Date <= today && l.Quantity > 0;
                rows.Add(new RptMapDeliveryOrderRow(
                    areaCode,
                    areaCode,
                    cus?.AreaName ?? areaCode,
                    cus?.CustomerCodeSys ?? d.CustomerCode,
                    cusCode,
                    cusName,
                    d.Code,
                    p.Code,
                    pUser,
                    p.Name,
                    l.UnitCode ?? p.Uom,
                    l.Quantity,
                    status,
                    d.ProfileStatus,
                    d.CreatedAt,
                    rptDate.ToString("yyyy-MM-dd"),
                    isDelay));
            }
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var paged = new PagedResult<RptMapDeliveryOrderRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);

        return new RptMapDeliveryOrderResult(paged, listDates, today);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 6: Rpt_Summary_In_Out
    // ═══════════════════════════════════════════════════════════

    public async Task<RptSummaryInOutResult> GetRptSummaryInOutAsync(RptSummaryInOutFilter f)
    {
        var year = f.YearRpt ?? DateTime.Today.Year;
        var products = await db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        Product? targetProduct = null;
        if (!string.IsNullOrWhiteSpace(f.ProductCodeUser))
        {
            var norm = NormCode(f.ProductCodeUser);
            targetProduct = products.FirstOrDefault(p => NormCode(p.ProductCodeUser ?? p.Code) == norm || NormCode(p.Code) == norm)
                ?? products.FirstOrDefault(p => MatchText(p.ProductCodeUser, f.ProductCodeUser) || MatchText(p.Name, f.ProductCodeUser));
        }

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted && (d.Type == DocType.In || d.Type == DocType.Out))
            .ToListAsync();

        var inMonths = new decimal[13];
        var outMonths = new decimal[13];

        foreach (var d in docs)
        {
            var eff = DocEffectiveTime(d);
            if (eff.Year != year) continue;
            foreach (var l in d.Lines)
            {
                if (targetProduct != null && l.ProductId != targetProduct.Id) continue;
                if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) && targetProduct == null) continue;
                if (d.Type == DocType.In) inMonths[eff.Month] += l.Quantity;
                else if (d.Type == DocType.Out) outMonths[eff.Month] += l.Quantity;
            }
        }

        var orgId = targetProduct?.OrgId ?? products.FirstOrDefault()?.OrgId ?? Guid.Empty;
        var pCode = targetProduct?.Code ?? (string.IsNullOrWhiteSpace(f.ProductCodeUser) ? "ALL" : f.ProductCodeUser.Trim());

        var rows = new List<RptSummaryInOutRow>
        {
            new(orgId, pCode, "IN",
                inMonths[1], inMonths[2], inMonths[3], inMonths[4], inMonths[5], inMonths[6],
                inMonths[7], inMonths[8], inMonths[9], inMonths[10], inMonths[11], inMonths[12]),
            new(orgId, pCode, "OUT",
                outMonths[1], outMonths[2], outMonths[3], outMonths[4], outMonths[5], outMonths[6],
                outMonths[7], outMonths[8], outMonths[9], outMonths[10], outMonths[11], outMonths[12])
        };

        return new RptSummaryInOutResult(
            year,
            targetProduct?.ProductCodeUser ?? targetProduct?.Code ?? f.ProductCodeUser,
            targetProduct?.Name ?? (string.IsNullOrWhiteSpace(f.ProductCodeUser) ? "Tất cả hàng hóa" : null),
            targetProduct?.Uom,
            rows);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 7: Rpt_Summary_In_Out_Sup_Pivot
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptSummaryInOutSupPivotRow>> GetRptSummaryInOutSupPivotAsync(RptSummaryInOutSupPivotFilter f)
    {
        var invFilter = SplitCsvCodes(f.InvCodes);
        var grpFilter = string.IsNullOrWhiteSpace(f.ProductGroupCode) ? null : NormCode(f.ProductGroupCode);
        var cusFilter = string.IsNullOrWhiteSpace(f.CustomerCodeSys) ? null : NormCode(f.CustomerCodeSys);

        var docs = await db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Status == DocStatus.Posted && (d.Type == DocType.In || d.Type == DocType.Out))
            .AsNoTracking()
            .OrderByDescending(d => d.ApprovedAt ?? d.Date)
            .ToListAsync();

        var customers = await db.Customers.AsNoTracking().ToListAsync();
        var cusByCode = customers.Where(c => !string.IsNullOrWhiteSpace(c.CustomerCode)).GroupBy(c => NormCode(c.CustomerCode)).ToDictionary(g => g.Key, g => g.First());
        var cusBySys = customers.Where(c => !string.IsNullOrWhiteSpace(c.CustomerCodeSys)).GroupBy(c => NormCode(c.CustomerCodeSys)).ToDictionary(g => g.Key, g => g.First());
        var inTypes = await db.MstInvInTypes.ToDictionaryAsync(t => NormCode(t.InvInType), t => t.InvInTypeName);
        var outTypes = await db.MstInvOutTypes.ToDictionaryAsync(t => NormCode(t.InvOutType), t => t.InvOutTypeName);
        var prodGroups = await db.MstProductGroups.ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g);
        var units = await db.MstUnits.ToDictionaryAsync(u => NormCode(u.UnitCode), u => u.UnitName);

        var rows = new List<RptSummaryInOutSupPivotRow>();
        foreach (var d in docs)
        {
            var appr = DocEffectiveTime(d);
            if (f.ApprDTimeUTCFrom.HasValue && appr < f.ApprDTimeUTCFrom.Value.Date) continue;
            if (f.ApprDTimeUTCTo.HasValue && appr > f.ApprDTimeUTCTo.Value.Date.AddDays(1).AddTicks(-1)) continue;

            var wh = d.Type == DocType.In ? d.ToWarehouse : d.FromWarehouse;
            var invCode = wh?.Code ?? "";
            if (invFilter.Count > 0 && !invFilter.Contains(NormCode(invCode))) continue;

            Customer? cus = null;
            if (!string.IsNullOrWhiteSpace(d.CustomerCode))
            {
                var cn = NormCode(d.CustomerCode);
                if (!cusByCode.TryGetValue(cn, out cus)) cusBySys.TryGetValue(cn, out cus);
            }
            var cusSys = cus?.CustomerCodeSys ?? d.CustomerCode;
            if (cusFilter != null && NormCode(cusSys) != cusFilter && NormCode(cus?.CustomerCode) != cusFilter) continue;

            var isIn = d.Type == DocType.In;
            var invTypeCode = d.InvType ?? (isIn ? "NHAP_MUA" : "XUAT_BAN");
            string? invInType = isIn ? invTypeCode : null;
            string? invOutType = !isIn ? invTypeCode : null;
            string? invInName = isIn && inTypes.TryGetValue(NormCode(invTypeCode), out var inN) ? inN : (isIn ? invTypeCode : null);
            string? invOutName = !isIn && outTypes.TryGetValue(NormCode(invTypeCode), out var outN) ? outN : (!isIn ? invTypeCode : null);

            foreach (var l in d.Lines)
            {
                var p = l.Product;
                var grpCode = NormCode(p.ProductGrpCode ?? p.Category ?? "");
                if (grpFilter != null && grpCode != grpFilter) continue;
                var pUser = p.ProductCodeUser ?? p.Code;
                if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) &&
                    !MatchText(pUser, f.ProductCodeUser) &&
                    !MatchText(p.Name, f.ProductCodeUser))
                    continue;

                prodGroups.TryGetValue(grpCode, out var grp);
                var unitCode = l.UnitCode ?? p.Uom;
                var unitName = units.TryGetValue(NormCode(unitCode), out var un) ? un : unitCode;

                rows.Add(new RptSummaryInOutSupPivotRow(
                    d.Code,
                    appr,
                    invCode,
                    wh?.Name ?? "",
                    cusSys,
                    cus?.CustomerCode ?? d.CustomerCode,
                    cus?.CustomerName ?? d.PartnerName,
                    cus?.AreaCode ?? d.AreaCode,
                    cus?.AreaName,
                    cus?.ProvinceCode,
                    cus?.ProvinceName,
                    p.Code,
                    pUser,
                    p.Name,
                    isIn ? "IN" : "OUT",
                    isIn ? "Nhập kho" : "Xuất kho",
                    invTypeCode,
                    isIn ? invInName : invOutName,
                    p.ProductGrpCode ?? p.Category,
                    grp?.ProductGrpName ?? p.ProductGrpCode ?? p.Category,
                    grp?.ProductGrpDesc ?? p.Category,
                    l.Quantity,
                    unitCode,
                    unitName,
                    invInType,
                    invInName,
                    invOutType,
                    invOutName));
            }
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptSummaryInOutSupPivotRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 8: Rpt_Summary_In_Pivot
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptSummaryInPivotRow>> GetRptSummaryInPivotAsync(RptSummaryInPivotFilter f)
    {
        var invFilter = SplitCsvCodes(f.InvCodes);
        var grpFilter = string.IsNullOrWhiteSpace(f.ProductGroupCode) ? null : NormCode(f.ProductGroupCode);

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Status == DocStatus.Posted && d.Type == DocType.In)
            .OrderByDescending(d => d.ApprovedAt ?? d.Date)
            .ToListAsync();

        var inTypes = await db.MstInvInTypes.AsNoTracking().ToDictionaryAsync(t => NormCode(t.InvInType), t => t.InvInTypeName);
        var prodGroups = await db.MstProductGroups.ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g);
        var units = await db.MstUnits.ToDictionaryAsync(u => NormCode(u.UnitCode), u => u.UnitName);

        var rows = new List<RptSummaryInPivotRow>();
        foreach (var d in docs)
        {
            var appr = DocEffectiveTime(d);
            if (f.ApprDTimeUTCFrom.HasValue && appr < f.ApprDTimeUTCFrom.Value.Date) continue;
            if (f.ApprDTimeUTCTo.HasValue && appr > f.ApprDTimeUTCTo.Value.Date.AddDays(1).AddTicks(-1)) continue;

            var invCode = d.ToWarehouse?.Code ?? "";
            if (invFilter.Count > 0 && !invFilter.Contains(NormCode(invCode))) continue;

            var invInType = d.InvType ?? "NHAP_MUA";
            var invInName = inTypes.TryGetValue(NormCode(invInType), out var inN) ? inN : invInType;

            foreach (var l in d.Lines)
            {
                var p = l.Product;
                var grpCode = NormCode(p.ProductGrpCode ?? p.Category ?? "");
                if (grpFilter != null && grpCode != grpFilter) continue;
                var pUser = p.ProductCodeUser ?? p.Code;
                if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) &&
                    !MatchText(pUser, f.ProductCodeUser) &&
                    !MatchText(p.Name, f.ProductCodeUser))
                    continue;

                prodGroups.TryGetValue(grpCode, out var grp);
                var unitCode = l.UnitCode ?? p.Uom;
                var unitName = units.TryGetValue(NormCode(unitCode), out var un) ? un : unitCode;

                rows.Add(new RptSummaryInPivotRow(
                    d.Code,
                    appr,
                    invCode,
                    d.ToWarehouse?.Name ?? "",
                    d.CustomerCode,
                    d.CustomerCode,
                    d.PartnerName,
                    p.Code,
                    pUser,
                    p.Name,
                    "IN",
                    "Nhập kho",
                    invInType,
                    invInName,
                    p.ProductGrpCode ?? p.Category,
                    grp?.ProductGrpName ?? p.ProductGrpCode ?? p.Category,
                    grp?.ProductGrpDesc ?? p.Category,
                    l.Quantity,
                    unitCode,
                    unitName,
                    invInType,
                    invInName));
            }
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptSummaryInPivotRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 9: Rpt_Summary_InAndReturnSup
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptSummaryInAndReturnSupRow>> GetRptSummaryInAndReturnSupAsync(RptSummaryInAndReturnSupFilter f)
    {
        var cusFilter = string.IsNullOrWhiteSpace(f.CustomerCodeSys) ? null : NormCode(f.CustomerCodeSys);

        var inDocs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Status == DocStatus.Posted && d.Type == DocType.In)
            .ToListAsync();

        var retSups = await db.InvReturnSups
            .AsNoTracking()
            .Include(r => r.Lines).ThenInclude(l => l.Product)
            .Where(r => r.Status == InvFormStatus.Approve)
            .ToListAsync();

        var customers = await db.Customers.AsNoTracking().ToListAsync();
        var cusByCode = customers.Where(c => !string.IsNullOrWhiteSpace(c.CustomerCode)).GroupBy(c => NormCode(c.CustomerCode)).ToDictionary(g => g.Key, g => g.First());
        var cusBySys = customers.Where(c => !string.IsNullOrWhiteSpace(c.CustomerCodeSys)).GroupBy(c => NormCode(c.CustomerCodeSys)).ToDictionary(g => g.Key, g => g.First());

        var map = new Dictionary<(string cusCode, int prodId), (Guid orgId, string prodCode, string prodUser, string cusSys, string cusName, decimal qtyIn, decimal qtyRet)>();

        foreach (var d in inDocs)
        {
            var eff = DocEffectiveTime(d);
            if (f.ApprDTimeUTCFrom.HasValue && eff < f.ApprDTimeUTCFrom.Value.Date) continue;
            if (f.ApprDTimeUTCTo.HasValue && eff > f.ApprDTimeUTCTo.Value.Date.AddDays(1).AddTicks(-1)) continue;

            Customer? cus = null;
            if (!string.IsNullOrWhiteSpace(d.CustomerCode))
            {
                var cn = NormCode(d.CustomerCode);
                if (!cusByCode.TryGetValue(cn, out cus)) cusBySys.TryGetValue(cn, out cus);
            }
            var cCode = NormCode(cus?.CustomerCode ?? d.CustomerCode ?? "KHAC");
            var cSys = cus?.CustomerCodeSys ?? d.CustomerCode ?? cCode;
            var cName = cus?.CustomerName ?? d.PartnerName ?? "Nhà cung cấp lẻ";
            if (cusFilter != null && NormCode(cSys) != cusFilter && cCode != cusFilter) continue;

            foreach (var l in d.Lines)
            {
                var p = l.Product;
                var pUser = p.ProductCodeUser ?? p.Code;
                if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) &&
                    !MatchText(pUser, f.ProductCodeUser) &&
                    !MatchText(p.Name, f.ProductCodeUser))
                    continue;

                var key = (cCode, p.Id);
                if (map.TryGetValue(key, out var cur))
                    map[key] = (cur.orgId, cur.prodCode, cur.prodUser, cur.cusSys, cur.cusName, cur.qtyIn + l.Quantity, cur.qtyRet);
                else
                    map[key] = (d.OrgId, p.Code, pUser, cSys, cName, l.Quantity, 0m);
            }
        }

        foreach (var r in retSups)
        {
            var eff = r.ApprovedAt ?? r.CreatedAt;
            if (f.ApprDTimeUTCFrom.HasValue && eff < f.ApprDTimeUTCFrom.Value.Date) continue;
            if (f.ApprDTimeUTCTo.HasValue && eff > f.ApprDTimeUTCTo.Value.Date.AddDays(1).AddTicks(-1)) continue;

            Customer? cus = null;
            if (!string.IsNullOrWhiteSpace(r.CustomerCode))
            {
                var cn = NormCode(r.CustomerCode);
                if (!cusByCode.TryGetValue(cn, out cus)) cusBySys.TryGetValue(cn, out cus);
            }
            var cCode = NormCode(cus?.CustomerCode ?? r.CustomerCode ?? "KHAC");
            var cSys = cus?.CustomerCodeSys ?? r.CustomerCode ?? cCode;
            var cName = cus?.CustomerName ?? r.CustomerName ?? "Nhà cung cấp lẻ";
            if (cusFilter != null && NormCode(cSys) != cusFilter && cCode != cusFilter) continue;

            foreach (var l in r.Lines)
            {
                var p = l.Product;
                var pUser = p.ProductCodeUser ?? p.Code;
                if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) &&
                    !MatchText(pUser, f.ProductCodeUser) &&
                    !MatchText(p.Name, f.ProductCodeUser))
                    continue;

                var key = (cCode, p.Id);
                if (map.TryGetValue(key, out var cur))
                    map[key] = (cur.orgId, cur.prodCode, cur.prodUser, cur.cusSys, cur.cusName, cur.qtyIn, cur.qtyRet + l.Qty);
                else
                    map[key] = (r.OrgId, p.Code, pUser, cSys, cName, 0m, l.Qty);
            }
        }

        var rows = map
            .Select(kv => new RptSummaryInAndReturnSupRow(
                kv.Value.orgId,
                kv.Value.prodCode,
                kv.Value.prodUser,
                kv.Key.cusCode,
                kv.Value.cusSys,
                kv.Value.cusName,
                kv.Value.qtyIn,
                kv.Value.qtyRet,
                kv.Value.qtyIn - kv.Value.qtyRet))
            .OrderByDescending(r => r.TotalQtyRemain)
            .ThenBy(r => r.CustomerName)
            .ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptSummaryInAndReturnSupRow>(
            rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 10: Rpt_Summary_QtyInvByPeriod
    // ═══════════════════════════════════════════════════════════

    public async Task<RptSummaryQtyInvByPeriodResult> GetRptSummaryQtyInvByPeriodAsync(RptSummaryQtyInvByPeriodFilter f)
    {
        var year = f.YearRpt ?? DateTime.Today.Year;
        var products = await db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        Product? targetProduct = null;
        if (!string.IsNullOrWhiteSpace(f.ProductCodeUser))
        {
            var norm = NormCode(f.ProductCodeUser);
            targetProduct = products.FirstOrDefault(p => NormCode(p.ProductCodeUser ?? p.Code) == norm || NormCode(p.Code) == norm)
                ?? products.FirstOrDefault(p => MatchText(p.ProductCodeUser, f.ProductCodeUser) || MatchText(p.Name, f.ProductCodeUser));
        }

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync();

        var monthlyTotals = new decimal[13];
        for (var m = 1; m <= 12; m++)
        {
            var monthEnd = new DateTime(year, m, DateTime.DaysInMonth(year, m), 23, 59, 59, 999);
            decimal bal = 0m;
            foreach (var d in docs)
            {
                if (DocEffectiveTime(d) > monthEnd) continue;
                foreach (var l in d.Lines)
                {
                    if (targetProduct != null && l.ProductId != targetProduct.Id) continue;
                    if (!string.IsNullOrWhiteSpace(f.ProductCodeUser) && targetProduct == null) continue;
                    if (d.ToWarehouseId.HasValue) bal += l.Quantity;
                    if (d.FromWarehouseId.HasValue) bal -= l.Quantity;
                }
            }
            monthlyTotals[m] = bal;
        }

        var orgId = targetProduct?.OrgId ?? products.FirstOrDefault()?.OrgId ?? Guid.Empty;
        var pCode = targetProduct?.Code ?? (string.IsNullOrWhiteSpace(f.ProductCodeUser) ? "ALL" : f.ProductCodeUser.Trim());
        var pBase = targetProduct?.ProductCodeBase ?? pCode;
        var unitCode = targetProduct?.Uom ?? "cái";
        var unitRec = await db.MstUnits.FirstOrDefaultAsync(u => u.UnitCode == NormCode(unitCode));

        var rows = new List<RptSummaryQtyInvByPeriodRow>
        {
            new(orgId, pCode, pBase,
                monthlyTotals[1], monthlyTotals[2], monthlyTotals[3], monthlyTotals[4],
                monthlyTotals[5], monthlyTotals[6], monthlyTotals[7], monthlyTotals[8],
                monthlyTotals[9], monthlyTotals[10], monthlyTotals[11], monthlyTotals[12])
        };

        return new RptSummaryQtyInvByPeriodResult(
            year,
            targetProduct?.ProductCodeUser ?? targetProduct?.Code ?? f.ProductCodeUser,
            targetProduct?.Name ?? (string.IsNullOrWhiteSpace(f.ProductCodeUser) ? "Tất cả hàng hóa" : null),
            unitCode,
            unitRec?.UnitName ?? unitCode,
            rows);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 11: Mst_Brand (MstBrand)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstBrand>> SearchBrandsAsync(MstMasterFilter f)
    {
        var query = db.MstBrands.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var list = await query.AsNoTracking().OrderBy(x => x.BrandCode).ToListAsync();
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim))
            list = list.Where(x => MatchText(x.BrandCode, qTrim) || MatchText(x.BrandName, qTrim) || MatchText(x.NetworkBrandCode, qTrim) || MatchText(x.Remark, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstBrand>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstBrand?> GetBrandAsync(string brandCode)
    {
        if (string.IsNullOrWhiteSpace(brandCode)) return null;
        var norm = NormCode(brandCode);
        return await db.MstBrands.FirstOrDefaultAsync(x => x.BrandCode == norm);
    }

    public async Task<MstBrand> CreateBrandAsync(MstBrand input, string actor)
    {
        var code = NormCode(input.BrandCode);
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Brand_Create_InvalidBrandCode", "Mã nhãn hiệu không được trống.");
        if (string.IsNullOrWhiteSpace(input.BrandName))
            throw new SkycicBizException("ErridnInventory.Mst_Brand_Create_InvalidBrandName", "Tên nhãn hiệu không được trống.");
        if (await db.MstBrands.AnyAsync(x => x.BrandCode == code))
            throw new SkycicBizException("ErridnInventory.Mst_Brand_CheckDB_BrandCodeExist", $"Mã nhãn hiệu '{code}' đã tồn tại.");

        var entity = new MstBrand
        {
            NetworkId = input.NetworkId,
            BrandCode = code,
            BrandName = input.BrandName.Trim(),
            NetworkBrandCode = string.IsNullOrWhiteSpace(input.NetworkBrandCode) ? code : NormCode(input.NetworkBrandCode),
            Remark = input.Remark?.Trim(),
            FlagActive = input.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstBrands.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstBrand> UpdateBrandAsync(string brandCode, MstBrandUpdateReq req, string actor)
    {
        var norm = NormCode(brandCode);
        var cur = await db.MstBrands.FirstOrDefaultAsync(x => x.BrandCode == norm)
            ?? throw new SkycicBizException("ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound", $"Không tìm thấy nhãn hiệu '{brandCode}'.");

        if (req.BrandName != null)
        {
            if (string.IsNullOrWhiteSpace(req.BrandName))
                throw new SkycicBizException("ErridnInventory.Mst_Brand_Update_InvalidBrandName", "Tên nhãn hiệu không được trống.");
            cur.BrandName = req.BrandName.Trim();
        }
        if (req.NetworkBrandCode != null) cur.NetworkBrandCode = string.IsNullOrWhiteSpace(req.NetworkBrandCode) ? null : NormCode(req.NetworkBrandCode);
        if (req.Remark != null) cur.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteBrandAsync(string brandCode, string actor)
    {
        var norm = NormCode(brandCode);
        var cur = await db.MstBrands.FirstOrDefaultAsync(x => x.BrandCode == norm);
        if (cur == null)
            return new(false, $"Không tìm thấy nhãn hiệu '{brandCode}'.", "ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound");
        db.MstBrands.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa nhãn hiệu '{cur.BrandCode}'.");
    }

    public async Task<int> DeleteBrandsMultiAsync(List<string> brandCodes, string actor)
    {
        var norms = (brandCodes ?? []).Select(NormCode).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
        if (norms.Count == 0) return 0;
        var items = await db.MstBrands.Where(x => norms.Contains(x.BrandCode)).ToListAsync();
        if (items.Count == 0) return 0;
        db.MstBrands.RemoveRange(items);
        await db.SaveChangesAsync();
        return items.Count;
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 12: Sys_Access / GetFunction
    // ═══════════════════════════════════════════════════════════

    public async Task<List<SysObject>> GetSysMenusAsync()
        => await db.SysObjects
            .AsNoTracking()
            .Where(o => o.ObjectType == "MENU" && o.FlagActive)
            .OrderBy(o => o.ObjectCode)
            .ToListAsync();

    public async Task<List<SysObject>> GetSysFuncsAsync()
        => await db.SysObjects
            .AsNoTracking()
            .Where(o => o.ObjectType != "MENU" && o.FlagActive)
            .OrderBy(o => o.ObjectCode)
            .ToListAsync();

    public async Task<List<string>> GetMenuFunctionsAsync(string menuCode)
    {
        var norm = NormCode(menuCode);
        return await db.SysObjectInMenus
            .Where(x => x.MenuCode == norm)
            .OrderBy(x => x.FunctionCode)
            .Select(x => x.FunctionCode)
            .ToListAsync();
    }

    public async Task<List<SysObjectInMenu>> SaveMenuFunctionsAsync(SysAccessMenuFuncSaveReq req, string actor)
    {
        var normMenu = NormCode(req.MenuCode);
        var menuObj = string.IsNullOrWhiteSpace(normMenu)
            ? null
            : await db.SysObjects.FirstOrDefaultAsync(o => o.ObjectCode == normMenu && o.ObjectType == "MENU");
        if (menuObj == null)
            throw new SkycicBizException("ErridnInventory.Sys_Object_CheckDB_ObjectCodeNotFound", $"Không tìm thấy Menu '{req.MenuCode}'.");
        if (!menuObj.FlagActive)
            throw new SkycicBizException("ErridnInventory.Sys_Object_CheckDB_FlagActiveNotMatched", $"Menu '{normMenu}' đang ngừng sử dụng.");

        var distinctFuncs = (req.FunctionCodes ?? [])
            .Select(NormCode)
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Distinct()
            .ToList();
        if (distinctFuncs.Count > 0)
        {
            var funcObjs = await db.SysObjects
                .Where(o => distinctFuncs.Contains(o.ObjectCode))
                .ToDictionaryAsync(o => NormCode(o.ObjectCode));
            foreach (var fc in distinctFuncs)
            {
                if (!funcObjs.TryGetValue(fc, out var fObj))
                    throw new SkycicBizException("ErridnInventory.Sys_Object_CheckDB_ObjectCodeNotFound", $"Không tìm thấy chức năng '{fc}'.");
                if (!fObj.FlagActive)
                    throw new SkycicBizException("ErridnInventory.Sys_Object_CheckDB_FlagActiveNotMatched", $"Chức năng '{fc}' đang ngừng sử dụng.");
            }
        }

        var existing = await db.SysObjectInMenus.Where(x => x.MenuCode == normMenu).ToListAsync();
        var oldFuncCodes = existing.Select(x => NormCode(x.FunctionCode)).ToHashSet();
        db.SysObjectInMenus.RemoveRange(existing);

        var added = distinctFuncs.Select(fc => new SysObjectInMenu
        {
            MenuCode = normMenu,
            FunctionCode = fc,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        }).ToList();

        db.SysObjectInMenus.AddRange(added);

        // Đồng bộ SysAccess cho các nhóm đang được phân quyền MenuCode (khớp Sys_AccessController.SaveFuncObjectInMenu)
        var groupCodesHoldingMenu = await db.SysAccesses
            .Where(a => a.ObjectCode == normMenu)
            .Select(a => a.GroupCode)
            .Distinct()
            .ToListAsync();

        if (groupCodesHoldingMenu.Count > 0)
        {
            var removedFuncs = oldFuncCodes.Where(fc => !distinctFuncs.Contains(fc)).ToHashSet();
            if (removedFuncs.Count > 0)
            {
                var otherMenuHeldFuncs = await db.SysObjectInMenus
                    .Where(m => m.MenuCode != normMenu && removedFuncs.Contains(m.FunctionCode))
                    .Select(m => m.FunctionCode)
                    .Distinct()
                    .ToListAsync();
                var toRemoveFuncs = removedFuncs.Where(fc => !otherMenuHeldFuncs.Contains(fc, StringComparer.OrdinalIgnoreCase)).ToHashSet();
                if (toRemoveFuncs.Count > 0)
                {
                    var staleAccess = await db.SysAccesses
                        .Where(a => groupCodesHoldingMenu.Contains(a.GroupCode) && toRemoveFuncs.Contains(a.ObjectCode))
                        .ToListAsync();
                    db.SysAccesses.RemoveRange(staleAccess);
                }
            }

            if (distinctFuncs.Count > 0)
            {
                var currentGroupAccess = await db.SysAccesses
                    .Where(a => groupCodesHoldingMenu.Contains(a.GroupCode) && distinctFuncs.Contains(a.ObjectCode))
                    .Select(a => new { a.GroupCode, a.ObjectCode })
                    .ToListAsync();
                var existingPairs = currentGroupAccess
                    .Select(a => $"{NormCode(a.GroupCode)}|{NormCode(a.ObjectCode)}")
                    .ToHashSet();

                foreach (var gc in groupCodesHoldingMenu)
                {
                    foreach (var fc in distinctFuncs)
                    {
                        var pairKey = $"{NormCode(gc)}|{fc}";
                        if (!existingPairs.Contains(pairKey))
                        {
                            db.SysAccesses.Add(new SysAccess
                            {
                                GroupCode = gc,
                                ObjectCode = fc,
                                LogLuAt = DateTime.UtcNow,
                                LogLuBy = actor
                            });
                            existingPairs.Add(pairKey);
                        }
                    }
                }
            }
        }

        await db.SaveChangesAsync();
        return added;
    }

    public async Task<List<SysMenuGroupAccessRow>> GetMenuGroupAccessAsync(string menuCode)
    {
        var norm = NormCode(menuCode);
        var groupCodes = await db.SysAccesses
            .Where(a => a.ObjectCode == norm)
            .Select(a => a.GroupCode)
            .Distinct()
            .ToListAsync();
        var groups = await db.SysGroups
            .AsNoTracking()
            .Where(g => groupCodes.Contains(g.GroupCode))
            .OrderBy(g => g.GroupCode)
            .ToListAsync();
        return groups.Select(g => new SysMenuGroupAccessRow(g.GroupCode, g.GroupName, g.FlagActive)).ToList();
    }

    public Task<List<Customer>> GetCustomersAsync()
        => db.Customers.AsNoTracking().OrderBy(c => c.CustomerName).ToListAsync();
}
