namespace BonDeCommande.Shared.Models;

public sealed class ArticleDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public DateTime? AvailableFrom { get; set; }
    public DateTime? AvailableTo { get; set; }
    public string PreparationPost { get; set; } = string.Empty;
    public string ProductionSite { get; set; } = string.Empty;

    public string AvailabilityStatus
    {
        get
        {
            var date = DateTime.Today;
            var status = "Disponible";
            if (AvailableFrom.HasValue && AvailableFrom.Value.Date > date) status = "Indisponible";
            if (AvailableTo.HasValue && AvailableTo.Value.Date < date) status = "Indisponible";

            var start = AvailableFrom?.ToString("yyyy-MM-dd") ?? "-";
            var end = AvailableTo?.ToString("yyyy-MM-dd") ?? "-";

            // On retourne tout le texte pour que le filtre fonctionne sur le statut ET les dates
            return $"{status} {start} -> {end}";
        }
    }
}
