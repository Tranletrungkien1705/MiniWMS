using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models.Port;

namespace MiniWMS.Controllers.Port;

/// <summary>
/// port 1:1 Mst_InvOutTypeController.cs — Mst_InvOutType (action Index).
/// Nguồn cổng: D:\idocNet\2020.3.Skycic.Inventory\Dev\V10\idn.Skycic.Inventory.Website\Controllers\Mst_InvOutTypeController.cs:19-93 (Index).
/// Chuỗi gọi: gate Index → WA_Mst_InvOutType_Get (MstInvOutTypeController.cs:18-89)
///           → WAS_Mst_InvOutType_Get (MasterData.cs:7297-7393)
///           → Mst_InvOutType_Get (MasterData.cs:6997-7145)
///           → Mst_InvOutType_GetX (MasterData.cs:6822-6995) → SQL.
/// 
/// ĐỐI CHIẾU NGHIỆP VỤ:
/// - Gate: GET Index(int page = 0, int recordcount = 10, string init = "init") (Mst_InvOutTypeController.cs:19).
///   Port theo chuẩn MiniWMS: POST /api/mst_invouttype/index nhận JSON body tùy chọn { Page, RecordCount, Init }.
/// - Gate truyền Ft_RecordStart = page * recordcount (:60), Ft_RecordCount = recordcount (:61),
///   Ft_WhereClause = null (:62), Rt_Cols_Mst_InvOutType = "*" (:65).
/// - SQL (MasterData.cs:6885-6901): lọc OrgID <> '0' (dòng 6896); distinct (OrgID, InvOutType);
///   sắp xếp OrgID asc, InvOutType asc; gán MyIdxSeq từ 0; cắt trang [nFilterRecordStart, nFilterRecordEnd].
/// - Kết quả: PageInfo gồm DataList, PageSize, PageIndex, ItemCount, PageCount.
///   Khi không có dòng, DataList là list rỗng [] (không null, dòng 43).
/// 
/// GAP:
/// - Không port SysAccessCheckDeny/Sys_User_CheckAuthorize/Sys_Access_CheckDenyV30 (không có UserState/session ở đích).
/// - Không port join #tbl_Mst_NNT_ViewAbility vì excerpt thiếu thân hàm — dữ liệu demo coi mọi OrgID seed là visible, trừ '0'.
/// - Init nhận nhưng không đổi dữ liệu: nguồn chỉ chọn JSON partial hay Razor view (Mst_InvOutTypeController.cs:81-85),
///   port không có Razor nên luôn trả JSON (Đ/GAP).
/// - ViewBag.StartCount (:79) chỉ là ViewBag phục vụ view Razor, không đưa vào JSON.
/// </summary>
[ApiController]
[Route("api/mst_invouttype")]
public class Mst_InvOutTypeControllerPort(AppDbContext db) : ControllerBase
{
    [HttpPost("index")]
    public async Task<IActionResult> Index(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] Mst_InvOutType_IndexReq? req)
    {
        // Nguồn Mst_InvOutTypeController.cs:19 — tham số mặc định: page = 0, recordcount = 10, init = "init"
        var page = req?.Page ?? 0;
        var recordCount = req?.RecordCount ?? 10;
        _ = req?.Init ?? "init"; // Nhận tham số Init theo nguồn, không đổi dữ liệu JSON trả về (Đ/GAP)

        // Nguồn MasterData.cs:6896 — and miotp.OrgID <> '0' (Không hiển thị Loại xuất kho OrgID = 0)
        // Áp dụng quy ước A.1: dùng !EF.Functions.Like(x.OrgID.ToLower(), "0", "\\")
        var query = db.Set<Mst_InvOutType>()
            .Where(x => !EF.Functions.Like(x.OrgID.ToLower(), "0", "\\"));

        // Nguồn MasterData.cs:6898-6900 — order by miotp.OrgID asc, miotp.InvOutType asc
        // Bảng Mst_InvOutType có PK (OrgID, InvOutType) nên distinct trùng với chính các dòng của bảng
        var ordered = query.OrderBy(x => x.OrgID).ThenBy(x => x.InvOutType);

        // Nguồn MasterData.cs:6904 — select Count(0) MyCount from #tbl_Mst_InvOutType_Filter_Draft
        var itemCount = await ordered.CountAsync();

        // Nguồn Mst_InvOutTypeController.cs:72 — pageCount = (itemCount % recordcount == 0) ? (itemCount / recordcount) : (itemCount / recordcount + 1);
        var pageCount = recordCount <= 0
            ? 0
            : ((itemCount % recordCount == 0) ? (itemCount / recordCount) : (itemCount / recordCount + 1));

        // Nguồn Mst_InvOutTypeController.cs:60, MasterData.cs:6861-6862 — nFilterRecordStart = page * recordcount
        var recordStart = (long)page * recordCount;
        var dataList = new List<Mst_InvOutType_Item>();

        // Phân trang Skip/Take chống tràn int (bài học A.12, MasterData.cs:6910-6915)
        if (recordCount > 0 && recordStart >= 0 && recordStart < itemCount)
        {
            var pagedRows = await ordered
                .Skip((int)Math.Min(recordStart, int.MaxValue))
                .Take((int)Math.Min(recordCount, int.MaxValue))
                .ToListAsync();

            for (var i = 0; i < pagedRows.Count; i++)
            {
                var r = pagedRows[i];
                // Nguồn MasterData.cs:6888, 6934-6935 — identity(bigint, 0, 1) MyIdxSeq, miotp.*
                dataList.Add(new Mst_InvOutType_Item
                {
                    MyIdxSeq = recordStart + i,
                    OrgID = r.OrgID,
                    InvOutType = r.InvOutType,
                    NetworkID = r.NetworkID,
                    InvOutTypeName = r.InvOutTypeName,
                    FlagActive = r.FlagActive,
                    FlagStatistic = r.FlagStatistic,
                    LogLUDTimeUTC = r.LogLUDTimeUTC,
                    LogLUBy = r.LogLUBy,
                });
            }
        }

        // Nguồn Mst_InvOutTypeController.cs:41-44, 75-78 — PageInfo gồm DataList, PageSize, PageIndex, ItemCount, PageCount
        return PortResult.Success(new
        {
            DataList = dataList,
            PageSize = recordCount,
            PageIndex = page,
            ItemCount = itemCount,
            PageCount = pageCount,
        });
    }
}

/// <summary>
/// DTO đầu vào cho action Index. Nguồn Mst_InvOutTypeController.cs:19.
/// </summary>
public class Mst_InvOutType_IndexReq
{
    public int Page { get; set; } = 0;
    public int RecordCount { get; set; } = 10;
    public string Init { get; set; } = "init";
}

/// <summary>
/// DTO từng dòng kết quả trả về trong DataList. Nguồn MasterData.cs:6934-6935 (MyIdxSeq, miotp.*).
/// </summary>
public class Mst_InvOutType_Item
{
    public long MyIdxSeq { get; set; }
    public string OrgID { get; set; } = "";
    public string InvOutType { get; set; } = "";
    public string? NetworkID { get; set; }
    public string? InvOutTypeName { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagStatistic { get; set; }
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Helper PortResult nội bộ file để giữ tính cô lập, không sửa file dùng chung Data/PortResult.cs.
/// </summary>
file static class PortResult
{
    public static OkObjectResult Success(object value) => new(value);
    public static BadRequestObjectResult Fail(string errorCode, params object?[] paramCouples) =>
        MiniWMS.Data.PortResult.Fail(errorCode, paramCouples);
}
