namespace BonDeCommande.Web.Pages.Admin
{
    using System;
    using System.ComponentModel.DataAnnotations;

    public class ArticleFormModel
    {
        [Required] public string Reference { get; set; } = "";
        [Required] public string Designation { get; set; } = "";
        [Required] public string Unit { get; set; } = "";
        [Required] public string PreparationPost { get; set; } = "";
        [Required] public string ProductionSite { get; set; } = "";

        [Required]
        public int? FamilleId { get; set; }

        [Required]
        public int? UniteId { get; set; }

        public int Quantite { get; set; } = 1;

        public DateTime? AvailableFrom { get; set; }
        public DateTime? AvailableTo { get; set; }

        public bool Permanent { get; set; }

        public int? PreparationPostId    { get; set; }
        public IEnumerable<int> PreparationPostIds { get; set; } = new List<int>();


        public AnnexesModel Annexes { get; set; } = new AnnexesModel();

        
       
    }
}


public class AnnexesModel
{
                      // Dépôts //
    public string DepotPourU1 { get; set; } = string.Empty;
    public string DepotPourU2 { get; set; } = string.Empty;
    public string DepotPourU3 { get; set; } = string.Empty;
    public string DepotPourLvr { get; set; } = string.Empty;
    public string DepotPourCls { get; set; } = string.Empty;
    public string DepotOrigine { get; set; } = string.Empty;

                     // Unités //
    public string UnitePourU1 { get; set; } = string.Empty;
    public string UnitePourU2 { get; set; } = string.Empty;
    public string UnitePourU3 { get; set; } = string.Empty;
    public string UnitePourCls { get; set; } = string.Empty;
    public string UniteDepotOrigine { get; set; } = string.Empty;

                  // Lieux de stockage //
    public string LieuStockageU1 { get; set; } = string.Empty;
    public string LieuStockageU2 { get; set; } = string.Empty;
    public string LieuStockageU3 { get; set; } = string.Empty;
    public string LieuStockageLvr { get; set; } = string.Empty;
    public string LieuStockageLvrQuinc { get; set; } = string.Empty;
    public string LieuStockageCls { get; set; } = string.Empty;
    public string LieuStockageDepotOrigine { get; set; } = string.Empty;

                     // Random //
    public string StatutArticle1 { get; set; } = string.Empty;
    public string? DebutValidite1 { get; set; }
    public string Commentaires { get; set; } = string.Empty;
}
