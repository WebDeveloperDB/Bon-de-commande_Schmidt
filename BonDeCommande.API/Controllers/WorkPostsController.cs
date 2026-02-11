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
                    Secteur = wp.Secteur,
                    Atelier = wp.Atelier,
                    Section = wp.Section,
                    Atelier2 = wp.Atelier2,
                    TypePoste = wp.TypePoste,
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

        [HttpPost("import-preview")]
        public async Task<ActionResult<ImportPreviewDto>> ImportPreview(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Fichier non fourni ou vide.");

            try
            {
                var stream = file.OpenReadStream();
                var rows = stream.Query(useHeaderRow: true).Cast<IDictionary<string, object>>().ToList();

            if (rows == null || !rows.Any())
                    return BadRequest("Fichier vide ou format incorrect.");

                // Validation des colonnes obligatoires pour Preview
                var firstRow = rows.First();
                var keys = firstRow.Keys;
                bool hasPostCharge = keys.Any(k => string.Equals(k, "Poste de charge", StringComparison.OrdinalIgnoreCase) 
                                                   || k.Replace("\n", " ").Replace("\r", "").Equals("Poste de charge", StringComparison.OrdinalIgnoreCase));
                
                if (!hasPostCharge)
                {
                     return BadRequest("Format incorrect. Colonnes manquantes : 'Poste de charge'.");
                }

                var preview = new ImportPreviewDto();
                
                string GetValue(IDictionary<string, object> r, params string[] keys)
                {
                    foreach (var key in keys)
                    {
                        var match = r.Keys.FirstOrDefault(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase) 
                                                          || k.Replace("\n", " ").Replace("\r", "").Equals(key, StringComparison.OrdinalIgnoreCase));
                        if (match != null && r[match] != null)
                        {
                            var val = r[match].ToString();
                            if (!string.IsNullOrWhiteSpace(val)) return val;
                        }
                    }
                    return string.Empty;
                }

                bool AreDifferent(string? dbValue, string? newValue)
                {
                    return (dbValue ?? string.Empty).Trim() != (newValue ?? string.Empty).Trim();
                }

                var allSites = await _context.Sites.ToListAsync();

                foreach (var row in rows)
                {
                    string postCharge = GetValue(row, "Poste de charge", "Poste\nde\ncharge");
                    if (string.IsNullOrWhiteSpace(postCharge)) continue;

                    string designation = GetValue(row, "Désignation", "Designation", "Désigna\ntion");
                    string? phone = GetValue(row, "Téléphone", "Teléphone", "TelÉphone", "Telépho\nne");
                    string? email = GetValue(row, "Email", "emailsicopie", "email sicopie");
                    string? secteur = GetValue(row, "Secteur");
                    string? atelier = GetValue(row, "Atelier");
                    string? section = GetValue(row, "Section");
                    string? atelier2 = GetValue(row, "Atelier2", "Atelier 2", "Atelier\n2");
                    string? typePoste = GetValue(row, "TypePoste", "Type poste", "Type\nposte");
                    string? siteName = GetValue(row, "Site");

                    var existingPost = await _context.WorkPosts
                        .Include(wp => wp.Site)
                        .FirstOrDefaultAsync(p => p.PostCharge == postCharge);

                    var change = new ArticleImportChangeDto 
                    {
                        Reference = postCharge,
                        Designation = designation
                    };

                    if (existingPost == null)
                    {
                        change.ChangeType = ImportChangeType.New;
                        preview.NewArticlesCount++;
                        preview.Changes.Add(change);
                    }
                    else
                    {
                        if (AreDifferent(existingPost.TypePoste, typePoste))
                        {
                            continue;
                        }

                        bool isUpdated = false;

                        void CheckChange(string fieldName, string? dbValue, string? newValue)
                        {
                            if (AreDifferent(dbValue, newValue))
                            {
                                change.FieldChanges.Add(new FieldChangeDto 
                                { 
                                    FieldName = fieldName, 
                                    OldValue = dbValue, 
                                    NewValue = newValue 
                                });
                                isUpdated = true;
                            }
                        }

                        CheckChange("Désignation", existingPost.Designation, designation);
                        CheckChange("Téléphone", existingPost.Phone, phone);
                        CheckChange("Email", existingPost.Email, email);
                        CheckChange("Secteur", existingPost.Secteur, secteur);
                        CheckChange("Atelier", existingPost.Atelier, atelier);
                        CheckChange("Section", existingPost.Section, section);
                        CheckChange("Atelier2", existingPost.Atelier2, atelier2);
                        CheckChange("Type Poste", existingPost.TypePoste, typePoste);
                        CheckChange("Site", existingPost.Site?.Name, siteName);

                        if (isUpdated)
                        {
                            change.ChangeType = ImportChangeType.Update;
                            preview.UpdatedArticlesCount++;
                            preview.Changes.Add(change);
                        }
                    }
                }

                return Ok(preview);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur lors de l'analyse : {ex.Message}");
            }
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

                var firstRow = rows.First();
                var keys = firstRow.Keys;
                bool hasPostCharge = keys.Any(k => string.Equals(k, "Poste de charge", StringComparison.OrdinalIgnoreCase)
                                                   || k.Replace("\n", " ").Replace("\r", "").Equals("Poste de charge", StringComparison.OrdinalIgnoreCase));
                
                if (!hasPostCharge)
                {
                     return BadRequest("Format incorrect : La colonne 'Poste de charge' est manquante.");
                }

                int added = 0;
                int updated = 0;

                string GetValue(IDictionary<string, object> r, params string[] keys)
                {
                    foreach (var key in keys)
                    {
                        var match = r.Keys.FirstOrDefault(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase) 
                                                          || k.Replace("\n", " ").Replace("\r", "").Equals(key, StringComparison.OrdinalIgnoreCase));
                        if (match != null && r[match] != null)
                        {
                            var val = r[match].ToString();
                            if (!string.IsNullOrWhiteSpace(val)) return val;
                        }
                    }
                    return string.Empty;
                }

                bool AreDifferent(string? dbValue, string? newValue)
                {
                    return (dbValue ?? string.Empty).Trim() != (newValue ?? string.Empty).Trim();
                }

                var allSites = await _context.Sites.ToListAsync();
                var defaultSiteId = allSites.FirstOrDefault()?.Id ?? 0;

                foreach (var row in rows)
                {
                    string postCharge = GetValue(row, "Poste de charge", "Poste\nde\ncharge");
                    if (postCharge.Length > 100) postCharge = postCharge.Substring(0, 100);

                    string designation = GetValue(row, "Désignation", "Designation", "Désigna\ntion");
                    if (designation.Length > 100) designation = designation.Substring(0, 100);

                    if (string.IsNullOrWhiteSpace(postCharge)) continue;

                    string? phone = GetValue(row, "Téléphone", "Teléphone", "TelÉphone", "Telépho\nne");
                    if (phone != null && phone.Length > 100) phone = phone.Substring(0, 100);

                    string? email = GetValue(row, "Email", "emailsicopie", "email sicopie");
                    if (email != null && email.Length > 50) email = email.Substring(0, 50);

                    string? secteur = GetValue(row, "Secteur");
                    if (secteur != null && secteur.Length > 100) secteur = secteur.Substring(0, 100);

                    string? atelier = GetValue(row, "Atelier");
                    if (atelier != null && atelier.Length > 100) atelier = atelier.Substring(0, 100);

                    string? section = GetValue(row, "Section");
                    if (section != null && section.Length > 100) section = section.Substring(0, 100);

                    string? atelier2 = GetValue(row, "Atelier2", "Atelier 2", "Atelier\n2");
                    if (atelier2 != null && atelier2.Length > 100) atelier2 = atelier2.Substring(0, 100);

                    string? typePoste = GetValue(row, "TypePoste", "Type poste", "Type\nposte");
                    if (typePoste != null && typePoste.Length > 100) typePoste = typePoste.Substring(0, 100);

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
                        if (AreDifferent(existingPost.TypePoste, typePoste))
                        {
                            continue;
                        }

                        bool isModified = false;
                        
                        if (AreDifferent(existingPost.Designation, designation)) 
                        {
                             existingPost.Designation = designation;
                             isModified = true;
                        }

                        if (!string.IsNullOrEmpty(phone) && AreDifferent(existingPost.Phone, phone)) 
                        {
                            existingPost.Phone = phone;
                            isModified = true;
                        }

                        if (!string.IsNullOrEmpty(email) && AreDifferent(existingPost.Email, email))
                        {
                            existingPost.Email = email;
                            isModified = true;
                        }

                        if (AreDifferent(existingPost.Secteur, secteur)) { existingPost.Secteur = secteur; isModified = true; }
                        if (AreDifferent(existingPost.Atelier, atelier)) { existingPost.Atelier = atelier; isModified = true; }
                        if (AreDifferent(existingPost.Section, section)) { existingPost.Section = section; isModified = true; }
                        if (AreDifferent(existingPost.Atelier2, atelier2)) { existingPost.Atelier2 = atelier2; isModified = true; }
                        if (AreDifferent(existingPost.TypePoste, typePoste)) { existingPost.TypePoste = typePoste; isModified = true; }
                        
                        if (!string.IsNullOrWhiteSpace(siteName)) 
                        {
                             if (existingPost.SiteId != finalSiteId)
                             {
                                 existingPost.SiteId = finalSiteId;
                                 isModified = true;
                             }
                        }

                        if (isModified)
                        {
                            existingPost.UpdatedAt = DateTime.UtcNow;
                            updated++;
                        }
                    }
                    else
                    {
                        var newPost = new WorkPost
                        {
                            PostCharge = postCharge,
                            Designation = designation,
                            Phone = phone ?? string.Empty,
                            Email = email,
                            Secteur = secteur,
                            Atelier = atelier,
                            Section = section,
                            Atelier2 = atelier2,
                            TypePoste = typePoste,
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