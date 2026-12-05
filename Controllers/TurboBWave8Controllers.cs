using Microsoft.AspNetCore.Mvc;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 8 FINAL-B (9 MÀN HÌNH S→T CANONICAL)
// Tách file TurboBWave8* + attribute routing hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>Màn 1 W8: Inv_CostPriceHist/Templates.</summary>
public class TurboBWave8CostPriceController(ITurboBWave8Service w8) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/Inv_CostPriceHist/Templates")]
    public async Task<IActionResult> Templates(string? productCode, string? invCode, string? q, int page = 1, int pageSize = 20)
    {
        var dto = await w8.GetCostPriceHistTemplatesAsync(productCode, invCode, q, page, pageSize);
        return View("~/Views/Inv_CostPriceHist/Templates.cshtml", dto);
    }

    [HttpPost("/Inv_CostPriceHist/Templates/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string productCode, string invCode, decimal upInv, DateTime? effectDTimeUtc, string? formNo, string? calcPeriodName, bool flagAllProduct, bool flagIsCurrent, string? remark)
    {
        try
        {
            var saved = await w8.SaveCostPriceHistAsync(new CostPriceHistSaveReq
            {
                ProductCode = productCode,
                InvCode = invCode,
                UPInv = upInv,
                EffectDTimeUTC = effectDTimeUtc,
                FormNo = formNo,
                CalcPeriodName = calcPeriodName,
                FlagAllProduct = flagAllProduct,
                FlagIsCurrent = flagIsCurrent,
                Remark = remark
            }, Actor());
            TempData["Success"] = $"Đã lưu lịch sử giá vốn '{saved.ProductCode}' ({saved.UPInv:N0} đ).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Templates), new { productCode, invCode });
    }

    [HttpPost("/Inv_CostPriceHist/Templates/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? productCode, string? invCode, string? q)
    {
        try
        {
            await w8.DeleteCostPriceHistAsync(id);
            TempData["Success"] = $"Đã xóa bản ghi giá vốn #{id}.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Templates), new { productCode, invCode, q });
    }
}

/// <summary>Màn 2 &amp; 3 W8: InvF_InventoryOut/TemplateExportCross &amp; Template_ScriptsExportCross.</summary>
public class TurboBWave8ExportCrossController(ITurboBWave8Service w8) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/InvF_InventoryOut/TemplateExportCross")]
    public async Task<IActionResult> TemplateExportCross(string? if_invoutno)
    {
        var dto = await w8.GetExportCrossTemplateAsync(if_invoutno);
        return View("~/Views/InvF_InventoryOut/TemplateExportCross.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryOut/TemplateExportCross/AttachFile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAttachFile(string if_invoutno, string attachFileName, string attachFilePath, string? attachFileSpec, string? attachFileDesc, long fileSize, bool flagIsFilePath = true, bool flagActive = true)
    {
        try
        {
            var created = await w8.AddAttachFileAsync(new AttachFileCreateReq
            {
                IF_InvOutNo = if_invoutno,
                AttachFileName = attachFileName,
                AttachFilePath = attachFilePath,
                AttachFileSpec = attachFileSpec,
                AttachFileDesc = attachFileDesc,
                FileSize = fileSize,
                FlagIsFilePath = flagIsFilePath,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã đính kèm file '{created.AttachFileName}' (#{created.Idx}) cho phiếu '{created.IF_InvOutNo}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(TemplateExportCross), new { if_invoutno });
    }

    [HttpPost("/InvF_InventoryOut/TemplateExportCross/DeleteAttachFile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAttachFile(int id, string? if_invoutno)
    {
        try
        {
            await w8.DeleteAttachFileAsync(id);
            TempData["Success"] = $"Đã xóa file đính kèm #{id}.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(TemplateExportCross), new { if_invoutno });
    }

    [HttpGet("/InvF_InventoryOut/Template_ScriptsExportCross")]
    public async Task<IActionResult> TemplateScriptsExportCross(string? if_invoutno)
    {
        var dto = await w8.GetExportCrossTemplateAsync(if_invoutno);
        return View("~/Views/InvF_InventoryOut/Template_ScriptsExportCross.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryOut/Template_ScriptsExportCross/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveScriptsExportCross(
        string if_invoutno,
        [FromForm] List<string> productCodes,
        [FromForm] List<string> actualLocations,
        [FromForm] List<int> qtyOuts,
        [FromForm] List<decimal> upOuts,
        [FromForm] List<decimal> upOutDescs,
        [FromForm] List<string?> remarks)
    {
        try
        {
            var lines = new List<ExportCrossBatchLineInput>();
            var n = productCodes.Count;
            for (var i = 0; i < n; i++)
            {
                if (string.IsNullOrWhiteSpace(productCodes[i])) continue;
                lines.Add(new ExportCrossBatchLineInput
                {
                    ProductCode = productCodes[i],
                    ActualLocation = i < actualLocations.Count ? actualLocations[i] : null,
                    QtyOut = i < qtyOuts.Count ? qtyOuts[i] : 0,
                    UPOut = i < upOuts.Count ? upOuts[i] : 0,
                    UPOutDesc = i < upOutDescs.Count ? upOutDescs[i] : 0,
                    Remark = i < remarks.Count ? remarks[i] : null
                });
            }
            await w8.SaveExportCrossBatchAsync(new ExportCrossBatchSaveReq
            {
                IF_InvOutNo = if_invoutno,
                Scoped = true,
                VisibleProductCodes = lines.Select(x => x.ProductCode).Distinct().ToList(),
                Lines = lines
            }, Actor());
            TempData["Success"] = $"Đã lưu lưới xuất chéo kho cho phiếu '{if_invoutno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(TemplateScriptsExportCross), new { if_invoutno });
    }
}

/// <summary>Màn 4 &amp; 7 W8: InvFInventoryReturnSup/Template_Scripts &amp; showOptionProductInInvIn.</summary>
public class TurboBWave8ReturnSupController(ITurboBWave8Service w8) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    [HttpGet("/InvFInventoryReturnSup/Template_Scripts")]
    public async Task<IActionResult> TemplateScripts(string? if_invreturnsupno)
    {
        var dto = await w8.GetReturnSupTemplateScriptsAsync(if_invreturnsupno);
        return View("~/Views/InvFInventoryReturnSup/Template_Scripts.cshtml", dto);
    }

    [HttpPost("/InvFInventoryReturnSup/Template_Scripts/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTemplateScripts(
        string if_invreturnsupno,
        decimal? totalValReturnSupDesc,
        [FromForm] List<string> productCodes,
        [FromForm] List<string> actualLocations,
        [FromForm] List<decimal> qtys,
        [FromForm] List<decimal> upReturnSups,
        [FromForm] List<string?> unitCodes,
        [FromForm] List<string?> remarks)
    {
        try
        {
            var lines = new List<ReturnSupLineInput>();
            for (var i = 0; i < productCodes.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(productCodes[i])) continue;
                lines.Add(new ReturnSupLineInput
                {
                    ProductCode = productCodes[i],
                    ActualLocation = i < actualLocations.Count ? actualLocations[i] : "",
                    Qty = i < qtys.Count ? qtys[i] : 0,
                    UpReturnSup = i < upReturnSups.Count ? upReturnSups[i] : 0,
                    UnitCode = i < unitCodes.Count ? unitCodes[i] : null,
                    Remark = i < remarks.Count ? remarks[i] : null
                });
            }
            await w8.SaveReturnSupTemplateScriptsAsync(new ReturnSupBatchSaveReq
            {
                IF_InvReturnSupNo = if_invreturnsupno,
                Scoped = true,
                VisibleProductCodes = lines.Select(x => x.ProductCode).Distinct().ToList(),
                TotalValReturnSupDesc = totalValReturnSupDesc,
                Lines = lines
            }, Actor());
            TempData["Success"] = $"Đã cập nhật lưới trả NCC cho phiếu '{if_invreturnsupno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(TemplateScripts), new { if_invreturnsupno });
    }

    [HttpGet("/InvFInventoryReturnSup/showOptionProductInInvIn")]
    public async Task<IActionResult> ShowOptionProductInInvIn(string? customerCodeSys, string? if_invinno, string? if_invreturnsupno, string? q, int page = 1, int pageSize = 20)
    {
        var dto = await w8.GetOptionProductInInvInAsync(customerCodeSys, if_invinno, if_invreturnsupno, q, page, pageSize);
        return View("~/Views/InvFInventoryReturnSup/showOptionProductInInvIn.cshtml", dto);
    }

    [HttpPost("/InvFInventoryReturnSup/showOptionProductInInvIn/Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyOptionProductInInvIn(string if_invreturnsupno, string? if_invinno, string? customerCodeSys, [FromForm] List<string> productCodes)
    {
        try
        {
            var added = await w8.ApplyOptionProductInInvInAsync(if_invreturnsupno, if_invinno, productCodes, Actor());
            TempData["Success"] = $"Đã áp dụng {added} hàng hóa từ phiếu nhập vào phiếu trả NCC '{if_invreturnsupno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowOptionProductInInvIn), new { customerCodeSys, if_invinno, if_invreturnsupno });
    }
}

/// <summary>Màn 5, 6, 8, 9 W8: InvFInvAudit/Template, InvF_InventoryCusReturn/showOptionProductInOrder, InvF_InventoryIn/showInvCodeInActual_Old &amp; Scripts.</summary>
public class TurboBWave8AuditInCusController(ITurboBWave8Service w8) : Controller
{
    private string Actor() => HttpContext?.User?.Identity?.Name ?? HttpContext?.User?.FindFirst("sub")?.Value ?? "web";

    // Màn 5: InvFInvAudit/Template
    [HttpGet("/InvFInvAudit/Template")]
    public async Task<IActionResult> AuditTemplate(string? if_invaudno)
    {
        var dto = await w8.GetAuditTemplateAsync(if_invaudno);
        return View("~/Views/InvFInvAudit/Template.cshtml", dto);
    }

    [HttpPost("/InvFInvAudit/Template/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAuditTemplate(string templateCode, string templateName, string invCodeAudit, string defaultInventoryAction, bool defaultFlagExist, bool defaultFlagAudit, bool includeLot, bool includeSerial, string? remark, bool flagActive = true, string? if_invaudno = null)
    {
        try
        {
            var saved = await w8.SaveAuditTemplateAsync(new AuditTemplateSaveReq
            {
                TemplateCode = templateCode,
                TemplateName = templateName,
                InvCodeAudit = invCodeAudit,
                DefaultInventoryAction = defaultInventoryAction,
                DefaultFlagExist = defaultFlagExist,
                DefaultFlagAudit = defaultFlagAudit,
                IncludeLot = includeLot,
                IncludeSerial = includeSerial,
                Remark = remark,
                FlagActive = flagActive
            }, Actor());
            TempData["Success"] = $"Đã lưu mẫu kiểm kê '{saved.TemplateCode}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(AuditTemplate), new { if_invaudno });
    }

    [HttpPost("/InvFInvAudit/Template/Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyAuditTemplate(string templateCode, string if_invaudno)
    {
        try
        {
            var cnt = await w8.ApplyAuditTemplateToAuditAsync(templateCode, if_invaudno, Actor());
            TempData["Success"] = $"Đã áp dụng mẫu '{templateCode}' cho {cnt} dòng kiểm kê của phiếu '{if_invaudno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(AuditTemplate), new { if_invaudno });
    }

    // Màn 6: InvF_InventoryCusReturn/showOptionProductInOrder
    [HttpGet("/InvF_InventoryCusReturn/showOptionProductInOrder")]
    public async Task<IActionResult> ShowOptionProductInOrder(string? customerCodeSys, string? if_invoutno, string? if_invcusreturnno, string? q, int page = 1, int pageSize = 20)
    {
        var dto = await w8.GetOptionProductInOrderAsync(customerCodeSys, if_invoutno, if_invcusreturnno, q, page, pageSize);
        return View("~/Views/InvF_InventoryCusReturn/showOptionProductInOrder.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryCusReturn/showOptionProductInOrder/Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyOptionProductInOrder(string if_invcusreturnno, string? if_invoutno, string? customerCodeSys, [FromForm] List<string> productCodes)
    {
        try
        {
            var added = await w8.ApplyOptionProductInOrderAsync(if_invcusreturnno, if_invoutno, productCodes, Actor());
            TempData["Success"] = $"Đã thêm {added} hàng hóa từ phiếu xuất vào phiếu KH trả hàng '{if_invcusreturnno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowOptionProductInOrder), new { customerCodeSys, if_invoutno, if_invcusreturnno });
    }

    // Màn 8: InvF_InventoryIn/showInvCodeInActual_Old
    [HttpGet("/InvF_InventoryIn/showInvCodeInActual_Old")]
    public async Task<IActionResult> ShowInvCodeInActualOld(string? if_invinno, string? productCode, string? flagHideBtn)
    {
        var dto = await w8.GetInvInActualOldAsync(if_invinno, productCode, flagHideBtn);
        return View("~/Views/InvF_InventoryIn/showInvCodeInActual_Old.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryIn/showInvCodeInActual_Old/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInvCodeInActualOld(string if_invinno, string productCode, [FromForm] List<string> invCodeInActuals, [FromForm] List<int> qtys)
    {
        try
        {
            var locs = new List<InvInActualOldLocInput>();
            for (var i = 0; i < Math.Min(invCodeInActuals.Count, qtys.Count); i++)
            {
                if (!string.IsNullOrWhiteSpace(invCodeInActuals[i]))
                    locs.Add(new InvInActualOldLocInput { InvCodeInActual = invCodeInActuals[i], Qty = qtys[i] });
            }
            await w8.SaveInvInLocationsOldAsync(new InvInActualOldSaveReq
            {
                IF_InvInNo = if_invinno,
                ProductCode = productCode,
                Locations = locs
            }, Actor());
            TempData["Success"] = $"Đã lưu phân bổ vị trí nhập cho '{productCode}' trên phiếu '{if_invinno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowInvCodeInActualOld), new { if_invinno, productCode });
    }

    // Màn 9: InvF_InventoryIn/Scripts
    [HttpGet("/InvF_InventoryIn/Scripts")]
    public async Task<IActionResult> InvInScripts(string? if_invinno, string? viewType)
    {
        var dto = await w8.GetInvInScriptsAsync(if_invinno, viewType);
        return View("~/Views/InvF_InventoryIn/Scripts.cshtml", dto);
    }

    [HttpPost("/InvF_InventoryIn/Scripts/ChangeStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeInvInStatus(string if_invinno, string targetStatus, bool flagQr, bool flagSynced, string? remark)
    {
        try
        {
            var updated = await w8.ChangeInvInStatusAsync(new InvInStatusChangeReq
            {
                IF_InvInNo = if_invinno,
                TargetStatus = targetStatus,
                FlagQr = flagQr,
                FlagSynced = flagSynced,
                Remark = remark
            }, Actor());
            TempData["Success"] = $"Đã chuyển trạng thái phiếu '{updated.IF_InvInNo}' sang {updated.IF_InvInStatus}.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(InvInScripts), new { if_invinno });
    }
}
