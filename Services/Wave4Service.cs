using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ── DTO & Filter Models cho Wave 4 (6 màn hình 1:1 Skycic) ──

public sealed class AuditSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvAudNo { get; set; }
    public int? WarehouseId { get; set; }
    public InvFormStatus? Status { get; set; }
    public string? UserCodeCreate { get; set; }
    public DateTime? CreateDTimeFrom { get; set; }
    public DateTime? CreateDTimeTo { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class AuditActionLineInput
{
    public int LineId { get; set; }
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? InvCodeActual { get; set; }
    public decimal QtyActual { get; set; }
    public bool FlagAudit { get; set; } = true;
    public string? Remark { get; set; }
    public bool IsScanAdd { get; set; }
}

public sealed class CostPriceHistFilter
{
    public string? Q { get; set; }
    public string? ProductCode { get; set; }
    public int? WarehouseId { get; set; }
    public string? InvCode { get; set; }
    public DateTime? EffectDTimeFrom { get; set; }
    public DateTime? EffectDTimeTo { get; set; }
    public bool FlagIsCurrent { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed record CostPriceHistRow(
    int Id,
    int WarehouseId,
    string InvCode,
    string WarehouseName,
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    DateTime EffectDTimeUTC,
    decimal UpInv,
    string? Remark,
    string? CreatedBy,
    DateTime? LogLuAt,
    string? LogLuBy);

public sealed class CostPriceHistInput
{
    public int WarehouseId { get; set; }
    public string? InvCode { get; set; }
    public int ProductId { get; set; }
    public string? ProductCode { get; set; }
    public DateTime? EffectDTimeUTC { get; set; }
    public decimal UpInv { get; set; }
    public string? Remark { get; set; }
}

public sealed class CostPriceHistUpdateInput
{
    public int Id { get; set; }
    public decimal UpInv { get; set; }
    public string? Remark { get; set; }
}

public sealed class CostPriceCalcFilter
{
    public DateTime? EffectDTimeFrom { get; set; }
    public DateTime? EffectDTimeTo { get; set; }
    public int? WarehouseId { get; set; }
    public string? InvCode { get; set; }
    public string? ProductCode { get; set; }
}

public sealed record CostPriceCalcRow(
    int WarehouseId,
    string InvCode,
    string WarehouseName,
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    decimal ValConvert,
    decimal TotalQtyDK,
    decimal UpInvDK,
    decimal TotalValDK,
    decimal TotalQtyTK,
    decimal TotalValTK,
    decimal UpInvCalc,
    decimal UpInv,
    DateTime EffectDTimeFrom,
    DateTime EffectDTimeTo);

public sealed class CostPriceCalcSaveItem
{
    public int WarehouseId { get; set; }
    public string? InvCode { get; set; }
    public int ProductId { get; set; }
    public decimal UpInv { get; set; }
    public string? Remark { get; set; }
}

public sealed class MoveOrdSearchFilter
{
    public string? Q { get; set; }
    public string? IfMoNo { get; set; }
    public int? FromWarehouseId { get; set; }
    public int? ToWarehouseId { get; set; }
    public InvFormStatus? Status { get; set; }
    public bool? FlagMoved { get; set; }
    public DateTime? CreateDTimeFrom { get; set; }
    public DateTime? CreateDTimeTo { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class ReturnSupSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvReturnSupNo { get; set; }
    public int? WarehouseId { get; set; }
    public string? CustomerCode { get; set; }
    public string? InvInNo { get; set; }
    public InvFormStatus? Status { get; set; }
    public DateTime? CreateDTimeFrom { get; set; }
    public DateTime? CreateDTimeTo { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Nghiệp vụ Wave 4 port 1:1 từ VinaWMS (Dev/V10):
/// 1. InvFInvAudit/Audit.cshtml (BindDataInvF_InvAudit — Danh sách/Lọc/Phân trang Kiểm kê)
/// 2. InvFInvAudit/Action.cshtml (Action — Thực hiện kiểm kê, FlagAudit 'Đã kiểm')
/// 3. Inv_CostPriceHist/BindDataInv_CostPriceHist.cshtml (Bảng giá vốn & cập nhật UpdMulti/AddMulti)
/// 4. Inv_CostPriceHist/BindDataInv_CostPriceHist_Calc.cshtml (Tính giá vốn BQGQ kỳ)
/// 5. InvF_MoveOrd/BindDataInvF_MoveOrd.cshtml (Lệnh điều chuyển kho + Approve/Cancel/Delete)
/// 6. InvFInventoryReturnSup/BindDataInvFInventoryReturnSup.cshtml (Danh sách/Lọc/Phân trang/Xóa Trả NCC)
/// </summary>
public interface IWave4Service
{
    // ── Màn 1 & 2: InvFInvAudit/Audit & Action ──
    Task<PagedResult<InvAudit>> SearchAuditsPagedAsync(AuditSearchFilter filter);
    Task<BizOpResult> ExecuteAuditActionAsync(int auditId, List<AuditActionLineInput> lines, string actor);
    Task<InvAuditLine> AddOrUpdateAuditLineAsync(int auditId, AuditActionLineInput input, string actor);
    Task<BizOpResult> DeleteAuditLineAsync(int auditId, int lineId, string actor);

    // ── Màn 3 & 4: Inv_CostPriceHist & Calc ──
    Task<PagedResult<CostPriceHistRow>> SearchCostPriceHistAsync(CostPriceHistFilter filter);
    Task<List<InvCostPriceHist>> AddMultiCostPriceHistAsync(List<CostPriceHistInput> items, string actor);
    Task<List<InvCostPriceHist>> UpdMultiCostPriceHistAsync(List<CostPriceHistUpdateInput> items, string actor);
    Task<List<CostPriceCalcRow>> CalcCostPriceHistAsync(CostPriceCalcFilter filter);
    Task<List<InvCostPriceHist>> SaveCalcCostPriceHistAsync(DateTime effectDTimeUtc, List<CostPriceCalcSaveItem> items, string actor);

    // ── Màn 5: InvF_MoveOrd ──
    Task<PagedResult<InvMoveOrd>> SearchMoveOrdsPagedAsync(MoveOrdSearchFilter filter);
    Task<InvMoveOrd?> GetMoveOrdAsync(int id);
    Task<InvMoveOrd> SaveMoveOrdAsync(InvMoveOrd input, List<InvMoveOrdLine>? lines, List<InvMoveOrdLot>? lots, List<InvMoveOrdSerial>? serials, string actor, bool isPartialUpdate = false);
    Task<BizOpResult> ApproveMoveOrdAsync(int id, string actor);
    Task<BizOpResult> CancelMoveOrdAsync(int id, string actor);
    Task<BizOpResult> DeleteMoveOrdAsync(int id, string actor);

    // ── Màn 6: InvFInventoryReturnSup (Paged Search & Delete) ──
    Task<PagedResult<InvReturnSup>> SearchReturnSupsPagedAsync(ReturnSupSearchFilter filter);
    Task<BizOpResult> DeleteReturnSupAsync(int id, string actor);
}

public class Wave4Service(AppDbContext db, IWmsService wms) : IWave4Service
{
    // ═══════════════════════════════════════════════════════════
    // MÀN 1: InvFInvAudit/Audit (BindDataInvF_InvAudit)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<InvAudit>> SearchAuditsPagedAsync(AuditSearchFilter f)
    {
        var query = db.InvAudits
            .Include(a => a.Warehouse)
            .Include(a => a.Lines)
            .Include(a => a.Lots)
            .Include(a => a.Serials)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IfInvAudNo))
        {
            var codeUpper = f.IfInvAudNo.Trim().ToUpper();
            query = query.Where(a => a.Code.ToUpper() == codeUpper);
        }
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            query = query.Where(a => a.WarehouseId == f.WarehouseId.Value);
        if (f.Status.HasValue)
            query = query.Where(a => a.Status == f.Status.Value);
        if (!string.IsNullOrWhiteSpace(f.UserCodeCreate))
        {
            var uc = f.UserCodeCreate.Trim().ToUpper();
            query = query.Where(a => (a.UserCodeCreate != null && a.UserCodeCreate.ToUpper() == uc) || a.CreatedBy.ToUpper() == uc);
        }
        if (f.CreateDTimeFrom.HasValue)
            query = query.Where(a => a.CreatedAt >= f.CreateDTimeFrom.Value.Date);
        if (f.CreateDTimeTo.HasValue)
            query = query.Where(a => a.CreatedAt <= f.CreateDTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (f.ApprDTimeFrom.HasValue)
            query = query.Where(a => a.ApprovedAt != null && a.ApprovedAt >= f.ApprDTimeFrom.Value.Date);
        if (f.ApprDTimeTo.HasValue)
            query = query.Where(a => a.ApprovedAt != null && a.ApprovedAt <= f.ApprDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(a => EF.Functions.Like(a.Code, pat)
                || (a.Remark != null && EF.Functions.Like(a.Remark, pat))
                || a.CreatedBy != null && EF.Functions.Like(a.CreatedBy, pat));
        }

        var list = await query.AsNoTracking().OrderByDescending(a => a.CreatedAt).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
        {
            list = list.Where(a =>
                a.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (a.Remark?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || a.CreatedBy.Contains(qTrim, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<InvAudit>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 2: InvFInvAudit/Action — Thực hiện kiểm kê & FlagAudit
    // ═══════════════════════════════════════════════════════════

    public async Task<BizOpResult> ExecuteAuditActionAsync(int auditId, List<AuditActionLineInput> lines, string actor)
    {
        var audit = await db.InvAudits
            .Include(a => a.Warehouse)
            .Include(a => a.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null)
            return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status == InvFormStatus.Finish || audit.Status == InvFormStatus.Cancel)
            return new(false, $"Phiếu kiểm kê {audit.Code} đang ở trạng thái {audit.Status.ToString().ToUpperInvariant()}, không thể thực hiện kiểm kê.",
                "ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus");
        if (lines == null || lines.Count == 0)
            return new(false, "Chưa có dòng hàng nào được chọn để xác nhận kiểm kê.",
                "ErridnInventory.InvF_InvAuditDtl_FlagAuditX_InvF_InvAuditDtlTblNotFound");

        var now = DateTime.Now;
        var prods = await db.Products.ToDictionaryAsync(p => p.Id);
        int updated = 0;

        foreach (var item in lines)
        {
            if (item.QtyActual < 0)
                return new(false, "Số lượng kiểm kê thực tế không được âm.", "ErridnInventory.InvF_InvAuditDtl_FlagAuditX_InvF_InvAuditDtlTblInvalid");

            InvAuditLine? line = item.LineId > 0
                ? audit.Lines.FirstOrDefault(l => l.Id == item.LineId)
                : audit.Lines.FirstOrDefault(l => l.ProductId == item.ProductId
                    && string.Equals(l.InvCodeActual ?? l.InvCodeInit ?? "", item.InvCodeActual ?? l.InvCodeInit ?? "", StringComparison.OrdinalIgnoreCase));

            if (line == null)
            {
                if (item.ProductId <= 0 || !prods.TryGetValue(item.ProductId, out var p))
                    return new(false, $"Không tìm thấy hàng hóa Id={item.ProductId}.", "ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound");

                var invAct = string.IsNullOrWhiteSpace(item.InvCodeActual) ? audit.Warehouse?.Code : item.InvCodeActual.Trim();
                if (string.IsNullOrWhiteSpace(invAct))
                    return new(false, "Chưa xác định vị trí kho kiểm kê thực tế.", "ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_InvCodeActualNotFound");

                line = new InvAuditLine
                {
                    AuditId = audit.Id,
                    ProductId = p.Id,
                    InvCodeInit = invAct,
                    InvCodeActual = invAct,
                    QtyInit = 0m,
                    QtyActual = item.QtyActual,
                    UpAudit = p.CostPrice,
                    ValAudit = Math.Round(item.QtyActual * p.CostPrice, 2),
                    UnitCode = p.Uom,
                    FlagExist = false,
                    FlagAudit = item.FlagAudit,
                    InventoryAction = "IN",
                    StatusDtl = audit.Status == InvFormStatus.Approve ? "APPROVE" : "PENDING",
                    Remark = item.Remark?.Trim(),
                    LogLuAt = now,
                    LogLuBy = actor
                };
                audit.Lines.Add(line);
            }
            else
            {
                var invAct = string.IsNullOrWhiteSpace(item.InvCodeActual)
                    ? (line.InvCodeActual ?? line.InvCodeInit ?? audit.Warehouse?.Code ?? "")
                    : item.InvCodeActual.Trim();
                if (string.IsNullOrWhiteSpace(invAct))
                    return new(false, "Vị trí kho thực tế không được trống.", "ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_InvCodeActualNotFound");

                line.InvCodeActual = invAct;
                line.QtyActual = item.QtyActual;
                var up = line.UpAudit > 0 ? line.UpAudit : (line.Product?.CostPrice ?? 0m);
                line.ValAudit = Math.Round(item.QtyActual * up, 2);
                line.FlagAudit = item.FlagAudit;
                line.InventoryAction = ComputeLineAction(line.FlagExist, line.QtyInit, line.QtyActual, line.InvCodeInit, line.InvCodeActual);
                if (item.Remark != null) line.Remark = item.Remark.Trim();
                line.LogLuAt = now;
                line.LogLuBy = actor;
            }
            updated++;
        }

        audit.UpdatedAt = now; audit.UpdatedBy = actor; audit.LogLuAt = now; audit.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã xác nhận kiểm kê thực tế ({updated} dòng) trên phiếu {audit.Code}.");
    }

    public async Task<InvAuditLine> AddOrUpdateAuditLineAsync(int auditId, AuditActionLineInput input, string actor)
    {
        var audit = await db.InvAudits.Include(a => a.Warehouse).Include(a => a.Lines)
            .FirstOrDefaultAsync(a => a.Id == auditId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", "Không tìm thấy phiếu kiểm kê.");
        if (audit.Status == InvFormStatus.Finish || audit.Status == InvFormStatus.Cancel)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus", "Phiếu kiểm kê đã hoàn tất hoặc hủy.");
        if (input.QtyActual < 0)
            throw new SkycicBizException("ErridnInventory.InvF_InvAuditDtl_FlagAuditX_InvF_InvAuditDtlTblInvalid", "Số lượng kiểm kê thực tế không được âm.");

        Product? prod = null;
        if (input.ProductId > 0) prod = await db.Products.FirstOrDefaultAsync(p => p.Id == input.ProductId);
        else if (!string.IsNullOrWhiteSpace(input.ProductCode))
        {
            var pc = input.ProductCode.Trim().ToUpper();
            prod = await db.Products.FirstOrDefaultAsync(p => p.Code.ToUpper() == pc || (p.ProductCodeUser != null && p.ProductCodeUser.ToUpper() == pc));
        }
        if (prod == null)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", "Không tìm thấy hàng hóa.");

        var now = DateTime.Now;
        var invAct = string.IsNullOrWhiteSpace(input.InvCodeActual) ? (audit.Warehouse?.Code ?? "") : input.InvCodeActual.Trim();
        var line = audit.Lines.FirstOrDefault(l => l.ProductId == prod.Id);
        if (line == null)
        {
            line = new InvAuditLine
            {
                AuditId = audit.Id,
                ProductId = prod.Id,
                InvCodeInit = invAct,
                InvCodeActual = invAct,
                QtyInit = 0m,
                QtyActual = input.QtyActual,
                UpAudit = prod.CostPrice,
                ValAudit = Math.Round(input.QtyActual * prod.CostPrice, 2),
                UnitCode = prod.Uom,
                FlagExist = false,
                FlagAudit = input.FlagAudit,
                InventoryAction = "IN",
                StatusDtl = audit.Status == InvFormStatus.Approve ? "APPROVE" : "PENDING",
                Remark = input.Remark?.Trim(),
                LogLuAt = now,
                LogLuBy = actor
            };
            audit.Lines.Add(line);
        }
        else
        {
            line.QtyActual = input.IsScanAdd ? line.QtyActual + input.QtyActual : input.QtyActual;
            line.InvCodeActual = invAct;
            var up = line.UpAudit > 0 ? line.UpAudit : prod.CostPrice;
            line.ValAudit = Math.Round(line.QtyActual * up, 2);
            line.FlagAudit = input.FlagAudit;
            line.InventoryAction = ComputeLineAction(line.FlagExist, line.QtyInit, line.QtyActual, line.InvCodeInit, line.InvCodeActual);
            if (!string.IsNullOrWhiteSpace(input.Remark)) line.Remark = input.Remark.Trim();
            line.LogLuAt = now;
            line.LogLuBy = actor;
        }

        audit.UpdatedAt = now; audit.UpdatedBy = actor; audit.LogLuAt = now; audit.LogLuBy = actor;
        await db.SaveChangesAsync();
        return await db.InvAuditLines.Include(l => l.Product).FirstAsync(l => l.Id == line.Id);
    }

    public async Task<BizOpResult> DeleteAuditLineAsync(int auditId, int lineId, string actor)
    {
        var audit = await db.InvAudits.Include(a => a.Lines).FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null)
            return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (audit.Status == InvFormStatus.Finish || audit.Status == InvFormStatus.Cancel)
            return new(false, "Phiếu kiểm kê đã hoàn tất hoặc hủy.", "ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus");
        var line = audit.Lines.FirstOrDefault(l => l.Id == lineId);
        if (line == null)
            return new(false, "Không tìm thấy dòng hàng kiểm kê.", "ErridnInventory.InvF_InvAuditDtl_FlagAuditX_InvF_InvAuditDtlTblNotFound");

        if (line.FlagExist)
        {
            line.QtyActual = 0m;
            line.ValAudit = 0m;
            line.FlagAudit = false;
            line.InventoryAction = "OUT";
            line.LogLuAt = DateTime.Now; line.LogLuBy = actor;
        }
        else
        {
            db.InvAuditLines.Remove(line);
            audit.Lines.Remove(line);
        }
        await db.SaveChangesAsync();
        return new(true, "Đã xóa/reset dòng hàng kiểm kê.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 3 & 4: Inv_CostPriceHist & Calc (Form.cs:198508-202650)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<CostPriceHistRow>> SearchCostPriceHistAsync(CostPriceHistFilter f)
    {
        var query = db.InvCostPriceHists
            .Include(x => x.Product)
            .Include(x => x.Warehouse)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.ProductCode))
        {
            var pc = f.ProductCode.Trim().ToUpper();
            query = query.Where(x => (x.Product != null && x.Product.Code.ToUpper() == pc)
                || (x.Product != null && x.Product.ProductCodeUser != null && x.Product.ProductCodeUser.ToUpper() == pc)
                || (x.ProductCodeUser != null && x.ProductCodeUser.ToUpper() == pc)
                || x.ProductCode.ToUpper() == pc);
        }
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            query = query.Where(x => x.WarehouseId == f.WarehouseId.Value);
        if (!string.IsNullOrWhiteSpace(f.InvCode))
        {
            var ic = f.InvCode.Trim().ToUpper();
            query = query.Where(x => x.InvCode.ToUpper() == ic);
        }
        if (f.EffectDTimeFrom.HasValue)
            query = query.Where(x => x.EffectDTimeUTC >= f.EffectDTimeFrom.Value.Date);
        if (f.EffectDTimeTo.HasValue)
            query = query.Where(x => x.EffectDTimeUTC <= f.EffectDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => (x.Product != null && EF.Functions.Like(x.Product.Code, pat))
                || (x.Product != null && EF.Functions.Like(x.Product.Name, pat))
                || EF.Functions.Like(x.InvCode, pat)
                || (x.Remark != null && EF.Functions.Like(x.Remark, pat)));
        }

        var list = await query
            .AsNoTracking()
            .OrderByDescending(x => x.EffectDTimeUTC)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
        {
            list = list.Where(x =>
                (x.Product?.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (x.Product?.Name.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || x.InvCode.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (x.Remark?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        // Form.cs:200560-200644 — FlagIsCurrent = true: lấy giá vốn hiệu lực gần nhất theo (ProductId, InvCode)
        if (f.FlagIsCurrent)
        {
            list = list
                .GroupBy(x => new { Key = x.ProductId.HasValue ? $"ID:{x.ProductId}" : $"CD:{x.ProductCode.ToUpperInvariant()}", InvCode = x.InvCode.ToUpperInvariant() })
                .Select(g => g.OrderByDescending(x => x.EffectDTimeUTC).ThenByDescending(x => x.Id).First())
                .ToList();
        }

        var rows = list
            .OrderBy(x => x.Product?.Code ?? x.ProductCode)
            .ThenBy(x => x.InvCode)
            .ThenByDescending(x => x.EffectDTimeUTC)
            .Select(x => new CostPriceHistRow(
                x.Id, x.WarehouseId ?? 0, x.InvCode, x.Warehouse?.Name ?? x.InvCode,
                x.ProductId ?? 0, x.Product?.Code ?? x.ProductCode,
                string.IsNullOrEmpty(x.ProductCodeUser) ? (x.Product?.ProductCodeUser ?? x.Product?.Code ?? x.ProductCode) : x.ProductCodeUser,
                x.Product?.Name ?? x.ProductName ?? "", x.Product?.Uom ?? x.UnitCode ?? "", x.EffectDTimeUTC, x.UpInv, x.Remark, x.CreatedBy ?? "", x.LogLuAt, x.LogLuBy))
            .ToList();

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<CostPriceHistRow>(rows.Skip((page - 1) * pageSize).Take(pageSize).ToList(), rows.Count, page, pageSize);
    }

    public async Task<List<InvCostPriceHist>> AddMultiCostPriceHistAsync(List<CostPriceHistInput> items, string actor)
    {
        if (items == null || items.Count == 0)
            throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblNotFound",
                "Chưa có dữ liệu giá vốn cần thêm.");

        var prods = await db.Products.AsNoTracking().ToListAsync();
        var whs = await db.Warehouses.AsNoTracking().ToListAsync();
        var now = DateTime.Now;
        var added = new List<InvCostPriceHist>();

        foreach (var raw in items)
        {
            Product? prod = raw.ProductId > 0
                ? prods.FirstOrDefault(p => p.Id == raw.ProductId)
                : (!string.IsNullOrWhiteSpace(raw.ProductCode)
                    ? prods.FirstOrDefault(p => string.Equals(p.Code, raw.ProductCode.Trim(), StringComparison.OrdinalIgnoreCase)
                        || string.Equals(p.ProductCodeUser, raw.ProductCode.Trim(), StringComparison.OrdinalIgnoreCase))
                    : null);
            if (prod == null)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound",
                    $"Không tìm thấy hàng hóa '{raw.ProductCode ?? raw.ProductId.ToString()}'.");
            if (!prod.FlagActive)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_ProductCodeUserInvalid",
                    $"Hàng hóa {prod.Code} đã ngừng hoạt động.");

            Warehouse? wh = raw.WarehouseId > 0
                ? whs.FirstOrDefault(w => w.Id == raw.WarehouseId)
                : (!string.IsNullOrWhiteSpace(raw.InvCode)
                    ? whs.FirstOrDefault(w => string.Equals(w.Code, raw.InvCode.Trim(), StringComparison.OrdinalIgnoreCase))
                    : null);
            if (wh == null)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid",
                    $"Kho '{raw.InvCode ?? raw.WarehouseId.ToString()}' không hợp lệ.");
            if (raw.UpInv < 0)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid",
                    "Giá vốn (UPInv) không được âm.");

            var eff = (raw.EffectDTimeUTC ?? DateTime.Today).Date;
            var invCode = string.IsNullOrWhiteSpace(raw.InvCode) ? wh.Code : raw.InvCode.Trim();
            var dup = await db.InvCostPriceHists.FirstOrDefaultAsync(x =>
                x.ProductId == prod.Id && x.InvCode.ToUpper() == invCode.ToUpper() && x.EffectDTimeUTC == eff);
            if (dup != null)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid",
                    $"Giá vốn của {prod.Code} tại kho {invCode} ngày {eff:yyyy-MM-dd} đã tồn tại.");

            var entity = new InvCostPriceHist
            {
                WarehouseId = wh.Id,
                InvCode = invCode,
                ProductId = prod.Id,
                ProductCode = prod.Code,
                ProductCodeUser = prod.ProductCodeUser ?? prod.Code,
                EffectDTimeUTC = eff,
                UpInv = Math.Round(raw.UpInv, 2),
                Remark = raw.Remark?.Trim(),
                CreatedAt = now,
                CreatedBy = actor,
                UpdatedAt = now,
                UpdatedBy = actor,
                LogLuAt = now,
                LogLuBy = actor
            };
            db.InvCostPriceHists.Add(entity);
            added.Add(entity);
        }

        await db.SaveChangesAsync();
        return added;
    }

    public async Task<List<InvCostPriceHist>> UpdMultiCostPriceHistAsync(List<CostPriceHistUpdateInput> items, string actor)
    {
        if (items == null || items.Count == 0)
            throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound",
                "Chưa chọn bản ghi giá vốn để cập nhật.");

        var now = DateTime.Now;
        var updated = new List<InvCostPriceHist>();
        foreach (var item in items)
        {
            if (item.UpInv < 0)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid",
                    "Giá vốn (UPInv) không được âm.");
            var row = await db.InvCostPriceHists.Include(x => x.Product).Include(x => x.Warehouse)
                .FirstOrDefaultAsync(x => x.Id == item.Id)
                ?? throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid",
                    $"Không tìm thấy dòng lịch sử giá vốn Id={item.Id}.");
            row.UpInv = Math.Round(item.UpInv, 2);
            if (item.Remark != null) row.Remark = item.Remark.Trim();
            row.UpdatedAt = now; row.UpdatedBy = actor;
            row.UpdDTimeUTC = now; row.UpdBy = actor;
            row.LogLuAt = now;
            row.LogLuBy = actor;
            updated.Add(row);
        }

        await db.SaveChangesAsync();
        return updated;
    }

    // Công thức bình quân gia quyền kỳ 1:1 Form.cs:202499-202647 (Inv_CostPriceHist_Calc)
    public async Task<List<CostPriceCalcRow>> CalcCostPriceHistAsync(CostPriceCalcFilter f)
    {
        var fromDate = (f.EffectDTimeFrom ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1)).Date;
        var toDate = (f.EffectDTimeTo ?? DateTime.Today).Date;
        if (toDate < fromDate)
            throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound",
                "Ngày kết thúc (EffectDTimeTo) phải lớn hơn hoặc bằng ngày bắt đầu (EffectDTimeFrom).");
        var toEnd = toDate.AddDays(1).AddTicks(-1);

        var whQuery = db.Warehouses.AsQueryable();
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            whQuery = whQuery.Where(w => w.Id == f.WarehouseId.Value);
        else if (!string.IsNullOrWhiteSpace(f.InvCode))
        {
            var ic = f.InvCode.Trim().ToUpper();
            whQuery = whQuery.Where(w => w.Code.ToUpper() == ic);
        }
        var warehouses = await whQuery.AsNoTracking().OrderBy(w => w.Code).ToListAsync();

        var prodQuery = db.Products.AsNoTracking().Where(p => p.FlagActive).AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.ProductCode))
        {
            var pc = f.ProductCode.Trim().ToUpper();
            prodQuery = prodQuery.Where(p => p.Code.ToUpper() == pc || (p.ProductCodeUser != null && p.ProductCodeUser.ToUpper() == pc));
        }
        var products = await prodQuery.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        if (warehouses.Count == 0 || products.Count == 0) return [];

        var postedDocs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted && d.Date <= toEnd)
            .ToListAsync();

        var histList = await db.InvCostPriceHists
            .AsNoTracking()
            .Where(h => h.EffectDTimeUTC <= fromDate)
            .OrderByDescending(h => h.EffectDTimeUTC)
            .ThenByDescending(h => h.Id)
            .ToListAsync();

        var result = new List<CostPriceCalcRow>();
        var explicitProductFilter = !string.IsNullOrWhiteSpace(f.ProductCode);

        foreach (var wh in warehouses)
        {
            foreach (var p in products)
            {
                var valConvert = p.ValConvert <= 0m ? 1m : p.ValConvert;

                // Tồn đầu kỳ (trước fromDate)
                decimal qtyInBefore = 0m, qtyOutBefore = 0m;
                decimal totalQtyTk = 0m, totalValTk = 0m;

                foreach (var d in postedDocs)
                {
                    var isBefore = d.Date < fromDate;
                    var isInPeriod = d.Date >= fromDate && d.Date <= toEnd;
                    foreach (var l in d.Lines.Where(x => x.ProductId == p.Id))
                    {
                        var qtyBase = l.Quantity * valConvert;
                        if (isBefore)
                        {
                            if ((d.Type == DocType.In || d.Type == DocType.Transfer) && d.ToWarehouseId == wh.Id)
                                qtyInBefore += qtyBase;
                            if ((d.Type == DocType.Out || d.Type == DocType.Transfer) && d.FromWarehouseId == wh.Id)
                                qtyOutBefore += qtyBase;
                        }
                        else if (isInPeriod && d.Type == DocType.In && d.ToWarehouseId == wh.Id)
                        {
                            totalQtyTk += qtyBase;
                            var upBase = Math.Round(l.UnitPrice / valConvert, 2);
                            totalValTk += qtyBase * upBase;
                        }
                    }
                }

                totalValTk = Math.Round(totalValTk, 2);
                var totalQtyDk = qtyInBefore - qtyOutBefore;

                // UPInvDK: giá vốn hiệu lực gần nhất <= fromDate tại kho này
                var priorHist = histList.FirstOrDefault(h =>
                    (h.ProductId == p.Id || (h.ProductId == null && string.Equals(h.ProductCode, p.Code, StringComparison.OrdinalIgnoreCase)))
                    && string.Equals(h.InvCode, wh.Code, StringComparison.OrdinalIgnoreCase));
                var upInvDk = priorHist?.UpInv ?? 0m;
                var totalValDk = Math.Round(totalQtyDk * Math.Round(upInvDk / valConvert, 2), 2);

                if (!explicitProductFilter && totalQtyDk == 0m && totalQtyTk == 0m && upInvDk == 0m)
                    continue;

                var denom = totalQtyDk + totalQtyTk;
                var upInvCalc = denom <= 0m ? 0m : Math.Round((totalValDk + totalValTk) / denom, 2);
                var upInv = Math.Round(upInvCalc * valConvert, 2);

                result.Add(new CostPriceCalcRow(
                    wh.Id, wh.Code, wh.Name,
                    p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.Name, p.Uom, valConvert,
                    totalQtyDk, upInvDk, totalValDk, totalQtyTk, totalValTk, upInvCalc, upInv,
                    fromDate, toDate));
            }
        }

        return result;
    }

    public async Task<List<InvCostPriceHist>> SaveCalcCostPriceHistAsync(DateTime effectDTimeUtc, List<CostPriceCalcSaveItem> items, string actor)
    {
        if (items == null || items.Count == 0)
            throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound",
                "Không có dữ liệu tính giá vốn để lưu.");

        var eff = effectDTimeUtc == default ? DateTime.Today : effectDTimeUtc.Date;
        var now = DateTime.Now;
        var prods = await db.Products.ToDictionaryAsync(p => p.Id);
        var whs = await db.Warehouses.ToDictionaryAsync(w => w.Id);
        var saved = new List<InvCostPriceHist>();

        foreach (var item in items)
        {
            if (!prods.TryGetValue(item.ProductId, out var prod) || !whs.TryGetValue(item.WarehouseId, out var wh))
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid",
                    "Hàng hóa hoặc Kho không hợp lệ.");
            if (item.UpInv < 0)
                throw new SkycicBizException("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid",
                    $"Giá vốn tính ra của {prod.Code} không hợp lệ (< 0).");

            var invCode = string.IsNullOrWhiteSpace(item.InvCode) ? wh.Code : item.InvCode.Trim();
            var existing = await db.InvCostPriceHists.FirstOrDefaultAsync(x =>
                x.ProductId == prod.Id && x.InvCode.ToUpper() == invCode.ToUpper() && x.EffectDTimeUTC == eff);
            if (existing == null)
            {
                existing = new InvCostPriceHist
                {
                    WarehouseId = wh.Id,
                    InvCode = invCode,
                    ProductId = prod.Id,
                    ProductCode = prod.Code,
                    ProductCodeUser = prod.ProductCodeUser ?? prod.Code,
                    EffectDTimeUTC = eff,
                    CreatedAt = now,
                    CreatedBy = actor
                };
                db.InvCostPriceHists.Add(existing);
            }
            existing.UpInv = Math.Round(item.UpInv, 2);
            existing.Remark = string.IsNullOrWhiteSpace(item.Remark) ? $"Tính giá vốn BQGQ ngày {eff:dd/MM/yyyy}" : item.Remark.Trim();
            existing.UpdatedAt = now; existing.UpdatedBy = actor;
            existing.LogLuAt = now;
            existing.LogLuBy = actor;
            saved.Add(existing);
        }

        // Áp dụng thật giá vốn BQGQ vào Product.CostPrice (bình quân gia quyền theo tồn từng kho)
        var balances = await wms.BalancesAsync(null);
        foreach (var grp in items.GroupBy(i => i.ProductId))
        {
            if (!prods.TryGetValue(grp.Key, out var prod)) continue;
            // Không ghi đè bằng giá vốn có hiệu lực cũ hơn bản ghi mới nhất đã tồn tại
            var latestEff = await db.InvCostPriceHists.Where(x => x.ProductId == prod.Id).MaxAsync(x => (DateTime?)x.EffectDTimeUTC);
            if (latestEff != null && latestEff.Value > eff) continue;

            decimal sumQty = 0m, sumVal = 0m;
            foreach (var it in grp)
            {
                var q = balances.Where(b => b.WarehouseId == it.WarehouseId && b.ProductId == it.ProductId).Sum(b => (decimal)b.Qty);
                if (q <= 0m) continue;
                sumQty += q; sumVal += q * Math.Round(it.UpInv, 2);
            }
            var wac = sumQty > 0m ? Math.Round(sumVal / sumQty, 2) : Math.Round(grp.Average(i => i.UpInv), 2);
            if (wac > 0m) prod.CostPrice = wac;
        }

        await db.SaveChangesAsync();
        return saved;
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 5: InvF_MoveOrd — Lệnh điều chuyển kho (Form.cs:190101-196100)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<InvMoveOrd>> SearchMoveOrdsPagedAsync(MoveOrdSearchFilter f)
    {
        var query = db.InvMoveOrds
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.Lines).ThenInclude(l => l.Product)
            .Include(m => m.Lots)
            .Include(m => m.Serials)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IfMoNo))
        {
            var codeUpper = f.IfMoNo.Trim().ToUpper();
            query = query.Where(m => m.Code.ToUpper() == codeUpper);
        }
        if (f.FromWarehouseId.HasValue && f.FromWarehouseId.Value > 0)
            query = query.Where(m => m.FromWarehouseId == f.FromWarehouseId.Value);
        if (f.ToWarehouseId.HasValue && f.ToWarehouseId.Value > 0)
            query = query.Where(m => m.ToWarehouseId == f.ToWarehouseId.Value);
        if (f.Status.HasValue)
            query = query.Where(m => m.Status == f.Status.Value);
        if (f.FlagMoved.HasValue)
            query = query.Where(m => f.FlagMoved.Value ? m.Status == InvFormStatus.Approve : m.Status != InvFormStatus.Approve);
        if (f.CreateDTimeFrom.HasValue)
            query = query.Where(m => m.CreatedAt >= f.CreateDTimeFrom.Value.Date);
        if (f.CreateDTimeTo.HasValue)
            query = query.Where(m => m.CreatedAt <= f.CreateDTimeTo.Value.Date.AddDays(1).AddTicks(-1));
        if (f.ApprDTimeFrom.HasValue)
            query = query.Where(m => m.ApprovedAt != null && m.ApprovedAt >= f.ApprDTimeFrom.Value.Date);
        if (f.ApprDTimeTo.HasValue)
            query = query.Where(m => m.ApprovedAt != null && m.ApprovedAt <= f.ApprDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(m => EF.Functions.Like(m.Code, pat)
                || (m.Remark != null && EF.Functions.Like(m.Remark, pat))
                || (m.FromWarehouse != null && EF.Functions.Like(m.FromWarehouse.Code, pat))
                || (m.ToWarehouse != null && EF.Functions.Like(m.ToWarehouse.Code, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(m => m.CreatedAt).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
        {
            list = list.Where(m =>
                m.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (m.Remark?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.FromWarehouse?.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.ToWarehouse?.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<InvMoveOrd>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public Task<InvMoveOrd?> GetMoveOrdAsync(int id) =>
        db.InvMoveOrds
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.Lines).ThenInclude(l => l.Product)
            .Include(m => m.Lots).ThenInclude(l => l.Product)
            .Include(m => m.Serials).ThenInclude(s => s.Product)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task<InvMoveOrd> SaveMoveOrdAsync(InvMoveOrd input, List<InvMoveOrdLine>? lines, List<InvMoveOrdLot>? lots, List<InvMoveOrdSerial>? serials, string actor, bool isPartialUpdate = false)
    {
        var now = DateTime.Now;
        var isNew = input.Id <= 0;
        InvMoveOrd mo;
        if (!isNew)
        {
            mo = await db.InvMoveOrds.Include(m => m.Lines).Include(m => m.Lots).Include(m => m.Serials)
                .FirstOrDefaultAsync(m => m.Id == input.Id)
                ?? throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound", "Không tìm thấy lệnh điều chuyển.");
            if (mo.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvalidStatus",
                    $"Lệnh điều chuyển {mo.Code} đang ở trạng thái {mo.Status.ToString().ToUpperInvariant()}, chỉ sửa khi PENDING.");
        }
        else
        {
            var code = string.IsNullOrWhiteSpace(input.Code)
                ? $"DC{now:yyMMdd}-{await db.InvMoveOrds.CountAsync() + 1:D3}"
                : input.Code.Trim();
            if (await db.InvMoveOrds.AnyAsync(m => m.Code.ToUpper() == code.ToUpper()))
                throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoExist", $"Số lệnh điều chuyển '{code}' đã tồn tại.");
            mo = new InvMoveOrd
            {
                Code = code,
                MoveOrdType = string.IsNullOrWhiteSpace(input.MoveOrdType) ? "CHUYEN_KHO" : input.MoveOrdType.Trim(),
                InvAudNo = input.InvAudNo?.Trim(),
                UserCodeCreate = actor,
                UserNameCreate = actor,
                Status = InvFormStatus.Pending,
                CreatedAt = now,
                CreatedBy = actor
            };
        }

        var fromWhId = input.FromWarehouseId > 0 ? input.FromWarehouseId : mo.FromWarehouseId;
        var toWhId = input.ToWarehouseId > 0 ? input.ToWarehouseId : mo.ToWarehouseId;
        var fromWh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == fromWhId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvCodeOutNotFound", "Chưa chọn Kho xuất điều chuyển (InvCodeOut).");
        var toWh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == toWhId)
            ?? throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvCodeInNotFound", "Chưa chọn Kho nhập điều chuyển (InvCodeIn).");

        var defaultOut = fromWh.Code;
        var defaultIn = toWh.Code;
        if (fromWh.Id == toWh.Id && lines != null && lines.All(l =>
            string.Equals(string.IsNullOrWhiteSpace(l.InvCodeOut) ? defaultOut : l.InvCodeOut.Trim(),
                          string.IsNullOrWhiteSpace(l.InvCodeIn) ? defaultIn : l.InvCodeIn.Trim(),
                          StringComparison.OrdinalIgnoreCase)))
        {
            throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvCodeInNotFound",
                "Vị trí/Kho nhận phải khác Vị trí/Kho xuất.");
        }

        mo.FromWarehouseId = fromWh.Id;
        mo.ToWarehouseId = toWh.Id;
        if (!string.IsNullOrWhiteSpace(input.MoveOrdType)) mo.MoveOrdType = input.MoveOrdType.Trim();
        if (!isPartialUpdate || input.InvAudNo != null) mo.InvAudNo = input.InvAudNo?.Trim();
        if (!isPartialUpdate || input.Remark != null) mo.Remark = input.Remark?.Trim();
        mo.UpdatedAt = now; mo.UpdatedBy = actor; mo.LogLuAt = now; mo.LogLuBy = actor;

        if (lines != null)
        {
            if (lines.Count == 0)
                throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTblNotFound", "Lệnh điều chuyển phải có ít nhất 1 dòng hàng.");

            var prods = await db.Products.ToDictionaryAsync(p => p.Id);
            var latestCostMap = await db.InvCostPriceHists
                .Where(h => h.WarehouseId == fromWh.Id && h.ProductId.HasValue)
                .OrderByDescending(h => h.EffectDTimeUTC)
                .ThenByDescending(h => h.Id)
                .GroupBy(h => h.ProductId!.Value)
                .ToDictionaryAsync(g => g.Key, g => g.First().UpInv);

            if (!isNew && mo.Lines.Count > 0)
            {
                db.InvMoveOrdLines.RemoveRange(mo.Lines);
                mo.Lines.Clear();
            }
            foreach (var raw in lines)
            {
                if (raw.ProductId <= 0 || !prods.TryGetValue(raw.ProductId, out var p))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_ProductCodeNotFound", $"Hàng hóa Id={raw.ProductId} không tồn tại.");
                if (!p.FlagActive)
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_ProductCodeFlagActiveNotMatch", $"Hàng hóa {p.Code} đã ngừng kinh doanh.");
                if (string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidProductType", $"Không cho phép điều chuyển hàng COMBO ({p.Code}).");
                if (raw.Qty <= 0 || raw.Qty != Math.Truncate(raw.Qty))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidQty", $"Số lượng điều chuyển của {p.Code} phải là số nguyên dương.");
                if (!string.IsNullOrWhiteSpace(raw.UnitCode) && !string.Equals(raw.UnitCode.Trim(), p.Uom, StringComparison.OrdinalIgnoreCase))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_UnitCodeNotEqualUnitCodeInMstProduct", $"Đơn vị tính '{raw.UnitCode}' không khớp ĐVT chuẩn '{p.Uom}' của {p.Code}.");

                // Form.cs:190759-190775 — Tự tra giá vốn UPInv nếu UpMove <= 0
                var upMove = raw.UpMove > 0 ? raw.UpMove : (latestCostMap.TryGetValue(p.Id, out var histUp) ? histUp : p.CostPrice);
                var valMove = Math.Round(raw.Qty * upMove, 2);
                var vatRate = raw.VatRate >= 0 ? raw.VatRate : 0m;
                var valVat = Math.Round(valMove * vatRate / 100m, 2);

                mo.Lines.Add(new InvMoveOrdLine
                {
                    ProductId = p.Id,
                    InvCodeOut = string.IsNullOrWhiteSpace(raw.InvCodeOut) ? defaultOut : raw.InvCodeOut.Trim(),
                    InvCodeIn = string.IsNullOrWhiteSpace(raw.InvCodeIn) ? defaultIn : raw.InvCodeIn.Trim(),
                    Qty = raw.Qty,
                    UpMove = upMove,
                    ValMove = valMove,
                    VatRate = vatRate,
                    ValVat = valVat,
                    ValAfterVat = valMove + valVat,
                    UnitCode = p.Uom,
                    FlagLot = raw.FlagLot || p.FlagLot,
                    FlagSerial = raw.FlagSerial || p.FlagSerial,
                    StatusDtl = "PENDING",
                    Remark = raw.Remark?.Trim(),
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }
        else if (isNew || mo.Lines.Count == 0)
        {
            throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTblNotFound", "Lệnh điều chuyển phải có ít nhất 1 dòng hàng.");
        }

        if (lots != null)
        {
            if (!isNew && mo.Lots.Count > 0)
            {
                db.InvMoveOrdLots.RemoveRange(mo.Lots);
                mo.Lots.Clear();
            }
            var dupLots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in lots)
            {
                if (string.IsNullOrWhiteSpace(l.ProductLotNo) || l.Qty <= 0)
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_MoveOrdInstLotNotFound", "Thông tin Lô điều chuyển không hợp lệ.");
                var key = $"{l.ProductId}:{l.ProductLotNo.Trim()}";
                if (!dupLots.Add(key))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdInstLotTbl_LotNoExistDtl", $"Trùng số lô '{l.ProductLotNo}' trên lệnh điều chuyển.");
                mo.Lots.Add(new InvMoveOrdLot
                {
                    ProductId = l.ProductId,
                    InvCodeOut = string.IsNullOrWhiteSpace(l.InvCodeOut) ? defaultOut : l.InvCodeOut.Trim(),
                    InvCodeIn = string.IsNullOrWhiteSpace(l.InvCodeIn) ? defaultIn : l.InvCodeIn.Trim(),
                    ProductLotNo = l.ProductLotNo.Trim(),
                    Qty = l.Qty,
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
            foreach (var prodGroup in mo.Lots.GroupBy(x => x.ProductId))
            {
                var lineQty = mo.Lines.Where(x => x.ProductId == prodGroup.Key).Sum(x => x.Qty);
                if (prodGroup.Sum(x => x.Qty) != lineQty)
                    throw new SkycicBizException("ErridnInventory.myCheck_InvF_MoveOrd_TotalQtyLot_QtyLOTNoEqualQtyDtl",
                        "Tổng số lượng Lô phải bằng số lượng trên dòng chi tiết điều chuyển.");
            }
        }

        if (serials != null)
        {
            if (!isNew && mo.Serials.Count > 0)
            {
                db.InvMoveOrdSerials.RemoveRange(mo.Serials);
                mo.Serials.Clear();
            }
            var dupSers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in serials)
            {
                if (string.IsNullOrWhiteSpace(s.SerialNo))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_MoveOrdInstSerialNotFound", "Số Serial điều chuyển không được trống.");
                var key = $"{s.ProductId}:{s.SerialNo.Trim()}";
                if (!dupSers.Add(key))
                    throw new SkycicBizException("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdInstSerialTbl_SerialNoExistDtl", $"Trùng số Serial '{s.SerialNo}' trên lệnh điều chuyển.");
                mo.Serials.Add(new InvMoveOrdSerial
                {
                    ProductId = s.ProductId,
                    InvCodeOut = string.IsNullOrWhiteSpace(s.InvCodeOut) ? defaultOut : s.InvCodeOut.Trim(),
                    InvCodeIn = string.IsNullOrWhiteSpace(s.InvCodeIn) ? defaultIn : s.InvCodeIn.Trim(),
                    SerialNo = s.SerialNo.Trim(),
                    ProductLotNo = s.ProductLotNo?.Trim(),
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
            foreach (var prodGroup in mo.Serials.GroupBy(x => x.ProductId))
            {
                var lineQty = mo.Lines.Where(x => x.ProductId == prodGroup.Key).Sum(x => x.Qty);
                if (prodGroup.Count() != lineQty)
                    throw new SkycicBizException("ErridnInventory.myCheck_InvF_MoveOrd_TotalQtySerial_QtySerialNoEqualQtyDtl",
                        "Số lượng Serial phải bằng số lượng trên dòng chi tiết điều chuyển.");
            }
        }

        if (isNew) db.InvMoveOrds.Add(mo);
        await db.SaveChangesAsync();
        return (await GetMoveOrdAsync(mo.Id))!;
    }

    public async Task<BizOpResult> ApproveMoveOrdAsync(int id, string actor)
    {
        var mo = await db.InvMoveOrds
            .Include(m => m.FromWarehouse)
            .Include(m => m.ToWarehouse)
            .Include(m => m.Lines).ThenInclude(l => l.Product)
            .Include(m => m.Lots)
            .Include(m => m.Serials)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (mo == null)
            return new(false, "Không tìm thấy lệnh điều chuyển.", "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound");
        if (mo.Status != InvFormStatus.Pending)
            return new(false, $"Lệnh điều chuyển {mo.Code} đang ở trạng thái {mo.Status.ToString().ToUpperInvariant()}, chỉ duyệt khi PENDING.",
                "ErridnInventory.InvF_MoveOrd_CheckDB_StatusNotMatched");
        if (mo.Lines.Count == 0)
            return new(false, "Lệnh điều chuyển chưa có dòng hàng hóa.", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTblNotFound");

        foreach (var prodGroup in mo.Lots.GroupBy(x => x.ProductId))
        {
            var lineQty = mo.Lines.Where(x => x.ProductId == prodGroup.Key).Sum(x => x.Qty);
            if (prodGroup.Sum(x => x.Qty) != lineQty)
                return new(false, "Tổng số lượng Lô không khớp số lượng điều chuyển.", "ErridnInventory.myCheck_InvF_MoveOrd_TotalQtyLot_QtyLOTNoEqualQtyDtl");
        }
        foreach (var prodGroup in mo.Serials.GroupBy(x => x.ProductId))
        {
            var lineQty = mo.Lines.Where(x => x.ProductId == prodGroup.Key).Sum(x => x.Qty);
            if (prodGroup.Count() != lineQty)
                return new(false, "Số lượng Serial không khớp số lượng điều chuyển.", "ErridnInventory.myCheck_InvF_MoveOrd_TotalQtySerial_QtySerialNoEqualQtyDtl");
        }

        // Một transaction: StockDoc chuyển kho + sổ lô + serial + trạng thái lệnh → không mất số lệch
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;

        var now = DateTime.Now;
        var fromWhCode = mo.FromWarehouse?.Code ?? "";
        var toWhCode = mo.ToWarehouse?.Code ?? "";

        // Kiểm tra tồn lô nguồn đủ trước khi ghi nhận (không âm thầm cắt về 0 gây lệch sổ)
        foreach (var ml in mo.Lots)
        {
            var srcLoc0 = string.IsNullOrWhiteSpace(ml.InvCodeOut) ? fromWhCode : ml.InvCodeOut.Trim();
            var src0 = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                b.WarehouseId == mo.FromWarehouseId && b.ProductId == ml.ProductId && b.ProductLotNo == ml.ProductLotNo && b.InvCode == srcLoc0);
            if (src0 != null && src0.QtyTotalOk - src0.QtyBlockOk < ml.Qty)
                return new(false, $"Lô {ml.ProductLotNo} không đủ tồn khả dụng để điều chuyển (cần {ml.Qty}, khả dụng {src0.QtyTotalOk - src0.QtyBlockOk}).",
                    "ErridnInventory.InvF_MoveOrd_Appr");
        }

        if (mo.FromWarehouseId != mo.ToWarehouseId)
        {
            var docLines = mo.Lines.Select(l => (l.ProductId, (int)Math.Round(l.Qty, MidpointRounding.AwayFromZero), l.UpMove, (string?)null)).ToList();
            var docId = await wms.CreateDocAsync(new StockDoc
            {
                Type = DocType.Transfer,
                FromWarehouseId = mo.FromWarehouseId,
                ToWarehouseId = mo.ToWarehouseId,
                InvType = "MOVEORD",
                RefType = "MOVEORD",
                RefNo = mo.Code,
                RefNoSys = mo.Code,
                Note = $"Điều chuyển theo lệnh {mo.Code}: {fromWhCode} -> {toWhCode}",
                CreatedBy = actor,
                ApprovedBy = actor,
                Date = now
            }, docLines);
            var (okPost, postMsg) = await wms.PostDocAsync(docId);
            if (!okPost) return new(false, $"Không thể ghi sổ điều chuyển tồn kho: {postMsg}", "ErridnInventory.InvF_MoveOrd_Appr");
            var posted = await wms.GetDocAsync(docId);
            mo.PostedDocCode = posted?.Code;
        }

        // Chuyển tồn Lô nếu có khai báo InvMoveOrdLots
        foreach (var ml in mo.Lots)
        {
            var srcLoc = string.IsNullOrWhiteSpace(ml.InvCodeOut) ? fromWhCode : ml.InvCodeOut.Trim();
            var dstLoc = string.IsNullOrWhiteSpace(ml.InvCodeIn) ? toWhCode : ml.InvCodeIn.Trim();
            var srcLot = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                b.WarehouseId == mo.FromWarehouseId && b.ProductId == ml.ProductId && b.ProductLotNo == ml.ProductLotNo && b.InvCode == srcLoc);
            if (srcLot != null)
            {
                srcLot.QtyTotalOk = Math.Max(0m, srcLot.QtyTotalOk - ml.Qty);
                srcLot.QtyAvailOk = Math.Max(0m, srcLot.QtyTotalOk - srcLot.QtyBlockOk);
                srcLot.UpdatedAt = now; srcLot.LogLuBy = actor;
            }
            var dstLot = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                b.WarehouseId == mo.ToWarehouseId && b.ProductId == ml.ProductId && b.ProductLotNo == ml.ProductLotNo && b.InvCode == dstLoc);
            if (dstLot == null)
            {
                db.InvBalanceLots.Add(new InvBalanceLot
                {
                    WarehouseId = mo.ToWarehouseId, InvCode = dstLoc, ProductId = ml.ProductId,
                    ProductLotNo = ml.ProductLotNo, QtyTotalOk = ml.Qty, QtyAvailOk = ml.Qty,
                    ProductionDate = srcLot?.ProductionDate,
                    ExpiredDate = srcLot?.ExpiredDate,
                    UpdatedAt = now, LogLuBy = actor
                });
            }
            else
            {
                dstLot.QtyTotalOk += ml.Qty;
                dstLot.QtyAvailOk = Math.Max(0m, dstLot.QtyTotalOk - dstLot.QtyBlockOk);
                dstLot.UpdatedAt = now; dstLot.LogLuBy = actor;
            }
            ml.Status = "APPROVE";
            ml.LogLuAt = now; ml.LogLuBy = actor;
        }

        // Chuyển vị trí/kho cho Serial nếu có khai báo InvMoveOrdSerials
        foreach (var ms in mo.Serials)
        {
            var dstLoc = string.IsNullOrWhiteSpace(ms.InvCodeIn) ? toWhCode : ms.InvCodeIn.Trim();
            var balSer = await db.InvBalanceSerials.FirstOrDefaultAsync(b =>
                b.WarehouseId == mo.FromWarehouseId && b.ProductId == ms.ProductId && b.SerialNo == ms.SerialNo);
            if (balSer != null)
            {
                balSer.WarehouseId = mo.ToWarehouseId;
                balSer.InvCode = dstLoc;
                balSer.RefNoType = "MOVEORD";
                balSer.RefNoPk = mo.Code;
                balSer.UpdatedAt = now; balSer.LogLuBy = actor;
            }
            ms.Status = "APPROVE";
            ms.LogLuAt = now; ms.LogLuBy = actor;
        }

        mo.Status = InvFormStatus.Approve;
        mo.ApprovedAt = now; mo.ApprovedBy = actor;
        mo.UpdatedAt = now; mo.UpdatedBy = actor;
        mo.LogLuAt = now; mo.LogLuBy = actor;
        foreach (var l in mo.Lines) { l.StatusDtl = "APPROVE"; l.LogLuAt = now; l.LogLuBy = actor; }
        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return new(true, $"Đã duyệt lệnh điều chuyển {mo.Code}" + (string.IsNullOrEmpty(mo.PostedDocCode) ? "." : $" và ghi sổ phiếu chuyển {mo.PostedDocCode}."));
    }

    public async Task<BizOpResult> CancelMoveOrdAsync(int id, string actor)
    {
        var mo = await db.InvMoveOrds.Include(m => m.Lines).FirstOrDefaultAsync(m => m.Id == id);
        if (mo == null)
            return new(false, "Không tìm thấy lệnh điều chuyển.", "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound");
        if (mo.Status != InvFormStatus.Pending)
            return new(false, $"Không thể hủy lệnh điều chuyển đang ở trạng thái {mo.Status.ToString().ToUpperInvariant()}.",
                "ErridnInventory.InvF_MoveOrd_CheckDB_StatusNotMatched");
        var now = DateTime.Now;
        mo.Status = InvFormStatus.Cancel;
        mo.CancelledAt = now; mo.CancelledBy = actor;
        mo.LogLuAt = now; mo.LogLuBy = actor;
        foreach (var l in mo.Lines) { l.StatusDtl = "CANCEL"; l.LogLuAt = now; l.LogLuBy = actor; }
        await db.SaveChangesAsync();
        return new(true, $"Đã hủy lệnh điều chuyển {mo.Code}.");
    }

    public async Task<BizOpResult> DeleteMoveOrdAsync(int id, string actor)
    {
        var mo = await db.InvMoveOrds.Include(m => m.Lines).Include(m => m.Lots).Include(m => m.Serials).FirstOrDefaultAsync(m => m.Id == id);
        if (mo == null)
            return new(false, "Không tìm thấy lệnh điều chuyển.", "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound");
        if (mo.Status != InvFormStatus.Pending && mo.Status != InvFormStatus.Cancel)
            return new(false, $"Chỉ xóa lệnh điều chuyển ở trạng thái PENDING hoặc CANCEL (hiện tại: {mo.Status.ToString().ToUpperInvariant()}).",
                "ErridnInventory.InvF_MoveOrd_CheckDB_StatusNotMatched");

        db.InvMoveOrdSerials.RemoveRange(mo.Serials);
        db.InvMoveOrdLots.RemoveRange(mo.Lots);
        db.InvMoveOrdLines.RemoveRange(mo.Lines);
        db.InvMoveOrds.Remove(mo);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa lệnh điều chuyển {mo.Code}.");
    }

    // ═══════════════════════════════════════════════════════════
    // MÀN 6: InvFInventoryReturnSup (Paged Search & Delete)
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<InvReturnSup>> SearchReturnSupsPagedAsync(ReturnSupSearchFilter f)
    {
        var query = db.InvReturnSups
            .Include(r => r.Warehouse)
            .Include(r => r.Lines).ThenInclude(l => l.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IfInvReturnSupNo))
        {
            var codeUpper = f.IfInvReturnSupNo.Trim().ToUpper();
            query = query.Where(r => r.Code.ToUpper() == codeUpper);
        }
        if (f.WarehouseId.HasValue && f.WarehouseId.Value > 0)
            query = query.Where(r => r.WarehouseId == f.WarehouseId.Value);
        if (!string.IsNullOrWhiteSpace(f.CustomerCode))
        {
            var cc = f.CustomerCode.Trim().ToUpper();
            query = query.Where(r => r.CustomerCode != null && r.CustomerCode.ToUpper() == cc);
        }
        if (!string.IsNullOrWhiteSpace(f.InvInNo))
        {
            var invIn = f.InvInNo.Trim().ToUpper();
            query = query.Where(r => r.InvInNo != null && r.InvInNo.ToUpper() == invIn);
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
        if (!string.IsNullOrWhiteSpace(qTrim) && qTrim.All(c => c < 128))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(r => EF.Functions.Like(r.Code, pat)
                || (r.CustomerCode != null && EF.Functions.Like(r.CustomerCode, pat))
                || (r.CustomerName != null && EF.Functions.Like(r.CustomerName, pat))
                || (r.InvInNo != null && EF.Functions.Like(r.InvInNo, pat))
                || (r.OrderNo != null && EF.Functions.Like(r.OrderNo, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !qTrim.All(c => c < 128))
        {
            list = list.Where(r =>
                r.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (r.CustomerCode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.CustomerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.InvInNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.OrderNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<InvReturnSup>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<BizOpResult> DeleteReturnSupAsync(int id, string actor)
    {
        var doc = await db.InvReturnSups.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu xuất trả NCC.", "ErridnInventory.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound");
        if (doc.Status != InvFormStatus.Pending && doc.Status != InvFormStatus.Cancel)
            return new(false, $"Chỉ xóa phiếu xuất trả NCC ở trạng thái PENDING hoặc CANCEL (hiện tại: {doc.Status.ToString().ToUpperInvariant()}).",
                "ErridnInventory.InvF_InventoryReturnSup_CheckDB_StatusNotMatched");

        db.InvReturnSupLines.RemoveRange(doc.Lines);
        db.InvReturnSups.Remove(doc);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa phiếu xuất trả NCC {doc.Code}.");
    }

    private static string ComputeLineAction(bool flagExist, decimal qtyInit, decimal qtyActual, string? invInit, string? invActual)
    {
        if (!flagExist) return "IN";
        if (!string.IsNullOrWhiteSpace(invActual) && !string.Equals(invInit ?? "", invActual, StringComparison.OrdinalIgnoreCase))
            return "MOVE";
        if (qtyActual > qtyInit) return "IN";
        if (qtyActual < qtyInit) return "OUT";
        return "NORMAL";
    }
}
