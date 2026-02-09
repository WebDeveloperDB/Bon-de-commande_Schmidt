using System;
using System.Collections.Generic;

namespace BonDeCommande.Shared.Models
{
    public class Article
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public string? Famille { get; set; }
        public string? Quantite { get; set; }
        public string? Unit { get; set; }
        public int? PreparationPostId { get; set; }
        public virtual WorkPost? PreparationPost { get; set; }
        public bool IsArchived { get; set; }
        public string? Pdc { get; set; }
        public string? DepotPourU1 { get; set; }
        public string? DepotPourU2 { get; set; }
        public string? DepotPourU3 { get; set; }
        public string? DepotPourLvr { get; set; }
        public string? DepotPourCls { get; set; }
        public string? DepotOrigine { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
