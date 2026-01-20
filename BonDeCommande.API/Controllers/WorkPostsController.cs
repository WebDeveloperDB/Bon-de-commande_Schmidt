using BonDeCommande.API.Context;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WorkPostsController : ControllerBase
    {
        private readonly MESDbContext _context;

        public WorkPostsController(MESDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<WorkPost>>> GetWorkPosts()
        {
            if (_context.WorkPosts == null)
            {
                return NotFound();
            }

          
            var workPostsFromDb = await _context.WorkPosts
                .Include(wp => wp.Site)
                .ToListAsync();

           
            var workPostDtos = workPostsFromDb.Select(wp => new WorkPost
            {
                Id = wp.Id,
                Name = wp.Name,
                SiteId = wp.SiteId,
                SiteName = wp.Site?.Name ?? string.Empty,
                SiteCode = wp.Site?.Code ?? string.Empty,
                Type = wp.Type,
                IsActive = wp.IsActive,
                CreatedAt = wp.CreatedAt,
                UpdatedAt = wp.UpdatedAt
            }).ToList();

            return Ok(workPostDtos);
        }
    }
}