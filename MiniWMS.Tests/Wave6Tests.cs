using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Controllers;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test phủ toàn bộ 8 mục Audit Fix Queue W5 + 12 màn hình Wave 6:
/// 1. InvOutFg/Approve, 2. InvIn/AuthenticationInformation, 3. InvOut/BindData_Ord_OrderSO,
/// 4. InvOut/BindData_Ser_RO, 5. InvAudit/BindDataInvF_InvAudit, 6. Map_UserInNotifyType (anti-wipe hidden & uncheck-all),
/// 7. MstBrand, 8-10. Report (InventoryBalance, Extend, MapDeliveryOrder), 11. InvReturnSup/Combo, 12. InvOut/ComboAppr.
/// </summary>
public class Wave6Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2, IWave3Service w3, IWave4Service w4, IWave5Service w5, IWave6Service w6, SqliteConnection conn) NewEnv()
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
        var w6 = new Wave6Service(db, w3, w4, w5, inv);
        return (db, wms, inv, w2, w3, w4, w5, w6, conn);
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

    [Fact]
    public async Task Wave5AuditFixQueue_All8Items_Verified()
    {
        var (db, wms, inv, w2, w3, w4, w5, _, conn) = NewEnv();
        using (conn)
        {
            var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
            var wh2 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HCM", Name = "Kho TP.HCM" });
            var p1 = await wms.CreateProductAsync(new Product
            {
                Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", Name = "Lọc dầu", Uom = "cái",
                CostPrice = 100_000m, SalePrice = 180_000m, FlagLot = true, FlagActive = true
            });

            // Nhập 20 cái vào KHO-HN-A1 và duyệt
            var inSeed = await inv.SaveInvInAsync(new StockDoc
            {
                ToWarehouseId = wh1, Code = "PN-FIX-001", InvType = "NHAP_MUA", CustomerCode = "NCC-1",
                RefNo = "REF-FIX-888", RefNoSys = "SYS-REF-888", RefType = "PURCHASE", InvoiceDate = new DateTime(2026, 8, 10)
            }, [new StockDocLine { ProductId = p1, Quantity = 20, UnitPrice = 100_000m, ActualLocation = "KHO-HN-A1" }], "kien");
            Assert.True((await inv.ApproveInvInAsync(inSeed.Id, "kien")).Ok);

            // 1. InvIn/Index: LIKE IfInvInNo & RefNo + ProductCode + InvoiceDate
            var inSearch = await w5.SearchInvInPagedAsync(new InvInSearchFilter
            {
                IfInvInNo = "FIX-001", RefNo = "FIX-888", ProductCode = "LOC-DAU",
                InvoiceDateFrom = new DateTime(2026, 8, 1), InvoiceDateTo = new DateTime(2026, 8, 20)
            });
            Assert.Single(inSearch.Items);

            // 2. InvIn/Lo: cho phép cùng ProductLotNo tại 2 vị trí InvCodeInActual khác nhau
            var inDraft = await inv.SaveInvInAsync(new StockDoc
            {
                ToWarehouseId = wh1, Code = "PN-FIX-002", InvType = "NHAP_MUA", CustomerCode = "NCC-1"
            }, [new StockDocLine { ProductId = p1, Quantity = 10, UnitPrice = 100_000m }], "kien");
            var lots2Loc = await w5.SaveInvInLotsAsync(inDraft.Id, p1, [
                new InvInLotInput { ProductId = p1, ProductLotNo = "LOT-SAME", InvCodeInActual = "KHO-HN-A1", Qty = 6m },
                new InvInLotInput { ProductId = p1, ProductLotNo = "LOT-SAME", InvCodeInActual = "KHO-HN-B2", Qty = 4m }
            ], "kien");
            Assert.Equal(2, lots2Loc.Count);

            // 3. InvOut/Index: UpdBusinessGroupCode
            var px = await inv.SaveInvOutAsync(new StockDoc
            {
                FromWarehouseId = wh1, Code = "PX-FIX-001", InvType = "XUAT_BAN", CustomerCode = "KH-1"
            }, [new StockDocLine { ProductId = p1, Quantity = 5, UnitPrice = 180_000m }], "kien");
            Assert.True((await w5.UpdInvOutBusinessGroupCodeAsync([px.Id], "CN-MB", "kien")).Ok);
            Assert.Equal("CN-MB", (await inv.GetInvOutAsync(px.Id))!.BusinessGroupCode);

            // 5. InvOut/TonKho: group + sum QtyOut theo InvCode chặn gửi 2 phần tử trùng InvCode vượt tồn
            var dupLocOver = await w5.AllocateInvOutTonKhoAsync(px.Id, p1, [
                new InvOutTonKhoAllocInput { InvCode = "KHO-HN-A1", QtyOut = 12m },
                new InvOutTonKhoAllocInput { InvCode = "KHO-HN-A1", QtyOut = 12m }
            ], "kien");
            Assert.False(dupLocOver.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryOut_ApprX", dupLocOver.ErrCode);

            // 4. InvOut/Profile: chặn PENDING, cho phép APPROVE/CANCEL
            var profBlocked = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveInvOutProfileAsync(px.Id, "1", "Test", null, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched", profBlocked.ErrCode);
            Assert.True((await inv.ApproveInvOutAsync(px.Id, "kien")).Ok);
            var profOk = await w5.SaveInvOutProfileAsync(px.Id, "1", "Đã duyệt", null, "kien");
            Assert.Equal("1", profOk.Doc.ProfileStatus);

            // 6. InvCusReturn/Index: LIKE IfInvCusReturnNo & OrderNo + ProductCode
            await w2.SaveCusReturnAsync(new InvCusReturn
            {
                Code = "KH-FIX-99", WarehouseId = wh1, CustomerCode = "KH-1", OrderNo = "ORD-FIX-99"
            }, [new InvCusReturnLine { ProductId = p1, Qty = 1m, UpCusReturn = 180_000m }], "kien");
            var crFound = await w5.SearchCusReturnsPagedAsync(new CusReturnSearchFilter
            {
                IfInvCusReturnNo = "FIX-99", OrderNo = "FIX-99", ProductCode = "LOC-DAU"
            });
            Assert.Single(crFound.Items);

            // 7. InvMoveOrd/Lo: balLot == null phải bị chặn (không cho lưu lô ma)
            var mo = await w4.SaveMoveOrdAsync(new InvMoveOrd
            {
                Code = "DC-FIX-001", FromWarehouseId = wh1, ToWarehouseId = wh2
            }, [new InvMoveOrdLine { ProductId = p1, Qty = 3m, InvCodeOut = "KHO-HN-A1", InvCodeIn = "KHO-HCM" }], null, null, "kien");
            var exGhostLot = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveMoveOrdLotsAsync(mo.Id, p1, [new MoveOrdLotInput { ProductId = p1, ProductLotNo = "GHOST-LOT", InvCodeOut = "KHO-HN-A1", Qty = 3m }], "kien"));
            Assert.Equal("ErridnInventory.InvF_MoveOrd_SaveX_MoveOrdInstLotNotFound", exGhostLot.ErrCode);

            // 8. InvAudit/TonKhoNoKK: 404 khi auditId không tồn tại + MOVE branch
            var w5Api = new Wave5ApiController(w5, inv);
            var notFoundRes = await w5Api.GetAuditTonKhoNoKK(99999, null, null);
            Assert.IsType<NotFoundObjectResult>(notFoundRes);

            var aud = await w3.SaveAuditAsync(new InvAudit { Code = "KK-FIX-01", WarehouseId = wh1 },
                [
                    new InvAuditLine { ProductId = p1, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1", QtyInit = 15m, QtyActual = 15m, FlagExist = true },
                    new InvAuditLine { ProductId = p1, InvCodeInit = "KHO-HN-B2", InvCodeActual = "KHO-HN-B2", QtyInit = 5m, QtyActual = 5m, FlagExist = true }
                ], false, "kien");
            aud.Lines[1].FlagAudit = false;
            await db.SaveChangesAsync();
            var moveLine = await w5.QuickAddAuditNoKKAsync(aud.Id, p1, "KHO-HN-C3", 5m, "kien");
            Assert.Equal("MOVE", moveLine.InventoryAction);
            Assert.Equal("KHO-HN-B2", moveLine.InvCodeInit);
            Assert.Equal("KHO-HN-C3", moveLine.InvCodeActual);
        }
    }

    [Fact]
    public async Task Wave6_Screens1To6_OutFg_AuthQr_OrdSO_SerRO_BatchAudit_NotifyAntiWipe()
    {
        var (db, wms, inv, _, w3, _, w5, w6, conn) = NewEnv();
        using (conn)
        {
            var wh = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
            var p1 = await wms.CreateProductAsync(new Product { Code = "PT-01", ProductCodeUser = "PT-01", Name = "Lọc dầu", CostPrice = 100_000m, SalePrice = 150_000m });

            // 1. InvOutFg Approve + partial PUT anti-wipe
            var fg = await w6.SaveOutFgAsync(0, new OutFgSaveInput
            {
                Code = "PXTP-W6-01", FormOutType = "KHONG_MAVACH", PlateNo = "29H-111.22", CustomerName = "ĐL A",
                Lines = [new OutFgLineInput { ProductId = p1, PartCode = "PT-01", Qty = 5m }]
            }, false, "kien");
            var fgPut = await w6.SaveOutFgAsync(fg.Id, new OutFgSaveInput { Remark = "Cập nhật ghi chú" }, true, "kien");
            Assert.Equal("KHONG_MAVACH", fgPut.FormOutType);
            Assert.Equal("29H-111.22", fgPut.PlateNo);

            var noSel = await w6.ApproveOutFgAsync(fg.Id, [], "kien");
            Assert.False(noSel.Ok);
            Assert.Equal("ErroriNOSInBrand.InvF_InventoryOutFG_Save_InvFInventoryOutFGDtlTblNotFound", noSel.ErrCode);

            var okAppr = await w6.ApproveOutFgAsync(fg.Id, [fg.Lines[0].Id], "kien");
            Assert.True(okAppr.Ok);
            Assert.Equal(InvFormStatus.Approve, (await w6.GetOutFgAsync(fg.Id))!.Status);

            var reAppr = await w6.ApproveOutFgAsync(fg.Id, null, "kien");
            Assert.False(reAppr.Ok);
            Assert.Equal("ErroriNOSInBrand.InvF_InventoryOutFG_CheckDB_StatusNotMatched", reAppr.ErrCode);

            // 2. AuthenticationInformation parse & add QR
            var pn = await inv.SaveInvInAsync(new StockDoc { ToWarehouseId = wh, Code = "PN-W6-01", InvType = "NHAP_MUA", CustomerCode = "NCC-1" },
                [new StockDocLine { ProductId = p1, Quantity = 5, UnitPrice = 100_000m }], "kien");
            var qrs = await w6.ParseAndAddQrAsync(pn.Id, p1, "QRCode=QR-W6-99;BoxNo=B9;CanNo=C9", null, null, "LOT-9", "CA-2", "KCS-2", "kien");
            Assert.Single(qrs);
            Assert.Equal("QR-W6-99", qrs[0].QrCode);
            Assert.Equal("B9", qrs[0].BoxNo);
            Assert.Equal("C9", qrs[0].CanNo);

            // 3 & 4. Ord_OrderSO & Ser_RO search + link
            db.SalesOrders.Add(new SalesOrder
            {
                OrderNo = "SO-W6-01", OrderNoSys = "SYS-SO-W6-01", OrderType = "ORDERSO",
                CustomerCode = "KH-SO", CustomerName = "Khách SO", OrderCF01 = "HD-01", OrderCF03 = "VIN123456",
                Status = InvFormStatus.Approve, CreatedBy = "kien", ApprDTimeUTC = DateTime.Now
            });
            await db.SaveChangesAsync();
            var soRes = await w6.SearchOrdOrderSoPagedAsync(new OrdOrderSoSearchFilter { OrderNo = "SO-W6-01" });
            Assert.Single(soRes.Items);

            var ro = await w6.SaveSerRoAsync(0, new SerRoSaveInput { RoNo = "RO-W6-01", PlateNo = "30H-999", CustomerName = "Khách RO" }, false, "kien");
            var roPut = await w6.SaveSerRoAsync(ro.Id, new SerRoSaveInput { FlagStop = true }, true, "kien");
            Assert.Equal("30H-999", roPut.PlateNo);
            Assert.True(roPut.FlagStop);

            var px = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh, Code = "PX-W6-01", InvType = "XUAT_BAN", CustomerCode = "KH-1" },
                [new StockDocLine { ProductId = p1, Quantity = 1, UnitPrice = 150_000m }], "kien");
            Assert.True((await w6.LinkSerRoToInvOutAsync(px.Id, "RO-W6-01", "kien")).Ok);
            Assert.Equal("RO-W6-01", (await inv.GetInvOutAsync(px.Id))!.RefNo);

            // 5. BatchAuditActionAsync
            var aud = await w3.SaveAuditAsync(new InvAudit { Code = "KK-W6-01", WarehouseId = wh },
                [new InvAuditLine { ProductId = p1, InvCodeInit = "KHO-HN", InvCodeActual = "KHO-HN", QtyInit = 0, QtyActual = 0, FlagAudit = true }], false, "kien");
            Assert.True((await w6.BatchAuditActionAsync([aud.Id], "APPROVE", "kien")).Ok);
            Assert.Equal(InvFormStatus.Approve, (await w3.GetAuditAsync(aud.Id))!.Status);

            // 6. Map_UserInNotifyType: không wipe ô đang ẩn + hỗ trợ uncheck-all
            db.MstNotifyTypes.AddRange(
                new MstNotifyType { NotifyType = "INV_IN", NotifyDesc = "Nhập" },
                new MstNotifyType { NotifyType = "INV_OUT", NotifyDesc = "Xuất" });
            db.MstManageNotifies.AddRange(
                new MstManageNotify { UserCode = "u1@test.vn", UserName = "User 1", Mst = "MST-1" },
                new MstManageNotify { UserCode = "u2@test.vn", UserName = "User 2 (Hidden)", Mst = "MST-2" });
            db.MapUserInNotifyTypes.AddRange(
                new MapUserInNotifyType { UserCode = "u1@test.vn", NotifyType = "INV_IN", FlagNotify = true },
                new MapUserInNotifyType { UserCode = "u2@test.vn", NotifyType = "INV_IN", FlagNotify = true },
                new MapUserInNotifyType { UserCode = "u2@test.vn", NotifyType = "INV_OUT", FlagNotify = true });
            await db.SaveChangesAsync();

            // Lọc MST-1 => u2 bị ẩn; bỏ chọn tất cả (uncheck-all) trên u1
            var vm = await w6.GetNotifyMatrixAsync("MST-1", null);
            Assert.Single(vm.Users);
            var saveUncheckAll = await w6.SaveNotifyMatrixAsync([], ["u1@test.vn"], "kien");
            Assert.True(saveUncheckAll.Ok);

            // u1 phải chuyển thành false hết, u2 đang ẩn vẫn giữ nguyên true!
            Assert.False((await db.MapUserInNotifyTypes.FirstAsync(m => m.UserCode == "u1@test.vn" && m.NotifyType == "INV_IN")).FlagNotify);
            Assert.True((await db.MapUserInNotifyTypes.FirstAsync(m => m.UserCode == "u2@test.vn" && m.NotifyType == "INV_IN")).FlagNotify);
            Assert.True((await db.MapUserInNotifyTypes.FirstAsync(m => m.UserCode == "u2@test.vn" && m.NotifyType == "INV_OUT")).FlagNotify);
        }
    }

    [Fact]
    public async Task Wave6_Screens7To12_Brand_Reports_Combo_ComboAppr_And_CheckboxOrder()
    {
        var (db, wms, inv, _, _, _, _, w6, conn) = NewEnv();
        using (conn)
        {
            var wh = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
            var p1 = await wms.CreateProductAsync(new Product { Code = "PT-LOC", ProductCodeUser = "PT-LOC", Name = "Lọc dầu", Uom = "cái", CostPrice = 100_000m, SalePrice = 150_000m, MinStock = 5, MaxStock = 50 });
            var cb = await wms.CreateProductAsync(new Product { Code = "CB-01", ProductCodeUser = "CB-01", Name = "Combo 1", ProductType = "COMBO", Uom = "bộ", CostPrice = 200_000m, SalePrice = 300_000m });
            db.PrdBoms.Add(new PrdBom { ProductParentId = cb, ProductCodeParent = "CB-01", ProductId = p1, ProductCode = "PT-LOC", Qty = 2m, FlagActive = true });
            await db.SaveChangesAsync();

            // 7. MstBrand CRUD + partial PUT anti-wipe + DeleteMulti
            var b = await w6.SaveBrandAsync(new MstBrandInput { BrandCode = "HYU", BrandName = "Hyundai", Remark = "OEM" }, true, false, "kien");
            var bPut = await w6.SaveBrandAsync(new MstBrandInput { BrandCode = "HYU", Remark = "OEM Updated" }, false, true, "kien");
            Assert.Equal("Hyundai", bPut.BrandName);
            Assert.True(bPut.FlagActive);
            Assert.True((await w6.DeleteMultiBrandsAsync(["HYU"], "kien")).Ok);
            Assert.Null(await w6.GetBrandByCodeAsync("HYU"));

            // Seed stock for reports
            var pnPosted = await inv.SaveInvInAsync(new StockDoc { ToWarehouseId = wh, Code = "PN-RPT-1", InvType = "NHAP_MUA", CustomerCode = "NCC-1", Date = DateTime.Today.AddDays(-5) },
                [new StockDocLine { ProductId = p1, Quantity = 30, UnitPrice = 100_000m, ActualLocation = "KHO-HN-A1" }], "kien");
            Assert.True((await inv.ApproveInvInAsync(pnPosted.Id, "kien")).Ok);

            var pnDraft = await inv.SaveInvInAsync(new StockDoc { ToWarehouseId = wh, Code = "PN-RPT-2", InvType = "NHAP_MUA", CustomerCode = "NCC-1", Date = DateTime.Today },
                [new StockDocLine { ProductId = p1, Quantity = 10, UnitPrice = 100_000m }], "kien");
            var pxDraft = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh, Code = "PX-RPT-1", InvType = "XUAT_BAN", CustomerCode = "KH-1", Date = DateTime.Today },
                [new StockDocLine { ProductId = p1, Quantity = 4, UnitPrice = 150_000m, ActualLocation = "KHO-HN-A1" }], "kien");

            // 8. InventoryBalance
            var bal = await w6.GetInventoryBalanceReportAsync(new RptBalanceFilter { WarehouseId = wh, FlagViewIncode = "0" });
            Assert.Single(bal.Rows);
            Assert.Equal(30m, bal.Rows[0].QtyTotalOk);
            Assert.Equal(4m, bal.Rows[0].QtyBlockOk);
            Assert.Equal(26m, bal.Rows[0].QtyAvailOk);

            // 9. InventoryBalance_Extend
            var ext = await w6.GetInventoryBalanceExtendReportAsync(new RptBalanceFilter { WarehouseId = wh });
            Assert.Single(ext);
            Assert.Equal(10m, ext[0].QtyBackOrder);
            Assert.Equal(36m, ext[0].QtyStockExt); // 26 avail + 10 backorder

            // 10. MapDeliveryOrder + DateDiffIsInvalid guard
            var exDate = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.GetMapDeliveryOrderReportAsync(DateTime.Today, DateTime.Today.AddDays(-1)));
            Assert.Equal("ErridnInventory.Rpt_MapDeliveryOrder_ByInvFIOutX_DateDiffIsInvalid", exDate.ErrCode);
            var rptDel = await w6.GetMapDeliveryOrderReportAsync(DateTime.Today.AddDays(-2), DateTime.Today.AddDays(2));
            Assert.Single(rptDel.Rows);
            Assert.Contains(DateTime.Today.ToString("yyyy-MM-dd"), rptDel.Rows[0].DelayDates);

            // 11. InvReturnSup/Combo
            var rs = await inv.SaveReturnSupAsync(new InvReturnSup { Code = "RT-CB-01", WarehouseId = wh, CustomerCode = "NCC-1" }, null, "kien");
            var bomRows = await w6.GetBomComboAsync("CB-01", wh, 3m);
            Assert.Single(bomRows);
            Assert.Equal(6m, bomRows[0].QtyInCombo); // 2 * 3
            var appRes = await w6.ApplyBomComboToReturnSupAsync(rs.Id, "CB-01", 3m, null, "kien");
            Assert.True(appRes.Ok);
            Assert.Equal(6m, (await inv.GetReturnSupAsync(rs.Id))!.Lines.Single().Qty);

            // 12. InvOut/ComboAppr
            var pxCb = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh, Code = "PX-CB-01", InvType = "XUAT_BAN", CustomerCode = "KH-1" },
                [new StockDocLine { ProductId = cb, Quantity = 2, UnitPrice = 300_000m, ProductCodeRoot = "CB-01" }], "kien");
            var (docOut, comboRows) = await w6.GetInvOutComboApprAsync(pxCb.Id, "CB-01");
            Assert.NotNull(docOut);
            Assert.Single(comboRows);
            Assert.Equal(4m, comboRows[0].Qty); // fallback Prd_BOM: 2 * 2
        }

        // Kiểm tra toàn bộ Views/.cshtml: không đảo checkbox với hidden false & không có inline onclick chứa '@'
        var viewsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Views"));
        if (Directory.Exists(viewsDir))
        {
            foreach (var file in Directory.GetFiles(viewsDir, "*.cshtml", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                Assert.DoesNotContain("onclick=\"@", text);
                var lines = text.Split('\n');
                for (int i = 0; i + 1 < lines.Length; i++)
                {
                    if (lines[i].Contains("type=\"hidden\"") && lines[i].Contains("value=\"false\"") && lines[i + 1].Contains("type=\"checkbox\""))
                        Assert.Fail($"Checkbox đảo sau hidden false tại {Path.GetFileName(file)}:{i + 1}");
                }
            }
        }
    }
}
