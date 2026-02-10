namespace BonDeCommande.Shared.Models;

public sealed class ArticleSummaryDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string? Famille { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string? Pdc { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public DateTime? AvailableTo { get; set; }
    public string PreparationPost { get; set; } = string.Empty;
    public string? Quantite { get; set; }
    public string? DepotPourU1 { get; set; }
    public string? DepotPourU2 { get; set; }
    public string? DepotPourU3 { get; set; }
    public string? DepotPourLvr { get; set; }
    public string? DepotPourCls { get; set; }
    public string? DepotOrigine { get; set; }
    public bool IsArchived { get; set; }
}
