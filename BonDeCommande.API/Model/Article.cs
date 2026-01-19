using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BonDeCommande.API.Model;

[Table("Articles", Schema = "dbo")]
public class Article
{
    [Key]
    public int Id { get; set; }

    [MaxLength(50)]
    public string Reference { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Designation { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Unit { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public bool IsArchived { get; set; }

    public int? PreparationPostId { get; set; }

    [ForeignKey("PreparationPostId")]
    public BonDeCommande.Shared.Models.WorkPost? PreparationPost { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
