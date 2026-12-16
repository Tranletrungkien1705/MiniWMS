using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration idempotent (SQLite + PostgreSQL) &amp; seed dữ liệu mẫu cho Turbo-B Wave 5
/// (<c>MstGovIDTypes</c>, <c>CustomerDynamicFields</c>, <c>PrdBoms</c>, <c>MstParts</c>, <c>InvCostPriceHists</c>).
/// Tách riêng để hạn chế xung đột merge về <c>master</c>.
/// </summary>
public static class TurboBWave5Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        // Bảo đảm các SysUser có sẵn đủ Uuid, Email, Mst để phục vụ ActiveAccount & Account/Forget
        var users = await db.SysUsers.ToListAsync();
        var changedUsers = false;
        foreach (var u in users)
        {
            if (string.IsNullOrWhiteSpace(u.Uuid))
            {
                u.Uuid = $"uuid-{u.UserCode.ToLowerInvariant()}";
                changedUsers = true;
            }
            if (string.IsNullOrWhiteSpace(u.Mst)) { u.Mst = "0100109106"; changedUsers = true; }
            if (string.IsNullOrWhiteSpace(u.Email)) { u.Email = $"{u.UserCode.ToLowerInvariant()}@vinacore.vn"; changedUsers = true; }
            if (string.IsNullOrWhiteSpace(u.NetworkId)) { u.NetworkId = "NET-HTC-01"; changedUsers = true; }
        }
        if (changedUsers) await db.SaveChangesAsync();

        if (!await db.SysUsers.AnyAsync(u => u.UserCode == "PENDING_ACT"))
        {
            db.SysUsers.Add(new SysUser
            {
                UserCode = "PENDING_ACT",
                UserName = "Tài khoản chờ kích hoạt",
                Email = "pending@vinacore.vn",
                PhoneNo = "0903334445",
                Mst = "0100109106",
                NetworkId = "NET-HTC-01",
                Uuid = "uuid-pending-001",
                VerificationCode = "VERIFY-001",
                UserPassword = TurboBWave4Seeder.HashPassword("123456"),
                FlagActive = false,
                LogLuAt = DateTime.UtcNow,
                LogLuBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.MstGovIdTypes.AnyAsync())
        {
            db.MstGovIdTypes.AddRange(
                new MstGovIdType { NetworkId = "NET-HTC-01", GovIdType = "CCCD", GovIdTypeName = "Căn cước công dân", Remark = "Định danh công dân VN", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstGovIdType { NetworkId = "NET-HTC-01", GovIdType = "CMND", GovIdTypeName = "Chứng minh nhân dân", Remark = "CMND 9/12 số", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstGovIdType { NetworkId = "NET-HTC-01", GovIdType = "HC", GovIdTypeName = "Hộ chiếu", Remark = "Passport", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" },
                new MstGovIdType { NetworkId = "NET-HTC-01", GovIdType = "GPKD", GovIdTypeName = "Giấy phép kinh doanh", Remark = "Dành cho tổ chức", FlagActive = true, LogLuAt = DateTime.UtcNow, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.CustomerDynamicFields.AnyAsync())
        {
            db.CustomerDynamicFields.AddRange(
                new CustomerDynamicField { NetworkId = "NET-HTC-01", Code = "KHU_VUC_UU_TIEN", Title = "Khu vực giao ưu tiên", DataType = 1, ControlType = 1, FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new CustomerDynamicField { NetworkId = "NET-HTC-01", Code = "NGANH_NGHE", Title = "Ngành nghề chính", DataType = 1, ControlType = 1, FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new CustomerDynamicField { NetworkId = "NET-HTC-01", Code = "HAN_MUC_CONG_NO", Title = "Hạn mức công nợ đề xuất", DataType = 1, ControlType = 1, FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstParts.AnyAsync())
        {
            db.MstParts.AddRange(
                new MstPart
                {
                    PartCode = "TP-BO-PHANH",
                    PartBarCode = "8938500001011",
                    PartName = "Bộ phanh đĩa hoàn chỉnh",
                    PartNameFS = "Complete Disc Brake Kit",
                    PartType = "FG",
                    PMType = "NHOM-PHANH",
                    PartUnitCodeStd = "bộ",
                    PartUnitCodeDefault = "bộ",
                    QtyMinSt = 10, QtyMaxSt = 200, QtyEffSt = 80,
                    UPIn = 1_350_000m, UPOut = 1_950_000m,
                    QtyEffMonth = 36,
                    PartOrigin = "Việt Nam / Hyundai Mobis",
                    MnfStandard = "TCVN-OEM-FG",
                    PartStyle = "1 bộ / hộp carton",
                    FlagBOM = true, FlagInputSerial = true, FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed"
                },
                new MstPart
                {
                    PartCode = "TP-LOC-PRO",
                    PartBarCode = "8938500001028",
                    PartName = "Bộ lọc bảo dưỡng tổng hợp",
                    PartNameFS = "Pro Maintenance Filter Kit",
                    PartType = "FG",
                    PMType = "NHOM-LOC",
                    PartUnitCodeStd = "bộ",
                    PartUnitCodeDefault = "bộ",
                    QtyMinSt = 20, QtyMaxSt = 400, QtyEffSt = 150,
                    UPIn = 280_000m, UPOut = 490_000m,
                    QtyEffMonth = 24,
                    PartOrigin = "Hàn Quốc",
                    MnfStandard = "ISO-9001",
                    PartStyle = "3 chi tiết / bộ",
                    FlagBOM = true, FlagInputLot = true, FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed"
                },
                new MstPart
                {
                    PartCode = "PT-LOC-DAU",
                    PartBarCode = "8938500001035",
                    PartName = "Lọc dầu động cơ",
                    PartNameFS = "Engine Oil Filter",
                    PartType = "SEMI",
                    PMType = "NHOM-LOC",
                    PartUnitCodeStd = "cái",
                    PartUnitCodeDefault = "cái",
                    QtyMinSt = 30, QtyMaxSt = 300, QtyEffSt = 120,
                    UPIn = 85_000m, UPOut = 150_000m,
                    QtyEffMonth = 36,
                    FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        var prodsBom = await db.Products.OrderBy(p => p.Id).Take(6).ToListAsync();
        if (prodsBom.Count >= 3)
        {
            var parent = prodsBom[0];
            foreach (var (child, q) in new[] { (prodsBom[1], 2m), (prodsBom[2], 1m) })
            {
                if (!await db.PrdBoms.AnyAsync(b => b.ProductCodeParent == parent.Code && b.ProductCode == child.Code))
                {
                    db.PrdBoms.Add(new PrdBom
                    {
                        NetworkId = "NET-HTC-01",
                        ProductParentId = parent.Id,
                        OrgIdParent = TenantContext.DefaultOrgId.ToString("D"),
                        ProductCodeParent = parent.Code,
                        ProductId = child.Id,
                        ProductCode = child.Code,
                        Qty = q,
                        FlagActive = true,
                        LogLuAt = DateTime.UtcNow,
                        LogLuBy = "seed"
                    });
                }
            }
            await db.SaveChangesAsync();
        }

        if (!await db.InvCostPriceHists.AnyAsync(h => h.FormNo == "CALC-INIT-01"))
        {
            var prods = await db.Products.OrderBy(p => p.Id).Take(4).ToListAsync();
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var now = DateTime.UtcNow.Date;
            foreach (var p in prods)
            {
                db.InvCostPriceHists.Add(new InvCostPriceHist
                {
                    ProductId = p.Id,
                    WarehouseId = hn?.Id,
                    ProductCode = p.Code,
                    ProductCodeUser = p.ProductCodeUser ?? p.Code,
                    ProductName = p.Name,
                    UnitCode = p.Uom,
                    UnitName = p.Uom,
                    EffectDTimeUTC = now.AddDays(-7),
                    InvCode = "KHO-HN",
                    NetworkID = "NET-HTC-01",
                    UpInv = p.CostPrice,
                    FormNo = "CALC-INIT-01",
                    CalcPeriodName = "Giá vốn đầu kỳ",
                    FlagAllProduct = false,
                    FlagIsCurrent = true,
                    Remark = "Khởi tạo lịch sử giá vốn",
                    CreatedAt = now.AddDays(-7),
                    CreatedBy = "seed",
                    UpdDTimeUTC = now.AddDays(-7),
                    UpdBy = "seed",
                    LogLuAt = now.AddDays(-7),
                    LogLuBy = "seed"
                });
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstGovIDTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstGovIDTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""GovIDType"" TEXT NOT NULL DEFAULT '',
                ""GovIDTypeName"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstGovIDTypes_OrgId_GovIDType"" ON ""MstGovIDTypes"" (""OrgId"", ""GovIDType"")",
            @"CREATE TABLE IF NOT EXISTS ""CustomerDynamicFields"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_CustomerDynamicFields"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""Code"" TEXT NOT NULL DEFAULT '',
                ""Title"" TEXT NOT NULL DEFAULT '',
                ""DataType"" INTEGER NOT NULL DEFAULT 1,
                ""ControlType"" INTEGER NOT NULL DEFAULT 1,
                ""Detail"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_CustomerDynamicFields_OrgId_Code"" ON ""CustomerDynamicFields"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""PrdBoms"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_PrdBoms"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""OrgIDParent"" TEXT NULL,
                ""ProductCodeParent"" TEXT NOT NULL DEFAULT '',
                ""ProductCode"" TEXT NOT NULL DEFAULT '',
                ""Qty"" TEXT NOT NULL DEFAULT '1',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_PrdBoms_OrgId_ProductCodeParent_ProductCode"" ON ""PrdBoms"" (""OrgId"", ""ProductCodeParent"", ""ProductCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstParts"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstParts"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""PartBarCode"" TEXT NULL,
                ""PartName"" TEXT NOT NULL DEFAULT '',
                ""PartNameFS"" TEXT NULL,
                ""PartDesc"" TEXT NULL,
                ""PartType"" TEXT NULL,
                ""PMType"" TEXT NULL,
                ""PartUnitCodeStd"" TEXT NULL,
                ""PartUnitCodeDefault"" TEXT NULL,
                ""RemarkForEffUsed"" TEXT NULL,
                ""QtyMaxSt"" TEXT NOT NULL DEFAULT '0',
                ""QtyMinSt"" TEXT NOT NULL DEFAULT '0',
                ""QtyEffSt"" TEXT NOT NULL DEFAULT '0',
                ""UPIn"" TEXT NOT NULL DEFAULT '0',
                ""UPOut"" TEXT NOT NULL DEFAULT '0',
                ""FilePath"" TEXT NULL,
                ""ImagePath"" TEXT NULL,
                ""QtyEffMonth"" INTEGER NOT NULL DEFAULT 0,
                ""PartOrigin"" TEXT NULL,
                ""PartComponents"" TEXT NULL,
                ""InstructionForUse"" TEXT NULL,
                ""PartStorage"" TEXT NULL,
                ""UrlMnfSequence"" TEXT NULL,
                ""MnfStandard"" TEXT NULL,
                ""PartStyle"" TEXT NULL,
                ""PartIntroduction"" TEXT NULL,
                ""FlagBOM"" INTEGER NOT NULL DEFAULT 0,
                ""FlagVirtual"" INTEGER NOT NULL DEFAULT 0,
                ""FlagInputLot"" INTEGER NOT NULL DEFAULT 0,
                ""FlagInputSerial"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstParts_OrgId_PartCode"" ON ""MstParts"" (""OrgId"", ""PartCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvCostPriceHists"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvCostPriceHists"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProductId"" INTEGER NULL,
                ""ProductCode"" TEXT NOT NULL DEFAULT '',
                ""ProductCodeUser"" TEXT NULL,
                ""ProductName"" TEXT NULL,
                ""UnitCode"" TEXT NULL,
                ""UnitName"" TEXT NULL,
                ""WarehouseId"" INTEGER NULL,
                ""EffectDTimeUTC"" TEXT NOT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT 'I',
                ""NetworkID"" TEXT NULL,
                ""UpInv"" TEXT NOT NULL DEFAULT '0',
                ""FormNo"" TEXT NULL,
                ""CalcPeriodName"" TEXT NULL,
                ""FlagAllProduct"" INTEGER NOT NULL DEFAULT 0,
                ""FlagIsCurrent"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT '2026-01-01 00:00:00',
                ""CreatedBy"" TEXT NULL,
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""UpdDTimeUTC"" TEXT NULL,
                ""UpdBy"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvCostPriceHists_OrgId_ProductCode_InvCode_EffectDTimeUTC"" ON ""InvCostPriceHists"" (""OrgId"", ""ProductCode"", ""InvCode"", ""EffectDTimeUTC"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);

        // Idempotent ALTER TABLE bảo vệ trường hợp bảng đã tồn tại trước đó với schema thiếu cột
        await EnsureSqliteColumnsAsync(db, "MstGovIdTypes", [("NetworkId", "TEXT NULL"), ("Remark", "TEXT NULL"), ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "CustomerDynamicFields", [("NetworkId", "TEXT NULL"), ("DataType", "INTEGER NOT NULL DEFAULT 1"), ("ControlType", "INTEGER NOT NULL DEFAULT 1"), ("Detail", "TEXT NULL"), ("FlagActive", "INTEGER NOT NULL DEFAULT 1"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "PrdBoms", [("NetworkId", "TEXT NULL"), ("OrgIdParent", "TEXT NULL"), ("FlagActive", "INTEGER NOT NULL DEFAULT 1"), ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "MstParts", [("PartBarCode", "TEXT NULL"), ("PartNameFS", "TEXT NULL"), ("PartDesc", "TEXT NULL"), ("PartType", "TEXT NULL"), ("PMType", "TEXT NULL"), ("PartUnitCodeStd", "TEXT NULL"), ("PartUnitCodeDefault", "TEXT NULL"), ("RemarkForEffUsed", "TEXT NULL"), ("QtyEffMonth", "INTEGER NOT NULL DEFAULT 0"), ("PartOrigin", "TEXT NULL"), ("PartComponents", "TEXT NULL"), ("InstructionForUse", "TEXT NULL"), ("PartStorage", "TEXT NULL"), ("UrlMnfSequence", "TEXT NULL"), ("MnfStandard", "TEXT NULL"), ("PartStyle", "TEXT NULL"), ("PartIntroduction", "TEXT NULL"), ("FlagBOM", "INTEGER NOT NULL DEFAULT 0"), ("FlagVirtual", "INTEGER NOT NULL DEFAULT 0"), ("FlagInputLot", "INTEGER NOT NULL DEFAULT 0"), ("FlagInputSerial", "INTEGER NOT NULL DEFAULT 0"), ("FlagActive", "INTEGER NOT NULL DEFAULT 1"), ("LogLUDTimeUTC", "TEXT NULL"), ("LogLUBy", "TEXT NULL")]);
        await EnsureSqliteColumnsAsync(db, "InvCostPriceHists", [("ProductId", "INTEGER NULL"), ("ProductName", "TEXT NULL"), ("UnitCode", "TEXT NULL"), ("UnitName", "TEXT NULL"), ("NetworkID", "TEXT NULL"), ("CalcPeriodName", "TEXT NULL"), ("FlagAllProduct", "INTEGER NOT NULL DEFAULT 0"), ("FlagIsCurrent", "INTEGER NOT NULL DEFAULT 1"), ("FormNo", "TEXT NULL")]);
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
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstGovIDTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"GovIDType\" text NOT NULL DEFAULT '', \"GovIDTypeName\" text NOT NULL DEFAULT '', \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGovIDTypes_OrgId_GovIDType\" ON {S}.\"MstGovIDTypes\" (\"OrgId\", \"GovIDType\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"CustomerDynamicFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"Code\" text NOT NULL DEFAULT '', \"Title\" text NOT NULL DEFAULT '', \"DataType\" integer NOT NULL DEFAULT 1, \"ControlType\" integer NOT NULL DEFAULT 1, \"Detail\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_CustomerDynamicFields_OrgId_Code\" ON {S}.\"CustomerDynamicFields\" (\"OrgId\", \"Code\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"PrdBoms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"OrgIDParent\" text, \"ProductCodeParent\" text NOT NULL DEFAULT '', \"ProductCode\" text NOT NULL DEFAULT '', \"Qty\" numeric(18,4) NOT NULL DEFAULT 1, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_PrdBoms_OrgId_ProductCodeParent_ProductCode\" ON {S}.\"PrdBoms\" (\"OrgId\", \"ProductCodeParent\", \"ProductCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstParts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"PartCode\" text NOT NULL DEFAULT '', \"PartBarCode\" text, \"PartName\" text NOT NULL DEFAULT '', \"PartNameFS\" text, \"PartDesc\" text, \"PartType\" text, \"PMType\" text, \"PartUnitCodeStd\" text, \"PartUnitCodeDefault\" text, \"RemarkForEffUsed\" text, \"QtyMaxSt\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyMinSt\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyEffSt\" numeric(18,2) NOT NULL DEFAULT 0, \"UPIn\" numeric(18,2) NOT NULL DEFAULT 0, \"UPOut\" numeric(18,2) NOT NULL DEFAULT 0, \"FilePath\" text, \"ImagePath\" text, \"QtyEffMonth\" integer NOT NULL DEFAULT 0, \"PartOrigin\" text, \"PartComponents\" text, \"InstructionForUse\" text, \"PartStorage\" text, \"UrlMnfSequence\" text, \"MnfStandard\" text, \"PartStyle\" text, \"PartIntroduction\" text, \"FlagBOM\" boolean NOT NULL DEFAULT false, \"FlagVirtual\" boolean NOT NULL DEFAULT false, \"FlagInputLot\" boolean NOT NULL DEFAULT false, \"FlagInputSerial\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstParts_OrgId_PartCode\" ON {S}.\"MstParts\" (\"OrgId\", \"PartCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvCostPriceHists\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ProductId\" integer, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductCodeUser\" text, \"ProductName\" text, \"UnitCode\" text, \"UnitName\" text, \"WarehouseId\" integer, \"EffectDTimeUTC\" timestamp NOT NULL DEFAULT now(), \"InvCode\" text NOT NULL DEFAULT 'I', \"NetworkID\" text, \"UpInv\" numeric(18,2) NOT NULL DEFAULT 0, \"FormNo\" text, \"CalcPeriodName\" text, \"FlagAllProduct\" boolean NOT NULL DEFAULT false, \"FlagIsCurrent\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text, \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"UpdDTimeUTC\" timestamp, \"UpdBy\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE INDEX IF NOT EXISTS \"IX_InvCostPriceHists_OrgId_ProductCode_InvCode_EffectDTimeUTC\" ON {S}.\"InvCostPriceHists\" (\"OrgId\", \"ProductCode\", \"InvCode\", \"EffectDTimeUTC\")",
            // Idempotent ALTER TABLE ADD COLUMN IF NOT EXISTS cho cả 5 bảng Wave 5
            $"ALTER TABLE {S}.\"MstGovIdTypes\" ADD COLUMN IF NOT EXISTS \"NetworkId\" text, ADD COLUMN IF NOT EXISTS \"Remark\" text, ADD COLUMN IF NOT EXISTS \"LogLuAt\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLuBy\" text",
            $"ALTER TABLE {S}.\"CustomerDynamicFields\" ADD COLUMN IF NOT EXISTS \"NetworkId\" text, ADD COLUMN IF NOT EXISTS \"DataType\" integer NOT NULL DEFAULT 1, ADD COLUMN IF NOT EXISTS \"ControlType\" integer NOT NULL DEFAULT 1, ADD COLUMN IF NOT EXISTS \"Detail\" text, ADD COLUMN IF NOT EXISTS \"FlagActive\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"PrdBoms\" ADD COLUMN IF NOT EXISTS \"NetworkId\" text, ADD COLUMN IF NOT EXISTS \"OrgIdParent\" text, ADD COLUMN IF NOT EXISTS \"FlagActive\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"LogLuAt\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLuBy\" text",
            $"ALTER TABLE {S}.\"MstParts\" ADD COLUMN IF NOT EXISTS \"PartBarCode\" text, ADD COLUMN IF NOT EXISTS \"PartNameFS\" text, ADD COLUMN IF NOT EXISTS \"PartDesc\" text, ADD COLUMN IF NOT EXISTS \"PartType\" text, ADD COLUMN IF NOT EXISTS \"PMType\" text, ADD COLUMN IF NOT EXISTS \"PartUnitCodeStd\" text, ADD COLUMN IF NOT EXISTS \"PartUnitCodeDefault\" text, ADD COLUMN IF NOT EXISTS \"RemarkForEffUsed\" text, ADD COLUMN IF NOT EXISTS \"QtyEffMonth\" integer NOT NULL DEFAULT 0, ADD COLUMN IF NOT EXISTS \"PartOrigin\" text, ADD COLUMN IF NOT EXISTS \"PartComponents\" text, ADD COLUMN IF NOT EXISTS \"InstructionForUse\" text, ADD COLUMN IF NOT EXISTS \"PartStorage\" text, ADD COLUMN IF NOT EXISTS \"UrlMnfSequence\" text, ADD COLUMN IF NOT EXISTS \"MnfStandard\" text, ADD COLUMN IF NOT EXISTS \"PartStyle\" text, ADD COLUMN IF NOT EXISTS \"PartIntroduction\" text, ADD COLUMN IF NOT EXISTS \"FlagBOM\" boolean NOT NULL DEFAULT false, ADD COLUMN IF NOT EXISTS \"FlagVirtual\" boolean NOT NULL DEFAULT false, ADD COLUMN IF NOT EXISTS \"FlagInputLot\" boolean NOT NULL DEFAULT false, ADD COLUMN IF NOT EXISTS \"FlagInputSerial\" boolean NOT NULL DEFAULT false, ADD COLUMN IF NOT EXISTS \"FlagActive\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"LogLUDTimeUTC\" timestamp, ADD COLUMN IF NOT EXISTS \"LogLUBy\" text",
            $"ALTER TABLE {S}.\"InvCostPriceHists\" ADD COLUMN IF NOT EXISTS \"ProductName\" text, ADD COLUMN IF NOT EXISTS \"UnitCode\" text, ADD COLUMN IF NOT EXISTS \"UnitName\" text, ADD COLUMN IF NOT EXISTS \"NetworkID\" text, ADD COLUMN IF NOT EXISTS \"CalcPeriodName\" text, ADD COLUMN IF NOT EXISTS \"FlagAllProduct\" boolean NOT NULL DEFAULT false, ADD COLUMN IF NOT EXISTS \"FlagIsCurrent\" boolean NOT NULL DEFAULT true, ADD COLUMN IF NOT EXISTS \"FormNo\" text"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
