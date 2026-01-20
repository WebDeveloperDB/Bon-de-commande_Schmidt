using BonDeCommande.API.Context;
using BonDeCommande.API.Data;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ApiUser = BonDeCommande.API.Models.User;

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
                .Include(u => u.Site)
                .ToListAsync();

            var result = users.Select(MapToSharedUser).ToList();
            return Ok(result);
        }
        [HttpPost]
        public async Task<ActionResult<User>> PostUser(User user)
        {
            if (_context.Users == null)
            {
                return Problem("Entity set 'MESDbContext.Users'  is null.");
            }

            var role = RoleCatalog.FindById(user.RoleId) ?? RoleCatalog.FindByName(user.Role?.Name);
            var roleName = role?.Name ?? "Utilisateur";

            var entity = new ApiUser
            {
                Name = user.Name,
                Email = user.Email,
                Role = roleName,
                WorkPostId = user.WorkPostId,
                SiteId = user.SiteId,
                IsActive = user.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Users.Add(entity);
            await _context.SaveChangesAsync();

            if (entity.WorkPostId.HasValue)
            {
                entity.WorkPost = await _context.WorkPosts.FindAsync(entity.WorkPostId.Value);
            }

            if (entity.SiteId.HasValue)
            {
                entity.Site = await _context.Sites.FindAsync(entity.SiteId.Value);
            }

            var result = MapToSharedUser(entity);
            return CreatedAtAction("GetUsers", new { id = result.Id }, result);
        }

        private static User MapToSharedUser(ApiUser user)
        {
            var role = RoleCatalog.FindByName(user.Role);

            return new User
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                RoleId = role?.Id ?? 0,
                Role = role,
                WorkPostId = user.WorkPostId,
                WorkPost = user.WorkPost == null ? null : new WorkPost
                {
                    Id = user.WorkPost.Id,
                    Name = user.WorkPost.Name
                },
                SiteId = user.SiteId,
                Site = user.Site == null ? null : new Site
                {
                    Id = user.Site.Id,
                    Name = user.Site.Name
                },
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };
        }
    }
}
