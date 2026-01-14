using BonDeCommande.API.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    /// <summary>
    /// Contrôleur pour tester la connexion à la base de données
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class TestConnectionController : ControllerBase
    {
        private readonly MESDbContext _context;

        public TestConnectionController(MESDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Test simple de connexion à la base de données
        /// GET: api/TestConnection
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                // Tester si on peut se connecter
                bool canConnect = await _context.Database.CanConnectAsync();

                if (!canConnect)
                {
                    return StatusCode(500, new
                    {
                        Success = false,
                        Message = "? Impossible de se connecter à la base de données"
                    });
                }

                // Compter le nombre d'enregistrements dans chaque table
                var stats = new
                {
                    Success = true,
                    Message = "? Connexion réussie !",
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

        /// <summary>
        /// Récupère tous les utilisateurs (exemple simple)
        /// GET: api/TestConnection/users
        /// </summary>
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
                        WorkPost = u.WorkPost != null ? u.WorkPost.Name : null,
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

        /// <summary>
        /// Récupère tous les articles
        /// GET: api/TestConnection/articles
        /// </summary>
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
                        PreparationPost = a.PreparationPost != null ? a.PreparationPost.Name : "Aucun"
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

        /// <summary>
        /// Récupère toutes les commandes avec leurs détails
        /// GET: api/TestConnection/orders
        /// </summary>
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
                        WorkPost = o.WorkPost.Name,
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
