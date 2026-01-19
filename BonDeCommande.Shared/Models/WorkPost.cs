using System.ComponentModel.DataAnnotations;

namespace BonDeCommande.Shared.Models;

public partial class WorkPost
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = null!;

    public int SiteId { get; set; }

    public virtual Site? Site { get; set; }

    [MaxLength(50)]
    public string? Type { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
