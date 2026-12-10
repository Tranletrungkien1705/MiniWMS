using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MiniWMS.Models;

public class Org
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
public interface IOrgOwned { Guid OrgId { get; set; } }

public enum DocType { In = 0, Out = 1, Transfer = 2 }      // Nhập / Xuất / Chuyển kho
public enum DocStatus { Draft = 0, Posted = 1, Cancelled = 2 }
/// <summary>Trạng thái phiếu kho theo Skycic (Const.Main.BE.cs: IF_InvInStatus / IF_InvOutStatus / IF_ReturnSupStatus).</summary>
public enum InvFormStatus { Pending = 0, Approve = 1, Cancel = 2, Finish = 3, Error = 4 }

public class Warehouse : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public string? Keeper { get; set; }        // thủ kho
}

/// <summary>
/// Mặt hàng/vật tư — mở rộng port 1:1 <c>Mst_Product</c> (idn.Skycic.Inventory.Common/Models/ProductCentrer/Mst_Product.cs,
/// ProductInformation_Update.cshtml &amp; BindDataMst_Product.cshtml).
/// Giữ nguyên toàn bộ cột cũ để tương thích ngược WmsService / SPA / Wave 1.
/// </summary>
public class Product : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // ProductCode: Mã hàng hóa hệ thống
    public string Name { get; set; } = "";                       // ProductName: Tên hàng hóa (TV)
    public string Uom { get; set; } = "cái";                     // UnitCode / mu_UnitName: Đơn vị tính
    public string? Category { get; set; }                        // ProductGrpCode / mpg_ProductGrpName: Nhóm hàng
    public string? Barcode { get; set; }                         // ProductBarCode: Mã vạch
    public decimal CostPrice { get; set; }                       // UPBuy: Giá mua / Giá vốn
    public decimal SalePrice { get; set; }                       // UPSell: Giá bán
    public int MinStock { get; set; }                            // QtyMinSt: Tồn kho nhỏ nhất
    public int MaxStock { get; set; }                            // QtyMaxSt: Tồn kho lớn nhất

    // ── Cột nghiệp vụ port 1:1 từ Mst_Product (ProductInformation_Update & BindDataMst_Product) ──
    public string? ProductCodeUser { get; set; }                 // ProductCodeUser: Mã hàng người dùng
    public string? ProductLevelSys { get; set; }                 // ProductLevelSys: Cấp sản phẩm (ROOTPRD/BASEPRD/L2PRD)
    public string ProductType { get; set; } = "PRODUCT";         // ProductType: Loại hàng (PRODUCT / SERVICE / COMBO)
    public string? ProductGrpCode { get; set; }                  // ProductGrpCode: Mã nhóm hàng
    public string? BrandCode { get; set; }                       // BrandCode: Mã nhãn hiệu
    public string? BrandName { get; set; }                       // mb_BrandName: Tên nhãn hiệu
    public string? ProductNameEn { get; set; }                   // ProductNameEN: Tên tiếng Anh
    public string? ProductCodeNetwork { get; set; }              // ProductCodeNetwork: Mã hàng toàn mạng
    public string? ProductCodeBase { get; set; }                 // ProductCodeBase: Mã hàng cơ sở
    public string? ProductCodeRoot { get; set; }                 // ProductCodeRoot: Mã hàng gốc
    public bool FlagSerial { get; set; }                         // FlagSerial: Cờ quản lý Serial
    public bool FlagLot { get; set; }                            // FlagLot: Cờ quản lý LOT
    public decimal ValConvert { get; set; } = 1m;                // ValConvert: Hệ số quy đổi ĐVT
    public string? VatRateCode { get; set; }                     // VATRateCode: Mã thuế suất VAT (VAT0/VAT5/VAT8/VAT10/KCT)
    public decimal VatRate { get; set; }                         // mvat_VATRate: Thuế suất VAT (%)
    public bool FlagSell { get; set; } = true;                   // FlagSell: Cờ được bán
    public bool FlagBuy { get; set; } = true;                    // FlagBuy: Cờ được mua
    public bool FlagFg { get; set; }                             // FlagFG: Cờ thành phẩm (Finished Goods)
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái kinh doanh (true=Đang KD, false=Ngừng KD)
    public int QtyEffSt { get; set; }                            // QtyEffSt: Tồn kho tối ưu
    public string? ProductStd { get; set; }                      // ProductStd: Tiêu chuẩn kỹ thuật
    public string? ProductExpiry { get; set; }                   // ProductExpiry: Hạn sử dụng
    public string? ProductQuyCach { get; set; }                  // ProductQuyCach: Quy cách đóng gói
    public string? ProductOrigin { get; set; }                   // ProductOrigin: Xuất xứ
    public string? ProductMnfUrl { get; set; }                   // ProductMnfUrl: Link quy trình sản xuất
    public string? ProductIntro { get; set; }                    // ProductIntro: Chi tiết giới thiệu sản phẩm
    public string? ProductUserGuide { get; set; }                // ProductUserGuide: Hướng dẫn sử dụng
    public string? ProductDrawing { get; set; }                  // ProductDrawing: Bản vẽ kỹ thuật
    public string? Remark { get; set; }                          // Remark: Mô tả / ghi chú hàng hóa
    public string? Gtin { get; set; }                            // GTIN: Mã GTIN
    public string? SsccType { get; set; }                        // SSCCType: Loại mã SSCC
    public string? ImageUrl { get; set; }                        // ImageUrl: Ảnh đại diện vật tư (/api/v1/media/{id} lưu bền vững trong DB)
    public string? ProductImagePathList { get; set; }            // ProductImagePathList: Danh sách ảnh hàng hóa (JSON/csv)
    public string? ProductFilePathList { get; set; }             // ProductFilePathList: Danh sách file đính kèm (JSON/csv)
    public string? ListOfPrdDynamicFieldValue { get; set; }      // ListOfPrdDynamicFieldValue: Giá trị thông tin bổ sung (JSON)
    public string? ListAttribute { get; set; }                   // ListAttribute: Danh sách thuộc tính hàng hóa (JSON)
    public string? CustomField1 { get; set; }                    // CustomField1: Trường mở rộng 1
    public string? CustomField2 { get; set; }                    // CustomField2: Trường mở rộng 2
    public string? CustomField3 { get; set; }                    // CustomField3: Trường mở rộng 3
    public string? CustomField4 { get; set; }                    // CustomField4: Trường mở rộng 4
    public string? CustomField5 { get; set; }                    // CustomField5: Trường mở rộng 5
    public string? CodeGuid { get; set; }                        // CodeGuid: Định danh GUID
    public string? SolutionCode { get; set; }                    // SolutionCode: Mã giải pháp (ProductGetSolution.cshtml)
    public DateTime? DTimeUsed { get; set; }                     // DTimeUsed: Thời điểm sử dụng gần nhất
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string? CreatedBy { get; set; }                       // CreateBy: Người tạo
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời gian log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
}

/// <summary>Ảnh lưu bền vững trong DB (Base64). Không theo OrgId vì GET /api/v1/media/{id} là anonymous (id = GUID khó đoán).</summary>
public class MediaAsset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string OwnerType { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string ContentType { get; set; } = "image/png";
    public string Base64Data { get; set; } = "";
    public string UpdatedAtUtc { get; set; } = DateTime.UtcNow.ToString("o");
}

/// <summary>
/// Phiếu kho (nhập/xuất/chuyển). Mở rộng 1:1 cột nghiệp vụ từ Skycic
/// <c>InvF_InventoryIn</c> &amp; <c>InvF_InventoryOut</c> (idn.Skycic.Inventory.Common/Models).
/// Post → cập nhật tồn. Đối tác = NCC (nhập) hoặc khách hàng (xuất).
/// </summary>
public class StockDoc : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";                       // IF_InvInNo / IF_InvOutNo: Số phiếu nhập/xuất
    public DocType Type { get; set; }
    public int? FromWarehouseId { get; set; }                    // InvCodeOut: Kho xuất (Out/Transfer)
    public int? ToWarehouseId { get; set; }                      // InvCodeIn: Kho nhập (In/Transfer)
    public DateTime Date { get; set; } = DateTime.Now;
    public string? Note { get; set; }                            // Remark: Nội dung nhập/xuất, ghi chú
    public string? RefNo { get; set; }                           // RefNo: Số chứng từ tham chiếu
    public string? PartnerName { get; set; }                     // mct_CustomerName: Tên nhà cung cấp / khách hàng
    public string CreatedBy { get; set; } = "";                  // CreateBy: Người tạo
    public DocStatus Status { get; set; } = DocStatus.Draft;     // IF_InvInStatus / IF_InvOutStatus (Draft=PENDING, Posted=APPROVE, Cancelled=CANCEL)
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string? TraceCode { get; set; }                       // Mã truy xuất lô hàng (MiniTrace)
    public string? StampBatchCode { get; set; }                  // Mã lô tem chính hãng (MiniStamp)
    public string? StampSampleQr { get; set; }                   // 1 mã QR mẫu

    // ── Cột nghiệp vụ port 1:1 từ InvF_InventoryIn & InvF_InventoryOut ──
    public string? InvType { get; set; }                         // InvInType / InvOutType: Loại nhập/xuất kho
    public string? InvAudNo { get; set; }                        // IF_InvAudNo: Số phiếu kiểm kê liên quan
    public string? CustomerCode { get; set; }                    // CustomerCode / mct_CustomerCode: Mã NCC / khách hàng
    public string? CustomerAddress { get; set; }                 // CustomerAddress: Địa chỉ NCC/KH (InfoBox Info_InvF_InventoryIn)
    public string? OrderNoSys { get; set; }                      // OrderNoSys: Số đơn hàng hệ thống sinh
    public string? OrderNo { get; set; }                         // OrderNo: Số đơn hàng
    public string? OrderType { get; set; }                       // OrderType: Loại đơn hàng
    public string? RefNoSys { get; set; }                        // RefNoSys: Số tham chiếu hệ thống
    public string? RefType { get; set; }                         // RefType: Loại tham chiếu (PRINTERORDER, ADJUST, ORDERDL, RO, INVOUT, RETURNSUP)
    public string? UserDeliver { get; set; }                     // UserDeliver (nhập) / UseReceive (xuất): Người giao / nhận hàng
    public string? InvoiceNo { get; set; }                       // InvoiceNo: Số hóa đơn
    public DateTime? InvoiceDate { get; set; }                   // InvoiceDate: Ngày hóa đơn
    public string? InvoiceSign { get; set; }                     // InvoiceSign: Ký hiệu hóa đơn
    public bool FlagQr { get; set; }                             // FlagQR: Cờ xác thực QR (nhập kho)
    public bool FlagSynced { get; set; }                         // FlagSynced: Cờ đồng bộ kế toán (0-chưa, 1-đã đồng bộ)
    public string? ProfileStatus { get; set; }                   // ProfileStatus (xuất kho): Trạng thái hồ sơ (0-chưa nhận, 1-đã nhận)
    public string? BusinessGroupCode { get; set; }               // BusinessGroupCode: CN / Nhóm nghiệp vụ đồng bộ kế toán
    public string? InvCfCode01 { get; set; }                     // InvFCFInCode01 (Số hợp đồng) / InvFCFOutCode01 (Code xuất khẩu)
    public string? InvCfCode02 { get; set; }                     // InvFCFInCode02 / InvFCFOutCode02: Số Container
    public string? InvCfCode03 { get; set; }                     // InvFCFInCode03 / InvFCFOutCode03: Biển số xe
    public string? ShippingCustomerCode { get; set; }            // ShippingCustomerCode (xuất kho): Mã đơn vị vận tải
    public string? ShippingAreaCode { get; set; }                // ShippingAreaCode (xuất kho): Mã vùng vận tải
    public string? AreaCode { get; set; }                        // AreaCode (xuất kho): Mã vùng
    public string? InvOutNoRoot { get; set; }                    // IF_InvOutNo_Root (xuất kho): Phiếu xuất gốc
    public bool FlagCallInBrand { get; set; }                    // FlagCallInBrand (xuất kho): Cờ gọi InBrand
    public bool FlagNotify { get; set; }                         // FlagNotify (xuất kho): Cờ thông báo
    public decimal TotalValBeforeVat { get; set; }               // TotalValIn / TotalValOut: Tổng tiền hàng trước VAT / trước giảm
    public decimal TotalValDesc { get; set; }                    // TotalValInDesc / TotalValOutDesc: Tổng tiền giảm giá
    public decimal TotalValAfterDesc { get; set; }               // TotalValInAfterDesc (sau VAT nhập) / TotalValOutAfterDesc (sau giảm trước VAT xuất)
    public decimal TotalValVat { get; set; }                     // TotalValVAT: Tổng tiền thuế VAT
    public decimal TotalValAfterVat { get; set; }                // TotalValOutAfterVAT: Tổng tiền thanh toán sau giảm sau VAT
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời điểm cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời điểm duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public DateTime? CancelledAt { get; set; }                   // CancelDTimeUTC: Thời điểm hủy
    public string? CancelledBy { get; set; }                     // CancelBy: Người hủy
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? CodeGuid { get; set; }                        // CodeGuid: Định danh GUID bản ghi

    public Warehouse? FromWarehouse { get; set; }
    public Warehouse? ToWarehouse { get; set; }
    public List<StockDocLine> Lines { get; set; } = [];

    public int TotalQty => Lines.Sum(l => l.Quantity);
    /// <summary>Giá trị phiếu = Σ(SL × đơn giá).</summary>
    public decimal TotalValue => Lines.Sum(l => l.Quantity * l.UnitPrice);
    /// <summary>Mã trạng thái theo hằng Skycic (PENDING / APPROVE / CANCEL).</summary>
    public string SkycicStatus => Status switch
    {
        DocStatus.Posted => "APPROVE",
        DocStatus.Cancelled => "CANCEL",
        _ => "PENDING"
    };
}

/// <summary>
/// Dòng chi tiết phiếu kho. Mở rộng 1:1 từ <c>InvF_InventoryInDtl</c> &amp; <c>InvF_InventoryOutDtl</c> / <c>InvF_InventoryOutCover</c>.
/// </summary>
public class StockDocLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int DocId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }                            // Qty: Số lượng nhập/xuất
    public decimal UnitPrice { get; set; }                       // UPIn (giá nhập trước VAT) / UPOut (đơn giá xuất)
    public string? LotNo { get; set; }                           // ProductLotNo: Số lô

    // ── Cột nghiệp vụ port 1:1 từ InvF_InventoryInDtl & InvF_InventoryOutDtl/Cover ──
    public string? ActualLocation { get; set; }                  // InvCodeInActual / InvCodeOutActual: Vị trí nhập/xuất thực tế
    public string? ProductCodeRoot { get; set; }                 // ProductCodeRoot: Mã hàng hóa gốc
    public string? UnitCode { get; set; }                        // UnitCode: Mã đơn vị tính dòng
    public decimal QtyReturn { get; set; }                       // QtyReturn (nhập kho): Số lượng đã trả NCC
    public decimal QtyInv { get; set; }                          // QtyInv / QtyTotolOK (xuất kho): Tồn kho tại thời điểm lập phiếu
    public decimal UpInv { get; set; }                           // UPInv (xuất kho): Giá vốn tại thời điểm xuất
    public decimal UnitPriceDesc { get; set; }                   // UPInDesc / UPOutDesc: Đơn giá giảm giá
    public decimal ValBeforeVat { get; set; }                    // ValInvIn / ValOut: Thành tiền trước VAT / trước giảm
    public decimal ValDesc { get; set; }                         // ValInDesc / ValOutDesc: Tổng tiền giảm giá dòng
    public decimal ValAfterDesc { get; set; }                    // ValInAfterDesc (thành tiền sau VAT nhập) / ValOutAfterDesc (sau giảm trước VAT xuất)
    public decimal VatRate { get; set; }                         // VAT: Thuế suất VAT (%)
    public decimal ValVat { get; set; }                          // ValVAT: Tiền thuế VAT
    public decimal ValAfterVat { get; set; }                     // ValOutAfterVAT: Thành tiền sau giảm sau VAT
    public string? StatusDtl { get; set; }                       // IF_InvInStatusDtl / IF_InvOutStatusDtl: Trạng thái dòng chi tiết
    public string? Remark { get; set; }                          // Remark: Ghi chú dòng hàng
    public bool FlagLot { get; set; }                            // mp_FlagLot / FlagLot: Cờ quản lý theo lô
    public bool FlagSerial { get; set; }                         // mp_FlagSerial / FlagSerial: Cờ quản lý theo serial
    public string? SerialNo { get; set; }                        // SerialNo: Số serial (nếu quản lý serial)
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? CodeGuid { get; set; }                        // CodeGuid: Định danh GUID dòng
    public decimal QtyOutCross { get; set; }                     // QtyOut: Số lượng xuất chéo kho (lstInvF_InventoryOutDtlExportCross)
    public decimal QtyRemainCross { get; set; }                  // QtyRemain: Số lượng còn lại xuất chéo kho

    public StockDoc Doc { get; set; } = null!;
    public Product Product { get; set; } = null!;

    public decimal LineValue => Quantity * UnitPrice;
}

/// <summary>
/// Phiếu xuất trả nhà cung cấp — port 1:1 <c>InvF_InventoryReturnSup</c> (idn.Skycic.Inventory.Common/Models/InvF_InventoryReturnSup.cs).
/// </summary>
public class InvReturnSup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // IF_InvReturnSupNo: Số phiếu xuất trả NCC
    public int WarehouseId { get; set; }                         // InvCodeOut: Kho xuất trả
    public string? CustomerCode { get; set; }                    // CustomerCode / mct_CustomerCode: Mã nhà cung cấp
    public string? CustomerName { get; set; }                    // mct_CustomerName: Tên nhà cung cấp
    public string? OrderNo { get; set; }                         // OrderNo: Số đơn hàng
    public string? OrderType { get; set; }                       // OrderType: Loại đơn hàng
    public string? InvInNo { get; set; }                         // IF_InvInNo: Số phiếu nhập kho gốc liên kết
    public decimal TotalValReturnSup { get; set; }               // TotalValReturnSup: Tổng tiền hàng trả NCC
    public decimal TotalValReturnSupDesc { get; set; }           // TotalValReturnSupDesc: Tổng tiền giảm giá
    public decimal TotalValReturnSupAfterDesc { get; set; }      // TotalValReturnSupAfterDesc: Tổng tiền thanh toán sau giảm
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string CreatedBy { get; set; } = "";                  // CreateBy / su_UserCode_Create: Người tạo
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời gian duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public DateTime? CancelledAt { get; set; }                   // CancelDTimeUTC: Thời gian hủy
    public string? CancelledBy { get; set; }                     // CancelBy: Người hủy
    public InvFormStatus Status { get; set; } = InvFormStatus.Pending; // IF_ReturnSupStatus: PENDING/APPROVE/CANCEL
    public string? Remark { get; set; }                          // Remark: Ghi chú phiếu trả NCC
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? PostedDocCode { get; set; }                   // Mã StockDoc (Out) sinh khi duyệt để giảm tồn kho

    public Warehouse? Warehouse { get; set; }
    public List<InvReturnSupLine> Lines { get; set; } = [];

    public decimal TotalQty => Lines.Sum(l => l.Qty);
}

/// <summary>
/// Chi tiết hàng hóa phiếu xuất trả NCC — port 1:1 <c>InvF_InventoryReturnSupDtl</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryReturnSupDtl.cs &amp; Load_Table_InvF_InventoryReturnSup.cshtml).
/// </summary>
public class InvReturnSupLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ReturnSupId { get; set; }                         // IF_InvReturnSupNo: Khóa phiếu trả NCC
    public int ProductId { get; set; }                           // ProductCode: Mã hàng hóa
    public string? ActualLocation { get; set; }                  // InvCodeOutActual: Vị trí xuất thực tế
    public decimal Qty { get; set; }                             // Qty: Số lượng xuất trả
    public decimal QtyTotalOk { get; set; }                      // QtyTotalOK: Tồn kho tại thời điểm trả
    public decimal UpInv { get; set; }                           // UPInv: Giá vốn
    public decimal UpIn { get; set; }                            // UPIN: Giá nhập gốc
    public decimal UpReturnSup { get; set; }                     // UPReturnSup: Đơn giá trả hàng NCC
    public decimal ValReturnSup { get; set; }                    // ValReturnSup: Thành tiền trả NCC (= Qty × UPReturnSup)
    public string? UnitCode { get; set; }                        // UnitCode / mu_UnitName: Đơn vị tính
    public string? StatusDtl { get; set; }                       // IF_ReturnSupStatusDtl: Trạng thái dòng chi tiết
    public string? Remark { get; set; }                          // Remark: Ghi chú dòng
    public bool FlagLot { get; set; }                            // mp_FlagLot: Cờ quản lý lô
    public bool FlagSerial { get; set; }                         // mp_FlagSerial: Cờ quản lý serial
    public string? LotNo { get; set; }                           // ProductLotNo: Số lô xuất trả
    public string? SerialNo { get; set; }                        // SerialNo: Số serial xuất trả
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvReturnSup ReturnSup { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Phiếu khách hàng trả lại hàng vào kho — port 1:1 <c>InvF_InventoryCusReturn</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryCusReturn.cs). Liên kết trực tiếp với phiếu xuất <c>InvF_InventoryOut</c> qua <see cref="RefNo"/>.
/// </summary>
public class InvCusReturn : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // IF_InvCusReturnNo: Số phiếu KH trả hàng
    public string InvInType { get; set; } = "CUSTOMERRETURN";    // InvInType: Loại nhập kho (mặc định CUSTOMERRETURN)
    public int WarehouseId { get; set; }                         // InvCodeIn: Kho nhập lại hàng trả
    public string? CustomerCode { get; set; }                    // CustomerCode / mct_CustomerCode: Mã khách hàng
    public string? CustomerCodeSys { get; set; }                 // mct_CustomerCodeSys: Mã hệ thống khách hàng
    public string? CustomerName { get; set; }                    // mct_CustomerName: Tên khách hàng
    public string? OrderNoSys { get; set; }                      // OrderNoSys: Số đơn hàng hệ thống sinh
    public string? OrderNo { get; set; }                         // OrderNo: Số đơn hàng
    public string? OrderType { get; set; }                       // OrderType: Loại đơn hàng
    public string? InvoiceNo { get; set; }                       // InvoiceNo: Số hóa đơn
    public string? RefNoSys { get; set; }                        // RefNoSys: Số tham chiếu hệ thống
    public string? RefNo { get; set; }                           // RefNo: Số phiếu xuất gốc (IF_InvOutNo) / chứng từ tham chiếu
    public string? RefType { get; set; }                         // RefType: Loại tham chiếu (STOCKOUT / ORDERDL / ORDERSO / ORDERSR / RO)
    public decimal TotalValCusReturn { get; set; }               // TotalValCusReturn: Tổng tiền hàng trước VAT
    public decimal TotalValCusReturnDesc { get; set; }           // TotalValCusReturnDesc: Tổng tiền giảm giá
    public decimal TotalValVat { get; set; }                     // TotalValVAT: Tổng tiền thuế VAT
    public decimal TotalValCusReturnAfterDesc { get; set; }      // TotalValCusReturnAfterDesc: Tổng thanh toán sau giảm sau VAT
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string CreatedBy { get; set; } = "";                  // CreateBy / su_UserCode_Create: Người tạo
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời gian duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public DateTime? CancelledAt { get; set; }                   // CancelDTimeUTC: Thời gian hủy
    public string? CancelledBy { get; set; }                     // CancelBy: Người hủy
    public InvFormStatus Status { get; set; } = InvFormStatus.Pending; // IF_InvCusReturnStatus: PENDING/APPROVE/CANCEL
    public string? Remark { get; set; }                          // Remark: Nội dung KH trả hàng
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? PostedDocCode { get; set; }                   // Mã StockDoc (In) sinh khi duyệt để tăng tồn kho thật

    public Warehouse? Warehouse { get; set; }
    public List<InvCusReturnLine> Lines { get; set; } = [];

    public decimal TotalQty => Lines.Sum(l => l.Qty);
}

/// <summary>
/// Chi tiết hàng hóa khách hàng trả lại — port 1:1 <c>InvF_InventoryCusReturnDtl</c> &amp; <c>InvF_InventoryCusReturnCover</c>
/// (Load_Table_InvF_InventoryCusReturnDtl.cshtml).
/// </summary>
public class InvCusReturnLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CusReturnId { get; set; }                         // IF_InvCusReturnNo: Khóa phiếu KH trả hàng
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa trả lại
    public string? ProductCodeRoot { get; set; }                 // ProductCodeRoot: Mã hàng hóa gốc
    public string? ActualLocation { get; set; }                  // InvCodeInActual: Vị trí nhập thực tế
    public decimal Qty { get; set; }                             // Qty: Số lượng KH trả (số nguyên dương đồng bộ sổ tồn)
    public string? UnitCode { get; set; }                        // UnitCode / mu_UnitName: Đơn vị tính
    public decimal UpCusReturn { get; set; }                     // UPCusReturn / ificrc_UPCusReturn: Giá nhập trước VAT
    public decimal UpCusReturnDesc { get; set; }                 // UPCusReturnDesc / ificrc_UPCusReturnDesc: Giảm giá đơn vị
    public string? VatRateCode { get; set; }                     // VATRateCode: Mã thuế suất (VAT0/VAT5/VAT8/VAT10)
    public decimal VatRate { get; set; }                         // VAT: Thuế suất VAT (%)
    public decimal ValCusReturn { get; set; }                    // ValCusReturn: Thành tiền trước thuế = Qty × (UPCusReturn − UPCusReturnDesc)
    public decimal ValCusReturnDesc { get; set; }                // ValCusReturnDesc: Tổng tiền giảm giá dòng = Qty × UPCusReturnDesc
    public decimal ValVat { get; set; }                          // ValVAT: Tiền thuế VAT = ValCusReturn × VAT / 100
    public decimal ValCusReturnAfterDesc { get; set; }           // ValCusReturnAfterDesc: Thành tiền sau thuế = ValCusReturn + ValVAT
    public string? StatusDtl { get; set; }                       // IF_InvCusReturnStatusDtl / Cover: Trạng thái dòng
    public string? Remark { get; set; }                          // Remark: Ghi chú dòng
    public bool FlagLot { get; set; }                            // mp_FlagLot: Cờ quản lý lô
    public bool FlagSerial { get; set; }                         // mp_FlagSerial: Cờ quản lý serial
    public bool FlagCombo { get; set; }                          // FlagCombo: Cờ sản phẩm Combo (ProductType == COMBO)
    public string? LotNo { get; set; }                           // ProductLotNo: Số lô trả lại
    public string? SerialNo { get; set; }                        // SerialNo: Số serial trả lại
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvCusReturn CusReturn { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Danh mục khách hàng / nhà cung cấp / đối tác — port 1:1 <c>Mst_Customer</c>
/// (idn.Skycic.Inventory.Common/Models/CustomerCentrer/Mst_Customer.cs &amp; BindDataMst_Customer.cshtml).
/// </summary>
public class Customer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string CustomerCodeSys { get; set; } = "";            // CustomerCodeSys: Mã hệ thống khách hàng
    public string CustomerCode { get; set; } = "";               // CustomerCode: Mã khách hàng / NCC
    public string CustomerName { get; set; } = "";               // CustomerName: Tên khách hàng / NCC
    public string? CustomerNameEn { get; set; }                  // CustomerNameEN: Tên tiếng Anh
    public string? CustomerType { get; set; }                    // CustomerType: Loại KH (CANHAN / TOCHUC)
    public string? CustomerTypeName { get; set; }                // mct_CustomerTypeName: Tên loại KH
    public string? CustomerGrpCode { get; set; }                 // CustomerGrpCode: Mã nhóm khách hàng
    public string? CustomerGrpName { get; set; }                 // mcg_CustomerGrpName: Tên nhóm khách hàng
    public string? CustomerSourceCode { get; set; }              // CustomerSourceCode: Mã nguồn khách
    public string? CustomerSourceNameActual { get; set; }        // CustomerSourceNameActual / mcs_CustomerSourceName: Tên nguồn khách
    public string? CustomerGender { get; set; }                  // CustomerGender: Giới tính (male/female/other)
    public string? CustomerDateOfBirth { get; set; }             // CustomerDateOfBirth: Ngày sinh / Ngày thành lập
    public string? CustomerPhoneNo { get; set; }                 // CustomerPhoneNo: Điện thoại cố định
    public string? CustomerMobilePhone { get; set; }             // CustomerMobilePhone: Điện thoại di động
    public string? CustomerEmail { get; set; }                   // CustomerEmail: Email chính
    public string? CustomerAddress { get; set; }                 // CustomerAddress: Địa chỉ
    public string? ProvinceCode { get; set; }                    // ProvinceCode: Mã Tỉnh/Thành
    public string? ProvinceName { get; set; }                    // mp_ProvinceName: Tên Tỉnh/Thành
    public string? DistrictCode { get; set; }                    // DistrictCode: Mã Quận/Huyện
    public string? DistrictName { get; set; }                    // md_DistrictName: Tên Quận/Huyện
    public string? WardCode { get; set; }                        // WardCode: Mã Phường/Xã
    public string? WardName { get; set; }                        // mw_WardName: Tên Phường/Xã
    public string? AreaCode { get; set; }                        // AreaCode: Mã khu vực
    public string? AreaName { get; set; }                        // ma_AreaName: Tên khu vực
    public string? GovIdType { get; set; }                       // GovIDType: Loại giấy tờ (CCCD/CMND/HC/GPKD)
    public string? GovIdTypeName { get; set; }                   // mg_GovIDTypeName: Tên loại giấy tờ
    public string? GovIdCardNo { get; set; }                     // GovIDCardNo: Số giấy tờ
    public string? GovIdCardDate { get; set; }                   // GovIDCardDate: Ngày cấp giấy tờ
    public string? GovIdCardPlace { get; set; }                  // GovIDCardPlace: Nơi cấp giấy tờ
    public string? TaxCode { get; set; }                         // TaxCode: Mã thuế phụ
    public string? Mst { get; set; }                             // MST: Mã số thuế
    public string? BankCode { get; set; }                        // BankCode: Mã ngân hàng
    public string? BankName { get; set; }                        // BankName: Tên ngân hàng
    public string? BankAccountNo { get; set; }                   // BankAccountNo: Số tài khoản ngân hàng
    public string? RepresentName { get; set; }                   // RepresentName: Người đại diện
    public string? RepresentPosition { get; set; }               // RepresentPosition: Chức vụ người đại diện
    public string? UserCodeOwner { get; set; }                   // UserCodeOwner: Người sở hữu / phụ trách
    public string? ContactName { get; set; }                     // ContactName: Người liên hệ
    public string? ContactPhone { get; set; }                    // ContactPhone: ĐT liên hệ
    public string? ContactEmail { get; set; }                    // ContactEmail: Email liên hệ
    public string? Fax { get; set; }                             // Fax: Số Fax
    public string? Facebook { get; set; }                        // Facebook: Trang Facebook
    public string? InvoiceCustomerName { get; set; }             // InvoiceCustomerName: Người mua hàng (HĐ)
    public string? InvoiceOrgName { get; set; }                  // InvoiceOrgName: Tên tổ chức xuất HĐ
    public string? InvoiceCustomerAddress { get; set; }          // InvoiceCustomerAddress: Địa chỉ nhận HĐ
    public string? InvoiceEmailSend { get; set; }                // InvoiceEmailSend: Email nhận HĐ
    public bool FlagDealer { get; set; }                         // FlagDealer: Vai trò Đại lý
    public bool FlagSupplier { get; set; }                       // FlagSupplier: Vai trò Nhà cung cấp
    public bool FlagShipper { get; set; }                        // FlagShipper: Vai trò Đơn vị giao hàng
    public bool FlagEndUser { get; set; }                        // FlagEndUser: Vai trò Khách hàng cuối
    public bool FlagBank { get; set; }                           // FlagBank: Vai trò Ngân hàng
    public bool FlagInsurrance { get; set; }                     // FlagInsurrance: Vai trò Bảo hiểm
    public bool FlagActive { get; set; } = true;                 // FlagActive: Đang hoạt động / Ngừng hoạt động
    public string? Remark { get; set; }                          // Remark: Ghi chú
    public string? ListOfCustDynamicFieldValue { get; set; }     // ListOfCustDynamicFieldValue: Trường động (JSON)
    public string? CustomerAvatarName { get; set; }              // CustomerAvatarName: Tên tệp ảnh đại diện
    public string? CustomerAvatarPath { get; set; }              // CustomerAvatarPath: Đường dẫn ảnh đại diện
    public string? NetworkNntFullName { get; set; }              // Network_NNTFullName: Chi nhánh tạo khách hàng
    public string? CodeGuid { get; set; }                        // CodeGuid: Định danh GUID
    public DateTime? DTimeUsed { get; set; }                     // DTimeUsed: Thời điểm sử dụng gần nhất
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string? CreatedBy { get; set; }                       // CreateBy: Người tạo
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời gian log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 3 ENTITIES: Kiểm kê kho (Lô / Serial), Tồn Lô / Serial,
// Lô / Serial KH trả hàng, và Đơn hàng xuất kho (OrderSummary)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Phiếu kiểm kê kho — port 1:1 <c>InvF_InvAudit</c> (idn.Skycic.Inventory.Common/Models/InvF_InvAudit.cs).
/// Luồng trạng thái: PENDING → APPROVE (sinh phiếu điều chỉnh tồn kho) → FINISH, hoặc CANCEL.
/// </summary>
public class InvAudit : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // IF_InvAudNo: Số phiếu kiểm kê
    public int WarehouseId { get; set; }                         // InvCodeAudit: Kho kiểm kê
    public InvFormStatus Status { get; set; } = InvFormStatus.Pending; // IF_InvAuditStatus: PENDING/APPROVE/FINISH/CANCEL
    public string? Remark { get; set; }                          // Remark: Nội dung kiểm kê
    public string? UserCodeCreate { get; set; }                  // su_UserCode_Create: Mã người tạo
    public string? UserNameCreate { get; set; }                  // su_UserName_Create: Tên người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Ngày tạo / kiểm kê
    public string CreatedBy { get; set; } = "";                  // CreateBy: Người kiểm kê
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời gian duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public DateTime? FinishedAt { get; set; }                    // FinishDTimeUTC: Thời gian hoàn thành
    public string? FinishedBy { get; set; }                      // FinishBy: Người hoàn thành
    public DateTime? CancelledAt { get; set; }                   // CancelDTimeUTC: Thời gian hủy
    public string? CancelledBy { get; set; }                     // CancelBy: Người hủy
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? PostedInDocCode { get; set; }                 // Mã StockDoc (In) điều chỉnh tăng tồn khi duyệt
    public string? PostedOutDocCode { get; set; }                // Mã StockDoc (Out) điều chỉnh giảm tồn khi duyệt
    public string CycleStatus { get; set; } = "Draft";           // Luồng phê duyệt chênh lệch: Draft -> Counted -> Approved -> Adjusted
    public decimal VarianceThresholdPct { get; set; } = 2m;
    public decimal TotalVarianceQty { get; set; }
    public decimal TotalVarianceValue { get; set; }
    public DateTime? CountedAt { get; set; }
    public string? CountedBy { get; set; }
    public DateTime? ApprovedVarianceAt { get; set; }
    public string? ApprovedVarianceBy { get; set; }
    public string? VarianceNote { get; set; }

    public Warehouse? Warehouse { get; set; }
    public List<InvAuditLine> Lines { get; set; } = [];
    public List<InvAuditLot> Lots { get; set; } = [];
    public List<InvAuditSerial> Serials { get; set; } = [];
}

/// <summary>
/// Chi tiết hàng hóa phiếu kiểm kê — port 1:1 <c>InvF_InvAuditDtl</c>.
/// </summary>
public class InvAuditLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int AuditId { get; set; }                             // IF_InvAudNo: Khóa phiếu kiểm kê
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa kiểm kê
    public string? InvCodeInit { get; set; }                     // InvCodeInit: Vị trí lý thuyết
    public string? InvCodeActual { get; set; }                   // InvCodeActual: Vị trí thực tế
    public decimal QtyInit { get; set; }                         // QtyInit: Số lượng tồn hệ thống (lý thuyết)
    public decimal QtyActual { get; set; }                       // QtyActual: Số lượng thực tế kiểm kê
    public decimal UpAudit { get; set; }                         // UPAudit: Đơn giá kiểm kê
    public decimal ValAudit { get; set; }                        // ValAudit: Thành tiền (= QtyActual × UPAudit)
    public decimal VatRate { get; set; }                         // VAT: Thuế suất (%)
    public string? UnitCode { get; set; }                        // UnitCode: Đơn vị tính
    public string InventoryAction { get; set; } = "NORMAL";      // InventoryAction: IN / OUT / NORMAL / MOVE
    public bool FlagExist { get; set; } = true;                  // FlagExist: Tồn tại trong hệ thống
    public bool FlagAudit { get; set; }                          // FlagAudit: Cờ đã kiểm kê
    public string? StatusDtl { get; set; }                       // IF_InvAuditStatusDtl: Trạng thái dòng
    public string? Remark { get; set; }                          // Remark: Ghi chú
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvAudit Audit { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public decimal DiffQty => QtyActual - QtyInit;
}

/// <summary>
/// Chi tiết Lô kiểm kê — port 1:1 <c>InvF_InvAuditInstLot</c> (<c>LoKiemKe.cshtml</c>).
/// </summary>
public class InvAuditLot : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int AuditId { get; set; }                             // IF_InvAudNo: Khóa phiếu kiểm kê
    public int ProductId { get; set; }                           // ProductCode: Mã hàng hóa
    public string? InvCodeInit { get; set; }                     // InvCodeInit: Vị trí / kho lý thuyết
    public string? InvCodeActual { get; set; }                   // InvCodeActual: Vị trí / kho thực tế
    public string ProductLotNo { get; set; } = "";               // ProductLotNo: Số lô hệ thống
    public string? ProductLotNoActual { get; set; }              // ProductLotNoActual: Số lô thực tế
    public decimal QtyInit { get; set; }                         // QtyInit: Số lượng tồn hệ thống
    public decimal QtyActual { get; set; }                       // QtyActual: Số lượng thực tế kiểm kê
    public DateTime? ProductionDate { get; set; }                // ProductionDate: Ngày sản xuất
    public DateTime? ExpiredDate { get; set; }                   // ExpiredDate: Ngày hết hạn
    public int ValDateExpired { get; set; }                      // ValDateExpired: Số ngày còn hạn
    public bool FlagExist { get; set; } = true;                  // FlagExist: true=Lô có trên hệ thống, false=Lô phát sinh mới
    public string InventoryAction { get; set; } = "NORMAL";      // InventoryAction: IN / OUT / NORMAL / MOVE
    public string? Status { get; set; }                          // IF_InvAuditILStatus: Trạng thái dòng lô
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public InvAudit Audit { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public decimal DiffQty => QtyActual - QtyInit;
}

/// <summary>
/// Chi tiết Serial kiểm kê — port 1:1 <c>InvF_InvAuditInstSerial</c> (<c>SerialKiemKe.cshtml</c>).
/// </summary>
public class InvAuditSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int AuditId { get; set; }                             // IF_InvAudNo: Khóa phiếu kiểm kê
    public int ProductId { get; set; }                           // ProductCode: Mã hàng hóa
    public string? InvCodeInit { get; set; }                     // InvCodeInit: Vị trí lý thuyết
    public string? InvCodeActual { get; set; }                   // InvCodeActual: Vị trí thực tế
    public string SerialNo { get; set; } = "";                   // SerialNo: Số Serial hệ thống
    public string? SerialNoActual { get; set; }                  // SerialNoActual: Số Serial thực tế
    public string? ProductLotNo { get; set; }                    // ProductLotNo: Mã lô liên quan (nếu có)
    public bool FlagExist { get; set; } = true;                  // FlagExist: true=Serial có trên hệ thống, false=Serial phát sinh mới
    public bool IsChecked { get; set; }                          // IsChecked: Đã quét / xác nhận kiểm kê
    public string InventoryAction { get; set; } = "NORMAL";      // InventoryAction: IN / OUT / NORMAL / MOVE
    public string? Status { get; set; }                          // IF_InvAuditISStatus: Trạng thái dòng serial
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public InvAudit Audit { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Tồn kho theo Lô — port 1:1 <c>Inv_InventoryBalanceLot</c>.
/// </summary>
public class InvBalanceLot : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int WarehouseId { get; set; }                         // Kho quản lý
    public string InvCode { get; set; } = "";                    // InvCode: Vị trí kho
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string ProductLotNo { get; set; } = "";               // ProductLotNo: Số lô
    public decimal QtyTotalOk { get; set; }                      // QtyTotalOK: Số lượng tồn khả dụng theo lô
    public decimal QtyBlockOk { get; set; }                      // QtyBlockOK: Số lượng tạm giữ/block OK
    public decimal QtyAvailOk { get; set; }                      // QtyAvailOK: Số lượng khả dụng còn lại OK
    public decimal QtyTotalNg { get; set; }                      // QtyTotalNG: Số lượng hàng lỗi (NG)
    public decimal QtyBlockNg { get; set; }                      // QtyBlockNG: Số lượng block NG
    public decimal QtyAvailNg { get; set; }                      // QtyAvailNG: Số lượng khả dụng NG
    public DateTime? ProductionDate { get; set; }                // ProductionDate: Ngày sản xuất
    public DateTime? ExpiredDate { get; set; }                   // ExpiredDate: Hạn sử dụng
    public int ValDateExpired { get; set; }                      // ValDateExpired: Số ngày HSD
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public Warehouse? Warehouse { get; set; }
    public Product? Product { get; set; }
}

/// <summary>
/// Tồn kho theo Serial — port 1:1 <c>Inv_InventoryBalanceSerial</c>.
/// </summary>
public class InvBalanceSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int WarehouseId { get; set; }                         // Kho quản lý
    public string InvCode { get; set; } = "";                    // InvCode: Vị trí kho
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string SerialNo { get; set; } = "";                   // SerialNo: Số Serial
    public string? ProductLotNo { get; set; }                    // ProductLotNo: Số lô
    public string Status { get; set; } = "AVAILABLE";            // Status: AVAILABLE / OUT / AUDIT
    public string? RefNoType { get; set; }                       // RefNo_Type: Loại chứng từ tham chiếu
    public string? RefNoPk { get; set; }                         // RefNo_PK: Số chứng từ tham chiếu
    public string? BlockStatus { get; set; }                     // BlockStatus: Trạng thái giữ hàng
    public bool FlagNg { get; set; }                             // FlagNG: Cờ hàng lỗi NG
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public Warehouse? Warehouse { get; set; }
    public Product? Product { get; set; }
}

/// <summary>
/// Chi tiết Lô hàng khách hàng trả lại — port 1:1 <c>InvF_InventoryCusReturnInstLot</c> (<c>ProductInformation.cshtml</c>).
/// </summary>
public class InvCusReturnLot : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CusReturnId { get; set; }                         // IF_InvCusReturnNo: Khóa phiếu KH trả hàng
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string? ProductCodeRoot { get; set; }                 // ProductCodeRoot: Mã hàng gốc
    public string? InvCodeInActual { get; set; }                 // InvCodeInActual: Vị trí nhập
    public string ProductLotNo { get; set; } = "";               // ProductLotNo: Số lô
    public decimal Qty { get; set; }                             // Qty: Số lượng trả theo lô
    public DateTime? ProductionDate { get; set; }                // ProductionDate: Ngày sản xuất
    public DateTime? ExpiredDate { get; set; }                   // ExpiredDate: Hạn sử dụng
    public int ValDateExpired { get; set; }                      // ValDateExpired: Số ngày HSD
    public string? Status { get; set; } = "PENDING";             // Status: Trạng thái dòng lô
    public DateTime? LogLuAt { get; set; }
    public string? LogLuBy { get; set; }

    public InvCusReturn CusReturn { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Chi tiết Serial hàng khách hàng trả lại — port 1:1 <c>InvF_InventoryCusReturnInstSerial</c> (<c>ProductInformation.cshtml</c>).
/// </summary>
public class InvCusReturnSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int CusReturnId { get; set; }                         // IF_InvCusReturnNo: Khóa phiếu KH trả hàng
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string? ProductCodeRoot { get; set; }                 // ProductCodeRoot: Mã hàng gốc
    public string? InvCodeInActual { get; set; }                 // InvCodeInActual: Vị trí nhập
    public string SerialNo { get; set; } = "";                   // SerialNo: Số Serial
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string? ProductLotNo { get; set; }                    // ProductLotNo: Số lô liên quan
    public string? Status { get; set; } = "PENDING";             // Status: Trạng thái dòng serial
    public DateTime? LogLuAt { get; set; }
    public string? LogLuBy { get; set; }

    public InvCusReturn CusReturn { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Đơn hàng bán / Lệnh sửa chữa nguồn xuất kho — port 1:1 <c>Ord_OrderSO</c> &amp; <c>Rpt_OrderSummary_TotalProductForInv</c> (<c>GetProductSearchOrder.cshtml</c>).
/// </summary>
public class SalesOrder : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string OrderNo { get; set; } = "";                    // OrderNo / RefNo: Số đơn hàng
    public string OrderNoSys { get; set; } = "";                 // OrderNoSys / RefNoSys: Số đơn hàng hệ thống
    public string OrderType { get; set; } = "ORDERSO";           // OrderType / RefType: ORDERSO / ORDERDL / RO / SHIPORDER
    public string? CustomerCode { get; set; }                    // CustomerCodeSys / CustomerCode: Mã khách hàng
    public string? CustomerName { get; set; }                    // CustomerName: Tên khách hàng
    public int? WarehouseId { get; set; }                        // Kho dự kiến xuất
    public InvFormStatus Status { get; set; } = InvFormStatus.Approve; // Trạng thái đơn (APPROVE = sẵn sàng xuất)
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public string? OrderCF01 { get; set; }                        // OrderCF01: Số hợp đồng / trường động 1
    public string? OrderCF02 { get; set; }                        // OrderCF02: Trường động 2
    public string? OrderCF03 { get; set; }                        // OrderCF03: Số VIN / trường động 3
    public string? OrderCF04 { get; set; }                        // OrderCF04: Trường động 4
    public string? OrderCF05 { get; set; }                        // OrderCF05: Trường động 5
    public string? BusinessGroupCode { get; set; }                // BusinessGroupCode: Nhóm nghiệp vụ
    public DateTime? ApprDTimeUTC { get; set; }                   // ApprDTimeUTC: Thời gian duyệt đơn hàng
    public string? ApprBy { get; set; }                           // ApprBy: Người duyệt đơn hàng
    public string? DeliverStatus { get; set; }                    // DeliverStatus: Trạng thái giao hàng
    public string? InvoiceStatus { get; set; }                    // InvoiceStatus: Trạng thái hóa đơn
    public decimal TotalValOrderBeforeVat { get; set; }           // TotalValOrderBeforeVAT: Tổng tiền trước VAT
    public decimal TotalVatVal { get; set; }                      // TotalVATVal: Tổng tiền VAT
    public decimal TotalValOrderAfterVat { get; set; }            // TotalValOrderAfterVAT: Tổng tiền sau VAT
    public bool FlagSynced { get; set; }                          // FlagSynced: Cờ đồng bộ

    public Warehouse? Warehouse { get; set; }
    public List<SalesOrderLine> Lines { get; set; } = [];
}

/// <summary>
/// Chi tiết hàng hóa trên đơn hàng — nguồn tính SL đặt / đã xuất / còn lại cho <c>GetProductSearchOrder.cshtml</c>.
/// </summary>
public class SalesOrderLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int SalesOrderId { get; set; }
    public int ProductId { get; set; }
    public string? UnitCode { get; set; }                        // UnitCode: Đơn vị tính
    public decimal QtyAppr { get; set; }                         // QtyAppr: Số lượng yêu cầu / duyệt trên đơn
    public decimal UpSell { get; set; }                          // UPSell: Đơn giá bán
    public string? Remark { get; set; }

    public SalesOrder SalesOrder { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 4 ENTITIES: Lịch sử & Tính giá vốn (Inv_CostPriceHist)
// và Lệnh điều chuyển kho (InvF_MoveOrd / Dtl / InstLot / InstSerial)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Lịch sử giá vốn hàng hóa theo kho và thời điểm hiệu lực — port 1:1 <c>Inv_CostPriceHist</c>
/// (idn.Skycic.Inventory.Common/Models/Inv_CostPriceHist.cs &amp; BindDataInv_CostPriceHist.cshtml / BindDataInv_CostPriceHist_Calc.cshtml).
/// </summary>
public class InvCostPriceHist : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int? ProductId { get; set; }                          // Khóa FK tới Product (nullable khi lưu qua code từ Turbo-B)
    public string ProductCode { get; set; } = "";                // ProductCode: Mã hàng hóa hệ thống
    public string? ProductCodeUser { get; set; } = "";           // ProductCodeUser / mp_ProductCodeUser: Mã hàng người dùng
    public string? ProductName { get; set; }                     // mp_ProductName: Tên hàng hóa
    public string? UnitCode { get; set; }                        // mp_UnitCode: Mã đơn vị tính
    public string? UnitName { get; set; }                        // mu_UnitName: Tên đơn vị tính
    public int? WarehouseId { get; set; }                        // Khóa FK tới Warehouse (null nếu kho mặc định "I")
    public string InvCode { get; set; } = "I";                   // InvCode: Mã kho áp dụng giá vốn ("I" nếu không theo kho)
    public string? NetworkID { get; set; }                       // NetworkID: Mã mạng
    public DateTime EffectDTimeUTC { get; set; } = DateTime.UtcNow; // EffectDTimeUTC: Thời điểm hiệu lực giá vốn
    public decimal UpInv { get; set; }                           // UPInv: Đơn giá vốn
    public string? FormNo { get; set; }                          // FormNo: Số phiếu nhập liên quan (nếu có)
    public string? CalcPeriodName { get; set; }                  // CalcPeriodName: Tên kỳ tính giá vốn
    public bool FlagAllProduct { get; set; }                     // FlagAllProduct: Cờ áp dụng tất cả vật tư
    public bool FlagIsCurrent { get; set; } = true;              // FlagIsCurrent: Giá vốn hiệu hành hiện tại
    public string? Remark { get; set; }                          // Remark: Tên kỳ tính giá vốn / ghi chú
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string? CreatedBy { get; set; } = "";                 // CreateBy: Người tạo
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? UpdDTimeUTC { get; set; }                   // UpdDTimeUTC: Thời gian sửa giá vốn trực tiếp
    public string? UpdBy { get; set; }                           // UpdBy: Người sửa giá vốn trực tiếp
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    [NotMapped, JsonIgnore] public decimal UPInv { get => UpInv; set => UpInv = value; }
    [NotMapped, JsonIgnore] public DateTime CreateDTimeUTC { get => CreatedAt; set => CreatedAt = value; }
    [NotMapped, JsonIgnore] public string? CreateBy { get => CreatedBy; set => CreatedBy = value; }
    [NotMapped, JsonIgnore] public DateTime? LUDTimeUTC { get => UpdatedAt; set => UpdatedAt = value; }
    [NotMapped, JsonIgnore] public string? LUBy { get => UpdatedBy; set => UpdatedBy = value; }
    [NotMapped, JsonIgnore] public DateTime? LogLUDTimeUTC { get => LogLuAt; set => LogLuAt = value; }
    [NotMapped, JsonIgnore] public string? LogLUBy { get => LogLuBy; set => LogLuBy = value; }

    public Product? Product { get; set; }
    public Warehouse? Warehouse { get; set; }
}

/// <summary>
/// Lệnh điều chuyển kho — port 1:1 <c>InvF_MoveOrd</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_MoveOrd.cs &amp; BindDataInvF_MoveOrd.cshtml).
/// Luồng trạng thái: PENDING → APPROVE (sinh StockDoc Transfer + cập nhật tồn kho &amp; Lô/Serial) hoặc CANCEL.
/// </summary>
public class InvMoveOrd : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // IF_MONo: Số phiếu điều chuyển
    public string MoveOrdType { get; set; } = "CHUYEN_KHO";      // MoveOrdType: Loại điều chuyển
    public int FromWarehouseId { get; set; }                     // InvCodeOut: Kho xuất điều chuyển
    public int ToWarehouseId { get; set; }                       // InvCodeIn: Kho nhập điều chuyển
    public string? InvAudNo { get; set; }                        // IF_InvAudNo: Số phiếu kiểm kê liên quan (nếu có)
    public InvFormStatus Status { get; set; } = InvFormStatus.Pending; // IF_MOStatus: PENDING / APPROVE / CANCEL
    public string? Remark { get; set; }                          // Remark: Nội dung điều chuyển
    public string? UserCodeCreate { get; set; }                  // su_UserCode_Create: Mã người tạo
    public string? UserNameCreate { get; set; }                  // su_UserName_Create: Tên người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string CreatedBy { get; set; } = "";                  // CreateBy: Người tạo
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời gian duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public DateTime? CancelledAt { get; set; }                   // CancelDTimeUTC: Thời gian hủy
    public string? CancelledBy { get; set; }                     // CancelBy: Người hủy
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? PostedDocCode { get; set; }                   // Mã StockDoc (Transfer) sinh khi duyệt để ghi sổ tồn kho

    public Warehouse? FromWarehouse { get; set; }
    public Warehouse? ToWarehouse { get; set; }
    public List<InvMoveOrdLine> Lines { get; set; } = [];
    public List<InvMoveOrdLot> Lots { get; set; } = [];
    public List<InvMoveOrdSerial> Serials { get; set; } = [];

    public decimal TotalQty => Lines.Sum(l => l.Qty);
    public decimal TotalValMove => Lines.Sum(l => l.ValMove);
}

/// <summary>
/// Chi tiết hàng hóa lệnh điều chuyển — port 1:1 <c>InvF_MoveOrdDtl</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_MoveOrdDtl.cs).
/// </summary>
public class InvMoveOrdLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int MoveOrdId { get; set; }                           // IF_MONo: Khóa phiếu điều chuyển
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa điều chuyển
    public string? InvCodeOut { get; set; }                      // InvCodeOut: Mã kho/vị trí xuất
    public string? InvCodeIn { get; set; }                       // InvCodeIn: Mã kho/vị trí nhập
    public decimal Qty { get; set; }                             // Qty: Số lượng điều chuyển
    public decimal UpMove { get; set; }                          // UPMove: Đơn giá điều chuyển (tự lấy theo giá tồn kho nếu = 0)
    public decimal ValMove { get; set; }                         // ValMove: Thành tiền trước VAT (= Qty × UPMove)
    public decimal VatRate { get; set; }                         // VAT: Thuế suất VAT (%)
    public decimal ValVat { get; set; }                          // ValVAT: Tiền thuế VAT
    public decimal ValAfterVat { get; set; }                     // ValAfterVAT: Thành tiền sau VAT
    public string? UnitCode { get; set; }                        // UnitCode: Đơn vị tính
    public string? StatusDtl { get; set; }                       // IF_MOStatusDtl: Trạng thái dòng chi tiết
    public string? Remark { get; set; }                          // Remark: Ghi chú dòng
    public bool FlagLot { get; set; }                            // mp_FlagLot: Cờ quản lý Lô
    public bool FlagSerial { get; set; }                         // mp_FlagSerial: Cờ quản lý Serial
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvMoveOrd MoveOrd { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Chi tiết Lô điều chuyển kho — port 1:1 <c>InvF_MoveOrdInstLot</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_MoveOrdInstLot.cs).
/// </summary>
public class InvMoveOrdLot : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int MoveOrdId { get; set; }                           // IF_MONo: Khóa phiếu điều chuyển
    public int ProductId { get; set; }                           // ProductCode: Mã hàng hóa
    public string? InvCodeOut { get; set; }                      // InvCodeOut: Kho/vị trí xuất
    public string? InvCodeIn { get; set; }                       // InvCodeIn: Kho/vị trí nhập
    public string ProductLotNo { get; set; } = "";               // ProductLotNo: Số lô
    public decimal Qty { get; set; }                             // Qty: Số lượng điều chuyển theo lô
    public string? Status { get; set; }                          // IF_MOILStatus: Trạng thái dòng lô
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvMoveOrd MoveOrd { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Chi tiết Serial điều chuyển kho — port 1:1 <c>InvF_MoveOrdInstSerial</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_MoveOrdInstSerial.cs).
/// </summary>
public class InvMoveOrdSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int MoveOrdId { get; set; }                           // IF_MONo: Khóa phiếu điều chuyển
    public int ProductId { get; set; }                           // ProductCode: Mã hàng hóa
    public string? InvCodeOut { get; set; }                      // InvCodeOut: Kho/vị trí xuất
    public string? InvCodeIn { get; set; }                       // InvCodeIn: Kho/vị trí nhập
    public string SerialNo { get; set; } = "";                   // SerialNo: Số Serial
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string? ProductLotNo { get; set; }                    // ProductLotNo: Số lô liên quan
    public string? Status { get; set; }                          // IF_MOISStatus: Trạng thái dòng serial
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvMoveOrd MoveOrd { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 5 ENTITIES: QR nhập kho (InvF_InventoryInQR), Lô/Serial nhập kho
// (InvF_InventoryInInstLot / InvF_InventoryInInstSerial), và Hồ sơ xuất kho
// (InvF_InventoryOutAttachFile)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Mã QR xác thực hàng hóa nhập kho — port 1:1 <c>InvF_InventoryInQR</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryInQR.cs &amp; Load_Table_InvF_InventoryInQR.cshtml).
/// </summary>
public class InvInQr : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int DocId { get; set; }                               // IF_InvInNo: Khóa phiếu nhập kho
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string QrCode { get; set; } = "";                     // QRCode: Mã xác thực
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string? BoxNo { get; set; }                           // BoxNo: Mã hộp
    public string? CanNo { get; set; }                           // CanNo: Mã thùng
    public string? ProductLotNo { get; set; }                    // ProductLotNo: Lô sản xuất
    public string? ShiftInCode { get; set; }                     // ShiftInCode: Ca sản xuất
    public string? UserKcs { get; set; }                         // UserKCS: Nhân viên KCS
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public StockDoc Doc { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Chi tiết Lô hàng nhập kho — port 1:1 <c>InvF_InventoryInInstLot</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryInInstLot.cs &amp; InvF_InventoryIn/Lo.cshtml).
/// </summary>
public class InvInLot : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int DocId { get; set; }                               // IF_InvInNo: Khóa phiếu nhập kho
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string? InvCodeInActual { get; set; }                  // InvCodeInActual: Vị trí kho nhập thực tế
    public string ProductLotNo { get; set; } = "";               // ProductLotNo: Số LOT
    public decimal Qty { get; set; }                             // Qty: Số lượng lô nhập
    public DateTime? ProductionDate { get; set; }                // ProductionDate: Ngày sản xuất
    public DateTime? ExpiredDate { get; set; }                   // ExpiredDate: Ngày hết hạn
    public int ValDateExpired { get; set; }                      // ValDateExpired: Số ngày còn hạn
    public string? Remark { get; set; }                          // Remark: Ghi chú lô
    public string? Status { get; set; } = "PENDING";             // IF_InvInILStatus: Trạng thái dòng lô
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public StockDoc Doc { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Chi tiết Serial hàng nhập kho — port 1:1 <c>InvF_InventoryInInstSerial</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryInInstSerial.cs &amp; InvF_InventoryIn/Serial.cshtml).
/// </summary>
public class InvInSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int DocId { get; set; }                               // IF_InvInNo: Khóa phiếu nhập kho
    public int ProductId { get; set; }                           // ProductCode: Hàng hóa
    public string? InvCodeInActual { get; set; }                  // InvCodeInActual: Vị trí kho nhập thực tế
    public string SerialNo { get; set; } = "";                   // SerialNo: Số Serial
    public string? Status { get; set; } = "PENDING";             // IF_InvInISStatus: Trạng thái serial
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public StockDoc Doc { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

/// <summary>
/// Tệp đính kèm hồ sơ phiếu xuất kho — port 1:1 <c>InvF_InventoryOutAttachFile</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryOutAttachFile.cs &amp; ShowPopupProFile.cshtml).
/// </summary>
public class InvOutAttachFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int DocId { get; set; }                               // IF_InvOutNo: Khóa phiếu xuất kho
    public int Idx { get; set; }                                 // Idx: Thứ tự tệp
    public string? AttachFilePath { get; set; }                  // AttachFilePath: Đường dẫn tệp
    public string? AttachFileSpec { get; set; }                  // AttachFileSpec: Mô tả kỹ thuật / phần mở rộng
    public bool FlagIsFilePath { get; set; } = true;             // FlagIsFilePath: Cờ đường dẫn tệp
    public string AttachFileName { get; set; } = "";             // AttachFileName: Tên tệp tin
    public string? AttachFileDesc { get; set; }                  // AttachFileDesc: Ghi chú tệp tin
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hiệu lực
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    public StockDoc Doc { get; set; } = null!;
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 6 ENTITIES: Xuất kho thành phẩm (InvF_InventoryOutFG), Lệnh sửa chữa
// (Ser_RO), Phân quyền thông báo (Map_UserInNotifyType), Nhãn hiệu (Mst_Brand),
// và Định mức Combo (Prd_BOM)
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Phiếu xuất kho thành phẩm — port 1:1 <c>InvF_InventoryOutFG</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryOutFG.cs &amp; InvF_InventoryOutFG/Approve.cshtml).
/// </summary>
public class InvOutFg : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // IF_InvOutFGNo: Số phiếu xuất kho thành phẩm
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public string? FormOutType { get; set; }                     // FormOutType: Hình thức xuất (KHONG_MAVACH / MAVACH...)
    public string? InvOutType { get; set; }                      // InvOutType: Loại xuất kho thành phẩm
    public string? InvCode { get; set; }                         // InvCode: Mã kho xuất
    public string? PmType { get; set; }                          // PMType: Phương thức xuất
    public int? WarehouseId { get; set; }                        // FK Warehouse (nếu ánh xạ kho nội bộ)
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Ngày tạo phiếu
    public string CreatedBy { get; set; } = "";                  // CreateBy / CreateBySv: Người tạo
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời gian duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public InvFormStatus Status { get; set; } = InvFormStatus.Pending; // IF_InvOutFGStatus: PENDING / APPROVE / CANCEL
    public string? Remark { get; set; }                          // Remark: Ghi chú phiếu xuất thành phẩm
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
    public string? InvFOutType { get; set; }                     // InvFOutType: Phân loại xuất thành phẩm
    public string? PlateNo { get; set; }                         // PlateNo: Biển số xe
    public string? MoocNo { get; set; }                          // MoocNo: Số rơ-moóc
    public string? DriverName { get; set; }                      // DriverName: Tên tài xế
    public string? DriverPhoneNo { get; set; }                   // DriverPhoneNo: SĐT tài xế
    public string? AgentCode { get; set; }                       // AgentCode: Mã đại lý
    public string? DlCode { get; set; }                          // DLCode: Mã đơn vị / đại lý gốc (Rpt_InvFInventoryOutFGSum)
    public string? CustomerName { get; set; }                    // CustomerName: Tên khách hàng / đại lý

    public Warehouse? Warehouse { get; set; }
    public List<InvOutFgLine> Lines { get; set; } = [];

    public decimal TotalQty => Lines.Sum(l => l.Qty);
    public string SkycicStatus => Status switch
    {
        InvFormStatus.Approve => "APPROVE",
        InvFormStatus.Cancel => "CANCEL",
        InvFormStatus.Finish => "FINISH",
        _ => "PENDING"
    };
}

/// <summary>
/// Chi tiết sản phẩm phiếu xuất kho thành phẩm — port 1:1 <c>InvF_InventoryOutFGDtl</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryOutFGDtl.cs &amp; InvF_InventoryOutFG/Approve.cshtml).
/// </summary>
public class InvOutFgLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int OutFgId { get; set; }                             // IF_InvOutFGNo: Khóa phiếu xuất thành phẩm
    public int? ProductId { get; set; }                          // FK Product (tùy chọn)
    public string PartCode { get; set; } = "";                   // PartCode: Mã sản phẩm / phụ tùng
    public string? PartName { get; set; }                        // Tên sản phẩm
    public decimal Qty { get; set; }                             // Qty: Số lượng xuất
    public string? StatusDtl { get; set; } = "PENDING";          // IF_InvOutFGStatusDtl: Trạng thái dòng (PENDING/APPROVE)
    public string? Remark { get; set; }                          // Remark: Ghi chú dòng
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public InvOutFg OutFg { get; set; } = null!;
    public Product? Product { get; set; }
}

/// <summary>
/// Lệnh sửa chữa dịch vụ — port 1:1 <c>Ser_RO</c>
/// (idn.Skycic.Inventory.Common/Models/Veloca/Ser_RO.cs &amp; InvF_InventoryOut/BindData_Ser_RO.cshtml).
/// </summary>
public class SerRo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string RoNoSys { get; set; } = "";                    // RONoSys: Số Seq RO hệ thống
    public string RoNo { get; set; } = "";                       // RONo: Số lệnh sửa chữa (RO)
    public string? CustomerCodeSys { get; set; }                 // CustomerCodeSys: Mã KH hệ thống
    public string? CustomerCode { get; set; }                    // CustomerCode: Mã khách hàng
    public string? CustomerName { get; set; }                    // CustomerName: Tên khách hàng
    public string? CustomerPhoneNo { get; set; }                 // CustomerPhoneNo: SĐT khách hàng
    public string? CustomerAddress { get; set; }                 // CustomerAddress: Địa chỉ khách hàng
    public string? PlateNo { get; set; }                         // PlateNo: Biển số xe
    public string? Vin { get; set; }                             // VIN: Số khung
    public string? ColorCode { get; set; }                       // ColorCode: Mã màu xe
    public string? BrandCode { get; set; }                       // BrandCode: Hãng xe
    public string? ProductGrpCode { get; set; }                  // ProductGrpCode: Mã dòng xe
    public string? ProductGrpName { get; set; }                  // ProductGrpName: Model xe
    public string? ProductCode { get; set; }                     // ProductCode: Mã Spec xe
    public string? EngineNo { get; set; }                        // EngineNo: Số máy
    public decimal Km { get; set; }                              // Km: Số km
    public DateTime? CheckInDTimeUTC { get; set; }               // CheckInDTimeUTC: Thời gian vào xưởng
    public string? CheckInBy { get; set; }                       // CheckInBy: Người tiếp nhận vào xưởng
    public DateTime? AppDTimeUTC { get; set; }                   // AppDTimeUTC: Thời gian hẹn
    public DateTime? PlanedDeliveryDTimeUTC { get; set; }        // PlanedDeliveryDTimeUTC: Thời gian giao xe dự kiến
    public DateTime? ActualDeliveryDTimeUTC { get; set; }        // ActualDeliveryDTimeUTC: Thời gian giao xe thực tế
    public string RoStatus { get; set; } = "INGARAGE";           // ROStatus: WAIT/INGARAGE/REPAIRED/CHECKEND/PAIDED/FINISH/PENDING/CANCEL
    public string? RepairStatus { get; set; }                    // RepairStatus: Trạng thái sửa chữa
    public bool FlagStop { get; set; }                           // FlagStop: Cờ tạm dừng sửa chữa
    public bool FlagRoRepair { get; set; } = true;               // FlagRORepair: Đã tạo lệnh sửa chữa (1=đã tạo)
    public string? CreateName { get; set; }                      // CreateName: Tên cố vấn dịch vụ (CVDV)
    public string? CreatedBy { get; set; }                       // CreateBy: Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Thời gian tạo
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? Remark { get; set; }                          // Remark: Ghi chú RO
    public decimal TotalValPart { get; set; }                    // TotalValPart: Tổng tiền phụ tùng
    public decimal TotalValService { get; set; }                 // TotalValService: Tổng tiền công dịch vụ
    public decimal TotalValRo { get; set; }                      // TotalValRO: Tổng giá trị lệnh sửa chữa
    public DateTime? LogLuAt { get; set; }                       // LogLUDTime: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
}

/// <summary>
/// Người dùng quản lý nhận thông báo — port 1:1 <c>Mst_ManageNotify</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_ManageNotify.cs &amp; BindDataMap_UserInNotifyType.cshtml).
/// </summary>
public class MstManageNotify : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string UserCode { get; set; } = "";                   // UserCode: Email / mã tài khoản người dùng
    public string UserName { get; set; } = "";                   // UserName: Họ và tên người dùng
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hiệu lực
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
}

/// <summary>
/// Loại thông báo hệ thống — port 1:1 <c>Mst_NotifyType</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_NotifyType.cs &amp; BindDataMap_UserInNotifyType.cshtml).
/// </summary>
public class MstNotifyType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string NotifyType { get; set; } = "";                 // NotifyType: Mã loại thông báo
    public string NotifyDesc { get; set; } = "";                 // NotifyDesc: Mô tả loại thông báo
    public bool DefaultActive { get; set; }                      // DefaultActive: Mặc định bật hay tắt
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
}

/// <summary>
/// Phân quyền nhận thông báo theo người dùng &amp; loại thông báo — port 1:1 <c>Map_UserInNotifyType</c>
/// (idn.Skycic.Inventory.Common/Models/Map_UserInNotifyType.cs &amp; BindDataMap_UserInNotifyType.cshtml).
/// </summary>
public class MapUserInNotifyType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string UserCode { get; set; } = "";                   // UserCode: Mã người dùng / email
    public string NotifyType { get; set; } = "";                 // NotifyType: Mã loại thông báo
    public bool FlagNotify { get; set; }                         // FlagNotify: Cờ nhận thông báo (true="1", false="0")
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối
}

/// <summary>
/// Danh mục nhãn hiệu hàng hóa — port 1:1 <c>Mst_Brand</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_Brand.cs &amp; BindDataMstBrand.cshtml).
/// </summary>
public class MstBrand : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string BrandCode { get; set; } = "";                  // BrandCode: Mã nhãn hiệu
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string BrandName { get; set; } = "";                  // BrandName: Tên nhãn hiệu
    public string? NetworkBrandCode { get; set; }                // NetworkBrandCode: Mã nhãn hiệu toàn mạng
    public string? Remark { get; set; }                          // Remark: Ghi chú nhãn hiệu
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Định mức thành phần hàng hóa Combo — port 1:1 <c>Prd_BOM</c>
/// (idn.Skycic.Inventory.Common/Models/ProductCentrer/Prd_BOM.cs &amp; InvFInventoryReturnSup/Combo.cshtml).
/// </summary>
public class PrdBom : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int? ProductParentId { get; set; }                    // FK tới hàng hóa Combo cha
    public string? OrgIdParent { get; set; }                     // OrgIDParent: Mã OrgID sản phẩm cha
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string ProductCodeParent { get; set; } = "";          // ProductCodeParent: Mã Combo cha
    public int? ProductId { get; set; }                          // FK tới hàng hóa thành phần con
    public string ProductCode { get; set; } = "";                // ProductCode: Mã hàng hóa thành phần
    public decimal Qty { get; set; }                             // Qty: Số lượng thành phần trong 1 Combo
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái sử dụng
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    [NotMapped, JsonIgnore] public string? OrgIDParent { get => OrgIdParent; set => OrgIdParent = value; }
    [NotMapped, JsonIgnore] public DateTime? LogLUDTimeUTC { get => LogLuAt; set => LogLuAt = value; }
    [NotMapped, JsonIgnore] public string? LogLUBy { get => LogLuBy; set => LogLuBy = value; }

    public Product? ProductParent { get; set; }
    public Product? Product { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 7 ENTITIES — 100% CỘT NGUỒN 2020.3.Skycic.Inventory
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Người dùng hệ thống — port 1:1 <c>Sys_User</c>
/// (idn.Skycic.Inventory.Common/Models/Sys_User.cs &amp; Sys_User/ChangePassword.cshtml).
/// </summary>
public class SysUser : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string UserCode { get; set; } = "";                   // UserCode: Mã / Email đăng nhập
    public string? NetworkID { get; set; }                       // NetworkID: Mã mạng
    public string UserName { get; set; } = "";                   // UserName: Họ và tên người dùng
    public string UserPasswordHash { get; set; } = "";           // UserPassword (Wave 7/9): Mật khẩu đã băm SHA-256 có salt
    public string? UserPassword { get; set; }                    // UserPassword (Turbo-B W4): Mật khẩu băm SHA-256
    public string? PhoneNo { get; set; }                         // PhoneNo: Số điện thoại
    public string? EMail { get; set; }                           // EMail: Địa chỉ email
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public string? OrganCode { get; set; }                       // OrganCode: Mã cơ quan / đơn vị
    public string? DepartmentCode { get; set; }                  // DepartmentCode: Mã bộ phận
    public string? Position { get; set; }                        // Position: Chức vụ
    public string? VerificationCode { get; set; }                // VerificationCode: Mã xác nhận
    public string? Avatar { get; set; }                          // Avatar: Ảnh đại diện
    public string? Uuid { get; set; }                            // UUID: Mã định danh duy nhất
    public string? FlagDLAdmin { get; set; } = "0";              // FlagDLAdmin: Cờ quản trị đại lý
    public string? FlagSysAdmin { get; set; } = "0";             // FlagSysAdmin: Cờ quản trị hệ thống
    public string? FlagNNTAdmin { get; set; } = "0";             // FlagNNTAdmin: Cờ quản trị NNT
    public string? OrgIdRef { get; set; }                        // OrgID: Mã OrgID Skycic
    public string? SysOrgId { get; set; }                        // OrgID nguồn Inos (Turbo-B W4)
    public string? CustomerCodeSys { get; set; }                 // CustomerCodeSys: Mã KH hệ thống
    public string? CustomerCode { get; set; }                    // CustomerCode: Mã khách hàng
    public string? CustomerName { get; set; }                    // CustomerName: Tên khách hàng
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public string? ACId { get; set; }                            // ACId: Id tài khoản iNOS
    public string? ACAvatar { get; set; }                        // ACAvatar: Ảnh đại diện iNOS
    public string? ACEmail { get; set; }                         // ACEmail: Email iNOS
    public string? ACLanguage { get; set; }                      // ACLanguage: Ngôn ngữ
    public string? ACName { get; set; }                          // ACName: Tên hiển thị iNOS
    public string? ACPhone { get; set; }                         // ACPhone: SĐT iNOS
    public string? ACTimeZone { get; set; }                      // ACTimeZone: Múi giờ
    public DateTime? LastLoginAt { get; set; }                   // LastLoginAt: Thời điểm đăng nhập cuối
    public string? LastLoginIp { get; set; }                     // LastLoginIp: IP đăng nhập cuối
    public int FailedLoginCount { get; set; }                    // FailedLoginCount: Số lần nhập sai mật khẩu
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    [NotMapped, JsonIgnore] public string? Email { get => EMail; set => EMail = value; }
    [NotMapped, JsonIgnore] public string? NetworkId { get => NetworkID; set => NetworkID = value; }
    [NotMapped, JsonIgnore] public string? FlagDlAdmin { get => FlagDLAdmin; set => FlagDLAdmin = value; }
    [NotMapped, JsonIgnore] public string? FlagNntAdmin { get => FlagNNTAdmin; set => FlagNNTAdmin = value; }
    [NotMapped, JsonIgnore] public string? AcId { get => ACId; set => ACId = value; }
    [NotMapped, JsonIgnore] public string? AcAvatar { get => ACAvatar; set => ACAvatar = value; }
    [NotMapped, JsonIgnore] public string? AcEmail { get => ACEmail; set => ACEmail = value; }
    [NotMapped, JsonIgnore] public string? AcLanguage { get => ACLanguage; set => ACLanguage = value; }
    [NotMapped, JsonIgnore] public string? AcName { get => ACName; set => ACName = value; }
    [NotMapped, JsonIgnore] public string? AcPhone { get => ACPhone; set => ACPhone = value; }
    [NotMapped, JsonIgnore] public string? AcTimeZone { get => ACTimeZone; set => ACTimeZone = value; }
}

/// <summary>
/// Đơn vị / Doanh nghiệp đăng ký — port 1:1 <c>Mst_NNT</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_NNT.cs, Account/Create.cshtml &amp; Register/CreateNetwork*.cshtml).
/// </summary>
public class MstNnt : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID nội bộ
    public string Mst { get; set; } = "";                        // MST: Mã số thuế / Mã tổ chức
    public string? OrgIdRef { get; set; }                        // OrgID: Mã OrgID trên iNOS
    public string NntFullName { get; set; } = "";                // NNTFullName: Tên tổ chức / doanh nghiệp
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string? MstParent { get; set; }                       // MSTParent: Đơn vị trực thuộc
    public string? MstBuCode { get; set; }                       // MSTBUCode: Mã BU
    public string? MstBuPattern { get; set; }                    // MSTBUPattern: Pattern phân cấp
    public string? MstLevel { get; set; }                        // MSTLevel: Cấp đơn vị
    public string? ProvinceCode { get; set; }                    // ProvinceCode: Tỉnh / Thành phố
    public string? DistrictCode { get; set; }                    // DistrictCode: Quận / Huyện
    public string? DlCode { get; set; }                          // DLCode: Mã đại lý giới thiệu
    public string? NntAddress { get; set; }                      // NNTAddress: Địa chỉ
    public string? NntMobile { get; set; }                       // NNTMobile: Số điện thoại di động
    public string? NntPhone { get; set; }                        // NNTPhone: Số điện thoại cố định
    public string? NntFax { get; set; }                          // NNTFax: Số Fax
    public string? PresentBy { get; set; }                       // PresentBy: Người đại diện
    public string? BusinessRegNo { get; set; }                   // BusinessRegNo: Giấy phép kinh doanh
    public string? NntPosition { get; set; }                     // NNTPosition: Chức vụ người đại diện
    public string? PresentIdNo { get; set; }                     // PresentIDNo: Số giấy tờ tùy thân
    public string? PresentIdType { get; set; }                   // PresentIDType: Loại giấy tờ
    public string? GovTaxId { get; set; }                        // GovTaxID: Chi cục thuế quản lý
    public string? ContactName { get; set; }                     // ContactName: Người liên hệ
    public string? ContactPhone { get; set; }                    // ContactPhone: Điện thoại liên hệ
    public string? ContactEmail { get; set; }                    // ContactEmail: Email liên hệ
    public string? Website { get; set; }                         // Website: Trang web
    public string? CaNumber { get; set; }                        // CANumber: Số chứng thư số
    public string? CaOrg { get; set; }                           // CAOrg: Tổ chức cấp CTS
    public DateTime? CaEffStart { get; set; }                    // CAEffDTimeUTCStart: Hiệu lực từ
    public DateTime? CaEffEnd { get; set; }                      // CAEffDTimeUTCEnd: Hiệu lực đến
    public string? PackageCode { get; set; }                     // PackageCode: Mã gói giải pháp
    public DateTime CreatedDate { get; set; } = DateTime.Now;    // CreatedDate: Ngày đăng ký
    public string? CreateBy { get; set; }                        // CreateBy: Người tạo
    public string? AccNo { get; set; }                           // AccNo: Số tài khoản ngân hàng
    public string? AccHolder { get; set; }                       // AccHolder: Chủ tài khoản
    public string? BankName { get; set; }                        // BankName: Tên ngân hàng
    public string? BizType { get; set; }                         // BizType: Loại hình tổ chức
    public string? BizFieldCode { get; set; }                    // BizFieldCode: Lĩnh vực hoạt động
    public string? BizSizeCode { get; set; }                     // BizSizeCode: Quy mô tổ chức
    public string? DealerType { get; set; }                      // DealerType: NPP / NCC
    public string? RegisterStatus { get; set; } = "PENDING";     // RegisterStatus: Trạng thái đăng ký
    public string? TctStatus { get; set; } = "1";                // TCTStatus: Trạng thái TCT
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public string? Remark { get; set; }                          // Remark: Ghi chú
    public string? DepartmentCode { get; set; }                  // DepartmentCode: Mã bộ phận
    public string? DepartmentName { get; set; }                  // DepartmentName: Tên bộ phận
    public string? AreaCode { get; set; }                        // AreaCode: Mã khu vực
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Gói giải pháp dịch vụ iNOS — port 1:1 <c>OS_Inos_Package</c>
/// (idn.Skycic.Inventory.Common/Models/OS_Inos_Package.cs &amp; Register/BuyPackage.cshtml).
/// </summary>
public class OsInosPackage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID nội bộ
    public string PackageCode { get; set; } = "";                // Id: Mã gói giải pháp
    public string Name { get; set; } = "";                       // Name: Tên gói
    public string? LicenseType { get; set; }                     // LicenseType: Loại bản quyền
    public string? Subscription { get; set; }                    // Subscription: Chu kỳ gói
    public decimal Price { get; set; }                           // Price: Đơn giá (VND)
    public string? ImageUrl { get; set; }                        // ImageUrl: Ảnh minh họa
    public string? IntroUrl { get; set; }                        // IntroUrl: Link giới thiệu
    public string? Description { get; set; }                     // Description: Mô tả ngắn
    public string? Detail { get; set; }                          // Detail: Chi tiết tính năng
    public bool FlagActive { get; set; } = true;                 // FlagActive: Cờ hiệu lực
    public bool IsDiscountable { get; set; } = true;             // IsDiscountable: Được áp dụng mã giảm giá
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                         // LogLUBy
}

/// <summary>
/// Mã giảm giá gói giải pháp — port 1:1 <c>Inos_DiscountCode</c>
/// (idn.Skycic.Inventory.Common/Models/Inos_DiscountCode.cs &amp; RegisterController.cs).
/// </summary>
public class InosDiscountCode : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID nội bộ
    public string Code { get; set; } = "";                       // Code: Mã giảm giá
    public string? DealerCode { get; set; }                      // DLCode: Mã đại lý áp dụng (tùy chọn)
    public int RemainQty { get; set; }                           // RemainQty: Số lượt sử dụng còn lại
    public string DiscountType { get; set; } = "Dispose";        // DiscountType: Dispose (tiền) / Percent (%)
    public decimal DiscountAmount { get; set; }                  // DiscountAmount: Giá trị giảm
    public string? Description { get; set; }                     // Description: Mô tả chương trình
    public bool Enabled { get; set; } = true;                    // Enabled: Cờ kích hoạt
    public DateTime EffectDateFrom { get; set; }                 // EffectDateFrom: Ngày bắt đầu hiệu lực
    public DateTime EffectDateTo { get; set; }                   // EffectDateTo: Ngày hết hạn hiệu lực
}

/// <summary>
/// Đơn hàng mua gói / tạo Network — port 1:1 <c>Inos_LicOrder</c>
/// (idn.Skycic.Inventory.Common/Models/Inos_LicOrder.cs &amp; Register/*.cshtml).
/// </summary>
public class InosLicOrder : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID nội bộ
    public string OrderCode { get; set; } = "";                  // Id: Mã đơn hàng iNOS
    public string? OrgIdRef { get; set; }                        // OrgId: Mã OrgID mục tiêu
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng tạo/gắn
    public bool CreateOrg { get; set; } = true;                  // CreateNetwork (true) vs CreateNetworkNoCreateOrg (false)
    public string? InosNetwork { get; set; }                     // InosNetwork: Mã mạng có sẵn (khi CreateOrg = false)
    public string? DiscountCode { get; set; }                    // DiscountCode: Mã giảm giá áp dụng
    public decimal DiscountAmount { get; set; }                  // Số tiền được giảm
    public decimal TotalCost { get; set; }                       // TotalCost: Tổng tiền thanh toán
    public string? PaymentCode { get; set; }                     // PaymentCode: Mã giao dịch thanh toán
    public string PaymentMethod { get; set; } = "VNPAY";         // Hình thức: VNPAY / CASH / BANK
    public string? PaymentStatusDesc { get; set; }               // PaymentStatusDesc: Mô tả trạng thái thanh toán
    public string Status { get; set; } = "PENDING";              // Status: PENDING / APPROVED / CANCELLED
    public DateTime CreateDTime { get; set; } = DateTime.Now;    // CreateDTime: Thời gian tạo đơn
    public DateTime? ApproveDTime { get; set; }                  // ApproveDTime: Thời gian duyệt thanh toán
    public string? CreateUserId { get; set; }                    // CreateUserId: Người tạo đơn
    public string? Remark { get; set; }                          // Remark: Diễn giải đơn hàng

    public List<InosLicOrderDetail> Details { get; set; } = [];
}

/// <summary>
/// Chi tiết dòng gói trong đơn hàng — port 1:1 <c>Inos_LicOrderDetail</c>.
/// </summary>
public class InosLicOrderDetail : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID nội bộ
    public int LicOrderId { get; set; }                          // FK InosLicOrder
    public string? LicId { get; set; }                           // LicId: Mã license
    public string PackageId { get; set; } = "";                  // PackageId: Mã gói giải pháp
    public string? PackageName { get; set; }                     // Tên gói giải pháp
    public int Qty { get; set; } = 1;                            // Qty: Số lượng
    public decimal UnitPrice { get; set; }                       // Đơn giá tại thời điểm đặt
    public string OrderType { get; set; } = "NEW";               // OrderType: NEW / BUY / RENEW

    public InosLicOrder LicOrder { get; set; } = null!;
}

/// <summary>
/// Nhóm kinh doanh / Chi nhánh (CN) — port 1:1 <c>Mst_BusinessGroup</c>
/// (idn.Skycic.Inventory.Common/Models/Veloca/Mst_BusinessGroup.cs &amp; ShowPopupInvF_Inventory*_UpdBusinessGroupCode.cshtml).
/// </summary>
public class MstBusinessGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string BusinessType { get; set; } = "DV";             // BusinessType: Loại kinh doanh (DV = Dịch vụ)
    public string BusinessGroupCode { get; set; } = "";          // BusinessGroupCode: Mã nhóm kinh doanh / CN
    public string BusinessGroupName { get; set; } = "";          // BusinessGroupName: Tên nhóm kinh doanh / CN
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public string? CodeGuid { get; set; }                        // CodeGuid: Mã GUID đồng bộ
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Phiếu nhập kho thành phẩm — port 1:1 <c>InvF_InventoryInFG</c>
/// (idn.Skycic.Inventory.Common/Models/InvF_InventoryInFG.cs &amp; InvF_InventoryInFG/Detail.cshtml).
/// </summary>
public class InvInFg : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public string Code { get; set; } = "";                       // IF_InvInFGNo: Số phiếu nhập kho thành phẩm
    public string? FormInType { get; set; } = "KHONG_MAVACH";    // FormInType: Hình thức nhập (MAVACH / KHONG_MAVACH)
    public string? InvInType { get; set; } = "NHAP_TP";          // InvInType: Loại nhập kho thành phẩm
    public string? DlCode { get; set; }                          // DLCode: Mã đơn vị / đại lý
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public string? InvCode { get; set; }                         // InvCode: Mã kho nhập
    public int? WarehouseId { get; set; }                        // FK Warehouse
    public string? PmType { get; set; }                          // PMType: Nhóm sản phẩm
    public DateTime CreatedAt { get; set; } = DateTime.Now;      // CreateDTimeUTC: Ngày tạo phiếu
    public string CreatedBy { get; set; } = "";                  // CreateBy: Người tạo phiếu
    public DateTime? UpdatedAt { get; set; }                     // LUDTimeUTC: Thời gian cập nhật cuối
    public string? UpdatedBy { get; set; }                       // LUBy: Người cập nhật cuối
    public DateTime? ApprovedAt { get; set; }                    // ApprDTimeUTC: Thời gian duyệt
    public string? ApprovedBy { get; set; }                      // ApprBy: Người duyệt
    public InvFormStatus Status { get; set; } = InvFormStatus.Pending; // IF_InvInFGStatus: PENDING / APPROVE / CANCEL
    public string? Remark { get; set; }                          // Remark: Diễn giải phiếu nhập thành phẩm
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm log cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người log cuối

    public Warehouse? Warehouse { get; set; }
    public List<InvInFgLine> Lines { get; set; } = [];
    public List<InvInFgSerial> Serials { get; set; } = [];

    public decimal TotalQty => Lines.Sum(l => l.Qty);
    public string SkycicStatus => Status switch
    {
        InvFormStatus.Approve => "APPROVE",
        InvFormStatus.Cancel => "CANCEL",
        InvFormStatus.Finish => "FINISH",
        _ => "PENDING"
    };
}

/// <summary>
/// Chi tiết sản phẩm phiếu nhập kho thành phẩm — port 1:1 <c>InvF_InventoryInFGDtl</c>.
/// </summary>
public class InvInFgLine : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int InFgId { get; set; }                              // FK InvInFg
    public int? ProductId { get; set; }                          // FK Product
    public string PartCode { get; set; } = "";                   // PartCode: Mã sản phẩm
    public string? PartName { get; set; }                        // Tên sản phẩm
    public decimal Qty { get; set; }                             // Qty: Số lượng nhập
    public DateTime? ProductionDate { get; set; }                // ProductionDate: Ngày sản xuất
    public string? StatusDtl { get; set; } = "PENDING";          // IF_InvInFGStatusDtl: Trạng thái dòng
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                         // LogLUBy

    public InvInFg InFg { get; set; } = null!;
    public Product? Product { get; set; }
}

/// <summary>
/// Serial sản phẩm phiếu nhập kho thành phẩm — port 1:1 <c>InvF_InventoryInFGInstSerial</c>.
/// </summary>
public class InvInFgSerial : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức
    public int InFgId { get; set; }                              // FK InvInFg
    public int? ProductId { get; set; }                          // FK Product
    public string PartCode { get; set; } = "";                   // PartCode: Mã sản phẩm
    public string SerialNo { get; set; } = "";                   // SerialNo: Số Serial
    public string? Status { get; set; } = "PENDING";             // IF_InvInFGISStatus: Trạng thái serial
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC
    public string? LogLuBy { get; set; }                         // LogLUBy

    public InvInFg InFg { get; set; } = null!;
    public Product? Product { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 8 ENTITIES — PORT 1:1 2020.3.SKYCIC.INVENTORY
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Cơ quan thuế / Chi cục thuế — port 1:1 <c>Mst_GovTaxID</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_GovTaxID.cs, LoadMst_GovTaxID.cshtml &amp; LoadMst_GovTaxIDInSolution.cshtml).
/// </summary>
public class MstGovTaxId : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string GovTaxId { get; set; } = "";                   // GovTaxID: Mã cơ quan thuế
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string? GovTaxIdParent { get; set; }                  // GovTaxIDParent: Mã CQT cấp trên
    public string? GovTaxIdBuCode { get; set; }                  // GovTaxIDBUCode: Mã BU cơ quan thuế
    public string? GovTaxIdBuPattern { get; set; }               // GovTaxIDBUPattern: Pattern phân cấp CQT
    public string? ProvinceCode { get; set; }                    // ProvinceCode: Mã tỉnh / thành phố
    public string? DistrictCode { get; set; }                    // DistrictCode: Mã quận / huyện
    public string? GovTaxIdLevel { get; set; }                   // GovTaxIDLevel: Cấp cơ quan thuế
    public string GovTaxName { get; set; } = "";                 // GovTaxName: Tên cơ quan thuế
    public string? Level { get; set; }                           // Level: Cấp hành chính
    public string? Address { get; set; }                         // Address: Địa chỉ cơ quan thuế
    public string? ContactEmail { get; set; }                    // ContactEmail: Email liên hệ
    public string? ContactPhone { get; set; }                    // ContactPhone: Điện thoại liên hệ
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Danh mục Tỉnh / Thành phố — port 1:1 <c>Mst_Province</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_Province.cs &amp; LoadData/LoadMst_Province.cshtml).
/// </summary>
public class MstProvince : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string ProvinceCode { get; set; } = "";               // ProvinceCode: Mã tỉnh / thành phố
    public string ProvinceName { get; set; } = "";               // ProvinceName: Tên tỉnh / thành phố
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    [NotMapped, JsonIgnore] public DateTime? LogLUDTimeUTC { get => LogLuAt; set => LogLuAt = value; }
    [NotMapped, JsonIgnore] public string? LogLUBy { get => LogLuBy; set => LogLuBy = value; }
}

/// <summary>
/// Danh mục Quận / Huyện — port 1:1 <c>Mst_District</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_District.cs, phục vụ ràng buộc FK Tỉnh/Huyện cho Mst_Ward).
/// </summary>
public class MstDistrict : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string DistrictCode { get; set; } = "";               // DistrictCode: Mã quận / huyện
    public string ProvinceCode { get; set; } = "";               // ProvinceCode: Mã tỉnh / thành phố (FK)
    public string DistrictName { get; set; } = "";               // DistrictName: Tên quận / huyện
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    [NotMapped, JsonIgnore] public DateTime? LogLUDTimeUTC { get => LogLuAt; set => LogLuAt = value; }
    [NotMapped, JsonIgnore] public string? LogLUBy { get => LogLuBy; set => LogLuBy = value; }
}

/// <summary>
/// Danh mục Phường / Xã — port 1:1 <c>Mst_Ward</c>
/// (idn.Skycic.Inventory.Common/Models/CustomerCentrer/Mst_Ward.cs &amp; LoadData/LoadMst_Ward.cshtml).
/// </summary>
public class MstWard : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string WardCode { get; set; } = "";                   // WardCode: Mã phường / xã
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string ProvinceCode { get; set; } = "";               // ProvinceCode: Mã tỉnh / thành phố (FK)
    public string DistrictCode { get; set; } = "";               // DistrictCode: Mã quận / huyện (FK)
    public string WardName { get; set; } = "";                   // WardName: Tên phường / xã
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Nhóm người dùng hệ thống — port 1:1 <c>Sys_Group</c>
/// (idn.Skycic.Inventory.Common/Models/Sys_Group.cs).
/// </summary>
public class SysGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string GroupCode { get; set; } = "";                  // GroupCode: Mã nhóm người dùng
    public string GroupName { get; set; } = "";                  // GroupName: Tên nhóm người dùng
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Đối tượng phân quyền (Menu / Button / Function) — port 1:1 <c>Sys_Object</c>
/// (idn.Skycic.Inventory.Common/Models/Sys_Object.cs &amp; Sys_Group/GetSysObject.cshtml).
/// </summary>
public class SysObject : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string ObjectCode { get; set; } = "";                 // ObjectCode: Mã module / nút / chức năng
    public string ObjectName { get; set; } = "";                 // ObjectName: Mô tả đối tượng
    public string? ServiceCode { get; set; }                     // ServiceCode: Mã dịch vụ
    public string ObjectType { get; set; } = "MENU";             // ObjectType: MENU / BUTTON / FUNC
    public bool FlagExecModal { get; set; }                      // FlagExecModal: Cờ thực thi qua modal
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hoạt động
    public string? ParentMenuCode { get; set; }                  // Mã MENU cha (nếu là FUNC) phục vụ recompute MENU+BUTTON+FUNC
    public string? FunctionCodesCsv { get; set; }                // Danh sách FUNC đi kèm khi gán MENU (SysObjectSetting)
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Quyền truy cập module của nhóm người dùng — port 1:1 <c>Sys_Access</c>
/// (idn.Skycic.Inventory.Common/Models/Sys_Access.cs &amp; Sys_Group/GetSysObject.cshtml).
/// </summary>
public class SysAccess : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string GroupCode { get; set; } = "";                  // GroupCode: Mã nhóm người dùng
    public string ObjectCode { get; set; } = "";                 // ObjectCode: Mã đối tượng (MENU / BUTTON / FUNC)
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Phân nhóm người dùng — port 1:1 <c>Sys_UserInGroup</c>
/// (idn.Skycic.Inventory.Common/Models/Sys_UserInGroup.cs &amp; Sys_Group/GetSysUser.cshtml).
/// </summary>
public class SysUserInGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string GroupCode { get; set; } = "";                  // GroupCode: Mã nhóm người dùng
    public string UserCode { get; set; } = "";                   // UserCode: Mã người dùng
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Phân quyền kho cho người dùng — port 1:1 <c>Mst_UserMapInventory</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_UserMapInventory.cs &amp; Mst_UserMapInventory/GetUserMapInventory.cshtml).
/// </summary>
public class MstUserMapInventory : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID nội bộ
    public string? OrgIdRef { get; set; }                        // OrgID: Mã OrgID trên Skycic
    public string UserCode { get; set; } = "";                   // UserCode: Mã người dùng
    public string InvCode { get; set; } = "";                    // InvCode: Mã kho (Warehouse.Code)
    public string? Remark { get; set; }                          // Remark: Ghi chú phân quyền
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

// ═══════════════════════════════════════════════════════════════════════════
// WAVE 9 ENTITIES — PORT 1:1 2020.3.SKYCIC.INVENTORY
// ═══════════════════════════════════════════════════════════════════════════

/// <summary>
/// Loại khách hàng — port 1:1 <c>Mst_CustomerType</c>
/// (idn.Skycic.Inventory.Common/Models/CustomerCentrer/Mst_CustomerType.cs &amp; MainInformation.cshtml).
/// </summary>
public class MstCustomerType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string CustomerType { get; set; } = "";               // CustomerType: Mã loại KH (CANHAN / TOCHUC)
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string CustomerTypeName { get; set; } = "";           // CustomerTypeName: Tên loại khách hàng
    public string? CustomerTypeDesc { get; set; }                // CustomerTypeDesc: Mô tả loại khách hàng
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hiệu lực
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Loại giấy tờ tùy thân — port 1:1 <c>Mst_GovIDType</c>
/// (idn.Skycic.Inventory.Common/Models/Mst_GovIDType.cs &amp; MainInformation.cshtml).
/// </summary>
public class MstGovIdType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string GovIdType { get; set; } = "";                  // GovIDType: Mã loại giấy tờ (CCCD / CMND / HC / GPKD)
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string GovIdTypeName { get; set; } = "";              // GovIDTypeName: Tên loại giấy tờ
    public string? Remark { get; set; }                          // Remark: Ghi chú
    public bool FlagActive { get; set; } = true;                 // FlagActive: Trạng thái hiệu lực
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    [NotMapped, JsonIgnore] public string GovIDType { get => GovIdType; set => GovIdType = value; }
    [NotMapped, JsonIgnore] public string GovIDTypeName { get => GovIdTypeName; set => GovIdTypeName = value; }
    [NotMapped, JsonIgnore] public DateTime? LogLUDTimeUTC { get => LogLuAt; set => LogLuAt = value; }
    [NotMapped, JsonIgnore] public string? LogLUBy { get => LogLuBy; set => LogLuBy = value; }
}

/// <summary>
/// Khách hàng thuộc Khu vực — port 1:1 <c>Mst_CustomerInArea</c>
/// (idn.Skycic.Inventory.Common/Models/CustomerCentrer/Mst_CustomerInArea.cs &amp; MainInformation.cshtml).
/// </summary>
public class MstCustomerInArea : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string CustomerCodeSys { get; set; } = "";            // CustomerCodeSys: Mã hệ thống khách hàng
    public string AreaCode { get; set; } = "";                   // AreaCode: Mã khu vực
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối

    [NotMapped, JsonIgnore] public string? NetworkID { get => NetworkId; set => NetworkId = value; }
    [NotMapped, JsonIgnore] public DateTime? LogLUDTimeUTC { get => LogLuAt; set => LogLuAt = value; }
    [NotMapped, JsonIgnore] public string? LogLUBy { get => LogLuBy; set => LogLuBy = value; }
}

/// <summary>
/// Quản lý mã bí mật QR tem chống giả — port 1:1 <c>Inv_InventorySecret</c>
/// (idn.Skycic.Inventory.Common/Models/Inv_InventorySecret.cs &amp; Inv_InventorySecret/RecordCount.cshtml).
/// </summary>
public class InvInventorySecret : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string SerialNo { get; set; } = "";                   // SerialNo: Số serial tem bí mật
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string? Mst { get; set; }                             // MST: Mã số thuế đơn vị
    public string? OrgIdRef { get; set; }                        // OrgID: Mã OrgID Skycic
    public string? GenTimesNo { get; set; }                      // GenTimesNo: Mã đợt sinh số tem
    public string SecretNo { get; set; } = "";                   // SecretNo: Mã bí mật QR
    public string? QrSerialNo { get; set; }                      // QR_SerialNo: Chuỗi QR_SerialNo đầy đủ
    public bool FlagMap { get; set; }                            // FlagMap: Cờ đã map sản phẩm
    public bool FlagUsed { get; set; }                           // FlagUsed: Cờ đã sử dụng / xuất file
    public string? Remark { get; set; }                          // Remark: Ghi chú
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

// ── Wave 10 Entities (Mst_SSCCType, Product_CustomField) ──

/// <summary>
/// Danh mục loại mã SSCC hàng hóa — port 1:1 <c>Mst_SSCCType</c>
/// (idn.Skycic.Inventory.Common/Models/ProductCentrer/Mst_SSCCType.cs &amp; Mst_Product/ProductOtherInformation.cshtml).
/// </summary>
public class MstSsccType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string SsccType { get; set; } = "";                   // SSCCType: Mã loại SSCC
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string SsccTypeName { get; set; } = "";               // SSCCTypeName: Tên loại SSCC
    public bool FlagActive { get; set; } = true;                 // FlagActive: Cờ hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

/// <summary>
/// Định nghĩa trường động bổ sung sản phẩm — port 1:1 <c>Product_CustomField</c>
/// (idn.Skycic.Inventory.Common/Models/ProductCentrer/Product_CustomField.cs &amp; Mst_Product/ProductOtherInformation.cshtml).
/// </summary>
public class ProductCustomField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }                              // OrgID: Mã tổ chức nội bộ
    public string ProductCustomFieldCode { get; set; } = "";     // ProductCustomFieldCode: Mã trường mở rộng (CustomField1..5)
    public string? NetworkId { get; set; }                       // NetworkID: Mã mạng
    public string ProductCustomFieldName { get; set; } = "";     // ProductCustomFieldName: Tên hiển thị trường mở rộng
    public string DbPhysicalType { get; set; } = "TEXT";         // DBPhysicalType: Kiểu dữ liệu (TEXT/NUMBER/DATE/DATETIME/IMAGE)
    public bool FlagActive { get; set; } = true;                 // FlagActive: Cờ hoạt động
    public DateTime? LogLuAt { get; set; }                       // LogLUDTimeUTC: Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }                         // LogLUBy: Người cập nhật cuối
}

// ── Media Library Entity (CKFinder 1:1 Replacement) ──

/// <summary>
/// Tệp tài liệu, hình ảnh và chứng từ đính kèm kho — port 1:1 <c>CKFinder</c>
/// (<c>connector.aspx</c>, <c>standalone.aspx</c>, <c>popup.aspx</c>, <c>popups.aspx</c>).
/// Lưu trữ an toàn trên cả SQLite và Neon Postgres.
/// </summary>
public class WmsMediaFile : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }
    /// <summary>Mã tổ chức sở hữu dữ liệu (đa tenant).</summary>
    public Guid OrgId { get; set; }
    /// <summary>Thư mục phân loại tài liệu (VD: /ChungTuKho, /AnhPhuTung, /BienBanKiemKe, /HopDongNCC).</summary>
    public string Folder { get; set; } = "/ChungTuKho";
    /// <summary>Tên tệp tin gốc kèm phần mở rộng.</summary>
    public string FileName { get; set; } = "";
    /// <summary>Định dạng MIME của tệp tin (VD: image/png, application/pdf).</summary>
    public string ContentType { get; set; } = "application/octet-stream";
    /// <summary>Dung lượng tệp tin tính theo byte.</summary>
    public long SizeBytes { get; set; }
    /// <summary>Đường dẫn tải hoặc xem trước tệp tin.</summary>
    public string UrlPath { get; set; } = "";
    /// <summary>Nội dung tệp mã hóa Base64 (tùy chọn cho tệp tải lên trực tiếp).</summary>
    public string? ContentBase64 { get; set; }
    /// <summary>Loại đối tượng liên kết (StockDoc, MstProduct, InvAudit...).</summary>
    public string? RefEntity { get; set; }
    /// <summary>Mã chứng từ hoặc mã hàng hóa liên kết.</summary>
    public string? RefCode { get; set; }
    /// <summary>Mô tả hoặc ghi chú tài liệu.</summary>
    public string? Remark { get; set; }
    /// <summary>Cờ trạng thái hiệu lực.</summary>
    public bool FlagActive { get; set; } = true;
    /// <summary>Thời điểm tạo bản ghi.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    /// <summary>Người tải lên hoặc tạo bản ghi.</summary>
    public string? CreatedBy { get; set; }
    /// <summary>Thời điểm cập nhật log cuối.</summary>
    public DateTime? LogLuAt { get; set; }
    /// <summary>Người cập nhật log cuối.</summary>
    public string? LogLuBy { get; set; }
}
