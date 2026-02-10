using System.Net.Http.Json;
using BonDeCommande.Shared.Models;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net;
using System.Text.Json;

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
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[ERROR] Impossible de télécharger le PDF de la commande {orderNumber}: {errorContent}");
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors du téléchargement du PDF: {httpEx.Message}");
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] Le téléchargement du PDF a expiré.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur PDF: {ex.Message}");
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

            var response = await _http.GetAsync("api/v1/orders");
            
            if (response.IsSuccessStatusCode)
            {
                var orders = await response.Content.ReadFromJsonAsync<List<OrderSummaryDto>>();
                if (orders != null)
                {
                    _history.SetOrders(orders);
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Tenter de parser l'erreur structurée
                try
                {
                    var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("detail"))
                    {
                        Console.WriteLine($"[ERROR] Erreur lors de la récupération de l'historique: {errorObj["detail"]}");
                        return;
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.InternalServerError => $"Erreur serveur lors du chargement de l'historique: {errorContent}",
                    HttpStatusCode.NotFound => "Le service de commandes n'est pas disponible.",
                    _ => $"Erreur lors du chargement de l'historique (Code: {response.StatusCode}): {errorContent}"
                };
                
                Console.WriteLine($"[ERROR] {message}");
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors de la récupération de l'historique: {httpEx.Message}. Vérifiez votre réseau.");
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] La requête a expiré. Le serveur ne répond pas.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur inattendue lors de la récupération de l'historique: {ex.Message}");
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
            var response = await _http.GetAsync("api/v1/orders/blocked");
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<OrderSummaryDto>>() ?? new List<OrderSummaryDto>();
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Tenter de parser l'erreur structurée
                try
                {
                    var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("detail"))
                    {
                        Console.WriteLine($"[ERROR] Erreur lors de la récupération des commandes bloquées: {errorObj["detail"]}");
                        return new List<OrderSummaryDto>();
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.InternalServerError => $"Erreur serveur lors du chargement des commandes bloquées: {errorContent}",
                    HttpStatusCode.NotFound => "Le service de commandes bloquées n'est pas disponible.",
                    _ => $"Erreur lors du chargement des commandes bloquées (Code: {response.StatusCode}): {errorContent}"
                };
                
                Console.WriteLine($"[ERROR] {message}");
                return new List<OrderSummaryDto>();
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors de la récupération des commandes bloquées: {httpEx.Message}");
            return new List<OrderSummaryDto>();
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] La requête a expiré lors de la récupération des commandes bloquées.");
            return new List<OrderSummaryDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur inattendue lors de la récupération des commandes bloquées: {ex.Message}");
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
<<<<<<< HEAD
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Tenter de parser l'erreur structurée
                try
                {
                    var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("detail"))
                    {
                        Console.WriteLine($"[ERROR] Erreur lors du déblocage de la commande {orderNumber}: {errorObj["detail"]}");
                        return;
                    }
                }
                catch { }
                
                Console.WriteLine($"[ERROR] Erreur déblocage de la commande {orderNumber}: {errorContent}");
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors du déblocage: {httpEx.Message}");
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] Le déblocage a expiré.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur déblocage : {ex.Message}");
=======
                var error = await response.Content.ReadAsStringAsync();
                return (false, error);
            }
            
            return (true, null);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur déblocage : {ex.Message}");
            return (false, $"Erreur : {ex.Message}");
>>>>>>> f2496a41eb6622bd748f659c4636f38659389570
        }
    }

    public async Task<Order?> GetOrderDetailsAsync(string orderNumber)
    {
        try
        {
            var response = await _http.GetAsync($"api/v1/orders/{orderNumber}");
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<Order>();
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Tenter de parser l'erreur structurée
                try
                {
                    var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("detail"))
                    {
                        Console.WriteLine($"[ERROR] Erreur lors de la récupération des détails de la commande {orderNumber}: {errorObj["detail"]}");
                        return null;
                    }
                    else if (errorObj != null && errorObj.ContainsKey("message"))
                    {
                        Console.WriteLine($"[ERROR] {errorObj["message"]}");
                        return null;
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.NotFound => $"La commande '{orderNumber}' n'existe pas ou a été supprimée.",
                    HttpStatusCode.BadRequest => $"Requête invalide pour la commande {orderNumber}: {errorContent}",
                    HttpStatusCode.InternalServerError => $"Erreur serveur lors du chargement de la commande {orderNumber}: {errorContent}",
                    _ => $"Erreur lors du chargement de la commande {orderNumber} (Code: {response.StatusCode}): {errorContent}"
                };
                
                Console.WriteLine($"[ERROR] {message}");
                return null;
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors de GetOrderDetails: {httpEx.Message}");
            return null;
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] La requête GetOrderDetails a expiré.");
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur GetOrderDetails: {ex.Message}");
            return null;
        }
    }
}
