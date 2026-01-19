using BonDeCommande.API.Models;
using Microsoft.EntityFrameworkCore;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Context
{
    public class MESDbContext : DbContext
    {
        private String _connectionString;
        public DbSet<Order> Orders { get; set; } = null!;
        public DbSet<Article> Articles { get; set; } = null!;
        public DbSet<BonDeCommande.Shared.Models.WorkPost> WorkPosts { get; set; } = null!;
        public DbSet<BonDeCommande.Shared.Models.Site> Sites { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;
        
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

        public Order? GetOrder(int orderNumber)
        {
            if (Orders != null)
                return Orders.Where(o => o.NumCommande != null && o.NumCommande.Equals(orderNumber.ToString())).FirstOrDefault();
            else
                return null;
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Order>(entity =>
            {
                entity.ToTable("TAB_MES_COMMANDES_INFOS", "dbo").HasKey(o => new { o.PK_NumCommande, o.PK_Agence });
            });

            builder.Entity<User>(entity =>
            {
                entity.HasIndex(e => e.SiteId, "IX_Users_SiteId");
                entity.HasIndex(e => e.WorkPostId, "IX_Users_WorkPostId");
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.Name).HasMaxLength(100);
            });

            builder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles", "dbo");
                entity.Property(e => e.Name).HasMaxLength(50);
            });

            builder.Entity<BonDeCommande.API.Model.WorkPost>(entity =>
            {
                entity.ToTable("WorkPosts", "dbo");
                entity.Property(e => e.Name).HasMaxLength(100);
            });

            builder.Entity<BonDeCommande.API.Model.Site>(entity =>
            {
                entity.ToTable("Sites", "dbo");
                entity.Property(e => e.Name).HasMaxLength(100);
            });
        }

    }
}