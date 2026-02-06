using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Article = BonDeCommande.API.Models.Article;
using MiniExcelLibs;
using System.Globalization;
using ClosedXML.Excel;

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
    public async Task<ActionResult<IEnumerable<ArticleDto>>> GetArticles([FromQuery] bool includeArchived = false, [FromQuery] string? actingUser = null)
    {
        try
        {
            if (_context.Articles == null) return NotFound("Table Articles not found");

            // 1. Identification du Rôle Utilisateur
            bool canSeeAll = false;
            var userName = User.Identity?.Name;

            // Fallback si l'auth Windows ne passe pas jusqu'à l'API
            if (string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(actingUser))
            {
                userName = actingUser;
                Console.WriteLine($"[API] Using passed actingUser: {userName}");
            }

            Console.WriteLine($"[API DEBUG] GetArticles called. Effective User: '{userName}'");
            Console.WriteLine($"[API DEBUG] IsAuthenticated: {User.Identity?.IsAuthenticated}");
            Console.WriteLine($"[API DEBUG] AuthType: {User.Identity?.AuthenticationType}");

            // Si pas d'auth détectée, on considère comme simple utilisateur par sécurité
            // sauf si on est en débug local pur sans auth (à adapter selon votre config réelle)

            if (!string.IsNullOrEmpty(userName))
            {
                // On normalise le nom pour la recherche (parfois 'DOMAIN\User', parfois 'User')
                // On cherche par Email OU Name OU une partie du Name
                var user = await _context.Users
                    .Include(u => u.Role)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Email == userName || u.Name == userName || userName.Contains(u.Name));

                if (user != null)
                {
                    Console.WriteLine($"[API DEBUG] User found in DB: ID={user.Id}, Name='{user.Name}', Role='{user.Role?.Name}'");
                    if (user.Role != null)
                    {
                        var roleName = user.Role.Name;
                        if (roleName.Equals("Administrateur", StringComparison.OrdinalIgnoreCase) ||
                            roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                        {
                            canSeeAll = true;
                            Console.WriteLine($"[API DEBUG] User identified as Admin. Can see all articles.");
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"[API DEBUG] User '{userName}' NOT found in database.");
                }
            }
            else
            {
                Console.WriteLine($"[API DEBUG] No userName detected (Anonymous request). Applying filters.");
            }

            var query = _context.Articles
                .AsNoTracking()
                .Where(a => includeArchived || !a.IsArchived);

            // 2. Application du Filtre pour les Non-Privilégiés
            if (!canSeeAll)
            {
                Console.WriteLine($"[API DEBUG] Applying restrictions (Non-Admin mode).");
                var today = DateTime.Today;

                // A. Filtre de Disponibilité (Dates)
                // Doit être valide aujourd'hui (Start <= Today <= End) OU sans date limite
                query = query.Where(a =>
                    (!a.StartDate.HasValue || a.StartDate.Value <= today) &&
                    (!a.EndDate.HasValue || a.EndDate.Value >= today)
                );

                // B. Filtre "Quarantaine" (Informations manquantes)
                // Tout doit être rempli pour être visible
                query = query.Where(a =>
                    !string.IsNullOrWhiteSpace(a.Reference) &&
                    !string.IsNullOrWhiteSpace(a.Designation) &&
                    !string.IsNullOrWhiteSpace(a.Unit) &&
                    (a.PreparationPostId != null || (a.Pdc != null && a.Pdc != ""))
                );
            }

            var articles = await query
                .Select(a => new ArticleDto
                {
                    Id = a.Id,
                    Reference = a.Reference,
                    Designation = a.Designation,
                    Famille = a.Famille,
                    Quantite = a.Quantite,
                    Unit = a.Unit ?? string.Empty,
                    AvailableFrom = a.StartDate,
                    AvailableTo = a.EndDate,
                    IsArchived = a.IsArchived,
                    PreparationPostId = a.PreparationPostId,
                    Pdc = a.Pdc,
                    PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation : (a.Pdc ?? string.Empty)
                })
                .ToListAsync();

            return Ok(articles);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Server Error: {ex.Message}");
        }
    }

    [HttpGet("catalog")]
    public async Task<ActionResult<IEnumerable<ArticleSummaryDto>>> GetCatalog()
    {
        try
        {
            if (_context.Articles == null) return NotFound("Table Articles not found");

            var articles = await _context.Articles
                .AsNoTracking()
                .Where(a => !a.IsArchived)
                .Select(a => new ArticleSummaryDto
                {
                    Id = a.Id,
                    Reference = a.Reference,
                    Designation = a.Designation,
                    Famille = a.Famille,
                    Unit = a.Unit ?? string.Empty,
                    Pdc = a.Pdc,
                    AvailableFrom = a.StartDate,
                    AvailableTo = a.EndDate,
                    Quantite = a.Quantite,
                    PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation : (a.Pdc ?? string.Empty)
                })
                .ToListAsync();

            return Ok(articles);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Server Error: {ex.Message}");
        }
    }

    [HttpGet("summary")]
    public async Task<ActionResult<IEnumerable<ArticleSummaryDto>>> GetArticlesSummary([FromQuery] bool includeArchived = false)
    {
        try
        {
            var articles = await _context.Articles
                .AsNoTracking()
                .Include(a => a.Authorizations)
                    .ThenInclude(auth => auth.WorkPost)
                .Where(a => includeArchived || !a.IsArchived)
                .Select(a => new ArticleSummaryDto
                {
                    Id = a.Id,
                    Reference = a.Reference,
                    Designation = a.Designation,
                    Famille = a.Famille,
                    Unit = a.Unit ?? string.Empty,
                    Pdc = a.Pdc,
                    AvailableFrom = a.StartDate,
                    AvailableTo = a.EndDate,
                    Quantite = a.Quantite,
                    IsArchived = a.IsArchived,
                    PreparationPost = a.Authorizations.Any()
                        ? string.Join(" - ", a.Authorizations.Select(auth => auth.WorkPost!.Designation))
                        : (a.Pdc ?? string.Empty)
                })
                .ToListAsync();

            return Ok(articles);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Server Error: {ex.Message}");
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ArticleDto>> GetArticleById(int id)
    {
        try
        {
            var a = await _context.Articles
                .Include(a => a.PreparationPost)
                .Include(a => a.Authorizations)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (a == null) return NotFound();

            return Ok(new ArticleDto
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
                IsArchived = a.IsArchived,
                PreparationPostId = a.PreparationPostId,
                PreparationPost = a.PreparationPost?.Designation ?? (a.Pdc ?? string.Empty),
                FamilleId = a.FamilleId,
                UniteId = a.UniteId,
                PreparationPostIds = a.Authorizations.Select(auth => auth.WorkPostId).ToList()
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error: {ex.Message}");
        }
    }


    [HttpGet("template")]
    public async Task<IActionResult> GenerateTemplate([FromQuery] bool includeArticles = false)
    {
        try
        {
            var familles = await _context.Familles
                .Select(f => f.Nom)
                .OrderBy(n => n)
                .ToListAsync();

            var unites = await _context.Unites
                .Select(u => u.Nom_unites)
                .OrderBy(n => n)
                .ToListAsync();

            using var workbook = new XLWorkbook();

            // Feuille cachée pour les données de validation (Familles)
            var dataSheet = workbook.Worksheets.Add("Familles_Data");
            for (int i = 0; i < familles.Count; i++)
            {
                dataSheet.Cell(i + 1, 1).Value = familles[i];
            }
            dataSheet.Visibility = XLWorksheetVisibility.Hidden;

            // Feuille cachée pour les données de validation (Unités)
            var unitesSheet = workbook.Worksheets.Add("Unites_Data");
            for (int i = 0; i < unites.Count; i++)
            {
                unitesSheet.Cell(i + 1, 1).Value = unites[i];
            }
            unitesSheet.Visibility = XLWorksheetVisibility.Hidden;

            // Feuille principale
            var sheet = workbook.Worksheets.Add("Import_Modele");

            // En-têtes (basés sur le modèle d'import attendu)
            var headers = new[]
            {
                "Reference", "Designation", "Famille", "Quantité", "Unité de déduction",
                "PDC", "Dépôt pour U2", "Unité pour U2", "Dépôt pour LVR", "Unité pour LVR",
                "Dépôt pour U1", "Unité pour U1", "Dépôt pour U3", "Unité pour U3",
                "Dépôt pour CLS", "Unité pour CLS", "Dépôt d'origine", "Unité pour dépôt d'origine",
                "Lieu de stockage U2", "Lieu de stockage LVR", "Lieu de stockage LVR QUINC",
                "Lieu de stockage U1", "Lieu de stockage U3", "Lieu de stockage CLS",
                "Lieu stk dépôt d'or.", "Statut article (1)", "Début de validité (1)",
                "applicable à compter du", "applicable jusqu'au", "Commentaires",
                "col vide (1)", "Concept", "Date (1)", "Config", "Date (2)", "col vide (2)",
                "MAJ Code péremption 10/12/14", "STATUT 04 10 29/04/2021", "Statut article (2)", "Début de validité (2)"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cell(1, i + 1).Value = headers[i];
            }

            // Style des en-têtes
            var headerRange = sheet.Range(1, 1, 1, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            // Si includeArticles, ajouter tous les articles existants
            if (includeArticles)
            {
                var articles = await _context.Articles.Where(a => !a.IsArchived).ToListAsync();
                int row = 2;
                foreach (var a in articles)
                {
                    sheet.Cell(row, 1).Value = a.Reference;
                    sheet.Cell(row, 2).Value = a.Designation;
                    sheet.Cell(row, 3).Value = a.Famille;
                    sheet.Cell(row, 4).Value = a.Quantite;
                    sheet.Cell(row, 5).Value = a.Unit;
                    sheet.Cell(row, 6).Value = a.Pdc;
                    sheet.Cell(row, 7).Value = a.DepotPourU2;
                    sheet.Cell(row, 8).Value = a.UnitePourU2;
                    sheet.Cell(row, 9).Value = a.DepotPourLvr;
                    sheet.Cell(row, 10).Value = a.UnitePourLvr;
                    sheet.Cell(row, 11).Value = a.DepotPourU1;
                    sheet.Cell(row, 12).Value = a.UnitePourU1;
                    sheet.Cell(row, 13).Value = a.DepotPourU3;
                    sheet.Cell(row, 14).Value = a.UnitePourU3;
                    sheet.Cell(row, 15).Value = a.DepotPourCls;
                    sheet.Cell(row, 16).Value = a.UnitePourCls;
                    sheet.Cell(row, 17).Value = a.DepotOrigine;
                    sheet.Cell(row, 18).Value = a.UniteDepotOrigine;
                    sheet.Cell(row, 19).Value = a.LieuStockageU2;
                    sheet.Cell(row, 20).Value = a.LieuStockageLvr;
                    sheet.Cell(row, 21).Value = a.LieuStockageLvrQuinc;
                    sheet.Cell(row, 22).Value = a.LieuStockageU1;
                    sheet.Cell(row, 23).Value = a.LieuStockageU3;
                    sheet.Cell(row, 24).Value = a.LieuStockageCls;
                    sheet.Cell(row, 25).Value = a.LieuStockageDepotOrigine;
                    sheet.Cell(row, 26).Value = a.StatutArticle1;
                    sheet.Cell(row, 27).Value = a.DebutValidite1;
                    sheet.Cell(row, 28).Value = a.StartDate?.ToString("dd/MM/yyyy");
                    sheet.Cell(row, 29).Value = a.EndDate?.ToString("dd/MM/yyyy");
                    sheet.Cell(row, 30).Value = a.Commentaires;
                    sheet.Cell(row, 31).Value = a.ColVide1;
                    sheet.Cell(row, 32).Value = a.Concept;
                    sheet.Cell(row, 33).Value = a.Date1;
                    sheet.Cell(row, 34).Value = a.Config;
                    sheet.Cell(row, 35).Value = a.Date2;
                    sheet.Cell(row, 36).Value = a.ColVide2;
                    sheet.Cell(row, 37).Value = a.MajCodePeremption101214;
                    sheet.Cell(row, 38).Value = a.Statut041029042021;
                    sheet.Cell(row, 39).Value = a.StatutArticle2;
                    sheet.Cell(row, 40).Value = a.DebutValidite2;
                    row++;
                }
            }

            // Validation des données pour la colonne Famille (index 3, Colonne C)
            var validation = sheet.Range(2, 3, 5000, 3).CreateDataValidation();
            validation.List(dataSheet.Range(1, 1, Math.Max(1, familles.Count), 1));
            validation.IgnoreBlanks = true;
            validation.InCellDropdown = true;
            validation.InputTitle = "Choisissez une famille";
            validation.InputMessage = "Sélectionnez une famille dans la liste déroulante.";
            validation.ErrorStyle = XLErrorStyle.Warning;
            validation.ErrorTitle = "Famille inconnue";
            validation.ErrorMessage = "La valeur saisie ne fait pas partie de la liste. Voulez-vous continuer ?";

            // Validation des données pour les colonnes Unité
            // Colonnes concernées (index 1-based) :
            // "Unité de déduction" -> 5 (E)
            // "Unité pour U2" -> 8 (H)
            // "Unité pour LVR" -> 10 (J)
            // "Unité pour U1" -> 12 (L)
            // "Unité pour U3" -> 14 (N)
            // "Unité pour CLS" -> 16 (P)
            // "Unité pour dépôt d'origine" -> 18 (R)

            int[] uniteColumns = new[] { 5, 8, 10, 12, 14, 16, 18 };

            foreach (var colIndex in uniteColumns)
            {
                var uniteValidation = sheet.Range(2, colIndex, 5000, colIndex).CreateDataValidation();
                uniteValidation.List(unitesSheet.Range(1, 1, Math.Max(1, unites.Count), 1));
                uniteValidation.IgnoreBlanks = true;
                uniteValidation.InCellDropdown = true;
                uniteValidation.InputTitle = "Choisissez une unité";
                uniteValidation.InputMessage = "Sélectionnez une unité dans la liste.";
                uniteValidation.ErrorStyle = XLErrorStyle.Warning;
                uniteValidation.ErrorTitle = "Unité inconnue";
                uniteValidation.ErrorMessage = "La valeur saisie ne fait pas partie de la liste. Voulez-vous continuer ?";
            }

            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            var fileName = includeArticles ? "Export_Articles.xlsx" : "Modele_Import_Articles.xlsx";
            return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de la génération du modèle : {ex.Message}");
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

            var firstRow = rows.First();
            var keys = firstRow.Keys;

            var missingColumns = new List<string>();

            bool hasRef = keys.Any(k => new[] { "Article", "Reference", "Référence", "Ref" }.Contains(k, StringComparer.OrdinalIgnoreCase));
            if (!hasRef) missingColumns.Add("'Référence' (ou 'Article', 'Ref')");

            bool hasDesignation = keys.Any(k => new[] { "Designation", "Désignation" }.Contains(k, StringComparer.OrdinalIgnoreCase));
            if (!hasDesignation) missingColumns.Add("'Désignation'");

            if (missingColumns.Any())
            {
                return BadRequest($"Format incorrect. Colonnes manquantes : {string.Join(", ", missingColumns)}.");
            }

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

            bool AreDifferent(string? dbValue, string? newValue)
            {
                return (dbValue ?? string.Empty).Trim() != (newValue ?? string.Empty).Trim();
            }

            bool AreDatesDifferent(DateTime? dbValue, DateTime? newValue)
            {
                if (dbValue == null && newValue == null) return false;
                if (dbValue == null || newValue == null) return true;
                return dbValue.Value.Date != newValue.Value.Date;
            }

            var refsInExcel = rows.Select(row => Truncate(GetValue(row, "Article", "Reference", "Référence", "Ref"), 50) ?? string.Empty)
                                .Where(r => !string.IsNullOrWhiteSpace(r))
                                .Distinct()
                                .ToList();

            var existingArticles = await _context.Articles
                .AsNoTracking()
                .Where(a => refsInExcel.Contains(a.Reference))
                .ToDictionaryAsync(a => a.Reference, StringComparer.OrdinalIgnoreCase);

            foreach (var row in rows)
            {
                string reference = Truncate(GetValue(row, "Article", "Reference", "Référence", "Ref"), 50) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(reference)) continue;

                string designation = Truncate(GetValue(row, "Designation", "Désignation"), 200) ?? string.Empty;

                var change = new ArticleImportChangeDto
                {
                    Reference = reference,
                    Designation = designation
                };

                if (!existingArticles.TryGetValue(reference, out var existingArticle))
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
                            change.FieldChanges.Add(new FieldChangeDto { FieldName = fieldName, OldValue = dbValue, NewValue = newValue });
                            isUpdated = true;
                        }
                    }

                    CheckChange("Désignation", existingArticle.Designation, designation);
                    CheckChange("Famille", existingArticle.Famille, Truncate(GetValue(row, "Famille"), 50));
                    CheckChange("Quantité", existingArticle.Quantite, GetValue(row, "Quantité", "Quantite"));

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

            var firstRow = rows.First();
            var keys = firstRow.Keys;

            var missingColumns = new List<string>();

            bool hasRef = keys.Any(k => new[] { "Article", "Reference", "Référence", "Ref" }.Contains(k, StringComparer.OrdinalIgnoreCase));
            if (!hasRef) missingColumns.Add("'Référence' (ou 'Article', 'Ref')");

            bool hasDesignation = keys.Any(k => new[] { "Designation", "Désignation" }.Contains(k, StringComparer.OrdinalIgnoreCase));
            if (!hasDesignation) missingColumns.Add("'Désignation'");

            if (missingColumns.Any())
            {
                return BadRequest($"Format incorrect. Colonnes manquantes : {string.Join(", ", missingColumns)}.");
            }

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

            bool AreDifferent(string? dbValue, string? newValue)
            {
                return (dbValue ?? string.Empty).Trim() != (newValue ?? string.Empty).Trim();
            }

            bool AreDatesDifferent(DateTime? dbValue, DateTime? newValue)
            {
                if (dbValue == null && newValue == null) return false;
                if (dbValue == null || newValue == null) return true;
                return dbValue.Value.Date != newValue.Value.Date;
            }


            var famillesCache = await _context.Familles.ToListAsync();
            var unitesCache = await _context.Unites.ToListAsync();
            var workPostsCache = await _context.WorkPosts.ToListAsync();

            var refsInExcel = rows.Select(row => Truncate(GetValue(row, "Article", "Reference", "Référence", "Ref"), 50) ?? string.Empty)
                                 .Where(r => !string.IsNullOrWhiteSpace(r))
                                 .Distinct()
                                 .ToList();

            var existingArticles = await _context.Articles
                .Include(a => a.Authorizations)
                .Where(a => refsInExcel.Contains(a.Reference))
                .ToDictionaryAsync(a => a.Reference, StringComparer.OrdinalIgnoreCase);

            var now = DateTime.UtcNow;

            foreach (var row in rows)
            {
                // Colonne "Article" = Reference (première colonne)
                string reference = Truncate(GetValue(row, "Article", "Reference", "Référence", "Ref"), 50) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(reference)) continue;

                string designation = Truncate(GetValue(row, "Designation", "Désignation"), 200) ?? string.Empty;

                string familleText = Truncate(GetValue(row, "Famille"), 50);
                int? familleId = null;
                if (!string.IsNullOrWhiteSpace(familleText))
                {
                    var foundFamille = famillesCache.FirstOrDefault(f => f.Nom.Equals(familleText, StringComparison.OrdinalIgnoreCase));
                    if (foundFamille != null) familleId = foundFamille.Id;
                }

                string uniteText = Truncate(GetValue(row, "Unité de déduction"), 50);
                int? uniteId = null;
                if (!string.IsNullOrWhiteSpace(uniteText))
                {
                    var foundUnite = unitesCache.FirstOrDefault(u => u.Nom_unites.Equals(uniteText, StringComparison.OrdinalIgnoreCase));
                    if (foundUnite != null) uniteId = foundUnite.Id;
                }

                string pdcText = GetValue(row, "PDC");
                var validWorkPosts = new List<WorkPost>();
                if (!string.IsNullOrWhiteSpace(pdcText))
                {
                    var parts = pdcText.Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var part in parts)
                    {
                        var trimmedInfo = part.Trim();
                        var foundPdc = workPostsCache.FirstOrDefault(wp => wp.PostCharge.Equals(trimmedInfo, StringComparison.OrdinalIgnoreCase));
                        if (foundPdc != null) validWorkPosts.Add(foundPdc);
                    }
                }

                string cleanPdcString = validWorkPosts.Any()
                    ? string.Join("-", validWorkPosts.Select(wp => wp.PostCharge)) + "-"
                    : pdcText;


                // Vérifier si l'article existe déjà par sa référence
                existingArticles.TryGetValue(reference, out var existingArticle);

                if (existingArticle != null)
                {
                    // Mise à jour de l'article existant
                    bool isModified = false;
                    void UpdateIfChanged(Action<string?> setter, string? currentValue, string? newValue)
                    {
                        if (AreDifferent(currentValue, newValue)) { setter(newValue); isModified = true; }
                    }
                    void UpdateIntIfChanged(Action<int?> setter, int? currentValue, int? newValue)
                    {
                        if (currentValue != newValue) { setter(newValue); isModified = true; }
                    }
                    void UpdateDateIfChanged(Action<DateTime?> setter, DateTime? currentValue, DateTime? newValue)
                    {
                        if (AreDatesDifferent(currentValue, newValue)) { setter(newValue); isModified = true; }
                    }

                    UpdateIfChanged(v => existingArticle.Designation = v!, existingArticle.Designation, designation);
                    UpdateIfChanged(v => existingArticle.Famille = v, existingArticle.Famille, familleText);
                    UpdateIntIfChanged(v => existingArticle.FamilleId = v, existingArticle.FamilleId, familleId);

                    UpdateIfChanged(v => existingArticle.Quantite = v, existingArticle.Quantite, GetValue(row, "Quantité", "Quantite"));
                    if (validWorkPosts.Any())
                    {
                        UpdateIfChanged(v => existingArticle.Pdc = v, existingArticle.Pdc, cleanPdcString);
                    }
                    else
                    {
                        UpdateIfChanged(v => existingArticle.Pdc = v, existingArticle.Pdc, pdcText);
                    }


                    UpdateIfChanged(v => existingArticle.DepotPourU2 = v, existingArticle.DepotPourU2, GetValue(row, "Dépôt pour U2"));
                    UpdateIfChanged(v => existingArticle.UnitePourU2 = v, existingArticle.UnitePourU2, GetValue(row, "Unité pour U2"));
                    UpdateIfChanged(v => existingArticle.DepotPourLvr = v, existingArticle.DepotPourLvr, GetValue(row, "Dépôt pour LVR"));
                    UpdateIfChanged(v => existingArticle.UnitePourLvr = v, existingArticle.UnitePourLvr, GetValue(row, "Unité pour LVR"));
                    UpdateIfChanged(v => existingArticle.DepotPourU1 = v, existingArticle.DepotPourU1, GetValue(row, "Dépôt pour U1"));
                    UpdateIfChanged(v => existingArticle.UnitePourU1 = v, existingArticle.UnitePourU1, GetValue(row, "Unité pour U1"));
                    UpdateIfChanged(v => existingArticle.DepotPourU3 = v, existingArticle.DepotPourU3, GetValue(row, "Dépôt pour U3"));
                    UpdateIfChanged(v => existingArticle.UnitePourU3 = v, existingArticle.UnitePourU3, GetValue(row, "Unité pour U3"));
                    UpdateIfChanged(v => existingArticle.DepotPourCls = v, existingArticle.DepotPourCls, GetValue(row, "Dépôt pour CLS"));
                    UpdateIfChanged(v => existingArticle.UnitePourCls = v, existingArticle.UnitePourCls, GetValue(row, "Unité pour CLS"));
                    UpdateIfChanged(v => existingArticle.DepotOrigine = v, existingArticle.DepotOrigine, GetValue(row, "Dépôt d'origine"));
                    UpdateIfChanged(v => existingArticle.UniteDepotOrigine = v, existingArticle.UniteDepotOrigine, GetValue(row, "Unité pour dépôt d'origine"));
                    UpdateIfChanged(v => existingArticle.LieuStockageU2 = v, existingArticle.LieuStockageU2, GetValue(row, "Lieu de stockage U2"));
                    UpdateIfChanged(v => existingArticle.LieuStockageLvr = v, existingArticle.LieuStockageLvr, GetValue(row, "Lieu de stockage LVR"));
                    UpdateIfChanged(v => existingArticle.LieuStockageLvrQuinc = v, existingArticle.LieuStockageLvrQuinc, GetValue(row, "Lieu de stockage LVR QUINC"));
                    UpdateIfChanged(v => existingArticle.LieuStockageU1 = v, existingArticle.LieuStockageU1, GetValue(row, "Lieu de stockage U1"));
                    UpdateIfChanged(v => existingArticle.LieuStockageU3 = v, existingArticle.LieuStockageU3, GetValue(row, "Lieu de stockage U3"));
                    UpdateIfChanged(v => existingArticle.LieuStockageCls = v, existingArticle.LieuStockageCls, GetValue(row, "Lieu de stockage CLS"));
                    UpdateIfChanged(v => existingArticle.LieuStockageDepotOrigine = v, existingArticle.LieuStockageDepotOrigine, GetValue(row, "Lieu stk dépôt d'or."));
                    UpdateIfChanged(v => existingArticle.StatutArticle1 = v, existingArticle.StatutArticle1, GetValue(row, "Statut article (1)"));
                    UpdateIfChanged(v => existingArticle.DebutValidite1 = v, existingArticle.DebutValidite1, GetValue(row, "Début de validité (1)"));
                    UpdateDateIfChanged(v => existingArticle.StartDate = v, existingArticle.StartDate, ParseDate(GetValue(row, "applicable à compter du")));
                    UpdateDateIfChanged(v => existingArticle.EndDate = v, existingArticle.EndDate, ParseDate(GetValue(row, "applicable jusqu'au")));
                    UpdateIfChanged(v => existingArticle.Commentaires = v, existingArticle.Commentaires, GetValue(row, "Commentaires"));

                    UpdateIfChanged(v => existingArticle.Unit = v, existingArticle.Unit, uniteText);
                    UpdateIntIfChanged(v => existingArticle.UniteId = v, existingArticle.UniteId, uniteId);

                    UpdateIfChanged(v => existingArticle.ColVide1 = v, existingArticle.ColVide1, GetValue(row, "col vide (1)"));
                    UpdateIfChanged(v => existingArticle.Concept = v, existingArticle.Concept, GetValue(row, "Concept"));
                    UpdateIfChanged(v => existingArticle.Date1 = v, existingArticle.Date1, GetValue(row, "Date (1)"));
                    UpdateIfChanged(v => existingArticle.Config = v, existingArticle.Config, GetValue(row, "Config"));
                    UpdateIfChanged(v => existingArticle.Date2 = v, existingArticle.Date2, GetValue(row, "Date (2)"));
                    UpdateIfChanged(v => existingArticle.ColVide2 = v, existingArticle.ColVide2, GetValue(row, "col vide (2)"));
                    UpdateIfChanged(v => existingArticle.MajCodePeremption101214 = v, existingArticle.MajCodePeremption101214, GetValue(row, "MAJ Code péremption 10/12/14"));
                    UpdateIfChanged(v => existingArticle.Statut041029042021 = v, existingArticle.Statut041029042021, GetValue(row, "STATUT 04 10 29/04/2021"));
                    UpdateIfChanged(v => existingArticle.StatutArticle2 = v, existingArticle.StatutArticle2, GetValue(row, "Statut article (2)"));
                    UpdateIfChanged(v => existingArticle.DebutValidite2 = v, existingArticle.DebutValidite2, GetValue(row, "Début de validité (2)"));

                    if (validWorkPosts.Any())
                    {
                        var primary = validWorkPosts.FirstOrDefault();
                        if (primary != null && existingArticle.PreparationPostId != primary.Id)
                        {
                            existingArticle.PreparationPostId = primary.Id;
                            isModified = true;
                        }

                        bool authChanged = false;
                        var currentAuthIds = existingArticle.Authorizations.Select(a => a.WorkPostId).ToList();
                        var newAuthIds = validWorkPosts.Select(wp => wp.Id).Distinct().ToList();

                        var toRemove = existingArticle.Authorizations.Where(a => !newAuthIds.Contains(a.WorkPostId)).ToList();
                        if (toRemove.Any())
                        {
                            _context.ArticleWorkPostAuthorizations.RemoveRange(toRemove);
                            authChanged = true;
                        }

                        foreach (var newId in newAuthIds)
                        {
                            if (!currentAuthIds.Contains(newId))
                            {
                                _context.ArticleWorkPostAuthorizations.Add(new ArticleWorkPostAuthorization
                                {
                                    ArticleId = existingArticle.Id,
                                    WorkPostId = newId,
                                    IsAuthorized = true
                                });
                                authChanged = true;
                            }
                        }
                        if (authChanged) isModified = true;
                    }

                    if (isModified)
                    {
                        existingArticle.UpdatedAt = now;
                        updated++;
                    }
                }
                else
                {
                    // Création d'un nouvel article
                    var newArticle = new Article
                    {
                        Reference = reference,
                        Designation = designation,
                        Famille = familleText,
                        FamilleId = familleId,
                        Quantite = GetValue(row, "Quantité", "Quantite"),
                        Pdc = cleanPdcString, // Use clean string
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
                        Unit = uniteText,
                        UniteId = uniteId,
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
                        UpdatedAt = now,
                        PreparationPostId = validWorkPosts.FirstOrDefault()?.Id
                    };

                    _context.Articles.Add(newArticle);
                    await _context.SaveChangesAsync();

                    foreach (var wp in validWorkPosts)
                    {
                        _context.ArticleWorkPostAuthorizations.Add(new ArticleWorkPostAuthorization
                        {
                            ArticleId = newArticle.Id,
                            WorkPostId = wp.Id,
                            IsAuthorized = true
                        });
                    }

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

        existingArticle.Reference = articleDto.Reference;
        existingArticle.Designation = articleDto.Designation;
        existingArticle.Famille = articleDto.Famille;
        existingArticle.Quantite = articleDto.Quantite;
        existingArticle.Pdc = articleDto.Pdc;
        existingArticle.DepotPourU1 = articleDto.DepotPourU1;
        existingArticle.DepotPourU2 = articleDto.DepotPourU2;
        existingArticle.DepotPourU3 = articleDto.DepotPourU3;
        existingArticle.DepotPourLvr = articleDto.DepotPourLvr;
        existingArticle.DepotPourCls = articleDto.DepotPourCls;
        existingArticle.UnitePourU1 = articleDto.UnitePourU1;
        existingArticle.UnitePourU2 = articleDto.UnitePourU2;
        existingArticle.UnitePourU3 = articleDto.UnitePourU3;
        existingArticle.UnitePourLvr = articleDto.UnitePourLvr;
        existingArticle.UnitePourCls = articleDto.UnitePourCls;
        existingArticle.DepotOrigine = articleDto.DepotOrigine;
        existingArticle.UniteDepotOrigine = articleDto.UniteDepotOrigine;
        existingArticle.LieuStockageU1 = articleDto.LieuStockageU1;
        existingArticle.LieuStockageU2 = articleDto.LieuStockageU2;
        existingArticle.LieuStockageU3 = articleDto.LieuStockageU3;
        existingArticle.LieuStockageLvr = articleDto.LieuStockageLvr;
        existingArticle.LieuStockageLvrQuinc = articleDto.LieuStockageLvrQuinc;
        existingArticle.LieuStockageCls = articleDto.LieuStockageCls;
        existingArticle.LieuStockageDepotOrigine = articleDto.LieuStockageDepotOrigine;
        existingArticle.StatutArticle1 = articleDto.StatutArticle1;
        existingArticle.DebutValidite1 = articleDto.DebutValidite1;
        existingArticle.StartDate = articleDto.AvailableFrom;
        existingArticle.EndDate = articleDto.AvailableTo;
        existingArticle.Commentaires = articleDto.Commentaires;
        existingArticle.Unit = articleDto.Unit;
        existingArticle.ColVide1 = articleDto.ColVide1;
        existingArticle.Concept = articleDto.Concept;
        existingArticle.Date1 = articleDto.Date1;
        existingArticle.Config = articleDto.Config;
        existingArticle.Date2 = articleDto.Date2;
        existingArticle.ColVide2 = articleDto.ColVide2;
        existingArticle.MajCodePeremption101214 = articleDto.MajCodePeremption101214;
        existingArticle.Statut041029042021 = articleDto.Statut041029042021;
        existingArticle.StatutArticle2 = articleDto.StatutArticle2;
        existingArticle.DebutValidite2 = articleDto.DebutValidite2;
        existingArticle.UpdatedAt = DateTime.UtcNow;
        existingArticle.PreparationPostId = articleDto.PreparationPostId;

        // Lookup Famille name if ID is present
        if (articleDto.FamilleId > 0)
        {
            var famille = await _context.Familles.FindAsync(articleDto.FamilleId);
            if (famille != null) existingArticle.Famille = famille.Nom;
        }

        // Lookup Unite name if ID is present
        if (articleDto.UniteId > 0)
        {
            var unite = await _context.Unites.FindAsync(articleDto.UniteId);
            if (unite != null) existingArticle.Unit = unite.Nom_unites;
        }



        if (articleDto.PreparationPostIds != null)
        {
            // 1. Gérer les autorisations (Many-to-Many)
            var currentAuths = await _context.ArticleWorkPostAuthorizations
                .Where(a => a.ArticleId == id)
                .ToListAsync();

            // Supprimer ceux qui ne sont plus présents
            var toRemove = currentAuths.Where(a => !articleDto.PreparationPostIds.Contains(a.WorkPostId)).ToList();
            _context.ArticleWorkPostAuthorizations.RemoveRange(toRemove);

            // Ajouter les nouveaux
            var existingIds = currentAuths.Select(a => a.WorkPostId).ToList();
            var newIds = articleDto.PreparationPostIds.Where(id => !existingIds.Contains(id)).ToList();
            foreach (var newId in newIds)
            {
                // Vérifier existence WorkPost
                if (await _context.WorkPosts.AnyAsync(w => w.Id == newId))
                {
                    _context.ArticleWorkPostAuthorizations.Add(new ArticleWorkPostAuthorization
                    {
                        ArticleId = id,
                        WorkPostId = newId,
                        IsAuthorized = true
                    });
                }
            }

            // 2. Mettre à jour la colonne texte PDC avec les noms des postes
            await _context.SaveChangesAsync(); // Save first to insure auths are valid if needed, but here we need names.

            // Récupérer les noms des postes actuels
            var postNames = await _context.WorkPosts
                .Where(p => articleDto.PreparationPostIds.Contains(p.Id))
                .OrderBy(p => p.PostCharge)
                .Select(p => p.PostCharge)
                .ToListAsync();

            existingArticle.Pdc = string.Join("-", postNames) + "-";

            // 3. Mettre à jour l'ancien champ clé étrangère unique (le premier ou null)
            existingArticle.PreparationPostId = articleDto.PreparationPostIds.FirstOrDefault();
            if (existingArticle.PreparationPostId == 0) existingArticle.PreparationPostId = null;
        }
        else // Si null, on ne touche pas ou on vide ? Supposons que liste vide = suppression
        {
            // Si pas de liste fournie (null), on ne fait rien ? Ou on considère comme vide ? 
            // Dans le DTO c'est init à new(), donc vide si pas de séléction.
            // On assume que le frontend envoie toujours la liste.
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
            return NotFound($"Article avec Id={id} non trouvé.");

        try
        {
            _context.Articles.Remove(article);
            await _context.SaveChangesAsync();
            return Ok("Article supprimé avec succès.");
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erreur lors de la suppression : {ex.Message}");
        }
    }

    [HttpPatch("{id}/archive")]
    public async Task<IActionResult> ArchiveArticle(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null)
        {
            return NotFound($"Article with ID {id} not found");
        }

        article.IsArchived = true;
        article.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPatch("{id}/unarchive")]
    public async Task<IActionResult> UnarchiveArticle(int id)
    {
        var article = await _context.Articles.FindAsync(id);
        if (article == null)
        {
            return NotFound($"Article with ID {id} not found");
        }

        article.IsArchived = false;
        article.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }


    [HttpPost]
    public async Task<ActionResult> CreateArticle([FromBody] ArticleDto dto)
    {
        if (_context.Articles == null) return Problem("Table Articles introuvable dans le DbContext");

        var article = new Article
        {
            Reference = dto.Reference,
            Designation = dto.Designation,
            Famille = dto.Famille,
            Quantite = dto.Quantite,
            Pdc = dto.Pdc,
            DepotPourU1 = dto.DepotPourU1,
            DepotPourU2 = dto.DepotPourU2,
            DepotPourU3 = dto.DepotPourU3,
            DepotPourLvr = dto.DepotPourLvr,
            DepotPourCls = dto.DepotPourCls,
            UnitePourU1 = dto.UnitePourU1,
            UnitePourU2 = dto.UnitePourU2,
            UnitePourU3 = dto.UnitePourU3,
            UnitePourLvr = dto.UnitePourLvr,
            UnitePourCls = dto.UnitePourCls,
            DepotOrigine = dto.DepotOrigine,
            UniteDepotOrigine = dto.UniteDepotOrigine,
            LieuStockageU1 = dto.LieuStockageU1,
            LieuStockageU2 = dto.LieuStockageU2,
            LieuStockageU3 = dto.LieuStockageU3,
            LieuStockageLvr = dto.LieuStockageLvr,
            LieuStockageLvrQuinc = dto.LieuStockageLvrQuinc,
            LieuStockageCls = dto.LieuStockageCls,
            LieuStockageDepotOrigine = dto.LieuStockageDepotOrigine,
            StatutArticle1 = dto.StatutArticle1,
            DebutValidite1 = dto.DebutValidite1,
            StartDate = dto.AvailableFrom,
            EndDate = dto.AvailableTo,
            Commentaires = dto.Commentaires,
            Unit = dto.Unit,
            ColVide1 = dto.ColVide1,
            Concept = dto.Concept,
            Date1 = dto.Date1,
            Config = dto.Config,
            Date2 = dto.Date2,
            ColVide2 = dto.ColVide2,
            MajCodePeremption101214 = dto.MajCodePeremption101214,
            Statut041029042021 = dto.Statut041029042021,
            StatutArticle2 = dto.StatutArticle2,
            DebutValidite2 = dto.DebutValidite2,
            IsArchived = dto.IsArchived,
            FamilleId = dto.FamilleId,
            UniteId = dto.UniteId,
            PreparationPostId = dto.PreparationPostIds?.FirstOrDefault() == 0 ? null : dto.PreparationPostIds?.FirstOrDefault()
        };

        // Lookup Famille name if ID is present but name is missing
        if (dto.FamilleId > 0 && string.IsNullOrEmpty(article.Famille))
        {
            var famille = await _context.Familles.FindAsync(dto.FamilleId);
            if (famille != null) article.Famille = famille.Nom;
        }

        // Lookup Unite name if ID is present but name is missing
        if (dto.UniteId > 0 && string.IsNullOrEmpty(article.Unit))
        {
            var unite = await _context.Unites.FindAsync(dto.UniteId);
            if (unite != null) article.Unit = unite.Nom_unites;
        }

        _context.Articles.Add(article);
        await _context.SaveChangesAsync();

        // Gestion des autorisations (Many-to-Many)
        if (dto.PreparationPostIds != null && dto.PreparationPostIds.Any())
        {
            foreach (var pid in dto.PreparationPostIds)
            {
                if (await _context.WorkPosts.AnyAsync(w => w.Id == pid))
                {
                    _context.ArticleWorkPostAuthorizations.Add(new ArticleWorkPostAuthorization
                    {
                        ArticleId = article.Id,
                        WorkPostId = pid,
                        IsAuthorized = true
                    });
                }
            }
            // Mise à jour PDC text
            var postNames = await _context.WorkPosts
                .Where(p => dto.PreparationPostIds.Contains(p.Id))
                .OrderBy(p => p.PostCharge)
                .Select(p => p.PostCharge)
                .ToListAsync();

            article.Pdc = string.Join("-", postNames) + "-";
            await _context.SaveChangesAsync();
        }

        return Ok("Article créé avec succès !");
    }
}

