using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 8 FULL 1:1 ROUND-TRIP (11 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave8ApiController(IWave8Service w8) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    // ── 1 & 2. LoadMst_GovTaxID & LoadMst_GovTaxIDInSolution ──

    [HttpGet("load-data/gov-tax-id")]
    public async Task<IActionResult> GetGovTaxIds([FromQuery] string? districtCode, [FromQuery] string? provinceCode, [FromQuery] string? keyword, [FromQuery] bool onlyActive = false)
    {
        var items = await w8.ListGovTaxIdsAsync(districtCode, provinceCode, keyword, onlyActive);
        return Ok(new { count = items.Count, items = items.Select(MapGovTaxId) });
    }

    [HttpGet("admin-base/gov-tax-id-in-solution")]
    public async Task<IActionResult> GetGovTaxIdsInSolution([FromQuery] string? districtCode, [FromQuery] string? provinceCode, [FromQuery] string? keyword)
    {
        var items = await w8.ListGovTaxIdsAsync(districtCode, provinceCode, keyword, onlyActive: true);
        return Ok(new { count = items.Count, items = items.Select(MapGovTaxId) });
    }

    [HttpGet("load-data/gov-tax-id/{govTaxId}")]
    public async Task<IActionResult> GetGovTaxId(string govTaxId)
    {
        var item = await w8.GetGovTaxIdAsync(govTaxId);
        return item == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_GovTaxID_CheckDB_GovTaxIDNotFound", error = "Không tìm thấy cơ quan thuế." })
            : Ok(MapGovTaxId(item));
    }

    [HttpPost("load-data/gov-tax-id")]
    public async Task<IActionResult> CreateGovTaxId([FromBody] GovTaxIdInput req)
    {
        try
        {
            var saved = await w8.SaveGovTaxIdAsync(req, isNew: true, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapGovTaxId(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("load-data/gov-tax-id/{govTaxId}")]
    public async Task<IActionResult> UpdateGovTaxId(string govTaxId, [FromBody] GovTaxIdInput req)
    {
        try
        {
            req.GovTaxId = govTaxId;
            var saved = await w8.SaveGovTaxIdAsync(req, isNew: false, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapGovTaxId(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 3. LoadMst_NNT ──

    [HttpGet("load-data/nnt")]
    public async Task<IActionResult> GetNntDropdown([FromQuery] string? networkId, [FromQuery] string? keyword, [FromQuery] bool onlyActive = false)
    {
        var items = await w8.ListNntsForDropdownAsync(networkId, keyword, onlyActive);
        return Ok(new
        {
            count = items.Count,
            items = items.Select(n => new
            {
                n.Id, n.Mst, n.OrgIdRef, n.NntFullName, n.NetworkId, n.MstParent,
                n.MstBuCode, n.MstBuPattern, n.MstLevel, n.ProvinceCode, n.DistrictCode,
                n.DlCode, n.NntAddress, n.NntMobile, n.NntPhone, n.NntFax,
                n.PresentBy, n.BusinessRegNo, n.NntPosition, n.PresentIdNo, n.PresentIdType, n.GovTaxId,
                n.ContactName, n.ContactPhone, n.ContactEmail, n.Website,
                n.CaNumber, n.CaOrg, n.CaEffStart, n.CaEffEnd, n.PackageCode, n.CreatedDate, n.CreateBy,
                n.AccNo, n.AccHolder, n.BankName,
                n.BizType, n.BizFieldCode, n.BizSizeCode, n.DealerType, n.RegisterStatus,
                n.TctStatus, n.FlagActive, n.Remark, n.DepartmentCode, n.DepartmentName, n.AreaCode,
                n.LogLuAt, n.LogLuBy
            })
        });
    }

    // ── 4. LoadMst_PhuTung_SerPack ──

    [HttpGet("load-data/phu-tung-ser-pack")]
    public async Task<IActionResult> GetPhuTungSerPack([FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var res = await w8.SearchPhuTungSerPackPagedAsync(keyword, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, items = res.Items });
    }

    // ── 5. LoadMst_Province & Mst_District ──

    [HttpGet("load-data/provinces")]
    public async Task<IActionResult> GetProvinces([FromQuery] string? keyword, [FromQuery] bool onlyActive = false)
    {
        var items = await w8.ListProvincesAsync(keyword, onlyActive);
        return Ok(new { count = items.Count, items = items.Select(MapProvince) });
    }

    [HttpGet("load-data/provinces/{provinceCode}")]
    public async Task<IActionResult> GetProvince(string provinceCode)
    {
        var p = await w8.GetProvinceAsync(provinceCode);
        return p == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound", error = "Không tìm thấy tỉnh/thành phố." })
            : Ok(MapProvince(p));
    }

    [HttpPost("load-data/provinces")]
    public async Task<IActionResult> CreateProvince([FromBody] ProvinceInput req)
    {
        try
        {
            var saved = await w8.SaveProvinceAsync(req, isNew: true, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapProvince(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("load-data/provinces/{provinceCode}")]
    public async Task<IActionResult> UpdateProvince(string provinceCode, [FromBody] ProvinceInput req)
    {
        try
        {
            req.ProvinceCode = provinceCode;
            var saved = await w8.SaveProvinceAsync(req, isNew: false, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapProvince(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("load-data/districts")]
    public async Task<IActionResult> GetDistricts([FromQuery] string? provinceCode, [FromQuery] string? keyword, [FromQuery] bool onlyActive = false)
    {
        var items = await w8.ListDistrictsAsync(provinceCode, keyword, onlyActive);
        return Ok(new
        {
            count = items.Count,
            items = items.Select(d => new { d.Id, d.DistrictCode, d.ProvinceCode, d.DistrictName, d.FlagActive, d.LogLuAt, d.LogLuBy })
        });
    }

    [HttpGet("load-data/districts/{districtCode}")]
    public async Task<IActionResult> GetDistrict(string districtCode)
    {
        var d = await w8.GetDistrictAsync(districtCode);
        return d == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_District_CheckDB_DistrictNotFound", error = "Không tìm thấy quận/huyện." })
            : Ok(new { d.Id, d.DistrictCode, d.ProvinceCode, d.DistrictName, d.FlagActive, d.LogLuAt, d.LogLuBy });
    }

    [HttpPost("load-data/districts")]
    public async Task<IActionResult> CreateDistrict([FromBody] DistrictInput req)
    {
        try
        {
            var saved = await w8.SaveDistrictAsync(req, isNew: true, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = new { saved.Id, saved.DistrictCode, saved.ProvinceCode, saved.DistrictName, saved.FlagActive, saved.LogLuAt, saved.LogLuBy } });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("load-data/districts/{districtCode}")]
    public async Task<IActionResult> UpdateDistrict(string districtCode, [FromBody] DistrictInput req)
    {
        try
        {
            req.DistrictCode = districtCode;
            var saved = await w8.SaveDistrictAsync(req, isNew: false, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = new { saved.Id, saved.DistrictCode, saved.ProvinceCode, saved.DistrictName, saved.FlagActive, saved.LogLuAt, saved.LogLuBy } });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 6. LoadMst_Ward (FK Province & District) ──

    [HttpGet("load-data/wards")]
    public async Task<IActionResult> GetWards([FromQuery] string? provinceCode, [FromQuery] string? districtCode, [FromQuery] string? keyword, [FromQuery] bool onlyActive = false)
    {
        var items = await w8.ListWardsAsync(provinceCode, districtCode, keyword, onlyActive);
        return Ok(new { count = items.Count, items = items.Select(MapWard) });
    }

    [HttpGet("load-data/wards/{wardCode}")]
    public async Task<IActionResult> GetWard(string wardCode)
    {
        var w = await w8.GetWardAsync(wardCode);
        return w == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Ward_CheckDB_WardNotFound", error = "Không tìm thấy phường/xã." })
            : Ok(MapWard(w));
    }

    [HttpPost("load-data/wards")]
    public async Task<IActionResult> CreateWard([FromBody] WardInput req)
    {
        try
        {
            var saved = await w8.SaveWardAsync(req, isNew: true, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapWard(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("load-data/wards/{wardCode}")]
    public async Task<IActionResult> UpdateWard(string wardCode, [FromBody] WardInput req)
    {
        try
        {
            req.WardCode = wardCode;
            var saved = await w8.SaveWardAsync(req, isNew: false, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapWard(saved) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 7. InvF_InventoryCusReturn/LoadProduct ──

    [HttpGet("inv-cus-return/load-product")]
    public async Task<IActionResult> LoadCusReturnProducts([FromQuery] int? cusReturnId, [FromQuery] string? keyword)
    {
        var (doc, rows, _) = await w8.LoadCusReturnProductsAsync(cusReturnId, keyword);
        return Ok(new
        {
            docId = doc?.Id,
            docCode = doc?.Code,
            status = doc?.Status.ToString(),
            count = rows.Count,
            items = rows.Select(r => new
            {
                r.LineId, r.ProductId, r.ProductCodeRoot, r.ProductCodeUser, r.ProductName, r.ProductCodeBase,
                r.UnitCode, r.Qty, r.InvCodeInActual, r.UpCusReturn, r.UpCusReturnDesc, r.VatRate,
                r.ValCusReturnAfterDesc, r.FlagLot, r.FlagSerial, r.FlagCombo, r.Remark
            })
        });
    }

    [HttpPost("inv-cus-return/{cusReturnId:int}/load-product")]
    public async Task<IActionResult> SaveCusReturnProducts(int cusReturnId, [FromBody] List<CusReturnLoadProductInput> lines)
    {
        try
        {
            var rows = await w8.SaveCusReturnLoadedProductsAsync(cusReturnId, lines, Actor());
            return Ok(new
            {
                ok = true,
                count = rows.Count,
                items = rows.Select(r => new
                {
                    r.LineId, r.ProductId, r.ProductCodeRoot, r.ProductCodeUser, r.ProductName,
                    r.UnitCode, r.Qty, r.InvCodeInActual, r.UpCusReturn, r.UpCusReturnDesc, r.VatRate,
                    r.ValCusReturnAfterDesc, r.FlagLot, r.FlagSerial, r.FlagCombo, r.Remark
                })
            });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 8. InvF_InventoryIn/LoadQRCode ──

    [HttpGet("inv-in/{docId:int}/load-qr-code")]
    public async Task<IActionResult> GetInvInQrCodes(int docId, [FromQuery] string? keyword)
    {
        var (doc, rows) = await w8.LoadInvInQrCodesAsync(docId, keyword);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryIn_SaveX_InvalidIF_InvInNo", error = "Không tìm thấy phiếu nhập kho." });
        return Ok(new
        {
            docId = doc.Id,
            docCode = doc.Code,
            status = doc.SkycicStatus,
            count = rows.Count,
            items = rows.Select(MapQr)
        });
    }

    public sealed class BatchLoadQrApiRequest
    {
        public int? DefaultProductId { get; set; }
        public string? RawText { get; set; }
        public List<LoadQrCodeRowInput>? Rows { get; set; }
    }

    [HttpPost("inv-in/{docId:int}/load-qr-code")]
    public async Task<IActionResult> PostInvInQrCodes(int docId, [FromBody] BatchLoadQrApiRequest req)
    {
        try
        {
            var added = await w8.BatchLoadQrCodesAsync(docId, req.DefaultProductId, req.RawText, req.Rows, Actor());
            return Ok(new { ok = true, count = added.Count, items = added.Select(MapQr) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 9 & 10. Sys_Group/GetSysObject & GetSysUser ──

    [HttpGet("sys-group/objects")]
    public async Task<IActionResult> GetSysGroupObjects([FromQuery] string groupCode, [FromQuery] string? keyword)
    {
        var (group, objs, assigned, _) = await w8.GetSysGroupObjectsAsync(groupCode, keyword);
        if (group == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", error = "Không tìm thấy nhóm người dùng." });
        return Ok(new
        {
            groupCode = group.GroupCode,
            groupName = group.GroupName,
            assignedCodes = assigned.OrderBy(x => x).ToList(),
            count = objs.Count,
            items = objs.Select(o => new
            {
                o.ObjectCode, o.ObjectName, o.ServiceCode, o.ObjectType, o.FlagExecModal, o.FlagActive,
                o.FunctionCodesCsv, checkedInGroup = assigned.Contains(o.ObjectCode)
            })
        });
    }

    public sealed class SaveGroupObjectsApiRequest
    {
        public string GroupCode { get; set; } = "";
        public List<string>? SelectedCodes { get; set; }
        public List<string>? VisibleCodes { get; set; }
        public bool Scoped { get; set; }
    }

    [HttpPost("sys-group/save-objects")]
    public async Task<IActionResult> SaveSysGroupObjects([FromBody] SaveGroupObjectsApiRequest req)
    {
        try
        {
            var (total, funcs) = await w8.SaveSysGroupObjectsAsync(req.GroupCode, req.SelectedCodes ?? [], req.VisibleCodes, req.Scoped, Actor());
            return Ok(new { ok = true, groupCode = req.GroupCode, totalAssigned = total, recomputedFuncCount = funcs });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpGet("sys-group/users")]
    public async Task<IActionResult> GetSysGroupUsers([FromQuery] string groupCode, [FromQuery] string? keyword)
    {
        var (group, users, assigned, _) = await w8.GetSysGroupUsersAsync(groupCode, keyword);
        if (group == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.Sys_Group_CheckDB_GroupCodeNotFound", error = "Không tìm thấy nhóm người dùng." });
        return Ok(new
        {
            groupCode = group.GroupCode,
            groupName = group.GroupName,
            assignedUserCodes = assigned.OrderBy(x => x).ToList(),
            count = users.Count,
            items = users.Select(u => new
            {
                u.UserCode, u.UserName, u.EMail, u.PhoneNo, u.DepartmentCode, u.Position,
                u.FlagActive, checkedInGroup = assigned.Contains(u.UserCode)
            })
        });
    }

    public sealed class SaveGroupUsersApiRequest
    {
        public string GroupCode { get; set; } = "";
        public List<string>? SelectedUserCodes { get; set; }
        public List<string>? VisibleCodes { get; set; }
        public bool Scoped { get; set; }
    }

    [HttpPost("sys-group/save-users")]
    public async Task<IActionResult> SaveSysGroupUsers([FromBody] SaveGroupUsersApiRequest req)
    {
        try
        {
            var total = await w8.SaveSysGroupUsersAsync(req.GroupCode, req.SelectedUserCodes ?? [], req.VisibleCodes, req.Scoped, Actor());
            return Ok(new { ok = true, groupCode = req.GroupCode, totalAssigned = total });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 11. Mst_UserMapInventory/GetUserMapInventory ──

    [HttpGet("user-map-inventory")]
    public async Task<IActionResult> GetUserMapInventory([FromQuery] string invCode, [FromQuery] string? keyword)
    {
        var (wh, users, mappings, _) = await w8.GetUserMapInventoryAsync(invCode, keyword);
        if (wh == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.Mst_UserMapInventory_Get", error = "Không tìm thấy kho." });
        var mapByUser = mappings.ToDictionary(m => m.UserCode, StringComparer.OrdinalIgnoreCase);
        return Ok(new
        {
            invCode = wh.Code,
            invName = wh.Name,
            mappedCount = mappings.Count,
            items = users.Select(u => new
            {
                u.UserCode, u.UserName, u.OrgIdRef,
                mapped = mapByUser.ContainsKey(u.UserCode),
                remark = mapByUser.TryGetValue(u.UserCode, out var m) ? m.Remark : null
            })
        });
    }

    public sealed class SaveUserMapInvApiRequest
    {
        public string InvCode { get; set; } = "";
        public List<UserMapInvSaveRow>? SelectedUsers { get; set; }
        public List<string>? VisibleCodes { get; set; }
        public bool Scoped { get; set; }
    }

    [HttpPost("user-map-inventory/save")]
    public async Task<IActionResult> SaveUserMapInventory([FromBody] SaveUserMapInvApiRequest req)
    {
        try
        {
            var total = await w8.SaveUserMapInventoryAsync(req.InvCode, req.SelectedUsers ?? [], req.VisibleCodes, req.Scoped, Actor());
            return Ok(new { ok = true, invCode = req.InvCode, totalMapped = total });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── Mappers ──

    private static object MapGovTaxId(MstGovTaxId x) => new
    {
        x.Id, x.GovTaxId, x.NetworkId, x.GovTaxIdParent, x.GovTaxIdBuCode, x.GovTaxIdBuPattern,
        x.ProvinceCode, x.DistrictCode, x.GovTaxIdLevel, x.GovTaxName, x.Level,
        x.Address, x.ContactEmail, x.ContactPhone, x.FlagActive, x.LogLuAt, x.LogLuBy
    };

    private static object MapProvince(MstProvince x) => new
    {
        x.Id, x.ProvinceCode, x.ProvinceName, x.FlagActive, x.LogLuAt, x.LogLuBy
    };

    private static object MapWard(MstWard x) => new
    {
        x.Id, x.WardCode, x.NetworkId, x.ProvinceCode, x.DistrictCode, x.WardName, x.FlagActive, x.LogLuAt, x.LogLuBy
    };

    private static object MapQr(InvInQr x) => new
    {
        x.Id, x.DocId, x.ProductId,
        productCode = x.Product?.Code,
        productCodeUser = x.Product?.ProductCodeUser ?? x.Product?.Code,
        productName = x.Product?.Name,
        x.QrCode, x.NetworkId, x.BoxNo, x.CanNo, x.ProductLotNo, x.ShiftInCode, x.UserKcs, x.LogLuAt, x.LogLuBy
    };
}
