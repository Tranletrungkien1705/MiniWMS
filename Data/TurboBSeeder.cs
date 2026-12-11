using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration idempotent (SQLite + PostgreSQL) &amp; seed dữ liệu mẫu cho 6 bảng danh mục Turbo-B Wave 1.
/// Tách riêng để tránh xung đột với <c>Data/Seeder.cs</c> trên nhánh <c>master</c>.
/// </summary>
public static class TurboBSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.MstColumnConfigGroups.AnyAsync())
        {
            db.MstColumnConfigGroups.AddRange(
                new MstColumnConfigGroup { ColumnConfigGrpCode = "QTY", ColumnGrpName = "Số lượng", ColumnGrpFormat = 2, ColumnGrpDesc = "Định dạng hiển thị số lượng tồn/nhập/xuất", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstColumnConfigGroup { ColumnConfigGrpCode = "PRICE", ColumnGrpName = "Đơn giá / Thành tiền", ColumnGrpFormat = 0, ColumnGrpDesc = "Định dạng hiển thị tiền tệ VNĐ", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstColumnConfigGroup { ColumnConfigGrpCode = "PERCENT", ColumnGrpName = "Tỷ lệ (%)", ColumnGrpFormat = 2, ColumnGrpDesc = "Định dạng phần trăm VAT / Chiết khấu", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstColumnConfigGroup { ColumnConfigGrpCode = "CONVERT", ColumnGrpName = "Hệ số quy đổi", ColumnGrpFormat = 4, ColumnGrpDesc = "Hệ số quy đổi đơn vị tính", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInventoryLevelTypes.AnyAsync())
        {
            db.MstInventoryLevelTypes.AddRange(
                new MstInventoryLevelType { InvLevelType = "ROOT", InvLevelTypeName = "Kho tổng công ty", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventoryLevelType { InvLevelType = "BRANCH", InvLevelTypeName = "Kho chi nhánh / vùng", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventoryLevelType { InvLevelType = "LEAF", InvLevelTypeName = "Kho tác nghiệp (lá)", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventoryLevelType { InvLevelType = "BIN", InvLevelTypeName = "Vị trí / Kệ lưu trữ", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInventoryTypes.AnyAsync())
        {
            db.MstInventoryTypes.AddRange(
                new MstInventoryType { InvType = "KHOCHINH", InvTypeName = "Kho chính phụ tùng", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventoryType { InvType = "KHOBH", InvTypeName = "Kho bảo hành / lỗi", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventoryType { InvType = "KHOAO", InvTypeName = "Kho trung chuyển", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInvInTypes.AnyAsync())
        {
            db.MstInvInTypes.AddRange(
                new MstInvInType { InvInType = "NHAP_MUA", InvInTypeName = "Nhập mua nhà cung cấp", FlagActive = true, FlagStatistic = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInvInType { InvInType = "NHAP_CHUYEN", InvInTypeName = "Nhập điều chuyển nội bộ", FlagActive = true, FlagStatistic = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInvInType { InvInType = "NHAP_TRA", InvInTypeName = "Nhập khách hàng trả lại", FlagActive = true, FlagStatistic = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInvInType { InvInType = "NHAP_KIEMKE", InvInTypeName = "Nhập điều chỉnh kiểm kê", FlagActive = true, FlagStatistic = false, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInvOutTypes.AnyAsync())
        {
            db.MstInvOutTypes.AddRange(
                new MstInvOutType { InvOutType = "XUAT_BAN", InvOutTypeName = "Xuất bán / Xưởng dịch vụ", FlagActive = true, FlagStatistic = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInvOutType { InvOutType = "XUAT_CHUYEN", InvOutTypeName = "Xuất điều chuyển nội bộ", FlagActive = true, FlagStatistic = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInvOutType { InvOutType = "XUAT_TRANCC", InvOutTypeName = "Xuất trả nhà cung cấp", FlagActive = true, FlagStatistic = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInvOutType { InvOutType = "XUAT_KIEMKE", InvOutTypeName = "Xuất điều chỉnh kiểm kê", FlagActive = true, FlagStatistic = false, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInventories.AnyAsync())
        {
            db.MstInventories.AddRange(
                new MstInventory { InvCode = "KHO-TONG", InvCodeParent = "", InvBuCode = "KHO-TONG", InvBuPattern = "KHO-TONG%", InvLevel = 0, InvLevelType = "ROOT", InvType = "KHOCHINH", InvName = "Hệ thống Kho Phụ tùng HTC", InvAddress = "Hà Nội", InvContactName = "Ban Quản trị Kho", InvContactPhone = "02437959999", InvContactEmail = "wms@vinacore.vn", FlagInOut = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventory { InvCode = "KHO-HN", InvCodeParent = "KHO-TONG", InvBuCode = "KHO-TONG.KHO-HN", InvBuPattern = "KHO-TONG.KHO-HN%", InvLevel = 1, InvLevelType = "LEAF", InvType = "KHOCHINH", InvName = "Kho Phụ tùng Hà Nội", InvAddress = "KCN Bắc Thăng Long", InvContactName = "Trần Văn Kho", InvContactPhone = "0901222333", InvContactEmail = "kho.hn@vinacore.vn", FlagInOut = true, FlagActive = true, GlnCode = "8930000000011", GlnName = "KCN Bắc Thăng Long - Đông Anh", CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventory { InvCode = "KHO-HCM", InvCodeParent = "KHO-TONG", InvBuCode = "KHO-TONG.KHO-HCM", InvBuPattern = "KHO-TONG.KHO-HCM%", InvLevel = 1, InvLevelType = "LEAF", InvType = "KHOCHINH", InvName = "Kho Phụ tùng TP.HCM", InvAddress = "KCN Tân Bình", InvContactName = "Lê Thị Thủ", InvContactPhone = "0909444555", InvContactEmail = "kho.hcm@vinacore.vn", FlagInOut = true, FlagActive = true, GlnCode = "8930000000028", GlnName = "KCN Tân Bình - TP.HCM", CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstInventory { InvCode = "KHO-HN-A1", InvCodeParent = "KHO-HN", InvBuCode = "KHO-TONG.KHO-HN.KHO-HN-A1", InvBuPattern = "KHO-TONG.KHO-HN.KHO-HN-A1%", InvLevel = 2, InvLevelType = "BIN", InvType = "KHOCHINH", InvName = "Vị trí Kệ A1 - Kho HN", InvAddress = "Dãy A, Tầng 1", InvContactName = "Trần Văn Kho", FlagInOut = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstColumnConfigGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstColumnConfigGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""ColumnConfigGrpCode"" TEXT NOT NULL DEFAULT '',
                ""ColumnGrpName"" TEXT NOT NULL DEFAULT '',
                ""ColumnGrpFormat"" INTEGER NOT NULL DEFAULT 0,
                ""ColumnGrpDesc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstColumnConfigGroups_OrgId_Code"" ON ""MstColumnConfigGroups"" (""OrgId"", ""ColumnConfigGrpCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstInventoryLevelTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstInventoryLevelTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvLevelType"" TEXT NOT NULL DEFAULT '',
                ""InvLevelTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInventoryLevelTypes_OrgId_Code"" ON ""MstInventoryLevelTypes"" (""OrgId"", ""InvLevelType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstInventoryTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstInventoryTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvType"" TEXT NOT NULL DEFAULT '',
                ""InvTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInventoryTypes_OrgId_Code"" ON ""MstInventoryTypes"" (""OrgId"", ""InvType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstInvInTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstInvInTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""InvInType"" TEXT NOT NULL DEFAULT '',
                ""InvInTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""FlagStatistic"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInvInTypes_OrgId_Code"" ON ""MstInvInTypes"" (""OrgId"", ""InvInType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstInvOutTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstInvOutTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""InvOutType"" TEXT NOT NULL DEFAULT '',
                ""InvOutTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""FlagStatistic"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInvOutTypes_OrgId_Code"" ON ""MstInvOutTypes"" (""OrgId"", ""InvOutType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstInventories"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstInventories"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""InvCodeParent"" TEXT NULL,
                ""InvBuCode"" TEXT NULL,
                ""InvBuPattern"" TEXT NULL,
                ""InvLevel"" INTEGER NOT NULL DEFAULT 1,
                ""InvLevelType"" TEXT NULL,
                ""InvType"" TEXT NULL,
                ""InvName"" TEXT NOT NULL DEFAULT '',
                ""InvAddress"" TEXT NULL,
                ""InvContactName"" TEXT NULL,
                ""InvContactPhone"" TEXT NULL,
                ""InvContactEmail"" TEXT NULL,
                ""FlagInOut"" INTEGER NOT NULL DEFAULT 1,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""GlnCode"" TEXT NULL,
                ""GlnName"" TEXT NULL,
                ""GpsLat"" TEXT NULL,
                ""GpsLong"" TEXT NULL,
                ""CodeGuid"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInventories_OrgId_Code"" ON ""MstInventories"" (""OrgId"", ""InvCode"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        const string S = "miniwms";
        var stmts = new[]
        {
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstColumnConfigGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"ColumnConfigGrpCode\" text NOT NULL DEFAULT '', \"ColumnGrpName\" text NOT NULL DEFAULT '', \"ColumnGrpFormat\" integer NOT NULL DEFAULT 0, \"ColumnGrpDesc\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstColumnConfigGroups_OrgId_Code\" ON {S}.\"MstColumnConfigGroups\" (\"OrgId\", \"ColumnConfigGrpCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstInventoryLevelTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InvLevelType\" text NOT NULL DEFAULT '', \"InvLevelTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstInventoryLevelTypes_OrgId_Code\" ON {S}.\"MstInventoryLevelTypes\" (\"OrgId\", \"InvLevelType\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstInventoryTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InvType\" text NOT NULL DEFAULT '', \"InvTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstInventoryTypes_OrgId_Code\" ON {S}.\"MstInventoryTypes\" (\"OrgId\", \"InvType\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstInvInTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"InvInType\" text NOT NULL DEFAULT '', \"InvInTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"FlagStatistic\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstInvInTypes_OrgId_Code\" ON {S}.\"MstInvInTypes\" (\"OrgId\", \"InvInType\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstInvOutTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"InvOutType\" text NOT NULL DEFAULT '', \"InvOutTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"FlagStatistic\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstInvOutTypes_OrgId_Code\" ON {S}.\"MstInvOutTypes\" (\"OrgId\", \"InvOutType\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstInventories\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"InvCode\" text NOT NULL DEFAULT '', \"InvCodeParent\" text, \"InvBuCode\" text, \"InvBuPattern\" text, \"InvLevel\" integer NOT NULL DEFAULT 1, \"InvLevelType\" text, \"InvType\" text, \"InvName\" text NOT NULL DEFAULT '', \"InvAddress\" text, \"InvContactName\" text, \"InvContactPhone\" text, \"InvContactEmail\" text, \"FlagInOut\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"GlnCode\" text, \"GlnName\" text, \"GpsLat\" text, \"GpsLong\" text, \"CodeGuid\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstInventories_OrgId_Code\" ON {S}.\"MstInventories\" (\"OrgId\", \"InvCode\")"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
