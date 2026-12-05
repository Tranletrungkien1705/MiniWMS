using Microsoft.EntityFrameworkCore;

namespace MiniWMS.Models;

// ═══════════════════════════════════════════════════════════════════════════
// TURBO-B WAVE 6 — ENTITIES PORT 1:1 TỪ 2020.3.SKYCIC.INVENTORY (DEV/V10)
// Tách file TurboBWave6* hạn chế xung đột merge về master.
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Hằng số mã lỗi chuẩn lấy trực tiếp từ <c>Error.idN.Inventory.cs</c> và
/// <c>Error.Inventory.Biz.ALL.V10.cs</c> (2020.3.Skycic.Inventory — 0 mã lỗi bịa).
/// </summary>
public static class Wave6ErrorCodes
{
    // Home/License (Invoice_TempInvoice / Invoice_license)
    public const string Invoice_TempInvoice_CheckDB_TempInvoiceNotFound = "ErridnInventory.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound";
    public const string Invoice_TempInvoice_CheckDB_TempInvoiceExist = "ErridnInventory.Invoice_TempInvoice_CheckDB_TempInvoiceExist";
    public const string Invoice_TempInvoice_SaveX_InvalidTInvoiceCode = "ErridnInventory.Invoice_TempInvoice_SaveX_InvalidTInvoiceCode";
    public const string Invoice_TempInvoice_SaveX_InvalidFormNo = "ErridnInventory.Invoice_TempInvoice_SaveX_InvalidFormNo";
    public const string Invoice_TempInvoice_SaveX_InvalidSign = "ErridnInventory.Invoice_TempInvoice_SaveX_InvalidSign";
    public const string Invoice_license_TotalQtyUsed_InvalidValue = "ErridnInventory.Invoice_license_TotalQtyUsed_InvalidValue";

    // InvF_InventoryCusReturn
    public const string InvF_InventoryCusReturn_CheckDB_InvInNoNotFound = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_InvInNoNotFound";
    public const string InvF_InventoryCusReturn_CheckDB_StatusNotMatched = "ErridnInventory.InvF_InventoryCusReturn_CheckDB_StatusNotMatched";
    public const string InvF_InventoryCusReturn_SaveX_InvalidCustomerCode = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvalidCustomerCode";
    public const string InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InvF_InventoryCusReturnDtlTbl_InvCodeActualNotFound";
    public const string InvF_InventoryCusReturn_SaveX_InventoryInInstLotNotFound = "ErridnInventory.InvF_InventoryCusReturn_SaveX_InventoryInInstLotNotFound";
    public const string myCheck_InvF_InventoryCusReturn_TotalQtyLot_QtyLOTNoEqualQtyDtl = "ErridnInventory.myCheck_InvF_InventoryCusReturn_TotalQtyLot_QtyLOTNoEqualQtyDtl";

    // InvF_InventoryOut (ExportCross)
    public const string InvF_InventoryOut_CheckDB_InvOutNoNotFound = "ErridnInventory.InvF_InventoryOut_CheckDB_InvOutNoNotFound";
    public const string InvF_InventoryOut_SaveX_InvalidStatus = "ErridnInventory.InvF_InventoryOut_SaveX_InvalidStatus";
    public const string InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound = "ErridnInventory.InvF_InventoryOut_SaveX_InvFInventoryOutDtlTblNotFound";

    // Mst_Product / Mst_Customer
    public const string Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound = "ErridnInventory.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound";
    public const string Mst_Customer_CheckDB_CustomerNotFound = "ErridnInventory.Mst_Customer_CheckDB_CustomerNotFound";

    // Mst_Area (parent + self-cycle)
    public const string Mst_Area_CheckDB_AreaNotFound = "ErridnInventory.Mst_Area_CheckDB_AreaNotFound";
    public const string Mst_Area_CheckDB_AreaExist = "ErridnInventory.Mst_Area_CheckDB_AreaExist";
    public const string Mst_Area_Create_InvalidAreaName = "ErridnInventory.Mst_Area_Create_InvalidAreaName";
    public const string Mst_Area_UpdateX_InvalidAreaName = "ErridnInventory.Mst_Area_UpdateX_InvalidAreaName";
    public const string Mst_AreaMarket_Create_InvalidAreaCodeParent = "ErridnInventory.Mst_AreaMarket_Create_InvalidAreaCodeParent";
    public const string Mst_AreaMarket_Update_InvalidAreaCodeParent = "ErridnInventory.Mst_AreaMarket_Update_InvalidAreaCodeParent";
    public const string Mst_Area_Check_CustomerUsedArea = "ErrProductCenter.Mst_Area_Check_CustomerUsedArea";

    // Mst_CustomerGroup (parent + self-cycle)
    public const string Mst_CustomerGroup_CheckDB_OrganNotFound = "ErridnInventory.Mst_CustomerGroup_CheckDB_OrganNotFound";
    public const string Mst_CustomerGroup_CheckDB_OrganExist = "ErridnInventory.Mst_CustomerGroup_CheckDB_OrganExist";
    public const string Mst_CustomerGroup_Create_InvalidOrganName = "ErridnInventory.Mst_CustomerGroup_Create_InvalidOrganName";
    public const string Mst_CustomerGroup_UpdateX_InvalidOrganName = "ErridnInventory.Mst_CustomerGroup_UpdateX_InvalidOrganName";
    public const string Mst_CustomerGroup_Save = "ErridnDMS.Mst_CustomerGroup_Save";

    // Mst_CustomerSource (parent + self-cycle)
    public const string Mst_CustomerSource_CheckDB_OrganNotFound = "ErridnInventory.Mst_CustomerSource_CheckDB_OrganNotFound";
    public const string Mst_CustomerSource_CheckDB_OrganExist = "ErridnInventory.Mst_CustomerSource_CheckDB_OrganExist";
    public const string Mst_CustomerSource_Create_InvalidOrganName = "ErridnInventory.Mst_CustomerSource_Create_InvalidOrganName";
    public const string Mst_CustomerSource_UpdateX_InvalidOrganName = "ErridnInventory.Mst_CustomerSource_UpdateX_InvalidOrganName";
    public const string Mst_CustomerSource_Save = "ErridnDMS.Mst_CustomerSource_Save";

    // Mst_Province & Mst_District
    public const string Mst_Province_CheckDB_ProvinceNotFound = "ErridnInventory.Mst_Province_CheckDB_ProvinceNotFound";
    public const string Mst_District_CheckDB_DistrictNotFound = "ErridnInventory.Mst_District_CheckDB_DistrictNotFound";
    public const string Mst_District_CheckDB_DistrictExist = "ErridnInventory.Mst_District_CheckDB_DistrictExist";
    public const string Mst_District_Create_InvalidDistrictCode = "ErridnInventory.Mst_District_Create_InvalidDistrictCode";
    public const string Mst_District_Create_InvalidDistrictName = "ErridnInventory.Mst_District_Create_InvalidDistrictName";
    public const string Mst_District_Update_InvalidDistrictName = "ErridnInventory.Mst_District_Update_InvalidDistrictName";

    // Mst_GovIDType
    public const string Mst_GovIDType_CheckDB_GovIDTypeNotFound = "ErridnInventory.Mst_GovIDType_CheckDB_GovIDTypeNotFound";
    public const string Mst_GovIDType_CheckDB_GovIDTypeExist = "ErridnInventory.Mst_GovIDType_CheckDB_GovIDTypeExist";
}

/// <summary>
/// Danh mục Khu vực / Vùng thị trường — port 1:1 <c>Mst_Area</c>
/// (<c>idn.Skycic.Inventory.Common/Models/CustomerCentrer/Mst_Area.cs</c>, <c>Views/LoadData/LoadMst_Area.cshtml</c>).
/// </summary>
public class MstArea : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string AreaCode { get; set; } = "";                    // AreaCode: Mã khu vực (khóa)
    public string? NetworkID { get; set; }                        // NetworkID: Mã mạng
    public string? AreaCodeParent { get; set; }                   // AreaCodeParent: Mã khu vực cha (ALL = gốc)
    public string? AreaBUCode { get; set; }                       // AreaBUCode: Mã phân cấp BU
    public string? AreaBUPattern { get; set; }                    // AreaBUPattern: Pattern phân cấp BU
    public int AreaLevel { get; set; }                            // AreaLevel: Cấp khu vực (0 = gốc)
    public string AreaName { get; set; } = "";                    // AreaName: Tên khu vực
    public string? AreaDesc { get; set; }                         // AreaDesc: Mô tả khu vực
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Ánh xạ Khách hàng thuộc Khu vực — port 1:1 <c>Mst_CustomerInArea</c>
/// (<c>idn.Skycic.Inventory.Common/Models/CustomerCentrer/Mst_CustomerInArea.cs</c>).
/// </summary>
public class MstCustomerInArea : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string CustomerCodeSys { get; set; } = "";             // CustomerCodeSys: Mã hệ thống khách hàng
    public string AreaCode { get; set; } = "";                    // AreaCode: Mã khu vực
    public string? NetworkID { get; set; }                        // NetworkID: Mã mạng
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Tỉnh/Thành phố — port 1:1 <c>Mst_Province</c>
/// (phục vụ ràng buộc danh mục Quận/Huyện <c>LoadMst_District.cshtml</c>).
/// </summary>
public class MstProvince : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string ProvinceCode { get; set; } = "";                // ProvinceCode: Mã Tỉnh/Thành phố
    public string ProvinceName { get; set; } = "";                // ProvinceName: Tên Tỉnh/Thành phố
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Quận/Huyện — port 1:1 <c>Mst_District</c>
/// (<c>idn.Skycic.Inventory.Common/Models/Mst_District.cs</c>,
/// <c>Views/LoadData/LoadMst_District.cshtml</c> &amp; <c>Views/AdminBase/LoadMst_DistrictInSolution.cshtml</c>).
/// </summary>
public class MstDistrict : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string DistrictCode { get; set; } = "";                // DistrictCode: Mã Quận/Huyện (khóa)
    public string ProvinceCode { get; set; } = "";                // ProvinceCode: Mã Tỉnh/Thành phố cha
    public string DistrictName { get; set; } = "";                // DistrictName: Tên Quận/Huyện
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Mẫu hóa đơn / bản ghi sử dụng License phát hành — port 1:1 <c>Invoice_TempInvoice</c>
/// (<c>idn.Skycic.Inventory.Common/Models/Invoice_TempInvoice.cs</c>, <c>Views/Home/License.cshtml</c>).
/// </summary>
public class InvoiceTempInvoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                               // OrgID: Mã tổ chức
    public string TInvoiceCode { get; set; } = "";                // TInvoiceCode: Mã mẫu hóa đơn / gói sử dụng
    public string? NetworkID { get; set; }                        // NetworkID: Mã mạng
    public string MST { get; set; } = "";                         // MST: Mã số thuế tổ chức
    public string? PaymentMethodCode { get; set; }                // PaymentMethodCode: Kiểu thanh toán
    public string? InvoiceType { get; set; }                      // InvoiceType: Loại hóa đơn (01GTKT, 02GTTT...)
    public string? TInvoiceName { get; set; }                     // TInvoiceName: Tên mẫu hóa đơn / tên package
    public string? FormNo { get; set; }                           // FormNo: Ký hiệu mẫu số
    public string? Sign { get; set; }                             // Sign: Ký hiệu hóa đơn
    public DateTime? EffDateStart { get; set; }                   // EffDateStart: Ngày bắt đầu hiệu lực
    public DateTime? EffDateEnd { get; set; }                     // EffDateEnd: Ngày hết hiệu lực
    public string? InvoiceCode { get; set; }                      // InvoiceCode: Mã hóa đơn liên kết
    public string? NNTName { get; set; }                          // NNTName: Tên tổ chức mua
    public string? NNTAddress { get; set; }                       // NNTAddress: Địa chỉ đơn vị
    public string? NNTPhone { get; set; }                         // NNTPhone: Điện thoại
    public string? NNTFax { get; set; }                           // NNTFax: Số Fax
    public string? NNTEmail { get; set; }                         // NNTEmail: Email
    public string? NNTWebsite { get; set; }                       // NNTWebsite: Website
    public string? NNTAccNo { get; set; }                         // NNTAccNo: Số tài khoản NH
    public string? NNTBankName { get; set; }                      // NNTBankName: Tên ngân hàng
    public string? LogoFilePath { get; set; }                     // LogoFilePath: Đường dẫn logo
    public string? TInvoiceBody { get; set; }                     // TInvoiceBody: Nội dung mẫu
    public string? WatermarkFilePath { get; set; }                // WatermarkFilePath: Đường dẫn hình nền
    public string? InvoiceTGroupCode { get; set; }                // InvoiceTGroupCode: Nhóm mẫu hóa đơn
    public int StartInvoiceNo { get; set; }                       // StartInvoiceNo: Số bắt đầu
    public int EndInvoiceNo { get; set; }                         // EndInvoiceNo: Số kết thúc
    public int QtyUsed { get; set; }                              // QtyUsed: Số lượng đã dùng
    public DateTime CreateDTimeUTC { get; set; } = DateTime.UtcNow; // CreateDTimeUTC: Thời gian tạo
    public string? CreateBy { get; set; }                         // CreateBy: Người tạo
    public DateTime? LUDTimeUTC { get; set; }                     // LUDTimeUTC: Thời gian cập nhật
    public string? LUBy { get; set; }                             // LUBy: Người cập nhật
    public string? Remark { get; set; }                           // Remark: Ghi chú
    public string? TInvoiceStatus { get; set; } = "ISSUED";       // TInvoiceStatus: Trạng thái mẫu (PENDING/ISSUED/INACTIVE)
    public bool FlagActive { get; set; } = true;                  // FlagActive: Trạng thái hoạt động
    public DateTime? UpdQtyInvoiceNoDTimeUTC { get; set; }        // UpdQtyInvoiceNoDTimeUTC: Ngày cập nhật số hóa đơn
    public string? UpdQtyInvoiceBy { get; set; }                  // UpdQtyInvoiceBy: Người cập nhật số hóa đơn
    public DateTime? IssuedDTimeUTC { get; set; }                 // IssuedDTimeUTC: Ngày phát hành
    public string? Issuedby { get; set; }                         // Issuedby: Người phát hành
    public DateTime? InActiveDTimeUTC { get; set; }               // InActiveDTimeUTC: Ngày ngừng sử dụng
    public string? InActiveBy { get; set; }                       // InActiveBy: Người ngừng sử dụng
    public DateTime? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC: Thời gian log cuối
    public string? LogLUBy { get; set; }                          // LogLUBy: Người log cuối
    public string? TInvoiceFilePathXML { get; set; }              // TInvoiceFilePathXML: Đường dẫn file XML mẫu
}

/// <summary>
/// Cấu hình Fluent API cho các bảng Turbo-B Wave 6 (tách riêng tránh xung đột merge).
/// </summary>
public static class TurboBWave6ModelBuilder
{
    public static void Configure(ModelBuilder b, Guid orgId)
    {
        b.Entity<MstArea>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.AreaCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstCustomerInArea>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerCodeSys, x.AreaCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstProvince>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<MstDistrict>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DistrictCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
        b.Entity<InvoiceTempInvoice>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TInvoiceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == orgId);
        });
    }
}
