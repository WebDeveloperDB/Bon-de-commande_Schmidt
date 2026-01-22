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
                var articleIds = dto.Lines.Select(l => l.ArticleId).ToList();
                var articles = await _context.Articles
                    .Where(a => articleIds.Contains(a.Id))
                    .ToListAsync();

                var invalidArticles = articles
                    .Where(a => a.PreparationPostId == null)
                    .Select(a => $"{a.Reference} - {a.Designation}")
                    .ToList();

                if (invalidArticles.Any())
                {
                    return BadRequest($"Impossible de commander. Les articles suivants n'ont pas de poste de préparation configuré : {string.Join(", ", invalidArticles)}. Un mail à été envoyé à l'administrateur.");
                }

                var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == dto.RequestedBy);
                if (user == null)
                {
                    user = await _context.Users.FirstOrDefaultAsync();
                }

                var workPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Designation == dto.Workstation);
                
                var prepPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Designation == dto.PreparationPost);

                var order = new Order
                {
                    OrderNumber = $"CMD-{DateTime.Now:yyyyMMdd-HHmmss}",
                    CreatedDate = DateTime.Now,
                    UserId = user?.Id ?? 1,
                    WorkPostId = workPost?.Id ?? 1,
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

                if (!string.IsNullOrEmpty(email))
                {
                    await _emailService.SendEmailWithAttachmentAsync(
                        email,
                        $"Nouveau Bon de Commande {order.OrderNumber} - {DateTime.Now:dd/MM/yyyy}",
                        "Veuillez trouver ci-joint le bon de commande.",
                        pdf,
                        $"commande_{order.OrderNumber}.pdf"
                    );
                }

                return File(
                    pdf,
                    "application/pdf",
                    $"commande_{order.OrderNumber}.pdf"
                );
            }
            catch (Exception ex)
            {
                return Problem($"Erreur lors de l'enregistrement ou de la génération : {ex.Message}");
            }
        }
    }
}
