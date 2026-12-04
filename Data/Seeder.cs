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
                Code = c.code, ProductCodeUser = c.code, ProductCodeRoot = c.code, ProductCodeBase = c.code,
                ProductLevelSys = "ROOTPRD", ProductType = "PRODUCT",
                Name = c.name, Uom = c.uom, Category = c.category, ProductGrpCode = c.category,
                BrandCode = "HYUNDAI", BrandName = "Hyundai Genuine",
                Barcode = "893" + Math.Abs(c.code.GetHashCode()).ToString().PadLeft(10, '0')[..10],
                CostPrice = c.cost, SalePrice = c.sale, MinStock = c.min, MaxStock = c.max,
                QtyEffSt = (c.min + c.max) / 2, VatRateCode = "VAT10", VatRate = 10m,
                ValConvert = 1m, FlagBuy = true, FlagSell = true, FlagActive = true,
                ProductOrigin = "Hàn Quốc / VN", ProductStd = "TCVN-OEM",
                CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-30)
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
                Note = "Nhập tồn đầu kỳ", RefNo = "HD-MUA-8801", RefNoSys = "SYS-ADJ-8801", RefType = "ADJUST",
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
                Note = "Xuất cho xưởng dịch vụ", RefNo = "RO-1205", RefNoSys = "SYS-RO-1205", RefType = "RO",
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

        if (!await db.Customers.AnyAsync())
        {
            db.Customers.AddRange(
                new Customer
                {
                    CustomerCodeSys = "CTMS.20260801.0001", CustomerCode = "NCC-HTC", CustomerName = "Công ty CP Hyundai Thành Công Việt Nam",
                    CustomerNameEn = "Hyundai Thanh Cong Vietnam JSC", CustomerType = "TOCHUC", CustomerTypeName = "Tổ chức",
                    CustomerGrpCode = "GRP-NCC", CustomerGrpName = "Nhà cung cấp chính hãng", CustomerSourceCode = "SRC-DIRECT", CustomerSourceNameActual = "Hợp đồng trực tiếp",
                    CustomerPhoneNo = "02437959999", CustomerMobilePhone = "0901000888", CustomerEmail = "supply@htc.vn",
                    CustomerAddress = "KCN Gián Khẩu, Gia Viễn, Ninh Bình", ProvinceCode = "NB", ProvinceName = "Ninh Bình", DistrictCode = "GV", DistrictName = "Gia Viễn", AreaCode = "MB", AreaName = "Miền Bắc",
                    Mst = "2700222111", TaxCode = "2700222111", BankCode = "VCB", BankName = "Vietcombank", BankAccountNo = "0011001234567",
                    RepresentName = "Nguyễn Anh Tuấn", RepresentPosition = "Giám đốc cung ứng", UserCodeOwner = "seed",
                    ContactName = "Trần Minh Đức", ContactPhone = "0912345678", ContactEmail = "duc.tm@htc.vn",
                    InvoiceCustomerName = "Trần Minh Đức", InvoiceOrgName = "Công ty CP Hyundai Thành Công Việt Nam",
                    InvoiceCustomerAddress = "KCN Gián Khẩu, Ninh Bình", InvoiceEmailSend = "hoadon@htc.vn",
                    FlagSupplier = true, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed"
                },
                new Customer
                {
                    CustomerCodeSys = "CTMS.20260801.0002", CustomerCode = "KH-XDV-HN", CustomerName = "Xưởng Dịch vụ Hyundai Hà Nội",
                    CustomerType = "TOCHUC", CustomerTypeName = "Tổ chức",
                    CustomerGrpCode = "GRP-DL", CustomerGrpName = "Đại lý / Xưởng dịch vụ", CustomerSourceCode = "SRC-INTERNAL", CustomerSourceNameActual = "Hệ thống đại lý",
                    CustomerMobilePhone = "0988111222", CustomerEmail = "xdv.hn@hyundai.vn",
                    CustomerAddress = "Số 141 Phạm Văn Đồng, Bắc Từ Liêm, Hà Nội", ProvinceCode = "HN", ProvinceName = "Hà Nội", DistrictCode = "BTL", DistrictName = "Bắc Từ Liêm", AreaCode = "MB", AreaName = "Miền Bắc",
                    Mst = "0106667778", TaxCode = "0106667778", RepresentName = "Lê Hoàng Nam", RepresentPosition = "Quản đốc xưởng", UserCodeOwner = "seed",
                    ContactName = "Lê Văn Nhận", ContactPhone = "0988111222", ContactEmail = "nhan.lv@hyundai.vn",
                    InvoiceCustomerName = "Lê Văn Nhận", InvoiceOrgName = "Xưởng Dịch vụ Hyundai Hà Nội",
                    InvoiceCustomerAddress = "141 Phạm Văn Đồng, Hà Nội", InvoiceEmailSend = "kt.xdvhn@hyundai.vn",
                    FlagDealer = true, FlagEndUser = true, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed"
                },
                new Customer
                {
                    CustomerCodeSys = "CTMS.20260801.0003", CustomerCode = "DL-HCM-01", CustomerName = "Đại lý Hyundai Miền Nam",
                    CustomerType = "TOCHUC", CustomerTypeName = "Tổ chức",
                    CustomerGrpCode = "GRP-DL", CustomerGrpName = "Đại lý / Xưởng dịch vụ", CustomerSourceCode = "SRC-PARTNER", CustomerSourceNameActual = "Đối tác chiến lược",
                    CustomerMobilePhone = "0909333444", CustomerEmail = "info@hyundaimiennam.vn",
                    CustomerAddress = "1374A Quốc lộ 1A, Quận 12, TP.HCM", ProvinceCode = "HCM", ProvinceName = "TP. Hồ Chí Minh", DistrictCode = "Q12", DistrictName = "Quận 12", AreaCode = "MN", AreaName = "Miền Nam",
                    Mst = "0312223334", TaxCode = "0312223334", BankName = "Techcombank", BankAccountNo = "19030099887766",
                    RepresentName = "Phạm Quốc Hưng", RepresentPosition = "Tổng giám đốc", UserCodeOwner = "seed",
                    ContactName = "Võ Thị Lan", ContactPhone = "0909333444", ContactEmail = "lan.vt@hyundaimiennam.vn",
                    InvoiceOrgName = "Đại lý Hyundai Miền Nam", InvoiceEmailSend = "hoadon@hyundaimiennam.vn",
                    FlagDealer = true, FlagShipper = true, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed"
                },
                new Customer
                {
                    CustomerCodeSys = "CTMS.20260801.0004", CustomerCode = "KH-LE-001", CustomerName = "Nguyễn Minh Anh",
                    CustomerType = "CANHAN", CustomerTypeName = "Cá nhân", CustomerGender = "female", CustomerDateOfBirth = "1992-05-15",
                    CustomerGrpCode = "GRP-LE", CustomerGrpName = "Khách hàng lẻ", CustomerSourceCode = "SRC-WEB", CustomerSourceNameActual = "Website",
                    CustomerMobilePhone = "0915888999", ContactName = "Nguyễn Minh Anh", ContactPhone = "0915888999", ContactEmail = "minhanh92@gmail.com",
                    CustomerAddress = "Cầu Giấy, Hà Nội", ProvinceCode = "HN", ProvinceName = "Hà Nội", DistrictCode = "CG", DistrictName = "Cầu Giấy", AreaCode = "MB", AreaName = "Miền Bắc",
                    GovIdType = "CCCD", GovIdTypeName = "Căn cước công dân", GovIdCardNo = "001192001234",
                    FlagEndUser = true, FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.InvCusReturns.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN") ?? await db.Warehouses.FirstOrDefaultAsync();
            var p = await db.Products.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (hn != null && p != null)
            {
                var cr = new InvCusReturn
                {
                    Code = "KH260816-001", InvInType = "CUSTOMERRETURN", WarehouseId = hn.Id,
                    CustomerCode = "KH-XDV-HN", CustomerCodeSys = "CTMS.20260801.0002", CustomerName = "Xưởng Dịch vụ Hyundai Hà Nội",
                    InvoiceNo = "0001205", RefNo = "PX260810-001", RefNoSys = "PX260810-001", RefType = "STOCKOUT",
                    Status = InvFormStatus.Pending, Remark = "Phiếu mẫu khách hàng trả thừa phụ tùng từ PX260810-001",
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-1)
                };
                var qty = 2m;
                var up = p.SalePrice;
                var valBefore = qty * up;
                var valVat = Math.Round(valBefore * 0.10m, 2);
                cr.Lines.Add(new InvCusReturnLine
                {
                    ProductId = p.Id, ProductCodeRoot = p.Code, ActualLocation = "KHO-HN-A1",
                    Qty = qty, UnitCode = p.Uom, UpCusReturn = up, UpCusReturnDesc = 0m,
                    VatRateCode = "VAT10", VatRate = 10m, ValCusReturn = valBefore, ValCusReturnDesc = 0m,
                    ValVat = valVat, ValCusReturnAfterDesc = valBefore + valVat, StatusDtl = "PENDING",
                    Remark = "Khách đổi lịch bảo dưỡng"
                });
                cr.TotalValCusReturn = valBefore;
                cr.TotalValCusReturnDesc = 0m;
                cr.TotalValVat = valVat;
                cr.TotalValCusReturnAfterDesc = valBefore + valVat;
                db.InvCusReturns.Add(cr);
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
            @"CREATE INDEX IF NOT EXISTS ""IX_InvReturnSupLines_ReturnSupId"" ON ""InvReturnSupLines"" (""ReturnSupId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvCusReturns"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvCusReturns"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL,
                ""InvInType"" TEXT NOT NULL DEFAULT 'CUSTOMERRETURN',
                ""WarehouseId"" INTEGER NOT NULL,
                ""CustomerCode"" TEXT NULL,
                ""CustomerCodeSys"" TEXT NULL,
                ""CustomerName"" TEXT NULL,
                ""OrderNoSys"" TEXT NULL,
                ""OrderNo"" TEXT NULL,
                ""OrderType"" TEXT NULL,
                ""InvoiceNo"" TEXT NULL,
                ""RefNoSys"" TEXT NULL,
                ""RefNo"" TEXT NULL,
                ""RefType"" TEXT NULL,
                ""TotalValCusReturn"" TEXT NOT NULL DEFAULT '0',
                ""TotalValCusReturnDesc"" TEXT NOT NULL DEFAULT '0',
                ""TotalValVat"" TEXT NOT NULL DEFAULT '0',
                ""TotalValCusReturnAfterDesc"" TEXT NOT NULL DEFAULT '0',
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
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
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvCusReturns_OrgId_Code"" ON ""InvCusReturns"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InvCusReturnLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvCusReturnLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CusReturnId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""ProductCodeRoot"" TEXT NULL,
                ""ActualLocation"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""UnitCode"" TEXT NULL,
                ""UpCusReturn"" TEXT NOT NULL DEFAULT '0',
                ""UpCusReturnDesc"" TEXT NOT NULL DEFAULT '0',
                ""VatRateCode"" TEXT NULL,
                ""VatRate"" TEXT NOT NULL DEFAULT '0',
                ""ValCusReturn"" TEXT NOT NULL DEFAULT '0',
                ""ValCusReturnDesc"" TEXT NOT NULL DEFAULT '0',
                ""ValVat"" TEXT NOT NULL DEFAULT '0',
                ""ValCusReturnAfterDesc"" TEXT NOT NULL DEFAULT '0',
                ""StatusDtl"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagLot"" INTEGER NOT NULL DEFAULT 0,
                ""FlagSerial"" INTEGER NOT NULL DEFAULT 0,
                ""LotNo"" TEXT NULL,
                ""SerialNo"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvCusReturnLines_CusReturnId"" ON ""InvCusReturnLines"" (""CusReturnId"")",
            @"CREATE TABLE IF NOT EXISTS ""Customers"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Customers"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CustomerCodeSys"" TEXT NOT NULL,
                ""CustomerCode"" TEXT NOT NULL,
                ""CustomerName"" TEXT NOT NULL,
                ""CustomerNameEn"" TEXT NULL,
                ""CustomerType"" TEXT NULL,
                ""CustomerTypeName"" TEXT NULL,
                ""CustomerGrpCode"" TEXT NULL,
                ""CustomerGrpName"" TEXT NULL,
                ""CustomerSourceCode"" TEXT NULL,
                ""CustomerSourceNameActual"" TEXT NULL,
                ""CustomerGender"" TEXT NULL,
                ""CustomerDateOfBirth"" TEXT NULL,
                ""CustomerPhoneNo"" TEXT NULL,
                ""CustomerMobilePhone"" TEXT NULL,
                ""CustomerEmail"" TEXT NULL,
                ""CustomerAddress"" TEXT NULL,
                ""ProvinceCode"" TEXT NULL,
                ""ProvinceName"" TEXT NULL,
                ""DistrictCode"" TEXT NULL,
                ""DistrictName"" TEXT NULL,
                ""WardCode"" TEXT NULL,
                ""WardName"" TEXT NULL,
                ""AreaCode"" TEXT NULL,
                ""AreaName"" TEXT NULL,
                ""GovIdType"" TEXT NULL,
                ""GovIdTypeName"" TEXT NULL,
                ""GovIdCardNo"" TEXT NULL,
                ""GovIdCardDate"" TEXT NULL,
                ""GovIdCardPlace"" TEXT NULL,
                ""TaxCode"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""BankCode"" TEXT NULL,
                ""BankName"" TEXT NULL,
                ""BankAccountNo"" TEXT NULL,
                ""RepresentName"" TEXT NULL,
                ""RepresentPosition"" TEXT NULL,
                ""UserCodeOwner"" TEXT NULL,
                ""ContactName"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""Fax"" TEXT NULL,
                ""Facebook"" TEXT NULL,
                ""InvoiceCustomerName"" TEXT NULL,
                ""InvoiceOrgName"" TEXT NULL,
                ""InvoiceCustomerAddress"" TEXT NULL,
                ""InvoiceEmailSend"" TEXT NULL,
                ""FlagDealer"" INTEGER NOT NULL DEFAULT 0,
                ""FlagSupplier"" INTEGER NOT NULL DEFAULT 0,
                ""FlagShipper"" INTEGER NOT NULL DEFAULT 0,
                ""FlagEndUser"" INTEGER NOT NULL DEFAULT 0,
                ""FlagBank"" INTEGER NOT NULL DEFAULT 0,
                ""FlagInsurrance"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""ListOfCustDynamicFieldValue"" TEXT NULL,
                ""CodeGuid"" TEXT NULL,
                ""DTimeUsed"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NULL,
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Customers_OrgId_CustomerCode"" ON ""Customers"" (""OrgId"", ""CustomerCode"")",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Customers_OrgId_CustomerCodeSys"" ON ""Customers"" (""OrgId"", ""CustomerCodeSys"")"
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

        await EnsureCols("Products", new[]
        {
            ("ProductCodeUser", "TEXT NULL"), ("ProductLevelSys", "TEXT NULL"), ("ProductType", "TEXT NOT NULL DEFAULT 'PRODUCT'"),
            ("ProductGrpCode", "TEXT NULL"), ("BrandCode", "TEXT NULL"), ("BrandName", "TEXT NULL"),
            ("ProductNameEn", "TEXT NULL"), ("ProductCodeNetwork", "TEXT NULL"), ("ProductCodeBase", "TEXT NULL"), ("ProductCodeRoot", "TEXT NULL"),
            ("FlagSerial", "INTEGER NOT NULL DEFAULT 0"), ("FlagLot", "INTEGER NOT NULL DEFAULT 0"),
            ("ValConvert", "TEXT NOT NULL DEFAULT '1'"), ("VatRateCode", "TEXT NULL"), ("VatRate", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagSell", "INTEGER NOT NULL DEFAULT 1"), ("FlagBuy", "INTEGER NOT NULL DEFAULT 1"),
            ("FlagFg", "INTEGER NOT NULL DEFAULT 0"), ("FlagActive", "INTEGER NOT NULL DEFAULT 1"),
            ("QtyEffSt", "INTEGER NOT NULL DEFAULT 0"),
            ("ProductStd", "TEXT NULL"), ("ProductExpiry", "TEXT NULL"), ("ProductQuyCach", "TEXT NULL"),
            ("ProductOrigin", "TEXT NULL"), ("ProductMnfUrl", "TEXT NULL"),
            ("ProductIntro", "TEXT NULL"), ("ProductUserGuide", "TEXT NULL"), ("ProductDrawing", "TEXT NULL"), ("Remark", "TEXT NULL"),
            ("Gtin", "TEXT NULL"), ("SsccType", "TEXT NULL"),
            ("ProductImagePathList", "TEXT NULL"), ("ProductFilePathList", "TEXT NULL"),
            ("ListOfPrdDynamicFieldValue", "TEXT NULL"), ("ListAttribute", "TEXT NULL"),
            ("CustomField1", "TEXT NULL"), ("CustomField2", "TEXT NULL"), ("CustomField3", "TEXT NULL"),
            ("CustomField4", "TEXT NULL"), ("CustomField5", "TEXT NULL"),
            ("CodeGuid", "TEXT NULL"), ("DTimeUsed", "TEXT NULL"),
            ("CreatedAt", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT NULL"),
            ("UpdatedAt", "TEXT NULL"), ("UpdatedBy", "TEXT NULL"), ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL")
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
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvReturnSupLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ReturnSupId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"ActualLocation\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyTotalOk\" numeric(18,2) NOT NULL DEFAULT 0, \"UpInv\" numeric(18,2) NOT NULL DEFAULT 0, \"UpIn\" numeric(18,2) NOT NULL DEFAULT 0, \"UpReturnSup\" numeric(18,2) NOT NULL DEFAULT 0, \"ValReturnSup\" numeric(18,2) NOT NULL DEFAULT 0, \"UnitCode\" text, \"StatusDtl\" text, \"Remark\" text, \"FlagLot\" boolean NOT NULL DEFAULT false, \"FlagSerial\" boolean NOT NULL DEFAULT false, \"LotNo\" text, \"SerialNo\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvCusReturns\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"InvInType\" text NOT NULL DEFAULT 'CUSTOMERRETURN', \"WarehouseId\" integer NOT NULL, \"CustomerCode\" text, \"CustomerCodeSys\" text, \"CustomerName\" text, \"OrderNoSys\" text, \"OrderNo\" text, \"OrderType\" text, \"InvoiceNo\" text, \"RefNoSys\" text, \"RefNo\" text, \"RefType\" text, \"TotalValCusReturn\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValCusReturnDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValVat\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValCusReturnAfterDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"ApprovedAt\" timestamp, \"ApprovedBy\" text, \"CancelledAt\" timestamp, \"CancelledBy\" text, \"Status\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text, \"PostedDocCode\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvCusReturns_OrgId_Code\" ON {S}.\"InvCusReturns\" (\"OrgId\", \"Code\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvCusReturnLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CusReturnId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"ProductCodeRoot\" text, \"ActualLocation\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"UnitCode\" text, \"UpCusReturn\" numeric(18,2) NOT NULL DEFAULT 0, \"UpCusReturnDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRateCode\" text, \"VatRate\" numeric(18,2) NOT NULL DEFAULT 0, \"ValCusReturn\" numeric(18,2) NOT NULL DEFAULT 0, \"ValCusReturnDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat\" numeric(18,2) NOT NULL DEFAULT 0, \"ValCusReturnAfterDesc\" numeric(18,2) NOT NULL DEFAULT 0, \"StatusDtl\" text, \"Remark\" text, \"FlagLot\" boolean NOT NULL DEFAULT false, \"FlagSerial\" boolean NOT NULL DEFAULT false, \"LotNo\" text, \"SerialNo\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE TABLE IF NOT EXISTS {S}.\"Customers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"CustomerCode\" text NOT NULL DEFAULT '', \"CustomerName\" text NOT NULL DEFAULT '', \"CustomerNameEn\" text, \"CustomerType\" text, \"CustomerTypeName\" text, \"CustomerGrpCode\" text, \"CustomerGrpName\" text, \"CustomerSourceCode\" text, \"CustomerSourceNameActual\" text, \"CustomerGender\" text, \"CustomerDateOfBirth\" text, \"CustomerPhoneNo\" text, \"CustomerMobilePhone\" text, \"CustomerEmail\" text, \"CustomerAddress\" text, \"ProvinceCode\" text, \"ProvinceName\" text, \"DistrictCode\" text, \"DistrictName\" text, \"WardCode\" text, \"WardName\" text, \"AreaCode\" text, \"AreaName\" text, \"GovIdType\" text, \"GovIdTypeName\" text, \"GovIdCardNo\" text, \"GovIdCardDate\" text, \"GovIdCardPlace\" text, \"TaxCode\" text, \"Mst\" text, \"BankCode\" text, \"BankName\" text, \"BankAccountNo\" text, \"RepresentName\" text, \"RepresentPosition\" text, \"UserCodeOwner\" text, \"ContactName\" text, \"ContactPhone\" text, \"ContactEmail\" text, \"Fax\" text, \"Facebook\" text, \"InvoiceCustomerName\" text, \"InvoiceOrgName\" text, \"InvoiceCustomerAddress\" text, \"InvoiceEmailSend\" text, \"FlagDealer\" boolean NOT NULL DEFAULT false, \"FlagSupplier\" boolean NOT NULL DEFAULT false, \"FlagShipper\" boolean NOT NULL DEFAULT false, \"FlagEndUser\" boolean NOT NULL DEFAULT false, \"FlagBank\" boolean NOT NULL DEFAULT false, \"FlagInsurrance\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"ListOfCustDynamicFieldValue\" text, \"CodeGuid\" text, \"DTimeUsed\" timestamp, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text, \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Customers_OrgId_CustomerCode\" ON {S}.\"Customers\" (\"OrgId\", \"CustomerCode\")",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Customers_OrgId_CustomerCodeSys\" ON {S}.\"Customers\" (\"OrgId\", \"CustomerCodeSys\")"
        };
        foreach (var t in new[] { "Warehouses", "Products", "Docs", "DocLines" })
            sql.Add($"ALTER TABLE {S}.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        void Add(string t, string col, string type) => sql.Add($"ALTER TABLE {S}.\"{t}\" ADD COLUMN IF NOT EXISTS \"{col}\" {type}");
        Add("Warehouses", "Keeper", "text");
        Add("Products", "Category", "text"); Add("Products", "Barcode", "text");
        Add("Products", "CostPrice", "numeric(18,2) NOT NULL DEFAULT 0"); Add("Products", "SalePrice", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("Products", "MaxStock", "integer NOT NULL DEFAULT 0");
        Add("Products", "ProductCodeUser", "text"); Add("Products", "ProductLevelSys", "text"); Add("Products", "ProductType", "text NOT NULL DEFAULT 'PRODUCT'");
        Add("Products", "ProductGrpCode", "text"); Add("Products", "BrandCode", "text"); Add("Products", "BrandName", "text");
        Add("Products", "ProductNameEn", "text"); Add("Products", "ProductCodeNetwork", "text"); Add("Products", "ProductCodeBase", "text"); Add("Products", "ProductCodeRoot", "text");
        Add("Products", "FlagSerial", "boolean NOT NULL DEFAULT false"); Add("Products", "FlagLot", "boolean NOT NULL DEFAULT false");
        Add("Products", "ValConvert", "numeric(18,4) NOT NULL DEFAULT 1"); Add("Products", "VatRateCode", "text"); Add("Products", "VatRate", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("Products", "FlagSell", "boolean NOT NULL DEFAULT true"); Add("Products", "FlagBuy", "boolean NOT NULL DEFAULT true");
        Add("Products", "FlagFg", "boolean NOT NULL DEFAULT false"); Add("Products", "FlagActive", "boolean NOT NULL DEFAULT true");
        Add("Products", "QtyEffSt", "integer NOT NULL DEFAULT 0");
        Add("Products", "ProductStd", "text"); Add("Products", "ProductExpiry", "text"); Add("Products", "ProductQuyCach", "text");
        Add("Products", "ProductOrigin", "text"); Add("Products", "ProductMnfUrl", "text");
        Add("Products", "ProductIntro", "text"); Add("Products", "ProductUserGuide", "text"); Add("Products", "ProductDrawing", "text"); Add("Products", "Remark", "text");
        Add("Products", "Gtin", "text"); Add("Products", "SsccType", "text");
        Add("Products", "ProductImagePathList", "text"); Add("Products", "ProductFilePathList", "text");
        Add("Products", "ListOfPrdDynamicFieldValue", "text"); Add("Products", "ListAttribute", "text");
        Add("Products", "CustomField1", "text"); Add("Products", "CustomField2", "text"); Add("Products", "CustomField3", "text");
        Add("Products", "CustomField4", "text"); Add("Products", "CustomField5", "text");
        Add("Products", "CodeGuid", "text"); Add("Products", "DTimeUsed", "timestamp");
        Add("Products", "CreatedAt", "timestamp NOT NULL DEFAULT now()"); Add("Products", "CreatedBy", "text");
        Add("Products", "UpdatedAt", "timestamp"); Add("Products", "UpdatedBy", "text"); Add("Products", "LogLuAt", "timestamp"); Add("Products", "LogLuBy", "text");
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
