using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test Turbo-B Wave 4 (12 màn hình canonical) + 3 mục Audit Fix Queue Wave 3.
/// </summary>
public class TurboBWave4Tests
{
    private static (AppDbContext db, IWmsService wms, ITurboBWave3Service w3, ITurboBWave4Service w4, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var w3 = new TurboBWave3Service(db);
        var w4 = new TurboBWave4Service(db);
        return (db, wms, w3, w4, conn);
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
    public async Task Screens1_2_SysUser_ChangePassword_And_CheckOld_And_PartialPut()
    {
        var (db, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            await TurboBWave2Seeder.SeedAsync(db);
            await TurboBWave4Seeder.SeedAsync(db);

            // Guard MK < 6 ký tự
            var exShort = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.ChangePasswordAsync(new ChangePasswordReq { UserCode = "ADMIN", PassNew = "12345", ConfPass = "12345" }, "test"));
            Assert.Equal(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordNew, exShort.ErrCode);

            // Guard user không tồn tại
            var exNotFound = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.ChangePasswordAsync(new ChangePasswordReq { UserCode = "NO_USER", PassNew = "123456", ConfPass = "123456" }, "test"));
            Assert.Equal(Wave4ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, exNotFound.ErrCode);

            // Guard sai MK cũ
            var exWrongOld = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.ChangePasswordCheckOldAsync(new ChangePasswordCheckOldReq
                {
                    UserCode = "ADMIN", PassOld = "wrongpass", PassNew = "abcdef", ConfPass = "abcdef"
                }, "test"));
            Assert.Equal(Wave4ErrorCodes.Sys_User_ChangePassword_InvalidPasswordOld, exWrongOld.ErrCode);

            // Đổi MK hợp lệ có kiểm tra MK cũ (seed = 123456)
            await w4.ChangePasswordCheckOldAsync(new ChangePasswordCheckOldReq
            {
                UserCode = "ADMIN", PassOld = "123456", PassNew = "newpass123", ConfPass = "newpass123"
            }, "test");

            // Đổi lại bằng admin reset
            await w4.ChangePasswordAsync(new ChangePasswordReq
            {
                UserCode = "ADMIN", PassNew = "admin999", ConfPass = "admin999"
            }, "test");

            // Partial PUT anti-wipe: chỉ cập nhật PhoneNo, giữ nguyên Email & UserName
            var before = await w4.GetSysUserAsync("ADMIN");
            var updated = await w4.UpdateSysUserPartialAsync("ADMIN", new SysUserPartialUpdateReq { PhoneNo = "0988777666" }, "test");
            Assert.Equal("0988777666", updated.PhoneNo);
            Assert.Equal(before!.Email, updated.Email);
            Assert.Equal(before.UserName, updated.UserName);
        }
    }

    [Fact]
    public async Task Screen3_StopService_GuardsReason4Empty_And_SavesValid()
    {
        var (db, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            await TurboBWave4Seeder.SeedAsync(db);

            // Lý do "4" mà OtherReasonDetail rỗng -> CHẶN
            var exEmpty4 = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.CreateStopServiceAsync(new StopServiceReq { UserCode = "ADMIN", ReasonCode = "4", OtherReasonDetail = "   " }, "test"));
            Assert.Equal(Wave4ErrorCodes.Mst_NNT_UpdServiceStop_InvalidServiceStopStatus, exEmpty4.ErrCode);

            // Lý do không hợp lệ
            var exBad = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.CreateStopServiceAsync(new StopServiceReq { UserCode = "ADMIN", ReasonCode = "9" }, "test"));
            Assert.Equal(Wave4ErrorCodes.Mst_NNT_UpdServiceStop_InvalidServiceStopStatus, exBad.ErrCode);

            // Lý do "4" hợp lệ có mô tả chi tiết
            var saved = await w4.CreateStopServiceAsync(new StopServiceReq
            {
                UserCode = "ADMIN", ReasonCode = "4", OtherReasonDetail = "Chuyển đổi sang hệ thống nội bộ"
            }, "test");
            Assert.Equal("4", saved.ReasonCode);
            Assert.Equal("Lý do khác", saved.ReasonText);
            Assert.Equal("Chuyển đổi sang hệ thống nội bộ", saved.OtherReasonDetail);
        }
    }

    [Fact]
    public async Task Screens4_5_Register_VnPayReturn_And_GenNetwork()
    {
        var (db, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            await TurboBWave4Seeder.SeedAsync(db);

            // ORD-2026-0002 đang PENDING -> GenNetwork chưa READY
            var pending = await w4.CheckRegisterOrderAndGenNetworkAsync("ORD-2026-0002", "NET-HTC-02", "test");
            Assert.False(pending.Ready);
            Assert.Equal("PENDING", pending.GenStatus);

            // Callback VNPay Return thành công (vnp_ResponseCode=00)
            var paid = VnPayTestSigner.Query("VNP20260002", 3_600_000m);
            var ret = await w4.ProcessRegisterVnPayReturnAsync(VnPayTestSigner.Req(paid, "ORD-2026-0002", "NET-HTC-02"), "vnpay", paid);
            Assert.True(ret.Success);
            Assert.Equal("APPROVED", ret.Order!.Status);

            // Kiểm tra lại GenNetwork -> READY & FlagNetworkExist = true
            var ready = await w4.CheckRegisterOrderAndGenNetworkAsync("ORD-2026-0002", "NET-HTC-02", "test");
            Assert.True(ready.Ready);
            Assert.Equal("READY", ready.GenStatus);
            Assert.True(ready.Network!.FlagNetworkExist);
        }
    }

    [Fact]
    public async Task Screens6_7_License_Order_Discount_VnPayReturn_And_PartialPut()
    {
        var (db, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            await TurboBWave4Seeder.SeedAsync(db);

            // Áp mã giảm giá IDOC10 (10%) cho gói discountable (PKG-STD-1Y = 3.6M) + non-discountable (PKG-ADD-USER5 = 1.2M)
            var ord = await w4.CreateLicenseOrderAsync(new CreateLicenseOrderReq
            {
                DlCode = "DL-VN-01",
                DiscountCode = "IDOC10",
                PaymentType = "0",
                AutoApprove = false,
                Items =
                [
                    new CreateLicenseOrderItemReq { PackageId = "PKG-STD-1Y", Qty = 1 },
                    new CreateLicenseOrderItemReq { PackageId = "PKG-ADD-USER5", Qty = 1 }
                ]
            }, "test");
            Assert.Equal(4_800_000m, ord.TotalCost);
            Assert.Equal(360_000m, ord.DiscountVal); // Chỉ giảm 10% trên gói IsDiscountable
            Assert.Equal(4_440_000m, ord.TotalAmountActual);

            // VNPay return kích hoạt License
            var paid = VnPayTestSigner.Query(ord.PaymentCode!, 4_440_000m);
            var ret = await w4.ProcessLicenseVnPayReturnAsync(VnPayTestSigner.Req(paid, ord.OrderCode), "vnpay", paid);
            Assert.True(ret.Success);
            Assert.Equal(2, ret.Licenses.Count);

            // Gọi lặp cùng kết quả: vẫn báo thành công nhưng không cấp thêm giấy phép
            var before = await db.OsInosOrgLicenses.CountAsync();
            Assert.True((await w4.ProcessLicenseVnPayReturnAsync(VnPayTestSigner.Req(paid), "vnpay", paid)).Success);
            Assert.Equal(before, await db.OsInosOrgLicenses.CountAsync());

            // Partial PUT anti-wipe trên OrgLicense
            var licKey = ret.Licenses[0].LicenseKey;
            var upd = await w4.UpdateOrgLicensePartialAsync(licKey, new OrgLicensePartialUpdateReq { LicStatus = "SUSPENDED" }, "admin");
            Assert.Equal("SUSPENDED", upd.LicStatus);
            Assert.Equal(ret.Licenses[0].PackageId, upd.PackageId);
            Assert.Equal(ord.OrderCode, upd.OrderCode);
        }
    }

    [Theory]
    [InlineData("sai chữ ký")]
    [InlineData("thiếu chữ ký")]
    [InlineData("sai số tiền")]
    [InlineData("sai mã website")]
    [InlineData("đơn khác")]
    public async Task VnPay_KetQuaKhongDangTin_KhongGhiGiVaoDon(string kind)
    {
        var (db, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            await TurboBWave4Seeder.SeedAsync(db);
            var q = VnPayTestSigner.Query("VNP20260002", kind == "sai số tiền" ? 1_000m : 3_600_000m,
                tmnCode: kind == "sai mã website" ? "WEBKHAC1" : VnPayTestSigner.TmnCode);
            if (kind == "sai chữ ký") q["vnp_SecureHash"] = new string('0', 128);
            if (kind == "thiếu chữ ký") q["vnp_SecureHash"] = null;
            var licences = await db.OsInosOrgLicenses.CountAsync();

            var ret = await w4.ProcessLicenseVnPayReturnAsync(VnPayTestSigner.Req(q, kind == "đơn khác" ? "ORD-2026-0001" : null), "vnpay", q);

            Assert.False(ret.Success);
            var order = await db.OsInosOrders.AsNoTracking().FirstAsync(o => o.OrderCode == "ORD-2026-0002");
            Assert.Equal("PENDING", order.Status);
            Assert.Null(order.VnpResponseCode);
            Assert.Null(order.VnpSecureHash);
            Assert.Equal(licences, await db.OsInosOrgLicenses.CountAsync());
        }
    }

    [Theory]
    [InlineData(null, VnPayTestSigner.TmnCode)]
    [InlineData(VnPayTestSigner.Secret, null)]
    [InlineData("RAOEXHYVSDDIIENYWSLDIIZTANRPADBB", VnPayTestSigner.TmnCode)]
    public void VnPay_ThieuKhoaHoacDungKhoaCongKhai_ThiTuChoi(string? secret, string? tmnCode)
        => Assert.NotNull(VnPaySignature.Reject(VnPayTestSigner.Query("X", 1000m), n => n == "VNP_HASHSECRET" ? secret : tmnCode));

    [Fact]
    public async Task Screens11_12_InvFInventoryInFG_Update_Serial_And_AntiWipe()
    {
        var (db, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            await TurboBWave4Seeder.SeedAsync(db);

            var serials = await w4.GetSerialsAsync("PNFG-202608-001", "PT-LOC-DAU");
            Assert.Equal(2, serials.Count);

            var addedSer = await w4.AddSerialAsync(new InvFInventoryInFGInstSerial
            {
                IF_InvInFGNo = "PNFG-202608-001",
                PartCode = "PT-LOC-DAU",
                SerialNo = "INB-LOCDAU-TEST99"
            }, "test");
            Assert.Equal("INB-LOCDAU-TEST99", addedSer.SerialNo);

            // Partial PUT chỉ sửa Remark -> không làm mất Details hay InvCode
            var afterHdr = await w4.UpdateInventoryInFGPartialAsync("PNFG-202608-001",
                new InvFInventoryInFGUpdateReq { Remark = "Đã kiểm tra xong" }, "test");
            Assert.Equal("Đã kiểm tra xong", afterHdr.Remark);
            Assert.Equal("KHO-HN", afterHdr.InvCode);
            Assert.Equal(2, afterHdr.Details.Count);

            // Guard Qty <= 0
            var exQty = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.UpdateInventoryInFGPartialAsync("PNFG-202608-001", new InvFInventoryInFGUpdateReq
                {
                    Details = [new InvFInventoryInFGDtlItemReq { PartCode = "PT-LOC-DAU", Qty = 0m }]
                }, "test"));
            Assert.Equal(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid, exQty.ErrCode);
        }
    }

    [Fact]
    public async Task W3_AuditFix_ByInvCodeLeaf_ExcludesParentWarehouse_FlagInOut()
    {
        var (db, wms, w3, _, conn) = NewEnv();
        using (conn)
        {
            var p1 = await wms.CreateProductAsync(new Product { Code = "PT-01", ProductCodeUser = "PT-01", Name = "Lọc dầu", CostPrice = 100_000, FlagActive = true });
            var whParent = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-TONG", Name = "Kho Tổng" });
            var whLeaf = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-CON", Name = "Kho Con Lá" });

            db.MstInventories.AddRange(
                new MstInventory { InvCode = "KHO-TONG", InvName = "Kho Tổng", FlagInOut = true, FlagActive = true },
                new MstInventory { InvCode = "KHO-CON", InvName = "Kho Con Lá", InvCodeParent = "KHO-TONG", FlagInOut = true, FlagActive = true }
            );
            await db.SaveChangesAsync();

            var inParent = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = whParent, Code = "PN-P", Date = DateTime.Today }, [(p1, 10, 100_000m, null)]);
            await wms.PostDocAsync(inParent);
            var inLeaf = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = whLeaf, Code = "PN-L", Date = DateTime.Today }, [(p1, 5, 100_000m, null)]);
            await wms.PostDocAsync(inLeaf);

            var res = await w3.GetRptInvInventoryBalanceByInvCodeLeafAsync(new RptInvBalanceByInvCodeLeafFilter { ReportDateUTC = DateTime.Today });
            Assert.Single(res.Page.Items);
            Assert.Equal("KHO-CON", res.Page.Items[0].InvCode);
            Assert.Equal(500_000m, res.SumTotalValInv);
        }
    }

    [Fact]
    public async Task W3_AuditFix_SysAccess_FiltersInactive_And_SyncsSysAccesses()
    {
        var (db, _, w3, _, conn) = NewEnv();
        using (conn)
        {
            db.SysObjects.AddRange(
                new SysObject { ObjectCode = "MENU_ACTIVE", ObjectName = "Menu active", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "MENU_OFF", ObjectName = "Menu inactive", ObjectType = "MENU", FlagActive = false },
                new SysObject { ObjectCode = "BTN_A", ObjectName = "Nút A", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_B", ObjectName = "Nút B", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_OFF", ObjectName = "Nút inactive", ObjectType = "FUNC", FlagActive = false }
            );
            db.SysGroups.Add(new SysGroup { GroupCode = "GRP_1", GroupName = "Nhóm 1", FlagActive = true });
            db.SysAccesses.Add(new SysAccess { GroupCode = "GRP_1", ObjectCode = "MENU_ACTIVE" });
            await db.SaveChangesAsync();

            var menus = await w3.GetSysMenusAsync();
            var funcs = await w3.GetSysFuncsAsync();
            Assert.Single(menus);
            Assert.Equal("MENU_ACTIVE", menus[0].ObjectCode);
            Assert.Equal(2, funcs.Count);
            Assert.DoesNotContain(funcs, f => f.ObjectCode == "BTN_OFF");

            // Gán BTN_A và BTN_B vào MENU_ACTIVE -> GRP_1 đang giữ MENU_ACTIVE phải tự nhận BTN_A & BTN_B trong SysAccesses
            await w3.SaveMenuFunctionsAsync(new SysAccessMenuFuncSaveReq
            {
                MenuCode = "MENU_ACTIVE",
                FunctionCodes = ["BTN_A", "BTN_B"]
            }, "admin");

            var grpAccess = await db.SysAccesses.Where(a => a.GroupCode == "GRP_1").Select(a => a.ObjectCode).ToListAsync();
            Assert.Contains("BTN_A", grpAccess);
            Assert.Contains("BTN_B", grpAccess);

            // Bỏ BTN_B khỏi MENU_ACTIVE -> GRP_1 phải tự xóa BTN_B khỏi SysAccesses
            await w3.SaveMenuFunctionsAsync(new SysAccessMenuFuncSaveReq
            {
                MenuCode = "MENU_ACTIVE",
                FunctionCodes = ["BTN_A"]
            }, "admin");
            grpAccess = await db.SysAccesses.Where(a => a.GroupCode == "GRP_1").Select(a => a.ObjectCode).ToListAsync();
            Assert.Contains("BTN_A", grpAccess);
            Assert.DoesNotContain("BTN_B", grpAccess);
        }
    }
}
