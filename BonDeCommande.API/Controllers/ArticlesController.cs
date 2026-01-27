using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Article = BonDeCommande.API.Models.Article;
using MiniExcelLibs;
using System.Globalization;

namespace BonDeCommande.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ArticlesController : ControllerBase
{
    private readonly MESDbContext _context;

    public ArticlesController(MESDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ArticleDto>>> GetArticles()
    {
        try
        {
            if (_context.Articles == null)
            {
                return NotFound("Table Articles not found in DbContext");
            }

            var articles = await _context.Articles
                .Include(a => a.PreparationPost)
                .ThenInclude(p => p!.Site)
                .Where(a => !a.IsArchived)
                .Select(a => new ArticleDto
                {
                    Id = a.Id,
                    Reference = a.Reference,
                    Designation = a.Designation,
                    Famille = a.Famille,
                    Quantite = a.Quantite,
                    Pdc = a.Pdc,
                    DepotPourU2 = a.DepotPourU2,
                    UnitePourU2 = a.UnitePourU2,
                    DepotPourLvr = a.DepotPourLvr,
                    UnitePourLvr = a.UnitePourLvr,
                    DepotPourU1 = a.DepotPourU1,
                    UnitePourU1 = a.UnitePourU1,
                    DepotPourU3 = a.DepotPourU3,
                    UnitePourU3 = a.UnitePourU3,
                    DepotPourCls = a.DepotPourCls,
                    UnitePourCls = a.UnitePourCls,
                    DepotOrigine = a.DepotOrigine,
                    UniteDepotOrigine = a.UniteDepotOrigine,
                    LieuStockageU2 = a.LieuStockageU2,
                    LieuStockageLvr = a.LieuStockageLvr,
                    LieuStockageLvrQuinc = a.LieuStockageLvrQuinc,
                    LieuStockageU1 = a.LieuStockageU1,
                    LieuStockageU3 = a.LieuStockageU3,
                    LieuStockageCls = a.LieuStockageCls,
                    LieuStockageDepotOrigine = a.LieuStockageDepotOrigine,
                    StatutArticle1 = a.StatutArticle1,
                    DebutValidite1 = a.DebutValidite1,
                    AvailableFrom = a.StartDate,
                    AvailableTo = a.EndDate,
                    Commentaires = a.Commentaires,
                    Unit = a.Unit ?? string.Empty,
                    ColVide1 = a.ColVide1,
                    Concept = a.Concept,
                    Date1 = a.Date1,
                    Config = a.Config,
                    Date2 = a.Date2,
                    ColVide2 = a.ColVide2,
                    MajCodePeremption101214 = a.MajCodePeremption101214,
                    Statut041029042021 = a.Statut041029042021,
                    StatutArticle2 = a.StatutArticle2,
                    DebutValidite2 = a.DebutValidite2,
                    PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation : string.Empty,
                    ProductionSite = (a.PreparationPost != null && a.PreparationPost.Site != null) ? a.PreparationPost.Site.Name : string.Empty
                })
                .ToListAsync();

            return Ok(articles);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Server Error: {ex.Message} \n\n StackTrace: {ex.StackTrace} \n\n InnerException: {ex.InnerException?.Message}");
        }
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

            var preview = new ImportPreviewDto();
            
            string GetValue(IDictionary<string, object> r, params string[] keys)
            {
                foreach (var key in keys)
                {
                    if (r.ContainsKey(key) && r[key] != null)
                    {
                        var val = r[key].ToString();
                        if (!string.IsNullOrWhiteSpace(val)) return val;
                    }
                }
                return string.Empty;
            }

            string? Truncate(string? value, int maxLength)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                var trimmed = value.Trim();
                return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
            }

            foreach (var row in rows)
            {
                string reference = Truncate(GetValue(row, "Article", "Reference", "Référence", "Ref"), 50) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(reference)) continue;

                string designation = Truncate(GetValue(row, "Designation", "Désignation"), 200) ?? string.Empty;
                
                var existingArticle = await _context.Articles
                    .FirstOrDefaultAsync(a => a.Reference == reference);

                var change = new ArticleImportChangeDto
                {
                    Reference = reference,
                    Designation = designation
                };

                if (existingArticle == null)
                {
                    change.ChangeType = ImportChangeType.New;
                    preview.NewArticlesCount++;
                    preview.Changes.Add(change);
                }
                else
                {
                    bool isUpdated = false;

                    void CheckChange(string fieldName, string? oldValue, string? newValue)
                    {
                        if (oldValue != newValue)
                        {
                            change.FieldChanges.Add(new FieldChangeDto 
                            { 
                                FieldName = fieldName, 
                                OldValue = oldValue, 
                                NewValue = newValue 
                            });
                            isUpdated = true;
                        }
                    }

                    CheckChange("Désignation", existingArticle.Designation, designation);
                    CheckChange("Famille", existingArticle.Famille, Truncate(GetValue(row, "Famille"), 50));
                    CheckChange("Quantité", existingArticle.Quantite, GetValue(row, "Quantité", "Quantite"));
                    CheckChange("Unité", existingArticle.Unit, Truncate(GetValue(row, "Unité de déduction"), 50));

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
    public async Task<IActionResult> ImportArticles(IFormFile file)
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

            // Fonction pour récupérer une valeur avec plusieurs noms de colonnes possibles
            string GetValue(IDictionary<string, object> r, params string[] keys)
            {
                foreach (var key in keys)
                {
                    if (r.ContainsKey(key) && r[key] != null)
                    {
                        var val = r[key].ToString();
                        if (!string.IsNullOrWhiteSpace(val)) return val;
                    }
                }
                return string.Empty;
            }

            string? Truncate(string? value, int maxLength)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                var trimmed = value.Trim();
                return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
            }

            DateTime? ParseDate(string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return null;
                if (DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed))
                    return parsed;
                if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    return parsed;
                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var oaDate) && oaDate > 0)
                    return DateTime.FromOADate(oaDate);
                return null;
            }

            var now = DateTime.UtcNow;

            foreach (var row in rows)
            {
                // Colonne "Article" = Reference (première colonne)
                string reference = Truncate(GetValue(row, "Article", "Reference", "Référence", "Ref"), 50) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(reference)) continue;

                string designation = Truncate(GetValue(row, "Designation", "Désignation"), 200) ?? string.Empty;

                // Vérifier si l'article existe déjà par sa référence
                var existingArticle = await _context.Articles
                    .FirstOrDefaultAsync(a => a.Reference == reference);

                if (existingArticle != null)
                {
                    // Mise à jour de l'article existant
                    existingArticle.Designation = designation;
                    existingArticle.Famille = Truncate(GetValue(row, "Famille"), 50);
                    existingArticle.Quantite = GetValue(row, "Quantité", "Quantite");
                    existingArticle.Pdc = GetValue(row, "PDC");
                    existingArticle.DepotPourU2 = GetValue(row, "Dépôt pour U2");
                    existingArticle.UnitePourU2 = GetValue(row, "Unité pour U2");
                    existingArticle.DepotPourLvr = GetValue(row, "Dépôt pour LVR");
                    existingArticle.UnitePourLvr = GetValue(row, "Unité pour LVR");
                    existingArticle.DepotPourU1 = GetValue(row, "Dépôt pour U1");
                    existingArticle.UnitePourU1 = GetValue(row, "Unité pour U1");
                    existingArticle.DepotPourU3 = GetValue(row, "Dépôt pour U3");
                    existingArticle.UnitePourU3 = GetValue(row, "Unité pour U3");
                    existingArticle.DepotPourCls = GetValue(row, "Dépôt pour CLS");
                    existingArticle.UnitePourCls = GetValue(row, "Unité pour CLS");
                    existingArticle.DepotOrigine = GetValue(row, "Dépôt d'origine");
                    existingArticle.UniteDepotOrigine = GetValue(row, "Unité pour dépôt d'origine");
                    existingArticle.LieuStockageU2 = GetValue(row, "Lieu de stockage U2");
                    existingArticle.LieuStockageLvr = GetValue(row, "Lieu de stockage LVR");
                    existingArticle.LieuStockageLvrQuinc = GetValue(row, "Lieu de stockage LVR QUINC");
                    existingArticle.LieuStockageU1 = GetValue(row, "Lieu de stockage U1");
                    existingArticle.LieuStockageU3 = GetValue(row, "Lieu de stockage U3");
                    existingArticle.LieuStockageCls = GetValue(row, "Lieu de stockage CLS");
                    existingArticle.LieuStockageDepotOrigine = GetValue(row, "Lieu stk dépôt d'or.");
                    existingArticle.StatutArticle1 = GetValue(row, "Statut article (1)");
                    existingArticle.DebutValidite1 = GetValue(row, "Début de validité (1)");
                    existingArticle.StartDate = ParseDate(GetValue(row, "applicable à compter du"));
                    existingArticle.EndDate = ParseDate(GetValue(row, "applicable jusqu'au"));
                    existingArticle.Commentaires = GetValue(row, "Commentaires");
                    existingArticle.Unit = Truncate(GetValue(row, "Unité de déduction"), 50);
                    existingArticle.ColVide1 = GetValue(row, "col vide (1)");
                    existingArticle.Concept = GetValue(row, "Concept");
                    existingArticle.Date1 = GetValue(row, "Date (1)");
                    existingArticle.Config = GetValue(row, "Config");
                    existingArticle.Date2 = GetValue(row, "Date (2)");
                    existingArticle.ColVide2 = GetValue(row, "col vide (2)");
                    existingArticle.MajCodePeremption101214 = GetValue(row, "MAJ Code péremption 10/12/14");
                    existingArticle.Statut041029042021 = GetValue(row, "STATUT 04 10 29/04/2021");
                    existingArticle.StatutArticle2 = GetValue(row, "Statut article (2)");
                    existingArticle.DebutValidite2 = GetValue(row, "Début de validité (2)");
                    existingArticle.UpdatedAt = now;
                    updated++;
                }
                else
                {
                    // Création d'un nouvel article
                    var newArticle = new Article
                    {
                        Reference = reference,
                        Designation = designation,
                        Famille = Truncate(GetValue(row, "Famille"), 50),
                        Quantite = GetValue(row, "Quantité", "Quantite"),
                        Pdc = GetValue(row, "PDC"),
                        DepotPourU2 = GetValue(row, "Dépôt pour U2"),
                        UnitePourU2 = GetValue(row, "Unité pour U2"),
                        DepotPourLvr = GetValue(row, "Dépôt pour LVR"),
                        UnitePourLvr = GetValue(row, "Unité pour LVR"),
                        DepotPourU1 = GetValue(row, "Dépôt pour U1"),
                        UnitePourU1 = GetValue(row, "Unité pour U1"),
                        DepotPourU3 = GetValue(row, "Dépôt pour U3"),
                        UnitePourU3 = GetValue(row, "Unité pour U3"),
                        DepotPourCls = GetValue(row, "Dépôt pour CLS"),
                        UnitePourCls = GetValue(row, "Unité pour CLS"),
                        DepotOrigine = GetValue(row, "Dépôt d'origine"),
                        UniteDepotOrigine = GetValue(row, "Unité pour dépôt d'origine"),
                        LieuStockageU2 = GetValue(row, "Lieu de stockage U2"),
                        LieuStockageLvr = GetValue(row, "Lieu de stockage LVR"),
                        LieuStockageLvrQuinc = GetValue(row, "Lieu de stockage LVR QUINC"),
                        LieuStockageU1 = GetValue(row, "Lieu de stockage U1"),
                        LieuStockageU3 = GetValue(row, "Lieu de stockage U3"),
                        LieuStockageCls = GetValue(row, "Lieu de stockage CLS"),
                        LieuStockageDepotOrigine = GetValue(row, "Lieu stk dépôt d'or."),
                        StatutArticle1 = GetValue(row, "Statut article (1)"),
                        DebutValidite1 = GetValue(row, "Début de validité (1)"),
                        StartDate = ParseDate(GetValue(row, "applicable à compter du")),
                        EndDate = ParseDate(GetValue(row, "applicable jusqu'au")),
                        Commentaires = GetValue(row, "Commentaires"),
                        Unit = Truncate(GetValue(row, "Unité de déduction"), 50),
                        ColVide1 = GetValue(row, "col vide (1)"),
                        Concept = GetValue(row, "Concept"),
                        Date1 = GetValue(row, "Date (1)"),
                        Config = GetValue(row, "Config"),
                        Date2 = GetValue(row, "Date (2)"),
                        ColVide2 = GetValue(row, "col vide (2)"),
                        MajCodePeremption101214 = GetValue(row, "MAJ Code péremption 10/12/14"),
                        Statut041029042021 = GetValue(row, "STATUT 04 10 29/04/2021"),
                        StatutArticle2 = GetValue(row, "Statut article (2)"),
                        DebutValidite2 = GetValue(row, "Début de validité (2)"),
                        IsArchived = false,
                        CreatedAt = now,
                        UpdatedAt = now
                    };
                    _context.Articles.Add(newArticle);
                    added++;
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new { Added = added, Updated = updated, Message = $"{added} article(s) ajouté(s), {updated} article(s) mis à jour." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de l'import : {ex.Message}");
        }
    }



    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateArticle(int id, [FromBody] ArticleDto articleDto)
    {
        if (id != articleDto.Id)
            return BadRequest("L'ID de l'article ne correspond pas.");

        var existingArticle = await _context.Articles.FindAsync(id);

        if (existingArticle == null)
            return NotFound($"Article avec Id={id} non trouvé.");

        // Mise à jour des champs simples (tu peux ajouter tous les champs dont tu as besoin)
        existingArticle.Reference = articleDto.Reference;
        existingArticle.Designation = articleDto.Designation;
        existingArticle.Unit = articleDto.Unit;
        existingArticle.Quantite = articleDto.Quantite;
        existingArticle.StartDate = articleDto.AvailableFrom;
        existingArticle.EndDate = articleDto.AvailableTo;
        existingArticle.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(articleDto.PreparationPost))
        {
            var prepPost = await _context.WorkPosts.FirstOrDefaultAsync(p => p.Designation == articleDto.PreparationPost);
            if (prepPost != null)
            {
                existingArticle.PreparationPostId = prepPost.Id;
            }
        }

        try
        {
            await _context.SaveChangesAsync();
            return Ok("Article mis à jour avec succès.");
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de la mise à jour : {ex.Message}");
        }
    }


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteArticle(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null)
            return NotFound($"Article with id {id} not found.");

        _context.Articles.Remove(article);
        await _context.SaveChangesAsync();

        return Ok(new { Message = $"Article {id} deleted successfully." });
    }


}
