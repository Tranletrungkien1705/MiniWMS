namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 7 — ENTITIES PORT 1:1 TỪ 2020.3.SKYCIC.INVENTORY (DEV/V10)
// Tách file TurboBWave7* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Hằng số mã lỗi chuẩn lấy trực tiếp từ <c>Error.idN.Inventory.cs</c>,
/// <c>Error.Inventory.Biz.ALL.V10.cs</c> và <c>Error.idN.TVAN.cs</c> (2020.3.Skycic.Inventory — 0 mã lỗi bịa).
/// </summary>
public static class Wave7ErrorCodes
{
    // InvF_InventoryOut & InvF_InventoryOutQR
    public const string InvF_InventoryOut_CheckDB_InvOutNoNotFound = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound";
    public const string InvF_InventoryOut_SaveX_InvalidStatus = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus";
    public const string InvF_InventoryOut_SaveX_InvalidValues = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues";
    public const string InvF_InventoryOut_SaveX_InventoryOutQRNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InventoryOutQRNotFound";
    public const string InvF_InventoryOut_SaveX_InventoryOutQRTbl_InvalidQRType = "ErridnInventory.InvF_InventoryOut_SaveX_InventoryOutQRTbl_InvalidQRType";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch";

    // Inv_InventoryBalance (ShowTonKhoPhanBo)
    public const string Inv_InventoryBalance_GetByInvProductX_Inv_InventoryBalanceTblNotFound = "ErridnInventory.Inv_InventoryBalance_GetByInvProductX_Inv_InventoryBalanceTblNotFound";

    // InvF_InventoryCusReturn
    public const string InvF_InventoryCusReturn_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryCusReturn_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_StatusNotMatched";
    public const string InvF_InventoryCusReturn_SaveX_InvalidValues = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues";
    public const string InvF_InventoryCusReturn_SaveX_InvalidCustomerCode = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode";
    public const string InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound";
    public const string InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound";
    public const string InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualFlagActiveNotMath = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualFlagActiveNotMath";

    // InvF_InventoryIn & InvF_InventoryReturnSup
    public const string InvF_InventoryIn_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryReturnSup_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryReturnSup_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryReturnSup_CheckDB_StatusNotMatched";

    // InvF_InvAudit
    public const string InvF_InvAudit_CheckDB_IF_InvAudNoNotFound = "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound";
    public const string InvF_InvAudit_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched";
    public const string InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound";

    // Master & Sys
    public const string Mst_InvInType_CheckDB_InvInTypeNotFound = "ErridnInventory.Mst_InvInType_CheckDB_InvInTypeNotFound";
    public const string Mst_InvInType_CheckDB_FlagActiveNotMatched = "ErridnInventory.Mst_InvInType_CheckDB_FlagActiveNotMatched";
    public const string Mst_Inventory_CheckDB_InventoryNotFound = "ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound";
    public const string Mst_Inventory_CheckDB_InventoryStatusNotMatched = "ErridnInventory.Mst_Inventory_CheckDB_InventoryStatusNotMatched";
    public const string Mst_Customer_CheckDB_CustomerNotFound = "ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound";
    public const string Mst_Customer_CheckDB_FlagActiveNotMatched = "ErridnInventory.Mst_Customer_CheckDB_FlagActiveNotMatched";
    public const string Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound = "ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound";
    public const string Sys_User_CheckDB_UserCodeNotFound = "ErridnInventory.Sys_User_CheckDB_UserCodeNotFound";

    // Invoice / RptSv_Rpt_InvoiceSummary_01
    public const string Invoice_TempInvoice_CheckDB_TempInvoiceNotFound = "ErridnInventory.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound";
    public const string Invoice_TempInvoice_SaveX_InvalidFormNo = "ErridnInventory.Invoice_TempInvoice_SaveX_InvalidFormNo";
    public const string Invoice_TempInvoice_SaveX_InvalidSign = "ErridnInventory.Invoice_TempInvoice_SaveX_InvalidSign";
    public const string myCheck_Invoice_TempInvoice_Invoice_InvalidValue = "ErridnInventory.myCheck_Invoice_TempInvoice_Invoice_InvalidValue";
}

/// <summary>
/// Mã QR xác thực hàng hóa xuất kho — port 1:1 <c>InvF_InventoryOutQR</c>
/// (<c>idn.Skycic.Inventory.Common/Models/InvF_InventoryOutQR.cs</c>, <c>Views/InvF_InventoryOut/TabXacThuc.cshtml</c>).
/// </summary>
public class InvFInventoryOutQR : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string IF_InvOutNo { get; set; } = "";                 // IF_InvOutNo: Số phiếu xuất kho
    public string QRCode { get; set; } = "";                      // QRCode: Mã tra cứu / mã xác thực QR
    public string? NetworkID { get; set; }                        // NetworkID: Mã mạng
    public string ProductCode { get; set; } = "";                 // ProductCode: Mã sản phẩm
    public string? BoxNo { get; set; }                            // BoxNo: Mã hộp
    public string? CanNo { get; set; }                            // CanNo: Mã thùng
    public string QRType { get; set; } = "PRODUCT";               // QRType: Loại mã QR (PRODUCT / BOX / CARTON)
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
    public string? mp_ProductCodeUser { get; set; }               // mp_ProductCodeUser: Mã hàng hóa hiển thị
    public string? mp_ProductName { get; set; }                   // mp_ProductName: Tên hàng hóa hiển thị
}

/// <summary>
/// Phân bổ số lượng tồn kho xuất theo vị trí — port 1:1 <c>Inv_InventoryBalance</c>
/// (<c>Views/ModalCommon/ShowTonKhoPhanBo.cshtml</c>).
/// </summary>
public class InvInventoryBalanceAlloc : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string IF_InvOutNo { get; set; } = "";                 // IF_InvOutNo: Số phiếu xuất tham chiếu
    public string ProductCode { get; set; } = "";                 // ProductCode: Mã hàng hóa
    public string? ProductCodeBase { get; set; }                  // ProductCodeBase: Mã hàng hóa cơ sở
    public string InvCode { get; set; } = "";                     // InvCode: Mã vị trí kho xuất
    public decimal QtyTotalOK { get; set; }                       // QtyTotalOK: Số lượng tồn khả dụng tại vị trí
    public decimal QtyAvailOK { get; set; }                       // QtyAvailOK: Số lượng khả dụng
    public decimal QtyOut { get; set; }                           // QtyOut: Số lượng phân bổ xuất
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Cấu hình nhận thông báo người dùng — port 1:1 <c>NotificationSetting</c>
/// (<c>Views/Notification/Setting.cshtml</c>).
/// </summary>
public class NotificationSettingEntity : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkId: Mã mạng
    public int UserId { get; set; }                               // UserId: Mã ID người dùng
    public string UserCode { get; set; } = "";                    // UserCode: Mã đăng nhập người dùng
    public bool Sound { get; set; } = true;                       // Sound: Bật âm thanh thông báo
    public bool Popup { get; set; } = true;                       // Popup: Bật popup thông báo
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối

    public List<NotificationSettingItemEntity> Items { get; set; } = [];
}

/// <summary>
/// Chi tiết kênh/phân hệ cấu hình thông báo — port 1:1 <c>NotificationSettingItem</c>
/// (<c>Views/Notification/Setting.cshtml</c>).
/// </summary>
public class NotificationSettingItemEntity : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public int NotificationSettingId { get; set; }                // Khóa cha NotificationSetting
    public string? NetworkId { get; set; }                        // NetworkId: Mã mạng
    public string SolutionCode { get; set; } = "";                // SolutionCode: Mã giải pháp (System / Inventory / DMS...)
    public string SolutionName { get; set; } = "";                // SolutionName: Tên hiển thị giải pháp
    public string TypeCode { get; set; } = "";                    // TypeCode: Mã loại thông báo
    public string? Description { get; set; }                      // Description: Mô tả chi tiết
    public bool Enable { get; set; } = true;                      // Enable: Bật/tắt nhận thông báo
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối

    [System.Text.Json.Serialization.JsonIgnore]
    public NotificationSettingEntity NotificationSetting { get; set; } = null!;
}

/// <summary>
/// Báo cáo tình hình sử dụng hóa đơn — port 1:1 <c>RptSv_Rpt_InvoiceSummary_01</c>
/// (<c>idn.Skycic.Inventory.Common/Models/RptSv_Rpt_InvoiceSummary_01.cs</c>,
/// <c>idn.Skycic.Inventory.WebAdmin/Views/Report/RptSv_Rpt_InvoiceSummary_01.cshtml</c>).
/// </summary>
public class RptSvRptInvoiceSummary01 : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string Month { get; set; } = "";                       // Month: Kỳ tháng/ngày báo cáo (yyyy-MM-dd hoặc yyyy-MM)
    public string MST { get; set; } = "";                         // MST: Mã số thuế đơn vị
    public string FormNo { get; set; } = "";                      // FormNo: Mẫu số hóa đơn
    public string Sign { get; set; } = "";                        // Sign: Ký hiệu hóa đơn
    public string InvoiceType { get; set; } = "";                 // InvoiceType: Loại hóa đơn (01GTKT, 02GTTT...)
    public string? NNTFullName { get; set; }                      // NNTFullName: Tên người nộp thuế
    public string? NNTAddress { get; set; }                       // NNTAddress: Địa chỉ người nộp thuế
    public int StartInvoiceNo { get; set; }                       // StartInvoiceNo: Số hóa đơn bắt đầu phát hành
    public int EndInvoiceNo { get; set; }                         // EndInvoiceNo: Số hóa đơn kết thúc phát hành
    public int TotalIssued { get; set; }                          // TotalIssued: Tổng số lượng phát hành
    public int InvoiceNoFrom { get; set; }                        // InvoiceNoFrom: Từ số
    public int InvoiceNoTo { get; set; }                          // InvoiceNoTo: Đến số
    public int InvoiceTotal { get; set; }                         // InvoiceTotal: Tổng số sử dụng + xóa bỏ (Cộng)
    public int TotalUsed { get; set; }                            // TotalUsed: Số lượng đã sử dụng
    public int TotalDel { get; set; }                             // TotalDel: Số lượng đã xóa bỏ
    public string? ListInvoiceNoDel { get; set; }                 // ListInvoiceNoDel: Danh sách số hóa đơn đã xóa bỏ
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}
