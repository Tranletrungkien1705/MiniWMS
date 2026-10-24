using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models.Port;

namespace MiniWMS.Controllers.Port;

/// <summary>
/// Port 1:1 Mst_AreaController.Export (Mst_AreaController.cs:130-196)
/// Chuỗi gọi: Mst_AreaController.Export -> WA_Mst_Area_Get -> Customer.WAS_Mst_Area_Get -> Mst_Area_Get -> Mst_Area_GetX.
/// </summary>
[ApiController]
[Route("api/mst_area")]
public class Mst_AreaControllerPort(AppDbContext db, IWebHostEnvironment? env = null) : ControllerBase
{
    // Từ điển cột xuất Excel: Mst_AreaController.cs:198-209 GetImportDicColums()
    private static readonly Dictionary<string, string> ExportDicColums = new()
    {
        { "AreaCode", "Mã khu vực" },
        { "AreaName", "Tên khu vực" },
        { "AreaDesc", "Mô tả" },
        { "AreaCodeParent", "Mã khu vực cha" },
        { "FlagActive", "Trạng thái" }
    };

    [HttpPost("export")]
    public async Task<IActionResult> Export([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] Mst_Area_ExportReq? req = null)
    {
        // Nguồn Mst_AreaController.cs:161-162: Ft_RecordStart, Ft_RecordCount từ BaseController.
        // Mặc định "0" và "2147483647" để xuất toàn bộ danh sách (khai GAP do nguồn chưa xác minh giá trị mặc định của BaseController).
        var ftRecordStart = req?.Ft_RecordStart ?? "0";
        var ftRecordCount = req?.Ft_RecordCount ?? "2147483647";

        long recordStart = 0;
        if (!long.TryParse(ftRecordStart, out recordStart)) recordStart = 0;
        long recordCount = int.MaxValue;
        if (!long.TryParse(ftRecordCount, out recordCount)) recordCount = int.MaxValue;

        var q = db.Set<Mst_Area>().AsNoTracking();

        // strWhereClause_Mst_Area (Mst_AreaController.cs:660-683) áp dụng toán tử "=" cho OrgID, NetworkID, FlagActive, AreaCode.
        // Nguồn dùng CUtils.StrValue (không Trim/ToUpper) => không áp StdParam/StdFlag, dùng EF.Functions.Like PortQuery.Equal.
        if (!string.IsNullOrEmpty(req?.OrgID))
        {
            var orgId = req.OrgID;
            q = q.Where(x => EF.Functions.Like((x.OrgID ?? "").ToLower(), PortQuery.Equal(orgId), PortQuery.Esc));
        }

        if (!string.IsNullOrEmpty(req?.NetworkID))
        {
            var networkId = req.NetworkID;
            q = q.Where(x => EF.Functions.Like((x.NetworkID ?? "").ToLower(), PortQuery.Equal(networkId), PortQuery.Esc));
        }

        if (!string.IsNullOrEmpty(req?.FlagActive))
        {
            var flagActive = req.FlagActive;
            q = q.Where(x => EF.Functions.Like((x.FlagActive ?? "").ToLower(), PortQuery.Equal(flagActive), PortQuery.Esc));
        }

        if (!string.IsNullOrEmpty(req?.AreaCode))
        {
            var areaCode = req.AreaCode;
            q = q.Where(x => EF.Functions.Like((x.AreaCode ?? "").ToLower(), PortQuery.Equal(areaCode), PortQuery.Esc));
        }

        // Sắp xếp: mo.OrgID asc (Customer.cs:6218) và t.MyIdxSeq asc (Customer.cs:6258) => OrderBy OrgID asc, AreaCode asc.
        var ordered = q.OrderBy(x => x.OrgID).ThenBy(x => x.AreaCode);

        // Phân trang inclusive: nFilterRecordEnd = nFilterRecordStart + nFilterRecordCount - 1 (Customer.cs:6189-6190).
        var list = (recordCount <= 0 || recordStart < 0)
            ? new List<Mst_Area>()
            : await ordered.Skip((int)Math.Min(recordStart, int.MaxValue))
                           .Take((int)Math.Min(recordCount, int.MaxValue))
                           .ToListAsync();

        // Nguồn Mst_AreaController.cs:183-186: nếu Lst_Mst_Area rỗng => "Không có dữ liệu!", không tạo file, không strUrl.
        if (list.Count == 0)
        {
            return Ok(new
            {
                Success = true,
                Title = "Không có dữ liệu!",
                CheckSuccess = "1",
                StrUrl = (string?)null,
                Data = new
                {
                    Title = "Không có dữ liệu!",
                    CheckSuccess = "1",
                    StrUrl = (string?)null
                }
            });
        }

        // Nguồn Mst_AreaController.cs:171-182: nếu có dữ liệu => sinh Excel 5 cột theo GetImportDicColums.
        var webRoot = env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var (filePath, virtualPath) = PortExcel.GenExcelExportFilePath(webRoot, nameof(Mst_Area));
        PortExcel.ExportToExcelFromList(list, ExportDicColums, filePath, nameof(Mst_Area));

        return Ok(new
        {
            Success = true,
            Title = "Đã xuất excel thành công!",
            CheckSuccess = "1",
            StrUrl = virtualPath,
            Data = new
            {
                Title = "Đã xuất excel thành công!",
                CheckSuccess = "1",
                StrUrl = virtualPath
            }
        });
    }
}

/// <summary>
/// DTO tham số cho Mst_AreaControllerPort.Export.
/// Các trường tương ứng với strWhereClause_Mst_Area và phân trang BaseController.
/// </summary>
public class Mst_Area_ExportReq
{
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? FlagActive { get; set; }
    public string? AreaCode { get; set; }
    public string? Ft_RecordStart { get; set; }
    public string? Ft_RecordCount { get; set; }
}
