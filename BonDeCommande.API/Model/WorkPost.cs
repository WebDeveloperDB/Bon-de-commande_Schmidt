using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BonDeCommande.API.Model;

[Table("WorkPosts", Schema = "dbo")]
public class WorkPost
{
    [Key]
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int SiteId { get; set; }

    [ForeignKey("SiteId")]
    public Site? Site { get; set; }

    [MaxLength(50)]
    public string? Type { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
