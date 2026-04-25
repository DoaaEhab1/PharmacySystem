using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacySystem.Data;
using PharmacySystem.DTOs;
using PharmacySystem.Models;

namespace PharmacySystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SaleInvoicesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SaleInvoicesController(ApplicationDbContext context)
        {
            _context = context;
        }
        // sell
        [HttpPost("sell")]
        public async Task<IActionResult> Sell([FromBody] SaleRequestDto dto)
        {
            //  التحقق الأولي من البيانات (Validation)
            if (dto.Items == null || !dto.Items.Any())
                return BadRequest(new { message = "الفاتورة فاضية! لازم تختار أدوية الأول." });

            //  بدأ الـ Transaction لضمان سلامة البيانات
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var pharmacist = await _context.Pharmacists.FindAsync(dto.PharmacistId);
                if (pharmacist == null)
                    return NotFound(new { message = "Pharmacist not found" });

                if (dto.CustomerId.HasValue)
                {
                    var customer = await _context.Customers.FindAsync(dto.CustomerId.Value);
                    if (customer == null)
                        return NotFound(new { message = "Customer not found" });
                }

                var saleItems = new List<SaleItem>();
                decimal totalPrice = 0;
                int totalAmount = 0;

                foreach (var item in dto.Items)
                {
                    // التأكد إن الكمية المطلوبة رقم موجب
                    if (item.Quantity <= 0)
                        return BadRequest(new { message = "الكمية لازم تكون أكبر من صفر." });

                    var medicine = await _context.Medicines.FindAsync(item.MedicineId);

                    if (medicine == null)
                        return NotFound(new { message = $"Medicine with id {item.MedicineId} not found" });
                    //لو ادوية الجدول 
                    if (medicine.IsControlled && !dto.CustomerId.HasValue)
                    {
                        return BadRequest(new
                        {
                            message = $"خطأ: الدواء ({medicine.Name}) مصنف كدواء جدول (Controlled). " +
                                      "لا يمكن إتمام البيع بدون تسجيل بيانات العميل! "
                        });
                    }
                    // التحقق من تاريخ الصلاحية
                    if (medicine.ExpiryDate < DateTime.Today)
                    {
                        return BadRequest(new
                        {
                            message = $"الدواء {medicine.Name} منتهي الصلاحية ولا يمكن بيعه! ",
                            expiryDate = medicine.ExpiryDate.ToString("yyyy-MM-dd")
                        });
                    }

                    // التحقق من توافر الكمية
                    if (medicine.Quantity < item.Quantity)
                        return BadRequest(new { message = $"الكمية غير كافية لـ {medicine.Name}. المتاح: {medicine.Quantity}" });

                    // خصم الكمية
                    medicine.Quantity -= item.Quantity;

                    decimal itemTotal = medicine.Price * item.Quantity;
                    totalPrice += itemTotal;
                    totalAmount += item.Quantity;

                    saleItems.Add(new SaleItem
                    {
                        MedicineId = item.MedicineId,
                        Item = medicine.Name,
                        Quantity = item.Quantity,
                        Price = itemTotal
                    });
                }

                var invoice = new SaleInvoice
                {
                    PharmacistId = dto.PharmacistId,
                    CustomerId = dto.CustomerId,
                    Date = DateTime.Now,
                    TotalPrice = totalPrice,
                    TotalAmount = totalAmount,
                    SaleItems = saleItems
                };

                _context.SaleInvoices.Add(invoice);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                
                return Ok(new
                {
                    message = "Sale completed successfully ",
                    invoiceId = invoice.Id,
                    pharmacistName = pharmacist.Name,
                    date = invoice.Date.ToString("yyyy-MM-dd HH:mm"),
                    items = saleItems.Select(s => new
                    {
                        medicineName = s.Item,
                        quantity = s.Quantity,
                        itemTotal = s.Price,
                        
                    }),
                    totalInvoicePrice = totalPrice
                });
            }
            catch (Exception ex)
            {
                //  في حالة حدوث أي خطأ، نلغي كل التعديلات (Rollback)
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "حصل خطأ غير متوقع أثناء عملية البيع.", error = ex.Message });
            }
        
        }

        [HttpGet("daily-report")]
        public async Task<IActionResult> GetDailyReport()
        {
            var today = DateTime.Today;

            //  سحب فواتير اليوم فقط من الداتابيز
            var dailyInvoices = await _context.SaleInvoices
                .Where(i => i.Date.Date == today)
                .ToListAsync();

            var totalSales = dailyInvoices.Sum(i => i.TotalPrice);
            var invoicesCount = dailyInvoices.Count;

            return Ok(new
            {
                reportName = "Daily Sales Summary",
                date = today.ToString("yyyy-MM-dd"),
                totalRevenue = totalSales,   
                totalInvoices = invoicesCount,   
                currency = "EGP"   
            });
        }

        // GET: api/SaleInvoices
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SaleInvoice>>> GetSaleInvoices()
        {
            return await _context.SaleInvoices.ToListAsync();
        }

        // GET: api/SaleInvoices/5
        [HttpGet("{id}")]
        public async Task<ActionResult<SaleInvoice>> GetSaleInvoice(int id)
        {
            var saleInvoice = await _context.SaleInvoices.FindAsync(id);

            if (saleInvoice == null)
            {
                return NotFound();
            }

            return saleInvoice;
        }
        
    }
}
