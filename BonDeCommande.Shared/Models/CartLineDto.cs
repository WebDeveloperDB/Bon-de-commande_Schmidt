namespace BonDeCommande.Shared.Models;

public sealed class CartLineDto
{
    public Guid ArticleId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}
