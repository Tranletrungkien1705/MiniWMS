using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration và Seed cho InvF_TempPrint, Mst_TempPrintType, Mst_Dealer, Sys_Modules và Invoice_TempGroup.
/// Mọi DDL SQLite và PostgreSQL chạy thuần qua ADO.NET DbCommand (không dùng ExecuteSqlRawAsync).
/// </summary>
public static class WmsClosingSeeder
{
    private static async Task ExecDdlAsync(AppDbContext db, IEnumerable<string> statements)
    {
        var conn = db.Database.GetDbConnection();
        var needClose = conn.State != ConnectionState.Open;
        if (needClose) await conn.OpenAsync();
        try
        {
            foreach (var sql in statements)
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                try { await cmd.ExecuteNonQueryAsync(); }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("WmsClosing DDL skipped: {0}", ex.Message);
                }
            }
        }
        finally
        {
            if (needClose) await conn.CloseAsync();
        }
    }

    private static async Task EnsureTablesAsync(AppDbContext db)
    {
        var def = TenantContext.DefaultOrgId;
        if (db.Database.IsNpgsql())
        {
            const string S = "miniwms";
            await ExecDdlAsync(db,
            [
                $"CREATE TABLE IF NOT EXISTS {S}.\"MstTempPrintTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"TempPrintType\" text NOT NULL DEFAULT '', \"TempPrintName\" text NOT NULL DEFAULT '', \"DefaultPaperSize\" text NOT NULL DEFAULT 'A4', \"PlaceholdersCsv\" text NOT NULL DEFAULT '', \"Description\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstTempPrintTypes_OrgId_TempPrintType\" ON {S}.\"MstTempPrintTypes\" (\"OrgId\", \"TempPrintType\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"InvFTempPrints\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"IF_TempPrintNo\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"OrgIDCode\" text, \"TempPrintType\" text NOT NULL DEFAULT 'PHIEU_NHAP', \"IF_TempPrintName\" text NOT NULL DEFAULT '', \"PaperSize\" text NOT NULL DEFAULT 'A4', \"Orientation\" text NOT NULL DEFAULT 'PORTRAIT', \"LogoFilePath\" text, \"BackgroundFilePath\" text, \"TempPrintBody\" text NOT NULL DEFAULT '', \"PlaceholdersCsv\" text NOT NULL DEFAULT '', \"NNTName\" text, \"NNTAddress\" text, \"NNTPhone\" text, \"NNTFax\" text, \"NNTEmail\" text, \"NNTWebsite\" text, \"NNTBankName\" text, \"NNTAccNo\" text, \"WatermarkText\" text, \"HeaderTitle\" text, \"ShowLogo\" boolean NOT NULL DEFAULT true, \"ShowQrBarcode\" boolean NOT NULL DEFAULT true, \"ShowSignatures\" boolean NOT NULL DEFAULT true, \"FooterNote\" text, \"ColumnsJson\" text, \"CustomBodyJson\" text, \"IsDefault\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"HeaderTitle\" text",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"ShowLogo\" boolean NOT NULL DEFAULT true",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"ShowQrBarcode\" boolean NOT NULL DEFAULT true",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"ShowSignatures\" boolean NOT NULL DEFAULT true",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"FooterNote\" text",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"ColumnsJson\" text",
                $"ALTER TABLE {S}.\"InvFTempPrints\" ADD COLUMN IF NOT EXISTS \"CustomBodyJson\" text",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvFTempPrints_OrgId_IF_TempPrintNo\" ON {S}.\"InvFTempPrints\" (\"OrgId\", \"IF_TempPrintNo\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"MstDealers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DLCode\" text NOT NULL DEFAULT '', \"DLCodeParent\" text, \"NetworkID\" text, \"DLBUCode\" text, \"DLBUPattern\" text, \"DLLevel\" integer NOT NULL DEFAULT 1, \"ProvinceCode\" text, \"DLName\" text NOT NULL DEFAULT '', \"DLType\" text NOT NULL DEFAULT 'DEALER', \"DLAddress\" text, \"DLPresentBy\" text, \"DLGovIDNumber\" text, \"DLEmail\" text, \"DLPhoneNo\" text, \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDealers_OrgId_DLCode\" ON {S}.\"MstDealers\" (\"OrgId\", \"DLCode\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"SysModules\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ModuleCode\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"SolutionCode\" text NOT NULL DEFAULT 'VINACORE.WMS', \"ModuleName\" text NOT NULL DEFAULT '', \"Description\" text, \"QtyInvoice\" integer NOT NULL DEFAULT 0, \"ValCapacity\" numeric(18,2) NOT NULL DEFAULT 0, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysModules_OrgId_ModuleCode\" ON {S}.\"SysModules\" (\"OrgId\", \"ModuleCode\")",
                $"CREATE TABLE IF NOT EXISTS {S}.\"InvoiceTempGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InvoiceTGroupCode\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"VATType\" text NOT NULL DEFAULT '10%', \"InvoiceTGroupName\" text NOT NULL DEFAULT '', \"InvoiceTGroupBody\" text, \"FilePathThumbnail\" text, \"Spec_Prd_Type\" text, \"TempPrintTypeRef\" text, \"SyncStatus\" text NOT NULL DEFAULT 'SYNCED', \"SyncedDocCount\" integer NOT NULL DEFAULT 0, \"LastSyncedAtUtc\" timestamp, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceTempGroups_OrgId_InvoiceTGroupCode\" ON {S}.\"InvoiceTempGroups\" (\"OrgId\", \"InvoiceTGroupCode\")"
            ]);
            return;
        }

        await ExecDdlAsync(db,
        [
            @"CREATE TABLE IF NOT EXISTS ""MstTempPrintTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TempPrintType"" TEXT NOT NULL DEFAULT '',
                ""TempPrintName"" TEXT NOT NULL DEFAULT '',
                ""DefaultPaperSize"" TEXT NOT NULL DEFAULT 'A4',
                ""PlaceholdersCsv"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstTempPrintTypes_OrgId_TempPrintType"" ON ""MstTempPrintTypes"" (""OrgId"", ""TempPrintType"")",
            @"CREATE TABLE IF NOT EXISTS ""InvFTempPrints"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""IF_TempPrintNo"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""OrgIDCode"" TEXT NULL,
                ""TempPrintType"" TEXT NOT NULL DEFAULT 'PHIEU_NHAP',
                ""IF_TempPrintName"" TEXT NOT NULL DEFAULT '',
                ""PaperSize"" TEXT NOT NULL DEFAULT 'A4',
                ""Orientation"" TEXT NOT NULL DEFAULT 'PORTRAIT',
                ""LogoFilePath"" TEXT NULL,
                ""BackgroundFilePath"" TEXT NULL,
                ""TempPrintBody"" TEXT NOT NULL DEFAULT '',
                ""PlaceholdersCsv"" TEXT NOT NULL DEFAULT '',
                ""NNTName"" TEXT NULL,
                ""NNTAddress"" TEXT NULL,
                ""NNTPhone"" TEXT NULL,
                ""NNTFax"" TEXT NULL,
                ""NNTEmail"" TEXT NULL,
                ""NNTWebsite"" TEXT NULL,
                ""NNTBankName"" TEXT NULL,
                ""NNTAccNo"" TEXT NULL,
                ""WatermarkText"" TEXT NULL,
                ""HeaderTitle"" TEXT NULL,
                ""ShowLogo"" INTEGER NOT NULL DEFAULT 1,
                ""ShowQrBarcode"" INTEGER NOT NULL DEFAULT 1,
                ""ShowSignatures"" INTEGER NOT NULL DEFAULT 1,
                ""FooterNote"" TEXT NULL,
                ""ColumnsJson"" TEXT NULL,
                ""CustomBodyJson"" TEXT NULL,
                ""IsDefault"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""HeaderTitle"" TEXT NULL",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""ShowLogo"" INTEGER NOT NULL DEFAULT 1",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""ShowQrBarcode"" INTEGER NOT NULL DEFAULT 1",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""ShowSignatures"" INTEGER NOT NULL DEFAULT 1",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""FooterNote"" TEXT NULL",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""ColumnsJson"" TEXT NULL",
            @"ALTER TABLE ""InvFTempPrints"" ADD COLUMN ""CustomBodyJson"" TEXT NULL",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvFTempPrints_OrgId_IF_TempPrintNo"" ON ""InvFTempPrints"" (""OrgId"", ""IF_TempPrintNo"")",
            @"CREATE TABLE IF NOT EXISTS ""MstDealers"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DLCode"" TEXT NOT NULL DEFAULT '',
                ""DLCodeParent"" TEXT NULL,
                ""NetworkID"" TEXT NULL,
                ""DLBUCode"" TEXT NULL,
                ""DLBUPattern"" TEXT NULL,
                ""DLLevel"" INTEGER NOT NULL DEFAULT 1,
                ""ProvinceCode"" TEXT NULL,
                ""DLName"" TEXT NOT NULL DEFAULT '',
                ""DLType"" TEXT NOT NULL DEFAULT 'DEALER',
                ""DLAddress"" TEXT NULL,
                ""DLPresentBy"" TEXT NULL,
                ""DLGovIDNumber"" TEXT NULL,
                ""DLEmail"" TEXT NULL,
                ""DLPhoneNo"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealers_OrgId_DLCode"" ON ""MstDealers"" (""OrgId"", ""DLCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysModules"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ModuleCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""SolutionCode"" TEXT NOT NULL DEFAULT 'VINACORE.WMS',
                ""ModuleName"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""QtyInvoice"" INTEGER NOT NULL DEFAULT 0,
                ""ValCapacity"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysModules_OrgId_ModuleCode"" ON ""SysModules"" (""OrgId"", ""ModuleCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceTempGroups"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceTGroupCode"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""VATType"" TEXT NOT NULL DEFAULT '10%',
                ""InvoiceTGroupName"" TEXT NOT NULL DEFAULT '',
                ""InvoiceTGroupBody"" TEXT NULL,
                ""FilePathThumbnail"" TEXT NULL,
                ""Spec_Prd_Type"" TEXT NULL,
                ""TempPrintTypeRef"" TEXT NULL,
                ""SyncStatus"" TEXT NOT NULL DEFAULT 'SYNCED',
                ""SyncedDocCount"" INTEGER NOT NULL DEFAULT 0,
                ""LastSyncedAtUtc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTempGroups_OrgId_InvoiceTGroupCode"" ON ""InvoiceTempGroups"" (""OrgId"", ""InvoiceTGroupCode"")"
        ]);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await EnsureTablesAsync(db);
        var now = DateTime.UtcNow;

        if (!await db.MstTempPrintTypes.AnyAsync())
        {
            db.MstTempPrintTypes.AddRange(
                new MstTempPrintType
                {
                    TempPrintType = "PHIEU_NHAP",
                    TempPrintName = "Mẫu Phiếu Nhập Kho (01-VT)",
                    DefaultPaperSize = "A4",
                    PlaceholdersCsv = "{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{InvoiceNo}},{{TotalQty}},{{TotalAmount}},{{LinesTable}},{{Note}}",
                    Description = "Mẫu in phiếu nhập kho mua hàng, nhập thành phẩm theo Thông tư 133/200",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                },
                new MstTempPrintType
                {
                    TempPrintType = "PHIEU_XUAT",
                    TempPrintName = "Mẫu Phiếu Xuất Kho (02-VT)",
                    DefaultPaperSize = "A4",
                    PlaceholdersCsv = "{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{RefNo}},{{TotalQty}},{{TotalAmount}},{{LinesTable}},{{Note}}",
                    Description = "Mẫu in phiếu xuất kho bán hàng, xuất sửa chữa RO/SO và xuất giao đại lý",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                },
                new MstTempPrintType
                {
                    TempPrintType = "PHIEU_CHUYEN",
                    TempPrintName = "Mẫu Lệnh Điều Chuyển Nội Bộ",
                    DefaultPaperSize = "A4",
                    PlaceholdersCsv = "{{DocCode}},{{DocDate}},{{FromWarehouse}},{{ToWarehouse}},{{TotalQty}},{{TotalAmount}},{{LinesTable}},{{Note}}",
                    Description = "Mẫu phiếu chuyển kho giữa các chi nhánh và kho trung tâm",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                },
                new MstTempPrintType
                {
                    TempPrintType = "TEM_THUNG",
                    TempPrintName = "Mẫu Tem Thùng & Pallet QR (100x70mm)",
                    DefaultPaperSize = "A6",
                    PlaceholdersCsv = "{{DocCode}},{{WarehouseName}},{{ProductCode}},{{ProductName}},{{LotNo}},{{TotalQty}},{{QrPayload}}",
                    Description = "Tem dán kiện hàng, thùng carton và pallet khi putaway / đóng gói Wave",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                },
                new MstTempPrintType
                {
                    TempPrintType = "PHIEU_KIEM_KE",
                    TempPrintName = "Mẫu Biên Bản Kiểm Kê Kho",
                    DefaultPaperSize = "A4",
                    PlaceholdersCsv = "{{DocCode}},{{DocDate}},{{WarehouseName}},{{TotalQty}},{{VarianceSummary}},{{LinesTable}},{{Note}}",
                    Description = "Biên bản kiểm kê định kỳ, xác nhận chênh lệch tồn thực tế và tồn sổ sách",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                },
                new MstTempPrintType
                {
                    TempPrintType = "TRA_NCC",
                    TempPrintName = "Mẫu Phiếu Xuất Trả Nhà Cung Cấp",
                    DefaultPaperSize = "A4",
                    PlaceholdersCsv = "{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{RefNo}},{{TotalQty}},{{TotalAmount}},{{LinesTable}},{{Note}}",
                    Description = "Phiếu xuất trả hàng lỗi / không đạt KCS cho nhà cung cấp",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                },
                new MstTempPrintType
                {
                    TempPrintType = "TEM_BIN",
                    TempPrintName = "Mẫu Tem Vị Trí Bin / Kệ Hàng (100x50mm)",
                    DefaultPaperSize = "Label100x50",
                    PlaceholdersCsv = "{{WarehouseName}},{{BinCode}},{{ZoneCode}},{{AisleRack}},{{MaxCapacity}},{{QrPayload}}",
                    Description = "Tem mã vạch / QR dán trực tiếp lên kệ hàng, ô Bin phục vụ Putaway & Pick Wave",
                    FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
        else if (!await db.MstTempPrintTypes.AnyAsync(t => t.TempPrintType == "TEM_BIN"))
        {
            db.MstTempPrintTypes.Add(new MstTempPrintType
            {
                TempPrintType = "TEM_BIN",
                TempPrintName = "Mẫu Tem Vị Trí Bin / Kệ Hàng (100x50mm)",
                DefaultPaperSize = "Label100x50",
                PlaceholdersCsv = "{{WarehouseName}},{{BinCode}},{{ZoneCode}},{{AisleRack}},{{MaxCapacity}},{{QrPayload}}",
                Description = "Tem mã vạch / QR dán trực tiếp lên kệ hàng, ô Bin phục vụ Putaway & Pick Wave",
                FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.InvFTempPrints.AnyAsync())
        {
            db.InvFTempPrints.AddRange(
                new InvFTempPrint
                {
                    IF_TempPrintNo = "PN.A4.STD01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "PHIEU_NHAP",
                    IF_TempPrintName = "Phiếu Nhập Kho Chuẩn A4 (TT133/200)",
                    PaperSize = "A4",
                    Orientation = "PORTRAIT",
                    TempPrintBody = "ĐƠN VỊ: {{NNTName}} — ĐC: {{NNTAddress}}\nPHIẾU NHẬP KHO (Mẫu 01-VT)\nSố phiếu: {{DocCode}} | Ngày lập: {{DocDate}}\nKho nhập: {{WarehouseName}}\nNhà cung cấp: {{PartnerName}} | Hóa đơn: {{InvoiceNo}}\n{{LinesTable}}\nTổng số lượng: {{TotalQty}} | Tổng tiền thanh toán: {{TotalAmount}}\nDiễn giải: {{Note}}",
                    PlaceholdersCsv = "{{NNTName}},{{NNTAddress}},{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{InvoiceNo}},{{LinesTable}},{{TotalQty}},{{TotalAmount}},{{Note}}",
                    NNTName = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
                    NNTAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
                    NNTPhone = "024-3880-6688",
                    NNTFax = "024-3880-6689",
                    NNTEmail = "kho@skycic-wms.vn",
                    NNTWebsite = Environment.GetEnvironmentVariable("PUBLIC_BASE_URL")?.Trim() ?? "",
                    NNTBankName = "Vietcombank Chi nhánh Thăng Long",
                    NNTAccNo = "0451000288999",
                    WatermarkText = "BAN CHINH",
                    HeaderTitle = "PHIẾU NHẬP KHO (MẪU 01-VT)",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = true,
                    FooterNote = "Phiếu nhập kho theo Thông tư 133/200 • Lưu tại Bộ phận Kho & Kế toán • SkyCIC WMS Pro",
                    ColumnsJson = "[\"stt\",\"code\",\"name\",\"uom\",\"lotNo\",\"binCode\",\"qty\",\"unitPrice\",\"lineTotal\"]",
                    CustomBodyJson = "{\"docFormCode\":\"Mẫu số 01-VT\",\"showVatSummary\":true,\"signatureLeft\":\"Thủ kho nhập\",\"signatureRight\":\"Người giao hàng / Phụ trách\"}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Mẫu mặc định in phiếu nhập kho A4",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new InvFTempPrint
                {
                    IF_TempPrintNo = "PX.A4.STD01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "PHIEU_XUAT",
                    IF_TempPrintName = "Phiếu Xuất Kho Chuẩn A4 (TT133/200)",
                    PaperSize = "A4",
                    Orientation = "PORTRAIT",
                    TempPrintBody = "ĐƠN VỊ: {{NNTName}} — ĐT: {{NNTPhone}}\nPHIẾU XUẤT KHO (Mẫu 02-VT)\nSố phiếu: {{DocCode}} | Ngày xuất: {{DocDate}}\nKho xuất: {{WarehouseName}}\nKhách hàng / Đại lý: {{PartnerName}} | Tham chiếu SO/RO: {{RefNo}}\n{{LinesTable}}\nTổng số lượng xuất: {{TotalQty}} | Tổng giá trị: {{TotalAmount}}\nGhi chú giao nhận: {{Note}}",
                    PlaceholdersCsv = "{{NNTName}},{{NNTPhone}},{{DocCode}},{{DocDate}},{{WarehouseName}},{{PartnerName}},{{RefNo}},{{LinesTable}},{{TotalQty}},{{TotalAmount}},{{Note}}",
                    NNTName = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
                    NNTAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
                    NNTPhone = "024-3880-6688",
                    NNTEmail = "xuatkho@skycic-wms.vn",
                    NNTBankName = "Vietcombank Chi nhánh Thăng Long",
                    NNTAccNo = "0451000288999",
                    WatermarkText = "XUAT KHO",
                    HeaderTitle = "PHIẾU XUẤT KHO (MẪU 02-VT)",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = true,
                    FooterNote = "Phiếu xuất kho kiêm biên bản bàn giao hàng hóa • SkyCIC WMS Pro",
                    ColumnsJson = "[\"stt\",\"code\",\"name\",\"uom\",\"lotNo\",\"binCode\",\"qty\",\"unitPrice\",\"lineTotal\"]",
                    CustomBodyJson = "{\"docFormCode\":\"Mẫu số 02-VT\",\"showVatSummary\":true,\"signatureLeft\":\"Thủ kho xuất\",\"signatureRight\":\"Người nhận hàng / Khách hàng\"}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Mẫu mặc định in phiếu xuất kho A4",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new InvFTempPrint
                {
                    IF_TempPrintNo = "DC.A4.STD01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "PHIEU_CHUYEN",
                    IF_TempPrintName = "Lệnh Điều Chuyển Kho Nội Bộ A4",
                    PaperSize = "A4",
                    Orientation = "PORTRAIT",
                    TempPrintBody = "ĐƠN VỊ: {{NNTName}}\nPHIẾU ĐIỀU CHUYỂN KHO NỘI BỘ\nSố lệnh: {{DocCode}} | Ngày chuyển: {{DocDate}}\nTừ kho: {{FromWarehouse}} -> Đến kho: {{ToWarehouse}}\n{{LinesTable}}\nTổng SL luân chuyển: {{TotalQty}} | Giá trị: {{TotalAmount}}\nGhi chú: {{Note}}",
                    PlaceholdersCsv = "{{NNTName}},{{DocCode}},{{DocDate}},{{FromWarehouse}},{{ToWarehouse}},{{LinesTable}},{{TotalQty}},{{TotalAmount}},{{Note}}",
                    NNTName = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
                    NNTAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
                    NNTPhone = "024-3880-6688",
                    HeaderTitle = "LỆNH ĐIỀU CHUYỂN KHO NỘI BỘ",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = true,
                    FooterNote = "Chứng từ luân chuyển nội bộ giữa các kho chi nhánh • SkyCIC WMS Pro",
                    ColumnsJson = "[\"stt\",\"code\",\"name\",\"uom\",\"lotNo\",\"qty\",\"unitPrice\",\"lineTotal\"]",
                    CustomBodyJson = "{\"docFormCode\":\"Mẫu DCK-NB\",\"signatureLeft\":\"Thủ kho xuất\",\"signatureRight\":\"Thủ kho nhận\"}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Mẫu lệnh điều chuyển nội bộ giữa các chi nhánh",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new InvFTempPrint
                {
                    IF_TempPrintNo = "TEM.A6.BOX01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "TEM_THUNG",
                    IF_TempPrintName = "Tem Thùng Carton & Pallet QR (100x70mm)",
                    PaperSize = "A6",
                    Orientation = "LANDSCAPE",
                    TempPrintBody = "TEM KIỆN HÀNG KHO SKYCIC\nChứng từ: {{DocCode}} | Kho: {{WarehouseName}}\nĐối tác: {{PartnerName}} | Ngày: {{DocDate}}\nTổng số lượng kiện: {{TotalQty}} đơn vị\nMã tham chiếu QR: {{QrPayload}}",
                    PlaceholdersCsv = "{{DocCode}},{{WarehouseName}},{{PartnerName}},{{DocDate}},{{TotalQty}},{{QrPayload}}",
                    NNTName = "SKYCIC WMS LOGISTICS",
                    NNTAddress = "Hệ thống Kho Phụ tùng Toàn quốc",
                    WatermarkText = "WMS QR",
                    HeaderTitle = "TEM THÙNG CARTON & PALLET QR",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = false,
                    FooterNote = "Quét mã QR dán ngoài kiện hàng khi nhập/xuất kho • SkyCIC WMS Pro",
                    ColumnsJson = "[\"stt\",\"code\",\"name\",\"uom\",\"lotNo\",\"qty\"]",
                    CustomBodyJson = "{\"labelType\":\"CARTON_PALLET\",\"barcodeFormat\":\"QR+CODE128\"}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Tem dán thùng carton và pallet xuất/nhập kho",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new InvFTempPrint
                {
                    IF_TempPrintNo = "KK.A4.STD01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "PHIEU_KIEM_KE",
                    IF_TempPrintName = "Biên Bản Kiểm Kê Tồn Kho Định Kỳ A4",
                    PaperSize = "A4",
                    Orientation = "LANDSCAPE",
                    TempPrintBody = "ĐƠN VỊ: {{NNTName}}\nBIÊN BẢN KIỂM KÊ HÀNG TỒN KHO\nSố phiếu kiểm kê: {{DocCode}} | Ngày kiểm kê: {{DocDate}}\nKho kiểm kê: {{WarehouseName}}\n{{LinesTable}}\nTổng kiểm đếm: {{TotalQty}} | Ghi chú chênh lệch: {{Note}}",
                    PlaceholdersCsv = "{{NNTName}},{{DocCode}},{{DocDate}},{{WarehouseName}},{{LinesTable}},{{TotalQty}},{{Note}}",
                    NNTName = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
                    NNTAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
                    NNTPhone = "024-3880-6688",
                    HeaderTitle = "PHIẾU KIỂM KÊ HÀNG TỒN KHO",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = true,
                    FooterNote = "Biên bản kiểm kê có giá trị đối chiếu & điều chỉnh tồn kho thực tế • SkyCIC WMS Pro",
                    ColumnsJson = "[\"stt\",\"code\",\"name\",\"uom\",\"binCode\",\"bookQty\",\"actualQty\",\"varianceQty\",\"note\"]",
                    CustomBodyJson = "{\"docFormCode\":\"Mẫu 05-VT\",\"signatureLeft\":\"Trưởng ban kiểm kê\",\"signatureRight\":\"Thủ kho / Kế toán trưởng\"}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Biên bản kiểm kê kho chuẩn định kỳ",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                },
                new InvFTempPrint
                {
                    IF_TempPrintNo = "TEM.BIN.STD01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "TEM_BIN",
                    IF_TempPrintName = "Tem Vị Trí Bin / Kệ Hàng (Label 100x50mm)",
                    PaperSize = "Label100x50",
                    Orientation = "LANDSCAPE",
                    TempPrintBody = "TEM VỊ TRÍ KỆ HÀNG (BIN LOCATION)\nKho: {{WarehouseName}} | Khu vực: Zone A - Kệ Phụ Tùng\nMã Bin: A01-R02-L03 | Tải trọng: 500 kg\nMã QR/Barcode vị trí: {{QrPayload}}",
                    PlaceholdersCsv = "{{WarehouseName}},{{DocCode}},{{QrPayload}}",
                    NNTName = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
                    NNTAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
                    NNTPhone = "024-3880-6688",
                    WatermarkText = "BIN QR",
                    HeaderTitle = "TEM VỊ TRÍ BIN / KỆ HÀNG KHO",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = false,
                    FooterNote = "Quét mã QR / Barcode vị trí Bin bằng máy quét PDA khi Putaway & Pick Wave • SkyCIC WMS Pro",
                    ColumnsJson = "[\"binCode\",\"zone\",\"aisleRack\",\"capacity\",\"skuAssigned\",\"qrCode\"]",
                    CustomBodyJson = "{\"labelSizeMm\":\"100x50\",\"barcodeType\":\"CODE128+QR\",\"showCapacityBadge\":true}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Mẫu tem vị trí bin / kệ hàng mặc định chuẩn 100x50mm",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
        else
        {
            if (!await db.InvFTempPrints.AnyAsync(t => t.TempPrintType == "TEM_BIN" || t.IF_TempPrintNo == "TEM.BIN.STD01"))
            {
                db.InvFTempPrints.Add(new InvFTempPrint
                {
                    IF_TempPrintNo = "TEM.BIN.STD01",
                    NetworkID = "4221896000",
                    OrgIDCode = "0100100100",
                    TempPrintType = "TEM_BIN",
                    IF_TempPrintName = "Tem Vị Trí Bin / Kệ Hàng (Label 100x50mm)",
                    PaperSize = "Label100x50",
                    Orientation = "LANDSCAPE",
                    TempPrintBody = "TEM VỊ TRÍ KỆ HÀNG (BIN LOCATION)\nKho: {{WarehouseName}} | Khu vực: Zone A - Kệ Phụ Tùng\nMã Bin: A01-R02-L03 | Tải trọng: 500 kg\nMã QR/Barcode vị trí: {{QrPayload}}",
                    PlaceholdersCsv = "{{WarehouseName}},{{DocCode}},{{QrPayload}}",
                    NNTName = "CÔNG TY PHỤ TÙNG & KHO VẬN SKYCIC",
                    NNTAddress = "KCN Bắc Thăng Long, Đông Anh, Hà Nội",
                    NNTPhone = "024-3880-6688",
                    WatermarkText = "BIN QR",
                    HeaderTitle = "TEM VỊ TRÍ BIN / KỆ HÀNG KHO",
                    ShowLogo = true,
                    ShowQrBarcode = true,
                    ShowSignatures = false,
                    FooterNote = "Quét mã QR / Barcode vị trí Bin bằng máy quét PDA khi Putaway & Pick Wave • SkyCIC WMS Pro",
                    ColumnsJson = "[\"binCode\",\"zone\",\"aisleRack\",\"capacity\",\"skuAssigned\",\"qrCode\"]",
                    CustomBodyJson = "{\"labelSizeMm\":\"100x50\",\"barcodeType\":\"CODE128+QR\",\"showCapacityBadge\":true}",
                    IsDefault = true,
                    FlagActive = true,
                    Remark = "Mẫu tem vị trí bin / kệ hàng mặc định chuẩn 100x50mm",
                    LogLUDTimeUTC = now,
                    LogLUBy = "seed"
                });
                await db.SaveChangesAsync();
            }

            var existingTpls = await db.InvFTempPrints.Where(x => x.HeaderTitle == null || x.ColumnsJson == null || x.FooterNote == null).ToListAsync();
            if (existingTpls.Count > 0)
            {
                foreach (var t in existingTpls)
                {
                    t.HeaderTitle ??= t.TempPrintType switch
                    {
                        "PHIEU_NHAP" => "PHIẾU NHẬP KHO (MẪU 01-VT)",
                        "PHIEU_XUAT" => "PHIẾU XUẤT KHO (MẪU 02-VT)",
                        "PHIEU_KIEM_KE" => "PHIẾU KIỂM KÊ HÀNG TỒN KHO",
                        "TEM_BIN" => "TEM VỊ TRÍ BIN / KỆ HÀNG KHO",
                        "PHIEU_CHUYEN" => "LỆNH ĐIỀU CHUYỂN KHO NỘI BỘ",
                        _ => t.IF_TempPrintName.ToUpperInvariant()
                    };
                    t.FooterNote ??= $"Mẫu in {t.IF_TempPrintNo} ({t.PaperSize}) • SkyCIC WMS Pro";
                    t.ColumnsJson ??= t.TempPrintType switch
                    {
                        "PHIEU_KIEM_KE" => "[\"stt\",\"code\",\"name\",\"uom\",\"binCode\",\"bookQty\",\"actualQty\",\"varianceQty\",\"note\"]",
                        "TEM_BIN" => "[\"binCode\",\"zone\",\"aisleRack\",\"capacity\",\"skuAssigned\",\"qrCode\"]",
                        _ => "[\"stt\",\"code\",\"name\",\"uom\",\"lotNo\",\"binCode\",\"qty\",\"unitPrice\",\"lineTotal\"]"
                    };
                }
                await db.SaveChangesAsync();
            }
        }

        if (!await db.MstDealers.AnyAsync())
        {
            db.MstDealers.AddRange(
                new MstDealer { DLCode = "DL-ALL", DLCodeParent = "ALL", DLBUCode = "DL-ALL", DLBUPattern = "DL-ALL", DLLevel = 0, ProvinceCode = "01", DLName = "Tổng Đại lý Phân phối Toàn quốc", DLType = "HEAD", DLAddress = "Hà Nội", DLPresentBy = "Nguyễn Quang Minh", DLEmail = "head@dealer.vn", DLPhoneNo = "02438800001", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-MB", DLCodeParent = "DL-ALL", DLBUCode = "DL-ALL.DL-MB", DLBUPattern = "DL-ALL/DL-MB", DLLevel = 1, ProvinceCode = "01", DLName = "Đại lý Khu vực Miền Bắc", DLType = "REGION", DLAddress = "Long Biên, Hà Nội", DLPresentBy = "Trần Anh Tuấn", DLEmail = "mb@dealer.vn", DLPhoneNo = "02438800002", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-HN01", DLCodeParent = "DL-MB", DLBUCode = "DL-ALL.DL-MB.DL-HN01", DLBUPattern = "DL-ALL/DL-MB/DL-HN01", DLLevel = 2, ProvinceCode = "01", DLName = "Đại lý Phạm Hùng Hà Nội", DLType = "DEALER", DLAddress = "Nam Từ Liêm, Hà Nội", DLPresentBy = "Lê Văn Hùng", DLEmail = "hn01@dealer.vn", DLPhoneNo = "0904111222", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-HP01", DLCodeParent = "DL-MB", DLBUCode = "DL-ALL.DL-MB.DL-HP01", DLBUPattern = "DL-ALL/DL-MB/DL-HP01", DLLevel = 2, ProvinceCode = "31", DLName = "Đại lý Thủy Nguyên Hải Phòng", DLType = "DEALER", DLAddress = "Thủy Nguyên, Hải Phòng", DLPresentBy = "Phạm Thị Hoa", DLEmail = "hp01@dealer.vn", DLPhoneNo = "0904222333", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-MT", DLCodeParent = "DL-ALL", DLBUCode = "DL-ALL.DL-MT", DLBUPattern = "DL-ALL/DL-MT", DLLevel = 1, ProvinceCode = "48", DLName = "Đại lý Khu vực Miền Trung", DLType = "REGION", DLAddress = "Liên Chiểu, Đà Nẵng", DLPresentBy = "Ngô Thanh Hải", DLEmail = "mt@dealer.vn", DLPhoneNo = "02363880003", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-MN", DLCodeParent = "DL-ALL", DLBUCode = "DL-ALL.DL-MN", DLBUPattern = "DL-ALL/DL-MN", DLLevel = 1, ProvinceCode = "79", DLName = "Đại lý Khu vực Miền Nam", DLType = "REGION", DLAddress = "Tân Bình, TP.HCM", DLPresentBy = "Võ Minh Tâm", DLEmail = "mn@dealer.vn", DLPhoneNo = "02838800004", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-HCM01", DLCodeParent = "DL-MN", DLBUCode = "DL-ALL.DL-MN.DL-HCM01", DLBUPattern = "DL-ALL/DL-MN/DL-HCM01", DLLevel = 2, ProvinceCode = "79", DLName = "Đại lý Bình Tân TP.HCM", DLType = "DEALER", DLAddress = "Bình Tân, TP.HCM", DLPresentBy = "Đặng Quốc Bảo", DLEmail = "hcm01@dealer.vn", DLPhoneNo = "0908555666", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new MstDealer { DLCode = "DL-CT01", DLCodeParent = "DL-MN", DLBUCode = "DL-ALL.DL-MN.DL-CT01", DLBUPattern = "DL-ALL/DL-MN/DL-CT01", DLLevel = 2, ProvinceCode = "92", DLName = "Đại lý Cần Thơ Tây Nam Bộ", DLType = "DEALER", DLAddress = "Bình Thủy, Cần Thơ", DLPresentBy = "Nguyễn Thành Đạt", DLEmail = "ct01@dealer.vn", DLPhoneNo = "0918777888", FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysModules.AnyAsync())
        {
            db.SysModules.AddRange(
                new SysModule { ModuleCode = "WMS.CORE", SolutionCode = "VINACORE.WMS", ModuleName = "Quản trị Danh mục & Hệ thống", Description = "Kho hàng, hàng hóa, đối tác, phân quyền RBAC và đa tổ chức", QtyInvoice = 0, ValCapacity = 10, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.INV.INOUT", SolutionCode = "VINACORE.WMS", ModuleName = "Nhập kho & Xuất kho chuẩn TT133/200", Description = "Phiếu nhập/xuất, lô/serial, kiểm tra tồn khả dụng và trả hàng", QtyInvoice = 5000, ValCapacity = 25, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.MOVE.AUDIT", SolutionCode = "VINACORE.WMS", ModuleName = "Điều chuyển & Kiểm kê Định kỳ", Description = "Lệnh chuyển kho nội bộ và kiểm kê chênh lệch tồn thực tế", QtyInvoice = 2000, ValCapacity = 15, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.FEFO.WAVE", SolutionCode = "VINACORE.WMS", ModuleName = "Thực thi FEFO, Putaway & Pick-Pack-Ship Wave", Description = "Giữ chỗ lô cận hạn FEFO, tác vụ kệ Bin và đóng gói giao vận", QtyInvoice = 10000, ValCapacity = 30, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.TEMPPRINT", SolutionCode = "VINACORE.WMS", ModuleName = "Thiết kế Mẫu in Kho (InvF_TempPrint)", Description = "Quản lý mẫu phiếu nhập/xuất/chuyển/tem thùng và xuất PDF", QtyInvoice = 5000, ValCapacity = 10, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.REPORTS.BI", SolutionCode = "VINACORE.WMS", ModuleName = "Trung tâm 27+ Báo cáo & BI Tuổi tồn", Description = "Báo cáo XNT, thẻ kho, vòng quay DIO và xuất Excel/PDF", QtyInvoice = 0, ValCapacity = 20, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.INVOICE.SYNC", SolutionCode = "VINACORE.WMS", ModuleName = "Đồng bộ Nhóm mẫu Hóa đơn & Xuất kho", Description = "Liên kết InvoiceTempGroup với phiếu xuất kho và bảng kê thuế", QtyInvoice = 20000, ValCapacity = 25, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" },
                new SysModule { ModuleCode = "WMS.DEALER.NET", SolutionCode = "VINACORE.WMS", ModuleName = "Quản trị Mạng lưới Đại lý (Mst_Dealer)", Description = "Cây đại lý vùng miền và liên kết giao nhận hàng hóa", QtyInvoice = 3000, ValCapacity = 15, FlagActive = true, LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceTempGroups.AnyAsync())
        {
            var outDocCount = await db.Docs.CountAsync(d => d.Type == DocType.Out);
            db.InvoiceTempGroups.AddRange(
                new InvoiceTempGroup { InvoiceTGroupCode = "GTGT-01-10", MST = "0100100100", VATType = "10%", InvoiceTGroupName = "Hóa đơn GTGT 10% (Phụ tùng & Thiết bị)", Spec_Prd_Type = "PHU_TUNG", TempPrintTypeRef = "PHIEU_XUAT", SyncStatus = "SYNCED", SyncedDocCount = Math.Max(1, outDocCount), LastSyncedAtUtc = now, FlagActive = true, Remark = "Nhóm mẫu hóa đơn VAT 10% đồng bộ từ phiếu xuất kho", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new InvoiceTempGroup { InvoiceTGroupCode = "GTGT-01-08", MST = "0100100100", VATType = "8%", InvoiceTGroupName = "Hóa đơn GTGT 8% (Chính sách giảm thuế)", Spec_Prd_Type = "BAO_DUONG", TempPrintTypeRef = "PHIEU_XUAT", SyncStatus = "SYNCED", SyncedDocCount = Math.Max(1, outDocCount / 2), LastSyncedAtUtc = now, FlagActive = true, Remark = "Áp dụng cho nhóm hàng hóa giảm VAT 8%", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new InvoiceTempGroup { InvoiceTGroupCode = "PXK-NB-01", MST = "0100100100", VATType = "0%", InvoiceTGroupName = "Phiếu Xuất Kho Kiêm Vận Chuyển Nội Bộ", Spec_Prd_Type = "DIEU_CHUYEN", TempPrintTypeRef = "PHIEU_CHUYEN", SyncStatus = "SYNCED", SyncedDocCount = 2, LastSyncedAtUtc = now, FlagActive = true, Remark = "Dùng cho lệnh điều chuyển giữa kho HN - HCM - ĐN", LogLUDTimeUTC = now, LogLUBy = "seed" },
                new InvoiceTempGroup { InvoiceTGroupCode = "TRA-NCC-01", MST = "0100100100", VATType = "10%", InvoiceTGroupName = "Hóa đơn Điều chỉnh / Xuất trả Nhà cung cấp", Spec_Prd_Type = "TRA_HANG", TempPrintTypeRef = "TRA_NCC", SyncStatus = "SYNCED", SyncedDocCount = 1, LastSyncedAtUtc = now, FlagActive = true, Remark = "Đồng bộ chứng từ xuất trả NCC", LogLUDTimeUTC = now, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
    }
}
