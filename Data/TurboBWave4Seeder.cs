using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Migration idempotent (SQLite + PostgreSQL) &amp; seed dữ liệu mẫu cho Turbo-B Wave 4
/// (<c>SysUsers</c> mở rộng, <c>SysStopServiceRequests</c>, <c>MstNetworks</c>, <c>OsInosPackages</c>,
/// <c>OsInosDiscountCodes</c>, <c>OsInosOrders</c>, <c>OsInosOrderDetails</c>, <c>OsInosOrgLicenses</c>,
/// <c>InvFInventoryInFGs</c>, <c>InvFInventoryInFGDtls</c>, <c>InvFInventoryInFGInstSerials</c>).
/// Tách riêng để hạn chế xung đột merge về <c>master</c>.
/// </summary>
public static class TurboBWave4Seeder
{
    public static string HashPassword(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw.Trim()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);

        // Bảo đảm các SysUser đã seed từ Wave 2 có mật khẩu mặc định và thông tin Network/MST
        var users = await db.SysUsers.ToListAsync();
        var changedUsers = false;
        foreach (var u in users)
        {
            if (string.IsNullOrWhiteSpace(u.UserPassword) && !TenantContext.IsBlockedSampleKey("123456")) // chỉ để chạy thử trên máy phát triển
            {
                u.UserPassword = HashPassword("123456");
                changedUsers = true;
            }
            if (string.IsNullOrWhiteSpace(u.NetworkId)) { u.NetworkId = "NET-HTC-01"; changedUsers = true; }
            if (string.IsNullOrWhiteSpace(u.Mst)) { u.Mst = "0100109106"; changedUsers = true; }
            if (string.IsNullOrWhiteSpace(u.SysOrgId)) { u.SysOrgId = TenantContext.DefaultOrgId.ToString("D"); changedUsers = true; }
        }
        if (changedUsers) await db.SaveChangesAsync();

        if (!await db.MstNetworks.AnyAsync())
        {
            db.MstNetworks.AddRange(
                new MstNetwork
                {
                    NetworkId = "NET-HTC-01",
                    NetworkName = "Hyundai Thành Công Network",
                    GroupNetworkID = "GRP-HTC",
                    CoreAddr = "https://core.vinacore.vn",
                    PingAddr = "https://ping.vinacore.vn",
                    XSysAddr = "https://xsys.vinacore.vn",
                    WSUrlAddr = "https://ws.vinacore.vn/api",
                    DBUrlAddr = "db-htc-01.internal",
                    Mst = "0100109106",
                    OrgIDSln = "HTC-SLN-01",
                    OrgName = "Hyundai Thành Công Việt Nam",
                    OrderCode = "ORD-2026-0001",
                    PackageId = "PKG-PRO-1Y",
                    BizType = "AUTO_PARTS",
                    BizField = "Kho vận & Phụ tùng ô tô",
                    OrgSize = "50-200",
                    ContactName = "Nguyễn Văn Quản Trị",
                    Email = "admin@vinacore.vn",
                    PhoneNo = "0901000001",
                    FlagNetworkExist = true,
                    GenStatus = "READY",
                    FlagActive = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                },
                new MstNetwork
                {
                    NetworkId = "NET-HTC-02",
                    NetworkName = "Đại lý Hyundai Miền Nam Network",
                    GroupNetworkID = "GRP-DEALER",
                    CoreAddr = "https://core.hcm.vinacore.vn",
                    PingAddr = "https://ping.hcm.vinacore.vn",
                    XSysAddr = "https://xsys.hcm.vinacore.vn",
                    WSUrlAddr = "https://ws.hcm.vinacore.vn/api",
                    DBUrlAddr = "db-hcm-02.internal",
                    Mst = "0312345678",
                    OrgIDSln = "HTC-SLN-02",
                    OrgName = "Đại lý Hyundai Miền Nam",
                    OrderCode = "ORD-2026-0002",
                    PackageId = "PKG-STD-1Y",
                    BizType = "DEALER",
                    BizField = "Thương mại & Dịch vụ",
                    OrgSize = "20-50",
                    ContactName = "Lê Thị Thủ",
                    Email = "kho.hcm@vinacore.vn",
                    PhoneNo = "0909444555",
                    FlagNetworkExist = false,
                    GenStatus = "PENDING",
                    FlagActive = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosPackages.AnyAsync(p => p.PackageCode == "PKG-STD-1Y"))
        {
            var existPkgs = (await db.OsInosPackages.Select(p => p.PackageCode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var toAddPkgs = new[]
            {
                new OsInosPackage
                {
                    PackageCode = "PKG-STD-1Y",
                    Name = "Gói Kho Tiêu Chuẩn (1 Năm)",
                    LicenseType = "MAIN",
                    Subscription = "1Y",
                    Price = 3_600_000m,
                    Description = "Quản lý nhập xuất tồn 3 kho, 5 tài khoản người dùng",
                    Detail = "Hỗ trợ mã vạch, kiểm kê định kỳ, báo cáo tồn kho chuẩn",
                    FlagActive = true,
                    IsDiscountable = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                },
                new OsInosPackage
                {
                    PackageCode = "PKG-PRO-1Y",
                    Name = "Gói Kho Chuyên Nghiệp (1 Năm)",
                    LicenseType = "MAIN",
                    Subscription = "1Y",
                    Price = 7_200_000m,
                    Description = "Không giới hạn kho, quản lý Lô/Serial & QR InBrand",
                    Detail = "Đầy đủ phân hệ nhập kho thành phẩm, cảnh báo tồn tối thiểu, API DMS",
                    FlagActive = true,
                    IsDiscountable = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                },
                new OsInosPackage
                {
                    PackageCode = "PKG-ADD-USER5",
                    Name = "Gói Mở Rộng +5 Người Dùng",
                    LicenseType = "ADDON",
                    Subscription = "1Y",
                    Price = 1_200_000m,
                    Description = "Bổ sung 5 tài khoản truy cập đồng thời",
                    Detail = "Áp dụng cho mọi mạng doanh nghiệp đang hoạt động",
                    FlagActive = true,
                    IsDiscountable = false,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                }
            }.Where(p => !existPkgs.Contains(p.PackageCode)).ToList();
            if (toAddPkgs.Count > 0) { db.OsInosPackages.AddRange(toAddPkgs); await db.SaveChangesAsync(); }
        }

        if (!await db.OsInosDiscountCodes.AnyAsync())
        {
            db.OsInosDiscountCodes.AddRange(
                new OsInosDiscountCode
                {
                    DiscountCode = "IDOC10",
                    DlCode = "DL-VN-01",
                    DiscountType = "1",
                    DiscountAmount = 10m,
                    RemainQty = 50,
                    EffectDateFrom = DateTime.UtcNow.AddDays(-30),
                    EffectDateTo = DateTime.UtcNow.AddDays(180),
                    Enabled = true,
                    FlagActive = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                },
                new OsInosDiscountCode
                {
                    DiscountCode = "GIAM500K",
                    DlCode = "DL-VN-01",
                    DiscountType = "2",
                    DiscountAmount = 500_000m,
                    RemainQty = 20,
                    EffectDateFrom = DateTime.UtcNow.AddDays(-10),
                    EffectDateTo = DateTime.UtcNow.AddDays(90),
                    Enabled = true,
                    FlagActive = true,
                    LogLuAt = DateTime.UtcNow,
                    LogLuBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosOrders.AnyAsync())
        {
            var ord1 = new OsInosOrder
            {
                OrderCode = "ORD-2026-0001",
                InosOrgId = TenantContext.DefaultOrgId.ToString("D"),
                DlCode = "DL-VN-01",
                DiscountCode = "IDOC10",
                TotalCost = 7_200_000m,
                DiscountVal = 720_000m,
                TotalAmountActual = 6_480_000m,
                PaymentType = "0",
                PaymentCode = "VNP20260001",
                PaymentStatusDesc = "Thanh toán VNPay thành công",
                Status = "APPROVED",
                CreateDTime = DateTime.UtcNow.AddDays(-10),
                ApproveDTime = DateTime.UtcNow.AddDays(-10),
                CreateUserId = "ADMIN",
                Remark = "Đăng ký mới mạng NET-HTC-01",
                VnpResponseCode = "00",
                VnpTransactionNo = "14567890",
                VnpTxnRef = "VNP20260001",
                VnpBankCode = "NCB",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = "seed",
                Details =
                [
                    new OsInosOrderDetail { PackageId = "PKG-PRO-1Y", PackageName = "Gói Kho Chuyên Nghiệp (1 Năm)", Qty = 1, Price = 7_200_000m, Amount = 7_200_000m }
                ]
            };
            var ord2 = new OsInosOrder
            {
                OrderCode = "ORD-2026-0002",
                InosOrgId = TenantContext.DefaultOrgId.ToString("D"),
                DlCode = "DL-VN-01",
                TotalCost = 3_600_000m,
                DiscountVal = 0m,
                TotalAmountActual = 3_600_000m,
                PaymentType = "0",
                PaymentCode = "VNP20260002",
                PaymentStatusDesc = "Chờ xác nhận VNPay",
                Status = "PENDING",
                CreateDTime = DateTime.UtcNow.AddDays(-1),
                CreateUserId = "ADMIN",
                Remark = "Đơn đăng ký chờ kích hoạt mạng NET-HTC-02",
                VnpTxnRef = "VNP20260002",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = "seed",
                Details =
                [
                    new OsInosOrderDetail { PackageId = "PKG-STD-1Y", PackageName = "Gói Kho Tiêu Chuẩn (1 Năm)", Qty = 1, Price = 3_600_000m, Amount = 3_600_000m }
                ]
            };
            db.OsInosOrders.AddRange(ord1, ord2);
            await db.SaveChangesAsync();
        }

        if (!await db.OsInosOrgLicenses.AnyAsync())
        {
            db.OsInosOrgLicenses.Add(new OsInosOrgLicense
            {
                LicenseKey = "LIC-HTC-2026-0001",
                InosOrgId = TenantContext.DefaultOrgId.ToString("D"),
                PackageId = "PKG-PRO-1Y",
                OrderCode = "ORD-2026-0001",
                StartDate = DateTime.UtcNow.AddDays(-10),
                EndDate = DateTime.UtcNow.AddDays(355),
                LicStatus = "ACTIVE",
                LogLuAt = DateTime.UtcNow,
                LogLuBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.InvFInventoryInFGs.AnyAsync())
        {
            var fg1 = new InvFInventoryInFG
            {
                IF_InvInFGNo = "PNFG-202608-001",
                FormInType = "NHAP_TP",
                InvInType = "FG",
                DLCode = "DL-VN-01",
                MST = "0100109106",
                InvCode = "KHO-HN",
                PMType = "PHUTUNG",
                CreateDTimeUTC = DateTime.UtcNow.AddDays(-3),
                CreateBy = "ADMIN",
                IF_InvInFGStatus = "PENDING",
                Remark = "Nhập kho thành phẩm lô đầu tháng 8",
                LogLUDTimeUTC = DateTime.UtcNow.AddDays(-3),
                LogLUBy = "seed",
                Details =
                [
                    new InvFInventoryInFGDtl
                    {
                        IF_InvInFGNo = "PNFG-202608-001",
                        PartCode = "PT-LOC-DAU",
                        PartName = "Lọc dầu động cơ",
                        PartNameFS = "Lọc dầu động cơ Hyundai Genuine",
                        Qty = 15m,
                        ProductionDate = DateTime.UtcNow.Date.AddDays(-15),
                        IF_InvInFGStatusDtl = "PENDING",
                        FormInType = "NHAP_TP",
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    },
                    new InvFInventoryInFGDtl
                    {
                        IF_InvInFGNo = "PNFG-202608-001",
                        PartCode = "PT-BUGI",
                        PartName = "Bugi đánh lửa",
                        PartNameFS = "Bugi đánh lửa Iridium OEM",
                        Qty = 20m,
                        ProductionDate = DateTime.UtcNow.Date.AddDays(-10),
                        IF_InvInFGStatusDtl = "PENDING",
                        FormInType = "NHAP_TP",
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    }
                ],
                Serials =
                [
                    new InvFInventoryInFGInstSerial { IF_InvInFGNo = "PNFG-202608-001", PartCode = "PT-LOC-DAU", SerialNo = "INB-LOCDAU-26080001", IF_InvInFGISStatus = "OPEN", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                    new InvFInventoryInFGInstSerial { IF_InvInFGNo = "PNFG-202608-001", PartCode = "PT-LOC-DAU", SerialNo = "INB-LOCDAU-26080002", IF_InvInFGISStatus = "OPEN", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                    new InvFInventoryInFGInstSerial { IF_InvInFGNo = "PNFG-202608-001", PartCode = "PT-BUGI", SerialNo = "INB-BUGI-26080001", IF_InvInFGISStatus = "OPEN", LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" }
                ]
            };
            db.InvFInventoryInFGs.Add(fg1);
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        // Bảo đảm bảng SysUsers (từ W2) có đủ 100% cột Sys_User (W4)
        await EnsureSqliteColumnsAsync(db, "SysUsers",
        [
            ("UserPassword", "TEXT NULL"),
            ("NetworkId", "TEXT NULL"),
            ("OrganCode", "TEXT NULL"),
            ("DepartmentCode", "TEXT NULL"),
            ("Position", "TEXT NULL"),
            ("VerificationCode", "TEXT NULL"),
            ("Avatar", "TEXT NULL"),
            ("Uuid", "TEXT NULL"),
            ("FlagDlAdmin", "TEXT NULL"),
            ("FlagSysAdmin", "TEXT NULL"),
            ("FlagNntAdmin", "TEXT NULL"),
            ("SysOrgId", "TEXT NULL"),
            ("CustomerCodeSys", "TEXT NULL"),
            ("CustomerCode", "TEXT NULL"),
            ("CustomerName", "TEXT NULL"),
            ("AcId", "TEXT NULL"),
            ("AcAvatar", "TEXT NULL"),
            ("AcEmail", "TEXT NULL"),
            ("AcLanguage", "TEXT NULL"),
            ("AcName", "TEXT NULL"),
            ("AcPhone", "TEXT NULL"),
            ("AcTimeZone", "TEXT NULL")
        ]);
        await EnsureSqliteColumnsAsync(db, "MstNetworks",
        [
            ("NetworkName", "TEXT NULL"),
            ("GroupNetworkID", "TEXT NULL"),
            ("CoreAddr", "TEXT NULL"),
            ("PingAddr", "TEXT NULL"),
            ("XSysAddr", "TEXT NULL"),
            ("WSUrlAddr", "TEXT NULL"),
            ("DBUrlAddr", "TEXT NULL"),
            ("OrgIDSln", "TEXT NULL")
        ]);

        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""SysStopServiceRequests"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SysStopServiceRequests"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""ReasonCode"" TEXT NOT NULL DEFAULT '',
                ""ReasonText"" TEXT NOT NULL DEFAULT '',
                ""OtherReasonDetail"" TEXT NULL,
                ""ReqStopDate"" TEXT NOT NULL,
                ""ServiceStopStatus"" TEXT NOT NULL DEFAULT 'PENDING',
                ""Remark"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE TABLE IF NOT EXISTS ""MstNetworks"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MstNetworks"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkId"" TEXT NOT NULL DEFAULT '',
                ""NetworkName"" TEXT NULL,
                ""GroupNetworkID"" TEXT NULL,
                ""CoreAddr"" TEXT NULL,
                ""PingAddr"" TEXT NULL,
                ""XSysAddr"" TEXT NULL,
                ""WSUrlAddr"" TEXT NULL,
                ""DBUrlAddr"" TEXT NULL,
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""OrgIDSln"" TEXT NULL,
                ""OrgName"" TEXT NOT NULL DEFAULT '',
                ""OrderCode"" TEXT NULL,
                ""PackageId"" TEXT NULL,
                ""BizType"" TEXT NULL,
                ""BizField"" TEXT NULL,
                ""OrgSize"" TEXT NULL,
                ""ContactName"" TEXT NULL,
                ""Email"" TEXT NULL,
                ""PhoneNo"" TEXT NULL,
                ""FlagNetworkExist"" INTEGER NOT NULL DEFAULT 0,
                ""GenStatus"" TEXT NOT NULL DEFAULT 'PENDING',
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstNetworks_OrgId_NetworkId"" ON ""MstNetworks"" (""OrgId"", ""NetworkId"")",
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
            @"CREATE TABLE IF NOT EXISTS ""OsInosDiscountCodes"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_OsInosDiscountCodes"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DiscountCode"" TEXT NOT NULL DEFAULT '',
                ""DlCode"" TEXT NULL,
                ""DiscountType"" TEXT NOT NULL DEFAULT '1',
                ""DiscountAmount"" TEXT NOT NULL DEFAULT '0',
                ""RemainQty"" INTEGER NOT NULL DEFAULT 0,
                ""EffectDateFrom"" TEXT NOT NULL,
                ""EffectDateTo"" TEXT NOT NULL,
                ""Enabled"" INTEGER NOT NULL DEFAULT 1,
                ""FlagActive"" INTEGER NOT NULL DEFAULT 1,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_OsInosDiscountCodes_OrgId_DiscountCode"" ON ""OsInosDiscountCodes"" (""OrgId"", ""DiscountCode"")",
            @"CREATE TABLE IF NOT EXISTS ""OsInosOrders"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_OsInosOrders"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""OrderCode"" TEXT NOT NULL DEFAULT '',
                ""InosOrgId"" TEXT NULL,
                ""DlCode"" TEXT NULL,
                ""DiscountCode"" TEXT NULL,
                ""TotalCost"" TEXT NOT NULL DEFAULT '0',
                ""DiscountVal"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmountActual"" TEXT NOT NULL DEFAULT '0',
                ""PaymentType"" TEXT NOT NULL DEFAULT '0',
                ""PaymentCode"" TEXT NULL,
                ""PaymentStatusDesc"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""CreateDTime"" TEXT NOT NULL,
                ""ApproveDTime"" TEXT NULL,
                ""CreateUserId"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""VnpResponseCode"" TEXT NULL,
                ""VnpTransactionNo"" TEXT NULL,
                ""VnpTxnRef"" TEXT NULL,
                ""VnpBankCode"" TEXT NULL,
                ""VnpBankTranNo"" TEXT NULL,
                ""VnpCardType"" TEXT NULL,
                ""VnpOrderInfo"" TEXT NULL,
                ""VnpPayDate"" TEXT NULL,
                ""VnpTmnCode"" TEXT NULL,
                ""VnpSecureHash"" TEXT NULL,
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_OsInosOrders_OrgId_OrderCode"" ON ""OsInosOrders"" (""OrgId"", ""OrderCode"")",
            @"CREATE TABLE IF NOT EXISTS ""OsInosOrderDetails"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_OsInosOrderDetails"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""OsInosOrderId"" INTEGER NOT NULL,
                ""PackageId"" TEXT NOT NULL DEFAULT '',
                ""PackageName"" TEXT NULL,
                ""Qty"" INTEGER NOT NULL DEFAULT 1,
                ""Price"" TEXT NOT NULL DEFAULT '0',
                ""Amount"" TEXT NOT NULL DEFAULT '0',
                CONSTRAINT ""FK_OsInosOrderDetails_OsInosOrders_OsInosOrderId"" FOREIGN KEY (""OsInosOrderId"") REFERENCES ""OsInosOrders"" (""Id"") ON DELETE CASCADE
            )",
            @"CREATE TABLE IF NOT EXISTS ""OsInosOrgLicenses"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_OsInosOrgLicenses"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""LicenseKey"" TEXT NOT NULL DEFAULT '',
                ""InosOrgId"" TEXT NULL,
                ""PackageId"" TEXT NOT NULL DEFAULT '',
                ""OrderCode"" TEXT NULL,
                ""StartDate"" TEXT NOT NULL,
                ""EndDate"" TEXT NOT NULL,
                ""LicStatus"" TEXT NOT NULL DEFAULT 'ACTIVE',
                ""LogLuAt"" TEXT NULL,
                ""LogLuBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_OsInosOrgLicenses_OrgId_LicenseKey"" ON ""OsInosOrgLicenses"" (""OrgId"", ""LicenseKey"")",
            @"CREATE TABLE IF NOT EXISTS ""InvFInventoryInFGs"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvFInventoryInFGs"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""IF_InvInFGNo"" TEXT NOT NULL DEFAULT '',
                ""FormInType"" TEXT NULL,
                ""InvInType"" TEXT NULL,
                ""DLCode"" TEXT NULL,
                ""MST"" TEXT NULL,
                ""InvCode"" TEXT NOT NULL DEFAULT '',
                ""PMType"" TEXT NULL,
                ""CreateDTimeUTC"" TEXT NOT NULL,
                ""CreateBy"" TEXT NULL,
                ""LUDTimeUTC"" TEXT NULL,
                ""LUBy"" TEXT NULL,
                ""ApprDTimeUTC"" TEXT NULL,
                ""ApprBy"" TEXT NULL,
                ""IF_InvInFGStatus"" TEXT NOT NULL DEFAULT 'PENDING',
                ""Remark"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvFInventoryInFGs_OrgId_IF_InvInFGNo"" ON ""InvFInventoryInFGs"" (""OrgId"", ""IF_InvInFGNo"")",
            @"CREATE TABLE IF NOT EXISTS ""InvFInventoryInFGDtls"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvFInventoryInFGDtls"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvFInventoryInFGId"" INTEGER NOT NULL,
                ""IF_InvInFGNo"" TEXT NOT NULL DEFAULT '',
                ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""PartName"" TEXT NULL,
                ""PartNameFS"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""ProductionDate"" TEXT NULL,
                ""IF_InvInFGStatusDtl"" TEXT NULL,
                ""FormInType"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                CONSTRAINT ""FK_InvFInventoryInFGDtls_InvFInventoryInFGs_InvFInventoryInFGId"" FOREIGN KEY (""InvFInventoryInFGId"") REFERENCES ""InvFInventoryInFGs"" (""Id"") ON DELETE CASCADE
            )",
            @"CREATE TABLE IF NOT EXISTS ""InvFInventoryInFGInstSerials"" (
                ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_InvFInventoryInFGInstSerials"" PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvFInventoryInFGId"" INTEGER NOT NULL,
                ""IF_InvInFGNo"" TEXT NOT NULL DEFAULT '',
                ""PartCode"" TEXT NOT NULL DEFAULT '',
                ""SerialNo"" TEXT NOT NULL DEFAULT '',
                ""IF_InvInFGISStatus"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                CONSTRAINT ""FK_InvFInventoryInFGInstSerials_InvFInventoryInFGs_InvFInventoryInFGId"" FOREIGN KEY (""InvFInventoryInFGId"") REFERENCES ""InvFInventoryInFGs"" (""Id"") ON DELETE CASCADE
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvFInventoryInFGInstSerials_OrgId_No_Part_Ser"" ON ""InvFInventoryInFGInstSerials"" (""OrgId"", ""IF_InvInFGNo"", ""PartCode"", ""SerialNo"")"
        };
        foreach (var s in stmts)
            await db.Database.ExecuteSqlRawAsync(s);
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
            // SysUsers extensions
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"UserPassword\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"NetworkId\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"OrganCode\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"DepartmentCode\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"Position\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"VerificationCode\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"Avatar\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"Uuid\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"FlagDlAdmin\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"FlagSysAdmin\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"FlagNntAdmin\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"SysOrgId\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"CustomerCodeSys\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"CustomerCode\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"CustomerName\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcId\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcAvatar\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcEmail\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcLanguage\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcName\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcPhone\" text",
            $"ALTER TABLE {S}.\"SysUsers\" ADD COLUMN IF NOT EXISTS \"AcTimeZone\" text",

            $"CREATE TABLE IF NOT EXISTS {S}.\"SysStopServiceRequests\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text, \"Mst\" text, \"UserCode\" text NOT NULL DEFAULT '', \"ReasonCode\" text NOT NULL DEFAULT '', \"ReasonText\" text NOT NULL DEFAULT '', \"OtherReasonDetail\" text, \"ReqStopDate\" timestamp NOT NULL DEFAULT now(), \"ServiceStopStatus\" text NOT NULL DEFAULT 'PENDING', \"Remark\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE TABLE IF NOT EXISTS {S}.\"MstNetworks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"NetworkId\" text NOT NULL DEFAULT '', \"NetworkName\" text, \"GroupNetworkID\" text, \"CoreAddr\" text, \"PingAddr\" text, \"XSysAddr\" text, \"WSUrlAddr\" text, \"DBUrlAddr\" text, \"Mst\" text NOT NULL DEFAULT '', \"OrgIDSln\" text, \"OrgName\" text NOT NULL DEFAULT '', \"OrderCode\" text, \"PackageId\" text, \"BizType\" text, \"BizField\" text, \"OrgSize\" text, \"ContactName\" text, \"Email\" text, \"PhoneNo\" text, \"FlagNetworkExist\" boolean NOT NULL DEFAULT false, \"GenStatus\" text NOT NULL DEFAULT 'PENDING', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"NetworkName\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"GroupNetworkID\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"CoreAddr\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"PingAddr\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"XSysAddr\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"WSUrlAddr\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"DBUrlAddr\" text",
            $"ALTER TABLE {S}.\"MstNetworks\" ADD COLUMN IF NOT EXISTS \"OrgIDSln\" text",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstNetworks_OrgId_NetworkId\" ON {S}.\"MstNetworks\" (\"OrgId\", \"NetworkId\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"OsInosPackages\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"PackageCode\" text NOT NULL DEFAULT '', \"Name\" text NOT NULL DEFAULT '', \"LicenseType\" text, \"Subscription\" text, \"Price\" numeric(18,2) NOT NULL DEFAULT 0, \"ImageUrl\" text, \"IntroUrl\" text, \"Description\" text, \"Detail\" text, \"FlagActive\" boolean NOT NULL DEFAULT true, \"IsDiscountable\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OsInosPackages_OrgId_PackageCode\" ON {S}.\"OsInosPackages\" (\"OrgId\", \"PackageCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"OsInosDiscountCodes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"DiscountCode\" text NOT NULL DEFAULT '', \"DlCode\" text, \"DiscountType\" text NOT NULL DEFAULT '1', \"DiscountAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"RemainQty\" integer NOT NULL DEFAULT 0, \"EffectDateFrom\" timestamp NOT NULL DEFAULT now(), \"EffectDateTo\" timestamp NOT NULL DEFAULT now(), \"Enabled\" boolean NOT NULL DEFAULT true, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OsInosDiscountCodes_OrgId_DiscountCode\" ON {S}.\"OsInosDiscountCodes\" (\"OrgId\", \"DiscountCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"OsInosOrders\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"OrderCode\" text NOT NULL DEFAULT '', \"InosOrgId\" text, \"DlCode\" text, \"DiscountCode\" text, \"TotalCost\" numeric(18,2) NOT NULL DEFAULT 0, \"DiscountVal\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmountActual\" numeric(18,2) NOT NULL DEFAULT 0, \"PaymentType\" text NOT NULL DEFAULT '0', \"PaymentCode\" text, \"PaymentStatusDesc\" text, \"Status\" text NOT NULL DEFAULT 'PENDING', \"CreateDTime\" timestamp NOT NULL DEFAULT now(), \"ApproveDTime\" timestamp, \"CreateUserId\" text, \"Remark\" text, \"VnpResponseCode\" text, \"VnpTransactionNo\" text, \"VnpTxnRef\" text, \"VnpBankCode\" text, \"VnpBankTranNo\" text, \"VnpCardType\" text, \"VnpOrderInfo\" text, \"VnpPayDate\" text, \"VnpTmnCode\" text, \"VnpSecureHash\" text, \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OsInosOrders_OrgId_OrderCode\" ON {S}.\"OsInosOrders\" (\"OrgId\", \"OrderCode\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"OsInosOrderDetails\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"OsInosOrderId\" integer NOT NULL REFERENCES {S}.\"OsInosOrders\"(\"Id\") ON DELETE CASCADE, \"PackageId\" text NOT NULL DEFAULT '', \"PackageName\" text, \"Qty\" integer NOT NULL DEFAULT 1, \"Price\" numeric(18,2) NOT NULL DEFAULT 0, \"Amount\" numeric(18,2) NOT NULL DEFAULT 0)",
            $"CREATE TABLE IF NOT EXISTS {S}.\"OsInosOrgLicenses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"LicenseKey\" text NOT NULL DEFAULT '', \"InosOrgId\" text, \"PackageId\" text NOT NULL DEFAULT '', \"OrderCode\" text, \"StartDate\" timestamp NOT NULL DEFAULT now(), \"EndDate\" timestamp NOT NULL DEFAULT now(), \"LicStatus\" text NOT NULL DEFAULT 'ACTIVE', \"LogLuAt\" timestamp, \"LogLuBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OsInosOrgLicenses_OrgId_LicenseKey\" ON {S}.\"OsInosOrgLicenses\" (\"OrgId\", \"LicenseKey\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvFInventoryInFGs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"IF_InvInFGNo\" text NOT NULL DEFAULT '', \"FormInType\" text, \"InvInType\" text, \"DLCode\" text, \"MST\" text, \"InvCode\" text NOT NULL DEFAULT '', \"PMType\" text, \"CreateDTimeUTC\" timestamp NOT NULL DEFAULT now(), \"CreateBy\" text, \"LUDTimeUTC\" timestamp, \"LUBy\" text, \"ApprDTimeUTC\" timestamp, \"ApprBy\" text, \"IF_InvInFGStatus\" text NOT NULL DEFAULT 'PENDING', \"Remark\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvFInventoryInFGs_OrgId_IF_InvInFGNo\" ON {S}.\"InvFInventoryInFGs\" (\"OrgId\", \"IF_InvInFGNo\")",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvFInventoryInFGDtls\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InvFInventoryInFGId\" integer NOT NULL REFERENCES {S}.\"InvFInventoryInFGs\"(\"Id\") ON DELETE CASCADE, \"IF_InvInFGNo\" text NOT NULL DEFAULT '', \"PartCode\" text NOT NULL DEFAULT '', \"PartName\" text, \"PartNameFS\" text, \"Qty\" numeric(18,2) NOT NULL DEFAULT 0, \"ProductionDate\" timestamp, \"IF_InvInFGStatusDtl\" text, \"FormInType\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE TABLE IF NOT EXISTS {S}.\"InvFInventoryInFGInstSerials\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL DEFAULT '{def}', \"InvFInventoryInFGId\" integer NOT NULL REFERENCES {S}.\"InvFInventoryInFGs\"(\"Id\") ON DELETE CASCADE, \"IF_InvInFGNo\" text NOT NULL DEFAULT '', \"PartCode\" text NOT NULL DEFAULT '', \"SerialNo\" text NOT NULL DEFAULT '', \"IF_InvInFGISStatus\" text, \"LogLUDTimeUTC\" timestamp, \"LogLUBy\" text)",
            $"CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvFInventoryInFGInstSerials_OrgId_No_Part_Ser\" ON {S}.\"InvFInventoryInFGInstSerials\" (\"OrgId\", \"IF_InvInFGNo\", \"PartCode\", \"SerialNo\")"
        };
        foreach (var s in stmts)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Migration skipped: {0}", ex.Message); }
    }
}
