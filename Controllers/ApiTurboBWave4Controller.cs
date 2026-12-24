using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 4 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiTurboBWave4Controller(ITurboBWave4Service w4) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";
    private IEnumerable<KeyValuePair<string, string?>> VnPayQuery()
        => Request.Query.Select(q => KeyValuePair.Create(q.Key, (string?)q.Value.ToString()));

    // ── Sys_User (Màn 1, 2, 3) ──
    [HttpGet("sys-users-tb")]
    public async Task<IActionResult> ListSysUsers()
        => Ok(new { items = await w4.GetSysUsersAsync() });

    [HttpGet("sys-users/{userCode}")]
    public async Task<IActionResult> GetSysUser(string userCode)
    {
        var u = await w4.GetSysUserAsync(userCode);
        return u == null
            ? NotFound(new { error = $"Không tìm thấy người dùng '{userCode}'.", errorCode = Wave4ErrorCodes.Sys_User_CheckDB_UserCodeNotFound })
            : Ok(u);
    }

    [HttpPut("sys-users/{userCode}")]
    public async Task<IActionResult> UpdateSysUserPartial(string userCode, [FromBody] SysUserPartialUpdateReq req)
    {
        try { return Ok(await w4.UpdateSysUserPartialAsync(userCode, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPost("sys-users/change-password-tb")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordReq req)
    {
        try
        {
            var u = await w4.ChangePasswordAsync(req, Actor());
            return Ok(new { ok = true, userCode = u.UserCode, logLuAt = u.LogLuAt, logLuBy = u.LogLuBy });
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPost("sys-users/change-password-check-old")]
    public async Task<IActionResult> ChangePasswordCheckOld([FromBody] ChangePasswordCheckOldReq req)
    {
        if (LoginThrottle.IsLocked(HttpContext, req.UserCode)) return StatusCode(429, LoginThrottle.LockedBody);
        try
        {
            var u = await w4.ChangePasswordCheckOldAsync(req, Actor());
            return Ok(new { ok = true, userCode = u.UserCode, logLuAt = u.LogLuAt, logLuBy = u.LogLuBy });
        }
        catch (SkycicBizException ex) { LoginThrottle.Fail(HttpContext, req.UserCode); return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpGet("sys-users/stop-service")]
    public async Task<IActionResult> ListStopService()
        => Ok(new { items = await w4.GetStopServiceRequestsAsync() });

    [HttpPost("sys-users/stop-service")]
    public async Task<IActionResult> CreateStopService([FromBody] StopServiceReq req)
    {
        try
        {
            var saved = await w4.CreateStopServiceAsync(req, Actor());
            return Ok(saved);
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // ── Register (Màn 4, 5) ──
    [HttpGet("register/networks")]
    public async Task<IActionResult> ListNetworks()
        => Ok(new { items = await w4.GetNetworksAsync() });

    [HttpGet("register/networks/{networkId}")]
    public async Task<IActionResult> GetNetwork(string networkId)
    {
        var net = await w4.GetNetworkAsync(networkId);
        return net == null
            ? NotFound(new { error = $"Không tìm thấy mạng '{networkId}'.", errorCode = Wave4ErrorCodes.OS_Inos_Org_Create })
            : Ok(net);
    }

    [AllowAnonymous]
    [HttpGet("register/vnpay-return")]
    public async Task<IActionResult> RegisterVnPayReturn([FromQuery] VnPayReturnReq req)
        => Ok(await w4.ProcessRegisterVnPayReturnAsync(req, Actor(), VnPayQuery()));

    [HttpPost("register/check-order-status")]
    public async Task<IActionResult> CheckRegisterOrderStatus([FromQuery] string? orderCode, [FromQuery] string? networkId)
        => Ok(await w4.CheckRegisterOrderAndGenNetworkAsync(orderCode, networkId, Actor()));

    // ── License (Màn 6, 7) ──
    [HttpGet("license/packages")]
    public async Task<IActionResult> ListPackages()
        => Ok(new { items = await w4.GetPackagesAsync() });

    [HttpPost("license/discount-code")]
    public async Task<IActionResult> ValidateDiscountCode([FromQuery] string discountCode, [FromQuery] string? dlCode)
    {
        try { return Ok(await w4.ValidateDiscountCodeAsync(discountCode, dlCode)); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpGet("license/orders")]
    public async Task<IActionResult> ListOrders()
        => Ok(new { items = await w4.GetOrdersAsync() });

    [HttpGet("license/orders/{orderCode}")]
    public async Task<IActionResult> GetOrder(string orderCode)
    {
        var ord = await w4.GetOrderAsync(orderCode);
        return ord == null
            ? NotFound(new { error = $"Không tìm thấy đơn hàng '{orderCode}'.", errorCode = Wave4ErrorCodes.Inos_OrderService_CheckOrderStatus })
            : Ok(ord);
    }

    [HttpPost("license/orders")]
    public async Task<IActionResult> CreateLicenseOrder([FromBody] CreateLicenseOrderReq req)
    {
        // Tự duyệt đơn là cấp giấy phép không cần thanh toán.
        if (req.AutoApprove && !User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
            return StatusCode(403, new { ok = false, error = "Chỉ quản trị viên được duyệt đơn không qua thanh toán." });
        try
        {
            var ord = await w4.CreateLicenseOrderAsync(req, Actor());
            return CreatedAtAction(nameof(GetOrder), new { orderCode = ord.OrderCode }, ord);
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [AllowAnonymous]
    [HttpGet("license/vnpay-return")]
    public async Task<IActionResult> LicenseVnPayReturn([FromQuery] VnPayReturnReq req)
        => Ok(await w4.ProcessLicenseVnPayReturnAsync(req, Actor(), VnPayQuery()));

    [HttpPost("license/check-order-status")]
    public async Task<IActionResult> CheckLicenseOrderStatus([FromQuery] string? orderCode)
        => Ok(await w4.CheckLicenseOrderAndActivateAsync(orderCode, Actor()));

    [HttpGet("license/org-licenses")]
    public async Task<IActionResult> ListOrgLicenses()
        => Ok(new { items = await w4.GetOrgLicensesAsync() });

    [HttpPut("license/org-licenses/{licenseKey}")]
    public async Task<IActionResult> UpdateOrgLicensePartial(string licenseKey, [FromBody] OrgLicensePartialUpdateReq req)
    {
        try { return Ok(await w4.UpdateOrgLicensePartialAsync(licenseKey, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // ── InvF_InventoryInFG (Màn 11, 12) ──
    [HttpGet("inv-in-fg")]
    public async Task<IActionResult> ListInventoryInFG([FromQuery] string? q)
        => Ok(new { items = await w4.GetInventoryInFGsAsync(q) });

    [HttpGet("inv-in-fg/{ifInvInFgNo:regex(^(?!\\d+$).+)}")]
    public async Task<IActionResult> GetInventoryInFG(string ifInvInFgNo)
    {
        var doc = await w4.GetInventoryInFGAsync(ifInvInFgNo);
        return doc == null
            ? NotFound(new { error = $"Không tìm thấy phiếu '{ifInvInFgNo}'.", errorCode = Wave4ErrorCodes.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound })
            : Ok(doc);
    }

    [HttpPut("inv-in-fg/{ifInvInFgNo:regex(^(?!\\d+$).+)}")]
    public async Task<IActionResult> UpdateInventoryInFG(string ifInvInFgNo, [FromBody] InvFInventoryInFGUpdateReq req)
    {
        try { return Ok(await w4.UpdateInventoryInFGPartialAsync(ifInvInFgNo, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpGet("inv-in-fg/{ifInvInFgNo}/serials")]
    public async Task<IActionResult> ListSerials(string ifInvInFgNo, [FromQuery] string? partCode)
        => Ok(new { items = await w4.GetSerialsAsync(ifInvInFgNo, partCode) });

    [HttpPost("inv-in-fg/{ifInvInFgNo}/serials")]
    public async Task<IActionResult> AddSerial(string ifInvInFgNo, [FromBody] InvFInventoryInFGInstSerial input)
    {
        try
        {
            input.IF_InvInFGNo = ifInvInFgNo;
            return Ok(await w4.AddSerialAsync(input, Actor()));
        }
        catch (SkycicBizException ex) { return BadRequest(new { ok = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }
}
