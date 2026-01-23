using System.Net.Http.Json;
using BonDeCommande.Shared.Models;
using Microsoft.JSInterop;

namespace BonDeCommande.Web.Services;

public class OrderService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly CartState _cart;
    private readonly OrderHistoryStore _history;

    public OrderService(HttpClient http, IJSRuntime js, CartState cart, OrderHistoryStore history)
    {
        _http = http;
        _js = js;
        _cart = cart;
        _history = history;
    }

    public async Task DownloadOrderPdfAsync(string orderNumber)
    {
        try
        {
            var response = await _http.GetAsync($"api/v1/orders/{orderNumber}/pdf");
            if (response.IsSuccessStatusCode)
            {
                var pdfBytes = await response.Content.ReadAsByteArrayAsync();
                await _js.InvokeVoidAsync(
                    "downloadFile",
                    $"commande_{orderNumber}.pdf",
                    Convert.ToBase64String(pdfBytes)
                );
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur PDF: {ex.Message}");
        }
    }

    public async Task GetOrdersAsync()
    {
        try
        {
            var orders = await _http.GetFromJsonAsync<List<OrderSummaryDto>>("api/v1/orders");
            if (orders != null)
            {
                _history.SetOrders(orders);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur lors de la récupération de l'historique : {ex.Message}");
        }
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
                { "Magasin Atelier", "pourcommandesss@gmail.com" },
                { "Préparation", "pourcommandesss@gmail.com" }
            };

            if (!magasinEmails.TryGetValue(_cart.PreparationPost, out string? recipientEmail))
            {
                recipientEmail = "pourcommandesss@gmail.com";
            }

            var response = await _http.PostAsJsonAsync($"api/v1/orders/create-pdf?email={recipientEmail}", dto);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return (false, error);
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
    public async Task<List<OrderSummaryDto>> GetBlockedOrdersAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<OrderSummaryDto>>("api/v1/orders/blocked") ?? new List<OrderSummaryDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur : {ex.Message}");
            return new List<OrderSummaryDto>();
        }
    }

    public async Task UnblockOrderAsync(string orderNumber)
    {
        try
        {
            await _http.PutAsync($"api/v1/orders/{orderNumber}/unblock", null);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur déblocage : {ex.Message}");
        }
    }

    public async Task<Order?> GetOrderDetailsAsync(string orderNumber)
    {
        try
        {
            return await _http.GetFromJsonAsync<Order>($"api/v1/orders/{orderNumber}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur GetOrderDetails: {ex.Message}");
            return null;
        }
    }
}
