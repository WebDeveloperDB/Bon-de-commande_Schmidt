using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Text.Json;

namespace BonDeCommande.Web.Services;

public sealed class CartState
{
    private readonly IJSRuntime _jsRuntime;
    private readonly AuthenticationStateProvider _authProvider;
    private readonly UserService _userService;
    private readonly List<CartLineDto> _lines = new();
    private bool _isInitialized;
    private const string StorageKey = "bondecommande_cart";

    public event Action? OnChange;

    public CartState(IJSRuntime jsRuntime, AuthenticationStateProvider authProvider, UserService userService)
    {
        _jsRuntime = jsRuntime;
        _authProvider = authProvider;
        _userService = userService;
    }

    public IReadOnlyList<CartLineDto> Lines => _lines;
    public string? Site { get; set; } = "Site Mulhouse";
    public string? Workstation { get; set; } = "Réception";
    public string? PreparationPost { get; set; } = "Préparation";
    public string RequestedBy { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public string? LastOrderMessage { get; set; }

    public int TotalLines => _lines.Count;
    public decimal TotalQuantity => _lines.Sum(l => l.Quantity);
    public bool IsEmpty => _lines.Count == 0;

    /// <summary>
    /// Initialise le panier en chargeant les données depuis le localStorage.
    /// Doit être appelé une fois au démarrage de l'application.
    /// </summary>
    public async Task InitializeAsync()
    {
        if (_isInitialized) return;

        RequestedBy = string.Empty; // Toujours vide au démarrage (demande user)

        try
        {
            var authState = await _authProvider.GetAuthenticationStateAsync();
            if (authState.User.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(authState.User.Identity.Name))
            {
                // RequestedBy = authState.User.Identity.Name;

                try
                {
                    var users = await _userService.GetUsersAsync();
                    var user = users.FirstOrDefault(u => u.Name == authState.User.Identity.Name);
                    if (user != null)
                    {
                        if (user.Site != null) Site = user.Site.Name;
                        if (user.WorkPost != null) Workstation = user.WorkPost.Designation;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error syncing user info: {ex.Message}");
                }
            }

            var json = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (!string.IsNullOrEmpty(json))
            {
                var state = JsonSerializer.Deserialize<CartStorageState>(json);
                if (state != null)
                {
                    _lines.Clear();
                    _lines.AddRange(state.Lines ?? new List<CartLineDto>());


                    if (Site == "Site Mulhouse") Site = state.Site ?? "CEN";
                    if (Workstation == "Réception") Workstation = state.Workstation ?? "Poste A1";

                    PreparationPost = state.PreparationPost ?? "Magasin Central";
                    Comment = state.Comment;
                }
            }
        }
        catch
        {
            // En cas d'erreur de lecture, on commence avec un panier vide
        }

        _isInitialized = true;
        Notify();
    }

    public void AddArticle(ArticleDto article, string depot, string site)
    {
        var line = _lines.FirstOrDefault(l => l.ArticleId == article.Id);
        if (line != null)
        {
            line.Quantity += 1m;
            line.DestinationDepot = depot;
            line.DestinationSite = site;
        }
        else
        {
            _lines.Add(new CartLineDto
            {
                ArticleId = article.Id,
                Reference = article.Reference,
                Designation = article.Designation,
                Unit = article.Unit,
                Quantity = 1m,
                DestinationDepot = depot,
                DestinationSite = site
            });
        }

        NotifyAndSave();
    }

    public void UpdateQuantity(int articleId, decimal quantity)
    {
        var line = _lines.FirstOrDefault(l => l.ArticleId == articleId);
        if (line == null)
        {
            return;
        }

        if (quantity <= 0m)
        {
            _lines.Remove(line);
        }
        else
        {
            line.Quantity = quantity;
        }

        NotifyAndSave();
    }

    public void RemoveLine(int articleId)
    {
        var line = _lines.FirstOrDefault(l => l.ArticleId == articleId);
        if (line != null)
        {
            _lines.Remove(line);
            NotifyAndSave();
        }
    }

    public bool IsValid()
    {
        return _lines.Count > 0 && _lines.All(l => l.Quantity > 0m);
    }

    public void Clear()
    {
        _lines.Clear();
        Comment = null;
        RequestedBy = string.Empty;
        NotifyAndSave();
    }

    private void Notify()
    {
        OnChange?.Invoke();
    }

    private void NotifyAndSave()
    {
        Notify();
        _ = SaveToStorageAsync();
    }

    private async Task SaveToStorageAsync()
    {
        try
        {
            var state = new CartStorageState
            {
                Lines = _lines.ToList(),
                Site = Site,
                Workstation = Workstation,
                PreparationPost = PreparationPost,
                RequestedBy = RequestedBy,
                Comment = Comment
            };
            var json = JsonSerializer.Serialize(state);
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }
        catch
        {
            // Ignorer les erreurs de sauvegarde
        }
    }

    /// <summary>
    /// Classe interne pour la sérialisation de l'état du panier
    /// </summary>
    private class CartStorageState
    {
        public List<CartLineDto>? Lines { get; set; }
        public string? Site { get; set; }
        public string? Workstation { get; set; }
        public string? PreparationPost { get; set; }
        public string? RequestedBy { get; set; }
        public string? Comment { get; set; }
    }
}
