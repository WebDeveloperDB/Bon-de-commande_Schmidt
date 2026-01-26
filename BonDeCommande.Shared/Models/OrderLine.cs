using System;

namespace BonDeCommande.Shared.Models
{
    public class OrderLine
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ArticleId { get; set; }
        public virtual Article Article { get; set; } = null!;
        public decimal Quantity { get; set; }
        public string Unit { get; set; } = string.Empty;
        public decimal? OrderedQty { get; set; }
        public decimal? DeliveredQty { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
