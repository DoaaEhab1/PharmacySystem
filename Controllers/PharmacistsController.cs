using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacySystem.Data;
using PharmacySystem.DTOs;
using PharmacySystem.Models;
using PharmacySystem.Services;

namespace PharmacySystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Manager")]
    public class PharmacistsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly AuthService _authService;
     
        public PharmacistsController(ApplicationDbContext context, AuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult> Login(LoginDto loginDto)
        {
            // البحث عن الصيدلي بمطابقة اليوزر نيم والباسورد
            var pharmacist = await _context.Pharmacists
                .FirstOrDefaultAsync(p => p.UserName == loginDto.Name && p.Password == loginDto.Password);

            if (pharmacist == null)
            {
                return Unauthorized("Incorrect username or password");
            }

            //   اللي عملناها
            var token = _authService.CreateToken(pharmacist);

            // إرجاع التوكن لليوزر
            return Ok(new { token = token });
        }
        // GET: api/Pharmacists
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Pharmacist>>> GetPharmacists()
        {
            return await _context.Pharmacists.ToListAsync();
        }

        // GET: api/Pharmacists/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Pharmacist>> GetPharmacist(int id)
        {
            var pharmacist = await _context.Pharmacists.FindAsync(id);

            if (pharmacist == null)
            {
                return NotFound();
            }

            return pharmacist;
        }

        // PUT: api/Pharmacists/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutPharmacist(int id, Pharmacist pharmacist)
        {
            if (id != pharmacist.Id)
            {
                return BadRequest();
            }

            _context.Entry(pharmacist).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PharmacistExists(id))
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

        // POST: api/Pharmacists
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Pharmacist>> PostPharmacist(Pharmacist pharmacist)
        {
            _context.Pharmacists.Add(pharmacist);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetPharmacist", new { id = pharmacist.Id }, pharmacist);
        }

        // DELETE: api/Pharmacists/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePharmacist(int id)
        {
            var pharmacist = await _context.Pharmacists.FindAsync(id);
            if (pharmacist == null)
            {
                return NotFound();
            }

            _context.Pharmacists.Remove(pharmacist);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool PharmacistExists(int id)
        {
            return _context.Pharmacists.Any(e => e.Id == id);
        }
    }
}
