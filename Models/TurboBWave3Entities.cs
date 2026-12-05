using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 3 — ENTITIES PORT 1:1 TỪ SKYCIC.INVENTORY (DEV/V10)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Danh mục Nhãn hàng / Thương hiệu — port 1:1 <c>Mst_Brand</c>
/// (<c>Views/MstBrand/BindDataMstBrand.cshtml</c>, <c>ModalCreate.cshtml</c>, <c>ModalUpdate.cshtml</c>).
/// </summary>
public class MstBrand : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string BrandCode { get; set; } = "";                   // BrandCode: Mã nhãn hàng (khóa)
    public string BrandName { get; set; } = "";                   // BrandName: Tên nhãn hàng
    public string? NetworkBrandCode { get; set; }                 // NetworkBrandCode: Mã nhãn hàng mạng
    public string? Remark { get; set; }                           // Remark: Ghi chú
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động (1=Active, 0=Inactive)
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Ánh xạ Menu → Chức năng (FUNC/BUTTON) — port 1:1 <c>Sys_Access/GetFunction.cshtml</c>
/// (<c>SaveFuncObjectInMenu</c> trên <c>Sys_AccessController.cs</c>).
/// </summary>
public class SysObjectInMenu : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string MenuCode { get; set; } = "";                    // ParentObjectCode / MenuCode: Mã menu gốc
    public string FunctionCode { get; set; } = "";                // ObjectCode / FunctionCode: Mã nút/chức năng gán vào menu
    public DateTime? LogLuAt { get; set; }                        // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

public static class TurboBWave3ModelBuilder
{
    public static void Configure(ModelBuilder b, Guid orgId)
    {
        b.Entity<MstBrand>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BrandCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<SysObjectInMenu>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MenuCode, x.FunctionCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
    }
}
