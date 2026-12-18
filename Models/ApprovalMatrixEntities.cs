using System.Text.Json.Serialization;

namespace MiniWMS.Models;

/// <summary>
/// Quy tắc ma trận phê duyệt nhiều cấp theo loại chứng từ và ngưỡng giá trị.
/// </summary>
public class ApprovalMatrixRule : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DocType { get; set; } = "PNK"; // PNK, PXK, KIEM_KE, HUY_HANG, CHUYEN_KHO
    public string RuleName { get; set; } = "";
    public decimal MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public string StepsJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

/// <summary>
/// Phiên phê duyệt đang chạy gắn với một chứng từ kho hoặc yêu cầu nghiệp vụ.
/// </summary>
public class ApprovalInstance : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? RuleId { get; set; }
    public string RuleName { get; set; } = "";
    public string DocType { get; set; } = "PNK";
    public string DocId { get; set; } = "";
    public string DocCode { get; set; } = "";
    public decimal Amount { get; set; }
    public int CurrentLevel { get; set; } = 1;
    public int TotalLevels { get; set; } = 1;
    public string CurrentStepRole { get; set; } = "";
    public string Status { get; set; } = "PENDING"; // PENDING, APPROVED, REJECTED, RETURNED
    public string RequestedBy { get; set; } = "";
    public string? DelegatedTo { get; set; }
    public string StepsJson { get; set; } = "[]";
    public string? MetadataJson { get; set; }
    public int EscalatedCount { get; set; }
    public DateTime? LastEscalatedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public List<ApprovalDecisionLog> DecisionLogs { get; set; } = [];
}

/// <summary>
/// Nhật ký từng hành động phê duyệt / từ chối / trả lại / ủy quyền / leo thang.
/// </summary>
public class ApprovalDecisionLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int InstanceId { get; set; }
    public int Level { get; set; }
    public string ActorId { get; set; } = "";
    public string Decision { get; set; } = ""; // SUBMIT, APPROVE, REJECT, RETURN, DELEGATE, ESCALATE
    public string Comment { get; set; } = "";
    public DateTime DecidedAtUtc { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public ApprovalInstance? Instance { get; set; }
}
