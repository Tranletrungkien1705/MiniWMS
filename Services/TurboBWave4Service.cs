using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// SERVICE LAYER — TURBO-B WAVE 4 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class ChangePasswordReq
{
    public string UserCode { get; set; } = "";
    public string PassNew { get; set; } = "";
    public string ConfPass { get; set; } = "";
}

public sealed class ChangePasswordCheckOldReq
{
    public string UserCode { get; set; } = "";
    public string PassOld { get; set; } = "";
    public string PassNew { get; set; } = "";
    public string ConfPass { get; set; } = "";
}

public sealed class SysUserPartialUpdateReq
{
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNo { get; set; }
    public string? Mst { get; set; }
    public string? NetworkId { get; set; }
    public string? OrganCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? Position { get; set; }
    public string? FlagDlAdmin { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagNntAdmin { get; set; }
    public bool? FlagActive { get; set; }
}

public sealed class StopServiceReq
{
    public string? UserCode { get; set; }
    public string? NetworkId { get; set; }
    public string? Mst { get; set; }
    public string ReasonCode { get; set; } = "";
    public string? OtherReasonDetail { get; set; }
    public string? Remark { get; set; }
}

public sealed class VnPayReturnReq
{
    public string? OrderCode { get; set; }
    public string? vnp_TxnRef { get; set; }
    public string? vnp_ResponseCode { get; set; }
    public string? vnp_TransactionNo { get; set; }
    public string? vnp_Amount { get; set; }
    public string? vnp_BankCode { get; set; }
    public string? vnp_BankTranNo { get; set; }
    public string? vnp_CardType { get; set; }
    public string? vnp_OrderInfo { get; set; }
    public string? vnp_PayDate { get; set; }
    public string? vnp_TmnCode { get; set; }
    public string? vnp_TransactionStatus { get; set; }
    public string? vnp_SecureHash { get; set; }
    public string? NetworkId { get; set; }
    public string? Mst { get; set; }
    public string? OrgName { get; set; }
}

public sealed class VnPayReturnResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public OsInosOrder? Order { get; set; }
    public MstNetwork? Network { get; set; }
    public List<OsInosOrgLicense> Licenses { get; set; } = [];
}

public sealed class GenNetworkStatusResult
{
    public bool Ready { get; set; }
    public string GenStatus { get; set; } = "PENDING";
    public string? OrderCode { get; set; }
    public string? NetworkId { get; set; }
    public string? RedirectUrl { get; set; }
    public string? Detail { get; set; }
    public MstNetwork? Network { get; set; }
}

public sealed class CreateLicenseOrderItemReq
{
    public string PackageId { get; set; } = "";
    public int Qty { get; set; } = 1;
}

public sealed class CreateLicenseOrderReq
{
    public string? InosOrgId { get; set; }
    public string? DlCode { get; set; }
    public string? DiscountCode { get; set; }
    public string PaymentType { get; set; } = "0"; // 0=VNPay, 1=Tiền mặt, 2=Bank
    public string? Remark { get; set; }
    public bool AutoApprove { get; set; }
    public List<CreateLicenseOrderItemReq> Items { get; set; } = [];
}

public sealed class OrgLicensePartialUpdateReq
{
    public DateTime? EndDate { get; set; }
    public string? LicStatus { get; set; }
    public string? InosOrgId { get; set; }
}

public sealed class InvFInventoryInFGDtlItemReq
{
    public string PartCode { get; set; } = "";
    public string? PartName { get; set; }
    public decimal Qty { get; set; }
    public DateTime? ProductionDate { get; set; }
    public string? IF_InvInFGStatusDtl { get; set; }
}

public sealed class InvFInventoryInFGUpdateReq
{
    public string? FormInType { get; set; }
    public string? InvInType { get; set; }
    public string? DLCode { get; set; }
    public string? MST { get; set; }
    public string? InvCode { get; set; }
    public string? PMType { get; set; }
    public string? IF_InvInFGStatus { get; set; }
    public string? Remark { get; set; }
    public List<InvFInventoryInFGDtlItemReq>? Details { get; set; }
}

public interface ITurboBWave4Service
{
    // Sys_User (Màn 1, 2, 3)
    Task<List<SysUser>> GetSysUsersAsync();
    Task<SysUser?> GetSysUserAsync(string userCode);
    Task<SysUser> ChangePasswordAsync(ChangePasswordReq req, string actor);
    Task<SysUser> ChangePasswordCheckOldAsync(ChangePasswordCheckOldReq req, string actor);
    Task<SysUser> UpdateSysUserPartialAsync(string userCode, SysUserPartialUpdateReq req, string actor);
    Task<List<SysStopServiceRequest>> GetStopServiceRequestsAsync();
    Task<SysStopServiceRequest> CreateStopServiceAsync(StopServiceReq req, string actor);

    // Register (Màn 4, 5)
    Task<List<MstNetwork>> GetNetworksAsync();
    Task<MstNetwork?> GetNetworkAsync(string networkId);
    Task<VnPayReturnResult> ProcessRegisterVnPayReturnAsync(VnPayReturnReq req, string actor, IEnumerable<KeyValuePair<string, string?>> query);
    Task<GenNetworkStatusResult> CheckRegisterOrderAndGenNetworkAsync(string? orderCode, string? networkId, string actor);

    // License (Màn 6, 7)
    Task<List<OsInosPackage>> GetPackagesAsync();
    Task<OsInosDiscountCode> ValidateDiscountCodeAsync(string discountCode, string? dlCode);
    Task<OsInosOrder> CreateLicenseOrderAsync(CreateLicenseOrderReq req, string actor);
    Task<OsInosOrder?> GetOrderAsync(string orderCode);
    Task<List<OsInosOrder>> GetOrdersAsync();
    Task<VnPayReturnResult> ProcessLicenseVnPayReturnAsync(VnPayReturnReq req, string actor, IEnumerable<KeyValuePair<string, string?>> query);
    Task<GenNetworkStatusResult> CheckLicenseOrderAndActivateAsync(string? orderCode, string actor);
    Task<List<OsInosOrgLicense>> GetOrgLicensesAsync();
    Task<OsInosOrgLicense> UpdateOrgLicensePartialAsync(string licenseKey, OrgLicensePartialUpdateReq req, string actor);

    // InvF_InventoryInFG (Màn 11, 12)
    Task<List<InvFInventoryInFG>> GetInventoryInFGsAsync(string? q = null);
    Task<InvFInventoryInFG?> GetInventoryInFGAsync(string ifInvInFgNo);
    Task<List<InvFInventoryInFGInstSerial>> GetSerialsAsync(string ifInvInFgNo, string? partCode = null);
    Task<InvFInventoryInFGInstSerial> AddSerialAsync(InvFInventoryInFGInstSerial input, string actor);
    Task<InvFInventoryInFG> UpdateInventoryInFGPartialAsync(string ifInvInFgNo, InvFInventoryInFGUpdateReq req, string actor);
}

public class TurboBWave4Service(AppDbContext db) : ITurboBWave4Service
{
    private static readonly Dictionary<string, string> StopReasons = new(StringComparer.Ordinal)
    {
        ["1"] = "Đường truyền mạng không đảm bảo",
        ["2"] = "Thời gian giao dịch quá lâu",
        ["3"] = "Dịch vụ không đáp ứng được yêu cầu",
        ["4"] = "Lý do khác"
    };

    public Task<List<SysUser>> GetSysUsersAsync()
        => db.SysUsers.AsNoTracking().OrderBy(u => u.UserCode).ToListAsync();

    public Task<SysUser?> GetSysUserAsync(string userCode)
    {
        var code = userCode?.Trim() ?? "";
        return db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == code);
    }

    public async Task<SysUser> ChangePasswordAsync(ChangePasswordReq req, string actor)
    {
        var userCode = req.UserCode?.Trim() ?? "";
        if (string.IsNullOrEmpty(userCode))
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_Update_InvalidUserCode, "Mã người dùng trống!");

        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == userCode)
            ?? throw new SkycicBizException(Wave4ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, $"Mã người dùng '{userCode}' không có trong hệ thống!");

        var passNew = req.PassNew?.Trim() ?? "";
        var confPass = req.ConfPass?.Trim() ?? "";
        if (string.IsNullOrEmpty(passNew) || passNew.Length < 6)
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordNew, "Mật khẩu mới phải từ 6 ký tự trở lên!");
        if (!string.Equals(passNew, confPass, StringComparison.Ordinal))
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordNew, "Nhập lại mật khẩu mới không đúng!");

        user.UserPassword = TurboBWave4Seeder.HashPassword(passNew);
        user.LogLuAt = DateTime.UtcNow;
        user.LogLuBy = actor;
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<SysUser> ChangePasswordCheckOldAsync(ChangePasswordCheckOldReq req, string actor)
    {
        var userCode = req.UserCode?.Trim() ?? "";
        if (string.IsNullOrEmpty(userCode))
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_Update_InvalidUserCode, "Mã người dùng trống!");

        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == userCode)
            ?? throw new SkycicBizException(Wave4ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, $"Mã người dùng '{userCode}' không có trong hệ thống!");

        var passOld = req.PassOld?.Trim() ?? "";
        var hashedOld = string.IsNullOrEmpty(passOld) ? "" : TurboBWave4Seeder.HashPassword(passOld);
        if (string.IsNullOrEmpty(passOld) || !string.Equals(hashedOld, user.UserPassword, StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordOld, "Mật khẩu cũ không đúng!");

        var passNew = req.PassNew?.Trim() ?? "";
        var confPass = req.ConfPass?.Trim() ?? "";
        if (string.IsNullOrEmpty(passNew) || passNew.Length < 6)
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordNew, "Mật khẩu mới phải từ 6 ký tự trở lên!");
        if (!string.Equals(passNew, confPass, StringComparison.Ordinal))
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordNew, "Nhập lại mật khẩu mới không đúng!");

        user.UserPassword = TurboBWave4Seeder.HashPassword(passNew);
        user.LogLuAt = DateTime.UtcNow;
        user.LogLuBy = actor;
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<SysUser> UpdateSysUserPartialAsync(string userCode, SysUserPartialUpdateReq req, string actor)
    {
        var code = userCode?.Trim() ?? "";
        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == code)
            ?? throw new SkycicBizException(Wave4ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, $"Không tìm thấy người dùng '{code}'.");

        if (req.UserName != null) user.UserName = req.UserName.Trim();
        if (req.Email != null) user.Email = req.Email.Trim();
        if (req.PhoneNo != null) user.PhoneNo = req.PhoneNo.Trim();
        if (req.Mst != null) user.Mst = req.Mst.Trim();
        if (req.NetworkId != null) user.NetworkId = req.NetworkId.Trim();
        if (req.OrganCode != null) user.OrganCode = req.OrganCode.Trim();
        if (req.DepartmentCode != null) user.DepartmentCode = req.DepartmentCode.Trim();
        if (req.Position != null) user.Position = req.Position.Trim();
        if (req.FlagDlAdmin != null) user.FlagDlAdmin = req.FlagDlAdmin.Trim();
        if (req.FlagSysAdmin != null) user.FlagSysAdmin = req.FlagSysAdmin.Trim();
        if (req.FlagNntAdmin != null) user.FlagNntAdmin = req.FlagNntAdmin.Trim();
        if (req.FlagActive == true && !user.FlagActive && !await WmsActorAuth.HasRoleAsync(db, user))
            throw new SkycicBizException(Wave4ErrorCodes.Sys_User_Update_InvalidUserCode, WmsActorAuth.ChooseRoleMessage);
        if (req.FlagActive.HasValue) user.FlagActive = req.FlagActive.Value;
        user.LogLuAt = DateTime.UtcNow;
        user.LogLuBy = actor;
        await db.SaveChangesAsync();
        return user;
    }

    public Task<List<SysStopServiceRequest>> GetStopServiceRequestsAsync()
        => db.SysStopServiceRequests.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync();

    public async Task<SysStopServiceRequest> CreateStopServiceAsync(StopServiceReq req, string actor)
    {
        var reasonCode = req.ReasonCode?.Trim() ?? "";
        if (!StopReasons.TryGetValue(reasonCode, out var reasonText))
            throw new SkycicBizException(Wave4ErrorCodes.Mst_NNT_UpdServiceStop_InvalidServiceStopStatus, "Vui lòng chọn lý do ngừng dịch vụ hợp lệ (1-4).");

        var otherDetail = req.OtherReasonDetail?.Trim();
        if (reasonCode == "4" && string.IsNullOrWhiteSpace(otherDetail))
            throw new SkycicBizException(Wave4ErrorCodes.Mst_NNT_UpdServiceStop_InvalidServiceStopStatus, "Vui lòng nhập nội dung chi tiết khi chọn Lý do khác.");

        var item = new SysStopServiceRequest
        {
            UserCode = string.IsNullOrWhiteSpace(req.UserCode) ? actor : req.UserCode.Trim(),
            NetworkId = string.IsNullOrWhiteSpace(req.NetworkId) ? "NET-HTC-01" : req.NetworkId.Trim(),
            Mst = string.IsNullOrWhiteSpace(req.Mst) ? "0100109106" : req.Mst.Trim(),
            ReasonCode = reasonCode,
            ReasonText = reasonText,
            OtherReasonDetail = reasonCode == "4" ? otherDetail : null,
            ReqStopDate = DateTime.UtcNow,
            ServiceStopStatus = "PENDING",
            Remark = req.Remark?.Trim(),
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor
        };
        db.SysStopServiceRequests.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public Task<List<MstNetwork>> GetNetworksAsync()
        => db.MstNetworks.AsNoTracking().OrderBy(x => x.NetworkId).ToListAsync();

    public Task<MstNetwork?> GetNetworkAsync(string networkId)
    {
        var id = networkId?.Trim() ?? "";
        return db.MstNetworks.FirstOrDefaultAsync(x => x.NetworkId == id);
    }

    public async Task<VnPayReturnResult> ProcessRegisterVnPayReturnAsync(VnPayReturnReq req, string actor, IEnumerable<KeyValuePair<string, string?>> query)
    {
        // Đường này mở ẩn danh: chỉ tin những trường vnp_* đã được VNPay ký.
        var rejected = VnPaySignature.Reject(query);
        if (rejected != null) return new VnPayReturnResult { Success = false, Message = rejected };

        var txnRef = req.vnp_TxnRef?.Trim();
        var order = string.IsNullOrEmpty(txnRef) ? null : await db.OsInosOrders.Include(o => o.Details)
            .FirstOrDefaultAsync(o => o.VnpTxnRef == txnRef || o.PaymentCode == txnRef);
        var orderCode = req.OrderCode?.Trim();
        if (order == null || (!string.IsNullOrEmpty(orderCode) && orderCode != order.OrderCode))
            return new VnPayReturnResult { Success = false, Message = "Không tìm thấy giao dịch đăng ký mạng." };
        if (!VnPaySignature.AmountMatches(req.vnp_Amount, order.TotalAmountActual))
            return new VnPayReturnResult { Success = false, Message = "Số tiền VNPay báo về không khớp đơn hàng." };

        // Hai lời gọi cùng lúc: cột Status là khóa chống ghi đè nên lời gọi sau bị từ chối khi lưu.
        if (order.Status != "PENDING")
        {
            var approved = order.Status == "APPROVED";
            return new VnPayReturnResult
            {
                Success = approved,
                Message = approved ? "Đơn hàng đã được ghi nhận thanh toán trước đó." : "Đơn hàng không còn chờ thanh toán.",
                Order = order,
                Network = await db.MstNetworks.FirstOrDefaultAsync(n => n.OrderCode == order.OrderCode)
            };
        }

        order.VnpResponseCode = req.vnp_ResponseCode ?? order.VnpResponseCode;
        order.VnpTransactionNo = req.vnp_TransactionNo ?? order.VnpTransactionNo;
        order.VnpTxnRef = txnRef ?? order.VnpTxnRef;
        order.VnpBankCode = req.vnp_BankCode ?? order.VnpBankCode;
        order.VnpBankTranNo = req.vnp_BankTranNo ?? order.VnpBankTranNo;
        order.VnpCardType = req.vnp_CardType ?? order.VnpCardType;
        order.VnpOrderInfo = req.vnp_OrderInfo ?? order.VnpOrderInfo;
        order.VnpPayDate = req.vnp_PayDate ?? order.VnpPayDate;
        order.VnpTmnCode = req.vnp_TmnCode ?? order.VnpTmnCode;
        order.VnpSecureHash = req.vnp_SecureHash ?? order.VnpSecureHash;
        order.LogLuAt = DateTime.UtcNow;
        order.LogLuBy = actor;

        var ok = VnPaySignature.IsPaid(req.vnp_ResponseCode, req.vnp_TransactionStatus);
        order.Status = ok ? "APPROVED" : "FAILED";
        if (ok) order.ApproveDTime = DateTime.UtcNow;
        order.PaymentStatusDesc = ok
            ? "Giao dịch được thực hiện thành công"
            : $"Giao dịch bị lỗi (Mã {req.vnp_ResponseCode})";
        await db.SaveChangesAsync();

        MstNetwork? net = null;
        if (!string.IsNullOrWhiteSpace(req.NetworkId))
        {
            var nid = req.NetworkId.Trim();
            net = await db.MstNetworks.FirstOrDefaultAsync(n => n.NetworkId == nid);
        }
        net ??= await db.MstNetworks.FirstOrDefaultAsync(n => n.OrderCode == order.OrderCode);

        return new VnPayReturnResult
        {
            Success = ok,
            Message = ok
                ? "Giao dịch được thực hiện thành công. Cảm ơn quý khách đã sử dụng dịch vụ"
                : "Giao dịch bị lỗi trong quá trình xử lý",
            Order = order,
            Network = net
        };
    }

    public async Task<GenNetworkStatusResult> CheckRegisterOrderAndGenNetworkAsync(string? orderCode, string? networkId, string actor)
    {
        OsInosOrder? order = null;
        if (!string.IsNullOrWhiteSpace(orderCode))
        {
            var oc = orderCode.Trim();
            order = await db.OsInosOrders.FirstOrDefaultAsync(o => o.OrderCode == oc);
        }
        else if (!string.IsNullOrWhiteSpace(networkId))
        {
            var nid = networkId.Trim();
            var existingNet = await db.MstNetworks.FirstOrDefaultAsync(n => n.NetworkId == nid);
            if (existingNet != null && !string.IsNullOrWhiteSpace(existingNet.OrderCode))
            {
                var oc = existingNet.OrderCode;
                order = await db.OsInosOrders.FirstOrDefaultAsync(o => o.OrderCode == oc);
            }
        }
        if (string.IsNullOrWhiteSpace(orderCode) && string.IsNullOrWhiteSpace(networkId))
            order = await db.OsInosOrders.OrderByDescending(o => o.Id).FirstOrDefaultAsync();

        if (order == null)
        {
            return new GenNetworkStatusResult
            {
                Ready = false,
                GenStatus = "FAILED",
                Detail = "Không tìm thấy đơn hàng đăng ký."
            };
        }

        if (!string.Equals(order.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            return new GenNetworkStatusResult
            {
                Ready = false,
                GenStatus = "PENDING",
                OrderCode = order.OrderCode,
                NetworkId = networkId
            };
        }

        MstNetwork? net = null;
        if (!string.IsNullOrWhiteSpace(networkId))
        {
            var nid = networkId.Trim();
            net = await db.MstNetworks.FirstOrDefaultAsync(n => n.NetworkId == nid);
        }
        net ??= await db.MstNetworks.FirstOrDefaultAsync(n => n.OrderCode == order.OrderCode);

        if (net == null)
        {
            var newNetId = string.IsNullOrWhiteSpace(networkId)
                ? $"NET-{DateTime.UtcNow:yyyyMMddHHmmss}"
                : networkId.Trim();
            net = new MstNetwork
            {
                NetworkId = newNetId,
                Mst = "0100109106",
                OrgName = "Tổ chức mới khởi tạo",
                OrderCode = order.OrderCode,
                FlagNetworkExist = true,
                GenStatus = "READY",
                FlagActive = true,
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            };
            db.MstNetworks.Add(net);
        }
        else
        {
            net.FlagNetworkExist = true;
            net.GenStatus = "READY";
            net.FlagActive = true;
            net.LogLuAt = DateTime.UtcNow;
            net.LogLuBy = actor;
        }
        await db.SaveChangesAsync();

        return new GenNetworkStatusResult
        {
            Ready = true,
            GenStatus = "READY",
            OrderCode = order.OrderCode,
            NetworkId = net.NetworkId,
            RedirectUrl = "/Sys_User/StopService",
            Network = net
        };
    }

    public Task<List<OsInosPackage>> GetPackagesAsync()
        => db.OsInosPackages.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.PackageCode).ToListAsync();

    public async Task<OsInosDiscountCode> ValidateDiscountCodeAsync(string discountCode, string? dlCode)
    {
        var code = discountCode?.Trim() ?? "";
        if (string.IsNullOrEmpty(code))
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá không được trống!");

        var dc = await db.OsInosDiscountCodes.FirstOrDefaultAsync(d => d.DiscountCode == code)
            ?? throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá không tồn tại!");

        if (!string.IsNullOrWhiteSpace(dlCode) && !string.IsNullOrWhiteSpace(dc.DlCode) &&
            !string.Equals(dc.DlCode, dlCode.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá không thuộc đại lý đã chọn!");

        if (!dc.Enabled || !dc.FlagActive)
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá đã bị vô hiệu hóa!");

        if (dc.RemainQty <= 0)
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá đã hết lượt sử dụng!");

        var today = DateTime.UtcNow.Date;
        if (today < dc.EffectDateFrom.Date)
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá chưa có hiệu lực sử dụng!");
        if (today > dc.EffectDateTo.Date)
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_GetDiscountCode, "Mã giảm giá đã hết hạn sử dụng!");

        return dc;
    }

    public async Task<OsInosOrder> CreateLicenseOrderAsync(CreateLicenseOrderReq req, string actor)
    {
        var selected = (req.Items ?? []).Where(i => !string.IsNullOrWhiteSpace(i.PackageId) && i.Qty > 0).ToList();
        if (selected.Count == 0)
            throw new SkycicBizException(Wave4ErrorCodes.Inos_OrderService_CreateOrder, "Chưa chọn gói License nào!");

        var details = new List<OsInosOrderDetail>();
        decimal totalCost = 0m;
        decimal discountableCost = 0m;

        foreach (var item in selected)
        {
            var pkgCode = item.PackageId.Trim();
            var pkg = await db.OsInosPackages.FirstOrDefaultAsync(p => p.PackageCode == pkgCode)
                ?? throw new SkycicBizException(Wave4ErrorCodes.OS_Inos_Package_Get, $"Không tìm thấy gói License '{pkgCode}'.");

            var amount = pkg.Price * item.Qty;
            totalCost += amount;
            if (pkg.IsDiscountable) discountableCost += amount;

            details.Add(new OsInosOrderDetail
            {
                PackageId = pkg.PackageCode,
                PackageName = pkg.Name,
                Qty = item.Qty,
                Price = pkg.Price,
                Amount = amount
            });
        }

        decimal discountVal = 0m;
        string? appliedDiscountCode = null;
        if (!string.IsNullOrWhiteSpace(req.DiscountCode))
        {
            var dc = await ValidateDiscountCodeAsync(req.DiscountCode, req.DlCode);
            appliedDiscountCode = dc.DiscountCode;
            discountVal = dc.DiscountType == "1"
                ? Math.Round(discountableCost * dc.DiscountAmount / 100m, 0)
                : Math.Min(discountableCost, dc.DiscountAmount);
            dc.RemainQty = Math.Max(0, dc.RemainQty - 1);
        }

        var actual = Math.Max(0m, totalCost - discountVal);
        var seq = await db.OsInosOrders.CountAsync() + 1;
        var orderCode = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var payCode = $"VNP{DateTime.UtcNow:yyyyMMddHHmmss}{seq:D2}";

        var order = new OsInosOrder
        {
            OrderCode = orderCode,
            InosOrgId = string.IsNullOrWhiteSpace(req.InosOrgId) ? TenantContext.DefaultOrgId.ToString("D") : req.InosOrgId.Trim(),
            DlCode = string.IsNullOrWhiteSpace(req.DlCode) ? "DL-VN-01" : req.DlCode.Trim(),
            DiscountCode = appliedDiscountCode,
            TotalCost = totalCost,
            DiscountVal = discountVal,
            TotalAmountActual = actual,
            PaymentType = string.IsNullOrWhiteSpace(req.PaymentType) ? "0" : req.PaymentType.Trim(),
            PaymentCode = payCode,
            VnpTxnRef = payCode,
            Status = req.AutoApprove ? "APPROVED" : "PENDING",
            PaymentStatusDesc = req.AutoApprove ? "Đã thanh toán & duyệt đơn" : "Chờ thanh toán",
            CreateDTime = DateTime.UtcNow,
            ApproveDTime = req.AutoApprove ? DateTime.UtcNow : null,
            CreateUserId = actor,
            Remark = req.Remark?.Trim(),
            LogLuAt = DateTime.UtcNow,
            LogLuBy = actor,
            Details = details
        };
        db.OsInosOrders.Add(order);
        await db.SaveChangesAsync();

        if (req.AutoApprove)
            await IssueLicensesForOrderAsync(order, actor);

        return order;
    }

    private async Task<List<OsInosOrgLicense>> IssueLicensesForOrderAsync(OsInosOrder order, string actor)
    {
        var oc = order.OrderCode;
        var existing = await db.OsInosOrgLicenses.AsNoTracking().Where(l => l.OrderCode == oc).ToListAsync();
        if (existing.Count > 0) return existing;

        var details = order.Details.Count > 0
            ? order.Details
            : await db.OsInosOrderDetails.AsNoTracking().Where(d => d.OsInosOrderId == order.Id).ToListAsync();

        var created = new List<OsInosOrgLicense>();
        var idx = 1;
        foreach (var d in details)
        {
            var lic = new OsInosOrgLicense
            {
                LicenseKey = $"LIC-{order.OrderCode}-{idx++:D2}",
                InosOrgId = order.InosOrgId,
                PackageId = d.PackageId,
                OrderCode = order.OrderCode,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddYears(1),
                LicStatus = "ACTIVE",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = actor
            };
            db.OsInosOrgLicenses.Add(lic);
            created.Add(lic);
        }
        await db.SaveChangesAsync();
        return created;
    }

    public Task<OsInosOrder?> GetOrderAsync(string orderCode)
    {
        var oc = orderCode?.Trim() ?? "";
        return db.OsInosOrders.Include(o => o.Details).FirstOrDefaultAsync(o => o.OrderCode == oc);
    }

    public Task<List<OsInosOrder>> GetOrdersAsync()
        => db.OsInosOrders.AsNoTracking().Include(o => o.Details).OrderByDescending(o => o.Id).ToListAsync();

    public async Task<VnPayReturnResult> ProcessLicenseVnPayReturnAsync(VnPayReturnReq req, string actor, IEnumerable<KeyValuePair<string, string?>> query)
    {
        var res = await ProcessRegisterVnPayReturnAsync(req, actor, query);
        if (res.Order != null && string.Equals(res.Order.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
            res.Licenses = await IssueLicensesForOrderAsync(res.Order, actor);
        return res;
    }

    public async Task<GenNetworkStatusResult> CheckLicenseOrderAndActivateAsync(string? orderCode, string actor)
    {
        OsInosOrder? order = null;
        if (!string.IsNullOrWhiteSpace(orderCode))
        {
            var oc = orderCode.Trim();
            order = await db.OsInosOrders.Include(o => o.Details).FirstOrDefaultAsync(o => o.OrderCode == oc);
        }
        if (string.IsNullOrWhiteSpace(orderCode))
            order = await db.OsInosOrders.Include(o => o.Details).OrderByDescending(o => o.Id).FirstOrDefaultAsync();

        if (order == null)
        {
            return new GenNetworkStatusResult
            {
                Ready = false,
                GenStatus = "FAILED",
                Detail = "Không tìm thấy đơn hàng mua License."
            };
        }

        if (!string.Equals(order.Status, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            return new GenNetworkStatusResult
            {
                Ready = false,
                GenStatus = "PENDING",
                OrderCode = order.OrderCode
            };
        }

        await IssueLicensesForOrderAsync(order, actor);
        return new GenNetworkStatusResult
        {
            Ready = true,
            GenStatus = "APPROVED",
            OrderCode = order.OrderCode,
            RedirectUrl = "/License/ShowPopupLicense"
        };
    }

    public Task<List<OsInosOrgLicense>> GetOrgLicensesAsync()
        => db.OsInosOrgLicenses.AsNoTracking().OrderByDescending(l => l.Id).ToListAsync();

    public async Task<OsInosOrgLicense> UpdateOrgLicensePartialAsync(string licenseKey, OrgLicensePartialUpdateReq req, string actor)
    {
        var key = licenseKey?.Trim() ?? "";
        var lic = await db.OsInosOrgLicenses.FirstOrDefaultAsync(l => l.LicenseKey == key)
            ?? throw new SkycicBizException(Wave4ErrorCodes.OS_Inos_OrgLicense_GetAndSave, $"Không tìm thấy License '{key}'.");

        if (req.EndDate.HasValue) lic.EndDate = req.EndDate.Value;
        if (req.LicStatus != null) lic.LicStatus = req.LicStatus.Trim();
        if (req.InosOrgId != null) lic.InosOrgId = req.InosOrgId.Trim();
        lic.LogLuAt = DateTime.UtcNow;
        lic.LogLuBy = actor;
        await db.SaveChangesAsync();
        return lic;
    }

    public async Task<List<InvFInventoryInFG>> GetInventoryInFGsAsync(string? q = null)
    {
        var query = db.InvFInventoryInFGs
            .Include(x => x.Details)
            .Include(x => x.Serials)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var p = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.IF_InvInFGNo, p) ||
                                     EF.Functions.Like(x.InvCode, p) ||
                                     (x.Remark != null && EF.Functions.Like(x.Remark, p)));
        }
        return await query.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync();
    }

    public Task<InvFInventoryInFG?> GetInventoryInFGAsync(string ifInvInFgNo)
    {
        var no = ifInvInFgNo?.Trim() ?? "";
        return db.InvFInventoryInFGs
            .Include(x => x.Details)
            .Include(x => x.Serials)
            .FirstOrDefaultAsync(x => x.IF_InvInFGNo == no);
    }

    public async Task<List<InvFInventoryInFGInstSerial>> GetSerialsAsync(string ifInvInFgNo, string? partCode = null)
    {
        var no = ifInvInFgNo?.Trim() ?? "";
        var query = db.InvFInventoryInFGInstSerials.Where(s => s.IF_InvInFGNo == no);
        if (!string.IsNullOrWhiteSpace(partCode))
        {
            var pc = partCode.Trim();
            query = query.Where(s => s.PartCode == pc);
        }
        return await query.AsNoTracking().OrderBy(s => s.Id).ToListAsync();
    }

    public async Task<InvFInventoryInFGInstSerial> AddSerialAsync(InvFInventoryInFGInstSerial input, string actor)
    {
        var no = input.IF_InvInFGNo?.Trim() ?? "";
        var pc = input.PartCode?.Trim() ?? "";
        var ser = input.SerialNo?.Trim() ?? "";
        if (string.IsNullOrEmpty(no) || string.IsNullOrEmpty(pc) || string.IsNullOrEmpty(ser))
            throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFGInstSerial_Get, "Số phiếu, Mã sản phẩm và SerialNo không được trống.");

        var hdr = await db.InvFInventoryInFGs.FirstOrDefaultAsync(h => h.IF_InvInFGNo == no)
            ?? throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound, $"Không tìm thấy phiếu nhập thành phẩm '{no}'.");

        if (await db.InvFInventoryInFGInstSerials.AnyAsync(s => s.IF_InvInFGNo == no && s.PartCode == pc && s.SerialNo == ser))
            throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_Save, $"Serial '{ser}' đã tồn tại trên phiếu '{no}'.");

        var item = new InvFInventoryInFGInstSerial
        {
            InvFInventoryInFGId = hdr.Id,
            IF_InvInFGNo = no,
            PartCode = pc,
            SerialNo = ser,
            IF_InvInFGISStatus = string.IsNullOrWhiteSpace(input.IF_InvInFGISStatus) ? "OPEN" : input.IF_InvInFGISStatus.Trim(),
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = actor
        };
        db.InvFInventoryInFGInstSerials.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public async Task<InvFInventoryInFG> UpdateInventoryInFGPartialAsync(string ifInvInFgNo, InvFInventoryInFGUpdateReq req, string actor)
    {
        var no = ifInvInFgNo?.Trim() ?? "";
        if (string.IsNullOrEmpty(no))
            throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvalidIF_InvInFGNo, "Số phiếu nhập thành phẩm không hợp lệ.");

        var doc = await db.InvFInventoryInFGs.Include(x => x.Details).FirstOrDefaultAsync(x => x.IF_InvInFGNo == no)
            ?? throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound, $"Không tìm thấy phiếu nhập kho thành phẩm '{no}'.");

        if (!string.Equals(doc.IF_InvInFGStatus, "PENDING", StringComparison.OrdinalIgnoreCase))
            throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvalidStatus, $"Phiếu '{no}' đang ở trạng thái {doc.IF_InvInFGStatus}, không thể chỉnh sửa.");

        // Partial update anti-wipe: chỉ ghi đè khi trường khác null
        if (req.FormInType != null) doc.FormInType = req.FormInType.Trim();
        if (req.InvInType != null) doc.InvInType = req.InvInType.Trim();
        if (req.DLCode != null) doc.DLCode = req.DLCode.Trim();
        if (req.MST != null) doc.MST = req.MST.Trim();
        if (req.InvCode != null) doc.InvCode = req.InvCode.Trim();
        if (req.PMType != null) doc.PMType = req.PMType.Trim();
        if (req.Remark != null) doc.Remark = req.Remark.Trim();
        if (req.IF_InvInFGStatus != null)
        {
            var nextStatus = req.IF_InvInFGStatus.Trim().ToUpperInvariant();
            doc.IF_InvInFGStatus = nextStatus;
            if (nextStatus == "APPROVE")
            {
                doc.ApprDTimeUTC = DateTime.UtcNow;
                doc.ApprBy = actor;
            }
        }

        if (req.Details != null)
        {
            if (req.Details.Count == 0)
                throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound, "Danh sách sản phẩm của phiếu nhập thành phẩm không được trống.");

            foreach (var d in req.Details)
            {
                if (string.IsNullOrWhiteSpace(d.PartCode) || d.Qty <= 0)
                    throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid, $"Số lượng của '{d.PartCode}' phải là số dương (> 0)!");
            }

            db.InvFInventoryInFGDtls.RemoveRange(doc.Details);
            doc.Details.Clear();
            foreach (var d in req.Details)
            {
                var pc = d.PartCode.Trim();
                var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pc || p.ProductCodeUser == pc);
                doc.Details.Add(new InvFInventoryInFGDtl
                {
                    InvFInventoryInFGId = doc.Id,
                    IF_InvInFGNo = doc.IF_InvInFGNo,
                    PartCode = pc,
                    PartName = d.PartName ?? prod?.Name ?? pc,
                    PartNameFS = prod?.Name ?? d.PartName ?? pc,
                    Qty = d.Qty,
                    ProductionDate = d.ProductionDate,
                    IF_InvInFGStatusDtl = string.IsNullOrWhiteSpace(d.IF_InvInFGStatusDtl) ? doc.IF_InvInFGStatus : d.IF_InvInFGStatusDtl.Trim(),
                    FormInType = doc.FormInType,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = actor
                });
            }
        }

        doc.LUDTimeUTC = DateTime.UtcNow;
        doc.LUBy = actor;
        doc.LogLUDTimeUTC = DateTime.UtcNow;
        doc.LogLUBy = actor;
        await db.SaveChangesAsync();
        return doc;
    }
}
