using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

public partial class AppDbContext : DbContext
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
    public DbSet<InvAudit> InvAudits => Set<InvAudit>();
    public DbSet<InvAuditLine> InvAuditLines => Set<InvAuditLine>();
    public DbSet<InvAuditLot> InvAuditLots => Set<InvAuditLot>();
    public DbSet<InvAuditSerial> InvAuditSerials => Set<InvAuditSerial>();
    public DbSet<InvBalanceLot> InvBalanceLots => Set<InvBalanceLot>();
    public DbSet<InvBalanceSerial> InvBalanceSerials => Set<InvBalanceSerial>();
    public DbSet<InvCusReturnLot> InvCusReturnLots => Set<InvCusReturnLot>();
    public DbSet<InvCusReturnSerial> InvCusReturnSerials => Set<InvCusReturnSerial>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    // Turbo-B Wave 1
    public DbSet<MstColumnConfigGroup> MstColumnConfigGroups => Set<MstColumnConfigGroup>();
    public DbSet<MstInventoryLevelType> MstInventoryLevelTypes => Set<MstInventoryLevelType>();
    public DbSet<MstInventoryType> MstInventoryTypes => Set<MstInventoryType>();
    public DbSet<MstInvInType> MstInvInTypes => Set<MstInvInType>();
    public DbSet<MstInvOutType> MstInvOutTypes => Set<MstInvOutType>();
    public DbSet<MstInventory> MstInventories => Set<MstInventory>();
    // Turbo-B Wave 2
    public DbSet<MstUnit> MstUnits => Set<MstUnit>();
    public DbSet<MstCustomerGroup> MstCustomerGroups => Set<MstCustomerGroup>();
    public DbSet<MstCustomerSource> MstCustomerSources => Set<MstCustomerSource>();
    public DbSet<MstProductGroup> MstProductGroups => Set<MstProductGroup>();
    public DbSet<SysUser> SysUsers => Set<SysUser>();
    public DbSet<MstUserMapInventory> MstUserMapInventories => Set<MstUserMapInventory>();
    public DbSet<SysGroup> SysGroups => Set<SysGroup>();
    public DbSet<SysUserInGroup> SysUserInGroups => Set<SysUserInGroup>();
    public DbSet<SysObject> SysObjects => Set<SysObject>();
    public DbSet<SysAccess> SysAccesses => Set<SysAccess>();
    // Turbo-B Wave 3
    public DbSet<MstBrand> MstBrands => Set<MstBrand>();
    public DbSet<SysObjectInMenu> SysObjectInMenus => Set<SysObjectInMenu>();
    // Turbo-B Wave 4
    public DbSet<SysStopServiceRequest> SysStopServiceRequests => Set<SysStopServiceRequest>();
    public DbSet<MstNetwork> MstNetworks => Set<MstNetwork>();
    public DbSet<OsInosPackage> OsInosPackages => Set<OsInosPackage>();
    public DbSet<OsInosDiscountCode> OsInosDiscountCodes => Set<OsInosDiscountCode>();
    public DbSet<OsInosOrder> OsInosOrders => Set<OsInosOrder>();
    public DbSet<OsInosOrderDetail> OsInosOrderDetails => Set<OsInosOrderDetail>();
    public DbSet<OsInosOrgLicense> OsInosOrgLicenses => Set<OsInosOrgLicense>();
    public DbSet<InvFInventoryInFG> InvFInventoryInFGs => Set<InvFInventoryInFG>();
    public DbSet<InvFInventoryInFGDtl> InvFInventoryInFGDtls => Set<InvFInventoryInFGDtl>();
    public DbSet<InvFInventoryInFGInstSerial> InvFInventoryInFGInstSerials => Set<InvFInventoryInFGInstSerial>();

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
        b.Entity<InvAudit>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvAuditLine>(e =>
        {
            e.Ignore(x => x.DiffQty);
            e.Property(x => x.QtyInit).HasPrecision(18, 2);
            e.Property(x => x.QtyActual).HasPrecision(18, 2);
            e.Property(x => x.UpAudit).HasPrecision(18, 2);
            e.Property(x => x.ValAudit).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(18, 2);
            e.HasOne(x => x.Audit).WithMany(x => x.Lines).HasForeignKey(x => x.AuditId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvAuditLot>(e =>
        {
            e.Ignore(x => x.DiffQty);
            e.Property(x => x.QtyInit).HasPrecision(18, 2);
            e.Property(x => x.QtyActual).HasPrecision(18, 2);
            e.HasOne(x => x.Audit).WithMany(x => x.Lots).HasForeignKey(x => x.AuditId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvAuditSerial>(e =>
        {
            e.HasOne(x => x.Audit).WithMany(x => x.Serials).HasForeignKey(x => x.AuditId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvBalanceLot>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.WarehouseId, x.ProductId, x.ProductLotNo, x.InvCode }).IsUnique();
            e.Property(x => x.QtyTotalOk).HasPrecision(18, 2);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvBalanceSerial>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.WarehouseId, x.ProductId, x.SerialNo }).IsUnique();
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvCusReturnLot>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasOne(x => x.CusReturn).WithMany().HasForeignKey(x => x.CusReturnId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvCusReturnSerial>(e =>
        {
            e.HasOne(x => x.CusReturn).WithMany().HasForeignKey(x => x.CusReturnId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SalesOrder>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderNo }).IsUnique();
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SalesOrderLine>(e =>
        {
            e.Property(x => x.QtyAppr).HasPrecision(18, 2);
            e.Property(x => x.UpSell).HasPrecision(18, 2);
            e.HasOne(x => x.SalesOrder).WithMany(x => x.Lines).HasForeignKey(x => x.SalesOrderId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        TurboBModelBuilder.Configure(b, _orgId);
        TurboBWave2ModelBuilder.Configure(b, _orgId);
        TurboBWave3ModelBuilder.Configure(b, _orgId);
        TurboBWave4ModelBuilder.Configure(b, _orgId);
        TurboBWave5ModelBuilder.Configure(b, _orgId);
        TurboBWave6ModelBuilder.Configure(b, _orgId);
        TurboBWave7ModelBuilder.Configure(b, _orgId);
        TurboBWave8ModelBuilder.Configure(b, _orgId);
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added && e.Entity.OrgId == Guid.Empty) e.Entity.OrgId = _orgId;
    }
}
