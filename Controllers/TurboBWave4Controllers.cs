using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Controllers;

// ═══════════════════════════════════════════════════════════════════════════
// MVC CONTROLLERS — TURBO-B WAVE 4 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

public class Sys_UserController(ITurboBWave4Service w4) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 1 W4: Đổi mật khẩu (admin reset, không kiểm tra MK cũ — port 1:1 ShowPopupChangePassword.cshtml — Sys_User).</summary>
    [HttpGet]
    public async Task<IActionResult> ShowPopupChangePassword(string? usercode)
    {
        var users = await w4.GetSysUsersAsync();
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode)
            ? (users.FirstOrDefault()?.UserCode ?? "ADMIN")
            : usercode.Trim();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string usercode, string passnew, string confpass)
    {
        try
        {
            var u = await w4.ChangePasswordAsync(new ChangePasswordReq
            {
                UserCode = usercode,
                PassNew = passnew,
                ConfPass = confpass
            }, Actor());
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return Json(new { Success = true, Messages = new[] { $"Thay đổi mật khẩu thành công cho '{u.UserCode}'!" } });
            TempData["Success"] = $"Thay đổi mật khẩu thành công cho '{u.UserCode}'!";
        }
        catch (SkycicBizException ex)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return Json(new { Success = false, ErrorCode = ex.ErrCode, Detail = ex.Message });
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowPopupChangePassword), new { usercode });
    }

    /// <summary>Màn 2 W4: Đổi mật khẩu có kiểm tra mật khẩu cũ (port 1:1 ShowPopupChangePasswordCheckOld.cshtml — Sys_User).</summary>
    [HttpGet]
    public async Task<IActionResult> ShowPopupChangePasswordCheckOld(string? usercode)
    {
        var users = await w4.GetSysUsersAsync();
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode)
            ? (users.FirstOrDefault()?.UserCode ?? "ADMIN")
            : usercode.Trim();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePasswordCheckOld(string usercode, string passold, string passnew, string confpass)
    {
        try
        {
            var u = await w4.ChangePasswordCheckOldAsync(new ChangePasswordCheckOldReq
            {
                UserCode = usercode,
                PassOld = passold,
                PassNew = passnew,
                ConfPass = confpass
            }, Actor());
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return Json(new { Success = true, Messages = new[] { $"Thay đổi mật khẩu thành công cho '{u.UserCode}'!" } });
            TempData["Success"] = $"Thay đổi mật khẩu thành công cho '{u.UserCode}'!";
        }
        catch (SkycicBizException ex)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return Json(new { Success = false, ErrorCode = ex.ErrCode, Detail = ex.Message });
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowPopupChangePasswordCheckOld), new { usercode });
    }

    /// <summary>Màn 3 W4: Đăng ký ngừng sử dụng dịch vụ (port 1:1 StopService.cshtml — Sys_User / Mst_NNT).</summary>
    [HttpGet]
    public async Task<IActionResult> StopService()
    {
        ViewBag.History = await w4.GetStopServiceRequestsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopService(string lydo, string? lydoKhac, string? userCode, string? networkId, string? mst)
    {
        try
        {
            var saved = await w4.CreateStopServiceAsync(new StopServiceReq
            {
                UserCode = userCode,
                NetworkId = networkId,
                Mst = mst,
                ReasonCode = lydo,
                OtherReasonDetail = lydoKhac
            }, Actor());
            TempData["Success"] = $"Đã ghi nhận yêu cầu ngừng dịch vụ #{saved.Id} ({saved.ReasonText}).";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(StopService));
    }
}

public class RegisterController(ITurboBWave4Service w4) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 4 W4: Khởi tạo mạng/hệ thống sau thanh toán (port 1:1 ShowPopupGenNetwork.cshtml — MstSv_Mst_Network).</summary>
    [HttpGet]
    public async Task<IActionResult> ShowPopupGenNetwork(string? orderCode, string? networkId)
    {
        ViewBag.Orders = await w4.GetOrdersAsync();
        ViewBag.Networks = await w4.GetNetworksAsync();
        ViewBag.OrderCode = orderCode;
        ViewBag.NetworkId = networkId;
        var status = await w4.CheckRegisterOrderAndGenNetworkAsync(orderCode, networkId, Actor());
        return View(status);
    }

    /// <summary>Màn 5 W4: Kết quả trả về từ VNPay đăng ký mạng mới (port 1:1 VnPayReturn.cshtml — OS_Inos_Order).</summary>
    [HttpGet]
    public async Task<IActionResult> VnPayReturn([FromQuery] VnPayReturnReq req)
    {
        VnPayReturnResult res;
        if (!string.IsNullOrWhiteSpace(req.vnp_ResponseCode) || !string.IsNullOrWhiteSpace(req.vnp_TxnRef) || !string.IsNullOrWhiteSpace(req.OrderCode))
        {
            res = await w4.ProcessRegisterVnPayReturnAsync(req, Actor());
        }
        else
        {
            var orders = await w4.GetOrdersAsync();
            var latest = orders.FirstOrDefault();
            res = new VnPayReturnResult
            {
                Success = latest != null && latest.Status == "APPROVED",
                Message = latest != null
                    ? (latest.Status == "APPROVED" ? "Giao dịch được thực hiện thành công. Cảm ơn quý khách đã sử dụng dịch vụ" : "Đơn hàng đang chờ xác nhận thanh toán")
                    : "Chưa có giao dịch VNPay trả về.",
                Order = latest
            };
        }
        ViewBag.Msg = res.Message;
        ViewBag.Success = res.Success;
        ViewBag.Orders = await w4.GetOrdersAsync();
        return View(res);
    }

    [HttpPost]
    public async Task<IActionResult> CheckOrderStatus(string? orderCode, string? networkId)
    {
        var st = await w4.CheckRegisterOrderAndGenNetworkAsync(orderCode, networkId, Actor());
        return Json(new
        {
            Success = st.GenStatus != "FAILED",
            Ready = st.Ready,
            GenStatus = st.GenStatus,
            OrderCode = st.OrderCode,
            NetworkId = st.NetworkId,
            RedirectUrl = st.RedirectUrl,
            Detail = st.Detail
        });
    }
}

public class LicenseController(ITurboBWave4Service w4) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    /// <summary>Màn 6 W4: Mua thêm License (port 1:1 ShowPopupLicense.cshtml — OS_Inos_Package).</summary>
    [HttpGet]
    public async Task<IActionResult> ShowPopupLicense()
    {
        ViewBag.OrgId = TenantContext.DefaultOrgId.ToString("D");
        ViewBag.OrgLicenses = await w4.GetOrgLicensesAsync();
        ViewBag.Orders = await w4.GetOrdersAsync();
        return View(await w4.GetPackagesAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OS_Inos_OrderService_GetDiscountCode(string discountcode, string? dealercode)
    {
        try
        {
            var dc = await w4.ValidateDiscountCodeAsync(discountcode, dealercode);
            return Json(new
            {
                Success = true,
                DiscountCode = dc.DiscountCode,
                DiscountType = dc.DiscountType,
                DiscountAmount = dc.DiscountAmount,
                RemainQty = dc.RemainQty
            });
        }
        catch (SkycicBizException ex)
        {
            return Json(new { Success = false, ErrorCode = ex.ErrCode, Detail = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrderInos(string? dlCode, string? discountCode, string? paymentType, List<string>? selectedPackages, string? remark)
    {
        try
        {
            var items = (selectedPackages ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => new CreateLicenseOrderItemReq { PackageId = p.Trim(), Qty = 1 })
                .ToList();
            var order = await w4.CreateLicenseOrderAsync(new CreateLicenseOrderReq
            {
                InosOrgId = TenantContext.DefaultOrgId.ToString("D"),
                DlCode = dlCode,
                DiscountCode = discountCode,
                PaymentType = paymentType ?? "0",
                Remark = remark,
                AutoApprove = paymentType == "0",
                Items = items
            }, Actor());
            TempData["Success"] = $"Đã tạo đơn mua License '{order.OrderCode}' — Tổng thanh toán: {order.TotalAmountActual:N0} VND ({order.Status}).";
            if (order.PaymentType == "0")
                return RedirectToAction(nameof(VnPayReturnLiceseAdd), new { orderCode = order.OrderCode, vnp_TxnRef = order.PaymentCode, vnp_ResponseCode = "00" });
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowPopupLicense));
    }

    /// <summary>Màn 7 W4: Kết quả VNPay mua thêm License (port 1:1 VnPayReturnLiceseAdd.cshtml — OS_Inos_OrgLicense).</summary>
    [HttpGet]
    public async Task<IActionResult> VnPayReturnLiceseAdd([FromQuery] VnPayReturnReq req)
    {
        VnPayReturnResult res;
        if (!string.IsNullOrWhiteSpace(req.vnp_ResponseCode) || !string.IsNullOrWhiteSpace(req.vnp_TxnRef) || !string.IsNullOrWhiteSpace(req.OrderCode))
        {
            res = await w4.ProcessLicenseVnPayReturnAsync(req, Actor());
        }
        else
        {
            var orders = await w4.GetOrdersAsync();
            var latest = orders.FirstOrDefault();
            res = new VnPayReturnResult
            {
                Success = latest != null && latest.Status == "APPROVED",
                Message = latest != null && latest.Status == "APPROVED"
                    ? "Giao dịch được thực hiện thành công. Cảm ơn quý khách đã sử dụng dịch vụ"
                    : "Chưa có giao dịch VNPay mua License.",
                Order = latest,
                Licenses = await w4.GetOrgLicensesAsync()
            };
        }
        ViewBag.NetworkID = "NET-HTC-01";
        ViewBag.Msg = res.Message;
        ViewBag.OrgLicenses = await w4.GetOrgLicensesAsync();
        return View(res);
    }

    [HttpPost]
    public async Task<IActionResult> CheckOrderStatus(string? orderCode)
    {
        var st = await w4.CheckLicenseOrderAndActivateAsync(orderCode, Actor());
        return Json(new
        {
            Success = st.GenStatus != "FAILED",
            Ready = st.Ready,
            GenStatus = st.GenStatus,
            OrderCode = st.OrderCode,
            RedirectUrl = st.RedirectUrl,
            Detail = st.Detail
        });
    }
}

public partial class DashboardRptController
{
    private static List<string>? ParseWidgetInvList(string? lstinvcode, string? invCodes)
    {
        if (!string.IsNullOrWhiteSpace(lstinvcode))
        {
            try
            {
                var arr = JsonSerializer.Deserialize<List<string>>(lstinvcode);
                if (arr != null && arr.Count > 0) return arr;
            }
            catch { }
        }
        return ParseInvCodes(invCodes);
    }

    [HttpPost]
    public async Task<IActionResult> FilterWgInventoryBalance(string? lstinvcode, string? invCodes, string? q, string? productGrpCode)
    {
        var filter = new WgInvBalanceFilter { InvCodes = ParseWidgetInvList(lstinvcode, invCodes), Q = q, ProductGrpCode = productGrpCode };
        return PartialView("BindData_WG_Rpt_Inv_InventoryBalance", await tb.GetWgInventoryBalanceAsync(filter));
    }

    [HttpPost]
    public async Task<IActionResult> FilterWgSummaryInPivot(DateTime? fromDate, DateTime? toDate, string? lstinvcode, string? invCodes, string? q)
    {
        var filter = new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = ParseWidgetInvList(lstinvcode, invCodes), Q = q };
        return PartialView("BindData_WG_Rpt_Summary_In_Pivot", await tb.GetWgSummaryInPivotAsync(filter));
    }

    [HttpPost]
    public async Task<IActionResult> FilterWgSummaryOutPivot(DateTime? fromDate, DateTime? toDate, string? lstinvcode, string? invCodes, string? q)
    {
        var filter = new WgSummaryPivotFilter { FromDate = fromDate, ToDate = toDate, InvCodes = ParseWidgetInvList(lstinvcode, invCodes), Q = q };
        return PartialView("BindData_WG_Rpt_Summary_Out_Pivot", await tb.GetWgSummaryOutPivotAsync(filter));
    }
}

public class InvF_InventoryInFGController(ITurboBWave4Service w4, IWmsService wms) : Controller
{
    private string Actor() => User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? "web";

    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Q = q;
        return View(await w4.GetInventoryInFGsAsync(q));
    }

    /// <summary>Màn 11 W4: Danh sách Serial/Barcode nhập kho thành phẩm (port 1:1 ShowPopupSerial.cshtml — InvF_InventoryInFGInstSerial).</summary>
    [HttpGet]
    public async Task<IActionResult> ShowPopupSerial(string? ifinvinfgno, string? partcode)
    {
        var docs = await w4.GetInventoryInFGsAsync();
        var targetNo = string.IsNullOrWhiteSpace(ifinvinfgno) ? (docs.FirstOrDefault()?.IF_InvInFGNo ?? "") : ifinvinfgno.Trim();
        ViewBag.Docs = docs;
        ViewBag.IF_InvInFGNo = targetNo;
        ViewBag.PartCode = partcode;
        return View(await w4.GetSerialsAsync(targetNo, partcode));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSerial(string ifinvinfgno, string partcode, string serialno)
    {
        try
        {
            await w4.AddSerialAsync(new InvFInventoryInFGInstSerial
            {
                IF_InvInFGNo = ifinvinfgno,
                PartCode = partcode,
                SerialNo = serialno
            }, Actor());
            TempData["Success"] = $"Đã thêm Barcode/Serial '{serialno}'.";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(ShowPopupSerial), new { ifinvinfgno, partcode });
    }

    /// <summary>Màn 12 W4: Sửa phiếu nhập kho thành phẩm (port 1:1 Update.cshtml — InvF_InventoryInFG).</summary>
    [HttpGet]
    public async Task<IActionResult> Update(string? ifinvinfgno)
    {
        var docs = await w4.GetInventoryInFGsAsync();
        var targetNo = string.IsNullOrWhiteSpace(ifinvinfgno) ? (docs.FirstOrDefault()?.IF_InvInFGNo ?? "") : ifinvinfgno.Trim();
        var doc = await w4.GetInventoryInFGAsync(targetNo) ?? new InvFInventoryInFG { IF_InvInFGNo = targetNo };
        ViewBag.Docs = docs;
        ViewBag.Warehouses = await wms.WarehousesAsync();
        ViewBag.Products = await wms.ProductsAsync();
        return View(doc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string ifInvInFgNo, string? invCode, string? formInType, string? pmType, string? dlCode, string? mst, string? remark,
        List<string>? selectedPartCodes, List<string>? partCodes, List<string>? partNames, List<decimal>? qtys, List<DateTime?>? productionDates)
    {
        try
        {
            var chosen = new HashSet<string>(selectedPartCodes ?? [], StringComparer.OrdinalIgnoreCase);
            var details = new List<InvFInventoryInFGDtlItemReq>();
            var count = partCodes?.Count ?? 0;
            for (int i = 0; i < count; i++)
            {
                var pc = partCodes![i]?.Trim() ?? "";
                if (string.IsNullOrEmpty(pc)) continue;
                if (chosen.Count > 0 && !chosen.Contains(pc)) continue;
                details.Add(new InvFInventoryInFGDtlItemReq
                {
                    PartCode = pc,
                    PartName = (partNames != null && i < partNames.Count) ? partNames[i] : null,
                    Qty = (qtys != null && i < qtys.Count) ? qtys[i] : 0m,
                    ProductionDate = (productionDates != null && i < productionDates.Count) ? productionDates[i] : null
                });
            }

            var saved = await w4.UpdateInventoryInFGPartialAsync(ifInvInFgNo, new InvFInventoryInFGUpdateReq
            {
                InvCode = invCode,
                FormInType = formInType,
                PMType = pmType,
                DLCode = dlCode,
                MST = mst,
                Remark = remark,
                Details = details.Count > 0 ? details : null
            }, Actor());
            TempData["Success"] = $"Sửa phiếu nhập kho thành phẩm '{saved.IF_InvInFGNo}' thành công!";
        }
        catch (SkycicBizException ex)
        {
            TempData["Error"] = $"[{ex.ErrCode}] {ex.Message}";
        }
        return RedirectToAction(nameof(Update), new { ifinvinfgno = ifInvInFgNo });
    }
}
