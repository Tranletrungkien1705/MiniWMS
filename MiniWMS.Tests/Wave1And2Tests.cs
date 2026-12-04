using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test phủ toàn bộ bản vá Audit Wave 1 (chống xuất âm 2 dòng trùng SP, CheckQtyReturnOverQtyIn,
/// RefNo=>RefNoSys+RefType, UP=0, InvOut/UpdateInvoice, UpdateLine, exact code match không dính wildcard)
/// và toàn bộ nghiệp vụ Wave 2 (InvCusReturn + tăng tồn + chặn trả vượt PX, Mst_Product 50+ cột, Mst_Customer 45+ cột).
/// </summary>
public class Wave1And2Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var inv = new InvOperationsService(db, wms);
        var w2 = new Wave2Service(db, wms);
        return (db, wms, inv, w2, conn);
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

    private static async Task<(int wh1, int p1, int p2)> SeedBase(IWmsService wms)
    {
        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var p1 = await wms.CreateProductAsync(new Product { Code = "PT-01", ProductCodeUser = "PT-01", Name = "Lọc dầu", Uom = "cái", CostPrice = 100_000, SalePrice = 180_000, FlagActive = true });
        var p2 = await wms.CreateProductAsync(new Product { Code = "PT-02", ProductCodeUser = "PT-02", Name = "Bugi", Uom = "cái", CostPrice = 50_000, SalePrice = 90_000, FlagActive = true });
        return (wh1, p1, p2);
    }

    // ═══════════════════════════════════════════════════════════
    // WAVE 1 AUDIT FIX TESTS
    // ═══════════════════════════════════════════════════════════

    [Fact]
    public async Task Wave1_PostOut_DuplicateProductLines_ExceedingStock_Blocked()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            var inId = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = wh1 }, [(p1, 50, 100_000m, null)]);
            Assert.True((await wms.PostDocAsync(inId)).ok);

            // 2 dòng cùng p1: 30 + 30 = 60 > 50 tồn → PHẢI chặn!
            var outDoc = await inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" },
                [
                    new StockDocLine { ProductId = p1, Quantity = 30, UnitPrice = 180_000m },
                    new StockDocLine { ProductId = p1, Quantity = 30, UnitPrice = 180_000m }
                ], "tester");
            var res = await inv.ApproveInvOutAsync(outDoc.Id, "tester");
            Assert.False(res.Ok);
            Assert.Contains("Không đủ tồn", res.Msg);
            Assert.Equal(50, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);
        }
    }

    [Fact]
    public async Task Wave1_ReturnSup_DuplicateProductLines_ExceedingStock_Blocked()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            var inId = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = wh1 }, [(p1, 40, 100_000m, null)]);
            Assert.True((await wms.PostDocAsync(inId)).ok);

            var rt = await inv.SaveReturnSupAsync(
                new InvReturnSup { WarehouseId = wh1, CustomerCode = "NCC1" },
                [
                    new InvReturnSupLine { ProductId = p1, Qty = 25, UpReturnSup = 100_000m },
                    new InvReturnSupLine { ProductId = p1, Qty = 25, UpReturnSup = 100_000m }
                ], "tester");
            var res = await inv.ApproveReturnSupAsync(rt.Id, "tester");
            Assert.False(res.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryReturnSup_Appr", res.ErrCode);
        }
    }

    [Fact]
    public async Task Wave1_ReturnSup_OverQtyIn_Blocked_WithCanonicalCode()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            var pn = await inv.SaveInvInAsync(
                new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" },
                [new StockDocLine { ProductId = p1, Quantity = 10, UnitPrice = 100_000m }], "tester");
            Assert.True((await inv.ApproveInvInAsync(pn.Id, "tester")).Ok);

            // Trả 12 > 10 nhập trên pn → chặn ngay bằng ErridnInventory.myCheck_InvF_InventoryReturnSupDtl_CheckQtyReturnOverQtyIn
            var ex = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveReturnSupAsync(
                new InvReturnSup { WarehouseId = wh1, CustomerCode = "NCC1", InvInNo = pn.Code },
                [new InvReturnSupLine { ProductId = p1, Qty = 12, UpReturnSup = 100_000m }], "tester"));
            Assert.Equal("ErridnInventory.myCheck_InvF_InventoryReturnSupDtl_CheckQtyReturnOverQtyIn", ex.ErrCode);

            // Trả 6 hợp lệ → duyệt → còn lại 4 → trả tiếp 5 phải bị chặn!
            var rt1 = await inv.SaveReturnSupAsync(
                new InvReturnSup { WarehouseId = wh1, CustomerCode = "NCC1", InvInNo = pn.Code },
                [new InvReturnSupLine { ProductId = p1, Qty = 6, UpReturnSup = 100_000m }], "tester");
            Assert.True((await inv.ApproveReturnSupAsync(rt1.Id, "tester")).Ok);

            var ex2 = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveReturnSupAsync(
                new InvReturnSup { WarehouseId = wh1, CustomerCode = "NCC1", InvInNo = pn.Code },
                [new InvReturnSupLine { ProductId = p1, Qty = 5, UpReturnSup = 100_000m }], "tester"));
            Assert.Equal("ErridnInventory.myCheck_InvF_InventoryReturnSupDtl_CheckQtyReturnOverQtyIn", ex2.ErrCode);
        }
    }

    [Fact]
    public async Task Wave1_ReturnSup_DecimalQty_Blocked()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            var ex = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveReturnSupAsync(
                new InvReturnSup { WarehouseId = wh1, CustomerCode = "NCC1" },
                [new InvReturnSupLine { ProductId = p1, Qty = 1.5m, UpReturnSup = 100_000m }], "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues", ex.ErrCode);
        }
    }

    [Fact]
    public async Task Wave1_RefNo_Requires_RefNoSys_And_ValidRefType()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, _) = await SeedBase(wms);

            var exInSys = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveInvInAsync(
                new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1", RefNo = "REF-1", RefType = "ADJUST" }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryIn_SaveX_InvalidRefNoSys", exInSys.ErrCode);

            var exInType = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveInvInAsync(
                new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1", RefNo = "REF-1", RefNoSys = "SYS-1" }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryIn_SaveX_InvalidRefType", exInType.ErrCode);

            var exOutSys = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1", RefNo = "RO-1", RefType = "RO" }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefNoSys", exOutSys.ErrCode);

            // RETURNSUP đã bỏ khỏi ValidInvOutRefTypes theo Biz/Form.cs:54725-54732
            var exOutRetSup = await Assert.ThrowsAsync<SkycicBizException>(() => inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1", RefNo = "RT-1", RefNoSys = "SYS-RT-1", RefType = "RETURNSUP" }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveX_InvalidRefType", exOutRetSup.ErrCode);
        }
    }

    [Fact]
    public async Task Wave1_ExplicitZeroUnitPrice_Preserved_And_UpdateInvoice_UpdateLine()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            // Hàng tặng / bảo hành đơn giá = 0m tường minh KHÔNG được ghi đè thành CostPrice/SalePrice
            var pn = await inv.SaveInvInAsync(
                new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" },
                [new StockDocLine { ProductId = p1, Quantity = 10, UnitPrice = 0m, UnitPriceDesc = 0m, VatRate = 10m }], "tester");
            Assert.Equal(0m, pn.Lines.Single().UnitPrice);
            Assert.Equal(0m, pn.TotalValBeforeVat);

            // UpdateLine sửa SL & đơn giá & serialNo
            var upd = await inv.UpdateInvInLineAsync(pn.Id, pn.Lines.Single().Id, new StockDocLine
            {
                Quantity = 20, UnitPrice = 50_000m, UnitPriceDesc = 5_000m, VatRate = 10m, SerialNo = "SN-999"
            }, "tester");
            Assert.True(upd.Ok);
            var pnReload = await inv.GetInvInAsync(pn.Id);
            Assert.Equal(20, pnReload!.Lines.Single().Quantity);
            Assert.Equal("SN-999", pnReload.Lines.Single().SerialNo);
            Assert.Equal(100_000m, pnReload.TotalValDesc); // 20 * 5000 không bị ép về 0

            Assert.True((await inv.ApproveInvInAsync(pn.Id, "tester")).Ok);

            // InvOut với UPOut=0 và UpdateInvoice chỉ cho khi APPROVE
            var px = await inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" },
                [new StockDocLine { ProductId = p1, Quantity = 5, UnitPrice = 0m, UpInv = 0m }], "tester");
            Assert.Equal(0m, px.Lines.Single().UnitPrice);

            var invPending = await inv.UpdateInvOutInvoiceAsync(px.Id, "HD-01", DateTime.Today, "1K26", "CN-MB", "tester");
            Assert.False(invPending.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryOut_UpdInvoiceInfor", invPending.ErrCode);

            Assert.True((await inv.ApproveInvOutAsync(px.Id, "tester")).Ok);
            var invAppr = await inv.UpdateInvOutInvoiceAsync(px.Id, "HD-01", DateTime.Today, "1K26", "CN-MB", "tester");
            Assert.True(invAppr.Ok);
            var pxReload = await inv.GetInvOutAsync(px.Id);
            Assert.Equal("HD-01", pxReload!.InvoiceNo);
            Assert.Equal("1K26", pxReload.InvoiceSign);
        }
    }

    [Fact]
    public async Task Wave1_ExactCodeMatch_NoWildcardTrap()
    {
        var (_, wms, inv, _, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, _) = await SeedBase(wms);
            var d1 = await inv.SaveInvInAsync(new StockDoc { Code = "PNX01", ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" }, null, "tester");
            // Nếu dùng EF.Functions.Like thì "PN_01" sẽ khớp nhầm với "PNX01" vì '_' là wildcard! Exact match phải cho tạo bình thường.
            var d2 = await inv.SaveInvInAsync(new StockDoc { Code = "PN_01", ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" }, null, "tester");
            Assert.NotEqual(d1.Id, d2.Id);
        }
    }

    // ═══════════════════════════════════════════════════════════
    // WAVE 2 TESTS: InvF_InventoryCusReturn, Mst_Product, Mst_Customer
    // ═══════════════════════════════════════════════════════════

    [Fact]
    public async Task Wave2_CusReturn_Formula_And_Approve_IncreasesBalance()
    {
        var (_, wms, inv, w2, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            var pn = await inv.SaveInvInAsync(
                new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" },
                [new StockDocLine { ProductId = p1, Quantity = 100, UnitPrice = 100_000m }], "tester");
            Assert.True((await inv.ApproveInvInAsync(pn.Id, "tester")).Ok);

            var px = await inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" },
                [new StockDocLine { ProductId = p1, Quantity = 20, UnitPrice = 180_000m }], "tester");
            Assert.True((await inv.ApproveInvOutAsync(px.Id, "tester")).Ok);
            Assert.Equal(80, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);

            // KH trả 5 cái, giá 200k, giảm 20k/đv, VAT 10%:
            // ValCusReturn = 5 * (200k - 20k) = 900k; ValVAT = 90k; ValAfterDesc = 990k
            var cr = await w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = px.Code, RefNoSys = px.Code },
                [new InvCusReturnLine { ProductId = p1, Qty = 5, UpCusReturn = 200_000m, UpCusReturnDesc = 20_000m, VatRate = 10m }], "tester");
            Assert.Equal(900_000m, cr.TotalValCusReturn);
            Assert.Equal(100_000m, cr.TotalValCusReturnDesc);
            Assert.Equal(90_000m, cr.TotalValVat);
            Assert.Equal(990_000m, cr.TotalValCusReturnAfterDesc);

            // Duyệt phiếu KH trả hàng → tăng tồn 80 -> 85 (+5)
            var appr = await w2.ApproveCusReturnAsync(cr.Id, "tester");
            Assert.True(appr.Ok);
            var bal = (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty;
            Assert.Equal(85, bal);
            var reloaded = await w2.GetCusReturnAsync(cr.Id);
            Assert.Equal(InvFormStatus.Approve, reloaded!.Status);
            Assert.False(string.IsNullOrWhiteSpace(reloaded.PostedDocCode));

            // Hủy sau khi đã APPROVE bị chặn
            var can = await w2.CancelCusReturnAsync(cr.Id, "tester");
            Assert.False(can.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_Cancel", can.ErrCode);
        }
    }

    [Fact]
    public async Task Wave2_CusReturn_OverReturn_AgainstInvOut_Blocked()
    {
        var (_, wms, inv, w2, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);
            var pn = await inv.SaveInvInAsync(
                new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" },
                [new StockDocLine { ProductId = p1, Quantity = 50, UnitPrice = 100_000m }], "tester");
            await inv.ApproveInvInAsync(pn.Id, "tester");

            var px = await inv.SaveInvOutAsync(
                new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" },
                [new StockDocLine { ProductId = p1, Quantity = 10, UnitPrice = 180_000m }], "tester");
            await inv.ApproveInvOutAsync(px.Id, "tester");

            // Trả 11 > 10 đã xuất → ErridnInventory.InvF_InventoryCusReturnAppr_InvalidQtyReturn
            var ex = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = px.Code, RefNoSys = px.Code },
                [new InvCusReturnLine { ProductId = p1, Qty = 11, UpCusReturn = 180_000m }], "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturnAppr_InvalidQtyReturn", ex.ErrCode);

            // Trả 7 (ok) → duyệt → trả thêm 4 (7+4=11 > 10) phải chặn!
            var cr1 = await w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = px.Code, RefNoSys = px.Code },
                [new InvCusReturnLine { ProductId = p1, Qty = 7, UpCusReturn = 180_000m }], "tester");
            Assert.True((await w2.ApproveCusReturnAsync(cr1.Id, "tester")).Ok);

            var ex2 = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = px.Code, RefNoSys = px.Code },
                [new InvCusReturnLine { ProductId = p1, Qty = 4, UpCusReturn = 180_000m }], "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturnAppr_InvalidQtyReturn", ex2.ErrCode);
        }
    }

    [Fact]
    public async Task Wave2_CusReturn_Guards_RefType_UnapprovedOut_InactiveProduct()
    {
        var (_, wms, inv, w2, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, p2) = await SeedBase(wms);

            // RefNo nhưng thiếu RefNoSys
            var exSys = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = "PX-NONE" }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidRefSys", exSys.ErrCode);

            // RefType không hợp lệ (exact canonical spelling InvlidRefType)
            var exType = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "BADTYPE", RefNo = "PX-1", RefNoSys = "PX-1" }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvlidRefType", exType.ErrCode);

            // Phiếu xuất chưa APPROVE
            var pxDraft = await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH1" }, null, "tester");
            var exOutStatus = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1", RefType = "STOCKOUT", RefNo = pxDraft.Code, RefNoSys = pxDraft.Code }, null, "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched", exOutStatus.ErrCode);

            // Ngừng kinh doanh p2 → chặn đưa vào phiếu KH trả
            Assert.True((await w2.SetProductsActiveAsync([p2], false, "tester")).Ok);
            var exInact = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCusReturnAsync(
                new InvCusReturn { WarehouseId = wh1, CustomerCode = "KH1" },
                [new InvCusReturnLine { ProductId = p2, Qty = 1, UpCusReturn = 90_000m }], "tester"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch", exInact.ErrCode);
        }
    }

    [Fact]
    public async Task Wave2_Product_Save_Guards_Filters_And_DeleteInUse()
    {
        var (_, wms, inv, w2, conn) = NewEnv();
        using (conn)
        {
            var (wh1, p1, _) = await SeedBase(wms);

            // Tạo sản phẩm đủ 50 cột
            var created = await w2.SaveProductAsync(new Product
            {
                Code = "PT-W2-NEW", ProductCodeUser = "PT-W2-NEW", Name = "Cảm biến oxy", ProductNameEn = "Oxygen Sensor",
                ProductType = "PRODUCT", ProductGrpCode = "Cảm biến", BrandCode = "BOSCH", BrandName = "Bosch OEM",
                Uom = "cái", CostPrice = 350_000m, SalePrice = 620_000m, VatRateCode = "VAT8", VatRate = 8m,
                MinStock = 5, QtyEffSt = 20, MaxStock = 50, FlagLot = true, FlagActive = true, FlagBuy = true, FlagSell = true,
                ProductStd = "ISO-9001", ProductExpiry = "36 tháng", ProductOrigin = "Đức", Gtin = "8930001112223", CustomField1 = "CF1-VAL"
            }, "kien");
            Assert.True(created.Id > 0);
            Assert.Equal("Oxygen Sensor", created.ProductNameEn);
            Assert.Equal("CF1-VAL", created.CustomField1);

            // Trùng mã -> ErridnInventory.Mst_Product_CheckDB_ProductExist
            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveProductAsync(
                new Product { Code = "pt-w2-new", Name = "Trùng mã" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Product_CheckDB_ProductExist", exDup.ErrCode);

            // FlagSerial + ValConvert != 1 -> bị chặn
            var exSer = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveProductAsync(
                new Product { Code = "PT-SER-BAD", Name = "Serial xấu", FlagSerial = true, ValConvert = 12m }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Product_Create_Input_Mst_ProductTblInvalid", exSer.ErrCode);

            // MinStock > MaxStock -> bị chặn
            var exMinMax = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveProductAsync(
                new Product { Code = "PT-MM-BAD", Name = "Min>Max", MinStock = 100, MaxStock = 10 }, "kien"));
            Assert.Equal("ErridnInventory.Mst_Product_Create_Input_Mst_ProductTblInvalid", exMinMax.ErrCode);

            // Lọc theo Brand + Q (case-insensitive SQLite Like)
            var found = await w2.SearchProductsExAsync(new ProductFilter { Q = "oxygen", BrandCode = "bosch" });
            Assert.Single(found.Items);
            Assert.Equal("PT-W2-NEW", found.Items[0].Code);

            // Xóa hàng đã phát sinh chứng từ kho bị chặn; hàng chưa phát sinh xóa được
            await inv.SaveInvInAsync(new StockDoc { ToWarehouseId = wh1, InvType = "NHAP_MUA", CustomerCode = "NCC1" },
                [new StockDocLine { ProductId = p1, Quantity = 5, UnitPrice = 100_000m }], "kien");
            var delInUse = await w2.DeleteProductsAsync([p1], "kien");
            Assert.False(delInUse.Ok);
            Assert.Equal("ErridnInventory.Mst_Product_Delete_InvalidDTimeUsed", delInUse.ErrCode);

            var delFree = await w2.DeleteProductsAsync([created.Id], "kien");
            Assert.True(delFree.Ok);
        }
    }

    [Fact]
    public async Task Wave2_Customer_Save_AutoDefaults_EmailGuard_RoleFilters_DeleteInUse()
    {
        var (_, wms, inv, w2, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, _) = await SeedBase(wms);

            // Email sai định dạng bị chặn
            var exEmail = await Assert.ThrowsAsync<SkycicBizException>(() => w2.SaveCustomerAsync(
                new Customer { CustomerCode = "KH-BAD", CustomerName = "KH Email Xấu", ContactEmail = "not-an-email" }, "kien"));
            Assert.Equal("ErridnInventory.Mst_CustomerNNT_Create_InvalidContactEmail", exEmail.ErrCode);

            // Lưu khách hàng đầy đủ -> tự điền InvoiceOrgName / InvoiceCustomerAddress / InvoiceEmailSend / InvoiceCustomerName
            var c = await w2.SaveCustomerAsync(new Customer
            {
                CustomerCode = "KH-W2-01", CustomerName = "Công ty TNHH Auto Việt", CustomerType = "TOCHUC",
                CustomerGrpCode = "GRP-DL", CustomerSourceCode = "SRC-DIRECT",
                CustomerMobilePhone = "0905123456", CustomerAddress = "Số 10 Nguyễn Trãi, Hà Nội",
                Mst = "0109998887", ContactName = "Nguyễn Văn An", ContactEmail = "an.nv@autoviet.vn",
                FlagDealer = true, FlagSupplier = true, FlagActive = true
            }, "kien");
            Assert.Equal("Công ty TNHH Auto Việt", c.InvoiceOrgName);
            Assert.Equal("Số 10 Nguyễn Trãi, Hà Nội", c.InvoiceCustomerAddress);
            Assert.Equal("an.nv@autoviet.vn", c.InvoiceEmailSend);
            Assert.Equal("Nguyễn Văn An", c.InvoiceCustomerName);

            // Lọc theo vai trò FlagSupplier + MST
            var fRes = await w2.SearchCustomersAsync(new CustomerFilter { FlagSupplier = true, Mst = "010999" });
            Assert.Single(fRes.Items);
            Assert.Equal("KH-W2-01", fRes.Items[0].CustomerCode);

            // Khách đã phát sinh phiếu kho không xóa được
            await inv.SaveInvOutAsync(new StockDoc { FromWarehouseId = wh1, InvType = "XUAT_BAN", CustomerCode = "KH-W2-01" }, null, "kien");
            var delInUse = await w2.DeleteCustomersAsync([c.Id], "kien");
            Assert.False(delInUse.Ok);
            Assert.Equal("ErridnInventory.Mst_Customer_Delete_Input_Mst_CustomerTblInvalid", delInUse.ErrCode);
        }
    }
}
