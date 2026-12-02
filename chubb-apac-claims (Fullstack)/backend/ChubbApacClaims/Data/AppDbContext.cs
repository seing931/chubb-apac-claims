
using ChubbApacClaims.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChubbApacClaims.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Claim> Claims => Set<Claim>();
        public DbSet<ClaimRfi> ClaimRfis => Set<ClaimRfi>();
        public DbSet<KafkaOutboxEvent> KafkaEvents => Set<KafkaOutboxEvent>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Claim>(entity =>
            {
                entity.ToTable("Claims");
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Market).HasConversion<string>().HasMaxLength(2);
                entity.Property(c => c.Line).HasConversion<string>().HasMaxLength(20);
                entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(30);
                entity.Property(c => c.EstimatedAmountLocal).HasColumnType("decimal(18,2)");
                entity.HasMany(c => c.Rfis).WithOne().HasForeignKey(r => r.ClaimId);
            });

            modelBuilder.Entity<ClaimRfi>(entity =>
            {
                entity.ToTable("ClaimRfis");
                entity.HasKey(r => r.RfiId);
            });

            modelBuilder.Entity<KafkaOutboxEvent>(entity =>
            {
                entity.ToTable("KafkaEvents");
                entity.HasKey(e => e.EventId);
            });
        }
    }
}
