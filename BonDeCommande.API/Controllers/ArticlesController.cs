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

    private static readonly string[] _refKeys = { "Article", "Reference", "Référence", "Ref", "Code Article", "Code" };
    private static readonly string[] _designKeys = { "Designation", "Désignation", "Libelle", "Libellé", "Description" };
    private static readonly string[] _familleKeys = { "Famille", "Family", "Groupe", "Catégorie", "Categorie" };
    private static readonly string[] _uniteKeys = { "Unité de déduction", "Unite de deduction", "Unité", "Unite" };
    private static readonly string[] _qteKeys = { "Quantité", "Quantite", "Qte", "Qty" };
    private static readonly string[] _pdcKeys = { "PDC", "Poste", "Poste de charge", "Atelier" };

    private static readonly string[] _u1DepotKeys = { "Dépôt pour U1", "Depot pour U1", "Dépôt U1", "Depot U1", "U1 Dépôt", "U1 Depot", "U1 DEP", "DEP U1", "DEPOT_U1", "Poste U1" };
    private static readonly string[] _u1UnitKeys = { "Unité pour U1", "Unite pour U1", "Unité U1", "Unite U1", "U1 Unité", "U1 Unite", "UNIT U1", "U1 UNIT" };
    private static readonly string[] _u2DepotKeys = { "Dépôt pour U2", "Depot pour U2", "Dépôt U2", "Depot U2", "U2 Dépôt", "U2 Depot", "U2 DEP", "DEP U2", "DEPOT_U2", "Poste U2" };
    private static readonly string[] _u2UnitKeys = { "Unité pour U2", "Unite pour U2", "Unité U2", "Unite U2", "U2 Unité", "U2 Unite", "UNIT U2", "U2 UNIT" };
    private static readonly string[] _u3DepotKeys = { "Dépôt pour U3", "Depot pour U3", "Dépôt U3", "Depot U3", "U3 Dépôt", "U3 Depot", "U3 DEP", "DEP U3", "DEPOT_U3", "Poste U3" };
    private static readonly string[] _u3UnitKeys = { "Unité pour U3", "Unite pour U3", "Unité U3", "Unite U3", "U3 Unité", "U3 Unite", "UNIT U3", "U3 UNIT" };
    private static readonly string[] _lvrDepotKeys = { "Dépôt pour LVR", "Depot pour LVR", "Dépôt LVR", "Depot LVR", "LVR Dépôt", "LVR Depot", "LVR DEP", "DEP LVR", "DEPOT_LVR", "Poste LVR" };
    private static readonly string[] _lvrUnitKeys = { "Unité pour LVR", "Unite pour LVR", "Unité LVR", "Unite LVR", "LVR Unité", "LVR Unite", "UNIT LVR", "LVR UNIT" };
    private static readonly string[] _clsDepotKeys = { "Dépôt pour CLS", "Depot pour CLS", "Dépôt CLS", "Depot CLS", "CLS Dépôt", "CLS Depot", "CLS DEP", "DEP CLS", "DEPOT_CLS", "Poste CLS" };
    private static readonly string[] _clsUnitKeys = { "Unité pour CLS", "Unite pour CLS", "Unité CLS", "Unite CLS", "CLS Unité", "CLS Unite", "UNIT CLS", "CLS UNIT" };
    private static readonly string[] _origDepotKeys = { "Dépôt d'origine", "Depot d'origine", "Dépôt Origine", "Depot Origine", "Origine Depot", "Origine Dépôt", "DEP OR", "DEPOT_ORIGINE" };
    private static readonly string[] _origUnitKeys = { "Unité pour dépôt d'origine", "Unite pour depot d'origine", "Unité Dépôt Origine", "Unite Depot Origine", "UNIT OR" };

    private static readonly string[] _stkU1Keys = { "Lieu de stockage U1", "Stockage U1", "Lieu Stockage U1", "U1 Stockage", "U1 Lieu" };
    private static readonly string[] _stkU2Keys = { "Lieu de stockage U2", "Stockage U2", "Lieu Stockage U2", "U2 Stockage", "U2 Lieu" };
    private static readonly string[] _stkU3Keys = { "Lieu de stockage U3", "Stockage U3", "Lieu Stockage U3", "U3 Stockage", "U3 Lieu" };
    private static readonly string[] _stkLvrKeys = { "Lieu de stockage LVR", "Stockage LVR", "Lieu Stockage LVR", "LVR Stockage", "LVR Lieu" };
    private static readonly string[] _stkLvrQKeys = { "Lieu de stockage LVR QUINC", "Stockage LVR QUINC", "LVR QUINC Stockage" };
    private static readonly string[] _stkClsKeys = { "Lieu de stockage CLS", "Stockage CLS", "Lieu Stockage CLS", "CLS Stockage", "CLS Lieu" };
    private static readonly string[] _stkOrigKeys = { "Lieu stk dépôt d'or.", "Lieu de stockage Dépôt Origine", "Stockage Dépôt Origine", "Origine Stockage" };

    public ArticlesController(MESDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ArticleDto>>> GetArticles([FromQuery] bool includeArchived = false, [FromQuery] string? actingUser = null)
    {
        try
        {
            if (_context.Articles == null)
            {
                return Problem(
                    detail: "La table Articles n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                    statusCode: 500,
                    title: "Erreur de configuration de la base de données"
                );
            }

            var query = _context.Articles
                .AsNoTracking()
                .Where(a => includeArchived || !a.IsArchived);

            var articles = await query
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
                    IsArchived = a.IsArchived,
                    PreparationPostId = a.PreparationPostId,
                    Pdc = a.Pdc,
                    PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation : (a.Pdc ?? string.Empty)
                })
                .ToListAsync();

            return Ok(articles);
        }
        catch (DbUpdateException dbEx)
        {
            return Problem(
                detail: $"Erreur de base de données lors du chargement des articles. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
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
                detail: $"Une erreur inattendue s'est produite lors du chargement des articles: {ex.Message}",
                statusCode: 500,
                title: "Erreur serveur"
            );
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
                    DepotOrigine = a.DepotOrigine,
                    PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation
                        : !string.IsNullOrEmpty(a.DepotPourU1) ? a.DepotPourU1
                        : !string.IsNullOrEmpty(a.DepotPourU2) ? a.DepotPourU2
                        : !string.IsNullOrEmpty(a.DepotPourU3) ? a.DepotPourU3
                        : !string.IsNullOrEmpty(a.DepotPourCls) ? a.DepotPourCls
                        : !string.IsNullOrEmpty(a.DepotOrigine) ? a.DepotOrigine
                        : (a.Pdc ?? string.Empty),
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
                    DepotPourU1 = a.DepotPourU1,
                    DepotPourU2 = a.DepotPourU2,
                    DepotOrigine = a.DepotOrigine,
                    IsArchived = a.IsArchived,
                    PreparationPost = a.Authorizations.Any()
                        ? string.Join(" - ", a.Authorizations.Select(auth => auth.WorkPost!.Designation))
                        : !string.IsNullOrEmpty(a.DepotPourU1) ? a.DepotPourU1
                        : !string.IsNullOrEmpty(a.DepotPourU2) ? a.DepotPourU2
                        : !string.IsNullOrEmpty(a.DepotPourU3) ? a.DepotPourU3
                        : !string.IsNullOrEmpty(a.DepotPourCls) ? a.DepotPourCls
                        : !string.IsNullOrEmpty(a.DepotOrigine) ? a.DepotOrigine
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
                PreparationPost = a.PreparationPost?.Designation
                    ?? a.DepotPourU1
                    ?? a.DepotPourU2
                    ?? a.DepotPourU3
                    ?? a.DepotPourCls
                    ?? a.DepotOrigine
                    ?? (a.Pdc ?? string.Empty),
                FamilleId = a.FamilleId,
                UniteId = a.UniteId,
                PreparationPostIds = a.Authorizations.Select(auth => auth.WorkPostId).ToList()
            });
        }
        catch (DbUpdateException dbEx)
        {
            return Problem(
                detail: $"Erreur de base de données lors du chargement des articles. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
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
                "PDC",
                "Dépôt pour U1", "Unité pour U1",
                "Dépôt pour U2", "Unité pour U2",
                "Dépôt pour U3", "Unité pour U3",
                "Dépôt pour LVR", "Unité pour LVR",
                "Dépôt pour CLS", "Unité pour CLS",
                "Dépôt d'origine", "Unité pour dépôt d'origine",
                "Lieu de stockage U1",
                "Lieu de stockage U2",
                "Lieu de stockage U3",
                "Lieu de stockage LVR",
                "Lieu de stockage LVR QUINC",
                "Lieu de stockage CLS",
                "Lieu stk dépôt d'or.",
                "Statut article (1)", "Début de validité (1)",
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
                    sheet.Cell(row, 7).Value = a.DepotPourU1;
                    sheet.Cell(row, 8).Value = a.UnitePourU1;
                    sheet.Cell(row, 9).Value = a.DepotPourU2;
                    sheet.Cell(row, 10).Value = a.UnitePourU2;
                    sheet.Cell(row, 11).Value = a.DepotPourU3;
                    sheet.Cell(row, 12).Value = a.UnitePourU3;
                    sheet.Cell(row, 13).Value = a.DepotPourLvr;
                    sheet.Cell(row, 14).Value = a.UnitePourLvr;
                    sheet.Cell(row, 15).Value = a.DepotPourCls;
                    sheet.Cell(row, 16).Value = a.UnitePourCls;
                    sheet.Cell(row, 17).Value = a.DepotOrigine;
                    sheet.Cell(row, 18).Value = a.UniteDepotOrigine;
                    sheet.Cell(row, 19).Value = a.LieuStockageU1;
                    sheet.Cell(row, 20).Value = a.LieuStockageU2;
                    sheet.Cell(row, 21).Value = a.LieuStockageU3;
                    sheet.Cell(row, 22).Value = a.LieuStockageLvr;
                    sheet.Cell(row, 23).Value = a.LieuStockageLvrQuinc;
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
        catch (DbUpdateException dbEx)
        {
            return Problem(
                detail: $"Erreur d'accès à la base de données lors de la génération du modèle: {dbEx.InnerException?.Message ?? dbEx.Message}",
                statusCode: 500,
                title: "Erreur de base de données"
            );
        }
        catch (InvalidOperationException ioEx)
        {
            return Problem(
                detail: $"Erreur de génération Excel: {ioEx.Message}. Vérifiez que les bibliothèques Excel sont correctement installées.",
                statusCode: 500,
                title: "Erreur de génération"
            );
        }
        catch (Exception ex)
        {
            return Problem(
                detail: $"Erreur inattendue lors de la génération du modèle Excel: {ex.Message}",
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

            var firstRow = rows.First();
            var nkMap = new Dictionary<string, string>();
            foreach (var k in firstRow.Keys) { var nk = NormalizeKey(k); if (!string.IsNullOrEmpty(nk) && !nkMap.ContainsKey(nk)) nkMap[nk] = k; }

            bool hasRef = _refKeys.Any(k => nkMap.ContainsKey(NormalizeKey(k)));
            bool hasDesignation = _designKeys.Any(k => nkMap.ContainsKey(NormalizeKey(k)));

            if (!hasRef || !hasDesignation)
                return BadRequest("Format incorrect. Colonnes 'Référence' et 'Désignation' obligatoires.");

            bool hasDesignation = keys.Any(k => new[] { "Designation", "Désignation" }.Contains(k, StringComparer.OrdinalIgnoreCase));
            if (!hasDesignation) missingColumns.Add("'Désignation'");

            if (missingColumns.Any())
            {
                return BadRequest($"Format incorrect. Colonnes manquantes : {string.Join(", ", missingColumns)}.");
            }

            var preview = new ImportPreviewDto();

            var workPostsCache = await _context.WorkPosts.AsNoTracking().ToListAsync();


            var refsInExcel = rows.Select(row =>
            {
                var nk = GetNormalizedKeys(row.Keys);
                return Truncate(GetValueRobustInternal(row, nk, _refKeys), 50);
            })
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .ToList();

            var articlesList = await _context.Articles
                .AsNoTracking()
                .Where(a => refsInExcel.Contains(a.Reference))
                .ToListAsync();

            var existingArticles = new Dictionary<string, Article>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in articlesList)
            {
                if (!string.IsNullOrWhiteSpace(a.Reference) && !existingArticles.ContainsKey(a.Reference))
                    existingArticles[a.Reference] = a;
            }

            foreach (var row in rows)
            {
                var nk = GetNormalizedKeys(row.Keys);
                string reference = Truncate(GetValueRobustInternal(row, nk, _refKeys), 50);
                if (string.IsNullOrWhiteSpace(reference)) continue;

                string designation = Truncate(GetValueRobustInternal(row, nk, _designKeys), 200);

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
                    CheckChange("Famille", existingArticle.Famille, Truncate(GetValueRobustInternal(row, nk, _familleKeys), 50));
                    CheckChange("Quantité", existingArticle.Quantite, GetValueRobustInternal(row, nk, _qteKeys));
                    CheckChange("Unité de déduction", existingArticle.Unit, GetValueRobustInternal(row, nk, _uniteKeys));

                    string pdcExcel = GetValueRobustInternal(row, nk, _pdcKeys);
                    string cleanPdcPreview = pdcExcel;
                    if (!string.IsNullOrWhiteSpace(pdcExcel))
                    {
                        var parts = pdcExcel.Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
                        var validWps = new List<string>();
                        foreach (var p in parts)
                        {
                            var trimmed = p.Trim();
                            var wp = workPostsCache.FirstOrDefault(w => w.PostCharge.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                            if (wp != null) validWps.Add(wp.PostCharge);
                        }
                        if (validWps.Any()) cleanPdcPreview = string.Join("-", validWps) + "-";
                    }
                    CheckChange("PDC", existingArticle.Pdc, cleanPdcPreview);

                    CheckChange("Dépôt pour U1", existingArticle.DepotPourU1, GetValueRobustInternal(row, nk, _u1DepotKeys));
                    CheckChange("Unité pour U1", existingArticle.UnitePourU1, GetValueRobustInternal(row, nk, _u1UnitKeys));
                    CheckChange("Dépôt pour U2", existingArticle.DepotPourU2, GetValueRobustInternal(row, nk, _u2DepotKeys));
                    CheckChange("Unité pour U2", existingArticle.UnitePourU2, GetValueRobustInternal(row, nk, _u2UnitKeys));
                    CheckChange("Dépôt pour U3", existingArticle.DepotPourU3, GetValueRobustInternal(row, nk, _u3DepotKeys));
                    CheckChange("Unité pour U3", existingArticle.UnitePourU3, GetValueRobustInternal(row, nk, _u3UnitKeys));
                    CheckChange("Dépôt pour LVR", existingArticle.DepotPourLvr, GetValueRobustInternal(row, nk, _lvrDepotKeys));
                    CheckChange("Unité pour LVR", existingArticle.UnitePourLvr, GetValueRobustInternal(row, nk, _lvrUnitKeys));
                    CheckChange("Dépôt pour CLS", existingArticle.DepotPourCls, GetValueRobustInternal(row, nk, _clsDepotKeys));
                    CheckChange("Unité pour CLS", existingArticle.UnitePourCls, GetValueRobustInternal(row, nk, _clsUnitKeys));
                    CheckChange("Dépôt Origine", existingArticle.DepotOrigine, GetValueRobustInternal(row, nk, _origDepotKeys));
                    CheckChange("Unité Dépôt Origine", existingArticle.UniteDepotOrigine, GetValueRobustInternal(row, nk, _origUnitKeys));

                    CheckChange("Stockage U1", existingArticle.LieuStockageU1, GetValueRobustInternal(row, nk, _stkU1Keys));
                    CheckChange("Stockage U2", existingArticle.LieuStockageU2, GetValueRobustInternal(row, nk, _stkU2Keys));
                    CheckChange("Stockage U3", existingArticle.LieuStockageU3, GetValueRobustInternal(row, nk, _stkU3Keys));
                    CheckChange("Stockage LVR", existingArticle.LieuStockageLvr, GetValueRobustInternal(row, nk, _stkLvrKeys));
                    CheckChange("Stockage LVR Quinc", existingArticle.LieuStockageLvrQuinc, GetValueRobustInternal(row, nk, _stkLvrQKeys));
                    CheckChange("Stockage CLS", existingArticle.LieuStockageCls, GetValueRobustInternal(row, nk, _stkClsKeys));
                    CheckChange("Stockage Dépôt Or.", existingArticle.LieuStockageDepotOrigine, GetValueRobustInternal(row, nk, _stkOrigKeys));

                    string[] startKeys = { "applicable à compter du", "date debut", "debut validite", "start date" };
                    string[] endKeys = { "applicable jusqu'au", "date fin", "fin validite", "end date" };

                    var newStart = ParseDate(GetValueRobustInternal(row, nk, startKeys));
                    if (AreDatesDifferent(existingArticle.StartDate, newStart))
                    {
                        change.FieldChanges.Add(new FieldChangeDto { FieldName = "Début application", OldValue = existingArticle.StartDate?.ToString("d"), NewValue = newStart?.ToString("d") });
                        isUpdated = true;
                    }

                    var newEnd = ParseDate(GetValueRobustInternal(row, nk, endKeys));
                    if (AreDatesDifferent(existingArticle.EndDate, newEnd))
                    {
                        change.FieldChanges.Add(new FieldChangeDto { FieldName = "Fin application", OldValue = existingArticle.EndDate?.ToString("d"), NewValue = newEnd?.ToString("d") });
                        isUpdated = true;
                    }

                    CheckChange("Commentaires", existingArticle.Commentaires, GetValueRobustInternal(row, nk, "Commentaires", "Commentaire", "Notes", "Note"));

                    CheckChange("col vide (1)", existingArticle.ColVide1, GetValueRobustInternal(row, nk, "col vide (1)"));
                    CheckChange("Concept", existingArticle.Concept, GetValueRobustInternal(row, nk, "Concept"));
                    CheckChange("Date (1)", existingArticle.Date1, GetValueRobustInternal(row, nk, "Date (1)"));
                    CheckChange("Config", existingArticle.Config, GetValueRobustInternal(row, nk, "Config"));
                    CheckChange("Date (2)", existingArticle.Date2, GetValueRobustInternal(row, nk, "Date (2)"));
                    CheckChange("col vide (2)", existingArticle.ColVide2, GetValueRobustInternal(row, nk, "col vide (2)"));
                    CheckChange("MAJ Code péremption 10/12/14", existingArticle.MajCodePeremption101214, GetValueRobustInternal(row, nk, "MAJ Code péremption 10/12/14"));
                    CheckChange("STATUT 04 10 29/04/2021", existingArticle.Statut041029042021, GetValueRobustInternal(row, nk, "STATUT 04 10 29/04/2021"));
                    CheckChange("Statut article (2)", existingArticle.StatutArticle2, GetValueRobustInternal(row, nk, "Statut article (2)"));
                    CheckChange("Début de validité (2)", existingArticle.DebutValidite2, GetValueRobustInternal(row, nk, "Début de validité (2)"));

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

            var famillesCache = await _context.Familles.AsNoTracking().ToListAsync();
            var unitesCache = await _context.Unites.AsNoTracking().ToListAsync();
            var workPostsCache = await _context.WorkPosts.AsNoTracking().ToListAsync();

            var refsInExcel = rows.Select(row =>
            {
                var nk = GetNormalizedKeys(row.Keys);
                return Truncate(GetValueRobustInternal(row, nk, _refKeys), 50);
            })
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .ToList();

            int added = 0;
            int updated = 0;
            var now = DateTime.UtcNow;

            int batchSize = 500;
            for (int i = 0; i < refsInExcel.Count; i += batchSize)
            {
                var batchRefs = refsInExcel.Skip(i).Take(batchSize).ToList();

                var articlesList = await _context.Articles
                    .Include(a => a.Authorizations)
                    .Where(a => batchRefs.Contains(a.Reference))
                    .ToListAsync();

                var existingArticles = new Dictionary<string, Article>(StringComparer.OrdinalIgnoreCase);
                foreach (var a in articlesList)
                {
                    if (!string.IsNullOrWhiteSpace(a.Reference) && !existingArticles.ContainsKey(a.Reference))
                        existingArticles[a.Reference] = a;
                }

                var batchRows = rows.Where(r =>
                {
                    var nk = GetNormalizedKeys(r.Keys);
                    var refVal = Truncate(GetValueRobustInternal(r, nk, _refKeys), 50);
                    return !string.IsNullOrEmpty(refVal) && batchRefs.Contains(refVal, StringComparer.OrdinalIgnoreCase);
                }).ToList();
                foreach (var row in batchRows)
                {
                    var nk = GetNormalizedKeys(row.Keys);
                    string reference = Truncate(GetValueRobustInternal(row, nk, _refKeys), 50);
                    if (string.IsNullOrEmpty(reference)) continue;

                    string designation = Truncate(GetValueRobustInternal(row, nk, _designKeys), 200);

                    string familleText = Truncate(GetValueRobustInternal(row, nk, _familleKeys), 50);
                    int? familleId = null;
                    if (!string.IsNullOrWhiteSpace(familleText))
                        familleId = famillesCache.FirstOrDefault(f => f.Nom.Equals(familleText, StringComparison.OrdinalIgnoreCase))?.Id;

                    string uniteText = Truncate(GetValueRobustInternal(row, nk, _uniteKeys), 50);
                    int? uniteId = null;
                    if (!string.IsNullOrWhiteSpace(uniteText))
                        uniteId = unitesCache.FirstOrDefault(u => u.Nom_unites.Equals(uniteText, StringComparison.OrdinalIgnoreCase))?.Id;

                    string pdcText = GetValueRobustInternal(row, nk, _pdcKeys);
                    string u1Text = GetValueRobustInternal(row, nk, _u1DepotKeys);
                    string u2Text = GetValueRobustInternal(row, nk, _u2DepotKeys);
                    string u3Text = GetValueRobustInternal(row, nk, _u3DepotKeys);
                    string lvrText = GetValueRobustInternal(row, nk, _lvrDepotKeys);
                    string clsText = GetValueRobustInternal(row, nk, _clsDepotKeys);
                    string origText = GetValueRobustInternal(row, nk, _origDepotKeys);

                    var validWorkPosts = new List<WorkPost>();

                    void ResolvePosts(string? text)
                    {
                        if (string.IsNullOrWhiteSpace(text)) return;
                        var parts = text.Split(new[] { '-' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var part in parts)
                        {
                            var trimmed = part.Trim();
                            var found = workPostsCache.FirstOrDefault(wp =>
                                wp.PostCharge.Equals(trimmed, StringComparison.OrdinalIgnoreCase) ||
                                wp.Designation.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                            if (found != null && !validWorkPosts.Any(v => v.Id == found.Id))
                                validWorkPosts.Add(found);
                        }
                    }

                    ResolvePosts(u1Text);
                    ResolvePosts(u2Text);
                    ResolvePosts(u3Text);
                    ResolvePosts(lvrText);
                    ResolvePosts(clsText);
                    ResolvePosts(origText);
                    ResolvePosts(pdcText);

                    string cleanPdcString = validWorkPosts.Any() ? string.Join("-", validWorkPosts.Select(wp => wp.PostCharge)) + "-" : pdcText;

                    if (existingArticles.TryGetValue(reference, out var existingArticle))
                    {
                        bool isModified = false;
                        void UpdateIfChanged(Action<string?> setter, string? cur, string? newVal) { if (AreDifferent(cur, newVal)) { setter(newVal); isModified = true; } }
                        void UpdateIntIfChanged(Action<int?> setter, int? cur, int? newVal) { if (cur != newVal) { setter(newVal); isModified = true; } }
                        void UpdateDateIfChanged(Action<DateTime?> setter, DateTime? cur, DateTime? newVal) { if (AreDatesDifferent(cur, newVal)) { setter(newVal); isModified = true; } }

                        UpdateIfChanged(v => existingArticle.Designation = v!, existingArticle.Designation, designation);
                        UpdateIfChanged(v => existingArticle.Famille = v, existingArticle.Famille, familleText);
                        UpdateIntIfChanged(v => existingArticle.FamilleId = v, existingArticle.FamilleId, familleId);
                        UpdateIfChanged(v => existingArticle.Quantite = v, existingArticle.Quantite, GetValueRobustInternal(row, nk, _qteKeys));
                        UpdateIfChanged(v => existingArticle.Pdc = v, existingArticle.Pdc, cleanPdcString);
                        UpdateIfChanged(v => existingArticle.Unit = v, existingArticle.Unit, uniteText);
                        UpdateIntIfChanged(v => existingArticle.UniteId = v, existingArticle.UniteId, uniteId);

                        UpdateIfChanged(v => existingArticle.DepotPourU1 = v, existingArticle.DepotPourU1, GetValueRobustInternal(row, nk, _u1DepotKeys));
                        UpdateIfChanged(v => existingArticle.UnitePourU1 = v, existingArticle.UnitePourU1, GetValueRobustInternal(row, nk, _u1UnitKeys));
                        UpdateIfChanged(v => existingArticle.DepotPourU2 = v, existingArticle.DepotPourU2, GetValueRobustInternal(row, nk, _u2DepotKeys));
                        UpdateIfChanged(v => existingArticle.UnitePourU2 = v, existingArticle.UnitePourU2, GetValueRobustInternal(row, nk, _u2UnitKeys));
                        UpdateIfChanged(v => existingArticle.DepotPourU3 = v, existingArticle.DepotPourU3, GetValueRobustInternal(row, nk, _u3DepotKeys));
                        UpdateIfChanged(v => existingArticle.UnitePourU3 = v, existingArticle.UnitePourU3, GetValueRobustInternal(row, nk, _u3UnitKeys));
                        UpdateIfChanged(v => existingArticle.DepotPourLvr = v, existingArticle.DepotPourLvr, GetValueRobustInternal(row, nk, _lvrDepotKeys));
                        UpdateIfChanged(v => existingArticle.UnitePourLvr = v, existingArticle.UnitePourLvr, GetValueRobustInternal(row, nk, _lvrUnitKeys));
                        UpdateIfChanged(v => existingArticle.DepotPourCls = v, existingArticle.DepotPourCls, GetValueRobustInternal(row, nk, _clsDepotKeys));
                        UpdateIfChanged(v => existingArticle.UnitePourCls = v, existingArticle.UnitePourCls, GetValueRobustInternal(row, nk, _clsUnitKeys));
                        UpdateIfChanged(v => existingArticle.DepotOrigine = v, existingArticle.DepotOrigine, GetValueRobustInternal(row, nk, _origDepotKeys));
                        UpdateIfChanged(v => existingArticle.UniteDepotOrigine = v, existingArticle.UniteDepotOrigine, GetValueRobustInternal(row, nk, _origUnitKeys));

                        UpdateIfChanged(v => existingArticle.LieuStockageU1 = v, existingArticle.LieuStockageU1, GetValueRobustInternal(row, nk, _stkU1Keys));
                        UpdateIfChanged(v => existingArticle.LieuStockageU2 = v, existingArticle.LieuStockageU2, GetValueRobustInternal(row, nk, _stkU2Keys));
                        UpdateIfChanged(v => existingArticle.LieuStockageU3 = v, existingArticle.LieuStockageU3, GetValueRobustInternal(row, nk, _stkU3Keys));
                        UpdateIfChanged(v => existingArticle.LieuStockageLvr = v, existingArticle.LieuStockageLvr, GetValueRobustInternal(row, nk, _stkLvrKeys));
                        UpdateIfChanged(v => existingArticle.LieuStockageLvrQuinc = v, existingArticle.LieuStockageLvrQuinc, GetValueRobustInternal(row, nk, _stkLvrQKeys));
                        UpdateIfChanged(v => existingArticle.LieuStockageCls = v, existingArticle.LieuStockageCls, GetValueRobustInternal(row, nk, _stkClsKeys));
                        UpdateIfChanged(v => existingArticle.LieuStockageDepotOrigine = v, existingArticle.LieuStockageDepotOrigine, GetValueRobustInternal(row, nk, _stkOrigKeys));

                        UpdateIfChanged(v => existingArticle.StatutArticle1 = v, existingArticle.StatutArticle1, GetValueRobustInternal(row, nk, "Statut article (1)"));
                        UpdateIfChanged(v => existingArticle.DebutValidite1 = v, existingArticle.DebutValidite1, GetValueRobustInternal(row, nk, "Début de validité (1)"));
                        UpdateDateIfChanged(v => existingArticle.StartDate = v, existingArticle.StartDate, ParseDate(GetValueRobustInternal(row, nk, "applicable à compter du", "date debut", "debut validite", "start date")));
                        UpdateDateIfChanged(v => existingArticle.EndDate = v, existingArticle.EndDate, ParseDate(GetValueRobustInternal(row, nk, "applicable jusqu'au", "date fin", "fin validite", "end date")));
                        UpdateIfChanged(v => existingArticle.Commentaires = v, existingArticle.Commentaires, GetValueRobustInternal(row, nk, "Commentaires", "Commentaire", "Notes", "Note"));

                        UpdateIfChanged(v => existingArticle.ColVide1 = v, existingArticle.ColVide1, GetValueRobustInternal(row, nk, "col vide (1)"));
                        UpdateIfChanged(v => existingArticle.Concept = v, existingArticle.Concept, GetValueRobustInternal(row, nk, "Concept"));
                        UpdateIfChanged(v => existingArticle.Date1 = v, existingArticle.Date1, GetValueRobustInternal(row, nk, "Date (1)"));
                        UpdateIfChanged(v => existingArticle.Config = v, existingArticle.Config, GetValueRobustInternal(row, nk, "Config"));
                        UpdateIfChanged(v => existingArticle.Date2 = v, existingArticle.Date2, GetValueRobustInternal(row, nk, "Date (2)"));
                        UpdateIfChanged(v => existingArticle.ColVide2 = v, existingArticle.ColVide2, GetValueRobustInternal(row, nk, "col vide (2)"));
                        UpdateIfChanged(v => existingArticle.MajCodePeremption101214 = v, existingArticle.MajCodePeremption101214, GetValueRobustInternal(row, nk, "MAJ Code péremption 10/12/14"));
                        UpdateIfChanged(v => existingArticle.Statut041029042021 = v, existingArticle.Statut041029042021, GetValueRobustInternal(row, nk, "STATUT 04 10 29/04/2021"));
                        UpdateIfChanged(v => existingArticle.StatutArticle2 = v, existingArticle.StatutArticle2, GetValueRobustInternal(row, nk, "Statut article (2)"));
                        UpdateIfChanged(v => existingArticle.DebutValidite2 = v, existingArticle.DebutValidite2, GetValueRobustInternal(row, nk, "Début de validité (2)"));

                        if (validWorkPosts.Any())
                        {
                            var primary = validWorkPosts.First();
                            if (existingArticle.PreparationPostId != primary.Id) { existingArticle.PreparationPostId = primary.Id; isModified = true; }
                            var currentAuthIds = existingArticle.Authorizations.Select(a => a.WorkPostId).ToList();
                            var newAuthIds = validWorkPosts.Select(wp => wp.Id).Distinct().ToList();
                            var toRemove = existingArticle.Authorizations.Where(a => !newAuthIds.Contains(a.WorkPostId)).ToList();
                            if (toRemove.Any()) { _context.ArticleWorkPostAuthorizations.RemoveRange(toRemove); isModified = true; }
                            foreach (var newId in newAuthIds) { if (!currentAuthIds.Contains(newId)) { _context.ArticleWorkPostAuthorizations.Add(new ArticleWorkPostAuthorization { ArticleId = existingArticle.Id, WorkPostId = newId, IsAuthorized = true }); isModified = true; } }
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
            }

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
        try
        {
            if (id != articleDto.Id)
            {
                return BadRequest(new
                {
                    message = "L'ID de l'URL ne correspond pas à l'ID de l'article dans les données envoyées.",
                    errorType = "ValidationError",
                    field = "Id"
                });
            }

            var existingArticle = await _context.Articles.FindAsync(id);

            if (existingArticle == null)
            {
                return NotFound(new
                {
                    message = $"L'article avec l'ID {id} n'existe pas ou a été supprimé.",
                    errorType = "NotFound"
                });
            }

            // Vérifier si la référence est modifiée et si elle existe déjà
            if (existingArticle.Reference != articleDto.Reference)
            {
                var duplicateReference = await _context.Articles
                    .AnyAsync(a => a.Reference == articleDto.Reference && a.Id != id);
                
                if (duplicateReference)
                {
                    return BadRequest(new
                    {
                        message = $"Un autre article avec la référence '{articleDto.Reference}' existe déjà.",
                        errorType = "DuplicateReference",
                        field = "Reference"
                    });
                }
            }

            // Mapping des propriétés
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
                await _context.SaveChangesAsync(); // Save first to insure auths are valid
                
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

            await _context.SaveChangesAsync();
            return Ok(new { message = $"Article '{existingArticle.Reference}' mis à jour avec succès." });
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Articles.AnyAsync(a => a.Id == id))
            {
                return NotFound(new
                {
                    message = $"L'article avec l'ID {id} n'existe plus. Il a peut-être été supprimé par un autre utilisateur.",
                    errorType = "ConcurrencyError"
                });
            }
            
            return Problem(
                detail: "L'article a été modifié par un autre utilisateur. Veuillez recharger les données et réessayer.",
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
                    message = "La modification crée un doublon (référence déjà existante).",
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


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteArticle(int id)
    {
        try
        {
            var article = await _context.Articles
                .Include(a => a.Authorizations)
                .FirstOrDefaultAsync(a => a.Id == id);
                
            if (article == null)
            {
                return NotFound(new 
                { 
                    message = $"L'article avec l'ID {id} n'existe pas ou a déjà été supprimé.",
                    errorType = "NotFound"
                });
            }

            // Vérifier s'il y a des commandes liées
            var hasOrders = await _context.Set<BonDeCommande.API.Models.OrderLine>().AnyAsync(ol => ol.ArticleId == id);
            if (hasOrders)
            {
                return BadRequest(new
                {
                    message = $"Impossible de supprimer l'article '{article.Reference}' car il est utilisé dans des commandes existantes.",
                    errorType = "ForeignKeyConstraint",
                    suggestion = "Vous pouvez archiver cet article au lieu de le supprimer."
                });
            }

            _context.Articles.Remove(article);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Article supprimé avec succès." });
        }
        catch (DbUpdateException dbEx)
        {
            var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
            
            if (innerMessage.Contains("FOREIGN KEY") || innerMessage.Contains("REFERENCE"))
            {
                return BadRequest(new
                {
                    message = "Impossible de supprimer l'article car il est référencé dans d'autres données (commandes, autorisations, etc.).",
                    errorType = "ForeignKeyConstraint",
                    details = innerMessage,
                    suggestion = "Archivez l'article au lieu de le supprimer."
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
                detail: $"Erreur inattendue lors de la suppression de l'article: {ex.Message}",
                statusCode: 500,
                title: "Erreur serveur"
            );
        }
    }

    [HttpPatch("{id}/archive")]
    public async Task<IActionResult> ArchiveArticle(int id)
    {
        try
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound(new
                {
                    message = $"L'article avec l'ID {id} n'existe pas.",
                    errorType = "NotFound"
                });
            }

            if (article.IsArchived)
            {
                return BadRequest(new
                {
                    message = $"L'article '{article.Reference}' est déjà archivé.",
                    errorType = "AlreadyArchived"
                });
            }

            article.IsArchived = true;
            article.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"L'article '{article.Reference}' a été archivé avec succès." });
        }
        catch (DbUpdateException dbEx)
        {
            return Problem(
                detail: $"Erreur de base de données lors de l'archivage: {dbEx.InnerException?.Message ?? dbEx.Message}",
                statusCode: 500,
                title: "Erreur d'archivage"
            );
        }
        catch (Exception ex)
        {
            return Problem(
                detail: $"Erreur inattendue lors de l'archivage: {ex.Message}",
                statusCode: 500,
                title: "Erreur serveur"
            );
        }
    }

    [HttpPatch("{id}/unarchive")]
    public async Task<IActionResult> UnarchiveArticle(int id)
    {
        try
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound(new
                {
                    message = $"L'article avec l'ID {id} n'existe pas.",
                    errorType = "NotFound"
                });
            }

            if (!article.IsArchived)
            {
                return BadRequest(new
                {
                    message = $"L'article '{article.Reference}' n'est pas archivé.",
                    errorType = "NotArchived"
                });
            }

            article.IsArchived = false;
            article.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"L'article '{article.Reference}' a été désarchivé avec succès." });
        }
        catch (DbUpdateException dbEx)
        {
            return Problem(
                detail: $"Erreur de base de données lors de la désarchivage: {dbEx.InnerException?.Message ?? dbEx.Message}",
                statusCode: 500,
                title: "Erreur de désarchivage"
            );
        }
        catch (Exception ex)
        {
            return Problem(
                detail: $"Erreur inattendue lors du désarchivage: {ex.Message}",
                statusCode: 500,
                title: "Erreur serveur"
            );
        }
    }

    [HttpPost]
    public async Task<ActionResult> CreateArticle([FromBody] ArticleDto dto)
    {
        try
        {
            if (_context.Articles == null)
            {
                return Problem(
                    detail: "La table Articles n'est pas accessible. Veuillez contacter l'administrateur.",
                    statusCode: 500,
                    title: "Erreur de configuration"
                );
            }

            // Validation
            if (string.IsNullOrWhiteSpace(dto.Reference))
            {
                return BadRequest(new
                {
                    message = "La référence de l'article est obligatoire.",
                    errorType = "ValidationError",
                    field = "Reference"
                });
            }

            if (string.IsNullOrWhiteSpace(dto.Designation))
            {
                return BadRequest(new
                {
                    message = "La désignation de l'article est obligatoire.",
                    errorType = "ValidationError",
                    field = "Designation"
                });
            }

            // Vérifier si la référence existe déjà
            var existingArticle = await _context.Articles
                .FirstOrDefaultAsync(a => a.Reference == dto.Reference);
            
            if (existingArticle != null)
            {
                return BadRequest(new
                {
                    message = $"Un article avec la référence '{dto.Reference}' existe déjà.",
                    errorType = "DuplicateReference",
                    field = "Reference"
                });
            }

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

