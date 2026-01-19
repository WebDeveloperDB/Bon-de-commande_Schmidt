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
            
            var users = await _context.Users
                .Include(u => u.WorkPost)
                .ThenInclude(wp => wp != null ? wp.Site : null)
                .Include(u => u.Site)
                .ToListAsync();

            var userDtos = users.Select(u => new User
            {
                Id = u.Id,
                Name = u.Name,
                Email = u.Email,
                RoleId = u.Role == "Administrateur" ? 1 : u.Role == "Préparateur" ? 2 : u.Role == "Gestionnaire" ? 3 : 4,
                Role = new Role { Id = u.Role == "Administrateur" ? 1 : 2, Name = u.Role },
                WorkPostId = u.WorkPostId,
                WorkPost = u.WorkPost != null ? new WorkPost { Id = u.WorkPost.Id, Name = u.WorkPost.Name } : null,
                SiteId = u.SiteId,
                Site = u.Site != null ? new Site { Id = u.Site.Id, Name = u.Site.Name } : null,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt
            }).ToList();

            return Ok(userDtos);
        }

        [HttpPost]
        public async Task<ActionResult<User>> PostUser(User userDto)
        {
            if (_context.Users == null)
            {
                return Problem("Entity set 'MESDbContext.Users' is null.");
            }
            
            var user = new BonDeCommande.API.Models.User
            {
                Name = userDto.Name,
                Email = userDto.Email,
                Role = userDto.Role?.Name ?? "Utilisateur",
                WorkPostId = userDto.WorkPostId,
                SiteId = userDto.SiteId,
                IsActive = userDto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetUsers", new { id = user.Id }, userDto);
        }
    }
}
