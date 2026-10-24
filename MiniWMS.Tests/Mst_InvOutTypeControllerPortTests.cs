using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using MiniWMS.Controllers.Port;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// Unit tests cho port 1:1 Mst_InvOutTypeController.cs / Index (#351).
/// Kiểm thử server thật trên cổng FreePort.Get() và DB SQLite tạm.
/// </summary>
public class Mst_InvOutTypeControllerPortTests
{
    private static async Task<(Process p, string dbPath, HttpClient http)> StartAsync()
    {
        var port = FreePort.Get();
        var dbPath = Path.Combine(Path.GetTempPath(), $"mst_invouttype_{Guid.NewGuid():N}.db");
        var dll = Path.Combine(AppContext.BaseDirectory, "MiniWMS.dll");
        Assert.True(File.Exists(dll), $"Không thấy {dll}");

        var psi = new ProcessStartInfo("dotnet", $"\"{dll}\"")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        psi.Environment["PORT"] = port.ToString();
        psi.Environment["CONNECTION_STRING"] = $"Data Source={dbPath}";

        var p = Process.Start(psi)!;
        var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
        var up = false;
        for (var i = 0; i < 30 && !up; i++)
        {
            await Task.Delay(1000);
            try
            {
                var resp = await http.GetAsync("/healthz");
                up = resp.IsSuccessStatusCode;
            }
            catch { }
        }
        Assert.True(up, "Server không lên trong 30s");
        return (p, dbPath, http);
    }

    private static void Cleanup(Process p, string dbPath, HttpClient http)
    {
        try { p.Kill(true); } catch { }
        http.Dispose();
        SqliteConnection.ClearAllPools();
        foreach (var f in new[] { dbPath, dbPath + "-wal", dbPath + "-shm" })
        {
            try { if (File.Exists(f)) File.Delete(f); } catch { }
        }
    }

    public class PageResultDto
    {
        public List<Mst_InvOutType_Item>? DataList { get; set; }
        public int PageSize { get; set; }
        public int PageIndex { get; set; }
        public int ItemCount { get; set; }
        public int PageCount { get; set; }
    }

    [Fact]
    public async Task Index_TestAllCases_P2()
    {
        var (p, dbPath, http) = await StartAsync();
        try
        {
            // Ca 1: Body rỗng (null body)
            // Page=0, RecordCount=10, Init="init" → DataList 6 dòng đúng thứ tự, MyIdxSeq=0..5, ItemCount=6, PageSize=10, PageIndex=0, PageCount=1
            var r1 = await http.PostAsync("/api/mst_invouttype/index", null);
            Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
            var res1 = await r1.Content.ReadFromJsonAsync<PageResultDto>();
            Assert.NotNull(res1);
            Assert.NotNull(res1.DataList);
            Assert.Equal(6, res1.DataList.Count);
            Assert.Equal(6, res1.ItemCount);
            Assert.Equal(10, res1.PageSize);
            Assert.Equal(0, res1.PageIndex);
            Assert.Equal(1, res1.PageCount);

            // Kiểm tra thứ tự và MyIdxSeq
            Assert.Equal(0, res1.DataList[0].MyIdxSeq);
            Assert.Equal("O01", res1.DataList[0].OrgID);
            Assert.Equal("A", res1.DataList[0].InvOutType);

            Assert.Equal(1, res1.DataList[1].MyIdxSeq);
            Assert.Equal("O01", res1.DataList[1].OrgID);
            Assert.Equal("B", res1.DataList[1].InvOutType);

            Assert.Equal(2, res1.DataList[2].MyIdxSeq);
            Assert.Equal("O01", res1.DataList[2].OrgID);
            Assert.Equal("C", res1.DataList[2].InvOutType);

            Assert.Equal(3, res1.DataList[3].MyIdxSeq);
            Assert.Equal("O02", res1.DataList[3].OrgID);
            Assert.Equal("A", res1.DataList[3].InvOutType);

            Assert.Equal(4, res1.DataList[4].MyIdxSeq);
            Assert.Equal("O02", res1.DataList[4].OrgID);
            Assert.Equal("D", res1.DataList[4].InvOutType);

            Assert.Equal(5, res1.DataList[5].MyIdxSeq);
            Assert.Equal("O03", res1.DataList[5].OrgID);
            Assert.Equal("A", res1.DataList[5].InvOutType);

            // Ca guard nghiệp vụ: kiểm tra dòng OrgID='0' đã bị loại bỏ
            Assert.DoesNotContain(res1.DataList, x => x.OrgID == "0");

            // Ca 2: Lọc 1 — Page=0, RecordCount=4
            // DataList 4 dòng O01/A, O01/B, O01/C, O02/A; MyIdxSeq=0..3; ItemCount=6; PageCount=2; PageSize=4
            var r2 = await http.PostAsJsonAsync("/api/mst_invouttype/index", new Mst_InvOutType_IndexReq { Page = 0, RecordCount = 4 });
            Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
            var res2 = await r2.Content.ReadFromJsonAsync<PageResultDto>();
            Assert.NotNull(res2);
            Assert.NotNull(res2.DataList);
            Assert.Equal(4, res2.DataList.Count);
            Assert.Equal(6, res2.ItemCount);
            Assert.Equal(4, res2.PageSize);
            Assert.Equal(0, res2.PageIndex);
            Assert.Equal(2, res2.PageCount);
            Assert.Equal(0, res2.DataList[0].MyIdxSeq);
            Assert.Equal("O01", res2.DataList[0].OrgID);
            Assert.Equal("A", res2.DataList[0].InvOutType);
            Assert.Equal(3, res2.DataList[3].MyIdxSeq);
            Assert.Equal("O02", res2.DataList[3].OrgID);
            Assert.Equal("A", res2.DataList[3].InvOutType);

            // Ca 3: Lọc 2 — Page=1, RecordCount=4
            // DataList 2 dòng O02/D, O03/A; MyIdxSeq=4,5; ItemCount=6; PageCount=2; PageSize=4
            var r3 = await http.PostAsJsonAsync("/api/mst_invouttype/index", new Mst_InvOutType_IndexReq { Page = 1, RecordCount = 4 });
            Assert.Equal(HttpStatusCode.OK, r3.StatusCode);
            var res3 = await r3.Content.ReadFromJsonAsync<PageResultDto>();
            Assert.NotNull(res3);
            Assert.NotNull(res3.DataList);
            Assert.Equal(2, res3.DataList.Count);
            Assert.Equal(6, res3.ItemCount);
            Assert.Equal(4, res3.PageSize);
            Assert.Equal(1, res3.PageIndex);
            Assert.Equal(2, res3.PageCount);
            Assert.Equal(4, res3.DataList[0].MyIdxSeq);
            Assert.Equal("O02", res3.DataList[0].OrgID);
            Assert.Equal("D", res3.DataList[0].InvOutType);
            Assert.Equal(5, res3.DataList[1].MyIdxSeq);
            Assert.Equal("O03", res3.DataList[1].OrgID);
            Assert.Equal("A", res3.DataList[1].InvOutType);

            // Ca 4: Ngoài trang — Page=2, RecordCount=4
            // DataList=[] (mảng rỗng), ItemCount=6, PageCount=2, PageIndex=2, PageSize=4
            var r4 = await http.PostAsJsonAsync("/api/mst_invouttype/index", new Mst_InvOutType_IndexReq { Page = 2, RecordCount = 4 });
            Assert.Equal(HttpStatusCode.OK, r4.StatusCode);
            var res4 = await r4.Content.ReadFromJsonAsync<PageResultDto>();
            Assert.NotNull(res4);
            Assert.NotNull(res4.DataList);
            Assert.Empty(res4.DataList);
            Assert.Equal(6, res4.ItemCount);
            Assert.Equal(4, res4.PageSize);
            Assert.Equal(2, res4.PageIndex);
            Assert.Equal(2, res4.PageCount);

            // Kiểm tra DB thật: bảng Mst_InvOutType có đúng 7 dòng (gồm cả OrgID='0' đã được seed)
            await using var conn = new SqliteConnection($"Data Source={dbPath}");
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "select count(*) from Mst_InvOutType";
            var totalInDb = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            Assert.Equal(7, totalInDb);

            // Xác nhận dòng OrgID='0' có trong DB
            cmd.CommandText = "select count(*) from Mst_InvOutType where OrgID = '0'";
            var zeroInDb = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            Assert.Equal(1, zeroInDb);
        }
        finally
        {
            Cleanup(p, dbPath, http);
        }
    }
}
