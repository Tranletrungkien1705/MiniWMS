using System.Text.Json;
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
/// Bộ Unit Test phủ toàn bộ 4 mục Audit Fix Queue W6 + 12 màn hình Wave 7 (âm + dương):
/// 1. Register/BuyPackage, 2. Sys_User/ChangePassword, 3. Home/Contact, 4. Account/Create,
/// 5. Register/CreateNetwork, 6. Register/CreateNetworkNoCreateOrg, 7. ModalCommon/Customer,
/// 8. InvF_InventoryInFG/Detail, 9. InvF_InventoryCusReturn/ShowPopupCustomer,
/// 10. InvF_InventoryIn/UpdBusinessGroupCode, 11. InvF_InventoryOut/UpdBusinessGroupCode,
/// 12. InvF_MoveOrd/ShowPopupInvInOut.
/// </summary>
public class Wave7Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2, IWave3Service w3, IWave4Service w4, IWave5Service w5, IWave6Service w6, IWave7Service w7, SqliteConnection conn) NewEnv()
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
        var w7 = new Wave7Service(db, wms, w5);
        return (db, wms, inv, w2, w3, w4, w5, w6, w7, conn);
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
    public async Task Wave6AuditFixQueue_AllItems_Verified()
    {
        var (db, wms, inv, _, _, _, _, w6, _, conn) = NewEnv();
        using (conn)
        {
            var wh = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho HN" });
            var p1 = await wms.CreateProductAsync(new Product { Code = "PT-01", Name = "Phụ tùng 01", Uom = "cái" });
            var doc = await inv.SaveInvInAsync(new StockDoc { ToWarehouseId = wh, Code = "PN-QR-W6", InvType = "NHAP_MUA", CustomerCode = "NCC-1" },
                [new StockDocLine { ProductId = p1, Quantity = 5, UnitPrice = 100m }], "kien");

            // 1. ParseAndAddQrAsync đa dòng: LOT/SHIFT/KCS dòng 1 KHÔNG rò sang dòng 2
            var raw = "QRCode=QR-L1;BoxNo=B1;LOT=LOT-01;SHIFT=CA1;KCS=KCS1\nQRCode=QR-L2;BoxNo=B2";
            var added = await w6.ParseAndAddQrAsync(doc.Id, p1, raw, null, null, null, null, null, "kien");
            Assert.Equal(2, added.Count);
            Assert.Equal("LOT-01", added[0].ProductLotNo);
            Assert.Equal("CA1", added[0].ShiftInCode);
            Assert.Equal("KCS1", added[0].UserKcs);
            Assert.Null(added[1].ProductLotNo);
            Assert.Null(added[1].ShiftInCode);
            Assert.Null(added[1].UserKcs);

            // 2. OrderSO LIKE filter + 9 cột mở rộng trong Wave6ApiController.SearchOrdOrderSo
            db.SalesOrders.Add(new SalesOrder
            {
                OrderNo = "SO260999-XYZ", OrderNoSys = "SYS-999", OrderType = "ORDERSO",
                CustomerCode = "KH-1", CustomerName = "Khách A", WarehouseId = wh, Status = InvFormStatus.Approve,
                OrderCF01 = "HD-01", OrderCF02 = "CF02-V", OrderCF03 = "VIN-03", OrderCF04 = "CF04-V", OrderCF05 = "CF05-V",
                DeliverStatus = "DELIVERED", InvoiceStatus = "ISSUED",
                TotalValOrderBeforeVat = 1000m, TotalVatVal = 100m, TotalValOrderAfterVat = 1100m, FlagSynced = true
            });
            await db.SaveChangesAsync();
            var soRes = await w6.SearchOrdOrderSoPagedAsync(new OrdOrderSoSearchFilter { OrderNo = "260999" });
            Assert.Single(soRes.Items);

            var w6Api = new Wave6ApiController(w6, null!);
            var soApiObj = Assert.IsType<OkObjectResult>(await w6Api.SearchOrdOrderSo(new OrdOrderSoSearchFilter { OrderNo = "260999" }));
            var soJson = JsonSerializer.Serialize(soApiObj.Value);
            Assert.Contains("CF02-V", soJson);
            Assert.Contains("DELIVERED", soJson);
            Assert.Contains("1100", soJson);

            // 3. Ser_RO LIKE filter + 12 cột mở rộng trong SerRoSaveInput & MapSerRo
            var ro = await w6.SaveSerRoAsync(0, new SerRoSaveInput
            {
                RoNo = "RO-W6FIX-888", CustomerCodeSys = "CSYS-888", CustomerCode = "KH-1", CustomerName = "Khách RO",
                CustomerAddress = "123 Cầu Giấy", ColorCode = "RED", ProductGrpCode = "SF", ProductGrpName = "Santa Fe",
                ProductCode = "SPEC-SF", EngineNo = "ENG-9988", Km = 15200m, CheckInBy = "TiepNhan1",
                AppDTimeUTC = DateTime.Today, PlanedDeliveryDTimeUTC = DateTime.Today.AddDays(1),
                ActualDeliveryDTimeUTC = DateTime.Today.AddDays(1), RepairStatus = "DONE"
            }, false, "kien");
            var roSearch = await w6.SearchSerRoPagedAsync(new SerRoSearchFilter { RoNo = "W6FIX" });
            Assert.Single(roSearch.Items);

            var roApiObj = Assert.IsType<OkObjectResult>(await w6Api.SearchSerRo(new SerRoSearchFilter { RoNo = "W6FIX" }));
            var roJson = JsonSerializer.Serialize(roApiObj.Value);
            Assert.Contains("CSYS-888", roJson);
            Assert.Contains("ENG-9988", roJson);
            Assert.Contains("15200", roJson);
            Assert.Contains("DONE", roJson);
        }
    }

    [Fact]
    public async Task Wave7_Screens1To6_Register_SysUser_Account_Contact_NegativeAndPositive()
    {
        var (db, _, _, _, _, _, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // Màn 2: Sys_User/ChangePassword (âm: sai MK cũ, MK mới < 6, user không tồn tại; dương: đổi OK)
            var badOld = await w7.ChangePasswordAsync(new ChangePasswordInput
            {
                UserCode = "kien.nguyen@hyundai.vn", OldPassword = "WrongPassword", NewPassword = "NewPass@123", ConfirmPassword = "NewPass@123"
            }, "kien");
            Assert.False(badOld.Ok);
            Assert.Equal("ErridnInventoryBank.Sys_User_ChangePassword_InvalidPasswordOld", badOld.ErrCode);

            var shortNew = await w7.ChangePasswordAsync(new ChangePasswordInput
            {
                UserCode = "kien.nguyen@hyundai.vn", OldPassword = "Skycic@123", NewPassword = "123", ConfirmPassword = "123"
            }, "kien");
            Assert.False(shortNew.Ok);
            Assert.Equal("ErridnInventoryBank.Sys_User_Create_InvalidUserPassword", shortNew.ErrCode);

            var noUser = await w7.ChangePasswordAsync(new ChangePasswordInput
            {
                UserCode = "ghost@miniwms.vn", OldPassword = "Skycic@123", NewPassword = "NewPass@123", ConfirmPassword = "NewPass@123"
            }, "kien");
            Assert.False(noUser.Ok);
            Assert.Equal("ErridnInventoryBank.Sys_User_CheckDB_UserCodeNotFound", noUser.ErrCode);

            var okPwd = await w7.ChangePasswordAsync(new ChangePasswordInput
            {
                UserCode = "kien.nguyen@hyundai.vn", OldPassword = "Skycic@123", NewPassword = "NewPass@999", ConfirmPassword = "NewPass@999"
            }, "kien");
            Assert.True(okPwd.Ok);

            // Xác nhận MK cũ không còn hiệu lực và MK mới hoạt động
            var reuseOld = await w7.ChangePasswordAsync(new ChangePasswordInput
            {
                UserCode = "kien.nguyen@hyundai.vn", OldPassword = "Skycic@123", NewPassword = "Pass@3333", ConfirmPassword = "Pass@3333"
            }, "kien");
            Assert.False(reuseOld.Ok);
            Assert.Equal("ErridnInventoryBank.Sys_User_ChangePassword_InvalidPasswordOld", reuseOld.ErrCode);

            // Màn 4 & 3: Account/Create & Home/Contact + Partial Update anti-wipe
            var exShort = await Assert.ThrowsAsync<SkycicBizException>(() => w7.RegisterAccountAsync(new AccountRegisterInput
            {
                NntFullName = "Công ty Test", Mst = "0999888777", NntAddress = "Hà Nội", PresentBy = "A",
                NntPosition = "GĐ", ContactName = "B", ContactPhone = "0901", ContactEmail = "b@test.vn",
                UserPassword = "123", ConfirmPassword = "123", VerificationCode = "111"
            }, "web"));
            Assert.Equal("ErridnInventoryBank.Sys_User_Create_InvalidUserPassword", exShort.ErrCode);

            var (nnt, usr) = await w7.RegisterAccountAsync(new AccountRegisterInput
            {
                NntFullName = "Công ty Cổ phần Wave 7", Mst = "0999888777", NntAddress = "Cầu Giấy, Hà Nội",
                PresentBy = "Trần Văn A", NntPosition = "Giám đốc", ContactName = "Lê Thị B",
                ContactPhone = "0912345678", ContactEmail = "wave7@test.vn",
                UserPassword = "Password@7", ConfirmPassword = "Password@7", VerificationCode = "999888"
            }, "web");
            Assert.Equal("0999888777", nnt.Mst);
            Assert.Equal("wave7@test.vn", usr.UserCode);

            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() => w7.RegisterAccountAsync(new AccountRegisterInput
            {
                NntFullName = "Dup", Mst = "0999888777", NntAddress = "HN", PresentBy = "A",
                NntPosition = "GĐ", ContactName = "B", ContactPhone = "0901", ContactEmail = "other@test.vn",
                UserPassword = "Password@7", ConfirmPassword = "Password@7", VerificationCode = "111"
            }, "web"));
            Assert.Equal("ErridnInventory.Mst_NNT_CheckDB_NNTExist", exDup.ErrCode);

            var nntUpd = await w7.UpdateNntAsync("0999888777", new NntUpdateInput { Remark = "Ghi chú mới" }, true, "kien");
            Assert.Equal("Công ty Cổ phần Wave 7", nntUpd.NntFullName);
            Assert.Equal("Ghi chú mới", nntUpd.Remark);
            Assert.Single(await w7.SearchNntsAsync("0999888777"));

            // Màn 1, 5, 6: Register (BuyPackage, CreateNetwork, CreateNetworkNoCreateOrg)
            var dcOk = await w7.CheckDiscountCodeAsync("SKYCIC500K", "idocNet", 3_600_000m);
            Assert.True(dcOk.Ok);
            Assert.Equal(500_000m, dcOk.CalculatedDiscount);
            var dcBad = await w7.CheckDiscountCodeAsync("KHONG_TON_TAI", "idocNet", 3_600_000m);
            Assert.False(dcBad.Ok);
            Assert.Equal("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder_DiscountCodeNotFound", dcBad.ErrCode);

            var exNoNet = await Assert.ThrowsAsync<SkycicBizException>(() => w7.CreateLicOrderAsync(new CreateLicOrderInput
            {
                Mst = "0100100100", Packages = [new LicOrderPackageLineInput { PackageId = "PKG-STARTER", Qty = 1 }]
            }, createOrg: false, "kien"));
            Assert.Equal("ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrg", exNoNet.ErrCode);

            var ordNet = await w7.CreateLicOrderAsync(new CreateLicOrderInput
            {
                Mst = "0888777666", NntFullName = "Tổ chức Net Mới", ContactName = "Hòa", ContactEmail = "hoa@net.vn",
                DlCode = "idocNet", DiscountCode = "SKYCIC500K", PaymentMethod = "VNPAY",
                Packages = [new LicOrderPackageLineInput { PackageId = "PKG-STARTER", Qty = 1 }]
            }, createOrg: true, "kien");
            Assert.True(ordNet.CreateOrg);
            Assert.Equal(3_100_000m, ordNet.TotalCost);

            var ordPaid = await w7.UpdateLicOrderAsync(ordNet.OrderCode, new UpdateLicOrderInput { Status = "APPROVED" }, "kien");
            Assert.Equal("APPROVED", ordPaid.Status);
            Assert.Equal("VNPAY", ordPaid.PaymentMethod); // Partial PUT anti-wipe giữ nguyên PaymentMethod

            var ordNoOrg = await w7.CreateLicOrderAsync(new CreateLicOrderInput
            {
                Mst = "0100100100", InosNetwork = "NET-MINIWMS-01", PaymentMethod = "CASH",
                Packages = [new LicOrderPackageLineInput { PackageId = "PKG-PRO", Qty = 1 }]
            }, createOrg: false, "kien");
            Assert.False(ordNoOrg.CreateOrg);
            Assert.Equal("NET-MINIWMS-01", ordNoOrg.NetworkId);
        }
    }

    [Fact]
    public async Task Wave7_Screens7To12_Popups_InFg_BusinessGroup_MoveOrdInvInOut()
    {
        var (db, wms, inv, w2, _, w4, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var whHn = await db.Warehouses.FirstAsync(w => w.Code == "KHO-HN");
            var whHcm = await db.Warehouses.FirstAsync(w => w.Code == "KHO-HCM");
            var prod = await db.Products.FirstAsync(p => p.Code == "PT-LOC-DAU");

            // Màn 7 & 9: ModalCommon/Customer & InvCusReturn/ShowPopupCustomer
            var custPage = await w7.SearchPopupCustomersAsync(new PopupCustomerFilter { Q = "Hyundai", FlagActive = true });
            Assert.True(custPage.TotalCount >= 2);
            var cr = await db.InvCusReturns.FirstAsync(r => r.Status == InvFormStatus.Pending);
            var badCust = await w7.AttachCustomerToCusReturnAsync(cr.Id, "KH-KHONG-CO", "kien");
            Assert.False(badCust.Ok);
            Assert.Equal("ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound", badCust.ErrCode);
            var okCust = await w7.AttachCustomerToCusReturnAsync(cr.Id, "DL-HCM-01", "kien");
            Assert.True(okCust.Ok);
            Assert.Equal("DL-HCM-01", (await w2.GetCusReturnAsync(cr.Id))!.CustomerCode);

            // Màn 8: InvF_InventoryInFG/Detail (create, partial PUT anti-wipe, approve, negative update after approve)
            var inFg = await w7.SaveInFgAsync(0, new InFgSaveInput
            {
                Code = "PNTP-W7-001", FormInType = "MAVACH", WarehouseId = whHn.Id, Remark = "Init",
                Lines = [new InFgLineInput { ProductId = prod.Id, PartCode = prod.Code, Qty = 2m, ProductionDate = DateTime.Today }],
                Serials = ["SN-W7-1", "SN-W7-2"]
            }, false, "kien");
            var inFgPut = await w7.SaveInFgAsync(inFg.Id, new InFgSaveInput { Remark = "Updated Partial" }, true, "kien");
            Assert.Equal("MAVACH", inFgPut.FormInType);
            Assert.Equal("Updated Partial", inFgPut.Remark);
            Assert.Single(inFgPut.Lines);
            Assert.Equal(2, inFgPut.Serials.Count);
            Assert.True((await w7.ApproveInFgAsync(inFg.Id, "kien")).Ok);

            var exAfterAppr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.SaveInFgAsync(inFg.Id, new InFgSaveInput { Remark = "Should Fail" }, true, "kien"));
            Assert.Equal("ErroriNOSInBrand.InvF_InventoryInFG_Save_InvalidStatus", exAfterAppr.ErrCode);

            // Màn 10 & 11: UpdMultiBusinessGroupCode cho InvIn & InvOut
            var docIn = await db.Docs.FirstAsync(d => d.Type == DocType.In);
            var docOut = await db.Docs.FirstAsync(d => d.Type == DocType.Out);

            var badBg = await w7.UpdMultiBusinessGroupAsync(DocType.In, [new UpdBusinessGroupItemInput { DocId = docIn.Id, BusinessGroupCode = "CN-MA" }], "kien");
            Assert.False(badBg.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryIn_UpdMultiCNX_InvalidBusinessGroupCode", badBg.ErrCode);

            var tooMany = Enumerable.Range(1, 101).Select(i => new UpdBusinessGroupItemInput { DocId = i, BusinessGroupCode = "CN-MB" }).ToList();
            var badCount = await w7.UpdMultiBusinessGroupAsync(DocType.In, tooMany, "kien");
            Assert.False(badCount.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryIn_UpdMultiCNX_InvF_InventoryInTblInvalid", badCount.ErrCode);

            Assert.True((await w7.UpdMultiBusinessGroupAsync(DocType.In, [new UpdBusinessGroupItemInput { DocId = docIn.Id, BusinessGroupCode = "CN-MT" }], "kien")).Ok);
            Assert.Equal("CN-MT", (await inv.GetInvInAsync(docIn.Id))!.BusinessGroupCode);
            Assert.True((await w7.UpdMultiBusinessGroupAsync(DocType.Out, [new UpdBusinessGroupItemInput { DocId = docOut.Id, BusinessGroupCode = "CN-MN" }], "kien")).Ok);
            Assert.Equal("CN-MN", (await inv.GetInvOutAsync(docOut.Id))!.BusinessGroupCode);

            // Màn 12: InvF_MoveOrd/ShowPopupInvInOut
            var popup = await w7.GetMoveOrdInvInOutPopupAsync(prod.Code, null, null);
            Assert.NotEmpty(popup.Balances);
            var mo = await w4.SaveMoveOrdAsync(new InvMoveOrd { Code = "DC-W7-001", FromWarehouseId = whHn.Id, ToWarehouseId = whHcm.Id },
                [new InvMoveOrdLine { ProductId = prod.Id, Qty = 1m, InvCodeOut = whHn.Code, InvCodeIn = whHcm.Code }], null, null, "kien");

            var locOut = popup.Balances[0];
            var invInChoice = popup.InvInChoices.First(c => c != locOut.InvCode);

            var overQty = await w7.ApplyMoveOrdInvInOutAsync(mo.Id, prod.Code,
                [new MoveOrdInvInOutRowInput { InvCodeOut = locOut.InvCode, InvCodeIn = invInChoice, Qty = locOut.QtyTotalOk + 999m }], "kien");
            Assert.False(overQty.Ok);
            Assert.Equal("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidQty", overQty.ErrCode);

            var sameLoc = await w7.ApplyMoveOrdInvInOutAsync(mo.Id, prod.Code,
                [new MoveOrdInvInOutRowInput { InvCodeOut = locOut.InvCode, InvCodeIn = locOut.InvCode, Qty = 1m }], "kien");
            Assert.False(sameLoc.Ok);
            Assert.Equal("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvCodeInNotFound", sameLoc.ErrCode);

            var okMove = await w7.ApplyMoveOrdInvInOutAsync(mo.Id, prod.Code,
                [new MoveOrdInvInOutRowInput { InvCodeOut = locOut.InvCode, InvCodeIn = invInChoice, Qty = 2m }], "kien");
            Assert.True(okMove.Ok);
            var moReload = await w4.GetMoveOrdAsync(mo.Id);
            Assert.Equal(2m, moReload!.Lines.Single(l => l.ProductId == prod.Id).Qty);
        }
    }

    [Fact]
    public void Wave7_All12Views_HaveProvenanceLabel_NoInlineOnclickXss_CheckboxOrderValid()
    {
        var viewsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Views"));
        Assert.True(Directory.Exists(viewsDir));

        var expectedViews = new[]
        {
            "Register/BuyPackage.cshtml",
            "SysUser/ChangePassword.cshtml",
            "Home/Contact.cshtml",
            "Account/Create.cshtml",
            "Register/CreateNetwork.cshtml",
            "Register/CreateNetworkNoCreateOrg.cshtml",
            "ModalCommon/Customer.cshtml",
            "InvInFg/Detail.cshtml",
            "InvCusReturn/ShowPopupCustomer.cshtml",
            "InvIn/ShowPopupInvF_InventoryIn_UpdBusinessGroupCode.cshtml",
            "InvOut/ShowPopupInvF_InventoryOut_UpdBusinessGroupCode.cshtml",
            "InvMoveOrd/ShowPopupInvInOut.cshtml"
        };

        foreach (var rel in expectedViews)
        {
            var full = Path.Combine(viewsDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(full), $"Thiếu view {rel}");
            var text = File.ReadAllText(full);
            Assert.Contains("port 1:1", text);
        }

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
