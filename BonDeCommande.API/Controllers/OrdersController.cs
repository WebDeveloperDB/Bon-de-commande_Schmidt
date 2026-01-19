using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.API.Pdf;
using MES.Utilitaires.API.Controller;
using MES.Utilitaires.API.Model;
using Microsoft.AspNetCore.Authorization;
using BonDeCommande.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        [Route("{orderNumber}")]
        public async Task<IActionResult> Get(string orderNumber)
        {
            SetDefaultParameterValue();
            await SendInfo(String.Format("Demande de récupération sur la commande n°{0}", orderNumber));
            
            Order? o = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.WorkPost)
                .Include(o => o.OrderLines)
                .ThenInclude(ol => ol.Article)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
            
            if (o != null)
                return Ok(o);
            else
                return Problem("No order found");
        }

        [HttpPost("create-pdf")]
        [AllowAnonymous]
        public async Task<IActionResult> CreatePdf([FromBody] CartPdfDto dto, [FromQuery] string? email)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == dto.RequestedBy);
                if (user == null)
                {
                    user = await _context.Users.FirstOrDefaultAsync();
                }

                var workPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Name == dto.Workstation);
                
                var prepPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Name == dto.PreparationPost);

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
