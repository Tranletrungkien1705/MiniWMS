using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

/// <summary>
/// API JSON cho SPA React. DTO phẳng (tránh vòng lặp navigation). Dashboard cache Redis 30s theo tenant (X-Cache).
/// Enum trả kèm text tiếng Việt. Tồn kho tính từ phiếu đã ghi sổ (không bảng balance riêng).
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1Controller(IWmsService svc, ICache cache, ITenantContext tenant) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var key = $"wms:dash:{tenant.OrgId}";
        var hit = await cache.GetAsync<WmsDash>(key);
        if (hit != null) { Response.Headers["X-Cache"] = "HIT"; return Ok(hit); }
        var d = await svc.DashboardAsync();
        await cache.SetAsync(key, d, TimeSpan.FromSeconds(30));
        Response.Headers["X-Cache"] = "MISS";
        return Ok(d);
    }

    // ── Kho ──
    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses()
        => Ok((await svc.WarehousesAsync()).Select(w => new { w.Id, w.Code, w.Name, w.Address, w.Keeper }));

    [HttpPost("warehouses")]
    public async Task<IActionResult> CreateWarehouse([FromBody] WarehouseReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên kho." });
        var id = await svc.CreateWarehouseAsync(new Warehouse { Name = r.Name.Trim(), Code = r.Code ?? "", Address = r.Address, Keeper = r.Keeper });
        return Ok(new { id });
    }

    // ── Sản phẩm ──
    [HttpGet("products")]
    public async Task<IActionResult> Products()
        => Ok((await svc.ProductsAsync()).Select(ToProductDto));

    /// <summary>Đồng bộ danh mục hàng hóa từ MiniPIM (nguồn master data chuẩn) — upsert theo mã.</summary>
    [HttpPost("products/import-pim")]
    public async Task<IActionResult> ImportFromPim()
    {
        try
        {
            var (added, updated, total) = await svc.ImportFromPimAsync();
            await cache.RemoveAsync($"wms:dash:{tenant.OrgId}");
            return Ok(new { ok = true, added, updated, total, msg = $"Đồng bộ từ PIM: +{added} mới, {updated} cập nhật ({total} mặt hàng)." });
        }
        catch (Exception ex) { return BadRequest(new { ok = false, error = "Không kết nối được MiniPIM: " + ex.Message }); }
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] ProductReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên hàng." });
        var id = await svc.CreateProductAsync(new Product
        {
            Name = r.Name.Trim(), Code = r.Code ?? "", ProductCodeUser = r.ProductCodeUser ?? r.Code,
            Uom = string.IsNullOrWhiteSpace(r.Uom) ? "cái" : r.Uom!,
            Category = r.Category ?? r.ProductGrpCode, ProductGrpCode = r.ProductGrpCode ?? r.Category,
            BrandCode = r.BrandCode, BrandName = r.BrandName, ProductType = string.IsNullOrWhiteSpace(r.ProductType) ? "PRODUCT" : r.ProductType!,
            ProductNameEn = r.ProductNameEn, Barcode = r.Barcode, CostPrice = r.CostPrice, SalePrice = r.SalePrice,
            VatRateCode = r.VatRateCode, VatRate = r.VatRate,
            MinStock = r.MinStock, QtyEffSt = r.QtyEffSt, MaxStock = r.MaxStock,
            FlagBuy = r.FlagBuy ?? true, FlagSell = r.FlagSell ?? true, FlagActive = r.FlagActive ?? true,
            FlagLot = r.FlagLot, FlagSerial = r.FlagSerial, FlagFg = r.FlagFg,
            ProductStd = r.ProductStd, ProductExpiry = r.ProductExpiry, ProductQuyCach = r.ProductQuyCach,
            ProductOrigin = r.ProductOrigin, Gtin = r.Gtin, SsccType = r.SsccType, Remark = r.Remark
        });
        return Ok(new { id });
    }

    // ── Phiếu kho ──
    [HttpGet("docs")]
    public async Task<IActionResult> Docs([FromQuery] DocType? type, [FromQuery] DocStatus? status)
        => Ok((await svc.DocsAsync(type, status)).Select(ToDocDto));

    [HttpGet("docs/{id:int}")]
    public async Task<IActionResult> Doc(int id)
    {
        var d = await svc.GetDocAsync(id);
        if (d == null) return NotFound(new { error = "Không tìm thấy phiếu." });
        return Ok(new DocDetailDto(ToDocDto(d), d.Lines.Select(l => new DocLineDto(
            l.Id, l.ProductId, l.Product?.Code ?? "", l.Product?.Name ?? "", l.UnitCode ?? l.Product?.Uom ?? "",
            l.Quantity, l.UnitPrice, l.UnitPriceDesc, l.UpInv, l.QtyInv, l.QtyReturn,
            l.VatRate, l.ValBeforeVat, l.ValDesc, l.ValVat, l.ValAfterDesc, l.ValAfterVat,
            l.LineValue, l.ActualLocation, l.LotNo, l.SerialNo, l.FlagLot, l.FlagSerial, l.Remark, l.StatusDtl)).ToList()));
    }

    [HttpPost("docs")]
    public async Task<IActionResult> CreateDoc([FromBody] DocReq r)
    {
        var lines = (r.Lines ?? new()).Where(l => l.ProductId > 0 && l.Quantity > 0)
            .Select(l => (l.ProductId, l.Quantity, l.UnitPrice, l.LotNo)).ToList();
        if (lines.Count == 0) return BadRequest(new { error = "Cần ít nhất 1 dòng hàng." });
        var doc = new StockDoc
        {
            Type = (DocType)r.Type, FromWarehouseId = r.FromWarehouseId, ToWarehouseId = r.ToWarehouseId,
            Note = r.Note, RefNo = r.RefNo, RefNoSys = r.RefNoSys, RefType = r.RefType,
            InvType = r.InvType, CustomerCode = r.CustomerCode, PartnerName = r.PartnerName, CustomerAddress = r.CustomerAddress,
            OrderNo = r.OrderNo, OrderNoSys = r.OrderNoSys, OrderType = r.OrderType,
            UserDeliver = r.UserDeliver, InvoiceNo = r.InvoiceNo, InvoiceDate = r.InvoiceDate, InvoiceSign = r.InvoiceSign,
            BusinessGroupCode = r.BusinessGroupCode, ProfileStatus = r.ProfileStatus,
            InvCfCode01 = r.InvCfCode01, InvCfCode02 = r.InvCfCode02, InvCfCode03 = r.InvCfCode03,
            CreatedBy = User?.Identity?.Name ?? User?.FindFirst("email")?.Value ?? r.CreatedBy ?? "api",
            Date = r.Date == default ? DateTime.Now : r.Date
        };
        var id = await svc.CreateDocAsync(doc, lines);
        return Ok(new { id });
    }

    [HttpPost("docs/{id:int}/post")]
    public async Task<IActionResult> Post(int id)
    {
        var (ok, msg) = await svc.PostDocAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("docs/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var existing = await svc.GetDocAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy phiếu." });
        if (existing.Status == DocStatus.Posted)
            return Conflict(new { ok = false, error = "Không thể hủy phiếu đã ghi sổ. Vui lòng lập phiếu điều chỉnh/hoàn nhập đối ứng." });
        try { await svc.CancelDocAsync(id); }
        catch (InvalidOperationException ex) { return Conflict(new { ok = false, error = ex.Message }); }
        return Ok(new { ok = true });
    }

    // ── Tồn kho ──
    [HttpGet("balances")]
    public async Task<IActionResult> Balances([FromQuery] int? warehouseId)
        => Ok((await svc.BalancesAsync(warehouseId)).Select(b => new
        {
            b.WarehouseId, b.Warehouse, b.ProductId, b.ProductCode, b.ProductName, b.Uom, b.Qty, b.MinStock,
            b.CostPrice, b.Value, low = b.MinStock > 0 && b.Qty <= b.MinStock
        }));

    // ── Mappers ──
    private static object ToProductDto(Product p) => new
    {
        p.Id, p.Code, p.ProductCodeUser, p.ProductLevelSys, p.ProductType, p.Name, p.ProductNameEn,
        p.Uom, p.Category, p.ProductGrpCode, p.BrandCode, p.BrandName, p.Barcode, p.Gtin, p.SsccType,
        p.CostPrice, p.SalePrice, p.VatRateCode, p.VatRate, p.ValConvert,
        p.MinStock, p.QtyEffSt, p.MaxStock,
        p.FlagBuy, p.FlagSell, p.FlagLot, p.FlagSerial, p.FlagFg, p.FlagActive,
        p.ProductStd, p.ProductExpiry, p.ProductQuyCach, p.ProductOrigin, p.ProductMnfUrl,
        p.ProductIntro, p.ProductUserGuide, p.ProductDrawing, p.Remark,
        p.CustomField1, p.CustomField2, p.CustomField3, p.CustomField4, p.CustomField5,
        p.CreatedAt, p.CreatedBy, p.UpdatedAt, p.UpdatedBy
    };
    private static DocDto ToDocDto(StockDoc d) => new(
        d.Id, d.Code, (int)d.Type, Ui.DocTypeBadge(d.Type).text, Ui.DocTypeBadge(d.Type).css,
        d.FromWarehouseId, d.FromWarehouse?.Name, d.ToWarehouseId, d.ToWarehouse?.Name,
        d.Date, d.RefNo, d.PartnerName, d.Note, d.CreatedBy,
        (int)d.Status, Ui.StatusBadge(d.Status).text, Ui.StatusBadge(d.Status).css,
        d.Lines.Count, d.TotalQty, d.TotalValue, d.CreatedAt, d.TraceCode, d.StampBatchCode, d.StampSampleQr,
        d.InvType, d.CustomerCode, d.InvoiceNo, d.InvoiceDate, d.InvoiceSign, d.BusinessGroupCode,
        d.InvCfCode01, d.InvCfCode02, d.InvCfCode03, d.TotalValBeforeVat, d.TotalValDesc, d.TotalValVat, d.TotalValAfterDesc, d.TotalValAfterVat, d.SkycicStatus);
}

// ── DTOs ──
public record DocDto(int Id, string Code, int Type, string TypeText, string TypeCss,
    int? FromWarehouseId, string? FromWarehouse, int? ToWarehouseId, string? ToWarehouse,
    DateTime Date, string? RefNo, string? PartnerName, string? Note, string CreatedBy,
    int Status, string StatusText, string StatusCss, int LineCount, int TotalQty, decimal TotalValue, DateTime CreatedAt, string? TraceCode, string? StampBatchCode, string? StampSampleQr,
    string? InvType, string? CustomerCode, string? InvoiceNo, DateTime? InvoiceDate, string? InvoiceSign, string? BusinessGroupCode,
    string? InvCfCode01, string? InvCfCode02, string? InvCfCode03, decimal TotalValBeforeVat, decimal TotalValDesc, decimal TotalValVat, decimal TotalValAfterDesc, decimal TotalValAfterVat, string SkycicStatus);
public record DocLineDto(int Id, int ProductId, string ProductCode, string ProductName, string Uom, int Quantity,
    decimal UnitPrice, decimal UnitPriceDesc, decimal UpInv, decimal QtyInv, decimal QtyReturn,
    decimal VatRate, decimal ValBeforeVat, decimal ValDesc, decimal ValVat, decimal ValAfterDesc, decimal ValAfterVat,
    decimal LineValue, string? ActualLocation, string? LotNo, string? SerialNo, bool FlagLot, bool FlagSerial, string? Remark, string? StatusDtl);
public record DocDetailDto(DocDto Doc, List<DocLineDto> Lines);

// ── Request classes (STJ bind ổn định) ──
public class WarehouseReq { public string Name { get; set; } = ""; public string? Code { get; set; } public string? Address { get; set; } public string? Keeper { get; set; } }
public class ProductReq
{
    public string Name { get; set; } = ""; public string? Code { get; set; } public string? ProductCodeUser { get; set; }
    public string? Uom { get; set; } public string? Category { get; set; } public string? ProductGrpCode { get; set; }
    public string? BrandCode { get; set; } public string? BrandName { get; set; } public string? ProductType { get; set; }
    public string? ProductNameEn { get; set; } public string? Barcode { get; set; }
    public decimal CostPrice { get; set; } public decimal SalePrice { get; set; }
    public string? VatRateCode { get; set; } public decimal VatRate { get; set; }
    public int MinStock { get; set; } public int QtyEffSt { get; set; } public int MaxStock { get; set; }
    public bool? FlagBuy { get; set; } public bool? FlagSell { get; set; } public bool? FlagActive { get; set; }
    public bool FlagLot { get; set; } public bool FlagSerial { get; set; } public bool FlagFg { get; set; }
    public string? ProductStd { get; set; } public string? ProductExpiry { get; set; } public string? ProductQuyCach { get; set; }
    public string? ProductOrigin { get; set; } public string? Gtin { get; set; } public string? SsccType { get; set; }
    public string? Remark { get; set; }
}
public class DocLineReq { public int ProductId { get; set; } public int Quantity { get; set; } public decimal UnitPrice { get; set; } public string? LotNo { get; set; } }
public class DocReq
{
    public int Type { get; set; } public int? FromWarehouseId { get; set; } public int? ToWarehouseId { get; set; }
    public DateTime Date { get; set; } public string? RefNo { get; set; } public string? RefNoSys { get; set; } public string? RefType { get; set; }
    public string? InvType { get; set; } public string? CustomerCode { get; set; } public string? PartnerName { get; set; } public string? CustomerAddress { get; set; }
    public string? OrderNo { get; set; } public string? OrderNoSys { get; set; } public string? OrderType { get; set; }
    public string? UserDeliver { get; set; } public string? InvoiceNo { get; set; } public DateTime? InvoiceDate { get; set; } public string? InvoiceSign { get; set; }
    public string? BusinessGroupCode { get; set; } public string? ProfileStatus { get; set; }
    public string? InvCfCode01 { get; set; } public string? InvCfCode02 { get; set; } public string? InvCfCode03 { get; set; }
    public string? Note { get; set; } public string? CreatedBy { get; set; }
    public List<DocLineReq>? Lines { get; set; }
}
