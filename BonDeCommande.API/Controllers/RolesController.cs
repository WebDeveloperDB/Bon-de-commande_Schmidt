using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RolesController : ControllerBase
    {
        [HttpGet]
        public ActionResult<IEnumerable<Role>> GetRoles()
        {
            // Retourner les rôles statiques puisqu'il n'y a pas de table Roles en BDD
            var roles = new List<Role>
            {
                new Role { Id = 1, Name = "Administrateur", Description = "Accès complet à l'administration" },
                new Role { Id = 2, Name = "Préparateur", Description = "Prépare les commandes" },
                new Role { Id = 3, Name = "Gestionnaire", Description = "Consulte toutes les commandes" },
                new Role { Id = 4, Name = "Utilisateur", Description = "Crée des commandes" }
            };

            return Ok(roles);
        }
    }
}
