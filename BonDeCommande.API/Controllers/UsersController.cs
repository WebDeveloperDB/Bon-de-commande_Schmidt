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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers()
        {
            if (_context.Users == null)
            {
                return NotFound();
            }
            return await _context.Users
                .Include(u => u.Role)
                .Include(u => u.WorkPost)
                .Include(u => u.Site)
                .ToListAsync();
        }
        [HttpPost]
        public async Task<ActionResult<User>> PostUser(User user)
        {
            if (_context.Users == null)
            {
                return Problem("Entity set 'MESDbContext.Users'  is null.");
            }
            
            // Set defaults
            user.CreatedAt = DateTime.Now;
            user.UpdatedAt = DateTime.Now;

            // Ensure Navigation properties are null so EF doesn't try to create them
            user.Role = null; 
            user.WorkPost = null;
            user.Site = null; 

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetUsers", new { id = user.Id }, user);
        }
    }
}
