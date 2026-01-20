

namespace BonDeCommande.Shared.Models;

public partial class Site
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Code { get; set; } = string.Empty;

    public string? Location { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
