using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// SERVICE LAYER — TURBO-B WAVE 6 (12 MÀN HÌNH CANONICAL)
// Tách file TurboBWave6* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

#region DTOs & Request Models

public sealed class LicenseDashboardDto
{
    public List<InvoiceTempInvoice> TempInvoices { get; set; } = [];
    public List<OsInosOrgLicense> OrgLicenses { get; set; } = [];
    public int TotalQty { get; set; }
    public int TotalQtyUsed { get; set; }
    public int TotalQtyIssued { get; set; }
    public int RemainingQty { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public string? MstFilter { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; } = 1;
}

public sealed class InvoiceTempInvoiceCreateReq
{
    public string? TInvoiceCode { get; set; }
    public string? MST { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? InvoiceType { get; set; }
    public string? TInvoiceName { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? NNTName { get; set; }
    public int StartInvoiceNo { get; set; } = 1;
    public int EndInvoiceNo { get; set; } = 100;
    public int QtyUsed { get; set; }
    public string? Remark { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class InvoiceTempInvoicePartialReq
{
    public string? PaymentMethodCode { get; set; }
    public string? InvoiceType { get; set; }
    public string? TInvoiceName { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? EffDateStart { get; set; }
    public string? EffDateEnd { get; set; }
    public string? NNTName { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
    public int? QtyUsed { get; set; }
    public string? TInvoiceStatus { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class BuyInvoiceLicenseReq
{
    public string? Mst { get; set; }
    public string? NntName { get; set; }
    public int InitAccountQty { get; set; }
    public int Pack200Qty { get; set; }
    public int Pack500Qty { get; set; }
    public int Pack1000Qty { get; set; }
}

public sealed class BuyInvoiceLicenseResult
{
    public OsInosOrgLicense License { get; set; } = new();
    public InvoiceTempInvoice TempInvoice { get; set; } = new();
    public int QtyInvoices { get; set; }
    public decimal TotalCost { get; set; }
}

public sealed class CusReturnInfoViewDto
{
    public string ViewType { get; set; } = "create";
    public InvCusReturn Header { get; set; } = new();
    public List<InvCusReturn> AllDocs { get; set; } = [];
    public List<Customer> Customers { get; set; } = [];
    public List<Warehouse> Warehouses { get; set; } = [];
    public List<InvCusReturnLine> Lines { get; set; } = [];
}

public sealed class CusReturnInfoSaveReq
{
    public string? IF_InvCusReturnNo { get; set; }
    public string? InvInType { get; set; }
    public string CustomerCode { get; set; } = "";
    public string InvCodeIn { get; set; } = "";
    public string? InvoiceNo { get; set; }
    public string? RefNo { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefType { get; set; }
    public string? Remark { get; set; }
}

public sealed class CusReturnInfoPartialReq
{
    public string? InvInType { get; set; }
    public string? CustomerCode { get; set; }
    public string? InvCodeIn { get; set; }
    public string? InvoiceNo { get; set; }
    public string? RefNo { get; set; }
    public string? RefNoSys { get; set; }
    public string? RefType { get; set; }
    public string? Remark { get; set; }
}

public sealed class CusReturnLotRowDto
{
    public int Id { get; set; }
    public string IF_InvCusReturnNo { get; set; } = "";
    public string InvCodeInActual { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string ProductionDate { get; set; } = "";
    public string ExpiredDate { get; set; } = "";
    public int ValDateExpired { get; set; }
    public decimal Qty { get; set; }
    public string IF_InvCusReturnILStatus { get; set; } = "PENDING";
}

public sealed class SaveCusReturnLotsReq
{
    public string IF_InvCusReturnNo { get; set; } = "";
    public List<CusReturnLotInputItem> Lots { get; set; } = [];
}

public sealed class CusReturnLotInputItem
{
    public string ProductCode { get; set; } = "";
    public string? InvCodeInActual { get; set; }
    public string ProductLotNo { get; set; } = "";
    public string? ProductionDate { get; set; }
    public string? ExpiredDate { get; set; }
    public decimal Qty { get; set; }
}

public sealed class ExportCrossCoverDto
{
    public string ProductCodeRoot { get; set; } = "";
    public string mp_root_ProductCodeUser { get; set; } = "";
    public string mp_root_ProductName { get; set; } = "";
    public string mp_root_ProductCodeBase { get; set; } = "";
    public string ProductType { get; set; } = "PRODUCT";
    public string ListInvCodeOutActual { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal QtyOut { get; set; }
    public decimal QtyRemain { get; set; }
    public decimal QtyInv { get; set; }
    public string UnitCode { get; set; } = "";
    public decimal UPOut { get; set; }
    public decimal ValOutDesc { get; set; }
    public decimal ValOutAfterDesc { get; set; }
    public string? Remark { get; set; }
    public string FlagLot { get; set; } = "0";
    public string FlagSerial { get; set; } = "0";
    public decimal ValConvert { get; set; } = 1m;
    public List<ExportCrossUnitDto> lstUnitCodeUIByProduct { get; set; } = [];
}

public sealed class ExportCrossUnitDto
{
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string FlagSerial { get; set; } = "0";
    public string FlagLo { get; set; } = "0";
    public string UnitCode { get; set; } = "";
    public string InvCodeInActual { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal QtyOut { get; set; }
    public decimal QtyRemain { get; set; }
    public decimal QtyTotalOK { get; set; }
    public decimal SellPrice { get; set; }
    public decimal DiscountPrice { get; set; }
    public decimal ValOUTAfterDesc { get; set; }
    public string? Remark { get; set; }
    public decimal ValConvert { get; set; } = 1m;
}

public sealed class ExportCrossDtlDto
{
    public string ProductCode { get; set; } = "";
    public string InvCodeOutActual { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal QtyInv { get; set; }
    public string UnitCode { get; set; } = "";
}

public sealed class ExportCrossLotDto
{
    public string InvCodeOutActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductLotNo { get; set; } = "";
    public string ProductionDate { get; set; } = "";
    public string ExpiredDate { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal QtyInv { get; set; }
}

public sealed class ExportCrossSerialDto
{
    public string InvCodeOutActual { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string SerialNo { get; set; } = "";
}

public sealed class ExportCrossDocSummaryDto
{
    public string Code { get; set; } = "";
    public string SkycicStatus { get; set; } = "PENDING";
    public string? WarehouseName { get; set; }
    public string? InvOutNoRoot { get; set; }
}

public sealed class ExportCrossTableViewDto
{
    public string IF_InvOutNo { get; set; } = "";
    public string Status { get; set; } = "PENDING";
    public string ViewType { get; set; } = "exportcross";
    public string WarehouseName { get; set; } = "";
    public List<ExportCrossDocSummaryDto> OutDocs { get; set; } = [];
    public List<ExportCrossCoverDto> CoverRows { get; set; } = [];
    public List<ExportCrossDtlDto> DtlRows { get; set; } = [];
    public List<ExportCrossLotDto> LotRows { get; set; } = [];
    public List<ExportCrossSerialDto> SerialRows { get; set; } = [];
    public decimal TotalQty { get; set; }
}

public sealed class SaveExportCrossLineReq
{
    public string IF_InvOutNo { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public int Qty { get; set; }
    public decimal? UPOut { get; set; }
    public decimal? ValOutDesc { get; set; }
    public string? InvCodeOutActual { get; set; }
    public string? Remark { get; set; }
}

public sealed class ProductLoadDataItemDto
{
    public int ProductId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string? ProductNameEN { get; set; }
    public string ProductType { get; set; } = "PRODUCT";
    public string? mpt_ProductTypeName { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? mpg_ProductGrpName { get; set; }
    public string? BrandCode { get; set; }
    public string? mb_BrandName { get; set; }
    public string ProductLevelSys { get; set; } = "ROOTPRD";
    public string ProductDelType { get; set; } = "BASEPRD";
    public string? ProductCodeBase { get; set; }
    public string? ProductCodeRoot { get; set; }
    public Guid OrgID { get; set; }
    public string NetworkID { get; set; } = "NET-HTC-01";
    public string UnitCode { get; set; } = "";
    public string mu_UnitName { get; set; } = "";
    public string FlagBuy { get; set; } = "1";
    public string FlagSell { get; set; } = "1";
    public string FlagSerial { get; set; } = "0";
    public string FlagLot { get; set; } = "0";
    public string FlagActive { get; set; } = "1";
    public decimal UPBuy { get; set; }
    public decimal UPSell { get; set; }
    public string? ProductBarCode { get; set; }
    public string? ProductStd { get; set; }
    public string? ProductExpiry { get; set; }
    public string? ProductOrigin { get; set; }
    public string? ProductQuyCach { get; set; }
    public int QtyMinSt { get; set; }
    public int QtyEffSt { get; set; }
    public int QtyMaxSt { get; set; }
    public decimal ValConvert { get; set; } = 1m;
}

public sealed class ProductLoadDataGroupDto
{
    public string Idx { get; set; } = "0";
    public List<ProductLoadDataItemDto> LstPrdBase { get; set; } = [];
    public List<ProductLoadDataItemDto> LstPrdLeve2 { get; set; } = [];
}

public sealed class MstAreaTreeDto
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string AreaCode { get; set; } = "";
    public string? NetworkID { get; set; }
    public string AreaCodeParent { get; set; } = "ALL";
    public string? AreaBUCode { get; set; }
    public string? AreaBUPattern { get; set; }
    public int AreaLevel { get; set; }
    public string AreaName { get; set; } = "";
    public string? AreaDesc { get; set; }
    public bool FlagActive { get; set; }
    public int HLevel { get; set; }
    public string HlevelTitle { get; set; } = "";
    public string HlevelCode { get; set; } = "";
    public bool Selected { get; set; }
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

public sealed class MstAreaCreateReq
{
    public string? AreaCode { get; set; }
    public string? AreaCodeParent { get; set; }
    public string AreaName { get; set; } = "";
    public string? AreaDesc { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class MstAreaPartialReq
{
    public string? AreaCodeParent { get; set; }
    public string? AreaName { get; set; }
    public string? AreaDesc { get; set; }
    public int? AreaLevel { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstCustomerGroupCreateReq
{
    public string? CustomerGrpCode { get; set; }
    public string? CustomerGrpCodeParent { get; set; }
    public string CustomerGrpName { get; set; } = "";
    public string? CustomerGrpDesc { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class MstCustomerGroupPartialReq
{
    public string? CustomerGrpCodeParent { get; set; }
    public string? CustomerGrpName { get; set; }
    public string? CustomerGrpDesc { get; set; }
    public int? CustomerGrpLevel { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstCustomerSourceCreateReq
{
    public string? CustomerSourceCode { get; set; }
    public string? CustomerSourceCodeParent { get; set; }
    public string CustomerSourceName { get; set; } = "";
    public string? CustomerSourceDesc { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class MstCustomerSourcePartialReq
{
    public string? CustomerSourceCodeParent { get; set; }
    public string? CustomerSourceName { get; set; }
    public string? CustomerSourceDesc { get; set; }
    public int? CustomerSourceLevel { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstDistrictCreateReq
{
    public string DistrictCode { get; set; } = "";
    public string ProvinceCode { get; set; } = "";
    public string DistrictName { get; set; } = "";
    public bool FlagActive { get; set; } = true;
}

public sealed class MstDistrictPartialReq
{
    public string? ProvinceCode { get; set; }
    public string? DistrictName { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class MstGovIdTypeCreateReq
{
    public string GovIDType { get; set; } = "";
    public string GovIDTypeName { get; set; } = "";
    public string? Remark { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class MstGovIdTypePartialReq
{
    public string? GovIDTypeName { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

#endregion

public interface ITurboBWave6Service
{
    // Màn 1: Home/License
    Task<LicenseDashboardDto> GetLicenseDashboardAsync(DateTime? fromDate, DateTime? toDate, string? mst, int page = 1, int pageSize = 20);
    Task<InvoiceTempInvoice> CreateTempInvoiceAsync(InvoiceTempInvoiceCreateReq req, string actor);
    Task<InvoiceTempInvoice> UpdateTempInvoicePartialAsync(string tInvoiceCode, InvoiceTempInvoicePartialReq req, string actor);
    Task<BuyInvoiceLicenseResult> BuyInvoiceLicenseAsync(BuyInvoiceLicenseReq req, string actor);

    // Màn 2: InvF_InventoryCusReturn/Info_InvF_InventoryCusReturn
    Task<CusReturnInfoViewDto> GetCusReturnInfoAsync(string? ifInvCusReturnNo, bool createNew = false);
    Task<InvCusReturn> SaveCusReturnInfoAsync(CusReturnInfoSaveReq req, string actor);
    Task<InvCusReturn> UpdateCusReturnInfoPartialAsync(string ifInvCusReturnNo, CusReturnInfoPartialReq req, string actor);

    // Màn 3: InvF_InventoryCusReturn/LoadLot
    Task<List<CusReturnLotRowDto>> GetCusReturnLotsAsync(string? ifInvCusReturnNo, string? productCode);
    Task<List<CusReturnLotRowDto>> SaveCusReturnLotsAsync(SaveCusReturnLotsReq req, string actor);

    // Màn 4: InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross
    Task<ExportCrossTableViewDto> GetExportCrossTableAsync(string? ifInvOutNo);
    Task<ExportCrossTableViewDto> SaveExportCrossLineAsync(SaveExportCrossLineReq req, string actor);

    // Màn 5: Mst_Product/LoadData
    Task<List<ProductLoadDataGroupDto>> LoadProductHierarchyAsync(string? prcode, string? q);

    // Màn 6: LoadData/LoadMst_Area
    Task<List<MstAreaTreeDto>> GetAreaTreeAsync(string? q, string? selectedAreaCode = null, string? customerCodeSys = null, bool activeOnly = false);
    Task<MstArea> CreateAreaAsync(MstAreaCreateReq req, string actor);
    Task<MstArea> UpdateAreaPartialAsync(string areaCode, MstAreaPartialReq req, string actor);
    Task DeleteAreaAsync(string areaCode);

    // Màn 7: Sys_User/LoadMst_Customer
    Task<List<Customer>> LoadCustomersByMstAsync(string? mst, bool dealerOnly = true, string? q = null);

    // Màn 8: LoadData/LoadMst_CustomerGroup (parent + self-cycle)
    Task<List<MstCustomerGroup>> GetCustomerGroupsAsync(string? q = null, bool activeOnly = false);
    Task<MstCustomerGroup> CreateCustomerGroupAsync(MstCustomerGroupCreateReq req, string actor);
    Task<MstCustomerGroup> UpdateCustomerGroupPartialAsync(string code, MstCustomerGroupPartialReq req, string actor);
    Task DeleteCustomerGroupAsync(string code);

    // Màn 9: LoadData/LoadMst_CustomerSource (parent + self-cycle)
    Task<List<MstCustomerSource>> GetCustomerSourcesAsync(string? q = null, bool activeOnly = false);
    Task<MstCustomerSource> CreateCustomerSourceAsync(MstCustomerSourceCreateReq req, string actor);
    Task<MstCustomerSource> UpdateCustomerSourcePartialAsync(string code, MstCustomerSourcePartialReq req, string actor);
    Task DeleteCustomerSourceAsync(string code);

    // Màn 10 & 11: LoadData/LoadMst_District & AdminBase/LoadMst_DistrictInSolution
    Task<List<MstProvince>> GetProvincesAsync();
    Task<List<MstDistrict>> LoadDistrictsByProvinceAsync(string? provinceCode, string? q = null, bool activeOnly = true);
    Task<MstDistrict> CreateDistrictAsync(MstDistrictCreateReq req, string actor);
    Task<MstDistrict> UpdateDistrictPartialAsync(string districtCode, MstDistrictPartialReq req, string actor);

    // Màn 12: LoadData/LoadMst_GovIDType
    Task<List<MstGovIdType>> LoadGovIdTypesAsync(string? q = null, bool activeOnly = false);
    Task<MstGovIdType> CreateGovIdTypeAsync(MstGovIdTypeCreateReq req, string actor);
    Task<MstGovIdType> UpdateGovIdTypePartialAsync(string govIdType, MstGovIdTypePartialReq req, string actor);
}

public sealed class TurboBWave6Service(AppDbContext db, ITenantContext tenant) : ITurboBWave6Service
{
    private static string LikePat(string s) => $"%{s.Trim()}%";

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 1: Home/License
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<LicenseDashboardDto> GetLicenseDashboardAsync(DateTime? fromDate, DateTime? toDate, string? mst, int page = 1, int pageSize = 20)
    {
        var now = DateTime.UtcNow;
        var from = fromDate?.Date ?? new DateTime(now.Year, 1, 1);
        var to = toDate?.Date.AddDays(1).AddTicks(-1) ?? now.Date.AddDays(1).AddTicks(-1);
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 200);

        var query = db.InvoiceTempInvoices.AsQueryable();
        query = query.Where(t => t.CreateDTimeUTC >= from && t.CreateDTimeUTC <= to);
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var mstExact = mst.Trim();
            query = query.Where(t => t.MST == mstExact);
        }

        var ordered = query.AsNoTracking().OrderByDescending(t => t.CreateDTimeUTC).ThenByDescending(t => t.Id);
        var allFiltered = await ordered.ToListAsync();
        var totalCount = allFiltered.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)safeSize));
        if (safePage > totalPages) safePage = totalPages;
        var temps = allFiltered.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();

        var licenses = await db.OsInosOrgLicenses.AsNoTracking().OrderByDescending(l => l.StartDate).ThenByDescending(l => l.Id).ToListAsync();

        var totalFromRange = allFiltered.Sum(t => Math.Max(0, t.EndInvoiceNo - t.StartInvoiceNo + 1));
        var totalFromLicense = licenses.Count(l => string.Equals(l.LicStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase)) * 200;
        var totalQty = Math.Max(totalFromRange, totalFromLicense);
        var totalUsed = allFiltered.Sum(t => t.QtyUsed);
        var totalIssued = allFiltered.Count(t => string.Equals(t.TInvoiceStatus, "ISSUED", StringComparison.OrdinalIgnoreCase));

        return new LicenseDashboardDto
        {
            TempInvoices = temps,
            OrgLicenses = licenses,
            TotalQty = totalQty,
            TotalQtyUsed = totalUsed,
            TotalQtyIssued = totalIssued,
            RemainingQty = Math.Max(0, totalQty - totalUsed),
            FromDate = from,
            ToDate = to,
            MstFilter = mst?.Trim(),
            Page = safePage,
            PageSize = safeSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<InvoiceTempInvoice> CreateTempInvoiceAsync(InvoiceTempInvoiceCreateReq req, string actor)
    {
        var code = string.IsNullOrWhiteSpace(req.TInvoiceCode)
            ? $"TINV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}"
            : req.TInvoiceCode.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(req.FormNo))
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidFormNo, "Mẫu số hóa đơn (FormNo) không được trống.");
        if (string.IsNullOrWhiteSpace(req.Sign))
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidSign, "Ký hiệu hóa đơn (Sign) không được trống.");
        if (req.QtyUsed < 0 || req.EndInvoiceNo < req.StartInvoiceNo)
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_license_TotalQtyUsed_InvalidValue, "Dải số hóa đơn hoặc SL đã dùng không hợp lệ.");

        if (await db.InvoiceTempInvoices.AnyAsync(t => t.TInvoiceCode == code))
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_CheckDB_TempInvoiceExist, $"Mẫu hóa đơn '{code}' đã tồn tại.");

        DateTime? effStart = DateTime.TryParse(req.EffDateStart, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ds) ? ds : DateTime.UtcNow.Date;
        DateTime? effEnd = DateTime.TryParse(req.EffDateEnd, CultureInfo.InvariantCulture, DateTimeStyles.None, out var de) ? de : DateTime.UtcNow.Date.AddYears(1);

        var entity = new InvoiceTempInvoice
        {
            TInvoiceCode = code,
            NetworkID = "NET-HTC-01",
            MST = string.IsNullOrWhiteSpace(req.MST) ? "0100109106" : req.MST.Trim(),
            PaymentMethodCode = string.IsNullOrWhiteSpace(req.PaymentMethodCode) ? "CHUYEN_KHOAN" : req.PaymentMethodCode.Trim(),
            InvoiceType = string.IsNullOrWhiteSpace(req.InvoiceType) ? "01GTKT" : req.InvoiceType.Trim(),
            TInvoiceName = string.IsNullOrWhiteSpace(req.TInvoiceName) ? $"Mẫu hóa đơn {code}" : req.TInvoiceName.Trim(),
            FormNo = req.FormNo.Trim(),
            Sign = req.Sign.Trim(),
            EffDateStart = effStart,
            EffDateEnd = effEnd,
            NNTName = string.IsNullOrWhiteSpace(req.NNTName) ? "Demo WMS" : req.NNTName.Trim(),
            StartInvoiceNo = req.StartInvoiceNo,
            EndInvoiceNo = req.EndInvoiceNo,
            QtyUsed = req.QtyUsed,
            CreateDTimeUTC = DateTime.UtcNow,
            CreateBy = actor,
            IssuedDTimeUTC = DateTime.UtcNow,
            Issuedby = actor,
            TInvoiceStatus = "ISSUED",
            FlagActive = req.FlagActive,
            Remark = req.Remark?.Trim(),
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.InvoiceTempInvoices.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<InvoiceTempInvoice> UpdateTempInvoicePartialAsync(string tInvoiceCode, InvoiceTempInvoicePartialReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(tInvoiceCode))
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidTInvoiceCode, "Mã mẫu hóa đơn không được trống.");

        var code = tInvoiceCode.Trim();
        var cur = await db.InvoiceTempInvoices.FirstOrDefaultAsync(t => t.TInvoiceCode == code)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound, $"Không tìm thấy mẫu hóa đơn '{code}'.");

        if (req.PaymentMethodCode != null) cur.PaymentMethodCode = req.PaymentMethodCode.Trim();
        if (req.InvoiceType != null) cur.InvoiceType = req.InvoiceType.Trim();
        if (req.TInvoiceName != null) cur.TInvoiceName = req.TInvoiceName.Trim();
        if (req.FormNo != null)
        {
            if (string.IsNullOrWhiteSpace(req.FormNo))
                throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidFormNo, "Mẫu số hóa đơn (FormNo) không được rỗng.");
            cur.FormNo = req.FormNo.Trim();
        }
        if (req.Sign != null)
        {
            if (string.IsNullOrWhiteSpace(req.Sign))
                throw new SkycicBizException(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidSign, "Ký hiệu hóa đơn (Sign) không được rỗng.");
            cur.Sign = req.Sign.Trim();
        }
        if (req.EffDateStart != null && DateTime.TryParse(req.EffDateStart, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ds))
            cur.EffDateStart = ds;
        if (req.EffDateEnd != null && DateTime.TryParse(req.EffDateEnd, CultureInfo.InvariantCulture, DateTimeStyles.None, out var de))
            cur.EffDateEnd = de;
        if (req.NNTName != null) cur.NNTName = req.NNTName.Trim();
        if (req.StartInvoiceNo.HasValue) cur.StartInvoiceNo = req.StartInvoiceNo.Value;
        if (req.EndInvoiceNo.HasValue) cur.EndInvoiceNo = req.EndInvoiceNo.Value;
        if (req.QtyUsed.HasValue)
        {
            if (req.QtyUsed.Value < 0)
                throw new SkycicBizException(Wave6ErrorCodes.Invoice_license_TotalQtyUsed_InvalidValue, "Số lượng đã sử dụng không được âm.");
            cur.QtyUsed = req.QtyUsed.Value;
            cur.UpdQtyInvoiceNoDTimeUTC = DateTime.UtcNow;
            cur.UpdQtyInvoiceBy = actor;
        }
        if (req.TInvoiceStatus != null) cur.TInvoiceStatus = req.TInvoiceStatus.Trim();
        if (req.Remark != null) cur.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;

        if (cur.EndInvoiceNo < cur.StartInvoiceNo)
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_license_TotalQtyUsed_InvalidValue, "Số kết thúc phải lớn hơn hoặc bằng số bắt đầu.");

        cur.LUDTimeUTC = DateTime.UtcNow;
        cur.LUBy = actor;
        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task<BuyInvoiceLicenseResult> BuyInvoiceLicenseAsync(BuyInvoiceLicenseReq req, string actor)
    {
        var qtyInvoices = Math.Max(0, req.Pack200Qty) * 200
                        + Math.Max(0, req.Pack500Qty) * 500
                        + Math.Max(0, req.Pack1000Qty) * 1000;
        var totalCost = Math.Max(0, req.InitAccountQty) * 1_000_000m
                      + Math.Max(0, req.Pack200Qty) * 200_000m
                      + Math.Max(0, req.Pack500Qty) * 425_000m
                      + Math.Max(0, req.Pack1000Qty) * 650_000m;

        if (qtyInvoices <= 0 && req.InitAccountQty <= 0)
            throw new SkycicBizException(Wave6ErrorCodes.Invoice_license_TotalQtyUsed_InvalidValue, "Cần chọn ít nhất 1 gói License hoặc phí khởi tạo.");

        var mst = string.IsNullOrWhiteSpace(req.Mst) ? "0100109106" : req.Mst.Trim();
        var nntName = string.IsNullOrWhiteSpace(req.NntName) ? "Công ty Demo WMS" : req.NntName.Trim();

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var licKey = $"LIC-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            var lic = new OsInosOrgLicense
            {
                LicenseKey = licKey,
                InosOrgId = mst,
                PackageId = qtyInvoices >= 1000 ? "Q-1000" : qtyInvoices >= 500 ? "Q-500" : "Q-200",
                OrderCode = $"ORD-LIC-{DateTime.UtcNow:yyyyMMddHHmmss}",
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddYears(1),
                LicStatus = "ACTIVE",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            };
            db.OsInosOrgLicenses.Add(lic);

            var temp = new InvoiceTempInvoice
            {
                TInvoiceCode = $"TINV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(10, 99)}",
                NetworkID = "NET-HTC-01",
                MST = mst,
                PaymentMethodCode = "CHUYEN_KHOAN",
                InvoiceType = "01GTKT",
                TInvoiceName = $"Mua License ({qtyInvoices} HĐ) — {totalCost:N0} đ",
                FormNo = "1",
                Sign = "C26LIC",
                EffDateStart = DateTime.UtcNow.Date,
                EffDateEnd = DateTime.UtcNow.Date.AddYears(1),
                NNTName = nntName,
                StartInvoiceNo = 1,
                EndInvoiceNo = Math.Max(1, qtyInvoices),
                QtyUsed = 0,
                CreateDTimeUTC = DateTime.UtcNow,
                CreateBy = actor,
                IssuedDTimeUTC = DateTime.UtcNow,
                Issuedby = actor,
                TInvoiceStatus = "ISSUED",
                FlagActive = true,
                Remark = $"Khởi tạo: {req.InitAccountQty}, Q-200: {req.Pack200Qty}, Q-500: {req.Pack500Qty}, Q-1000: {req.Pack1000Qty}",
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = actor
            };
            db.InvoiceTempInvoices.Add(temp);

            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
            return new BuyInvoiceLicenseResult
            {
                License = lic,
                TempInvoice = temp,
                QtyInvoices = qtyInvoices,
                TotalCost = totalCost
            };
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 2: InvF_InventoryCusReturn/Info_InvF_InventoryCusReturn
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<CusReturnInfoViewDto> GetCusReturnInfoAsync(string? ifInvCusReturnNo, bool createNew = false)
    {
        var allDocs = await db.InvCusReturns.AsNoTracking().Include(x => x.Warehouse).OrderByDescending(x => x.Id).ToListAsync();
        var customers = await db.Customers.AsNoTracking().Where(c => c.FlagActive).OrderBy(c => c.CustomerCode).ToListAsync();
        var warehouses = await db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync();

        InvCusReturn? target = null;
        if (!createNew && !string.IsNullOrWhiteSpace(ifInvCusReturnNo))
        {
            var code = ifInvCusReturnNo.Trim();
            target = await db.InvCusReturns.Include(x => x.Warehouse).Include(x => x.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(x => x.Code == code);
        }
        else if (!createNew && allDocs.Count > 0)
        {
            target = await db.InvCusReturns.Include(x => x.Warehouse).Include(x => x.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(x => x.Id == allDocs[0].Id);
        }

        var viewType = target == null ? "create"
            : target.Status == InvFormStatus.Pending ? "update"
            : "detail";

        var header = target ?? new InvCusReturn
        {
            Code = $"KH-TH-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100, 999)}",
            InvInType = "CUSTOMERRETURN",
            RefType = "STOCKOUT",
            Status = InvFormStatus.Pending
        };

        return new CusReturnInfoViewDto
        {
            ViewType = viewType,
            Header = header,
            AllDocs = allDocs,
            Customers = customers,
            Warehouses = warehouses,
            Lines = target?.Lines ?? []
        };
    }

    public async Task<InvCusReturn> SaveCusReturnInfoAsync(CusReturnInfoSaveReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.CustomerCode))
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode, "Mã khách hàng không được trống.");
        if (string.IsNullOrWhiteSpace(req.InvCodeIn))
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, "Kho nhập lại hàng trả không được trống.");

        var custCode = req.CustomerCode.Trim();
        var cust = await db.Customers.FirstOrDefaultAsync(c => c.CustomerCodeSys == custCode || c.CustomerCode == custCode)
            ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode, $"Không tìm thấy khách hàng '{custCode}'.");

        var whCode = req.InvCodeIn.Trim();
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == whCode)
            ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, $"Không tìm thấy kho '{whCode}'.");

        var docNo = string.IsNullOrWhiteSpace(req.IF_InvCusReturnNo)
            ? $"KHTH-{DateTime.UtcNow:yyMMddHHmmss}-{Random.Shared.Next(10, 99)}"
            : req.IF_InvCusReturnNo.Trim();

        var existing = await db.InvCusReturns.FirstOrDefaultAsync(x => x.Code == docNo);
        if (existing != null)
        {
            if (existing.Status != InvFormStatus.Pending)
                throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING nên không thể sửa.");

            existing.InvInType = string.IsNullOrWhiteSpace(req.InvInType) ? existing.InvInType : req.InvInType.Trim();
            existing.WarehouseId = wh.Id;
            existing.CustomerCode = cust.CustomerCode;
            existing.CustomerCodeSys = cust.CustomerCodeSys;
            existing.CustomerName = cust.CustomerName;
            existing.InvoiceNo = req.InvoiceNo?.Trim();
            existing.RefNo = req.RefNo?.Trim();
            existing.RefNoSys = req.RefNoSys?.Trim();
            existing.RefType = string.IsNullOrWhiteSpace(req.RefType) ? existing.RefType : req.RefType.Trim();
            existing.Remark = req.Remark?.Trim();
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = actor;
            existing.LogLuAt = DateTime.UtcNow;
            existing.LogLuBy = actor;
            await db.SaveChangesAsync();
            return existing;
        }

        var created = new InvCusReturn
        {
            Code = docNo,
            InvInType = string.IsNullOrWhiteSpace(req.InvInType) ? "CUSTOMERRETURN" : req.InvInType.Trim(),
            WarehouseId = wh.Id,
            CustomerCode = cust.CustomerCode,
            CustomerCodeSys = cust.CustomerCodeSys,
            CustomerName = cust.CustomerName,
            InvoiceNo = req.InvoiceNo?.Trim(),
            RefNo = req.RefNo?.Trim(),
            RefNoSys = req.RefNoSys?.Trim(),
            RefType = string.IsNullOrWhiteSpace(req.RefType) ? "STOCKOUT" : req.RefType.Trim(),
            Remark = req.Remark?.Trim(),
            Status = InvFormStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = actor,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.InvCusReturns.Add(created);
        await db.SaveChangesAsync();
        return created;
    }

    public async Task<InvCusReturn> UpdateCusReturnInfoPartialAsync(string ifInvCusReturnNo, CusReturnInfoPartialReq req, string actor)
    {
        var code = (ifInvCusReturnNo ?? "").Trim();
        var existing = await db.InvCusReturns.FirstOrDefaultAsync(x => x.Code == code)
            ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu khách hàng trả hàng '{code}'.");

        if (existing.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{code}' không ở trạng thái PENDING.");

        if (req.CustomerCode != null)
        {
            var cc = req.CustomerCode.Trim();
            var cust = await db.Customers.FirstOrDefaultAsync(c => c.CustomerCodeSys == cc || c.CustomerCode == cc)
                ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode, $"Không tìm thấy khách hàng '{cc}'.");
            existing.CustomerCode = cust.CustomerCode;
            existing.CustomerCodeSys = cust.CustomerCodeSys;
            existing.CustomerName = cust.CustomerName;
        }
        if (req.InvCodeIn != null)
        {
            var wc = req.InvCodeIn.Trim();
            var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == wc)
                ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, $"Không tìm thấy kho '{wc}'.");
            existing.WarehouseId = wh.Id;
        }
        if (req.InvInType != null) existing.InvInType = req.InvInType.Trim();
        if (req.InvoiceNo != null) existing.InvoiceNo = req.InvoiceNo.Trim();
        if (req.RefNo != null) existing.RefNo = req.RefNo.Trim();
        if (req.RefNoSys != null) existing.RefNoSys = req.RefNoSys.Trim();
        if (req.RefType != null) existing.RefType = req.RefType.Trim();
        if (req.Remark != null) existing.Remark = req.Remark.Trim();

        existing.UpdatedAt = DateTime.UtcNow;
        existing.UpdatedBy = actor;
        existing.LogLuAt = DateTime.UtcNow;
        existing.LogLuBy = actor;
        await db.SaveChangesAsync();
        return existing;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 3: InvF_InventoryCusReturn/LoadLot
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<CusReturnLotRowDto>> GetCusReturnLotsAsync(string? ifInvCusReturnNo, string? productCode)
    {
        var query = db.InvCusReturnLots
            .Include(l => l.CusReturn)
            .Include(l => l.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(ifInvCusReturnNo))
        {
            var docNoExact = ifInvCusReturnNo.Trim();
            query = query.Where(l => l.CusReturn.Code == docNoExact);
        }
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pat = LikePat(productCode);
            query = query.Where(l => EF.Functions.Like(l.Product.Code, pat)
                                  || (l.Product.ProductCodeRoot != null && EF.Functions.Like(l.Product.ProductCodeRoot, pat)));
        }

        var rows = await query.AsNoTracking().OrderBy(l => l.CusReturnId).ThenBy(l => l.Id).ToListAsync();
        var today = DateTime.UtcNow.Date;
        return rows.Select(l => new CusReturnLotRowDto
        {
            Id = l.Id,
            IF_InvCusReturnNo = l.CusReturn.Code,
            InvCodeInActual = l.InvCodeInActual ?? "",
            ProductCodeRoot = l.Product.ProductCodeRoot ?? l.Product.Code,
            ProductCode = l.Product.Code,
            ProductName = l.Product.Name,
            ProductLotNo = l.ProductLotNo,
            ProductionDate = l.ProductionDate?.ToString("yyyy-MM-dd") ?? "",
            ExpiredDate = l.ExpiredDate?.ToString("yyyy-MM-dd") ?? "",
            ValDateExpired = l.ExpiredDate.HasValue ? (int)(l.ExpiredDate.Value.Date - today).TotalDays : 0,
            Qty = l.Qty,
            IF_InvCusReturnILStatus = l.CusReturn.Status.ToString().ToUpperInvariant()
        }).ToList();
    }

    public async Task<List<CusReturnLotRowDto>> SaveCusReturnLotsAsync(SaveCusReturnLotsReq req, string actor)
    {
        var docNo = (req.IF_InvCusReturnNo ?? "").Trim();
        var doc = await db.InvCusReturns.Include(x => x.Lines).Include(x => x.Warehouse)
            .FirstOrDefaultAsync(x => x.Code == docNo)
            ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, $"Không tìm thấy phiếu KH trả hàng '{docNo}'.");

        if (doc.Status != InvFormStatus.Pending)
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_CheckDB_StatusNotMatched, $"Phiếu '{docNo}' không ở trạng thái PENDING.");
        if (req.Lots == null || req.Lots.Count == 0)
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InventoryInInstLotNotFound, "Danh sách Lô hàng trả không được trống.");

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var prodCache = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
            var sumByProdId = new Dictionary<int, decimal>();

            foreach (var item in req.Lots)
            {
                var pCode = (item.ProductCode ?? "").Trim();
                if (!prodCache.TryGetValue(pCode, out var prod))
                {
                    prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
                        ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");
                    prodCache[pCode] = prod;
                }
                if (item.Qty <= 0 || string.IsNullOrWhiteSpace(item.ProductLotNo))
                    throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InventoryInInstLotNotFound, $"Thông tin lô hoặc số lượng của '{pCode}' không hợp lệ.");

                sumByProdId[prod.Id] = sumByProdId.GetValueOrDefault(prod.Id) + item.Qty;
            }

            // Kiểm tra tổng SL lô phải khớp SL dòng chi tiết nếu phiếu đã có dòng chi tiết cho SP đó
            foreach (var kv in sumByProdId)
            {
                var lineSum = doc.Lines.Where(l => l.ProductId == kv.Key).Sum(l => l.Qty);
                if (lineSum > 0 && lineSum != kv.Value)
                    throw new SkycicBizException(Wave6ErrorCodes.myCheck_InvF_InventoryCusReturn_TotalQtyLot_QtyLOTNoEqualQtyDtl,
                        $"Tổng số lượng Lô ({kv.Value}) không khớp số lượng chi tiết trên phiếu ({lineSum}).");
            }

            var oldLots = await db.InvCusReturnLots.Where(l => l.CusReturnId == doc.Id).ToListAsync();
            db.InvCusReturnLots.RemoveRange(oldLots);

            var defaultLoc = doc.Warehouse != null ? $"{doc.Warehouse.Code}-A1" : "KHO-A1";
            foreach (var item in req.Lots)
            {
                var prod = prodCache[item.ProductCode.Trim()];
                DateTime? prodDate = DateTime.TryParse(item.ProductionDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var pd) ? pd : null;
                DateTime? expDate = DateTime.TryParse(item.ExpiredDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ed) ? ed : null;

                db.InvCusReturnLots.Add(new InvCusReturnLot
                {
                    CusReturnId = doc.Id,
                    ProductId = prod.Id,
                    InvCodeInActual = string.IsNullOrWhiteSpace(item.InvCodeInActual) ? defaultLoc : item.InvCodeInActual.Trim(),
                    ProductLotNo = item.ProductLotNo.Trim(),
                    Qty = item.Qty,
                    ProductionDate = prodDate,
                    ExpiredDate = expDate,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = actor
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

        return await GetCusReturnLotsAsync(doc.Code, null);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 4: InvF_InventoryOut/Load_Table_InvF_InventoryOutDtlExportCross
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<ExportCrossTableViewDto> GetExportCrossTableAsync(string? ifInvOutNo)
    {
        var outDocs = await db.Docs.AsNoTracking().Include(d => d.FromWarehouse)
            .Where(d => d.Type == DocType.Out)
            .OrderByDescending(d => d.Id)
            .Select(d => new ExportCrossDocSummaryDto
            {
                Code = d.Code,
                SkycicStatus = d.Status == DocStatus.Posted ? "APPROVE" : d.Status == DocStatus.Cancelled ? "CANCEL" : "PENDING",
                WarehouseName = d.FromWarehouse != null ? d.FromWarehouse.Name : null,
                InvOutNoRoot = d.InvOutNoRoot
            })
            .ToListAsync();

        StockDoc? doc = null;
        if (!string.IsNullOrWhiteSpace(ifInvOutNo))
        {
            var code = ifInvOutNo.Trim();
            doc = await db.Docs.Include(d => d.FromWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(d => d.Code == code && d.Type == DocType.Out);
        }
        else
        {
            doc = await db.Docs.Include(d => d.FromWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
                .Where(d => d.Type == DocType.Out)
                .OrderByDescending(d => !string.IsNullOrEmpty(d.InvOutNoRoot))
                .ThenByDescending(d => d.Id)
                .FirstOrDefaultAsync();
        }

        if (doc == null)
        {
            return new ExportCrossTableViewDto { OutDocs = outDocs };
        }

        var stockMap = await GetStockByProductAsync();
        var allProducts = await db.Products.AsNoTracking().Where(p => p.FlagActive).ToListAsync();
        var coverRows = new List<ExportCrossCoverDto>();
        var dtlRows = new List<ExportCrossDtlDto>();
        var lotRows = new List<ExportCrossLotDto>();
        var serialRows = new List<ExportCrossSerialDto>();

        var lotsDb = await db.InvBalanceLots.AsNoTracking().Where(b => b.WarehouseId == (doc.FromWarehouseId ?? 0) && b.QtyTotalOk > 0).ToListAsync();
        var serialsDb = await db.InvBalanceSerials.AsNoTracking().Where(s => s.WarehouseId == (doc.FromWarehouseId ?? 0) && s.Status == "AVAILABLE").ToListAsync();

        foreach (var line in doc.Lines)
        {
            var p = line.Product;
            var baseKey = p.ProductCodeBase ?? p.Code;
            var relatedUnits = allProducts
                .Where(x => string.Equals(x.ProductCodeBase ?? x.Code, baseKey, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var qtyInv = line.QtyInv > 0 ? line.QtyInv : stockMap.GetValueOrDefault(p.Id);
            var actualLoc = line.ActualLocation ?? (doc.FromWarehouse != null ? $"{doc.FromWarehouse.Code}-A1" : "KHO-A1");

            var unitList = relatedUnits.Select(u =>
            {
                var uStock = stockMap.GetValueOrDefault(p.Id);
                var valConv = u.ValConvert > 0 ? u.ValConvert : 1m;
                return new ExportCrossUnitDto
                {
                    ProductCodeRoot = u.ProductCodeRoot ?? u.Code,
                    ProductCodeBase = u.ProductCodeBase ?? u.Code,
                    ProductCode = u.Code,
                    ProductCodeUser = u.ProductCodeUser ?? u.Code,
                    ProductName = u.Name,
                    FlagSerial = u.FlagSerial ? "1" : "0",
                    FlagLo = u.FlagLot ? "1" : "0",
                    UnitCode = u.Uom,
                    InvCodeInActual = actualLoc,
                    Qty = line.Quantity,
                    QtyOut = 0m,
                    QtyRemain = line.Quantity,
                    QtyTotalOK = Math.Round(uStock / valConv, 2),
                    SellPrice = u.SalePrice,
                    DiscountPrice = line.UnitPriceDesc,
                    ValOUTAfterDesc = line.ValAfterDesc,
                    Remark = line.Remark,
                    ValConvert = valConv
                };
            }).ToList();

            coverRows.Add(new ExportCrossCoverDto
            {
                ProductCodeRoot = line.ProductCodeRoot ?? p.ProductCodeRoot ?? p.Code,
                mp_root_ProductCodeUser = p.ProductCodeUser ?? p.Code,
                mp_root_ProductName = p.Name,
                mp_root_ProductCodeBase = baseKey,
                ProductType = p.ProductType,
                ListInvCodeOutActual = actualLoc,
                Qty = line.Quantity,
                QtyOut = 0m,
                QtyRemain = line.Quantity,
                QtyInv = qtyInv,
                UnitCode = line.UnitCode ?? p.Uom,
                UPOut = line.UnitPrice,
                ValOutDesc = line.ValDesc,
                ValOutAfterDesc = line.ValAfterDesc,
                Remark = line.Remark,
                FlagLot = p.FlagLot || line.FlagLot ? "1" : "0",
                FlagSerial = p.FlagSerial || line.FlagSerial ? "1" : "0",
                ValConvert = p.ValConvert > 0 ? p.ValConvert : 1m,
                lstUnitCodeUIByProduct = unitList
            });

            dtlRows.Add(new ExportCrossDtlDto
            {
                ProductCode = p.Code,
                InvCodeOutActual = actualLoc,
                Qty = line.Quantity,
                QtyInv = qtyInv,
                UnitCode = line.UnitCode ?? p.Uom
            });

            if (!string.IsNullOrWhiteSpace(line.LotNo))
            {
                lotRows.Add(new ExportCrossLotDto
                {
                    InvCodeOutActual = actualLoc,
                    ProductCode = p.Code,
                    ProductLotNo = line.LotNo!,
                    Qty = line.Quantity,
                    QtyInv = qtyInv
                });
            }
            else
            {
                foreach (var bl in lotsDb.Where(b => b.ProductId == p.Id).Take(2))
                {
                    lotRows.Add(new ExportCrossLotDto
                    {
                        InvCodeOutActual = bl.InvCode,
                        ProductCode = p.Code,
                        ProductLotNo = bl.ProductLotNo,
                        ProductionDate = bl.ProductionDate?.ToString("yyyy-MM-dd") ?? "",
                        ExpiredDate = bl.ExpiredDate?.ToString("yyyy-MM-dd") ?? "",
                        Qty = Math.Min(line.Quantity, bl.QtyTotalOk),
                        QtyInv = bl.QtyTotalOk
                    });
                }
            }

            if (!string.IsNullOrWhiteSpace(line.SerialNo))
            {
                serialRows.Add(new ExportCrossSerialDto
                {
                    InvCodeOutActual = actualLoc,
                    ProductCode = p.Code,
                    SerialNo = line.SerialNo!
                });
            }
            else
            {
                foreach (var bs in serialsDb.Where(s => s.ProductId == p.Id).Take(2))
                {
                    serialRows.Add(new ExportCrossSerialDto
                    {
                        InvCodeOutActual = bs.InvCode,
                        ProductCode = p.Code,
                        SerialNo = bs.SerialNo
                    });
                }
            }
        }

        return new ExportCrossTableViewDto
        {
            IF_InvOutNo = doc.Code,
            Status = doc.SkycicStatus,
            WarehouseName = doc.FromWarehouse?.Name ?? "",
            OutDocs = outDocs,
            CoverRows = coverRows,
            DtlRows = dtlRows,
            LotRows = lotRows,
            SerialRows = serialRows,
            TotalQty = coverRows.Sum(r => r.Qty)
        };
    }

    public async Task<ExportCrossTableViewDto> SaveExportCrossLineAsync(SaveExportCrossLineReq req, string actor)
    {
        var code = (req.IF_InvOutNo ?? "").Trim();
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Code == code && d.Type == DocType.Out)
            ?? throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, $"Không tìm thấy phiếu xuất '{code}'.");

        if (doc.Status != DocStatus.Draft)
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, $"Phiếu xuất '{code}' không ở trạng thái PENDING nên không thể sửa chi tiết xuất chéo.");
        if (req.Qty <= 0)
            throw new SkycicBizException(Wave6ErrorCodes.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound, "Số lượng xuất chéo phải > 0.");

        var pCode = (req.ProductCode ?? "").Trim();
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");

        var upOut = req.UPOut ?? prod.SalePrice;
        var valDesc = req.ValOutDesc ?? 0m;
        var valBefore = req.Qty * upOut;
        var valAfter = Math.Max(0m, valBefore - valDesc);

        var line = doc.Lines.FirstOrDefault(l => l.ProductId == prod.Id);
        if (line != null)
        {
            line.Quantity = req.Qty;
            line.UnitPrice = upOut;
            line.ValBeforeVat = valBefore;
            line.ValDesc = valDesc;
            line.ValAfterDesc = valAfter;
            line.ValAfterVat = valAfter;
            if (req.InvCodeOutActual != null) line.ActualLocation = req.InvCodeOutActual.Trim();
            if (req.Remark != null) line.Remark = req.Remark.Trim();
            line.LogLuAt = DateTime.UtcNow;
            line.LogLuBy = actor;
        }
        else
        {
            doc.Lines.Add(new StockDocLine
            {
                DocId = doc.Id,
                ProductId = prod.Id,
                ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                UnitCode = prod.Uom,
                Quantity = req.Qty,
                UnitPrice = upOut,
                ValBeforeVat = valBefore,
                ValDesc = valDesc,
                ValAfterDesc = valAfter,
                ValAfterVat = valAfter,
                ActualLocation = req.InvCodeOutActual?.Trim() ?? "KHO-A1",
                Remark = req.Remark?.Trim(),
                FlagLot = prod.FlagLot,
                FlagSerial = prod.FlagSerial,
                StatusDtl = "PENDING",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            });
        }

        doc.TotalValBeforeVat = doc.Lines.Sum(l => l.ValBeforeVat);
        doc.TotalValDesc = doc.Lines.Sum(l => l.ValDesc);
        doc.TotalValAfterDesc = doc.Lines.Sum(l => l.ValAfterDesc);
        doc.TotalValAfterVat = doc.Lines.Sum(l => l.ValAfterVat);
        doc.UpdatedAt = DateTime.UtcNow;
        doc.UpdatedBy = actor;

        await db.SaveChangesAsync();
        return await GetExportCrossTableAsync(doc.Code);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 5: Mst_Product/LoadData
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<ProductLoadDataGroupDto>> LoadProductHierarchyAsync(string? prcode, string? q)
    {
        var query = db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(prcode))
        {
            var code = prcode.Trim();
            query = query.Where(p => p.Code == code || p.ProductCodeRoot == code || p.ProductCodeBase == code);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(p => EF.Functions.Like(p.Code, pat)
                                  || EF.Functions.Like(p.Name, pat)
                                  || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat)));
        }

        var items = await query.AsNoTracking().OrderBy(p => p.ProductCodeRoot ?? p.Code).ThenBy(p => p.ProductLevelSys).ThenBy(p => p.Code).ToListAsync();
        var units = await db.MstUnits.AsNoTracking().ToDictionaryAsync(u => u.UnitCode, u => u.UnitName, StringComparer.OrdinalIgnoreCase);

        static ProductLoadDataItemDto MapItem(Product p, IReadOnlyDictionary<string, string> unitDict)
        {
            var lvl = string.IsNullOrWhiteSpace(p.ProductLevelSys) ? "ROOTPRD" : p.ProductLevelSys.Trim().ToUpperInvariant();
            var root = p.ProductCodeRoot ?? p.Code;
            return new ProductLoadDataItemDto
            {
                ProductId = p.Id,
                ProductCode = p.Code,
                ProductCodeUser = p.ProductCodeUser ?? p.Code,
                ProductName = p.Name,
                ProductNameEN = p.ProductNameEn,
                ProductType = p.ProductType,
                mpt_ProductTypeName = p.ProductType switch
                {
                    "COMBO" => "Combo",
                    "SERVICE" => "Dịch vụ",
                    _ => "Hàng hóa"
                },
                ProductGrpCode = p.ProductGrpCode ?? p.Category,
                mpg_ProductGrpName = p.Category ?? p.ProductGrpCode,
                BrandCode = p.BrandCode,
                mb_BrandName = p.BrandName ?? p.BrandCode,
                ProductLevelSys = lvl,
                ProductDelType = string.Equals(p.Code, root, StringComparison.OrdinalIgnoreCase) ? "ROOTBASEPRD" : "BASEPRD",
                ProductCodeBase = p.ProductCodeBase ?? p.Code,
                ProductCodeRoot = root,
                OrgID = p.OrgId,
                NetworkID = "NET-HTC-01",
                UnitCode = p.Uom,
                mu_UnitName = unitDict.TryGetValue(p.Uom, out var un) ? un : p.Uom,
                FlagBuy = p.FlagBuy ? "1" : "0",
                FlagSell = p.FlagSell ? "1" : "0",
                FlagSerial = p.FlagSerial ? "1" : "0",
                FlagLot = p.FlagLot ? "1" : "0",
                FlagActive = p.FlagActive ? "1" : "0",
                UPBuy = p.CostPrice,
                UPSell = p.SalePrice,
                ProductBarCode = p.Barcode,
                ProductStd = p.ProductStd,
                ProductExpiry = p.ProductExpiry,
                ProductOrigin = p.ProductOrigin,
                ProductQuyCach = p.ProductQuyCach,
                QtyMinSt = p.MinStock,
                QtyEffSt = p.QtyEffSt,
                QtyMaxSt = p.MaxStock,
                ValConvert = p.ValConvert
            };
        }

        var groups = new List<ProductLoadDataGroupDto>();
        var groupedByRoot = items.GroupBy(p => p.ProductCodeRoot ?? p.Code, StringComparer.OrdinalIgnoreCase);
        var idx = 0;
        foreach (var grp in groupedByRoot)
        {
            var mapped = grp.Select(p => MapItem(p, units)).ToList();
            var l2 = mapped.Where(x => string.Equals(x.ProductLevelSys, "L2PRD", StringComparison.OrdinalIgnoreCase)).ToList();
            var bases = mapped.Where(x => !string.Equals(x.ProductLevelSys, "L2PRD", StringComparison.OrdinalIgnoreCase)).ToList();
            if (bases.Count == 0 && l2.Count > 0)
            {
                bases = [l2[0]];
                l2 = l2.Skip(1).ToList();
            }

            groups.Add(new ProductLoadDataGroupDto
            {
                Idx = idx.ToString(CultureInfo.InvariantCulture),
                LstPrdBase = bases,
                LstPrdLeve2 = l2
            });
            idx++;
        }
        return groups;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 6: LoadData/LoadMst_Area (Cây + Kiểm tra Parent + Chống Self-Cycle)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstAreaTreeDto>> GetAreaTreeAsync(string? q, string? selectedAreaCode = null, string? customerCodeSys = null, bool activeOnly = false)
    {
        var query = db.MstAreas.AsQueryable();
        if (activeOnly) query = query.Where(a => a.FlagActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(a => EF.Functions.Like(a.AreaCode, pat) || EF.Functions.Like(a.AreaName, pat));
        }

        var all = await query.AsNoTracking().OrderBy(a => a.AreaLevel).ThenBy(a => a.AreaCode).ToListAsync();
        var mappedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(selectedAreaCode))
            mappedCodes.Add(selectedAreaCode.Trim());
        if (!string.IsNullOrWhiteSpace(customerCodeSys))
        {
            var cs = customerCodeSys.Trim();
            var custAreas = await db.MstCustomerInAreas.Where(x => x.CustomerCodeSys == cs).Select(x => x.AreaCode).ToListAsync();
            foreach (var ac in custAreas) mappedCodes.Add(ac);
        }

        // Xây cây phân cấp an toàn chống vòng lặp bằng visited set
        var byCode = all.ToDictionary(a => a.AreaCode, StringComparer.OrdinalIgnoreCase);
        var childrenMap = new Dictionary<string, List<MstArea>>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<MstArea>();

        foreach (var a in all)
        {
            var parent = string.IsNullOrWhiteSpace(a.AreaCodeParent) ? "ALL" : a.AreaCodeParent.Trim();
            if (string.Equals(parent, "ALL", StringComparison.OrdinalIgnoreCase) || !byCode.ContainsKey(parent) || string.Equals(parent, a.AreaCode, StringComparison.OrdinalIgnoreCase))
            {
                roots.Add(a);
            }
            else
            {
                if (!childrenMap.TryGetValue(parent, out var list))
                {
                    list = [];
                    childrenMap[parent] = list;
                }
                list.Add(a);
            }
        }

        var result = new List<MstAreaTreeDto>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Walk(MstArea node, int level)
        {
            if (!visited.Add(node.AreaCode)) return;
            var prefix = level > 0 ? string.Concat(Enumerable.Repeat("|--", level)) : "";
            result.Add(new MstAreaTreeDto
            {
                Id = node.Id,
                OrgId = node.OrgId,
                AreaCode = node.AreaCode,
                NetworkID = node.NetworkID,
                AreaCodeParent = string.IsNullOrWhiteSpace(node.AreaCodeParent) ? "ALL" : node.AreaCodeParent!,
                AreaBUCode = node.AreaBUCode,
                AreaBUPattern = node.AreaBUPattern,
                AreaLevel = node.AreaLevel,
                AreaName = node.AreaName,
                AreaDesc = node.AreaDesc,
                FlagActive = node.FlagActive,
                HLevel = level,
                HlevelTitle = prefix + node.AreaName,
                HlevelCode = prefix + node.AreaCode,
                Selected = mappedCodes.Contains(node.AreaCode),
                LogLUDTimeUTC = node.LogLUDTimeUTC,
                LogLUBy = node.LogLUBy
            });

            if (childrenMap.TryGetValue(node.AreaCode, out var kids))
            {
                foreach (var child in kids.OrderBy(k => k.AreaCode))
                    Walk(child, level + 1);
            }
        }

        foreach (var r in roots.OrderBy(r => r.AreaCode))
            Walk(r, 0);

        return result;
    }

    public async Task<MstArea> CreateAreaAsync(MstAreaCreateReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.AreaName))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_Area_Create_InvalidAreaName, "Tên khu vực không được trống.");

        var code = string.IsNullOrWhiteSpace(req.AreaCode)
            ? $"KV-{DateTime.UtcNow:yyMMddHHmmss}"
            : req.AreaCode.Trim().ToUpperInvariant();

        if (await db.MstAreas.AnyAsync(a => a.AreaCode == code))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_Area_CheckDB_AreaExist, $"Khu vực '{code}' đã tồn tại.");

        var parent = string.IsNullOrWhiteSpace(req.AreaCodeParent) ? "ALL" : req.AreaCodeParent.Trim().ToUpperInvariant();
        if (string.Equals(parent, code, StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_AreaMarket_Create_InvalidAreaCodeParent, $"Khu vực '{code}' không thể tự chọn chính mình làm cha (self-cycle).");

        var level = 0;
        var buPattern = code;
        if (!string.Equals(parent, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var parentRow = await db.MstAreas.FirstOrDefaultAsync(a => a.AreaCode == parent)
                ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_AreaMarket_Create_InvalidAreaCodeParent, $"Khu vực cha '{parent}' không tồn tại.");
            level = parentRow.AreaLevel + 1;
            buPattern = string.IsNullOrWhiteSpace(parentRow.AreaBUPattern) ? $"{parent}/{code}" : $"{parentRow.AreaBUPattern}/{code}";
        }

        var entity = new MstArea
        {
            AreaCode = code,
            NetworkID = "NET-HTC-01",
            AreaCodeParent = parent,
            AreaBUCode = buPattern.Replace('/', '.'),
            AreaBUPattern = buPattern,
            AreaLevel = level,
            AreaName = req.AreaName.Trim(),
            AreaDesc = req.AreaDesc?.Trim(),
            FlagActive = req.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.MstAreas.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstArea> UpdateAreaPartialAsync(string areaCode, MstAreaPartialReq req, string actor)
    {
        var code = (areaCode ?? "").Trim();
        var cur = await db.MstAreas.FirstOrDefaultAsync(a => a.AreaCode == code)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_Area_CheckDB_AreaNotFound, $"Không tìm thấy khu vực '{code}'.");

        if (req.AreaName != null)
        {
            if (string.IsNullOrWhiteSpace(req.AreaName))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_Area_UpdateX_InvalidAreaName, "Tên khu vực không được rỗng.");
            cur.AreaName = req.AreaName.Trim();
        }
        if (req.AreaDesc != null) cur.AreaDesc = req.AreaDesc.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;

        if (req.AreaCodeParent != null)
        {
            var newParent = string.IsNullOrWhiteSpace(req.AreaCodeParent) ? "ALL" : req.AreaCodeParent.Trim().ToUpperInvariant();
            if (string.Equals(newParent, cur.AreaCode, StringComparison.OrdinalIgnoreCase))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_AreaMarket_Update_InvalidAreaCodeParent, $"Khu vực '{cur.AreaCode}' không thể tự làm cha chính mình (self-cycle).");

            if (!string.Equals(newParent, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                var allAreas = await db.MstAreas.ToDictionaryAsync(a => a.AreaCode, StringComparer.OrdinalIgnoreCase);
                if (!allAreas.TryGetValue(newParent, out var parentObj))
                    throw new SkycicBizException(Wave6ErrorCodes.Mst_AreaMarket_Update_InvalidAreaCodeParent, $"Khu vực cha '{newParent}' không tồn tại.");

                // Kiểm tra vòng lặp tổ tiên (A -> B -> A)
                var cursor = newParent;
                var guard = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { cur.AreaCode };
                while (!string.IsNullOrWhiteSpace(cursor) && !string.Equals(cursor, "ALL", StringComparison.OrdinalIgnoreCase))
                {
                    if (!guard.Add(cursor))
                        throw new SkycicBizException(Wave6ErrorCodes.Mst_AreaMarket_Update_InvalidAreaCodeParent, $"Phát hiện vòng lặp cha-con khi gán '{newParent}' làm cha của '{cur.AreaCode}'.");
                    cursor = allAreas.TryGetValue(cursor, out var node) ? (node.AreaCodeParent ?? "ALL") : "ALL";
                }

                cur.AreaLevel = parentObj.AreaLevel + 1;
                cur.AreaBUPattern = string.IsNullOrWhiteSpace(parentObj.AreaBUPattern) ? $"{newParent}/{cur.AreaCode}" : $"{parentObj.AreaBUPattern}/{cur.AreaCode}";
                cur.AreaBUCode = cur.AreaBUPattern.Replace('/', '.');
            }
            else
            {
                cur.AreaLevel = 0;
                cur.AreaBUPattern = cur.AreaCode;
                cur.AreaBUCode = cur.AreaCode;
            }
            cur.AreaCodeParent = newParent;
        }
        if (req.AreaLevel.HasValue) cur.AreaLevel = req.AreaLevel.Value;

        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task DeleteAreaAsync(string areaCode)
    {
        var code = (areaCode ?? "").Trim();
        var cur = await db.MstAreas.FirstOrDefaultAsync(a => a.AreaCode == code)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_Area_CheckDB_AreaNotFound, $"Không tìm thấy khu vực '{code}'.");

        if (await db.MstAreas.AnyAsync(a => a.AreaCodeParent == code))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_AreaMarket_Update_InvalidAreaCodeParent, $"Không thể xóa khu vực '{code}' vì đang có khu vực con.");
        if (await db.MstCustomerInAreas.AnyAsync(x => x.AreaCode == code) || await db.Customers.AnyAsync(c => c.AreaCode == code))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_Area_Check_CustomerUsedArea, $"Không thể xóa khu vực '{code}' vì đang gắn với khách hàng.");

        db.MstAreas.Remove(cur);
        await db.SaveChangesAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 7: Sys_User/LoadMst_Customer
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<Customer>> LoadCustomersByMstAsync(string? mst, bool dealerOnly = true, string? q = null)
    {
        var query = db.Customers.Where(c => c.FlagActive);
        if (dealerOnly)
            query = query.Where(c => c.FlagDealer);
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var mstExact = mst.Trim();
            query = query.Where(c => c.Mst == mstExact || c.TaxCode == mstExact);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(c => EF.Functions.Like(c.CustomerCode, pat) || EF.Functions.Like(c.CustomerName, pat));
        }

        return await query.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 8: LoadData/LoadMst_CustomerGroup (Kiểm tra Parent + Chống Self-Cycle)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstCustomerGroup>> GetCustomerGroupsAsync(string? q = null, bool activeOnly = false)
    {
        var query = db.MstCustomerGroups.AsQueryable();
        if (activeOnly) query = query.Where(g => g.FlagActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(g => EF.Functions.Like(g.CustomerGrpCode, pat) || EF.Functions.Like(g.CustomerGrpName, pat));
        }
        return await query.AsNoTracking().OrderBy(g => g.CustomerGrpLevel).ThenBy(g => g.CustomerGrpCode).ToListAsync();
    }

    public async Task<MstCustomerGroup> CreateCustomerGroupAsync(MstCustomerGroupCreateReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.CustomerGrpName))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_Create_InvalidOrganName, "Tên nhóm khách hàng không được trống.");

        var code = string.IsNullOrWhiteSpace(req.CustomerGrpCode)
            ? $"CG-{DateTime.UtcNow:yyMMddHHmmss}"
            : req.CustomerGrpCode.Trim().ToUpperInvariant();

        if (await db.MstCustomerGroups.AnyAsync(g => g.CustomerGrpCode == code))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_CheckDB_OrganExist, $"Nhóm khách hàng '{code}' đã tồn tại.");

        var parent = string.IsNullOrWhiteSpace(req.CustomerGrpCodeParent) ? "ALL" : req.CustomerGrpCodeParent.Trim().ToUpperInvariant();
        if (string.Equals(parent, code, StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_Save, $"Nhóm khách hàng '{code}' không thể tự chọn chính mình làm cha (self-cycle).");

        var level = 0;
        var buPattern = code;
        if (!string.Equals(parent, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var parentRow = await db.MstCustomerGroups.FirstOrDefaultAsync(g => g.CustomerGrpCode == parent)
                ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_CheckDB_OrganNotFound, $"Nhóm khách hàng cha '{parent}' không tồn tại.");
            level = parentRow.CustomerGrpLevel + 1;
            buPattern = string.IsNullOrWhiteSpace(parentRow.CustomerGrpBuPattern) ? $"{parent}/{code}" : $"{parentRow.CustomerGrpBuPattern}/{code}";
        }

        var entity = new MstCustomerGroup
        {
            NetworkId = "NET-HTC-01",
            CustomerGrpCode = code,
            CustomerGrpCodeParent = parent,
            CustomerGrpBuCode = buPattern.Replace('/', '.'),
            CustomerGrpBuPattern = buPattern,
            CustomerGrpLevel = level,
            CustomerGrpName = req.CustomerGrpName.Trim(),
            CustomerGrpDesc = req.CustomerGrpDesc?.Trim(),
            FlagActive = req.FlagActive,
            CodeGuid = Guid.NewGuid().ToString("D"),
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstCustomerGroups.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstCustomerGroup> UpdateCustomerGroupPartialAsync(string code, MstCustomerGroupPartialReq req, string actor)
    {
        var norm = (code ?? "").Trim();
        var cur = await db.MstCustomerGroups.FirstOrDefaultAsync(g => g.CustomerGrpCode == norm)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_CheckDB_OrganNotFound, $"Không tìm thấy nhóm khách hàng '{norm}'.");

        if (req.CustomerGrpName != null)
        {
            if (string.IsNullOrWhiteSpace(req.CustomerGrpName))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_UpdateX_InvalidOrganName, "Tên nhóm khách hàng không được rỗng.");
            cur.CustomerGrpName = req.CustomerGrpName.Trim();
        }
        if (req.CustomerGrpDesc != null) cur.CustomerGrpDesc = req.CustomerGrpDesc.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;

        if (req.CustomerGrpCodeParent != null)
        {
            var newParent = string.IsNullOrWhiteSpace(req.CustomerGrpCodeParent) ? "ALL" : req.CustomerGrpCodeParent.Trim().ToUpperInvariant();
            if (string.Equals(newParent, cur.CustomerGrpCode, StringComparison.OrdinalIgnoreCase))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_Save, $"Nhóm khách hàng '{cur.CustomerGrpCode}' không thể tự làm cha chính mình (self-cycle).");

            if (!string.Equals(newParent, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                var allGroups = await db.MstCustomerGroups.ToDictionaryAsync(g => g.CustomerGrpCode, StringComparer.OrdinalIgnoreCase);
                if (!allGroups.TryGetValue(newParent, out var parentObj))
                    throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_CheckDB_OrganNotFound, $"Nhóm khách hàng cha '{newParent}' không tồn tại.");

                var cursor = newParent;
                var guard = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { cur.CustomerGrpCode };
                while (!string.IsNullOrWhiteSpace(cursor) && !string.Equals(cursor, "ALL", StringComparison.OrdinalIgnoreCase))
                {
                    if (!guard.Add(cursor))
                        throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_Save, $"Phát hiện vòng lặp cha-con khi gán '{newParent}' làm cha của '{cur.CustomerGrpCode}'.");
                    cursor = allGroups.TryGetValue(cursor, out var node) ? (node.CustomerGrpCodeParent ?? "ALL") : "ALL";
                }

                cur.CustomerGrpLevel = parentObj.CustomerGrpLevel + 1;
                cur.CustomerGrpBuPattern = string.IsNullOrWhiteSpace(parentObj.CustomerGrpBuPattern) ? $"{newParent}/{cur.CustomerGrpCode}" : $"{parentObj.CustomerGrpBuPattern}/{cur.CustomerGrpCode}";
                cur.CustomerGrpBuCode = cur.CustomerGrpBuPattern.Replace('/', '.');
            }
            else
            {
                cur.CustomerGrpLevel = 0;
                cur.CustomerGrpBuPattern = cur.CustomerGrpCode;
                cur.CustomerGrpBuCode = cur.CustomerGrpCode;
            }
            cur.CustomerGrpCodeParent = newParent;
        }
        if (req.CustomerGrpLevel.HasValue) cur.CustomerGrpLevel = req.CustomerGrpLevel.Value;

        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task DeleteCustomerGroupAsync(string code)
    {
        var norm = (code ?? "").Trim();
        var cur = await db.MstCustomerGroups.FirstOrDefaultAsync(g => g.CustomerGrpCode == norm)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_CheckDB_OrganNotFound, $"Không tìm thấy nhóm khách hàng '{norm}'.");
        if (await db.MstCustomerGroups.AnyAsync(g => g.CustomerGrpCodeParent == norm))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerGroup_Save, $"Nhóm khách hàng '{norm}' đang có nhóm con, không thể xóa.");
        db.MstCustomerGroups.Remove(cur);
        await db.SaveChangesAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 9: LoadData/LoadMst_CustomerSource (Kiểm tra Parent + Chống Self-Cycle)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstCustomerSource>> GetCustomerSourcesAsync(string? q = null, bool activeOnly = false)
    {
        var query = db.MstCustomerSources.AsQueryable();
        if (activeOnly) query = query.Where(s => s.FlagActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(s => EF.Functions.Like(s.CustomerSourceCode, pat) || EF.Functions.Like(s.CustomerSourceName, pat));
        }
        return await query.AsNoTracking().OrderBy(s => s.CustomerSourceLevel).ThenBy(s => s.CustomerSourceCode).ToListAsync();
    }

    public async Task<MstCustomerSource> CreateCustomerSourceAsync(MstCustomerSourceCreateReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.CustomerSourceName))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_Create_InvalidOrganName, "Tên nguồn khách hàng không được trống.");

        var code = string.IsNullOrWhiteSpace(req.CustomerSourceCode)
            ? $"CS-{DateTime.UtcNow:yyMMddHHmmss}"
            : req.CustomerSourceCode.Trim().ToUpperInvariant();

        if (await db.MstCustomerSources.AnyAsync(s => s.CustomerSourceCode == code))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_CheckDB_OrganExist, $"Nguồn khách hàng '{code}' đã tồn tại.");

        var parent = string.IsNullOrWhiteSpace(req.CustomerSourceCodeParent) ? "ALL" : req.CustomerSourceCodeParent.Trim().ToUpperInvariant();
        if (string.Equals(parent, code, StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_Save, $"Nguồn khách hàng '{code}' không thể tự chọn chính mình làm cha (self-cycle).");

        var level = 0;
        var buPattern = code;
        if (!string.Equals(parent, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var parentRow = await db.MstCustomerSources.FirstOrDefaultAsync(s => s.CustomerSourceCode == parent)
                ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_CheckDB_OrganNotFound, $"Nguồn khách hàng cha '{parent}' không tồn tại.");
            level = parentRow.CustomerSourceLevel + 1;
            buPattern = string.IsNullOrWhiteSpace(parentRow.CustomerSourceBuPattern) ? $"{parent}/{code}" : $"{parentRow.CustomerSourceBuPattern}/{code}";
        }

        var entity = new MstCustomerSource
        {
            NetworkId = "NET-HTC-01",
            CustomerSourceCode = code,
            CustomerSourceCodeParent = parent,
            CustomerSourceBuCode = buPattern.Replace('/', '.'),
            CustomerSourceBuPattern = buPattern,
            CustomerSourceLevel = level,
            CustomerSourceName = req.CustomerSourceName.Trim(),
            CustomerSourceDesc = req.CustomerSourceDesc?.Trim(),
            FlagActive = req.FlagActive,
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.MstCustomerSources.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstCustomerSource> UpdateCustomerSourcePartialAsync(string code, MstCustomerSourcePartialReq req, string actor)
    {
        var norm = (code ?? "").Trim();
        var cur = await db.MstCustomerSources.FirstOrDefaultAsync(s => s.CustomerSourceCode == norm)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_CheckDB_OrganNotFound, $"Không tìm thấy nguồn khách hàng '{norm}'.");

        if (req.CustomerSourceName != null)
        {
            if (string.IsNullOrWhiteSpace(req.CustomerSourceName))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_UpdateX_InvalidOrganName, "Tên nguồn khách hàng không được rỗng.");
            cur.CustomerSourceName = req.CustomerSourceName.Trim();
        }
        if (req.CustomerSourceDesc != null) cur.CustomerSourceDesc = req.CustomerSourceDesc.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;

        if (req.CustomerSourceCodeParent != null)
        {
            var newParent = string.IsNullOrWhiteSpace(req.CustomerSourceCodeParent) ? "ALL" : req.CustomerSourceCodeParent.Trim().ToUpperInvariant();
            if (string.Equals(newParent, cur.CustomerSourceCode, StringComparison.OrdinalIgnoreCase))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_Save, $"Nguồn khách hàng '{cur.CustomerSourceCode}' không thể tự làm cha chính mình (self-cycle).");

            if (!string.Equals(newParent, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                var allSources = await db.MstCustomerSources.ToDictionaryAsync(s => s.CustomerSourceCode, StringComparer.OrdinalIgnoreCase);
                if (!allSources.TryGetValue(newParent, out var parentObj))
                    throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_CheckDB_OrganNotFound, $"Nguồn khách hàng cha '{newParent}' không tồn tại.");

                var cursor = newParent;
                var guard = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { cur.CustomerSourceCode };
                while (!string.IsNullOrWhiteSpace(cursor) && !string.Equals(cursor, "ALL", StringComparison.OrdinalIgnoreCase))
                {
                    if (!guard.Add(cursor))
                        throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_Save, $"Phát hiện vòng lặp cha-con khi gán '{newParent}' làm cha của '{cur.CustomerSourceCode}'.");
                    cursor = allSources.TryGetValue(cursor, out var node) ? (node.CustomerSourceCodeParent ?? "ALL") : "ALL";
                }

                cur.CustomerSourceLevel = parentObj.CustomerSourceLevel + 1;
                cur.CustomerSourceBuPattern = string.IsNullOrWhiteSpace(parentObj.CustomerSourceBuPattern) ? $"{newParent}/{cur.CustomerSourceCode}" : $"{parentObj.CustomerSourceBuPattern}/{cur.CustomerSourceCode}";
                cur.CustomerSourceBuCode = cur.CustomerSourceBuPattern.Replace('/', '.');
            }
            else
            {
                cur.CustomerSourceLevel = 0;
                cur.CustomerSourceBuPattern = cur.CustomerSourceCode;
                cur.CustomerSourceBuCode = cur.CustomerSourceCode;
            }
            cur.CustomerSourceCodeParent = newParent;
        }
        if (req.CustomerSourceLevel.HasValue) cur.CustomerSourceLevel = req.CustomerSourceLevel.Value;

        cur.LogLuAt = DateTime.UtcNow;
        cur.LogLuBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    public async Task DeleteCustomerSourceAsync(string code)
    {
        var norm = (code ?? "").Trim();
        var cur = await db.MstCustomerSources.FirstOrDefaultAsync(s => s.CustomerSourceCode == norm)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_CheckDB_OrganNotFound, $"Không tìm thấy nguồn khách hàng '{norm}'.");
        if (await db.MstCustomerSources.AnyAsync(s => s.CustomerSourceCodeParent == norm))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_CustomerSource_Save, $"Nguồn khách hàng '{norm}' đang có nguồn con, không thể xóa.");
        db.MstCustomerSources.Remove(cur);
        await db.SaveChangesAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 10 & 11: LoadMst_District & LoadMst_DistrictInSolution
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<MstProvince>> GetProvincesAsync()
        => db.MstProvinces.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.ProvinceCode).ToListAsync();

    public async Task<List<MstDistrict>> LoadDistrictsByProvinceAsync(string? provinceCode, string? q = null, bool activeOnly = true)
    {
        // Chuẩn nguồn LoadDataController.LoadMst_District & BaseController.LoadMst_DistrictInSolution:
        // nếu provinceCode rỗng -> trả về danh sách rỗng []
        if (string.IsNullOrWhiteSpace(provinceCode))
            return [];

        var pc = provinceCode.Trim();
        var query = db.MstDistricts.Where(d => d.ProvinceCode == pc);
        if (activeOnly)
            query = query.Where(d => d.FlagActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(d => EF.Functions.Like(d.DistrictCode, pat) || EF.Functions.Like(d.DistrictName, pat));
        }

        return await query.AsNoTracking().OrderBy(d => d.DistrictCode).ToListAsync();
    }

    public async Task<MstDistrict> CreateDistrictAsync(MstDistrictCreateReq req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.DistrictCode))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_District_Create_InvalidDistrictCode, "Mã Quận/Huyện không được trống.");
        if (string.IsNullOrWhiteSpace(req.DistrictName))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_District_Create_InvalidDistrictName, "Tên Quận/Huyện không được trống.");
        if (string.IsNullOrWhiteSpace(req.ProvinceCode))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_Province_CheckDB_ProvinceNotFound, "Mã Tỉnh/Thành phố không được trống.");

        var pc = req.ProvinceCode.Trim();
        if (!await db.MstProvinces.AnyAsync(p => p.ProvinceCode == pc))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_Province_CheckDB_ProvinceNotFound, $"Không tìm thấy Tỉnh/Thành phố '{pc}'.");

        var dc = req.DistrictCode.Trim();
        if (await db.MstDistricts.AnyAsync(d => d.DistrictCode == dc))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_District_CheckDB_DistrictExist, $"Quận/Huyện '{dc}' đã tồn tại.");

        var entity = new MstDistrict
        {
            DistrictCode = dc,
            ProvinceCode = pc,
            DistrictName = req.DistrictName.Trim(),
            FlagActive = req.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.MstDistricts.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstDistrict> UpdateDistrictPartialAsync(string districtCode, MstDistrictPartialReq req, string actor)
    {
        var dc = (districtCode ?? "").Trim();
        var cur = await db.MstDistricts.FirstOrDefaultAsync(d => d.DistrictCode == dc)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_District_CheckDB_DistrictNotFound, $"Không tìm thấy Quận/Huyện '{dc}'.");

        if (req.ProvinceCode != null)
        {
            var pc = req.ProvinceCode.Trim();
            if (!await db.MstProvinces.AnyAsync(p => p.ProvinceCode == pc))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_Province_CheckDB_ProvinceNotFound, $"Không tìm thấy Tỉnh/Thành phố '{pc}'.");
            cur.ProvinceCode = pc;
        }
        if (req.DistrictName != null)
        {
            if (string.IsNullOrWhiteSpace(req.DistrictName))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_District_Update_InvalidDistrictName, "Tên Quận/Huyện không được rỗng.");
            cur.DistrictName = req.DistrictName.Trim();
        }
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;

        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MÀN 12: LoadData/LoadMst_GovIDType
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstGovIdType>> LoadGovIdTypesAsync(string? q = null, bool activeOnly = false)
    {
        var query = db.MstGovIdTypes.AsQueryable();
        if (activeOnly) query = query.Where(g => g.FlagActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = LikePat(q);
            query = query.Where(g => EF.Functions.Like(g.GovIdType, pat) || EF.Functions.Like(g.GovIdTypeName, pat));
        }
        return await query.AsNoTracking().OrderBy(g => g.GovIdType).ToListAsync();
    }

    public async Task<MstGovIdType> CreateGovIdTypeAsync(MstGovIdTypeCreateReq req, string actor)
    {
        var code = (req.GovIDType ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || string.IsNullOrWhiteSpace(req.GovIDTypeName))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_GovIDType_CheckDB_GovIDTypeNotFound, "Mã và Tên loại giấy tờ không được trống.");

        if (await db.MstGovIdTypes.AnyAsync(g => g.GovIdType == code))
            throw new SkycicBizException(Wave6ErrorCodes.Mst_GovIDType_CheckDB_GovIDTypeExist, $"Loại giấy tờ '{code}' đã tồn tại.");

        var entity = new MstGovIdType
        {
            NetworkId = "NET-HTC-01",
            GovIdType = code,
            GovIdTypeName = req.GovIDTypeName.Trim(),
            Remark = req.Remark?.Trim(),
            FlagActive = req.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.MstGovIdTypes.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task<MstGovIdType> UpdateGovIdTypePartialAsync(string govIdType, MstGovIdTypePartialReq req, string actor)
    {
        var code = (govIdType ?? "").Trim();
        var cur = await db.MstGovIdTypes.FirstOrDefaultAsync(g => g.GovIdType == code)
            ?? throw new SkycicBizException(Wave6ErrorCodes.Mst_GovIDType_CheckDB_GovIDTypeNotFound, $"Không tìm thấy loại giấy tờ '{code}'.");

        if (req.GovIDTypeName != null)
        {
            if (string.IsNullOrWhiteSpace(req.GovIDTypeName))
                throw new SkycicBizException(Wave6ErrorCodes.Mst_GovIDType_CheckDB_GovIDTypeNotFound, "Tên loại giấy tờ không được rỗng.");
            cur.GovIdTypeName = req.GovIDTypeName.Trim();
        }
        if (req.Remark != null) cur.Remark = req.Remark.Trim();
        if (req.FlagActive.HasValue) cur.FlagActive = req.FlagActive.Value;

        cur.LogLUDTimeUTC = DateTime.UtcNow;
        cur.LogLUBy = actor;
        await db.SaveChangesAsync();
        return cur;
    }

    private async Task<Dictionary<int, decimal>> GetStockByProductAsync()
    {
        var lines = await db.DocLines
            .AsNoTracking()
            .Include(l => l.Doc)
            .Where(l => l.Doc != null && l.Doc.Status == DocStatus.Posted)
            .ToListAsync();

        var dict = new Dictionary<int, decimal>();
        foreach (var l in lines)
        {
            if (l.Doc == null) continue;
            var delta = l.Doc.Type == DocType.In ? l.Quantity
                : l.Doc.Type == DocType.Out ? -l.Quantity
                : 0;
            if (delta == 0) continue;
            dict[l.ProductId] = dict.GetValueOrDefault(l.ProductId) + delta;
        }
        return dict;
    }
}
