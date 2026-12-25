using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 2 — ENTITIES PORT 1:1 TỪ VinaWMS (DEV/V10)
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

// SysUser, MstUserMapInventory, SysGroup, SysUserInGroup, SysObject, SysAccess đã hợp nhất về Models/Entities.cs.

public static class TurboBWave2ModelBuilder
{
    public static void Configure(ModelBuilder b, Data.AppDbContext db)
    {
        b.Entity<MstUnit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UnitCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstCustomerGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerGrpCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstCustomerSource>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerSourceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstProductGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductGrpCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
    }
}
