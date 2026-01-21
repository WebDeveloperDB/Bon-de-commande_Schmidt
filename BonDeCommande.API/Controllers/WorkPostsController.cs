using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniExcelLibs;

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

        [HttpPost("import")]
        public async Task<IActionResult> ImportWorkPosts(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Fichier non fourni ou vide.");

            try
            {
                var stream = file.OpenReadStream();
                var rows = stream.Query(useHeaderRow: true).Cast<IDictionary<string, object>>().ToList();

                if (rows == null || !rows.Any())
                    return BadRequest("Fichier vide ou format incorrect.");

                int added = 0;
                int updated = 0;

                string GetValue(IDictionary<string, object> r, string key)
                {
                    if (r.ContainsKey(key) && r[key] != null) return r[key].ToString()!;
                    return string.Empty;
                }

                var allSites = await _context.Sites.ToListAsync();
                var defaultSiteId = allSites.FirstOrDefault()?.Id ?? 0;

                foreach (var row in rows)
                {
                    string postCharge = GetValue(row, "Poste de charge");
                    if (postCharge.Length > 100) postCharge = postCharge.Substring(0, 100);

                    string designation = GetValue(row, "Désignation");
                    if (string.IsNullOrEmpty(designation)) designation = GetValue(row, "Designation");
                    if (designation.Length > 100) designation = designation.Substring(0, 100);

                    if (string.IsNullOrWhiteSpace(postCharge)) continue;

                    string? phone = GetValue(row, "Téléphone");
                    if (phone != null && phone.Length > 100) phone = phone.Substring(0, 100);

                    string? email = GetValue(row, "Email");
                    if (email != null && email.Length > 50) email = email.Substring(0, 50);

                    string? sortType = GetValue(row, "Type de tri");
                    if (sortType != null && sortType.Length > 50) sortType = sortType.Substring(0, 50);

                    string? siteName = GetValue(row, "Site");

                    int finalSiteId = defaultSiteId;
                    if (!string.IsNullOrWhiteSpace(siteName))
                    {
                        var site = allSites.FirstOrDefault(s => s.Name.Equals(siteName, StringComparison.OrdinalIgnoreCase) || s.Code.Equals(siteName, StringComparison.OrdinalIgnoreCase));
                        if (site != null) finalSiteId = site.Id;
                    }

                    var existingPost = await _context.WorkPosts
                        .FirstOrDefaultAsync(p => p.PostCharge == postCharge);

                    if (existingPost != null)
                    {
                        existingPost.Designation = designation;
                        if (!string.IsNullOrEmpty(phone)) existingPost.Phone = phone;
                        if (!string.IsNullOrEmpty(email)) existingPost.Email = email;
                        if (!string.IsNullOrEmpty(sortType)) existingPost.SortType = sortType;
                        
                        if (!string.IsNullOrWhiteSpace(siteName)) 
                        {
                             existingPost.SiteId = finalSiteId;
                        }

                        existingPost.UpdatedAt = DateTime.UtcNow;
                        updated++;
                    }
                    else
                    {
                        var newPost = new WorkPost
                        {
                            PostCharge = postCharge,
                            Designation = designation,
                            Phone = phone ?? string.Empty,
                            Email = email,
                            SortType = sortType,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow,
                            SiteId = finalSiteId
                        };
                        _context.WorkPosts.Add(newPost);
                        added++;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur lors de l'import : {ex.Message}");
            }
        }

        private bool WorkPostExists(int id)
        {
            return (_context.WorkPosts?.Any(e => e.Id == id)).GetValueOrDefault();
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

        [HttpPost("import")]
        public async Task<IActionResult> ImportWorkPosts(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Fichier non fourni ou vide.");

            try
            {
                var stream = file.OpenReadStream();
                var rows = stream.Query(useHeaderRow: true).Cast<IDictionary<string, object>>().ToList();

                if (rows == null || !rows.Any())
                    return BadRequest("Fichier vide ou format incorrect.");

                int added = 0;
                int updated = 0;

                string GetValue(IDictionary<string, object> r, string key)
                {
                    if (r.ContainsKey(key) && r[key] != null) return r[key].ToString()!;
                    return string.Empty;
                }

                var allSites = await _context.Sites.ToListAsync();
                var defaultSiteId = allSites.FirstOrDefault()?.Id ?? 0;

                foreach (var row in rows)
                {
                    string postCharge = GetValue(row, "Poste de charge");
                    if (postCharge.Length > 100) postCharge = postCharge.Substring(0, 100);

                    string designation = GetValue(row, "Désignation");
                    if (string.IsNullOrEmpty(designation)) designation = GetValue(row, "Designation");
                    if (designation.Length > 100) designation = designation.Substring(0, 100);

                    if (string.IsNullOrWhiteSpace(postCharge)) continue;

                    string? phone = GetValue(row, "Téléphone");
                    if (phone != null && phone.Length > 100) phone = phone.Substring(0, 100);

                    string? email = GetValue(row, "Email");
                    if (email != null && email.Length > 50) email = email.Substring(0, 50);

                    string? sortType = GetValue(row, "Type de tri");
                    if (sortType != null && sortType.Length > 50) sortType = sortType.Substring(0, 50);

                    string? siteName = GetValue(row, "Site");

                    int finalSiteId = defaultSiteId;
                    if (!string.IsNullOrWhiteSpace(siteName))
                    {
                        var site = allSites.FirstOrDefault(s => s.Name.Equals(siteName, StringComparison.OrdinalIgnoreCase) || s.Code.Equals(siteName, StringComparison.OrdinalIgnoreCase));
                        if (site != null) finalSiteId = site.Id;
                    }

                    var existingPost = await _context.WorkPosts
                        .FirstOrDefaultAsync(p => p.PostCharge == postCharge);

                    if (existingPost != null)
                    {
                        existingPost.Designation = designation;
                        if (!string.IsNullOrEmpty(phone)) existingPost.Phone = phone;
                        if (!string.IsNullOrEmpty(email)) existingPost.Email = email;
                        if (!string.IsNullOrEmpty(sortType)) existingPost.SortType = sortType;
                        
                        if (!string.IsNullOrWhiteSpace(siteName)) 
                        {
                             existingPost.SiteId = finalSiteId;
                        }

                        existingPost.UpdatedAt = DateTime.UtcNow;
                        updated++;
                    }
                    else
                    {
                        var newPost = new WorkPost
                        {
                            PostCharge = postCharge,
                            Designation = designation,
                            Phone = phone ?? string.Empty,
                            Email = email,
                            SortType = sortType,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow,
                            SiteId = finalSiteId
                        };
                        _context.WorkPosts.Add(newPost);
                        added++;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur lors de l'import : {ex.Message}");
            }
        }

        private bool WorkPostExists(int id)
        {
            return (_context.WorkPosts?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}