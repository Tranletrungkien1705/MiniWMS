using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Controllers;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test (âm + dương) cho Turbo-B Wave 6 (12 màn hình canonical)
/// và xác nhận vá dứt điểm 3 mục Audit Fix Queue Wave 5.
/// </summary>
public class TurboBWave6Tests
{
    private static (AppDbContext db, ITenantContext tenant, ITurboBWave5Service w5, ITurboBWave6Service w6, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        db.Database.EnsureCreated();
        var w5 = new TurboBWave5Service(db, tenant);
        var w6 = new TurboBWave6Service(db, tenant);
        return (db, tenant, w5, w6, conn);
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task Screen1_HomeLicense_NegativeAndPartialPutAntiWipe()
    {
        var (db, _, _, w6, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var dash = await w6.GetLicenseDashboardAsync(null, null, null);
            Assert.True(dash.TempInvoices.Count >= 2);

            // Âm 1: thiếu FormNo
            var exForm = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateTempInvoiceAsync(new InvoiceTempInvoiceCreateReq { TInvoiceCode = "TINV-NEG-1", FormNo = "", Sign = "C26" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidFormNo, exForm.ErrCode);

            // Âm 2: thiếu Sign
            var exSign = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateTempInvoiceAsync(new InvoiceTempInvoiceCreateReq { TInvoiceCode = "TINV-NEG-2", FormNo = "1", Sign = "" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Invoice_TempInvoice_SaveX_InvalidSign, exSign.ErrCode);

            // Dương: tạo mới & Partial PUT anti-wipe giữ nguyên MST/FormNo/Sign
            var created = await w6.CreateTempInvoiceAsync(new InvoiceTempInvoiceCreateReq
            {
                TInvoiceCode = "TINV-W6-01",
                MST = "0109998887",
                TInvoiceName = "Mẫu HĐ W6",
                FormNo = "1",
                Sign = "C26W6T",
                StartInvoiceNo = 1,
                EndInvoiceNo = 300,
                QtyUsed = 5
            }, "test");

            var updated = await w6.UpdateTempInvoicePartialAsync("TINV-W6-01", new InvoiceTempInvoicePartialReq
            {
                QtyUsed = 25,
                Remark = "Đã cập nhật số dùng"
            }, "test");
            Assert.Equal(25, updated.QtyUsed);
            Assert.Equal("0109998887", updated.MST);
            Assert.Equal("1", updated.FormNo);
            Assert.Equal("C26W6T", updated.Sign);

            // Mua License
            var lic = await w6.BuyInvoiceLicenseAsync(new BuyInvoiceLicenseReq { Mst = "0100109106", Pack500Qty = 1 }, "test");
            Assert.Equal(500, lic.QtyInvoices);
            Assert.Equal("Q-500", lic.License.PackageId);
        }
    }

    [Fact]
    public async Task Screen2And3_CusReturnInfoAndLoadLot_NegativeAndPositive()
    {
        var (db, _, _, w6, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // Âm Info: Khách hàng không tồn tại
            var exCust = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.SaveCusReturnInfoAsync(new CusReturnInfoSaveReq { CustomerCode = "NO-CUST", InvCodeIn = "KHO-HN" }, "test"));
            Assert.Equal(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode, exCust.ErrCode);

            // Âm Info: Kho không tồn tại
            var cust = await db.Customers.FirstAsync();
            var exWh = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.SaveCusReturnInfoAsync(new CusReturnInfoSaveReq { CustomerCode = cust.CustomerCode, InvCodeIn = "NO-KHO" }, "test"));
            Assert.Equal(Wave6ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound, exWh.ErrCode);

            // Dương Info: Tạo phiếu & Partial PUT anti-wipe
            var savedDoc = await w6.SaveCusReturnInfoAsync(new CusReturnInfoSaveReq
            {
                IF_InvCusReturnNo = "KHTH-W6-001",
                CustomerCode = cust.CustomerCode,
                InvCodeIn = "KHO-HN",
                InvoiceNo = "HD-0099",
                RefNo = "PX-0099",
                Remark = "Ghi chú ban đầu"
            }, "test");

            var patched = await w6.UpdateCusReturnInfoPartialAsync("KHTH-W6-001", new CusReturnInfoPartialReq { Remark = "Ghi chú mới" }, "test");
            Assert.Equal("Ghi chú mới", patched.Remark);
            Assert.Equal("HD-0099", patched.InvoiceNo);
            Assert.Equal("PX-0099", patched.RefNo);

            // Thêm dòng chi tiết 3 chiếc để test guard tổng SL Lô == SL dòng
            var prod = await db.Products.FirstAsync(p => p.Code == "PT-DAU-NHOT");
            db.InvCusReturnLines.Add(new InvCusReturnLine
            {
                CusReturnId = savedDoc.Id,
                ProductId = prod.Id,
                ActualLocation = "KHO-HN-A1",
                Qty = 3m,
                UnitCode = prod.Uom,
                UpCusReturn = prod.SalePrice,
                ValCusReturn = 3m * prod.SalePrice,
                ValCusReturnAfterDesc = 3m * prod.SalePrice,
                StatusDtl = "PENDING"
            });
            await db.SaveChangesAsync();

            // Âm LoadLot: tổng SL Lô != SL dòng (2 != 3)
            var exLotMismatch = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.SaveCusReturnLotsAsync(new SaveCusReturnLotsReq
                {
                    IF_InvCusReturnNo = "KHTH-W6-001",
                    Lots = [new CusReturnLotInputItem { ProductCode = "PT-DAU-NHOT", ProductLotNo = "LOT-W6-A", Qty = 2m }]
                }, "test"));
            Assert.Equal(Wave6ErrorCodes.myCheck_InvF_InventoryCusReturn_TotalQtyLot_QtyLOTNoEqualQtyDtl, exLotMismatch.ErrCode);

            // Dương LoadLot: tổng SL Lô == 3
            var savedLots = await w6.SaveCusReturnLotsAsync(new SaveCusReturnLotsReq
            {
                IF_InvCusReturnNo = "KHTH-W6-001",
                Lots = [new CusReturnLotInputItem { ProductCode = "PT-DAU-NHOT", ProductLotNo = "LOT-W6-A", ProductionDate = "2026-01-10", ExpiredDate = "2028-01-10", Qty = 3m }]
            }, "test");
            Assert.Single(savedLots);
            Assert.Equal("LOT-W6-A", savedLots[0].ProductLotNo);
            Assert.Equal(3m, savedLots[0].Qty);
        }
    }

    [Fact]
    public async Task Screen4And5_ExportCrossTableAndProductLoadData_Works()
    {
        var (db, _, _, w6, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // Màn 4: ExportCrossTable
            var table = await w6.GetExportCrossTableAsync(null);
            Assert.False(string.IsNullOrEmpty(table.IF_InvOutNo));
            Assert.NotEmpty(table.CoverRows);

            // Âm: phiếu không tồn tại
            var exNotFound = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.SaveExportCrossLineAsync(new SaveExportCrossLineReq { IF_InvOutNo = "NO-DOC", ProductCode = "PT-LOC-DAU", Qty = 1 }, "test"));
            Assert.Equal(Wave6ErrorCodes.InvF_InventoryOut_CheckDB_InvOutNoNotFound, exNotFound.ErrCode);

            // Dương: nếu có phiếu DRAFT thì thêm dòng xuất chéo thành công
            var draftOut = await db.Docs.FirstOrDefaultAsync(d => d.Type == DocType.Out && d.Status == DocStatus.Draft);
            if (draftOut != null)
            {
                var updated = await w6.SaveExportCrossLineAsync(new SaveExportCrossLineReq
                {
                    IF_InvOutNo = draftOut.Code,
                    ProductCode = "PT-LOC-GIO",
                    Qty = 4,
                    InvCodeOutActual = "KHO-HN-B2"
                }, "test");
                Assert.Contains(updated.CoverRows, r => r.mp_root_ProductCodeUser == "PT-LOC-GIO" && r.Qty == 4m);
            }

            // Màn 5: Mst_Product/LoadData
            var prdGroups = await w6.LoadProductHierarchyAsync("PT-DAU-NHOT", null);
            Assert.Single(prdGroups);
            Assert.NotEmpty(prdGroups[0].LstPrdBase);
            Assert.Contains(prdGroups[0].LstPrdLeve2, x => x.ProductCode == "PT-DAU-NHOT-THUNG");
        }
    }

    [Fact]
    public async Task Screen6_8_9_HierarchyParentAndSelfCycleGuards()
    {
        var (db, _, _, w6, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // ── Màn 6: Mst_Area ──
            var tree = await w6.GetAreaTreeAsync(null);
            Assert.Contains(tree, a => a.AreaCode == "KV-HN" && a.HlevelTitle.StartsWith("|--|--"));

            // Âm Area 1: Parent không tồn tại
            var exAreaParent = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateAreaAsync(new MstAreaCreateReq { AreaCode = "KV-TEST", AreaCodeParent = "NO-PARENT", AreaName = "Test" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_AreaMarket_Create_InvalidAreaCodeParent, exAreaParent.ErrCode);

            // Âm Area 2: Self-cycle trực tiếp
            var exAreaSelf = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateAreaAsync(new MstAreaCreateReq { AreaCode = "KV-SELF", AreaCodeParent = "KV-SELF", AreaName = "Self" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_AreaMarket_Create_InvalidAreaCodeParent, exAreaSelf.ErrCode);

            // Âm Area 3: Ancestor cycle gián tiếp (KV-VN <- KV-MB <- KV-HN => gán KV-VN parent = KV-HN bị chặn)
            var exAreaCycle = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.UpdateAreaPartialAsync("KV-VN", new MstAreaPartialReq { AreaCodeParent = "KV-HN" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_AreaMarket_Update_InvalidAreaCodeParent, exAreaCycle.ErrCode);

            // Dương Area: tạo + Partial PUT anti-wipe giữ nguyên AreaName
            await w6.CreateAreaAsync(new MstAreaCreateReq { AreaCode = "KV-DN", AreaCodeParent = "KV-MN", AreaName = "Đà Nẵng", AreaDesc = "Cũ" }, "test");
            var areaPatched = await w6.UpdateAreaPartialAsync("KV-DN", new MstAreaPartialReq { AreaDesc = "Mới" }, "test");
            Assert.Equal("Đà Nẵng", areaPatched.AreaName);
            Assert.Equal("Mới", areaPatched.AreaDesc);

            // ── Màn 8: Mst_CustomerGroup ──
            var exCgSelf = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateCustomerGroupAsync(new MstCustomerGroupCreateReq { CustomerGrpCode = "CG-SELF", CustomerGrpCodeParent = "CG-SELF", CustomerGrpName = "Self" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_CustomerGroup_Save, exCgSelf.ErrCode);

            var cgRoot = await w6.CreateCustomerGroupAsync(new MstCustomerGroupCreateReq { CustomerGrpCode = "CG-ROOT", CustomerGrpCodeParent = "ALL", CustomerGrpName = "Nhóm gốc" }, "test");
            var cgChild = await w6.CreateCustomerGroupAsync(new MstCustomerGroupCreateReq { CustomerGrpCode = "CG-CHILD", CustomerGrpCodeParent = cgRoot.CustomerGrpCode, CustomerGrpName = "Nhóm con" }, "test");
            Assert.Equal(1, cgChild.CustomerGrpLevel);

            var exCgCycle = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.UpdateCustomerGroupPartialAsync("CG-ROOT", new MstCustomerGroupPartialReq { CustomerGrpCodeParent = "CG-CHILD" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_CustomerGroup_Save, exCgCycle.ErrCode);

            // ── Màn 9: Mst_CustomerSource ──
            var exCsMissing = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateCustomerSourceAsync(new MstCustomerSourceCreateReq { CustomerSourceCode = "CS-X", CustomerSourceCodeParent = "NO-SRC", CustomerSourceName = "X" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_CustomerSource_CheckDB_OrganNotFound, exCsMissing.ErrCode);

            var csRoot = await w6.CreateCustomerSourceAsync(new MstCustomerSourceCreateReq { CustomerSourceCode = "CS-ROOT", CustomerSourceCodeParent = "ALL", CustomerSourceName = "Nguồn gốc" }, "test");
            var csChild = await w6.CreateCustomerSourceAsync(new MstCustomerSourceCreateReq { CustomerSourceCode = "CS-CHILD", CustomerSourceCodeParent = csRoot.CustomerSourceCode, CustomerSourceName = "Nguồn con" }, "test");
            var exCsCycle = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.UpdateCustomerSourcePartialAsync("CS-ROOT", new MstCustomerSourcePartialReq { CustomerSourceCodeParent = "CS-CHILD" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_CustomerSource_Save, exCsCycle.ErrCode);
        }
    }

    [Fact]
    public async Task Screen7_10_11_12_CustomerDistrictEmptyProvinceAndGovIdType()
    {
        var (db, _, _, w6, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // Màn 7: Sys_User/LoadMst_Customer
            var dealers = await w6.LoadCustomersByMstAsync("0106667778", dealerOnly: true);
            Assert.NotEmpty(dealers);
            Assert.All(dealers, c => Assert.True(c.FlagDealer && c.FlagActive));

            // Màn 10 & 11: LoadMst_District & LoadMst_DistrictInSolution trả [] khi provinceCode rỗng
            Assert.Empty(await w6.LoadDistrictsByProvinceAsync(null));
            Assert.Empty(await w6.LoadDistrictsByProvinceAsync(""));
            Assert.Empty(await w6.LoadDistrictsByProvinceAsync("   "));

            var hnDistricts = await w6.LoadDistrictsByProvinceAsync("01");
            Assert.True(hnDistricts.Count >= 3);
            Assert.All(hnDistricts, d => Assert.Equal("01", d.ProvinceCode));

            // Âm tạo District với ProvinceCode không tồn tại
            var exProv = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w6.CreateDistrictAsync(new MstDistrictCreateReq { DistrictCode = "999", ProvinceCode = "99", DistrictName = "X" }, "test"));
            Assert.Equal(Wave6ErrorCodes.Mst_Province_CheckDB_ProvinceNotFound, exProv.ErrCode);

            // Màn 12: LoadMst_GovIDType + Partial PUT anti-wipe
            var govs = await w6.LoadGovIdTypesAsync();
            Assert.True(govs.Count >= 4);
            var createdGov = await w6.CreateGovIdTypeAsync(new MstGovIdTypeCreateReq { GovIDType = "MST_CN", GovIDTypeName = "Mã số thuế cá nhân", Remark = "Cũ" }, "test");
            var patchedGov = await w6.UpdateGovIdTypePartialAsync(createdGov.GovIDType, new MstGovIdTypePartialReq { Remark = "Mới" }, "test");
            Assert.Equal("Mã số thuế cá nhân", patchedGov.GovIDTypeName);
            Assert.Equal("Mới", patchedGov.Remark);
        }
    }

    [Fact]
    public async Task Wave5AuditFixes_ImportExcelGuards_CostPriceGuards_And_IdempotentDdl()
    {
        var (db, tenant, w5, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // W5 Fix 1a: MstPart FlagActive = false bị chặn
            db.MstParts.Add(new MstPart { PartCode = "PT-INACTIVE-W5", PartName = "Ngừng KD", FlagActive = false });
            await db.SaveChangesAsync();

            var exInactive = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ImportExcelInFgAsync(new ImportInFgBatchReq
                {
                    Rows = [new ImportInFgRowReq { PartCode = "PT-INACTIVE-W5", Qty = 5, ProductionDate = "2026-03-01" }]
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.Mst_Part_CheckDB_PartNotFound, exInactive.ErrCode);

            // W5 Fix 1b: PersistToDoc vào phiếu đã APPROVE bị chặn
            db.InvFInventoryInFGs.Add(new InvFInventoryInFG
            {
                IF_InvInFGNo = "INFG-APPROVED-01",
                IF_InvInFGStatus = "APPROVE",
                InvCode = "KHO-HN",
                CreateDTimeUTC = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var exAppr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ImportExcelInFgAsync(new ImportInFgBatchReq
                {
                    IF_InvInFGNo = "INFG-APPROVED-01",
                    PersistToDoc = true,
                    Rows = [new ImportInFgRowReq { PartCode = "TP-BO-PHANH", Qty = 2, ProductionDate = "2026-03-01" }]
                }, "test"));
            Assert.Equal(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvalidStatus, exAppr.ErrCode);

            // W5 Fix 2a: CalcCostPriceHistAsync với FlagAllProduct=false & ProductCodes rỗng phải ném lỗi
            var exCalcEmpty = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.CalcCostPriceHistAsync(new CostPriceCalcReq
                {
                    InvCode = "I",
                    EffectDTimeUTCFrom = "2026-01-01",
                    EffectDTimeUTCTo = "2026-12-31",
                    FlagAllProduct = false,
                    ProductCodes = []
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound, exCalcEmpty.ErrCode);

            // W5 Fix 2b: Controller SaveCalc nối selectedProductCodes -> bỏ tick hết sẽ không lưu được
            var wms = new WmsService(db, new DummyHttpFactory());
            var ctrl = new TurboBWave5CostPriceHistController(w5, wms)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
                TempData = new TempDataDictionary(new DefaultHttpContext(), new StubTempDataProvider())
            };
            await ctrl.SaveCalc("I", "2026-01-01", "2026-12-31", "Test", false,
                ["PT-LOC-DAU", "PT-LOC-GIO"], [85000m, 120000m], []);
            Assert.Contains("Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound", ctrl.TempData["Error"]?.ToString() ?? "");

            // Tick 1/2 dòng -> chỉ lưu đúng dòng được chọn
            await ctrl.SaveCalc("I", "2026-01-01", "2026-12-31", "Kỳ lọc W5", false,
                ["PT-LOC-DAU", "PT-LOC-GIO"], [88888m, 120000m], ["PT-LOC-DAU"]);
            Assert.True(await db.InvCostPriceHists.AnyAsync(h => h.ProductCode == "PT-LOC-DAU" && h.UPInv == 88888m));
            Assert.False(await db.InvCostPriceHists.AnyAsync(h => h.ProductCode == "PT-LOC-GIO" && h.CalcPeriodName == "Kỳ lọc W5"));

            // W5 Fix 3: Gọi lại Seeder lần 2 để xác nhận DDL idempotent không lỗi
            await Seeder.SeedAsync(db);
        }
    }

    private sealed class DummyHttpFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
