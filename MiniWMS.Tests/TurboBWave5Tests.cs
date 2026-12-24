using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test (âm + dương) cho Turbo-B Wave 5 (12 màn hình canonical)
/// và xác nhận vá dứt điểm 3 mục Audit Fix Queue Wave 4.
/// </summary>
public class TurboBWave5Tests
{
    private static (AppDbContext db, IWmsService wms, ITurboBWave4Service w4, ITurboBWave5Service w5, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var w4 = new TurboBWave4Service(db);
        var w5 = new TurboBWave5Service(db, tenant);
        return (db, wms, w4, w5, conn);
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

    private static async Task SeedFullAsync(AppDbContext db)
    {
        await Seeder.SeedAsync(db);
    }

    [Fact]
    public async Task Screen1_HomeAbout_ReturnsSystemSummary()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);
            var about = await w5.GetAboutSummaryAsync();
            Assert.True(about.WarehouseCount >= 2);
            Assert.True(about.ProductCount >= 5);
            Assert.True(about.PartCount >= 3);
            Assert.True(about.CostPriceHistCount >= 1);
        }
    }

    [Fact]
    public async Task Screen2_RegisterActiveAccount_NegativeAndPositive()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Âm 1: thiếu UUID/NetworkId -> ErridnInventory.Sys_User_Activate
            var exMissing = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ActivateAccountAsync("", "NET-HTC-01", "test"));
            Assert.Equal(Wave5ErrorCodes.Sys_User_Activate, exMissing.ErrCode);

            // Âm 2: UUID không tồn tại -> ErridnInventory.Sys_User_CheckDB_UserCodeNotFound
            var exNotFound = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ActivateAccountAsync("uuid-no-such", "NET-HTC-01", "test"));
            Assert.Equal(Wave5ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, exNotFound.ErrCode);

            // Âm 3: chưa chọn vai thì chưa bật được
            var exNoRole = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ActivateAccountAsync("uuid-pending-001", "NET-HTC-01", "test"));
            Assert.Equal(Wave5ErrorCodes.Sys_User_Activate, exNoRole.ErrCode);
            (await db.SysUsers.FirstAsync(x => x.UserCode == "PENDING_ACT")).DepartmentCode = "KT";
            await db.SaveChangesAsync();

            // Dương: kích hoạt PENDING_ACT (uuid-pending-001)
            var ok = await w5.ActivateAccountAsync("uuid-pending-001", "NET-HTC-01", "test");
            Assert.True(ok.Success);
            Assert.Equal("PENDING_ACT", ok.UserCode);

            var u = await db.SysUsers.FirstAsync(x => x.UserCode == "PENDING_ACT");
            Assert.True(u.FlagActive);
            Assert.Equal("ACTIVATED", u.VerificationCode);
        }
    }

    [Fact]
    public async Task Screen3_CustomerAdditionalInfo_PartialPutAntiWipe_And_NotFoundGuard()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Âm: khách hàng không tồn tại
            var ex = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.UpdateCustomerAdditionalInfoPartialAsync("NO-SUCH-CUST", new CustomerAdditionalInfoPartialReq { RepresentName = "A" }, "test"));
            Assert.Equal(Wave5ErrorCodes.Mst_Customer_CheckDB_CustomerNotFound, ex.ErrCode);

            var info = await w5.GetCustomerAdditionalInfoAsync(null);
            Assert.NotNull(info.Customer);
            Assert.True(info.GovIDTypes.Count >= 4);
            Assert.True(info.DynamicFields.Count >= 3);

            var code = info.Customer!.CustomerCode;
            var origName = info.Customer.CustomerName;
            var origPhone = info.Customer.CustomerPhoneNo;

            // Dương: Partial PUT chỉ cập nhật RepresentName & CustomDataDict -> không làm mất CustomerName/PhoneNo
            var updated = await w5.UpdateCustomerAdditionalInfoPartialAsync(code, new CustomerAdditionalInfoPartialReq
            {
                RepresentName = "Nguyễn Đại Diện W5",
                GovIdType = "CCCD",
                CustomDataDict = new Dictionary<string, string> { ["KHU_VUC_UU_TIEN"] = "Miền Bắc" }
            }, "test");
            Assert.Equal("Nguyễn Đại Diện W5", updated.RepresentName);
            Assert.Equal("Căn cước công dân", updated.GovIdTypeName);
            Assert.Equal(origName, updated.CustomerName);
            Assert.Equal(origPhone, updated.CustomerPhoneNo);
            Assert.Contains("Miền Bắc", updated.ListOfCustDynamicFieldValue);
        }
    }

    [Fact]
    public async Task Screen4_AccountForget_NegativeAndPositive()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Không gửi được email: không đổi mật khẩu, cùng một câu dù tài khoản có hay không
            var before = await db.SysUsers.AsNoTracking().Where(u => u.UserCode == "ADMIN").Select(u => u.UserPassword + "|" + u.UserPasswordHash).SingleAsync();
            var missing = await w5.ResetPasswordByForgetAsync(new ForgetPasswordReq { Email = "unknown@vinacore.vn", Mst = "0100109106" }, "test");
            var real = await w5.ResetPasswordByForgetAsync(new ForgetPasswordReq { Email = "admin@vinacore.vn", Mst = "0100109106", NewPassword = "NewPassW5!" }, "test");
            Assert.False(real.Success);
            Assert.Equal(missing.Message, real.Message);
            Assert.Equal(before, await db.SysUsers.AsNoTracking().Where(u => u.UserCode == "ADMIN").Select(u => u.UserPassword + "|" + u.UserPasswordHash).SingleAsync());
            await Assert.ThrowsAsync<SkycicBizException>(() => w5.ResetPasswordByForgetAsync(new ForgetPasswordReq { Email = "" }, "test"));
        }
    }

    [Fact]
    public async Task Screen5_ProductGetBom_SaveTransactionRollback_And_Positive()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            var prods = await db.Products.OrderBy(p => p.Id).Take(3).ToListAsync();
            var parentCode = prods[0].Code;
            var child1 = prods[1].Code;
            var child2 = prods[2].Code;

            // Âm: tự tham chiếu chính mình -> ném lỗi & rollback
            var exSelf = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveBomAsync(parentCode, [new BomItemReq { ProductCode = parentCode, Qty = 1m }], "test"));
            Assert.Equal(Wave5ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_InvalidProductType, exSelf.ErrCode);

            // Dương: lưu BOM hợp lệ & truy vấn lại
            var saved = await w5.SaveBomAsync(parentCode,
            [
                new BomItemReq { ProductCode = child1, Qty = 3m },
                new BomItemReq { ProductCode = child2, Qty = 2m }
            ], "test");
            Assert.Equal(2, saved.Count);
            Assert.Contains(saved, x => x.ProductCode == child1 && x.Qty == 3m);
        }
    }

    [Fact]
    public async Task Screens6_To_10_ModalCommon_SearchAndUnitCodes()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            var custs = await w5.SearchCustomersAsync(null);
            Assert.NotEmpty(custs);

            var whs = await w5.SearchInvOutWarehousesAsync("KHO");
            Assert.NotEmpty(whs);
            Assert.All(whs, w => Assert.True(w.FlagActive && w.FlagInOut));

            var outTypes = await w5.SearchInvOutTypesAsync(null);
            Assert.NotEmpty(outTypes);

            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();
            var units = await w5.GetLstUnitCodeByProductAsync(prod.Code);
            Assert.NotEmpty(units);
            Assert.Contains(units, u => u.ProductCode == prod.Code);

            var prods = await w5.SearchProductsAsync(prod.Code, null);
            Assert.NotEmpty(prods);
            Assert.Contains(prods, p => p.ProductCode == prod.Code);
        }
    }

    [Fact]
    public async Task Screen11_ImportExcelInFG_NegativeRollback_And_Positive()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Âm 1: PartCode không tồn tại -> Mst_Part_CheckDB_PartNotFound & rollback không tạo phiếu
            var exPart = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ImportExcelInFgAsync(new ImportInFgBatchReq
                {
                    IF_InvInFGNo = "INFG-ROLLBACK-01",
                    PersistToDoc = true,
                    Rows = [new ImportInFgRowReq { PartCode = "NO-PART", Qty = 5, ProductionDate = "2026-12-01" }]
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.Mst_Part_CheckDB_PartNotFound, exPart.ErrCode);
            Assert.False(await db.InvFInventoryInFGs.AnyAsync(d => d.IF_InvInFGNo == "INFG-ROLLBACK-01"));

            // Âm 2: Trùng mã PartCode trong batch
            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ImportExcelInFgAsync(new ImportInFgBatchReq
                {
                    IF_InvInFGNo = "INFG-ROLLBACK-02",
                    Rows =
                    [
                        new ImportInFgRowReq { PartCode = "TP-BO-PHANH", Qty = 2, ProductionDate = "2026-12-01" },
                        new ImportInFgRowReq { PartCode = "TP-BO-PHANH", Qty = 3, ProductionDate = "2026-12-01" }
                    ]
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid, exDup.ErrCode);

            // Âm 3: Qty <= 0
            var exQty = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.ImportExcelInFgAsync(new ImportInFgBatchReq
                {
                    IF_InvInFGNo = "INFG-ROLLBACK-03",
                    Rows = [new ImportInFgRowReq { PartCode = "TP-BO-PHANH", Qty = 0, ProductionDate = "2026-12-01" }]
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.Mst_Part_CheckDBQty_InvalidQty, exQty.ErrCode);

            // Dương: import hợp lệ lưu DB
            var ok = await w5.ImportExcelInFgAsync(new ImportInFgBatchReq
            {
                IF_InvInFGNo = "INFG-W5-OK-01",
                PersistToDoc = true,
                Rows =
                [
                    new ImportInFgRowReq { PartCode = "TP-BO-PHANH", Qty = 12, ProductionDate = "2026-12-01" },
                    new ImportInFgRowReq { PartCode = "TP-LOC-PRO", Qty = 25, ProductionDate = "2026-12-02" }
                ]
            }, "test");
            Assert.Equal(2, ok.Count);
            var savedDoc = await db.InvFInventoryInFGs.Include(d => d.Details).FirstAsync(d => d.IF_InvInFGNo == "INFG-W5-OK-01");
            Assert.Equal(2, savedDoc.Details.Count);
        }
    }

    [Fact]
    public async Task Screen12_InvCostPriceHistCalc_TransactionRollback_And_Save()
    {
        var (db, _, _, w5, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Âm 1: khoảng thời gian ngược
            var exDate = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.CalcCostPriceHistAsync(new CostPriceCalcReq
                {
                    InvCode = "KHO-HN",
                    EffectDTimeUTCFrom = "2026-12-31",
                    EffectDTimeUTCTo = "2026-12-01",
                    FlagAllProduct = true
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.Inv_CostPriceHist_Calc, exDate.ErrCode);

            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();
            var oldCost = prod.CostPrice;

            // Âm 2: Save batch có item sau bị lỗi -> Transaction phải rollback toàn bộ item đầu (không đổi Product.CostPrice)
            var exRollback = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w5.SaveCostPriceHistCalcAsync(new CostPriceSaveReq
                {
                    InvCode = "KHO-HN",
                    EffectDTimeUTCFrom = "2026-12-01",
                    EffectDTimeUTCTo = "2026-12-05",
                    Items =
                    [
                        new CostPriceSaveItemReq { ProductCode = prod.Code, UPInv = 999_999m },
                        new CostPriceSaveItemReq { ProductCode = "NO-SUCH-PRODUCT", UPInv = 100m }
                    ]
                }, "test"));
            Assert.Equal(Wave5ErrorCodes.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound, exRollback.ErrCode);
            var prodAfterFail = await db.Products.AsNoTracking().FirstAsync(p => p.Code == prod.Code);
            Assert.Equal(oldCost, prodAfterFail.CostPrice);

            // Dương: tính & lưu kỳ giá vốn thành công
            var calc = await w5.CalcCostPriceHistAsync(new CostPriceCalcReq
            {
                InvCode = "KHO-HN",
                EffectDTimeUTCFrom = DateTime.UtcNow.AddDays(-60).ToString("yyyy-MM-dd"),
                EffectDTimeUTCTo = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                FlagAllProduct = false,
                ProductCodes = [prod.Code]
            }, "test");
            Assert.Single(calc);

            var newCost = calc[0].UPInv + 5_000m;
            var saved = await w5.SaveCostPriceHistCalcAsync(new CostPriceSaveReq
            {
                InvCode = "KHO-HN",
                EffectDTimeUTCFrom = "2026-12-01",
                EffectDTimeUTCTo = "2026-12-05",
                Remark = "Kỳ kiểm thử W5",
                Items = [new CostPriceSaveItemReq { ProductCode = prod.Code, UPInv = newCost }]
            }, "test");
            Assert.Single(saved);
            Assert.True(saved[0].FlagIsCurrent);
            var prodAfterOk = await db.Products.AsNoTracking().FirstAsync(p => p.Code == prod.Code);
            Assert.Equal(newCost, prodAfterOk.CostPrice);
        }
    }

    // ── 3 UNIT TEST ÂM XÁC NHẬN VÁ DỨT ĐIỂM AUDIT FIX QUEUE WAVE 4 ──

    [Fact]
    public async Task W4_AuditFix1_MstNetwork_Has13CanonicalColumns()
    {
        var (db, _, _, _, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);
            var net = await db.MstNetworks.FirstAsync(n => n.NetworkId == "NET-HTC-01");
            Assert.False(string.IsNullOrWhiteSpace(net.NetworkName));
            Assert.False(string.IsNullOrWhiteSpace(net.GroupNetworkID));
            Assert.False(string.IsNullOrWhiteSpace(net.CoreAddr));
            Assert.False(string.IsNullOrWhiteSpace(net.PingAddr));
            Assert.False(string.IsNullOrWhiteSpace(net.XSysAddr));
            Assert.False(string.IsNullOrWhiteSpace(net.WSUrlAddr));
            Assert.False(string.IsNullOrWhiteSpace(net.DBUrlAddr));
            Assert.False(string.IsNullOrWhiteSpace(net.OrgIDSln));
        }
    }

    [Fact]
    public async Task W4_AuditFix2_NonExistentOrderCode_DoesNotFallback_And_VnPayReturnFails()
    {
        var (db, _, w4, _, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Truyền orderCode không tồn tại -> KHÔNG fallback sang đơn mới nhất, phải trả FAILED
            var gen = await w4.CheckRegisterOrderAndGenNetworkAsync("ORD-NOT-EXISTS-999", null, "test");
            Assert.False(gen.Ready);
            Assert.Equal("FAILED", gen.GenStatus);

            var lic = await w4.CheckLicenseOrderAndActivateAsync("ORD-NOT-EXISTS-999", "test");
            Assert.False(lic.Ready);
            Assert.Equal("FAILED", lic.GenStatus);

            var unknown = VnPayTestSigner.Query("KHONG-CO", 1_000m);
            var vnp = await w4.ProcessRegisterVnPayReturnAsync(VnPayTestSigner.Req(unknown, "ORD-NOT-EXISTS-999"), "test", unknown);
            Assert.False(vnp.Success);
            Assert.Null(vnp.Order);
        }
    }

    [Fact]
    public async Task W4_AuditFix3_InvFInventoryInFG_Approved_BlocksAllUpdates()
    {
        var (db, _, w4, _, conn) = NewEnv();
        using (conn)
        {
            await SeedFullAsync(db);

            // Duyệt phiếu PNFG-202608-001 -> APPROVE
            await w4.UpdateInventoryInFGPartialAsync("PNFG-202608-001", new InvFInventoryInFGUpdateReq
            {
                IF_InvInFGStatus = "APPROVE"
            }, "approver");

            // Âm 1: sửa Header (chỉ gửi Remark, Details = null) trên phiếu đã APPROVE -> PHẢI BỊ CHẶN!
            var exHdr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.UpdateInventoryInFGPartialAsync("PNFG-202608-001", new InvFInventoryInFGUpdateReq
                {
                    Remark = "Cố tình sửa sau duyệt"
                }, "attacker"));
            Assert.Equal(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvalidStatus, exHdr.ErrCode);

            // Âm 2: sửa với Details rỗng trên phiếu PENDING -> bị chặn
            var docPending = new InvFInventoryInFG
            {
                IF_InvInFGNo = "PNFG-PENDING-EMPTY",
                InvCode = "KHO-HN",
                IF_InvInFGStatus = "PENDING"
            };
            db.InvFInventoryInFGs.Add(docPending);
            await db.SaveChangesAsync();

            var exEmptyDtl = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.UpdateInventoryInFGPartialAsync("PNFG-PENDING-EMPTY", new InvFInventoryInFGUpdateReq
                {
                    Details = []
                }, "test"));
            Assert.Equal(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound, exEmptyDtl.ErrCode);
        }
    }
}
