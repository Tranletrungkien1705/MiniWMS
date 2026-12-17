using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// FILTER & DTO MODELS — TURBO-B WAVE 1 (10 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class RptInvOutDtlFilter
{
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public string? IF_InvOutNo { get; set; }
    public string? ProductMix { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? BusinessGroupCode { get; set; }
    public string? RefType { get; set; }
    public string? RefNo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvOutDtlRow(
    string IF_InvOutNo,
    DateTime? ApprDTimeUTC,
    string? InvOutType,
    string? InvOutTypeName,
    string? RefNoSys,
    string? RefNo,
    string? RefType,
    Guid OrgID,
    string InvCode,
    string InvName,
    string? LocationCode,
    string? LocationName,
    string? CustomerCodeSys,
    string? CustomerCode,
    string? CustomerName,
    string? ProductGrpCode,
    string? ProductGrpName,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    string UnitName,
    decimal Qty,
    string? ApprBy,
    string? UserName,
    decimal UPInv,
    decimal TotalUPInv,
    string? BusinessGroupCode);

public sealed record RptInvOutDtlResult(
    PagedResult<RptInvOutDtlRow> Page,
    decimal SumQty,
    decimal SumUPInv,
    decimal SumTotalUPInv);

public sealed class WgInvBalanceFilter
{
    public List<string>? InvCodes { get; set; }
    public string? Q { get; set; }
    public string? ProductGrpCode { get; set; }
}

public sealed record WgInvBalanceRow(
    Guid OrgID,
    string InvCode,
    string InvName,
    string? LocationCode,
    string? LocationName,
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
    string mu_UnitName,
    decimal Qty,
    decimal QtyTotalOK,
    decimal QtyAvailOK,
    decimal QtyBlockOK,
    decimal UPInv,
    decimal TotalValInv,
    string? ProductGrpCode,
    string? ProductGrpName,
    string ListInvCode);

public sealed class WgSummaryPivotFilter
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public List<string>? InvCodes { get; set; }
    public string? InvInOutType { get; set; }
    public string? ProductCode { get; set; }
    public string? Q { get; set; }
}

public sealed record WgSummaryPivotRow(
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    string UnitName,
    string? ProductGrpCode,
    string? ProductGrpName,
    string InventoryAction,
    string InventoryActionDesc,
    string? InvInOutType,
    string? InvInOutTypeName,
    string ListInvCode,
    decimal Qty);

public sealed class MstMasterFilter
{
    public string? Q { get; set; }
    public bool? FlagActive { get; set; }
    public bool? FlagInOut { get; set; }
    public string? InvType { get; set; }
    public string? InvLevelType { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class MstColumnConfigGroupUpdateReq
{
    public string? ColumnGrpName { get; set; }
    public int? ColumnGrpFormat { get; set; }
    public string? ColumnGrpDesc { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstInventoryUpdateReq
{
    public string? InvLevelType { get; set; }
    public string? InvType { get; set; }
    public string? InvName { get; set; }
    public string? InvAddress { get; set; }
    public string? InvContactName { get; set; }
    public string? InvContactPhone { get; set; }
    public string? InvContactEmail { get; set; }
    public bool? FlagInOut { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? GlnCode { get; set; }
    public string? GlnName { get; set; }
    public string? GpsLat { get; set; }
    public string? GpsLong { get; set; }
}

public sealed class MstInventoryLevelTypeUpdateReq
{
    public string? InvLevelTypeName { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstInventoryTypeUpdateReq
{
    public string? InvTypeName { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstInvInTypeUpdateReq
{
    public string? InvInTypeName { get; set; }
    public bool? FlagActive { get; set; }
    public bool? FlagStatistic { get; set; }
}

public sealed class MstInvOutTypeUpdateReq
{
    public string? InvOutTypeName { get; set; }
    public bool? FlagActive { get; set; }
    public bool? FlagStatistic { get; set; }
}

/// <summary>
/// Nghiệp vụ 10 màn hình Turbo-B Wave 1 port 1:1 từ VinaWMS (Dev/V10):
/// 1. BindData_Rpt_InvF_InventoryOutDtl.cshtml
/// 2. BindData_WG_Rpt_Inv_InventoryBalance.cshtml
/// 3. BindData_WG_Rpt_Summary_In_Pivot.cshtml
/// 4. BindData_WG_Rpt_Summary_Out_Pivot.cshtml
/// 5. BindDataMst_ColumnConfigGroup.cshtml
/// 6. BindDataMst_Inventory.cshtml
/// 7. BindDataMst_InventoryLevelType.cshtml
/// 8. BindDataMst_InventoryType.cshtml
/// 9. BindDataMst_InvInType.cshtml
/// 10. BindDataMst_InvOutType.cshtml
/// </summary>
public interface ITurboBService
{
    // ── Màn 1: Rpt_InvF_InventoryOutDtl ──
    Task<RptInvOutDtlResult> GetRptInvOutDtlAsync(RptInvOutDtlFilter filter);

    // ── Màn 2: WG_Rpt_Inv_InventoryBalance ──
    Task<List<WgInvBalanceRow>> GetWgInventoryBalanceAsync(WgInvBalanceFilter filter);

    // ── Màn 3 & 4: WG_Rpt_Summary_In_Pivot / WG_Rpt_Summary_Out_Pivot ──
    Task<List<WgSummaryPivotRow>> GetWgSummaryInPivotAsync(WgSummaryPivotFilter filter);
    Task<List<WgSummaryPivotRow>> GetWgSummaryOutPivotAsync(WgSummaryPivotFilter filter);

    // ── Màn 5: Mst_ColumnConfigGroup ──
    Task<PagedResult<MstColumnConfigGroup>> SearchColumnConfigGroupsAsync(MstMasterFilter filter);
    Task<MstColumnConfigGroup?> GetColumnConfigGroupAsync(string code);
    Task<MstColumnConfigGroup> CreateColumnConfigGroupAsync(MstColumnConfigGroup input, string actor);
    Task<MstColumnConfigGroup> UpdateColumnConfigGroupAsync(string code, MstColumnConfigGroupUpdateReq req, string actor);
    Task<BizOpResult> DeleteColumnConfigGroupAsync(string code, string actor);

    // ── Màn 6: Mst_Inventory ──
    Task<PagedResult<MstInventory>> SearchMstInventoriesAsync(MstMasterFilter filter);
    Task<MstInventory?> GetMstInventoryAsync(string invCode);
    Task<MstInventory> CreateMstInventoryAsync(MstInventory input, string actor);
    Task<MstInventory> UpdateMstInventoryAsync(string invCode, MstInventoryUpdateReq req, string actor);
    Task<BizOpResult> DeleteMstInventoryAsync(string invCode, string actor);

    // ── Màn 7: Mst_InventoryLevelType ──
    Task<PagedResult<MstInventoryLevelType>> SearchInventoryLevelTypesAsync(MstMasterFilter filter);
    Task<MstInventoryLevelType?> GetInventoryLevelTypeAsync(string code);
    Task<MstInventoryLevelType> CreateInventoryLevelTypeAsync(MstInventoryLevelType input, string actor);
    Task<MstInventoryLevelType> UpdateInventoryLevelTypeAsync(string code, MstInventoryLevelTypeUpdateReq req, string actor);
    Task<BizOpResult> DeleteInventoryLevelTypeAsync(string code, string actor);

    // ── Màn 8: Mst_InventoryType ──
    Task<PagedResult<MstInventoryType>> SearchInventoryTypesAsync(MstMasterFilter filter);
    Task<MstInventoryType?> GetInventoryTypeAsync(string code);
    Task<MstInventoryType> CreateInventoryTypeAsync(MstInventoryType input, string actor);
    Task<MstInventoryType> UpdateInventoryTypeAsync(string code, MstInventoryTypeUpdateReq req, string actor);
    Task<BizOpResult> DeleteInventoryTypeAsync(string code, string actor);

    // ── Màn 9: Mst_InvInType ──
    Task<PagedResult<MstInvInType>> SearchInvInTypesAsync(MstMasterFilter filter);
    Task<MstInvInType?> GetInvInTypeAsync(string code);
    Task<MstInvInType> CreateInvInTypeAsync(MstInvInType input, string actor);
    Task<MstInvInType> UpdateInvInTypeAsync(string code, MstInvInTypeUpdateReq req, string actor);
    Task<BizOpResult> DeleteInvInTypeAsync(string code, string actor);

    // ── Màn 10: Mst_InvOutType ──
    Task<PagedResult<MstInvOutType>> SearchInvOutTypesAsync(MstMasterFilter filter);
    Task<MstInvOutType?> GetInvOutTypeAsync(string code);
    Task<MstInvOutType> CreateInvOutTypeAsync(MstInvOutType input, string actor);
    Task<MstInvOutType> UpdateInvOutTypeAsync(string code, MstInvOutTypeUpdateReq req, string actor);
    Task<BizOpResult> DeleteInvOutTypeAsync(string code, string actor);
}

public class TurboBService(AppDbContext db, IWmsService wms) : ITurboBService
{
    private static bool MatchText(string? value, string q)
        => !string.IsNullOrEmpty(value) && value.Contains(q, StringComparison.OrdinalIgnoreCase);

    // ═══════════════════════════════════════════════════════════
    // MÀN 1: Rpt_InvF_InventoryOutDtl
    // ═══════════════════════════════════════════════════════════

    public async Task<RptInvOutDtlResult> GetRptInvOutDtlAsync(RptInvOutDtlFilter f)
    {
        var query = db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.Out && d.Status == DocStatus.Posted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IF_InvOutNo))
        {
            var codeUpper = f.IF_InvOutNo.Trim().ToUpper();
            query = query.Where(d => d.Code.ToUpper() == codeUpper);
        }
        if (!string.IsNullOrWhiteSpace(f.RefType))
        {
            var rt = f.RefType.Trim().ToUpper();
            query = query.Where(d => d.RefType != null && d.RefType.ToUpper() == rt);
        }
        if (!string.IsNullOrWhiteSpace(f.RefNo))
        {
            var rn = f.RefNo.Trim().ToUpper();
            query = query.Where(d => d.RefNo != null && d.RefNo.ToUpper() == rn);
        }

        var docs = await query.AsNoTracking().OrderByDescending(d => d.ApprovedAt ?? d.Date).ToListAsync();

        var fromDt = f.ApprDTimeUTCFrom?.Date;
        var toDt = f.ApprDTimeUTCTo?.Date.AddDays(1).AddTicks(-1);
        if (fromDt.HasValue)
            docs = docs.Where(d => (d.ApprovedAt ?? d.Date) >= fromDt.Value).ToList();
        if (toDt.HasValue)
            docs = docs.Where(d => (d.ApprovedAt ?? d.Date) <= toDt.Value).ToList();

        if (!string.IsNullOrWhiteSpace(f.BusinessGroupCode))
        {
            var bgSet = f.BusinessGroupCode.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (bgSet.Count > 0)
                docs = docs.Where(d => d.BusinessGroupCode != null && bgSet.Contains(d.BusinessGroupCode)).ToList();
        }

        var outTypeMap = await db.MstInvOutTypes
            .ToDictionaryAsync(t => t.InvOutType.ToUpperInvariant(), t => t.InvOutTypeName);
        var custMap = await db.Customers
            .ToDictionaryAsync(c => c.CustomerCode.ToUpperInvariant(), c => c);

        var rows = new List<RptInvOutDtlRow>();
        var mixQ = f.ProductMix?.Trim();
        var grpQ = f.ProductGrpCode?.Trim();

        foreach (var d in docs)
        {
            var invOutTypeName = d.InvType != null && outTypeMap.TryGetValue(d.InvType.ToUpperInvariant(), out var tn)
                ? tn
                : d.InvType;
            Customer? cust = null;
            if (!string.IsNullOrWhiteSpace(d.CustomerCode))
                custMap.TryGetValue(d.CustomerCode.ToUpperInvariant(), out cust);

            foreach (var l in d.Lines)
            {
                var p = l.Product;
                if (p == null) continue;
                var pGrp = p.ProductGrpCode ?? p.Category;
                if (!string.IsNullOrWhiteSpace(grpQ) && !string.Equals(pGrp, grpQ, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrWhiteSpace(mixQ) &&
                    !MatchText(p.Code, mixQ) &&
                    !MatchText(p.ProductCodeUser, mixQ) &&
                    !MatchText(p.Name, mixQ))
                    continue;

                var upInv = l.UpInv > 0 ? l.UpInv : p.CostPrice;
                var totalUpInv = l.Quantity * upInv;
                rows.Add(new RptInvOutDtlRow(
                    IF_InvOutNo: d.Code,
                    ApprDTimeUTC: d.ApprovedAt ?? d.Date,
                    InvOutType: d.InvType,
                    InvOutTypeName: invOutTypeName,
                    RefNoSys: d.RefNoSys,
                    RefNo: d.RefNo,
                    RefType: d.RefType,
                    OrgID: d.OrgId,
                    InvCode: d.FromWarehouse?.Code ?? "",
                    InvName: d.FromWarehouse?.Name ?? "",
                    LocationCode: l.ActualLocation,
                    LocationName: l.ActualLocation,
                    CustomerCodeSys: cust?.CustomerCodeSys,
                    CustomerCode: d.CustomerCode,
                    CustomerName: d.PartnerName ?? cust?.CustomerName,
                    ProductGrpCode: pGrp,
                    ProductGrpName: pGrp,
                    ProductCode: p.Code,
                    ProductCodeUser: p.ProductCodeUser ?? p.Code,
                    ProductName: p.Name,
                    UnitCode: l.UnitCode ?? p.Uom,
                    UnitName: l.UnitCode ?? p.Uom,
                    Qty: l.Quantity,
                    ApprBy: d.ApprovedBy ?? d.CreatedBy,
                    UserName: d.ApprovedBy ?? d.CreatedBy,
                    UPInv: upInv,
                    TotalUPInv: totalUpInv,
                    BusinessGroupCode: d.BusinessGroupCode));
            }
        }

        var sumQty = rows.Sum(r => r.Qty);
        var sumUp = rows.Sum(r => r.UPInv);
        var sumTotal = rows.Sum(r => r.TotalUPInv);

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        var pagedItems = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new RptInvOutDtlResult(new PagedResult<RptInvOutDtlRow>(pagedItems, rows.Count, page, pageSize), sumQty, sumUp, sumTotal);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 2: WG_Rpt_Inv_InventoryBalance
    // ═══════════════════════════════════════════════════════════

    public async Task<List<WgInvBalanceRow>> GetWgInventoryBalanceAsync(WgInvBalanceFilter f)
    {
        var balances = await wms.BalancesAsync(null);
        var warehouses = await db.Warehouses.ToDictionaryAsync(w => w.Id);
        var products = await db.Products.ToDictionaryAsync(p => p.Id);

        if (f.InvCodes is { Count: > 0 })
        {
            var invSet = f.InvCodes.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (invSet.Count > 0)
                balances = balances.Where(b => warehouses.TryGetValue(b.WarehouseId, out var wh) && invSet.Contains(wh.Code)).ToList();
        }

        var q = f.Q?.Trim();
        var grp = f.ProductGrpCode?.Trim();

        var grouped = balances
            .GroupBy(b => b.ProductId)
            .Select(g =>
            {
                products.TryGetValue(g.Key, out var p);
                var first = g.First();
                var whCodes = g.Select(x => warehouses.TryGetValue(x.WarehouseId, out var w) ? w.Code : x.Warehouse).Distinct().ToList();
                var whNames = g.Select(x => x.Warehouse).Distinct().ToList();
                var qtyTotal = g.Sum(x => (decimal)x.Qty);
                var upInv = p?.CostPrice ?? 0m;
                return new WgInvBalanceRow(
                    OrgID: p?.OrgId ?? TenantContext.DefaultOrgId,
                    InvCode: string.Join(",", whCodes),
                    InvName: string.Join(", ", whNames),
                    LocationCode: null,
                    LocationName: null,
                    ProductCode: p?.Code ?? first.ProductCode,
                    mp_ProductCodeBase: p?.ProductCodeBase ?? p?.Code ?? first.ProductCode,
                    mp_ProductCodeRoot: p?.ProductCodeRoot ?? p?.Code ?? first.ProductCode,
                    mp_ProductCodeUser: p?.ProductCodeUser ?? p?.Code ?? first.ProductCode,
                    mp_ProductName: p?.Name ?? first.ProductName,
                    mp_ProductNameEN: p?.ProductNameEn,
                    mp_FlagLot: p?.FlagLot ?? false,
                    mp_FlagSerial: p?.FlagSerial ?? false,
                    mp_ProductType: p?.ProductType ?? "PRODUCT",
                    mp_UnitCode: p?.Uom ?? first.Uom,
                    mp_ValConvert: p?.ValConvert > 0 ? p.ValConvert : 1m,
                    mu_UnitName: p?.Uom ?? first.Uom,
                    Qty: qtyTotal,
                    QtyTotalOK: qtyTotal,
                    QtyAvailOK: qtyTotal,
                    QtyBlockOK: 0m,
                    UPInv: upInv,
                    TotalValInv: qtyTotal * upInv,
                    ProductGrpCode: p?.ProductGrpCode ?? p?.Category,
                    ProductGrpName: p?.ProductGrpCode ?? p?.Category,
                    ListInvCode: string.Join(",", whCodes));
            })
            .Where(r =>
                (string.IsNullOrWhiteSpace(grp) || string.Equals(r.ProductGrpCode, grp, StringComparison.OrdinalIgnoreCase))
                && (string.IsNullOrWhiteSpace(q) || MatchText(r.mp_ProductCodeUser, q) || MatchText(r.mp_ProductName, q) || MatchText(r.ProductCode, q)))
            .OrderBy(r => r.mp_ProductCodeUser)
            .ToList();

        return grouped;
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 3 & 4: WG_Rpt_Summary_In_Pivot & WG_Rpt_Summary_Out_Pivot
    // ═══════════════════════════════════════════════════════════

    public Task<List<WgSummaryPivotRow>> GetWgSummaryInPivotAsync(WgSummaryPivotFilter f)
        => GetWgSummaryPivotCoreAsync(DocType.In, "IN", "Nhập kho", f);

    public Task<List<WgSummaryPivotRow>> GetWgSummaryOutPivotAsync(WgSummaryPivotFilter f)
        => GetWgSummaryPivotCoreAsync(DocType.Out, "OUT", "Xuất kho", f);

    private async Task<List<WgSummaryPivotRow>> GetWgSummaryPivotCoreAsync(DocType docType, string action, string actionDesc, WgSummaryPivotFilter f)
    {
        var now = DateTime.Now;
        var fromDt = (f.FromDate ?? new DateTime(now.Year, now.Month, 1)).Date;
        var toDt = (f.ToDate ?? new DateTime(now.Year, now.Month, 1).AddMonths(1).AddDays(-1)).Date.AddDays(1).AddTicks(-1);

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.FromWarehouse)
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == docType && d.Status == DocStatus.Posted)
            .ToListAsync();

        docs = docs.Where(d =>
        {
            var dt = d.ApprovedAt ?? d.Date;
            return dt >= fromDt && dt <= toDt;
        }).ToList();

        if (f.InvCodes is { Count: > 0 })
        {
            var invSet = f.InvCodes.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (invSet.Count > 0)
            {
                docs = docs.Where(d =>
                {
                    var whCode = docType == DocType.In ? d.ToWarehouse?.Code : d.FromWarehouse?.Code;
                    return whCode != null && invSet.Contains(whCode);
                }).ToList();
            }
        }

        if (!string.IsNullOrWhiteSpace(f.InvInOutType))
        {
            var t = f.InvInOutType.Trim();
            docs = docs.Where(d => string.Equals(d.InvType, t, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var inTypeMap = await db.MstInvInTypes.ToDictionaryAsync(t => t.InvInType.ToUpperInvariant(), t => t.InvInTypeName);
        var outTypeMap = await db.MstInvOutTypes.ToDictionaryAsync(t => t.InvOutType.ToUpperInvariant(), t => t.InvOutTypeName);

        var flat = new List<(Product Prod, string WhCode, string? InvType, string? InvTypeName, decimal Qty)>();
        var pCodeFilter = f.ProductCode?.Trim();
        var q = f.Q?.Trim();

        foreach (var d in docs)
        {
            var whCode = (docType == DocType.In ? d.ToWarehouse?.Code : d.FromWarehouse?.Code) ?? "";
            string? typeName = d.InvType;
            if (!string.IsNullOrWhiteSpace(d.InvType))
            {
                var key = d.InvType.ToUpperInvariant();
                if (docType == DocType.In && inTypeMap.TryGetValue(key, out var tnIn)) typeName = tnIn;
                else if (docType == DocType.Out && outTypeMap.TryGetValue(key, out var tnOut)) typeName = tnOut;
            }
            foreach (var l in d.Lines)
            {
                if (l.Product == null) continue;
                var p = l.Product;
                if (!string.IsNullOrWhiteSpace(pCodeFilter)
                    && !string.Equals(p.Code, pCodeFilter, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(p.ProductCodeUser, pCodeFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrWhiteSpace(q) && !MatchText(p.Code, q) && !MatchText(p.ProductCodeUser, q) && !MatchText(p.Name, q))
                    continue;
                flat.Add((p, whCode, d.InvType, typeName, l.Quantity));
            }
        }

        return flat
            .GroupBy(x => x.Prod.Id)
            .Select(g =>
            {
                var p = g.First().Prod;
                var types = g.Select(x => x.InvType).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
                var typeNames = g.Select(x => x.InvTypeName).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
                var whs = g.Select(x => x.WhCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
                return new WgSummaryPivotRow(
                    ProductCode: p.Code,
                    ProductCodeUser: p.ProductCodeUser ?? p.Code,
                    ProductName: p.Name,
                    UnitCode: p.Uom,
                    UnitName: p.Uom,
                    ProductGrpCode: p.ProductGrpCode ?? p.Category,
                    ProductGrpName: p.ProductGrpCode ?? p.Category,
                    InventoryAction: action,
                    InventoryActionDesc: actionDesc,
                    InvInOutType: string.Join(",", types),
                    InvInOutTypeName: string.Join(", ", typeNames),
                    ListInvCode: string.Join(",", whs),
                    Qty: g.Sum(x => x.Qty));
            })
            .OrderByDescending(r => r.Qty)
            .ThenBy(r => r.ProductCodeUser)
            .ToList();
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 5: Mst_ColumnConfigGroup
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstColumnConfigGroup>> SearchColumnConfigGroupsAsync(MstMasterFilter f)
    {
        var query = db.MstColumnConfigGroups.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.ColumnConfigGrpCode, pat)
                || EF.Functions.Like(x.ColumnGrpName, pat)
                || (x.ColumnGrpDesc != null && EF.Functions.Like(x.ColumnGrpDesc, pat)));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.ColumnConfigGrpCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.ColumnConfigGrpCode, qTrim) || MatchText(x.ColumnGrpName, qTrim) || MatchText(x.ColumnGrpDesc, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstColumnConfigGroup>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstColumnConfigGroup?> GetColumnConfigGroupAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var upper = code.Trim().ToUpper();
        return await db.MstColumnConfigGroups.FirstOrDefaultAsync(x => x.ColumnConfigGrpCode.ToUpper() == upper);
    }

    public async Task<MstColumnConfigGroup> CreateColumnConfigGroupAsync(MstColumnConfigGroup input, string actor)
    {
        var code = input.ColumnConfigGrpCode?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_ColumnConfigGroup_Create_InvalidColumnConfigGrpCode", "Mã nhóm cấu hình không được trống.");
        if (input.ColumnGrpFormat < 0)
            throw new SkycicBizException("ErridnInventory.Mst_ColumnConfigGroup_Create_Invalid_GrpFormat", "Số chữ số phần thập phân phải >= 0.");
        if (await db.MstColumnConfigGroups.AnyAsync(x => x.ColumnConfigGrpCode.ToUpper() == code))
            throw new SkycicBizException("ErridnInventory.Mst_ColumnConfigGroup_CheckDB_ColumnConfigGrpCodeExist", $"Mã nhóm cấu hình '{code}' đã tồn tại.");

        var entity = new MstColumnConfigGroup
        {
            NetworkId = input.NetworkId,
            ColumnConfigGrpCode = code,
            ColumnGrpName = string.IsNullOrWhiteSpace(input.ColumnGrpName) ? code : input.ColumnGrpName.Trim(),
            ColumnGrpFormat = input.ColumnGrpFormat,
            ColumnGrpDesc = input.ColumnGrpDesc?.Trim(),
            FlagActive = input.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstColumnConfigGroups.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstColumnConfigGroup> UpdateColumnConfigGroupAsync(string code, MstColumnConfigGroupUpdateReq req, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstColumnConfigGroups.FirstOrDefaultAsync(x => x.ColumnConfigGrpCode.ToUpper() == upper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_ColumnConfigGroup_CheckDB_ColumnConfigGrpCodeNotFound", $"Không tìm thấy nhóm cấu hình '{code}'.");

        if (req.ColumnGrpFormat.HasValue && req.ColumnGrpFormat.Value < 0)
            throw new SkycicBizException("ErridnInventory.Mst_ColumnConfigGroup_Update_Invalid_GrpFormat", "Số chữ số phần thập phân phải >= 0.");

        if (req.ColumnGrpName != null) cur.ColumnGrpName = req.ColumnGrpName.Trim();
        if (req.ColumnGrpFormat.HasValue) cur.ColumnGrpFormat = req.ColumnGrpFormat.Value;
        if (req.ColumnGrpDesc != null) cur.ColumnGrpDesc = req.ColumnGrpDesc.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteColumnConfigGroupAsync(string code, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstColumnConfigGroups.FirstOrDefaultAsync(x => x.ColumnConfigGrpCode.ToUpper() == upper);
        if (cur == null)
            return new(false, $"Không tìm thấy nhóm cấu hình '{code}'.", "ErridnInventory.Mst_ColumnConfigGroup_CheckDB_ColumnConfigGrpCodeNotFound");
        db.MstColumnConfigGroups.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa nhóm cấu hình '{cur.ColumnConfigGrpCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 6: Mst_Inventory
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstInventory>> SearchMstInventoriesAsync(MstMasterFilter f)
    {
        var query = db.MstInventories.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        if (f.FlagInOut.HasValue) query = query.Where(x => x.FlagInOut == f.FlagInOut.Value);
        if (!string.IsNullOrWhiteSpace(f.InvType))
        {
            var t = f.InvType.Trim().ToUpper();
            query = query.Where(x => x.InvType != null && x.InvType.ToUpper() == t);
        }
        if (!string.IsNullOrWhiteSpace(f.InvLevelType))
        {
            var lv = f.InvLevelType.Trim().ToUpper();
            query = query.Where(x => x.InvLevelType != null && x.InvLevelType.ToUpper() == lv);
        }

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.InvCode, pat)
                || EF.Functions.Like(x.InvName, pat)
                || (x.InvAddress != null && EF.Functions.Like(x.InvAddress, pat))
                || (x.InvContactName != null && EF.Functions.Like(x.InvContactName, pat)));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.InvLevel).ThenBy(x => x.InvCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.InvCode, qTrim) || MatchText(x.InvName, qTrim) || MatchText(x.InvAddress, qTrim) || MatchText(x.InvContactName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstInventory>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstInventory?> GetMstInventoryAsync(string invCode)
    {
        if (string.IsNullOrWhiteSpace(invCode)) return null;
        var upper = invCode.Trim().ToUpper();
        return await db.MstInventories.FirstOrDefaultAsync(x => x.InvCode.ToUpper() == upper);
    }

    public async Task<MstInventory> CreateMstInventoryAsync(MstInventory input, string actor)
    {
        var code = input.InvCode?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Inventory_Create_InvalidInvCode", "Mã kho không được trống.");
        if (string.IsNullOrWhiteSpace(input.InvName))
            throw new SkycicBizException("ErridnInventory.Mst_Inventory_Create_InvalidInvName", "Tên kho không được trống.");
        if (await db.MstInventories.AnyAsync(x => x.InvCode.ToUpper() == code))
            throw new SkycicBizException("ErridnInventory.Mst_Inventory_CheckDB_InventoryExist", $"Mã kho '{code}' đã tồn tại.");

        int level = input.InvLevel;
        string buCode = code;
        var parentCode = input.InvCodeParent?.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(parentCode))
        {
            var parent = await db.MstInventories.FirstOrDefaultAsync(x => x.InvCode.ToUpper() == parentCode)
                ?? throw new SkycicBizException("ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound", $"Không tìm thấy kho cha '{parentCode}'.");
            if (!parent.FlagActive)
                throw new SkycicBizException("ErridnInventory.Mst_Inventory_CheckDB_InventoryStatusNotMatched", $"Kho cha '{parentCode}' đang ngừng hoạt động.");
            level = parent.InvLevel + 1;
            buCode = $"{parent.InvBuCode ?? parent.InvCode}.{code}";
        }

        if (!string.IsNullOrWhiteSpace(input.InvLevelType))
        {
            var lvUpper = input.InvLevelType.Trim().ToUpper();
            var lv = await db.MstInventoryLevelTypes.FirstOrDefaultAsync(x => x.InvLevelType.ToUpper() == lvUpper)
                ?? throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CheckDB_InvLevelTypeNotFound", $"Không tìm thấy cấp kho '{input.InvLevelType}'.");
            if (!lv.FlagActive)
                throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CheckDB_FlagActiveNotMatched", $"Cấp kho '{input.InvLevelType}' không hoạt động.");
        }

        if (!string.IsNullOrWhiteSpace(input.InvType))
        {
            var tpUpper = input.InvType.Trim().ToUpper();
            var tp = await db.MstInventoryTypes.FirstOrDefaultAsync(x => x.InvType.ToUpper() == tpUpper)
                ?? throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CheckDB_InvTypeNotFound", $"Không tìm thấy loại kho '{input.InvType}'.");
            if (!tp.FlagActive)
                throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CheckDB_FlagActiveNotMatched", $"Loại kho '{input.InvType}' không hoạt động.");
        }

        var actualBuCode = string.IsNullOrWhiteSpace(input.InvBuCode) ? buCode : input.InvBuCode.Trim();
        var parentKey = parentCode ?? "";

        // Check trùng tiền tố InvBUCode với InvBUPattern của kho anh em cùng InvCodeParent (MasterData.cs:10404-10479)
        var siblings = await db.MstInventories
            .AsNoTracking()
            .Where(x => (x.InvCodeParent ?? "") == parentKey && x.InvCode.ToUpper() != code)
            .ToListAsync();
        foreach (var sib in siblings)
        {
            var pat = (sib.InvBuPattern ?? $"{sib.InvBuCode ?? sib.InvCode}%").Trim();
            var prefix = pat.EndsWith('%') ? pat[..^1] : pat;
            if (!string.IsNullOrEmpty(prefix) && actualBuCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                throw new SkycicBizException("ErridnInventory.Mst_Inventory_Create_InvalidInvCode",
                    $"Mã kho '{code}' có tiền tố BU '{actualBuCode}' trùng với kho cùng cấp '{sib.InvCode}'.");
        }

        // Guard cấp kho > 3 không được phép FlagInOut=true (MasterData.cs:10482-10519)
        if (level > 3 && input.FlagInOut)
            throw new SkycicBizException("ErridnInventory.Mst_Inventory_Create_FlagInOutNotMatch",
                $"Kho cấp {level} (> 3) không được đánh dấu kho nhập/xuất (FlagIn_Out).");

        var entity = new MstInventory
        {
            NetworkId = input.NetworkId,
            InvCode = code,
            InvCodeParent = parentKey,
            InvBuCode = actualBuCode,
            InvBuPattern = string.IsNullOrWhiteSpace(input.InvBuPattern) ? $"{actualBuCode}%" : input.InvBuPattern.Trim(),
            InvLevel = level,
            InvLevelType = input.InvLevelType?.Trim().ToUpperInvariant(),
            InvType = input.InvType?.Trim().ToUpperInvariant(),
            InvName = input.InvName.Trim(),
            InvAddress = input.InvAddress?.Trim(),
            InvContactName = input.InvContactName?.Trim(),
            InvContactPhone = input.InvContactPhone?.Trim(),
            InvContactEmail = input.InvContactEmail?.Trim(),
            FlagInOut = input.FlagInOut,
            FlagActive = input.FlagActive,
            Remark = input.Remark?.Trim(),
            GlnCode = input.GlnCode?.Trim(),
            GlnName = input.GlnName?.Trim(),
            GpsLat = input.GpsLat?.Trim(),
            GpsLong = input.GpsLong?.Trim(),
            CodeGuid = Guid.NewGuid().ToString("D"),
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstInventories.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstInventory> UpdateMstInventoryAsync(string invCode, MstInventoryUpdateReq req, string actor)
    {
        var upper = invCode?.Trim().ToUpper() ?? "";
        var cur = await db.MstInventories.FirstOrDefaultAsync(x => x.InvCode.ToUpper() == upper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound", $"Không tìm thấy kho '{invCode}'.");

        if (req.InvName != null && string.IsNullOrWhiteSpace(req.InvName))
            throw new SkycicBizException("ErridnInventory.Mst_Inventory_Update_InvalidInvName", "Tên kho không được để trống.");

        if (req.FlagActive == false)
        {
            var hasActiveChild = await db.MstInventories.AnyAsync(x => x.InvCodeParent != null && x.InvCodeParent.ToUpper() == upper && x.FlagActive);
            if (hasActiveChild)
                throw new SkycicBizException("ErridnInventory.Mst_Inventory_Update_ExistInvChildActive", $"Kho '{cur.InvCode}' còn kho con đang hoạt động, không thể ngừng hoạt động.");
        }

        if (req.InvLevelType != null)
        {
            var lvUpper = req.InvLevelType.Trim().ToUpper();
            var lv = await db.MstInventoryLevelTypes.FirstOrDefaultAsync(x => x.InvLevelType.ToUpper() == lvUpper)
                ?? throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CheckDB_InvLevelTypeNotFound", $"Không tìm thấy cấp kho '{req.InvLevelType}'.");
            cur.InvLevelType = lv.InvLevelType;
        }
        if (req.InvType != null)
        {
            var tpUpper = req.InvType.Trim().ToUpper();
            var tp = await db.MstInventoryTypes.FirstOrDefaultAsync(x => x.InvType.ToUpper() == tpUpper)
                ?? throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CheckDB_InvTypeNotFound", $"Không tìm thấy loại kho '{req.InvType}'.");
            cur.InvType = tp.InvType;
        }

        if (req.InvName != null) cur.InvName = req.InvName.Trim();
        if (req.InvAddress != null) cur.InvAddress = req.InvAddress.Trim();
        if (req.InvContactName != null) cur.InvContactName = req.InvContactName.Trim();
        if (req.InvContactPhone != null) cur.InvContactPhone = req.InvContactPhone.Trim();
        if (req.InvContactEmail != null) cur.InvContactEmail = req.InvContactEmail.Trim();
        if (req.FlagInOut.HasValue) cur.FlagInOut = req.FlagInOut.Value;
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        if (req.Remark != null) cur.Remark = req.Remark.Trim();
        if (req.GlnCode != null) cur.GlnCode = req.GlnCode.Trim();
        if (req.GlnName != null) cur.GlnName = req.GlnName.Trim();
        if (req.GpsLat != null) cur.GpsLat = req.GpsLat.Trim();
        if (req.GpsLong != null) cur.GpsLong = req.GpsLong.Trim();
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteMstInventoryAsync(string invCode, string actor)
    {
        var upper = invCode?.Trim().ToUpper() ?? "";
        var cur = await db.MstInventories.FirstOrDefaultAsync(x => x.InvCode.ToUpper() == upper);
        if (cur == null)
            return new(false, $"Không tìm thấy kho '{invCode}'.", "ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound");
        if (await db.MstInventories.AnyAsync(x => x.InvCodeParent != null && x.InvCodeParent.ToUpper() == upper))
            return new(false, $"Kho '{cur.InvCode}' đang có kho con trực thuộc.", "ErridnInventory.Mst_Inventory_Update_ExistInvChildActive");
        db.MstInventories.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa kho '{cur.InvCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 7: Mst_InventoryLevelType
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstInventoryLevelType>> SearchInventoryLevelTypesAsync(MstMasterFilter f)
    {
        var query = db.MstInventoryLevelTypes.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.InvLevelType, pat) || EF.Functions.Like(x.InvLevelTypeName, pat));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.InvLevelType).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.InvLevelType, qTrim) || MatchText(x.InvLevelTypeName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstInventoryLevelType>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstInventoryLevelType?> GetInventoryLevelTypeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var upper = code.Trim().ToUpper();
        return await db.MstInventoryLevelTypes.FirstOrDefaultAsync(x => x.InvLevelType.ToUpper() == upper);
    }

    public async Task<MstInventoryLevelType> CreateInventoryLevelTypeAsync(MstInventoryLevelType input, string actor)
    {
        var code = input.InvLevelType?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CreateX_InvalidInvLevelType", "Mã cấp kho không được trống.");
        if (string.IsNullOrWhiteSpace(input.InvLevelTypeName))
            throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CreateX_InvalidInvLevelTypeName", "Tên cấp kho không được trống.");
        if (await db.MstInventoryLevelTypes.AnyAsync(x => x.InvLevelType.ToUpper() == code))
            throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CheckDB_InvLevelTypeExist", $"Mã cấp kho '{code}' đã tồn tại.");

        var entity = new MstInventoryLevelType
        {
            InvLevelType = code,
            InvLevelTypeName = input.InvLevelTypeName.Trim(),
            FlagActive = input.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstInventoryLevelTypes.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstInventoryLevelType> UpdateInventoryLevelTypeAsync(string code, MstInventoryLevelTypeUpdateReq req, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInventoryLevelTypes.FirstOrDefaultAsync(x => x.InvLevelType.ToUpper() == upper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_CheckDB_InvLevelTypeNotFound", $"Không tìm thấy cấp kho '{code}'.");

        if (req.InvLevelTypeName != null)
        {
            if (string.IsNullOrWhiteSpace(req.InvLevelTypeName))
                throw new SkycicBizException("ErridnInventory.Mst_InventoryLevelType_UpdateX_InvalidInvLevelTypeName", "Tên cấp kho không được trống.");
            cur.InvLevelTypeName = req.InvLevelTypeName.Trim();
        }
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteInventoryLevelTypeAsync(string code, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInventoryLevelTypes.FirstOrDefaultAsync(x => x.InvLevelType.ToUpper() == upper);
        if (cur == null)
            return new(false, $"Không tìm thấy cấp kho '{code}'.", "ErridnInventory.Mst_InventoryLevelType_CheckDB_InvLevelTypeNotFound");
        db.MstInventoryLevelTypes.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa cấp kho '{cur.InvLevelType}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 8: Mst_InventoryType
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstInventoryType>> SearchInventoryTypesAsync(MstMasterFilter f)
    {
        var query = db.MstInventoryTypes.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.InvType, pat) || EF.Functions.Like(x.InvTypeName, pat));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.InvType).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.InvType, qTrim) || MatchText(x.InvTypeName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstInventoryType>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstInventoryType?> GetInventoryTypeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var upper = code.Trim().ToUpper();
        return await db.MstInventoryTypes.FirstOrDefaultAsync(x => x.InvType.ToUpper() == upper);
    }

    public async Task<MstInventoryType> CreateInventoryTypeAsync(MstInventoryType input, string actor)
    {
        var code = input.InvType?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CreateX_InvalidInvType", "Mã loại kho không được trống.");
        if (string.IsNullOrWhiteSpace(input.InvTypeName))
            throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CreateX_InvalidInvTypeName", "Tên loại kho không được trống.");
        if (await db.MstInventoryTypes.AnyAsync(x => x.InvType.ToUpper() == code))
            throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CheckDB_InvTypeExist", $"Mã loại kho '{code}' đã tồn tại.");

        var entity = new MstInventoryType
        {
            InvType = code,
            InvTypeName = input.InvTypeName.Trim(),
            FlagActive = input.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstInventoryTypes.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstInventoryType> UpdateInventoryTypeAsync(string code, MstInventoryTypeUpdateReq req, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInventoryTypes.FirstOrDefaultAsync(x => x.InvType.ToUpper() == upper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_InventoryType_CheckDB_InvTypeNotFound", $"Không tìm thấy loại kho '{code}'.");

        if (req.InvTypeName != null)
        {
            if (string.IsNullOrWhiteSpace(req.InvTypeName))
                throw new SkycicBizException("ErridnInventory.Mst_InventoryType_UpdateX_InvalidInvTypeName", "Tên loại kho không được trống.");
            cur.InvTypeName = req.InvTypeName.Trim();
        }
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteInventoryTypeAsync(string code, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInventoryTypes.FirstOrDefaultAsync(x => x.InvType.ToUpper() == upper);
        if (cur == null)
            return new(false, $"Không tìm thấy loại kho '{code}'.", "ErridnInventory.Mst_InventoryType_CheckDB_InvTypeNotFound");
        db.MstInventoryTypes.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa loại kho '{cur.InvType}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 9: Mst_InvInType
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstInvInType>> SearchInvInTypesAsync(MstMasterFilter f)
    {
        var query = db.MstInvInTypes.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.InvInType, pat) || EF.Functions.Like(x.InvInTypeName, pat));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.InvInType).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.InvInType, qTrim) || MatchText(x.InvInTypeName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstInvInType>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstInvInType?> GetInvInTypeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var upper = code.Trim().ToUpper();
        return await db.MstInvInTypes.FirstOrDefaultAsync(x => x.InvInType.ToUpper() == upper);
    }

    public async Task<MstInvInType> CreateInvInTypeAsync(MstInvInType input, string actor)
    {
        var code = input.InvInType?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_InvInType_CreateX_InvalidInvInType", "Mã loại nhập kho không được trống.");
        if (string.IsNullOrWhiteSpace(input.InvInTypeName))
            throw new SkycicBizException("ErridnInventory.Mst_InvInType_CreateX_InvalidInvInTypeName", "Tên loại nhập kho không được trống.");
        if (await db.MstInvInTypes.AnyAsync(x => x.InvInType.ToUpper() == code))
            throw new SkycicBizException("ErridnInventory.Mst_InvInType_CheckDB_InvInTypeExist", $"Mã loại nhập kho '{code}' đã tồn tại.");

        var entity = new MstInvInType
        {
            NetworkId = input.NetworkId,
            InvInType = code,
            InvInTypeName = input.InvInTypeName.Trim(),
            FlagActive = input.FlagActive,
            FlagStatistic = input.FlagStatistic,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstInvInTypes.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstInvInType> UpdateInvInTypeAsync(string code, MstInvInTypeUpdateReq req, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInvInTypes.FirstOrDefaultAsync(x => x.InvInType.ToUpper() == upper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_InvInType_CheckDB_InvInTypeNotFound", $"Không tìm thấy loại nhập kho '{code}'.");

        if (req.InvInTypeName != null)
        {
            if (string.IsNullOrWhiteSpace(req.InvInTypeName))
                throw new SkycicBizException("ErridnInventory.Mst_InvInType_UpdateX_InvalidInvInTypeName", "Tên loại nhập kho không được trống.");
            cur.InvInTypeName = req.InvInTypeName.Trim();
        }
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        if (req.FlagStatistic.HasValue) cur.FlagStatistic = req.FlagStatistic.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteInvInTypeAsync(string code, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInvInTypes.FirstOrDefaultAsync(x => x.InvInType.ToUpper() == upper);
        if (cur == null)
            return new(false, $"Không tìm thấy loại nhập kho '{code}'.", "ErridnInventory.Mst_InvInType_CheckDB_InvInTypeNotFound");
        if (await db.Docs.AnyAsync(d => d.Type == DocType.In && d.InvType != null && d.InvType.ToUpper() == upper))
            return new(false, $"Loại nhập kho '{cur.InvInType}' đã liên kết phiếu nhập kho, không được phép xóa.", "ErridnInventory.Mst_InvInType_Delete_InvInTypeNotAllowDelete");
        db.MstInvInTypes.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa loại nhập kho '{cur.InvInType}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 10: Mst_InvOutType
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstInvOutType>> SearchInvOutTypesAsync(MstMasterFilter f)
    {
        var query = db.MstInvOutTypes.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.InvOutType, pat) || EF.Functions.Like(x.InvOutTypeName, pat));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.InvOutType).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.InvOutType, qTrim) || MatchText(x.InvOutTypeName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstInvOutType>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstInvOutType?> GetInvOutTypeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var upper = code.Trim().ToUpper();
        return await db.MstInvOutTypes.FirstOrDefaultAsync(x => x.InvOutType.ToUpper() == upper);
    }

    public async Task<MstInvOutType> CreateInvOutTypeAsync(MstInvOutType input, string actor)
    {
        var code = input.InvOutType?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_InvOutType_CreateX_InvalidInvOutType", "Mã loại xuất kho không được trống.");
        if (string.IsNullOrWhiteSpace(input.InvOutTypeName))
            throw new SkycicBizException("ErridnInventory.Mst_InvOutType_CreateX_InvalidInvOutTypeName", "Tên loại xuất kho không được trống.");
        if (await db.MstInvOutTypes.AnyAsync(x => x.InvOutType.ToUpper() == code))
            throw new SkycicBizException("ErridnInventory.Mst_InvOutType_CheckDB_InvOutTypeExist", $"Mã loại xuất kho '{code}' đã tồn tại.");

        var entity = new MstInvOutType
        {
            NetworkId = input.NetworkId,
            InvOutType = code,
            InvOutTypeName = input.InvOutTypeName.Trim(),
            FlagActive = input.FlagActive,
            FlagStatistic = input.FlagStatistic,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstInvOutTypes.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstInvOutType> UpdateInvOutTypeAsync(string code, MstInvOutTypeUpdateReq req, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInvOutTypes.FirstOrDefaultAsync(x => x.InvOutType.ToUpper() == upper)
            ?? throw new SkycicBizException("ErridnInventory.Mst_InvOutType_CheckDB_InvOutTypeNotFound", $"Không tìm thấy loại xuất kho '{code}'.");

        if (req.InvOutTypeName != null)
        {
            if (string.IsNullOrWhiteSpace(req.InvOutTypeName))
                throw new SkycicBizException("ErridnInventory.Mst_InvOutType_UpdateX_InvalidInvOutTypeName", "Tên loại xuất kho không được trống.");
            cur.InvOutTypeName = req.InvOutTypeName.Trim();
        }
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        if (req.FlagStatistic.HasValue) cur.FlagStatistic = req.FlagStatistic.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteInvOutTypeAsync(string code, string actor)
    {
        var upper = code?.Trim().ToUpper() ?? "";
        var cur = await db.MstInvOutTypes.FirstOrDefaultAsync(x => x.InvOutType.ToUpper() == upper);
        if (cur == null)
            return new(false, $"Không tìm thấy loại xuất kho '{code}'.", "ErridnInventory.Mst_InvOutType_CheckDB_InvOutTypeNotFound");
        if (await db.Docs.AnyAsync(d => d.Type == DocType.Out && d.InvType != null && d.InvType.ToUpper() == upper))
            return new(false, $"Loại xuất kho '{cur.InvOutType}' đã liên kết phiếu xuất kho, không được phép xóa.", "ErridnInventory.Mst_InvOutType_Delete_InvOutTypeNotAllowDelete");
        db.MstInvOutTypes.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa loại xuất kho '{cur.InvOutType}'.");
    }
}
