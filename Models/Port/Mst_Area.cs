using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniWMS.Data;

namespace MiniWMS.Models.Port;

/// <summary>
/// Entity Mst_Area — danh mục khu vực kho.
/// Nguồn: Mst_Area (Dev\V10\idn.Skycic.Inventory.Biz\CustomerCentrer\Customer.cs:6215, 6255).
/// PK: composite (OrgID, AreaCode) theo SQL join t.OrgID=mo.OrgID and t.AreaCode=mo.AreaCode (:6256-6257)
///     và select distinct mo.OrgID, mo.AreaCode (:6212-6213).
/// </summary>
public class Mst_Area
{
    public string OrgID { get; set; } = "";
    public string AreaCode { get; set; } = "";
    public string? NetworkID { get; set; }
    public string? AreaName { get; set; }
    public string? AreaDesc { get; set; }
    public string? AreaCodeParent { get; set; }
    public string? FlagActive { get; set; }

    // GAP: Cột audit thông dụng của nguồn; DDL không có trong excerpt nên khai nhận diện nullable
    public string? LogLUBy { get; set; }
    public DateTime? LogLUDTimeUTC { get; set; }
}

public class Mst_AreaConfiguration : IEntityTypeConfiguration<Mst_Area>
{
    public void Configure(EntityTypeBuilder<Mst_Area> builder)
    {
        builder.ToTable("Mst_Area");
        builder.HasKey(x => new { x.OrgID, x.AreaCode });
    }
}

/// <summary>
/// Seeder mẫu Mst_Area (Order => 58 chưa dùng trong dải 10-99).
/// Idempotent, seed 3 dòng theo bảng P2 đề bài #274.
/// </summary>
public class Mst_AreaSeeder : IPortSeeder
{
    public int Order => 58;

    public async Task SeedAsync(AppDbContext db)
    {
        var list = new List<Mst_Area>
        {
            new()
            {
                OrgID = "O01",
                NetworkID = "1001",
                AreaCode = "KV01",
                AreaName = "Khu vực 1",
                AreaDesc = "Mô tả 1",
                AreaCodeParent = null,
                FlagActive = "1"
            },
            new()
            {
                OrgID = "O01",
                NetworkID = "1001",
                AreaCode = "KV02",
                AreaName = "Khu vực 2",
                AreaDesc = "Mô tả 2",
                AreaCodeParent = "KV01",
                FlagActive = "0"
            },
            new()
            {
                OrgID = "O02",
                NetworkID = "1001",
                AreaCode = "KV03",
                AreaName = "Khu vực 3",
                AreaDesc = "Mô tả 3",
                AreaCodeParent = null,
                FlagActive = "1"
            }
        };

        foreach (var item in list)
        {
            var existing = await db.Set<Mst_Area>()
                .FirstOrDefaultAsync(x => x.OrgID == item.OrgID && x.AreaCode == item.AreaCode);
            if (existing == null)
            {
                db.Set<Mst_Area>().Add(item);
            }
        }

        await db.SaveChangesAsync();
    }
}
