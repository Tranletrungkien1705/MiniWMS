using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// FILTER & DTO MODELS — TURBO-B WAVE 2 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

// ── Màn 1: Rpt_InventoryInDtl ──
public sealed class RptInventoryInDtlFilter
{
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public string? InvCode { get; set; }
    public string? ProductGroupCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInventoryInDtlRow(
    string DocNo,
    DateTime? ApprDateUTC,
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
    decimal UPIn,
    decimal VAT,
    decimal ValInvIn,
    decimal ValVAT,
    decimal ValInAfterDesc,
    string? InvoiceNo,
    DateTime? InvoiceDate,
    string? CreateBy);

public sealed record RptInventoryInDtlResult(
    PagedResult<RptInventoryInDtlRow> Page,
    decimal SumQty,
    decimal SumValInvIn,
    decimal SumValVAT,
    decimal SumValInAfterDesc);

// ── Màn 2: Rpt_Inv_InventoryBalance ──
public sealed class RptInvBalanceFilter
{
    public DateTime? ReportDateUTC { get; set; }
    public string? InvCodes { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductGroupCode { get; set; }
    public string FlagViewInvCode { get; set; } = "1"; // 1=Theo kho, 0=Theo vị trí
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalanceRow(
    Guid OrgID,
    string InvCode,
    string InvName,
    string ListInvCode,
    string ListLocationCode,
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
    decimal QtyTotalOK,
    decimal QtyAvailOK,
    decimal QtyBlockOK,
    decimal TotalValInv,
    decimal UPInv,
    int StorageDay,
    DateTime? DayInLatest,
    string? ProductGrpCode,
    string? ProductGrpName);

public sealed record RptInvBalanceResult(
    PagedResult<RptInvBalanceRow> Page,
    decimal SumTotalValInv);

// ── Màn 3: Rpt_InvF_WarehouseCard ──
public sealed class RptWarehouseCardFilter
{
    public string? ProductCodeUser { get; set; }
    public string? InvCodes { get; set; }
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptWarehouseCardRow(
    string DocNo,
    string DateDoc,
    DateTime? ApprDTimeUTC,
    string InventoryAction,
    string InventoryActionDesc,
    string InvCode,
    string InvName,
    Guid OrgID,
    string ListInvCode,
    string ListInvName,
    string? InvCodeActual,
    string ProductCodeBase,
    string ProductCode,
    string mp_ProductCodeUser,
    string mp_ProductName,
    string? mp_ProductNameEN,
    decimal IN_TotalQty,
    decimal CUSRETURN_TotalQty,
    decimal AUDITIN_TotalQty,
    decimal MOVE_TotalQty,
    decimal OUT_TotalQty,
    decimal RETURNSUP_TotalQty,
    decimal AUDITOUT_TotalQty,
    decimal QtyTrans,
    decimal TotalQtyInv,
    string? InvFCFInCode01,
    string? InvFCFInCode02,
    string? InvFCFInCode03,
    string? InvFCFOutCode01,
    string? InvFCFOutCode02,
    string? InvFCFOutCode03);

public sealed record RptWarehouseCardResult(
    PagedResult<RptWarehouseCardRow> Page,
    decimal OpeningBalance,
    decimal ClosingBalance);

// ── Màn 4: Rpt_Inventory_In_Out_Inv ──
public sealed class RptInOutInvFilter
{
    public DateTime? ApprDTimeUTCFrom { get; set; }
    public DateTime? ApprDTimeUTCTo { get; set; }
    public string? InvCode { get; set; }
    public string? ProductGroupCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInOutInvRow(
    Guid OrgID,
    string? InvCodeActual,
    string InvCodeLeaf,
    string ListInvCode,
    string ProductCode,
    string mp_ProductCodeUser,
    string mp_ProductCodeRoot,
    string mp_ProductCodeBase,
    string mp_ProductName,
    string mp_UnitCode,
    string mu_UnitName,
    bool mp_FlagLot,
    bool mp_FlagSerial,
    string mp_ProductType,
    decimal mp_ValConvert,
    decimal BeginPeriod_In_QtyBase,
    decimal BeginPeriod_Out_QtyBase,
    decimal BeginPeriod_Inv_QtyBase,
    decimal BeginPeriod_UP,
    decimal BeginPeriod_Val,
    decimal InPeriod_In_QtyBase,
    decimal InPeriod_Out_QtyBase,
    decimal InPeriod_In_Val,
    decimal InPeriod_Out_Val,
    decimal InPeriod_In_QtyBaseDc,
    decimal InPeriod_Out_QtyBaseDc,
    decimal InPeriod_In_ValDc,
    decimal InPeriod_Out_ValDc,
    decimal EndPeriod_Inv_QtyBase,
    decimal EndPeriod_Inv_Val);

// ── Màn 5: Rpt_Inv_InventoryBalance_Minimum ──
public sealed class RptInvBalanceMinimumFilter
{
    public DateTime? ToDate { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? ProductGroupCode { get; set; }
    public bool OnlyBelowMin { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalanceMinimumRow(
    Guid OrgID,
    string InvCode,
    string ProductCode,
    string mp_ProductCodeBase,
    string mp_ProductCodeRoot,
    string mp_ProductCodeUser,
    string mp_ProductName,
    string? mp_ProductNameEN,
    string? mp_ProductGrpCode,
    string? mpc_ProductGrpName,
    bool mp_FlagLot,
    bool mp_FlagSerial,
    string mp_ProductType,
    string mp_UnitCode,
    string mu_UnitName,
    decimal mp_ValConvert,
    decimal QtyMinSt,
    decimal QtyMaxSt,
    decimal QtyTotalOK,
    decimal QtyAvailOK,
    decimal QtyBlockOK,
    decimal UPInv,
    decimal TotalValInv);

// ── Màn 6: Rpt_Inv_InventoryBalance_StorageTime ──
public sealed class RptInvBalanceStorageTimeFilter
{
    public DateTime? ToDate { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? ProductGroupCode { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public sealed record RptInvBalanceStorageTimeRow(
    Guid OrgID,
    string InvCode,
    string ProductCode,
    string mp_ProductCodeBase,
    string mp_ProductCodeRoot,
    string mp_ProductCodeUser,
    string mp_ProductName,
    string? mp_ProductNameEN,
    string? mp_ProductGrpCode,
    string? mpc_ProductGrpName,
    bool mp_FlagLot,
    bool mp_FlagSerial,
    string mp_ProductType,
    string mp_UnitCode,
    string mu_UnitName,
    decimal mp_ValConvert,
    decimal QtyTotalOK,
    decimal QtyAvailOK,
    decimal QtyBlockOK,
    decimal UPInv,
    decimal TotalValInv,
    decimal TotalInvValue,
    decimal QtyMinSt,
    decimal QtyMaxSt,
    DateTime? LastDTimeInvIn,
    int StorageTime);

// ── Màn 7..12 Update & Assignment DTOs ──
public sealed class MstUnitUpdateReq
{
    public string? UnitCodeUser { get; set; }
    public string? UnitName { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstCustomerGroupUpdateReq
{
    public string? CustomerGrpCodeParent { get; set; }
    public string? CustomerGrpName { get; set; }
    public string? CustomerGrpDesc { get; set; }
    public int? CustomerGrpLevel { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstCustomerSourceUpdateReq
{
    public string? CustomerSourceCodeParent { get; set; }
    public string? CustomerSourceName { get; set; }
    public string? CustomerSourceDesc { get; set; }
    public int? CustomerSourceLevel { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstProductGroupUpdateReq
{
    public string? ProductGrpCodeParent { get; set; }
    public string? ProductGrpName { get; set; }
    public string? ProductGrpDesc { get; set; }
    public string? BrandCode { get; set; }
    public int? ProductGrpLevel { get; set; }
    public bool? FlagFg { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class UserMapInventorySaveReq
{
    public string InvCode { get; set; } = "";
    public List<string> UserCodes { get; set; } = [];
    public string? Remark { get; set; }
}

public sealed class SysGroupUpdateReq
{
    public string? GroupName { get; set; }
    public bool? FlagActive { get; set; }
    public string? Mst { get; set; }
}

public sealed class SysGroupUsersSaveReq
{
    public string GroupCode { get; set; } = "";
    public List<string> UserCodes { get; set; } = [];
}

public sealed class SysGroupAccessSaveReq
{
    public string GroupCode { get; set; } = "";
    public List<string> ObjectCodes { get; set; } = [];
}

public interface ITurboBWave2Service
{
    // Reports (6 màn)
    Task<RptInventoryInDtlResult> GetRptInventoryInDtlAsync(RptInventoryInDtlFilter f);
    Task<RptInvBalanceResult> GetRptInvInventoryBalanceAsync(RptInvBalanceFilter f);
    Task<RptWarehouseCardResult> GetRptInvFWarehouseCardAsync(RptWarehouseCardFilter f);
    Task<PagedResult<RptInOutInvRow>> GetRptInventoryInOutInvAsync(RptInOutInvFilter f);
    Task<PagedResult<RptInvBalanceMinimumRow>> GetRptInvInventoryBalanceMinimumAsync(RptInvBalanceMinimumFilter f);
    Task<PagedResult<RptInvBalanceStorageTimeRow>> GetRptInvInventoryBalanceStorageTimeAsync(RptInvBalanceStorageTimeFilter f);

    // Mst_Unit (Màn 7)
    Task<PagedResult<MstUnit>> SearchUnitsAsync(MstMasterFilter f);
    Task<MstUnit?> GetUnitAsync(string code);
    Task<MstUnit> CreateUnitAsync(MstUnit input, string actor);
    Task<MstUnit> UpdateUnitAsync(string code, MstUnitUpdateReq req, string actor);
    Task<BizOpResult> DeleteUnitAsync(string code, string actor);

    // Mst_CustomerGroup (Màn 8)
    Task<PagedResult<MstCustomerGroup>> SearchCustomerGroupsAsync(MstMasterFilter f);
    Task<MstCustomerGroup?> GetCustomerGroupAsync(string code);
    Task<MstCustomerGroup> CreateCustomerGroupAsync(MstCustomerGroup input, string actor);
    Task<MstCustomerGroup> UpdateCustomerGroupAsync(string code, MstCustomerGroupUpdateReq req, string actor);
    Task<BizOpResult> DeleteCustomerGroupAsync(string code, string actor);

    // Mst_CustomerSource (Màn 9)
    Task<PagedResult<MstCustomerSource>> SearchCustomerSourcesAsync(MstMasterFilter f);
    Task<MstCustomerSource?> GetCustomerSourceAsync(string code);
    Task<MstCustomerSource> CreateCustomerSourceAsync(MstCustomerSource input, string actor);
    Task<MstCustomerSource> UpdateCustomerSourceAsync(string code, MstCustomerSourceUpdateReq req, string actor);
    Task<BizOpResult> DeleteCustomerSourceAsync(string code, string actor);

    // Mst_ProductGroup (Màn 10)
    Task<PagedResult<MstProductGroup>> SearchProductGroupsAsync(MstMasterFilter f);
    Task<MstProductGroup?> GetProductGroupAsync(string code);
    Task<MstProductGroup> CreateProductGroupAsync(MstProductGroup input, string actor);
    Task<MstProductGroup> UpdateProductGroupAsync(string code, MstProductGroupUpdateReq req, string actor);
    Task<BizOpResult> DeleteProductGroupAsync(string code, string actor);

    // Mst_UserMapInventory (Màn 11)
    Task<List<SysUser>> GetSysUsersAsync();
    Task<List<MstUserMapInventory>> GetUserMapInventoryByInvAsync(string invCode);
    Task<List<MstUserMapInventory>> SaveUserMapInventoryAsync(UserMapInventorySaveReq req, string actor);

    // Sys_Group + Sys_UserInGroup + Sys_Access (Màn 12)
    Task<PagedResult<SysGroup>> SearchSysGroupsAsync(MstMasterFilter f);
    Task<SysGroup?> GetSysGroupAsync(string groupCode);
    Task<SysGroup> CreateSysGroupAsync(SysGroup input, string actor);
    Task<SysGroup> UpdateSysGroupAsync(string groupCode, SysGroupUpdateReq req, string actor);
    Task<BizOpResult> DeleteSysGroupAsync(string groupCode, string actor);
    Task<List<SysUserInGroup>> GetUsersInGroupAsync(string groupCode);
    Task<List<SysUserInGroup>> SaveUsersInGroupAsync(SysGroupUsersSaveReq req, string actor);
    Task<List<SysObject>> GetSysObjectsAsync();
    Task<List<SysAccess>> GetAccessByGroupAsync(string groupCode);
    Task<List<SysAccess>> SaveAccessByGroupAsync(SysGroupAccessSaveReq req, string actor);
}

public class TurboBWave2Service(AppDbContext db) : ITurboBWave2Service
{
    private static bool MatchText(string? value, string q)
        => !string.IsNullOrEmpty(value) && value.Contains(q, StringComparison.OrdinalIgnoreCase);

    private static string NormCode(string? s) => (s ?? "").Trim().ToUpperInvariant();

    // ═══════════════════════════════════════════════════════════
    // MÀN 1: Rpt_InventoryInDtl
    // ═══════════════════════════════════════════════════════════

    public async Task<RptInventoryInDtlResult> GetRptInventoryInDtlAsync(RptInventoryInDtlFilter f)
    {
        var query = db.Docs
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.In && d.Status == DocStatus.Posted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.InvCode))
        {
            var invUpper = NormCode(f.InvCode);
            query = query.Where(d => d.ToWarehouse != null && d.ToWarehouse.Code == invUpper);
        }

        var docs = await query.AsNoTracking().OrderByDescending(d => d.ApprovedAt ?? d.Date).ToListAsync();

        var fromDt = f.ApprDTimeUTCFrom?.Date;
        var toDt = f.ApprDTimeUTCTo?.Date.AddDays(1).AddTicks(-1);
        if (fromDt.HasValue) docs = docs.Where(d => (d.ApprovedAt ?? d.Date) >= fromDt.Value).ToList();
        if (toDt.HasValue) docs = docs.Where(d => (d.ApprovedAt ?? d.Date) <= toDt.Value).ToList();

        var custMap = await db.Customers.ToDictionaryAsync(c => NormCode(c.CustomerCode), c => c);
        var grpMap = await db.MstProductGroups.ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g.ProductGrpDesc ?? g.ProductGrpName);
        var prodQ = f.ProductCodeUser?.Trim();
        var grpQ = f.ProductGroupCode?.Trim();

        var rows = new List<RptInventoryInDtlRow>();
        foreach (var d in docs)
        {
            Customer? cust = null;
            if (!string.IsNullOrWhiteSpace(d.CustomerCode))
                custMap.TryGetValue(NormCode(d.CustomerCode), out cust);

            foreach (var l in d.Lines)
            {
                var p = l.Product;
                if (p == null) continue;
                var pGrp = p.ProductGrpCode ?? p.Category;
                if (!string.IsNullOrWhiteSpace(grpQ) && !string.Equals(pGrp, grpQ, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrWhiteSpace(prodQ) &&
                    !MatchText(p.Code, prodQ) &&
                    !MatchText(p.ProductCodeUser, prodQ) &&
                    !MatchText(p.Name, prodQ))
                    continue;

                var pGrpName = !string.IsNullOrWhiteSpace(pGrp) && grpMap.TryGetValue(NormCode(pGrp), out var gn) ? gn : pGrp;
                var valInvIn = l.ValBeforeVat > 0 ? l.ValBeforeVat : l.Quantity * l.UnitPrice;
                var valVat = l.ValVat > 0 ? l.ValVat : Math.Round(valInvIn * (l.VatRate / 100m), 2);
                var valAfter = l.ValAfterDesc > 0 ? l.ValAfterDesc : (valInvIn + valVat);

                rows.Add(new RptInventoryInDtlRow(
                    DocNo: d.Code,
                    ApprDateUTC: d.ApprovedAt ?? d.Date,
                    InvCode: d.ToWarehouse?.Code ?? "",
                    InvName: d.ToWarehouse?.Name ?? "",
                    LocationCode: l.ActualLocation,
                    LocationName: l.ActualLocation,
                    CustomerCodeSys: cust?.CustomerCodeSys,
                    CustomerCode: d.CustomerCode,
                    CustomerName: d.PartnerName ?? cust?.CustomerName,
                    ProductGrpCode: pGrp,
                    ProductGrpName: pGrpName,
                    ProductCode: p.Code,
                    ProductCodeUser: p.ProductCodeUser ?? p.Code,
                    ProductName: p.Name,
                    UnitCode: l.UnitCode ?? p.Uom,
                    UnitName: l.UnitCode ?? p.Uom,
                    Qty: l.Quantity,
                    UPIn: l.UnitPrice,
                    VAT: l.VatRate,
                    ValInvIn: valInvIn,
                    ValVAT: valVat,
                    ValInAfterDesc: valAfter,
                    InvoiceNo: d.InvoiceNo,
                    InvoiceDate: d.InvoiceDate,
                    CreateBy: d.CreatedBy));
            }
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new RptInventoryInDtlResult(
            new PagedResult<RptInventoryInDtlRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize),
            rows.Sum(r => r.Qty),
            rows.Sum(r => r.ValInvIn),
            rows.Sum(r => r.ValVAT),
            rows.Sum(r => r.ValInAfterDesc));
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 2: Rpt_Inv_InventoryBalance
    // ═══════════════════════════════════════════════════════════

    public async Task<RptInvBalanceResult> GetRptInvInventoryBalanceAsync(RptInvBalanceFilter f)
    {
        var rows = await ComputeInventoryBalanceRowsAsync(f);
        var sumTotal = rows.Sum(r => r.TotalValInv);
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new RptInvBalanceResult(
            new PagedResult<RptInvBalanceRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize),
            sumTotal);
    }

    private async Task<List<RptInvBalanceRow>> ComputeInventoryBalanceRowsAsync(RptInvBalanceFilter f)
    {
        var cutoff = (f.ReportDateUTC ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var warehouses = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id);
        var products = await db.Products.AsNoTracking().ToDictionaryAsync(p => p.Id);
        var docs = await db.Docs.AsNoTracking().Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync();
        docs = docs.Where(d => (d.ApprovedAt ?? d.Date) <= cutoff).ToList();

        var invSet = string.IsNullOrWhiteSpace(f.InvCodes)
            ? null
            : f.InvCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormCode).ToHashSet();

        // Tính tồn theo (ProductId, WhId, Location)
        var balMap = new Dictionary<(int pid, int wid, string loc), (decimal qty, DateTime? lastIn)>();
        void AddQty(int pid, int wid, string loc, decimal delta, DateTime? inAt)
        {
            var key = (pid, wid, loc);
            balMap.TryGetValue(key, out var cur);
            var latest = cur.lastIn;
            if (inAt.HasValue && (!latest.HasValue || inAt.Value > latest.Value)) latest = inAt.Value;
            balMap[key] = (cur.qty + delta, latest);
        }

        foreach (var d in docs)
        {
            var dt = d.ApprovedAt ?? d.Date;
            foreach (var l in d.Lines)
            {
                var loc = l.ActualLocation ?? "";
                if (d.Type == DocType.In && d.ToWarehouseId.HasValue)
                    AddQty(l.ProductId, d.ToWarehouseId.Value, loc, l.Quantity, dt);
                else if (d.Type == DocType.Out && d.FromWarehouseId.HasValue)
                    AddQty(l.ProductId, d.FromWarehouseId.Value, loc, -l.Quantity, null);
                else if (d.Type == DocType.Transfer)
                {
                    if (d.FromWarehouseId.HasValue) AddQty(l.ProductId, d.FromWarehouseId.Value, loc, -l.Quantity, null);
                    if (d.ToWarehouseId.HasValue) AddQty(l.ProductId, d.ToWarehouseId.Value, loc, l.Quantity, dt);
                }
            }
        }

        var prodQ = f.ProductCode?.Trim();
        var grpQ = f.ProductGroupCode?.Trim();
        var byLoc = f.FlagViewInvCode == "0";

        var filtered = balMap
            .Where(kv =>
            {
                if (!warehouses.TryGetValue(kv.Key.wid, out var wh)) return false;
                if (invSet != null && invSet.Count > 0 && !invSet.Contains(NormCode(wh.Code))) return false;
                return kv.Value.qty != 0;
            })
            .ToList();

        var groups = byLoc
            ? filtered.GroupBy(kv => (kv.Key.pid, kv.Key.wid, kv.Key.loc))
            : filtered.GroupBy(kv => (kv.Key.pid, wid: 0, loc: ""));

        var refDate = (f.ReportDateUTC ?? DateTime.Today).Date;
        var rows = new List<RptInvBalanceRow>();
        foreach (var g in groups)
        {
            if (!products.TryGetValue(g.Key.pid, out var p)) continue;
            var pGrp = p.ProductGrpCode ?? p.Category;
            if (!string.IsNullOrWhiteSpace(grpQ) && !string.Equals(pGrp, grpQ, StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrWhiteSpace(prodQ) && !MatchText(p.Code, prodQ) && !MatchText(p.ProductCodeUser, prodQ) && !MatchText(p.Name, prodQ)) continue;

            var qty = g.Sum(x => x.Value.qty);
            if (qty <= 0) continue;

            var whCodes = g.Select(x => warehouses[x.Key.wid].Code).Distinct().ToList();
            var whNames = g.Select(x => warehouses[x.Key.wid].Name).Distinct().ToList();
            var locs = g.Select(x => x.Key.loc).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
            var dayIn = g.Max(x => x.Value.lastIn);
            var storageDay = dayIn.HasValue ? Math.Max(0, (refDate - dayIn.Value.Date).Days) : 0;
            var upInv = p.CostPrice;

            rows.Add(new RptInvBalanceRow(
                OrgID: p.OrgId,
                InvCode: string.Join(",", whCodes),
                InvName: string.Join(", ", whNames),
                ListInvCode: string.Join(",", whCodes),
                ListLocationCode: string.Join(",", locs),
                ProductCode: p.Code,
                mp_ProductCodeBase: p.ProductCodeBase ?? p.Code,
                mp_ProductCodeRoot: p.ProductCodeRoot ?? p.Code,
                mp_ProductCodeUser: p.ProductCodeUser ?? p.Code,
                mp_ProductName: p.Name,
                mp_ProductNameEN: p.ProductNameEn,
                mp_FlagLot: p.FlagLot,
                mp_FlagSerial: p.FlagSerial,
                mp_ProductType: p.ProductType ?? "PRODUCT",
                mp_UnitCode: p.Uom,
                mp_ValConvert: p.ValConvert > 0 ? p.ValConvert : 1m,
                mu_UnitName: p.Uom,
                QtyTotalOK: qty,
                QtyAvailOK: qty,
                QtyBlockOK: 0m,
                TotalValInv: qty * upInv,
                UPInv: upInv,
                StorageDay: storageDay,
                DayInLatest: dayIn,
                ProductGrpCode: pGrp,
                ProductGrpName: pGrp));
        }

        return rows.OrderBy(r => r.mp_ProductCodeUser).ThenBy(r => r.InvCode).ToList();
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 3: Rpt_InvF_WarehouseCard
    // ═══════════════════════════════════════════════════════════

    public async Task<RptWarehouseCardResult> GetRptInvFWarehouseCardAsync(RptWarehouseCardFilter f)
    {
        var prodQ = f.ProductCodeUser?.Trim();
        var products = await db.Products.AsNoTracking().ToListAsync();
        Product? targetProd = null;
        if (!string.IsNullOrWhiteSpace(prodQ))
        {
            var upper = NormCode(prodQ);
            targetProd = products.FirstOrDefault(p => NormCode(p.ProductCodeUser) == upper || NormCode(p.Code) == upper)
                ?? products.FirstOrDefault(p => MatchText(p.ProductCodeUser, prodQ) || MatchText(p.Name, prodQ));
        }
        else
        {
            targetProd = products.OrderBy(p => p.Id).FirstOrDefault();
        }

        if (targetProd == null)
            return new RptWarehouseCardResult(new PagedResult<RptWarehouseCardRow>([], 0, 1, f.PageSize), 0m, 0m);

        var warehouses = await db.Warehouses.ToDictionaryAsync(w => w.Id);
        var invSet = string.IsNullOrWhiteSpace(f.InvCodes)
            ? null
            : f.InvCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormCode).ToHashSet();

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted && d.Lines.Any(l => l.ProductId == targetProd.Id))
            .OrderBy(d => d.ApprovedAt ?? d.Date).ThenBy(d => d.Id)
            .ToListAsync();

        var fromDt = f.ApprDTimeUTCFrom?.Date;
        var toDt = f.ApprDTimeUTCTo?.Date.AddDays(1).AddTicks(-1);

        // Mã chứng từ kho sinh ra từ phiếu KH trả / trả NCC / kiểm kê điều chỉnh (nguồn thật từ DB)
        var cusRetCodes = (await db.InvCusReturns.AsNoTracking().Where(x => x.PostedDocCode != null).Select(x => x.PostedDocCode!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var retSupCodes = (await db.InvReturnSups.AsNoTracking().Where(x => x.PostedDocCode != null).Select(x => x.PostedDocCode!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var auditInCodes = (await db.InvAudits.AsNoTracking().Where(x => x.PostedInDocCode != null).Select(x => x.PostedInDocCode!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var auditOutCodes = (await db.InvAudits.AsNoTracking().Where(x => x.PostedOutDocCode != null).Select(x => x.PostedOutDocCode!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        decimal running = 0m;
        decimal opening = 0m;
        var rows = new List<RptWarehouseCardRow>();

        foreach (var d in docs)
        {
            var dt = d.ApprovedAt ?? d.Date;
            var lineQty = d.Lines.Where(l => l.ProductId == targetProd.Id).Sum(l => (decimal)l.Quantity);
            var locs = d.Lines.Where(l => l.ProductId == targetProd.Id && !string.IsNullOrWhiteSpace(l.ActualLocation))
                .Select(l => l.ActualLocation!).Distinct().ToList();
            var listInvCode = locs.Count > 0 ? string.Join(",", locs) : "";

            var transactions = new List<(int whId, string action, string desc, decimal qtySigned, decimal inQ, decimal outQ, decimal moveQ)>();
            if (d.Type == DocType.In && d.ToWarehouseId.HasValue)
                transactions.Add((d.ToWarehouseId.Value, "IN", "Nhập kho", lineQty, lineQty, 0m, 0m));
            else if (d.Type == DocType.Out && d.FromWarehouseId.HasValue)
                transactions.Add((d.FromWarehouseId.Value, "OUT", "Xuất kho", -lineQty, 0m, lineQty, 0m));
            else if (d.Type == DocType.Transfer)
            {
                if (d.FromWarehouseId.HasValue)
                    transactions.Add((d.FromWarehouseId.Value, "MOVE_OUT", "Chuyển đi", -lineQty, 0m, 0m, -lineQty));
                if (d.ToWarehouseId.HasValue)
                    transactions.Add((d.ToWarehouseId.Value, "MOVE_IN", "Chuyển đến", lineQty, 0m, 0m, lineQty));
            }

            // Phân loại chứng từ tồn kho sinh ra từ phiếu điều chỉnh/trả hàng để tách đúng 4 luồng
            string? docKind = null;
            if (d.Type == DocType.In)
                docKind = cusRetCodes.Contains(d.Code) ? "CUSRETURN" : auditInCodes.Contains(d.Code) ? "AUDITIN" : null;
            else if (d.Type == DocType.Out)
                docKind = retSupCodes.Contains(d.Code) ? "RETURNSUP" : auditOutCodes.Contains(d.Code) ? "AUDITOUT" : null;
            string kindDesc(string baseDesc) => docKind switch
            {
                "CUSRETURN" => "Khách hàng trả lại",
                "AUDITIN" => "Nhập điều chỉnh kiểm kê",
                "RETURNSUP" => "Xuất trả nhà cung cấp",
                "AUDITOUT" => "Xuất điều chỉnh kiểm kê",
                _ => baseDesc
            };

            foreach (var t in transactions)
            {
                if (!warehouses.TryGetValue(t.whId, out var wh)) continue;
                if (invSet != null && invSet.Count > 0 && !invSet.Contains(NormCode(wh.Code))) continue;

                running += t.qtySigned;
                if (fromDt.HasValue && dt < fromDt.Value)
                {
                    opening = running;
                    continue;
                }
                if (toDt.HasValue && dt > toDt.Value) continue;

                rows.Add(new RptWarehouseCardRow(
                    DocNo: d.Code,
                    DateDoc: dt.ToString("yyyy-MM-dd"),
                    ApprDTimeUTC: dt,
                    InventoryAction: docKind ?? t.action,
                    InventoryActionDesc: string.IsNullOrWhiteSpace(d.Note) ? kindDesc(t.desc) : $"{kindDesc(t.desc)} — {d.Note}",
                    InvCode: wh.Code,
                    InvName: wh.Name,
                    OrgID: d.OrgId,
                    ListInvCode: string.IsNullOrEmpty(listInvCode) ? wh.Code : listInvCode,
                    ListInvName: wh.Name,
                    InvCodeActual: locs.FirstOrDefault(),
                    ProductCodeBase: targetProd.ProductCodeBase ?? targetProd.Code,
                    ProductCode: targetProd.Code,
                    mp_ProductCodeUser: targetProd.ProductCodeUser ?? targetProd.Code,
                    mp_ProductName: targetProd.Name,
                    mp_ProductNameEN: targetProd.ProductNameEn,
                    IN_TotalQty: docKind == null ? t.inQ : 0m,
                    CUSRETURN_TotalQty: docKind == "CUSRETURN" ? t.inQ : 0m,
                    AUDITIN_TotalQty: docKind == "AUDITIN" ? t.inQ : 0m,
                    MOVE_TotalQty: t.moveQ,
                    OUT_TotalQty: docKind == null ? t.outQ : 0m,
                    RETURNSUP_TotalQty: docKind == "RETURNSUP" ? t.outQ : 0m,
                    AUDITOUT_TotalQty: docKind == "AUDITOUT" ? t.outQ : 0m,
                    QtyTrans: t.qtySigned,
                    TotalQtyInv: running,
                    InvFCFInCode01: d.Type == DocType.In ? d.InvCfCode01 : null,
                    InvFCFInCode02: d.Type == DocType.In ? d.InvCfCode02 : null,
                    InvFCFInCode03: d.Type == DocType.In ? d.InvCfCode03 : null,
                    InvFCFOutCode01: d.Type == DocType.Out ? d.InvCfCode01 : null,
                    InvFCFOutCode02: d.Type == DocType.Out ? d.InvCfCode02 : null,
                    InvFCFOutCode03: d.Type == DocType.Out ? d.InvCfCode03 : null));
            }
        }

        var closing = rows.Count > 0 ? rows[^1].TotalQtyInv : opening;
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new RptWarehouseCardResult(
            new PagedResult<RptWarehouseCardRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize),
            opening,
            closing);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 4: Rpt_Inventory_In_Out_Inv
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInOutInvRow>> GetRptInventoryInOutInvAsync(RptInOutInvFilter f)
    {
        var fromDt = (f.ApprDTimeUTCFrom ?? DateTime.Today.AddMonths(-1)).Date;
        var toDt = (f.ApprDTimeUTCTo ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var warehouses = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id);
        var products = await db.Products.AsNoTracking().ToListAsync();
        var docs = await db.Docs.AsNoTracking().Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync();

        var invUpper = string.IsNullOrWhiteSpace(f.InvCode) ? null : NormCode(f.InvCode);
        var prodQ = f.ProductCodeUser?.Trim();
        var grpQ = f.ProductGroupCode?.Trim();

        var rows = new List<RptInOutInvRow>();
        foreach (var p in products.OrderBy(x => x.Code))
        {
            var pGrp = p.ProductGrpCode ?? p.Category;
            if (!string.IsNullOrWhiteSpace(grpQ) && !string.Equals(pGrp, grpQ, StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrWhiteSpace(prodQ) && !MatchText(p.Code, prodQ) && !MatchText(p.ProductCodeUser, prodQ) && !MatchText(p.Name, prodQ)) continue;

            decimal begIn = 0, begOut = 0, perIn = 0, perOut = 0, perInDc = 0, perOutDc = 0;
            decimal perInVal = 0, perOutVal = 0;
            var whSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var d in docs)
            {
                var dt = d.ApprovedAt ?? d.Date;
                if (dt > toDt) continue;
                var lines = d.Lines.Where(l => l.ProductId == p.Id).ToList();
                if (lines.Count == 0) continue;

                foreach (var l in lines)
                {
                    void Apply(int whId, bool isIn, bool isTransfer)
                    {
                        if (!warehouses.TryGetValue(whId, out var wh)) return;
                        if (invUpper != null && NormCode(wh.Code) != invUpper) return;
                        whSet.Add(wh.Code);
                        var val = l.Quantity * p.CostPrice; // Giá trị theo giá vốn nhất quán (không trộn giá bán/đơn giá chứng từ)
                        if (dt < fromDt)
                        {
                            if (isIn) begIn += l.Quantity; else begOut += l.Quantity;
                        }
                        else
                        {
                            if (isTransfer)
                            {
                                if (isIn) perInDc += l.Quantity; else perOutDc += l.Quantity;
                            }
                            else
                            {
                                if (isIn) { perIn += l.Quantity; perInVal += val; }
                                else { perOut += l.Quantity; perOutVal += val; }
                            }
                        }
                    }

                    if (d.Type == DocType.In && d.ToWarehouseId.HasValue) Apply(d.ToWarehouseId.Value, true, false);
                    else if (d.Type == DocType.Out && d.FromWarehouseId.HasValue) Apply(d.FromWarehouseId.Value, false, false);
                    else if (d.Type == DocType.Transfer)
                    {
                        if (d.FromWarehouseId.HasValue) Apply(d.FromWarehouseId.Value, false, true);
                        if (d.ToWarehouseId.HasValue) Apply(d.ToWarehouseId.Value, true, true);
                    }
                }
            }

            var begInv = begIn - begOut;
            var endInv = begInv + perIn + perInDc - perOut - perOutDc;
            if (begInv == 0 && perIn == 0 && perOut == 0 && perInDc == 0 && perOutDc == 0 && endInv == 0) continue;

            var listWh = whSet.Count > 0 ? string.Join(",", whSet.OrderBy(x => x)) : "";
            rows.Add(new RptInOutInvRow(
                OrgID: p.OrgId,
                InvCodeActual: listWh,
                InvCodeLeaf: listWh,
                ListInvCode: listWh,
                ProductCode: p.Code,
                mp_ProductCodeUser: p.ProductCodeUser ?? p.Code,
                mp_ProductCodeRoot: p.ProductCodeRoot ?? p.Code,
                mp_ProductCodeBase: p.ProductCodeBase ?? p.Code,
                mp_ProductName: p.Name,
                mp_UnitCode: p.Uom,
                mu_UnitName: p.Uom,
                mp_FlagLot: p.FlagLot,
                mp_FlagSerial: p.FlagSerial,
                mp_ProductType: p.ProductType ?? "PRODUCT",
                mp_ValConvert: p.ValConvert > 0 ? p.ValConvert : 1m,
                BeginPeriod_In_QtyBase: begIn,
                BeginPeriod_Out_QtyBase: begOut,
                BeginPeriod_Inv_QtyBase: begInv,
                BeginPeriod_UP: p.CostPrice,
                BeginPeriod_Val: begInv * p.CostPrice,
                InPeriod_In_QtyBase: perIn,
                InPeriod_Out_QtyBase: perOut,
                InPeriod_In_Val: perInVal,
                InPeriod_Out_Val: perOutVal,
                InPeriod_In_QtyBaseDc: perInDc,
                InPeriod_Out_QtyBaseDc: perOutDc,
                InPeriod_In_ValDc: perInDc * p.CostPrice,
                InPeriod_Out_ValDc: perOutDc * p.CostPrice,
                EndPeriod_Inv_QtyBase: endInv,
                EndPeriod_Inv_Val: endInv * p.CostPrice));
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptInOutInvRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 5: Rpt_Inv_InventoryBalance_Minimum
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvBalanceMinimumRow>> GetRptInvInventoryBalanceMinimumAsync(RptInvBalanceMinimumFilter f)
    {
        var balRows = await ComputeInventoryBalanceRowsAsync(new RptInvBalanceFilter
        {
            ReportDateUTC = f.ToDate,
            ProductCode = f.ProductCodeUser,
            ProductGroupCode = f.ProductGroupCode,
            FlagViewInvCode = "1"
        });
        var products = await db.Products.ToDictionaryAsync(p => NormCode(p.Code));
        var balByCode = balRows.ToDictionary(r => NormCode(r.ProductCode));
        var grpMap = await db.MstProductGroups.ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g.ProductGrpDesc ?? g.ProductGrpName);

        var prodQ = f.ProductCodeUser?.Trim();
        var grpQ = f.ProductGroupCode?.Trim();
        var rows = new List<RptInvBalanceMinimumRow>();

        foreach (var p in products.Values.OrderBy(x => x.Code))
        {
            var pGrp = p.ProductGrpCode ?? p.Category;
            if (!string.IsNullOrWhiteSpace(grpQ) && !string.Equals(pGrp, grpQ, StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrWhiteSpace(prodQ) && !MatchText(p.Code, prodQ) && !MatchText(p.ProductCodeUser, prodQ) && !MatchText(p.Name, prodQ)) continue;

            balByCode.TryGetValue(NormCode(p.Code), out var br);
            var qtyOk = br?.QtyTotalOK ?? 0m;
            if (f.OnlyBelowMin && qtyOk > p.MinStock) continue;

            var pGrpName = !string.IsNullOrWhiteSpace(pGrp) && grpMap.TryGetValue(NormCode(pGrp), out var gn) ? gn : pGrp;
            rows.Add(new RptInvBalanceMinimumRow(
                OrgID: p.OrgId,
                InvCode: br?.InvCode ?? "",
                ProductCode: p.Code,
                mp_ProductCodeBase: p.ProductCodeBase ?? p.Code,
                mp_ProductCodeRoot: p.ProductCodeRoot ?? p.Code,
                mp_ProductCodeUser: p.ProductCodeUser ?? p.Code,
                mp_ProductName: p.Name,
                mp_ProductNameEN: p.ProductNameEn,
                mp_ProductGrpCode: pGrp,
                mpc_ProductGrpName: pGrpName,
                mp_FlagLot: p.FlagLot,
                mp_FlagSerial: p.FlagSerial,
                mp_ProductType: p.ProductType ?? "PRODUCT",
                mp_UnitCode: p.Uom,
                mu_UnitName: p.Uom,
                mp_ValConvert: p.ValConvert > 0 ? p.ValConvert : 1m,
                QtyMinSt: p.MinStock,
                QtyMaxSt: p.MaxStock,
                QtyTotalOK: qtyOk,
                QtyAvailOK: qtyOk,
                QtyBlockOK: 0m,
                UPInv: p.CostPrice,
                TotalValInv: qtyOk * p.CostPrice));
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptInvBalanceMinimumRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 6: Rpt_Inv_InventoryBalance_StorageTime
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvBalanceStorageTimeRow>> GetRptInvInventoryBalanceStorageTimeAsync(RptInvBalanceStorageTimeFilter f)
    {
        var balRows = await ComputeInventoryBalanceRowsAsync(new RptInvBalanceFilter
        {
            ReportDateUTC = f.ToDate,
            ProductCode = f.ProductCodeUser,
            ProductGroupCode = f.ProductGroupCode,
            FlagViewInvCode = "1"
        });
        var products = await db.Products.ToDictionaryAsync(p => NormCode(p.Code));
        var grpMap = await db.MstProductGroups.ToDictionaryAsync(g => NormCode(g.ProductGrpCode), g => g.ProductGrpDesc ?? g.ProductGrpName);

        var rows = new List<RptInvBalanceStorageTimeRow>();
        foreach (var r in balRows)
        {
            products.TryGetValue(NormCode(r.ProductCode), out var p);
            var pGrp = r.ProductGrpCode;
            var pGrpName = !string.IsNullOrWhiteSpace(pGrp) && grpMap.TryGetValue(NormCode(pGrp), out var gn) ? gn : pGrp;
            rows.Add(new RptInvBalanceStorageTimeRow(
                OrgID: r.OrgID,
                InvCode: r.InvCode,
                ProductCode: r.ProductCode,
                mp_ProductCodeBase: r.mp_ProductCodeBase,
                mp_ProductCodeRoot: r.mp_ProductCodeRoot,
                mp_ProductCodeUser: r.mp_ProductCodeUser,
                mp_ProductName: r.mp_ProductName,
                mp_ProductNameEN: r.mp_ProductNameEN,
                mp_ProductGrpCode: pGrp,
                mpc_ProductGrpName: pGrpName,
                mp_FlagLot: r.mp_FlagLot,
                mp_FlagSerial: r.mp_FlagSerial,
                mp_ProductType: r.mp_ProductType,
                mp_UnitCode: r.mp_UnitCode,
                mu_UnitName: r.mu_UnitName,
                mp_ValConvert: r.mp_ValConvert,
                QtyTotalOK: r.QtyTotalOK,
                QtyAvailOK: r.QtyAvailOK,
                QtyBlockOK: r.QtyBlockOK,
                UPInv: r.UPInv,
                TotalValInv: r.TotalValInv,
                TotalInvValue: r.TotalValInv,
                QtyMinSt: p?.MinStock ?? 0,
                QtyMaxSt: p?.MaxStock ?? 0,
                LastDTimeInvIn: r.DayInLatest,
                StorageTime: r.StorageDay));
        }

        rows = rows.OrderByDescending(x => x.StorageTime).ThenBy(x => x.mp_ProductCodeUser).ToList();
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<RptInvBalanceStorageTimeRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 7: Mst_Unit
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstUnit>> SearchUnitsAsync(MstMasterFilter f)
    {
        var query = db.MstUnits.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.UnitCode, pat) || EF.Functions.Like(x.UnitCodeUser, pat) || EF.Functions.Like(x.UnitName, pat));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.UnitCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.UnitCode, qTrim) || MatchText(x.UnitCodeUser, qTrim) || MatchText(x.UnitName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstUnit>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstUnit?> GetUnitAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var norm = NormCode(code);
        return await db.MstUnits.FirstOrDefaultAsync(x => x.UnitCode == norm);
    }

    public async Task<MstUnit> CreateUnitAsync(MstUnit input, string actor)
    {
        var code = NormCode(!string.IsNullOrWhiteSpace(input.UnitCode) ? input.UnitCode : input.UnitCodeUser);
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Unit_SaveX_Input_Mst_UnitTblInvalid", "Mã đơn vị tính không được trống.");
        if (string.IsNullOrWhiteSpace(input.UnitName))
            throw new SkycicBizException("ErridnInventory.Mst_Unit_SaveX_Input_Mst_UnitTblInvalid", "Tên đơn vị tính không được trống.");
        if (await db.MstUnits.AnyAsync(x => x.UnitCode == code))
            throw new SkycicBizException("ErridnInventory.Mst_Unit_CheckDB_UnitCodeExist", $"Mã đơn vị '{code}' đã tồn tại.");

        var entity = new MstUnit
        {
            NetworkId = input.NetworkId,
            UnitCode = code,
            UnitCodeUser = string.IsNullOrWhiteSpace(input.UnitCodeUser) ? code : input.UnitCodeUser.Trim().ToUpperInvariant(),
            UnitName = input.UnitName.Trim(),
            Remark = input.Remark?.Trim(),
            CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid,
            FlagActive = input.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstUnits.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstUnit> UpdateUnitAsync(string code, MstUnitUpdateReq req, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstUnits.FirstOrDefaultAsync(x => x.UnitCode == norm)
            ?? throw new SkycicBizException("ErridnInventory.Mst_Unit_CheckDB_UnitCodeNotFound", $"Không tìm thấy đơn vị '{code}'.");

        if (req.UnitCodeUser != null)
        {
            if (string.IsNullOrWhiteSpace(req.UnitCodeUser))
                throw new SkycicBizException("ErridnInventory.Mst_Unit_SaveX_Input_Mst_UnitTblInvalid", "Mã đơn vị không được trống.");
            cur.UnitCodeUser = req.UnitCodeUser.Trim().ToUpperInvariant();
        }
        if (req.UnitName != null)
        {
            if (string.IsNullOrWhiteSpace(req.UnitName))
                throw new SkycicBizException("ErridnInventory.Mst_Unit_SaveX_Input_Mst_UnitTblInvalid", "Tên đơn vị không được trống.");
            cur.UnitName = req.UnitName.Trim();
        }
        if (req.Remark != null) cur.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteUnitAsync(string code, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstUnits.FirstOrDefaultAsync(x => x.UnitCode == norm);
        if (cur == null)
            return new(false, $"Không tìm thấy đơn vị '{code}'.", "ErridnInventory.Mst_Unit_CheckDB_UnitCodeNotFound");
        db.MstUnits.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa đơn vị '{cur.UnitCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 8: Mst_CustomerGroup
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstCustomerGroup>> SearchCustomerGroupsAsync(MstMasterFilter f)
    {
        var query = db.MstCustomerGroups.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.CustomerGrpCode, pat) || EF.Functions.Like(x.CustomerGrpName, pat) || (x.CustomerGrpDesc != null && EF.Functions.Like(x.CustomerGrpDesc, pat)));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.CustomerGrpCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.CustomerGrpCode, qTrim) || MatchText(x.CustomerGrpName, qTrim) || MatchText(x.CustomerGrpDesc, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstCustomerGroup>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstCustomerGroup?> GetCustomerGroupAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var norm = NormCode(code);
        return await db.MstCustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == norm);
    }

    public async Task<MstCustomerGroup> CreateCustomerGroupAsync(MstCustomerGroup input, string actor)
    {
        var code = NormCode(!string.IsNullOrWhiteSpace(input.CustomerGrpCode) ? input.CustomerGrpCode : input.CustomerGrpName);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.CustomerGrpName))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerGroup_Create_InvalidOrganName", "Mã / Tên nhóm khách hàng không được trống.");
        if (await db.MstCustomerGroups.AnyAsync(x => x.CustomerGrpCode == code))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerGroup_CheckDB_OrganExist", $"Nhóm khách hàng '{code}' đã tồn tại.");

        var entity = new MstCustomerGroup
        {
            NetworkId = input.NetworkId,
            CustomerGrpCode = code,
            CustomerGrpCodeParent = input.CustomerGrpCodeParent?.Trim().ToUpperInvariant(),
            CustomerGrpBuCode = string.IsNullOrWhiteSpace(input.CustomerGrpBuCode) ? code : input.CustomerGrpBuCode.Trim(),
            CustomerGrpBuPattern = string.IsNullOrWhiteSpace(input.CustomerGrpBuPattern) ? $"{code}%" : input.CustomerGrpBuPattern.Trim(),
            CustomerGrpLevel = input.CustomerGrpLevel,
            CustomerGrpName = input.CustomerGrpName.Trim(),
            CustomerGrpDesc = input.CustomerGrpDesc?.Trim(),
            FlagActive = input.FlagActive,
            CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstCustomerGroups.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstCustomerGroup> UpdateCustomerGroupAsync(string code, MstCustomerGroupUpdateReq req, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstCustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == norm)
            ?? throw new SkycicBizException("ErridnInventory.Mst_CustomerGroup_CheckDB_OrganNotFound", $"Không tìm thấy nhóm khách hàng '{code}'.");

        if (req.CustomerGrpName != null)
        {
            if (string.IsNullOrWhiteSpace(req.CustomerGrpName))
                throw new SkycicBizException("ErridnInventory.Mst_CustomerGroup_UpdateX_InvalidOrganName", "Tên nhóm khách hàng không được trống.");
            cur.CustomerGrpName = req.CustomerGrpName.Trim();
        }
        if (req.CustomerGrpDesc != null) cur.CustomerGrpDesc = req.CustomerGrpDesc.Trim();
        if (req.CustomerGrpCodeParent != null) cur.CustomerGrpCodeParent = req.CustomerGrpCodeParent.Trim().ToUpperInvariant();
        if (req.CustomerGrpLevel.HasValue) cur.CustomerGrpLevel = req.CustomerGrpLevel.Value;
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteCustomerGroupAsync(string code, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstCustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == norm);
        if (cur == null)
            return new(false, $"Không tìm thấy nhóm khách hàng '{code}'.", "ErridnInventory.Mst_CustomerGroup_CheckDB_OrganNotFound");
        db.MstCustomerGroups.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa nhóm khách hàng '{cur.CustomerGrpCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 9: Mst_CustomerSource
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstCustomerSource>> SearchCustomerSourcesAsync(MstMasterFilter f)
    {
        var query = db.MstCustomerSources.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.CustomerSourceCode, pat) || EF.Functions.Like(x.CustomerSourceName, pat) || (x.CustomerSourceDesc != null && EF.Functions.Like(x.CustomerSourceDesc, pat)));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.CustomerSourceCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.CustomerSourceCode, qTrim) || MatchText(x.CustomerSourceName, qTrim) || MatchText(x.CustomerSourceDesc, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstCustomerSource>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstCustomerSource?> GetCustomerSourceAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var norm = NormCode(code);
        return await db.MstCustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == norm);
    }

    public async Task<MstCustomerSource> CreateCustomerSourceAsync(MstCustomerSource input, string actor)
    {
        var code = NormCode(!string.IsNullOrWhiteSpace(input.CustomerSourceCode) ? input.CustomerSourceCode : input.CustomerSourceName);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.CustomerSourceName))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerSource_Create_InvalidOrganName", "Mã / Tên nguồn khách hàng không được trống.");
        if (await db.MstCustomerSources.AnyAsync(x => x.CustomerSourceCode == code))
            throw new SkycicBizException("ErridnInventory.Mst_CustomerSource_CheckDB_OrganExist", $"Nguồn khách hàng '{code}' đã tồn tại.");

        var entity = new MstCustomerSource
        {
            NetworkId = input.NetworkId,
            CustomerSourceCode = code,
            CustomerSourceCodeParent = input.CustomerSourceCodeParent?.Trim().ToUpperInvariant(),
            CustomerSourceBuCode = string.IsNullOrWhiteSpace(input.CustomerSourceBuCode) ? code : input.CustomerSourceBuCode.Trim(),
            CustomerSourceBuPattern = string.IsNullOrWhiteSpace(input.CustomerSourceBuPattern) ? $"{code}%" : input.CustomerSourceBuPattern.Trim(),
            CustomerSourceLevel = input.CustomerSourceLevel,
            CustomerSourceName = input.CustomerSourceName.Trim(),
            CustomerSourceDesc = input.CustomerSourceDesc?.Trim(),
            FlagActive = input.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstCustomerSources.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstCustomerSource> UpdateCustomerSourceAsync(string code, MstCustomerSourceUpdateReq req, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstCustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == norm)
            ?? throw new SkycicBizException("ErridnInventory.Mst_CustomerSource_CheckDB_OrganNotFound", $"Không tìm thấy nguồn khách hàng '{code}'.");

        if (req.CustomerSourceName != null)
        {
            if (string.IsNullOrWhiteSpace(req.CustomerSourceName))
                throw new SkycicBizException("ErridnInventory.Mst_CustomerSource_UpdateX_InvalidOrganName", "Tên nguồn khách hàng không được trống.");
            cur.CustomerSourceName = req.CustomerSourceName.Trim();
        }
        if (req.CustomerSourceDesc != null) cur.CustomerSourceDesc = req.CustomerSourceDesc.Trim();
        if (req.CustomerSourceCodeParent != null) cur.CustomerSourceCodeParent = req.CustomerSourceCodeParent.Trim().ToUpperInvariant();
        if (req.CustomerSourceLevel.HasValue) cur.CustomerSourceLevel = req.CustomerSourceLevel.Value;
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteCustomerSourceAsync(string code, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstCustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == norm);
        if (cur == null)
            return new(false, $"Không tìm thấy nguồn khách hàng '{code}'.", "ErridnInventory.Mst_CustomerSource_CheckDB_OrganNotFound");
        db.MstCustomerSources.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa nguồn khách hàng '{cur.CustomerSourceCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 10: Mst_ProductGroup
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstProductGroup>> SearchProductGroupsAsync(MstMasterFilter f)
    {
        var query = db.MstProductGroups.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.ProductGrpCode, pat) || EF.Functions.Like(x.ProductGrpName, pat) || (x.ProductGrpDesc != null && EF.Functions.Like(x.ProductGrpDesc, pat)));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.ProductGrpCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.ProductGrpCode, qTrim) || MatchText(x.ProductGrpName, qTrim) || MatchText(x.ProductGrpDesc, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstProductGroup>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<MstProductGroup?> GetProductGroupAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var norm = NormCode(code);
        return await db.MstProductGroups.FirstOrDefaultAsync(x => x.ProductGrpCode == norm);
    }

    public async Task<MstProductGroup> CreateProductGroupAsync(MstProductGroup input, string actor)
    {
        var code = NormCode(!string.IsNullOrWhiteSpace(input.ProductGrpCode) ? input.ProductGrpCode : input.ProductGrpName);
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_ProductGroup_Create_InvalidProductGrpCode", "Mã nhóm hàng hóa không được trống.");
        if (string.IsNullOrWhiteSpace(input.ProductGrpName))
            throw new SkycicBizException("ErridnInventory.Mst_ProductGroup_Create_InvalidProductGrpName", "Tên nhóm hàng hóa không được trống.");
        if (await db.MstProductGroups.AnyAsync(x => x.ProductGrpCode == code))
            throw new SkycicBizException("ErridnInventory.Mst_ProductGroup_CheckDB_ProductGroupExist", $"Nhóm hàng hóa '{code}' đã tồn tại.");

        var parent = string.IsNullOrWhiteSpace(input.ProductGrpCodeParent) ? null : NormCode(input.ProductGrpCodeParent);
        var buCode = string.IsNullOrWhiteSpace(parent) ? code : $"{parent}.{code}";
        var entity = new MstProductGroup
        {
            NetworkId = input.NetworkId,
            ProductGrpCode = code,
            ProductGrpCodeParent = parent,
            ProductGrpBuCode = string.IsNullOrWhiteSpace(input.ProductGrpBuCode) ? buCode : input.ProductGrpBuCode.Trim(),
            ProductGrpBuPattern = string.IsNullOrWhiteSpace(input.ProductGrpBuPattern) ? $"{buCode}%" : input.ProductGrpBuPattern.Trim(),
            ProductGrpName = input.ProductGrpName.Trim(),
            ProductGrpDesc = input.ProductGrpDesc?.Trim(),
            BrandCode = input.BrandCode?.Trim(),
            ProductGrpLevel = input.ProductGrpLevel,
            FlagFg = input.FlagFg,
            FlagActive = input.FlagActive,
            SolutionCode = input.SolutionCode,
            FunctionActionType = input.FunctionActionType,
            CodeGuid = string.IsNullOrWhiteSpace(input.CodeGuid) ? Guid.NewGuid().ToString("D") : input.CodeGuid,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstProductGroups.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstProductGroup> UpdateProductGroupAsync(string code, MstProductGroupUpdateReq req, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstProductGroups.FirstOrDefaultAsync(x => x.ProductGrpCode == norm)
            ?? throw new SkycicBizException("ErridnInventory.Mst_ProductGroup_CheckDB_ProductGroupNotFound", $"Không tìm thấy nhóm hàng hóa '{code}'.");

        if (req.ProductGrpName != null)
        {
            if (string.IsNullOrWhiteSpace(req.ProductGrpName))
                throw new SkycicBizException("ErridnInventory.Mst_ProductGroup_UpdateX_InvalidProductGrpName", "Tên nhóm hàng hóa không được trống.");
            cur.ProductGrpName = req.ProductGrpName.Trim();
        }
        if (req.ProductGrpDesc != null) cur.ProductGrpDesc = req.ProductGrpDesc.Trim();
        if (req.ProductGrpCodeParent != null) cur.ProductGrpCodeParent = string.IsNullOrWhiteSpace(req.ProductGrpCodeParent) ? null : NormCode(req.ProductGrpCodeParent);
        if (req.BrandCode != null) cur.BrandCode = req.BrandCode.Trim();
        if (req.ProductGrpLevel.HasValue) cur.ProductGrpLevel = req.ProductGrpLevel.Value;
        if (req.FlagFg.HasValue) cur.FlagFg = req.FlagFg.Value;
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteProductGroupAsync(string code, string actor)
    {
        var norm = NormCode(code);
        var cur = await db.MstProductGroups.FirstOrDefaultAsync(x => x.ProductGrpCode == norm);
        if (cur == null)
            return new(false, $"Không tìm thấy nhóm hàng hóa '{code}'.", "ErridnInventory.Mst_ProductGroup_CheckDB_ProductGroupNotFound");
        db.MstProductGroups.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa nhóm hàng hóa '{cur.ProductGrpCode}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 11: Mst_UserMapInventory
    // ═══════════════════════════════════════════════════════════

    public async Task<List<SysUser>> GetSysUsersAsync()
        => await db.SysUsers.AsNoTracking().OrderBy(u => u.UserCode).ToListAsync();

    public async Task<List<MstUserMapInventory>> GetUserMapInventoryByInvAsync(string invCode)
    {
        var norm = NormCode(invCode);
        return await db.MstUserMapInventories.AsNoTracking().Where(x => x.InvCode == norm).OrderBy(x => x.UserCode).ToListAsync();
    }

    public async Task<List<MstUserMapInventory>> SaveUserMapInventoryAsync(UserMapInventorySaveReq req, string actor)
    {
        var invNorm = NormCode(req.InvCode);
        if (string.IsNullOrWhiteSpace(invNorm))
            throw new SkycicBizException("ErridnInventory.Mst_UserMapInventory_SaveX", "Mã kho không được trống.");
        var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == invNorm)
            ?? throw new SkycicBizException("ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound", $"Không tìm thấy kho '{invNorm}'.");
        if (!inv.FlagActive)
            throw new SkycicBizException("ErridnInventory.Mst_Inventory_CheckDB_InventoryStatusNotMatched", $"Kho '{invNorm}' đang ngừng sử dụng.");

        var existing = await db.MstUserMapInventories.Where(x => x.InvCode == invNorm).ToListAsync();
        db.MstUserMapInventories.RemoveRange(existing);

        var distinctUsers = (req.UserCodes ?? [])
            .Select(NormCode)
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct()
            .ToList();

        var added = distinctUsers.Select(u => new MstUserMapInventory
        {
            InvCode = invNorm,
            UserCode = u,
            Remark = req.Remark?.Trim(),
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        }).ToList();

        db.MstUserMapInventories.AddRange(added);
        await db.SaveChangesAsync();
        return added;
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 12: Sys_Group + Sys_UserInGroup + Sys_Access
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<SysGroup>> SearchSysGroupsAsync(MstMasterFilter f)
    {
        var query = db.SysGroups.AsQueryable();
        if (f.FlagActive.HasValue) query = query.Where(x => x.FlagActive == f.FlagActive.Value);
        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.GroupCode, pat) || EF.Functions.Like(x.GroupName, pat));
        }
        var list = await query.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
            list = list.Where(x => MatchText(x.GroupCode, qTrim) || MatchText(x.GroupName, qTrim)).ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<SysGroup>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<SysGroup?> GetSysGroupAsync(string groupCode)
    {
        if (string.IsNullOrWhiteSpace(groupCode)) return null;
        var norm = NormCode(groupCode);
        return await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == norm);
    }

    public async Task<SysGroup> CreateSysGroupAsync(SysGroup input, string actor)
    {
        var code = NormCode(input.GroupCode);
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Sys_Group_Create_InvalidGroupCode", "Mã nhóm người dùng không được trống.");
        if (string.IsNullOrWhiteSpace(input.GroupName))
            throw new SkycicBizException("ErridnInventory.Sys_Group_Create_InvalidGroupName", "Tên nhóm người dùng không được trống.");
        if (await db.SysGroups.AnyAsync(x => x.GroupCode == code))
            throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_GroupCodeExist", $"Mã nhóm '{code}' đã tồn tại.");

        var entity = new SysGroup
        {
            GroupCode = code,
            GroupName = input.GroupName.Trim(),
            FlagActive = input.FlagActive,
            Mst = input.Mst?.Trim(),
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.SysGroups.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<SysGroup> UpdateSysGroupAsync(string groupCode, SysGroupUpdateReq req, string actor)
    {
        var norm = NormCode(groupCode);
        var cur = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == norm)
            ?? throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", $"Không tìm thấy nhóm '{groupCode}'.");

        if (req.GroupName != null)
        {
            if (string.IsNullOrWhiteSpace(req.GroupName))
                throw new SkycicBizException("ErridnInventory.Sys_Group_Update_InvalidGroupName", "Tên nhóm người dùng không được trống.");
            cur.GroupName = req.GroupName.Trim();
        }
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        if (req.Mst != null) cur.Mst = req.Mst.Trim();
        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BizOpResult> DeleteSysGroupAsync(string groupCode, string actor)
    {
        var norm = NormCode(groupCode);
        var cur = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == norm);
        if (cur == null)
            return new(false, $"Không tìm thấy nhóm '{groupCode}'.", "ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound");

        var users = await db.SysUserInGroups.Where(u => u.GroupCode == norm).ToListAsync();
        var accs = await db.SysAccesses.Where(a => a.GroupCode == norm).ToListAsync();
        db.SysUserInGroups.RemoveRange(users);
        db.SysAccesses.RemoveRange(accs);
        db.SysGroups.Remove(cur);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa nhóm '{cur.GroupCode}'.");
    }

    public async Task<List<SysUserInGroup>> GetUsersInGroupAsync(string groupCode)
    {
        var norm = NormCode(groupCode);
        return await db.SysUserInGroups.AsNoTracking().Where(x => x.GroupCode == norm).OrderBy(x => x.UserCode).ToListAsync();
    }

    public async Task<List<SysUserInGroup>> SaveUsersInGroupAsync(SysGroupUsersSaveReq req, string actor)
    {
        var norm = NormCode(req.GroupCode);
        if (string.IsNullOrWhiteSpace(norm) || !await db.SysGroups.AnyAsync(g => g.GroupCode == norm))
            throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", $"Không tìm thấy nhóm '{req.GroupCode}'.");

        var existing = await db.SysUserInGroups.Where(x => x.GroupCode == norm).ToListAsync();
        db.SysUserInGroups.RemoveRange(existing);

        var distinctUsers = (req.UserCodes ?? []).Select(NormCode).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();
        var added = distinctUsers.Select(u => new SysUserInGroup
        {
            GroupCode = norm,
            UserCode = u,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        }).ToList();
        db.SysUserInGroups.AddRange(added);
        await db.SaveChangesAsync();
        return added;
    }

    public async Task<List<SysObject>> GetSysObjectsAsync()
        => await db.SysObjects.AsNoTracking().OrderBy(o => o.ObjectCode).ToListAsync();

    public async Task<List<SysAccess>> GetAccessByGroupAsync(string groupCode)
    {
        var norm = NormCode(groupCode);
        return await db.SysAccesses.AsNoTracking().Where(x => x.GroupCode == norm).OrderBy(x => x.ObjectCode).ToListAsync();
    }

    public async Task<List<SysAccess>> SaveAccessByGroupAsync(SysGroupAccessSaveReq req, string actor)
    {
        var norm = NormCode(req.GroupCode);
        if (string.IsNullOrWhiteSpace(norm) || !await db.SysGroups.AnyAsync(g => g.GroupCode == norm))
            throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", $"Không tìm thấy nhóm '{req.GroupCode}'.");

        var distinctObjs = (req.ObjectCodes ?? []).Select(NormCode).Where(o => !string.IsNullOrWhiteSpace(o)).Distinct().ToList();
        if (distinctObjs.Count > 0)
        {
            var sysObjs = await db.SysObjects
                .Where(o => distinctObjs.Contains(o.ObjectCode))
                .ToDictionaryAsync(o => NormCode(o.ObjectCode));
            foreach (var objCode in distinctObjs)
            {
                if (!sysObjs.TryGetValue(objCode, out var sysObj))
                    throw new SkycicBizException("ErridnInventory.Sys_Object_CheckDB_ObjectCodeNotFound", $"Không tìm thấy đối tượng '{objCode}'.");
                if (!sysObj.FlagActive)
                    throw new SkycicBizException("ErridnInventory.Sys_Object_CheckDB_FlagActiveNotMatched", $"Đối tượng '{objCode}' đang ngừng sử dụng.");
            }
        }

        var existing = await db.SysAccesses.Where(x => x.GroupCode == norm).ToListAsync();
        db.SysAccesses.RemoveRange(existing);

        var added = distinctObjs.Select(o => new SysAccess
        {
            GroupCode = norm,
            ObjectCode = o,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        }).ToList();
        db.SysAccesses.AddRange(added);
        await db.SaveChangesAsync();
        return added;
    }
}
