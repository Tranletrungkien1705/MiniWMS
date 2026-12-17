using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using VinaCore.Core;
using VinaCore.Core.Copilot;

namespace MiniWMS.Services;

public static class WmsPlatformRegistration
{
    public static IServiceCollection AddMiniWmsVinaPlatform(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<IVinaCopilotTool, WmsCheckStockFefoTool>();
        services.AddSingleton<IVinaCopilotTool, WmsCreateStockReceiptDraftTool>();
        services.AddSingleton<IVinaCopilotTool, WmsListLowStockAlertsTool>();
        services.AddSingleton<IVinaCopilotTool, WmsSearchPrintTemplatesTool>();

        services.AddVinaCorePlatform(opts =>
        {
            opts.ConnectionString = connectionString;
            opts.SystemCode = "MiniWMS";
            opts.Persona = new VinaCopilotPersona(
                BotName: "WmsCopilot",
                SystemCode: "MiniWMS",
                RoleTitle: "Trợ lý Thủ kho & QL Kho vận",
                WelcomeMessage: "Xin chào! Tôi là WmsCopilot — trợ lý điều hành kho SkyCIC WMS Pro. Bạn có thể kiểm tra tồn FEFO, quét cảnh báo thiếu hàng/cận hạn, tìm mẫu in InvF_TempPrint hoặc tạo phiếu nhập kho nháp (luôn có Thẻ Xác Nhận).",
                SuggestedPrompts:
                [
                    "Tìm mẫu in phiếu xuất InvF_TempPrint",
                    "Kiểm tra tồn kho FEFO sắp hết hạn",
                    "Cảnh báo hàng tồn thấp dưới định mức",
                    "Tạo phiếu nhập kho nháp 10 cái lọc dầu"
                ],
                SystemInstruction: "Luôn trả lời dựa trên dữ liệu tồn kho, lô FEFO, cảnh báo min-stock và mẫu in thực tế của MiniWMS.");
            opts.ResolveActor = WmsActorAuth.ResolveActor;
        });

        return services;
    }
}

internal static class WmsToolHelpers
{
    public static string GetString(IReadOnlyDictionary<string, object?> args, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null)
            {
                var s = val.ToString()?.Trim();
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        return string.Empty;
    }

    public static int GetInt(IReadOnlyDictionary<string, object?> args, int fallback, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null && int.TryParse(val.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
            {
                return parsed;
            }
        }
        return fallback;
    }

    public static string? StripFilterNoise(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        var q = query.Trim();
        var norm = VinaVietnameseIntentRouter.Normalize(q);
        // If query is just a generic command sentence without a specific code/product term, return null to list top records
        string[] genericPhrases =
        [
            "kiem tra ton kho fefo",
            "ton kho fefo",
            "sap het han",
            "canh bao ton thap",
            "hang sap het",
            "duoi dinh muc",
            "mau in",
            "invf_tempprint"
        ];
        if (genericPhrases.Any(p => norm == p || (norm.Length < 45 && norm.Contains(p, StringComparison.Ordinal) && !norm.Any(char.IsDigit))))
        {
            return null;
        }
        return q;
    }
}

public sealed class WmsCheckStockFefoTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "check_stock_fefo";
    public string DisplayName => "Kiểm tra tồn kho & Lô FEFO";
    public string Description => "Tra cứu số lượng tồn kho thực tế và thứ tự ưu tiên xuất theo lô / hạn sử dụng (FEFO).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Thủ kho", "QL Kho vận", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Mã hàng, tên hàng hoặc số lô cần kiểm tra (tùy chọn)", false),
        new("code", "string", "Mã SKU hoặc mã lô cụ thể (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["fefo", "ton kho", "het han", "kiem tra ton", "so lo", "check stock", "lo hang", "hsd"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var wms = scope.ServiceProvider.GetRequiredService<IWmsService>();

        var code = WmsToolHelpers.GetString(arguments, "code");
        var rawQuery = WmsToolHelpers.GetString(arguments, "query");
        var kw = !string.IsNullOrEmpty(code) ? code : (WmsToolHelpers.StripFilterNoise(rawQuery) ?? string.Empty);

        var today = DateTime.Today;
        var lotQuery = db.InvBalanceLots.AsNoTracking()
            .Include(l => l.Warehouse)
            .Include(l => l.Product)
            .Where(l => l.QtyAvailOk > 0);

        if (!string.IsNullOrWhiteSpace(kw))
        {
            var kLower = kw.ToLowerInvariant();
            lotQuery = lotQuery.Where(l =>
                l.ProductLotNo.ToLower().Contains(kLower) ||
                (l.Product != null && (l.Product.Code.ToLower().Contains(kLower) || l.Product.Name.ToLower().Contains(kLower))) ||
                (l.Warehouse != null && (l.Warehouse.Code.ToLower().Contains(kLower) || l.Warehouse.Name.ToLower().Contains(kLower))));
        }

        var lots = await lotQuery
            .AsNoTracking()
            .OrderBy(l => l.ExpiredDate ?? DateTime.MaxValue)
            .ThenBy(l => l.ProductionDate ?? DateTime.MaxValue)
            .Take(12)
            .ToListAsync(ct);

        if (lots.Count > 0)
        {
            var rows = lots.Select(l =>
            {
                var days = l.ExpiredDate.HasValue ? (int?)(l.ExpiredDate.Value.Date - today).TotalDays : null;
                var hsdText = l.ExpiredDate.HasValue ? l.ExpiredDate.Value.ToString("dd/MM/yyyy") : "Không HSD";
                var daysText = days.HasValue ? (days.Value < 0 ? $"Quá hạn {-days.Value}d" : $"{days.Value} ngày") : "—";
                return (IReadOnlyList<string>)
                [
                    l.Warehouse?.Code ?? l.InvCode,
                    l.Product?.Code ?? $"SP-{l.ProductId}",
                    l.Product?.Name ?? "—",
                    l.ProductLotNo,
                    hsdText,
                    daysText,
                    l.QtyAvailOk.ToString("N0", CultureInfo.InvariantCulture)
                ];
            }).ToList();

            var expiringCount = lots.Count(l => l.ExpiredDate.HasValue && (l.ExpiredDate.Value.Date - today).TotalDays <= 60);
            return new CopilotToolResult(
                Summary: $"Tìm thấy {lots.Count} lô tồn khả dụng theo thứ tự FEFO (ưu tiên xuất trước HSD gần nhất; có {expiringCount} lô cận hạn <= 60 ngày).",
                Table: new CopilotTableData("Tồn kho & Ưu tiên xuất FEFO", ["Kho", "Mã hàng", "Tên hàng", "Số lô", "HSD", "Còn lại", "SL Khả dụng"], rows),
                ExportLinks:
                [
                    new CopilotExportLink("Xuất Excel Tồn kho", "xlsx", "/api/v1/export/inventory.xlsx"),
                    new CopilotExportLink("In PDF Tồn kho", "pdf", "/api/v1/export/inventory.pdf")
                ]);
        }

        var balances = await wms.BalancesAsync(null);
        if (!string.IsNullOrWhiteSpace(kw))
        {
            balances = balances.Where(b =>
                b.ProductCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.ProductName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                b.Warehouse.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var topBal = balances.Take(12).ToList();
        var balRows = topBal.Select(b => (IReadOnlyList<string>)
        [
            b.Warehouse,
            b.ProductCode,
            b.ProductName,
            b.Uom,
            b.Qty.ToString("N0", CultureInfo.InvariantCulture),
            b.MinStock.ToString("N0", CultureInfo.InvariantCulture)
        ]).ToList();

        return new CopilotToolResult(
            Summary: topBal.Count > 0
                ? $"Tổng hợp {topBal.Count} dòng tồn kho hiện hành (tổng {topBal.Sum(x => x.Qty):N0} đơn vị)."
                : "Không tìm thấy mặt hàng hoặc lô tồn kho phù hợp với điều kiện lọc.",
            Table: topBal.Count > 0
                ? new CopilotTableData("Tồn kho hiện hành", ["Kho", "Mã hàng", "Tên hàng", "ĐVT", "Tồn kho", "Tồn tối thiểu"], balRows)
                : null,
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Tồn kho", "xlsx", "/api/v1/export/inventory.xlsx"),
                new CopilotExportLink("In PDF Tồn kho", "pdf", "/api/v1/export/inventory.pdf")
            ]);
    }
}

public sealed class WmsCreateStockReceiptDraftTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "create_stock_receipt_draft";
    public string DisplayName => "Tạo phiếu nhập kho nháp";
    public string Description => "Khởi tạo phiếu nhập kho (DocType.In) ở trạng thái Nháp trong DB MiniWMS.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Thủ kho", "QL Kho vận", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("code", "string", "Mã vật tư / hàng hóa cần nhập kho", false),
        new("quantity", "integer", "Số lượng nhập kho", true),
        new("query", "string", "Ghi chú hoặc tên hàng hóa cần nhập", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["tao phieu nhap", "nhap kho", "phieu nhap", "du thao nhap", "nhap hang", "stock receipt", "receipt draft"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var wms = scope.ServiceProvider.GetRequiredService<IWmsService>();

        var warehouse = await db.Warehouses.AsNoTracking().OrderBy(w => w.Id).FirstOrDefaultAsync(ct);
        if (warehouse is null)
        {
            return new CopilotToolResult("Không tìm thấy kho hợp lệ trong hệ thống để lập phiếu nhập.");
        }

        var codeArg = WmsToolHelpers.GetString(arguments, "code");
        var queryArg = WmsToolHelpers.GetString(arguments, "query");
        var qty = WmsToolHelpers.GetInt(arguments, 10, "quantity", "qty");

        Product? product = null;
        if (!string.IsNullOrWhiteSpace(codeArg))
        {
            var cLower = codeArg.ToLowerInvariant();
            product = await db.Products.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code.ToLower() == cLower || p.Code.ToLower().Contains(cLower), ct);
        }

        if (product is null && !string.IsNullOrWhiteSpace(queryArg))
        {
            var normPrompt = VinaVietnameseIntentRouter.Normalize(queryArg);
            var allProds = await db.Products.AsNoTracking().OrderBy(p => p.Id).Take(50).ToListAsync(ct);
            product = allProds.FirstOrDefault(p =>
                normPrompt.Contains(VinaVietnameseIntentRouter.Normalize(p.Code), StringComparison.Ordinal) ||
                normPrompt.Contains(VinaVietnameseIntentRouter.Normalize(p.Name), StringComparison.Ordinal));

            if (product is null)
            {
                var tokens = normPrompt.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Where(t => t.Length >= 3 && !new[] { "tao", "phieu", "nhap", "kho", "nhap", "cai", "chiec", "don" }.Contains(t))
                    .ToList();
                product = allProds.FirstOrDefault(p =>
                {
                    var pNorm = VinaVietnameseIntentRouter.Normalize($"{p.Code} {p.Name}");
                    return tokens.Any(t => pNorm.Contains(t, StringComparison.Ordinal));
                });
            }
        }

        product ??= await db.Products.AsNoTracking().OrderBy(p => p.Id).FirstOrDefaultAsync(ct);
        if (product is null)
        {
            return new CopilotToolResult("Chưa có danh mục hàng hóa trong MiniWMS để tạo phiếu nhập nháp.");
        }

        var doc = new StockDoc
        {
            OrgId = tenant.OrgId,
            Type = DocType.In,
            ToWarehouseId = warehouse.Id,
            PartnerName = "Nhà cung cấp (WmsCopilot)",
            RefNo = $"COP-{DateTime.UtcNow:yyMMddHHmm}",
            Note = string.IsNullOrWhiteSpace(queryArg) ? "Khởi tạo nháp qua WmsCopilot" : $"WmsCopilot: {queryArg}",
            CreatedBy = actor.UserId
        };

        var docId = await wms.CreateDocAsync(doc, [(product.Id, qty, product.CostPrice, $"LOT-{DateTime.UtcNow:yyyyMMdd}")]);
        var created = await wms.GetDocAsync(docId);

        var lineRows = new List<IReadOnlyList<string>>
        {
            new[]
            {
                created?.Code ?? $"PN-{docId}",
                warehouse.Name,
                $"{product.Code} - {product.Name}",
                qty.ToString("N0", CultureInfo.InvariantCulture),
                (qty * product.CostPrice).ToString("N0", CultureInfo.InvariantCulture) + " đ",
                "Nháp (Draft)"
            }
        };

        return new CopilotToolResult(
            Summary: $"Đã tạo thành công phiếu nhập kho nháp {created?.Code} tại kho {warehouse.Name} ({qty} {product.Uom} {product.Name}).",
            Table: new CopilotTableData("Phiếu nhập kho vừa khởi tạo", ["Số phiếu", "Kho nhận", "Hàng hóa", "SL", "Giá trị dự kiến", "Trạng thái"], lineRows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Nhập kho", "xlsx", "/api/v1/export/inventory.xlsx"),
                new CopilotExportLink("In PDF Phiếu", "pdf", "/api/v1/export/inventory.pdf")
            ],
            EntityCode: created?.Code ?? doc.Code);
    }
}

public sealed class WmsListLowStockAlertsTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "list_low_stock_alerts";
    public string DisplayName => "Cảnh báo tồn thấp & Cận hạn";
    public string Description => "Quét danh sách hàng hóa tồn dưới mức tối thiểu (MinStock) và các lô sắp hết hạn trong 30 ngày.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Thủ kho", "QL Kho vận", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Từ khóa lọc kho hoặc mã hàng (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["canh bao", "sap het", "duoi dinh muc", "low stock", "min stock", "ton thap", "thieu hang"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var wms = scope.ServiceProvider.GetRequiredService<IWmsService>();

        var balances = await wms.BalancesAsync(null);
        var lowBalances = balances
            .Where(b => (b.MinStock > 0 && b.Qty <= b.MinStock) || b.Qty <= 10)
            .OrderBy(b => b.Qty - b.MinStock)
            .Take(10)
            .ToList();

        var cutoff = DateTime.Today.AddDays(30);
        var expiringLots = await db.InvBalanceLots.AsNoTracking()
            .Include(l => l.Product)
            .Include(l => l.Warehouse)
            .Where(l => l.QtyAvailOk > 0 && l.ExpiredDate != null && l.ExpiredDate <= cutoff)
            .OrderBy(l => l.ExpiredDate)
            .AsNoTracking()
            .Take(8)
            .ToListAsync(ct);

        var rows = new List<IReadOnlyList<string>>();
        foreach (var b in lowBalances)
        {
            rows.Add([
                "Tồn thấp",
                b.Warehouse,
                $"{b.ProductCode} · {b.ProductName}",
                $"{b.Qty:N0} / Min {b.MinStock:N0}"
            ]);
        }
        foreach (var l in expiringLots)
        {
            rows.Add([
                "Cận hạn HSD",
                l.Warehouse?.Code ?? l.InvCode,
                $"{l.Product?.Code ?? "SP"} · Lô {l.ProductLotNo}",
                $"HSD {l.ExpiredDate:dd/MM/yyyy} ({l.QtyAvailOk:N0})"
            ]);
        }

        return new CopilotToolResult(
            Summary: $"Phát hiện {lowBalances.Count} mã hàng tồn thấp/dưới định mức và {expiringLots.Count} lô sắp hết hạn trong 30 ngày tới.",
            Table: rows.Count > 0
                ? new CopilotTableData("Cảnh báo vận hành kho", ["Loại cảnh báo", "Kho", "Mặt hàng / Lô", "Chi tiết"], rows)
                : null,
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Cảnh báo", "xlsx", "/api/v1/export/inventory.xlsx"),
                new CopilotExportLink("In PDF Báo cáo Kho", "pdf", "/api/v1/export/inventory.pdf")
            ]);
    }
}

public sealed class WmsSearchPrintTemplatesTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "search_print_templates";
    public string DisplayName => "Tra cứu mẫu in InvF_TempPrint";
    public string Description => "Tìm kiếm biểu mẫu in phiếu nhập/xuất/chuyển kho (InvF_TempPrint) và liên kết tải PDF.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Thủ kho", "QL Kho vận", "Admin", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Tên mẫu in, loại phiếu (PHIEU_NHAP / PHIEU_XUAT) hoặc khổ giấy", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["mau in", "invf_tempprint", "tempprint", "in phieu", "phieu in", "print template", "tem thung"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var raw = WmsToolHelpers.GetString(arguments, "query", "code");
        var norm = VinaVietnameseIntentRouter.Normalize(raw);

        var items = await db.InvFTempPrints.AsNoTracking()
            .Where(x => x.FlagActive)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.TempPrintType)
            .ToListAsync(ct);

        if (norm.Contains("xuat", StringComparison.Ordinal))
        {
            var matched = items.Where(x => x.TempPrintType.Contains("XUAT", StringComparison.OrdinalIgnoreCase)).ToList();
            if (matched.Count > 0) items = matched;
        }
        else if (norm.Contains("nhap", StringComparison.Ordinal))
        {
            var matched = items.Where(x => x.TempPrintType.Contains("NHAP", StringComparison.OrdinalIgnoreCase)).ToList();
            if (matched.Count > 0) items = matched;
        }
        else if (norm.Contains("chuyen", StringComparison.Ordinal))
        {
            var matched = items.Where(x => x.TempPrintType.Contains("CHUYEN", StringComparison.OrdinalIgnoreCase) || x.TempPrintType.Contains("MOVE", StringComparison.OrdinalIgnoreCase)).ToList();
            if (matched.Count > 0) items = matched;
        }

        var top = items.Take(10).ToList();
        var rows = top.Select(t => (IReadOnlyList<string>)
        [
            t.IF_TempPrintNo,
            t.TempPrintType,
            t.IF_TempPrintName,
            $"{t.PaperSize} ({t.Orientation})",
            t.IsDefault ? "Mặc định" : "Phụ"
        ]).ToList();

        var links = top.Take(3)
            .Select(t => new CopilotExportLink($"In PDF {t.IF_TempPrintNo}", "pdf", $"/api/v1/inv-temp-print/{t.Id}/pdf"))
            .ToList();

        return new CopilotToolResult(
            Summary: top.Count > 0
                ? $"Tìm thấy {items.Count} mẫu in InvF_TempPrint đang hoạt động. Bạn có thể bấm tải ngay bản in PDF bên dưới."
                : "Chưa có mẫu in InvF_TempPrint phù hợp.",
            Table: top.Count > 0
                ? new CopilotTableData("Danh sách mẫu in InvF_TempPrint", ["Mã mẫu", "Loại phiếu", "Tên mẫu in", "Khổ giấy", "Trạng thái"], rows)
                : null,
            ExportLinks: links);
    }
}
