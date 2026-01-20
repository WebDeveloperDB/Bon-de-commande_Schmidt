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
                .ToListAsync();

            var dtos = users.Select(u => new BonDeCommande.Shared.Models.User
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                RoleId = u.Role == "Administrateur" ? 1 : (u.Role == "Préparateur" ? 2 : 3),
                WorkPostId = u.WorkPostId,
                SiteId = u.SiteId,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt
            }).ToList();

            return Ok(dtos);
        }

        [HttpPost]
        public async Task<ActionResult<BonDeCommande.Shared.Models.User>> PostUser(BonDeCommande.Shared.Models.User userDto)
        {
            var user = new BonDeCommande.API.Models.User
            {
                Name = userDto.Name,
                Email = userDto.Email,
                Role = userDto.RoleId == 1 ? "Administrateur" : (userDto.RoleId == 2 ? "Préparateur" : "Utilisateur"),
                WorkPostId = userDto.WorkPostId,
                SiteId = userDto.SiteId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            userDto.Id = user.Id;
            return CreatedAtAction("GetUsers", new { id = user.Id }, userDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutUser(int id, User user)
        {
            if (id != user.Id)
            {
                return BadRequest();
            }

            // Preserve creation date
            var existingUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (existingUser != null)
            {
                user.CreatedAt = existingUser.CreatedAt;
            }

            user.UpdatedAt = DateTime.Now;

            // Ensure Navigation properties are null
            user.Role = null;
            user.WorkPost = null;
            user.Site = null;

            _context.Entry(user).State = EntityState.Modified;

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
