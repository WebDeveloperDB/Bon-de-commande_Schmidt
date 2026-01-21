
using BonDeCommande.API.Models;
using Microsoft.EntityFrameworkCore;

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
                entity.HasKey(o => o.Id);
                entity.HasMany(o => o.OrderLines)
                    .WithOne(ol => ol.Order)
                    .HasForeignKey(ol => ol.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<WorkPost>(entity =>
            {
                entity.HasIndex(e => e.SiteId, "IX_Users_SiteId");
                entity.HasIndex(e => e.WorkPostId, "IX_Users_WorkPostId");
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.Name).HasMaxLength(100);
            });

            builder.Entity<User>(entity =>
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

            builder.Entity<OrderLine>(entity =>
            {
                entity.HasKey(ol => ol.Id);
            });

            builder.Entity<ArticleWorkPostAuthorization>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.HasOne(a => a.Article)
                    .WithMany(art => art.Authorizations)
                    .HasForeignKey(a => a.ArticleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(a => a.WorkPost)
                    .WithMany(wp => wp.Authorizations)
                    .HasForeignKey(a => a.WorkPostId)
                    .OnDelete(DeleteBehavior.Cascade);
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
