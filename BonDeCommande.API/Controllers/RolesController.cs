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
        }
    }
}
