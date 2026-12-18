using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// DTO & FILTER MODELS — WAVE 6 (12 MÀN HÌNH 1:1 SKYCIC)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class OutFgSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvOutFgNo { get; set; }
    public InvFormStatus? Status { get; set; }
    public string? FormOutType { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class OutFgSaveInput
{
    public string? Code { get; set; }
    public string? Mst { get; set; }
    public string? FormOutType { get; set; }
    public string? InvOutType { get; set; }
    public string? InvCode { get; set; }
    public string? PmType { get; set; }
    public int? WarehouseId { get; set; }
    public string? InvFOutType { get; set; }
    public string? PlateNo { get; set; }
    public string? MoocNo { get; set; }
    public string? DriverName { get; set; }
    public string? DriverPhoneNo { get; set; }
    public string? AgentCode { get; set; }
    public string? CustomerName { get; set; }
    public string? Remark { get; set; }
    public List<OutFgLineInput>? Lines { get; set; }
}

public sealed class OutFgLineInput
{
    public int? ProductId { get; set; }
    public string? PartCode { get; set; }
    public string? PartName { get; set; }
    public decimal Qty { get; set; }
    public string? Remark { get; set; }
}

public sealed class OrdOrderSoSearchFilter
{
    public string? OrderNo { get; set; }
    public string? CustomerName { get; set; }
    public string? Vin { get; set; }
    public string? OrderType { get; set; }
    public DateTime? ApprDTimeFrom { get; set; }
    public DateTime? ApprDTimeTo { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class SerRoSearchFilter
{
    public string? RoNo { get; set; }
    public string? PlateNo { get; set; }
    public string? CustomerName { get; set; }
    public string? Vin { get; set; }
    public string? RoStatus { get; set; }
    public DateTime? CheckInDTimeFrom { get; set; }
    public DateTime? CheckInDTimeTo { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class SerRoSaveInput
{
    public string? RoNo { get; set; }
    public string? RoNoSys { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerAddress { get; set; }
    public string? PlateNo { get; set; }
    public string? Vin { get; set; }
    public string? ColorCode { get; set; }
    public string? BrandCode { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? ProductGrpName { get; set; }
    public string? ProductCode { get; set; }
    public string? EngineNo { get; set; }
    public decimal? Km { get; set; }
    public string? CreateName { get; set; }
    public string? CheckInBy { get; set; }
    public string? RoStatus { get; set; }
    public string? RepairStatus { get; set; }
    public bool? FlagStop { get; set; }
    public bool? FlagRoRepair { get; set; }
    public DateTime? CheckInDTimeUTC { get; set; }
    public DateTime? AppDTimeUTC { get; set; }
    public DateTime? PlanedDeliveryDTimeUTC { get; set; }
    public DateTime? ActualDeliveryDTimeUTC { get; set; }
    public string? Remark { get; set; }
    public decimal? TotalValPart { get; set; }
    public decimal? TotalValService { get; set; }
    public decimal? TotalValRo { get; set; }
}

public sealed class NotifyMatrixVm
{
    public List<string> MstList { get; set; } = [];
    public string? SelectedMst { get; set; }
    public string? Email { get; set; }
    public List<MstManageNotify> Users { get; set; } = [];
    public List<MstNotifyType> NotifyTypes { get; set; } = [];
    public List<MapUserInNotifyType> Mappings { get; set; } = [];
}

public sealed class MapNotifyCellInput
{
    public string UserCode { get; set; } = "";
    public string NotifyType { get; set; } = "";
    public bool FlagNotify { get; set; }
}

public sealed class BrandSearchFilter
{
    public string? BrandCode { get; set; }
    public string? BrandName { get; set; }
    public bool? FlagActive { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class MstBrandInput
{
    public string BrandCode { get; set; } = "";
    public string? BrandName { get; set; }
    public string? NetworkId { get; set; }
    public string? NetworkBrandCode { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class RptBalanceFilter
{
    public int? WarehouseId { get; set; }
    public string? InvCode { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductGrpCode { get; set; }
    public DateTime? ReportDateUtc { get; set; }
    public string FlagViewIncode { get; set; } = "1"; // "1": gom theo kho; "0": tách theo vị trí
    public string? Q { get; set; }
}

public sealed record RptBalanceRow(
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    string ListInvCode,
    string ListLocationCode,
    decimal QtyTotalOk,
    decimal QtyAvailOk,
    decimal QtyBlockOk,
    decimal TotalValInv,
    decimal UpInv,
    int StorageDay,
    DateTime? DayInLatest,
    bool FlagLot,
    bool FlagSerial);

public sealed record RptBalanceResult(
    DateTime ReportDate,
    string FlagViewIncode,
    decimal SumTotalValInv,
    List<RptBalanceRow> Rows);

public sealed record RptBalanceExtendRow(
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    string ListInvCode,
    decimal QtyTotalOk,
    decimal QtyBlockOk,
    decimal QtyAvailOk,
    decimal QtyBackOrder,
    decimal QtyStockExt,
    int QtyMinSt,
    int QtyMaxSt,
    bool FlagLot,
    bool FlagSerial);

public sealed record RptMapDeliveryRow(
    string AreaCode,
    string CustomerCode,
    string CustomerName,
    string IfInvOutNo,
    string IfInvOutStatus,
    DateTime CreatedAt,
    int ProductId,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    Dictionary<string, decimal> QtyByDate,
    HashSet<string> DelayDates);

public sealed record RptMapDeliveryResult(
    DateTime DateFrom,
    DateTime DateTo,
    DateTime Today,
    List<DateTime> Dates,
    List<RptMapDeliveryRow> Rows);

public sealed record ComboLocationStock(string InvCode, decimal QtyTotalOk);

public sealed record PrdBomUiRow(
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    decimal QtyInOneCombo,
    decimal QtyInCombo,
    decimal UpSell,
    decimal QtyTotalOkMax,
    string InvCodeMax,
    List<ComboLocationStock> Locations);

public sealed class BomPickLine
{
    public int ProductId { get; set; }
    public string? InvCodeOutActual { get; set; }
    public decimal Qty { get; set; }
}

public sealed record InvOutComboApprRow(
    int LineId,
    int ProductId,
    string ProductCode,
    string ProductCodeUser,
    string ProductName,
    string UnitCode,
    decimal QtyInv,
    decimal Qty,
    string InvCodeOutActual,
    decimal UpOut,
    string ProductCodeRoot);

public interface IWave6Service
{
    // 1. InvF_InventoryOutFG/Approve
    Task<PagedResult<InvOutFg>> SearchOutFgsPagedAsync(OutFgSearchFilter filter);
    Task<InvOutFg?> GetOutFgAsync(int id);
    Task<InvOutFg> SaveOutFgAsync(int id, OutFgSaveInput input, bool isPartialUpdate, string actor);
    Task<BizOpResult> ApproveOutFgAsync(int id, int[]? selectedLineIds, string actor);

    // 2. InvF_InventoryIn/AuthenticationInformation
    Task<List<InvInQr>> ParseAndAddQrAsync(int docId, int productId, string rawScanText, string? boxNo, string? canNo,
        string? productLotNo, string? shiftInCode, string? userKcs, string actor);

    // 3. InvF_InventoryOut/BindData_Ord_OrderSO
    Task<PagedResult<SalesOrder>> SearchOrdOrderSoPagedAsync(OrdOrderSoSearchFilter filter);
    Task<BizOpResult> LinkOrderSoToInvOutAsync(int docId, string orderNo, string actor);

    // 4. InvF_InventoryOut/BindData_Ser_RO
    Task<PagedResult<SerRo>> SearchSerRoPagedAsync(SerRoSearchFilter filter);
    Task<SerRo?> GetSerRoAsync(int id);
    Task<SerRo> SaveSerRoAsync(int id, SerRoSaveInput input, bool isPartialUpdate, string actor);
    Task<BizOpResult> LinkSerRoToInvOutAsync(int docId, string roNo, string actor);

    // 5. InvFInvAudit/BindDataInvF_InvAudit (Batch actions)
    Task<BizOpResult> BatchAuditActionAsync(int[] ids, string op, string actor);

    // 6. Map_UserInNotifyType/BindDataMap_UserInNotifyType
    Task<NotifyMatrixVm> GetNotifyMatrixAsync(string? mst, string? email);
    Task<BizOpResult> SaveNotifyMatrixAsync(List<MapNotifyCellInput> cells, List<string>? visibleUserCodes, string actor);

    // 7. MstBrand/BindDataMstBrand
    Task<PagedResult<MstBrand>> SearchBrandsPagedAsync(BrandSearchFilter filter);
    Task<MstBrand?> GetBrandByCodeAsync(string brandCode);
    Task<MstBrand> SaveBrandAsync(MstBrandInput input, bool isNew, bool isPartialUpdate, string actor);
    Task<BizOpResult> DeleteMultiBrandsAsync(List<string> brandCodes, string actor);

    // 8. Report/BindDataRpt_Inv_InventoryBalance
    Task<RptBalanceResult> GetInventoryBalanceReportAsync(RptBalanceFilter filter);

    // 9. Report/BindDataRpt_Inv_InventoryBalance_Extend
    Task<List<RptBalanceExtendRow>> GetInventoryBalanceExtendReportAsync(RptBalanceFilter filter);

    // 10. Report/BindDataRpt_MapDeliveryOrder_ByInvFIOut
    Task<RptMapDeliveryResult> GetMapDeliveryOrderReportAsync(DateTime dateFrom, DateTime dateTo);

    // 11. InvFInventoryReturnSup/Combo
    Task<List<PrdBomUiRow>> GetBomComboAsync(string productCode, int? warehouseId, decimal qtyCombo);
    Task<BizOpResult> ApplyBomComboToReturnSupAsync(int returnSupId, string comboProductCode, decimal qtyCombo, List<BomPickLine>? picks, string actor);

    // 12. InvF_InventoryOut/ComboAppr
    Task<(StockDoc? Doc, List<InvOutComboApprRow> Rows)> GetInvOutComboApprAsync(int docId, string? productCode);
}

public class Wave6Service(AppDbContext db, IWave3Service w3, IWave4Service w4, IWave5Service w5, IInvOperationsService inv) : IWave6Service
{
    private static bool IsAscii(string s) => s.All(c => c < 128);

    // ═══════════════════════════════════════════════════════════
    // 1. InvF_InventoryOutFG/Approve.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<InvOutFg>> SearchOutFgsPagedAsync(OutFgSearchFilter f)
    {
        var query = db.InvOutFgs
            .Include(x => x.Warehouse)
            .Include(x => x.Lines).ThenInclude(l => l.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IfInvOutFgNo))
        {
            var code = f.IfInvOutFgNo.Trim();
            query = query.Where(x => x.Code == code);
        }
        if (f.Status.HasValue)
            query = query.Where(x => x.Status == f.Status.Value);
        if (!string.IsNullOrWhiteSpace(f.FormOutType))
        {
            var fot = f.FormOutType.Trim();
            query = query.Where(x => x.FormOutType == fot);
        }

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(x => EF.Functions.Like(x.Code, pat)
                || (x.CustomerName != null && EF.Functions.Like(x.CustomerName, pat))
                || (x.PlateNo != null && EF.Functions.Like(x.PlateNo, pat))
                || (x.Remark != null && EF.Functions.Like(x.Remark, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(x => x.Code.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (x.CustomerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (x.PlateNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (x.Remark?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<InvOutFg>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public Task<InvOutFg?> GetOutFgAsync(int id) =>
        db.InvOutFgs
            .Include(x => x.Warehouse)
            .Include(x => x.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<InvOutFg> SaveOutFgAsync(int id, OutFgSaveInput input, bool isPartialUpdate, string actor)
    {
        var now = DateTime.Now;
        InvOutFg entity;
        if (id > 0)
        {
            entity = await db.InvOutFgs.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryOutFG_CheckDB_InvInFGNoNotFound",
                    "Không tìm thấy phiếu xuất kho thành phẩm.");
            if (entity.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvalidStatus",
                    $"Chỉ cập nhật phiếu xuất thành phẩm khi PENDING (hiện tại: {entity.SkycicStatus}).");

            if (!isPartialUpdate || input.Mst != null) entity.Mst = input.Mst?.Trim();
            if (!isPartialUpdate || input.FormOutType != null) entity.FormOutType = input.FormOutType?.Trim();
            if (!isPartialUpdate || input.InvOutType != null) entity.InvOutType = input.InvOutType?.Trim();
            if (!isPartialUpdate || input.InvCode != null) entity.InvCode = input.InvCode?.Trim();
            if (!isPartialUpdate || input.PmType != null) entity.PmType = input.PmType?.Trim();
            if (!isPartialUpdate || input.WarehouseId.HasValue) entity.WarehouseId = input.WarehouseId;
            if (!isPartialUpdate || input.InvFOutType != null) entity.InvFOutType = input.InvFOutType?.Trim();
            if (!isPartialUpdate || input.PlateNo != null) entity.PlateNo = input.PlateNo?.Trim();
            if (!isPartialUpdate || input.MoocNo != null) entity.MoocNo = input.MoocNo?.Trim();
            if (!isPartialUpdate || input.DriverName != null) entity.DriverName = input.DriverName?.Trim();
            if (!isPartialUpdate || input.DriverPhoneNo != null) entity.DriverPhoneNo = input.DriverPhoneNo?.Trim();
            if (!isPartialUpdate || input.AgentCode != null) entity.AgentCode = input.AgentCode?.Trim();
            if (!isPartialUpdate || input.CustomerName != null) entity.CustomerName = input.CustomerName?.Trim();
            if (!isPartialUpdate || input.Remark != null) entity.Remark = input.Remark?.Trim();
            entity.UpdatedAt = now; entity.UpdatedBy = actor;
            entity.LogLuAt = now; entity.LogLuBy = actor;
        }
        else
        {
            var code = string.IsNullOrWhiteSpace(input.Code)
                ? $"PXTP{now:yyMMdd}-{await db.InvOutFgs.CountAsync() + 1:000}"
                : input.Code.Trim();
            if (await db.InvOutFgs.AnyAsync(x => x.Code == code))
                throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvalidIF_InvOutFGNo",
                    $"Số phiếu xuất thành phẩm '{code}' đã tồn tại.");

            entity = new InvOutFg
            {
                Code = code,
                Mst = input.Mst?.Trim() ?? "0100100100",
                FormOutType = input.FormOutType?.Trim() ?? "KHONG_MAVACH",
                InvOutType = input.InvOutType?.Trim() ?? "XUAT_TP_BAN",
                InvCode = input.InvCode?.Trim(),
                PmType = input.PmType?.Trim(),
                WarehouseId = input.WarehouseId,
                InvFOutType = input.InvFOutType?.Trim(),
                PlateNo = input.PlateNo?.Trim(),
                MoocNo = input.MoocNo?.Trim(),
                DriverName = input.DriverName?.Trim(),
                DriverPhoneNo = input.DriverPhoneNo?.Trim(),
                AgentCode = input.AgentCode?.Trim(),
                CustomerName = input.CustomerName?.Trim(),
                Remark = input.Remark?.Trim(),
                Status = InvFormStatus.Pending,
                CreatedAt = now,
                CreatedBy = actor,
                LogLuAt = now,
                LogLuBy = actor
            };
            db.InvOutFgs.Add(entity);
        }

        if (input.Lines != null)
        {
            if (input.Lines.Count == 0 && !isPartialUpdate)
                throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvFInventoryOutFGDtlTblNotFound",
                    "Danh sách sản phẩm xuất thành phẩm không được trống.");
            if (id > 0)
            {
                db.InvOutFgLines.RemoveRange(entity.Lines);
                entity.Lines.Clear();
            }
            foreach (var l in input.Lines)
            {
                if (string.IsNullOrWhiteSpace(l.PartCode) || l.Qty <= 0)
                    throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvFInventoryOutFGDtlTblInvalid",
                        "Mã sản phẩm không được trống và số lượng phải > 0.");
                var partCode = l.PartCode.Trim();
                var prod = l.ProductId.HasValue && l.ProductId > 0
                    ? await db.Products.FirstOrDefaultAsync(p => p.Id == l.ProductId.Value)
                    : await db.Products.FirstOrDefaultAsync(p => p.Code == partCode);
                entity.Lines.Add(new InvOutFgLine
                {
                    ProductId = prod?.Id,
                    PartCode = partCode,
                    PartName = string.IsNullOrWhiteSpace(l.PartName) ? prod?.Name : l.PartName.Trim(),
                    Qty = l.Qty,
                    StatusDtl = "PENDING",
                    Remark = l.Remark?.Trim(),
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        return (await GetOutFgAsync(entity.Id))!;
    }

    public async Task<BizOpResult> ApproveOutFgAsync(int id, int[]? selectedLineIds, string actor)
    {
        var doc = await db.InvOutFgs.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu xuất kho thành phẩm.",
                "ErroriNOSInBrand.InvF_InventoryOutFG_CheckDB_InvInFGNoNotFound");
        if (doc.Status != InvFormStatus.Pending)
            return new(false, $"Chỉ duyệt phiếu xuất thành phẩm khi trạng thái là PENDING (hiện tại: {doc.SkycicStatus}).",
                "ErroriNOSInBrand.InvF_InventoryOutFG_CheckDB_StatusNotMatched");
        if (doc.Lines.Count == 0)
            return new(false, "Lưới sản phẩm phiếu xuất thành phẩm đang trống.",
                "ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvFInventoryOutFGDtlTblNotFound");
        if (selectedLineIds != null && selectedLineIds.Length == 0)
            return new(false, "Chưa chọn sản phẩm nào để duyệt.",
                "ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvFInventoryOutFGDtlTblNotFound");

        var now = DateTime.Now;
        var selectedSet = selectedLineIds != null ? selectedLineIds.ToHashSet() : null;
        int approvedLines = 0;
        var approvedList = new List<InvOutFgLine>();
        foreach (var l in doc.Lines)
        {
            if (selectedSet == null || selectedSet.Contains(l.Id))
            {
                l.StatusDtl = "APPROVE";
                approvedLines++;
                approvedList.Add(l);
            }
            l.LogLuAt = now; l.LogLuBy = actor;
        }
        if (approvedLines == 0)
            return new(false, "Chưa chọn sản phẩm hợp lệ thuộc phiếu để duyệt.",
                "ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvFInventoryOutFGDtlTblNotFound");

        // Sinh StockDoc xuất kho & ghi sổ tồn thật trong cùng 1 transaction với đổi trạng thái
        await using var tx = db.Database.IsRelational() && db.Database.CurrentTransaction == null
            ? await db.Database.BeginTransactionAsync() : null;
        if (doc.WarehouseId is { } fgWh)
        {
            var fgLines = new List<(int productId, int qty, decimal unitPrice, string? lot)>();
            foreach (var g in approvedList.Where(x => x.ProductId != null && x.Qty > 0).GroupBy(x => x.ProductId!.Value))
            {
                var cost = await db.Products.Where(p => p.Id == g.Key).Select(p => p.CostPrice).FirstOrDefaultAsync();
                fgLines.Add((g.Key, (int)Math.Round(g.Sum(x => x.Qty), MidpointRounding.AwayFromZero), cost, null));
            }
            if (fgLines.Count > 0)
            {
                // Kiểm tồn sổ cái (StockDoc đã ghi sổ) trước khi trừ — chặn âm tồn
                foreach (var fl in fgLines)
                {
                    var qIn = await db.DocLines.Where(l => l.ProductId == fl.productId && l.Doc.Status == DocStatus.Posted
                        && (l.Doc.Type == DocType.In || l.Doc.Type == DocType.Transfer) && l.Doc.ToWarehouseId == fgWh).SumAsync(l => (int?)l.Quantity) ?? 0;
                    var qOut = await db.DocLines.Where(l => l.ProductId == fl.productId && l.Doc.Status == DocStatus.Posted
                        && (l.Doc.Type == DocType.Out || l.Doc.Type == DocType.Transfer) && l.Doc.FromWarehouseId == fgWh).SumAsync(l => (int?)l.Quantity) ?? 0;
                    if (fl.qty > qIn - qOut)
                        return new(false, $"Không đủ tồn kho thành phẩm (SP #{fl.productId}): cần {fl.qty}, còn {qIn - qOut}.",
                            "ErroriNOSInBrand.InvF_InventoryOutFG_Approve");
                }
                var stockDoc = new StockDoc
                {
                    Code = $"XFG{now:yyMMdd}-{doc.Code}",
                    Type = DocType.Out, FromWarehouseId = fgWh, Status = DocStatus.Posted,
                    InvType = "OUTFG", RefType = "OUTFG", RefNo = doc.Code, RefNoSys = doc.Code,
                    PartnerName = doc.CustomerName, CustomerCode = doc.AgentCode,
                    Note = $"Xuất kho thành phẩm theo phiếu {doc.Code}",
                    CreatedBy = actor, ApprovedBy = actor, ApprovedAt = now, Date = now
                };
                foreach (var fl in fgLines)
                    stockDoc.Lines.Add(new StockDocLine
                    {
                        ProductId = fl.productId, Quantity = fl.qty, UnitPrice = fl.unitPrice, UpInv = fl.unitPrice,
                        StatusDtl = "APPROVE", LogLuAt = now, LogLuBy = actor
                    });
                db.Docs.Add(stockDoc);
            }
        }

        doc.Status = InvFormStatus.Approve;
        doc.ApprovedAt = now; doc.ApprovedBy = actor;
        doc.UpdatedAt = now; doc.UpdatedBy = actor;
        doc.LogLuAt = now; doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();
        return new(true, $"Duyệt phiếu xuất thành phẩm '{doc.Code}' thành công ({approvedLines} dòng).");
    }

    // ═══════════════════════════════════════════════════════════
    // 2. InvF_InventoryIn/AuthenticationInformation.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<List<InvInQr>> ParseAndAddQrAsync(int docId, int productId, string rawScanText,
        string? boxNo, string? canNo, string? productLotNo, string? shiftInCode, string? userKcs, string actor)
    {
        if (string.IsNullOrWhiteSpace(rawScanText))
            throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound",
                "Vui lòng nhập hoặc quét mã xác thực QR.");

        var lines = rawScanText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var added = new List<InvInQr>();
        foreach (var line in lines)
        {
            var qr = line;
            var bx = boxNo;
            var cn = canNo;
            var lotNo = productLotNo;
            var shift = shiftInCode;
            var kcs = userKcs;
            if (line.Contains('='))
            {
                var parts = line.Split([';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var p in parts)
                {
                    var kv = p.Split('=', 2);
                    if (kv.Length != 2) continue;
                    var k = kv[0].Trim().ToUpperInvariant();
                    var v = kv[1].Trim();
                    if (k is "QRCODE" or "QR") qr = v;
                    else if (k is "BOXNO" or "BOX") bx = v;
                    else if (k is "CANNO" or "CAN") cn = v;
                    else if (k is "PRODUCTLOTNO" or "LOT") lotNo = v;
                    else if (k is "SHIFTINCODE" or "SHIFT") shift = v;
                    else if (k is "USERKCS" or "KCS") kcs = v;
                }
                if (qr == line && parts.Length == 1)
                {
                    var sp = line.Split('=', 2);
                    if (sp.Length == 2) qr = sp[1].Trim();
                }
            }
            var item = await w5.AddInvInQrAsync(docId, new InvInQrInput
            {
                ProductId = productId,
                QrCode = qr,
                BoxNo = bx,
                CanNo = cn,
                ProductLotNo = lotNo,
                ShiftInCode = shift,
                UserKcs = kcs
            }, actor);
            added.Add(item);
        }
        return added;
    }

    // ═══════════════════════════════════════════════════════════
    // 3. InvF_InventoryOut/BindData_Ord_OrderSO.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<SalesOrder>> SearchOrdOrderSoPagedAsync(OrdOrderSoSearchFilter f)
    {
        var query = db.SalesOrders
            .Include(o => o.Warehouse)
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .Where(o => o.Status == InvFormStatus.Approve);

        if (!string.IsNullOrWhiteSpace(f.OrderNo) && IsAscii(f.OrderNo.Trim()))
        {
            var pat = $"%{f.OrderNo.Trim()}%";
            query = query.Where(o => EF.Functions.Like(o.OrderNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.OrderType))
        {
            var ot = f.OrderType.Trim();
            query = query.Where(o => o.OrderType == ot);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerName) && IsAscii(f.CustomerName.Trim()))
        {
            var pat = $"%{f.CustomerName.Trim()}%";
            query = query.Where(o => (o.CustomerName != null && EF.Functions.Like(o.CustomerName, pat))
                || (o.CustomerCode != null && EF.Functions.Like(o.CustomerCode, pat)));
        }
        if (!string.IsNullOrWhiteSpace(f.Vin) && IsAscii(f.Vin.Trim()))
        {
            var pat = $"%{f.Vin.Trim()}%";
            query = query.Where(o => o.OrderCF03 != null && EF.Functions.Like(o.OrderCF03, pat));
        }
        if (f.ApprDTimeFrom.HasValue)
            query = query.Where(o => (o.ApprDTimeUTC ?? o.OrderDate) >= f.ApprDTimeFrom.Value.Date);
        if (f.ApprDTimeTo.HasValue)
            query = query.Where(o => (o.ApprDTimeUTC ?? o.OrderDate) <= f.ApprDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(o => EF.Functions.Like(o.OrderNo, pat)
                || (o.CustomerCode != null && EF.Functions.Like(o.CustomerCode, pat))
                || (o.CustomerName != null && EF.Functions.Like(o.CustomerName, pat))
                || (o.OrderCF01 != null && EF.Functions.Like(o.OrderCF01, pat))
                || (o.OrderCF03 != null && EF.Functions.Like(o.OrderCF03, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(o => o.ApprDTimeUTC ?? o.OrderDate).ThenByDescending(o => o.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.OrderNo) && !IsAscii(f.OrderNo.Trim()))
            list = list.Where(o => o.OrderNo.Contains(f.OrderNo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(f.CustomerName) && !IsAscii(f.CustomerName.Trim()))
        {
            var cn = f.CustomerName.Trim();
            list = list.Where(o => (o.CustomerName?.Contains(cn, StringComparison.OrdinalIgnoreCase) ?? false)
                || (o.CustomerCode?.Contains(cn, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(f.Vin) && !IsAscii(f.Vin.Trim()))
            list = list.Where(o => o.OrderCF03?.Contains(f.Vin.Trim(), StringComparison.OrdinalIgnoreCase) ?? false).ToList();
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(o => o.OrderNo.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (o.CustomerCode?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (o.CustomerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (o.OrderCF01?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (o.OrderCF03?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<SalesOrder>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<BizOpResult> LinkOrderSoToInvOutAsync(int docId, string orderNo, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, "Chỉ gắn đơn hàng khi phiếu xuất đang PENDING.", "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched");
        var ord = await db.SalesOrders.FirstOrDefaultAsync(o => o.OrderNo == orderNo.Trim());
        if (ord == null)
            return new(false, $"Không tìm thấy đơn hàng '{orderNo}'.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys");

        doc.RefNo = ord.OrderNo;
        doc.RefNoSys = ord.OrderNoSys;
        doc.RefType = ord.OrderType;
        doc.OrderNo = ord.OrderNo;
        doc.OrderNoSys = ord.OrderNoSys;
        doc.OrderType = ord.OrderType;
        if (string.IsNullOrWhiteSpace(doc.CustomerCode)) doc.CustomerCode = ord.CustomerCode;
        if (string.IsNullOrWhiteSpace(doc.PartnerName)) doc.PartnerName = ord.CustomerName;
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã gắn đơn hàng '{ord.OrderNo}' vào phiếu xuất '{doc.Code}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // 4. InvF_InventoryOut/BindData_Ser_RO.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<SerRo>> SearchSerRoPagedAsync(SerRoSearchFilter f)
    {
        var query = db.SerRos.Where(r => r.FlagRoRepair && r.RoStatus != "CANCEL");

        if (!string.IsNullOrWhiteSpace(f.RoNo) && IsAscii(f.RoNo.Trim()))
        {
            var pat = $"%{f.RoNo.Trim()}%";
            query = query.Where(r => EF.Functions.Like(r.RoNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.RoStatus))
        {
            var st = f.RoStatus.Trim();
            query = query.Where(r => r.RoStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(f.PlateNo) && IsAscii(f.PlateNo.Trim()))
        {
            var pat = $"%{f.PlateNo.Trim()}%";
            query = query.Where(r => r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerName) && IsAscii(f.CustomerName.Trim()))
        {
            var pat = $"%{f.CustomerName.Trim()}%";
            query = query.Where(r => (r.CustomerName != null && EF.Functions.Like(r.CustomerName, pat))
                || (r.CustomerCode != null && EF.Functions.Like(r.CustomerCode, pat)));
        }
        if (!string.IsNullOrWhiteSpace(f.Vin) && IsAscii(f.Vin.Trim()))
        {
            var pat = $"%{f.Vin.Trim()}%";
            query = query.Where(r => r.Vin != null && EF.Functions.Like(r.Vin, pat));
        }
        if (f.CheckInDTimeFrom.HasValue)
            query = query.Where(r => (r.CheckInDTimeUTC ?? r.CreatedAt) >= f.CheckInDTimeFrom.Value.Date);
        if (f.CheckInDTimeTo.HasValue)
            query = query.Where(r => (r.CheckInDTimeUTC ?? r.CreatedAt) <= f.CheckInDTimeTo.Value.Date.AddDays(1).AddTicks(-1));

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(r => EF.Functions.Like(r.RoNo, pat)
                || (r.PlateNo != null && EF.Functions.Like(r.PlateNo, pat))
                || (r.Vin != null && EF.Functions.Like(r.Vin, pat))
                || (r.CustomerName != null && EF.Functions.Like(r.CustomerName, pat))
                || (r.ProductGrpName != null && EF.Functions.Like(r.ProductGrpName, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(r => r.CheckInDTimeUTC ?? r.CreatedAt).ThenByDescending(r => r.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.RoNo) && !IsAscii(f.RoNo.Trim()))
            list = list.Where(r => r.RoNo.Contains(f.RoNo.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(f.PlateNo) && !IsAscii(f.PlateNo.Trim()))
            list = list.Where(r => r.PlateNo?.Contains(f.PlateNo.Trim(), StringComparison.OrdinalIgnoreCase) ?? false).ToList();
        if (!string.IsNullOrWhiteSpace(f.CustomerName) && !IsAscii(f.CustomerName.Trim()))
            list = list.Where(r => r.CustomerName?.Contains(f.CustomerName.Trim(), StringComparison.OrdinalIgnoreCase) ?? false).ToList();
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(r => r.RoNo.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (r.PlateNo?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.Vin?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.CustomerName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.ProductGrpName?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<SerRo>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public Task<SerRo?> GetSerRoAsync(int id) => db.SerRos.FirstOrDefaultAsync(r => r.Id == id);

    public async Task<SerRo> SaveSerRoAsync(int id, SerRoSaveInput input, bool isPartialUpdate, string actor)
    {
        var now = DateTime.Now;
        SerRo entity;
        if (id > 0)
        {
            entity = await db.SerRos.FirstOrDefaultAsync(r => r.Id == id)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys", "Không tìm thấy lệnh sửa chữa (Ser_RO).");
            if (!isPartialUpdate || input.CustomerCodeSys != null) entity.CustomerCodeSys = input.CustomerCodeSys?.Trim();
            if (!isPartialUpdate || input.CustomerCode != null) entity.CustomerCode = input.CustomerCode?.Trim();
            if (!isPartialUpdate || input.CustomerName != null) entity.CustomerName = input.CustomerName?.Trim();
            if (!isPartialUpdate || input.CustomerPhoneNo != null) entity.CustomerPhoneNo = input.CustomerPhoneNo?.Trim();
            if (!isPartialUpdate || input.CustomerAddress != null) entity.CustomerAddress = input.CustomerAddress?.Trim();
            if (!isPartialUpdate || input.PlateNo != null) entity.PlateNo = input.PlateNo?.Trim();
            if (!isPartialUpdate || input.Vin != null) entity.Vin = input.Vin?.Trim();
            if (!isPartialUpdate || input.ColorCode != null) entity.ColorCode = input.ColorCode?.Trim();
            if (!isPartialUpdate || input.BrandCode != null) entity.BrandCode = input.BrandCode?.Trim();
            if (!isPartialUpdate || input.ProductGrpCode != null) entity.ProductGrpCode = input.ProductGrpCode?.Trim();
            if (!isPartialUpdate || input.ProductGrpName != null) entity.ProductGrpName = input.ProductGrpName?.Trim();
            if (!isPartialUpdate || input.ProductCode != null) entity.ProductCode = input.ProductCode?.Trim();
            if (!isPartialUpdate || input.EngineNo != null) entity.EngineNo = input.EngineNo?.Trim();
            if (!isPartialUpdate || input.Km.HasValue) entity.Km = input.Km ?? 0m;
            if (!isPartialUpdate || input.CreateName != null) entity.CreateName = input.CreateName?.Trim();
            if (!isPartialUpdate || input.CheckInBy != null) entity.CheckInBy = input.CheckInBy?.Trim();
            if (!isPartialUpdate || input.RoStatus != null) entity.RoStatus = string.IsNullOrWhiteSpace(input.RoStatus) ? entity.RoStatus : input.RoStatus.Trim();
            if (!isPartialUpdate || input.RepairStatus != null) entity.RepairStatus = input.RepairStatus?.Trim();
            if (!isPartialUpdate || input.FlagStop.HasValue) entity.FlagStop = input.FlagStop ?? entity.FlagStop;
            if (!isPartialUpdate || input.FlagRoRepair.HasValue) entity.FlagRoRepair = input.FlagRoRepair ?? entity.FlagRoRepair;
            if (!isPartialUpdate || input.CheckInDTimeUTC.HasValue) entity.CheckInDTimeUTC = input.CheckInDTimeUTC;
            if (!isPartialUpdate || input.AppDTimeUTC.HasValue) entity.AppDTimeUTC = input.AppDTimeUTC;
            if (!isPartialUpdate || input.PlanedDeliveryDTimeUTC.HasValue) entity.PlanedDeliveryDTimeUTC = input.PlanedDeliveryDTimeUTC;
            if (!isPartialUpdate || input.ActualDeliveryDTimeUTC.HasValue) entity.ActualDeliveryDTimeUTC = input.ActualDeliveryDTimeUTC;
            if (!isPartialUpdate || input.Remark != null) entity.Remark = input.Remark?.Trim();
            if (!isPartialUpdate || input.TotalValPart.HasValue) entity.TotalValPart = input.TotalValPart ?? 0m;
            if (!isPartialUpdate || input.TotalValService.HasValue) entity.TotalValService = input.TotalValService ?? 0m;
            if (!isPartialUpdate || input.TotalValRo.HasValue) entity.TotalValRo = input.TotalValRo ?? (entity.TotalValPart + entity.TotalValService);
            entity.UpdatedAt = now; entity.UpdatedBy = actor;
            entity.LogLuAt = now; entity.LogLuBy = actor;
        }
        else
        {
            var roNo = string.IsNullOrWhiteSpace(input.RoNo) ? $"RO-{now:yyMMddHHmm}" : input.RoNo.Trim();
            if (await db.SerRos.AnyAsync(r => r.RoNo == roNo))
                throw new SkycicBizException("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys", $"Số RO '{roNo}' đã tồn tại.");
            entity = new SerRo
            {
                RoNo = roNo,
                RoNoSys = string.IsNullOrWhiteSpace(input.RoNoSys) ? $"SYS-{roNo}" : input.RoNoSys.Trim(),
                CustomerCode = input.CustomerCode?.Trim(),
                CustomerCodeSys = string.IsNullOrWhiteSpace(input.CustomerCodeSys) ? input.CustomerCode?.Trim() : input.CustomerCodeSys.Trim(),
                CustomerName = input.CustomerName?.Trim(),
                CustomerPhoneNo = input.CustomerPhoneNo?.Trim(),
                CustomerAddress = input.CustomerAddress?.Trim(),
                PlateNo = input.PlateNo?.Trim(),
                Vin = input.Vin?.Trim(),
                ColorCode = input.ColorCode?.Trim(),
                BrandCode = input.BrandCode?.Trim() ?? "HYUNDAI",
                ProductGrpCode = input.ProductGrpCode?.Trim(),
                ProductGrpName = input.ProductGrpName?.Trim(),
                ProductCode = input.ProductCode?.Trim(),
                EngineNo = input.EngineNo?.Trim(),
                Km = input.Km ?? 0m,
                CreateName = input.CreateName?.Trim() ?? actor,
                CheckInBy = input.CheckInBy?.Trim() ?? actor,
                RoStatus = string.IsNullOrWhiteSpace(input.RoStatus) ? "INGARAGE" : input.RoStatus.Trim(),
                RepairStatus = input.RepairStatus?.Trim(),
                FlagStop = input.FlagStop ?? false,
                FlagRoRepair = input.FlagRoRepair ?? true,
                CheckInDTimeUTC = input.CheckInDTimeUTC ?? now,
                AppDTimeUTC = input.AppDTimeUTC,
                PlanedDeliveryDTimeUTC = input.PlanedDeliveryDTimeUTC,
                ActualDeliveryDTimeUTC = input.ActualDeliveryDTimeUTC,
                Remark = input.Remark?.Trim(),
                TotalValPart = input.TotalValPart ?? 0m,
                TotalValService = input.TotalValService ?? 0m,
                TotalValRo = input.TotalValRo ?? ((input.TotalValPart ?? 0m) + (input.TotalValService ?? 0m)),
                CreatedAt = now,
                CreatedBy = actor,
                LogLuAt = now,
                LogLuBy = actor
            };
            db.SerRos.Add(entity);
        }
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<BizOpResult> LinkSerRoToInvOutAsync(int docId, string roNo, string actor)
    {
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu xuất kho.", "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound");
        if (doc.Status != DocStatus.Draft)
            return new(false, "Chỉ gắn lệnh RO khi phiếu xuất đang PENDING.", "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched");
        var ro = await db.SerRos.FirstOrDefaultAsync(r => r.RoNo == roNo.Trim());
        if (ro == null)
            return new(false, $"Không tìm thấy lệnh RO '{roNo}'.", "ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys");

        doc.RefNo = ro.RoNo;
        doc.RefNoSys = ro.RoNoSys;
        doc.RefType = "RO";
        if (string.IsNullOrWhiteSpace(doc.CustomerCode)) doc.CustomerCode = ro.CustomerCode;
        if (string.IsNullOrWhiteSpace(doc.PartnerName)) doc.PartnerName = ro.CustomerName;
        if (string.IsNullOrWhiteSpace(doc.InvCfCode03)) doc.InvCfCode03 = ro.PlateNo;
        doc.UpdatedAt = DateTime.Now; doc.UpdatedBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã gắn lệnh RO '{ro.RoNo}' vào phiếu xuất '{doc.Code}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // 5. InvFInvAudit/BindDataInvF_InvAudit.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<BizOpResult> BatchAuditActionAsync(int[] ids, string op, string actor)
    {
        if (ids == null || ids.Length == 0)
            return new(false, "Chưa chọn phiếu kiểm kê nào.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");

        var okCount = 0;
        var errors = new List<string>();
        foreach (var id in ids.Distinct())
        {
            BizOpResult r = op.ToUpperInvariant() switch
            {
                "APPROVE" => await w3.ApproveAuditAsync(id, actor),
                "CANCEL" => await w3.CancelAuditAsync(id, actor),
                "FINISH" => await w3.FinishAuditAsync(id, actor),
                "DELETE" => await DeleteSingleAuditAsync(id),
                _ => new(false, $"Thao tác '{op}' không hợp lệ.", "ErridnInventory.InvF_InvAudit_SaveX_InvalidStatus")
            };
            if (r.Ok) okCount++;
            else errors.Add(r.Msg);
        }
        if (okCount == 0)
            return new(false, string.Join(" | ", errors), "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        var note = errors.Count > 0 ? $" (Bỏ qua {errors.Count} phiếu: {errors[0]})" : "";
        return new(true, $"Đã thực hiện '{op}' thành công trên {okCount}/{ids.Distinct().Count()} phiếu kiểm kê{note}.");
    }

    private async Task<BizOpResult> DeleteSingleAuditAsync(int id)
    {
        var aud = await db.InvAudits.Include(a => a.Lines).Include(a => a.Lots).Include(a => a.Serials)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (aud == null)
            return new(false, "Không tìm thấy phiếu kiểm kê.", "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound");
        if (aud.Status != InvFormStatus.Pending && aud.Status != InvFormStatus.Cancel)
            return new(false, $"Chỉ xóa phiếu kiểm kê ở trạng thái PENDING hoặc CANCEL ({aud.Code}).",
                "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched");
        db.InvAuditSerials.RemoveRange(aud.Serials);
        db.InvAuditLots.RemoveRange(aud.Lots);
        db.InvAuditLines.RemoveRange(aud.Lines);
        db.InvAudits.Remove(aud);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa phiếu kiểm kê {aud.Code}.");
    }

    // ═══════════════════════════════════════════════════════════
    // 6. Map_UserInNotifyType/BindDataMap_UserInNotifyType.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<NotifyMatrixVm> GetNotifyMatrixAsync(string? mst, string? email)
    {
        var allUsers = await db.MstManageNotifies.AsNoTracking().Where(u => u.FlagActive).OrderBy(u => u.UserCode).ToListAsync();
        var mstList = allUsers.Where(u => !string.IsNullOrWhiteSpace(u.Mst)).Select(u => u.Mst!).Distinct().OrderBy(x => x).ToList();

        var filteredUsers = allUsers.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            filteredUsers = filteredUsers.Where(u => u.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(email))
        {
            var e = email.Trim();
            filteredUsers = filteredUsers.Where(u =>
                u.UserCode.Contains(e, StringComparison.OrdinalIgnoreCase)
                || u.UserName.Contains(e, StringComparison.OrdinalIgnoreCase));
        }

        var users = filteredUsers.ToList();
        var types = await db.MstNotifyTypes.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
        var userCodes = users.Select(u => u.UserCode).ToHashSet();
        var maps = await db.MapUserInNotifyTypes.AsNoTracking().Where(m => userCodes.Contains(m.UserCode)).ToListAsync();

        return new NotifyMatrixVm
        {
            MstList = mstList,
            SelectedMst = mst,
            Email = email,
            Users = users,
            NotifyTypes = types,
            Mappings = maps
        };
    }

    public async Task<BizOpResult> SaveNotifyMatrixAsync(List<MapNotifyCellInput> cells, List<string>? visibleUserCodes, string actor)
    {
        var users = (await db.MstManageNotifies.Select(u => u.UserCode).ToListAsync()).ToHashSet();
        var types = await db.MstNotifyTypes.Select(t => t.NotifyType).ToListAsync();
        var typeSet = types.ToHashSet();

        // Anti-wipe ô đang ẩn & hỗ trợ uncheck-all:
        // - Nếu caller gửi danh sách cells (kể cả tất cả FlagNotify = false), chỉ cập nhật các (UserCode, NotifyType) nằm trong cells/visibleUserCodes.
        // - Các UserCode đang bị ẩn (không nằm trong visibleUserCodes và không có trong cells) được bảo toàn tuyệt đối!
        var cellMap = new Dictionary<(string u, string t), bool>();
        foreach (var c in cells ?? [])
        {
            if (string.IsNullOrWhiteSpace(c.UserCode) || string.IsNullOrWhiteSpace(c.NotifyType))
                return new(false, "Dữ liệu UserCode / NotifyType không hợp lệ.",
                    "ErridnInventory.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid");
            var u = c.UserCode.Trim();
            var t = c.NotifyType.Trim();
            if (!users.Contains(u))
                return new(false, $"Không tìm thấy người dùng '{u}'.",
                    "ErridnInventory.Map_UserInNotifyType_CheckDB_UserCodeNotFound");
            if (!typeSet.Contains(t))
                return new(false, $"Không tìm thấy loại thông báo '{t}'.",
                    "ErridnInventory.Mst_NotifyType_CheckDB_NotifyTypeFound");
            cellMap[(u, t)] = c.FlagNotify;
        }

        if (visibleUserCodes != null && visibleUserCodes.Count > 0)
        {
            foreach (var rawU in visibleUserCodes.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                var u = rawU.Trim();
                if (!users.Contains(u))
                    return new(false, $"Không tìm thấy người dùng '{u}'.",
                        "ErridnInventory.Map_UserInNotifyType_CheckDB_UserCodeNotFound");
                foreach (var t in types)
                {
                    if (!cellMap.ContainsKey((u, t)))
                        cellMap[(u, t)] = false; // Uncheck-all: ô hiển thị không tick => FlagNotify = false
                }
            }
        }

        if (cellMap.Count == 0)
            return new(false, "Chưa có dòng phân quyền thông báo nào để lưu.",
                "ErridnInventory.Map_UserInNotifyType_SaveX_Input_InvoiceTblNotFound");

        var targetUsers = cellMap.Keys.Select(k => k.u).Distinct().ToHashSet();
        var existing = await db.MapUserInNotifyTypes
            .Where(m => targetUsers.Contains(m.UserCode))
            .ToListAsync();
        var existingByKey = existing.ToDictionary(m => (m.UserCode, m.NotifyType));

        var now = DateTime.Now;
        foreach (var (key, flag) in cellMap)
        {
            if (existingByKey.TryGetValue(key, out var row))
            {
                row.FlagNotify = flag;
                row.LogLuAt = now;
                row.LogLuBy = actor;
            }
            else
            {
                db.MapUserInNotifyTypes.Add(new MapUserInNotifyType
                {
                    UserCode = key.u,
                    NotifyType = key.t,
                    FlagNotify = flag,
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }
        await db.SaveChangesAsync();
        return new(true, $"Phân quyền thông báo thành công ({cellMap.Count} ô cho {targetUsers.Count} người dùng).");
    }

    // ═══════════════════════════════════════════════════════════
    // 7. MstBrand/BindDataMstBrand.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<MstBrand>> SearchBrandsPagedAsync(BrandSearchFilter f)
    {
        var query = db.MstBrands.AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.BrandCode))
        {
            var bc = f.BrandCode.Trim();
            query = query.Where(b => b.BrandCode == bc);
        }
        if (f.FlagActive.HasValue)
            query = query.Where(b => b.FlagActive == f.FlagActive.Value);
        if (!string.IsNullOrWhiteSpace(f.BrandName) && IsAscii(f.BrandName.Trim()))
        {
            var pat = $"%{f.BrandName.Trim()}%";
            query = query.Where(b => EF.Functions.Like(b.BrandName, pat));
        }

        var qTrim = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qTrim) && IsAscii(qTrim))
        {
            var pat = $"%{qTrim}%";
            query = query.Where(b => EF.Functions.Like(b.BrandCode, pat)
                || EF.Functions.Like(b.BrandName, pat)
                || (b.Remark != null && EF.Functions.Like(b.Remark, pat)));
        }

        var list = await query.AsNoTracking().OrderBy(b => b.BrandCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.BrandName) && !IsAscii(f.BrandName.Trim()))
            list = list.Where(b => b.BrandName.Contains(f.BrandName.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(qTrim) && !IsAscii(qTrim))
        {
            list = list.Where(b => b.BrandCode.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || b.BrandName.Contains(qTrim, StringComparison.OrdinalIgnoreCase)
                || (b.Remark?.Contains(qTrim, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<MstBrand>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public Task<MstBrand?> GetBrandByCodeAsync(string brandCode)
    {
        var bc = brandCode.Trim();
        return db.MstBrands.FirstOrDefaultAsync(b => b.BrandCode == bc);
    }

    public async Task<MstBrand> SaveBrandAsync(MstBrandInput input, bool isNew, bool isPartialUpdate, string actor)
    {
        var now = DateTime.Now;
        var bc = input.BrandCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(bc))
            throw new SkycicBizException("ErridnInventory.Mst_Brand_Create_InvalidBrandCode", "Mã nhãn hiệu (BrandCode) không được để trống.");

        if (isNew)
        {
            if (string.IsNullOrWhiteSpace(input.BrandName))
                throw new SkycicBizException("ErridnInventory.Mst_Brand_Create_InvalidBrandName", "Tên nhãn hiệu (BrandName) không được để trống.");
            if (await db.MstBrands.AnyAsync(b => b.BrandCode == bc))
                throw new SkycicBizException("ErridnInventory.Mst_Brand_SaveX_Input_BrandTblInvalid", $"Mã nhãn hiệu '{bc}' đã tồn tại.");

            var b = new MstBrand
            {
                BrandCode = bc,
                BrandName = input.BrandName.Trim(),
                NetworkId = string.IsNullOrWhiteSpace(input.NetworkId) ? "MINI-WMS" : input.NetworkId.Trim(),
                NetworkBrandCode = string.IsNullOrWhiteSpace(input.NetworkBrandCode) ? bc : input.NetworkBrandCode.Trim(),
                Remark = input.Remark?.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLuAt = now,
                LogLuBy = actor
            };
            db.MstBrands.Add(b);
            await db.SaveChangesAsync();
            return b;
        }
        else
        {
            var existing = await db.MstBrands.FirstOrDefaultAsync(b => b.BrandCode == bc)
                ?? throw new SkycicBizException("ErridnInventory.Mst_Brand_SaveX_Input_BrandTblNotFound", $"Không tìm thấy nhãn hiệu '{bc}'.");
            if (input.BrandName != null)
            {
                if (string.IsNullOrWhiteSpace(input.BrandName))
                    throw new SkycicBizException("ErridnInventory.Mst_Brand_Update_InvalidBrandName", "Tên nhãn hiệu không được để trống.");
                existing.BrandName = input.BrandName.Trim();
            }
            if (!isPartialUpdate || input.NetworkId != null) existing.NetworkId = input.NetworkId?.Trim() ?? existing.NetworkId;
            if (!isPartialUpdate || input.NetworkBrandCode != null) existing.NetworkBrandCode = input.NetworkBrandCode?.Trim() ?? existing.NetworkBrandCode;
            if (!isPartialUpdate || input.Remark != null) existing.Remark = input.Remark?.Trim();
            if (!isPartialUpdate || input.FlagActive.HasValue) existing.FlagActive = input.FlagActive ?? existing.FlagActive;
            existing.LogLuAt = now;
            existing.LogLuBy = actor;
            await db.SaveChangesAsync();
            return existing;
        }
    }

    public async Task<BizOpResult> DeleteMultiBrandsAsync(List<string> brandCodes, string actor)
    {
        var codes = (brandCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct().ToList();
        if (codes.Count == 0)
            return new(false, "Chưa chọn nhãn hiệu nào để xóa.", "ErridnInventory.Mst_Brand_SaveX_Input_BrandTblNotFound");

        var rows = await db.MstBrands.Where(b => codes.Contains(b.BrandCode)).ToListAsync();
        if (rows.Count == 0)
            return new(false, "Không tìm thấy nhãn hiệu cần xóa.", "ErridnInventory.Mst_Brand_SaveX_Input_BrandTblNotFound");

        db.MstBrands.RemoveRange(rows);
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa {rows.Count} nhãn hiệu.");
    }

    // ═══════════════════════════════════════════════════════════
    // 8 & 9. Report/InventoryBalance & InventoryBalance_Extend
    // ═══════════════════════════════════════════════════════════

    public async Task<RptBalanceResult> GetInventoryBalanceReportAsync(RptBalanceFilter f)
    {
        var rptDate = (f.ReportDateUtc ?? DateTime.Now).Date.AddDays(1).AddTicks(-1);
        var whs = await db.Warehouses.ToDictionaryAsync(w => w.Id);
        int? filterWhId = f.WarehouseId;
        if (!filterWhId.HasValue && !string.IsNullOrWhiteSpace(f.InvCode))
        {
            var whByCode = whs.Values.FirstOrDefault(w => w.Code == f.InvCode.Trim());
            if (whByCode == null)
                throw new SkycicBizException("ErridnInventory.Rpt_Inv_InventoryBalance_Extend_Mst_InventoryNotFound",
                    $"Không tìm thấy kho '{f.InvCode}'.");
            filterWhId = whByCode.Id;
        }

        var prodQuery = db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.ProductCode))
        {
            var pc = f.ProductCode.Trim();
            prodQuery = prodQuery.Where(p => p.Code == pc || p.ProductCodeUser == pc);
        }
        if (!string.IsNullOrWhiteSpace(f.ProductGrpCode))
        {
            var grp = f.ProductGrpCode.Trim();
            prodQuery = prodQuery.Where(p => p.ProductGrpCode == grp || p.Category == grp);
        }
        var prods = await prodQuery.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var q = f.Q.Trim();
            prods = prods.Where(p => p.Code.Contains(q, StringComparison.OrdinalIgnoreCase)
                || (p.ProductCodeUser?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var prodIds = prods.Select(p => p.Id).ToHashSet();

        var postedLines = await db.DocLines
            .AsNoTracking()
            .Include(l => l.Doc)
            .Where(l => prodIds.Contains(l.ProductId) && l.Doc.Status == DocStatus.Posted && l.Doc.Date <= rptDate)
            .ToListAsync();
        var draftOutLines = await db.DocLines
            .AsNoTracking()
            .Include(l => l.Doc)
            .Where(l => prodIds.Contains(l.ProductId) && l.Doc.Status == DocStatus.Draft && l.Doc.Type == DocType.Out)
            .ToListAsync();
        var costHists = await db.InvCostPriceHists
            .AsNoTracking()
            .Where(h => h.ProductId.HasValue && prodIds.Contains(h.ProductId.Value) && h.EffectDTimeUTC <= rptDate)
            .OrderByDescending(h => h.EffectDTimeUTC)
            .ToListAsync();

        var rows = new List<RptBalanceRow>();
        var viewByWhOnly = f.FlagViewIncode != "0";

        foreach (var p in prods)
        {
            var pLines = postedLines.Where(l => l.ProductId == p.Id).ToList();
            if (pLines.Count == 0) continue;

            var byGroup = new Dictionary<(int whId, string loc), (decimal totalOk, DateTime? lastIn)>();
            foreach (var l in pLines)
            {
                if (l.Doc.ToWarehouseId.HasValue && (l.Doc.Type == DocType.In || l.Doc.Type == DocType.Transfer))
                {
                    var whId = l.Doc.ToWarehouseId.Value;
                    if (filterWhId.HasValue && whId != filterWhId.Value) continue;
                    var whCode = whs.TryGetValue(whId, out var w) ? w.Code : "DEFAULT";
                    var loc = viewByWhOnly ? whCode : (string.IsNullOrWhiteSpace(l.ActualLocation) ? whCode : l.ActualLocation.Trim());
                    var cur = byGroup.GetValueOrDefault((whId, loc));
                    var inDt = l.Doc.ApprovedAt ?? l.Doc.Date;
                    var maxDt = cur.lastIn.HasValue && cur.lastIn > inDt ? cur.lastIn : inDt;
                    byGroup[(whId, loc)] = (cur.totalOk + l.Quantity, maxDt);
                }
                if (l.Doc.FromWarehouseId.HasValue && (l.Doc.Type == DocType.Out || l.Doc.Type == DocType.Transfer))
                {
                    var whId = l.Doc.FromWarehouseId.Value;
                    if (filterWhId.HasValue && whId != filterWhId.Value) continue;
                    var whCode = whs.TryGetValue(whId, out var w) ? w.Code : "DEFAULT";
                    var loc = viewByWhOnly ? whCode : (string.IsNullOrWhiteSpace(l.ActualLocation) ? whCode : l.ActualLocation.Trim());
                    var cur = byGroup.GetValueOrDefault((whId, loc));
                    byGroup[(whId, loc)] = (cur.totalOk - l.Quantity, cur.lastIn);
                }
            }

            foreach (var kv in byGroup.OrderBy(k => k.Key.whId).ThenBy(k => k.Key.loc))
            {
                var (whId, loc) = kv.Key;
                var totalOk = kv.Value.totalOk;
                if (totalOk <= 0) continue;

                var whCode = whs.TryGetValue(whId, out var w) ? w.Code : "DEFAULT";
                var blockOk = draftOutLines
                    .Where(l => l.ProductId == p.Id && l.Doc.FromWarehouseId == whId
                        && (viewByWhOnly || string.Equals(string.IsNullOrWhiteSpace(l.ActualLocation) ? whCode : l.ActualLocation.Trim(), loc, StringComparison.OrdinalIgnoreCase)))
                    .Sum(l => (decimal)l.Quantity);
                blockOk = Math.Min(totalOk, blockOk);
                var availOk = Math.Max(0m, totalOk - blockOk);

                var upInv = costHists.FirstOrDefault(h => h.ProductId == p.Id && (h.WarehouseId == whId || h.InvCode == "I"))?.UpInv ?? p.CostPrice;
                var totalVal = Math.Round(totalOk * upInv, 2);
                var lastIn = kv.Value.lastIn;
                var storageDays = lastIn.HasValue ? Math.Max(0, (int)(rptDate.Date - lastIn.Value.Date).TotalDays) : 0;

                rows.Add(new RptBalanceRow(
                    p.Id, p.Code, p.ProductCodeUser ?? p.Code, p.Name, p.Uom,
                    whCode, loc, totalOk, availOk, blockOk, totalVal, upInv, storageDays, lastIn, p.FlagLot, p.FlagSerial));
            }
        }

        return new RptBalanceResult(rptDate, f.FlagViewIncode, rows.Sum(r => r.TotalValInv), rows);
    }

    public async Task<List<RptBalanceExtendRow>> GetInventoryBalanceExtendReportAsync(RptBalanceFilter f)
    {
        var bal = await GetInventoryBalanceReportAsync(new RptBalanceFilter
        {
            WarehouseId = f.WarehouseId,
            InvCode = f.InvCode,
            ProductCode = f.ProductCode,
            ProductGrpCode = f.ProductGrpCode,
            ReportDateUtc = f.ReportDateUtc,
            FlagViewIncode = "1",
            Q = f.Q
        });

        var prodIds = bal.Rows.Select(r => r.ProductId).Distinct().ToHashSet();
        var prods = await db.Products.Where(p => prodIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        var draftInLines = await db.DocLines
            .AsNoTracking()
            .Include(l => l.Doc)
            .Where(l => prodIds.Contains(l.ProductId) && l.Doc.Status == DocStatus.Draft && l.Doc.Type == DocType.In)
            .ToListAsync();

        var grouped = bal.Rows.GroupBy(r => r.ProductId).Select(g =>
        {
            var first = g.First();
            prods.TryGetValue(g.Key, out var p);
            var totalOk = g.Sum(x => x.QtyTotalOk);
            var blockOk = g.Sum(x => x.QtyBlockOk);
            var availOk = g.Sum(x => x.QtyAvailOk);
            var backOrder = draftInLines
                .Where(l => l.ProductId == g.Key && (!f.WarehouseId.HasValue || l.Doc.ToWarehouseId == f.WarehouseId.Value))
                .Sum(l => (decimal)l.Quantity);
            var invCodes = string.Join(",", g.Select(x => x.ListInvCode).Distinct());
            return new RptBalanceExtendRow(
                g.Key, first.ProductCode, first.ProductCodeUser, first.ProductName, first.UnitCode,
                invCodes, totalOk, blockOk, availOk, backOrder, availOk + backOrder,
                p?.MinStock ?? 0, p?.MaxStock ?? 0, first.FlagLot, first.FlagSerial);
        }).OrderBy(r => r.ProductCode).ToList();

        return grouped;
    }

    // ═══════════════════════════════════════════════════════════
    // 10. Report/BindDataRpt_MapDeliveryOrder_ByInvFIOut.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<RptMapDeliveryResult> GetMapDeliveryOrderReportAsync(DateTime dateFrom, DateTime dateTo)
    {
        var dFrom = dateFrom.Date;
        var dTo = dateTo.Date;
        if (dTo < dFrom || (dTo - dFrom).TotalDays > 62)
            throw new SkycicBizException("ErridnInventory.Rpt_MapDeliveryOrder_ByInvFIOutX_DateDiffIsInvalid",
                "Khoảng ngày báo cáo giao hàng không hợp lệ (Đến ngày >= Từ ngày và tối đa 62 ngày).");

        var dates = Enumerable.Range(0, (dTo - dFrom).Days + 1).Select(d => dFrom.AddDays(d)).ToList();
        var today = DateTime.Today;
        var endBound = dTo.AddDays(1).AddTicks(-1);

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Type == DocType.Out && d.Status != DocStatus.Cancelled && d.Date >= dFrom && d.Date <= endBound)
            .OrderBy(d => d.Code)
            .ToListAsync();

        var rows = new List<RptMapDeliveryRow>();
        foreach (var d in docs)
        {
            var dateKey = d.Date.ToString("yyyy-MM-dd");
            var isDelayed = d.Status == DocStatus.Draft && d.Date.Date <= today;
            foreach (var grp in d.Lines.GroupBy(l => l.ProductId))
            {
                var first = grp.First();
                var qty = grp.Sum(x => (decimal)x.Quantity);
                var qtyMap = new Dictionary<string, decimal> { [dateKey] = qty };
                var delaySet = new HashSet<string>();
                if (isDelayed && qty > 0) delaySet.Add(dateKey);

                rows.Add(new RptMapDeliveryRow(
                    d.AreaCode ?? d.ShippingAreaCode ?? d.BusinessGroupCode ?? "MB",
                    d.CustomerCode ?? "",
                    d.PartnerName ?? "",
                    d.Code,
                    d.SkycicStatus,
                    d.CreatedAt,
                    first.ProductId,
                    first.Product?.ProductCodeUser ?? first.Product?.Code ?? "",
                    first.Product?.Name ?? "",
                    first.UnitCode ?? first.Product?.Uom ?? "",
                    qtyMap,
                    delaySet));
            }
        }
        return new RptMapDeliveryResult(dFrom, dTo, today, dates, rows);
    }

    // ═══════════════════════════════════════════════════════════
    // 11. InvFInventoryReturnSup/Combo.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<List<PrdBomUiRow>> GetBomComboAsync(string productCode, int? warehouseId, decimal qtyCombo)
    {
        if (string.IsNullOrWhiteSpace(productCode)) return [];
        var code = productCode.Trim();
        var qtyMult = qtyCombo > 0 ? qtyCombo : 1m;
        var boms = await db.PrdBoms
            .AsNoTracking()
            .Include(b => b.Product)
            .Where(b => b.ProductCodeParent == code && b.FlagActive)
            .OrderBy(b => b.Id)
            .ToListAsync();
        if (boms.Count == 0) return [];

        var whs = await db.Warehouses.ToDictionaryAsync(w => w.Id);
        var defaultWh = warehouseId.HasValue && whs.ContainsKey(warehouseId.Value)
            ? whs[warehouseId.Value]
            : whs.Values.FirstOrDefault();

        var result = new List<PrdBomUiRow>();
        foreach (var b in boms)
        {
            var prod = b.Product ?? await db.Products.FirstOrDefaultAsync(p => p.Code == b.ProductCode);
            if (prod == null) continue;

            var locs = new List<ComboLocationStock>();
            if (defaultWh != null)
            {
                var stockMap = await inv.StockMapByWarehouseAsync(defaultWh.Id);
                var whStock = (decimal)stockMap.GetValueOrDefault(prod.Id, 0);
                var lotRows = await db.InvBalanceLots
                    .AsNoTracking()
                    .Where(l => l.WarehouseId == defaultWh.Id && l.ProductId == prod.Id && l.QtyTotalOk > 0)
                    .ToListAsync();
                var lotLocs = lotRows
                    .GroupBy(l => l.InvCode)
                    .Select(g => new ComboLocationStock(g.Key, g.Sum(x => x.QtyTotalOk)))
                    .ToList();
                if (lotLocs.Count > 0) locs.AddRange(lotLocs);
                else locs.Add(new ComboLocationStock(defaultWh.Code, whStock));
            }
            var best = locs.OrderByDescending(l => l.QtyTotalOk).FirstOrDefault();
            result.Add(new PrdBomUiRow(
                prod.Id,
                prod.Code,
                prod.ProductCodeUser ?? prod.Code,
                prod.Name,
                prod.Uom,
                b.Qty,
                b.Qty * qtyMult,
                prod.SalePrice,
                best?.QtyTotalOk ?? 0m,
                best?.InvCode ?? (defaultWh?.Code ?? ""),
                locs));
        }
        return result;
    }

    public async Task<BizOpResult> ApplyBomComboToReturnSupAsync(int returnSupId, string comboProductCode, decimal qtyCombo,
        List<BomPickLine>? picks, string actor)
    {
        var rs = await db.InvReturnSups.Include(r => r.Warehouse).Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == returnSupId);
        if (rs == null)
            return new(false, "Không tìm thấy phiếu xuất trả NCC.",
                "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidIF_InvReturnSupNo");
        if (rs.Status != InvFormStatus.Pending)
            return new(false, "Chỉ thêm thành phần Combo khi phiếu xuất trả NCC đang PENDING.",
                "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvalidStatus");

        var bomRows = await GetBomComboAsync(comboProductCode, rs.WarehouseId, qtyCombo);
        if (bomRows.Count == 0)
            return new(false, $"Không tìm thấy định mức Combo '{comboProductCode}'.",
                "ErridnInventory.InvF_InventoryReturnSup_SaveX_InventoryReturnSupDtlTblNotFound");

        var pickByProd = (picks ?? []).GroupBy(p => p.ProductId).ToDictionary(g => g.Key, g => g.First());
        int added = 0;
        foreach (var row in bomRows)
        {
            pickByProd.TryGetValue(row.ProductId, out var pick);
            var q = pick != null && pick.Qty > 0 ? pick.Qty : row.QtyInCombo;
            var loc = !string.IsNullOrWhiteSpace(pick?.InvCodeOutActual) ? pick.InvCodeOutActual.Trim() : row.InvCodeMax;
            var r = await inv.AddReturnSupLineAsync(returnSupId, new InvReturnSupLine
            {
                ProductId = row.ProductId,
                Qty = q,
                UnitCode = row.UnitCode,
                ActualLocation = loc,
                UpIn = row.UpSell,
                UpReturnSup = row.UpSell,
                Remark = $"Thành phần Combo {comboProductCode}"
            }, actor);
            if (!r.Ok) return r;
            added++;
        }
        return new(true, $"Đã nạp {added} dòng thành phần Combo '{comboProductCode}' vào phiếu trả NCC '{rs.Code}'.");
    }

    // ═══════════════════════════════════════════════════════════
    // 12. InvF_InventoryOut/ComboAppr.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<(StockDoc? Doc, List<InvOutComboApprRow> Rows)> GetInvOutComboApprAsync(int docId, string? productCode)
    {
        var doc = await db.Docs
            .Include(d => d.FromWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.Out);
        if (doc == null) return (null, []);

        var pc = productCode?.Trim();
        var lines = doc.Lines.Where(l =>
            string.IsNullOrWhiteSpace(pc)
                ? !string.IsNullOrWhiteSpace(l.ProductCodeRoot) || l.Product?.ProductType == "COMBO"
                : l.ProductCodeRoot == pc || l.Product?.Code == pc)
            .ToList();

        // Nếu phiếu có dòng Combo nhưng chưa bung chi tiết con, fallback đọc Prd_BOM
        var rows = new List<InvOutComboApprRow>();
        foreach (var l in lines)
        {
            if (l.Product?.ProductType == "COMBO" && !doc.Lines.Any(x => x.Id != l.Id && x.ProductCodeRoot == l.Product.Code))
            {
                var bom = await GetBomComboAsync(l.Product.Code, doc.FromWarehouseId, l.Quantity);
                foreach (var b in bom)
                {
                    rows.Add(new InvOutComboApprRow(
                        l.Id, b.ProductId, b.ProductCode, b.ProductCodeUser, b.ProductName,
                        b.UnitCode, b.QtyTotalOkMax, b.QtyInCombo,
                        l.ActualLocation ?? b.InvCodeMax, b.UpSell, l.Product.Code));
                }
            }
            else
            {
                rows.Add(new InvOutComboApprRow(
                    l.Id, l.ProductId, l.Product?.Code ?? "", l.Product?.ProductCodeUser ?? l.Product?.Code ?? "",
                    l.Product?.Name ?? "", l.UnitCode ?? l.Product?.Uom ?? "",
                    l.QtyInv, l.Quantity, l.ActualLocation ?? "", l.UnitPrice,
                    l.ProductCodeRoot ?? l.Product?.Code ?? ""));
            }
        }
        return (doc, rows);
    }
}
