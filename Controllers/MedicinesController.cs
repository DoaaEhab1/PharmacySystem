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
    public class MedicinesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MedicinesController(ApplicationDbContext context)
        {
            _context = context;
        }
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<Medicine>>> SearchByName([FromQuery] string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest(new { message = "Please enter Medicine Name " });
            }

            var medicines = await _context.Medicines
                .Where(m => m.Name.ToLower().Contains(name.ToLower()))
                .Select(m => new {
                    m.Id,
                    m.Name,
                    m.Category,
                    m.Price,
                    m.Quantity,
                    status = m.Quantity > 0 ? "Available " : "Out of Stock "
                })
                .ToListAsync();

            // 3. لو مالقاش نتائج
            if (!medicines.Any())
            {
                return NotFound(new { message = $"Sorry, there is no Medicine by that name '{name}'" });
            }

            return Ok(medicines);
        }
        //GetShortageMedicines
        [HttpGet("shortage")]
        public async Task<IActionResult> GetShortageMedicines()
        {
            
            var shortageList = await _context.Medicines
                .Where(m => m.Quantity < 5)
                .Select(m => new
                {
                    medicineName = m.Name,
                    currentQuantity = m.Quantity,
                    category = m.Category,
                    unitPrice = m.Price,
                    // تحديد الحالة بناءً على الكمية
                    status = m.Quantity == 0 ? "Out of Stock " : "Low Stock ",
                    lastPrice = m.Price
                })
                .ToListAsync();

            return Ok(new
            {
                reportDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                totalShortageItems = shortageList.Count,
                items = shortageList
            });
        }
        //GetExpiryReport
        [HttpGet("expiry-report")]
        public async Task<IActionResult> GetExpiryReport()
        {
            var today = DateTime.Today;
            var threeMonthsFromNow = today.AddMonths(3);

            var allItems = await _context.Medicines
                .Where(m => m.ExpiryDate <= threeMonthsFromNow)
                .OrderBy(m => m.ExpiryDate)
                .Select(m => new
                {
                    medicineName = m.Name,
                    expiryDate = m.ExpiryDate,
                    currentQuantity = m.Quantity,
                    category = m.Category,
                    remainingDays = (m.ExpiryDate - today).Days
                })
                .ToListAsync();

            var expiredMedicines = allItems
                .Where(x => x.expiryDate < today)
                .Select(x => new {
                    x.medicineName,
                    expiryDate = x.expiryDate.ToString("yyyy-MM-dd"),
                    status = "Expired ",
                    daysPassed = Math.Abs(x.remainingDays), // عدد الأيام التي مرت منذ انتهاء الصلاحية
                    x.currentQuantity,
                    x.category
                }).ToList();

            var nearExpiryMedicines = allItems
                .Where(x => x.expiryDate >= today)
                .Select(x => new {
                    x.medicineName,
                    expiryDate = x.expiryDate.ToString("yyyy-MM-dd"),
                    status = x.remainingDays <= 30 ? "Critical Warning " : "Upcoming Expiry ",
                    daysLeft = x.remainingDays,
                    x.currentQuantity,
                    x.category
                }).ToList();
            
            return Ok(new
            {
                reportDate = today.ToString("yyyy-MM-dd"),
                summary = new
                {
                    totalExpired = expiredMedicines.Count,
                    totalNearExpiry = nearExpiryMedicines.Count
                },
                // الادويه اللي المنتهية خلاص
                expiredList = expiredMedicines,

                // الادويه اللي هتنتهي قريب
                nearExpiryList = nearExpiryMedicines,

                message = (expiredMedicines.Any() || nearExpiryMedicines.Any())
                    ? "There are expired or near-expiry medications."
                    : "All medications are safe."
            });
        }

        // GET: api/Medicines
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetMedicines()
        {
            return await _context.Medicines.ToListAsync();
        }

        // GET: api/Medicines/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Medicine>> GetMedicine(int id)
        {
            var medicine = await _context.Medicines.FindAsync(id);

            if (medicine == null)
            {
                return NotFound();
            }

            return medicine;
        }

        // PUT: api/Medicines/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutMedicine(int id, Medicine medicine)
        {
            if (id != medicine.Id)
            {
                return BadRequest();
            }

            _context.Entry(medicine).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MedicineExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/Medicines
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Medicine>> PostMedicine(Medicine medicine)
        {
            _context.Medicines.Add(medicine);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetMedicine", new { id = medicine.Id }, medicine);
        }

        // DELETE: api/Medicines/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMedicine(int id)
        {
            var medicine = await _context.Medicines.FindAsync(id);
            if (medicine == null)
            {
                return NotFound();
            }

            _context.Medicines.Remove(medicine);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool MedicineExists(int id)
        {
            return _context.Medicines.Any(e => e.Id == id);
        }
    }
}
