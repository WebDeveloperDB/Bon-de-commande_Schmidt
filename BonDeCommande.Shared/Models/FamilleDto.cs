using System.ComponentModel.DataAnnotations;

namespace BonDeCommande.Shared.Models
{
    public class FamilleDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire.")]
        public string Nom { get; set; } = string.Empty;
    }
}
