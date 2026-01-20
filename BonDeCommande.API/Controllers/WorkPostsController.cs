using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Authorization;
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
            return await _context.WorkPosts
                .Include(wp => wp.Site)
                .Select(wp => new WorkPost
                {
                    Id = wp.Id,
                    PostCharge = wp.PostCharge,
                    Designation = wp.Designation,
                    SiteId = wp.SiteId,
                    Site = wp.Site,
                    Phone = wp.Phone,
                    Email = wp.Email, 
                    SortType = wp.SortType
                })
                .ToListAsync();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<WorkPost>> PostWorkPost(WorkPost workPost)
        {
            if (string.IsNullOrWhiteSpace(workPost.PostCharge))
            {
                return BadRequest("Le poste de charge est obligatoire");
            }

            workPost.CreatedAt = DateTime.UtcNow;
            workPost.UpdatedAt = DateTime.UtcNow;
            workPost.IsActive = true;
            
            workPost.Site = null!;

            _context.WorkPosts.Add(workPost);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetWorkPosts), new { id = workPost.Id }, workPost);
        }
    }
}