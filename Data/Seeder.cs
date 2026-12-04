using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

public static class Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo WMS", ApiKey = TenantContext.DefaultApiKey });
            await db.SaveChangesAsync();
        }
        if (!await db.Warehouses.AnyAsync())
        {
            db.Warehouses.AddRange(
                new Warehouse { Code = "KHO-HN", Name = "Kho Phụ tùng Hà Nội", Address = "KCN Bắc Thăng Long", Keeper = "Trần Văn Kho" },
                new Warehouse { Code = "KHO-HCM", Name = "Kho Phụ tùng TP.HCM", Address = "KCN Tân Bình", Keeper = "Lê Thị Thủ" });
            await db.SaveChangesAsync();
        }
        if (!await db.Products.AnyAsync())
        {
            // Danh mục phụ tùng ô tô (đồng bộ hệ sinh thái Hyundai: MiniShowroom bán xe → MiniService sửa → MiniWMS cấp phụ tùng).
            var cat = new (string code, string name, string uom, string category, decimal cost, decimal sale, int min, int max)[]
            {
                ("PT-LOC-DAU", "Lọc dầu động cơ", "cái", "Bảo dưỡng", 85_000, 150_000, 30, 300),
                ("PT-LOC-GIO", "Lọc gió động cơ", "cái", "Bảo dưỡng", 120_000, 220_000, 20, 200),
                ("PT-LOC-DHOA", "Lọc gió điều hòa", "cái", "Bảo dưỡng", 95_000, 180_000, 20, 200),
                ("PT-BUGI", "Bugi đánh lửa", "cái", "Đánh lửa", 90_000, 160_000, 40, 400),
                ("PT-DAU-NHOT", "Dầu nhớt động cơ 5W-30", "lít", "Dầu mỡ", 130_000, 210_000, 100, 1000),
                ("PT-MA-PHANH-TR", "Má phanh trước", "bộ", "Phanh", 480_000, 780_000, 15, 120),
                ("PT-MA-PHANH-SAU", "Má phanh sau", "bộ", "Phanh", 420_000, 700_000, 15, 120),
                ("PT-DIA-PHANH", "Đĩa phanh trước", "cái", "Phanh", 950_000, 1_450_000, 8, 60),
                ("PT-ACQUY", "Ắc quy 12V-60Ah", "cái", "Điện", 1_350_000, 1_950_000, 10, 80),
                ("PT-LOP", "Lốp 215/60R17", "cái", "Lốp", 1_850_000, 2_650_000, 12, 100),
                ("PT-GAT-MUA", "Cần gạt mưa", "cặp", "Ngoại thất", 180_000, 320_000, 20, 150),
                ("PT-BONG-DEN", "Bóng đèn pha H4", "cái", "Điện", 110_000, 200_000, 30, 200),
                ("PT-NUOC-LAM-MAT", "Nước làm mát", "lít", "Dầu mỡ", 65_000, 120_000, 50, 400),
                ("PT-DAY-CUROA", "Dây curoa tổng", "cái", "Động cơ", 380_000, 620_000, 10, 80),
                ("PT-CANH-QUAT", "Cánh quạt két nước", "cái", "Làm mát", 550_000, 880_000, 6, 40),
            };
            db.Products.AddRange(cat.Select(c => new Product
            {
                Code = c.code, Name = c.name, Uom = c.uom, Category = c.category,
                Barcode = "893" + Math.Abs(c.code.GetHashCode()).ToString().PadLeft(10, '0')[..10],
                CostPrice = c.cost, SalePrice = c.sale, MinStock = c.min, MaxStock = c.max
            }));
            await db.SaveChangesAsync();
        }
        if (!await db.Docs.AnyAsync())
        {
            var whs = await db.Warehouses.ToListAsync();
            var prods = await db.Products.ToListAsync();
            var hn = whs.First(w => w.Code == "KHO-HN").Id;
            var hcm = whs.First(w => w.Code == "KHO-HCM").Id;

            // Nhập đầu kỳ kho HN (đơn giá = giá vốn, VAT 10%) — đầy đủ cột InvF_InventoryIn & InvF_InventoryInDtl.
            var pn = new StockDoc
            {
                Type = DocType.In, ToWarehouseId = hn, Code = "PN260801-001", Status = DocStatus.Posted,
                Note = "Nhập tồn đầu kỳ", RefNo = "HD-MUA-8801", RefType = "ADJUST",
                InvType = "NHAP_MUA", CustomerCode = "NCC-HTC", PartnerName = "Hyundai Thành Công",
                CustomerAddress = "KCN Gián Khẩu, Ninh Bình", UserDeliver = "Nguyễn Văn Giao",
                InvoiceNo = "0008801", InvoiceDate = DateTime.Now.AddDays(-20).Date, InvoiceSign = "1C26THT",
                InvCfCode01 = "HD-2026/001", InvCfCode02 = "CONT-HN-01", InvCfCode03 = "29C-889.12",
                BusinessGroupCode = "CN-MB", FlagSynced = true,
                CreatedBy = "seed", ApprovedBy = "seed", ApprovedAt = DateTime.Now.AddDays(-20),
                Date = DateTime.Now.AddDays(-20)
            };
            foreach (var p in prods)
            {
                var valBefore = 200 * p.CostPrice;
                var valVat = valBefore * 0.10m;
                pn.Lines.Add(new StockDocLine
                {
                    ProductId = p.Id, Quantity = 200, UnitPrice = p.CostPrice, UnitCode = p.Uom,
                    ActualLocation = "KHO-HN-A1", VatRate = 10m, ValBeforeVat = valBefore,
                    ValVat = valVat, ValAfterDesc = valBefore + valVat, ValAfterVat = valBefore + valVat,
                    StatusDtl = "APPROVE"
                });
            }
            pn.TotalValBeforeVat = pn.Lines.Sum(l => l.ValBeforeVat);
            pn.TotalValVat = pn.Lines.Sum(l => l.ValVat);
            pn.TotalValAfterDesc = pn.Lines.Sum(l => l.ValAfterDesc);
            pn.TotalValAfterVat = pn.TotalValAfterDesc;
            db.Docs.Add(pn);

            // Nhập kho HCM ít hơn
            var pn2 = new StockDoc
            {
                Type = DocType.In, ToWarehouseId = hcm, Code = "PN260801-002", Status = DocStatus.Posted,
                Note = "Nhập kho HCM", RefNo = "HD-MUA-8802", InvType = "NHAP_MUA",
                CustomerCode = "NCC-HTC", PartnerName = "Hyundai Thành Công",
                CustomerAddress = "KCN Gián Khẩu, Ninh Bình",
                InvoiceNo = "0008802", InvoiceDate = DateTime.Now.AddDays(-18).Date, InvoiceSign = "1C26THT",
                InvCfCode01 = "HD-2026/002", InvCfCode02 = "CONT-HCM-02", InvCfCode03 = "51D-221.09",
                BusinessGroupCode = "CN-MN",
                CreatedBy = "seed", ApprovedBy = "seed", ApprovedAt = DateTime.Now.AddDays(-18),
                Date = DateTime.Now.AddDays(-18)
            };
            foreach (var p in prods.Take(8))
            {
                var valBefore = 80 * p.CostPrice;
                var valVat = valBefore * 0.08m;
                pn2.Lines.Add(new StockDocLine
                {
                    ProductId = p.Id, Quantity = 80, UnitPrice = p.CostPrice, UnitCode = p.Uom,
                    ActualLocation = "KHO-HCM-B1", VatRate = 8m, ValBeforeVat = valBefore,
                    ValVat = valVat, ValAfterDesc = valBefore + valVat, ValAfterVat = valBefore + valVat,
                    StatusDtl = "APPROVE"
                });
            }
            pn2.TotalValBeforeVat = pn2.Lines.Sum(l => l.ValBeforeVat);
            pn2.TotalValVat = pn2.Lines.Sum(l => l.ValVat);
            pn2.TotalValAfterDesc = pn2.Lines.Sum(l => l.ValAfterDesc);
            pn2.TotalValAfterVat = pn2.TotalValAfterDesc;
            db.Docs.Add(pn2);
            await db.SaveChangesAsync();

            // Xuất phục vụ sửa chữa (kho HN) — giảm tồn, đầy đủ cột InvF_InventoryOut & InvF_InventoryOutDtl.
            var px = new StockDoc
            {
                Type = DocType.Out, FromWarehouseId = hn, Code = "PX260810-001", Status = DocStatus.Posted,
                Note = "Xuất cho xưởng dịch vụ", RefNo = "RO-1205", RefType = "RO",
                InvType = "XUAT_BAN", CustomerCode = "KH-XDV-HN", PartnerName = "Xưởng DV Hà Nội",
                UserDeliver = "Lê Văn Nhận", InvoiceNo = "0001205", InvoiceDate = DateTime.Now.AddDays(-5).Date,
                InvoiceSign = "1K26THT", ProfileStatus = "1", BusinessGroupCode = "CN-MB",
                InvCfCode01 = "EXP-2026-01", InvCfCode02 = "CONT-OUT-01", InvCfCode03 = "29H-556.78",
                CreatedBy = "seed", ApprovedBy = "seed", ApprovedAt = DateTime.Now.AddDays(-5),
                Date = DateTime.Now.AddDays(-5)
            };
            void AddOutLine(Product p, int qty, decimal discPerUnit)
            {
                var valOut = qty * p.SalePrice;
                var valDesc = qty * discPerUnit;
                var valAfterDesc = valOut - valDesc;
                var valVat = valAfterDesc * 0.10m;
                px.Lines.Add(new StockDocLine
                {
                    ProductId = p.Id, Quantity = qty, UnitPrice = p.SalePrice, UnitPriceDesc = discPerUnit,
                    UpInv = p.CostPrice, QtyInv = 200, UnitCode = p.Uom, ActualLocation = "KHO-HN-A1",
                    VatRate = 10m, ValBeforeVat = valOut, ValDesc = valDesc, ValAfterDesc = valAfterDesc,
                    ValVat = valVat, ValAfterVat = valAfterDesc + valVat, StatusDtl = "APPROVE"
                });
            }
            AddOutLine(prods[0], 25, 5_000);
            AddOutLine(prods[4], 60, 0);
            AddOutLine(prods[5], 8, 10_000);
            px.TotalValBeforeVat = px.Lines.Sum(l => l.ValBeforeVat);
            px.TotalValDesc = px.Lines.Sum(l => l.ValDesc);
            px.TotalValAfterDesc = px.Lines.Sum(l => l.ValAfterDesc);
            px.TotalValVat = px.Lines.Sum(l => l.ValVat);
            px.TotalValAfterVat = px.Lines.Sum(l => l.ValAfterVat);
            db.Docs.Add(px);

            // 1 phiếu nháp (chưa ghi sổ) để thấy luồng
            var draft = new StockDoc
            {
                Type = DocType.Transfer, FromWarehouseId = hn, ToWarehouseId = hcm, Code = "PC260812-001",
                Status = DocStatus.Draft, Note = "Điều chuyển bổ sung HCM", CreatedBy = "seed", Date = DateTime.Now.AddDays(-1)
            };
            draft.Lines.Add(new StockDocLine { ProductId = prods[9].Id, Quantity = 10, UnitPrice = prods[9].CostPrice, UnitCode = prods[9].Uom });
            db.Docs.Add(draft);
            await db.SaveChangesAsync();
        }

        if (!await db.InvReturnSups.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN") ?? await db.Warehouses.FirstOrDefaultAsync();
            var p = await db.Products.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (hn != null && p != null)
            {
                var rt = new InvReturnSup
                {
                    Code = "RT260815-001", WarehouseId = hn.Id,
                    CustomerCode = "NCC-HTC", CustomerName = "Hyundai Thành Công",
                    OrderNo = "PO-8801", OrderType = "PURCHASE", InvInNo = "PN260801-001",
                    Status = InvFormStatus.Pending, Remark = "Phiếu mẫu xuất trả hàng lỗi bao bì về NCC",
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-2)
                };
                var lineVal = 5 * p.CostPrice;
                rt.Lines.Add(new InvReturnSupLine
                {
                    ProductId = p.Id, ActualLocation = "KHO-HN-A1", Qty = 5, QtyTotalOk = 175,
                    UpInv = p.CostPrice, UpIn = p.CostPrice, UpReturnSup = p.CostPrice,
                    ValReturnSup = lineVal, UnitCode = p.Uom, StatusDtl = "PENDING",
                    Remark = "Móp vỏ hộp khi kiểm nhận"
                });
                rt.TotalValReturnSup = lineVal;
                rt.TotalValReturnSupDesc = 0;
                rt.TotalValReturnSupAfterDesc = lineVal;
                db.InvReturnSups.Add(rt);
                await db.SaveChangesAsync();
            }
        }
    }

    /// <summary>
    /// Di trú SQLite idempotent (chống bẫy #28: EnsureCreatedAsync là NO-OP khi DB cũ đã tồn tại).
    /// Tự kiểm PRAGMA table_info rồi ALTER TABLE ADD COLUMN cho mọi cột thiếu + tạo bảng mới nếu chưa có.
    /// </summary>
    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        var createTables = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""InvReturnSups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvReturnSups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL,
                ""WarehouseId"" INTEGER NOT NULL,
                ""CustomerCode"" TEXT NULL,
                ""CustomerName"" TEXT NULL,
                ""OrderNo"" TEXT NULL,
                ""OrderType"" TEXT NULL,
                ""InvInNo"" TEXT NULL,
                ""TotalValReturnSup"" TEXT NOT NULL DEFAULT '0',
                ""TotalValReturnSupDesc"" TEXT NOT NULL DEFAULT '0',
                ""TotalValReturnSupAfterDesc"" TEXT NOT NULL DEFAULT '0',
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""ApprovedAt"" TEXT NULL,
                ""ApprovedBy"" TEXT NULL,
                ""CancelledAt"" TEXT NULL,
                ""CancelledBy"" TEXT NULL,
                ""Status"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""PostedDocCode"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvReturnSups_OrgId_Code"" ON ""InvReturnSups"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InvReturnSupLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvReturnSupLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ReturnSupId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""ActualLocation"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""QtyTotalOk"" TEXT NOT NULL DEFAULT '0',
                ""UpInv"" TEXT NOT NULL DEFAULT '0',
                ""UpIn"" TEXT NOT NULL DEFAULT '0',
                ""UpReturnSup"" TEXT NOT NULL DEFAULT '0',
                ""ValReturnSup"" TEXT NOT NULL DEFAULT '0',
                ""UnitCode"" TEXT NULL,
                ""StatusDtl"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagLot"" INTEGER NOT NULL DEFAULT 0,
                ""FlagSerial"" INTEGER NOT NULL DEFAULT 0,
                ""LotNo"" TEXT NULL,
                ""SerialNo"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvReturnSupLines_ReturnSupId"" ON ""InvReturnSupLines"" (""ReturnSupId"")"
        };
        foreach (var s in createTables)
            await db.Database.ExecuteSqlRawAsync(s);

        async Task EnsureCols(string table, (string col, string def)[] cols)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var conn = db.Database.GetDbConnection();
            var needClose = conn.State != System.Data.ConnectionState.Open;
            if (needClose) await conn.OpenAsync();
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"PRAGMA table_info(\"{table}\");";
                await using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync()) existing.Add(rd.GetString(1));
            }
            finally { if (needClose) await conn.CloseAsync(); }

            if (existing.Count == 0) return;
            foreach (var (col, def) in cols)
            {
                if (existing.Contains(col)) continue;
                var alterSql = $"ALTER TABLE \"{table}\" ADD COLUMN \"{col}\" {def}";
#pragma warning disable EF1002 // Tên bảng/cột hằng nội bộ trong Seeder, không nhận input ngoài
                await db.Database.ExecuteSqlRawAsync(alterSql);
#pragma warning restore EF1002
            }
        }

        await EnsureCols("Docs", new[]
        {
            ("PartnerName", "TEXT NULL"), ("TraceCode", "TEXT NULL"), ("StampBatchCode", "TEXT NULL"), ("StampSampleQr", "TEXT NULL"),
            ("InvType", "TEXT NULL"), ("InvAudNo", "TEXT NULL"), ("CustomerCode", "TEXT NULL"), ("CustomerAddress", "TEXT NULL"),
            ("OrderNoSys", "TEXT NULL"), ("OrderNo", "TEXT NULL"), ("OrderType", "TEXT NULL"),
            ("RefNoSys", "TEXT NULL"), ("RefType", "TEXT NULL"), ("UserDeliver", "TEXT NULL"),
            ("InvoiceNo", "TEXT NULL"), ("InvoiceDate", "TEXT NULL"), ("InvoiceSign", "TEXT NULL"),
            ("FlagQr", "INTEGER NOT NULL DEFAULT 0"), ("FlagSynced", "INTEGER NOT NULL DEFAULT 0"),
            ("ProfileStatus", "TEXT NULL"), ("BusinessGroupCode", "TEXT NULL"),
            ("InvCfCode01", "TEXT NULL"), ("InvCfCode02", "TEXT NULL"), ("InvCfCode03", "TEXT NULL"),
            ("ShippingCustomerCode", "TEXT NULL"), ("ShippingAreaCode", "TEXT NULL"), ("AreaCode", "TEXT NULL"),
            ("InvOutNoRoot", "TEXT NULL"), ("FlagCallInBrand", "INTEGER NOT NULL DEFAULT 0"), ("FlagNotify", "INTEGER NOT NULL DEFAULT 0"),
            ("TotalValBeforeVat", "TEXT NOT NULL DEFAULT '0'"), ("TotalValDesc", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalValAfterDesc", "TEXT NOT NULL DEFAULT '0'"), ("TotalValVat", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalValAfterVat", "TEXT NOT NULL DEFAULT '0'"),
            ("UpdatedAt", "TEXT NULL"), ("UpdatedBy", "TEXT NULL"),
            ("ApprovedAt", "TEXT NULL"), ("ApprovedBy", "TEXT NULL"),
            ("CancelledAt", "TEXT NULL"), ("CancelledBy", "TEXT NULL"),
            ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL"), ("CodeGuid", "TEXT NULL")
        });

        await EnsureCols("DocLines", new[]
        {
            ("UnitPrice", "TEXT NOT NULL DEFAULT '0'"), ("LotNo", "TEXT NULL"),
            ("ActualLocation", "TEXT NULL"), ("ProductCodeRoot", "TEXT NULL"), ("UnitCode", "TEXT NULL"),
            ("QtyReturn", "TEXT NOT NULL DEFAULT '0'"), ("QtyInv", "TEXT NOT NULL DEFAULT '0'"),
            ("UpInv", "TEXT NOT NULL DEFAULT '0'"), ("UnitPriceDesc", "TEXT NOT NULL DEFAULT '0'"),
            ("ValBeforeVat", "TEXT NOT NULL DEFAULT '0'"), ("ValDesc", "TEXT NOT NULL DEFAULT '0'"),
            ("ValAfterDesc", "TEXT NOT NULL DEFAULT '0'"), ("VatRate", "TEXT NOT NULL DEFAULT '0'"),
            ("ValVat", "TEXT NOT NULL DEFAULT '0'"), ("ValAfterVat", "TEXT NOT NULL DEFAULT '0'"),
            ("StatusDtl", "TEXT NULL"), ("Remark", "TEXT NULL"),
            ("FlagLot", "INTEGER NOT NULL DEFAULT 0"), ("FlagSerial", "INTEGER NOT NULL DEFAULT 0"),
            ("SerialNo", "TEXT NULL"), ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL"), ("CodeGuid", "TEXT NULL")
        });
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        const string S = "miniwms";
        var sql = new List<string>
        {
            $"CREATE TABLE IF NOT EXISTS {S}.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON {S}.\"Orgs\" (\"ApiKey\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvReturnSups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"WarehouseId\" integer NOT NULL, \"CustomerCode\" text, \"CustomerName\" text, \"OrderNo\" text, \"OrderType\" text, \"InvInNo\" text, \"TotalValReturnSup\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValReturnSupDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValReturnSupAfterDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"ApprovedAt\" timestamp, \"ApprovedBy\" text, \"CancelledAt\" timestamp, \"CancelledBy\" text, \"Status\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text, \"PostedDocCode\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvReturnSups_OrgId_Code\" ON {S}.\"InvReturnSups\" (\"OrgId\", \"Code\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvReturnSupLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ReturnSupId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"ActualLocation\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyTotalOk\" numeric(18,2) NOT NULL DEFAULT 0, \"UpInv\" numeric(18,2) NOT NULL DEFAULT 0, \"UpIn\" numeric(18,2) NOT NULL DEFAULT 0, \"UpReturnSup\" numeric(18,2) NOT NULL DEFAULT 0, \"ValReturnSup\" numeric(18,2) NOT NULL DEFAULT 0, \"UnitCode\" text, \"StatusDtl\" text, \"Remark\" text, \"FlagLot\" boolean NOT NULL DEFAULT false, \"FlagSerial\" boolean NOT NULL DEFAULT false, \"LotNo\" text, \"SerialNo\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)"
        };
        foreach (var t in new[] { "Warehouses", "Products", "Docs", "DocLines" })
            sql.Add($"ALTER TABLE {S}.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        void Add(string t, string col, string type) => sql.Add($"ALTER TABLE {S}.\"{t}\" ADD COLUMN IF NOT EXISTS \"{col}\" {type}");
        Add("Warehouses", "Keeper", "text");
        Add("Products", "Category", "text"); Add("Products", "Barcode", "text");
        Add("Products", "CostPrice", "numeric(18,2) NOT NULL DEFAULT 0"); Add("Products", "SalePrice", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("Products", "MaxStock", "integer NOT NULL DEFAULT 0");
        Add("Docs", "PartnerName", "text"); Add("Docs", "TraceCode", "text");
        Add("Docs", "StampBatchCode", "text"); Add("Docs", "StampSampleQr", "text");
        Add("Docs", "InvType", "text"); Add("Docs", "InvAudNo", "text"); Add("Docs", "CustomerCode", "text"); Add("Docs", "CustomerAddress", "text");
        Add("Docs", "OrderNoSys", "text"); Add("Docs", "OrderNo", "text"); Add("Docs", "OrderType", "text");
        Add("Docs", "RefNoSys", "text"); Add("Docs", "RefType", "text"); Add("Docs", "UserDeliver", "text");
        Add("Docs", "InvoiceNo", "text"); Add("Docs", "InvoiceDate", "timestamp"); Add("Docs", "InvoiceSign", "text");
        Add("Docs", "FlagQr", "boolean NOT NULL DEFAULT false"); Add("Docs", "FlagSynced", "boolean NOT NULL DEFAULT false");
        Add("Docs", "ProfileStatus", "text"); Add("Docs", "BusinessGroupCode", "text");
        Add("Docs", "InvCfCode01", "text"); Add("Docs", "InvCfCode02", "text"); Add("Docs", "InvCfCode03", "text");
        Add("Docs", "ShippingCustomerCode", "text"); Add("Docs", "ShippingAreaCode", "text"); Add("Docs", "AreaCode", "text");
        Add("Docs", "InvOutNoRoot", "text"); Add("Docs", "FlagCallInBrand", "boolean NOT NULL DEFAULT false"); Add("Docs", "FlagNotify", "boolean NOT NULL DEFAULT false");
        Add("Docs", "TotalValBeforeVat", "numeric(18,2) NOT NULL DEFAULT 0"); Add("Docs", "TotalValDesc", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("Docs", "TotalValAfterDesc", "numeric(18,2) NOT NULL DEFAULT 0"); Add("Docs", "TotalValVat", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("Docs", "TotalValAfterVat", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("Docs", "UpdatedAt", "timestamp"); Add("Docs", "UpdatedBy", "text");
        Add("Docs", "ApprovedAt", "timestamp"); Add("Docs", "ApprovedBy", "text");
        Add("Docs", "CancelledAt", "timestamp"); Add("Docs", "CancelledBy", "text");
        Add("Docs", "LogLuAt", "timestamp"); Add("Docs", "LogLuBy", "text"); Add("Docs", "CodeGuid", "text");

        Add("DocLines", "UnitPrice", "numeric(18,2) NOT NULL DEFAULT 0"); Add("DocLines", "LotNo", "text");
        Add("DocLines", "ActualLocation", "text"); Add("DocLines", "ProductCodeRoot", "text"); Add("DocLines", "UnitCode", "text");
        Add("DocLines", "QtyReturn", "numeric(18,2) NOT NULL DEFAULT 0"); Add("DocLines", "QtyInv", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("DocLines", "UpInv", "numeric(18,2) NOT NULL DEFAULT 0"); Add("DocLines", "UnitPriceDesc", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("DocLines", "ValBeforeVat", "numeric(18,2) NOT NULL DEFAULT 0"); Add("DocLines", "ValDesc", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("DocLines", "ValAfterDesc", "numeric(18,2) NOT NULL DEFAULT 0"); Add("DocLines", "VatRate", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("DocLines", "ValVat", "numeric(18,2) NOT NULL DEFAULT 0"); Add("DocLines", "ValAfterVat", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("DocLines", "StatusDtl", "text"); Add("DocLines", "Remark", "text");
        Add("DocLines", "FlagLot", "boolean NOT NULL DEFAULT false"); Add("DocLines", "FlagSerial", "boolean NOT NULL DEFAULT false");
        Add("DocLines", "SerialNo", "text"); Add("DocLines", "LogLuAt", "timestamp"); Add("DocLines", "LogLuBy", "text"); Add("DocLines", "CodeGuid", "text");

        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
    }
}
