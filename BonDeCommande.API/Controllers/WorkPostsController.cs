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
            try
            {
                if (_context.WorkPosts == null)
                {
                    return Problem(
                        detail: "La table WorkPosts n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration de la base de données"
                    );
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
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement des postes. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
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
                    detail: $"Une erreur inattendue s'est produite lors du chargement des postes: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<WorkPost>> GetWorkPost(int id)
        {
            try
            {
                if (_context.WorkPosts == null)
                {
                    return Problem(
                        detail: "La table WorkPosts n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }
                
                var workPost = await _context.WorkPosts.Include(wp => wp.Site).FirstOrDefaultAsync(wp => wp.Id == id);

                if (workPost == null)
                {
                    return NotFound(new
                    {
                        message = $"Le poste avec l'ID {id} n'existe pas ou a été supprimé.",
                        errorType = "NotFound"
                    });
                }

                return workPost;
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement du poste. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors du chargement du poste: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutWorkPost(int id, WorkPost workPost)
        {
            try
            {
                if (id != workPost.Id)
                {
                    return BadRequest(new
                    {
                        message = "L'ID de l'URL ne correspond pas à l'ID du poste dans les données envoyées.",
                        errorType = "ValidationError",
                        field = "Id"
                    });
                }

                var existingPost = await _context.WorkPosts.FindAsync(id);

                if (existingPost == null)
                {
                    return NotFound(new
                    {
                        message = $"Le poste avec l'ID {id} n'existe pas ou a été supprimé.",
                        errorType = "NotFound"
                    });
                }

                // Vérifier si le PostCharge est modifié et s'il existe déjà
                if (existingPost.PostCharge != workPost.PostCharge)
                {
                    var duplicatePostCharge = await _context.WorkPosts
                        .AnyAsync(p => p.PostCharge == workPost.PostCharge && p.Id != id);
                    
                    if (duplicatePostCharge)
                    {
                        return BadRequest(new
                        {
                            message = $"Un autre poste avec le code '{workPost.PostCharge}' existe déjà.",
                            errorType = "DuplicatePostCharge",
                            field = "PostCharge"
                        });
                    }
                }

                _context.Entry(workPost).State = EntityState.Modified;
                workPost.UpdatedAt = DateTime.UtcNow;

                if (workPost.Site != null) 
                {
                    _context.Entry(workPost.Site).State = EntityState.Unchanged;
                }

                await _context.SaveChangesAsync();
                
                return Ok(new { message = $"Poste '{workPost.PostCharge}' mis à jour avec succès." });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!WorkPostExists(id))
                {
                    return NotFound(new
                    {
                        message = $"Le poste avec l'ID {id} n'existe plus. Il a peut-être été supprimé par un autre utilisateur.",
                        errorType = "ConcurrencyError"
                    });
                }
                
                return Problem(
                    detail: "Le poste a été modifié par un autre utilisateur. Veuillez recharger les données et réessayer.",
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
                        message = "La modification crée un doublon (code de poste déjà existant).",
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
        [AllowAnonymous]
        public async Task<ActionResult<WorkPost>> PostWorkPost(WorkPost workPost)
        {
            try
            {
                if (_context.WorkPosts == null)
                {
                    return Problem(
                        detail: "La table WorkPosts n'est pas accessible. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }

                // Validation
                if (string.IsNullOrWhiteSpace(workPost.PostCharge))
                {
                    return BadRequest(new
                    {
                        message = "Le poste de charge est obligatoire.",
                        errorType = "ValidationError",
                        field = "PostCharge"
                    });
                }

                if (string.IsNullOrWhiteSpace(workPost.Designation))
                {
                    return BadRequest(new
                    {
                        message = "La désignation du poste est obligatoire.",
                        errorType = "ValidationError",
                        field = "Designation"
                    });
                }

                // Vérifier si le poste existe déjà
                var existingPost = await _context.WorkPosts
                    .FirstOrDefaultAsync(p => p.PostCharge == workPost.PostCharge);
                
                if (existingPost != null)
                {
                    return BadRequest(new
                    {
                        message = $"Un poste avec le code '{workPost.PostCharge}' existe déjà.",
                        errorType = "DuplicatePostCharge",
                        field = "PostCharge"
                    });
                }

                workPost.CreatedAt = DateTime.UtcNow;
                workPost.UpdatedAt = DateTime.UtcNow;
                if (workPost.IsActive == false && workPost.Id == 0) workPost.IsActive = true; 
                
                workPost.Site = null!;

                _context.WorkPosts.Add(workPost);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetWorkPosts), new { id = workPost.Id }, workPost);
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                {
                    return BadRequest(new
                    {
                        message = "Un poste avec ce code existe déjà.",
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
                    detail: $"Erreur inattendue lors de la création du poste: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWorkPost(int id)
        {
            try
            {
                if (_context.WorkPosts == null)
                {
                    return Problem(
                        detail: "La table WorkPosts n'est pas accessible. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }
                
                var workPost = await _context.WorkPosts.FindAsync(id);
                
                if (workPost == null)
                {
                    return NotFound(new 
                    { 
                        message = $"Le poste avec l'ID {id} n'existe pas ou a déjà été supprimé.",
                        errorType = "NotFound"
                    });
                }

                // Vérifier si le poste est utilisé par des articles
                var hasArticles = await _context.ArticleWorkPostAuthorizations.AnyAsync(auth => auth.WorkPostId == id);
                if (hasArticles)
                {
                    return BadRequest(new
                    {
                        message = $"Impossible de supprimer le poste '{workPost.PostCharge}' car il est utilisé par des articles.",
                        errorType = "ForeignKeyConstraint",
                        suggestion = "Vous pouvez désactiver ce poste au lieu de le supprimer."
                    });
                }

                _context.WorkPosts.Remove(workPost);
                await _context.SaveChangesAsync();

                return Ok(new { message = $"Poste '{workPost.PostCharge}' supprimé avec succès." });
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("FOREIGN KEY") || innerMessage.Contains("REFERENCE"))
                {
                    return BadRequest(new
                    {
                        message = "Impossible de supprimer le poste car il est référencé dans d'autres données (articles, autorisations, etc.).",
                        errorType = "ForeignKeyConstraint",
                        details = innerMessage,
                        suggestion = "Désactivez le poste au lieu de le supprimer."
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
                    detail: $"Erreur inattendue lors de la suppression du poste: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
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

                // Validation des colonnes obligatoires pour Preview
                var firstRow = rows.First();
                var keys = firstRow.Keys;
                bool hasPostCharge = keys.Any(k => string.Equals(k, "Poste de charge", StringComparison.OrdinalIgnoreCase) 
                                                   || k.Replace("\n", " ").Replace("\r", "").Equals("Poste de charge", StringComparison.OrdinalIgnoreCase));
                
                if (!hasPostCharge)
                {
                    return BadRequest(new
                    {
                        message = "Le format du fichier Excel est incorrect. Colonne manquante: 'Poste de charge'.",
                        errorType = "MissingColumns",
                        missingColumns = new[] { "Poste de charge" },
                        suggestion = "Téléchargez le modèle d'import et respectez la structure."
                    });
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
        public async Task<IActionResult> ImportWorkPosts(IFormFile file)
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

                // Validation des colonnes obligatoires pour Import
                var firstRow = rows.First();
                var keys = firstRow.Keys;
                bool hasPostCharge = keys.Any(k => string.Equals(k, "Poste de charge", StringComparison.OrdinalIgnoreCase)
                                                   || k.Replace("\n", " ").Replace("\r", "").Equals("Poste de charge", StringComparison.OrdinalIgnoreCase));
                
                if (!hasPostCharge)
                {
                    return BadRequest(new
                    {
                        message = "Le format du fichier Excel est incorrect. Colonne manquante: 'Poste de charge'.",
                        errorType = "MissingColumns",
                        missingColumns = new[] { "Poste de charge" },
                        suggestion = "Téléchargez le modèle d'import et respectez la structure."
                    });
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

                return Ok(new { Added = added, Updated = updated, Message = $"{added} poste(s) ajouté(s), {updated} poste(s) mis à jour." });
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
                        message = "Le fichier contient des postes avec des codes en double.",
                        errorType = "DuplicateKey",
                        details = innerMessage,
                        suggestion = "Vérifiez que chaque 'Poste de charge' est unique dans le fichier."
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

        private bool WorkPostExists(int id)
        {
            return (_context.WorkPosts?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}