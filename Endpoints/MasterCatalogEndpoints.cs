using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniWMS.Data;
using MiniWMS.Models;
using MiniWMS.Services;

namespace MiniWMS.Endpoints;

/// <summary>
/// Minimal API endpoints chuẩn hóa CRUD đầy đủ (Search/Paginate/Create/Update/Delete) cho toàn bộ Danh mục Master
/// và Tổng hợp Màn hình 1:1 của MiniWMS trên các bảng EF hiện hữu (tương thích SQLite &amp; PostgreSQL).
/// </summary>
public static class MasterCatalogEndpoints
{
    private static object Paged<T>(IReadOnlyList<T> all, int page, int pageSize)
    {
        var safeSize = Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, 200);
        var total = all.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)safeSize));
        var safePage = Math.Clamp(page <= 0 ? 1 : page, 1, pageCount);
        var items = all.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();
        return new { totalCount = total, page = safePage, pageSize = safeSize, pageCount, items };
    }

    private static string Actor(HttpContext ctx)
        => ctx.User.Identity?.Name ?? ctx.User.FindFirst("sub")?.Value ?? "api";

    private static bool ContainsCI(string? text, string kw)
        => !string.IsNullOrEmpty(text) && text.Contains(kw, StringComparison.OrdinalIgnoreCase);

    public static WebApplication MapMasterCatalogEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/v1/master").RequireAuthorization();

        // 1. Tổng hợp số lượng bản ghi tất cả Bảng Master
        g.MapGet("/catalog-summary", async (AppDbContext db) =>
        {
            var counts = new Dictionary<string, int>
            {
                ["warehouses"] = await db.Warehouses.CountAsync(),
                ["mst-inventories"] = await db.MstInventories.CountAsync(),
                ["mst-products"] = await db.Products.CountAsync(),
                ["mst-customers"] = await db.Customers.CountAsync(),
                ["mst-brands"] = await db.MstBrands.CountAsync(),
                ["mst-units"] = await db.MstUnits.CountAsync(),
                ["mst-product-groups"] = await db.MstProductGroups.CountAsync(),
                ["mst-customer-groups"] = await db.MstCustomerGroups.CountAsync(),
                ["mst-customer-sources"] = await db.MstCustomerSources.CountAsync(),
                ["inv-in-types"] = await db.MstInvInTypes.CountAsync(),
                ["inv-out-types"] = await db.MstInvOutTypes.CountAsync(),
                ["inv-types"] = await db.MstInventoryTypes.CountAsync(),
                ["inv-level-types"] = await db.MstInventoryLevelTypes.CountAsync(),
                ["column-config-groups"] = await db.MstColumnConfigGroups.CountAsync(),
                ["mst-user-map-inventory"] = await db.MstUserMapInventories.CountAsync(),
                ["mst-areas"] = await db.MstAreas.CountAsync(),
                ["mst-provinces"] = await db.MstProvinces.CountAsync(),
                ["mst-districts"] = await db.MstDistricts.CountAsync(),
                ["mst-wards"] = await db.MstWards.CountAsync(),
                ["mst-gov-id-types"] = await db.MstGovIdTypes.CountAsync(),
                ["mst-gov-tax-id"] = await db.MstGovTaxIds.CountAsync(),
                ["mst-nnt"] = await db.MstNnts.CountAsync(),
                ["sys-groups"] = await db.SysGroups.CountAsync(),
                ["sys-users"] = await db.SysUsers.CountAsync(),
                ["sys-access"] = await db.SysAccesses.CountAsync(),
                ["notify-map"] = await db.MapUserInNotifyTypes.CountAsync(),
                ["inventory-secrets"] = await db.InvInventorySecrets.CountAsync(),
                ["inv-temp-print"] = await db.InvFTempPrints.CountAsync(),
                ["mst-dealers"] = await db.MstDealers.CountAsync(),
                ["sys-modules"] = await db.SysModules.CountAsync(),
                ["invoice-temp-groups"] = await db.InvoiceTempGroups.CountAsync(),
            };
            return Results.Ok(new { totalTables = counts.Count, counts });
        });

        // 2. Warehouses (Kho hàng)
        g.MapGet("/warehouses", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.Warehouses.AsNoTracking().OrderBy(x => x.Code).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.Code, kw) || ContainsCI(x.Name, kw) || ContainsCI(x.Keeper, kw) || ContainsCI(x.Address, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/warehouses/{id:int}", async (int id, AppDbContext db) =>
        {
            var x = await db.Warehouses.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id);
            return x == null ? Results.NotFound(new { error = "Không tìm thấy kho hàng." }) : Results.Ok(x);
        });
        g.MapPost("/warehouses", async ([FromBody] WarehouseUpsertReq req, AppDbContext db) =>
        {
            var code = req.Code?.Trim() ?? "";
            var name = req.Name?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã kho và Tên kho là bắt buộc." });
            if (await db.Warehouses.AnyAsync(w => w.Code == code))
                return Results.BadRequest(new { error = $"Mã kho '{code}' đã tồn tại." });
            var item = new Warehouse { Code = code, Name = name, Address = req.Address?.Trim(), Keeper = req.Keeper?.Trim() };
            db.Warehouses.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/warehouses/{id:int}", async (int id, [FromBody] WarehouseUpsertReq req, AppDbContext db) =>
        {
            var item = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy kho hàng." });
            if (!string.IsNullOrWhiteSpace(req.Name)) item.Name = req.Name.Trim();
            if (req.Address != null) item.Address = req.Address.Trim();
            if (req.Keeper != null) item.Keeper = req.Keeper.Trim();
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/warehouses/{id:int}", async (int id, AppDbContext db) =>
        {
            var item = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy kho hàng." });
            if (await db.Docs.AnyAsync(d => d.FromWarehouseId == id || d.ToWarehouseId == id))
                return Results.BadRequest(new { error = $"Kho '{item.Code}' đã phát sinh chứng từ kho, không thể xóa." });
            db.Warehouses.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa kho '{item.Code}'." });
        });

        // 3. Mst_UserMapInventory (Phân quyền Người dùng – Kho)
        g.MapGet("/user-map-inventories", async (string? q, string? invCode, string? userCode, int? page, int? pageSize, AppDbContext db) =>
        {
            var maps = await db.MstUserMapInventories.AsNoTracking().OrderBy(m => m.InvCode).ThenBy(m => m.UserCode).ToListAsync();
            var users = await db.SysUsers.AsNoTracking().ToDictionaryAsync(u => u.UserCode, u => u.UserName, StringComparer.OrdinalIgnoreCase);
            var whs = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Code, w => w.Name, StringComparer.OrdinalIgnoreCase);
            var rows = maps.Select(m => new
            {
                m.Id,
                m.InvCode,
                invName = whs.TryGetValue(m.InvCode, out var wn) ? wn : m.InvCode,
                m.UserCode,
                userName = users.TryGetValue(m.UserCode, out var un) ? un : m.UserCode,
                m.OrgIdRef,
                m.Remark,
                m.LogLuAt,
                m.LogLuBy
            }).ToList();
            if (!string.IsNullOrWhiteSpace(invCode)) rows = rows.Where(x => ContainsCI(x.InvCode, invCode.Trim())).ToList();
            if (!string.IsNullOrWhiteSpace(userCode)) rows = rows.Where(x => ContainsCI(x.UserCode, userCode.Trim())).ToList();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.InvCode, kw) || ContainsCI(x.invName, kw) || ContainsCI(x.UserCode, kw) || ContainsCI(x.userName, kw) || ContainsCI(x.Remark, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/user-map-inventories/{id:int}", async (int id, AppDbContext db) =>
        {
            var x = await db.MstUserMapInventories.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            return x == null ? Results.NotFound(new { error = "Không tìm thấy phân quyền kho." }) : Results.Ok(x);
        });
        g.MapPost("/user-map-inventories", async ([FromBody] UserMapInvReq req, HttpContext ctx, AppDbContext db) =>
        {
            var inv = req.InvCode?.Trim() ?? "";
            var usr = req.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(inv) || string.IsNullOrWhiteSpace(usr))
                return Results.BadRequest(new { error = "Mã kho và Mã người dùng là bắt buộc." });
            if (await db.MstUserMapInventories.AnyAsync(m => m.InvCode == inv && m.UserCode == usr))
                return Results.BadRequest(new { error = $"Người dùng '{usr}' đã được gán quyền kho '{inv}'." });
            var item = new MstUserMapInventory
            {
                InvCode = inv,
                UserCode = usr,
                OrgIdRef = string.IsNullOrWhiteSpace(req.OrgIdRef) ? "ORG-HTV-01" : req.OrgIdRef.Trim(),
                Remark = req.Remark?.Trim(),
                LogLuAt = DateTime.UtcNow,
                LogLuBy = Actor(ctx)
            };
            db.MstUserMapInventories.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/user-map-inventories/{id:int}", async (int id, [FromBody] UserMapInvReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstUserMapInventories.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy phân quyền kho." });
            if (!string.IsNullOrWhiteSpace(req.InvCode)) item.InvCode = req.InvCode.Trim();
            if (!string.IsNullOrWhiteSpace(req.UserCode)) item.UserCode = req.UserCode.Trim();
            if (req.OrgIdRef != null) item.OrgIdRef = req.OrgIdRef.Trim();
            if (req.Remark != null) item.Remark = req.Remark.Trim();
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/user-map-inventories/{id:int}", async (int id, AppDbContext db) =>
        {
            var item = await db.MstUserMapInventories.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy phân quyền kho." });
            db.MstUserMapInventories.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã thu hồi quyền kho '{item.InvCode}' của '{item.UserCode}'." });
        });

        // 4. Mst_Area (Khu vực / Vùng thị trường)
        g.MapGet("/areas", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.MstAreas.AsNoTracking().OrderBy(a => a.AreaLevel).ThenBy(a => a.AreaCode).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.AreaCode, kw) || ContainsCI(x.AreaName, kw) || ContainsCI(x.AreaCodeParent, kw) || ContainsCI(x.AreaDesc, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/areas/{areaCode}", async (string areaCode, AppDbContext db) =>
        {
            var x = await db.MstAreas.AsNoTracking().FirstOrDefaultAsync(a => a.AreaCode == areaCode);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy khu vực '{areaCode}'." }) : Results.Ok(x);
        });
        g.MapPost("/areas", async ([FromBody] MstAreaUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.AreaCode?.Trim() ?? "";
            var name = req.AreaName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã khu vực và Tên khu vực là bắt buộc." });
            if (await db.MstAreas.AnyAsync(a => a.AreaCode == code))
                return Results.BadRequest(new { error = $"Mã khu vực '{code}' đã tồn tại." });
            var parent = string.IsNullOrWhiteSpace(req.AreaCodeParent) ? "ALL" : req.AreaCodeParent.Trim();
            if (string.Equals(parent, code, StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "Khu vực cha không được trùng chính nó." });
            var item = new MstArea
            {
                AreaCode = code,
                AreaName = name,
                AreaCodeParent = parent,
                AreaLevel = req.AreaLevel ?? (parent == "ALL" ? 0 : 1),
                AreaBUCode = parent == "ALL" ? code : $"{parent}.{code}",
                AreaBUPattern = parent == "ALL" ? code : $"{parent}/{code}",
                AreaDesc = req.AreaDesc?.Trim(),
                FlagActive = req.FlagActive ?? true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = Actor(ctx)
            };
            db.MstAreas.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/areas/{areaCode}", async (string areaCode, [FromBody] MstAreaUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstAreas.FirstOrDefaultAsync(a => a.AreaCode == areaCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy khu vực '{areaCode}'." });
            if (!string.IsNullOrWhiteSpace(req.AreaName)) item.AreaName = req.AreaName.Trim();
            if (req.AreaCodeParent != null)
            {
                var p = req.AreaCodeParent.Trim();
                if (string.Equals(p, areaCode, StringComparison.OrdinalIgnoreCase))
                    return Results.BadRequest(new { error = "Khu vực cha không được trùng chính nó." });
                item.AreaCodeParent = string.IsNullOrWhiteSpace(p) ? "ALL" : p;
            }
            if (req.AreaLevel.HasValue) item.AreaLevel = req.AreaLevel.Value;
            if (req.AreaDesc != null) item.AreaDesc = req.AreaDesc.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLUDTimeUTC = DateTime.UtcNow;
            item.LogLUBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/areas/{areaCode}", async (string areaCode, AppDbContext db) =>
        {
            var item = await db.MstAreas.FirstOrDefaultAsync(a => a.AreaCode == areaCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy khu vực '{areaCode}'." });
            if (await db.MstAreas.AnyAsync(a => a.AreaCodeParent == areaCode))
                return Results.BadRequest(new { error = $"Khu vực '{areaCode}' còn khu vực con, không thể xóa." });
            db.MstAreas.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa khu vực '{areaCode}'." });
        });

        // 5. Mst_Province (Tỉnh / Thành phố)
        g.MapGet("/provinces", async (string? q, string? keyword, int? page, int? pageSize, AppDbContext db) =>
        {
            var kw = (q ?? keyword)?.Trim() ?? "";
            var rows = await db.MstProvinces.AsNoTracking().OrderBy(p => p.ProvinceCode).ToListAsync();
            if (!string.IsNullOrEmpty(kw))
                rows = rows.Where(x => ContainsCI(x.ProvinceCode, kw) || ContainsCI(x.ProvinceName, kw)).ToList();
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/provinces/{provinceCode}", async (string provinceCode, AppDbContext db) =>
        {
            var x = await db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(p => p.ProvinceCode == provinceCode);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy tỉnh/TP '{provinceCode}'." }) : Results.Ok(x);
        });
        g.MapPost("/provinces", async ([FromBody] ProvinceUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.ProvinceCode?.Trim() ?? "";
            var name = req.ProvinceName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã tỉnh và Tên tỉnh/TP là bắt buộc." });
            if (await db.MstProvinces.AnyAsync(p => p.ProvinceCode == code))
                return Results.BadRequest(new { error = $"Mã tỉnh '{code}' đã tồn tại." });
            var item = new MstProvince { ProvinceCode = code, ProvinceName = name, FlagActive = req.FlagActive ?? true, LogLuAt = DateTime.UtcNow, LogLuBy = Actor(ctx) };
            db.MstProvinces.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/provinces/{provinceCode}", async (string provinceCode, [FromBody] ProvinceUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstProvinces.FirstOrDefaultAsync(p => p.ProvinceCode == provinceCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy tỉnh/TP '{provinceCode}'." });
            if (!string.IsNullOrWhiteSpace(req.ProvinceName)) item.ProvinceName = req.ProvinceName.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/provinces/{provinceCode}", async (string provinceCode, AppDbContext db) =>
        {
            var item = await db.MstProvinces.FirstOrDefaultAsync(p => p.ProvinceCode == provinceCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy tỉnh/TP '{provinceCode}'." });
            if (await db.MstDistricts.AnyAsync(d => d.ProvinceCode == provinceCode))
                return Results.BadRequest(new { error = $"Tỉnh/TP '{provinceCode}' còn Quận/Huyện trực thuộc, không thể xóa." });
            db.MstProvinces.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa tỉnh/TP '{provinceCode}'." });
        });

        // 6. Mst_District (Quận / Huyện)
        g.MapGet("/districts", async (string? q, string? keyword, string? provinceCode, int? page, int? pageSize, AppDbContext db) =>
        {
            var kw = (q ?? keyword)?.Trim() ?? "";
            var rows = await db.MstDistricts.AsNoTracking().OrderBy(d => d.ProvinceCode).ThenBy(d => d.DistrictCode).ToListAsync();
            if (!string.IsNullOrWhiteSpace(provinceCode))
                rows = rows.Where(x => string.Equals(x.ProvinceCode, provinceCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrEmpty(kw))
                rows = rows.Where(x => ContainsCI(x.DistrictCode, kw) || ContainsCI(x.DistrictName, kw) || ContainsCI(x.ProvinceCode, kw)).ToList();
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/districts/{districtCode}", async (string districtCode, AppDbContext db) =>
        {
            var x = await db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(d => d.DistrictCode == districtCode);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy quận/huyện '{districtCode}'." }) : Results.Ok(x);
        });
        g.MapPost("/districts", async ([FromBody] DistrictUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.DistrictCode?.Trim() ?? "";
            var prov = req.ProvinceCode?.Trim() ?? "";
            var name = req.DistrictName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(prov) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã quận/huyện, Mã tỉnh và Tên quận/huyện là bắt buộc." });
            if (await db.MstDistricts.AnyAsync(d => d.DistrictCode == code))
                return Results.BadRequest(new { error = $"Mã quận/huyện '{code}' đã tồn tại." });
            var item = new MstDistrict { DistrictCode = code, ProvinceCode = prov, DistrictName = name, FlagActive = req.FlagActive ?? true, LogLuAt = DateTime.UtcNow, LogLuBy = Actor(ctx) };
            db.MstDistricts.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/districts/{districtCode}", async (string districtCode, [FromBody] DistrictUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstDistricts.FirstOrDefaultAsync(d => d.DistrictCode == districtCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy quận/huyện '{districtCode}'." });
            if (!string.IsNullOrWhiteSpace(req.ProvinceCode)) item.ProvinceCode = req.ProvinceCode.Trim();
            if (!string.IsNullOrWhiteSpace(req.DistrictName)) item.DistrictName = req.DistrictName.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/districts/{districtCode}", async (string districtCode, AppDbContext db) =>
        {
            var item = await db.MstDistricts.FirstOrDefaultAsync(d => d.DistrictCode == districtCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy quận/huyện '{districtCode}'." });
            if (await db.MstWards.AnyAsync(w => w.DistrictCode == districtCode))
                return Results.BadRequest(new { error = $"Quận/huyện '{districtCode}' còn Phường/Xã trực thuộc, không thể xóa." });
            db.MstDistricts.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa quận/huyện '{districtCode}'." });
        });

        // 7. Mst_Ward (Phường / Xã)
        g.MapGet("/wards", async (string? q, string? keyword, string? provinceCode, string? districtCode, int? page, int? pageSize, AppDbContext db) =>
        {
            var kw = (q ?? keyword)?.Trim() ?? "";
            var rows = await db.MstWards.AsNoTracking().OrderBy(w => w.ProvinceCode).ThenBy(w => w.DistrictCode).ThenBy(w => w.WardCode).ToListAsync();
            if (!string.IsNullOrWhiteSpace(provinceCode))
                rows = rows.Where(x => string.Equals(x.ProvinceCode, provinceCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrWhiteSpace(districtCode))
                rows = rows.Where(x => string.Equals(x.DistrictCode, districtCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrEmpty(kw))
                rows = rows.Where(x => ContainsCI(x.WardCode, kw) || ContainsCI(x.WardName, kw) || ContainsCI(x.DistrictCode, kw) || ContainsCI(x.ProvinceCode, kw)).ToList();
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/wards/{wardCode}", async (string wardCode, AppDbContext db) =>
        {
            var x = await db.MstWards.AsNoTracking().FirstOrDefaultAsync(w => w.WardCode == wardCode);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy phường/xã '{wardCode}'." }) : Results.Ok(x);
        });
        g.MapPost("/wards", async ([FromBody] WardUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.WardCode?.Trim() ?? "";
            var prov = req.ProvinceCode?.Trim() ?? "";
            var dist = req.DistrictCode?.Trim() ?? "";
            var name = req.WardName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(prov) || string.IsNullOrWhiteSpace(dist) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã phường/xã, Tỉnh/TP, Quận/Huyện và Tên phường/xã là bắt buộc." });
            if (await db.MstWards.AnyAsync(w => w.WardCode == code))
                return Results.BadRequest(new { error = $"Mã phường/xã '{code}' đã tồn tại." });
            var item = new MstWard { WardCode = code, ProvinceCode = prov, DistrictCode = dist, WardName = name, NetworkId = "NET-MINIWMS-01", FlagActive = req.FlagActive ?? true, LogLuAt = DateTime.UtcNow, LogLuBy = Actor(ctx) };
            db.MstWards.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/wards/{wardCode}", async (string wardCode, [FromBody] WardUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstWards.FirstOrDefaultAsync(w => w.WardCode == wardCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy phường/xã '{wardCode}'." });
            if (!string.IsNullOrWhiteSpace(req.ProvinceCode)) item.ProvinceCode = req.ProvinceCode.Trim();
            if (!string.IsNullOrWhiteSpace(req.DistrictCode)) item.DistrictCode = req.DistrictCode.Trim();
            if (!string.IsNullOrWhiteSpace(req.WardName)) item.WardName = req.WardName.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/wards/{wardCode}", async (string wardCode, AppDbContext db) =>
        {
            var item = await db.MstWards.FirstOrDefaultAsync(w => w.WardCode == wardCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy phường/xã '{wardCode}'." });
            db.MstWards.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa phường/xã '{wardCode}'." });
        });

        // 8. Mst_GovIDType (Loại giấy tờ tùy thân)
        g.MapGet("/gov-id-types", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.MstGovIdTypes.AsNoTracking().OrderBy(x => x.GovIdType).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.GovIdType, kw) || ContainsCI(x.GovIdTypeName, kw) || ContainsCI(x.Remark, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/gov-id-types/{govIdType}", async (string govIdType, AppDbContext db) =>
        {
            var x = await db.MstGovIdTypes.AsNoTracking().FirstOrDefaultAsync(t => t.GovIdType == govIdType);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy loại giấy tờ '{govIdType}'." }) : Results.Ok(x);
        });
        g.MapPost("/gov-id-types", async ([FromBody] GovIdTypeUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.GovIdType?.Trim() ?? "";
            var name = req.GovIdTypeName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã loại giấy tờ và Tên loại giấy tờ là bắt buộc." });
            if (await db.MstGovIdTypes.AnyAsync(t => t.GovIdType == code))
                return Results.BadRequest(new { error = $"Loại giấy tờ '{code}' đã tồn tại." });
            var item = new MstGovIdType { GovIdType = code, GovIdTypeName = name, Remark = req.Remark?.Trim(), NetworkId = "NET-MINIWMS-01", FlagActive = req.FlagActive ?? true, LogLuAt = DateTime.UtcNow, LogLuBy = Actor(ctx) };
            db.MstGovIdTypes.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/gov-id-types/{govIdType}", async (string govIdType, [FromBody] GovIdTypeUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstGovIdTypes.FirstOrDefaultAsync(t => t.GovIdType == govIdType);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy loại giấy tờ '{govIdType}'." });
            if (!string.IsNullOrWhiteSpace(req.GovIdTypeName)) item.GovIdTypeName = req.GovIdTypeName.Trim();
            if (req.Remark != null) item.Remark = req.Remark.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/gov-id-types/{govIdType}", async (string govIdType, AppDbContext db) =>
        {
            var item = await db.MstGovIdTypes.FirstOrDefaultAsync(t => t.GovIdType == govIdType);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy loại giấy tờ '{govIdType}'." });
            db.MstGovIdTypes.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa loại giấy tờ '{govIdType}'." });
        });

        // 9. Mst_GovTaxID (Cơ quan Thuế)
        g.MapGet("/gov-tax-ids", async (string? q, string? keyword, string? provinceCode, int? page, int? pageSize, AppDbContext db) =>
        {
            var kw = (q ?? keyword)?.Trim() ?? "";
            var rows = await db.MstGovTaxIds.AsNoTracking().OrderBy(t => t.GovTaxId).ToListAsync();
            if (!string.IsNullOrWhiteSpace(provinceCode))
                rows = rows.Where(x => string.Equals(x.ProvinceCode, provinceCode.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (!string.IsNullOrEmpty(kw))
                rows = rows.Where(x => ContainsCI(x.GovTaxId, kw) || ContainsCI(x.GovTaxName, kw) || ContainsCI(x.Address, kw)).ToList();
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/gov-tax-ids/{govTaxId}", async (string govTaxId, AppDbContext db) =>
        {
            var x = await db.MstGovTaxIds.AsNoTracking().FirstOrDefaultAsync(t => t.GovTaxId == govTaxId);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy cơ quan thuế '{govTaxId}'." }) : Results.Ok(x);
        });
        g.MapPost("/gov-tax-ids", async ([FromBody] GovTaxIdUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.GovTaxId?.Trim() ?? "";
            var name = req.GovTaxName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã cơ quan thuế và Tên cơ quan thuế là bắt buộc." });
            if (await db.MstGovTaxIds.AnyAsync(t => t.GovTaxId == code))
                return Results.BadRequest(new { error = $"Mã cơ quan thuế '{code}' đã tồn tại." });
            var item = new MstGovTaxId
            {
                GovTaxId = code,
                GovTaxName = name,
                ProvinceCode = req.ProvinceCode?.Trim(),
                DistrictCode = req.DistrictCode?.Trim(),
                GovTaxIdParent = req.GovTaxIdParent?.Trim(),
                GovTaxIdLevel = req.GovTaxIdLevel?.Trim() ?? "2",
                Address = req.Address?.Trim(),
                ContactPhone = req.ContactPhone?.Trim(),
                ContactEmail = req.ContactEmail?.Trim(),
                FlagActive = req.FlagActive ?? true,
                LogLuAt = DateTime.UtcNow,
                LogLuBy = Actor(ctx)
            };
            db.MstGovTaxIds.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/gov-tax-ids/{govTaxId}", async (string govTaxId, [FromBody] GovTaxIdUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstGovTaxIds.FirstOrDefaultAsync(t => t.GovTaxId == govTaxId);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy cơ quan thuế '{govTaxId}'." });
            if (!string.IsNullOrWhiteSpace(req.GovTaxName)) item.GovTaxName = req.GovTaxName.Trim();
            if (req.ProvinceCode != null) item.ProvinceCode = req.ProvinceCode.Trim();
            if (req.DistrictCode != null) item.DistrictCode = req.DistrictCode.Trim();
            if (req.Address != null) item.Address = req.Address.Trim();
            if (req.ContactPhone != null) item.ContactPhone = req.ContactPhone.Trim();
            if (req.ContactEmail != null) item.ContactEmail = req.ContactEmail.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/gov-tax-ids/{govTaxId}", async (string govTaxId, AppDbContext db) =>
        {
            var item = await db.MstGovTaxIds.FirstOrDefaultAsync(t => t.GovTaxId == govTaxId);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy cơ quan thuế '{govTaxId}'." });
            db.MstGovTaxIds.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa cơ quan thuế '{govTaxId}'." });
        });

        // 10. Mst_NNT (Đơn vị / Tổ chức)
        g.MapGet("/nnts", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.MstNnts.AsNoTracking().OrderBy(n => n.Mst).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.Mst, kw) || ContainsCI(x.NntFullName, kw) || ContainsCI(x.ContactName, kw) || ContainsCI(x.NntAddress, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/nnts/{mst}", async (string mst, AppDbContext db) =>
        {
            var x = await db.MstNnts.AsNoTracking().FirstOrDefaultAsync(n => n.Mst == mst);
            return x == null ? Results.NotFound(new { error = $"Không tìm thấy đơn vị MST '{mst}'." }) : Results.Ok(x);
        });
        g.MapPost("/nnts", async ([FromBody] NntUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var mst = req.Mst?.Trim() ?? "";
            var name = req.NntFullName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã số thuế và Tên đơn vị là bắt buộc." });
            if (await db.MstNnts.AnyAsync(n => n.Mst == mst))
                return Results.BadRequest(new { error = $"MST '{mst}' đã tồn tại." });
            var item = new MstNnt
            {
                Mst = mst,
                NntFullName = name,
                NntAddress = req.NntAddress?.Trim(),
                ProvinceCode = req.ProvinceCode?.Trim(),
                DistrictCode = req.DistrictCode?.Trim(),
                GovTaxId = req.GovTaxId?.Trim(),
                PresentBy = req.PresentBy?.Trim(),
                ContactName = req.ContactName?.Trim(),
                ContactPhone = req.ContactPhone?.Trim(),
                ContactEmail = req.ContactEmail?.Trim(),
                FlagActive = req.FlagActive ?? true,
                RegisterStatus = "APPROVE",
                CreateBy = Actor(ctx),
                LogLuAt = DateTime.UtcNow,
                LogLuBy = Actor(ctx)
            };
            db.MstNnts.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/nnts/{mst}", async (string mst, [FromBody] NntUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MstNnts.FirstOrDefaultAsync(n => n.Mst == mst);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy đơn vị MST '{mst}'." });
            if (!string.IsNullOrWhiteSpace(req.NntFullName)) item.NntFullName = req.NntFullName.Trim();
            if (req.NntAddress != null) item.NntAddress = req.NntAddress.Trim();
            if (req.ProvinceCode != null) item.ProvinceCode = req.ProvinceCode.Trim();
            if (req.DistrictCode != null) item.DistrictCode = req.DistrictCode.Trim();
            if (req.GovTaxId != null) item.GovTaxId = req.GovTaxId.Trim();
            if (req.PresentBy != null) item.PresentBy = req.PresentBy.Trim();
            if (req.ContactName != null) item.ContactName = req.ContactName.Trim();
            if (req.ContactPhone != null) item.ContactPhone = req.ContactPhone.Trim();
            if (req.ContactEmail != null) item.ContactEmail = req.ContactEmail.Trim();
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/nnts/{mst}", async (string mst, AppDbContext db) =>
        {
            var item = await db.MstNnts.FirstOrDefaultAsync(n => n.Mst == mst);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy đơn vị MST '{mst}'." });
            db.MstNnts.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa đơn vị '{mst}'." });
        });

        // 11. Sys_User (Người dùng)
        g.MapGet("/sys-users", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.SysUsers.AsNoTracking().OrderBy(u => u.UserCode).Select(u => new
            {
                u.Id, u.UserCode, u.UserName, u.EMail, u.PhoneNo, u.DepartmentCode, u.Position,
                u.Mst, u.FlagSysAdmin, u.FlagActive, u.LastLoginAt, u.LogLuAt, u.LogLuBy
            }).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.UserCode, kw) || ContainsCI(x.UserName, kw) || ContainsCI(x.EMail, kw) || ContainsCI(x.Position, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/sys-users/{userCode}", async (string userCode, AppDbContext db) =>
        {
            var u = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == userCode);
            return u == null ? Results.NotFound(new { error = $"Không tìm thấy người dùng '{userCode}'." }) : Results.Ok(new
            {
                u.Id, u.UserCode, u.UserName, u.EMail, u.PhoneNo, u.DepartmentCode, u.Position,
                u.Mst, u.FlagSysAdmin, u.FlagActive, u.LastLoginAt, u.LogLuAt, u.LogLuBy
            });
        });
        g.MapPost("/sys-users", async ([FromBody] SysUserUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var code = req.UserCode?.Trim() ?? "";
            var name = req.UserName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Mã người dùng và Họ tên là bắt buộc." });
            if (await db.SysUsers.AnyAsync(u => u.UserCode == code))
                return Results.BadRequest(new { error = $"Người dùng '{code}' đã tồn tại." });
            var rawPwd = req.Password?.Trim() ?? "";
            if (rawPwd.Length < 6)
                return Results.BadRequest(new { error = "Hãy đặt mật khẩu cho người dùng mới, từ 6 ký tự." });
            var item = new SysUser
            {
                UserCode = code,
                UserName = name,
                EMail = req.EMail?.Trim() ?? (code.Contains('@') ? code : null),
                PhoneNo = req.PhoneNo?.Trim(),
                DepartmentCode = req.DepartmentCode?.Trim(),
                Position = req.Position?.Trim(),
                Mst = string.IsNullOrWhiteSpace(req.Mst) ? "0100100100" : req.Mst.Trim(),
                FlagSysAdmin = req.FlagSysAdmin ?? "0",
                FlagActive = req.FlagActive ?? true,
                UserPasswordHash = Seeder.HashPassword(rawPwd),
                UserPassword = TurboBWave4Seeder.HashPassword(rawPwd),
                LogLuAt = DateTime.UtcNow,
                LogLuBy = Actor(ctx)
            };
            db.SysUsers.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = new { item.Id, item.UserCode, item.UserName, item.EMail, item.PhoneNo, item.Position, item.FlagActive } });
        });
        g.MapPut("/sys-users/{userCode}", async (string userCode, [FromBody] SysUserUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == userCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy người dùng '{userCode}'." });
            if (!string.IsNullOrWhiteSpace(req.UserName)) item.UserName = req.UserName.Trim();
            if (req.EMail != null) item.EMail = req.EMail.Trim();
            if (req.PhoneNo != null) item.PhoneNo = req.PhoneNo.Trim();
            if (req.DepartmentCode != null) item.DepartmentCode = req.DepartmentCode.Trim();
            if (req.Position != null) item.Position = req.Position.Trim();
            if (req.Mst != null) item.Mst = req.Mst.Trim();
            if (req.FlagSysAdmin != null) item.FlagSysAdmin = req.FlagSysAdmin.Trim();
            if (req.FlagActive == true && !item.FlagActive && !await MiniWMS.Services.WmsActorAuth.HasRoleAsync(db, item))
                return Results.BadRequest(new { error = MiniWMS.Services.WmsActorAuth.ChooseRoleMessage });
            if (req.FlagActive.HasValue) item.FlagActive = req.FlagActive.Value;
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = new { item.Id, item.UserCode, item.UserName, item.EMail, item.PhoneNo, item.Position, item.FlagActive } });
        });
        g.MapDelete("/sys-users/{userCode}", async (string userCode, AppDbContext db) =>
        {
            var item = await db.SysUsers.FirstOrDefaultAsync(u => u.UserCode == userCode);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy người dùng '{userCode}'." });
            db.SysUsers.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa người dùng '{userCode}'." });
        });

        // 12. Sys_Access (Phân quyền Chức năng theo Nhóm)
        g.MapGet("/sys-access", async (string? q, string? groupCode, int? page, int? pageSize, AppDbContext db) =>
        {
            var accesses = await db.SysAccesses.AsNoTracking().OrderBy(a => a.GroupCode).ThenBy(a => a.ObjectCode).ToListAsync();
            var groups = await db.SysGroups.AsNoTracking().ToDictionaryAsync(gr => gr.GroupCode, gr => gr.GroupName, StringComparer.OrdinalIgnoreCase);
            var objs = await db.SysObjects.AsNoTracking().ToDictionaryAsync(o => o.ObjectCode, o => o, StringComparer.OrdinalIgnoreCase);
            var rows = accesses.Select(a => new
            {
                a.Id,
                a.GroupCode,
                groupName = groups.TryGetValue(a.GroupCode, out var gn) ? gn : a.GroupCode,
                a.ObjectCode,
                objectName = objs.TryGetValue(a.ObjectCode, out var ob) ? ob.ObjectName : a.ObjectCode,
                objectType = objs.TryGetValue(a.ObjectCode, out var ob2) ? ob2.ObjectType : "MENU",
                a.LogLuAt,
                a.LogLuBy
            }).ToList();
            if (!string.IsNullOrWhiteSpace(groupCode)) rows = rows.Where(x => ContainsCI(x.GroupCode, groupCode.Trim())).ToList();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.GroupCode, kw) || ContainsCI(x.groupName, kw) || ContainsCI(x.ObjectCode, kw) || ContainsCI(x.objectName, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapGet("/sys-access/objects", async (AppDbContext db) =>
            Results.Ok(new { items = await db.SysObjects.AsNoTracking().OrderBy(o => o.ObjectCode).ToListAsync() }));
        g.MapGet("/sys-access/{id:int}", async (int id, AppDbContext db) =>
        {
            var x = await db.SysAccesses.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            return x == null ? Results.NotFound(new { error = "Không tìm thấy quyền chức năng." }) : Results.Ok(x);
        });
        g.MapPost("/sys-access", async ([FromBody] SysAccessUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var grp = req.GroupCode?.Trim() ?? "";
            var obj = req.ObjectCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(grp) || string.IsNullOrWhiteSpace(obj))
                return Results.BadRequest(new { error = "Mã nhóm quyền và Mã chức năng là bắt buộc." });
            if (await db.SysAccesses.AnyAsync(a => a.GroupCode == grp && a.ObjectCode == obj))
                return Results.BadRequest(new { error = $"Nhóm '{grp}' đã có quyền '{obj}'." });
            var item = new SysAccess { GroupCode = grp, ObjectCode = obj, LogLuAt = DateTime.UtcNow, LogLuBy = Actor(ctx) };
            db.SysAccesses.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/sys-access/{id:int}", async (int id, [FromBody] SysAccessUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.SysAccesses.FirstOrDefaultAsync(a => a.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy quyền chức năng." });
            if (!string.IsNullOrWhiteSpace(req.GroupCode)) item.GroupCode = req.GroupCode.Trim();
            if (!string.IsNullOrWhiteSpace(req.ObjectCode)) item.ObjectCode = req.ObjectCode.Trim();
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/sys-access/{id:int}", async (int id, AppDbContext db) =>
        {
            var item = await db.SysAccesses.FirstOrDefaultAsync(a => a.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy quyền chức năng." });
            db.SysAccesses.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã gỡ quyền '{item.ObjectCode}' khỏi nhóm '{item.GroupCode}'." });
        });

        // 13. Map_UserInNotifyType (Phân quyền Thông báo)
        g.MapGet("/notify-map", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.MapUserInNotifyTypes.AsNoTracking().OrderBy(x => x.UserCode).ThenBy(x => x.NotifyType).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.UserCode, kw) || ContainsCI(x.NotifyType, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapPost("/notify-map", async ([FromBody] NotifyMapReq req, HttpContext ctx, AppDbContext db) =>
        {
            var usr = req.UserCode?.Trim() ?? "";
            var ntype = req.NotifyType?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(usr) || string.IsNullOrWhiteSpace(ntype))
                return Results.BadRequest(new { error = "Mã người dùng và Loại thông báo là bắt buộc." });
            if (await db.MapUserInNotifyTypes.AnyAsync(x => x.UserCode == usr && x.NotifyType == ntype))
                return Results.BadRequest(new { error = $"Cấu hình '{usr}' / '{ntype}' đã tồn tại." });
            var item = new MapUserInNotifyType { UserCode = usr, NotifyType = ntype, FlagNotify = req.FlagNotify ?? true, LogLuAt = DateTime.UtcNow, LogLuBy = Actor(ctx) };
            db.MapUserInNotifyTypes.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/notify-map/{id:int}", async (int id, [FromBody] NotifyMapReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.MapUserInNotifyTypes.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy cấu hình thông báo." });
            if (req.FlagNotify.HasValue) item.FlagNotify = req.FlagNotify.Value;
            if (!string.IsNullOrWhiteSpace(req.NotifyType)) item.NotifyType = req.NotifyType.Trim();
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/notify-map/{id:int}", async (int id, AppDbContext db) =>
        {
            var item = await db.MapUserInNotifyTypes.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null) return Results.NotFound(new { error = "Không tìm thấy cấu hình thông báo." });
            db.MapUserInNotifyTypes.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = "Đã xóa phân quyền thông báo." });
        });

        // 14. Inv_InventorySecret (Tem bí mật / QR xác thực)
        g.MapGet("/inventory-secrets", async (string? q, int? page, int? pageSize, AppDbContext db) =>
        {
            var rows = await db.InvInventorySecrets.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim();
                rows = rows.Where(x => ContainsCI(x.SerialNo, kw) || ContainsCI(x.SecretNo, kw) || ContainsCI(x.GenTimesNo, kw) || ContainsCI(x.Remark, kw)).ToList();
            }
            return Results.Ok(Paged(rows, page ?? 1, pageSize ?? 20));
        });
        g.MapPost("/inventory-secrets", async ([FromBody] InvSecretUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var sn = req.SerialNo?.Trim() ?? "";
            var sec = req.SecretNo?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(sn) || string.IsNullOrWhiteSpace(sec))
                return Results.BadRequest(new { error = "SerialNo và SecretNo là bắt buộc." });
            if (await db.InvInventorySecrets.AnyAsync(x => x.SerialNo == sn))
                return Results.BadRequest(new { error = $"Serial '{sn}' đã tồn tại." });
            var item = new InvInventorySecret
            {
                SerialNo = sn,
                SecretNo = sec,
                GenTimesNo = req.GenTimesNo?.Trim() ?? $"GEN-{DateTime.UtcNow:yyyyMMdd}",
                Mst = req.Mst?.Trim() ?? "0100100100",
                QrSerialNo = req.QrSerialNo?.Trim() ?? $"{sn}|{sec}",
                FlagMap = req.FlagMap ?? false,
                FlagUsed = req.FlagUsed ?? false,
                Remark = req.Remark?.Trim(),
                LogLuAt = DateTime.UtcNow,
                LogLuBy = Actor(ctx)
            };
            db.InvInventorySecrets.Add(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapPut("/inventory-secrets/{serialNo}", async (string serialNo, [FromBody] InvSecretUpsertReq req, HttpContext ctx, AppDbContext db) =>
        {
            var item = await db.InvInventorySecrets.FirstOrDefaultAsync(x => x.SerialNo == serialNo);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy tem bí mật '{serialNo}'." });
            if (!string.IsNullOrWhiteSpace(req.SecretNo)) item.SecretNo = req.SecretNo.Trim();
            if (req.FlagMap.HasValue) item.FlagMap = req.FlagMap.Value;
            if (req.FlagUsed.HasValue) item.FlagUsed = req.FlagUsed.Value;
            if (req.Remark != null) item.Remark = req.Remark.Trim();
            item.LogLuAt = DateTime.UtcNow;
            item.LogLuBy = Actor(ctx);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, data = item });
        });
        g.MapDelete("/inventory-secrets/{serialNo}", async (string serialNo, AppDbContext db) =>
        {
            var item = await db.InvInventorySecrets.FirstOrDefaultAsync(x => x.SerialNo == serialNo);
            if (item == null) return Results.NotFound(new { error = $"Không tìm thấy tem bí mật '{serialNo}'." });
            db.InvInventorySecrets.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { ok = true, msg = $"Đã xóa tem bí mật '{serialNo}'." });
        });

        // 15. Clean Report Wrapper cho RptSv_Rpt_InvoiceSummary_01
        app.MapGet("/api/v1/reports/invoice-summary-01", async (
            string? fromDate, string? toDate, string? mst, string? invoiceType,
            int? page, int? pageSize, ITurboBWave7Service w7) =>
        {
            var p = page is > 0 ? page.Value : 1;
            var ps = pageSize is > 0 ? pageSize.Value : 20;
            var res = await w7.GetInvoiceSummaryReportAsync(fromDate, toDate, mst, invoiceType, p, ps);
            return Results.Ok(new
            {
                totalCount = res.Paged.TotalCount,
                page = res.Paged.Page,
                pageSize = res.Paged.PageSize,
                pageCount = res.Paged.TotalPages,
                totalIssuedSum = res.TotalIssuedSum,
                totalUsedSum = res.TotalUsedSum,
                totalDelSum = res.TotalDelSum,
                items = res.Paged.Items
            });
        });

        return app;
    }

    public sealed record WarehouseUpsertReq(string? Code, string? Name, string? Address, string? Keeper);
    public sealed record UserMapInvReq(string? InvCode, string? UserCode, string? OrgIdRef, string? Remark);
    public sealed record MstAreaUpsertReq(string? AreaCode, string? AreaName, string? AreaCodeParent, int? AreaLevel, string? AreaDesc, bool? FlagActive);
    public sealed record ProvinceUpsertReq(string? ProvinceCode, string? ProvinceName, bool? FlagActive);
    public sealed record DistrictUpsertReq(string? DistrictCode, string? ProvinceCode, string? DistrictName, bool? FlagActive);
    public sealed record WardUpsertReq(string? WardCode, string? ProvinceCode, string? DistrictCode, string? WardName, bool? FlagActive);
    public sealed record GovIdTypeUpsertReq(string? GovIdType, string? GovIdTypeName, string? Remark, bool? FlagActive);
    public sealed record GovTaxIdUpsertReq(string? GovTaxId, string? GovTaxName, string? ProvinceCode, string? DistrictCode, string? GovTaxIdParent, string? GovTaxIdLevel, string? Address, string? ContactPhone, string? ContactEmail, bool? FlagActive);
    public sealed record NntUpsertReq(string? Mst, string? NntFullName, string? NntAddress, string? ProvinceCode, string? DistrictCode, string? GovTaxId, string? PresentBy, string? ContactName, string? ContactPhone, string? ContactEmail, bool? FlagActive);
    public sealed record SysUserUpsertReq(string? UserCode, string? UserName, string? EMail, string? PhoneNo, string? DepartmentCode, string? Position, string? Mst, string? FlagSysAdmin, bool? FlagActive, string? Password);
    public sealed record SysAccessUpsertReq(string? GroupCode, string? ObjectCode);
    public sealed record NotifyMapReq(string? UserCode, string? NotifyType, bool? FlagNotify);
    public sealed record InvSecretUpsertReq(string? SerialNo, string? SecretNo, string? GenTimesNo, string? Mst, string? QrSerialNo, bool? FlagMap, bool? FlagUsed, string? Remark);
}
