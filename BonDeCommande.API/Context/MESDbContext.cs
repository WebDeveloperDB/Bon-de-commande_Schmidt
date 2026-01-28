using ApiModels = BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.EntityFrameworkCore;
using BonDeCommande.API.Models;

namespace BonDeCommande.API.Context
{
    public class MESDbContext : DbContext
    {
        private String _connectionString;
        
        public DbSet<ApiModels.Article> Articles { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<ApiModels.Familles> Familles { get; set; } // Added from develop branch
        public DbSet<ApiModels.Order> Orders { get; set; }
        public DbSet<ApiModels.OrderLine> OrderLines { get; set; }
        public DbSet<WorkPost> WorkPosts { get; set; }
        public DbSet<Site> Sites { get; set; }
        public DbSet<ApiModels.ArticleWorkPostAuthorization> ArticleWorkPostAuthorizations { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Unites> Unites { get; set; }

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
                entity.ToTable("Sites", "dbo");
                entity.HasKey(o => o.Id);
                entity.Property(e => e.Name).HasMaxLength(100);
            });

            builder.Entity<WorkPost>(entity =>
            {
                entity.ToTable("WorkPosts", "dbo");
                entity.HasIndex(e => e.SiteId, "IX_WorkPosts_SiteId");
                entity.Property(e => e.Email).HasMaxLength(50);
                entity.Property(e => e.PostCharge).HasMaxLength(100);
            });

            builder.Entity<User>(entity =>
            {
                entity.ToTable("Users", "dbo");
                entity.Property(e => e.Name).HasMaxLength(100);
                entity.Property(e => e.Email).HasMaxLength(150);
            });

            builder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles", "dbo");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).HasMaxLength(50);
            });

            builder.Entity<ApiModels.OrderLine>(entity =>
            {
                entity.HasKey(ol => ol.Id);
            });

            builder.Entity<ApiModels.ArticleWorkPostAuthorization>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.HasOne(a => a.Article)
                    .WithMany(a => a.Authorizations)
                    .HasForeignKey(a => a.ArticleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(a => a.WorkPost)
                    .WithMany() // WorkPost (Shared) cannot have Authorizations (API)
                    .HasForeignKey(a => a.WorkPostId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        public ApiModels.Order? GetOrder(int orderNumber)
        {
            if (Orders != null)
                return Orders.Where(o => o.OrderNumber != null && o.OrderNumber.Equals(orderNumber.ToString())).FirstOrDefault();
            else
                return null;
        }

    }
}
