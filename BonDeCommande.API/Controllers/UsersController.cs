using BonDeCommande.API.Context;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly MESDbContext _context;

        public UsersController(MESDbContext context)
        {
            _context = context;
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { message = "API is working!" });
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BonDeCommande.Shared.Models.User>>> GetUsers()
        {
            try
            {
                if (_context.Users == null)
                {
                    return Problem(
                        detail: "La table Users n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration de la base de données"
                    );
                }

                var users = await _context.Users
                    .Include(u => u.WorkPost)
                    .Include(u => u.Site)
                    .Include(u => u.Role)
                    .ToListAsync();

                return Ok(users);
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement des utilisateurs. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (InvalidOperationException ioEx)
            {
                return Problem(
                    detail: $"Erreur de configuration: {ioEx.Message}. Veuillez vérifier la configuration de la base de données.",
                    statusCode: 500,
                    title: "Erreur de configuration"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Une erreur inattendue s'est produite lors du chargement des utilisateurs: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpPost]
        public async Task<ActionResult<BonDeCommande.Shared.Models.User>> PostUser(BonDeCommande.Shared.Models.User userDto)
        {
            try
            {
                if (_context.Users == null)
                {
                    return Problem(
                        detail: "La table Users n'est pas accessible. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }

                // Validation
                if (string.IsNullOrWhiteSpace(userDto.Name))
                {
                    return BadRequest(new
                    {
                        message = "Le nom de l'utilisateur est obligatoire.",
                        errorType = "ValidationError",
                        field = "Name"
                    });
                }

                if (string.IsNullOrWhiteSpace(userDto.Email))
                {
                    return BadRequest(new
                    {
                        message = "L'email de l'utilisateur est obligatoire.",
                        errorType = "ValidationError",
                        field = "Email"
                    });
                }

                // Vérifier si l'email existe déjà
                var existingUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == userDto.Email);
                
                if (existingUser != null)
                {
                    return BadRequest(new
                    {
                        message = $"Un utilisateur avec l'email '{userDto.Email}' existe déjà.",
                        errorType = "DuplicateEmail",
                        field = "Email"
                    });
                }

                var user = new BonDeCommande.Shared.Models.User
                {
                    Name = userDto.Name,
                    Email = userDto.Email,
                    RoleId = userDto.RoleId,
                    WorkPostId = userDto.WorkPostId,
                    SiteId = userDto.SiteId,
                    IsActive = userDto.IsActive,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                userDto.Id = user.Id;
                return CreatedAtAction("GetUsers", new { id = user.Id }, userDto);
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                {
                    return BadRequest(new
                    {
                        message = "Un utilisateur avec cet email existe déjà.",
                        errorType = "DuplicateKey",
                        details = innerMessage
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de la création: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur de création"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de la création de l'utilisateur: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutUser(int id, BonDeCommande.Shared.Models.User userDto)
        {
            try
            {
                if (id != userDto.Id)
                {
                    return BadRequest(new
                    {
                        message = "L'ID de l'URL ne correspond pas à l'ID de l'utilisateur dans les données envoyées.",
                        errorType = "ValidationError",
                        field = "Id"
                    });
                }

                var existingUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
                
                if (existingUser == null)
                {
                    return NotFound(new
                    {
                        message = $"L'utilisateur avec l'ID {id} n'existe pas ou a été supprimé.",
                        errorType = "NotFound"
                    });
                }

                // Vérifier si l'email est modifié et s'il existe déjà
                if (existingUser.Email != userDto.Email)
                {
                    var duplicateEmail = await _context.Users
                        .AnyAsync(u => u.Email == userDto.Email && u.Id != id);
                    
                    if (duplicateEmail)
                    {
                        return BadRequest(new
                        {
                            message = $"Un autre utilisateur avec l'email '{userDto.Email}' existe déjà.",
                            errorType = "DuplicateEmail",
                            field = "Email"
                        });
                    }
                }

                var updatedUser = new BonDeCommande.Shared.Models.User
                {
                    Id = userDto.Id,
                    Name = userDto.Name,
                    Email = userDto.Email,
                    RoleId = userDto.RoleId,
                    WorkPostId = userDto.WorkPostId,
                    SiteId = userDto.SiteId,
                    IsActive = userDto.IsActive,
                    CreatedAt = existingUser.CreatedAt,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Entry(updatedUser).State = EntityState.Modified;

                await _context.SaveChangesAsync();
                
                return Ok(new { message = $"Utilisateur '{updatedUser.Name}' mis à jour avec succès." });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(id))
                {
                    return NotFound(new
                    {
                        message = $"L'utilisateur avec l'ID {id} n'existe plus. Il a peut-être été supprimé par un autre utilisateur.",
                        errorType = "ConcurrencyError"
                    });
                }
                
                return Problem(
                    detail: "L'utilisateur a été modifié par un autre utilisateur. Veuillez recharger les données et réessayer.",
                    statusCode: 409,
                    title: "Conflit de modification"
                );
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                {
                    return BadRequest(new
                    {
                        message = "La modification crée un doublon (email déjà existant).",
                        errorType = "DuplicateKey",
                        details = innerMessage
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de la mise à jour: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur de mise à jour"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de la mise à jour: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            try
            {
                if (_context.Users == null)
                {
                    return Problem(
                        detail: "La table Users n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }
                
                var user = await _context.Users
                    .Include(u => u.WorkPost)
                    .Include(u => u.Site)
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (user == null)
                {
                    return NotFound(new
                    {
                        message = $"L'utilisateur avec l'ID {id} n'existe pas ou a été supprimé.",
                        errorType = "NotFound"
                    });
                }

                return user;
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement de l'utilisateur. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors du chargement de l'utilisateur: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                if (_context.Users == null)
                {
                    return Problem(
                        detail: "La table Users n'est pas accessible. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration"
                    );
                }
                
                var user = await _context.Users.FindAsync(id);
                
                if (user == null)
                {
                    return NotFound(new 
                    { 
                        message = $"L'utilisateur avec l'ID {id} n'existe pas ou a déjà été supprimé.",
                        errorType = "NotFound"
                    });
                }

                // Vérifier si l'utilisateur a des commandes
                var hasOrders = await _context.Orders.AnyAsync(o => o.UserId == id);
                if (hasOrders)
                {
                    return BadRequest(new
                    {
                        message = $"Impossible de supprimer l'utilisateur '{user.Name}' car il a créé des commandes.",
                        errorType = "ForeignKeyConstraint",
                        suggestion = "Vous pouvez désactiver cet utilisateur au lieu de le supprimer."
                    });
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                return Ok(new { message = $"Utilisateur '{user.Name}' supprimé avec succès." });
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                
                if (innerMessage.Contains("FOREIGN KEY") || innerMessage.Contains("REFERENCE"))
                {
                    return BadRequest(new
                    {
                        message = "Impossible de supprimer l'utilisateur car il est référencé dans d'autres données (commandes, etc.).",
                        errorType = "ForeignKeyConstraint",
                        details = innerMessage,
                        suggestion = "Désactivez l'utilisateur au lieu de le supprimer."
                    });
                }
                
                return Problem(
                    detail: $"Erreur de base de données lors de la suppression: {innerMessage}",
                    statusCode: 500,
                    title: "Erreur de suppression"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Erreur inattendue lors de la suppression de l'utilisateur: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }


        private bool UserExists(int id)
        {
            return (_context.Users?.Any(e => e.Id == id)).GetValueOrDefault();
        }
    }
}
