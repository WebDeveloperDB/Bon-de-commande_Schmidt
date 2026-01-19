using System.Net.Http.Json;
using BonDeCommande.Shared.Models;
using Microsoft.JSInterop;

namespace BonDeCommande.Web.Services;

public class OrderService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly CartState _cart;

    public OrderService(HttpClient http, IJSRuntime js, CartState cart)
    {
        _http = http;
        _js = js;
        _cart = cart;
    }

    public async Task<(bool Success, string? ErrorMessage)> CreateOrderAndDownloadPdfAsync()
    {
        if (!_cart.IsValid())
        {
            return (false, "Panier vide ou quantités invalides.");
        }

        try
        {
            var dto = new CartPdfDto
            {
                Site = _cart.Site,
                Workstation = _cart.Workstation,
                RequestedBy = _cart.RequestedBy,
                PreparationPost = _cart.PreparationPost,
                Comment = _cart.Comment,
                Lines = _cart.Lines.Select(l => new CartLinePdfDto
                {
                    ArticleId = l.ArticleId,
                    Reference = l.Reference,
                    Designation = l.Designation,
                    Unit = l.Unit,
                    Quantity = l.Quantity
                }).ToList()
            };

            var magasinEmails = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Magasin Bergheim", "pourcommandesss@gmail.com" },
                { "Magasin Central", "pourcommandesss@gmail.com" },
                { "Magasin Emballage", "pourcommandesss@gmail.com" },
                { "Magasin IT", "pourcommandesss@gmail.com" },
                { "Magasin Maintenance", "pourcommandesss@gmail.com" },
                { "Magasin Atelier", "pourcommandesss@gmail.com" }
            };

            if (!magasinEmails.TryGetValue(_cart.PreparationPost, out string? recipientEmail))
            {
                recipientEmail = "pourcommandesss@gmail.com";
            }

            var response = await _http.PostAsJsonAsync($"api/v1/orders/create-pdf?email={recipientEmail}", dto);

            if (!response.IsSuccessStatusCode)
            {
                return (false, "Erreur lors de la création de la commande.");
            }

            bool emailSent = !string.IsNullOrEmpty(recipientEmail);
            
            if (!emailSent)
            {
                var pdfBytes = await response.Content.ReadAsByteArrayAsync();

                await _js.InvokeVoidAsync(
                    "downloadFile",
                    $"commande_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
                    Convert.ToBase64String(pdfBytes)
                );
                
                return (true, "Attention : Aucun email associé à ce magasin. Le PDF a été téléchargé.");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur : {ex.Message}");
        }
    }
}
