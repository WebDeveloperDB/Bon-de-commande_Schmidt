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

            var response = await _http.PostAsJsonAsync("api/v1/orders/create-pdf", dto);

            if (!response.IsSuccessStatusCode)
            {
                return (false, "Erreur lors de la création de la commande.");
            }

            var pdfBytes = await response.Content.ReadAsByteArrayAsync();

            _cart.Clear();

            await _js.InvokeVoidAsync(
                "downloadFile",
                $"commande_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
                Convert.ToBase64String(pdfBytes)
            );

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur : {ex.Message}");
        }
    }
}
