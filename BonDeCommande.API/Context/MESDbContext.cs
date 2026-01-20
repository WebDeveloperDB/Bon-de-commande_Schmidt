
using BonDeCommande.API.Models;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Context
{
    public class MESDbContext : DbContext
    {
        private String _connectionString;
        public DbSet<Order> Orders { get; set; } = null!;
        public DbSet<Article> Articles { get; set; } = null!;
        public DbSet<BonDeCommande.Shared.Models.WorkPost> WorkPosts { get; set; } = null!;
        public DbSet<BonDeCommande.Shared.Models.Site> Sites { get; set; } = null!;
        public DbSet<BonDeCommande.Shared.Models.User> Users { get; set; } = null!;
        public DbSet<BonDeCommande.Shared.Models.Role> Roles { get; set; } = null!;
        public DbSet<OrderLine> OrderLines { get; set; }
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
            builder.Entity<Order>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.HasMany(o => o.OrderLines)
                    .WithOne(ol => ol.Order)
                    .HasForeignKey(ol => ol.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<BonDeCommande.Shared.Models.User>(entity =>
            {
                entity.HasIndex(e => e.SiteId, "IX_Users_SiteId");
                entity.HasIndex(e => e.WorkPostId, "IX_Users_WorkPostId");
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.Name).HasMaxLength(100);
            });

            builder.Entity<BonDeCommande.Shared.Models.Role>(entity =>
            {
                entity.ToTable("Roles", "dbo");
                entity.Property(e => e.Name).HasMaxLength(50);
            });

            builder.Entity<BonDeCommande.Shared.Models.WorkPost>(entity =>
            {
                entity.ToTable("WorkPosts", "dbo");
                entity.Property(e => e.PostCharge).HasMaxLength(100);
            });

            builder.Entity<BonDeCommande.Shared.Models.Site>(entity =>
            {
                entity.ToTable("Sites", "dbo");
                entity.Property(e => e.Name).HasMaxLength(100);
            });
        }

        public Order? GetOrder(int orderNumber)
        {
            if (Orders != null)
                return Orders.Where(o => o.OrderNumber != null && o.OrderNumber.Equals(orderNumber.ToString())).FirstOrDefault();
            else
                return null;
        }

    }
}
