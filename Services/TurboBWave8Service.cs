using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// SERVICE LAYER — TURBO-B WAVE 8 FINAL-B (9 MÀN HÌNH S→T CANONICAL)
// Tách file TurboBWave8* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

#region DTOs & Request Models

public sealed class PagedResultW8<T>
{
    public List<T> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; } = 1;
}

// Màn 1: Inv_CostPriceHist/Templates
public sealed class CostPriceHistTemplatesViewDto
{
    public PagedResultW8<InvCostPriceHist> Paged { get; set; } = new();
    public string? ProductCode { get; set; }
    public string? InvCode { get; set; }
    public string? Q { get; set; }
    public List<Product> Products { get; set; } = [];
    public List<MstInventory> Inventories { get; set; } = [];
}

public sealed class CostPriceHistSaveReq
{
    public string ProductCode { get; set; } = "";
    public string InvCode { get; set; } = "I";
    public decimal UPInv { get; set; }
    public DateTime? EffectDTimeUTC { get; set; }
    public string? FormNo { get; set; }
    public string? CalcPeriodName { get; set; }
    public bool FlagAllProduct { get; set; }
    public bool FlagIsCurrent { get; set; } = true;
    public string? Remark { get; set; }
}

public sealed class CostPriceHistPartialReq
{
    public decimal? UPInv { get; set; }
    public string? InvCode { get; set; }
    public string? FormNo { get; set; }
    public string? CalcPeriodName { get; set; }
    public bool? FlagAllProduct { get; set; }
    public bool? FlagIsCurrent { get; set; }
    public string? Remark { get; set; }
}

// Màn 2 & 3: InvF_InventoryOut/TemplateExportCross & Template_ScriptsExportCross
public sealed class ExportCrossLineDto
{
    public int LineId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string ActualLocation { get; set; } = "";
    public decimal QtyOrder { get; set; }
    public int QtyOut { get; set; }
    public decimal QtyRemain { get; set; }
    public decimal UPOut { get; set; }
    public decimal UPOutDesc { get; set; }
    public decimal ValOutAfterDesc { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public string? Remark { get; set; }
}

public sealed class ExportCrossTemplateViewDto
{
    public string IF_InvOutNo { get; set; } = "";
    public string Status { get; set; } = "PENDING";
    public string? InvCodeOut { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public decimal TotalValOut { get; set; }
    public decimal TotalValOutDesc { get; set; }
    public decimal TotalValOutAfterDesc { get; set; }
    public List<string> OutDocCodes { get; set; } = [];
    public List<Product> Products { get; set; } = [];
    public List<MstInventory> Inventories { get; set; } = [];
    public List<ExportCrossLineDto> Lines { get; set; } = [];
    public List<InvFInventoryOutAttachFile> AttachFiles { get; set; } = [];
}

public sealed class AttachFileCreateReq
{
    public string IF_InvOutNo { get; set; } = "";
    public string AttachFileName { get; set; } = "";
    public string AttachFilePath { get; set; } = "";
    public string? AttachFileSpec { get; set; }
    public string? AttachFileDesc { get; set; }
    public long FileSize { get; set; }
    public bool FlagIsFilePath { get; set; } = true;
    public bool FlagActive { get; set; } = true;
}

public sealed class AttachFilePartialReq
{
    public string? AttachFileName { get; set; }
    public string? AttachFilePath { get; set; }
    public string? AttachFileSpec { get; set; }
    public string? AttachFileDesc { get; set; }
    public long? FileSize { get; set; }
    public bool? FlagIsFilePath { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class ExportCrossBatchLineInput
{
    public string ProductCode { get; set; } = "";
    public string? ActualLocation { get; set; }
    public int QtyOut { get; set; }
    public decimal UPOut { get; set; }
    public decimal UPOutDesc { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public string? Remark { get; set; }
}

public sealed class ExportCrossBatchSaveReq
{
    public string IF_InvOutNo { get; set; } = "";
    public bool Scoped { get; set; } = true;
    public List<string>? VisibleProductCodes { get; set; }
    public List<ExportCrossBatchLineInput> Lines { get; set; } = [];
}

// Màn 4: InvFInventoryReturnSup/Template_Scripts
public sealed class ReturnSupScriptLineDto
{
    public int LineId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string ActualLocation { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal QtyTotalOk { get; set; }
    public decimal UpIn { get; set; }
    public decimal UpReturnSup { get; set; }
    public decimal ValReturnSup { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public string? Remark { get; set; }
}

public sealed class ReturnSupTemplateScriptsViewDto
{
    public string IF_InvReturnSupNo { get; set; } = "";
    public string Status { get; set; } = "PENDING";
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? InvInNo { get; set; }
    public decimal TotalValReturnSup { get; set; }
    public decimal TotalValReturnSupDesc { get; set; }
    public decimal TotalValReturnSupAfterDesc { get; set; }
    public List<string> ReturnSupCodes { get; set; } = [];
    public List<Product> Products { get; set; } = [];
    public List<MstInventory> Inventories { get; set; } = [];
    public List<ReturnSupScriptLineDto> Lines { get; set; } = [];
}

public sealed class ReturnSupLineInput
{
    public string ProductCode { get; set; } = "";
    public string ActualLocation { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal UpReturnSup { get; set; }
    public string? UnitCode { get; set; }
    public string? LotNo { get; set; }
    public string? SerialNo { get; set; }
    public string? Remark { get; set; }
}

public sealed class ReturnSupBatchSaveReq
{
    public string IF_InvReturnSupNo { get; set; } = "";
    public bool Scoped { get; set; } = true;
    public List<string>? VisibleProductCodes { get; set; }
    public decimal? TotalValReturnSupDesc { get; set; }
    public List<ReturnSupLineInput> Lines { get; set; } = [];
}

// Màn 5: InvFInvAudit/Template
public sealed class AuditTemplateViewDto
{
    public string IF_InvAudNo { get; set; } = "";
    public string Status { get; set; } = "PENDING";
    public string InvCodeAudit { get; set; } = "";
    public List<string> AuditCodes { get; set; } = [];
    public List<MstInventory> Inventories { get; set; } = [];
    public List<InvFAuditTemplateConfig> Templates { get; set; } = [];
    public List<InvAuditLine> AuditLines { get; set; } = [];
    public int LotCount { get; set; }
    public int SerialCount { get; set; }
}

public sealed class AuditTemplateSaveReq
{
    public string TemplateCode { get; set; } = "";
    public string TemplateName { get; set; } = "";
    public string InvCodeAudit { get; set; } = "";
    public string DefaultInventoryAction { get; set; } = "NORMAL";
    public bool DefaultFlagExist { get; set; } = true;
    public bool DefaultFlagAudit { get; set; }
    public bool IncludeLot { get; set; } = true;
    public bool IncludeSerial { get; set; } = true;
    public string? Remark { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class AuditTemplatePartialReq
{
    public string? TemplateName { get; set; }
    public string? InvCodeAudit { get; set; }
    public string? DefaultInventoryAction { get; set; }
    public bool? DefaultFlagExist { get; set; }
    public bool? DefaultFlagAudit { get; set; }
    public bool? IncludeLot { get; set; }
    public bool? IncludeSerial { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

// Màn 6: InvF_InventoryCusReturn/showOptionProductInOrder
public sealed class OptionProductInOrderRowDto
{
    public string IF_InvOutNo { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string UnitName { get; set; } = "";
    public decimal UPCusReturn { get; set; }
    public int Qty { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public decimal ValConvert { get; set; }
}

public sealed class OptionProductInOrderViewDto
{
    public string? CustomerCodeSys { get; set; }
    public string? IF_InvOutNo { get; set; }
    public string? IF_InvCusReturnNo { get; set; }
    public string? Q { get; set; }
    public PagedResultW8<OptionProductInOrderRowDto> Paged { get; set; } = new();
    public List<Customer> Customers { get; set; } = [];
    public List<string> OutDocCodes { get; set; } = [];
    public List<string> CusReturnCodes { get; set; } = [];
}

// Màn 7: InvFInventoryReturnSup/showOptionProductInInvIn
public sealed class OptionProductInInvInRowDto
{
    public string IF_InvInNo { get; set; } = "";
    public string CustomerCodeSys { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal UPIn { get; set; }
    public int Qty { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public decimal ValConvert { get; set; }
}

public sealed class OptionProductInInvInViewDto
{
    public string? CustomerCodeSys { get; set; }
    public string? IF_InvInNo { get; set; }
    public string? IF_InvReturnSupNo { get; set; }
    public string? Q { get; set; }
    public PagedResultW8<OptionProductInInvInRowDto> Paged { get; set; } = new();
    public List<Customer> Suppliers { get; set; } = [];
    public List<string> InDocCodes { get; set; } = [];
    public List<string> ReturnSupCodes { get; set; } = [];
}

// Màn 8: InvF_InventoryIn/showInvCodeInActual_Old
public sealed class InvInActualOldRowDto
{
    public int LineId { get; set; }
    public string InvCodeInActual { get; set; } = "";
    public int Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public string UnitCode { get; set; } = "";
}

public sealed class InvInActualOldViewDto
{
    public string IF_InvInNo { get; set; } = "";
    public string IF_InvInStatus { get; set; } = "PENDING";
    public bool FlagHideBtn { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public List<string> InDocCodes { get; set; } = [];
    public List<Product> Products { get; set; } = [];
    public List<MstInventory> ListInvCodeIn { get; set; } = [];
    public List<InvInActualOldRowDto> Rows { get; set; } = [];
}

public sealed class InvInActualOldLocInput
{
    public string InvCodeInActual { get; set; } = "";
    public int Qty { get; set; }
}

public sealed class InvInActualOldSaveReq
{
    public string IF_InvInNo { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public List<InvInActualOldLocInput> Locations { get; set; } = [];
}

// Màn 9: InvF_InventoryIn/Scripts
public sealed class InvInScriptsLineDto
{
    public int LineId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string InvCodeInActual { get; set; } = "";
    public int Qty { get; set; }
    public decimal UPIn { get; set; }
    public decimal ValInAfterDesc { get; set; }
    public string UnitCode { get; set; } = "";
    public string StatusDtl { get; set; } = "PENDING";
}

public sealed class InvInScriptsViewDto
{
    public string IF_InvInNo { get; set; } = "";
    public string IF_InvInStatus { get; set; } = "PENDING";
    public string ViewType { get; set; } = "edit";
    public string? InvCodeIn { get; set; }
    public string? InvInType { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public bool FlagQr { get; set; }
    public bool FlagSynced { get; set; }
    public int TotalQty { get; set; }
    public decimal TotalValIn { get; set; }
    public List<string> InDocCodes { get; set; } = [];
    public List<InvInScriptsLineDto> Lines { get; set; } = [];
}

public sealed class InvInStatusChangeReq
{
    public string IF_InvInNo { get; set; } = "";
    public string TargetStatus { get; set; } = "";
    public bool? FlagQr { get; set; }
    public bool? FlagSynced { get; set; }
    public string? Remark { get; set; }
}

#endregion

public interface ITurboBWave8Service
{
    // Màn 1: Inv_CostPriceHist/Templates
    Task<CostPriceHistTemplatesViewDto> GetCostPriceHistTemplatesAsync(string? productCode, string? invCode, string? q, int page = 1, int pageSize = 20);
    Task<InvCostPriceHist> SaveCostPriceHistAsync(CostPriceHistSaveReq req, string actor);
    Task<InvCostPriceHist> UpdateCostPriceHistPartialAsync(int id, CostPriceHistPartialReq req, string actor);
    Task DeleteCostPriceHistAsync(int id);

    // Màn 2 & 3: InvF_InventoryOut/TemplateExportCross & Template_ScriptsExportCross
    Task<ExportCrossTemplateViewDto> GetExportCrossTemplateAsync(string? ifInvOutNo);
    Task<InvFInventoryOutAttachFile> AddAttachFileAsync(AttachFileCreateReq req, string actor);
    Task<InvFInventoryOutAttachFile> UpdateAttachFilePartialAsync(int id, AttachFilePartialReq req, string actor);
    Task DeleteAttachFileAsync(int id);
    Task<ExportCrossTemplateViewDto> SaveExportCrossBatchAsync(ExportCrossBatchSaveReq req, string actor);

    // Màn 4: InvFInventoryReturnSup/Template_Scripts
    Task<ReturnSupTemplateScriptsViewDto> GetReturnSupTemplateScriptsAsync(string? ifInvReturnSupNo);
    Task<ReturnSupTemplateScriptsViewDto> SaveReturnSupTemplateScriptsAsync(ReturnSupBatchSaveReq req, string actor);

    // Màn 5: InvFInvAudit/Template
    Task<AuditTemplateViewDto> GetAuditTemplateAsync(string? ifInvAudNo);
    Task<InvFAuditTemplateConfig> SaveAuditTemplateAsync(AuditTemplateSaveReq req, string actor);
    Task<InvFAuditTemplateConfig> UpdateAuditTemplatePartialAsync(int id, AuditTemplatePartialReq req, string actor);
    Task<int> ApplyAuditTemplateToAuditAsync(string templateCode, string ifInvAudNo, string actor);

    // Màn 6: InvF_InventoryCusReturn/showOptionProductInOrder
    Task<OptionProductInOrderViewDto> GetOptionProductInOrderAsync(string? customerCodeSys, string? ifInvOutNo, string? ifInvCusReturnNo, string? q, int page = 1, int pageSize = 20);
    Task<int> ApplyOptionProductInOrderAsync(string ifInvCusReturnNo, string? ifInvOutNo, List<string> productCodes, string actor);

    // Màn 7: InvFInventoryReturnSup/showOptionProductInInvIn
    Task<OptionProductInInvInViewDto> GetOptionProductInInvInAsync(string? customerCodeSys, string? ifInvInNo, string? ifInvReturnSupNo, string? q, int page = 1, int pageSize = 20);
    Task<int> ApplyOptionProductInInvInAsync(string ifInvReturnSupNo, string? ifInvInNo, List<string> productCodes, string actor);

    // Màn 8: InvF_InventoryIn/showInvCodeInActual_Old
    Task<InvInActualOldViewDto> GetInvInActualOldAsync(string? ifInvInNo, string? productCode, string? flagHideBtn);
    Task<InvInActualOldViewDto> SaveInvInLocationsOldAsync(InvInActualOldSaveReq req, string actor);

    // Màn 9: InvF_InventoryIn/Scripts
    Task<InvInScriptsViewDto> GetInvInScriptsAsync(string? ifInvInNo, string? viewType);
    Task<InvInScriptsViewDto> ChangeInvInStatusAsync(InvInStatusChangeReq req, string actor);
}

public sealed class TurboBWave8Service(AppDbContext db, ITenantContext tenant) : ITurboBWave8Service
{
    private static string EscapeLike(string input)
        => input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string DocStatusToSkycic(DocStatus status) => status switch
    {
        DocStatus.Draft => "PENDING",
        DocStatus.Posted => "APPROVE",
        DocStatus.Cancelled => "CANCEL",
        _ => "PENDING"
    };

    private static string FormStatusToSkycic(InvFormStatus status) => status switch
    {
        InvFormStatus.Pending => "PENDING",
        InvFormStatus.Approve => "APPROVE",
        InvFormStatus.Finish => "FINISH",
        InvFormStatus.Cancel => "CANCEL",
        _ => "PENDING"
    };

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 1: Inv_CostPriceHist/Templates.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<CostPriceHistTemplatesViewDto> GetCostPriceHistTemplatesAsync(string? productCode, string? invCode, string? q, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.InvCostPriceHists.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pc = productCode.Trim();
            query = query.Where(x => x.ProductCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(invCode))
        {
            var ic = invCode.Trim();
            query = query.Where(x => x.InvCode == ic);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{EscapeLike(q.Trim())}%";
            query = query.Where(x =>
                EF.Functions.Like(x.ProductCode, pat, "\\")
                || (x.ProductCodeUser != null && EF.Functions.Like(x.ProductCodeUser, pat, "\\"))
                || (x.ProductName != null && EF.Functions.Like(x.ProductName, pat, "\\"))
                || (x.FormNo != null && EF.Functions.Like(x.FormNo, pat, "\\"))
                || (x.Remark != null && EF.Functions.Like(x.Remark, pat, "\\")));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.EffectDTimeUTC)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var products = await db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        var inventories = await db.MstInventories.AsNoTracking().Where(i => i.FlagActive).OrderBy(i => i.InvCode).ToListAsync();

        return new CostPriceHistTemplatesViewDto
        {
            Paged = new PagedResultW8<InvCostPriceHist>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            },
            ProductCode = productCode,
            InvCode = invCode,
            Q = q,
            Products = products,
            Inventories = inventories
        };
    }

    public async Task<InvCostPriceHist> SaveCostPriceHistAsync(CostPriceHistSaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.ProductCode))
            throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_AddMultiX_ProductCodeUserInvalid, "Mã hàng hóa không được để trống.");
        if (req.UPInv < 0)
            throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid, "Giá vốn UPInv không được âm.");

        var pc = req.ProductCode.Trim();
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc)
            ?? throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound, $"Không tìm thấy hàng hóa '{pc}'.");
        if (!prod.FlagActive)
            throw new SkycicBizException(Wave8ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{pc}' đang ngừng hoạt động.");

        var invCode = string.IsNullOrWhiteSpace(req.InvCode) ? "I" : req.InvCode.Trim();
        if (!string.Equals(invCode, "I", StringComparison.Ordinal))
        {
            var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == invCode)
                ?? throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryNotFound, $"Không tìm thấy kho '{invCode}'.");
            if (!inv.FlagActive)
                throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryStatusNotMatched, $"Kho '{invCode}' đang ngừng hoạt động.");
        }

        var eff = req.EffectDTimeUTC ?? DateTime.UtcNow;
        var existing = await db.InvCostPriceHists.FirstOrDefaultAsync(x =>
            x.ProductCode == pc && x.InvCode == invCode && x.EffectDTimeUTC == eff);

        if (existing == null)
        {
            if (req.FlagIsCurrent)
            {
                var prevCurrents = await db.InvCostPriceHists
                    .Where(x => x.ProductCode == pc && x.InvCode == invCode && x.FlagIsCurrent)
                    .ToListAsync();
                foreach (var prev in prevCurrents) prev.FlagIsCurrent = false;
            }

            var whMatch = string.Equals(invCode, "I", StringComparison.OrdinalIgnoreCase)
                ? null
                : await db.Warehouses.FirstOrDefaultAsync(w => w.Code == invCode);
            existing = new InvCostPriceHist
            {
                OrgId = tenant.OrgId,
                ProductId = prod.Id,
                WarehouseId = whMatch?.Id,
                ProductCode = prod.Code,
                ProductCodeUser = prod.ProductCodeUser ?? prod.Code,
                ProductName = prod.Name,
                UnitCode = prod.Uom,
                UnitName = prod.Uom,
                EffectDTimeUTC = eff,
                InvCode = invCode,
                NetworkID = "NET-HTC-01",
                UPInv = req.UPInv,
                FormNo = req.FormNo?.Trim(),
                CalcPeriodName = req.CalcPeriodName?.Trim(),
                FlagAllProduct = req.FlagAllProduct,
                FlagIsCurrent = req.FlagIsCurrent,
                Remark = req.Remark?.Trim(),
                CreateDTimeUTC = DateTime.UtcNow,
                CreateBy = actor,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = actor
            };
            db.InvCostPriceHists.Add(existing);
        }
        else
        {
            if (req.FlagIsCurrent)
            {
                var prevCurrents = await db.InvCostPriceHists
                    .Where(x => x.Id != existing.Id && x.ProductCode == pc && x.InvCode == invCode && x.FlagIsCurrent)
                    .ToListAsync();
                foreach (var prev in prevCurrents) prev.FlagIsCurrent = false;
            }
            existing.UPInv = req.UPInv;
            if (req.FormNo != null) existing.FormNo = req.FormNo.Trim();
            if (req.CalcPeriodName != null) existing.CalcPeriodName = req.CalcPeriodName.Trim();
            existing.FlagAllProduct = req.FlagAllProduct;
            existing.FlagIsCurrent = req.FlagIsCurrent;
            if (req.Remark != null) existing.Remark = req.Remark.Trim();
            existing.UpdDTimeUTC = DateTime.UtcNow;
            existing.UpdBy = actor;
            existing.LogLUDTimeUTC = DateTime.UtcNow;
            existing.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return existing;
    }

    public async Task<InvCostPriceHist> UpdateCostPriceHistPartialAsync(int id, CostPriceHistPartialReq req, string actor)
    {
        var cur = await db.InvCostPriceHists.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound, $"Không tìm thấy bản ghi giá vốn #{id}.");

        if (req.UPInv.HasValue)
        {
            if (req.UPInv.Value < 0)
                throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid, "Giá vốn UPInv không được âm.");
            cur.UPInv = req.UPInv.Value;
        }
        if (req.InvCode != null)
        {
            var invCode = req.InvCode.Trim();
            if (string.IsNullOrEmpty(invCode))
                throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid, "Mã kho InvCode không hợp lệ.");
            if (!string.Equals(invCode, "I", StringComparison.Ordinal) && !await db.MstInventories.AnyAsync(i => i.InvCode == invCode))
                throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryNotFound, $"Không tìm thấy kho '{invCode}'.");
            cur.InvCode = invCode;
        }
        if (req.FormNo != null) cur.FormNo = req.FormNo.Trim();
        if (req.CalcPeriodName != null) cur.CalcPeriodName = req.CalcPeriodName.Trim();
        if (req.FlagAllProduct.HasValue) cur.FlagAllProduct = req.FlagAllProduct.Value;
        if (req.FlagIsCurrent.HasValue) cur.FlagIsCurrent = req.FlagIsCurrent.Value;
        if (req.Remark != null) cur.Remark = req.Remark.Trim();

        cur.UpdDTimeUTC = DateTime.UtcNow;
        cur.UpdBy = actor;
        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task DeleteCostPriceHistAsync(int id)
    {
        var cur = await db.InvCostPriceHists.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new SkycicBizException(Wave8ErrorCodes.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound, $"Không tìm thấy bản ghi giá vốn #{id}.");
        db.InvCostPriceHists.Remove(cur);
        await db.SaveChangesAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 2 & 3: InvF_InventoryOut/TemplateExportCross & Template_ScriptsExportCross
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<ExportCrossTemplateViewDto> GetExportCrossTemplateAsync(string? ifInvOutNo)
    {
        var outDocs = await db.Docs.AsNoTracking()
            .Where(d => d.Type == DocType.Out)
            .OrderByDescending(d => d.RefType == "EXPORTCROSS")
            .ThenByDescending(d => d.Id)
            .ToListAsync();

        var docCodes = outDocs.Select(d => d.Code).ToList();
        var selected = string.IsNullOrWhiteSpace(ifInvOutNo)
            ? outDocs.FirstOrDefault()
            : outDocs.FirstOrDefault(d => d.Code == ifInvOutNo.Trim());

        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync();
        var inventories = await db.MstInventories.AsNoTracking().Where(i => i.FlagActive).OrderBy(i => i.InvCode).ToListAsync();

        if (selected == null)
        {
            return new ExportCrossTemplateViewDto
            {
                OutDocCodes = docCodes,
                Products = products,
                Inventories = inventories
            };
        }

        var lines = await db.DocLines.AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.DocId == selected.Id)
            .OrderBy(l => l.Id)
            .ToListAsync();

        var attachFiles = await db.InvFInventoryOutAttachFiles.AsNoTracking()
            .Where(f => f.IF_InvOutNo == selected.Code)
            .OrderBy(f => f.Idx)
            .ToListAsync();

        var dtoLines = lines.Select(l =>
        {
            var qtyOrd = l.QtyInv > 0 ? l.QtyInv : l.Quantity;
            var valAfter = l.Quantity * (l.UnitPrice - l.UnitPriceDesc);
            return new ExportCrossLineDto
            {
                LineId = l.Id,
                ProductCode = l.Product.Code,
                ProductCodeUser = l.Product.ProductCodeUser ?? l.Product.Code,
                ProductCodeBase = l.Product.ProductCodeBase ?? l.Product.Code,
                ProductCodeRoot = l.ProductCodeRoot ?? l.Product.ProductCodeRoot ?? l.Product.Code,
                ProductName = l.Product.Name,
                UnitCode = l.UnitCode ?? l.Product.Uom,
                ActualLocation = l.ActualLocation ?? "",
                QtyOrder = qtyOrd,
                QtyOut = l.Quantity,
                QtyRemain = Math.Max(0, qtyOrd - l.Quantity),
                UPOut = l.UnitPrice,
                UPOutDesc = l.UnitPriceDesc,
                ValOutAfterDesc = l.ValAfterDesc > 0 ? l.ValAfterDesc : valAfter,
                FlagLot = l.FlagLot || l.Product.FlagLot,
                FlagSerial = l.FlagSerial || l.Product.FlagSerial,
                LotNo = l.LotNo,
                SerialNo = l.SerialNo,
                Remark = l.Remark
            };
        }).ToList();

        var fromWhCode = selected.FromWarehouseId.HasValue
            ? (await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == selected.FromWarehouseId.Value))?.Code
            : null;

        return new ExportCrossTemplateViewDto
        {
            IF_InvOutNo = selected.Code,
            Status = DocStatusToSkycic(selected.Status),
            InvCodeOut = fromWhCode,
            CustomerCode = selected.CustomerCode,
            CustomerName = selected.PartnerName,
            TotalValOut = dtoLines.Sum(x => x.QtyOut * x.UPOut),
            TotalValOutDesc = dtoLines.Sum(x => x.QtyOut * x.UPOutDesc),
            TotalValOutAfterDesc = dtoLines.Sum(x => x.ValOutAfterDesc),
            OutDocCodes = docCodes,
            Products = products,
            Inventories = inventories,
            Lines = dtoLines,
            AttachFiles = attachFiles
        };
    }

    public async Task<InvFInventoryOutAttachFile> AddAttachFileAsync(AttachFileCreateReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.IF_InvOutNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, "Số phiếu xuất kho không được để trống.");
        if (string.IsNullOrWhiteSpace(req.AttachFileName) || string.IsNullOrWhiteSpace(req.AttachFilePath))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, "Tên file và đường dẫn đính kèm không được để trống.");

        var docNo = req.IF_InvOutNo.Trim();
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == docNo && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{docNo}'.");

        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu '{docNo}' ở trạng thái {DocStatusToSkycic(doc.Status)}, chỉ thêm file đính kèm khi PENDING.");

        var existingIdxs = await db.InvFInventoryOutAttachFiles
            .Where(f => f.IF_InvOutNo == docNo)
            .Select(f => f.Idx)
            .ToListAsync();
        var nextIdx = existingIdxs.Count == 0 ? 1 : existingIdxs.Max() + 1;

        var entity = new InvFInventoryOutAttachFile
        {
            OrgId = tenant.OrgId,
            Idx = nextIdx,
            IF_InvOutNo = docNo,
            NetworkID = "NET-HTC-01",
            AttachFileName = req.AttachFileName.Trim(),
            AttachFilePath = req.AttachFilePath.Trim(),
            AttachFileSpec = req.AttachFileSpec?.Trim(),
            AttachFileDesc = req.AttachFileDesc?.Trim(),
            FileSize = Math.Max(0, req.FileSize),
            FlagIsFilePath = req.FlagIsFilePath,
            FlagActive = req.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.InvFInventoryOutAttachFiles.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<InvFInventoryOutAttachFile> UpdateAttachFilePartialAsync(int id, AttachFilePartialReq req, string actor)
    {
        var cur = await db.InvFInventoryOutAttachFiles.FirstOrDefaultAsync(f => f.Id == id)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutAttachFileTblNotFound, $"Không tìm thấy file đính kèm #{id}.");

        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == cur.IF_InvOutNo && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{cur.IF_InvOutNo}'.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu '{cur.IF_InvOutNo}' ở trạng thái {DocStatusToSkycic(doc.Status)}, chỉ sửa file đính kèm khi PENDING.");

        if (req.AttachFileName != null)
        {
            if (string.IsNullOrWhiteSpace(req.AttachFileName))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, "Tên file đính kèm không hợp lệ.");
            cur.AttachFileName = req.AttachFileName.Trim();
        }
        if (req.AttachFilePath != null)
        {
            if (string.IsNullOrWhiteSpace(req.AttachFilePath))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidValues, "Đường dẫn file đính kèm không hợp lệ.");
            cur.AttachFilePath = req.AttachFilePath.Trim();
        }
        if (req.AttachFileSpec != null) cur.AttachFileSpec = req.AttachFileSpec.Trim();
        if (req.AttachFileDesc != null) cur.AttachFileDesc = req.AttachFileDesc.Trim();
        if (req.FileSize.HasValue) cur.FileSize = Math.Max(0, req.FileSize.Value);
        if (req.FlagIsFilePath.HasValue) cur.FlagIsFilePath = req.FlagIsFilePath.Value;
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;

        await db.SaveChangesAsync();
        return cur;
    }

    public async Task DeleteAttachFileAsync(int id)
    {
        var cur = await db.InvFInventoryOutAttachFiles.FirstOrDefaultAsync(f => f.Id == id)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutAttachFileTblNotFound, $"Không tìm thấy file đính kèm #{id}.");
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == cur.IF_InvOutNo && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{cur.IF_InvOutNo}'.");
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu '{cur.IF_InvOutNo}' ở trạng thái {DocStatusToSkycic(doc.Status)}, chỉ xóa file đính kèm khi PENDING.");
        db.InvFInventoryOutAttachFiles.Remove(cur);
        await db.SaveChangesAsync();
    }

    public async Task<ExportCrossTemplateViewDto> SaveExportCrossBatchAsync(ExportCrossBatchSaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.IF_InvOutNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, "Số phiếu xuất kho không được để trống.");

        var docNo = req.IF_InvOutNo.Trim();
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Code == docNo && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{docNo}'.");

        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu '{docNo}' ở trạng thái {DocStatusToSkycic(doc.Status)}, chỉ cập nhật dòng xuất chéo khi PENDING.");

        var inputLines = req.Lines ?? [];
        if (inputLines.Count == 0 && (!req.Scoped || (req.VisibleProductCodes?.Count ?? 0) == 0))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound, "Danh sách dòng hàng xuất chéo không được để trống.");

        // Validate trước khi vào transaction xóa/ghi
        var resolvedProducts = new Dictionary<string, Product>(StringComparer.Ordinal);
        foreach (var l in inputLines)
        {
            if (string.IsNullOrWhiteSpace(l.ProductCode))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound, "Mã hàng hóa trên dòng xuất chéo không được trống.");
            if (l.QtyOut <= 0 || l.UPOut < 0 || l.UPOutDesc < 0 || l.UPOutDesc > l.UPOut)
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid, $"Dữ liệu SL/đơn giá không hợp lệ cho hàng hóa '{l.ProductCode}'.");

            var pc = l.ProductCode.Trim();
            if (!resolvedProducts.ContainsKey(pc))
            {
                var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc)
                    ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pc}'.");
                if (!prod.FlagActive)
                    throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{pc}' đang ngừng hoạt động.");
                resolvedProducts[pc] = prod;
            }
            if (!string.IsNullOrWhiteSpace(l.ActualLocation))
            {
                var loc = l.ActualLocation.Trim();
                var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == loc)
                    ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualNotFound, $"Không tìm thấy vị trí kho xuất '{loc}'.");
                if (!inv.FlagActive)
                    throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualFlagActiveNotMath, $"Vị trí kho xuất '{loc}' đang ngừng hoạt động.");
            }
        }

        var existingLines = await db.DocLines
            .Include(l => l.Product)
            .Where(l => l.DocId == doc.Id)
            .ToListAsync();

        // Giữ lại QtyInv (QtyOrder ban đầu) để kiểm tra SL xuất chéo không vượt SL gốc và tính QtyRemain chính xác
        var qtyOrderMap = existingLines
            .GroupBy(l => l.Product.Code)
            .ToDictionary(g => g.Key, g => g.Max(x => x.QtyInv > 0 ? x.QtyInv : x.Quantity), StringComparer.Ordinal);

        foreach (var l in inputLines)
        {
            var pc = l.ProductCode.Trim();
            if (qtyOrderMap.TryGetValue(pc, out var qo) && l.QtyOut > qo)
            {
                throw new SkycicBizException(
                    Wave8ErrorCodes.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot,
                    $"Số lượng xuất chéo ({l.QtyOut}) của '{pc}' vượt quá số lượng phiếu gốc ({qo}).");
            }
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var visibleSet = new HashSet<string>(
                (req.VisibleProductCodes ?? inputLines.Select(x => x.ProductCode))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim()),
                StringComparer.Ordinal);

            var toRemove = req.Scoped
                ? existingLines.Where(l => visibleSet.Contains(l.Product.Code)).ToList()
                : existingLines;

            db.DocLines.RemoveRange(toRemove);

            foreach (var l in inputLines)
            {
                var pc = l.ProductCode.Trim();
                var prod = resolvedProducts[pc];
                var qtyOrder = qtyOrderMap.TryGetValue(pc, out var qo) ? qo : l.QtyOut;
                var valBefore = l.QtyOut * l.UPOut;
                var valDesc = l.QtyOut * l.UPOutDesc;
                var valAfter = l.QtyOut * (l.UPOut - l.UPOutDesc);
                db.DocLines.Add(new StockDocLine
                {
                    OrgId = tenant.OrgId,
                    DocId = doc.Id,
                    ProductId = prod.Id,
                    Quantity = l.QtyOut,
                    QtyInv = qtyOrder,
                    UnitPrice = l.UPOut,
                    UnitPriceDesc = l.UPOutDesc,
                    ValBeforeVat = valBefore,
                    ValDesc = valDesc,
                    ValAfterDesc = valAfter,
                    ValAfterVat = valAfter,
                    UnitCode = prod.Uom,
                    ActualLocation = l.ActualLocation?.Trim(),
                    ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                    FlagLot = prod.FlagLot,
                    FlagSerial = prod.FlagSerial,
                    LotNo = l.LotNo?.Trim(),
                    SerialNo = l.SerialNo?.Trim(),
                    StatusDtl = "PENDING",
                    Remark = l.Remark?.Trim(),
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = actor
                });
            }

            await db.SaveChangesAsync();

            // Tính lại tổng trên toàn phiếu in-memory (không dùng SumAsync decimal trên SQLite)
            var allDocLines = await db.DocLines.AsNoTracking().Where(l => l.DocId == doc.Id).ToListAsync();
            doc.TotalValBeforeVat = allDocLines.Sum(x => x.ValBeforeVat);
            doc.TotalValDesc = allDocLines.Sum(x => x.ValDesc);
            doc.TotalValAfterDesc = allDocLines.Sum(x => x.ValAfterDesc);
            doc.TotalValAfterVat = allDocLines.Sum(x => x.ValAfterVat);
            await db.SaveChangesAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return await GetExportCrossTemplateAsync(docNo);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 4: InvFInventoryReturnSup/Template_Scripts.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<ReturnSupTemplateScriptsViewDto> GetReturnSupTemplateScriptsAsync(string? ifInvReturnSupNo)
    {
        var docs = await db.InvReturnSups.AsNoTracking()
            .OrderByDescending(d => d.Status == InvFormStatus.Pending)
            .ThenByDescending(d => d.Id)
            .ToListAsync();
        var codes = docs.Select(d => d.Code).ToList();

        var selected = string.IsNullOrWhiteSpace(ifInvReturnSupNo)
            ? docs.FirstOrDefault()
            : docs.FirstOrDefault(d => d.Code == ifInvReturnSupNo.Trim());

        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync();
        var inventories = await db.MstInventories.AsNoTracking().Where(i => i.FlagActive).OrderBy(i => i.InvCode).ToListAsync();

        if (selected == null)
        {
            return new ReturnSupTemplateScriptsViewDto
            {
                ReturnSupCodes = codes,
                Products = products,
                Inventories = inventories
            };
        }

        var lines = await db.InvReturnSupLines.AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.ReturnSupId == selected.Id)
            .OrderBy(l => l.Id)
            .ToListAsync();

        var dtoLines = lines.Select(l => new ReturnSupScriptLineDto
        {
            LineId = l.Id,
            ProductCode = l.Product.Code,
            ProductCodeUser = l.Product.ProductCodeUser ?? l.Product.Code,
            ProductName = l.Product.Name,
            UnitCode = l.UnitCode ?? l.Product.Uom,
            ActualLocation = l.ActualLocation ?? "",
            Qty = l.Qty,
            QtyTotalOk = l.QtyTotalOk,
            UpIn = l.UpIn,
            UpReturnSup = l.UpReturnSup,
            ValReturnSup = l.ValReturnSup,
            FlagLot = l.FlagLot || l.Product.FlagLot,
            FlagSerial = l.FlagSerial || l.Product.FlagSerial,
            LotNo = l.LotNo,
            SerialNo = l.SerialNo,
            Remark = l.Remark
        }).ToList();

        var sumVal = dtoLines.Sum(x => x.ValReturnSup);
        var desc = selected.TotalValReturnSupDesc;
        return new ReturnSupTemplateScriptsViewDto
        {
            IF_InvReturnSupNo = selected.Code,
            Status = FormStatusToSkycic(selected.Status),
            CustomerCode = selected.CustomerCode,
            CustomerName = selected.CustomerName,
            InvInNo = selected.InvInNo,
            TotalValReturnSup = sumVal,
            TotalValReturnSupDesc = desc,
            TotalValReturnSupAfterDesc = Math.Max(0, sumVal - desc),
            ReturnSupCodes = codes,
            Products = products,
            Inventories = inventories,
            Lines = dtoLines
        };
    }

    public async Task<ReturnSupTemplateScriptsViewDto> SaveReturnSupTemplateScriptsAsync(ReturnSupBatchSaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.IF_InvReturnSupNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound, "Số phiếu xuất trả NCC không được để trống.");

        var docNo = req.IF_InvReturnSupNo.Trim();
        var doc = await db.InvReturnSups.FirstOrDefaultAsync(d => d.Code == docNo)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu trả NCC '{docNo}'.");

        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_CheckDB_StatusNotMatched, $"Phiếu trả NCC '{docNo}' ở trạng thái {FormStatusToSkycic(doc.Status)}, chỉ được sửa khi PENDING.");

        var inputLines = req.Lines ?? [];
        if (inputLines.Count == 0 && (!req.Scoped || (req.VisibleProductCodes?.Count ?? 0) == 0))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues, "Danh sách dòng trả NCC không được để trống.");

        var prodMap = new Dictionary<string, Product>(StringComparer.Ordinal);
        foreach (var l in inputLines)
        {
            if (string.IsNullOrWhiteSpace(l.ProductCode))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeNotFound, "Mã hàng hóa trên dòng trả NCC không được trống.");
            if (l.Qty <= 0 || l.UpReturnSup < 0)
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues, $"Số lượng (>0) hoặc đơn giá trả NCC không hợp lệ cho '{l.ProductCode}'.");
            if (string.IsNullOrWhiteSpace(l.ActualLocation))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualNotFound, $"Chưa chọn vị trí xuất trả cho '{l.ProductCode}'.");

            var pc = l.ProductCode.Trim();
            if (!prodMap.TryGetValue(pc, out var prod))
            {
                prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc)
                    ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pc}'.");
                if (!prod.FlagActive)
                    throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{pc}' đã ngừng hoạt động.");
                prodMap[pc] = prod;
            }

            var loc = l.ActualLocation.Trim();
            var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == loc)
                ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualNotFound, $"Không tìm thấy vị trí kho '{loc}'.");
            if (!inv.FlagActive)
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualFlagActiveNotMath, $"Vị trí kho '{loc}' đang ngừng hoạt động.");
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var visibleSet = new HashSet<string>(
                (req.VisibleProductCodes ?? inputLines.Select(x => x.ProductCode))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim()),
                StringComparer.Ordinal);

            var existingLines = await db.InvReturnSupLines
                .Include(l => l.Product)
                .Where(l => l.ReturnSupId == doc.Id)
                .ToListAsync();

            var toRemove = req.Scoped
                ? existingLines.Where(l => visibleSet.Contains(l.Product.Code)).ToList()
                : existingLines;
            db.InvReturnSupLines.RemoveRange(toRemove);

            foreach (var l in inputLines)
            {
                var prod = prodMap[l.ProductCode.Trim()];
                var val = l.Qty * l.UpReturnSup;
                db.InvReturnSupLines.Add(new InvReturnSupLine
                {
                    OrgId = tenant.OrgId,
                    ReturnSupId = doc.Id,
                    ProductId = prod.Id,
                    ActualLocation = l.ActualLocation.Trim(),
                    Qty = l.Qty,
                    QtyTotalOk = l.Qty,
                    UpInv = prod.CostPrice,
                    UpIn = prod.CostPrice,
                    UpReturnSup = l.UpReturnSup,
                    ValReturnSup = val,
                    UnitCode = string.IsNullOrWhiteSpace(l.UnitCode) ? prod.Uom : l.UnitCode.Trim(),
                    StatusDtl = "PENDING",
                    Remark = l.Remark?.Trim(),
                    FlagLot = prod.FlagLot,
                    FlagSerial = prod.FlagSerial,
                    LotNo = l.LotNo?.Trim(),
                    SerialNo = l.SerialNo?.Trim(),
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = actor
                });
            }

            await db.SaveChangesAsync();

            var allLines = await db.InvReturnSupLines.AsNoTracking().Where(l => l.ReturnSupId == doc.Id).ToListAsync();
            var total = allLines.Sum(x => x.ValReturnSup);
            var desc = req.TotalValReturnSupDesc ?? doc.TotalValReturnSupDesc;
            doc.TotalValReturnSup = total;
            doc.TotalValReturnSupDesc = Math.Max(0, desc);
            doc.TotalValReturnSupAfterDesc = Math.Max(0, total - doc.TotalValReturnSupDesc);
            doc.LogLuAt = DateTime.UtcNow;
            doc.LogLuBy = actor;
            await db.SaveChangesAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return await GetReturnSupTemplateScriptsAsync(docNo);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 5: InvFInvAudit/Template.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<AuditTemplateViewDto> GetAuditTemplateAsync(string? ifInvAudNo)
    {
        var audits = await db.InvAudits.AsNoTracking()
            .OrderByDescending(a => a.Status == InvFormStatus.Pending)
            .ThenByDescending(a => a.Id)
            .ToListAsync();
        var auditCodes = audits.Select(a => a.Code).ToList();

        var selected = string.IsNullOrWhiteSpace(ifInvAudNo)
            ? audits.FirstOrDefault()
            : audits.FirstOrDefault(a => a.Code == ifInvAudNo.Trim());

        var inventories = await db.MstInventories.AsNoTracking().Where(i => i.FlagActive).OrderBy(i => i.InvCode).ToListAsync();
        var templates = await db.InvFAuditTemplateConfigs.AsNoTracking().OrderBy(t => t.TemplateCode).ToListAsync();

        if (selected == null)
        {
            return new AuditTemplateViewDto
            {
                AuditCodes = auditCodes,
                Inventories = inventories,
                Templates = templates
            };
        }

        var lines = await db.InvAuditLines.AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.AuditId == selected.Id)
            .OrderBy(l => l.Id)
            .ToListAsync();

        var lotCount = await db.InvAuditLots.AsNoTracking().CountAsync(x => x.AuditId == selected.Id);
        var serialCount = await db.InvAuditSerials.AsNoTracking().CountAsync(x => x.AuditId == selected.Id);
        var whCode = (await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == selected.WarehouseId))?.Code ?? "";

        return new AuditTemplateViewDto
        {
            IF_InvAudNo = selected.Code,
            Status = FormStatusToSkycic(selected.Status),
            InvCodeAudit = whCode,
            AuditCodes = auditCodes,
            Inventories = inventories,
            Templates = templates,
            AuditLines = lines,
            LotCount = lotCount,
            SerialCount = serialCount
        };
    }

    public async Task<InvFAuditTemplateConfig> SaveAuditTemplateAsync(AuditTemplateSaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.TemplateCode) || string.IsNullOrWhiteSpace(req.TemplateName))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, "Mã mẫu và tên mẫu kiểm kê không được để trống.");

        var code = req.TemplateCode.Trim().ToUpperInvariant();
        var invCode = req.InvCodeAudit?.Trim() ?? "";
        if (!string.IsNullOrEmpty(invCode))
        {
            var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == invCode)
                ?? throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryNotFound, $"Không tìm thấy kho '{invCode}'.");
            if (!inv.FlagActive)
                throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryStatusNotMatched, $"Kho '{invCode}' đang ngừng hoạt động.");
        }

        var cur = await db.InvFAuditTemplateConfigs.FirstOrDefaultAsync(t => t.TemplateCode == code);
        if (cur == null)
        {
            cur = new InvFAuditTemplateConfig
            {
                OrgId = tenant.OrgId,
                TemplateCode = code,
                TemplateName = req.TemplateName.Trim(),
                InvCodeAudit = invCode,
                DefaultInventoryAction = string.IsNullOrWhiteSpace(req.DefaultInventoryAction) ? "NORMAL" : req.DefaultInventoryAction.Trim().ToUpperInvariant(),
                DefaultFlagExist = req.DefaultFlagExist,
                DefaultFlagAudit = req.DefaultFlagAudit,
                IncludeLot = req.IncludeLot,
                IncludeSerial = req.IncludeSerial,
                Remark = req.Remark?.Trim(),
                FlagActive = req.FlagActive,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = actor
            };
            db.InvFAuditTemplateConfigs.Add(cur);
        }
        else
        {
            cur.TemplateName = req.TemplateName.Trim();
            cur.InvCodeAudit = invCode;
            cur.DefaultInventoryAction = string.IsNullOrWhiteSpace(req.DefaultInventoryAction) ? "NORMAL" : req.DefaultInventoryAction.Trim().ToUpperInvariant();
            cur.DefaultFlagExist = req.DefaultFlagExist;
            cur.DefaultFlagAudit = req.DefaultFlagAudit;
            cur.IncludeLot = req.IncludeLot;
            cur.IncludeSerial = req.IncludeSerial;
            cur.Remark = req.Remark?.Trim();
            cur.FlagActive = req.FlagActive;
            cur.LogLUDTimeUTC = DateTime.UtcNow;
            cur.LogLUBy = actor;
        }
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<InvFAuditTemplateConfig> UpdateAuditTemplatePartialAsync(int id, AuditTemplatePartialReq req, string actor)
    {
        var cur = await db.InvFAuditTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, $"Không tìm thấy mẫu kiểm kê #{id}.");

        if (req.TemplateName != null) cur.TemplateName = req.TemplateName.Trim();
        if (req.InvCodeAudit != null)
        {
            var invCode = req.InvCodeAudit.Trim();
            if (!string.IsNullOrEmpty(invCode))
            {
                var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == invCode)
                    ?? throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryNotFound, $"Không tìm thấy kho '{invCode}'.");
                if (!inv.FlagActive)
                    throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryStatusNotMatched, $"Kho '{invCode}' đang ngừng hoạt động.");
            }
            cur.InvCodeAudit = invCode;
        }
        if (req.DefaultInventoryAction != null) cur.DefaultInventoryAction = req.DefaultInventoryAction.Trim().ToUpperInvariant();
        if (req.DefaultFlagExist.HasValue) cur.DefaultFlagExist = req.DefaultFlagExist.Value;
        if (req.DefaultFlagAudit.HasValue) cur.DefaultFlagAudit = req.DefaultFlagAudit.Value;
        if (req.IncludeLot.HasValue) cur.IncludeLot = req.IncludeLot.Value;
        if (req.IncludeSerial.HasValue) cur.IncludeSerial = req.IncludeSerial.Value;
        if (req.Remark != null) cur.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;
        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<int> ApplyAuditTemplateToAuditAsync(string templateCode, string ifInvAudNo, string actor)
    {
        if (string.IsNullOrWhiteSpace(templateCode) || string.IsNullOrWhiteSpace(ifInvAudNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, "Cần chỉ định mã mẫu và số phiếu kiểm kê.");

        var tmplCode = templateCode.Trim().ToUpperInvariant();
        var audNo = ifInvAudNo.Trim();

        var tmpl = await db.InvFAuditTemplateConfigs.FirstOrDefaultAsync(t => t.TemplateCode == tmplCode)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, $"Không tìm thấy mẫu kiểm kê '{tmplCode}'.");
        if (!tmpl.FlagActive)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_StatusNotMatched, $"Mẫu kiểm kê '{tmplCode}' đang ngừng hoạt động.");

        var audit = await db.InvAudits.FirstOrDefaultAsync(a => a.Code == audNo)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, $"Không tìm thấy phiếu kiểm kê '{audNo}'.");

        if (audit.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InvAudit_CheckDB_StatusNotMatched, $"Phiếu kiểm kê '{audNo}' ở trạng thái {FormStatusToSkycic(audit.Status)}, chỉ áp dụng mẫu khi PENDING.");

        var lines = await db.InvAuditLines.Where(l => l.AuditId == audit.Id).ToListAsync();
        if (lines.Count == 0) return 0;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            foreach (var l in lines)
            {
                l.InventoryAction = tmpl.DefaultInventoryAction;
                l.FlagExist = tmpl.DefaultFlagExist;
                l.FlagAudit = tmpl.DefaultFlagAudit;
                if (!string.IsNullOrWhiteSpace(tmpl.InvCodeAudit))
                    l.InvCodeActual = tmpl.InvCodeAudit;
                l.LogLuAt = DateTime.UtcNow;
                l.LogLuBy = actor;
            }
            audit.UpdatedAt = DateTime.UtcNow;
            audit.UpdatedBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return lines.Count;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 6: InvF_InventoryCusReturn/showOptionProductInOrder.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<OptionProductInOrderViewDto> GetOptionProductInOrderAsync(
        string? customerCodeSys, string? ifInvOutNo, string? ifInvCusReturnNo, string? q, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.DocLines.AsNoTracking()
            .Include(l => l.Doc)
            .Include(l => l.Product)
            .Where(l => l.Doc.Type == DocType.Out && l.Doc.Status == DocStatus.Posted);

        if (!string.IsNullOrWhiteSpace(customerCodeSys))
        {
            var cc = customerCodeSys.Trim();
            var matchedCustomerCode = await db.Customers.AsNoTracking()
                .Where(c => c.CustomerCode == cc || c.CustomerCodeSys == cc)
                .Select(c => c.CustomerCode)
                .FirstOrDefaultAsync();
            query = string.IsNullOrEmpty(matchedCustomerCode)
                ? query.Where(l => l.Doc.CustomerCode == cc)
                : query.Where(l => l.Doc.CustomerCode == cc || l.Doc.CustomerCode == matchedCustomerCode);
        }
        if (!string.IsNullOrWhiteSpace(ifInvOutNo))
        {
            var outNo = ifInvOutNo.Trim();
            query = query.Where(l => l.Doc.Code == outNo);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{EscapeLike(q.Trim())}%";
            query = query.Where(l =>
                EF.Functions.Like(l.Product.Code, pat, "\\")
                || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, pat, "\\"))
                || EF.Functions.Like(l.Product.Name, pat, "\\")
                || EF.Functions.Like(l.Doc.Code, pat, "\\"));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var rawLines = await query
            .AsNoTracking()
            .OrderByDescending(l => l.DocId)
            .ThenBy(l => l.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rawLines.Select(l => new OptionProductInOrderRowDto
        {
            IF_InvOutNo = l.Doc.Code,
            CustomerCodeSys = l.Doc.CustomerCode ?? "",
            ProductCode = l.Product.Code,
            ProductCodeBase = l.Product.ProductCodeBase ?? l.Product.Code,
            ProductCodeUser = l.Product.ProductCodeUser ?? l.Product.Code,
            ProductName = l.Product.Name,
            UnitCode = l.UnitCode ?? l.Product.Uom,
            UnitName = l.UnitCode ?? l.Product.Uom,
            UPCusReturn = l.UnitPrice > 0 ? l.UnitPrice : l.Product.SalePrice,
            Qty = l.Quantity,
            FlagLot = l.FlagLot || l.Product.FlagLot,
            FlagSerial = l.FlagSerial || l.Product.FlagSerial,
            ValConvert = l.Product.ValConvert > 0 ? l.Product.ValConvert : 1m
        }).ToList();

        var customers = await db.Customers.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync();
        var outDocCodes = await db.Docs.AsNoTracking().Where(d => d.Type == DocType.Out && d.Status == DocStatus.Posted).OrderByDescending(d => d.Id).Select(d => d.Code).ToListAsync();
        var cusRetCodes = await db.InvCusReturns.AsNoTracking().OrderByDescending(d => d.Status == InvFormStatus.Pending).ThenByDescending(d => d.Id).Select(d => d.Code).ToListAsync();

        return new OptionProductInOrderViewDto
        {
            CustomerCodeSys = customerCodeSys,
            IF_InvOutNo = ifInvOutNo,
            IF_InvCusReturnNo = string.IsNullOrWhiteSpace(ifInvCusReturnNo) ? cusRetCodes.FirstOrDefault() : ifInvCusReturnNo.Trim(),
            Q = q,
            Paged = new PagedResultW8<OptionProductInOrderRowDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            },
            Customers = customers,
            OutDocCodes = outDocCodes,
            CusReturnCodes = cusRetCodes
        };
    }

    public async Task<int> ApplyOptionProductInOrderAsync(string ifInvCusReturnNo, string? ifInvOutNo, List<string> productCodes, string actor)
    {
        if (string.IsNullOrWhiteSpace(ifInvCusReturnNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, "Số phiếu KH trả hàng không được để trống.");

        var retNo = ifInvCusReturnNo.Trim();
        var doc = await db.InvCusReturns.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Code == retNo)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{retNo}'.");

        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{retNo}' ở trạng thái {FormStatusToSkycic(doc.Status)}, chỉ thêm hàng hóa khi PENDING.");

        var codes = (productCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (codes.Count == 0)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, "Chưa chọn hàng hóa nào để áp dụng.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var added = 0;
            foreach (var pc in codes)
            {
                var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc)
                    ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pc}'.");
                if (!prod.FlagActive)
                    throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{pc}' đang ngừng hoạt động.");

                StockDocLine? outLine = null;
                if (!string.IsNullOrWhiteSpace(ifInvOutNo))
                {
                    var outNo = ifInvOutNo.Trim();
                    outLine = await db.DocLines.Include(l => l.Doc).FirstOrDefaultAsync(l => l.Doc.Code == outNo && l.Doc.Type == DocType.Out && l.Doc.Status == DocStatus.Posted && l.ProductId == prod.Id);
                }

                var exists = doc.Lines.FirstOrDefault(l => l.ProductId == prod.Id);
                var up = outLine?.UnitPrice > 0 ? outLine.UnitPrice : prod.SalePrice;
                if (exists == null)
                {
                    var vatRate = prod.VatRate;
                    var valCus = up * 1m;
                    var valVat = Math.Round(valCus * vatRate / 100m, 2);
                    db.InvCusReturnLines.Add(new InvCusReturnLine
                    {
                        OrgId = tenant.OrgId,
                        CusReturnId = doc.Id,
                        ProductId = prod.Id,
                        ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                        ActualLocation = outLine?.ActualLocation,
                        Qty = 1m,
                        UnitCode = prod.Uom,
                        UpCusReturn = up,
                        UpCusReturnDesc = 0m,
                        VatRateCode = prod.VatRateCode ?? "VAT10",
                        VatRate = vatRate,
                        ValCusReturn = valCus,
                        ValVat = valVat,
                        ValCusReturnAfterDesc = valCus + valVat,
                        StatusDtl = "PENDING",
                        FlagLot = prod.FlagLot,
                        FlagSerial = prod.FlagSerial,
                        LogLuAt = DateTime.UtcNow,
                        LogLuBy = actor
                    });
                    added++;
                }
            }

            await db.SaveChangesAsync();

            var allLines = await db.InvCusReturnLines.AsNoTracking().Where(l => l.CusReturnId == doc.Id).ToListAsync();
            doc.TotalValCusReturn = allLines.Sum(x => x.ValCusReturn);
            doc.TotalValCusReturnDesc = allLines.Sum(x => x.ValCusReturnDesc);
            doc.TotalValVat = allLines.Sum(x => x.ValVat);
            doc.TotalValCusReturnAfterDesc = allLines.Sum(x => x.ValCusReturnAfterDesc);
            doc.UpdatedAt = DateTime.UtcNow;
            doc.UpdatedBy = actor;
            await db.SaveChangesAsync();

            await tx.CommitAsync();
            return added;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 7: InvFInventoryReturnSup/showOptionProductInInvIn.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<OptionProductInInvInViewDto> GetOptionProductInInvInAsync(
        string? customerCodeSys, string? ifInvInNo, string? ifInvReturnSupNo, string? q, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.DocLines.AsNoTracking()
            .Include(l => l.Doc)
            .Include(l => l.Product)
            .Where(l => l.Doc.Type == DocType.In && l.Doc.Status == DocStatus.Posted);

        if (!string.IsNullOrWhiteSpace(customerCodeSys))
        {
            var cc = customerCodeSys.Trim();
            var matchedCustomerCode = await db.Customers.AsNoTracking()
                .Where(c => c.CustomerCode == cc || c.CustomerCodeSys == cc)
                .Select(c => c.CustomerCode)
                .FirstOrDefaultAsync();
            query = string.IsNullOrEmpty(matchedCustomerCode)
                ? query.Where(l => l.Doc.CustomerCode == cc)
                : query.Where(l => l.Doc.CustomerCode == cc || l.Doc.CustomerCode == matchedCustomerCode);
        }
        if (!string.IsNullOrWhiteSpace(ifInvInNo))
        {
            var inNo = ifInvInNo.Trim();
            query = query.Where(l => l.Doc.Code == inNo);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{EscapeLike(q.Trim())}%";
            query = query.Where(l =>
                EF.Functions.Like(l.Product.Code, pat, "\\")
                || (l.Product.ProductCodeUser != null && EF.Functions.Like(l.Product.ProductCodeUser, pat, "\\"))
                || EF.Functions.Like(l.Product.Name, pat, "\\")
                || EF.Functions.Like(l.Doc.Code, pat, "\\"));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var rawLines = await query
            .AsNoTracking()
            .OrderByDescending(l => l.DocId)
            .ThenBy(l => l.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = rawLines.Select(l => new OptionProductInInvInRowDto
        {
            IF_InvInNo = l.Doc.Code,
            CustomerCodeSys = l.Doc.CustomerCode ?? "",
            ProductCode = l.Product.Code,
            ProductCodeBase = l.Product.ProductCodeBase ?? l.Product.Code,
            ProductCodeUser = l.Product.ProductCodeUser ?? l.Product.Code,
            ProductName = l.Product.Name,
            UnitCode = l.UnitCode ?? l.Product.Uom,
            UPIn = l.UnitPrice > 0 ? l.UnitPrice : l.Product.CostPrice,
            Qty = l.Quantity,
            FlagLot = l.FlagLot || l.Product.FlagLot,
            FlagSerial = l.FlagSerial || l.Product.FlagSerial,
            ValConvert = l.Product.ValConvert > 0 ? l.Product.ValConvert : 1m
        }).ToList();

        var suppliers = await db.Customers.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync();
        var inDocCodes = await db.Docs.AsNoTracking().Where(d => d.Type == DocType.In && d.Status == DocStatus.Posted).OrderByDescending(d => d.Id).Select(d => d.Code).ToListAsync();
        var retSupCodes = await db.InvReturnSups.AsNoTracking().OrderByDescending(d => d.Status == InvFormStatus.Pending).ThenByDescending(d => d.Id).Select(d => d.Code).ToListAsync();

        return new OptionProductInInvInViewDto
        {
            CustomerCodeSys = customerCodeSys,
            IF_InvInNo = ifInvInNo,
            IF_InvReturnSupNo = string.IsNullOrWhiteSpace(ifInvReturnSupNo) ? retSupCodes.FirstOrDefault() : ifInvReturnSupNo.Trim(),
            Q = q,
            Paged = new PagedResultW8<OptionProductInInvInRowDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages
            },
            Suppliers = suppliers,
            InDocCodes = inDocCodes,
            ReturnSupCodes = retSupCodes
        };
    }

    public async Task<int> ApplyOptionProductInInvInAsync(string ifInvReturnSupNo, string? ifInvInNo, List<string> productCodes, string actor)
    {
        if (string.IsNullOrWhiteSpace(ifInvReturnSupNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound, "Số phiếu trả NCC không được để trống.");

        var docNo = ifInvReturnSupNo.Trim();
        var doc = await db.InvReturnSups.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Code == docNo)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu trả NCC '{docNo}'.");

        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' ở trạng thái {FormStatusToSkycic(doc.Status)}, chỉ thêm hàng hóa khi PENDING.");

        var codes = (productCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (codes.Count == 0)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues, "Chưa chọn hàng hóa nào để áp dụng.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var added = 0;
            foreach (var pc in codes)
            {
                var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc)
                    ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pc}'.");
                if (!prod.FlagActive)
                    throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{pc}' đang ngừng hoạt động.");

                StockDocLine? inLine = null;
                if (!string.IsNullOrWhiteSpace(ifInvInNo))
                {
                    var inNo = ifInvInNo.Trim();
                    inLine = await db.DocLines.Include(l => l.Doc).FirstOrDefaultAsync(l => l.Doc.Code == inNo && l.Doc.Type == DocType.In && l.Doc.Status == DocStatus.Posted && l.ProductId == prod.Id);
                }

                var exists = doc.Lines.FirstOrDefault(l => l.ProductId == prod.Id);
                var up = inLine?.UnitPrice > 0 ? inLine.UnitPrice : prod.CostPrice;
                if (exists == null)
                {
                    db.InvReturnSupLines.Add(new InvReturnSupLine
                    {
                        OrgId = tenant.OrgId,
                        ReturnSupId = doc.Id,
                        ProductId = prod.Id,
                        ActualLocation = inLine?.ActualLocation,
                        Qty = 1m,
                        QtyTotalOk = inLine?.Quantity ?? 1m,
                        UpInv = prod.CostPrice,
                        UpIn = up,
                        UpReturnSup = up,
                        ValReturnSup = up,
                        UnitCode = prod.Uom,
                        StatusDtl = "PENDING",
                        FlagLot = prod.FlagLot,
                        FlagSerial = prod.FlagSerial,
                        LogLuAt = DateTime.UtcNow,
                        LogLuBy = actor
                    });
                    added++;
                }
            }

            await db.SaveChangesAsync();

            var allLines = await db.InvReturnSupLines.AsNoTracking().Where(l => l.ReturnSupId == doc.Id).ToListAsync();
            var total = allLines.Sum(x => x.ValReturnSup);
            doc.TotalValReturnSup = total;
            doc.TotalValReturnSupAfterDesc = Math.Max(0, total - doc.TotalValReturnSupDesc);
            doc.LogLuAt = DateTime.UtcNow;
            doc.LogLuBy = actor;
            await db.SaveChangesAsync();

            await tx.CommitAsync();
            return added;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 8: InvF_InventoryIn/showInvCodeInActual_Old.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<InvInActualOldViewDto> GetInvInActualOldAsync(string? ifInvInNo, string? productCode, string? flagHideBtn)
    {
        var inDocs = await db.Docs.AsNoTracking()
            .Where(d => d.Type == DocType.In)
            .OrderByDescending(d => d.Status == DocStatus.Draft)
            .ThenByDescending(d => d.Id)
            .ToListAsync();
        var docCodes = inDocs.Select(d => d.Code).ToList();

        var selectedDoc = string.IsNullOrWhiteSpace(ifInvInNo)
            ? inDocs.FirstOrDefault()
            : inDocs.FirstOrDefault(d => d.Code == ifInvInNo.Trim());

        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync();
        var invs = await db.MstInventories.AsNoTracking().Where(i => i.FlagActive).OrderBy(i => i.InvCode).ToListAsync();

        var selProd = string.IsNullOrWhiteSpace(productCode)
            ? products.FirstOrDefault()
            : products.FirstOrDefault(p => p.Code == productCode.Trim());

        if (selectedDoc == null || selProd == null)
        {
            return new InvInActualOldViewDto
            {
                IF_InvInNo = selectedDoc?.Code ?? "",
                IF_InvInStatus = selectedDoc == null ? "PENDING" : DocStatusToSkycic(selectedDoc.Status),
                FlagHideBtn = flagHideBtn == "1" || (selectedDoc != null && selectedDoc.Status != DocStatus.Draft),
                ProductCode = selProd?.Code ?? "",
                ProductName = selProd?.Name ?? "",
                InDocCodes = docCodes,
                Products = products,
                ListInvCodeIn = invs
            };
        }

        var lines = await db.DocLines.AsNoTracking()
            .Where(l => l.DocId == selectedDoc.Id && l.ProductId == selProd.Id)
            .OrderBy(l => l.Id)
            .ToListAsync();

        return new InvInActualOldViewDto
        {
            IF_InvInNo = selectedDoc.Code,
            IF_InvInStatus = DocStatusToSkycic(selectedDoc.Status),
            FlagHideBtn = flagHideBtn == "1" || selectedDoc.Status != DocStatus.Draft,
            ProductCode = selProd.Code,
            ProductName = selProd.Name,
            InDocCodes = docCodes,
            Products = products,
            ListInvCodeIn = invs,
            Rows = lines.Select(l => new InvInActualOldRowDto
            {
                LineId = l.Id,
                InvCodeInActual = l.ActualLocation ?? "",
                Qty = l.Quantity,
                UnitPrice = l.UnitPrice,
                UnitCode = l.UnitCode ?? selProd.Uom
            }).ToList()
        };
    }

    public async Task<InvInActualOldViewDto> SaveInvInLocationsOldAsync(InvInActualOldSaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.IF_InvInNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_InvInNoNotFound, "Số phiếu nhập kho không được để trống.");
        if (string.IsNullOrWhiteSpace(req.ProductCode))
            throw new SkycicBizException(Wave8ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, "Mã hàng hóa không được để trống.");

        var docNo = req.IF_InvInNo.Trim();
        var pc = req.ProductCode.Trim();
        var doc = await db.Docs.FirstOrDefaultAsync(d => d.Code == docNo && d.Type == DocType.In)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu nhập '{docNo}'.");

        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvalidStatus, $"Phiếu '{docNo}' ở trạng thái {DocStatusToSkycic(doc.Status)}, chỉ được phân bổ vị trí khi PENDING.");

        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc)
            ?? throw new SkycicBizException(Wave8ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pc}'.");
        if (!prod.FlagActive)
            throw new SkycicBizException(Wave8ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeFlagActiveNotMatch, $"Hàng hóa '{pc}' đang ngừng hoạt động.");

        var locs = req.Locations ?? [];
        if (locs.Count == 0)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound, "Phải có ít nhất 1 vị trí nhập kho.");

        var seenInv = new HashSet<string>(StringComparer.Ordinal);
        foreach (var loc in locs)
        {
            if (string.IsNullOrWhiteSpace(loc.InvCodeInActual))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid, "Mã vị trí nhập kho không được trống.");
            if (loc.Qty <= 0)
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvalidValues, $"Số lượng tại vị trí '{loc.InvCodeInActual}' phải > 0.");

            var code = loc.InvCodeInActual.Trim();
            if (!seenInv.Add(code))
                throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid, $"Không thể chọn trùng mã vị trí '{code}'.");

            var inv = await db.MstInventories.FirstOrDefaultAsync(i => i.InvCode == code)
                ?? throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryNotFound, $"Không tìm thấy kho/vị trí '{code}'.");
            if (!inv.FlagActive)
                throw new SkycicBizException(Wave8ErrorCodes.Mst_Inventory_CheckDB_InventoryStatusNotMatched, $"Vị trí '{code}' đang ngừng hoạt động.");
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // scoped=true theo đúng ProductCode đang chỉnh — bảo vệ dòng của sản phẩm khác
            var curLines = await db.DocLines.Where(l => l.DocId == doc.Id && l.ProductId == prod.Id).ToListAsync();
            var basePrice = curLines.FirstOrDefault()?.UnitPrice ?? prod.CostPrice;
            var baseVat = curLines.FirstOrDefault()?.VatRate ?? prod.VatRate;
            db.DocLines.RemoveRange(curLines);

            foreach (var loc in locs)
            {
                var val = loc.Qty * basePrice;
                var valVat = Math.Round(val * baseVat / 100m, 2);
                db.DocLines.Add(new StockDocLine
                {
                    OrgId = tenant.OrgId,
                    DocId = doc.Id,
                    ProductId = prod.Id,
                    Quantity = loc.Qty,
                    UnitPrice = basePrice,
                    ActualLocation = loc.InvCodeInActual.Trim(),
                    ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                    UnitCode = prod.Uom,
                    VatRate = baseVat,
                    ValBeforeVat = val,
                    ValVat = valVat,
                    ValAfterDesc = val + valVat,
                    ValAfterVat = val + valVat,
                    StatusDtl = "PENDING",
                    FlagLot = prod.FlagLot,
                    FlagSerial = prod.FlagSerial,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = actor
                });
            }

            await db.SaveChangesAsync();

            var allLines = await db.DocLines.AsNoTracking().Where(l => l.DocId == doc.Id).ToListAsync();
            doc.TotalValBeforeVat = allLines.Sum(x => x.ValBeforeVat);
            doc.TotalValVat = allLines.Sum(x => x.ValVat);
            doc.TotalValAfterDesc = allLines.Sum(x => x.ValAfterDesc);
            doc.TotalValAfterVat = allLines.Sum(x => x.ValAfterVat);
            await db.SaveChangesAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return await GetInvInActualOldAsync(docNo, pc, null);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 9: InvF_InventoryIn/Scripts.cshtml
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<InvInScriptsViewDto> GetInvInScriptsAsync(string? ifInvInNo, string? viewType)
    {
        var inDocs = await db.Docs.AsNoTracking()
            .Where(d => d.Type == DocType.In)
            .OrderByDescending(d => d.Status == DocStatus.Draft)
            .ThenByDescending(d => d.Id)
            .ToListAsync();
        var docCodes = inDocs.Select(d => d.Code).ToList();

        var doc = string.IsNullOrWhiteSpace(ifInvInNo)
            ? inDocs.FirstOrDefault()
            : inDocs.FirstOrDefault(d => d.Code == ifInvInNo.Trim());

        if (doc == null)
        {
            return new InvInScriptsViewDto
            {
                ViewType = string.IsNullOrWhiteSpace(viewType) ? "edit" : viewType.Trim(),
                InDocCodes = docCodes
            };
        }

        var lines = await db.DocLines.AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.DocId == doc.Id)
            .OrderBy(l => l.Id)
            .ToListAsync();

        var toWhCode = doc.ToWarehouseId.HasValue
            ? (await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == doc.ToWarehouseId.Value))?.Code
            : null;

        var lineDtos = lines.Select(l => new InvInScriptsLineDto
        {
            LineId = l.Id,
            ProductCode = l.Product.Code,
            ProductName = l.Product.Name,
            InvCodeInActual = l.ActualLocation ?? "",
            Qty = l.Quantity,
            UPIn = l.UnitPrice,
            ValInAfterDesc = l.ValAfterDesc > 0 ? l.ValAfterDesc : l.Quantity * l.UnitPrice,
            UnitCode = l.UnitCode ?? l.Product.Uom,
            StatusDtl = l.StatusDtl ?? DocStatusToSkycic(doc.Status)
        }).ToList();

        return new InvInScriptsViewDto
        {
            IF_InvInNo = doc.Code,
            IF_InvInStatus = DocStatusToSkycic(doc.Status),
            ViewType = string.IsNullOrWhiteSpace(viewType) ? (doc.Status == DocStatus.Draft ? "edit" : "detail") : viewType.Trim(),
            InvCodeIn = toWhCode,
            InvInType = doc.InvType,
            CustomerCode = doc.CustomerCode,
            CustomerName = doc.PartnerName,
            FlagQr = doc.FlagQr,
            FlagSynced = doc.FlagSynced,
            TotalQty = lineDtos.Sum(x => x.Qty),
            TotalValIn = lineDtos.Sum(x => x.ValInAfterDesc),
            InDocCodes = docCodes,
            Lines = lineDtos
        };
    }

    public async Task<InvInScriptsViewDto> ChangeInvInStatusAsync(InvInStatusChangeReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.IF_InvInNo))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_InvInNoNotFound, "Số phiếu nhập kho không được để trống.");

        var docNo = req.IF_InvInNo.Trim();
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Code == docNo && d.Type == DocType.In)
            ?? throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu nhập '{docNo}'.");

        var target = (req.TargetStatus ?? "").Trim().ToUpperInvariant();
        if (target is not ("APPROVE" or "CANCEL"))
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvalidStatus, $"Trạng thái đích '{req.TargetStatus}' không hợp lệ (chỉ hỗ trợ APPROVE hoặc CANCEL).");

        // Khóa đúng ma trận trạng thái V10 (InvF_InventoryIn_ApprX & InvF_InventoryIn_CancelX): chỉ PENDING -> APPROVE / CANCEL
        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_StatusNotMatched, $"Chỉ phiếu PENDING mới được chuyển sang {target} (hiện tại: {DocStatusToSkycic(doc.Status)}).");
        if (target == "APPROVE" && doc.Lines.Count == 0)
            throw new SkycicBizException(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound, $"Phiếu '{docNo}' chưa có dòng hàng hóa nào để duyệt.");

        if (req.FlagQr.HasValue) doc.FlagQr = req.FlagQr.Value;
        if (req.FlagSynced.HasValue) doc.FlagSynced = req.FlagSynced.Value;
        if (req.Remark != null) doc.Note = req.Remark.Trim();

        doc.Status = target == "APPROVE" ? DocStatus.Posted : DocStatus.Cancelled;
        foreach (var l in doc.Lines)
        {
            l.StatusDtl = target;
            l.LogLuAt = DateTime.UtcNow;
            l.LogLuBy = actor;
        }
        await db.SaveChangesAsync();

        return await GetInvInScriptsAsync(docNo, null);
    }
}
