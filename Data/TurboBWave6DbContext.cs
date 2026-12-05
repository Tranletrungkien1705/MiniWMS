using Microsoft.EntityFrameworkCore;
using MiniWMS.Models;

namespace MiniWMS.Data;

/// <summary>
/// Phần mở rộng <see cref="AppDbContext"/> cho Turbo-B Wave 6 — tách file hạn chế xung đột merge về <c>master</c>.
/// </summary>
public partial class AppDbContext
{
    // MstCustomerInAreas, MstProvinces, MstDistricts đã khai báo trong AppDbContext.cs
    public DbSet<MstArea> MstAreas => Set<MstArea>();
    public DbSet<InvoiceTempInvoice> InvoiceTempInvoices => Set<InvoiceTempInvoice>();
}
