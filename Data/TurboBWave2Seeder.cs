using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration idempotent (SQLite + PostgreSQL) &amp; seed dữ liệu mẫu cho 10 bảng Turbo-B Wave 2.
/// Tách riêng để tránh xung đột với <c>Data/Seeder.cs</c> và <c>Data/TurboBSeeder.cs</c>.
/// </summary>
public static class TurboBWave2Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.MstUnits.AnyAsync())
        {
            db.MstUnits.AddRange(
                new MstUnit { UnitCode = "CAI", UnitCodeUser = "CAI", UnitName = "Cái", Remark = "Đơn vị tính cái/chiếc", CodeGuid = Guid.NewGuid().ToString("D"), FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUnit { UnitCode = "BO", UnitCodeUser = "BO", UnitName = "Bộ", Remark = "Đơn vị tính bộ phụ tùng", CodeGuid = Guid.NewGuid().ToString("D"), FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUnit { UnitCode = "LIT", UnitCodeUser = "LIT", UnitName = "Lít", Remark = "Đơn vị dung tích dầu/nước làm mát", CodeGuid = Guid.NewGuid().ToString("D"), FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUnit { UnitCode = "CAP", UnitCodeUser = "CAP", UnitName = "Cặp", Remark = "Đơn vị tính theo đôi/cặp", CodeGuid = Guid.NewGuid().ToString("D"), FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUnit { UnitCode = "THUNG", UnitCodeUser = "THUNG", UnitName = "Thùng", Remark = "Đơn vị đóng gói thùng", CodeGuid = Guid.NewGuid().ToString("D"), FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstCustomerGroups.AnyAsync())
        {
            db.MstCustomerGroups.AddRange(
                new MstCustomerGroup { CustomerGrpCode = "DL-CAP1", CustomerGrpName = "DL-CAP1", CustomerGrpDesc = "Đại lý ủy quyền cấp 1", CustomerGrpBuCode = "DL-CAP1", CustomerGrpBuPattern = "DL-CAP1%", CustomerGrpLevel = 0, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstCustomerGroup { CustomerGrpCode = "XDV-NOIBO", CustomerGrpName = "XDV-NOIBO", CustomerGrpDesc = "Xưởng dịch vụ nội bộ", CustomerGrpBuCode = "XDV-NOIBO", CustomerGrpBuPattern = "XDV-NOIBO%", CustomerGrpLevel = 0, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstCustomerGroup { CustomerGrpCode = "NCC-OEM", CustomerGrpName = "NCC-OEM", CustomerGrpDesc = "Nhà cung cấp chính hãng OEM", CustomerGrpBuCode = "NCC-OEM", CustomerGrpBuPattern = "NCC-OEM%", CustomerGrpLevel = 0, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstCustomerGroup { CustomerGrpCode = "KH-LE", CustomerGrpName = "KH-LE", CustomerGrpDesc = "Khách hàng bán lẻ", CustomerGrpBuCode = "KH-LE", CustomerGrpBuPattern = "KH-LE%", CustomerGrpLevel = 0, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstCustomerSources.AnyAsync())
        {
            db.MstCustomerSources.AddRange(
                new MstCustomerSource { CustomerSourceCode = "SHOWROOM", CustomerSourceName = "SHOWROOM", CustomerSourceDesc = "Khách từ Showroom đại lý", CustomerSourceBuCode = "SHOWROOM", CustomerSourceBuPattern = "SHOWROOM%", CustomerSourceLevel = 0, FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstCustomerSource { CustomerSourceCode = "SERVICE", CustomerSourceName = "SERVICE", CustomerSourceDesc = "Khách từ xưởng dịch vụ bảo dưỡng", CustomerSourceBuCode = "SERVICE", CustomerSourceBuPattern = "SERVICE%", CustomerSourceLevel = 0, FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstCustomerSource { CustomerSourceCode = "WEBSITE", CustomerSourceName = "WEBSITE", CustomerSourceDesc = "Đặt hàng trực tuyến Website/DMS", CustomerSourceBuCode = "WEBSITE", CustomerSourceBuPattern = "WEBSITE%", CustomerSourceLevel = 0, FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstCustomerSource { CustomerSourceCode = "PARTNER", CustomerSourceName = "PARTNER", CustomerSourceDesc = "Đối tác liên kết", CustomerSourceBuCode = "PARTNER", CustomerSourceBuPattern = "PARTNER%", CustomerSourceLevel = 0, FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstProductGroups.AnyAsync())
        {
            db.MstProductGroups.AddRange(
                new MstProductGroup { ProductGrpCode = "BẢO DƯỠNG", ProductGrpName = "BẢO DƯỠNG", ProductGrpDesc = "Phụ tùng bảo dưỡng định kỳ", ProductGrpBuCode = "BAO-DUONG", ProductGrpBuPattern = "BAO-DUONG%", BrandCode = "HYUNDAI", ProductGrpLevel = 0, FlagFg = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProductGroup { ProductGrpCode = "PHANH", ProductGrpName = "PHANH", ProductGrpDesc = "Hệ thống phanh", ProductGrpBuCode = "PHANH", ProductGrpBuPattern = "PHANH%", BrandCode = "HYUNDAI", ProductGrpLevel = 0, FlagFg = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProductGroup { ProductGrpCode = "ĐIỆN", ProductGrpName = "ĐIỆN", ProductGrpDesc = "Ắc quy & Thiết bị điện", ProductGrpBuCode = "DIEN", ProductGrpBuPattern = "DIEN%", BrandCode = "HYUNDAI", ProductGrpLevel = 0, FlagFg = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProductGroup { ProductGrpCode = "DẦU MỠ", ProductGrpName = "DẦU MỠ", ProductGrpDesc = "Dầu nhớt & Dung dịch", ProductGrpBuCode = "DAU-MO", ProductGrpBuPattern = "DAU-MO%", BrandCode = "HYUNDAI", ProductGrpLevel = 0, FlagFg = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProductGroup { ProductGrpCode = "LỐP", ProductGrpName = "LỐP", ProductGrpDesc = "Lốp & Mâm xe", ProductGrpBuCode = "LOP", ProductGrpBuPattern = "LOP%", BrandCode = "HYUNDAI", ProductGrpLevel = 0, FlagFg = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProductGroup { ProductGrpCode = "ĐỘNG CƠ", ProductGrpName = "ĐỘNG CƠ", ProductGrpDesc = "Phụ tùng động cơ", ProductGrpBuCode = "DONG-CO", ProductGrpBuPattern = "DONG-CO%", BrandCode = "HYUNDAI", ProductGrpLevel = 0, FlagFg = false, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysUsers.AnyAsync())
        {
            db.SysUsers.AddRange(
                new SysUser { UserCode = "ADMIN", UserName = "Quản trị hệ thống", Email = "admin@vinacore.vn", PhoneNo = "0901000001", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysUser { UserCode = "KHO_HN", UserName = "Trần Văn Kho", Email = "kho.hn@vinacore.vn", PhoneNo = "0901222333", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysUser { UserCode = "KHO_HCM", UserName = "Lê Thị Thủ", Email = "kho.hcm@vinacore.vn", PhoneNo = "0909444555", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysUser { UserCode = "KETOAN", UserName = "Nguyễn Thu Kế Toán", Email = "ketoan@vinacore.vn", PhoneNo = "0908333444", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstUserMapInventories.AnyAsync())
        {
            db.MstUserMapInventories.AddRange(
                new MstUserMapInventory { UserCode = "ADMIN", InvCode = "KHO-HN", Remark = "Toàn quyền kho Hà Nội", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUserMapInventory { UserCode = "ADMIN", InvCode = "KHO-HCM", Remark = "Toàn quyền kho TP.HCM", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUserMapInventory { UserCode = "KHO_HN", InvCode = "KHO-HN", Remark = "Thủ kho Hà Nội", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstUserMapInventory { UserCode = "KHO_HCM", InvCode = "KHO-HCM", Remark = "Thủ kho TP.HCM", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysGroups.AnyAsync())
        {
            db.SysGroups.AddRange(
                new SysGroup { GroupCode = "SYS_ADMIN", GroupName = "Nhóm Quản trị hệ thống", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysGroup { GroupCode = "WH_MANAGER", GroupName = "Nhóm Thủ kho & Điều phối", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysGroup { GroupCode = "RPT_VIEWER", GroupName = "Nhóm Xem báo cáo tồn kho", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysObjects.AnyAsync())
        {
            db.SysObjects.AddRange(
                new SysObject { ObjectCode = "MENU_BC_TONG_HOP_NHAP", ObjectName = "Báo cáo tổng hợp nhập kho", ServiceCode = "INV", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "MENU_BC_TON_KHO", ObjectName = "Báo cáo tồn kho", ServiceCode = "INV", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "MENU_BC_THE_KHO", ObjectName = "Thẻ kho chi tiết", ServiceCode = "INV", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "MENU_BC_NHAP_XUAT_TON", ObjectName = "Báo cáo nhập xuất tồn", ServiceCode = "INV", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "MENU_QUAN_LY_DON_VI", ObjectName = "Quản lý đơn vị tính", ServiceCode = "MST", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "MENU_PHAN_QUYEN_KHO", ObjectName = "Phân quyền người dùng - kho", ServiceCode = "SYS", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "MENU_QL_NHOM_NGUOI_DUNG", ObjectName = "Quản lý nhóm người dùng", ServiceCode = "SYS", ObjectType = "MENU", FlagExecModal = false, FlagActive = true },
                new SysObject { ObjectCode = "BTN_BC_TON_KHO_EXCEL", ObjectName = "Xuất Excel báo cáo tồn kho", ServiceCode = "INV", ObjectType = "BUTTON", FlagExecModal = false, FlagActive = true }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysUserInGroups.AnyAsync())
        {
            db.SysUserInGroups.AddRange(
                new SysUserInGroup { GroupCode = "SYS_ADMIN", UserCode = "ADMIN", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysUserInGroup { GroupCode = "WH_MANAGER", UserCode = "KHO_HN", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysUserInGroup { GroupCode = "WH_MANAGER", UserCode = "KHO_HCM", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysUserInGroup { GroupCode = "RPT_VIEWER", UserCode = "KETOAN", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysAccesses.AnyAsync())
        {
            db.SysAccesses.AddRange(
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_BC_TONG_HOP_NHAP", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_BC_TON_KHO", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_BC_THE_KHO", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_BC_NHAP_XUAT_TON", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_QUAN_LY_DON_VI", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_PHAN_QUYEN_KHO", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "SYS_ADMIN", ObjectCode = "MENU_QL_NHOM_NGUOI_DUNG", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "RPT_VIEWER", ObjectCode = "MENU_BC_TON_KHO", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysAccess { GroupCode = "RPT_VIEWER", ObjectCode = "MENU_BC_NHAP_XUAT_TON", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstUnits"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstUnits"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""UnitCode"" TEXT NOT NULL DEFAULT '',
                ""UnitCodeUser"" TEXT NOT NULL DEFAULT '',
                ""UnitName"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL,
                ""CodeGuid"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstUnits_OrgId_UnitCode"" ON ""MstUnits"" (""OrgId"", ""UnitCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstCustomerGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstCustomerGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""CustomerGrpCode"" TEXT NOT NULL DEFAULT '',
                ""CustomerGrpCodeParent"" TEXT NULL,
                ""CustomerGrpBuCode"" TEXT NULL,
                ""CustomerGrpBuPattern"" TEXT NULL,
                ""CustomerGrpLevel"" INTEGER NOT NULL DEFAULT 0,
                ""CustomerGrpName"" TEXT NOT NULL DEFAULT '',
                ""CustomerGrpDesc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""CodeGuid"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCustomerGroups_OrgId_CustomerGrpCode"" ON ""MstCustomerGroups"" (""OrgId"", ""CustomerGrpCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstCustomerSources"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstCustomerSources"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""CustomerSourceCode"" TEXT NOT NULL DEFAULT '',
                ""CustomerSourceCodeParent"" TEXT NULL,
                ""CustomerSourceBuCode"" TEXT NULL,
                ""CustomerSourceBuPattern"" TEXT NULL,
                ""CustomerSourceLevel"" INTEGER NOT NULL DEFAULT 0,
                ""CustomerSourceName"" TEXT NOT NULL DEFAULT '',
                ""CustomerSourceDesc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCustomerSources_OrgId_CustomerSourceCode"" ON ""MstCustomerSources"" (""OrgId"", ""CustomerSourceCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstProductGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstProductGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""ProductGrpCode"" TEXT NOT NULL DEFAULT '',
                ""ProductGrpCodeParent"" TEXT NULL,
                ""ProductGrpBuCode"" TEXT NULL,
                ""ProductGrpBuPattern"" TEXT NULL,
                ""ProductGrpName"" TEXT NOT NULL DEFAULT '',
                ""ProductGrpDesc"" TEXT NULL,
                ""BrandCode"" TEXT NULL,
                ""ProductGrpLevel"" INTEGER NOT NULL DEFAULT 0,
                ""FlagFg"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""SolutionCode"" TEXT NULL,
                ""FunctionActionType"" TEXT NULL,
                ""CodeGuid"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProductGroups_OrgId_ProductGrpCode"" ON ""MstProductGroups"" (""OrgId"", ""ProductGrpCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysUsers"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysUsers"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""UserName"" TEXT NOT NULL DEFAULT '',
                ""Email"" TEXT NULL,
                ""PhoneNo"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUsers_OrgId_UserCode"" ON ""SysUsers"" (""OrgId"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstUserMapInventories"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstUserMapInventories"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstUserMapInventories_OrgId_User_Inv"" ON ""MstUserMapInventories"" (""OrgId"", ""UserCode"", ""InvCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""GroupName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""Mst"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysGroups_OrgId_GroupCode"" ON ""SysGroups"" (""OrgId"", ""GroupCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysUserInGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysUserInGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""Mst"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUserInGroups_OrgId_Group_User"" ON ""SysUserInGroups"" (""OrgId"", ""GroupCode"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysObjects"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysObjects"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ObjectCode"" TEXT NOT NULL DEFAULT '',
                ""ObjectName"" TEXT NOT NULL DEFAULT '',
                ""ServiceCode"" TEXT NULL,
                ""ObjectType"" TEXT NOT NULL DEFAULT 'MENU',
                ""FlagExecModal"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjects_OrgId_ObjectCode"" ON ""SysObjects"" (""OrgId"", ""ObjectCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysAccesses"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysAccesses"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""ObjectCode"" TEXT NOT NULL DEFAULT '',
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysAccesses_OrgId_Group_Object"" ON ""SysAccesses"" (""OrgId"", ""GroupCode"", ""ObjectCode"")"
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
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstUnits\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"UnitCode\" text NOT NULL DEFAULT '', \"UnitCodeUser\" text NOT NULL DEFAULT '', \"UnitName\" text NOT NULL DEFAULT '', \"Remark\" text, \"CodeGuid\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstUnits_OrgId_UnitCode\" ON {S}.\"MstUnits\" (\"OrgId\", \"UnitCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstCustomerGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"CustomerGrpCode\" text NOT NULL DEFAULT '', \"CustomerGrpCodeParent\" text, \"CustomerGrpBuCode\" text, \"CustomerGrpBuPattern\" text, \"CustomerGrpLevel\" integer NOT NULL DEFAULT 0, \"CustomerGrpName\" text NOT NULL DEFAULT '', \"CustomerGrpDesc\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CodeGuid\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCustomerGroups_OrgId_CustomerGrpCode\" ON {S}.\"MstCustomerGroups\" (\"OrgId\", \"CustomerGrpCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstCustomerSources\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"CustomerSourceCode\" text NOT NULL DEFAULT '', \"CustomerSourceCodeParent\" text, \"CustomerSourceBuCode\" text, \"CustomerSourceBuPattern\" text, \"CustomerSourceLevel\" integer NOT NULL DEFAULT 0, \"CustomerSourceName\" text NOT NULL DEFAULT '', \"CustomerSourceDesc\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCustomerSources_OrgId_CustomerSourceCode\" ON {S}.\"MstCustomerSources\" (\"OrgId\", \"CustomerSourceCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstProductGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"ProductGrpCode\" text NOT NULL DEFAULT '', \"ProductGrpCodeParent\" text, \"ProductGrpBuCode\" text, \"ProductGrpBuPattern\" text, \"ProductGrpName\" text NOT NULL DEFAULT '', \"ProductGrpDesc\" text, \"BrandCode\" text, \"ProductGrpLevel\" integer NOT NULL DEFAULT 0, \"FlagFg\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"SolutionCode\" text, \"FunctionActionType\" text, \"CodeGuid\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstProductGroups_OrgId_ProductGrpCode\" ON {S}.\"MstProductGroups\" (\"OrgId\", \"ProductGrpCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"SysUsers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"UserCode\" text NOT NULL DEFAULT '', \"UserName\" text NOT NULL DEFAULT '', \"Email\" text, \"PhoneNo\" text, \"Mst\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUsers_OrgId_UserCode\" ON {S}.\"SysUsers\" (\"OrgId\", \"UserCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstUserMapInventories\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"UserCode\" text NOT NULL DEFAULT '', \"InvCode\" text NOT NULL DEFAULT '', \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstUserMapInventories_OrgId_User_Inv\" ON {S}.\"MstUserMapInventories\" (\"OrgId\", \"UserCode\", \"InvCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"SysGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GroupCode\" text NOT NULL DEFAULT '', \"GroupName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"Mst\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysGroups_OrgId_GroupCode\" ON {S}.\"SysGroups\" (\"OrgId\", \"GroupCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"SysUserInGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GroupCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"Mst\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserInGroups_OrgId_Group_User\" ON {S}.\"SysUserInGroups\" (\"OrgId\", \"GroupCode\", \"UserCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"SysObjects\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ObjectCode\" text NOT NULL DEFAULT '', \"ObjectName\" text NOT NULL DEFAULT '', \"ServiceCode\" text, \"ObjectType\" text NOT NULL DEFAULT 'MENU', \"FlagExecModal\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjects_OrgId_ObjectCode\" ON {S}.\"SysObjects\" (\"OrgId\", \"ObjectCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"SysAccesses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GroupCode\" text NOT NULL DEFAULT '', \"ObjectCode\" text NOT NULL DEFAULT '', \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysAccesses_OrgId_Group_Object\" ON {S}.\"SysAccesses\" (\"OrgId\", \"GroupCode\", \"ObjectCode\")"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
