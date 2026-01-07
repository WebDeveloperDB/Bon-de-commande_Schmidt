namespace BonDeCommande.Shared.Models;

public sealed class ArticleDto
{
    public Guid Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public DateTime? AvailableFrom { get; set; }
    public DateTime? AvailableTo { get; set; }
    public string PreparationPost { get; set; } = string.Empty;
}
