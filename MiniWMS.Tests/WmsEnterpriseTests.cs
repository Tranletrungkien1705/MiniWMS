using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Kiểm thử chuyên sâu Enterprise WMS Execution:
/// FEFO Allocation &amp; Stock Reservation, Bin Putaway, Cycle-Count Variance Approval,
/// Pick-Pack-Ship Wave Workflow và Aging / Turnover BI (Excel/PDF).
/// </summary>
public class WmsEnterpriseTests
{
    private static readonly byte[] PkZipHeader = [0x50, 0x4B, 0x03, 0x04];

    private sealed class StubHttpFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new FailHandler());
        private sealed class FailHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
                => throw new HttpRequestException("stub");
        }
    }

    private static (AppDbContext db, WmsService wms, IWave3Service w3, WmsEnterpriseService ent, WmsExportService exp, SqliteConnection conn) NewEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        var wms = new WmsService(db, new StubHttpFactory());
        var inv = new InvOperationsService(db, wms);
        var w2 = new Wave2Service(db, wms);
        var w3 = new Wave3Service(db, wms, inv, w2);
        var ent = new WmsEnterpriseService(db, wms, w3);
        var exp = new WmsExportService(db, wms, ent);
        return (db, wms, w3, ent, exp, conn);
    }

    [Fact]
    public async Task FefoPreview_SkipsExpiredLots_AndAllocatesNearestExpiryFirst()
    {
        var (db, _, _, ent, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wh = await db.Warehouses.OrderBy(w => w.Id).FirstAsync();
            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();

            // Thêm lô đã hết hạn + lô hạn ngắn + lô hạn dài
            var t = DateTime.Today;
            db.InvBalanceLots.AddRange(
                new InvBalanceLot { WarehouseId = wh.Id, InvCode = "BIN-EXP", ProductId = prod.Id, ProductLotNo = "LOT-EXPIRED", ExpiredDate = t.AddDays(-5), QtyTotalOk = 50, QtyAvailOk = 50 },
                new InvBalanceLot { WarehouseId = wh.Id, InvCode = "BIN-F1", ProductId = prod.Id, ProductLotNo = "LOT-SOON", ExpiredDate = t.AddDays(10), QtyTotalOk = 4, QtyAvailOk = 4 },
                new InvBalanceLot { WarehouseId = wh.Id, InvCode = "BIN-F2", ProductId = prod.Id, ProductLotNo = "LOT-LATER", ExpiredDate = t.AddDays(40), QtyTotalOk = 10, QtyAvailOk = 10 });
            await db.SaveChangesAsync();

            var prev = await ent.PreviewFefoAsync(wh.Id, prod.Id, 6);
            Assert.Equal(6m, prev.AllocatedTotal);
            Assert.Equal(0m, prev.ShortfallQty);

            var expiredSlice = prev.Slices.First(s => s.ProductLotNo == "LOT-EXPIRED");
            Assert.True(expiredSlice.IsExpired);
            Assert.Equal(0m, expiredSlice.AllocatedQty);

            var firstPick = prev.Slices.First(s => s.AllocatedQty > 0);
            Assert.Equal("LOT-SOON", firstPick.ProductLotNo);
            Assert.Equal(4m, firstPick.AllocatedQty);
        }
    }

    [Fact]
    public async Task ReserveAndReleaseStock_UpdatesLotBlockQtyCorrectly()
    {
        var (db, _, _, ent, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var lot = await db.InvBalanceLots.FirstAsync(l => l.QtyAvailOk >= 5);
            var availBefore = lot.QtyAvailOk;

            var (ok, _, items) = await ent.ReserveStockAsync(new ReserveStockReq
            {
                WarehouseId = lot.WarehouseId,
                ProductId = lot.ProductId,
                Qty = 3,
                RefType = "SO",
                RefNo = "SO-TEST-RES"
            }, "tester");
            Assert.True(ok);
            Assert.NotEmpty(items);

            var rel = await ent.ReleaseReservationAsync(items[0].Id, "tester");
            Assert.True(rel.Ok);
            await db.Entry(lot).ReloadAsync();
            Assert.Equal(availBefore, lot.QtyAvailOk);
        }
    }

    [Fact]
    public async Task BinPutaway_GeneratesAndConfirmsActualBin()
    {
        var (db, _, _, ent, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wh = await db.Warehouses.OrderBy(w => w.Id).FirstAsync();
            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();

            var newDoc = new StockDoc
            {
                Code = "PN-PUT-ENT-01",
                Type = DocType.In,
                ToWarehouseId = wh.Id,
                Status = DocStatus.Posted,
                CreatedBy = "tester"
            };
            newDoc.Lines.Add(new StockDocLine { ProductId = prod.Id, Quantity = 5, UnitPrice = 100_000m, LotNo = "LOT-PUT-01" });
            db.Docs.Add(newDoc);
            await db.SaveChangesAsync();

            var (ok, _, tasks) = await ent.GeneratePutawayTasksFromDocAsync(newDoc.Id, "tester");
            Assert.True(ok);
            Assert.NotEmpty(tasks);

            var conf = await ent.ConfirmPutawayTaskAsync(tasks[0].Id, "ZONE-A-R02-B05", "tester");
            Assert.True(conf.Ok);

            var saved = await db.WmsPutawayTasks.FindAsync(tasks[0].Id);
            Assert.Equal("COMPLETED", saved!.Status);
            Assert.Equal("ZONE-A-R02-B05", saved.ActualBinCode);
        }
    }

    [Fact]
    public async Task CycleCountWorkflow_EnforcesDraftCountedApprovedAdjusted()
    {
        var (db, _, _, ent, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wh = await db.Warehouses.OrderBy(w => w.Id).FirstAsync();
            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();

            var audit = new InvAudit
            {
                Code = "KK-ENT-01",
                WarehouseId = wh.Id,
                Status = InvFormStatus.Pending,
                CycleStatus = "Draft",
                CreatedBy = "tester"
            };
            audit.Lines.Add(new InvAuditLine { ProductId = prod.Id, QtyInit = 10m, QtyActual = 10m, UpAudit = 100_000m });
            db.InvAudits.Add(audit);
            await db.SaveChangesAsync();

            // Chặn Approved trước Counted
            var earlyAppr = await ent.ApproveCycleCountVarianceAsync(audit.Id, "Early", "tester");
            Assert.False(earlyAppr.Ok);

            var counted = await ent.SubmitCycleCountAsync(audit.Id, new SubmitCycleCountReq
            {
                Counts = [new CycleCountLineInput { ProductId = prod.Id, QtyActual = 8m, Remark = "Thiếu 2" }],
                VarianceNote = "Kiểm đếm lần 1"
            }, "counter");
            Assert.True(counted.Ok);

            var approved = await ent.ApproveCycleCountVarianceAsync(audit.Id, "Đã duyệt chênh lệch -2", "manager");
            Assert.True(approved.Ok);

            var adjusted = await ent.AdjustCycleCountAsync(audit.Id, "chief");
            Assert.True(adjusted.Ok);

            var reloaded = await db.InvAudits.FindAsync(audit.Id);
            Assert.Equal("Adjusted", reloaded!.CycleStatus);
            Assert.Equal(-2m, reloaded.TotalVarianceQty);
        }
    }

    [Fact]
    public async Task PickPackShipWave_CompletesFullLifecycle()
    {
        var (db, _, _, ent, _, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var wh = await db.Warehouses.OrderBy(w => w.Id).FirstAsync();
            var prod = await db.Products.OrderBy(p => p.Id).FirstAsync();

            var (ok, _, wave) = await ent.CreatePickWaveAsync(new CreatePickWaveReq
            {
                WarehouseId = wh.Id,
                CarrierName = "Viettel Post",
                Lines = [new CreatePickWaveLineReq { OrderNo = "SO-WAVE-100", ProductId = prod.Id, Qty = 2 }]
            }, "planner");
            Assert.True(ok);
            Assert.NotNull(wave);

            Assert.True((await ent.ReleasePickWaveAsync(wave!.Id, "sup")).Ok);
            Assert.True((await ent.PickWaveTaskAsync(wave.Id, wave.Tasks[0].Id, wave.Tasks[0].QtyRequested, "picker")).Ok);
            Assert.True((await ent.PackPickWaveAsync(wave.Id, "CTN-100", "008930000100", "packer")).Ok);
            Assert.True((await ent.ShipPickWaveAsync(wave.Id, "Viettel Post", "29C-12345", "TRK-100", "dispatcher")).Ok);
            Assert.True((await ent.DeliverPickWaveAsync(wave.Id, "Nguyễn Văn A", "driver")).Ok);

            var finalWave = await db.WmsPickWaves.FindAsync(wave.Id);
            Assert.Equal("DELIVERED", finalWave!.Status);
            Assert.Equal("TRK-100", finalWave.TrackingNo);
        }
    }

    [Fact]
    public async Task AgingTurnoverBi_ReturnsMetrics_AndExportsValidXlsxAndPdf()
    {
        var (db, _, _, ent, exp, conn) = NewEnv();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            var bi = await ent.GetAgingTurnoverBiAsync(null, null);
            Assert.True(bi.TotalSkus > 0);
            Assert.NotEmpty(bi.Items);

            var xlsx = await exp.ExportBiAgingTurnoverExcelAsync();
            Assert.True(xlsx.Length > 200);
            Assert.Equal(PkZipHeader, xlsx.Take(4).ToArray());

            var pdf = await exp.ExportBiAgingTurnoverPdfAsync();
            Assert.True(pdf.Length > 500);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        }
    }
}
