using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 2 — ENTITIES PORT 1:1 TỪ SKYCIC.INVENTORY (DEV/V10)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Danh mục Đơn vị tính — port 1:1 <c>Mst_Unit</c>
/// (<c>Views/Mst_Unit/Mst_Unit_Info.cshtml</c>).
/// </summary>
public class MstUnit : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string UnitCode { get; set; } = "";                    // UnitCode: Mã đơn vị hệ thống
    public string UnitCodeUser { get; set; } = "";                // UnitCodeUser: Mã đơn vị người dùng nhập
    public string UnitName { get; set; } = "";                    // UnitName: Tên đơn vị tính
    public string? Remark { get; set; }                           // Remark: Mô tả / Ghi chú
    public string? CodeGuid { get; set; }                         // CodeGuid: Định danh GUID
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái sử dụng (1=Active, 0=Inactive)
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Nhóm khách hàng — port 1:1 <c>Mst_CustomerGroup</c>
/// (<c>Views/Mst_CustomerGroup/Mst_CustomerGroup_Info.cshtml</c>).
/// </summary>
public class MstCustomerGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string CustomerGrpCode { get; set; } = "";             // CustomerGrpCode: Mã nhóm khách hàng (khóa)
    public string? CustomerGrpCodeParent { get; set; }            // CustomerGrpCodeParent: Mã nhóm khách hàng cha
    public string? CustomerGrpBuCode { get; set; }                // CustomerGrpBUCode: Mã phân cấp BU
    public string? CustomerGrpBuPattern { get; set; }             // CustomerGrpBUPattern: Pattern phân cấp BU
    public int CustomerGrpLevel { get; set; }                     // CustomerGrpLevel: Cấp nhóm khách hàng
    public string CustomerGrpName { get; set; } = "";             // CustomerGrpName: Tên / Mã hiển thị nhóm KH
    public string? CustomerGrpDesc { get; set; }                  // CustomerGrpDesc: Tên mô tả nhóm khách hàng
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public string? CodeGuid { get; set; }                         // CodeGuid: Định danh GUID
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Nguồn khách hàng — port 1:1 <c>Mst_CustomerSource</c>
/// (<c>Views/Mst_CustomerSource/Mst_CustomerSource_Info.cshtml</c>).
/// </summary>
public class MstCustomerSource : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string CustomerSourceCode { get; set; } = "";          // CustomerSourceCode: Mã nguồn khách hàng (khóa)
    public string? CustomerSourceCodeParent { get; set; }         // CustomerSourceCodeParent: Mã nguồn cha
    public string? CustomerSourceBuCode { get; set; }             // CustomerSourceBUCode: Mã phân cấp BU
    public string? CustomerSourceBuPattern { get; set; }          // CustomerSourceBUPattern: Pattern phân cấp BU
    public int CustomerSourceLevel { get; set; }                  // CustomerSourceLevel: Cấp nguồn khách hàng
    public string CustomerSourceName { get; set; } = "";          // CustomerSourceName: Tên / Mã hiển thị nguồn KH
    public string? CustomerSourceDesc { get; set; }               // CustomerSourceDesc: Tên mô tả nguồn khách hàng
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Nhóm hàng hóa — port 1:1 <c>Mst_ProductGroup</c>
/// (<c>Views/Mst_ProductGroupSub/BindDataMst_ProductGroup.cshtml</c>).
/// </summary>
public class MstProductGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string ProductGrpCode { get; set; } = "";              // ProductGrpCode: Mã nhóm hàng hóa
    public string? ProductGrpCodeParent { get; set; }             // ProductGrpCodeParent: Mã nhóm hàng cha
    public string? ProductGrpBuCode { get; set; }                 // ProductGrpBUCode: Mã phân cấp BU
    public string? ProductGrpBuPattern { get; set; }              // ProductGrpBUPattern: Pattern phân cấp BU
    public string ProductGrpName { get; set; } = "";              // ProductGrpName: Mã / Tên hiển thị nhóm hàng
    public string? ProductGrpDesc { get; set; }                   // ProductGrpDesc: Tên mô tả nhóm hàng
    public string? BrandCode { get; set; }                        // BrandCode: Mã nhãn hàng
    public int ProductGrpLevel { get; set; }                      // ProductGrpLevel: Cấp nhóm hàng
    public bool FlagFg { get; set; }                              // FlagFG: Cờ nhóm hàng thành phẩm (0=Sub, 1=FG)
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public string? SolutionCode { get; set; }                     // SolutionCode: Mã giải pháp
    public string? FunctionActionType { get; set; }               // FunctionActionType: Loại hành động
    public string? CodeGuid { get; set; }                         // CodeGuid: Định danh GUID
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Người dùng hệ thống — dùng cho phân quyền kho (<c>Mst_UserMapInventory</c>) và nhóm quyền (<c>Sys_Group</c>).
/// </summary>
public partial class SysUser : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string UserCode { get; set; } = "";                    // UserCode: Mã đăng nhập người dùng
    public string UserName { get; set; } = "";                    // UserName: Họ tên người dùng
    public string? Email { get; set; }                            // Email: Email người dùng
    public string? PhoneNo { get; set; }                          // PhoneNo: Số điện thoại
    public string? Mst { get; set; }                              // MST: Mã số thuế đơn vị
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Phân quyền Người dùng - Kho — port 1:1 <c>Mst_UserMapInventory</c>
/// (<c>Views/Mst_UserMapInventory/GetUserMapInventory.cshtml</c>).
/// </summary>
public class MstUserMapInventory : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string UserCode { get; set; } = "";                    // UserCode: Mã người dùng
    public string InvCode { get; set; } = "";                     // InvCode: Mã kho
    public string? Remark { get; set; }                           // Remark: Ghi chú phân quyền
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Nhóm người dùng hệ thống — port 1:1 <c>Sys_Group</c>
/// (<c>Views/Sys_Group/Index.cshtml</c>, <c>GetSysUser.cshtml</c>, <c>GetSysObject.cshtml</c>).
/// </summary>
public class SysGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string GroupCode { get; set; } = "";                   // GroupCode: Mã nhóm người dùng
    public string GroupName { get; set; } = "";                   // GroupName: Tên nhóm người dùng
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public string? Mst { get; set; }                              // MST: Mã số thuế đơn vị
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Thành viên trong Nhóm người dùng — port 1:1 <c>Sys_UserInGroup</c>
/// (<c>Views/Sys_Group/GetSysUser.cshtml</c>).
/// </summary>
public class SysUserInGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string GroupCode { get; set; } = "";                   // GroupCode: Mã nhóm người dùng
    public string UserCode { get; set; } = "";                    // UserCode: Mã người dùng
    public string? Mst { get; set; }                              // MST: Mã số thuế đơn vị
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Đối tượng / Chức năng hệ thống — phục vụ <c>Sys_Access</c> (<c>GetSysObject.cshtml</c>).
/// </summary>
public class SysObject : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string ObjectCode { get; set; } = "";                  // ObjectCode: Mã đối tượng (MENU_*/BTN_*)
    public string ObjectName { get; set; } = "";                  // ObjectName: Mô tả đối tượng
    public string? ServiceCode { get; set; }                      // ServiceCode: Mã dịch vụ
    public string ObjectType { get; set; } = "MENU";              // ObjectType: MENU / BUTTON
    public bool FlagExecModal { get; set; }                       // FlagExecModal: Cờ thực thi modal
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
}

/// <summary>
/// Phân quyền Nhóm người dùng - Đối tượng — port 1:1 <c>Sys_Access</c>
/// (<c>Views/Sys_Group/GetSysObject.cshtml</c>).
/// </summary>
public class SysAccess : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string GroupCode { get; set; } = "";                   // GroupCode: Mã nhóm người dùng
    public string ObjectCode { get; set; } = "";                  // ObjectCode: Mã đối tượng phân quyền
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

public static class TurboBWave2ModelBuilder
{
    public static void Configure(ModelBuilder b, Guid orgId)
    {
        b.Entity<MstUnit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UnitCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstCustomerGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerGrpCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstCustomerSource>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerSourceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstProductGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductGrpCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<SysUser>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstUserMapInventory>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.InvCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<SysGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<SysUserInGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<SysObject>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<SysAccess>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
    }
}
