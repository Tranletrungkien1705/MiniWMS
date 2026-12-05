using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Controllers;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test phủ toàn bộ 10 màn hình Wave 5 + 3 nhóm vá Audit Queue Wave 4:
/// - W4 Fixes: checkbox order / multi-order GetProductSearchOrder / FinishAudit MOVE + ActualLocation sync + partial PUT MoveOrdType.
/// - W5 Screens 1..10: InvIn Search/Delete/CN, InvInQR, InvInLot (+Approve->InvBalanceLot), InvInSerial (+Approve->InvBalanceSerial),
///   InvOut Search/Delete, InvOut Profile+AttachFile (partial PUT), InvOut TonKho allocation, InvCusReturn Search/Delete,
///   InvMoveOrd ShowPopupLo, InvAudit GetTonKhoNoKK + QuickAdd.
/// </summary>
public class Wave5Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2, IWave3Service w3, IWave4Service w4, IWave5Service w5, SqliteConnection conn) NewEnv()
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
        var w4 = new Wave4Service(db, wms);
        var w5 = new Wave5Service(db, wms, inv);
        return (db, wms, inv, w2, w3, w4, w5, conn);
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

    private static async Task<(int wh1, int wh2, int p1, int p2)> SeedBaseAsync(AppDbContext db, IWmsService wms)
    {
        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var wh2 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HCM", Name = "Kho TP.HCM" });
        var p1 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", Name = "Lọc dầu", Uom = "cái",
            CostPrice = 100_000m, SalePrice = 180_000m, FlagLot = true, FlagActive = true, ValConvert = 1m
        });
        var p2 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-ACQUY", ProductCodeUser = "PT-ACQUY", Name = "Ắc quy", Uom = "bình",
            CostPrice = 1_200_000m, SalePrice = 1_850_000m, FlagSerial = true, FlagActive = true, ValConvert = 1m
        });

        var inId = await wms.CreateDocAsync(new StockDoc
        {
            Type = DocType.In, ToWarehouseId = wh1, Code = "PN-SEED-001", InvType = "NHAP_MUA",
            CustomerCode = "NCC-HTC", PartnerName = "Hyundai Thành Công", BusinessGroupCode = "CN-MB",
            Date = DateTime.Today.AddDays(-10)
        }, [(p1, 20, 100_000m, "LOT-A1"), (p2, 5, 1_200_000m, null)]);
        await wms.PostDocAsync(inId);

        db.InvBalanceLots.Add(new InvBalanceLot
        {
            WarehouseId = wh1, InvCode = "KHO-HN", ProductId = p1, ProductLotNo = "LOT-A1",
            QtyTotalOk = 20m, QtyAvailOk = 20m, UpdatedAt = DateTime.Now
        });
        await db.SaveChangesAsync();
        return (wh1, wh2, p1, p2);
    }

    [Fact]
    public async Task AuditFixQueueW4_MultiOrder_FinishAuditMove_ActualLocationSync_PartialPutMoveOrdType()
    {
        var (db, wms, inv, w2, w3, w4, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, wh2, p1, p2) = await SeedBaseAsync(db, wms);

            // 1. Multi-order GetProductSearchOrder: chọn dòng thuộc đơn hàng thứ 2 mà không hardcode OrderNo[0]
            var so1 = new SalesOrder { OrderNo = "SO-001", OrderNoSys = "SYS-SO-001", OrderType = "ORDERSO", WarehouseId = wh1, CustomerCode = "KH-1", CustomerName = "Khách 1", Status = InvFormStatus.Approve };
            so1.Lines.Add(new SalesOrderLine { ProductId = p1, UnitCode = "cái", QtyAppr = 5m, UpSell = 180_000m });
            var so2 = new SalesOrder { OrderNo = "SO-002", OrderNoSys = "SYS-SO-002", OrderType = "ORDERSO", WarehouseId = wh1, CustomerCode = "KH-2", CustomerName = "Khách 2", Status = InvFormStatus.Approve };
            so2.Lines.Add(new SalesOrderLine { ProductId = p2, UnitCode = "bình", QtyAppr = 2m, UpSell = 1_850_000m });
            db.SalesOrders.AddRange(so1, so2);
            await db.SaveChangesAsync();

            var px = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH-2" }, null, "kien");
            var pickRes = await w3.AddOrderProductsToInvOutAsync(px.Id, "", "", [new OrderLinePickReq { OrderNo = "SO-002", OrderType = "ORDERSO", ProductId = p2, Qty = 2m }], "kien");
            Assert.True(pickRes.Ok);
            var pxReloaded = await inv.GetInvOutAsync(px.Id);
            Assert.Equal("SO-002", pxReloaded!.RefNo);
            Assert.Single(pxReloaded.Lines);
            Assert.Equal(p2, pxReloaded.Lines[0].ProductId);

            // 2. FinishAuditAsync nhánh MOVE sinh InvMoveOrd gắn InvAudNo
            var aud = await w3.SaveAuditAsync(new InvAudit { Code = "KK-MOVE-01", WarehouseId = wh1, Remark = "Kiểm kê MOVE" },
                [new InvAuditLine { ProductId = p1, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-B2", QtyInit = 10m, QtyActual = 10m, UpAudit = 100_000m, FlagExist = true, FlagAudit = true }],
                autoPopulateFromStock: false, "kien");
            Assert.True((await w3.ApproveAuditAsync(aud.Id, "kien")).Ok);
            var fin = await w3.FinishAuditAsync(aud.Id, "kien");
            Assert.True(fin.Ok);
            var moveFromAudit = await db.InvMoveOrds.Include(m => m.Lines).FirstOrDefaultAsync(m => m.InvAudNo == "KK-MOVE-01");
            Assert.NotNull(moveFromAudit);
            Assert.Equal("AUDIT_MOVE", moveFromAudit!.MoveOrdType);
            Assert.Equal("KHO-HN-A1", moveFromAudit.Lines[0].InvCodeOut);
            Assert.Equal("KHO-HN-B2", moveFromAudit.Lines[0].InvCodeIn);

            // 3. SyncCusReturnLineFromInstAsync đồng bộ ActualLocation từ InvCodeInActual của Lô
            var cr = await w2.SaveCusReturnAsync(new InvCusReturn { Code = "KH-LOC-01", WarehouseId = wh1, CustomerCode = "KH-1" }, null, "kien");
            await w3.SaveCusReturnLotAsync(cr.Id, new InvCusReturnLot { ProductId = p1, ProductLotNo = "LOT-RET-1", InvCodeInActual = "KHO-HN-VIP", Qty = 3m }, "kien");
            var crAfter = await w2.GetCusReturnAsync(cr.Id);
            Assert.Equal("KHO-HN-VIP", crAfter!.Lines.Single().ActualLocation);

            // 4. Partial PUT InvMoveOrd giữ nguyên MoveOrdType khi request omit MoveOrdType
            var mo = await w4.SaveMoveOrdAsync(new InvMoveOrd { Code = "DC-PARTIAL-01", MoveOrdType = "NOI_BO_KHO", FromWarehouseId = wh1, ToWarehouseId = wh2 },
                [new InvMoveOrdLine { ProductId = p1, Qty = 2m }], null, null, "kien");
            var ctrl = new Wave4ApiController(w4, w3, wms);
            var putRes = await ctrl.UpdateMoveOrd(mo.Id, new MoveOrdSaveReq { FromWarehouseId = wh1, ToWarehouseId = wh2, Remark = "Ghi chú mới" });
            Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(putRes);
            var moAfter = await w4.GetMoveOrdAsync(mo.Id);
            Assert.Equal("NOI_BO_KHO", moAfter!.MoveOrdType);
            Assert.Equal("Ghi chú mới", moAfter.Remark);
        }
    }

    [Fact]
    public async Task Wave5_Screens1To4_InvIn_Search_QR_Lot_Serial_And_ApproveSync()
    {
        var (db, wms, inv, _, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, p2) = await SeedBaseAsync(db, wms);

            // Tạo phiếu nhập Nháp mới với 2 dòng hàng
            var doc = await inv.SaveInvInAsync(new StockDoc
            {
                ToWarehouseId = wh1, Code = "PN-W5-001", InvType = "NHAP_MUA",
                CustomerCode = "NCC-HTC", PartnerName = "Hyundai Thành Công", Note = "Nhập test Wave 5"
            }, [
                new StockDocLine { ProductId = p1, Quantity = 6, UnitPrice = 100_000m, VatRate = 10m },
                new StockDocLine { ProductId = p2, Quantity = 2, UnitPrice = 1_200_000m, VatRate = 10m }
            ], "kien");

            // Màn 1: Search exact + UpdBusinessGroupCode + Delete guard on Posted
            var found = await w5.SearchInvInPagedAsync(new InvInSearchFilter { IfInvInNo = "PN-W5-001", PageSize = 10 });
            Assert.Single(found.Items);
            var bgRes = await w5.UpdInvInBusinessGroupCodeAsync([doc.Id], "CN-TEST", "kien");
            Assert.True(bgRes.Ok);
            Assert.Equal("CN-TEST", (await inv.GetInvInAsync(doc.Id))!.BusinessGroupCode);

            var seedDoc = await db.Docs.FirstAsync(d => d.Type == DocType.In && d.Status == DocStatus.Posted);
            var delBlocked = await w5.DeleteInvInAsync(seedDoc.Id, "kien");
            Assert.False(delBlocked.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched", delBlocked.ErrCode);

            // Màn 2: QR code add + dup guard + delete
            var qr1 = await w5.AddInvInQrAsync(doc.Id, new InvInQrInput { ProductId = p2, QrCode = "QR-W5-001", BoxNo = "B1", CanNo = "C1" }, "kien");
            Assert.Equal("QR-W5-001", qr1.QrCode);
            Assert.True((await inv.GetInvInAsync(doc.Id))!.FlagQr);
            var exDupQr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.AddInvInQrAsync(doc.Id, new InvInQrInput { ProductId = p2, QrCode = "QR-W5-001" }, "kien"));
            Assert.Equal("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound", exDupQr.ErrCode);

            // Màn 3: Lots sum mismatch guard -> valid save
            var exLotSum = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveInvInLotsAsync(doc.Id, p1, [new InvInLotInput { ProductId = p1, ProductLotNo = "LOT-W5-1", Qty = 4m }], "kien"));
            Assert.Equal("ErridnInventory.myCheck_InvF_InventoryIn_TotalQtyLot_QtyLOTNoEqualQtyDtl", exLotSum.ErrCode);

            var lots = await w5.SaveInvInLotsAsync(doc.Id, p1, [
                new InvInLotInput { ProductId = p1, ProductLotNo = "LOT-W5-1", Qty = 4m, InvCodeInActual = "KHO-HN-A1" },
                new InvInLotInput { ProductId = p1, ProductLotNo = "LOT-W5-2", Qty = 2m, InvCodeInActual = "KHO-HN-A1" }
            ], "kien");
            Assert.Equal(2, lots.Count);

            // Màn 4: Serials count mismatch guard -> valid save
            var exSerCnt = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveInvInSerialsAsync(doc.Id, p2, [new InvInSerialInput { ProductId = p2, SerialNo = "SN-W5-01" }], "kien"));
            Assert.Equal("ErridnInventory.myCheck_InvF_InventoryIn_TotalQtySerial_QtySerialNoEqualQtyDtl", exSerCnt.ErrCode);

            var sers = await w5.SaveInvInSerialsAsync(doc.Id, p2, [
                new InvInSerialInput { ProductId = p2, SerialNo = "SN-W5-01", InvCodeInActual = "KHO-HN-A1" },
                new InvInSerialInput { ProductId = p2, SerialNo = "SN-W5-02", InvCodeInActual = "KHO-HN-A1" }
            ], "kien");
            Assert.Equal(2, sers.Count);

            // ApproveInvInAsync tự động đồng bộ InvBalanceLots & InvBalanceSerials
            var appr = await inv.ApproveInvInAsync(doc.Id, "kien");
            Assert.True(appr.Ok);
            Assert.Equal(4m, (await db.InvBalanceLots.FirstAsync(b => b.ProductLotNo == "LOT-W5-1")).QtyTotalOk);
            Assert.Equal("AVAILABLE", (await db.InvBalanceSerials.FirstAsync(b => b.SerialNo == "SN-W5-01")).Status);
        }
    }

    [Fact]
    public async Task Wave5_Screens5To10_InvOut_Profile_TonKho_CusReturn_MoveOrdLo_AuditNoKK()
    {
        var (db, wms, inv, w2, w3, w4, w5, conn) = NewEnv();
        using (conn)
        {
            var (wh1, wh2, p1, p2) = await SeedBaseAsync(db, wms);

            // Màn 5, 6, 7: InvOut Search, Profile + partial PUT, ShowTonKho allocation
            var px = await inv.SaveInvOutAsync(new StockDoc
            {
                FromWarehouseId = wh1, Code = "PX-W5-001", InvType = "XUAT_BAN",
                CustomerCode = "KH-01", PartnerName = "Khách Test", ProfileStatus = "0", Note = "Ghi chú ban đầu"
            }, [new StockDocLine { ProductId = p1, Quantity = 3, UnitPrice = 180_000m }], "kien");

            var outPaged = await w5.SearchInvOutPagedAsync(new InvOutSearchFilter { IfInvOutNo = "PX-W5-001", ProfileStatus = "0" });
            Assert.Single(outPaged.Items);

            // Màn 7: TonKho allocation + over-stock guard (khi phiếu còn PENDING)
            var tkView = await w5.GetInvOutTonKhoAsync(px.Id, p1);
            Assert.NotNull(tkView);
            Assert.True(tkView!.Locations.Count > 0);
            var overAlloc = await w5.AllocateInvOutTonKhoAsync(px.Id, p1, [new InvOutTonKhoAllocInput { InvCode = tkView.Locations[0].InvCode, QtyOut = 999m }], "kien");
            Assert.False(overAlloc.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryOut_ApprX", overAlloc.ErrCode);

            var okAlloc = await w5.AllocateInvOutTonKhoAsync(px.Id, p1, [new InvOutTonKhoAllocInput { InvCode = tkView.Locations[0].InvCode, QtyOut = 4m }], "kien");
            Assert.True(okAlloc.Ok);
            Assert.Equal(4, (await inv.GetInvOutAsync(px.Id))!.Lines.Single(l => l.ProductId == p1).Quantity);

            // Màn 6: Profile save bị chặn khi PENDING -> sau khi APPROVE cho phép cập nhật + partial PUT anti-wipe
            var exDraftProf = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveInvOutProfileAsync(px.Id, "1", "Chưa duyệt", null, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched", exDraftProf.ErrCode);
            Assert.True((await inv.ApproveInvOutAsync(px.Id, "kien")).Ok);

            await w5.SaveInvOutProfileAsync(px.Id, "1", "Đã nhận hồ sơ",
                [new InvOutAttachFileInput { AttachFileName = "BB_GiaoHang.pdf", AttachFilePath = "/files/bb.pdf", AttachFileSpec = "application/pdf", FlagActive = true }], "kien");
            var partialProf = await w5.SaveInvOutProfileAsync(px.Id, "1", null, null, "kien", isPartialUpdate: true);
            Assert.Equal("Đã nhận hồ sơ", partialProf.Doc.Note);
            Assert.Single(partialProf.Files);
            Assert.Equal("application/pdf", partialProf.Files[0].AttachFileSpec);

            // Màn 8: InvCusReturn Search & Delete
            var cr = await w2.SaveCusReturnAsync(new InvCusReturn { Code = "KH-W5-001", WarehouseId = wh1, CustomerCode = "KH-01" }, null, "kien");
            var crPaged = await w5.SearchCusReturnsPagedAsync(new CusReturnSearchFilter { IfInvCusReturnNo = "KH-W5-001" });
            Assert.Single(crPaged.Items);
            Assert.True((await w5.DeleteCusReturnAsync(cr.Id, "kien")).Ok);

            // Màn 9: InvMoveOrd ShowPopupLo
            var mo = await w4.SaveMoveOrdAsync(new InvMoveOrd { Code = "DC-W5-001", FromWarehouseId = wh1, ToWarehouseId = wh2 },
                [new InvMoveOrdLine { ProductId = p1, Qty = 5m, InvCodeOut = "KHO-HN", InvCodeIn = "KHO-HCM" }], null, null, "kien");
            var moLots = await w5.SaveMoveOrdLotsAsync(mo.Id, p1,
                [new MoveOrdLotInput { ProductId = p1, ProductLotNo = "LOT-A1", Qty = 5m, InvCodeOut = "KHO-HN", InvCodeIn = "KHO-HCM" }], "kien");
            Assert.Single(moLots);
            var moView = await w5.GetMoveOrdLotsAsync(mo.Id);
            Assert.Single(moView!.AssignedLots);
            Assert.True((await w5.DeleteMoveOrdLotAsync(mo.Id, moLots[0].Id, "kien")).Ok);

            // Màn 10: InvAudit GetTonKhoNoKK & QuickAdd
            var aud = await w3.SaveAuditAsync(new InvAudit { Code = "KK-W5-001", WarehouseId = wh1 },
                null, autoPopulateFromStock: true, "kien");
            var noKk = await w5.GetAuditTonKhoNoKKAsync(aud.Id, null, null);
            Assert.Contains(noKk, r => r.ProductId == p1); // FlagAudit = false
            Assert.Contains(noKk, r => r.ProductId == p2); // FlagAudit = false

            await w5.QuickAddAuditNoKKAsync(aud.Id, p2, "KHO-HN", 5m, "kien");
            var noKkAfter = await w5.GetAuditTonKhoNoKKAsync(aud.Id, null, null);
            Assert.DoesNotContain(noKkAfter, r => r.ProductId == p2);
            Assert.Contains(noKkAfter, r => r.ProductId == p1);
        }
    }
}
