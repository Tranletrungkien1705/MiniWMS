using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

public record BalanceRow(int WarehouseId, string Warehouse, int ProductId, string ProductCode, string ProductName, string Uom, int Qty, int MinStock, decimal CostPrice, decimal Value);
public record WmsDash(int Warehouses, int Products, int PostedDocs, int DraftDocs, int TotalOnHand, int LowStock, decimal InventoryValue);

public interface IWmsService
{
    Task<List<Warehouse>> WarehousesAsync();
    Task<List<Product>> ProductsAsync();
    Task<int> CreateWarehouseAsync(Warehouse w);
    Task<int> CreateProductAsync(Product p);
    Task<(int added, int updated, int total)> ImportFromPimAsync();   // đồng bộ danh mục chuẩn từ MiniPIM
    Task<List<StockDoc>> DocsAsync(DocType? type, DocStatus? status);
    Task<StockDoc?> GetDocAsync(int id);
    Task<int> CreateDocAsync(StockDoc doc, List<(int productId, int qty, decimal unitPrice, string? lot)> lines);
    Task<(bool ok, string msg)> PostDocAsync(int id);
    Task CancelDocAsync(int id);
    Task<List<BalanceRow>> BalancesAsync(int? warehouseId);
    Task<WmsDash> DashboardAsync();
}

public class WmsService(AppDbContext db, IHttpClientFactory httpFactory) : IWmsService
{
    private static string TraceUrl => Environment.GetEnvironmentVariable("TRACE_URL") ?? "https://minitrace.onrender.com";
    private static string StampUrl => Environment.GetEnvironmentVariable("STAMP_URL") ?? "https://ministamp.onrender.com";

    // Nhập kho → phát nguyên lô tem chính hãng cho từng mặt hàng (MiniStamp). Best-effort.
    private async Task IssueStampsAsync(StockDoc doc)
    {
        if (doc.Type != DocType.In) return;
        var line = doc.Lines.FirstOrDefault();
        if (line?.Product == null || line.Quantity <= 0) return;
        try
        {
            var http = httpFactory.CreateClient(); http.Timeout = TimeSpan.FromSeconds(15);
            var res = await http.PostAsJsonAsync($"{StampUrl}/api/ext/wh-batch", new
            {
                product = line.Product.Name, lotNo = doc.Code, quantity = line.Quantity, manufacturer = doc.PartnerName
            });
            if (res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadFromJsonAsync<WhBatchResult>();
                if (body?.batchCode is { } bc) { doc.StampBatchCode = bc; doc.StampSampleQr = body.firstQrId; await db.SaveChangesAsync(); }
            }
        }
        catch { /* best-effort */ }
    }
    private sealed record WhBatchResult(string batchCode, int quantity, string product, string? firstQrId, string? sampleVerifyUrl);

    // Ghi sổ phiếu → ghi sự kiện truy xuất (MiniTrace): Nhập kho→Warehoused(3), Xuất/Chuyển→Shipped(4). Best-effort.
    private async Task RecordTraceAsync(StockDoc doc)
    {
        var line = doc.Lines.FirstOrDefault();
        if (line?.Product == null) return;
        var stage = doc.Type == DocType.In ? 3 : 4;   // Warehoused / Shipped
        var wh = (doc.Type == DocType.In ? doc.ToWarehouse : doc.FromWarehouse)?.Name ?? "Kho";
        var note = $"{Ui.DocTypeBadge(doc.Type).text} · {doc.TotalQty} đơn vị" + (doc.Lines.Count > 1 ? $" · {doc.Lines.Count} mặt hàng" : "");
        try
        {
            var http = httpFactory.CreateClient(); http.Timeout = TimeSpan.FromSeconds(12);
            var res = await http.PostAsJsonAsync($"{TraceUrl}/api/ext/wh-event", new
            {
                product = line.Product.Name, lotNo = doc.Code, stage, location = wh, note
            });
            if (res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadFromJsonAsync<TraceEventResult>();
                if (body?.code is { } c) { doc.TraceCode = c; await db.SaveChangesAsync(); }
            }
        }
        catch { /* best-effort */ }
    }
    private sealed record TraceEventResult(string code, bool ok, string msg, string? traceUrl);

    public Task<List<Warehouse>> WarehousesAsync() => db.Warehouses.OrderBy(w => w.Code).ToListAsync();
    public Task<List<Product>> ProductsAsync() => db.Products.OrderBy(p => p.Code).ToListAsync();

    // Đồng bộ danh mục từ MiniPIM (nguồn master data) — upsert theo Code.
    public async Task<(int added, int updated, int total)> ImportFromPimAsync()
    {
        var pimUrl = (Environment.GetEnvironmentVariable("PIM_URL") ?? "https://minipim.onrender.com").TrimEnd('/');
        var http = httpFactory.CreateClient(); http.Timeout = TimeSpan.FromSeconds(20);
        var items = await http.GetFromJsonAsync<List<PimProduct>>($"{pimUrl}/api/products") ?? [];
        int added = 0, updated = 0;
        foreach (var it in items)
        {
            if (string.IsNullOrWhiteSpace(it.code)) continue;
            var p = await db.Products.FirstOrDefaultAsync(x => x.Code == it.code);
            if (p == null) { p = new Product { Code = it.code.Trim() }; db.Products.Add(p); added++; }
            else updated++;
            p.Name = it.name ?? p.Name; p.Uom = string.IsNullOrWhiteSpace(it.uom) ? p.Uom : it.uom;
            p.Category = it.group ?? p.Category; p.Barcode = it.barcode ?? p.Barcode;
            p.CostPrice = it.costPrice; p.SalePrice = it.salePrice;
        }
        await db.SaveChangesAsync();
        return (added, updated, added + updated);
    }
    private sealed record PimProduct(string code, string? name, string? group, string? uom, string? barcode, decimal costPrice, decimal salePrice);

    public async Task<int> CreateWarehouseAsync(Warehouse w)
    {
        if (string.IsNullOrWhiteSpace(w.Code)) w.Code = $"KHO{await db.Warehouses.CountAsync() + 1:D2}";
        db.Warehouses.Add(w); await db.SaveChangesAsync(); return w.Id;
    }
    public async Task<int> CreateProductAsync(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.Code)) p.Code = $"SP{await db.Products.CountAsync() + 1:D4}";
        db.Products.Add(p); await db.SaveChangesAsync(); return p.Id;
    }

    public async Task<List<StockDoc>> DocsAsync(DocType? type, DocStatus? status)
    {
        var q = db.Docs.Include(d => d.FromWarehouse).Include(d => d.ToWarehouse).Include(d => d.Lines).AsQueryable();
        if (type.HasValue) q = q.Where(d => d.Type == type.Value);
        if (status.HasValue) q = q.Where(d => d.Status == status.Value);
        var list = await q.ToListAsync();
        return list.OrderByDescending(d => d.CreatedAt).ToList();
    }

    public Task<StockDoc?> GetDocAsync(int id) =>
        db.Docs.Include(d => d.FromWarehouse).Include(d => d.ToWarehouse).Include(d => d.Lines).ThenInclude(l => l.Product)
          .FirstOrDefaultAsync(d => d.Id == id);

    public async Task<int> CreateDocAsync(StockDoc doc, List<(int productId, int qty, decimal unitPrice, string? lot)> lines)
    {
        doc.Code = $"{Prefix(doc.Type)}{DateTime.Now:yyMMdd}-{await db.Docs.CountAsync() + 1:D3}";
        doc.Status = DocStatus.Draft;
        foreach (var (pid, qty, price, lot) in lines.Where(l => l.productId > 0 && l.qty > 0))
            doc.Lines.Add(new StockDocLine { ProductId = pid, Quantity = qty, UnitPrice = price, LotNo = lot });
        db.Docs.Add(doc);
        await db.SaveChangesAsync();
        return doc.Id;
    }

    public async Task<(bool ok, string msg)> PostDocAsync(int id)
    {
        var doc = await db.Docs.Include(d => d.Lines).ThenInclude(l => l.Product).FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null) return (false, "Không tìm thấy phiếu.");
        if (doc.Status != DocStatus.Draft) return (false, "Phiếu không ở trạng thái Nháp.");
        if (doc.Lines.Count == 0) return (false, "Phiếu chưa có dòng hàng.");

        // Kiểm tra tồn đủ khi Xuất/Chuyển — gom nhóm theo ProductId tránh lọt xuất âm tồn khi có >=2 dòng cùng SP
        if (doc.Type is DocType.Out or DocType.Transfer && doc.FromWarehouseId is { } fromWh)
        {
            var bal = await BalancesAsync(fromWh);
            var balMap = bal.ToDictionary(x => x.ProductId, x => x.Qty);
            foreach (var grp in doc.Lines.GroupBy(l => l.ProductId))
            {
                var totalReq = grp.Sum(l => l.Quantity);
                balMap.TryGetValue(grp.Key, out var have);
                if (totalReq > have)
                {
                    var pName = grp.First().Product?.Name ?? grp.Key.ToString();
                    return (false, $"Không đủ tồn: {pName} cần {totalReq}, còn {have}.");
                }
            }
        }
        doc.Status = DocStatus.Posted;
        doc.ApprovedAt = DateTime.Now;
        doc.ApprovedBy ??= string.IsNullOrWhiteSpace(doc.CreatedBy) ? "system" : doc.CreatedBy;
        foreach (var l in doc.Lines) l.StatusDtl = "APPROVE";
        await db.SaveChangesAsync();
        await RecordTraceAsync(doc);   // tích hợp: ghi sự kiện truy xuất nguồn gốc (best-effort)
        await IssueStampsAsync(doc);   // tích hợp: nhập kho → phát lô tem chính hãng (best-effort)
        return (true, $"Đã ghi sổ phiếu {doc.Code}.");
    }

    public async Task CancelDocAsync(int id)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id) ?? throw new KeyNotFoundException();
        doc.Status = DocStatus.Cancelled;
        doc.CancelledAt = DateTime.Now;
        foreach (var l in doc.Lines) l.StatusDtl = "CANCEL";
        await db.SaveChangesAsync();
    }

    /// <summary>Tồn kho tính từ các phiếu ĐÃ GHI SỔ (In:+To, Out:-From, Transfer:-From+To).</summary>
    public async Task<List<BalanceRow>> BalancesAsync(int? warehouseId)
    {
        var docs = await db.Docs.Where(d => d.Status == DocStatus.Posted).Include(d => d.Lines).ThenInclude(l => l.Product).ToListAsync();
        var whs = await db.Warehouses.ToDictionaryAsync(w => w.Id, w => w);
        var map = new Dictionary<(int wh, int pid), int>();
        void Add(int wh, int pid, int q) { map.TryGetValue((wh, pid), out var cur); map[(wh, pid)] = cur + q; }
        foreach (var d in docs)
            foreach (var l in d.Lines)
            {
                if (d.Type == DocType.In && d.ToWarehouseId is { } to) Add(to, l.ProductId, l.Quantity);
                else if (d.Type == DocType.Out && d.FromWarehouseId is { } fr) Add(fr, l.ProductId, -l.Quantity);
                else if (d.Type == DocType.Transfer)
                {
                    if (d.FromWarehouseId is { } f) Add(f, l.ProductId, -l.Quantity);
                    if (d.ToWarehouseId is { } t) Add(t, l.ProductId, l.Quantity);
                }
            }
        var products = await db.Products.ToDictionaryAsync(p => p.Id, p => p);
        var rows = new List<BalanceRow>();
        foreach (var ((wh, pid), qty) in map)
        {
            if (warehouseId.HasValue && wh != warehouseId.Value) continue;
            if (qty == 0) continue;
            if (!whs.TryGetValue(wh, out var w) || !products.TryGetValue(pid, out var p)) continue;
            rows.Add(new BalanceRow(wh, w.Name, pid, p.Code, p.Name, p.Uom, qty, p.MinStock, p.CostPrice, qty * p.CostPrice));
        }
        return rows.OrderBy(r => r.Warehouse).ThenBy(r => r.ProductCode).ToList();
    }

    public async Task<WmsDash> DashboardAsync()
    {
        var balances = await BalancesAsync(null);
        return new WmsDash(
            await db.Warehouses.CountAsync(),
            await db.Products.CountAsync(),
            await db.Docs.CountAsync(d => d.Status == DocStatus.Posted),
            await db.Docs.CountAsync(d => d.Status == DocStatus.Draft),
            balances.Sum(b => b.Qty),
            balances.Count(b => b.MinStock > 0 && b.Qty <= b.MinStock),
            balances.Sum(b => b.Value));
    }

    private static string Prefix(DocType t) => t switch { DocType.In => "PN", DocType.Out => "PX", DocType.Transfer => "PC", _ => "PK" };
}
