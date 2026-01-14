using BonDeCommande.API.Context;
using BonDeCommande.API.Models;

namespace BonDeCommande.API.Data
{
    /// <summary>
    /// Classe pour insérer des données de test dans la base de données
    /// </summary>
    public static class DbSeeder
    {
        /// <summary>
        /// Ajoute des données de test si la base est vide
        /// </summary>
        public static void SeedData(MESDbContext context)
        {
            // Vérifier si des données existent déjà
            if (context.Sites.Any())
            {
                Console.WriteLine("?? La base contient déjà des données. Seed ignoré.");
                return;
            }

            Console.WriteLine("?? Insertion de données de test...");

            // 1. Créer des Sites
            var site1 = new Site
            {
                Name = "Site Mulhouse",
                Code = "MLH",
                Location = "15 Rue de l'Industrie, 68100 Mulhouse",
                IsActive = true
            };

            var site2 = new Site
            {
                Name = "Site Strasbourg",
                Code = "STR",
                Location = "25 Avenue de Colmar, 67000 Strasbourg",
                IsActive = true
            };

            context.Sites.AddRange(site1, site2);
            context.SaveChanges();
            Console.WriteLine("? 2 sites créés");

            // 2. Créer des Postes de Travail
            var posteReception = new WorkPost
            {
                Name = "Réception",
                Type = "Reception",
                SiteId = site1.Id,
                IsActive = true
            };

            var postePreparation = new WorkPost
            {
                Name = "Préparation",
                Type = "Preparation",
                SiteId = site1.Id,
                IsActive = true
            };

            var posteExpedition = new WorkPost
            {
                Name = "Expédition",
                Type = "Expedition",
                SiteId = site2.Id,
                IsActive = true
            };

            context.WorkPosts.AddRange(posteReception, postePreparation, posteExpedition);
            context.SaveChanges();
            Console.WriteLine("? 3 postes de travail créés");

            // 3. Créer des Utilisateurs avec rôles
            var user1 = new User
            {
                Name = "Jean Dupont",
                Email = "admin@bondecommande.fr",
                Role = "Administrateur",
                WorkPostId = posteReception.Id,
                SiteId = site1.Id,
                IsActive = true
            };

            var user2 = new User
            {
                Name = "Marie Martin",
                Email = "marie.martin@bondecommande.fr",
                Role = "Préparateur",
                WorkPostId = postePreparation.Id,
                SiteId = site1.Id,
                IsActive = true
            };

            var user3 = new User
            {
                Name = "Pierre Bernard",
                Email = "pierre.bernard@bondecommande.fr",
                Role = "Utilisateur",
                WorkPostId = posteExpedition.Id,
                SiteId = site2.Id,
                IsActive = true
            };

            var user4 = new User
            {
                Name = "Sophie Gestionnaire",
                Email = "sophie.gest@bondecommande.fr",
                Role = "Gestionnaire",
                WorkPostId = null,
                SiteId = site1.Id,
                IsActive = true
            };

            context.Users.AddRange(user1, user2, user3, user4);
            context.SaveChanges();
            Console.WriteLine("? 4 utilisateurs créés");

            // 4. Créer des Articles
            var article1 = new Article
            {
                Reference = "ART-001",
                Designation = "Vis M6x20",
                Unit = "Pièce",
                StartDate = DateTime.Now.AddMonths(-6),
                EndDate = DateTime.Now.AddYears(2),
                IsArchived = false,
                PreparationPostId = postePreparation.Id
            };

            var article2 = new Article
            {
                Reference = "ART-002",
                Designation = "Écrou M6",
                Unit = "Pièce",
                StartDate = DateTime.Now.AddMonths(-6),
                EndDate = DateTime.Now.AddYears(2),
                IsArchived = false,
                PreparationPostId = postePreparation.Id
            };

            var article3 = new Article
            {
                Reference = "ART-003",
                Designation = "Rondelle M6",
                Unit = "Pièce",
                StartDate = DateTime.Now.AddMonths(-3),
                EndDate = DateTime.Now.AddYears(2),
                IsArchived = false
            };

            var article4 = new Article
            {
                Reference = "ART-004",
                Designation = "Boulon M8x30",
                Unit = "Pièce",
                StartDate = DateTime.Now.AddMonths(-4),
                EndDate = DateTime.Now.AddYears(2),
                IsArchived = false
            };

            context.Articles.AddRange(article1, article2, article3, article4);
            context.SaveChanges();
            Console.WriteLine("? 4 articles créés");

            // 5. Créer des Autorisations Article/Poste
            var auth1 = new ArticleWorkPostAuthorization
            {
                ArticleId = article1.Id,
                WorkPostId = postePreparation.Id,
                IsAuthorized = true
            };

            var auth2 = new ArticleWorkPostAuthorization
            {
                ArticleId = article2.Id,
                WorkPostId = postePreparation.Id,
                IsAuthorized = true
            };

            var auth3 = new ArticleWorkPostAuthorization
            {
                ArticleId = article3.Id,
                WorkPostId = posteReception.Id,
                IsAuthorized = true
            };

            var auth4 = new ArticleWorkPostAuthorization
            {
                ArticleId = article4.Id,
                WorkPostId = posteExpedition.Id,
                IsAuthorized = true
            };

            context.ArticleWorkPostAuthorizations.AddRange(auth1, auth2, auth3, auth4);
            context.SaveChanges();
            Console.WriteLine("? 4 autorisations créées");

            // 6. Créer des Commandes
            var order1 = new Order
            {
                OrderNumber = "BDC-2024-001",
                CreatedDate = DateTime.Now.AddDays(-5),
                Status = "En préparation",
                UserId = user1.Id,
                WorkPostId = posteReception.Id,
                Comments = "Commande urgente"
            };

            var order2 = new Order
            {
                OrderNumber = "BDC-2024-002",
                CreatedDate = DateTime.Now.AddDays(-2),
                Status = "Validée",
                UserId = user2.Id,
                WorkPostId = postePreparation.Id,
                PreparationPostId = postePreparation.Id,
                Comments = "Commande standard"
            };

            context.Orders.AddRange(order1, order2);
            context.SaveChanges();
            Console.WriteLine("? 2 commandes créées");

            // 7. Créer des Lignes de Commande
            var line1 = new OrderLine
            {
                OrderId = order1.Id,
                ArticleId = article1.Id,
                Quantity = 50,
                Unit = "Pièce",
                OrderedQty = 50
            };

            var line2 = new OrderLine
            {
                OrderId = order1.Id,
                ArticleId = article2.Id,
                Quantity = 50,
                Unit = "Pièce",
                OrderedQty = 50
            };

            var line3 = new OrderLine
            {
                OrderId = order2.Id,
                ArticleId = article3.Id,
                Quantity = 100,
                Unit = "Pièce",
                OrderedQty = 100,
                DeliveredQty = 100
            };

            var line4 = new OrderLine
            {
                OrderId = order2.Id,
                ArticleId = article4.Id,
                Quantity = 20,
                Unit = "Pièce",
                OrderedQty = 20,
                DeliveredQty = 20
            };

            context.OrderLines.AddRange(line1, line2, line3, line4);
            context.SaveChanges();
            Console.WriteLine("? 4 lignes de commande créées");

            Console.WriteLine("?? Données de test insérées avec succès !");
        }
    }
}
