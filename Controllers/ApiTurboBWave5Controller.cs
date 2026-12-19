using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// REST API v1 — TURBO-B WAVE 5 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

[ApiController]
[Authorize]
[Route("api/v1/w5")]
[Produces("application/json")]
public class ApiTurboBWave5Controller(ITurboBWave5Service w5) : ControllerBase
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "api";

    // Màn 1: Home/About
    [HttpGet("home/about")]
    public async Task<IActionResult> About()
        => Ok(await w5.GetAboutSummaryAsync());

    // Màn 2: Register/ActiveAccount
    [HttpPost("register/active-account")]
    public async Task<IActionResult> ActiveAccount([FromQuery] string? uuid, [FromQuery] string? networkid)
    {
        try { return Ok(await w5.ActivateAccountAsync(uuid, networkid, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { success = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 3: Mst_Customer/AdditionalInformation (GET + Partial PUT anti-wipe)
    [HttpGet("customers/{customerCode}/additional-info")]
    public async Task<IActionResult> GetCustomerAdditionalInfo(string customerCode)
    {
        var data = await w5.GetCustomerAdditionalInfoAsync(customerCode);
        if (data.Customer == null)
            return NotFound(new { error = $"Không tìm thấy khách hàng '{customerCode}'.", errorCode = Wave5ErrorCodes.Mst_Customer_CheckDB_CustomerNotFound });
        return Ok(data);
    }

    [HttpPut("customers/{customerCode}/additional-info")]
    public async Task<IActionResult> UpdateCustomerAdditionalInfoPartial(string customerCode, [FromBody] CustomerAdditionalInfoPartialReq req)
    {
        try { return Ok(await w5.UpdateCustomerAdditionalInfoPartialAsync(customerCode, req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 4: Account/Forget
    [HttpPost("account/forget")]
    public async Task<IActionResult> Forget([FromBody] ForgetPasswordReq req)
    {
        try { return Ok(await w5.ResetPasswordByForgetAsync(req, Actor())); }
        catch (SkycicBizException ex) { return BadRequest(new { success = false, error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 5: Mst_Product/GetBOM
    [HttpGet("products/bom")]
    public async Task<IActionResult> GetBom([FromQuery] string? prdid)
        => Ok(new { items = await w5.GetBomAsync(prdid) });

    public sealed class SaveBomApiReq
    {
        public string ProductCodeParent { get; set; } = "";
        public List<BomItemReq> Items { get; set; } = [];
    }

    [HttpPost("products/bom")]
    public async Task<IActionResult> SaveBom([FromBody] SaveBomApiReq req)
    {
        try { return Ok(new { items = await w5.SaveBomAsync(req.ProductCodeParent, req.Items, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 6..10: ModalCommon
    [HttpGet("modal/customers")]
    public async Task<IActionResult> SearchCustomers([FromQuery] string? customerkey)
        => Ok(new { items = await w5.SearchCustomersAsync(customerkey) });

    [HttpGet("modal/inv-out-warehouses")]
    public async Task<IActionResult> SearchInvOutWarehouses([FromQuery] string? invoutSearch)
        => Ok(new { items = await w5.SearchInvOutWarehousesAsync(invoutSearch) });

    [HttpGet("modal/inv-out-types")]
    public async Task<IActionResult> SearchInvOutTypes([FromQuery] string? keyword)
        => Ok(new { items = await w5.SearchInvOutTypesAsync(keyword) });

    [HttpGet("modal/unit-codes")]
    public async Task<IActionResult> GetLstUnitCodeByProduct([FromQuery] string? productCode)
        => Ok(new { items = await w5.GetLstUnitCodeByProductAsync(productCode) });

    [HttpGet("modal/products")]
    public async Task<IActionResult> SearchProducts([FromQuery] string? productkey, [FromQuery] string? productcodeuser)
        => Ok(new { items = await w5.SearchProductsAsync(productkey, productcodeuser) });

    // Màn 11: InvF_InventoryInFG/ImportExcel
    [HttpPost("inv-in-fg/import-excel")]
    public async Task<IActionResult> ImportExcelInFg([FromBody] ImportInFgBatchReq req)
    {
        try { return Ok(new { items = await w5.ImportExcelInFgAsync(req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    // Màn 12: Inv_CostPriceHist/Inv_CostPriceHist_Calc
    [HttpGet("cost-price-hist")]
    public async Task<IActionResult> ListCostPriceHist([FromQuery] string? invCode, [FromQuery] string? productCode)
        => Ok(new { items = await w5.GetCostPriceHistsAsync(invCode, productCode) });

    [HttpPost("cost-price-hist/calc")]
    public async Task<IActionResult> CalcCostPriceHist([FromBody] CostPriceCalcReq req)
    {
        try { return Ok(new { items = await w5.CalcCostPriceHistAsync(req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }

    [HttpPost("cost-price-hist/save")]
    public async Task<IActionResult> SaveCostPriceHist([FromBody] CostPriceSaveReq req)
    {
        try { return Ok(new { items = await w5.SaveCostPriceHistCalcAsync(req, Actor()) }); }
        catch (SkycicBizException ex) { return BadRequest(new { error = ex.Message, errorCode = ex.ErrCode }); }
    }
}
