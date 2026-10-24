using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniWMS.Data;

namespace MiniWMS.Models.Port;

/// <summary>
/// port 1:1 Mst_InvOutType.cs — Mst_InvOutType.
/// Cột lấy theo model nguồn D:\idocNet\2020.3.Skycic.Inventory\Dev\V10\idn.Skycic.Inventory.Common\Models\Mst_InvOutType.cs:9-26
/// và DDL migration D:\idocNet\2020.3.Skycic.Inventory\Dev\V10.ForEQR\V10.ForEQR\05.Refs\Migrate\ReleaseFolder\20210920.z11.InsertInto.Mst_InvInType.sql:26-35.
/// PK nguồn: (OrgID, InvOutType) theo join/distinct MasterData.cs:6889-6900, 6938-6939.
/// </summary>
public class Mst_InvOutType
{
    public string OrgID { get; set; } = "";
    public string InvOutType { get; set; } = "";
    public string? NetworkID { get; set; }
    public string? InvOutTypeName { get; set; }
    public string? FlagActive { get; set; } = "1";
    public string? FlagStatistic { get; set; } = "1";
    public DateTime? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

public class Mst_InvOutTypeConfiguration : IEntityTypeConfiguration<Mst_InvOutType>
{
    public void Configure(EntityTypeBuilder<Mst_InvOutType> b)
    {
        b.ToTable("Mst_InvOutType");
        b.HasKey(x => new { x.OrgID, x.InvOutType });
        b.Property(x => x.OrgID).HasMaxLength(50);
        b.Property(x => x.InvOutType).HasMaxLength(50);
        b.Property(x => x.NetworkID).HasMaxLength(50);
        b.Property(x => x.InvOutTypeName).HasMaxLength(255);
        b.Property(x => x.FlagActive).HasMaxLength(10);
        b.Property(x => x.FlagStatistic).HasMaxLength(10);
        b.Property(x => x.LogLUBy).HasMaxLength(50);
    }
}

/// <summary>
/// Seed demo Mst_InvOutType (Order = 77 — danh mục loại xuất kho). Idempotent.
/// </summary>
public class Mst_InvOutTypeSeeder : IPortSeeder
{
    public int Order => 77;

    public async Task SeedAsync(AppDbContext db)
    {
        if (await db.Set<Mst_InvOutType>().AnyAsync()) return;

        var networkID = "1001";
        var logTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var logBy = "seed";

        db.Set<Mst_InvOutType>().AddRange(
            new Mst_InvOutType { OrgID = "0", InvOutType = "A", NetworkID = networkID, InvOutTypeName = "Loại xuất 0-A", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy },
            new Mst_InvOutType { OrgID = "O01", InvOutType = "A", NetworkID = networkID, InvOutTypeName = "Loại xuất O01-A", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy },
            new Mst_InvOutType { OrgID = "O01", InvOutType = "B", NetworkID = networkID, InvOutTypeName = "Loại xuất O01-B", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy },
            new Mst_InvOutType { OrgID = "O01", InvOutType = "C", NetworkID = networkID, InvOutTypeName = "Loại xuất O01-C", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy },
            new Mst_InvOutType { OrgID = "O02", InvOutType = "A", NetworkID = networkID, InvOutTypeName = "Loại xuất O02-A", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy },
            new Mst_InvOutType { OrgID = "O02", InvOutType = "D", NetworkID = networkID, InvOutTypeName = "Loại xuất O02-D", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy },
            new Mst_InvOutType { OrgID = "O03", InvOutType = "A", NetworkID = networkID, InvOutTypeName = "Loại xuất O03-A", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = logTime, LogLUBy = logBy }
        );
        await db.SaveChangesAsync();
    }
}
