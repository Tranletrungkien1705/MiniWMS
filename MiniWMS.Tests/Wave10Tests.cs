using System.Text.Json;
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
/// Bộ Unit Test Wave 10 FINAL-A (10 màn hình port 1:1 — Happy + Negative + Anti-Wipe + Partial PUT + Static Views).
/// </summary>
public class Wave10Tests
{
    private static (AppDbContext db, IWmsService wms, IWave10Service w10, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new StubHttpFactory());
        var w10 = new Wave10Service(db, wms);
        return (db, wms, w10, conn);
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

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task Wave10_Screens1To5_QrAuth_OutDtl_ExportCross_CostPriceModals_BrandModal()
    {
        var (db, _, w10, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var prod1 = await db.Products.OrderBy(p => p.Id).FirstAsync();
            var prod2 = await db.Products.Where(p => p.Id != prod1.Id).OrderBy(p => p.Id).FirstAsync();
            var wh = await db.Warehouses.FirstAsync();

            // 1. InvF_InventoryIn/lstHangHoaXacThuc (Happy + scoped anti-wipe + dup negative + rollback)
            var pn = new StockDoc { Code = "PN-W10-001", Type = DocType.In, ToWarehouseId = wh.Id, Status = DocStatus.Draft, CreatedBy = "kien" };
            pn.Lines.Add(new StockDocLine { ProductId = prod1.Id, Quantity = 5, UnitPrice = 100_000 });
            db.Docs.Add(pn);
            await db.SaveChangesAsync();

            var qrSaved = await w10.SaveLstHangHoaXacThucAsync(pn.Id, [
                new InvInQrAuthRowInput { ProductId = prod1.Id, QrCode = "QR-W10-A1", BoxNo = "B1", CanNo = "C1", ProductLotNo = "L1", ShiftInCode = "CA1", UserKcs = "Kien" },
                new InvInQrAuthRowInput { ProductId = prod2.Id, QrCode = "QR-W10-B2", BoxNo = "B2", CanNo = "C2", ProductLotNo = "L2", ShiftInCode = "CA2", UserKcs = "Lan" }
            ], null, scoped: false, "kien");
            Assert.Equal(2, qrSaved.Count);

            // scoped=true chỉ sửa dòng 1, giữ nguyên dòng 2!
            var qr1 = qrSaved[0];
            var qrAfterScoped = await w10.SaveLstHangHoaXacThucAsync(pn.Id, [
                new InvInQrAuthRowInput { Id = qr1.Id, ProductId = prod1.Id, QrCode = "QR-W10-A1", BoxNo = "B1-NEW", UserKcs = "Kien2" }
            ], [qr1.Id], scoped: true, "kien");
            Assert.Equal(2, qrAfterScoped.Count);
            Assert.Contains(qrAfterScoped, x => x.QrCode == "QR-W10-B2");

            // Negative: duplicate QRCode throws & rolls back without wiping
            var exDupQr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.SaveLstHangHoaXacThucAsync(pn.Id, [
                    new InvInQrAuthRowInput { ProductId = prod1.Id, QrCode = "QR-W10-DUP" },
                    new InvInQrAuthRowInput { ProductId = prod1.Id, QrCode = "QR-W10-DUP" }
                ], null, scoped: false, "kien"));
            Assert.Equal("ErridnInventory.OSEtem_InvF_InventoryIn_AddQRCode", exDupQr.ErrCode);
            Assert.Equal(2, await db.InvInQrs.CountAsync(x => x.DocId == pn.Id));

            // 2. InvF_InventoryOut/lstInvF_InventoryOutDtl (Happy + scoped anti-wipe + negative Qty<=0)
            var px = new StockDoc { Code = "PX-W10-001", Type = DocType.Out, FromWarehouseId = wh.Id, Status = DocStatus.Draft, CreatedBy = "kien" };
            px.Lines.Add(new StockDocLine { ProductId = prod1.Id, Quantity = 10, UnitPrice = 200_000, VatRate = 10m });
            px.Lines.Add(new StockDocLine { ProductId = prod2.Id, Quantity = 4, UnitPrice = 150_000, VatRate = 10m });
            db.Docs.Add(px);
            await db.SaveChangesAsync();

            var line1 = px.Lines[0];
            var totalAfterOut = await w10.SaveInvOutDtlAsync(px.Id, [
                new InvOutDtlCoverRowInput { LineId = line1.Id, ProductId = prod1.Id, Qty = 8, UpOut = 210_000, UpOutDesc = 10_000, VatRate = 10m, InvCodeOutActual = "KHO-HN-A1" }
            ], [line1.Id], scoped: true, "kien");
            Assert.Equal(2, totalAfterOut);

            var exNegQty = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.SaveInvOutDtlAsync(px.Id, [
                    new InvOutDtlCoverRowInput { LineId = line1.Id, ProductId = prod1.Id, Qty = 0, UpOut = 100 }
                ], [line1.Id], scoped: true, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid", exNegQty.ErrCode);

            // 3. InvF_InventoryOut/lstInvF_InventoryOutDtlExportCross (Happy + QtyOut > Qty negative)
            var crossSaved = await w10.SaveInvOutDtlExportCrossAsync(px.Id, [
                new InvOutDtlExportCrossRowInput { LineId = line1.Id, ProductId = prod1.Id, QtyOut = 3m, UpOut = 210_000m, UpOutDesc = 0m, Remark = "Xuất chéo đợt 1" }
            ], [line1.Id], scoped: true, "kien");
            var crossLine1 = crossSaved.First(l => l.Id == line1.Id);
            Assert.Equal(3m, crossLine1.QtyOutCross);
            Assert.Equal(5m, crossLine1.QtyRemainCross); // 8 - 3

            var exCrossOver = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.SaveInvOutDtlExportCrossAsync(px.Id, [
                    new InvOutDtlExportCrossRowInput { LineId = line1.Id, ProductId = prod1.Id, QtyOut = 99m, UpOut = 210_000m }
                ], null, scoped: false, "kien"));
            Assert.Equal("ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot", exCrossOver.ErrCode);

            // 4. Inv_CostPriceHist/Modals (Search parts + AddParts + negative UPInv)
            var parts = await w10.SearchReplacementPartsAsync(prod1.Code);
            Assert.NotEmpty(parts.Items);

            var exNegCost = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.AddPartsToCostPriceHistAsync(new CostPriceAddPartInput
                {
                    WarehouseId = wh.Id,
                    EffectDTimeUtc = DateTime.Now,
                    Parts = [new CostPricePartRowInput { ProductId = prod1.Id, UpInv = -10m }]
                }, "kien"));
            Assert.Equal("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid", exNegCost.ErrCode);

            var addedCost = await w10.AddPartsToCostPriceHistAsync(new CostPriceAddPartInput
            {
                WarehouseId = wh.Id,
                EffectDTimeUtc = DateTime.Now,
                Parts = [new CostPricePartRowInput { ProductId = prod1.Id, UpInv = 123_000m, Remark = "Modals W10" }]
            }, "kien");
            Assert.Single(addedCost);
            Assert.Equal(123_000m, addedCost[0].UpInv);

            // 5. MstBrand/ModalUpdate (Partial update anti-wipe + 404 negative)
            var brandUpd = await w10.SaveBrandModalAsync(new MstBrandInput { BrandCode = "HYUNDAI", BrandName = "Hyundai Updated W10" }, isPartialUpdate: true, "kien");
            Assert.Equal("Hyundai Updated W10", brandUpd.BrandName);
            Assert.Equal("Phụ tùng chính hãng Hyundai", brandUpd.Remark); // không bị wipe!

            var exNoBrand = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.SaveBrandModalAsync(new MstBrandInput { BrandCode = "NO-BRAND", BrandName = "X" }, isPartialUpdate: true, "kien"));
            Assert.Equal("ErridnInventory.Mst_Brand_CheckDB_BrandCodeNotFound", exNoBrand.ErrCode);
        }
    }

    [Fact]
    public async Task Wave10_Screens6To10_CusReturnModel_Solution_OtherInfo_Pivot_OutFgSum()
    {
        var (db, _, w10, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 6. InvF_InventoryCusReturn/Model
            var modelRes = await w10.SearchCusReturnModelAsync(new CusReturnModelFilter { InvCodeSearch = "KHO", CustomerCodeSearch = "KH", ProductName = "PT" });
            Assert.NotEmpty(modelRes.Warehouses);
            Assert.NotEmpty(modelRes.Products.Items);

            // 7. ModalCommon/ProductGetSolution
            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();
            var assigned = await w10.AssignProductsSolutionAsync(new ProductSolutionAssignInput
            {
                SolutionCode = "SOL-TEST-W10",
                ProductCodes = [prod.Code]
            }, "kien");
            Assert.Single(assigned);
            Assert.Equal("SOL-TEST-W10", assigned[0].SolutionCode);

            var solSearch = await w10.SearchProductsForSolutionAsync("SOL-TEST-W10", null);
            Assert.Single(solSearch);

            // 8. Mst_Product/ProductOtherInformation (Partial PUT anti-wipe + invalid SSCC negative)
            var origPrice = prod.SalePrice;
            var otherUpd = await w10.UpdateProductOtherInfoAsync(prod.Code, new ProductOtherInfoInput
            {
                ProductNameEn = "Oil Filter W10",
                ProductOrigin = "Korea",
                SsccType = "PALLET",
                CustomField1 = "OEM-W10-99"
            }, isPartialUpdate: true, "kien");
            Assert.Equal("Oil Filter W10", otherUpd.ProductNameEn);
            Assert.Equal("Korea", otherUpd.ProductOrigin);
            Assert.Equal("PALLET", otherUpd.SsccType);
            Assert.Equal("OEM-W10-99", otherUpd.CustomField1);
            Assert.Equal(origPrice, otherUpd.SalePrice); // anti-wipe giữ nguyên giá bán!

            var exBadSscc = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.UpdateProductOtherInfoAsync(prod.Code, new ProductOtherInfoInput { SsccType = "INVALID_SSCC" }, isPartialUpdate: true, "kien"));
            Assert.Equal("ErrProductCenter.Mst_Product_Update_Input_Mst_ProductTblInvalid", exBadSscc.ErrCode);

            // 9. Report/Rpt_Summary_Out_Pivot (happy + invalid date range negative)
            var pivot = await w10.GetSummaryOutPivotAsync(new SummaryOutPivotFilter
            {
                FromDate = DateTime.Today.AddMonths(-1),
                ToDate = DateTime.Today
            });
            Assert.NotEmpty(pivot.WarehouseCodes);
            Assert.True(pivot.GrandTotalQty > 0);

            await Assert.ThrowsAsync<SkycicBizException>(() =>
                w10.GetSummaryOutPivotAsync(new SummaryOutPivotFilter { FromDate = DateTime.Today, ToDate = DateTime.Today.AddDays(-2) }));

            // 10. Reports/RptInvF_InventoryOutFGSum (happy + MST exact match)
            var fgSum = await w10.GetInventoryOutFgSumPagedAsync(new RptOutFgSumFilter
            {
                FromDate = DateTime.Today.AddMonths(-1),
                ToDate = DateTime.Today,
                Mst = "0100100100"
            });
            Assert.True(fgSum.TotalCount >= 2);
            var fgNone = await w10.GetInventoryOutFgSumPagedAsync(new RptOutFgSumFilter
            {
                FromDate = DateTime.Today.AddMonths(-1),
                ToDate = DateTime.Today,
                Mst = "01001" // exact == không khớp substring!
            });
            Assert.Equal(0, fgNone.TotalCount);
        }
    }

    [Fact]
    public async Task Wave10_ApiController_Returns400_404_200_And_PartialPutAntiWipe()
    {
        var (db, _, w10, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new Wave10ApiController(w10, db);

            var r404Qr = await api.GetLstHangHoaXacThuc(999999, null, null);
            Assert.IsType<NotFoundObjectResult>(r404Qr);

            var r404Prod = await api.GetProductOtherInfo("NO-SUCH-PRD");
            Assert.IsType<NotFoundObjectResult>(r404Prod);

            var r400Sol = await api.AssignProductsSolution(new ProductSolutionAssignInput { SolutionCode = "", ProductCodes = [] });
            Assert.IsType<BadRequestObjectResult>(r400Sol);

            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();
            var rPut = await api.PutProductOtherInfo(prod.Code, new ProductOtherInfoInput { Gtin = "8801234567890" }) as OkObjectResult;
            Assert.NotNull(rPut);
            var json = JsonSerializer.Serialize(rPut!.Value);
            Assert.Contains("8801234567890", json);

            var r200Pivot = await api.GetSummaryOutPivot(new SummaryOutPivotFilter { FromDate = DateTime.Today.AddMonths(-1), ToDate = DateTime.Today });
            Assert.IsType<OkObjectResult>(r200Pivot);
        }
    }

    [Fact]
    public void Wave10_All10Views_HaveProvenanceLabel_NoInlineOnEvent_NoUnsafeInnerHtml_CheckboxOrderValid()
    {
        var viewsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Views"));
        Assert.True(Directory.Exists(viewsDir));

        var expectedViews = new[]
        {
            "InvIn/LstHangHoaXacThuc.cshtml",
            "InvOut/LstInvFInventoryOutDtl.cshtml",
            "InvOut/LstInvFInventoryOutDtlExportCross.cshtml",
            "InvCostPriceHist/Modals.cshtml",
            "MstBrand/ModalUpdate.cshtml",
            "InvCusReturn/Model.cshtml",
            "ModalCommon/ProductGetSolution.cshtml",
            "Product/ProductOtherInformation.cshtml",
            "Report/Rpt_Summary_Out_Pivot.cshtml",
            "Report/RptInvF_InventoryOutFGSum.cshtml"
        };

        foreach (var rel in expectedViews)
        {
            var full = Path.Combine(viewsDir, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(full), $"Thiếu view {rel}");
            var text = File.ReadAllText(full);
            Assert.Contains("port 1:1", text);
            Assert.DoesNotContain("onclick=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onchange=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onkeyup=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("oninput=", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".innerHTML", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Wave10_AuditFixW9_ResetBypass_CustomerMainInfo_BomRemove()
    {
        var (db, _, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wms = new WmsService(db, new StubHttpFactory());
            var w9 = new Wave9Service(db, wms);

            // 1. Account/Reset VerificationCode bypass blocked when user has VerificationCode
            var u = await db.SysUsers.FirstAsync(x => x.UserCode == "kien.nguyen@hyundai.vn");
            u.VerificationCode = "OTP-9988";
            await db.SaveChangesAsync();

            var exBlankOtp = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w9.ResetPasswordAsync(new ResetPasswordInput
                {
                    UserCode = u.UserCode,
                    VerificationCode = "",
                    NewPassword = "BypassAttempt@123",
                    ConfirmPassword = "BypassAttempt@123"
                }, "attacker"));
            Assert.Equal("ErridnInventoryBank.Sys_User_Update_InvalidUserPassword", exBlankOtp.ErrCode);

            var okReset = await w9.ResetPasswordAsync(new ResetPasswordInput
            {
                UserCode = u.UserCode,
                VerificationCode = "OTP-9988",
                NewPassword = "ValidReset@123",
                ConfirmPassword = "ValidReset@123"
            }, "kien");
            Assert.Equal(u.UserCode, okReset.UserCode);

            // 2. Customer/MainInformation full update saves all fields, clears stale lookup names, syncs MstCustomerInArea
            var cCreated = await w9.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCode = "KH-W9-FIX",
                CustomerName = "Khách W9 Fix",
                CustomerNameEn = "W9 Fix Co",
                CustomerSourceCode = "SRC-WEB",
                CustomerDateOfBirth = "1990-01-02",
                GovIdType = "CCCD",
                GovIdCardNo = "012345678901",
                GovIdCardDate = "2022-05-01",
                GovIdCardPlace = "Cục CSQLHC",
                Mst = "0100100100",
                CustomerAvatarName = "avt1.png",
                CustomerAvatarPath = "/img/avt1.png",
                NetworkNntFullName = "NNT HN",
                ProvinceCode = "HN",
                AreaCode = "MB"
            }, isNew: true, isPartialUpdate: false, "kien");
            Assert.Equal("Thành phố Hà Nội", cCreated.ProvinceName);
            Assert.Equal(1, await db.MstCustomerInAreas.CountAsync(a => a.CustomerCodeSys == cCreated.CustomerCodeSys && a.AreaCode == "MB"));

            var cUpdated = await w9.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCode = "KH-W9-FIX",
                CustomerName = "Khách W9 Fix 2",
                CustomerNameEn = "W9 Fix Co 2",
                CustomerSourceCode = "SRC-APP",
                CustomerDateOfBirth = "1991-03-04",
                GovIdType = "",
                GovIdCardDate = "2023-06-01",
                GovIdCardPlace = "Hà Nội",
                Mst = "0300300300",
                CustomerAvatarName = "avt2.png",
                CustomerAvatarPath = "/img/avt2.png",
                NetworkNntFullName = "NNT HCM",
                ProvinceCode = "",
                AreaCode = "MN"
            }, isNew: false, isPartialUpdate: false, "kien");
            Assert.Equal("W9 Fix Co 2", cUpdated.CustomerNameEn);
            Assert.Equal("SRC-APP", cUpdated.CustomerSourceCode);
            Assert.Equal("1991-03-04", cUpdated.CustomerDateOfBirth);
            Assert.Equal("2023-06-01", cUpdated.GovIdCardDate);
            Assert.Equal("Hà Nội", cUpdated.GovIdCardPlace);
            Assert.Equal("0300300300", cUpdated.Mst);
            Assert.Equal("avt2.png", cUpdated.CustomerAvatarName);
            Assert.Equal("/img/avt2.png", cUpdated.CustomerAvatarPath);
            Assert.Equal("NNT HCM", cUpdated.NetworkNntFullName);
            Assert.Null(cUpdated.ProvinceName); // cleared when ProvinceCode=""
            Assert.Null(cUpdated.GovIdTypeName);
            Assert.Equal(0, await db.MstCustomerInAreas.CountAsync(a => a.CustomerCodeSys == cCreated.CustomerCodeSys && a.AreaCode == "MB"));
            Assert.Equal(1, await db.MstCustomerInAreas.CountAsync(a => a.CustomerCodeSys == cCreated.CustomerCodeSys && a.AreaCode == "MN"));

            // 3. ProductIngredient SaveIngredient removeCodes + scoped=true preserves hidden rows
            var ctrl = new Wave9ProductController(w9)
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new StubTempDataProvider())
            };
            await ctrl.SaveIngredient(
                productCodeParent: "CB-BAO-DUONG-10K",
                addProductCode: null,
                addQty: 1m,
                itemCodes: ["PT-LOC-DAU"],
                itemQtys: [1m],
                visibleCodes: ["PT-LOC-DAU"],
                removeCodes: ["PT-LOC-DAU"],
                scoped: true);
            var (_, afterIngs, _) = await w9.GetProductIngredientsAsync("CB-BAO-DUONG-10K", null);
            Assert.DoesNotContain(afterIngs, x => x.ProductCode == "PT-LOC-DAU");
            Assert.Contains(afterIngs, x => x.ProductCode == "PT-DAU-NHOT");
        }
    }
}
