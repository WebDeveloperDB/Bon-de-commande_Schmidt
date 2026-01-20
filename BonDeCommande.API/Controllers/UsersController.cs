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
        public async Task<ActionResult<IEnumerable<BonDeCommande.Shared.Models.User>>> GetUsers()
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
            userDto.Id = user.Id;
            return CreatedAtAction("GetUsers", new { id = user.Id }, userDto);
        }
    }
}
