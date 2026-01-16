using BonDeCommande.API.Context;
using BonDeCommande.API.Model;
using BonDeCommande.API.Pdf;
using BonDeCommande.Shared.Models;
using MES.Utilitaires.API.Controller;
using MES.Utilitaires.API.Model;
using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;

namespace BonDeCommande.API.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class OrdersController : BaseController
    {
        private MESDbContext _context;

        public OrdersController(ControllerSettings settings, MESDbContext context) : base(settings)
        {
            _context = context;
        }

        [HttpGet]
        [Route("{orderNumber}")]
        public async Task<IActionResult> Get(int orderNumber)
        {
            SetDefaultParameterValue();
            await SendInfo(String.Format("Demande de r�cup�ration sur la commande n�{0}", orderNumber));
            Order? o = _context.GetOrder(orderNumber);
            if (o != null)
                return Ok(o);
            else
                return Problem("No order found");
        }

        [HttpPost("create-pdf")]
        [AllowAnonymous]
        public IActionResult CreatePdf([FromBody] CartPdfDto dto)
        {
            var document = new BonDeCommandeDocument(dto);
            var pdf = document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"commande_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
            );
        }
    }
}
