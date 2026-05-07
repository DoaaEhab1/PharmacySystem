using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacySystem.Data;
using PharmacySystem.Models;

namespace PharmacySystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BackupController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BackupController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("export")]
        public async Task<IActionResult> ExportBackup()
        {
            var medicines = await _context.Medicines
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.Category,
                    m.Price,
                    m.Quantity,
                    m.NumberOfStrips,
                    m.RemainingStrips,
                    m.IsControlled,
                    expiryDate = m.ExpiryDate.ToString("yyyy-MM-dd")
                }).ToListAsync();

            var customers = await _context.Customers
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    
                }).ToListAsync();

            var pharmacists = await _context.Pharmacists
                .Select(p => new
                {
                    p.Id,
                    p.Name
                }).ToListAsync();

            var invoices = await _context.SaleInvoices
             .Include(i => i.SaleItems)
             .Select(i => new
             {
                 i.Id,
                 i.PharmacistId,
                 i.CustomerId,
                 date = i.Date.ToString("yyyy-MM-dd HH:mm"),
                 i.TotalPrice,
                 i.TotalAmount,
                items = i.SaleItems.Select(s => new
                {
                  s.MedicineId,
                  s.Item,
                  s.Quantity,
                  s.Price
                })
             }).ToListAsync();

            var backup = new
            {
                exportDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                medicines,
                customers,
                pharmacists,
                invoices
            };

            var json = System.Text.Json.JsonSerializer.Serialize(backup, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });

            var fileName = $"PharmacyBackup_{DateTime.Now:yyyyMMdd_HHmm}.json";
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);

            return File(bytes, "application/json", fileName);
        }
    }
}