using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Phần mở rộng <see cref="AppDbContext"/> cho Turbo-B Wave 7 — tách file hạn chế xung đột merge về <c>master</c>.
/// </summary>
public partial class AppDbContext
{
    public DbSet<InvFInventoryOutQR> InvFInventoryOutQRs => Set<InvFInventoryOutQR>();
    public DbSet<InvInventoryBalanceAlloc> InvInventoryBalanceAllocs => Set<InvInventoryBalanceAlloc>();
    public DbSet<NotificationSettingEntity> NotificationSettings => Set<NotificationSettingEntity>();
    public DbSet<NotificationSettingItemEntity> NotificationSettingItems => Set<NotificationSettingItemEntity>();
    public DbSet<RptSvRptInvoiceSummary01> RptSvRptInvoiceSummaries => Set<RptSvRptInvoiceSummary01>();
}

public static class TurboBWave7ModelBuilder
{
    public static void Configure(ModelBuilder b, AppDbContext db)
    {
        b.Entity<InvFInventoryOutQR>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo, x.QRCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<InvInventoryBalanceAlloc>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.IF_InvOutNo, x.ProductCode, x.InvCode }).IsUnique();
            e.Property(x => x.QtyTotalOK).HasPrecision(18, 2);
            e.Property(x => x.QtyAvailOK).HasPrecision(18, 2);
            e.Property(x => x.QtyOut).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<NotificationSettingEntity>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<NotificationSettingItemEntity>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NotificationSettingId, x.SolutionCode, x.TypeCode }).IsUnique();
            e.HasOne(x => x.NotificationSetting).WithMany(x => x.Items).HasForeignKey(x => x.NotificationSettingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<RptSvRptInvoiceSummary01>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Month, x.MST, x.FormNo, x.Sign }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
    }
}
