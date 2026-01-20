using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services;

public sealed class CartState
{
    private readonly List<CartLineDto> _lines = new();

    public event Action? OnChange;

    public IReadOnlyList<CartLineDto> Lines => _lines;
    public string Site { get; set; } = "Site Mulhouse";
    public string Workstation { get; set; } = "Réception";
    public string PreparationPost { get; set; } = "Préparation";
    public string RequestedBy { get; set; } = "Jean Dupont";
    public string? Comment { get; set; }

    public int TotalLines => _lines.Count;
    public decimal TotalQuantity => _lines.Sum(l => l.Quantity);
    public bool IsEmpty => _lines.Count == 0;

    public void AddArticle(ArticleDto article)
    {
        var line = _lines.FirstOrDefault(l => l.ArticleId == article.Id);
        if (line != null)
        {
            line.Quantity += 1m;
        }
        else
        {
            _lines.Add(new CartLineDto
            {
                ArticleId = article.Id,
                Reference = article.Reference,
                Designation = article.Designation,
                Unit = article.Unit,
                Quantity = 1m
            });
        }

        Notify();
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

        Notify();
    }

    public void RemoveLine(int articleId)
    {
        var line = _lines.FirstOrDefault(l => l.ArticleId == articleId);
        if (line != null)
        {
            _lines.Remove(line);
            Notify();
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
        Notify();
    }

    private void Notify()
    {
        OnChange?.Invoke();
    }
}
