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
                    Unit = a.Unit,
                    AvailableFrom = a.StartDate,
                    AvailableTo = a.EndDate,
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
}
