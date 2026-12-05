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
/// Bộ Unit Test (âm + dương + 400/404/409 + anti-wipe) cho Turbo-B Wave 7 (12 màn hình Z→A)
/// và xác nhận vá dứt điểm 5 mục Audit Fix Queue Wave 6.
/// </summary>
public class TurboBWave7Tests
{
    private static (AppDbContext db, ITenantContext tenant, ITurboBWave6Service w6, ITurboBWave7Service w7, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        db.Database.EnsureCreated();
        var w6 = new TurboBWave6Service(db, tenant);
        var w7 = new TurboBWave7Service(db, tenant);
        return (db, tenant, w6, w7, conn);
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    private sealed class StubTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static void AttachHttp(Controller c)
    {
        var http = new DefaultHttpContext();
        c.ControllerContext = new ControllerContext { HttpContext = http };
        c.TempData = new TempDataDictionary(http, new StubTempDataProvider());
    }

    // ═══════════════════════════════════════════════════════════════════════
    // XÁC NHẬN VÁ 5 MỤC AUDIT FIX QUEUE WAVE 6
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task W6AuditFix_ExactMatchAndCreateNewAndProductId()
    {
        var (db, tenant, w6, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            // 1. Home/License: exact == MST (không khớp substring) & phân trang
            var exactDash = await w6.GetLicenseDashboardAsync(null, null, "0100109106", page: 1, pageSize: 1);
            Assert.True(exactDash.TotalCount >= 1);
            Assert.Equal(1, exactDash.TempInvoices.Count);
            var subDash = await w6.GetLicenseDashboardAsync(null, null, "0100109", page: 1, pageSize: 20);
            Assert.Empty(subDash.TempInvoices);

            // 2. Info_InvF_InventoryCusReturn: chế độ tạo mới không fallback allDocs[0]
            var createDto = await w6.GetCusReturnInfoAsync(null, createNew: true);
            Assert.Equal("create", createDto.ViewType);
            Assert.Empty(createDto.Lines);

            // 3. LoadLot: exact == ifInvCusReturnNo (không rò rỉ substring)
            var exactLots = await w6.GetCusReturnLotsAsync("KH260816-001", null);
            Assert.NotEmpty(exactLots);
            var subLots = await w6.GetCusReturnLotsAsync("KH260816", null);
            Assert.Empty(subLots);

            // 4. Mst_Product/LoadData trả ProductId > 0 & ProductController.Update hỗ trợ id + code
            var prdGroups = await w6.LoadProductHierarchyAsync("PT-DAU-NHOT", null);
            var firstPrd = prdGroups.SelectMany(g => g.LstPrdBase).First();
            Assert.True(firstPrd.ProductId > 0);
            var wms = new WmsService(db, new StubHttpClientFactory());
            var w2 = new Wave2Service(db, wms);
            var prodCtrl = new ProductController(wms, w2);
            AttachHttp(prodCtrl);
            var updByCode = Assert.IsType<ViewResult>(await prodCtrl.Update(null, "PT-DAU-NHOT"));
            var updModel = Assert.IsType<Product>(updByCode.Model);
            Assert.Equal("PT-DAU-NHOT", updModel.Code);

            // 5. Sys_User/LoadMst_Customer: exact == MST
            var exactCust = await w6.LoadCustomersByMstAsync("0106667778");
            Assert.Single(exactCust);
            var subCust = await w6.LoadCustomersByMstAsync("010666");
            Assert.Empty(subCust);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // WAVE 7 — 12 MÀN HÌNH CANONICAL (HAPPY + NEGATIVE 400/404/409 + ANTI-WIPE)
    // ═══════════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Screen1_TabXacThuc_HappyNegativeAndPartialPutAntiWipe()
    {
        var (db, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave7Controller(w7);

            // Happy GET
            var dto = await w7.GetTabXacThucAsync("PX260820-W7", null, null);
            Assert.Equal("PENDING", dto.Status);
            Assert.NotEmpty(dto.Items);

            // Happy POST
            var added = await w7.AddInvOutQrAsync(new InvOutQrCreateReq
            {
                IF_InvOutNo = "PX260820-W7",
                QRCode = "QR-W7-UNIT-01",
                ProductCode = "PT-LOC-DAU",
                BoxNo = "BOX-U1",
                CanNo = "CAN-U1",
                QRType = "BOX"
            }, "test");
            Assert.Equal("BOX", added.QRType);

            // Partial PUT anti-wipe: chỉ đổi CanNo -> giữ nguyên BoxNo & QRType
            var patched = await w7.UpdateInvOutQrPartialAsync(added.Id, new InvOutQrPartialReq { CanNo = "CAN-U2" }, "test");
            Assert.Equal("CAN-U2", patched.CanNo);
            Assert.Equal("BOX-U1", patched.BoxNo);
            Assert.Equal("BOX", patched.QRType);

            // Negative 404: phiếu xuất không tồn tại
            var res404 = await api.AddInvOutQr(new InvOutQrCreateReq { IF_InvOutNo = "PX-NONE", QRCode = "QR-1", ProductCode = "PT-LOC-DAU" });
            Assert.IsType<NotFoundObjectResult>(res404);

            // Negative 409: phiếu xuất đã APPROVE (PX260810-001) không được thêm QR
            var res409 = await api.AddInvOutQr(new InvOutQrCreateReq { IF_InvOutNo = "PX260810-001", QRCode = "QR-2", ProductCode = "PT-LOC-DAU" });
            Assert.IsType<ConflictObjectResult>(res409);

            // Negative 400: QRType sai & trùng QR
            var res400Type = await api.AddInvOutQr(new InvOutQrCreateReq { IF_InvOutNo = "PX260820-W7", QRCode = "QR-3", ProductCode = "PT-LOC-DAU", QRType = "INVALID" });
            Assert.IsType<BadRequestObjectResult>(res400Type);

            var res400Dup = await api.AddInvOutQr(new InvOutQrCreateReq { IF_InvOutNo = "PX260820-W7", QRCode = "QR-W7-UNIT-01", ProductCode = "PT-LOC-DAU" });
            Assert.IsType<BadRequestObjectResult>(res400Dup);

            // Delete OK
            await w7.DeleteInvOutQrAsync(added.Id);
        }
    }

    [Fact]
    public async Task Screen2_ShowTonKhoPhanBo_HappyAndNegative()
    {
        var (db, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave7Controller(w7);

            var view = await w7.GetTonKhoPhanBoAsync("PX260820-W7", "PT-LOC-DAU", null, null, 5m);
            Assert.NotEmpty(view.Rows);
            var firstLoc = view.Rows[0];

            // Happy save
            var saved = await w7.SaveTonKhoPhanBoAsync(new SaveTonKhoPhanBoReq
            {
                IF_InvOutNo = "PX260820-W7",
                ProductCode = "PT-LOC-DAU",
                Allocations = [new TonKhoPhanBoAllocInput { InvCode = firstLoc.InvCode, QtyOut = 3m }]
            }, "test");
            Assert.Equal(3m, saved.Rows.First(r => r.InvCode == firstLoc.InvCode).QtyOut);

            // Negative 400: phân bổ vượt tồn khả dụng
            var resOver = await api.SaveTonKhoPhanBo(new SaveTonKhoPhanBoReq
            {
                IF_InvOutNo = "PX260820-W7",
                ProductCode = "PT-LOC-DAU",
                Allocations = [new TonKhoPhanBoAllocInput { InvCode = firstLoc.InvCode, QtyOut = firstLoc.QtyTotalOK + 500m }]
            });
            Assert.IsType<BadRequestObjectResult>(resOver);

            // Negative 404: vị trí không có tồn
            var resNoLoc = await api.SaveTonKhoPhanBo(new SaveTonKhoPhanBoReq
            {
                IF_InvOutNo = "PX260820-W7",
                ProductCode = "PT-LOC-DAU",
                Allocations = [new TonKhoPhanBoAllocInput { InvCode = "NO-SUCH-LOC", QtyOut = 1m }]
            });
            Assert.IsType<NotFoundObjectResult>(resNoLoc);
        }
    }

    [Fact]
    public async Task Screen3And4_CusReturnInvCodeActualAndCombo_ScopedAntiWipe()
    {
        var (db, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave7Controller(w7);

            // Lấy phiếu PENDING hoặc tạo mới từ W6
            var doc = await db.InvCusReturns.Include(d => d.Lines).FirstAsync(d => d.Status == InvFormStatus.Pending);
            var initLineCount = doc.Lines.Count;

            // Lưu vị trí thực tế cho PT-BUGI (scoped=true không làm mất các dòng của SP khác!)
            var saved = await w7.SaveCusReturnInvActualAsync(new SaveCusReturnInvActualReq
            {
                IF_InvCusReturnNo = doc.Code,
                ProductCode = "PT-BUGI",
                IsCombo = false,
                Locations = [new CusReturnInvActualInput { InvCodeInActual = "KHO-HN-A1", Qty = 4m, Remark = "Vị trí A1" }]
            }, "test");
            Assert.Single(saved.Lines);
            Assert.Equal(4m, saved.Lines[0].Qty);

            // Partial PUT anti-wipe
            var lineId = saved.Lines[0].LineId;
            var patched = await w7.UpdateCusReturnInvActualLinePartialAsync(lineId, new CusReturnInvActualPartialReq { Qty = 6m }, "test");
            Assert.Equal(6m, patched.Qty);
            Assert.Equal("KHO-HN-A1", patched.InvCodeInActual);

            // Kiểm tra các dòng SP khác trên cùng phiếu không bị xóa (scoped=true)
            var totalLinesAfter = await db.InvCusReturnLines.CountAsync(l => l.CusReturnId == doc.Id);
            Assert.True(totalLinesAfter >= initLineCount);

            // Combo save
            var comboSaved = await w7.SaveCusReturnInvActualAsync(new SaveCusReturnInvActualReq
            {
                IF_InvCusReturnNo = doc.Code,
                ProductCode = "PT-DAU-NHOT",
                IsCombo = true,
                Locations = [new CusReturnInvActualInput { InvCodeInActual = "KHO-HN-A1", Qty = 2m }]
            }, "test");
            Assert.Single(comboSaved.Lines);

            // Negative 404: vị trí kho không tồn tại
            var res404 = await api.SaveCusReturnInvActual(new SaveCusReturnInvActualReq
            {
                IF_InvCusReturnNo = doc.Code,
                ProductCode = "PT-BUGI",
                Locations = [new CusReturnInvActualInput { InvCodeInActual = "LOC-404", Qty = 1m }]
            });
            Assert.IsType<NotFoundObjectResult>(res404);
        }
    }

    [Fact]
    public async Task Screen5_NotificationSetting_HappyAndPartialPutAntiWipe()
    {
        var (db, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);

            var initial = await w7.GetNotificationSettingAsync("seed");
            Assert.True(initial.Setting.Sound);
            Assert.NotEmpty(initial.SystemItems);
            Assert.NotEmpty(initial.SolutionItems);

            // Partial PUT: chỉ tắt Popup & cập nhật 1 item SYS_LICENSE -> giữ nguyên Sound=true và các item khác
            var patched = await w7.SaveNotificationSettingAsync(new SaveNotificationSettingReq
            {
                UserCode = "seed",
                Popup = false,
                Items = [new NotificationSettingItemInput { SolutionCode = "System", TypeCode = "SYS_LICENSE", Enable = true }]
            }, "test", isPartial: true);

            Assert.False(patched.Setting.Popup);
            Assert.True(patched.Setting.Sound);
            Assert.True(patched.SystemItems.First(i => i.TypeCode == "SYS_LICENSE").Enable);
            Assert.True(patched.SolutionItems.First(i => i.TypeCode == "INV_APPROVE").Enable);
        }
    }

    [Fact]
    public async Task Screen6To11_SearchAndApplyScreens_HappyAndNegative()
    {
        var (db, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave7Controller(w7);

            // Màn 6: SearchProductInOrder
            var ordRes = await w7.SearchProductInOrderAsync(null, null, null, "PT-", null, null, 1, 10);
            Assert.NotEmpty(ordRes.Items);

            // Màn 7: SearchProductInInvIn
            var inRes = await w7.SearchProductInInvInAsync("NCC-HTC", "PN260801-001", "PT-LOC", null, 1, 10);
            Assert.NotEmpty(inRes.Items);

            // Màn 8: InvFInvAudit/SearchProduct
            var audRes = await w7.SearchAuditProductsAsync("PT-LOC", null, null, 1, 10);
            Assert.NotEmpty(audRes.Items);

            // Màn 9: SearchInvInType & Apply
            var invInTypes = await w7.SearchInvInTypesAsync("MUA", 1, 10);
            Assert.NotEmpty(invInTypes.Items);
            var pendingRet = await db.InvCusReturns.FirstAsync(d => d.Status == InvFormStatus.Pending);
            var appliedType = await w7.ApplyInvInTypeToCusReturnAsync(pendingRet.Code, invInTypes.Items[0].InvInType, "test");
            Assert.Equal(invInTypes.Items[0].InvInType, appliedType.InvInType);

            // Màn 10: SearchInventoryIn & Apply
            var invs = await w7.SearchInventoriesInAsync("KHO", 1, 10);
            Assert.NotEmpty(invs.Items);
            await w7.ApplyInventoryToCusReturnAsync(pendingRet.Code, invs.Items[0].InvCode, "test");

            // Màn 11: SearchCustomer & Apply + Negative 404
            var custs = await w7.SearchCustomersAsync("Hyundai", 1, 10);
            Assert.NotEmpty(custs.Items);
            var appliedCust = await w7.ApplyCustomerToCusReturnAsync(pendingRet.Code, custs.Items[0].CustomerCodeSys, "test");
            Assert.Equal(custs.Items[0].CustomerCode, appliedCust.CustomerCode);

            var exCust = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.ApplyCustomerToCusReturnAsync(pendingRet.Code, "CUST-404", "test"));
            Assert.Equal(Wave7ErrorCodes.Mst_Customer_CheckDB_CustomerNotFound, exCust.ErrCode);

            // Màn 6/7/8 Negative 404/400
            var exOrd = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.AddOrderProductsToCusReturnAsync("KH-NONE", ["PT-LOC-DAU"], "test"));
            Assert.Equal(Wave7ErrorCodes.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound, exOrd.ErrCode);

            var exRetSup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.AddInvInProductsToReturnSupAsync("RT-NONE", ["PT-LOC-DAU"], "test"));
            Assert.Equal(Wave7ErrorCodes.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound, exRetSup.ErrCode);

            var exAud = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w7.AddProductsToAuditAsync("KK-NONE", ["PT-LOC-DAU"], "test"));
            Assert.Equal(Wave7ErrorCodes.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound, exAud.ErrCode);
        }
    }

    [Fact]
    public async Task Screen12_RptSvRptInvoiceSummary01_HappyNegativeAndPartialPut()
    {
        var (db, _, _, w7, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var api = new ApiV1TurboBWave7Controller(w7);

            // Happy GET exact MST
            var rpt = await w7.GetInvoiceSummaryReportAsync(null, null, "0100109106", null, 1, 10);
            Assert.True(rpt.Paged.TotalCount >= 2);
            var subRpt = await w7.GetInvoiceSummaryReportAsync(null, null, "0100109", null, 1, 10);
            Assert.Equal(0, subRpt.Paged.TotalCount);

            // Happy POST
            var saved = await w7.SaveInvoiceSummaryAsync(new InvoiceSummarySaveReq
            {
                Month = "2026-10-01",
                MST = "0100109106",
                FormNo = "1",
                Sign = "C26W7U",
                InvoiceType = "01GTKT",
                NNTFullName = "Hyundai Thành Công",
                StartInvoiceNo = 1,
                EndInvoiceNo = 100,
                InvoiceNoFrom = 1,
                InvoiceNoTo = 30,
                TotalUsed = 28,
                TotalDel = 2,
                ListInvoiceNoDel = "0000007,0000014"
            }, "test");
            Assert.Equal(30, saved.InvoiceTotal);

            // Partial PUT anti-wipe: chỉ đổi TotalUsed -> giữ nguyên NNTFullName, ListInvoiceNoDel
            var patched = await w7.UpdateInvoiceSummaryPartialAsync(saved.Id, new InvoiceSummaryPartialReq { TotalUsed = 29 }, "test");
            Assert.Equal(29, patched.TotalUsed);
            Assert.Equal(31, patched.InvoiceTotal);
            Assert.Equal("0000007,0000014", patched.ListInvoiceNoDel);

            // Negative 400: fromDate > toDate
            var resDate = await api.GetInvoiceSummary01("2026-12-31", "2026-01-01", null, null);
            Assert.IsType<BadRequestObjectResult>(resDate);

            // Negative 400: thiếu FormNo
            var resForm = await api.SaveInvoiceSummary01(new InvoiceSummarySaveReq { Month = "2026-10-01", MST = "0100109106", FormNo = "", Sign = "C26" });
            Assert.IsType<BadRequestObjectResult>(resForm);
        }
    }
}
