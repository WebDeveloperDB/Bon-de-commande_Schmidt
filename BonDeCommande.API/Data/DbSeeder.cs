using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using Order = BonDeCommande.API.Models.Order;
using OrderLine = BonDeCommande.API.Models.OrderLine;
using Article = BonDeCommande.API.Models.Article;
using Role = BonDeCommande.Shared.Models.Role;
using Site = BonDeCommande.Shared.Models.Site;
using User = BonDeCommande.Shared.Models.User;
using WorkPost = BonDeCommande.Shared.Models.WorkPost;

namespace BonDeCommande.API.Data
{
    
    public static class DbSeeder
    {
       
        public static void SeedData(MESDbContext context)
        {
          
            if (context.Sites.Any())
            {
                Console.WriteLine("?? La base contient d�j� des donn�es. Seed ignor�.");
                return;
            }

            Console.WriteLine("?? Insertion de donn�es de test...");

          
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
            Console.WriteLine("? 2 sites cr��s");

           
            var posteReception = new WorkPost
            {
                PostCharge = "Réception",
                Designation = "Reception",
                Phone = "0102030405",
                SiteId = site1.Id,
                IsActive = true
            };

            var postePreparation = new WorkPost
            {
                PostCharge = "Préparation",
                Designation = "Preparation",
                Phone = "0102030405",
                SiteId = site1.Id,
                IsActive = true
            };

            var posteExpedition = new WorkPost
            {
                PostCharge = "Expédition",
                Designation = "Expedition",
                Phone = "0102030405",
                SiteId = site2.Id,
                IsActive = true
            };

            context.WorkPosts.AddRange(posteReception, postePreparation, posteExpedition);
            context.SaveChanges();
            Console.WriteLine("? 3 postes de travail cr��s");

           
            var roleAdmin = new Role { Name = "Administrateur" };
            var rolePrep = new Role { Name = "Preparateur" };
            var roleUser = new Role { Name = "Utilisateur" };
            var roleGest = new Role { Name = "Gestionnaire" };
            context.Roles.AddRange(roleAdmin, rolePrep, roleUser, roleGest);
            context.SaveChanges();
            Console.WriteLine("➜ 4 roles créés");

            var user1 = new User
            {
                Name = "Jean Dupont",
                Email = "admin@bondecommande.fr",
                RoleId = roleAdmin.Id,
                WorkPostId = posteReception.Id,
                SiteId = site1.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var user2 = new User
            {
                Name = "Marie Martin",
                Email = "marie.martin@bondecommande.fr",
                RoleId = rolePrep.Id,
                WorkPostId = postePreparation.Id,
                SiteId = site1.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var user3 = new User
            {
                Name = "Pierre Bernard",
                Email = "pierre.bernard@bondecommande.fr",
                RoleId = roleUser.Id,
                WorkPostId = posteExpedition.Id,
                SiteId = site2.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var user4 = new User
            {
                Name = "Sophie Gestionnaire",
                Email = "sophie.gest@bondecommande.fr",
                RoleId = roleGest.Id,
                WorkPostId = null,
                SiteId = site1.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            context.Users.AddRange(user1, user2, user3, user4);
            context.SaveChanges();
            Console.WriteLine("✓ 4 utilisateurs créés");

         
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
            Console.WriteLine("? 4 articles cr��s");

            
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
            Console.WriteLine("? 4 autorisations cr��es");

         
            var order1 = new Order
            {
                OrderNumber = "BDC-2024-001",
                CreatedDate = DateTime.Now.AddDays(-5),
                Status = "En pr�paration",
                UserId = user1.Id,
                WorkPostId = posteReception.Id,
                Comments = "Commande urgente"
            };

            var order2 = new Order
            {
                OrderNumber = "BDC-2024-002",
                CreatedDate = DateTime.Now.AddDays(-2),
                Status = "Valid�e",
                UserId = user2.Id,
                WorkPostId = postePreparation.Id,
                PreparationPostId = postePreparation.Id,
                Comments = "Commande standard"
            };

            context.Orders.AddRange(order1, order2);
            context.SaveChanges();
            Console.WriteLine("? 2 commandes cr��es");

          
            var line1 = new OrderLine
            {
                OrderId = order1.Id,
                ArticleId = article1.Id,
                Quantity = 50,
                Unit = "Pi�ce",
                OrderedQty = 50
            };

            var line2 = new OrderLine
            {
                OrderId = order1.Id,
                ArticleId = article2.Id,
                Quantity = 50,
                Unit = "Pi�ce",
                OrderedQty = 50
            };

            var line3 = new OrderLine
            {
                OrderId = order2.Id,
                ArticleId = article3.Id,
                Quantity = 100,
                Unit = "Pi�ce",
                OrderedQty = 100,
                DeliveredQty = 100
            };

            var line4 = new OrderLine
            {
                OrderId = order2.Id,
                ArticleId = article4.Id,
                Quantity = 20,
                Unit = "Pi�ce",
                OrderedQty = 20,
                DeliveredQty = 20
            };

            context.OrderLines.AddRange(line1, line2, line3, line4);
            context.SaveChanges();
            Console.WriteLine("? 4 lignes de commande cr��es");

            Console.WriteLine("?? Donn�es de test ins�r�es avec succ�s !");
        }
    }
}
