using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Seeder + Auto-Migration (SQLite &amp; PostgreSQL) cho Turbo-B Wave 7 — tách file độc lập.
/// </summary>
public static class TurboBWave7Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        // Bảo đảm có ít nhất 1 phiếu xuất PENDING phục vụ TabXacThuc & ShowTonKhoPhanBo
        var outDocPending = await db.Docs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.OrgId == TenantContext.DefaultOrgId && d.Code == "PX260820-W7");
        if (outDocPending == null)
        {
            var wh = await db.Warehouses.IgnoreQueryFilters().FirstOrDefaultAsync(w => w.OrgId == TenantContext.DefaultOrgId);
            var prod = await db.Products.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.OrgId == TenantContext.DefaultOrgId && p.FlagActive);
            if (wh != null && prod != null)
            {
                outDocPending = new StockDoc
                {
                    OrgId = TenantContext.DefaultOrgId,
                    Type = DocType.Out,
                    FromWarehouseId = wh.Id,
                    Code = "PX260820-W7",
                    Status = DocStatus.Draft,
                    InvType = "XUAT_BAN",
                    CustomerCode = "KH-XDV-HN",
                    PartnerName = "Xưởng Dịch vụ Hyundai Hà Nội",
                    Note = "Phiếu xuất nháp Wave 7 (QR & Phân bổ tồn)",
                    CreatedBy = "seed",
                    Date = DateTime.UtcNow.Date
                };
                outDocPending.Lines.Add(new StockDocLine
                {
                    OrgId = TenantContext.DefaultOrgId,
                    ProductId = prod.Id,
                    Quantity = 5,
                    UnitPrice = prod.SalePrice,
                    UnitCode = prod.Uom,
                    ActualLocation = "KHO-HN-A1",
                    ValBeforeVat = 5 * prod.SalePrice,
                    ValAfterDesc = 5 * prod.SalePrice,
                    ValAfterVat = 5 * prod.SalePrice,
                    StatusDtl = "PENDING"
                });
                db.Docs.Add(outDocPending);
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvFInventoryOutQRs.IgnoreQueryFilters().AnyAsync())
        {
            db.InvFInventoryOutQRs.AddRange(
                new InvFInventoryOutQR
                {
                    OrgId = TenantContext.DefaultOrgId,
                    IF_InvOutNo = "PX260810-001",
                    QRCode = "QR-HYUNDAI-LOCDAU-0001",
                    NetworkID = "NET-HTC-01",
                    ProductCode = "PT-LOC-DAU",
                    BoxNo = "BOX-HN-01",
                    CanNo = "CAN-HN-01",
                    QRType = "TEM",
                    mp_ProductCodeUser = "PT-LOC-DAU",
                    mp_ProductName = "Lọc dầu động cơ",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new InvFInventoryOutQR
                {
                    OrgId = TenantContext.DefaultOrgId,
                    IF_InvOutNo = "PX260820-W7",
                    QRCode = "QR-HYUNDAI-LOCDAU-W701",
                    NetworkID = "NET-HTC-01",
                    ProductCode = "PT-LOC-DAU",
                    BoxNo = "BOX-W7-01",
                    CanNo = "CAN-W7-01",
                    QRType = "BOX",
                    mp_ProductCodeUser = "PT-LOC-DAU",
                    mp_ProductName = "Lọc dầu động cơ",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.InvInventoryBalanceAllocs.IgnoreQueryFilters().AnyAsync())
        {
            db.InvInventoryBalanceAllocs.AddRange(
                new InvInventoryBalanceAlloc
                {
                    OrgId = TenantContext.DefaultOrgId,
                    IF_InvOutNo = "PX260820-W7",
                    ProductCode = "PT-LOC-DAU",
                    ProductCodeBase = "PT-LOC-DAU",
                    InvCode = "KHO-HN-A1",
                    QtyTotalOK = 100m,
                    QtyAvailOK = 100m,
                    QtyOut = 5m,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.NotificationSettings.IgnoreQueryFilters().AnyAsync())
        {
            var setting = new NotificationSettingEntity
            {
                OrgId = TenantContext.DefaultOrgId,
                NetworkId = "NET-HTC-01",
                UserId = 1,
                UserCode = "seed",
                Sound = true,
                Popup = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed"
            };
            db.NotificationSettings.Add(setting);
            await db.SaveChangesAsync();

            db.NotificationSettingItems.AddRange(
                new NotificationSettingItemEntity
                {
                    OrgId = TenantContext.DefaultOrgId,
                    NotificationSettingId = setting.Id,
                    NetworkId = "NET-HTC-01",
                    SolutionCode = "Inventory",
                    SolutionName = "Quản lý Kho (Inventory)",
                    TypeCode = "INV_APPROVE",
                    Description = "Thông báo khi có phiếu nhập/xuất chờ duyệt",
                    Enable = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new NotificationSettingItemEntity
                {
                    OrgId = TenantContext.DefaultOrgId,
                    NotificationSettingId = setting.Id,
                    NetworkId = "NET-HTC-01",
                    SolutionCode = "DMS",
                    SolutionName = "Phân phối Đại lý (DMS)",
                    TypeCode = "DMS_ORDER",
                    Description = "Thông báo khi có đơn đặt hàng đại lý mới",
                    Enable = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new NotificationSettingItemEntity
                {
                    OrgId = TenantContext.DefaultOrgId,
                    NotificationSettingId = setting.Id,
                    NetworkId = "NET-HTC-01",
                    SolutionCode = "System",
                    SolutionName = "Cảnh báo tồn kho tối thiểu",
                    TypeCode = "SYS_MIN_STOCK",
                    Description = "Cảnh báo hệ thống khi mặt hàng chạm mức tồn tối thiểu",
                    Enable = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new NotificationSettingItemEntity
                {
                    OrgId = TenantContext.DefaultOrgId,
                    NotificationSettingId = setting.Id,
                    NetworkId = "NET-HTC-01",
                    SolutionCode = "System",
                    SolutionName = "Cảnh báo bảo mật & License",
                    TypeCode = "SYS_LICENSE",
                    Description = "Cảnh báo hệ thống khi License sắp hết hạn",
                    Enable = false,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.RptSvRptInvoiceSummaries.IgnoreQueryFilters().AnyAsync())
        {
            var curYear = DateTime.UtcNow.Year;
            db.RptSvRptInvoiceSummaries.AddRange(
                new RptSvRptInvoiceSummary01
                {
                    OrgId = TenantContext.DefaultOrgId,
                    Month = $"{curYear}-08-01",
                    MST = "0100109106",
                    FormNo = "1",
                    Sign = "C26THT",
                    InvoiceType = "01GTKT",
                    NNTFullName = "Công ty CP Hyundai Thành Công Việt Nam",
                    NNTAddress = "KCN Gián Khẩu, Ninh Bình",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 500,
                    TotalIssued = 500,
                    InvoiceNoFrom = 1,
                    InvoiceNoTo = 120,
                    InvoiceTotal = 120,
                    TotalUsed = 117,
                    TotalDel = 3,
                    ListInvoiceNoDel = "0000012,0000045,0000089",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new RptSvRptInvoiceSummary01
                {
                    OrgId = TenantContext.DefaultOrgId,
                    Month = $"{curYear}-09-01",
                    MST = "0100109106",
                    FormNo = "2",
                    Sign = "K26THT",
                    InvoiceType = "02GTTT",
                    NNTFullName = "Công ty CP Hyundai Thành Công Việt Nam",
                    NNTAddress = "KCN Gián Khẩu, Ninh Bình",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 200,
                    TotalIssued = 200,
                    InvoiceNoFrom = 1,
                    InvoiceNoTo = 45,
                    InvoiceTotal = 45,
                    TotalUsed = 44,
                    TotalDel = 1,
                    ListInvoiceNoDel = "0000019",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new RptSvRptInvoiceSummary01
                {
                    OrgId = TenantContext.DefaultOrgId,
                    Month = $"{curYear}-09-15",
                    MST = "0108889991",
                    FormNo = "1",
                    Sign = "C26TND",
                    InvoiceType = "01GTKT",
                    NNTFullName = "Đại lý Hyundai Miền Bắc",
                    NNTAddress = "Bắc Từ Liêm, Hà Nội",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 300,
                    TotalIssued = 300,
                    InvoiceNoFrom = 1,
                    InvoiceNoTo = 60,
                    InvoiceTotal = 60,
                    TotalUsed = 58,
                    TotalDel = 2,
                    ListInvoiceNoDel = "0000005,0000031",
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
            @"CREATE TABLE IF NOT EXISTS ""InvFInventoryOutQRs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvFInventoryOutQRs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""IF_InvOutNo"" TEXT NOT NULL DEFAULT '',
                ""QRCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""ProductCode"" TEXT NOT NULL DEFAULT '',
                ""BoxNo"" TEXT NULL,
                ""CanNo"" TEXT NULL,
                ""QRType"" TEXT NOT NULL DEFAULT 'TEM',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""mp_ProductCodeUser"" TEXT NULL,
                ""mp_ProductName"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvFInventoryOutQRs_OrgId_IF_InvOutNo_QRCode"" ON ""InvFInventoryOutQRs"" (""OrgId"", ""IF_InvOutNo"", ""QRCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInventoryBalanceAllocs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInventoryBalanceAllocs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""IF_InvOutNo"" TEXT NOT NULL DEFAULT '',
                ""ProductCode"" TEXT NOT NULL DEFAULT '',
                ""ProductCodeBase"" TEXT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""QtyTotalOK"" TEXT NOT NULL DEFAULT '0',
                ""QtyAvailOK"" TEXT NOT NULL DEFAULT '0',
                ""QtyOut"" TEXT NOT NULL DEFAULT '0',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvInventoryBalanceAllocs_Key"" ON ""InvInventoryBalanceAllocs"" (""OrgId"", ""IF_InvOutNo"", ""ProductCode"", ""InvCode"")",
            @"CREATE TABLE IF NOT EXISTS ""NotificationSettings"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_NotificationSettings"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""UserId"" INTEGER NOT NULL DEFAULT 0,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""Sound"" INTEGER NOT NULL DEFAULT 1,
                ""Popup"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_NotificationSettings_OrgId_UserCode"" ON ""NotificationSettings"" (""OrgId"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""NotificationSettingItems"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_NotificationSettingItems"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NotificationSettingId"" INTEGER NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""SolutionCode"" TEXT NOT NULL DEFAULT '',
                ""SolutionName"" TEXT NOT NULL DEFAULT '',
                ""TypeCode"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""Enable"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_NotificationSettingItems_Key"" ON ""NotificationSettingItems"" (""OrgId"", ""NotificationSettingId"", ""SolutionCode"", ""TypeCode"")",
            @"CREATE TABLE IF NOT EXISTS ""RptSvRptInvoiceSummaries"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_RptSvRptInvoiceSummaries"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Month"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""FormNo"" TEXT NOT NULL DEFAULT '',
                ""Sign"" TEXT NOT NULL DEFAULT '',
                ""InvoiceType"" TEXT NOT NULL DEFAULT '',
                ""NNTFullName"" TEXT NULL,
                ""NNTAddress"" TEXT NULL,
                ""StartInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""EndInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""TotalIssued"" INTEGER NOT NULL DEFAULT 0,
                ""InvoiceNoFrom"" INTEGER NOT NULL DEFAULT 0,
                ""InvoiceNoTo"" INTEGER NOT NULL DEFAULT 0,
                ""InvoiceTotal"" INTEGER NOT NULL DEFAULT 0,
                ""TotalUsed"" INTEGER NOT NULL DEFAULT 0,
                ""TotalDel"" INTEGER NOT NULL DEFAULT 0,
                ""ListInvoiceNoDel"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_RptSvRptInvoiceSummaries_Key"" ON ""RptSvRptInvoiceSummaries"" (""OrgId"", ""Month"", ""MST"", ""FormNo"", ""Sign"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);

        await EnsureSqliteColumnsAsync(db, "InvFInventoryOutQRs", [("NetworkID", "TEXT NULL"), ("BoxNo", "TEXT NULL"), ("CanNo", "TEXT NULL"), ("QRType", "TEXT NOT NULL DEFAULT 'TEM'"), ("mp_ProductCodeUser", "TEXT NULL"), ("mp_ProductName", "TEXT NULL"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "InvInventoryBalanceAllocs", [("ProductCodeBase", "TEXT NULL"), ("QtyAvailOK", "TEXT NOT NULL DEFAULT '0'"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "NotificationSettings", [("NetworkId", "TEXT NULL"), ("UserId", "INTEGER NOT NULL DEFAULT 0"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "NotificationSettingItems", [("NetworkId", "TEXT NULL"), ("Description", "TEXT NULL"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "RptSvRptInvoiceSummaries", [("NNTFullName", "TEXT NULL"), ("NNTAddress", "TEXT NULL"), ("ListInvoiceNoDel", "TEXT NULL"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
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
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvFInventoryOutQRs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"IF_InvOutNo\" text NOT NULL DEFAULT '', \"QRCode\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"ProductCode\" text NOT NULL DEFAULT '', \"BoxNo\" text, \"CanNo\" text, \"QRType\" text NOT NULL DEFAULT 'TEM', \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text, \"mp_ProductCodeUser\" text, \"mp_ProductName\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvFInventoryOutQRs_OrgId_IF_InvOutNo_QRCode\" ON {S}.\"InvFInventoryOutQRs\" (\"OrgId\", \"IF_InvOutNo\", \"QRCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvInventoryBalanceAllocs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"IF_InvOutNo\" text NOT NULL DEFAULT '', \"ProductCode\" text NOT NULL DEFAULT '', \"ProductCodeBase\" text, \"InvCode\" text NOT NULL DEFAULT '', \"QtyTotalOK\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyAvailOK\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyOut\" numeric(18,2) NOT NULL DEFAULT 0, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvInventoryBalanceAllocs_Key\" ON {S}.\"InvInventoryBalanceAllocs\" (\"OrgId\", \"IF_InvOutNo\", \"ProductCode\", \"InvCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"NotificationSettings\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"UserId\" integer NOT NULL DEFAULT 0, \"UserCode\" text NOT NULL DEFAULT '', \"Sound\" boolean NOT NULL DEFAULT true, \"Popup\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotificationSettings_OrgId_UserCode\" ON {S}.\"NotificationSettings\" (\"OrgId\", \"UserCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"NotificationSettingItems\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NotificationSettingId\" integer NOT NULL, \"NetworkId\" text, \"SolutionCode\" text NOT NULL DEFAULT '', \"SolutionName\" text NOT NULL DEFAULT '', \"TypeCode\" text NOT NULL DEFAULT '', \"Description\" text, \"Enable\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotificationSettingItems_Key\" ON {S}.\"NotificationSettingItems\" (\"OrgId\", \"NotificationSettingId\", \"SolutionCode\", \"TypeCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"RptSvRptInvoiceSummaries\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Month\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"FormNo\" text NOT NULL DEFAULT '', \"Sign\" text NOT NULL DEFAULT '', \"InvoiceType\" text NOT NULL DEFAULT '', \"NNTFullName\" text, \"NNTAddress\" text, \"StartInvoiceNo\" integer NOT NULL DEFAULT 0, \"EndInvoiceNo\" integer NOT NULL DEFAULT 0, \"TotalIssued\" integer NOT NULL DEFAULT 0, \"InvoiceNoFrom\" integer NOT NULL DEFAULT 0, \"InvoiceNoTo\" integer NOT NULL DEFAULT 0, \"InvoiceTotal\" integer NOT NULL DEFAULT 0, \"TotalUsed\" integer NOT NULL DEFAULT 0, \"TotalDel\" integer NOT NULL DEFAULT 0, \"ListInvoiceNoDel\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_RptSvRptInvoiceSummaries_Key\" ON {S}.\"RptSvRptInvoiceSummaries\" (\"OrgId\", \"Month\", \"MST\", \"FormNo\", \"Sign\")",
            $"ALTER TABLE {S}.\"InvFInventoryOutQRs\" ADD COLUMN IF NOT EXISTS \"NetworkID\" text, ADD COLUMN IF NOT EXISTS \"BoxNo\" text, ADD COLUMN IF NOT EXISTS \"CanNo\" text, ADD COLUMN IF NOT EXISTS \"QRType\" text NOT NULL DEFAULT 'TEM', ADD COLUMN IF NOT EXISTS \"mp_ProductCodeUser\" text, ADD COLUMN IF NOT EXISTS \"mp_ProductName\" text, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"InvInventoryBalanceAllocs\" ADD COLUMN IF NOT EXISTS \"ProductCodeBase\" text, ADD COLUMN IF NOT EXISTS \"QtyAvailOK\" numeric(18,2) NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"NotificationSettings\" ADD COLUMN IF NOT EXISTS \"NetworkId\" text, ADD COLUMN IF NOT EXISTS \"UserId\" integer NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"NotificationSettingItems\" ADD COLUMN IF NOT EXISTS \"NetworkId\" text, ADD COLUMN IF NOT EXISTS \"Description\" text, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"RptSvRptInvoiceSummaries\" ADD COLUMN IF NOT EXISTS \"NNTFullName\" text, ADD COLUMN IF NOT EXISTS \"NNTAddress\" text, ADD COLUMN IF NOT EXISTS \"ListInvoiceNoDel\" text, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
