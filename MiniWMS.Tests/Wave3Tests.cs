using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test phủ toàn bộ 6 màn hình Wave 3:
/// 1. Lst_Product, 2. ProductInformation (CusReturn Lot/Serial), 3. LoKiemKe,
/// 4. GetProductSearchOrder, 5. SerialKiemKe, 6. ExportCross,
/// và các bản vá Auditor Wave 2.
/// </summary>
public class Wave3Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2, IWave3Service w3, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var inv = new InvOperationsService(db, wms);
        var w2 = new Wave2Service(db, wms);
        var w3 = new Wave3Service(db, wms, inv, w2);
        return (db, wms, inv, w2, w3, conn);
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

    private static async Task<(int wh1, int wh2, int p1, int p2)> SeedBase(AppDbContext db, IWmsService wms)
    {
        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var wh2 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HCM", Name = "Kho TP.HCM" });
        var p1 = await wms.CreateProductAsync(new Product { Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", Name = "Lọc dầu", ProductGrpCode = "Bảo dưỡng", Category = "Bảo dưỡng", Uom = "cái", CostPrice = 100_000, SalePrice = 180_000, FlagLot = true, FlagActive = true });
        var p2 = await wms.CreateProductAsync(new Product { Code = "PT-ACQUY", ProductCodeUser = "PT-ACQUY", Name = "Ắc quy 12V", ProductGrpCode = "Điện", Category = "Điện", Uom = "cái", CostPrice = 1_200_000, SalePrice = 1_850_000, FlagSerial = true, FlagActive = true });
        var inId = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = wh1 }, [(p1, 50, 100_000m, "LOT-01"), (p2, 10, 1_200_000m, null)]);
        await wms.PostDocAsync(inId);
        db.InvBalanceLots.Add(new InvBalanceLot { WarehouseId = wh1, InvCode = "KHO-HN-A1", ProductId = p1, ProductLotNo = "LOT-01", QtyTotalOk = 50m, ProductionDate = DateTime.Today.AddMonths(-1), ExpiredDate = DateTime.Today.AddMonths(12) });
        db.InvBalanceSerials.AddRange(
            new InvBalanceSerial { WarehouseId = wh1, InvCode = "KHO-HN-A1", ProductId = p2, SerialNo = "SN-AQ-001", Status = "AVAILABLE" },
            new InvBalanceSerial { WarehouseId = wh1, InvCode = "KHO-HN-A1", ProductId = p2, SerialNo = "SN-AQ-002", Status = "AVAILABLE" });
        await db.SaveChangesAsync();
        return (wh1, wh2, p1, p2);
    }

    [Fact]
    public async Task Wave3_LstProduct_ExactAndLikeSearch_Stock_And_QuickAdd()
    {
        var (db, wms, inv, _, w3, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, p2) = await SeedBase(db, wms);

            var exact = await w3.SearchProductsForOutAsync(new ProductOutFilter { ProductCode = "PT-LOC-DAU", WarehouseId = wh1 });
            Assert.Single(exact.Items);
            Assert.Equal(50, exact.Items[0].QtyTotalOk);

            var like = await w3.SearchProductsForOutAsync(new ProductOutFilter { Q = "ắc quy", ProductGrpCode = "Điện", WarehouseId = wh1 });
            Assert.Single(like.Items);
            Assert.Equal(p2, like.Items[0].Id);
            Assert.Equal(10, like.Items[0].QtyTotalOk);

            var outDoc = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" }, null, "kien");
            var addRes = await w3.QuickAddProductToInvOutAsync(outDoc.Id, p1, 4, null, "KHO-HN-A1", "LOT-01", null, "kien");
            Assert.True(addRes.Ok);
            var reloaded = await inv.GetInvOutAsync(outDoc.Id);
            Assert.Single(reloaded!.Lines);
            Assert.Equal(4, reloaded.Lines[0].Quantity);
            Assert.Equal(180_000m, reloaded.Lines[0].UnitPrice);
        }
    }

    [Fact]
    public async Task Wave3_ProductInformation_CusReturn_LotSerial_And_Guards()
    {
        var (db, wms, _, w2, w3, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, p2) = await SeedBase(db, wms);
            var cr = await w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1" },
                [new InvCusReturnLine { ProductId = p1, Qty = 3, UpCusReturn = 180_000m }], "kien");

            var lot = await w3.SaveCusReturnLotAsync(cr.Id, new InvCusReturnLot { ProductId = p1, ProductLotNo = "LOT-RET-01", Qty = 3m }, "kien");
            Assert.Equal("LOT-RET-01", lot.ProductLotNo);

            var ser = await w3.SaveCusReturnSerialAsync(cr.Id, new InvCusReturnSerial { ProductId = p2, SerialNo = "SN-RET-01" }, "kien");
            Assert.Equal("SN-RET-01", ser.SerialNo);

            // Trùng Serial trên cùng phiếu trả -> bị chặn
            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveCusReturnSerialAsync(cr.Id, new InvCusReturnSerial { ProductId = p2, SerialNo = "sn-ret-01" }, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnInstSerialTbl_SerialNoExistDtl", exDup.ErrCode);

            // Kiểm tra đồng bộ về InvCusReturnLine
            var crBeforeAppr = await w2.GetCusReturnAsync(cr.Id);
            Assert.Equal(2, crBeforeAppr!.Lines.Count);
            Assert.Contains(crBeforeAppr.Lines, l => l.ProductId == p1 && l.FlagLot && (l.LotNo ?? "").Contains("LOT-RET-01"));
            Assert.Contains(crBeforeAppr.Lines, l => l.ProductId == p2 && l.FlagSerial && (l.SerialNo ?? "").Contains("SN-RET-01"));

            // Duyệt phiếu KH trả hàng -> khóa thêm Lô mới & đồng bộ tồn Lô/Serial
            Assert.True((await w2.ApproveCusReturnAsync(cr.Id, "kien")).Ok);
            Assert.Contains(await w3.ListBalanceLotsAsync(wh1, p1), l => l.ProductLotNo == "LOT-RET-01" && l.QtyTotalOk == 3m);
            Assert.Contains(await w3.ListBalanceSerialsAsync(wh1, p2), s => s.SerialNo == "SN-RET-01" && s.Status == "AVAILABLE");
            var exStatus = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveCusReturnLotAsync(cr.Id, new InvCusReturnLot { ProductId = p1, ProductLotNo = "LOT-RET-02", Qty = 1m }, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidStatus", exStatus.ErrCode);
        }
    }

    [Fact]
    public async Task Wave3_LoKiemKe_Actions_ViewOnly_And_ApproveReconcilesBalance()
    {
        var (db, wms, _, _, w3, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, p2) = await SeedBase(db, wms);
            var audit = await w3.SaveAuditAsync(new InvAudit { WarehouseId = wh1, Remark = "KK Lô test" }, null, autoPopulateFromStock: true, "kien");
            var lotRow = audit.Lots.Single(l => l.ProductId == p1 && l.ProductLotNo == "LOT-01");
            Assert.Equal(50m, lotRow.QtyInit);

            // viewonly = true phải chặn
            var exViewOnly = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.UpsertAuditLotAsync(audit.Id, p1, new InvAuditLotInput { Id = lotRow.Id, QtyActual = 47m }, viewOnly: true, "kien"));
            Assert.Equal("ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched", exViewOnly.ErrCode);

            // Kiểm thực tế thiếu 3 (50 -> 47) => InventoryAction = OUT
            var updated = await w3.UpsertAuditLotAsync(audit.Id, p1, new InvAuditLotInput { Id = lotRow.Id, QtyActual = 47m, InvCodeActual = "KHO-HN-A1" }, viewOnly: false, "kien");
            Assert.Equal("OUT", updated.InventoryAction);
            Assert.Equal(-3m, updated.DiffQty);

            // Duyệt (Approve): chuyển trạng thái Approve, chưa điều chỉnh tồn kho cho tới Finish
            var appr = await w3.ApproveAuditAsync(audit.Id, "kien");
            Assert.True(appr.Ok);
            Assert.Equal(50, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);

            // Còn dòng FlagAudit = false (p2 chưa kiểm) -> Finish bị chặn với ExistFlagAudit
            var finBlocked = await w3.FinishAuditAsync(audit.Id, "kien");
            Assert.False(finBlocked.Ok);
            Assert.Equal("ErridnInventory.InvF_InvAudit_Finish_InvF_InvAuditDtlTbl_ExistFlagAudit", finBlocked.ErrCode);

            // Đánh dấu p2 đã kiểm -> Finish cân bằng tồn thật (50 -> 47)!
            var w4 = new Wave4Service(db, wms);
            var line2 = (await w3.GetAuditAsync(audit.Id))!.Lines.Single(l => l.ProductId == p2);
            await w4.ExecuteAuditActionAsync(audit.Id, [new AuditActionLineInput { LineId = line2.Id, ProductId = p2, QtyActual = line2.QtyInit, FlagAudit = true }], "kien");

            var fin = await w3.FinishAuditAsync(audit.Id, "kien");
            Assert.True(fin.Ok);
            Assert.Equal(47, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);
            var reloaded = await w3.GetAuditAsync(audit.Id);
            Assert.Equal(InvFormStatus.Finish, reloaded!.Status);
            Assert.False(string.IsNullOrWhiteSpace(reloaded.PostedOutDocCode));
        }
    }

    [Fact]
    public async Task Wave3_GetProductSearchOrder_LiveRemainingQty_And_OverOrderBlocked()
    {
        var (db, wms, inv, _, w3, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, _) = await SeedBase(db, wms);
            var so = await w3.CreateSalesOrderAsync(
                new SalesOrder { OrderNo = "SO-W3-001", OrderType = "ORDERSO", CustomerCode = "KH1", CustomerName = "Khách 1", WarehouseId = wh1 },
                [new SalesOrderLine { ProductId = p1, QtyAppr = 20m, UpSell = 180_000m }], "kien");

            // Đã xuất 12 cái trên phiếu xuất APPROVE gắn RefNo = SO-W3-001
            var px1 = await inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1", RefType = "ORDERSO", RefNo = so.OrderNo, RefNoSys = so.OrderNoSys },
                [new StockDocLine { ProductId = p1, Quantity = 12, UnitPrice = 180_000m }], "kien");
            Assert.True((await inv.ApproveInvOutAsync(px1.Id, "kien")).Ok);

            var rows = await w3.SearchOrderProductsAsync(new OrderProductSearchFilter { RefNo = "SO-W3-001", RefType = "ORDERSO", WarehouseId = wh1 });
            Assert.Single(rows);
            Assert.Equal(20m, rows[0].QtyAppr);
            Assert.Equal(12m, rows[0].QtyInvOut);
            Assert.Equal(8m, rows[0].QtyInvOutAvail);
            Assert.Equal(38, rows[0].QtyTotalOk);

            // Nạp vào PX nháp mới: chọn 9 > 8 còn lại -> chặn!
            var pxDraft = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" }, null, "kien");
            var overRes = await w3.AddOrderProductsToInvOutAsync(pxDraft.Id, "SO-W3-001", "ORDERSO", [new OrderLinePickReq { ProductId = p1, Qty = 9m }], "kien");
            Assert.False(overRes.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues", overRes.ErrCode);

            // Chọn 8 hợp lệ -> thành công & có UpInv = CostPrice (100_000)
            var okRes = await w3.AddOrderProductsToInvOutAsync(pxDraft.Id, "SO-W3-001", "ORDERSO", [new OrderLinePickReq { ProductId = p1, Qty = 8m }], "kien");
            Assert.True(okRes.Ok);
            var pxLoaded = await inv.GetInvOutAsync(pxDraft.Id);
            Assert.Equal(100_000m, pxLoaded!.Lines.Single().UpInv);
        }
    }

    [Fact]
    public async Task Wave3_SerialKiemKe_Scan_DuplicateBlocked_NewSerialAdded_And_Approved()
    {
        var (db, wms, _, _, w3, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, p2) = await SeedBase(db, wms);
            var audit = await w3.SaveAuditAsync(new InvAudit { WarehouseId = wh1, Remark = "KK Serial test" }, null, autoPopulateFromStock: true, "kien");

            // Quét serial tồn hệ thống -> IsChecked=true, InventoryAction=NORMAL
            var s1 = await w3.ScanAuditSerialAsync(audit.Id, p2, "SN-AQ-001", "KHO-HN-A1", viewOnly: false, "kien");
            Assert.True(s1.IsChecked);
            Assert.Equal("NORMAL", s1.InventoryAction);

            // Quét trùng serial vừa quét -> chặn!
            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.ScanAuditSerialAsync(audit.Id, p2, "SN-AQ-001", "KHO-HN-A1", viewOnly: false, "kien"));
            Assert.Equal("ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditInstSerialTbl_SerialNoExistDtl", exDup.ErrCode);

            // Quét serial mới ngoài hệ thống -> FlagExist=false, InventoryAction=IN
            var sNew = await w3.ScanAuditSerialAsync(audit.Id, p2, "SN-AQ-NEW-99", "KHO-HN-A1", viewOnly: false, "kien");
            Assert.False(sNew.FlagExist);
            Assert.Equal("IN", sNew.InventoryAction);

            // Đánh dấu p1 đã kiểm để đủ điều kiện Finish
            var w4 = new Wave4Service(db, wms);
            var line1 = (await w3.GetAuditAsync(audit.Id))!.Lines.Single(l => l.ProductId == p1);
            await w4.ExecuteAuditActionAsync(audit.Id, [new AuditActionLineInput { LineId = line1.Id, ProductId = p1, QtyActual = line1.QtyInit, FlagAudit = true }], "kien");

            Assert.True((await w3.ApproveAuditAsync(audit.Id, "kien")).Ok);
            Assert.True((await w3.FinishAuditAsync(audit.Id, "kien")).Ok);
            var bals = await w3.ListBalanceSerialsAsync(wh1, p2);
            Assert.Contains(bals, b => b.SerialNo == "SN-AQ-NEW-99" && b.Status == "AVAILABLE");
            Assert.Contains(bals, b => b.SerialNo == "SN-AQ-002" && b.Status == "OUT"); // chưa quét => thiếu (OUT)
        }
    }

    [Fact]
    public async Task Wave3_ExportCross_RootGuards_PartialSplit_And_NoDoubleDeduction()
    {
        var (db, wms, inv, _, w3, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, _) = await SeedBase(db, wms);

            // Phiếu xuất gốc đã APPROVE (10 cái -> tồn giảm 50 -> 40)
            var root = await inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH-ROOT", PartnerName = "Khách gốc" },
                [new StockDocLine { ProductId = p1, Quantity = 10, UnitPrice = 180_000m, VatRate = 10m }], "kien");
            Assert.True((await inv.ApproveInvOutAsync(root.Id, "kien")).Ok);
            Assert.Equal(40, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);

            // Guard 1: Thiếu IF_InvOutNo_Root -> chặn
            var exNoRoot = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveAndApprExportCrossAsync(new StockDoc { CustomerCode = "DL1" }, [new StockDocLine { ProductId = p1, Quantity = 1 }], "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidIF_InvOutNo", exNoRoot.ErrCode);

            // Guard 2: Gắn OrderNo trên xuất chéo -> chặn
            var exOrder = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveAndApprExportCrossAsync(new StockDoc { InvOutNoRoot = root.Code, OrderNo = "SO-01", CustomerCode = "DL1" },
                    [new StockDocLine { ProductId = p1, Quantity = 2 }], "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_ExistOrderNoOutCheo", exOrder.ErrCode);

            // Guard 3: Vượt SL phiếu gốc (11 > 10) -> chặn
            var exOver = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w3.SaveAndApprExportCrossAsync(new StockDoc { InvOutNoRoot = root.Code, CustomerCode = "DL1" },
                    [new StockDocLine { ProductId = p1, Quantity = 11 }], "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot", exOver.ErrCode);

            // Tách một phần (4 cái) sang DL-HCM-01 -> sinh phiếu PXC mới đã APPROVE, giảm phiếu gốc 10 -> 6, TỒN KHO KHÔNG TRỪ LẦN 2 (vẫn 40!)
            var split = await w3.SaveAndApprExportCrossAsync(
                new StockDoc { InvOutNoRoot = root.Code, CustomerCode = "DL-HCM-01", PartnerName = "ĐL Miền Nam", InvCfCode01 = "XK-01" },
                [new StockDocLine { ProductId = p1, Quantity = 4 }], "kien");
            Assert.Equal(DocStatus.Posted, split.Status);
            Assert.Equal("XUATCHEO", split.InvType);
            Assert.Equal(wh1, split.FromWarehouseId);
            Assert.Null(split.ToWarehouseId);
            Assert.Equal(root.Code, split.InvOutNoRoot);
            Assert.Equal(4, split.TotalQty);
            Assert.Equal(6, (await inv.GetInvOutAsync(root.Id))!.TotalQty);
            Assert.Equal(40, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);

            // Chuyển toàn phần 6 còn lại sang khách mới -> cập nhật trực tiếp CustomerCode trên phiếu gốc, tồn vẫn 40
            var full = await w3.SaveAndApprExportCrossAsync(
                new StockDoc { InvOutNoRoot = root.Code, CustomerCode = "DL-FULL-02", PartnerName = "ĐL Toàn Phần" },
                [new StockDocLine { ProductId = p1, Quantity = 6 }], "kien");
            Assert.Equal(root.Id, full.Id);
            Assert.Equal("DL-FULL-02", full.CustomerCode);
            Assert.Equal(40, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);
        }
    }

    [Fact]
    public async Task Wave2_AuditorFixes_CusReturnHeaderRefCheck_WorksWithoutLines()
    {
        var (db, wms, inv, w2, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, _) = await SeedBase(db, wms);
            var px = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" },
                [new StockDocLine { ProductId = p1, Quantity = 5, UnitPrice = 180_000m }], "kien");
            await inv.ApproveInvOutAsync(px.Id, "kien");

            // Tạo phiếu trả 8 cái (chưa gắn RefNo)
            var cr = await w2.SaveCusReturnAsync(new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1" },
                [new InvCusReturnLine { ProductId = p1, Qty = 8, UpCusReturn = 180_000m }], "kien");

            // Đổi header gắn RefType=STOCKOUT & RefNo=px.Code (lines=null) -> phải chặn vì 8 > 5!
            var ex = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w2.SaveCusReturnAsync(new InvCusReturn { Id = cr.Id, WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = px.Code, RefNoSys = px.Code }, null, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturnAppr_InvalidQtyReturn", ex.ErrCode);
        }
    }
}
