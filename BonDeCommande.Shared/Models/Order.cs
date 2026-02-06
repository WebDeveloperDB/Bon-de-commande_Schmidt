using System;
using System.Collections.Generic;

namespace BonDeCommande.Shared.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;
        public int WorkPostId { get; set; }
        public virtual WorkPost WorkPost { get; set; } = null!;
        public int? PreparationPostId { get; set; }
        public virtual WorkPost? PreparationPost { get; set; }
        public string Status { get; set; } = "En attente";
        public string? Comments { get; set; }
        public string? RequestedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public virtual ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();
    }
}
