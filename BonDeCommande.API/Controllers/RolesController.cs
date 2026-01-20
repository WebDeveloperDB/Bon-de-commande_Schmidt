using BonDeCommande.API.Data;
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
            return Ok(RoleCatalog.Roles);
            var roles = new List<Role>
            {
                new Role { Id = 1, Name = "Administrateur", Description = "Accès total" },
                new Role { Id = 2, Name = "Préparateur", Description = "Gestion des commandes" },
                new Role { Id = 3, Name = "Utilisateur", Description = "Consultation et commande" }
            };
            return Ok(roles);
        }
    }
}
