using Microsoft.EntityFrameworkCore;
using PharmacySystem.Models;
namespace PharmacySystem.Data;
public class ApplicationDbContext: DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }
    public DbSet<Medicine> Medicines { get; set; }
    public DbSet<Pharmacist> Pharmacists { get; set; }
    public DbSet<Manager> Managers { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<SaleInvoice> SaleInvoices { get; set; }
    public DbSet<SaleItem> SaleItems { get; set; }
}

