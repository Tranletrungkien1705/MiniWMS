using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;

namespace MiniWMS.Services;

// ═══════════════════════════════════════════════════════════════════════════
// SERVICE LAYER — TURBO-B WAVE 5 (12 MÀN HÌNH CANONICAL)
// ═══════════════════════════════════════════════════════════════════════════

public sealed class AboutSummaryDto
{
    public string AppName { get; set; } = "MiniWMS — Skycic Inventory 1:1";
    public string Version { get; set; } = "V10 / Wave 5";
    public string Message { get; set; } = "Your application description page.";
    public string OrgName { get; set; } = "";
    public int WarehouseCount { get; set; }
    public int ProductCount { get; set; }
    public int CustomerCount { get; set; }
    public int PartCount { get; set; }
    public int NetworkCount { get; set; }
    public int CostPriceHistCount { get; set; }
}

public sealed class ActiveAccountResult
{
    public bool Success { get; set; }
    public string? UserCode { get; set; }
    public string? NetworkId { get; set; }
    public string? Uuid { get; set; }
    public string DetailErr { get; set; } = "";
    public string Domain { get; set; } = "/Home/About";
}

public sealed class CustomerAdditionalInfoResult
{
    public Customer? Customer { get; set; }
    public List<Customer> Customers { get; set; } = [];
    public List<MstGovIdType> GovIDTypes { get; set; } = [];
    public List<CustomerDynamicField> DynamicFields { get; set; } = [];
    public Dictionary<string, string> CustomDataDict { get; set; } = [];
}

public sealed class CustomerAdditionalInfoPartialReq
{
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? GovIdCardNo { get; set; }
    public string? GovIdType { get; set; }
    public string? BankAccountNo { get; set; }
    public string? BankName { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Fax { get; set; }
    public string? CustomerDateOfBirth { get; set; }
    public string? Facebook { get; set; }
    public string? InvoiceCustomerName { get; set; }
    public string? InvoiceOrgName { get; set; }
    public string? Mst { get; set; }
    public string? InvoiceCustomerAddress { get; set; }
    public string? InvoiceEmailSend { get; set; }
    public Dictionary<string, string>? CustomDataDict { get; set; }
}

public sealed class ForgetPasswordReq
{
    public string Email { get; set; } = "";
    public string Mst { get; set; } = "";
    public string? NewPassword { get; set; }
}

public sealed class ForgetPasswordResult
{
    public bool Success { get; set; }
    public string UserCode { get; set; } = "";
    public string Email { get; set; } = "";
    public string Mst { get; set; } = "";
    public string VerificationCode { get; set; } = "";
    public string Message { get; set; } = "";
}

public sealed class BomItemDto
{
    public int Id { get; set; }
    public Guid OrgID { get; set; }
    public string ProductCodeParent { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string ProductType { get; set; } = "PRODUCT";
    public decimal Qty { get; set; }
    public decimal UPBuy { get; set; }
    public decimal UPSell { get; set; }
    public decimal UPBuyAmount { get; set; }
    public decimal UPSellAmount { get; set; }
    public bool FlagActive { get; set; }
}

public sealed class BomItemReq
{
    public string ProductCode { get; set; } = "";
    public decimal Qty { get; set; } = 1m;
}

public sealed class UnitCodeProductDto
{
    public string ProductCode { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal ValConvert { get; set; } = 1m;
    public string InvCode { get; set; } = "";
    public decimal SellPrice { get; set; }
    public decimal SellOrder { get; set; }
    public decimal QtyTotalOK { get; set; }
    public decimal DiscountPrice { get; set; }
    public string FlagLot { get; set; } = "0";
    public string FlagSerial { get; set; } = "0";
    public string FlagLo { get; set; } = "0";
    public string FlagCombo { get; set; } = "0";
    public string ProductType { get; set; } = "PRODUCT";
}

public sealed class ProductSearchDto
{
    public string ProductCode { get; set; } = "";
    public string ProductCodeBase { get; set; } = "";
    public string ProductCodeRoot { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal ValConvert { get; set; } = 1m;
    public decimal SellPrice { get; set; }
    public decimal UPOutput { get; set; }
    public decimal QtyTotalOK { get; set; }
    public decimal DiscountPrice { get; set; }
    public string InvCode { get; set; } = "";
    public string FlagCombo { get; set; } = "0";
    public string FlagSerial { get; set; } = "0";
    public string FlagLo { get; set; } = "0";
    public string ProductType { get; set; } = "PRODUCT";
}

public sealed class ImportInFgRowReq
{
    public string PartCode { get; set; } = "";
    public decimal Qty { get; set; }
    public string? ProductionDate { get; set; }
}

public sealed class ImportInFgRowResult
{
    public string IF_InvInFGNo { get; set; } = "";
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public decimal Qty { get; set; }
    public DateTime ProductionDate { get; set; }
    public string FormInType { get; set; } = "NHAP_TP";
    public string IF_InvInFGStatusDtl { get; set; } = "PENDING";
}

public sealed class ImportInFgBatchReq
{
    public string? IF_InvInFGNo { get; set; }
    public bool PersistToDoc { get; set; } = true;
    public List<ImportInFgRowReq> Rows { get; set; } = [];
}

public sealed class CostPriceCalcReq
{
    public string InvCode { get; set; } = "I";
    public string EffectDTimeUTCFrom { get; set; } = "";
    public string EffectDTimeUTCTo { get; set; } = "";
    public string? CalcPeriodName { get; set; }
    public bool FlagAllProduct { get; set; } = true;
    public List<string>? ProductCodes { get; set; }
}

public sealed class CostPriceCalcRowDto
{
    public Guid OrgID { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductCodeUser { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public decimal UPInv { get; set; }
    public DateTime EffectDTimeUTC { get; set; }
    public string InvCode { get; set; } = "I";
    public string? FormNo { get; set; }
    public string? CalcPeriodName { get; set; }
}

public sealed class CostPriceSaveItemReq
{
    public string ProductCode { get; set; } = "";
    public decimal UPInv { get; set; }
    public string? EffectDTimeUTC { get; set; }
    public string? InvCode { get; set; }
    public string? Remark { get; set; }
}

public sealed class CostPriceSaveReq
{
    public string InvCode { get; set; } = "I";
    public string EffectDTimeUTCFrom { get; set; } = "";
    public string EffectDTimeUTCTo { get; set; } = "";
    public string? Remark { get; set; }
    public bool FlagAllProduct { get; set; }
    public List<CostPriceSaveItemReq> Items { get; set; } = [];
}

public interface ITurboBWave5Service
{
    Task<AboutSummaryDto> GetAboutSummaryAsync();
    Task<ActiveAccountResult> ActivateAccountAsync(string? uuid, string? networkId, string actor);
    Task<CustomerAdditionalInfoResult> GetCustomerAdditionalInfoAsync(string? customerCode);
    Task<Customer> UpdateCustomerAdditionalInfoPartialAsync(string customerCode, CustomerAdditionalInfoPartialReq req, string actor);
    Task<ForgetPasswordResult> ResetPasswordByForgetAsync(ForgetPasswordReq req, string actor);
    Task<List<BomItemDto>> GetBomAsync(string? prdid);
    Task<List<BomItemDto>> SaveBomAsync(string productCodeParent, List<BomItemReq> items, string actor);
    Task<List<Customer>> SearchCustomersAsync(string? customerkey);
    Task<List<MstInventory>> SearchInvOutWarehousesAsync(string? invoutSearch);
    Task<List<MstInvOutType>> SearchInvOutTypesAsync(string? keyword);
    Task<List<UnitCodeProductDto>> GetLstUnitCodeByProductAsync(string? productCode);
    Task<List<ProductSearchDto>> SearchProductsAsync(string? productkey, string? productcodeuser);
    Task<List<ImportInFgRowResult>> ImportExcelInFgAsync(ImportInFgBatchReq req, string actor);
    Task<List<CostPriceCalcRowDto>> CalcCostPriceHistAsync(CostPriceCalcReq req, string actor);
    Task<List<InvCostPriceHist>> SaveCostPriceHistCalcAsync(CostPriceSaveReq req, string actor);
    Task<List<InvCostPriceHist>> GetCostPriceHistsAsync(string? invCode = null, string? productCode = null);
    Task<List<MstPart>> GetPartsAsync();
}

public sealed class TurboBWave5Service(AppDbContext db, ITenantContext tenant) : ITurboBWave5Service
{
    private static string LikePat(string? q) => $"%{(q ?? "").Trim()}%";

    public async Task<AboutSummaryDto> GetAboutSummaryAsync()
    {
        var org = await db.Orgs.FirstOrDefaultAsync(o => o.Id == tenant.OrgId);
        return new AboutSummaryDto
        {
            OrgName = org?.Name ?? "Demo WMS",
            WarehouseCount = await db.Warehouses.CountAsync(),
            ProductCount = await db.Products.CountAsync(),
            CustomerCount = await db.Customers.CountAsync(),
            PartCount = await db.MstParts.CountAsync(),
            NetworkCount = await db.MstNetworks.CountAsync(),
            CostPriceHistCount = await db.InvCostPriceHists.CountAsync()
        };
    }

    public async Task<ActiveAccountResult> ActivateAccountAsync(string? uuid, string? networkId, string actor)
    {
        var uId = (uuid ?? "").Trim();
        var nId = (networkId ?? "").Trim();
        if (string.IsNullOrEmpty(uId) || string.IsNullOrEmpty(nId))
            throw new SkycicBizException(Wave5ErrorCodes.Sys_User_Activate, "Cần cung cấp đầy đủ UUID và NetworkID để kích hoạt tài khoản.");

        var user = await db.SysUsers.FirstOrDefaultAsync(u => u.Uuid == uId && u.NetworkID == nId)
            ?? throw new SkycicBizException(Wave5ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, $"Không tìm thấy tài khoản khớp UUID '{uId}' trên mạng '{nId}'.");

        user.FlagActive = true;
        user.VerificationCode = "ACTIVATED";
        user.LogLuAt = DateTime.UtcNow;
        user.LogLuBy = actor;

        var net = await db.MstNetworks.FirstOrDefaultAsync(n => n.NetworkId == nId);
        if (net != null)
        {
            net.FlagActive = true;
            net.FlagNetworkExist = true;
            if (net.GenStatus != "READY") net.GenStatus = "READY";
            net.LogLuAt = DateTime.UtcNow;
            net.LogLuBy = actor;
        }

        await db.SaveChangesAsync();
        return new ActiveAccountResult
        {
            Success = true,
            UserCode = user.UserCode,
            NetworkId = user.NetworkId,
            Uuid = user.Uuid,
            Domain = "/Home/About"
        };
    }

    public async Task<CustomerAdditionalInfoResult> GetCustomerAdditionalInfoAsync(string? customerCode)
    {
        var customers = await db.Customers.AsNoTracking().OrderBy(c => c.CustomerCode).ToListAsync();
        var target = string.IsNullOrWhiteSpace(customerCode)
            ? customers.FirstOrDefault()
            : customers.FirstOrDefault(c => string.Equals(c.CustomerCode, customerCode.Trim(), StringComparison.OrdinalIgnoreCase)
                                         || string.Equals(c.CustomerCodeSys, customerCode.Trim(), StringComparison.OrdinalIgnoreCase));

        var dict = new Dictionary<string, string>();
        if (target != null && !string.IsNullOrWhiteSpace(target.ListOfCustDynamicFieldValue))
        {
            try
            {
                dict = JsonSerializer.Deserialize<Dictionary<string, string>>(target.ListOfCustDynamicFieldValue)
                       ?? new Dictionary<string, string>();
            }
            catch
            {
                dict = new Dictionary<string, string>();
            }
        }

        return new CustomerAdditionalInfoResult
        {
            Customer = target,
            Customers = customers,
            GovIDTypes = await db.MstGovIdTypes.AsNoTracking().Where(g => g.FlagActive).OrderBy(g => g.GovIdType).ToListAsync(),
            DynamicFields = await db.CustomerDynamicFields.AsNoTracking().Where(f => f.FlagActive).OrderBy(f => f.Code).ToListAsync(),
            CustomDataDict = dict
        };
    }

    public async Task<Customer> UpdateCustomerAdditionalInfoPartialAsync(string customerCode, CustomerAdditionalInfoPartialReq req, string actor)
    {
        var code = (customerCode ?? "").Trim();
        if (string.IsNullOrEmpty(code))
            throw new SkycicBizException(Wave5ErrorCodes.Mst_Customer_Update, "Mã khách hàng không được trống.");

        var c = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCode == code || x.CustomerCodeSys == code)
            ?? throw new SkycicBizException(Wave5ErrorCodes.Mst_Customer_CheckDB_CustomerNotFound, $"Không tìm thấy khách hàng '{code}'.");

        // Partial PUT anti-wipe: chỉ cập nhật trường được gửi (khác null)
        if (req.RepresentName != null) c.RepresentName = req.RepresentName.Trim();
        if (req.RepresentPosition != null) c.RepresentPosition = req.RepresentPosition.Trim();
        if (req.GovIdCardNo != null) c.GovIdCardNo = req.GovIdCardNo.Trim();
        if (req.GovIdType != null)
        {
            var gt = req.GovIdType.Trim();
            c.GovIdType = gt;
            var gov = await db.MstGovIdTypes.FirstOrDefaultAsync(g => g.GovIdType == gt);
            if (gov != null) c.GovIdTypeName = gov.GovIdTypeName;
        }
        if (req.BankAccountNo != null) c.BankAccountNo = req.BankAccountNo.Trim();
        if (req.BankName != null) c.BankName = req.BankName.Trim();
        if (req.ContactName != null) c.ContactName = req.ContactName.Trim();
        if (req.ContactPhone != null) c.ContactPhone = req.ContactPhone.Trim();
        if (req.ContactEmail != null) c.ContactEmail = req.ContactEmail.Trim();
        if (req.Fax != null) c.Fax = req.Fax.Trim();
        if (req.CustomerDateOfBirth != null) c.CustomerDateOfBirth = req.CustomerDateOfBirth.Trim();
        if (req.Facebook != null) c.Facebook = req.Facebook.Trim();
        if (req.InvoiceCustomerName != null) c.InvoiceCustomerName = req.InvoiceCustomerName.Trim();
        if (req.InvoiceOrgName != null) c.InvoiceOrgName = req.InvoiceOrgName.Trim();
        if (req.Mst != null) c.Mst = req.Mst.Trim();
        if (req.InvoiceCustomerAddress != null) c.InvoiceCustomerAddress = req.InvoiceCustomerAddress.Trim();
        if (req.InvoiceEmailSend != null) c.InvoiceEmailSend = req.InvoiceEmailSend.Trim();
        if (req.CustomDataDict != null)
            c.ListOfCustDynamicFieldValue = JsonSerializer.Serialize(req.CustomDataDict,
                new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        c.UpdatedAt = DateTime.UtcNow;
        c.UpdatedBy = actor;
        c.LogLuAt = DateTime.UtcNow;
        c.LogLuBy = actor;
        await db.SaveChangesAsync();
        return c;
    }

    public async Task<ForgetPasswordResult> ResetPasswordByForgetAsync(ForgetPasswordReq req, string actor)
    {
        var email = (req.Email ?? "").Trim();
        var mst = (req.Mst ?? "").Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(mst))
            throw new SkycicBizException(Wave5ErrorCodes.Sys_User_ResetPassword, "Vui lòng nhập đầy đủ Email và Mã số thuế.");

        var emailPat = email.ToLowerInvariant();
        var user = await db.SysUsers.FirstOrDefaultAsync(u =>
            u.Mst == mst && u.EMail != null && u.EMail.ToLower() == emailPat);
        if (user == null)
            throw new SkycicBizException(Wave5ErrorCodes.Sys_User_CheckDB_UserCodeNotFound, $"Không tìm thấy tài khoản khớp Email '{email}' và MST '{mst}'.");

        var nextPass = string.IsNullOrWhiteSpace(req.NewPassword) ? "Skycic@2026" : req.NewPassword.Trim();
        if (nextPass.Length < 6)
            throw new SkycicBizException(Wave5ErrorCodes.Sys_User_ChangePassword_InvalidPasswordNew, "Mật khẩu mới phải có ít nhất 6 ký tự.");

        user.UserPassword = TurboBWave4Seeder.HashPassword(nextPass);
        user.VerificationCode = "RESET-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        user.LogLuAt = DateTime.UtcNow;
        user.LogLuBy = actor;
        await db.SaveChangesAsync();

        return new ForgetPasswordResult
        {
            Success = true,
            UserCode = user.UserCode,
            Email = user.Email ?? email,
            Mst = user.Mst ?? mst,
            VerificationCode = user.VerificationCode,
            Message = $"Đã cấp lại mật khẩu cho tài khoản '{user.UserCode}' (Mã xác thực: {user.VerificationCode})."
        };
    }

    public async Task<List<BomItemDto>> GetBomAsync(string? prdid)
    {
        var kw = (prdid ?? "").Trim();
        var bomsQuery = db.PrdBoms.Where(b => b.FlagActive);
        if (!string.IsNullOrEmpty(kw))
        {
            var pat = LikePat(kw);
            bomsQuery = bomsQuery.Where(b =>
                EF.Functions.Like(b.ProductCodeParent, pat) ||
                EF.Functions.Like(b.ProductCode, pat));
        }

        var boms = await bomsQuery.AsNoTracking().OrderBy(b => b.ProductCodeParent).ThenBy(b => b.Id).ToListAsync();
        var products = await db.Products.AsNoTracking().ToDictionaryAsync(p => p.Code, StringComparer.OrdinalIgnoreCase);

        var result = new List<BomItemDto>();
        foreach (var b in boms)
        {
            products.TryGetValue(b.ProductCode, out var child);
            var upBuy = child?.CostPrice ?? 0m;
            var upSell = child?.SalePrice ?? 0m;
            result.Add(new BomItemDto
            {
                Id = b.Id,
                OrgID = b.OrgId,
                ProductCodeParent = b.ProductCodeParent,
                ProductCode = b.ProductCode,
                ProductCodeUser = child?.ProductCodeUser ?? b.ProductCode,
                ProductName = child?.Name ?? b.ProductCode,
                UnitCode = child?.Uom ?? "cái",
                ProductType = child?.ProductType ?? "PRODUCT",
                Qty = b.Qty,
                UPBuy = upBuy,
                UPSell = upSell,
                UPBuyAmount = b.Qty * upBuy,
                UPSellAmount = b.Qty * upSell,
                FlagActive = b.FlagActive
            });
        }

        // Khớp hành vi autocomplete GetBOM của Mst_ProductController khi truyền prdid khớp trực tiếp hàng hóa thành phần
        if (result.Count == 0 && !string.IsNullOrEmpty(kw))
        {
            var pat = LikePat(kw);
            var matched = await db.Products
                .Where(p => p.FlagActive && !p.FlagFg &&
                    ((p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat)) ||
                     EF.Functions.Like(p.Code, pat) ||
                     EF.Functions.Like(p.Name, pat)))
                .AsNoTracking()
                .OrderBy(p => p.Code)
                .Take(20)
                .ToListAsync();
            foreach (var p in matched)
            {
                var qty = p.QtyEffSt > 0 ? p.QtyEffSt : 1;
                result.Add(new BomItemDto
                {
                    OrgID = p.OrgId,
                    ProductCodeParent = "",
                    ProductCode = p.Code,
                    ProductCodeUser = p.ProductCodeUser ?? p.Code,
                    ProductName = p.Name,
                    UnitCode = p.Uom,
                    ProductType = p.ProductType,
                    Qty = qty,
                    UPBuy = p.CostPrice,
                    UPSell = p.SalePrice,
                    UPBuyAmount = qty * p.CostPrice,
                    UPSellAmount = qty * p.SalePrice,
                    FlagActive = p.FlagActive
                });
            }
        }
        return result;
    }

    public async Task<List<BomItemDto>> SaveBomAsync(string productCodeParent, List<BomItemReq> items, string actor)
    {
        var parentCode = (productCodeParent ?? "").Trim();
        if (string.IsNullOrEmpty(parentCode))
            throw new SkycicBizException(Wave5ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, "Mã hàng hóa cha không được trống.");

        var parent = await db.Products.FirstOrDefaultAsync(p => p.Code == parentCode || p.ProductCodeUser == parentCode)
            ?? throw new SkycicBizException(Wave5ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, $"Không tìm thấy hàng hóa '{parentCode}'.");

        if (items == null || items.Count == 0)
            throw new SkycicBizException(Wave5ErrorCodes.Mst_Customer_Create_Input_Prd_BOMTblNotFound, "Danh sách thành phần BOM không được trống.");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var it in items)
        {
            var childCode = (it.ProductCode ?? "").Trim();
            if (string.IsNullOrEmpty(childCode) || it.Qty <= 0)
                throw new SkycicBizException(Wave5ErrorCodes.Mst_Customer_Create_Input_Prd_BOMTblNotFound, $"Thành phần BOM '{childCode}' phải có số lượng > 0.");
            if (string.Equals(childCode, parent.Code, StringComparison.OrdinalIgnoreCase))
                throw new SkycicBizException(Wave5ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_InvalidProductType, $"Hàng hóa '{childCode}' không thể làm thành phần BOM của chính nó.");
            if (!seen.Add(childCode))
                throw new SkycicBizException(Wave5ErrorCodes.Mst_Customer_Create_Input_Prd_BOMTblNotFound, $"Thành phần BOM '{childCode}' bị trùng lặp.");
            var exists = await db.Products.AnyAsync(p => p.Code == childCode || p.ProductCodeUser == childCode);
            if (!exists)
                throw new SkycicBizException(Wave5ErrorCodes.Mst_Product_CheckListDB_MstProductTbl_ProductCodeNotFound, $"Thành phần '{childCode}' không tồn tại trong danh mục hàng hóa.");
        }

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var existing = await db.PrdBoms.Where(b => b.ProductCodeParent == parent.Code).ToListAsync();
            db.PrdBoms.RemoveRange(existing);

            foreach (var it in items)
            {
                var childCode = it.ProductCode.Trim();
                var child = await db.Products.FirstAsync(p => p.Code == childCode || p.ProductCodeUser == childCode);
                db.PrdBoms.Add(new PrdBom
                {
                    NetworkId = "NET-HTC-01",
                    ProductParentId = parent.Id,
                    OrgIdParent = tenant.OrgId.ToString("D"),
                    ProductCodeParent = parent.Code,
                    ProductId = child.Id,
                    ProductCode = child.Code,
                    Qty = it.Qty,
                    FlagActive = true,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = actor
                });
            }

            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return (await GetBomAsync(parent.Code))
            .Where(x => string.Equals(x.ProductCodeParent, parent.Code, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public async Task<List<Customer>> SearchCustomersAsync(string? customerkey)
    {
        var query = db.Customers.Where(c => c.FlagActive);
        if (!string.IsNullOrWhiteSpace(customerkey))
        {
            var pat = LikePat(customerkey);
            query = query.Where(c =>
                EF.Functions.Like(c.CustomerCode, pat) ||
                EF.Functions.Like(c.CustomerName, pat) ||
                (c.CustomerPhoneNo != null && EF.Functions.Like(c.CustomerPhoneNo, pat)));
        }
        return await query.AsNoTracking().OrderBy(c => c.CustomerCode).Take(50).ToListAsync();
    }

    public async Task<List<MstInventory>> SearchInvOutWarehousesAsync(string? invoutSearch)
    {
        var query = db.MstInventories.Where(i => i.FlagActive && i.FlagInOut);
        if (!string.IsNullOrWhiteSpace(invoutSearch))
        {
            var pat = LikePat(invoutSearch);
            query = query.Where(i =>
                EF.Functions.Like(i.InvCode, pat) ||
                EF.Functions.Like(i.InvName, pat));
        }
        return await query.AsNoTracking().OrderBy(i => i.InvCode).Take(50).ToListAsync();
    }

    public async Task<List<MstInvOutType>> SearchInvOutTypesAsync(string? keyword)
    {
        var query = db.MstInvOutTypes.Where(t => t.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = LikePat(keyword);
            query = query.Where(t =>
                EF.Functions.Like(t.InvOutType, pat) ||
                EF.Functions.Like(t.InvOutTypeName, pat));
        }
        return await query.AsNoTracking().OrderBy(t => t.InvOutType).Take(50).ToListAsync();
    }

    public async Task<List<UnitCodeProductDto>> GetLstUnitCodeByProductAsync(string? productCode)
    {
        var code = (productCode ?? "").Trim();
        var prodQuery = db.Products.Where(p => p.FlagActive);
        if (!string.IsNullOrEmpty(code))
        {
            var root = await db.Products.FirstOrDefaultAsync(p => p.Code == code || p.ProductCodeUser == code);
            var baseCode = root?.ProductCodeBase ?? code;
            prodQuery = prodQuery.Where(p => p.Code == code || p.ProductCodeBase == baseCode || p.ProductCodeRoot == baseCode);
        }

        var products = await prodQuery.AsNoTracking().OrderBy(p => p.Code).Take(30).ToListAsync();
        var wh = await db.Warehouses.AsNoTracking().OrderBy(w => w.Id).FirstOrDefaultAsync();
        var invCode = wh?.Code ?? "KHO-HN";
        var balances = await GetStockByProductAsync();

        return products.Select(p =>
        {
            balances.TryGetValue(p.Id, out var qtyOk);
            return new UnitCodeProductDto
            {
                ProductCode = p.Code,
                ProductCodeRoot = p.ProductCodeRoot ?? p.Code,
                ProductCodeBase = p.ProductCodeBase ?? p.Code,
                ProductCodeUser = p.ProductCodeUser ?? p.Code,
                ProductName = p.Name,
                UnitCode = p.Uom,
                ValConvert = p.ValConvert <= 0 ? 1m : p.ValConvert,
                InvCode = invCode,
                SellPrice = p.SalePrice,
                SellOrder = p.SalePrice,
                QtyTotalOK = qtyOk,
                DiscountPrice = 0m,
                FlagLot = p.FlagLot ? "1" : "0",
                FlagSerial = p.FlagSerial ? "1" : "0",
                FlagLo = p.FlagLot ? "1" : "0",
                FlagCombo = string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase) ? "1" : "0",
                ProductType = p.ProductType
            };
        }).ToList();
    }

    public async Task<List<ProductSearchDto>> SearchProductsAsync(string? productkey, string? productcodeuser)
    {
        var query = db.Products.Where(p =>
            p.FlagActive && p.FlagSell &&
            (p.ProductType == "PRODUCT" || p.ProductType == "COMBO"));

        if (!string.IsNullOrWhiteSpace(productkey))
        {
            var pat = LikePat(productkey);
            query = query.Where(p =>
                (p.ProductCodeUser != null && EF.Functions.Like(p.ProductCodeUser, pat)) ||
                EF.Functions.Like(p.Code, pat) ||
                EF.Functions.Like(p.Name, pat));
        }

        if (!string.IsNullOrWhiteSpace(productcodeuser))
        {
            var pcu = productcodeuser.Trim();
            query = query.Where(p => p.ProductCodeUser == pcu || p.Code == pcu);
        }

        var products = await query.AsNoTracking().OrderBy(p => p.Code).Take(20).ToListAsync();
        var wh = await db.Warehouses.AsNoTracking().OrderBy(w => w.Id).FirstOrDefaultAsync();
        var invCode = wh?.Code ?? "KHO-HN";
        var balances = await GetStockByProductAsync();

        return products.Select(p =>
        {
            balances.TryGetValue(p.Id, out var qtyOk);
            return new ProductSearchDto
            {
                ProductCode = p.Code,
                ProductCodeBase = p.ProductCodeBase ?? p.Code,
                ProductCodeRoot = p.ProductCodeRoot ?? p.Code,
                ProductCodeUser = p.ProductCodeUser ?? p.Code,
                ProductName = p.Name,
                UnitCode = p.Uom,
                ValConvert = p.ValConvert <= 0 ? 1m : p.ValConvert,
                SellPrice = p.SalePrice,
                UPOutput = p.SalePrice,
                QtyTotalOK = qtyOk,
                DiscountPrice = 0m,
                InvCode = invCode,
                FlagCombo = string.Equals(p.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase) ? "1" : "0",
                FlagSerial = p.FlagSerial ? "1" : "0",
                FlagLo = p.FlagLot ? "1" : "0",
                ProductType = p.ProductType
            };
        }).ToList();
    }

    public async Task<List<ImportInFgRowResult>> ImportExcelInFgAsync(ImportInFgBatchReq req, string actor)
    {
        if (req.Rows == null || req.Rows.Count == 0)
            throw new SkycicBizException(Wave5ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblNotFound, "File excel import không có dữ liệu!");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var validRows = new List<(MstPart part, decimal qty, DateTime prodDate)>();

        for (int i = 0; i < req.Rows.Count; i++)
        {
            var row = req.Rows[i];
            var lineNo = i + 3; // theo nguồn dòng bắt đầu từ A2 -> dòng dữ liệu 3
            var partCode = (row.PartCode ?? "").Trim();
            if (string.IsNullOrEmpty(partCode))
                throw new SkycicBizException(Wave5ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid, $"Mã sản phẩm không được trống! - Dòng {lineNo}");

            if (!seen.Add(partCode))
                throw new SkycicBizException(Wave5ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid, $"Mã sản phẩm '{partCode}' bị lặp trong file excel!");

            var part = await db.MstParts.FirstOrDefaultAsync(p => p.PartCode == partCode);
            if (part == null || !part.FlagActive)
                throw new SkycicBizException(Wave5ErrorCodes.Mst_Part_CheckDB_PartNotFound, $"Mã sản phẩm {partCode} không tồn tại hoặc đang ngừng hoạt động! - Dòng {lineNo}");

            if (row.Qty <= 0 || decimal.Truncate(row.Qty) != row.Qty)
                throw new SkycicBizException(Wave5ErrorCodes.Mst_Part_CheckDBQty_InvalidQty, $"Số lượng là số nguyên dương! - Dòng {lineNo}");

            if (string.IsNullOrWhiteSpace(row.ProductionDate) ||
                !DateTime.TryParse(row.ProductionDate.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var prodDate))
                throw new SkycicBizException(Wave5ErrorCodes.InvF_InventoryInFG_Save_InvFInventoryInFGDtlTblInvalid, $"Ngày sản xuất không được trống hoặc sai định dạng! - Dòng {lineNo}");

            validRows.Add((part, row.Qty, prodDate.Date));
        }

        var docNo = string.IsNullOrWhiteSpace(req.IF_InvInFGNo)
            ? (await db.InvFInventoryInFGs.OrderBy(d => d.Id).Select(d => d.IF_InvInFGNo).FirstOrDefaultAsync() ?? "INFG-IMPORT-01")
            : req.IF_InvInFGNo.Trim();

        if (!req.PersistToDoc)
        {
            return validRows.Select(v => new ImportInFgRowResult
            {
                IF_InvInFGNo = docNo,
                PartCode = v.part.PartCode,
                PartName = v.part.PartName,
                Qty = v.qty,
                ProductionDate = v.prodDate,
                FormInType = "NHAP_TP",
                IF_InvInFGStatusDtl = "PREVIEW"
            }).ToList();
        }

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var doc = await db.InvFInventoryInFGs.Include(d => d.Details)
                .FirstOrDefaultAsync(d => d.IF_InvInFGNo == docNo);
            if (doc != null && !string.Equals(doc.IF_InvInFGStatus, "PENDING", StringComparison.OrdinalIgnoreCase))
                throw new SkycicBizException(Wave4ErrorCodes.InvF_InventoryInFG_Save_InvalidStatus, $"Phiếu '{docNo}' đang ở trạng thái '{doc.IF_InvInFGStatus}' != PENDING nên không thể ghi đè.");

            if (doc == null)
            {
                var wh = await db.Warehouses.OrderBy(w => w.Id).FirstOrDefaultAsync();
                doc = new InvFInventoryInFG
                {
                    IF_InvInFGNo = docNo,
                    FormInType = "NHAP_TP",
                    InvInType = "FG",
                    InvCode = wh?.Code ?? "KHO-HN",
                    MST = "0100109106",
                    CreateDTimeUTC = DateTime.UtcNow,
                    CreateBy = actor,
                    IF_InvInFGStatus = "PENDING",
                    Remark = "Nhập thành phẩm từ ImportExcel",
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = actor
                };
                db.InvFInventoryInFGs.Add(doc);
                await db.SaveChangesAsync();
            }

            foreach (var v in validRows)
            {
                var existDtl = doc.Details.FirstOrDefault(d => string.Equals(d.PartCode, v.part.PartCode, StringComparison.OrdinalIgnoreCase));
                if (existDtl != null)
                {
                    existDtl.Qty = v.qty;
                    existDtl.ProductionDate = v.prodDate;
                    existDtl.PartName = v.part.PartName;
                    existDtl.LogLUDTimeUTC = DateTime.UtcNow;
                    existDtl.LogLUBy = actor;
                }
                else
                {
                    db.InvFInventoryInFGDtls.Add(new InvFInventoryInFGDtl
                    {
                        InvFInventoryInFGId = doc.Id,
                        IF_InvInFGNo = doc.IF_InvInFGNo,
                        PartCode = v.part.PartCode,
                        PartName = v.part.PartName,
                        PartNameFS = v.part.PartNameFS ?? v.part.PartName,
                        Qty = v.qty,
                        ProductionDate = v.prodDate,
                        IF_InvInFGStatusDtl = doc.IF_InvInFGStatus,
                        FormInType = doc.FormInType ?? "NHAP_TP",
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = actor
                    });
                }
            }

            doc.LUDTimeUTC = DateTime.UtcNow;
            doc.LUBy = actor;
            doc.LogLUDTimeUTC = DateTime.UtcNow;
            doc.LogLUBy = actor;
            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return validRows.Select(v => new ImportInFgRowResult
        {
            IF_InvInFGNo = docNo,
            PartCode = v.part.PartCode,
            PartName = v.part.PartName,
            Qty = v.qty,
            ProductionDate = v.prodDate,
            FormInType = "NHAP_TP",
            IF_InvInFGStatusDtl = "PENDING"
        }).ToList();
    }

    public async Task<List<CostPriceCalcRowDto>> CalcCostPriceHistAsync(CostPriceCalcReq req, string actor)
    {
        var invCode = string.IsNullOrWhiteSpace(req.InvCode) ? "I" : req.InvCode.Trim();
        if (!DateTime.TryParse(req.EffectDTimeUTCFrom, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtFrom) ||
            !DateTime.TryParse(req.EffectDTimeUTCTo, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtTo))
            throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_Calc, "Vui lòng chọn đầy đủ khoảng thời gian Từ ngày - Đến ngày hợp lệ.");

        if (dtFrom > dtTo)
            throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_Calc, "Ngày hiệu lực từ không được lớn hơn ngày hiệu lực đến.");

        var productsQuery = db.Products.Where(p => p.FlagActive);
        if (!req.FlagAllProduct)
        {
            var set = (req.ProductCodes ?? [])
                .Select(x => (x ?? "").Trim())
                .Where(x => x.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (set.Count == 0)
                throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound, "Vui lòng chọn ít nhất 1 hàng hóa khi không áp dụng tất cả vật tư.");
            productsQuery = productsQuery.Where(p => set.Contains(p.Code) || (p.ProductCodeUser != null && set.Contains(p.ProductCodeUser)));
        }
        var products = await productsQuery.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        if (products.Count == 0)
            throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_CalcX_InvCostPriceHistTblNotFound, "Không tìm thấy hàng hóa để tính giá vốn.");

        var toEnd = dtTo.Date.AddDays(1).AddSeconds(-1);
        var inDocs = await db.DocLines
            .Include(l => l.Doc)
            .Include(l => l.Doc!.ToWarehouse)
            .Where(l => l.Doc != null && l.Doc.Status == DocStatus.Posted && l.Doc.Type == DocType.In &&
                        l.Doc.Date >= dtFrom.Date && l.Doc.Date <= toEnd &&
                        (invCode == "I" || (l.Doc.ToWarehouse != null && l.Doc.ToWarehouse.Code == invCode)))
            .AsNoTracking()
            .ToListAsync();

        var formNo = $"CALC-{dtFrom:yyyyMMdd}-{dtTo:yyyyMMdd}";
        var rows = new List<CostPriceCalcRowDto>();
        foreach (var p in products)
        {
            var pLines = inDocs.Where(l => l.ProductId == p.Id).ToList();
            decimal upInv;
            if (pLines.Count > 0)
            {
                var sumQty = pLines.Sum(l => l.Quantity);
                var sumVal = pLines.Sum(l => l.Quantity * l.UnitPrice);
                upInv = sumQty > 0 ? Math.Round(sumVal / sumQty, 2) : p.CostPrice;
            }
            else
            {
                upInv = p.CostPrice;
            }

            rows.Add(new CostPriceCalcRowDto
            {
                OrgID = tenant.OrgId,
                ProductCode = p.Code,
                ProductCodeUser = p.ProductCodeUser ?? p.Code,
                ProductName = p.Name,
                UnitCode = p.Uom,
                UPInv = upInv,
                EffectDTimeUTC = dtFrom.Date,
                InvCode = invCode,
                FormNo = formNo,
                CalcPeriodName = string.IsNullOrWhiteSpace(req.CalcPeriodName) ? $"Kỳ {dtFrom:dd/MM/yyyy} - {dtTo:dd/MM/yyyy}" : req.CalcPeriodName.Trim()
            });
        }
        return rows;
    }

    public async Task<List<InvCostPriceHist>> SaveCostPriceHistCalcAsync(CostPriceSaveReq req, string actor)
    {
        if (req.Items == null || req.Items.Count == 0)
            throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblNotFound, "Danh sách giá vốn cần lưu không được trống.");

        var invCode = string.IsNullOrWhiteSpace(req.InvCode) ? "I" : req.InvCode.Trim();
        var defaultEff = DateTime.TryParse(req.EffectDTimeUTCFrom, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom)
            ? parsedFrom.Date
            : DateTime.UtcNow.Date;

        var savedList = new List<InvCostPriceHist>();
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            foreach (var item in req.Items)
            {
                var pCode = (item.ProductCode ?? "").Trim();
                if (string.IsNullOrEmpty(pCode) || item.UPInv < 0)
                    throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_UpdMultiX_CostPriceHistTblInvalid, $"Giá vốn của '{pCode}' không hợp lệ (< 0).");

                var prod = await db.Products.FirstOrDefaultAsync(p => p.Code == pCode || p.ProductCodeUser == pCode)
                    ?? throw new SkycicBizException(Wave5ErrorCodes.Inv_CostPriceHist_AddMultiX_ProductCodeUserNotFound, $"Không tìm thấy hàng hóa '{pCode}'.");

                var rowInv = string.IsNullOrWhiteSpace(item.InvCode) ? invCode : item.InvCode.Trim();
                var effDate = !string.IsNullOrWhiteSpace(item.EffectDTimeUTC) && DateTime.TryParse(item.EffectDTimeUTC, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d
                    : defaultEff;

                // Bỏ cờ hiện hành của các bản ghi trước đó cho cùng SP + Kho
                var prevCurrent = await db.InvCostPriceHists
                    .Where(h => h.ProductCode == prod.Code && h.InvCode == rowInv && h.FlagIsCurrent)
                    .ToListAsync();
                foreach (var old in prevCurrent)
                {
                    old.FlagIsCurrent = false;
                    old.LUDTimeUTC = DateTime.UtcNow;
                    old.LUBy = actor;
                }

                var whMatch = string.Equals(rowInv, "I", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : await db.Warehouses.FirstOrDefaultAsync(w => w.Code == rowInv);
                var hist = new InvCostPriceHist
                {
                    ProductId = prod.Id,
                    WarehouseId = whMatch?.Id,
                    ProductCode = prod.Code,
                    ProductCodeUser = prod.ProductCodeUser ?? prod.Code,
                    ProductName = prod.Name,
                    UnitCode = prod.Uom,
                    UnitName = prod.Uom,
                    EffectDTimeUTC = effDate,
                    InvCode = rowInv,
                    NetworkID = "NET-HTC-01",
                    UPInv = item.UPInv,
                    FormNo = $"CALC-{effDate:yyyyMMdd}",
                    CalcPeriodName = req.Remark ?? $"Tính giá vốn {effDate:yyyy-MM-dd}",
                    FlagAllProduct = req.FlagAllProduct,
                    FlagIsCurrent = true,
                    Remark = item.Remark ?? req.Remark,
                    CreateDTimeUTC = DateTime.UtcNow,
                    CreateBy = actor,
                    UpdDTimeUTC = DateTime.UtcNow,
                    UpdBy = actor,
                    LogLUDTimeUTC = DateTime.UtcNow,
                    LogLUBy = actor
                };
                db.InvCostPriceHists.Add(hist);
                savedList.Add(hist);

                // Cập nhật đơn giá vốn hiện hành trên bảng Products
                prod.CostPrice = item.UPInv;
                prod.UpdatedAt = DateTime.UtcNow;
                prod.UpdatedBy = actor;
            }

            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
        }
        catch
        {
            if (tx != null) await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }

        return savedList;
    }

    public async Task<List<InvCostPriceHist>> GetCostPriceHistsAsync(string? invCode = null, string? productCode = null)
    {
        var query = db.InvCostPriceHists.AsQueryable();
        if (!string.IsNullOrWhiteSpace(invCode))
        {
            var ic = invCode.Trim();
            query = query.Where(h => h.InvCode == ic);
        }
        if (!string.IsNullOrWhiteSpace(productCode))
        {
            var pat = LikePat(productCode);
            query = query.Where(h => EF.Functions.Like(h.ProductCode, pat) ||
                                     (h.ProductCodeUser != null && EF.Functions.Like(h.ProductCodeUser, pat)));
        }
        return await query.AsNoTracking().OrderByDescending(h => h.EffectDTimeUTC).ThenByDescending(h => h.Id).Take(100).ToListAsync();
    }

    public Task<List<MstPart>> GetPartsAsync()
        => db.MstParts.AsNoTracking().Where(p => p.FlagActive).OrderBy(p => p.PartCode).ToListAsync();

    private async Task<Dictionary<int, decimal>> GetStockByProductAsync()
    {
        var lines = await db.DocLines
            .AsNoTracking()
            .Include(l => l.Doc)
            .Where(l => l.Doc != null && l.Doc.Status == DocStatus.Posted)
            .ToListAsync();

        var dict = new Dictionary<int, decimal>();
        foreach (var l in lines)
        {
            if (l.Doc == null) continue;
            var delta = l.Doc.Type == DocType.In ? l.Quantity
                : l.Doc.Type == DocType.Out ? -l.Quantity
                : 0;
            if (delta == 0) continue;
            dict[l.ProductId] = dict.GetValueOrDefault(l.ProductId) + delta;
        }
        return dict;
    }
}
