using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// DTO & FILTER MODELS — WAVE 9 (12 MÀN 1:1 VinaWMS)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class LoginInput
{
    public string UserCodeLogin { get; set; } = "";
    public string PasswordLogin { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? RedirectUrl { get; set; }
}

public sealed class LoginResult
{
    public bool Ok { get; set; }
    public string UserCode { get; set; } = "";
    public string UserName { get; set; } = "";
    public string? NetworkId { get; set; }
    public string? OrgIdRef { get; set; }
    public string? Mst { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string RedirectUrl { get; set; } = "/";
}

public sealed class ResetPasswordInput
{
    public string UserCode { get; set; } = "";
    public string? Email { get; set; }
    public string? VerificationCode { get; set; }
    public string NewPassword { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}

public sealed class CusReturnSerialRowInput
{
    public int? ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductCodeRoot { get; set; }
    public string SerialNo { get; set; } = "";
    public string? InvCodeInActual { get; set; }
    public string? ProductLotNo { get; set; }
    public string? NetworkId { get; set; }
}

public sealed class AuditProductQuickRowInput
{
    public int? LineId { get; set; }
    public int ProductId { get; set; }
    public string? InvCodeActual { get; set; }
    public decimal QtyActual { get; set; }
    public decimal? UpAudit { get; set; }
    public decimal? VatRate { get; set; }
    public bool FlagAudit { get; set; }
    public string? Remark { get; set; }
}

public sealed class CustomerMainInfoInput
{
    public string CustomerCode { get; set; } = "";
    public string? CustomerCodeSys { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerNameEn { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? CustomerSourceNameActual { get; set; }
    public string? CustomerGender { get; set; }
    public string? CustomerDateOfBirth { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardCode { get; set; }
    public string? AreaCode { get; set; }
    public string? GovIdType { get; set; }
    public string? GovIdCardNo { get; set; }
    public string? GovIdCardDate { get; set; }
    public string? GovIdCardPlace { get; set; }
    public string? TaxCode { get; set; }
    public string? Mst { get; set; }
    public string? CustomerAvatarName { get; set; }
    public string? CustomerAvatarPath { get; set; }
    public string? NetworkNntFullName { get; set; }
    public bool? FlagDealer { get; set; }
    public bool? FlagSupplier { get; set; }
    public bool? FlagShipper { get; set; }
    public bool? FlagEndUser { get; set; }
    public bool? FlagBank { get; set; }
    public bool? FlagInsurrance { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
}

public sealed class PrdBomRowInput
{
    public string ProductCode { get; set; } = "";
    public decimal Qty { get; set; }
    public bool FlagActive { get; set; } = true;
}

public sealed class PrdBomIngredientRow
{
    public int Id { get; set; }
    public string ProductCodeParent { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal Qty { get; set; }
    public decimal UpBuy { get; set; }
    public decimal UpBuyAmount { get; set; }
    public decimal UpSell { get; set; }
    public decimal UpSellAmount { get; set; }
    public bool FlagActive { get; set; }
    public string? NetworkId { get; set; }
    public string? OrgIdParent { get; set; }
}

public sealed class SecretSummaryResult
{
    public PagedResult<InvInventorySecret> Paged { get; set; } = new([], 0, 1, 10);
    public int TotalAll { get; set; }
    public int TotalUsed { get; set; }
    public int TotalAvailable { get; set; }
    public int TotalMapped { get; set; }
}

public sealed class RptInvBalanceSerialRow
{
    public int Id { get; set; }
    public string InvCode { get; set; } = "";
    public string WarehouseName { get; set; } = "";
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public string SerialNo { get; set; } = "";
    public string? ProductLotNo { get; set; }
    public string Status { get; set; } = "AVAILABLE";
    public string? RefNoType { get; set; }
    public string? RefNoPk { get; set; }
    public string? BlockStatus { get; set; }
    public bool FlagNg { get; set; }
    public decimal QtyTotalOk { get; set; }
}

public sealed class RptInvBalanceMonthRow
{
    public string InvCode { get; set; } = "";
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public string PartType { get; set; } = "PRODUCT";
    public string PartTypeName { get; set; } = "Hàng hóa";
    public decimal TotalQtyInvBegin { get; set; }
    public decimal TotalQtyIn { get; set; }
    public decimal TotalQtyOut { get; set; }
    public decimal TotalQtyInvEnd { get; set; }
}

public sealed class RptInvFInventoryInFGSumRow
{
    public string InvCode { get; set; } = "";
    public string? DlCode { get; set; }
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public decimal TotalQtyIn { get; set; }
}

public interface IWave9Service
{
    // 1. Account/Login.cshtml
    Task<LoginResult> LoginAsync(LoginInput input, string? clientIp);

    // 2. Account/Reset.cshtml
    Task<SysUser> ResetPasswordAsync(ResetPasswordInput input, string actor);

    // 3. InvF_InventoryCusReturn/LoadSerial.cshtml
    Task<(InvCusReturn? Doc, List<InvCusReturnSerial> Serials, List<InvBalanceSerial> Candidates)> LoadCusReturnSerialsAsync(int? cusReturnId, int? productId, string? keyword);
    Task<List<InvCusReturnSerial>> BatchLoadCusReturnSerialsAsync(int cusReturnId, List<CusReturnSerialRowInput> rows, string actor);

    // 4. InvFInvAudit/LoNoKK.cshtml
    Task<(InvAudit? Audit, List<InvBalanceLot> UnauditedLots, List<InvAuditLot> ExistingLots)> ListBalanceLotsNoKkAsync(int? auditId, int? productId, string? keyword);
    Task<List<InvAuditLot>> AddBalanceLotsToAuditAsync(int auditId, int[] balanceLotIds, string actor);

    // 5. InvFInvAudit/LstProduct.cshtml
    Task<(InvAudit? Audit, List<InvAuditLine> Lines)> ListAuditProductsAsync(int? auditId, string? keyword);
    Task<int> QuickSaveAuditProductsAsync(int auditId, List<AuditProductQuickRowInput> rows, List<int>? visibleLineIds, bool scoped, string actor);

    // 6. InvFInvAudit/LstProductDaKiem.cshtml
    Task<(InvAudit? Audit, List<InvAuditLine> CheckedLines)> ListAuditProductsCheckedAsync(int? auditId, string? keyword);
    Task<InvAuditLine> UpdateAuditLineCheckedAsync(int auditId, int lineId, bool flagAudit, decimal qtyActual, decimal? upAudit, decimal? vatRate, string actor);

    // 7. Mst_Customer/MainInformation.cshtml
    Task<(Customer? Customer, List<MstCustomerType> CustomerTypes, List<MstGovIdType> GovIdTypes, List<MstProvince> Provinces, List<MstDistrict> Districts, List<MstWard> Wards, List<string> CustomerAreas)> GetCustomerMainInfoAsync(string? customerCode);
    Task<Customer> SaveCustomerMainInfoAsync(CustomerMainInfoInput input, bool isNew, bool isPartialUpdate, string actor);

    // 8. Mst_Product/ProductIngredient.cshtml
    Task<(Product? Parent, List<PrdBomIngredientRow> Ingredients, List<Product> Catalog)> GetProductIngredientsAsync(string? productCodeParent, string? keyword);
    Task<List<PrdBomIngredientRow>> SaveProductIngredientsAsync(string productCodeParent, List<PrdBomRowInput> rows, List<string>? visibleCodes, bool scoped, string actor);

    // 9. Inv_InventorySecret/RecordCount.cshtml
    Task<SecretSummaryResult> SearchInventorySecretsPagedAsync(bool? flagUsed, bool? flagMap, string? genTimesNo, string? keyword, int page = 1, int pageSize = 10);
    Task<List<InvInventorySecret>> GenerateSecretsAsync(int qty, string? genTimesNo, string? mst, string? remark, string actor);
    Task<int> MarkSecretsUsedAsync(List<string> serialNos, bool flagUsed, string actor);

    // 10. Reports/RptInv_BalanceSerial.cshtml
    Task<PagedResult<RptInvBalanceSerialRow>> GetBalanceSerialReportPagedAsync(string? partCode, string? invCode, string? status, bool? flagNg, string? keyword, int page = 1, int pageSize = 20);

    // 11. Reports/RptInv_InventoryBalanceMonth.cshtml
    Task<PagedResult<RptInvBalanceMonthRow>> GetInventoryBalanceMonthPagedAsync(string? fromMonth, string? toMonth, string? invCode, string? partCode, string? keyword, int page = 1, int pageSize = 20);

    // 12. Reports/RptInvF_InventoryInFGSum.cshtml
    Task<PagedResult<RptInvFInventoryInFGSumRow>> GetInventoryInFgSumPagedAsync(DateTime? fromDate, DateTime? toDate, string? partCode, string? invCode, string? keyword, int page = 1, int pageSize = 20);
}

public class Wave9Service(AppDbContext db, IWmsService wms) : IWave9Service
{
    private static string LikePat(string raw)
        => "%" + raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    // ═══════════════════════════════════════════════════════════════════════
    // 1. Account/Login.cshtml — Sys_User
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<LoginResult> LoginAsync(LoginInput input, string? clientIp)
    {
        var userCode = input.UserCodeLogin?.Trim() ?? "";
        var pwd = input.PasswordLogin?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(userCode) || string.IsNullOrWhiteSpace(pwd))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Login_Checking", "Tên truy cập và mật khẩu không được để trống.");

        var ucUpper = userCode.ToUpperInvariant();
        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode.ToUpper() == ucUpper || (u.EMail != null && u.EMail.ToUpper() == ucUpper));
        if (user == null)
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_CheckDB_UserCodeNotFound", $"Không tìm thấy tài khoản '{userCode}'.");

        if (!user.FlagActive)
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_CheckDB_FlagActiveNotMatched", $"Tài khoản '{user.UserCode}' đã bị ngừng hoạt động.");

        var hash = Seeder.HashPassword(pwd);
        if (TenantContext.IsBlockedSampleKey(pwd) || !string.Equals(user.UserPasswordHash, hash, StringComparison.OrdinalIgnoreCase))
        {
            user.FailedLoginCount += 1;
            user.LogLuAt = DateTime.Now;
            await db.SaveChangesAsync();
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Login_InvalidPassword", "Mật khẩu đăng nhập không chính xác.");
        }

        user.FailedLoginCount = 0;
        user.LastLoginAt = DateTime.Now;
        user.LastLoginIp = clientIp;
        user.LogLuAt = DateTime.Now;
        user.LogLuBy = user.UserCode;
        await db.SaveChangesAsync();

        var redirect = string.IsNullOrWhiteSpace(input.RedirectUrl) || !input.RedirectUrl.StartsWith("/") ? "/" : input.RedirectUrl;
        return new LoginResult
        {
            Ok = true,
            UserCode = user.UserCode,
            UserName = user.UserName,
            NetworkId = user.NetworkID,
            OrgIdRef = user.OrgIdRef,
            Mst = user.Mst,
            LastLoginAt = user.LastLoginAt,
            RedirectUrl = redirect
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 2. Account/Reset.cshtml — Sys_User
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<SysUser> ResetPasswordAsync(ResetPasswordInput input, string actor)
    {
        var key = !string.IsNullOrWhiteSpace(input.UserCode) ? input.UserCode.Trim() : (input.Email?.Trim() ?? "");
        if (string.IsNullOrWhiteSpace(key))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Update_InvalidUserCode", "Mã tài khoản hoặc Email không được để trống.");

        if (string.IsNullOrWhiteSpace(input.NewPassword) || input.NewPassword.Length < 6)
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Update_InvalidUserPassword", "Mật khẩu mới phải từ 6 ký tự trở lên.");

        if (!string.Equals(input.NewPassword, input.ConfirmPassword, StringComparison.Ordinal))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Update_InvalidUserPassword", "Xác nhận mật khẩu mới không khớp.");

        var keyUpper = key.ToUpperInvariant();
        var user = await db.SysUsers.FirstOrDefaultAsync(u =>
            u.UserCode.ToUpper() == keyUpper || (u.EMail != null && u.EMail.ToUpper() == keyUpper));
        if (user == null)
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_CheckDB_UserCodeNotFound", $"Không tìm thấy tài khoản '{key}'.");

        if (!user.FlagActive)
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_CheckDB_FlagActiveNotMatched", $"Tài khoản '{user.UserCode}' đang bị khóa.");

        if (!string.IsNullOrWhiteSpace(user.VerificationCode)
            && (string.IsNullOrWhiteSpace(input.VerificationCode)
                || !string.Equals(user.VerificationCode, input.VerificationCode.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Update_InvalidUserPassword", "Mã xác nhận đặt lại mật khẩu không đúng hoặc chưa nhập.");

        user.UserPasswordHash = Seeder.HashPassword(input.NewPassword);
        user.FailedLoginCount = 0;
        user.LogLuAt = DateTime.Now;
        user.LogLuBy = actor;
        await db.SaveChangesAsync();
        return user;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 3. InvF_InventoryCusReturn/LoadSerial.cshtml — InvF_InventoryCusReturnInstSerial
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(InvCusReturn? Doc, List<InvCusReturnSerial> Serials, List<InvBalanceSerial> Candidates)> LoadCusReturnSerialsAsync(int? cusReturnId, int? productId, string? keyword)
    {
        InvCusReturn? doc = null;
        if (cusReturnId.HasValue && cusReturnId.Value > 0)
            doc = await db.InvCusReturns.Include(c => c.Warehouse).Include(c => c.Lines).ThenInclude(l => l.Product)
                .FirstOrDefaultAsync(c => c.Id == cusReturnId.Value);
        else
            doc = await db.InvCusReturns.Include(c => c.Warehouse).Include(c => c.Lines).ThenInclude(l => l.Product)
                .OrderByDescending(c => c.Id).FirstOrDefaultAsync();

        if (doc == null)
            return (null, [], []);

        var sq = db.InvCusReturnSerials.Include(s => s.Product).Where(s => s.CusReturnId == doc.Id);
        if (productId.HasValue && productId.Value > 0)
            sq = sq.Where(s => s.ProductId == productId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            sq = sq.Where(s => EF.Functions.Like(s.SerialNo, pat, "\\")
                || (s.Product != null && (EF.Functions.Like(s.Product.Code, pat, "\\") || EF.Functions.Like(s.Product.Name, pat, "\\"))));
        }
        var serials = await sq.AsNoTracking().OrderBy(s => s.Id).ToListAsync();

        var existingSet = serials.Select(s => s.SerialNo).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cq = db.InvBalanceSerials.AsNoTracking().Include(b => b.Product).Where(b => b.WarehouseId == doc.WarehouseId);
        if (productId.HasValue && productId.Value > 0)
            cq = cq.Where(b => b.ProductId == productId.Value);
        var allCandidates = await cq.OrderBy(b => b.SerialNo).Take(200).ToListAsync();
        var candidates = allCandidates.Where(c => !existingSet.Contains(c.SerialNo)).ToList();

        return (doc, serials, candidates);
    }

    public async Task<List<InvCusReturnSerial>> BatchLoadCusReturnSerialsAsync(int cusReturnId, List<CusReturnSerialRowInput> rows, string actor)
    {
        if (rows == null || rows.Count == 0)
            throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InventoryInInstSerialNotFound", "Danh sách Serial nạp vào phiếu KH trả hàng không được trống.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var doc = await db.InvCusReturns.Include(c => c.Warehouse).FirstOrDefaultAsync(c => c.Id == cusReturnId);
            if (doc == null)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", $"Không tìm thấy phiếu khách hàng trả hàng #{cusReturnId}.");
            if (doc.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_CheckDB_StatusNotMatched", $"Phiếu '{doc.Code}' đang ở trạng thái {doc.Status}, không thể nạp Serial.");

            var products = await db.Products.AsNoTracking().ToListAsync();
            var existingSerials = await db.InvCusReturnSerials
                .Where(s => s.CusReturnId == cusReturnId)
                .Select(s => s.SerialNo)
                .ToListAsync();
            var dupCheck = existingSerials.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var added = new List<InvCusReturnSerial>();
            var now = DateTime.Now;
            foreach (var r in rows)
            {
                var sn = r.SerialNo?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(sn))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InventoryInInstSerialNotFound", "Số Serial không được để trống.");

                Product? prod = null;
                if (r.ProductId.HasValue && r.ProductId.Value > 0)
                    prod = products.FirstOrDefault(p => p.Id == r.ProductId.Value);
                if (prod == null && !string.IsNullOrWhiteSpace(r.ProductCode))
                {
                    var pc = r.ProductCode.Trim();
                    prod = products.FirstOrDefault(p =>
                        string.Equals(p.Code, pc, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(p.ProductCodeUser, pc, StringComparison.OrdinalIgnoreCase));
                }
                if (prod == null)
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound", $"Không tìm thấy hàng hóa '{r.ProductCode ?? r.ProductId?.ToString()}' trong danh mục.");

                if (!dupCheck.Add(sn))
                    throw new SkycicBizException("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnInstSerialTbl_SerialNoExistDtl", $"Số Serial '{sn}' đã tồn tại trên phiếu '{doc.Code}'.");

                var ent = new InvCusReturnSerial
                {
                    CusReturnId = cusReturnId,
                    ProductId = prod.Id,
                    ProductCodeRoot = string.IsNullOrWhiteSpace(r.ProductCodeRoot) ? (prod.ProductCodeRoot ?? prod.Code) : r.ProductCodeRoot.Trim(),
                    InvCodeInActual = string.IsNullOrWhiteSpace(r.InvCodeInActual) ? (doc.Warehouse?.Code ?? "KHO-HN") : r.InvCodeInActual.Trim(),
                    SerialNo = sn,
                    NetworkId = r.NetworkId?.Trim() ?? "NET-MINIWMS-01",
                    ProductLotNo = r.ProductLotNo?.Trim(),
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                };
                db.InvCusReturnSerials.Add(ent);
                added.Add(ent);
            }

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
    // 4. InvFInvAudit/LoNoKK.cshtml — Inv_InventoryBalanceLot chưa kiểm kê
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(InvAudit? Audit, List<InvBalanceLot> UnauditedLots, List<InvAuditLot> ExistingLots)> ListBalanceLotsNoKkAsync(int? auditId, int? productId, string? keyword)
    {
        InvAudit? audit = null;
        if (auditId.HasValue && auditId.Value > 0)
            audit = await db.InvAudits.Include(a => a.Warehouse).FirstOrDefaultAsync(a => a.Id == auditId.Value);
        else
            audit = await db.InvAudits.Include(a => a.Warehouse).OrderByDescending(a => a.Id).FirstOrDefaultAsync();

        if (audit == null) return (null, [], []);

        var existingLots = await db.InvAuditLots
            .AsNoTracking()
            .Include(l => l.Product)
            .Where(l => l.AuditId == audit.Id)
            .OrderBy(l => l.Id)
            .ToListAsync();

        var existingKeys = existingLots
            .Select(l => $"{l.ProductId}|{l.ProductLotNo.ToUpperInvariant()}|{(l.InvCodeInit ?? "").ToUpperInvariant()}")
            .ToHashSet();

        var bq = db.InvBalanceLots.Include(b => b.Product).Where(b => b.WarehouseId == audit.WarehouseId && b.QtyTotalOk > 0);
        if (productId.HasValue && productId.Value > 0)
            bq = bq.Where(b => b.ProductId == productId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            bq = bq.Where(b => EF.Functions.Like(b.ProductLotNo, pat, "\\")
                || EF.Functions.Like(b.InvCode, pat, "\\")
                || (b.Product != null && (EF.Functions.Like(b.Product.Code, pat, "\\") || EF.Functions.Like(b.Product.Name, pat, "\\"))));
        }

        var allBalance = await bq.AsNoTracking().OrderBy(b => b.Product!.Code).ThenBy(b => b.ProductLotNo).ToListAsync();
        var unaudited = allBalance
            .Where(b => !existingKeys.Contains($"{b.ProductId}|{b.ProductLotNo.ToUpperInvariant()}|{b.InvCode.ToUpperInvariant()}"))
            .ToList();

        return (audit, unaudited, existingLots);
    }

    public async Task<List<InvAuditLot>> AddBalanceLotsToAuditAsync(int auditId, int[] balanceLotIds, string actor)
    {
        if (balanceLotIds == null || balanceLotIds.Length == 0)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", "Vui lòng chọn ít nhất một Lô tồn kho chưa kiểm kê.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var audit = await db.InvAudits.FirstOrDefaultAsync(a => a.Id == auditId);
            if (audit == null)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", $"Không tìm thấy phiếu kiểm kê #{auditId}.");
            if (audit.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", $"Phiếu kiểm kê '{audit.Code}' không ở trạng thái PENDING.");

            var selectedIds = balanceLotIds.Distinct().ToList();
            var balLots = await db.InvBalanceLots.AsNoTracking().Where(b => selectedIds.Contains(b.Id) && b.WarehouseId == audit.WarehouseId).ToListAsync();
            if (balLots.Count == 0)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvAuditInstLotNotFound", "Không tìm thấy lô tồn kho hợp lệ trong kho kiểm kê.");

            var existingLots = await db.InvAuditLots.AsNoTracking().Where(l => l.AuditId == auditId).ToListAsync();
            var existingKeys = existingLots
                .Select(l => $"{l.ProductId}|{l.ProductLotNo.ToUpperInvariant()}|{(l.InvCodeInit ?? "").ToUpperInvariant()}")
                .ToHashSet();

            var added = new List<InvAuditLot>();
            var now = DateTime.Now;
            foreach (var b in balLots)
            {
                var k = $"{b.ProductId}|{b.ProductLotNo.ToUpperInvariant()}|{b.InvCode.ToUpperInvariant()}";
                if (!existingKeys.Add(k))
                    throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditInstLotTbl_LotNoExistDtl", $"Số lô '{b.ProductLotNo}' tại vị trí '{b.InvCode}' đã có trong phiếu kiểm kê '{audit.Code}'.");

                var lot = new InvAuditLot
                {
                    AuditId = auditId,
                    ProductId = b.ProductId,
                    InvCodeInit = b.InvCode,
                    InvCodeActual = b.InvCode,
                    ProductLotNo = b.ProductLotNo,
                    ProductLotNoActual = b.ProductLotNo,
                    QtyInit = b.QtyTotalOk,
                    QtyActual = b.QtyTotalOk,
                    ProductionDate = b.ProductionDate,
                    ExpiredDate = b.ExpiredDate,
                    ValDateExpired = b.ValDateExpired,
                    FlagExist = true,
                    InventoryAction = "NORMAL",
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                };
                db.InvAuditLots.Add(lot);
                added.Add(lot);
            }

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
    // 5. InvFInvAudit/LstProduct.cshtml — InvF_InvAuditDtl (danh sách cần kiểm kê)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(InvAudit? Audit, List<InvAuditLine> Lines)> ListAuditProductsAsync(int? auditId, string? keyword)
    {
        InvAudit? audit = null;
        if (auditId.HasValue && auditId.Value > 0)
            audit = await db.InvAudits.Include(a => a.Warehouse).FirstOrDefaultAsync(a => a.Id == auditId.Value);
        else
            audit = await db.InvAudits.Include(a => a.Warehouse).OrderByDescending(a => a.Id).FirstOrDefaultAsync();

        if (audit == null) return (null, []);

        var q = db.InvAuditLines.Include(l => l.Product).Where(l => l.AuditId == audit.Id);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(l => (l.Product != null && (EF.Functions.Like(l.Product.Code, pat, "\\") || EF.Functions.Like(l.Product.Name, pat, "\\")))
                || (l.InvCodeInit != null && EF.Functions.Like(l.InvCodeInit, pat, "\\")));
        }
        var lines = await q.AsNoTracking().OrderBy(l => l.Id).ToListAsync();
        return (audit, lines);
    }

    public async Task<int> QuickSaveAuditProductsAsync(int auditId, List<AuditProductQuickRowInput> rows, List<int>? visibleLineIds, bool scoped, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var audit = await db.InvAudits.FirstOrDefaultAsync(a => a.Id == auditId);
            if (audit == null)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", $"Không tìm thấy phiếu kiểm kê #{auditId}.");
            if (audit.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", $"Phiếu kiểm kê '{audit.Code}' đang ở trạng thái {audit.Status}, không thể sửa dòng hàng.");

            var currentLines = await db.InvAuditLines.Where(l => l.AuditId == auditId).ToListAsync();
            var visibleSet = visibleLineIds?.ToHashSet() ?? [];
            var now = DateTime.Now;

            if (scoped && visibleSet.Count > 0)
            {
                var incomingIds = rows.Where(r => r.LineId.HasValue).Select(r => r.LineId!.Value).ToHashSet();
                var toRemove = currentLines.Where(l => visibleSet.Contains(l.Id) && !incomingIds.Contains(l.Id)).ToList();
                if (toRemove.Count > 0) db.InvAuditLines.RemoveRange(toRemove);
            }

            foreach (var r in rows)
            {
                if (r.QtyActual < 0)
                    throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTblInvalid", "Số lượng thực tế kiểm kê không được âm.");

                var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == r.ProductId);
                if (prod == null)
                    throw new SkycicBizException("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound", $"Không tìm thấy hàng hóa #{r.ProductId}.");

                var line = r.LineId.HasValue ? currentLines.FirstOrDefault(l => l.Id == r.LineId.Value) : null;
                if (line != null)
                {
                    line.QtyActual = r.QtyActual;
                    if (!string.IsNullOrWhiteSpace(r.InvCodeActual)) line.InvCodeActual = r.InvCodeActual.Trim();
                    if (r.UpAudit.HasValue) line.UpAudit = r.UpAudit.Value;
                    if (r.VatRate.HasValue) line.VatRate = r.VatRate.Value;
                    line.ValAudit = line.QtyActual * line.UpAudit;
                    line.FlagAudit = r.FlagAudit;
                    line.InventoryAction = line.QtyActual > line.QtyInit ? "IN" : (line.QtyActual < line.QtyInit ? "OUT" : "NORMAL");
                    if (r.Remark != null) line.Remark = r.Remark;
                    line.LogLuAt = now;
                    line.LogLuBy = actor;
                }
                else
                {
                    var up = r.UpAudit ?? prod.CostPrice;
                    var invInit = r.InvCodeActual?.Trim() ?? "KHO-HN-A1";
                    var newLine = new InvAuditLine
                    {
                        AuditId = auditId,
                        ProductId = prod.Id,
                        InvCodeInit = invInit,
                        InvCodeActual = invInit,
                        QtyInit = 0m,
                        QtyActual = r.QtyActual,
                        UpAudit = up,
                        ValAudit = r.QtyActual * up,
                        VatRate = r.VatRate ?? prod.VatRate,
                        UnitCode = prod.Uom,
                        FlagExist = true,
                        FlagAudit = r.FlagAudit,
                        InventoryAction = r.QtyActual > 0 ? "IN" : "NORMAL",
                        StatusDtl = "PENDING",
                        Remark = r.Remark,
                        LogLuAt = now,
                        LogLuBy = actor
                    };
                    db.InvAuditLines.Add(newLine);
                }
            }

            audit.UpdatedAt = now;
            audit.UpdatedBy = actor;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return await db.InvAuditLines.CountAsync(l => l.AuditId == auditId);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 6. InvFInvAudit/LstProductDaKiem.cshtml — InvF_InvAuditDtl (đã kiểm kê)
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(InvAudit? Audit, List<InvAuditLine> CheckedLines)> ListAuditProductsCheckedAsync(int? auditId, string? keyword)
    {
        InvAudit? audit = null;
        if (auditId.HasValue && auditId.Value > 0)
            audit = await db.InvAudits.Include(a => a.Warehouse).FirstOrDefaultAsync(a => a.Id == auditId.Value);
        else
            audit = await db.InvAudits.Include(a => a.Warehouse).OrderByDescending(a => a.Id).FirstOrDefaultAsync();

        if (audit == null) return (null, []);

        var q = db.InvAuditLines.Include(l => l.Product).Where(l => l.AuditId == audit.Id && l.FlagAudit);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(l => (l.Product != null && (EF.Functions.Like(l.Product.Code, pat, "\\") || EF.Functions.Like(l.Product.Name, pat, "\\")))
                || (l.InvCodeActual != null && EF.Functions.Like(l.InvCodeActual, pat, "\\")));
        }
        var lines = await q.AsNoTracking().OrderBy(l => l.Id).ToListAsync();
        return (audit, lines);
    }

    public async Task<InvAuditLine> UpdateAuditLineCheckedAsync(int auditId, int lineId, bool flagAudit, decimal qtyActual, decimal? upAudit, decimal? vatRate, string actor)
    {
        if (qtyActual < 0)
            throw new SkycicBizException("ErridnInventory.InvF_InvAuditDtl_FlagAuditX_InvF_InvAuditDtlTblInvalid", "Số lượng thực tế kiểm kê không được âm.");

        var audit = await db.InvAudits.FirstOrDefaultAsync(a => a.Id == auditId);
        if (audit == null)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", $"Không tìm thấy phiếu kiểm kê #{auditId}.");
        if (audit.Status != InvFormStatus.Pending)
            throw new SkycicBizException("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", $"Phiếu kiểm kê '{audit.Code}' không ở trạng thái PENDING.");

        var line = await db.InvAuditLines.Include(l => l.Product).FirstOrDefaultAsync(l => l.Id == lineId && l.AuditId == auditId);
        if (line == null)
            throw new SkycicBizException("ErridnInventory.InvF_InvAuditDtl_FlagAuditX_InvF_InvAuditDtlTblNotFound", $"Không tìm thấy dòng kiểm kê #{lineId} trên phiếu '{audit.Code}'.");

        line.FlagAudit = flagAudit;
        line.QtyActual = qtyActual;
        if (upAudit.HasValue) line.UpAudit = upAudit.Value;
        if (vatRate.HasValue) line.VatRate = vatRate.Value;
        line.ValAudit = line.QtyActual * line.UpAudit;
        line.InventoryAction = line.QtyActual > line.QtyInit ? "IN" : (line.QtyActual < line.QtyInit ? "OUT" : "NORMAL");
        line.LogLuAt = DateTime.Now;
        line.LogLuBy = actor;
        await db.SaveChangesAsync();
        return line;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 7. Mst_Customer/MainInformation.cshtml — Mst_Customer
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(Customer? Customer, List<MstCustomerType> CustomerTypes, List<MstGovIdType> GovIdTypes, List<MstProvince> Provinces, List<MstDistrict> Districts, List<MstWard> Wards, List<string> CustomerAreas)> GetCustomerMainInfoAsync(string? customerCode)
    {
        Customer? cust = null;
        if (!string.IsNullOrWhiteSpace(customerCode))
        {
            var cc = customerCode.Trim().ToUpperInvariant();
            cust = await db.Customers.FirstOrDefaultAsync(c => c.CustomerCode.ToUpper() == cc || c.CustomerCodeSys.ToUpper() == cc);
        }
        else
        {
            cust = await db.Customers.OrderBy(c => c.Id).FirstOrDefaultAsync();
        }

        var cTypes = await db.MstCustomerTypes.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerType).ToListAsync();
        var gTypes = await db.MstGovIdTypes.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.GovIdType).ToListAsync();
        var provs = await db.MstProvinces.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.ProvinceCode).ToListAsync();
        var dists = await db.MstDistricts.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.DistrictCode).ToListAsync();
        var wards = await db.MstWards.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.WardCode).ToListAsync();
        var areas = cust == null
            ? []
            : await db.MstCustomerInAreas.Where(a => a.CustomerCodeSys.ToUpper() == cust.CustomerCodeSys.ToUpper()).Select(a => a.AreaCode).ToListAsync();

        return (cust, cTypes, gTypes, provs, dists, wards, areas);
    }

    public async Task<Customer> SaveCustomerMainInfoAsync(CustomerMainInfoInput input, bool isNew, bool isPartialUpdate, string actor)
    {
        var code = input.CustomerCode?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(code))
            throw new SkycicBizException("ErridnInventory.Mst_Customer_Create_Input_Mst_CustomerTblInvalid", "Mã khách hàng (CustomerCode) không được để trống.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var codeUpper = code.ToUpperInvariant();
            var existing = await db.Customers.FirstOrDefaultAsync(c => c.CustomerCode.ToUpper() == codeUpper);
            var now = DateTime.Now;
            Customer entity;

            if (isNew)
            {
                if (existing != null)
                    throw new SkycicBizException("ErridnInventory.Mst_Customer_CheckDB_CustomerExist", $"Mã khách hàng '{code}' đã tồn tại.");
                if (string.IsNullOrWhiteSpace(input.CustomerName))
                    throw new SkycicBizException("ErridnInventory.Mst_Customer_Create_Input_Mst_CustomerTblInvalid", "Tên khách hàng (CustomerName) không được để trống.");

                var codeSys = string.IsNullOrWhiteSpace(input.CustomerCodeSys) ? $"SYS-{code}" : input.CustomerCodeSys.Trim();
                entity = new Customer
                {
                    CustomerCode = code,
                    CustomerCodeSys = codeSys,
                    CustomerName = input.CustomerName.Trim(),
                    CustomerNameEn = input.CustomerNameEn?.Trim(),
                    CustomerType = input.CustomerType?.Trim() ?? "CANHAN",
                    CustomerGrpCode = input.CustomerGrpCode?.Trim(),
                    CustomerSourceCode = input.CustomerSourceCode?.Trim(),
                    CustomerSourceNameActual = input.CustomerSourceNameActual?.Trim(),
                    CustomerGender = input.CustomerGender?.Trim() ?? "MALE",
                    CustomerDateOfBirth = input.CustomerDateOfBirth?.Trim(),
                    CustomerPhoneNo = input.CustomerPhoneNo?.Trim(),
                    CustomerMobilePhone = input.CustomerMobilePhone?.Trim(),
                    CustomerEmail = input.CustomerEmail?.Trim(),
                    CustomerAddress = input.CustomerAddress?.Trim(),
                    ProvinceCode = input.ProvinceCode?.Trim(),
                    DistrictCode = input.DistrictCode?.Trim(),
                    WardCode = input.WardCode?.Trim(),
                    AreaCode = input.AreaCode?.Trim(),
                    GovIdType = input.GovIdType?.Trim(),
                    GovIdCardNo = input.GovIdCardNo?.Trim(),
                    GovIdCardDate = input.GovIdCardDate?.Trim(),
                    GovIdCardPlace = input.GovIdCardPlace?.Trim(),
                    TaxCode = input.TaxCode?.Trim(),
                    Mst = input.Mst?.Trim(),
                    CustomerAvatarName = input.CustomerAvatarName?.Trim(),
                    CustomerAvatarPath = input.CustomerAvatarPath?.Trim(),
                    NetworkNntFullName = input.NetworkNntFullName?.Trim(),
                    FlagDealer = input.FlagDealer ?? false,
                    FlagSupplier = input.FlagSupplier ?? false,
                    FlagShipper = input.FlagShipper ?? false,
                    FlagEndUser = input.FlagEndUser ?? true,
                    FlagBank = input.FlagBank ?? false,
                    FlagInsurrance = input.FlagInsurrance ?? false,
                    FlagActive = input.FlagActive ?? true,
                    Remark = input.Remark?.Trim(),
                    CodeGuid = Guid.NewGuid().ToString("D"),
                    CreatedAt = now,
                    CreatedBy = actor,
                    LogLuAt = now,
                    LogLuBy = actor
                };
                await ResolveCustomerLookupsAsync(entity);
                db.Customers.Add(entity);
            }
            else
            {
                if (existing == null)
                    throw new SkycicBizException("ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound", $"Không tìm thấy khách hàng '{code}'.");

                entity = existing;
                if (isPartialUpdate)
                {
                    // Partial PUT anti-wipe: chỉ ghi đè các field != null
                    if (input.CustomerName != null) entity.CustomerName = input.CustomerName.Trim();
                    if (input.CustomerNameEn != null) entity.CustomerNameEn = input.CustomerNameEn.Trim();
                    if (input.CustomerType != null) entity.CustomerType = input.CustomerType.Trim();
                    if (input.CustomerGrpCode != null) entity.CustomerGrpCode = input.CustomerGrpCode.Trim();
                    if (input.CustomerSourceCode != null) entity.CustomerSourceCode = input.CustomerSourceCode.Trim();
                    if (input.CustomerSourceNameActual != null) entity.CustomerSourceNameActual = input.CustomerSourceNameActual.Trim();
                    if (input.CustomerGender != null) entity.CustomerGender = input.CustomerGender.Trim();
                    if (input.CustomerDateOfBirth != null) entity.CustomerDateOfBirth = input.CustomerDateOfBirth.Trim();
                    if (input.CustomerPhoneNo != null) entity.CustomerPhoneNo = input.CustomerPhoneNo.Trim();
                    if (input.CustomerMobilePhone != null) entity.CustomerMobilePhone = input.CustomerMobilePhone.Trim();
                    if (input.CustomerEmail != null) entity.CustomerEmail = input.CustomerEmail.Trim();
                    if (input.CustomerAddress != null) entity.CustomerAddress = input.CustomerAddress.Trim();
                    if (input.ProvinceCode != null) entity.ProvinceCode = input.ProvinceCode.Trim();
                    if (input.DistrictCode != null) entity.DistrictCode = input.DistrictCode.Trim();
                    if (input.WardCode != null) entity.WardCode = input.WardCode.Trim();
                    if (input.AreaCode != null) entity.AreaCode = input.AreaCode.Trim();
                    if (input.GovIdType != null) entity.GovIdType = input.GovIdType.Trim();
                    if (input.GovIdCardNo != null) entity.GovIdCardNo = input.GovIdCardNo.Trim();
                    if (input.GovIdCardDate != null) entity.GovIdCardDate = input.GovIdCardDate.Trim();
                    if (input.GovIdCardPlace != null) entity.GovIdCardPlace = input.GovIdCardPlace.Trim();
                    if (input.TaxCode != null) entity.TaxCode = input.TaxCode.Trim();
                    if (input.Mst != null) entity.Mst = input.Mst.Trim();
                    if (input.CustomerAvatarName != null) entity.CustomerAvatarName = input.CustomerAvatarName.Trim();
                    if (input.CustomerAvatarPath != null) entity.CustomerAvatarPath = input.CustomerAvatarPath.Trim();
                    if (input.NetworkNntFullName != null) entity.NetworkNntFullName = input.NetworkNntFullName.Trim();
                    if (input.FlagDealer.HasValue) entity.FlagDealer = input.FlagDealer.Value;
                    if (input.FlagSupplier.HasValue) entity.FlagSupplier = input.FlagSupplier.Value;
                    if (input.FlagShipper.HasValue) entity.FlagShipper = input.FlagShipper.Value;
                    if (input.FlagEndUser.HasValue) entity.FlagEndUser = input.FlagEndUser.Value;
                    if (input.FlagBank.HasValue) entity.FlagBank = input.FlagBank.Value;
                    if (input.FlagInsurrance.HasValue) entity.FlagInsurrance = input.FlagInsurrance.Value;
                    if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;
                    if (input.Remark != null) entity.Remark = input.Remark.Trim();
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(input.CustomerName))
                        throw new SkycicBizException("ErridnInventory.Mst_Customer_Create_Input_Mst_CustomerTblInvalid", "Tên khách hàng (CustomerName) không được để trống.");
                    entity.CustomerName = input.CustomerName.Trim();
                    entity.CustomerNameEn = string.IsNullOrWhiteSpace(input.CustomerNameEn) ? null : input.CustomerNameEn.Trim();
                    entity.CustomerType = input.CustomerType?.Trim() ?? entity.CustomerType;
                    entity.CustomerGrpCode = string.IsNullOrWhiteSpace(input.CustomerGrpCode) ? null : input.CustomerGrpCode.Trim();
                    entity.CustomerSourceCode = string.IsNullOrWhiteSpace(input.CustomerSourceCode) ? null : input.CustomerSourceCode.Trim();
                    entity.CustomerSourceNameActual = string.IsNullOrWhiteSpace(input.CustomerSourceNameActual) ? null : input.CustomerSourceNameActual.Trim();
                    entity.CustomerGender = input.CustomerGender?.Trim() ?? entity.CustomerGender;
                    entity.CustomerDateOfBirth = string.IsNullOrWhiteSpace(input.CustomerDateOfBirth) ? null : input.CustomerDateOfBirth.Trim();
                    entity.CustomerPhoneNo = string.IsNullOrWhiteSpace(input.CustomerPhoneNo) ? null : input.CustomerPhoneNo.Trim();
                    entity.CustomerMobilePhone = string.IsNullOrWhiteSpace(input.CustomerMobilePhone) ? null : input.CustomerMobilePhone.Trim();
                    entity.CustomerEmail = string.IsNullOrWhiteSpace(input.CustomerEmail) ? null : input.CustomerEmail.Trim();
                    entity.CustomerAddress = string.IsNullOrWhiteSpace(input.CustomerAddress) ? null : input.CustomerAddress.Trim();
                    entity.ProvinceCode = string.IsNullOrWhiteSpace(input.ProvinceCode) ? null : input.ProvinceCode.Trim();
                    entity.DistrictCode = string.IsNullOrWhiteSpace(input.DistrictCode) ? null : input.DistrictCode.Trim();
                    entity.WardCode = string.IsNullOrWhiteSpace(input.WardCode) ? null : input.WardCode.Trim();
                    entity.AreaCode = string.IsNullOrWhiteSpace(input.AreaCode) ? null : input.AreaCode.Trim();
                    entity.GovIdType = string.IsNullOrWhiteSpace(input.GovIdType) ? null : input.GovIdType.Trim();
                    entity.GovIdCardNo = string.IsNullOrWhiteSpace(input.GovIdCardNo) ? null : input.GovIdCardNo.Trim();
                    entity.GovIdCardDate = string.IsNullOrWhiteSpace(input.GovIdCardDate) ? null : input.GovIdCardDate.Trim();
                    entity.GovIdCardPlace = string.IsNullOrWhiteSpace(input.GovIdCardPlace) ? null : input.GovIdCardPlace.Trim();
                    entity.TaxCode = string.IsNullOrWhiteSpace(input.TaxCode) ? null : input.TaxCode.Trim();
                    entity.Mst = string.IsNullOrWhiteSpace(input.Mst) ? null : input.Mst.Trim();
                    entity.CustomerAvatarName = string.IsNullOrWhiteSpace(input.CustomerAvatarName) ? null : input.CustomerAvatarName.Trim();
                    entity.CustomerAvatarPath = string.IsNullOrWhiteSpace(input.CustomerAvatarPath) ? null : input.CustomerAvatarPath.Trim();
                    entity.NetworkNntFullName = string.IsNullOrWhiteSpace(input.NetworkNntFullName) ? null : input.NetworkNntFullName.Trim();
                    entity.FlagDealer = input.FlagDealer ?? false;
                    entity.FlagSupplier = input.FlagSupplier ?? false;
                    entity.FlagShipper = input.FlagShipper ?? false;
                    entity.FlagEndUser = input.FlagEndUser ?? false;
                    entity.FlagBank = input.FlagBank ?? false;
                    entity.FlagInsurrance = input.FlagInsurrance ?? false;
                    if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;
                    entity.Remark = string.IsNullOrWhiteSpace(input.Remark) ? null : input.Remark.Trim();
                }

                await ResolveCustomerLookupsAsync(entity);
                entity.UpdatedAt = now;
                entity.UpdatedBy = actor;
                entity.LogLuAt = now;
                entity.LogLuBy = actor;
            }

            var ccsUpper = entity.CustomerCodeSys.ToUpperInvariant();
            var existingAreas = await db.MstCustomerInAreas.Where(a => a.CustomerCodeSys.ToUpper() == ccsUpper).ToListAsync();
            if (string.IsNullOrWhiteSpace(entity.AreaCode))
            {
                if (existingAreas.Count > 0) db.MstCustomerInAreas.RemoveRange(existingAreas);
            }
            else
            {
                var acUpper = entity.AreaCode.ToUpperInvariant();
                var staleAreas = existingAreas.Where(a => a.AreaCode.ToUpper() != acUpper).ToList();
                if (staleAreas.Count > 0) db.MstCustomerInAreas.RemoveRange(staleAreas);
                if (!existingAreas.Any(a => a.AreaCode.ToUpper() == acUpper))
                {
                    db.MstCustomerInAreas.Add(new MstCustomerInArea
                    {
                        CustomerCodeSys = entity.CustomerCodeSys,
                        AreaCode = entity.AreaCode,
                        NetworkId = "NET-MINIWMS-01",
                        LogLuAt = now,
                        LogLuBy = actor
                    });
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return entity;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task ResolveCustomerLookupsAsync(Customer entity)
    {
        if (!string.IsNullOrWhiteSpace(entity.CustomerType))
        {
            var ctUpper = entity.CustomerType.ToUpperInvariant();
            var ct = await db.MstCustomerTypes.FirstOrDefaultAsync(x => x.CustomerType.ToUpper() == ctUpper);
            entity.CustomerTypeName = ct?.CustomerTypeName;
        }
        else entity.CustomerTypeName = null;

        if (!string.IsNullOrWhiteSpace(entity.GovIdType))
        {
            var gtUpper = entity.GovIdType.ToUpperInvariant();
            var gt = await db.MstGovIdTypes.FirstOrDefaultAsync(x => x.GovIdType.ToUpper() == gtUpper);
            entity.GovIdTypeName = gt?.GovIdTypeName;
        }
        else entity.GovIdTypeName = null;

        if (!string.IsNullOrWhiteSpace(entity.ProvinceCode))
        {
            var prUpper = entity.ProvinceCode.ToUpperInvariant();
            var pr = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode.ToUpper() == prUpper);
            entity.ProvinceName = pr?.ProvinceName;
        }
        else entity.ProvinceName = null;

        if (!string.IsNullOrWhiteSpace(entity.DistrictCode))
        {
            var dsUpper = entity.DistrictCode.ToUpperInvariant();
            var ds = await db.MstDistricts.FirstOrDefaultAsync(x => x.DistrictCode.ToUpper() == dsUpper);
            entity.DistrictName = ds?.DistrictName;
        }
        else entity.DistrictName = null;

        if (!string.IsNullOrWhiteSpace(entity.WardCode))
        {
            var wdUpper = entity.WardCode.ToUpperInvariant();
            var wd = await db.MstWards.FirstOrDefaultAsync(x => x.WardCode.ToUpper() == wdUpper);
            entity.WardName = wd?.WardName;
        }
        else entity.WardName = null;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 8. Mst_Product/ProductIngredient.cshtml — Prd_BOM
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<(Product? Parent, List<PrdBomIngredientRow> Ingredients, List<Product> Catalog)> GetProductIngredientsAsync(string? productCodeParent, string? keyword)
    {
        var catalog = await db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        Product? parent = null;
        if (!string.IsNullOrWhiteSpace(productCodeParent))
        {
            var code = productCodeParent.Trim();
            parent = catalog.FirstOrDefault(p => string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.ProductCodeUser, code, StringComparison.OrdinalIgnoreCase));
        }
        parent ??= catalog.FirstOrDefault(p => string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase)) ?? catalog.FirstOrDefault();
        if (parent == null) return (null, [], catalog);

        var pUpper = parent.Code.ToUpperInvariant();
        var q = db.PrdBoms.Include(b => b.Product).Where(b => b.ProductCodeParent.ToUpper() == pUpper);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(b => EF.Functions.Like(b.ProductCode, pat, "\\")
                || (b.Product != null && EF.Functions.Like(b.Product.Name, pat, "\\")));
        }
        var boms = await q.AsNoTracking().OrderBy(b => b.Id).ToListAsync();
        var rows = boms.Select(b => MapBomRow(b, catalog)).ToList();
        return (parent, rows, catalog);
    }

    public async Task<List<PrdBomIngredientRow>> SaveProductIngredientsAsync(string productCodeParent, List<PrdBomRowInput> rows, List<string>? visibleCodes, bool scoped, string actor)
    {
        var parentCode = productCodeParent?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(parentCode))
            throw new SkycicBizException("ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", "Mã hàng hóa cha (ProductCodeParent) không được để trống.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var catalog = await db.Products.AsNoTracking().ToListAsync();
            var parent = catalog.FirstOrDefault(p => string.Equals(p.Code, parentCode, StringComparison.OrdinalIgnoreCase));
            if (parent == null)
                throw new SkycicBizException("ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", $"Không tìm thấy hàng hóa cha '{parentCode}'.");

            var pUpper = parent.Code.ToUpperInvariant();
            var existing = await db.PrdBoms.Where(b => b.ProductCodeParent.ToUpper() == pUpper).ToListAsync();
            var visibleSet = (visibleCodes ?? []).Select(x => x.Trim()).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var incomingCodes = (rows ?? []).Select(r => r.ProductCode.Trim()).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (!scoped)
            {
                var toDel = existing.Where(e => !incomingCodes.Contains(e.ProductCode)).ToList();
                if (toDel.Count > 0) db.PrdBoms.RemoveRange(toDel);
            }
            else if (visibleSet.Count > 0)
            {
                var toDel = existing.Where(e => visibleSet.Contains(e.ProductCode) && !incomingCodes.Contains(e.ProductCode)).ToList();
                if (toDel.Count > 0) db.PrdBoms.RemoveRange(toDel);
            }

            var now = DateTime.Now;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rows ?? [])
            {
                var compCode = r.ProductCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(compCode)) continue;
                if (string.Equals(compCode, parent.Code, StringComparison.OrdinalIgnoreCase))
                    throw new SkycicBizException("ErrProductCenter.Mst_Product_Create_InvalidCOMBO", $"Thành phần '{compCode}' không thể tự tham chiếu chính sản phẩm cha.");
                if (r.Qty <= 0)
                    throw new SkycicBizException("ErrProductCenter.Mst_Product_Create_InvalidCOMBO", $"Số lượng thành phần '{compCode}' phải lớn hơn 0.");

                var comp = catalog.FirstOrDefault(p => string.Equals(p.Code, compCode, StringComparison.OrdinalIgnoreCase));
                if (comp == null)
                    throw new SkycicBizException("ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", $"Không tìm thấy hàng hóa thành phần '{compCode}'.");
                if (!seen.Add(comp.Code))
                    throw new SkycicBizException("ErrProductCenter.Mst_Product_Create_InvalidCOMBO", $"Trùng hàng hóa thành phần '{comp.Code}' trong định mức.");

                var cur = existing.FirstOrDefault(e => string.Equals(e.ProductCode, comp.Code, StringComparison.OrdinalIgnoreCase));
                if (cur != null)
                {
                    cur.ProductId = comp.Id;
                    cur.ProductParentId = parent.Id;
                    cur.Qty = r.Qty;
                    cur.FlagActive = r.FlagActive;
                    cur.NetworkId ??= "NET-MINIWMS-01";
                    cur.OrgIdParent ??= parent.OrgId.ToString();
                    cur.LogLuAt = now;
                    cur.LogLuBy = actor;
                }
                else
                {
                    db.PrdBoms.Add(new PrdBom
                    {
                        ProductParentId = parent.Id,
                        ProductCodeParent = parent.Code,
                        ProductId = comp.Id,
                        ProductCode = comp.Code,
                        OrgIdParent = parent.OrgId.ToString(),
                        NetworkId = "NET-MINIWMS-01",
                        Qty = r.Qty,
                        FlagActive = r.FlagActive,
                        LogLuAt = now,
                        LogLuBy = actor
                    });
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var finalList = await db.PrdBoms.AsNoTracking().Include(b => b.Product).Where(b => b.ProductCodeParent.ToUpper() == pUpper).OrderBy(b => b.Id).ToListAsync();
            return finalList.Select(b => MapBomRow(b, catalog)).ToList();
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static PrdBomIngredientRow MapBomRow(PrdBom b, List<Product> catalog)
    {
        var comp = b.Product ?? catalog.FirstOrDefault(p => string.Equals(p.Code, b.ProductCode, StringComparison.OrdinalIgnoreCase));
        var upBuy = comp?.CostPrice ?? 0m;
        var upSell = comp?.SalePrice ?? 0m;
        return new PrdBomIngredientRow
        {
            Id = b.Id,
            ProductCodeParent = b.ProductCodeParent,
            ProductCode = b.ProductCode,
            ProductCodeUser = comp?.ProductCodeUser ?? b.ProductCode,
            ProductName = comp?.Name ?? b.ProductCode,
            UnitCode = comp?.Uom ?? "cái",
            Qty = b.Qty,
            UpBuy = upBuy,
            UpBuyAmount = upBuy * b.Qty,
            UpSell = upSell,
            UpSellAmount = upSell * b.Qty,
            FlagActive = b.FlagActive,
            NetworkId = b.NetworkId,
            OrgIdParent = b.OrgIdParent
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 9. Inv_InventorySecret/RecordCount.cshtml — Inv_InventorySecret
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<SecretSummaryResult> SearchInventorySecretsPagedAsync(bool? flagUsed, bool? flagMap, string? genTimesNo, string? keyword, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize <= 0) pageSize = 10;
        if (pageSize > 50000) pageSize = 50000;

        var totalAll = await db.InvInventorySecrets.CountAsync();
        var totalUsed = await db.InvInventorySecrets.CountAsync(x => x.FlagUsed);
        var totalMapped = await db.InvInventorySecrets.CountAsync(x => x.FlagMap);

        var q = db.InvInventorySecrets.AsNoTracking();
        if (flagUsed.HasValue) q = q.Where(x => x.FlagUsed == flagUsed.Value);
        if (flagMap.HasValue) q = q.Where(x => x.FlagMap == flagMap.Value);
        if (!string.IsNullOrWhiteSpace(genTimesNo))
        {
            var gt = genTimesNo.Trim().ToUpperInvariant();
            q = q.Where(x => x.GenTimesNo != null && x.GenTimesNo.ToUpper() == gt);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(x => EF.Functions.Like(x.SerialNo, pat, "\\")
                || EF.Functions.Like(x.SecretNo, pat, "\\")
                || (x.QrSerialNo != null && EF.Functions.Like(x.QrSerialNo, pat, "\\"))
                || (x.GenTimesNo != null && EF.Functions.Like(x.GenTimesNo, pat, "\\")));
        }

        var totalFiltered = await q.CountAsync();
        var items = await q.AsNoTracking().OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new SecretSummaryResult
        {
            Paged = new PagedResult<InvInventorySecret>(items, totalFiltered, page, pageSize),
            TotalAll = totalAll,
            TotalUsed = totalUsed,
            TotalAvailable = totalAll - totalUsed,
            TotalMapped = totalMapped
        };
    }

    public async Task<List<InvInventorySecret>> GenerateSecretsAsync(int qty, string? genTimesNo, string? mst, string? remark, string actor)
    {
        if (qty <= 0 || qty > 500)
            throw new SkycicBizException("ErroriNOSInBrand.Inv_InventorySecret_UpdateFlagUsed_Inv_InventorySecretInvalid", "Số lượng tem bí mật cần cấp phát phải từ 1 đến 500.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var batch = string.IsNullOrWhiteSpace(genTimesNo) ? $"GEN-{DateTime.Now:yyMMdd-HHmm}" : genTimesNo.Trim();
            var m = string.IsNullOrWhiteSpace(mst) ? "0100100100" : mst.Trim();
            var now = DateTime.Now;
            var added = new List<InvInventorySecret>();
            var existingCount = await db.InvInventorySecrets.CountAsync();

            for (int i = 1; i <= qty; i++)
            {
                var seq = existingCount + i;
                var sn = $"SN-SEC-{DateTime.Now:yyMM}-{seq:0000}";
                while (await db.InvInventorySecrets.AnyAsync(x => x.SerialNo == sn))
                {
                    seq++;
                    sn = $"SN-SEC-{DateTime.Now:yyMM}-{seq:0000}";
                }
                var sec = $"SEC{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
                var item = new InvInventorySecret
                {
                    SerialNo = sn,
                    NetworkId = "NET-MINIWMS-01",
                    Mst = m,
                    OrgIdRef = "ORG-HTV-01",
                    GenTimesNo = batch,
                    SecretNo = sec,
                    QrSerialNo = $"{sn}|{sec}",
                    FlagMap = false,
                    FlagUsed = false,
                    Remark = remark?.Trim() ?? $"Sinh lô {batch}",
                    LogLuAt = now,
                    LogLuBy = actor
                };
                db.InvInventorySecrets.Add(item);
                added.Add(item);
            }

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

    public async Task<int> MarkSecretsUsedAsync(List<string> serialNos, bool flagUsed, string actor)
    {
        if (serialNos == null || serialNos.Count == 0)
            throw new SkycicBizException("ErroriNOSInBrand.Inv_InventorySecret_UpdateFlagUsed_InvalidSerial", "Danh sách Serial tem bí mật không được trống.");

        var cleaned = serialNos.Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (cleaned.Count == 0)
            throw new SkycicBizException("ErroriNOSInBrand.Inv_InventorySecret_UpdateFlagUsed_InvalidSerial", "Danh sách Serial tem bí mật không hợp lệ.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var all = await db.InvInventorySecrets.ToListAsync();
            var map = all.ToDictionary(x => x.SerialNo, StringComparer.OrdinalIgnoreCase);
            var now = DateTime.Now;
            var updated = 0;
            foreach (var sn in cleaned)
            {
                if (!map.TryGetValue(sn, out var ent))
                    throw new SkycicBizException("ErroriNOSInBrand.Inv_InventorySecret_UpdateFlagUsed_Inv_InventorySecretNotFound", $"Không tìm thấy tem bí mật Serial '{sn}'.");
                ent.FlagUsed = flagUsed;
                ent.LogLuAt = now;
                ent.LogLuBy = actor;
                updated++;
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return updated;
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 10. Reports/RptInv_BalanceSerial.cshtml — Inv_InventoryBalanceSerial
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvBalanceSerialRow>> GetBalanceSerialReportPagedAsync(string? partCode, string? invCode, string? status, bool? flagNg, string? keyword, int page = 1, int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize <= 0) pageSize = 20;

        var q = db.InvBalanceSerials.Include(b => b.Warehouse).Include(b => b.Product).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(partCode) && !string.Equals(partCode, "Tất cả", StringComparison.OrdinalIgnoreCase))
        {
            var pc = partCode.Trim().ToUpperInvariant();
            q = q.Where(b => b.Product != null && (b.Product.Code.ToUpper() == pc || (b.Product.ProductCodeUser != null && b.Product.ProductCodeUser.ToUpper() == pc)));
        }
        if (!string.IsNullOrWhiteSpace(invCode))
        {
            var ic = invCode.Trim().ToUpperInvariant();
            q = q.Where(b => b.InvCode.ToUpper() == ic || (b.Warehouse != null && b.Warehouse.Code.ToUpper() == ic));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(b => b.Status.ToUpper() == st);
        }
        if (flagNg.HasValue)
            q = q.Where(b => b.FlagNg == flagNg.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            q = q.Where(b => EF.Functions.Like(b.SerialNo, pat, "\\")
                || EF.Functions.Like(b.InvCode, pat, "\\")
                || (b.ProductLotNo != null && EF.Functions.Like(b.ProductLotNo, pat, "\\"))
                || (b.Product != null && (EF.Functions.Like(b.Product.Code, pat, "\\") || EF.Functions.Like(b.Product.Name, pat, "\\"))));
        }

        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(b => b.InvCode).ThenBy(b => b.Product!.Code).ThenBy(b => b.SerialNo)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var mapped = items.Select(b => new RptInvBalanceSerialRow
        {
            Id = b.Id,
            InvCode = b.Warehouse?.Code ?? b.InvCode,
            WarehouseName = b.Warehouse?.Name ?? b.InvCode,
            PartCode = b.Product?.ProductCodeUser ?? b.Product?.Code ?? "",
            PartName = b.Product?.Name ?? "",
            SerialNo = b.SerialNo,
            ProductLotNo = b.ProductLotNo,
            Status = b.Status,
            RefNoType = b.RefNoType,
            RefNoPk = b.RefNoPk,
            BlockStatus = b.BlockStatus,
            FlagNg = b.FlagNg,
            QtyTotalOk = string.Equals(b.Status, "AVAILABLE", StringComparison.OrdinalIgnoreCase) && !b.FlagNg ? 1m : 0m
        }).ToList();

        return new PagedResult<RptInvBalanceSerialRow>(mapped, total, page, pageSize);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 11. Reports/RptInv_InventoryBalanceMonth.cshtml — Rpt_InvInventoryBalanceMonth
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvBalanceMonthRow>> GetInventoryBalanceMonthPagedAsync(string? fromMonth, string? toMonth, string? invCode, string? partCode, string? keyword, int page = 1, int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize <= 0) pageSize = 20;

        var now = DateTime.Today;
        var startMonth = ParseMonthStart(fromMonth) ?? new DateTime(now.Year, now.Month, 1);
        var endMonthStart = ParseMonthStart(toMonth) ?? startMonth;
        if (endMonthStart < startMonth) endMonthStart = startMonth;
        var endExclusive = endMonthStart.AddMonths(1);

        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.FromWarehouse)
            .Include(d => d.ToWarehouse)
            .Include(d => d.Lines).ThenInclude(l => l.Product)
            .Where(d => d.Status == DocStatus.Posted && d.Date < endExclusive)
            .ToListAsync();

        var products = await db.Products.AsNoTracking().ToListAsync();
        var warehouses = await db.Warehouses.AsNoTracking().ToListAsync();

        var ledger = new Dictionary<(string inv, string part), RptInvBalanceMonthRow>();
        RptInvBalanceMonthRow GetOrAdd(string ic, Product p)
        {
            var pc = p.ProductCodeUser ?? p.Code;
            var key = (ic.ToUpperInvariant(), pc.ToUpperInvariant());
            if (!ledger.TryGetValue(key, out var row))
            {
                row = new RptInvBalanceMonthRow
                {
                    InvCode = ic,
                    PartCode = pc,
                    PartName = p.Name,
                    PartType = p.ProductType,
                    PartTypeName = p.ProductType == "COMBO" ? "Combo" : (p.ProductType == "SERVICE" ? "Dịch vụ" : "Hàng hóa")
                };
                ledger[key] = row;
            }
            return row;
        }

        foreach (var d in docs)
        {
            var isBefore = d.Date < startMonth;
            foreach (var l in d.Lines)
            {
                var p = l.Product ?? products.FirstOrDefault(x => x.Id == l.ProductId);
                if (p == null) continue;
                var qty = (decimal)l.Quantity;

                if (d.Type == DocType.In && d.ToWarehouse != null)
                {
                    var row = GetOrAdd(d.ToWarehouse.Code, p);
                    if (isBefore) row.TotalQtyInvBegin += qty;
                    else row.TotalQtyIn += qty;
                }
                else if (d.Type == DocType.Out && d.FromWarehouse != null)
                {
                    var row = GetOrAdd(d.FromWarehouse.Code, p);
                    if (isBefore) row.TotalQtyInvBegin -= qty;
                    else row.TotalQtyOut += qty;
                }
                else if (d.Type == DocType.Transfer)
                {
                    if (d.FromWarehouse != null)
                    {
                        var rOut = GetOrAdd(d.FromWarehouse.Code, p);
                        if (isBefore) rOut.TotalQtyInvBegin -= qty;
                        else rOut.TotalQtyOut += qty;
                    }
                    if (d.ToWarehouse != null)
                    {
                        var rIn = GetOrAdd(d.ToWarehouse.Code, p);
                        if (isBefore) rIn.TotalQtyInvBegin += qty;
                        else rIn.TotalQtyIn += qty;
                    }
                }
            }
        }

        var rows = ledger.Values.Select(r =>
        {
            r.TotalQtyInvEnd = r.TotalQtyInvBegin + r.TotalQtyIn - r.TotalQtyOut;
            return r;
        }).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(invCode))
            rows = rows.Where(r => string.Equals(r.InvCode, invCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(partCode) && !string.Equals(partCode, "Tất cả", StringComparison.OrdinalIgnoreCase))
            rows = rows.Where(r => string.Equals(r.PartCode, partCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            rows = rows.Where(r => r.PartCode.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || r.PartName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || r.InvCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        var sorted = rows.OrderBy(r => r.InvCode).ThenBy(r => r.PartCode).ToList();
        var paged = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<RptInvBalanceMonthRow>(paged, sorted.Count, page, pageSize);
    }

    private static DateTime? ParseMonthStart(string? ym)
    {
        if (string.IsNullOrWhiteSpace(ym)) return null;
        if (DateTime.TryParseExact(ym.Trim(), "yyyy-MM", null, System.Globalization.DateTimeStyles.None, out var dt))
            return new DateTime(dt.Year, dt.Month, 1);
        return null;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 12. Reports/RptInvF_InventoryInFGSum.cshtml — Rpt_InvFInventoryInFGSum
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<PagedResult<RptInvFInventoryInFGSumRow>> GetInventoryInFgSumPagedAsync(DateTime? fromDate, DateTime? toDate, string? partCode, string? invCode, string? keyword, int page = 1, int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize <= 0) pageSize = 20;

        var q = db.InvInFgs.Include(f => f.Lines).ThenInclude(l => l.Product)
            .Where(f => f.Status == InvFormStatus.Approve);

        if (fromDate.HasValue)
        {
            var fd = fromDate.Value.Date;
            q = q.Where(f => (f.ApprovedAt ?? f.CreatedAt) >= fd);
        }
        if (toDate.HasValue)
        {
            var td = toDate.Value.Date.AddDays(1);
            q = q.Where(f => (f.ApprovedAt ?? f.CreatedAt) < td);
        }
        if (!string.IsNullOrWhiteSpace(invCode))
        {
            var ic = invCode.Trim().ToUpperInvariant();
            q = q.Where(f => f.InvCode != null && f.InvCode.ToUpper() == ic);
        }

        var headers = await q.AsNoTracking().ToListAsync();
        var flat = new List<(string inv, string? dl, string part, string name, decimal qty)>();
        foreach (var h in headers)
        {
            var ic = h.InvCode ?? "KHO-HN";
            foreach (var l in h.Lines)
            {
                flat.Add((ic, h.DlCode, l.PartCode, l.PartName ?? l.Product?.Name ?? l.PartCode, l.Qty));
            }
        }

        var grouped = flat
            .GroupBy(x => new { Inv = x.inv.ToUpperInvariant(), Dl = (x.dl ?? "").ToUpperInvariant(), Part = x.part.ToUpperInvariant() })
            .Select(g => new RptInvFInventoryInFGSumRow
            {
                InvCode = g.First().inv,
                DlCode = g.First().dl,
                PartCode = g.First().part,
                PartName = g.First().name,
                TotalQtyIn = g.Sum(x => x.qty)
            })
            .AsEnumerable();

        if (!string.IsNullOrWhiteSpace(partCode) && !string.Equals(partCode, "Tất cả", StringComparison.OrdinalIgnoreCase))
            grouped = grouped.Where(r => string.Equals(r.PartCode, partCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            grouped = grouped.Where(r => r.PartCode.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || r.PartName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                || r.InvCode.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        var sorted = grouped.OrderBy(r => r.InvCode).ThenBy(r => r.PartCode).ToList();
        var paged = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<RptInvFInventoryInFGSumRow>(paged, sorted.Count, page, pageSize);
    }
}
