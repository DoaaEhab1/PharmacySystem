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
        //search
        // البحث عن الأدوية المتاحة للبيع فقط
        [HttpGet("search-medicines")]
        public async Task<IActionResult> SearchMedicines([FromQuery] string Name)
        {
            if (string.IsNullOrWhiteSpace(Name))
                return BadRequest(new { message = "Please enter Item name " });

            var today = DateTime.Today;

            var results = await _context.Medicines
                .Where(m => m.Name.Contains(Name) 
                         && m.Quantity > 0         
                         && m.ExpiryDate >= today) 
                .OrderBy(m => m.ExpiryDate)        // ترتيب بالأقرب للانتهاء عشان يبيعه الأول
                .Select(m => new
                {
                    m.Id,
                    medicineName = m.Name,
                    m.Price,
                    availableQuantity = m.Quantity,
                    expiryDate = m.ExpiryDate.ToString("yyyy-MM-dd"),
                    isControlled = m.IsControlled, 
                    category = m.Category
                })
                .Take(15) // نرجع أول 15 نتيجة بس علشان سرعة الأداء
                .ToListAsync();

            return Ok(results);
        }
        // sell
        [HttpPost("sell")]
        public async Task<IActionResult> Sell([FromBody] SaleRequestDto dto)
        {
            //  التحقق الأولي من البيانات (Validation)
            if (dto.Items == null || !dto.Items.Any())
                return BadRequest(new { message = "The bill is empty! You need to choose medications first" });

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
                        return BadRequest(new { message = "The quantity must be greater than zero " });

                    var medicine = await _context.Medicines.FindAsync(item.MedicineId);

                    if (medicine == null)
                        return NotFound(new { message = $"Medicine with id {item.MedicineId} not found" });
                    //لو ادوية الجدول 
                    if (medicine.IsControlled && !dto.CustomerId.HasValue)
                    {
                        return BadRequest(new
                        {
                            message = $"Incorrect: medication ({medicine.Name}) Classified as a controlled drug " +
                                      "The sale cannot be completed without registering the customer's details! "
                        });
                    }
                    // التحقق من تاريخ الصلاحية
                    if (medicine.ExpiryDate < DateTime.Today)
                    {
                        return BadRequest(new
                        {
                            message = $"drug {medicine.Name} Expired and cannot be sold! ",
                            expiryDate = medicine.ExpiryDate.ToString("yyyy-MM-dd")
                        });
                    }
                    bool isSellByStrip = item.Unit?.ToLower() == "strip" == true;

                    if (isSellByStrip && medicine.NumberOfStrips <= 0)
                        return BadRequest(new { message = $"Medicine ({medicine.Name}) has no strip info defined." });
                    // التحقق من توافر الكمية
                    int stripsDemanded = isSellByStrip
                       ? item.Quantity : item.Quantity * medicine.NumberOfStrips;
                    // حساب إجمالي الشرايط المتاحة (علب × شرايط في العلبة + شرايط متبقية)
                    int totalStripsInStock = (medicine.Quantity * medicine.NumberOfStrips) + medicine.RemainingStrips;

                    if (totalStripsInStock < stripsDemanded)
                        return BadRequest(new { message = $"Insufficient stock for {medicine.Name}. Available strips: {totalStripsInStock}" });

                    // خصم من المخزن
                    if (isSellByStrip)
                    {
                        int newTotalStrips = totalStripsInStock - item.Quantity;
                        medicine.Quantity = newTotalStrips / medicine.NumberOfStrips;         // العلب الكاملة المتبقية
                        medicine.RemainingStrips = newTotalStrips % medicine.NumberOfStrips;  // الشرايط الكسر
                    }
                    else
                    {
                        medicine.Quantity -= item.Quantity; // بيع بالعلبة عادي
                    }
                    decimal itemTotal = isSellByStrip
                        ? (medicine.Price / medicine.NumberOfStrips) * item.Quantity
                        : medicine.Price * item.Quantity;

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
                return StatusCode(500, new { message = "An unexpected error occurred during the sale process.", error = ex.Message });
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
