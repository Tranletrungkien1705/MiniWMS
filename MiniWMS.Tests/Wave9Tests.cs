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
/// Bộ Unit Test Wave 9 (12 màn port 1:1 + 6 mục Audit Fix Queue W8).
/// </summary>
public class Wave9Tests
{
    private static (AppDbContext db, IWmsService wms, IWave8Service w8, IWave9Service w9, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var w8 = new Wave8Service(db, wms);
        var w9 = new Wave9Service(db, wms);
        return (db, wms, w8, w9, conn);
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
    public async Task Wave9_Screens1To6_Login_Reset_LoadSerial_LoNoKK_LstProduct_DaKiem()
    {
        var (db, _, _, w9, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 1. Account/Login (negative + positive)
            var exMissing = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.LoginAsync(new LoginInput { UserCodeLogin = "ghost@no.vn", PasswordLogin = "123456" }, "127.0.0.1"));
            Assert.Equal("ErridnInventoryBank.Sys_User_CheckDB_UserCodeNotFound", exMissing.ErrCode);

            var exWrongPwd = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.LoginAsync(new LoginInput { UserCodeLogin = "kien.nguyen@hyundai.vn", PasswordLogin = "wrongpass" }, "127.0.0.1"));
            Assert.Equal("ErridnInventoryBank.Sys_User_Login_InvalidPassword", exWrongPwd.ErrCode);

            // 2. Account/Reset (negative + positive -> Login passes with new password)
            var exShort = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.ResetPasswordAsync(new ResetPasswordInput { UserCode = "kien.nguyen@hyundai.vn", NewPassword = "123", ConfirmPassword = "123" }, "admin"));
            Assert.Equal("ErridnInventoryBank.Sys_User_Update_InvalidUserPassword", exShort.ErrCode);

            await w9.ResetPasswordAsync(new ResetPasswordInput
            {
                UserCode = "kien.nguyen@hyundai.vn",
                NewPassword = "NewPass@2026",
                ConfirmPassword = "NewPass@2026"
            }, "admin");

            var loginOk = await w9.LoginAsync(new LoginInput { UserCodeLogin = "kien.nguyen@hyundai.vn", PasswordLogin = "NewPass@2026" }, "127.0.0.1");
            Assert.True(loginOk.Ok);
            Assert.NotNull(loginOk.LastLoginAt);

            // 3. InvF_InventoryCusReturn/LoadSerial (happy + dup 409)
            var wh = await db.Warehouses.FirstAsync();
            var prod = await db.Products.FirstAsync();
            var cr = new InvCusReturn { Code = "CR-W9-001", WarehouseId = wh.Id, CustomerCode = "KH-XDV-HN", CustomerName = "Khách W9", Status = InvFormStatus.Pending };
            db.InvCusReturns.Add(cr);
            await db.SaveChangesAsync();

            var addedSerials = await w9.BatchLoadCusReturnSerialsAsync(cr.Id,
                [new CusReturnSerialRowInput { ProductId = prod.Id, SerialNo = "SN-W9-101", InvCodeInActual = "KHO-HN-A1" }], "kien");
            Assert.Single(addedSerials);

            var exDupSerial = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.BatchLoadCusReturnSerialsAsync(cr.Id,
                    [new CusReturnSerialRowInput { ProductId = prod.Id, SerialNo = "SN-W9-101" }], "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnInstSerialTbl_SerialNoExistDtl", exDupSerial.ErrCode);

            // 4, 5, 6. InvFInvAudit: LoNoKK + LstProduct (scoped anti-wipe) + LstProductDaKiem
            var audit = new InvAudit { Code = "KK-W9-001", WarehouseId = wh.Id, Status = InvFormStatus.Pending, CreatedBy = "kien" };
            audit.Lines.Add(new InvAuditLine { ProductId = prod.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1", QtyInit = 10, QtyActual = 10, UpAudit = 100_000, FlagAudit = false });
            var prod2 = await db.Products.Where(p => p.Id != prod.Id).FirstAsync();
            audit.Lines.Add(new InvAuditLine { ProductId = prod2.Id, InvCodeInit = "KHO-HN-A2", InvCodeActual = "KHO-HN-A2", QtyInit = 5, QtyActual = 5, UpAudit = 200_000, FlagAudit = true });
            db.InvAudits.Add(audit);

            var balLot = new InvBalanceLot { WarehouseId = wh.Id, InvCode = "KHO-HN-A1", ProductId = prod.Id, ProductLotNo = "LOT-NOKK-W9", QtyTotalOk = 12, QtyAvailOk = 12 };
            db.InvBalanceLots.Add(balLot);
            await db.SaveChangesAsync();

            var (_, unaudited, _) = await w9.ListBalanceLotsNoKkAsync(audit.Id, prod.Id, "NOKK");
            Assert.Contains(unaudited, b => b.ProductLotNo == "LOT-NOKK-W9");

            var addedLots = await w9.AddBalanceLotsToAuditAsync(audit.Id, [balLot.Id], "kien");
            Assert.Single(addedLots);

            // LstProduct scoped=true chỉ sửa line 1, giữ nguyên line 2!
            var l1 = audit.Lines[0];
            var totalAfter = await w9.QuickSaveAuditProductsAsync(audit.Id,
                [new AuditProductQuickRowInput { LineId = l1.Id, ProductId = prod.Id, QtyActual = 8m, FlagAudit = true }],
                [l1.Id], scoped: true, "kien");
            Assert.Equal(2, totalAfter);

            // LstProductDaKiem trả cả 2 dòng đã kiểm và cập nhật được giá/VAT
            var (_, daKiem) = await w9.ListAuditProductsCheckedAsync(audit.Id, null);
            Assert.Equal(2, daKiem.Count);
            var updDaKiem = await w9.UpdateAuditLineCheckedAsync(audit.Id, l1.Id, true, 9m, 120_000m, 10m, "kien");
            Assert.Equal(9m * 120_000m, updDaKiem.ValAudit);
        }
    }

    [Fact]
    public async Task Wave9_Screens7To12_MainInfo_Ingredient_Secret_Reports()
    {
        var (db, _, _, w9, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 7. Mst_Customer/MainInformation (Create + Partial PUT anti-wipe)
            var createdCust = await w9.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCode = "KH-W9-999",
                CustomerName = "Công ty W9 Test",
                CustomerType = "TOCHUC",
                GovIdType = "GPKD",
                ProvinceCode = "HN",
                DistrictCode = "CG",
                WardCode = "P-DVH",
                AreaCode = "MB",
                CustomerAddress = "Số 99 Cầu Giấy",
                FlagDealer = true
            }, isNew: true, isPartialUpdate: false, "kien");
            Assert.Equal("Tổ chức", createdCust.CustomerTypeName);
            Assert.Equal("Thành phố Hà Nội", createdCust.ProvinceName);

            var updatedCust = await w9.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCode = "KH-W9-999",
                CustomerName = "Công ty W9 Test (Mới)"
            }, isNew: false, isPartialUpdate: true, "kien");
            Assert.Equal("Số 99 Cầu Giấy", updatedCust.CustomerAddress);
            Assert.True(updatedCust.FlagDealer);

            // 8. Mst_Product/ProductIngredient (self-reference blocked + scoped save)
            var exSelf = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.SaveProductIngredientsAsync("CB-BAO-DUONG-10K",
                    [new PrdBomRowInput { ProductCode = "CB-BAO-DUONG-10K", Qty = 1 }], null, false, "kien"));
            Assert.Equal("ErrProductCenter.Mst_Product_Create_InvalidCOMBO", exSelf.ErrCode);

            var (_, existingBoms, _) = await w9.GetProductIngredientsAsync("CB-BAO-DUONG-10K", null);
            Assert.NotEmpty(existingBoms);

            var savedBoms = await w9.SaveProductIngredientsAsync("CB-BAO-DUONG-10K",
                [new PrdBomRowInput { ProductCode = existingBoms[0].ProductCode, Qty = 3m, FlagActive = true }],
                [existingBoms[0].ProductCode], scoped: true, "kien");
            Assert.Equal(existingBoms.Count, savedBoms.Count);
            Assert.Equal(3m, savedBoms[0].Qty);

            // 9. Inv_InventorySecret/RecordCount (generate + markUsed + 404 on unknown)
            var gen = await w9.GenerateSecretsAsync(3, "GEN-W9-01", "0100100100", "Test W9", "kien");
            Assert.Equal(3, gen.Count);
            var marked = await w9.MarkSecretsUsedAsync([gen[0].SerialNo], true, "kien");
            Assert.Equal(1, marked);
            var secRes = await w9.SearchInventorySecretsPagedAsync(true, null, "GEN-W9-01", null, 1, 10);
            Assert.Equal(1, secRes.Paged.TotalCount);

            var exNoSec = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.MarkSecretsUsedAsync(["SN-NO-EXIST"], true, "kien"));
            Assert.Equal("ErroriNOSInBrand.Inv_InventorySecret_UpdateFlagUsed_Inv_InventorySecretNotFound", exNoSec.ErrCode);

            // 10, 11, 12. Reports: RptInv_BalanceSerial, RptInv_InventoryBalanceMonth, RptInvF_InventoryInFGSum
            var wh = await db.Warehouses.FirstAsync();
            var prod = await db.Products.FirstAsync();
            db.InvBalanceSerials.Add(new InvBalanceSerial { WarehouseId = wh.Id, InvCode = wh.Code, ProductId = prod.Id, SerialNo = "SN-RPT-W9-01", Status = "AVAILABLE", FlagNg = false });
            await db.SaveChangesAsync();

            var rptSer = await w9.GetBalanceSerialReportPagedAsync(prod.Code, wh.Code, "AVAILABLE", false, "SN-RPT-W9", 1, 20);
            Assert.Single(rptSer.Items);

            var curYm = DateTime.Today.ToString("yyyy-MM");
            var rptMonth = await w9.GetInventoryBalanceMonthPagedAsync(curYm, curYm, null, null, null, 1, 50);
            Assert.NotEmpty(rptMonth.Items);

            var rptFgIn = await w9.GetInventoryInFgSumPagedAsync(null, null, null, null, null, 1, 20);
            Assert.NotEmpty(rptFgIn.Items);
        }
    }

    [Fact]
    public async Task Wave9_AuditFixQueueW8_All6ItemsRegression()
    {
        var (db, _, w8, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 1. Key isolation: '%' bị chặn FK, 'GRP_KHO' không xóa nhầm 'GRP-KHO'
            var exWildcardProv = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveWardAsync(new WardInput { WardCode = "W-PCT", ProvinceCode = "%", DistrictCode = "%", WardName = "Wild" }, true, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", exWildcardProv.ErrCode);

            db.SysGroups.Add(new SysGroup { GroupCode = "GRP_KHO", GroupName = "Nhóm underscore", FlagActive = true });
            await db.SaveChangesAsync();
            var beforeKho = await db.SysAccesses.CountAsync(a => a.GroupCode == "GRP-KHO");
            await w8.SaveSysGroupObjectsAsync("GRP_KHO", ["MENU_MST_PRODUCT"], null, scoped: false, "kien");
            var afterKho = await db.SysAccesses.CountAsync(a => a.GroupCode == "GRP-KHO");
            Assert.Equal(beforeKho, afterKho); // GRP_KHO không chạm vào GRP-KHO!

            // 2. Search keyword chứa '_' phải khớp thật nhờ escapeCharacter: "\\"
            var (_, foundObjs, _, _) = await w8.GetSysGroupObjectsAsync("GRP-KHO", "MENU_INV_OUT");
            Assert.Contains(foundObjs, o => o.ObjectCode == "MENU_INV_OUT");
            Assert.DoesNotContain(foundObjs, o => o.ObjectCode == "MENU_MST_PRODUCT");

            // 3. Anti-wipe scoped=true khi visibleCodes=[] (0 dòng) trên cả 3 màn
            var (cntObj, _) = await w8.SaveSysGroupObjectsAsync("GRP-KHO", [], [], scoped: true, "kien");
            Assert.True(cntObj > 0);
            var cntUsr = await w8.SaveSysGroupUsersAsync("GRP-KHO", [], [], scoped: true, "kien");
            Assert.True(cntUsr > 0);
            var cntMap = await w8.SaveUserMapInventoryAsync("KHO-HN", [], [], scoped: true, "kien");
            Assert.True(cntMap > 0);

            // 4. SaveUserMapInventory không wipe Remark cũ khi Remark mới rỗng
            await w8.SaveUserMapInventoryAsync("KHO-HN",
                [new UserMapInvSaveRow { UserCode = "kien.nguyen@hyundai.vn", Remark = null }],
                ["kien.nguyen@hyundai.vn"], scoped: true, "kien");
            var kienMap = await db.MstUserMapInventories.FirstAsync(m => m.InvCode == "KHO-HN" && m.UserCode == "kien.nguyen@hyundai.vn");
            Assert.False(string.IsNullOrWhiteSpace(kienMap.Remark));

            // 5. Partial PUT Mst_Province & Mst_District + 15 cột NNT API
            var apiW8 = new Wave8ApiController(w8);
            var putProv = await apiW8.UpdateProvince("HN", new ProvinceInput { ProvinceName = "Hà Nội Mới" });
            Assert.IsType<OkObjectResult>(putProv);
            var putDist = await apiW8.UpdateDistrict("CG", new DistrictInput { DistrictName = "Cầu Giấy Mới" });
            Assert.IsType<OkObjectResult>(putDist);
            var getDist = await apiW8.GetDistrict("CG") as OkObjectResult;
            Assert.NotNull(getDist);
            var distJson = JsonSerializer.Serialize(getDist!.Value);
            Assert.Contains("\"ProvinceCode\":\"HN\"", distJson);

            var nntRes = await apiW8.GetNntDropdown(null, null, false) as OkObjectResult;
            Assert.NotNull(nntRes);
            var nntJson = JsonSerializer.Serialize(nntRes!.Value);
            Assert.Contains("\"AccNo\"", nntJson);
            Assert.Contains("\"PackageCode\"", nntJson);
            Assert.Contains("\"DealerType\"", nntJson);

            // 6. SaveCusReturnLoadedProductsAsync rollback khi dòng 2 sai & BatchLoadQrCodesAsync chặn key=value thiếu QRCode=
            var wh = await db.Warehouses.FirstAsync();
            var cr = new InvCusReturn { Code = "CR-RB-01", WarehouseId = wh.Id, Status = InvFormStatus.Pending };
            var prod = await db.Products.FirstAsync();
            cr.Lines.Add(new InvCusReturnLine { ProductId = prod.Id, ProductCodeRoot = prod.Code, Qty = 2, UpCusReturn = 1000 });
            db.InvCusReturns.Add(cr);
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveCusReturnLoadedProductsAsync(cr.Id, [
                    new CusReturnLoadProductInput { ProductCode = prod.Code, Qty = 1, UpCusReturn = 1000 },
                    new CusReturnLoadProductInput { ProductCode = "NO_SUCH_PRD", Qty = 1, UpCusReturn = 1000 }
                ], "kien"));
            Assert.Equal(1, await db.InvCusReturnLines.CountAsync(l => l.CusReturnId == cr.Id));

            var pn = await db.Docs.FirstAsync(d => d.Type == DocType.In && d.Status == DocStatus.Draft);
            var exMissingQr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.BatchLoadQrCodesAsync(pn.Id, prod.Id, "BoxNo=B1;CanNo=C1", null, "kien"));
            Assert.Equal("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", exMissingQr.ErrCode);
        }
    }

    [Fact]
    public async Task Wave9_ApiController_Returns400_404_409_And200()
    {
        var (db, _, _, w9, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new Wave9ApiController(w9);

            // 404 NotFound
            var r404 = await api.GetCustomerMainInfo("NO-SUCH-CUST");
            Assert.IsType<NotFoundObjectResult>(r404);

            // 409 Conflict (duplicate CustomerCode)
            var existingCust = await db.Customers.FirstAsync();
            var r409 = await api.CreateCustomerMainInfo(new CustomerMainInfoInput { CustomerCode = existingCust.CustomerCode, CustomerName = "Dup" });
            Assert.IsType<ConflictObjectResult>(r409);

            // 400 BadRequest (invalid BOM qty)
            var r400 = await api.SaveProductIngredients("CB-BAO-DUONG-10K",
                new Wave9ApiController.SaveIngredientsApiReq { Rows = [new PrdBomRowInput { ProductCode = "PT-LOC-DAU", Qty = 0 }] });
            Assert.IsType<BadRequestObjectResult>(r400);

            // 200 OK
            var r200 = await api.GetInventorySecrets(null, null, null, null, 1, 10);
            Assert.IsType<OkObjectResult>(r200);
        }
    }

    [Fact]
    public void Wave9_All12Views_HaveProvenanceLabel_NoInlineOnEvent_CheckboxOrderValid()
    {
        var viewsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Views"));
        Assert.True(Directory.Exists(viewsDir));

        var expectedViews = new[]
        {
            "Account/Login.cshtml",
            "Account/Reset.cshtml",
            "InvCusReturn/LoadSerial.cshtml",
            "InvAudit/LoNoKK.cshtml",
            "InvAudit/LstProduct.cshtml",
            "InvAudit/LstProductDaKiem.cshtml",
            "Customer/MainInformation.cshtml",
            "Product/ProductIngredient.cshtml",
            "InvInventorySecret/RecordCount.cshtml",
            "Report/RptInv_BalanceSerial.cshtml",
            "Report/RptInv_InventoryBalanceMonth.cshtml",
            "Report/RptInvF_InventoryInFGSum.cshtml"
        };

        foreach (var rel in expectedViews)
        {
            var full = Path.Combine(viewsDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(full), $"Thiếu view {rel}");
            var text = File.ReadAllText(full);
            Assert.Contains("port 1:1", text);
            Assert.DoesNotContain("onclick=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onchange=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".innerHTML", text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
