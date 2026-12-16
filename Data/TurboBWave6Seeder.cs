using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration idempotent (SQLite + PostgreSQL) &amp; seed dữ liệu mẫu cho Turbo-B Wave 6
/// (<c>MstAreas</c>, <c>MstCustomerInAreas</c>, <c>MstProvinces</c>, <c>MstDistricts</c>, <c>InvoiceTempInvoices</c>).
/// Tách riêng hạn chế xung đột merge về <c>master</c>.
/// </summary>
public static class TurboBWave6Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.MstProvinces.AnyAsync(p => p.ProvinceCode == "01"))
        {
            var existProvs = (await db.MstProvinces.Select(p => p.ProvinceCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var addProvs = new[]
            {
                new MstProvince { ProvinceCode = "01", ProvinceName = "Thành phố Hà Nội", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProvince { ProvinceCode = "79", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProvince { ProvinceCode = "48", ProvinceName = "Thành phố Đà Nẵng", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstProvince { ProvinceCode = "31", ProvinceName = "Thành phố Hải Phòng", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            }.Where(p => !existProvs.Contains(p.ProvinceCode)).ToList();
            if (addProvs.Count > 0) { db.MstProvinces.AddRange(addProvs); await db.SaveChangesAsync(); }
        }

        if (!await db.MstDistricts.AnyAsync(d => d.DistrictCode == "001"))
        {
            var existDists = (await db.MstDistricts.Select(d => d.DistrictCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var addDists = new[]
            {
                new MstDistrict { DistrictCode = "001", ProvinceCode = "01", DistrictName = "Quận Ba Đình", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "005", ProvinceCode = "01", DistrictName = "Quận Cầu Giấy", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "007", ProvinceCode = "01", DistrictName = "Quận Hai Bà Trưng", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "760", ProvinceCode = "79", DistrictName = "Quận 1", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "769", ProvinceCode = "79", DistrictName = "Thành phố Thủ Đức", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "770", ProvinceCode = "79", DistrictName = "Quận 3", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "492", ProvinceCode = "48", DistrictName = "Quận Hải Châu", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "303", ProvinceCode = "31", DistrictName = "Quận Hồng Bàng", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            }.Where(d => !existDists.Contains(d.DistrictCode)).ToList();
            if (addDists.Count > 0) { db.MstDistricts.AddRange(addDists); await db.SaveChangesAsync(); }
        }

        if (!await db.MstAreas.AnyAsync())
        {
            db.MstAreas.AddRange(
                new MstArea { AreaCode = "KV-VN", NetworkID = "NET-HTC-01", AreaCodeParent = "ALL", AreaBUCode = "KV-VN", AreaBUPattern = "KV-VN", AreaLevel = 0, AreaName = "Toàn quốc Việt Nam", AreaDesc = "Khu vực gốc toàn quốc", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstArea { AreaCode = "KV-MB", NetworkID = "NET-HTC-01", AreaCodeParent = "KV-VN", AreaBUCode = "KV-VN.KV-MB", AreaBUPattern = "KV-VN/KV-MB", AreaLevel = 1, AreaName = "Miền Bắc", AreaDesc = "Khu vực thị trường Miền Bắc", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstArea { AreaCode = "KV-MN", NetworkID = "NET-HTC-01", AreaCodeParent = "KV-VN", AreaBUCode = "KV-VN.KV-MN", AreaBUPattern = "KV-VN/KV-MN", AreaLevel = 1, AreaName = "Miền Nam", AreaDesc = "Khu vực thị trường Miền Nam", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstArea { AreaCode = "KV-HN", NetworkID = "NET-HTC-01", AreaCodeParent = "KV-MB", AreaBUCode = "KV-VN.KV-MB.KV-HN", AreaBUPattern = "KV-VN/KV-MB/KV-HN", AreaLevel = 2, AreaName = "Hà Nội & Lân cận", AreaDesc = "Thị trường trọng điểm Hà Nội", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new MstArea { AreaCode = "KV-HCM", NetworkID = "NET-HTC-01", AreaCodeParent = "KV-MN", AreaBUCode = "KV-VN.KV-MN.KV-HCM", AreaBUPattern = "KV-VN/KV-MN/KV-HCM", AreaLevel = 2, AreaName = "TP.HCM & Đông Nam Bộ", AreaDesc = "Thị trường trọng điểm TP.HCM", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstCustomerInAreas.AnyAsync(x => x.AreaCode == "KV-MB"))
        {
            var custs = await db.Customers.Where(c => c.FlagActive).Take(3).ToListAsync();
            foreach (var c in custs)
            {
                var areaCode = string.IsNullOrWhiteSpace(c.AreaCode) ? "KV-MB" : c.AreaCode!;
                if (!await db.MstAreas.AnyAsync(a => a.AreaCode == areaCode))
                    areaCode = "KV-MB";
                if (!await db.MstCustomerInAreas.AnyAsync(x => x.CustomerCodeSys == c.CustomerCodeSys && x.AreaCode == areaCode))
                {
                    db.MstCustomerInAreas.Add(new MstCustomerInArea
                    {
                        CustomerCodeSys = c.CustomerCodeSys,
                        AreaCode = areaCode,
                        NetworkId = "NET-HTC-01",
                        LogLuAt = DateTime.UtcNow,
                        LogLuBy = "seed"
                    });
                }
            }
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceTempInvoices.AnyAsync())
        {
            db.InvoiceTempInvoices.AddRange(
                new InvoiceTempInvoice
                {
                    TInvoiceCode = "TINV-2026-001",
                    NetworkID = "NET-HTC-01",
                    MST = "0100109106",
                    PaymentMethodCode = "CHUYEN_KHOAN",
                    InvoiceType = "01GTKT",
                    TInvoiceName = "Hóa đơn GTGT điện tử — Gói Q-500",
                    FormNo = "1",
                    Sign = "C26THT",
                    EffDateStart = new DateTime(2026, 1, 1),
                    EffDateEnd = new DateTime(2026, 12, 31),
                    InvoiceCode = "INV-TEMPLATE-01",
                    NNTName = "Công ty Cổ phần Liên doanh Ô tô Hyundai Thành Công",
                    NNTAddress = "KCN Gián Khẩu, Gia Viễn, Ninh Bình",
                    NNTPhone = "02293650000",
                    NNTEmail = "finance@vinacore.vn",
                    InvoiceTGroupCode = "GTGTE",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 500,
                    QtyUsed = 128,
                    CreateDTimeUTC = DateTime.UtcNow.AddDays(-30),
                    CreateBy = "seed",
                    IssuedDTimeUTC = DateTime.UtcNow.AddDays(-29),
                    Issuedby = "seed",
                    TInvoiceStatus = "ISSUED",
                    FlagActive = true,
                    Remark = "Mẫu hóa đơn GTGT khởi tạo theo gói Q-500",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                },
                new InvoiceTempInvoice
                {
                    TInvoiceCode = "TINV-2026-002",
                    NetworkID = "NET-HTC-01",
                    MST = "0100109106",
                    PaymentMethodCode = "VNPAY",
                    InvoiceType = "02GTTT",
                    TInvoiceName = "Phiếu xuất kho kiêm vận chuyển nội bộ — Gói Q-200",
                    FormNo = "6",
                    Sign = "C26NHT",
                    EffDateStart = new DateTime(2026, 2, 1),
                    EffDateEnd = new DateTime(2027, 1, 31),
                    InvoiceCode = "INV-TEMPLATE-02",
                    NNTName = "Công ty Cổ phần Liên doanh Ô tô Hyundai Thành Công",
                    NNTAddress = "KCN Gián Khẩu, Gia Viễn, Ninh Bình",
                    NNTPhone = "02293650000",
                    NNTEmail = "wms@vinacore.vn",
                    InvoiceTGroupCode = "PXK",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 200,
                    QtyUsed = 42,
                    CreateDTimeUTC = DateTime.UtcNow.AddDays(-15),
                    CreateBy = "seed",
                    IssuedDTimeUTC = DateTime.UtcNow.AddDays(-14),
                    Issuedby = "seed",
                    TInvoiceStatus = "ISSUED",
                    FlagActive = true,
                    Remark = "Mẫu phiếu xuất kho kiêm VCNB điện tử",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // Bảo đảm có sản phẩm L2PRD quy đổi ĐVT cùng ProductCodeBase cho Mst_Product/LoadData.cshtml
        var dauNhot = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-DAU-NHOT");
        if (dauNhot != null && !await db.Products.AnyAsync(p => p.Code == "PT-DAU-NHOT-THUNG"))
        {
            db.Products.Add(new Product
            {
                Code = "PT-DAU-NHOT-THUNG",
                ProductCodeUser = "PT-DAU-NHOT-THUNG",
                ProductCodeRoot = dauNhot.ProductCodeRoot ?? dauNhot.Code,
                ProductCodeBase = dauNhot.ProductCodeBase ?? dauNhot.Code,
                ProductLevelSys = "L2PRD",
                ProductType = "PRODUCT",
                Name = "Dầu nhớt động cơ 5W-30 (Thùng 12 lít)",
                ProductNameEn = "Engine Oil 5W-30 (Carton 12L)",
                Uom = "thùng",
                Category = dauNhot.Category,
                ProductGrpCode = dauNhot.ProductGrpCode,
                BrandCode = dauNhot.BrandCode,
                BrandName = dauNhot.BrandName,
                Barcode = "8938500009911",
                CostPrice = dauNhot.CostPrice * 12,
                SalePrice = dauNhot.SalePrice * 12,
                MinStock = 5,
                MaxStock = 50,
                QtyEffSt = 20,
                VatRateCode = "VAT10",
                VatRate = 10m,
                ValConvert = 12m,
                FlagBuy = true,
                FlagSell = true,
                FlagActive = true,
                ProductOrigin = "Hàn Quốc",
                ProductStd = "API SN/CF",
                ProductQuyCach = "12 chai x 1 lít",
                CodeGuid = Guid.NewGuid().ToString("D"),
                CreatedBy = "seed",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // Bảo đảm có ít nhất 1 Khách hàng đại lý (FlagDealer = true) gắn MST chuẩn cho Sys_User/LoadMst_Customer
        var dealer = await db.Customers.FirstOrDefaultAsync(c => c.FlagDealer && c.FlagActive);
        if (dealer != null && string.IsNullOrWhiteSpace(dealer.Mst))
        {
            dealer.Mst = "0100109106";
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstAreas"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstAreas"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""AreaCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""AreaCodeParent"" TEXT NULL,
                ""AreaBUCode"" TEXT NULL,
                ""AreaBUPattern"" TEXT NULL,
                ""AreaLevel"" INTEGER NOT NULL DEFAULT 0,
                ""AreaName"" TEXT NOT NULL DEFAULT '',
                ""AreaDesc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstAreas_OrgId_AreaCode"" ON ""MstAreas"" (""OrgId"", ""AreaCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstCustomerInAreas"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstCustomerInAreas"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CustomerCodeSys"" TEXT NOT NULL DEFAULT '',
                ""AreaCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCustomerInAreas_OrgId_CustomerCodeSys_AreaCode"" ON ""MstCustomerInAreas"" (""OrgId"", ""CustomerCodeSys"", ""AreaCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstProvinces"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstProvinces"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '',
                ""ProvinceName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProvinces_OrgId_ProvinceCode"" ON ""MstProvinces"" (""OrgId"", ""ProvinceCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstDistricts"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstDistricts"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DistrictCode"" TEXT NOT NULL DEFAULT '',
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '',
                ""DistrictName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDistricts_OrgId_DistrictCode"" ON ""MstDistricts"" (""OrgId"", ""DistrictCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceTempInvoices"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvoiceTempInvoices"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TInvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""PaymentMethodCode"" TEXT NULL,
                ""InvoiceType"" TEXT NULL,
                ""TInvoiceName"" TEXT NULL,
                ""FormNo"" TEXT NULL,
                ""Sign"" TEXT NULL,
                ""EffDateStart"" TEXT NULL,
                ""EffDateEnd"" TEXT NULL,
                ""InvoiceCode"" TEXT NULL,
                ""NNTName"" TEXT NULL,
                ""NNTAddress"" TEXT NULL,
                ""NNTPhone"" TEXT NULL,
                ""NNTFax"" TEXT NULL,
                ""NNTEmail"" TEXT NULL,
                ""NNTWebsite"" TEXT NULL,
                ""NNTAccNo"" TEXT NULL,
                ""NNTBankName"" TEXT NULL,
                ""LogoFilePath"" TEXT NULL,
                ""TInvoiceBody"" TEXT NULL,
                ""WatermarkFilePath"" TEXT NULL,
                ""InvoiceTGroupCode"" TEXT NULL,
                ""StartInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""EndInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""QtyUsed"" INTEGER NOT NULL DEFAULT 0,
                ""CreateDTimeUTC"" TEXT NOT NULL,
                ""CreateBy"" TEXT NULL,
                ""LUDTimeUTC"" TEXT NULL,
                ""LUBy"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""TInvoiceStatus"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""UpdQtyInvoiceNoDTimeUTC"" TEXT NULL,
                ""UpdQtyInvoiceBy"" TEXT NULL,
                ""IssuedDTimeUTC"" TEXT NULL,
                ""Issuedby"" TEXT NULL,
                ""InActiveDTimeUTC"" TEXT NULL,
                ""InActiveBy"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""TInvoiceFilePathXML"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTempInvoices_OrgId_TInvoiceCode"" ON ""InvoiceTempInvoices"" (""OrgId"", ""TInvoiceCode"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);

        await EnsureSqliteColumnsAsync(db, "MstAreas", [("AreaBUCode", "TEXT NULL"), ("AreaBUPattern", "TEXT NULL"), ("AreaLevel", "INTEGER NOT NULL DEFAULT 0"), ("AreaDesc", "TEXT NULL"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "MstCustomerInAreas", [("NetworkID", "TEXT NULL"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "MstProvinces", [("FlagActive", "INTEGER NOT NULL DEFAULT 1"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "MstDistricts", [("ProvinceCode", "TEXT NOT NULL DEFAULT ''"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "InvoiceTempInvoices", [("PaymentMethodCode", "TEXT NULL"), ("TInvoiceFilePathXML", "TEXT NULL"), ("UpdQtyInvoiceNoDTimeUTC", "TEXT NULL"), ("UpdQtyInvoiceBy", "TEXT NULL"), ("IssuedDTimeUTC", "TEXT NULL"), ("Issuedby", "TEXT NULL"), ("InActiveDTimeUTC", "TEXT NULL"), ("InActiveBy", "TEXT NULL")]);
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
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstAreas\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"AreaCode\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"AreaCodeParent\" text, \"AreaBUCode\" text, \"AreaBUPattern\" text, \"AreaLevel\" integer NOT NULL DEFAULT 0, \"AreaName\" text NOT NULL DEFAULT '', \"AreaDesc\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstAreas_OrgId_AreaCode\" ON {S}.\"MstAreas\" (\"OrgId\", \"AreaCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstCustomerInAreas\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"AreaCode\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCustomerInAreas_OrgId_CustomerCodeSys_AreaCode\" ON {S}.\"MstCustomerInAreas\" (\"OrgId\", \"CustomerCodeSys\", \"AreaCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstProvinces\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ProvinceCode\" text NOT NULL DEFAULT '', \"ProvinceName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstProvinces_OrgId_ProvinceCode\" ON {S}.\"MstProvinces\" (\"OrgId\", \"ProvinceCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstDistricts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DistrictCode\" text NOT NULL DEFAULT '', \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDistricts_OrgId_DistrictCode\" ON {S}.\"MstDistricts\" (\"OrgId\", \"DistrictCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvoiceTempInvoices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"TInvoiceCode\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"MST\" text NOT NULL DEFAULT '', \"PaymentMethodCode\" text, \"InvoiceType\" text, \"TInvoiceName\" text, \"FormNo\" text, \"Sign\" text, \"EffDateStart\" timestamp, \"EffDateEnd\" timestamp, \"InvoiceCode\" text, \"NNTName\" text, \"NNTAddress\" text, \"NNTPhone\" text, \"NNTFax\" text, \"NNTEmail\" text, \"NNTWebsite\" text, \"NNTAccNo\" text, \"NNTBankName\" text, \"LogoFilePath\" text, \"TInvoiceBody\" text, \"WatermarkFilePath\" text, \"InvoiceTGroupCode\" text, \"StartInvoiceNo\" integer NOT NULL DEFAULT 0, \"EndInvoiceNo\" integer NOT NULL DEFAULT 0, \"QtyUsed\" integer NOT NULL DEFAULT 0, \"CreateDTimeUTC\" timestamp NOT NULL DEFAULT now(), \"CreateBy\" text, \"LUDTimeUTC\" timestamp, \"LUBy\" text, \"Remark\" text, \"TInvoiceStatus\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"UpdQtyInvoiceNoDTimeUTC\" timestamp, \"UpdQtyInvoiceBy\" text, \"IssuedDTimeUTC\" timestamp, \"Issuedby\" text, \"InActiveDTimeUTC\" timestamp, \"InActiveBy\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text, \"TInvoiceFilePathXML\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceTempInvoices_OrgId_TInvoiceCode\" ON {S}.\"InvoiceTempInvoices\" (\"OrgId\", \"TInvoiceCode\")",
            $"ALTER TABLE {S}.\"MstAreas\" ADD COLUMN IF NOT EXISTS \"AreaBUCode\" text, ADD COLUMN IF NOT EXISTS \"AreaBUPattern\" text, ADD COLUMN IF NOT EXISTS \"AreaLevel\" integer NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS \"AreaDesc\" text, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"MstCustomerInAreas\" ADD COLUMN IF NOT EXISTS \"NetworkID\" text, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"MstProvinces\" ADD COLUMN IF NOT EXISTS \"FlagActive\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"MstDistricts\" ADD COLUMN IF NOT EXISTS \"ProvinceCode\" text NOT NULL DEFAULT '', ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"InvoiceTempInvoices\" ADD COLUMN IF NOT EXISTS \"PaymentMethodCode\" text, ADD COLUMN IF NOT EXISTS \"TInvoiceFilePathXML\" text, ADD COLUMN IF NOT EXISTS \"UpdQtyInvoiceNoDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"UpdQtyInvoiceBy\" text, ADD COLUMN IF NOT EXISTS \"IssuedDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"Issuedby\" text, ADD COLUMN IF NOT EXISTS \"InActiveDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"InActiveBy\" text"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
