using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using VinaCore.Core.Media;

namespace MiniWMS.Services;

// ═════════════════════════════════════════════════════════════════════════════
// DỊCH VỤ THƯ VIỆN TỆP (CKFINDER 1:1) & POPUP CHỌN VẬT TƯ XUẤT KHO (MODAL.CSHTML)
// Tuân thủ nguyên tắc SOLID: tách Interface, DTO bất biến, Service nghiệp vụ, Controller mỏng.
// ═════════════════════════════════════════════════════════════════════════════

#region DTOs

/// <summary>Bộ lọc tìm kiếm tệp tin trong Thư viện Tài liệu kho.</summary>
public sealed class MediaSearchFilter
{
    /// <summary>Thư mục lọc (VD: /ChungTuKho).</summary>
    public string? Folder { get; set; }
    /// <summary>Từ khóa tìm theo tên tệp, mã tham chiếu hoặc ghi chú.</summary>
    public string? Q { get; set; }
    /// <summary>Lọc theo loại đối tượng liên kết.</summary>
    public string? RefEntity { get; set; }
    /// <summary>Trang hiện tại (bắt đầu từ 1).</summary>
    public int Page { get; set; } = 1;
    /// <summary>Số bản ghi mỗi trang.</summary>
    public int PageSize { get; set; } = 30;
}

/// <summary>Dữ liệu đầu vào khi tạo hoặc tải tệp lên Thư viện Tài liệu kho.</summary>
public sealed class MediaUploadInput
{
    /// <summary>Thư mục lưu trữ (mặc định /ChungTuKho).</summary>
    public string? Folder { get; set; }
    /// <summary>Tên tệp tin.</summary>
    public string FileName { get; set; } = "";
    /// <summary>Loại MIME (mặc định application/octet-stream).</summary>
    public string? ContentType { get; set; }
    /// <summary>Kích thước tệp (byte).</summary>
    public long SizeBytes { get; set; }
    /// <summary>Đường dẫn URL ngoài (nếu liên kết URL trực tiếp).</summary>
    public string? UrlPath { get; set; }
    /// <summary>Nội dung mã hóa Base64.</summary>
    public string? ContentBase64 { get; set; }
    /// <summary>Loại thực thể tham chiếu (StockDoc, MstProduct...).</summary>
    public string? RefEntity { get; set; }
    /// <summary>Mã chứng từ / hàng hóa tham chiếu.</summary>
    public string? RefCode { get; set; }
    /// <summary>Ghi chú mô tả tài liệu.</summary>
    public string? Remark { get; set; }
}

/// <summary>Thông tin tóm tắt tệp tin trả về cho giao diện SPA.</summary>
public sealed record MediaFileDto(
    int Id,
    string Folder,
    string FileName,
    string ContentType,
    long SizeBytes,
    string UrlPath,
    string? RefEntity,
    string? RefCode,
    string? Remark,
    DateTime CreatedAt,
    string? CreatedBy);

/// <summary>Thông tin dòng vật tư trong Đơn hàng SO hoặc Lệnh sửa chữa RO phục vụ Modal chọn vật tư xuất kho.</summary>
public sealed record InvOutRefOrderLineDto(
    int ProductId,
    string ProductCode,
    string ProductName,
    string UnitCode,
    decimal QtyRequest,
    decimal QtyOut,
    decimal QtyRemain,
    decimal QtyInv,
    decimal UpSell,
    decimal VatRate,
    string OrderNo,
    string OrderType,
    string? CustomerCode,
    string? CustomerName,
    bool FlagLot,
    bool FlagSerial,
    string? Remark);

#endregion

#region Interfaces

/// <summary>
/// Giao diện dịch vụ Thư viện Tệp &amp; Chứng từ Kho — port 1:1 <c>CKFinder</c>
/// (<c>connector.aspx</c>, <c>standalone.aspx</c>, <c>popup.aspx</c>, <c>popups.aspx</c>).
/// </summary>
public interface IMediaLibraryService
{
    /// <summary>Tìm kiếm và phân trang danh sách tệp theo thư mục và từ khóa.</summary>
    Task<PagedResult<MediaFileDto>> SearchAsync(MediaSearchFilter filter);

    /// <summary>Lấy danh sách thư mục và số lượng tệp trong từng thư mục.</summary>
    Task<List<object>> GetFoldersAsync();

    /// <summary>Lấy thông tin chi tiết tệp kèm nội dung nhị phân để tải về hoặc xem trước.</summary>
    Task<(WmsMediaFile? File, byte[] Bytes, string ContentType)> GetDownloadAsync(int id);

    /// <summary>Tạo mới hoặc tải lên tệp tài liệu vào thư viện.</summary>
    Task<MediaFileDto> CreateAsync(MediaUploadInput input, string actor);

    /// <summary>Xóa mềm hoặc hủy hiệu lực tệp khỏi thư viện.</summary>
    Task<BizOpResult> DeleteAsync(int id, string actor);
}

/// <summary>
/// Giao diện dịch vụ tra cứu dòng vật tư theo Đơn hàng bán (Ord_OrderSO) và Lệnh sửa chữa (Ser_RO)
/// cho bộ Modal xuất kho — port 1:1 <c>InvF_InventoryOut/Modal.cshtml</c>.
/// </summary>
public interface IInvOutModalService
{
    /// <summary>Lấy danh sách vật tư thuộc Đơn hàng bán SO (kèm SL yêu cầu, SL đã xuất, SL chưa xuất và tồn kho thực tế).</summary>
    Task<List<InvOutRefOrderLineDto>> GetOrderSoLinesAsync(string orderNo, int? warehouseId);

    /// <summary>Lấy danh sách vật tư thuộc Lệnh sửa chữa RO (kèm SL yêu cầu, SL đã xuất, SL chưa xuất và tồn kho thực tế).</summary>
    Task<List<InvOutRefOrderLineDto>> GetSerRoLinesAsync(string roNo, int? warehouseId);

    /// <summary>Lấy nhanh danh sách hàng hóa theo số đơn hàng / RO phục vụ popup ShowProductByOrder.</summary>
    Task<List<InvOutRefOrderLineDto>> GetProductsByOrderAsync(string orderNo, int? warehouseId);
}

#endregion

#region Implementations

/// <summary>
/// Cài đặt dịch vụ Thư viện Tệp &amp; Chứng từ Kho (tương thích SQLite &amp; Neon Postgres).
/// </summary>
public sealed class MediaLibraryService(AppDbContext db) : IMediaLibraryService
{
    private static readonly string[] DefaultFolders = ["/ChungTuKho", "/AnhPhuTung", "/BienBanKiemKe", "/HopDongNCC"];

    /// <summary>Tìm kiếm và phân trang tệp tin theo thư mục, loại đối tượng và từ khóa.</summary>
    public async Task<PagedResult<MediaFileDto>> SearchAsync(MediaSearchFilter filter)
    {
        var query = db.WmsMediaFiles.Where(f => f.FlagActive);
        if (!string.IsNullOrWhiteSpace(filter.Folder) && filter.Folder != "ALL")
        {
            var folder = NormalizeFolder(filter.Folder);
            query = query.Where(f => f.Folder == folder);
        }
        if (!string.IsNullOrWhiteSpace(filter.RefEntity))
        {
            var re = filter.RefEntity.Trim();
            query = query.Where(f => f.RefEntity == re);
        }

        var kw = filter.Q?.Trim();
        if (!string.IsNullOrWhiteSpace(kw))
        {
            var pat = $"%{kw}%";
            query = query.Where(f =>
                EF.Functions.Like(f.FileName, pat) ||
                (f.RefCode != null && EF.Functions.Like(f.RefCode, pat)) ||
                (f.Remark != null && EF.Functions.Like(f.Remark, pat)));
        }

        var list = await query
            .AsNoTracking()
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .ToListAsync();

        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).Select(MapDto).ToList();
        return new PagedResult<MediaFileDto>(items, list.Count, page, pageSize);
    }

    /// <summary>Tổng hợp cây thư mục mặc định và thư mục phát sinh kèm số tệp hiện có.</summary>
    public async Task<List<object>> GetFoldersAsync()
    {
        var counts = await db.WmsMediaFiles
            .Where(f => f.FlagActive)
            .GroupBy(f => f.Folder)
            .Select(g => new { Folder = g.Key, Count = g.Count() })
            .ToListAsync();

        var map = counts.ToDictionary(x => x.Folder, x => x.Count, StringComparer.OrdinalIgnoreCase);
        var allFolders = DefaultFolders.Union(map.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        return allFolders.Select(f => (object)new
        {
            folder = f,
            count = map.TryGetValue(f, out var c) ? c : 0
        }).ToList();
    }

    /// <summary>Trả về byte tệp tin thực tế hoặc bản xem trước SVG nếu tệp seed chưa có payload nhị phân.</summary>
    public async Task<(WmsMediaFile? File, byte[] Bytes, string ContentType)> GetDownloadAsync(int id)
    {
        var file = await db.WmsMediaFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id && f.FlagActive);
        if (file == null) return (null, [], "application/octet-stream");

        if (!string.IsNullOrWhiteSpace(file.ContentBase64))
        {
            try
            {
                return (file, Convert.FromBase64String(file.ContentBase64), file.ContentType);
            }
            catch (Exception ex)
            {
                // fallback bên dưới nếu chuỗi base64 không hợp lệ
                Console.Error.WriteLine($"[MiniWMS.Media] Invalid Base64 payload for file Id={id}, using fallback: {ex.GetType().Name}");
            }
        }
        if (CloudflareR2EdgeUploader.IsCloudflareR2Url(file.UrlPath))
        {
            var r2Bytes = await CloudflareR2EdgeUploader.TryDownloadAsync(file.UrlPath);
            if (r2Bytes != null && r2Bytes.Length > 0)
                return (file, r2Bytes, file.ContentType);
        }

        // Tạo ảnh SVG tóm tắt chứng từ cho bản ghi seed nhẹ DB
        var svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="640" height="400" viewBox="0 0 640 400">
              <rect width="640" height="400" fill="#f8fafc" rx="16"/>
              <rect x="24" y="24" width="592" height="352" fill="#ffffff" stroke="#cbd5e1" stroke-width="2" rx="12"/>
              <rect x="24" y="24" width="592" height="58" fill="#047857" rx="12"/>
              <text x="44" y="60" font-family="Segoe UI, sans-serif" font-size="18" font-weight="700" fill="#ffffff">VinaCore WMS — Chứng từ &amp; Tài liệu Kho</text>
              <text x="44" y="120" font-family="Segoe UI, sans-serif" font-size="16" font-weight="700" fill="#0f172a">{System.Security.SecurityElement.Escape(file.FileName)}</text>
              <text x="44" y="152" font-family="Segoe UI, sans-serif" font-size="13" fill="#475569">Thư mục: {System.Security.SecurityElement.Escape(file.Folder)}</text>
              <text x="44" y="180" font-family="Segoe UI, sans-serif" font-size="13" fill="#475569">Tham chiếu: {System.Security.SecurityElement.Escape(file.RefEntity ?? "WMS")} · {System.Security.SecurityElement.Escape(file.RefCode ?? "—")}</text>
              <text x="44" y="212" font-family="Segoe UI, sans-serif" font-size="13" fill="#334155">Ghi chú: {System.Security.SecurityElement.Escape(file.Remark ?? "Tài liệu lưu trữ điện tử")}</text>
              <text x="44" y="340" font-family="monospace" font-size="12" fill="#64748b">Tải lên bởi: {System.Security.SecurityElement.Escape(file.CreatedBy ?? "system")} · {file.CreatedAt:yyyy-MM-dd HH:mm}</text>
            </svg>
            """;
        return (file, Encoding.UTF8.GetBytes(svg), "image/svg+xml; charset=utf-8");
    }

    /// <summary>Tạo mới bản ghi tệp tin vào thư viện và chuẩn hóa URL tải về.</summary>
    public async Task<MediaFileDto> CreateAsync(MediaUploadInput input, string actor)
    {
        if (string.IsNullOrWhiteSpace(input.FileName))
            throw new SkycicBizException("ErridnInventory.CKFinder_InvalidFileName", "Tên tệp tin không được để trống.");

        var now = DateTime.Now;
        var cleanName = Path.GetFileName(input.FileName.Trim());
        var ct = string.IsNullOrWhiteSpace(input.ContentType) ? "application/octet-stream" : input.ContentType.Trim();
        var urlPath = input.UrlPath?.Trim() ?? "";
        var storedB64 = input.ContentBase64;
        long sizeBytes = input.SizeBytes;

        if (string.IsNullOrWhiteSpace(urlPath) && !string.IsNullOrWhiteSpace(input.ContentBase64))
        {
            try
            {
                var rawB64 = input.ContentBase64.Trim();
                var comma = rawB64.IndexOf(',');
                if (rawB64.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && comma >= 0)
                    rawB64 = rawB64[(comma + 1)..];
                var decoded = Convert.FromBase64String(rawB64);
                if (sizeBytes <= 0) sizeBytes = decoded.LongLength;
                var r2 = await CloudflareR2EdgeUploader.TryUploadAsync(
                    decoded, cleanName, ct, "miniwms", string.IsNullOrWhiteSpace(input.RefCode) ? "wms" : input.RefCode.Trim());
                if (r2.Ok && !string.IsNullOrWhiteSpace(r2.Url))
                {
                    urlPath = r2.Url;
                    storedB64 = null; // Đã đẩy lên Cloudflare R2 Free — giữ DB nhẹ 0 KB blob
                }
            }
            catch (Exception ex)
            {
                // Fallback lưu DB nếu offline hoặc payload không phải base64
                Console.Error.WriteLine($"[MiniWMS.Media] R2 upload fallback to DB for '{cleanName}': {ex.GetType().Name}: {ex.Message}");
            }
        }

        var entity = new WmsMediaFile
        {
            Folder = NormalizeFolder(input.Folder),
            FileName = cleanName,
            ContentType = ct,
            SizeBytes = sizeBytes > 0 ? sizeBytes : (input.ContentBase64?.Length ?? 0) * 3 / 4,
            UrlPath = urlPath,
            ContentBase64 = storedB64,
            RefEntity = input.RefEntity?.Trim(),
            RefCode = input.RefCode?.Trim(),
            Remark = input.Remark?.Trim(),
            FlagActive = true,
            CreatedAt = now,
            CreatedBy = actor,
            LogLuAt = now,
            LogLuBy = actor
        };

        db.WmsMediaFiles.Add(entity);
        await db.SaveChangesAsync();

        if (string.IsNullOrWhiteSpace(entity.UrlPath))
        {
            entity.UrlPath = $"/api/v1/media/{entity.Id}/download";
            await db.SaveChangesAsync();
        }
        return MapDto(entity);
    }

    /// <summary>Xóa mềm tệp tin trong thư viện theo ID.</summary>
    public async Task<BizOpResult> DeleteAsync(int id, string actor)
    {
        var file = await db.WmsMediaFiles.FirstOrDefaultAsync(f => f.Id == id && f.FlagActive);
        if (file == null)
            return new(false, "Không tìm thấy tệp tài liệu.", "ErridnInventory.CKFinder_FileNotFound");
        if (CloudflareR2EdgeUploader.IsCloudflareR2Url(file.UrlPath))
            await CloudflareR2EdgeUploader.TryDeleteAsync(file.UrlPath);
        file.FlagActive = false;
        file.LogLuAt = DateTime.Now;
        file.LogLuBy = actor;
        await db.SaveChangesAsync();
        return new(true, $"Đã xóa tệp '{file.FileName}'.");
    }

    private static string NormalizeFolder(string? folder)
    {
        var f = (folder ?? "/ChungTuKho").Trim();
        if (!f.StartsWith('/')) f = "/" + f;
        return f;
    }

    private static MediaFileDto MapDto(WmsMediaFile f) => new(
        f.Id, f.Folder, f.FileName, f.ContentType, f.SizeBytes,
        string.IsNullOrWhiteSpace(f.UrlPath) ? $"/api/v1/media/{f.Id}/download" : f.UrlPath,
        f.RefEntity, f.RefCode, f.Remark, f.CreatedAt, f.CreatedBy);
}

/// <summary>
/// Cài đặt dịch vụ tra cứu dòng vật tư cho bộ Modal Xuất kho (<c>InvF_InventoryOut/Modal.cshtml</c>).
/// </summary>
public sealed class InvOutModalService(AppDbContext db) : IInvOutModalService
{
    /// <summary>Lấy danh sách dòng hàng hóa của Đơn hàng bán SO và đối chiếu tồn kho + SL đã xuất.</summary>
    public Task<List<InvOutRefOrderLineDto>> GetOrderSoLinesAsync(string orderNo, int? warehouseId)
        => BuildLinesForOrderAsync(orderNo, warehouseId, expectedType: "ORDERSO");

    /// <summary>Lấy danh sách dòng vật tư của Lệnh sửa chữa RO và đối chiếu tồn kho + SL đã xuất.</summary>
    public async Task<List<InvOutRefOrderLineDto>> GetSerRoLinesAsync(string roNo, int? warehouseId)
    {
        var lines = await BuildLinesForOrderAsync(roNo, warehouseId, expectedType: "RO");
        if (lines.Count > 0) return lines;

        // Nếu RO tồn tại trong bảng SerRos nhưng chưa tách dòng SalesOrderLine riêng, gợi ý phụ tùng bảo dưỡng tiêu chuẩn
        var ro = await db.SerRos.FirstOrDefaultAsync(r => r.RoNo == roNo.Trim());
        if (ro == null) return [];

        var stockMap = await GetWarehouseStockMapAsync(warehouseId);
        var defaultParts = await db.Products
            .AsNoTracking()
            .Where(p => p.FlagActive && p.FlagSell)
            .OrderBy(p => p.Id)
            .Take(5)
            .ToListAsync();

        return defaultParts.Select(p =>
        {
            stockMap.TryGetValue(p.Id, out var qtyInv);
            return new InvOutRefOrderLineDto(
                p.Id, p.Code, p.Name, p.Uom,
                2m, 0m, 2m, qtyInv,
                p.SalePrice, p.VatRate,
                ro.RoNo, "RO", ro.CustomerCode, ro.CustomerName,
                p.FlagLot, p.FlagSerial, $"Phụ tùng đề xuất cho {ro.RoNo} ({ro.PlateNo})");
        }).ToList();
    }

    /// <summary>Tra cứu nhanh sản phẩm thuộc đơn hàng bất kỳ (SO hoặc RO).</summary>
    public Task<List<InvOutRefOrderLineDto>> GetProductsByOrderAsync(string orderNo, int? warehouseId)
        => BuildLinesForOrderAsync(orderNo, warehouseId, expectedType: null);

    private async Task<List<InvOutRefOrderLineDto>> BuildLinesForOrderAsync(string orderNo, int? warehouseId, string? expectedType)
    {
        var code = (orderNo ?? "").Trim();
        if (string.IsNullOrEmpty(code)) return [];

        var query = db.SalesOrders
            .Include(o => o.Lines).ThenInclude(l => l.Product)
            .Where(o => o.OrderNo == code);
        if (!string.IsNullOrWhiteSpace(expectedType))
            query = query.Where(o => o.OrderType == expectedType);

        var ord = await query.FirstOrDefaultAsync();
        if (ord == null) return [];

        var targetWhId = warehouseId ?? ord.WarehouseId;
        var stockMap = await GetWarehouseStockMapAsync(targetWhId);

        // Tính tổng SL đã xuất trên các phiếu xuất (tổng hợp trên client để tương thích 100% SQLite & Postgres)
        var issuedRows = await db.DocLines
            .Include(l => l.Doc)
            .Where(l => l.Doc.Type == DocType.Out
                        && l.Doc.Status != DocStatus.Cancelled
                        && (l.Doc.RefNo == ord.OrderNo || l.Doc.OrderNo == ord.OrderNo))
            .Select(l => new { l.ProductId, l.Quantity })
            .ToListAsync();
        var issuedByProd = issuedRows
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => (decimal)x.Quantity));

        return ord.Lines.Select(l =>
        {
            issuedByProd.TryGetValue(l.ProductId, out var qtyOut);
            stockMap.TryGetValue(l.ProductId, out var qtyInv);
            var remain = Math.Max(0m, l.QtyAppr - qtyOut);
            return new InvOutRefOrderLineDto(
                l.ProductId,
                l.Product?.Code ?? "",
                l.Product?.Name ?? "",
                l.UnitCode ?? l.Product?.Uom ?? "cái",
                l.QtyAppr,
                qtyOut,
                remain,
                qtyInv,
                l.UpSell > 0 ? l.UpSell : (l.Product?.SalePrice ?? 0m),
                l.Product?.VatRate ?? 10m,
                ord.OrderNo,
                ord.OrderType,
                ord.CustomerCode,
                ord.CustomerName,
                l.Product?.FlagLot ?? false,
                l.Product?.FlagSerial ?? false,
                l.Remark);
        }).ToList();
    }

    private async Task<Dictionary<int, decimal>> GetWarehouseStockMapAsync(int? warehouseId)
    {
        var docs = await db.Docs
            .AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync();

        var map = new Dictionary<int, decimal>();
        foreach (var d in docs)
        {
            foreach (var l in d.Lines)
            {
                if (d.Type == DocType.In && (!warehouseId.HasValue || d.ToWarehouseId == warehouseId.Value))
                    map[l.ProductId] = map.GetValueOrDefault(l.ProductId) + l.Quantity;
                else if (d.Type == DocType.Out && (!warehouseId.HasValue || d.FromWarehouseId == warehouseId.Value))
                    map[l.ProductId] = map.GetValueOrDefault(l.ProductId) - l.Quantity;
                else if (d.Type == DocType.Transfer)
                {
                    if (!warehouseId.HasValue || d.FromWarehouseId == warehouseId.Value)
                        map[l.ProductId] = map.GetValueOrDefault(l.ProductId) - l.Quantity;
                    if (!warehouseId.HasValue || d.ToWarehouseId == warehouseId.Value)
                        map[l.ProductId] = map.GetValueOrDefault(l.ProductId) + l.Quantity;
                }
            }
        }
        return map;
    }
}

#endregion
