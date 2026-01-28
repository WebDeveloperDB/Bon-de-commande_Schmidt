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
            return StatusCode(500, $"Internal Server Error: {ex.Message} \n\n StackTrace: {ex.StackTrace} \n\n InnerException: {ex.InnerException?.Message}");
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
}
