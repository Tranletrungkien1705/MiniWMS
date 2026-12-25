using System.Data.Common;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using VinaCore.Core.Data;

namespace MiniWMS.Endpoints;

public sealed record FefoBinDto(
    string Id,
    int FefoRank,
    string BinCode,
    string Zone,
    string WarehouseName,
    string AbcClass,
    string Sku,
    string ProductName,
    string LotNo,
    string ExpiryDate,
    int DaysToExpiry,
    bool IsExpiringSoon,
    int BookQty,
    int? BlindCountedQty,
    decimal UnitCost,
    int VarianceQty,
    decimal VarianceValue,
    string Status,
    string? LastCountedBy,
    string? LastCountedAtUtc,
    string? ApprovedBy,
    string? ApprovedAtUtc,
    string Note,
    string UpdatedAtUtc);

public sealed record CycleCountAuditDto(
    string Id,
    string AuditCode,
    string BinId,
    string BinCode,
    string Sku,
    string ActionType,
    string Actor,
    int BookQtyBefore,
    int CountedQty,
    int VarianceQty,
    decimal VarianceValue,
    string Note,
    JsonElement Before,
    JsonElement After,
    string CreatedAtUtc);

public sealed record SubmitBlindCountRequest(
    int CountedQty,
    string? Note,
    string? CounterName);

public sealed record BatchApproveBinsRequest(
    List<string> Ids,
    string? Note);

public sealed class CycleCountFefoStore : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private readonly VinaDbConnectionPool _pool;
    private readonly SemaphoreSlim _initGate = new(1, 1);
    private bool _initialized;

    public CycleCountFefoStore(string connectionString)
    {
        _pool = new VinaDbConnectionPool(connectionString);
    }

    public async Task EnsureInitializedAsync(CancellationToken ct = default)
    {
        if (_initialized) return;
        await _initGate.WaitAsync(ct);
        try
        {
            if (_initialized) return;
            await _pool.ExecuteAsync(async conn =>
            {
                await ExecNonQueryAsync(conn, """
                    CREATE TABLE IF NOT EXISTS WmsFefoBins (
                        Id TEXT PRIMARY KEY,
                        BinCode TEXT NOT NULL,
                        Zone TEXT NOT NULL,
                        WarehouseName TEXT NOT NULL,
                        AbcClass TEXT NOT NULL,
                        Sku TEXT NOT NULL,
                        ProductName TEXT NOT NULL,
                        LotNo TEXT NOT NULL,
                        ExpiryDate TEXT NOT NULL,
                        BookQty INTEGER NOT NULL,
                        BlindCountedQty INTEGER NULL,
                        UnitCost DOUBLE PRECISION NOT NULL,
                        VarianceQty INTEGER NOT NULL DEFAULT 0,
                        VarianceValue DOUBLE PRECISION NOT NULL DEFAULT 0,
                        Status TEXT NOT NULL,
                        LastCountedBy TEXT NULL,
                        LastCountedAtUtc TEXT NULL,
                        ApprovedBy TEXT NULL,
                        ApprovedAtUtc TEXT NULL,
                        Note TEXT NOT NULL,
                        UpdatedAtUtc TEXT NOT NULL
                    );
                    """, ct);

                await ExecNonQueryAsync(conn, """
                    CREATE TABLE IF NOT EXISTS WmsCycleCounts (
                        Id TEXT PRIMARY KEY,
                        AuditCode TEXT NOT NULL,
                        BinId TEXT NOT NULL,
                        BinCode TEXT NOT NULL,
                        Sku TEXT NOT NULL,
                        ActionType TEXT NOT NULL,
                        Actor TEXT NOT NULL,
                        BookQtyBefore INTEGER NOT NULL,
                        CountedQty INTEGER NOT NULL,
                        VarianceQty INTEGER NOT NULL,
                        VarianceValue DOUBLE PRECISION NOT NULL,
                        Note TEXT NOT NULL,
                        BeforeJson TEXT NOT NULL,
                        AfterJson TEXT NOT NULL,
                        CreatedAtUtc TEXT NOT NULL
                    );
                    """, ct);

                await SeedBinsIfEmptyAsync(conn, ct);
                await SeedAuditsIfEmptyAsync(conn, ct);
            }, ct);
            _initialized = true;
        }
        finally
        {
            _initGate.Release();
        }
    }

    private async Task SeedBinsIfEmptyAsync(DbConnection conn, CancellationToken ct)
    {
        if (await CountTableAsync(conn, "WmsFefoBins", ct) > 0) return;
        var today = DateTime.UtcNow.Date;
        var nowIso = DateTime.UtcNow.ToString("O");

        var seeds = new (string Id, string Bin, string Zone, string Wh, string Abc, string Sku, string Name, string Lot, int DaysLeft, int Book, int? Counted, decimal Cost, string Status, string? By, string Note)[]
        {
            ("bin-01", "Khu A-01-01", "Khu A · Hàng nhanh", "Kho Tổng Hà Nội", "A", "VT-OIL-5W30", "Dầu nhớt tổng hợp 5W-30 Can 4L", "LOT-26A-01", 8, 120, 116, 485000m, "COUNTED_VARIANCE", "thukho.nam", "Phát hiện thiếu 4 can khi kiểm kê mù ca sáng"),
            ("bin-02", "Khu A-01-02", "Khu A · Hàng nhanh", "Kho Tổng Hà Nội", "A", "VT-FLT-209", "Lọc dầu động cơ Turbo T209", "LOT-26A-04", 14, 240, null, 185000m, "PENDING_COUNT", null, "Ưu tiên xuất FEFO — còn 14 ngày đến hạn kiểm định"),
            ("bin-03", "Khu A-02-01", "Khu A · Hàng nhanh", "Kho Tổng Hà Nội", "A", "VT-BRK-880", "Má phanh gốm cao cấp trước (Bộ)", "LOT-26A-09", 21, 85, 88, 920000m, "COUNTED_VARIANCE", "thukho.lan", "Dư 3 bộ do nhập trả bảo hành chưa chốt sổ"),
            ("bin-04", "Khu A-02-04", "Khu A · Hàng nhanh", "Kho Tổng Hà Nội", "A", "VT-CLN-99", "Dung dịch súc rửa kim phun 350ml", "LOT-26A-11", 26, 310, null, 145000m, "PENDING_COUNT", null, "Cảnh báo hạn dùng dưới 30 ngày — cần đẩy đơn xuất"),
            ("bin-05", "Khu A-03-02", "Khu A · Hàng nhanh", "Kho Miền Nam (HCM)", "A", "VT-BAT-12V", "Ắc quy khô AGM 12V-70Ah", "LOT-26A-15", 29, 64, 62, 2450000m, "COUNTED_VARIANCE", "thukho.minh", "Thiếu 2 bình tại kệ A-03-02, chờ Quản đốc duyệt"),
            ("bin-06", "Khu B-01-01", "Khu B · Tiêu chuẩn", "Kho Tổng Hà Nội", "B", "VT-WPR-24", "Cần gạt mưa Silicone 24 inch", "LOT-26B-02", 42, 410, 410, 130000m, "COUNTED_MATCH", "thukho.nam", "Khớp tuyệt đối giữa sổ sách và đếm mù"),
            ("bin-07", "Khu B-01-05", "Khu B · Tiêu chuẩn", "Kho Tổng Hà Nội", "B", "VT-AIR-330", "Lọc gió điều hòa Than hoạt tính", "LOT-26B-07", 58, 290, null, 210000m, "PENDING_COUNT", null, "Chu kỳ kiểm kê ABC nhóm B (2 tuần/lần)"),
            ("bin-08", "Khu B-02-03", "Khu B · Tiêu chuẩn", "Kho Miền Nam (HCM)", "B", "VT-SPK-IR", "Bugi Iridium Hiệu suất cao (Hộp 4)", "LOT-26B-12", 75, 150, 147, 680000m, "COUNTED_VARIANCE", "thukho.minh", "Thiếu 3 hộp trên khay B-02-03"),
            ("bin-09", "Khu B-03-01", "Khu B · Tiêu chuẩn", "Kho Miền Trung (ĐN)", "B", "VT-CLG-05", "Nước làm mát động cơ Đỏ 5L", "LOT-26B-18", 94, 195, null, 295000m, "PENDING_COUNT", null, "Đợi kiểm kê mù đợt cuối tuần"),
            ("bin-10", "Khu B-04-02", "Khu B · Tiêu chuẩn", "Kho Tổng Hà Nội", "B", "VT-BLT-6PK", "Dây curoa tổng 6PK1880", "LOT-26B-21", 112, 130, 130, 340000m, "APPROVED", "thukho.lan", "Đã đối soát & khóa số dư kỳ kiểm kê"),
            ("bin-11", "Khu C-01-01", "Khu C · Dự phòng", "Kho Miền Trung (ĐN)", "C", "VT-FUS-SET", "Hộp cầu chì ô tô đa năng 120 chiếc", "LOT-26C-03", 145, 520, null, 75000m, "PENDING_COUNT", null, "Nhóm C — kiểm kê định kỳ tháng"),
            ("bin-12", "Khu C-02-04", "Khu C · Dự phòng", "Kho Miền Nam (HCM)", "C", "VT-GLV-NIT", "Găng tay bảo hộ Nitrile (Hộp 100)", "LOT-26C-08", 180, 680, 675, 92000m, "COUNTED_VARIANCE", "thukho.huy", "Hao hụt 5 hộp xuất lẻ cho tổ bảo trì"),
            ("bin-13", "Khu C-03-02", "Khu C · Dự phòng", "Kho Tổng Hà Nội", "C", "VT-CLM-SS", "Đai xiết cổ dê Inox 304 (Túi 50)", "LOT-26C-14", 215, 340, 340, 65000m, "APPROVED", "thukho.nam", "Đã khớp & phê duyệt"),
            ("bin-14", "Khu C-04-02", "Khu C · Dự phòng", "Kho Tổng Hà Nội", "C", "VT-GRS-500", "Mỡ bò chịu nhiệt Lithium 500g", "LOT-26C-19", 240, 210, null, 115000m, "PENDING_COUNT", null, "Sẵn sàng kiểm kê mù"),
        };

        foreach (var s in seeds)
        {
            var varianceQty = s.Counted.HasValue ? s.Counted.Value - s.Book : 0;
            var varianceVal = varianceQty * s.Cost;
            var expStr = today.AddDays(s.DaysLeft).ToString("yyyy-MM-dd");

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO WmsFefoBins
                (Id, BinCode, Zone, WarehouseName, AbcClass, Sku, ProductName, LotNo, ExpiryDate, BookQty, BlindCountedQty, UnitCost, VarianceQty, VarianceValue, Status, LastCountedBy, LastCountedAtUtc, ApprovedBy, ApprovedAtUtc, Note, UpdatedAtUtc)
                VALUES (@id, @bin, @zone, @wh, @abc, @sku, @pname, @lot, @exp, @book, @cnt, @cost, @vqty, @vval, @status, @cby, @cat, @aby, @aat, @note, @upd);
                """;
            VinaDbUtil.AddParameter(cmd, "@id", s.Id);
            VinaDbUtil.AddParameter(cmd, "@bin", s.Bin);
            VinaDbUtil.AddParameter(cmd, "@zone", s.Zone);
            VinaDbUtil.AddParameter(cmd, "@wh", s.Wh);
            VinaDbUtil.AddParameter(cmd, "@abc", s.Abc);
            VinaDbUtil.AddParameter(cmd, "@sku", s.Sku);
            VinaDbUtil.AddParameter(cmd, "@pname", s.Name);
            VinaDbUtil.AddParameter(cmd, "@lot", s.Lot);
            VinaDbUtil.AddParameter(cmd, "@exp", expStr);
            VinaDbUtil.AddParameter(cmd, "@book", s.Book);
            VinaDbUtil.AddParameter(cmd, "@cnt", s.Counted);
            VinaDbUtil.AddParameter(cmd, "@cost", (double)s.Cost);
            VinaDbUtil.AddParameter(cmd, "@vqty", varianceQty);
            VinaDbUtil.AddParameter(cmd, "@vval", (double)varianceVal);
            VinaDbUtil.AddParameter(cmd, "@status", s.Status);
            VinaDbUtil.AddParameter(cmd, "@cby", s.By);
            VinaDbUtil.AddParameter(cmd, "@cat", s.Counted.HasValue ? DateTime.UtcNow.AddHours(-3).ToString("O") : null);
            VinaDbUtil.AddParameter(cmd, "@aby", s.Status == "APPROVED" ? "quanly.kho@vinawms.vn" : null);
            VinaDbUtil.AddParameter(cmd, "@aat", s.Status == "APPROVED" ? DateTime.UtcNow.AddHours(-1).ToString("O") : null);
            VinaDbUtil.AddParameter(cmd, "@note", s.Note);
            VinaDbUtil.AddParameter(cmd, "@upd", nowIso);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private async Task SeedAuditsIfEmptyAsync(DbConnection conn, CancellationToken ct)
    {
        if (await CountTableAsync(conn, "WmsCycleCounts", ct) > 0) return;
        var now = DateTime.UtcNow;

        await InsertAuditAsync(
            conn,
            "CC-2026-001",
            "bin-01",
            "Khu A-01-01",
            "VT-OIL-5W30",
            "BLIND_COUNT",
            "thukho.nam",
            120,
            116,
            -4,
            -1940000m,
            "Kiểm kê mù ca sáng phát hiện hụt 4 can 5W-30.",
            JsonSerializer.Serialize(new { binCode = "Khu A-01-01", bookQty = 120, blindCountedQty = (int?)null, varianceQty = 0, status = "PENDING_COUNT" }, JsonOpts),
            JsonSerializer.Serialize(new { binCode = "Khu A-01-01", bookQty = 120, blindCountedQty = 116, varianceQty = -4, varianceValue = -1940000m, status = "COUNTED_VARIANCE" }, JsonOpts),
            now.AddHours(-3).ToString("O"),
            ct);

        await InsertAuditAsync(
            conn,
            "CC-2026-002",
            "bin-03",
            "Khu A-02-01",
            "VT-BRK-880",
            "BLIND_COUNT",
            "thukho.lan",
            85,
            88,
            3,
            2760000m,
            "Kiểm kê mù phát hiện dư 3 bộ má phanh trả bảo hành.",
            JsonSerializer.Serialize(new { binCode = "Khu A-02-01", bookQty = 85, blindCountedQty = (int?)null, varianceQty = 0, status = "PENDING_COUNT" }, JsonOpts),
            JsonSerializer.Serialize(new { binCode = "Khu A-02-01", bookQty = 85, blindCountedQty = 88, varianceQty = 3, varianceValue = 2760000m, status = "COUNTED_VARIANCE" }, JsonOpts),
            now.AddHours(-2).ToString("O"),
            ct);

        await InsertAuditAsync(
            conn,
            "CC-2026-003",
            "bin-10",
            "Khu B-04-02",
            "VT-BLT-6PK",
            "APPROVE_ADJUSTMENT",
            "quanly.kho@vinawms.vn",
            130,
            130,
            0,
            0m,
            "Phê duyệt kết quả kiểm kê khớp 100% tại Khu B-04-02.",
            JsonSerializer.Serialize(new { binCode = "Khu B-04-02", bookQty = 130, blindCountedQty = 130, varianceQty = 0, status = "COUNTED_MATCH" }, JsonOpts),
            JsonSerializer.Serialize(new { binCode = "Khu B-04-02", bookQty = 130, blindCountedQty = 130, varianceQty = 0, status = "APPROVED" }, JsonOpts),
            now.AddHours(-1).ToString("O"),
            ct);
    }

    public async Task<List<FefoBinDto>> ListBinsAsync(string? q, string? abcClass, string? status, bool expiringOnly, string? zone, CancellationToken ct = default)
    {
        await EnsureInitializedAsync(ct);
        return await _pool.ExecuteAsync(async conn =>
        {
            var all = await ReadAllBinsFefoAsync(conn, ct);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                all = all.Where(b =>
                    b.BinCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    b.Sku.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    b.ProductName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    b.LotNo.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    b.WarehouseName.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (!string.IsNullOrWhiteSpace(abcClass) && !abcClass.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                all = all.Where(b => b.AbcClass.Equals(abcClass.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                all = all.Where(b => b.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (expiringOnly)
            {
                all = all.Where(b => b.IsExpiringSoon).ToList();
            }
            if (!string.IsNullOrWhiteSpace(zone) && !zone.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            {
                all = all.Where(b => b.Zone.Contains(zone.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            }
            return all;
        }, ct);
    }

    public async Task<List<CycleCountAuditDto>> ListAuditsAsync(int limit = 40, CancellationToken ct = default)
    {
        await EnsureInitializedAsync(ct);
        return await _pool.ExecuteAsync(async conn =>
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, AuditCode, BinId, BinCode, Sku, ActionType, Actor, BookQtyBefore, CountedQty, VarianceQty, VarianceValue, Note, BeforeJson, AfterJson, CreatedAtUtc FROM WmsCycleCounts ORDER BY CreatedAtUtc DESC;";
            var list = new List<CycleCountAuditDto>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct) && list.Count < limit)
            {
                list.Add(ReadAudit(reader));
            }
            return list;
        }, ct);
    }

    public async Task<(FefoBinDto? Bin, CycleCountAuditDto? Audit, string? Error)> SubmitBlindCountAsync(
        string id,
        SubmitBlindCountRequest req,
        string actor,
        CancellationToken ct = default)
    {
        if (req.CountedQty < 0) return (null, null, "Số lượng kiểm kê mù không được âm.");
        await EnsureInitializedAsync(ct);

        return await _pool.ExecuteAsync<(FefoBinDto?, CycleCountAuditDto?, string?)>(async conn =>
        {
            var existing = await GetBinByIdAsync(conn, id, ct);
            if (existing is null) return (null, null, "Không tìm thấy vị trí Bin/Rack cần kiểm kê.");

            var counter = !string.IsNullOrWhiteSpace(req.CounterName) ? req.CounterName.Trim() : actor;
            var varianceQty = req.CountedQty - existing.BookQty;
            var varianceValue = varianceQty * existing.UnitCost;
            var nextStatus = varianceQty == 0 ? "COUNTED_MATCH" : "COUNTED_VARIANCE";
            var nowIso = DateTime.UtcNow.ToString("O");
            var note = string.IsNullOrWhiteSpace(req.Note)
                ? (varianceQty == 0 ? "Kiểm kê mù khớp sổ sách 100%" : $"Chênh lệch kiểm kê mù {(varianceQty > 0 ? "+" : "")}{varianceQty} đơn vị")
                : req.Note.Trim();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE WmsFefoBins
                SET BlindCountedQty = @cnt,
                    VarianceQty = @vqty,
                    VarianceValue = @vval,
                    Status = @status,
                    LastCountedBy = @by,
                    LastCountedAtUtc = @at,
                    Note = @note,
                    UpdatedAtUtc = @at
                WHERE Id = @id;
                """;
            VinaDbUtil.AddParameter(cmd, "@cnt", req.CountedQty);
            VinaDbUtil.AddParameter(cmd, "@vqty", varianceQty);
            VinaDbUtil.AddParameter(cmd, "@vval", (double)varianceValue);
            VinaDbUtil.AddParameter(cmd, "@status", nextStatus);
            VinaDbUtil.AddParameter(cmd, "@by", counter);
            VinaDbUtil.AddParameter(cmd, "@at", nowIso);
            VinaDbUtil.AddParameter(cmd, "@note", note);
            VinaDbUtil.AddParameter(cmd, "@id", id);
            await cmd.ExecuteNonQueryAsync(ct);

            var beforeJson = JsonSerializer.Serialize(new
            {
                binCode = existing.BinCode,
                sku = existing.Sku,
                bookQty = existing.BookQty,
                blindCountedQty = existing.BlindCountedQty,
                varianceQty = existing.VarianceQty,
                varianceValue = existing.VarianceValue,
                status = existing.Status
            }, JsonOpts);
            var afterJson = JsonSerializer.Serialize(new
            {
                binCode = existing.BinCode,
                sku = existing.Sku,
                bookQty = existing.BookQty,
                blindCountedQty = req.CountedQty,
                varianceQty,
                varianceValue,
                status = nextStatus,
                countedBy = counter
            }, JsonOpts);

            var auditCode = $"CC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100, 999)}";
            var auditId = await InsertAuditAsync(
                conn,
                auditCode,
                existing.Id,
                existing.BinCode,
                existing.Sku,
                "BLIND_COUNT",
                counter,
                existing.BookQty,
                req.CountedQty,
                varianceQty,
                varianceValue,
                note,
                beforeJson,
                afterJson,
                nowIso,
                ct);

            var updated = await GetBinByIdAsync(conn, id, ct);
            var audit = await GetAuditByIdAsync(conn, auditId, ct);
            return (updated, audit, null);
        }, ct);
    }

    public async Task<(List<FefoBinDto> ApprovedBins, List<CycleCountAuditDto> Audits)> BatchApproveAsync(
        IReadOnlyList<string> ids,
        string? note,
        string actor,
        CancellationToken ct = default)
    {
        await EnsureInitializedAsync(ct);
        return await _pool.ExecuteAsync(async conn =>
        {
            var approved = new List<FefoBinDto>();
            var audits = new List<CycleCountAuditDto>();
            var nowIso = DateTime.UtcNow.ToString("O");

            foreach (var id in ids.Distinct())
            {
                var existing = await GetBinByIdAsync(conn, id, ct);
                if (existing is null) continue;

                var targetQty = existing.BlindCountedQty ?? existing.BookQty;
                var deltaQty = targetQty - existing.BookQty;
                var deltaValue = deltaQty * existing.UnitCost;
                var finalNote = string.IsNullOrWhiteSpace(note)
                    ? $"Phê duyệt điều chỉnh tồn kho từ {existing.BookQty} -> {targetQty} (chênh lệch {(deltaQty > 0 ? "+" : "")}{deltaQty})"
                    : note.Trim();

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    UPDATE WmsFefoBins
                    SET BookQty = @newBook,
                        BlindCountedQty = @newBook,
                        VarianceQty = 0,
                        VarianceValue = 0,
                        Status = 'APPROVED',
                        ApprovedBy = @by,
                        ApprovedAtUtc = @at,
                        Note = @note,
                        UpdatedAtUtc = @at
                    WHERE Id = @id;
                    """;
                VinaDbUtil.AddParameter(cmd, "@newBook", targetQty);
                VinaDbUtil.AddParameter(cmd, "@by", actor);
                VinaDbUtil.AddParameter(cmd, "@at", nowIso);
                VinaDbUtil.AddParameter(cmd, "@note", finalNote);
                VinaDbUtil.AddParameter(cmd, "@id", id);
                await cmd.ExecuteNonQueryAsync(ct);

                var beforeJson = JsonSerializer.Serialize(new
                {
                    binCode = existing.BinCode,
                    sku = existing.Sku,
                    bookQty = existing.BookQty,
                    blindCountedQty = existing.BlindCountedQty,
                    varianceQty = existing.VarianceQty,
                    varianceValue = existing.VarianceValue,
                    status = existing.Status
                }, JsonOpts);
                var afterJson = JsonSerializer.Serialize(new
                {
                    binCode = existing.BinCode,
                    sku = existing.Sku,
                    bookQty = targetQty,
                    blindCountedQty = targetQty,
                    varianceQty = 0,
                    varianceValue = 0m,
                    status = "APPROVED",
                    approvedBy = actor
                }, JsonOpts);

                var auditCode = $"APR-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100, 999)}";
                var auditId = await InsertAuditAsync(
                    conn,
                    auditCode,
                    existing.Id,
                    existing.BinCode,
                    existing.Sku,
                    "APPROVE_ADJUSTMENT",
                    actor,
                    existing.BookQty,
                    targetQty,
                    deltaQty,
                    deltaValue,
                    finalNote,
                    beforeJson,
                    afterJson,
                    nowIso,
                    ct);

                var updated = await GetBinByIdAsync(conn, id, ct);
                if (updated is not null) approved.Add(updated);
                var audit = await GetAuditByIdAsync(conn, auditId, ct);
                if (audit is not null) audits.Add(audit);
            }

            return (approved, audits);
        }, ct);
    }

    private static async Task<List<FefoBinDto>> ReadAllBinsFefoAsync(DbConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, BinCode, Zone, WarehouseName, AbcClass, Sku, ProductName, LotNo, ExpiryDate,
                   BookQty, BlindCountedQty, UnitCost, VarianceQty, VarianceValue, Status,
                   LastCountedBy, LastCountedAtUtc, ApprovedBy, ApprovedAtUtc, Note, UpdatedAtUtc
            FROM WmsFefoBins
            ORDER BY ExpiryDate ASC, AbcClass ASC, BinCode ASC;
            """;
        var list = new List<FefoBinDto>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var rank = 1;
        while (await reader.ReadAsync(ct))
        {
            list.Add(ReadBin(reader, rank++));
        }
        return list;
    }

    private static async Task<FefoBinDto?> GetBinByIdAsync(DbConnection conn, string id, CancellationToken ct)
    {
        var all = await ReadAllBinsFefoAsync(conn, ct);
        return all.FirstOrDefault(b => b.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task<CycleCountAuditDto?> GetAuditByIdAsync(DbConnection conn, string id, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, AuditCode, BinId, BinCode, Sku, ActionType, Actor, BookQtyBefore, CountedQty, VarianceQty, VarianceValue, Note, BeforeJson, AfterJson, CreatedAtUtc FROM WmsCycleCounts WHERE Id = @id;";
        VinaDbUtil.AddParameter(cmd, "@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadAudit(reader) : null;
    }

    private static async Task<string> InsertAuditAsync(
        DbConnection conn,
        string auditCode,
        string binId,
        string binCode,
        string sku,
        string actionType,
        string actor,
        int bookBefore,
        int countedQty,
        int varianceQty,
        decimal varianceValue,
        string note,
        string beforeJson,
        string afterJson,
        string createdAtUtc,
        CancellationToken ct)
    {
        var id = "cc-" + Guid.NewGuid().ToString("N")[..10];
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO WmsCycleCounts
            (Id, AuditCode, BinId, BinCode, Sku, ActionType, Actor, BookQtyBefore, CountedQty, VarianceQty, VarianceValue, Note, BeforeJson, AfterJson, CreatedAtUtc)
            VALUES (@id, @code, @bid, @bcode, @sku, @act, @actor, @bqty, @cqty, @vqty, @vval, @note, @bjson, @ajson, @at);
            """;
        VinaDbUtil.AddParameter(cmd, "@id", id);
        VinaDbUtil.AddParameter(cmd, "@code", auditCode);
        VinaDbUtil.AddParameter(cmd, "@bid", binId);
        VinaDbUtil.AddParameter(cmd, "@bcode", binCode);
        VinaDbUtil.AddParameter(cmd, "@sku", sku);
        VinaDbUtil.AddParameter(cmd, "@act", actionType);
        VinaDbUtil.AddParameter(cmd, "@actor", actor);
        VinaDbUtil.AddParameter(cmd, "@bqty", bookBefore);
        VinaDbUtil.AddParameter(cmd, "@cqty", countedQty);
        VinaDbUtil.AddParameter(cmd, "@vqty", varianceQty);
        VinaDbUtil.AddParameter(cmd, "@vval", (double)varianceValue);
        VinaDbUtil.AddParameter(cmd, "@note", note);
        VinaDbUtil.AddParameter(cmd, "@bjson", beforeJson);
        VinaDbUtil.AddParameter(cmd, "@ajson", afterJson);
        VinaDbUtil.AddParameter(cmd, "@at", createdAtUtc);
        await cmd.ExecuteNonQueryAsync(ct);
        return id;
    }

    private static FefoBinDto ReadBin(DbDataReader r, int fefoRank)
    {
        var expStr = r.GetString(8);
        var daysLeft = DateTime.TryParseExact(expStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expDate)
            ? (int)(expDate.Date - DateTime.UtcNow.Date).TotalDays
            : 90;

        return new FefoBinDto(
            Id: r.GetString(0),
            FefoRank: fefoRank,
            BinCode: r.GetString(1),
            Zone: r.GetString(2),
            WarehouseName: r.GetString(3),
            AbcClass: r.GetString(4),
            Sku: r.GetString(5),
            ProductName: r.GetString(6),
            LotNo: r.GetString(7),
            ExpiryDate: expStr,
            DaysToExpiry: daysLeft,
            IsExpiringSoon: daysLeft <= 30,
            BookQty: r.GetInt32(9),
            BlindCountedQty: r.IsDBNull(10) ? null : r.GetInt32(10),
            UnitCost: Convert.ToDecimal(r.GetValue(11), CultureInfo.InvariantCulture),
            VarianceQty: r.GetInt32(12),
            VarianceValue: Convert.ToDecimal(r.GetValue(13), CultureInfo.InvariantCulture),
            Status: r.GetString(14),
            LastCountedBy: r.IsDBNull(15) ? null : r.GetString(15),
            LastCountedAtUtc: r.IsDBNull(16) ? null : r.GetString(16),
            ApprovedBy: r.IsDBNull(17) ? null : r.GetString(17),
            ApprovedAtUtc: r.IsDBNull(18) ? null : r.GetString(18),
            Note: r.GetString(19),
            UpdatedAtUtc: r.GetString(20));
    }

    private static CycleCountAuditDto ReadAudit(DbDataReader r)
    {
        using var bDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(r.GetString(12)) ? "{}" : r.GetString(12));
        using var aDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(r.GetString(13)) ? "{}" : r.GetString(13));
        return new CycleCountAuditDto(
            Id: r.GetString(0),
            AuditCode: r.GetString(1),
            BinId: r.GetString(2),
            BinCode: r.GetString(3),
            Sku: r.GetString(4),
            ActionType: r.GetString(5),
            Actor: r.GetString(6),
            BookQtyBefore: r.GetInt32(7),
            CountedQty: r.GetInt32(8),
            VarianceQty: r.GetInt32(9),
            VarianceValue: Convert.ToDecimal(r.GetValue(10), CultureInfo.InvariantCulture),
            Note: r.GetString(11),
            Before: bDoc.RootElement.Clone(),
            After: aDoc.RootElement.Clone(),
            CreatedAtUtc: r.GetString(14));
    }

    private static async Task ExecNonQueryAsync(DbConnection conn, string sql, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<long> CountTableAsync(DbConnection conn, string table, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = table switch
        {
            "WmsFefoBins" => "SELECT COUNT(*) FROM WmsFefoBins;",
            "WmsCycleCounts" => "SELECT COUNT(*) FROM WmsCycleCounts;",
            _ => throw new ArgumentOutOfRangeException(nameof(table), table, "Unsupported table name.")
        };
        var scalar = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt64(scalar, CultureInfo.InvariantCulture);
    }

    public async ValueTask DisposeAsync()
    {
        await _pool.DisposeAsync();
        _initGate.Dispose();
    }
}

public static class CycleCountFefoEndpoints
{
    private static string ResolveActor(HttpContext http) =>
        http.User.Identity?.Name
        ?? http.User.FindFirstValue("email")
        ?? http.User.FindFirstValue("sub")
        ?? "không xác định";

    public static WebApplication MapCycleCountFefoEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/v1/cycle-count-fefo").AddEndpointFilter(MiniWMS.Services.SessionTenant.HomeOnly)
            .WithTags("Blind ABC Cycle Count & FEFO Bin Picking")
            .RequireAuthorization();

        g.MapGet("/bins", async (
            CycleCountFefoStore store,
            string? q,
            string? abcClass,
            string? status,
            bool? expiringOnly,
            string? zone,
            CancellationToken ct) =>
        {
            var items = await store.ListBinsAsync(q, abcClass, status, expiringOnly == true, zone, ct);
            var all = await store.ListBinsAsync(null, null, null, false, null, ct);
            var audits = await store.ListAuditsAsync(40, ct);

            return Results.Ok(new
            {
                items,
                total = items.Count,
                audits,
                summary = new
                {
                    totalBins = all.Count,
                    expiringUnder30Count = all.Count(b => b.IsExpiringSoon),
                    pendingCount = all.Count(b => b.Status == "PENDING_COUNT"),
                    varianceCount = all.Count(b => b.Status == "COUNTED_VARIANCE"),
                    approvedCount = all.Count(b => b.Status == "APPROVED"),
                    netVarianceValue = all.Sum(b => b.VarianceValue),
                    absVarianceValue = all.Sum(b => Math.Abs(b.VarianceValue)),
                    classACount = all.Count(b => b.AbcClass == "A"),
                    classBCount = all.Count(b => b.AbcClass == "B"),
                    classCCount = all.Count(b => b.AbcClass == "C")
                }
            });
        });

        g.MapPost("/bins/{id}/submit-blind-count", async (
            HttpContext http,
            string id,
            SubmitBlindCountRequest req,
            CycleCountFefoStore store,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(http);
            var (bin, audit, err) = await store.SubmitBlindCountAsync(id, req, actor, ct);
            if (bin is null) return Results.BadRequest(new { error = err ?? "Không thể ghi nhận kiểm kê mù." });
            return Results.Ok(new { ok = true, bin, audit });
        });

        g.MapPost("/bins/batch-approve", async (
            HttpContext http,
            BatchApproveBinsRequest req,
            CycleCountFefoStore store,
            CancellationToken ct) =>
        {
            if (req.Ids is null || req.Ids.Count == 0)
                return Results.BadRequest(new { error = "Cần chọn ít nhất 1 vị trí Bin/Rack để phê duyệt điều chỉnh." });

            var actor = ResolveActor(http);
            var (approvedBins, audits) = await store.BatchApproveAsync(req.Ids, req.Note, actor, ct);
            return Results.Ok(new
            {
                ok = true,
                approvedCount = approvedBins.Count,
                approvedIds = approvedBins.Select(b => b.Id).ToList(),
                items = approvedBins,
                audits
            });
        });

        return app;
    }
}
