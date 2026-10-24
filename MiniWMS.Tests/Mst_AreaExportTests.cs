using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models.Port;
using Xunit;

namespace MiniWMS.Tests;

/// <summary>
/// #274 Mst_AreaController/Export — nguồn Mst_AreaController.cs:130-196
/// (→ WA_Mst_Area_Get → Customer.WAS_Mst_Area_Get → Mst_Area_Get → Mst_Area_GetX).
/// Khởi động server THẬT trên cổng trống (FreePort.Get) + DB SQLite tạm.
/// Kiểm thử các ca A, B, C, D, E và phân trang theo đề bài P2/P3.
/// </summary>
public class Mst_AreaExportTests
{
    private static async Task<(Process p, string dbPath, HttpClient http, string appDir)> StartAsync()
    {
        var port = FreePort.Get();
        var dbPath = Path.Combine(Path.GetTempPath(), $"mst_area_export_{Guid.NewGuid():N}.db");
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
        psi.Environment["SSO_AUTHORITY"] = "http://127.0.0.1:1";

        var p = Process.Start(psi)!;
        var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
        var up = false;
        for (var i = 0; i < 60 && !up; i++)
        {
            await Task.Delay(500);
            try { up = (await http.GetAsync("/healthz")).IsSuccessStatusCode; } catch { }
        }
        Assert.True(up, "Server không lên trong 30s");
        return (p, dbPath, http, AppContext.BaseDirectory);
    }

    private static string ResolvePhysicalPath(string appDir, string virtualPath)
    {
        var p1 = Path.Combine(appDir, "wwwroot", virtualPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(p1)) return p1;
        var p2 = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", virtualPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(p2)) return p2;
        return p1;
    }

    [Fact]
    public async Task Export_Cases_A_to_E_ViaHttp()
    {
        var (p, dbPath, http, appDir) = await StartAsync();
        try
        {
            // Ca A: POST body rỗng -> 3 dòng Excel (KV01, KV02, KV03); 5 cột header tiếng Việt; 4 dòng vật lý
            var rA = await http.PostAsync("/api/mst_area/export", null);
            Assert.Equal(HttpStatusCode.OK, rA.StatusCode);
            var jsonA = await rA.Content.ReadAsStringAsync();
            using var docA = JsonDocument.Parse(jsonA);
            var rootA = docA.RootElement;
            Assert.True(rootA.GetProperty("Success").GetBoolean());
            var dataA = rootA.GetProperty("Data");
            Assert.Equal("Đã xuất excel thành công!", dataA.GetProperty("Title").GetString());
            Assert.Equal("1", dataA.GetProperty("CheckSuccess").GetString());
            var strUrlA = dataA.GetProperty("StrUrl").GetString()!;
            Assert.Matches(@"^/TempFiles/\d{4}-\d{2}-\d{2}/Mst_Area_\d{12}(_\d+)?\.xlsx$", strUrlA);

            var filePathA = ResolvePhysicalPath(appDir, strUrlA);
            Assert.True(File.Exists(filePathA), $"File không tồn tại: {filePathA}");
            Assert.True(new FileInfo(filePathA).Length > 0, "Kích thước file phải > 0");

            using (var wbA = new XLWorkbook(filePathA))
            {
                var ws = wbA.Worksheets.First();
                // 5 cột tiếng Việt theo thứ tự GetImportDicColums:
                // AreaCode, AreaName, AreaDesc, AreaCodeParent, FlagActive
                Assert.Equal("Mã khu vực", ws.Cell(1, 1).GetString());
                Assert.Equal("Tên khu vực", ws.Cell(1, 2).GetString());
                Assert.Equal("Mô tả", ws.Cell(1, 3).GetString());
                Assert.Equal("Mã khu vực cha", ws.Cell(1, 4).GetString());
                Assert.Equal("Trạng thái", ws.Cell(1, 5).GetString());

                // 3 dòng dữ liệu (tổng 4 hàng vật lý)
                Assert.Equal("KV01", ws.Cell(2, 1).GetString());
                Assert.Equal("Khu vực 1", ws.Cell(2, 2).GetString());
                Assert.Equal("Mô tả 1", ws.Cell(2, 3).GetString());
                Assert.Equal("", ws.Cell(2, 4).GetString());
                Assert.Equal("1", ws.Cell(2, 5).GetString());

                Assert.Equal("KV02", ws.Cell(3, 1).GetString());
                Assert.Equal("Khu vực 2", ws.Cell(3, 2).GetString());
                Assert.Equal("Mô tả 2", ws.Cell(3, 3).GetString());
                Assert.Equal("KV01", ws.Cell(3, 4).GetString());
                Assert.Equal("0", ws.Cell(3, 5).GetString());

                Assert.Equal("KV03", ws.Cell(4, 1).GetString());
                Assert.Equal("Khu vực 3", ws.Cell(4, 2).GetString());
                Assert.Equal("Mô tả 3", ws.Cell(4, 3).GetString());
                Assert.Equal("", ws.Cell(4, 4).GetString());
                Assert.Equal("1", ws.Cell(4, 5).GetString());
            }

            // Ca B: { OrgID: "O01" } -> 2 dòng (KV01, KV02)
            var rB = await http.PostAsJsonAsync("/api/mst_area/export", new { OrgID = "O01" });
            Assert.Equal(HttpStatusCode.OK, rB.StatusCode);
            using var docB = JsonDocument.Parse(await rB.Content.ReadAsStringAsync());
            var strUrlB = docB.RootElement.GetProperty("Data").GetProperty("StrUrl").GetString()!;
            var filePathB = ResolvePhysicalPath(appDir, strUrlB);
            using (var wbB = new XLWorkbook(filePathB))
            {
                var ws = wbB.Worksheets.First();
                Assert.Equal("KV01", ws.Cell(2, 1).GetString());
                Assert.Equal("KV02", ws.Cell(3, 1).GetString());
                Assert.True(ws.Cell(4, 1).IsEmpty());
            }

            // Ca C: { OrgID: "O01", NetworkID: "9999" } -> 0 dòng; Title="Không có dữ liệu!", CheckSuccess="1", StrUrl == null
            var rC = await http.PostAsJsonAsync("/api/mst_area/export", new { OrgID = "O01", NetworkID = "9999" });
            Assert.Equal(HttpStatusCode.OK, rC.StatusCode);
            using var docC = JsonDocument.Parse(await rC.Content.ReadAsStringAsync());
            var rootC = docC.RootElement;
            Assert.True(rootC.GetProperty("Success").GetBoolean());
            var dataC = rootC.GetProperty("Data");
            Assert.Equal("Không có dữ liệu!", dataC.GetProperty("Title").GetString());
            Assert.Equal("1", dataC.GetProperty("CheckSuccess").GetString());
            Assert.True(dataC.GetProperty("StrUrl").ValueKind == JsonValueKind.Null);

            // Ca D: { AreaCode: "KV02" } -> 1 dòng (KV02)
            var rD = await http.PostAsJsonAsync("/api/mst_area/export", new { AreaCode = "KV02" });
            Assert.Equal(HttpStatusCode.OK, rD.StatusCode);
            using var docD = JsonDocument.Parse(await rD.Content.ReadAsStringAsync());
            var strUrlD = docD.RootElement.GetProperty("Data").GetProperty("StrUrl").GetString()!;
            var filePathD = ResolvePhysicalPath(appDir, strUrlD);
            using (var wbD = new XLWorkbook(filePathD))
            {
                var ws = wbD.Worksheets.First();
                Assert.Equal("KV02", ws.Cell(2, 1).GetString());
                Assert.True(ws.Cell(3, 1).IsEmpty());
            }

            // Ca E: { FlagActive: "1" } -> 2 dòng (KV01, KV03)
            var rE = await http.PostAsJsonAsync("/api/mst_area/export", new { FlagActive = "1" });
            Assert.Equal(HttpStatusCode.OK, rE.StatusCode);
            using var docE = JsonDocument.Parse(await rE.Content.ReadAsStringAsync());
            var strUrlE = docE.RootElement.GetProperty("Data").GetProperty("StrUrl").GetString()!;
            var filePathE = ResolvePhysicalPath(appDir, strUrlE);
            using (var wbE = new XLWorkbook(filePathE))
            {
                var ws = wbE.Worksheets.First();
                Assert.Equal("KV01", ws.Cell(2, 1).GetString());
                Assert.Equal("KV03", ws.Cell(3, 1).GetString());
                Assert.True(ws.Cell(4, 1).IsEmpty());
            }

            // Ca F: Phân trang { Ft_RecordStart: "1", Ft_RecordCount: "2" } -> 2 dòng (KV02, KV03)
            var rF = await http.PostAsJsonAsync("/api/mst_area/export", new { Ft_RecordStart = "1", Ft_RecordCount = "2" });
            Assert.Equal(HttpStatusCode.OK, rF.StatusCode);
            using var docF = JsonDocument.Parse(await rF.Content.ReadAsStringAsync());
            var strUrlF = docF.RootElement.GetProperty("Data").GetProperty("StrUrl").GetString()!;
            var filePathF = ResolvePhysicalPath(appDir, strUrlF);
            using (var wbF = new XLWorkbook(filePathF))
            {
                var ws = wbF.Worksheets.First();
                Assert.Equal("KV02", ws.Cell(2, 1).GetString());
                Assert.Equal("KV03", ws.Cell(3, 1).GetString());
                Assert.True(ws.Cell(4, 1).IsEmpty());
            }
        }
        finally
        {
            try { p.Kill(true); } catch { }
            http.Dispose();
            SqliteConnection.ClearAllPools();
            foreach (var f in new[] { dbPath, dbPath + "-wal", dbPath + "-shm" })
                try { if (File.Exists(f)) File.Delete(f); } catch { }
        }
    }
}
