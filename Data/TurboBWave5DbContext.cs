using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Phần mở rộng <see cref="AppDbContext"/> cho Turbo-B Wave 5 — tách file hạn chế xung đột merge về <c>master</c>.
/// </summary>
public partial class AppDbContext
{
    // MstGovIdTypes, PrdBoms, InvCostPriceHists đã khai báo trong AppDbContext.cs
    public DbSet<CustomerDynamicField> CustomerDynamicFields => Set<CustomerDynamicField>();
    public DbSet<MstPart> MstParts => Set<MstPart>();
}
