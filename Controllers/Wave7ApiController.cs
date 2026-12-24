using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 7 FULL 1:1 ROUND-TRIP (12 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave7ApiController(IWave7Service w7) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // ── 1, 5, 6. Register: BuyPackage / CreateNetwork / CreateNetworkNoCreateOrg ──

    [HttpGet("register/packages")]
    public async Task<IActionResult> GetPackages()
    {
        var list = await w7.ListPackagesAsync(onlyActive: true);
        return Ok(new { count = list.Count, items = list.Select(p => new { p.Id, p.PackageCode, p.Name, p.LicenseType, p.Subscription, p.Price, p.Description, p.FlagActive, p.IsDiscountable }) });
    }

    [HttpGet("register/discount")]
    public async Task<IActionResult> CheckDiscount([FromQuery] string discountCode, [FromQuery] string? dealerCode, [FromQuery] decimal amount = 0m)
    {
        var r = await w7.CheckDiscountCodeAsync(discountCode, dealerCode, amount);
        return r.Ok ? Ok(r) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpGet("register/orders")]
    public async Task<IActionResult> ListOrders([FromQuery] string? mst)
    {
        var list = await w7.ListLicOrdersAsync(mst);
        return Ok(new { count = list.Count, items = list.Select(MapOrder) });
    }

    [HttpGet("register/orders/{orderCode}")]
    public async Task<IActionResult> GetOrder(string orderCode)
    {
        var ord = await w7.GetLicOrderAsync(orderCode);
        return ord == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_NNT_Calc_InvalidInosCreateOrder", error = "Không tìm thấy đơn hàng." })
            : Ok(MapOrder(ord));
    }

    [HttpPost("register/buy-package")]
    public async Task<IActionResult> BuyPackage([FromBody] CreateLicOrderInput req)
    {
        try
        {
            req.OrderType ??= "BUY";
            var ord = await w7.CreateLicOrderAsync(req, createOrg: false, Actor());
            return Ok(new { ok = true, data = MapOrder(ord) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("register/create-network")]
    public async Task<IActionResult> CreateNetwork([FromBody] CreateLicOrderInput req)
    {
        try
        {
            var ord = await w7.CreateLicOrderAsync(req, createOrg: true, Actor());
            return Ok(new { ok = true, data = MapOrder(ord) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("register/create-network-no-org")]
    public async Task<IActionResult> CreateNetworkNoOrg([FromBody] CreateLicOrderInput req)
    {
        try
        {
            var ord = await w7.CreateLicOrderAsync(req, createOrg: false, Actor());
            return Ok(new { ok = true, data = MapOrder(ord) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("register/orders/{orderCode}")]
    public async Task<IActionResult> UpdateOrder(string orderCode, [FromBody] UpdateLicOrderInput req)
    {
        try
        {
            var ord = await w7.UpdateLicOrderAsync(orderCode, req, Actor());
            return Ok(new { ok = true, data = MapOrder(ord) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 2. Sys_User/ChangePassword ──

    [HttpGet("sys-users")]
    public async Task<IActionResult> ListSysUsers()
    {
        var list = await w7.ListUsersAsync();
        return Ok(new
        {
            count = list.Count,
            items = list.Select(u => new { u.Id, u.UserCode, u.UserName, u.EMail, u.PhoneNo, u.Mst, u.NetworkID, u.Position, u.FlagActive, u.FlagNNTAdmin })
        });
    }

    [HttpPost("sys-users/change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordInput req)
    {
        if (LoginThrottle.IsLocked(HttpContext, req.UserCode)) return StatusCode(429, LoginThrottle.LockedBody);
        var r = await w7.ChangePasswordAsync(req, Actor());
        if (!r.Ok) LoginThrottle.Fail(HttpContext, req.UserCode);
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 3 & 4. Home/Contact & Account/Create (Mst_NNT) ──

    [HttpGet("nnts")]
    public async Task<IActionResult> SearchNnts([FromQuery] string? q, [FromQuery] bool onlyActive = false)
    {
        var list = await w7.SearchNntsAsync(q, onlyActive);
        return Ok(new { count = list.Count, items = list.Select(MapNnt) });
    }

    [HttpGet("nnts/{mst}")]
    public async Task<IActionResult> GetNnt(string mst)
    {
        var n = await w7.GetNntByMstAsync(mst);
        return n == null
            ? NotFound(new { ok = false, errCode = "ErridnInventory.Mst_NNT_CheckDB_NNTNotFound", error = "Không tìm thấy đơn vị." })
            : Ok(MapNnt(n));
    }

    [HttpPut("nnts/{mst}")]
    public async Task<IActionResult> UpdateNnt(string mst, [FromBody] NntUpdateInput req)
    {
        try
        {
            var n = await w7.UpdateNntAsync(mst, req, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapNnt(n) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("account/register")]
    public async Task<IActionResult> RegisterAccount([FromBody] AccountRegisterInput req)
    {
        try
        {
            var (nnt, user) = await w7.RegisterAccountAsync(req, Actor());
            return Ok(new
            {
                ok = true,
                nnt = MapNnt(nnt),
                user = new { user.Id, user.UserCode, user.UserName, user.EMail, user.PhoneNo, user.Mst, user.NetworkID, user.FlagActive }
            });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    // ── 7 & 9. ModalCommon/Customer & InvF_InventoryCusReturn/ShowPopupCustomer ──

    [HttpGet("modal-common/customers")]
    public async Task<IActionResult> SearchModalCustomers([FromQuery] PopupCustomerFilter filter)
    {
        var res = await w7.SearchPopupCustomersAsync(filter);
        return Ok(new
        {
            res.TotalCount, res.Page, res.PageSize, res.PageCount,
            items = res.Items.Select(c => new
            {
                c.Id, c.CustomerCode, c.CustomerCodeSys, c.CustomerName, c.CustomerAddress,
                c.ContactName, c.CustomerPhoneNo, c.CustomerMobilePhone, c.CustomerEmail, c.CustomerType, c.FlagActive
            })
        });
    }

    [HttpPost("inv-cus-return/{id:int}/attach-customer")]
    public async Task<IActionResult> AttachCustomerToCusReturn(int id, [FromBody] AttachCustomerReq req)
    {
        var r = await w7.AttachCustomerToCusReturnAsync(id, req.CustomerCode ?? "", Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 8. InvF_InventoryInFG/Detail ──

    [HttpGet("inv-in-fg/search")]
    public async Task<IActionResult> SearchInFg([FromQuery] InFgSearchFilter filter)
    {
        var res = await w7.SearchInFgsPagedAsync(filter);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, res.PageCount, items = res.Items.Select(MapInFg) });
    }

    [HttpGet("inv-in-fg/{id:int}")]
    public async Task<IActionResult> GetInFg(int id)
    {
        var fg = await w7.GetInFgAsync(id);
        return fg == null
            ? NotFound(new { ok = false, errCode = "ErroriNOSInBrand.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound", error = "Không tìm thấy phiếu nhập kho thành phẩm." })
            : Ok(MapInFg(fg));
    }

    [HttpPost("inv-in-fg")]
    public async Task<IActionResult> CreateInFg([FromBody] InFgSaveInput req)
    {
        try
        {
            var fg = await w7.SaveInFgAsync(0, req, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapInFg(fg) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPut("inv-in-fg/{id:int}")]
    public async Task<IActionResult> UpdateInFg(int id, [FromBody] InFgSaveInput req)
    {
        try
        {
            var fg = await w7.SaveInFgAsync(id, req, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapInFg(fg) });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, errCode = ex.ErrCode, error = ex.Message }); }
    }

    [HttpPost("inv-in-fg/{id:int}/approve")]
    public async Task<IActionResult> ApproveInFg(int id)
    {
        var r = await w7.ApproveInFgAsync(id, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 10 & 11. InvF_InventoryIn / InvF_InventoryOut UpdMultiBusinessGroupCode ──

    [HttpGet("business-groups")]
    public async Task<IActionResult> GetBusinessGroups([FromQuery] string? businessType = "DV")
    {
        var list = await w7.ListBusinessGroupsAsync(businessType);
        return Ok(new { count = list.Count, items = list.Select(g => new { g.Id, g.BusinessType, g.BusinessGroupCode, g.BusinessGroupName, g.FlagActive }) });
    }

    [HttpPost("inv-in/upd-multi-business-group")]
    public async Task<IActionResult> UpdMultiInvInBg([FromBody] List<UpdBusinessGroupItemInput> items)
    {
        var r = await w7.UpdMultiBusinessGroupAsync(DocType.In, items, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    [HttpPost("inv-out/upd-multi-business-group")]
    public async Task<IActionResult> UpdMultiInvOutBg([FromBody] List<UpdBusinessGroupItemInput> items)
    {
        var r = await w7.UpdMultiBusinessGroupAsync(DocType.Out, items, Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    // ── 12. InvF_MoveOrd/ShowPopupInvInOut ──

    [HttpGet("inv-move-ord/popup-inv-in-out")]
    public async Task<IActionResult> GetMoveOrdInvInOut([FromQuery] string productCode, [FromQuery] string? buPatternOut, [FromQuery] string? buPatternIn)
        => Ok(await w7.GetMoveOrdInvInOutPopupAsync(productCode, buPatternOut, buPatternIn));

    [HttpPost("inv-move-ord/{id:int}/apply-inv-in-out")]
    public async Task<IActionResult> ApplyMoveOrdInvInOut(int id, [FromBody] ApplyMoveOrdInvInOutReq req)
    {
        var r = await w7.ApplyMoveOrdInvInOutAsync(id, req.ProductCode ?? "", req.Rows ?? [], Actor());
        return r.Ok ? Ok(new { ok = true, msg = r.Msg }) : BadRequest(new { ok = false, errCode = r.ErrCode, error = r.Msg });
    }

    private static object MapOrder(InosLicOrder o) => new
    {
        o.Id, o.OrderCode, o.OrgIdRef, o.Mst, o.NetworkId, o.CreateOrg, o.InosNetwork,
        o.DiscountCode, o.DiscountAmount, o.TotalCost, o.PaymentCode, o.PaymentMethod,
        o.PaymentStatusDesc, o.Status, o.CreateDTime, o.ApproveDTime, o.CreateUserId, o.Remark,
        details = o.Details.Select(d => new { d.Id, d.LicId, d.PackageId, d.PackageName, d.Qty, d.UnitPrice, d.OrderType })
    };

    private static object MapNnt(MstNnt n) => new
    {
        n.Id, n.Mst, n.OrgIdRef, n.NntFullName, n.NetworkId, n.MstParent, n.ProvinceCode, n.DistrictCode,
        n.DlCode, n.NntAddress, n.NntMobile, n.NntPhone, n.NntFax, n.PresentBy, n.NntPosition,
        n.GovTaxId, n.ContactName, n.ContactPhone, n.ContactEmail, n.Website, n.BizType, n.BizFieldCode,
        n.BizSizeCode, n.PackageCode, n.RegisterStatus, n.FlagActive, n.Remark, n.CreatedDate
    };

    private static object MapInFg(InvInFg fg) => new
    {
        fg.Id, ifInvInFgNo = fg.Code, fg.FormInType, fg.InvInType, fg.DlCode, fg.Mst, fg.InvCode,
        fg.WarehouseId, fg.PmType, status = fg.SkycicStatus, fg.Remark, fg.CreatedAt, fg.CreatedBy,
        fg.ApprovedAt, fg.ApprovedBy,
        lines = fg.Lines.Select(l => new { l.Id, l.ProductId, l.PartCode, l.PartName, l.Qty, l.ProductionDate, l.StatusDtl }),
        serials = fg.Serials.Select(s => new { s.Id, s.ProductId, s.PartCode, s.SerialNo, s.Status })
    };
}

public sealed record AttachCustomerReq(string? CustomerCode);
public sealed record ApplyMoveOrdInvInOutReq(string? ProductCode, List<MoveOrdInvInOutRowInput>? Rows);
