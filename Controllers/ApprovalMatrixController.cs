using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

/// <summary>
/// REST API v1 cho Ma trận Phê duyệt nhiều cấp (erp-multistep-approval-matrix)
/// và Hoạch định Bổ sung tồn kho (Replenishment Planner).
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class ApprovalMatrixController(IApprovalMatrixService svc) : ControllerBase
{
    private string Actor() =>
        User?.Identity?.Name
        ?? User?.FindFirstValue("email")
        ?? User?.FindFirstValue("sub")
        ?? "api";

    private string[] ActorRoles()
    {
        var roles = User?.FindAll("role")
            .Concat(User.FindAll(ClaimTypes.Role))
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];
        return roles;
    }

    private ObjectResult? NotAdmin() => VinaCore.Core.Security.VinaScreenRbacEndpoints.IsAdminPrincipal(User) ? null
        : StatusCode(403, new { ok = false, error = "Chỉ quản trị viên được thay đổi quy tắc phê duyệt." });

    // ── 1. Approval Matrix Rules ──

    [HttpGet("approval-matrix/rules")]
    public async Task<IActionResult> ListRules([FromQuery] string? docType, CancellationToken ct)
    {
        var items = await svc.ListRulesAsync(docType, ct);
        return Ok(new { items, total = items.Count });
    }

    [HttpPost("approval-matrix/rules")]
    public async Task<IActionResult> CreateRule([FromBody] ApprovalRuleUpsertReq req, CancellationToken ct)
    {
        if (NotAdmin() is { } denied) return denied;
        try
        {
            var created = await svc.CreateRuleAsync(req, ct);
            return Ok(new { ok = true, rule = created, msg = $"Đã tạo quy tắc phê duyệt '{created.RuleName}'." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { ok = false, error = ex.Message });
        }
    }

    public sealed class UpdateRuleBodyReq
    {
        public int Id { get; set; }
        public string DocType { get; set; } = "PNK";
        public string RuleName { get; set; } = "";
        public decimal MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public List<ApprovalStepConfig> Steps { get; set; } = [];
        public bool IsActive { get; set; } = true;
    }

    [HttpPut("approval-matrix/rules")]
    public async Task<IActionResult> UpdateRuleFromBody([FromBody] UpdateRuleBodyReq req, CancellationToken ct)
    {
        if (NotAdmin() is { } denied) return denied;
        if (req.Id <= 0) return BadRequest(new { ok = false, error = "Thiếu Id quy tắc cần cập nhật." });
        var (ok, err, rule) = await svc.UpdateRuleAsync(
            req.Id,
            new ApprovalRuleUpsertReq(req.DocType, req.RuleName, req.MinAmount, req.MaxAmount, req.Steps, req.IsActive),
            ct);
        if (!ok) return BadRequest(new { ok = false, error = err });
        return Ok(new { ok = true, rule, msg = $"Đã cập nhật quy tắc '{rule?.RuleName}'." });
    }

    [HttpPut("approval-matrix/rules/{id:int}")]
    public async Task<IActionResult> UpdateRule(int id, [FromBody] ApprovalRuleUpsertReq req, CancellationToken ct)
    {
        if (NotAdmin() is { } denied) return denied;
        var (ok, err, rule) = await svc.UpdateRuleAsync(id, req, ct);
        if (!ok) return BadRequest(new { ok = false, error = err });
        return Ok(new { ok = true, rule, msg = $"Đã cập nhật quy tắc '{rule?.RuleName}'." });
    }

    [HttpDelete("approval-matrix/rules/{id:int}")]
    public async Task<IActionResult> DeleteRule(int id, CancellationToken ct)
    {
        if (NotAdmin() is { } denied) return denied;
        var deleted = await svc.DeleteRuleAsync(id, ct);
        return deleted
            ? Ok(new { ok = true, msg = "Đã xóa quy tắc phê duyệt." })
            : NotFound(new { ok = false, error = "Không tìm thấy quy tắc phê duyệt." });
    }

    // ── 2. Approval Workflow Instances & Unified Inbox ──

    [HttpGet("approvals/match-rule")]
    public async Task<IActionResult> MatchRule([FromQuery] string docType, [FromQuery] decimal amount, CancellationToken ct)
    {
        var rule = await svc.MatchRuleAsync(docType, amount, ct);
        return Ok(new { rule });
    }

    [HttpGet("approvals/by-doc")]
    public async Task<IActionResult> GetByDoc([FromQuery] string docType, [FromQuery] string? docId, [FromQuery] string? docCode, CancellationToken ct)
    {
        var inst = await svc.GetByDocAsync(docType, docId ?? "", docCode, ct);
        var normType = ApprovalWorkflowEngine.NormalizeDocType(docType);
        return Ok(new { instance = inst, docType = normType });
    }

    [HttpGet("approvals/inbox")]
    public async Task<IActionResult> GetInbox(
        [FromQuery] string? scope,
        [FromQuery] string? docType,
        [FromQuery] string? q,
        CancellationToken ct)
    {
        var res = await svc.GetInboxAsync(scope, Actor(), ActorRoles(), docType, q, ct);
        return Ok(res);
    }

    [HttpGet("approvals/{instanceId:int}")]
    public async Task<IActionResult> GetInstance(int instanceId, CancellationToken ct)
    {
        var inst = await svc.GetInstanceAsync(instanceId, ct);
        return inst == null
            ? NotFound(new { ok = false, error = "Không tìm thấy hồ sơ phê duyệt." })
            : Ok(new { instance = inst });
    }

    [HttpPost("approvals/submit")]
    public async Task<IActionResult> Submit([FromBody] SubmitApprovalReq req, CancellationToken ct)
    {
        var (ok, msg, inst) = await svc.SubmitAsync(req, Actor(), ct);
        return ok
            ? Ok(new { ok = true, msg, instance = inst })
            : BadRequest(new { ok = false, error = msg, instance = inst });
    }

    [HttpPost("approvals/{instanceId:int}/decide")]
    public async Task<IActionResult> Decide(int instanceId, [FromBody] DecideApprovalReq req, CancellationToken ct)
    {
        if (await svc.GetInstanceAsync(instanceId, ct) is { } current
            && ApprovalWorkflowEngine.DeniedReason(current, req.Action, Actor(), ActorRoles()) is { } reason)
            return StatusCode(403, new { ok = false, error = reason });
        var (ok, msg, inst) = await svc.DecideAsync(instanceId, req, Actor(), ct);
        return ok
            ? Ok(new { ok = true, msg, instance = inst })
            : BadRequest(new { ok = false, error = msg, instance = inst });
    }

    [HttpPost("approvals/escalate-overdue")]
    public async Task<IActionResult> EscalateOverdue(CancellationToken ct)
    {
        var (count, items) = await svc.EscalateOverdueAsync(Actor(), ct);
        return Ok(new
        {
            ok = true,
            escalatedCount = count,
            items,
            msg = count > 0
                ? $"Đã leo thang {count} hồ sơ quá hạn SLA lên cấp cao hơn."
                : "Không có hồ sơ phê duyệt nào đang quá hạn SLA."
        });
    }

    // ── 3. Replenishment Planner ──

    [HttpGet("replenishment/plan")]
    public async Task<IActionResult> GetReplenishmentPlan(
        [FromQuery] int? warehouseId,
        [FromQuery] string? priority,
        [FromQuery] string? q,
        CancellationToken ct)
    {
        var plan = await svc.GetReplenishmentPlanAsync(warehouseId, priority, q, ct);
        return Ok(plan);
    }

    [HttpPost("replenishment/create-receipt-draft")]
    public async Task<IActionResult> CreateReplenishmentReceiptDraft(
        [FromBody] CreateReplenishmentReceiptReq req,
        CancellationToken ct)
    {
        var (ok, msg, docId, docCode, approval) = await svc.CreateReplenishmentReceiptDraftAsync(req, Actor(), ct);
        return ok
            ? Ok(new { ok = true, msg, docId, docCode, approval })
            : BadRequest(new { ok = false, error = msg });
    }
}
