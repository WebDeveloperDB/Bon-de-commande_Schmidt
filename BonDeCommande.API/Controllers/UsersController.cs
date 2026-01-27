using BonDeCommande.API.Context;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly MESDbContext _context;

        public UsersController(MESDbContext context)
        {
            _context = context;
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { message = "API is working!" });
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BonDeCommande.Shared.Models.User>>> GetUsers()
        {
            var users = await _context.Users
                .Include(u => u.WorkPost)
                .Include(u => u.Site)
                .Include(u => u.Role)
                .ToListAsync();

            return Ok(users);
        }

        [HttpPost]
        public async Task<ActionResult<BonDeCommande.Shared.Models.User>> PostUser(BonDeCommande.Shared.Models.User userDto)
        {
            var user = new BonDeCommande.Shared.Models.User
            {
                Name = userDto.Name,
                Email = userDto.Email,
                RoleId = userDto.RoleId,
                WorkPostId = userDto.WorkPostId,
                SiteId = userDto.SiteId,
                IsActive = userDto.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            userDto.Id = user.Id;
            return CreatedAtAction("GetUsers", new { id = user.Id }, userDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutUser(int id, BonDeCommande.Shared.Models.User userDto)
        {
            if (id != userDto.Id)
            {
                return BadRequest();
            }

            // Retrieve existing user
            var existingUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (existingUser == null)
            {
                return NotFound();
            }

            // Update the user
            var updatedUser = new BonDeCommande.Shared.Models.User
            {
                Id = userDto.Id,
                Name = userDto.Name,
                Email = userDto.Email,
                RoleId = userDto.RoleId,
                WorkPostId = userDto.WorkPostId,
                SiteId = userDto.SiteId,
                IsActive = userDto.IsActive,
                CreatedAt = existingUser.CreatedAt,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Entry(updatedUser).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(id))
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

        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            if (_context.Users == null)
            {
                return NotFound();
            }
            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            return user;
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (_context.Users == null)
            {
                return NotFound();
            }
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return NoContent();
        }


        private bool UserExists(int id)
        {
            return (_context.Users?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}
