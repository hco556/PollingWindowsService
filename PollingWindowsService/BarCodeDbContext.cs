using Microsoft.EntityFrameworkCore;

namespace PollingWindowsService.Data
{
    public class BarCodeDbContext : DbContext
    {
        public BarCodeDbContext(DbContextOptions<BarCodeDbContext> options)
            : base(options)
        {
        }

        public DbSet<Commission> Commissions { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure the Commission entity
            modelBuilder.Entity<Commission>()
                .HasKey(c => c.CommissionId);

            modelBuilder.Entity<Commission>()
                .Property(c => c.CommissionName)
                .IsRequired()
                .HasMaxLength(255);

            modelBuilder.Entity<Commission>()
                .Property(c => c.CommissionBarCode)
                .HasColumnType("varbinary(max)");
        }
    }
}
