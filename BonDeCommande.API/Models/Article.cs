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
        public string Reference { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Designation { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Unit { get; set; } = string.Empty;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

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
