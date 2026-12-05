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
/// Bộ Unit Test phủ toàn bộ 11 màn Wave 8 (âm + dương + anti-wipe + FK + không rò LOT/SHIFT/KCS + static views).
/// </summary>
public class Wave8Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave2Service w2, IWave8Service w8, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var inv = new InvOperationsService(db, wms);
        var w2 = new Wave2Service(db, wms);
        var w8 = new Wave8Service(db, wms);
        return (db, wms, inv, w2, w8, conn);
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
    public async Task Wave8_Screens1To6_GovTax_NNT_PhuTung_Province_WardFk_NegativeAndPositive()
    {
        var (db, _, _, _, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 1 & 2. Mst_GovTaxID + Solution
            var exEmptyTax = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveGovTaxIdAsync(new GovTaxIdInput { GovTaxId = "", GovTaxName = "A" }, true, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_GovTaxID_Create_InvalidGovTaxID", exEmptyTax.ErrCode);

            var exDupTax = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveGovTaxIdAsync(new GovTaxIdInput { GovTaxId = "1010500", GovTaxName = "Dup" }, true, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_GovTaxID_CheckDB_GovTaxIDExist", exDupTax.ErrCode);

            var createdTax = await w8.SaveGovTaxIdAsync(new GovTaxIdInput
            {
                GovTaxId = "1010999", GovTaxName = "Chi cục Thuế Test", ProvinceCode = "HN", DistrictCode = "CG",
                Address = "Số 1 Duy Tân", ContactEmail = "test@gdt.gov.vn", FlagActive = false
            }, true, false, "kien");
            Assert.Equal("1010999", createdTax.GovTaxId);

            // Partial PUT anti-wipe: chỉ đổi GovTaxName, giữ nguyên Address/ProvinceCode/DistrictCode/ContactEmail
            var updatedTax = await w8.SaveGovTaxIdAsync(new GovTaxIdInput
            {
                GovTaxId = "1010999", GovTaxName = "Chi cục Thuế Test Đã Sửa"
            }, false, true, "kien");
            Assert.Equal("Số 1 Duy Tân", updatedTax.Address);
            Assert.Equal("CG", updatedTax.DistrictCode);
            Assert.Equal("test@gdt.gov.vn", updatedTax.ContactEmail);
            Assert.False(updatedTax.FlagActive); // Solution (onlyActive=true) phải ẩn bản ghi này

            var allCg = await w8.ListGovTaxIdsAsync("CG", "HN", null, onlyActive: false);
            var solCg = await w8.ListGovTaxIdsAsync("CG", "HN", null, onlyActive: true);
            Assert.Contains(allCg, x => x.GovTaxId == "1010999");
            Assert.DoesNotContain(solCg, x => x.GovTaxId == "1010999");

            // 3. LoadMst_NNT
            var nnts = await w8.ListNntsForDropdownAsync("NET-MINIWMS-01", "0100100", onlyActive: true);
            Assert.Single(nnts);
            Assert.Equal("ORG-HTV-01", nnts[0].OrgIdRef);

            // 4. LoadMst_PhuTung_SerPack (lọc bỏ FG và SP ngừng bán)
            db.Products.Add(new Product
            {
                Code = "FG-HIDDEN-01", ProductCodeUser = "FG-HIDDEN-01", Name = "Thành phẩm ẩn",
                ProductType = "PRODUCT", FlagFg = true, FlagSell = true, FlagActive = true
            });
            await db.SaveChangesAsync();
            var ptPage = await w8.SearchPhuTungSerPackPagedAsync("PT-LOC", 1, 5);
            Assert.True(ptPage.TotalCount >= 3);
            Assert.DoesNotContain(ptPage.Items, x => x.ProductCode == "FG-HIDDEN-01");
            Assert.Contains(ptPage.Items, x => x.ProductCode == "PT-LOC-DAU" && x.QtyTotalOk > 0);

            // 5 & 6. Mst_Province & Mst_Ward (kiểm FK Province & District!)
            var exBadProv = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveWardAsync(new WardInput { WardCode = "W-BAD1", ProvinceCode = "NO_PROV", DistrictCode = "CG", WardName = "X" }, true, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", exBadProv.ErrCode);

            // District Q1 thuộc HCM, không thuộc HN -> phải chặn!
            var exMismatchDist = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveWardAsync(new WardInput { WardCode = "W-BAD2", ProvinceCode = "HN", DistrictCode = "Q1", WardName = "X" }, true, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_District_CheckDB_DistrictNotFound", exMismatchDist.ErrCode);

            var savedWard = await w8.SaveWardAsync(new WardInput
            {
                WardCode = "P-MD2", NetworkId = "NET-W8", ProvinceCode = "HN", DistrictCode = "CG", WardName = "Phường Mỹ Đình 2"
            }, true, false, "kien");
            Assert.Equal("HN", savedWard.ProvinceCode);

            var updWard = await w8.SaveWardAsync(new WardInput
            {
                WardCode = "P-MD2", WardName = "Phường Mỹ Đình 2 Mới"
            }, false, true, "kien");
            Assert.Equal("NET-W8", updWard.NetworkId); // partial PUT không wipe NetworkId
            Assert.Equal("CG", updWard.DistrictCode);
        }
    }

    [Fact]
    public async Task Wave8_Screen7_CusReturnLoadProduct_NegativeAndPositive()
    {
        var (db, wms, inv, w2, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wh = await db.Warehouses.FirstAsync();
            var cr = await w2.SaveCusReturnAsync(new InvCusReturn
            {
                WarehouseId = wh.Id, CustomerCode = "KH-LE-001", CustomerName = "Khách Test"
            }, [], "kien");

            var exNoProd = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveCusReturnLoadedProductsAsync(cr.Id, [new CusReturnLoadProductInput { ProductCode = "NO-SUCH-PRD", Qty = 1m }], "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound", exNoProd.ErrCode);

            var exQtyZero = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveCusReturnLoadedProductsAsync(cr.Id, [new CusReturnLoadProductInput { ProductCode = "PT-LOC-DAU", Qty = 0m }], "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues", exQtyZero.ErrCode);

            db.Products.Add(new Product
            {
                Code = "CB-BAODUONG-01", ProductCodeUser = "CB-BAODUONG-01", Name = "Combo bảo dưỡng 1 vạn",
                ProductType = "COMBO", Uom = "gói", FlagActive = true, FlagSell = true
            });
            await db.SaveChangesAsync();

            var rows = await w8.SaveCusReturnLoadedProductsAsync(cr.Id,
            [
                new CusReturnLoadProductInput { ProductCode = "PT-LOC-DAU", Qty = 2m, UpCusReturn = 150_000m, UpCusReturnDesc = 10_000m, VatRate = 10m, InvCodeInActual = "KHO-HN-A1" },
                new CusReturnLoadProductInput { ProductCode = "CB-BAODUONG-01", Qty = 1m, UpCusReturn = 500_000m, UpCusReturnDesc = 0m, VatRate = 10m }
            ], "kien");
            Assert.Equal(2, rows.Count);
            Assert.True(rows.Single(r => r.ProductCodeRoot == "CB-BAODUONG-01").FlagCombo);
            Assert.Equal(308_000m, rows.Single(r => r.ProductCodeRoot == "PT-LOC-DAU").ValCusReturnAfterDesc);
        }
    }

    [Fact]
    public async Task Wave8_Screen8_LoadQRCode_NoCrossRowLeakage_NegativeAndPositive()
    {
        var (db, wms, inv, _, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wh = await db.Warehouses.FirstAsync();
            var prod = await db.Products.FirstAsync(p => p.Code == "PT-LOC-DAU");
            var doc = await inv.SaveInvInAsync(new StockDoc
            {
                ToWarehouseId = wh.Id, Code = "PN-QR-W8-01", InvType = "NHAP_MUA", CustomerCode = "NCC-HTC"
            }, [new StockDocLine { ProductId = prod.Id, Quantity = 10, UnitPrice = prod.CostPrice }], "kien");

            // Negative: QR trùng trong batch
            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.BatchLoadQrCodesAsync(doc.Id, prod.Id, "QRCode=QR-DUP\nQRCode=QR-DUP", null, "kien"));
            Assert.Equal("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", exDup.ErrCode);

            // Negative: Hàng hóa không tồn tại
            var exBadPrd = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.BatchLoadQrCodesAsync(doc.Id, null, "ProductCodeUser=NO-PRD;QRCode=QR-999", null, "kien"));
            Assert.Equal("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCodeX_InventoryInQRNotFound", exBadPrd.ErrCode);

            // Positive: dòng 1 có LOT/SHIFT/KCS, dòng 2 không có -> tuyệt đối không rò sang dòng 2
            var raw = "ProductCodeUser=PT-LOC-DAU;QRCode=QR-W8-01;BoxNo=B1;LOT=LOT-W8;SHIFT=CA-1;KCS=KCS-A\n" +
                      "ProductCodeUser=PT-LOC-DAU;QRCode=QR-W8-02;BoxNo=B2";
            var added = await w8.BatchLoadQrCodesAsync(doc.Id, prod.Id, raw, null, "kien");
            Assert.Equal(2, added.Count);
            Assert.Equal("LOT-W8", added[0].ProductLotNo);
            Assert.Equal("CA-1", added[0].ShiftInCode);
            Assert.Equal("KCS-A", added[0].UserKcs);
            Assert.Null(added[1].ProductLotNo);
            Assert.Null(added[1].ShiftInCode);
            Assert.Null(added[1].UserKcs);
        }
    }

    [Fact]
    public async Task Wave8_Screens9To11_SysGroup_And_UserMapInventory_AntiWipeAndRecompute()
    {
        var (db, _, _, _, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 9. GetSysObject lọc ObjectType != "FUNC"
            var (_, visObjs, _, _) = await w8.GetSysGroupObjectsAsync("GRP-KHO");
            Assert.NotEmpty(visObjs);
            Assert.DoesNotContain(visObjs, o => o.ObjectType == "FUNC");

            // Negative: nhóm không tồn tại
            var exGrp = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveSysGroupObjectsAsync("GRP-404", ["MENU_INV_IN"], null, false, "kien"));
            Assert.Equal("ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", exGrp.ErrCode);

            // Scoped save khi đang lọc keyword "MENU_INV_OUT": chọn MENU_INV_OUT
            // -> phải giữ nguyên MENU_INV_IN + FUNC_INV_IN_* + BTN_NHAP_KHO_DUYET đã có của GRP-KHO,
            //    đồng thời recompute thêm FUNC_INV_OUT_*!
            var (totalObj, funcsCount) = await w8.SaveSysGroupObjectsAsync(
                "GRP-KHO",
                ["MENU_INV_OUT"],
                ["MENU_INV_OUT"],
                scoped: true,
                "kien");
            Assert.True(funcsCount >= 6);
            var accCodes = await db.SysAccesses.Where(a => a.GroupCode == "GRP-KHO").Select(a => a.ObjectCode).ToListAsync();
            Assert.Contains("MENU_INV_IN", accCodes);
            Assert.Contains("FUNC_INV_IN_SAVE", accCodes);
            Assert.Contains("BTN_NHAP_KHO_DUYET", accCodes);
            Assert.Contains("MENU_INV_OUT", accCodes);
            Assert.Contains("FUNC_INV_OUT_APPR", accCodes);

            // 10. GetSysUser anti-wipe khi scoped=true + keyword
            // Ban đầu GRP-KHO có lan.tran@hyundai.vn. Thêm kien.nguyen@hyundai.vn khi đang lọc chỉ thấy kien
            await w8.SaveSysGroupUsersAsync("GRP-KHO", ["kien.nguyen@hyundai.vn"], ["kien.nguyen@hyundai.vn"], scoped: true, "kien");
            var grpUsers = await db.SysUserInGroups.Where(u => u.GroupCode == "GRP-KHO").Select(u => u.UserCode).ToListAsync();
            Assert.Contains("lan.tran@hyundai.vn", grpUsers);
            Assert.Contains("kien.nguyen@hyundai.vn", grpUsers);

            // 11. Mst_UserMapInventory negative + scoped anti-wipe
            var exBadWh = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveUserMapInventoryAsync("KHO-404", [new UserMapInvSaveRow { UserCode = "kien.nguyen@hyundai.vn" }], null, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_UserMapInventory_SaveX", exBadWh.ErrCode);

            var exBadUser = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveUserMapInventoryAsync("KHO-HN", [new UserMapInvSaveRow { UserCode = "ghost@no.vn" }], null, false, "kien"));
            Assert.Equal("ErridnInventory.Mst_UserMapInventoryX_Mst_UserMapInventoryTblInvalid", exBadUser.ErrCode);

            // KHO-HCM ban đầu có kien.nguyen@hyundai.vn; lọc chỉ thấy lan.tran@hyundai.vn và gán lan -> giữ nguyên kien!
            await w8.SaveUserMapInventoryAsync("KHO-HCM",
                [new UserMapInvSaveRow { UserCode = "lan.tran@hyundai.vn", Remark = "Backup HCM" }],
                ["lan.tran@hyundai.vn"],
                scoped: true,
                "kien");
            var hcmMaps = await db.MstUserMapInventories.Where(m => m.InvCode == "KHO-HCM").Select(m => m.UserCode).ToListAsync();
            Assert.Contains("kien.nguyen@hyundai.vn", hcmMaps);
            Assert.Contains("lan.tran@hyundai.vn", hcmMaps);
        }
    }

    [Fact]
    public void Wave8_All11Views_HaveProvenanceLabel_NoInlineOnclickXss_CheckboxOrderValid()
    {
        var viewsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Views"));
        Assert.True(Directory.Exists(viewsDir));

        var expectedViews = new[]
        {
            "LoadData/LoadMst_GovTaxID.cshtml",
            "AdminBase/LoadMst_GovTaxIDInSolution.cshtml",
            "LoadData/LoadMst_NNT.cshtml",
            "LoadData/LoadMst_PhuTung_SerPack.cshtml",
            "LoadData/LoadMst_Province.cshtml",
            "LoadData/LoadMst_Ward.cshtml",
            "InvCusReturn/LoadProduct.cshtml",
            "InvIn/LoadQRCode.cshtml",
            "SysGroup/GetSysObject.cshtml",
            "SysGroup/GetSysUser.cshtml",
            "MstUserMapInventory/GetUserMapInventory.cshtml"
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
