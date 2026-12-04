using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Bộ Unit Test phủ toàn bộ 6 màn hình Wave 4 (Tier 1..4):
/// 1. InvFInvAudit/Audit, 2. InvFInvAudit/Action,
/// 3. Inv_CostPriceHist (FlagIsCurrent + AddMulti/UpdMulti),
/// 4. Inv_CostPriceHist_Calc (công thức bình quân gia quyền & SaveCalc),
/// 5. InvF_MoveOrd (guards + tự lấy giá vốn + Approve chuyển tồn/Lô/Serial + Delete),
/// 6. InvFInventoryReturnSup (lọc/phân trang/xóa).
/// </summary>
public class Wave4Tests
{
    private static (AppDbContext db, IWmsService wms, IInvOperationsService inv, IWave3Service w3, IWave4Service w4, SqliteConnection conn) NewEnv()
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
        return (db, wms, inv, w3, w4, conn);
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

    private static async Task<(int wh1, int wh2, int p1, int p2, int pCombo)> SeedBase(AppDbContext db, IWmsService wms)
    {
        var wh1 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HN", Name = "Kho Hà Nội" });
        var wh2 = await wms.CreateWarehouseAsync(new Warehouse { Code = "KHO-HCM", Name = "Kho TP.HCM" });
        var p1 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-LOC-DAU", ProductCodeUser = "PT-LOC-DAU", Name = "Lọc dầu", Uom = "cái",
            CostPrice = 100_000m, SalePrice = 180_000m, FlagLot = true, FlagActive = true, ValConvert = 1m
        });
        var p2 = await wms.CreateProductAsync(new Product
        {
            Code = "PT-ACQUY", ProductCodeUser = "PT-ACQUY", Name = "Ắc quy", Uom = "bình",
            CostPrice = 1_200_000m, SalePrice = 1_850_000m, FlagSerial = true, FlagActive = true, ValConvert = 1m
        });
        var pCombo = await wms.CreateProductAsync(new Product
        {
            Code = "CB-001", ProductCodeUser = "CB-001", Name = "Combo bảo dưỡng", ProductType = "COMBO", Uom = "bộ",
            CostPrice = 500_000m, SalePrice = 800_000m, FlagActive = true
        });

        var inId = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = wh1, Date = DateTime.Today.AddDays(-20) },
            [(p1, 10, 100_000m, "LOT-A1"), (p2, 4, 1_200_000m, null)]);
        await wms.PostDocAsync(inId);

        db.InvBalanceLots.Add(new InvBalanceLot
        {
            WarehouseId = wh1, InvCode = "KHO-HN-A1", ProductId = p1, ProductLotNo = "LOT-A1",
            QtyTotalOk = 10m, QtyAvailOk = 10m, UpdatedAt = DateTime.Now
        });
        db.InvBalanceSerials.AddRange(
            new InvBalanceSerial { WarehouseId = wh1, InvCode = "KHO-HN-A1", ProductId = p2, SerialNo = "SN-01", Status = "AVAILABLE" },
            new InvBalanceSerial { WarehouseId = wh1, InvCode = "KHO-HN-A1", ProductId = p2, SerialNo = "SN-02", Status = "AVAILABLE" });
        await db.SaveChangesAsync();
        return (wh1, wh2, p1, p2, pCombo);
    }

    [Fact]
    public async Task Wave4_AuditSearch_And_Action_FlagAudit_Workflow()
    {
        var (db, wms, _, w3, w4, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, p2, _) = await SeedBase(db, wms);
            var a1 = await w3.SaveAuditAsync(new InvAudit { Code = "KK-W4-001", WarehouseId = wh1, Remark = "Kiểm kê khu A" },
                null, autoPopulateFromStock: true, "kien");
            await w3.SaveAuditAsync(new InvAudit { Code = "KK-W4-002", WarehouseId = wh1, Remark = "Kiểm kê khu B" },
                null, autoPopulateFromStock: true, "other");

            // Paging + Exact Code Filter
            var paged = await w4.SearchAuditsPagedAsync(new AuditSearchFilter { IfInvAudNo = "KK-W4-001", PageSize = 10 });
            Assert.Single(paged.Items);
            Assert.Equal("KK-W4-001", paged.Items[0].Code);

            // Duyệt phiếu (Pending -> Approve); vẫn còn dòng FlagAudit = false -> Finish bị chặn
            Assert.True((await w3.ApproveAuditAsync(a1.Id, "kien")).Ok);
            var blocked = await w3.FinishAuditAsync(a1.Id, "kien");
            Assert.False(blocked.Ok);
            Assert.Equal("ErridnInventory.InvF_InvAudit_Finish_InvF_InvAuditDtlTbl_ExistFlagAudit", blocked.ErrCode);

            // Action: xác nhận Đã kiểm (FlagAudit = true), tăng SL p1 từ 10 -> 13 (InventoryAction = IN)
            var loaded = await w3.GetAuditAsync(a1.Id);
            var actInputs = loaded!.Lines.Select(l => new AuditActionLineInput
            {
                LineId = l.Id,
                ProductId = l.ProductId,
                InvCodeActual = l.InvCodeInit,
                QtyActual = l.ProductId == p1 ? 13m : l.QtyInit,
                FlagAudit = true
            }).ToList();
            var actRes = await w4.ExecuteAuditActionAsync(a1.Id, actInputs, "kien");
            Assert.True(actRes.Ok);

            var afterAct = await w3.GetAuditAsync(a1.Id);
            Assert.All(afterAct!.Lines, l => Assert.True(l.FlagAudit));
            Assert.Equal("IN", afterAct.Lines.Single(l => l.ProductId == p1).InventoryAction);

            // Finish sau khi Action -> cân bằng tồn thật (10 -> 13)
            var finRes = await w3.FinishAuditAsync(a1.Id, "kien");
            Assert.True(finRes.Ok);
            Assert.Equal(13, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);
        }
    }

    [Fact]
    public async Task Wave4_CostPriceHist_FlagIsCurrent_AddMulti_UpdMulti_And_Guards()
    {
        var (db, wms, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, _, _) = await SeedBase(db, wms);
            var d1 = DateTime.Today.AddDays(-15);
            var d2 = DateTime.Today.AddDays(-2);

            await w4.AddMultiCostPriceHistAsync(
            [
                new CostPriceHistInput { WarehouseId = wh1, ProductId = p1, EffectDTimeUTC = d1, UpInv = 95_000m, Remark = "Giá cũ" },
                new CostPriceHistInput { WarehouseId = wh1, ProductId = p1, EffectDTimeUTC = d2, UpInv = 110_000m, Remark = "Giá mới" }
            ], "kien");

            // Trùng (ProductId, InvCode, EffectDTimeUTC) -> chặn
            var exDup = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.AddMultiCostPriceHistAsync([new CostPriceHistInput { WarehouseId = wh1, ProductId = p1, EffectDTimeUTC = d2, UpInv = 112_000m }], "kien"));
            Assert.Equal("ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid", exDup.ErrCode);

            // FlagIsCurrent = true -> chỉ trả 1 dòng mới nhất (110,000); false -> trả cả 2 dòng lịch sử
            var cur = await w4.SearchCostPriceHistAsync(new CostPriceHistFilter { WarehouseId = wh1, ProductCode = "PT-LOC-DAU", FlagIsCurrent = true });
            Assert.Single(cur.Items);
            Assert.Equal(110_000m, cur.Items[0].UpInv);

            var hist = await w4.SearchCostPriceHistAsync(new CostPriceHistFilter { WarehouseId = wh1, ProductCode = "PT-LOC-DAU", FlagIsCurrent = false });
            Assert.Equal(2, hist.TotalCount);

            // UpdMulti cập nhật giá vốn trực tiếp
            var updated = await w4.UpdMultiCostPriceHistAsync([new CostPriceHistUpdateInput { Id = cur.Items[0].Id, UpInv = 115_000m, Remark = "Điều chỉnh" }], "kien");
            Assert.Single(updated);
            Assert.Equal(115_000m, updated[0].UpInv);
            Assert.Equal("kien", updated[0].UpdBy);
        }
    }

    [Fact]
    public async Task Wave4_CostPriceHist_Calc_WeightedAverage_And_SaveCalc()
    {
        var (db, wms, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, _, _) = await SeedBase(db, wms);
            var periodFrom = DateTime.Today.AddDays(-10);
            var periodTo = DateTime.Today;

            // Giá vốn đầu kỳ <= periodFrom: 100,000 (trên 10 cái nhập ngày -20 => TotalValDK = 1,000,000)
            await w4.AddMultiCostPriceHistAsync([
                new CostPriceHistInput { WarehouseId = wh1, ProductId = p1, EffectDTimeUTC = DateTime.Today.AddDays(-12), UpInv = 100_000m }
            ], "kien");

            // Nhập trong kỳ: 20 cái giá 130,000 => TotalValTK = 2,600,000
            var inMid = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = wh1, Date = DateTime.Today.AddDays(-5) },
                [(p1, 20, 130_000m, "LOT-A2")]);
            await wms.PostDocAsync(inMid);

            // BQGQ = (1,000,000 + 2,600,000) / (10 + 20) = 120,000
            var calcRows = await w4.CalcCostPriceHistAsync(new CostPriceCalcFilter
            {
                EffectDTimeFrom = periodFrom,
                EffectDTimeTo = periodTo,
                WarehouseId = wh1,
                ProductCode = "PT-LOC-DAU"
            });
            Assert.Single(calcRows);
            var row = calcRows[0];
            Assert.Equal(10m, row.TotalQtyDK);
            Assert.Equal(100_000m, row.UpInvDK);
            Assert.Equal(1_000_000m, row.TotalValDK);
            Assert.Equal(20m, row.TotalQtyTK);
            Assert.Equal(2_600_000m, row.TotalValTK);
            Assert.Equal(120_000m, row.UpInvCalc);
            Assert.Equal(120_000m, row.UpInv);

            // Lưu kết quả tính vào InvCostPriceHist
            var saved = await w4.SaveCalcCostPriceHistAsync(periodTo,
                [new CostPriceCalcSaveItem { WarehouseId = row.WarehouseId, InvCode = row.InvCode, ProductId = row.ProductId, UpInv = row.UpInv }], "kien");
            Assert.Single(saved);
            var latest = await w4.SearchCostPriceHistAsync(new CostPriceHistFilter { WarehouseId = wh1, ProductCode = "PT-LOC-DAU", FlagIsCurrent = true });
            Assert.Equal(120_000m, latest.Items[0].UpInv);
        }
    }

    [Fact]
    public async Task Wave4_MoveOrd_Guards_AutoUpInv_ApproveStockLotSerial_And_Delete()
    {
        var (db, wms, _, _, w4, conn) = NewEnv();
        using (conn)
        {
            var (wh1, wh2, p1, p2, pCombo) = await SeedBase(db, wms);

            // Guard 1: Chặn hàng COMBO
            var exCombo = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.SaveMoveOrdAsync(new InvMoveOrd { FromWarehouseId = wh1, ToWarehouseId = wh2 },
                    [new InvMoveOrdLine { ProductId = pCombo, Qty = 1m }], null, null, "kien"));
            Assert.Equal("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_InvalidProductType", exCombo.ErrCode);

            // Guard 2: Sai ĐVT
            var exUnit = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.SaveMoveOrdAsync(new InvMoveOrd { FromWarehouseId = wh1, ToWarehouseId = wh2 },
                    [new InvMoveOrdLine { ProductId = p1, Qty = 2m, UnitCode = "thùng" }], null, null, "kien"));
            Assert.Equal("ErridnInventory.InvF_MoveOrd_SaveX_InvF_MoveOrdDtlTbl_UnitCodeNotEqualUnitCodeInMstProduct", exUnit.ErrCode);

            // Guard 3: Tổng Lô != Qty dòng hàng
            var exLotSum = await Assert.ThrowsAsync<SkycicBizException>(() =>
                w4.SaveMoveOrdAsync(new InvMoveOrd { FromWarehouseId = wh1, ToWarehouseId = wh2 },
                    [new InvMoveOrdLine { ProductId = p1, Qty = 4m }],
                    [new InvMoveOrdLot { ProductId = p1, ProductLotNo = "LOT-A1", Qty = 3m }], null, "kien"));
            Assert.Equal("ErridnInventory.myCheck_InvF_MoveOrd_TotalQtyLot_QtyLOTNoEqualQtyDtl", exLotSum.ErrCode);

            // Guard 4: Tự lấy giá vốn từ InvCostPriceHist khi UpMove = 0
            await w4.AddMultiCostPriceHistAsync([new CostPriceHistInput { WarehouseId = wh1, ProductId = p1, EffectDTimeUTC = DateTime.Today, UpInv = 123_000m }], "kien");

            var mo = await w4.SaveMoveOrdAsync(
                new InvMoveOrd { Code = "DC-TEST-01", FromWarehouseId = wh1, ToWarehouseId = wh2, Remark = "ĐC test" },
                [
                    new InvMoveOrdLine { ProductId = p1, Qty = 4m, UpMove = 0m, InvCodeOut = "KHO-HN-A1", InvCodeIn = "KHO-HCM-B1" },
                    new InvMoveOrdLine { ProductId = p2, Qty = 1m, InvCodeOut = "KHO-HN-A1", InvCodeIn = "KHO-HCM-B1" }
                ],
                [new InvMoveOrdLot { ProductId = p1, InvCodeOut = "KHO-HN-A1", InvCodeIn = "KHO-HCM-B1", ProductLotNo = "LOT-A1", Qty = 4m }],
                [new InvMoveOrdSerial { ProductId = p2, InvCodeOut = "KHO-HN-A1", InvCodeIn = "KHO-HCM-B1", SerialNo = "SN-01" }],
                "kien");
            Assert.Equal(123_000m, mo.Lines.Single(l => l.ProductId == p1).UpMove);

            // Duyệt: sinh StockDoc Transfer, tồn wh1 giảm (10->6), wh2 tăng (0->4), Lô & Serial chuyển sang KHO-HCM-B1!
            var appr = await w4.ApproveMoveOrdAsync(mo.Id, "kien");
            Assert.True(appr.Ok);
            Assert.Equal(6, (await wms.BalancesAsync(wh1)).Single(b => b.ProductId == p1).Qty);
            Assert.Equal(4, (await wms.BalancesAsync(wh2)).Single(b => b.ProductId == p1).Qty);

            var lotDest = await db.InvBalanceLots.FirstOrDefaultAsync(b => b.WarehouseId == wh2 && b.ProductId == p1 && b.ProductLotNo == "LOT-A1");
            Assert.NotNull(lotDest);
            Assert.Equal(4m, lotDest!.QtyTotalOk);

            var serMoved = await db.InvBalanceSerials.FirstOrDefaultAsync(b => b.SerialNo == "SN-01");
            Assert.Equal(wh2, serMoved!.WarehouseId);
            Assert.Equal("KHO-HCM-B1", serMoved.InvCode);

            // Đã Approve không cho Delete
            var delBlocked = await w4.DeleteMoveOrdAsync(mo.Id, "kien");
            Assert.False(delBlocked.Ok);
            Assert.Equal("ErridnInventory.InvF_MoveOrd_CheckDB_StatusNotMatched", delBlocked.ErrCode);
        }
    }

    [Fact]
    public async Task Wave4_ReturnSup_PagedSearch_And_DeleteGuard()
    {
        var (db, wms, inv, _, w4, conn) = NewEnv();
        using (conn)
        {
            var (wh1, _, p1, _, _) = await SeedBase(db, wms);
            var rt1 = await inv.SaveReturnSupAsync(new InvReturnSup { Code = "RT-W4-01", WarehouseId = wh1, CustomerCode = "NCC1" },
                [new InvReturnSupLine { ProductId = p1, Qty = 2m, UpReturnSup = 100_000m }], "kien");
            var rt2 = await inv.SaveReturnSupAsync(new InvReturnSup { Code = "RT-W4-02", WarehouseId = wh1, CustomerCode = "NCC2" },
                [new InvReturnSupLine { ProductId = p1, Qty = 1m, UpReturnSup = 100_000m }], "kien");

            Assert.True((await inv.ApproveReturnSupAsync(rt1.Id, "kien")).Ok);

            // Lọc exact & paged
            var paged = await w4.SearchReturnSupsPagedAsync(new ReturnSupSearchFilter { CustomerCode = "NCC1", Status = InvFormStatus.Approve });
            Assert.Single(paged.Items);
            Assert.Equal("RT-W4-01", paged.Items[0].Code);

            // Không cho xóa phiếu đã Approve
            var delAppr = await w4.DeleteReturnSupAsync(rt1.Id, "kien");
            Assert.False(delAppr.Ok);
            Assert.Equal("ErridnInventory.InvF_InventoryReturnSup_CheckDB_StatusNotMatched", delAppr.ErrCode);

            // Cho xóa phiếu Pending
            var delPending = await w4.DeleteReturnSupAsync(rt2.Id, "kien");
            Assert.True(delPending.Ok);
            Assert.Null(await inv.GetReturnSupAsync(rt2.Id));
        }
    }
}
