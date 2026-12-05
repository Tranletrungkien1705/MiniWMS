namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 8 FINAL-B — ENTITIES PORT 1:1 TỪ 2020.3.SKYCIC.INVENTORY (DEV/V10)
// Tách file TurboBWave8* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Hằng số mã lỗi chuẩn lấy trực tiếp từ <c>Error.idN.Inventory.cs</c> và
/// <c>Error.Inventory.Biz.ALL.V10.cs</c> (2020.3.Skycic.Inventory — 0 mã lỗi bịa).
/// </summary>
public static class Wave8ErrorCodes
{
    // Inv_CostPriceHist (Templates)
    public const string Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid = "ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblInvalid";
    public const string Inv_CostPriceHist_AddMultiX_CostPriceHistTblNotFound = "ErridnInventory.Inv_CostPriceHist_AddMultiX_CostPriceHistTblNotFound";
    public const string Inv_CostPriceHist_AddMultiX_ProductCodeUserInvalid = "ErridnInventory.Inv_CostPriceHist_AddMultiX_ProductCodeUserInvalid";
    public const string Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound = "ErridnInventory.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound";
    public const string Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid = "ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid";
    public const string Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound = "ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound";

    // InvF_InventoryOut & InvF_InventoryOutAttachFile (ExportCross / TemplateExportCross / Template_ScriptsExportCross)
    public const string InvF_InventoryOut_CheckDB_InvOutNoNotFound = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound";
    public const string InvF_InventoryOut_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryOut_CheckDB_StatusNotMatched";
    public const string InvF_InventoryOut_SaveX_InvalidStatus = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus";
    public const string InvF_InventoryOut_SaveX_InvalidValues = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidValues";
    public const string InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound";
    public const string InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid = "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblInvalid";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeNotFound";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_ProductCodeFlagActiveNotMatch";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualNotFound";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualFlagActiveNotMath = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutDtlTbl_InvCodeActualFlagActiveNotMath";
    public const string InvF_InventoryOut_SaveX_InvF_InventoryOutAttachFileTblNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InvF_InventoryOutAttachFileTblNotFound";
    public const string InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot = "ErridnInventory.InvF_InventoryOut_SaveAndAppr_Cheo_InvalidQtyCheoOverQtyRoot";

    // InvF_InventoryIn (Scripts & showInvCodeInActual_Old)
    public const string InvF_InventoryIn_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryIn_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryIn_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryIn_CheckDB_StatusNotMatched";
    public const string InvF_InventoryIn_SaveX_InvalidStatus = "ErridnInventory.InvF_InventoryIn_SaveX_InvalidStatus";
    public const string InvF_InventoryIn_SaveX_InvalidValues = "ErridnInventory.InvF_InventoryIn_SaveX_InvalidValues";
    public const string InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound = "ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblNotFound";
    public const string InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid = "ErridnInventory.InvF_InventoryIn_SaveX_InvFInventoryInDtlTblInvalid";

    // InvF_InventoryReturnSup (Template_Scripts & showOptionProductInInvIn)
    public const string InvF_InventoryReturnSup_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryReturnSup_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryReturnSup_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryReturnSup_CheckDB_StatusNotMatched";
    public const string InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues = "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvalidValues";
    public const string InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeNotFound";
    public const string InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeFlagActiveNotMatch = "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_ProductCodeFlagActiveNotMatch";
    public const string InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualNotFound = "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualNotFound";
    public const string InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualFlagActiveNotMath = "ErridnInventory.InvF_InventoryReturnSup_SaveX_InvF_InventoryReturnSupDtlTbl_InvCodeActualFlagActiveNotMath";

    // InvF_InventoryCusReturn (showOptionProductInOrder)
    public const string InvF_InventoryCusReturn_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryCusReturn_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_StatusNotMatched";
    public const string InvF_InventoryCusReturn_SaveX_InvalidValues = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidValues";
    public const string InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeNotFound";
    public const string InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_ProductCodeFlagActiveNotMatch";

    // InvF_InvAudit (Template)
    public const string InvF_InvAudit_CheckDB_IF_InvAudNoNotFound = "ErridnInventory.InvF_InvAudit_CheckDB_IF_InvAudNoNotFound";
    public const string InvF_InvAudit_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InvAudit_CheckDB_StatusNotMatched";
    public const string InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound = "ErridnInventory.InvF_InvAudit_SaveX_InvF_InvAuditDtlTbl_ProductCodeNotFound";

    // Master checks
    public const string Mst_Inventory_CheckDB_InventoryNotFound = "ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound";
    public const string Mst_Inventory_CheckDB_InventoryStatusNotMatched = "ErridnInventory.Mst_Inventory_CheckDB_InventoryStatusNotMatched";
    public const string Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound = "ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound";
    public const string Mst_Product_CheckListDB_MstProductTbl_ProductCodeFlagActiveNotMatch = "ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_ProductCodeFlagActiveNotMatch";
}

/// <summary>
/// File đính kèm phiếu xuất kho / xuất chéo — port 1:1 <c>InvF_InventoryOutAttachFile</c>
/// (<c>idn.Skycic.Inventory.Common/Models/InvF_InventoryOutAttachFile.cs</c>,
/// <c>Views/InvF_InventoryOut/TemplateExportCross.cshtml</c>).
/// </summary>
public class InvFInventoryOutAttachFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public int Idx { get; set; }                                  // Idx: Thứ tự file đính kèm
    public string IF_InvOutNo { get; set; } = "";                 // IF_InvOutNo: Số phiếu xuất kho
    public string? NetworkID { get; set; }                        // NetworkID: Mã mạng
    public string AttachFilePath { get; set; } = "";              // AttachFilePath: Đường dẫn / URL file đính kèm
    public string? AttachFileSpec { get; set; }                   // AttachFileSpec: Định dạng / thông số file
    public bool FlagIsFilePath { get; set; } = true;              // FlagIsFilePath: Cờ đường dẫn lưu trữ file
    public string AttachFileName { get; set; } = "";              // AttachFileName: Tên file đính kèm
    public string? AttachFileDesc { get; set; }                   // AttachFileDesc: Mô tả file đính kèm
    public long FileSize { get; set; }                            // FileSize: Dung lượng file (byte)
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Cấu hình mẫu dòng kiểm kê kho — port 1:1 <c>InvF_InvAudit</c> template
/// (<c>Views/InvFInvAudit/Template.cshtml</c>).
/// </summary>
public class InvFAuditTemplateConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string TemplateCode { get; set; } = "";                // TemplateCode: Mã mẫu kiểm kê
    public string TemplateName { get; set; } = "";                // TemplateName: Tên mẫu kiểm kê
    public string InvCodeAudit { get; set; } = "";                // InvCodeAudit: Mã kho kiểm kê mặc định
    public string DefaultInventoryAction { get; set; } = "NORMAL"; // InventoryAction: Hành động kiểm kê mặc định (NORMAL/IN/OUT/MOVE)
    public bool DefaultFlagExist { get; set; } = true;            // FlagExist: Mặc định tồn tại hệ thống
    public bool DefaultFlagAudit { get; set; }                    // FlagAudit: Mặc định đánh dấu đã kiểm kê
    public bool IncludeLot { get; set; } = true;                  // IncludeLot: Bao gồm dữ liệu Lô
    public bool IncludeSerial { get; set; } = true;               // IncludeSerial: Bao gồm dữ liệu Serial
    public string? Remark { get; set; }                           // Remark: Ghi chú mẫu kiểm kê
    public bool FlagActive { get; set; } = true;                  // FlagActive: Cờ hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}
