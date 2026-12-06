using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Services;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Kiểm thử nâng cấp 1:1 (Thư viện chứng từ CKFinder, Modal xuất kho SO/RO và dữ liệu Seed doanh nghiệp).
/// </summary>
public class Enterprise1To1UpgradeTests
{
    private static (AppDbContext db, SqliteConnection conn) NewDb()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        return (db, conn);
    }

    [Fact]
    public async Task Seeder_RichData_Idempotent_And_Complete()
    {
        var (db, conn) = NewDb();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            await Seeder.SeedAsync(db); // Chạy lần 2 phải idempotent tuyệt đối

            Assert.True(await db.Warehouses.CountAsync() >= 5);
            Assert.True(await db.Products.CountAsync() >= 18);
            Assert.True(await db.Customers.CountAsync() >= 10);
            Assert.True(await db.Docs.CountAsync() >= 12);
            Assert.True(await db.WmsMediaFiles.CountAsync() >= 6);
        }
    }

    [Fact]
    public async Task MediaLibrary_Create_Search_Download_Delete_RoundTrip()
    {
        var (db, conn) = NewDb();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            IMediaLibraryService media = new MediaLibraryService(db);

            var created = await media.CreateAsync(new MediaUploadInput
            {
                Folder = "/ChungTuKho",
                FileName = "test-packing-list.pdf",
                ContentType = "application/pdf",
                SizeBytes = 1024,
                RefEntity = "StockDoc",
                RefCode = "PN260801-001",
                Remark = "Kiểm thử upload"
            }, "tester");

            Assert.True(created.Id > 0);
            var list = await media.SearchAsync(new MediaSearchFilter { Folder = "/ChungTuKho", Q = "test-packing-list" });
            Assert.Single(list.Items);

            var (file, bytes, contentType) = await media.GetDownloadAsync(created.Id);
            Assert.NotNull(file);
            Assert.NotEmpty(bytes);
            Assert.Contains("image/svg+xml", contentType);

            var del = await media.DeleteAsync(created.Id, "tester");
            Assert.True(del.Ok);
            var afterDel = await media.SearchAsync(new MediaSearchFilter { Q = "test-packing-list" });
            Assert.Empty(afterDel.Items);
        }
    }

    [Fact]
    public async Task InvOutModal_OrderSo_And_SerRo_Lines_Work()
    {
        var (db, conn) = NewDb();
        using (conn)
        {
            await Seeder.SeedAsync(db);
            IInvOutModalService modal = new InvOutModalService(db);

            var hn = await db.Warehouses.FirstAsync(w => w.Code == "KHO-HN");
            var dn = await db.Warehouses.FirstAsync(w => w.Code == "KHO-DN");
            var soLines = await modal.GetOrderSoLinesAsync("SO260820-002", dn.Id);
            Assert.NotEmpty(soLines);
            Assert.All(soLines, l => Assert.True(l.QtyRequest > 0));
            Assert.Contains(soLines, l => l.QtyOut > 0 && l.QtyRemain < l.QtyRequest); // SO260820-002 đã xuất một phần tại PX260814-002

            var roLines = await modal.GetSerRoLinesAsync("RO-1205", hn.Id);
            Assert.NotEmpty(roLines);
            Assert.All(roLines, l => Assert.True(l.QtyRequest > 0 && l.QtyInv > 0));
        }
    }
}
