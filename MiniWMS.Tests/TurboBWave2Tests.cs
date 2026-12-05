using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test Turbo-B Wave 2 phủ trọn 12 màn hình canonical:
/// 1. Rpt_InventoryInDtl
/// 2. Rpt_Inv_InventoryBalance
/// 3. Rpt_InvF_WarehouseCard
/// 4. Rpt_Inventory_In_Out_Inv
/// 5. Rpt_Inv_InventoryBalance_Minimum
/// 6. Rpt_Inv_InventoryBalance_StorageTime
/// 7. Mst_Unit
/// 8. Mst_CustomerGroup
/// 9. Mst_CustomerSource
/// 10. Mst_ProductGroupSub (Mst_ProductGroup)
/// 11. Mst_UserMapInventory
/// 12. Sys_Group (GetSysUser + GetSysObject)
/// </summary>
public class TurboBWave2Tests
{
    private static (AppDbContext db, IWmsService wms, ITurboBWave2Service w2, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var w2 = new TurboBWave2Service(db);
        return (db, wms, w2, conn);
    }

    private sealed class StubHttpFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new FailHandler());
        private sealed class FailHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
                => throw new HttpRequestException("stub: no network in tests");
        }
    }

    private static async Task<(int wh1, int p1, int p2)> SeedReportDataAsync(AppDbContext db, IWmsService wms)
    {
        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var p1 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", Name = "Lọc dầu động cơ",
            ProductGrpCode = "BẢO DƯỠNG", Category = "BẢO DƯỠNG", Uom = "cái",
            CostPrice = 100_000, SalePrice = 150_000, MinStock = 30, MaxStock = 300, FlagActive = true
        });
        var p2 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-ACQUY", ProductCodeUser = "PT-ACQUY", Name = "Ắc quy 12V",
            ProductGrpCode = "ĐIỆN", Category = "ĐIỆN", Uom = "cái",
            CostPrice = 1_000_000, SalePrice = 1_500_000, MinStock = 25, MaxStock = 100, FlagActive = true
        });

        // Nhập trước kỳ (10 ngày trước)
        var inOld = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.In, ToWarehouseId = wh1, Code = "PN-OLD-01", InvType = "NHAP_MUA",
            CustomerCode = "NCC-01", PartnerName = "NCC HTC", InvoiceNo = "HD001",
            InvCfCode01 = "HD-2026", Date = DateTime.Today.AddDays(-10), CreatedBy = "kien"
        }, [(p1, 50, 100_000m, null), (p2, 20, 1_000_000m, null)]);
        await wms.PostDocAsync(inOld);
        var oldDoc = await db.Docs.Include(d => d.Lines).FirstAsync(d => d.Id == inOld);
        oldDoc.ApprovedAt = DateTime.Today.AddDays(-10);
        foreach (var l in oldDoc.Lines) { l.ActualLocation = "KHO-HN-A1"; l.VatRate = 10m; }
        await db.SaveChangesAsync();

        // Xuất trong kỳ (2 ngày trước)
        var outNew = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.Out, FromWarehouseId = wh1, Code = "PX-NEW-01", InvType = "XUAT_BAN",
            CustomerCode = "KH-01", PartnerName = "Xưởng DV", InvCfCode01 = "EXP-01",
            Date = DateTime.Today.AddDays(-2), CreatedBy = "kien"
        }, [(p1, 30, 150_000m, null)]);
        await wms.PostDocAsync(outNew);
        var outDoc = await db.Docs.Include(d => d.Lines).FirstAsync(d => d.Id == outNew);
        outDoc.ApprovedAt = DateTime.Today.AddDays(-2);
        foreach (var l in outDoc.Lines) l.ActualLocation = "KHO-HN-A1";
        await db.SaveChangesAsync();

        return (wh1, p1, p2);
    }

    [Fact]
    public async Task Screen1_2_3_4_5_6_AllSixReports_ReturnAccurateAggregations()
    {
        var (db, wms, w2, conn) = NewEnv();
        using (conn)
        {
            await SeedReportDataAsync(db, wms);

            // 1. Rpt_InventoryInDtl
            var r1 = await w2.GetRptInventoryInDtlAsync(new RptInventoryInDtlFilter { InvCode = "KHO-HN" });
            Assert.Equal(2, r1.Page.TotalCount);
            Assert.Equal(70m, r1.SumQty);
            Assert.Equal(25_000_000m, r1.SumValInvIn);
            Assert.Equal(2_500_000m, r1.SumValVAT);
            Assert.Equal(27_500_000m, r1.SumValInAfterDesc);

            // 2. Rpt_Inv_InventoryBalance
            var r2 = await w2.GetRptInvInventoryBalanceAsync(new RptInvBalanceFilter { InvCodes = "KHO-HN", FlagViewInvCode = "0" });
            Assert.Equal(2, r2.Page.TotalCount);
            var p1Bal = r2.Page.Items.Single(x => x.ProductCode == "PT-LOC-DAU");
            Assert.Equal(20m, p1Bal.QtyTotalOK); // 50 - 30 = 20
            Assert.Equal(10, p1Bal.StorageDay);

            // 3. Rpt_InvF_WarehouseCard
            var r3 = await w2.GetRptInvFWarehouseCardAsync(new RptWarehouseCardFilter
            {
                ProductCodeUser = "PT-LOC-DAU",
                ApprDTimeUTCFrom = DateTime.Today.AddDays(-5),
                ApprDTimeUTCTo = DateTime.Today
            });
            Assert.Equal(50m, r3.OpeningBalance);
            Assert.Single(r3.Page.Items);
            Assert.Equal(-30m, r3.Page.Items[0].QtyTrans);
            Assert.Equal(20m, r3.ClosingBalance);

            // 4. Rpt_Inventory_In_Out_Inv
            var r4 = await w2.GetRptInventoryInOutInvAsync(new RptInOutInvFilter
            {
                ApprDTimeUTCFrom = DateTime.Today.AddDays(-5),
                ApprDTimeUTCTo = DateTime.Today,
                ProductCodeUser = "PT-LOC-DAU"
            });
            Assert.Single(r4.Items);
            Assert.Equal(50m, r4.Items[0].BeginPeriod_Inv_QtyBase);
            Assert.Equal(30m, r4.Items[0].InPeriod_Out_QtyBase);
            Assert.Equal(20m, r4.Items[0].EndPeriod_Inv_QtyBase);

            // 5. Rpt_Inv_InventoryBalance_Minimum (cả PT-LOC-DAU 20<=30 và PT-ACQUY 20<=25 đều chạm ngưỡng)
            var r5 = await w2.GetRptInvInventoryBalanceMinimumAsync(new RptInvBalanceMinimumFilter { OnlyBelowMin = true });
            Assert.Equal(2, r5.TotalCount);

            // 6. Rpt_Inv_InventoryBalance_StorageTime
            var r6 = await w2.GetRptInvInventoryBalanceStorageTimeAsync(new RptInvBalanceStorageTimeFilter());
            Assert.Equal(2, r6.TotalCount);
            Assert.All(r6.Items, x => Assert.Equal(10, x.StorageTime));
        }
    }

    [Fact]
    public async Task Screen7_MstUnit_Crud_PartialUpdate_And_ErrorCodes()
    {
        var (_, _, w2, conn) = NewEnv();
        using (conn)
        {
            var created = await w2.CreateUnitAsync(new MstUnit { UnitCode = "hop", UnitName = "Hộp", Remark = "Quy cách hộp" }, "kien");
            Assert.Equal("HOP", created.UnitCode);

            var dup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.CreateUnitAsync(new MstUnit { UnitCode = "HOP", UnitName = "Trùng" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Unit_CheckDB_UnitCodeExist", dup.ErrCode);

            var updated = await w2.UpdateUnitAsync("hop", new MstUnitUpdateReq { UnitName = "Hộp carton" }, "kien");
            Assert.Equal("Hộp carton", updated.UnitName);
            Assert.Equal("Quy cách hộp", updated.Remark); // partial PUT keeps Remark

            var del = await w2.DeleteUnitAsync("HOP", "kien");
            Assert.True(del.Ok);
            Assert.Null(await w2.GetUnitAsync("HOP"));
        }
    }

    [Fact]
    public async Task Screen8_9_10_CustomerGroup_CustomerSource_ProductGroup_Crud()
    {
        var (_, _, w2, conn) = NewEnv();
        using (conn)
        {
            // 8. Mst_CustomerGroup
            var cg = await w2.CreateCustomerGroupAsync(new MstCustomerGroup { CustomerGrpCode = "vip", CustomerGrpName = "VIP", CustomerGrpDesc = "Khách VIP" }, "kien");
            Assert.Equal("VIP", cg.CustomerGrpCode);
            var cgUpd = await w2.UpdateCustomerGroupAsync("VIP", new MstCustomerGroupUpdateReq { CustomerGrpDesc = "Khách hàng VIP" }, "kien");
            Assert.Equal("VIP", cgUpd.CustomerGrpName);
            Assert.Equal("Khách hàng VIP", cgUpd.CustomerGrpDesc);
            Assert.True((await w2.DeleteCustomerGroupAsync("VIP", "kien")).Ok);

            // 9. Mst_CustomerSource
            var cs = await w2.CreateCustomerSourceAsync(new MstCustomerSource { CustomerSourceCode = "fb", CustomerSourceName = "FB", CustomerSourceDesc = "Facebook Ads" }, "kien");
            Assert.Equal("FB", cs.CustomerSourceCode);
            var csUpd = await w2.UpdateCustomerSourceAsync("FB", new MstCustomerSourceUpdateReq { FlagActive = false }, "kien");
            Assert.False(csUpd.FlagActive);
            Assert.Equal("Facebook Ads", csUpd.CustomerSourceDesc);
            Assert.True((await w2.DeleteCustomerSourceAsync("FB", "kien")).Ok);

            // 10. Mst_ProductGroup
            var pg = await w2.CreateProductGroupAsync(new MstProductGroup { ProductGrpCode = "loc", ProductGrpName = "LOC", ProductGrpDesc = "Bộ lọc", BrandCode = "HYUNDAI" }, "kien");
            Assert.Equal("LOC", pg.ProductGrpCode);
            var pgDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.CreateProductGroupAsync(new MstProductGroup { ProductGrpCode = "LOC", ProductGrpName = "Dup" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_ProductGroup_CheckDB_ProductGroupExist", pgDup.ErrCode);
            var pgUpd = await w2.UpdateProductGroupAsync("LOC", new MstProductGroupUpdateReq { FlagFg = true }, "kien");
            Assert.True(pgUpd.FlagFg);
            Assert.Equal("Bộ lọc", pgUpd.ProductGrpDesc);
            Assert.True((await w2.DeleteProductGroupAsync("LOC", "kien")).Ok);
        }
    }

    [Fact]
    public async Task Screen11_12_UserMapInventory_And_SysGroup_Users_Access()
    {
        var (db, _, w2, conn) = NewEnv();
        using (conn)
        {
            await TurboBSeeder.SeedAsync(db);
            await TurboBWave2Seeder.SeedAsync(db);

            // 11. Mst_UserMapInventory
            var missingInv = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.SaveUserMapInventoryAsync(new UserMapInventorySaveReq { InvCode = "NO_INV", UserCodes = ["ADMIN"] }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound", missingInv.ErrCode);

            var savedMap = await w2.SaveUserMapInventoryAsync(new UserMapInventorySaveReq
            {
                InvCode = "KHO-HN",
                UserCodes = ["ADMIN", "KETOAN"],
                Remark = "Gán kiểm toán"
            }, "kien");
            Assert.Equal(2, savedMap.Count);
            Assert.Equal(2, (await w2.GetUserMapInventoryByInvAsync("KHO-HN")).Count);

            // 12. Sys_Group + Sys_UserInGroup + Sys_Access
            var grp = await w2.CreateSysGroupAsync(new SysGroup { GroupCode = "auditor", GroupName = "Kiểm toán nội bộ" }, "kien");
            Assert.Equal("AUDITOR", grp.GroupCode);

            var users = await w2.SaveUsersInGroupAsync(new SysGroupUsersSaveReq { GroupCode = "AUDITOR", UserCodes = ["KETOAN", "ADMIN"] }, "kien");
            Assert.Equal(2, users.Count);

            var acc = await w2.SaveAccessByGroupAsync(new SysGroupAccessSaveReq { GroupCode = "AUDITOR", ObjectCodes = ["MENU_BC_TON_KHO", "MENU_BC_THE_KHO"] }, "kien");
            Assert.Equal(2, acc.Count);

            Assert.True((await w2.DeleteSysGroupAsync("AUDITOR", "kien")).Ok);
            Assert.Empty(await w2.GetUsersInGroupAsync("AUDITOR"));
            Assert.Empty(await w2.GetAccessByGroupAsync("AUDITOR"));
        }
    }

    [Fact]
    public async Task W1AuditFix_MstInventory_SiblingPrefixCollision_And_Level4FlagInOutGuards()
    {
        var (db, wms, _, conn) = NewEnv();
        using (conn)
        {
            await TurboBSeeder.SeedAsync(db);
            var tb = new TurboBService(db, wms);

            // Guard 1: Sibling BU prefix collision (KHO-HN có InvBuPattern = "KHO-TONG.KHO-HN%")
            var exDupPrefix = await Assert.ThrowsAsync<SkycicBizException>(() =>
                tb.CreateMstInventoryAsync(new MstInventory
                {
                    InvCode = "KHO-HN2",
                    InvCodeParent = "KHO-TONG",
                    InvName = "Kho HN2 trùng tiền tố",
                    FlagInOut = true
                }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Inventory_Create_InvalidInvCode", exDupPrefix.ErrCode);

            // Guard 2: InvLevel > 3 && FlagInOut == true -> Mst_Inventory_Create_FlagInOutNotMatch
            // KHO-HN-A1 là level 2; tạo KHO-HN-A1-L3 (level 3, FlagInOut=false), rồi tạo level 4 FlagInOut=true
            await tb.CreateMstInventoryAsync(new MstInventory
            {
                InvCode = "KHO-HN-A1-L3",
                InvCodeParent = "KHO-HN-A1",
                InvName = "Ngăn 3",
                FlagInOut = false
            }, "kien");
            var exLevel4 = await Assert.ThrowsAsync<SkycicBizException>(() =>
                tb.CreateMstInventoryAsync(new MstInventory
                {
                    InvCode = "KHO-HN-A1-L4",
                    InvCodeParent = "KHO-HN-A1-L3",
                    InvName = "Hộc 4",
                    FlagInOut = true
                }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Inventory_Create_FlagInOutNotMatch", exLevel4.ErrCode);
        }
    }
}
