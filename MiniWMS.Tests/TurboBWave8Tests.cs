using System.Text.RegularExpressions;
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
/// Bộ Unit Test (âm + dương + 400/404/409 + anti-wipe + scoped) cho Turbo-B Wave 8 FINAL-B (9 màn hình S→T)
/// và kiểm thử hồi quy dứt điểm 7 mục Audit Fix Queue Wave 7.
/// </summary>
public class TurboBWave8Tests
{
    private static (AppDbContext db, ITenantContext tenant, ITurboBWave7Service w7, ITurboBWave8Service w8, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        db.Database.EnsureCreated();
        var w7 = new TurboBWave7Service(db, tenant);
        var w8 = new TurboBWave8Service(db, tenant);
        return (db, tenant, w7, w8, conn);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // HỒI QUY 7 MỤC AUDIT FIX QUEUE WAVE 7
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task W7AuditFix_QrTypeTem_NotificationNoSeedFallback_FlagInOut_InvBUPattern_And_AddLines()
    {
        var (db, tenant, w7, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api7 = new ApiV1TurboBWave7Controller(w7);

            // 1. TabXacThuc: chặn QRType="PRODUCT", cho phép "TEM"
            var badProd = await api7.AddInvOutQr(new InvOutQrCreateReq
            {
                IF_InvOutNo = "PX260820-W7",
                QRCode = "QR-REJECT-PRODUCT",
                ProductCode = "PT-LOC-DAU",
                QRType = "PRODUCT"
            });
            Assert.IsType<BadRequestObjectResult>(badProd);

            var okTem = await w7.AddInvOutQrAsync(new InvOutQrCreateReq
            {
                IF_InvOutNo = "PX260820-W7",
                QRCode = "QR-ACCEPT-TEM-01",
                ProductCode = "PT-LOC-DAU",
                QRType = "TEM"
            }, "test");
            Assert.Equal("TEM", okTem.QRType);

            // 2. Notification/Setting: user lạ không fallback về "seed", user rỗng ném Sys_User_CheckDB_UserCodeNotFound
            var unknownSetting = await w7.GetNotificationSettingAsync("unknown-user-w8");
            Assert.Equal("unknown-user-w8", unknownSetting.Setting.UserCode);
            Assert.Empty(unknownSetting.SystemItems);
            Assert.Empty(unknownSetting.SolutionItems);

            var emptyUserRes = await api7.SaveNotificationSetting(new SaveNotificationSettingReq { UserCode = "" });
            Assert.IsType<NotFoundObjectResult>(emptyUserRes);

            // 3. SearchInventoryIn: chặn kho có FlagInOut = false
            db.MstInventories.Add(new MstInventory
            {
                OrgId = tenant.OrgId,
                InvCode = "KHO-NO-INOUT",
                InvName = "Kho chỉ xem",
                FlagActive = true,
                FlagInOut = false
            });
            await db.SaveChangesAsync();

            var pendingRet = await db.InvCusReturns.FirstAsync(d => d.Status == InvFormStatus.Pending);
            var exFlagInOut = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.ApplyInventoryToCusReturnAsync(pendingRet.Code, "KHO-NO-INOUT", "test"));
            Assert.Equal(Wave7ErrorCodes.Mst_Inventory_CheckDB_InventoryStatusNotMatched, exFlagInOut.ErrCode);

            // 4. InvBUPattern không khớp bất kỳ kho nào -> trả danh sách rỗng (không drop filter)
            var emptyAlloc = await w7.GetTonKhoPhanBoAsync("PX260820-W7", "PT-LOC-DAU", null, "NO-SUCH-BU-PATTERN", null);
            Assert.Empty(emptyAlloc.Rows);
            var emptyAudit = await w7.SearchAuditProductsAsync("PT-LOC", null, "NO-SUCH-BU-PATTERN", 1, 10);
            Assert.Equal(0, emptyAudit.TotalCount);

            // 5. SaveCusReturnInvActualAsync chặn trùng InvCodeInActual
            var exDupLoc = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.SaveCusReturnInvActualAsync(new SaveCusReturnInvActualReq
                {
                    IF_InvCusReturnNo = pendingRet.Code,
                    ProductCode = "PT-BUGI",
                    Locations =
                    [
                        new CusReturnInvActualInput { InvCodeInActual = "KHO-HN-A1", Qty = 1m },
                        new CusReturnInvActualInput { InvCodeInActual = "KHO-HN-A1", Qty = 2m }
                    ]
                }, "test"));
            Assert.Equal(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, exDupLoc.ErrCode);

            // 6. AddLines dương cho Screens 6/7/8 + cập nhật tổng header
            var addedOrder = await w7.AddOrderProductsToCusReturnAsync(pendingRet.Code, ["PT-LOC-GIO"], "test");
            Assert.True(addedOrder >= 0);
            var retAfter = await db.InvCusReturns.AsNoTracking().FirstAsync(x => x.Id == pendingRet.Id);
            Assert.True(retAfter.TotalValCusReturnAfterDesc > 0);

            var pendingSup = await db.InvReturnSups.FirstAsync(d => d.Status == InvFormStatus.Pending);
            var addedSup = await w7.AddInvInProductsToReturnSupAsync(pendingSup.Code, ["PT-LOC-GIO"], "test");
            Assert.True(addedSup >= 0);
            var supAfter = await db.InvReturnSups.AsNoTracking().FirstAsync(x => x.Id == pendingSup.Id);
            Assert.True(supAfter.TotalValReturnSup > 0);

            var pendingAud = await db.InvAudits.FirstAsync(a => a.Status == InvFormStatus.Pending);
            var addedAud = await w7.AddProductsToAuditAsync(pendingAud.Code, ["PT-LOC-GIO"], "test");
            Assert.True(addedAud >= 0);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // WAVE 8 FINAL-B: 9 MÀN HÌNH S→T (HAPPY + NEGATIVE + ANTI-WIPE)
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Screen1_CostPriceHistTemplates_HappyNegativeAndPartialPut()
    {
        var (db, _, _, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave8Controller(w8);

            var saved = await w8.SaveCostPriceHistAsync(new CostPriceHistSaveReq
            {
                ProductCode = "PT-LOC-DAU",
                InvCode = "KHO-HN-A1",
                UPInv = 135000m,
                FormNo = "PN-W8-01",
                Remark = "Giá vốn W8"
            }, "test");
            Assert.Equal(135000m, saved.UPInv);

            // Partial PUT anti-wipe
            var patched = await w8.UpdateCostPriceHistPartialAsync(saved.Id, new CostPriceHistPartialReq { UPInv = 142000m }, "test");
            Assert.Equal(142000m, patched.UPInv);
            Assert.Equal("PN-W8-01", patched.FormNo);
            Assert.Equal("Giá vốn W8", patched.Remark);

            // Like escape "\"
            var paged = await w8.GetCostPriceHistTemplatesAsync(null, null, "PN-W8", 1, 10);
            Assert.Contains(paged.Paged.Items, x => x.Id == saved.Id);

            // Negative 400 & 404
            Assert.IsType<BadRequestObjectResult>(await api.SaveCostPriceHist(new CostPriceHistSaveReq { ProductCode = "PT-LOC-DAU", UPInv = -5m }));
            Assert.IsType<NotFoundObjectResult>(await api.SaveCostPriceHist(new CostPriceHistSaveReq { ProductCode = "NO-PRD", UPInv = 100m }));
        }
    }

    [Fact]
    public async Task Screen2And3_ExportCrossTemplateAndScripts_AttachFileAndScopedSave()
    {
        var (db, tenant, _, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave8Controller(w8);

            // Tạo phiếu xuất nháp ExportCross với 2 dòng hàng
            var wh = await db.Warehouses.FirstAsync();
            var p1 = await db.Products.FirstAsync(p => p.Code == "PT-LOC-DAU");
            var p2 = await db.Products.FirstAsync(p => p.Code == "PT-BUGI");
            var doc = new StockDoc
            {
                OrgId = tenant.OrgId,
                Code = "PXC260820-W8",
                Type = DocType.Out,
                RefType = "EXPORTCROSS",
                FromWarehouseId = wh.Id,
                Status = DocStatus.Draft,
                CreatedBy = "test"
            };
            doc.Lines.Add(new StockDocLine { OrgId = tenant.OrgId, ProductId = p1.Id, Quantity = 4, QtyInv = 10, UnitPrice = 150000m, ActualLocation = "KHO-HN-A1" });
            doc.Lines.Add(new StockDocLine { OrgId = tenant.OrgId, ProductId = p2.Id, Quantity = 3, QtyInv = 5, UnitPrice = 90000m, ActualLocation = "KHO-HN-A1" });
            db.Docs.Add(doc);
            await db.SaveChangesAsync();

            // Màn 2: AttachFile add + partial PUT anti-wipe + delete
            var file = await w8.AddAttachFileAsync(new AttachFileCreateReq
            {
                IF_InvOutNo = doc.Code,
                AttachFileName = "bb-w8.pdf",
                AttachFilePath = "/uploads/bb-w8.pdf",
                AttachFileDesc = "Mô tả gốc",
                FileSize = 2048
            }, "test");
            var patchedFile = await w8.UpdateAttachFilePartialAsync(file.Id, new AttachFilePartialReq { FileSize = 4096 }, "test");
            Assert.Equal(4096, patchedFile.FileSize);
            Assert.Equal("Mô tả gốc", patchedFile.AttachFileDesc);

            // Màn 3: SaveExportCrossBatch với scoped=true chỉ sửa PT-LOC-DAU -> PT-BUGI không bị xóa!
            var savedBatch = await w8.SaveExportCrossBatchAsync(new ExportCrossBatchSaveReq
            {
                IF_InvOutNo = doc.Code,
                Scoped = true,
                VisibleProductCodes = ["PT-LOC-DAU"],
                Lines =
                [
                    new ExportCrossBatchLineInput { ProductCode = "PT-LOC-DAU", ActualLocation = "KHO-HN-A1", QtyOut = 6, UPOut = 150000m, UPOutDesc = 10000m }
                ]
            }, "test");
            Assert.Equal(2, savedBatch.Lines.Count);
            Assert.Contains(savedBatch.Lines, l => l.ProductCode == "PT-BUGI");
            Assert.Equal(4, savedBatch.Lines.First(l => l.ProductCode == "PT-LOC-DAU").QtyRemain);

            // Negative 409 trên phiếu đã duyệt & 400 khi QtyOut <= 0
            Assert.IsType<ConflictObjectResult>(await api.AddAttachFile(new AttachFileCreateReq { IF_InvOutNo = "PX260810-001", AttachFileName = "a.pdf", AttachFilePath = "/a.pdf" }));
            Assert.IsType<BadRequestObjectResult>(await api.SaveExportCrossBatch(new ExportCrossBatchSaveReq
            {
                IF_InvOutNo = doc.Code,
                Lines = [new ExportCrossBatchLineInput { ProductCode = "PT-LOC-DAU", QtyOut = 0, UPOut = 100m }]
            }));
        }
    }

    [Fact]
    public async Task Screen4To9_ReturnSupScripts_AuditTemplate_OptionProducts_InvInLocationsAndScripts()
    {
        var (db, _, _, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave8Controller(w8);

            // Màn 4: InvFInventoryReturnSup/Template_Scripts
            var supDoc = await db.InvReturnSups.FirstAsync(d => d.Status == InvFormStatus.Pending);
            var supSaved = await w8.SaveReturnSupTemplateScriptsAsync(new ReturnSupBatchSaveReq
            {
                IF_InvReturnSupNo = supDoc.Code,
                Scoped = true,
                VisibleProductCodes = ["PT-LOC-DAU"],
                TotalValReturnSupDesc = 5000m,
                Lines = [new ReturnSupLineInput { ProductCode = "PT-LOC-DAU", ActualLocation = "KHO-HN-A1", Qty = 2m, UpReturnSup = 120000m }]
            }, "test");
            Assert.True(supSaved.TotalValReturnSup >= 240000m);

            // Màn 5: InvFInvAudit/Template
            var audDoc = await db.InvAudits.FirstAsync(a => a.Status == InvFormStatus.Pending);
            var tmpl = await w8.SaveAuditTemplateAsync(new AuditTemplateSaveReq
            {
                TemplateCode = "TMPL-W8-TEST",
                TemplateName = "Mẫu W8",
                InvCodeAudit = "KHO-HN-A1",
                DefaultInventoryAction = "MOVE",
                IncludeLot = true,
                IncludeSerial = false
            }, "test");
            var patchedTmpl = await w8.UpdateAuditTemplatePartialAsync(tmpl.Id, new AuditTemplatePartialReq { Remark = "Ghi chú partial" }, "test");
            Assert.Equal("Mẫu W8", patchedTmpl.TemplateName);
            var applied = await w8.ApplyAuditTemplateToAuditAsync("TMPL-W8-TEST", audDoc.Code, "test");
            Assert.True(applied >= 0);

            // Màn 6: showOptionProductInOrder
            var ordOpt = await w8.GetOptionProductInOrderAsync(null, null, null, null, 1, 10);
            Assert.NotEmpty(ordOpt.Paged.Items);
            Assert.IsType<NotFoundObjectResult>(await api.ApplyOptionProductInOrder("KH-NONE", null, ["PT-LOC-DAU"]));

            // Màn 7: showOptionProductInInvIn
            var inOpt = await w8.GetOptionProductInInvInAsync(null, null, null, null, 1, 10);
            Assert.NotEmpty(inOpt.Paged.Items);
            Assert.IsType<NotFoundObjectResult>(await api.ApplyOptionProductInInvIn("RT-NONE", null, ["PT-LOC-DAU"]));

            // Màn 8: InvF_InventoryIn/showInvCodeInActual_Old (scoped=true & chống trùng vị trí)
            var draftIn = await db.Docs.FirstOrDefaultAsync(d => d.Type == DocType.In && d.Status == DocStatus.Draft);
            if (draftIn == null)
            {
                var wh = await db.Warehouses.FirstAsync();
                draftIn = new StockDoc { OrgId = TenantContext.DefaultOrgId, Code = "PN260820-W8", Type = DocType.In, ToWarehouseId = wh.Id, Status = DocStatus.Draft, CreatedBy = "test" };
                db.Docs.Add(draftIn);
                await db.SaveChangesAsync();
            }
            var locSaved = await w8.SaveInvInLocationsOldAsync(new InvInActualOldSaveReq
            {
                IF_InvInNo = draftIn.Code,
                ProductCode = "PT-LOC-DAU",
                Locations = [new InvInActualOldLocInput { InvCodeInActual = "KHO-HN-A1", Qty = 5 }]
            }, "test");
            Assert.Single(locSaved.Rows);
            Assert.IsType<BadRequestObjectResult>(await api.SaveInvInActualOld(new InvInActualOldSaveReq
            {
                IF_InvInNo = draftIn.Code,
                ProductCode = "PT-LOC-DAU",
                Locations =
                [
                    new InvInActualOldLocInput { InvCodeInActual = "KHO-HN-A1", Qty = 1 },
                    new InvInActualOldLocInput { InvCodeInActual = "KHO-HN-A1", Qty = 2 }
                ]
            }));

            // Màn 9: InvF_InventoryIn/Scripts
            var scriptsDto = await w8.GetInvInScriptsAsync(draftIn.Code, "edit");
            Assert.Equal("PENDING", scriptsDto.IF_InvInStatus);
            var approvedDto = await w8.ChangeInvInStatusAsync(new InvInStatusChangeReq
            {
                IF_InvInNo = draftIn.Code,
                TargetStatus = "APPROVE",
                FlagQr = true,
                FlagSynced = true
            }, "test");
            Assert.Equal("APPROVE", approvedDto.IF_InvInStatus);
            Assert.True(approvedDto.FlagQr);
            Assert.IsType<ConflictObjectResult>(await api.ChangeInvInStatus(new InvInStatusChangeReq { IF_InvInNo = draftIn.Code, TargetStatus = "APPROVE" }));
        }
    }

    [Fact]
    public void Wave8Views_PassHygieneAndProvenance()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var views = new[]
        {
            "Views/Inv_CostPriceHist/Templates.cshtml",
            "Views/InvF_InventoryOut/TemplateExportCross.cshtml",
            "Views/InvF_InventoryOut/Template_ScriptsExportCross.cshtml",
            "Views/InvFInventoryReturnSup/Template_Scripts.cshtml",
            "Views/InvFInvAudit/Template.cshtml",
            "Views/InvF_InventoryCusReturn/showOptionProductInOrder.cshtml",
            "Views/InvFInventoryReturnSup/showOptionProductInInvIn.cshtml",
            "Views/InvF_InventoryIn/showInvCodeInActual_Old.cshtml",
            "Views/InvF_InventoryIn/Scripts.cshtml"
        };

        foreach (var rel in views)
        {
            var full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(full), $"Thiếu view {rel}");
            var text = File.ReadAllText(full);
            Assert.Contains("port 1:1 ", text);
            Assert.DoesNotMatch(@"\son[a-z]+\s*=", text);
            Assert.DoesNotContain("innerHTML", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task W8AuditFix_All5MandatoryScreens_GuardsAndMatrix()
    {
        var (db, tenant, w7, w8, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave8Controller(w8);
            var wh = await db.Warehouses.FirstAsync();
            var p1 = await db.Products.FirstAsync(p => p.Code == "PT-LOC-DAU");

            // Inactive product + inactive inventory for FlagActive tests
            var inactiveProd = new Product
            {
                OrgId = tenant.OrgId,
                Code = "PT-INACTIVE-W8",
                ProductCodeUser = "PT-INACTIVE-W8",
                Name = "Hàng ngừng KD",
                Uom = "Cái",
                FlagActive = false
            };
            var inactiveInv = new MstInventory
            {
                OrgId = tenant.OrgId,
                InvCode = "KHO-INACTIVE-W8",
                InvName = "Kho ngừng KD",
                FlagActive = false
            };
            db.Products.Add(inactiveProd);
            db.MstInventories.Add(inactiveInv);
            await db.SaveChangesAsync();

            // ─── 1. TemplateExportCross: chặn sửa/xóa AttachFile khi phiếu non-Draft ───
            var draftOut = new StockDoc
            {
                OrgId = tenant.OrgId,
                Code = "PXC-W8-LOCK",
                Type = DocType.Out,
                FromWarehouseId = wh.Id,
                Status = DocStatus.Draft,
                CustomerCode = "KH-XDV-HN",
                CreatedBy = "test"
            };
            draftOut.Lines.Add(new StockDocLine
            {
                OrgId = tenant.OrgId,
                ProductId = p1.Id,
                Quantity = 3,
                QtyInv = 5,
                UnitPrice = 100000m,
                ActualLocation = "KHO-HN-A1"
            });
            db.Docs.Add(draftOut);
            await db.SaveChangesAsync();

            var att = await w8.AddAttachFileAsync(new AttachFileCreateReq
            {
                IF_InvOutNo = draftOut.Code,
                AttachFileName = "lock-test.pdf",
                AttachFilePath = "/uploads/lock-test.pdf"
            }, "test");

            // Chuyển phiếu sang Posted -> chặn cả Update và Delete
            draftOut.Status = DocStatus.Posted;
            await db.SaveChangesAsync();

            var exUpdAtt = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.UpdateAttachFilePartialAsync(att.Id, new AttachFilePartialReq { AttachFileName = "hacked.pdf" }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, exUpdAtt.ErrCode);
            Assert.IsType<ConflictObjectResult>(await api.UpdateAttachFilePartial(att.Id, new AttachFilePartialReq { AttachFileName = "hacked.pdf" }));

            var exDelAtt = await Assert.ThrowsAsync<SkycicBizException>(() => w8.DeleteAttachFileAsync(att.Id));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvalidStatus, exDelAtt.ErrCode);
            Assert.IsType<ConflictObjectResult>(await api.DeleteAttachFile(att.Id));

            // Trả về Draft để test Mục 2
            draftOut.Status = DocStatus.Draft;
            await db.SaveChangesAsync();

            // ─── 2. Template_ScriptsExportCross: chặn QtyOut > QtyOrder & FlagActive ───
            var exOverQty = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveExportCrossBatchAsync(new ExportCrossBatchSaveReq
                {
                    IF_InvOutNo = draftOut.Code,
                    Lines = [new ExportCrossBatchLineInput { ProductCode = "PT-LOC-DAU", ActualLocation = "KHO-HN-A1", QtyOut = 6, UPOut = 100000m }]
                }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot, exOverQty.ErrCode);
            Assert.IsType<BadRequestObjectResult>(await api.SaveExportCrossBatch(new ExportCrossBatchSaveReq
            {
                IF_InvOutNo = draftOut.Code,
                Lines = [new ExportCrossBatchLineInput { ProductCode = "PT-LOC-DAU", ActualLocation = "KHO-HN-A1", QtyOut = 6, UPOut = 100000m }]
            }));

            var exInactProdOut = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveExportCrossBatchAsync(new ExportCrossBatchSaveReq
                {
                    IF_InvOutNo = draftOut.Code,
                    Lines = [new ExportCrossBatchLineInput { ProductCode = inactiveProd.Code, ActualLocation = "KHO-HN-A1", QtyOut = 1, UPOut = 10000m }]
                }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch, exInactProdOut.ErrCode);

            var exInactInvOut = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.SaveExportCrossBatchAsync(new ExportCrossBatchSaveReq
                {
                    IF_InvOutNo = draftOut.Code,
                    Lines = [new ExportCrossBatchLineInput { ProductCode = "PT-LOC-DAU", ActualLocation = inactiveInv.InvCode, QtyOut = 1, UPOut = 10000m }]
                }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualFlagActiveNotMath, exInactInvOut.ErrCode);

            // ─── 3. showOptionProductInOrder: lọc CustomerCode + Approved & bỏ fallback KHO-HN-A1 ───
            var optOrderByCode = await w8.GetOptionProductInOrderAsync("KH-XDV-HN", null, null, null, 1, 50);
            Assert.NotEmpty(optOrderByCode.Paged.Items);
            Assert.All(optOrderByCode.Paged.Items, it => Assert.Equal("KH-XDV-HN", it.CustomerCodeSys));
            Assert.DoesNotContain(optOrderByCode.Paged.Items, it => it.IF_InvOutNo == draftOut.Code);

            var custSeed = await db.Customers.FirstAsync(c => c.CustomerCode == "KH-XDV-HN");
            var optOrderBySys = await w8.GetOptionProductInOrderAsync(custSeed.CustomerCodeSys, null, null, null, 1, 50);
            Assert.Equal(optOrderByCode.Paged.TotalCount, optOrderBySys.Paged.TotalCount);

            var pendingCusRet = await db.InvCusReturns.Include(d => d.Lines).FirstAsync(d => d.Status == InvFormStatus.Pending);
            var exInactCusRet = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.ApplyOptionProductInOrderAsync(pendingCusRet.Code, null, [inactiveProd.Code], "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch, exInactCusRet.ErrCode);

            var pAir = await db.Products.FirstAsync(p => p.Code == "PT-LOC-GIO");
            await w8.ApplyOptionProductInOrderAsync(pendingCusRet.Code, null, [pAir.Code], "test");
            var addedCusLine = await db.InvCusReturnLines.AsNoTracking().FirstAsync(l => l.CusReturnId == pendingCusRet.Id && l.ProductId == pAir.Id);
            Assert.Null(addedCusLine.ActualLocation);

            // ─── 4. showOptionProductInInvIn: lọc CustomerCode + Approved & bỏ fallback KHO-HN-A1 ───
            var draftInForOpt = new StockDoc
            {
                OrgId = tenant.OrgId,
                Code = "PN-W8-DRAFT-EXCL",
                Type = DocType.In,
                ToWarehouseId = wh.Id,
                Status = DocStatus.Draft,
                CustomerCode = "NCC-HTC",
                CreatedBy = "test"
            };
            draftInForOpt.Lines.Add(new StockDocLine { OrgId = tenant.OrgId, ProductId = p1.Id, Quantity = 2, UnitPrice = 100000m });
            db.Docs.Add(draftInForOpt);
            await db.SaveChangesAsync();

            var optInByCode = await w8.GetOptionProductInInvInAsync("NCC-HTC", null, null, null, 1, 50);
            Assert.NotEmpty(optInByCode.Paged.Items);
            Assert.All(optInByCode.Paged.Items, it => Assert.Equal("NCC-HTC", it.CustomerCodeSys));
            Assert.DoesNotContain(optInByCode.Paged.Items, it => it.IF_InvInNo == draftInForOpt.Code);

            var supSeed = await db.Customers.FirstAsync(c => c.CustomerCode == "NCC-HTC");
            var optInBySys = await w8.GetOptionProductInInvInAsync(supSeed.CustomerCodeSys, null, null, null, 1, 50);
            Assert.Equal(optInByCode.Paged.TotalCount, optInBySys.Paged.TotalCount);

            var pendingRetSup = await db.InvReturnSups.Include(d => d.Lines).FirstAsync(d => d.Status == InvFormStatus.Pending);
            var exInactRetSup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.ApplyOptionProductInInvInAsync(pendingRetSup.Code, null, [inactiveProd.Code], "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeFlagActiveNotMatch, exInactRetSup.ErrCode);

            await w8.ApplyOptionProductInInvInAsync(pendingRetSup.Code, null, [pAir.Code], "test");
            var addedSupLine = await db.InvReturnSupLines.AsNoTracking().FirstAsync(l => l.ReturnSupId == pendingRetSup.Id && l.ProductId == pAir.Id);
            Assert.Null(addedSupLine.ActualLocation);

            // ─── 5. InvF_InventoryIn/Scripts: khóa ma trận trạng thái V10 ───
            var approvedIn = new StockDoc
            {
                OrgId = tenant.OrgId,
                Code = "PN-W8-APPR-LOCK",
                Type = DocType.In,
                ToWarehouseId = wh.Id,
                Status = DocStatus.Draft,
                CreatedBy = "test"
            };
            approvedIn.Lines.Add(new StockDocLine { OrgId = tenant.OrgId, ProductId = p1.Id, Quantity = 1, UnitPrice = 100000m });
            var cancelIn = new StockDoc
            {
                OrgId = tenant.OrgId,
                Code = "PN-W8-CANCEL-LOCK",
                Type = DocType.In,
                ToWarehouseId = wh.Id,
                Status = DocStatus.Draft,
                CreatedBy = "test"
            };
            cancelIn.Lines.Add(new StockDocLine { OrgId = tenant.OrgId, ProductId = p1.Id, Quantity = 1, UnitPrice = 100000m });
            db.Docs.AddRange(approvedIn, cancelIn);
            await db.SaveChangesAsync();

            // Chặn Draft -> PENDING
            var exToPending = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.ChangeInvInStatusAsync(new InvInStatusChangeReq { IF_InvInNo = approvedIn.Code, TargetStatus = "PENDING" }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryIn_SaveX_InvalidStatus, exToPending.ErrCode);

            // Draft -> APPROVE & Draft -> CANCEL hợp lệ
            var resAppr = await w8.ChangeInvInStatusAsync(new InvInStatusChangeReq { IF_InvInNo = approvedIn.Code, TargetStatus = "APPROVE" }, "test");
            Assert.Equal("APPROVE", resAppr.IF_InvInStatus);
            var resCancel = await w8.ChangeInvInStatusAsync(new InvInStatusChangeReq { IF_InvInNo = cancelIn.Code, TargetStatus = "CANCEL" }, "test");
            Assert.Equal("CANCEL", resCancel.IF_InvInStatus);

            // Chặn APPROVE -> CANCEL, APPROVE -> PENDING, CANCEL -> APPROVE, CANCEL -> PENDING
            var exApprToCancel = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.ChangeInvInStatusAsync(new InvInStatusChangeReq { IF_InvInNo = approvedIn.Code, TargetStatus = "CANCEL" }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_StatusNotMatched, exApprToCancel.ErrCode);
            Assert.IsType<ConflictObjectResult>(await api.ChangeInvInStatus(new InvInStatusChangeReq { IF_InvInNo = approvedIn.Code, TargetStatus = "CANCEL" }));
            Assert.IsType<ConflictObjectResult>(await api.ChangeInvInStatus(new InvInStatusChangeReq { IF_InvInNo = approvedIn.Code, TargetStatus = "PENDING" }));

            var exCancelToAppr = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w8.ChangeInvInStatusAsync(new InvInStatusChangeReq { IF_InvInNo = cancelIn.Code, TargetStatus = "APPROVE" }, "test"));
            Assert.Equal(Wave8ErrorCodes.InvF_InventoryIn_CheckDB_StatusNotMatched, exCancelToAppr.ErrCode);
            Assert.IsType<ConflictObjectResult>(await api.ChangeInvInStatus(new InvInStatusChangeReq { IF_InvInNo = cancelIn.Code, TargetStatus = "PENDING" }));

            // Kiểm tra view Scripts.cshtml không còn <option value="PENDING">
            var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var scriptsHtml = File.ReadAllText(Path.Combine(root, "Views", "InvF_InventoryIn", "Scripts.cshtml"));
            Assert.DoesNotContain("value=\"PENDING\"", scriptsHtml);
            var exportCrossHtml = File.ReadAllText(Path.Combine(root, "Views", "InvF_InventoryOut", "TemplateExportCross.cshtml"));
            Assert.Contains("@if (isPending)", exportCrossHtml);

            // Kiểm tra nhẹ W7: BuildBalanceRowsAsync không double-divide khi tồn nằm trên chính sản phẩm, và UpdateCusReturnInvActualLinePartialAsync chặn trùng vị trí
            var dupLine1 = new InvCusReturnLine { OrgId = tenant.OrgId, CusReturnId = pendingCusRet.Id, ProductId = p1.Id, ActualLocation = "KHO-HN-A1", Qty = 1m };
            var dupLine2 = new InvCusReturnLine { OrgId = tenant.OrgId, CusReturnId = pendingCusRet.Id, ProductId = p1.Id, ActualLocation = "KHO-HN-A2", Qty = 1m };
            db.InvCusReturnLines.AddRange(dupLine1, dupLine2);
            await db.SaveChangesAsync();
            var exDupSibling = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.UpdateCusReturnInvActualLinePartialAsync(dupLine2.Id, new CusReturnInvActualPartialReq { InvCodeInActual = "KHO-HN-A1" }, "test"));
            Assert.Equal(Wave7ErrorCodes.InvF_InventoryCusReturn_SaveX_InvalidValues, exDupSibling.ErrCode);
        }
    }
}
