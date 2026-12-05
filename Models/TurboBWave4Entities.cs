using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 4 — ENTITIES PORT 1:1 TỪ SKYCIC.INVENTORY (DEV/V10)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Hằng số mã lỗi chuẩn lấy trực tiếp từ <c>Error.Inventory.Biz.ALL.V10.cs</c> / <c>Error.idN.Inventory.cs</c>
/// (2020.3.Skycic.Inventory — tuyệt đối không tự bịa mã lỗi).
/// </summary>
public static class Wave4ErrorCodes
{
    public const string Sys_User_CheckDB_UserCodeNotFound = "ErridnInventory.Sys_User_CheckDB_UserCodeNotFound";
    public const string Sys_User_ChangePassword = "ErridnInventory.Sys_User_ChangePassword";
    public const string Sys_User_ChangePassword_InvalidPasswordOld = "ErridnInventory.Sys_User_ChangePassword_InvalidPasswordOld";
    public const string Sys_User_ChangePassword_InvalidPasswordNew = "ErridnInventory.Sys_User_ChangePassword_InvalidPasswordNew";
    public const string Sys_User_Update_InvalidUserCode = "ErridnInventory.Sys_User_Update_InvalidUserCode";
    public const string Sys_User_Update_InvalidUserPassword = "ErridnInventory.Sys_User_Update_InvalidUserPassword";

    public const string Mst_NNT_UpdServiceStop = "ErridnInventory.Mst_NNT_UpdServiceStop";
    public const string Mst_NNT_UpdServiceStop_InvalidServiceStopStatus = "ErridnInventory.Mst_NNT_UpdServiceStop_InvalidServiceStopStatus";

    public const string OS_Inos_Package_Get = "ErridnInventory.OS_Inos_Package_Get";
    public const string Inos_OrderService_CreateOrder = "ErridnInventory.Inos_OrderService_CreateOrder";
    public const string Inos_OrderService_CheckOrderStatus = "ErridnInventory.Inos_OrderService_CheckOrderStatus";
    public const string Inos_OrderService_GetDiscountCode = "ErridnInventory.Inos_OrderService_GetDiscountCode";
    public const string OS_Inos_OrgLicense_GetAndSave = "ErridnInventory.OS_Inos_OrgLicense_GetAndSave";
    public const string OS_Inos_Org_Create = "ErridnInventory.OS_Inos_Org_Create";

    public const string InvF_InventoryInFG_CheckDB_InvInFGNoNotFound = "ErroriNOSInBrand.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound";
    public const string InvF_InventoryInFG_Save = "ErroriNOSInBrand.InvF_InventoryInFG_Save";
    public const string InvF_InventoryInFG_Save_InvalidIF_InvInFGNo = "ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidIF_InvInFGNo";
    public const string InvF_InventoryInFG_Save_InvalidStatus = "ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidStatus";
    public const string InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound = "ErroriNOSInBrand.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound";
    public const string InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid = "ErroriNOSInBrand.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid";
    public const string InvF_InventoryInFGInstSerial_Get = "ErroriNOSInBrand.InvF_InventoryInFGInstSerial_Get";
}

/// <summary>
/// Mở rộng đầy đủ cột <c>Sys_User</c> (2020.3.Skycic.Inventory) phục vụ Wave 4
/// (<c>ShowPopupChangePassword.cshtml</c>, <c>ShowPopupChangePasswordCheckOld.cshtml</c>, <c>StopService.cshtml</c>).
/// </summary>
public partial class SysUser
{
    public string? UserPassword { get; set; }                     // UserPassword: Mật khẩu băm SHA256
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string? OrganCode { get; set; }                        // OrganCode: Mã cơ quan/chi nhánh
    public string? DepartmentCode { get; set; }                   // DepartmentCode: Mã phòng ban
    public string? Position { get; set; }                         // Position: Chức vụ
    public string? VerificationCode { get; set; }                 // VerificationCode: Mã xác thực
    public string? Avatar { get; set; }                           // Avatar: Ảnh đại diện
    public string? Uuid { get; set; }                             // UUID: Định danh duy nhất
    public string? FlagDlAdmin { get; set; }                      // FlagDLAdmin: Cờ quản trị đại lý
    public string? FlagSysAdmin { get; set; }                     // FlagSysAdmin: Cờ quản trị hệ thống
    public string? FlagNntAdmin { get; set; }                     // FlagNNTAdmin: Cờ quản trị đơn vị
    public string? SysOrgId { get; set; }                         // OrgID nguồn Inos
    public string? CustomerCodeSys { get; set; }                  // CustomerCodeSys: Mã KH hệ thống
    public string? CustomerCode { get; set; }                     // CustomerCode: Mã KH
    public string? CustomerName { get; set; }                     // CustomerName: Tên KH
    public string? AcId { get; set; }                             // ACId: Mã tài khoản Inos
    public string? AcAvatar { get; set; }                         // ACAvatar: Ảnh đại diện Inos
    public string? AcEmail { get; set; }                          // ACEmail: Email Inos
    public string? AcLanguage { get; set; }                       // ACLanguage: Ngôn ngữ Inos
    public string? AcName { get; set; }                           // ACName: Tên hiển thị Inos
    public string? AcPhone { get; set; }                          // ACPhone: Số ĐT Inos
    public string? AcTimeZone { get; set; }                       // ACTimeZone: Múi giờ Inos
}

/// <summary>
/// Yêu cầu ngừng sử dụng dịch vụ — port 1:1 <c>Views/Sys_User/StopService.cshtml</c> (<c>Mst_NNT_UpdServiceStop</c>).
/// </summary>
public class SysStopServiceRequest : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string? Mst { get; set; }                              // MST: Mã số thuế đơn vị
    public string UserCode { get; set; } = "";                    // UserCode: Người gửi yêu cầu
    public string ReasonCode { get; set; } = "";                  // Lý do (1..4; 4 = Lý do khác)
    public string ReasonText { get; set; } = "";                  // Tên lý do ngừng dịch vụ
    public string? OtherReasonDetail { get; set; }                // Chi tiết lý do khác (bắt buộc khi ReasonCode == "4")
    public DateTime ReqStopDate { get; set; } = DateTime.UtcNow;  // Ngày yêu cầu ngừng dịch vụ
    public string ServiceStopStatus { get; set; } = "PENDING";    // Trạng thái: PENDING / APPROVED / CANCELLED
    public string? Remark { get; set; }                           // Ghi chú xử lý
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                          // LogLUBy
}

/// <summary>
/// Mạng/Tenant khởi tạo sau đăng ký &amp; thanh toán — port 1:1 <c>MstSv_Mst_Network</c> + <c>OS_Inos_Org</c>
/// (<c>Views/Register/ShowPopupGenNetwork.cshtml</c>, <c>Views/Register/VnPayReturn.cshtml</c>).
/// </summary>
public class MstNetwork : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string NetworkId { get; set; } = "";                   // NetworkID: Mã mạng (khóa)
    public string? NetworkName { get; set; }                      // NetworkName: Tên mạng
    public string? GroupNetworkID { get; set; }                   // GroupNetworkID: Mã nhóm mạng
    public string? CoreAddr { get; set; }                         // CoreAddr: Địa chỉ máy chủ Core
    public string? PingAddr { get; set; }                         // PingAddr: Địa chỉ Ping kiểm tra
    public string? XSysAddr { get; set; }                         // XSysAddr: Địa chỉ XSys
    public string? WSUrlAddr { get; set; }                        // WSUrlAddr: URL WebService
    public string? DBUrlAddr { get; set; }                        // DBUrlAddr: URL Database
    public string Mst { get; set; } = "";                         // MST: Mã số thuế
    public string? OrgIDSln { get; set; }                         // OrgIDSln: Mã tổ chức giải pháp
    public string OrgName { get; set; } = "";                     // Name: Tên tổ chức/doanh nghiệp
    public string? OrderCode { get; set; }                        // Mã đơn hàng kích hoạt mạng
    public string? PackageId { get; set; }                        // Gói dịch vụ đăng ký
    public string? BizType { get; set; }                          // BizType: Loại hình kinh doanh
    public string? BizField { get; set; }                         // BizField: Lĩnh vực kinh doanh
    public string? OrgSize { get; set; }                          // OrgSize: Quy mô
    public string? ContactName { get; set; }                      // ContactName: Người liên hệ
    public string? Email { get; set; }                            // Email: Email liên hệ
    public string? PhoneNo { get; set; }                          // PhoneNo: Điện thoại
    public bool FlagNetworkExist { get; set; }                    // FlagNetworkExist: Đã khởi tạo mạng chưa
    public string GenStatus { get; set; } = "PENDING";            // Trạng thái gen network: PENDING / GENERATING / READY / FAILED
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                          // LogLUBy
}

/// <summary>
/// Gói dịch vụ License Inos — port 1:1 <c>OS_Inos_Package</c>
/// (<c>Views/License/ShowPopupLicense.cshtml</c>).
/// </summary>
public class OsInosPackage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string PackageCode { get; set; } = "";                 // Id (nguồn): Mã gói license
    public string Name { get; set; } = "";                        // Name: Tên gói license
    public string? LicenseType { get; set; }                      // LicenseType: Loại license (MAIN / ADDON / USER)
    public string? Subscription { get; set; }                     // Subscription: Chu kỳ gói (1Y / 2Y / MONTH)
    public decimal Price { get; set; }                            // Price: Đơn giá (VND)
    public string? ImageUrl { get; set; }                         // ImageUrl
    public string? IntroUrl { get; set; }                         // IntroUrl
    public string? Description { get; set; }                      // Description: Mô tả ngắn
    public string? Detail { get; set; }                           // Detail: Mô tả chi tiết
    public bool FlagActive { get; set; } = true;                  // FlagActive: Đang mở bán
    public bool IsDiscountable { get; set; } = true;              // IsDiscountable: Cho phép áp mã giảm giá
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                          // LogLUBy
}

/// <summary>
/// Mã giảm giá đại lý — phục vụ <c>OS_Inos_OrderService_GetDiscountCode</c>
/// (<c>Views/License/ShowPopupLicense.cshtml</c>).
/// </summary>
public class OsInosDiscountCode : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID
    public string DiscountCode { get; set; } = "";                // DiscountCode: Mã giảm giá
    public string? DlCode { get; set; }                           // DLCode: Mã đại lý áp dụng (vd: idocNet)
    public string DiscountType { get; set; } = "1";               // DiscountType: 1 = %, 2 = Số tiền cố định (Dispose)
    public decimal DiscountAmount { get; set; }                   // DiscountAmount: Giá trị giảm (% hoặc VND)
    public int RemainQty { get; set; } = 100;                     // RemainQty: Lượt dùng còn lại
    public DateTime EffectDateFrom { get; set; }                  // EffectDateFrom: Ngày hiệu lực từ
    public DateTime EffectDateTo { get; set; }                    // EffectDateTo: Ngày hết hiệu lực
    public bool Enabled { get; set; } = true;                     // Enabled: Đang bật
    public bool FlagActive { get; set; } = true;                  // FlagActive
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                          // LogLUBy
}

/// <summary>
/// Đơn hàng mua gói / License — port 1:1 <c>OS_Inos_Order</c> + VNPay Return
/// (<c>Views/License/ShowPopupLicense.cshtml</c>, <c>Views/Register/VnPayReturn.cshtml</c>, <c>Views/License/VnPayReturnLiceseAdd.cshtml</c>).
/// </summary>
public class OsInosOrder : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID
    public string OrderCode { get; set; } = "";                   // Id (nguồn): Mã đơn hàng Inos
    public string? InosOrgId { get; set; }                        // OrgId nguồn Inos
    public string? DlCode { get; set; }                           // DLCode: Mã đại lý
    public string? DiscountCode { get; set; }                     // DiscountCode: Mã giảm giá áp dụng
    public decimal TotalCost { get; set; }                        // TotalCost: Tổng tiền tạm tính
    public decimal DiscountVal { get; set; }                      // Số tiền giảm giá
    public decimal TotalAmountActual { get; set; }                // Tổng tiền thanh toán thực tế
    public string PaymentType { get; set; } = "0";                // 0=VNPay, 1=Tiền mặt, 2=Ngân hàng
    public string? PaymentCode { get; set; }                      // PaymentCode: Mã tham chiếu thanh toán (vnp_TxnRef)
    public string? PaymentStatusDesc { get; set; }                // PaymentStatusDesc: Mô tả trạng thái thanh toán
    public string Status { get; set; } = "PENDING";               // Status: PENDING / APPROVED / FAILED
    public DateTime CreateDTime { get; set; } = DateTime.UtcNow;  // CreateDTime
    public DateTime? ApproveDTime { get; set; }                   // ApproveDTime
    public string? CreateUserId { get; set; }                     // CreateUserId
    public string? Remark { get; set; }                           // Remark
    public string? VnpResponseCode { get; set; }                  // vnp_ResponseCode
    public string? VnpTransactionNo { get; set; }                 // vnp_TransactionNo
    public string? VnpTxnRef { get; set; }                        // vnp_TxnRef
    public string? VnpBankCode { get; set; }                      // vnp_BankCode
    public string? VnpBankTranNo { get; set; }                    // vnp_BankTranNo
    public string? VnpCardType { get; set; }                      // vnp_CardType
    public string? VnpOrderInfo { get; set; }                     // vnp_OrderInfo
    public string? VnpPayDate { get; set; }                       // vnp_PayDate
    public string? VnpTmnCode { get; set; }                       // vnp_TmnCode
    public string? VnpSecureHash { get; set; }                    // vnp_SecureHash
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                          // LogLUBy

    public List<OsInosOrderDetail> Details { get; set; } = [];
}

/// <summary>Chi tiết gói trong đơn hàng License (<c>Inos_LicOrderDetail</c>).</summary>
public class OsInosOrderDetail : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int OsInosOrderId { get; set; }
    public string PackageId { get; set; } = "";
    public string? PackageName { get; set; }
    public int Qty { get; set; } = 1;
    public decimal Price { get; set; }
    public decimal Amount { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public OsInosOrder? Order { get; set; }
}

/// <summary>
/// License đã kích hoạt của đơn vị — port 1:1 <c>OS_Inos_OrgLicense</c>
/// (<c>Views/License/VnPayReturnLiceseAdd.cshtml</c>).
/// </summary>
public class OsInosOrgLicense : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID
    public string LicenseKey { get; set; } = "";                  // Id (nguồn): Mã license
    public string? InosOrgId { get; set; }                        // OrgID nguồn Inos
    public string PackageId { get; set; } = "";                   // PackageId: Mã gói license
    public string? OrderCode { get; set; }                        // Mã đơn hàng cấp license
    public DateTime StartDate { get; set; } = DateTime.UtcNow;    // StartDate: Ngày bắt đầu hiệu lực
    public DateTime EndDate { get; set; } = DateTime.UtcNow.AddYears(1); // EndDate: Ngày hết hạn
    public string LicStatus { get; set; } = "ACTIVE";             // LicStatus: ACTIVE / EXPIRED / SUSPENDED
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                          // LogLUBy
}

/// <summary>
/// Phiếu nhập kho thành phẩm — port 1:1 <c>InvF_InventoryInFG</c>
/// (<c>Views/InvF_InventoryInFG/Update.cshtml</c>).
/// </summary>
public class InvFInventoryInFG : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID
    public string IF_InvInFGNo { get; set; } = "";                // IF_InvInFGNo: Số phiếu nhập kho thành phẩm (khóa)
    public string? FormInType { get; set; }                       // FormInType: Hình thức nhập
    public string? InvInType { get; set; } = "FG";                // InvInType: Loại kho nhập (FG)
    public string? DLCode { get; set; }                           // DLCode: Mã đại lý
    public string? MST { get; set; }                              // MST: Mã số thuế đơn vị
    public string InvCode { get; set; } = "";                     // InvCode: Mã kho nhập thành phẩm
    public string? PMType { get; set; }                           // PMType: Nhóm sản phẩm
    public DateTime CreateDTimeUTC { get; set; } = DateTime.UtcNow; // CreateDTimeUTC: Thời gian tạo
    public string? CreateBy { get; set; }                         // CreateBy: Người tạo phiếu
    public DateTime? LUDTimeUTC { get; set; }                     // LUDTimeUTC: Thời gian sửa
    public string? LUBy { get; set; }                             // LUBy: Người sửa
    public DateTime? ApprDTimeUTC { get; set; }                   // ApprDTimeUTC: Thời gian duyệt
    public string? ApprBy { get; set; }                           // ApprBy: Người duyệt
    public string IF_InvInFGStatus { get; set; } = "PENDING";     // IF_InvInFGStatus: PENDING / APPROVE / CANCEL
    public string? Remark { get; set; }                           // Remark: Diễn giải
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối

    public List<InvFInventoryInFGDtl> Details { get; set; } = [];
    public List<InvFInventoryInFGInstSerial> Serials { get; set; } = [];
}

/// <summary>
/// Chi tiết hàng hóa phiếu nhập kho thành phẩm — port 1:1 <c>InvF_InventoryInFGDtl</c> + <c>InvF_InventoryInFGDtlUI</c>
/// (<c>Views/InvF_InventoryInFG/Update.cshtml</c>).
/// </summary>
public class InvFInventoryInFGDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int InvFInventoryInFGId { get; set; }
    public string IF_InvInFGNo { get; set; } = "";                // IF_InvInFGNo: Số phiếu nhập kho thành phẩm
    public string PartCode { get; set; } = "";                    // PartCode: Mã sản phẩm / thành phẩm
    public string? PartName { get; set; }                         // PartName: Tên sản phẩm
    public string? PartNameFS { get; set; }                       // PartNameFS: Tên sản phẩm đầy đủ
    public decimal Qty { get; set; }                              // Qty: Số lượng nhập
    public DateTime? ProductionDate { get; set; }                 // ProductionDate: Ngày sản xuất
    public string? IF_InvInFGStatusDtl { get; set; }              // IF_InvInFGStatusDtl: Trạng thái dòng chi tiết
    public string? FormInType { get; set; }                       // FormInType: Hình thức nhập
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                          // LogLUBy

    [System.Text.Json.Serialization.JsonIgnore]
    public InvFInventoryInFG? Header { get; set; }
}

/// <summary>
/// Danh sách Serial / BarCode phiếu nhập kho thành phẩm — port 1:1 <c>InvF_InventoryInFGInstSerial</c>
/// (<c>Views/InvF_InventoryInFG/ShowPopupSerial.cshtml</c>).
/// </summary>
public class InvFInventoryInFGInstSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int InvFInventoryInFGId { get; set; }
    public string IF_InvInFGNo { get; set; } = "";                // IF_InvInFGNo: Số phiếu nhập kho thành phẩm
    public string PartCode { get; set; } = "";                    // PartCode: Mã sản phẩm
    public string SerialNo { get; set; } = "";                    // SerialNo: Số Serial / Barcode InBrand
    public string? IF_InvInFGISStatus { get; set; } = "OPEN";     // IF_InvInFGISStatus: Trạng thái Serial
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                          // LogLUBy

    [System.Text.Json.Serialization.JsonIgnore]
    public InvFInventoryInFG? Header { get; set; }
}

public static class TurboBWave4ModelBuilder
{
    public static void Configure(ModelBuilder b, Guid orgId)
    {
        b.Entity<SysStopServiceRequest>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.ReqStopDate });
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstNetwork>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NetworkId }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<OsInosPackage>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PackageCode }).IsUnique();
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<OsInosDiscountCode>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DiscountCode }).IsUnique();
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<OsInosOrder>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderCode }).IsUnique();
            e.Property(x => x.TotalCost).HasPrecision(18, 2);
            e.Property(x => x.DiscountVal).HasPrecision(18, 2);
            e.Property(x => x.TotalAmountActual).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<OsInosOrderDetail>(e =>
        {
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.Order).WithMany(x => x.Details).HasForeignKey(x => x.OsInosOrderId);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<OsInosOrgLicense>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.LicenseKey }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<InvFInventoryInFG>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.IF_InvInFGNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<InvFInventoryInFGDtl>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasOne(x => x.Header).WithMany(x => x.Details).HasForeignKey(x => x.InvFInventoryInFGId);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<InvFInventoryInFGInstSerial>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.IF_InvInFGNo, x.PartCode, x.SerialNo }).IsUnique();
            e.HasOne(x => x.Header).WithMany(x => x.Serials).HasForeignKey(x => x.InvFInventoryInFGId);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
    }
}
