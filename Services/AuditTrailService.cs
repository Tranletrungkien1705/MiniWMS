using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

public sealed record FieldChange(
    string Field,
    string Label,
    object? OldValue,
    object? NewValue,
    string ChangeType);

public sealed record AuditDiffSummaryDto(
    int Id,
    string EntryCode,
    string EntityType,
    string EntityId,
    string EntityCode,
    string Action,
    string Actor,
    string ActorRole,
    string? Reason,
    int ChangedFieldsCount,
    DateTime CreatedAtUtc,
    bool IsRestorable,
    List<FieldChange> FieldChanges);

public sealed record AuditDiffDetailDto(
    int Id,
    string EntryCode,
    string EntityType,
    string EntityId,
    string EntityCode,
    string Action,
    string Actor,
    string ActorRole,
    string? Reason,
    int ChangedFieldsCount,
    DateTime CreatedAtUtc,
    bool IsRestorable,
    JsonElement Before,
    JsonElement After,
    List<FieldChange> FieldChanges);

public sealed record RestorePreviewFieldDto(
    string Field,
    string Label,
    object? CurrentValue,
    object? RestoreToValue,
    bool WillChange);

public sealed record AuditRestorePreviewDto(
    bool Ok,
    bool DryRun,
    int EntryId,
    string EntryCode,
    string EntityType,
    string EntityId,
    string EntityCode,
    bool CanRestore,
    bool LiveEntityFound,
    List<string> Warnings,
    JsonElement CurrentState,
    JsonElement TargetBeforeState,
    List<RestorePreviewFieldDto> RestoreChanges);

public interface IAuditTrailService
{
    Task<object> QueryAsync(
        string? entityType,
        string? entityId,
        string? actor,
        string? action,
        string? q,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<AuditDiffDetailDto?> GetDiffAsync(int entryId, CancellationToken ct = default);
    Task<AuditRestorePreviewDto?> PreviewRestoreAsync(int entryId, CancellationToken ct = default);
    Task<EntityAuditLog> RecordAsync(
        string entityType,
        string entityId,
        string entityCode,
        string action,
        string actor,
        string actorRole,
        string? reason,
        object? beforeObj,
        object? afterObj,
        bool isRestorable = true,
        bool saveChanges = true,
        CancellationToken ct = default);
}

public class AuditTrailService(AppDbContext db) : IAuditTrailService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string> KnownFieldLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["code"] = "Mã chứng từ",
        ["status"] = "Trạng thái",
        ["warehouseCode"] = "Mã kho",
        ["invCode"] = "Vị trí Bin",
        ["productCode"] = "Mã hàng hóa",
        ["productName"] = "Tên hàng hóa",
        ["productLotNo"] = "Số lô (Lot)",
        ["qtyTotalOk"] = "Tồn tổng OK",
        ["qtyAvailOk"] = "Tồn khả dụng OK",
        ["qtyBlockOk"] = "Tồn tạm giữ / Cách ly",
        ["qtyTotalNg"] = "Tồn hàng lỗi NG",
        ["costPrice"] = "Giá vốn (VNĐ)",
        ["salePrice"] = "Giá bán (VNĐ)",
        ["minStock"] = "Tồn tối thiểu",
        ["maxStock"] = "Tồn tối đa",
        ["partnerName"] = "Đối tác / NCC / KH",
        ["invoiceNo"] = "Số hóa đơn VAT",
        ["totalValAfterVat"] = "Tổng giá trị sau VAT",
        ["approvedBy"] = "Người duyệt",
        ["currentLevel"] = "Cấp duyệt hiện tại",
        ["currentStepRole"] = "Vai trò đang duyệt",
        ["delegatedTo"] = "Ủy quyền duyệt",
        ["actualBinCode"] = "Bin thực tế cất hàng",
        ["suggestedBinCode"] = "Bin gợi ý",
        ["quarantinedQty"] = "Số lượng đã cách ly",
        ["quarantinedBy"] = "Người cách ly",
        ["severity"] = "Mức độ nghiêm trọng",
        ["reason"] = "Lý do / Ghi chú",
        ["remark"] = "Ghi chú"
    };

    public static async Task EnsureSchemaAndSeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        var isPg = db.Database.IsNpgsql();
        var defOrg = TenantContext.DefaultOrgId;

        if (isPg)
        {
            const string S = "miniwms";
            var ddl = new[]
            {
                $"CREATE TABLE IF NOT EXISTS {S}.\"EntityAuditLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{defOrg}', \"EntryCode\" text NOT NULL DEFAULT '', \"EntityType\" text NOT NULL DEFAULT 'StockDoc', \"EntityId\" text NOT NULL DEFAULT '', \"EntityCode\" text NOT NULL DEFAULT '', \"Action\" text NOT NULL DEFAULT 'UPDATE', \"Actor\" text NOT NULL DEFAULT 'system', \"ActorRole\" text NOT NULL DEFAULT 'Thủ kho', \"Reason\" text NULL, \"BeforeJson\" text NOT NULL DEFAULT '{{}}', \"AfterJson\" text NOT NULL DEFAULT '{{}}', \"FieldChangesJson\" text NOT NULL DEFAULT '[]', \"ChangedFieldsCount\" integer NOT NULL DEFAULT 0, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now(), \"IsRestorable\" boolean NOT NULL DEFAULT true)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_EntityAuditLogs_Org_EntryCode\" ON {S}.\"EntityAuditLogs\" (\"OrgId\", \"EntryCode\")",
                $"CREATE INDEX IF NOT EXISTS \"IX_EntityAuditLogs_Org_Entity\" ON {S}.\"EntityAuditLogs\" (\"OrgId\", \"EntityType\", \"EntityId\", \"CreatedAtUtc\")"
            };
            await ExecuteDdlAsync(db, ddl, ct);
        }
        else if (db.Database.IsSqlite())
        {
            var ddl = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS "EntityAuditLogs" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_EntityAuditLogs" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "EntryCode" TEXT NOT NULL,
                    "EntityType" TEXT NOT NULL,
                    "EntityId" TEXT NOT NULL,
                    "EntityCode" TEXT NOT NULL,
                    "Action" TEXT NOT NULL,
                    "Actor" TEXT NOT NULL,
                    "ActorRole" TEXT NOT NULL,
                    "Reason" TEXT NULL,
                    "BeforeJson" TEXT NOT NULL DEFAULT '{}',
                    "AfterJson" TEXT NOT NULL DEFAULT '{}',
                    "FieldChangesJson" TEXT NOT NULL DEFAULT '[]',
                    "ChangedFieldsCount" INTEGER NOT NULL DEFAULT 0,
                    "CreatedAtUtc" TEXT NOT NULL,
                    "IsRestorable" INTEGER NOT NULL DEFAULT 1
                );
                """,
                """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_EntityAuditLogs_OrgId_EntryCode"
                ON "EntityAuditLogs" ("OrgId", "EntryCode");
                """,
                """
                CREATE INDEX IF NOT EXISTS "IX_EntityAuditLogs_OrgId_EntityType_EntityId_CreatedAtUtc"
                ON "EntityAuditLogs" ("OrgId", "EntityType", "EntityId", "CreatedAtUtc");
                """
            };
            await ExecuteDdlAsync(db, ddl, ct);
        }

        await SeedDefaultsAsync(db, ct);
    }

    internal static async Task ExecuteDdlAsync(AppDbContext db, IEnumerable<string> statements, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        var conn = db.Database.GetDbConnection();
        foreach (var stmt in statements)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = stmt;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    public static async Task SeedDefaultsAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.EntityAuditLogs.AsNoTracking().AnyAsync(ct)) return;

        var now = DateTime.UtcNow;
        var entries = new List<EntityAuditLog>
        {
            BuildSeedEntry(
                "AUD-202608-001", "StockDoc", "PN260801-001", "PN260801-001", "POST",
                "quanly.kho@vinawms.vn", "QL Kho vận",
                "Đối soát đủ chứng từ hóa đơn GTGT 0008801 và ghi sổ nhập kho Hà Nội",
                new { code = "PN260801-001", status = "Draft", warehouseCode = "KHO-HN", partnerName = "Hyundai Thành Công", invoiceNo = "", totalValAfterVat = 132_000_000m, approvedBy = "", remark = "Phiếu nhập nháp chờ kiểm tra KCS" },
                new { code = "PN260801-001", status = "Posted", warehouseCode = "KHO-HN", partnerName = "Hyundai Thành Công", invoiceNo = "0008801", totalValAfterVat = 132_000_000m, approvedBy = "quanly.kho@vinawms.vn", remark = "Đã kiểm định KCS & ghi sổ tồn kho" },
                now.AddDays(-5), true),

            BuildSeedEntry(
                "AUD-202608-002", "InvBalanceLot", "LOT-2607-A1", "LOT-2607-A1", "UPDATE",
                "thukho.nam@vinawms.vn", "Thủ kho",
                "Điều chuyển nội bộ 10 cái lọc dầu PT-LOC-DAU sang vùng kiểm tra chất lượng",
                new { productCode = "PT-LOC-DAU", productLotNo = "LOT-2607-A1", invCode = "KHO-HN-A1", qtyTotalOk = 110m, qtyAvailOk = 110m, qtyBlockOk = 0m },
                new { productCode = "PT-LOC-DAU", productLotNo = "LOT-2607-A1", invCode = "KHO-HN-A1", qtyTotalOk = 100m, qtyAvailOk = 100m, qtyBlockOk = 0m },
                now.AddDays(-4), true),

            BuildSeedEntry(
                "AUD-202608-003", "Product", "PT-LOC-DAU", "PT-LOC-DAU", "UPDATE",
                "ketoan.truong@vinawms.vn", "Kế toán trưởng",
                "Cập nhật định mức tồn tối thiểu & giá vốn nhập khẩu Q3/2026",
                new { productCode = "PT-LOC-DAU", productName = "Lọc dầu động cơ", costPrice = 80_000m, salePrice = 145_000m, minStock = 20, maxStock = 250 },
                new { productCode = "PT-LOC-DAU", productName = "Lọc dầu động cơ", costPrice = 85_000m, salePrice = 150_000m, minStock = 30, maxStock = 300 },
                now.AddDays(-3), true),

            BuildSeedEntry(
                "AUD-202608-004", "WmsPutawayTask", "PUT-2608-001", "PUT-2608-001", "UPDATE",
                "lan.tran@hyundai.vn", "Nhân viên cất hàng",
                "Hoàn tất cất hàng lên kệ Bin KHO-HN-A1 theo chuẩn FEFO",
                new { code = "PUT-2608-001", status = "PENDING", suggestedBinCode = "KHO-HN-A1", actualBinCode = "", remark = "Chờ xe nâng cất kệ" },
                new { code = "PUT-2608-001", status = "COMPLETED", suggestedBinCode = "KHO-HN-A1", actualBinCode = "KHO-HN-A1", remark = "Đã cất kệ Bin A1 chuẩn FEFO" },
                now.AddDays(-2), true),

            BuildSeedEntry(
                "AUD-202608-005", "StockDoc", "PX260810-001", "PX260810-001", "POST",
                "quanly.kho@vinawms.vn", "QL Kho vận",
                "Xuất kho phục vụ lệnh sửa chữa RO-1205 tại xưởng dịch vụ",
                new { code = "PX260810-001", status = "Draft", warehouseCode = "KHO-HN", partnerName = "Xưởng Dịch vụ Mỹ Đình", approvedBy = "", remark = "Chờ soạn hàng Wave" },
                new { code = "PX260810-001", status = "Posted", warehouseCode = "KHO-HN", partnerName = "Xưởng Dịch vụ Mỹ Đình", approvedBy = "quanly.kho@vinawms.vn", remark = "Đã xuất xưởng & bàn giao ký nhận" },
                now.AddDays(-1), true),

            BuildSeedEntry(
                "AUD-202608-006", "ApprovalInstance", "PN-2608-001", "PN-2608-001", "APPROVE",
                "thukho.lan@vinawms.vn", "QL Kho vận",
                "Phê duyệt bước 1 cho phiếu nhập kho phụ tùng giá trị cao",
                new { code = "PN-2608-001", status = "PENDING", currentLevel = 1, currentStepRole = "QL Kho vận", delegatedTo = "" },
                new { code = "PN-2608-001", status = "PENDING", currentLevel = 2, currentStepRole = "Kế toán trưởng", delegatedTo = "" },
                now.AddHours(-16), true),

            BuildSeedEntry(
                "AUD-202608-007", "InvBalanceLot", "LOT-2608-B1", "LOT-2608-B1", "ADJUST",
                "quanly.kho@vinawms.vn", "QL Kho vận",
                "Cân bằng tồn kho sau kiểm kê mù định kỳ kệ KHO-HN-A2",
                new { productCode = "PT-LOC-DAU", productLotNo = "LOT-2608-B1", invCode = "KHO-HN-A2", qtyTotalOk = 78m, qtyAvailOk = 78m, qtyBlockOk = 0m },
                new { productCode = "PT-LOC-DAU", productLotNo = "LOT-2608-B1", invCode = "KHO-HN-A2", qtyTotalOk = 75m, qtyAvailOk = 75m, qtyBlockOk = 0m },
                now.AddHours(-8), true),

            BuildSeedEntry(
                "AUD-202608-008", "StockDoc", "PXTP260825-001", "PXTP260825-001", "UPDATE",
                "thukho.nam@vinawms.vn", "Thủ kho",
                "Cập nhật biển số xe giao nhận đại lý Hyundai Giải Phóng",
                new { code = "PXTP260825-001", status = "Pending", partnerName = "Đại lý Hyundai Giải Phóng", remark = "Chờ phân xe tải 2.5T" },
                new { code = "PXTP260825-001", status = "Pending", partnerName = "Đại lý Hyundai Giải Phóng", remark = "Xe 29H-886.12 đã bốc hàng tại cửa Dock 02" },
                now.AddHours(-3), true),
        };

        db.EntityAuditLogs.AddRange(entries);
        await db.SaveChangesAsync(ct);
    }

    private static EntityAuditLog BuildSeedEntry(
        string entryCode,
        string entityType,
        string entityId,
        string entityCode,
        string action,
        string actor,
        string actorRole,
        string reason,
        object beforeObj,
        object afterObj,
        DateTime createdAtUtc,
        bool isRestorable)
    {
        var beforeJson = JsonSerializer.Serialize(beforeObj, JsonOpts);
        var afterJson = JsonSerializer.Serialize(afterObj, JsonOpts);
        using var bDoc = JsonDocument.Parse(beforeJson);
        using var aDoc = JsonDocument.Parse(afterJson);
        var changes = ComputeFieldChanges(bDoc.RootElement, aDoc.RootElement);
        var changedCount = changes.Count(c => c.ChangeType != "UNCHANGED");

        return new EntityAuditLog
        {
            EntryCode = entryCode,
            EntityType = entityType,
            EntityId = entityId,
            EntityCode = entityCode,
            Action = action,
            Actor = actor,
            ActorRole = actorRole,
            Reason = reason,
            BeforeJson = beforeJson,
            AfterJson = afterJson,
            FieldChangesJson = JsonSerializer.Serialize(changes, JsonOpts),
            ChangedFieldsCount = changedCount,
            CreatedAtUtc = createdAtUtc,
            IsRestorable = isRestorable
        };
    }

    public static List<FieldChange> ComputeFieldChanges(JsonElement before, JsonElement after)
    {
        var beforeMap = ToMap(before);
        var afterMap = ToMap(after);
        var allKeys = beforeMap.Keys.Union(afterMap.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var list = new List<FieldChange>(allKeys.Count);

        foreach (var key in allKeys)
        {
            var hasBefore = beforeMap.TryGetValue(key, out var bVal);
            var hasAfter = afterMap.TryGetValue(key, out var aVal);
            var bObj = hasBefore ? UnwrapElement(bVal) : null;
            var aObj = hasAfter ? UnwrapElement(aVal) : null;

            var bRaw = hasBefore ? bVal.GetRawText() : "null";
            var aRaw = hasAfter ? aVal.GetRawText() : "null";

            var changeType = "UNCHANGED";
            if (!string.Equals(bRaw, aRaw, StringComparison.Ordinal))
            {
                var bEmpty = IsEmptyValue(bObj);
                var aEmpty = IsEmptyValue(aObj);
                if (bEmpty && !aEmpty) changeType = "ADDED";
                else if (!bEmpty && aEmpty) changeType = "REMOVED";
                else changeType = "MODIFIED";
            }

            list.Add(new FieldChange(
                Field: key,
                Label: ResolveLabel(key),
                OldValue: bObj,
                NewValue: aObj,
                ChangeType: changeType));
        }

        return list;
    }

    public async Task<EntityAuditLog> RecordAsync(
        string entityType,
        string entityId,
        string entityCode,
        string action,
        string actor,
        string actorRole,
        string? reason,
        object? beforeObj,
        object? afterObj,
        bool isRestorable = true,
        bool saveChanges = true,
        CancellationToken ct = default)
    {
        var beforeJson = JsonSerializer.Serialize(beforeObj ?? new { }, JsonOpts);
        var afterJson = JsonSerializer.Serialize(afterObj ?? new { }, JsonOpts);
        using var bDoc = JsonDocument.Parse(beforeJson);
        using var aDoc = JsonDocument.Parse(afterJson);
        var changes = ComputeFieldChanges(bDoc.RootElement, aDoc.RootElement);
        var changedCount = changes.Count(c => c.ChangeType != "UNCHANGED");

        var code = $"AUD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var row = new EntityAuditLog
        {
            EntryCode = code,
            EntityType = string.IsNullOrWhiteSpace(entityType) ? "StockDoc" : entityType.Trim(),
            EntityId = entityId.Trim(),
            EntityCode = string.IsNullOrWhiteSpace(entityCode) ? entityId.Trim() : entityCode.Trim(),
            Action = string.IsNullOrWhiteSpace(action) ? "UPDATE" : action.Trim().ToUpperInvariant(),
            Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim(),
            ActorRole = string.IsNullOrWhiteSpace(actorRole) ? "Thủ kho" : actorRole.Trim(),
            Reason = reason?.Trim(),
            BeforeJson = beforeJson,
            AfterJson = afterJson,
            FieldChangesJson = JsonSerializer.Serialize(changes, JsonOpts),
            ChangedFieldsCount = changedCount,
            CreatedAtUtc = DateTime.UtcNow,
            IsRestorable = isRestorable
        };

        db.EntityAuditLogs.Add(row);
        if (saveChanges)
            await db.SaveChangesAsync(ct);

        return row;
    }

    public async Task<object> QueryAsync(
        string? entityType,
        string? entityId,
        string? actor,
        string? action,
        string? q,
        DateTime? fromUtc,
        DateTime? toUtc,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize <= 0 ? 25 : pageSize, 1, 100);

        var query = db.EntityAuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityType) && !string.Equals(entityType, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var et = entityType.Trim();
            query = query.Where(x => x.EntityType == et);
        }

        if (!string.IsNullOrWhiteSpace(entityId))
        {
            var eid = entityId.Trim();
            query = query.Where(x => x.EntityId.Contains(eid) || x.EntityCode.Contains(eid));
        }

        if (!string.IsNullOrWhiteSpace(actor))
        {
            var act = actor.Trim();
            query = query.Where(x => x.Actor.Contains(act));
        }

        if (!string.IsNullOrWhiteSpace(action) && !string.Equals(action, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var ac = action.Trim().ToUpperInvariant();
            query = query.Where(x => x.Action == ac);
        }

        if (fromUtc.HasValue)
            query = query.Where(x => x.CreatedAtUtc >= fromUtc.Value);

        if (toUtc.HasValue)
            query = query.Where(x => x.CreatedAtUtc <= toUtc.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.EntryCode.ToLower().Contains(kw) ||
                x.EntityType.ToLower().Contains(kw) ||
                x.EntityId.ToLower().Contains(kw) ||
                x.EntityCode.ToLower().Contains(kw) ||
                x.Actor.ToLower().Contains(kw) ||
                (x.Reason != null && x.Reason.ToLower().Contains(kw)) ||
                x.FieldChangesJson.ToLower().Contains(kw));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var allStats = await db.EntityAuditLogs.AsNoTracking()
            .Select(x => new { x.EntityType, x.Action, x.ChangedFieldsCount })
            .ToListAsync(ct);

        var items = rows.Select(r => new AuditDiffSummaryDto(
            Id: r.Id,
            EntryCode: r.EntryCode,
            EntityType: r.EntityType,
            EntityId: r.EntityId,
            EntityCode: r.EntityCode,
            Action: r.Action,
            Actor: r.Actor,
            ActorRole: r.ActorRole,
            Reason: r.Reason,
            ChangedFieldsCount: r.ChangedFieldsCount,
            CreatedAtUtc: r.CreatedAtUtc,
            IsRestorable: r.IsRestorable,
            FieldChanges: ParseFieldChanges(r)
        )).ToList();

        return new
        {
            items,
            total,
            page,
            pageSize,
            summary = new
            {
                totalEntries = allStats.Count,
                totalChangedFields = allStats.Sum(x => x.ChangedFieldsCount),
                distinctEntityTypes = allStats.Select(x => x.EntityType).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList(),
                distinctActions = allStats.Select(x => x.Action).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList()
            }
        };
    }

    public async Task<AuditDiffDetailDto?> GetDiffAsync(int entryId, CancellationToken ct = default)
    {
        var r = await db.EntityAuditLogs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == entryId, ct);
        if (r == null) return null;

        using var bDoc = ParseJsonSafe(r.BeforeJson);
        using var aDoc = ParseJsonSafe(r.AfterJson);
        var changes = ParseFieldChanges(r);

        return new AuditDiffDetailDto(
            Id: r.Id,
            EntryCode: r.EntryCode,
            EntityType: r.EntityType,
            EntityId: r.EntityId,
            EntityCode: r.EntityCode,
            Action: r.Action,
            Actor: r.Actor,
            ActorRole: r.ActorRole,
            Reason: r.Reason,
            ChangedFieldsCount: changes.Count(c => c.ChangeType != "UNCHANGED"),
            CreatedAtUtc: r.CreatedAtUtc,
            IsRestorable: r.IsRestorable,
            Before: bDoc.RootElement.Clone(),
            After: aDoc.RootElement.Clone(),
            FieldChanges: changes);
    }

    public async Task<AuditRestorePreviewDto?> PreviewRestoreAsync(int entryId, CancellationToken ct = default)
    {
        var r = await db.EntityAuditLogs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == entryId, ct);
        if (r == null) return null;

        using var bDoc = ParseJsonSafe(r.BeforeJson);
        var targetBefore = bDoc.RootElement.Clone();

        var (liveFound, liveStateObj, warnings) = await LoadLiveStateAsync(r, ct);
        var liveJson = liveStateObj != null
            ? JsonSerializer.Serialize(liveStateObj, JsonOpts)
            : r.AfterJson;

        using var cDoc = ParseJsonSafe(liveJson);
        var currentState = cDoc.RootElement.Clone();

        var currentMap = ToMap(currentState);
        var targetMap = ToMap(targetBefore);
        var keys = targetMap.Keys.Union(currentMap.Keys, StringComparer.OrdinalIgnoreCase).ToList();

        var restoreChanges = new List<RestorePreviewFieldDto>(keys.Count);
        foreach (var k in keys)
        {
            var hasCur = currentMap.TryGetValue(k, out var curEl);
            var hasTarget = targetMap.TryGetValue(k, out var tgtEl);
            var curVal = hasCur ? UnwrapElement(curEl) : null;
            var tgtVal = hasTarget ? UnwrapElement(tgtEl) : null;
            var curRaw = hasCur ? curEl.GetRawText() : "null";
            var tgtRaw = hasTarget ? tgtEl.GetRawText() : "null";

            restoreChanges.Add(new RestorePreviewFieldDto(
                Field: k,
                Label: ResolveLabel(k),
                CurrentValue: curVal,
                RestoreToValue: tgtVal,
                WillChange: !string.Equals(curRaw, tgtRaw, StringComparison.Ordinal)));
        }

        if (!r.IsRestorable)
            warnings.Add("Bản ghi này được đánh dấu chỉ đọc (không khuyến nghị khôi phục tự động).");
        if (string.Equals(r.Action, "POST", StringComparison.OrdinalIgnoreCase))
            warnings.Add("Chứng từ đã ghi sổ kho (Posted); khôi phục cần tạo phiếu điều chỉnh hoặc hủy ghi sổ có kiểm soát.");
        if (!liveFound)
            warnings.Add("Không tìm thấy bản ghi sống khớp trực tiếp trong bảng hiện hành; đang đối chiếu dựa trên snapshot AfterJson.");

        var willChangeAny = restoreChanges.Any(x => x.WillChange);
        if (!willChangeAny)
            warnings.Add("Trạng thái hiện tại đã trùng khớp hoàn toàn với phiên bản trước thay đổi (Before).");

        return new AuditRestorePreviewDto(
            Ok: true,
            DryRun: true,
            EntryId: r.Id,
            EntryCode: r.EntryCode,
            EntityType: r.EntityType,
            EntityId: r.EntityId,
            EntityCode: r.EntityCode,
            CanRestore: r.IsRestorable && willChangeAny,
            LiveEntityFound: liveFound,
            Warnings: warnings,
            CurrentState: currentState,
            TargetBeforeState: targetBefore,
            RestoreChanges: restoreChanges);
    }

    private async Task<(bool found, object? state, List<string> warnings)> LoadLiveStateAsync(EntityAuditLog r, CancellationToken ct)
    {
        var warnings = new List<string>();
        var et = r.EntityType.Trim();

        if (string.Equals(et, "InvBalanceLot", StringComparison.OrdinalIgnoreCase))
        {
            var lot = await db.InvBalanceLots.AsNoTracking()
                .Include(x => x.Product)
                .FirstOrDefaultAsync(x => x.ProductLotNo == r.EntityId || x.ProductLotNo == r.EntityCode, ct);
            if (lot != null)
            {
                return (true, new
                {
                    productCode = lot.Product?.Code ?? "",
                    productLotNo = lot.ProductLotNo,
                    invCode = lot.InvCode,
                    qtyTotalOk = lot.QtyTotalOk,
                    qtyAvailOk = lot.QtyAvailOk,
                    qtyBlockOk = lot.QtyBlockOk
                }, warnings);
            }
        }
        else if (string.Equals(et, "Product", StringComparison.OrdinalIgnoreCase))
        {
            var prod = await db.Products.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Code == r.EntityId || x.Code == r.EntityCode, ct);
            if (prod != null)
            {
                return (true, new
                {
                    productCode = prod.Code,
                    productName = prod.Name,
                    costPrice = prod.CostPrice,
                    salePrice = prod.SalePrice,
                    minStock = prod.MinStock,
                    maxStock = prod.MaxStock
                }, warnings);
            }
        }
        else if (string.Equals(et, "StockDoc", StringComparison.OrdinalIgnoreCase))
        {
            var doc = await db.Docs.AsNoTracking()
                .Include(d => d.ToWarehouse)
                .Include(d => d.FromWarehouse)
                .FirstOrDefaultAsync(d => d.Code == r.EntityCode || d.Code == r.EntityId, ct);
            if (doc != null)
            {
                return (true, new
                {
                    code = doc.Code,
                    status = doc.Status.ToString(),
                    warehouseCode = doc.ToWarehouse?.Code ?? doc.FromWarehouse?.Code ?? "",
                    partnerName = doc.PartnerName ?? "",
                    invoiceNo = doc.InvoiceNo ?? "",
                    totalValAfterVat = doc.TotalValAfterVat,
                    approvedBy = doc.ApprovedBy ?? "",
                    remark = doc.Note ?? ""
                }, warnings);
            }
        }
        else if (string.Equals(et, "RecallCampaign", StringComparison.OrdinalIgnoreCase))
        {
            var camp = await db.RecallCampaigns.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CampaignCode == r.EntityCode || c.Id.ToString() == r.EntityId, ct);
            if (camp != null)
            {
                return (true, new
                {
                    code = camp.CampaignCode,
                    status = camp.Status,
                    severity = camp.Severity,
                    quarantinedQty = camp.QuarantinedQty,
                    quarantinedBy = camp.QuarantinedBy ?? "",
                    reason = camp.Reason
                }, warnings);
            }
        }
        else if (string.Equals(et, "WmsPutawayTask", StringComparison.OrdinalIgnoreCase))
        {
            var task = await db.WmsPutawayTasks.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TaskNo == r.EntityCode || t.TaskNo == r.EntityId, ct);
            if (task != null)
            {
                return (true, new
                {
                    code = task.TaskNo,
                    status = task.Status,
                    suggestedBinCode = task.SuggestedBinCode,
                    actualBinCode = task.ActualBinCode ?? "",
                    remark = task.Remark ?? ""
                }, warnings);
            }
        }
        else if (string.Equals(et, "ApprovalInstance", StringComparison.OrdinalIgnoreCase))
        {
            var inst = await db.ApprovalInstances.AsNoTracking()
                .FirstOrDefaultAsync(a => a.DocCode == r.EntityCode || a.DocId == r.EntityId, ct);
            if (inst != null)
            {
                return (true, new
                {
                    code = inst.DocCode,
                    status = inst.Status,
                    currentLevel = inst.CurrentLevel,
                    currentStepRole = inst.CurrentStepRole,
                    delegatedTo = inst.DelegatedTo ?? ""
                }, warnings);
            }
        }

        return (false, null, warnings);
    }

    private static List<FieldChange> ParseFieldChanges(EntityAuditLog r)
    {
        if (!string.IsNullOrWhiteSpace(r.FieldChangesJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<FieldChange>>(r.FieldChangesJson, JsonOpts);
                if (parsed is { Count: > 0 }) return parsed;
            }
            catch (JsonException ex)
            {
                System.Diagnostics.Trace.TraceWarning("FieldChangesJson parse fallback for entry {0}: {1}", r.Id, ex.Message);
            }
        }

        using var bDoc = ParseJsonSafe(r.BeforeJson);
        using var aDoc = ParseJsonSafe(r.AfterJson);
        return ComputeFieldChanges(bDoc.RootElement, aDoc.RootElement);
    }

    private static JsonDocument ParseJsonSafe(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return JsonDocument.Parse("{}");
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            System.Diagnostics.Trace.TraceWarning("Invalid JSON payload in EntityAuditLog: {0}", ex.Message);
            return JsonDocument.Parse("{}");
        }
    }

    private static Dictionary<string, JsonElement> ToMap(JsonElement el)
    {
        var dict = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (el.ValueKind != JsonValueKind.Object) return dict;
        foreach (var prop in el.EnumerateObject())
            dict[prop.Name] = prop.Value;
        return dict;
    }

    private static object? UnwrapElement(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.Undefined or JsonValueKind.Null => null,
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number => el.TryGetInt64(out var l) ? l : el.GetDecimal(),
        JsonValueKind.String => el.GetString(),
        _ => el.GetRawText()
    };

    private static bool IsEmptyValue(object? val) => val is null || (val is string s && string.IsNullOrWhiteSpace(s));

    private static string ResolveLabel(string key) =>
        KnownFieldLabels.TryGetValue(key, out var label) ? label : key;
}
