using BonDeCommande.API.Model;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Context
{
    public class MESDbContext : DbContext
    {
        private String _connectionString;
        DbSet<Order>? Orders { get; set; }
        public DbSet<Article>? Articles { get; set; }
        public DbSet<WorkPost>? WorkPosts { get; set; }
        public DbSet<Site>? Sites { get; set; }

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
                entity.ToTable("TAB_MES_COMMANDES_INFOS", "dbo").HasKey(o => new { o.PK_NumCommande, o.PK_Agence });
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
