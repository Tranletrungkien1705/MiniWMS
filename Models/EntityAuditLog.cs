namespace MiniWMS.Models;

/// <summary>
/// Nhật ký kiểm toán cấp trường (Before/After JSON + FieldChange Diff) cho mọi chứng từ &amp; tồn kho WMS.
/// </summary>
public class EntityAuditLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string EntryCode { get; set; } = "";
    public string EntityType { get; set; } = "StockDoc";
    public string EntityId { get; set; } = "";
    public string EntityCode { get; set; } = "";
    public string Action { get; set; } = "UPDATE"; // CREATE | UPDATE | APPROVE | QUARANTINE | ADJUST | POST | CANCEL
    public string Actor { get; set; } = "system";
    public string ActorRole { get; set; } = "Thủ kho";
    public string? Reason { get; set; }
    public string BeforeJson { get; set; } = "{}";
    public string AfterJson { get; set; } = "{}";
    public string FieldChangesJson { get; set; } = "[]";
    public int ChangedFieldsCount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsRestorable { get; set; } = true;
}
