using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

public static class Seeder
{
    public static string HashPassword(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("miniwms_salt:" + raw));
        return Convert.ToHexString(bytes);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);
        await TurboBSeeder.SeedAsync(db);
        await TurboBWave2Seeder.SeedAsync(db);
        await TurboBWave3Seeder.SeedAsync(db);
        await TurboBWave4Seeder.SeedAsync(db);
        await MiniWMS.Services.ApprovalMatrixService.EnsureSchemaAndSeedAsync(db);
        await MiniWMS.Services.AuditTrailService.EnsureSchemaAndSeedAsync(db);
        await MiniWMS.Services.LotGenealogyService.EnsureSchemaAndSeedAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo WMS", ApiKey = TenantContext.SeedKey(TenantContext.DefaultApiKey) });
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
            foreach (var p in prods)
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

            // Phiếu xuất lẻ đã APPROVE (không gắn RefNoSys/InvAudNo) làm phiếu gốc hợp lệ cho ExportCross
            var pxRoot = new StockDoc
            {
                Type = DocType.Out, FromWarehouseId = hn, Code = "PX260811-001", Status = DocStatus.Posted,
                Note = "Xuất bán trực tiếp kho HN (gốc xuất chéo)", InvType = "XUAT_BAN",
                CustomerCode = "KH-LE-001", PartnerName = "Nguyễn Minh Anh",
                CreatedBy = "seed", ApprovedBy = "seed", ApprovedAt = DateTime.Now.AddDays(-4),
                Date = DateTime.Now.AddDays(-4)
            };
            var p0 = prods[0];
            var rVal = 12m * p0.SalePrice;
            var rVat = Math.Round(rVal * 0.10m, 2);
            pxRoot.Lines.Add(new StockDocLine
            {
                ProductId = p0.Id, Quantity = 12, UnitPrice = p0.SalePrice, UpInv = p0.CostPrice, QtyInv = 175,
                UnitCode = p0.Uom, ActualLocation = "KHO-HN-A1", VatRate = 10m,
                ValBeforeVat = rVal, ValAfterDesc = rVal, ValVat = rVat, ValAfterVat = rVal + rVat, StatusDtl = "APPROVE"
            });
            pxRoot.TotalValBeforeVat = rVal; pxRoot.TotalValAfterDesc = rVal; pxRoot.TotalValVat = rVat; pxRoot.TotalValAfterVat = rVal + rVat;
            db.Docs.Add(pxRoot);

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
                    CustomerPhoneNo = "02437959999", CustomerMobilePhone = "0901000888", CustomerEmail = "supply@vinacore.vn",
                    CustomerAddress = "KCN Gián Khẩu, Gia Viễn, Ninh Bình", ProvinceCode = "NB", ProvinceName = "Ninh Bình", DistrictCode = "GV", DistrictName = "Gia Viễn", AreaCode = "MB", AreaName = "Miền Bắc",
                    Mst = "2700222111", TaxCode = "2700222111", BankCode = "VCB", BankName = "Vietcombank", BankAccountNo = "0011001234567",
                    RepresentName = "Nguyễn Anh Tuấn", RepresentPosition = "Giám đốc cung ứng", UserCodeOwner = "seed",
                    ContactName = "Trần Minh Đức", ContactPhone = "0912345678", ContactEmail = "duc.tm@vinacore.vn",
                    InvoiceCustomerName = "Trần Minh Đức", InvoiceOrgName = "Công ty CP Hyundai Thành Công Việt Nam",
                    InvoiceCustomerAddress = "KCN Gián Khẩu, Ninh Bình", InvoiceEmailSend = "hoadon@vinacore.vn",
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

        // ── Wave 3 Seed: Tồn Lô / Serial, Đơn hàng nguồn, Kiểm kê kho, Lô/Serial KH trả & Xuất chéo ──
        if (!await db.InvBalanceLots.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var hcm = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HCM");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pDauNhot = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-DAU-NHOT");
            if (hn != null && pLocDau != null && pDauNhot != null)
            {
                pLocDau.FlagLot = true;
                pDauNhot.FlagLot = true;
                db.InvBalanceLots.AddRange(
                    new InvBalanceLot { WarehouseId = hn.Id, InvCode = "KHO-HN-A1", ProductId = pLocDau.Id, ProductLotNo = "LOT-2607-A1", QtyTotalOk = 100m, QtyAvailOk = 100m, ProductionDate = DateTime.Today.AddMonths(-2), ExpiredDate = DateTime.Today.AddMonths(22) },
                    new InvBalanceLot { WarehouseId = hn.Id, InvCode = "KHO-HN-A2", ProductId = pLocDau.Id, ProductLotNo = "LOT-2608-B1", QtyTotalOk = 75m, QtyAvailOk = 75m, ProductionDate = DateTime.Today.AddMonths(-1), ExpiredDate = DateTime.Today.AddMonths(23) },
                    new InvBalanceLot { WarehouseId = hn.Id, InvCode = "KHO-HN-B1", ProductId = pDauNhot.Id, ProductLotNo = "LOT-NHOT-01", QtyTotalOk = 140m, QtyAvailOk = 140m, ProductionDate = DateTime.Today.AddMonths(-3), ExpiredDate = DateTime.Today.AddMonths(33) }
                );
                if (hcm != null)
                {
                    db.InvBalanceLots.Add(new InvBalanceLot { WarehouseId = hcm.Id, InvCode = "KHO-HCM-B1", ProductId = pLocDau.Id, ProductLotNo = "LOT-HCM-01", QtyTotalOk = 80m, QtyAvailOk = 80m, ProductionDate = DateTime.Today.AddMonths(-1), ExpiredDate = DateTime.Today.AddMonths(24) });
                }
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvBalanceSerials.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var pAcquy = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-ACQUY");
            var pLop = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOP");
            if (hn != null && pAcquy != null && pLop != null)
            {
                pAcquy.FlagSerial = true;
                pLop.FlagSerial = true;
                db.InvBalanceSerials.AddRange(
                    new InvBalanceSerial { WarehouseId = hn.Id, InvCode = "KHO-HN-A1", ProductId = pAcquy.Id, SerialNo = "SN-ACQUY-2608-001", Status = "AVAILABLE" },
                    new InvBalanceSerial { WarehouseId = hn.Id, InvCode = "KHO-HN-A1", ProductId = pAcquy.Id, SerialNo = "SN-ACQUY-2608-002", Status = "AVAILABLE" },
                    new InvBalanceSerial { WarehouseId = hn.Id, InvCode = "KHO-HN-A2", ProductId = pAcquy.Id, SerialNo = "SN-ACQUY-2608-003", Status = "AVAILABLE" },
                    new InvBalanceSerial { WarehouseId = hn.Id, InvCode = "KHO-HN-B1", ProductId = pLop.Id, SerialNo = "SN-LOP-2608-001", Status = "AVAILABLE" },
                    new InvBalanceSerial { WarehouseId = hn.Id, InvCode = "KHO-HN-B1", ProductId = pLop.Id, SerialNo = "SN-LOP-2608-002", Status = "AVAILABLE" }
                );
                await db.SaveChangesAsync();
            }
        }

        if (!await db.SalesOrders.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var hcm = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HCM");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pBugi = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-BUGI");
            var pMaPhanh = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-MA-PHANH-TR");
            var pAcquy = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-ACQUY");
            if (hn != null && pLocDau != null && pBugi != null)
            {
                var ro = new SalesOrder
                {
                    OrderNo = "RO-1205", OrderNoSys = "SYS-RO-1205", OrderType = "RO",
                    CustomerCode = "KH-XDV-HN", CustomerName = "Xưởng Dịch vụ Hyundai Hà Nội",
                    WarehouseId = hn.Id, Status = InvFormStatus.Approve, OrderDate = DateTime.Now.AddDays(-6),
                    Remark = "Lệnh sửa chữa bảo dưỡng định kỳ (đã xuất một phần tại PX260810-001)", CreatedBy = "seed"
                };
                ro.Lines.Add(new SalesOrderLine { ProductId = pLocDau.Id, UnitCode = pLocDau.Uom, QtyAppr = 40m, UpSell = pLocDau.SalePrice, Remark = "Đã xuất 25, còn 15" });
                ro.Lines.Add(new SalesOrderLine { ProductId = pBugi.Id, UnitCode = pBugi.Uom, QtyAppr = 30m, UpSell = pBugi.SalePrice, Remark = "Chưa xuất" });
                db.SalesOrders.Add(ro);
            }
            if (hcm != null && pMaPhanh != null && pAcquy != null)
            {
                var so = new SalesOrder
                {
                    OrderNo = "SO260815-001", OrderNoSys = "SYS-SO-260815-001", OrderType = "ORDERSO",
                    CustomerCode = "DL-HCM-01", CustomerName = "Đại lý Hyundai Miền Nam",
                    WarehouseId = hcm.Id, Status = InvFormStatus.Approve, OrderDate = DateTime.Now.AddDays(-3),
                    OrderCF01 = "HD-DL-2026/0815", OrderCF03 = "KMHCT41DBGU123456", BusinessGroupCode = "CN-MN",
                    ApprDTimeUTC = DateTime.Now.AddDays(-2), ApprBy = "seed",
                    Remark = "Đơn đặt hàng phụ tùng định kỳ đại lý miền Nam", CreatedBy = "seed"
                };
                so.Lines.Add(new SalesOrderLine { ProductId = pMaPhanh.Id, UnitCode = pMaPhanh.Uom, QtyAppr = 20m, UpSell = pMaPhanh.SalePrice });
                so.Lines.Add(new SalesOrderLine { ProductId = pAcquy.Id, UnitCode = pAcquy.Uom, QtyAppr = 10m, UpSell = pAcquy.SalePrice });
                db.SalesOrders.Add(so);
            }
            await db.SaveChangesAsync();
        }

        if (!await db.InvAudits.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pAcquy = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-ACQUY");
            if (hn != null && pLocDau != null && pAcquy != null)
            {
                var aud = new InvAudit
                {
                    Code = "KK260818-001", WarehouseId = hn.Id, Status = InvFormStatus.Pending,
                    Remark = "Kiểm kê định kỳ kho HN tháng 08/2026 (Lô + Serial)",
                    UserCodeCreate = "seed", UserNameCreate = "Hệ thống Seed", CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-1)
                };
                aud.Lines.Add(new InvAuditLine
                {
                    ProductId = pLocDau.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1",
                    QtyInit = 175m, QtyActual = 173m, UpAudit = pLocDau.CostPrice, ValAudit = 173m * pLocDau.CostPrice,
                    UnitCode = pLocDau.Uom, InventoryAction = "OUT", FlagExist = true, FlagAudit = true, StatusDtl = "PENDING"
                });
                aud.Lines.Add(new InvAuditLine
                {
                    ProductId = pAcquy.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1",
                    QtyInit = 3m, QtyActual = 3m, UpAudit = pAcquy.CostPrice, ValAudit = 3m * pAcquy.CostPrice,
                    UnitCode = pAcquy.Uom, InventoryAction = "NORMAL", FlagExist = true, FlagAudit = true, StatusDtl = "PENDING"
                });
                aud.Lots.Add(new InvAuditLot
                {
                    ProductId = pLocDau.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1",
                    ProductLotNo = "LOT-2607-A1", ProductLotNoActual = "LOT-2607-A1",
                    QtyInit = 100m, QtyActual = 98m, ProductionDate = DateTime.Today.AddMonths(-2), ExpiredDate = DateTime.Today.AddMonths(22),
                    FlagExist = true, InventoryAction = "OUT", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                aud.Lots.Add(new InvAuditLot
                {
                    ProductId = pLocDau.Id, InvCodeInit = "KHO-HN-A2", InvCodeActual = "KHO-HN-A2",
                    ProductLotNo = "LOT-2608-B1", ProductLotNoActual = "LOT-2608-B1",
                    QtyInit = 75m, QtyActual = 75m, ProductionDate = DateTime.Today.AddMonths(-1), ExpiredDate = DateTime.Today.AddMonths(23),
                    FlagExist = true, InventoryAction = "NORMAL", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                aud.Serials.Add(new InvAuditSerial
                {
                    ProductId = pAcquy.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1",
                    SerialNo = "SN-ACQUY-2608-001", SerialNoActual = "SN-ACQUY-2608-001",
                    FlagExist = true, IsChecked = true, InventoryAction = "NORMAL", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                aud.Serials.Add(new InvAuditSerial
                {
                    ProductId = pAcquy.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1",
                    SerialNo = "SN-ACQUY-2608-002", SerialNoActual = "SN-ACQUY-2608-002",
                    FlagExist = true, IsChecked = true, InventoryAction = "NORMAL", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                aud.Serials.Add(new InvAuditSerial
                {
                    ProductId = pAcquy.Id, InvCodeInit = "KHO-HN-A2", InvCodeActual = "KHO-HN-A2",
                    SerialNo = "SN-ACQUY-2608-003", SerialNoActual = "SN-ACQUY-2608-003",
                    FlagExist = true, IsChecked = false, InventoryAction = "NORMAL", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                db.InvAudits.Add(aud);
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvCusReturnLots.AnyAsync())
        {
            var cr = await db.InvCusReturns.FirstOrDefaultAsync();
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            if (cr != null && pLocDau != null)
            {
                db.InvCusReturnLots.Add(new InvCusReturnLot
                {
                    CusReturnId = cr.Id, ProductId = pLocDau.Id, InvCodeInActual = "KHO-HN-A1",
                    ProductLotNo = "LOT-2607-A1", Qty = 2m, ProductionDate = DateTime.Today.AddMonths(-2), ExpiredDate = DateTime.Today.AddMonths(22),
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.Docs.AnyAsync(d => d.InvType == "XUATCHEO"))
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            if (hn != null && pLocDau != null)
            {
                // Port 1:1 ExportCross (SaveAndAppr_Cheo): tách/đổi khách hàng từ phiếu xuất gốc PX260810-001 trên cùng kho xuất
                var pxc = new StockDoc
                {
                    Type = DocType.Out, FromWarehouseId = hn.Id, ToWarehouseId = null,
                    Code = "PXC260818-001", Status = DocStatus.Draft, InvType = "XUATCHEO",
                    InvOutNoRoot = "PX260811-001", CustomerCode = "DL-HCM-01", PartnerName = "Đại lý Hyundai Miền Nam",
                    InvCfCode01 = "XK-CHEO-001", InvCfCode02 = "CONT-CROSS-01", InvCfCode03 = "29C-777.88",
                    Note = "Phiếu xuất chéo tách từ PX260811-001 sang ĐL Miền Nam", CreatedBy = "seed", Date = DateTime.Now
                };
                var val = 5 * pLocDau.SalePrice;
                var vat = val * 0.10m;
                pxc.Lines.Add(new StockDocLine
                {
                    ProductId = pLocDau.Id, Quantity = 5, UnitPrice = pLocDau.SalePrice, UnitCode = pLocDau.Uom,
                    ActualLocation = "KHO-HN-A1", VatRate = 10m, ValBeforeVat = val, ValAfterDesc = val,
                    ValVat = vat, ValAfterVat = val + vat, StatusDtl = "PENDING"
                });
                pxc.TotalValBeforeVat = val;
                pxc.TotalValAfterDesc = val;
                pxc.TotalValVat = vat;
                pxc.TotalValAfterVat = val + vat;
                db.Docs.Add(pxc);
                await db.SaveChangesAsync();
            }
        }
        // ── Wave 4 Seed: Phiếu kiểm kê đang thực hiện (Action), Lịch sử giá vốn, Lệnh điều chuyển kho ──
        if (!await db.InvAudits.AnyAsync(a => a.Code == "KK260820-001"))
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var pBugi = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-BUGI");
            var pMaPhanh = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-MA-PHANH-TR");
            if (hn != null && pBugi != null && pMaPhanh != null)
            {
                var aud2 = new InvAudit
                {
                    Code = "KK260820-001", WarehouseId = hn.Id, Status = InvFormStatus.Approve,
                    Remark = "Kiểm kê đột xuất khu B kho HN (chờ Action xác nhận Đã kiểm)",
                    UserCodeCreate = "seed", UserNameCreate = "Hệ thống Seed", CreatedBy = "seed", CreatedAt = DateTime.Now.AddHours(-6),
                    ApprovedAt = DateTime.Now.AddHours(-5), ApprovedBy = "seed"
                };
                aud2.Lines.Add(new InvAuditLine
                {
                    ProductId = pBugi.Id, InvCodeInit = "KHO-HN-A1", InvCodeActual = "KHO-HN-A1",
                    QtyInit = 50m, QtyActual = 50m, UpAudit = pBugi.CostPrice, ValAudit = 50m * pBugi.CostPrice,
                    UnitCode = pBugi.Uom, InventoryAction = "NORMAL", FlagExist = true, FlagAudit = false, StatusDtl = "PENDING"
                });
                aud2.Lines.Add(new InvAuditLine
                {
                    ProductId = pMaPhanh.Id, InvCodeInit = "KHO-HN-B1", InvCodeActual = "KHO-HN-B1",
                    QtyInit = 30m, QtyActual = 32m, UpAudit = pMaPhanh.CostPrice, ValAudit = 32m * pMaPhanh.CostPrice,
                    UnitCode = pMaPhanh.Uom, InventoryAction = "IN", FlagExist = true, FlagAudit = false, StatusDtl = "PENDING"
                });
                db.InvAudits.Add(aud2);
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvCostPriceHists.AnyAsync(h => h.Remark == "Giá vốn bình quân gia quyền"))
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var hcm = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HCM");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pBugi = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-BUGI");
            var pAcquy = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-ACQUY");
            if (hn != null && pLocDau != null && pBugi != null)
            {
                var dOld = DateTime.Today.AddDays(-25);
                var dCur = DateTime.Today.AddDays(-5);
                db.InvCostPriceHists.AddRange(
                    new InvCostPriceHist
                    {
                        WarehouseId = hn.Id, InvCode = "KHO-HN", ProductId = pLocDau.Id, ProductCode = pLocDau.Code, ProductCodeUser = pLocDau.Code,
                        ProductName = pLocDau.Name, UnitCode = pLocDau.Uom, UnitName = pLocDau.Uom,
                        EffectDTimeUTC = dOld, UpInv = Math.Max(1m, pLocDau.CostPrice - 5_000m), FlagIsCurrent = false,
                        Remark = "Giá vốn đầu kỳ tháng trước", CreatedBy = "seed", LogLuBy = "seed", LogLuAt = dOld
                    },
                    new InvCostPriceHist
                    {
                        WarehouseId = hn.Id, InvCode = "KHO-HN", ProductId = pLocDau.Id, ProductCode = pLocDau.Code, ProductCodeUser = pLocDau.Code,
                        ProductName = pLocDau.Name, UnitCode = pLocDau.Uom, UnitName = pLocDau.Uom,
                        EffectDTimeUTC = dCur, UpInv = pLocDau.CostPrice, FlagIsCurrent = true,
                        Remark = "Giá vốn bình quân gia quyền", CreatedBy = "seed", LogLuBy = "seed", LogLuAt = dCur
                    },
                    new InvCostPriceHist
                    {
                        WarehouseId = hn.Id, InvCode = "KHO-HN", ProductId = pBugi.Id, ProductCode = pBugi.Code, ProductCodeUser = pBugi.Code,
                        ProductName = pBugi.Name, UnitCode = pBugi.Uom, UnitName = pBugi.Uom,
                        EffectDTimeUTC = dCur, UpInv = pBugi.CostPrice, FlagIsCurrent = true,
                        Remark = "Giá vốn hiện hành Bugi", CreatedBy = "seed", LogLuBy = "seed", LogLuAt = dCur
                    }
                );
                if (hcm != null && pAcquy != null)
                {
                    db.InvCostPriceHists.Add(new InvCostPriceHist
                    {
                        WarehouseId = hcm.Id, InvCode = "KHO-HCM", ProductId = pAcquy.Id, ProductCode = pAcquy.Code, ProductCodeUser = pAcquy.Code,
                        ProductName = pAcquy.Name, UnitCode = pAcquy.Uom, UnitName = pAcquy.Uom,
                        EffectDTimeUTC = dCur, UpInv = pAcquy.CostPrice, FlagIsCurrent = true,
                        Remark = "Giá vốn hiện hành kho HCM", CreatedBy = "seed", LogLuBy = "seed", LogLuAt = dCur
                    });
                }
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvMoveOrds.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var hcm = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HCM");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pBugi = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-BUGI");
            if (hn != null && hcm != null && pLocDau != null && pBugi != null)
            {
                var moPending = new InvMoveOrd
                {
                    Code = "DC260821-001", FromWarehouseId = hn.Id, ToWarehouseId = hcm.Id,
                    MoveOrdType = "CHUYEN_KHO", Status = InvFormStatus.Pending,
                    Remark = "Điều chuyển phụ tùng bảo dưỡng HN -> HCM (chờ duyệt)",
                    UserCodeCreate = "seed", UserNameCreate = "Hệ thống Seed",
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddHours(-12), LogLuBy = "seed", LogLuAt = DateTime.Now.AddHours(-12)
                };
                var v1 = 10m * pBugi.CostPrice;
                moPending.Lines.Add(new InvMoveOrdLine
                {
                    ProductId = pBugi.Id, InvCodeOut = "KHO-HN-A1", InvCodeIn = "KHO-HCM-B1",
                    Qty = 10m, UpMove = pBugi.CostPrice, ValMove = v1, VatRate = 0m, ValVat = 0m, ValAfterVat = v1,
                    UnitCode = pBugi.Uom, StatusDtl = "PENDING", Remark = "Xuất bổ sung tồn an toàn HCM"
                });

                var moApproved = new InvMoveOrd
                {
                    Code = "DC260819-001", FromWarehouseId = hn.Id, ToWarehouseId = hcm.Id,
                    MoveOrdType = "CHUYEN_KHO", Status = InvFormStatus.Approve,
                    Remark = "Điều chuyển Lọc dầu theo lô HN -> HCM",
                    UserCodeCreate = "seed", UserNameCreate = "Hệ thống Seed",
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-2),
                    ApprovedBy = "seed", ApprovedAt = DateTime.Now.AddDays(-2).AddHours(1),
                    PostedDocCode = "PC260819-001", LogLuBy = "seed", LogLuAt = DateTime.Now.AddDays(-2).AddHours(1)
                };
                var v2 = 5m * pLocDau.CostPrice;
                moApproved.Lines.Add(new InvMoveOrdLine
                {
                    ProductId = pLocDau.Id, InvCodeOut = "KHO-HN-A2", InvCodeIn = "KHO-HCM-B1",
                    Qty = 5m, UpMove = pLocDau.CostPrice, ValMove = v2, VatRate = 0m, ValVat = 0m, ValAfterVat = v2,
                    UnitCode = pLocDau.Uom, FlagLot = true, StatusDtl = "APPROVE"
                });
                moApproved.Lots.Add(new InvMoveOrdLot
                {
                    ProductId = pLocDau.Id, InvCodeOut = "KHO-HN-A2", InvCodeIn = "KHO-HCM-B1",
                    ProductLotNo = "LOT-2608-B1", Qty = 5m, Status = "APPROVE", LogLuBy = "seed", LogLuAt = DateTime.Now.AddDays(-2)
                });

                db.InvMoveOrds.AddRange(moPending, moApproved);
                await db.SaveChangesAsync();
            }
        }

        // ── Wave 5 Seed: Phiếu nhập nháp (Lô/Serial/QR), Hồ sơ đính kèm phiếu xuất ──
        if (!await db.Docs.AnyAsync(d => d.Code == "PN260822-001"))
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pAcquy = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-ACQUY");
            if (hn != null && pLocDau != null && pAcquy != null)
            {
                var pnDraft = new StockDoc
                {
                    Type = DocType.In, ToWarehouseId = hn.Id, Code = "PN260822-001", Status = DocStatus.Draft,
                    Note = "Nhập bổ sung Lọc dầu (Lô) & Ắc quy (Serial + QR)", RefNo = "PO-260822", RefNoSys = "SYS-PO-260822", RefType = "PURCHASE",
                    InvType = "NHAP_MUA", CustomerCode = "NCC-HTC", PartnerName = "Hyundai Thành Công",
                    UserDeliver = "Nguyễn Văn Giao", BusinessGroupCode = "CN-MB", FlagQr = true,
                    CreatedBy = "seed", Date = DateTime.Now
                };
                var v1 = 20m * pLocDau.CostPrice;
                var vat1 = v1 * 0.10m;
                pnDraft.Lines.Add(new StockDocLine
                {
                    ProductId = pLocDau.Id, Quantity = 20, UnitPrice = pLocDau.CostPrice, UnitCode = pLocDau.Uom,
                    ActualLocation = "KHO-HN-A1", VatRate = 10m, ValBeforeVat = v1, ValVat = vat1,
                    ValAfterDesc = v1 + vat1, ValAfterVat = v1 + vat1, FlagLot = true, LotNo = "LOT-2608-NEW", StatusDtl = "PENDING"
                });
                var v2 = 2m * pAcquy.CostPrice;
                var vat2 = v2 * 0.10m;
                pnDraft.Lines.Add(new StockDocLine
                {
                    ProductId = pAcquy.Id, Quantity = 2, UnitPrice = pAcquy.CostPrice, UnitCode = pAcquy.Uom,
                    ActualLocation = "KHO-HN-A1", VatRate = 10m, ValBeforeVat = v2, ValVat = vat2,
                    ValAfterDesc = v2 + vat2, ValAfterVat = v2 + vat2, FlagSerial = true, SerialNo = "SN-ACQUY-2608-901,SN-ACQUY-2608-902", StatusDtl = "PENDING"
                });
                pnDraft.TotalValBeforeVat = v1 + v2;
                pnDraft.TotalValVat = vat1 + vat2;
                pnDraft.TotalValAfterDesc = v1 + v2 + vat1 + vat2;
                pnDraft.TotalValAfterVat = pnDraft.TotalValAfterDesc;
                db.Docs.Add(pnDraft);
                await db.SaveChangesAsync();

                db.InvInLots.Add(new InvInLot
                {
                    DocId = pnDraft.Id, ProductId = pLocDau.Id, InvCodeInActual = "KHO-HN-A1",
                    ProductLotNo = "LOT-2608-NEW", Qty = 20m,
                    ProductionDate = DateTime.Today.AddDays(-10), ExpiredDate = DateTime.Today.AddMonths(24),
                    ValDateExpired = 730, Remark = "Lô nhập mới T8/2026", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                db.InvInSerials.AddRange(
                    new InvInSerial { DocId = pnDraft.Id, ProductId = pAcquy.Id, InvCodeInActual = "KHO-HN-A1", SerialNo = "SN-ACQUY-2608-901", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                    new InvInSerial { DocId = pnDraft.Id, ProductId = pAcquy.Id, InvCodeInActual = "KHO-HN-A1", SerialNo = "SN-ACQUY-2608-902", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed" }
                );
                db.InvInQrs.Add(new InvInQr
                {
                    DocId = pnDraft.Id, ProductId = pAcquy.Id, QrCode = "QR-HYUNDAI-ACQUY-901",
                    NetworkId = "MINI-WMS", BoxNo = "BOX-01", CanNo = "CAN-01", ProductLotNo = "LOT-AQ-08",
                    ShiftInCode = "CA-1", UserKcs = "KCS-01", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvOutAttachFiles.AnyAsync())
        {
            var px = await db.Docs.FirstOrDefaultAsync(d => d.Code == "PX260810-001");
            if (px != null)
            {
                db.InvOutAttachFiles.Add(new InvOutAttachFile
                {
                    DocId = px.Id, Idx = 1, AttachFileName = "BB_BanGiao_PX260810-001.pdf",
                    AttachFilePath = "/uploads/profiles/BB_BanGiao_PX260810-001.pdf",
                    AttachFileSpec = "application/pdf", FlagIsFilePath = true,
                    AttachFileDesc = "Biên bản bàn giao phụ tùng xưởng dịch vụ có ký nhận",
                    FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        // ── Wave 6 Seed: InvF_InventoryOutFG, Ser_RO, Map_UserInNotifyType, Mst_Brand, Prd_BOM & Combo StockDoc ──
        var soSeed = await db.SalesOrders.FirstOrDefaultAsync(s => s.OrderNo == "SO260815-001");
        if (soSeed != null && string.IsNullOrEmpty(soSeed.OrderCF01))
        {
            soSeed.OrderCF01 = "HD-DL-2026/0815";
            soSeed.OrderCF03 = "KMHCT41DBGU123456";
            soSeed.BusinessGroupCode = "CN-MN";
            soSeed.ApprDTimeUTC = soSeed.OrderDate.AddHours(2);
            soSeed.ApprBy = "seed";
            await db.SaveChangesAsync();
        }

        if (!await db.InvOutFgs.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pAcquy = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-ACQUY");
            if (hn != null && pLocDau != null && pAcquy != null)
            {
                var fg1 = new InvOutFg
                {
                    Code = "PXTP260825-001", Mst = "0100100100", FormOutType = "KHONG_MAVACH", InvOutType = "XUAT_TP_BAN",
                    InvCode = hn.Code, WarehouseId = hn.Id, PmType = "THEO_DON", Status = InvFormStatus.Pending,
                    InvFOutType = "BAN_LE", PlateNo = "29H-886.12", DriverName = "Nguyễn Văn Tài", DriverPhoneNo = "0912345678",
                    AgentCode = "DL-HN-01", CustomerName = "Đại lý Hyundai Giải Phóng", Remark = "Xuất thành phẩm theo đơn ngày 25/08",
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddHours(-4)
                };
                fg1.Lines.Add(new InvOutFgLine { ProductId = pLocDau.Id, PartCode = pLocDau.Code, PartName = pLocDau.Name, Qty = 15m, StatusDtl = "PENDING" });
                fg1.Lines.Add(new InvOutFgLine { ProductId = pAcquy.Id, PartCode = pAcquy.Code, PartName = pAcquy.Name, Qty = 4m, StatusDtl = "PENDING" });

                var fg2 = new InvOutFg
                {
                    Code = "PXTP260824-001", Mst = "0100100100", FormOutType = "MAVACH", InvOutType = "XUAT_TP_NOIBO",
                    InvCode = hn.Code, WarehouseId = hn.Id, PmType = "NOI_BO", Status = InvFormStatus.Approve,
                    InvFOutType = "DIEU_CHUYEN", PlateNo = "29C-551.09", DriverName = "Trần Minh Đức",
                    AgentCode = "DL-HCM-01", CustomerName = "Đại lý Hyundai Miền Nam", Remark = "Đã duyệt xuất kho thành phẩm",
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-1), ApprovedBy = "seed", ApprovedAt = DateTime.Now.AddDays(-1).AddHours(2)
                };
                fg2.Lines.Add(new InvOutFgLine { ProductId = pLocDau.Id, PartCode = pLocDau.Code, PartName = pLocDau.Name, Qty = 10m, StatusDtl = "APPROVE" });
                db.InvOutFgs.AddRange(fg1, fg2);
                await db.SaveChangesAsync();
            }
        }

        if (!await db.SerRos.AnyAsync())
        {
            db.SerRos.AddRange(
                new SerRo
                {
                    RoNoSys = "SYS-RO-1205", RoNo = "RO-1205", CustomerCodeSys = "KH-XDV-HN", CustomerCode = "KH-XDV-HN",
                    CustomerName = "Nguyễn Hoàng Nam", CustomerPhoneNo = "0988112233", PlateNo = "30H-456.78",
                    Vin = "RLU3S41BDPN001205", BrandCode = "HYUNDAI", ProductGrpCode = "SANTAFE", ProductGrpName = "Santa Fe 2024",
                    CreateName = "Lê Văn Cố Vấn", CheckInDTimeUTC = DateTime.Now.AddDays(-1), RoStatus = "INGARAGE",
                    FlagStop = false, FlagRoRepair = true, TotalValPart = 3_500_000m, TotalValService = 800_000m, TotalValRo = 4_300_000m,
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-1)
                },
                new SerRo
                {
                    RoNoSys = "SYS-RO-1206", RoNo = "RO-1206", CustomerCodeSys = "KH-DV-02", CustomerCode = "KH-DV-02",
                    CustomerName = "Phạm Thị Thu Hà", CustomerPhoneNo = "0977223344", PlateNo = "29A-789.01",
                    Vin = "RLU3S41BDPN001206", BrandCode = "HYUNDAI", ProductGrpCode = "TUCSON", ProductGrpName = "Tucson 2023",
                    CreateName = "Trần Quốc Bảo", CheckInDTimeUTC = DateTime.Now.AddHours(-6), RoStatus = "INGARAGE",
                    FlagStop = true, FlagRoRepair = true, Remark = "Tạm dừng chờ phụ tùng phanh",
                    TotalValPart = 2_200_000m, TotalValService = 500_000m, TotalValRo = 2_700_000m,
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddHours(-6)
                },
                new SerRo
                {
                    RoNoSys = "SYS-RO-1207", RoNo = "RO-1207", CustomerCodeSys = "KH-DV-03", CustomerCode = "KH-DV-03",
                    CustomerName = "Đỗ Minh Quân", CustomerPhoneNo = "0905667788", PlateNo = "51K-112.34",
                    Vin = "RLU3S41BDPN001207", BrandCode = "HYUNDAI", ProductGrpCode = "ACCENT", ProductGrpName = "Accent 2024",
                    CreateName = "Lê Văn Cố Vấn", CheckInDTimeUTC = DateTime.Now.AddDays(-3), RoStatus = "FINISH",
                    FlagStop = false, FlagRoRepair = true, TotalValPart = 1_400_000m, TotalValService = 450_000m, TotalValRo = 1_850_000m,
                    CreatedBy = "seed", CreatedAt = DateTime.Now.AddDays(-3)
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstNotifyTypes.AnyAsync())
        {
            db.MstNotifyTypes.AddRange(
                new MstNotifyType { NotifyType = "INV_IN", NotifyDesc = "Thông báo Nhập kho", DefaultActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstNotifyType { NotifyType = "INV_OUT", NotifyDesc = "Thông báo Xuất kho", DefaultActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstNotifyType { NotifyType = "INV_AUDIT", NotifyDesc = "Thông báo Kiểm kê", DefaultActive = false, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstNotifyType { NotifyType = "LOW_STOCK", NotifyDesc = "Cảnh báo Tồn tối thiểu", DefaultActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstManageNotifies.AnyAsync())
        {
            db.MstManageNotifies.AddRange(
                new MstManageNotify { UserCode = "kien.nguyen@hyundai.vn", UserName = "Nguyễn Trung Kiên", Mst = "0100100100", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstManageNotify { UserCode = "lan.tran@hyundai.vn", UserName = "Trần Ngọc Lan", Mst = "0100100100", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstManageNotify { UserCode = "nam.le@hyundai-mn.vn", UserName = "Lê Phương Nam", Mst = "0300300300", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MapUserInNotifyTypes.AnyAsync())
        {
            db.MapUserInNotifyTypes.AddRange(
                new MapUserInNotifyType { UserCode = "kien.nguyen@hyundai.vn", NotifyType = "INV_IN", FlagNotify = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MapUserInNotifyType { UserCode = "kien.nguyen@hyundai.vn", NotifyType = "LOW_STOCK", FlagNotify = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MapUserInNotifyType { UserCode = "nam.le@hyundai-mn.vn", NotifyType = "INV_IN", FlagNotify = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MapUserInNotifyType { UserCode = "nam.le@hyundai-mn.vn", NotifyType = "INV_OUT", FlagNotify = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstBrands.AnyAsync(b => b.BrandCode == "GENESIS"))
        {
            var existBrands = (await db.MstBrands.Select(b => b.BrandCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedBrands = new[]
            {
                new MstBrand { BrandCode = "HYUNDAI", NetworkId = "MINI-WMS", BrandName = "Hyundai Genuine", NetworkBrandCode = "HYUNDAI", Remark = "Phụ tùng chính hãng Hyundai", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstBrand { BrandCode = "MOBIS", NetworkId = "MINI-WMS", BrandName = "Hyundai Mobis", NetworkBrandCode = "MOBIS", Remark = "OEM Mobis Korea", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstBrand { BrandCode = "GENESIS", NetworkId = "MINI-WMS", BrandName = "Genesis Motor", NetworkBrandCode = "GENESIS", Remark = "Dòng xe sang Genesis", FlagActive = false, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            }.Where(b => !existBrands.Contains(b.BrandCode)).ToList();
            if (seedBrands.Count > 0) { db.MstBrands.AddRange(seedBrands); await db.SaveChangesAsync(); }
        }

        if (!await db.Products.AnyAsync(p => p.Code == "CB-BAO-DUONG-10K"))
        {
            var cb = new Product
            {
                Code = "CB-BAO-DUONG-10K", ProductCodeUser = "CB-BAO-DUONG-10K", ProductCodeRoot = "CB-BAO-DUONG-10K",
                ProductCodeBase = "CB-BAO-DUONG-10K", ProductLevelSys = "ROOTPRD", ProductType = "COMBO",
                Name = "Combo bảo dưỡng 10.000km", Uom = "bộ", Category = "Bảo dưỡng", ProductGrpCode = "Bảo dưỡng",
                BrandCode = "HYUNDAI", BrandName = "Hyundai Genuine", CostPrice = 605_000m, SalePrice = 990_000m,
                ValConvert = 1m, FlagBuy = true, FlagSell = true, FlagActive = true, CreatedBy = "seed", CreatedAt = DateTime.Now
            };
            db.Products.Add(cb);
            await db.SaveChangesAsync();

            var pLocDau = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-LOC-DAU");
            var pDauNhot = await db.Products.FirstOrDefaultAsync(p => p.Code == "PT-DAU-NHOT");
            if (pLocDau != null && pDauNhot != null)
            {
                db.PrdBoms.AddRange(
                    new PrdBom { ProductParentId = cb.Id, ProductCodeParent = cb.Code, ProductId = pLocDau.Id, ProductCode = pLocDau.Code, Qty = 1m, FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                    new PrdBom { ProductParentId = cb.Id, ProductCodeParent = cb.Code, ProductId = pDauNhot.Id, ProductCode = pDauNhot.Code, Qty = 4m, FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
                );
                await db.SaveChangesAsync();

                var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN");
                if (hn != null && !await db.Docs.AnyAsync(d => d.Code == "PX260825-CB1"))
                {
                    var pxCb = new StockDoc
                    {
                        Type = DocType.Out, FromWarehouseId = hn.Id, Code = "PX260825-CB1", Status = DocStatus.Posted,
                        InvType = "XUAT_BAN", CustomerCode = "KH-XDV-HN", PartnerName = "Xưởng DV Hà Nội",
                        Note = "Xuất combo bảo dưỡng 10.000km", CreatedBy = "seed", ApprovedBy = "seed",
                        ApprovedAt = DateTime.Now.AddHours(-2), Date = DateTime.Now.AddHours(-2)
                    };
                    pxCb.Lines.Add(new StockDocLine
                    {
                        ProductId = cb.Id, ProductCodeRoot = cb.Code, Quantity = 2, UnitPrice = cb.SalePrice,
                        UpInv = cb.CostPrice, QtyInv = 20, UnitCode = cb.Uom, ActualLocation = "KHO-HN-A1",
                        VatRate = 10m, ValBeforeVat = 2 * cb.SalePrice, ValAfterDesc = 2 * cb.SalePrice,
                        ValVat = 2 * cb.SalePrice * 0.1m, ValAfterVat = 2 * cb.SalePrice * 1.1m, StatusDtl = "APPROVE"
                    });
                    pxCb.Lines.Add(new StockDocLine
                    {
                        ProductId = pLocDau.Id, ProductCodeRoot = cb.Code, Quantity = 2, UnitPrice = pLocDau.SalePrice,
                        UpInv = pLocDau.CostPrice, QtyInv = 175, UnitCode = pLocDau.Uom, ActualLocation = "KHO-HN-A1",
                        VatRate = 10m, ValBeforeVat = 2 * pLocDau.SalePrice, ValAfterDesc = 2 * pLocDau.SalePrice,
                        ValVat = 2 * pLocDau.SalePrice * 0.1m, ValAfterVat = 2 * pLocDau.SalePrice * 1.1m, StatusDtl = "APPROVE", Remark = "Thành phần Combo CB-BAO-DUONG-10K"
                    });
                    pxCb.Lines.Add(new StockDocLine
                    {
                        ProductId = pDauNhot.Id, ProductCodeRoot = cb.Code, Quantity = 8, UnitPrice = pDauNhot.SalePrice,
                        UpInv = pDauNhot.CostPrice, QtyInv = 140, UnitCode = pDauNhot.Uom, ActualLocation = "KHO-HN-A1",
                        VatRate = 10m, ValBeforeVat = 8 * pDauNhot.SalePrice, ValAfterDesc = 8 * pDauNhot.SalePrice,
                        ValVat = 8 * pDauNhot.SalePrice * 0.1m, ValAfterVat = 8 * pDauNhot.SalePrice * 1.1m, StatusDtl = "APPROVE", Remark = "Thành phần Combo CB-BAO-DUONG-10K"
                    });
                    pxCb.TotalValBeforeVat = pxCb.Lines.Sum(l => l.ValBeforeVat);
                    pxCb.TotalValAfterDesc = pxCb.Lines.Sum(l => l.ValAfterDesc);
                    pxCb.TotalValVat = pxCb.Lines.Sum(l => l.ValVat);
                    pxCb.TotalValAfterVat = pxCb.Lines.Sum(l => l.ValAfterVat);
                    db.Docs.Add(pxCb);
                    await db.SaveChangesAsync();
                }
            }
        }

        // ── Wave 7 Seed Data ──
        if (!await db.MstNnts.AnyAsync())
        {
            db.MstNnts.AddRange(
                new MstNnt
                {
                    Mst = "0100100100", OrgIdRef = "ORG-HTV-01", NntFullName = "Công ty CP Giải pháp Kho vận MiniWMS",
                    NetworkId = "NET-MINIWMS-01", MstLevel = "1", ProvinceCode = "HN", DistrictCode = "CG",
                    DlCode = "DL-VN-01", NntAddress = "Tầng 8, Tòa nhà CIC, Cầu Giấy, Hà Nội",
                    NntMobile = "0904556677", NntPhone = "02437959999", NntFax = "02437958888",
                    PresentBy = "Nguyễn Trung Kiên", NntPosition = "Giám đốc điều hành", GovTaxId = "1010100",
                    ContactName = "Trần Ngọc Lan", ContactPhone = "0988111222", ContactEmail = "support@miniwms.vn",
                    Website = "https://miniwms.vn", BizType = "CO_PHAN", BizFieldCode = "LOGISTICS", BizSizeCode = "MEDIUM",
                    RegisterStatus = "APPROVED", TctStatus = "1", FlagActive = true, CreatedDate = DateTime.Now.AddDays(-60),
                    CreateBy = "seed", LogLuAt = DateTime.Now, LogLuBy = "seed"
                },
                new MstNnt
                {
                    Mst = "0300300300", OrgIdRef = "ORG-HCM-02", NntFullName = "Chi nhánh Kho vận Miền Nam",
                    NetworkId = "NET-MINIWMS-02", MstParent = "0100100100", MstLevel = "2", ProvinceCode = "HCM", DistrictCode = "Q12",
                    DlCode = "DL-VN-01", NntAddress = "1374A Quốc lộ 1A, Quận 12, TP.HCM",
                    NntMobile = "0909333444", NntPhone = "02838112233", PresentBy = "Lê Phương Nam", NntPosition = "Giám đốc chi nhánh",
                    ContactName = "Võ Thị Lan", ContactPhone = "0909333444", ContactEmail = "hcm@miniwms.vn",
                    BizType = "CO_PHAN", BizFieldCode = "AUTOMOTIVE", BizSizeCode = "LARGE",
                    RegisterStatus = "APPROVED", TctStatus = "1", FlagActive = true, CreatedDate = DateTime.Now.AddDays(-30),
                    CreateBy = "seed", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
            await db.SaveChangesAsync();
        }

        if (!await db.SysUsers.AnyAsync(u => u.UserCode == "kien.nguyen@hyundai.vn"))
        {
            var existUsers = (await db.SysUsers.Select(u => u.UserCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedUsers = new[]
            {
                new SysUser
                {
                    UserCode = "kien.nguyen@hyundai.vn", NetworkID = "NET-MINIWMS-01", UserName = "Nguyễn Trung Kiên",
                    UserPasswordHash = HashPassword(TenantContext.SeedKey("Skycic@123")), UserPassword = TurboBWave4Seeder.HashPassword(TenantContext.SeedKey("Skycic@123")),
                    PhoneNo = "0904556677", EMail = "kien.nguyen@hyundai.vn",
                    Mst = "0100100100", OrganCode = "0100100100", DepartmentCode = "IT", Position = "Quản trị hệ thống",
                    FlagSysAdmin = "1", FlagNNTAdmin = "1", OrgIdRef = "ORG-HTV-01", FlagActive = true,
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                },
                new SysUser
                {
                    UserCode = "lan.tran@hyundai.vn", NetworkID = "NET-MINIWMS-01", UserName = "Trần Ngọc Lan",
                    UserPasswordHash = HashPassword(TenantContext.SeedKey("Skycic@123")), UserPassword = TurboBWave4Seeder.HashPassword(TenantContext.SeedKey("Skycic@123")),
                    PhoneNo = "0988111222", EMail = "lan.tran@hyundai.vn",
                    Mst = "0100100100", OrganCode = "0100100100", DepartmentCode = "KHO", Position = "Thủ kho trưởng",
                    FlagNNTAdmin = "0", OrgIdRef = "ORG-HTV-01", FlagActive = true,
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                }
            }.Where(u => !existUsers.Contains(u.UserCode)).ToList();
            if (seedUsers.Count > 0) { db.SysUsers.AddRange(seedUsers); await db.SaveChangesAsync(); }
        }

        const string GlobalAdminWmsHash = "DD64863B00F00D36CFA51FB542D40548F82C3B2F2F542A23E1D37DA8DFD80D8B";
        const string GlobalAdminWmsLegacyHash = "226119ecc24da14e9f7fa5d7f47de5763048b7b05d13f4ac3e4de6f925150f53";
        var globalAdmins = new (string Email, string FullName, string Phone)[]
        {
            ("kientlt59@mmail.com", "Kien Admin", "0901000011"),
            ("kientlt59@gmail.com", "Kien Admin", "0901000014"),
            ("tltkien1705@gmail.com", "Kien TLT Admin", "0901000012"),
            ("vun75584@gmail.com", "Vu Admin", "0901000013")
        };
        foreach (var (email, fullName, phone) in globalAdmins)
        {
            var existingUser = await db.SysUsers.FirstOrDefaultAsync(
                u => u.UserCode.ToLower() == email || (u.EMail != null && u.EMail.ToLower() == email));
            if (existingUser is null)
            {
                db.SysUsers.Add(new SysUser
                {
                    UserCode = email,
                    NetworkID = "NET-MINIWMS-01",
                    UserName = fullName,
                    UserPasswordHash = GlobalAdminWmsHash,
                    UserPassword = GlobalAdminWmsLegacyHash,
                    PhoneNo = phone,
                    EMail = email,
                    Mst = "0100100100",
                    OrganCode = "0100100100",
                    DepartmentCode = "IT",
                    Position = "Quản trị hệ thống",
                    FlagSysAdmin = "1",
                    FlagNNTAdmin = "1",
                    OrgIdRef = "ORG-HTV-01",
                    SysOrgId = TenantContext.DefaultOrgId.ToString("D"),
                    FlagActive = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                });
            }
            else
            {
                existingUser.UserName = string.IsNullOrWhiteSpace(existingUser.UserName) ? fullName : existingUser.UserName;
                existingUser.EMail = string.IsNullOrWhiteSpace(existingUser.EMail) ? email : existingUser.EMail;
                existingUser.FlagSysAdmin = "1";
                existingUser.FlagNNTAdmin = "1";
                existingUser.FlagActive = true;
                existingUser.UserPasswordHash = GlobalAdminWmsHash;
                existingUser.UserPassword = GlobalAdminWmsLegacyHash;
                existingUser.LogLuAt = DateTime.UtcNow;
                existingUser.LogLuBy = "seed";
            }

            if (!await db.SysUserInGroups.AnyAsync(g => g.GroupCode == "SYS_ADMIN" && g.UserCode == email))
            {
                db.SysUserInGroups.Add(new SysUserInGroup
                {
                    GroupCode = "SYS_ADMIN",
                    UserCode = email,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                });
            }
        }
        await db.SaveChangesAsync();

        if (!await db.OsInosPackages.AnyAsync(p => p.PackageCode == "PKG-STARTER"))
        {
            var existPkgs = (await db.OsInosPackages.Select(p => p.PackageCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedPkgs = new[]
            {
                new OsInosPackage
                {
                    PackageCode = "PKG-STARTER", Name = "Gói Kho Chuẩn (Starter)", LicenseType = "YEARLY",
                    Subscription = "12 tháng", Price = 3_600_000m, IsDiscountable = true, FlagActive = true,
                    Description = "Quản lý tối đa 3 kho, 5 người dùng, nhập/xuất/kiểm kê cơ bản",
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                },
                new OsInosPackage
                {
                    PackageCode = "PKG-PRO", Name = "Gói Kho Chuyên Nghiệp (Pro)", LicenseType = "YEARLY",
                    Subscription = "12 tháng", Price = 7_200_000m, IsDiscountable = true, FlagActive = true,
                    Description = "Không giới hạn kho, quản lý Lô/Serial/QR, điều chuyển đa chi nhánh",
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                },
                new OsInosPackage
                {
                    PackageCode = "PKG-ENT", Name = "Gói Doanh Nghiệp (Enterprise)", LicenseType = "YEARLY",
                    Subscription = "12 tháng", Price = 15_000_000m, IsDiscountable = false, FlagActive = true,
                    Description = "Tích hợp ERP/DMS, phân quyền đa Network & SLA 24/7",
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                }
            }.Where(p => !existPkgs.Contains(p.PackageCode)).ToList();
            if (seedPkgs.Count > 0) { db.OsInosPackages.AddRange(seedPkgs); await db.SaveChangesAsync(); }
        }

        if (!await db.InosDiscountCodes.AnyAsync())
        {
            db.InosDiscountCodes.AddRange(
                new InosDiscountCode
                {
                    Code = "SKYCIC500K", DealerCode = "DL-VN-01", RemainQty = 50,
                    DiscountType = "Dispose", DiscountAmount = 500_000m,
                    Description = "Giảm trực tiếp 500.000đ cho khách hàng đăng ký mới",
                    Enabled = true, EffectDateFrom = DateTime.Today.AddMonths(-6), EffectDateTo = DateTime.Today.AddYears(2)
                },
                new InosDiscountCode
                {
                    Code = "VIP10PCT", DealerCode = "DL-VN-01", RemainQty = 20,
                    DiscountType = "Percent", DiscountAmount = 10m,
                    Description = "Giảm 10% tổng giá trị gói giải pháp",
                    Enabled = true, EffectDateFrom = DateTime.Today.AddMonths(-6), EffectDateTo = DateTime.Today.AddYears(2)
                });
            await db.SaveChangesAsync();
        }

        if (!await db.InosLicOrders.AnyAsync())
        {
            var ord = new InosLicOrder
            {
                OrderCode = "ORD-INOS-260801", OrgIdRef = "ORG-HTV-01", Mst = "0100100100",
                NetworkId = "NET-MINIWMS-01", CreateOrg = true, DiscountCode = "SKYCIC500K",
                DiscountAmount = 500_000m, TotalCost = 6_700_000m, PaymentCode = "PAY-260801",
                PaymentMethod = "VNPAY", PaymentStatusDesc = "Đã thanh toán qua VNPay", Status = "APPROVED",
                CreateDTime = DateTime.Now.AddDays(-15), ApproveDTime = DateTime.Now.AddDays(-15),
                CreateUserId = "kien.nguyen@hyundai.vn", Remark = "Gia hạn gói Kho Chuyên Nghiệp"
            };
            ord.Details.Add(new InosLicOrderDetail
            {
                LicId = "LIC-260801", PackageId = "PKG-PRO", PackageName = "Gói Kho Chuyên Nghiệp (Pro)",
                Qty = 1, UnitPrice = 7_200_000m, OrderType = "BUY"
            });
            db.InosLicOrders.Add(ord);
            await db.SaveChangesAsync();
        }

        if (!await db.MstBusinessGroups.AnyAsync())
        {
            db.MstBusinessGroups.AddRange(
                new MstBusinessGroup { BusinessType = "DV", BusinessGroupCode = "CN-MB", BusinessGroupName = "Chi nhánh Miền Bắc", FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstBusinessGroup { BusinessType = "DV", BusinessGroupCode = "CN-MT", BusinessGroupName = "Chi nhánh Miền Trung", FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstBusinessGroup { BusinessType = "DV", BusinessGroupCode = "CN-MN", BusinessGroupName = "Chi nhánh Miền Nam", FlagActive = true, CodeGuid = Guid.NewGuid().ToString("D"), LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvInFgs.AnyAsync())
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN") ?? await db.Warehouses.FirstOrDefaultAsync();
            var prods = await db.Products.OrderBy(p => p.Id).Take(2).ToListAsync();
            if (hn != null && prods.Count > 0)
            {
                var infg1 = new InvInFg
                {
                    Code = "PNTP260820-001", FormInType = "MAVACH", InvInType = "NHAP_TP",
                    DlCode = "DL-VN-01", Mst = "0100100100", InvCode = hn.Code, WarehouseId = hn.Id,
                    PmType = "TP_OEM", Status = InvFormStatus.Pending, Remark = "Nhập kho thành phẩm có mã vạch Serial",
                    CreatedAt = DateTime.Now.AddDays(-2), CreatedBy = "seed", LogLuAt = DateTime.Now, LogLuBy = "seed"
                };
                infg1.Lines.Add(new InvInFgLine
                {
                    ProductId = prods[0].Id, PartCode = prods[0].Code, PartName = prods[0].Name,
                    Qty = 3m, ProductionDate = DateTime.Today.AddDays(-10), StatusDtl = "PENDING",
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                infg1.Serials.AddRange(new[]
                {
                    new InvInFgSerial { ProductId = prods[0].Id, PartCode = prods[0].Code, SerialNo = "SN-FG-260820-01", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                    new InvInFgSerial { ProductId = prods[0].Id, PartCode = prods[0].Code, SerialNo = "SN-FG-260820-02", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                    new InvInFgSerial { ProductId = prods[0].Id, PartCode = prods[0].Code, SerialNo = "SN-FG-260820-03", Status = "PENDING", LogLuAt = DateTime.Now, LogLuBy = "seed" }
                });
                db.InvInFgs.Add(infg1);
                await db.SaveChangesAsync();
            }
        }

        // ── Wave 8 Seed Data (11 màn LoadData, AdminBase, CusReturn/LoadProduct, InvIn/LoadQRCode, Sys_Group, Mst_UserMapInventory) ──
        if (!await db.MstProvinces.AnyAsync(p => p.ProvinceCode == "HN"))
        {
            var existProvs = (await db.MstProvinces.Select(p => p.ProvinceCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedProvs = new[]
            {
                new MstProvince { ProvinceCode = "HN", ProvinceName = "Thành phố Hà Nội", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstProvince { ProvinceCode = "HCM", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstProvince { ProvinceCode = "NB", ProvinceName = "Tỉnh Ninh Bình", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstProvince { ProvinceCode = "DN", ProvinceName = "Thành phố Đà Nẵng", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            }.Where(p => !existProvs.Contains(p.ProvinceCode)).ToList();
            if (seedProvs.Count > 0) { db.MstProvinces.AddRange(seedProvs); await db.SaveChangesAsync(); }
        }

        if (!await db.MstDistricts.AnyAsync(d => d.DistrictCode == "CG"))
        {
            var existDists = (await db.MstDistricts.Select(d => d.DistrictCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedDists = new[]
            {
                new MstDistrict { DistrictCode = "CG", ProvinceCode = "HN", DistrictName = "Quận Cầu Giấy", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "HK", ProvinceCode = "HN", DistrictName = "Quận Hoàn Kiếm", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "Q1", ProvinceCode = "HCM", DistrictName = "Quận 1", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "Q12", ProvinceCode = "HCM", DistrictName = "Quận 12", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "TB", ProvinceCode = "HCM", DistrictName = "Quận Tân Bình", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstDistrict { DistrictCode = "GV", ProvinceCode = "NB", DistrictName = "Huyện Gia Viễn", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            }.Where(d => !existDists.Contains(d.DistrictCode)).ToList();
            if (seedDists.Count > 0) { db.MstDistricts.AddRange(seedDists); await db.SaveChangesAsync(); }
        }

        if (!await db.MstWards.AnyAsync())
        {
            db.MstWards.AddRange(
                new MstWard { WardCode = "P-DVH", NetworkId = "NET-MINIWMS-01", ProvinceCode = "HN", DistrictCode = "CG", WardName = "Phường Dịch Vọng Hậu", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstWard { WardCode = "P-NT", NetworkId = "NET-MINIWMS-01", ProvinceCode = "HN", DistrictCode = "CG", WardName = "Phường Nghĩa Tân", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstWard { WardCode = "P-HT", NetworkId = "NET-MINIWMS-01", ProvinceCode = "HN", DistrictCode = "HK", WardName = "Phường Hàng Trống", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstWard { WardCode = "P-BN", NetworkId = "NET-MINIWMS-01", ProvinceCode = "HCM", DistrictCode = "Q1", WardName = "Phường Bến Nghé", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstWard { WardCode = "P-13", NetworkId = "NET-MINIWMS-01", ProvinceCode = "HCM", DistrictCode = "TB", WardName = "Phường 13", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstWard { WardCode = "X-GK", NetworkId = "NET-MINIWMS-01", ProvinceCode = "NB", DistrictCode = "GV", WardName = "Xã Gia Tiến", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGovTaxIds.AnyAsync())
        {
            db.MstGovTaxIds.AddRange(
                new MstGovTaxId { GovTaxId = "1010500", NetworkId = "NET-MINIWMS-01", GovTaxIdParent = "1010000", GovTaxIdBuCode = "1010500", GovTaxIdBuPattern = "1010000.1010500", ProvinceCode = "HN", DistrictCode = "CG", GovTaxIdLevel = "2", GovTaxName = "Chi cục Thuế quận Cầu Giấy", Level = "DISTRICT", Address = "68 Nguyễn Phong Sắc, Cầu Giấy, Hà Nội", ContactEmail = "cct.caugiay@gdt.gov.vn", ContactPhone = "02437910001", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovTaxId { GovTaxId = "1010100", NetworkId = "NET-MINIWMS-01", GovTaxIdParent = "1010000", GovTaxIdBuCode = "1010100", GovTaxIdBuPattern = "1010000.1010100", ProvinceCode = "HN", DistrictCode = "HK", GovTaxIdLevel = "2", GovTaxName = "Chi cục Thuế quận Hoàn Kiếm", Level = "DISTRICT", Address = "885 Hồng Hà, Hoàn Kiếm, Hà Nội", ContactEmail = "cct.hoankiem@gdt.gov.vn", ContactPhone = "02438250002", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovTaxId { GovTaxId = "7010100", NetworkId = "NET-MINIWMS-01", GovTaxIdParent = "7010000", GovTaxIdBuCode = "7010100", GovTaxIdBuPattern = "7010000.7010100", ProvinceCode = "HCM", DistrictCode = "Q1", GovTaxIdLevel = "2", GovTaxName = "Chi cục Thuế quận 1", Level = "DISTRICT", Address = "8 Nguyễn Văn Thủ, Quận 1, TP.HCM", ContactEmail = "cct.q1@gdt.gov.vn", ContactPhone = "02838220003", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovTaxId { GovTaxId = "7011300", NetworkId = "NET-MINIWMS-01", GovTaxIdParent = "7010000", GovTaxIdBuCode = "7011300", GovTaxIdBuPattern = "7010000.7011300", ProvinceCode = "HCM", DistrictCode = "TB", GovTaxIdLevel = "2", GovTaxName = "Chi cục Thuế quận Tân Bình", Level = "DISTRICT", Address = "450 Trường Chinh, Tân Bình, TP.HCM", ContactEmail = "cct.tanbinh@gdt.gov.vn", ContactPhone = "02838420004", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovTaxId { GovTaxId = "3700500", NetworkId = "NET-MINIWMS-01", GovTaxIdParent = "3700000", GovTaxIdBuCode = "3700500", GovTaxIdBuPattern = "3700000.3700500", ProvinceCode = "NB", DistrictCode = "GV", GovTaxIdLevel = "2", GovTaxName = "Chi cục Thuế khu vực Gia Viễn - Nho Quan", Level = "DISTRICT", Address = "TT Me, Gia Viễn, Ninh Bình", ContactEmail = "cct.giavien@gdt.gov.vn", ContactPhone = "02293868005", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysGroups.AnyAsync(g => g.GroupCode == "GRP-ADMIN"))
        {
            var existGroups = (await db.SysGroups.Select(g => g.GroupCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedGroups = new[]
            {
                new SysGroup { GroupCode = "GRP-ADMIN", GroupName = "Nhóm Quản trị hệ thống", Mst = "0100100100", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysGroup { GroupCode = "GRP-KHO", GroupName = "Nhóm Thủ kho & Điều phối", Mst = "0100100100", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            }.Where(g => !existGroups.Contains(g.GroupCode)).ToList();
            if (seedGroups.Count > 0) { db.SysGroups.AddRange(seedGroups); await db.SaveChangesAsync(); }
        }

        if (!await db.SysObjects.AnyAsync(o => o.ObjectCode == "MENU_INV_IN"))
        {
            var existObjs = (await db.SysObjects.Select(o => o.ObjectCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seedObjs = new[]
            {
                new SysObject { ObjectCode = "MENU_INV_IN", ObjectName = "Quản lý phiếu nhập kho", ServiceCode = "INV", ObjectType = "MENU", FlagExecModal = false, FlagActive = true, FunctionCodesCsv = "FUNC_INV_IN_GET,FUNC_INV_IN_SAVE,FUNC_INV_IN_APPR", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "MENU_INV_OUT", ObjectName = "Quản lý phiếu xuất kho", ServiceCode = "INV", ObjectType = "MENU", FlagExecModal = false, FlagActive = true, FunctionCodesCsv = "FUNC_INV_OUT_GET,FUNC_INV_OUT_SAVE,FUNC_INV_OUT_APPR", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "MENU_SYS_GROUP", ObjectName = "Quản trị nhóm người dùng", ServiceCode = "SYS", ObjectType = "MENU", FlagExecModal = false, FlagActive = true, FunctionCodesCsv = "FUNC_SYS_GROUP_GET,FUNC_SYS_GROUP_SAVE", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "MENU_MST_PRODUCT", ObjectName = "Danh mục hàng hóa / phụ tùng", ServiceCode = "MST", ObjectType = "MENU", FlagExecModal = false, FlagActive = true, FunctionCodesCsv = "FUNC_MST_PRODUCT_GET", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "BTN_NHAP_KHO_DUYET", ObjectName = "Nút duyệt phiếu nhập kho", ServiceCode = "INV", ObjectType = "BUTTON", FlagExecModal = true, FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "BTN_XUAT_KHO_DUYET", ObjectName = "Nút duyệt phiếu xuất kho", ServiceCode = "INV", ObjectType = "BUTTON", FlagExecModal = true, FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "BTN_NHOM_ND_GAN_ND_CAP_NHAT", ObjectName = "Nút gán người dùng vào nhóm", ServiceCode = "SYS", ObjectType = "BUTTON", FlagExecModal = true, FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "BTN_PHAN_QUYEN_KHO_GAN_NGUOI_DUNG", ObjectName = "Nút phân quyền kho người dùng", ServiceCode = "MST", ObjectType = "BUTTON", FlagExecModal = true, FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                // FUNC objects (ẩn trên UI GetSysObject khi lọc ObjectType != "FUNC", tự động mở rộng khi lưu MENU)
                new SysObject { ObjectCode = "FUNC_INV_IN_GET", ObjectName = "API Xem phiếu nhập", ServiceCode = "INV", ObjectType = "FUNC", ParentMenuCode = "MENU_INV_IN", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_INV_IN_SAVE", ObjectName = "API Lưu phiếu nhập", ServiceCode = "INV", ObjectType = "FUNC", ParentMenuCode = "MENU_INV_IN", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_INV_IN_APPR", ObjectName = "API Duyệt phiếu nhập", ServiceCode = "INV", ObjectType = "FUNC", ParentMenuCode = "MENU_INV_IN", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_INV_OUT_GET", ObjectName = "API Xem phiếu xuất", ServiceCode = "INV", ObjectType = "FUNC", ParentMenuCode = "MENU_INV_OUT", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_INV_OUT_SAVE", ObjectName = "API Lưu phiếu xuất", ServiceCode = "INV", ObjectType = "FUNC", ParentMenuCode = "MENU_INV_OUT", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_INV_OUT_APPR", ObjectName = "API Duyệt phiếu xuất", ServiceCode = "INV", ObjectType = "FUNC", ParentMenuCode = "MENU_INV_OUT", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_SYS_GROUP_GET", ObjectName = "API Xem nhóm ND", ServiceCode = "SYS", ObjectType = "FUNC", ParentMenuCode = "MENU_SYS_GROUP", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_SYS_GROUP_SAVE", ObjectName = "API Lưu nhóm ND", ServiceCode = "SYS", ObjectType = "FUNC", ParentMenuCode = "MENU_SYS_GROUP", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysObject { ObjectCode = "FUNC_MST_PRODUCT_GET", ObjectName = "API Tra cứu hàng hóa", ServiceCode = "MST", ObjectType = "FUNC", ParentMenuCode = "MENU_MST_PRODUCT", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            }.Where(o => !existObjs.Contains(o.ObjectCode)).ToList();
            if (seedObjs.Count > 0) { db.SysObjects.AddRange(seedObjs); await db.SaveChangesAsync(); }
        }

        if (!await db.SysUserInGroups.AnyAsync(x => x.GroupCode == "GRP-ADMIN" && x.UserCode == "kien.nguyen@hyundai.vn"))
        {
            db.SysUserInGroups.AddRange(
                new SysUserInGroup { GroupCode = "GRP-ADMIN", UserCode = "kien.nguyen@hyundai.vn", Mst = "0100100100", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysUserInGroup { GroupCode = "GRP-KHO", UserCode = "lan.tran@hyundai.vn", Mst = "0100100100", LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysAccesses.AnyAsync(x => x.GroupCode == "GRP-ADMIN"))
        {
            var adminCodes = new[]
            {
                "MENU_INV_IN", "FUNC_INV_IN_GET", "FUNC_INV_IN_SAVE", "FUNC_INV_IN_APPR",
                "MENU_INV_OUT", "FUNC_INV_OUT_GET", "FUNC_INV_OUT_SAVE", "FUNC_INV_OUT_APPR",
                "MENU_SYS_GROUP", "FUNC_SYS_GROUP_GET", "FUNC_SYS_GROUP_SAVE",
                "MENU_MST_PRODUCT", "FUNC_MST_PRODUCT_GET",
                "BTN_NHAP_KHO_DUYET", "BTN_XUAT_KHO_DUYET", "BTN_NHOM_ND_GAN_ND_CAP_NHAT", "BTN_PHAN_QUYEN_KHO_GAN_NGUOI_DUNG"
            };
            db.SysAccesses.AddRange(adminCodes.Select(c => new SysAccess { GroupCode = "GRP-ADMIN", ObjectCode = c, LogLuAt = DateTime.Now, LogLuBy = "seed" }));
            db.SysAccesses.AddRange(new[]
            {
                new SysAccess { GroupCode = "GRP-KHO", ObjectCode = "MENU_INV_IN", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysAccess { GroupCode = "GRP-KHO", ObjectCode = "FUNC_INV_IN_GET", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysAccess { GroupCode = "GRP-KHO", ObjectCode = "FUNC_INV_IN_SAVE", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysAccess { GroupCode = "GRP-KHO", ObjectCode = "FUNC_INV_IN_APPR", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new SysAccess { GroupCode = "GRP-KHO", ObjectCode = "BTN_NHAP_KHO_DUYET", LogLuAt = DateTime.Now, LogLuBy = "seed" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.MstUserMapInventories.AnyAsync(x => x.UserCode == "kien.nguyen@hyundai.vn" && x.InvCode == "KHO-HN"))
        {
            db.MstUserMapInventories.AddRange(
                new MstUserMapInventory { OrgIdRef = "ORG-HTV-01", UserCode = "kien.nguyen@hyundai.vn", InvCode = "KHO-HN", Remark = "Quản lý toàn quyền kho HN", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstUserMapInventory { OrgIdRef = "ORG-HTV-01", UserCode = "lan.tran@hyundai.vn", InvCode = "KHO-HN", Remark = "Thủ kho chính HN", LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstUserMapInventory { OrgIdRef = "ORG-HTV-01", UserCode = "kien.nguyen@hyundai.vn", InvCode = "KHO-HCM", Remark = "Giám sát kho HCM", LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        // ── Wave 9 Seed Data (CustomerType, GovIDType, CustomerInArea, Inv_InventorySecret, Approved InvInFG) ──
        if (!await db.MstCustomerTypes.AnyAsync())
        {
            db.MstCustomerTypes.AddRange(
                new MstCustomerType { CustomerType = "CANHAN", NetworkId = "NET-MINIWMS-01", CustomerTypeName = "Cá nhân", CustomerTypeDesc = "Khách hàng cá nhân", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstCustomerType { CustomerType = "TOCHUC", NetworkId = "NET-MINIWMS-01", CustomerTypeName = "Tổ chức", CustomerTypeDesc = "Doanh nghiệp / Đại lý / NCC", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGovIdTypes.AnyAsync())
        {
            db.MstGovIdTypes.AddRange(
                new MstGovIdType { GovIdType = "CCCD", NetworkId = "NET-MINIWMS-01", GovIdTypeName = "Căn cước công dân", Remark = "12 chữ số", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovIdType { GovIdType = "CMND", NetworkId = "NET-MINIWMS-01", GovIdTypeName = "Chứng minh nhân dân", Remark = "9 hoặc 12 số", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovIdType { GovIdType = "HC", NetworkId = "NET-MINIWMS-01", GovIdTypeName = "Hộ chiếu", Remark = "Passport", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstGovIdType { GovIdType = "GPKD", NetworkId = "NET-MINIWMS-01", GovIdTypeName = "Giấy phép kinh doanh", Remark = "Dành cho tổ chức", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstCustomerInAreas.AnyAsync())
        {
            var custs = await db.Customers.OrderBy(c => c.Id).Take(3).ToListAsync();
            foreach (var c in custs)
            {
                if (!string.IsNullOrWhiteSpace(c.AreaCode))
                    db.MstCustomerInAreas.Add(new MstCustomerInArea
                    {
                        CustomerCodeSys = c.CustomerCodeSys,
                        AreaCode = c.AreaCode,
                        NetworkId = "NET-MINIWMS-01",
                        LogLuAt = DateTime.Now,
                        LogLuBy = "seed"
                    });
            }
            await db.SaveChangesAsync();
        }

        if (!await db.InvInventorySecrets.AnyAsync())
        {
            var secrets = new List<InvInventorySecret>();
            for (int i = 1; i <= 12; i++)
            {
                var sn = $"SN-SEC-2608-{i:000}";
                var sec = $"SEC{100000 + i * 7919}";
                secrets.Add(new InvInventorySecret
                {
                    SerialNo = sn,
                    NetworkId = "NET-MINIWMS-01",
                    Mst = "0100100100",
                    OrgIdRef = "ORG-HTV-01",
                    GenTimesNo = i <= 6 ? "GEN-2608-01" : "GEN-2608-02",
                    SecretNo = sec,
                    QrSerialNo = $"{sn}|{sec}",
                    FlagMap = i <= 8,
                    FlagUsed = i <= 4,
                    Remark = i <= 4 ? "Đã xuất in tem đợt 1" : "Tem bí mật sẵn sàng cấp phát",
                    LogLuAt = DateTime.Now.AddDays(-i),
                    LogLuBy = "seed"
                });
            }
            db.InvInventorySecrets.AddRange(secrets);
            await db.SaveChangesAsync();
        }

        if (!await db.InvInFgs.AnyAsync(x => x.Code == "PNTP260821-002"))
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN") ?? await db.Warehouses.FirstOrDefaultAsync();
            var prods = await db.Products.OrderBy(p => p.Id).Take(3).ToListAsync();
            if (hn != null && prods.Count >= 2)
            {
                var infgAppr = new InvInFg
                {
                    Code = "PNTP260821-002", FormInType = "KHONG_MAVACH", InvInType = "NHAP_TP",
                    DlCode = "DL-VN-01", Mst = "0100100100", InvCode = hn.Code, WarehouseId = hn.Id,
                    PmType = "TP_OEM", Status = InvFormStatus.Approve, Remark = "Phiếu nhập thành phẩm đã duyệt (báo cáo tổng hợp)",
                    CreatedAt = DateTime.Now.AddDays(-1), CreatedBy = "seed",
                    ApprovedAt = DateTime.Now.AddDays(-1).AddHours(1), ApprovedBy = "seed",
                    LogLuAt = DateTime.Now.AddDays(-1).AddHours(1), LogLuBy = "seed"
                };
                infgAppr.Lines.Add(new InvInFgLine
                {
                    ProductId = prods[0].Id, PartCode = prods[0].Code, PartName = prods[0].Name,
                    Qty = 25m, ProductionDate = DateTime.Today.AddDays(-5), StatusDtl = "APPROVE",
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                infgAppr.Lines.Add(new InvInFgLine
                {
                    ProductId = prods[1].Id, PartCode = prods[1].Code, PartName = prods[1].Name,
                    Qty = 12m, ProductionDate = DateTime.Today.AddDays(-5), StatusDtl = "APPROVE",
                    LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                db.InvInFgs.Add(infgAppr);
                await db.SaveChangesAsync();
            }
        }

        // ── Wave 10 Seed Data (Mst_SSCCType, Product_CustomField, Approved InvOutFG cho RptInvF_InventoryOutFGSum) ──
        if (!await db.MstSsccTypes.AnyAsync())
        {
            db.MstSsccTypes.AddRange(
                new MstSsccType { SsccType = "PALLET", NetworkId = "NET-MINIWMS-01", SsccTypeName = "Pallet tiêu chuẩn", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstSsccType { SsccType = "THUNG", NetworkId = "NET-MINIWMS-01", SsccTypeName = "Thùng carton lớn", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new MstSsccType { SsccType = "HOP", NetworkId = "NET-MINIWMS-01", SsccTypeName = "Hộp đóng gói lẻ", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.ProductCustomFields.AnyAsync())
        {
            db.ProductCustomFields.AddRange(
                new ProductCustomField { ProductCustomFieldCode = "CustomField1", NetworkId = "NET-MINIWMS-01", ProductCustomFieldName = "Mã OEM nhà máy", DbPhysicalType = "TEXT", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new ProductCustomField { ProductCustomFieldCode = "CustomField2", NetworkId = "NET-MINIWMS-01", ProductCustomFieldName = "Trọng lượng (kg)", DbPhysicalType = "NUMBER", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new ProductCustomField { ProductCustomFieldCode = "CustomField3", NetworkId = "NET-MINIWMS-01", ProductCustomFieldName = "Ngày kiểm định", DbPhysicalType = "DATE", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new ProductCustomField { ProductCustomFieldCode = "CustomField4", NetworkId = "NET-MINIWMS-01", ProductCustomFieldName = "Hạn lưu kho", DbPhysicalType = "DATETIME", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" },
                new ProductCustomField { ProductCustomFieldCode = "CustomField5", NetworkId = "NET-MINIWMS-01", ProductCustomFieldName = "Ghi chú kỹ thuật", DbPhysicalType = "TEXT", FlagActive = true, LogLuAt = DateTime.Now, LogLuBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvOutFgs.AnyAsync(x => x.Code == "PXTP260822-002"))
        {
            var hn = await db.Warehouses.FirstOrDefaultAsync(w => w.Code == "KHO-HN") ?? await db.Warehouses.FirstOrDefaultAsync();
            var prods = await db.Products.OrderBy(p => p.Id).Take(2).ToListAsync();
            if (hn != null && prods.Count >= 2)
            {
                var outFgAppr = new InvOutFg
                {
                    Code = "PXTP260822-002", FormOutType = "KHONG_MAVACH", InvOutType = "XUAT_TP",
                    DlCode = "DL-VN-01", Mst = "0100100100", InvCode = hn.Code, WarehouseId = hn.Id,
                    PmType = "TP_OEM", AgentCode = "DL-HN-01", CustomerName = "Đại lý Hyundai Phạm Văn Đồng",
                    Status = InvFormStatus.Approve, Remark = "Phiếu xuất thành phẩm đã duyệt (báo cáo tổng hợp)",
                    CreatedAt = DateTime.Now.AddDays(-1), CreatedBy = "seed",
                    ApprovedAt = DateTime.Now.AddDays(-1).AddHours(2), ApprovedBy = "seed",
                    LogLuAt = DateTime.Now.AddDays(-1).AddHours(2), LogLuBy = "seed"
                };
                outFgAppr.Lines.Add(new InvOutFgLine
                {
                    ProductId = prods[0].Id, PartCode = prods[0].Code, PartName = prods[0].Name,
                    Qty = 8m, StatusDtl = "APPROVE", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                outFgAppr.Lines.Add(new InvOutFgLine
                {
                    ProductId = prods[1].Id, PartCode = prods[1].Code, PartName = prods[1].Name,
                    Qty = 5m, StatusDtl = "APPROVE", LogLuAt = DateTime.Now, LogLuBy = "seed"
                });
                db.InvOutFgs.Add(outFgAppr);
                await db.SaveChangesAsync();
            }
        }
        await TurboBWave5Seeder.SeedAsync(db);
        await TurboBWave6Seeder.SeedAsync(db);
        await TurboBWave7Seeder.SeedAsync(db);
        await TurboBWave8Seeder.SeedAsync(db);
        await WmsClosingSeeder.SeedAsync(db);
        await SeedEnterpriseRichDataAsync(db);
    }

    /// <summary>
    /// Bổ sung dữ liệu mẫu doanh nghiệp Việt Nam phong phú và idempotent (5+ kho, 18+ mã hàng, 10+ đối tác, 12+ phiếu kho, chứng từ Media).
    /// Kiểm tra trùng theo mã duy nhất nên hoàn toàn an toàn khi chạy lại trên SQLite và Neon Postgres.
    /// </summary>
    private static async Task SeedEnterpriseRichDataAsync(AppDbContext db)
    {
        var now = DateTime.Now;

        // 1. Bổ sung đủ 5+ Kho hàng (HN, HCM, DN, HP, CT) + đồng bộ Mst_Inventory
        var extraWhs = new (string code, string name, string addr, string keeper)[]
        {
            ("KHO-DN", "Kho Phụ tùng Đà Nẵng", "KCN Hòa Khánh, Liên Chiểu, Đà Nẵng", "Nguyễn Văn Hải"),
            ("KHO-HP", "Kho Phụ tùng Hải Phòng", "KCN VSIP Thủy Nguyên, Hải Phòng", "Phạm Thị Minh"),
            ("KHO-CT", "Kho Phụ tùng Cần Thơ", "KCN Trà Nóc 1, Bình Thủy, Cần Thơ", "Lê Hoàng Phúc"),
        };
        var existWhCodes = (await db.Warehouses.Select(w => w.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var addedWh = false;
        foreach (var w in extraWhs)
        {
            if (existWhCodes.Contains(w.code)) continue;
            db.Warehouses.Add(new Warehouse { Code = w.code, Name = w.name, Address = w.addr, Keeper = w.keeper });
            existWhCodes.Add(w.code);
            addedWh = true;
        }
        if (addedWh) await db.SaveChangesAsync();

        var existMstInvs = (await db.MstInventories.Select(i => i.InvCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var addedMstInv = false;
        foreach (var w in extraWhs)
        {
            if (existMstInvs.Contains(w.code)) continue;
            db.MstInventories.Add(new MstInventory
            {
                InvCode = w.code, InvName = w.name, InvLevelType = "CAP1", InvType = "KHOCHINH",
                InvAddress = w.addr, InvContactName = w.keeper, FlagInOut = true, FlagActive = true,
                LogLuAt = now, LogLuBy = "seed"
            });
            existMstInvs.Add(w.code);
            addedMstInv = true;
        }
        if (addedMstInv) await db.SaveChangesAsync();

        // 2. Bổ sung 20+ SKU phụ tùng thực tế (giữ nguyên toàn bộ SKU cũ)
        var extraProds = new (string code, string name, string uom, string cat, string brand, decimal cost, decimal sale, int min, int max)[]
        {
            ("PT-LOC-GIO-CABIN", "Lọc gió cabin than hoạt tính", "cái", "Bảo dưỡng", "HYUNDAI", 145_000m, 260_000m, 15, 150),
            ("PT-BO-AM-HY", "Bộ ly hợp / Lá côn Hyundai", "bộ", "Truyền động", "MOBIS", 2_450_000m, 3_600_000m, 5, 40),
            ("PT-GIAM-XOC-TR", "Giảm xóc trước chính hãng", "cái", "Gầm xe", "MOBIS", 1_650_000m, 2_450_000m, 8, 60),
            ("PT-BOM-NUOC", "Bơm nước làm mát động cơ", "cái", "Làm mát", "HYUNDAI", 1_120_000m, 1_750_000m, 6, 50),
            ("PT-CAM-BIEN-OX", "Cảm biến Oxy khí thải", "cái", "Điện", "HYUNDAI", 890_000m, 1_420_000m, 10, 70),
        };
        var existProdCodes = (await db.Products.Select(p => p.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var addedProd = false;
        foreach (var p in extraProds)
        {
            if (existProdCodes.Contains(p.code)) continue;
            db.Products.Add(new Product
            {
                Code = p.code, ProductCodeUser = p.code, ProductCodeRoot = p.code, ProductCodeBase = p.code,
                ProductLevelSys = "ROOTPRD", ProductType = "PRODUCT",
                Name = p.name, Uom = p.uom, Category = p.cat, ProductGrpCode = p.cat,
                BrandCode = p.brand, BrandName = p.brand == "MOBIS" ? "Hyundai Mobis" : "Hyundai Genuine",
                Barcode = "893" + Math.Abs(p.code.GetHashCode()).ToString().PadLeft(10, '0')[..10],
                CostPrice = p.cost, SalePrice = p.sale, MinStock = p.min, MaxStock = p.max,
                QtyEffSt = (p.min + p.max) / 2, VatRateCode = "VAT10", VatRate = 10m,
                ValConvert = 1m, FlagBuy = true, FlagSell = true, FlagActive = true,
                ProductOrigin = "Hàn Quốc", ProductStd = "OEM-HYUNDAI",
                CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed", CreatedAt = now.AddDays(-20)
            });
            existProdCodes.Add(p.code);
            addedProd = true;
        }
        if (addedProd) await db.SaveChangesAsync();

        // 3. Bổ sung 10+ Nhà cung cấp & Khách hàng đại lý toàn quốc
        var extraCusts = new (string code, string sys, string name, string grp, string grpName, string prov, string provName, string phone, string tax, bool sup, bool dealer, bool endUser)[]
        {
            ("NCC-BOSCH", "CTMS.20260801.0005", "Công ty TNHH Robert Bosch Việt Nam", "GRP-NCC", "Nhà cung cấp OEM", "HCM", "TP. Hồ Chí Minh", "02862583690", "0305123456", true, false, false),
            ("NCC-DENSO", "CTMS.20260801.0006", "Công ty TNHH Denso Việt Nam", "GRP-NCC", "Nhà cung cấp OEM", "HN", "Hà Nội", "02439516888", "0101567890", true, false, false),
            ("DL-DN-01", "CTMS.20260801.0007", "Đại lý Hyundai Sông Hàn - Đà Nẵng", "GRP-DL", "Đại lý / Xưởng dịch vụ", "DN", "Đà Nẵng", "02363789111", "0401234567", false, true, false),
            ("DL-HP-01", "CTMS.20260801.0008", "Đại lý Hyundai Đất Cảng - Hải Phòng", "GRP-DL", "Đại lý / Xưởng dịch vụ", "HP", "Hải Phòng", "02253666777", "0201765432", false, true, false),
            ("DL-CT-01", "CTMS.20260801.0009", "Đại lý Hyundai Tây Đô - Cần Thơ", "GRP-DL", "Đại lý / Xưởng dịch vụ", "CT", "Cần Thơ", "02923888999", "1801122334", false, true, false),
            ("KH-GARAGE-02", "CTMS.20260801.0010", "Garage Ô tô Minh Phát Auto", "GRP-LE", "Khách hàng Garage", "HN", "Hà Nội", "0912999444", "0108999444", false, false, true),
        };
        var existCustCodes = (await db.Customers.Select(c => c.CustomerCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var addedCust = false;
        foreach (var c in extraCusts)
        {
            if (existCustCodes.Contains(c.code)) continue;
            db.Customers.Add(new Customer
            {
                CustomerCodeSys = c.sys, CustomerCode = c.code, CustomerName = c.name,
                CustomerType = "TOCHUC", CustomerTypeName = "Tổ chức",
                CustomerGrpCode = c.grp, CustomerGrpName = c.grpName,
                CustomerSourceCode = c.sup ? "SRC-DIRECT" : "SRC-PARTNER",
                CustomerSourceNameActual = c.sup ? "Hợp đồng cung ứng" : "Hệ thống đại lý",
                ProvinceCode = c.prov, ProvinceName = c.provName,
                CustomerMobilePhone = c.phone, TaxCode = c.tax, Mst = c.tax,
                FlagSupplier = c.sup, FlagDealer = c.dealer, FlagEndUser = c.endUser, FlagActive = true,
                CodeGuid = Guid.NewGuid().ToString("D"), CreatedBy = "seed", CreatedAt = now.AddDays(-15)
            });
            existCustCodes.Add(c.code);
            addedCust = true;
        }
        if (addedCust) await db.SaveChangesAsync();

        // 4. Bổ sung các phiếu Nhập / Xuất / Chuyển kho đa kho (12+ phiếu cả Posted & Draft)
        var whMap = (await db.Warehouses.ToListAsync()).ToDictionary(w => w.Code, StringComparer.OrdinalIgnoreCase);
        var prodList = await db.Products.OrderBy(p => p.Id).ToListAsync();
        var existDocCodes = (await db.Docs.Select(d => d.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (prodList.Count >= 10 && whMap.TryGetValue("KHO-DN", out var whDn) && whMap.TryGetValue("KHO-HP", out var whHp) && whMap.TryGetValue("KHO-CT", out var whCt) && whMap.TryGetValue("KHO-HN", out var whHn) && whMap.TryGetValue("KHO-HCM", out var whHcm))
        {
            StockDoc MakeIn(string code, Warehouse wh, string supCode, string supName, DocStatus status, int daysAgo, params (int idx, int qty)[] lines)
            {
                var d = new StockDoc
                {
                    Type = DocType.In, ToWarehouseId = wh.Id, Code = code, Status = status,
                    InvType = "NHAP_MUA", CustomerCode = supCode, PartnerName = supName,
                    InvoiceNo = "HD" + code[^5..], InvoiceDate = now.AddDays(-daysAgo).Date, InvoiceSign = "1C26THT",
                    Note = $"Nhập phụ tùng định kỳ về {wh.Name}",
                    CreatedBy = "seed", Date = now.AddDays(-daysAgo),
                    ApprovedBy = status == DocStatus.Posted ? "seed" : null,
                    ApprovedAt = status == DocStatus.Posted ? now.AddDays(-daysAgo).AddHours(1) : null
                };
                foreach (var (idx, qty) in lines)
                {
                    var p = prodList[idx % prodList.Count];
                    var valBefore = qty * p.CostPrice;
                    var valVat = Math.Round(valBefore * 0.10m, 2);
                    d.Lines.Add(new StockDocLine
                    {
                        ProductId = p.Id, Quantity = qty, UnitPrice = p.CostPrice, UnitCode = p.Uom,
                        ActualLocation = $"{wh.Code}-A1", VatRate = 10m, ValBeforeVat = valBefore,
                        ValVat = valVat, ValAfterDesc = valBefore + valVat, ValAfterVat = valBefore + valVat,
                        StatusDtl = status == DocStatus.Posted ? "APPROVE" : "PENDING"
                    });
                }
                d.TotalValBeforeVat = d.Lines.Sum(l => l.ValBeforeVat);
                d.TotalValVat = d.Lines.Sum(l => l.ValVat);
                d.TotalValAfterDesc = d.Lines.Sum(l => l.ValAfterDesc);
                d.TotalValAfterVat = d.TotalValAfterDesc;
                return d;
            }

            StockDoc MakeOut(string code, Warehouse wh, string custCode, string custName, string refNo, string refType, DocStatus status, int daysAgo, params (int idx, int qty)[] lines)
            {
                var d = new StockDoc
                {
                    Type = DocType.Out, FromWarehouseId = wh.Id, Code = code, Status = status,
                    InvType = "XUAT_BAN", CustomerCode = custCode, PartnerName = custName,
                    RefNo = refNo, RefNoSys = "SYS-" + refNo, RefType = refType,
                    Note = $"Xuất phụ tùng từ {wh.Name} cho {custName}",
                    CreatedBy = "seed", Date = now.AddDays(-daysAgo),
                    ApprovedBy = status == DocStatus.Posted ? "seed" : null,
                    ApprovedAt = status == DocStatus.Posted ? now.AddDays(-daysAgo).AddHours(1) : null
                };
                foreach (var (idx, qty) in lines)
                {
                    var p = prodList[idx % prodList.Count];
                    var valBefore = qty * p.SalePrice;
                    var valVat = Math.Round(valBefore * 0.10m, 2);
                    d.Lines.Add(new StockDocLine
                    {
                        ProductId = p.Id, Quantity = qty, UnitPrice = p.SalePrice, UpInv = p.CostPrice, QtyInv = 100,
                        UnitCode = p.Uom, ActualLocation = $"{wh.Code}-A1", VatRate = 10m, ValBeforeVat = valBefore,
                        ValVat = valVat, ValAfterDesc = valBefore, ValAfterVat = valBefore + valVat,
                        StatusDtl = status == DocStatus.Posted ? "APPROVE" : "PENDING"
                    });
                }
                d.TotalValBeforeVat = d.Lines.Sum(l => l.ValBeforeVat);
                d.TotalValVat = d.Lines.Sum(l => l.ValVat);
                d.TotalValAfterDesc = d.Lines.Sum(l => l.ValAfterDesc);
                d.TotalValAfterVat = d.Lines.Sum(l => l.ValAfterVat);
                return d;
            }

            var newDocs = new List<StockDoc>();
            void TryAdd(StockDoc doc) { if (!existDocCodes.Contains(doc.Code)) { newDocs.Add(doc); existDocCodes.Add(doc.Code); } }

            // Nhập kho ĐN, HP, CT (có cả mặt hàng cố ý dưới MinStock để hiển thị cảnh báo thật trên Dashboard)
            TryAdd(MakeIn("PN260805-003", whDn, "NCC-BOSCH", "Robert Bosch Việt Nam", DocStatus.Posted, 12,
                (0, 85), (1, 60), (2, 45), (5, 22), (8, 5), (15, 35)));
            TryAdd(MakeIn("PN260807-004", whHp, "NCC-DENSO", "Denso Việt Nam", DocStatus.Posted, 10,
                (0, 70), (3, 90), (4, 150), (7, 3), (9, 25), (16, 18)));
            TryAdd(MakeIn("PN260809-005", whCt, "NCC-HTC", "Hyundai Thành Công", DocStatus.Posted, 8,
                (0, 65), (1, 50), (6, 20), (10, 40), (11, 55), (17, 20)));
            TryAdd(MakeIn("PN260822-006", whHn, "NCC-BOSCH", "Robert Bosch Việt Nam", DocStatus.Draft, 1,
                (15, 40), (18, 25), (19, 30)));
            TryAdd(MakeIn("PN260823-007", whDn, "NCC-HTC", "Hyundai Thành Công", DocStatus.Draft, 0,
                (8, 20), (16, 10)));

            // Xuất kho ĐN, HP, HCM
            TryAdd(MakeOut("PX260814-002", whDn, "DL-DN-01", "Đại lý Hyundai Sông Hàn", "SO260820-002", "ORDERSO", DocStatus.Posted, 4,
                (0, 15), (5, 8)));
            TryAdd(MakeOut("PX260816-003", whHcm, "DL-HCM-01", "Đại lý Hyundai Miền Nam", "SO260815-001", "ORDERSO", DocStatus.Posted, 3,
                (1, 18), (2, 12), (4, 25)));
            TryAdd(MakeOut("PX260819-004", whHp, "DL-HP-01", "Đại lý Hyundai Đất Cảng", "RO-1208", "RO", DocStatus.Posted, 2,
                (3, 15), (9, 6)));
            TryAdd(MakeOut("PX260823-005", whHn, "KH-GARAGE-02", "Garage Ô tô Minh Phát Auto", "SO260823-003", "ORDERSO", DocStatus.Draft, 0,
                (0, 10), (1, 10)));

            // Điều chuyển kho đã ghi sổ từ HN -> CT
            TryAdd(new StockDoc
            {
                Type = DocType.Transfer, FromWarehouseId = whHn.Id, ToWarehouseId = whCt.Id, Code = "PC260815-002",
                Status = DocStatus.Posted, Note = "Điều chuyển bổ sung phụ tùng gầm cho Cần Thơ",
                CreatedBy = "seed", ApprovedBy = "seed", ApprovedAt = now.AddDays(-5), Date = now.AddDays(-5),
                Lines =
                {
                    new StockDocLine { ProductId = prodList[1].Id, Quantity = 20, UnitPrice = prodList[1].CostPrice, UnitCode = prodList[1].Uom, StatusDtl = "APPROVE" },
                    new StockDocLine { ProductId = prodList[10].Id, Quantity = 15, UnitPrice = prodList[10].CostPrice, UnitCode = prodList[10].Uom, StatusDtl = "APPROVE" }
                }
            });

            if (newDocs.Count > 0)
            {
                db.Docs.AddRange(newDocs);
                await db.SaveChangesAsync();
            }
        }

        // 5. Bổ sung Đơn hàng bán SO & Lệnh RO mẫu để Modal Xuất kho có nhiều chứng từ chọn
        if (!await db.SalesOrders.AnyAsync(o => o.OrderNo == "SO260820-002") && whMap.TryGetValue("KHO-DN", out var dnWh) && prodList.Count >= 6)
        {
            var so2 = new SalesOrder
            {
                OrderNo = "SO260820-002", OrderNoSys = "SYS-SO-260820-002", OrderType = "ORDERSO",
                CustomerCode = "DL-DN-01", CustomerName = "Đại lý Hyundai Sông Hàn - Đà Nẵng",
                WarehouseId = dnWh.Id, Status = InvFormStatus.Approve, OrderDate = now.AddDays(-3),
                OrderCF01 = "HD-DL-DN-2026/08", OrderCF03 = "KMHCT41DBGU889900", BusinessGroupCode = "CN-MT",
                ApprDTimeUTC = now.AddDays(-2), ApprBy = "seed", Remark = "Đơn đặt hàng phụ tùng miền Trung", CreatedBy = "seed"
            };
            so2.Lines.Add(new SalesOrderLine { ProductId = prodList[0].Id, UnitCode = prodList[0].Uom, QtyAppr = 30m, UpSell = prodList[0].SalePrice });
            so2.Lines.Add(new SalesOrderLine { ProductId = prodList[5].Id, UnitCode = prodList[5].Uom, QtyAppr = 16m, UpSell = prodList[5].SalePrice });
            so2.Lines.Add(new SalesOrderLine { ProductId = prodList[8].Id, UnitCode = prodList[8].Uom, QtyAppr = 6m, UpSell = prodList[8].SalePrice });
            db.SalesOrders.Add(so2);

            var ro2 = new SalesOrder
            {
                OrderNo = "RO-1208", OrderNoSys = "SYS-RO-1208", OrderType = "RO",
                CustomerCode = "DL-HP-01", CustomerName = "Đại lý Hyundai Đất Cảng - Hải Phòng",
                WarehouseId = whMap.TryGetValue("KHO-HP", out var hpWh) ? hpWh.Id : dnWh.Id,
                Status = InvFormStatus.Approve, OrderDate = now.AddDays(-2),
                Remark = "Lệnh sửa chữa bảo dưỡng cấp 40.000km", CreatedBy = "seed"
            };
            ro2.Lines.Add(new SalesOrderLine { ProductId = prodList[3].Id, UnitCode = prodList[3].Uom, QtyAppr = 24m, UpSell = prodList[3].SalePrice });
            ro2.Lines.Add(new SalesOrderLine { ProductId = prodList[9].Id, UnitCode = prodList[9].Uom, QtyAppr = 10m, UpSell = prodList[9].SalePrice });
            db.SalesOrders.Add(ro2);
            await db.SaveChangesAsync();
        }

        if (!await db.SerRos.AnyAsync(r => r.RoNo == "RO-1208"))
        {
            db.SerRos.Add(new SerRo
            {
                RoNoSys = "SYS-RO-1208", RoNo = "RO-1208", CustomerCodeSys = "CTMS.20260801.0008", CustomerCode = "DL-HP-01",
                CustomerName = "Đại lý Hyundai Đất Cảng - Hải Phòng", CustomerPhoneNo = "02253666777", PlateNo = "15A-886.68",
                Vin = "RLU3S41BDPN001208", BrandCode = "HYUNDAI", ProductGrpCode = "PALISADE", ProductGrpName = "Palisade 2024",
                CreateName = "Phạm Văn Tú", CheckInDTimeUTC = now.AddDays(-2), RoStatus = "INGARAGE",
                FlagStop = false, FlagRoRepair = true, TotalValPart = 6_500_000m, TotalValService = 1_200_000m, TotalValRo = 7_700_000m,
                CreatedBy = "seed", CreatedAt = now.AddDays(-2)
            });
            await db.SaveChangesAsync();
        }

        // 6. Bổ sung Thư viện Tệp & Chứng từ kho (WmsMediaFiles - CKFinder 1:1)
        if (!await db.WmsMediaFiles.AnyAsync())
        {
            db.WmsMediaFiles.AddRange(
                new WmsMediaFile { Folder = "/ChungTuKho", FileName = "Bien_Ban_Giao_Nhan_PN260801-001.pdf", ContentType = "application/pdf", SizeBytes = 248_500, RefEntity = "StockDoc", RefCode = "PN260801-001", Remark = "Biên bản giao nhận lô hàng phụ tùng nhập kho HN", CreatedBy = "seed", CreatedAt = now.AddDays(-10) },
                new WmsMediaFile { Folder = "/ChungTuKho", FileName = "Phieu_Xuat_Kho_PX260810-001.pdf", ContentType = "application/pdf", SizeBytes = 184_200, RefEntity = "StockDoc", RefCode = "PX260810-001", Remark = "Chứng từ xuất kho phục vụ xưởng dịch vụ HN", CreatedBy = "seed", CreatedAt = now.AddDays(-5) },
                new WmsMediaFile { Folder = "/AnhPhuTung", FileName = "PT-LOC-DAU-OEM.png", ContentType = "image/png", SizeBytes = 412_000, RefEntity = "MstProduct", RefCode = "PT-LOC-DAU", Remark = "Ảnh chuẩn đóng gói lọc dầu động cơ Hyundai Genuine", CreatedBy = "seed", CreatedAt = now.AddDays(-8) },
                new WmsMediaFile { Folder = "/AnhPhuTung", FileName = "PT-MA-PHANH-TR.png", ContentType = "image/png", SizeBytes = 389_000, RefEntity = "MstProduct", RefCode = "PT-MA-PHANH-TR", Remark = "Ảnh đối chiếu má phanh trước Mobis", CreatedBy = "seed", CreatedAt = now.AddDays(-7) },
                new WmsMediaFile { Folder = "/BienBanKiemKe", FileName = "BBKK_KK260818-001_KHO_HN.xlsx", ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", SizeBytes = 96_400, RefEntity = "InvAudit", RefCode = "KK260818-001", Remark = "Bảng kiểm đếm tồn kho tháng 08/2026 khu A-B", CreatedBy = "seed", CreatedAt = now.AddDays(-1) },
                new WmsMediaFile { Folder = "/HopDongNCC", FileName = "HopDong_NguyenTac_Hyundai_Thanh_Cong_2026.pdf", ContentType = "application/pdf", SizeBytes = 1_240_000, RefEntity = "MstCustomer", RefCode = "NCC-HTC", Remark = "Hợp đồng cung ứng phụ tùng chính hãng năm 2026", CreatedBy = "seed", CreatedAt = now.AddDays(-25) }
            );
            await db.SaveChangesAsync();
        }

        // 7. Enterprise WMS Execution Seed (FEFO Reservation, Bin Putaway, Pick-Pack-Ship Wave, Cycle Count Status)
        var auditsToSync = await db.InvAudits.ToListAsync();
        if (auditsToSync.Any(a => string.IsNullOrWhiteSpace(a.CycleStatus) || (a.Status == InvFormStatus.Finish && a.CycleStatus == "Draft")))
        {
            foreach (var a in auditsToSync)
            {
                if (a.Status == InvFormStatus.Finish) a.CycleStatus = "Adjusted";
                else if (a.Status == InvFormStatus.Approve) a.CycleStatus = "Approved";
                else if (string.IsNullOrWhiteSpace(a.CycleStatus)) a.CycleStatus = "Draft";
            }
            await db.SaveChangesAsync();
        }

        if (!await db.WmsStockReservations.AnyAsync())
        {
            var firstLot = await db.InvBalanceLots.OrderBy(l => l.ExpiredDate ?? DateTime.MaxValue).FirstOrDefaultAsync();
            if (firstLot != null)
            {
                var rQty = Math.Min(5m, Math.Max(0m, firstLot.QtyAvailOk));
                if (rQty > 0)
                {
                    firstLot.QtyBlockOk += rQty;
                    firstLot.QtyAvailOk = Math.Max(0m, firstLot.QtyTotalOk - firstLot.QtyBlockOk);
                }
                db.WmsStockReservations.Add(new WmsStockReservation
                {
                    ReservationNo = "RES-2608-001",
                    RefType = "SO",
                    RefNo = "SO-2608-001",
                    WarehouseId = firstLot.WarehouseId,
                    InvCode = firstLot.InvCode,
                    ProductId = firstLot.ProductId,
                    ProductLotNo = firstLot.ProductLotNo,
                    ExpiredDate = firstLot.ExpiredDate,
                    QtyReserved = rQty > 0 ? rQty : 2m,
                    QtyPicked = 0m,
                    Status = "RESERVED",
                    ExpiresAtUtc = DateTime.UtcNow.AddDays(3),
                    CreatedAt = DateTime.UtcNow.AddHours(-4),
                    CreatedBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.WmsPutawayTasks.AnyAsync())
        {
            var inDoc = await db.Docs.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Type == DocType.In && d.Status == DocStatus.Posted);
            if (inDoc != null && inDoc.Lines.Count > 0 && inDoc.ToWarehouseId.HasValue)
            {
                var firstLine = inDoc.Lines[0];
                db.WmsPutawayTasks.Add(new WmsPutawayTask
                {
                    TaskNo = "PUT-2608-001",
                    StockDocId = inDoc.Id,
                    DocCode = inDoc.Code,
                    WarehouseId = inDoc.ToWarehouseId.Value,
                    ProductId = firstLine.ProductId,
                    ProductLotNo = firstLine.LotNo,
                    Qty = firstLine.Quantity,
                    SuggestedBinCode = "KHO-HN-A1",
                    ActualBinCode = "KHO-HN-A1",
                    ZoneType = "AMBIENT",
                    Status = "COMPLETED",
                    AssignedTo = "lan.tran@hyundai.vn",
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    CompletedAt = DateTime.UtcNow.AddDays(-2).AddHours(1),
                    CompletedBy = "lan.tran@hyundai.vn",
                    Remark = "Đã cất kệ Bin A1 chuẩn FEFO"
                });
                if (inDoc.Lines.Count > 1)
                {
                    var secondLine = inDoc.Lines[1];
                    db.WmsPutawayTasks.Add(new WmsPutawayTask
                    {
                        TaskNo = "PUT-2608-002",
                        StockDocId = inDoc.Id,
                        DocCode = inDoc.Code,
                        WarehouseId = inDoc.ToWarehouseId.Value,
                        ProductId = secondLine.ProductId,
                        ProductLotNo = secondLine.LotNo,
                        Qty = secondLine.Quantity,
                        SuggestedBinCode = "KHO-HN-B2",
                        ZoneType = "AMBIENT",
                        Status = "PENDING",
                        AssignedTo = "lan.tran@hyundai.vn",
                        CreatedAt = DateTime.UtcNow.AddHours(-2),
                        Remark = "Chờ xếp kệ Bin B2"
                    });
                }
                await db.SaveChangesAsync();
            }
        }

        if (!await db.WmsPickWaves.AnyAsync())
        {
            var wh = await db.Warehouses.FirstOrDefaultAsync();
            var prod = await db.Products.FirstOrDefaultAsync();
            if (wh != null && prod != null)
            {
                var wave = new WmsPickWave
                {
                    WaveNo = "WAVE-2608-001",
                    WarehouseId = wh.Id,
                    Status = "PICKING",
                    TotalOrders = 1,
                    TotalQty = 10m,
                    PickedQty = 4m,
                    PackedCartons = 0,
                    CarrierName = "Viettel Post Express",
                    ReleasedAt = DateTime.UtcNow.AddHours(-3),
                    CreatedAt = DateTime.UtcNow.AddHours(-4),
                    CreatedBy = "seed",
                    Remark = "Wave xuất phụ tùng đại lý miền Bắc"
                };
                wave.Tasks.Add(new WmsPickWaveTask
                {
                    OrderNo = "SO-2608-001",
                    ProductId = prod.Id,
                    BinCode = "KHO-HN-A1",
                    ProductLotNo = "LOT-2026-01",
                    ExpiredDate = DateTime.Today.AddMonths(18),
                    QtyRequested = 10m,
                    QtyPicked = 4m,
                    Status = "PICKED",
                    PickedAt = DateTime.UtcNow.AddHours(-1),
                    PickedBy = "lan.tran@hyundai.vn"
                });
                db.WmsPickWaves.Add(wave);
                await db.SaveChangesAsync();
            }
        }

        if (!await db.WmsPickWaves.AnyAsync(w => w.WaveNo == "WAVE-2608-002"))
        {
            var wh2 = await db.Warehouses.FirstOrDefaultAsync();
            var prod2 = await db.Products.FirstOrDefaultAsync();
            if (wh2 != null && prod2 != null)
            {
                var wave2 = new WmsPickWave
                {
                    WaveNo = "WAVE-2608-002",
                    WarehouseId = wh2.Id,
                    Status = "PACKED",
                    TotalOrders = 1,
                    TotalQty = 6m,
                    PickedQty = 6m,
                    PackedCartons = 2,
                    CarrierName = "Giao Hàng Nhanh B2B",
                    ReleasedAt = DateTime.UtcNow.AddHours(-6),
                    PackedAt = DateTime.UtcNow.AddHours(-2),
                    CreatedAt = DateTime.UtcNow.AddHours(-7),
                    CreatedBy = "seed",
                    Remark = "Wave đã hoàn tất lấy hàng & đóng 2 thùng SSCC-18 chờ xuất"
                };
                wave2.Tasks.Add(new WmsPickWaveTask
                {
                    OrderNo = "SO-2608-002",
                    ProductId = prod2.Id,
                    BinCode = "KHO-HN-B2",
                    ProductLotNo = "LOT-2026-02",
                    ExpiredDate = DateTime.Today.AddMonths(16),
                    QtyRequested = 6m,
                    QtyPicked = 6m,
                    CartonNo = "CTN-WAVE-2608-002-01",
                    SsccCode = "008935011100026082",
                    Status = "PACKED",
                    PickedAt = DateTime.UtcNow.AddHours(-3),
                    PickedBy = "lan.tran@hyundai.vn"
                });
                db.WmsPickWaves.Add(wave2);
                await db.SaveChangesAsync();
            }
        }

        await SeedProductImagesAsync(db);
    }

    /// <summary>Gán ảnh SVG vật tư kho (lưu trong MediaAssets) cho mã hàng chưa có ImageUrl. Idempotent.</summary>
    private static async Task SeedProductImagesAsync(AppDbContext db)
    {
        var todo = await db.Products.IgnoreQueryFilters().Where(p => p.ImageUrl == null || p.ImageUrl == "").ToListAsync();
        if (todo.Count == 0) return;
        var now = DateTime.UtcNow.ToString("o");
        foreach (var p in todo)
        {
            var id = Guid.NewGuid().ToString("N");
            db.MediaAssets.Add(new MediaAsset
            {
                Id = id, OwnerType = "wms_item", OwnerId = p.Id.ToString(), ContentType = "image/svg+xml",
                Base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(BuildItemSvg(p.Code, p.Category))), UpdatedAtUtc = now
            });
            p.ImageUrl = "/api/v1/media/" + id;
        }
        await db.SaveChangesAsync();
    }

    // Hộp hàng kho (carton) màu theo nhóm; nhãn = mã hàng. Mã/nhóm được XML-escape vì chèn vào SVG.
    private static string BuildItemSvg(string code, string? category)
    {
        string[] palette = { "#0f766e", "#1d4ed8", "#b45309", "#7c3aed", "#be123c", "#047857", "#0369a1" };
        var color = palette[(int)((uint)(category ?? code).GetHashCode() % palette.Length)];
        var label = System.Security.SecurityElement.Escape(code.Length > 14 ? code[..14] : code);
        return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 96 96'><rect width='96' height='96' rx='12' fill='#f1f5f9'/>" +
               $"<path d='M48 16 82 32v34L48 82 14 66V32z' fill='{color}'/><path d='M48 16 82 32 48 48 14 32z' fill='#ffffff' fill-opacity='.28'/>" +
               $"<path d='M48 48v34' stroke='#ffffff' stroke-opacity='.5' stroke-width='3'/><rect x='34' y='52' width='20' height='8' rx='2' fill='#ffffff' fill-opacity='.85'/>" +
               $"<text x='48' y='92' font-family='Arial' font-size='8' font-weight='700' text-anchor='middle' fill='#334155'>{label}</text></svg>";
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
            @"CREATE TABLE IF NOT EXISTS ""MediaAssets"" (
                ""Id"" TEXT NOT NULL CONSTRAINT ""PK_MediaAssets"" PRIMARY KEY,
                ""OwnerType"" TEXT NOT NULL DEFAULT '',
                ""OwnerId"" TEXT NOT NULL DEFAULT '',
                ""ContentType"" TEXT NOT NULL DEFAULT 'image/png',
                ""Base64Data"" TEXT NOT NULL DEFAULT '',
                ""UpdatedAtUtc"" TEXT NOT NULL DEFAULT ''
            )",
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
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Customers_OrgId_CustomerCodeSys"" ON ""Customers"" (""OrgId"", ""CustomerCodeSys"")",
            @"CREATE TABLE IF NOT EXISTS ""InvAudits"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvAudits"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL,
                ""WarehouseId"" INTEGER NOT NULL,
                ""Status"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""UserCodeCreate"" TEXT NULL,
                ""UserNameCreate"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""ApprovedAt"" TEXT NULL,
                ""ApprovedBy"" TEXT NULL,
                ""FinishedAt"" TEXT NULL,
                ""FinishedBy"" TEXT NULL,
                ""CancelledAt"" TEXT NULL,
                ""CancelledBy"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""PostedInDocCode"" TEXT NULL,
                ""PostedOutDocCode"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvAudits_OrgId_Code"" ON ""InvAudits"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InvAuditLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvAuditLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""AuditId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInit"" TEXT NULL,
                ""InvCodeActual"" TEXT NULL,
                ""QtyInit"" TEXT NOT NULL DEFAULT '0',
                ""QtyActual"" TEXT NOT NULL DEFAULT '0',
                ""UpAudit"" TEXT NOT NULL DEFAULT '0',
                ""ValAudit"" TEXT NOT NULL DEFAULT '0',
                ""VatRate"" TEXT NOT NULL DEFAULT '0',
                ""UnitCode"" TEXT NULL,
                ""InventoryAction"" TEXT NOT NULL DEFAULT 'NORMAL',
                ""FlagExist"" INTEGER NOT NULL DEFAULT 1,
                ""FlagAudit"" INTEGER NOT NULL DEFAULT 0,
                ""StatusDtl"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvAuditLines_AuditId"" ON ""InvAuditLines"" (""AuditId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvAuditLots"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvAuditLots"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""AuditId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInit"" TEXT NULL,
                ""InvCodeActual"" TEXT NULL,
                ""ProductLotNo"" TEXT NOT NULL DEFAULT '',
                ""ProductLotNoActual"" TEXT NULL,
                ""QtyInit"" TEXT NOT NULL DEFAULT '0',
                ""QtyActual"" TEXT NOT NULL DEFAULT '0',
                ""ProductionDate"" TEXT NULL,
                ""ExpiredDate"" TEXT NULL,
                ""ValDateExpired"" INTEGER NOT NULL DEFAULT 0,
                ""FlagExist"" INTEGER NOT NULL DEFAULT 1,
                ""InventoryAction"" TEXT NOT NULL DEFAULT 'NORMAL',
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvAuditLots_AuditId"" ON ""InvAuditLots"" (""AuditId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvAuditSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvAuditSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""AuditId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInit"" TEXT NULL,
                ""InvCodeActual"" TEXT NULL,
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""SerialNoActual"" TEXT NULL,
                ""ProductLotNo"" TEXT NULL,
                ""FlagExist"" INTEGER NOT NULL DEFAULT 1,
                ""IsChecked"" INTEGER NOT NULL DEFAULT 0,
                ""InventoryAction"" TEXT NOT NULL DEFAULT 'NORMAL',
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvAuditSerials_AuditId"" ON ""InvAuditSerials"" (""AuditId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvBalanceLots"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvBalanceLots"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""WarehouseId"" INTEGER NOT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""ProductId"" INTEGER NOT NULL,
                ""ProductLotNo"" TEXT NOT NULL DEFAULT '',
                ""QtyTotalOk"" TEXT NOT NULL DEFAULT '0',
                ""ProductionDate"" TEXT NULL,
                ""ExpiredDate"" TEXT NULL,
                ""UpdatedAt"" TEXT NOT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvBalanceLots_Key"" ON ""InvBalanceLots"" (""OrgId"", ""WarehouseId"", ""ProductId"", ""ProductLotNo"", ""InvCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvBalanceSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvBalanceSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""WarehouseId"" INTEGER NOT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""ProductId"" INTEGER NOT NULL,
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""ProductLotNo"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'AVAILABLE',
                ""UpdatedAt"" TEXT NOT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvBalanceSerials_Key"" ON ""InvBalanceSerials"" (""OrgId"", ""WarehouseId"", ""ProductId"", ""SerialNo"")",
            @"CREATE TABLE IF NOT EXISTS ""InvCusReturnLots"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvCusReturnLots"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CusReturnId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInActual"" TEXT NULL,
                ""ProductLotNo"" TEXT NOT NULL DEFAULT '',
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""ProductionDate"" TEXT NULL,
                ""ExpiredDate"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvCusReturnLots_CusReturnId"" ON ""InvCusReturnLots"" (""CusReturnId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvCusReturnSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvCusReturnSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CusReturnId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInActual"" TEXT NULL,
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""ProductLotNo"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvCusReturnSerials_CusReturnId"" ON ""InvCusReturnSerials"" (""CusReturnId"")",
            @"CREATE TABLE IF NOT EXISTS ""SalesOrders"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SalesOrders"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""OrderNo"" TEXT NOT NULL DEFAULT '',
                ""OrderNoSys"" TEXT NOT NULL DEFAULT '',
                ""OrderType"" TEXT NOT NULL DEFAULT 'ORDERSO',
                ""CustomerCode"" TEXT NULL,
                ""CustomerName"" TEXT NULL,
                ""WarehouseId"" INTEGER NULL,
                ""Status"" INTEGER NOT NULL DEFAULT 1,
                ""OrderDate"" TEXT NOT NULL,
                ""Remark"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NULL,
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SalesOrders_OrgId_OrderNo"" ON ""SalesOrders"" (""OrgId"", ""OrderNo"")",
            @"CREATE TABLE IF NOT EXISTS ""SalesOrderLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SalesOrderLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""SalesOrderId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""UnitCode"" TEXT NULL,
                ""QtyAppr"" TEXT NOT NULL DEFAULT '0',
                ""UpSell"" TEXT NOT NULL DEFAULT '0',
                ""Remark"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_SalesOrderLines_SalesOrderId"" ON ""SalesOrderLines"" (""SalesOrderId"")",
            // ── Wave 4 SQLite Tables ──
            @"CREATE TABLE IF NOT EXISTS ""InvCostPriceHists"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvCostPriceHists"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProductId"" INTEGER NULL,
                ""ProductCode"" TEXT NOT NULL DEFAULT '',
                ""ProductCodeUser"" TEXT NULL DEFAULT '',
                ""ProductName"" TEXT NULL,
                ""UnitCode"" TEXT NULL,
                ""UnitName"" TEXT NULL,
                ""WarehouseId"" INTEGER NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT 'I',
                ""NetworkID"" TEXT NULL,
                ""EffectDTimeUTC"" TEXT NOT NULL,
                ""UpInv"" TEXT NOT NULL DEFAULT '0',
                ""FormNo"" TEXT NULL,
                ""CalcPeriodName"" TEXT NULL,
                ""FlagAllProduct"" INTEGER NOT NULL DEFAULT 0,
                ""FlagIsCurrent"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT '2026-01-01 00:00:00',
                ""CreatedBy"" TEXT NULL DEFAULT '',
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""UpdDTimeUTC"" TEXT NULL,
                ""UpdBy"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"DROP INDEX IF EXISTS ""IX_InvCostPriceHists_Key""",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvCostPriceHists_Key"" ON ""InvCostPriceHists"" (""OrgId"", ""ProductId"", ""InvCode"", ""EffectDTimeUTC"")",
            @"CREATE TABLE IF NOT EXISTS ""InvMoveOrds"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvMoveOrds"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL DEFAULT '',
                ""MoveOrdType"" TEXT NOT NULL DEFAULT 'CHUYEN_KHO',
                ""FromWarehouseId"" INTEGER NOT NULL,
                ""ToWarehouseId"" INTEGER NOT NULL,
                ""InvAudNo"" TEXT NULL,
                ""Status"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""UserCodeCreate"" TEXT NULL,
                ""UserNameCreate"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""ApprovedAt"" TEXT NULL,
                ""ApprovedBy"" TEXT NULL,
                ""CancelledAt"" TEXT NULL,
                ""CancelledBy"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""PostedDocCode"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvMoveOrds_OrgId_Code"" ON ""InvMoveOrds"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InvMoveOrdLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvMoveOrdLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MoveOrdId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeOut"" TEXT NULL,
                ""InvCodeIn"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""UpMove"" TEXT NOT NULL DEFAULT '0',
                ""ValMove"" TEXT NOT NULL DEFAULT '0',
                ""VatRate"" TEXT NOT NULL DEFAULT '0',
                ""ValVat"" TEXT NOT NULL DEFAULT '0',
                ""ValAfterVat"" TEXT NOT NULL DEFAULT '0',
                ""UnitCode"" TEXT NULL,
                ""StatusDtl"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagLot"" INTEGER NOT NULL DEFAULT 0,
                ""FlagSerial"" INTEGER NOT NULL DEFAULT 0,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvMoveOrdLines_MoveOrdId"" ON ""InvMoveOrdLines"" (""MoveOrdId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvMoveOrdLots"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvMoveOrdLots"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MoveOrdId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeOut"" TEXT NULL,
                ""InvCodeIn"" TEXT NULL,
                ""ProductLotNo"" TEXT NOT NULL DEFAULT '',
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvMoveOrdLots_MoveOrdId"" ON ""InvMoveOrdLots"" (""MoveOrdId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvMoveOrdSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvMoveOrdSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MoveOrdId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeOut"" TEXT NULL,
                ""InvCodeIn"" TEXT NULL,
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""ProductLotNo"" TEXT NULL,
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvMoveOrdSerials_MoveOrdId"" ON ""InvMoveOrdSerials"" (""MoveOrdId"")",
            // ── Wave 5 SQLite Tables ──
            @"CREATE TABLE IF NOT EXISTS ""InvInQrs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInQrs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DocId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""QrCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""BoxNo"" TEXT NULL,
                ""CanNo"" TEXT NULL,
                ""ProductLotNo"" TEXT NULL,
                ""ShiftInCode"" TEXT NULL,
                ""UserKcs"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvInQrs_Key"" ON ""InvInQrs"" (""OrgId"", ""DocId"", ""QrCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInLots"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInLots"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DocId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInActual"" TEXT NULL,
                ""ProductLotNo"" TEXT NOT NULL DEFAULT '',
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""ProductionDate"" TEXT NULL,
                ""ExpiredDate"" TEXT NULL,
                ""ValDateExpired"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"DROP INDEX IF EXISTS ""IX_InvInLots_Key""",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvInLots_Key"" ON ""InvInLots"" (""OrgId"", ""DocId"", ""ProductId"", ""ProductLotNo"", ""InvCodeInActual"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DocId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""InvCodeInActual"" TEXT NULL,
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvInSerials_Key"" ON ""InvInSerials"" (""OrgId"", ""DocId"", ""ProductId"", ""SerialNo"")",
            @"CREATE TABLE IF NOT EXISTS ""InvOutAttachFiles"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvOutAttachFiles"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DocId"" INTEGER NOT NULL,
                ""Idx"" INTEGER NOT NULL DEFAULT 0,
                ""AttachFilePath"" TEXT NULL,
                ""AttachFileSpec"" TEXT NULL,
                ""FlagIsFilePath"" INTEGER NOT NULL DEFAULT 1,
                ""AttachFileName"" TEXT NOT NULL DEFAULT '',
                ""AttachFileDesc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvOutAttachFiles_DocId"" ON ""InvOutAttachFiles"" (""DocId"")",
            // ── Wave 6 SQLite Tables ──
            @"CREATE TABLE IF NOT EXISTS ""InvOutFgs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvOutFgs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL DEFAULT '',
                ""Mst"" TEXT NULL,
                ""FormOutType"" TEXT NULL,
                ""InvOutType"" TEXT NULL,
                ""InvCode"" TEXT NULL,
                ""PmType"" TEXT NULL,
                ""WarehouseId"" INTEGER NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""ApprovedAt"" TEXT NULL,
                ""ApprovedBy"" TEXT NULL,
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""Status"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""InvFOutType"" TEXT NULL,
                ""PlateNo"" TEXT NULL,
                ""MoocNo"" TEXT NULL,
                ""DriverName"" TEXT NULL,
                ""DriverPhoneNo"" TEXT NULL,
                ""AgentCode"" TEXT NULL,
                ""CustomerName"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvOutFgs_OrgId_Code"" ON ""InvOutFgs"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InvOutFgLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvOutFgLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""OutFgId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NULL,
                ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""PartName"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""StatusDtl"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvOutFgLines_OutFgId"" ON ""InvOutFgLines"" (""OutFgId"")",
            @"CREATE TABLE IF NOT EXISTS ""SerRos"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SerRos"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""RoNoSys"" TEXT NOT NULL DEFAULT '',
                ""RoNo"" TEXT NOT NULL DEFAULT '',
                ""CustomerCodeSys"" TEXT NULL,
                ""CustomerCode"" TEXT NULL,
                ""CustomerName"" TEXT NULL,
                ""CustomerPhoneNo"" TEXT NULL,
                ""CustomerAddress"" TEXT NULL,
                ""PlateNo"" TEXT NULL,
                ""Vin"" TEXT NULL,
                ""ColorCode"" TEXT NULL,
                ""BrandCode"" TEXT NULL,
                ""ProductGrpCode"" TEXT NULL,
                ""ProductGrpName"" TEXT NULL,
                ""ProductCode"" TEXT NULL,
                ""EngineNo"" TEXT NULL,
                ""Km"" TEXT NOT NULL DEFAULT '0',
                ""CheckInDTimeUTC"" TEXT NULL,
                ""CheckInBy"" TEXT NULL,
                ""AppDTimeUTC"" TEXT NULL,
                ""PlanedDeliveryDTimeUTC"" TEXT NULL,
                ""ActualDeliveryDTimeUTC"" TEXT NULL,
                ""RoStatus"" TEXT NOT NULL DEFAULT 'INGARAGE',
                ""RepairStatus"" TEXT NULL,
                ""FlagStop"" INTEGER NOT NULL DEFAULT 0,
                ""FlagRoRepair"" INTEGER NOT NULL DEFAULT 1,
                ""CreateName"" TEXT NULL,
                ""CreatedBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""UpdatedAt"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""TotalValPart"" TEXT NOT NULL DEFAULT '0',
                ""TotalValService"" TEXT NOT NULL DEFAULT '0',
                ""TotalValRo"" TEXT NOT NULL DEFAULT '0',
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SerRos_OrgId_RoNo"" ON ""SerRos"" (""OrgId"", ""RoNo"")",
            @"CREATE TABLE IF NOT EXISTS ""MstManageNotifies"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstManageNotifies"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""UserName"" TEXT NOT NULL DEFAULT '',
                ""Mst"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstManageNotifies_Key"" ON ""MstManageNotifies"" (""OrgId"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstNotifyTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstNotifyTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NotifyType"" TEXT NOT NULL DEFAULT '',
                ""NotifyDesc"" TEXT NOT NULL DEFAULT '',
                ""DefaultActive"" INTEGER NOT NULL DEFAULT 0,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstNotifyTypes_Key"" ON ""MstNotifyTypes"" (""OrgId"", ""NotifyType"")",
            @"CREATE TABLE IF NOT EXISTS ""MapUserInNotifyTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MapUserInNotifyTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""NotifyType"" TEXT NOT NULL DEFAULT '',
                ""FlagNotify"" INTEGER NOT NULL DEFAULT 0,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MapUserInNotifyTypes_Key"" ON ""MapUserInNotifyTypes"" (""OrgId"", ""UserCode"", ""NotifyType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstBrands"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstBrands"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""BrandCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""BrandName"" TEXT NOT NULL DEFAULT '',
                ""NetworkBrandCode"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBrands_Key"" ON ""MstBrands"" (""OrgId"", ""BrandCode"")",
            @"CREATE TABLE IF NOT EXISTS ""PrdBoms"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_PrdBoms"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProductParentId"" INTEGER NULL,
                ""ProductCodeParent"" TEXT NOT NULL DEFAULT '',
                ""ProductId"" INTEGER NULL,
                ""ProductCode"" TEXT NOT NULL DEFAULT '',
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_PrdBoms_Key"" ON ""PrdBoms"" (""OrgId"", ""ProductCodeParent"", ""ProductCode"")",
            // ── Wave 7 SQLite Tables ──
            @"CREATE TABLE IF NOT EXISTS ""SysUsers"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysUsers"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""UserName"" TEXT NOT NULL DEFAULT '',
                ""UserPasswordHash"" TEXT NOT NULL DEFAULT '',
                ""PhoneNo"" TEXT NULL,
                ""EMail"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""OrganCode"" TEXT NULL,
                ""DepartmentCode"" TEXT NULL,
                ""Position"" TEXT NULL,
                ""VerificationCode"" TEXT NULL,
                ""Avatar"" TEXT NULL,
                ""Uuid"" TEXT NULL,
                ""FlagDLAdmin"" TEXT NULL,
                ""FlagSysAdmin"" TEXT NULL,
                ""FlagNNTAdmin"" TEXT NULL,
                ""OrgIdRef"" TEXT NULL,
                ""CustomerCodeSys"" TEXT NULL,
                ""CustomerCode"" TEXT NULL,
                ""CustomerName"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""ACId"" TEXT NULL,
                ""ACAvatar"" TEXT NULL,
                ""ACEmail"" TEXT NULL,
                ""ACLanguage"" TEXT NULL,
                ""ACName"" TEXT NULL,
                ""ACPhone"" TEXT NULL,
                ""ACTimeZone"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUsers_OrgId_UserCode"" ON ""SysUsers"" (""OrgId"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstNnts"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstNnts"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""OrgIdRef"" TEXT NULL,
                ""NntFullName"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""MstParent"" TEXT NULL,
                ""MstBuCode"" TEXT NULL,
                ""MstBuPattern"" TEXT NULL,
                ""MstLevel"" TEXT NULL,
                ""ProvinceCode"" TEXT NULL,
                ""DistrictCode"" TEXT NULL,
                ""DlCode"" TEXT NULL,
                ""NntAddress"" TEXT NULL,
                ""NntMobile"" TEXT NULL,
                ""NntPhone"" TEXT NULL,
                ""NntFax"" TEXT NULL,
                ""PresentBy"" TEXT NULL,
                ""BusinessRegNo"" TEXT NULL,
                ""NntPosition"" TEXT NULL,
                ""PresentIdNo"" TEXT NULL,
                ""PresentIdType"" TEXT NULL,
                ""GovTaxId"" TEXT NULL,
                ""ContactName"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""Website"" TEXT NULL,
                ""CaNumber"" TEXT NULL,
                ""CaOrg"" TEXT NULL,
                ""CaEffStart"" TEXT NULL,
                ""CaEffEnd"" TEXT NULL,
                ""PackageCode"" TEXT NULL,
                ""CreatedDate"" TEXT NOT NULL,
                ""CreateBy"" TEXT NULL,
                ""AccNo"" TEXT NULL,
                ""AccHolder"" TEXT NULL,
                ""BankName"" TEXT NULL,
                ""BizType"" TEXT NULL,
                ""BizFieldCode"" TEXT NULL,
                ""BizSizeCode"" TEXT NULL,
                ""DealerType"" TEXT NULL,
                ""RegisterStatus"" TEXT NULL,
                ""TctStatus"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL,
                ""DepartmentCode"" TEXT NULL,
                ""DepartmentName"" TEXT NULL,
                ""AreaCode"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstNnts_OrgId_Mst"" ON ""MstNnts"" (""OrgId"", ""Mst"")",
            @"CREATE TABLE IF NOT EXISTS ""OsInosPackages"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_OsInosPackages"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PackageCode"" TEXT NOT NULL DEFAULT '',
                ""Name"" TEXT NOT NULL DEFAULT '',
                ""LicenseType"" TEXT NULL,
                ""Subscription"" TEXT NULL,
                ""Price"" TEXT NOT NULL DEFAULT '0',
                ""ImageUrl"" TEXT NULL,
                ""IntroUrl"" TEXT NULL,
                ""Description"" TEXT NULL,
                ""Detail"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""IsDiscountable"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_OsInosPackages_OrgId_PackageCode"" ON ""OsInosPackages"" (""OrgId"", ""PackageCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InosDiscountCodes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InosDiscountCodes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL DEFAULT '',
                ""DealerCode"" TEXT NULL,
                ""RemainQty"" INTEGER NOT NULL DEFAULT 0,
                ""DiscountType"" TEXT NOT NULL DEFAULT 'Dispose',
                ""DiscountAmount"" TEXT NOT NULL DEFAULT '0',
                ""Description"" TEXT NULL,
                ""Enabled"" INTEGER NOT NULL DEFAULT 1,
                ""EffectDateFrom"" TEXT NOT NULL,
                ""EffectDateTo"" TEXT NOT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InosDiscountCodes_OrgId_Code"" ON ""InosDiscountCodes"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InosLicOrders"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InosLicOrders"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""OrderCode"" TEXT NOT NULL DEFAULT '',
                ""OrgIdRef"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""NetworkId"" TEXT NULL,
                ""CreateOrg"" INTEGER NOT NULL DEFAULT 1,
                ""InosNetwork"" TEXT NULL,
                ""DiscountCode"" TEXT NULL,
                ""DiscountAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalCost"" TEXT NOT NULL DEFAULT '0',
                ""PaymentCode"" TEXT NULL,
                ""PaymentMethod"" TEXT NOT NULL DEFAULT 'VNPAY',
                ""PaymentStatusDesc"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""CreateDTime"" TEXT NOT NULL,
                ""ApproveDTime"" TEXT NULL,
                ""CreateUserId"" TEXT NULL,
                ""Remark"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InosLicOrders_OrgId_OrderCode"" ON ""InosLicOrders"" (""OrgId"", ""OrderCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InosLicOrderDetails"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InosLicOrderDetails"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""LicOrderId"" INTEGER NOT NULL,
                ""LicId"" TEXT NULL,
                ""PackageId"" TEXT NOT NULL DEFAULT '',
                ""PackageName"" TEXT NULL,
                ""Qty"" INTEGER NOT NULL DEFAULT 1,
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""OrderType"" TEXT NOT NULL DEFAULT 'NEW'
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InosLicOrderDetails_LicOrderId"" ON ""InosLicOrderDetails"" (""LicOrderId"")",
            @"CREATE TABLE IF NOT EXISTS ""MstBusinessGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstBusinessGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""BusinessType"" TEXT NOT NULL DEFAULT 'DV',
                ""BusinessGroupCode"" TEXT NOT NULL DEFAULT '',
                ""BusinessGroupName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""CodeGuid"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstBusinessGroups_Key"" ON ""MstBusinessGroups"" (""OrgId"", ""BusinessGroupCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInFgs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInFgs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Code"" TEXT NOT NULL DEFAULT '',
                ""FormInType"" TEXT NULL,
                ""InvInType"" TEXT NULL,
                ""DlCode"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""InvCode"" TEXT NULL,
                ""WarehouseId"" INTEGER NULL,
                ""PmType"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""UpdatedAt"" TEXT NULL,
                ""UpdatedBy"" TEXT NULL,
                ""ApprovedAt"" TEXT NULL,
                ""ApprovedBy"" TEXT NULL,
                ""Status"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvInFgs_OrgId_Code"" ON ""InvInFgs"" (""OrgId"", ""Code"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInFgLines"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInFgLines"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InFgId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NULL,
                ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""PartName"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""ProductionDate"" TEXT NULL,
                ""StatusDtl"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvInFgLines_InFgId"" ON ""InvInFgLines"" (""InFgId"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInFgSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInFgSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InFgId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NULL,
                ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""Status"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvInFgSerials_InFgId"" ON ""InvInFgSerials"" (""InFgId"")",
            // ── Wave 8 SQLite Tables ──
            @"CREATE TABLE IF NOT EXISTS ""MstGovTaxIds"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstGovTaxIds"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GovTaxId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""GovTaxIdParent"" TEXT NULL,
                ""GovTaxIdBuCode"" TEXT NULL,
                ""GovTaxIdBuPattern"" TEXT NULL,
                ""ProvinceCode"" TEXT NULL,
                ""DistrictCode"" TEXT NULL,
                ""GovTaxIdLevel"" TEXT NULL,
                ""GovTaxName"" TEXT NOT NULL,
                ""Level"" TEXT NULL,
                ""Address"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstGovTaxIds_OrgId_GovTaxId"" ON ""MstGovTaxIds"" (""OrgId"", ""GovTaxId"")",
            @"CREATE TABLE IF NOT EXISTS ""MstProvinces"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstProvinces"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProvinceCode"" TEXT NOT NULL,
                ""ProvinceName"" TEXT NOT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProvinces_OrgId_ProvinceCode"" ON ""MstProvinces"" (""OrgId"", ""ProvinceCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstDistricts"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstDistricts"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DistrictCode"" TEXT NOT NULL,
                ""ProvinceCode"" TEXT NOT NULL,
                ""DistrictName"" TEXT NOT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDistricts_OrgId_DistrictCode"" ON ""MstDistricts"" (""OrgId"", ""DistrictCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstWards"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstWards"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""WardCode"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""ProvinceCode"" TEXT NOT NULL,
                ""DistrictCode"" TEXT NOT NULL,
                ""WardName"" TEXT NOT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstWards_OrgId_WardCode"" ON ""MstWards"" (""OrgId"", ""WardCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL,
                ""GroupName"" TEXT NOT NULL,
                ""Mst"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysGroups_OrgId_GroupCode"" ON ""SysGroups"" (""OrgId"", ""GroupCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysObjects"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysObjects"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ObjectCode"" TEXT NOT NULL,
                ""ObjectName"" TEXT NOT NULL,
                ""ServiceCode"" TEXT NULL,
                ""ObjectType"" TEXT NOT NULL DEFAULT 'MENU',
                ""FlagExecModal"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""ParentMenuCode"" TEXT NULL,
                ""FunctionCodesCsv"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjects_OrgId_ObjectCode"" ON ""SysObjects"" (""OrgId"", ""ObjectCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysAccesses"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysAccesses"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL,
                ""ObjectCode"" TEXT NOT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysAccesses_OrgId_GroupCode_ObjectCode"" ON ""SysAccesses"" (""OrgId"", ""GroupCode"", ""ObjectCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysUserInGroups"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysUserInGroups"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL,
                ""Mst"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUserInGroups_OrgId_GroupCode_UserCode"" ON ""SysUserInGroups"" (""OrgId"", ""GroupCode"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstUserMapInventories"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstUserMapInventories"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""OrgIdRef"" TEXT NULL,
                ""UserCode"" TEXT NOT NULL,
                ""InvCode"" TEXT NOT NULL,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstUserMapInventories_OrgId_InvCode_UserCode"" ON ""MstUserMapInventories"" (""OrgId"", ""InvCode"", ""UserCode"")",
            // ── Wave 9 SQLite Tables ──
            @"CREATE TABLE IF NOT EXISTS ""MstCustomerTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstCustomerTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CustomerType"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""CustomerTypeName"" TEXT NOT NULL,
                ""CustomerTypeDesc"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCustomerTypes_OrgId_CustomerType"" ON ""MstCustomerTypes"" (""OrgId"", ""CustomerType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstGovIdTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstGovIdTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GovIdType"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""GovIdTypeName"" TEXT NOT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstGovIdTypes_OrgId_GovIdType"" ON ""MstGovIdTypes"" (""OrgId"", ""GovIdType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstCustomerInAreas"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstCustomerInAreas"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CustomerCodeSys"" TEXT NOT NULL,
                ""AreaCode"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCustomerInAreas_OrgId_CustomerCodeSys_AreaCode"" ON ""MstCustomerInAreas"" (""OrgId"", ""CustomerCodeSys"", ""AreaCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvInventorySecrets"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvInventorySecrets"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""SerialNo"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""OrgIdRef"" TEXT NULL,
                ""GenTimesNo"" TEXT NULL,
                ""SecretNo"" TEXT NOT NULL,
                ""QrSerialNo"" TEXT NULL,
                ""FlagMap"" INTEGER NOT NULL DEFAULT 0,
                ""FlagUsed"" INTEGER NOT NULL DEFAULT 0,
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvInventorySecrets_OrgId_SerialNo"" ON ""InvInventorySecrets"" (""OrgId"", ""SerialNo"")",
            @"CREATE TABLE IF NOT EXISTS ""MstSsccTypes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstSsccTypes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""SsccType"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""SsccTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstSsccTypes_OrgId_SsccType"" ON ""MstSsccTypes"" (""OrgId"", ""SsccType"")",
            @"CREATE TABLE IF NOT EXISTS ""ProductCustomFields"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_ProductCustomFields"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProductCustomFieldCode"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""ProductCustomFieldName"" TEXT NOT NULL DEFAULT '',
                ""DbPhysicalType"" TEXT NOT NULL DEFAULT 'TEXT',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_ProductCustomFields_OrgId_ProductCustomFieldCode"" ON ""ProductCustomFields"" (""OrgId"", ""ProductCustomFieldCode"")",
            @"CREATE TABLE IF NOT EXISTS ""WmsMediaFiles"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_WmsMediaFiles"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Folder"" TEXT NOT NULL DEFAULT '/ChungTuKho',
                ""FileName"" TEXT NOT NULL DEFAULT '',
                ""ContentType"" TEXT NOT NULL DEFAULT 'application/octet-stream',
                ""SizeBytes"" INTEGER NOT NULL DEFAULT 0,
                ""UrlPath"" TEXT NOT NULL DEFAULT '',
                ""ContentBase64"" TEXT NULL,
                ""RefEntity"" TEXT NULL,
                ""RefCode"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_WmsMediaFiles_OrgId_Folder_FileName"" ON ""WmsMediaFiles"" (""OrgId"", ""Folder"", ""FileName"")",
            @"CREATE TABLE IF NOT EXISTS ""WmsStockReservations"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_WmsStockReservations"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ReservationNo"" TEXT NOT NULL DEFAULT '',
                ""RefType"" TEXT NOT NULL DEFAULT 'SO',
                ""RefNo"" TEXT NOT NULL DEFAULT '',
                ""WarehouseId"" INTEGER NOT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""ProductId"" INTEGER NOT NULL,
                ""ProductLotNo"" TEXT NOT NULL DEFAULT '',
                ""ExpiredDate"" TEXT NULL,
                ""QtyReserved"" TEXT NOT NULL DEFAULT '0',
                ""QtyPicked"" TEXT NOT NULL DEFAULT '0',
                ""Status"" TEXT NOT NULL DEFAULT 'RESERVED',
                ""ExpiresAtUtc"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""ReleasedAt"" TEXT NULL,
                ""ReleasedBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_WmsStockReservations_OrgId_ReservationNo"" ON ""WmsStockReservations"" (""OrgId"", ""ReservationNo"")",
            @"CREATE TABLE IF NOT EXISTS ""WmsPutawayTasks"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_WmsPutawayTasks"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TaskNo"" TEXT NOT NULL DEFAULT '',
                ""StockDocId"" INTEGER NOT NULL,
                ""DocCode"" TEXT NOT NULL DEFAULT '',
                ""WarehouseId"" INTEGER NOT NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""ProductLotNo"" TEXT NULL,
                ""SerialNo"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""SuggestedBinCode"" TEXT NOT NULL DEFAULT '',
                ""ActualBinCode"" TEXT NULL,
                ""ZoneType"" TEXT NOT NULL DEFAULT 'AMBIENT',
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""AssignedTo"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CompletedAt"" TEXT NULL,
                ""CompletedBy"" TEXT NULL,
                ""Remark"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_WmsPutawayTasks_OrgId_TaskNo"" ON ""WmsPutawayTasks"" (""OrgId"", ""TaskNo"")",
            @"CREATE TABLE IF NOT EXISTS ""WmsPickWaves"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_WmsPickWaves"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""WaveNo"" TEXT NOT NULL DEFAULT '',
                ""WarehouseId"" INTEGER NOT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'DRAFT',
                ""TotalOrders"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQty"" TEXT NOT NULL DEFAULT '0',
                ""PickedQty"" TEXT NOT NULL DEFAULT '0',
                ""PackedCartons"" INTEGER NOT NULL DEFAULT 0,
                ""CarrierName"" TEXT NULL,
                ""VehiclePlate"" TEXT NULL,
                ""TrackingNo"" TEXT NULL,
                ""PodSignedBy"" TEXT NULL,
                ""PodAt"" TEXT NULL,
                ""ReleasedAt"" TEXT NULL,
                ""PackedAt"" TEXT NULL,
                ""ShippedAt"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL,
                ""CreatedBy"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_WmsPickWaves_OrgId_WaveNo"" ON ""WmsPickWaves"" (""OrgId"", ""WaveNo"")",
            @"CREATE TABLE IF NOT EXISTS ""WmsPickWaveTasks"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_WmsPickWaveTasks"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""WaveId"" INTEGER NOT NULL,
                ""OrderNo"" TEXT NOT NULL DEFAULT '',
                ""StockDocId"" INTEGER NULL,
                ""ProductId"" INTEGER NOT NULL,
                ""BinCode"" TEXT NOT NULL DEFAULT '',
                ""ProductLotNo"" TEXT NULL,
                ""ExpiredDate"" TEXT NULL,
                ""QtyRequested"" TEXT NOT NULL DEFAULT '0',
                ""QtyPicked"" TEXT NOT NULL DEFAULT '0',
                ""CartonNo"" TEXT NULL,
                ""SsccCode"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""PickedAt"" TEXT NULL,
                ""PickedBy"" TEXT NULL
            )"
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
            ("SerialNo", "TEXT NULL"), ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL"), ("CodeGuid", "TEXT NULL"),
            ("QtyOutCross", "TEXT NOT NULL DEFAULT '0'"), ("QtyRemainCross", "TEXT NOT NULL DEFAULT '0'")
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
            ("ImageUrl", "TEXT NULL"),
            ("ProductImagePathList", "TEXT NULL"), ("ProductFilePathList", "TEXT NULL"),
            ("ListOfPrdDynamicFieldValue", "TEXT NULL"), ("ListAttribute", "TEXT NULL"),
            ("CustomField1", "TEXT NULL"), ("CustomField2", "TEXT NULL"), ("CustomField3", "TEXT NULL"),
            ("CustomField4", "TEXT NULL"), ("CustomField5", "TEXT NULL"),
            ("CodeGuid", "TEXT NULL"), ("SolutionCode", "TEXT NULL"), ("DTimeUsed", "TEXT NULL"),
            ("CreatedAt", "TEXT NOT NULL DEFAULT '2026-01-01 00:00:00'"), ("CreatedBy", "TEXT NULL"),
            ("UpdatedAt", "TEXT NULL"), ("UpdatedBy", "TEXT NULL"), ("LogLuAt", "TEXT NULL"), ("LogLuBy", "TEXT NULL")
        });

        await EnsureCols("InvBalanceLots", new[]
        {
            ("QtyBlockOk", "TEXT NOT NULL DEFAULT '0'"), ("QtyAvailOk", "TEXT NOT NULL DEFAULT '0'"),
            ("QtyTotalNg", "TEXT NOT NULL DEFAULT '0'"), ("QtyBlockNg", "TEXT NOT NULL DEFAULT '0'"),
            ("QtyAvailNg", "TEXT NOT NULL DEFAULT '0'"), ("ValDateExpired", "INTEGER NOT NULL DEFAULT 0"),
            ("LogLuBy", "TEXT NULL")
        });

        await EnsureCols("InvBalanceSerials", new[]
        {
            ("RefNoType", "TEXT NULL"), ("RefNoPk", "TEXT NULL"),
            ("BlockStatus", "TEXT NULL"), ("FlagNg", "INTEGER NOT NULL DEFAULT 0"),
            ("LogLuBy", "TEXT NULL")
        });

        await EnsureCols("InvCusReturnLots", new[]
        {
            ("ProductCodeRoot", "TEXT NULL"), ("ValDateExpired", "INTEGER NOT NULL DEFAULT 0"), ("Status", "TEXT NULL")
        });

        await EnsureCols("InvCusReturnSerials", new[]
        {
            ("ProductCodeRoot", "TEXT NULL"), ("Status", "TEXT NULL")
        });

        await EnsureCols("SalesOrders", new[]
        {
            ("OrderCF01", "TEXT NULL"), ("OrderCF02", "TEXT NULL"), ("OrderCF03", "TEXT NULL"),
            ("OrderCF04", "TEXT NULL"), ("OrderCF05", "TEXT NULL"), ("BusinessGroupCode", "TEXT NULL"),
            ("ApprDTimeUTC", "TEXT NULL"), ("ApprBy", "TEXT NULL"),
            ("DeliverStatus", "TEXT NULL"), ("InvoiceStatus", "TEXT NULL"),
            ("TotalValOrderBeforeVat", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalVatVal", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalValOrderAfterVat", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagSynced", "INTEGER NOT NULL DEFAULT 0")
        });

        await EnsureCols("InvCusReturnLines", new[]
        {
            ("FlagCombo", "INTEGER NOT NULL DEFAULT 0")
        });

        // ── Wave 9 EnsureCols ──
        await EnsureCols("Customers", new[]
        {
            ("CustomerAvatarName", "TEXT NULL"), ("CustomerAvatarPath", "TEXT NULL"), ("NetworkNntFullName", "TEXT NULL")
        });
        await EnsureCols("InvCusReturnSerials", new[]
        {
            ("NetworkId", "TEXT NULL")
        });
        await EnsureCols("PrdBoms", new[]
        {
            ("OrgIdParent", "TEXT NULL"), ("NetworkId", "TEXT NULL")
        });
        await EnsureCols("SysUsers", new[]
        {
            ("UserPassword", "TEXT NULL"), ("SysOrgId", "TEXT NULL"),
            ("LastLoginAt", "TEXT NULL"), ("LastLoginIp", "TEXT NULL"), ("FailedLoginCount", "INTEGER NOT NULL DEFAULT 0")
        });
        await EnsureCols("InvCostPriceHists", new[]
        {
            ("ProductName", "TEXT NULL"), ("UnitCode", "TEXT NULL"), ("UnitName", "TEXT NULL"),
            ("NetworkID", "TEXT NULL"), ("CalcPeriodName", "TEXT NULL"),
            ("FlagAllProduct", "INTEGER NOT NULL DEFAULT 0"), ("FlagIsCurrent", "INTEGER NOT NULL DEFAULT 1")
        });
        // ── Wave 10 EnsureCols ──
        await EnsureCols("InvOutFgs", new[]
        {
            ("DlCode", "TEXT NULL")
        });
        await EnsureCols("InvAudits", new[]
        {
            ("CycleStatus", "TEXT NOT NULL DEFAULT 'Draft'"),
            ("VarianceThresholdPct", "TEXT NOT NULL DEFAULT '2'"),
            ("TotalVarianceQty", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalVarianceValue", "TEXT NOT NULL DEFAULT '0'"),
            ("CountedAt", "TEXT NULL"), ("CountedBy", "TEXT NULL"),
            ("ApprovedVarianceAt", "TEXT NULL"), ("ApprovedVarianceBy", "TEXT NULL"),
            ("VarianceNote", "TEXT NULL")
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
        Add("Products", "ImageUrl", "text");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MediaAssets\" (\"Id\" text PRIMARY KEY, \"OwnerType\" text NOT NULL DEFAULT '', \"OwnerId\" text NOT NULL DEFAULT '', \"ContentType\" text NOT NULL DEFAULT 'image/png', \"Base64Data\" text NOT NULL DEFAULT '', \"UpdatedAtUtc\" text NOT NULL DEFAULT '')");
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

        // ── Wave 3 Postgres Tables + FK Indexes + Bổ sung cột Lô/Serial ──
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvAudits\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"WarehouseId\" integer NOT NULL, \"Status\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"UserCodeCreate\" text, \"UserNameCreate\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"ApprovedAt\" timestamp, \"ApprovedBy\" text, \"FinishedAt\" timestamp, \"FinishedBy\" text, \"CancelledAt\" timestamp, \"CancelledBy\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text, \"PostedInDocCode\" text, \"PostedOutDocCode\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvAudits_OrgId_Code\" ON {S}.\"InvAudits\" (\"OrgId\", \"Code\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvAuditLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"AuditId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeInit\" text, \"InvCodeActual\" text, \"QtyInit\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyActual\" numeric(18,2) NOT NULL DEFAULT 0, \"UpAudit\" numeric(18,2) NOT NULL DEFAULT 0, \"ValAudit\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRate\" numeric(18,2) NOT NULL DEFAULT 0, \"UnitCode\" text, \"InventoryAction\" text NOT NULL DEFAULT 'NORMAL', \"FlagExist\" boolean NOT NULL DEFAULT true, \"FlagAudit\" boolean NOT NULL DEFAULT false, \"StatusDtl\" text, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvAuditLines_AuditId\" ON {S}.\"InvAuditLines\" (\"AuditId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvAuditLots\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"AuditId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeInit\" text, \"InvCodeActual\" text, \"ProductLotNo\" text NOT NULL DEFAULT '', \"ProductLotNoActual\" text, \"QtyInit\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyActual\" numeric(18,2) NOT NULL DEFAULT 0, \"ProductionDate\" timestamp, \"ExpiredDate\" timestamp, \"ValDateExpired\" integer NOT NULL DEFAULT 0, \"FlagExist\" boolean NOT NULL DEFAULT true, \"InventoryAction\" text NOT NULL DEFAULT 'NORMAL', \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvAuditLots_AuditId\" ON {S}.\"InvAuditLots\" (\"AuditId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvAuditSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"AuditId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeInit\" text, \"InvCodeActual\" text, \"SerialNo\" text NOT NULL DEFAULT '', \"SerialNoActual\" text, \"ProductLotNo\" text, \"FlagExist\" boolean NOT NULL DEFAULT true, \"IsChecked\" boolean NOT NULL DEFAULT false, \"InventoryAction\" text NOT NULL DEFAULT 'NORMAL', \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvAuditSerials_AuditId\" ON {S}.\"InvAuditSerials\" (\"AuditId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvBalanceLots\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"WarehouseId\" integer NOT NULL, \"InvCode\" text NOT NULL DEFAULT '', \"ProductId\" integer NOT NULL, \"ProductLotNo\" text NOT NULL DEFAULT '', \"QtyTotalOk\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyBlockOk\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyAvailOk\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyTotalNg\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyBlockNg\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyAvailNg\" numeric(18,2) NOT NULL DEFAULT 0, \"ProductionDate\" timestamp, \"ExpiredDate\" timestamp, \"ValDateExpired\" integer NOT NULL DEFAULT 0, \"UpdatedAt\" timestamp NOT NULL DEFAULT now(), \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvBalanceLots_Key\" ON {S}.\"InvBalanceLots\" (\"OrgId\", \"WarehouseId\", \"ProductId\", \"ProductLotNo\", \"InvCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvBalanceSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"WarehouseId\" integer NOT NULL, \"InvCode\" text NOT NULL DEFAULT '', \"ProductId\" integer NOT NULL, \"SerialNo\" text NOT NULL DEFAULT '', \"ProductLotNo\" text, \"Status\" text NOT NULL DEFAULT 'AVAILABLE', \"RefNoType\" text, \"RefNoPk\" text, \"BlockStatus\" text, \"FlagNg\" boolean NOT NULL DEFAULT false, \"UpdatedAt\" timestamp NOT NULL DEFAULT now(), \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvBalanceSerials_Key\" ON {S}.\"InvBalanceSerials\" (\"OrgId\", \"WarehouseId\", \"ProductId\", \"SerialNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvCusReturnLots\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CusReturnId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"ProductCodeRoot\" text, \"InvCodeInActual\" text, \"ProductLotNo\" text NOT NULL DEFAULT '', \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"ProductionDate\" timestamp, \"ExpiredDate\" timestamp, \"ValDateExpired\" integer NOT NULL DEFAULT 0, \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvCusReturnLots_CusReturnId\" ON {S}.\"InvCusReturnLots\" (\"CusReturnId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvCusReturnSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CusReturnId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"ProductCodeRoot\" text, \"InvCodeInActual\" text, \"SerialNo\" text NOT NULL DEFAULT '', \"ProductLotNo\" text, \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvCusReturnSerials_CusReturnId\" ON {S}.\"InvCusReturnSerials\" (\"CusReturnId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SalesOrders\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"OrderNo\" text NOT NULL DEFAULT '', \"OrderNoSys\" text NOT NULL DEFAULT '', \"OrderType\" text NOT NULL DEFAULT 'ORDERSO', \"CustomerCode\" text, \"CustomerName\" text, \"WarehouseId\" integer, \"Status\" integer NOT NULL DEFAULT 1, \"OrderDate\" timestamp NOT NULL DEFAULT now(), \"Remark\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text, \"UpdatedAt\" timestamp, \"UpdatedBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SalesOrders_OrgId_OrderNo\" ON {S}.\"SalesOrders\" (\"OrgId\", \"OrderNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SalesOrderLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"SalesOrderId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"UnitCode\" text, \"QtyAppr\" numeric(18,2) NOT NULL DEFAULT 0, \"UpSell\" numeric(18,2) NOT NULL DEFAULT 0, \"Remark\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_SalesOrderLines_SalesOrderId\" ON {S}.\"SalesOrderLines\" (\"SalesOrderId\")");

        Add("InvBalanceLots", "QtyBlockOk", "numeric(18,2) NOT NULL DEFAULT 0"); Add("InvBalanceLots", "QtyAvailOk", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("InvBalanceLots", "QtyTotalNg", "numeric(18,2) NOT NULL DEFAULT 0"); Add("InvBalanceLots", "QtyBlockNg", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("InvBalanceLots", "QtyAvailNg", "numeric(18,2) NOT NULL DEFAULT 0"); Add("InvBalanceLots", "ValDateExpired", "integer NOT NULL DEFAULT 0");
        Add("InvBalanceLots", "LogLuBy", "text");
        Add("InvBalanceSerials", "RefNoType", "text"); Add("InvBalanceSerials", "RefNoPk", "text");
        Add("InvBalanceSerials", "BlockStatus", "text"); Add("InvBalanceSerials", "FlagNg", "boolean NOT NULL DEFAULT false");
        Add("InvBalanceSerials", "LogLuBy", "text");
        Add("InvCusReturnLots", "ProductCodeRoot", "text"); Add("InvCusReturnLots", "ValDateExpired", "integer NOT NULL DEFAULT 0"); Add("InvCusReturnLots", "Status", "text");
        Add("InvCusReturnSerials", "ProductCodeRoot", "text"); Add("InvCusReturnSerials", "Status", "text");

        // ── Wave 4 Postgres Tables ──
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvCostPriceHists\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ProductId\" integer, \"ProductCode\" text NOT NULL DEFAULT '', \"ProductCodeUser\" text DEFAULT '', \"ProductName\" text, \"UnitCode\" text, \"UnitName\" text, \"WarehouseId\" integer, \"InvCode\" text NOT NULL DEFAULT 'I', \"NetworkID\" text, \"EffectDTimeUTC\" timestamp NOT NULL, \"UpInv\" numeric(18,2) NOT NULL DEFAULT 0, \"FormNo\" text, \"CalcPeriodName\" text, \"FlagAllProduct\" boolean NOT NULL DEFAULT false, \"FlagIsCurrent\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text DEFAULT '', \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"UpdDTimeUTC\" timestamp, \"UpdBy\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"DROP INDEX IF EXISTS {S}.\"IX_InvCostPriceHists_Key\"");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvCostPriceHists_Key\" ON {S}.\"InvCostPriceHists\" (\"OrgId\", \"ProductId\", \"InvCode\", \"EffectDTimeUTC\")");
        Add("InvCostPriceHists", "ProductName", "text");
        Add("InvCostPriceHists", "UnitCode", "text");
        Add("InvCostPriceHists", "UnitName", "text");
        Add("InvCostPriceHists", "NetworkID", "text");
        Add("InvCostPriceHists", "CalcPeriodName", "text");
        Add("InvCostPriceHists", "FlagAllProduct", "boolean NOT NULL DEFAULT false");
        Add("InvCostPriceHists", "FlagIsCurrent", "boolean NOT NULL DEFAULT true");
        Add("SysUsers", "UserPassword", "text");
        Add("SysUsers", "SysOrgId", "text");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvMoveOrds\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"MoveOrdType\" text NOT NULL DEFAULT 'CHUYEN_KHO', \"FromWarehouseId\" integer NOT NULL, \"ToWarehouseId\" integer NOT NULL, \"InvAudNo\" text, \"Status\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"UserCodeCreate\" text, \"UserNameCreate\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"ApprovedAt\" timestamp, \"ApprovedBy\" text, \"CancelledAt\" timestamp, \"CancelledBy\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text, \"PostedDocCode\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvMoveOrds_OrgId_Code\" ON {S}.\"InvMoveOrds\" (\"OrgId\", \"Code\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvMoveOrdLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"MoveOrdId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeOut\" text, \"InvCodeIn\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"UpMove\" numeric(18,2) NOT NULL DEFAULT 0, \"ValMove\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRate\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat\" numeric(18,2) NOT NULL DEFAULT 0, \"ValAfterVat\" numeric(18,2) NOT NULL DEFAULT 0, \"UnitCode\" text, \"StatusDtl\" text, \"Remark\" text, \"FlagLot\" boolean NOT NULL DEFAULT false, \"FlagSerial\" boolean NOT NULL DEFAULT false, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvMoveOrdLines_MoveOrdId\" ON {S}.\"InvMoveOrdLines\" (\"MoveOrdId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvMoveOrdLots\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"MoveOrdId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeOut\" text, \"InvCodeIn\" text, \"ProductLotNo\" text NOT NULL DEFAULT '', \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvMoveOrdLots_MoveOrdId\" ON {S}.\"InvMoveOrdLots\" (\"MoveOrdId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvMoveOrdSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"MoveOrdId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeOut\" text, \"InvCodeIn\" text, \"SerialNo\" text NOT NULL DEFAULT '', \"ProductLotNo\" text, \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvMoveOrdSerials_MoveOrdId\" ON {S}.\"InvMoveOrdSerials\" (\"MoveOrdId\")");

        // ── Wave 5 Postgres Tables ──
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInQrs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DocId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"QrCode\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"BoxNo\" text, \"CanNo\" text, \"ProductLotNo\" text, \"ShiftInCode\" text, \"UserKcs\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvInQrs_Key\" ON {S}.\"InvInQrs\" (\"OrgId\", \"DocId\", \"QrCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInLots\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DocId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeInActual\" text, \"ProductLotNo\" text NOT NULL DEFAULT '', \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"ProductionDate\" timestamp, \"ExpiredDate\" timestamp, \"ValDateExpired\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"DROP INDEX IF EXISTS {S}.\"IX_InvInLots_Key\"");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvInLots_Key\" ON {S}.\"InvInLots\" (\"OrgId\", \"DocId\", \"ProductId\", \"ProductLotNo\", \"InvCodeInActual\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DocId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"InvCodeInActual\" text, \"SerialNo\" text NOT NULL DEFAULT '', \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvInSerials_Key\" ON {S}.\"InvInSerials\" (\"OrgId\", \"DocId\", \"ProductId\", \"SerialNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvOutAttachFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DocId\" integer NOT NULL, \"Idx\" integer NOT NULL DEFAULT 0, \"AttachFilePath\" text, \"AttachFileSpec\" text, \"FlagIsFilePath\" boolean NOT NULL DEFAULT true, \"AttachFileName\" text NOT NULL DEFAULT '', \"AttachFileDesc\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvOutAttachFiles_DocId\" ON {S}.\"InvOutAttachFiles\" (\"DocId\")");

        // ── Wave 6 Postgres Tables & Columns ──
        Add("SalesOrders", "OrderCF01", "text"); Add("SalesOrders", "OrderCF02", "text"); Add("SalesOrders", "OrderCF03", "text");
        Add("SalesOrders", "OrderCF04", "text"); Add("SalesOrders", "OrderCF05", "text"); Add("SalesOrders", "BusinessGroupCode", "text");
        Add("SalesOrders", "ApprDTimeUTC", "timestamp"); Add("SalesOrders", "ApprBy", "text");
        Add("SalesOrders", "DeliverStatus", "text"); Add("SalesOrders", "InvoiceStatus", "text");
        Add("SalesOrders", "TotalValOrderBeforeVat", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("SalesOrders", "TotalVatVal", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("SalesOrders", "TotalValOrderAfterVat", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("SalesOrders", "FlagSynced", "boolean NOT NULL DEFAULT false");

        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvOutFgs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"Mst\" text, \"FormOutType\" text, \"InvOutType\" text, \"InvCode\" text, \"PmType\" text, \"WarehouseId\" integer, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"ApprovedAt\" timestamp, \"ApprovedBy\" text, \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"Status\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text, \"InvFOutType\" text, \"PlateNo\" text, \"MoocNo\" text, \"DriverName\" text, \"DriverPhoneNo\" text, \"AgentCode\" text, \"CustomerName\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvOutFgs_OrgId_Code\" ON {S}.\"InvOutFgs\" (\"OrgId\", \"Code\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvOutFgLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"OutFgId\" integer NOT NULL, \"ProductId\" integer, \"PartCode\" text NOT NULL DEFAULT '', \"PartName\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"StatusDtl\" text, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvOutFgLines_OutFgId\" ON {S}.\"InvOutFgLines\" (\"OutFgId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SerRos\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"RoNoSys\" text NOT NULL DEFAULT '', \"RoNo\" text NOT NULL DEFAULT '', \"CustomerCodeSys\" text, \"CustomerCode\" text, \"CustomerName\" text, \"CustomerPhoneNo\" text, \"CustomerAddress\" text, \"PlateNo\" text, \"Vin\" text, \"ColorCode\" text, \"BrandCode\" text, \"ProductGrpCode\" text, \"ProductGrpName\" text, \"ProductCode\" text, \"EngineNo\" text, \"Km\" numeric(18,2) NOT NULL DEFAULT 0, \"CheckInDTimeUTC\" timestamp, \"CheckInBy\" text, \"AppDTimeUTC\" timestamp, \"PlanedDeliveryDTimeUTC\" timestamp, \"ActualDeliveryDTimeUTC\" timestamp, \"RoStatus\" text NOT NULL DEFAULT 'INGARAGE', \"RepairStatus\" text, \"FlagStop\" boolean NOT NULL DEFAULT false, \"FlagRoRepair\" boolean NOT NULL DEFAULT true, \"CreateName\" text, \"CreatedBy\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedBy\" text, \"UpdatedAt\" timestamp, \"Remark\" text, \"TotalValPart\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValService\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValRo\" numeric(18,2) NOT NULL DEFAULT 0, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SerRos_OrgId_RoNo\" ON {S}.\"SerRos\" (\"OrgId\", \"RoNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstManageNotifies\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"UserCode\" text NOT NULL DEFAULT '', \"UserName\" text NOT NULL DEFAULT '', \"Mst\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstManageNotifies_Key\" ON {S}.\"MstManageNotifies\" (\"OrgId\", \"UserCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstNotifyTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NotifyType\" text NOT NULL DEFAULT '', \"NotifyDesc\" text NOT NULL DEFAULT '', \"DefaultActive\" boolean NOT NULL DEFAULT false, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstNotifyTypes_Key\" ON {S}.\"MstNotifyTypes\" (\"OrgId\", \"NotifyType\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MapUserInNotifyTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"UserCode\" text NOT NULL DEFAULT '', \"NotifyType\" text NOT NULL DEFAULT '', \"FlagNotify\" boolean NOT NULL DEFAULT false, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MapUserInNotifyTypes_Key\" ON {S}.\"MapUserInNotifyTypes\" (\"OrgId\", \"UserCode\", \"NotifyType\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstBrands\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"BrandCode\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"BrandName\" text NOT NULL DEFAULT '', \"NetworkBrandCode\" text, \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstBrands_Key\" ON {S}.\"MstBrands\" (\"OrgId\", \"BrandCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"PrdBoms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ProductParentId\" integer, \"ProductCodeParent\" text NOT NULL DEFAULT '', \"ProductId\" integer, \"ProductCode\" text NOT NULL DEFAULT '', \"Qty\" numeric(18,4) NOT NULL DEFAULT 0, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_PrdBoms_Key\" ON {S}.\"PrdBoms\" (\"OrgId\", \"ProductCodeParent\", \"ProductCode\")");

        // ── Wave 7 Postgres Tables ──
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SysUsers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"UserCode\" text NOT NULL DEFAULT '', \"NetworkID\" text, \"UserName\" text NOT NULL DEFAULT '', \"UserPasswordHash\" text NOT NULL DEFAULT '', \"PhoneNo\" text, \"EMail\" text, \"Mst\" text, \"OrganCode\" text, \"DepartmentCode\" text, \"Position\" text, \"VerificationCode\" text, \"Avatar\" text, \"Uuid\" text, \"FlagDLAdmin\" text, \"FlagSysAdmin\" text, \"FlagNNTAdmin\" text, \"OrgIdRef\" text, \"CustomerCodeSys\" text, \"CustomerCode\" text, \"CustomerName\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"ACId\" text, \"ACAvatar\" text, \"ACEmail\" text, \"ACLanguage\" text, \"ACName\" text, \"ACPhone\" text, \"ACTimeZone\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUsers_OrgId_UserCode\" ON {S}.\"SysUsers\" (\"OrgId\", \"UserCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstNnts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Mst\" text NOT NULL DEFAULT '', \"OrgIdRef\" text, \"NntFullName\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"MstParent\" text, \"MstBuCode\" text, \"MstBuPattern\" text, \"MstLevel\" text, \"ProvinceCode\" text, \"DistrictCode\" text, \"DlCode\" text, \"NntAddress\" text, \"NntMobile\" text, \"NntPhone\" text, \"NntFax\" text, \"PresentBy\" text, \"BusinessRegNo\" text, \"NntPosition\" text, \"PresentIdNo\" text, \"PresentIdType\" text, \"GovTaxId\" text, \"ContactName\" text, \"ContactPhone\" text, \"ContactEmail\" text, \"Website\" text, \"CaNumber\" text, \"CaOrg\" text, \"CaEffStart\" timestamp, \"CaEffEnd\" timestamp, \"PackageCode\" text, \"CreatedDate\" timestamp NOT NULL DEFAULT now(), \"CreateBy\" text, \"AccNo\" text, \"AccHolder\" text, \"BankName\" text, \"BizType\" text, \"BizFieldCode\" text, \"BizSizeCode\" text, \"DealerType\" text, \"RegisterStatus\" text, \"TctStatus\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"Remark\" text, \"DepartmentCode\" text, \"DepartmentName\" text, \"AreaCode\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstNnts_OrgId_Mst\" ON {S}.\"MstNnts\" (\"OrgId\", \"Mst\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"OsInosPackages\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"PackageCode\" text NOT NULL DEFAULT '', \"Name\" text NOT NULL DEFAULT '', \"LicenseType\" text, \"Subscription\" text, \"Price\" numeric(18,2) NOT NULL DEFAULT 0, \"ImageUrl\" text, \"IntroUrl\" text, \"Description\" text, \"Detail\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"IsDiscountable\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OsInosPackages_OrgId_PackageCode\" ON {S}.\"OsInosPackages\" (\"OrgId\", \"PackageCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InosDiscountCodes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"DealerCode\" text, \"RemainQty\" integer NOT NULL DEFAULT 0, \"DiscountType\" text NOT NULL DEFAULT 'Dispose', \"DiscountAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"Description\" text, \"Enabled\" boolean NOT NULL DEFAULT true, \"EffectDateFrom\" timestamp NOT NULL DEFAULT now(), \"EffectDateTo\" timestamp NOT NULL DEFAULT now())");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InosDiscountCodes_OrgId_Code\" ON {S}.\"InosDiscountCodes\" (\"OrgId\", \"Code\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InosLicOrders\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"OrderCode\" text NOT NULL DEFAULT '', \"OrgIdRef\" text, \"Mst\" text, \"NetworkId\" text, \"CreateOrg\" boolean NOT NULL DEFAULT true, \"InosNetwork\" text, \"DiscountCode\" text, \"DiscountAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalCost\" numeric(18,2) NOT NULL DEFAULT 0, \"PaymentCode\" text, \"PaymentMethod\" text NOT NULL DEFAULT 'VNPAY', \"PaymentStatusDesc\" text, \"Status\" text NOT NULL DEFAULT 'PENDING', \"CreateDTime\" timestamp NOT NULL DEFAULT now(), \"ApproveDTime\" timestamp, \"CreateUserId\" text, \"Remark\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InosLicOrders_OrgId_OrderCode\" ON {S}.\"InosLicOrders\" (\"OrgId\", \"OrderCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InosLicOrderDetails\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"LicOrderId\" integer NOT NULL, \"LicId\" text, \"PackageId\" text NOT NULL DEFAULT '', \"PackageName\" text, \"Qty\" integer NOT NULL DEFAULT 1, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"OrderType\" text NOT NULL DEFAULT 'NEW')");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InosLicOrderDetails_LicOrderId\" ON {S}.\"InosLicOrderDetails\" (\"LicOrderId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstBusinessGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"BusinessType\" text NOT NULL DEFAULT 'DV', \"BusinessGroupCode\" text NOT NULL DEFAULT '', \"BusinessGroupName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"CodeGuid\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstBusinessGroups_Key\" ON {S}.\"MstBusinessGroups\" (\"OrgId\", \"BusinessGroupCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInFgs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Code\" text NOT NULL DEFAULT '', \"FormInType\" text, \"InvInType\" text, \"DlCode\" text, \"Mst\" text, \"InvCode\" text, \"WarehouseId\" integer, \"PmType\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"UpdatedAt\" timestamp, \"UpdatedBy\" text, \"ApprovedAt\" timestamp, \"ApprovedBy\" text, \"Status\" integer NOT NULL DEFAULT 0, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvInFgs_OrgId_Code\" ON {S}.\"InvInFgs\" (\"OrgId\", \"Code\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInFgLines\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InFgId\" integer NOT NULL, \"ProductId\" integer, \"PartCode\" text NOT NULL DEFAULT '', \"PartName\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"ProductionDate\" timestamp, \"StatusDtl\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvInFgLines_InFgId\" ON {S}.\"InvInFgLines\" (\"InFgId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInFgSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InFgId\" integer NOT NULL, \"ProductId\" integer, \"PartCode\" text NOT NULL DEFAULT '', \"SerialNo\" text NOT NULL DEFAULT '', \"Status\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_InvInFgSerials_InFgId\" ON {S}.\"InvInFgSerials\" (\"InFgId\")");

        // ── Wave 8 Postgres Tables & Columns ──
        Add("InvCusReturnLines", "FlagCombo", "boolean NOT NULL DEFAULT false");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstGovTaxIds\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GovTaxId\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"GovTaxIdParent\" text, \"GovTaxIdBuCode\" text, \"GovTaxIdBuPattern\" text, \"ProvinceCode\" text, \"DistrictCode\" text, \"GovTaxIdLevel\" text, \"GovTaxName\" text NOT NULL DEFAULT '', \"Level\" text, \"Address\" text, \"ContactEmail\" text, \"ContactPhone\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGovTaxIds_OrgId_GovTaxId\" ON {S}.\"MstGovTaxIds\" (\"OrgId\", \"GovTaxId\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstProvinces\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ProvinceCode\" text NOT NULL DEFAULT '', \"ProvinceName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstProvinces_OrgId_ProvinceCode\" ON {S}.\"MstProvinces\" (\"OrgId\", \"ProvinceCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstDistricts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DistrictCode\" text NOT NULL DEFAULT '', \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDistricts_OrgId_DistrictCode\" ON {S}.\"MstDistricts\" (\"OrgId\", \"DistrictCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstWards\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"WardCode\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictCode\" text NOT NULL DEFAULT '', \"WardName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstWards_OrgId_WardCode\" ON {S}.\"MstWards\" (\"OrgId\", \"WardCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SysGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GroupCode\" text NOT NULL DEFAULT '', \"GroupName\" text NOT NULL DEFAULT '', \"Mst\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysGroups_OrgId_GroupCode\" ON {S}.\"SysGroups\" (\"OrgId\", \"GroupCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SysObjects\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ObjectCode\" text NOT NULL DEFAULT '', \"ObjectName\" text NOT NULL DEFAULT '', \"ServiceCode\" text, \"ObjectType\" text NOT NULL DEFAULT 'MENU', \"FlagExecModal\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"ParentMenuCode\" text, \"FunctionCodesCsv\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjects_OrgId_ObjectCode\" ON {S}.\"SysObjects\" (\"OrgId\", \"ObjectCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SysAccesses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GroupCode\" text NOT NULL DEFAULT '', \"ObjectCode\" text NOT NULL DEFAULT '', \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysAccesses_OrgId_GroupCode_ObjectCode\" ON {S}.\"SysAccesses\" (\"OrgId\", \"GroupCode\", \"ObjectCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"SysUserInGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GroupCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"Mst\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserInGroups_OrgId_GroupCode_UserCode\" ON {S}.\"SysUserInGroups\" (\"OrgId\", \"GroupCode\", \"UserCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstUserMapInventories\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"OrgIdRef\" text, \"UserCode\" text NOT NULL DEFAULT '', \"InvCode\" text NOT NULL DEFAULT '', \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstUserMapInventories_OrgId_InvCode_UserCode\" ON {S}.\"MstUserMapInventories\" (\"OrgId\", \"InvCode\", \"UserCode\")");

        // ── Wave 9 Postgres Tables & Columns ──
        Add("Customers", "CustomerAvatarName", "text");
        Add("Customers", "CustomerAvatarPath", "text");
        Add("Customers", "NetworkNntFullName", "text");
        Add("InvCusReturnSerials", "NetworkId", "text");
        Add("PrdBoms", "OrgIdParent", "text");
        Add("PrdBoms", "NetworkId", "text");
        Add("SysUsers", "LastLoginAt", "timestamp");
        Add("SysUsers", "LastLoginIp", "text");
        Add("SysUsers", "FailedLoginCount", "integer NOT NULL DEFAULT 0");

        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstCustomerTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CustomerType\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"CustomerTypeName\" text NOT NULL DEFAULT '', \"CustomerTypeDesc\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCustomerTypes_OrgId_CustomerType\" ON {S}.\"MstCustomerTypes\" (\"OrgId\", \"CustomerType\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstGovIdTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"GovIdType\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"GovIdTypeName\" text NOT NULL DEFAULT '', \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGovIdTypes_OrgId_GovIdType\" ON {S}.\"MstGovIdTypes\" (\"OrgId\", \"GovIdType\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstCustomerInAreas\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"CustomerCodeSys\" text NOT NULL DEFAULT '', \"AreaCode\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCustomerInAreas_OrgId_CustomerCodeSys_AreaCode\" ON {S}.\"MstCustomerInAreas\" (\"OrgId\", \"CustomerCodeSys\", \"AreaCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"InvInventorySecrets\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"SerialNo\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"Mst\" text, \"OrgIdRef\" text, \"GenTimesNo\" text, \"SecretNo\" text NOT NULL DEFAULT '', \"QrSerialNo\" text, \"FlagMap\" boolean NOT NULL DEFAULT false, \"FlagUsed\" boolean NOT NULL DEFAULT false, \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvInventorySecrets_OrgId_SerialNo\" ON {S}.\"InvInventorySecrets\" (\"OrgId\", \"SerialNo\")");

        // ── Wave 10 Postgres Tables & Columns ──
        Add("Products", "SolutionCode", "text");
        Add("DocLines", "QtyOutCross", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("DocLines", "QtyRemainCross", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("InvOutFgs", "DlCode", "text");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"MstSsccTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"SsccType\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"SsccTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstSsccTypes_OrgId_SsccType\" ON {S}.\"MstSsccTypes\" (\"OrgId\", \"SsccType\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"ProductCustomFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ProductCustomFieldCode\" text NOT NULL DEFAULT '', \"NetworkId\" text, \"ProductCustomFieldName\" text NOT NULL DEFAULT '', \"DbPhysicalType\" text NOT NULL DEFAULT 'TEXT', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ProductCustomFields_OrgId_ProductCustomFieldCode\" ON {S}.\"ProductCustomFields\" (\"OrgId\", \"ProductCustomFieldCode\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"WmsMediaFiles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"Folder\" text NOT NULL DEFAULT '/ChungTuKho', \"FileName\" text NOT NULL DEFAULT '', \"ContentType\" text NOT NULL DEFAULT 'application/octet-stream', \"SizeBytes\" bigint NOT NULL DEFAULT 0, \"UrlPath\" text NOT NULL DEFAULT '', \"ContentBase64\" text, \"RefEntity\" text, \"RefCode\" text, \"Remark\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)");
        sql.Add($"CREATE INDEX IF NOT EXISTS \"IX_WmsMediaFiles_OrgId_Folder_FileName\" ON {S}.\"WmsMediaFiles\" (\"OrgId\", \"Folder\", \"FileName\")");

        // ── Enterprise WMS Execution Postgres Tables & Columns ──
        Add("InvAudits", "CycleStatus", "text NOT NULL DEFAULT 'Draft'");
        Add("InvAudits", "VarianceThresholdPct", "numeric(18,2) NOT NULL DEFAULT 2");
        Add("InvAudits", "TotalVarianceQty", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("InvAudits", "TotalVarianceValue", "numeric(18,2) NOT NULL DEFAULT 0");
        Add("InvAudits", "CountedAt", "timestamp"); Add("InvAudits", "CountedBy", "text");
        Add("InvAudits", "ApprovedVarianceAt", "timestamp"); Add("InvAudits", "ApprovedVarianceBy", "text");
        Add("InvAudits", "VarianceNote", "text");

        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"WmsStockReservations\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"ReservationNo\" text NOT NULL DEFAULT '', \"RefType\" text NOT NULL DEFAULT 'SO', \"RefNo\" text NOT NULL DEFAULT '', \"WarehouseId\" integer NOT NULL, \"InvCode\" text NOT NULL DEFAULT '', \"ProductId\" integer NOT NULL, \"ProductLotNo\" text NOT NULL DEFAULT '', \"ExpiredDate\" timestamp, \"QtyReserved\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyPicked\" numeric(18,2) NOT NULL DEFAULT 0, \"Status\" text NOT NULL DEFAULT 'RESERVED', \"ExpiresAtUtc\" timestamp, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"ReleasedAt\" timestamp, \"ReleasedBy\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WmsStockReservations_OrgId_ReservationNo\" ON {S}.\"WmsStockReservations\" (\"OrgId\", \"ReservationNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"WmsPutawayTasks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"TaskNo\" text NOT NULL DEFAULT '', \"StockDocId\" integer NOT NULL, \"DocCode\" text NOT NULL DEFAULT '', \"WarehouseId\" integer NOT NULL, \"ProductId\" integer NOT NULL, \"ProductLotNo\" text, \"SerialNo\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"SuggestedBinCode\" text NOT NULL DEFAULT '', \"ActualBinCode\" text, \"ZoneType\" text NOT NULL DEFAULT 'AMBIENT', \"Status\" text NOT NULL DEFAULT 'PENDING', \"AssignedTo\" text, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CompletedAt\" timestamp, \"CompletedBy\" text, \"Remark\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WmsPutawayTasks_OrgId_TaskNo\" ON {S}.\"WmsPutawayTasks\" (\"OrgId\", \"TaskNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"WmsPickWaves\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"WaveNo\" text NOT NULL DEFAULT '', \"WarehouseId\" integer NOT NULL, \"Status\" text NOT NULL DEFAULT 'DRAFT', \"TotalOrders\" integer NOT NULL DEFAULT 0, \"TotalQty\" numeric(18,2) NOT NULL DEFAULT 0, \"PickedQty\" numeric(18,2) NOT NULL DEFAULT 0, \"PackedCartons\" integer NOT NULL DEFAULT 0, \"CarrierName\" text, \"VehiclePlate\" text, \"TrackingNo\" text, \"PodSignedBy\" text, \"PodAt\" timestamp, \"ReleasedAt\" timestamp, \"PackedAt\" timestamp, \"ShippedAt\" timestamp, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"CreatedBy\" text NOT NULL DEFAULT '', \"Remark\" text)");
        sql.Add($"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WmsPickWaves_OrgId_WaveNo\" ON {S}.\"WmsPickWaves\" (\"OrgId\", \"WaveNo\")");
        sql.Add($"CREATE TABLE IF NOT EXISTS {S}.\"WmsPickWaveTasks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"WaveId\" integer NOT NULL, \"OrderNo\" text NOT NULL DEFAULT '', \"StockDocId\" integer, \"ProductId\" integer NOT NULL, \"BinCode\" text NOT NULL DEFAULT '', \"ProductLotNo\" text, \"ExpiredDate\" timestamp, \"QtyRequested\" numeric(18,2) NOT NULL DEFAULT 0, \"QtyPicked\" numeric(18,2) NOT NULL DEFAULT 0, \"CartonNo\" text, \"SsccCode\" text, \"Status\" text NOT NULL DEFAULT 'PENDING', \"PickedAt\" timestamp, \"PickedBy\" text)");

        foreach (var s in sql)
        {
            try { await db.Database.ExecuteSqlRawAsync(s); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Postgres migration warning: {0}", ex.Message); }
        }
    }
}
