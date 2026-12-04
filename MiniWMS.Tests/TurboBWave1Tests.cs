using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test Turbo-B Wave 1 phủ trọn 10 màn hình canonical:
/// 1. BindData_Rpt_InvF_InventoryOutDtl
/// 2. BindData_WG_Rpt_Inv_InventoryBalance
/// 3. BindData_WG_Rpt_Summary_In_Pivot
/// 4. BindData_WG_Rpt_Summary_Out_Pivot
/// 5. BindDataMst_ColumnConfigGroup
/// 6. BindDataMst_Inventory
/// 7. BindDataMst_InventoryLevelType
/// 8. BindDataMst_InventoryType
/// 9. BindDataMst_InvInType
/// 10. BindDataMst_InvOutType
/// </summary>
public class TurboBWave1Tests
{
    private static (AppDbContext db, IWmsService wms, ITurboBService tb, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var tb = new TurboBService(db, wms);
        return (db, wms, tb, conn);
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

    private static async Task<(int wh1, int wh2, int p1, int p2, string outCode)> SeedDocsAsync(AppDbContext db, IWmsService wms)
    {
        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var wh2 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HCM", Name = "Kho TP.HCM" });
        var p1 = await wms.CreateProductAsync(new Product { Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", Name = "Lọc dầu", ProductGrpCode = "Bảo dưỡng", Category = "Bảo dưỡng", Uom = "cái", CostPrice = 85_000, SalePrice = 150_000, FlagActive = true });
        var p2 = await wms.CreateProductAsync(new Product { Code = "PT-ACQUY", ProductCodeUser = "PT-ACQUY", Name = "Ắc quy 12V", ProductGrpCode = "Điện", Category = "Điện", Uom = "cái", CostPrice = 1_350_000, SalePrice = 1_950_000, FlagActive = true });

        var in1 = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.In, ToWarehouseId = wh1, Code = "PN-TB-01", InvType = "NHAP_MUA",
            Date = DateTime.Today, CreatedBy = "kien"
        }, [(p1, 100, 85_000m, null), (p2, 20, 1_350_000m, null)]);
        await wms.PostDocAsync(in1);

        var out1 = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.Out, FromWarehouseId = wh1, Code = "PX-TB-01", InvType = "XUAT_BAN",
            RefType = "RO", RefNo = "RO-9901", CustomerCode = "KH-01", PartnerName = "Xưởng DV",
            BusinessGroupCode = "CN-MB", Date = DateTime.Today, CreatedBy = "kien"
        }, [(p1, 12, 150_000m, null)]);
        await wms.PostDocAsync(out1);

        var outLine = await db.DocLines.FirstAsync(l => l.DocId == out1);
        outLine.UpInv = 85_000m;
        outLine.ActualLocation = "KHO-HN-A1";
        await db.SaveChangesAsync();

        var outDoc = await db.Docs.FirstAsync(d => d.Id == out1);
        return (wh1, wh2, p1, p2, outDoc.Code);
    }

    [Fact]
    public async Task Screen1_RptInvOutDtl_Filters_And_Totals()
    {
        var (db, wms, tb, conn) = NewEnv();
        using (conn)
        {
            var (_, _, _, _, outCode) = await SeedDocsAsync(db, wms);
            var res = await tb.GetRptInvOutDtlAsync(new RptInvOutDtlFilter
            {
                IF_InvOutNo = outCode.ToLowerInvariant(),
                RefType = "RO",
                BusinessGroupCode = "CN-MB"
            });
            Assert.Single(res.Page.Items);
            Assert.Equal(12m, res.SumQty);
            Assert.Equal(85_000m, res.SumUPInv);
            Assert.Equal(1_020_000m, res.SumTotalUPInv);
            Assert.Equal("KHO-HN-A1", res.Page.Items[0].LocationName);

            var empty = await tb.GetRptInvOutDtlAsync(new RptInvOutDtlFilter { RefType = "ORDERSO" });
            Assert.Empty(empty.Page.Items);
        }
    }

    [Fact]
    public async Task Screen2_3_4_DashboardWidgets_Balance_InPivot_OutPivot()
    {
        var (db, wms, tb, conn) = NewEnv();
        using (conn)
        {
            await SeedDocsAsync(db, wms);

            // Screen 2: WG_Rpt_Inv_InventoryBalance
            var bal = await tb.GetWgInventoryBalanceAsync(new WgInvBalanceFilter { InvCodes = ["KHO-HN"], Q = "Lọc" });
            Assert.Single(bal);
            Assert.Equal(88m, bal[0].QtyTotalOK);

            // Screen 3: WG_Rpt_Summary_In_Pivot
            var inPivot = await tb.GetWgSummaryInPivotAsync(new WgSummaryPivotFilter { InvCodes = ["KHO-HN"] });
            Assert.Equal(2, inPivot.Count);
            Assert.Equal(100m, inPivot.Single(x => x.ProductCode == "PT-LOC-DAU").Qty);

            // Screen 4: WG_Rpt_Summary_Out_Pivot
            var outPivot = await tb.GetWgSummaryOutPivotAsync(new WgSummaryPivotFilter { InvCodes = ["KHO-HN"] });
            Assert.Single(outPivot);
            Assert.Equal(12m, outPivot[0].Qty);
            Assert.Equal("OUT", outPivot[0].InventoryAction);
        }
    }

    [Fact]
    public async Task Screen5_MstColumnConfigGroup_CRUD_Validation_PartialUpdate()
    {
        var (_, _, tb, conn) = NewEnv();
        using (conn)
        {
            var exNeg = await Assert.ThrowsAsync<SkycicBizException>(() =>
                tb.CreateColumnConfigGroupAsync(new MstColumnConfigGroup { ColumnConfigGrpCode = "TEST", ColumnGrpName = "Test", ColumnGrpFormat = -1 }, "kien"));
            Assert.Equal("ErridnInventory.Mst_ColumnConfigGroup_Create_Invalid_GrpFormat", exNeg.ErrCode);

            var created = await tb.CreateColumnConfigGroupAsync(new MstColumnConfigGroup
            {
                ColumnConfigGrpCode = "QTY", ColumnGrpName = "Số lượng", ColumnGrpFormat = 2, ColumnGrpDesc = "Mô tả gốc", FlagActive = true
            }, "kien");
            Assert.Equal("QTY", created.ColumnConfigGrpCode);

            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                tb.CreateColumnConfigGroupAsync(new MstColumnConfigGroup { ColumnConfigGrpCode = "qty", ColumnGrpName = "Dup", ColumnGrpFormat = 1 }, "kien"));
            Assert.Equal("ErridnInventory.Mst_ColumnConfigGroup_CheckDB_ColumnConfigGrpCodeExist", exDup.ErrCode);

            // Partial PUT chỉ sửa ColumnGrpFormat không wipe ColumnGrpName / ColumnGrpDesc
            var updated = await tb.UpdateColumnConfigGroupAsync("QTY", new MstColumnConfigGroupUpdateReq { ColumnGrpFormat = 4 }, "kien");
            Assert.Equal(4, updated.ColumnGrpFormat);
            Assert.Equal("Số lượng", updated.ColumnGrpName);
            Assert.Equal("Mô tả gốc", updated.ColumnGrpDesc);

            var del = await tb.DeleteColumnConfigGroupAsync("QTY", "kien");
            Assert.True(del.Ok);
        }
    }

    [Fact]
    public async Task Screen6_7_8_MstInventory_LevelType_Type_Hierarchy_And_Guards()
    {
        var (_, _, tb, conn) = NewEnv();
        using (conn)
        {
            var lv = await tb.CreateInventoryLevelTypeAsync(new MstInventoryLevelType { InvLevelType = "LEAF", InvLevelTypeName = "Kho lá", FlagActive = true }, "kien");
            var tp = await tb.CreateInventoryTypeAsync(new MstInventoryType { InvType = "KHOCHINH", InvTypeName = "Kho chính", FlagActive = true }, "kien");
            Assert.Equal("LEAF", lv.InvLevelType);
            Assert.Equal("KHOCHINH", tp.InvType);

            var root = await tb.CreateMstInventoryAsync(new MstInventory { InvCode = "KHO-TONG", InvName = "Kho Tổng", InvLevelType = "LEAF", InvType = "KHOCHINH", FlagInOut = false, FlagActive = true }, "kien");
            var child = await tb.CreateMstInventoryAsync(new MstInventory { InvCode = "KHO-HN", InvCodeParent = "KHO-TONG", InvName = "Kho Hà Nội", InvLevelType = "LEAF", InvType = "KHOCHINH", InvAddress = "Hà Nội", FlagInOut = true, FlagActive = true }, "kien");
            Assert.Equal("KHO-TONG.KHO-HN", child.InvBuCode);
            Assert.Equal(root.InvLevel + 1, child.InvLevel);

            // Partial PUT chỉ đổi InvContactName, không wipe InvAddress / InvName
            var upd = await tb.UpdateMstInventoryAsync("KHO-HN", new MstInventoryUpdateReq { InvContactName = "Nguyễn Văn A" }, "kien");
            Assert.Equal("Nguyễn Văn A", upd.InvContactName);
            Assert.Equal("Hà Nội", upd.InvAddress);
            Assert.Equal("Kho Hà Nội", upd.InvName);

            // Chặn ngừng hoạt động kho cha khi còn kho con active
            var exChild = await Assert.ThrowsAsync<SkycicBizException>(() =>
                tb.UpdateMstInventoryAsync("KHO-TONG", new MstInventoryUpdateReq { FlagActive = false }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Inventory_Update_ExistInvChildActive", exChild.ErrCode);
        }
    }

    [Fact]
    public async Task Screen9_10_InvInType_InvOutType_CRUD_And_LinkedDocDeleteGuard()
    {
        var (db, wms, tb, conn) = NewEnv();
        using (conn)
        {
            await SeedDocsAsync(db, wms);

            await tb.CreateInvInTypeAsync(new MstInvInType { InvInType = "NHAP_MUA", InvInTypeName = "Nhập mua", FlagActive = true, FlagStatistic = true }, "kien");
            await tb.CreateInvOutTypeAsync(new MstInvOutType { InvOutType = "XUAT_BAN", InvOutTypeName = "Xuất bán", FlagActive = true, FlagStatistic = true }, "kien");

            // Đã liên kết Docs -> không cho phép xóa
            var delInBlocked = await tb.DeleteInvInTypeAsync("NHAP_MUA", "kien");
            Assert.False(delInBlocked.Ok);
            Assert.Equal("ErridnInventory.Mst_InvInType_Delete_InvInTypeNotAllowDelete", delInBlocked.ErrCode);

            var delOutBlocked = await tb.DeleteInvOutTypeAsync("XUAT_BAN", "kien");
            Assert.False(delOutBlocked.Ok);
            Assert.Equal("ErridnInventory.Mst_InvOutType_Delete_InvOutTypeNotAllowDelete", delOutBlocked.ErrCode);

            // Loại chưa liên kết -> tạo, sửa partial, xóa ok
            await tb.CreateInvOutTypeAsync(new MstInvOutType { InvOutType = "XUAT_HUY", InvOutTypeName = "Xuất hủy", FlagActive = true, FlagStatistic = false }, "kien");
            var updOut = await tb.UpdateInvOutTypeAsync("XUAT_HUY", new MstInvOutTypeUpdateReq { FlagActive = false }, "kien");
            Assert.False(updOut.FlagActive);
            Assert.Equal("Xuất hủy", updOut.InvOutTypeName);
            Assert.True((await tb.DeleteInvOutTypeAsync("XUAT_HUY", "kien")).Ok);
        }
    }

    [Fact]
    public async Task TurboBSeeder_Idempotent_OnSqlite()
    {
        var (db, _, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            await Seeder.SeedAsync(db);
            Assert.True(await db.MstColumnConfigGroups.CountAsync() >= 4);
            Assert.True(await db.MstInventories.CountAsync() >= 4);
            Assert.True(await db.MstInventoryLevelTypes.CountAsync() >= 4);
            Assert.True(await db.MstInventoryTypes.CountAsync() >= 3);
            Assert.True(await db.MstInvInTypes.CountAsync() >= 4);
            Assert.True(await db.MstInvOutTypes.CountAsync() >= 4);
        }
    }
}
