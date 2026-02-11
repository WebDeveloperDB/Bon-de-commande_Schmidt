using BonDeCommande.API.Context;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniExcelLibs;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SitesController : ControllerBase
    {
        private readonly MESDbContext _context;

        public SitesController(MESDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Site>>> GetSites()
        {
            if (_context.Sites == null)
            {
                return NotFound();
            }
            return await _context.Sites.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Site>> GetSite(int id)
        {
             if (_context.Sites == null)
            {
                return NotFound();
            }
            var site = await _context.Sites.FindAsync(id);

            if (site == null)
            {
                return NotFound();
            }

            return site;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutSite(int id, Site site)
        {
            if (id != site.Id)
            {
                return BadRequest();
            }

            _context.Entry(site).State = EntityState.Modified;
            
            site.UpdatedAt = DateTime.Now;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SiteExists(id))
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
        public async Task<ActionResult<Site>> PostSite(Site site)
        {
             if (_context.Sites == null)
            {
                return Problem("Entity set 'MESDbContext.Sites'  is null.");
            }
            
            site.CreatedAt = DateTime.Now;
            _context.Sites.Add(site);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetSite", new { id = site.Id }, site);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSite(int id)
        {
            if (_context.Sites == null)
            {
                return NotFound();
            }
            var site = await _context.Sites.FindAsync(id);
            if (site == null)
            {
                return NotFound();
            }

            _context.Sites.Remove(site);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool SiteExists(int id)
        {
            return (_context.Sites?.Any(e => e.Id == id)).GetValueOrDefault();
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

                // Validation des colonnes obligatoires
                var firstRow = rows.First();
                var keys = firstRow.Keys;
                bool hasName = keys.Any(k => string.Equals(k, "Nom", StringComparison.OrdinalIgnoreCase));
                bool hasCode = keys.Any(k => string.Equals(k, "Code", StringComparison.OrdinalIgnoreCase));

                if (!hasName || !hasCode)
                {
                    return BadRequest("Format incorrect. Colonnes manquantes : 'Nom' et/ou 'Code'.");
                }

                var preview = new ImportPreviewDto();

                string GetValue(IDictionary<string, object> r, string key)
                {
                    if (r.ContainsKey(key) && r[key] != null) return r[key].ToString()!;
                    return string.Empty;
                }

                bool AreDifferent(string? dbValue, string? newValue)
                {
                    return (dbValue ?? string.Empty).Trim() != (newValue ?? string.Empty).Trim();
                }

                var processedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var row in rows)
                {
                    string code = GetValue(row, "Code");
                    if (string.IsNullOrWhiteSpace(code)) continue;

                    if (processedCodes.Contains(code)) continue;
                    processedCodes.Add(code);

                    string name = GetValue(row, "Nom");
                    string location = GetValue(row, "Emplacement");
                    
                    var existingSite = await _context.Sites.FirstOrDefaultAsync(s => s.Code == code);

                    var change = new ArticleImportChangeDto
                    {
                        Reference = code,
                        Designation = name
                    };

                    if (existingSite == null)
                    {
                        change.ChangeType = ImportChangeType.New;
                        preview.NewArticlesCount++;
                        preview.Changes.Add(change);
                    }
                    else
                    {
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

                        CheckChange("Nom", existingSite.Name, name);
                        CheckChange("Emplacement", existingSite.Location, location);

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
        public async Task<IActionResult> ImportSites(IFormFile file)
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
                bool hasCode = keys.Any(k => string.Equals(k, "Code", StringComparison.OrdinalIgnoreCase));

                if (!hasCode)
                {
                    return BadRequest("Format incorrect : La colonne 'Code' est manquante.");
                }

                int added = 0;
                int updated = 0;

                string GetValue(IDictionary<string, object> r, string key)
                {
                    if (r.ContainsKey(key) && r[key] != null) return r[key].ToString()!;
                    return string.Empty;
                }

                bool AreDifferent(string? dbValue, string? newValue)
                {
                    return (dbValue ?? string.Empty).Trim() != (newValue ?? string.Empty).Trim();
                }

                var processedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var row in rows)
                {
                    string code = GetValue(row, "Code");
                    if (string.IsNullOrWhiteSpace(code)) continue;

                    if (processedCodes.Contains(code)) continue;
                    processedCodes.Add(code);

                    string name = GetValue(row, "Nom");
                    string location = GetValue(row, "Emplacement");
                    
                    var existingSite = await _context.Sites.FirstOrDefaultAsync(s => s.Code == code);

                    if (existingSite != null)
                    {
                        bool isModified = false;

                        if (AreDifferent(existingSite.Name, name))
                        {
                            existingSite.Name = name;
                            isModified = true;
                        }

                        if (AreDifferent(existingSite.Location, location))
                        {
                            existingSite.Location = location;
                            isModified = true;
                        }

                        if (isModified)
                        {
                            existingSite.UpdatedAt = DateTime.Now;
                            updated++;
                        }
                    }
                    else
                    {
                        var newSite = new Site
                        {
                            Code = code,
                            Name = name,
                            Location = location,
                            IsActive = true,
                            CreatedAt = DateTime.Now,
                            UpdatedAt = DateTime.Now
                        };
                        _context.Sites.Add(newSite);
                        added++;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new { Added = added, Updated = updated });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur lors de l'import : {ex.Message}");
            }
        }
    }
}