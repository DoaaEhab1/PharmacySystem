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
    public class ReturnController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReturnController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("process")]
        public async Task<IActionResult> ProcessReturn([FromBody] ReturnRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.MedicineName))
                return BadRequest(new { message = "Medicine name is required" });

            if (dto.Quantity <= 0)
                return BadRequest(new { message = "Quantity must be greater than zero" });

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var medicine = await _context.Medicines
                    .FirstOrDefaultAsync(m => m.Name.ToLower() == dto.MedicineName.ToLower());

                if (medicine == null)
                    return NotFound(new { message = $"Medicine '{dto.MedicineName}' not found" });

                bool isReturnByStrip = dto.Unit?.ToLower().Contains("strip") == true;

                if (isReturnByStrip && medicine.NumberOfStrips <= 0)
                    return BadRequest(new { message = $"Medicine ({medicine.Name}) has no strip info defined." });

                // إضافة الكمية للمخزن
                if (isReturnByStrip)
                {
                    int totalStripsInStock = (medicine.Quantity * medicine.NumberOfStrips) + medicine.RemainingStrips;
                    int newTotalStrips = totalStripsInStock + dto.Quantity;
                    medicine.Quantity = newTotalStrips / medicine.NumberOfStrips;
                    medicine.RemainingStrips = newTotalStrips % medicine.NumberOfStrips;
                }
                else
                {
                    medicine.Quantity += dto.Quantity;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Return processed successfully",
                    medicineName = medicine.Name,
                    unit = dto.Unit,
                    returnedQuantity = dto.Quantity,
                    newStockQuantity = medicine.Quantity,
                    remainingStrips = medicine.RemainingStrips
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }
    }
}