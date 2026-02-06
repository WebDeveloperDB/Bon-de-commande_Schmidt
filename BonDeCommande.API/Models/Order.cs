using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Models
{
    [Table("Orders")]
    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string OrderNumber { get; set; } = string.Empty;

        [Required]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User User { get; set; } = null!;

        [Required]
        public int WorkPostId { get; set; }

        [ForeignKey(nameof(WorkPostId))]
        public virtual WorkPost WorkPost { get; set; } = null!;

        public int? PreparationPostId { get; set; }

        [ForeignKey(nameof(PreparationPostId))]
        public virtual WorkPost? PreparationPost { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "En attente";

        [MaxLength(500)]
        public string? Comments { get; set; }

        [MaxLength(100)]
        public string? RequestedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();
    }
}
