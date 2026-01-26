using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
    public async Task<ActionResult<IEnumerable<ArticleDto>>> GetArticles([FromQuery] bool includeArchived = false)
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
                .Where(a => includeArchived || !a.IsArchived)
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
                    PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation : string.Empty,
                    ProductionSite = (a.PreparationPost != null && a.PreparationPost.Site != null) ? a.PreparationPost.Site.Name : string.Empty
                })
                .ToListAsync();

            return Ok(articles);
        }
        catch (Exception ex)
        {
            // RETOURNE L'ERREUR COMPLETE POUR DEBUG
            return StatusCode(500, $"Internal Server Error: {ex.Message} \n\n StackTrace: {ex.StackTrace} \n\n InnerException: {ex.InnerException?.Message}");
        }
    }

    [HttpPatch("{id}/archive")]
    public async Task<ActionResult<ArticleDto>> ArchiveArticle(int id)
    {
        try
        {
            var article = await _context.Articles
                .Include(a => a.PreparationPost)
                .ThenInclude(p => p!.Site)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (article == null)
            {
                return NotFound($"Article with ID {id} not found");
            }

            article.IsArchived = true;
            article.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var articleDto = new ArticleDto
            {
                Id = article.Id,
                Reference = article.Reference,
                Designation = article.Designation,
                Famille = article.Famille,
                Quantite = article.Quantite,
                Pdc = article.Pdc,
                DepotPourU2 = article.DepotPourU2,
                UnitePourU2 = article.UnitePourU2,
                DepotPourLvr = article.DepotPourLvr,
                UnitePourLvr = article.UnitePourLvr,
                DepotPourU1 = article.DepotPourU1,
                UnitePourU1 = article.UnitePourU1,
                DepotPourU3 = article.DepotPourU3,
                UnitePourU3 = article.UnitePourU3,
                DepotPourCls = article.DepotPourCls,
                UnitePourCls = article.UnitePourCls,
                DepotOrigine = article.DepotOrigine,
                UniteDepotOrigine = article.UniteDepotOrigine,
                LieuStockageU2 = article.LieuStockageU2,
                LieuStockageLvr = article.LieuStockageLvr,
                LieuStockageLvrQuinc = article.LieuStockageLvrQuinc,
                LieuStockageU1 = article.LieuStockageU1,
                LieuStockageU3 = article.LieuStockageU3,
                LieuStockageCls = article.LieuStockageCls,
                LieuStockageDepotOrigine = article.LieuStockageDepotOrigine,
                StatutArticle1 = article.StatutArticle1,
                DebutValidite1 = article.DebutValidite1,
                AvailableFrom = article.StartDate,
                AvailableTo = article.EndDate,
                Commentaires = article.Commentaires,
                Unit = article.Unit ?? string.Empty,
                ColVide1 = article.ColVide1,
                Concept = article.Concept,
                Date1 = article.Date1,
                Config = article.Config,
                Date2 = article.Date2,
                ColVide2 = article.ColVide2,
                MajCodePeremption101214 = article.MajCodePeremption101214,
                Statut041029042021 = article.Statut041029042021,
                StatutArticle2 = article.StatutArticle2,
                DebutValidite2 = article.DebutValidite2,
                IsArchived = article.IsArchived,
                PreparationPost = article.PreparationPost != null ? article.PreparationPost.Designation : string.Empty,
                ProductionSite = (article.PreparationPost != null && article.PreparationPost.Site != null) ? article.PreparationPost.Site.Name : string.Empty
            };

            return Ok(articleDto);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Server Error: {ex.Message} \n\n StackTrace: {ex.StackTrace}");
        }
    }

    [HttpPatch("{id}/unarchive")]
    public async Task<ActionResult<ArticleDto>> UnarchiveArticle(int id)
    {
        try
        {
            var article = await _context.Articles
                .Include(a => a.PreparationPost)
                .ThenInclude(p => p!.Site)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (article == null)
            {
                return NotFound($"Article with ID {id} not found");
            }

            article.IsArchived = false;
            article.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var articleDto = new ArticleDto
            {
                Id = article.Id,
                Reference = article.Reference,
                Designation = article.Designation,
                Famille = article.Famille,
                Quantite = article.Quantite,
                Pdc = article.Pdc,
                DepotPourU2 = article.DepotPourU2,
                UnitePourU2 = article.UnitePourU2,
                DepotPourLvr = article.DepotPourLvr,
                UnitePourLvr = article.UnitePourLvr,
                DepotPourU1 = article.DepotPourU1,
                UnitePourU1 = article.UnitePourU1,
                DepotPourU3 = article.DepotPourU3,
                UnitePourU3 = article.UnitePourU3,
                DepotPourCls = article.DepotPourCls,
                UnitePourCls = article.UnitePourCls,
                DepotOrigine = article.DepotOrigine,
                UniteDepotOrigine = article.UniteDepotOrigine,
                LieuStockageU2 = article.LieuStockageU2,
                LieuStockageLvr = article.LieuStockageLvr,
                LieuStockageLvrQuinc = article.LieuStockageLvrQuinc,
                LieuStockageU1 = article.LieuStockageU1,
                LieuStockageU3 = article.LieuStockageU3,
                LieuStockageCls = article.LieuStockageCls,
                LieuStockageDepotOrigine = article.LieuStockageDepotOrigine,
                StatutArticle1 = article.StatutArticle1,
                DebutValidite1 = article.DebutValidite1,
                AvailableFrom = article.StartDate,
                AvailableTo = article.EndDate,
                Commentaires = article.Commentaires,
                Unit = article.Unit ?? string.Empty,
                ColVide1 = article.ColVide1,
                Concept = article.Concept,
                Date1 = article.Date1,
                Config = article.Config,
                Date2 = article.Date2,
                ColVide2 = article.ColVide2,
                MajCodePeremption101214 = article.MajCodePeremption101214,
                Statut041029042021 = article.Statut041029042021,
                StatutArticle2 = article.StatutArticle2,
                DebutValidite2 = article.DebutValidite2,
                IsArchived = article.IsArchived,
                PreparationPost = article.PreparationPost != null ? article.PreparationPost.Designation : string.Empty,
                ProductionSite = (article.PreparationPost != null && article.PreparationPost.Site != null) ? article.PreparationPost.Site.Name : string.Empty
            };

            return Ok(articleDto);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Server Error: {ex.Message} \n\n StackTrace: {ex.StackTrace}");
        }
    }
}
