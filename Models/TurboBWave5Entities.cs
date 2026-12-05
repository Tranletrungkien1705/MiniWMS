using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 5 — ENTITIES PORT 1:1 TỪ 2020.3.SKYCIC.INVENTORY (DEV/V10)
// Tách file TurboBWave5* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Hằng số mã lỗi chuẩn lấy trực tiếp từ <c>Error.idN.Inventory.cs</c>,
/// <c>Error.Inventory.Biz.ALL.V10.cs</c> và <c>Error.idN.InBrand.cs</c>
/// (2020.3.Skycic.Inventory — tuyệt đối không bịa mã lỗi).
/// </summary>
public static class Wave5ErrorCodes
{
    // Sys_User (ActiveAccount / Forget)
    public const string Sys_User_Activate = "ErridnInventory.Sys_User_Activate";
    public const string Sys_User_ResetPassword = "ErridnInventory.Sys_User_ResetPassword";
    public const string Sys_User_CheckDB_UserCodeNotFound = "ErridnInventory.Sys_User_CheckDB_UserCodeNotFound";
    public const string Sys_User_ChangePassword_InvalidPasswordNew = "ErridnInventory.Sys_User_ChangePassword_InvalidPasswordNew";

    // Mst_Customer (AdditionalInformation / GetCustomerSearch)
    public const string Mst_Customer_CheckDB_CustomerNotFound = "ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound";
    public const string Mst_Customer_Update = "ErridnInventory.Mst_Customer_Update";
    public const string Mst_Customer_Update_InvalidCtmName = "ErridnInventory.Mst_Customer_Update_InvalidCtmName";
    public const string Mst_Customer_Get = "ErridnInventory.Mst_Customer_Get";

    // Mst_Product & Prd_BOM (GetBOM / GetProductSearch / GetLstUnitCodeByProduct)
    public const string Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound = "ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound";
    public const string Mst_Product_CheckListDB_MstProductTbl_InvalidProductType = "ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_InvalidProductType";
    public const string Mst_Customer_Create_Input_Prd_BOMTblNotFound = "ErridnInventory.Mst_Customer_Create_Input_Prd_BOMTblNotFound";

    // Mst_Inventory & Mst_InvOutType (GetInvOutSearch / GetInvOutTypeSearch)
    public const string Mst_Inventory_CheckDB_InventoryNotFound = "ErridnInventory.Mst_Inventory_CheckDB_InventoryNotFound";
    public const string Mst_InvOutType_CheckDB_InvOutTypeNotFound = "ErridnInventory.Mst_InvOutType_CheckDB_InvOutTypeNotFound";

    // InvF_InventoryInFG & Mst_Part (ImportExcel)
    public const string Mst_Part_CheckDB_PartNotFound = "ErroriNOSInBrand.Mst_Part_CheckDB_PartNotFound";
    public const string Mst_Part_CheckDBQty_InvalidQty = "ErroriNOSInBrand.Mst_Part_CheckDBQty_InvalidQty";
    public const string InvF_InventoryInFG_CheckDB_InvInFGNoNotFound = "ErroriNOSInBrand.InvF_InventoryInFG_CheckDB_InvInFGNoNotFound";
    public const string InvF_InventoryInFG_Save = "ErroriNOSInBrand.InvF_InventoryInFG_Save";
    public const string InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound = "ErroriNOSInBrand.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound";
    public const string InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid = "ErroriNOSInBrand.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid";

    // Inv_CostPriceHist (Inv_CostPriceHist_Calc & Save)
    public const string Inv_CostPriceHist_Calc = "ErridnInventory.Inv_CostPriceHist_Calc";
    public const string Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound = "ErridnInventory.Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound";
    public const string Inv_CostPriceHist_UpdMulti = "ErridnInventory.Inv_CostPriceHist_UpdMulti";
    public const string Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound = "ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound";
    public const string Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid = "ErridnInventory.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid";
    public const string Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound = "ErridnInventory.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound";
}

/// <summary>
/// Danh mục Loại giấy tờ tùy thân — port 1:1 <c>Mst_GovIDType</c>
/// (<c>Views/Mst_Customer/AdditionalInformation.cshtml</c>).
/// </summary>
public class MstGovIDType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string GovIDType { get; set; } = "";                   // GovIDType: Mã loại giấy tờ (CCCD/CMND/HC/GPKD)
    public string GovIDTypeName { get; set; } = "";               // GovIDTypeName: Tên loại giấy tờ
    public string? Remark { get; set; }                           // Remark: Ghi chú
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Cấu hình trường động thông tin bổ sung khách hàng — port 1:1 <c>Customer_DynamicField</c>
/// (<c>Views/Mst_Customer/AdditionalInformation.cshtml</c>).
/// </summary>
public class CustomerDynamicField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string Code { get; set; } = "";                        // ParamTypes.Code: Mã trường động
    public string Title { get; set; } = "";                       // ParamTypes.Title: Nhãn hiển thị
    public int DataType { get; set; } = 1;                        // CustomerDynamicFieldDataTypes (1=String..6=Date)
    public int ControlType { get; set; } = 1;                     // ControlType (1=TextBox)
    public string? Detail { get; set; }                           // Detail: JSON cấu hình đầy đủ ParamTypes
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Định mức vật tư / thành phần cấu thành sản phẩm — port 1:1 <c>Prd_BOM</c>
/// (<c>Views/Mst_Product/GetBOM.cshtml</c>).
/// </summary>
public class PrdBom : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string? NetworkId { get; set; }                        // NetworkID: Mã mạng
    public string? OrgIDParent { get; set; }                      // OrgIDParent: Mã tổ chức cha
    public string ProductCodeParent { get; set; } = "";           // ProductCodeParent: Mã hàng hóa cha (thành phẩm/combo)
    public string ProductCode { get; set; } = "";                 // ProductCode: Mã hàng hóa thành phần
    public decimal Qty { get; set; } = 1m;                        // Qty: Số lượng định mức
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Sản phẩm / Bán thành phẩm / Phụ tùng sản xuất — port 1:1 <c>Mst_Part</c>
/// (phục vụ kiểm tra ImportExcel phiếu nhập kho thành phẩm <c>InvF_InventoryInFG/ImportExcel.cshtml</c>).
/// </summary>
public class MstPart : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string PartCode { get; set; } = "";                    // PartCode: Mã sản phẩm
    public string? PartBarCode { get; set; }                      // PartBarCode: Mã vạch
    public string PartName { get; set; } = "";                    // PartName: Tên sản phẩm
    public string? PartNameFS { get; set; }                       // PartNameFS: Tên tiếng Anh
    public string? PartDesc { get; set; }                         // PartDesc: Mô tả
    public string? PartType { get; set; }                         // PartType: Mã loại sản phẩm
    public string? PMType { get; set; }                           // PMType: Mã nhóm vật liệu
    public string? PartUnitCodeStd { get; set; }                  // PartUnitCodeStd: ĐVT chuẩn
    public string? PartUnitCodeDefault { get; set; }              // PartUnitCodeDefault: ĐVT mặc định
    public string? RemarkForEffUsed { get; set; }                 // RemarkForEffUsed: Thời hạn sử dụng (text)
    public decimal QtyMaxSt { get; set; }                         // QtyMaxSt: Tồn tối đa
    public decimal QtyMinSt { get; set; }                         // QtyMinSt: Tồn tối thiểu
    public decimal QtyEffSt { get; set; }                         // QtyEffSt: Tồn tối ưu
    public decimal UPIn { get; set; }                             // UPIn: Đơn giá nhập
    public decimal UPOut { get; set; }                            // UPOut: Đơn giá xuất
    public string? FilePath { get; set; }                         // FilePath: File đính kèm
    public string? ImagePath { get; set; }                        // ImagePath: Ảnh sản phẩm
    public int QtyEffMonth { get; set; }                          // QtyEffMonth: Số tháng hạn sử dụng
    public string? PartOrigin { get; set; }                       // PartOrigin: Nguồn gốc
    public string? PartComponents { get; set; }                   // PartComponents: Thành phần
    public string? InstructionForUse { get; set; }                // InstructionForUse: Cách dùng
    public string? PartStorage { get; set; }                      // PartStorage: Bảo quản
    public string? UrlMnfSequence { get; set; }                   // UrlMnfSequence: Link quy trình sản xuất
    public string? MnfStandard { get; set; }                      // MnfStandard: Tiêu chuẩn sản xuất
    public string? PartStyle { get; set; }                        // PartStyle: Quy cách
    public string? PartIntroduction { get; set; }                 // PartIntroduction: Giới thiệu sản phẩm
    public bool FlagBOM { get; set; }                             // FlagBOM: Cờ BOM
    public bool FlagVirtual { get; set; }                         // FlagVirtual: Cờ sản phẩm ảo
    public bool FlagInputLot { get; set; }                        // FlagInputLot: Cờ quản lý Lô
    public bool FlagInputSerial { get; set; }                     // FlagInputSerial: Cờ quản lý Serial
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Lịch sử tính giá vốn hàng hóa theo kỳ &amp; kho — port 1:1 <c>Inv_CostPriceHist</c>
/// (<c>Views/Inv_CostPriceHist/Inv_CostPriceHist_Calc.cshtml</c>).
/// </summary>
public class InvCostPriceHist : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string ProductCode { get; set; } = "";                 // ProductCode: Mã hàng hóa hệ thống
    public string? ProductCodeUser { get; set; }                  // mp_ProductCodeUser / ProductCodeUser: Mã hàng người dùng
    public string? ProductName { get; set; }                      // mp_ProductName: Tên hàng hóa
    public string? UnitCode { get; set; }                         // mp_UnitCode: Mã đơn vị tính
    public string? UnitName { get; set; }                         // mu_UnitName: Tên đơn vị tính
    public DateTime EffectDTimeUTC { get; set; } = DateTime.UtcNow; // EffectDTimeUTC: Thời điểm hiệu lực
    public string InvCode { get; set; } = "I";                    // InvCode: Mã kho ('I' nếu tính chung toàn hệ thống)
    public string? NetworkID { get; set; }                        // NetworkID: Mã mạng
    public decimal UPInv { get; set; }                            // UPInv: Đơn giá vốn
    public string? FormNo { get; set; }                           // FormNo: Số phiếu nhập / mã kỳ tính
    public string? CalcPeriodName { get; set; }                   // CalcPeriodName: Tên kỳ tính giá vốn
    public bool FlagAllProduct { get; set; }                      // FlagAllProduct: Cờ áp dụng tất cả vật tư
    public bool FlagIsCurrent { get; set; } = true;               // FlagIsCurrent: Giá vốn hiệu hành hiện tại
    public string? Remark { get; set; }                           // Remark: Ghi chú
    public DateTime CreateDTimeUTC { get; set; } = DateTime.UtcNow; // CreateDTimeUTC: Thời điểm tạo
    public string? CreateBy { get; set; }                         // CreateBy: Người tạo
    public DateTime? LUDTimeUTC { get; set; }                     // LUDTimeUTC: Thời điểm sửa
    public string? LUBy { get; set; }                             // LUBy: Người sửa
    public DateTime? UpdDTimeUTC { get; set; }                    // UpdDTimeUTC: Thời điểm cập nhật
    public string? UpdBy { get; set; }                            // UpdBy: Người cập nhật
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian log cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người log cuối
}

public static class TurboBWave5ModelBuilder
{
    public static void Configure(ModelBuilder b, Guid orgId)
    {
        b.Entity<MstGovIDType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GovIDType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<CustomerDynamicField>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Code }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<PrdBom>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductCodeParent, x.ProductCode }).IsUnique();
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstPart>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PartCode }).IsUnique();
            e.Property(x => x.QtyMaxSt).HasPrecision(18, 2);
            e.Property(x => x.QtyMinSt).HasPrecision(18, 2);
            e.Property(x => x.QtyEffSt).HasPrecision(18, 2);
            e.Property(x => x.UPIn).HasPrecision(18, 2);
            e.Property(x => x.UPOut).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<InvCostPriceHist>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductCode, x.InvCode, x.EffectDTimeUTC });
            e.Property(x => x.UPInv).HasPrecision(18, 2);
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
    }
}
