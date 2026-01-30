using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BonDeCommande.Shared.Models
{
    [Table("WorkPosts")]
    public partial class WorkPost
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string PostCharge { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Designation { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Phone { get; set; } = string.Empty;

        public int SiteId { get; set; }

        public virtual Site? Site { get; set; }

        [MaxLength(50)]
        public string? Email { get; set; }

        [MaxLength(100)]
        public string? Secteur { get; set; }

        [MaxLength(100)]
        public string? Atelier { get; set; }

        [MaxLength(100)]
        public string? Section { get; set; }

        [MaxLength(100)]
        public string? Atelier2 { get; set; }

        [MaxLength(100)]
        public string? TypePoste { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

    }
}
