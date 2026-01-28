using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Models
{
    [Table("Articles")]
    public class Article
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("Article")]
        public string Reference { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        [Column("Designation")]
        public string Designation { get; set; } = string.Empty;

      
        public int? UniteId { get; set; }

        [ForeignKey(nameof(UniteId))]
        public virtual Unites? Unite { get; set; }

        [MaxLength(50)]
        [Column("Famille")]
        public string? Famille { get; set; }

        public int? FamilleId { get; set; }

        [ForeignKey("FamilleId")]
        public virtual Familles? FamilleRef { get; set; }

        [Column("Quantité")]
        public string? Quantite { get; set; }

        [Column("PDC")]
        public string? Pdc { get; set; }

        [Column("Dépôt pour U2")]
        public string? DepotPourU2 { get; set; }

        [Column("Unité pour U2")]
        public string? UnitePourU2 { get; set; }

        [Column("Dépôt pour LVR")]
        public string? DepotPourLvr { get; set; }

        [Column("Unité pour LVR")]
        public string? UnitePourLvr { get; set; }

        [Column("Dépôt pour U1")]
        public string? DepotPourU1 { get; set; }

        [Column("Unité pour U1")]
        public string? UnitePourU1 { get; set; }

        [Column("Dépôt pour U3")]
        public string? DepotPourU3 { get; set; }

        [Column("Unité pour U3")]
        public string? UnitePourU3 { get; set; }

        [Column("Dépôt pour CLS")]
        public string? DepotPourCls { get; set; }

        [Column("Unité pour CLS")]
        public string? UnitePourCls { get; set; }

        [Column("Dépôt d'origine")]
        public string? DepotOrigine { get; set; }

        [Column("Unité pour dépôt d'origine")]
        public string? UniteDepotOrigine { get; set; }

        [Column("Lieu de stockage U2")]
        public string? LieuStockageU2 { get; set; }

        [Column("Lieu de stockage LVR")]
        public string? LieuStockageLvr { get; set; }

        [Column("Lieu de stockage LVR QUINC")]
        public string? LieuStockageLvrQuinc { get; set; }

        [Column("Lieu de stockage U1")]
        public string? LieuStockageU1 { get; set; }

        [Column("Lieu de stockage U3")]
        public string? LieuStockageU3 { get; set; }

        [Column("Lieu de stockage CLS")]
        public string? LieuStockageCls { get; set; }

        [Column("Lieu stk dépôt d'or.")]
        public string? LieuStockageDepotOrigine { get; set; }

        [Column("Statut article (1)")]
        public string? StatutArticle1 { get; set; }

        [Column("Début de validité (1)")]
        public string? DebutValidite1 { get; set; }

        [Column("applicable à compter du")]
        public DateTime? StartDate { get; set; }

        [Column("applicable jusqu'au")]
        public DateTime? EndDate { get; set; }

        [Column("Commentaires")]
        public string? Commentaires { get; set; }

        [MaxLength(50)]
        [Column("Unité de déduction")]
        public string? Unit { get; set; }

        [Column("col vide (1)")]
        public string? ColVide1 { get; set; }

        [Column("Concept")]
        public string? Concept { get; set; }

        [Column("Date (1)")]
        public string? Date1 { get; set; }

        [Column("Config")]
        public string? Config { get; set; }

        [Column("Date (2)")]
        public string? Date2 { get; set; }

        [Column("col vide (2)")]
        public string? ColVide2 { get; set; }

        [Column("MAJ Code péremption 10/12/14")]
        public string? MajCodePeremption101214 { get; set; }

        [Column("STATUT 04 10 29/04/2021")]
        public string? Statut041029042021 { get; set; }

        [Column("Statut article (2)")]
        public string? StatutArticle2 { get; set; }

        [Column("Début de validité (2)")]
        public string? DebutValidite2 { get; set; }

        public bool IsArchived { get; set; } = false;

        public int? PreparationPostId { get; set; }

        [ForeignKey(nameof(PreparationPostId))]
        public virtual WorkPost? PreparationPost { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();

        public virtual ICollection<ArticleWorkPostAuthorization> Authorizations { get; set; } = new List<ArticleWorkPostAuthorization>();
    }
}
