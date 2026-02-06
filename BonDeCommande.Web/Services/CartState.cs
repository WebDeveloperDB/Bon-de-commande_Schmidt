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

    public string? Site => _lines.Any() 
        ? string.Join(" - ", _lines.Select(l => l.DestinationSite).Where(s => !string.IsNullOrEmpty(s) && s != "-").Distinct()) 
        : "N/A";

    public string? PreparationPost => _lines.Any() 
        ? string.Join(" - ", _lines.Select(l => l.DestinationDepot).Where(d => !string.IsNullOrEmpty(d) && d != "-").Distinct()) 
        : "Préparation";

    public string RequestedBy { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public string? LastOrderMessage { get; set; }

    public int TotalLines => _lines.Count;
    public decimal TotalQuantity => _lines.Sum(l => l.Quantity);
    public bool IsEmpty => _lines.Count == 0;

    /// <summary>
    /// Initialise le panier en chargeant les données depuis le localStorage.
    /// </summary>
    public async Task InitializeAsync()
    {
        if (_isInitialized) return;

        RequestedBy = string.Empty;

        try
        {
            var json = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (!string.IsNullOrEmpty(json))
            {
                var state = JsonSerializer.Deserialize<CartStorageState>(json);
                if (state != null)
                {
                    _lines.Clear();
                    _lines.AddRange(state.Lines ?? new List<CartLineDto>());
                    Comment = state.Comment;
                }
            }
        }
        catch
        {
            // Empty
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
        if (line == null) return;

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
                RequestedBy = RequestedBy,
                Comment = Comment
            };
            var json = JsonSerializer.Serialize(state);
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }
        catch
        {
            // Empty
        }
    }

    private class CartStorageState
    {
        public List<CartLineDto>? Lines { get; set; }
        public string? RequestedBy { get; set; }
        public string? Comment { get; set; }
    }
}
