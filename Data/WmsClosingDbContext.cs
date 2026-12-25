using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Phần mở rộng <see cref="AppDbContext"/> cho InvF_TempPrint, Mst_Dealer, Sys_Modules &amp; Invoice_TempGroup.
/// </summary>
public partial class AppDbContext
{
    public DbSet<MstTempPrintType> MstTempPrintTypes => Set<MstTempPrintType>();
    public DbSet<InvFTempPrint> InvFTempPrints => Set<InvFTempPrint>();
    public DbSet<MstDealer> MstDealers => Set<MstDealer>();
    public DbSet<SysModule> SysModules => Set<SysModule>();
    public DbSet<InvoiceTempGroup> InvoiceTempGroups => Set<InvoiceTempGroup>();
}

public static class WmsClosingModelBuilder
{
    public static void Configure(ModelBuilder b, AppDbContext db)
    {
        b.Entity<MstTempPrintType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TempPrintType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<InvFTempPrint>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.IF_TempPrintNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<MstDealer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DLCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<SysModule>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ModuleCode }).IsUnique();
            e.Property(x => x.ValCapacity).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
        b.Entity<InvoiceTempGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceTGroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == db.CurrentOrgId);
        });
    }
}
