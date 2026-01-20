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
                    SortType = wp.SortType,
                    IsActive = wp.IsActive
                })
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<WorkPost>> GetWorkPost(int id)
        {
            if (_context.WorkPosts == null)
            {
                return NotFound();
            }
            var workPost = await _context.WorkPosts.Include(wp => wp.Site).FirstOrDefaultAsync(wp => wp.Id == id);

            if (workPost == null)
            {
                return NotFound();
            }

            return workPost;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutWorkPost(int id, WorkPost workPost)
        {
            if (id != workPost.Id)
            {
                return BadRequest();
            }

            _context.Entry(workPost).State = EntityState.Modified;
            workPost.UpdatedAt = DateTime.UtcNow;

            if (workPost.Site != null) 
            {
                _context.Entry(workPost.Site).State = EntityState.Unchanged;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!WorkPostExists(id))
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
            if (workPost.IsActive == false && workPost.Id == 0) workPost.IsActive = true; 
            
            workPost.Site = null!;

            _context.WorkPosts.Add(workPost);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetWorkPosts), new { id = workPost.Id }, workPost);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWorkPost(int id)
        {
            if (_context.WorkPosts == null)
            {
                return NotFound();
            }
            var workPost = await _context.WorkPosts.FindAsync(id);
            if (workPost == null)
            {
                return NotFound();
            }

            _context.WorkPosts.Remove(workPost);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool WorkPostExists(int id)
        {
            return (_context.WorkPosts?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}