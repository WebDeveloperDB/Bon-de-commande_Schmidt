namespace BonDeCommande.Shared.Models;

public sealed class CartLineDto
{
    public int ArticleId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string? DestinationDepot { get; set; }
    public string? DestinationSite { get; set; }
    public decimal Quantity { get; set; }
}
