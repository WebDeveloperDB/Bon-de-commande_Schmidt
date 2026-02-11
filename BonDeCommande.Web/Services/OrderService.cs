using System.Net.Http.Json;
using BonDeCommande.Shared.Models;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.Authorization;

namespace BonDeCommande.Web.Services;

public class OrderService
{
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly CartState _cart;
    private readonly OrderHistoryStore _history;

    private readonly AuthenticationStateProvider _authProvider;

    public OrderService(HttpClient http, IJSRuntime js, CartState cart, OrderHistoryStore history, AuthenticationStateProvider authProvider)
    {
        _http = http;
        _js = js;
        _cart = cart;
        _history = history;
        _authProvider = authProvider;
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

    public async Task GetOrdersAsync(bool forceReload = false)
    {
        try
        {
            if (!forceReload && _history.Orders.Any())
            {
                return;
            }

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
            int currentUserId = 0;
            var authState = await _authProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int id))
                {
                    currentUserId = id;
                }
            }

            var dto = new CartPdfDto
            {
                Site = _cart.Site ?? string.Empty,
                RequestedBy = _cart.RequestedBy ?? string.Empty,
                PreparationPost = _cart.PreparationPost ?? string.Empty,
                Comment = _cart.Comment,
                UserId = currentUserId,
                Lines = _cart.Lines.Select(l => new CartLinePdfDto
                {
                    ArticleId = l.ArticleId,
                    Reference = l.Reference,
                    Designation = l.Designation,
                    Unit = l.Unit,
                    Quantity = l.Quantity
                }).ToList()
            };

            string? recipientEmail = null;

            var response = await _http.PostAsJsonAsync($"api/v1/orders/create-pdf?email={recipientEmail}", dto);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return (false, error);
            }

            if (response.Headers.Contains("X-Warning"))
            {
                var warning = response.Headers.GetValues("X-Warning").FirstOrDefault();
                return (true, warning ?? "Attention : Vérifiez vos emails.");
            }

            bool emailSent = response.Headers.Contains("X-Email-Sent-To");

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

    public async Task<(bool Success, string? ErrorMessage)> UnblockOrderAsync(string orderNumber)
    {
        try
        {
            var response = await _http.PutAsync($"api/v1/orders/{orderNumber}/unblock", null);
            
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return (false, error);
            }
            
            return (true, null);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur déblocage : {ex.Message}");
            return (false, $"Erreur : {ex.Message}");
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
