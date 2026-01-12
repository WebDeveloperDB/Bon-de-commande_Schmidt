using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BonDeCommande.API.Models
{
    [Table("WorkPosts")]
    public class WorkPost
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public int SiteId { get; set; }

        [ForeignKey(nameof(SiteId))]
        public virtual Site Site { get; set; } = null!;

        [MaxLength(50)]
        public string? Type { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<User> Users { get; set; } = new List<User>();

        public virtual ICollection<OrderBdc> Orders { get; set; } = new List<OrderBdc>();

        public virtual ICollection<OrderBdc> PreparationOrders { get; set; } = new List<OrderBdc>();

        public virtual ICollection<Article> ArticlesToPrepare { get; set; } = new List<Article>();

        public virtual ICollection<ArticleWorkPostAuthorization> Authorizations { get; set; } = new List<ArticleWorkPostAuthorization>();
    }
}
