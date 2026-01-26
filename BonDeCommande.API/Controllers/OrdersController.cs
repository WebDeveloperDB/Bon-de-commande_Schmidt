using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.API.Pdf;
using MES.Utilitaires.API.Controller;
using MES.Utilitaires.API.Model;
using Microsoft.AspNetCore.Authorization;
using BonDeCommande.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BonDeCommande.Shared.Models;
using CartPdfDto = BonDeCommande.Shared.Models.CartPdfDto;
using Order = BonDeCommande.API.Models.Order;
using OrderLine = BonDeCommande.API.Models.OrderLine;
using Article = BonDeCommande.API.Models.Article;

namespace BonDeCommande.API.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class OrdersController : BaseController
    {
        private MESDbContext _context;
        private readonly IEmailService _emailService;

        public OrdersController(ControllerSettings settings, MESDbContext context, IEmailService emailService) : base(settings)
        {
            _context = context;
            _emailService = emailService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<OrderSummaryDto>>> Get()
        {
            try
            {
                var ordersList = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .Include(o => o.OrderLines)
                    .OrderByDescending(o => o.CreatedDate)
                    .ToListAsync();

                var dtos = ordersList.Select(o => new OrderSummaryDto
                {
                    OrderNumber = o.OrderNumber,
                    CreatedAt = o.CreatedDate,
                    Status = MapStatus(o.Status),
                    LineCount = o.OrderLines.Count,
                    Site = o.PreparationPost != null && o.PreparationPost.Site != null ? o.PreparationPost.Site.Name : "N/A",
                    PreparationPost = o.PreparationPost != null ? o.PreparationPost.Designation : "N/A",
                    RequestedBy = o.User != null ? o.User.Name : "Inconnu",
                    Comment = o.Comments ?? string.Empty
                }).ToList();

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                return Problem($"Erreur lors de la récupération : {ex.Message}");
            }
        }

        private static OrderStatus MapStatus(string? status)
        {
            if (string.IsNullOrEmpty(status)) return OrderStatus.Pending;

            return status.ToLower() switch
            {
                "en attente" => OrderStatus.Pending,
                "en préparation" => OrderStatus.Preparing,
                "en preparation" => OrderStatus.Preparing,
                "validée" => OrderStatus.Ready,
                "validée " => OrderStatus.Ready,
                "prêt" => OrderStatus.Ready,
                "livré" => OrderStatus.Delivered,
                "annulé" => OrderStatus.Canceled,
                "bloqué" => OrderStatus.Blocked,
                _ => Enum.TryParse<OrderStatus>(status, true, out var result) ? result : OrderStatus.Pending
            };
        }

        [HttpGet]
        [Route("{orderNumber}")]
        [AllowAnonymous]
        public async Task<IActionResult> Get(string orderNumber)
        {
            SetDefaultParameterValue();
            await SendInfo(String.Format("Demande de récupération sur la commande n°{0}", orderNumber));
            
            Order? o = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.WorkPost)
                .Include(o => o.PreparationPost)
                .ThenInclude(p => p!.Site)
                .Include(o => o.OrderLines)
                .ThenInclude(ol => ol.Article)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
            
            if (o != null)
                return Ok(o);
            else
                return Problem("No order found");
        }

        [HttpGet("{orderNumber}/pdf")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPdf(string orderNumber)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.WorkPost)
                .Include(o => o.PreparationPost)
                .ThenInclude(p => p!.Site)
                .Include(o => o.OrderLines)
                .ThenInclude(ol => ol.Article)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

            if (order == null)
            {
                return NotFound("Commande introuvable");
            }

            var dto = new CartPdfDto
            {
                Site = order.PreparationPost?.Site?.Name ?? "N/A",
                Workstation = order.WorkPost?.Designation ?? "N/A",
                RequestedBy = order.User?.Name ?? "N/A",
                PreparationPost = order.PreparationPost?.Designation ?? "N/A",
                Comment = order.Comments,
                CreatedAt = order.CreatedDate,
                Lines = order.OrderLines.Select(ol => new CartLinePdfDto
                {
                    ArticleId = ol.ArticleId,
                    Reference = ol.Article?.Reference ?? "",
                    Designation = ol.Article?.Designation ?? "",
                    Unit = ol.Unit,
                    Quantity = ol.Quantity
                }).ToList()
            };

            var document = new BonDeCommandeDocument(dto);
            var pdf = document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"commande_{order.OrderNumber}.pdf"
            );
        }

        [HttpPost("create-pdf")]
        [AllowAnonymous]
        public async Task<IActionResult> CreatePdf([FromBody] CartPdfDto dto, [FromQuery] string? email)
        {
            try
            {
                // On récupère l'utilisateur qui fait la demande.
                // Si on ne le trouve pas (cas improbable mais possible), on prend le premier user de la base par défaut pour éviter de planter.
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == dto.RequestedBy);
                if (user == null)
                {
                    user = await _context.Users.FirstOrDefaultAsync() ?? throw new Exception("Aucun utilisateur trouvé en base");
                }

                // De même pour le poste de travail : on cherche celui indiqué, sinon on prend le premier qui vient.
                var workPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Designation == dto.Workstation);
                if (workPost == null)
                {
                     workPost = await _context.WorkPosts.FirstOrDefaultAsync() ?? throw new Exception("Aucun poste de travail trouvé en base");
                }

                // On récupère tous les articles de la commande pour vérifier leurs infos.
                var articleIds = dto.Lines.Select(l => l.ArticleId).ToList();
                var articles = await _context.Articles
                    .Where(a => articleIds.Contains(a.Id))
                    .ToListAsync();

                // Ici c'est la validation critique : on liste les articles qui n'ont pas de "Poste de préparation" associé.
                // Ce sont eux qui bloquent la commande.
                var invalidArticles = articles
                    .Where(a => a.PreparationPostId == null)
                    .Select(a => $"{a.Reference} - {a.Designation}")
                    .ToList();
                
                if (invalidArticles.Any())
                {
                    // Si on a des articles invalides, on crée quand même une trace de la commande mais avec le statut "Bloqué".
                    // Ça permet à l'admin de voir ce qui a été tenté.
                    var blockedOrder = new Order
                    {
                        OrderNumber = $"CMD-{DateTime.Now:yyyyMMdd-HHmmss}",
                        CreatedDate = DateTime.Now,
                        UserId = user.Id,
                        WorkPostId = workPost.Id, // Utilisation de l'ID du poste trouvé (ou le premier)
                        Status = "Bloqué",
                        Comments = dto.Comment
                    };

                    // On ajoute les lignes pour que la commande soit complète en base.
                    foreach (var lineDto in dto.Lines)
                    {
                        blockedOrder.OrderLines.Add(new OrderLine
                        {
                            ArticleId = lineDto.ArticleId,
                            Quantity = lineDto.Quantity,
                            Unit = lineDto.Unit,
                            CreatedAt = DateTime.Now
                        });
                    }

                    // Sauvegarde de la commande bloquée.
                    _context.Orders.Add(blockedOrder);
                    await _context.SaveChangesAsync();

                    // ALERTE ADMIN : On envoie un mail pour prévenir qu'une commande est bloquée.
                    var adminEmail = "pourcommandesss@gmail.com";
                    var subject = $"ALERTE : Commande bloquée {blockedOrder.OrderNumber}";
                    var body = $@"
                        <h3>Une commande a été bloquée</h3>
                        <p><strong>Numéro de commande :</strong> {blockedOrder.OrderNumber}</p>
                        <p><strong>Raison :</strong> Les articles suivants n'ont pas de poste de préparation configuré :</p>
                        <ul>
                            {string.Join("", invalidArticles.Select(a => $"<li>{a}</li>"))}
                        </ul>
                        <p>Vous pouvez accéder à la commande via ce lien : <a href='https://localhost:7080/admin/articles?showBlocked=true'>Gérer les commandes bloquées</a></p>
                    ";

                    await _emailService.SendEmailAsync(adminEmail, subject, body);

                    // Et on renvoie une erreur au client pour qu'il sache pourquoi ça ne passe pas.
                    return BadRequest($"Impossible de commander. Les articles suivants n'ont pas de poste de préparation configuré : {string.Join(", ", invalidArticles)}. Un mail a été envoyé à l'administrateur.");
                }
                
                var prepPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Designation == dto.PreparationPost);

                var order = new Order
                {
                    OrderNumber = $"CMD-{DateTime.Now:yyyyMMdd-HHmmss}",
                    CreatedDate = DateTime.Now,
                    UserId = user.Id,
                    WorkPostId = workPost.Id,
                    PreparationPostId = prepPost?.Id,
                    Status = "En attente",
                    Comments = dto.Comment
                };

                dto.CreatedAt = order.CreatedDate;

                foreach (var lineDto in dto.Lines)
                {
                    order.OrderLines.Add(new OrderLine
                    {
                        ArticleId = lineDto.ArticleId,
                        Quantity = lineDto.Quantity,
                        Unit = lineDto.Unit,
                        CreatedAt = DateTime.Now
                    });
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                var document = new BonDeCommandeDocument(dto);
                var pdf = document.GeneratePdf();

                string? recipientEmail = prepPost?.Email;

                if (string.IsNullOrEmpty(recipientEmail))
                {
                     recipientEmail = email;
                }

                if (string.IsNullOrEmpty(recipientEmail))
                {
                    recipientEmail = "pourcommandesss@gmail.com";
                    Console.WriteLine($"[WARNING] Aucun email trouvé pour le poste {dto.PreparationPost}. Utilisation du fallback défaut.");
                }
                else
                {
                     Console.WriteLine($"[INFO] Envoi BDC à : {recipientEmail} (Source: {(recipientEmail == prepPost?.Email ? "Base de données" : "Paramètre client")})");
                }

                await _emailService.SendEmailWithAttachmentAsync(
                    recipientEmail,
                    $"Nouveau Bon de Commande {order.OrderNumber} - {DateTime.Now:dd/MM/yyyy}",
                     "Veuillez trouver ci-joint le bon de commande.",
                    pdf,
                    $"commande_{order.OrderNumber}.pdf"
                );

                Response.Headers.Append("X-Email-Sent-To", recipientEmail);

                return File(
                    pdf,
                    "application/pdf",
                    $"commande_{order.OrderNumber}.pdf"
                );
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                return Problem($"Erreur base de données lors de l'enregistrement : {innerMessage}");
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                return Problem($"Erreur lors de l'enregistrement ou de la génération : {innerMessage}");
            }
    }

    [HttpGet("blocked")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<OrderSummaryDto>>> GetBlockedOrders()
    {
        try
        {
            var ordersList = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.PreparationPost)
                .ThenInclude(p => p!.Site)
                .Include(o => o.OrderLines)
                .Where(o => o.Status.Contains("Bloqu")) 
                .OrderByDescending(o => o.CreatedDate)
                .ToListAsync();

            Console.WriteLine($"[DEBUG] Commandes bloquées trouvées : {ordersList.Count}");
            foreach(var o in ordersList) Console.WriteLine($"[DEBUG] ID: {o.OrderNumber} - Statut brut: '{o.Status}'");

            var dtos = ordersList.Select(o => new OrderSummaryDto
            {
                OrderNumber = o.OrderNumber,
                CreatedAt = o.CreatedDate,
                Status = o.Status.Contains("Bloqu", StringComparison.OrdinalIgnoreCase) ? OrderStatus.Blocked : MapStatus(o.Status),
                LineCount = o.OrderLines.Count,
                Site = o.PreparationPost != null && o.PreparationPost.Site != null ? o.PreparationPost.Site.Name : "N/A",
                PreparationPost = o.PreparationPost != null ? o.PreparationPost.Designation : "N/A",
                RequestedBy = o.User != null ? o.User.Name : "Inconnu",
                Comment = o.Comments ?? string.Empty
            }).ToList();

            return Ok(dtos);
        }
        catch (Exception ex)
        {
            return Problem($"Erreur lors de la récupération des commandes bloquées : {ex.Message}");
        }
    }

    [HttpPut("{orderNumber}/unblock")]
    [AllowAnonymous]
    public async Task<IActionResult> UnblockOrder(string orderNumber)
    {
        try
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.WorkPost)
                .Include(o => o.PreparationPost)
                .ThenInclude(p => p!.Site)
                .Include(o => o.OrderLines)
                .ThenInclude(ol => ol.Article)
                .ThenInclude(a => a!.PreparationPost)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

            if (order == null) return NotFound("Commande introuvable.");

            order.Status = "En attente";

            if (order.PreparationPostId == null)
            {
                var uniquePosts = order.OrderLines
                    .Where(ol => ol.Article?.PreparationPost != null)
                    .Select(ol => ol.Article!.PreparationPost!)
                    .GroupBy(p => p.Id)
                    .OrderByDescending(g => g.Count())
                    .Select(g => g.First())
                    .ToList();

                if (uniquePosts.Any())
                {
                    order.PreparationPostId = uniquePosts.First().Id;
                    order.PreparationPost = uniquePosts.First();
                }
            }

            await _context.SaveChangesAsync();

            var dto = new CartPdfDto
            {
                Site = order.PreparationPost?.Site?.Name ?? "N/A",
                Workstation = order.WorkPost?.Designation ?? "N/A",
                RequestedBy = order.User?.Name ?? "N/A",
                PreparationPost = order.PreparationPost?.Designation ?? "N/A",
                Comment = order.Comments,
                CreatedAt = order.CreatedDate,
                Lines = order.OrderLines.Select(ol => new CartLinePdfDto
                {
                    ArticleId = ol.ArticleId,
                    Reference = ol.Article?.Reference ?? "",
                    Designation = ol.Article?.Designation ?? "",
                    Unit = ol.Unit,
                    Quantity = ol.Quantity
                }).ToList()
            };

            var document = new BonDeCommandeDocument(dto);
            var pdf = document.GeneratePdf();

            var distinctPrepPosts = order.OrderLines
                .Where(ol => ol.Article?.PreparationPost != null)
                .Select(ol => ol.Article!.PreparationPost!)
                .DistinctBy(p => p.Id)
                .ToList();

            if (!distinctPrepPosts.Any() && order.PreparationPost != null)
            {
                distinctPrepPosts.Add(order.PreparationPost);
            }

            if (!distinctPrepPosts.Any())
            {
                Console.WriteLine($"[WARNING] Aucun poste de préparation trouvé pour notification de la commande {order.OrderNumber}. Envoi à l'admin.");
                await _emailService.SendEmailWithAttachmentAsync(
                    "pourcommandesss@gmail.com",
                    $"[ADMIN-FALLBACK] Déblocage Commande {order.OrderNumber}",
                    $"La commande {order.OrderNumber} a été débloquée mais aucun poste n'a pu être identifié pour la notification.\n\nCI-joint le PDF.",
                    pdf,
                    $"commande_{order.OrderNumber}.pdf"
                );
            }
            else
            {
                foreach (var post in distinctPrepPosts)
                {
                    var emailToSend = !string.IsNullOrEmpty(post.Email) ? post.Email : "pourcommandesss@gmail.com";
                    
                    Console.WriteLine($"[INFO] Envoi email déblocage à {emailToSend} (Poste: {post.Designation})");
                    
                    await _emailService.SendEmailWithAttachmentAsync(
                        emailToSend,
                        $"Déblocage Commande {order.OrderNumber} - {DateTime.Now:dd/MM/yyyy}",
                        $"La commande {order.OrderNumber} a été débloquée et est maintenant en attente de préparation.\n\nVeuillez trouver le bon de commande ci-joint.",
                        pdf,
                        $"commande_{order.OrderNumber}.pdf"
                    );
                }
            }

            return Ok();
        }
        catch (Exception ex)
        {
            return Problem($"Erreur lors du déblocage ou de l'envoi mail : {ex.Message}");
        }
    }
}
}
