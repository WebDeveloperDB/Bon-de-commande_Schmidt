using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.API.Pdf;
using BonDeCommande.Shared.Models;
using MES.Utilitaires.API.Controller;
using MES.Utilitaires.API.Model;
using Microsoft.AspNetCore.Authorization;
using BonDeCommande.API.Services;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            var document = new BonDeCommandeDocument(dto);
            var pdf = document.GeneratePdf();

            if (!string.IsNullOrEmpty(email))
            {
                try
                {
                    await _emailService.SendEmailWithAttachmentAsync(
                        email,
                        $"Nouveau Bon de Commande - {DateTime.Now:dd/MM/yyyy}",
                        "Veuillez trouver ci-joint le bon de commande.",
                        pdf,
                        $"commande_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
                    );
                }
                catch (Exception ex)
                {
                    return Problem($"Erreur lors de l'envoi de l'email : {ex.Message}");
                }
            }

            return File(
                pdf,
                "application/pdf",
                $"commande_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
            );
        }
    }
}
