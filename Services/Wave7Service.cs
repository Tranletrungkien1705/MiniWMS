using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// DTO & FILTER MODELS — WAVE 7 (12 MÀN HÌNH 1:1 VinaWMS)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class ChangePasswordInput
{
    public string UserCode { get; set; } = "";
    public string OldPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
    public string ConfirmPassword { get; set; } = "";
}

public sealed class AccountRegisterInput
{
    public string? NntFullName { get; set; }
    public string? Mst { get; set; }
    public string? NntAddress { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? PresentBy { get; set; }
    public string? NntPosition { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? UserPassword { get; set; }
    public string? ConfirmPassword { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? VerificationCode { get; set; }
    public string? DlCode { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? Website { get; set; }
    public string? Remark { get; set; }
}

public sealed class NntUpdateInput
{
    public string? NntFullName { get; set; }
    public string? NntAddress { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? PresentBy { get; set; }
    public string? NntPosition { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Website { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class LicOrderPackageLineInput
{
    public string PackageId { get; set; } = "";
    public int Qty { get; set; } = 1;
}

public sealed class CreateLicOrderInput
{
    public string? Mst { get; set; }
    public string? NntFullName { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? NntMobile { get; set; }
    public string? NntAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? DlCode { get; set; }
    public string? InosNetwork { get; set; }
    public string? DiscountCode { get; set; }
    public string? PaymentMethod { get; set; }
    public string? OrderType { get; set; }
    public string? Remark { get; set; }
    public List<LicOrderPackageLineInput>? Packages { get; set; }
}

public sealed class UpdateLicOrderInput
{
    public string? PaymentMethod { get; set; }
    public string? Status { get; set; }
    public string? PaymentStatusDesc { get; set; }
    public string? Remark { get; set; }
}

public sealed record DiscountCheckResult(
    bool Ok,
    string Msg,
    string ErrCode,
    string? Code,
    string? DiscountType,
    decimal DiscountAmount,
    decimal CalculatedDiscount,
    decimal TotalAfterDiscount);

public sealed class PopupCustomerFilter
{
    public string? Q { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerType { get; set; }
    public bool? FlagActive { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class InFgSearchFilter
{
    public string? Q { get; set; }
    public string? IfInvInFgNo { get; set; }
    public InvFormStatus? Status { get; set; }
    public string? FormInType { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class InFgLineInput
{
    public int? ProductId { get; set; }
    public string? PartCode { get; set; }
    public string? PartName { get; set; }
    public decimal Qty { get; set; }
    public DateTime? ProductionDate { get; set; }
}

public sealed class InFgSaveInput
{
    public string? Code { get; set; }
    public string? FormInType { get; set; }
    public string? InvInType { get; set; }
    public string? DlCode { get; set; }
    public string? Mst { get; set; }
    public string? InvCode { get; set; }
    public int? WarehouseId { get; set; }
    public string? PmType { get; set; }
    public string? Remark { get; set; }
    public List<InFgLineInput>? Lines { get; set; }
    public List<string>? Serials { get; set; }
}

public sealed class UpdBusinessGroupItemInput
{
    public int? DocId { get; set; }
    public string? DocCode { get; set; }
    public string? BusinessGroupCode { get; set; }
}

public sealed record MoveOrdInvBalanceRow(
    string InvCode,
    string WarehouseName,
    string ProductCode,
    string UnitCode,
    decimal QtyTotalOk);

public sealed record MoveOrdInvInOutPopupVm(
    string ProductCode,
    string ProductName,
    string UnitCode,
    List<MoveOrdInvBalanceRow> Balances,
    List<string> InvInChoices);

public sealed class MoveOrdInvInOutRowInput
{
    public string InvCodeOut { get; set; } = "";
    public string InvCodeIn { get; set; } = "";
    public decimal Qty { get; set; }
}

public interface IWave7Service
{
    // 1, 5, 6. Register: BuyPackage / CreateNetwork / CreateNetworkNoCreateOrg
    Task<List<OsInosPackage>> ListPackagesAsync(bool onlyActive = true);
    Task<List<InosLicOrder>> ListLicOrdersAsync(string? mst = null);
    Task<InosLicOrder?> GetLicOrderAsync(string orderCode);
    Task<DiscountCheckResult> CheckDiscountCodeAsync(string discountCode, string? dealerCode, decimal eligibleAmount);
    Task<InosLicOrder> CreateLicOrderAsync(CreateLicOrderInput input, bool createOrg, string actor);
    Task<InosLicOrder> UpdateLicOrderAsync(string orderCode, UpdateLicOrderInput input, string actor);

    // 2. Sys_User/ChangePassword
    Task<List<SysUser>> ListUsersAsync();
    Task<SysUser?> GetUserByCodeAsync(string userCode);
    Task<BizOpResult> ChangePasswordAsync(ChangePasswordInput input, string actor);

    // 3. Home/Contact
    Task<List<MstNnt>> SearchNntsAsync(string? q, bool onlyActive = false);
    Task<MstNnt?> GetNntByMstAsync(string mst);
    Task<MstNnt> UpdateNntAsync(string mst, NntUpdateInput input, bool isPartialUpdate, string actor);

    // 4. Account/Create
    Task<(MstNnt Nnt, SysUser User)> RegisterAccountAsync(AccountRegisterInput input, string actor);

    // 7, 9. ModalCommon/Customer & InvF_InventoryCusReturn/ShowPopupCustomer
    Task<PagedResult<Customer>> SearchPopupCustomersAsync(PopupCustomerFilter filter);
    Task<BizOpResult> AttachCustomerToCusReturnAsync(int cusReturnId, string customerCode, string actor);

    // 8. InvF_InventoryInFG/Detail
    Task<PagedResult<InvInFg>> SearchInFgsPagedAsync(InFgSearchFilter filter);
    Task<InvInFg?> GetInFgAsync(int id);
    Task<InvInFg> SaveInFgAsync(int id, InFgSaveInput input, bool isPartialUpdate, string actor);
    Task<BizOpResult> ApproveInFgAsync(int id, string actor);

    // 10, 11. InvF_InventoryIn/Out ShowPopup*_UpdBusinessGroupCode
    Task<List<MstBusinessGroup>> ListBusinessGroupsAsync(string? businessType = "DV");
    Task<List<StockDoc>> ListDocsForBusinessGroupPopupAsync(DocType type, int[]? ids);
    Task<BizOpResult> UpdMultiBusinessGroupAsync(DocType type, List<UpdBusinessGroupItemInput> items, string actor);

    // 12. InvF_MoveOrd/ShowPopupInvInOut
    Task<MoveOrdInvInOutPopupVm> GetMoveOrdInvInOutPopupAsync(string productCode, string? buPatternOut, string? buPatternIn);
    Task<BizOpResult> ApplyMoveOrdInvInOutAsync(int moveOrdId, string productCode, List<MoveOrdInvInOutRowInput> rows, string actor);
}

public class Wave7Service(AppDbContext db, IWmsService wms, IWave5Service w5) : IWave7Service
{
    private static bool IsAscii(string s) => s.All(c => c < 128);

    // ═══════════════════════════════════════════════════════════
    // 1, 5, 6. Register: BuyPackage / CreateNetwork / CreateNetworkNoCreateOrg
    // ═══════════════════════════════════════════════════════════

    public async Task<List<OsInosPackage>> ListPackagesAsync(bool onlyActive = true)
    {
        var list = await db.OsInosPackages.AsNoTracking().Where(p => !onlyActive || p.FlagActive).OrderBy(p => p.Id).ToListAsync();
        return list.OrderBy(p => p.Price).ThenBy(p => p.Id).ToList();
    }

    public async Task<List<InosLicOrder>> ListLicOrdersAsync(string? mst = null)
    {
        var q = db.InosLicOrders.Include(o => o.Details).AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            q = q.Where(o => o.Mst == m);
        }
        return await q.AsNoTracking().OrderByDescending(o => o.CreateDTime).ThenByDescending(o => o.Id).ToListAsync();
    }

    public Task<InosLicOrder?> GetLicOrderAsync(string orderCode)
    {
        var code = (orderCode ?? "").Trim();
        return db.InosLicOrders.Include(o => o.Details).FirstOrDefaultAsync(o => o.OrderCode == code);
    }

    public async Task<DiscountCheckResult> CheckDiscountCodeAsync(string discountCode, string? dealerCode, decimal eligibleAmount)
    {
        var code = (discountCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return new(false, "Mã giảm giá trống!", "ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder_DiscountCodeNotFound", null, null, 0m, 0m, eligibleAmount);

        var dc = await db.InosDiscountCodes.FirstOrDefaultAsync(d => d.Code == code);
        if (dc == null)
            return new(false, "Mã giảm giá không tồn tại!", "ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder_DiscountCodeNotFound", null, null, 0m, 0m, eligibleAmount);

        if (!string.IsNullOrWhiteSpace(dealerCode) && !string.IsNullOrWhiteSpace(dc.DealerCode)
            && !string.Equals(dc.DealerCode.Trim(), dealerCode.Trim(), StringComparison.Ordinal))
            return new(false, "Mã giảm giá không áp dụng cho đại lý này!", "ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder_InvalidDiscountStatus", dc.Code, dc.DiscountType, dc.DiscountAmount, 0m, eligibleAmount);

        if (!dc.Enabled || dc.RemainQty <= 0)
            return new(false, "Mã giảm giá đã hết lượt hoặc hết hiệu lực!", "ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder_InvalidDiscountStatus", dc.Code, dc.DiscountType, dc.DiscountAmount, 0m, eligibleAmount);

        var today = DateTime.Today;
        if (today < dc.EffectDateFrom.Date || today > dc.EffectDateTo.Date)
            return new(false, "Mã giảm giá chưa có hiệu lực hoặc đã hết hạn!", "ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder_InvalidDiscountStatus", dc.Code, dc.DiscountType, dc.DiscountAmount, 0m, eligibleAmount);

        var calc = string.Equals(dc.DiscountType, "Percent", StringComparison.OrdinalIgnoreCase)
            ? Math.Round(eligibleAmount * dc.DiscountAmount / 100m, 0)
            : dc.DiscountAmount;
        if (calc > eligibleAmount) calc = eligibleAmount;
        return new(true, "Áp dụng mã giảm giá thành công.", "", dc.Code, dc.DiscountType, dc.DiscountAmount, calc, Math.Max(0m, eligibleAmount - calc));
    }

    public async Task<InosLicOrder> CreateLicOrderAsync(CreateLicOrderInput input, bool createOrg, string actor)
    {
        var pkgs = (input.Packages ?? []).Where(p => !string.IsNullOrWhiteSpace(p.PackageId) && p.Qty > 0).ToList();
        if (pkgs.Count == 0)
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder", "Chọn ít nhất một gói giải pháp.");

        if (!createOrg && string.IsNullOrWhiteSpace(input.InosNetwork))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrg", "Thiếu mã Network hiện có (InosNetwork) khi tạo đơn không tạo Org mới.");

        var catalog = await db.OsInosPackages.Where(p => p.FlagActive).ToDictionaryAsync(p => p.PackageCode);
        var details = new List<InosLicOrderDetail>();
        decimal total = 0m;
        decimal discountableTotal = 0m;
        var orderType = string.IsNullOrWhiteSpace(input.OrderType) ? (createOrg ? "NEW" : "BUY") : input.OrderType.Trim();

        foreach (var line in pkgs)
        {
            var pid = line.PackageId.Trim();
            if (!catalog.TryGetValue(pid, out var pkg))
                throw new SkycicBizException("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder", $"Gói giải pháp '{pid}' không tồn tại hoặc ngừng kinh doanh.");
            var sub = pkg.Price * line.Qty;
            total += sub;
            if (pkg.IsDiscountable) discountableTotal += sub;
            details.Add(new InosLicOrderDetail
            {
                LicId = $"LIC-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
                PackageId = pkg.PackageCode,
                PackageName = pkg.Name,
                Qty = line.Qty,
                UnitPrice = pkg.Price,
                OrderType = orderType
            });
        }

        decimal discountAmt = 0m;
        string? usedDiscountCode = null;
        if (!string.IsNullOrWhiteSpace(input.DiscountCode))
        {
            var dRes = await CheckDiscountCodeAsync(input.DiscountCode, input.DlCode, discountableTotal);
            if (!dRes.Ok)
                throw new SkycicBizException(dRes.ErrCode, dRes.Msg);
            discountAmt = dRes.CalculatedDiscount;
            usedDiscountCode = dRes.Code;
            var dcEntity = await db.InosDiscountCodes.FirstAsync(d => d.Code == usedDiscountCode);
            dcEntity.RemainQty = Math.Max(0, dcEntity.RemainQty - 1);
        }

        var now = DateTime.Now;
        var mst = input.Mst?.Trim();
        var networkId = createOrg
            ? (!string.IsNullOrWhiteSpace(mst) ? $"NET-{mst}" : $"NET-{now:yyMMddHHmmss}")
            : input.InosNetwork!.Trim();

        // Nếu gửi thông tin tổ chức (CreateNetwork / CreateNetworkNoCreateOrg) -> tạo/cập nhật MstNnt
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var existNnt = await db.MstNnts.FirstOrDefaultAsync(n => n.Mst == mst);
            if (existNnt == null)
            {
                if (string.IsNullOrWhiteSpace(input.NntFullName))
                    throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidNNTFullName", "Tên tổ chức không được trống!");
                db.MstNnts.Add(new MstNnt
                {
                    Mst = mst,
                    OrgIdRef = createOrg ? $"ORG-{mst}" : networkId,
                    NntFullName = input.NntFullName.Trim(),
                    NetworkId = networkId,
                    ProvinceCode = input.ProvinceCode?.Trim(),
                    DistrictCode = input.DistrictCode?.Trim(),
                    GovTaxId = input.GovTaxId?.Trim(),
                    DlCode = string.IsNullOrWhiteSpace(input.DlCode) ? "DL-VN-01" : input.DlCode.Trim(),
                    NntAddress = input.NntAddress?.Trim(),
                    NntMobile = input.NntMobile?.Trim(),
                    ContactName = input.ContactName?.Trim(),
                    ContactEmail = input.ContactEmail?.Trim(),
                    BizType = input.BizType?.Trim(),
                    BizFieldCode = input.BizFieldCode?.Trim(),
                    BizSizeCode = input.BizSizeCode?.Trim(),
                    PackageCode = details.First().PackageId,
                    RegisterStatus = "PENDING",
                    TctStatus = "1",
                    FlagActive = true,
                    CreatedDate = now,
                    CreateBy = actor,
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
            else
            {
                existNnt.NetworkId = networkId;
                existNnt.PackageCode = details.First().PackageId;
                existNnt.LogLuAt = now;
                existNnt.LogLuBy = actor;
            }
        }

        var seq = await db.InosLicOrders.CountAsync() + 1;
        var orderCode = $"ORD-INOS-{now:yyMMdd}-{seq:000}";
        var method = string.IsNullOrWhiteSpace(input.PaymentMethod) ? "VNPAY" : input.PaymentMethod.Trim().ToUpperInvariant();
        var order = new InosLicOrder
        {
            OrderCode = orderCode,
            OrgIdRef = createOrg ? $"ORG-{mst ?? seq.ToString()}" : networkId,
            Mst = mst,
            NetworkId = networkId,
            CreateOrg = createOrg,
            InosNetwork = createOrg ? null : networkId,
            DiscountCode = usedDiscountCode,
            DiscountAmount = discountAmt,
            TotalCost = Math.Max(0m, total - discountAmt),
            PaymentCode = $"PAY-{now:yyMMddHHmmss}-{seq:00}",
            PaymentMethod = method,
            PaymentStatusDesc = method == "VNPAY" ? "Chờ thanh toán VNPay" : "Thanh toán sau",
            Status = "PENDING",
            CreateDTime = now,
            CreateUserId = actor,
            Remark = input.Remark?.Trim() ?? (createOrg ? "Đăng ký Network & Org mới" : "Đăng ký Network (không tạo Org)"),
            Details = details
        };
        db.InosLicOrders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    public async Task<InosLicOrder> UpdateLicOrderAsync(string orderCode, UpdateLicOrderInput input, string actor)
    {
        var code = (orderCode ?? "").Trim();
        var order = await db.InosLicOrders.Include(o => o.Details).FirstOrDefaultAsync(o => o.OrderCode == code)
            ?? throw new SkycicBizException("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder", $"Không tìm thấy đơn hàng '{code}'.");

        if (input.PaymentMethod != null) order.PaymentMethod = input.PaymentMethod.Trim().ToUpperInvariant();
        if (input.PaymentStatusDesc != null) order.PaymentStatusDesc = input.PaymentStatusDesc.Trim();
        if (input.Remark != null) order.Remark = input.Remark.Trim();
        if (input.Status != null)
        {
            var st = input.Status.Trim().ToUpperInvariant();
            if (st is not ("PENDING" or "APPROVED" or "CANCELLED"))
                throw new SkycicBizException("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder", $"Trạng thái đơn '{st}' không hợp lệ.");
            order.Status = st;
            if (st == "APPROVED")
            {
                order.ApproveDTime = DateTime.Now;
                if (string.IsNullOrWhiteSpace(input.PaymentStatusDesc))
                    order.PaymentStatusDesc = $"Đã thanh toán ({order.PaymentMethod})";
                if (!string.IsNullOrWhiteSpace(order.Mst))
                {
                    var nnt = await db.MstNnts.FirstOrDefaultAsync(n => n.Mst == order.Mst);
                    if (nnt != null) { nnt.RegisterStatus = "APPROVED"; nnt.LogLuAt = DateTime.Now; nnt.LogLuBy = actor; }
                }
            }
        }
        await db.SaveChangesAsync();
        return order;
    }

    // ═══════════════════════════════════════════════════════════
    // 2. Sys_User/ChangePassword.cshtml
    // ═══════════════════════════════════════════════════════════

    public Task<List<SysUser>> ListUsersAsync() =>
        db.SysUsers.AsNoTracking().OrderBy(u => u.UserCode).ToListAsync();

    public Task<SysUser?> GetUserByCodeAsync(string userCode)
    {
        var code = (userCode ?? "").Trim();
        return db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == code);
    }

    public async Task<BizOpResult> ChangePasswordAsync(ChangePasswordInput input, string actor)
    {
        var userCode = (input.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(userCode))
            return new(false, "Mã người dùng trống!", "ErridnInventoryBank.Sys_User_Create_InvalidUserCode");

        var oldPwd = (input.OldPassword ?? "").Trim();
        var newPwd = (input.NewPassword ?? "").Trim();
        var confPwd = (input.ConfirmPassword ?? "").Trim();

        if (oldPwd.Length < 6)
            return new(false, "Mật khẩu cũ từ 6 ký tự trở lên!", "ErridnInventoryBank.Sys_User_ChangePassword_InvalidPasswordOld");
        if (newPwd.Length < 6)
            return new(false, "Mật khẩu mới từ 6 ký tự trở lên!", "ErridnInventoryBank.Sys_User_Create_InvalidUserPassword");
        if (!string.Equals(newPwd, confPwd, StringComparison.Ordinal))
            return new(false, "Nhập lại mật khẩu mới không đúng, vui lòng nhập lại!", "ErridnInventoryBank.Sys_User_Create_InvalidUserPassword");

        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == userCode);
        if (user == null)
            return new(false, $"Mã người dùng '{userCode}' không có trong hệ thống!", "ErridnInventoryBank.Sys_User_CheckDB_UserCodeNotFound");
        if (!user.FlagActive)
            return new(false, $"Người dùng '{userCode}' đã ngừng hoạt động!", "ErridnInventoryBank.Sys_User_CheckDB_FlagActiveNotMatched");

        var oldHash = Seeder.HashPassword(oldPwd);
        if (!string.Equals(user.UserPasswordHash, oldHash, StringComparison.Ordinal))
            return new(false, "Mật khẩu cũ không chính xác!", "ErridnInventoryBank.Sys_User_ChangePassword_InvalidPasswordOld");

        user.UserPasswordHash = Seeder.HashPassword(newPwd);
        user.LogLuAt = DateTime.Now;
        user.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Thay đổi mật khẩu thành công cho '{user.UserCode}'!");
    }

    // ═══════════════════════════════════════════════════════════
    // 3. Home/Contact.cshtml & Mst_NNT
    // ═══════════════════════════════════════════════════════════

    public async Task<List<MstNnt>> SearchNntsAsync(string? q, bool onlyActive = false)
    {
        var query = db.MstNnts.AsQueryable();
        if (onlyActive) query = query.Where(n => n.FlagActive);
        var qt = q?.Trim();
        if (!string.IsNullOrWhiteSpace(qt) && IsAscii(qt))
        {
            var pat = $"%{qt}%";
            query = query.Where(n => EF.Functions.Like(n.Mst, pat)
                || EF.Functions.Like(n.NntFullName, pat)
                || (n.ContactEmail != null && EF.Functions.Like(n.ContactEmail, pat))
                || (n.ContactName != null && EF.Functions.Like(n.ContactName, pat))
                || (n.NntAddress != null && EF.Functions.Like(n.NntAddress, pat)));
        }
        var list = await query.AsNoTracking().OrderBy(n => n.Mst).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qt) && !IsAscii(qt))
        {
            list = list.Where(n => n.Mst.Contains(qt, StringComparison.OrdinalIgnoreCase)
                || n.NntFullName.Contains(qt, StringComparison.OrdinalIgnoreCase)
                || (n.ContactEmail?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)
                || (n.ContactName?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)
                || (n.NntAddress?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }
        return list;
    }

    public Task<MstNnt?> GetNntByMstAsync(string mst)
    {
        var m = (mst ?? "").Trim();
        return db.MstNnts.FirstOrDefaultAsync(n => n.Mst == m);
    }

    public async Task<MstNnt> UpdateNntAsync(string mst, NntUpdateInput input, bool isPartialUpdate, string actor)
    {
        var m = (mst ?? "").Trim();
        var nnt = await db.MstNnts.FirstOrDefaultAsync(n => n.Mst == m)
            ?? throw new SkycicBizException("ErridnInventory.Mst_NNT_CheckDB_NNTNotFound", $"Không tìm thấy đơn vị MST '{m}'.");

        if (!isPartialUpdate || input.NntFullName != null)
        {
            if (string.IsNullOrWhiteSpace(input.NntFullName))
                throw new SkycicBizException("ErridnInventory.Mst_NNT_Update_InvalidNNTFullName", "Tên tổ chức không được trống.");
            nnt.NntFullName = input.NntFullName.Trim();
        }
        if (!isPartialUpdate || input.NntAddress != null) nnt.NntAddress = input.NntAddress?.Trim();
        if (!isPartialUpdate || input.NntMobile != null) nnt.NntMobile = input.NntMobile?.Trim();
        if (!isPartialUpdate || input.NntPhone != null) nnt.NntPhone = input.NntPhone?.Trim();
        if (!isPartialUpdate || input.NntFax != null) nnt.NntFax = input.NntFax?.Trim();
        if (!isPartialUpdate || input.PresentBy != null) nnt.PresentBy = input.PresentBy?.Trim();
        if (!isPartialUpdate || input.NntPosition != null) nnt.NntPosition = input.NntPosition?.Trim();
        if (!isPartialUpdate || input.ProvinceCode != null) nnt.ProvinceCode = input.ProvinceCode?.Trim();
        if (!isPartialUpdate || input.DistrictCode != null) nnt.DistrictCode = input.DistrictCode?.Trim();
        if (!isPartialUpdate || input.GovTaxId != null) nnt.GovTaxId = input.GovTaxId?.Trim();
        if (!isPartialUpdate || input.ContactName != null) nnt.ContactName = input.ContactName?.Trim();
        if (!isPartialUpdate || input.ContactPhone != null) nnt.ContactPhone = input.ContactPhone?.Trim();
        if (!isPartialUpdate || input.ContactEmail != null) nnt.ContactEmail = input.ContactEmail?.Trim();
        if (!isPartialUpdate || input.Website != null) nnt.Website = input.Website?.Trim();
        if (!isPartialUpdate || input.BizType != null) nnt.BizType = input.BizType?.Trim();
        if (!isPartialUpdate || input.BizFieldCode != null) nnt.BizFieldCode = input.BizFieldCode?.Trim();
        if (!isPartialUpdate || input.BizSizeCode != null) nnt.BizSizeCode = input.BizSizeCode?.Trim();
        if (!isPartialUpdate || input.Remark != null) nnt.Remark = input.Remark?.Trim();
        if (!isPartialUpdate || input.FlagActive.HasValue) nnt.FlagActive = input.FlagActive ?? nnt.FlagActive;
        nnt.LogLuAt = DateTime.Now;
        nnt.LogLuBy = actor;
        await db.SaveChangesAsync();
        return nnt;
    }

    // ═══════════════════════════════════════════════════════════
    // 4. Account/Create.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<(MstNnt Nnt, SysUser User)> RegisterAccountAsync(AccountRegisterInput input, string actor)
    {
        if (string.IsNullOrWhiteSpace(input.NntFullName))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidNNTFullName", "Tên tổ chức không được trống!");
        if (string.IsNullOrWhiteSpace(input.Mst))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidNNTCode", "Mã số thuế không được trống!");
        if (string.IsNullOrWhiteSpace(input.NntAddress))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidNNTAddress", "Địa chỉ không được trống!");
        if (string.IsNullOrWhiteSpace(input.PresentBy))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidPresentBy", "Người đại diện không được trống!");
        if (string.IsNullOrWhiteSpace(input.NntPosition))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidNNTPosition", "Chức vụ không được trống!");
        if (string.IsNullOrWhiteSpace(input.ContactName))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidContactName", "Người liên hệ không được trống!");
        if (string.IsNullOrWhiteSpace(input.ContactPhone))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_Create_InvalidContactPhone", "Điện thoại liên hệ không được trống!");
        if (string.IsNullOrWhiteSpace(input.ContactEmail) || !input.ContactEmail.Contains('@'))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_CMst_NNT_Create_InvalidContactEmailreate_Invalid", "Địa chỉ email không hợp lệ!");

        var pwd = (input.UserPassword ?? "").Trim();
        var conf = (input.ConfirmPassword ?? "").Trim();
        if (pwd.Length < 6)
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Create_InvalidUserPassword", "Mật khẩu phải có ít nhất 6 ký tự!");
        if (!string.Equals(pwd, conf, StringComparison.Ordinal))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Create_InvalidUserPassword", "Nhập lại mật khẩu không trùng khớp!");
        if (string.IsNullOrWhiteSpace(input.VerificationCode))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_Create_InvalidUserCode", "Mã xác nhận không được trống!");

        var mst = input.Mst.Trim();
        var email = input.ContactEmail.Trim();

        if (await db.MstNnts.AnyAsync(n => n.Mst == mst))
            throw new SkycicBizException("ErridnInventory.Mst_NNT_CheckDB_NNTExist", $"Mã số thuế '{mst}' đã tồn tại!");
        var emailLower = email.ToLower();
        if (await db.SysUsers.AnyAsync(u => u.UserCode.ToLower() == emailLower || (u.EMail != null && u.EMail.ToLower() == emailLower)))
            throw new SkycicBizException("ErridnInventoryBank.Sys_User_CheckDB_UserCodeExist", $"Tài khoản '{email}' đã tồn tại!");

        var now = DateTime.Now;
        var netId = $"NET-{mst}";
        var orgRef = $"ORG-{mst}";
        var nnt = new MstNnt
        {
            Mst = mst,
            OrgIdRef = orgRef,
            NntFullName = input.NntFullName.Trim(),
            NetworkId = netId,
            ProvinceCode = input.ProvinceCode?.Trim(),
            DistrictCode = input.DistrictCode?.Trim(),
            DlCode = string.IsNullOrWhiteSpace(input.DlCode) ? "DL-VN-01" : input.DlCode.Trim(),
            NntAddress = input.NntAddress.Trim(),
            NntMobile = input.NntMobile?.Trim(),
            NntPhone = input.NntPhone?.Trim(),
            NntFax = input.NntFax?.Trim(),
            PresentBy = input.PresentBy.Trim(),
            NntPosition = input.NntPosition.Trim(),
            GovTaxId = input.GovTaxId?.Trim(),
            ContactName = input.ContactName.Trim(),
            ContactPhone = input.ContactPhone.Trim(),
            ContactEmail = email,
            Website = input.Website?.Trim(),
            BizType = input.BizType?.Trim(),
            BizFieldCode = input.BizFieldCode?.Trim(),
            BizSizeCode = input.BizSizeCode?.Trim(),
            RegisterStatus = "PENDING",
            TctStatus = "1",
            FlagActive = true,
            Remark = input.Remark?.Trim(),
            CreatedDate = now,
            CreateBy = actor,
            LogLuAt = now,
            LogLuBy = actor
        };

        var user = new SysUser
        {
            UserCode = email,
            NetworkID = netId,
            UserName = input.ContactName.Trim(),
            UserPasswordHash = Seeder.HashPassword(pwd),
            PhoneNo = input.ContactPhone.Trim(),
            EMail = email,
            Mst = mst,
            OrganCode = mst,
            Uuid = Guid.NewGuid().ToString("D"),
            OrgIdRef = orgRef,
            FlagActive = false, // ai có tài khoản MiniSSO cũng gọi được đường này: quản trị viên bật và chọn vai rồi mới dùng được
            ACEmail = email,
            ACName = input.ContactName.Trim(),
            ACPhone = input.ContactPhone.Trim(),
            LogLuAt = now,
            LogLuBy = actor
        };

        db.MstNnts.Add(nnt);
        db.SysUsers.Add(user);
        await db.SaveChangesAsync();
        return (nnt, user);
    }

    // ═══════════════════════════════════════════════════════════
    // 7, 9. ModalCommon/Customer.cshtml & InvF_InventoryCusReturn/ShowPopupCustomer.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<Customer>> SearchPopupCustomersAsync(PopupCustomerFilter f)
    {
        var query = db.Customers.AsQueryable();
        if (f.FlagActive.HasValue)
            query = query.Where(c => c.FlagActive == f.FlagActive.Value);
        if (!string.IsNullOrWhiteSpace(f.CustomerCode))
        {
            var cc = f.CustomerCode.Trim();
            query = query.Where(c => c.CustomerCode == cc);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerType))
        {
            var ct = f.CustomerType.Trim();
            query = query.Where(c => c.CustomerType == ct);
        }

        var qt = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qt) && IsAscii(qt))
        {
            var pat = $"%{qt}%";
            query = query.Where(c => EF.Functions.Like(c.CustomerCode, pat)
                || EF.Functions.Like(c.CustomerName, pat)
                || (c.CustomerAddress != null && EF.Functions.Like(c.CustomerAddress, pat))
                || (c.ContactName != null && EF.Functions.Like(c.ContactName, pat))
                || (c.CustomerPhoneNo != null && EF.Functions.Like(c.CustomerPhoneNo, pat))
                || (c.CustomerMobilePhone != null && EF.Functions.Like(c.CustomerMobilePhone, pat)));
        }

        var list = await query.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qt) && !IsAscii(qt))
        {
            list = list.Where(c => c.CustomerCode.Contains(qt, StringComparison.OrdinalIgnoreCase)
                || c.CustomerName.Contains(qt, StringComparison.OrdinalIgnoreCase)
                || (c.CustomerAddress?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)
                || (c.ContactName?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)
                || (c.CustomerPhoneNo?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)
                || (c.CustomerMobilePhone?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<Customer>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public async Task<BizOpResult> AttachCustomerToCusReturnAsync(int cusReturnId, string customerCode, string actor)
    {
        var doc = await db.InvCusReturns.FirstOrDefaultAsync(r => r.Id == cusReturnId);
        if (doc == null)
            return new(false, "Không tìm thấy phiếu khách hàng trả lại.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidIF_InvCusReturnNo");
        if (doc.Status != InvFormStatus.Pending)
            return new(false, "Chỉ chọn khách hàng khi phiếu ở trạng thái PENDING.", "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus");

        var cc = (customerCode ?? "").Trim();
        var cust = await db.Customers.FirstOrDefaultAsync(c => c.CustomerCode == cc || c.CustomerCodeSys == cc);
        if (cust == null)
            return new(false, $"Không tìm thấy khách hàng '{cc}'.", "ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound");

        doc.CustomerCode = cust.CustomerCode;
        doc.CustomerCodeSys = cust.CustomerCodeSys;
        doc.CustomerName = cust.CustomerName;
        doc.UpdatedAt = DateTime.Now;
        doc.UpdatedBy = actor;
        doc.LogLuAt = DateTime.Now;
        doc.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã chọn khách hàng '{cust.CustomerCode} — {cust.CustomerName}' cho phiếu {doc.Code}.");
    }

    // ═══════════════════════════════════════════════════════════
    // 8. InvF_InventoryInFG/Detail.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<PagedResult<InvInFg>> SearchInFgsPagedAsync(InFgSearchFilter f)
    {
        var query = db.InvInFgs
            .Include(x => x.Warehouse)
            .Include(x => x.Lines).ThenInclude(l => l.Product)
            .Include(x => x.Serials)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(f.IfInvInFgNo))
        {
            var code = f.IfInvInFgNo.Trim();
            query = query.Where(x => x.Code == code);
        }
        if (f.Status.HasValue)
            query = query.Where(x => x.Status == f.Status.Value);
        if (!string.IsNullOrWhiteSpace(f.FormInType))
        {
            var fit = f.FormInType.Trim();
            query = query.Where(x => x.FormInType == fit);
        }
        var qt = f.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(qt) && IsAscii(qt))
        {
            var pat = $"%{qt}%";
            query = query.Where(x => EF.Functions.Like(x.Code, pat)
                || (x.InvCode != null && EF.Functions.Like(x.InvCode, pat))
                || (x.Remark != null && EF.Functions.Like(x.Remark, pat)));
        }

        var list = await query.AsNoTracking().OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(qt) && !IsAscii(qt))
        {
            list = list.Where(x => x.Code.Contains(qt, StringComparison.OrdinalIgnoreCase)
                || (x.InvCode?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)
                || (x.Remark?.Contains(qt, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 200);
        return new PagedResult<InvInFg>(list.Skip((page - 1) * pageSize).Take(pageSize).ToList(), list.Count, page, pageSize);
    }

    public Task<InvInFg?> GetInFgAsync(int id) =>
        db.InvInFgs
            .Include(x => x.Warehouse)
            .Include(x => x.Lines).ThenInclude(l => l.Product)
            .Include(x => x.Serials).ThenInclude(s => s.Product)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<InvInFg> SaveInFgAsync(int id, InFgSaveInput input, bool isPartialUpdate, string actor)
    {
        var now = DateTime.Now;
        InvInFg entity;
        if (id > 0)
        {
            entity = await db.InvInFgs.Include(x => x.Lines).Include(x => x.Serials).FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound", "Không tìm thấy phiếu nhập kho thành phẩm.");
            if (entity.Status != InvFormStatus.Pending)
                throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidStatus",
                    $"Chỉ cập nhật phiếu nhập thành phẩm khi PENDING (hiện tại: {entity.SkycicStatus}).");

            if (!isPartialUpdate || input.FormInType != null) entity.FormInType = input.FormInType?.Trim();
            if (!isPartialUpdate || input.InvInType != null) entity.InvInType = input.InvInType?.Trim();
            if (!isPartialUpdate || input.DlCode != null) entity.DlCode = input.DlCode?.Trim();
            if (!isPartialUpdate || input.Mst != null) entity.Mst = input.Mst?.Trim();
            if (!isPartialUpdate || input.InvCode != null) entity.InvCode = input.InvCode?.Trim();
            if (!isPartialUpdate || input.WarehouseId.HasValue) entity.WarehouseId = input.WarehouseId;
            if (!isPartialUpdate || input.PmType != null) entity.PmType = input.PmType?.Trim();
            if (!isPartialUpdate || input.Remark != null) entity.Remark = input.Remark?.Trim();
            entity.UpdatedAt = now; entity.UpdatedBy = actor;
            entity.LogLuAt = now; entity.LogLuBy = actor;
        }
        else
        {
            var code = string.IsNullOrWhiteSpace(input.Code)
                ? $"PNTP{now:yyMMdd}-{await db.InvInFgs.CountAsync() + 1:000}"
                : input.Code.Trim();
            if (await db.InvInFgs.AnyAsync(x => x.Code == code))
                throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidIF_InvInFGNo", $"Số phiếu nhập thành phẩm '{code}' đã tồn tại.");

            string? invCode = input.InvCode?.Trim();
            if (string.IsNullOrWhiteSpace(invCode) && input.WarehouseId.HasValue)
                invCode = (await db.Warehouses.FirstOrDefaultAsync(w => w.Id == input.WarehouseId.Value))?.Code;

            entity = new InvInFg
            {
                Code = code,
                FormInType = string.IsNullOrWhiteSpace(input.FormInType) ? "KHONG_MAVACH" : input.FormInType.Trim(),
                InvInType = string.IsNullOrWhiteSpace(input.InvInType) ? "NHAP_TP" : input.InvInType.Trim(),
                DlCode = input.DlCode?.Trim() ?? "DL-VN-01",
                Mst = input.Mst?.Trim() ?? "0100100100",
                InvCode = invCode ?? "KHO-HN",
                WarehouseId = input.WarehouseId,
                PmType = input.PmType?.Trim(),
                Status = InvFormStatus.Pending,
                Remark = input.Remark?.Trim(),
                CreatedAt = now,
                CreatedBy = actor,
                LogLuAt = now,
                LogLuBy = actor
            };
            db.InvInFgs.Add(entity);
        }

        if (input.Lines != null)
        {
            if (input.Lines.Count == 0)
                throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidInputInvFInventoryInFGDtlTbl", "Phiếu nhập thành phẩm phải có ít nhất 1 dòng sản phẩm.");

            var prods = await db.Products.AsNoTracking().ToListAsync();
            if (entity.Id > 0 && entity.Lines.Count > 0)
            {
                db.InvInFgLines.RemoveRange(entity.Lines);
                entity.Lines.Clear();
            }
            foreach (var l in input.Lines)
            {
                if (l.Qty <= 0)
                    throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidInputInvFInventoryInFGDtlTbl", "Số lượng sản phẩm phải > 0.");
                var prod = l.ProductId.HasValue && l.ProductId > 0
                    ? prods.FirstOrDefault(p => p.Id == l.ProductId.Value)
                    : prods.FirstOrDefault(p => p.Code == (l.PartCode ?? "").Trim());
                var partCode = !string.IsNullOrWhiteSpace(l.PartCode) ? l.PartCode.Trim() : (prod?.Code ?? "");
                if (string.IsNullOrWhiteSpace(partCode))
                    throw new SkycicBizException("ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidInputInvFInventoryInFGDtlTbl", "Thiếu mã sản phẩm (PartCode).");
                entity.Lines.Add(new InvInFgLine
                {
                    ProductId = prod?.Id,
                    PartCode = partCode,
                    PartName = !string.IsNullOrWhiteSpace(l.PartName) ? l.PartName.Trim() : prod?.Name,
                    Qty = l.Qty,
                    ProductionDate = l.ProductionDate,
                    StatusDtl = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }

        if (input.Serials != null)
        {
            if (entity.Id > 0 && entity.Serials.Count > 0)
            {
                db.InvInFgSerials.RemoveRange(entity.Serials);
                entity.Serials.Clear();
            }
            var firstLine = entity.Lines.FirstOrDefault();
            foreach (var sn in input.Serials.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct())
            {
                entity.Serials.Add(new InvInFgSerial
                {
                    ProductId = firstLine?.ProductId,
                    PartCode = firstLine?.PartCode ?? "",
                    SerialNo = sn,
                    Status = "PENDING",
                    LogLuAt = now,
                    LogLuBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        return (await GetInFgAsync(entity.Id))!;
    }

    public async Task<BizOpResult> ApproveInFgAsync(int id, string actor)
    {
        var entity = await db.InvInFgs.Include(x => x.Lines).Include(x => x.Serials).FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null)
            return new(false, "Không tìm thấy phiếu nhập kho thành phẩm.", "ErroriNOSInBrand.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound");
        if (entity.Status != InvFormStatus.Pending)
            return new(false, $"Chỉ duyệt phiếu nhập thành phẩm ở trạng thái PENDING (hiện tại: {entity.SkycicStatus}).", "ErroriNOSInBrand.InvF_InventoryInFG_CheckDB_StatusNotMatched");

        var now = DateTime.Now;
        entity.Status = InvFormStatus.Approve;
        entity.ApprovedAt = now;
        entity.ApprovedBy = actor;
        entity.LogLuAt = now;
        entity.LogLuBy = actor;
        foreach (var l in entity.Lines) { l.StatusDtl = "APPROVE"; l.LogLuAt = now; l.LogLuBy = actor; }
        foreach (var s in entity.Serials) { s.Status = "APPROVE"; s.LogLuAt = now; s.LogLuBy = actor; }
        await db.SaveChangesAsync();
        return new(true, $"Đã duyệt phiếu nhập kho thành phẩm {entity.Code}.");
    }

    // ═══════════════════════════════════════════════════════════
    // 10, 11. InvF_InventoryIn/Out UpdBusinessGroupCode Popup
    // ═══════════════════════════════════════════════════════════

    public async Task<List<MstBusinessGroup>> ListBusinessGroupsAsync(string? businessType = "DV")
    {
        var q = db.MstBusinessGroups.Where(g => g.FlagActive);
        if (!string.IsNullOrWhiteSpace(businessType))
        {
            var bt = businessType.Trim();
            q = q.Where(g => g.BusinessType == bt);
        }
        return await q.AsNoTracking().OrderBy(g => g.BusinessGroupCode).ToListAsync();
    }

    public async Task<List<StockDoc>> ListDocsForBusinessGroupPopupAsync(DocType type, int[]? ids)
    {
        var q = db.Docs.Include(d => d.FromWarehouse).Include(d => d.ToWarehouse)
            .Where(d => d.Type == type);
        if (ids != null && ids.Length > 0)
            q = q.Where(d => ids.Contains(d.Id));
        return await q.AsNoTracking().OrderByDescending(d => d.Date).ThenByDescending(d => d.Id).Take(100).ToListAsync();
    }

    public async Task<BizOpResult> UpdMultiBusinessGroupAsync(DocType type, List<UpdBusinessGroupItemInput> items, string actor)
    {
        var notFoundCode = type == DocType.In
            ? "ErridnInventory.InvF_InventoryIn_UpdMultiCNX_InvF_InventoryInTblNotFound"
            : "ErridnInventory.InvF_InventoryOut_UpdMultiCNX_InvF_InventoryOutTblNotFound";
        var invalidTblCode = type == DocType.In
            ? "ErridnInventory.InvF_InventoryIn_UpdMultiCNX_InvF_InventoryInTblInvalid"
            : "ErridnInventory.InvF_InventoryOut_UpdMultiCNX_InvF_InventoryOutTblInvalid";
        var invalidBgCode = type == DocType.In
            ? "ErridnInventory.InvF_InventoryIn_UpdMultiCNX_InvalidBusinessGroupCode"
            : "ErridnInventory.InvF_InventoryOut_UpdMultiCNX_InvalidBusinessGroupCode";

        if (items == null || items.Count == 0)
            return new(false, type == DocType.In ? "Chưa chọn phiếu nhập." : "Chưa chọn phiếu xuất.", notFoundCode);
        if (items.Count > 100)
            return new(false, "Số lượng phiếu không chọn được quá 100.", invalidTblCode);

        var validBgs = (await db.MstBusinessGroups.Where(g => g.FlagActive).Select(g => g.BusinessGroupCode).ToListAsync()).ToHashSet();
        var docs = await db.Docs.Where(d => d.Type == type).ToListAsync();
        var byId = docs.ToDictionary(d => d.Id);
        var byCode = docs.ToDictionary(d => d.Code);

        var now = DateTime.Now;
        int updated = 0;
        foreach (var it in items)
        {
            StockDoc? doc = null;
            if (it.DocId.HasValue && it.DocId.Value > 0) byId.TryGetValue(it.DocId.Value, out doc);
            else if (!string.IsNullOrWhiteSpace(it.DocCode)) byCode.TryGetValue(it.DocCode.Trim(), out doc);

            if (doc == null)
                return new(false, $"Không tìm thấy phiếu '{it.DocCode ?? it.DocId?.ToString()}'", notFoundCode);

            var bg = (it.BusinessGroupCode ?? "").Trim();
            if (!string.IsNullOrEmpty(bg) && !validBgs.Contains(bg))
                return new(false, $"Mã chi nhánh (CN) '{bg}' không tồn tại hoặc ngừng hoạt động.", invalidBgCode);

            doc.BusinessGroupCode = string.IsNullOrEmpty(bg) ? null : bg;
            doc.UpdatedAt = now;
            doc.UpdatedBy = actor;
            doc.LogLuAt = now;
            doc.LogLuBy = actor;
            updated++;
        }
        await db.SaveChangesAsync();
        return new(true, $"Cập nhật CN thành công ({updated} phiếu).");
    }

    // ═══════════════════════════════════════════════════════════
    // 12. InvF_MoveOrd/ShowPopupInvInOut.cshtml
    // ═══════════════════════════════════════════════════════════

    public async Task<MoveOrdInvInOutPopupVm> GetMoveOrdInvInOutPopupAsync(string productCode, string? buPatternOut, string? buPatternIn)
    {
        var pc = (productCode ?? "").Trim();
        var prod = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Code == pc);
        if (prod == null)
            return new MoveOrdInvInOutPopupVm(pc, pc, "", [], []);

        var whs = await db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync();
        var outWhs = string.IsNullOrWhiteSpace(buPatternOut)
            ? whs
            : whs.Where(w => w.Code.Contains(buPatternOut.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        var inWhs = string.IsNullOrWhiteSpace(buPatternIn)
            ? whs
            : whs.Where(w => w.Code.Contains(buPatternIn.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        var balances = await wms.BalancesAsync(null);
        var prodBalances = balances.Where(b => b.ProductId == prod.Id && b.Qty > 0)
            .GroupBy(b => b.WarehouseId)
            .ToDictionary(g => g.Key, g => g.Sum(x => (decimal)x.Qty));

        var rows = new List<MoveOrdInvBalanceRow>();
        var allKnownLocs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in whs)
        {
            var locMap = await w5.GetLocationStockAsync(w.Id, w.Code, prod.Id);
            foreach (var k in locMap.Keys) allKnownLocs.Add(k);
        }

        foreach (var w in outWhs)
        {
            var whQty = prodBalances.GetValueOrDefault(w.Id, 0m);
            if (whQty <= 0) continue;
            var locMap = await w5.GetLocationStockAsync(w.Id, w.Code, prod.Id);
            if (locMap.Count > 0)
            {
                foreach (var kv in locMap.Where(x => x.Value > 0))
                    rows.Add(new MoveOrdInvBalanceRow(kv.Key, w.Name, prod.Code, prod.Uom, kv.Value));
            }
            else
            {
                rows.Add(new MoveOrdInvBalanceRow(w.Code, w.Name, prod.Code, prod.Uom, whQty));
            }
        }

        var inChoices = inWhs.Select(w => w.Code).Distinct().ToList();
        foreach (var l in allKnownLocs)
        {
            if (!inChoices.Contains(l)) inChoices.Add(l);
        }

        return new MoveOrdInvInOutPopupVm(prod.Code, prod.Name, prod.Uom, rows.OrderByDescending(r => r.QtyTotalOk).ToList(), inChoices);
    }

    public async Task<BizOpResult> ApplyMoveOrdInvInOutAsync(int moveOrdId, string productCode, List<MoveOrdInvInOutRowInput> rows, string actor)
    {
        var mo = await db.InvMoveOrds.Include(m => m.Lines).FirstOrDefaultAsync(m => m.Id == moveOrdId);
        if (mo == null)
            return new(false, "Không tìm thấy lệnh điều chuyển.", "ErridnInventory.InvF_MoveOrd_CheckDB_IF_MONoNotFound");
        if (mo.Status != InvFormStatus.Pending)
            return new(false, "Chỉ cập nhật vị trí xuất/nhập khi lệnh ở trạng thái PENDING.", "ErridnInventory.InvF_MoveOrd_SaveX_InvalidStatus");

        var pc = (productCode ?? "").Trim();
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc);
        if (prod == null)
            return new(false, $"Không tìm thấy hàng hóa '{pc}'.", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_ProductCodeNotFound");

        if (rows == null || rows.Count == 0)
            return new(false, "Chưa chọn dòng vị trí xuất/nhập nào.", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTblInvalid");

        var popup = await GetMoveOrdInvInOutPopupAsync(pc, null, null);
        var stockByLoc = popup.Balances.ToDictionary(b => b.InvCode, b => b.QtyTotalOk);
        var validIn = popup.InvInChoices.ToHashSet();

        foreach (var r in rows)
        {
            var invOut = (r.InvCodeOut ?? "").Trim();
            var invIn = (r.InvCodeIn ?? "").Trim();
            if (string.IsNullOrWhiteSpace(invOut))
                return new(false, "Vị trí xuất không được trống.", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvCodeOutNotFound");
            if (string.IsNullOrWhiteSpace(invIn) || !validIn.Contains(invIn) || invOut == invIn)
                return new(false, $"Vị trí nhập '{invIn}' không hợp lệ hoặc trùng vị trí xuất.", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvCodeInNotFound");
            if (r.Qty <= 0)
                return new(false, "SL điều chuyển phải > 0!", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidQty");
            var avail = stockByLoc.GetValueOrDefault(invOut, 0m);
            if (r.Qty > avail)
                return new(false, $"SL điều chuyển ({r.Qty:0.##}) tại '{invOut}' vượt tồn kho hiện tại ({avail:0.##})!", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidQty");
        }

        // Kiểm tra tổng theo InvCodeOut (tránh gửi 2 dòng cùng InvCodeOut vượt tồn)
        foreach (var g in rows.GroupBy(r => r.InvCodeOut.Trim()))
        {
            var avail = stockByLoc.GetValueOrDefault(g.Key, 0m);
            if (g.Sum(x => x.Qty) > avail)
                return new(false, $"Tổng SL điều chuyển từ '{g.Key}' vượt tồn kho hiện tại ({avail:0.##})!", "ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidQty");
        }

        var oldLines = mo.Lines.Where(l => l.ProductId == prod.Id).ToList();
        if (oldLines.Count > 0)
        {
            db.InvMoveOrdLines.RemoveRange(oldLines);
            foreach (var ol in oldLines) mo.Lines.Remove(ol);
        }

        var now = DateTime.Now;
        foreach (var r in rows)
        {
            var val = Math.Round(r.Qty * prod.CostPrice, 2);
            mo.Lines.Add(new InvMoveOrdLine
            {
                MoveOrdId = mo.Id,
                ProductId = prod.Id,
                InvCodeOut = r.InvCodeOut.Trim(),
                InvCodeIn = r.InvCodeIn.Trim(),
                Qty = r.Qty,
                UpMove = prod.CostPrice,
                ValMove = val,
                VatRate = 0m,
                ValVat = 0m,
                ValAfterVat = val,
                UnitCode = prod.Uom,
                StatusDtl = "PENDING",
                FlagLot = prod.FlagLot,
                FlagSerial = prod.FlagSerial,
                LogLuAt = now,
                LogLuBy = actor
            });
        }
        mo.UpdatedAt = now; mo.UpdatedBy = actor; mo.LogLuAt = now; mo.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã chọn {rows.Count} cặp vị trí xuất/nhập (tổng {rows.Sum(x => x.Qty):0.##} {prod.Uom}) cho {prod.Code}.");
    }
}
