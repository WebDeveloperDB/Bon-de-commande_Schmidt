using BonDeCommande.API.Models;
using Microsoft.EntityFrameworkCore;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Context
{
    public class MESDbContext : DbContext
    {
        private String _connectionString;
        
        public DbSet<Article> Articles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderLine> OrderLines { get; set; }
        public DbSet<WorkPost> WorkPosts { get; set; }
        public DbSet<Site> Sites { get; set; }
        public DbSet<ArticleWorkPostAuthorization> ArticleWorkPostAuthorizations { get; set; }

        public MESDbContext()
        {
            _connectionString = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=DB_BonDeCommande;Integrated Security=True;TrustServerCertificate=True";
        }

        public MESDbContext(String connectionString)
        {
            _connectionString = connectionString;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(_connectionString);
            }
        }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Site>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.HasMany(s => s.WorkPosts)
                    .WithOne(wp => wp.Site)
                    .HasForeignKey(wp => wp.SiteId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<WorkPost>(entity =>
            {
                entity.HasKey(wp => wp.Id);
                
                entity.HasMany(wp => wp.Users)
                    .WithOne(u => u.WorkPost)
                    .HasForeignKey(u => u.WorkPostId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(wp => wp.Orders)
                    .WithOne(o => o.WorkPost)
                    .HasForeignKey(o => o.WorkPostId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(wp => wp.PreparationOrders)
                    .WithOne(o => o.PreparationPost)
                    .HasForeignKey(o => o.PreparationPostId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasMany(wp => wp.ArticlesToPrepare)
                    .WithOne(a => a.PreparationPost)
                    .HasForeignKey(a => a.PreparationPostId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.Id);
                entity.HasMany(u => u.Orders)
                    .WithOne(o => o.User)
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Article>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.HasMany(a => a.OrderLines)
                    .WithOne(ol => ol.Article)
                    .HasForeignKey(ol => ol.ArticleId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Order>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.HasMany(o => o.OrderLines)
                    .WithOne(ol => ol.Order)
                    .HasForeignKey(ol => ol.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        public Order? GetOrder(int orderNumber)
        {
            if (Orders != null)
                return Orders.Where(o => o.NumCommande != null && o.NumCommande.Equals(orderNumber.ToString())).FirstOrDefault();
            else
                return null;
        }

    }
}