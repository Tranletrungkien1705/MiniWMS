using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Phần mở rộng <see cref="AppDbContext"/> cho Turbo-B Wave 8 FINAL-B — tách file hạn chế xung đột merge về <c>master</c>.
/// </summary>
public partial class AppDbContext
{
    public DbSet<InvFInventoryOutAttachFile> InvFInventoryOutAttachFiles => Set<InvFInventoryOutAttachFile>();
    public DbSet<InvFAuditTemplateConfig> InvFAuditTemplateConfigs => Set<InvFAuditTemplateConfig>();
}

public static class TurboBWave8ModelBuilder
{
    public static void Configure(ModelBuilder b, AppDbContext db)
    {
        b.Entity<InvFInventoryOutAttachFile>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo, x.Idx }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<InvFAuditTemplateConfig>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
    }
}
