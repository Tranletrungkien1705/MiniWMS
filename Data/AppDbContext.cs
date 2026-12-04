using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

public class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => _orgId = tenant.OrgId;

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockDoc> Docs => Set<StockDoc>();
    public DbSet<StockDocLine> DocLines => Set<StockDocLine>();
    public DbSet<InvReturnSup> InvReturnSups => Set<InvReturnSup>();
    public DbSet<InvReturnSupLine> InvReturnSupLines => Set<InvReturnSupLine>();
    public DbSet<InvCusReturn> InvCusReturns => Set<InvCusReturn>();
    public DbSet<InvCusReturnLine> InvCusReturnLines => Set<InvCusReturnLine>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("miniwms");
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<Warehouse>(e => { e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
        b.Entity<Product>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Property(x => x.CostPrice).HasPrecision(18, 2);
            e.Property(x => x.SalePrice).HasPrecision(18, 2);
            e.Property(x => x.ValConvert).HasPrecision(18, 4);
            e.Property(x => x.VatRate).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<StockDoc>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.TotalQty); e.Ignore(x => x.TotalValue); e.Ignore(x => x.SkycicStatus);
            e.Property(x => x.TotalValBeforeVat).HasPrecision(18, 2);
            e.Property(x => x.TotalValDesc).HasPrecision(18, 2);
            e.Property(x => x.TotalValAfterDesc).HasPrecision(18, 2);
            e.Property(x => x.TotalValVat).HasPrecision(18, 2);
            e.Property(x => x.TotalValAfterVat).HasPrecision(18, 2);
            e.HasOne(x => x.FromWarehouse).WithMany().HasForeignKey(x => x.FromWarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToWarehouse).WithMany().HasForeignKey(x => x.ToWarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<StockDocLine>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.QtyReturn).HasPrecision(18, 2);
            e.Property(x => x.QtyInv).HasPrecision(18, 2);
            e.Property(x => x.UpInv).HasPrecision(18, 2);
            e.Property(x => x.UnitPriceDesc).HasPrecision(18, 2);
            e.Property(x => x.ValBeforeVat).HasPrecision(18, 2);
            e.Property(x => x.ValDesc).HasPrecision(18, 2);
            e.Property(x => x.ValAfterDesc).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(18, 2);
            e.Property(x => x.ValVat).HasPrecision(18, 2);
            e.Property(x => x.ValAfterVat).HasPrecision(18, 2);
            e.Ignore(x => x.LineValue);
            e.HasOne(x => x.Doc).WithMany(x => x.Lines).HasForeignKey(x => x.DocId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvReturnSup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.TotalQty);
            e.Property(x => x.TotalValReturnSup).HasPrecision(18, 2);
            e.Property(x => x.TotalValReturnSupDesc).HasPrecision(18, 2);
            e.Property(x => x.TotalValReturnSupAfterDesc).HasPrecision(18, 2);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvReturnSupLine>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.Property(x => x.QtyTotalOk).HasPrecision(18, 2);
            e.Property(x => x.UpInv).HasPrecision(18, 2);
            e.Property(x => x.UpIn).HasPrecision(18, 2);
            e.Property(x => x.UpReturnSup).HasPrecision(18, 2);
            e.Property(x => x.ValReturnSup).HasPrecision(18, 2);
            e.HasOne(x => x.ReturnSup).WithMany(x => x.Lines).HasForeignKey(x => x.ReturnSupId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvCusReturn>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.TotalQty);
            e.Property(x => x.TotalValCusReturn).HasPrecision(18, 2);
            e.Property(x => x.TotalValCusReturnDesc).HasPrecision(18, 2);
            e.Property(x => x.TotalValVat).HasPrecision(18, 2);
            e.Property(x => x.TotalValCusReturnAfterDesc).HasPrecision(18, 2);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvCusReturnLine>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.Property(x => x.UpCusReturn).HasPrecision(18, 2);
            e.Property(x => x.UpCusReturnDesc).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(18, 2);
            e.Property(x => x.ValCusReturn).HasPrecision(18, 2);
            e.Property(x => x.ValCusReturnDesc).HasPrecision(18, 2);
            e.Property(x => x.ValVat).HasPrecision(18, 2);
            e.Property(x => x.ValCusReturnAfterDesc).HasPrecision(18, 2);
            e.HasOne(x => x.CusReturn).WithMany(x => x.Lines).HasForeignKey(x => x.CusReturnId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Customer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added && e.Entity.OrgId == Guid.Empty) e.Entity.OrgId = _orgId;
    }
}
