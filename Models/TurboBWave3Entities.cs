using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 3 — ENTITIES PORT 1:1 TỪ VinaWMS (DEV/V10)
// ═══════════════════════════════════════════════════════════════════════════

// MstBrand đã hợp nhất về Models/Entities.cs.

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
    public static void Configure(ModelBuilder b, Data.AppDbContext db)
    {
        b.Entity<SysObjectInMenu>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MenuCode, x.FunctionCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
    }
}
