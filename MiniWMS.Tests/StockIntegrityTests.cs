using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>Toàn vẹn tồn kho khi ghi sổ: phiếu thiếu kho, và hàng đã giữ cho chính đơn đang xuất.</summary>
public class StockIntegrityTests
{
    private static (AppDbContext db, WmsService wms, InvOperationsService ops, SqliteConnection conn) New()
    {
        var conn = new SqliteConnection("DataSource=:memory:"); conn.Open();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        var wms = new WmsService(db, new NoHttp());
        return (db, wms, new InvOperationsService(db, wms), conn);
    }

    private sealed class NoHttp : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new Fail());
        private sealed class Fail : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) => throw new HttpRequestException("stub");
        }
    }

    [Fact]
    public async Task Post_WithoutWarehouse_IsRejected()
    {
        var (db, wms, _, conn) = New(); using (conn)
        {
            var p = new Product { Code = "P1", Name = "Lọc dầu" }; db.Products.Add(p); await db.SaveChangesAsync();
            foreach (var type in new[] { DocType.In, DocType.Out, DocType.Transfer })
            {
                var id = await wms.CreateDocAsync(new StockDoc { Type = type, Date = DateTime.Now }, [(p.Id, 1, 0m, null)]);
                Assert.False((await wms.PostDocAsync(id)).ok);
            }
        }
    }

    [Fact]
    public async Task Approve_Out_DeductsLot_ReservedForThatOrder()
    {
        var (db, wms, ops, conn) = New(); using (conn)
        {
            var wh = new Warehouse { Code = "K1", Name = "Kho 1" }; var p = new Product { Code = "P1", Name = "Lọc dầu" };
            db.AddRange(wh, p); await db.SaveChangesAsync();
            var inId = await wms.CreateDocAsync(new StockDoc { Type = DocType.In, ToWarehouseId = wh.Id, Date = DateTime.Now }, [(p.Id, 10, 1m, "L1")]);
            Assert.True((await wms.PostDocAsync(inId)).ok);
            db.InvBalanceLots.Add(new InvBalanceLot { WarehouseId = wh.Id, InvCode = "K1", ProductId = p.Id, ProductLotNo = "L1", QtyTotalOk = 10, QtyBlockOk = 10, QtyAvailOk = 0 });
            db.WmsStockReservations.Add(new WmsStockReservation { WarehouseId = wh.Id, ProductId = p.Id, ProductLotNo = "L1", RefNo = "SO-1", RefType = "SO", QtyReserved = 10, Status = "RESERVED" });
            var doc = new StockDoc { Type = DocType.Out, FromWarehouseId = wh.Id, RefNo = "SO-1", Date = DateTime.Now };
            var outId = await wms.CreateDocAsync(doc, [(p.Id, 10, 1m, null)]);

            var r = await ops.ApproveInvOutAsync(outId, "thukho");

            Assert.True(r.Ok, r.Msg);
            db.ChangeTracker.Clear();
            var lot = await db.InvBalanceLots.SingleAsync();
            Assert.Equal((0m, 0m), (lot.QtyTotalOk, lot.QtyBlockOk));
            Assert.False((await ops.ApproveInvOutAsync(outId, "thukho")).Ok);
        }
    }
}
