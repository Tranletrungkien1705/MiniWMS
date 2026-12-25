using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 1 — ENTITIES PORT 1:1 TỪ VinaWMS (DEV/V10)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Nhóm cấu hình hiển thị số thập phân — port 1:1 <c>Mst_ColumnConfigGroup</c>
/// (<c>Views/Mst_ColumnConfigGroup/BindDataMst_ColumnConfigGroup.cshtml</c>).
/// </summary>
public class MstColumnConfigGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string ColumnConfigGrpCode { get; set; } = "";         // ColumnConfigGrpCode: Mã nhóm cấu hình
    public string ColumnGrpName { get; set; } = "";               // ColumnGrpName: Tên nhóm cấu hình
    public int ColumnGrpFormat { get; set; }                      // ColumnGrpFormat: Số chữ số phần thập phân (>= 0)
    public string? ColumnGrpDesc { get; set; }                    // ColumnGrpDesc: Mô tả nhóm cấu hình
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động (1=Active, 0=Inactive)
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Cấp kho — port 1:1 <c>Mst_InventoryLevelType</c>
/// (<c>Views/Mst_InventoryLevelType/BindDataMst_InventoryLevelType.cshtml</c>).
/// </summary>
public class MstInventoryLevelType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string InvLevelType { get; set; } = "";                // InvLevelType: Mã cấp kho
    public string InvLevelTypeName { get; set; } = "";            // InvLevelTypeName: Tên cấp kho
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Loại kho — port 1:1 <c>Mst_InventoryType</c>
/// (<c>Views/Mst_InventoryType/BindDataMst_InventoryType.cshtml</c>).
/// </summary>
public class MstInventoryType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string InvType { get; set; } = "";                     // InvType: Mã loại kho
    public string InvTypeName { get; set; } = "";                 // InvTypeName: Tên loại kho
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                        // LogLUDTime: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Loại nhập kho — port 1:1 <c>Mst_InvInType</c>
/// (<c>Views/Mst_InvInType/BindDataMst_InvInType.cshtml</c>).
/// </summary>
public class MstInvInType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string InvInType { get; set; } = "";                   // InvInType: Mã loại nhập kho
    public string InvInTypeName { get; set; } = "";               // InvInTypeName: Tên loại nhập kho
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public bool FlagStatistic { get; set; } = true;               // FlagStatistic: Cờ thống kê báo cáo
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Loại xuất kho — port 1:1 <c>Mst_InvOutType</c>
/// (<c>Views/Mst_InvOutType/BindDataMst_InvOutType.cshtml</c>).
/// </summary>
public class MstInvOutType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string InvOutType { get; set; } = "";                  // InvOutType: Mã loại xuất kho
    public string InvOutTypeName { get; set; } = "";              // InvOutTypeName: Tên loại xuất kho
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public bool FlagStatistic { get; set; } = true;               // FlagStatistic: Cờ thống kê báo cáo
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Kho chi tiết 1:1 — port 1:1 <c>Mst_Inventory</c>
/// (<c>Views/Mst_Inventory/BindDataMst_Inventory.cshtml</c>).
/// </summary>
public class MstInventory : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string InvCode { get; set; } = "";                     // InvCode: Mã kho
    public string? InvCodeParent { get; set; }                    // InvCodeParent: Mã kho cha
    public string? InvBuCode { get; set; }                        // InvBUCode: Mã BU kho
    public string? InvBuPattern { get; set; }                     // InvBUPattern: Pattern phân cấp BU (%)
    public int InvLevel { get; set; } = 1;                        // InvLevel: Cấp độ cây kho
    public string? InvLevelType { get; set; }                     // InvLevelType: Mã cấp kho
    public string? InvType { get; set; }                          // InvType: Mã loại kho
    public string InvName { get; set; } = "";                     // InvName: Tên kho
    public string? InvAddress { get; set; }                       // InvAddress: Địa chỉ kho
    public string? InvContactName { get; set; }                   // InvContactName: Người quản lý / liên hệ
    public string? InvContactPhone { get; set; }                  // InvContactPhone: Điện thoại liên hệ
    public string? InvContactEmail { get; set; }                  // InvContactEmail: Email liên hệ
    public bool FlagInOut { get; set; } = true;                   // FlagIn_Out: 1=Kho nhập/xuất (kho lá), 0=Kho quản lý/vị trí
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public string? Remark { get; set; }                           // Remark: Ghi chú
    public string? GlnCode { get; set; }                          // GLNCode: Mã địa chỉ kho (GLN)
    public string? GlnName { get; set; }                          // mgln_GLNName: Tên địa chỉ GLN
    public string? GpsLat { get; set; }                           // mgln_GPSLat: Vĩ độ GPS
    public string? GpsLong { get; set; }                          // mgln_GPSLong: Kinh độ GPS
    public string? CodeGuid { get; set; }                         // CodeGuid: Định danh GUID
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

public static class TurboBModelBuilder
{
    public static void Configure(ModelBuilder b, Data.AppDbContext db)
    {
        b.Entity<MstColumnConfigGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ColumnConfigGrpCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstInventoryLevelType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvLevelType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstInventoryType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstInvInType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvInType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstInvOutType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvOutType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstInventory>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
    }
}
