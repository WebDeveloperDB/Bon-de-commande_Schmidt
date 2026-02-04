namespace BonDeCommande.Shared.Models;

public sealed class ArticleDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string? Famille { get; set; }
    public string? Quantite { get; set; }
    public string? Pdc { get; set; }
    public string? DepotPourU2 { get; set; }
    public string? UnitePourU2 { get; set; }
    public string? DepotPourLvr { get; set; }
    public string? UnitePourLvr { get; set; }
    public string? DepotPourU1 { get; set; }
    public string? UnitePourU1 { get; set; }
    public string? DepotPourU3 { get; set; }
    public string? UnitePourU3 { get; set; }
    public string? DepotPourCls { get; set; }
    public string? UnitePourCls { get; set; }
    public string? DepotOrigine { get; set; }
    public string? UniteDepotOrigine { get; set; }
    public string? LieuStockageU2 { get; set; }
    public string? LieuStockageLvr { get; set; }
    public string? LieuStockageLvrQuinc { get; set; }
    public string? LieuStockageU1 { get; set; }
    public string? LieuStockageU3 { get; set; }
    public string? LieuStockageCls { get; set; }
    public string? LieuStockageDepotOrigine { get; set; }
    public string? StatutArticle1 { get; set; }
    public string? DebutValidite1 { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public DateTime? AvailableTo { get; set; }
    public string? Commentaires { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string? ColVide1 { get; set; }
    public string? Concept { get; set; }
    public string? Date1 { get; set; }
    public string? Config { get; set; }
    public string? Date2 { get; set; }
    public string? ColVide2 { get; set; }
    public string? MajCodePeremption101214 { get; set; }
    public string? Statut041029042021 { get; set; }
    public string? StatutArticle2 { get; set; }
    public string? DebutValidite2 { get; set; }
    public bool IsArchived { get; set; }
    public int? PreparationPostId { get; set; }
    public string PreparationPost { get; set; } = string.Empty;
    public string ProductionSite { get; set; } = string.Empty;

    public int? FamilleId { get; set; }
    public int? UniteId { get; set; }
    public List<int> PreparationPostIds { get; set; } = new();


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
