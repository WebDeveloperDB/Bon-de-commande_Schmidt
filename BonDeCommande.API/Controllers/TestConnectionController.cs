using BonDeCommande.API.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    
    [Route("api/[controller]" )]
    [ApiController]
    public class TestConnectionController : ControllerBase
    {
        private readonly MESDbContext _context;

        public TestConnectionController(MESDbContext context)
        {
            _context = context;
        }

        
        [HttpGet]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                
                bool canConnect = await _context.Database.CanConnectAsync();

                if (!canConnect)
                {
                    return StatusCode(500, new
                    {
                        Success = false,
                        Message = "? Impossible de se connecter � la base de donn�es"
                    });
                }

               
                var stats = new
                {
                    Success = true,
                    Message = "? Connexion r�ussie !",
                    DatabaseName = _context.Database.GetDbConnection().Database,
                    Tables = new
                    {
                        Sites = await _context.Sites.CountAsync(),
                        WorkPosts = await _context.WorkPosts.CountAsync(),
                        Users = await _context.Users.CountAsync(),
                        Articles = await _context.Articles.CountAsync(),
                        Orders = await _context.Orders.CountAsync(),
                        OrderLines = await _context.OrderLines.CountAsync(),
                        Authorizations = await _context.ArticleWorkPostAuthorizations.CountAsync()
                    }
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = $"? Erreur : {ex.Message}",
                    StackTrace = ex.StackTrace
                });
            }
        }

       
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var users = await _context.Users
                    .Include(u => u.WorkPost)
                    .ThenInclude(wp => wp.Site)
                    .Include(u => u.Site)
                    .Select(u => new
                    {
                        u.Id,
                        u.Name,
                        u.Email,
                        u.Role,
                        WorkPost = u.WorkPost != null ? u.WorkPost.Designation : null,
                        Site = u.Site != null ? u.Site.Name : null,
                        u.IsActive
                    })
                    .ToListAsync();

                return Ok(new
                {
                    Success = true,
                    Count = users.Count,
                    Data = users
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = $"? Erreur : {ex.Message}"
                });
            }
        }

      
        [HttpGet("articles")]
        public async Task<IActionResult> GetArticles()
        {
            try
            {
                var articles = await _context.Articles
                    .Where(a => !a.IsArchived)
                    .Include(a => a.PreparationPost)
                    .Select(a => new
                    {
                        a.Id,
                        a.Reference,
                        a.Designation,
                        a.Unit,
                        a.StartDate,
                        a.EndDate,
                        PreparationPost = a.PreparationPost != null ? a.PreparationPost.Designation : "Aucun"
                    })
                    .ToListAsync();

                return Ok(new
                {
                    Success = true,
                    Count = articles.Count,
                    Data = articles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = $"? Erreur : {ex.Message}"
                });
            }
        }

        [HttpGet("orders")]
        public async Task<IActionResult> GetOrders()
        {
            try
            {
                var orders = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.WorkPost)
                    .Include(o => o.OrderLines)
                    .ThenInclude(ol => ol.Article)
                    .Select(o => new
                    {
                        o.Id,
                        o.OrderNumber,
                        OrderDate = o.CreatedDate,
                        o.Status,
                        User = o.User.Name,
                        WorkPost = o.WorkPost.Designation,
                        LinesCount = o.OrderLines.Count,
                        Lines = o.OrderLines.Select(ol => new
                        {
                            Article = ol.Article.Designation,
                            ol.Quantity,
                            ol.Unit,
                            ol.OrderedQty,
                            ol.DeliveredQty
                        }).ToList()
                    })
                    .ToListAsync();

                return Ok(new
                {
                    Success = true,
                    Count = orders.Count,
                    Data = orders
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = $"? Erreur : {ex.Message}"
                });
            }
        }
    }
}
