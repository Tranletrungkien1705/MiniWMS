using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — WAVE 9 FULL 1:1 ROUND-TRIP (12 MÀN HÌNH)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class Wave9ApiController(IWave9Service w9) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("sub")?.Value ?? "api";

    private IActionResult MapBizError(SkycicBizException ex)
    {
        var payload = new { ok = false, errCode = ex.ErrCode, error = ex.Message };
        if (ex.ErrCode.Contains("NotFound", StringComparison.OrdinalIgnoreCase))
            return NotFound(payload);
        if (ex.ErrCode.Contains("Exist", StringComparison.OrdinalIgnoreCase))
            return Conflict(payload);
        return BadRequest(payload);
    }

    // ── 1. Account/Login ──

    [HttpPost("account/login")]
    public async Task<IActionResult> Login([FromBody] LoginInput req)
    {
        if (LoginThrottle.IsLocked(HttpContext, req.UserCodeLogin)) return StatusCode(429, LoginThrottle.LockedBody);
        try
        {
            var ip = HttpContext?.Connection?.RemoteIpAddress?.ToString();
            var res = await w9.LoginAsync(req, ip);
            LoginThrottle.Success(HttpContext, req.UserCodeLogin);
            string[] roles = ["Thủ kho"];
            var db = HttpContext?.RequestServices?.GetService<AppDbContext>();
            if (db is not null)
            {
                var u = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == res.UserCode);
                if (u is not null)
                {
                    roles = await WmsActorAuth.ResolveRolesForUserAsync(db, u);
                    if (Response is not null && !WmsActorAuth.IssueCookie(Response, u.UserCode, u.EMail, u.UserName, roles, req.RememberMe))
                        return Unauthorized(new { error = WmsActorAuth.MissingKeyMessage });
                }
            }
            return Ok(new { ok = true, data = res, roles });
        }
        catch (SkycicBizException ex)
        {
            LoginThrottle.Fail(HttpContext, req.UserCodeLogin);
            return MapBizError(ex);
        }
    }

    [HttpPost("account/logout")]
    public IActionResult Logout()
    {
        if (Response is not null)
        {
            WmsActorAuth.ClearCookie(Response);
        }
        return Ok(new { ok = true, msg = "Đã đăng xuất phiên làm việc." });
    }

    // ── 2. Account/Reset ──

    [HttpPost("account/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordInput req)
    {
        try
        {
            var user = await w9.ResetPasswordAsync(req, Actor());
            return Ok(new
            {
                ok = true,
                data = new { user.Id, user.UserCode, user.UserName, user.EMail, user.FlagActive, user.LogLuAt, user.LogLuBy }
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 3. InvF_InventoryCusReturn/LoadSerial ──

    [HttpGet("inv-cus-return/{id:int}/load-serial")]
    public async Task<IActionResult> GetCusReturnSerials(int id, [FromQuery] int? productId, [FromQuery] string? keyword)
    {
        var (doc, serials, candidates) = await w9.LoadCusReturnSerialsAsync(id, productId, keyword);
        if (doc == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound", error = $"Không tìm thấy phiếu #{id}." });

        return Ok(new
        {
            docId = doc.Id,
            docCode = doc.Code,
            status = doc.Status.ToString().ToUpperInvariant(),
            count = serials.Count,
            serials = serials.Select(s => new
            {
                s.Id, s.CusReturnId, s.ProductId, ProductCode = s.Product?.Code ?? "", ProductName = s.Product?.Name ?? "",
                s.ProductCodeRoot, s.InvCodeInActual, s.SerialNo, s.NetworkId, s.ProductLotNo, s.Status, s.LogLuAt, s.LogLuBy
            }),
            candidateCount = candidates.Count,
            candidates = candidates.Select(c => new { c.Id, c.ProductId, ProductCode = c.Product?.Code ?? "", c.SerialNo, c.InvCode, c.ProductLotNo })
        });
    }

    [HttpPost("inv-cus-return/{id:int}/load-serial")]
    public async Task<IActionResult> BatchLoadCusReturnSerials(int id, [FromBody] List<CusReturnSerialRowInput> rows)
    {
        try
        {
            var added = await w9.BatchLoadCusReturnSerialsAsync(id, rows, Actor());
            return Ok(new
            {
                ok = true,
                addedCount = added.Count,
                items = added.Select(s => new { s.Id, s.CusReturnId, s.ProductId, s.ProductCodeRoot, s.InvCodeInActual, s.SerialNo, s.NetworkId, s.ProductLotNo, s.Status })
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 4. InvFInvAudit/LoNoKK ──

    [HttpGet("inv-audit/{id:int}/lo-no-kk")]
    public async Task<IActionResult> GetLoNoKk(int id, [FromQuery] int? productId, [FromQuery] string? keyword)
    {
        var (audit, unaudited, existing) = await w9.ListBalanceLotsNoKkAsync(id, productId, keyword);
        if (audit == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", error = $"Không tìm thấy phiếu kiểm kê #{id}." });

        return Ok(new
        {
            auditId = audit.Id,
            auditCode = audit.Code,
            unauditedCount = unaudited.Count,
            unauditedLots = unaudited.Select(b => new
            {
                b.Id, b.WarehouseId, b.InvCode, b.ProductId, ProductCode = b.Product?.Code ?? "", ProductName = b.Product?.Name ?? "",
                b.ProductLotNo, b.QtyTotalOk, b.QtyAvailOk, b.ProductionDate, b.ExpiredDate, b.ValDateExpired
            }),
            existingLotCount = existing.Count
        });
    }

    [HttpPost("inv-audit/{id:int}/lo-no-kk")]
    public async Task<IActionResult> AddLoNoKk(int id, [FromBody] int[] balanceLotIds)
    {
        try
        {
            var added = await w9.AddBalanceLotsToAuditAsync(id, balanceLotIds, Actor());
            return Ok(new
            {
                ok = true,
                addedCount = added.Count,
                items = added.Select(l => new { l.Id, l.AuditId, l.ProductId, l.InvCodeInit, l.InvCodeActual, l.ProductLotNo, l.QtyInit, l.QtyActual, l.Status })
            });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 5. InvFInvAudit/LstProduct ──

    [HttpGet("inv-audit/{id:int}/lst-product")]
    public async Task<IActionResult> GetAuditLstProduct(int id, [FromQuery] string? keyword)
    {
        var (audit, lines) = await w9.ListAuditProductsAsync(id, keyword);
        if (audit == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", error = $"Không tìm thấy phiếu kiểm kê #{id}." });

        return Ok(new
        {
            auditId = audit.Id,
            auditCode = audit.Code,
            count = lines.Count,
            items = lines.Select(MapAuditLine)
        });
    }

    public sealed class SaveAuditProductsApiReq
    {
        public List<AuditProductQuickRowInput> Rows { get; set; } = [];
        public List<int>? VisibleLineIds { get; set; }
        public bool Scoped { get; set; } = true;
    }

    [HttpPost("inv-audit/{id:int}/lst-product")]
    public async Task<IActionResult> SaveAuditLstProduct(int id, [FromBody] SaveAuditProductsApiReq req)
    {
        try
        {
            var total = await w9.QuickSaveAuditProductsAsync(id, req.Rows, req.VisibleLineIds, req.Scoped, Actor());
            return Ok(new { ok = true, totalLines = total });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 6. InvFInvAudit/LstProductDaKiem ──

    [HttpGet("inv-audit/{id:int}/lst-product-da-kiem")]
    public async Task<IActionResult> GetAuditLstProductDaKiem(int id, [FromQuery] string? keyword)
    {
        var (audit, lines) = await w9.ListAuditProductsCheckedAsync(id, keyword);
        if (audit == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound", error = $"Không tìm thấy phiếu kiểm kê #{id}." });

        return Ok(new
        {
            auditId = audit.Id,
            auditCode = audit.Code,
            count = lines.Count,
            items = lines.Select(MapAuditLine)
        });
    }

    public sealed class UpdateDaKiemApiReq
    {
        public bool FlagAudit { get; set; } = true;
        public decimal QtyActual { get; set; }
        public decimal? UpAudit { get; set; }
        public decimal? VatRate { get; set; }
    }

    [HttpPut("inv-audit/{id:int}/lst-product-da-kiem/{lineId:int}")]
    public async Task<IActionResult> UpdateAuditLineDaKiem(int id, int lineId, [FromBody] UpdateDaKiemApiReq req)
    {
        try
        {
            var line = await w9.UpdateAuditLineCheckedAsync(id, lineId, req.FlagAudit, req.QtyActual, req.UpAudit, req.VatRate, Actor());
            return Ok(new { ok = true, data = MapAuditLine(line) });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 7. Mst_Customer/MainInformation ──

    [HttpGet("customer/main-info/{customerCode}")]
    public async Task<IActionResult> GetCustomerMainInfo(string customerCode)
    {
        var (cust, _, _, _, _, _, areas) = await w9.GetCustomerMainInfoAsync(customerCode);
        if (cust == null)
            return NotFound(new { ok = false, errCode = "ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound", error = $"Không tìm thấy khách hàng '{customerCode}'." });

        return Ok(MapCustomerMain(cust, areas));
    }

    [HttpPost("customer/main-info")]
    public async Task<IActionResult> CreateCustomerMainInfo([FromBody] CustomerMainInfoInput req)
    {
        try
        {
            var saved = await w9.SaveCustomerMainInfoAsync(req, isNew: true, isPartialUpdate: false, Actor());
            return Ok(new { ok = true, data = MapCustomerMain(saved, string.IsNullOrWhiteSpace(saved.AreaCode) ? [] : [saved.AreaCode]) });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    [HttpPut("customer/main-info/{customerCode}")]
    public async Task<IActionResult> UpdateCustomerMainInfo(string customerCode, [FromBody] CustomerMainInfoInput req)
    {
        try
        {
            req.CustomerCode = customerCode;
            var saved = await w9.SaveCustomerMainInfoAsync(req, isNew: false, isPartialUpdate: true, Actor());
            return Ok(new { ok = true, data = MapCustomerMain(saved, string.IsNullOrWhiteSpace(saved.AreaCode) ? [] : [saved.AreaCode]) });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 8. Mst_Product/ProductIngredient ──

    [HttpGet("product/{productCodeParent}/ingredients")]
    public async Task<IActionResult> GetProductIngredients(string productCodeParent, [FromQuery] string? keyword)
    {
        var (parent, ingredients, _) = await w9.GetProductIngredientsAsync(productCodeParent, keyword);
        if (parent == null)
            return NotFound(new { ok = false, errCode = "ErrProductCenter.Mst_Product_CheckDB_ProductNotFound", error = $"Không tìm thấy hàng hóa '{productCodeParent}'." });

        return Ok(new { productCodeParent = parent.Code, productName = parent.Name, count = ingredients.Count, items = ingredients });
    }

    public sealed class SaveIngredientsApiReq
    {
        public List<PrdBomRowInput> Rows { get; set; } = [];
        public List<string>? VisibleCodes { get; set; }
        public bool Scoped { get; set; } = true;
    }

    [HttpPost("product/{productCodeParent}/ingredients")]
    public async Task<IActionResult> SaveProductIngredients(string productCodeParent, [FromBody] SaveIngredientsApiReq req)
    {
        try
        {
            var saved = await w9.SaveProductIngredientsAsync(productCodeParent, req.Rows, req.VisibleCodes, req.Scoped, Actor());
            return Ok(new { ok = true, count = saved.Count, items = saved });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 9. Inv_InventorySecret/RecordCount ──

    [HttpGet("inventory-secret")]
    public async Task<IActionResult> GetInventorySecrets([FromQuery] bool? flagUsed, [FromQuery] bool? flagMap,
        [FromQuery] string? genTimesNo, [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int recordcount = 10)
    {
        var res = await w9.SearchInventorySecretsPagedAsync(flagUsed, flagMap, genTimesNo, keyword, page, recordcount);
        return Ok(new
        {
            res.TotalAll,
            res.TotalUsed,
            res.TotalAvailable,
            res.TotalMapped,
            res.Paged.TotalCount,
            res.Paged.Page,
            res.Paged.PageSize,
            items = res.Paged.Items.Select(x => new
            {
                x.Id, x.SerialNo, x.NetworkId, x.Mst, x.OrgIdRef, x.GenTimesNo, x.SecretNo, x.QrSerialNo,
                x.FlagMap, x.FlagUsed, x.Remark, x.LogLuAt, x.LogLuBy
            })
        });
    }

    public sealed class GenerateSecretsReq { public int Qty { get; set; } = 5; public string? GenTimesNo { get; set; } public string? Mst { get; set; } public string? Remark { get; set; } }
    public sealed class MarkSecretsReq { public List<string> SerialNos { get; set; } = []; public bool FlagUsed { get; set; } = true; }

    [HttpPost("inventory-secret/generate")]
    public async Task<IActionResult> GenerateSecrets([FromBody] GenerateSecretsReq req)
    {
        try
        {
            var added = await w9.GenerateSecretsAsync(req.Qty, req.GenTimesNo, req.Mst, req.Remark, Actor());
            return Ok(new { ok = true, generatedCount = added.Count, items = added.Select(x => new { x.Id, x.SerialNo, x.SecretNo, x.QrSerialNo, x.GenTimesNo, x.FlagUsed }) });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    [HttpPost("inventory-secret/mark-used")]
    public async Task<IActionResult> MarkSecretsUsed([FromBody] MarkSecretsReq req)
    {
        try
        {
            var cnt = await w9.MarkSecretsUsedAsync(req.SerialNos, req.FlagUsed, Actor());
            return Ok(new { ok = true, updatedCount = cnt });
        }
        catch (SkycicBizException ex) { return MapBizError(ex); }
    }

    // ── 10, 11, 12. Reports ──

    [HttpGet("reports/balance-serial")]
    public async Task<IActionResult> GetBalanceSerialReport([FromQuery] string? partCode, [FromQuery] string? invCode,
        [FromQuery] string? status, [FromQuery] bool? flagNg, [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var res = await w9.GetBalanceSerialReportPagedAsync(partCode, invCode, status, flagNg, keyword, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, items = res.Items });
    }

    [HttpGet("reports/balance-month")]
    public async Task<IActionResult> GetBalanceMonthReport([FromQuery] string? fromMonth, [FromQuery] string? toMonth,
        [FromQuery] string? invCode, [FromQuery] string? partCode, [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var res = await w9.GetInventoryBalanceMonthPagedAsync(fromMonth, toMonth, invCode, partCode, keyword, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, items = res.Items });
    }

    [HttpGet("reports/inv-in-fg-sum")]
    public async Task<IActionResult> GetInvInFgSumReport([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate,
        [FromQuery] string? partCode, [FromQuery] string? invCode, [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var res = await w9.GetInventoryInFgSumPagedAsync(fromDate, toDate, partCode, invCode, keyword, page, pageSize);
        return Ok(new { res.TotalCount, res.Page, res.PageSize, items = res.Items });
    }

    private static object MapAuditLine(InvAuditLine l) => new
    {
        l.Id, l.AuditId, l.ProductId,
        ProductCode = l.Product?.Code ?? "", ProductName = l.Product?.Name ?? "",
        l.InvCodeInit, l.InvCodeActual, l.QtyInit, l.QtyActual, l.DiffQty,
        l.UpAudit, l.ValAudit, l.VatRate, l.UnitCode, l.InventoryAction,
        l.FlagExist, l.FlagAudit, l.StatusDtl, l.Remark, l.LogLuAt, l.LogLuBy
    };

    private static object MapCustomerMain(Customer c, List<string> areas) => new
    {
        c.Id, c.CustomerCode, c.CustomerCodeSys, c.CustomerName, c.CustomerNameEn,
        c.CustomerType, c.CustomerTypeName, c.CustomerGrpCode, c.CustomerSourceCode, c.CustomerSourceNameActual,
        c.CustomerGender, c.CustomerDateOfBirth, c.CustomerPhoneNo, c.CustomerMobilePhone, c.CustomerEmail,
        c.CustomerAddress, c.ProvinceCode, c.ProvinceName, c.DistrictCode, c.DistrictName, c.WardCode, c.WardName,
        c.AreaCode, Areas = areas, c.GovIdType, c.GovIdTypeName, c.GovIdCardNo, c.GovIdCardDate, c.GovIdCardPlace,
        c.TaxCode, c.Mst, c.CustomerAvatarName, c.CustomerAvatarPath, c.NetworkNntFullName,
        c.FlagDealer, c.FlagSupplier, c.FlagShipper, c.FlagEndUser, c.FlagBank, c.FlagInsurrance, c.FlagActive,
        c.Remark, c.LogLuAt, c.LogLuBy
    };
}
