using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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
    // Bắt buộc cấu hình qua biến môi trường; rỗng = bỏ qua đồng bộ (best-effort), không fallback domain cứng.
    private static string TraceUrl => (Environment.GetEnvironmentVariable("TRACE_URL") ?? "").Trim().TrimEnd('/');
    private static string StampUrl => (Environment.GetEnvironmentVariable("STAMP_URL") ?? "").Trim().TrimEnd('/');

    // Nhập kho → phát nguyên lô tem chính hãng cho từng mặt hàng (MiniStamp). Best-effort.
    private async Task IssueStampsAsync(StockDoc doc)
    {
        if (doc.Type != DocType.In) return;
        var line = doc.Lines.FirstOrDefault();
        if (line?.Product == null || line.Quantity <= 0) return;
        if (string.IsNullOrEmpty(StampUrl)) return; // chưa cấu hình STAMP_URL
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
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("IssueStamps best-effort skipped: {0}", ex.Message); }
    }
    private sealed record WhBatchResult(string batchCode, int quantity, string product, string? firstQrId, string? sampleVerifyUrl);

    // Ghi sổ phiếu → ghi sự kiện truy xuất (MiniTrace): Nhập kho→Warehoused(3), Xuất/Chuyển→Shipped(4). Best-effort.
    private async Task RecordTraceAsync(StockDoc doc)
    {
        var line = doc.Lines.FirstOrDefault();
        if (line?.Product == null) return;
        if (string.IsNullOrEmpty(TraceUrl)) return; // chưa cấu hình TRACE_URL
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
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("RecordTrace best-effort skipped: {0}", ex.Message); }
    }
    private sealed record TraceEventResult(string code, bool ok, string msg, string? traceUrl);

    public Task<List<Warehouse>> WarehousesAsync() => db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync();
    public Task<List<Product>> ProductsAsync() => db.Products.AsNoTracking().OrderBy(p => p.Code).ToListAsync();

    // Đồng bộ danh mục từ MiniPIM (nguồn master data) — upsert theo Code.
    public async Task<(int added, int updated, int total)> ImportFromPimAsync()
    {
        var pimUrl = (Environment.GetEnvironmentVariable("PIM_URL") ?? "").Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(pimUrl)) throw new InvalidOperationException("Chưa cấu hình địa chỉ MiniPIM (biến môi trường PIM_URL).");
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
        if (string.IsNullOrWhiteSpace(w.Code)) w.Code = $"KHO{await db.Warehouses.AsNoTracking().CountAsync() + 1:D2}";
        db.Warehouses.Add(w); await db.SaveChangesAsync(); return w.Id;
    }
    public async Task<int> CreateProductAsync(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.Code)) p.Code = $"SP{await db.Products.AsNoTracking().CountAsync() + 1:D4}";
        db.Products.Add(p); await db.SaveChangesAsync(); return p.Id;
    }

    public async Task<List<StockDoc>> DocsAsync(DocType? type, DocStatus? status)
    {
        var q = db.Docs.AsNoTracking().Include(d => d.FromWarehouse).Include(d => d.ToWarehouse).Include(d => d.Lines).AsQueryable();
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
        var prefix = $"{Prefix(doc.Type)}{DateTime.Now:yyMMdd}";
        var seq = await db.Docs.AsNoTracking().CountAsync() + 1;
        var candidate = $"{prefix}-{seq:D3}";
        while (await db.Docs.AsNoTracking().AnyAsync(d => d.Code == candidate))
        {
            seq++;
            candidate = $"{prefix}-{seq:D3}";
        }
        doc.Code = candidate;
        doc.Status = DocStatus.Draft;
        foreach (var (pid, qty, price, lot) in lines.Where(l => l.productId > 0 && l.qty > 0))
            doc.Lines.Add(new StockDocLine { ProductId = pid, Quantity = qty, UnitPrice = price, LotNo = lot });
        db.Docs.Add(doc);
        await db.SaveChangesAsync();
        return doc.Id;
    }

    // Tuần tự hóa ghi sổ trong tiến trình (SQLite không hỗ trợ SELECT ... FOR UPDATE) để chống race condition âm tồn.
    private static readonly SemaphoreSlim PostLock = new(1, 1);

    public async Task<(bool ok, string msg)> PostDocAsync(int id)
    {
        await PostLock.WaitAsync();
        try { return await PostDocCoreAsync(id); }
        finally { PostLock.Release(); }
    }

    private async Task<(bool ok, string msg)> PostDocCoreAsync(int id)
    {
        var useTx = db.Database.IsRelational() && db.Database.CurrentTransaction == null;
        await using var tx = useTx ? await db.Database.BeginTransactionAsync() : null;

        var doc = await db.Docs.Include(d => d.Lines).ThenInclude(l => l.Product).FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null) return (false, "Không tìm thấy phiếu.");
        // Khóa dòng phiếu rồi đọc lại trạng thái: lượt duyệt thứ hai đang chờ không được ghi sổ thêm lần nữa
        var pgTx = db.Database.CurrentTransaction != null && db.Database.IsNpgsql();
        if (pgTx) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"miniwms\".\"Docs\" WHERE \"Id\" = {id} FOR UPDATE");
        if (doc.Status != DocStatus.Draft || await db.Docs.AsNoTracking().Where(d => d.Id == id).Select(d => d.Status).FirstAsync() != DocStatus.Draft)
            return (false, "Phiếu không ở trạng thái Nháp.");
        if (doc.Lines.Count == 0) return (false, "Phiếu chưa có dòng hàng.");
        if ((doc.Type is DocType.Out or DocType.Transfer && doc.FromWarehouseId == null) || (doc.Type is DocType.In or DocType.Transfer && doc.ToWarehouseId == null))
            return (false, "Phiếu chưa chọn kho, không thể ghi sổ.");

        // Kiểm tra tồn đủ khi Xuất/Chuyển bên trong transaction để chặn TOCTOU race làm âm tồn kho
        if (doc.Type is DocType.Out or DocType.Transfer && doc.FromWarehouseId is { } fromWh)
        {
            if (pgTx)
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"miniwms\".\"Warehouses\" WHERE \"Id\" = {fromWh} FOR UPDATE");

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
        // Khóa kỳ kho: không ghi sổ vào ngày thuộc kỳ đã khóa (nếu có bảng kỳ khóa)
        var lockedMsg = await CheckPeriodLockedAsync(doc.Date);
        if (lockedMsg != null) return (false, lockedMsg);

        doc.Status = DocStatus.Posted;
        doc.ApprovedAt = DateTime.Now;
        doc.ApprovedBy ??= string.IsNullOrWhiteSpace(doc.CreatedBy) ? "system" : doc.CreatedBy;
        foreach (var l in doc.Lines) l.StatusDtl = "APPROVE";
        await db.SaveChangesAsync();
        if (tx != null) await tx.CommitAsync();

        await RecordTraceAsync(doc);   // tích hợp: ghi sự kiện truy xuất nguồn gốc (best-effort)
        await IssueStampsAsync(doc);   // tích hợp: nhập kho → phát lô tem chính hãng (best-effort)
        return (true, $"Đã ghi sổ phiếu {doc.Code}.");
    }

    public async Task CancelDocAsync(int id)
    {
        var doc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id) ?? throw new KeyNotFoundException();
        if (doc.Status == DocStatus.Posted)
            throw new InvalidOperationException("Không thể hủy phiếu đã ghi sổ. Vui lòng lập phiếu điều chỉnh/hoàn nhập đối ứng.");
        doc.Status = DocStatus.Cancelled;
        doc.CancelledAt = DateTime.Now;
        foreach (var l in doc.Lines) l.StatusDtl = "CANCEL";
        await db.SaveChangesAsync();
    }

    /// <summary>Tồn kho tính từ các phiếu ĐÃ GHI SỔ (In:+To, Out:-From, Transfer:-From+To) bằng SQL GroupBy + AsNoTracking.</summary>
    public async Task<List<BalanceRow>> BalancesAsync(int? warehouseId)
    {
        var inQ = db.DocLines.AsNoTracking()
            .Where(l => l.Doc != null
                && l.Doc.Status == DocStatus.Posted
                && (l.Doc.Type == DocType.In || l.Doc.Type == DocType.Transfer)
                && l.Doc.ToWarehouseId != null);
        if (warehouseId.HasValue)
            inQ = inQ.Where(l => l.Doc!.ToWarehouseId == warehouseId.Value);

        var inAgg = await inQ
            .GroupBy(l => new { WhId = l.Doc!.ToWarehouseId!.Value, l.ProductId })
            .Select(g => new { g.Key.WhId, g.Key.ProductId, Qty = g.Sum(x => x.Quantity) })
            .ToListAsync();

        var outQ = db.DocLines.AsNoTracking()
            .Where(l => l.Doc != null
                && l.Doc.Status == DocStatus.Posted
                && (l.Doc.Type == DocType.Out || l.Doc.Type == DocType.Transfer)
                && l.Doc.FromWarehouseId != null);
        if (warehouseId.HasValue)
            outQ = outQ.Where(l => l.Doc!.FromWarehouseId == warehouseId.Value);

        var outAgg = await outQ
            .GroupBy(l => new { WhId = l.Doc!.FromWarehouseId!.Value, l.ProductId })
            .Select(g => new { g.Key.WhId, g.Key.ProductId, Qty = g.Sum(x => x.Quantity) })
            .ToListAsync();

        var map = new Dictionary<(int wh, int pid), int>();
        foreach (var item in inAgg)
        {
            map.TryGetValue((item.WhId, item.ProductId), out var cur);
            map[(item.WhId, item.ProductId)] = cur + item.Qty;
        }
        foreach (var item in outAgg)
        {
            map.TryGetValue((item.WhId, item.ProductId), out var cur);
            map[(item.WhId, item.ProductId)] = cur - item.Qty;
        }

        var nonZero = map.Where(kv => kv.Value != 0).ToList();
        if (nonZero.Count == 0) return [];

        var whIds = nonZero.Select(kv => kv.Key.wh).Distinct().ToList();
        var prodIds = nonZero.Select(kv => kv.Key.pid).Distinct().ToList();

        var whs = await db.Warehouses.AsNoTracking()
            .Where(w => whIds.Contains(w.Id))
            .Select(w => new { w.Id, w.Name })
            .ToDictionaryAsync(w => w.Id);

        var products = await db.Products.AsNoTracking()
            .Where(p => prodIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Code, p.Name, p.Uom, p.MinStock, p.CostPrice })
            .ToDictionaryAsync(p => p.Id);

        var rows = new List<BalanceRow>(nonZero.Count);
        foreach (var ((wh, pid), qty) in nonZero)
        {
            if (!whs.TryGetValue(wh, out var w) || !products.TryGetValue(pid, out var p)) continue;
            rows.Add(new BalanceRow(wh, w.Name, pid, p.Code, p.Name, p.Uom, qty, p.MinStock, p.CostPrice, qty * p.CostPrice));
        }
        return rows.OrderBy(r => r.Warehouse).ThenBy(r => r.ProductCode).ToList();
    }

    public async Task<WmsDash> DashboardAsync()
    {
        var balances = await BalancesAsync(null);
        return new WmsDash(
            await db.Warehouses.AsNoTracking().CountAsync(),
            await db.Products.AsNoTracking().CountAsync(),
            await db.Docs.AsNoTracking().CountAsync(d => d.Status == DocStatus.Posted),
            await db.Docs.AsNoTracking().CountAsync(d => d.Status == DocStatus.Draft),
            balances.Sum(b => b.Qty),
            balances.Count(b => b.MinStock > 0 && b.Qty <= b.MinStock),
            balances.Sum(b => b.Value));
    }

    /// <summary>Trả về thông báo lỗi nếu ngày thuộc kỳ đã khóa trong bảng WmsClosing (nếu bảng tồn tại); null nếu được phép.</summary>
    private async Task<string?> CheckPeriodLockedAsync(DateTime date)
    {
        try
        {
            if (!db.Database.IsRelational()) return null;
            var d = date == default ? DateTime.Now : date;
            var isPg = db.Database.IsNpgsql();
            var conn = db.Database.GetDbConnection();
            var wasClosed = conn.State != System.Data.ConnectionState.Open;
            if (wasClosed) await conn.OpenAsync();
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = isPg
                    ? "SELECT COUNT(1) FROM \"miniwms\".\"WmsClosing\" WHERE \"IsLocked\" = TRUE AND \"FromDate\" <= @d AND \"ToDate\" >= @d"
                    : "SELECT COUNT(1) FROM \"WmsClosing\" WHERE \"IsLocked\" = 1 AND \"FromDate\" <= @d AND \"ToDate\" >= @d";
                var p = cmd.CreateParameter(); p.ParameterName = "@d"; p.Value = d.Date; cmd.Parameters.Add(p);
                var tx = db.Database.CurrentTransaction?.GetDbTransaction();
                if (tx != null) cmd.Transaction = tx;
                var n = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                if (n > 0) return $"Kỳ kho chứa ngày {d:dd/MM/yyyy} đã khóa sổ. Không thể ghi sổ phiếu vào kỳ đã khóa.";
            }
            finally { if (wasClosed) await conn.CloseAsync(); }
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("CheckPeriodLocked skipped (no WmsClosing table): {0}", ex.Message); }
        return null;
    }

    private static string Prefix(DocType t) => t switch { DocType.In => "PN", DocType.Out => "PX", DocType.Transfer => "PC", _ => "PK" };
}
