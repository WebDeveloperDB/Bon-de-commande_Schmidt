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
                    DepotPourU1 = a.DepotPourU1,
                    DepotPourU2 = a.DepotPourU2,
                    DepotPourU3 = a.DepotPourU3,
                    DepotPourLvr = a.DepotPourLvr,
                    DepotPourCls = a.DepotPourCls,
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
                    DepotPourU3 = a.DepotPourU3,
                    DepotPourLvr = a.DepotPourLvr,
                    DepotPourCls = a.DepotPourCls,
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
                        change.FieldChanges.Add(new FieldChangeDto
                        {
                            FieldName = "Début de validité",
                            OldValue = existingArticle.StartDate?.ToString("dd/MM/yyyy"),
                            NewValue = newStart?.ToString("dd/MM/yyyy")
                        });
                        isUpdated = true;
                    }

                    var newEnd = ParseDate(GetValueRobustInternal(row, nk, endKeys));
                    if (AreDatesDifferent(existingArticle.EndDate, newEnd))
                    {
                        change.FieldChanges.Add(new FieldChangeDto
                        {
                            FieldName = "Fin de validité",
                            OldValue = existingArticle.EndDate?.ToString("dd/MM/yyyy"),
                            NewValue = newEnd?.ToString("dd/MM/yyyy")
                        });
                        isUpdated = true;
                    }

                    if (isUpdated)
                    {
                        preview.UpdatedArticlesCount++;
                        preview.Changes.Add(change);
                    }
                }
            }

            return Ok(preview);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Erreur interne lors de l'analyse : {ex.Message}" });
        }
    }

    // Helper methods
    private string NormalizeKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        // Basic normalization: lowercase, remove special chars, keeping it simple to match usage
        var s = RemoveDiacritics(key).ToLowerInvariant();
        return s.Replace(" ", "").Replace("_", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("'", "");
    }

    private string RemoveDiacritics(string text)
    {
        var normalizedString = text.Normalize(System.Text.NormalizationForm.FormD);
        var stringBuilder = new System.Text.StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        return stringBuilder.ToString().Normalize(System.Text.NormalizationForm.FormC);
    }

    private Dictionary<string, string> GetNormalizedKeys(IEnumerable<string> keys)
    {
        var map = new Dictionary<string, string>();
        foreach (var k in keys)
        {
            var nk = NormalizeKey(k);
            if (!string.IsNullOrEmpty(nk) && !map.ContainsKey(nk))
            {
                map[nk] = k; // Store first match
            }
        }
        return map;
    }

    private string GetValueRobustInternal(IDictionary<string, object> row, Dictionary<string, string> normalizedRowKeys, string[] standardKeys)
    {
        foreach (var key in standardKeys)
        {
            var nk = NormalizeKey(key);
            if (normalizedRowKeys.TryGetValue(nk, out var actualKey))
            {
                if (row.TryGetValue(actualKey, out var val) && val != null)
                {
                    return val.ToString()?.Trim() ?? string.Empty;
                }
            }
        }
        return string.Empty;
    }

    private string GetValue(IDictionary<string, object> row, Dictionary<string, string> normalizedRowKeys, string[] standardKeys)
    {
        return GetValueRobustInternal(row, normalizedRowKeys, standardKeys);
    }


    private string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength);
    }

    private bool AreDifferent(string? val1, string? val2)
    {
        return !string.Equals(val1?.Trim(), val2?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private bool AreDatesDifferent(DateTime? d1, DateTime? d2)
    {
        if (d1 == null && d2 == null) return false;
        if (d1 == null || d2 == null) return true;
        return d1.Value.Date != d2.Value.Date;
    }

    private DateTime? ParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateTime.TryParse(value, new CultureInfo("fr-FR"), DateTimeStyles.None, out var date)) return date;
        if (double.TryParse(value, out var oaDate)) return DateTime.FromOADate(oaDate);
        return null;
    }
}

