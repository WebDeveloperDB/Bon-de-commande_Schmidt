using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Models
{
    [Table("ArticleWorkPostAuthorizations")]
    public class ArticleWorkPostAuthorization
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ArticleId { get; set; }

        [ForeignKey(nameof(ArticleId))]
        public virtual Article Article { get; set; } = null!;

        [Required]
        public int WorkPostId { get; set; }

        [ForeignKey(nameof(WorkPostId))]
        public virtual WorkPost WorkPost { get; set; } = null!;

        public bool IsAuthorized { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
