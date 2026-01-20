using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Data
{
    public static class RoleCatalog
    {
        public static readonly IReadOnlyList<Role> Roles = new List<Role>
        {
            new Role { Id = 1, Name = "Administrateur", Description = "Acces complet" },
            new Role { Id = 2, Name = "Gestionnaire", Description = "Gestion des commandes" },
            new Role { Id = 3, Name = "Préparateur", Description = "Preparation des commandes" },
            new Role { Id = 4, Name = "Utilisateur", Description = "Creation des commandes" }
        };

        public static Role? FindById(int id)
        {
            return Roles.FirstOrDefault(role => role.Id == id);
        }

        public static Role? FindByName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return Roles.FirstOrDefault(role => string.Equals(role.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
