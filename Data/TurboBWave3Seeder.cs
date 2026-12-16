using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration idempotent (SQLite + PostgreSQL) &amp; seed dữ liệu mẫu cho Turbo-B Wave 3
/// (<c>MstBrands</c>, <c>SysObjectInMenus</c>, và bổ sung FUNC cho <c>SysObjects</c>).
/// Tách riêng để tránh xung đột với <c>Seeder.cs</c>, <c>TurboBSeeder.cs</c>, <c>TurboBWave2Seeder.cs</c>.
/// </summary>
public static class TurboBWave3Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.MstBrands.AnyAsync(b => b.BrandCode == "BOSCH"))
        {
            var exist = (await db.MstBrands.Select(b => b.BrandCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var toAdd = new[]
            {
                new MstBrand { BrandCode = "HYUNDAI", BrandName = "Hyundai Genuine Parts", NetworkBrandCode = "HYUNDAI", Remark = "Phụ tùng chính hãng Hyundai", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstBrand { BrandCode = "MOBIS", BrandName = "Hyundai Mobis OEM", NetworkBrandCode = "MOBIS", Remark = "Nhà cung cấp OEM Mobis", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstBrand { BrandCode = "BOSCH", BrandName = "Bosch Automotive", NetworkBrandCode = "BOSCH", Remark = "Bugi, gạt mưa & thiết bị điện Bosch", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstBrand { BrandCode = "DENSO", BrandName = "Denso Genuine", NetworkBrandCode = "DENSO", Remark = "Hệ thống điều hòa & đánh lửa Denso", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstBrand { BrandCode = "KUMHO", BrandName = "Kumho Tire", NetworkBrandCode = "KUMHO", Remark = "Lốp xe du lịch & SUV", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            }.Where(b => !exist.Contains(b.BrandCode)).ToList();
            if (toAdd.Count > 0) { db.MstBrands.AddRange(toAdd); await db.SaveChangesAsync(); }
        }

        // Bổ sung các MENU & FUNC/BUTTON chuẩn để màn Sys_Access/GetFunction có đủ danh sách chọn
        var extraObjs = new (string code, string name, string svc, string objType)[]
        {
            ("MENU_QL_NHANHIEU", "Quản lý nhãn hiệu", "MST", "MENU"),
            ("MENU_PHAN_QUYEN_MENU", "Phân quyền Menu - Chức năng", "SYS", "MENU"),
            ("BTN_QL_NHANHIEU_TAO_MOI", "Tạo mới Nhãn hàng", "MST", "FUNC"),
            ("BTN_QL_NHANHIEU_XOA", "Xóa Nhãn hàng", "MST", "FUNC"),
            ("BTN_QL_NHANHIEU_EXPORT_EXCEL", "Xuất Excel Nhãn hàng", "MST", "FUNC"),
            ("BTN_BC_TON_KHO_MO_RONG_EXCEL", "Xuất Excel Báo cáo tồn kho mở rộng", "INV", "FUNC"),
            ("BTN_BC_TONG_HOP_NHAP_TIM_KIEM", "Tìm kiếm Báo cáo tổng hợp nhập Pivot", "INV", "FUNC"),
            ("BTN_BC_TONG_HOP_NHAP_EXCEL", "Xuất Excel Báo cáo tổng hợp nhập Pivot", "INV", "FUNC"),
            ("BTN_RPT_SUMMARY_IN_OUT_SEARCH", "Tìm kiếm Báo cáo nhập xuất theo kỳ", "INV", "FUNC"),
            ("BTN_RPT_SUMMARY_QTYINVBYPERIOD_SEARCH", "Tìm kiếm Báo cáo tồn kho theo kỳ", "INV", "FUNC"),
            ("BTN_MNG_RPT_MAPDELIVERYORDER_BYINVFIOUT_TK", "Tìm kiếm Bản đồ lệnh giao hàng", "INV", "FUNC")
        };
        var existingObjCodes = await db.SysObjects.Select(o => o.ObjectCode).ToListAsync();
        var toAddObjs = extraObjs
            .Where(x => !existingObjCodes.Contains(x.code, StringComparer.OrdinalIgnoreCase))
            .Select(x => new SysObject
            {
                ObjectCode = x.code,
                ObjectName = x.name,
                ServiceCode = x.svc,
                ObjectType = x.objType,
                FlagExecModal = false,
                FlagActive = true
            }).ToList();
        if (toAddObjs.Count > 0)
        {
            db.SysObjects.AddRange(toAddObjs);
            await db.SaveChangesAsync();
        }

        if (!await db.SysObjectInMenus.AnyAsync())
        {
            db.SysObjectInMenus.AddRange(
                new SysObjectInMenu { MenuCode = "MENU_BC_TON_KHO", FunctionCode = "BTN_BC_TON_KHO_EXCEL", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysObjectInMenu { MenuCode = "MENU_BC_TON_KHO", FunctionCode = "BTN_BC_TON_KHO_MO_RONG_EXCEL", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysObjectInMenu { MenuCode = "MENU_BC_TONG_HOP_NHAP", FunctionCode = "BTN_BC_TONG_HOP_NHAP_TIM_KIEM", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysObjectInMenu { MenuCode = "MENU_BC_TONG_HOP_NHAP", FunctionCode = "BTN_BC_TONG_HOP_NHAP_EXCEL", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new SysObjectInMenu { MenuCode = "MENU_BC_NHAP_XUAT_TON", FunctionCode = "BTN_RPT_SUMMARY_IN_OUT_SEARCH", LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstBrands"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstBrands"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""BrandCode"" TEXT NOT NULL DEFAULT '',
                ""BrandName"" TEXT NOT NULL DEFAULT '',
                ""NetworkBrandCode"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBrands_OrgId_BrandCode"" ON ""MstBrands"" (""OrgId"", ""BrandCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysObjectInMenus"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysObjectInMenus"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MenuCode"" TEXT NOT NULL DEFAULT '',
                ""FunctionCode"" TEXT NOT NULL DEFAULT '',
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjectInMenus_OrgId_Menu_Func"" ON ""SysObjectInMenus"" (""OrgId"", ""MenuCode"", ""FunctionCode"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);

        await EnsureSqliteColumnsAsync(db, "MstBrands",
        [
            ("NetworkId", "TEXT NULL"),
            ("BrandCode", "TEXT NOT NULL DEFAULT ''"),
            ("BrandName", "TEXT NOT NULL DEFAULT ''"),
            ("NetworkBrandCode", "TEXT NULL"),
            ("Remark", "TEXT NULL"),
            ("FlagActive", "INTEGER NOT NULL DEFAULT 1"),
            ("LogLuAt", "TEXT NULL"),
            ("LogLuBy", "TEXT NULL")
        ]);
        await EnsureSqliteColumnsAsync(db, "SysObjectInMenus",
        [
            ("MenuCode", "TEXT NOT NULL DEFAULT ''"),
            ("FunctionCode", "TEXT NOT NULL DEFAULT ''"),
            ("LogLuAt", "TEXT NULL"),
            ("LogLuBy", "TEXT NULL")
        ]);
    }

    private static async Task EnsureSqliteColumnsAsync(AppDbContext db, string table, (string col, string ddl)[] cols)
    {
        if (string.IsNullOrWhiteSpace(table) || !System.Text.RegularExpressions.Regex.IsMatch(table, "^[A-Za-z0-9_]+$"))
            throw new ArgumentException("Invalid SQLite table identifier.", nameof(table));
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync();
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = string.Concat("PRAGMA table_info(\"", table, "\");");
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
                existing.Add(r.GetString(1));
        }
        foreach (var (col, ddl) in cols)
        {
            if (!existing.Contains(col))
            {
                if (string.IsNullOrWhiteSpace(col) || !System.Text.RegularExpressions.Regex.IsMatch(col, "^[A-Za-z0-9_]+$"))
                    throw new ArgumentException("Invalid SQLite column identifier.", nameof(cols));
                if (string.IsNullOrWhiteSpace(ddl) || ddl.Contains(';') || ddl.Contains("--") || ddl.Contains("/*"))
                    throw new ArgumentException("Invalid SQLite column definition.", nameof(cols));
                var alterSql = string.Concat("ALTER TABLE \"", table, "\" ADD COLUMN \"", col, "\" ", ddl);
                await db.Database.ExecuteSqlRawAsync(alterSql);
            }
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        const string S = "miniwms";
        var stmts = new[]
        {
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstBrands\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"BrandCode\" text NOT NULL DEFAULT '', \"BrandName\" text NOT NULL DEFAULT '', \"NetworkBrandCode\" text, \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstBrands_OrgId_BrandCode\" ON {S}.\"MstBrands\" (\"OrgId\", \"BrandCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"SysObjectInMenus\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"MenuCode\" text NOT NULL DEFAULT '', \"FunctionCode\" text NOT NULL DEFAULT '', \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjectInMenus_OrgId_Menu_Func\" ON {S}.\"SysObjectInMenus\" (\"OrgId\", \"MenuCode\", \"FunctionCode\")"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
