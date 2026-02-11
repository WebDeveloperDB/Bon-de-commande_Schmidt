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
            try
            {
                if (_context.Sites == null)
                {
                    return Problem(
                        detail: "La table Sites n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration de la base de données"
                    );
                }
                
                return await _context.Sites.ToListAsync();
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement des sites. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (InvalidOperationException ioEx)
            {
                return Problem(
                    detail: $"Erreur de configuration: {ioEx.Message}. Veuillez vérifier la configuration de la base de données.",
                    statusCode: 500,
                    title: "Erreur de configuration"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Une erreur inattendue s'est produite lors du chargement des sites: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Site>> GetSite(int id)
        {
            try
            {
                if (_context.Sites == null)
                {
                    return Problem(
                        detail: "La table Sites n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }
                
                var site = await _context.Sites.FindAsync(id);

                if (site == null)
                {
                    return NotFound(new
                    {
                        message = $"Le site avec l'ID {id} n'existe pas ou a été supprimé.",
                        errorType = "NotFound"
                    });
                }

                return site;
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement du site. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors du chargement du site: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutSite(int id, Site site)
        {
            try
            {
                if (id != site.Id)
                {
                    return BadRequest(new
                    {
                        message = "L'ID de l'URL ne correspond pas à l'ID du site dans les données envoyées.",
                        errorType = "ValidationError",
                        field = "Id"
                    });
                }

                var existingSite = await _context.Sites.FindAsync(id);

                if (existingSite == null)
                {
                    return NotFound(new
                    {
                        message = $"Le site avec l'ID {id} n'existe pas ou a été supprimé.",
                        errorType = "NotFound"
                    });
                }

                // Vérifier si le code est modifié et s'il existe déjà
                if (existingSite.Code != site.Code)
                {
                    var duplicateCode = await _context.Sites
                        .AnyAsync(s => s.Code == site.Code && s.Id != id);
                    
                    if (duplicateCode)
                    {
                        return BadRequest(new
                        {
                            message = $"Un autre site avec le code '{site.Code}' existe déjà.",
                            errorType = "DuplicateCode",
                            field = "Code"
                        });
                    }
                }

                _context.Entry(site).State = EntityState.Modified;
                site.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();
                
                return Ok(new { message = $"Site '{site.Name}' mis à jour avec succès." });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SiteExists(id))
                {
                    return NotFound(new
                    {
                        message = $"Le site avec l'ID {id} n'existe plus. Il a peut-être été supprimé par un autre utilisateur.",
                        errorType = "ConcurrencyError"
                    });
                }
                
                return Problem(
                    detail: "Le site a été modifié par un autre utilisateur. Veuillez recharger les données et réessayer.",
                    statusCode: 409,
                    title: "Conflit de modification"
                );
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                {
                    return BadRequest(new
                    {
                        message = "La modification crée un doublon (code de site déjà existant).",
                        errorType = "DuplicateKey",
                        details = innerMessage
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de la mise à jour: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur de mise à jour"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de la mise à jour: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpPost]
        public async Task<ActionResult<Site>> PostSite(Site site)
        {
            try
            {
                if (_context.Sites == null)
                {
                    return Problem(
                        detail: "La table Sites n'est pas accessible. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }

                // Validation
                if (string.IsNullOrWhiteSpace(site.Code))
                {
                    return BadRequest(new
                    {
                        message = "Le code du site est obligatoire.",
                        errorType = "ValidationError",
                        field = "Code"
                    });
                }

                if (string.IsNullOrWhiteSpace(site.Name))
                {
                    return BadRequest(new
                    {
                        message = "Le nom du site est obligatoire.",
                        errorType = "ValidationError",
                        field = "Name"
                    });
                }

                // Vérifier si le code existe déjà
                var existingSite = await _context.Sites
                    .FirstOrDefaultAsync(s => s.Code == site.Code);
                
                if (existingSite != null)
                {
                    return BadRequest(new
                    {
                        message = $"Un site avec le code '{site.Code}' existe déjà.",
                        errorType = "DuplicateCode",
                        field = "Code"
                    });
                }
                
                site.CreatedAt = DateTime.Now;
                site.UpdatedAt = DateTime.Now;
                _context.Sites.Add(site);
                await _context.SaveChangesAsync();

                return CreatedAtAction("GetSite", new { id = site.Id }, site);
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                {
                    return BadRequest(new
                    {
                        message = "Un site avec ce code existe déjà.",
                        errorType = "DuplicateKey",
                        details = innerMessage
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de la création: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur de création"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de la création du site: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSite(int id)
        {
            try
            {
                if (_context.Sites == null)
                {
                    return Problem(
                        detail: "La table Sites n'est pas accessible. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }
                
                var site = await _context.Sites.FindAsync(id);
                
                if (site == null)
                {
                    return NotFound(new 
                    { 
                        message = $"Le site avec l'ID {id} n'existe pas ou a déjà été supprimé.",
                        errorType = "NotFound"
                    });
                }

                // Vérifier si le site est utilisé par des postes de travail
                var hasWorkPosts = await _context.WorkPosts.AnyAsync(wp => wp.SiteId == id);
                if (hasWorkPosts)
                {
                    return BadRequest(new
                    {
                        message = $"Impossible de supprimer le site '{site.Name}' car il est utilisé par des postes de travail.",
                        errorType = "ForeignKeyConstraint",
                        suggestion = "Vous pouvez désactiver ce site au lieu de le supprimer."
                    });
                }

                // Vérifier si le site est utilisé par des utilisateurs
                var hasUsers = await _context.Users.AnyAsync(u => u.SiteId == id);
                if (hasUsers)
                {
                    return BadRequest(new
                    {
                        message = $"Impossible de supprimer le site '{site.Name}' car il est utilisé par des utilisateurs.",
                        errorType = "ForeignKeyConstraint",
                        suggestion = "Vous pouvez désactiver ce site au lieu de le supprimer."
                    });
                }

                _context.Sites.Remove(site);
                await _context.SaveChangesAsync();

                return Ok(new { message = $"Site '{site.Name}' supprimé avec succès." });
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("FOREIGN KEY") || innerMessage.Contains("REFERENCE"))
                {
                    return BadRequest(new
                    {
                        message = "Impossible de supprimer le site car il est référencé dans d'autres données (postes, utilisateurs, etc.).",
                        errorType = "ForeignKeyConstraint",
                        details = innerMessage,
                        suggestion = "Désactivez le site au lieu de le supprimer."
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de la suppression: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur de suppression"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de la suppression du site: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        private bool SiteExists(int id)
        {
            return (_context.Sites?.Any(e => e.Id == id)).GetValueOrDefault();
        }

        [HttpPost("import-preview")]
        public async Task<ActionResult<ImportPreviewDto>> ImportPreview(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Aucun fichier n'a été fourni ou le fichier est vide.",
                    errorType = "ValidationError",
                    field = "file"
                });
            }

            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) && 
                !file.FileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = $"Le format de fichier '{Path.GetExtension(file.FileName)}' n'est pas supporté. Veuillez utiliser un fichier Excel (.xlsx ou .xls).",
                    errorType = "InvalidFileFormat",
                    field = "file"
                });
            }

            try
            {
                var stream = file.OpenReadStream();
                var rows = stream.Query(useHeaderRow: true).Cast<IDictionary<string, object>>().ToList();

                if (rows == null || !rows.Any())
                {
                    return BadRequest(new
                    {
                        message = "Le fichier Excel est vide ou ne contient aucune donnée exploitable.",
                        errorType = "EmptyFile",
                        suggestion = "Assurez-vous que le fichier contient des lignes de données après l'en-tête."
                    });
                }

                // Validation des colonnes obligatoires
                var firstRow = rows.First();
                var keys = firstRow.Keys;
                
                var missingColumns = new List<string>();
                bool hasName = keys.Any(k => string.Equals(k, "Nom", StringComparison.OrdinalIgnoreCase));
                bool hasCode = keys.Any(k => string.Equals(k, "Code", StringComparison.OrdinalIgnoreCase));

                if (!hasName) missingColumns.Add("'Nom'");
                if (!hasCode) missingColumns.Add("'Code'");

                if (missingColumns.Any())
                {
                    return BadRequest(new
                    {
                        message = $"Le format du fichier Excel est incorrect. Colonnes manquantes: {string.Join(", ", missingColumns)}.",
                        errorType = "MissingColumns",
                        missingColumns = missingColumns.ToArray(),
                        suggestion = "Téléchargez le modèle d'import et respectez la structure."
                    });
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
            catch (InvalidDataException)
            {
                return BadRequest(new
                {
                    message = "Le fichier est corrompu ou n'est pas un fichier Excel valide.",
                    errorType = "CorruptedFile",
                    suggestion = "Essayez de réenregistrer le fichier Excel ou d'utiliser le modèle fourni."
                });
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur lors de l'analyse du fichier Excel: {ex.Message}. Assurez-vous que le fichier est au bon format.",
                    statusCode: 500,
                    title: "Erreur d'analyse"
                );
            }
        }

        [HttpPost("import")]
        public async Task<IActionResult> ImportSites(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    message = "Aucun fichier n'a été fourni ou le fichier est vide.",
                    errorType = "ValidationError",
                    field = "file"
                });
            }

            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) && 
                !file.FileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = $"Le format de fichier '{Path.GetExtension(file.FileName)}' n'est pas supporté. Veuillez utiliser un fichier Excel (.xlsx ou .xls).",
                    errorType = "InvalidFileFormat",
                    field = "file"
                });
            }

            try
            {
                var stream = file.OpenReadStream();
                var rows = stream.Query(useHeaderRow: true).Cast<IDictionary<string, object>>().ToList();

                if (rows == null || !rows.Any())
                {
                    return BadRequest(new
                    {
                        message = "Le fichier Excel est vide ou ne contient aucune donnée exploitable.",
                        errorType = "EmptyFile",
                        suggestion = "Assurez-vous que le fichier contient des lignes de données après l'en-tête."
                    });
                }

                var firstRow = rows.First();
                var keys = firstRow.Keys;
                bool hasCode = keys.Any(k => string.Equals(k, "Code", StringComparison.OrdinalIgnoreCase));

                if (!hasCode)
                {
                    return BadRequest(new
                    {
                        message = "Le format du fichier Excel est incorrect. Colonne manquante: 'Code'.",
                        errorType = "MissingColumns",
                        missingColumns = new[] { "Code" },
                        suggestion = "Téléchargez le modèle d'import et respectez la structure."
                    });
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

                return Ok(new { Added = added, Updated = updated, Message = $"{added} site(s) ajouté(s), {updated} site(s) mis à jour." });
            }
            catch (InvalidDataException)
            {
                return BadRequest(new
                {
                    message = "Le fichier est corrompu ou n'est pas un fichier Excel valide.",
                    errorType = "CorruptedFile",
                    suggestion = "Essayez de réenregistrer le fichier Excel ou d'utiliser le modèle fourni."
                });
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                {
                    return BadRequest(new
                    {
                        message = "Le fichier contient des sites avec des codes en double.",
                        errorType = "DuplicateKey",
                        details = innerMessage,
                        suggestion = "Vérifiez que chaque 'Code' est unique dans le fichier."
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de l'import: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur d'import"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de l'import: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }
    }
}