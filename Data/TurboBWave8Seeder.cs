using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Seeder + Auto-Migration (SQLite &amp; PostgreSQL) cho Turbo-B Wave 8 FINAL-B — tách file độc lập.
/// </summary>
public static class TurboBWave8Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.InvFInventoryOutAttachFiles.IgnoreQueryFilters().AnyAsync())
        {
            db.InvFInventoryOutAttachFiles.AddRange(
                new InvFInventoryOutAttachFile
                {
                    OrgId = TenantContext.DefaultOrgId,
                    Idx = 1,
                    IF_InvOutNo = "PXC260815-001",
                    NetworkID = "NET-HTC-01",
                    AttachFilePath = "/uploads/export-cross/bien-ban-xuat-cheo-pxc001.pdf",
                    AttachFileSpec = "application/pdf",
                    FlagIsFilePath = true,
                    AttachFileName = "bien-ban-xuat-cheo-pxc001.pdf",
                    AttachFileDesc = "Biên bản xuất chéo kho liên xưởng tháng 08",
                    FileSize = 184320,
                    FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new InvFInventoryOutAttachFile
                {
                    OrgId = TenantContext.DefaultOrgId,
                    Idx = 2,
                    IF_InvOutNo = "PXC260815-001",
                    NetworkID = "NET-HTC-01",
                    AttachFilePath = "/uploads/export-cross/lenh-dieu-dong-pxc001.xlsx",
                    AttachFileSpec = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    FlagIsFilePath = true,
                    AttachFileName = "lenh-dieu-dong-pxc001.xlsx",
                    AttachFileDesc = "Bảng kê chi tiết phụ tùng xuất chéo",
                    FileSize = 45120,
                    FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.InvFAuditTemplateConfigs.IgnoreQueryFilters().AnyAsync())
        {
            db.InvFAuditTemplateConfigs.AddRange(
                new InvFAuditTemplateConfig
                {
                    OrgId = TenantContext.DefaultOrgId,
                    TemplateCode = "TMPL-KK-DINH-KY",
                    TemplateName = "Mẫu kiểm kê định kỳ kho phụ tùng tổng hợp",
                    InvCodeAudit = "KHO-HN-A1",
                    DefaultInventoryAction = "NORMAL",
                    DefaultFlagExist = true,
                    DefaultFlagAudit = false,
                    IncludeLot = true,
                    IncludeSerial = true,
                    Remark = "Kiểm kê toàn bộ hàng hóa kèm Lô & Serial tại kho chính",
                    FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new InvFAuditTemplateConfig
                {
                    OrgId = TenantContext.DefaultOrgId,
                    TemplateCode = "TMPL-KK-DOT-XUAT",
                    TemplateName = "Mẫu kiểm kê đột xuất vật tư nhanh",
                    InvCodeAudit = "KHO-HCM-B1",
                    DefaultInventoryAction = "OUT",
                    DefaultFlagExist = true,
                    DefaultFlagAudit = true,
                    IncludeLot = true,
                    IncludeSerial = false,
                    Remark = "Áp dụng kiểm kê nhanh nhóm vật tư tiêu hao",
                    FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""InvFInventoryOutAttachFiles"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvFInventoryOutAttachFiles"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Idx"" INTEGER NOT NULL DEFAULT 1,
                ""IF_InvOutNo"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""AttachFilePath"" TEXT NOT NULL DEFAULT '',
                ""AttachFileSpec"" TEXT NULL,
                ""FlagIsFilePath"" INTEGER NOT NULL DEFAULT 1,
                ""AttachFileName"" TEXT NOT NULL DEFAULT '',
                ""AttachFileDesc"" TEXT NULL,
                ""FileSize"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvFInventoryOutAttachFiles_Key"" ON ""InvFInventoryOutAttachFiles"" (""OrgId"", ""IF_InvOutNo"", ""Idx"")",
            @"CREATE TABLE IF NOT EXISTS ""InvFAuditTemplateConfigs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvFAuditTemplateConfigs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TemplateCode"" TEXT NOT NULL DEFAULT '',
                ""TemplateName"" TEXT NOT NULL DEFAULT '',
                ""InvCodeAudit"" TEXT NOT NULL DEFAULT '',
                ""DefaultInventoryAction"" TEXT NOT NULL DEFAULT 'NORMAL',
                ""DefaultFlagExist"" INTEGER NOT NULL DEFAULT 1,
                ""DefaultFlagAudit"" INTEGER NOT NULL DEFAULT 0,
                ""IncludeLot"" INTEGER NOT NULL DEFAULT 1,
                ""IncludeSerial"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvFAuditTemplateConfigs_OrgId_TemplateCode"" ON ""InvFAuditTemplateConfigs"" (""OrgId"", ""TemplateCode"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);

        await EnsureSqliteColumnsAsync(db, "InvFInventoryOutAttachFiles",
        [
            ("NetworkID", "TEXT NULL"),
            ("AttachFileSpec", "TEXT NULL"),
            ("FlagIsFilePath", "INTEGER NOT NULL DEFAULT 1"),
            ("AttachFileDesc", "TEXT NULL"),
            ("FileSize", "INTEGER NOT NULL DEFAULT 0"),
            ("FlagActive", "INTEGER NOT NULL DEFAULT 1"),
            ("LogLUDTimeUTC", "TEXT NULL"),
            ("LogLUBy", "TEXT NULL")
        ]);
        await EnsureSqliteColumnsAsync(db, "InvFAuditTemplateConfigs",
        [
            ("InvCodeAudit", "TEXT NOT NULL DEFAULT ''"),
            ("DefaultInventoryAction", "TEXT NOT NULL DEFAULT 'NORMAL'"),
            ("DefaultFlagExist", "INTEGER NOT NULL DEFAULT 1"),
            ("DefaultFlagAudit", "INTEGER NOT NULL DEFAULT 0"),
            ("IncludeLot", "INTEGER NOT NULL DEFAULT 1"),
            ("IncludeSerial", "INTEGER NOT NULL DEFAULT 1"),
            ("Remark", "TEXT NULL"),
            ("FlagActive", "INTEGER NOT NULL DEFAULT 1"),
            ("LogLUDTimeUTC", "TEXT NULL"),
            ("LogLUBy", "TEXT NULL")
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
        if (existing.Count == 0) return;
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
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvFInventoryOutAttachFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Idx\" integer NOT NULL DEFAULT 1, \"IF_InvOutNo\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"AttachFilePath\" text NOT NULL DEFAULT '', \"AttachFileSpec\" text, \"FlagIsFilePath\" boolean NOT NULL DEFAULT true, \"AttachFileName\" text NOT NULL DEFAULT '', \"AttachFileDesc\" text, \"FileSize\" bigint NOT NULL DEFAULT 0, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvFInventoryOutAttachFiles_Key\" ON {S}.\"InvFInventoryOutAttachFiles\" (\"OrgId\", \"IF_InvOutNo\", \"Idx\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvFAuditTemplateConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"TemplateCode\" text NOT NULL DEFAULT '', \"TemplateName\" text NOT NULL DEFAULT '', \"InvCodeAudit\" text NOT NULL DEFAULT '', \"DefaultInventoryAction\" text NOT NULL DEFAULT 'NORMAL', \"DefaultFlagExist\" boolean NOT NULL DEFAULT true, \"DefaultFlagAudit\" boolean NOT NULL DEFAULT false, \"IncludeLot\" boolean NOT NULL DEFAULT true, \"IncludeSerial\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvFAuditTemplateConfigs_OrgId_TemplateCode\" ON {S}.\"InvFAuditTemplateConfigs\" (\"OrgId\", \"TemplateCode\")",
            $"ALTER TABLE {S}.\"InvFInventoryOutAttachFiles\" ADD COLUMN IF NOT EXISTS \"NetworkID\" text, ADD COLUMN IF NOT EXISTS \"AttachFileSpec\" text, ADD COLUMN IF NOT EXISTS \"FlagIsFilePath\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"AttachFileDesc\" text, ADD COLUMN IF NOT EXISTS \"FileSize\" bigint NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS \"FlagActive\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"InvFAuditTemplateConfigs\" ADD COLUMN IF NOT EXISTS \"InvCodeAudit\" text NOT NULL DEFAULT '', ADD COLUMN IF NOT EXISTS \"DefaultInventoryAction\" text NOT NULL DEFAULT 'NORMAL', ADD COLUMN IF NOT EXISTS \"DefaultFlagExist\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"DefaultFlagAudit\" boolean NOT NULL DEFAULT false, ADD COLUMN IF NOT EXISTS \"IncludeLot\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"IncludeSerial\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"Remark\" text, ADD COLUMN IF NOT EXISTS \"FlagActive\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
