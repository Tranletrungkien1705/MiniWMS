using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

public partial class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    /// <summary>Tổ chức của yêu cầu hiện tại. Bộ lọc ở tệp khác phải đọc qua đây; truyền thẳng Guid thì EF giữ mãi giá trị của lần dựng model đầu tiên.</summary>
    internal Guid CurrentOrgId => _orgId;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => _orgId = tenant.OrgId;

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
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
    public DbSet<InvCostPriceHist> InvCostPriceHists => Set<InvCostPriceHist>();
    public DbSet<InvMoveOrd> InvMoveOrds => Set<InvMoveOrd>();
    public DbSet<InvMoveOrdLine> InvMoveOrdLines => Set<InvMoveOrdLine>();
    public DbSet<InvMoveOrdLot> InvMoveOrdLots => Set<InvMoveOrdLot>();
    public DbSet<InvMoveOrdSerial> InvMoveOrdSerials => Set<InvMoveOrdSerial>();
    public DbSet<InvInQr> InvInQrs => Set<InvInQr>();
    public DbSet<InvInLot> InvInLots => Set<InvInLot>();
    public DbSet<InvInSerial> InvInSerials => Set<InvInSerial>();
    public DbSet<InvOutAttachFile> InvOutAttachFiles => Set<InvOutAttachFile>();
    public DbSet<InvOutFg> InvOutFgs => Set<InvOutFg>();
    public DbSet<InvOutFgLine> InvOutFgLines => Set<InvOutFgLine>();
    public DbSet<SerRo> SerRos => Set<SerRo>();
    public DbSet<MstManageNotify> MstManageNotifies => Set<MstManageNotify>();
    public DbSet<MstNotifyType> MstNotifyTypes => Set<MstNotifyType>();
    public DbSet<MapUserInNotifyType> MapUserInNotifyTypes => Set<MapUserInNotifyType>();
    public DbSet<MstBrand> MstBrands => Set<MstBrand>();
    public DbSet<PrdBom> PrdBoms => Set<PrdBom>();
    // ── Wave 7 DbSets ──
    public DbSet<SysUser> SysUsers => Set<SysUser>();
    public DbSet<MstNnt> MstNnts => Set<MstNnt>();
    public DbSet<OsInosPackage> OsInosPackages => Set<OsInosPackage>();
    public DbSet<InosDiscountCode> InosDiscountCodes => Set<InosDiscountCode>();
    public DbSet<InosLicOrder> InosLicOrders => Set<InosLicOrder>();
    public DbSet<InosLicOrderDetail> InosLicOrderDetails => Set<InosLicOrderDetail>();
    public DbSet<MstBusinessGroup> MstBusinessGroups => Set<MstBusinessGroup>();
    public DbSet<InvInFg> InvInFgs => Set<InvInFg>();
    public DbSet<InvInFgLine> InvInFgLines => Set<InvInFgLine>();
    public DbSet<InvInFgSerial> InvInFgSerials => Set<InvInFgSerial>();
    // ── Wave 8 DbSets ──
    public DbSet<MstGovTaxId> MstGovTaxIds => Set<MstGovTaxId>();
    public DbSet<MstProvince> MstProvinces => Set<MstProvince>();
    public DbSet<MstDistrict> MstDistricts => Set<MstDistrict>();
    public DbSet<MstWard> MstWards => Set<MstWard>();
    public DbSet<SysGroup> SysGroups => Set<SysGroup>();
    public DbSet<SysObject> SysObjects => Set<SysObject>();
    public DbSet<SysAccess> SysAccesses => Set<SysAccess>();
    public DbSet<SysUserInGroup> SysUserInGroups => Set<SysUserInGroup>();
    public DbSet<MstUserMapInventory> MstUserMapInventories => Set<MstUserMapInventory>();
    // ── Wave 9 DbSets ──
    public DbSet<MstCustomerType> MstCustomerTypes => Set<MstCustomerType>();
    public DbSet<MstGovIdType> MstGovIdTypes => Set<MstGovIdType>();
    public DbSet<MstCustomerInArea> MstCustomerInAreas => Set<MstCustomerInArea>();
    public DbSet<InvInventorySecret> InvInventorySecrets => Set<InvInventorySecret>();
    // ── Wave 10 DbSets ──
    public DbSet<MstSsccType> MstSsccTypes => Set<MstSsccType>();
    public DbSet<ProductCustomField> ProductCustomFields => Set<ProductCustomField>();
    public DbSet<WmsMediaFile> WmsMediaFiles => Set<WmsMediaFile>();
    // ── Enterprise WMS Execution DbSets ──
    public DbSet<WmsStockReservation> WmsStockReservations => Set<WmsStockReservation>();
    public DbSet<WmsPutawayTask> WmsPutawayTasks => Set<WmsPutawayTask>();
    public DbSet<WmsPickWave> WmsPickWaves => Set<WmsPickWave>();
    public DbSet<WmsPickWaveTask> WmsPickWaveTasks => Set<WmsPickWaveTask>();
    // ── Enterprise Multi-Step Approval Matrix DbSets ──
    public DbSet<ApprovalMatrixRule> ApprovalMatrixRules => Set<ApprovalMatrixRule>();
    public DbSet<ApprovalInstance> ApprovalInstances => Set<ApprovalInstance>();
    public DbSet<ApprovalDecisionLog> ApprovalDecisionLogs => Set<ApprovalDecisionLog>();
    // ── Lot Genealogy, Mock Recall & Entity Audit Trail DbSets ──
    public DbSet<LotGenealogyEdge> LotGenealogyEdges => Set<LotGenealogyEdge>();
    public DbSet<RecallCampaign> RecallCampaigns => Set<RecallCampaign>();
    public DbSet<EntityAuditLog> EntityAuditLogs => Set<EntityAuditLog>();
    // ── Turbo-B Wave 1–4 DbSets (Wave 5–8 ở TurboBWave*DbContext.cs) ──
    public DbSet<MstColumnConfigGroup> MstColumnConfigGroups => Set<MstColumnConfigGroup>();
    public DbSet<MstInventoryLevelType> MstInventoryLevelTypes => Set<MstInventoryLevelType>();
    public DbSet<MstInventoryType> MstInventoryTypes => Set<MstInventoryType>();
    public DbSet<MstInvInType> MstInvInTypes => Set<MstInvInType>();
    public DbSet<MstInvOutType> MstInvOutTypes => Set<MstInvOutType>();
    public DbSet<MstInventory> MstInventories => Set<MstInventory>();
    public DbSet<MstUnit> MstUnits => Set<MstUnit>();
    public DbSet<MstCustomerGroup> MstCustomerGroups => Set<MstCustomerGroup>();
    public DbSet<MstCustomerSource> MstCustomerSources => Set<MstCustomerSource>();
    public DbSet<MstProductGroup> MstProductGroups => Set<MstProductGroup>();
    public DbSet<SysObjectInMenu> SysObjectInMenus => Set<SysObjectInMenu>();
    public DbSet<SysStopServiceRequest> SysStopServiceRequests => Set<SysStopServiceRequest>();
    public DbSet<MstNetwork> MstNetworks => Set<MstNetwork>();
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
            e.Property(x => x.QtyOutCross).HasPrecision(18, 2);
            e.Property(x => x.QtyRemainCross).HasPrecision(18, 2);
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
            e.Property(x => x.QtyBlockOk).HasPrecision(18, 2);
            e.Property(x => x.QtyAvailOk).HasPrecision(18, 2);
            e.Property(x => x.QtyTotalNg).HasPrecision(18, 2);
            e.Property(x => x.QtyBlockNg).HasPrecision(18, 2);
            e.Property(x => x.QtyAvailNg).HasPrecision(18, 2);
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
            e.Property(x => x.TotalValOrderBeforeVat).HasPrecision(18, 2);
            e.Property(x => x.TotalVatVal).HasPrecision(18, 2);
            e.Property(x => x.TotalValOrderAfterVat).HasPrecision(18, 2);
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
        b.Entity<InvCostPriceHist>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductId, x.InvCode, x.EffectDTimeUTC });
            e.HasIndex(x => new { x.OrgId, x.ProductCode, x.InvCode, x.EffectDTimeUTC });
            e.Property(x => x.UpInv).HasPrecision(18, 2);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvMoveOrd>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.TotalQty);
            e.Ignore(x => x.TotalValMove);
            e.HasOne(x => x.FromWarehouse).WithMany().HasForeignKey(x => x.FromWarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToWarehouse).WithMany().HasForeignKey(x => x.ToWarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvMoveOrdLine>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.Property(x => x.UpMove).HasPrecision(18, 2);
            e.Property(x => x.ValMove).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(18, 2);
            e.Property(x => x.ValVat).HasPrecision(18, 2);
            e.Property(x => x.ValAfterVat).HasPrecision(18, 2);
            e.HasOne(x => x.MoveOrd).WithMany(x => x.Lines).HasForeignKey(x => x.MoveOrdId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvMoveOrdLot>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasOne(x => x.MoveOrd).WithMany(x => x.Lots).HasForeignKey(x => x.MoveOrdId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvMoveOrdSerial>(e =>
        {
            e.HasOne(x => x.MoveOrd).WithMany(x => x.Serials).HasForeignKey(x => x.MoveOrdId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInQr>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DocId, x.QrCode }).IsUnique();
            e.HasOne(x => x.Doc).WithMany().HasForeignKey(x => x.DocId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInLot>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.DocId, x.ProductId, x.ProductLotNo, x.InvCodeInActual }).IsUnique();
            e.HasOne(x => x.Doc).WithMany().HasForeignKey(x => x.DocId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInSerial>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DocId, x.ProductId, x.SerialNo }).IsUnique();
            e.HasOne(x => x.Doc).WithMany().HasForeignKey(x => x.DocId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvOutAttachFile>(e =>
        {
            e.HasOne(x => x.Doc).WithMany().HasForeignKey(x => x.DocId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvOutFg>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.TotalQty); e.Ignore(x => x.SkycicStatus);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvOutFgLine>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasOne(x => x.OutFg).WithMany(x => x.Lines).HasForeignKey(x => x.OutFgId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SerRo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.RoNo }).IsUnique();
            e.Property(x => x.Km).HasPrecision(18, 2);
            e.Property(x => x.TotalValPart).HasPrecision(18, 2);
            e.Property(x => x.TotalValService).HasPrecision(18, 2);
            e.Property(x => x.TotalValRo).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstManageNotify>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstNotifyType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NotifyType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MapUserInNotifyType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.NotifyType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstBrand>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BrandCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PrdBom>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.HasIndex(x => new { x.OrgId, x.ProductCodeParent, x.ProductCode }).IsUnique();
            e.HasOne(x => x.ProductParent).WithMany().HasForeignKey(x => x.ProductParentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysUser>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstNnt>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Mst }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<OsInosPackage>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PackageCode }).IsUnique();
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InosDiscountCode>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InosLicOrder>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrderCode }).IsUnique();
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalCost).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InosLicOrderDetail>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.HasOne(x => x.LicOrder).WithMany(x => x.Details).HasForeignKey(x => x.LicOrderId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstBusinessGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.BusinessGroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInFg>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.Ignore(x => x.TotalQty); e.Ignore(x => x.SkycicStatus);
            e.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInFgLine>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasOne(x => x.InFg).WithMany(x => x.Lines).HasForeignKey(x => x.InFgId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInFgSerial>(e =>
        {
            e.HasOne(x => x.InFg).WithMany(x => x.Serials).HasForeignKey(x => x.InFgId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstGovTaxId>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GovTaxId }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstProvince>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDistrict>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DistrictCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstWard>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.WardCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysObject>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysAccess>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysUserInGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstUserMapInventory>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvCode, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstCustomerType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstGovIdType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GovIdType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstCustomerInArea>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys, x.AreaCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvInventorySecret>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SerialNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstSsccType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SsccType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ProductCustomField>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductCustomFieldCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WmsMediaFile>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Folder, x.FileName });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WmsStockReservation>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ReservationNo }).IsUnique();
            e.Property(x => x.QtyReserved).HasPrecision(18, 2);
            e.Property(x => x.QtyPicked).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WmsPutawayTask>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TaskNo }).IsUnique();
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WmsPickWave>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.WaveNo }).IsUnique();
            e.Property(x => x.TotalQty).HasPrecision(18, 2);
            e.Property(x => x.PickedQty).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<WmsPickWaveTask>(e =>
        {
            e.Property(x => x.QtyRequested).HasPrecision(18, 2);
            e.Property(x => x.QtyPicked).HasPrecision(18, 2);
            e.HasOne(x => x.Wave).WithMany(w => w.Tasks).HasForeignKey(x => x.WaveId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvAudit>(e =>
        {
            e.Property(x => x.VarianceThresholdPct).HasPrecision(18, 2);
            e.Property(x => x.TotalVarianceQty).HasPrecision(18, 2);
            e.Property(x => x.TotalVarianceValue).HasPrecision(18, 2);
        });
        b.Entity<ApprovalMatrixRule>(e =>
        {
            e.Property(x => x.MinAmount).HasPrecision(18, 2);
            e.Property(x => x.MaxAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.DocType, x.IsActive });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ApprovalInstance>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.Status, x.DueAtUtc });
            e.HasIndex(x => new { x.OrgId, x.DocType, x.DocId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ApprovalDecisionLog>(e =>
        {
            e.HasIndex(x => new { x.InstanceId, x.DecidedAtUtc });
            e.HasOne(x => x.Instance).WithMany(i => i.DecisionLogs).HasForeignKey(x => x.InstanceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<LotGenealogyEdge>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.EdgeCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.LotNo, x.SerialNo });
            e.HasIndex(x => new { x.OrgId, x.SourceNodeId, x.TargetNodeId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<RecallCampaign>(e =>
        {
            e.Property(x => x.TotalAffectedQty).HasPrecision(18, 2);
            e.Property(x => x.InStockQty).HasPrecision(18, 2);
            e.Property(x => x.ShippedQty).HasPrecision(18, 2);
            e.Property(x => x.QuarantinedQty).HasPrecision(18, 2);
            e.Property(x => x.EstimatedExposureValue).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.CampaignCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.TargetLotOrSerial, x.Status });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<EntityAuditLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.EntryCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.EntityType, x.EntityId, x.CreatedAtUtc });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        TurboBModelBuilder.Configure(b, this);
        TurboBWave2ModelBuilder.Configure(b, this);
        TurboBWave3ModelBuilder.Configure(b, this);
        TurboBWave4ModelBuilder.Configure(b, this);
        TurboBWave5ModelBuilder.Configure(b, this);
        TurboBWave6ModelBuilder.Configure(b, this);
        TurboBWave7ModelBuilder.Configure(b, this);
        TurboBWave8ModelBuilder.Configure(b, this);
        WmsClosingModelBuilder.Configure(b, this);

        // Hai người cùng duyệt hay ghi sổ một chứng từ thì chỉ một lượt thắng: UPDATE kèm giá trị cũ, lệch thì DbUpdateConcurrencyException (API trả 409).
        foreach (var p in b.Model.GetEntityTypes().SelectMany(e => e.GetProperties()).Where(p => !p.IsPrimaryKey() && (p.Name.EndsWith("Status"))))
            p.IsConcurrencyToken = true;
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    /// <summary>Tổ chức luôn lấy từ phiên: không nhận mã tổ chức trong thân yêu cầu khi thêm, không cho đổi tổ chức khi sửa.</summary>
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added) e.Entity.OrgId = _orgId;
            else if (e.State == EntityState.Modified && e.Property(x => x.OrgId) is { IsModified: true } org)
            {
                org.CurrentValue = org.OriginalValue;
                org.IsModified = false;
            }
    }
}
