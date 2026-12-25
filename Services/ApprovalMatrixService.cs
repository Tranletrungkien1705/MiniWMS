using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

public sealed record ApprovalStepConfig(
    int Level,
    string Role,
    int TimeoutHours,
    string EscalateToRole);

public sealed record ApprovalRuleUpsertReq(
    string DocType,
    string RuleName,
    decimal MinAmount,
    decimal? MaxAmount,
    List<ApprovalStepConfig> Steps,
    bool IsActive = true);

public sealed record SubmitApprovalReq(
    string DocType,
    string? DocId,
    string DocCode,
    decimal Amount,
    object? Metadata = null);

public sealed record DecideApprovalReq(
    string Action,
    string? DelegateTo = null,
    string? Comment = null);

public sealed record ApprovalDecisionLogDto(
    int Id,
    int InstanceId,
    int Level,
    string ActorId,
    string Decision,
    string Comment,
    DateTime DecidedAtUtc);

public sealed record ApprovalInstanceDto(
    int Id,
    int? RuleId,
    string RuleName,
    string DocType,
    string DocId,
    string DocCode,
    decimal Amount,
    int CurrentLevel,
    int TotalLevels,
    string CurrentStepRole,
    string Status,
    string RequestedBy,
    string? DelegatedTo,
    int EscalatedCount,
    DateTime? LastEscalatedAtUtc,
    DateTime CreatedAtUtc,
    DateTime? DueAtUtc,
    DateTime? CompletedAtUtc,
    bool IsOverdue,
    List<ApprovalStepConfig> Steps,
    JsonElement? Metadata,
    List<ApprovalDecisionLogDto> DecisionLogs);

public sealed record ApprovalRuleDto(
    int Id,
    string DocType,
    string RuleName,
    decimal MinAmount,
    decimal? MaxAmount,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    List<ApprovalStepConfig> Steps);

public sealed record ReplenishmentPlanItemDto(
    int WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    int ProductId,
    string ProductCode,
    string ProductName,
    string Uom,
    string Category,
    int OnHandQty,
    int ReservedQty,
    int PendingInboundQty,
    int NetAvailableQty,
    int MinStock,
    int OptimalStock,
    int MaxStock,
    int SuggestedOrderQty,
    decimal CostPrice,
    decimal EstimatedOrderValue,
    string Priority,
    bool RequiresMultiStepApproval);

public sealed record CreateReplenishmentReceiptReq(
    int WarehouseId,
    string? CustomerCode,
    string? Note,
    bool SubmitForApproval,
    List<CreateReplenishmentLineReq> Items);

public sealed record CreateReplenishmentLineReq(
    int ProductId,
    int Qty);

/// <summary>
/// Động cơ khớp quy tắc ngưỡng giá trị &amp; chuyển trạng thái phê duyệt nhiều cấp.
/// </summary>
public static class ApprovalWorkflowEngine
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public static string NormalizeDocType(string? raw)
    {
        var key = (raw ?? "").Trim().ToUpperInvariant();
        return key switch
        {
            "INV-IN" or "IN" or "PN" or "PNK" or "NHAP_KHO" => "PNK",
            "INV-OUT" or "OUT" or "PX" or "PXK" or "XUAT_KHO" => "PXK",
            "INV-AUDIT" or "AUDIT" or "KK" or "CYCLE" or "KIEM_KE" => "KIEM_KE",
            "HUY" or "HUY_HANG" or "DISPOSAL" or "CANCEL" => "HUY_HANG",
            "INV-MOVE" or "MOVE" or "MO" or "TRANSFER" or "CHUYEN_KHO" => "CHUYEN_KHO",
            _ => string.IsNullOrWhiteSpace(key) ? "PNK" : key
        };
    }

    public static List<ApprovalStepConfig> ParseSteps(string? stepsJson)
    {
        if (string.IsNullOrWhiteSpace(stepsJson))
            return [new ApprovalStepConfig(1, "QL Kho vận", 24, "Giám đốc")];

        try
        {
            var parsed = JsonSerializer.Deserialize<List<ApprovalStepConfig>>(stepsJson, JsonOpts);
            if (parsed is { Count: > 0 })
            {
                return parsed
                    .OrderBy(s => s.Level)
                    .Select((s, idx) => new ApprovalStepConfig(
                        Level: idx + 1,
                        Role: string.IsNullOrWhiteSpace(s.Role) ? "QL Kho vận" : s.Role.Trim(),
                        TimeoutHours: s.TimeoutHours > 0 ? s.TimeoutHours : 24,
                        EscalateToRole: string.IsNullOrWhiteSpace(s.EscalateToRole) ? "Giám đốc" : s.EscalateToRole.Trim()))
                    .ToList();
            }
        }
        catch (JsonException ex)
        {
            System.Diagnostics.Trace.TraceWarning("ParseSteps invalid JSON fallback: {0}", ex.Message);
        }
        return [new ApprovalStepConfig(1, "QL Kho vận", 24, "Giám đốc")];
    }

    public static string SerializeSteps(IReadOnlyList<ApprovalStepConfig>? steps)
    {
        var normalized = (steps ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s.Role))
            .OrderBy(s => s.Level <= 0 ? int.MaxValue : s.Level)
            .Select((s, idx) => new ApprovalStepConfig(
                Level: idx + 1,
                Role: s.Role.Trim(),
                TimeoutHours: s.TimeoutHours > 0 ? s.TimeoutHours : 24,
                EscalateToRole: string.IsNullOrWhiteSpace(s.EscalateToRole) ? "Giám đốc" : s.EscalateToRole.Trim()))
            .ToList();

        if (normalized.Count == 0)
            normalized.Add(new ApprovalStepConfig(1, "QL Kho vận", 24, "Giám đốc"));

        return JsonSerializer.Serialize(normalized, JsonOpts);
    }

    public static ApprovalMatrixRule? MatchBestRule(IEnumerable<ApprovalMatrixRule> rules, string docType, decimal amount)
    {
        var normType = NormalizeDocType(docType);
        var activeForType = rules
            .Where(r => r.IsActive && NormalizeDocType(r.DocType) == normType)
            .ToList();

        var exact = activeForType
            .Where(r => amount >= r.MinAmount && (r.MaxAmount == null || amount <= r.MaxAmount.Value))
            .OrderByDescending(r => r.MinAmount)
            .ThenBy(r => r.Id)
            .FirstOrDefault();

        if (exact != null) return exact;

        return activeForType
            .Where(r => amount >= r.MinAmount)
            .OrderByDescending(r => r.MinAmount)
            .ThenBy(r => r.Id)
            .FirstOrDefault()
            ?? activeForType.OrderBy(r => r.MinAmount).FirstOrDefault();
    }

    /// <summary>
    /// Luật tối thiểu khi xử lý hồ sơ: phải có vai trò nghiệp vụ; người lập không tự duyệt; một người không duyệt hai cấp liền nhau.
    /// Quản trị viên được làm thay. Cấp nào ứng với vai nào thì chưa ràng buộc. Trả null nếu được phép.
    /// </summary>
    public static string? DeniedReason(ApprovalInstanceDto inst, string? action, string actor, IReadOnlyCollection<string> roles)
    {
        if (roles.Any(r => r.ToUpperInvariant() is "ADMIN" or "SUPERADMIN")) return null;
        if (roles.All(r => r.ToUpperInvariant() is "USER" or "VIEWER" or "GUEST"))
            return "Tài khoản chưa có vai trò nghiệp vụ nên không được xử lý hồ sơ phê duyệt. Hãy nhờ quản trị viên cấp vai trò.";
        if (!string.Equals(action?.Trim(), "Approve", StringComparison.OrdinalIgnoreCase)) return null;
        bool IsMe(string who) => who.Equals(actor, StringComparison.OrdinalIgnoreCase);
        if (IsMe(inst.RequestedBy))
            return "Bạn là người lập hồ sơ này nên không tự duyệt được. Hãy nhờ người khác hoặc quản trị viên duyệt.";
        return inst.DecisionLogs.Any(l => l.Level == inst.CurrentLevel - 1 && l.Decision == "APPROVE" && IsMe(l.ActorId))
            ? "Bạn đã duyệt cấp trước của hồ sơ này; cấp tiếp theo phải do người khác duyệt. Hãy nhờ người khác hoặc quản trị viên duyệt."
            : null;
    }

    public static bool RoleMatches(string requiredRole, string[] actorRoles)
    {
        if (string.IsNullOrWhiteSpace(requiredRole)) return true;
        if (actorRoles.Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                             || r.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }
        return actorRoles.Any(r =>
            r.Equals(requiredRole, StringComparison.OrdinalIgnoreCase) ||
            requiredRole.Contains(r, StringComparison.OrdinalIgnoreCase) ||
            r.Contains(requiredRole, StringComparison.OrdinalIgnoreCase));
    }
}

public interface IApprovalMatrixService
{
    Task<List<ApprovalRuleDto>> ListRulesAsync(string? docType = null, CancellationToken ct = default);
    Task<ApprovalRuleDto> CreateRuleAsync(ApprovalRuleUpsertReq req, CancellationToken ct = default);
    Task<(bool Ok, string? Error, ApprovalRuleDto? Rule)> UpdateRuleAsync(int id, ApprovalRuleUpsertReq req, CancellationToken ct = default);
    Task<bool> DeleteRuleAsync(int id, CancellationToken ct = default);
    Task<ApprovalRuleDto?> MatchRuleAsync(string docType, decimal amount, CancellationToken ct = default);

    Task<(bool Ok, string Msg, ApprovalInstanceDto? Instance)> SubmitAsync(SubmitApprovalReq req, string actor, CancellationToken ct = default);
    Task<(bool Ok, string Msg, ApprovalInstanceDto? Instance)> DecideAsync(int instanceId, DecideApprovalReq req, string actor, CancellationToken ct = default);
    Task<object> GetInboxAsync(string? scope, string actor, string[] actorRoles, string? docType = null, string? q = null, CancellationToken ct = default);
    Task<ApprovalInstanceDto?> GetInstanceAsync(int instanceId, CancellationToken ct = default);
    Task<ApprovalInstanceDto?> GetByDocAsync(string docType, string docId, string? docCode = null, CancellationToken ct = default);
    Task<(int EscalatedCount, List<ApprovalInstanceDto> EscalatedItems)> EscalateOverdueAsync(string actor, CancellationToken ct = default);

    Task<object> GetReplenishmentPlanAsync(int? warehouseId = null, string? priority = null, string? q = null, CancellationToken ct = default);
    Task<(bool Ok, string Msg, int? DocId, string? DocCode, ApprovalInstanceDto? Approval)> CreateReplenishmentReceiptDraftAsync(
        CreateReplenishmentReceiptReq req,
        string actor,
        CancellationToken ct = default);
}

public class ApprovalMatrixService(AppDbContext db, IInvOperationsService invOps) : IApprovalMatrixService
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public static async Task EnsureSchemaAndSeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        var isPg = db.Database.IsNpgsql();
        var defOrg = TenantContext.DefaultOrgId;

        if (isPg)
        {
            const string S = "miniwms";
            var ddl = new[]
            {
                $"CREATE TABLE IF NOT EXISTS {S}.\"ApprovalMatrixRules\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{defOrg}', \"DocType\" text NOT NULL DEFAULT 'PNK', \"RuleName\" text NOT NULL DEFAULT '', \"MinAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"MaxAmount\" numeric(18,2) NULL, \"StepsJson\" text NOT NULL DEFAULT '[]', \"IsActive\" boolean NOT NULL DEFAULT true, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now(), \"UpdatedAtUtc\" timestamp NULL)",
                $"CREATE INDEX IF NOT EXISTS \"IX_ApprovalMatrixRules_Org_DocType\" ON {S}.\"ApprovalMatrixRules\" (\"OrgId\", \"DocType\", \"IsActive\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"ApprovalInstances\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{defOrg}', \"RuleId\" integer NULL, \"RuleName\" text NOT NULL DEFAULT '', \"DocType\" text NOT NULL DEFAULT 'PNK', \"DocId\" text NOT NULL DEFAULT '', \"DocCode\" text NOT NULL DEFAULT '', \"Amount\" numeric(18,2) NOT NULL DEFAULT 0, \"CurrentLevel\" integer NOT NULL DEFAULT 1, \"TotalLevels\" integer NOT NULL DEFAULT 1, \"CurrentStepRole\" text NOT NULL DEFAULT '', \"Status\" text NOT NULL DEFAULT 'PENDING', \"RequestedBy\" text NOT NULL DEFAULT '', \"DelegatedTo\" text NULL, \"StepsJson\" text NOT NULL DEFAULT '[]', \"MetadataJson\" text NULL, \"EscalatedCount\" integer NOT NULL DEFAULT 0, \"LastEscalatedAtUtc\" timestamp NULL, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now(), \"DueAtUtc\" timestamp NULL, \"CompletedAtUtc\" timestamp NULL)",
                $"CREATE INDEX IF NOT EXISTS \"IX_ApprovalInstances_Org_Status_Due\" ON {S}.\"ApprovalInstances\" (\"OrgId\", \"Status\", \"DueAtUtc\")",
                $"CREATE INDEX IF NOT EXISTS \"IX_ApprovalInstances_Org_Doc\" ON {S}.\"ApprovalInstances\" (\"OrgId\", \"DocType\", \"DocId\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"ApprovalDecisionLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{defOrg}', \"InstanceId\" integer NOT NULL, \"Level\" integer NOT NULL DEFAULT 1, \"ActorId\" text NOT NULL DEFAULT '', \"Decision\" text NOT NULL DEFAULT '', \"Comment\" text NOT NULL DEFAULT '', \"DecidedAtUtc\" timestamp NOT NULL DEFAULT now())",
                $"CREATE INDEX IF NOT EXISTS \"IX_ApprovalDecisionLogs_Inst\" ON {S}.\"ApprovalDecisionLogs\" (\"InstanceId\", \"DecidedAtUtc\")"
            };
            foreach (var stmt in ddl)
                await db.Database.ExecuteSqlRawAsync(stmt, ct);
        }
        else if (db.Database.IsSqlite())
        {
            var ddl = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS "ApprovalMatrixRules" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ApprovalMatrixRules" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "DocType" TEXT NOT NULL,
                    "RuleName" TEXT NOT NULL,
                    "MinAmount" TEXT NOT NULL DEFAULT '0',
                    "MaxAmount" TEXT NULL,
                    "StepsJson" TEXT NOT NULL DEFAULT '[]',
                    "IsActive" INTEGER NOT NULL DEFAULT 1,
                    "CreatedAtUtc" TEXT NOT NULL,
                    "UpdatedAtUtc" TEXT NULL
                );
                """,
                """
                CREATE TABLE IF NOT EXISTS "ApprovalInstances" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ApprovalInstances" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "RuleId" INTEGER NULL,
                    "RuleName" TEXT NOT NULL,
                    "DocType" TEXT NOT NULL,
                    "DocId" TEXT NOT NULL,
                    "DocCode" TEXT NOT NULL,
                    "Amount" TEXT NOT NULL DEFAULT '0',
                    "CurrentLevel" INTEGER NOT NULL DEFAULT 1,
                    "TotalLevels" INTEGER NOT NULL DEFAULT 1,
                    "CurrentStepRole" TEXT NOT NULL DEFAULT '',
                    "Status" TEXT NOT NULL DEFAULT 'PENDING',
                    "RequestedBy" TEXT NOT NULL DEFAULT '',
                    "DelegatedTo" TEXT NULL,
                    "StepsJson" TEXT NOT NULL DEFAULT '[]',
                    "MetadataJson" TEXT NULL,
                    "EscalatedCount" INTEGER NOT NULL DEFAULT 0,
                    "LastEscalatedAtUtc" TEXT NULL,
                    "CreatedAtUtc" TEXT NOT NULL,
                    "DueAtUtc" TEXT NULL,
                    "CompletedAtUtc" TEXT NULL
                );
                """,
                """
                CREATE TABLE IF NOT EXISTS "ApprovalDecisionLogs" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_ApprovalDecisionLogs" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "InstanceId" INTEGER NOT NULL,
                    "Level" INTEGER NOT NULL DEFAULT 1,
                    "ActorId" TEXT NOT NULL DEFAULT '',
                    "Decision" TEXT NOT NULL DEFAULT '',
                    "Comment" TEXT NOT NULL DEFAULT '',
                    "DecidedAtUtc" TEXT NOT NULL
                );
                """
            };
            foreach (var stmt in ddl)
                await db.Database.ExecuteSqlRawAsync(stmt, ct);
        }

        await SeedDefaultsAsync(db, ct);
    }

    public static async Task SeedDefaultsAsync(AppDbContext db, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        if (!await db.ApprovalMatrixRules.AsNoTracking().AnyAsync(ct))
        {
            var rules = new List<ApprovalMatrixRule>
            {
                new()
                {
                    DocType = "PNK",
                    RuleName = "PNK Tiêu chuẩn (<= 50M VND)",
                    MinAmount = 0m,
                    MaxAmount = 50_000_000m,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 24, "Kế toán trưởng")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "PNK",
                    RuleName = "PNK Giá trị cao (> 50M - 200M VND)",
                    MinAmount = 50_000_001m,
                    MaxAmount = 200_000_000m,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 12, "Kế toán trưởng"),
                        new ApprovalStepConfig(2, "Kế toán trưởng", 24, "Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "PNK",
                    RuleName = "PNK Trọng yếu (> 200M VND)",
                    MinAmount = 200_000_001m,
                    MaxAmount = null,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 8, "Kế toán trưởng"),
                        new ApprovalStepConfig(2, "Kế toán trưởng", 12, "Giám đốc"),
                        new ApprovalStepConfig(3, "Giám đốc", 24, "Ban Tổng Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "PXK",
                    RuleName = "PXK Tiêu chuẩn (<= 50M VND)",
                    MinAmount = 0m,
                    MaxAmount = 50_000_000m,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 24, "Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "PXK",
                    RuleName = "PXK Giá trị lớn (> 50M VND)",
                    MinAmount = 50_000_001m,
                    MaxAmount = null,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 12, "Kế toán trưởng"),
                        new ApprovalStepConfig(2, "Giám đốc", 24, "Ban Tổng Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "KIEM_KE",
                    RuleName = "Kiểm kê chênh lệch nhỏ (<= 10M VND)",
                    MinAmount = 0m,
                    MaxAmount = 10_000_000m,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 24, "Kế toán trưởng")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "KIEM_KE",
                    RuleName = "Kiểm kê chênh lệch lớn (> 10M VND)",
                    MinAmount = 10_000_001m,
                    MaxAmount = null,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 8, "Kế toán trưởng"),
                        new ApprovalStepConfig(2, "Kế toán trưởng", 16, "Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "HUY_HANG",
                    RuleName = "Hủy hàng định mức nhỏ (<= 10M VND)",
                    MinAmount = 0m,
                    MaxAmount = 10_000_000m,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 24, "Kế toán trưởng")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "HUY_HANG",
                    RuleName = "Hủy hàng / Thanh lý lớn (> 10M VND)",
                    MinAmount = 10_000_001m,
                    MaxAmount = null,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 8, "Kế toán trưởng"),
                        new ApprovalStepConfig(2, "Kế toán trưởng", 12, "Giám đốc"),
                        new ApprovalStepConfig(3, "Giám đốc", 24, "Ban Tổng Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                },
                new()
                {
                    DocType = "CHUYEN_KHO",
                    RuleName = "Điều chuyển kho nội bộ",
                    MinAmount = 0m,
                    MaxAmount = null,
                    StepsJson = ApprovalWorkflowEngine.SerializeSteps([
                        new ApprovalStepConfig(1, "QL Kho vận", 24, "Giám đốc")
                    ]),
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-7)
                }
            };
            db.ApprovalMatrixRules.AddRange(rules);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.ApprovalInstances.AsNoTracking().AnyAsync(ct))
        {
            var allRules = await db.ApprovalMatrixRules.AsNoTracking().ToListAsync(ct);
            var pnkHigh = ApprovalWorkflowEngine.MatchBestRule(allRules, "PNK", 78_500_000m);
            var pxkHigh = ApprovalWorkflowEngine.MatchBestRule(allRules, "PXK", 112_000_000m);
            var kkHigh = ApprovalWorkflowEngine.MatchBestRule(allRules, "KIEM_KE", 18_400_000m);
            var huyHigh = ApprovalWorkflowEngine.MatchBestRule(allRules, "HUY_HANG", 24_500_000m);

            var inst1 = new ApprovalInstance
            {
                RuleId = pnkHigh?.Id,
                RuleName = pnkHigh?.RuleName ?? "PNK Giá trị cao (> 50M - 200M VND)",
                DocType = "PNK",
                DocId = "PN-2026-089",
                DocCode = "PN-2026-089",
                Amount = 78_500_000m,
                CurrentLevel = 1,
                TotalLevels = 2,
                CurrentStepRole = "QL Kho vận",
                Status = "PENDING",
                RequestedBy = "thukho.hn@vinawms.vn",
                StepsJson = pnkHigh?.StepsJson ?? "[]",
                MetadataJson = JsonSerializer.Serialize(new { warehouse = "KHO-HN", supplier = "Hyundai Thành Công", itemCount = 12, note = "Nhập lô phụ tùng bảo dưỡng Q4" }, JsonOpts),
                CreatedAtUtc = now.AddHours(-3),
                DueAtUtc = now.AddHours(9)
            };

            var inst2 = new ApprovalInstance
            {
                RuleId = pxkHigh?.Id,
                RuleName = pxkHigh?.RuleName ?? "PXK Giá trị lớn (> 50M VND)",
                DocType = "PXK",
                DocId = "PX-2026-042",
                DocCode = "PX-2026-042",
                Amount = 112_000_000m,
                CurrentLevel = 2,
                TotalLevels = 2,
                CurrentStepRole = "Giám đốc",
                Status = "PENDING",
                RequestedBy = "sales.hcm@vinawms.vn",
                DelegatedTo = "phogiamdoc.kho@vinawms.vn",
                StepsJson = pxkHigh?.StepsJson ?? "[]",
                MetadataJson = JsonSerializer.Serialize(new { warehouse = "KHO-HCM", customer = "Xưởng DV Miền Nam", itemCount = 18, note = "Xuất đại lý theo đơn SO-2026-098" }, JsonOpts),
                CreatedAtUtc = now.AddHours(-16),
                DueAtUtc = now.AddHours(8)
            };

            var inst3 = new ApprovalInstance
            {
                RuleId = kkHigh?.Id,
                RuleName = kkHigh?.RuleName ?? "Kiểm kê chênh lệch lớn (> 10M VND)",
                DocType = "KIEM_KE",
                DocId = "KK-2026-015",
                DocCode = "KK-2026-015",
                Amount = 18_400_000m,
                CurrentLevel = 1,
                TotalLevels = 2,
                CurrentStepRole = "QL Kho vận",
                Status = "PENDING",
                RequestedBy = "thukho.ca1@vinawms.vn",
                StepsJson = kkHigh?.StepsJson ?? "[]",
                MetadataJson = JsonSerializer.Serialize(new { warehouse = "KHO-HN", varianceQty = -14, bin = "Khu A-01-01", note = "Chênh lệch kiểm kê định kỳ nhóm A > 10M" }, JsonOpts),
                CreatedAtUtc = now.AddHours(-14),
                DueAtUtc = now.AddHours(-6)
            };

            var inst4 = new ApprovalInstance
            {
                RuleId = huyHigh?.Id,
                RuleName = huyHigh?.RuleName ?? "Hủy hàng / Thanh lý lớn (> 10M VND)",
                DocType = "HUY_HANG",
                DocId = "HY-2026-007",
                DocCode = "HY-2026-007",
                Amount = 24_500_000m,
                CurrentLevel = 2,
                TotalLevels = 3,
                CurrentStepRole = "Kế toán trưởng",
                Status = "PENDING",
                RequestedBy = "kcs.kho@vinawms.vn",
                StepsJson = huyHigh?.StepsJson ?? "[]",
                MetadataJson = JsonSerializer.Serialize(new { warehouse = "KHO-HCM", reason = "Hàng quá hạn HSD & hư hỏng bao bì", itemCount = 5 }, JsonOpts),
                CreatedAtUtc = now.AddHours(-26),
                DueAtUtc = now.AddHours(-2)
            };

            db.ApprovalInstances.AddRange(inst1, inst2, inst3, inst4);
            await db.SaveChangesAsync(ct);

            db.ApprovalDecisionLogs.AddRange(
                new ApprovalDecisionLog { InstanceId = inst1.Id, Level = 0, ActorId = inst1.RequestedBy, Decision = "SUBMIT", Comment = "Trình duyệt phiếu nhập kho giá trị cao (> 50M)", DecidedAtUtc = inst1.CreatedAtUtc },
                new ApprovalDecisionLog { InstanceId = inst2.Id, Level = 0, ActorId = inst2.RequestedBy, Decision = "SUBMIT", Comment = "Trình duyệt phiếu xuất kho đại lý > 50M", DecidedAtUtc = inst2.CreatedAtUtc },
                new ApprovalDecisionLog { InstanceId = inst2.Id, Level = 1, ActorId = "qlkho.hcm@vinawms.vn", Decision = "APPROVE", Comment = "Đã kiểm tra đủ tồn kho FEFO và chứng từ SO", DecidedAtUtc = now.AddHours(-10) },
                new ApprovalDecisionLog { InstanceId = inst2.Id, Level = 2, ActorId = "giamdoc@vinawms.vn", Decision = "DELEGATE", Comment = "Ủy quyền cho Phó Giám đốc Kho xử lý trong thời gian công tác", DecidedAtUtc = now.AddHours(-5) },
                new ApprovalDecisionLog { InstanceId = inst3.Id, Level = 0, ActorId = inst3.RequestedBy, Decision = "SUBMIT", Comment = "Trình duyệt chênh lệch kiểm kê > 10M VND", DecidedAtUtc = inst3.CreatedAtUtc },
                new ApprovalDecisionLog { InstanceId = inst4.Id, Level = 0, ActorId = inst4.RequestedBy, Decision = "SUBMIT", Comment = "Đề xuất hủy lô hàng hết hạn sử dụng", DecidedAtUtc = inst4.CreatedAtUtc },
                new ApprovalDecisionLog { InstanceId = inst4.Id, Level = 1, ActorId = "qlkho.hcm@vinawms.vn", Decision = "APPROVE", Comment = "Xác nhận biên bản KCS hàng quá hạn", DecidedAtUtc = now.AddHours(-15) }
            );
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<List<ApprovalRuleDto>> ListRulesAsync(string? docType = null, CancellationToken ct = default)
    {
        var q = db.ApprovalMatrixRules.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(docType))
        {
            var norm = ApprovalWorkflowEngine.NormalizeDocType(docType);
            q = q.Where(r => r.DocType == norm);
        }
        var items = await q.ToListAsync(ct);
        return items
            .OrderBy(r => r.DocType)
            .ThenBy(r => r.MinAmount)
            .ThenBy(r => r.Id)
            .Select(ToRuleDto)
            .ToList();
    }

    public async Task<ApprovalRuleDto> CreateRuleAsync(ApprovalRuleUpsertReq req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.RuleName))
            throw new ArgumentException("Vui lòng nhập tên quy tắc phê duyệt.");
        if (req.MinAmount < 0)
            throw new ArgumentException("Ngưỡng tối thiểu không được âm.");
        if (req.MaxAmount.HasValue && req.MaxAmount.Value < req.MinAmount)
            throw new ArgumentException("Ngưỡng tối đa phải lớn hơn hoặc bằng ngưỡng tối thiểu.");

        var rule = new ApprovalMatrixRule
        {
            DocType = ApprovalWorkflowEngine.NormalizeDocType(req.DocType),
            RuleName = req.RuleName.Trim(),
            MinAmount = req.MinAmount,
            MaxAmount = req.MaxAmount,
            StepsJson = ApprovalWorkflowEngine.SerializeSteps(req.Steps),
            IsActive = req.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.ApprovalMatrixRules.Add(rule);
        await db.SaveChangesAsync(ct);
        return ToRuleDto(rule);
    }

    public async Task<(bool Ok, string? Error, ApprovalRuleDto? Rule)> UpdateRuleAsync(int id, ApprovalRuleUpsertReq req, CancellationToken ct = default)
    {
        var rule = await db.ApprovalMatrixRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule == null) return (false, "Không tìm thấy quy tắc phê duyệt.", null);
        if (string.IsNullOrWhiteSpace(req.RuleName)) return (false, "Vui lòng nhập tên quy tắc phê duyệt.", null);
        if (req.MinAmount < 0) return (false, "Ngưỡng tối thiểu không được âm.", null);
        if (req.MaxAmount.HasValue && req.MaxAmount.Value < req.MinAmount)
            return (false, "Ngưỡng tối đa phải lớn hơn hoặc bằng ngưỡng tối thiểu.", null);

        rule.DocType = ApprovalWorkflowEngine.NormalizeDocType(req.DocType);
        rule.RuleName = req.RuleName.Trim();
        rule.MinAmount = req.MinAmount;
        rule.MaxAmount = req.MaxAmount;
        rule.StepsJson = ApprovalWorkflowEngine.SerializeSteps(req.Steps);
        rule.IsActive = req.IsActive;
        rule.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return (true, null, ToRuleDto(rule));
    }

    public async Task<bool> DeleteRuleAsync(int id, CancellationToken ct = default)
    {
        var rule = await db.ApprovalMatrixRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule == null) return false;
        db.ApprovalMatrixRules.Remove(rule);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ApprovalRuleDto?> MatchRuleAsync(string docType, decimal amount, CancellationToken ct = default)
    {
        var rules = await db.ApprovalMatrixRules.AsNoTracking().ToListAsync(ct);
        var match = ApprovalWorkflowEngine.MatchBestRule(rules, docType, amount);
        return match == null ? null : ToRuleDto(match);
    }

    public async Task<(bool Ok, string Msg, ApprovalInstanceDto? Instance)> SubmitAsync(SubmitApprovalReq req, string actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.DocCode))
            return (false, "Cần mã chứng từ (DocCode) để trình duyệt.", null);
        if (req.Amount < 0)
            return (false, "Giá trị chứng từ không hợp lệ.", null);

        var normType = ApprovalWorkflowEngine.NormalizeDocType(req.DocType);
        var docId = string.IsNullOrWhiteSpace(req.DocId) ? req.DocCode.Trim() : req.DocId.Trim();
        var docCode = req.DocCode.Trim();

        var existingPending = await db.ApprovalInstances.AsNoTracking()
            .FirstOrDefaultAsync(i => i.DocType == normType && (i.DocId == docId || i.DocCode == docCode) && i.Status == "PENDING", ct);
        if (existingPending != null)
        {
            var existingDto = await GetInstanceAsync(existingPending.Id, ct);
            return (false, $"Chứng từ {docCode} đang có luồng phê duyệt #{existingPending.Id} chờ xử lý.", existingDto);
        }

        var rules = await db.ApprovalMatrixRules.AsNoTracking().ToListAsync(ct);
        var matched = ApprovalWorkflowEngine.MatchBestRule(rules, normType, req.Amount);
        var steps = ApprovalWorkflowEngine.ParseSteps(matched?.StepsJson);
        var firstStep = steps[0];
        var now = DateTime.UtcNow;

        string? metaJson = null;
        if (req.Metadata != null)
        {
            metaJson = req.Metadata is JsonElement je ? je.GetRawText() : JsonSerializer.Serialize(req.Metadata, JsonOpts);
        }

        var instance = new ApprovalInstance
        {
            RuleId = matched?.Id,
            RuleName = matched?.RuleName ?? $"Mặc định {normType}",
            DocType = normType,
            DocId = docId,
            DocCode = docCode,
            Amount = req.Amount,
            CurrentLevel = 1,
            TotalLevels = steps.Count,
            CurrentStepRole = firstStep.Role,
            Status = "PENDING",
            RequestedBy = actor,
            StepsJson = ApprovalWorkflowEngine.SerializeSteps(steps),
            MetadataJson = metaJson,
            CreatedAtUtc = now,
            DueAtUtc = now.AddHours(firstStep.TimeoutHours)
        };

        db.ApprovalInstances.Add(instance);
        await db.SaveChangesAsync(ct);

        db.ApprovalDecisionLogs.Add(new ApprovalDecisionLog
        {
            InstanceId = instance.Id,
            Level = 0,
            ActorId = actor,
            Decision = "SUBMIT",
            Comment = $"Trình duyệt theo quy tắc '{instance.RuleName}' ({steps.Count} cấp)",
            DecidedAtUtc = now
        });
        await db.SaveChangesAsync(ct);

        var dto = await GetInstanceAsync(instance.Id, ct);
        return (true, $"Đã trình duyệt {docCode} qua {steps.Count} cấp (Cấp 1: {firstStep.Role}).", dto);
    }

    public async Task<(bool Ok, string Msg, ApprovalInstanceDto? Instance)> DecideAsync(int instanceId, DecideApprovalReq req, string actor, CancellationToken ct = default)
    {
        var inst = await db.ApprovalInstances.FirstOrDefaultAsync(i => i.Id == instanceId, ct);
        if (inst == null) return (false, "Không tìm thấy hồ sơ phê duyệt.", null);
        if (!string.Equals(inst.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
            return (false, $"Hồ sơ #{inst.Id} đã ở trạng thái {inst.Status}, không thể xử lý thêm.", await GetInstanceAsync(inst.Id, ct));

        var action = (req.Action ?? "").Trim().ToUpperInvariant();
        var comment = (req.Comment ?? "").Trim();
        var now = DateTime.UtcNow;
        var steps = ApprovalWorkflowEngine.ParseSteps(inst.StepsJson);

        switch (action)
        {
            case "APPROVE":
            {
                db.ApprovalDecisionLogs.Add(new ApprovalDecisionLog
                {
                    InstanceId = inst.Id,
                    Level = inst.CurrentLevel,
                    ActorId = actor,
                    Decision = "APPROVE",
                    Comment = string.IsNullOrWhiteSpace(comment) ? $"Phê duyệt cấp {inst.CurrentLevel}" : comment,
                    DecidedAtUtc = now
                });

                if (inst.CurrentLevel < inst.TotalLevels)
                {
                    inst.CurrentLevel += 1;
                    var nextStep = steps.FirstOrDefault(s => s.Level == inst.CurrentLevel) ?? steps[^1];
                    inst.CurrentStepRole = nextStep.Role;
                    inst.DelegatedTo = null;
                    inst.DueAtUtc = now.AddHours(nextStep.TimeoutHours);
                    await db.SaveChangesAsync(ct);
                    return (true, $"Đã duyệt cấp {inst.CurrentLevel - 1}. Chuyển tiếp cấp {inst.CurrentLevel}/{inst.TotalLevels} ({inst.CurrentStepRole}).", await GetInstanceAsync(inst.Id, ct));
                }

                inst.Status = "APPROVED";
                inst.DelegatedTo = null;
                inst.CompletedAtUtc = now;
                await db.SaveChangesAsync(ct);
                return (true, $"Đã phê duyệt hoàn tất chứng từ {inst.DocCode} ({inst.TotalLevels}/{inst.TotalLevels} cấp).", await GetInstanceAsync(inst.Id, ct));
            }
            case "REJECT":
            {
                if (string.IsNullOrWhiteSpace(comment))
                    return (false, "Bắt buộc nhập lý do khi từ chối phê duyệt.", null);

                inst.Status = "REJECTED";
                inst.CompletedAtUtc = now;
                db.ApprovalDecisionLogs.Add(new ApprovalDecisionLog
                {
                    InstanceId = inst.Id,
                    Level = inst.CurrentLevel,
                    ActorId = actor,
                    Decision = "REJECT",
                    Comment = comment,
                    DecidedAtUtc = now
                });
                await db.SaveChangesAsync(ct);
                return (true, $"Đã từ chối chứng từ {inst.DocCode} tại cấp {inst.CurrentLevel}.", await GetInstanceAsync(inst.Id, ct));
            }
            case "RETURN":
            {
                if (string.IsNullOrWhiteSpace(comment))
                    return (false, "Bắt buộc nhập lý do khi trả lại chứng từ yêu cầu chỉnh sửa.", null);

                inst.Status = "RETURNED";
                inst.CompletedAtUtc = now;
                db.ApprovalDecisionLogs.Add(new ApprovalDecisionLog
                {
                    InstanceId = inst.Id,
                    Level = inst.CurrentLevel,
                    ActorId = actor,
                    Decision = "RETURN",
                    Comment = comment,
                    DecidedAtUtc = now
                });
                await db.SaveChangesAsync(ct);
                return (true, $"Đã trả lại chứng từ {inst.DocCode} cho người đề xuất.", await GetInstanceAsync(inst.Id, ct));
            }
            case "DELEGATE":
            {
                if (string.IsNullOrWhiteSpace(req.DelegateTo))
                    return (false, "Vui lòng chọn hoặc nhập người nhận ủy quyền phê duyệt.", null);

                var target = req.DelegateTo.Trim();
                inst.DelegatedTo = target;
                db.ApprovalDecisionLogs.Add(new ApprovalDecisionLog
                {
                    InstanceId = inst.Id,
                    Level = inst.CurrentLevel,
                    ActorId = actor,
                    Decision = "DELEGATE",
                    Comment = string.IsNullOrWhiteSpace(comment) ? $"Ủy quyền cấp {inst.CurrentLevel} cho {target}" : $"{comment} (Ủy quyền -> {target})",
                    DecidedAtUtc = now
                });
                await db.SaveChangesAsync(ct);
                return (true, $"Đã ủy quyền cấp {inst.CurrentLevel} của {inst.DocCode} cho {target}.", await GetInstanceAsync(inst.Id, ct));
            }
            default:
                return (false, $"Hành động '{req.Action}' không hợp lệ (chỉ hỗ trợ Approve, Reject, Return, Delegate).", null);
        }
    }

    public async Task<object> GetInboxAsync(string? scope, string actor, string[] actorRoles, string? docType = null, string? q = null, CancellationToken ct = default)
    {
        var instances = await db.ApprovalInstances.AsNoTracking()
            .OrderByDescending(i => i.CreatedAtUtc)
            .ToListAsync(ct);
        var logs = await db.ApprovalDecisionLogs.AsNoTracking()
            .OrderBy(l => l.DecidedAtUtc)
            .ToListAsync(ct);

        var logsByInst = logs.GroupBy(l => l.InstanceId).ToDictionary(g => g.Key, g => g.ToList());
        var now = DateTime.UtcNow;

        var dtos = instances.Select(i => ToInstanceDto(i, logsByInst.GetValueOrDefault(i.Id) ?? [], now)).ToList();

        bool IsPendingMe(ApprovalInstanceDto x) =>
            x.Status == "PENDING" && (
                (!string.IsNullOrWhiteSpace(x.DelegatedTo) && x.DelegatedTo.Equals(actor, StringComparison.OrdinalIgnoreCase)) ||
                ApprovalWorkflowEngine.RoleMatches(x.CurrentStepRole, actorRoles));

        var summary = new
        {
            total = dtos.Count,
            pendingMe = dtos.Count(IsPendingMe),
            delegated = dtos.Count(x => x.Status == "PENDING" && !string.IsNullOrWhiteSpace(x.DelegatedTo)),
            overdue = dtos.Count(x => x.IsOverdue),
            approved = dtos.Count(x => x.Status == "APPROVED"),
            rejected = dtos.Count(x => x.Status == "REJECTED" || x.Status == "RETURNED")
        };

        IEnumerable<ApprovalInstanceDto> filtered = dtos;
        var sc = (scope ?? "all").Trim().ToLowerInvariant();
        filtered = sc switch
        {
            "pending_me" => filtered.Where(IsPendingMe),
            "delegated" => filtered.Where(x => x.Status == "PENDING" && !string.IsNullOrWhiteSpace(x.DelegatedTo)),
            "overdue" => filtered.Where(x => x.IsOverdue),
            _ => filtered
        };

        if (!string.IsNullOrWhiteSpace(docType) && !docType.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var norm = ApprovalWorkflowEngine.NormalizeDocType(docType);
            filtered = filtered.Where(x => x.DocType == norm);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            filtered = filtered.Where(x =>
                x.DocCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.RuleName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.RequestedBy.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                x.CurrentStepRole.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                (x.DelegatedTo?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var list = filtered.ToList();
        return new { items = list, total = list.Count, summary };
    }

    public async Task<ApprovalInstanceDto?> GetInstanceAsync(int instanceId, CancellationToken ct = default)
    {
        var inst = await db.ApprovalInstances.AsNoTracking().FirstOrDefaultAsync(i => i.Id == instanceId, ct);
        if (inst == null) return null;
        var logs = await db.ApprovalDecisionLogs.AsNoTracking()
            .Where(l => l.InstanceId == instanceId)
            .OrderBy(l => l.DecidedAtUtc)
            .ToListAsync(ct);
        return ToInstanceDto(inst, logs, DateTime.UtcNow);
    }

    public async Task<ApprovalInstanceDto?> GetByDocAsync(string docType, string docId, string? docCode = null, CancellationToken ct = default)
    {
        var norm = ApprovalWorkflowEngine.NormalizeDocType(docType);
        var q = db.ApprovalInstances.AsNoTracking().Where(i => i.DocType == norm);
        if (!string.IsNullOrWhiteSpace(docId) && !string.IsNullOrWhiteSpace(docCode))
        {
            var idTrim = docId.Trim();
            var codeTrim = docCode.Trim();
            q = q.Where(i => i.DocId == idTrim || i.DocCode == codeTrim);
        }
        else if (!string.IsNullOrWhiteSpace(docId))
        {
            var idTrim = docId.Trim();
            q = q.Where(i => i.DocId == idTrim || i.DocCode == idTrim);
        }
        else if (!string.IsNullOrWhiteSpace(docCode))
        {
            var codeTrim = docCode.Trim();
            q = q.Where(i => i.DocCode == codeTrim);
        }
        else
        {
            return null;
        }

        var inst = await q.OrderByDescending(i => i.CreatedAtUtc).FirstOrDefaultAsync(ct);
        if (inst == null) return null;
        var logs = await db.ApprovalDecisionLogs.AsNoTracking()
            .Where(l => l.InstanceId == inst.Id)
            .OrderBy(l => l.DecidedAtUtc)
            .ToListAsync(ct);
        return ToInstanceDto(inst, logs, DateTime.UtcNow);
    }

    public async Task<(int EscalatedCount, List<ApprovalInstanceDto> EscalatedItems)> EscalateOverdueAsync(string actor, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var overdue = await db.ApprovalInstances
            .Where(i => i.Status == "PENDING" && i.DueAtUtc != null && i.DueAtUtc <= now)
            .ToListAsync(ct);

        if (overdue.Count == 0) return (0, []);

        var escalatedIds = new List<int>();
        foreach (var inst in overdue)
        {
            var steps = ApprovalWorkflowEngine.ParseSteps(inst.StepsJson);
            var step = steps.FirstOrDefault(s => s.Level == inst.CurrentLevel) ?? steps[^1];
            var prevRole = inst.CurrentStepRole;
            var escalateRole = string.IsNullOrWhiteSpace(step.EscalateToRole) ? "Giám đốc" : step.EscalateToRole;

            inst.CurrentStepRole = escalateRole;
            inst.DelegatedTo = null;
            inst.EscalatedCount += 1;
            inst.LastEscalatedAtUtc = now;
            inst.DueAtUtc = now.AddHours(Math.Max(1, step.TimeoutHours));

            db.ApprovalDecisionLogs.Add(new ApprovalDecisionLog
            {
                InstanceId = inst.Id,
                Level = inst.CurrentLevel,
                ActorId = actor,
                Decision = "ESCALATE",
                Comment = $"Quá hạn SLA cấp {inst.CurrentLevel} ({prevRole}) -> Tự động leo thang lên {escalateRole}",
                DecidedAtUtc = now
            });
            escalatedIds.Add(inst.Id);
        }

        await db.SaveChangesAsync(ct);

        var dtos = new List<ApprovalInstanceDto>();
        foreach (var id in escalatedIds)
        {
            var dto = await GetInstanceAsync(id, ct);
            if (dto != null) dtos.Add(dto);
        }
        return (dtos.Count, dtos);
    }

    public async Task<object> GetReplenishmentPlanAsync(int? warehouseId = null, string? priority = null, string? q = null, CancellationToken ct = default)
    {
        var warehouses = await db.Warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync(ct);
        if (warehouseId.HasValue)
            warehouses = warehouses.Where(w => w.Id == warehouseId.Value).ToList();

        var products = await db.Products.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.Code).ToListAsync(ct);
        var postedDocs = await db.Docs.AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Status == DocStatus.Posted)
            .ToListAsync(ct);
        var draftInDocs = await db.Docs.AsNoTracking()
            .Include(d => d.Lines)
            .Where(d => d.Type == DocType.In && d.Status == DocStatus.Draft)
            .ToListAsync(ct);
        var reservations = await db.WmsStockReservations.AsNoTracking()
            .Where(r => r.Status == "RESERVED")
            .ToListAsync(ct);

        var stockMap = new Dictionary<(int WhId, int ProdId), int>();
        foreach (var d in postedDocs)
        {
            foreach (var l in d.Lines)
            {
                if (d.Type == DocType.In && d.ToWarehouseId is int toId)
                    stockMap[(toId, l.ProductId)] = stockMap.GetValueOrDefault((toId, l.ProductId)) + l.Quantity;
                else if (d.Type == DocType.Out && d.FromWarehouseId is int fromId)
                    stockMap[(fromId, l.ProductId)] = stockMap.GetValueOrDefault((fromId, l.ProductId)) - l.Quantity;
                else if (d.Type == DocType.Transfer)
                {
                    if (d.FromWarehouseId is int fId)
                        stockMap[(fId, l.ProductId)] = stockMap.GetValueOrDefault((fId, l.ProductId)) - l.Quantity;
                    if (d.ToWarehouseId is int tId)
                        stockMap[(tId, l.ProductId)] = stockMap.GetValueOrDefault((tId, l.ProductId)) + l.Quantity;
                }
            }
        }

        var pendingInMap = new Dictionary<(int WhId, int ProdId), int>();
        foreach (var d in draftInDocs)
        {
            if (d.ToWarehouseId is not int whId) continue;
            foreach (var l in d.Lines)
                pendingInMap[(whId, l.ProductId)] = pendingInMap.GetValueOrDefault((whId, l.ProductId)) + l.Quantity;
        }

        var reservedMap = reservations
            .GroupBy(r => (r.WarehouseId, r.ProductId))
            .ToDictionary(g => g.Key, g => (int)g.Sum(x => Math.Max(0m, x.QtyReserved - x.QtyPicked)));

        var items = new List<ReplenishmentPlanItemDto>();
        foreach (var w in warehouses)
        {
            foreach (var p in products)
            {
                var onHand = stockMap.GetValueOrDefault((w.Id, p.Id));
                var reserved = reservedMap.GetValueOrDefault((w.Id, p.Id));
                var pendingIn = pendingInMap.GetValueOrDefault((w.Id, p.Id));
                var netAvail = onHand - reserved;
                var min = p.MinStock;
                var opt = p.QtyEffSt > 0 ? p.QtyEffSt : (min > 0 ? min * 2 : 50);
                var max = p.MaxStock > 0 ? p.MaxStock : Math.Max(opt, min * 3);

                var projected = netAvail + pendingIn;
                var suggested = projected < opt ? Math.Max(0, max - projected) : 0;

                string prio;
                if (netAvail <= 0 || (min > 0 && netAvail < min * 0.5m)) prio = "CRITICAL";
                else if (min > 0 && netAvail <= min) prio = "HIGH";
                else if (suggested > 0) prio = "MEDIUM";
                else prio = "OK";

                var estValue = suggested * p.CostPrice;
                items.Add(new ReplenishmentPlanItemDto(
                    WarehouseId: w.Id,
                    WarehouseCode: w.Code,
                    WarehouseName: w.Name,
                    ProductId: p.Id,
                    ProductCode: p.Code,
                    ProductName: p.Name,
                    Uom: p.Uom,
                    Category: p.Category ?? "",
                    OnHandQty: onHand,
                    ReservedQty: reserved,
                    PendingInboundQty: pendingIn,
                    NetAvailableQty: netAvail,
                    MinStock: min,
                    OptimalStock: opt,
                    MaxStock: max,
                    SuggestedOrderQty: suggested,
                    CostPrice: p.CostPrice,
                    EstimatedOrderValue: estValue,
                    Priority: prio,
                    RequiresMultiStepApproval: estValue > 50_000_000m));
            }
        }

        var prioOrder = new Dictionary<string, int> { ["CRITICAL"] = 0, ["HIGH"] = 1, ["MEDIUM"] = 2, ["OK"] = 3 };
        var summary = new
        {
            totalRows = items.Count,
            criticalCount = items.Count(i => i.Priority == "CRITICAL"),
            belowMinCount = items.Count(i => i.Priority is "CRITICAL" or "HIGH"),
            needReplenishCount = items.Count(i => i.SuggestedOrderQty > 0),
            totalSuggestedQty = items.Sum(i => i.SuggestedOrderQty),
            totalEstimatedBudget = items.Sum(i => i.EstimatedOrderValue)
        };

        IEnumerable<ReplenishmentPlanItemDto> filtered = items;
        if (!string.IsNullOrWhiteSpace(priority) && !priority.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var pr = priority.Trim().ToUpperInvariant();
            filtered = pr == "BELOW_MIN"
                ? filtered.Where(i => i.Priority is "CRITICAL" or "HIGH")
                : filtered.Where(i => i.Priority == pr);
        }
        else
        {
            filtered = filtered.Where(i => i.SuggestedOrderQty > 0 || i.Priority != "OK");
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            filtered = filtered.Where(i =>
                i.ProductCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.ProductName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.WarehouseCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                i.Category.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        var result = filtered
            .OrderBy(i => prioOrder.GetValueOrDefault(i.Priority, 9))
            .ThenByDescending(i => i.EstimatedOrderValue)
            .ToList();

        return new { items = result, total = result.Count, summary };
    }

    public async Task<(bool Ok, string Msg, int? DocId, string? DocCode, ApprovalInstanceDto? Approval)> CreateReplenishmentReceiptDraftAsync(
        CreateReplenishmentReceiptReq req,
        string actor,
        CancellationToken ct = default)
    {
        if (req.WarehouseId <= 0)
            return (false, "Vui lòng chọn Kho nhập bổ sung.", null, null, null);
        var validItems = (req.Items ?? []).Where(i => i.ProductId > 0 && i.Qty > 0).ToList();
        if (validItems.Count == 0)
            return (false, "Cần chọn ít nhất 1 mặt hàng có số lượng đề xuất > 0.", null, null, null);

        var prodIds = validItems.Select(x => x.ProductId).Distinct().ToList();
        var prods = await db.Products.AsNoTracking().Where(p => prodIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var lines = new List<StockDocLine>();
        foreach (var it in validItems)
        {
            if (!prods.TryGetValue(it.ProductId, out var p)) continue;
            lines.Add(new StockDocLine
            {
                ProductId = p.Id,
                Quantity = it.Qty,
                UnitPrice = p.CostPrice,
                UnitCode = p.Uom,
                VatRate = p.VatRate > 0 ? p.VatRate : 10m,
                Remark = "Bổ sung tồn kho từ Hoạch định Replenishment"
            });
        }

        if (lines.Count == 0)
            return (false, "Không tìm thấy hàng hóa hợp lệ để tạo phiếu nhập.", null, null, null);

        var doc = new StockDoc
        {
            Type = DocType.In,
            InvType = "NHAP_MUA",
            ToWarehouseId = req.WarehouseId,
            CustomerCode = string.IsNullOrWhiteSpace(req.CustomerCode) ? "NCC-HTC" : req.CustomerCode.Trim(),
            PartnerName = "Nhà cung cấp Bổ sung định mức",
            Note = string.IsNullOrWhiteSpace(req.Note) ? "Phiếu nhập bổ sung tồn kho tự động từ Replenishment Planner" : req.Note.Trim()
        };

        var saved = await invOps.SaveInvInAsync(doc, lines, actor);
        ApprovalInstanceDto? approval = null;
        if (req.SubmitForApproval)
        {
            var (_, _, inst) = await SubmitAsync(new SubmitApprovalReq(
                DocType: "PNK",
                DocId: saved.Id.ToString(),
                DocCode: saved.Code,
                Amount: saved.TotalValAfterDesc > 0 ? saved.TotalValAfterDesc : saved.TotalValBeforeVat,
                Metadata: new { warehouseId = req.WarehouseId, lineCount = lines.Count, source = "REPLENISHMENT_PLANNER" }), actor, ct);
            approval = inst;
        }

        return (true, $"Đã tạo Phiếu nhập bổ sung {saved.Code} ({lines.Count} dòng).", saved.Id, saved.Code, approval);
    }

    private static ApprovalRuleDto ToRuleDto(ApprovalMatrixRule r) =>
        new(
            Id: r.Id,
            DocType: r.DocType,
            RuleName: r.RuleName,
            MinAmount: r.MinAmount,
            MaxAmount: r.MaxAmount,
            IsActive: r.IsActive,
            CreatedAtUtc: r.CreatedAtUtc,
            UpdatedAtUtc: r.UpdatedAtUtc,
            Steps: ApprovalWorkflowEngine.ParseSteps(r.StepsJson));

    private static ApprovalInstanceDto ToInstanceDto(ApprovalInstance i, List<ApprovalDecisionLog> logs, DateTime now)
    {
        JsonElement? meta = null;
        if (!string.IsNullOrWhiteSpace(i.MetadataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(i.MetadataJson);
                meta = doc.RootElement.Clone();
            }
            catch
            {
                meta = null;
            }
        }

        var isOverdue = string.Equals(i.Status, "PENDING", StringComparison.OrdinalIgnoreCase)
            && i.DueAtUtc.HasValue
            && i.DueAtUtc.Value < now;

        return new ApprovalInstanceDto(
            Id: i.Id,
            RuleId: i.RuleId,
            RuleName: i.RuleName,
            DocType: i.DocType,
            DocId: i.DocId,
            DocCode: i.DocCode,
            Amount: i.Amount,
            CurrentLevel: i.CurrentLevel,
            TotalLevels: i.TotalLevels,
            CurrentStepRole: i.CurrentStepRole,
            Status: i.Status,
            RequestedBy: i.RequestedBy,
            DelegatedTo: i.DelegatedTo,
            EscalatedCount: i.EscalatedCount,
            LastEscalatedAtUtc: i.LastEscalatedAtUtc,
            CreatedAtUtc: i.CreatedAtUtc,
            DueAtUtc: i.DueAtUtc,
            CompletedAtUtc: i.CompletedAtUtc,
            IsOverdue: isOverdue,
            Steps: ApprovalWorkflowEngine.ParseSteps(i.StepsJson),
            Metadata: meta,
            DecisionLogs: logs.Select(l => new ApprovalDecisionLogDto(
                l.Id,
                l.InstanceId,
                l.Level,
                l.ActorId,
                l.Decision,
                l.Comment,
                l.DecidedAtUtc)).ToList());
    }
}
