namespace MiniWMS.Models;

/// <summary>Loại mẫu in chứng từ / tem nhãn kho (Mst_TempPrintType — Skycic.Inventory).</summary>
public class MstTempPrintType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string TempPrintType { get; set; } = "";
    public string TempPrintName { get; set; } = "";
    public string DefaultPaperSize { get; set; } = "A4";
    public string PlaceholdersCsv { get; set; } = "";
    public string? Description { get; set; }
    public bool FlagActive { get; set; } = true;
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>Mẫu in kho &amp; thiết kế biểu mẫu phiếu nhập/xuất/chuyển/tem thùng (InvF_TempPrint — Skycic.Inventory).</summary>
public class InvFTempPrint : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string IF_TempPrintNo { get; set; } = "";
    public string? NetworkID { get; set; }
    public string? OrgIDCode { get; set; }
    public string TempPrintType { get; set; } = "PHIEU_NHAP";
    public string IF_TempPrintName { get; set; } = "";
    public string PaperSize { get; set; } = "A4";
    public string Orientation { get; set; } = "PORTRAIT";
    public string? LogoFilePath { get; set; }
    public string? BackgroundFilePath { get; set; }
    public string TempPrintBody { get; set; } = "";
    public string PlaceholdersCsv { get; set; } = "{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{TotalQty}},{{TotalAmount}},{{LinesTable}},{{Note}}";
    public string? NNTName { get; set; }
    public string? NNTAddress { get; set; }
    public string? NNTPhone { get; set; }
    public string? NNTFax { get; set; }
    public string? NNTEmail { get; set; }
    public string? NNTWebsite { get; set; }
    public string? NNTBankName { get; set; }
    public string? NNTAccNo { get; set; }
    public string? WatermarkText { get; set; }
    public string? HeaderTitle { get; set; }
    public bool ShowLogo { get; set; } = true;
    public bool ShowQrBarcode { get; set; } = true;
    public bool ShowSignatures { get; set; } = true;
    public string? FooterNote { get; set; }
    public string? ColumnsJson { get; set; }
    public string? CustomBodyJson { get; set; }
    public bool IsDefault { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Remark { get; set; }
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>Danh mục Đại lý / Nhà phân phối (Mst_Dealer — Skycic.Inventory).</summary>
public class MstDealer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DLCode { get; set; } = "";
    public string? DLCodeParent { get; set; } = "ALL";
    public string? NetworkID { get; set; }
    public string? DLBUCode { get; set; }
    public string? DLBUPattern { get; set; }
    public int DLLevel { get; set; } = 1;
    public string? ProvinceCode { get; set; }
    public string DLName { get; set; } = "";
    public string DLType { get; set; } = "DEALER";
    public string? DLAddress { get; set; }
    public string? DLPresentBy { get; set; }
    public string? DLGovIDNumber { get; set; }
    public string? DLEmail { get; set; }
    public string? DLPhoneNo { get; set; }
    public string? Remark { get; set; }
    public bool FlagActive { get; set; } = true;
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>Phân hệ / Module chức năng hệ thống (Sys_Modules — Skycic.Inventory).</summary>
public class SysModule : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ModuleCode { get; set; } = "";
    public string? NetworkID { get; set; }
    public string SolutionCode { get; set; } = "SKYCIC.WMS";
    public string ModuleName { get; set; } = "";
    public string? Description { get; set; }
    public int QtyInvoice { get; set; }
    public decimal ValCapacity { get; set; }
    public bool FlagActive { get; set; } = true;
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>Nhóm mẫu hóa đơn điện tử đồng bộ xuất kho (Invoice_TempGroup — Skycic.Inventory).</summary>
public class InvoiceTempGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string InvoiceTGroupCode { get; set; } = "";
    public string MST { get; set; } = "";
    public string VATType { get; set; } = "10%";
    public string InvoiceTGroupName { get; set; } = "";
    public string? InvoiceTGroupBody { get; set; }
    public string? FilePathThumbnail { get; set; }
    public string? Spec_Prd_Type { get; set; }
    public string? TempPrintTypeRef { get; set; } = "PHIEU_XUAT";
    public string SyncStatus { get; set; } = "SYNCED";
    public int SyncedDocCount { get; set; }
    public DateTime? LastSyncedAtUtc { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Remark { get; set; }
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}
