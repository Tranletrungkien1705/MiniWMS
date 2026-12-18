using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ── DTOs cho Enterprise WMS Execution & BI ──

public sealed record FefoLotSlice(
    int BalanceLotId,
    string InvCode,
    string ProductLotNo,
    DateTime? ProductionDate,
    DateTime? ExpiredDate,
    int? DaysToExpiry,
    decimal QtyAvailOk,
    decimal AllocatedQty,
    bool IsExpired);

public sealed record FefoPreviewResult(
    int WarehouseId,
    int ProductId,
    string ProductCode,
    string ProductName,
    decimal RequestedQty,
    decimal AllocatedTotal,
    decimal ShortfallQty,
    List<FefoLotSlice> Slices);

public sealed class ReserveStockReq
{
    public string RefType { get; set; } = "SO";
    public string RefNo { get; set; } = "";
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public int ExpireHours { get; set; } = 72;
}

public sealed class CycleCountLineInput
{
    public int LineId { get; set; }
    public int ProductId { get; set; }
    public decimal QtyActual { get; set; }
    public string? Remark { get; set; }
}

public sealed class SubmitCycleCountReq
{
    public List<CycleCountLineInput> Counts { get; set; } = [];
    public string? VarianceNote { get; set; }
}

public sealed class ApproveVarianceReq
{
    public string? VarianceNote { get; set; }
}

public sealed class CreatePickWaveLineReq
{
    public string OrderNo { get; set; } = "";
    public int? StockDocId { get; set; }
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
}

public sealed class CreatePickWaveReq
{
    public int WarehouseId { get; set; }
    public string? CarrierName { get; set; }
    public string? Remark { get; set; }
    public List<CreatePickWaveLineReq> Lines { get; set; } = [];
}

public sealed class PickTaskConfirmReq
{
    public decimal QtyPicked { get; set; }
}

public sealed class PackWaveReq
{
    public string CartonNo { get; set; } = "";
    public string? SsccCode { get; set; }
}

public sealed class ShipWaveReq
{
    public string CarrierName { get; set; } = "";
    public string? VehiclePlate { get; set; }
    public string? TrackingNo { get; set; }
}

public sealed class DeliverWaveReq
{
    public string PodSignedBy { get; set; } = "";
}

public sealed record AgingTurnoverBiRow(
    int WarehouseId,
    string Warehouse,
    int ProductId,
    string ProductCode,
    string ProductName,
    string Uom,
    int OnHandQty,
    decimal UnitCost,
    decimal StockValue,
    DateTime? LastInboundDate,
    int StockAgeDays,
    string AgingBucket,
    DateTime? NearestExpiryDate,
    int? DaysToExpiry,
    string ExpiryBucket,
    int OutboundQty90d,
    decimal Cogs90d,
    decimal AnnualTurnover,
    decimal DioDays,
    string AbcClass);

public sealed record AgingTurnoverBiSummary(
    int TotalSkus,
    int TotalOnHandQty,
    decimal TotalStockValue,
    decimal TotalCogs90d,
    decimal AvgTurnover,
    decimal AvgDioDays,
    int ExpiringSoonCount,
    int DeadStockCount,
    List<AgingTurnoverBiRow> Items);

public interface IWmsEnterpriseService
{
    Task<FefoPreviewResult> PreviewFefoAsync(int warehouseId, int productId, decimal qty);
    Task<List<object>> ListReservationsAsync(string? status, int? warehouseId);
    Task<(bool ok, string msg, List<WmsStockReservation> items)> ReserveStockAsync(ReserveStockReq req, string actor);
    Task<BizOpResult> ReleaseReservationAsync(int id, string actor);

    Task<List<object>> ListPutawayTasksAsync(string? status, int? warehouseId);
    Task<(bool ok, string msg, List<WmsPutawayTask> items)> GeneratePutawayTasksFromDocAsync(int docId, string actor);
    Task<BizOpResult> ConfirmPutawayTaskAsync(int taskId, string actualBinCode, string actor);

    Task<List<object>> ListCycleCountsAsync(string? cycleStatus, int? warehouseId);
    Task<BizOpResult> SubmitCycleCountAsync(int auditId, SubmitCycleCountReq req, string actor);
    Task<BizOpResult> ApproveCycleCountVarianceAsync(int auditId, string? varianceNote, string actor);
    Task<BizOpResult> AdjustCycleCountAsync(int auditId, string actor);

    Task<List<object>> ListPickWavesAsync(string? status, int? warehouseId);
    Task<(bool ok, string msg, WmsPickWave? wave)> CreatePickWaveAsync(CreatePickWaveReq req, string actor);
    Task<BizOpResult> ReleasePickWaveAsync(int waveId, string actor);
    Task<BizOpResult> PickWaveTaskAsync(int waveId, int taskId, decimal qtyPicked, string actor);
    Task<BizOpResult> PackPickWaveAsync(int waveId, string cartonNo, string? ssccCode, string actor);
    Task<BizOpResult> ShipPickWaveAsync(int waveId, ShipWaveReq req, string actor);
    Task<BizOpResult> DeliverPickWaveAsync(int waveId, string podSignedBy, string actor);

    Task<AgingTurnoverBiSummary> GetAgingTurnoverBiAsync(int? warehouseId, string? q);
}

public class WmsEnterpriseService(AppDbContext db, IWmsService wms, IWave3Service? w3 = null) : IWmsEnterpriseService
{
    public async Task<FefoPreviewResult> PreviewFefoAsync(int warehouseId, int productId, decimal qty)
    {
        var prod = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId);
        var pCode = prod?.Code ?? $"SP-{productId}";
        var pName = prod?.Name ?? pCode;
        var today = DateTime.Today;

        var lots = await db.InvBalanceLots.AsNoTracking()
            .Where(l => l.WarehouseId == warehouseId && l.ProductId == productId && l.QtyAvailOk > 0)
            .ToListAsync();

        var ordered = lots
            .OrderBy(l => l.ExpiredDate.HasValue && l.ExpiredDate.Value.Date <= today ? 1 : 0)
            .ThenBy(l => l.ExpiredDate ?? DateTime.MaxValue)
            .ThenBy(l => l.ProductionDate ?? DateTime.MaxValue)
            .ThenBy(l => l.Id)
            .ToList();

        var remain = Math.Max(0m, qty);
        var slices = new List<FefoLotSlice>();
        decimal allocated = 0m;

        foreach (var l in ordered)
        {
            var isExp = l.ExpiredDate.HasValue && l.ExpiredDate.Value.Date <= today;
            int? daysLeft = l.ExpiredDate.HasValue ? (int)(l.ExpiredDate.Value.Date - today).TotalDays : null;
            decimal take = 0m;
            if (!isExp && remain > 0)
            {
                take = Math.Min(remain, l.QtyAvailOk);
                remain -= take;
                allocated += take;
            }
            slices.Add(new FefoLotSlice(
                l.Id, l.InvCode, l.ProductLotNo, l.ProductionDate, l.ExpiredDate,
                daysLeft, l.QtyAvailOk, take, isExp));
        }

        return new FefoPreviewResult(warehouseId, productId, pCode, pName, qty, allocated, remain, slices);
    }

    public async Task<List<object>> ListReservationsAsync(string? status, int? warehouseId)
    {
        var q = db.WmsStockReservations.AsNoTracking()
            .Include(r => r.Warehouse)
            .Include(r => r.Product)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(r => r.Status == status.Trim().ToUpperInvariant());
        if (warehouseId.HasValue) q = q.Where(r => r.WarehouseId == warehouseId.Value);
        var list = await q.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync();
        return list.Select(r => (object)new
        {
            r.Id,
            r.ReservationNo,
            r.RefType,
            r.RefNo,
            r.WarehouseId,
            warehouseCode = r.Warehouse?.Code ?? "",
            warehouseName = r.Warehouse?.Name ?? "",
            r.InvCode,
            r.ProductId,
            productCode = r.Product?.Code ?? "",
            productName = r.Product?.Name ?? "",
            r.ProductLotNo,
            r.ExpiredDate,
            r.QtyReserved,
            r.QtyPicked,
            r.Status,
            r.ExpiresAtUtc,
            r.CreatedAt,
            r.CreatedBy,
            r.ReleasedAt,
            r.ReleasedBy
        }).ToList();
    }

    public async Task<(bool ok, string msg, List<WmsStockReservation> items)> ReserveStockAsync(ReserveStockReq req, string actor)
    {
        if (req.WarehouseId <= 0 || req.ProductId <= 0 || req.Qty <= 0)
            return (false, "Cần chọn Kho, Hàng hóa và Số lượng giữ chỗ > 0.", []);

        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == req.WarehouseId);
        if (wh == null) return (false, "Không tìm thấy kho hàng.", []);
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == req.ProductId);
        if (prod == null) return (false, "Không tìm thấy hàng hóa.", []);

        var today = DateTime.Today;
        var lots = await db.InvBalanceLots
            .Where(l => l.WarehouseId == req.WarehouseId && l.ProductId == req.ProductId && l.QtyAvailOk > 0
                && (!l.ExpiredDate.HasValue || l.ExpiredDate.Value.Date > today))
            .OrderBy(l => l.ExpiredDate ?? DateTime.MaxValue)
            .ThenBy(l => l.ProductionDate ?? DateTime.MaxValue)
            .ThenBy(l => l.Id)
            .ToListAsync();

        var created = new List<WmsStockReservation>();
        var remain = req.Qty;
        var baseSeq = await db.WmsStockReservations.CountAsync() + 1;
        var refNo = string.IsNullOrWhiteSpace(req.RefNo) ? $"SO-{DateTime.UtcNow:yyMMdd}-{baseSeq:D3}" : req.RefNo.Trim();

        if (lots.Count > 0)
        {
            var totalAvailLots = lots.Sum(l => l.QtyAvailOk);
            if (totalAvailLots < req.Qty)
                return (false, $"Tồn khả dụng theo Lô còn hạn ({totalAvailLots:0.##}) không đủ để giữ chỗ {req.Qty:0.##}.", []);

            foreach (var lot in lots)
            {
                if (remain <= 0) break;
                var take = Math.Min(remain, lot.QtyAvailOk);
                lot.QtyBlockOk += take;
                lot.QtyAvailOk = Math.Max(0m, lot.QtyTotalOk - lot.QtyBlockOk);
                lot.UpdatedAt = DateTime.UtcNow;
                lot.LogLuBy = actor;

                var res = new WmsStockReservation
                {
                    ReservationNo = $"RES-{DateTime.UtcNow:yyMMdd}-{baseSeq++:D4}",
                    RefType = string.IsNullOrWhiteSpace(req.RefType) ? "SO" : req.RefType.Trim().ToUpperInvariant(),
                    RefNo = refNo,
                    WarehouseId = req.WarehouseId,
                    InvCode = lot.InvCode,
                    ProductId = req.ProductId,
                    ProductLotNo = lot.ProductLotNo,
                    ExpiredDate = lot.ExpiredDate,
                    QtyReserved = take,
                    Status = "RESERVED",
                    ExpiresAtUtc = DateTime.UtcNow.AddHours(Math.Max(1, req.ExpireHours)),
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = actor
                };
                db.WmsStockReservations.Add(res);
                created.Add(res);
                remain -= take;
            }
        }
        else
        {
            var balances = await wms.BalancesAsync(req.WarehouseId);
            var avail = balances.Where(b => b.ProductId == req.ProductId).Sum(b => (decimal)b.Qty);
            var alreadyReserved = await db.WmsStockReservations
                .Where(r => r.WarehouseId == req.WarehouseId && r.ProductId == req.ProductId && r.Status == "RESERVED")
                .SumAsync(r => r.QtyReserved - r.QtyPicked);
            var free = Math.Max(0m, avail - alreadyReserved);
            if (free < req.Qty)
                return (false, $"Tồn khả dụng thực tế ({free:0.##}) không đủ để giữ chỗ {req.Qty:0.##}.", []);

            var res = new WmsStockReservation
            {
                ReservationNo = $"RES-{DateTime.UtcNow:yyMMdd}-{baseSeq:D4}",
                RefType = string.IsNullOrWhiteSpace(req.RefType) ? "SO" : req.RefType.Trim().ToUpperInvariant(),
                RefNo = refNo,
                WarehouseId = req.WarehouseId,
                InvCode = wh.Code,
                ProductId = req.ProductId,
                ProductLotNo = "GENERAL",
                QtyReserved = req.Qty,
                Status = "RESERVED",
                ExpiresAtUtc = DateTime.UtcNow.AddHours(Math.Max(1, req.ExpireHours)),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = actor
            };
            db.WmsStockReservations.Add(res);
            created.Add(res);
        }

        await db.SaveChangesAsync();
        return (true, $"Đã giữ chỗ {req.Qty:0.##} {prod.Uom} {prod.Code} theo chuẩn FEFO.", created);
    }

    public async Task<BizOpResult> ReleaseReservationAsync(int id, string actor)
    {
        var res = await db.WmsStockReservations.FirstOrDefaultAsync(r => r.Id == id);
        if (res == null) return new(false, "Không tìm thấy phiếu giữ chỗ tồn kho.");
        if (res.Status != "RESERVED") return new(false, $"Phiếu giữ chỗ đang ở trạng thái {res.Status}, không thể nhả.");

        var unpicked = Math.Max(0m, res.QtyReserved - res.QtyPicked);
        if (unpicked > 0 && !string.Equals(res.ProductLotNo, "GENERAL", StringComparison.OrdinalIgnoreCase))
        {
            var lot = await db.InvBalanceLots.FirstOrDefaultAsync(l =>
                l.WarehouseId == res.WarehouseId && l.ProductId == res.ProductId &&
                l.ProductLotNo == res.ProductLotNo && l.InvCode == res.InvCode);
            if (lot != null)
            {
                lot.QtyBlockOk = Math.Max(0m, lot.QtyBlockOk - unpicked);
                lot.QtyAvailOk = Math.Max(0m, lot.QtyTotalOk - lot.QtyBlockOk);
                lot.UpdatedAt = DateTime.UtcNow;
                lot.LogLuBy = actor;
            }
        }

        res.Status = "RELEASED";
        res.ReleasedAt = DateTime.UtcNow;
        res.ReleasedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã giải phóng giữ chỗ {res.ReservationNo}.");
    }

    public async Task<List<object>> ListPutawayTasksAsync(string? status, int? warehouseId)
    {
        var q = db.WmsPutawayTasks.AsNoTracking()
            .Include(t => t.Warehouse)
            .Include(t => t.Product)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(t => t.Status == status.Trim().ToUpperInvariant());
        if (warehouseId.HasValue) q = q.Where(t => t.WarehouseId == warehouseId.Value);
        var list = await q.AsNoTracking().OrderByDescending(t => t.CreatedAt).ToListAsync();
        return list.Select(t => (object)new
        {
            t.Id,
            t.TaskNo,
            t.StockDocId,
            t.DocCode,
            t.WarehouseId,
            warehouseCode = t.Warehouse?.Code ?? "",
            warehouseName = t.Warehouse?.Name ?? "",
            t.ProductId,
            productCode = t.Product?.Code ?? "",
            productName = t.Product?.Name ?? "",
            t.ProductLotNo,
            t.SerialNo,
            t.Qty,
            t.SuggestedBinCode,
            t.ActualBinCode,
            t.ZoneType,
            t.Status,
            t.AssignedTo,
            t.CreatedAt,
            t.CompletedAt,
            t.CompletedBy,
            t.Remark
        }).ToList();
    }

    public async Task<(bool ok, string msg, List<WmsPutawayTask> items)> GeneratePutawayTasksFromDocAsync(int docId, string actor)
    {
        var doc = await db.Docs.Include(d => d.ToWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In);
        if (doc == null) return (false, "Không tìm thấy phiếu nhập kho.", []);
        if (!doc.ToWarehouseId.HasValue) return (false, "Phiếu nhập kho chưa gắn kho đích.", []);

        var existing = await db.WmsPutawayTasks.AsNoTracking().Where(t => t.StockDocId == docId).ToListAsync();
        if (existing.Count > 0)
            return (true, $"Phiếu {doc.Code} đã có sẵn {existing.Count} nhiệm vụ Putaway.", existing);

        var whCode = doc.ToWarehouse?.Code ?? "KHO-HN";
        var bins = await db.MstInventories.AsNoTracking()
            .Where(i => i.FlagActive && i.FlagInOut && (i.InvCodeParent == whCode || i.InvCode.StartsWith(whCode)))
            .OrderBy(i => i.InvCode)
            .Select(i => i.InvCode)
            .ToListAsync();
        if (bins.Count == 0) bins = [$"{whCode}-A1", $"{whCode}-A2", $"{whCode}-B1"];

        var seq = await db.WmsPutawayTasks.CountAsync() + 1;
        var created = new List<WmsPutawayTask>();
        for (var i = 0; i < doc.Lines.Count; i++)
        {
            var l = doc.Lines[i];
            var bin = !string.IsNullOrWhiteSpace(l.ActualLocation) && l.ActualLocation != whCode
                ? l.ActualLocation!
                : bins[i % bins.Count];
            var task = new WmsPutawayTask
            {
                TaskNo = $"PUT-{DateTime.UtcNow:yyMMdd}-{seq++:D4}",
                StockDocId = doc.Id,
                DocCode = doc.Code,
                WarehouseId = doc.ToWarehouseId.Value,
                ProductId = l.ProductId,
                ProductLotNo = l.LotNo,
                SerialNo = l.SerialNo,
                Qty = l.Quantity,
                SuggestedBinCode = bin,
                ZoneType = "AMBIENT",
                Status = "PENDING",
                AssignedTo = actor,
                CreatedAt = DateTime.UtcNow,
                Remark = $"Gợi ý cất kệ từ phiếu {doc.Code}"
            };
            db.WmsPutawayTasks.Add(task);
            created.Add(task);
        }
        await db.SaveChangesAsync();
        return (true, $"Đã sinh {created.Count} nhiệm vụ Putaway cho phiếu {doc.Code}.", created);
    }

    public async Task<BizOpResult> ConfirmPutawayTaskAsync(int taskId, string actualBinCode, string actor)
    {
        var task = await db.WmsPutawayTasks.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task == null) return new(false, "Không tìm thấy nhiệm vụ Putaway.");
        if (task.Status == "COMPLETED") return new(false, $"Nhiệm vụ {task.TaskNo} đã hoàn tất cất kệ trước đó.");

        var bin = string.IsNullOrWhiteSpace(actualBinCode) ? task.SuggestedBinCode : actualBinCode.Trim();
        task.ActualBinCode = bin;
        task.Status = "COMPLETED";
        task.CompletedAt = DateTime.UtcNow;
        task.CompletedBy = actor;

        var docLine = await db.DocLines.FirstOrDefaultAsync(l => l.DocId == task.StockDocId && l.ProductId == task.ProductId);
        if (docLine != null) docLine.ActualLocation = bin;

        if (!string.IsNullOrWhiteSpace(task.ProductLotNo))
        {
            var lot = await db.InvBalanceLots.FirstOrDefaultAsync(b =>
                b.WarehouseId == task.WarehouseId && b.ProductId == task.ProductId && b.ProductLotNo == task.ProductLotNo);
            if (lot != null)
            {
                lot.InvCode = bin;
                lot.UpdatedAt = DateTime.UtcNow;
                lot.LogLuBy = actor;
            }
        }

        await db.SaveChangesAsync();
        return new(true, $"Đã xác nhận Putaway {task.TaskNo} vào vị trí Bin {bin}.");
    }

    public async Task<List<object>> ListCycleCountsAsync(string? cycleStatus, int? warehouseId)
    {
        var q = db.InvAudits.AsNoTracking()
            .Include(a => a.Warehouse)
            .Include(a => a.Lines).ThenInclude(l => l.Product)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(cycleStatus))
            q = q.Where(a => a.CycleStatus == cycleStatus.Trim());
        if (warehouseId.HasValue)
            q = q.Where(a => a.WarehouseId == warehouseId.Value);

        var list = await q.AsNoTracking().OrderByDescending(a => a.CreatedAt).ToListAsync();
        return list.Select(a => (object)new
        {
            a.Id,
            a.Code,
            a.WarehouseId,
            warehouseCode = a.Warehouse?.Code ?? "",
            warehouseName = a.Warehouse?.Name ?? "",
            status = a.Status.ToString().ToUpperInvariant(),
            a.CycleStatus,
            a.VarianceThresholdPct,
            totalVarianceQty = a.TotalVarianceQty != 0 ? a.TotalVarianceQty : a.Lines.Sum(l => l.QtyActual - l.QtyInit),
            totalVarianceValue = a.TotalVarianceValue != 0 ? a.TotalVarianceValue : a.Lines.Sum(l => (l.QtyActual - l.QtyInit) * (l.UpAudit > 0 ? l.UpAudit : (l.Product?.CostPrice ?? 0m))),
            lineCount = a.Lines.Count,
            a.CountedAt,
            a.CountedBy,
            a.ApprovedVarianceAt,
            a.ApprovedVarianceBy,
            a.VarianceNote,
            a.PostedInDocCode,
            a.PostedOutDocCode,
            a.CreatedAt,
            a.CreatedBy,
            lines = a.Lines.Select(l => new
            {
                l.Id,
                l.ProductId,
                productCode = l.Product?.Code ?? "",
                productName = l.Product?.Name ?? "",
                l.QtyInit,
                l.QtyActual,
                diffQty = l.QtyActual - l.QtyInit,
                upAudit = l.UpAudit > 0 ? l.UpAudit : (l.Product?.CostPrice ?? 0m),
                varianceValue = (l.QtyActual - l.QtyInit) * (l.UpAudit > 0 ? l.UpAudit : (l.Product?.CostPrice ?? 0m)),
                l.InventoryAction,
                l.Remark
            })
        }).ToList();
    }

    public async Task<BizOpResult> SubmitCycleCountAsync(int auditId, SubmitCycleCountReq req, string actor)
    {
        var audit = await db.InvAudits.Include(a => a.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.");
        if (audit.CycleStatus is "Approved" or "Adjusted" || audit.Status == InvFormStatus.Finish)
            return new(false, $"Phiếu kiểm kê {audit.Code} đang ở bước {audit.CycleStatus}, không thể nhập lại số đếm.");

        foreach (var c in req.Counts ?? [])
        {
            var line = audit.Lines.FirstOrDefault(l =>
                (c.LineId > 0 && l.Id == c.LineId) || (c.ProductId > 0 && l.ProductId == c.ProductId));
            if (line == null) continue;
            line.QtyActual = Math.Max(0m, c.QtyActual);
            var diff = line.QtyActual - line.QtyInit;
            line.InventoryAction = diff > 0 ? "IN" : diff < 0 ? "OUT" : "NORMAL";
            line.FlagAudit = true;
            if (!string.IsNullOrWhiteSpace(c.Remark)) line.Remark = c.Remark.Trim();
            line.LogLuAt = DateTime.UtcNow;
            line.LogLuBy = actor;
        }

        audit.TotalVarianceQty = audit.Lines.Sum(l => l.QtyActual - l.QtyInit);
        audit.TotalVarianceValue = audit.Lines.Sum(l => (l.QtyActual - l.QtyInit) * (l.UpAudit > 0 ? l.UpAudit : (l.Product?.CostPrice ?? 0m)));
        audit.CycleStatus = "Counted";
        audit.CountedAt = DateTime.UtcNow;
        audit.CountedBy = actor;
        if (!string.IsNullOrWhiteSpace(req.VarianceNote)) audit.VarianceNote = req.VarianceNote.Trim();
        await db.SaveChangesAsync();

        return new(true, $"Đã ghi nhận kết quả kiểm đếm {audit.Code} (Counted · Chênh lệch {audit.TotalVarianceQty:0.##}).");
    }

    public async Task<BizOpResult> ApproveCycleCountVarianceAsync(int auditId, string? varianceNote, string actor)
    {
        var audit = await db.InvAudits.Include(a => a.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.");
        if (!string.Equals(audit.CycleStatus, "Counted", StringComparison.OrdinalIgnoreCase))
            return new(false, $"Cần hoàn tất kiểm đếm (Counted) trước khi phê duyệt chênh lệch. Hiện tại: {audit.CycleStatus}.");

        if (audit.Status == InvFormStatus.Pending && w3 != null)
        {
            var apprRes = await w3.ApproveAuditAsync(auditId, actor);
            if (!apprRes.Ok) return apprRes;
        }

        audit = await db.InvAudits.Include(a => a.Lines).ThenInclude(l => l.Product).FirstAsync(a => a.Id == auditId);
        audit.CycleStatus = "Approved";
        audit.ApprovedVarianceAt = DateTime.UtcNow;
        audit.ApprovedVarianceBy = actor;
        if (!string.IsNullOrWhiteSpace(varianceNote)) audit.VarianceNote = varianceNote.Trim();
        await db.SaveChangesAsync();

        return new(true, $"Đã phê duyệt chênh lệch kiểm kê {audit.Code} (Approved). Sẵn sàng điều chỉnh tồn kho.");
    }

    public async Task<BizOpResult> AdjustCycleCountAsync(int auditId, string actor)
    {
        var audit = await db.InvAudits.FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null) return new(false, "Không tìm thấy phiếu kiểm kê.");
        if (!string.Equals(audit.CycleStatus, "Approved", StringComparison.OrdinalIgnoreCase))
            return new(false, $"Cần phê duyệt chênh lệch (Approved) trước khi điều chỉnh tồn kho. Hiện tại: {audit.CycleStatus}.");

        if (audit.Status != InvFormStatus.Finish && w3 != null)
        {
            var finRes = await w3.FinishAuditAsync(auditId, actor);
            if (!finRes.Ok) return finRes;
        }

        audit = await db.InvAudits.FirstAsync(a => a.Id == auditId);
        audit.CycleStatus = "Adjusted";
        audit.LogLuAt = DateTime.UtcNow;
        audit.LogLuBy = actor;
        await db.SaveChangesAsync();

        return new(true, $"Đã hạch toán điều chỉnh tồn kho cho phiếu kiểm kê {audit.Code} (Adjusted).");
    }

    public async Task<List<object>> ListPickWavesAsync(string? status, int? warehouseId)
    {
        var q = db.WmsPickWaves.AsNoTracking()
            .Include(w => w.Warehouse)
            .Include(w => w.Tasks).ThenInclude(t => t.Product)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(w => w.Status == status.Trim().ToUpperInvariant());
        if (warehouseId.HasValue) q = q.Where(w => w.WarehouseId == warehouseId.Value);

        var list = await q.AsNoTracking().OrderByDescending(w => w.CreatedAt).ToListAsync();
        return list.Select(w => (object)new
        {
            w.Id,
            w.WaveNo,
            w.WarehouseId,
            warehouseCode = w.Warehouse?.Code ?? "",
            warehouseName = w.Warehouse?.Name ?? "",
            w.Status,
            w.TotalOrders,
            w.TotalQty,
            w.PickedQty,
            w.PackedCartons,
            w.CarrierName,
            w.VehiclePlate,
            w.TrackingNo,
            w.PodSignedBy,
            w.PodAt,
            w.ReleasedAt,
            w.PackedAt,
            w.ShippedAt,
            w.CreatedAt,
            w.CreatedBy,
            w.Remark,
            tasks = w.Tasks.Select(t => new
            {
                t.Id,
                t.OrderNo,
                t.StockDocId,
                t.ProductId,
                productCode = t.Product?.Code ?? "",
                productName = t.Product?.Name ?? "",
                t.BinCode,
                t.ProductLotNo,
                t.ExpiredDate,
                t.QtyRequested,
                t.QtyPicked,
                t.CartonNo,
                t.SsccCode,
                t.Status,
                t.PickedAt,
                t.PickedBy
            })
        }).ToList();
    }

    public async Task<(bool ok, string msg, WmsPickWave? wave)> CreatePickWaveAsync(CreatePickWaveReq req, string actor)
    {
        if (req.WarehouseId <= 0 || req.Lines == null || req.Lines.Count == 0)
            return (false, "Cần chọn Kho xuất và ít nhất 1 dòng đơn hàng vào Wave.", null);

        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == req.WarehouseId);
        if (wh == null) return (false, "Không tìm thấy kho xuất.", null);

        var seq = await db.WmsPickWaves.CountAsync() + 1;
        var wave = new WmsPickWave
        {
            WaveNo = $"WAVE-{DateTime.UtcNow:yyMMdd}-{seq:D4}",
            WarehouseId = req.WarehouseId,
            Status = "DRAFT",
            CarrierName = req.CarrierName?.Trim(),
            Remark = req.Remark?.Trim(),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor
        };

        var orders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        decimal totalQty = 0m;
        foreach (var line in req.Lines.Where(l => l.ProductId > 0 && l.Qty > 0))
        {
            var ordNo = string.IsNullOrWhiteSpace(line.OrderNo) ? $"SO-{DateTime.UtcNow:yyMMdd}-{seq:D3}" : line.OrderNo.Trim();
            orders.Add(ordNo);
            var fefo = await PreviewFefoAsync(req.WarehouseId, line.ProductId, line.Qty);
            var pickedSlices = fefo.Slices.Where(s => s.AllocatedQty > 0).ToList();
            if (pickedSlices.Count > 0)
            {
                foreach (var sl in pickedSlices)
                {
                    wave.Tasks.Add(new WmsPickWaveTask
                    {
                        OrderNo = ordNo,
                        StockDocId = line.StockDocId,
                        ProductId = line.ProductId,
                        BinCode = sl.InvCode,
                        ProductLotNo = sl.ProductLotNo,
                        ExpiredDate = sl.ExpiredDate,
                        QtyRequested = sl.AllocatedQty,
                        Status = "PENDING"
                    });
                }
                if (fefo.ShortfallQty > 0)
                {
                    wave.Tasks.Add(new WmsPickWaveTask
                    {
                        OrderNo = ordNo,
                        StockDocId = line.StockDocId,
                        ProductId = line.ProductId,
                        BinCode = wh.Code,
                        ProductLotNo = "GENERAL",
                        QtyRequested = fefo.ShortfallQty,
                        Status = "PENDING"
                    });
                }
            }
            else
            {
                wave.Tasks.Add(new WmsPickWaveTask
                {
                    OrderNo = ordNo,
                    StockDocId = line.StockDocId,
                    ProductId = line.ProductId,
                    BinCode = wh.Code,
                    ProductLotNo = "GENERAL",
                    QtyRequested = line.Qty,
                    Status = "PENDING"
                });
            }
            totalQty += line.Qty;
        }

        if (wave.Tasks.Count == 0)
            return (false, "Không có dòng hàng hợp lệ để tạo Pick Wave.", null);

        wave.TotalOrders = orders.Count;
        wave.TotalQty = totalQty;
        db.WmsPickWaves.Add(wave);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo Wave soạn hàng {wave.WaveNo} ({wave.Tasks.Count} lộ trình Bin FEFO).", wave);
    }

    public async Task<BizOpResult> ReleasePickWaveAsync(int waveId, string actor)
    {
        var wave = await db.WmsPickWaves.FirstOrDefaultAsync(w => w.Id == waveId);
        if (wave == null) return new(false, "Không tìm thấy Pick Wave.");
        if (wave.Status != "DRAFT") return new(false, $"Wave đang ở trạng thái {wave.Status}.");
        wave.Status = "RELEASED";
        wave.ReleasedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return new(true, $"Đã phát hành Wave {wave.WaveNo} xuống thiết bị lấy hàng.");
    }

    public async Task<BizOpResult> PickWaveTaskAsync(int waveId, int taskId, decimal qtyPicked, string actor)
    {
        var wave = await db.WmsPickWaves.Include(w => w.Tasks).FirstOrDefaultAsync(w => w.Id == waveId);
        if (wave == null) return new(false, "Không tìm thấy Pick Wave.");
        if (wave.Status is "PACKED" or "SHIPPED" or "DELIVERED")
            return new(false, $"Wave {wave.WaveNo} đã chuyển sang {wave.Status}.");

        var task = wave.Tasks.FirstOrDefault(t => t.Id == taskId);
        if (task == null) return new(false, "Không tìm thấy dòng lấy hàng trong Wave.");
        if (qtyPicked <= 0 || qtyPicked > task.QtyRequested)
            return new(false, $"Số lượng lấy ({qtyPicked:0.##}) phải trong khoảng (0, {task.QtyRequested:0.##}].");

        task.QtyPicked = qtyPicked;
        task.Status = "PICKED";
        task.PickedAt = DateTime.UtcNow;
        task.PickedBy = actor;
        wave.Status = "PICKING";
        wave.PickedQty = wave.Tasks.Sum(t => t.QtyPicked);
        await db.SaveChangesAsync();
        return new(true, $"Đã xác nhận lấy {qtyPicked:0.##} tại Bin {task.BinCode} (Lô {task.ProductLotNo}).");
    }

    public async Task<BizOpResult> PackPickWaveAsync(int waveId, string cartonNo, string? ssccCode, string actor)
    {
        var wave = await db.WmsPickWaves.Include(w => w.Tasks).FirstOrDefaultAsync(w => w.Id == waveId);
        if (wave == null) return new(false, "Không tìm thấy Pick Wave.");
        if (wave.Status is "SHIPPED" or "DELIVERED")
            return new(false, $"Wave {wave.WaveNo} đã giao vận ({wave.Status}).");

        var carton = string.IsNullOrWhiteSpace(cartonNo) ? $"CTN-{wave.WaveNo}-01" : cartonNo.Trim();
        var sscc = string.IsNullOrWhiteSpace(ssccCode) ? $"00893{DateTime.UtcNow:yyMMddHHmmss}" : ssccCode.Trim();
        foreach (var t in wave.Tasks)
        {
            if (t.QtyPicked <= 0) t.QtyPicked = t.QtyRequested;
            t.CartonNo = carton;
            t.SsccCode = sscc;
            t.Status = "PACKED";
        }
        wave.PickedQty = wave.Tasks.Sum(t => t.QtyPicked);
        wave.PackedCartons = Math.Max(1, wave.PackedCartons + 1);
        wave.Status = "PACKED";
        wave.PackedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return new(true, $"Đã đóng gói Wave {wave.WaveNo} vào thùng {carton} (SSCC {sscc}).");
    }

    public async Task<BizOpResult> ShipPickWaveAsync(int waveId, string carrierName, string? vehiclePlate, string? trackingNo, string actor)
    {
        return await ShipPickWaveAsync(waveId, new ShipWaveReq { CarrierName = carrierName, VehiclePlate = vehiclePlate, TrackingNo = trackingNo }, actor);
    }

    public async Task<BizOpResult> ShipPickWaveAsync(int waveId, ShipWaveReq req, string actor)
    {
        var wave = await db.WmsPickWaves.Include(w => w.Tasks).FirstOrDefaultAsync(w => w.Id == waveId);
        if (wave == null) return new(false, "Không tìm thấy Pick Wave.");
        if (wave.Status != "PACKED")
            return new(false, $"Cần đóng gói (PACKED) trước khi bàn giao ĐVVC. Hiện tại: {wave.Status}.");

        // Một transaction: sổ lô + StockDoc xuất kho + trạng thái Wave cùng commit/rollback
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;

        wave.CarrierName = string.IsNullOrWhiteSpace(req.CarrierName) ? (wave.CarrierName ?? "Viettel Post") : req.CarrierName.Trim();
        wave.VehiclePlate = req.VehiclePlate?.Trim();
        wave.TrackingNo = string.IsNullOrWhiteSpace(req.TrackingNo) ? $"TRK-{DateTime.UtcNow:yyMMddHHmm}" : req.TrackingNo.Trim();
        wave.Status = "SHIPPED";
        wave.ShippedAt = DateTime.UtcNow;

        // Trừ tồn kho lô theo đúng lộ trình Wave nếu lô tồn tại
        foreach (var t in wave.Tasks.Where(x => !string.IsNullOrWhiteSpace(x.ProductLotNo) && x.ProductLotNo != "GENERAL"))
        {
            var lot = await db.InvBalanceLots.FirstOrDefaultAsync(l =>
                l.WarehouseId == wave.WarehouseId && l.ProductId == t.ProductId && l.ProductLotNo == t.ProductLotNo);
            if (lot != null)
            {
                var qty = t.QtyPicked > 0 ? t.QtyPicked : t.QtyRequested;
                lot.QtyTotalOk = Math.Max(0m, lot.QtyTotalOk - qty);
                lot.QtyBlockOk = Math.Max(0m, lot.QtyBlockOk - Math.Min(lot.QtyBlockOk, qty));
                lot.QtyAvailOk = Math.Max(0m, lot.QtyTotalOk - lot.QtyBlockOk);
                lot.UpdatedAt = DateTime.UtcNow;
                lot.LogLuBy = actor;
            }
        }

        // Ghi StockDoc xuất kho tương ứng (sổ cái tồn) cùng transaction với sổ lô
        // (Task đã gắn StockDocId có phiếu riêng → bỏ qua để tránh trừ đôi sổ cái)
        var agg = wave.Tasks
            .Where(t => t.StockDocId == null)
            .GroupBy(t => t.ProductId)
            .Select(g => (productId: g.Key,
                          qty: (int)Math.Round(g.Sum(t => t.QtyPicked > 0 ? t.QtyPicked : t.QtyRequested), MidpointRounding.AwayFromZero)))
            .Where(x => x.qty > 0)
            .ToList();
        if (agg.Count > 0)
        {
            var prodIds = agg.Select(a => a.productId).ToList();
            var costMap = await db.Products.Where(p => prodIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.CostPrice);
            var docLines = agg.Select(a => (a.productId, a.qty, costMap.GetValueOrDefault(a.productId), (string?)null)).ToList();
            var outId = await wms.CreateDocAsync(new StockDoc
            {
                Type = DocType.Out, FromWarehouseId = wave.WarehouseId, InvType = "PICKWAVE",
                RefType = "PICKWAVE", RefNo = wave.WaveNo, RefNoSys = wave.WaveNo,
                Note = $"Xuất kho theo Pick Wave {wave.WaveNo} (ĐVVC {wave.CarrierName}, vận đơn {wave.TrackingNo})",
                CreatedBy = actor, ApprovedBy = actor, Date = DateTime.Now
            }, docLines);
            var (okPost, postMsg) = await wms.PostDocAsync(outId);
            if (!okPost) return new(false, $"Không thể ghi sổ xuất kho cho Wave {wave.WaveNo}: {postMsg}");
        }

        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return new(true, $"Đã bàn giao vận chuyển Wave {wave.WaveNo} (Mã vận đơn {wave.TrackingNo}).");
    }

    public async Task<BizOpResult> DeliverPickWaveAsync(int waveId, string podSignedBy, string actor)
    {
        var wave = await db.WmsPickWaves.FirstOrDefaultAsync(w => w.Id == waveId);
        if (wave == null) return new(false, "Không tìm thấy Pick Wave.");
        if (wave.Status != "SHIPPED")
            return new(false, $"Cần xuất giao vận (SHIPPED) trước khi xác nhận POD. Hiện tại: {wave.Status}.");

        wave.PodSignedBy = string.IsNullOrWhiteSpace(podSignedBy) ? "Người nhận đại lý" : podSignedBy.Trim();
        wave.PodAt = DateTime.UtcNow;
        wave.Status = "DELIVERED";
        await db.SaveChangesAsync();
        return new(true, $"Đã xác nhận giao hàng thành công (POD: {wave.PodSignedBy}) cho Wave {wave.WaveNo}.");
    }

    public async Task<AgingTurnoverBiSummary> GetAgingTurnoverBiAsync(int? warehouseId, string? q)
    {
        var balances = await wms.BalancesAsync(warehouseId);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            balances = balances.Where(b =>
                b.ProductCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.ProductName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.Warehouse.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var today = DateTime.Today;
        var since90d = today.AddDays(-90);

        var lastInList = await db.DocLines.AsNoTracking()
            .Where(l => l.Doc != null && l.Doc.Status == DocStatus.Posted && l.Doc.Type == DocType.In && l.Doc.ToWarehouseId != null)
            .GroupBy(l => new { WhId = l.Doc!.ToWarehouseId!.Value, l.ProductId })
            .Select(g => new { g.Key.WhId, g.Key.ProductId, LastDate = g.Max(x => x.Doc!.ApprovedAt ?? x.Doc!.Date) })
            .ToListAsync();
        var lastInMap = lastInList.ToDictionary(x => (x.WhId, x.ProductId), x => x.LastDate);

        var out90List = await db.DocLines.AsNoTracking()
            .Where(l => l.Doc != null && l.Doc.Status == DocStatus.Posted && l.Doc.Type == DocType.Out
                && l.Doc.FromWarehouseId != null && (l.Doc.ApprovedAt ?? l.Doc.Date) >= since90d)
            .GroupBy(l => new { WhId = l.Doc!.FromWarehouseId!.Value, l.ProductId })
            .Select(g => new { g.Key.WhId, g.Key.ProductId, Qty = g.Sum(x => x.Quantity) })
            .ToListAsync();
        var out90Map = out90List.ToDictionary(x => (x.WhId, x.ProductId), x => x.Qty);

        var lotsList = await db.InvBalanceLots.AsNoTracking()
            .Where(l => l.QtyTotalOk > 0 && l.ExpiredDate != null)
            .GroupBy(l => new { l.WarehouseId, l.ProductId })
            .Select(g => new { g.Key.WarehouseId, g.Key.ProductId, MinExp = g.Min(x => x.ExpiredDate) })
            .ToListAsync();
        var lotExpMap = lotsList.ToDictionary(x => (x.WarehouseId, x.ProductId), x => x.MinExp);

        var rawRows = new List<AgingTurnoverBiRow>(balances.Count);
        foreach (var b in balances)
        {
            var key = (b.WarehouseId, b.ProductId);
            DateTime? lastIn = lastInMap.TryGetValue(key, out var dt) ? dt : null;
            var ageDays = lastIn.HasValue ? Math.Max(0, (int)(today - lastIn.Value.Date).TotalDays) : 30;
            var agingBucket = ageDays <= 30 ? "0-30 ngày" : ageDays <= 60 ? "31-60 ngày" : ageDays <= 90 ? "61-90 ngày" : ">90 ngày";

            DateTime? minExp = lotExpMap.TryGetValue(key, out var exp) ? exp : null;
            int? daysToExp = minExp.HasValue ? (int)(minExp.Value.Date - today).TotalDays : null;
            var expBucket = !daysToExp.HasValue ? "Không HSD"
                : daysToExp.Value <= 0 ? "Đã hết hạn"
                : daysToExp.Value <= 30 ? "<=30 ngày"
                : daysToExp.Value <= 60 ? "31-60 ngày"
                : ">60 ngày";

            out90Map.TryGetValue(key, out var out90);
            var cogs90 = out90 * b.CostPrice;
            var annualCogs = cogs90 * (365m / 90m);
            var turnover = b.Value > 0 ? Math.Round(annualCogs / b.Value, 2) : 0m;
            var dio = turnover > 0 ? Math.Round(365m / turnover, 1) : 999m;

            rawRows.Add(new AgingTurnoverBiRow(
                b.WarehouseId, b.Warehouse, b.ProductId, b.ProductCode, b.ProductName, b.Uom,
                b.Qty, b.CostPrice, b.Value, lastIn, ageDays, agingBucket,
                minExp, daysToExp, expBucket, out90, cogs90, turnover, dio, "C"));
        }

        // Phân loại ABC theo Giá trị tồn + COGS
        var totalMetric = rawRows.Sum(r => r.StockValue + r.Cogs90d);
        var sorted = rawRows.OrderByDescending(r => r.StockValue + r.Cogs90d).ToList();
        var items = new List<AgingTurnoverBiRow>(sorted.Count);
        decimal cum = 0m;
        foreach (var r in sorted)
        {
            cum += r.StockValue + r.Cogs90d;
            var ratio = totalMetric > 0 ? cum / totalMetric : 1m;
            var abc = ratio <= 0.80m ? "A" : ratio <= 0.95m ? "B" : "C";
            items.Add(r with { AbcClass = abc });
        }

        var totalVal = items.Sum(x => x.StockValue);
        var totalCogs = items.Sum(x => x.Cogs90d);
        var avgTurn = totalVal > 0 ? Math.Round((totalCogs * (365m / 90m)) / totalVal, 2) : 0m;
        var avgDio = avgTurn > 0 ? Math.Round(365m / avgTurn, 1) : 0m;
        var expSoon = items.Count(x => x.DaysToExpiry.HasValue && x.DaysToExpiry.Value <= 60);
        var deadStock = items.Count(x => x.OutboundQty90d == 0 && x.StockAgeDays >= 60);

        return new AgingTurnoverBiSummary(
            items.Count, items.Sum(x => x.OnHandQty), totalVal, totalCogs,
            avgTurn, avgDio, expSoon, deadStock, items);
    }
}
