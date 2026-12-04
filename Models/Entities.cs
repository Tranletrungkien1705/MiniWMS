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

/// <summary>Mặt hàng/vật tư. Cột lấy theo danh mục vật tư kho (Skycic.Inventory): nhóm, barcode, giá vốn/bán, tồn min/max.</summary>
public class Product : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Uom { get; set; } = "cái";
    public string? Category { get; set; }      // nhóm hàng
    public string? Barcode { get; set; }
    public decimal CostPrice { get; set; }     // giá vốn (để định giá tồn)
    public decimal SalePrice { get; set; }     // giá bán
    public int MinStock { get; set; }          // tồn tối thiểu (cảnh báo)
    public int MaxStock { get; set; }          // tồn tối đa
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
