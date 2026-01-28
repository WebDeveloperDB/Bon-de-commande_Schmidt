using System.ComponentModel.DataAnnotations;

namespace BonDeCommande.Shared.Models
{
    public class UnitesDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire.")]
        public string Nom_unites { get; set; } = string.Empty;
    }
}
