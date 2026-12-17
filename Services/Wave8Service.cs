using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// DTO & FILTER MODELS — WAVE 8 (11 MÀN 1:1 VinaWMS)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class GovTaxIdInput
{
    public string GovTaxId { get; set; } = "";
    public string? NetworkId { get; set; }
    public string? GovTaxIdParent { get; set; }
    public string? GovTaxIdBuCode { get; set; }
    public string? GovTaxIdBuPattern { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxIdLevel { get; set; }
    public string? GovTaxName { get; set; }
    public string? Level { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class ProvinceInput
{
    public string ProvinceCode { get; set; } = "";
    public string? ProvinceName { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class DistrictInput
{
    public string DistrictCode { get; set; } = "";
    public string? ProvinceCode { get; set; }
    public string? DistrictName { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class WardInput
{
    public string WardCode { get; set; } = "";
    public string? NetworkId { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardName { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class PhuTungSerPackRow
{
    public int ProductId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductType { get; set; } = "PRODUCT";
    public string? ProductLevelSys { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? BrandCode { get; set; }
    public string ProductName { get; set; } = "";
    public string? ProductNameEn { get; set; }
    public string? ProductBarCode { get; set; }
    public bool FlagSerial { get; set; }
    public bool FlagLot { get; set; }
    public decimal ValConvert { get; set; }
    public string UnitCode { get; set; } = "";
    public bool FlagSell { get; set; }
    public bool FlagBuy { get; set; }
    public decimal UpBuy { get; set; }
    public decimal UpSell { get; set; }
    public string? VatRateCode { get; set; }
    public decimal VatRate { get; set; }
    public int QtyMaxSt { get; set; }
    public int QtyMinSt { get; set; }
    public int QtyEffSt { get; set; }
    public string? Remark { get; set; }
    public decimal QtyTotalOk { get; set; }
}

public sealed class CusReturnProductLoadRow
{
    public int LineId { get; set; }
    public int ProductId { get; set; }
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal Qty { get; set; }
    public string? InvCodeInActual { get; set; }
    public decimal UpCusReturn { get; set; }
    public decimal UpCusReturnDesc { get; set; }
    public decimal VatRate { get; set; }
    public decimal ValCusReturnAfterDesc { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagSerial { get; set; }
    public bool FlagCombo { get; set; }
    public string? Remark { get; set; }
    public List<Product> BaseUnits { get; set; } = [];
}

public sealed class CusReturnLoadProductInput
{
    public string ProductCode { get; set; } = "";
    public string? UnitCode { get; set; }
    public decimal Qty { get; set; }
    public string? InvCodeInActual { get; set; }
    public decimal UpCusReturn { get; set; }
    public decimal UpCusReturnDesc { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public string? Remark { get; set; }
}

public sealed class LoadQrCodeRowInput
{
    public string? ProductCodeUser { get; set; }
    public string? ProductCode { get; set; }
    public string? QrCode { get; set; }
    public string? NetworkId { get; set; }
    public string? BoxNo { get; set; }
    public string? CanNo { get; set; }
    public string? ProductLotNo { get; set; }
    public string? ShiftInCode { get; set; }
    public string? UserKcs { get; set; }
}

public sealed class UserMapInvSaveRow
{
    public string UserCode { get; set; } = "";
    public string? Remark { get; set; }
}

public interface IWave8Service
{
    // 1 & 2. LoadMst_GovTaxID & LoadMst_GovTaxIDInSolution
    Task<List<MstGovTaxId>> ListGovTaxIdsAsync(string? districtCode, string? provinceCode, string? keyword, bool onlyActive = false);
    Task<MstGovTaxId?> GetGovTaxIdAsync(string govTaxId);
    Task<MstGovTaxId> SaveGovTaxIdAsync(GovTaxIdInput input, bool isNew, bool isPartialUpdate, string actor);

    // 3. LoadMst_NNT
    Task<List<MstNnt>> ListNntsForDropdownAsync(string? networkId, string? keyword, bool onlyActive = false);

    // 4. LoadMst_PhuTung_SerPack
    Task<PagedResult<PhuTungSerPackRow>> SearchPhuTungSerPackPagedAsync(string? keyword, int page = 1, int pageSize = 10);

    // 5. LoadMst_Province (+ Mst_District hỗ trợ FK)
    Task<List<MstProvince>> ListProvincesAsync(string? keyword, bool onlyActive = false);
    Task<MstProvince?> GetProvinceAsync(string provinceCode);
    Task<MstProvince> SaveProvinceAsync(ProvinceInput input, bool isNew, bool isPartialUpdate, string actor);
    Task<List<MstDistrict>> ListDistrictsAsync(string? provinceCode, string? keyword, bool onlyActive = false);
    Task<MstDistrict?> GetDistrictAsync(string districtCode);
    Task<MstDistrict> SaveDistrictAsync(DistrictInput input, bool isNew, bool isPartialUpdate, string actor);

    // 6. LoadMst_Ward (kiểm FK Province/District)
    Task<List<MstWard>> ListWardsAsync(string? provinceCode, string? districtCode, string? keyword, bool onlyActive = false);
    Task<MstWard?> GetWardAsync(string wardCode);
    Task<MstWard> SaveWardAsync(WardInput input, bool isNew, bool isPartialUpdate, string actor);

    // 7. InvF_InventoryCusReturn/LoadProduct
    Task<(InvCusReturn? Doc, List<CusReturnProductLoadRow> Rows, List<Product> Catalog)> LoadCusReturnProductsAsync(int? cusReturnId, string? keyword);
    Task<List<CusReturnProductLoadRow>> SaveCusReturnLoadedProductsAsync(int cusReturnId, List<CusReturnLoadProductInput> lines, string actor);

    // 8. InvF_InventoryIn/LoadQRCode (tách biến cục bộ tránh rò LOT/SHIFT/KCS)
    Task<(StockDoc? Doc, List<InvInQr> Rows)> LoadInvInQrCodesAsync(int? docId, string? keyword);
    Task<List<InvInQr>> BatchLoadQrCodesAsync(int docId, int? defaultProductId, string? rawText, List<LoadQrCodeRowInput>? rows, string actor);

    // 9. Sys_Group/GetSysObject (lọc ObjectType != "FUNC", chống wipe khi scoped, recompute MENU+BUTTON+FUNC)
    Task<(SysGroup? Group, List<SysObject> VisibleObjects, HashSet<string> AssignedCodes, List<SysGroup> AllGroups)> GetSysGroupObjectsAsync(string groupCode, string? keyword = null);
    Task<(int TotalAssigned, int RecomputedFuncCount)> SaveSysGroupObjectsAsync(string groupCode, List<string> selectedCodes, List<string>? visibleCodes, bool scoped, string actor);

    // 10. Sys_Group/GetSysUser (chống wipe khi scoped)
    Task<(SysGroup? Group, List<SysUser> VisibleUsers, HashSet<string> AssignedUserCodes, List<SysGroup> AllGroups)> GetSysGroupUsersAsync(string groupCode, string? keyword = null);
    Task<int> SaveSysGroupUsersAsync(string groupCode, List<string> selectedUserCodes, List<string>? visibleCodes, bool scoped, string actor);

    // 11. Mst_UserMapInventory/GetUserMapInventory
    Task<(Warehouse? Warehouse, List<SysUser> VisibleUsers, List<MstUserMapInventory> Mappings, List<Warehouse> AllWarehouses)> GetUserMapInventoryAsync(string invCode, string? keyword = null);
    Task<int> SaveUserMapInventoryAsync(string invCode, List<UserMapInvSaveRow> selectedUsers, List<string>? visibleCodes, bool scoped, string actor);
}

public class Wave8Service(AppDbContext db, IWmsService wms) : IWave8Service
{
    private static string LikePat(string raw)
        => "%" + raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    // ═══════════════════════════════════════════════════════════════════════
    // 1 & 2. Mst_GovTaxID (LoadMst_GovTaxID & LoadMst_GovTaxIDInSolution)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstGovTaxId>> ListGovTaxIdsAsync(string? districtCode, string? provinceCode, string? keyword, bool onlyActive = false)
    {
        var q = db.MstGovTaxIds.AsNoTracking();
        if (onlyActive) q = q.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(districtCode))
        {
            var dc = districtCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DistrictCode != null && x.DistrictCode.ToUpper() == dc);
        }
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ProvinceCode != null && x.ProvinceCode.ToUpper() == pc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.GovTaxId, p, "\\") || EF.Functions.Like(x.GovTaxName, p, "\\") || (x.Address != null && EF.Functions.Like(x.Address, p, "\\")));
        }
        return await q.AsNoTracking().OrderBy(x => x.GovTaxId).ToListAsync();
    }

    public async Task<MstGovTaxId?> GetGovTaxIdAsync(string govTaxId)
    {
        if (string.IsNullOrWhiteSpace(govTaxId)) return null;
        var id = govTaxId.Trim().ToUpperInvariant();
        return await db.MstGovTaxIds.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxId.ToUpper() == id);
    }

    public async Task<MstGovTaxId> SaveGovTaxIdAsync(GovTaxIdInput input, bool isNew, bool isPartialUpdate, string actor)
    {
        var code = input.GovTaxId?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_GovTaxID_Create_InvalidGovTaxID", "Mã cơ quan thuế (GovTaxID) không được trống.");

        var codeUpper = code.ToUpperInvariant();
        var existing = await db.MstGovTaxIds.FirstOrDefaultAsync(x => x.GovTaxId.ToUpper() == codeUpper);
        if (isNew)
        {
            if (existing != null)
                throw new SkycicBizException("ErridnInventory.Mst_GovTaxID_CheckDB_GovTaxIDExist", $"Mã cơ quan thuế '{code}' đã tồn tại.");
            if (string.IsNullOrWhiteSpace(input.GovTaxName))
                throw new SkycicBizException("ErridnInventory.Mst_GovTaxID_Create_InvalidGovTaxName", "Tên cơ quan thuế (GovTaxName) không được trống.");

            var row = new MstGovTaxId
            {
                GovTaxId = code,
                NetworkId = input.NetworkId?.Trim(),
                GovTaxIdParent = input.GovTaxIdParent?.Trim(),
                GovTaxIdBuCode = input.GovTaxIdBuCode?.Trim(),
                GovTaxIdBuPattern = input.GovTaxIdBuPattern?.Trim(),
                ProvinceCode = input.ProvinceCode?.Trim(),
                DistrictCode = input.DistrictCode?.Trim(),
                GovTaxIdLevel = input.GovTaxIdLevel?.Trim(),
                GovTaxName = input.GovTaxName.Trim(),
                Level = input.Level?.Trim(),
                Address = input.Address?.Trim(),
                ContactEmail = input.ContactEmail?.Trim(),
                ContactPhone = input.ContactPhone?.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLuAt = DateTime.Now,
                LogLuBy = actor
            };
            db.MstGovTaxIds.Add(row);
            await db.SaveChangesAsync();
            return row;
        }

        if (existing == null)
            throw new SkycicBizException("ErridnInventory.Mst_GovTaxID_CheckDB_GovTaxIDNotFound", $"Không tìm thấy cơ quan thuế '{code}'.");

        if (!isPartialUpdate)
        {
            if (string.IsNullOrWhiteSpace(input.GovTaxName))
                throw new SkycicBizException("ErridnInventory.Mst_GovTaxID_Update_InvalidGovTaxName", "Tên cơ quan thuế không được trống.");
            existing.NetworkId = input.NetworkId?.Trim();
            existing.GovTaxIdParent = input.GovTaxIdParent?.Trim();
            existing.GovTaxIdBuCode = input.GovTaxIdBuCode?.Trim();
            existing.GovTaxIdBuPattern = input.GovTaxIdBuPattern?.Trim();
            existing.ProvinceCode = input.ProvinceCode?.Trim();
            existing.DistrictCode = input.DistrictCode?.Trim();
            existing.GovTaxIdLevel = input.GovTaxIdLevel?.Trim();
            existing.GovTaxName = input.GovTaxName.Trim();
            existing.Level = input.Level?.Trim();
            existing.Address = input.Address?.Trim();
            existing.ContactEmail = input.ContactEmail?.Trim();
            existing.ContactPhone = input.ContactPhone?.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }
        else
        {
            if (input.NetworkId != null) existing.NetworkId = input.NetworkId.Trim();
            if (input.GovTaxIdParent != null) existing.GovTaxIdParent = input.GovTaxIdParent.Trim();
            if (input.GovTaxIdBuCode != null) existing.GovTaxIdBuCode = input.GovTaxIdBuCode.Trim();
            if (input.GovTaxIdBuPattern != null) existing.GovTaxIdBuPattern = input.GovTaxIdBuPattern.Trim();
            if (input.ProvinceCode != null) existing.ProvinceCode = input.ProvinceCode.Trim();
            if (input.DistrictCode != null) existing.DistrictCode = input.DistrictCode.Trim();
            if (input.GovTaxIdLevel != null) existing.GovTaxIdLevel = input.GovTaxIdLevel.Trim();
            if (input.GovTaxName != null)
            {
                if (string.IsNullOrWhiteSpace(input.GovTaxName))
                    throw new SkycicBizException("ErridnInventory.Mst_GovTaxID_Update_InvalidGovTaxName", "Tên cơ quan thuế không được trống.");
                existing.GovTaxName = input.GovTaxName.Trim();
            }
            if (input.Level != null) existing.Level = input.Level.Trim();
            if (input.Address != null) existing.Address = input.Address.Trim();
            if (input.ContactEmail != null) existing.ContactEmail = input.ContactEmail.Trim();
            if (input.ContactPhone != null) existing.ContactPhone = input.ContactPhone.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }

        existing.LogLuAt = DateTime.Now;
        existing.LogLuBy = actor;
        await db.SaveChangesAsync();
        return existing;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 3. LoadMst_NNT
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstNnt>> ListNntsForDropdownAsync(string? networkId, string? keyword, bool onlyActive = false)
    {
        var q = db.MstNnts.AsNoTracking();
        if (onlyActive) q = q.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(networkId))
        {
            var net = networkId.Trim().ToUpperInvariant();
            q = q.Where(x => x.NetworkId != null && x.NetworkId.ToUpper() == net);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.Mst, p, "\\")
                || (x.OrgIdRef != null && EF.Functions.Like(x.OrgIdRef, p, "\\"))
                || EF.Functions.Like(x.NntFullName, p, "\\"));
        }
        return await q.AsNoTracking().OrderBy(x => x.OrgIdRef).ThenBy(x => x.Mst).ToListAsync();
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 4. LoadMst_PhuTung_SerPack
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResult<PhuTungSerPackRow>> SearchPhuTungSerPackPagedAsync(string? keyword, int page = 1, int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var q = db.Products.AsNoTracking()
            .Where(p => p.FlagActive && p.FlagSell && !p.FlagFg && p.ProductType == "PRODUCT"
                && (p.ProductLevelSys == null || p.ProductLevelSys == "" || p.ProductLevelSys == "ROOTPRD" || p.ProductLevelSys == "BASEPRD"));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(p => EF.Functions.Like(p.Code, pat, "\\")
                || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat, "\\"))
                || EF.Functions.Like(p.Name, pat, "\\")
                || (p.Remark != null && EF.Functions.Like(p.Remark, pat, "\\")));
        }

        var total = await q.CountAsync();
        var prods = await q.AsNoTracking().OrderBy(p => p.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var balances = await wms.BalancesAsync(null);
        var qtyByProd = balances.GroupBy(b => b.ProductCode).ToDictionary(g => g.Key, g => (decimal)g.Sum(x => x.Qty), StringComparer.OrdinalIgnoreCase);

        var items = prods.Select(p => new PhuTungSerPackRow
        {
            ProductId = p.Id,
            ProductCode = p.Code,
            ProductCodeUser = p.ProductCodeUser ?? p.Code,
            ProductCodeBase = p.ProductCodeBase ?? p.Code,
            ProductCodeRoot = p.ProductCodeRoot ?? p.Code,
            ProductType = p.ProductType,
            ProductLevelSys = p.ProductLevelSys,
            ProductGrpCode = p.ProductGrpCode,
            BrandCode = p.BrandCode,
            ProductName = p.Name,
            ProductNameEn = p.ProductNameEn,
            ProductBarCode = p.Barcode,
            FlagSerial = p.FlagSerial,
            FlagLot = p.FlagLot,
            ValConvert = p.ValConvert,
            UnitCode = p.Uom,
            FlagSell = p.FlagSell,
            FlagBuy = p.FlagBuy,
            UpBuy = p.CostPrice,
            UpSell = p.SalePrice,
            VatRateCode = p.VatRateCode,
            VatRate = p.VatRate,
            QtyMaxSt = p.MaxStock,
            QtyMinSt = p.MinStock,
            QtyEffSt = p.QtyEffSt,
            Remark = p.Remark,
            QtyTotalOk = qtyByProd.TryGetValue(p.Code, out var qty) ? qty : 0m
        }).ToList();

        return new PagedResult<PhuTungSerPackRow>(items, total, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 5. LoadMst_Province & Mst_District
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstProvince>> ListProvincesAsync(string? keyword, bool onlyActive = false)
    {
        var q = db.MstProvinces.AsNoTracking();
        if (onlyActive) q = q.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.ProvinceCode, pat, "\\") || EF.Functions.Like(x.ProvinceName, pat, "\\"));
        }
        return await q.AsNoTracking().OrderBy(x => x.ProvinceCode).ToListAsync();
    }

    public async Task<MstProvince?> GetProvinceAsync(string provinceCode)
    {
        if (string.IsNullOrWhiteSpace(provinceCode)) return null;
        var pc = provinceCode.Trim().ToUpperInvariant();
        return await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode.ToUpper() == pc);
    }

    public async Task<MstProvince> SaveProvinceAsync(ProvinceInput input, bool isNew, bool isPartialUpdate, string actor)
    {
        var code = input.ProvinceCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Province_Create_InvalidProvinceCode", "Mã tỉnh/thành phố (ProvinceCode) không được trống.");

        var codeUpper = code.ToUpperInvariant();
        var existing = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode.ToUpper() == codeUpper);
        if (isNew)
        {
            if (existing != null)
                throw new SkycicBizException("ErridnInventory.Mst_Province_CheckDB_ProvinceExist", $"Mã tỉnh '{code}' đã tồn tại.");
            if (string.IsNullOrWhiteSpace(input.ProvinceName))
                throw new SkycicBizException("ErridnInventory.Mst_Province_Create_InvalidProvinceName", "Tên tỉnh/thành phố không được trống.");
            var row = new MstProvince
            {
                ProvinceCode = code,
                ProvinceName = input.ProvinceName.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLuAt = DateTime.Now,
                LogLuBy = actor
            };
            db.MstProvinces.Add(row);
            await db.SaveChangesAsync();
            return row;
        }

        if (existing == null)
            throw new SkycicBizException("ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", $"Không tìm thấy tỉnh '{code}'.");

        if (!isPartialUpdate)
        {
            if (string.IsNullOrWhiteSpace(input.ProvinceName))
                throw new SkycicBizException("ErridnInventory.Mst_Province_Update_InvalidProvinceName", "Tên tỉnh/thành phố không được trống.");
            existing.ProvinceName = input.ProvinceName.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }
        else
        {
            if (input.ProvinceName != null)
            {
                if (string.IsNullOrWhiteSpace(input.ProvinceName))
                    throw new SkycicBizException("ErridnInventory.Mst_Province_Update_InvalidProvinceName", "Tên tỉnh/thành phố không được trống.");
                existing.ProvinceName = input.ProvinceName.Trim();
            }
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }

        existing.LogLuAt = DateTime.Now;
        existing.LogLuBy = actor;
        await db.SaveChangesAsync();
        return existing;
    }

    public async Task<List<MstDistrict>> ListDistrictsAsync(string? provinceCode, string? keyword, bool onlyActive = false)
    {
        var q = db.MstDistricts.AsNoTracking();
        if (onlyActive) q = q.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ProvinceCode.ToUpper() == pc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.DistrictCode, pat, "\\") || EF.Functions.Like(x.DistrictName, pat, "\\"));
        }
        return await q.AsNoTracking().OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).ToListAsync();
    }

    public async Task<MstDistrict?> GetDistrictAsync(string districtCode)
    {
        if (string.IsNullOrWhiteSpace(districtCode)) return null;
        var dc = districtCode.Trim().ToUpperInvariant();
        return await db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(x => x.DistrictCode.ToUpper() == dc);
    }

    public async Task<MstDistrict> SaveDistrictAsync(DistrictInput input, bool isNew, bool isPartialUpdate, string actor)
    {
        var code = input.DistrictCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_District_Create_InvalidDistrictCode", "Mã quận/huyện (DistrictCode) không được trống.");

        var codeUpper = code.ToUpperInvariant();
        var existing = await db.MstDistricts.FirstOrDefaultAsync(x => x.DistrictCode.ToUpper() == codeUpper);
        var targetProv = input.ProvinceCode?.Trim() ?? existing?.ProvinceCode ?? "";
        if (string.IsNullOrWhiteSpace(targetProv))
            throw new SkycicBizException("ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", "Mã tỉnh/thành phố (ProvinceCode) không hợp lệ.");

        var targetProvUpper = targetProv.ToUpperInvariant();
        var prov = await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode.ToUpper() == targetProvUpper);
        if (prov == null)
            throw new SkycicBizException("ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", $"Không tìm thấy tỉnh '{targetProv}'.");

        if (isNew)
        {
            if (existing != null)
                throw new SkycicBizException("ErridnInventory.Mst_District_CheckDB_DistrictExist", $"Mã quận/huyện '{code}' đã tồn tại.");
            if (string.IsNullOrWhiteSpace(input.DistrictName))
                throw new SkycicBizException("ErridnInventory.Mst_District_Create_InvalidDistrictName", "Tên quận/huyện không được trống.");
            var row = new MstDistrict
            {
                DistrictCode = code,
                ProvinceCode = prov.ProvinceCode,
                DistrictName = input.DistrictName.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLuAt = DateTime.Now,
                LogLuBy = actor
            };
            db.MstDistricts.Add(row);
            await db.SaveChangesAsync();
            return row;
        }

        if (existing == null)
            throw new SkycicBizException("ErridnInventory.Mst_District_CheckDB_DistrictNotFound", $"Không tìm thấy quận/huyện '{code}'.");

        if (!isPartialUpdate)
        {
            if (string.IsNullOrWhiteSpace(input.DistrictName))
                throw new SkycicBizException("ErridnInventory.Mst_District_Update_InvalidDistrictName", "Tên quận/huyện không được trống.");
            existing.ProvinceCode = prov.ProvinceCode;
            existing.DistrictName = input.DistrictName.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }
        else
        {
            if (input.ProvinceCode != null) existing.ProvinceCode = prov.ProvinceCode;
            if (input.DistrictName != null)
            {
                if (string.IsNullOrWhiteSpace(input.DistrictName))
                    throw new SkycicBizException("ErridnInventory.Mst_District_Update_InvalidDistrictName", "Tên quận/huyện không được trống.");
                existing.DistrictName = input.DistrictName.Trim();
            }
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }

        existing.LogLuAt = DateTime.Now;
        existing.LogLuBy = actor;
        await db.SaveChangesAsync();
        return existing;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 6. LoadMst_Ward (BẮT BUỘC kiểm FK Province & District)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<List<MstWard>> ListWardsAsync(string? provinceCode, string? districtCode, string? keyword, bool onlyActive = false)
    {
        var q = db.MstWards.AsNoTracking();
        if (onlyActive) q = q.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.ProvinceCode.ToUpper() == pc);
        }
        if (!string.IsNullOrWhiteSpace(districtCode))
        {
            var dc = districtCode.Trim().ToUpperInvariant();
            q = q.Where(x => x.DistrictCode.ToUpper() == dc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.WardCode, pat, "\\") || EF.Functions.Like(x.WardName, pat, "\\"));
        }
        return await q.AsNoTracking().OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).ThenBy(x => x.WardCode).ToListAsync();
    }

    public async Task<MstWard?> GetWardAsync(string wardCode)
    {
        if (string.IsNullOrWhiteSpace(wardCode)) return null;
        var wc = wardCode.Trim().ToUpperInvariant();
        return await db.MstWards.AsNoTracking().FirstOrDefaultAsync(x => x.WardCode.ToUpper() == wc);
    }

    public async Task<MstWard> SaveWardAsync(WardInput input, bool isNew, bool isPartialUpdate, string actor)
    {
        var code = input.WardCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Ward_Create_InvalidWardCode", "Mã phường/xã (WardCode) không được trống.");

        var codeUpper = code.ToUpperInvariant();
        var existing = await db.MstWards.FirstOrDefaultAsync(x => x.WardCode.ToUpper() == codeUpper);
        if (!isNew && existing == null)
            throw new SkycicBizException("ErridnInventory.Mst_Ward_CheckDB_WardNotFound", $"Không tìm thấy phường/xã '{code}'.");

        // Kiểm FK Province & District (áp dụng cho cả Create và Update khi đổi Province/District)
        var targetProv = (input.ProvinceCode != null ? input.ProvinceCode.Trim() : existing?.ProvinceCode ?? "").ToUpperInvariant();
        var targetDist = (input.DistrictCode != null ? input.DistrictCode.Trim() : existing?.DistrictCode ?? "").ToUpperInvariant();

        var prov = await db.MstProvinces.AsNoTracking()
            .FirstOrDefaultAsync(x => x.FlagActive && x.ProvinceCode.ToUpper() == targetProv);
        if (prov == null)
            throw new SkycicBizException("ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", $"Mã tỉnh '{targetProv}' không tồn tại hoặc ngừng hoạt động.");

        var dist = await db.MstDistricts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.FlagActive && x.DistrictCode.ToUpper() == targetDist);
        if (dist == null || !string.Equals(dist.ProvinceCode, prov.ProvinceCode, StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException("ErridnInventory.Mst_District_CheckDB_DistrictNotFound",
                $"Mã quận/huyện '{targetDist}' không tồn tại hoặc không thuộc tỉnh '{prov.ProvinceCode}'.");

        if (isNew)
        {
            if (existing != null)
                throw new SkycicBizException("ErridnInventory.Mst_Ward_CheckDB_WardExist", $"Mã phường/xã '{code}' đã tồn tại.");
            if (string.IsNullOrWhiteSpace(input.WardName))
                throw new SkycicBizException("ErridnInventory.Mst_Ward_Create_InvalidWardName", "Tên phường/xã không được trống.");

            var row = new MstWard
            {
                WardCode = code,
                NetworkId = input.NetworkId?.Trim(),
                ProvinceCode = prov.ProvinceCode,
                DistrictCode = dist.DistrictCode,
                WardName = input.WardName.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLuAt = DateTime.Now,
                LogLuBy = actor
            };
            db.MstWards.Add(row);
            await db.SaveChangesAsync();
            return row;
        }

        if (!isPartialUpdate)
        {
            if (string.IsNullOrWhiteSpace(input.WardName))
                throw new SkycicBizException("ErridnInventory.Mst_Ward_UpdateX_InvalidWardName", "Tên phường/xã không được trống.");
            existing!.NetworkId = input.NetworkId?.Trim();
            existing.ProvinceCode = prov.ProvinceCode;
            existing.DistrictCode = dist.DistrictCode;
            existing.WardName = input.WardName.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
        }
        else
        {
            if (input.NetworkId != null) existing!.NetworkId = input.NetworkId.Trim();
            if (input.ProvinceCode != null) existing!.ProvinceCode = prov.ProvinceCode;
            if (input.DistrictCode != null) existing!.DistrictCode = dist.DistrictCode;
            if (input.WardName != null)
            {
                if (string.IsNullOrWhiteSpace(input.WardName))
                    throw new SkycicBizException("ErridnInventory.Mst_Ward_UpdateX_InvalidWardName", "Tên phường/xã không được trống.");
                existing!.WardName = input.WardName.Trim();
            }
            if (input.FlagActive.HasValue) existing!.FlagActive = input.FlagActive.Value;
        }

        existing!.LogLuAt = DateTime.Now;
        existing.LogLuBy = actor;
        await db.SaveChangesAsync();
        return existing;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 7. InvF_InventoryCusReturn/LoadProduct
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(InvCusReturn? Doc, List<CusReturnProductLoadRow> Rows, List<Product> Catalog)> LoadCusReturnProductsAsync(int? cusReturnId, string? keyword)
    {
        var catalogQuery = db.Products.AsNoTracking().Where(p => p.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            catalogQuery = catalogQuery.Where(p => EF.Functions.Like(p.Code, pat, "\\")
                || (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat, "\\"))
                || EF.Functions.Like(p.Name, pat, "\\"));
        }
        var catalog = await catalogQuery.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        var allProds = await db.Products.AsNoTracking().Where(p => p.FlagActive).ToListAsync();

        InvCusReturn? doc = null;
        if (cusReturnId.HasValue && cusReturnId.Value > 0)
        {
            doc = await db.InvCusReturns.AsNoTracking()
                .Include(d => d.Warehouse)
                .Include(d => d.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(d => d.Id == cusReturnId.Value);
        }
        else
        {
            doc = await db.InvCusReturns.AsNoTracking()
                .Include(d => d.Warehouse)
                .Include(d => d.Lines).ThenInclude(l => l.Product)
                .OrderBy(d => d.Status).ThenByDescending(d => d.Id)
                .FirstOrDefaultAsync();
        }

        var rows = new List<CusReturnProductLoadRow>();
        if (doc != null)
        {
            foreach (var line in doc.Lines)
            {
                var p = line.Product;
                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    var kw = keyword.Trim();
                    var match = p != null && (p.Code.Contains(kw, StringComparison.OrdinalIgnoreCase)
                        || (p.ProductCodeUser?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)
                        || p.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));
                    if (!match) continue;
                }
                var baseCode = p?.ProductCodeBase ?? p?.Code ?? "";
                var baseUnits = allProds.Where(x => string.Equals(x.ProductCodeBase ?? x.Code, baseCode, StringComparison.OrdinalIgnoreCase)).ToList();
                if (p != null && baseUnits.All(x => x.Id != p.Id)) baseUnits.Insert(0, p);

                rows.Add(new CusReturnProductLoadRow
                {
                    LineId = line.Id,
                    ProductId = line.ProductId,
                    ProductCodeRoot = line.ProductCodeRoot ?? p?.ProductCodeRoot ?? p?.Code ?? "",
                    ProductCodeUser = p?.ProductCodeUser ?? p?.Code ?? "",
                    ProductName = p?.Name ?? "",
                    ProductCodeBase = baseCode,
                    UnitCode = line.UnitCode ?? p?.Uom ?? "",
                    Qty = line.Qty,
                    InvCodeInActual = line.ActualLocation,
                    UpCusReturn = line.UpCusReturn,
                    UpCusReturnDesc = line.UpCusReturnDesc,
                    VatRate = line.VatRate,
                    ValCusReturnAfterDesc = line.ValCusReturnAfterDesc,
                    FlagLot = line.FlagLot || (p?.FlagLot ?? false),
                    FlagSerial = line.FlagSerial || (p?.FlagSerial ?? false),
                    FlagCombo = line.FlagCombo || string.Equals(p?.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase),
                    Remark = line.Remark,
                    BaseUnits = baseUnits
                });
            }
        }
        return (doc, rows, catalog);
    }

    public async Task<List<CusReturnProductLoadRow>> SaveCusReturnLoadedProductsAsync(int cusReturnId, List<CusReturnLoadProductInput> lines, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var doc = await db.InvCusReturns.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == cusReturnId)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", "Không tìm thấy phiếu khách hàng trả hàng.");
            if (doc.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus", "Chỉ được nạp/sửa hàng hóa khi phiếu ở trạng thái PENDING.");
            if (lines == null || lines.Count == 0)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues", "Danh sách hàng hóa trả lại không được rỗng.");

            var allProds = await db.Products.AsNoTracking().Where(p => p.FlagActive).ToListAsync();
            var prepared = new List<InvCusReturnLine>();
            foreach (var l in lines)
            {
                var code = l.ProductCode?.Trim() ?? "";
                var prod = allProds.FirstOrDefault(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p.ProductCodeUser, code, StringComparison.OrdinalIgnoreCase));
                if (prod == null)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound",
                        $"Không tìm thấy hàng hóa '{code}'.");
                if (l.Qty <= 0 || l.Qty != Math.Truncate(l.Qty) || l.UpCusReturn < 0 || l.UpCusReturnDesc < 0 || l.UpCusReturnDesc > l.UpCusReturn || l.VatRate < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues",
                        $"Số lượng / đơn giá / VAT của '{prod.Code}' không hợp lệ.");

                var netUp = Math.Max(0m, l.UpCusReturn - l.UpCusReturnDesc);
                var valBefore = l.Qty * netUp;
                var valDesc = l.Qty * l.UpCusReturnDesc;
                var valVat = Math.Round(valBefore * l.VatRate / 100m, 2);
                var valAfter = valBefore + valVat;

                prepared.Add(new InvCusReturnLine
                {
                    CusReturnId = doc.Id,
                    ProductId = prod.Id,
                    ProductCodeRoot = prod.ProductCodeRoot ?? prod.Code,
                    ActualLocation = l.InvCodeInActual?.Trim(),
                    Qty = l.Qty,
                    UnitCode = string.IsNullOrWhiteSpace(l.UnitCode) ? prod.Uom : l.UnitCode.Trim(),
                    UpCusReturn = l.UpCusReturn,
                    UpCusReturnDesc = l.UpCusReturnDesc,
                    VatRateCode = prod.VatRateCode,
                    VatRate = l.VatRate,
                    ValCusReturn = valBefore,
                    ValCusReturnDesc = valDesc,
                    ValVat = valVat,
                    ValCusReturnAfterDesc = valAfter,
                    StatusDtl = "PENDING",
                    Remark = l.Remark?.Trim(),
                    FlagLot = prod.FlagLot,
                    FlagSerial = prod.FlagSerial,
                    FlagCombo = string.Equals(prod.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase),
                    LogLuAt = DateTime.Now,
                    LogLuBy = actor
                });
            }

            // Chỉ xóa dòng cũ sau khi đã validate xong toàn bộ dòng mới
            db.InvCusReturnLines.RemoveRange(doc.Lines);
            doc.Lines.Clear();
            foreach (var nl in prepared) doc.Lines.Add(nl);

            doc.TotalValCusReturn = doc.Lines.Sum(x => x.ValCusReturn);
            doc.TotalValCusReturnDesc = doc.Lines.Sum(x => x.ValCusReturnDesc);
            doc.TotalValVat = doc.Lines.Sum(x => x.ValVat);
            doc.TotalValCusReturnAfterDesc = doc.Lines.Sum(x => x.ValCusReturnAfterDesc);
            doc.UpdatedAt = DateTime.Now;
            doc.UpdatedBy = actor;
            doc.LogLuAt = DateTime.Now;
            doc.LogLuBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var (_, savedRows, _) = await LoadCusReturnProductsAsync(doc.Id, null);
            return savedRows;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 8. InvF_InventoryIn/LoadQRCode (Tách biến cục bộ tránh rò LOT/SHIFT/KCS)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(StockDoc? Doc, List<InvInQr> Rows)> LoadInvInQrCodesAsync(int? docId, string? keyword)
    {
        StockDoc? doc = null;
        if (docId.HasValue && docId.Value > 0)
        {
            doc = await db.Docs.AsNoTracking().Include(d => d.ToWarehouse)
                .FirstOrDefaultAsync(d => d.Id == docId.Value && d.Type == DocType.In);
        }
        else
        {
            doc = await db.Docs.AsNoTracking().Include(d => d.ToWarehouse)
                .Where(d => d.Type == DocType.In)
                .OrderBy(d => d.Status).ThenByDescending(d => d.Id)
                .FirstOrDefaultAsync();
        }
        if (doc == null) return (null, []);

        var q = db.InvInQrs.AsNoTracking().Include(x => x.Product).Where(x => x.DocId == doc.Id);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.QrCode, pat, "\\")
                || (x.BoxNo != null && EF.Functions.Like(x.BoxNo, pat, "\\"))
                || (x.CanNo != null && EF.Functions.Like(x.CanNo, pat, "\\"))
                || (x.ProductLotNo != null && EF.Functions.Like(x.ProductLotNo, pat, "\\"))
                || EF.Functions.Like(x.Product.Code, pat, "\\")
                || EF.Functions.Like(x.Product.Name, pat, "\\"));
        }
        var rows = await q.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        return (doc, rows);
    }

    public async Task<List<InvInQr>> BatchLoadQrCodesAsync(int docId, int? defaultProductId, string? rawText, List<LoadQrCodeRowInput>? rows, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var doc = await db.Docs.FirstOrDefaultAsync(d => d.Id == docId && d.Type == DocType.In)
                ?? throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo", "Không tìm thấy phiếu nhập kho.");
            if (doc.Status != DocStatus.Draft)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus", "Chỉ được nạp mã QR khi phiếu nhập ở trạng thái PENDING.");

            var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).ToListAsync();
            var defaultProd = defaultProductId.HasValue ? products.FirstOrDefault(p => p.Id == defaultProductId.Value) : null;

            var parsedRows = new List<(Product Prod, string QrCode, string? NetworkId, string? BoxNo, string? CanNo, string? LotNo, string? ShiftInCode, string? UserKcs)>();

            if (!string.IsNullOrWhiteSpace(rawText))
            {
                var lines = rawText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var rawLine in lines)
                {
                    // Biến cục bộ reset hoàn toàn trên từng dòng — tuyệt đối không rò LOT/SHIFT/KCS sang dòng sau
                    string? prdKey = null;
                    string? qr = null;
                    string? boxNo = null;
                    string? canNo = null;
                    string? lotNo = null;
                    string? shiftInCode = null;
                    string? userKcs = null;
                    string? networkId = null;

                    if (rawLine.Contains('='))
                    {
                        var parts = rawLine.Split([';', '|', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                        foreach (var part in parts)
                        {
                            var kv = part.Split('=', 2);
                            if (kv.Length != 2) continue;
                            var k = kv[0].Trim().ToUpperInvariant();
                            var v = kv[1].Trim();
                            if (k is "PRODUCTCODEUSER" or "PRODUCTCODE" or "PRD" or "MAHANG") prdKey = v;
                            else if (k is "QRCODE" or "QR") qr = v;
                            else if (k is "BOXNO" or "BOX") boxNo = v;
                            else if (k is "CANNO" or "CAN") canNo = v;
                            else if (k is "PRODUCTLOTNO" or "LOT") lotNo = v;
                            else if (k is "SHIFTINCODE" or "SHIFT") shiftInCode = v;
                            else if (k is "USERKCS" or "KCS") userKcs = v;
                            else if (k is "NETWORKID" or "NET") networkId = v;
                        }
                    }
                    else if (rawLine.Contains('\t') || rawLine.Contains(';'))
                    {
                        // Định dạng cột: ProductCodeUser ; QRCode ; BoxNo ; CanNo ; ProductLotNo ; ShiftInCode ; UserKCS
                        var sep = rawLine.Contains('\t') ? '\t' : ';';
                        var cols = rawLine.Split(sep);
                        if (cols.Length >= 2)
                        {
                            prdKey = cols[0].Trim();
                            qr = cols[1].Trim();
                            if (cols.Length > 2 && !string.IsNullOrWhiteSpace(cols[2])) boxNo = cols[2].Trim();
                            if (cols.Length > 3 && !string.IsNullOrWhiteSpace(cols[3])) canNo = cols[3].Trim();
                            if (cols.Length > 4 && !string.IsNullOrWhiteSpace(cols[4])) lotNo = cols[4].Trim();
                            if (cols.Length > 5 && !string.IsNullOrWhiteSpace(cols[5])) shiftInCode = cols[5].Trim();
                            if (cols.Length > 6 && !string.IsNullOrWhiteSpace(cols[6])) userKcs = cols[6].Trim();
                        }
                    }
                    else
                    {
                        qr = rawLine;
                    }

                    var prod = !string.IsNullOrWhiteSpace(prdKey)
                        ? products.FirstOrDefault(p => string.Equals(p.ProductCodeUser, prdKey, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(p.Code, prdKey, StringComparison.OrdinalIgnoreCase))
                        : defaultProd;
                    if (prod == null)
                        throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound",
                            $"Mã hàng hóa '{prdKey ?? ""}' không có trong danh mục.");
                    if (string.IsNullOrWhiteSpace(qr))
                        throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", "Mã xác thực (QRCode) không được trống.");

                    parsedRows.Add((prod, qr.Trim(), networkId, boxNo, canNo, lotNo, shiftInCode, userKcs));
                }
            }

            if (rows != null && rows.Count > 0)
            {
                foreach (var r in rows)
                {
                    var prdKey = (r.ProductCodeUser ?? r.ProductCode)?.Trim();
                    var prod = !string.IsNullOrWhiteSpace(prdKey)
                        ? products.FirstOrDefault(p => string.Equals(p.ProductCodeUser, prdKey, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(p.Code, prdKey, StringComparison.OrdinalIgnoreCase))
                        : defaultProd;
                    if (prod == null)
                        throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound",
                            $"Mã hàng hóa '{prdKey ?? ""}' không có trong danh mục.");
                    var qr = r.QrCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(qr))
                        throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", "Mã xác thực (QRCode) không được trống.");

                    var boxNo = string.IsNullOrWhiteSpace(r.BoxNo) ? null : r.BoxNo.Trim();
                    var canNo = string.IsNullOrWhiteSpace(r.CanNo) ? null : r.CanNo.Trim();
                    var lotNo = string.IsNullOrWhiteSpace(r.ProductLotNo) ? null : r.ProductLotNo.Trim();
                    var shiftInCode = string.IsNullOrWhiteSpace(r.ShiftInCode) ? null : r.ShiftInCode.Trim();
                    var userKcs = string.IsNullOrWhiteSpace(r.UserKcs) ? null : r.UserKcs.Trim();
                    var networkId = string.IsNullOrWhiteSpace(r.NetworkId) ? null : r.NetworkId.Trim();
                    parsedRows.Add((prod, qr, networkId, boxNo, canNo, lotNo, shiftInCode, userKcs));
                }
            }

            if (parsedRows.Count == 0)
                throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", "Chưa có dòng mã QR nào để nạp.");

            var seenInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var existQrs = (await db.InvInQrs.AsNoTracking().Where(x => x.DocId == docId).Select(x => x.QrCode).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var added = new List<InvInQr>();
            foreach (var item in parsedRows)
            {
                if (!seenInBatch.Add(item.QrCode))
                    throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", $"Mã xác thực '{item.QrCode}' bị lặp trong danh sách nạp.");
                if (existQrs.Contains(item.QrCode))
                    throw new SkycicBizException("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", $"Mã xác thực '{item.QrCode}' đã tồn tại trên phiếu '{doc.Code}'.");

                var entity = new InvInQr
                {
                    DocId = doc.Id,
                    ProductId = item.Prod.Id,
                    QrCode = item.QrCode,
                    NetworkId = item.NetworkId ?? "NET-MINIWMS-01",
                    BoxNo = item.BoxNo,
                    CanNo = item.CanNo,
                    ProductLotNo = item.LotNo,
                    ShiftInCode = item.ShiftInCode,
                    UserKcs = item.UserKcs,
                    LogLuAt = DateTime.Now,
                    LogLuBy = actor
                };
                db.InvInQrs.Add(entity);
                added.Add(entity);
            }

            doc.FlagQr = true;
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var ids = added.Select(x => x.Id).ToList();
            return await db.InvInQrs.AsNoTracking().Include(x => x.Product).Where(x => ids.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 9. Sys_Group/GetSysObject (ObjectType != "FUNC", chống wipe scoped, recompute MENU+BUTTON+FUNC)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(SysGroup? Group, List<SysObject> VisibleObjects, HashSet<string> AssignedCodes, List<SysGroup> AllGroups)> GetSysGroupObjectsAsync(string groupCode, string? keyword = null)
    {
        var allGroups = await db.SysGroups.AsNoTracking().Where(g => g.FlagActive).OrderBy(g => g.GroupCode).ToListAsync();
        var targetCode = string.IsNullOrWhiteSpace(groupCode) ? (allGroups.FirstOrDefault()?.GroupCode ?? "") : groupCode.Trim();
        var group = allGroups.FirstOrDefault(g => string.Equals(g.GroupCode, targetCode, StringComparison.OrdinalIgnoreCase));

        // 1:1 Sys_GroupController.GetSysObject: lọc ObjectType != "FUNC" và FlagActive = 1
        var objQuery = db.SysObjects.AsNoTracking().Where(o => o.FlagActive && o.ObjectType != "FUNC");
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            objQuery = objQuery.Where(o => EF.Functions.Like(o.ObjectCode, pat, "\\") || EF.Functions.Like(o.ObjectName, pat, "\\"));
        }
        var visibleObjects = await objQuery.AsNoTracking().OrderBy(o => o.ObjectType).ThenBy(o => o.ObjectCode).ToListAsync();

        var assigned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (group != null)
        {
            var gcUpper = group.GroupCode.ToUpperInvariant();
            var codes = await db.SysAccesses.AsNoTracking()
                .Where(a => a.GroupCode.ToUpper() == gcUpper)
                .Select(a => a.ObjectCode)
                .ToListAsync();
            foreach (var c in codes) assigned.Add(c);
        }

        return (group, visibleObjects, assigned, allGroups);
    }

    public async Task<(int TotalAssigned, int RecomputedFuncCount)> SaveSysGroupObjectsAsync(
        string groupCode, List<string> selectedCodes, List<string>? visibleCodes, bool scoped, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var gc = (groupCode?.Trim() ?? "").ToUpperInvariant();
            var group = await db.SysGroups.AsNoTracking().FirstOrDefaultAsync(g => g.GroupCode.ToUpper() == gc)
                ?? throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", $"Không tìm thấy nhóm người dùng '{groupCode}'.");
            if (!group.FlagActive)
                throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_FlagActiveNotMatched", $"Nhóm '{group.GroupCode}' đã ngừng hoạt động.");

            var allObjects = await db.SysObjects.AsNoTracking().Where(o => o.FlagActive).ToListAsync();
            var objByCode = allObjects.ToDictionary(o => o.ObjectCode, StringComparer.OrdinalIgnoreCase);
            var uiObjects = allObjects.Where(o => !string.Equals(o.ObjectType, "FUNC", StringComparison.OrdinalIgnoreCase)).ToList();
            var uiCodeSet = uiObjects.Select(o => o.ObjectCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var selectedSet = (selectedCodes ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Where(c => uiCodeSet.Contains(c))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var grpUpper = group.GroupCode.ToUpperInvariant();
            var existingAccess = await db.SysAccesses.Where(a => a.GroupCode.ToUpper() == grpUpper).ToListAsync();

            var effectiveUiCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (scoped)
            {
                var visibleSet = (visibleCodes ?? [])
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => c.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var acc in existingAccess)
                {
                    if (uiCodeSet.Contains(acc.ObjectCode) && !visibleSet.Contains(acc.ObjectCode))
                        effectiveUiCodes.Add(acc.ObjectCode);
                }
                foreach (var c in selectedSet)
                {
                    if (visibleSet.Contains(c)) effectiveUiCodes.Add(c);
                }
            }
            else
            {
                foreach (var c in selectedSet) effectiveUiCodes.Add(c);
            }

            var finalCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int funcCount = 0;

            foreach (var uiCode in effectiveUiCodes)
            {
                if (!objByCode.TryGetValue(uiCode, out var obj)) continue;
                finalCodes.Add(obj.ObjectCode);

                if (string.Equals(obj.ObjectType, "MENU", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(obj.FunctionCodesCsv))
                    {
                        foreach (var f in obj.FunctionCodesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        {
                            if (finalCodes.Add(f)) funcCount++;
                        }
                    }
                    foreach (var funcObj in allObjects.Where(o => string.Equals(o.ObjectType, "FUNC", StringComparison.OrdinalIgnoreCase)
                        && string.Equals(o.ParentMenuCode, obj.ObjectCode, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (finalCodes.Add(funcObj.ObjectCode)) funcCount++;
                    }
                }
            }

            db.SysAccesses.RemoveRange(existingAccess);
            foreach (var code in finalCodes.OrderBy(c => c, StringComparer.OrdinalIgnoreCase))
            {
                db.SysAccesses.Add(new SysAccess
                {
                    GroupCode = group.GroupCode,
                    ObjectCode = code,
                    LogLuAt = DateTime.Now,
                    LogLuBy = actor
                });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (finalCodes.Count, funcCount);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 10. Sys_Group/GetSysUser (Chống wipe user ẩn khi scoped=true + visibleCodes)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(SysGroup? Group, List<SysUser> VisibleUsers, HashSet<string> AssignedUserCodes, List<SysGroup> AllGroups)> GetSysGroupUsersAsync(string groupCode, string? keyword = null)
    {
        var allGroups = await db.SysGroups.AsNoTracking().Where(g => g.FlagActive).OrderBy(g => g.GroupCode).ToListAsync();
        var targetCode = string.IsNullOrWhiteSpace(groupCode) ? (allGroups.FirstOrDefault()?.GroupCode ?? "") : groupCode.Trim();
        var group = allGroups.FirstOrDefault(g => string.Equals(g.GroupCode, targetCode, StringComparison.OrdinalIgnoreCase));

        var userQuery = db.SysUsers.AsNoTracking().Where(u => u.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            userQuery = userQuery.Where(u => EF.Functions.Like(u.UserCode, pat, "\\") || EF.Functions.Like(u.UserName, pat, "\\"));
        }
        var visibleUsers = await userQuery.AsNoTracking().OrderBy(u => u.UserCode).ToListAsync();

        var assigned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (group != null)
        {
            var gcUpper = group.GroupCode.ToUpperInvariant();
            var codes = await db.SysUserInGroups.AsNoTracking()
                .Where(x => x.GroupCode.ToUpper() == gcUpper)
                .Select(x => x.UserCode)
                .ToListAsync();
            foreach (var c in codes) assigned.Add(c);
        }

        return (group, visibleUsers, assigned, allGroups);
    }

    public async Task<int> SaveSysGroupUsersAsync(string groupCode, List<string> selectedUserCodes, List<string>? visibleCodes, bool scoped, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var gc = (groupCode?.Trim() ?? "").ToUpperInvariant();
            var group = await db.SysGroups.AsNoTracking().FirstOrDefaultAsync(g => g.GroupCode.ToUpper() == gc)
                ?? throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", $"Không tìm thấy nhóm người dùng '{groupCode}'.");
            if (!group.FlagActive)
                throw new SkycicBizException("ErridnInventory.Sys_Group_CheckDB_FlagActiveNotMatched", $"Nhóm '{group.GroupCode}' đã ngừng hoạt động.");

            var activeUsers = await db.SysUsers.AsNoTracking().Where(u => u.FlagActive).ToListAsync();
            var userByCode = activeUsers.ToDictionary(u => u.UserCode, StringComparer.OrdinalIgnoreCase);

            var selectedSet = (selectedUserCodes ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Where(c => userByCode.ContainsKey(c))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var grpUpper = group.GroupCode.ToUpperInvariant();
            var existing = await db.SysUserInGroups.Where(x => x.GroupCode.ToUpper() == grpUpper).ToListAsync();
            var finalUserCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (scoped)
            {
                var visibleSet = (visibleCodes ?? [])
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => c.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var row in existing)
                {
                    if (!visibleSet.Contains(row.UserCode))
                        finalUserCodes.Add(row.UserCode);
                }
                foreach (var c in selectedSet)
                {
                    if (visibleSet.Contains(c)) finalUserCodes.Add(c);
                }
            }
            else
            {
                foreach (var c in selectedSet) finalUserCodes.Add(c);
            }

            db.SysUserInGroups.RemoveRange(existing);
            foreach (var uc in finalUserCodes.OrderBy(c => c, StringComparer.OrdinalIgnoreCase))
            {
                var canonicalCode = userByCode.TryGetValue(uc, out var su) ? su.UserCode : uc;
                db.SysUserInGroups.Add(new SysUserInGroup
                {
                    GroupCode = group.GroupCode,
                    UserCode = canonicalCode,
                    Mst = group.Mst ?? su?.Mst,
                    LogLuAt = DateTime.Now,
                    LogLuBy = actor
                });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return finalUserCodes.Count;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 11. Mst_UserMapInventory/GetUserMapInventory
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(Warehouse? Warehouse, List<SysUser> VisibleUsers, List<MstUserMapInventory> Mappings, List<Warehouse> AllWarehouses)> GetUserMapInventoryAsync(string invCode, string? keyword = null)
    {
        var allWhs = await db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync();
        var targetInv = string.IsNullOrWhiteSpace(invCode) ? (allWhs.FirstOrDefault()?.Code ?? "") : invCode.Trim();
        var wh = allWhs.FirstOrDefault(w => string.Equals(w.Code, targetInv, StringComparison.OrdinalIgnoreCase));

        var userQuery = db.SysUsers.AsNoTracking().Where(u => u.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            userQuery = userQuery.Where(u => EF.Functions.Like(u.UserCode, pat, "\\") || EF.Functions.Like(u.UserName, pat, "\\"));
        }
        var visibleUsers = await userQuery.AsNoTracking().OrderBy(u => u.UserCode).ToListAsync();

        var mappings = new List<MstUserMapInventory>();
        if (wh != null)
        {
            var icUpper = wh.Code.ToUpperInvariant();
            mappings = await db.MstUserMapInventories.AsNoTracking().Where(m => m.InvCode.ToUpper() == icUpper).OrderBy(m => m.UserCode).ToListAsync();
        }

        return (wh, visibleUsers, mappings, allWhs);
    }

    public async Task<int> SaveUserMapInventoryAsync(string invCode, List<UserMapInvSaveRow> selectedUsers, List<string>? visibleCodes, bool scoped, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var ic = (invCode?.Trim() ?? "").ToUpperInvariant();
            var wh = await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Code.ToUpper() == ic)
                ?? throw new SkycicBizException("ErridnInventory.Mst_UserMapInventory_SaveX", $"Không tìm thấy mã kho '{invCode}'.");

            var activeUsers = await db.SysUsers.AsNoTracking().Where(u => u.FlagActive).ToListAsync();
            var userByCode = activeUsers.ToDictionary(u => u.UserCode, StringComparer.OrdinalIgnoreCase);

            var selectedMap = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in selectedUsers ?? [])
            {
                var uc = r.UserCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(uc)) continue;
                if (!userByCode.TryGetValue(uc, out var su))
                    throw new SkycicBizException("ErridnInventory.Mst_UserMapInventoryX_Mst_UserMapInventoryTblInvalid",
                        $"Người dùng '{uc}' không tồn tại hoặc ngừng hoạt động.");
                selectedMap[su.UserCode] = string.IsNullOrWhiteSpace(r.Remark) ? null : r.Remark.Trim();
            }

            var whCodeUpper = wh.Code.ToUpperInvariant();
            var existing = await db.MstUserMapInventories.Where(m => m.InvCode.ToUpper() == whCodeUpper).ToListAsync();
            var existingRemarkMap = existing.ToDictionary(e => e.UserCode, e => e.Remark, StringComparer.OrdinalIgnoreCase);
            var finalRows = new Dictionary<string, (string? OrgIdRef, string? Remark)>(StringComparer.OrdinalIgnoreCase);

            if (scoped)
            {
                var visibleSet = (visibleCodes ?? [])
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => c.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var row in existing)
                {
                    if (!visibleSet.Contains(row.UserCode))
                        finalRows[row.UserCode] = (row.OrgIdRef, row.Remark);
                }
                foreach (var kv in selectedMap)
                {
                    if (visibleSet.Contains(kv.Key))
                    {
                        var remark = kv.Value ?? (existingRemarkMap.TryGetValue(kv.Key, out var oldR) ? oldR : null);
                        finalRows[kv.Key] = (userByCode[kv.Key].OrgIdRef, remark);
                    }
                }
            }
            else
            {
                foreach (var kv in selectedMap)
                {
                    var remark = kv.Value ?? (existingRemarkMap.TryGetValue(kv.Key, out var oldR) ? oldR : null);
                    finalRows[kv.Key] = (userByCode[kv.Key].OrgIdRef, remark);
                }
            }

            db.MstUserMapInventories.RemoveRange(existing);
            foreach (var kv in finalRows.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                db.MstUserMapInventories.Add(new MstUserMapInventory
                {
                    OrgIdRef = kv.Value.OrgIdRef,
                    UserCode = kv.Key,
                    InvCode = wh.Code,
                    Remark = kv.Value.Remark,
                    LogLuAt = DateTime.Now,
                    LogLuBy = actor
                });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return finalRows.Count;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
