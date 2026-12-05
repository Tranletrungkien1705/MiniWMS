using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test Turbo-B Wave 3 phủ trọn 12 màn hình canonical:
/// 1. Rpt_Inv_InventoryBalance_ByInvCodeLeaf
/// 2. Rpt_Inv_InventoryBalance_ByStorageMonth
/// 3. Rpt_Inv_InventoryBalance_Extend
/// 4. Rpt_InvBalLot_MaxExpiredDateByInv
/// 5. Rpt_MapDeliveryOrder_ByInvFIOut
/// 6. Rpt_Summary_In_Out
/// 7. Rpt_Summary_In_Out_Sup_Pivot
/// 8. Rpt_Summary_In_Pivot
/// 9. Rpt_Summary_InAndReturnSup
/// 10. Rpt_Summary_QtyInvByPeriod
/// 11. Mst_Brand
/// 12. Sys_Access/GetFunction
/// </summary>
public class TurboBWave3Tests
{
    private static (AppDbContext db, IWmsService wms, ITurboBWave3Service w3, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var w3 = new TurboBWave3Service(db);
        return (db, wms, w3, conn);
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

    private static async Task<(string in2Code, string outDraftCode)> SeedFullScenarioAsync(AppDbContext db, IWmsService wms)
    {
        await TurboBSeeder.SeedAsync(db);
        await TurboBWave2Seeder.SeedAsync(db);
        await TurboBWave3Seeder.SeedAsync(db);

        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var wh2 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HCM", Name = "Kho TP.HCM" });

        db.Customers.Add(new Customer
        {
            CustomerCode = "NCC-01",
            CustomerCodeSys = "SYS-NCC-01",
            CustomerName = "Công ty Phụ tùng HTC",
            AreaCode = "MB",
            AreaName = "Miền Bắc",
            ProvinceCode = "HN",
            ProvinceName = "Hà Nội",
            FlagSupplier = true
        });
        await db.SaveChangesAsync();

        var p1 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", ProductCodeBase = "PT-LOC-DAU", ProductCodeRoot = "PT-LOC-DAU",
            Name = "Lọc dầu động cơ", ProductGrpCode = "BẢO DƯỠNG", Category = "BẢO DƯỠNG",
            Uom = "CAI", CostPrice = 100_000, SalePrice = 150_000, MinStock = 10, MaxStock = 200, FlagLot = true, FlagActive = true
        });
        var p2 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-ACQUY", ProductCodeUser = "PT-ACQUY", ProductCodeBase = "PT-ACQUY", ProductCodeRoot = "PT-ACQUY",
            Name = "Ắc quy 12V", ProductGrpCode = "ĐIỆN", Category = "ĐIỆN",
            Uom = "CAI", CostPrice = 1_000_000, SalePrice = 1_500_000, MinStock = 5, MaxStock = 100, FlagActive = true
        });

        var baseYear = DateTime.Today.Year;
        var janDate = new DateTime(baseYear, 1, 10);
        var febDate = new DateTime(baseYear, 2, 15);

        // Nhập KHO-HN: 50 cái PT-LOC-DAU (5,000,000) + 10 cái PT-ACQUY (10,000,000)
        var in1 = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.In, ToWarehouseId = wh1, Code = "PN-W3-01", InvType = "NHAP_MUA",
            BusinessGroupCode = "CN-MB", CustomerCode = "NCC-01", PartnerName = "Công ty Phụ tùng HTC",
            Date = janDate, CreatedBy = "kien"
        }, [(p1, 50, 100_000m, "LOT-2026-01"), (p2, 10, 1_000_000m, null)]);
        await wms.PostDocAsync(in1);
        var doc1 = await db.Docs.FirstAsync(d => d.Id == in1);
        doc1.ApprovedAt = janDate;

        // Nhập KHO-HCM: 20 cái PT-LOC-DAU (2,000,000)
        var in2 = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.In, ToWarehouseId = wh2, Code = "PN-W3-02", InvType = "NHAP_MUA",
            BusinessGroupCode = "CN-MN", CustomerCode = "NCC-01", PartnerName = "Công ty Phụ tùng HTC",
            Date = febDate, CreatedBy = "kien"
        }, [(p1, 20, 100_000m, "LOT-2026-02")]);
        await wms.PostDocAsync(in2);
        var doc2 = await db.Docs.FirstAsync(d => d.Id == in2);
        doc2.ApprovedAt = febDate;

        // Xuất KHO-HN: 10 cái PT-LOC-DAU
        var out1 = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.Out, FromWarehouseId = wh1, Code = "PX-W3-01", InvType = "XUAT_BAN",
            BusinessGroupCode = "CN-MB", CustomerCode = "NCC-01", PartnerName = "Công ty Phụ tùng HTC",
            AreaCode = "MB", Date = febDate, CreatedBy = "kien"
        }, [(p1, 10, 150_000m, "LOT-2026-01")]);
        await wms.PostDocAsync(out1);
        var doc3 = await db.Docs.FirstAsync(d => d.Id == out1);
        doc3.ApprovedAt = febDate;

        // Draft Out (block 5 cái PT-LOC-DAU) và Draft In (backorder 12 cái PT-LOC-DAU) + giao hôm nay (PENDING IsDelay)
        var outDraftId = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.Out, FromWarehouseId = wh1, Code = "PX-DRAFT-01", InvType = "XUAT_BAN",
            CustomerCode = "NCC-01", PartnerName = "Công ty Phụ tùng HTC", AreaCode = "MB",
            Date = DateTime.Today, CreatedBy = "kien"
        }, [(p1, 5, 150_000m, null)]);
        var outDraftDoc = await db.Docs.FirstAsync(d => d.Id == outDraftId);
        await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.In, ToWarehouseId = wh1, Code = "PN-DRAFT-01", InvType = "NHAP_MUA",
            CustomerCode = "NCC-01", PartnerName = "Công ty Phụ tùng HTC",
            Date = DateTime.Today, CreatedBy = "kien"
        }, [(p1, 12, 100_000m, null)]);

        // Lô tồn kho
        db.InvBalanceLots.Add(new InvBalanceLot
        {
            WarehouseId = wh1, ProductId = p1, InvCode = "KHO-HN", ProductLotNo = "LOT-2026-01",
            QtyTotalOk = 40m, ProductionDate = janDate, ExpiredDate = janDate.AddYears(2)
        });

        // Xuất trả NCC đã duyệt: 5 cái PT-LOC-DAU
        db.InvReturnSups.Add(new InvReturnSup
        {
            Code = "XT-W3-01", WarehouseId = wh1, CustomerCode = "NCC-01", CustomerName = "Công ty Phụ tùng HTC",
            Status = InvFormStatus.Approve, ApprovedAt = febDate,
            Lines = [new InvReturnSupLine { ProductId = p1, Qty = 5m, UpReturnSup = 100_000m, ValReturnSup = 500_000m }]
        });

        await db.SaveChangesAsync();
        return (doc2.Code, outDraftDoc.Code);
    }

    [Fact]
    public async Task Screens1_To_5_InventoryReports_ReturnAccurateData()
    {
        var (db, wms, w3, conn) = NewEnv();
        using (conn)
        {
            var (_, outDraftCode) = await SeedFullScenarioAsync(db, wms);

            // Màn 1: Rpt_Inv_InventoryBalance_ByInvCodeLeaf
            var r1 = await w3.GetRptInvInventoryBalanceByInvCodeLeafAsync(new RptInvBalanceByInvCodeLeafFilter
            {
                ReportDateUTC = new DateTime(DateTime.Today.Year, 12, 31)
            });
            Assert.Equal(2, r1.Page.TotalCount);
            // KHO-HN: 40*100k + 10*1M = 14,000,000; KHO-HCM: 20*100k = 2,000,000 -> total 16,000,000
            Assert.Equal(16_000_000m, r1.SumTotalValInv);
            Assert.Equal(100m, r1.SumInvPercent);

            // Màn 2: Rpt_Inv_InventoryBalance_ByStorageMonth
            var r2 = await w3.GetRptInvInventoryBalanceByStorageMonthAsync(new RptInvBalanceByStorageMonthFilter
            {
                ReportDateUTC = new DateTime(DateTime.Today.Year, 12, 31)
            });
            Assert.Equal(16_000_000m, r2.SumTotalValInv);
            Assert.True(r2.Page.TotalCount >= 2);

            // Màn 3: Rpt_Inv_InventoryBalance_Extend
            var r3 = await w3.GetRptInvInventoryBalanceExtendAsync(new RptInvBalanceExtendFilter
            {
                ReportDateUTC = new DateTime(DateTime.Today.Year, 12, 31),
                ProductCode = "PT-LOC-DAU"
            });
            var row3 = Assert.Single(r3.Items);
            Assert.Equal(60m, row3.QtyTotalOK);      // 50 + 20 - 10 = 60
            Assert.Equal(5m, row3.QtyBlockOK);       // Draft Out = 5
            Assert.Equal(55m, row3.QtyAvailOK);      // 60 - 5 = 55
            Assert.Equal(12m, row3.QtyBackOrder);    // Draft In = 12
            Assert.Equal(67m, row3.QtyStockExt);     // 55 + 12 = 67

            // Màn 4: Rpt_InvBalLot_MaxExpiredDateByInv
            var r4 = await w3.GetRptInvBalLotMaxExpiredDateByInvAsync(new RptInvBalLotMaxExpiredFilter
            {
                InvCodes = "KHO-HN",
                ProductCodeUser = "LOT-2026-01"
            });
            var row4 = Assert.Single(r4.Items);
            Assert.Equal(40m, row4.TotalQtyTotalOK);
            Assert.Equal("LOT-2026-01", row4.ProductLotNo);

            // Màn 5: Rpt_MapDeliveryOrder_ByInvFIOut
            var r5 = await w3.GetRptMapDeliveryOrderByInvFIOutAsync(new RptMapDeliveryOrderFilter
            {
                DateFrom = DateTime.Today.AddDays(-1),
                DateTo = DateTime.Today.AddDays(1),
                AreaCode = "MB"
            });
            var row5 = Assert.Single(r5.Page.Items);
            Assert.Equal(outDraftCode, row5.IF_InvOutNo);
            Assert.True(row5.IsDelay);
        }
    }

    [Fact]
    public async Task Screens6_To_10_SummaryAndPivotReports_ReturnAccurateData()
    {
        var (db, wms, w3, conn) = NewEnv();
        using (conn)
        {
            var (in2Code, _) = await SeedFullScenarioAsync(db, wms);
            var year = DateTime.Today.Year;

            // Màn 6: Rpt_Summary_In_Out
            var r6 = await w3.GetRptSummaryInOutAsync(new RptSummaryInOutFilter { YearRpt = year, ProductCodeUser = "PT-LOC-DAU" });
            var inRow = r6.Rows.Single(x => x.ActionRpt == "IN");
            var outRow = r6.Rows.Single(x => x.ActionRpt == "OUT");
            Assert.Equal(50m, inRow.TotalQtyT1);
            Assert.Equal(20m, inRow.TotalQtyT2);
            Assert.Equal(10m, outRow.TotalQtyT2);

            // Màn 7: Rpt_Summary_In_Out_Sup_Pivot
            var r7 = await w3.GetRptSummaryInOutSupPivotAsync(new RptSummaryInOutSupPivotFilter
            {
                ApprDTimeUTCFrom = new DateTime(year, 1, 1),
                ApprDTimeUTCTo = new DateTime(year, 12, 31),
                CustomerCodeSys = "SYS-NCC-01"
            });
            Assert.Equal(4, r7.TotalCount); // 2 line in1 + 1 line in2 + 1 line out1
            Assert.Contains(r7.Items, x => x.InventoryAction == "IN" && x.ProvinceName == "Hà Nội");
            Assert.Contains(r7.Items, x => x.InventoryAction == "OUT" && x.Qty == 10m);

            // Màn 8: Rpt_Summary_In_Pivot
            var r8 = await w3.GetRptSummaryInPivotAsync(new RptSummaryInPivotFilter
            {
                ApprDTimeUTCFrom = new DateTime(year, 1, 1),
                ApprDTimeUTCTo = new DateTime(year, 12, 31),
                InvCodes = "KHO-HCM"
            });
            var row8 = Assert.Single(r8.Items);
            Assert.Equal(in2Code, row8.DocNo);
            Assert.Equal(20m, row8.Qty);

            // Màn 9: Rpt_Summary_InAndReturnSup
            var r9 = await w3.GetRptSummaryInAndReturnSupAsync(new RptSummaryInAndReturnSupFilter
            {
                ApprDTimeUTCFrom = new DateTime(year, 1, 1),
                ApprDTimeUTCTo = new DateTime(year, 12, 31),
                ProductCodeUser = "PT-LOC-DAU"
            });
            var row9 = Assert.Single(r9.Items);
            Assert.Equal(70m, row9.TotalQtyIn);
            Assert.Equal(5m, row9.TotalQtyReturn);
            Assert.Equal(65m, row9.TotalQtyRemain);

            // Màn 10: Rpt_Summary_QtyInvByPeriod
            var r10 = await w3.GetRptSummaryQtyInvByPeriodAsync(new RptSummaryQtyInvByPeriodFilter
            {
                YearRpt = year,
                ProductCodeUser = "PT-LOC-DAU"
            });
            var row10 = Assert.Single(r10.Rows);
            Assert.Equal(50m, row10.QtyTotalInv_T1); // Cuối T1: 50
            Assert.Equal(60m, row10.QtyTotalInv_T2); // Cuối T2: 50 + 20 - 10 = 60
            Assert.Equal(60m, row10.QtyTotalInv_T12);
        }
    }

    [Fact]
    public async Task Screen11_12_MstBrand_CrudPartialPut_And_SysAccessMenuFunctions_And_SeederIdempotent()
    {
        var (db, _, w3, conn) = NewEnv();
        using (conn)
        {
            await TurboBSeeder.SeedAsync(db);
            await TurboBWave2Seeder.SeedAsync(db);
            await TurboBWave3Seeder.SeedAsync(db);
            // Chạy lần 2 để kiểm tra idempotent
            await TurboBWave3Seeder.SeedAsync(db);

            // Màn 11: Mst_Brand
            var exEmptyCode = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.CreateBrandAsync(new MstBrand { BrandCode = "", BrandName = "Test" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Brand_Create_InvalidBrandCode", exEmptyCode.ErrCode);

            var exEmptyName = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.CreateBrandAsync(new MstBrand { BrandCode = "TOYOTA", BrandName = "" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Brand_Create_InvalidBrandName", exEmptyName.ErrCode);

            var created = await w3.CreateBrandAsync(new MstBrand
            {
                BrandCode = "toyota",
                BrandName = "Toyota Genuine",
                NetworkBrandCode = "TOY-NET",
                Remark = "Phụ tùng Toyota chính hãng",
                FlagActive = true
            }, "kien");
            Assert.Equal("TOYOTA", created.BrandCode);

            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.CreateBrandAsync(new MstBrand { BrandCode = "TOYOTA", BrandName = "Dup" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Brand_CheckDB_BrandCodeExist", exDup.ErrCode);

            // Partial PUT anti-wipe: chỉ đổi BrandName, giữ nguyên NetworkBrandCode, Remark, FlagActive
            var updated = await w3.UpdateBrandAsync("TOYOTA", new MstBrandUpdateReq { BrandName = "Toyota Genuine Parts" }, "kien");
            Assert.Equal("Toyota Genuine Parts", updated.BrandName);
            Assert.Equal("TOY-NET", updated.NetworkBrandCode);
            Assert.Equal("Phụ tùng Toyota chính hãng", updated.Remark);
            Assert.True(updated.FlagActive);

            var search = await w3.SearchBrandsAsync(new MstMasterFilter { Q = "chinh hang" });
            Assert.Contains(search.Items, x => x.BrandCode == "TOYOTA");

            Assert.True((await w3.DeleteBrandAsync("TOYOTA", "kien")).Ok);
            var delMissing = await w3.DeleteBrandAsync("NO_SUCH_BRAND", "kien");
            Assert.False(delMissing.Ok);
            Assert.Equal("ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound", delMissing.ErrCode);

            // DeleteMulti
            await w3.CreateBrandAsync(new MstBrand { BrandCode = "KIA", BrandName = "Kia Genuine" }, "kien");
            await w3.CreateBrandAsync(new MstBrand { BrandCode = "MAZDA", BrandName = "Mazda Genuine" }, "kien");
            var delMultiCount = await w3.DeleteBrandsMultiAsync(["kia", "MAZDA", "UNKNOWN"], "kien");
            Assert.Equal(2, delMultiCount);

            // Màn 12: Sys_Access / GetFunction
            var menus = await w3.GetSysMenusAsync();
            Assert.Contains(menus, m => m.ObjectCode == "MENU_QL_NHANHIEU");

            var funcs = await w3.GetSysFuncsAsync();
            Assert.Contains(funcs, f => f.ObjectCode == "BTN_QL_NHANHIEU_TAO_MOI");

            var exNoMenu = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveMenuFunctionsAsync(new SysAccessMenuFuncSaveReq("MENU_KO_TON_TAI", ["BTN_QL_NHANHIEU_TAO_MOI"]), "kien"));
            Assert.Equal("ErridnInventory.Sys_Object_CheckDB_ObjectCodeNotFound", exNoMenu.ErrCode);

            var savedFuncs = await w3.SaveMenuFunctionsAsync(
                new SysAccessMenuFuncSaveReq("MENU_QL_NHANHIEU", ["btn_ql_nhanhieu_tao_moi", "BTN_QL_NHANHIEU_XOA", "BTN_QL_NHANHIEU_XOA"]),
                "kien");
            Assert.Equal(2, savedFuncs.Count);

            var assigned = await w3.GetMenuFunctionsAsync("MENU_QL_NHANHIEU");
            Assert.Equal(["BTN_QL_NHANHIEU_TAO_MOI", "BTN_QL_NHANHIEU_XOA"], assigned);

            var groups = await w3.GetMenuGroupAccessAsync("MENU_BC_TON_KHO");
            Assert.Contains(groups, g => g.GroupCode == "SYS_ADMIN");

            // Negative check FUNC missing/inactive
            var exNoFunc = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveMenuFunctionsAsync(new SysAccessMenuFuncSaveReq("MENU_QL_NHANHIEU", ["BTN_NO_EXIST"]), "kien"));
            Assert.Equal("ErridnInventory.Sys_Object_CheckDB_ObjectCodeNotFound", exNoFunc.ErrCode);

            db.SysObjects.Add(new SysObject { ObjectCode = "BTN_INACTIVE", ObjectName = "Inactive Func", ObjectType = "FUNC", FlagActive = false });
            await db.SaveChangesAsync();
            var exInactiveFunc = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveMenuFunctionsAsync(new SysAccessMenuFuncSaveReq("MENU_QL_NHANHIEU", ["BTN_INACTIVE"]), "kien"));
            Assert.Equal("ErridnInventory.Sys_Object_CheckDB_FlagActiveNotMatched", exInactiveFunc.ErrCode);
        }
    }

    [Fact]
    public async Task W2AuditFix_MinimumStorageTimeNo200Truncate_InactiveInvGuard_And_SysObjectGuards()
    {
        var (db, wms, _, conn) = NewEnv();
        using (conn)
        {
            await TurboBSeeder.SeedAsync(db);
            await TurboBWave2Seeder.SeedAsync(db);
            var w2 = new TurboBWave2Service(db);

            // Fix 1: >205 SKU không bị cắt cụt ở Rpt_Inv_InventoryBalance_Minimum & Rpt_Inv_InventoryBalance_StorageTime
            var whId = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-BIG", Name = "Kho lớn" });
            var lines = new List<(int prodId, int qty, decimal price, string? lot)>();
            for (var i = 1; i <= 205; i++)
            {
                var pid = await wms.CreateProductAsync(new Product
                {
                    Code = $"SKU-{i:000}", ProductCodeUser = $"SKU-{i:000}", Name = $"Sản phẩm {i:000}",
                    Uom = "CAI", CostPrice = 1000m, MinStock = 50, MaxStock = 500, FlagActive = true
                });
                lines.Add((pid, 10, 1000m, null));
            }
            var docId = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = whId, Date = DateTime.Today, CreatedBy = "kien" }, lines);
            await wms.PostDocAsync(docId);

            var minRes = await w2.GetRptInvInventoryBalanceMinimumAsync(new RptInvBalanceMinimumFilter { OnlyBelowMin = true, Page = 2, PageSize = 200 });
            Assert.Equal(205, minRes.TotalCount);
            Assert.Equal(5, minRes.Items.Count);

            var stRes = await w2.GetRptInvInventoryBalanceStorageTimeAsync(new RptInvBalanceStorageTimeFilter { Page = 2, PageSize = 200 });
            Assert.Equal(205, stRes.TotalCount);
            Assert.Equal(5, stRes.Items.Count);

            // Fix 2: Mst_UserMapInventory reject kho FlagActive == false
            db.MstInventories.Add(new MstInventory { InvCode = "KHO-NGUNG", InvName = "Kho ngừng", InvLevel = 1, FlagInOut = true, FlagActive = false });
            await db.SaveChangesAsync();
            var exInvInactive = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.SaveUserMapInventoryAsync(new UserMapInventorySaveReq { InvCode = "KHO-NGUNG", UserCodes = ["ADMIN"] }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Inventory_CheckDB_InventoryStatusNotMatched", exInvInactive.ErrCode);

            // Fix 3: Sys_Group SaveAccessByGroupAsync validate ObjectCode tồn tại & FlagActive == true
            var exObjNotFound = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.SaveAccessByGroupAsync(new SysGroupAccessSaveReq { GroupCode = "SYS_ADMIN", ObjectCodes = ["OBJ_KHONG_TON_TAI"] }, "kien"));
            Assert.Equal("ErridnInventory.Sys_Object_CheckDB_ObjectCodeNotFound", exObjNotFound.ErrCode);

            db.SysObjects.Add(new SysObject { ObjectCode = "OBJ_NGUNG", ObjectName = "Module ngừng", ObjectType = "MENU", FlagActive = false });
            await db.SaveChangesAsync();
            var exObjInactive = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.SaveAccessByGroupAsync(new SysGroupAccessSaveReq { GroupCode = "SYS_ADMIN", ObjectCodes = ["OBJ_NGUNG"] }, "kien"));
            Assert.Equal("ErridnInventory.Sys_Object_CheckDB_FlagActiveNotMatched", exObjInactive.ErrCode);
        }
    }
}
