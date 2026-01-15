using BonDeCommande.API.Model;
using Microsoft.EntityFrameworkCore;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Context
{
    public class MESDbContext : DbContext
    {
        private String _connectionString;
        DbSet<Order>? Orders { get; set; }
        // DbSet<User> added below in public section, but for consistency lets ensure using is there if needed
        // Actually I am moving it to public property in the previous tool call, but need to make sure 'User' is recognized.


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

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;
        public DbSet<WorkPost> WorkPosts { get; set; } = null!;
        public DbSet<Site> Sites { get; set; } = null!;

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

            builder.Entity<WorkPost>(entity =>
            {
                entity.ToTable("WorkPosts", "dbo");
                entity.Property(e => e.Name).HasMaxLength(100);
            });

            builder.Entity<Site>(entity =>
            {
                entity.ToTable("Sites", "dbo");
                entity.Property(e => e.Name).HasMaxLength(100);
            });
        }

    }
}
